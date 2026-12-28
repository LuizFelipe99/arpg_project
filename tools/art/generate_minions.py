import colorsys
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
PACK_DIRECTORY = PROJECT_DIRECTORY / "assets" / "pixel_crawler"
MINION_DIRECTORY = PACK_DIRECTORY / "minions"
SKILL_DIRECTORY = PROJECT_DIRECTORY / "assets" / "skills"
BOW_PATH = PROJECT_DIRECTORY / "assets" / "items" / "bow_venom.png"

FRAME_SIZE = (320, 192)
COLUMN_COUNT = 6
IDLE_FRAMES = 4
RUN_FRAMES = 6
BLADE_AREA = (178, 30, 270, 137)
BLADE_EDGE = 184
HAND_AREA = (166, 134, 202, 168)
BOW_SCALE = 0.86
BOW_GRIP = (69, 64)
BOW_STRING = (36, 14, 114)
DRAWN_STRING_EDGE = 35
HAND_CENTER = (194, 146)
BONE_LIGHTNESS = 0.52
OUTLINE = (18, 16, 22, 255)
STRING_COLOR = (222, 240, 206, 255)
ARROW_COLOR = (236, 226, 200, 255)
ARROW_TIP = (150, 232, 110, 255)
PULL_BY_STRIKE_FRAME = (8, 18, 24, 0, 0)

ICON_SIZE = 128
ICON_DETAIL = 4
BONE = (232, 228, 212)
ICON_OUTLINE = (22, 20, 24)
WOOD = (150, 98, 52)
GLOW = (150, 232, 110)
ROBE = (74, 58, 104)


def shift_hue(image, find_target):
    result = image.copy()
    pixels = result.load()
    for y in range(result.height):
        for x in range(result.width):
            red, green, blue, alpha = pixels[x, y]
            if alpha == 0:
                continue
            hue, lightness, saturation = colorsys.rgb_to_hls(red / 255, green / 255, blue / 255)
            if (target := find_target(hue, lightness, saturation)) is None:
                continue
            channels = colorsys.hls_to_rgb(*target)
            pixels[x, y] = (*(round(channel * 255) for channel in channels), alpha)
    return result


def tint_hood(hue, lightness, saturation):
    is_red = hue < 0.045 or hue > 0.92
    if not is_red or saturation < 0.25 or lightness < 0.1:
        return None
    return 0.31, lightness * 0.92, saturation * 0.62


def tint_robe(hue, lightness, saturation):
    if not 0.45 < hue < 0.75 or saturation < 0.15:
        return None
    if lightness > BONE_LIGHTNESS:
        return 0.13, min(0.95, lightness * 1.04), 0.3
    return 0.3, lightness, saturation * 0.7


def read_frame(sheet, row, column):
    width, height = FRAME_SIZE
    return sheet.crop((column * width, row * height, (column + 1) * width, (row + 1) * height))


def is_blade(pixel):
    red, green, blue, alpha = pixel
    if alpha == 0:
        return False
    hue, lightness, saturation = colorsys.rgb_to_hls(red / 255, green / 255, blue / 255)
    return 0.045 <= hue <= 0.2 and lightness > 0.22 and saturation > 0.12


def remove_blade(frame):
    pixels = frame.load()
    left, top, right, bottom = BLADE_AREA
    for y in range(top, bottom):
        for x in range(left, right):
            if x >= BLADE_EDGE:
                pixels[x, y] = (0, 0, 0, 0)
            elif is_blade(pixels[x, y]):
                pixels[x, y] = OUTLINE


