#!/usr/bin/env python3
"""Dump serialized MonoBehaviour fields for selected GameObjects."""

from __future__ import annotations

import argparse
import json
import re
from pathlib import Path
from typing import Any

import UnityPy


def game_object_names(
    environment: UnityPy.environment.Environment,
) -> dict[int, str]:
    names: dict[int, str] = {}
    for obj in environment.objects:
        if obj.type.name != "GameObject":
            continue
        try:
            names[obj.path_id] = str(obj.read().m_Name)
        except Exception:
            continue
    return names


def scalar_tree(value: Any) -> Any:
    if isinstance(value, dict):
        return {
            str(key): scalar_tree(child)
            for key, child in value.items()
        }
    if isinstance(value, (list, tuple)):
        return [scalar_tree(child) for child in value]
    if isinstance(value, (str, int, float, bool)) or value is None:
        return value
    return str(value)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("bundle")
    parser.add_argument("name_pattern")
    parser.add_argument("output")
    args = parser.parse_args()

    pattern = re.compile(args.name_pattern, re.IGNORECASE)
    environment = UnityPy.load(args.bundle)
    names = game_object_names(environment)
    records = []
    for obj in environment.objects:
        if obj.type.name != "MonoBehaviour":
            continue
        try:
            tree = obj.read_typetree()
        except Exception:
            continue
        go_id = int(
            (tree.get("m_GameObject") or {}).get("m_PathID", 0)
        )
        go_name = names.get(go_id, "")
        if not pattern.search(go_name):
            continue
        records.append(
            {
                "path_id": obj.path_id,
                "game_object_path_id": go_id,
                "game_object_name": go_name,
                "tree": scalar_tree(tree),
            }
        )

    Path(args.output).write_text(
        json.dumps(records, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(
        f"objects={len(records)} output={args.output}",
        flush=True,
    )


if __name__ == "__main__":
    main()
