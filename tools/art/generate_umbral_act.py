import colorsys
import math
import random
import sys
from pathlib import Path

from PIL import Image

import generate_tiles
from pixel_canvas import dither
from recolor_fringe import recolor as recolor_fringe

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
ASSETS_DIRECTORY = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals"
PACK_DIRECTORY = ASSETS_DIRECTORY / "pixel_crawler"
UMBRAL_DIRECTORY = PACK_DIRECTORY / "umbral"
SPRITES_DIRECTORY = ASSETS_DIRECTORY / "sprites"
TILES_DIRECTORY = ASSETS_DIRECTORY / "tiles"
TILE_REFERENCES_DIRECTORY = Path(__file__).resolve().parent / "tile_references"
WORLD_MAP_REFERENCE = Path(__file__).resolve().parent / "map_references" / "world_four_acts.png"
WORLD_MAP_PATH = ASSETS_DIRECTORY / "maps" / "world.png"

NIGHT = ((10, 7, 18), (22, 15, 36), (38, 27, 60), (58, 43, 88), (84, 65, 120), (118, 96, 156))
HIDE = ((26, 18, 42), (54, 40, 80), (84, 64, 120), (116, 92, 160), (150, 126, 194), (186, 164, 222))
DUSK = ((24, 18, 38), (44, 34, 66), (70, 56, 98), (102, 86, 134), (140, 122, 170), (184, 168, 208))
ASHEN = ((46, 40, 62), (78, 70, 98), (114, 104, 136), (152, 142, 174), (192, 184, 212), (232, 228, 244))
GLOW = ((60, 18, 110), (104, 38, 176), (150, 70, 232), (190, 118, 255), (222, 176, 255), (248, 234, 255))
BLOOM = ((70, 14, 78), (122, 26, 124), (178, 48, 168), (226, 92, 206), (250, 156, 232), (255, 222, 250))
VIOLET_ROOF = ((30, 14, 52), (52, 26, 88), (80, 42, 128), (110, 62, 166), (144, 92, 200), (186, 140, 230))
INDIGO = ((14, 14, 40), (26, 28, 70), (42, 48, 106), (64, 76, 146), (98, 114, 186), (150, 166, 222))

TILE_COLORS = {
    "umbral_sanctuary": ((74, 62, 100), (40, 31, 58), (50, 39, 72), (98, 84, 128)),
    "dawnless_grove": ((56, 48, 82), (31, 23, 48), (40, 30, 60), (84, 70, 114)),
    "eclipse_necropolis": ((70, 64, 92), (34, 29, 50), (44, 38, 64), (92, 84, 118)),
    "violet_abyss": ((50, 38, 76), (24, 16, 40), (32, 22, 52), (80, 62, 112)),
    "sunless_cathedral": ((66, 52, 92), (32, 23, 50), (44, 32, 68), (94, 76, 126)),
}

FRINGES = {
    "umbral_sanctuary": "fringe_cinder_village",
    "dawnless_grove": "fringe_ash_fields",
    "eclipse_necropolis": "fringe_crypt",
    "violet_abyss": "fringe_void_sanctum",
    "sunless_cathedral": "fringe_magma_forge",
}

PROPS = {
    "tree_withered": ("cinder/tree_charred", NIGHT, 0.9),
    "tree_pale": ("cinder/tree_ashen", DUSK, 0.4),
    "pine_shade": ("cinder/pine_charred", NIGHT, 1.1),
    "bush_shade": ("cinder/bush_dry", NIGHT, 0.8),
    "bush_small_shade": ("cinder/bush_small_dry", NIGHT, 0.8),
    "rock_dusk": ("crypt/rock", DUSK, 0),
    "rock_tall_dusk": ("crypt/rock_tall", DUSK, 0),
    "crystal": ("frost/crystal", GLOW, 0),
    "crystal_tall": ("frost/crystal_tall", GLOW, 0),
    "shard": ("frost/shard", GLOW, 0),
    "tomb": ("crypt/tomb", DUSK, 0.4),
    "weapon_rack": ("crypt/weapon_rack", DUSK, 0.4),
    "sword_stand": ("crypt/sword_stand", DUSK, 0.4),
    "stone_slab": ("crypt/stone_slab", DUSK, 0.4),
    "rubble": ("crypt/rubble", DUSK, 0),
    "pebbles": ("crypt/pebbles", DUSK, 0),
    "dead_fern": ("cinder/dead_fern", DUSK, -0.4),
    "mushroom": ("details/mushroom", BLOOM, 0),
    "skull": ("crypt/skull", ASHEN, 0),
}

