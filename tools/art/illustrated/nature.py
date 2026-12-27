import math

import cairocffi as cairo

from pen import INK, WHITE, Pen, Ramp, mix, ramp, rgb

BARK = ramp("8a5a3a")


def leaf_lobe(pen, x, y, radius, grow=0.0, bump=5.2):
    count = max(7, round(math.tau * radius / bump))
    turn = (x * 1.7 + y * 2.3) % math.tau

    def path():
        for index in range(count + 1):
            angle = turn + math.tau * index / count
            valley = (x + math.cos(angle) * (radius * 0.93 + grow), y + math.sin(angle) * (radius * 0.93 + grow))
            if index == 0:
                pen.context.move_to(*valley)
                continue
            middle = angle - math.pi / count
            for_peak = radius * 1.12 + grow
            spread = math.pi / count * 0.62
            pen.context.curve_to(
                x + math.cos(middle - spread) * for_peak, y + math.sin(middle - spread) * for_peak,
                x + math.cos(middle + spread) * for_peak, y + math.sin(middle + spread) * for_peak, *valley)
        pen.context.close_path()
    return path


def foliage(pen, lobes, tones):
    for x, y, radius in lobes:
        pen.fill(leaf_lobe(pen, x, y, radius, 1.2), tones.ink)
    top = min(y - radius for _, y, radius in lobes)
    bottom = max(y + radius for _, y, radius in lobes)
    for x, y, radius in sorted(lobes, key=lambda lobe: -lobe[1]):
        depth = (y - top) / (bottom - top)
        lit = mix(tones.light, tones.base, depth * 0.85)
        middle = mix(tones.base, tones.dark, depth * 0.55)
        shaded = mix(tones.dark, tones.ink, depth * 0.35)
        path = leaf_lobe(pen, x, y, radius)
        shading = cairo.RadialGradient(
            x - radius * 0.35, y - radius * 0.5, radius * 0.1, x - radius * 0.1, y - radius * 0.1, radius * 1.25)
        shading.add_color_stop_rgb(0, *lit)
        shading.add_color_stop_rgb(0.5, *middle)
        shading.add_color_stop_rgb(1, *shaded)
        pen.context.new_path()
        path()
        pen.context.set_source(shading)
        pen.context.fill()
        pen.stroke(path, tones.ink, 0.5, 0.55)
        with pen.inside(path):
            leaf_marks(pen, x, y, radius, lit, shaded)


def leaf_marks(pen, x, y, radius, lit, shaded):
    for _ in range(max(3, round(radius * 0.9))):
        angle = pen.random.uniform(math.pi * 0.85, math.pi * 1.85)
        distance = radius * pen.random.uniform(0.15, 0.82)
        leaf(pen, x + math.cos(angle) * distance, y + math.sin(angle) * distance, mix(lit, WHITE, 0.2), 0.75)
    for _ in range(max(2, round(radius * 0.5))):
        angle = pen.random.uniform(-0.1, math.pi * 0.7)
        distance = radius * pen.random.uniform(0.3, 0.8)
        leaf(pen, x + math.cos(angle) * distance, y + math.sin(angle) * distance, shaded, 0.6)


def leaf(pen, x, y, color, alpha):
    size = pen.random.uniform(0.9, 1.5)
    pen.stroke(pen.curve((x - size, y + size * 0.35), (x, y - size * 0.45), (x + size, y + size * 0.35)), color, 0.55, alpha)


