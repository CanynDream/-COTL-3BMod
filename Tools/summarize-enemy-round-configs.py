#!/usr/bin/env python3
"""Dump serialized EnemyRoundsRandom configurations from selected bundles."""

from __future__ import annotations

import argparse
import json
import multiprocessing as mp
from pathlib import Path

import UnityPy

_SCRIPT_CLASSES: dict[str, dict[int, str]] = {}


def script_classes(path: str) -> dict[int, str]:
    if path not in _SCRIPT_CLASSES:
        environment = UnityPy.load(path)
        classes = {}
        for source in environment.objects:
            if source.type.name != "MonoScript":
                continue
            tree = source.read_typetree()
            classes[source.path_id] = str(tree.get("m_ClassName", ""))
        _SCRIPT_CLASSES[path] = classes
    return _SCRIPT_CLASSES[path]


def scan(args: tuple[str, str, tuple[str, ...]]) -> dict[str, object]:
    bundle_path, script_bundle, containers = args
    classes = script_classes(script_bundle)
    environment = UnityPy.load(bundle_path)
    rounds = []
    for source in environment.objects:
        if source.type.name != "MonoBehaviour":
            continue
        try:
            tree = source.read_typetree()
        except Exception:
            continue
        script = tree.get("m_Script") or {}
        if classes.get(script.get("m_PathID", 0), "") != "EnemyRoundsRandom":
            continue
        rounds.append(
            {
                "component": source.path_id,
                "tree": tree,
            }
        )
    return {
        "bundle": Path(bundle_path).name,
        "containers": list(containers),
        "rounds": rounds,
    }


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("bundle_directory")
    parser.add_argument("bundle_index")
    parser.add_argument("script_bundle")
    parser.add_argument("output")
    parser.add_argument("--workers", type=int, default=6)
    args = parser.parse_args()

    payload = json.loads(Path(args.bundle_index).read_text(encoding="utf-8"))
    tasks = [
        (
            str(Path(args.bundle_directory) / row["bundle"]),
            args.script_bundle,
            tuple(row.get("paths", [])),
        )
        for row in payload
    ]
    results = []
    with mp.Pool(args.workers) as pool:
        results = list(pool.imap_unordered(scan, tasks, chunksize=1))
    Path(args.output).write_text(
        json.dumps(results, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(
        f"bundles={len(tasks)} configs="
        f"{sum(len(row['rounds']) for row in results)} output={args.output}"
    )


if __name__ == "__main__":
    main()
