#!/usr/bin/env python3
"""Find MonoBehaviours whose serialized m_Script points at a path ID."""

from __future__ import annotations

import argparse
from pathlib import Path

import UnityPy


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("directory")
    parser.add_argument("script_path_id", type=int)
    parser.add_argument("--stride", type=int, default=1)
    parser.add_argument("--offset", type=int, default=0)
    args = parser.parse_args()

    if args.stride < 1:
        raise ValueError("--stride must be positive")

    bundles = sorted(Path(args.directory).glob("*.bundle"))
    bundles = bundles[args.offset :: args.stride]
    for bundle in bundles:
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
                script = data.get("m_Script") or {}
                if script.get("m_PathID") != args.script_path_id:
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
            except Exception as exception:
                print(
                    f"{bundle.name} OBJECT {source.path_id} ERROR "
                    f"{type(exception).__name__}: {exception}"
                )
                continue

            print(
                f"{bundle.name} "
                f"file={source.assets_file.name} "
                f"component={source.path_id} "
                f"gameObject={game_object_id} "
                f"name={name}"
            )


if __name__ == "__main__":
    main()
