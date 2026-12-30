import argparse
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

PROJECT = Path(__file__).resolve().parents[3]
GAME_ICONS = PROJECT / "assets" / "brand"
LAUNCHER_ASSETS = PROJECT / "launcher" / "ArpgLauncher.App" / "Assets"
WINDOWS_SIZES = [16, 20, 24, 32, 40, 48, 64, 128, 256]
TILE_SIZE = 1024
PORTAL_CENTER_Y = 0.43
PORTAL_RADIUS = 0.302
EMBER = (255, 92, 16)
EYE_CORE = (255, 214, 110)
SIMPLE_ICON_LIMIT = 40


def value_noise(width, height, cell, seed):
    generator = np.random.default_rng(seed)
    total = np.zeros((height, width))
    weight, amount = 1.0, 0.0
    while cell >= 4:
        grid = generator.random((height // cell + 3, width // cell + 3)) * 255
        layer = Image.fromarray(grid.astype(np.uint8)).resize(
            (int(grid.shape[1] * cell), int(grid.shape[0] * cell)), Image.BICUBIC)
        total += np.asarray(layer, dtype=float)[:height, :width] / 255 * weight
        amount += weight
        weight *= 0.55
        cell //= 2
    return total / amount


def radial(width, height, center_x, center_y, radius_x, radius_y):
    x, y = np.meshgrid(np.arange(width) / width, np.arange(height) / height)
    return np.clip(1 - np.hypot((x - center_x) / radius_x, (y - center_y) / radius_y), 0, 1)


def to_image(colors):
    return Image.fromarray(np.clip(colors, 0, 255).astype(np.uint8)).convert("RGBA")


def tint_eyes(pixels, mask, radius):
    share = np.asarray(mask, dtype=float)[..., None] / 255
    core = np.asarray(mask.filter(ImageFilter.GaussianBlur(radius / 5)), dtype=float)[..., None] / 255
    hot = np.array(EMBER) * (1 - core ** 2) + np.array(EYE_CORE) * core ** 2
    result = pixels.copy()
    result[..., :3] = pixels[..., :3] * (1 - share) + hot * share
    return result


def add_glow(picture, radius, strength):
    pixels = np.asarray(picture.convert("RGBA"), dtype=float)
    red, green, blue, alpha = (pixels[..., channel] for channel in range(4))
    heat = np.clip((red - 215) / 40, 0, 1) * np.clip((red - blue - 40) / 60, 0, 1) * (alpha > 200)
    grain = max(3, int(radius / 5) * 2 + 1)
    mask = Image.fromarray((heat * 255).astype(np.uint8))
    mask = mask.filter(ImageFilter.MinFilter(grain)).filter(ImageFilter.MaxFilter(grain))
    pixels = tint_eyes(pixels, mask.filter(ImageFilter.GaussianBlur(radius / 12)), radius)
    halo = np.zeros(pixels.shape[:2])
    for scale, share in ((0.25, 0.5), (1.0, 0.9), (2.6, 0.9)):
        halo += np.asarray(mask.filter(ImageFilter.GaussianBlur(radius * scale)), dtype=float) / 255 * share
    halo = np.clip(halo * strength, 0, 1)[..., None]
    result = pixels.copy()
    result[..., :3] = 255 - (255 - pixels[..., :3]) * (1 - halo * np.array(EMBER) / 255)
    return Image.fromarray(result.astype(np.uint8))


def create_backdrop(size):
    smoke = value_noise(size, size, size // 4, 5)
    heat = radial(size, size, 0.5, 0.6, 0.62, 0.62) ** 1.3 * (0.45 + 0.8 * smoke)
    base = np.array((6, 10, 18)) + 14 * smoke[..., None]
    colors = base + heat[..., None] * np.array((24, 104, 178)) + (heat ** 3)[..., None] * np.array((90, 130, 90))
    return to_image(colors)


def rounded_mask(size, inset, corner):
    scale = 4
    mask = Image.new("L", (size * scale, size * scale))
    ImageDraw.Draw(mask).rounded_rectangle(
        (inset * scale, inset * scale, (size - inset) * scale - 1, (size - inset) * scale - 1), corner * scale, fill=255)
    return mask.resize((size, size), Image.LANCZOS)


def soften(values, passes):
    for _ in range(passes):
        for axis in (0, 1):
            values = (np.roll(values, 1, axis) + 2 * values + np.roll(values, -1, axis)) / 4
    return values


def create_frame(size):
    height = np.zeros((size, size))
    outer, thickness, corner = size * 0.012, size * 0.034, size * 0.17
    steps = 14
    for step in range(steps):
        share = step / (steps - 1)
        inset = outer + thickness * share
        level = np.sin(np.pi * min(1, share * 1.02))
        ring = np.asarray(rounded_mask(size, inset, corner - thickness * share), dtype=float) / 255
        height = height * (1 - ring) + ring * level * thickness * 0.8
    height = soften(height, 6)
    slope_y, slope_x = np.gradient(height)
    light = np.clip(0.45 - 0.42 * slope_x - 0.62 * slope_y, 0.04, 1.5)[..., None]
    grain = value_noise(size, size, 64, 9)[..., None]
    colors = np.array((120, 172, 206)) * light * (0.62 + 0.6 * grain)
    ring_mask = np.asarray(rounded_mask(size, outer, corner), dtype=float) - np.asarray(
        rounded_mask(size, outer + thickness, corner - thickness), dtype=float)
    frame = to_image(colors)
    frame.putalpha(Image.fromarray(np.clip(ring_mask, 0, 255).astype(np.uint8)))
    return frame


def crop_to_content(picture):
    return picture.crop(picture.getchannel("A").point(lambda value: 255 if value > 12 else 0).getbbox())


def place(canvas, picture, width_share, center_y):
    width = int(canvas.width * width_share)
    resized = picture.resize((width, round(picture.height * width / picture.width)), Image.LANCZOS)
    position = ((canvas.width - width) // 2, round(canvas.height * center_y - resized.height / 2))
    shadow = Image.new("RGBA", canvas.size)
    shadow.paste((0, 0, 0, 190), position, resized.getchannel("A"))
    canvas.alpha_composite(shadow.filter(ImageFilter.GaussianBlur(canvas.width / 45)))
    canvas.alpha_composite(resized, position)


def create_tile(helmet, helmet_share=0.86):
    tile = create_backdrop(TILE_SIZE)
    place(tile, helmet, helmet_share, 0.515)
    tile = add_glow(tile, TILE_SIZE / 34, 0.8)
    masked = Image.new("RGBA", tile.size)
    masked.paste(tile, (0, 0), rounded_mask(TILE_SIZE, TILE_SIZE * 0.014, TILE_SIZE * 0.168))
    masked.alpha_composite(create_frame(TILE_SIZE))
    return masked


def create_simple_tile(helmet):
    tile = Image.new("RGBA", (TILE_SIZE, TILE_SIZE))
    backdrop = create_backdrop(TILE_SIZE)
    face = helmet.crop((int(helmet.width * 0.07), int(helmet.height * 0.13), int(helmet.width * 0.93), int(helmet.height * 0.95)))
    brighter = np.asarray(face, dtype=float).copy()
    brighter[..., :3] = 255 * (brighter[..., :3] / 255) ** 0.72
    place(backdrop, Image.fromarray(brighter.astype(np.uint8)), 0.98, 0.5)
    backdrop = add_glow(backdrop, TILE_SIZE / 26, 1.0)
    tile.paste(backdrop, (0, 0), rounded_mask(TILE_SIZE, 0, TILE_SIZE * 0.16))
    return tile


def shrink(tile, size):
    small = tile.resize((size, size), Image.LANCZOS)
    if size > 64:
        return small
    return small.filter(ImageFilter.UnsharpMask(0.6, 90, 0))


def save_icons(helmet_render):
    helmet = crop_to_content(add_glow(helmet_render, 26, 0.8))
    tile = create_tile(helmet)
    GAME_ICONS.mkdir(parents=True, exist_ok=True)
    shrink(tile, 256).save(GAME_ICONS / "icon.png")
    shrink(tile, 192).save(GAME_ICONS / "android_icon.png")
    create_backdrop(432).convert("RGB").save(GAME_ICONS / "android_background.png")
    foreground = Image.new("RGBA", (TILE_SIZE, TILE_SIZE))
    place(foreground, helmet, 0.6, 0.5)
    foreground.resize((432, 432), Image.LANCZOS).save(GAME_ICONS / "android_foreground.png")
    simple_tile = create_simple_tile(helmet)
    layers = [shrink(simple_tile if size <= SIMPLE_ICON_LIMIT else tile, size) for size in WINDOWS_SIZES]
    for path in (GAME_ICONS / "icon.ico", LAUNCHER_ASSETS / "launcher.ico"):
        layers[-1].save(path, sizes=[(size, size) for size in WINDOWS_SIZES], append_images=layers[:-1])


def add_snow(picture, seed):
    generator = np.random.default_rng(seed)
    flakes = Image.new("RGBA", picture.size)
    brush = ImageDraw.Draw(flakes)
    for _ in range(170):
        x, y = generator.random() * picture.width, generator.random() * picture.height
        size = picture.height * (0.0006 + 0.0018 * generator.random() ** 3)
        brush.ellipse((x - size, y - size, x + size, y + size), fill=(190, 220, 255, int(30 + 110 * generator.random())))
    picture.alpha_composite(flakes.filter(ImageFilter.GaussianBlur(picture.height / 1100)))


def create_swirl(width, height):
    x, y = np.meshgrid(np.arange(width), np.arange(height))
    offset_x, offset_y = (x - width / 2) / height, y / height - PORTAL_CENTER_Y
    distance = np.hypot(offset_x, offset_y) / PORTAL_RADIUS
    turn = np.arctan2(offset_y, offset_x) + 2.6 * np.log(distance + 0.12)
    grain = value_noise(1024, 1024, 256, 61)
    column = (turn / (2 * np.pi) % 1 * 1023).astype(int)
    row = np.clip(distance * 420, 0, 1023).astype(int)
    seam = np.abs((turn / (2 * np.pi) % 1) * 2 - 1)
    streaks = grain[row, column] * (1 - seam ** 6) + grain[row, 512] * seam ** 6
    waves = 0.5 + 0.5 * np.sin(turn * 3 + streaks * 7)
    inside = np.clip((1.04 - distance) / 0.04, 0, 1)
    strength = inside * (0.16 + 0.5 * waves * streaks + 0.75 * np.clip(distance, 0, 1) ** 5)
    halo = np.clip(1 - (distance - 1) / 1.9, 0, 1) ** 2.4 * (distance > 1) * 0.55
    return strength, halo


def save_portal(render, output_path):
    width, height = render.size
    clouds = value_noise(width, height, width // 5, 31)[..., None]
    y = (np.arange(height) / height)[:, None, None]
    strength, halo = create_swirl(width, height)
    colors = np.array((5, 8, 16)) + clouds ** 2 * np.array((20, 38, 62)) * (1.1 - 0.5 * y)
    colors = colors + (halo * (0.35 + clouds[..., 0]))[..., None] * np.array((20, 82, 140))
    colors = colors + strength[..., None] * np.array((38, 128, 205)) + (strength ** 3)[..., None] * np.array((190, 200, 120))
    picture = to_image(colors)
    picture.alpha_composite(add_glow(render, height / 60, 0.7))
    fog = value_noise(width, height, width // 7, 44) * np.exp(-((y[..., 0] - 0.92) / 0.17) ** 2)
    mist = Image.new("RGBA", render.size, (58, 104, 150, 0))
    mist.putalpha(Image.fromarray((np.clip(fog, 0, 1) * 150).astype(np.uint8)))
    picture.alpha_composite(mist)
    add_snow(picture, 12)
    shade = 0.3 + 0.7 * np.clip(radial(width, height, 0.5, 0.44, 1.215 * height / width, 0.95) * 1.9, 0, 1)
    picture = to_image(np.asarray(picture.convert("RGB"), dtype=float) * shade[..., None])
    picture.convert("RGB").save(output_path, quality=88, optimize=True, progressive=True)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--icon", type=Path)
    parser.add_argument("--banner", type=Path)
    parser.add_argument("--panorama", type=Path)
    parser.add_argument("--hall", type=Path)
    arguments = parser.parse_args()
    if arguments.icon:
        save_icons(Image.open(arguments.icon).convert("RGBA"))
    if arguments.banner:
        save_portal(Image.open(arguments.banner).convert("RGBA"), LAUNCHER_ASSETS / "background.jpg")
    if arguments.panorama:
        save_portal(Image.open(arguments.panorama).convert("RGBA"), GAME_ICONS / "portal.jpg")
    if arguments.hall:
        save_portal(Image.open(arguments.hall).convert("RGBA"), GAME_ICONS / "hall.jpg")


if __name__ == "__main__":
    main()
