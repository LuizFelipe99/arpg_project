from pathlib import Path

from PIL import Image

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
TOWN_DIRECTORY = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals" / "pixel_crawler" / "town"
FRAME_WIDTH = 84

COLOR_SWAPS = {
    (74, 63, 46): (150, 84, 44),
    (60, 50, 38): (122, 64, 34),
    (46, 37, 27): (88, 46, 26),
    (56, 114, 110): (116, 74, 150),
    (15, 70, 66): (74, 44, 104),
}

OUTLINE = (0, 0, 0, 255)
CLEAR = (0, 0, 0, 0)
WOOD = (160, 101, 65, 255)
WOOD_SEAM = (125, 79, 52, 255)
POLE = (90, 56, 38, 255)
POLE_LIGHT = (125, 79, 52, 255)
CLOTH = (52, 92, 158, 255)
CLOTH_SHADE = (36, 64, 118, 255)
CREAM = (226, 214, 184, 255)
CREAM_SHADE = (182, 166, 134, 255)
GOLD = (232, 186, 74, 255)
GOLD_SHADE = (176, 124, 40, 255)
GOLD_LIGHT = (252, 232, 150, 255)
STEEL = (170, 182, 196, 255)
STEEL_SHADE = (104, 116, 134, 255)

BOTTLE_COLUMNS = (range(23, 32), range(53, 62))
COUNTER_TOP = 28
COUNTER_SEAM = 33
AWNING_LEFT = 15
AWNING_RIGHT = 68
AWNING_BOTTOM = 7
STRIPE_WIDTH = 6
POLE_COLUMNS = (19, 63)


def fill(pixels, left, top, right, bottom, color):
    for y in range(top, bottom + 1):
        for x in range(left, right + 1):
            pixels[x, y] = color


def recolor(image):
    pixels = image.load()
    for y in range(image.height):
        for x in range(image.width):
            red, green, blue, alpha = pixels[x, y]
            swapped = COLOR_SWAPS.get((red, green, blue))
            if alpha and swapped:
                pixels[x, y] = (*swapped, alpha)


def remove_bottles(pixels, left):
    for columns in BOTTLE_COLUMNS:
        for x in columns:
            fill(pixels, left + x, 20, left + x, COUNTER_TOP - 1, CLEAR)
            pixels[left + x, COUNTER_TOP] = OUTLINE
            fill(pixels, left + x, COUNTER_TOP + 1, left + x, COUNTER_SEAM - 1, WOOD)
            pixels[left + x, COUNTER_SEAM] = WOOD_SEAM


def draw_awning(pixels, left):
    for x in POLE_COLUMNS:
        fill(pixels, left + x - 1, AWNING_BOTTOM, left + x + 2, COUNTER_TOP - 1, OUTLINE)
        fill(pixels, left + x, AWNING_BOTTOM, left + x, COUNTER_TOP - 1, POLE_LIGHT)
        fill(pixels, left + x + 1, AWNING_BOTTOM, left + x + 1, COUNTER_TOP - 1, POLE)
    for x in range(AWNING_LEFT, AWNING_RIGHT + 1):
        stripe, column = divmod(x - AWNING_LEFT, STRIPE_WIDTH)
        cloth, shade = (CLOTH, CLOTH_SHADE) if stripe % 2 == 0 else (CREAM, CREAM_SHADE)
        scallop = 0 if column in (0, STRIPE_WIDTH - 1) else 1
        bottom = AWNING_BOTTOM + scallop
        pixels[left + x, 0] = OUTLINE
        fill(pixels, left + x, 1, left + x, 4, cloth)
        fill(pixels, left + x, 5, left + x, bottom, shade)
        pixels[left + x, bottom + 1] = OUTLINE
    for x in (AWNING_LEFT - 1, AWNING_RIGHT + 1):
        fill(pixels, left + x, 1, left + x, AWNING_BOTTOM, OUTLINE)


def draw_banner(pixels, left):
    fill(pixels, left + 36, 30, left + 47, 45, OUTLINE)
    fill(pixels, left + 37, 30, left + 46, 44, CLOTH)
    fill(pixels, left + 37, 43, left + 46, 44, CLOTH_SHADE)
    draw_coin(pixels, left + 39, 33)


def draw_coin(pixels, left, top):
    for y, (start, end) in enumerate(((1, 4), (0, 5), (0, 5), (0, 5), (0, 5), (1, 4))):
        fill(pixels, left + start, top + y, left + end, top + y, GOLD)
    fill(pixels, left + 1, top + 5, left + 4, top + 5, GOLD_SHADE)
    fill(pixels, left + 5, top + 2, left + 5, top + 4, GOLD_SHADE)
    fill(pixels, left + 2, top + 1, left + 2, top + 3, GOLD_LIGHT)


def draw_coin_stacks(pixels, left):
    for column, height in ((24, 3), (28, 5)):
        top = COUNTER_TOP - height
        fill(pixels, left + column - 1, top - 1, left + column + 4, COUNTER_TOP, OUTLINE)
        for y in range(top, COUNTER_TOP):
            color = GOLD if (COUNTER_TOP - y) % 2 == 0 else GOLD_SHADE
            fill(pixels, left + column, y, left + column + 3, y, color)
        fill(pixels, left + column, top, left + column + 3, top, GOLD_LIGHT)


def draw_helmet(pixels, left):
    fill(pixels, left + 52, 21, left + 60, COUNTER_TOP, OUTLINE)
    fill(pixels, left + 53, 22, left + 59, COUNTER_TOP - 1, STEEL)
    for x in (52, 60):
        pixels[left + x, 21] = CLEAR
    for x in (53, 59):
        pixels[left + x, 22] = OUTLINE
    fill(pixels, left + 58, 23, left + 59, COUNTER_TOP - 1, STEEL_SHADE)
    fill(pixels, left + 54, 25, left + 58, 25, OUTLINE)
    fill(pixels, left + 56, 25, left + 56, COUNTER_TOP - 1, OUTLINE)
    fill(pixels, left + 56, 22, left + 56, 24, GOLD)


def main():
    image = Image.open(TOWN_DIRECTORY / "merchant.png").convert("RGBA")
    recolor(image)
    pixels = image.load()
    for left in range(0, image.width, FRAME_WIDTH):
        remove_bottles(pixels, left)
        draw_coin_stacks(pixels, left)
        draw_helmet(pixels, left)
        draw_awning(pixels, left)
        draw_banner(pixels, left)
    output_path = TOWN_DIRECTORY / "market.png"
    image.save(output_path)
    print(f"arte {output_path.name} {image.width}x{image.height}")


if __name__ == "__main__":
    main()