HOUSES = {
    "house_violet_roof": ("cinder/house_ember_roof", VIOLET_ROOF),
    "house_night_roof": ("cinder/house_soot_roof", NIGHT),
}

MONSTERS = {
    "shade_stalker": ("skeletons/rogue", {"red": HIDE, "blue": INDIGO, "tan": DUSK, "light": GLOW, "dark": HIDE}),
    "shade_stalker_elite": ("skeletons/rogue", {"red": BLOOM, "blue": HIDE, "tan": ASHEN, "light": GLOW, "dark": HIDE}),
    "night_hound": ("beasts/cinder_hound", {"red": GLOW, "blue": HIDE, "tan": HIDE, "light": GLOW, "dark": HIDE}),
    "night_hound_elite": ("beasts/cinder_hound", {"red": GLOW, "blue": BLOOM, "tan": BLOOM, "light": GLOW, "dark": BLOOM}),
    "hollow_acolyte": ("undead/ash_wraith", {"red": INDIGO, "cloth": INDIGO, "blue": NIGHT, "tan": GLOW, "light": ASHEN, "dark": ASHEN}),
    "hollow_acolyte_elite": ("undead/ash_wraith", {"red": BLOOM, "cloth": BLOOM, "blue": NIGHT, "tan": GLOW, "light": ASHEN, "dark": ASHEN}),
    "umbral_colossus": ("beasts/magma_golem", {"red": GLOW, "blue": HIDE, "tan": HIDE, "light": GLOW, "dark": HIDE}),
    "umbral_colossus_elite": ("beasts/magma_golem", {"red": GLOW, "blue": BLOOM, "tan": BLOOM, "light": GLOW, "dark": BLOOM}),
}

OUTLINE_LIGHTNESS = 0.13
MONSTER_BASE_LEVEL = 0.9
OLD_MAP_WIDTH = 1200
KEPT_MAP_WIDTH = 1186
NEW_MAP_WIDTH = 1560
FRAME_THICKNESS = 6
COAST = (190, 156, 104)
OLD_SEA_DARK = (15, 21, 38)
OLD_SEA_LIGHT = (21, 29, 52)


def to_hls(pixel):
    return colorsys.rgb_to_hls(*(channel / 255 for channel in pixel[:3]))


def pick(palette, level):
    return palette[max(0, min(len(palette) - 1, round(level)))]


def map_pixels(image, convert):
    result = image.convert("RGBA")
    pixels = result.load()
    for y in range(result.height):
        for x in range(result.width):
            if pixels[x, y][3] > 0:
                pixels[x, y] = (*convert(pixels[x, y], x, y)[:3], pixels[x, y][3])
    return result


