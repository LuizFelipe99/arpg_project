import math

import cairocffi as cairo

from nature import flame
from pen import INK, WHITE, Ramp, mix, ramp, rgb
from ruins import GOLD, STEEL, WOOD

CENTER = 48


def shingle_plane(pen, tones, outline, slope, side, snow):
    pen.paint(outline, tones, light_from=(-0.3 * side - 0.4, -0.8))
    with pen.inside(outline):
        pen.context.save()
        pen.context.transform(cairo.Matrix(1, side * slope, 0, 1, CENTER, 0))
        for row in range(-1, 18):
            y = row * 5.2
            shift = 3 if row % 2 else 0
            for column in range(-1, 10):
                x = side * (column * 6 + shift)
                tone = pen.random.uniform(-0.12, 0.12)
                color = mix(tones.base, tones.light if tone > 0 else tones.dark, abs(tone) * 3.4)
                left, right = sorted((x, x + side * 6))
                tile = pen.blob_tile(left, y, right - left, 6.4)
                pen.fill(tile, color, 0.6)
                pen.stroke(tile, tones.ink, 0.55, 0.75)
                pen.stroke(pen.line((left + 1.2, y + 1), (left + 1.2, y + 3.8)), tones.light, 0.45, 0.5)
        pen.context.restore()
        if snow:
            for index in range(5):
                x = CENTER + side * (6 + index * 9.5)
                pen.fill(pen.ellipse(x, index * 9.5 * slope + 15, 6.5, 2.6), WHITE, 0.75)


def timber(pen, tones, *points, width=3.0):
    for index in range(len(points) - 1):
        start, end = points[index], points[index + 1]
        pen.stroke(pen.line(start, end), tones.ink, width + 1.6)
    for index in range(len(points) - 1):
        start, end = points[index], points[index + 1]
        pen.stroke(pen.line(start, end), tones.base, width)
        offset = (-0.8, 0) if abs(start[0] - end[0]) < abs(start[1] - end[1]) else (0, -0.8)
        pen.stroke(pen.line((start[0] + offset[0], start[1] + offset[1]), (end[0] + offset[0], end[1] + offset[1])), tones.light, 0.7, 0.8)


def window(pen, x, y, wood, glass, flowers):
    pen.paint(pen.box(x, y, 15, 15, 1.4), wood, outline=0.9)
    pen.paint(pen.box(x + 2, y + 2, 11, 11, 0.8), glass, outline=0.6)
    pen.fill(pen.polygon((x + 3, y + 7), (x + 7.5, y + 2.4), (x + 9.4, y + 2.4), (x + 3, y + 9)), WHITE, 0.35)
    for path in (pen.line((x + 7.5, y + 2), (x + 7.5, y + 13)), pen.line((x + 2, y + 7.5), (x + 13, y + 7.5))):
        pen.stroke(path, wood.ink, 2.2)
        pen.stroke(path, wood.base, 1.1)
    for index in range(6):
        pen.paint(pen.ellipse(x + 1 + index * 2.6, y + 14.6 - index % 2 * 0.7, 1.8, 1.6), ramp("4f8a3a") if flowers else wood, outline=0.4)
        if flowers and index % 2:
            pen.fill(pen.ellipse(x + 1 + index * 2.6, y + 13.4, 1, 1), flowers)
    pen.paint(pen.box(x - 0.6, y + 15.2, 16.2, 3.4, 0.8), wood, outline=0.8)


def door(pen, x, bottom, wood):
    frame = pen.blob_arch(x - 9, bottom - 28, 18, 28)
    pen.paint(frame, ramp("8a8492"), outline=1)
    leaf = pen.blob_arch(x - 6.6, bottom - 25, 13.2, 25)
    pen.paint(leaf, wood, outline=0.9)
    with pen.inside(leaf):
        for offset in (-3.3, 0, 3.3):
            pen.stroke(pen.line((x + offset, bottom - 26), (x + offset, bottom)), wood.ink, 0.6, 0.85)
        for y in (bottom - 18.5, bottom - 6.5):
            pen.stroke(pen.line((x - 7, y), (x + 3, y)), INK, 2.6)
            pen.stroke(pen.line((x - 7, y), (x + 2.8, y)), STEEL.base, 1.3)
    pen.paint(pen.ellipse(x + 4.3, bottom - 12, 1.1, 1.1), GOLD, outline=0.5)


def lantern(pen, x, y):
    pen.stroke(pen.line((x, y - 3.4), (x, y - 1)), INK, 1)
    pen.glow(x, y + 1.6, 8, rgb("ffc860"), 0.55)
    pen.paint(pen.box(x - 1.7, y - 0.8, 3.4, 4.8, 0.7), Ramp(rgb("f0962c"), rgb("ffd060"), rgb("fff6c8")), INK, 0.8)
    pen.stroke(pen.line((x, y - 0.6), (x, y + 3.8)), INK, 0.4)


