import math
import sys
from collections import Counter
from dataclasses import dataclass, field
from pathlib import Path

from PIL import Image

from pixel_canvas import PixelCanvas

ART_DIRECTORY = Path(__file__).resolve().parent
PROJECT_DIRECTORY = ART_DIRECTORY.parents[1]
REFERENCE_DIRECTORY = ART_DIRECTORY / "directional_references" / "monsters"
MONSTER_DIRECTORY = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals" / "pixel_crawler"
FRAME_WIDTH = 80
FRAME_HEIGHT = 48
SOURCE_ROW_COUNT = 4
RUN_ROW = 1
RUN_FRAME_COUNT = 6
CENTER_X = 44
FEET_Y = 46


def hex_color(value):
    return tuple(int(value[index:index + 2], 16) for index in (0, 2, 4))


def tones(*values):
    return tuple(hex_color(value) for value in values)


@dataclass(frozen=True)
class Look:
    head: str
    body: str
    weapon: str
    skin: tuple
    outline: tuple
    cloth: tuple = ()
    legs: tuple = ()
    boot: tuple = (0, 0, 0)
    belt: tuple = (0, 0, 0)
    headwear: str = ""
    headwear_colors: tuple = ()
    weapon_colors: tuple = ()
    handle: tuple = ()
    cape: tuple = ()
    eye: tuple = (0, 0, 0)


@dataclass(frozen=True)
class Design:
    base: str
    look: object
    variants: tuple = field(default_factory=tuple)


def stride(frame_index):
    return math.sin(frame_index / RUN_FRAME_COUNT * math.tau)


def body_bob(frame_index):
    return 1 if frame_index % 3 == 1 else 0


def sway(frame_index):
    swing = stride(frame_index)
    return 1 if swing > 0.5 else -1 if swing < -0.5 else 0


def fill_ellipse(canvas, center_x, center_y, radius_x, radius_y, colors, light_bias=0.0):
    light, mid, dark = colors[0], colors[1], colors[2]
    for y in range(math.floor(center_y - radius_y), math.ceil(center_y + radius_y) + 1):
        for x in range(math.floor(center_x - radius_x), math.ceil(center_x + radius_x) + 1):
            if ((x + 0.5 - center_x) / radius_x) ** 2 + ((y + 0.5 - center_y) / radius_y) ** 2 > 1:
                continue
            lit = (x + 0.5 - center_x) / radius_x + (y + 0.5 - center_y) / radius_y * 0.6 - light_bias
            canvas.put(x, y, light if lit < -0.45 else mid if lit < 0.45 else dark)


def draw_legs(canvas, look, center_x, frame_index):
    swing = stride(frame_index)
    lifts = (round(max(0.0, swing) * 3), round(max(0.0, -swing) * 3))
    is_bony = look.body == "ribs"
    for leg_left, lift in ((center_x - 6, lifts[0]), (center_x + 1, lifts[1])):
        bottom = FEET_Y - lift
        if is_bony:
            canvas.fill_rect(leg_left + 1, bottom - 6, leg_left + 2, bottom - 1, look.skin[1])
            canvas.fill_rect(leg_left + 2, bottom - 6, leg_left + 2, bottom - 1, look.skin[2])
            canvas.fill_rect(leg_left, bottom, leg_left + 3, bottom, look.skin[1])
            continue
        canvas.fill_rect(leg_left, bottom - 5, leg_left + 4, bottom - 2, look.legs[0])
        canvas.fill_rect(leg_left + 3, bottom - 5, leg_left + 4, bottom - 2, look.legs[1])
        canvas.fill_rect(leg_left, bottom - 1, leg_left + 4, bottom, look.boot)


def draw_robe(canvas, look, center_x, top, frame_index):
    hem_shift = sway(frame_index)
    light, mid, dark = look.cloth
    for row in range(FEET_Y - top + 1):
        y = top + row
        half_width = 7 + row // 3
        shift = hem_shift if row > 8 else 0
        for x in range(center_x - half_width + shift, center_x + half_width + shift):
            offset = x - (center_x + shift)
            color = light if offset < -half_width + 3 else dark if offset > half_width - 4 else mid
            canvas.put(x, y, color)
    for fold_x in (-3, 2):
        for y in range(top + 6, FEET_Y):
            canvas.put(center_x + fold_x + (hem_shift if y > top + 8 else 0), y, dark)


