import math
import sys
from pathlib import Path

import cairocffi as cairo
from PIL import Image

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
REFERENCE_PATH = Path(__file__).resolve().parent / "directional_references" / "viking_raider_body.png"
OUTPUT_PATH = PROJECT_DIRECTORY / "assets" / "skins" / "viking_raider" / "body.png"
FRAME_SIZE = 256
FRAME_COUNT = 8
OUTLINE_WIDTH = 5.0

OUTLINE = (0.12, 0.05, 0.02)
STEEL_LIGHT = (0.84, 0.86, 0.9)
STEEL = (0.6, 0.65, 0.71)
STEEL_DARK = (0.38, 0.44, 0.52)
GOLD = (0.86, 0.6, 0.2)
GOLD_LIGHT = (0.96, 0.78, 0.42)
HORN = (0.9, 0.84, 0.7)
HORN_DARK = (0.68, 0.56, 0.4)
HAIR = (0.82, 0.5, 0.13)
HAIR_LIGHT = (0.92, 0.64, 0.24)
HAIR_DARK = (0.6, 0.32, 0.07)
CAPE = (0.7, 0.19, 0.13)
CAPE_DARK = (0.5, 0.12, 0.09)
CAPE_LIGHT = (0.82, 0.3, 0.2)
FUR = (0.34, 0.2, 0.08)
FUR_LIGHT = (0.48, 0.3, 0.12)
SKIN = (0.94, 0.75, 0.56)
SKIN_DARK = (0.8, 0.56, 0.38)
WOOD = (0.58, 0.36, 0.16)
WOOD_DARK = (0.42, 0.24, 0.1)
IRON = (0.42, 0.46, 0.52)
LEATHER = (0.3, 0.18, 0.07)
TROUSERS = (0.42, 0.26, 0.12)
TROUSERS_DARK = (0.3, 0.18, 0.08)
BOOT = (0.22, 0.12, 0.05)


def fill_and_outline(context, color, outline=True):
    context.set_source_rgb(*color)
    context.fill_preserve()
    if outline:
        context.set_source_rgb(*OUTLINE)
        context.set_line_width(OUTLINE_WIDTH)
        context.stroke()
    else:
        context.new_path()


def shade(context, path_builder, color):
    context.save()
    path_builder()
    context.clip()
    context.set_source_rgb(*color)
    context.paint()
    context.restore()


def rounded_rect(context, left, top, width, height, radius):
    context.new_sub_path()
    context.arc(left + width - radius, top + radius, radius, -math.pi / 2, 0)
    context.arc(left + width - radius, top + height - radius, radius, 0, math.pi / 2)
    context.arc(left + radius, top + height - radius, radius, math.pi / 2, math.pi)
    context.arc(left + radius, top + radius, radius, math.pi, 3 * math.pi / 2)
    context.close_path()


def draw_leg(context, left, top, lift):
    rounded_rect(context, left, top, 24, 40 - lift, 6)
    fill_and_outline(context, TROUSERS)
    context.save()
    rounded_rect(context, left, top, 24, 40 - lift, 6)
    context.clip()
    context.rectangle(left + 15, top, 12, 40)
    context.set_source_rgb(*TROUSERS_DARK)
    context.fill()
    context.restore()
    rounded_rect(context, left - 2, top + 30 - lift, 28, 16, 6)
    fill_and_outline(context, BOOT)


def draw_cape(context, center_x, top, sway):
    def cape_path():
        context.move_to(center_x - 46, top)
        context.line_to(center_x + 46, top)
        context.curve_to(center_x + 54, top + 40, center_x + 56 + sway, top + 70, center_x + 50 + sway, top + 82)
        context.curve_to(center_x + 20 + sway, top + 90, center_x - 20 + sway, top + 90, center_x - 50 + sway, top + 82)
        context.curve_to(center_x - 56 + sway, top + 70, center_x - 54, top + 40, center_x - 46, top)
        context.close_path()

    cape_path()
    fill_and_outline(context, CAPE)
    context.save()
    cape_path()
    context.clip()
    for fold_x in (-30, 0, 28):
        context.move_to(center_x + fold_x, top + 20)
        context.curve_to(center_x + fold_x - 4, top + 46, center_x + fold_x + sway * 0.6, top + 70, center_x + fold_x + sway, top + 92)
        context.set_source_rgb(*CAPE_DARK)
        context.set_line_width(7)
        context.stroke()
    context.move_to(center_x - 40, top + 10)
    context.curve_to(center_x - 46, top + 50, center_x - 48, top + 80, center_x - 46 + sway, top + 100)
    context.set_source_rgb(*CAPE_LIGHT)
    context.set_line_width(6)
    context.stroke()
    context.restore()