def awning(pen, left, top, width, tones, stripes):
    pen.paint(pen.soft_polygon(0.6, (left + 2, top), (left + width - 2, top), (left + width, top + 8), (left, top + 8)), tones, outline=1)
    count = 8
    size = width / count
    for index in range(count):
        color = tones if index % 2 else stripes
        x = left + index * size
        shade = 2 * (1 - index / count * 2) if count else 0
        panel = pen.polygon((x + shade * 0.5, top), (x + size + shade * 0.5 - 4 / count, top), (x + size, top + 8), (x, top + 8))
        pen.fill(panel, color.base, 0.9)
        pen.paint(pen.scallop(x, top + 7.6, size, 3.8), color, tones.ink, 0.6)
    pen.stroke(pen.line((left + 2, top + 0.8), (left + width - 2, top + 0.8)), WHITE, 0.6, 0.35)


def house(pen, roof, walls, wood, glass, has_chimney, snow, flowers):
    peak = 7 if has_chimney else 4
    bottom = pen.height - 6
    slope = 1.02
    eave = peak + 46 * slope
    pen.shadow(CENTER, bottom, 48, 6)
    stone = ramp("8a8492")
    if has_chimney:
        chimney(pen, 68, 1.6, 14, 42, stone, snow)
    body = pen.polygon((7, eave + 8), (CENTER, peak + 18), (89, eave + 8), (89, bottom), (7, bottom))
    pen.paint(body, walls, wood.ink, 1.2, light_from=(-0.3, -0.9))
    with pen.inside(body):
        for x, y in ((20, eave + 14), (74, eave + 20), (40, eave + 1), (62, eave - 6)):
            pen.stroke(pen.curve((x, y), (x + 3, y + 0.8), (x + 6, y)), walls.dark, 0.6, 0.6)
    middle = eave + 9
    timber(pen, wood, (CENTER - 13, middle), (CENTER - 13, peak + 34))
    timber(pen, wood, (CENTER + 13, middle), (CENTER + 13, peak + 34))
    timber(pen, wood, (CENTER, middle), (CENTER, peak + 22))
    timber(pen, wood, (8, middle), (88, middle), width=3.8)
    for x in (9, 87):
        timber(pen, wood, (x, middle), (x, bottom - 3), width=3.8)
    foundation(pen, bottom, stone)
    base = bottom - 8
    floor = base - 36
    for x in (CENTER - 13, CENTER + 13):
        timber(pen, wood, (x, middle + 2), (x, floor), width=2.6)
    timber(pen, wood, (10, floor), (86, floor), width=3.4)
    timber(pen, wood, (CENTER - 11, floor - 2), (CENTER, middle + 4), (CENTER + 11, floor - 2), width=2.2)
    for left in (15, 66):
        window(pen, left, middle + 4, wood, glass, None)
    for left in (13.5, 67.5):
        window(pen, left, base - 23, wood, glass, flowers)
    door(pen, CENTER, bottom - 0.5, wood)
    cloth = Ramp(rgb("b9a990"), rgb("f0e6d0"), rgb("fffaf0"))
    awning(pen, CENTER - 17, base - 34, 34, roof, cloth)
    lantern(pen, CENTER + 14.5, base - 14)
    for side in (-1, 1):
        plane = pen.soft_polygon(
            1.2, (CENTER, peak - 2), (CENTER + side * 47, eave), (CENTER + side * 47, eave + 19), (CENTER, peak + 21))
        shingle_plane(pen, roof, plane, slope, side, snow)
        timber(pen, wood, (CENTER, peak + 21), (CENTER + side * 46.6, eave + 18.6), width=2.6)
    pen.paint(pen.box(CENTER - 2.4, peak - 3, 4.8, 24, 1.6), roof, outline=1)
    if snow:
        snow_ridge(pen, peak, eave)


def snow_ridge(pen, peak, eave):
    snow = Ramp(rgb("a9bfde"), rgb("e8f1fb"), WHITE)
    for side in (-1, 1):
        points = [(CENTER, peak - 4), (CENTER + side * 47.4, eave - 2.4)]
        for index in range(9):
            progress = 1 - index / 8
            points.append((CENTER + side * 47.4 * progress, peak + (eave - peak) * progress + (5.4 if index % 2 else 2)))
        pen.paint(pen.soft_polygon(2.2, *points), snow, rgb("4a5f86"), 0.7)


def chimney(pen, left, top, width, height, stone, snow):
    pen.paint(pen.box(left, top + 3, width, height, 0.6), stone, outline=1)
    with pen.inside(pen.box(left, top + 3, width, height, 0.6)):
        for row in range(10):
            for column in range(-1, 4):
                brick = pen.box(left + column * 5.4 + (row % 2) * 2.7, top + 4 + row * 4.2, 4.9, 3.7, 0.8)
                pen.fill(brick, mix(stone.base, stone.light if (row + column) % 3 else stone.dark, 0.35), 0.9)
                pen.stroke(brick, stone.ink, 0.45, 0.8)
    pen.paint(pen.box(left - 1.4, top, width + 2.8, 4, 0.8), Ramp(WHITE, WHITE, WHITE) if snow else stone, stone.ink, 0.9)


