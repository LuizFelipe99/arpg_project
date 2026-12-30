import numpy as np

from fluid import polar_grid, sample_noise, smoothstep
from sheets import save_sheet
from strokes import Ink, jagged


def draw_arc(layers, points, width, strength=1.0):
    for ink, scale in zip(layers, (3.4, 1.9, 0.8)):
        ink.taper(points, width * scale, width * scale * 0.35, strength)


def on_circle(center, radius, angle):
    return center + np.array([np.cos(angle), np.sin(angle)]) * radius


def create_arcs():
    size, count = 240, 8
    generator = np.random.default_rng(3)
    frames = []
    for frame_index in range(count):
        layers = [Ink(size, size) for _ in range(3)]
        for arc_index in range(6):
            start = arc_index / 6 * 2 * np.pi + frame_index * 0.35 + generator.uniform(-0.3, 0.3)
            bend = generator.uniform(0.5, 1.1)
            inner, outer = generator.uniform(48, 58), generator.uniform(74, 108)
            middle = on_circle(size / 2, (inner + outer) / 2, start + bend * 0.5)
            path = jagged(generator, on_circle(size / 2, inner, start), middle, 0.2, 3) \
                + jagged(generator, middle, on_circle(size / 2, outer, start + bend), 0.2, 3)
            draw_arc(layers, path, 4.2)
        frames.append([layers[0].render(2.6) * 0.75, layers[1].render(0.9), layers[2].render(0.3)])
    save_sheet("arcs", frames, 160, 160)


def create_electric_burst():
    size, count = 256, 12
    generator = np.random.default_rng(6)
    distance, angle, rows, columns = polar_grid(size)
    noise = sample_noise(rows, columns, 52, 4.0)
    headings = [index / 9 * 2 * np.pi + generator.uniform(-0.25, 0.25) for index in range(9)]
    reaches = [generator.uniform(0.6, 1) for _ in headings]
    paths = None
    frames = []
    for index in range(count):
        time = index / (count - 1)
        if index % 3 == 0:
            paths = [(jagged(generator, on_circle(size / 2, 6, heading), on_circle(size / 2, size * 0.44 * reach, heading), 0.16, 5), heading)
                     for heading, reach in zip(headings, reaches)]
        layers = [Ink(size, size) for _ in range(3)]
        shown = 1 - (1 - min(1, time * 2.4 + 0.25)) ** 2
        thickness = 5.0 * (1 - time) ** 0.7
        for path, heading in paths:
            visible = path[:max(2, int(len(path) * shown))]
            if thickness > 0.4:
                draw_arc(layers, visible, thickness)
                fork = visible[len(visible) // 2]
                side = heading + generator.choice([-1, 1]) * 0.7
                draw_arc(layers, jagged(generator, fork, on_circle(fork, size * 0.13 * shown, side), 0.2, 3), thickness * 0.6)
        flash = smoothstep(0.42 * (1 - time * 0.7), 0.05, distance + noise * 0.12) * (1 - smoothstep(0.1, 0.75, time))
        fade = 1 - smoothstep(0.7, 1, time)
        frames.append([np.maximum(layers[0].render(2.6) * 0.7, flash * 0.7) * fade, np.maximum(layers[1].render(0.8), flash * 0.7) * fade,
                       np.maximum(layers[2].render(0.3), smoothstep(0.55, 0.95, flash)) * fade])
    save_sheet("electric_burst", frames, 160, 160)


def create_all():
    create_arcs()
    create_electric_burst()
