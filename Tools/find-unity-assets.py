#!/usr/bin/env python3
"""Search Addressables bundle containers for matching asset paths."""

from __future__ import annotations

import argparse
import os
import re
from pathlib import Path

import UnityPy


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("directory")
    parser.add_argument("pattern")
    args = parser.parse_args()

    pattern = re.compile(args.pattern, re.IGNORECASE)
    directory = Path(args.directory)
    bundles = sorted(directory.glob("*.bundle"))
    for index, bundle in enumerate(bundles, start=1):
        try:
            environment = UnityPy.load(str(bundle))
            for asset_path in environment.container:
                if pattern.search(asset_path):
                    print(bundle.name, asset_path)
        except Exception as exception:
            print(f"{bundle.name} ERROR {type(exception).__name__}: {exception}")

        if index % 250 == 0:
            print(f"# scanned {index}/{len(bundles)}", file=os.sys.stderr)


if __name__ == "__main__":
    main()
