import math
import re

import cairocffi as cairo

FRAME_SIZE = 256
OUTLINE = (0.11, 0.06, 0.07)
OUTLINE_WIDTH = 4.6
HEADROOM_SCALE = 0.95
GROUND_CENTER = (128, 252)
WARM_LIGHT = (1.0, 0.95, 0.82)
VIOLET_SHADOW = (0.10, 0.05, 0.20)
PATH_TOKEN = re.compile(r"[MLCQZ]|-?\d+(?:\.\d+)?")
COORDINATES_PER_COMMAND = {"M": 2, "L": 2, "C": 6, "Q": 4, "Z": 0}


def rgb(hex_color):
    return tuple(int(hex_color[index:index + 2], 16) / 255 for index in (0, 2, 4))


def mix(color, target, amount):
    return tuple(channel + (goal - channel) * amount for channel, goal in zip(color, target))


def lighter(color, amount=0.25):
    return mix(color, WARM_LIGHT, amount)


def darker(color, amount=0.35):
    return mix(color, VIOLET_SHADOW, amount)


def mirror(axis_x=128):
    return lambda x, y: (2 * axis_x - x, y)


def shift(offset_x, offset_y):
    return lambda x, y: (x + offset_x, y + offset_y)


def sway(top, bottom, amount):
    def bend(x, y):
        ratio = max(0.0, min(1.0, (y - top) / (bottom - top)))
        return x + amount * ratio * ratio, y

    return bend


def chain(*warps):
    def apply(x, y):
        for warp in warps:
            x, y = warp(x, y)
        return x, y

    return apply


def ellipse_path(center_x, center_y, radius_x, radius_y):
    curve_x, curve_y = radius_x * 0.5523, radius_y * 0.5523
    left, right = center_x - radius_x, center_x + radius_x
    top, bottom = center_y - radius_y, center_y + radius_y
    return (
        f"M {left:.2f} {center_y:.2f} "
        f"C {left:.2f} {center_y - curve_y:.2f} {center_x - curve_x:.2f} {top:.2f} {center_x:.2f} {top:.2f} "
        f"C {center_x + curve_x:.2f} {top:.2f} {right:.2f} {center_y - curve_y:.2f} {right:.2f} {center_y:.2f} "
        f"C {right:.2f} {center_y + curve_y:.2f} {center_x + curve_x:.2f} {bottom:.2f} {center_x:.2f} {bottom:.2f} "
        f"C {center_x - curve_x:.2f} {bottom:.2f} {left:.2f} {center_y + curve_y:.2f} {left:.2f} {center_y:.2f} Z")


def star_path(center_x, center_y, radius, points=4, inner_ratio=0.36):
    corners = []
    for corner in range(points * 2):
        distance = radius if corner % 2 == 0 else radius * inner_ratio
        angle = -math.pi / 2 + corner * math.pi / points
        corners.append(f"{center_x + math.cos(angle) * distance:.2f} {center_y + math.sin(angle) * distance:.2f}")
    return "M " + " L ".join(corners) + " Z"


