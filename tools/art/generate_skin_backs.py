import math
import sys
from dataclasses import dataclass
from pathlib import Path

import cairocffi as cairo
from PIL import Image

ART_DIRECTORY = Path(__file__).resolve().parent
PROJECT_DIRECTORY = ART_DIRECTORY.parents[1]
REFERENCE_DIRECTORY = ART_DIRECTORY / "directional_references"
SKIN_DIRECTORY = PROJECT_DIRECTORY / "assets" / "skins"
FRAME_SIZE = 256
FRAME_COUNT = 8
OUTLINE_WIDTH = 5.0
OUTLINE = (0.12, 0.05, 0.03)


def rgb(hex_color):
    return tuple(int(hex_color[index:index + 2], 16) / 255 for index in (0, 2, 4))


def darker(color, amount=0.72):
    return tuple(channel * amount for channel in color)


def lighter(color, amount=0.25):
    return tuple(channel + (1 - channel) * amount for channel in color)


@dataclass(frozen=True)
class Pose:
    swing: float
    bob: float
    sway: float
    is_walking: bool


@dataclass(frozen=True)
class VikingColors:
    hair: tuple
    cape: tuple
    fur: tuple
    trousers: tuple


@dataclass(frozen=True)
class DuelistColors:
    hair: tuple
    coat: tuple
    cape: tuple
    trousers: tuple


class Painter:
    def __init__(self, context):
        self.context = context

    def outline(self, color):
        self.context.set_source_rgb(*color)
        self.context.fill_preserve()
        self.context.set_source_rgb(*OUTLINE)
        self.context.set_line_width(OUTLINE_WIDTH)
        self.context.stroke()

    def fill(self, color):
        self.context.set_source_rgb(*color)
        self.context.fill()

    def line(self, color, width):
        self.context.set_source_rgb(*color)
        self.context.set_line_width(width)
        self.context.stroke()

    def rounded_rect(self, left, top, width, height, radius):
        context = self.context
        radius = min(radius, width / 2, height / 2)
        context.new_sub_path()
        context.arc(left + width - radius, top + radius, radius, -math.pi / 2, 0)
        context.arc(left + width - radius, top + height - radius, radius, 0, math.pi / 2)
        context.arc(left + radius, top + height - radius, radius, math.pi / 2, math.pi)
        context.arc(left + radius, top + radius, radius, math.pi, 3 * math.pi / 2)
        context.close_path()

    def ellipse(self, center_x, center_y, radius_x, radius_y):
        context = self.context
        context.save()
        context.translate(center_x, center_y)
        context.scale(radius_x, radius_y)
        context.new_sub_path()
        context.arc(0, 0, 1, 0, math.tau)
        context.restore()

    def shaded(self, build_path, color, shadow_offset=12, highlight=None):
        build_path()
        self.outline(color)
        self.context.save()
        build_path()
        self.context.clip()
        self.context.translate(-shadow_offset, 0)
        build_path()
        self.context.set_fill_rule(cairo.FILL_RULE_EVEN_ODD)
        self.context.rectangle(-400, -400, 1200, 1200)
        self.fill(darker(color))
        self.context.restore()
        if highlight is None:
            return
        self.context.save()
        build_path()
        self.context.clip()
        highlight()
        self.context.restore()
        build_path()
        self.line(OUTLINE, OUTLINE_WIDTH)

    def legs(self, center_x, top, pose, trousers, boot, gap=6, width=24, height=40):
        left_lift = max(0.0, pose.swing) * 12
        right_lift = max(0.0, -pose.swing) * 12
        for leg_x, lift in ((center_x - gap / 2 - width, left_lift), (center_x + gap / 2, right_lift)):
            leg_top = top - lift
            self.shaded(lambda: self.rounded_rect(leg_x, leg_top, width, height, 6), trousers, 8)
            self.rounded_rect(leg_x - 2, leg_top + height - 12, width + 4, 16, 6)
            self.outline(boot)

    def arm(self, shoulder_x, shoulder_y, swing, sleeve, hand, length=56, width=22):
        top = shoulder_y + swing
        self.shaded(lambda: self.rounded_rect(shoulder_x - width / 2, top, width, length, 10), sleeve, 7)
        self.context.arc(shoulder_x, top + length + 2, width / 2 - 1, 0, math.tau)
        self.outline(hand)


