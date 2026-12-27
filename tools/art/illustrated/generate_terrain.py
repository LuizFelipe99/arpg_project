import math
import random
from pathlib import Path

import cairocffi as cairo
import numpy as np
from PIL import Image
from scipy.spatial import cKDTree

PROJECT_DIRECTORY = Path(__file__).resolve().parents[3]
OUTPUT_DIRECTORY = PROJECT_DIRECTORY / "assets" / "terrain"
SIZE = 768
NOISE_SIZE = 256


def tileable_noise(size, octaves, seed):
    generator = np.random.default_rng(seed)
    total = np.zeros((size, size), np.float32)
    weight_sum = 0
    for cells, weight in octaves:
        grid = generator.random((cells, cells)).astype(np.float32)
        padded = np.pad(grid, 2, "wrap")
        positions = np.arange(size) / size * cells + 2
        base = np.floor(positions).astype(int)
        fraction = positions - base
        fraction = fraction * fraction * (3 - 2 * fraction)
        rows = padded[base] * (1 - fraction[:, None]) + padded[base + 1] * fraction[:, None]
        layer = rows[:, base] * (1 - fraction) + rows[:, base + 1] * fraction
        total += layer * weight
        weight_sum += weight
    return total / weight_sum


class Canvas:
    def __init__(self, seed):
        self.random = random.Random(seed)
        self.tone_surface = cairo.ImageSurface(cairo.FORMAT_ARGB32, SIZE, SIZE)
        self.accent_surface = cairo.ImageSurface(cairo.FORMAT_ARGB32, SIZE, SIZE)
        self.tone = cairo.Context(self.tone_surface)
        self.accent = cairo.Context(self.accent_surface)
        for context in (self.tone, self.accent):
            context.set_line_cap(cairo.LINE_CAP_ROUND)
            context.set_line_join(cairo.LINE_JOIN_ROUND)

    def stamp(self, context, x, y, reach, draw):
        for shift_x in (-SIZE, 0, SIZE):
            for shift_y in (-SIZE, 0, SIZE):
                left, top = x + shift_x, y + shift_y
                if left < -reach or left > SIZE + reach or top < -reach or top > SIZE + reach:
                    continue
                context.save()
                context.translate(left, top)
                draw(context)
                context.restore()

    def spots(self, count, distance):
        spots = []
        for _ in range(count * 30):
            if len(spots) == count:
                break
            x, y = self.random.uniform(0, SIZE), self.random.uniform(0, SIZE)
            if all(self.wrapped_distance(x, y, other) >= distance for other in spots):
                spots.append((x, y))
        return spots

    @staticmethod
    def wrapped_distance(x, y, other):
        delta_x, delta_y = abs(x - other[0]), abs(y - other[1])
        return math.hypot(min(delta_x, SIZE - delta_x), min(delta_y, SIZE - delta_y))

    def compose(self, base):
        tone_pixels = self.read(self.tone_surface)
        accent_pixels = self.read(self.accent_surface)
        alpha = tone_pixels[..., 3]
        tone = base * (1 - alpha) + tone_pixels[..., 2]
        return np.dstack([tone, accent_pixels[..., 2], accent_pixels[..., 1]])

    @staticmethod
    def read(surface):
        surface.flush()
        return np.frombuffer(surface.get_data(), np.uint8).reshape(SIZE, SIZE, 4).astype(np.float32) / 255


def gray(context, tone, alpha=1.0):
    context.set_source_rgba(tone, tone, tone, alpha)


def smooth_closed(context, points):
    count = len(points)
    context.new_path()
    context.move_to(*points[0])
    for index in range(count):
        before, start = points[index - 1], points[index]
        end, after = points[(index + 1) % count], points[(index + 2) % count]
        context.curve_to(
            start[0] + (end[0] - before[0]) / 6, start[1] + (end[1] - before[1]) / 6,
            end[0] - (after[0] - start[0]) / 6, end[1] - (after[1] - start[1]) / 6, *end)
    context.close_path()