def trunk(pen, x, bottom, top, width, tones, lean=0.0):
    middle = (top + bottom) / 2
    path = pen.blob(
        (x - width * 0.42 + lean, top), (x + width * 0.42 + lean, top),
        (x + width * 0.42 + lean * 0.4, middle), (x + width * 0.62, bottom - width * 0.7),
        (x + width * 1.35, bottom - 0.4), (x + width * 0.55, bottom - width * 0.12),
        (x + width * 0.1, bottom + 0.6), (x - width * 0.5, bottom - width * 0.14),
        (x - width * 1.3, bottom - 0.2), (x - width * 0.62, bottom - width * 0.75), (x - width * 0.45 + lean * 0.4, middle))
    pen.paint(path, tones, light_from=(-0.9, -0.15))
    with pen.inside(path):
        for offset in (-0.22, 0.05, 0.3):
            pen.stroke(
                pen.curve((x + width * offset + lean, top), (x + width * offset * 1.2 + lean * 0.4, middle),
                          (x + width * offset * 2.1, bottom)), tones.dark, 0.7, 0.8)
        pen.stroke(pen.curve((x - width * 0.33 + lean, top), (x - width * 0.33 + lean * 0.4, middle)), tones.light, 0.6, 0.7)


def oak(pen, leaves, bark):
    is_large = pen.width > 60
    if is_large:
        pen.shadow(38, 126, 27, 5.5)
        trunk(pen, 38, 126, 84, 11, bark, 1)
        pen.limb([(41, 98), (49, 88), (57, 78)], 5, 3, bark)
        pen.limb([(36, 96), (27, 86), (20, 77)], 4.5, 3, bark)
        lobes = [(18, 76, 14), (38, 80, 15), (57, 74, 14), (14, 56, 13), (60, 55, 12.5), (35, 60, 18),
                 (20, 36, 14), (54, 36, 14.5), (37, 40, 16), (37, 18, 15.5)]
    else:
        pen.shadow(25, 95, 18, 4)
        trunk(pen, 25, 95, 62, 7.5, bark, 0.5)
        pen.limb([(27, 74), (33, 66), (37, 58)], 3.4, 2, bark)
        lobes = [(13, 53, 10.5), (27, 56, 11.5), (38, 49, 9), (10, 36, 9), (38, 32, 9.5), (24, 38, 13), (15, 20, 10), (31, 17, 11)]
    center = pen.width / 2
    foliage(pen, [(center + (x - center) * 0.92, y, radius * 0.95) for x, y, radius in lobes], leaves)


def bush(pen, leaves):
    width, height = pen.width, pen.height
    pen.shadow(width / 2, height - 4.6, width * 0.47, 4.4)
    if width > 40:
        lobes = [(9.5, 23, 7.6), (21, 24, 9), (33, 23, 7.4), (14, 14, 7.6), (28, 13.5, 8), (21, 10.5, 7.6)]
    elif width > 30:
        lobes = [(9.5, 23.5, 7.8), (24.5, 23.5, 8.2), (17, 25, 8), (11, 13.5, 8), (23.5, 13, 8), (17, 10.8, 8.4)]
    else:
        lobes = [(8.2, 18.5, 6.4), (20, 18.5, 6.8), (14, 19.5, 6.6), (9.6, 11, 6.6), (18.6, 10.4, 6.8), (14, 8.8, 6.8)]
    foliage(pen, lobes, leaves)


