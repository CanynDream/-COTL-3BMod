#!/usr/bin/env python3
"""Resolve Addressables keys to internal asset/bundle IDs."""

from __future__ import annotations

import argparse
import base64
import json
import re
import struct
from pathlib import Path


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
    parser.add_argument("pattern")
    args = parser.parse_args()

    pattern = re.compile(args.pattern, re.IGNORECASE)
    catalog = json.loads(Path(args.catalog).read_text(encoding="utf-8-sig"))
    internal_ids: list[str] = catalog["m_InternalIds"]

    key_data = base64.b64decode(catalog["m_KeyDataString"])
    bucket_data = base64.b64decode(catalog["m_BucketDataString"])
    entry_data = base64.b64decode(catalog["m_EntryDataString"])

    keys: dict[int, object] = {}
    bucket_entries: dict[int, list[int]] = {}
    entry_keys: dict[int, object] = {}
    bucket_count = read_i32(bucket_data, 0)
    bucket_offset = 4
    for bucket_index in range(bucket_count):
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

    entries: dict[int, tuple[int, ...]] = {}
    entry_count = read_i32(entry_data, 0)
    for entry_index in range(entry_count):
        offset = 4 + entry_index * 28
        values = struct.unpack_from("<7i", entry_data, offset)
        entries[entry_index] = values
        internal_id_index, _, _, _, _, primary_key_index, _ = values
        key = entry_keys.get(entry_index, "")
        primary_key = keys.get(primary_key_index, "")
        internal_id = internal_ids[internal_id_index]
        searchable = f"{key} {primary_key} {internal_id}"
        if not pattern.search(searchable):
            continue
        dependency_key = (
            values[2]
            if values[2] >= 0
            else None
        )
        dependency_entries = bucket_entries.get(
            dependency_key,
            [],
        )
        dependencies = [
            internal_ids[entries[entry][0]] for entry in dependency_entries
        ]
        print(
            f"{key!r} -> {internal_id} "
            f"(primary={primary_key!r}, dependencies={dependencies!r})"
        )


if __name__ == "__main__":
    main()
