import numpy as np
from scipy.ndimage import gaussian_filter

from fluid import polar_grid, sample_noise, smoothstep
from sheets import save_sheet
from strokes import Ink


def create_blade():
    height, width = 128, 512
    rows, columns = np.mgrid[0:height, 0:width].astype(np.float32)
    along, across = columns / width, rows / height
    fibers = sample_noise(across * 2.6, along * 0.16, 101, 9.0) * 0.6 + sample_noise(across * 2.6 + 3, along * 0.3, 102, 5.0) * 0.5
    edge_line = np.exp(-((across - 0.86) / 0.05) ** 2) * smoothstep(0.05, 0.7, along)
    body = smoothstep(0.03, 0.62, across) * smoothstep(0.99, 0.9, across)
    tail = smoothstep(0.0, 0.95, along + fibers * 0.42 * (1 - along) + (across - 0.7) * 0.25)
    streaks = body * tail * (0.66 + 0.34 * smoothstep(-0.35, 0.45, fibers))
    save_sheet("blade", [[np.clip(streaks * 0.95 + edge_line, 0, 1) * smoothstep(1.0, 0.985, along)]], 96, 384)


def create_streak():
    height, width = 96, 512
    rows, columns = np.mgrid[0:height, 0:width].astype(np.float32)
    along, across = columns / width, np.abs(rows / height - 0.5) * 2
    fibers = sample_noise((rows / height) * 2.2, along * 0.22, 111, 8.0)
    thickness = np.where(along > 0.86, np.sqrt(np.clip((1 - along) / 0.14, 0, 1)), (along / 0.86) ** 1.25)
    core = smoothstep(1, 0, across / (thickness * 0.42 + 0.01)) * smoothstep(0, 0.35, along)
    halo = smoothstep(1, 0.1, (across + fibers * 0.3 * (1 - along)) / (thickness + 0.01)) * smoothstep(0, 0.55, along) * 0.55
    save_sheet("streak", [[np.maximum(core, halo * smoothstep(-0.5, 0.3, fibers + along * 0.6)) * (thickness > 0.015)]], 64, 320)


def create_ring():
    size = 512
    distance, angle, rows, columns = polar_grid(size)
    turns = angle / (2 * np.pi)
    rays = sample_noise(turns * 9.6 / 4.8 * 2, distance * 0.35, 121, 4.8) * 0.7 + sample_noise(turns * 9.6 / 9.6 * 6, distance * 0.3, 122, 9.6) * 0.4
    crest = smoothstep(0.99, 0.965, distance + rays * 0.012) * smoothstep(0.885, 0.955, distance + rays * 0.02)
    wake = smoothstep(0.55, 0.93, distance + rays * 0.13) * smoothstep(0.965, 0.93, distance) * (0.22 + 0.4 * smoothstep(0, 0.6, rays))
    save_sheet("ring", [[np.clip(crest * (0.8 + rays * 0.3) + wake, 0, 1)]], 384, 384)


def create_puff():
    size = 192
    distance, angle, rows, columns = polar_grid(size)
    frames = []
    for variant in range(4):
        field = np.zeros((size, size))
        light = np.zeros((size, size))
        generator = np.random.default_rng(130 + variant)
        for lobe in range(9):
            heading, reach = generator.uniform(0, 2 * np.pi), generator.uniform(0.05, 0.46)
            radius = generator.uniform(0.26, 0.4)
            local_y, local_x = rows - np.sin(heading) * reach, columns - np.cos(heading) * reach
            dome = np.clip(1 - np.hypot(local_y, local_x) / radius, 0, 1)
            better = dome > field
            light = np.where(better, 0.5 - (local_x + local_y) / radius * 0.45, light)
            field = np.maximum(field, dome)
        noise = sample_noise(rows, columns, 135 + variant, 5.0)
        body = smoothstep(0.02, 0.3, field + noise * 0.12) * (field > 0)
        frames.append([body * 0.85, body * smoothstep(0.45, 0.95, gaussian_filter(light, 1.5) + noise * 0.22) * 0.8])
    save_sheet("puff", frames, 128, 128)