def pine_tier(pen, x, top, bottom, reach, tones, snow):
    tips = max(4, round(reach / 3.4))
    edge = []
    for index in range(tips * 2 + 1):
        progress = index / (tips * 2)
        spread = -reach + reach * 2 * progress
        droop = (1 - abs(progress * 2 - 1) ** 1.6) * (bottom - top) * 0.2
        is_tip = index % 2 == 0
        edge.append((x + spread * (1 if is_tip else 0.93), bottom + droop - (0 if is_tip else 3.3)))

    def path():
        pen.context.move_to(x, top)
        pen.context.curve_to(x - reach * 0.22, top + (bottom - top) * 0.4, x - reach * 0.55, bottom - (bottom - top) * 0.3, *edge[0])
        for index in range(1, len(edge)):
            start, end = edge[index - 1], edge[index]
            pen.context.curve_to(start[0] + 1, start[1] + (0.6 if index % 2 else -0.3), end[0] - 0.8, end[1] + 0.9, *end)
        pen.context.curve_to(x + reach * 0.55, bottom - (bottom - top) * 0.3, x + reach * 0.22, top + (bottom - top) * 0.4, x, top)
        pen.context.close_path()

    pen.paint(path, tones, light_from=(-0.5, -0.75))
    with pen.inside(path):
        for index in range(1, tips * 2, 2):
            start = edge[index]
            origin = (x + (start[0] - x) * 0.35, top + (bottom - top) * 0.45)
            pen.stroke(pen.curve(origin, mix(origin, start, 0.6), start), tones.ink, 0.6, 0.6)
        for _ in range(round(reach * 0.9)):
            progress = pen.random.uniform(0.35, 0.95)
            offset = pen.random.uniform(-0.8, 0.35) * reach * progress
            mark = (x + offset, top + (bottom - top) * progress)
            pen.stroke(pen.line(mark, (mark[0] + offset * 0.07 - 0.4, mark[1] + 1.8)), mix(tones.light, WHITE, 0.15), 0.55, 0.7)
        if snow:
            for index in range(0, len(edge), 2):
                tip = edge[index]
                if tip[0] > x + reach * 0.55:
                    continue
                anchor = mix((x, top), tip, 0.72)
                pen.fill(pen.ellipse(anchor[0], anchor[1], reach * 0.17, 1.7), rgb("eaf4ff"), 0.95)
            pen.fill(pen.ellipse(x, top + 1.5, 2.6, 3.4), rgb("f4faff"), 0.95)


def pine(pen, leaves, bark, snow=False):
    is_large = pen.width > 45
    x = pen.width / 2 - 0.5
    bottom = pen.height - 6
    pen.shadow(x, bottom, pen.width * 0.42, 4.6)
    trunk(pen, x, bottom, bottom - 16, 4.6 if is_large else 3.4, bark)
    count = 6 if is_large else 5
    crown_top, crown_bottom = 2.5, bottom - (9 if is_large else 7)
    reach = pen.width * 0.46
    for index in reversed(range(count)):
        progress = (index + 1) / count
        tier_bottom = crown_top + (crown_bottom - crown_top) * progress ** 0.92
        tier_top = crown_top + (crown_bottom - crown_top) * max(0, progress - 0.36) ** 0.96
        shade = 1 - progress
        tones = Ramp(mix(leaves.dark, leaves.base, shade * 0.25), mix(leaves.base, leaves.light, shade * 0.2), leaves.light)
        pine_tier(pen, x, tier_top, tier_bottom, reach * (0.3 + 0.7 * progress), tones, snow)


def grow_branch(pen, x, y, angle, length, width, depth, branches):
    points = [(x, y)]
    for _ in range(3):
        angle += pen.random.uniform(-0.28, 0.28)
        x += math.cos(angle) * length / 3
        y += math.sin(angle) * length / 3
        points.append((x, y))
    end_width = max(0.7, width * 0.56)
    branches.append((points, width, end_width))
    if depth == 0:
        return
    for side in (-1, 1):
        turn = side * pen.random.uniform(0.45, 0.8)
        grow_branch(pen, x, y, angle * 0.75 - math.pi / 2 * 0.25 + turn, length * pen.random.uniform(0.62, 0.8), end_width, depth - 1, branches)


def dead_tree(pen, bark):
    pen.shadow(24, 95, 17, 4)
    branches = []
    grow_branch(pen, 24.4, 60, -math.pi / 2, 22, 5.4, 2, branches)
    grow_branch(pen, 23, 62, -math.pi * 0.8, 13, 3, 1, branches)
    grow_branch(pen, 26, 56, -math.pi * 0.2, 13, 3, 1, branches)
    left = min(point[0] for points, _, _ in branches for point in points)
    right = max(point[0] for points, _, _ in branches for point in points)
    top = min(point[1] for points, _, _ in branches for point in points)

    def fit(point):
        scale_x = min(1, 21 / max(24.5 - left, right - 24.5))
        scale_y = min(1, 57 / (62 - top))
        return 24.5 + (point[0] - 24.5) * scale_x, 62 + (point[1] - 62) * scale_y

    fitted = [([fit(point) for point in points], start, end) for points, start, end in reversed(branches)]
    for points, start_width, end_width in fitted:
        pen.limb_outline(points, start_width, end_width, bark, 0.9)
    trunk(pen, 24, 95, 56, 6.6, bark, 0.4)
    for points, start_width, end_width in fitted:
        pen.limb_body(points, start_width, end_width, bark)
    pen.fill(pen.ellipse(24.2, 72, 1.5, 2.4), bark.ink, 0.9)


