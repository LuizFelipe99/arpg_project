from pathlib import Path

from PIL import Image

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
TOWN_DIRECTORY = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals" / "pixel_crawler" / "town"
FRAME_WIDTH = 84

COLOR_SWAPS = {
    (160, 101, 65): (98, 84, 66),
    (125, 79, 52): (76, 64, 50),
    (90, 56, 38): (56, 46, 36),
    (47, 29, 20): (30, 25, 20),
    (183, 112, 72): (118, 102, 80),
    (217, 163, 108): (150, 132, 104),
    (74, 63, 46): (54, 92, 50),
    (60, 50, 38): (40, 70, 38),
    (46, 37, 27): (28, 50, 28),
    (226, 68, 74): (232, 186, 74),
    (74, 144, 240): (226, 220, 200),
    (185, 212, 224): (252, 246, 228),
}

PARCHMENT = (226, 208, 160, 255)
PARCHMENT_SHADE = (184, 160, 112, 255)
INK = (92, 70, 46, 255)
SEAL = (176, 40, 44, 255)
NAIL = (40, 36, 40, 255)


BOTTLE_ROWS = range(20, 36)
TROPHY_GOLD = (232, 186, 74)
TROPHY_BONE = (226, 220, 200)


def recolor(image):
    pixels = image.load()
    for y in range(image.height):
        for x in range(image.width):
            red, green, blue, alpha = pixels[x, y]
            if alpha == 0:
                continue
            swapped = COLOR_SWAPS.get((red, green, blue)) or recolor_bottle(red, green, blue, y)
            if swapped is not None:
                pixels[x, y] = (*swapped, alpha)


def recolor_bottle(red, green, blue, y):
    if y not in BOTTLE_ROWS:
        return None
    brightness = max(red, green, blue) / 255
    if red > green + 40 and red > blue + 40:
        return tuple(round(channel * brightness) for channel in TROPHY_GOLD)
    if blue > red + 40 and blue > green + 20:
        return tuple(round(channel * brightness) for channel in TROPHY_BONE)
    return None


def pin_contract(image, frame_index):
    pixels = image.load()
    left = frame_index * FRAME_WIDTH + 36
    top = 33
    for y in range(top, top + 10):
        for x in range(left, left + 9):
            pixels[x, y] = PARCHMENT_SHADE if x == left + 8 or y == top + 9 else PARCHMENT
    for line_y in (top + 3, top + 5):
        for x in range(left + 2, left + 7):
            pixels[x, line_y] = INK
    for x, y in ((left + 6, top + 7), (left + 7, top + 7), (left + 6, top + 8), (left + 7, top + 8)):
        pixels[x, y] = SEAL
    pixels[left + 4, top] = NAIL


def main():
    image = Image.open(TOWN_DIRECTORY / "merchant.png").convert("RGBA")
    recolor(image)
    for frame_index in range(image.width // FRAME_WIDTH):
        pin_contract(image, frame_index)
    output_path = TOWN_DIRECTORY / "hunter.png"
    image.save(output_path)
    print(f"arte {output_path.name} {image.width}x{image.height}")


if __name__ == "__main__":
    main()
