#!/usr/bin/env python3
"""Summarize boss-like objects and scripts in selected room bundles."""

from __future__ import annotations

import argparse
import json
import multiprocessing as mp
import re
from typing import Any
from pathlib import Path

import UnityPy

_SCRIPT_CLASSES: dict[str, dict[int, str]] = {}
_BOSS_KEYS: dict[str, dict[str, object]] = {}


def collect_guids(value: Any, result: set[str]) -> None:
    if isinstance(value, str):
        lowered = value.lower()
        if len(lowered) == 32 and all(
            char in "0123456789abcdef" for char in lowered
        ):
            result.add(lowered)
    elif isinstance(value, dict):
        for child in value.values():
            collect_guids(child, result)
    elif isinstance(value, (list, tuple)):
        for child in value:
            collect_guids(child, result)


def script_classes(path: str) -> dict[int, str]:
    if path not in _SCRIPT_CLASSES:
        scripts = UnityPy.load(path)
        classes = {}
        for source in scripts.objects:
            if source.type.name != "MonoScript":
                continue
            tree = source.read_typetree()
            classes[source.path_id] = str(tree.get("m_ClassName", ""))
        _SCRIPT_CLASSES[path] = classes
    return _SCRIPT_CLASSES[path]


def scan(
    args: tuple[str, str, dict[str, dict[str, object]]],
) -> dict[str, object]:
    bundle_text, script_bundle, boss_keys = args
    bundle = Path(bundle_text)
    try:
        classes = script_classes(script_bundle)

        environment = UnityPy.load(str(bundle))
        guids: set[str] = set()
        for source in environment.objects:
            try:
                collect_guids(source.read_typetree(), guids)
            except Exception:
                continue
        boss_matches = [
            boss_keys[key]
            for key in sorted(guids)
            if key in boss_keys
        ]
        object_names = sorted(
            {
                game_object.m_Name
                for obj in environment.objects
                if obj.type.name == "GameObject"
                for game_object in (obj.read(),)
                if (
                    game_object.m_Name.startswith(("Enemy ", "Boss "))
                    or "Miniboss" in game_object.m_Name
                    or "MiniBoss" in game_object.m_Name
                )
            }
        )
        behavior_classes = sorted(
            {
                classes.get(
                    (
                        source.read_typetree().get("m_Script") or {}
                    ).get("m_PathID", 0),
                    "",
                )
                for source in environment.objects
                if source.type.name == "MonoBehaviour"
            }
            - {
                "",
                "Health",
                "StateMachine",
                "Seeker",
                "ShowHPBar",
                "DropLootOnDeath",
                "DropLootOnHit",
                "SpawnDeadBodyOnDeath",
                "SpawnParticlesOnDeath",
                "SpineEventListener",
                "HeadDirectionManager",
            }
        )
        behavior_classes = [
            value
            for value in behavior_classes
            if any(
                word in value
                for word in (
                    "Boss",
                    "Miniboss",
                    "MiniBoss",
                    "Guardian",
                    "Dorry",
                    "Brogy",
                    "LambKing",
                    "Jailer",
                    "Doogler",
                    "Lightning",
                    "WarriorTrio",
                )
            )
        ]
        return {
            "bundle": bundle.name,
            "containers": sorted(environment.container),
            "names": object_names,
            "classes": behavior_classes,
            "boss_matches": boss_matches,
        }
    except Exception as error:
        return {
            "bundle": bundle.name,
            "containers": [],
            "names": [],
            "classes": [],
            "boss_matches": [],
            "error": type(error).__name__,
        }


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("bundle_directory")
    parser.add_argument("bundles_json")
    parser.add_argument("script_bundle")
    parser.add_argument("route_catalog")
    parser.add_argument("prefab_catalog")
    parser.add_argument("output")
    parser.add_argument("--workers", type=int, default=6)
    args = parser.parse_args()

    route_source = Path(args.route_catalog).read_text(encoding="utf-8-sig")
    routes = {
        match.group(2): {
            "index": int(match.group(1)),
            "english": match.group(2),
            "key": match.group(3),
        }
        for match in re.finditer(
            r'new\s+BossRoute\(\s*(\d+)\s*,\s*"[^"]*"\s*,'
            r'\s*"([^"]*)"\s*,\s*"([^"]*)"',
            route_source,
            re.MULTILINE,
        )
    }
    prefab_payload = json.loads(
        Path(args.prefab_catalog).read_text(encoding="utf-8")
    )
    _BOSS_KEYS.update(
        {
            str(item["key"]).lower(): {
                "index": int(route["index"]),
                "english": route["english"],
                "key": str(item["key"]).lower(),
                "prefab": str(item.get("path", "")),
            }
            for item in prefab_payload
            for route in [
                routes.get(
                    next(
                        (
                            english
                            for english, candidate in routes.items()
                            if candidate["key"] == str(item["key"]).lower()
                        ),
                        "",
                    ),
                    {},
                )
            ]
            if route
        }
    )
    payload = json.loads(Path(args.bundles_json).read_text(encoding="utf-8"))
    bundles = [
        str(Path(args.bundle_directory) / item["bundle"])
        for item in payload
        if item.get("bundle")
    ]
    results = []
    with mp.Pool(args.workers) as pool:
        for result in pool.imap_unordered(
            scan,
            (
                (bundle, args.script_bundle, _BOSS_KEYS)
                for bundle in bundles
            ),
            chunksize=1,
        ):
            results.append(result)
    Path(args.output).write_text(
        json.dumps(
            sorted(results, key=lambda row: row["bundle"]),
            ensure_ascii=False,
            indent=2,
        ),
        encoding="utf-8",
    )
    print(f"bundles={len(bundles)} output={args.output}", flush=True)


if __name__ == "__main__":
    main()