ROCK_SHAPE = ((0.06, 0.8), (0.1, 0.44), (0.3, 0.12), (0.56, 0.05), (0.8, 0.26), (0.95, 0.58), (0.92, 0.86), (0.6, 0.96), (0.22, 0.94))
ROCK_LIGHT = ((0.12, 0.46), (0.3, 0.12), (0.56, 0.05), (0.66, 0.22), (0.5, 0.46), (0.26, 0.55))
ROCK_DARK = ((0.66, 0.22), (0.8, 0.26), (0.95, 0.58), (0.92, 0.86), (0.6, 0.96), (0.56, 0.66), (0.5, 0.46))
TALL_SHAPE = ((0.06, 0.88), (0.08, 0.62), (0.22, 0.42), (0.24, 0.18), (0.44, 0.03), (0.64, 0.08), (0.78, 0.3), (0.8, 0.52), (0.95, 0.72), (0.94, 0.92), (0.5, 0.98))
TALL_LIGHT = ((0.24, 0.18), (0.44, 0.03), (0.6, 0.12), (0.52, 0.34), (0.4, 0.42), (0.24, 0.42))
TALL_DARK = ((0.6, 0.12), (0.64, 0.08), (0.78, 0.3), (0.8, 0.52), (0.95, 0.72), (0.94, 0.92), (0.5, 0.98), (0.58, 0.7), (0.52, 0.34))


def rock(pen, tones, cap=None):
    is_tall = pen.height > 40
    width, height = pen.width - 3, pen.height - 5
    shapes = (TALL_SHAPE, TALL_LIGHT, TALL_DARK) if is_tall else (ROCK_SHAPE, ROCK_LIGHT, ROCK_DARK)
    body, light, dark = [[(1.5 + x * width, 1 + y * height) for x, y in shape] for shape in shapes]
    pen.shadow(pen.width / 2 + 0.5, pen.height - 4, pen.width * 0.52, 3.6)
    outline = pen.soft_polygon(2.6, *body)
    pen.paint(outline, tones)
    with pen.inside(outline):
        pen.paint(pen.soft_polygon(1.2, *dark), Ramp(mix(tones.dark, INK, 0.3), tones.dark, mix(tones.dark, tones.base, 0.45)), outline=0)
        pen.paint(pen.soft_polygon(1.2, *light), Ramp(tones.base, mix(tones.base, tones.light, 0.6), mix(tones.light, WHITE, 0.22)), outline=0)
        pen.stroke(pen.line(*light[1:4]), mix(tones.light, WHITE, 0.5), 0.6, 0.7)
        for start, bend, end in (((0.3, 0.62), (0.38, 0.72), (0.34, 0.86)), ((0.66, 0.5), (0.72, 0.6), (0.7, 0.74))):
            place = [(1.5 + x * width, 1 + y * height) for x, y in (start, bend, end)]
            pen.stroke(pen.line(*place), tones.ink, 0.6, 0.65)
        if cap is not None:
            draw_cap(pen, body, width, height, cap)


def draw_cap(pen, body, width, height, cap):
    top = min(point[1] for point in body)
    points = [(-2, top - 4), (pen.width + 2, top - 4)]
    for index in range(9):
        x = pen.width + 2 - (pen.width + 4) * index / 8
        points.append((x, top + height * 0.24 + (2.2 if index % 2 else -0.6) + abs(x - pen.width * 0.45) * 0.34))
    pen.paint(pen.blob(*points), cap, outline=0.5)


