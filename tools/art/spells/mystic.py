import numpy as np
from scipy.ndimage import gaussian_filter

from fluid import loop_shift, polar_grid, sample_noise, smoothstep
from sheets import heat_layers, save_sheet


def create_mist():
    size, count = 288, 12
    distance, angle, rows, columns = polar_grid(size)
    frames = []
    for index in range(count):
        phase = index / count * 2 * np.pi
        drift_y, drift_x = np.sin(phase) * 0.16, np.cos(phase) * 0.16
        warp_y = sample_noise(rows + drift_y, columns + drift_x, 61, 1.9) * 0.26
        warp_x = sample_noise(rows - drift_x, columns + drift_y, 62, 1.9) * 0.26
        billow = sample_noise(rows + warp_y + drift_x * 0.7, columns + warp_x - drift_y * 0.7, 63, 2.7)
        wisp = 1 - np.abs(sample_noise(rows + warp_y * 1.6 - drift_y, columns + warp_x * 1.6 + drift_x, 64, 3.0)) * 3.2
        mask = smoothstep(0.92, 0.42, distance + warp_y * 0.7 + billow * 0.14)
        frames.append([mask * (0.66 + 0.26 * smoothstep(-0.4, 0.4, billow)), mask * smoothstep(-0.08, 0.38, billow) * 0.62,
                       mask * smoothstep(0.45, 0.95, wisp) * smoothstep(0.95, 0.6, distance) * 0.2])
    save_sheet("mist", frames, 192, 192)


def create_soul():
    height, width, count = 144, 288, 12
    rows, columns = np.mgrid[0:height, 0:width].astype(np.float32)
    vertical, along = (rows - height / 2) / (height / 2), columns / width
    frames = []
    for index in range(count):
        time = index / count
        behind = np.clip((0.8 - along) / 0.78, 0, 1)
        sway = np.sin(along * 13 + time * 2 * np.pi) * 0.26 * behind
        noise = sample_noise(vertical * 0.8, along * 2 + time * loop_shift(4.8), 71, 4.8)
        thickness = np.where(along > 0.8, np.sqrt(np.clip(1 - ((along - 0.8) / 0.13) ** 2, 0, 1)) * 0.52, 0.52 * (1 - behind) ** 0.75)
        inside = 1 - np.abs(vertical - sway) / (thickness + 1e-3)
        flame = smoothstep(-0.25, 0.65, inside + noise * (0.25 + 0.9 * behind)) * smoothstep(0, 0.12, along) * (thickness > 0.02)
        edge, main, core = heat_layers(flame, (0.06, 0.28), (0.42, 0.62), (0.9, 1.05))
        head_x, head_y = (along - 0.8) * 2, vertical
        sockets = np.zeros_like(along)
        for side in (-1, 1):
            sockets = np.maximum(sockets, smoothstep(1, 0.7, np.hypot((head_x - 0.045) / 0.085, (head_y - side * 0.21) / 0.16)))
        mouth = smoothstep(1, 0.7, np.hypot((head_x - 0.175) / 0.035, head_y / 0.15))
        frames.append([edge, main * (1 - np.maximum(sockets, mouth)), np.maximum(core * 0.35 * (1 - sockets), sockets * 0.95)])
    save_sheet("soul", frames, 96, 192)


def create_plasma():
    size, count = 216, 12
    distance, angle, rows, columns = polar_grid(size)
    sphere = 0.6
    depth = np.sqrt(np.clip(1 - (distance / sphere) ** 2, 0, 1))
    bulge = 1 / (0.55 + 0.45 * depth)
    frames = []
    for index in range(count):
        time = index / count
        flow = sample_noise(rows * bulge, columns * bulge + time * loop_shift(4.8), 81, 4.8)
        veins = 1 - np.abs(sample_noise(rows * bulge + flow * 0.18, columns * bulge + time * loop_shift(3.2), 82, 3.2)) * 3
        turns = angle / (2 * np.pi)
        tongues = sample_noise(turns * loop_shift(4.8), distance * 0.7 - time * loop_shift(4.8), 83, 4.8)
        corona = smoothstep(1.0, 0.52, distance + 0.08 - tongues * 0.34) * (distance > sphere * 0.9)
        ball = smoothstep(sphere + 0.015, sphere - 0.02, distance)
        light = 0.55 + 0.4 * depth + flow * 0.35 - (rows + columns) * 0.16
        frames.append([np.maximum(ball, corona * 0.9), np.maximum(ball * smoothstep(0.35, 0.62, light), smoothstep(0.5, 0.8, corona) * 0.85),
                       ball * np.maximum(smoothstep(0.85, 1.12, light), smoothstep(0.62, 0.95, veins) * 0.85 * smoothstep(0.1, 0.5, depth))])
    save_sheet("plasma", frames, 144, 144)


