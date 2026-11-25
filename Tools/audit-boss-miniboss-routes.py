#!/usr/bin/env python3
"""Audit native MiniBoss room roots and 3B69 command mappings."""

from __future__ import annotations

import argparse
import base64
import json
import re
import struct
from collections import defaultdict
from pathlib import Path
from typing import Any

import UnityPy


def read_i32(data: bytes, offset: int) -> int:
    return struct.unpack_from("<i", data, offset)[0]


def read_object(data: bytes, offset: int) -> object:
    object_type = data[offset]
    offset += 1
    if object_type == 0:
        length = read_i32(data, offset)
        return data[offset + 4 : offset + 4 + length].decode("ascii")
    if object_type == 1:
        length = read_i32(data, offset)
        return data[offset + 4 : offset + 4 + length].decode("utf-16-le")
    if object_type == 2:
        return struct.unpack_from("<H", data, offset)[0]
    if object_type == 3:
        return struct.unpack_from("<I", data, offset)[0]
    if object_type == 4:
        return read_i32(data, offset)
    if object_type in {5, 6}:
        length = data[offset]
        return data[offset + 1 : offset + 1 + length].decode("ascii")
    raise ValueError(f"Unsupported Addressables key object type {object_type}")


def parse_catalog(catalog_path: Path) -> list[dict[str, Any]]:
    catalog = json.loads(catalog_path.read_text(encoding="utf-8-sig"))
    internal_ids = catalog["m_InternalIds"]
    key_data = base64.b64decode(catalog["m_KeyDataString"])
    bucket_data = base64.b64decode(catalog["m_BucketDataString"])
    entry_data = base64.b64decode(catalog["m_EntryDataString"])

    keys: dict[int, object] = {}
    entry_keys: dict[int, object] = {}
    bucket_offset = 4
    for bucket_index in range(read_i32(bucket_data, 0)):
        key_offset = read_i32(bucket_data, bucket_offset)
        bucket_offset += 4
        entry_count = read_i32(bucket_data, bucket_offset)
        bucket_offset += 4
        keys[bucket_index] = read_object(key_data, key_offset)
        for _ in range(entry_count):
            entry_keys[read_i32(bucket_data, bucket_offset)] = keys[bucket_index]
            bucket_offset += 4

    rows: list[dict[str, Any]] = []
    entry_count = read_i32(entry_data, 0)
    for entry_index in range(entry_count):
        values = struct.unpack_from("<7i", entry_data, 4 + entry_index * 28)
        internal_id = internal_ids[values[0]]
        dependency_key = keys.get(values[2], "") if values[2] >= 0 else ""
        dependency_entries = [
            index
            for index in range(entry_count)
            if entry_keys.get(index) == dependency_key
        ]
        dependencies = [
            internal_ids[values2[0]]
            for values2 in (
                struct.unpack_from("<7i", entry_data, 4 + entry * 28)
                for entry in dependency_entries
            )
        ]
        rows.append(
            {
                "path": internal_id,
                "key": str(entry_keys.get(entry_index, "")),
                "primary_key": str(keys.get(values[5], "")),
                "dependencies": dependencies,
            }
        )
    return rows


def find_bundle(
    bundle_dir: Path,
    row: dict[str, Any],
    cache: dict[Path, UnityPy.environment.Environment],
) -> Path | None:
    candidates = [
        bundle_dir / Path(str(dependency).replace("\\", "/")).name
        for dependency in row["dependencies"]
        if str(dependency).endswith(".bundle")
    ]
    for bundle in candidates:
        if not bundle.exists():
            continue
        try:
            environment = cache.setdefault(bundle, UnityPy.load(str(bundle)))
        except Exception:
            continue
        if row["path"] in environment.container:
            return bundle
    return candidates[0] if candidates else None


def script_classes(script_bundle: Path) -> dict[int, dict[str, str]]:
    environment = UnityPy.load(str(script_bundle))
    classes: dict[int, dict[str, str]] = {}
    for obj in environment.objects:
        if obj.type.name != "MonoScript":
            continue
        try:
            data = obj.read_typetree()
        except Exception:
            continue
        classes[obj.path_id] = {
            "class": str(data.get("m_ClassName", "")),
            "namespace": str(data.get("m_Namespace", "")),
            "assembly": str(data.get("m_AssemblyName", "")),
        }
    return classes


