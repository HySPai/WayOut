"""Render a fixed-grid bitmap font atlas (ASCII + Vietnamese) for TextMeshPro.

Every character is drawn into its own fixed-size cell. All cells share one baseline row, placed so the
tallest stacked Vietnamese capitals and the deepest descenders fit without clipping. The atlas can be
repainted by hand (Photoshop etc.) as long as each glyph stays inside its cell; the Unity tool
Tools > WayOut > Build Bitmap Font rescans the painted pixels of every cell when it builds the font asset.

Outputs (in --out-dir):
    <name>.png          power-of-two RGBA atlas
    <name>.chars.txt    characters in grid order (UTF-8, one line)
    <name>.layout.json  grid + metrics consumed by BitmapFontBuilder.cs

Example:
    python tools/font/build_font_atlas.py --out-dir Assets/_Game/Art/Fonts/Bitmap
"""

import argparse
import json
import math
import os
import struct
import sys
import tempfile
import unicodedata

from PIL import Image, ImageColor, ImageDraw, ImageFont

DEFAULT_FONT = r"D:\Git\WayOut\Library\PackageCache\com.unity.searcher@d45a78918735\Editor\Resources\FlatSkin\Font\Roboto-Bold.ttf"

VIETNAMESE_BASE = "ăâđêôơư"
TONE_VOWELS = "aăâeêioôơuưy"
TONE_MARKS = ["\u0300", "\u0309", "\u0303", "\u0301", "\u0323"]
PUNCTUATION = "…“”‘’–—•©°×÷«»"


def build_charset(extra):
    toned_lower = []
    for vowel in TONE_VOWELS:
        for mark in TONE_MARKS:
            composed = unicodedata.normalize("NFC", vowel + mark)
            if len(composed) != 1:
                raise SystemExit(f"error: '{vowel}' + U+{ord(mark):04X} has no precomposed form")
            toned_lower.append(composed)

    sequence = [chr(c) for c in range(32, 127)]
    sequence += list(VIETNAMESE_BASE)
    sequence += [c.upper() for c in VIETNAMESE_BASE]
    sequence += toned_lower
    sequence += [c.upper() for c in toned_lower]
    sequence += list(PUNCTUATION)
    sequence += list(extra)

    seen = set()
    result = []
    for ch in sequence:
        if ch in seen or ch in "\r\n\t":
            continue
        seen.add(ch)
        result.append(ch)
    return result


def read_font_tables(path):
    """Return unitsPerEm, underlinePosition and underlineThickness (font units) from the TTF/OTF tables."""
    with open(path, "rb") as handle:
        data = handle.read()
    num_tables = struct.unpack_from(">H", data, 4)[0]
    tables = {}
    for i in range(num_tables):
        tag, _, offset, _ = struct.unpack_from(">4sIII", data, 12 + i * 16)
        tables[tag.decode("latin-1")] = offset
    units_per_em = struct.unpack_from(">H", data, tables["head"] + 18)[0] if "head" in tables else 2048
    underline_position, underline_thickness = -150, 100
    if "post" in tables:
        underline_position, underline_thickness = struct.unpack_from(">hh", data, tables["post"] + 8)
    return units_per_em, underline_position, underline_thickness


def next_pow2(value):
    return 1 << max(0, math.ceil(math.log2(max(1, value))))


def glyph_signature(font, ch, stroke):
    mask = font.getmask(ch, stroke_width=stroke)
    return mask.size, bytes(mask)


def parse_args():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("--font", default=DEFAULT_FONT, help="TTF/OTF to render (read only)")
    parser.add_argument("--out-dir", required=True, help="output folder, e.g. Assets/_Game/Art/Fonts/Bitmap")
    parser.add_argument("--name", default="WayOutFont", help="output file base name")
    parser.add_argument("--size", type=int, default=56, help="glyph rendering size in px (TMP pointSize)")
    parser.add_argument("--columns", type=int, default=16, help="grid columns")
    parser.add_argument("--cell-size", type=int, default=0, help="square cell size in px (0 = auto)")
    parser.add_argument("--cell-width", type=int, default=0, help="cell width in px (0 = auto, overrides --cell-size)")
    parser.add_argument("--cell-height", type=int, default=0, help="cell height in px (0 = auto, overrides --cell-size)")
    parser.add_argument("--gap", type=int, default=3, help="minimum transparent px between ink and cell edge")
    parser.add_argument("--fill", default="#FFFFFF", help="glyph fill colour")
    parser.add_argument("--outline", default="#1E1E28", help="outline colour")
    parser.add_argument("--outline-width", type=int, default=3, help="outline width in px (0 = none)")
    parser.add_argument("--extra-advance", type=float, default=None, help="px added to every advance (default = outline width)")
    parser.add_argument("--extra-chars", default="", help="additional characters appended to the set")
    parser.add_argument("--allow-missing", action="store_true", help="skip characters the font lacks instead of failing")
    return parser.parse_args()


