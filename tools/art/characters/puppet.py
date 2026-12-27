import json
import math
from pathlib import Path

import numpy as np
from PIL import Image

from arms import CELL, FOREARM_LENGTH, PIVOT, UPPER_LENGTH
from body import CENTER, FRAME_SIZE

PROJECT_DIRECTORY = Path(__file__).resolve().parents[3]
CANVAS = 440
ORIGIN = (CANVAS // 2, 300)
SHIELD_SIZE = 82
SWAY = 9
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


class Puppet:
    def __init__(self, skin, weapon=None, shield=None):
        folder = PROJECT_DIRECTORY / "assets" / "skins"
        self.definition = next(entry for entry in load_table("skins") if entry["id"] == skin.id)
        self.arms = Image.open(folder / skin.id / "arms.png").convert("RGBA")
        table = load_table("weapon_grips")
        self.grip = next((entry for entry in table["grips"] if entry["weapon"] == weapon), None)
        hold_id = self.grip["holdId"] if self.grip else "Empty"
        self.hold = next(entry for entry in table["holds"] if entry["id"] == hold_id)
        weapon_folder = self.definition["weaponFolder"].replace("res://", "")
        self.weapon = weapon and Image.open(PROJECT_DIRECTORY / weapon_folder / f"{weapon}.png").convert("RGBA")
        self.shield = shield and Image.open(PROJECT_DIRECTORY / "assets" / "items" / f"{shield}.png").convert("RGBA")

    def compose(self, body, shoulders, step, turn, aim=None):
        canvas = Image.new("RGBa", (CANVAS, CANVAS))
        main, off = (self._place(point) for point in shoulders)
        hand, angle = self._find_rest(main, step, turn) if aim is None else self._find_aimed(main, aim)
        elbow, hand = bend_arm(main, hand, -1 if turn.front < -0.9 else 1)
        support = self._find_support(hand, angle, off, step, turn)
        off_elbow, off_hand = bend_arm(off, support, -1 if turn.front > 0.9 else 1)
        body_layer = lambda: self._draw(canvas, body, translate(ORIGIN[0] - CENTER, ORIGIN[1] - 250))
        main_layer = lambda: self._draw_arm(canvas, main, elbow, hand, angle, 0, None, turn)
        off_layer = lambda: self._draw_arm(canvas, off, off_elbow, off_hand, angle, 1, self.shield, turn)
        if turn.front < -0.9:
            layers = [off_layer, main_layer, body_layer]
        elif turn.front > 0.5:
            layers = [body_layer, off_layer, main_layer]
        else:
            layers = [off_layer, body_layer, main_layer]
        for layer in layers:
            layer()
        return canvas.convert("RGBA")

    def _place(self, point):
        return point[0] + ORIGIN[0] - CENTER, point[1] + ORIGIN[1] - 250

    def _find_rest(self, shoulder, step, turn):
        across = 0 if self.hold["isTwoHanded"] else max(0, turn.front) * turn.side * 2
        forward = self.hold["handForward"] * (1 - 0.9 * across) - step.swing * SWAY
        hand = (
            shoulder[0] + turn.side * forward - turn.front * 7,
            shoulder[1] + turn.front * 0.45 * forward + self.hold["handDown"] - abs(step.swing) * 3)
        rise = math.radians(self.hold["angle"] + step.swing * 5)
        flat = math.cos(rise)
        return hand, math.atan2(math.sin(rise) + flat * turn.front * 0.4, flat * turn.side - turn.front * (0.1 + 0.3 * flat) - across * flat * 1.2)

    @staticmethod
    def _find_aimed(shoulder, aim):
        angle = math.radians(aim)
        return (shoulder[0] + math.cos(angle) * ARM_LENGTH * 0.8, shoulder[1] + math.sin(angle) * ARM_LENGTH * 0.8), angle

    def _find_support(self, hand, angle, shoulder, step, turn):
        if self.hold["isTwoHanded"]:
            distance = self.grip["supportDistance"] * self.definition["weaponScale"] / self.definition["bodyScale"]
            return hand[0] + math.cos(angle) * distance, hand[1] + math.sin(angle) * distance
        if self.shield:
            return shoulder[0] + turn.side * (20 + step.swing * 3) + turn.front * 2, shoulder[1] + 28 + turn.front * 4
        reach = step.swing * SWAY * 1.6
        return shoulder[0] + turn.side * (reach - 2) + turn.front * 5, shoulder[1] + ARM_LENGTH * 0.94 + turn.front * reach * 0.3

    def _draw_arm(self, canvas, shoulder, elbow, hand, angle, upper_cell, shield, turn):
        if shield and turn.is_away:
            self._draw_shield(canvas, hand, turn)
        self._draw_limb(canvas, upper_cell, shoulder, elbow)
        self._draw_limb(canvas, 2, elbow, hand)
        if upper_cell == 0 and self.weapon:
            self._draw_weapon(canvas, hand, angle)
        fist = translate(*hand) @ turn_matrix(angle) @ translate(-CELL / 2, -CELL / 2)
        self._draw(canvas, self._cell(3), fist)
        if shield and not turn.is_away:
            self._draw_shield(canvas, hand, turn)

    def _draw_limb(self, canvas, cell, start, end):
        angle = math.atan2(end[1] - start[1], end[0] - start[0]) - math.pi / 2
        self._draw(canvas, self._cell(cell), translate(*start) @ turn_matrix(angle) @ translate(-PIVOT[0], -PIVOT[1]))

    def _draw_weapon(self, canvas, hand, angle):
        size = self.definition["weaponScale"] / self.definition["bodyScale"]
        flip = -1 if self.grip["artAngle"] and math.cos(angle) >= 0 else 1
        matrix = translate(*hand) @ turn_matrix(angle) @ scale(size, size * flip) @ turn_matrix(-math.radians(self.grip["artAngle"]))
        self._draw(canvas, self.weapon, matrix @ translate(-self.grip["x"], -self.grip["y"]))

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
