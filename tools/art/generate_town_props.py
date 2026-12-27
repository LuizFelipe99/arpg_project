import math
import sys
from pathlib import Path

from pixel_canvas import (
    EMBER, IRON, MOSS, OUTLINE, RUNE, STONE, STRAW, WATER, WOOD, CLOTH_RED,
    PixelCanvas, dither, ellipse_bottom, ellipse_value, preview, ramp, rgba,
)

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
SPRITES_DIRECTORY = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals" / "sprites"


def stone_level(x, y, left, right, base):
    across = (x - left) / max(1, right - left)
    return base + 1.2 * (0.5 - across)


def draw_fountain():
    canvas = PixelCanvas(40, 32)
    center_x, center_y = 20, 17
    rim_x, rim_y = 18.5, 7.5
    water_x, water_y = 14.5, 5.2
    wall_height = 5
    canvas.shadow(center_x, 29.5, 19, 2.5)
    for x in range(40):
        bottom = ellipse_bottom(x, center_x, center_y, rim_x, rim_y)
        if bottom is None:
            continue
        top_row = math.floor(bottom)
        for y in range(top_row, top_row + wall_height + 1):
            level = stone_level(x, y, 1, 38, 2.2) - (0.9 if y >= top_row + wall_height - 1 else 0)
            is_mortar = y == top_row + 2 or (x + (0 if y < top_row + 2 else 2)) % 5 == 0
            color = ramp(STONE, dither(x, y, level - (1.1 if is_mortar else 0)))
            canvas.put(x, y, color)
    for x in range(40):
        for y in range(32):
            outer = ellipse_value(x, y, center_x, center_y, rim_x, rim_y)
            inner = ellipse_value(x, y, center_x, center_y, water_x, water_y)
            if outer > 1 or inner <= 1:
                continue
            angle = math.atan2((y + 0.5 - center_y) / rim_y, (x + 0.5 - center_x) / rim_x)
            light = 3.4 - 1.3 * math.sin(angle + math.pi / 4) * -1
            is_joint = round(angle / (math.tau / 14) * 4) % 4 == 0 and outer < 0.92
            edge = 0.8 if inner < 1.35 else 0
            canvas.put(x, y, ramp(STONE, dither(x, y, light - edge - (1 if is_joint else 0))))
    for x in range(40):
        for y in range(32):
            inner = ellipse_value(x, y, center_x, center_y, water_x, water_y)
            if inner > 1:
                continue
            depth = (y + 0.5 - (center_y - water_y)) / (water_y * 2)
            level = 1.0 + depth * 1.8
            ring = math.sqrt(ellipse_value(x, y, center_x, center_y + 1, water_x, water_y))
            if abs(ring - 0.55) < 0.06 or abs(ring - 0.82) < 0.05:
                level += 1.1
            canvas.put(x, y, ramp(WATER, dither(x, y, level)))
    for x, y in ((12, 16), (13, 16), (27, 19), (24, 21), (14, 20)):
        canvas.put(x, y, rgba(WATER[5]))
    for x in range(18, 22):
        for y in range(7, 19):
            level = 3.6 - (x - 18) * 0.9
            if y in (11, 15):
                level -= 1
            canvas.put(x, y, ramp(STONE, level))
    for x in range(14, 26):
        for y in range(4, 10):
            bowl = ellipse_value(x, y, center_x, 7, 6.5, 2.6)
            water = ellipse_value(x, y, center_x, 6.6, 4.5, 1.4)
            if bowl > 1:
                continue
            if water <= 1:
                canvas.put(x, y, ramp(WATER, 3 + (x < center_x)))
            else:
                canvas.put(x, y, ramp(STONE, 4 - (y > 7) * 1.4 - (x > center_x + 2) * 0.8))
    for step in range(9):
        for side in (-1, 1):
            x = round(center_x + side * (5.5 + step * 0.45)) - (1 if side < 0 else 0)
            y = 8 + step
            canvas.put(x, y, ramp(WATER, 4 if step % 3 else 5))
    for x, y in ((13, 17), (14, 18), (26, 17), (25, 18), (19, 18), (20, 19)):
        canvas.put(x, y, rgba(WATER[5]))
    for x, y in ((4, 15), (5, 15), (5, 16), (33, 19), (34, 18), (8, 22), (31, 24), (32, 24)):
        canvas.put(x, y, ramp(MOSS, 1 + (x + y) % 2))
    canvas.outline()
    return canvas


