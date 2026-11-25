#!/usr/bin/env python3
"""Index Addressables bundle containers for static asset audits."""

from __future__ import annotations

import argparse
import json
import multiprocessing as mp
from pathlib import Path

import UnityPy


def scan(bundle_text: str) -> tuple[str, list[str]] | None:
    bundle = Path(bundle_text)
    try:
        environment = UnityPy.load(str(bundle))
        containers = sorted(environment.container)
        if containers:
            return bundle.name, containers
    except Exception:
        pass
    return None


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("bundle_directory")
    parser.add_argument("output")
    parser.add_argument("--workers", type=int, default=16)
    args = parser.parse_args()

    bundles = sorted(Path(args.bundle_directory).glob("*.bundle"))
    rows = {}
    with mp.Pool(args.workers) as pool:
        for match in pool.imap_unordered(
            scan,
            (str(bundle) for bundle in bundles),
            chunksize=4,
        ):
            if match is not None:
                bundle, containers = match
                rows[bundle] = containers
    Path(args.output).write_text(
        json.dumps(rows, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(
        f"bundles={len(bundles)} indexed={len(rows)} output={args.output}",
        flush=True,
    )


if __name__ == "__main__":
    main()