def pebble_points(generator, width, height, count=7):
    return [
        (math.cos(math.tau * index / count) * width * generator.uniform(0.82, 1.1),
         math.sin(math.tau * index / count) * height * generator.uniform(0.82, 1.1))
        for index in range(count)]


def add_tufts(canvas, count, distance, blade_height, bright=0.8):
    for x, y in canvas.spots(count, distance):
        blades = [
            (canvas.random.uniform(-9, 9), canvas.random.uniform(-7, 7), canvas.random.uniform(0.7, 1.15) * blade_height)
            for _ in range(canvas.random.randint(3, 5))]

        def draw(context, blades=blades):
            for width, tone, shift in ((5.4, 0.2, 1.5), (3.4, 0.62, 0), (1.4, bright, -0.8)):
                for offset, lean, height in blades:
                    context.move_to(offset * 0.5 + shift, 0)
                    context.curve_to(offset * 0.6 + shift, -height * 0.5, offset + lean * 0.4 + shift, -height * 0.8,
                                     offset + lean + shift, -height * (1 if width < 5 else 0.96))
                    context.set_line_width(width)
                    gray(context, tone, 0.45 if width > 5 else 0.95)
                    context.stroke()

        canvas.stamp(canvas.tone, x, y, 40, draw)


def add_soft_strokes(canvas, count, tones, length, width, slope):
    for x, y in canvas.spots(count, 26):
        reach = canvas.random.uniform(0.6, 1.2) * length
        bend = canvas.random.uniform(-0.3, 0.3) * length
        tone = canvas.random.choice(tones)

        def draw(context, reach=reach, bend=bend, tone=tone):
            context.move_to(-reach / 2, slope * reach / 2)
            context.curve_to(-reach / 5, bend * 0.4, reach / 5, bend * 0.4, reach / 2, -slope * reach / 2)
            context.set_line_width(width)
            gray(context, tone, 0.7)
            context.stroke()

        canvas.stamp(canvas.tone, x, y, length, draw)


def add_pebbles(canvas, count, minimum, maximum, distance=34):
    for x, y in canvas.spots(count, distance):
        width = canvas.random.uniform(minimum, maximum)
        height = width * canvas.random.uniform(0.6, 0.8)
        points = pebble_points(canvas.random, width, height)

        def draw(context, points=points, width=width, height=height):
            context.save()
            context.translate(width * 0.25, height * 0.45)
            smooth_closed(context, points)
            gray(context, 0.12, 0.35)
            context.fill()
            context.restore()
            smooth_closed(context, points)
            context.set_line_width(4)
            gray(context, 0.1, 0.9)
            context.stroke_preserve()
            shading = cairo.LinearGradient(-width, -height, width * 0.7, height)
            shading.add_color_stop_rgba(0, 0.98, 0.98, 0.98, 1)
            shading.add_color_stop_rgba(0.5, 0.7, 0.7, 0.7, 1)
            shading.add_color_stop_rgba(1, 0.36, 0.36, 0.36, 1)
            context.set_source(shading)
            context.fill()

        canvas.stamp(canvas.tone, x, y, 40, draw)


def crack_path(canvas, length, steps):
    x = y = 0.0
    angle = canvas.random.uniform(0, math.tau)
    points = [(x, y)]
    for _ in range(steps):
        angle += canvas.random.uniform(-0.75, 0.75)
        x += math.cos(angle) * length / steps
        y += math.sin(angle) * length / steps
        points.append((x, y))
    return points


def add_cracks(canvas, count, length, glow=0.0):
    for x, y in canvas.spots(count, 110):
        points = crack_path(canvas, length * canvas.random.uniform(0.6, 1.2), 6)
        is_glowing = canvas.random.random() < glow

        def draw(context, points=points, width=3.2, tone=0.1, offset=0.0, channel=None):
            for index in range(len(points) - 1):
                context.move_to(points[index][0] + offset, points[index][1] + offset)
                context.line_to(points[index + 1][0] + offset, points[index + 1][1] + offset)
                context.set_line_width(max(0.8, width * (1 - index / len(points))))
                if channel is None:
                    gray(context, tone, 0.9)
                else:
                    context.set_source_rgba(1, channel, 0, 1)
                context.stroke()

        canvas.stamp(canvas.tone, x, y, length * 1.5, lambda context: draw(context, tone=0.8, offset=1.6, width=2.4))
        canvas.stamp(canvas.tone, x, y, length * 1.5, draw)
        if is_glowing:
            canvas.stamp(canvas.accent, x, y, length * 1.5, lambda context: draw(context, width=3.6, channel=0.0))
            canvas.stamp(canvas.accent, x, y, length * 1.5, lambda context: draw(context, width=1.5, channel=0.9))


