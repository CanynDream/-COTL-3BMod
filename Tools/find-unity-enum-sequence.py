#!/usr/bin/env python3
"""Find bundles containing adjacent serialized Int32 enum values."""

from __future__ import annotations

import argparse
import json
import multiprocessing as mp
import struct
import sys
from pathlib import Path

import UnityPy
from UnityPy.files.BundleFile import BundleFile
from UnityPy.files.File import File
from UnityPy.streams import EndianBinaryReader


def scan(
    args: tuple[str, bytes, bytes],
) -> dict[str, object]:
    bundle_text, forward, reverse = args
    bundle = Path(bundle_text)
    try:
        reader = EndianBinaryReader(bundle.read_bytes(), offset=0)
        bundle_file = BundleFile.__new__(BundleFile)
        File.__init__(bundle_file, parent=None, name=bundle.name)
        signature = bundle_file.signature = reader.read_string_to_null()
        bundle_file.version = reader.read_u_int()
        bundle_file.version_player = reader.read_string_to_null()
        bundle_file.version_engine = reader.read_string_to_null()
        if signature != "UnityFS":
            raise ValueError(signature)
        _, blocks_reader = bundle_file.read_fs(reader)
        raw = blocks_reader.read_bytes(blocks_reader.Length)
        forward_match = raw.find(forward)
        reverse_match = raw.find(reverse)
        return {
            "bundle": bundle.name,
            "forwardOffset": forward_match,
            "reverseOffset": reverse_match,
        }
    except Exception as error:
        return {
            "bundle": bundle.name,
            "error": type(error).__name__,
        }


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("bundle_directory")
    parser.add_argument("first_value", type=int)
    parser.add_argument("second_value", type=int)
    parser.add_argument("output")
    parser.add_argument("--workers", type=int, default=12)
    args = parser.parse_args()

    forward = struct.pack("<ii", args.first_value, args.second_value)
    reverse = struct.pack("<ii", args.second_value, args.first_value)
    bundles = sorted(Path(args.bundle_directory).glob("*.bundle"))
    matches = []
    with mp.Pool(args.workers) as pool:
        for result in pool.imap_unordered(
            scan,
            (
                (str(bundle), forward, reverse)
                for bundle in bundles
            ),
            chunksize=1,
        ):
            if (
                int(result.get("forwardOffset", -1)) >= 0
                or int(result.get("reverseOffset", -1)) >= 0
            ):
                matches.append(result)

    Path(args.output).write_text(
        json.dumps(matches, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(
        f"bundles={len(bundles)} matches={len(matches)} "
        f"output={args.output}",
        file=sys.stdout,
        flush=True,
    )


if __name__ == "__main__":
    main()
