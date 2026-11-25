#!/usr/bin/env python3
"""Find serialized MonoBehaviour fields across Addressables bundles."""

from __future__ import annotations

import argparse
import pprint
from pathlib import Path

import UnityPy


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("directory")
    parser.add_argument("field_name")
    parser.add_argument("--stride", type=int, default=1)
    parser.add_argument("--offset", type=int, default=0)
    parser.add_argument("--skip-empty", action="store_true")
    args = parser.parse_args()

    bundles = sorted(Path(args.directory).glob("*.bundle"))
    for bundle in bundles[args.offset :: args.stride]:
        try:
            environment = UnityPy.load(str(bundle))
        except Exception as exception:
            print(
                f"{bundle.name} ERROR "
                f"{type(exception).__name__}: {exception}"
            )
            continue

        for source in environment.objects:
            if source.type.name != "MonoBehaviour":
                continue

            try:
                data = source.read_typetree()
            except Exception:
                continue
            if args.field_name not in data:
                continue

            value = data[args.field_name]
            if args.skip_empty and not value:
                continue

            game_object_id = (
                data.get("m_GameObject") or {}
            ).get("m_PathID", 0)
            game_object = next(
                (
                    candidate
                    for candidate in environment.objects
                    if candidate.assets_file is source.assets_file
                    and candidate.path_id == game_object_id
                ),
                None,
            )
            name = (
                game_object.read_typetree().get("m_Name", "")
                if game_object is not None
                else ""
            )
            print(
                f"{bundle.name} "
                f"file={source.assets_file.name} "
                f"component={source.path_id} "
                f"name={name} "
                f"script={data.get('m_Script')}"
            )
            pprint.pp(value)


if __name__ == "__main__":
    main()
