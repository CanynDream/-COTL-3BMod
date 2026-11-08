#!/usr/bin/env python3
"""Print serialized DifficultyData values from resources.assets."""

from __future__ import annotations

import argparse
import struct

import UnityPy


DIFFICULTY_NAMES = {
    0: "Easy",
    50: "Medium",
    100: "Hard",
    101: "ExtraHard",
}


def read_name(data: bytes) -> str | None:
    """Read MonoBehaviour.m_Name from the standard serialized header."""
    if len(data) < 32:
        return None
    length = struct.unpack_from("<I", data, 28)[0]
    if length <= 0 or length > 200 or 32 + length > len(data):
        return None
    try:
        return data[32 : 32 + length].decode("utf-8")
    except UnicodeDecodeError:
        return None


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("resources_assets")
    args = parser.parse_args()

    environment = UnityPy.load(args.resources_assets)
    rows: list[tuple[str, int, int, bool, float]] = []
    for obj in environment.objects:
        if obj.type.name != "MonoBehaviour":
            continue
        data = obj.get_raw_data()
        name = read_name(data)
        if not name or "Difficulty" not in name:
            continue

        field_offset = (32 + len(name.encode("utf-8")) + 3) & ~3
        fields = data[field_offset:]
        if len(fields) < 32:
            continue

        primary, secondary = struct.unpack_from("<ii", fields, 0)
        is_coop = bool(fields[8])
        enemy_health = struct.unpack_from("<f", fields, 28)[0]
        rows.append((name, primary, secondary, is_coop, enemy_health))

    for name, primary, secondary, is_coop, enemy_health in sorted(rows):
        print(
            f"{name:32} "
            f"primary={DIFFICULTY_NAMES.get(primary, primary):9} "
            f"secondary={DIFFICULTY_NAMES.get(secondary, secondary):9} "
            f"coop={is_coop!s:5} "
            f"enemy_health={enemy_health:.6f}"
        )


if __name__ == "__main__":
    main()
