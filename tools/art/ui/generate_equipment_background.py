import math
import random
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUTPUT = Path(__file__).resolve().parents[3] / "assets" / "ui" / "equipment_background.png"
SIZE = (428, 280)
SCALE = 4
RUNE_COUNT = 20
STEEL = (64, 107, 140)
PORTAL = (127, 220, 255)


def create_backdrop(width, height):
    x, y = np.meshgrid(np.arange(width), np.arange(height))
    distance = np.hypot((x - width / 2) / width, (y - height / 2) / height)
    glow = np.clip(1 - distance / 0.62, 0, 1)[..., None] ** 1.5
    colors = np.array((5, 11, 19)) + glow * np.array((16, 46, 72))
    return Image.fromarray(colors.astype(np.uint8)).convert("RGBA")


def find_point(center, radius, angle):
    return center[0] + radius * math.sin(angle), center[1] - radius * math.cos(angle)


def draw_circle(brush, center, radius, color, width):
    brush.ellipse(
        (center[0] - radius, center[1] - radius, center[0] + radius, center[1] + radius), outline=color, width=width)


def draw_ring(layer, center):
    brush = ImageDraw.Draw(layer)
    outer, inner = 128 * SCALE, 104 * SCALE
    draw_circle(brush, center, outer, (*STEEL, 150), SCALE)
    draw_circle(brush, center, inner, (*STEEL, 150), SCALE)
    generator = random.Random(29)
    corners = [(across, along) for across in (-1, 0, 1) for along in (-1, 0, 1)]
    for index in range(RUNE_COUNT):
        angle = math.tau * index / RUNE_COUNT
        edge = angle + math.pi / RUNE_COUNT
        brush.line([find_point(center, inner, edge), find_point(center, outer, edge)], (*STEEL, 120), SCALE)
        strokes = [((-1, 0), (1, 0))] + [tuple(generator.sample(corners, 2)) for _ in range(3)]
        for stroke in strokes:
            points = [
                find_point(center, (116 + across * 5) * SCALE, angle + along * 0.035) for across, along in stroke]
            brush.line(points, (*PORTAL, 120), round(1.3 * SCALE))


def draw_frame(picture):
    brush = ImageDraw.Draw(picture)
    width, height = picture.size
    cut, inset = 10 * SCALE, SCALE
    outline = [
        (inset + cut, inset), (width - inset - cut, inset), (width - inset, inset + cut),
        (width - inset, height - inset - cut), (width - inset - cut, height - inset),
        (inset + cut, height - inset), (inset, height - inset - cut), (inset, inset + cut)]
    mask = Image.new("L", picture.size)
    ImageDraw.Draw(mask).polygon(outline, fill=255)
    brush.line([*outline, outline[0]], (*STEEL, 255), round(1.5 * SCALE), joint="curve")
    picture.putalpha(mask)


def main():
    width, height = SIZE[0] * SCALE, SIZE[1] * SCALE
    picture = create_backdrop(width, height)
    ring = Image.new("RGBA", picture.size)
    draw_ring(ring, (width / 2, height / 2))
    picture.alpha_composite(ring.filter(ImageFilter.GaussianBlur(3 * SCALE)))
    picture.alpha_composite(ring)
    draw_frame(picture)
    picture.resize((SIZE[0] * 2, SIZE[1] * 2), Image.LANCZOS).save(OUTPUT)


if __name__ == "__main__":
    main()