def add_flowers(canvas, count):
    for index, (x, y) in enumerate(canvas.spots(count, 60)):
        petal, reach = canvas.random.uniform(2.3, 3.2), canvas.random.uniform(2.8, 3.8)
        channel = 1.0 if index % 2 else 0.0

        def shade(context, petal=petal, reach=reach):
            context.arc(0.8, 1.4, reach + petal * 0.9, 0, math.tau)
            gray(context, 0.12, 0.45)
            context.fill()

        def draw(context, petal=petal, reach=reach, channel=channel):
            for step in range(5):
                angle = math.tau * step / 5
                context.arc(math.cos(angle) * reach, math.sin(angle) * reach, petal, 0, math.tau)
                context.set_source_rgba(1 - channel, channel, 0, 1)
                context.fill()

        def heart(context):
            context.arc(0, 0, 1.6, 0, math.tau)
            context.set_operator(cairo.OPERATOR_CLEAR)
            context.fill()

        canvas.stamp(canvas.tone, x, y, 20, shade)
        canvas.stamp(canvas.accent, x, y, 20, draw)
        canvas.stamp(canvas.accent, x, y, 20, heart)


def add_sparks(canvas, count, radius):
    for index, (x, y) in enumerate(canvas.spots(count, 40)):
        size = canvas.random.uniform(0.6, 1.2) * radius
        channel = 1.0 if index % 3 == 0 else 0.0

        def draw(context, size=size, channel=channel):
            context.move_to(0, -size)
            for point in ((size * 0.7, 0), (0, size), (-size * 0.7, 0)):
                context.line_to(*point)
            context.close_path()
            context.set_source_rgba(1 - channel, channel, 0, 1)
            context.fill()

        canvas.stamp(canvas.accent, x, y, 12, draw)


def base_noise(seed, strength, octaves=((4, 1.0), (9, 0.6), (22, 0.25)), middle=0.5):
    return middle + (tileable_noise(SIZE, octaves, seed) - 0.5) * 2 * strength


def grass(seed):
    canvas = Canvas(seed)
    add_soft_strokes(canvas, 260, (0.36, 0.64), 16, 3, 0.6)
    add_tufts(canvas, 130, 48, 15)
    add_flowers(canvas, 26)
    return canvas.compose(base_noise(seed, 0.2))


def dirt(seed):
    canvas = Canvas(seed)
    add_soft_strokes(canvas, 170, (0.32, 0.66), 20, 3.4, 0.1)
    add_cracks(canvas, 9, 60)
    add_pebbles(canvas, 46, 4, 11, 60)
    add_sparks(canvas, 22, 3.4)
    return canvas.compose(base_noise(seed, 0.22))


def ash(seed):
    canvas = Canvas(seed)
    add_soft_strokes(canvas, 190, (0.3, 0.68), 24, 3, 0.05)
    add_cracks(canvas, 13, 80, 0.45)
    add_pebbles(canvas, 32, 4, 10, 70)
    add_sparks(canvas, 34, 3.4)
    return canvas.compose(base_noise(seed, 0.24))


