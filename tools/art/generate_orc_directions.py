import math
import sys
from pathlib import Path

from PIL import Image

from pixel_canvas import PixelCanvas

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
REFERENCE_PATH = Path(__file__).resolve().parent / "directional_references" / "orc_raider.png"
OUTPUT_PATH = PROJECT_DIRECTORY / "assets" / "pixel_crawler" / "orcs" / "raider.png"
FRAME_WIDTH = 80
FRAME_HEIGHT = 48
RUN_FRAME_COUNT = 6
CENTER_X = 44
FEET_Y = 46

OUTLINE = (20, 20, 18)
GREEN_LIGHT = (172, 191, 93)
GREEN = (132, 147, 74)
GREEN_DARK = (88, 97, 51)
GREEN_DEEP = (47, 52, 31)
BONE = (236, 206, 178)
BLADE = (189, 149, 112)
HANDLE = (130, 98, 65)
PANTS = (112, 72, 36)
PANTS_DARK = (75, 57, 36)
BELT = (68, 43, 20)
BOOT = (71, 43, 19)


def stride(frame_index):
    phase = frame_index / RUN_FRAME_COUNT * math.tau
    return math.sin(phase)


def body_bob(frame_index):
    return 1 if frame_index % 3 == 1 else 0


def sway(frame_index):
    return 1 if stride(frame_index) > 0.5 else -1 if stride(frame_index) < -0.5 else 0


def draw_legs(canvas, center_x, frame_index):
    swing = stride(frame_index)
    lifts = (round(max(0.0, swing) * 3), round(max(0.0, -swing) * 3))
    for leg_left, lift in ((center_x - 6, lifts[0]), (center_x + 1, lifts[1])):
        bottom = FEET_Y - lift
        canvas.fill_rect(leg_left, bottom - 5, leg_left + 4, bottom - 2, PANTS)
        canvas.fill_rect(leg_left + 3, bottom - 5, leg_left + 4, bottom - 2, PANTS_DARK)
        canvas.fill_rect(leg_left, bottom - 1, leg_left + 4, bottom, BOOT)


def draw_torso(canvas, center_x, top, is_front):
    canvas.fill_rect(center_x - 7, top, center_x + 6, top + 6, GREEN)
    canvas.fill_rect(center_x - 8, top + 1, center_x + 7, top + 3, GREEN)
    canvas.fill_rect(center_x - 7, top, center_x - 4, top + 4, GREEN_LIGHT)
    canvas.fill_rect(center_x + 4, top + 1, center_x + 7, top + 6, GREEN_DARK)
    if is_front:
        canvas.fill_rect(center_x - 3, top + 2, center_x + 2, top + 3, GREEN_DARK)
    else:
        canvas.fill_rect(center_x - 1, top + 1, center_x, top + 5, GREEN_DARK)
        canvas.fill_rect(center_x - 6, top + 1, center_x - 2, top + 2, GREEN_LIGHT)
    canvas.fill_rect(center_x - 7, top + 6, center_x + 6, top + 7, BELT)
    if is_front:
        canvas.fill_rect(center_x - 1, top + 6, center_x, top + 7, BONE)
    canvas.fill_rect(center_x - 7, top + 8, center_x + 6, top + 9, PANTS)
    canvas.fill_rect(center_x + 3, top + 8, center_x + 6, top + 9, PANTS_DARK)


def draw_head(canvas, center_x, top, is_front):
    for y in range(top, top + 12):
        for x in range(center_x - 8, center_x + 8):
            if ((x + 0.5 - center_x) / 7.2) ** 2 + ((y + 0.5 - top - 6) / 6.2) ** 2 <= 1:
                lit = (x - center_x) + (y - top) * 0.6
                canvas.put(x, y, GREEN_LIGHT if lit < -1 else GREEN if lit < 7 else GREEN_DARK)
    for side in (-1, 1):
        base_x = center_x - 8 if side < 0 else center_x + 7
        for step in range(4):
            x = base_x + side * step
            canvas.put(x, top + 5 - step, GREEN_LIGHT if side < 0 else GREEN)
            canvas.put(x, top + 6 - step, GREEN if side < 0 else GREEN_DARK)
            if step < 2:
                canvas.put(x, top + 7 - step, GREEN_DARK)
    if not is_front:
        canvas.fill_rect(center_x - 4, top + 9, center_x + 3, top + 11, GREEN_DARK)
        canvas.fill_rect(center_x - 2, top + 2, center_x + 1, top + 3, GREEN_LIGHT)
        return
    canvas.fill_rect(center_x - 5, top + 4, center_x - 2, top + 4, GREEN_DEEP)
    canvas.fill_rect(center_x + 1, top + 4, center_x + 4, top + 4, GREEN_DEEP)
    canvas.fill_rect(center_x - 4, top + 5, center_x - 3, top + 6, OUTLINE)
    canvas.fill_rect(center_x + 2, top + 5, center_x + 3, top + 6, OUTLINE)
    canvas.put(center_x - 4, top + 5, BONE)
    canvas.put(center_x + 2, top + 5, BONE)
    canvas.fill_rect(center_x - 3, top + 9, center_x + 2, top + 9, GREEN_DEEP)
    canvas.fill_rect(center_x - 3, top + 7, center_x - 3, top + 8, BONE)
    canvas.fill_rect(center_x + 2, top + 7, center_x + 2, top + 8, BONE)


