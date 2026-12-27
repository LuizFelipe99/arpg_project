import colorsys
import sys
from pathlib import Path

from PIL import Image

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
PROPS_DIRECTORY = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals" / "pixel_crawler"
TILES_DIRECTORY = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals" / "tiles"
TILE_SIZE = 48
WALL_TOP_TILE = 4


def average_wall_color(tile_name):
    atlas = Image.open(TILES_DIRECTORY / f"{tile_name}.png").convert("RGB")
    region = atlas.crop((WALL_TOP_TILE * TILE_SIZE, 0, (WALL_TOP_TILE + 1) * TILE_SIZE, TILE_SIZE))
    pixels = list(region.get_flattened_data())
    return tuple(sum(channel) / len(pixels) / 255 for channel in zip(*pixels))


def average_lightness(image):
    lightness_values = [
        colorsys.rgb_to_hls(red / 255, green / 255, blue / 255)[1]
        for red, green, blue, alpha in image.get_flattened_data()
        if alpha > 0
    ]
    return sum(lightness_values) / len(lightness_values)


def recolor(source_name, tile_name, target_name):
    source = Image.open(PROPS_DIRECTORY / f"{source_name}.png").convert("RGBA")
    target_hue, target_lightness, target_saturation = colorsys.rgb_to_hls(*average_wall_color(tile_name))
    lightness_offset = target_lightness - average_lightness(source)
    result = Image.new("RGBA", source.size)
    result_pixels = result.load()
    source_pixels = source.load()
    for y in range(source.height):
        for x in range(source.width):
            red, green, blue, alpha = source_pixels[x, y]
            if alpha == 0:
                continue
            lightness = colorsys.rgb_to_hls(red / 255, green / 255, blue / 255)[1]
            new_lightness = min(1.0, max(0.0, lightness + lightness_offset))
            new_red, new_green, new_blue = colorsys.hls_to_rgb(target_hue, new_lightness, target_saturation)
            result_pixels[x, y] = (round(new_red * 255), round(new_green * 255), round(new_blue * 255), alpha)
    result.save(PROPS_DIRECTORY / f"{target_name}.png")
    print(f"borda {target_name}.png")


if __name__ == "__main__":
    recolor(sys.argv[1], sys.argv[2], sys.argv[3])
