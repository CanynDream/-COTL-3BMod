#!/usr/bin/env python3
"""Report current 3B69 Boss roots present in selected asset bundles."""

from __future__ import annotations

import argparse
import json
import multiprocessing as mp
import re
from pathlib import Path

import UnityPy


def boss_names(route_catalog: Path, prefab_catalog: Path) -> set[str]:
    source = route_catalog.read_text(encoding="utf-8-sig")
    keys = {
        match.group(1).lower()
        for match in re.finditer(
            r'new\s+BossRoute\(\s*\d+\s*,\s*"[^"]*"\s*,'
            r'\s*"[^"]*"\s*,\s*"([^"]*)"',
            source,
            re.MULTILINE,
        )
    }
    payload = json.loads(prefab_catalog.read_text(encoding="utf-8"))
    return {
        str((item.get("prefab") or {}).get("root_name", ""))
        for item in payload
        if str(item.get("key", "")).lower() in keys
        and str((item.get("prefab") or {}).get("root_name", ""))
    }


def scan(args: tuple[str, tuple[str, ...]]) -> dict[str, object]:
    bundle_text, targets = args
    bundle = Path(bundle_text)
    try:
        environment = UnityPy.load(str(bundle))
        names = sorted(
            {
                game_object.m_Name
                for obj in environment.objects
                if obj.type.name == "GameObject"
                for game_object in (obj.read(),)
                if game_object.m_Name in set(targets)
            }
        )
        return {
            "bundle": bundle.name,
            "containers": sorted(environment.container),
            "names": names,
        }
    except Exception as error:
        return {
            "bundle": bundle.name,
            "containers": [],
            "names": [],
            "error": type(error).__name__,
        }


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("bundle_directory")
    parser.add_argument("bundles_json")
    parser.add_argument("route_catalog")
    parser.add_argument("prefab_catalog")
    parser.add_argument("output")
    parser.add_argument("--workers", type=int, default=8)
    args = parser.parse_args()

    payload = json.loads(Path(args.bundles_json).read_text(encoding="utf-8"))
    bundles = [
        str(Path(args.bundle_directory) / item["bundle"])
        for item in payload
        if item.get("bundle")
    ]
    targets = tuple(
        sorted(
            boss_names(
                Path(args.route_catalog),
                Path(args.prefab_catalog),
            )
        )
    )
    results = []
    with mp.Pool(args.workers) as pool:
        for result in pool.imap_unordered(
            scan,
            ((bundle, targets) for bundle in bundles),
            chunksize=1,
        ):
            results.append(result)
    Path(args.output).write_text(
        json.dumps(sorted(results, key=lambda row: row["bundle"]), ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(
        f"bundles={len(bundles)} matches="
        f"{sum(bool(row['names']) for row in results)} output={args.output}",
        flush=True,
    )


if __name__ == "__main__":
    main()