def create_bow(pull):
    bow = Image.open(BOW_PATH).convert("RGBA")
    bow.paste((0, 0, 0, 0), (0, 0, DRAWN_STRING_EDGE, bow.height))
    size = round(bow.width * BOW_SCALE)
    canvas = Image.new("RGBA", FRAME_SIZE)
    left = round(HAND_CENTER[0] - BOW_GRIP[0] * BOW_SCALE)
    top = round(HAND_CENTER[1] - BOW_GRIP[1] * BOW_SCALE)
    string_x, string_top, string_bottom = (value * BOW_SCALE for value in BOW_STRING)
    nock = (left + string_x - pull, HAND_CENTER[1])
    draw = ImageDraw.Draw(canvas)
    ends = ((left + string_x, top + string_top), (left + string_x, top + string_bottom))
    draw.line((ends[0], nock, ends[1]), fill=STRING_COLOR, width=2)
    canvas.alpha_composite(bow.resize((size, size), Image.Resampling.LANCZOS), (left, top))
    if pull > 0:
        draw_arrow(draw, nock)
    return canvas


def draw_arrow(draw, nock):
    tip = (nock[0] + 58, nock[1])
    draw.line((nock, tip), fill=OUTLINE, width=6)
    draw.line((nock, tip), fill=ARROW_COLOR, width=2)
    draw.polygon((tip[0] + 12, tip[1], tip[0] - 3, tip[1] - 7, tip[0] - 3, tip[1] + 7), fill=ARROW_TIP, outline=OUTLINE)


def dress_archer(frame, pull):
    hand = frame.crop(HAND_AREA)
    remove_blade(frame)
    frame.alpha_composite(create_bow(pull))
    frame.alpha_composite(keep_hand(hand), HAND_AREA[:2])
    return frame


def keep_hand(area):
    pixels = area.load()
    for y in range(area.height):
        for x in range(area.width):
            red, green, blue, alpha = pixels[x, y]
            if alpha == 0 or min(red, green, blue) < 130:
                pixels[x, y] = (0, 0, 0, 0)
    return area


def paste_frame(sheet, frame, row, column):
    sheet.paste(frame, (column * FRAME_SIZE[0], row * FRAME_SIZE[1]))


def create_sheet():
    return Image.new("RGBA", (FRAME_SIZE[0] * COLUMN_COUNT, FRAME_SIZE[1] * 3))


def generate_archer():
    source = shift_hue(Image.open(PACK_DIRECTORY / "skeletons" / "rogue.png").convert("RGBA"), tint_hood)
    sheet = create_sheet()
    for column in range(IDLE_FRAMES):
        paste_frame(sheet, dress_archer(read_frame(source, 0, column), 0), 0, column)
    for column in range(RUN_FRAMES):
        paste_frame(sheet, dress_archer(read_frame(source, 1, column), 0), 1, column)
    for column, pull in enumerate(PULL_BY_STRIKE_FRAME):
        paste_frame(sheet, dress_archer(read_frame(source, 0, 0), pull), 2, column)
    sheet.save(MINION_DIRECTORY / "archer.png")


def generate_mage():
    source = Image.open(PACK_DIRECTORY / "undead" / "ice_wraith.png").convert("RGBA")
    rows = source.crop((0, 0, FRAME_SIZE[0] * COLUMN_COUNT, FRAME_SIZE[1] * 3))
    shift_hue(rows, tint_robe).save(MINION_DIRECTORY / "mage.png")


def scale(points):
    return [(x * ICON_DETAIL, y * ICON_DETAIL) for x, y in points]


def draw_shape(draw, points, fill, width=4):
    detailed = scale(points)
    draw.line(detailed + detailed[:2], fill=ICON_OUTLINE, width=width * 2 * ICON_DETAIL, joint="curve")
    draw.polygon(detailed, fill=fill)


def draw_stroke(draw, points, fill, width):
    detailed = scale(points)
    draw.line(detailed, fill=ICON_OUTLINE, width=(width + 7) * ICON_DETAIL, joint="curve")
    draw.line(detailed, fill=fill, width=width * ICON_DETAIL, joint="curve")


def draw_disc(draw, center, radius, fill, outline=4):
    x, y = (value * ICON_DETAIL for value in center)
    outer, inner = (radius + outline) * ICON_DETAIL, radius * ICON_DETAIL
    draw.ellipse((x - outer, y - outer, x + outer, y + outer), fill=ICON_OUTLINE)
    draw.ellipse((x - inner, y - inner, x + inner, y + inner), fill=fill)


