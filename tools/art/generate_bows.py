import math
from pathlib import Path

import cairocffi as cairo

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
ICON_DIRECTORY = PROJECT_DIRECTORY / "assets" / "items"
WEAPON_DIRECTORY = PROJECT_DIRECTORY / "assets" / "skins" / "ranger_weapons"

CANVAS_SIZE = 128
OUTLINE = (0.12, 0.07, 0.06)
STRING_COLOR = (0.93, 0.9, 0.82)
STRING_X = 45

BOWS = {
    "bow_short": {"half_height": 44, "depth": 34, "curl": 4, "width": 9,
                  "wood": (0.56, 0.37, 0.24), "grip": (0.33, 0.22, 0.17), "metal": (0.62, 0.64, 0.68), "gem": None},
    "bow_hunting": {"half_height": 48, "depth": 38, "curl": 9, "width": 10,
                    "wood": (0.72, 0.42, 0.2), "grip": (0.3, 0.42, 0.24), "metal": (0.8, 0.66, 0.36), "gem": None},
    "bow_long": {"half_height": 56, "depth": 36, "curl": 6, "width": 10,
                 "wood": (0.82, 0.5, 0.22), "grip": (0.5, 0.16, 0.14), "metal": (0.94, 0.76, 0.36), "gem": (0.35, 0.72, 0.95)},
    "bow_venom": {"half_height": 52, "depth": 38, "curl": 12, "width": 11,
                  "wood": (0.3, 0.55, 0.22), "grip": (0.24, 0.16, 0.3), "metal": (0.55, 0.42, 0.7), "gem": (0.62, 0.98, 0.3)},
}


def lighten(color, amount):
    return tuple(channel + (1 - channel) * amount for channel in color)


def darken(color, amount):
    return tuple(channel * (1 - amount) for channel in color)


def limb_points(bow, direction):
    points = []
    for step in range(41):
        progress = step / 40
        height = progress * bow["half_height"]
        reach = bow["depth"] * math.cos(progress * math.pi / 2) ** 0.75
        curl = bow["curl"] * max(0, (progress - 0.72) / 0.28) ** 1.6
        points.append((STRING_X + reach - curl, CANVAS_SIZE / 2 + direction * height))
    return points


def trace_limb(context, bow, direction, padding):
    points = limb_points(bow, direction)
    left, right = [], []
    for index, (x, y) in enumerate(points):
        before, after = points[max(0, index - 1)], points[min(len(points) - 1, index + 1)]
        length = math.hypot(after[0] - before[0], after[1] - before[1])
        normal = (-(after[1] - before[1]) / length, (after[0] - before[0]) / length)
        half_width = bow["width"] / 2 * (1 - 0.6 * (index / 40) ** 1.4) + padding
        left.append((x + normal[0] * half_width, y + normal[1] * half_width))
        right.append((x - normal[0] * half_width, y - normal[1] * half_width))
    context.new_path()
    for point in left + right[::-1]:
        context.line_to(*point)
    context.close_path()


def stroke_curve(context, points, offset, width, color):
    context.new_path()
    for x, y in points:
        context.line_to(x + offset, y)
    context.set_line_width(width)
    context.set_source_rgb(*color)
    context.stroke()


def draw_limb(context, bow, direction):
    trace_limb(context, bow, direction, 2.4)
    context.set_source_rgb(*OUTLINE)
    context.fill()
    trace_limb(context, bow, direction, 0)
    shading = cairo.LinearGradient(STRING_X, 0, STRING_X + bow["depth"] + 6, 0)
    shading.add_color_stop_rgb(0, *darken(bow["wood"], 0.25))
    shading.add_color_stop_rgb(0.75, *bow["wood"])
    shading.add_color_stop_rgb(1, *lighten(bow["wood"], 0.3))
    context.set_source(shading)
    context.fill_preserve()
    context.save()
    context.clip()
    points = limb_points(bow, direction)
    stroke_curve(context, points, bow["width"] * 0.24, 1.6, lighten(bow["wood"], 0.5))
    stroke_curve(context, points, -bow["width"] * 0.32, 2.4, darken(bow["wood"], 0.45))
    context.restore()


def draw_band(context, bow, direction, progress):
    x, y = limb_points(bow, direction)[round(progress * 40)]
    draw_box(context, x, y, bow["width"] + 3, 5, bow["metal"], direction * -progress * 0.9)


def draw_box(context, x, y, width, height, color, angle=0.0):
    context.save()
    context.translate(x, y)
    context.rotate(angle)
    context.rectangle(-width / 2 - 1.8, -height / 2 - 1.8, width + 3.6, height + 3.6)
    context.set_source_rgb(*OUTLINE)
    context.fill()
    shading = cairo.LinearGradient(-width / 2, 0, width / 2, 0)
    shading.add_color_stop_rgb(0, *darken(color, 0.35))
    shading.add_color_stop_rgb(0.65, *lighten(color, 0.3))
    shading.add_color_stop_rgb(1, *color)
    context.rectangle(-width / 2, -height / 2, width, height)
    context.set_source(shading)
    context.fill()
    context.restore()


def draw_string(context, bow):
    tips = [limb_points(bow, direction)[-1] for direction in (-1, 1)]
    for width, color in ((4.4, OUTLINE), (1.8, STRING_COLOR)):
        context.move_to(*tips[0])
        context.line_to(*tips[1])
        context.set_line_width(width)
        context.set_source_rgb(*color)
        context.stroke()


def draw_grip(context, bow):
    x = STRING_X + bow["depth"]
    middle = CANVAS_SIZE / 2
    draw_box(context, x, middle, bow["width"] + 1, 22, bow["grip"])
    context.set_line_width(1.4)
    context.set_source_rgb(*darken(bow["grip"], 0.5))
    for offset in (-6, -1, 4, 9):
        context.move_to(x - bow["width"] / 2, middle + offset)
        context.line_to(x + bow["width"] / 2, middle + offset - 4)
        context.stroke()
    for offset in (-13, 13):
        draw_box(context, x, middle + offset, bow["width"] + 4, 4, bow["metal"])


def draw_gem(context, bow):
    if bow["gem"] is None:
        return
    x, y = STRING_X + bow["depth"], CANVAS_SIZE / 2
    for radius, color in ((6.6, OUTLINE), (4.6, bow["gem"])):
        context.arc(x, y, radius, 0, math.tau)
        context.set_source_rgb(*color)
        context.fill()
    context.arc(x - 1.5, y - 1.5, 1.5, 0, math.tau)
    context.set_source_rgb(1, 1, 1)
    context.fill()


def render(bow):
    surface = cairo.ImageSurface(cairo.FORMAT_ARGB32, CANVAS_SIZE, CANVAS_SIZE)
    context = cairo.Context(surface)
    context.set_line_cap(cairo.LINE_CAP_ROUND)
    context.set_line_join(cairo.LINE_JOIN_ROUND)
    draw_string(context, bow)
    for direction in (-1, 1):
        draw_limb(context, bow, direction)
        draw_band(context, bow, direction, 0.55)
        draw_band(context, bow, direction, 0.93)
    draw_grip(context, bow)
    draw_gem(context, bow)
    return surface


def main():
    for name, bow in BOWS.items():
        surface = render(bow)
        for directory in (ICON_DIRECTORY, WEAPON_DIRECTORY):
            surface.write_to_png(str(directory / f"{name}.png"))


if __name__ == "__main__":
    main()
