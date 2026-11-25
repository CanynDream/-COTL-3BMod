#!/usr/bin/env python3
"""Find room bundles containing EnemyRounds objects using fast raw scans."""

from __future__ import annotations

import argparse
import base64
import json
import struct
from pathlib import Path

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


def bundle_payload(path: Path) -> bytes:
    reader = EndianBinaryReader(path.read_bytes(), offset=0)
    bundle = BundleFile.__new__(BundleFile)
    File.__init__(bundle, parent=None, name=path.name)
    signature = bundle.signature = reader.read_string_to_null()
    bundle.version = reader.read_u_int()
    bundle.version_player = reader.read_string_to_null()
    bundle.version_engine = reader.read_string_to_null()
    if signature != "UnityFS":
        raise ValueError(signature)
    _, blocks_reader = bundle.read_fs(reader)
    return blocks_reader.read_bytes(blocks_reader.Length)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("catalog")
    parser.add_argument("bundle_directory")
    parser.add_argument("paths_file")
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

    matches = []
    for bundle_name, paths in sorted(by_bundle.items()):
        bundle = Path(args.bundle_directory) / bundle_name
        try:
            payload = bundle_payload(bundle)
        except Exception:
            continue
        if b"Enemy Rounds" in payload or b"Enemy Rounds".decode().encode(
            "utf-16-le"
        ) in payload:
            matches.append(
                {
                    "bundle": bundle_name,
                    "paths": paths,
                }
            )

    Path(args.output).write_text(
        json.dumps(matches, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(
        f"paths={len(targets)} bundles={len(by_bundle)} "
        f"enemyRoundsBundles={len(matches)} output={args.output}"
    )


if __name__ == "__main__":
    main()
