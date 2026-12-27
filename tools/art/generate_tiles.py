import colorsys
import json
import math
import random
import sys
from pathlib import Path

from PIL import Image

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
TILES_DIRECTORY = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals" / "tiles"
THEMES_PATH = Path(__file__).resolve().parent / "tile_themes.json"

ART_SIZE = 24
SCALE = 2
TILE_COUNT = 7
FLOOR_TILES = (0, 1, 2, 3)
WALL_TOP_TILE = 4
WALL_FRONT_TILE = 5
PAVED_TILE = 6


def hex_color(text):
    return tuple(int(text[index:index + 2], 16) for index in (0, 2, 4))


def shift(color, lightness, hue_shift):
    red, green, blue = (channel / 255 for channel in color)
    hue, light, saturation = colorsys.rgb_to_hls(red, green, blue)
    hue = (hue + hue_shift) % 1
    light = max(0.02, min(0.96, light + lightness))
    saturation = max(0, min(1, saturation * (1 + abs(lightness) * 0.6)))
    return tuple(round(channel * 255) for channel in colorsys.hls_to_rgb(hue, light, saturation))


def build_ramp(base):
    return [
        shift(base, -0.16, 0.035),
        shift(base, -0.08, 0.018),
        base,
        shift(base, 0.06, -0.012),
        shift(base, 0.12, -0.025),
        shift(base, 0.2, -0.035),
    ]


def tileable_noise(x, y, seed, frequencies):
    total = 0.0
    generator = random.Random(seed)
    for frequency in frequencies:
        phase_x = generator.uniform(0, math.tau)
        phase_y = generator.uniform(0, math.tau)
        angle_x = math.tau * frequency * x / ART_SIZE + phase_x
        angle_y = math.tau * frequency * y / ART_SIZE + phase_y
        total += math.sin(angle_x) * math.cos(angle_y) + 0.5 * math.sin(angle_x + angle_y)
    return total / (len(frequencies) * 1.5)


def wrap(value):
    return value % ART_SIZE


class Tile:
    def __init__(self, ramp):
        self.ramp = ramp
        self.levels = [[2.0] * ART_SIZE for _ in range(ART_SIZE)]
        self.overrides = {}

    def add(self, x, y, amount):
        self.levels[wrap(y)][wrap(x)] += amount

    def set(self, x, y, level):
        self.levels[wrap(y)][wrap(x)] = level

    def paint(self, x, y, color):
        self.overrides[(wrap(x), wrap(y))] = color

    def render(self):
        image = Image.new("RGBA", (ART_SIZE, ART_SIZE))
        pixels = image.load()
        for y in range(ART_SIZE):
            for x in range(ART_SIZE):
                if (x, y) in self.overrides:
                    pixels[x, y] = (*self.overrides[(x, y)], 255)
                    continue
                index = max(0, min(len(self.ramp) - 1, round(self.levels[y][x])))
                pixels[x, y] = (*self.ramp[index], 255)
        return image


def add_patches(tile, seed, strength):
    for y in range(ART_SIZE):
        for x in range(ART_SIZE):
            value = tileable_noise(x, y, seed, (1, 2))
            tile.add(x, y, round(value * strength * 2) / 2)


def add_speckles(tile, generator, count, amount):
    for _ in range(count):
        tile.add(generator.randrange(ART_SIZE), generator.randrange(ART_SIZE), generator.choice((-amount, amount)))


def add_blades(tile, generator, count):
    for _ in range(count):
        x = generator.randrange(ART_SIZE)
        y = generator.randrange(ART_SIZE)
        height = generator.choice((2, 2, 3))
        lean = generator.choice((-1, 0, 0, 1))
        for step in range(height):
            tile.set(x + (lean if step == height - 1 else 0), y - step, 3.2 + step * 0.4)
        tile.set(x, y + 1, 0.8)


def add_pebbles(tile, generator, count):
    for _ in range(count):
        x = generator.randrange(ART_SIZE)
        y = generator.randrange(ART_SIZE)
        tile.set(x, y, 4)
        tile.set(x + 1, y, 3)
        tile.set(x, y + 1, 2.4)
        tile.set(x + 1, y + 1, 1)
        tile.set(x + 2, y + 1, 0.6)


def add_cracks(tile, generator, count):
    for _ in range(count):
        x = generator.randrange(ART_SIZE)
        y = generator.randrange(ART_SIZE)
        for _ in range(generator.randint(3, 6)):
            tile.set(x, y, 0.4)
            tile.set(x, y + 1, 3.4)
            x += generator.choice((1, 1, 0))
            y += generator.choice((-1, 0, 1))


