#!/usr/bin/env python3
"""Resolve an Addressables asset path to the bundle containing it."""

from __future__ import annotations

import argparse
import base64
import json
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
    parser.add_argument("needle")
    args = parser.parse_args()

    catalog = json.loads(Path(args.catalog).read_text(encoding="utf-8-sig"))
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

    entry_count = read_i32(entry_data, 0)
    for entry_index in range(entry_count):
        values = struct.unpack_from("<7i", entry_data, 4 + entry_index * 28)
        internal_id = internal_ids[values[0]]
        key = str(entry_keys.get(entry_index, ""))
        primary = str(keys.get(values[5], ""))
        if args.needle.lower() not in f"{key} {primary} {internal_id}".lower():
            continue
        print(f"key={key}")
        print(f"path={internal_id}")
        dependency_key = keys.get(values[2], "") if values[2] >= 0 else ""
        dependency_entries = [
            index
            for index in range(entry_count)
            if entry_keys.get(index) == dependency_key
        ]
        for entry in dependency_entries:
            dependency_values = struct.unpack_from(
                "<7i",
                entry_data,
                4 + entry * 28,
            )
            dependency = internal_ids[dependency_values[0]]
            if not str(dependency).endswith(".bundle"):
                continue
            bundle = Path(args.bundle_directory) / Path(
                str(dependency).replace("\\", "/")
            ).name
            if not bundle.exists():
                continue
            try:
                environment = UnityPy.load(str(bundle))
            except Exception:
                continue
            if internal_id in environment.container:
                print(f"bundle={bundle.name}")
                return
        print("bundle=<not found among catalog dependencies>")


if __name__ == "__main__":
    main()