def viking_cape(painter, center_x, top, sway, colors):
    def cape_path():
        context = painter.context
        context.move_to(center_x - 46, top)
        context.line_to(center_x + 46, top)
        context.curve_to(center_x + 54, top + 40, center_x + 56 + sway, top + 70, center_x + 50 + sway, top + 82)
        context.curve_to(center_x + 20 + sway, top + 90, center_x - 20 + sway, top + 90, center_x - 50 + sway, top + 82)
        context.curve_to(center_x - 56 + sway, top + 70, center_x - 54, top + 40, center_x - 46, top)
        context.close_path()

    def folds():
        context = painter.context
        for fold_x in (-30, 0, 28):
            context.move_to(center_x + fold_x, top + 20)
            context.curve_to(center_x + fold_x - 4, top + 46, center_x + fold_x + sway * 0.6, top + 70, center_x + fold_x + sway, top + 92)
            painter.line(darker(colors.cape), 7)
        context.move_to(center_x - 40, top + 10)
        context.curve_to(center_x - 46, top + 40, center_x - 48, top + 66, center_x - 46 + sway, top + 80)
        painter.line(lighter(colors.cape, 0.2), 6)

    painter.shaded(cape_path, colors.cape, 0, folds)


def viking_fur_collar(painter, center_x, top, colors):
    context = painter.context
    context.move_to(center_x - 52, top + 16)
    for bump in range(9):
        bump_x = center_x - 52 + bump * 13
        context.curve_to(bump_x + 2, top - 6, bump_x + 11, top - 6, bump_x + 13, top + 8)
    context.curve_to(center_x + 60, top + 26, center_x + 40, top + 34, center_x, top + 32)
    context.curve_to(center_x - 40, top + 34, center_x - 60, top + 26, center_x - 52, top + 16)
    context.close_path()
    painter.outline(colors.fur)
    for tuft in range(6):
        tuft_x = center_x - 40 + tuft * 16
        context.move_to(tuft_x, top + 8)
        context.line_to(tuft_x + 5, top + 20)
        painter.line(lighter(colors.fur, 0.2), 4)


def viking_hair(painter, center_x, top, sway, colors):
    def hair_path():
        context = painter.context
        context.move_to(center_x - 34, top)
        context.curve_to(center_x - 40, top + 24, center_x - 30, top + 40, center_x - 12, top + 44)
        context.line_to(center_x + 12, top + 44)
        context.curve_to(center_x + 30, top + 40, center_x + 40, top + 24, center_x + 34, top)
        context.close_path()

    def strands():
        context = painter.context
        for strand_x in (-22, -8, 6, 20):
            context.move_to(center_x + strand_x, top)
            context.curve_to(center_x + strand_x - 2, top + 16, center_x + strand_x + 2, top + 30, center_x + strand_x, top + 46)
            painter.line(darker(colors.hair), 3)
        context.move_to(center_x - 28, top + 4)
        context.curve_to(center_x - 32, top + 20, center_x - 26, top + 30, center_x - 18, top + 36)
        painter.line(lighter(colors.hair), 4)

    painter.shaded(hair_path, colors.hair, 0, strands)
    braid_top = top + 38
    for knot in range(4):
        painter.context.arc(center_x + sway * 0.2 * knot, braid_top + knot * 11, 7.5 - knot * 0.6, 0, math.tau)
        painter.outline(colors.hair if knot % 2 == 0 else lighter(colors.hair))
    painter.rounded_rect(center_x - 6 + sway * 0.8, braid_top + 42, 12, 8, 3)
    painter.outline(rgb("dc9a33"))


