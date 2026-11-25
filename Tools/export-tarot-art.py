#!/usr/bin/env python3
"""Export every official Tarot card face from the installed game."""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import struct
import subprocess
import sys
import tempfile
from datetime import datetime
from pathlib import Path

import UnityPy
from PIL import Image


ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / "Cult Of The Lamb_Data"
ASSETS = DATA / "resources.assets"
ASSEMBLY = DATA / "Managed" / "Assembly-CSharp.dll"
DNSPY = ROOT / "ModDev" / "Tools" / "dnSpyEx" / "dnSpy.Console.exe"
SPINE_INSPECTOR = ROOT / "ModDev" / ".scratch" / "InspectSpineCards.exe"
OUTPUT = ROOT / "ModDev" / "Tarot"
EVIDENCE = ROOT / "ModDev" / "outputs" / "Tarot1.0"


class Cursor:
    def __init__(self, data: bytes, offset: int = 0) -> None:
        self.data = data
        self.offset = offset

    def align(self, width: int = 4) -> None:
        self.offset = (self.offset + width - 1) & ~(width - 1)

    def read(self, size: int) -> bytes:
        value = self.data[self.offset : self.offset + size]
        if len(value) != size:
            raise ValueError(
                f"read past end at {self.offset}: wanted {size}, got {len(value)}"
            )
        self.offset += size
        return value

    def u32(self) -> int:
        return struct.unpack("<I", self.read(4))[0]

    def i32(self) -> int:
        return struct.unpack("<i", self.read(4))[0]

    def string(self) -> str:
        self.align()
        length = self.i32()
        if length < 0 or length > 10_000_000:
            raise ValueError(
                f"invalid string length {length} at {self.offset - 4}"
            )
        value = self.read(length).decode("utf-8")
        self.align()
        return value


