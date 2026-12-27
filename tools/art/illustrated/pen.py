import math
import random
from contextlib import contextmanager
from dataclasses import dataclass

import cairocffi as cairo
import numpy as np
from PIL import Image

UNIT = 4
INK = (0.1, 0.07, 0.08)
WHITE = (1.0, 1.0, 1.0)


def mix(first, second, amount):
    return tuple(one + (other - one) * amount for one, other in zip(first, second))


def rgb(code):
    return tuple(int(code[index:index + 2], 16) / 255 for index in (0, 2, 4))


@dataclass(frozen=True)
class Ramp:
    dark: tuple
    base: tuple
    light: tuple

    @property
    def ink(self):
        return mix(mix(self.dark, INK, 0.62), INK, 0.1)

    def toward(self, color, amount):
        return Ramp(mix(self.dark, color, amount), mix(self.base, color, amount), mix(self.light, color, amount))


def ramp(code, contrast=1.0):
    base = rgb(code)
    return Ramp(mix(base, (0.08, 0.04, 0.14), 0.42 * contrast), base, mix(base, (1, 0.97, 0.86), 0.38 * contrast))


def sample_ramp(pixels, area=(0, 0, 1, 1), percentiles=(26, 58, 90)):
    height, width = pixels.shape[:2]
    region = pixels[int(area[1] * height):math.ceil(area[3] * height), int(area[0] * width):math.ceil(area[2] * width)]
    colors = region[region[..., 3] > 200][:, :3].astype(float) / 255
    brightness = colors @ np.array([0.3, 0.59, 0.11])
    visible = colors[brightness > np.percentile(brightness, 14)]
    order = visible[np.argsort(visible @ np.array([0.3, 0.59, 0.11]))]
    tones = []
    for percentile in percentiles:
        middle = int(len(order) * percentile / 100)
        reach = max(1, len(order) // 12)
        tones.append(tuple(order[max(0, middle - reach):middle + reach].mean(0)))
    return Ramp(*tones)


class Pen:
    def __init__(self, width, height, seed="", unit=UNIT):
        self.width, self.height = width, height
        self.random = random.Random(seed)
        self.surface = cairo.ImageSurface(cairo.FORMAT_ARGB32, round(width * unit), round(height * unit))
        self.context = cairo.Context(self.surface)
        self.context.scale(unit, unit)
        self.context.set_line_cap(cairo.LINE_CAP_ROUND)
        self.context.set_line_join(cairo.LINE_JOIN_ROUND)

    def to_image(self):
        self.surface.flush()
        pixels = np.frombuffer(self.surface.get_data(), np.uint8).reshape(
            self.surface.get_height(), self.surface.get_width(), 4).astype(np.float32)
        alpha = pixels[..., 3:]
        colors = np.where(alpha > 0, pixels[..., 2::-1] * 255 / np.maximum(alpha, 1), 0)
        return Image.fromarray(np.dstack([colors.clip(0, 255), alpha]).round().astype(np.uint8), "RGBA")

    @contextmanager
    def moved(self, x=0.0, y=0.0, angle=0.0, scale_x=1.0, scale_y=1.0):
        self.context.save()
        self.context.translate(x, y)
        self.context.rotate(angle)
        self.context.scale(scale_x, scale_y)
        yield
        self.context.restore()

    @contextmanager
    def inside(self, path):
        self.context.save()
        self.context.new_path()
        path()
        self.context.clip()
        yield
        self.context.restore()

    def shadow(self, x, y, radius_x, radius_y, alpha=0.32):
        with self.moved(x, y, 0, radius_x, radius_y):
            shade = cairo.RadialGradient(0, 0, 0.55, 0, 0, 1)
            shade.add_color_stop_rgba(0, 0.02, 0.02, 0.06, alpha)
            shade.add_color_stop_rgba(1, 0.02, 0.02, 0.06, 0)
            self.context.set_source(shade)
            self.context.new_path()
            self.context.arc(0, 0, 1, 0, math.tau)
            self.context.fill()

    def fill(self, path, color, alpha=1.0):
        self.context.new_path()
        path()
        self.context.set_source_rgba(*color, alpha)
        self.context.fill()

    def stroke(self, path, color, width, alpha=1.0):
        self.context.new_path()
        path()
        self.context.set_line_width(width)
        self.context.set_source_rgba(*color, alpha)
        self.context.stroke()

    def paint(self, path, tones, ink=None, outline=1.1, light_from=(-0.6, -0.8)):
        self.context.new_path()
        path()
        left, top, right, bottom = self.context.path_extents()
        if outline > 0:
            self.context.set_line_width(outline * 2)
            self.context.set_source_rgb(*(ink or tones.ink))
            self.context.stroke_preserve()
        middle_x, middle_y = (left + right) / 2, (top + bottom) / 2
        reach_x, reach_y = (right - left) / 2 * light_from[0], (bottom - top) / 2 * light_from[1]
        shading = cairo.LinearGradient(middle_x + reach_x, middle_y + reach_y, middle_x - reach_x, middle_y - reach_y)
        shading.add_color_stop_rgb(0, *tones.light)
        shading.add_color_stop_rgb(0.42, *tones.base)
        shading.add_color_stop_rgb(1, *tones.dark)
        self.context.set_source(shading)
        self.context.fill()

    def glow(self, x, y, radius, color, alpha=0.6):
        light = cairo.RadialGradient(x, y, 0, x, y, radius)
        light.add_color_stop_rgba(0, *color, alpha)
        light.add_color_stop_rgba(1, *color, 0)
        self.context.set_source(light)
        self.context.new_path()
        self.context.arc(x, y, radius, 0, math.tau)
        self.context.fill()

    def polygon(self, *points):
        def path():
            self.context.move_to(*points[0])
            for point in points[1:]:
                self.context.line_to(*point)
            self.context.close_path()
        return path

    def line(self, *points):
        def path():
            self.context.move_to(*points[0])
            for point in points[1:]:
                self.context.line_to(*point)
        return path

    def curve(self, *points):
        def path():
            self.context.move_to(*points[0])
            for index in range(len(points) - 1):
                before = points[max(0, index - 1)]
                start, end = points[index], points[index + 1]
                after = points[min(len(points) - 1, index + 2)]
                self.context.curve_to(
                    start[0] + (end[0] - before[0]) / 6, start[1] + (end[1] - before[1]) / 6,
                    end[0] - (after[0] - start[0]) / 6, end[1] - (after[1] - start[1]) / 6, *end)
        return path

    def blob(self, *points):
        def path():
            count = len(points)
            self.context.move_to(*points[0])
            for index in range(count):
                before, start = points[index - 1], points[index]
                end, after = points[(index + 1) % count], points[(index + 2) % count]
                self.context.curve_to(
                    start[0] + (end[0] - before[0]) / 6, start[1] + (end[1] - before[1]) / 6,
                    end[0] - (after[0] - start[0]) / 6, end[1] - (after[1] - start[1]) / 6, *end)
            self.context.close_path()
        return path

    def soft_polygon(self, radius, *points):
        def path():
            count = len(points)
            for index in range(count):
                before, corner, after = points[index - 1], points[index], points[(index + 1) % count]
                entry = self.toward(corner, before, radius)
                leave = self.toward(corner, after, radius)
                (self.context.line_to if index else self.context.move_to)(*entry)
                self.context.curve_to(*mix(entry, corner, 0.6), *mix(leave, corner, 0.6), *leave)
            self.context.close_path()
        return path

    @staticmethod
    def toward(start, end, distance):
        length = math.dist(start, end)
        return mix(start, end, min(0.5, distance / length)) if length else start

    def box(self, left, top, width, height, radius=1.0):
        return self.soft_polygon(
            radius, (left, top), (left + width, top), (left + width, top + height), (left, top + height))

    def blob_tile(self, left, top, width, height):
        def path():
            self.context.move_to(left, top)
            self.context.line_to(left + width, top)
            self.context.line_to(left + width, top + height * 0.55)
            self.context.curve_to(left + width, top + height, left, top + height, left, top + height * 0.55)
            self.context.close_path()
        return path

    def blob_arch(self, left, top, width, height):
        def path():
            self.context.move_to(left, top + height)
            self.context.line_to(left, top + width * 0.42)
            self.context.curve_to(left, top - width * 0.13, left + width, top - width * 0.13, left + width, top + width * 0.42)
            self.context.line_to(left + width, top + height)
            self.context.close_path()
        return path

    def scallop(self, left, top, width, height):
        def path():
            self.context.move_to(left, top)
            self.context.curve_to(left, top + height * 1.3, left + width, top + height * 1.3, left + width, top)
            self.context.close_path()
        return path

    def ellipse(self, x, y, radius_x, radius_y):
        def path():
            self.context.save()
            self.context.translate(x, y)
            self.context.scale(radius_x, radius_y)
            self.context.new_sub_path()
            self.context.arc(0, 0, 1, 0, math.tau)
            self.context.close_path()
            self.context.restore()
        return path

    def limb(self, points, start_width, end_width, tones, outline=1.0):
        self.limb_outline(points, start_width, end_width, tones, outline)
        self.limb_body(points, start_width, end_width, tones)

    def limb_outline(self, points, start_width, end_width, tones, outline=1.0):
        self.tapered(points, start_width + outline * 2, end_width + outline * 2, tones.ink)

    def limb_body(self, points, start_width, end_width, tones):
        self.tapered(points, start_width, end_width, tones.base)
        self.tapered(points, start_width * 0.42, end_width * 0.42, tones.dark, start_width * 0.26, end_width * 0.26)
        self.tapered(points, start_width * 0.24, end_width * 0.24, tones.light, start_width * -0.26, end_width * -0.26)

    def tapered(self, points, start_width, end_width, color, start_shift=0.0, end_shift=0.0):
        steps = self.trace(points)
        count = len(steps) - 1
        for index in range(count):
            progress = index / count
            shift = start_shift + (end_shift - start_shift) * progress
            width = max(0.2, start_width + (end_width - start_width) * progress)
            start, end = steps[index], steps[index + 1]
            self.stroke(self.line((start[0] + shift, start[1]), (end[0] + shift, end[1])), color, width)

    @staticmethod
    def trace(points, detail=10):
        steps = [points[0]]
        for index in range(len(points) - 1):
            before = points[max(0, index - 1)]
            start, end = points[index], points[index + 1]
            after = points[min(len(points) - 1, index + 2)]
            for part in range(1, detail + 1):
                t = part / detail
                steps.append(tuple(
                    0.5 * (2 * start[axis] + (end[axis] - before[axis]) * t
                           + (2 * before[axis] - 5 * start[axis] + 4 * end[axis] - after[axis]) * t * t
                           + (3 * start[axis] - before[axis] - 3 * end[axis] + after[axis]) * t ** 3)
                    for axis in (0, 1)))
        return steps