def viking_horn(painter, base_x, base_y, direction):
    tip_x = base_x + direction * 44
    tip_y = base_y - 50

    def horn_path():
        context = painter.context
        context.move_to(base_x, base_y)
        context.curve_to(base_x + direction * 34, base_y - 2, tip_x + direction * 4, base_y - 22, tip_x, tip_y)
        context.curve_to(tip_x - direction * 12, base_y - 30, base_x + direction * 14, base_y - 22, base_x, base_y - 20)
        context.close_path()

    def tip_shade():
        painter.context.arc(tip_x, tip_y + 6, 16, 0, math.tau)
        painter.fill(rgb("ad8f66"))

    painter.shaded(horn_path, rgb("e6d6b3"), 0, tip_shade)


def viking_helmet(painter, center_x, top):
    steel = rgb("9aa6b5")

    def dome_path():
        context = painter.context
        context.move_to(center_x - 42, top + 58)
        context.curve_to(center_x - 44, top + 10, center_x - 20, top, center_x, top)
        context.curve_to(center_x + 20, top, center_x + 44, top + 10, center_x + 42, top + 58)
        context.close_path()

    def band():
        context = painter.context
        context.arc(center_x - 22, top + 18, 18, 0, math.tau)
        painter.fill(lighter(steel, 0.5))
        context.rectangle(center_x - 7, top - 4, 14, 70)
        painter.fill(rgb("dc9a33"))
        context.rectangle(center_x - 7, top - 4, 5, 70)
        painter.fill(rgb("f5c76b"))

    painter.shaded(dome_path, steel, 18, band)
    painter.rounded_rect(center_x - 46, top + 50, 92, 16, 6)
    painter.outline(rgb("dc9a33"))


def viking_shield(painter, center_x, center_y):
    context = painter.context
    context.arc(center_x, center_y, 36, 0, math.tau)
    painter.outline(rgb("945c29"))
    context.save()
    context.arc(center_x, center_y, 36, 0, math.tau)
    context.clip()
    for plank_x in (-18, 0, 18):
        context.move_to(center_x + plank_x, center_y - 40)
        context.line_to(center_x + plank_x, center_y + 40)
        painter.line(rgb("6b3d1a"), 3)
    context.restore()
    context.arc(center_x, center_y, 36, 0, math.tau)
    painter.line(rgb("6b7585"), 6)
    painter.rounded_rect(center_x - 24, center_y - 6, 48, 12, 4)
    painter.outline(rgb("4d2e12"))


def draw_viking(painter, pose, colors):
    center_x = 128
    body_top = 120 + pose.bob
    skin = rgb("f0c08f")
    painter.legs(center_x, 200, pose, colors.trousers, rgb("381f0d"), gap=12)
    painter.arm(center_x - 56, body_top + 4, -pose.swing * 2.4, skin, skin)
    painter.rounded_rect(center_x - 69, body_top + 34 - pose.swing * 2.4, 26, 12, 4)
    painter.outline(rgb("dc9a33"))
    viking_cape(painter, center_x, body_top + 4, pose.sway, colors)
    viking_fur_collar(painter, center_x, body_top - 6, colors)
    viking_hair(painter, center_x, body_top - 30, pose.sway, colors)
    viking_horn(painter, center_x - 38, body_top - 58, -1)
    viking_horn(painter, center_x + 38, body_top - 58, 1)
    viking_helmet(painter, center_x, body_top - 96)
    viking_shield(painter, center_x + 58, body_top + 42 + pose.swing * 3)