def sha256_bytes(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest().upper()


def sha256_file(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as stream:
        for chunk in iter(lambda: stream.read(1024 * 1024), b""):
            digest.update(chunk)
    return digest.hexdigest().upper()


def run_decompiler(type_name: str) -> str:
    creation_flags = getattr(subprocess, "CREATE_NO_WINDOW", 0)
    result = subprocess.run(
        [
            str(DNSPY),
            "--no-color",
            "--spaces",
            "2",
            "-t",
            type_name,
            str(ASSEMBLY),
        ],
        check=False,
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        creationflags=creation_flags,
    )
    if result.returncode:
        raise RuntimeError(
            f"dnSpy failed for {type_name}: {result.stderr.strip()}"
        )
    return result.stdout


def parse_enum_names(source: str) -> list[str]:
    match = re.search(
        r"public enum Card\s*\{(.*?)\bCount\b",
        source,
        re.S,
    )
    if not match:
        raise RuntimeError("TarotCards.Card enum not found")
    return re.findall(
        r"(?m)^\s*([A-Za-z][A-Za-z0-9_]*),?\s*$",
        match.group(1),
    )


def parse_skins(source: str) -> dict[str, str]:
    start = source.find("public static string Skin(")
    end = source.find("public static bool GetTarotIsDLC", start)
    if start < 0 or end <= start:
        raise RuntimeError("TarotCards.Skin method not found")
    body = source[start:end]
    return {
        match.group(1): match.group(2)
        for match in re.finditer(
            r'case TarotCards\.Card\.([A-Za-z0-9_]+):\s*'
            r'return "([^"]*)";',
            body,
            re.S,
        )
    }


def parse_all_trinkets(source: str) -> list[str]:
    match = re.search(
        r"AllTrinkets\s*=\s*new List<TarotCards\.Card>\s*\{(.*?)\n\s*\};",
        source,
        re.S,
    )
    if not match:
        raise RuntimeError("DataManager.AllTrinkets list not found")
    return re.findall(
        r"TarotCards\.Card\.([A-Za-z0-9_]+)",
        match.group(1),
    )


def parse_atlas(path: Path) -> dict[str, dict[str, object]]:
    frames: dict[str, dict[str, object]] = {}
    current: dict[str, object] | None = None
    for raw_line in path.read_text(encoding="utf-8").splitlines():
        line = raw_line.strip()
        if not line:
            current = None
            continue
        if raw_line and not raw_line.startswith((" ", "\t")) and ":" not in line:
            current = {}
            frames[line] = current
            continue
        if current is None or ":" not in line:
            continue
        key, value = (part.strip() for part in line.split(":", 1))
        if key == "rotate":
            current[key] = value == "true"
        elif key in {"xy", "size", "orig", "offset"}:
            current[key] = tuple(
                int(part.strip()) for part in value.split(",")
            )
        elif key == "index":
            current[key] = int(value)
    return frames


def parse_skin_fronts(path: Path) -> dict[str, str]:
    fronts: dict[str, str] = {}
    skin: str | None = None
    for line in path.read_text(encoding="utf-8").splitlines():
        if line.startswith("SKIN "):
            skin = line[5:]
            continue
        if skin and line.startswith("  slot=Card Front"):
            match = line.rsplit("\tpath=", 1)
            if len(match) == 2 and match[1]:
                fronts[skin] = match[1]
    return fronts


def parse_tarot_localization(resources: Path) -> dict[str, dict[str, str]]:
    environment = UnityPy.load(str(resources))
    source = None
    for item in environment.objects:
        if item.type.name != "MonoBehaviour":
            continue
        raw = item.get_raw_data()
        if b"TarotCards/Hearts1/Name" in raw:
            source = raw
            break
    if source is None:
        raise RuntimeError("Tarot localization object not found")

    cursor = Cursor(source)
    cursor.read(12)
    cursor.u32()
    cursor.read(12)
    cursor.string()
    cursor.u32()
    cursor.u32()
    cursor.u32()
    term_count = cursor.i32()

    terms: dict[str, dict[str, str]] = {}
    for _ in range(term_count):
        term = cursor.string()
        cursor.i32()
        language_count = cursor.i32()
        languages = [cursor.string() for _ in range(language_count)]
        flag_count = cursor.i32()
        cursor.read(flag_count)
        cursor.align()
        touch_count = cursor.i32()
        for _ in range(touch_count):
            cursor.string()

        match = re.fullmatch(r"TarotCards/([^/]+)/Name", term)
        if match:
            terms[match.group(1)] = {
                "zh": languages[10] if len(languages) > 10 else "",
                "en": languages[3] if len(languages) > 3 else "",
            }
    return terms


def extract_weapon_card(
    resources: Path,
    temp_directory: Path,
) -> tuple[Path, Path, Path, dict[str, object]]:
    environment = UnityPy.load(str(resources))
    assets: dict[str, object] = {}
    texture_obj = None

    for item in environment.objects:
        if item.type.name == "TextAsset":
            asset = item.read()
            name = getattr(asset, "m_Name", "")
            if name in {"WeaponCard.skel", "WeaponCard.atlas"}:
                data = asset.m_Script
                if isinstance(data, str):
                    data = data.encode("utf-8", errors="surrogateescape")
                path = temp_directory / name
                path.write_bytes(data)
                assets[name] = {
                    "pathId": item.path_id,
                    "bytes": len(data),
                    "sha256": sha256_bytes(data),
                }
        elif item.type.name == "Texture2D":
            asset = item.read()
            if getattr(asset, "m_Name", "") == "WeaponCard":
                texture_obj = item
                assets["WeaponCard.png"] = {
                    "pathId": item.path_id,
                    "width": asset.image.width,
                    "height": asset.image.height,
                }

    if set(assets) != {"WeaponCard.skel", "WeaponCard.atlas", "WeaponCard.png"}:
        raise RuntimeError(f"Unexpected WeaponCard assets: {sorted(assets)}")
    if texture_obj is None:
        raise RuntimeError("WeaponCard texture object not found")

    texture_path = temp_directory / "WeaponCard.png"
    texture_obj.read().image.save(texture_path, format="PNG")
    assets["WeaponCard.png"]["sha256"] = sha256_file(texture_path)
    return (
        temp_directory / "WeaponCard.skel",
        temp_directory / "WeaponCard.atlas",
        texture_path,
        assets,
    )


def extract_skin_fronts(skeleton_path: Path, destination: Path) -> Path:
    creation_flags = getattr(subprocess, "CREATE_NO_WINDOW", 0)
    result = subprocess.run(
        [str(SPINE_INSPECTOR), str(skeleton_path)],
        check=False,
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        creationflags=creation_flags,
    )
    if result.returncode:
        raise RuntimeError(
            f"Spine inspection failed: {result.stderr.strip()}"
        )
    destination.write_text(result.stdout, encoding="utf-8")
    return destination


def crop_face(
    atlas_image: Image.Image,
    frame: dict[str, object],
) -> Image.Image:
    x, y = frame["xy"]
    stored_width, stored_height = frame["size"]
    original_width, original_height = frame["orig"]
    offset_x, offset_y = frame["offset"]

    image = atlas_image.crop(
        (x, y, x + stored_width, y + stored_height)
    ).convert("RGBA")
    if frame["rotate"]:
        image = image.transpose(Image.Transpose.ROTATE_90_CLOCKWISE)

    if image.size != (original_width, original_height):
        canvas = Image.new("RGBA", (original_width, original_height))
        top = original_height - offset_y - image.height
        canvas.alpha_composite(image, (offset_x, top))
        image = canvas
    return image


def validate_filename(name: str) -> None:
    if not name:
        raise RuntimeError("Chinese Tarot name is empty")
    if any(character in name for character in '<>:"/\\|?*'):
        raise RuntimeError(f"Chinese Tarot name has an invalid filename: {name!r}")
    if name.endswith((" ", ".")):
        raise RuntimeError(f"Chinese Tarot name has an invalid suffix: {name!r}")


def validate_uncompressed_png(path: Path) -> None:
    data = path.read_bytes()
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        raise RuntimeError(f"Invalid PNG signature: {path.name}")

    offset = 8
    idat = bytearray()
    while offset < len(data):
        length = struct.unpack(">I", data[offset : offset + 4])[0]
        chunk_type = data[offset + 4 : offset + 8]
        chunk_data = data[offset + 8 : offset + 8 + length]
        offset += 12 + length
        if chunk_type == b"IDAT":
            idat.extend(chunk_data)
        elif chunk_type == b"IEND":
            break

    if len(idat) < 6 or idat[:2] != b"\x78\x01":
        raise RuntimeError(f"PNG is not using uncompressed zlib data: {path.name}")

    position = 2
    bit_offset = 0

    def read_bits(count: int) -> int:
        nonlocal position, bit_offset
        value = 0
        for bit in range(count):
            if position >= len(idat) - 4:
                raise RuntimeError(f"Truncated PNG stream: {path.name}")
            value |= ((idat[position] >> bit_offset) & 1) << bit
            bit_offset += 1
            if bit_offset == 8:
                bit_offset = 0
                position += 1
        return value

    while True:
        final = read_bits(1)
        block_type = read_bits(2)
        if block_type != 0:
            raise RuntimeError(
                f"PNG uses compressed Deflate blocks: {path.name}"
            )
        if bit_offset:
            bit_offset = 0
            position += 1
        if position + 4 > len(idat) - 4:
            raise RuntimeError(f"Truncated stored block: {path.name}")
        length = struct.unpack("<H", idat[position : position + 2])[0]
        inverse = struct.unpack("<H", idat[position + 2 : position + 4])[0]
        position += 4
        if length ^ inverse != 0xFFFF:
            raise RuntimeError(f"Invalid stored block length: {path.name}")
        position += length
        if final:
            break


def verify_output(
    cards: list[dict[str, object]],
    output_directory: Path,
) -> dict[str, object]:
    files = sorted(output_directory.glob("*"))
    png_files = sorted(output_directory.glob("*.png"))
    if len(files) != len(png_files):
        extra = [path.name for path in files if path.suffix.lower() != ".png"]
        raise RuntimeError(f"Unexpected non-PNG files in output: {extra}")
    if len(png_files) != len(cards):
        raise RuntimeError(
            f"Expected {len(cards)} PNG files, found {len(png_files)}"
        )

    expected = {f"{card['zhName']}.png": card for card in cards}
    actual = {path.name for path in png_files}
    if actual != set(expected):
        raise RuntimeError(
            "PNG filename mismatch: "
            f"missing={sorted(set(expected) - actual)}, "
            f"extra={sorted(actual - set(expected))}"
        )

    transparent_images = 0
    verified_cards = []
    for card in cards:
        path = output_directory / f"{card['zhName']}.png"
        with Image.open(path) as image:
            if image.format != "PNG":
                raise RuntimeError(f"Not a PNG: {path.name}")
            if image.mode != "RGBA":
                raise RuntimeError(f"Not RGBA: {path.name} ({image.mode})")
            if image.size != (card["width"], card["height"]):
                raise RuntimeError(
                    f"Size mismatch for {path.name}: "
                    f"{image.size} != {(card['width'], card['height'])}"
                )
            alpha = image.getchannel("A")
            alpha_min, alpha_max = alpha.getextrema()
            alpha_data = (
                alpha.get_flattened_data()
                if hasattr(alpha, "get_flattened_data")
                else alpha.getdata()
            )
            transparent_pixels = sum(1 for value in alpha_data if value == 0)
            if transparent_pixels == 0:
                raise RuntimeError(
                    f"No transparent background pixels: {path.name}"
                )
            transparent_images += 1
            raw_pixels_sha256 = sha256_bytes(image.tobytes())
        validate_uncompressed_png(path)
        verified_cards.append(
            {
                "enum": card["enum"],
                "zhName": card["zhName"],
                "enName": card.get("enName", ""),
                "skin": card.get("skin", ""),
                "atlasFrame": card.get("atlasFrame", ""),
                "file": path.name,
                "bytes": path.stat().st_size,
                "width": card["width"],
                "height": card["height"],
                "alphaMin": alpha_min,
                "alphaMax": alpha_max,
                "transparentPixels": transparent_pixels,
                "compression": "Deflate stored (no compression)",
                "rawPixelsSha256": raw_pixels_sha256,
                "fileSha256": sha256_file(path),
            }
        )

    return {
        "pngFiles": len(png_files),
        "uniqueFilenames": len(actual),
        "transparentImages": transparent_images,
        "verifiedCards": verified_cards,
    }


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument(
        "--verify-only",
        action="store_true",
        help="Verify the manifest against existing PNG files.",
    )
    args = parser.parse_args()

    for required in (ASSETS, ASSEMBLY, DNSPY, SPINE_INSPECTOR):
        if not required.is_file():
            raise FileNotFoundError(required)

    tarot_source = run_decompiler("TarotCards")
    data_source = run_decompiler("DataManager")
    enum_names = parse_enum_names(tarot_source)
    skin_by_enum = parse_skins(tarot_source)
    all_trinkets = parse_all_trinkets(data_source)
    official = set(all_trinkets)
    cards_in_enum_order = [
        enum_name for enum_name in enum_names if enum_name in official
    ]
    if len(enum_names) != 104:
        raise RuntimeError(f"Expected 104 enum values, found {len(enum_names)}")
    if len(all_trinkets) != 85 or len(set(all_trinkets)) != 85:
        raise RuntimeError(
            f"Expected 85 unique official cards, found {len(all_trinkets)}"
        )
    if len(cards_in_enum_order) != 85:
        raise RuntimeError(
            "Official cards are not fully represented in the enum"
        )

    localized = parse_tarot_localization(ASSETS)
    OUTPUT.mkdir(parents=True, exist_ok=True)
    EVIDENCE.mkdir(parents=True, exist_ok=True)
    manifest_path = EVIDENCE / "Tarot1.0.manifest.json"

    if args.verify_only:
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        result = verify_output(manifest["cards"], OUTPUT)
        report = {
            "generatedAt": datetime.now().astimezone().isoformat(
                timespec="seconds"
            ),
            "mode": "verify-only",
            "assetInputs": manifest["assetInputs"],
            "counts": {
                "enumValues": len(enum_names),
                "officialCards": len(all_trinkets),
                "pngFiles": result["pngFiles"],
                "uniqueFilenames": result["uniqueFilenames"],
                "transparentImages": result["transparentImages"],
            },
            "cards": result["verifiedCards"],
        }
        (EVIDENCE / "Tarot1.0.verify.json").write_text(
            json.dumps(report, ensure_ascii=False, indent=2),
            encoding="utf-8",
        )
        print(
            json.dumps(
                {
                    "verified": True,
                    "pngFiles": result["pngFiles"],
                    "transparentImages": result["transparentImages"],
                },
                ensure_ascii=False,
            )
        )
        return

    with tempfile.TemporaryDirectory(
        prefix="tarot1.0-",
        dir=EVIDENCE,
    ) as temporary:
        temporary_path = Path(temporary)
        skeleton, atlas_path, texture_path, asset_inputs = (
            extract_weapon_card(ASSETS, temporary_path)
        )
        skins_path = extract_skin_fronts(
            skeleton,
            temporary_path / "skins.txt",
        )
        atlas_frames = parse_atlas(atlas_path)
        skin_fronts = parse_skin_fronts(skins_path)
        atlas_image = Image.open(texture_path).convert("RGBA")

        cards: list[dict[str, object]] = []
        used_names: dict[str, str] = {}
        for enum_name in cards_in_enum_order:
            skin = skin_by_enum.get(enum_name, "")
            if not skin:
                raise RuntimeError(f"Official card has no skin: {enum_name}")
            front = skin_fronts.get(skin)
            if not front or front not in atlas_frames:
                raise RuntimeError(
                    f"No Card Front for {enum_name}: skin={skin!r}, "
                    f"front={front!r}"
                )
            names = localized.get(enum_name, {})
            zh_name = names.get("zh", "")
            en_name = names.get("en", "")
            validate_filename(zh_name)
            if zh_name in used_names:
                raise RuntimeError(
                    f"Duplicate Chinese filename: {zh_name!r} "
                    f"({used_names[zh_name]}, {enum_name})"
                )
            used_names[zh_name] = enum_name

            image = crop_face(atlas_image, atlas_frames[front])
            output_path = OUTPUT / f"{zh_name}.png"
            image.save(
                output_path,
                format="PNG",
                compress_level=0,
                optimize=False,
            )
            cards.append(
                {
                    "enum": enum_name,
                    "zhName": zh_name,
                    "enName": en_name,
                    "skin": skin,
                    "atlasFrame": front,
                    "width": image.width,
                    "height": image.height,
                }
            )

    verification = verify_output(cards, OUTPUT)
    manifest = {
        "task": "Tarot1.0",
        "generatedAt": datetime.now().astimezone().isoformat(
            timespec="seconds"
        ),
        "assetInputs": {
            "resources.assets": {
                "path": str(ASSETS.relative_to(ROOT)),
                "bytes": ASSETS.stat().st_size,
                "sha256": sha256_file(ASSETS),
            },
            "Assembly-CSharp.dll": {
                "path": str(ASSEMBLY.relative_to(ROOT)),
                "bytes": ASSEMBLY.stat().st_size,
                "sha256": sha256_file(ASSEMBLY),
            },
            "WeaponCard": asset_inputs,
        },
        "counts": {
            "enumValues": len(enum_names),
            "officialCards": len(all_trinkets),
            "pngFiles": verification["pngFiles"],
            "uniqueFilenames": verification["uniqueFilenames"],
            "transparentImages": verification["transparentImages"],
        },
        "cards": verification["verifiedCards"],
    }
    manifest_path.write_text(
        json.dumps(manifest, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(
        json.dumps(
            {
                "officialCards": len(all_trinkets),
                "pngFiles": verification["pngFiles"],
                "transparentImages": verification["transparentImages"],
                "manifest": str(manifest_path),
            },
            ensure_ascii=False,
        )
    )


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    main()
