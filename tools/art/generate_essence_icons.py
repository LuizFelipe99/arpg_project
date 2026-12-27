import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
ESSENCES_DIRECTORY = PROJECT_DIRECTORY / "assets" / "essences"
ICON_SIZE = 64
SUPERSAMPLE = 4
OUTLINE_COLOR = (24, 20, 30, 255)
SYMBOL_COLOR = (236, 236, 240, 255)

ESSENCES = {
    "anchor": {"base": (104, 150, 214), "symbol": "anchor"},
    "mutation": {"base": (110, 210, 96), "symbol": "cycle"},
    "ascension": {"base": (255, 112, 64), "symbol": "arrow_up"},
    "bond": {"base": (62, 190, 164), "symbol": "link"},
}


def shade(color, factor):
    return tuple(max(0, min(255, round(channel * factor))) for channel in color) + (255,)


def scaled(points):
    return [(x * SUPERSAMPLE, y * SUPERSAMPLE) for x, y in points]


def draw_glow(base_color):
    glow = Image.new("RGBA", (ICON_SIZE, ICON_SIZE), (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse((10, 10, 54, 54), fill=base_color + (120,))
    return glow.filter(ImageFilter.GaussianBlur(7))


def draw_crystal(draw, base_color):
    top, left, right, bottom, middle = (32, 6), (14, 30), (50, 30), (32, 58), (32, 30)
    draw.polygon(scaled([top, left, bottom, right]), fill=OUTLINE_COLOR)
    inset_top, inset_left, inset_right, inset_bottom = (32, 10), (17.5, 30), (46.5, 30), (32, 54)
    draw.polygon(scaled([inset_top, inset_left, middle]), fill=shade(base_color, 1.35))
    draw.polygon(scaled([inset_top, middle, inset_right]), fill=shade(base_color, 1.05))
    draw.polygon(scaled([inset_left, inset_bottom, middle]), fill=shade(base_color, 0.8))
    draw.polygon(scaled([middle, inset_bottom, inset_right]), fill=shade(base_color, 0.58))
    draw.polygon(scaled([(27, 15), (30, 12), (24, 22)]), fill=(255, 255, 255, 140))


def draw_line(draw, points, width):
    draw.line(scaled(points), fill=SYMBOL_COLOR, width=width * SUPERSAMPLE, joint="curve")


def draw_anchor(draw):
    draw_line(draw, [(32, 22), (32, 44)], 3)
    draw_line(draw, [(26, 27), (38, 27)], 3)
    draw.ellipse(scaled([(29.5, 16.5), (34.5, 21.5)]), outline=SYMBOL_COLOR, width=2 * SUPERSAMPLE)
    draw.arc(scaled([(23, 32), (41, 47)]), start=20, end=160, fill=SYMBOL_COLOR, width=3 * SUPERSAMPLE)
    draw.polygon(scaled([(21.5, 38), (25.5, 36.5), (24.5, 41)]), fill=SYMBOL_COLOR)
    draw.polygon(scaled([(42.5, 38), (38.5, 36.5), (39.5, 41)]), fill=SYMBOL_COLOR)


def draw_cycle(draw):
    draw.arc(scaled([(23, 21), (41, 39)]), start=200, end=340, fill=SYMBOL_COLOR, width=3 * SUPERSAMPLE)
    draw.arc(scaled([(23, 21), (41, 39)]), start=20, end=160, fill=SYMBOL_COLOR, width=3 * SUPERSAMPLE)
    draw.polygon(scaled([(39.5, 21.5), (44.5, 27.5), (37, 28)]), fill=SYMBOL_COLOR)
    draw.polygon(scaled([(24.5, 38.5), (19.5, 32.5), (27, 32)]), fill=SYMBOL_COLOR)


def draw_arrow_up(draw):
    draw_line(draw, [(32, 44), (32, 24)], 4)
    draw.polygon(scaled([(32, 15), (41.5, 26), (22.5, 26)]), fill=SYMBOL_COLOR)
    draw_line(draw, [(25, 48), (39, 48)], 2)


def draw_link(draw):
    draw.ellipse(scaled([(21, 23), (35, 37)]), outline=SYMBOL_COLOR, width=3 * SUPERSAMPLE)
    draw.ellipse(scaled([(29, 23), (43, 37)]), outline=SYMBOL_COLOR, width=3 * SUPERSAMPLE)


SYMBOLS = {"anchor": draw_anchor, "cycle": draw_cycle, "arrow_up": draw_arrow_up, "link": draw_link}


def create_icon(name):
    settings = ESSENCES[name]
    icon = draw_glow(settings["base"])
    large = Image.new("RGBA", (ICON_SIZE * SUPERSAMPLE, ICON_SIZE * SUPERSAMPLE), (0, 0, 0, 0))
    draw = ImageDraw.Draw(large)
    draw_crystal(draw, settings["base"])
    SYMBOLS[settings["symbol"]](draw)
    icon.alpha_composite(large.resize((ICON_SIZE, ICON_SIZE), Image.LANCZOS))
    output_path = ESSENCES_DIRECTORY / f"essence_{name}.png"
    icon.save(output_path)
    print(f"ícone {output_path.name}")


if __name__ == "__main__":
    for essence_name in sys.argv[1:] or ESSENCES:
        create_icon(essence_name)