def wizard_robe(painter, center_x, top, pose):
    robe = rgb("9c2424")
    trim = rgb("e0a640")
    hem_y = top + 112
    sway = pose.sway

    def robe_path():
        context = painter.context
        context.move_to(center_x - 30, top)
        context.line_to(center_x + 30, top)
        context.curve_to(center_x + 46, top + 40, center_x + 62 + sway, top + 90, center_x + 66 + sway, hem_y)
        context.curve_to(center_x + 30 + sway, hem_y + 8, center_x - 30 + sway, hem_y + 8, center_x - 66 + sway, hem_y)
        context.curve_to(center_x - 62 + sway, top + 90, center_x - 46, top + 40, center_x - 30, top)
        context.close_path()

    def folds():
        context = painter.context
        for fold_x in (-34, -12, 12, 34):
            context.move_to(center_x + fold_x * 0.5, top + 20)
            context.curve_to(center_x + fold_x * 0.8, top + 60, center_x + fold_x + sway * 0.6, top + 90, center_x + fold_x * 1.2 + sway, hem_y + 6)
            painter.line(darker(robe), 6)
        context.move_to(center_x - 72 + sway, hem_y - 2)
        context.curve_to(center_x - 30 + sway, hem_y + 6, center_x + 30 + sway, hem_y + 6, center_x + 72 + sway, hem_y - 2)
        painter.line(trim, 7)
        context.move_to(center_x - 26, top + 14)
        context.curve_to(center_x - 40, top + 50, center_x - 52, top + 80, center_x - 58 + sway, hem_y - 6)
        painter.line(lighter(robe, 0.2), 6)

    painter.shaded(robe_path, robe, 0, folds)


def wizard_hair(painter, center_x, top, sway):
    hair = rgb("e4e4f0")

    def hair_path():
        context = painter.context
        context.move_to(center_x - 30, top)
        context.curve_to(center_x - 40, top + 30, center_x - 34 + sway * 0.5, top + 60, center_x - 18 + sway, top + 74)
        context.line_to(center_x + 18 + sway, top + 74)
        context.curve_to(center_x + 34 + sway * 0.5, top + 60, center_x + 40, top + 30, center_x + 30, top)
        context.close_path()

    def strands():
        context = painter.context
        for strand_x in (-20, -7, 7, 20):
            context.move_to(center_x + strand_x, top + 4)
            context.curve_to(center_x + strand_x - 2, top + 30, center_x + strand_x + sway * 0.5, top + 50, center_x + strand_x * 0.8 + sway, top + 72)
            painter.line(darker(hair, 0.82), 3)

    painter.shaded(hair_path, hair, 0, strands)


def wizard_hat(painter, center_x, top, sway):
    hat = rgb("b8302a")
    band_color = rgb("2a2f66")
    painter.ellipse(center_x, top + 92, 74, 16)
    painter.outline(darker(hat, 0.85))

    def cone_path():
        context = painter.context
        context.move_to(center_x - 38, top + 90)
        context.curve_to(center_x - 30, top + 50, center_x - 24, top + 20, center_x - 30, top + 6)
        context.curve_to(center_x - 38 + sway, top - 6, center_x - 56 + sway, top - 8, center_x - 64 + sway, top + 4)
        context.curve_to(center_x - 48 + sway, top - 2, center_x - 30, top - 8, center_x - 12, top + 4)
        context.curve_to(center_x + 14, top + 30, center_x + 32, top + 62, center_x + 38, top + 90)
        context.close_path()

    def band():
        context = painter.context
        context.rectangle(center_x - 50, top + 70, 100, 16)
        painter.fill(band_color)
        context.move_to(center_x - 22, top + 62)
        context.curve_to(center_x - 20, top + 40, center_x - 18, top + 24, center_x - 20, top + 12)
        painter.line(lighter(hat, 0.25), 5)

    painter.shaded(cone_path, hat, 14, band)


def draw_wizard(painter, pose):
    center_x = 128
    body_top = 120 + pose.bob
    shoe = rgb("5c3515")
    painter.legs(center_x, 214, pose, rgb("26265c"), shoe, gap=10, width=22, height=30)
    sleeve = rgb("8f2020")
    hand = rgb("f0c08f")
    painter.arm(center_x - 50, body_top + 6, -pose.swing * 2, sleeve, hand, length=60, width=26)
    painter.arm(center_x + 50, body_top + 6, pose.swing * 2, sleeve, hand, length=60, width=26)
    wizard_robe(painter, center_x, body_top - 4, pose)
    wizard_hair(painter, center_x, body_top - 18, pose.sway)
    wizard_hat(painter, center_x, body_top - 116, pose.sway * 0.6)