def draw_axe(canvas, handle_x, top):
    for y in range(top, top + 18):
        canvas.put(handle_x, y, HANDLE)
        canvas.put(handle_x + 1, y, BLADE if y < top + 3 else HANDLE)
    for row, half_width in enumerate((2, 3, 4, 4, 4, 3, 2)):
        y = top - 2 + row
        for offset in range(1, half_width + 1):
            canvas.put(handle_x - offset, y, BONE if offset == half_width else BLADE)
            canvas.put(handle_x + 1 + offset, y, BONE if offset == half_width else BLADE)


def draw_arms(canvas, center_x, top, is_front, frame_index):
    swing = round(stride(frame_index) * 1.5)
    free_x = center_x - 10 if is_front else center_x + 8
    holding_x = center_x + 8 if is_front else center_x - 10
    canvas.fill_rect(free_x, top + 2 + swing, free_x + 2, top + 6 + swing, GREEN)
    canvas.fill_rect(free_x, top + 6 + swing, free_x + 2, top + 7 + swing, GREEN_LIGHT if is_front else GREEN_DARK)
    canvas.fill_rect(holding_x, top - 1, holding_x + 2, top + 4, GREEN)
    canvas.fill_rect(holding_x, top - 2, holding_x + 2, top - 1, GREEN_LIGHT if is_front else GREEN_DARK)


def draw_orc(frame_index, is_front):
    canvas = PixelCanvas(FRAME_WIDTH, FRAME_HEIGHT)
    center_x = CENTER_X + sway(frame_index)
    bob = body_bob(frame_index)
    torso_top = FEET_Y - 14 - bob
    head_top = torso_top - 11
    axe_handle_x = center_x + 9 if is_front else center_x - 9
    if not is_front:
        draw_axe(canvas, axe_handle_x, head_top - 4)
    draw_legs(canvas, center_x, frame_index)
    draw_torso(canvas, center_x, torso_top, is_front)
    draw_head(canvas, center_x, head_top, is_front)
    draw_arms(canvas, center_x, torso_top, is_front, frame_index)
    if is_front:
        draw_axe(canvas, axe_handle_x, head_top - 4)
    canvas.outline(OUTLINE + (255,))
    return canvas.image


def build_sheet():
    reference = Image.open(REFERENCE_PATH).convert("RGBA")
    reference_rows = reference.height // FRAME_HEIGHT
    sheet = Image.new("RGBA", (reference.width, FRAME_HEIGHT * (reference_rows + 2)), (0, 0, 0, 0))
    sheet.alpha_composite(reference, (0, 0))
    for row_offset, is_front in ((0, True), (1, False)):
        for frame_index in range(RUN_FRAME_COUNT):
            frame = draw_orc(frame_index, is_front)
            sheet.alpha_composite(frame, (frame_index * FRAME_WIDTH, (reference_rows + row_offset) * FRAME_HEIGHT))
    return sheet


def main(preview_scale):
    sheet = build_sheet()
    sheet.save(OUTPUT_PATH)
    print(f"arte {OUTPUT_PATH.name} {sheet.width}x{sheet.height}")
    if preview_scale > 0:
        sheet.resize((sheet.width * preview_scale, sheet.height * preview_scale), Image.NEAREST).save("/tmp/orc_directions.png")


if __name__ == "__main__":
    main(int(sys.argv[1]) if len(sys.argv) > 1 else 0)