def transform_graph(
    environment: UnityPy.environment.Environment,
) -> tuple[
    dict[int, dict[str, Any]],
    dict[int, int],
    dict[int, int],
]:
    game_objects: dict[int, dict[str, Any]] = {}
    transform_to_go: dict[int, int] = {}
    go_to_transform: dict[int, int] = {}
    for obj in environment.objects:
        if obj.type.name not in {"Transform", "RectTransform"}:
            continue
        try:
            tree = obj.read_typetree()
        except Exception:
            continue
        game_object = tree.get("m_GameObject") or {}
        father = tree.get("m_Father") or {}
        if "m_Children" not in tree:
            continue
        go_id = int(game_object.get("m_PathID", 0))
        if not go_id:
            continue
        transform_to_go[obj.path_id] = go_id
        go_to_transform[go_id] = obj.path_id
        game_objects[go_id] = {
            "path_id": go_id,
            "name": "",
            "transform_path_id": obj.path_id,
            "parent_transform": int(father.get("m_PathID", 0)),
            "children_transforms": [
                int(value.get("m_PathID", 0))
                for value in tree.get("m_Children", [])
            ],
        }

    for obj in environment.objects:
        if obj.type.name != "GameObject":
            continue
        try:
            game_object = obj.read()
        except Exception:
            continue
        if obj.path_id in game_objects:
            game_objects[obj.path_id]["name"] = str(game_object.m_Name)
    return game_objects, transform_to_go, go_to_transform


def room_roots(
    environment: UnityPy.environment.Environment,
    classes: dict[int, dict[str, str]],
) -> list[dict[str, Any]]:
    game_objects, transform_to_go, go_to_transform = transform_graph(environment)
    behavior_classes: dict[int, list[str]] = defaultdict(list)
    for obj in environment.objects:
        if obj.type.name != "MonoBehaviour":
            continue
        try:
            tree = obj.read_typetree()
        except Exception:
            continue
        script = tree.get("m_Script") or {}
        info = classes.get(int(script.get("m_PathID", 0)), {})
        class_name = str(info.get("class", ""))
        go_id = int((tree.get("m_GameObject") or {}).get("m_PathID", 0))
        if class_name and go_id:
            behavior_classes[go_id].append(class_name)
    transform_roots = []
    for obj in environment.objects:
        if obj.type.name != "MonoBehaviour":
            continue
        try:
            tree = obj.read_typetree()
        except Exception:
            continue
        script = tree.get("m_Script") or {}
        info = classes.get(int(script.get("m_PathID", 0)), {})
        if info.get("class") != "MiniBossController":
            continue
        go_id = int((tree.get("m_GameObject") or {}).get("m_PathID", 0))
        if not go_id:
            continue
        transform_roots.append(
            {
                "component_path_id": obj.path_id,
                "game_object_path_id": go_id,
                "game_object": game_objects.get(go_id, {}),
                "script": info,
                "display_name": str(tree.get("DisplayName", "")),
                "multiple_boss": bool(tree.get("multipleBoss", False)),
                "enemies_to_track": len(tree.get("EnemiesToTrack", []) or []),
            }
        )

    def ancestor_root(go_id: int) -> int:
        current_go_id = go_id
        visited = set()
        while current_go_id and current_go_id not in visited:
            visited.add(current_go_id)
            game_object = game_objects.get(current_go_id, {})
            parent_transform = game_object.get("parent_transform", 0)
            parent_go_id = transform_to_go.get(parent_transform, 0)
            if not parent_go_id:
                break
            current_go_id = parent_go_id
        return current_go_id

    roots = {
        ancestor_root(root["game_object_path_id"])
        for root in transform_roots
    }
    dfs_order: list[int] = []

    def visit(go_id: int) -> None:
        game_object = game_objects.get(go_id)
        if not game_object or go_id in dfs_order:
            return
        dfs_order.append(go_id)
        for child_transform in game_object.get("children_transforms", []):
            child_go_id = transform_to_go.get(child_transform, 0)
            if child_go_id:
                visit(child_go_id)

    for root_id in roots:
        visit(root_id)
    order_index = {
        go_id: index
        for index, go_id in enumerate(dfs_order)
    }
    transform_roots.sort(
        key=lambda root: order_index.get(
            root["game_object_path_id"], 10**9
        )
    )
    for root in transform_roots:
        game_object = root["game_object"]
        parent_id = game_object.get("parent_transform", 0)
        parent_go_id = transform_to_go.get(parent_id, 0)
        root["parent_name"] = game_objects.get(parent_go_id, {}).get("name", "")
        root["root_name"] = game_objects.get(
            ancestor_root(root["game_object_path_id"]), {}
        ).get("name", "")
        siblings = []
        if parent_go_id:
            siblings = [
                game_objects.get(transform_to_go.get(child_id, 0), {}).get(
                    "name", ""
                )
                for child_id in game_objects.get(parent_go_id, {}).get(
                    "children_transforms", []
                )
            ]
        root["sibling_names"] = siblings
        subtree_names = []
        subtree_classes = set()

        def collect_subtree(go_id: int) -> None:
            game_object = game_objects.get(go_id)
            if not game_object:
                return
            name = game_object.get("name", "")
            if name:
                subtree_names.append(name)
            subtree_classes.update(behavior_classes.get(go_id, []))
            for child_transform in game_object.get(
                "children_transforms", []
            ):
                child_go_id = transform_to_go.get(child_transform, 0)
                if child_go_id:
                    collect_subtree(child_go_id)

        collect_subtree(root["game_object_path_id"])
        root["subtree_names"] = subtree_names
        root["behavior_classes"] = sorted(subtree_classes)
        root["collector_index"] = order_index.get(
            root["game_object_path_id"], -1
        )
    return transform_roots