def mud(seed):
    canvas = Canvas(seed)
    for x, y in canvas.spots(16, 130):
        width = canvas.random.uniform(24, 50)
        points = pebble_points(canvas.random, width, width * 0.5, 9)

        def puddle(context, points=points, width=width):
            smooth_closed(context, points)
            context.set_line_width(6)
            gray(context, 0.68, 0.6)
            context.stroke_preserve()
            gray(context, 0.16, 0.8)
            context.fill()
            context.save()
            context.scale(1, 0.4)
            context.arc(-width * 0.2, -width * 0.45, width * 0.4, math.pi * 1.1, math.pi * 1.75)
            context.restore()
            context.set_line_width(3)
            gray(context, 0.95, 0.65)
            context.stroke()

        canvas.stamp(canvas.tone, x, y, 70, puddle)
    add_tufts(canvas, 34, 80, 14, 0.75)
    add_pebbles(canvas, 24, 4, 9, 80)
    add_sparks(canvas, 16, 3.2)
    return canvas.compose(base_noise(seed, 0.24))


def sand(seed):
    canvas = Canvas(seed)
    rows, columns = np.mgrid[0:SIZE, 0:SIZE] / SIZE * math.tau
    drift = tileable_noise(SIZE, ((3, 1.0), (7, 0.5)), seed + 1) * 9
    ripples = np.sin(rows * 22 + np.sin(columns * 2) * 1.3 + drift)
    base = base_noise(seed, 0.14) + np.clip(ripples, -0.2, 1) * 0.09 * tileable_noise(SIZE, ((5, 1.0),), seed + 2) * 2
    add_pebbles(canvas, 24, 3, 8, 90)
    add_sparks(canvas, 18, 3.6)
    return canvas.compose(base)


def snow(seed):
    canvas = Canvas(seed)
    for x, y in canvas.spots(46, 70):
        width = canvas.random.uniform(20, 48)

        def drift(context, width=width):
            context.move_to(-width, 0)
            context.curve_to(-width * 0.4, -width * 0.32, width * 0.4, -width * 0.32, width, 0)
            context.curve_to(width * 0.4, -width * 0.14, -width * 0.4, -width * 0.14, -width, 0)
            gray(context, 0.93, 0.75)
            context.fill()
            context.move_to(-width, 1)
            context.curve_to(-width * 0.4, -width * 0.12, width * 0.4, -width * 0.12, width, 1)
            context.set_line_width(3)
            gray(context, 0.2, 0.4)
            context.stroke()

        canvas.stamp(canvas.tone, x, y, 60, drift)
    add_sparks(canvas, 40, 3)
    return canvas.compose(base_noise(seed, 0.16, ((3, 1.0), (7, 0.5))))


def ice(seed):
    canvas = Canvas(seed)
    for x, y in canvas.spots(34, 90):
        length = canvas.random.uniform(24, 70)

        def shine(context, length=length):
            for offset, width, tone in ((0, 5, 0.86), (9, 2.4, 0.78)):
                context.move_to(-length / 2 + offset, length / 2)
                context.line_to(length / 2 + offset, -length / 2)
                context.set_line_width(width)
                gray(context, tone, 0.65)
                context.stroke()

        canvas.stamp(canvas.tone, x, y, 60, shine)
    add_cracks(canvas, 16, 130)
    add_sparks(canvas, 14, 3)
    return canvas.compose(base_noise(seed, 0.24, ((3, 1.0), (6, 0.5))))


def cell_field(spacing, jitter, seed):
    generator = np.random.default_rng(seed)
    count = round(SIZE / spacing)
    step = SIZE / count
    rows, columns = np.mgrid[0:count, 0:count]
    x = (columns + 0.5 + (rows % 2) * 0.5) * step + generator.uniform(-jitter, jitter, rows.shape) * step
    y = (rows + 0.5) * step + generator.uniform(-jitter, jitter, rows.shape) * step
    centers = np.stack([x.ravel() % SIZE, y.ravel() % SIZE], 1)
    grid_y, grid_x = np.mgrid[0:SIZE, 0:SIZE] + 0.5
    warp_x = (tileable_noise(SIZE, ((24, 1.0),), seed + 5) - 0.5) * spacing * 0.22
    warp_y = (tileable_noise(SIZE, ((24, 1.0),), seed + 6) - 0.5) * spacing * 0.22
    samples = np.stack([(grid_x + warp_x) % SIZE, (grid_y + warp_y) % SIZE], -1).reshape(-1, 2)
    distances, indices = cKDTree(centers, boxsize=SIZE).query(samples, 2)
    first, second = centers[indices[:, 0]], centers[indices[:, 1]]
    offset = (samples - first + SIZE / 2) % SIZE - SIZE / 2
    span = (second - first + SIZE / 2) % SIZE - SIZE / 2
    edge = (distances[:, 1] ** 2 - distances[:, 0] ** 2) / (2 * np.linalg.norm(span, axis=1))
    tone = generator.uniform(-1, 1, len(centers))[indices[:, 0]]
    shape = (SIZE, SIZE)
    return edge.reshape(shape), offset.reshape(SIZE, SIZE, 2) / spacing, tone.reshape(shape)