def crystal(pen, tones):
    width, height = pen.width, pen.height
    pen.shadow(width / 2, height - 1.6, width * 0.6, 1.8)
    pen.glow(width / 2, height * 0.55, height * 0.55, tones.base, 0.35)
    if height > 22:
        prisms = [(width * 0.38, height * 0.4, 2.6, -0.16), (width * 0.68, height * 0.32, 2.4, 0.2), (width * 0.5, height * 0.88, 4.6, 0.03)]
    else:
        prisms = [(width * 0.4, height * 0.4, 2, -0.12), (width * 0.55, height * 0.82, 3.2, 0.05)]
    for x, length, thickness, lean in prisms:
        prism(pen, x, height - 1.6, length, thickness, lean, tones)


def prism(pen, x, bottom, length, thickness, lean, tones):
    half = thickness / 2
    with pen.moved(x, bottom, lean):
        body = pen.polygon((-half * 0.8, 0), (-half, -length * 0.72), (half * 0.1, -length), (half, -length * 0.68), (half * 0.8, 0))
        pen.paint(body, tones, outline=0.8, light_from=(-1, -0.4))
        pen.fill(pen.polygon((half * 0.1, -length), (half, -length * 0.68), (half * 0.8, 0), (half * 0.15, 0)), tones.dark, 0.75)
        pen.fill(pen.polygon((-half, -length * 0.72), (half * 0.1, -length), (-half * 0.1, -length * 0.62)), mix(tones.light, WHITE, 0.6), 0.9)
        pen.stroke(pen.line((-half * 0.45, -length * 0.55), (-half * 0.4, -length * 0.15)), WHITE, 0.35, 0.8)


def pebbles(pen, tones, count=3):
    width, height = pen.width, pen.height
    pen.shadow(width / 2, height * 0.74, width * 0.5, height * 0.26)
    layout = [(0.36, 0.5, 0.3), (0.72, 0.62, 0.21), (0.16, 0.74, 0.13)][:count]
    for x, y, size in layout:
        radius = size * min(width, height * 1.5)
        points = [(x * width + math.cos(math.tau * index / 7 + x) * radius * pen.random.uniform(0.85, 1.12),
                   y * height + math.sin(math.tau * index / 7 + x) * radius * 0.72 * pen.random.uniform(0.85, 1.1)) for index in range(7)]
        pen.paint(pen.blob(*points), tones, outline=0.7)
        pen.stroke(pen.curve((x * width - radius * 0.5, y * height - radius * 0.25), (x * width - radius * 0.1, y * height - radius * 0.45)),
                   mix(tones.light, WHITE, 0.4), 0.45, 0.8)


def fern(pen, tones):
    base = (pen.width / 2, pen.height - 1.5)
    pen.shadow(base[0], base[1] - 0.4, 6, 1.6)
    for lean, reach in ((-0.95, 0.6), (0.95, 0.6), (-0.5, 0.84), (0.5, 0.84), (0, 1)):
        length = (pen.height - 3.5) * reach
        tip = (base[0] + lean * pen.width * 0.42, base[1] - length)
        bend = (base[0] + lean * pen.width * 0.16, base[1] - length * 0.62)
        steps = Pen.trace([base, bend, tip], 7)
        for grow, color in ((1.0, tones.ink), (0, None)):
            for index in range(2, len(steps)):
                size = 3.1 * (1 - index / len(steps) * 0.75) * reach
                for side in (-1, 1):
                    start = steps[index]
                    end = (start[0] + side * size, start[1] - size * 0.45)
                    shade = color or (tones.light if side < 0 else tones.base)
                    pen.stroke(pen.line(start, end), shade, 1.15 + grow)
        pen.stroke(pen.curve(base, bend, tip), tones.dark, 0.5)