def duelist_cape(painter, center_x, top, pose, colors):
    sway = pose.sway

    def cape_path():
        context = painter.context
        context.move_to(center_x - 38, top)
        context.line_to(center_x + 38, top)
        context.curve_to(center_x + 46, top + 40, center_x + 50 + sway, top + 80, center_x + 44 + sway, top + 100)
        context.curve_to(center_x + 16 + sway, top + 108, center_x - 16 + sway, top + 104, center_x - 40 + sway, top + 96)
        context.curve_to(center_x - 48 + sway, top + 70, center_x - 46, top + 36, center_x - 38, top)
        context.close_path()

    def folds():
        context = painter.context
        for fold_x in (-20, 4, 26):
            context.move_to(center_x + fold_x, top + 16)
            context.curve_to(center_x + fold_x - 2, top + 50, center_x + fold_x + sway * 0.6, top + 80, center_x + fold_x + sway, top + 106)
            painter.line(darker(colors.cape), 6)
        context.move_to(center_x - 32, top + 10)
        context.curve_to(center_x - 38, top + 40, center_x - 40, top + 70, center_x - 36 + sway, top + 92)
        painter.line(lighter(colors.cape, 0.2), 5)

    painter.shaded(cape_path, colors.cape, 0, folds)


def duelist_head(painter, center_x, top, sway, colors):
    def head_path():
        painter.ellipse(center_x, top + 42, 36, 40)

    def strands():
        context = painter.context
        for strand_x in (-24, -10, 6, 20):
            context.move_to(center_x + strand_x * 0.6, top + 2)
            context.curve_to(center_x + strand_x, top + 24, center_x + strand_x, top + 50, center_x + strand_x * 0.8, top + 80)
            painter.line(darker(colors.hair, 0.8), 3)
        painter.ellipse(center_x - 14, top + 18, 14, 9)
        painter.fill(lighter(colors.hair, 0.4))

    painter.shaded(head_path, colors.hair, 10, strands)
    tail_top = top + 52

    def ponytail_path():
        context = painter.context
        context.move_to(center_x - 10, tail_top)
        context.curve_to(center_x - 18 + sway, tail_top + 30, center_x - 8 + sway * 1.5, tail_top + 60, center_x + sway * 2, tail_top + 76)
        context.curve_to(center_x + 10 + sway * 1.5, tail_top + 58, center_x + 16 + sway, tail_top + 30, center_x + 10, tail_top)
        context.close_path()

    painter.shaded(ponytail_path, colors.hair, 6)
    painter.rounded_rect(center_x - 11, tail_top - 4, 22, 10, 4)
    painter.outline(darker(colors.coat, 0.8))


def draw_duelist(painter, pose, colors):
    center_x = 128
    body_top = 118 + pose.bob
    painter.legs(center_x, 196, pose, colors.trousers, rgb("2b1c17"), gap=8)
    shirt = rgb("e6e2d6")
    glove = rgb("3d2a22")
    painter.arm(center_x - 50, body_top + 4, -pose.swing * 2, shirt, glove, length=52)
    painter.arm(center_x + 50, body_top + 4, pose.swing * 2, shirt, glove, length=52)
    painter.shaded(lambda: painter.rounded_rect(center_x - 42, body_top - 4, 84, 92, 14), colors.coat, 14)
    painter.rounded_rect(center_x - 44, body_top + 56, 88, 12, 4)
    painter.outline(rgb("231815"))
    duelist_cape(painter, center_x, body_top - 2, pose, colors)
    painter.ellipse(center_x + 44, body_top + 2, 22, 16)
    painter.outline(rgb("b5bcc6"))
    duelist_head(painter, center_x, body_top - 86, pose.sway, colors)


