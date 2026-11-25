#!/usr/bin/env python3
"""Add Boss Lab command columns to the 3B69 workbook."""

from __future__ import annotations

import argparse
from copy import copy
from pathlib import Path

import openpyxl


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("input")
    parser.add_argument("output")
    args = parser.parse_args()

    workbook = openpyxl.load_workbook(
        args.input,
        read_only=False,
        data_only=False,
    )
    if workbook.sheetnames != [
        "Boss图鉴",
        "推荐方案",
        "资源审计",
        "数据说明",
    ]:
        raise RuntimeError(
            "Unexpected 3B69 worksheets: " +
            repr(workbook.sheetnames))

    sheet = workbook["Boss图鉴"]
    images_before = len(sheet._images)
    sheet["W6"] = "测试指令序号"
    sheet["X6"] = "Boss指令"
    sheet["Y6"] = "测试路线"
    sheet["W6"]._style = copy(sheet["A6"]._style)
    sheet["X6"]._style = copy(sheet["A6"]._style)
    sheet["Y6"]._style = copy(sheet["A6"]._style)

    expected = 0
    for row in range(7, 65):
        identifier = sheet.cell(row, 1).value
        if not identifier:
            continue
        command_index = int(str(identifier).split("-")[-1])
        expected += 1
        if command_index != expected:
            raise RuntimeError(
                f"Non-contiguous BOSS numbering at row {row}: "
                f"{identifier}")

        sequence = f"{command_index:02d}"
        sheet.cell(row, 23, sequence)._style = copy(
            sheet.cell(row, 1)._style
        )
        sheet.cell(row, 24, f"boss {sequence}")._style = copy(
            sheet.cell(row, 1)._style
        )
        route = (
            "原生场景"
            if command_index in {5, 6, 7}
            else "原生房间Prefab"
            if command_index == 25
            else "Boss隔离测试台"
        )
        sheet.cell(row, 25, route)._style = copy(
            sheet.cell(row, 1)._style
        )
        sheet.cell(row, 23).alignment = copy(
            sheet.cell(row, 1).alignment
        )
        sheet.cell(row, 24).alignment = copy(
            sheet.cell(row, 1).alignment
        )
        sheet.cell(row, 25).alignment = copy(
            sheet.cell(row, 1).alignment
        )

    if expected != 58:
        raise RuntimeError(
            f"Expected 58 BOSS rows, found {expected}")

    sheet.column_dimensions["W"].width = 16
    sheet.column_dimensions["X"].width = 14
    sheet.column_dimensions["Y"].width = 20
    output = Path(args.output)
    output.parent.mkdir(parents=True, exist_ok=True)
    workbook.save(output)

    print(
        f"Added Boss Lab command columns for {expected} rows; "
        f"images={images_before}."
    )


if __name__ == "__main__":
    main()