def reeds(pen, tones):
    base_y = pen.height - 1.6
    pen.shadow(pen.width / 2, base_y, 6, 1.6)
    head = ramp("7a4a2a")
    for x, lean, length, has_head in ((4, -2.4, 12, False), (11, 2.6, 13, False), (6, -0.8, 18, True), (9.4, 1.1, 16.5, True), (7.6, 0.3, 11, False)):
        tip = (x + lean, base_y - length)
        path = pen.curve((x, base_y), (x + lean * 0.3, base_y - length * 0.55), tip)
        pen.stroke(path, tones.ink, 1.9)
        pen.stroke(path, tones.base if x % 2 else tones.light, 0.95)
        if has_head:
            pen.paint(pen.ellipse(tip[0], tip[1] + 1.6, 1.05, 2.5), head, outline=0.6)


def sprout(pen, tones, leaf_count):
    width, height = pen.width, pen.height
    base = (width / 2, height - 0.8)
    crown = (width / 2, height * 0.42)
    pen.shadow(base[0], base[1] - 0.2, width * 0.34, 1)
    pen.stroke(pen.curve(base, (base[0] + 0.5, height * 0.7), crown), tones.ink, 1.5)
    pen.stroke(pen.curve(base, (base[0] + 0.5, height * 0.7), crown), tones.base, 0.7)
    radius = width * (0.24 if leaf_count > 2 else 0.25)
    for index in range(leaf_count):
        angle = -math.pi / 2 + math.tau * index / leaf_count if leaf_count > 2 else (-math.pi * 0.85, -math.pi * 0.15)[index]
        with pen.moved(crown[0] + math.cos(angle) * radius, crown[1] + math.sin(angle) * radius * 0.85, angle + math.pi / 2):
            shape = pen.blob((0, radius * 0.95), (-radius * 0.85, 0), (-radius * 0.45, -radius * 0.8), (0, -radius * 0.5), (radius * 0.45, -radius * 0.8), (radius * 0.85, 0))
            pen.paint(shape, tones, outline=0.6)
            pen.stroke(pen.line((0, radius * 0.7), (0, -radius * 0.2)), mix(tones.light, WHITE, 0.3), 0.35, 0.8)


def leafy_plant(pen, tones):
    base = (pen.width / 2, pen.height - 2)
    pen.shadow(base[0], base[1], 6.5, 1.8)
    for angle, length in ((-2.75, 6.6), (-0.4, 6.6), (-2.2, 8.6), (-0.95, 8.6), (-1.57, 10.6)):
        with pen.moved(base[0], base[1], angle):
            pen.paint(pen.blob((0, 0), (length * 0.4, -1.9), (length, 0), (length * 0.4, 1.9)), tones, outline=0.7)
            pen.stroke(pen.line((length * 0.12, 0), (length * 0.82, 0)), tones.dark, 0.4, 0.8)


def flower(pen, petals, heart):
    x, y = pen.width / 2, pen.height / 2 - 0.3
    pen.shadow(x + 0.2, y + 1.6, 2.8, 1.2, 0.4)
    reach, size = min(pen.width, pen.height) * 0.24, min(pen.width, pen.height) * 0.19
    for grow, color in ((0.45, petals.ink), (0, petals.base)):
        for index in range(5):
            angle = math.tau * index / 5 - math.pi / 2
            pen.fill(pen.ellipse(x + math.cos(angle) * reach, y + math.sin(angle) * reach, size + grow, size + grow), color)
    for index in range(5):
        angle = math.tau * index / 5 - math.pi / 2
        pen.fill(pen.ellipse(x + math.cos(angle) * reach - 0.2, y + math.sin(angle) * reach - 0.25, size * 0.5, size * 0.5), petals.light)
    pen.paint(pen.ellipse(x, y, size * 0.72, size * 0.72), heart, outline=0.25)