def draw_torso(canvas, look, center_x, top, is_front):
    if look.body == "robe":
        return
    if look.body == "ribs":
        draw_ribs(canvas, look, center_x, top, is_front)
        return
    light, mid, dark = look.skin[:3] if look.body == "bare" else look.cloth
    canvas.fill_rect(center_x - 7, top, center_x + 6, top + 6, mid)
    canvas.fill_rect(center_x - 8, top + 1, center_x + 7, top + 3, mid)
    canvas.fill_rect(center_x - 7, top, center_x - 4, top + 4, light)
    canvas.fill_rect(center_x + 4, top + 1, center_x + 7, top + 6, dark)
    if is_front:
        canvas.fill_rect(center_x - 3, top + 2, center_x + 2, top + 3, dark)
    else:
        canvas.fill_rect(center_x - 1, top + 1, center_x, top + 5, dark)
    canvas.fill_rect(center_x - 7, top + 6, center_x + 6, top + 7, look.belt)
    if is_front and look.weapon_colors:
        canvas.fill_rect(center_x - 1, top + 6, center_x, top + 7, look.weapon_colors[0])
    if look.legs:
        canvas.fill_rect(center_x - 7, top + 8, center_x + 6, top + 9, look.legs[0])
        canvas.fill_rect(center_x + 3, top + 8, center_x + 6, top + 9, look.legs[1])


def draw_ribs(canvas, look, center_x, top, is_front):
    light, mid, dark = look.skin[:3]
    deep = look.skin[3]
    if look.cloth:
        cloth_light, cloth_mid, cloth_dark = look.cloth
        canvas.fill_rect(center_x - 6, top, center_x + 5, top + 6, cloth_mid)
        canvas.fill_rect(center_x - 7, top + 1, center_x + 6, top + 2, cloth_mid)
        canvas.fill_rect(center_x - 6, top, center_x - 3, top + 3, cloth_light)
        canvas.fill_rect(center_x + 3, top + 1, center_x + 6, top + 6, cloth_dark)
        canvas.fill_rect(center_x - 1, top, center_x, top + 6, cloth_dark if not is_front else cloth_mid)
        canvas.fill_rect(center_x - 3, top + 7, center_x + 2, top + 8, mid)
        canvas.fill_rect(center_x - 4, top + 9, center_x + 3, top + 9, dark)
        return
    canvas.fill_rect(center_x - 1, top, center_x, top + 8, mid if is_front else light)
    for rib in range(3):
        y = top + 1 + rib * 2
        half_width = 5 - rib
        canvas.fill_rect(center_x - half_width, y, center_x + half_width - 1, y, light if rib == 0 else mid)
        canvas.put(center_x + half_width - 1, y, dark)
        canvas.fill_rect(center_x - half_width + 1, y + 1, center_x + half_width - 2, y + 1, deep)
    canvas.fill_rect(center_x - 4, top + 8, center_x + 3, top + 9, mid)
    canvas.fill_rect(center_x + 1, top + 9, center_x + 3, top + 9, dark)


def draw_cape(canvas, look, center_x, top, frame_index, is_front):
    if not look.cape:
        return
    light, mid, dark = look.cape
    shift = sway(frame_index)
    if is_front:
        canvas.fill_rect(center_x - 9, top + 1, center_x - 8, top + 10, mid)
        canvas.fill_rect(center_x + 7, top + 1, center_x + 8, top + 10, dark)
        return
    for row in range(14):
        y = top + row
        half_width = 8 + row // 5
        offset = shift if row > 6 else 0
        for x in range(center_x - half_width + offset, center_x + half_width + offset):
            relative = x - center_x - offset
            canvas.put(x, y, light if relative < -half_width + 3 else dark if relative > half_width - 4 else mid)
        if row % 3 == 2:
            canvas.put(center_x - 3 + offset, y, dark)
            canvas.put(center_x + 2 + offset, y, dark)


def draw_ears(canvas, look, center_x, top):
    light, mid, dark = look.skin[:3]
    for side in (-1, 1):
        base_x = center_x - 8 if side < 0 else center_x + 7
        for step in range(4):
            x = base_x + side * step
            canvas.put(x, top + 5 - step, light if side < 0 else mid)
            canvas.put(x, top + 6 - step, mid if side < 0 else dark)
            if step < 2:
                canvas.put(x, top + 7 - step, dark)


def draw_orc_face(canvas, look, center_x, top):
    deep = look.skin[3]
    canvas.fill_rect(center_x - 5, top + 4, center_x - 2, top + 4, deep)
    canvas.fill_rect(center_x + 1, top + 4, center_x + 4, top + 4, deep)
    canvas.fill_rect(center_x - 4, top + 5, center_x - 3, top + 6, look.outline)
    canvas.fill_rect(center_x + 2, top + 5, center_x + 3, top + 6, look.outline)
    canvas.put(center_x - 4, top + 5, look.eye)
    canvas.put(center_x + 2, top + 5, look.eye)
    canvas.fill_rect(center_x - 3, top + 9, center_x + 2, top + 9, deep)
    tusk = look.weapon_colors[0] if look.weapon_colors else look.skin[0]
    canvas.fill_rect(center_x - 3, top + 7, center_x - 3, top + 8, tusk)
    canvas.fill_rect(center_x + 2, top + 7, center_x + 2, top + 8, tusk)


