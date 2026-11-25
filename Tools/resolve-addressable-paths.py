#!/usr/bin/env python3
"""Resolve several Addressables asset paths to their bundle containers."""

from __future__ import annotations

import argparse
import base64
import json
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


def catalog_rows(catalog_path: Path) -> tuple[
    list[dict[str, object]],
    dict[int, object],
    dict[int, object],
        list[int],
]:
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

    rows = []
    entry_count = read_i32(entry_data, 0)
    for entry_index in range(entry_count):
        values = struct.unpack_from("<7i", entry_data, 4 + entry_index * 28)
        rows.append(
            {
                "entry_index": entry_index,
                "internal_id": internal_ids[values[0]],
                "key": str(entry_keys.get(entry_index, "")),
                "primary_key": str(keys.get(values[5], "")),
                "dependency_bucket": values[2],
            }
        )
    return rows, keys, entry_keys, [entry_count]


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("catalog")
    parser.add_argument("bundle_directory")
    parser.add_argument("paths_file")
    parser.add_argument("output")
    parser.add_argument("--workers", type=int, default=16)
    args = parser.parse_args()

    targets = {
        line.strip()
        for line in Path(args.paths_file).read_text(encoding="utf-8").splitlines()
        if line.strip()
    }
    rows, keys, entry_keys, _ = catalog_rows(Path(args.catalog))
    row_by_path: dict[str, dict[str, object]] = {}
    for row in rows:
        path = str(row["internal_id"])
        if path in targets:
            row_by_path[path] = row

    dependency_buckets = {
        int(row["dependency_bucket"])
        for row in row_by_path.values()
        if int(row["dependency_bucket"]) >= 0
    }
    catalog = json.loads(Path(args.catalog).read_text(encoding="utf-8-sig"))
    entry_data = base64.b64decode(catalog["m_EntryDataString"])
    key_to_bucket = {
        key: bucket
        for bucket, key in keys.items()
    }
    first_bundle_by_bucket: dict[int, str] = {}
    for entry_index, key in entry_keys.items():
        bucket = key_to_bucket.get(key, -1)
        if bucket < 0 or bucket in first_bundle_by_bucket:
            continue
        values = struct.unpack_from(
            "<7i",
            entry_data,
            4 + entry_index * 28,
        )
        internal_id = catalog["m_InternalIds"][values[0]]
        if str(internal_id).endswith(".bundle"):
            first_bundle_by_bucket[bucket] = Path(
                str(internal_id).replace("\\", "/")
            ).name

    found: dict[str, str] = {}
    for path, row in row_by_path.items():
        bundle = first_bundle_by_bucket.get(
            int(row["dependency_bucket"]),
            "",
        )
        if bundle and (Path(args.bundle_directory) / bundle).exists():
            found[path] = bundle

    output = [
        {
            "path": path,
            "bundle": found.get(path, ""),
        }
        for path in sorted(targets)
    ]
    Path(args.output).write_text(
        json.dumps(output, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    missing = [row["path"] for row in output if not row["bundle"]]
    print(
        f"targets={len(targets)} resolved={len(targets) - len(missing)} "
        f"missing={len(missing)} output={args.output}",
        flush=True,
    )
    for path in missing:
        print(f"missing\t{path}")


if __name__ == "__main__":
    main()
