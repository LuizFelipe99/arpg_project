import json
import math
from pathlib import Path

from PIL import Image, ImageDraw

PROJECT_DIRECTORY = Path(__file__).resolve().parents[3]
WEAPON_DIRECTORY = PROJECT_DIRECTORY / "assets" / "skins" / "ranger_weapons"
SIZE = 128
SCALE = 8
STRING_X = 56
STEPS = 40
OUTLINE = (31, 18, 15)

BOWS = {
    "bow_short": {"half_height": 36, "depth": 11, "curl": 2, "width": 9,
                  "wood": (143, 94, 61), "grip": (84, 56, 43), "metal": (158, 163, 173), "gem": None},
    "bow_hunting": {"half_height": 39, "depth": 13, "curl": 4, "width": 10,
                    "wood": (184, 107, 51), "grip": (77, 107, 61), "metal": (204, 168, 92), "gem": None},
    "bow_long": {"half_height": 44, "depth": 13, "curl": 3, "width": 10,
                 "wood": (209, 128, 56), "grip": (128, 41, 36), "metal": (240, 194, 92), "gem": (89, 184, 242)},
    "bow_venom": {"half_height": 41, "depth": 13, "curl": 5, "width": 11,
                  "wood": (77, 140, 56), "grip": (61, 41, 77), "metal": (140, 107, 179), "gem": (158, 250, 77)},
}


def lighten(color, amount):
    return tuple(round(channel + (255 - channel) * amount) for channel in color)


def darken(color, amount):
    return tuple(round(channel * (1 - amount)) for channel in color)


def limb_points(bow, direction):
    points = []
    for step in range(STEPS + 1):
        progress = step / STEPS
        reach = bow["depth"] * math.cos(progress * math.pi / 2) ** 0.85
        curl = bow["curl"] * max(0, (progress - 0.72) / 0.28) ** 1.6
        if bow.get("is_edge_on"):
            reach, curl = bow["depth"], 0
        points.append((STRING_X + reach - curl, SIZE / 2 + direction * progress * bow["half_height"]))
    return points


def limb_normal(points, index):
    before, after = points[max(0, index - 1)], points[min(len(points) - 1, index + 1)]
    length = math.hypot(after[0] - before[0], after[1] - before[1])
    return -(after[1] - before[1]) / length, (after[0] - before[0]) / length


def limb_outline(bow, direction, padding, inner=-1.0, outer=1.0):
    points = limb_points(bow, direction)
    edges = ([], [])
    for index, (x, y) in enumerate(points):
        normal = limb_normal(points, index)
        half_width = bow["width"] / 2 * (1 - 0.6 * (index / STEPS) ** 1.4)
        for edge, side in zip(edges, (inner * direction, outer * direction)):
            distance = -side * half_width + (-padding if side > 0 else padding)
            edge.append((x + normal[0] * distance, y + normal[1] * distance))
    return edges[0] + edges[1][::-1]


def fill(canvas, points, color):
    canvas.polygon([(x * SCALE, y * SCALE) for x, y in points], fill=color)


def draw_box(canvas, center, width, height, color, angle=0.0):
    cosine, sine = math.cos(angle), math.sin(angle)
    layers = (
        (-width / 2 - 1.8, width / 2 + 1.8, height / 2 + 1.8, OUTLINE),
        (-width / 2, width / 2, height / 2, color),
        (-width / 2, -width / 4, height / 2, darken(color, 0.28)),
        (width / 8, width / 3, height / 2, lighten(color, 0.3)))
    for left, right, half, shade in layers:
        corners = ((left, -half), (right, -half), (right, half), (left, half))
        fill(canvas, [(center[0] + x * cosine - y * sine, center[1] + x * sine + y * cosine) for x, y in corners], shade)


def draw_limb(canvas, bow, direction):
    wood = bow["wood"]
    fill(canvas, limb_outline(bow, direction, 2.4), OUTLINE)
    fill(canvas, limb_outline(bow, direction, 0), wood)
    fill(canvas, limb_outline(bow, direction, 0, -1, -0.4), darken(wood, 0.35))
    fill(canvas, limb_outline(bow, direction, 0, 0.3, 0.7), lighten(wood, 0.35))
    points = limb_points(bow, direction)
    for progress in (0.55, 0.93):
        index = round(progress * STEPS)
        normal = limb_normal(points, index)
        angle = math.atan2(normal[1], normal[0])
        draw_box(canvas, points[index], bow["width"] + 2 - 3 * progress, 4.5, bow["metal"], angle + (math.pi if normal[0] < 0 else 0))


def draw_grip(canvas, bow):
    x, middle = STRING_X + bow["depth"], SIZE / 2
    draw_box(canvas, (x, middle), bow["width"] + 1, 22, bow["grip"])
    for offset in (-13, 13):
        draw_box(canvas, (x, middle + offset), bow["width"] + 4, 4, bow["metal"])


def draw_gem(canvas, bow):
    if bow["gem"] is None:
        return
    x, y = STRING_X + bow["depth"], SIZE / 2 - 13
    for radius, color, shift in ((5.6, OUTLINE, 0), (3.8, bow["gem"], 0), (1.2, (255, 255, 255), -1.3)):
        box = [(center + shift + side * radius) * SCALE for side in (-1, 1) for center in (x, y)]
        canvas.ellipse(box, fill=color)


def render(bow):
    image = Image.new("RGBA", (SIZE * SCALE, SIZE * SCALE))
    canvas = ImageDraw.Draw(image)
    for direction in (-1, 1):
        draw_limb(canvas, bow, direction)
    draw_grip(canvas, bow)
    draw_gem(canvas, bow)
    return image.convert("RGBa").resize((SIZE, SIZE), Image.Resampling.LANCZOS).convert("RGBA")


def describe(name, bow):
    return {
        "weapon": name, "holdId": "Bow", "x": STRING_X + bow["depth"], "y": SIZE // 2, "artAngle": 0,
        "supportDistance": 0, "tipDistance": 8,
        "string": {"x": STRING_X - bow["curl"], "middle": SIZE // 2, "halfHeight": bow["half_height"] - 1}}


def main():
    for name, bow in BOWS.items():
        render(bow).save(WEAPON_DIRECTORY / f"{name}.png")
        render(bow | {"is_edge_on": True}).save(WEAPON_DIRECTORY / f"{name}_front.png")
        print(json.dumps(describe(name, bow)))


if __name__ == "__main__":
    main()