def draw_arm(context, shoulder_x, shoulder_y, swing):
    hand_y = shoulder_y + 58
    rounded_rect(context, shoulder_x - 11, shoulder_y + swing * 0.3, 22, hand_y - shoulder_y, 10)
    fill_and_outline(context, SKIN)
    context.save()
    rounded_rect(context, shoulder_x - 11, shoulder_y + swing * 0.3, 22, hand_y - shoulder_y, 10)
    context.clip()
    context.rectangle(shoulder_x + 3, shoulder_y, 10, 80)
    context.set_source_rgb(*SKIN_DARK)
    context.fill()
    context.restore()
    rounded_rect(context, shoulder_x - 13, shoulder_y + 30 + swing * 0.3, 26, 12, 4)
    fill_and_outline(context, GOLD)


def draw_shield(context, center_x, center_y):
    context.arc(center_x, center_y, 36, 0, math.tau)
    fill_and_outline(context, WOOD)
    context.save()
    context.arc(center_x, center_y, 36, 0, math.tau)
    context.clip()
    for plank_x in (-18, 0, 18):
        context.move_to(center_x + plank_x, center_y - 40)
        context.line_to(center_x + plank_x, center_y + 40)
        context.set_source_rgb(*WOOD_DARK)
        context.set_line_width(3)
        context.stroke()
    context.restore()
    context.arc(center_x, center_y, 36, 0, math.tau)
    context.set_source_rgb(*IRON)
    context.set_line_width(6)
    context.stroke()
    rounded_rect(context, center_x - 24, center_y - 6, 48, 12, 4)
    fill_and_outline(context, LEATHER)


def draw_fur_collar(context, center_x, top):
    context.move_to(center_x - 52, top + 16)
    for bump in range(9):
        bump_x = center_x - 52 + bump * 13
        context.curve_to(bump_x + 2, top - 6, bump_x + 11, top - 6, bump_x + 13, top + 8)
    context.curve_to(center_x + 60, top + 26, center_x + 40, top + 34, center_x, top + 32)
    context.curve_to(center_x - 40, top + 34, center_x - 60, top + 26, center_x - 52, top + 16)
    context.close_path()
    fill_and_outline(context, FUR)
    for tuft in range(6):
        tuft_x = center_x - 40 + tuft * 16
        context.move_to(tuft_x, top + 8)
        context.line_to(tuft_x + 5, top + 20)
        context.set_source_rgb(*FUR_LIGHT)
        context.set_line_width(4)
        context.stroke()


def draw_hair(context, center_x, top, sway):
    def hair_path():
        context.move_to(center_x - 34, top)
        context.curve_to(center_x - 40, top + 24, center_x - 30, top + 40, center_x - 12, top + 44)
        context.line_to(center_x + 12, top + 44)
        context.curve_to(center_x + 30, top + 40, center_x + 40, top + 24, center_x + 34, top)
        context.close_path()

    hair_path()
    fill_and_outline(context, HAIR)
    context.save()
    hair_path()
    context.clip()
    for strand_x in (-22, -8, 6, 20):
        context.move_to(center_x + strand_x, top)
        context.curve_to(center_x + strand_x - 2, top + 16, center_x + strand_x + 2, top + 30, center_x + strand_x, top + 46)
        context.set_source_rgb(*HAIR_DARK)
        context.set_line_width(3)
        context.stroke()
    context.move_to(center_x - 28, top + 4)
    context.curve_to(center_x - 32, top + 20, center_x - 26, top + 30, center_x - 18, top + 36)
    context.set_source_rgb(*HAIR_LIGHT)
    context.set_line_width(4)
    context.stroke()
    context.restore()
    braid_top = top + 38
    for knot in range(4):
        knot_y = braid_top + knot * 11
        context.arc(center_x + sway * 0.2 * knot, knot_y, 7.5 - knot * 0.6, 0, math.tau)
        fill_and_outline(context, HAIR if knot % 2 == 0 else HAIR_LIGHT)
    rounded_rect(context, center_x - 6 + sway * 0.8, braid_top + 42, 12, 8, 3)
    fill_and_outline(context, GOLD)


