import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
GEM_DIRECTORY = PROJECT_DIRECTORY / "assets" / "gems"
GEM_TYPES = {"fire_opal", "moonstone", "topaz", "amethyst", "jade", "pearl", "hematite"}
SIZE = 64
DETAIL = 6
RADII = (13, 19, 22, 25)
GLOW_ALPHAS = (0, 0, 60, 110)
OUTER = ((-0.86, -0.78), (0.0, -1.0), (0.86, -0.78), (0.86, 0.12), (0.52, 0.66), (0.0, 1.05), (-0.52, 0.66), (-0.86, 0.12))
INNER_SCALE = 0.52
FACET_LIGHT = (0.95, 0.82, 0.62, 0.5, 0.45, 0.62, 0.85, 1.1)


def shade(color, light):
    if light <= 1:
        return tuple(round(channel * light) for channel in color)
    return tuple(round(channel + (255 - channel) * (light - 1)) for channel in color)


def place(points, radius, scale=1.0):
    center = SIZE * DETAIL / 2
    return [(center + x * radius * scale * DETAIL, center + y * radius * scale * DETAIL) for x, y in points]


def draw_sparkle(draw, x, y, length):
    for direction in ((1, 0), (0, 1)):
        offset = [value * length * DETAIL for value in direction]
        draw.line((x * DETAIL - offset[0], y * DETAIL - offset[1], x * DETAIL + offset[0], y * DETAIL + offset[1]),
                  fill=(255, 255, 255, 235), width=DETAIL)


def draw_gem(color, quality_index):
    radius = RADII[quality_index]
    size = SIZE * DETAIL
    image = Image.new("RGBA", (size, size))
    outer, inner = place(OUTER, radius), place(OUTER, radius, INNER_SCALE)
    if GLOW_ALPHAS[quality_index]:
        ImageDraw.Draw(image).polygon(place(OUTER, radius, 1.18), fill=(*color, GLOW_ALPHAS[quality_index]))
        image = image.filter(ImageFilter.GaussianBlur(3.2 * DETAIL))
    draw = ImageDraw.Draw(image)
    base = shade(color, 0.86) if quality_index == 0 else color
    for index, light in enumerate(FACET_LIGHT):
        following = (index + 1) % len(OUTER)
        draw.polygon((outer[index], outer[following], inner[following], inner[index]), fill=(*shade(base, light), 255))
    draw.polygon(inner, fill=(*shade(base, 1.28), 255))
    draw.line([*outer, outer[0], outer[1]], fill=(*shade(base, 0.35), 255), width=round(1.4 * DETAIL), joint="curve")
    if quality_index > 0:
        glint = [(-0.34, -0.4), (-0.02, -0.46), (-0.2, -0.12)]
        draw.polygon(place(glint, radius), fill=(255, 255, 255, 225))
    if quality_index == 3:
        draw_sparkle(draw, 54, 11, 4)
        draw_sparkle(draw, 9, 49, 3)
    return image.resize((SIZE, SIZE), Image.Resampling.LANCZOS)


def main():
    rules = json.loads((PROJECT_DIRECTORY / "data" / "gems.json").read_text(encoding="utf-8"))
    for gem_type in rules["types"]:
        if gem_type["id"] not in GEM_TYPES:
            continue
        color = tuple(bytes.fromhex(gem_type["colorHex"]))
        for quality_index in range(len(rules["qualities"])):
            draw_gem(color, quality_index).save(GEM_DIRECTORY / f"gem_{gem_type['id']}_{quality_index + 1}.png")


if __name__ == "__main__":
    main()