def foundation(pen, bottom, stone):
    pen.paint(pen.box(5.4, bottom - 8, 85.2, 8, 1), stone, outline=1.1)
    with pen.inside(pen.box(5.4, bottom - 8, 85.2, 8, 1)):
        for row in range(2):
            for column in range(-1, 11):
                width = 8.8
                block = pen.box(5.4 + column * width + (row % 2) * 4.4, bottom - 8 + row * 4, width - 0.7, 3.5, 1.2)
                pen.paint(block, Ramp(stone.dark, mix(stone.base, stone.dark, pen.random.uniform(0, 0.35)), stone.light), outline=0.35)


def face(pen, x, y, skin, hair, hood, blinks):
    pen.paint(pen.blob((x - 7.6, y + 2), (x - 6.6, y - 5.4), (x, y - 8.6), (x + 6.6, y - 5.4), (x + 7.6, y + 2), (x + 6, y + 7.4), (x - 6, y + 7.4)), hair, outline=1)
    pen.paint(pen.blob((x - 5.4, y - 0.6), (x - 4.6, y + 4), (x, y + 6), (x + 4.6, y + 4), (x + 5.4, y - 0.6), (x, y - 4)), skin, outline=0.7)
    for side in (-1, 1):
        if blinks:
            pen.stroke(pen.curve((x + side * 2.3 - 0.9, y + 1.1), (x + side * 2.3, y + 1.6), (x + side * 2.3 + 0.9, y + 1.1)), INK, 0.6)
        else:
            pen.fill(pen.ellipse(x + side * 2.3, y + 1, 1.05, 1.45), WHITE)
            pen.fill(pen.ellipse(x + side * 2.2, y + 1.2, 0.72, 1.1), rgb("3a5a4a"))
            pen.fill(pen.ellipse(x + side * 2.2 - 0.25, y + 0.7, 0.28, 0.3), WHITE)
        pen.stroke(pen.line((x + side * 1.4, y - 1.2), (x + side * 3.3, y - 1.4)), hair.dark, 0.55)
        pen.fill(pen.ellipse(x + side * 3.6, y + 3, 0.9, 0.55), rgb("f0907a"), 0.55)
    pen.stroke(pen.curve((x - 1.2, y + 3.6), (x, y + 4.2), (x + 1.2, y + 3.6)), rgb("8a3a34"), 0.5)
    fringe = pen.blob((x - 6.4, y + 0.4), (x - 6, y - 5), (x, y - 8), (x + 6, y - 5), (x + 6.4, y + 0.4), (x + 3.4, y - 2.4), (x + 0.6, y - 1.2), (x - 2, y - 2.8), (x - 4.4, y - 0.8))
    pen.paint(fringe, hood or hair, outline=0.5)


def vendor(pen, x, counter_top, frame, clothes, hair, hood):
    lift = (0, 0.35, 0.5, 0.2)[frame]
    skin = Ramp(rgb("c98a66"), rgb("f0c09a"), rgb("ffe0c4"))
    y = counter_top - 11.4 - lift
    pen.paint(pen.blob((x - 8, counter_top + 2), (x - 7.4, y + 9), (x - 3, y + 6.4), (x + 3, y + 6.4), (x + 7.4, y + 9), (x + 8, counter_top + 2)), clothes, outline=1)
    face(pen, x, y, skin, hair, hood, frame == 2)
    for side in (-1, 1):
        pen.paint(pen.ellipse(x + side * 6, counter_top - 0.6, 1.9, 1.5), skin, outline=0.7)


def counter(pen, left, top, width, height, wood):
    pen.paint(pen.box(left + 2, top + 3, width - 4, height - 3, 1), wood, outline=1.1)
    with pen.inside(pen.box(left + 2, top + 3, width - 4, height - 3, 1)):
        count = 6
        for index in range(1, count):
            x = left + 2 + (width - 4) * index / count
            pen.stroke(pen.line((x, top + 3), (x, top + height)), wood.ink, 0.7, 0.8)
            pen.stroke(pen.line((x + 0.8, top + 7), (x + 0.8, top + height - 3)), wood.light, 0.4, 0.5)
        pen.fill(pen.box(left, top + 3, width, 2.6, 0), INK, 0.3)
    for x in (left + 3.4, left + width - 3.4):
        pen.paint(pen.box(x - 2.2, top + 3, 4.4, height - 2, 0.8), Ramp(mix(wood.dark, INK, 0.2), wood.dark, wood.base), outline=0.9)
    pen.paint(pen.box(left - 1, top, width + 2, 4, 1.2), Ramp(wood.base, wood.light, mix(wood.light, WHITE, 0.3)), wood.ink, 1.1)


