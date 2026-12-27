import math
import random
import sys
from pathlib import Path

from pixel_canvas import (
    EMBER, IRON, MOSS, OUTLINE, STONE, WOOD,
    PixelCanvas, dither, ellipse_value, preview, ramp, rgba,
)

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
SPRITES_DIRECTORY = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals" / "sprites"

EARTH = ((50, 32, 28), (82, 54, 42), (116, 80, 60), (150, 108, 80), (184, 140, 106), (214, 176, 140))
BASALT = ((26, 22, 28), (44, 38, 44), (64, 56, 62), (88, 78, 84), (116, 104, 108), (150, 138, 140))
ROOF_BASALT = ((40, 24, 26), (66, 38, 38), (96, 56, 52), (128, 78, 70), (160, 104, 90), (192, 136, 116))
TEMPLE = ((22, 52, 56), (34, 80, 82), (52, 112, 110), (80, 146, 140), (122, 184, 174), (176, 222, 210))
CITADEL = ((34, 48, 92), (52, 76, 136), (80, 112, 176), (122, 156, 212), (170, 200, 238), (226, 240, 255))
AQUA = ((20, 90, 96), (40, 160, 160), (100, 226, 210), (210, 255, 246))
FROST = ((60, 110, 170), (110, 170, 230), (180, 226, 255), (240, 252, 255))
LAVA = ((120, 30, 16), (200, 64, 20), (246, 124, 30), (255, 190, 70), (255, 236, 160))
FLAME = ((170, 50, 20), (240, 110, 30), (255, 186, 60), (255, 244, 190))