def add_accents(tile, generator, colors, count):
    for _ in range(count):
        x = generator.randrange(ART_SIZE)
        y = generator.randrange(ART_SIZE)
        color = hex_color(generator.choice(colors))
        tile.paint(x, y, color)
        if generator.random() < 0.5:
            tile.paint(x + 1, y, shift(color, -0.12, 0.02))


def natural_floor(ramp, material, seed, variant, accents):
    generator = random.Random(seed * 31 + variant)
    tile = Tile(ramp)
    add_patches(tile, seed + variant * 7, 0.9)
    if material == "grass":
        add_speckles(tile, generator, 26, 1)
        add_blades(tile, generator, 14 + variant * 3)
    elif material in ("dirt", "ash", "mud"):
        add_speckles(tile, generator, 40, 1)
        add_pebbles(tile, generator, 2 + variant)
        if variant >= 2:
            add_cracks(tile, generator, 1)
    elif material == "sand":
        add_speckles(tile, generator, 34, 1)
        for y in range(0, ART_SIZE, 6):
            for x in range(ART_SIZE):
                if (x + y // 6 * 3) % 8 < 3:
                    tile.add(x, y + round(math.sin(x * 0.5) * 1.2), 0.8)
        add_pebbles(tile, generator, variant)
    elif material == "snow":
        add_speckles(tile, generator, 22, 0.7)
        for _ in range(4 + variant):
            x = generator.randrange(ART_SIZE)
            y = generator.randrange(ART_SIZE)
            for step in range(generator.randint(3, 6)):
                tile.add(x + step, y, -0.8)
                tile.add(x + step, y - 1, 0.8)
    elif material == "ice":
        add_speckles(tile, generator, 12, 0.6)
        add_cracks(tile, generator, 1 + variant // 2)
        for _ in range(1 + variant % 2):
            x = generator.randrange(ART_SIZE)
            y = generator.randrange(ART_SIZE)
            for step in range(3):
                tile.set(x + step, y - step, 4.2)
    elif material == "stone":
        add_speckles(tile, generator, 28, 0.8)
        add_pebbles(tile, generator, 1 + variant)
        add_cracks(tile, generator, 1 + variant // 2)
    elif material == "basalt":
        add_speckles(tile, generator, 30, 1)
        add_cracks(tile, generator, 2 + variant)
    if accents and variant > 0:
        add_accents(tile, generator, accents, variant * 2)
    return tile


def brick_floor(ramp, seed, variant, brick_width, brick_height):
    generator = random.Random(seed * 17 + variant)
    tile = Tile(ramp)
    rows = ART_SIZE // brick_height
    for row in range(rows):
        offset = (row % 2) * (brick_width // 2)
        for column in range(ART_SIZE // brick_width):
            left = column * brick_width + offset
            top = row * brick_height
            tone = generator.choice((-0.6, -0.2, 0, 0.3, 0.6))
            for dy in range(brick_height):
                for dx in range(brick_width):
                    x, y = left + dx, top + dy
                    if dy == brick_height - 1 or dx == brick_width - 1:
                        tile.set(x, y, 0.2)
                    elif dy == 0 or dx == 0:
                        tile.set(x, y, 3.4 + tone)
                    elif dy == brick_height - 2 or dx == brick_width - 2:
                        tile.set(x, y, 1.6 + tone)
                    else:
                        tile.set(x, y, 2.4 + tone + (0.6 if generator.random() < 0.12 else 0))
    if variant >= 2:
        add_cracks(tile, generator, variant - 1)
    return tile


def cobble_floor(ramp, seed, variant):
    generator = random.Random(seed * 13 + variant)
    tile = Tile(ramp)
    centers = []
    for row in range(4):
        for column in range(4):
            centers.append((column * 6 + 3 + (row % 2) * 3 + generator.uniform(-2, 2), row * 6 + 3 + generator.uniform(-1.5, 1.5),
                            generator.choice((-0.5, 0, 0.4, 0.8))))
    for y in range(ART_SIZE):
        for x in range(ART_SIZE):
            distances = []
            for center_x, center_y, tone in centers:
                dx = min(abs(x - center_x), ART_SIZE - abs(x - center_x))
                dy = min(abs(y - center_y), ART_SIZE - abs(y - center_y))
                signed_x = x - center_x if abs(x - center_x) <= ART_SIZE / 2 else (x - center_x) - math.copysign(ART_SIZE, x - center_x)
                signed_y = y - center_y if abs(y - center_y) <= ART_SIZE / 2 else (y - center_y) - math.copysign(ART_SIZE, y - center_y)
                distances.append((math.hypot(dx, dy), tone, signed_x, signed_y))
            distances.sort()
            nearest, second = distances[0], distances[1]
            gap = second[0] - nearest[0]
            if gap < 0.9:
                tile.set(x, y, 1.0)
                continue
            light = -(nearest[2] + nearest[3]) / 7
            tile.set(x, y, 2.4 + nearest[1] * 0.6 + max(-0.8, min(0.8, light)))
    return tile


NATURAL_FLOORS = ("grass", "dirt", "ash", "mud", "sand", "snow", "ice", "basalt")


def natural_wall_front(ramp, seed):
    generator = random.Random(seed + 41)
    tile = Tile(ramp)
    add_patches(tile, seed + 5, 0.6)
    for _ in range(14):
        x = generator.randrange(ART_SIZE)
        top = generator.randrange(ART_SIZE)
        for step in range(generator.randint(3, 7)):
            tile.add(x, top + step, -0.8)
            tile.add(x + 1, top + step, 0.5)
    for y in range(ART_SIZE):
        for x in range(ART_SIZE):
            tile.add(x, y, 0.6 - 1.4 * y / ART_SIZE)
    return tile


def wall_front(ramp, seed, floor_style):
    if floor_style in NATURAL_FLOORS:
        return natural_wall_front(ramp, seed)
    tile = brick_floor(ramp, seed + 99, 0, 8, 6)
    for y in range(ART_SIZE):
        for x in range(ART_SIZE):
            tile.add(x, y, -0.9 * y / ART_SIZE)
    for x in range(ART_SIZE):
        tile.set(x, ART_SIZE - 1, 0)
    return tile


def wall_top(ramp, seed):
    generator = random.Random(seed + 7)
    tile = Tile(ramp)
    add_patches(tile, seed + 3, 0.7)
    add_speckles(tile, generator, 30, 1)
    add_cracks(tile, generator, 2)
    return tile


def floor_tile(theme, ramp, variant):
    style = theme.get("plainFloor", theme["floor"]) if variant % 2 == 0 else theme["floor"]
    seed = theme["seed"]
    if style == "bricks":
        return brick_floor(ramp, seed, variant, theme.get("brickWidth", 8), theme.get("brickHeight", 6))
    if style == "flagstones":
        return brick_floor(ramp, seed, variant, 12, 8)
    return natural_floor(ramp, style, seed, variant, theme.get("accents", []))


def average_color(image, tile_index):
    region = image.crop((tile_index * ART_SIZE * SCALE, 0, (tile_index + 1) * ART_SIZE * SCALE, ART_SIZE * SCALE))
    pixels = list(region.convert("RGB").get_flattened_data())
    return tuple(round(sum(channel) / len(pixels)) for channel in zip(*pixels))


def build_atlas(name, theme, reference):
    tiles = []
    floor_ramp = build_ramp(average_color(reference, 0))
    for variant in FLOOR_TILES:
        tiles.append(floor_tile(theme, floor_ramp, variant))
    tiles.append(wall_top(build_ramp(average_color(reference, WALL_TOP_TILE)), theme["seed"]))
    tiles.append(wall_front(build_ramp(average_color(reference, WALL_FRONT_TILE)), theme["seed"], theme["floor"]))
    tiles.append(cobble_floor(build_ramp(average_color(reference, PAVED_TILE)), theme["seed"], 0))
    atlas = Image.new("RGBA", (ART_SIZE * TILE_COUNT, ART_SIZE))
    for index, tile in enumerate(tiles):
        atlas.paste(tile.render(), (index * ART_SIZE, 0))
    return atlas.resize((ART_SIZE * TILE_COUNT * SCALE, ART_SIZE * SCALE), Image.NEAREST)


def main(only):
    themes = json.loads(THEMES_PATH.read_text(encoding="utf-8"))
    for name, theme in themes.items():
        if only and only != name:
            continue
        target = TILES_DIRECTORY / f"{name}.png"
        reference_path = Path(__file__).resolve().parent / "tile_references" / f"{name}.png"
        if not reference_path.exists():
            reference_path.parent.mkdir(parents=True, exist_ok=True)
            Image.open(target).save(reference_path)
        atlas = build_atlas(name, theme, Image.open(reference_path))
        atlas.save(target)
        print(f"piso {name}.png")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else None)
