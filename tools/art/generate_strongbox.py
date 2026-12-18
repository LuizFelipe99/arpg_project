import sys
from pathlib import Path

from PIL import Image

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
OUTPUT_DIRECTORY = PROJECT_DIRECTORY / "assets" / "mechanics"

WIDTH = 22
HEIGHT = 38

OUTLINE = (24, 19, 26, 255)
IRON_DARK = (40, 38, 47, 255)
IRON = (56, 54, 66, 255)
IRON_LIGHT = (82, 80, 95, 255)
IRON_SHINE = (118, 115, 132, 255)
LATTICE_PANEL = (62, 58, 72, 255)
LATTICE_LINE = (26, 24, 31, 255)
LATTICE_GLINT = (120, 114, 134, 255)
TOP_FACE = (96, 92, 108, 255)
BAR_DARK = (70, 58, 46, 255)
BAR = (112, 94, 72, 255)
BAR_LIGHT = (158, 135, 102, 255)
INTERIOR = (20, 14, 12, 255)
INTERIOR_GLOW = (232, 182, 92, 255)
SHADOW = (0, 0, 0, 70)

LOCK_COLORS = {
    "common": ((236, 232, 244, 255), (170, 164, 182, 255)),
    "magic": ((112, 160, 255, 255), (52, 92, 196, 255)),
    "rare": ((250, 222, 96, 255), (186, 146, 34, 255)),
    "profane": ((238, 72, 88, 255), (150, 30, 44, 255)),
}

BODY_LEFT = 3
BODY_RIGHT = 18
LID_TOP = 2
LID_BOTTOM = 6
BODY_TOP = 7
BODY_BOTTOM = 32
PLINTH_TOP = 33
PLINTH_BOTTOM = 34
BAR_ROWS = (12, 19, 26)
LATTICE_PERIOD = 5


def create_canvas():
    return Image.new("RGBA", (WIDTH, HEIGHT), (0, 0, 0, 0))


def fill(image, left, top, right, bottom, color):
    for x in range(left, right + 1):
        for y in range(top, bottom + 1):
            image.putpixel((x, y), color)


def outline_box(image, left, top, right, bottom, color):
    fill(image, left - 1, top - 1, right + 1, bottom + 1, OUTLINE)
    fill(image, left, top, right, bottom, color)


def draw_shadow(image):
    for x in range(1, WIDTH - 1):
        distance = abs(x - (WIDTH - 1) / 2) / (WIDTH / 2)
        if distance < 0.95:
            image.putpixel((x, HEIGHT - 2), SHADOW)
        if distance < 0.75:
            image.putpixel((x, HEIGHT - 3), SHADOW)


def draw_lid(image):
    outline_box(image, BODY_LEFT - 1, LID_TOP, BODY_RIGHT + 1, LID_BOTTOM, IRON)
    fill(image, BODY_LEFT, LID_TOP, BODY_RIGHT, LID_TOP + 1, TOP_FACE)
    fill(image, BODY_LEFT - 1, LID_TOP + 2, BODY_RIGHT + 1, LID_TOP + 2, IRON_SHINE)
    fill(image, BODY_LEFT - 1, LID_TOP + 3, BODY_RIGHT + 1, LID_TOP + 3, IRON_LIGHT)
    fill(image, BODY_LEFT - 1, LID_BOTTOM, BODY_RIGHT + 1, LID_BOTTOM, IRON_DARK)


def draw_body(image):
    outline_box(image, BODY_LEFT, BODY_TOP, BODY_RIGHT, BODY_BOTTOM, IRON)
    fill(image, BODY_LEFT, BODY_TOP, BODY_LEFT, BODY_BOTTOM, IRON_LIGHT)
    fill(image, BODY_RIGHT, BODY_TOP, BODY_RIGHT, BODY_BOTTOM, IRON_DARK)
    outline_box(image, BODY_LEFT - 1, PLINTH_TOP, BODY_RIGHT + 1, PLINTH_BOTTOM, IRON_DARK)
    fill(image, BODY_LEFT - 1, PLINTH_TOP, BODY_RIGHT + 1, PLINTH_TOP, IRON)


