import numpy as np

from fluid import Fluid, polar_grid, sample_noise, smoothstep, value_noise
from sheets import heat_layers, loop_frames, save_sheet


def disc(shape, center_y, center_x, radius_y, radius_x):
    rows, columns = np.mgrid[0:shape[0], 0:shape[1]]
    distance = np.hypot((rows - center_y) / radius_y, (columns - center_x) / radius_x)
    return smoothstep(1, 0.6, distance).astype(np.float32)


def taper_flame(fluid, heat):
    height, width = fluid.shape
    below = np.clip((fluid.rows / height - 0.6) / 0.22, 0, 1)
    offset = np.abs(fluid.columns - width / 2) / width
    outline = 0.3 * (1 - below ** 2) ** 0.8 + 0.0001
    inside = (1 - smoothstep(0.55, 1.0, offset / outline)) * (below < 1)
    cooled = heat - 0.62 * smoothstep(0.1, 0.85, offset / outline) * smoothstep(0, 0.35, below)
    return np.clip(np.where(below > 0, cooled * inside, heat), 0, 1)


def create_flame():
    height, width, count, overlap, stride = 224, 168, 14, 7, 4
    fluid = Fluid(height, width, buoyancy=0.15, swirl=0.5, cooling=0.968, seed=3)
    warm_up = 120
    frames = []
    for step in range(warm_up + (count + overlap) * stride):
        turn = step / (count * stride) * 2 * np.pi
        source = np.zeros(fluid.shape, np.float32)
        for tongue, (offset, radius) in enumerate(((-19, 11), (0, 19), (18, 12))):
            pulse = 1 + 0.32 * np.sin(turn * (1 + tongue % 2) + tongue * 2.1)
            source = np.maximum(source, disc(fluid.shape, height * 0.8 - radius * 0.9, width / 2 + offset, radius * 1.9 * pulse, radius * pulse))
        fluid.heat = np.maximum(fluid.heat, source)
        fluid.disturb(0.5, 9)
        fluid.velocity_x += (width / 2 - fluid.columns) * 0.0006 * (fluid.heat > 0.1)
        fluid.step()
        if step >= warm_up and step % stride == 0:
            rows = fluid.rows / height
            frames.append(taper_flame(fluid, np.maximum(fluid.heat, source * 0.9)) * smoothstep(0.04, 0.34, rows))
    save_sheet("flame", [heat_layers(heat, (0.09, 0.22), (0.32, 0.47), (0.7, 0.9)) for heat in loop_frames(frames, count)], 144, 108)


def create_fireball():
    height, width, count, overlap, stride = 144, 288, 12, 6, 3
    fluid = Fluid(height, width, swirl=0.45, cooling=0.966, drag=0.99, seed=5)
    head_y, head_x = height / 2, width * 0.8
    source = disc(fluid.shape, head_y, head_x, 30, 32)
    frames = []
    for step in range(120 + (count + overlap) * stride):
        fluid.heat = np.maximum(fluid.heat, source)
        fluid.velocity_x = np.where(fluid.heat > 0.03, fluid.velocity_x * 0.82 - 4.4 * 0.18, fluid.velocity_x * 0.95)
        fluid.disturb(0.75, 8)
        fluid.step()
        if step >= 120 and step % stride == 0:
            frames.append(np.maximum(fluid.heat, source))
    save_sheet("fireball", [heat_layers(heat, (0.08, 0.22), (0.3, 0.46), (0.68, 0.86)) for heat in loop_frames(frames, count)], 96, 192)


def create_explosion():
    size, count = 288, 16
    distance, angle, rows, columns = polar_grid(size)
    generator = np.random.default_rng(11)
    lobes = [(index * 2.39996, np.sqrt((index + 0.4) / 26) * generator.uniform(0.85, 1.1), generator.uniform(0.75, 1.15)) for index in range(26)]
    fine = sample_noise(rows, columns, 21, 5.0)
    rift = sample_noise(rows, columns, 23, 3.0) * 0.6 + sample_noise(rows, columns, 24, 7.0) * 0.4
    frames = []
    for index in range(count):
        time = index / (count - 1)
        growth = 1 - (1 - time) ** 3.2
        field, light = np.zeros((size, size)), np.zeros((size, size))
        for heading, reach, scale in lobes:
            travel = reach * (0.14 + 0.6 * growth)
            radius = (0.15 + 0.17 * growth) * scale
            local_y = rows - np.sin(heading) * travel + 0.1 * time
            local_x = columns - np.cos(heading) * travel
            dome = np.sqrt(np.clip(1 - (local_y ** 2 + local_x ** 2) / radius ** 2, 0, 1))
            higher = dome > field
            light = np.where(higher, dome * 0.6 - (local_y + local_x) / radius * 0.22, light)
            field = np.maximum(field, dome)
        ember = 1.3 - time * 1.75
        heat = np.clip(ember + light * 0.55 + fine * 0.28 - distance * 0.3, 0, 1)
        solid = smoothstep(0.06, 0.3, field + fine * 0.12) * (field > 0)
        burnt = smoothstep(-0.8 + time * 1.5, -0.45 + time * 1.5, rift + 0.25)
        smoke = solid * burnt * smoothstep(0.18, 0.42, time) * (1 - smoothstep(0.78, 1, time))
        frames.append([smoke * (0.55 + 0.35 * light), solid * smoothstep(0.1, 0.24, heat), solid * smoothstep(0.42, 0.56, heat), solid * smoothstep(0.74, 0.9, heat)])
    save_sheet("explosion", frames, 192, 192)


def create_breath():
    height, width, count = 288, 384, 16
    rows, columns = np.mgrid[0:height, 0:width].astype(np.float32)
    offset_y, offset_x = (rows - height / 2) / width, columns / width + 0.035
    reach = np.hypot(offset_y, offset_x)
    spread = np.arctan2(offset_y, offset_x) / 0.56
    frames = []
    for index in range(count):
        time = (index + 1) / count
        front = 0.96 * (1 - (1 - min(1, time * 1.9)) ** 2)
        tail = max(0, time - 0.42) / 0.58
        flow = sample_noise(reach * 0.9 - time * 1.9, spread * 0.42, 31, 3.0)
        detail = sample_noise(reach * 0.9 - time * 2.6, spread * 0.42 + 0.3, 32, 7.0)
        noise = flow * 0.6 + detail * 0.34
        side = smoothstep(1.0, 0.62, np.abs(spread) + noise * 0.55)
        body = side * smoothstep(front + 0.02, front - 0.16, reach + noise * 0.16) \
            * smoothstep(tail * 1.05 - 0.05, tail * 1.05 + 0.2, reach + noise * 0.3 + 0.02)
        body = body * smoothstep(-0.75 + reach * 0.75, -0.35 + reach * 0.75, noise + 0.25)
        warmth = 1.18 - reach * 0.72 - np.abs(spread) * 0.22 + noise * 0.75 - tail * 0.35
        frames.append(heat_layers(body * np.clip(warmth, 0, 1), (0.05, 0.22), (0.36, 0.54), (0.72, 0.9)))
    save_sheet("breath", frames, 192, 256)


def create_all():
    create_flame()
    create_fireball()
    create_explosion()
    create_breath()