def sack(pen, x, bottom):
    cloth = ramp("c8a878")
    pen.shadow(x, bottom, 8, 2)
    pen.paint(pen.blob((x - 6.4, bottom - 1), (x - 6.6, bottom - 7), (x - 3, bottom - 11), (x + 3, bottom - 11), (x + 6.6, bottom - 7), (x + 6.4, bottom - 1), (x, bottom + 0.6)), cloth, outline=1)
    pen.paint(pen.ellipse(x, bottom - 11, 3.9, 1.9), Ramp(cloth.dark, cloth.light, cloth.light), cloth.ink, 0.8)
    for offset in (-1.6, 0.2, 1.8):
        pen.paint(pen.ellipse(x + offset, bottom - 11.6, 1.4, 1), GOLD, outline=0.45)
    pen.stroke(pen.curve((x - 3.6, bottom - 8.8), (x, bottom - 7.8), (x + 3.6, bottom - 8.8)), rgb("8a4a2a"), 1)


def potted_plant(pen, x, bottom):
    leaves = ramp("4f9a3e")
    pen.shadow(x, bottom, 8, 2)
    for angle, length in ((-2.7, 9), (-0.45, 9), (-2.25, 12), (-0.9, 12), (-1.57, 14.6), (-1.95, 10), (-1.2, 10)):
        with pen.moved(x, bottom - 9.6, angle):
            pen.paint(pen.blob((0, 0), (length * 0.45, -2.2), (length, 0), (length * 0.45, 2.2)), leaves, outline=0.8)
            pen.stroke(pen.line((1.6, 0), (length * 0.82, 0)), leaves.dark, 0.45, 0.8)
    pot = ramp("b8683c")
    pen.paint(pen.soft_polygon(1, (x - 5.6, bottom - 9), (x + 5.6, bottom - 9), (x + 4.2, bottom), (x - 4.2, bottom)), pot, outline=1)
    pen.paint(pen.box(x - 6.4, bottom - 10.8, 12.8, 3.2, 0.9), pot, outline=0.9)


def bottle(pen, x, bottom, color):
    tones = ramp(color)
    pen.paint(pen.box(x - 0.9, bottom - 6.4, 1.8, 3, 0.3), Ramp(rgb("9fb0c0"), rgb("d8e4ec"), WHITE), INK, 0.5)
    pen.paint(pen.ellipse(x, bottom - 2.3, 2.6, 2.4), tones, outline=0.65)
    pen.fill(pen.ellipse(x - 0.9, bottom - 3.1, 0.7, 0.8), WHITE, 0.8)
    pen.paint(pen.box(x - 1.1, bottom - 7.5, 2.2, 1.4, 0.4), WOOD, outline=0.4)


def stand_scene(pen, frame, wood):
    pen.shadow(42, 58.4, 28, 3.6)
    sack(pen, 8.6, 58.4)
    potted_plant(pen, 74.6, 58.4)


def merchant(pen, frame):
    wood = ramp("a8683c")
    stand_scene(pen, frame, wood)
    vendor(pen, 42, 36, frame, ramp("3f7f88"), ramp("4a3430"), None)
    counter(pen, 20, 36, 44, 22, wood)
    bottle(pen, 26, 37.4, "e23a3a")
    bottle(pen, 31.6, 37.4, "e23a3a")
    bottle(pen, 58, 37.4, "3a82ea")
    bottle(pen, 52.4, 37.4, "f0b830")
    emblem = pen.ellipse(42, 48.6, 4.6, 4.6)
    pen.paint(emblem, GOLD, outline=0.8)
    pen.paint(pen.ellipse(42, 49.6, 1.8, 1.7), ramp("e23a3a"), outline=0.5)
    pen.paint(pen.box(41.3, 46, 1.4, 2.4, 0.2), ramp("e23a3a"), outline=0.4)


def hunter(pen, frame):
    wood = ramp("7a5a40")
    stand_scene(pen, frame, wood)
    vendor(pen, 42, 36, frame, ramp("5a7a3a"), ramp("8a4a2a"), ramp("3f6a34"))
    counter(pen, 20, 36, 44, 22, wood)
    parchment = Ramp(rgb("c8a870"), rgb("f0dcae"), rgb("fff4d8"))
    pen.paint(pen.box(36, 42.4, 12, 13, 0.8), parchment, outline=0.8)
    for y in (45.4, 47.6, 49.8):
        pen.stroke(pen.line((38, y), (45.6, y)), rgb("6a4a34"), 0.7)
    pen.paint(pen.ellipse(45, 52.8, 1.5, 1.5), ramp("c83030"), outline=0.4)
    pen.limb([(23, 35), (28, 34), (33, 34.6)], 1.3, 0.9, ramp("9a6a3c"), 0.6)
    pen.paint(pen.polygon((33, 32.8), (37, 34.6), (33, 36.4)), STEEL, outline=0.5)
    bottle(pen, 57.6, 37.4, "8a5ad8")


