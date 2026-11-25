#!/usr/bin/env python3
"""Export the seven weapon sprites displayed by the 3BMod test room."""

from __future__ import annotations

import csv
from pathlib import Path

import UnityPy
from PIL import Image


GAME_DATA = Path(__file__).resolve().parents[2] / "Cult Of The Lamb_Data"
RESOURCES_ASSET = GAME_DATA / "resources.assets"
ATLAS_BUNDLE = (
    GAME_DATA
    / "StreamingAssets"
    / "aa"
    / "StandaloneWindows64"
    / "cb6c235e6b422e75dcbb560045e4e105.bundle"
)
OUTPUT_DIRECTORY = (
    Path(__file__).resolve().parents[1]
    / "outputs"
    / "TESTROOM-WEAPON-WORLD-SPRITES"
)

WEAPONS = (
    ("01_剑_Sword.png", "Sword", "Weapon_Sword"),
    ("02_匕首_Dagger.png", "Dagger", "Weapon_Dagger"),
    ("03_斧_Axe.png", "Axe", "Weapon_Axe"),
    ("04_锤_Hammer.png", "Hammer", "Weapon_Hammer"),
    ("05_拳套_Gauntlet.png", "Gauntlet", "Weapon_Gauntlet"),
    ("06_锁链_Chain.png", "Chain", "Weapon_Chain"),
    ("07_枪_Blunderbuss.png", "Blunderbuss", "Weapon_Blunderbuss"),
)


def find_sprite(environment: UnityPy.Environment, name: str) -> UnityPy.classes.Sprite:
    for obj in environment.objects:
        if obj.type.name != "Sprite":
            continue
        sprite = obj.read()
        if sprite.m_Name == name:
            return sprite
    raise LookupError(f"Sprite {name!r} was not found.")


def find_atlas(environment: UnityPy.Environment, name: str) -> UnityPy.classes.SpriteAtlas:
    for obj in environment.objects:
        if obj.type.name != "SpriteAtlas":
            continue
        atlas = obj.read()
        if atlas.m_Name == name:
            return atlas
    raise LookupError(f"SpriteAtlas {name!r} was not found.")


def export_world_sprite(
    sprite: UnityPy.classes.Sprite,
    atlas: UnityPy.classes.SpriteAtlas,
) -> tuple[
    Image.Image,
    str,
    tuple[float, float, float, float],
    tuple[int, int, int, int] | None,
    tuple[int, int, int, int] | None,
]:
    atlas_data = next(
        value
        for key, value in atlas.m_RenderDataMap
        if key == sprite.m_RenderDataKey
    )
    texture = atlas_data.texture.deref_parse_as_object()
    source_image = texture.image
    rectangle = atlas_data.textureRect
    x = rectangle.x
    y = source_image.height - rectangle.y - rectangle.height
    cropped = source_image.crop(
        (
            x,
            y,
            x + rectangle.width,
            y + rectangle.height,
        )
    )

    if atlas_data.settingsRaw & 1:
        packing_rotation = (atlas_data.settingsRaw >> 2) & 0xF
        if packing_rotation == 1:
            cropped = cropped.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        elif packing_rotation == 2:
            cropped = cropped.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
        elif packing_rotation == 3:
            cropped = cropped.transpose(Image.Transpose.ROTATE_180)
        elif packing_rotation == 4:
            cropped = cropped.transpose(Image.Transpose.ROTATE_270)

    cropped = cropped.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
    bbox = cropped.getbbox()
    alpha_bbox = cropped.getchannel("A").getbbox() if cropped.mode == "RGBA" else None
    return cropped, texture.m_Name, (x, y, rectangle.width, rectangle.height), bbox, alpha_bbox


def main() -> None:
    OUTPUT_DIRECTORY.mkdir(parents=True, exist_ok=True)
    resources = UnityPy.load(str(RESOURCES_ASSET))
    atlas_environment = UnityPy.load(str(ATLAS_BUNDLE))
    atlas = find_atlas(atlas_environment, "WeaponsIcons")

    exported: list[Image.Image] = []
    manifest_rows: list[list[object]] = []
    for filename, equipment_type, sprite_name in WEAPONS:
        sprite = find_sprite(resources, sprite_name)
        (
            image,
            texture_name,
            rectangle,
            bbox,
            alpha_bbox,
        ) = export_world_sprite(sprite, atlas)
        output_path = OUTPUT_DIRECTORY / filename
        image.save(output_path, format="PNG", optimize=True)
        exported.append(image)
        manifest_rows.append(
            [
                equipment_type,
                sprite_name,
                filename,
                image.width,
                image.height,
                image.mode,
                texture_name,
                ",".join(f"{value:.3f}" for value in rectangle),
                ",".join(str(value) for value in bbox) if bbox else "",
                ",".join(str(value) for value in alpha_bbox) if alpha_bbox else "",
            ]
        )
        print(
            f"{filename}: {image.width}x{image.height} {image.mode}; "
            f"sprite={sprite_name}; texture={texture_name}"
        )

    cell_width = max(image.width for image in exported) + 16
    cell_height = max(image.height for image in exported) + 16
    sheet = Image.new(
        "RGBA",
        (cell_width * len(exported), cell_height),
        (0, 0, 0, 0),
    )
    for index, image in enumerate(exported):
        sheet.alpha_composite(
            image,
            (
                index * cell_width + (cell_width - image.width) // 2,
                (cell_height - image.height) // 2,
            ),
        )
    sheet_path = OUTPUT_DIRECTORY / "00_七把基础武器装备总览.png"
    sheet.save(sheet_path, format="PNG", optimize=True)
    print(f"{sheet_path.name}: {sheet.width}x{sheet.height} {sheet.mode}")

    manifest_path = OUTPUT_DIRECTORY / "manifest.csv"
    with manifest_path.open("w", encoding="utf-8-sig", newline="") as manifest:
        writer = csv.writer(manifest)
        writer.writerow(
            [
                "EquipmentType",
                "UnitySprite",
                "File",
                "Width",
                "Height",
                "Mode",
                "AtlasTexture",
                "TextureRectX,Y,W,H",
                "OpaqueBBox",
                "AlphaBBox",
            ]
        )
        writer.writerows(manifest_rows)
    print(f"manifest: {manifest_path}")


if __name__ == "__main__":
    main()
