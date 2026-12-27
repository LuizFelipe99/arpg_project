import json
import math
from dataclasses import dataclass
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

from arms import CELL, FOREARM_LENGTH, PIVOT, UPPER_LENGTH, draw_arm_sheet
from body import CENTER, FRAME_SIZE

PROJECT_DIRECTORY = Path(__file__).resolve().parents[3]
CANVAS = 440
ORIGIN = (CANVAS // 2, 300)
SHIELD_SIZE = 82
SWAY = 9
ARM_SHARE = 0.45
BENT_STRETCH = 0.6
FULL_STRETCH = 0.84
TWO_HANDED_STRETCH = 0.55
DEPTH_LOSS = 0.3
OUTWARD_SHIFT = 7
RAISED_SHIFT = 44
CHEST_SHARE = 0.15
TWO_HANDED_CHEST_SHARE = 0.55
UPRIGHT_LEAN = 0.95
UPRIGHT_OUTWARD = 0.25
UPRIGHT_SWING = 0.65
UPRIGHT_SWING_LOSS = 0.7
UPRIGHT_HEIGHT = 0.9
UPRIGHT_DROP = 0.3
UPRIGHT_REACH = 0.6
BOW_STRETCH = 0.98
BOW_DROP = -11
BOW_SHOULDER_SHIFT = 11
BOW_BACK_SHIFT = 0.8
BOW_TILT = 0.6
WIDEST_BOW_TURN = 35
STRING_COLOR = (237, 230, 209)
STRING_OUTLINE = (31, 18, 15)
ARROW_WOOD = (107, 74, 43)
ARROW_STEEL = (199, 204, 214)
ARROW_FEATHER = (235, 227, 207)
STRING_SCALE = 4
ARM_LENGTH = UPPER_LENGTH + FOREARM_LENGTH


def load_table(name):
    return json.loads((PROJECT_DIRECTORY / "data" / f"{name}.json").read_text(encoding="utf-8-sig"))


def translate(x, y):
    return np.array([[1, 0, x], [0, 1, y], [0, 0, 1]], float)


def turn_matrix(radians):
    cosine, sine = math.cos(radians), math.sin(radians)
    return np.array([[cosine, -sine, 0], [sine, cosine, 0], [0, 0, 1]], float)


def scale(x, y):
    return np.diag([x, y, 1.0])


def bend_arm(shoulder, hand, bend):
    x, y = hand[0] - shoulder[0], hand[1] - shoulder[1]
    distance = max(math.hypot(x, y), 0.001)
    if distance > ARM_LENGTH * 0.995:
        ratio = ARM_LENGTH * 0.995 / distance
        x, y, distance = x * ratio, y * ratio, distance * ratio
    middle = (shoulder[0] + x / 2, shoulder[1] + y / 2)
    height = math.sqrt(max(0, UPPER_LENGTH ** 2 - distance ** 2 / 4)) * bend
    return (middle[0] - y / distance * height, middle[1] + x / distance * height), (shoulder[0] + x, shoulder[1] + y)


def blend(start, end, ratio):
    return start + (end - start) * ratio


def find_elbow_side(shoulder, hand):
    return max(-1, min(1, (hand[0] - shoulder[0]) / 12))


@dataclass(frozen=True)
class Aim:
    angle: float
    offset: float
    reach: float = 0
    rise: float = 0
    draw: float = 0
    hold: float = 0


class Puppet:
    def __init__(self, skin, weapon=None, shield=None):
        self.definition = next(entry for entry in load_table("skins") if entry["id"] == skin.id)
        self.arms = draw_arm_sheet(skin)
        table = load_table("weapon_grips")
        self.grip = next((entry for entry in table["grips"] if entry["weapon"] == weapon), None)
        hold_id = self.grip["holdId"] if self.grip else "Empty"
        self.hold = next(entry for entry in table["holds"] if entry["id"] == hold_id)
        self.stances = {stance["view"]: stance for stance in table["bowStances"]}
        weapon_folder = self.definition["weaponFolder"].replace("res://", "")
        self.weapon = weapon and Image.open(PROJECT_DIRECTORY / weapon_folder / f"{weapon}.png").convert("RGBA")
        self.shield = shield and Image.open(PROJECT_DIRECTORY / "assets" / "items" / f"{shield}.png").convert("RGBA")

    def compose(self, body, shoulders, step, turn, aim=None):
        canvas = Image.new("RGBa", (CANVAS, CANVAS))
        if self.hold.get("isOffHanded"):
            return self._compose_bow(canvas, body, shoulders, step, turn, aim)
        main, off = (self._place(point) for point in shoulders)
        hand, angle = self._find_rest(main, step, turn) if aim is None else self._find_aimed(main, off, aim, turn)
        elbow, hand = bend_arm(main, hand, (-1 if turn.front < -0.9 else 1) if aim is None else find_elbow_side(main, hand))
        support = self._find_support(hand, angle, off, step, turn) if aim is None else self._find_braced(hand, angle, off, aim, step, turn)
        off_elbow, off_hand = bend_arm(off, support, (-1 if turn.front > 0.9 else 1) if aim is None else find_elbow_side(off, support))
        body_layer = lambda: self._draw(canvas, body, translate(ORIGIN[0] - CENTER, ORIGIN[1] - 250))
        main_layer = lambda: self._draw_arm(canvas, main, elbow, hand, angle, 0, None, turn)
        off_layer = lambda: self._draw_arm(canvas, off, off_elbow, off_hand, angle, 1, self.shield, turn)
        shoulder_layer = lambda: self._draw_limb(canvas, 1, off, off_elbow)
        reach_layer = lambda: self._draw_arm(canvas, off, off_elbow, off_hand, angle, None, self.shield, turn)
        reaches_away = turn.is_away and (aim is None and turn.is_straight or aim is not None and math.sin(angle) < 0.6)
        if reaches_away:
            layers = [off_layer, main_layer, body_layer]
        elif turn.front > 0.9:
            layers = [body_layer, off_layer, main_layer]
        elif turn.front > 0.5 and (self.shield or self.hold["isTwoHanded"]):
            layers = [shoulder_layer, body_layer, reach_layer, main_layer]
        else:
            layers = [off_layer, body_layer, main_layer]
        if self.hold["isTwoHanded"]:
            arm = reach_layer if reach_layer in layers else off_layer
            layers.remove(arm)
            layers.insert(layers.index(main_layer) + 1, arm)
        for layer in layers:
            layer()
        return canvas.convert("RGBA")

    def _compose_bow(self, canvas, body, shoulders, step, turn, aim):
        main, off = (self._place(point) for point in shoulders)
        stance = self.stances.get(round(turn.yaw / 45))
        squash = 1
        if aim is None:
            hand, angle = self._find_rest(off, step, turn, -1)
            if stance:
                off, hand = ((x + stance["restShift"], y) for x, y in (off, hand))
                angle = math.radians(stance["restAngle"] + step.swing * 5)
            elbow, hand = bend_arm(off, hand, 1)
            pull_hand = self._find_support(hand, angle, main, step, turn, -1)
            pull_elbow, pull_hand = bend_arm(main, pull_hand, -1 if turn.front < -0.9 else 1)
        elif stance:
            hand, angle, squash = self._find_stance(stance, main, off, aim, turn)
            anchor = self._find_middle(main, off, stance["pullX"], stance["pullY"])
            off = (off[0] + stance["bowShoulder"], off[1])
            elbow, hand = bend_arm(off, hand, stance["bowElbow"])
            string = self._weapon_matrix(hand, angle, squash) @ (self.grip["string"]["x"], self.grip["string"]["middle"], 1)
            nock = [blend(start, end, aim.draw) for start, end in zip(string, anchor)]
            main = (main[0] + stance["pullShoulder"], main[1])
            pull_elbow, pull_hand = bend_arm(main, nock, stance["pullElbow"])
        else:
            shift = math.cos(math.radians(aim.angle + aim.offset)) * BOW_SHOULDER_SHIFT
            off = (off[0] + shift, off[1])
            main = (main[0] - shift * BOW_BACK_SHIFT, main[1])
            hand, angle = self._find_bow_aim(main, off, aim)
            elbow, hand = bend_arm(off, hand, find_elbow_side(off, hand))
            nock = self._weapon_matrix(hand, angle) @ (*self._find_nock(aim), 1)
            pull_elbow, pull_hand = bend_arm(main, nock[:2], -1)
        body_layer = lambda: self._draw(canvas, body, translate(ORIGIN[0] - CENTER, ORIGIN[1] - 250))
        shoulder_layer = lambda: self._draw_limb(canvas, 1, off, elbow)
        pull_layer = lambda: self._draw_arm(canvas, main, pull_elbow, pull_hand, angle, 0, None, turn)

        def bow_layer(upper_cell=1):
            if upper_cell is not None:
                shoulder_layer()
            self._draw_limb(canvas, 2, elbow, hand)
            self._draw(canvas, self.weapon, self._weapon_matrix(hand, angle, squash))
            self._draw_string(canvas, hand, angle, squash, pull_hand, aim.hold if aim else 0)
            self._draw(canvas, self._cell(3), translate(*hand) @ turn_matrix(angle) @ translate(-CELL / 2, -CELL / 2))

        if turn.is_away:
            layers = [bow_layer, pull_layer, body_layer] if turn.is_straight else [bow_layer, body_layer, pull_layer]
        elif turn.front > 0.9:
            layers = [body_layer, bow_layer, pull_layer]
        else:
            layers = [shoulder_layer, body_layer, lambda: bow_layer(None), pull_layer]
        for layer in layers:
            layer()
        return canvas.convert("RGBA")

    @staticmethod
    def _find_middle(main, off, x, y):
        return (main[0] + off[0]) / 2 + x, (main[1] + off[1]) / 2 + y

    def _find_stance(self, stance, main, off, aim, turn):
        tilt = math.radians(max(-WIDEST_BOW_TURN, min(WIDEST_BOW_TURN, math.remainder(aim.angle + aim.offset - 90 + turn.yaw, 360)))) * BOW_TILT
        x, y = stance["bowX"], stance["bowY"]
        cosine, sine = math.cos(tilt), math.sin(tilt)
        hand = self._find_middle(main, off, x * cosine - y * sine, x * sine + y * cosine)
        return hand, math.radians(stance["angle"]) + tilt, stance["squash"]

    def _find_bow_aim(self, main, off, aim):
        angle = math.radians(aim.angle + aim.offset)
        distance = ARM_LENGTH * BOW_STRETCH
        anchor = [blend(start, end, CHEST_SHARE) for start, end in zip(off, main)]
        return (anchor[0] + math.cos(angle) * distance, anchor[1] + BOW_DROP + math.sin(angle) * distance), angle

    def _find_nock(self, aim):
        string = self.grip["string"]
        return string["x"] - string["pull"] * aim.draw, string["middle"]

    def _draw_string(self, canvas, hand, angle, squash, pull_hand, hold):
        string = self.grip["string"]
        matrix = self._weapon_matrix(hand, angle, squash)
        held = np.linalg.inv(matrix) @ (*pull_hand, 1)
        nock = [blend(start, end, hold) for start, end in zip((string["x"], string["middle"]), held)]
        layer = Image.new("RGBA", (256 * STRING_SCALE, 256 * STRING_SCALE))
        painter = ImageDraw.Draw(layer)
        place = lambda x, y: ((x + 64) * STRING_SCALE, (y + 64) * STRING_SCALE)
        tips = [(string["x"], string["middle"] + side * string["halfHeight"]) for side in (-1, 1)]
        for width, color in ((4.4, STRING_OUTLINE), (1.8, STRING_COLOR)):
            painter.line([place(*tips[0]), place(*nock), place(*tips[1])], fill=color, width=round(width * STRING_SCALE), joint="curve")
        if hold > 0.5:
            self._draw_arrow(painter, place, nock, (self.grip["x"] + 14, self.grip["y"]))
        self._draw(canvas, layer, matrix @ translate(-64, -64) @ scale(1 / STRING_SCALE, 1 / STRING_SCALE))

    @staticmethod
    def _draw_arrow(painter, place, nock, tip):
        length = math.hypot(tip[0] - nock[0], tip[1] - nock[1])
        along = ((tip[0] - nock[0]) / length, (tip[1] - nock[1]) / length)
        point = lambda x, y: place(nock[0] + along[0] * x - along[1] * y, nock[1] + along[1] * x + along[0] * y)
        for width, color in ((6, STRING_OUTLINE), (2.8, ARROW_WOOD)):
            painter.line([point(0, 0), point(length, 0)], fill=color, width=round(width * STRING_SCALE))
        shapes = [([(length - 2, -5), (length + 10, 0), (length - 2, 5)], ARROW_STEEL)]
        shapes += [([(2, side), (12, side), (8, side * 6), (-1, side * 6)], ARROW_FEATHER) for side in (-1, 1)]
        for shape, color in shapes:
            corners = [point(*corner) for corner in shape]
            painter.polygon(corners, fill=color)
            painter.line(corners + corners[:1], fill=STRING_OUTLINE, width=round(1.6 * STRING_SCALE), joint="curve")

    def _place(self, point):
        return point[0] + ORIGIN[0] - CENTER, point[1] + ORIGIN[1] - 250

    def _find_rest(self, shoulder, step, turn, outward=1):
        across = max(0, turn.front) * turn.side * 2 if outward > 0 else 0
        forward = self.hold["handForward"] * (1 - 0.9 * across) - step.swing * SWAY * outward
        hand = (
            shoulder[0] + turn.side * forward - turn.front * outward * OUTWARD_SHIFT,
            shoulder[1] + turn.front * 0.45 * forward + self.hold["handDown"] - abs(step.swing) * 3)
        rise = math.radians(self.hold["angle"] + step.swing * 5)
        flat = math.cos(rise)
        drop = min(0, turn.front) if self.hold["isTwoHanded"] else turn.front
        return hand, math.atan2(math.sin(rise) + flat * drop * 0.4, flat * turn.side - turn.front * outward * (0.1 + 0.3 * flat) - across * flat * 1.2)

    def _find_aimed(self, main, off, aim, turn):
        is_two_handed = self.hold["isTwoHanded"]
        share = TWO_HANDED_CHEST_SHARE if is_two_handed else CHEST_SHARE
        anchor = [blend(start, end, share) for start, end in zip(main, off)]
        offset = math.radians(aim.offset)
        arm_angle = math.radians(aim.angle) + offset * blend(ARM_SHARE, 1, aim.rise)
        facing = blend(max(0, math.cos(offset)), 1, aim.rise)
        stretch = TWO_HANDED_STRETCH if is_two_handed else blend(BENT_STRETCH, FULL_STRETCH, facing)
        distance = min(ARM_LENGTH, max(8, ARM_LENGTH * stretch + aim.reach * (UPRIGHT_REACH if self.hold.get("isUpright") else 0.35) / self.definition["bodyScale"]))
        depth = 1 - DEPTH_LOSS * abs(turn.front) * (1 - aim.rise)
        outward = 0 if is_two_handed else turn.front * OUTWARD_SHIFT + (turn.front - turn.side) * RAISED_SHIFT * aim.rise
        return (anchor[0] + math.cos(arm_angle) * distance - outward, anchor[1] + math.sin(arm_angle) * distance * depth), self._find_weapon_angle(aim, turn)

    def _find_weapon_angle(self, aim, turn):
        angle = math.radians(aim.angle)
        if not self.hold.get("isUpright"):
            return angle + math.radians(aim.offset)
        up = math.remainder(-math.pi / 2 - angle, math.tau)
        swing = (math.radians(aim.offset) - up * aim.rise) * UPRIGHT_SWING * (1 - UPRIGHT_SWING_LOSS * abs(turn.front))
        lean = math.atan2(math.sin(angle) * UPRIGHT_DROP - UPRIGHT_HEIGHT, math.cos(angle) * UPRIGHT_LEAN - turn.front ** 3 * UPRIGHT_OUTWARD)
        return lean + math.remainder(-math.pi / 2 - lean, math.tau) * aim.rise + swing

    def _find_braced(self, hand, angle, shoulder, aim, step, turn):
        if self.hold["isTwoHanded"]:
            distance = self.grip["supportDistance"] * self.definition["weaponScale"] / self.definition["bodyScale"]
            return hand[0] + math.cos(angle) * distance, hand[1] + math.sin(angle) * distance
        if self.shield:
            return self._find_support(hand, angle, shoulder, step, turn)
        direction, pull = math.radians(aim.angle), 12 * math.sin(math.radians(aim.offset))
        return shoulder[0] + math.cos(direction) * (10 - pull), shoulder[1] + 26 + math.sin(direction) * (6 - pull * 0.5)

    def _find_support(self, hand, angle, shoulder, step, turn, outward=1):
        if self.hold["isTwoHanded"]:
            distance = self.grip["supportDistance"] * self.definition["weaponScale"] / self.definition["bodyScale"]
            return hand[0] + math.cos(angle) * distance, hand[1] + math.sin(angle) * distance
        if self.shield:
            return shoulder[0] + turn.side * (20 + step.swing * 3) + turn.front * 2, shoulder[1] + 28 + turn.front * 4
        reach = step.swing * SWAY * 1.6 * outward
        return shoulder[0] + turn.side * (reach - 2) + turn.front * outward * 5, shoulder[1] + ARM_LENGTH * 0.94 + turn.front * reach * 0.3

    def _draw_arm(self, canvas, shoulder, elbow, hand, angle, upper_cell, shield, turn):
        if shield and turn.is_away:
            self._draw_shield(canvas, hand, turn)
        if upper_cell is not None:
            self._draw_limb(canvas, upper_cell, shoulder, elbow)
        self._draw_limb(canvas, 2, elbow, hand)
        if upper_cell == 0 and self.weapon and not self.hold.get("isOffHanded"):
            self._draw_weapon(canvas, hand, angle)
        fist = translate(*hand) @ turn_matrix(angle) @ translate(-CELL / 2, -CELL / 2)
        self._draw(canvas, self._cell(3), fist)
        if shield and not turn.is_away:
            self._draw_shield(canvas, hand, turn)

    def _draw_limb(self, canvas, cell, start, end):
        angle = math.atan2(end[1] - start[1], end[0] - start[0]) - math.pi / 2
        self._draw(canvas, self._cell(cell), translate(*start) @ turn_matrix(angle) @ translate(-PIVOT[0], -PIVOT[1]))

    def _draw_weapon(self, canvas, hand, angle):
        self._draw(canvas, self.weapon, self._weapon_matrix(hand, angle))

    def _weapon_matrix(self, hand, angle, squash=1):
        size = self.definition["weaponScale"] / self.definition["bodyScale"]
        flip = -1 if self.grip["artAngle"] and math.cos(angle) >= 0 else 1
        matrix = translate(*hand) @ turn_matrix(angle) @ scale(size * squash, size * flip) @ turn_matrix(-math.radians(self.grip["artAngle"]))
        return matrix @ translate(-self.grip["x"], -self.grip["y"])

    def _draw_shield(self, canvas, hand, turn):
        size = SHIELD_SIZE / self.shield.height
        self._draw(canvas, self.shield, translate(*hand) @ scale(size * (1 - 0.35 * turn.side ** 2), size) @ translate(-self.shield.width / 2, -self.shield.height / 2))

    def _cell(self, index):
        return self.arms.crop((index * CELL, 0, (index + 1) * CELL, CELL))

    @staticmethod
    def _draw(canvas, image, matrix):
        inverse = np.linalg.inv(matrix)
        layer = image.convert("RGBa").transform(canvas.size, Image.Transform.AFFINE, tuple(inverse[:2].ravel()), Image.Resampling.BICUBIC)
        merged = Image.alpha_composite(canvas.convert("RGBA"), layer.convert("RGBA"))
        canvas.paste(merged.convert("RGBa"))