def draw_orc_head(canvas, look, center_x, top, is_front):
    fill_ellipse(canvas, center_x, top + 6, 7.2, 6.2, look.skin[:3])
    draw_ears(canvas, look, center_x, top)
    if is_front:
        draw_orc_face(canvas, look, center_x, top)
        return
    canvas.fill_rect(center_x - 4, top + 9, center_x + 3, top + 11, look.skin[2])


def draw_skull(canvas, look, center_x, top, is_front):
    light, mid, dark, deep = look.skin
    fill_ellipse(canvas, center_x, top + 5.5, 6.6, 5.8, (light, mid, dark))
    canvas.fill_rect(center_x - 4, top + 10, center_x + 3, top + 12, mid)
    canvas.fill_rect(center_x + 1, top + 10, center_x + 3, top + 12, dark)
    if not is_front:
        canvas.fill_rect(center_x - 1, top + 2, center_x, top + 4, dark)
        canvas.fill_rect(center_x - 3, top + 10, center_x + 2, top + 10, dark)
        return
    canvas.fill_rect(center_x - 5, top + 5, center_x - 2, top + 8, deep)
    canvas.fill_rect(center_x + 1, top + 5, center_x + 4, top + 8, deep)
    canvas.put(center_x - 4, top + 6, look.eye)
    canvas.put(center_x + 2, top + 6, look.eye)
    canvas.fill_rect(center_x - 1, top + 9, center_x, top + 9, deep)
    for tooth_x in range(center_x - 3, center_x + 3, 2):
        canvas.put(tooth_x, top + 11, deep)


def draw_hood(canvas, look, center_x, top, is_front, has_ears):
    light, mid, dark = look.headwear_colors
    fill_ellipse(canvas, center_x, top + 6, 8.2, 7.4, (light, mid, dark))
    canvas.fill_rect(center_x - 1, top - 2, center_x + 1, top, mid)
    if not is_front:
        canvas.fill_rect(center_x - 1, top + 1, center_x, top + 11, dark)
        canvas.fill_rect(center_x - 7, top + 12, center_x + 6, top + 14, mid)
        return
    shade = look.skin[3] if len(look.skin) > 3 else dark
    face = (shade, shade, shade) if look.head == "skull" else (look.skin[1], look.skin[1], look.skin[2])
    fill_ellipse(canvas, center_x, top + 8, 5.4, 5.0, face)
    canvas.fill_rect(center_x - 5, top + 4, center_x + 4, top + 5, shade)
    canvas.put(center_x - 3, top + 7, look.eye)
    canvas.put(center_x + 2, top + 7, look.eye)
    canvas.fill_rect(center_x - 7, top + 12, center_x + 6, top + 13, mid)
    if has_ears:
        draw_ears(canvas, look, center_x, top + 2)


def draw_helmet(canvas, look, center_x, top):
    light, mid, dark = look.headwear_colors
    for y in range(top - 1, top + 5):
        for x in range(center_x - 8, center_x + 8):
            if ((x + 0.5 - center_x) / 8) ** 2 + ((y + 0.5 - top - 5) / 6) ** 2 <= 1:
                canvas.put(x, y, light if x < center_x - 3 else dark if x > center_x + 3 else mid)
    canvas.fill_rect(center_x - 8, top + 4, center_x + 7, top + 5, dark)
    accent = look.eye
    canvas.fill_rect(center_x - 1, top - 4, center_x + 1, top - 1, accent)


def draw_crown(canvas, look, center_x, top):
    light, mid = look.headwear_colors[0], look.headwear_colors[1]
    canvas.fill_rect(center_x - 4, top, center_x + 3, top + 1, mid)
    for spike_x in (center_x - 4, center_x - 1, center_x + 2):
        canvas.fill_rect(spike_x, top - 2, spike_x + 1, top - 1, light)


def draw_hair(canvas, look, center_x, top, is_front, frame_index):
    light, mid, dark = look.headwear_colors
    for y in range(top - 1, top + 5):
        for x in range(center_x - 7, center_x + 7):
            if ((x + 0.5 - center_x) / 7.4) ** 2 + ((y + 0.5 - top - 5) / 6) ** 2 <= 1:
                canvas.put(x, y, light if x < center_x - 2 else mid if x < center_x + 3 else dark)
    if is_front:
        return
    shift = sway(frame_index)
    for step in range(8):
        canvas.fill_rect(center_x - 1 + (shift if step > 4 else 0), top + 4 + step, center_x + 1 + (shift if step > 4 else 0), top + 4 + step, mid if step % 2 else dark)


