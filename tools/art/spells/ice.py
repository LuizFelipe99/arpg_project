import numpy as np

from fluid import loop_shift, polar_grid, sample_noise, smoothstep
from sheets import save_sheet
from strokes import Ink, spear


def draw_facets(layers, center, angle, length, width, blunt=0.3):
    edge, main, core = layers
    tail, head, left, right = spear(center, angle, length, width, blunt)
    outer = spear(center, angle, length + 7, width + 7, blunt)
    edge.polygon([outer[0], outer[2], outer[1], outer[3]])
    main.polygon([tail, left, head, right])
    middle = np.asarray(center, float)
    main.polygon([tail, middle, head, right], 0.55)
    core.polygon([tail * 0.4 + left * 0.6, left, head, middle], 0.8)
    core.taper([middle * 0.7 + tail * 0.3, head * 0.92 + middle * 0.08], 2.4, 0.8)


def create_crystals():
    height, width = 224, 144
    generator = np.random.default_rng(4)
    frames = []
    for variant in range(4):
        layers = [Ink(height, width) for _ in range(3)]
        pieces = [(generator.uniform(-0.75, -0.45), 95, 26), (generator.uniform(0.45, 0.75), 88, 24),
                  (generator.uniform(-0.3, -0.18), 135, 32), (generator.uniform(0.15, 0.3), 120, 30), (0.02 * variant - 0.03, 186, 44)]
        for lean, length, thickness in pieces:
            base = np.array([width / 2 + lean * 40, height * 0.86])
            angle = -np.pi / 2 + lean
            center = base + np.array([np.cos(angle), np.sin(angle)]) * length * 0.32
            draw_facets(layers, center, angle, length * generator.uniform(0.92, 1.06), thickness, 0.32)
        frames.append([layer.render(0.5) for layer in layers])
    save_sheet("crystals", frames, 160, 104)


def create_ice_lance():
    height, width, count = 144, 288, 8
    rows, columns = np.mgrid[0:height, 0:width].astype(np.float32)
    offset_y, along = (rows - height / 2) / (height / 2), columns / width
    frames = []
    for index in range(count):
        time = index / count
        flow = sample_noise(offset_y * 0.9, along * 2 + time * loop_shift(5.0), 41, 5.0)
        trail = smoothstep(0.02, 0.62, along) * smoothstep(0.8, 0.6, along)
        body = trail * smoothstep(0.55 * along + 0.12, 0.1 * along, np.abs(offset_y) + flow * 0.28)
        layers = [Ink(height, width) for _ in range(3)]
        draw_facets(layers, (width * 0.72, height / 2), 0, 160, 42, 0.42)
        for side in (-1, 1):
            draw_facets(layers, (width * 0.6, height / 2 + side * 15), side * -0.32, 74, 17, 0.4)
        edge, main, core = (layer.render(0.5) for layer in layers)
        sparkle = smoothstep(0.5, 0.75, flow) * body
        frames.append([np.maximum(edge, body * 0.55), np.maximum(main, body * smoothstep(0.15, 0.6, flow + 0.4) * 0.6),
                       np.maximum(core, sparkle)])
    save_sheet("ice_lance", frames, 96, 192)


def create_frost_ground():
    size = 384
    distance, angle, rows, columns = polar_grid(size)
    noise = sample_noise(rows, columns, 45, 3.0) * 0.6 + sample_noise(rows, columns, 46, 8.0) * 0.4
    plate = smoothstep(0.97, 0.78, distance + noise * 0.22)
    generator = np.random.default_rng(8)
    veins = Ink(size, size)
    for branch in range(11):
        heading = branch / 11 * 2 * np.pi + generator.uniform(-0.2, 0.2)
        point, direction, points = np.array([size / 2, size / 2]), heading, []
        for step in range(9):
            points.append(point)
            direction = heading + generator.uniform(-0.5, 0.5)
            following = point + np.array([np.cos(direction), np.sin(direction)]) * size * 0.05
            if step > 1:
                side = direction + generator.choice([-1, 1]) * 0.9
                veins.taper([point, point + np.array([np.cos(side), np.sin(side)]) * size * 0.055], 2.2, 0.6, 0.8)
            point = following
        veins.taper(points, 4.2, 0.9)
    lines = veins.render(0.4)
    rim = smoothstep(0.55, 0.9, distance + noise * 0.22) * plate
    save_sheet("frost_ground", [[plate * (0.35 + 0.4 * rim), np.maximum(plate * smoothstep(0.1, 0.7, noise + rim * 0.7) * 0.6, lines * plate * 0.7),
                                 lines * plate * 0.9 + rim * smoothstep(0.3, 0.6, noise) * 0.6]], 256, 256)


def create_shards():
    size, count = 256, 12
    generator = np.random.default_rng(12)
    pieces = [(index / 15 * 2 * np.pi + generator.uniform(-0.2, 0.2), generator.uniform(0.55, 1), generator.uniform(26, 62)) for index in range(15)]
    distance, angle, rows, columns = polar_grid(size)
    noise = sample_noise(rows, columns, 48, 4.0)
    frames = []
    for index in range(count):
        time = index / (count - 1)
        travel, shrink = 1 - (1 - time) ** 2.6, 1 - smoothstep(0.45, 1, time)
        layers = [Ink(size, size) for _ in range(3)]
        for heading, reach, length in pieces:
            center = size / 2 + np.array([np.cos(heading), np.sin(heading)]) * size * (0.06 + 0.32 * reach * travel)
            if shrink > 0.06:
                draw_facets(layers, center, heading, length * shrink * min(1, 0.4 + time * 4), length * 0.3 * shrink, 0.4)
        burst = smoothstep(0.24 + 0.55 * travel, 0.1 + 0.3 * travel, distance + noise * 0.22) * (1 - smoothstep(0.1, 0.62, time))
        edge, main, core = (layer.render(0.4) for layer in layers)
        frames.append([np.maximum(edge, burst * 0.55), np.maximum(main, burst * 0.6 * smoothstep(-0.1, 0.4, noise + 0.3)),
                       np.maximum(core, smoothstep(0.3, 0.08, distance) * (1 - smoothstep(0, 0.4, time)))])
    save_sheet("shards", frames, 160, 160)


def create_all():
    create_crystals()
    create_ice_lance()
    create_frost_ground()
    create_shards()