def step(low, high, values):
    progress = np.clip((values - low) / (high - low), 0, 1)
    return progress * progress * (3 - 2 * progress)


def plates(seed, spacing, jitter, joint, bevel, variation, joint_tone=0.1):
    edge, offset, tone = cell_field(spacing, jitter, seed)
    light = -(offset[..., 0] * 0.6 + offset[..., 1])
    body = 0.55 + tone * variation + light * 0.34
    rim = (1 - step(joint, joint + bevel, edge)) * np.sign(light) * 0.2
    body = body + rim + (tileable_noise(SIZE, ((30, 1.0), (60, 0.5)), seed + 9) - 0.5) * 0.16
    return joint_tone + (body - joint_tone) * step(joint - 1.4, joint + 0.6, edge)


def cobble(seed):
    return np.dstack([plates(seed, 34, 0.3, 3.0, 4.5, 0.12), np.zeros((SIZE, SIZE, 2))])


def stone(seed):
    canvas = Canvas(seed)
    add_cracks(canvas, 12, 70)
    add_pebbles(canvas, 18, 3, 8, 90)
    return canvas.compose(plates(seed, 96, 0.34, 2.0, 5, 0.09, 0.2) * 0.8 + base_noise(seed, 0.2) * 0.2)


def basalt(seed):
    canvas = Canvas(seed)
    add_cracks(canvas, 12, 90, 0.75)
    add_pebbles(canvas, 16, 4, 9, 90)
    add_sparks(canvas, 26, 3.6)
    return canvas.compose(plates(seed, 77, 0.38, 2.4, 6, 0.13))


