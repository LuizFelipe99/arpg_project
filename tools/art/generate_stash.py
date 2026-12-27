import sys
from pathlib import Path

from PIL import Image

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
OUTPUT_PATH = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals" / "sprites" / "stash.png"

WIDTH = 28
HEIGHT = 24

TRANSPARENT = (0, 0, 0, 0)
OUTLINE = (34, 20, 14, 255)
SHADOW = (0, 0, 0, 80)
WOOD_DARK = (96, 54, 28, 255)
WOOD = (140, 84, 42, 255)
WOOD_LIGHT = (178, 114, 58, 255)
WOOD_SIDE = (100, 58, 30, 255)
WOOD_SIDE_DARK = (74, 42, 22, 255)
PLANK_LINE = (74, 40, 20, 255)
GOLD_DARK = (156, 100, 24, 255)
GOLD = (218, 164, 42, 255)
GOLD_LIGHT = (248, 212, 88, 255)
GOLD_SHINE = (255, 246, 184, 255)
RIVET = (122, 76, 20, 255)
KEYHOLE = (40, 24, 10, 255)

LEFT = 3
RIGHT = 22
DEPTH_RIGHT = 25
LID_TOP = 3
SEAM = 11
BODY_BOTTOM = 21
BAND_COLUMNS = (6, 18)
LOCK_CENTER = 12


def fill(image, left, top, right, bottom, color):
    for x in range(left, right + 1):
        for y in range(top, bottom + 1):
            image.putpixel((x, y), color)


def dome_top(x):
    center = (LEFT + RIGHT) / 2
    distance = abs(x - center) / ((RIGHT - LEFT) / 2)
    return round(LID_TOP + 3.4 * distance ** 2)


def depth_top(x):
    return dome_top(RIGHT) + (x - RIGHT)


def draw_shadow(image):
    for x in range(LEFT - 1, DEPTH_RIGHT + 2):
        image.putpixel((x, BODY_BOTTOM + 1), SHADOW)
    for x in range(LEFT + 1, DEPTH_RIGHT):
        image.putpixel((x, BODY_BOTTOM + 2), SHADOW)


def draw_depth(image):
    for x in range(RIGHT + 1, DEPTH_RIGHT + 1):
        top = depth_top(x)
        bottom = BODY_BOTTOM - (x - RIGHT)
        fill(image, x, top, x, bottom, WOOD_SIDE)
        image.putpixel((x, top - 1), OUTLINE)
        image.putpixel((x, bottom + 1), OUTLINE)
        image.putpixel((x, SEAM - (x - RIGHT) + 1), GOLD_DARK)
        image.putpixel((x, SEAM - (x - RIGHT) + 2), WOOD_SIDE_DARK)
    fill(image, DEPTH_RIGHT + 1, depth_top(DEPTH_RIGHT), DEPTH_RIGHT + 1, BODY_BOTTOM - (DEPTH_RIGHT - RIGHT), OUTLINE)
    fill(image, DEPTH_RIGHT, depth_top(DEPTH_RIGHT) + 1, DEPTH_RIGHT, BODY_BOTTOM - (DEPTH_RIGHT - RIGHT) - 1, GOLD_DARK)


def draw_lid(image):
    for x in range(LEFT, RIGHT + 1):
        top = dome_top(x)
        image.putpixel((x, top - 1), OUTLINE)
        fill(image, x, top, x, SEAM, WOOD)
        image.putpixel((x, top), GOLD_LIGHT)
        if top + 1 < SEAM - 1:
            image.putpixel((x, top + 1), WOOD_LIGHT)
        if top + 2 < SEAM - 2 and x % 3 != 0:
            image.putpixel((x, top + 2), WOOD_LIGHT)
    for x in range(LEFT, RIGHT + 1):
        image.putpixel((x, SEAM - 3), PLANK_LINE)
    fill(image, LEFT - 1, dome_top(LEFT), LEFT - 1, SEAM + 1, OUTLINE)
    fill(image, RIGHT + 1, dome_top(RIGHT), RIGHT + 1, SEAM + 1, OUTLINE)
    fill(image, LEFT, dome_top(LEFT), LEFT, SEAM, GOLD)
    fill(image, RIGHT, dome_top(RIGHT), RIGHT, SEAM, GOLD_DARK)


