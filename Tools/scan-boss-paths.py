#!/usr/bin/env python3
"""Resolve selected prefab paths and scan their uncompressed data for Boss keys."""

from __future__ import annotations

import argparse
import base64
import json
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


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("catalog")
    parser.add_argument("bundle_directory")
    parser.add_argument("paths_file")
    parser.add_argument("route_catalog")
    parser.add_argument("prefab_catalog")
    parser.add_argument("output")
    args = parser.parse_args()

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

    path_to_bundle = {}
    for entry_index in range(read_i32(entry_data, 0)):
        values = struct.unpack_from("<7i", entry_data, 4 + entry_index * 28)
        path = internal_ids[values[0]]
        for dependency_entry in bucket_entries.get(values[2], []):
            dependency_values = struct.unpack_from(
                "<7i",
                entry_data,
                4 + dependency_entry * 28,
            )
            dependency = internal_ids[dependency_values[0]]
            if str(dependency).endswith(".bundle"):
                path_to_bundle[path] = Path(
                    str(dependency).replace("\\", "/")
                ).name
                break

    route_source = Path(args.route_catalog).read_text(encoding="utf-8-sig")
    routes = {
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
    boss_by_key = {
        str(item["key"]).lower(): routes[str(item["key"]).lower()]
        for item in prefab_payload
        if str(item.get("key", "")).lower() in routes
    }

    targets = [
        line.strip()
        for line in Path(args.paths_file).read_text(encoding="utf-8").splitlines()
        if line.strip()
    ]
    by_bundle: dict[str, list[str]] = {}
    for path in targets:
        bundle = path_to_bundle.get(path, "")
        if bundle:
            by_bundle.setdefault(bundle, []).append(path)

    results = []
    for bundle_name, paths in sorted(by_bundle.items()):
        bundle = Path(args.bundle_directory) / bundle_name
        try:
            environment = UnityPy.load(str(bundle))
        except Exception:
            continue
        matched = set()
        for bundle_file in environment.files.values():
            for child in getattr(bundle_file, "files", {}).values():
                try:
                    raw = child.reader.bytes
                except Exception:
                    continue
                for key in boss_by_key:
                    if key.encode("ascii") in raw:
                        matched.add(key)
        if matched:
            results.append(
                {
                    "bundle": bundle_name,
                    "paths": paths,
                    "bosses": [
                        boss_by_key[key]
                        for key in sorted(matched)
                    ],
                }
            )

    Path(args.output).write_text(
        json.dumps(results, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(
        f"paths={len(targets)} bundles={len(by_bundle)} "
        f"matches={len(results)} output={args.output}"
    )


if __name__ == "__main__":
    main()
