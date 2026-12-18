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
SHADOW = (0, 0, 0, 70)
SCORCH = (34, 26, 24, 255)
EMBER = (196, 112, 52, 255)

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


def draw_doors(image):
    center = (BODY_LEFT + BODY_RIGHT) // 2
    draw_lattice(image, BODY_LEFT + 1, center - 1)
    draw_lattice(image, center + 2, BODY_RIGHT - 1)
    fill(image, center, BODY_TOP + 1, center + 1, BODY_BOTTOM - 1, OUTLINE)


def draw_bar(image, row):
    center = (BODY_LEFT + BODY_RIGHT) // 2
    for left, right in [(BODY_LEFT + 1, center), (center + 1, BODY_RIGHT - 1)]:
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


def draw_strongbox(rarity_id):
    image = create_canvas()
    draw_shadow(image)
    draw_body(image)
    draw_doors(image)
    draw_lid(image)
    for row in BAR_ROWS:
        draw_bar(image, row)
    draw_lock(image, rarity_id)
    return image


BROKEN_TOP_OFFSETS = (3, 2, 4, 7, 10, 13, 15, 16, 16, 15, 12, 9, 6, 4, 3, 5)
PEELED_PLATE = ((19, 9), (20, 8), (20, 9), (21, 7), (2, 10), (1, 9), (1, 10))


def broken_top(x):
    return BODY_TOP + BROKEN_TOP_OFFSETS[(x - BODY_LEFT) % len(BROKEN_TOP_OFFSETS)]


def draw_broken_body(image):
    outline_box(image, BODY_LEFT - 1, PLINTH_TOP, BODY_RIGHT + 1, PLINTH_BOTTOM, IRON_DARK)
    fill(image, BODY_LEFT - 1, PLINTH_TOP, BODY_RIGHT + 1, PLINTH_TOP, IRON)
    for x in range(BODY_LEFT - 1, BODY_RIGHT + 2):
        top = broken_top(max(BODY_LEFT, min(BODY_RIGHT, x)))
        fill(image, x, top - 1, x, BODY_BOTTOM + 1, OUTLINE)
    for x in range(BODY_LEFT, BODY_RIGHT + 1):
        top = broken_top(x)
        fill(image, x, top, x, BODY_BOTTOM, IRON)
        image.putpixel((x, top), IRON_SHINE)
    draw_peeled_plates(image)


def draw_peeled_plates(image):
    for x, y in PEELED_PLATE:
        for neighbor_x, neighbor_y in ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1)):
            if 0 <= neighbor_x < WIDTH and image.getpixel((neighbor_x, neighbor_y))[3] == 0:
                image.putpixel((neighbor_x, neighbor_y), OUTLINE)
    for x, y in PEELED_PLATE:
        image.putpixel((x, y), IRON_LIGHT)
    fill(image, BODY_LEFT, broken_top(BODY_LEFT) + 1, BODY_LEFT, BODY_BOTTOM, IRON_LIGHT)
    fill(image, BODY_RIGHT, broken_top(BODY_RIGHT) + 1, BODY_RIGHT, BODY_BOTTOM, IRON_DARK)


def draw_broken_lattice(image):
    center = (BODY_LEFT + BODY_RIGHT) // 2
    for x in range(BODY_LEFT + 1, BODY_RIGHT):
        top = broken_top(x) + 1
        for y in range(top, BODY_BOTTOM):
            is_hole = BODY_LEFT + 3 <= x <= BODY_RIGHT - 3 and y < top + 3
            if is_hole:
                image.putpixel((x, y), INTERIOR)
            elif (x + y) % LATTICE_PERIOD == 0 or (x - y) % LATTICE_PERIOD == 0:
                image.putpixel((x, y), LATTICE_LINE)
            elif (x + y) % LATTICE_PERIOD == 1:
                image.putpixel((x, y), LATTICE_GLINT)
            else:
                image.putpixel((x, y), LATTICE_PANEL)
    for x, y in ((center - 1, broken_top(center - 1) + 3), (center + 2, broken_top(center + 2) + 2)):
        image.putpixel((x, y), EMBER)


def draw_bent_bar(image, row):
    center = (BODY_LEFT + BODY_RIGHT) // 2
    pieces = ((BODY_LEFT + 1, center - 2, 0), (center + 3, BODY_RIGHT - 1, 1))
    for left, right, drop in pieces:
        for x in range(left, right + 1):
            bend = drop if x > (left + right) // 2 else 0
            bar_row = row + bend
            if bar_row - 1 <= broken_top(x):
                continue
            image.putpixel((x, bar_row - 1), OUTLINE)
            image.putpixel((x, bar_row), BAR_LIGHT)
            image.putpixel((x, bar_row + 1), BAR_DARK)


def draw_scorch(image):
    for x, y in ((5, 30), (6, 31), (15, 29), (16, 30), (11, 31), (9, 28)):
        image.putpixel((x, y), SCORCH)


def draw_hanging_lock(image):
    center = (BODY_LEFT + BODY_RIGHT) // 2
    row = BAR_ROWS[2] + 2
    fill(image, center - 3, row - 1, center + 1, row + 3, OUTLINE)
    fill(image, center - 2, row, center, row + 2, (170, 164, 182, 255))
    image.putpixel((center - 2, row), (236, 232, 244, 255))
    image.putpixel((center - 1, row + 1), OUTLINE)


def draw_ground_shards(image):
    shards = ((0, 35, IRON_LIGHT), (1, 35, IRON), (20, 34, IRON_LIGHT), (21, 35, IRON),
              (4, 36, BAR), (18, 36, BAR_LIGHT), (2, 33, IRON_DARK))
    for x, y, color in shards:
        image.putpixel((x, y), color)


def draw_broken_strongbox():
    image = create_canvas()
    draw_shadow(image)
    draw_broken_body(image)
    draw_broken_lattice(image)
    for row in BAR_ROWS[1:]:
        draw_bent_bar(image, row)
    draw_scorch(image)
    draw_hanging_lock(image)
    draw_ground_shards(image)
    return image


def main(preview_scale):
    OUTPUT_DIRECTORY.mkdir(parents=True, exist_ok=True)
    images = {f"strongbox_{rarity_id}": draw_strongbox(rarity_id) for rarity_id in LOCK_COLORS}
    images["strongbox_broken"] = draw_broken_strongbox()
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