def market(pen, frame):
    wood = ramp("a8683c")
    stand_scene(pen, frame, wood)
    for x in (21, 63):
        pen.paint(pen.box(x - 1.5, 8, 3, 32, 0.6), wood, outline=0.9, light_from=(-1, 0))
    vendor(pen, 42, 36, frame, ramp("7a4a9a"), ramp("b85a2c"), None)
    counter(pen, 20, 36, 44, 22, wood)
    for x, y in ((26, 35.6), (29.6, 35.6), (27.8, 33.6)):
        pen.paint(pen.ellipse(x, y, 2.2, 1.3), GOLD, outline=0.55)
    pen.paint(pen.blob((53.6, 36), (53.6, 31.6), (57.4, 29.4), (61.2, 31.6), (61.2, 36)), STEEL, outline=0.8)
    pen.fill(pen.box(55.2, 32.8, 4.6, 1.4, 0.3), INK)
    pen.stroke(pen.line((57.4, 29.8), (57.4, 35.8)), GOLD.base, 0.8)
    cloth = ramp("3a62b8")
    pen.paint(pen.soft_polygon(0.4, (37, 39.4), (47, 39.4), (47, 54), (42, 57), (37, 54)), cloth, outline=0.8)
    pen.paint(pen.ellipse(42, 47, 2.9, 2.9), GOLD, outline=0.6)
    awning(pen, 15, 1.6, 54, cloth, Ramp(rgb("b9a990"), rgb("f0e6d0"), rgb("fffaf0")))


def workbench(pen):
    wood = ramp("a8683c")
    pen.shadow(36.5, 51.4, 36, 4)
    pen.paint(pen.box(4, 5, 65, 28, 1.6), Ramp(mix(wood.dark, INK, 0.25), wood.dark, wood.base), outline=1.1)
    with pen.inside(pen.box(4, 5, 65, 28, 1.6)):
        for y in (12, 19, 26):
            pen.stroke(pen.line((4, y), (69, y)), INK, 0.6, 0.5)
    pen.paint(pen.box(2.4, 2.6, 68, 4, 1), wood, outline=1)
    hammer(pen, 11, 10)
    saw(pen, 19, 11)
    tongs(pen, 38, 10)
    chisel(pen, 45.6, 10, "c83a34")
    chisel(pen, 50, 10, "3a72c8")
    pen.paint(pen.box(54.6, 17.4, 12.4, 2, 0.5), wood, outline=0.6)
    bottle(pen, 57.6, 17.8, "e23a3a")
    bottle(pen, 63.4, 17.8, "4fae4a")
    pen.paint(pen.box(5, 34, 63, 17, 1), wood, outline=1.1)
    for left in (8, 28.4, 48.8):
        pen.paint(pen.box(left, 37.6, 16.4, 10, 0.8), Ramp(wood.dark, mix(wood.base, wood.dark, 0.35), wood.base), outline=0.7)
        pen.paint(pen.ellipse(left + 8.2, 42.6, 1.5, 1.2), GOLD, outline=0.5)
    pen.paint(pen.box(1.4, 29.6, 70, 5.4, 1.4), Ramp(wood.base, wood.light, mix(wood.light, WHITE, 0.3)), wood.ink, 1.1)
    anvil(pen, 20, 30.6)
    paper = Ramp(rgb("7a96b8"), rgb("aac8e8"), rgb("dcecfa"))
    pen.paint(pen.soft_polygon(0.4, (42, 30.4), (56, 30.4), (57.6, 34), (41, 34)), paper, outline=0.6)
    pen.stroke(pen.line((45, 32), (52.6, 32)), WHITE, 0.5)
    pen.paint(pen.box(60, 26, 6, 5.4, 0.6), ramp("77707a"), outline=0.8)
    pen.glow(63, 25.4, 6, rgb("ff8a30"), 0.5)
    flame(pen, 63, 27, 0.42)


def hammer(pen, x, y):
    pen.paint(pen.box(x - 0.8, y + 2, 1.6, 14, 0.5), WOOD, outline=0.6)
    pen.paint(pen.box(x - 4, y - 0.6, 8, 4.4, 0.8), STEEL, outline=0.7)


def saw(pen, x, y):
    points = [(x + 5, y), (x + 13, y + 11.6)] + [
        (x + 13 - index * 0.95 - (1.1 if index % 2 else 0), y + 11.6 - index * 1.05 + (1.1 if index % 2 else 0)) for index in range(1, 9)]
    pen.paint(pen.polygon(*points, (x + 2.6, y + 2)), STEEL, outline=0.6)
    pen.paint(pen.blob((x + 1.4, y - 1.8), (x + 6.4, y - 1.4), (x + 5.6, y + 2.4), (x + 1.8, y + 3)), WOOD, outline=0.7)


