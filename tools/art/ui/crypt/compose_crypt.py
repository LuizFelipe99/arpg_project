import argparse
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "brand"))

from compose_brand import add_glow, crop_to_content, radial, to_image, value_noise

ASSETS = Path(__file__).resolve().parents[4] / "assets" / "ui"
CRYPT = ASSETS / "crypt"
DENSITY = 3
BUTTONS = ("button", "button_hover", "button_pressed", "button_active", "button_disabled")
CURSORS = {"dagger": (255, 150, 60), "claw": (255, 190, 110), "crystal": (90, 170, 255)}
CURSOR_SIZE = 256
CURSOR_MARGIN = 5
CURSOR_TIP = 22
PRESSED_SCALE = 0.84
PRESSED_TURN = 9
PLAQUES = ("title", "primary", "primary_hover", "primary_disabled")
EQUIPMENT_SIZE = (1284, 840)


class RenderedPiece:
    def __init__(self, path, units_wide):
        self.picture = Image.open(path).convert("RGBA")
        self.density = self.picture.width / units_wide

    def cut(self, left, top, right, bottom, share):
        box = tuple(round(side * self.density) for side in (left, top, right, bottom))
        size = (round((right - left) * share * DENSITY), round((bottom - top) * share * DENSITY))
        return self.picture.crop(box).resize(size, Image.LANCZOS)


def add_shadow(picture, radius, strength, drop):
    mask = picture.getchannel("A").filter(ImageFilter.GaussianBlur(radius)).point(lambda value: int(value * strength))
    shadow = Image.new("RGBA", picture.size, (0, 0, 0, 255))
    shadow.putalpha(ImageChops.offset(mask, 0, drop))
    shadow.alpha_composite(picture)
    return shadow


def shade_down(picture, top, bottom):
    pixels = np.asarray(picture, dtype=float).copy()
    pixels[..., :3] *= np.linspace(top, bottom, picture.height)[:, None, None]
    return Image.fromarray(np.clip(pixels, 0, 255).astype(np.uint8))


def measure_edges(width, height):
    x, y = np.meshgrid(np.arange(width), np.arange(height))
    return np.minimum(np.minimum(x, width - 1 - x), np.minimum(y, height - 1 - y)).astype(float)


def create_light_frame(size, start, line_width, line_strength, haze, reach):
    scale = 2
    edge = measure_edges(size[0] * scale, size[1] * scale) / (DENSITY * scale)
    line = np.clip((edge - start) / 0.25 + 0.5, 0, 1) * np.clip((start + line_width - edge) / 0.25 + 0.5, 0, 1)
    inside = np.where(edge > start, haze * np.exp(-(edge - start) / reach), 0)
    alpha = np.clip(line * line_strength + inside, 0, 1) * 255
    white = np.full((*alpha.shape, 3), 255.0)
    return Image.fromarray(np.dstack([white, alpha]).astype(np.uint8)).resize(size, Image.LANCZOS)


def save_window(renders):
    piece = RenderedPiece(renders / "window.png", 352)
    piece.picture = add_shadow(piece.picture, 6 * piece.density, 0.75, round(1.7 * piece.density))
    piece.cut(0, 0, 352, 352, 0.85).save(CRYPT / "window.png")


