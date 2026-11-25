#!/usr/bin/env python3
"""Generate the C# Boss Lab route catalog from the 3B69 workbook."""

from __future__ import annotations

import argparse

import openpyxl


def csharp(value: str) -> str:
    return value.replace("\\", "\\\\").replace('"', '\\"')


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("workbook")
    args = parser.parse_args()

    workbook = openpyxl.load_workbook(
        args.workbook,
        read_only=False,
        data_only=True,
    )
    sheet = workbook["Boss图鉴"]
    print("            new BossRoute(")
    for row in range(7, 65):
        identifier = sheet.cell(row, 1).value
        if not identifier:
            continue

        index = int(str(identifier).split("-")[-1])
        chinese_name = csharp(str(sheet.cell(row, 5).value or ""))
        english_name = csharp(str(sheet.cell(row, 6).value or ""))
        address_key = str(sheet.cell(row, 21).value or "")
        if index in {5, 6, 7}:
            route_kind = "Scene"
            scene_name = {
                5: "Dungeon Boss Wolf",
                6: "Dungeon Boss Yngya",
                7: "Dungeon Boss 5",
            }[index]
        elif index == 25:
            route_kind = "RoomPrefab"
            scene_name = ""
        else:
            route_kind = "Prefab"
            scene_name = ""

        print(
            f'                {index}, "{chinese_name}", "{english_name}", '
            f'"{address_key}", BossRouteKind.{route_kind}, '
            f'"{scene_name}"),'
        )
    print("            };")


if __name__ == "__main__":
    main()