def draw_skull(draw, center, radius):
    x, y = center
    jaw = [(x - radius * 0.55, y + radius * 0.5), (x + radius * 0.55, y + radius * 0.5),
           (x + radius * 0.48, y + radius * 1.35), (x - radius * 0.48, y + radius * 1.35)]
    draw_shape(draw, jaw, BONE)
    draw_disc(draw, center, radius, BONE)
    draw.polygon(scale(jaw), fill=BONE)
    for side in (-1, 1):
        draw_disc(draw, (x + side * radius * 0.42, y + radius * 0.15), radius * 0.24, ICON_OUTLINE, 0)
    for offset in (-0.22, 0.0, 0.22):
        line = [(x + radius * offset, y + radius * 0.95), (x + radius * offset, y + radius * 1.35)]
        draw.line(scale(line), fill=ICON_OUTLINE, width=2 * ICON_DETAIL)


def create_icon_base():
    base = Image.open(SKILL_DIRECTORY / "legion.png").convert("RGBA")
    size = ICON_SIZE * ICON_DETAIL
    canvas = Image.new("RGBA", (size, size), (20, 56, 12, 255))
    glow = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse((size * 0.12, size * 0.12, size * 0.88, size * 0.88), fill=(62, 140, 34, 255))
    canvas.alpha_composite(glow.filter(ImageFilter.GaussianBlur(size * 0.12)))
    return canvas, base.getchannel("A")


def save_icon(canvas, mask, name):
    icon = canvas.resize((ICON_SIZE, ICON_SIZE), Image.Resampling.LANCZOS)
    frame = ImageDraw.Draw(icon)
    frame.rounded_rectangle((1, 1, ICON_SIZE - 2, ICON_SIZE - 2), radius=12, outline=(52, 62, 50, 255), width=3)
    icon.putalpha(mask)
    icon.save(SKILL_DIRECTORY / f"{name}.png")


def generate_archer_icon():
    canvas, mask = create_icon_base()
    draw = ImageDraw.Draw(canvas)
    draw_skull(draw, (44, 56), 27)
    curve = [(74 + 32 * math.cos(angle), 64 + 46 * math.sin(angle)) for angle in
             (math.radians(value) for value in range(-80, 81, 8))]
    draw_stroke(draw, [curve[0], curve[-1]], BONE, 1)
    draw_stroke(draw, curve, WOOD, 7)
    draw_stroke(draw, [(66, 64), (112, 64)], BONE, 3)
    draw_shape(draw, [(122, 64), (106, 55), (106, 73)], GLOW, 3)
    save_icon(canvas, mask, "bone_archers")


def generate_mage_icon():
    canvas, mask = create_icon_base()
    draw = ImageDraw.Draw(canvas)
    draw_shape(draw, [(14, 118), (22, 84), (50, 74), (78, 84), (86, 118)], ROBE)
    draw_skull(draw, (50, 52), 27)
    draw_stroke(draw, [(100, 118), (100, 40)], WOOD, 6)
    draw_disc(draw, (100, 30), 15, GLOW)
    draw_disc(draw, (95, 25), 5, (226, 255, 204), 0)
    save_icon(canvas, mask, "bone_mages")


def generate_pact_icon():
    canvas, mask = create_icon_base()
    draw = ImageDraw.Draw(canvas)
    draw_skull(draw, (64, 40), 25)
    loop = [(64 + 42 * math.cos(angle) / (1 + math.sin(angle) ** 2),
             96 + 46 * math.sin(angle) * math.cos(angle) / (1 + math.sin(angle) ** 2))
            for angle in (math.radians(value) for value in range(0, 366, 6))]
    draw_stroke(draw, loop, GLOW, 7)
    save_icon(canvas, mask, "eternal_pact")


def main():
    MINION_DIRECTORY.mkdir(exist_ok=True)
    generate_archer()
    generate_mage()
    generate_archer_icon()
    generate_mage_icon()
    generate_pact_icon()


if __name__ == "__main__":
    main()