def draw_horn(context, base_x, base_y, direction):
    tip_x = base_x + direction * 44
    tip_y = base_y - 50

    def horn_path():
        context.move_to(base_x, base_y)
        context.curve_to(base_x + direction * 34, base_y - 2, tip_x + direction * 4, base_y - 22, tip_x, tip_y)
        context.curve_to(tip_x - direction * 12, base_y - 30, base_x + direction * 14, base_y - 22, base_x, base_y - 20)
        context.close_path()

    horn_path()
    fill_and_outline(context, HORN)
    context.save()
    horn_path()
    context.clip()
    context.arc(tip_x, tip_y + 6, 16, 0, math.tau)
    context.set_source_rgb(*HORN_DARK)
    context.fill()
    context.restore()
    horn_path()
    context.set_source_rgb(*OUTLINE)
    context.set_line_width(OUTLINE_WIDTH)
    context.stroke()


def draw_helmet(context, center_x, top):
    def dome_path():
        context.move_to(center_x - 42, top + 58)
        context.curve_to(center_x - 44, top + 10, center_x - 20, top, center_x, top)
        context.curve_to(center_x + 20, top, center_x + 44, top + 10, center_x + 42, top + 58)
        context.close_path()

    dome_path()
    fill_and_outline(context, STEEL)
    context.save()
    dome_path()
    context.clip()
    context.arc(center_x + 34, top + 46, 40, 0, math.tau)
    context.set_source_rgb(*STEEL_DARK)
    context.fill()
    context.arc(center_x - 22, top + 18, 18, 0, math.tau)
    context.set_source_rgb(*STEEL_LIGHT)
    context.fill()
    context.rectangle(center_x - 7, top - 4, 14, 70)
    context.set_source_rgb(*GOLD)
    context.fill()
    context.rectangle(center_x - 7, top - 4, 5, 70)
    context.set_source_rgb(*GOLD_LIGHT)
    context.fill()
    context.restore()
    dome_path()
    context.set_source_rgb(*OUTLINE)
    context.set_line_width(OUTLINE_WIDTH)
    context.stroke()
    rounded_rect(context, center_x - 46, top + 50, 92, 16, 6)
    fill_and_outline(context, GOLD)
    rounded_rect(context, center_x - 42, top + 52, 84, 5, 2)
    fill_and_outline(context, GOLD_LIGHT, outline=False)


def draw_back(frame_index, is_walking):
    surface = cairo.ImageSurface(cairo.FORMAT_ARGB32, FRAME_SIZE, FRAME_SIZE)
    context = cairo.Context(surface)
    context.set_line_join(cairo.LINE_JOIN_ROUND)
    phase = frame_index / FRAME_COUNT * math.tau
    swing = math.sin(phase) if is_walking else 0.0
    bob = abs(math.sin(phase)) * 4 if is_walking else (1 + math.sin(phase)) * 1.2
    sway = -swing * 6 if is_walking else math.sin(phase) * 1.5
    center_x = 128
    body_top = 120 + bob
    left_lift = max(0.0, swing) * 12
    right_lift = max(0.0, -swing) * 12
    draw_leg(context, center_x - 30, 200 - left_lift, 0)
    draw_leg(context, center_x + 6, 200 - right_lift, 0)
    draw_arm(context, center_x - 56, body_top + 4, -swing * 8)
    draw_cape(context, center_x, body_top + 4, sway)
    draw_fur_collar(context, center_x, body_top - 6)
    draw_hair(context, center_x, body_top - 30, sway)
    draw_horn(context, center_x - 38, body_top - 58, -1)
    draw_horn(context, center_x + 38, body_top - 58, 1)
    draw_helmet(context, center_x, body_top - 96)
    draw_shield(context, center_x + 58, body_top + 42 + swing * 3)
    surface.flush()
    return Image.frombuffer("RGBA", (FRAME_SIZE, FRAME_SIZE), bytes(surface.get_data()), "raw", "BGRA", 0, 1).copy()


def build_sheet():
    reference = Image.open(REFERENCE_PATH).convert("RGBA")
    sheet = Image.new("RGBA", (reference.width, reference.height * 2), (0, 0, 0, 0))
    sheet.alpha_composite(reference, (0, 0))
    for row, is_walking in ((2, False), (3, True)):
        for frame_index in range(FRAME_COUNT):
            sheet.alpha_composite(draw_back(frame_index, is_walking), (frame_index * FRAME_SIZE, row * FRAME_SIZE))
    return sheet


def main(preview):
    sheet = build_sheet()
    sheet.save(OUTPUT_PATH)
    print(f"arte {OUTPUT_PATH.name} {sheet.width}x{sheet.height}")
    if preview:
        background = Image.new("RGBA", sheet.size, (60, 60, 70, 255))
        background.alpha_composite(sheet)
        background.resize((sheet.width // 2, sheet.height // 2)).save("/tmp/viking_back.png")


if __name__ == "__main__":
    main(len(sys.argv) > 1)