def ranger_quiver(painter, center_x, top, sway):
    context = painter.context
    context.save()
    context.translate(center_x + 20, top + 22)
    context.rotate(0.42)
    for arrow_x in (-10, -2, 6):
        context.move_to(arrow_x, -36)
        context.line_to(arrow_x, 0)
        painter.line(rgb("c9a676"), 4)
        context.move_to(arrow_x - 5, -46)
        context.line_to(arrow_x + 5, -46)
        context.line_to(arrow_x + 4, -32)
        context.line_to(arrow_x - 4, -32)
        context.close_path()
        painter.outline(rgb("eee6d6"))
    painter.shaded(lambda: painter.rounded_rect(-18, -28, 36, 90, 10), rgb("6e4524"), 8)
    painter.rounded_rect(-20, -30, 40, 12, 4)
    painter.outline(rgb("4a2e17"))
    context.restore()


def ranger_hood(painter, center_x, top, sway):
    hood = rgb("8a3c24")

    def hood_path():
        context = painter.context
        context.move_to(center_x - 42, top + 80)
        context.curve_to(center_x - 52, top + 36, center_x - 30, top, center_x, top)
        context.curve_to(center_x + 30, top, center_x + 52, top + 36, center_x + 42, top + 80)
        context.curve_to(center_x + 20, top + 92, center_x - 20, top + 92, center_x - 42, top + 80)
        context.close_path()

    def seam():
        context = painter.context
        context.move_to(center_x, top + 2)
        context.curve_to(center_x + 2, top + 30, center_x, top + 60, center_x + 2 + sway * 0.3, top + 88)
        painter.line(darker(hood, 0.75), 4)
        painter.ellipse(center_x - 18, top + 24, 14, 10)
        painter.fill(lighter(hood, 0.2))

    painter.shaded(hood_path, hood, 12, seam)


def draw_ranger(painter, pose):
    center_x = 128
    body_top = 118 + pose.bob
    leather = rgb("5c3f2c")
    painter.legs(center_x, 196, pose, rgb("4a3526"), rgb("2a1d15"), gap=8)
    glove = rgb("3d291c")
    painter.arm(center_x - 48, body_top + 4, -pose.swing * 2, leather, glove, length=52)
    painter.arm(center_x + 48, body_top + 4, pose.swing * 2, leather, glove, length=52)
    painter.shaded(lambda: painter.rounded_rect(center_x - 40, body_top - 4, 80, 90, 14), rgb("6b4a32"), 14)
    painter.rounded_rect(center_x - 42, body_top + 56, 84, 12, 4)
    painter.outline(rgb("3a2516"))
    painter.context.move_to(center_x - 38, body_top + 4)
    painter.context.line_to(center_x + 36, body_top + 60)
    painter.line(rgb("3a2516"), 8)
    ranger_hood(painter, center_x, body_top - 80, pose.sway)
    ranger_quiver(painter, center_x, body_top, pose.sway)


VIKING_RAIDER = VikingColors(rgb("d1801f"), rgb("b33021"), rgb("573314"), rgb("6b4220"))
VIKING_FROST = VikingColors(rgb("e4eefa"), rgb("2a7fb3"), rgb("8a97ad"), rgb("5a3c22"))
DUELIST_BLADE = DuelistColors(rgb("e6c057"), rgb("4b3a33"), rgb("4f6e2e"), rgb("3a2a26"))
DUELIST_SHADOW = DuelistColors(rgb("dde4e8"), rgb("26324a"), rgb("2a4d78"), rgb("1f2533"))

SKIN_PAINTERS = {
    "viking_raider": lambda painter, pose: draw_viking(painter, pose, VIKING_RAIDER),
    "viking_frost": lambda painter, pose: draw_viking(painter, pose, VIKING_FROST),
    "archmage": draw_wizard,
    "duelist_blade": lambda painter, pose: draw_duelist(painter, pose, DUELIST_BLADE),
    "duelist_shadow": lambda painter, pose: draw_duelist(painter, pose, DUELIST_SHADOW),
    "ranger": draw_ranger,
}