def draw_anvil(canvas, left, top):
    rows = (
        (left - 4, left + 14, 3.8),
        (left - 2, left + 14, 3.0),
        (left + 1, left + 13, 2.2),
        (left + 4, left + 10, 2.0),
        (left + 4, left + 10, 1.6),
        (left + 2, left + 12, 1.6),
        (left + 1, left + 13, 1.0),
    )
    for row_index, (row_left, row_right, level) in enumerate(rows):
        for x in range(row_left, row_right + 1):
            shade = level - (0.7 if x > row_right - 3 else 0) + (0.6 if x < row_left + 2 and row_index < 2 else 0)
            canvas.put(x, top + row_index, ramp(IRON, shade))
    for x in range(left - 1, left + 13):
        canvas.put(x, top, ramp(IRON, 5 if x % 5 else 4))


def draw_workbench():
    canvas = PixelCanvas(44, 32)
    canvas.shadow(22, 30.5, 21, 2)
    for x in range(3, 41):
        for y in range(16, 21):
            grain = 0.45 * math.sin(x * 0.7 + y * 2.9) - (1.4 if y == 20 else 0) - (0.6 if y == 19 else 0)
            canvas.put(x, y, ramp(WOOD, dither(x, y, 3.4 + grain - (x - 3) / 50)))
    for x in range(3, 41):
        canvas.put(x, 16, ramp(WOOD, 5 if x % 9 else 4))
    for x in (12, 26):
        for y in range(17, 20):
            canvas.put(x, y, ramp(WOOD, 2))
    for left in (5, 35):
        for x in range(left, left + 4):
            for y in range(21, 30):
                canvas.put(x, y, ramp(WOOD, 3 - (x - left) * 0.7 - (y > 27) * 0.7))
    for x in range(9, 35):
        canvas.put(x, 25, ramp(WOOD, 2.6))
        canvas.put(x, 26, ramp(WOOD, 1.4))
    draw_anvil(canvas, 16, 9)
    for x in range(17, 25):
        canvas.put(x, 8, ramp(EMBER, 2 + (x % 3 == 0)))
    canvas.put(20, 7, ramp(EMBER, 3))
    for x, y in ((18, 5), (21, 3), (24, 6), (16, 4), (26, 2), (22, 1)):
        canvas.put(x, y, ramp(EMBER, 2 + (y % 2)))
    for step in range(9):
        canvas.put(35 - step // 2, 7 + step, ramp(WOOD, 4 - step % 2))
    for x in range(32, 39):
        for y in range(2, 7):
            canvas.put(x, y, ramp(IRON, 4.4 - (y - 2) * 0.7 - (x > 36) * 0.9))
    for x in range(5, 10):
        for y in range(10, 16):
            liquid = y >= 12
            palette = ((20, 70, 80), (34, 120, 130), (80, 190, 190), (180, 240, 230))
            canvas.put(x, y, ramp(palette, 2.8 - (x - 5) * 0.45) if liquid else ramp(WOOD, 3 - (x > 7)))
    canvas.put(6, 12, rgba((220, 255, 250)))
    for x in range(36, 40):
        for y in range(12, 16):
            canvas.put(x, y, ramp(IRON, 2.4 + (y == 12) * 1.2 - (x == 39) * 0.8))
    canvas.outline()
    return canvas


def draw_training_dummy():
    canvas = PixelCanvas(18, 25)
    canvas.shadow(9, 23.5, 6, 1.5)
    for y in range(16, 23):
        for x in range(8, 10):
            canvas.put(x, y, ramp(WOOD, 3.4 - (x - 8) * 1.2 - (y > 20) * 0.8))
    for x in range(5, 13):
        canvas.put(x, 22, ramp(WOOD, 2.4 - (x > 9) * 0.8))
    for x in range(1, 17):
        canvas.put(x, 9, ramp(WOOD, 4 - (x > 12) * 0.8))
        canvas.put(x, 10, ramp(WOOD, 2.6 - (x > 12) * 0.8))
    for x in (0, 1, 16, 17):
        for y in (8, 9, 10, 11):
            if (x + y) % 2 == 0:
                canvas.put(x, y, ramp(STRAW, 4 - (x > 9)))
    for x in range(4, 15):
        for y in range(7, 18):
            body = ellipse_value(x, y, 9, 12.5, 5, 5.4)
            if body > 1:
                continue
            light = 3.8 - (x - 4) * 0.22 - (y - 7) * 0.1 - (0.8 if body > 0.75 and x > 9 else 0)
            canvas.put(x, y, ramp(STRAW, dither(x, y, light)))
    for x, y in ((5, 10), (6, 13), (12, 9), (13, 14), (7, 16), (11, 16)):
        canvas.put(x, y, ramp(STRAW, 1.6))
    for x in range(5, 14):
        canvas.put(x, 8, ramp(WOOD, 1.6))
        canvas.put(x, 16, ramp(WOOD, 1.6))
    for x in range(6, 13):
        for y in range(10, 16):
            distance = math.sqrt((x + 0.5 - 9.5) ** 2 + (y + 0.5 - 12.5) ** 2)
            if distance < 3.2:
                ring = int(distance * 1.25) % 2 == 0
                canvas.put(x, y, ramp(CLOTH_RED, 2.6 - (x > 10) * 0.7) if ring else ramp(STRAW, 5 - (x > 10)))
    for x in range(5, 14):
        for y in range(0, 8):
            head = ellipse_value(x, y, 9.5, 3.8, 3.8, 3.4)
            if head <= 1:
                canvas.put(x, y, ramp(STRAW, dither(x, y, 4.2 - (x - 5) * 0.32 - y * 0.12)))
    for x, y in ((7, 3), (8, 4), (8, 2), (7, 5), (11, 2), (12, 3), (11, 4)):
        canvas.put(x, y, ramp(WOOD, 1))
    for x in range(8, 12):
        canvas.put(x, 6, ramp(WOOD, 1.4))
    canvas.outline()
    return canvas


def draw_waypoint(is_active):
    canvas = PixelCanvas(34, 22)
    center_x, center_y = 17, 9.5
    radius_x, radius_y = 16, 8
    rune_colors = RUNE if is_active else ((46, 44, 60), (64, 62, 80), (90, 88, 108), (120, 118, 138))
    for x in range(34):
        bottom = ellipse_bottom(x, center_x, center_y, radius_x, radius_y)
        if bottom is None:
            continue
        for y in range(math.floor(bottom), math.floor(bottom) + 4):
            level = 1.6 - (x - 1) / 32 * 1.0 - (1 if y >= math.floor(bottom) + 3 else 0)
            mortar = (x + (y % 2) * 3) % 6 == 0
            canvas.put(x, y, ramp(STONE, level - (1 if mortar else 0)))
    for x in range(34):
        for y in range(22):
            value = ellipse_value(x, y, center_x, center_y, radius_x, radius_y)
            if value > 1:
                continue
            ring = math.sqrt(value)
            angle = math.atan2((y + 0.5 - center_y) / radius_y, (x + 0.5 - center_x) / radius_x)
            facing_light = -math.sin(angle + math.pi / 4)
            if ring >= 0.8:
                joint = round(angle / (math.tau / 16) * 3) % 3 == 0
                color = ramp(STONE, 2.2 + facing_light * 0.7 - (1.1 if joint else 0))
            elif ring >= 0.68:
                color = ramp(rune_colors, 2 if is_active else 1)
            elif ring >= 0.42:
                glyph = round(angle / (math.tau / 6) * 4) % 4 == 0 and 0.5 < ring < 0.62
                color = ramp(rune_colors, 3 if is_active else 2) if glyph else ramp(STONE, 2.6 + facing_light * 0.5)
            elif ring >= 0.32:
                color = ramp(rune_colors, 2 if is_active else 1)
            else:
                color = ramp(rune_colors, 2.4) if is_active else ramp(STONE, 1.6)
            canvas.put(x, y, color)
    if is_active:
        for x, y in ((17, 9), (16, 9), (17, 10), (16, 10)):
            canvas.put(x, y, rgba(RUNE[3]))
    canvas.outline()
    return canvas


SPRITES = {
    "fountain": draw_fountain,
    "workbench": draw_workbench,
    "training_dummy": draw_training_dummy,
    "waypoint_dormant": lambda: draw_waypoint(False),
    "waypoint_active": lambda: draw_waypoint(True),
}


def main(preview_scale):
    for name, draw in SPRITES.items():
        canvas = draw()
        canvas.save(SPRITES_DIRECTORY / f"{name}.png")
        print(f"arte {name}.png {canvas.width}x{canvas.height}")
        if preview_scale > 0:
            preview(canvas.image, Path("/tmp") / f"town_{name}.png", preview_scale)


if __name__ == "__main__":
    main(int(sys.argv[1]) if len(sys.argv) > 1 else 0)