def mushroom(pen, cap):
    x = pen.width / 2
    stem = ramp("e8dcc4")
    pen.shadow(x, pen.height - 1.1, 3, 0.9)
    pen.paint(pen.box(x - 1.1, 4, 2.2, 4, 0.8), stem, outline=0.55)
    top = pen.blob((x - 3.2, 4.7), (x - 2.6, 2), (x, 0.9), (x + 2.6, 2), (x + 3.2, 4.7), (x, 5.2))
    pen.paint(top, cap, outline=0.6)
    for spot_x, spot_y, size in ((-1.3, 2.7, 0.55), (0.7, 2, 0.5), (1.7, 3.6, 0.42)):
        pen.fill(pen.ellipse(x + spot_x, spot_y, size, size * 0.8), WHITE, 0.9)


def snow_tuft(pen):
    snow = Ramp(rgb("9fb6d6"), rgb("dbe8f7"), WHITE)
    pen.shadow(4, 5.8, 3.8, 1)
    pen.paint(pen.blob((0.9, 5.6), (1.5, 3), (3.4, 1.4), (5.6, 2.2), (7.1, 5.4), (4, 6)), snow, mix(rgb("5a7096"), INK, 0.1), 0.5)


def shell(pen):
    tones = ramp("eec3a4")
    pen.shadow(4, 5.7, 3.4, 1)
    pen.paint(pen.blob((1.1, 3.6), (2, 1.5), (4, 0.9), (6, 1.5), (6.9, 3.6), (4.6, 5.8), (3.4, 5.8)), tones, outline=0.6)
    for x in (2.2, 3.2, 4, 4.8, 5.8):
        pen.stroke(pen.line((4, 5.6), (x, 1.9)), tones.dark, 0.3, 0.9)


def log(pen, bark):
    width, height = pen.width, pen.height
    pen.shadow(width / 2, height - 2.4, width * 0.5, 2.2)
    top, bottom = 3.4, height - 3
    pen.limb([(20, 6), (22.5, 2.6), (22, 1.2)], 1.8, 1.1, bark, 0.8)
    body = pen.box(2.6, top, width - 6, bottom - top, 3)
    pen.paint(body, bark, light_from=(0, -1))
    with pen.inside(body):
        for y in (5.2, 7.2, 9):
            pen.stroke(pen.curve((6, y), (13, y + 0.7), (20, y - 0.3), (25, y + 0.4)), bark.dark, 0.6, 0.8)
        pen.stroke(pen.line((6, top + 0.9), (22, top + 0.9)), bark.light, 0.7, 0.7)
    end = Ramp(mix(bark.base, rgb("c89a60"), 0.4), mix(bark.light, rgb("e0b880"), 0.6), mix(bark.light, rgb("f4d8a4"), 0.75))
    middle = (top + bottom) / 2
    pen.paint(pen.ellipse(width - 4.4, middle, 2.6, (bottom - top) / 2), end, bark.ink)
    for scale in (0.62, 0.28):
        pen.stroke(pen.ellipse(width - 4.4, middle, 2.6 * scale, (bottom - top) / 2 * scale), bark.dark, 0.4)


def stump(pen, bark):
    pen.shadow(7, 15.4, 7, 2)
    body = pen.blob((2.2, 4), (11.8, 4), (11.6, 11), (13.2, 15), (8.6, 14.6), (7, 16), (5, 14.6), (0.9, 15), (2.5, 11))
    pen.paint(body, bark, light_from=(-1, 0))
    with pen.inside(body):
        for x in (4.4, 7, 9.6):
            pen.stroke(pen.line((x, 5), (x + 0.3, 14)), bark.dark, 0.6, 0.8)
    end = Ramp(mix(bark.base, rgb("c89a60"), 0.4), mix(bark.light, rgb("e0b880"), 0.6), mix(bark.light, rgb("f4d8a4"), 0.75))
    pen.paint(pen.ellipse(7, 4, 5, 2.4), end, bark.ink, 0.9)
    for scale in (0.62, 0.28):
        pen.stroke(pen.ellipse(7, 4, 5 * scale, 2.4 * scale), bark.dark, 0.4)


