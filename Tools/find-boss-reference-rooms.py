#!/usr/bin/env python3
"""Find prefab containers whose serialized data references 3B69 Boss keys."""

from __future__ import annotations

import argparse
import base64
import json
import multiprocessing as mp
import re
import struct
from pathlib import Path
from typing import Any

import UnityPy
from UnityPy.files.BundleFile import BundleFile
from UnityPy.files.File import File
from UnityPy.streams import EndianBinaryReader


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


def collect_guids(value: Any, result: set[str]) -> None:
    if isinstance(value, str):
        lowered = value.lower()
        if len(lowered) == 32 and all(
            char in "0123456789abcdef" for char in lowered
        ):
            result.add(lowered)
    elif isinstance(value, dict):
        for child in value.values():
            collect_guids(child, result)
    elif isinstance(value, (list, tuple)):
        for child in value:
            collect_guids(child, result)


def scan(
    args: tuple[
        str,
        dict[str, dict[str, object]],
        dict[str, dict[str, object]],
        dict[str, dict[str, object]],
        tuple[str, ...],
    ],
) -> dict[str, object]:
    bundle_text, boss_by_key, boss_by_name, boss_by_path, containers = args
    bundle = Path(bundle_text)
    try:
        reader = EndianBinaryReader(bundle.read_bytes(), offset=0)
        bundle_file = BundleFile.__new__(BundleFile)
        File.__init__(
            bundle_file,
            parent=None,
            name=bundle.name,
        )
        signature = bundle_file.signature = reader.read_string_to_null()
        bundle_file.version = reader.read_u_int()
        bundle_file.version_player = reader.read_string_to_null()
        bundle_file.version_engine = reader.read_string_to_null()
        if signature != "UnityFS":
            raise ValueError(signature)
        _, blocks_reader = bundle_file.read_fs(reader)
        raw = blocks_reader.read_bytes(blocks_reader.Length)
        matched_keys: set[str] = set()
        for key in boss_by_key:
            if key.encode("ascii") in raw:
                matched_keys.add(key)
        for name, record in boss_by_name.items():
            if name.encode("ascii") in raw:
                matched_keys.add(str(record["key"]))
        for path, record in boss_by_path.items():
            if path.encode("ascii") in raw:
                matched_keys.add(str(record["key"]))
        return {
            "bundle": bundle.name,
            "containers": sorted(containers),
            "bosses": [
                boss_by_key[key]
                for key in sorted(matched_keys)
            ],
        }
    except Exception as error:
        return {
            "bundle": bundle.name,
            "containers": [],
            "bosses": [],
            "error": type(error).__name__,
        }


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("catalog")
    parser.add_argument("bundle_directory")
    parser.add_argument("route_catalog")
    parser.add_argument("prefab_catalog")
    parser.add_argument("output")
    parser.add_argument("--candidate-list")
    parser.add_argument("--list-only", action="store_true")
    parser.add_argument("--all-bundles", action="store_true")
    parser.add_argument("--workers", type=int, default=8)
    parser.add_argument(
        "--indices",
        default="",
        help="Comma-separated command indices to scan",
    )
    args = parser.parse_args()

    wanted_indices = {
        int(value)
        for value in args.indices.split(",")
        if value.strip()
    }
    route_source = Path(args.route_catalog).read_text(encoding="utf-8-sig")
    routes_by_key = {
        match.group(3).lower(): {
            "index": int(match.group(1)),
            "english": match.group(2),
        }
        for match in re.finditer(
            r'new\s+BossRoute\(\s*(\d+)\s*,\s*"[^"]*"\s*,'
            r'\s*"([^"]*)"\s*,\s*"([^"]*)"',
            route_source,
            re.MULTILINE,
        )
    }
    prefab_payload = json.loads(
        Path(args.prefab_catalog).read_text(encoding="utf-8")
    )
    def prefab_record(item: dict[str, object]) -> dict[str, object]:
        value = item.get("prefab")
        return value if isinstance(value, dict) else {}

    boss_by_key = {
        str(item["key"]).lower(): {
            "index": int(route["index"]),
            "english": route["english"],
            "prefab": str(
                prefab_record(item).get("path")
                or item.get("path")
                or item.get("prefab")
                or ""
            ),
        }
        for item in prefab_payload
        if str(item.get("key", "")).lower() in routes_by_key
        for route in [routes_by_key[str(item["key"]).lower()]]
        if not wanted_indices or int(route["index"]) in wanted_indices
    }
    boss_by_name = {
        str(prefab_record(item).get("root_name", "")): {
            **boss_by_key[str(item["key"]).lower()],
            "key": str(item["key"]).lower(),
        }
        for item in prefab_payload
        if str(item.get("key", "")).lower() in boss_by_key
        and str(prefab_record(item).get("root_name", ""))
    }
    boss_by_path = {
        str(
            prefab_record(item).get("path")
            or item.get("path")
            or ""
        ): {
            **boss_by_key[str(item["key"]).lower()],
            "key": str(item["key"]).lower(),
        }
        for item in prefab_payload
        if str(item.get("key", "")).lower() in boss_by_key
        and str(
            prefab_record(item).get("path")
            or item.get("path")
            or ""
        )
    }

    catalog = json.loads(Path(args.catalog).read_text(encoding="utf-8-sig"))
    internal_ids = catalog["m_InternalIds"]
    key_data = base64.b64decode(catalog["m_KeyDataString"])
    bucket_data = base64.b64decode(catalog["m_BucketDataString"])
    entry_data = base64.b64decode(catalog["m_EntryDataString"])
    keys: dict[int, object] = {}
    entry_keys: dict[int, object] = {}
    bucket_entries: dict[int, list[int]] = {}
    bucket_offset = 4
    for bucket_index in range(read_i32(bucket_data, 0)):
        key_offset = read_i32(bucket_data, bucket_offset)
        bucket_offset += 4
        entry_count = read_i32(bucket_data, bucket_offset)
        bucket_offset += 4
        keys[bucket_index] = read_object(key_data, key_offset)
        bucket_entries[bucket_index] = []
        for _ in range(entry_count):
            entry_index = read_i32(bucket_data, bucket_offset)
            bucket_entries[bucket_index].append(entry_index)
            entry_keys[entry_index] = keys[bucket_index]
            bucket_offset += 4

    rows = []
    for entry_index in range(read_i32(entry_data, 0)):
        values = struct.unpack_from("<7i", entry_data, 4 + entry_index * 28)
        rows.append(
            {
                "entry": entry_index,
                "path": internal_ids[values[0]],
                "key": str(entry_keys.get(entry_index, "")),
                "dependency_bucket": values[2],
            }
        )

    boss_bundle_names = set()
    for row in rows:
        if row["key"].lower() not in boss_by_key:
            continue
        dependency_bucket = int(row["dependency_bucket"])
        for dependency_entry in bucket_entries.get(dependency_bucket, []):
            values = struct.unpack_from(
                "<7i",
                entry_data,
                4 + dependency_entry * 28,
            )
            bundle = internal_ids[values[0]]
            if str(bundle).endswith(".bundle"):
                boss_bundle_names.add(
                    Path(str(bundle).replace("\\", "/")).name
                )
                break

    candidate_bundles: set[str] = set()
    candidate_paths: set[str] = set()
    candidate_paths_by_bundle: dict[str, set[str]] = {}
    all_paths_by_bundle: dict[str, set[str]] = {}
    for row in rows:
        path = str(row["path"])
        dependency_bucket = int(row["dependency_bucket"])
        all_dependencies = []
        for dependency_entry in bucket_entries.get(dependency_bucket, []):
            values = struct.unpack_from(
                "<7i",
                entry_data,
                4 + dependency_entry * 28,
            )
            dependency = internal_ids[values[0]]
            if str(dependency).endswith(".bundle"):
                all_dependencies.append(
                    Path(str(dependency).replace("\\", "/")).name
                )
        if all_dependencies and not path.endswith(".bundle"):
            all_paths_by_bundle.setdefault(
                all_dependencies[0],
                set(),
            ).add(path)
        if not path.endswith((".prefab", ".unity")):
            continue
        if path.startswith("Assets/Prefabs/Enemies/"):
            continue
        dependencies = all_dependencies
        if any(name in boss_bundle_names for name in dependencies):
            candidate_bundles.add(dependencies[0])
            candidate_paths.add(path)
            candidate_paths_by_bundle.setdefault(
                dependencies[0],
                set(),
            ).add(path)

    if args.candidate_list:
        Path(args.candidate_list).write_text(
            "\n".join(sorted(candidate_paths)) + "\n",
            encoding="utf-8",
        )
    if args.list_only:
        print(
            f"bossBundles={len(boss_bundle_names)} "
            f"candidatePaths={len(candidate_paths)} "
            f"candidateBundles={len(candidate_bundles)}",
            flush=True,
        )
        return

    if args.all_bundles:
        bundle_paths = sorted(
            Path(args.bundle_directory).glob("*.bundle")
        )
        candidate_paths_by_bundle = all_paths_by_bundle
    else:
        bundle_paths = [
            Path(args.bundle_directory) / name
            for name in sorted(candidate_bundles)
            if (Path(args.bundle_directory) / name).exists()
        ]
    print(
        f"bossBundles={len(boss_bundle_names)} "
        f"candidateBundles={len(bundle_paths)}",
        flush=True,
    )
    results = []
    with mp.Pool(args.workers) as pool:
        for result in pool.imap_unordered(
            scan,
            (
                (
                    str(bundle),
                    boss_by_key,
                    boss_by_name,
                    boss_by_path,
                    tuple(
                        sorted(
                            candidate_paths_by_bundle.get(
                                bundle.name,
                                (),
                            )
                        )
                    ),
                )
                for bundle in bundle_paths
            ),
            chunksize=1,
        ):
            if result["bosses"]:
                results.append(result)
    Path(args.output).write_text(
        json.dumps(
            sorted(results, key=lambda row: row["bundle"]),
            ensure_ascii=False,
            indent=2,
        ),
        encoding="utf-8",
    )
    print(
        f"bossBundles={len(boss_bundle_names)} "
        f"candidateBundles={len(bundle_paths)} matches={len(results)} "
        f"output={args.output}",
        flush=True,
    )


if __name__ == "__main__":
    main()