def draw_cave():
    canvas = PixelCanvas(48, 40)
    generator = random.Random(5)
    canvas.shadow(24, 38.5, 22, 1.8)
    for x in range(48):
        for y in range(40):
            mound = ellipse_value(x, y, 24, 40, 22.5, 37)
            if mound > 1:
                continue
            boulder_row = (y + (x // 7) * 3) // 6
            boulder_x = (x + boulder_row * 4) % 8
            edge = boulder_x in (0, 7) or (y + (x // 7) * 3) % 6 == 0
            light = 3.2 - x / 48 * 1.6 - (y / 40) * 0.6 + (0.6 if boulder_x in (1, 2) else 0)
            color = ramp(EARTH, dither(x, y, light - (1.4 if edge else 0)))
            canvas.put(x, y, color)
    for x in range(48):
        for y in range(40):
            mouth = ellipse_value(x, y, 24, 40, 12.5, 26)
            if mouth > 1:
                continue
            depth = 1 - mouth
            glow = max(0, (y - 26) / 14) * depth
            if glow > 0.35:
                canvas.put(x, y, ramp(EMBER, min(3, glow * 4)))
            elif mouth > 0.82:
                canvas.put(x, y, rgba(EARTH[0]))
            else:
                canvas.put(x, y, rgba((18, 12, 14)))
    for tooth_x, length in ((15, 6), (19, 8), (24, 5), (28, 8), (32, 6)):
        top = round(40 - 26 * math.sqrt(max(0, 1 - ((tooth_x + 0.5 - 24) / 12.5) ** 2)))
        for step in range(length):
            width = 1 if step > length - 3 else 2
            for offset in range(width):
                canvas.put(tooth_x + offset, top + step, ramp(STONE, 4.4 - step * 0.3 - offset))
    for _ in range(14):
        x = generator.randrange(6, 42)
        y = generator.randrange(6, 24)
        if canvas.get(x, y)[3] and ellipse_value(x, y, 24, 40, 13.5, 27) > 1:
            canvas.put(x, y, ramp(MOSS, generator.randrange(3)))
    canvas.outline()
    return canvas


def draw_gate(palette, glow):
    canvas = PixelCanvas(48, 40)
    canvas.shadow(24, 38.5, 22, 1.6)
    for x in range(3, 45):
        for y in range(36, 39):
            canvas.put(x, y, ramp(palette, 2.6 - (y - 36) * 0.7 - x / 90))
    for x in range(5, 43):
        for y in range(9, 36):
            canvas.put(x, y, ramp(palette, 1.6 - x / 80 - (0.5 if (y + (x // 6) % 2 * 3) % 6 == 0 else 0)))
    for left in (5, 37):
        for x in range(left, left + 6):
            for y in range(8, 36):
                fluting = (x - left) in (1, 4)
                canvas.put(x, y, ramp(palette, 3.8 - (x - left) * 0.45 - (0.8 if fluting else 0)))
        for x in range(left - 1, left + 7):
            canvas.put(x, 8, ramp(palette, 4.6))
            canvas.put(x, 35, ramp(palette, 2.2))
    for x in range(2, 46):
        height = round(7 - abs(x - 24) / 24 * 6)
        for y in range(8 - height, 9):
            canvas.put(x, y, ramp(palette, 3.6 - (y < 8 - height + 1) * -0.8 - x / 70))
    for x in range(2, 46):
        canvas.put(x, 9, ramp(palette, 2))
    for x in range(14, 35):
        for y in range(14, 36):
            arch = ellipse_value(x, y, 24.5, 36, 10.5, 22)
            if arch > 1:
                continue
            swirl = math.sin(math.atan2(y - 28, x - 24.5) * 3 + math.hypot(x - 24.5, y - 28) * 0.6)
            level = 1.2 + (1 - arch) * 1.8 + swirl * 0.5
            canvas.put(x, y, ramp(glow, dither(x, y, level)))
    for x in range(13, 36):
        for y in range(13, 36):
            arch = ellipse_value(x, y, 24.5, 36, 11.5, 23)
            inner = ellipse_value(x, y, 24.5, 36, 10.5, 22)
            if arch <= 1 < inner:
                canvas.put(x, y, ramp(palette, 4.2 - (x > 24) * 1.2))
    for x in (12, 24, 36):
        canvas.put(x, 4 + (x == 24) * -1, ramp(glow, 3))
    canvas.outline()
    return canvas


def draw_torch():
    canvas = PixelCanvas(16, 16)
    for y in range(9, 16):
        canvas.put(7, y, ramp(WOOD, 3.4 - (y > 13)))
        canvas.put(8, y, ramp(WOOD, 2.2 - (y > 13)))
    for x in range(5, 11):
        canvas.put(x, 8, ramp(IRON, 3.6 - (x > 8)))
        canvas.put(x, 9, ramp(IRON, 2.2 - (x > 8) * 0.8))
    canvas.put(5, 7, ramp(IRON, 3))
    canvas.put(10, 7, ramp(IRON, 2))
    flame = ((7, 2, 3), (8, 2, 2), (6, 3, 1), (7, 3, 3), (8, 3, 3), (9, 3, 1), (6, 4, 2), (7, 4, 3),
             (8, 4, 3), (9, 4, 2), (6, 5, 1), (7, 5, 2), (8, 5, 3), (9, 5, 1), (6, 6, 0), (7, 6, 1), (8, 6, 1), (9, 6, 0),
             (7, 1, 1))
    for x, y, level in flame:
        canvas.put(x, y, ramp(FLAME, level))
    canvas.outline()
    return canvas


def draw_lava_pool():
    canvas = PixelCanvas(64, 34)
    generator = random.Random(9)
    for x in range(64):
        for y in range(34):
            angle = math.atan2(y - 17, x - 32)
            rim_wobble = 0.16 * math.sin(angle * 3 + 0.6) + 0.1 * math.sin(angle * 7 + 1.9)
            lava_wobble = 0.22 * math.sin(angle * 4 + 2.2) + 0.12 * math.sin(angle * 9)
            rim = ellipse_value(x, y, 32, 17, 31, 16)
            if rim > 0.86 + rim_wobble:
                continue
            lava = ellipse_value(x, y, 32, 16.5, 24, 10.5)
            if lava > 0.9 + lava_wobble:
                facing = -((x - 32) / 31 + (y - 17) / 16)
                canvas.put(x, y, ramp(BASALT, dither(x, y, 2.4 + facing * 0.9 + (0.6 if (x + y) % 5 == 0 else 0))))
                continue
            flow = math.sin(x * 0.35 + math.sin(y * 0.6) * 2) + math.cos(y * 0.5 - x * 0.12)
            level = 2.2 + flow * 0.8 + (1 - lava) * 1.2
            canvas.put(x, y, ramp(LAVA, dither(x, y, level)))
    for _ in range(7):
        x = generator.randrange(14, 50)
        y = generator.randrange(10, 24)
        if ellipse_value(x, y, 32, 16.5, 22, 9) > 1:
            continue
        for dx in range(generator.randint(2, 4)):
            canvas.put(x + dx, y, ramp(BASALT, 2 - (dx == 0)))
            canvas.put(x + dx, y + 1, ramp(BASALT, 1))
    for x, y in ((24, 14), (38, 19), (31, 12), (44, 15)):
        canvas.put(x, y, ramp(LAVA, 4))
    canvas.outline()
    return canvas


def draw_basalt_house():
    canvas = PixelCanvas(64, 56)
    canvas.shadow(32, 54.5, 28, 1.6)
    for x in range(6, 58):
        for y in range(28, 54):
            block = ((x + ((y - 28) // 5 % 2) * 4) % 8 == 0) or (y - 28) % 5 == 0
            light = 3.0 - (x - 6) / 52 * 1.4 - (y - 28) / 26 * 0.5
            canvas.put(x, y, ramp(BASALT, dither(x, y, light - (1.3 if block else 0))))
    for x, y_top, y_bottom in ((14, 34, 40), (46, 34, 40)):
        for dx in range(6):
            for y in range(y_top, y_bottom):
                warm = 3 - (y - y_top) * 0.35 - (dx > 2) * 0.4
                canvas.put(x + dx, y, ramp(FLAME, warm) if dx not in (0, 5) and y not in (y_top, y_bottom - 1) else ramp(BASALT, 0.6))
        for y in range(y_top, y_bottom):
            canvas.put(x + 2, y, ramp(BASALT, 0.8))
    for x in range(28, 37):
        for y in range(38, 54):
            plank = (x - 28) % 3 == 0
            canvas.put(x, y, ramp(WOOD, 2.2 - plank * 0.8 - (x > 33) * 0.4))
    canvas.put(35, 46, ramp(FLAME, 3))
    for row in range(28):
        y = 27 - row
        half = 30 - row * 0.85
        for x in range(round(32 - half), round(32 + half)):
            tile_row = row // 4
            seam = (x + tile_row * 3) % 6 == 0 or row % 4 == 0
            light = 3.2 - (x - (32 - half)) / (half * 2) * 1.6 + row * 0.03
            canvas.put(x, y, ramp(ROOF_BASALT, dither(x, y, light - (1.2 if seam else 0))))
    for x in range(2, 62):
        canvas.put(x, 27, ramp(ROOF_BASALT, 1))
    for x, y in ((18, 16), (19, 17), (19, 18), (44, 12), (45, 13), (40, 20), (41, 21)):
        canvas.put(x, y, ramp(EMBER, 2))
    canvas.outline()
    return canvas


SPRITES = {
    "cave": draw_cave,
    "gate_temple": lambda: draw_gate(TEMPLE, AQUA),
    "gate_citadel": lambda: draw_gate(CITADEL, FROST),
    "torch": draw_torch,
    "lava_pool": draw_lava_pool,
    "house_basalt": draw_basalt_house,
}


def main(preview_scale):
    for name, draw in SPRITES.items():
        canvas = draw()
        canvas.save(SPRITES_DIRECTORY / f"{name}.png")
        print(f"arte {name}.png {canvas.width}x{canvas.height}")
        if preview_scale > 0:
            preview(canvas.image, Path("/tmp") / f"scenery_{name}.png", preview_scale)


if __name__ == "__main__":
    main(int(sys.argv[1]) if len(sys.argv) > 1 else 0)