def lightness_range(image):
    values = sorted(to_hls(pixel)[1] for pixel in image.convert("RGBA").get_flattened_data() if pixel[3] > 200)
    return values[len(values) // 50], values[-1 - len(values) // 50]


def recolor_by_lightness(image, palette, darkening):
    darkest, brightest = lightness_range(image)
    span = max(0.05, brightest - darkest)

    def convert(pixel, x, y):
        if pixel[3] < 200:
            return pixel
        lightness = to_hls(pixel)[1]
        level = (lightness - darkest) / span * (len(palette) - 1) - darkening
        return pick(palette, dither(x, y, level))

    return map_pixels(image, convert)


def save(image, path):
    path.parent.mkdir(parents=True, exist_ok=True)
    image.save(path)
    print(path.relative_to(PROJECT_DIRECTORY))


def build_tiles():
    for name, (floor, wall_top, wall_front, paved) in TILE_COLORS.items():
        reference = Image.new("RGBA", (48 * generate_tiles.TILE_COUNT, 48), (*floor, 255))
        for tile_index, color in ((4, wall_top), (5, wall_front), (6, paved)):
            reference.paste((*color, 255), (48 * tile_index, 0, 48 * (tile_index + 1), 48))
        save(reference, TILE_REFERENCES_DIRECTORY / f"{name}.png")
        generate_tiles.main(name)
        recolor_fringe(FRINGES[name], name, f"fringe_{name}")


def build_liquid():
    rock = ((16, 11, 28), (34, 25, 54), (56, 43, 82), (80, 64, 110))
    liquid = ((26, 10, 58), (54, 20, 108), (92, 38, 164), (138, 70, 218), (188, 124, 250), (230, 196, 255))

    def convert(pixel, x, y):
        _, lightness, saturation = to_hls(pixel)
        if saturation < 0.45:
            return pick(rock, (lightness - 0.12) / 0.09)
        return pick(liquid, (lightness - 0.18) / 0.1)

    save(map_pixels(Image.open(TILES_DIRECTORY / "lava_liquid.png"), convert), TILES_DIRECTORY / "umbral_liquid.png")


def build_props():
    for name, (source, palette, darkening) in PROPS.items():
        save(recolor_by_lightness(Image.open(PACK_DIRECTORY / f"{source}.png"), palette, darkening), UMBRAL_DIRECTORY / f"{name}.png")


def build_houses():
    for name, (source, roof) in HOUSES.items():
        image = Image.open(PACK_DIRECTORY / f"{source}.png").convert("RGBA")
        roof_bottom = round(image.height * 0.76)

        def convert(pixel, x, y, roof=roof, roof_bottom=roof_bottom):
            hue, lightness, saturation = to_hls(pixel)
            if pixel[3] < 200 or lightness < 0.06:
                return pixel
            if 0.4 < hue < 0.6 and saturation > 0.12:
                return pick(GLOW, 2.6 + lightness * 3)
            if y < roof_bottom and (saturation < 0.32 and lightness < 0.42 or hue < 0.03 or hue > 0.95):
                return pick(roof, lightness * 9)
            if lightness > 0.6:
                return pick(ASHEN, 1.2 + lightness * 3)
            return pick(DUSK, lightness * 6.4)

        save(map_pixels(image, convert), UMBRAL_DIRECTORY / f"{name}.png")


def classify(pixel):
    hue, lightness, saturation = to_hls(pixel)
    if saturation > 0.38 and (hue < 0.045 or hue > 0.94):
        return "red"
    if saturation > 0.6 and hue < 0.15 and lightness > 0.35:
        return "red"
    if 0.45 < hue < 0.72 and saturation > 0.12:
        return "blue"
    if lightness > 0.74:
        return "light"
    if saturation > 0.55:
        return "cloth"
    if saturation > 0.2:
        return "tan"
    return "dark"


def build_monsters():
    for name, (source, palettes) in MONSTERS.items():
        def convert(pixel, x, y, palettes=palettes):
            lightness = to_hls(pixel)[1]
            if lightness < OUTLINE_LIGHTNESS:
                return (12, 8, 20)
            group = classify(pixel)
            return pick(palettes.get(group, palettes["tan"]), MONSTER_BASE_LEVEL + (lightness - 0.12) * 8.2)

        save(map_pixels(Image.open(PACK_DIRECTORY / f"{source}.png"), convert), UMBRAL_DIRECTORY / f"{name}.png")


def build_gate():
    def convert(pixel, x, y):
        lightness = to_hls(pixel)[1]
        is_portal = 14 <= x <= 33 and y >= 12
        return pick(GLOW if is_portal else NIGHT, lightness * (5.6 if is_portal else 6))

    save(map_pixels(Image.open(SPRITES_DIRECTORY / "gate_citadel.png"), convert), SPRITES_DIRECTORY / "gate_eclipse.png")


def smooth_noise(generator, width, height, cell):
    columns, rows = width // cell + 2, height // cell + 2
    grid = Image.new("L", (columns, rows))
    grid.putdata([generator.randrange(256) for _ in range(columns * rows)])
    return grid.resize((columns * cell, rows * cell), Image.BICUBIC).crop((0, 0, width, height)).load()


def blend(first, second, amount):
    amount = max(0, min(1, amount))
    return tuple(round(start + (end - start) * amount) for start, end in zip(first, second))


def draw_triangle(pixels, center_x, base_y, half_width, height, light, dark):
    for step in range(height):
        reach = half_width * step / height
        y = base_y - height + step
        for x in range(math.floor(center_x - reach), math.ceil(center_x + reach) + 1):
            edge = x <= center_x - reach + 0.5 or x >= center_x + reach - 0.5
            pixels[x, y] = (14, 9, 24) if edge or step == height - 1 else (light if x < center_x + step * 0.12 else dark)


def draw_dead_tree(pixels, x, y):
    trunk = (20, 13, 34)
    for step in range(9):
        pixels[x, y - step] = trunk
    for offset, height in ((-1, 5), (-2, 6), (-3, 8), (1, 6), (2, 7), (3, 9), (-1, 9), (1, 10)):
        pixels[x + offset, y - height] = trunk


def draw_house(pixels, x, y):
    for step in range(5):
        for offset in range(-step - 1, step + 2):
            pixels[x + offset, y - 9 + step] = (52, 34, 92) if offset < 1 else (36, 24, 66)
    for row in range(5):
        for offset in range(-4, 5):
            pixels[x + offset, y - 4 + row] = (150, 138, 170)
    for row in range(3):
        for offset in (-1, 0, 1):
            pixels[x + offset, y - 2 + row] = (214, 156, 255)


def draw_eclipse(pixels, center_x, center_y, radius):
    reach = radius * 2.2
    for y in range(round(center_y - reach), round(center_y + reach) + 1):
        for x in range(round(center_x - reach), round(center_x + reach) + 1):
            distance = math.hypot(x - center_x, y - center_y)
            if distance <= radius:
                pixels[x, y] = (8, 5, 14)
            elif distance <= radius + 2:
                pixels[x, y] = (236, 200, 255)
            elif distance <= reach:
                glow = (1 - (distance - radius) / (reach - radius)) ** 2
                pixels[x, y] = blend(pixels[x, y], (150, 80, 226), glow * 0.75)


def draw_citadel(pixels, center_x, base_y):
    for offset, height, half_width in ((-17, 26, 3), (17, 26, 3), (-9, 38, 4), (9, 38, 4), (0, 54, 5)):
        for row in range(height):
            y = base_y - row
            width = half_width if row < height * 0.72 else max(0, round(half_width * (height - row) / (height * 0.28)))
            for x in range(-width, width + 1):
                is_edge = abs(x) == width
                pixels[center_x + offset + x, y] = (12, 8, 20) if is_edge else ((62, 44, 98) if x < 1 else (40, 28, 68))
        for row in range(6, round(height * 0.7), 9):
            pixels[center_x + offset, base_y - row] = (210, 150, 255)
            pixels[center_x + offset, base_y - row - 1] = (210, 150, 255)


def draw_abyss(pixels, generator, points):
    for (start_x, start_y), (end_x, end_y) in zip(points, points[1:]):
        steps = max(abs(end_x - start_x), abs(end_y - start_y))
        for step in range(steps + 1):
            x = round(start_x + (end_x - start_x) * step / steps)
            y = round(start_y + (end_y - start_y) * step / steps + math.sin(step * 0.4) * 1.6)
            for offset in range(-3, 4):
                pixels[x, y + offset] = (14, 8, 26) if abs(offset) == 3 else (150, 74, 226) if abs(offset) < 2 else (84, 36, 150)
            if generator.random() < 0.18:
                pixels[x, y] = (232, 196, 255)


def is_umbral_land(x, y, coast_noise):
    center_x, center_y = 1372, 134
    angle = math.atan2((y - center_y) / 108, (x - center_x) / 152)
    distance = math.hypot((x - center_x) / 152, (y - center_y) / 108)
    border = 0.9 + 0.09 * math.sin(angle * 3 + 0.6) + 0.06 * math.sin(angle * 7 + 1.9) + (coast_noise[x - KEPT_MAP_WIDTH, y] / 255 - 0.5) * 0.3
    return distance < border


def is_old_land(pixel):
    return pixel[0] > pixel[2] + 14


def clear_old_border(world, generator):
    pixels = world.load()
    waves = smooth_noise(generator, 60, world.height, 14)
    for x in range(1144, KEPT_MAP_WIDTH):
        for y in range(world.height):
            is_islet = x >= 1160 and 48 <= y <= 110
            compass_distance = math.hypot(x - 1166, y - 236)
            is_compass = compass_distance < 21 and (x > 1156 or y >= 231 or not is_old_land(pixels[x, y]))
            is_compass_arrow = x >= 1160 and 206 <= y <= 220
            if is_islet or is_compass or is_compass_arrow:
                shade = blend(OLD_SEA_DARK, OLD_SEA_LIGHT, waves[x - 1144, y] / 255)
                pixels[x, y] = blend(shade, (0, 0, 0), 0.12 if (x + y) % 2 else 0)


def paint_umbral_region(world, generator):
    pixels = world.load()
    width = NEW_MAP_WIDTH - KEPT_MAP_WIDTH
    coast_noise = smooth_noise(generator, width, world.height, 14)
    cloud_noise = smooth_noise(generator, width, world.height, 34)
    grain_noise = smooth_noise(generator, width, world.height, 5)
    deep_sea, sea = (14, 18, 40), (32, 42, 84)
    land = set()
    for x in range(KEPT_MAP_WIDTH, NEW_MAP_WIDTH):
        for y in range(world.height):
            column = x - KEPT_MAP_WIDTH
            if is_umbral_land(x, y, coast_noise):
                land.add((x, y))
                shade = cloud_noise[column, y] / 255 * 0.7 + grain_noise[column, y] / 255 * 0.3
                color = blend((38, 26, 60), (82, 60, 116), shade)
                pixels[x, y] = blend(color, (0, 0, 0), 0.07 if (x + y) % 2 else 0)
                continue
            color = blend(deep_sea, sea, cloud_noise[column, y] / 255)
            edge = min(1, (x - KEPT_MAP_WIDTH) / 24)
            pixels[x, y] = blend(pixels[KEPT_MAP_WIDTH - 1, y], color, edge)
    coast = [(x, y) for x, y in land if any((x + dx, y + dy) not in land for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
    for x, y in coast:
        pixels[x, y] = blend(COAST, (150, 120, 190), 0.35)
        for depth in (1, 2):
            if (x, y + depth) not in land and y + depth < world.height:
                pixels[x, y + depth] = (12, 12, 26)
    for x, y in coast:
        distance = 7
        direction = math.atan2(y - 134, x - 1372)
        wave_x, wave_y = round(x + math.cos(direction) * distance), round(y + math.sin(direction) * distance)
        is_dash = math.floor(direction * 14) % 3 != 0
        if is_dash and KEPT_MAP_WIDTH + 24 < wave_x < NEW_MAP_WIDTH and 0 <= wave_y < world.height and (wave_x, wave_y) not in land:
            pixels[wave_x, wave_y] = (74, 92, 150)


def decorate_umbral_region(world, generator):
    pixels = world.load()
    for x, y in ((1262, 188), (1278, 178), (1290, 194), (1268, 176), (1304, 184)):
        draw_house(pixels, x, y)
    for x, y in ((1272, 132), (1282, 122), (1290, 136), (1300, 118), (1308, 130), (1316, 114), (1262, 120), (1298, 146), (1322, 140), (1286, 106)):
        draw_dead_tree(pixels, x, y)
    for x, y in ((1352, 206), (1362, 212), (1372, 204), (1376, 212), (1392, 200), (1366, 194), (1386, 192), (1402, 190)):
        for row in range(6):
            for offset in (-1, 0, 1):
                pixels[x + offset, y - row] = (152, 142, 178) if offset < 1 else (104, 94, 132)
        pixels[x, y - 6] = (152, 142, 178)
        for offset in (-2, -1, 0, 1, 2):
            pixels[x + offset, y + 1] = (18, 12, 30)
    draw_abyss(pixels, generator, ((1352, 92), (1372, 104), (1390, 98), (1408, 116), (1428, 122)))
    draw_abyss(pixels, generator, ((1390, 98), (1398, 82), (1414, 74)))
    for x, y, width, height in ((1440, 172, 10, 20), (1456, 184, 12, 25), (1474, 174, 9, 18), (1428, 196, 9, 17), (1482, 194, 8, 15), (1360, 72, 9, 17), (1340, 84, 8, 14)):
        draw_triangle(pixels, x, y, width, height, (72, 54, 108), (42, 30, 68))
    draw_eclipse(pixels, 1452, 66, 15)
    draw_citadel(pixels, 1452, 138)


def move_frame(world, reference_image):
    right_edge = reference_image.crop((OLD_MAP_WIDTH - FRAME_THICKNESS, 0, OLD_MAP_WIDTH, reference_image.height))
    top_strip = reference_image.crop((700, 0, 760, FRAME_THICKNESS))
    bottom_strip = reference_image.crop((700, reference_image.height - FRAME_THICKNESS, 760, reference_image.height))
    for x in range(KEPT_MAP_WIDTH, NEW_MAP_WIDTH, 60):
        world.paste(top_strip, (x, 0))
        world.paste(bottom_strip, (x, reference_image.height - FRAME_THICKNESS))
    world.paste(right_edge, (NEW_MAP_WIDTH - FRAME_THICKNESS, 0))
    corner_size = 13
    for y in (0, reference_image.height - corner_size):
        corner = reference_image.crop((OLD_MAP_WIDTH - corner_size, y, OLD_MAP_WIDTH, y + corner_size))
        world.paste(corner, (NEW_MAP_WIDTH - corner_size, y))


def move_compass(world, reference_image):
    pixels = world.load()
    reference = reference_image.load()
    for x in range(1146, 1188):
        for y in range(208, 256):
            red, green, blue = reference[x, y][:3]
            is_compass = red > blue + 8 and red > 55
            if is_compass and math.hypot(x - 1166, y - 236) < 18:
                pixels[x + 356, y] = (red, green, blue)


def build_world_map():
    if not WORLD_MAP_REFERENCE.exists():
        WORLD_MAP_REFERENCE.parent.mkdir(parents=True, exist_ok=True)
        Image.open(WORLD_MAP_PATH).save(WORLD_MAP_REFERENCE)
    reference = Image.open(WORLD_MAP_REFERENCE).convert("RGB")
    world = Image.new("RGB", (NEW_MAP_WIDTH, reference.height))
    world.paste(reference, (0, 0))
    generator = random.Random(5)
    clear_old_border(world, generator)
    paint_umbral_region(world, generator)
    decorate_umbral_region(world, generator)
    move_compass(world, reference)
    move_frame(world, reference)
    save(world, WORLD_MAP_PATH)


BUILDERS = {
    "tiles": build_tiles,
    "liquid": build_liquid,
    "props": build_props,
    "houses": build_houses,
    "monsters": build_monsters,
    "gate": build_gate,
    "map": build_world_map,
}


if __name__ == "__main__":
    for builder_name, build in BUILDERS.items():
        if len(sys.argv) == 1 or builder_name in sys.argv[1:]:
            build()