def draw_head(canvas, look, center_x, top, is_front, frame_index):
    if look.headwear == "hood":
        draw_hood(canvas, look, center_x, top, is_front, look.head == "orc")
        return
    if look.head == "skull":
        draw_skull(canvas, look, center_x, top, is_front)
    else:
        draw_orc_head(canvas, look, center_x, top, is_front)
    if look.headwear == "helmet":
        draw_helmet(canvas, look, center_x, top)
    elif look.headwear == "crown":
        draw_crown(canvas, look, center_x, top)
    elif look.headwear == "hair":
        draw_hair(canvas, look, center_x, top, is_front, frame_index)


def draw_arms(canvas, look, center_x, top, is_front, frame_index):
    swing = round(stride(frame_index) * 1.5)
    free_x = center_x - 10 if is_front else center_x + 8
    holding_x = center_x + 8 if is_front else center_x - 10
    if look.body == "robe":
        sleeve = look.cloth
        canvas.fill_rect(free_x, top + 1 + swing, free_x + 2, top + 6 + swing, sleeve[1])
        canvas.fill_rect(free_x, top + 7 + swing, free_x + 2, top + 7 + swing, look.skin[1])
        canvas.fill_rect(holding_x, top - 1, holding_x + 2, top + 4, sleeve[1])
        canvas.fill_rect(holding_x, top - 2, holding_x + 2, top - 2, look.skin[1])
        return
    width = 1 if look.body == "ribs" else 2
    light, mid, dark = look.skin[:3]
    canvas.fill_rect(free_x, top + 2 + swing, free_x + width, top + 6 + swing, mid)
    canvas.fill_rect(free_x, top + 6 + swing, free_x + 2, top + 7 + swing, light if is_front else dark)
    canvas.fill_rect(holding_x, top - 1, holding_x + width, top + 4, mid)
    canvas.fill_rect(holding_x, top - 2, holding_x + 2, top - 1, light if is_front else dark)


def draw_handle(canvas, look, handle_x, top, length):
    mid, dark = look.handle
    for y in range(top, top + length):
        canvas.put(handle_x, y, mid)
        canvas.put(handle_x + 1, y, dark)


def draw_double_axe(canvas, look, handle_x, top):
    light, mid, dark = look.weapon_colors
    draw_handle(canvas, look, handle_x, top, 18)
    for row, half_width in enumerate((2, 3, 4, 4, 4, 3, 2)):
        y = top - 2 + row
        for offset in range(1, half_width + 1):
            canvas.put(handle_x - offset, y, light if offset == half_width else mid)
            canvas.put(handle_x + 1 + offset, y, light if offset == half_width else mid)


def draw_club(canvas, look, handle_x, top):
    draw_handle(canvas, look, handle_x, top + 2, 16)
    fill_ellipse(canvas, handle_x + 1, top - 1, 4.2, 4.6, look.weapon_colors)


def draw_axe(canvas, look, handle_x, top, is_front):
    light, mid, dark = look.weapon_colors
    draw_handle(canvas, look, handle_x, top, 17)
    direction = 1 if is_front else -1
    for row, width in enumerate((2, 4, 5, 5, 4, 2)):
        y = top - 1 + row
        for offset in range(1, width + 1):
            x = handle_x + (1 + offset if direction > 0 else -offset)
            canvas.put(x, y, light if offset == width else mid if row < 3 else dark)


def draw_dagger(canvas, look, handle_x, top):
    light, mid, dark = look.weapon_colors
    canvas.fill_rect(handle_x, top + 10, handle_x + 1, top + 12, look.handle[0])
    canvas.fill_rect(handle_x - 1, top + 9, handle_x + 2, top + 9, dark)
    for y in range(top + 2, top + 9):
        canvas.put(handle_x, y, light)
        canvas.put(handle_x + 1, y, mid)
    canvas.put(handle_x, top + 1, light)


def draw_staff(canvas, look, handle_x, top):
    light, mid, dark = look.weapon_colors
    for y in range(top - 8, top + 20):
        canvas.put(handle_x, y, mid)
        canvas.put(handle_x + 1, y, dark)
    canvas.fill_rect(handle_x + 1, top - 10, handle_x + 3, top - 9, light)
    canvas.fill_rect(handle_x + 3, top - 9, handle_x + 4, top - 7, mid)
    canvas.fill_rect(handle_x - 2, top - 10, handle_x, top - 9, light)


