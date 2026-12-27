import math
from pathlib import Path

import cairocffi as cairo

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
OUTPUT_DIRECTORY = PROJECT_DIRECTORY / "assets" / "mechanics"

UNIT = 4
WIDTH, HEIGHT = 22, 38
OUTLINE = (0.05, 0.04, 0.07)
IRON = (0.24, 0.22, 0.29)
IRON_LIGHT = (0.47, 0.44, 0.55)
IRON_DARK = (0.13, 0.12, 0.17)
HOLLOW = (0.08, 0.07, 0.11)
BRASS = (0.78, 0.56, 0.27)
BRASS_LIGHT = (0.97, 0.82, 0.5)
BRASS_DARK = (0.46, 0.29, 0.14)
EMBER = (0.95, 0.45, 0.15)

TORN_EDGE = (
    (0, 9), (3, 7), (5, 13), (7.5, 15), (9.6, 21), (12, 19), (14.4, 14.5), (17, 12), (18.6, 6.6), (22, 9))

LOCK_COLORS = {
    "strongbox_common": (0.88, 0.88, 0.94),
    "strongbox_magic": (0.3, 0.55, 0.98),
    "strongbox_rare": (0.98, 0.82, 0.22),
    "strongbox_profane": (0.9, 0.16, 0.2),
}


def panel(context, left, top, width, height, dark, middle, light, outline=0.7):
    context.rectangle(left - outline, top - outline, width + outline * 2, height + outline * 2)
    context.set_source_rgb(*OUTLINE)
    context.fill()
    shading = cairo.LinearGradient(left, top, left + width, top + height)
    shading.add_color_stop_rgb(0, *light)
    shading.add_color_stop_rgb(0.35, *middle)
    shading.add_color_stop_rgb(1, *dark)
    context.rectangle(left, top, width, height)
    context.set_source(shading)
    context.fill()


def iron(context, left, top, width, height, outline=0.7):
    panel(context, left, top, width, height, IRON_DARK, IRON, IRON_LIGHT, outline)


def brass(context, left, top, width, height):
    panel(context, left, top, width, height, BRASS_DARK, BRASS, BRASS_LIGHT, 0.45)


def rivet(context, x, y):
    for radius, color, offset in ((0.62, OUTLINE, 0), (0.42, BRASS, 0), (0.17, BRASS_LIGHT, -0.12)):
        context.arc(x + offset, y + offset, radius, 0, math.tau)
        context.set_source_rgb(*color)
        context.fill()


def lattice(context, left, top, width, height):
    context.save()
    context.rectangle(left, top, width, height)
    context.set_source_rgb(*HOLLOW)
    context.fill_preserve()
    context.clip()
    for line_width, color, shift in ((0.95, OUTLINE, 0.18), (0.6, IRON, 0), (0.18, IRON_LIGHT, -0.14)):
        context.set_line_width(line_width)
        context.set_source_rgb(*color)
        for start in range(-12, 24, 3):
            for direction in (1, -1):
                middle = left + width / 2
                context.move_to(middle + direction * (start - height / 2 * 0.75) + shift, top + shift)
                context.line_to(middle + direction * (start + height / 2 * 0.75) + shift, top + height + shift)
        context.stroke()
    context.restore()


def lock(context, color):
    dark = tuple(channel * 0.45 for channel in color)
    light = tuple(channel + (1 - channel) * 0.55 for channel in color)
    context.arc(11, 17.4, 1.8, math.pi, math.tau)
    for line_width, shackle_color in ((1.7, OUTLINE), (0.8, IRON_LIGHT)):
        context.set_line_width(line_width)
        context.set_source_rgb(*shackle_color)
        context.stroke_preserve()
    context.new_path()
    panel(context, 8.4, 17.4, 5.2, 4.8, dark, color, light)
    context.set_source_rgb(*OUTLINE)
    context.arc(11, 19.3, 0.75, 0, math.tau)
    context.fill()
    context.rectangle(10.65, 19.4, 0.7, 1.7)
    context.fill()


def ground_shadow(context):
    context.save()
    context.translate(WIDTH / 2, HEIGHT - 1.4)
    context.scale(1, 0.13)
    context.arc(0, 0, WIDTH / 2, 0, math.tau)
    context.restore()
    context.set_source_rgba(0, 0, 0, 0.35)
    context.fill()


def cabinet(context):
    ground_shadow(context)
    iron(context, 2.2, 4.4, 17.6, 29.6)
    for left in (3.6, 11.5):
        lattice(context, left, 6.4, 6.9, 26)
        context.rectangle(left, 6.4, 6.9, 26)
        context.set_line_width(0.5)
        context.set_source_rgb(*OUTLINE)
        context.stroke()
    for left in (3.4, 14.9):
        for top in (8.4, 28.2):
            brass(context, left, top, 3.7, 1.5)
            rivet(context, left + 0.9, top + 0.75)
            rivet(context, left + 2.8, top + 0.75)


def closed(context, color):
    cabinet(context)
    iron(context, 1, 1.2, 20, 3.6)
    iron(context, 1, 33, 20, 3.4)
    for x in (2.4, 19.6):
        rivet(context, x, 3)
        rivet(context, x, 34.7)
    for top in (12, 19, 26):
        iron(context, 2.6, top, 16.8, 1.7, 0.5)
        for x in (3.7, 18.3):
            rivet(context, x, top + 0.85)
    lock(context, color)


def broken(context):
    for point in TORN_EDGE:
        context.line_to(*point)
    context.line_to(WIDTH, HEIGHT)
    context.line_to(0, HEIGHT)
    context.close_path()
    context.save()
    context.clip()
    cabinet(context)
    iron(context, 1, 33, 20, 3.4)
    iron(context, 2.6, 26, 16.8, 1.7, 0.5)
    for point in TORN_EDGE:
        context.line_to(*point)
    context.set_line_width(1.5)
    context.set_source_rgb(*OUTLINE)
    context.stroke()
    context.restore()
    for x, y in ((8.2, 24.4), (11.4, 23), (13.6, 25.2)):
        for radius, alpha in ((1.3, 0.25), (0.5, 1)):
            context.arc(x, y, radius, 0, math.tau)
            context.set_source_rgba(*EMBER, alpha)
            context.fill()
    context.save()
    context.translate(3.4, 34.4)
    context.rotate(-0.3)
    iron(context, 0, 0, 6.5, 1.5, 0.5)
    context.restore()


def render(name, draw):
    surface = cairo.ImageSurface(cairo.FORMAT_ARGB32, WIDTH * UNIT, HEIGHT * UNIT)
    context = cairo.Context(surface)
    context.scale(UNIT, UNIT)
    context.set_line_join(cairo.LINE_JOIN_ROUND)
    draw(context)
    surface.write_to_png(str(OUTPUT_DIRECTORY / f"{name}.png"))


def main():
    for name, color in LOCK_COLORS.items():
        render(name, lambda context, color=color: closed(context, color))
    render("strongbox_broken", broken)


if __name__ == "__main__":
    main()