def brick_pattern(seed, width, height, variation, crack_count):
    canvas = Canvas(seed)
    context = canvas.tone
    gray(context, 0.12)
    context.paint()
    for row in range(SIZE // height):
        for column in range(SIZE // width):
            x = column * width + (row % 2) * width / 2 + width / 2
            y = row * height + height / 2
            tone = canvas.random.uniform(-variation, variation)
            corners = [canvas.random.uniform(2.5, 6) for _ in range(4)]
            wobble = [canvas.random.uniform(-1.1, 1.1) for _ in range(4)]

            def outline(context, inset, corners=corners, wobble=wobble):
                left, right = -width / 2 + inset + wobble[0], width / 2 - inset + wobble[1]
                top, bottom = -height / 2 + inset + wobble[2], height / 2 - inset + wobble[3]
                context.new_path()
                context.arc(left + corners[0], top + corners[0], corners[0], math.pi, math.pi * 1.5)
                context.arc(right - corners[1], top + corners[1], corners[1], math.pi * 1.5, math.tau)
                context.arc(right - corners[2], bottom - corners[2], corners[2], 0, math.pi / 2)
                context.arc(left + corners[3], bottom - corners[3], corners[3], math.pi / 2, math.pi)
                context.close_path()

            def draw(context, tone=tone, outline=outline):
                outline(context, 2)
                shading = cairo.LinearGradient(-width / 3, -height / 2, width / 5, height / 2)
                for stop, value in ((0, 0.86), (0.2, 0.64), (0.75, 0.52), (1, 0.32)):
                    shading.add_color_stop_rgba(stop, *[max(0, min(1, value + tone))] * 3, 1)
                context.set_source(shading)
                context.fill()
                context.move_to(-width / 2 + 9, -height / 2 + 5.4)
                context.line_to(width / 2 - 12, -height / 2 + 5.4)
                context.set_line_width(1.8)
                gray(context, 0.97, 0.5)
                context.stroke()

            canvas.stamp(context, x, y, max(width, height), draw)
    add_cracks(canvas, crack_count, 60)
    mottle = (tileable_noise(SIZE, ((12, 1.0), (40, 0.6)), seed + 3) - 0.5) * 0.22
    composed = canvas.compose(np.zeros((SIZE, SIZE), np.float32))
    composed[..., 0] += mottle
    return composed


def cliff(seed):
    canvas = Canvas(seed)
    base = plates(seed, 58, 0.4, 2.6, 9, 0.16)
    streaks = tileable_noise(SIZE, ((40, 1.0),), seed + 4)
    for x, y in canvas.spots(110, 44):
        length = canvas.random.uniform(14, 40)

        def groove(context, length=length):
            context.move_to(0, -length / 2)
            context.curve_to(3, -length / 6, -3, length / 6, 1, length / 2)
            context.set_line_width(3)
            gray(context, 0.16, 0.6)
            context.stroke_preserve()
            context.translate(2.4, 0)
            context.set_line_width(1.4)
            gray(context, 0.85, 0.35)
            context.stroke()

        canvas.stamp(canvas.tone, x, y, 40, groove)
    return canvas.compose(base * 0.9 + streaks * 0.1)


def liquid(seed):
    generator = np.random.default_rng(seed)
    centers = np.stack([generator.uniform(0, SIZE, 90), generator.uniform(0, SIZE, 90)], 1)
    warp = (np.dstack([tileable_noise(SIZE, ((9, 1.0), (18, 0.5)), seed + shift) for shift in (5, 6)]) - 0.5) * 70
    samples = (np.stack(np.mgrid[0:SIZE, 0:SIZE][::-1], -1) + warp) % SIZE
    distances, _ = cKDTree(centers, boxsize=SIZE).query(samples.reshape(-1, 2), 2)
    veins = 1 - step(4, 34, (distances[:, 1] - distances[:, 0]).reshape(SIZE, SIZE))
    glow = tileable_noise(SIZE, ((5, 1.0), (12, 0.5)), seed + 2)
    return np.dstack([np.clip(0.2 + veins * 0.75 + (glow - 0.5) * 0.5, 0, 1), np.zeros((SIZE, SIZE, 2))])


MATERIALS = {
    "grass": lambda: grass(3),
    "dirt": lambda: dirt(5),
    "ash": lambda: ash(8),
    "mud": lambda: mud(13),
    "sand": lambda: sand(21),
    "snow": lambda: snow(34),
    "ice": lambda: ice(55),
    "stone": lambda: stone(89),
    "basalt": lambda: basalt(144),
    "cobble": lambda: cobble(233),
    "bricks": lambda: brick_pattern(377, 64, 32, 0.09, 8),
    "flagstones": lambda: brick_pattern(610, 96, 64, 0.08, 14),
    "masonry": lambda: brick_pattern(987, 48, 24, 0.12, 0),
    "cliff": lambda: cliff(1597),
    "liquid": lambda: liquid(2584),
}


def border_noise():
    broad = tileable_noise(NOISE_SIZE, ((5, 1.0), (11, 0.7)), 71)
    fine = tileable_noise(NOISE_SIZE, ((34, 1.0), (60, 0.45)), 72)
    return np.dstack([broad, fine, np.zeros_like(broad)])


def save(name, values):
    pixels = (np.clip(values, 0, 1) * 255).round().astype(np.uint8)
    Image.fromarray(pixels, "RGB").save(OUTPUT_DIRECTORY / f"{name}.png", optimize=True)


def main():
    OUTPUT_DIRECTORY.mkdir(parents=True, exist_ok=True)
    for name, draw in MATERIALS.items():
        save(name, draw())
    save("border_noise", border_noise())


if __name__ == "__main__":
    main()
