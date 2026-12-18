import math

from PIL import Image

OUTLINE = (24, 18, 26, 255)
TRANSPARENT = (0, 0, 0, 0)

STONE = ((44, 40, 58), (72, 68, 88), (104, 100, 120), (140, 138, 156), (178, 176, 190), (214, 212, 222))
WATER = ((18, 44, 92), (28, 78, 146), (48, 120, 196), (92, 172, 228), (168, 220, 248), (236, 250, 255))
WOOD = ((52, 28, 18), (84, 48, 26), (120, 72, 38), (156, 100, 54), (192, 134, 76), (224, 174, 112))
IRON = ((30, 30, 42), (56, 58, 74), (90, 94, 112), (132, 138, 158), (184, 190, 208), (238, 240, 248))
STRAW = ((84, 60, 24), (128, 94, 38), (170, 130, 56), (206, 168, 82), (234, 204, 120), (250, 232, 170))
MOSS = ((38, 66, 30), (64, 102, 42), (104, 146, 58))
EMBER = ((150, 46, 20), (226, 104, 32), (255, 172, 60), (255, 230, 150))
RUNE = ((40, 90, 120), (64, 160, 210), (120, 220, 255), (220, 250, 255))
CLOTH_RED = ((90, 20, 26), (150, 34, 40), (204, 58, 56), (240, 110, 96))


def rgba(color, alpha=255):
    return (*color[:3], alpha)


def ramp(colors, level):
    index = max(0, min(len(colors) - 1, round(level)))
    return rgba(colors[index])


def dither(x, y, level, band=0.18):
    whole = math.floor(level)
    fraction = level - whole
    if abs(fraction - 0.5) > band:
        return round(level)
    return whole + (1 if (x + y) % 2 == 0 else 0)


class PixelCanvas:
    def __init__(self, width, height):
        self.width = width
        self.height = height
        self.image = Image.new("RGBA", (width, height), TRANSPARENT)
        self.pixels = self.image.load()

    def inside(self, x, y):
        return 0 <= x < self.width and 0 <= y < self.height

    def put(self, x, y, color):
        if self.inside(x, y):
            self.pixels[x, y] = rgba(color, color[3] if len(color) > 3 else 255)

    def get(self, x, y):
        return self.pixels[x, y] if self.inside(x, y) else TRANSPARENT

    def is_solid(self, x, y):
        return self.get(x, y)[3] > 0

    def fill_rect(self, left, top, right, bottom, color):
        for x in range(left, right + 1):
            for y in range(top, bottom + 1):
                self.put(x, y, color)

    def is_opaque(self, x, y):
        return self.get(x, y)[3] == 255

    def outline(self, color=OUTLINE):
        targets = []
        for x in range(self.width):
            for y in range(self.height):
                if self.get(x, y)[3] > 0:
                    continue
                neighbors = ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1))
                if any(self.is_opaque(neighbor_x, neighbor_y) for neighbor_x, neighbor_y in neighbors):
                    targets.append((x, y))
        for x, y in targets:
            self.put(x, y, color)

    def shadow(self, center_x, center_y, radius_x, radius_y, alpha=70):
        for x in range(self.width):
            for y in range(self.height):
                if self.is_solid(x, y):
                    continue
                if ((x + 0.5 - center_x) / radius_x) ** 2 + ((y + 0.5 - center_y) / radius_y) ** 2 <= 1:
                    self.put(x, y, (0, 0, 0, alpha))

    def save(self, path):
        self.image.save(path)


def ellipse_value(x, y, center_x, center_y, radius_x, radius_y):
    return ((x + 0.5 - center_x) / radius_x) ** 2 + ((y + 0.5 - center_y) / radius_y) ** 2


def ellipse_bottom(x, center_x, center_y, radius_x, radius_y):
    offset = (x + 0.5 - center_x) / radius_x
    if abs(offset) > 1:
        return None
    return center_y + radius_y * math.sqrt(1 - offset * offset)


def preview(image, path, scale, background=(62, 74, 52, 255)):
    canvas = Image.new("RGBA", (image.size[0] * scale, image.size[1] * scale), background)
    canvas.alpha_composite(image.resize((image.size[0] * scale, image.size[1] * scale), Image.NEAREST))
    canvas.save(path)