def draw_body(image):
    fill(image, LEFT, SEAM + 1, RIGHT, BODY_BOTTOM, WOOD)
    fill(image, LEFT - 1, SEAM + 1, LEFT - 1, BODY_BOTTOM, OUTLINE)
    fill(image, RIGHT + 1, SEAM + 1, RIGHT + 1, BODY_BOTTOM, OUTLINE)
    fill(image, LEFT - 1, BODY_BOTTOM + 1, RIGHT + 1, BODY_BOTTOM + 1, OUTLINE)
    for row in (SEAM + 5, SEAM + 8):
        fill(image, LEFT, row, RIGHT, row, PLANK_LINE)
        fill(image, LEFT, row + 1, RIGHT, row + 1, WOOD_LIGHT)
    fill(image, LEFT, BODY_BOTTOM, RIGHT, BODY_BOTTOM, GOLD_DARK)
    fill(image, LEFT, SEAM + 1, LEFT, BODY_BOTTOM, GOLD)
    fill(image, RIGHT, SEAM + 1, RIGHT, BODY_BOTTOM, GOLD_DARK)


def draw_seam_band(image):
    fill(image, LEFT - 1, SEAM, RIGHT + 1, SEAM, OUTLINE)
    fill(image, LEFT, SEAM + 1, RIGHT, SEAM + 1, GOLD_LIGHT)
    fill(image, LEFT, SEAM + 2, RIGHT, SEAM + 2, GOLD_DARK)
    fill(image, LEFT, SEAM - 1, RIGHT, SEAM - 1, GOLD)
    for x in range(LEFT + 2, RIGHT - 1, 3):
        image.putpixel((x, SEAM - 1), RIVET)


def draw_vertical_bands(image):
    for band_x in BAND_COLUMNS:
        top = dome_top(band_x)
        fill(image, band_x, top, band_x, BODY_BOTTOM, GOLD_LIGHT)
        fill(image, band_x + 1, top, band_x + 1, BODY_BOTTOM, GOLD_DARK)
        image.putpixel((band_x, top), GOLD_SHINE)
        for rivet_y in (top + 3, SEAM + 4, BODY_BOTTOM - 2):
            image.putpixel((band_x, rivet_y), RIVET)


def draw_corners(image):
    for x, y in ((LEFT, BODY_BOTTOM), (RIGHT, BODY_BOTTOM), (LEFT, dome_top(LEFT)), (RIGHT, dome_top(RIGHT))):
        image.putpixel((x, y), GOLD_SHINE if x == LEFT else GOLD_LIGHT)


def draw_lock(image):
    fill(image, LOCK_CENTER - 1, SEAM - 4, LOCK_CENTER + 2, SEAM + 2, OUTLINE)
    fill(image, LOCK_CENTER, SEAM - 3, LOCK_CENTER + 1, SEAM + 1, GOLD)
    image.putpixel((LOCK_CENTER, SEAM - 3), GOLD_SHINE)
    image.putpixel((LOCK_CENTER, SEAM), OUTLINE)
    image.putpixel((LOCK_CENTER + 1, SEAM), OUTLINE)
    image.putpixel((LOCK_CENTER - 1, SEAM + 3), OUTLINE)
    image.putpixel((LOCK_CENTER + 2, SEAM + 3), OUTLINE)
    image.putpixel((LOCK_CENTER, SEAM + 3), GOLD_DARK)
    image.putpixel((LOCK_CENTER + 1, SEAM + 3), GOLD_DARK)
    fill(image, LOCK_CENTER - 2, SEAM + 4, LOCK_CENTER + 3, SEAM + 8, OUTLINE)
    fill(image, LOCK_CENTER - 1, SEAM + 5, LOCK_CENTER + 2, SEAM + 7, GOLD)
    fill(image, LOCK_CENTER - 1, SEAM + 5, LOCK_CENTER + 2, SEAM + 5, GOLD_LIGHT)
    image.putpixel((LOCK_CENTER - 1, SEAM + 5), GOLD_SHINE)
    image.putpixel((LOCK_CENTER, SEAM + 6), KEYHOLE)
    image.putpixel((LOCK_CENTER + 1, SEAM + 6), KEYHOLE)
    image.putpixel((LOCK_CENTER, SEAM + 7), KEYHOLE)


def draw_stash():
    image = Image.new("RGBA", (WIDTH, HEIGHT), TRANSPARENT)
    draw_shadow(image)
    draw_depth(image)
    draw_lid(image)
    draw_body(image)
    draw_seam_band(image)
    draw_vertical_bands(image)
    draw_corners(image)
    draw_lock(image)
    return image


def main(preview_scale):
    image = draw_stash()
    image.save(OUTPUT_PATH)
    print(f"arte {OUTPUT_PATH.name} {image.size[0]}x{image.size[1]}")
    if preview_scale <= 0:
        return

    preview = Image.new("RGBA", (WIDTH * preview_scale, HEIGHT * preview_scale), (58, 72, 48, 255))
    preview.alpha_composite(image.resize((WIDTH * preview_scale, HEIGHT * preview_scale), Image.NEAREST))
    preview.save(Path("/tmp") / "stash_preview.png")


if __name__ == "__main__":
    main(int(sys.argv[1]) if len(sys.argv) > 1 else 0)
