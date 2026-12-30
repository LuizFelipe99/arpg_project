import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import gaussian_filter

SUPERSAMPLE = 3


class Ink:
    def __init__(self, height, width):
        self.height, self.width = height, width
        self.image = Image.new("L", (width * SUPERSAMPLE, height * SUPERSAMPLE), 0)
        self.draw = ImageDraw.Draw(self.image)

    def polygon(self, points, strength=1.0):
        self.draw.polygon([(x * SUPERSAMPLE, y * SUPERSAMPLE) for x, y in points], fill=int(255 * strength))

    def taper(self, points, start_width, end_width, strength=1.0):
        points = np.asarray(points, float)
        for index in range(len(points) - 1):
            ratio = index / max(1, len(points) - 1)
            radius = (start_width + (end_width - start_width) * ratio) / 2 * SUPERSAMPLE
            first, second = points[index] * SUPERSAMPLE, points[index + 1] * SUPERSAMPLE
            self.draw.line([*first, *second], fill=int(255 * strength), width=max(1, round(radius * 2)))
            self.draw.ellipse([*(second - radius), *(second + radius)], fill=int(255 * strength))

    def render(self, blur=0.0):
        pixels = np.asarray(self.image.resize((self.width, self.height), Image.Resampling.LANCZOS), np.float32) / 255
        return gaussian_filter(pixels, blur) if blur > 0 else pixels


def jagged(generator, start, end, roughness=0.18, depth=5):
    points = [np.asarray(start, float), np.asarray(end, float)]
    offset = np.linalg.norm(points[1] - points[0]) * roughness
    for _ in range(depth):
        refined = []
        for first, second in zip(points, points[1:]):
            along = second - first
            normal = np.array([-along[1], along[0]]) / (np.linalg.norm(along) + 1e-6)
            refined += [first, (first + second) / 2 + normal * generator.normal() * offset]
        points = [*refined, points[-1]]
        offset *= 0.55
    return points


def spear(center, angle, length, width, blunt=0.3):
    direction = np.array([np.cos(angle), np.sin(angle)])
    normal = np.array([-direction[1], direction[0]])
    center = np.asarray(center, float)
    tail, head = center - direction * length * blunt, center + direction * length * (1 - blunt)
    return tail, head, center + normal * width / 2, center - normal * width / 2
