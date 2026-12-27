import math
from dataclasses import dataclass

from brush import OUTLINE, chain, darker, ellipse_path, lighter, mirror, rgb, shift, sway

FRAME_COUNT = 8
WHITE = rgb("fbf8f2")


@dataclass(frozen=True)
class Pose:
    stride: float
    left_lift: float
    right_lift: float
    bob: float
    cloth: float

    @staticmethod
    def at(frame_index, is_walking):
        phase = frame_index / FRAME_COUNT * math.tau
        if not is_walking:
            return Pose(0.0, 0.0, 0.0, (1 - math.cos(phase)) * 1.1, math.sin(phase) * 1.6)
        return Pose(
            math.sin(phase),
            max(0.0, math.cos(phase)) * 9,
            max(0.0, -math.cos(phase)) * 9,
            abs(math.cos(phase)) * -3,
            -4 + math.sin(phase * 2) * 3)

    @property
    def body(self):
        return shift(0, self.bob)

    def cape(self, top, bottom, strength=1.0):
        return chain(sway(top, bottom, self.cloth * strength), self.body)


def draw_legs(brush, pose, trousers, boot, cuff=None, spread=17, center_x=128, sole=250):
    for side, lift in ((-1, pose.left_lift), (1, pose.right_lift)):
        warp = shift(center_x + side * spread + side * pose.stride * 2.5, sole - lift)
        brush.volume("M -13 -62 L 13 -62 L 12 -20 L -12 -20 Z", trousers, warp)
        brush.volume(
            "M -14 -31 L 13 -31 C 13 -21 15 -16 17 -10 C 18 -3 15 0 10 0 L -11 0 C -16 0 -17 -5 -16 -11 Z", boot, warp)
        if cuff is not None:
            brush.volume("M -16 -36 L 15 -36 L 15 -26 L -16 -26 Z", cuff, warp, 3.6)


def draw_arm(brush, pose, side, sleeve, glove, cuff=None, shoulder_y=132, reach=48, width=12, center_x=128):
    swing = pose.stride * side * 4
    warp = chain(
        lambda x, y: (center_x + side * x, y + shoulder_y),
        lambda x, y: (x + swing * max(0.0, (y - shoulder_y) / reach), y),
        pose.body)
    brush.volume(
        f"M {36 - width / 2} -4 C 48 -8 58 2 {52 + width / 2} {reach * 0.5} L {50 + width / 2} {reach} "
        f"L {48 - width / 2} {reach} C {46 - width / 2} {reach * 0.6} 38 {reach * 0.4} {36 - width / 2} -4 Z",
        sleeve, warp)
    brush.volume(ellipse_path(49, reach + 7, width * 0.82, width * 0.8), glove, warp)
    if cuff is not None:
        brush.volume(
            f"M {46 - width / 2} {reach - 12} L {53 + width / 2} {reach - 12} L {54 + width / 2} {reach + 1} "
            f"L {45 - width / 2} {reach + 1} Z", cuff, warp, 3.8)


def draw_eyes(brush, warp, iris, center_x=137, center_y=84, gap=25, brow=None, brow_tilt=0, size=1.0):
    for side in (-1, 1):
        eye_x = center_x + side * gap / 2
        narrow = 1.0 if side < 0 else 0.92
        brush.flat(ellipse_path(eye_x, center_y, 8.2 * size * narrow, 9.8 * size), OUTLINE, warp)
        brush.flat(ellipse_path(eye_x, center_y + 0.6, 6.6 * size * narrow, 8.2 * size), WHITE, warp)
        brush.flat(ellipse_path(eye_x + 1.4, center_y + 1, 4.6 * size, 6 * size), iris, warp)
        brush.flat(ellipse_path(eye_x + 1.6, center_y + 1.2, 2.4 * size, 3.4 * size), OUTLINE, warp)
        brush.flat(ellipse_path(eye_x - 0.4, center_y - 2.2, 1.9 * size, 2.2 * size), WHITE, warp)
        if brow is not None:
            inner, outer = eye_x - side * 8, eye_x + side * 8
            brush.line(
                f"M {outer} {center_y - 13 - brow_tilt} Q {eye_x} {center_y - 18} {inner} {center_y - 13 + brow_tilt}",
                brow, 4, warp)


def draw_face(brush, warp, skin, iris, brow, brow_tilt=1.5, has_mouth=True):
    brush.volume(
        "M 97 74 C 97 48 114 40 134 40 C 156 40 170 52 170 76 C 170 98 156 116 137 118 C 114 118 97 100 97 74 Z",
        skin, warp, gloss=0.16, depth=0.2)
    draw_eyes(brush, warp, iris, brow=brow, brow_tilt=brow_tilt)
    brush.line("M 141 91 Q 145 96 140 97", darker(skin, 0.4), 2.4, warp)
    if has_mouth:
        brush.line("M 130 105 Q 138 110 146 104", darker(rgb("a8483c"), 0.2), 2.8, warp)


def draw_belt(brush, warp, leather, buckle, top=182, half_width=36, center_x=128, buckle_x=134):
    brush.volume(
        f"M {center_x - half_width} {top} Q {center_x} {top + 5} {center_x + half_width} {top} "
        f"L {center_x + half_width} {top + 11} Q {center_x} {top + 17} {center_x - half_width} {top + 11} Z",
        leather, warp, 3.8)
    if buckle is not None:
        brush.volume(
            f"M {buckle_x - 8} {top} L {buckle_x + 8} {top} L {buckle_x + 8} {top + 16} L {buckle_x - 8} {top + 16} Z",
            buckle, warp, 3.4, gloss=0.45)


def draw_quiver(brush, warp, leather, trim, feather, is_behind):
    lean = (lambda x, y: (166 + x * 0.93 - y * 0.34, 150 + y * 0.93 + x * 0.34)) if is_behind else (
        lambda x, y: (140 + x * 0.88 - y * 0.47, 150 + y * 0.88 + x * 0.47))
    placed = chain(lean, warp)
    for arrow_x, arrow_top in ((-9, -58), (0, -64), (9, -56)):
        brush.line(f"M {arrow_x} {arrow_top} L {arrow_x} -20", OUTLINE, 6.5, placed)
        brush.line(f"M {arrow_x} {arrow_top} L {arrow_x} -20", rgb("c9a676"), 2.6, placed)
        brush.volume(
            f"M {arrow_x} {arrow_top - 6} L {arrow_x + 6} {arrow_top + 1} L {arrow_x + 5} {arrow_top + 15} "
            f"L {arrow_x - 5} {arrow_top + 15} L {arrow_x - 6} {arrow_top + 1} Z", feather, placed, 3)
    brush.volume("M -16 -34 L 16 -34 L 13 40 Q 0 48 -13 40 Z", leather, placed)
    brush.volume("M -18 -38 L 18 -38 L 17 -26 L -17 -26 Z", trim, placed, 3.8)
    brush.volume("M -15 18 L 15 18 L 14 28 L -14 28 Z", trim, placed, 3.4)


def both_sides(draw_side, center_x=128):
    draw_side(lambda x, y: (x, y))
    draw_side(mirror(center_x))


def hair_strands(brush, warp, color, strands, width=3):
    for strand in strands:
        brush.line(strand, darker(color, 0.3), width, warp)


def highlight(brush, warp, color, path, width=5):
    brush.line(path, lighter(color, 0.5), width, warp, 0.75)