def tongs(pen, x, y):
    for side in (-1, 1):
        pen.limb([(x + side * 2.4, y), (x + side * 2.2, y + 3.4), (x - side * 0.4, y + 6.4), (x - side * 2.4, y + 15.4)], 1.3, 1, STEEL, 0.6)
    pen.paint(pen.ellipse(x, y + 6, 1, 1), GOLD, outline=0.4)


def chisel(pen, x, y, handle):
    pen.paint(pen.box(x - 0.7, y + 5.6, 1.4, 8.6, 0.2), STEEL, outline=0.55)
    pen.paint(pen.box(x - 1.3, y, 2.6, 6.2, 0.9), ramp(handle), outline=0.6)


def anvil(pen, x, bottom):
    iron = Ramp(rgb("34363f"), rgb("5e626e"), rgb("a8aebc"))
    shape = pen.soft_polygon(
        0.8, (x - 8.6, bottom - 9.4), (x + 7.6, bottom - 9.4), (x + 7.6, bottom - 5.6), (x + 2.8, bottom - 4.4),
        (x + 5, bottom), (x - 5, bottom), (x - 2.8, bottom - 4.4), (x - 5, bottom - 6))
    pen.paint(shape, iron, outline=0.9)
    pen.stroke(pen.line((x - 6.6, bottom - 8.6), (x + 6.8, bottom - 8.6)), WHITE, 0.5, 0.5)


def fountain(pen):
    stone = ramp("8d8ba4")
    water = Ramp(rgb("2a72c8"), rgb("4fb0f2"), rgb("c4f0ff"))
    pen.shadow(20, 27.6, 20, 4)
    pen.paint(pen.blob((1.4, 18), (2.6, 25.6), (11, 29.4), (20, 30), (29, 29.4), (37.4, 25.6), (38.6, 18)), stone, outline=1)
    with pen.inside(pen.blob((1.4, 18), (2.6, 25.6), (11, 29.4), (20, 30), (29, 29.4), (37.4, 25.6), (38.6, 18))):
        for x, bend in ((7, -1.6), (13.4, -0.8), (20, 0), (26.6, 0.8), (33, 1.6)):
            pen.stroke(pen.curve((x + bend * 0.6, 20), (x, 25), (x - bend * 0.3, 30)), stone.ink, 0.6, 0.8)
        pen.stroke(pen.curve((2, 24.4), (10, 27), (20, 27.6), (30, 27), (38, 24.4)), stone.ink, 0.5, 0.7)
    pen.paint(pen.ellipse(20, 18.4, 18.8, 7), Ramp(stone.base, stone.light, mix(stone.light, WHITE, 0.4)), stone.ink, 0.9)
    pen.paint(pen.ellipse(20, 18.8, 16, 5.4), water, stone.ink, 0.6, light_from=(0, 0.9))
    for x, y, reach in ((11, 20, 3), (28.4, 20.4, 3.4), (20, 22.4, 4)):
        pen.stroke(pen.curve((x - reach, y), (x, y + 0.8), (x + reach, y)), WHITE, 0.5, 0.75)
    pen.paint(pen.soft_polygon(0.8, (18, 6), (22, 6), (22.6, 18.6), (17.4, 18.6)), stone, outline=0.8, light_from=(-1, 0))
    pen.paint(pen.blob((11.8, 5), (14.4, 8.6), (20, 9.8), (25.6, 8.6), (28.2, 5)), stone, outline=0.8)
    pen.paint(pen.ellipse(20, 5, 8.2, 2.5), water, stone.ink, 0.8)
    for side in (-1, 1):
        path = pen.curve((20 + side * 7.4, 5.4), (20 + side * 9.6, 9.6), (20 + side * 10, 18))
        pen.stroke(path, water.base, 1.9, 0.9)
        pen.stroke(path, WHITE, 0.8, 0.85)
        pen.stroke(pen.ellipse(20 + side * 10, 18.6, 2.6, 0.9), WHITE, 0.5, 0.8)
    pen.paint(pen.blob((18.6, 4.8), (19, 2), (20, 1), (21, 2), (21.4, 4.8)), water, outline=0.4)


