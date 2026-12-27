import math

from brush import darker, ellipse, lighter, rgb, smooth

GOLD = rgb("e8b13f")
LEAVES = (rgb("6fa23f"), rgb("4f8a39"), rgb("8dbb4b"))


def star(center, width, height, points=4, depth=0.35):
    outline = []
    for index in range(points * 2):
        angle = index * math.pi / points - math.pi / 2
        reach = 1 if index % 2 == 0 else depth
        outline.append((center[0] + math.cos(angle) * width * reach, center[1] + math.sin(angle) * height * reach))
    return outline


def draw_emblem(details, kind, color, center, scale, is_large):
    x, y = center
    size = 17 if is_large else 11
    if kind == "sun":
        details.patch(star(center, size * scale, size, 8, 0.6), darker(color, 0.7))
        details.patch(star(center, size * 0.82 * scale, size * 0.82, 8, 0.6), color)
        details.patch(ellipse(center, size * 0.4 * scale, size * 0.4), lighter(color, 0.6))
    if kind == "gem":
        details.patch(star(center, size * scale, size * 1.3, 2, 0.75), darker(color, 0.7))
        details.patch(star(center, size * 0.7 * scale, size * 0.95, 2, 0.75), color)
    if kind == "disc":
        details.patch(ellipse(center, size * 0.8 * scale, size * 0.8), color)
    if kind == "stars":
        for offset_x, offset_y, reach in ((0, 0, 8), (-17, 17, 5), (18, 12, 6), (-11, -18, 4), (13, 30, 5), (-20, 38, 6)):
            details.patch(star((x + offset_x * scale, y + offset_y), reach * scale, reach), color)
    if kind == "rune":
        for points in (star(center, size * scale, size, 2, 0.7), [(x, y - size * 1.7), (x, y + size * 1.7)], [(x - size * 1.5 * scale, y), (x + size * 1.5 * scale, y)]):
            details.line([*points, points[0]], color, 3)
    if kind == "branch":
        for points in ([(0, 40), (0, -14)], [(0, 24), (-15, 8), (-17, -4)], [(0, 10), (13, -4), (15, -16)]):
            details.line(smooth([(x + offset_x * scale, y + offset_y) for offset_x, offset_y in points], 5, False), color, 4)


def draw_pattern(details, kind, color, center, width, top, bottom):
    row = 0
    height = top + 10
    while height < bottom + 6 and kind in ("lacquer", "scales"):
        if kind == "lacquer":
            details.line([(center - width, height), (center + width, height)], darker(color, 0.55), 3.4)
        for index in range(-4, 5):
            x = center + (index + (row % 2) / 2) * 12
            if kind == "lacquer":
                details.line([(center + index * 12, height + 3), (center + index * 12, height + 7)], rgb("e6cf9a"), 3)
            else:
                details.line(smooth([(x - 6, height - 3), (x, height + 4), (x + 6, height - 3)], 4, False), darker(color, 0.45), 2.6, 0.8)
        height += 12
        row += 1


def draw_mantle(brush, kind, skin, turn, center, width, top):
    if kind == "collar":
        _draw_collar(brush, skin, turn, center, width, top)
    if kind in ("leaves", "feathers"):
        _draw_fringe_mantle(brush, kind, skin, center, width, top)
    if kind == "crystals":
        _draw_crystals(brush, skin, turn, center, width, top)


def _draw_collar(brush, skin, turn, center, width, top):
    cloth = lighter(skin.coat, 0.1)
    collar = [(center - width * 0.6, top - 8), (center + width * 0.6, top - 8), (center + width + 5, top + 14), (center, top + 30), (center - width - 5, top + 14)]
    edge = smooth([(center - width - 6, top + 12), (center, top + 27), (center + width + 6, top + 12)], 6, False)
    brush.shape(smooth(collar, 6), cloth, lambda details: details.line(edge, skin.trim, 5))
    if turn.face.facing() > 0.2:
        moon = turn.face.at(center, width * 0.8)
        brush.shape(ellipse((moon, top + 17), 8 * max(0.6, turn.face.facing()), 8), rgb("ffe08a"), outline=3)


def _draw_fringe_mantle(brush, kind, skin, center, width, top):
    tones = LEAVES if kind == "leaves" else (skin.accent, darker(skin.accent, 0.35), lighter(skin.accent, 0.12))
    length = 20 if kind == "leaves" else 26
    for row in range(2):
        count = 7 - row
        for index in range(count):
            ratio = index / (count - 1) * 2 - 1
            x, y = center + ratio * (width + 6 - row * 7), top + 4 - row * 9 + (1 - abs(ratio)) * 5
            lean = ratio * 8
            leaf = [(x - 8, y), (x, y - 6), (x + 8, y), (x + 5 + lean, y + length * 0.65), (x + lean, y + length), (x - 5 + lean, y + length * 0.65)]
            brush.shape(smooth(leaf, 4), tones[(index + row) % 3], outline=3)


def _draw_crystals(brush, skin, turn, center, width, top):
    for angle in (-90, 90):
        reach = turn.at(0, 1, angle)
        if abs(reach) < 0.2:
            continue
        for length, rise in ((52, 10), (38, 30)):
            root = center + reach * width * 0.75
            shard = [(root, top - 3), (root + reach * length * 0.55, top - rise - 5), (root + reach * length, top - rise - 6), (root + reach * length * 0.6, top + 5 - rise * 0.4), (root, top + 11)]
            brush.shape(shard, skin.trim, outline=3.6)
