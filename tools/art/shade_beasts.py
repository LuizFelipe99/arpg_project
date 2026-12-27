import math
from pathlib import Path

from PIL import Image

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
BEASTS_DIRECTORY = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals" / "pixel_crawler" / "beasts"
REFERENCES_DIRECTORY = Path(__file__).resolve().parent / "beast_references"

FRAME_WIDTH, FRAME_HEIGHT = 80, 48
LIGHT = (-0.55, -0.7)
OUTLINE_LUMINANCE = 40


def luminance(color):
    return 0.299 * color[0] + 0.587 * color[1] + 0.114 * color[2]


LIGHT_TINT = (255, 238, 196)
SHADOW_TINT = (28, 22, 58)


def shift(color, amount):
    target = LIGHT_TINT if amount > 0 else SHADOW_TINT
    strength = (0.16 if amount > 0 else 0.2) * abs(amount)
    return tuple(round(channel + (goal - channel) * strength) for channel, goal in zip(color[:3], target))


def distance_field(mask, width, height, limit=6):
    distances = [[0] * width for _ in range(height)]
    for y in range(height):
        for x in range(width):
            if not mask[y][x]:
                continue
            nearest = limit
            for offset_y in range(-limit, limit + 1):
                for offset_x in range(-limit, limit + 1):
                    neighbor_x, neighbor_y = x + offset_x, y + offset_y
                    is_inside = 0 <= neighbor_x < width and 0 <= neighbor_y < height and mask[neighbor_y][neighbor_x]
                    if not is_inside:
                        nearest = min(nearest, math.hypot(offset_x, offset_y))
            distances[y][x] = nearest
    return distances


def shade_frame(frame):
    width, height = frame.size
    pixels = frame.load()
    mask = [[pixels[x, y][3] > 0 for x in range(width)] for y in range(height)]
    distances = distance_field(mask, width, height)
    shaded = frame.copy()
    output = shaded.load()
    for y in range(height):
        for x in range(width):
            color = pixels[x, y]
            if color[3] == 0 or luminance(color) < OUTLINE_LUMINANCE:
                continue
            slope_x = (distances[y][min(width - 1, x + 1)] - distances[y][max(0, x - 1)]) / 2
            slope_y = (distances[min(height - 1, y + 1)][x] - distances[max(0, y - 1)][x]) / 2
            facing = -(slope_x * LIGHT[0] + slope_y * LIGHT[1])
            depth = min(distances[y][x], 4) / 4
            amount = facing * 1.4 + (0.25 if depth > 0.9 else 0) - (0.5 if distances[y][x] <= 1.5 and facing < 0 else 0)
            level = max(-2, min(2, round(amount * 2) / 2))
            output[x, y] = (*shift(color, level), color[3])
    return shaded


def shade_sheet(source_path, target_path):
    sheet = Image.open(source_path).convert("RGBA")
    shaded = sheet.copy()
    for row in range(sheet.size[1] // FRAME_HEIGHT):
        for column in range(sheet.size[0] // FRAME_WIDTH):
            box = (column * FRAME_WIDTH, row * FRAME_HEIGHT, (column + 1) * FRAME_WIDTH, (row + 1) * FRAME_HEIGHT)
            shaded.paste(shade_frame(sheet.crop(box)), box[:2])
    shaded.save(target_path)


def main():
    for target in sorted(BEASTS_DIRECTORY.glob("*.png")):
        reference = REFERENCES_DIRECTORY / target.name
        if not reference.exists():
            REFERENCES_DIRECTORY.mkdir(parents=True, exist_ok=True)
            Image.open(target).save(reference)
        shade_sheet(reference, target)
        print(f"sombreada {target.name}")


if __name__ == "__main__":
    main()
