#!/usr/bin/env python3
"""Find container assets that embed current 3B69 Boss prefab hierarchies."""

from __future__ import annotations

import argparse
import base64
import json
import multiprocessing as mp
import re
import struct
from pathlib import Path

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


def catalog_bundle_paths(catalog_path: Path) -> dict[str, list[str]]:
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
            entry_keys[
                read_i32(bucket_data, bucket_offset)
            ] = keys[bucket_index]
            bucket_offset += 4

    result: dict[str, list[str]] = {}
    entry_count = read_i32(entry_data, 0)
    for entry_index in range(entry_count):
        values = struct.unpack_from("<7i", entry_data, 4 + entry_index * 28)
        path = internal_ids[values[0]]
        dependency_key = keys.get(values[2], "") if values[2] >= 0 else ""
        dependency_entries = [
            index
            for index in range(entry_count)
            if entry_keys.get(index) == dependency_key
        ]
        for entry in dependency_entries:
            values2 = struct.unpack_from("<7i", entry_data, 4 + entry * 28)
            dependency = internal_ids[values2[0]]
            if str(dependency).endswith(".bundle"):
                result.setdefault(
                    Path(str(dependency).replace("\\", "/")).name,
                    [],
                ).append(path)
    return result


def current_boss_names(
    route_catalog: Path,
    prefab_catalog: Path,
) -> set[str]:
    source = route_catalog.read_text(encoding="utf-8-sig")
    keys = {
        match.group(1).lower()
        for match in re.finditer(
            r'new\s+BossRoute\(\s*\d+\s*,\s*"[^"]*"\s*,'
            r'\s*"[^"]*"\s*,\s*"([^"]*)"',
            source,
            re.MULTILINE,
        )
    }
    payload = json.loads(prefab_catalog.read_text(encoding="utf-8"))
    names = set()
    for item in payload:
        if str(item.get("key", "")).lower() not in keys:
            continue
        prefab = item.get("prefab") or {}
        root_name = str(prefab.get("root_name", ""))
        if root_name:
            names.add(root_name)
    return names


def scan(
    args: tuple[str, tuple[str, ...]],
) -> list[tuple[str, list[str], list[str]]]:
    bundle_text, targets = args
    bundle = Path(bundle_text)
    try:
        environment = UnityPy.load(str(bundle))
        target_set = set(targets)
        names = {
            game_object.m_Name
            for obj in environment.objects
            if obj.type.name == "GameObject"
            for game_object in (obj.read(),)
            if game_object.m_Name in target_set
        }
        if names:
            return [
                (
                    bundle.name,
                    sorted(environment.container),
                    sorted(names),
                )
            ]
    except Exception:
        pass
    return []


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("bundle_directory")
    parser.add_argument("catalog")
    parser.add_argument("route_catalog")
    parser.add_argument("prefab_catalog")
    parser.add_argument("output")
    parser.add_argument("--workers", type=int, default=16)
    args = parser.parse_args()

    targets = current_boss_names(
        Path(args.route_catalog),
        Path(args.prefab_catalog),
    )
    bundle_paths = catalog_bundle_paths(Path(args.catalog))
    bundles = [
        Path(args.bundle_directory) / bundle_name
        for bundle_name, paths in bundle_paths.items()
        if any(
            path.endswith(".prefab")
            and (
                "/_Rooms/" in path
                or "/Rooms/" in path
                or " Room" in Path(path).stem
            )
            for path in paths
        )
        and (Path(args.bundle_directory) / bundle_name).exists()
    ]
    bundles = sorted(bundles)
    target_tuple = tuple(sorted(targets))
    rows = []
    with mp.Pool(args.workers) as pool:
        scan_args = ((str(bundle), target_tuple) for bundle in bundles)
        for matches in pool.imap_unordered(scan, scan_args, chunksize=4):
            rows.extend(matches)
    Path(args.output).write_text(
        json.dumps(
            [
                {
                    "bundle": bundle,
                    "containers": containers,
                    "names": names,
                }
                for bundle, containers, names in sorted(rows)
            ],
            ensure_ascii=False,
            indent=2,
        ),
        encoding="utf-8",
    )
    print(
        f"targets={len(targets)} candidateBundles={len(bundles)} "
        f"matches={len(rows)} output={args.output}",
        flush=True,
    )


if __name__ == "__main__":
    main()