def draw_spear(canvas, look, handle_x, top):
    light, mid, dark = look.weapon_colors
    for y in range(top - 6, top + 20):
        canvas.put(handle_x, y, mid)
        canvas.put(handle_x + 1, y, dark)
    for row, half_width in enumerate((0, 1, 1, 2, 2, 1)):
        y = top - 12 + row
        canvas.fill_rect(handle_x - half_width, y, handle_x + 1 + half_width, y, light if row < 3 else mid)


def draw_weapon(canvas, look, handle_x, top, is_front):
    if look.weapon == "double_axe":
        draw_double_axe(canvas, look, handle_x, top)
    elif look.weapon == "club":
        draw_club(canvas, look, handle_x, top)
    elif look.weapon == "axe":
        draw_axe(canvas, look, handle_x, top, is_front)
    elif look.weapon == "dagger":
        draw_dagger(canvas, look, handle_x, top + 6)
    elif look.weapon == "staff":
        draw_staff(canvas, look, handle_x, top)
    elif look.weapon == "spear":
        draw_spear(canvas, look, handle_x, top)


def draw_humanoid(look, frame_index, is_front):
    canvas = PixelCanvas(FRAME_WIDTH, FRAME_HEIGHT)
    center_x = CENTER_X + sway(frame_index)
    bob = body_bob(frame_index)
    torso_top = FEET_Y - 14 - bob
    head_top = torso_top - 11
    handle_x = center_x + 9 if is_front else center_x - 9
    if not is_front:
        draw_weapon(canvas, look, handle_x, head_top - 4, is_front)
    if is_front:
        draw_cape(canvas, look, center_x, torso_top, frame_index, True)
    if look.body == "robe":
        draw_robe(canvas, look, center_x, torso_top, frame_index)
    else:
        draw_legs(canvas, look, center_x, frame_index)
    draw_torso(canvas, look, center_x, torso_top, is_front)
    if not is_front:
        draw_cape(canvas, look, center_x, torso_top, frame_index, False)
    draw_head(canvas, look, center_x, head_top, is_front, frame_index)
    draw_arms(canvas, look, center_x, torso_top, is_front, frame_index)
    if is_front:
        draw_weapon(canvas, look, handle_x, head_top - 4, is_front)
    canvas.outline(look.outline + (255,))
    return canvas.image


@dataclass(frozen=True)
class WolfLook:
    light: str
    mid: str
    dark: str
    deep: str
    nose: str
    eye: str
    outline: str


def wolf_tones(look):
    return hex_color(look.light), hex_color(look.mid), hex_color(look.dark)


def draw_wolf_legs(canvas, look, center_x, frame_index, is_front):
    swing = stride(frame_index)
    lifts = (round(max(0.0, swing) * 3), round(max(0.0, -swing) * 3))
    light, mid, dark = wolf_tones(look)
    back_lifts = (lifts[1], lifts[0])
    for leg_left, lift in ((center_x - 11, back_lifts[0]), (center_x + 8, back_lifts[1])):
        bottom = FEET_Y - 2 - lift
        canvas.fill_rect(leg_left, bottom - 8, leg_left + 3, bottom, dark)
    for leg_left, lift in ((center_x - 7, lifts[0]), (center_x + 4, lifts[1])):
        bottom = FEET_Y - lift
        canvas.fill_rect(leg_left, bottom - 11, leg_left + 3, bottom, mid)
        canvas.fill_rect(leg_left + 3, bottom - 11, leg_left + 3, bottom, dark)
        canvas.fill_rect(leg_left, bottom, leg_left + 3, bottom, hex_color(look.deep))


def draw_wolf_front(canvas, look, center_x, top, frame_index):
    light, mid, dark = wolf_tones(look)
    draw_wolf_legs(canvas, look, center_x, frame_index, True)
    fill_ellipse(canvas, center_x, top + 16, 10.5, 7.5, (light, mid, dark))
    fill_ellipse(canvas, center_x, top + 6, 7.6, 6.4, (light, mid, dark))
    for side in (-1, 1):
        ear_x = center_x - 7 if side < 0 else center_x + 4
        canvas.fill_rect(ear_x, top - 4, ear_x + 2, top + 1, light if side < 0 else mid)
        canvas.fill_rect(ear_x + 1, top - 6, ear_x + 1, top - 5, mid)
    canvas.fill_rect(center_x - 3, top + 7, center_x + 2, top + 12, light)
    canvas.fill_rect(center_x + 1, top + 8, center_x + 2, top + 12, mid)
    canvas.fill_rect(center_x - 1, top + 12, center_x, top + 13, hex_color(look.nose))
    canvas.fill_rect(center_x - 5, top + 4, center_x - 4, top + 5, hex_color(look.eye))
    canvas.fill_rect(center_x + 3, top + 4, center_x + 4, top + 5, hex_color(look.eye))