def draw_sparks(ink, size, sparks, time, width):
    travel = 1 - (1 - time) ** 2.4
    for heading, reach, length in sparks:
        direction = np.array([np.cos(heading), np.sin(heading)])
        head = size / 2 + direction * size * 0.46 * reach * travel
        tail = size / 2 + direction * size * 0.46 * reach * max(0, travel - length * (1 - time))
        ink.taper([tail, tail * 0.5 + head * 0.5, head], width * 0.25, width * (1 - time) ** 0.6 + 0.3)


def create_sparks():
    size, count = 256, 10
    generator = np.random.default_rng(19)
    sparks = [(index / 17 * 2 * np.pi + generator.uniform(-0.15, 0.15), generator.uniform(0.45, 1), generator.uniform(0.25, 0.6)) for index in range(17)]
    distance, angle, rows, columns = polar_grid(size)
    frames = []
    for index in range(count):
        time = (index + 0.4) / count
        wide, thin = Ink(size, size), Ink(size, size)
        draw_sparks(wide, size, sparks, time, 10)
        draw_sparks(thin, size, sparks, time, 4.5)
        front = 0.2 + 0.62 * (1 - (1 - time) ** 2.4)
        wave = np.exp(-((distance - front) / 0.035) ** 2) * (1 - time) ** 1.3
        star = smoothstep(1, 0, distance / (0.42 * (1 - time) + 0.02) * (1.25 + 0.6 * np.cos(angle * 4 + 0.6))) * (1 - smoothstep(0.2, 0.65, time))
        frames.append([np.maximum(wide.render(1.2) * 0.8, wave * 0.6), np.maximum(np.maximum(wide.render(0.4) * 0.8, wave * 0.45), star),
                       np.maximum(thin.render(0.3), smoothstep(0.35, 0.8, star))])
    save_sheet("sparks", frames, 160, 160)


def create_hit():
    size, count = 256, 9
    generator = np.random.default_rng(23)
    sparks = [(generator.choice([-0.75, -0.75 + np.pi]) + generator.normal() * 0.55, generator.uniform(0.5, 1), generator.uniform(0.3, 0.6)) for _ in range(12)]
    _, _, rows, columns = polar_grid(size)
    frames = []
    for index in range(count):
        time = (index + 0.5) / count
        slashes = np.zeros((size, size))
        hot = np.zeros((size, size))
        for order, heading in enumerate((-0.72, -2.3)):
            local = np.clip((time - order * 0.13) / (1 - order * 0.13), 0, 1)
            if local <= 0:
                continue
            along = columns * np.cos(heading) + rows * np.sin(heading)
            across = -columns * np.sin(heading) + rows * np.cos(heading) - 0.1 * (along ** 2 - 0.3)
            reveal = smoothstep(-0.95 + 3.4 * min(1, local * 2.2), -1.15 + 3.4 * min(1, local * 2.2) - 0.25, along)
            leave = smoothstep(-1.0 + 2.1 * max(0, local - 0.35) / 0.65, -0.6 + 2.1 * max(0, local - 0.35) / 0.65, along)
            thickness = 0.115 * np.clip(1 - (along / 0.94) ** 2, 0, 1) * (1 - local * 0.65)
            cut = smoothstep(1, 0.72, np.abs(across) / (thickness + 1e-3)) * reveal * leave
            slashes = np.maximum(slashes, cut)
            hot = np.maximum(hot, smoothstep(0.55, 0.2, np.abs(across) / (thickness + 1e-3)) * reveal * leave)
        ink = Ink(size, size)
        draw_sparks(ink, size, sparks, time, 4.5)
        flying = ink.render(0.4)
        frames.append([np.maximum(gaussian_filter(slashes, 3.0) * 0.9, flying * 0.7), np.maximum(slashes, flying), np.maximum(hot, flying * 0.6)])
    save_sheet("hit", frames, 160, 160)


def create_glow():
    distance, *_ = polar_grid(128)
    profile = np.where(distance < 0.5, 1 - 1.1 * distance, 0.45 * np.clip(2 - 2 * distance, 0, 1))
    save_sheet("glow", [[profile]], 128, 128)


def create_all():
    create_glow()
    create_blade()
    create_streak()
    create_ring()
    create_puff()
    create_sparks()
    create_hit()