class Brush:
    def __init__(self):
        self.surface = cairo.ImageSurface(cairo.FORMAT_ARGB32, FRAME_SIZE, FRAME_SIZE)
        self.context = cairo.Context(self.surface)
        self.context.set_line_join(cairo.LINE_JOIN_ROUND)
        self.context.set_line_cap(cairo.LINE_CAP_ROUND)
        self.context.translate(*GROUND_CENTER)
        self.context.scale(HEADROOM_SCALE, HEADROOM_SCALE)
        self.context.translate(-GROUND_CENTER[0], -GROUND_CENTER[1])

    def trace(self, path, warp=None):
        tokens = PATH_TOKEN.findall(path)
        position = 0
        current = (0.0, 0.0)
        while position < len(tokens):
            command = tokens[position]
            count = COORDINATES_PER_COMMAND[command]
            numbers = [float(token) for token in tokens[position + 1:position + 1 + count]]
            position += 1 + count
            points = [self.place(numbers[index], numbers[index + 1], warp) for index in range(0, count, 2)]
            current = self.append(command, points, current)

    def place(self, x, y, warp):
        return warp(x, y) if warp is not None else (x, y)

    def append(self, command, points, current):
        if command == "Z":
            self.context.close_path()
            return current
        if command == "M":
            self.context.move_to(*points[0])
        elif command == "L":
            self.context.line_to(*points[0])
        elif command == "C":
            self.context.curve_to(*points[0], *points[1], *points[2])
        else:
            control, end = points
            first = tuple(start + (middle - start) * 2 / 3 for start, middle in zip(current, control))
            second = tuple(finish + (middle - finish) * 2 / 3 for finish, middle in zip(end, control))
            self.context.curve_to(*first, *second, *end)
        return points[-1]

    def volume(self, path, color, warp=None, outline=OUTLINE_WIDTH, gloss=0.22, depth=0.3, details=None):
        self.context.new_path()
        self.trace(path, warp)
        left, top, right, bottom = self.context.fill_extents()
        gradient = cairo.LinearGradient(left, top, left + (right - left) * 0.75, bottom)
        gradient.add_color_stop_rgb(0, *lighter(color, gloss))
        gradient.add_color_stop_rgb(0.42, *color)
        gradient.add_color_stop_rgb(1, *darker(color, depth))
        self.context.save()
        self.context.clip()
        self.context.set_source(gradient)
        self.context.paint()
        reach = min(9.0, min(right - left, bottom - top) * 0.16)
        self.crescent(path, warp, -reach, -reach * 0.8, VIOLET_SHADOW, depth * 0.75)
        self.crescent(path, warp, reach * 0.65, reach * 0.65, WARM_LIGHT, gloss * 0.8)
        if details is not None:
            details()
        self.context.restore()
        if outline <= 0:
            return
        self.context.new_path()
        self.trace(path, warp)
        self.context.set_source_rgb(*OUTLINE)
        self.context.set_line_width(outline)
        self.context.stroke()

    def crescent(self, path, warp, offset_x, offset_y, color, opacity):
        self.context.save()
        self.context.new_path()
        self.context.set_fill_rule(cairo.FILL_RULE_EVEN_ODD)
        self.context.rectangle(-FRAME_SIZE, -FRAME_SIZE, FRAME_SIZE * 3, FRAME_SIZE * 3)
        self.context.translate(offset_x, offset_y)
        self.trace(path, warp)
        self.context.set_source_rgba(*color, opacity)
        self.context.fill()
        self.context.restore()

    def flat(self, path, color, warp=None, opacity=1.0):
        self.context.new_path()
        self.trace(path, warp)
        self.context.set_source_rgba(*color, opacity)
        self.context.fill()

    def line(self, path, color, width, warp=None, opacity=1.0):
        self.context.new_path()
        self.trace(path, warp)
        self.context.set_source_rgba(*color, opacity)
        self.context.set_line_width(width)
        self.context.stroke()

    def ribbon(self, path, color, width, warp=None, outline=3.4):
        self.line(path, OUTLINE, width + outline * 2, warp)
        self.line(path, color, width, warp)
        self.line(path, lighter(color, 0.35), width * 0.3, chain(warp, shift(-width * 0.16, -width * 0.16))
                  if warp is not None else shift(-width * 0.16, -width * 0.16), 0.8)

    def glow(self, center_x, center_y, radius, color, opacity=0.8):
        gradient = cairo.RadialGradient(center_x, center_y, 0, center_x, center_y, radius)
        gradient.add_color_stop_rgba(0, *color, opacity)
        gradient.add_color_stop_rgba(1, *color, 0)
        self.context.new_path()
        self.context.arc(center_x, center_y, radius, 0, math.tau)
        self.context.set_source(gradient)
        self.context.fill()