def draw_wolf_back(canvas, look, center_x, top, frame_index):
    light, mid, dark = wolf_tones(look)
    shift = sway(frame_index)
    fill_ellipse(canvas, center_x, top + 5, 6.6, 5.4, (mid, mid, dark))
    for side in (-1, 1):
        ear_x = center_x - 7 if side < 0 else center_x + 4
        canvas.fill_rect(ear_x, top - 4, ear_x + 2, top + 1, mid if side < 0 else dark)
        canvas.fill_rect(ear_x + 1, top - 6, ear_x + 1, top - 5, mid)
    draw_wolf_legs(canvas, look, center_x, frame_index, False)
    fill_ellipse(canvas, center_x, top + 16, 10.5, 8.0, (light, mid, dark))
    canvas.fill_rect(center_x - 1, top + 18, center_x, top + 22, dark)
    for step in range(12):
        x = center_x - 1 + round(shift * step / 3)
        y = top + 16 - step
        canvas.fill_rect(x, y, x + 2, y, light if step > 8 else mid)
        canvas.put(x + 2, y, dark)


def draw_wolf(look, frame_index, is_front):
    canvas = PixelCanvas(FRAME_WIDTH, FRAME_HEIGHT)
    center_x = 40 + sway(frame_index)
    top = FEET_Y - 28 - body_bob(frame_index)
    if is_front:
        draw_wolf_front(canvas, look, center_x, top, frame_index)
    else:
        draw_wolf_back(canvas, look, center_x, top, frame_index)
    canvas.outline(hex_color(look.outline) + (255,))
    return canvas.image


@dataclass(frozen=True)
class GolemLook:
    eye: str
    face: str


def golem_back_frames(look, reference):
    frames = []
    eye = hex_color(look.eye)
    face = hex_color(look.face)
    for frame_index in range(RUN_FRAME_COUNT):
        frame = reference.crop((frame_index * FRAME_WIDTH, RUN_ROW * FRAME_HEIGHT, (frame_index + 1) * FRAME_WIDTH, (RUN_ROW + 1) * FRAME_HEIGHT))
        pixels = frame.load()
        for y in range(FRAME_HEIGHT):
            for x in range(FRAME_WIDTH):
                if pixels[x, y][:3] == eye:
                    pixels[x, y] = face + (255,)
        frames.append(frame)
    return frames


RAIDER = Look(
    head="orc", body="bare", weapon="double_axe", outline=hex_color("141412"),
    skin=tones("acbf5d", "84934a", "586133", "2f341f"),
    legs=tones("704824", "4b3924"), boot=hex_color("442b14"), belt=hex_color("442b14"),
    weapon_colors=tones("ecceb2", "bd9570", "826241"), handle=tones("826241", "4b3924"), eye=hex_color("ecceb2"),
)

STALKER = Look(
    head="orc", body="tunic", weapon="dagger", outline=hex_color("141412"),
    skin=tones("acbf5d", "84934a", "586133", "2f341f"),
    cloth=tones("9b602e", "704824", "442b14"), legs=tones("84934a", "586133"), boot=hex_color("281e14"), belt=hex_color("6390a5"),
    headwear="hood", headwear_colors=tones("9b602e", "704824", "442b14"),
    weapon_colors=tones("ecceb2", "bd9570", "826241"), handle=tones("826241", "4b3924"), eye=hex_color("ecceb2"),
)

BRUTE = Look(
    head="orc", body="tunic", weapon="club", outline=hex_color("121210"),
    skin=tones("abb6c1", "848c94", "575d62", "303235"),
    cloth=tones("abb6c1", "848c94", "575d62"), legs=tones("666459", "443321"), boot=hex_color("654021"), belt=hex_color("8b5729"),
    headwear="helmet", headwear_colors=tones("abb6c1", "848c94", "575d62"),
    weapon_colors=tones("d4baa1", "aa8665", "75583b"), handle=tones("75583b", "443321"),
    cape=tones("8c8a7e", "666459", "37372c"), eye=hex_color("943f32"),
)

SHAMAN = Look(
    head="orc", body="tunic", weapon="club", outline=hex_color("121210"),
    skin=tones("d4baa1", "aa8665", "75583b", "443321"),
    cloth=tones("abb6c1", "848c94", "575d62"), legs=tones("575d62", "303235"), boot=hex_color("303235"), belt=hex_color("443321"),
    headwear="hair", headwear_colors=tones("c1573a", "833a2e", "562222"),
    weapon_colors=tones("d4baa1", "aa8665", "75583b"), handle=tones("75583b", "443321"), eye=hex_color("c1573a"),
)