def main():
    for stream in (sys.stdout, sys.stderr):
        stream.reconfigure(encoding="utf-8", errors="replace")
    args = parse_args()
    if not os.path.isfile(args.font):
        raise SystemExit(f"error: font not found: {args.font}")
    if args.columns < 1 or args.size < 4 or args.gap < 2:
        raise SystemExit("error: --columns >= 1, --size >= 4 and --gap >= 2 are required (TMP samples 1 px around each glyph)")

    stroke = max(0, args.outline_width)
    extra_advance = stroke if args.extra_advance is None else args.extra_advance
    fill = ImageColor.getrgb(args.fill)[:3] + (255,)
    outline = ImageColor.getrgb(args.outline)[:3] + (255,)

    font = ImageFont.truetype(args.font, args.size)
    chars = build_charset(args.extra_chars)

    missing_signature = glyph_signature(font, "\U000F0000", 0)
    missing = [ch for ch in chars if ch != " " and glyph_signature(font, ch, 0) == missing_signature]
    if missing:
        listing = " ".join(f"{ch}(U+{ord(ch):04X})" for ch in missing)
        if not args.allow_missing:
            raise SystemExit(f"error: font lacks {len(missing)} characters: {listing}\n       use another --font or pass --allow-missing")
        print(f"warning: skipping characters missing from the font: {listing}")
        chars = [ch for ch in chars if ch not in missing]

    boxes = {ch: font.getbbox(ch, anchor="ls", stroke_width=stroke) for ch in chars if ch != " "}
    max_ascent = max(-box[1] for box in boxes.values())
    max_descent = max(box[3] for box in boxes.values())
    max_width = max(box[2] - box[0] for box in boxes.values())

    need_w = max_width + 2 * args.gap
    need_h = max_ascent + max_descent + 2 * args.gap
    cell_w = args.cell_width or args.cell_size or need_w
    cell_h = args.cell_height or args.cell_size or need_h
    if cell_w < need_w or cell_h < need_h:
        wide = [ch for ch, b in boxes.items() if b[2] - b[0] + 2 * args.gap > cell_w]
        tall = [ch for ch, b in boxes.items() if -b[1] + max_descent + 2 * args.gap > cell_h or max_ascent + b[3] + 2 * args.gap > cell_h]
        raise SystemExit(f"error: cell {cell_w}x{cell_h} is too small, need at least {need_w}x{need_h}\n"
                         f"       too wide: {''.join(wide) or '-'}  too tall: {''.join(tall) or '-'}")

    columns = args.columns
    rows = math.ceil(len(chars) / columns)
    tex_w = next_pow2(columns * cell_w)
    tex_h = next_pow2(rows * cell_h)
    if not (args.cell_width or args.cell_size):
        cell_w = tex_w // columns

    baseline_in_cell = args.gap + max_ascent + (cell_h - need_h) // 2

    ascent_px, descent_px = font.getmetrics()
    units_per_em, ul_pos, ul_thick = read_font_tables(args.font)
    em = args.size / units_per_em
    cap_height = -font.getbbox("H", anchor="ls")[1]
    x_height = -font.getbbox("x", anchor="ls")[1]

    transparent = outline[:3] + (0,)
    atlas = Image.new("RGBA", (tex_w, tex_h), transparent)
    margin = args.size * 2
    glyphs = []
    problems = []

    for index, ch in enumerate(chars):
        col, row = index % columns, index // columns
        cell_x, cell_y = col * cell_w, row * cell_h
        baseline_y = cell_y + baseline_in_cell
        advance = round(font.getlength(ch) + extra_advance, 3)

        if ch == " ":
            glyphs.append({"char": ch, "unicode": ord(ch), "cellX": cell_x, "cellY": cell_y,
                           "penX": cell_x + cell_w // 2, "baselineY": baseline_y,
                           "x": 0, "y": 0, "w": 0, "h": 0, "bearingX": 0, "bearingY": 0, "advance": advance})
            continue

        left, top, right, _ = boxes[ch]
        pen_in_cell = (cell_w - (right - left)) // 2 - left

        scratch = Image.new("RGBA", (cell_w + 2 * margin, cell_h + 2 * margin), transparent)
        ImageDraw.Draw(scratch, "RGBA").text((margin + pen_in_cell, margin + baseline_in_cell), ch, font=font, anchor="ls",
                                             fill=fill, stroke_width=stroke, stroke_fill=outline)
        ink = scratch.getchannel("A").getbbox()
        if ink is None:
            problems.append(f"{ch}(U+{ord(ch):04X}) rendered no pixels")
            continue
        inner = (margin + args.gap, margin + args.gap, margin + cell_w - args.gap, margin + cell_h - args.gap)
        if ink[0] < inner[0] or ink[1] < inner[1] or ink[2] > inner[2] or ink[3] > inner[3]:
            problems.append(f"{ch}(U+{ord(ch):04X}) ink {ink} exceeds cell interior {inner}")

        atlas.alpha_composite(scratch.crop((margin, margin, margin + cell_w, margin + cell_h)), (cell_x, cell_y))

        pen_x = cell_x + pen_in_cell
        rect_x, rect_y = cell_x + ink[0] - margin, cell_y + ink[1] - margin
        rect_w, rect_h = ink[2] - ink[0], ink[3] - ink[1]
        glyphs.append({"char": ch, "unicode": ord(ch), "cellX": cell_x, "cellY": cell_y, "penX": pen_x, "baselineY": baseline_y,
                       "x": rect_x, "y": rect_y, "w": rect_w, "h": rect_h,
                       "bearingX": rect_x - pen_x, "bearingY": baseline_y - rect_y, "advance": advance})

    if problems:
        raise SystemExit("error: clipping detected\n  " + "\n  ".join(problems))

    space_advance = next(g["advance"] for g in glyphs if g["char"] == " ")
    layout = {
        "version": 1,
        "fontFile": os.path.basename(args.font),
        "textureWidth": tex_w,
        "textureHeight": tex_h,
        "cellWidth": cell_w,
        "cellHeight": cell_h,
        "columns": columns,
        "rows": rows,
        "baselineFromTop": baseline_in_cell,
        "pointSize": args.size,
        "unitsPerEm": units_per_em,
        "ascent": ascent_px + stroke,
        "descent": descent_px + stroke,
        "lineHeight": ascent_px + descent_px + 2 * stroke,
        "capHeight": cap_height,
        "xHeight": x_height,
        "underlineOffset": round(ul_pos * em, 3),
        "underlineThickness": round(max(1.0, ul_thick * em), 3),
        "tabWidth": space_advance,
        "outlineWidth": stroke,
        "gap": args.gap,
        "glyphs": glyphs,
    }

    os.makedirs(args.out_dir, exist_ok=True)
    targets = {
        "png": os.path.join(args.out_dir, f"{args.name}.png"),
        "chars": os.path.join(args.out_dir, f"{args.name}.chars.txt"),
        "layout": os.path.join(args.out_dir, f"{args.name}.layout.json"),
    }
    staged = {}
    try:
        for key, path in targets.items():
            fd, temp = tempfile.mkstemp(dir=args.out_dir, suffix=".tmp")
            os.close(fd)
            staged[key] = temp
        atlas.save(staged["png"], format="PNG", optimize=True)
        with open(staged["chars"], "w", encoding="utf-8", newline="") as handle:
            handle.write("".join(chars))
        with open(staged["layout"], "w", encoding="utf-8", newline="\n") as handle:
            json.dump(layout, handle, ensure_ascii=False, indent=1)
        for key, path in targets.items():
            os.replace(staged[key], path)
    finally:
        for temp in staged.values():
            if os.path.exists(temp):
                os.remove(temp)

    print(f"{len(chars)} chars, cell {cell_w}x{cell_h}, grid {columns}x{rows}, atlas {tex_w}x{tex_h}, baseline {baseline_in_cell}px from cell top")
    for path in targets.values():
        print(f"  wrote {path}")


if __name__ == "__main__":
    sys.exit(main())