def waypoint(pen, is_active):
    stone = ramp("77748c") if is_active else ramp("6e6b76")
    light = rgb("8af0ff") if is_active else mix(stone.dark, stone.base, 0.3)
    pen.shadow(17, 12.6, 17, 8.4, 0.4)
    pen.paint(pen.blob((0.9, 9.5), (1.6, 13.6), (9, 18.8), (17, 19.8), (25, 18.8), (32.4, 13.6), (33.1, 9.5)), Ramp(mix(stone.dark, INK, 0.2), stone.dark, stone.base), outline=0.8)
    pen.paint(pen.ellipse(17, 9.5, 15.9, 8.3), stone, outline=0.8)
    pen.paint(pen.ellipse(17, 9.5, 13.2, 6.7), Ramp(mix(stone.dark, INK, 0.15), stone.dark, stone.base), outline=0.4, light_from=(0.4, 0.8))
    if is_active:
        pen.context.save()
        pen.context.translate(17, 9.5)
        pen.context.scale(1, 0.52)
        pen.glow(0, 0, 14, rgb("4fd8ff"), 0.75)
        pen.context.restore()
    pen.stroke(pen.ellipse(17, 9.5, 11.2, 5.6), light, 0.9)
    pen.stroke(pen.ellipse(17, 9.5, 5, 2.5), light, 0.9)
    for index in range(8):
        angle = math.tau * index / 8 + math.pi / 8
        start = (17 + math.cos(angle) * 6.4, 9.5 + math.sin(angle) * 3.2)
        end = (17 + math.cos(angle) * 9.6, 9.5 + math.sin(angle) * 4.8)
        pen.stroke(pen.line(start, end), light, 0.9)
    pen.fill(pen.polygon((17, 7.4), (19.6, 9.5), (17, 11.6), (14.4, 9.5)), WHITE if is_active else light)


def stash(pen):
    wood = ramp("a8652f")
    pen.shadow(14, 21.8, 14, 2.6)
    pen.paint(pen.box(2, 10.6, 24, 11, 1), wood, outline=1)
    with pen.inside(pen.box(2, 10.6, 24, 11, 1)):
        for y in (14.4, 18):
            pen.stroke(pen.line((2, y), (26, y)), wood.ink, 0.6, 0.8)
    lid = pen.blob((1.6, 10.8), (1.8, 5.4), (6, 2), (14, 1.2), (22, 2), (26.2, 5.4), (26.4, 10.8), (14, 11.2))
    pen.paint(lid, wood, outline=1)
    with pen.inside(lid):
        for y in (5, 8):
            pen.stroke(pen.curve((1, y + 1), (14, y), (27, y + 1)), wood.ink, 0.6, 0.7)
    for left in (4.4, 20):
        pen.paint(pen.box(left, 2, 3.6, 20, 0.6), GOLD, outline=0.7, light_from=(-1, -0.2))
        for y in (5, 13.4, 19):
            pen.fill(pen.ellipse(left + 1.8, y, 0.6, 0.6), GOLD.dark)
    pen.paint(pen.box(1.4, 9.4, 25.2, 2.6, 0.6), GOLD, outline=0.7)
    pen.paint(pen.box(10.8, 8, 6.4, 7.4, 1.2), GOLD, outline=0.8)
    pen.fill(pen.ellipse(14, 11, 1.1, 1.1), INK)
    pen.fill(pen.polygon((13.5, 11), (14.5, 11), (14.9, 13.6), (13.1, 13.6)), INK)


def training_dummy(pen):
    straw = ramp("d8a850")
    pen.shadow(9, 23.4, 8, 1.8)
    pen.paint(pen.box(7.9, 15, 2.2, 8, 0.4), WOOD, outline=0.7)
    pen.paint(pen.soft_polygon(0.6, (4, 23.8), (5.4, 21.6), (12.6, 21.6), (14, 23.8)), WOOD, outline=0.7)
    pen.paint(pen.box(1.4, 9.2, 15.2, 2.4, 0.8), WOOD, outline=0.7)
    for side in (-1, 1):
        pen.paint(pen.blob((9 + side * 7.8, 8.4), (9 + side * 5.6, 8.8), (9 + side * 5.6, 12), (9 + side * 7.8, 12.6)), straw, outline=0.6)
    pen.paint(pen.blob((4.8, 9), (9, 7.6), (13.2, 9), (13, 15.6), (11.4, 18.6), (6.6, 18.6), (5, 15.6)), straw, outline=0.9)
    for color, radius in ((WHITE, 3.5), (rgb("d83a34"), 2.6), (WHITE, 1.7), (rgb("d83a34"), 0.85)):
        pen.fill(pen.ellipse(9, 13, radius, radius), color)
    pen.stroke(pen.ellipse(9, 13, 3.5, 3.5), straw.ink, 0.5)
    pen.paint(pen.ellipse(9, 4.4, 3.8, 3.7), straw, outline=0.9)
    for x in (7.5, 10.5):
        for start, end in (((x - 0.7, 3.4), (x + 0.7, 4.8)), ((x + 0.7, 3.4), (x - 0.7, 4.8))):
            pen.stroke(pen.line(start, end), INK, 0.5)
    pen.stroke(pen.curve((7.4, 6.2), (9, 5.8), (10.6, 6.2)), INK, 0.5)
    pen.stroke(pen.curve((5.8, 7.8), (9, 8.6), (12.2, 7.8)), rgb("a83a30"), 1.2)


