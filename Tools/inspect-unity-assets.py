#!/usr/bin/env python3
"""Print Unity object names matching a regular expression."""

from __future__ import annotations

import argparse
import re
from collections.abc import Iterable

import UnityPy


def _name(obj: object) -> str:
    try:
        return getattr(obj.read(), "m_Name", "") or ""
    except Exception:
        return ""


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("asset")
    parser.add_argument("pattern")
    parser.add_argument(
        "--types",
        nargs="*",
        default=["GameObject", "MonoBehaviour", "Transform", "RectTransform"],
    )
    args = parser.parse_args()

    pattern = re.compile(args.pattern, re.IGNORECASE)
    environment = UnityPy.load(args.asset)
    for obj in environment.objects:
        if args.types and obj.type.name not in args.types:
            continue
        name = _name(obj)
        if pattern.search(name):
            print(obj.path_id, obj.type.name, name)


if __name__ == "__main__":
    main()