def draw_lattice(image, left, right):
    top = BODY_TOP + 1
    bottom = BODY_BOTTOM - 1
    fill(image, left, top, right, bottom, LATTICE_PANEL)
    for x in range(left, right + 1):
        for y in range(top, bottom + 1):
            if (x + y) % LATTICE_PERIOD == 0 or (x - y) % LATTICE_PERIOD == 0:
                image.putpixel((x, y), LATTICE_LINE)
            elif (x + y) % LATTICE_PERIOD == 1 or (x - y) % LATTICE_PERIOD == 1:
                image.putpixel((x, y), LATTICE_GLINT)


def draw_doors(image, is_open):
    center = (BODY_LEFT + BODY_RIGHT) // 2
    draw_lattice(image, BODY_LEFT + 1, center - 1)
    draw_lattice(image, center + 2, BODY_RIGHT - 1)
    if not is_open:
        fill(image, center, BODY_TOP + 1, center + 1, BODY_BOTTOM - 1, OUTLINE)
        return

    fill(image, center - 1, BODY_TOP + 1, center + 2, BODY_BOTTOM - 1, INTERIOR)
    for y in range(BODY_TOP + 3, BODY_BOTTOM - 2):
        if y % 3 != 0:
            image.putpixel((center, y), INTERIOR_GLOW)
            image.putpixel((center + 1, y), INTERIOR_GLOW)


def draw_bar(image, row, is_open):
    center = (BODY_LEFT + BODY_RIGHT) // 2
    left_end = center - 1 if is_open else center
    right_start = center + 2 if is_open else center + 1
    for left, right in [(BODY_LEFT + 1, left_end), (right_start, BODY_RIGHT - 1)]:
        fill(image, left, row - 1, right, row - 1, OUTLINE)
        fill(image, left, row, right, row, BAR_LIGHT)
        fill(image, left, row + 1, right, row + 1, BAR_DARK)
    for clasp_x in (center - 4, center + 5):
        fill(image, clasp_x - 1, row - 2, clasp_x + 1, row + 3, OUTLINE)
        fill(image, clasp_x, row - 1, clasp_x, row + 2, BAR)
        image.putpixel((clasp_x, row - 1), BAR_LIGHT)


def draw_lock(image, rarity_id):
    bright, dark = LOCK_COLORS[rarity_id]
    center = (BODY_LEFT + BODY_RIGHT) // 2
    row = BAR_ROWS[1]
    fill(image, center - 2, row - 3, center + 3, row + 3, OUTLINE)
    fill(image, center - 1, row - 2, center + 2, row + 2, dark)
    fill(image, center - 1, row - 2, center + 1, row - 1, bright)
    image.putpixel((center, row), OUTLINE)
    image.putpixel((center + 1, row), OUTLINE)
    image.putpixel((center, row + 1), OUTLINE)


def draw_strongbox(rarity_id, is_open):
    image = create_canvas()
    draw_shadow(image)
    draw_body(image)
    draw_doors(image, is_open)
    draw_lid(image)
    for row in BAR_ROWS:
        draw_bar(image, row, is_open)
    if not is_open:
        draw_lock(image, rarity_id)
    return image


def main(preview_scale):
    OUTPUT_DIRECTORY.mkdir(parents=True, exist_ok=True)
    images = {f"strongbox_{rarity_id}": draw_strongbox(rarity_id, False) for rarity_id in LOCK_COLORS}
    images["strongbox_open"] = draw_strongbox("common", True)
    for name, image in images.items():
        image.save(OUTPUT_DIRECTORY / f"{name}.png")
        print(f"arte {name}.png {image.size[0]}x{image.size[1]}")
    if preview_scale <= 0:
        return

    preview = Image.new("RGBA", ((WIDTH + 4) * len(images) * preview_scale, HEIGHT * preview_scale), (58, 52, 48, 255))
    for index, image in enumerate(images.values()):
        enlarged = image.resize((WIDTH * preview_scale, HEIGHT * preview_scale), Image.NEAREST)
        preview.alpha_composite(enlarged, (index * (WIDTH + 4) * preview_scale, 0))
    preview.save(Path("/tmp") / "strongbox_preview.png")


if __name__ == "__main__":
    main(int(sys.argv[1]) if len(sys.argv) > 1 else 0)