def create_void():
    size, count, arms = 288, 12, 3
    distance, angle, rows, columns = polar_grid(size)
    frames = []
    for index in range(count):
        time = index / count
        swirl = (angle + 2.6 * np.log(distance + 0.05)) * arms / (2 * np.pi) - time
        texture = sample_noise(np.mod(swirl, 1) * loop_shift(9.6), distance * 1.4, 91, 9.6)
        arm = 0.5 + 0.5 * np.cos(swirl * 2 * np.pi)
        disk = smoothstep(0.98, 0.4, distance) * smoothstep(0.25, 0.34, distance)
        matter = disk * np.clip(arm * 0.95 + texture * 0.55 - distance * 0.35 + 0.15, 0, 1)
        halo = np.exp(-((distance - 0.325) / 0.03) ** 2)
        abyss = smoothstep(0.34, 0.31, distance)
        edge, main, core = heat_layers(matter, (0.08, 0.36), (0.36, 0.6), (0.72, 0.95))
        frames.append([edge * 0.9, np.maximum(main, halo), np.maximum(core, halo * 0.75), abyss])
    save_sheet("void", frames, 192, 192)


def create_ghost_burst():
    size, count, arms = 288, 14, 7
    distance, angle, rows, columns = polar_grid(size)
    frames = []
    for index in range(count):
        time = index / (count - 1)
        growth = 1 - (1 - time) ** 2.6
        front = 0.16 + 0.74 * growth
        noise = sample_noise(rows / (0.5 + growth), columns / (0.5 + growth), 95, 3.6)
        swirl = 0.5 + 0.5 * np.cos(arms * (angle - growth * 1.6 + distance * 2.2) + noise * 2.4)
        ring = np.exp(-((distance - front * 0.82) / (0.17 + 0.05 * growth)) ** 2)
        tails = smoothstep(front, front * 0.35, distance) * smoothstep(front * (time * 0.95), front * (time * 0.95) + 0.14, distance)
        heat = np.clip((ring * 0.75 + tails * 0.55) * (0.35 + 0.8 * swirl) + noise * 0.28 * tails, 0, 1.1) * (1 - smoothstep(0.62, 1, time))
        heat = np.maximum(heat, smoothstep(0.3, 0.05, distance) * (1 - smoothstep(0.05, 0.4, time)))
        frames.append(heat_layers(heat, (0.08, 0.3), (0.4, 0.62), (0.78, 1.0)))
    save_sheet("ghost_burst", frames, 192, 192)


def blobs(shape, drops):
    rows, columns = np.mgrid[0:shape[0], 0:shape[1]].astype(np.float32)
    field, shine = np.zeros(shape, np.float32), np.zeros(shape, np.float32)
    for center_x, center_y, radius in drops:
        if radius < 0.4:
            continue
        squared = ((rows - center_y) ** 2 + (columns - center_x) ** 2) / radius ** 2
        field += np.exp(-squared * 0.9)
        glint = ((rows - center_y + radius * 0.36) ** 2 + (columns - center_x + radius * 0.3) ** 2) / (radius * 0.34) ** 2
        shine = np.maximum(shine, smoothstep(1.2, 0.5, glint))
    return [smoothstep(0.3, 0.37, field), smoothstep(0.47, 0.56, field + 0.14 * gaussian_filter(shine, 2)), shine * (field > 0.5)]


def create_venom():
    height, width, count = 144, 288, 12
    generator = np.random.default_rng(14)
    seeds = [(index / 13, generator.uniform(-1, 1), generator.uniform(0.7, 1.15)) for index in range(13)]
    frames = []
    for index in range(count):
        time = index / count
        wobble = np.sin(time * 2 * np.pi)
        drops = [(width * 0.78, height / 2, 33 + wobble * 1.6), (width * 0.72, height / 2 + 5 * wobble, 30), (width * 0.65, height / 2 - 5 * wobble, 24)]
        for start, side, scale in seeds:
            life = (start + time) % 1
            drops.append((width * (0.7 - 0.6 * life), height / 2 + side * 34 * (0.35 + life), 17 * scale * (1 - life) ** 0.8))
        frames.append(blobs((height, width), drops))
    save_sheet("venom", frames, 96, 192)


def create_splash():
    size, count = 256, 14
    generator = np.random.default_rng(17)
    drops = [(index / 22 * 2 * np.pi + generator.uniform(-0.2, 0.2), generator.uniform(0.35, 1), generator.uniform(8, 17)) for index in range(22)]
    frames = []
    for index in range(count):
        time = index / (count - 1)
        travel, shrink = 1 - (1 - time) ** 2.2, 1 - smoothstep(0.5, 1, time)
        puddle = 48 * (1 - (1 - min(1, time * 2.5)) ** 2) * (1 - smoothstep(0.45, 0.95, time))
        pieces = [(size / 2, size / 2, puddle)]
        for heading, reach, radius in drops:
            flight = size * 0.41 * reach * travel
            height = np.sin(np.pi * min(1, travel)) * size * 0.1 * reach
            pieces.append((size / 2 + np.cos(heading) * flight, size / 2 + np.sin(heading) * flight * 0.86 - height, radius * shrink * min(1, 0.5 + time * 4)))
        frames.append(blobs((size, size), pieces))
    save_sheet("splash", frames, 160, 160)


def create_all():
    create_mist()
    create_soul()
    create_plasma()
    create_void()
    create_ghost_burst()
    create_venom()
    create_splash()