RAIDER_ELITE = Look(
    head="orc", body="bare", weapon="club", outline=hex_color("111110"),
    skin=tones("9265a6", "714f7f", "4b3654", "291f2d"),
    legs=tones("ad7b3a", "6e563e"), boot=hex_color("403223"), belt=hex_color("403223"),
    headwear="crown", headwear_colors=tones("ebb164", "ceb537", "ad7b3a"),
    weapon_colors=tones("c9b29d", "a18367", "6e563e"), handle=tones("6e563e", "403223"),
    cape=tones("858378", "605f55", "34342b"), eye=hex_color("ebb164"),
)

SKELETON_GRUNT = Look(
    head="skull", body="ribs", weapon="club", outline=hex_color("131311"),
    skin=tones("ecd3b7", "e0c4a9", "b48e6b", "473622"),
    weapon_colors=tones("e0c4a9", "b48e6b", "7b5d3e"), handle=tones("7b5d3e", "473622"), eye=hex_color("786c5e"),
)

SKELETON_ROGUE = Look(
    head="skull", body="ribs", weapon="dagger", outline=hex_color("131311"),
    skin=tones("ecd3b7", "e0c4a9", "b48e6b", "3e1c28"),
    cloth=tones("5e899d", "3b5059", "242933"),
    headwear="hood", headwear_colors=tones("9d4335", "702831", "3e1c28"),
    weapon_colors=tones("ecd3b7", "e0c4a9", "b48e6b"), handle=tones("7b5d3e", "473622"), eye=hex_color("8bbfd5"),
)

SKELETON_WARRIOR = Look(
    head="skull", body="ribs", weapon="axe", outline=hex_color("131311"),
    skin=tones("ecd3b7", "e0c4a9", "b48e6b", "473622"),
    cloth=tones("8bbfd5", "5e899d", "3b5059"),
    weapon_colors=tones("e0c4a9", "b48e6b", "7b5d3e"), handle=tones("7b5d3e", "473622"), eye=hex_color("a54040"),
)

WRAITH = Look(
    head="skull", body="robe", weapon="staff", outline=hex_color("0f1214"),
    skin=tones("a2cdec", "709dbd", "476982", "192537"),
    cloth=tones("30568c", "243f64", "192537"),
    weapon_colors=tones("82c5f4", "598fb5", "3e769e"), handle=tones("598fb5", "3e769e"), eye=hex_color("90d1ff"),
)

BOG_SPITTER = Look(
    head="orc", body="tunic", weapon="staff", outline=hex_color("111110"),
    skin=tones("6fb84b", "578d3c", "3b5d2a", "22321a"),
    cloth=tones("9a704f", "604833", "423325"), legs=tones("3b5d2a", "22321a"), boot=hex_color("2b2219"), belt=hex_color("3c2917"),
    headwear="hood", headwear_colors=tones("9a704f", "604833", "2b2219"),
    weapon_colors=tones("cf9d76", "9a704f", "604833"), handle=tones("9a704f", "604833"), eye=hex_color("c9b4a0"),
)

DROWNED = Look(
    head="skull", body="ribs", weapon="spear", outline=hex_color("0f1210"),
    skin=tones("a5dac0", "9bd0b5", "6da68a", "1d3e2e"),
    weapon_colors=tones("7fd7ab", "589f7c", "45725c"), handle=tones("589f7c", "45725c"), eye=hex_color("7fd7ab"),
)

WOLF = WolfLook("dde4e7", "b6c1c9", "8c98ad", "5f6b84", "282c3a", "78dcff", "1e1e26")
GOLEM = GolemLook("a7f0f6", "93b0c4")

DESIGNS = (
    Design("orcs/raider", RAIDER),
    Design("orcs/raider_elite", RAIDER_ELITE),
    Design("orcs/stalker", STALKER, ("orcs/stalker_elite", "ember_orcs/cutthroat", "ember_orcs/cutthroat_elite")),
    Design("ember_orcs/brute", BRUTE, ("ember_orcs/brute_elite",)),
    Design("ember_orcs/shaman", SHAMAN, ("ember_orcs/shaman_elite",)),
    Design("skeletons/grunt", SKELETON_GRUNT, ("skeletons/grunt_elite",)),
    Design("skeletons/rogue", SKELETON_ROGUE, ("skeletons/rogue_elite", "undead/ember_crawler", "undead/ember_crawler_elite")),
    Design("skeletons/warrior", SKELETON_WARRIOR, ("skeletons/warrior_elite",)),
    Design("undead/ice_wraith", WRAITH, ("undead/ice_wraith_elite", "undead/ash_wraith", "undead/ash_wraith_elite")),
    Design("undead/bog_spitter", BOG_SPITTER, ("undead/bog_spitter_elite",)),
    Design("undead/drowned", DROWNED, ("undead/drowned_elite",)),
    Design("beasts/frost_wolf", WOLF, ("beasts/frost_wolf_elite", "beasts/cinder_hound", "beasts/cinder_hound_elite")),
    Design("beasts/ice_golem", GOLEM, ("beasts/ice_golem_elite", "beasts/magma_golem", "beasts/magma_golem_elite")),
)


