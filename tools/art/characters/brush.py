import math

import numpy as np
from PIL import Image, ImageChops, ImageDraw

SUPERSAMPLING = 4
OUTLINE = (30, 16, 14)
OUTLINE_WIDTH = 4.4
LIGHT = (-0.55, -0.84)


def rgb(hex_color):
    return tuple(int(hex_color[index:index + 2], 16) for index in (0, 2, 4))


def mix(first, second, ratio):
    return tuple(a + (b - a) * ratio for a, b in zip(first, second))


def lighter(color, ratio=0.28):
    return mix(color, (255, 244, 214), ratio)


def darker(color, ratio=0.4):
    return mix(color, (34, 14, 34), ratio)


def rotate(point, degrees, pivot=(0, 0)):
    angle = math.radians(degrees)
    x, y = point[0] - pivot[0], point[1] - pivot[1]
    return (
        pivot[0] + x * math.cos(angle) - y * math.sin(angle),
        pivot[1] + x * math.sin(angle) + y * math.cos(angle))


def smooth(points, steps=8, closed=True):
    count = len(points)
    curve = []
    for index in range(count if closed else count - 1):
        if closed:
            a, b, c, d = (points[(index + offset) % count] for offset in (-1, 0, 1, 2))
        else:
            a, b, c, d = (points[min(max(index + offset, 0), count - 1)] for offset in (-1, 0, 1, 2))
        for step in range(steps):
            t = step / steps
            curve.append(tuple(
                0.5 * (2 * b[axis] + (c[axis] - a[axis]) * t
                       + (2 * a[axis] - 5 * b[axis] + 4 * c[axis] - d[axis]) * t * t
                       + (3 * b[axis] - a[axis] - 3 * c[axis] + d[axis]) * t * t * t)
                for axis in (0, 1)))
    if not closed:
        curve.append(points[-1])
    return curve


def ellipse(center, radius_x, radius_y, steps=40):
    return [
        (center[0] + math.cos(step / steps * math.tau) * radius_x,
         center[1] + math.sin(step / steps * math.tau) * radius_y)
        for step in range(steps)]


class Brush:
    def __init__(self, width, height=None):
        self.size = (width * SUPERSAMPLING, (height or width) * SUPERSAMPLING)
        self.image = Image.new("RGBA", self.size, (0, 0, 0, 0))

    def finish(self):
        width, height = self.size
        premultiplied = self.image.convert("RGBa")
        reduced = premultiplied.resize((width // SUPERSAMPLING, height // SUPERSAMPLING), Image.Resampling.BOX)
        return reduced.convert("RGBA")

    def shape(self, points, color, details=None, outline=OUTLINE_WIDTH, contrast=1.0):
        mask = self._polygon_mask(points)
        if outline > 0:
            self._paint(self._edge_mask(points, outline), OUTLINE)
        self._shade(mask, color, contrast)
        if details:
            details(Details(self, mask))
        if outline > 0:
            self._paint(self._edge_mask(points, outline), OUTLINE)

    def tube(self, points, radii, color, details=None, outline=OUTLINE_WIDTH, contrast=1.0):
        self._paint(self._tube_mask(points, radii, outline * 0.72), OUTLINE)
        mask = self._tube_mask(points, radii, -outline * 0.28)
        self._shade(mask, color, contrast)
        if details:
            details(Details(self, mask))

    def line(self, points, color, width, clip=None):
        mask = Image.new("L", self.size)
        self._stroke(ImageDraw.Draw(mask), points, width)
        self._paint(mask if clip is None else _intersect(mask, clip), color)

    def paste(self, image, offset=(0, 0), degrees=0, pivot=(128, 128)):
        scaled = image.convert("RGBa").resize(
            (image.width * SUPERSAMPLING, image.height * SUPERSAMPLING), Image.Resampling.BICUBIC)
        moved = scaled.rotate(
            -degrees,
            Image.Resampling.BICUBIC,
            center=(pivot[0] * SUPERSAMPLING, pivot[1] * SUPERSAMPLING),
            translate=(round(offset[0] * SUPERSAMPLING), round(offset[1] * SUPERSAMPLING)))
        layer = Image.new("RGBa", self.size)
        layer.paste(moved)
        self.image.alpha_composite(layer.convert("RGBA"))

    def _polygon_mask(self, points):
        mask = Image.new("L", self.size)
        ImageDraw.Draw(mask).polygon(_scale(points), fill=255)
        return mask

    def _edge_mask(self, points, width):
        mask = Image.new("L", self.size)
        self._stroke(ImageDraw.Draw(mask), [*points, points[0]], width)
        return mask

    def _tube_mask(self, points, radii, growth):
        mask = Image.new("L", self.size)
        draw = ImageDraw.Draw(mask)
        for (start, end), (first, last) in zip(zip(points, points[1:]), zip(radii, radii[1:])):
            steps = max(2, int(math.dist(start, end) * 1.6))
            for step in range(steps + 1):
                ratio = step / steps
                center = (start[0] + (end[0] - start[0]) * ratio, start[1] + (end[1] - start[1]) * ratio)
                _dot(draw, center, first + (last - first) * ratio + growth)
        return mask

    def _stroke(self, draw, points, width):
        draw.line(_scale(points), fill=255, width=max(1, round(width * SUPERSAMPLING)), joint="curve")
        for point in (points[0], points[-1]):
            _dot(draw, point, width / 2)

    def _shade(self, mask, color, contrast):
        box = mask.getbbox()
        if box is None:
            return
        left, top, right, bottom = box
        columns = np.linspace(-1, 1, right - left)[None, :]
        rows = np.linspace(-1, 1, bottom - top)[:, None]
        amount = np.clip((columns * LIGHT[0] + rows * LIGHT[1]) * 0.75, -1, 1) * contrast
        base, light, dark = (np.array(tone, float) for tone in (color, lighter(color), darker(color)))
        up = np.clip(amount, 0, 1)[..., None]
        down = np.clip(-amount, 0, 1)[..., None]
        pixels = base * (1 - up - down) + light * up + dark * down
        layer = Image.fromarray(pixels.clip(0, 255).astype("uint8"), "RGB").convert("RGBA")
        layer.putalpha(mask.crop(box))
        self.image.alpha_composite(layer, (left, top))

    def _paint(self, mask, color, opacity=1.0):
        box = mask.getbbox()
        if box is None:
            return
        visible = mask.crop(box)
        layer = Image.new("RGBA", visible.size, tuple(round(channel) for channel in color) + (0,))
        layer.putalpha(visible if opacity == 1.0 else visible.point(lambda value: round(value * opacity)))
        self.image.alpha_composite(layer, box[:2])


class Details:
    def __init__(self, brush, mask):
        self.brush = brush
        self.mask = mask

    def line(self, points, color, width, opacity=1.0):
        mask = Image.new("L", self.brush.size)
        self.brush._stroke(ImageDraw.Draw(mask), points, width)
        self.brush._paint(_intersect(mask, self.mask), color, opacity)

    def patch(self, points, color, opacity=1.0):
        self.brush._paint(_intersect(self.brush._polygon_mask(points), self.mask), color, opacity)


def _scale(points):
    return [(x * SUPERSAMPLING, y * SUPERSAMPLING) for x, y in points]


def _dot(draw, center, radius):
    x, y, reach = center[0] * SUPERSAMPLING, center[1] * SUPERSAMPLING, max(0.5, radius * SUPERSAMPLING)
    draw.ellipse((x - reach, y - reach, x + reach, y + reach), fill=255)


def _intersect(first, second):
    return ImageChops.darker(first, second)