def create_wall(size):
    smoke = value_noise(size, size, size // 3, 5)
    light = np.clip(radial(size, size, 0.5, 0.32, 0.68, 0.66) * 0.75 + 0.3 * (smoke - 0.35), 0, 1)
    stops = [0, 0.45, 0.8, 1]
    shades = ((8, 7, 10), (21, 17, 24), (34, 26, 34), (43, 32, 40))
    colors = np.dstack([np.interp(light, stops, [shade[channel] for shade in shades]) for channel in range(3)])
    embers = radial(size, size, 0.5, 1.05, 0.83, 0.67) ** 2 * (0.35 + 0.8 * smoke)
    colors += embers[..., None] * np.array((52, 14, 6))
    return colors + np.random.default_rng(1).uniform(-0.8, 0.8, colors.shape)


def save_walls():
    to_image(create_wall(768)).convert("RGB").save(CRYPT / "body.png")
    panel = to_image(create_wall(256) * 0.8)
    panel.putalpha(245)
    panel.save(CRYPT / "panel.png")


def save_buttons(renders):
    piece = RenderedPiece(renders / "buttons.png", 400)
    for index, name in enumerate(BUTTONS):
        center = 40 + index * 80
        button = piece.cut(center - 33.5, 6.5, center + 33.5, 73.5, 0.8)
        shade_down(button, 1.35, 0.72).save(CRYPT / f"{name}.png")


def save_slot(renders):
    slot = RenderedPiece(renders / "slot.png", 64).cut(1.5, 1.5, 62.5, 62.5, 0.72)
    slot.save(CRYPT / "slot.png")
    create_light_frame(slot.size, 3.3, 1.0, 1.0, 0.42, 4.0).save(CRYPT / "slot_glow.png")


def save_plaques(renders):
    for name in PLAQUES:
        plaque = RenderedPiece(renders / f"{name}.png", 300).cut(12, 7, 288, 49, 1)
        shade_down(plaque, 1.4, 0.68).save(CRYPT / f"{name}.png")


def save_card(renders):
    card = RenderedPiece(renders / "thin_frame.png", 96).cut(3, 3, 93, 93, 0.75)
    card.save(CRYPT / "card.png")
    create_light_frame(card.size, 5.2, 1.0, 0.95, 0.14, 7.0).save(CRYPT / "card_glow.png")


def save_portrait(renders):
    RenderedPiece(renders / "portrait.png", 120).cut(4, 2, 116, 118, 1).save(CRYPT / "portrait.png")
    RenderedPiece(renders / "level_badge.png", 60).cut(4, 4, 56, 66, 1).save(CRYPT / "level_badge.png")
    RenderedPiece(renders / "paragon_badge.png", 60).cut(1, 1, 59, 59, 1).save(CRYPT / "paragon_badge.png")


def save_controls(renders):
    RenderedPiece(renders / "bar.png", 120).cut(3, 2, 117, 30, 0.6).save(CRYPT / "bar.png")
    piece = RenderedPiece(renders / "round_buttons.png", 192)
    for center, name in ((48, "round_button"), (144, "round_button_pressed")):
        piece.cut(center - 45, 3, center + 45, 93, 1).save(CRYPT / f"{name}.png")


def save_equipment(renders):
    picture = Image.open(renders / "alcove.png").convert("RGB").resize((1712, 1120), Image.LANCZOS)
    width, height = picture.size
    border = np.clip(measure_edges(width, height) / 110, 0, 1) ** 0.7
    colors = np.clip(np.asarray(picture, dtype=float) * 1.15, 0, 255) * (0.25 + 0.75 * border)[..., None]
    colors += radial(width, height, 0.5, 0.5, 0.59, 0.59)[..., None] * np.array((16, 15, 22))
    picture = to_image(colors)
    brush = ImageDraw.Draw(picture)
    for inset, color, line in ((0, (6, 5, 8), 10), (8, (120, 82, 34), 5), (13, (20, 14, 10), 4)):
        brush.rectangle((inset, inset, width - 1 - inset, height - 1 - inset), outline=(*color, 255), width=line)
    picture.resize(EQUIPMENT_SIZE, Image.LANCZOS).save(ASSETS / "equipment_background.png")


def save_helmet(path):
    helmet = crop_to_content(Image.open(path).convert("RGBA"))
    helmet.thumbnail((720, 720), Image.LANCZOS)
    canvas = Image.new("RGBA", (helmet.width + 160, helmet.height + 160))
    canvas.paste(helmet, (80, 80))
    add_shadow(add_glow(canvas, 22, 0.9), 16, 0.7, 6).save(CRYPT / "helmet.png")


def outline(picture, width):
    edge = picture.getchannel("A").filter(ImageFilter.MaxFilter(width * 2 + 1)).filter(ImageFilter.GaussianBlur(1.2))
    dark = Image.new("RGBA", picture.size, (8, 5, 8, 255))
    dark.putalpha(edge)
    dark.alpha_composite(picture)
    return dark


def add_halo(picture, color):
    halo = Image.new("RGBA", picture.size, (*color, 255))
    halo.putalpha(picture.getchannel("A").filter(ImageFilter.GaussianBlur(9)).point(lambda value: int(value * 0.7)))
    halo.alpha_composite(shade_down(picture, 1.3, 1.3))
    return halo


def press(picture):
    shift = CURSOR_TIP * (1 - 1 / PRESSED_SCALE)
    matrix = (1 / PRESSED_SCALE, 0, shift, 0, 1 / PRESSED_SCALE, shift)
    smaller = picture.transform(picture.size, Image.AFFINE, matrix, Image.BICUBIC)
    return shade_down(smaller.rotate(PRESSED_TURN, Image.BICUBIC, center=(CURSOR_TIP,) * 2), 1.05, 1.05)


def save_cursors(renders):
    folder = ASSETS / "cursors"
    folder.mkdir(parents=True, exist_ok=True)
    for name, color in CURSORS.items():
        render = Image.open(renders / f"cursor_{name}.png").convert("RGBA")
        render.thumbnail((CURSOR_SIZE - 2 * CURSOR_MARGIN,) * 2, Image.LANCZOS)
        picture = Image.new("RGBA", (CURSOR_SIZE,) * 2)
        picture.paste(render, (CURSOR_MARGIN,) * 2)
        cursor = outline(shade_down(picture, 1.25, 1.1), 4)
        cursor.save(folder / f"{name}.png")
        bright = add_halo(cursor, color)
        bright.save(folder / f"{name}_bright.png")
        press(bright).save(folder / f"{name}_pressed.png")


def save_interface(renders):
    save_walls()
    for save in (
            save_window, save_buttons, save_slot, save_plaques, save_card, save_portrait, save_controls, save_equipment):
        save(renders)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--renders", type=Path)
    parser.add_argument("--helmet", type=Path)
    parser.add_argument("--cursors", type=Path)
    arguments = parser.parse_args()
    CRYPT.mkdir(parents=True, exist_ok=True)
    if arguments.renders:
        save_interface(arguments.renders)
    if arguments.helmet:
        save_helmet(arguments.helmet)
    if arguments.cursors:
        save_cursors(arguments.cursors)


if __name__ == "__main__":
    main()
