"""Turns a delivery of generated UI art into game-ready sprites (ai/art/ORDER-01-ui.md).

Usage:  python -I tools/art/process_ui_art.py <mapping.json> <inbox dir> <output dir>

The mapping lists, for every downloaded file, what it is:
  {"source.png": {"name": "coins_pile", "size": 512}}                      one icon
  {"sheet.png":  {"sheet": ["a", "b", "c", "d"], "size": 256}}              2x2 icon sheet (TL, TR, BL, BR)
  {"art.png":    {"name": "key_art", "opaque": true, "max": 1920}}          opaque picture, kept in its aspect
  {"glass.png":  {"name": "sand_bottle_glass", "fit": [512, 800]}}          transparent, non-square
  {"pill.png":   {"name": "ui_pill", "height": 160}}                         9-slice frame, trimmed and scaled to a height

Every output has sides that are multiples of 4 (block compression). Icons are trimmed to their alpha, padded to a centred square with an even margin and scaled in premultiplied
alpha (no dark fringes). A flat magenta (#FF00FF) background is keyed out when there is no alpha. Sheets are
cut along the empty row and column nearest the middle, so an icon is never split. Prints one line per output.
"""
import json
import os
import sys

from PIL import Image

MARGIN = 0.08          # empty space on every side of an icon, as a share of the square
ALPHA_CUT = 8          # alpha at or below this counts as empty when trimming
MAGENTA_TOLERANCE = 60


def load_rgba(path):
    image = Image.open(path)
    if image.mode == "RGBA":
        return image
    image = image.convert("RGBA")
    pixels = image.load()
    width, height = image.size
    for y in range(height):
        for x in range(width):
            r, g, b, _ = pixels[x, y]
            if abs(r - 255) + g + abs(b - 255) < MAGENTA_TOLERANCE:
                pixels[x, y] = (0, 0, 0, 0)
    return image


def trim(image):
    mask = image.getchannel("A").point(lambda a: 255 if a > ALPHA_CUT else 0)
    box = mask.getbbox()
    return image.crop(box) if box else image


def scale(image, size):
    """Resizes in premultiplied alpha so transparent edges keep their colour."""
    return image.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")


def square_icon(image, size):
    image = trim(image)
    side = max(image.size)
    canvas_side = int(round(side / (1 - 2 * MARGIN)))
    canvas = Image.new("RGBA", (canvas_side, canvas_side), (0, 0, 0, 0))
    canvas.paste(image, ((canvas_side - image.width) // 2, (canvas_side - image.height) // 2))
    return scale(canvas, (size, size))


def fit_icon(image, box):
    image = trim(image)
    ratio = min(box[0] * (1 - 2 * MARGIN) / image.width, box[1] * (1 - 2 * MARGIN) / image.height)
    resized = scale(image, (max(1, round(image.width * ratio)), max(1, round(image.height * ratio))))
    canvas = Image.new("RGBA", tuple(box), (0, 0, 0, 0))
    # A plain paste onto the empty canvas: pasting with the image as its own mask would square the alpha and
    # darken soft edges (the very fringe the premultiplied scaling avoids).
    canvas.paste(resized, ((box[0] - resized.width) // 2, (box[1] - resized.height) // 2))
    return canvas


def frame(image, height):
    """A stretchable frame: trimmed to its alpha, scaled to a height, both sides rounded to multiples of 4."""
    image = trim(image)
    ratio = height / image.height
    size = (max(4, round(image.width * ratio) // 4 * 4), max(4, height // 4 * 4))
    return scale(image, size)


def empty_line(alpha, horizontal):
    """The empty column (or row) nearest the middle, or None when the icons touch."""
    width, height = alpha.size
    length = height if horizontal else width
    middle = length // 2
    for offset in range(0, length // 4):
        for line in (middle - offset, middle + offset):
            box = (0, line, width, line + 1) if horizontal else (line, 0, line + 1, height)
            if alpha.crop(box).point(lambda a: 255 if a > ALPHA_CUT else 0).getbbox() is None:
                return line
    return None


def cut_sheet(image):
    alpha = image.getchannel("A")
    x = empty_line(alpha, horizontal=False)
    y = empty_line(alpha, horizontal=True)
    if x is None or y is None:
        raise ValueError("icons touch across the middle; cannot cut the sheet safely")
    width, height = image.size
    return [image.crop(box) for box in ((0, 0, x, y), (x, 0, width, y), (0, y, x, height), (x, y, width, height))]


def main(mapping_path, inbox, output):
    with open(mapping_path, encoding="utf-8") as handle:
        mapping = json.load(handle)
    os.makedirs(output, exist_ok=True)
    for source, spec in mapping.items():
        path = os.path.join(inbox, source)
        if spec.get("opaque"):
            image = Image.open(path).convert("RGB")
            limit = spec.get("max", max(image.size))
            ratio = min(1.0, limit / max(image.size))
            # Block compression (DXT/BC, ETC) needs both sides to be multiples of 4, or Unity ships the texture raw.
            size = (int(image.width * ratio) // 4 * 4, int(image.height * ratio) // 4 * 4)
            if size != image.size:
                image = image.resize(size, Image.LANCZOS)
            outputs = [(spec["name"], image)]
        elif "sheet" in spec:
            outputs = [(name, square_icon(part, spec["size"])) for name, part in zip(spec["sheet"], cut_sheet(load_rgba(path)))]
        elif "height" in spec:
            outputs = [(spec["name"], frame(load_rgba(path), spec["height"]))]
        elif "fit" in spec:
            outputs = [(spec["name"], fit_icon(load_rgba(path), spec["fit"]))]
        else:
            outputs = [(spec["name"], square_icon(load_rgba(path), spec["size"]))]

        for name, image in outputs:
            if image.width % 4 or image.height % 4:
                raise ValueError(f"{name}: {image.width}x{image.height}; sizes in the mapping must be multiples of 4")
            target = os.path.join(output, name + ".png")
            image.save(target, optimize=True)
            print(f"{name:20} {image.size[0]}x{image.size[1]} {image.mode:4} <- {source}")


if __name__ == "__main__":
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    main(*sys.argv[1:])