def boss_rows(route_catalog: Path) -> list[dict[str, Any]]:
    source = route_catalog.read_text(encoding="utf-8-sig")
    pattern = re.compile(
        r'new\s+BossRoute\(\s*(\d+)\s*,\s*"([^"]*)"\s*,\s*"([^"]*)"\s*,'
        r'\s*"([^"]*)"',
        re.MULTILINE,
    )
    rows = []
    for match in pattern.finditer(source):
        index = int(match.group(1))
        rows.append(
            {
                "id": f"B69-{index:03d}",
                "index": index,
                "chinese": match.group(2),
                "english": match.group(3),
                "key": match.group(4).lower(),
            }
        )
    return rows


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("catalog")
    parser.add_argument("bundle_directory")
    parser.add_argument("script_bundle")
    parser.add_argument("route_catalog")
    parser.add_argument("output")
    args = parser.parse_args()

    catalog = parse_catalog(Path(args.catalog))
    by_path = {row["path"]: row for row in catalog}
    by_key = {row["key"]: row for row in catalog if row["key"]}
    target_paths = sorted(
        path
        for path in by_path
        if (
            "Assets/_Rooms/BossRoomAssets/MiniBoss Room Dungeon" in path
            or "Assets/_Rooms/MiniBoss Room Dungeon" in path
        )
        and path.endswith(".prefab")
    )

    classes = script_classes(Path(args.script_bundle))
    cache: dict[Path, UnityPy.environment.Environment] = {}
    room_records = []
    for path in target_paths:
        row = by_path[path]
        bundle = find_bundle(Path(args.bundle_directory), row, cache)
        if bundle is None:
            room_records.append(
                {"path": path, "key": row["key"], "error": "bundle not found"}
            )
            continue
        environment = cache.setdefault(bundle, UnityPy.load(str(bundle)))
        roots = room_roots(environment, classes)
        room_records.append(
            {
                "path": path,
                "key": row["key"],
                "bundle": bundle.name,
                "roots": roots,
            }
        )

    rows = boss_rows(Path(args.route_catalog))
    for row in rows:
        catalog_row = by_key.get(row["key"])
        row["prefab_path"] = catalog_row["path"] if catalog_row else ""

    output = {
        "rooms": room_records,
        "bosses": rows,
    }
    Path(args.output).write_text(
        json.dumps(output, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(
        f"wrote {len(room_records)} rooms and {len(rows)} boss rows "
        f"to {args.output}"
    )


if __name__ == "__main__":
    main()