def torch(pen):
    pen.glow(8, 5, 7.4, rgb("ff9a30"), 0.5)
    pen.paint(pen.soft_polygon(0.4, (6.9, 8.4), (9.1, 8.4), (8.6, 15), (7.4, 15)), WOOD, outline=0.7)
    pen.paint(pen.soft_polygon(0.5, (5.4, 7), (10.6, 7), (9.7, 9.8), (6.3, 9.8)), STEEL, outline=0.7)
    flame(pen, 8, 7.6, 0.54)


def cave(pen):
    stone = ramp("8a6048")
    pen.shadow(24, 38, 24, 3, 0.4)
    mound = pen.blob((1.6, 39), (3, 22), (9.6, 9), (24, 1.8), (38.4, 9), (45, 22), (46.4, 39))
    pen.paint(mound, stone, outline=1.2)
    with pen.inside(mound):
        for index in range(9):
            angle = math.pi + math.pi * index / 8
            with pen.moved(24 + math.cos(angle) * 18, 37 + math.sin(angle) * 28, angle + math.pi / 2):
                pen.paint(pen.box(-5.2, -5.4, 10.4, 10.4, 2.4), Ramp(stone.dark, mix(stone.base, stone.dark, pen.random.uniform(0, 0.4)), stone.light), outline=0.8)
    mouth = pen.blob((10.6, 39.4), (11.6, 24), (17, 15.6), (24, 13), (31, 15.6), (36.4, 24), (37.4, 39.4))
    pen.paint(mouth, Ramp(rgb("5a1c10"), rgb("22100e"), rgb("0c0608")), INK, 1)
    with pen.inside(mouth):
        pen.glow(24, 41, 17, rgb("ff8a24"), 0.95)
        pen.glow(24, 42, 9, rgb("ffe27a"), 0.95)
        for x, length in ((14.6, 6), (18.6, 9), (23.4, 7), (28, 10), (32.4, 6.4)):
            top = 14.4 + abs(x - 24) * 0.75 - 2
            pen.paint(pen.polygon((x - 1.9, top), (x + 1.9, top), (x, top + length)), stone, outline=0.7)


def gate(pen, stone, light):
    pen.shadow(24, 38, 24, 2.8, 0.4)
    inner = pen.blob_arch(12, 11, 24, 28)
    pen.paint(pen.box(8, 9, 32, 30, 0.6), Ramp(mix(stone.dark, INK, 0.45), mix(stone.dark, INK, 0.3), stone.dark), stone.ink, 0.8)
    pen.paint(inner, light, stone.ink, 0.8, light_from=(0, 0))
    with pen.inside(inner):
        pen.glow(24, 27, 14, WHITE, 0.7)
        for index in range(3):
            points = [(24 + math.cos(turn * 0.7 + index * 2.1) * turn * 1.25, 27 + math.sin(turn * 0.7 + index * 2.1) * turn * 1.5) for turn in range(1, 11)]
            pen.stroke(pen.curve(*points), WHITE if index % 2 else light.dark, 1.1, 0.75)
    for left in (4, 36.4):
        pen.paint(pen.box(left, 10, 7.6, 27, 0.6), stone, outline=0.9, light_from=(-1, 0))
        for offset in (2.4, 5):
            pen.stroke(pen.line((left + offset, 14), (left + offset, 33)), stone.dark, 0.6, 0.9)
        for top in (9.4, 34.4):
            pen.paint(pen.box(left - 1, top, 9.6, 3.4, 0.7), stone, outline=0.8)
    pen.paint(pen.box(1.4, 36.6, 45.2, 3, 0.7), stone, outline=0.8)
    pen.paint(pen.soft_polygon(0.8, (1.4, 9.6), (24, 1.2), (46.6, 9.6)), stone, outline=1)
    pen.paint(pen.polygon((24, 3.6), (26.4, 6.2), (24, 8.8), (21.6, 6.2)), light, outline=0.6)


def lava_pool(pen):
    crust = ramp("5a4a4c")
    lava = Ramp(rgb("e8501c"), rgb("ff9a2c"), rgb("ffe27a"))
    rim = ((2, 17), (7, 8), (20, 3), (36, 2.4), (52, 5), (61, 12), (62, 20), (54, 28), (40, 31.4), (22, 31.6), (8, 26.6))
    pen.paint(pen.blob(*rim), crust, outline=1)
    inner = pen.blob(*[(32 + (x - 32) * 0.86, 17 + (y - 17) * 0.78) for x, y in rim])
    pen.paint(inner, lava, INK, 0.8, light_from=(0, 0.6))
    with pen.inside(inner):
        for x, y, width in ((16, 12, 5), (30, 21, 6), (46, 13, 5.4), (42, 24, 4), (20, 22, 3.6)):
            pen.fill(pen.blob((x - width, y), (x, y - width * 0.42), (x + width, y + 0.4), (x, y + width * 0.45)), rgb("8a2410"), 0.8)
            pen.stroke(pen.curve((x - width, y - 0.6), (x, y - width * 0.55), (x + width, y - 0.2)), rgb("fff0a8"), 0.7, 0.9)