def sticks(pen, bark):
    pen.shadow(11.5, 8, 10.5, 2.6, 0.25)
    for points, width in ((((2, 8.6), (10, 6.4), (20.6, 7.4)), 1.5), (((4, 3.8), (11, 7), (18.6, 10)), 1.4), (((7, 10), (12, 6), (17, 2.4)), 1.3)):
        pen.limb(points, width, width * 0.6, bark, 0.6)
    pen.limb([(12, 6), (14.6, 5.4), (16.4, 6)], 0.8, 0.5, bark, 0.5)


def firepit(pen, stone):
    wood = ramp("5a3826")
    pen.shadow(14, 20, 13.5, 4)
    pen.glow(14, 14, 13, rgb("ff8a30"), 0.4)
    for index in range(9):
        angle = math.pi + math.pi * index / 8
        ring_stone(pen, 14 + math.cos(angle) * 10.4, 17 + math.sin(angle) * 4.6, stone)
    pen.limb([(6.6, 18.6), (14, 15.4), (20.6, 11.6)], 2.6, 2.2, wood, 0.8)
    pen.limb([(21.4, 18.6), (14, 15.4), (7.6, 11.6)], 2.6, 2.2, wood, 0.8)
    flame(pen, 14, 17, 1.1)
    for index in range(8):
        angle = math.pi * (index + 0.5) / 8
        ring_stone(pen, 14 + math.cos(angle) * 10.4, 17 + math.sin(angle) * 4.6, stone)


def ring_stone(pen, x, y, tones):
    pen.paint(pen.ellipse(x, y, 2.5, 1.9), tones, outline=0.7)


def flame(pen, x, y, size):
    for color, scale in ((rgb("d8401c"), 1.0), (rgb("ff8a24"), 0.76), (rgb("ffd050"), 0.5), (rgb("fff4c0"), 0.24)):
        reach = size * scale
        pen.fill(pen.blob((x, y), (x - 4.4 * reach, y - 3 * reach), (x - 2.6 * reach, y - 7.6 * reach), (x - 0.4 * reach, y - 13 * reach),
                          (x + 1.6 * reach, y - 8.4 * reach), (x + 4 * reach, y - 5 * reach), (x + 3 * reach, y - 0.8 * reach)), color)


def embers(pen):
    pen.glow(3.5, 2.2, 3.4, rgb("ff7020"), 0.7)
    for x, y, size in ((2, 2.4, 1.15), (4.6, 1.8, 1.0), (5.4, 3, 0.6)):
        pen.paint(pen.ellipse(x, y, size, size * 0.72), Ramp(rgb("8a2010"), rgb("ff7a24"), rgb("ffe08a")), outline=0.4)


def skull(pen, tones):
    pen.shadow(8.5, 11.8, 8, 2)
    head = pen.blob((2, 6.4), (3.4, 2.4), (8, 0.9), (13, 2.2), (15, 6.4), (13.4, 9.6), (11.6, 10.2), (11.2, 12.4), (6, 12.4), (5.4, 10.2), (3, 9.4))
    pen.paint(head, tones, outline=0.9)
    hollow = mix(tones.ink, INK, 0.5)
    pen.fill(pen.ellipse(6, 6.8, 1.9, 2.1), hollow)
    pen.fill(pen.ellipse(11.2, 6.8, 1.8, 2.1), hollow)
    pen.fill(pen.polygon((8.6, 8.4), (7.8, 10), (9.4, 10)), hollow)
    for x in (7.2, 8.6, 10):
        pen.stroke(pen.line((x, 10.9), (x, 12.2)), hollow, 0.45)
    pen.stroke(pen.curve((4, 3.9), (6, 2.4), (8.6, 2)), WHITE, 0.6, 0.6)