def load_reference(sheet_name):
    reference_path = REFERENCE_DIRECTORY / f"{sheet_name}.png"
    if not reference_path.exists():
        reference_path.parent.mkdir(parents=True, exist_ok=True)
        source = Image.open(MONSTER_DIRECTORY / f"{sheet_name}.png").convert("RGBA")
        source.crop((0, 0, source.width, FRAME_HEIGHT * SOURCE_ROW_COUNT)).save(reference_path)
    return Image.open(reference_path).convert("RGBA")


def build_direction_rows(design, reference):
    if isinstance(design.look, GolemLook):
        return [golem_back_frames(design.look, reference)]
    draw = draw_wolf if isinstance(design.look, WolfLook) else draw_humanoid
    return [[draw(design.look, frame_index, is_front) for frame_index in range(RUN_FRAME_COUNT)] for is_front in (True, False)]


def find_color_map(base_reference, variant_reference):
    votes = {}
    base_pixels = base_reference.load()
    variant_pixels = variant_reference.load()
    for y in range(base_reference.height):
        for x in range(base_reference.width):
            base_pixel = base_pixels[x, y]
            variant_pixel = variant_pixels[x, y]
            if base_pixel[3] == 0 or variant_pixel[3] == 0:
                continue
            votes.setdefault(base_pixel[:3], Counter())[variant_pixel[:3]] += 1
    return {color: counter.most_common(1)[0][0] for color, counter in votes.items()}


def closest_color(color, palette):
    return min(palette, key=lambda candidate: sum((channel - other) ** 2 for channel, other in zip(color, candidate)))


def recolor(frame, color_map):
    recolored = frame.copy()
    pixels = recolored.load()
    palette = list(color_map)
    for y in range(recolored.height):
        for x in range(recolored.width):
            pixel = pixels[x, y]
            if pixel[3] == 0:
                continue
            key = pixel[:3] if pixel[:3] in color_map else closest_color(pixel[:3], palette)
            pixels[x, y] = color_map[key] + (pixel[3],)
    return recolored


def save_sheet(sheet_name, reference, rows):
    sheet = Image.new("RGBA", (reference.width, FRAME_HEIGHT * (SOURCE_ROW_COUNT + len(rows))), (0, 0, 0, 0))
    sheet.alpha_composite(reference, (0, 0))
    for row_offset, frames in enumerate(rows):
        for frame_index, frame in enumerate(frames):
            sheet.alpha_composite(frame, (frame_index * FRAME_WIDTH, (SOURCE_ROW_COUNT + row_offset) * FRAME_HEIGHT))
    sheet.save(MONSTER_DIRECTORY / f"{sheet_name}.png")
    return sheet


def build_design(design):
    base_reference = load_reference(design.base)
    rows = build_direction_rows(design, base_reference)
    sheets = [save_sheet(design.base, base_reference, rows)]
    for variant_name in design.variants:
        variant_reference = load_reference(variant_name)
        color_map = find_color_map(base_reference, variant_reference)
        variant_rows = [[recolor(frame, color_map) for frame in frames] for frames in rows]
        sheets.append(save_sheet(variant_name, variant_reference, variant_rows))
    return sheets


def save_preview(sheets, scale):
    width = FRAME_WIDTH * 3
    preview = Image.new("RGBA", (width, FRAME_HEIGHT * len(sheets)), (70, 70, 80, 255))
    for index, sheet in enumerate(sheets):
        rows = [RUN_ROW] + list(range(SOURCE_ROW_COUNT, sheet.height // FRAME_HEIGHT))
        for column, row in enumerate(rows):
            frame = sheet.crop((FRAME_WIDTH, row * FRAME_HEIGHT, FRAME_WIDTH * 2, (row + 1) * FRAME_HEIGHT))
            preview.alpha_composite(frame, (column * FRAME_WIDTH, index * FRAME_HEIGHT))
    preview.resize((preview.width * scale, preview.height * scale), Image.NEAREST).save("/tmp/monster_directions.png")


def main(arguments):
    wanted = [argument for argument in arguments if not argument.startswith("--")]
    sheets = []
    for design in DESIGNS:
        if wanted and design.base not in wanted:
            continue
        sheets.extend(build_design(design))
        print(f"{design.base}: {1 + len(design.variants)} folhas")
    if "--preview" in arguments:
        save_preview(sheets, 3)


if __name__ == "__main__":
    main(sys.argv[1:])