def find_pose(frame_index, is_walking):
    phase = frame_index / FRAME_COUNT * math.tau
    if is_walking:
        return Pose(math.sin(phase), abs(math.sin(phase)) * 4, -math.sin(phase) * 6, True)
    return Pose(0.0, (1 + math.sin(phase)) * 1.2, math.sin(phase) * 1.5, False)


def render_frame(draw_skin, pose, transform=None):
    surface = cairo.ImageSurface(cairo.FORMAT_ARGB32, FRAME_SIZE, FRAME_SIZE)
    context = cairo.Context(surface)
    context.set_line_join(cairo.LINE_JOIN_ROUND)
    context.set_line_cap(cairo.LINE_CAP_ROUND)
    if transform is not None:
        context.translate(transform[0], transform[1])
        context.scale(transform[2], transform[2])
        context.translate(-transform[3], -transform[4])
    draw_skin(Painter(context), pose)
    surface.flush()
    return Image.frombuffer("RGBA", (FRAME_SIZE, FRAME_SIZE), bytes(surface.get_data()), "raw", "BGRA", 0, 1).copy()


def find_fit(draw_skin, front_frame):
    front_box = front_frame.getbbox()
    raw_box = render_frame(draw_skin, find_pose(0, False)).getbbox()
    scale = (front_box[3] - front_box[1]) / (raw_box[3] - raw_box[1])
    front_center = (front_box[0] + front_box[2]) / 2
    raw_center = (raw_box[0] + raw_box[2]) / 2
    return front_center, front_box[3], scale, raw_center, raw_box[3]


def build_sheet(skin_id):
    reference = Image.open(REFERENCE_DIRECTORY / f"{skin_id}_body.png").convert("RGBA")
    draw_skin = SKIN_PAINTERS[skin_id]
    transform = find_fit(draw_skin, reference.crop((0, 0, FRAME_SIZE, FRAME_SIZE)))
    sheet = Image.new("RGBA", (reference.width, FRAME_SIZE * 4), (0, 0, 0, 0))
    sheet.alpha_composite(reference.crop((0, 0, reference.width, FRAME_SIZE * 2)), (0, 0))
    for row, is_walking in ((2, False), (3, True)):
        for frame_index in range(FRAME_COUNT):
            frame = render_frame(draw_skin, find_pose(frame_index, is_walking), transform)
            sheet.alpha_composite(frame, (frame_index * FRAME_SIZE, row * FRAME_SIZE))
    return sheet


def save_preview(sheets):
    preview = Image.new("RGBA", (FRAME_SIZE * 4, FRAME_SIZE * len(sheets)), (60, 60, 70, 255))
    for index, sheet in enumerate(sheets):
        for column, (left, top) in enumerate(((0, 0), (0, 2), (2, 2), (4, 3))):
            frame = sheet.crop((left * FRAME_SIZE, top * FRAME_SIZE, (left + 1) * FRAME_SIZE, (top + 1) * FRAME_SIZE))
            preview.alpha_composite(frame, (column * FRAME_SIZE, index * FRAME_SIZE))
    preview.resize((preview.width // 2, preview.height // 2)).save("/tmp/skin_backs.png")


def main(arguments):
    wants_preview = "--preview" in arguments
    skin_ids = [argument for argument in arguments if not argument.startswith("--")] or list(SKIN_PAINTERS)
    sheets = []
    for skin_id in skin_ids:
        sheet = build_sheet(skin_id)
        sheet.save(SKIN_DIRECTORY / skin_id / "body.png")
        sheets.append(sheet)
        print(f"{skin_id}: {sheet.width}x{sheet.height}")
    if wants_preview:
        save_preview(sheets)


if __name__ == "__main__":
    main(sys.argv[1:])
