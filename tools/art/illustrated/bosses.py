import math

from boss_pose import CENTER, GROUND
from pen import INK, WHITE, Ramp, mix, ramp, rgb

EMBER = Ramp(rgb("d8481a"), rgb("ff9a2e"), rgb("ffe9a0"))
BONE = ramp("e6d6b4")
TAU = math.tau


class Figure:
    def __init__(self, pen, pose):
        self.pen, self.pose = pen, pose
        self.top = pose.rise

    def side_points(self, side, *points):
        return tuple((CENTER + side * x, y) for x, y in points)

    def mirrored(self, tones, outline, *points):
        for side in (-1, 1):
            self.pen.paint(self.pen.blob(*self.side_points(side, *points)), tones, outline=outline)

    def body(self, tones, half_points, outline=1.0):
        left = [(CENTER - x, y) for x, y in half_points]
        right = [(CENTER + x, y) for x, y in reversed(half_points)]
        shape = self.pen.blob(*left, *right)
        self.pen.paint(shape, tones, outline=outline)
        return shape

    def glowing_eyes(self, y, gap, color, width=1.5, height=1.0, slant=0.5):
        for side in (-1, 1):
            x = CENTER + side * gap
            self.pen.glow(x, y, width * 2.6, color, 0.55)
            self.pen.fill(self.pen.polygon(
                (x - side * width, y + height * 0.5), (x - side * width * 0.6, y + height), (x + side * width, y + height * 0.4),
                (x + side * width, y - height * slant - 0.4)), mix(color, WHITE, 0.45))

    def gem(self, x, y, radius, tones, strength=0.6):
        self.pen.glow(x, y, radius * (2.2 + 0.7 * self.pose.glow), tones.base, strength * (0.5 + 0.5 * self.pose.glow))
        self.pen.paint(self.pen.polygon(
            (x, y - radius * 1.25), (x + radius, y - radius * 0.2), (x + radius * 0.55, y + radius), (x - radius * 0.55, y + radius),
            (x - radius, y - radius * 0.2)), tones, outline=0.55)
        self.pen.fill(self.pen.polygon(
            (x, y - radius), (x + radius * 0.35, y - radius * 0.15), (x - radius * 0.2, y + radius * 0.3), (x - radius * 0.6, y - radius * 0.2)),
            WHITE, 0.45)

    def legs(self, tones, gap, width, height, foot, stride=2.4):
        for side in (-1, 1):
            raised = max(0.0, self.pose.step * side) * stride
            x = CENTER + side * gap
            top = GROUND - height + self.top * 0.4
            self.pen.paint(self.pen.box(x - width / 2, top, width, height - raised, 1.2), tones, outline=0.95)
            self.pen.paint(self.pen.blob(
                (x - width * 0.62, GROUND - 2.6 - raised), (x + width * 0.62, GROUND - 2.6 - raised),
                (x + width * 0.75 + side * 0.4, GROUND - 0.3 - raised), (x - width * 0.75 + side * 0.4, GROUND - 0.3 - raised)),
                foot, outline=0.9)

    def arm(self, side, shoulder, reach, widths, tones, fist, lift=11.0, drop=5.0):
        swing = -self.pose.step * side * 2.0
        x, y = CENTER + side * shoulder[0], shoulder[1] + self.top
        hand_x = x + side * (reach[0] - self.pose.lift * 1.5 - self.pose.slam * 3.0)
        hand_y = y + reach[1] - self.pose.lift * (reach[1] + lift) + self.pose.slam * drop + swing
        elbow = (x + side * (reach[0] * 0.85 + self.pose.lift * 1.6), (y + hand_y) / 2)
        self.pen.limb([(x, y), elbow, (hand_x, hand_y)], widths[0], widths[1], tones, 0.95)
        fist(hand_x, hand_y, side)

    def cracks(self, color, *lines):
        for points in lines:
            self.pen.stroke(self.pen.line(*points), mix(color, INK, 0.45), 1.15, 0.9)
            self.pen.stroke(self.pen.line(*points), mix(color, WHITE, 0.25 * self.pose.glow), 0.55, 0.75 + 0.25 * self.pose.glow)


def draw_ember_devourer(pen, pose):
    figure = Figure(pen, pose)
    hide, dark, top = ramp("8e2a1c"), ramp("5a1a18"), figure.top
    figure.legs(dark, 5.4, 6.4, 7, dark)

    def claw(x, y, side):
        pen.paint(pen.ellipse(x, y, 3.3, 3.1), hide, outline=0.95)
        for offset in (-2.0, 0.0, 2.0):
            pen.paint(pen.polygon((x + offset - 0.8, y + 2.0), (x + offset + 0.8, y + 2.0), (x + offset * 1.15, y + 5.0)), BONE, outline=0.5)

    for side in (-1, 1):
        figure.arm(side, (9.8, 24), (4.6, 10), (6.4, 4.8), hide, claw)
    for side in (-1, 1):
        horn = pen.blob(*figure.side_points(
            side, (4.6, 16 + top), (8.4, 14.6 + top), (13.0, 9.0 + top), (14.6, 3.6 + top), (11.4, 6.4 + top), (7.6, 10.4 + top), (4.0, 12.6 + top)))
        pen.paint(horn, BONE, outline=0.95)
        with pen.inside(horn):
            for step in range(3):
                x = CENTER + side * (8 + step * 1.9)
                pen.stroke(pen.line((x - side * 1.4, 14 - step * 2.2 + top), (x + side * 1.2, 11.4 - step * 2.4 + top)), BONE.dark, 0.6, 0.6)
    shape = figure.body(hide, [(4.6, 11.4 + top), (8.6, 15.4 + top), (11.6, 23.6 + top), (12.4, 33.6 + top * 0.6), (9.0, 40.8), (3.6, 41.8)], 1.15)
    with pen.inside(shape):
        pen.fill(pen.ellipse(CENTER, 35 + top * 0.7, 9.2, 8.6), ramp("b8502a").base, 0.75)
        for y in (30.4, 33.8, 37.2):
            pen.stroke(pen.curve((CENTER - 9, y + top), (CENTER, y + 1.8 + top), (CENTER + 9, y + top)), dark.dark, 0.5, 0.35)
    figure.gem(CENTER, 33.4 + top * 0.7, 3.4, EMBER)
    figure.cracks(EMBER.base, [(16.4, 27 + top), (18.4, 29.4 + top), (17.6, 31.6 + top)], [(31.6, 27 + top), (29.4, 29.8 + top), (30.4, 32 + top)],
                  [(17.6, 37.4), (19.4, 39.2)], [(30.4, 37.4), (28.6, 39.2)])
    brow = pen.blob((15.4, 14.4 + top), (24, 12.2 + top), (32.6, 14.4 + top), (31.4, 17.6 + top), (24, 18.4 + top), (16.6, 17.6 + top))
    pen.paint(brow, dark, outline=0.7)
    figure.glowing_eyes(18.2 + top, 4.0, rgb("ffc23a"), 1.9, 1.3, 0.9)
    mouth_height = 4.2 + pose.jaw * 3.4
    mouth = pen.blob((16.6, 21 + top), (24, 20.4 + top), (31.4, 21 + top), (30.4, 21 + mouth_height + top), (24, 22 + mouth_height + top), (17.6, 21 + mouth_height + top))
    pen.paint(mouth, Ramp(rgb("3a0a08"), rgb("7a1c0c"), rgb("ff8a2a")), outline=0.8, light_from=(0, 0.8))
    with pen.inside(mouth):
        pen.glow(CENTER, 23 + mouth_height + top, 7, EMBER.base, 0.5 + 0.5 * pose.jaw)
        for x in (18.6, 21.2, 24, 26.8, 29.4):
            pen.fill(pen.polygon((x - 1.2, 20 + top), (x + 1.2, 20 + top), (x, 23.6 + top)), BONE.light)
            pen.fill(pen.polygon((x - 1.1, 22.6 + mouth_height + top), (x + 1.1, 22.6 + mouth_height + top), (x, 19.6 + mouth_height + top)), BONE.base)


def draw_forge_heart(pen, pose):
    figure = Figure(pen, pose)
    steel, iron, brass, top = ramp("66748c"), ramp("414a5e"), ramp("c98a3a"), figure.top
    figure.legs(iron, 5.6, 6.6, 9, steel)
    for side in (-1, 1):
        x = CENTER + side * 8.6
        pen.paint(pen.box(x - 1.9, 7.4 + top, 3.8, 9, 0.6), iron, outline=0.9)
        pen.paint(pen.box(x - 2.5, 6.4 + top, 5.0, 2.4, 0.6), brass, outline=0.8)
        pen.glow(x, 6 + top, 3.4 + pose.glow, EMBER.base, 0.55)
        pen.fill(pen.blob((x - 1.5, 6.6 + top), (x - 0.6, 3.6 - pose.glow * 1.6 + top), (x + 0.5, 4.8 + top), (x + 1.4, 6.6 + top)), EMBER.base)

    def hammer(x, y, side):
        pen.paint(pen.box(x - 4.2, y - 3.2, 8.4, 7.2, 1.2), steel, outline=1.0)
        pen.paint(pen.box(x - 4.2, y + 1.2, 8.4, 2.0, 0.4), brass, outline=0.55)
        pen.fill(pen.ellipse(x - 1.8, y - 1.2, 1.2, 0.8), WHITE, 0.3)

    for side in (-1, 1):
        figure.arm(side, (11.4, 21.6), (3.6, 12.4), (5.6, 4.8), iron, hammer, lift=12)
    figure.body(steel, [(7.4, 16.6 + top), (11.6, 18.6 + top), (12.2, 27 + top), (10.4, 36.4 + top * 0.5), (5, 38.6)], 1.15)
    for side in (-1, 1):
        pen.paint(pen.blob(*figure.side_points(side, (7.6, 16.6 + top), (12.4, 14.8 + top), (16.4, 18.4 + top), (15.8, 23 + top), (10, 21.8 + top))), brass, outline=1.0)
        pen.fill(pen.ellipse(CENTER + side * 12.2, 19 + top, 0.85, 0.85), brass.dark)
    pen.paint(pen.box(CENTER - 10.2, 34 + top * 0.5, 20.4, 3, 0.8), brass, outline=0.8)
    pen.paint(pen.box(CENTER - 6.6, 21.8 + top, 13.2, 11, 1.6), iron, outline=0.9)
    furnace = pen.box(CENTER - 5, 23.2 + top, 10, 8.2, 1.2)
    pen.paint(furnace, Ramp(rgb("8a1c08"), rgb("ff7a1e"), rgb("ffe08a")), outline=0.5, light_from=(0, 0.9))
    pen.glow(CENTER, 28 + top, 9 + 2 * pose.glow, EMBER.base, 0.35 + 0.35 * pose.glow)
    for x in (-3, 0, 3):
        pen.paint(pen.box(CENTER + x - 0.7, 22.8 + top, 1.4, 9, 0.3), iron, outline=0.4)
    pen.paint(pen.soft_polygon(1.4, (CENTER - 6, 9 + top), (CENTER + 6, 9 + top), (CENTER + 6.8, 17.6 + top), (CENTER - 6.8, 17.6 + top)), steel, outline=1.05)
    pen.paint(pen.box(CENTER - 6.6, 8.2 + top, 13.2, 2.6, 0.8), brass, outline=0.75)
    pen.paint(pen.box(CENTER - 5, 11.8 + top, 10, 3, 0.8), Ramp(INK, INK, rgb("2a2430")), outline=0.35)
    figure.glowing_eyes(13.2 + top, 2.6, rgb("ffb03a"), 1.5, 0.8, 0.1)
    for x in (-3, -1, 1, 3):
        pen.stroke(pen.line((CENTER + x, 15.8 + top), (CENTER + x, 17 + top)), INK, 0.6)


def draw_gorrak(pen, pose):
    figure = Figure(pen, pose)
    stone, dark, moss, top = ramp("8a7f72"), ramp("5f564e"), ramp("6f9a3c"), figure.top
    core = Ramp(rgb("b86a1c"), rgb("ffb84a"), rgb("fff0b4"))
    figure.legs(dark, 5.8, 7.4, 8.4, stone)

    def boulder(x, y, side):
        pen.paint(pen.soft_polygon(1.6, (x - 4.6, y - 2), (x - 2, y - 4.4), (x + 3, y - 4), (x + 5, y - 0.4), (x + 3.6, y + 4), (x - 2.6, y + 4.4)), stone, outline=1.05)
        pen.stroke(pen.line((x - 2, y - 1.6), (x + 0.4, y + 0.4), (x - 0.4, y + 2.4)), stone.dark, 0.6, 0.8)

    for side in (-1, 1):
        figure.arm(side, (11.6, 21.4), (4.4, 13.2), (7.4, 6.2), dark, boulder, lift=11.5)
    shape = pen.soft_polygon(
        2.6, (13, 17 + top), (20, 13.6 + top), (28, 13.6 + top), (35, 17 + top), (37, 26 + top), (33, 38), (24, 40.6), (15, 38), (11, 26 + top))
    pen.paint(shape, stone, outline=1.2)
    with pen.inside(shape):
        for points in ([(13, 24), (19, 26), (21, 31), (18, 39)], [(35, 24), (30, 27), (28, 32), (31, 39)], [(19, 26), (24, 24), (30, 27)]):
            pen.stroke(pen.line(*[(x, y + top) for x, y in points]), stone.dark, 0.75, 0.8)
        pen.fill(pen.soft_polygon(1, (14, 18 + top), (21, 15 + top), (20, 22 + top), (14, 23 + top)), WHITE, 0.12)
    figure.gem(CENTER, 28.8 + top, 3.5, core)
    figure.cracks(core.base, [(20, 28 + top), (17, 26.4 + top), (15, 28 + top)], [(28, 28 + top), (31, 25.8 + top), (33, 27 + top)], [(24, 33 + top), (23, 36), (25, 38)])
    for side in (-1, 1):
        pen.paint(pen.soft_polygon(1.4, *figure.side_points(side, (7, 16.6 + top), (12, 12.8 + top), (17.4, 16.6 + top), (17, 22.4 + top), (10, 22.6 + top))), stone, outline=1.1)
        pen.paint(pen.blob(*figure.side_points(side, (7.4, 15.4 + top), (12, 11.8 + top), (17.2, 15.4 + top), (16.4, 18.4 + top), (13.4, 16.8 + top), (11.6, 19 + top), (9.4, 16.8 + top))), moss, outline=0.7)
        for x, y, radius in ((10.4, 13.8, 0.55), (13.6, 13.6, 0.45)):
            pen.fill(pen.ellipse(CENTER + side * x, y + top, radius, radius), rgb("e8f0a0"))
    pen.paint(pen.soft_polygon(1.8, (18, 10 + top), (21, 6.4 + top), (27, 6.4 + top), (30, 10 + top), (30.6, 16 + top), (24, 19 + top), (17.4, 16 + top)), stone, outline=1.1)
    pen.paint(pen.soft_polygon(0.8, (17, 10.6 + top), (24, 9.6 + top), (31, 10.6 + top), (30, 13 + top), (24, 12.4 + top), (18, 13 + top)), dark, outline=0.6)
    figure.glowing_eyes(13.8 + top, 3.0, rgb("ffcf5a"), 1.6, 0.9, 0.5)
    pen.stroke(pen.line((21, 17 + top), (24, 17.6 + top + pose.jaw), (27, 17 + top)), INK, 0.9)


def draw_gear(pen, x, y, radius, teeth, turn, tones, outline=0.7):
    points = []
    for index in range(teeth * 4):
        angle = turn + TAU * index / (teeth * 4)
        reach = radius if index % 4 in (0, 1) else radius * 0.82
        points.append((x + math.cos(angle) * reach, y + math.sin(angle) * reach))
    pen.paint(pen.polygon(*points), tones, outline=outline)


def draw_kaelthar(pen, pose):
    figure = Figure(pen, pose)
    gold, bronze, iron, top = ramp("d8a640"), ramp("93602c"), ramp("4c5064"), figure.top
    face = Ramp(rgb("cbb88c"), rgb("f6ecd0"), rgb("fffdf4"))
    draw_gear(pen, CENTER, 17 + top, 13.4, 14, pose.turn / 14, bronze, 0.9)
    pen.fill(pen.ellipse(CENTER, 17 + top, 8.6, 8.6), bronze.dark, 0.6)
    figure.legs(iron, 5.4, 5.6, 8.6, gold)

    def pincer(x, y, side):
        pen.paint(pen.ellipse(x, y, 3.0, 3.0), gold, outline=0.95)
        pen.fill(pen.ellipse(x, y, 1.1, 1.1), iron.dark)
        pen.paint(pen.polygon((x - 1.0, y + 2.4), (x + 1.0, y + 2.4), (x + side * 0.6, y + 9.4)), ramp("c8d0dc"), outline=0.6)

    for side in (-1, 1):
        figure.arm(side, (11, 22.4), (3.8, 9.8), (4.6, 3.8), iron, pincer, lift=13)
    figure.body(gold, [(6.6, 17.4 + top), (11, 19.4 + top), (11.4, 28 + top), (9.6, 36.8 + top * 0.5), (4.6, 38.8)], 1.15)
    for side in (-1, 1):
        pen.paint(pen.ellipse(CENTER + side * 11.6, 20.6 + top, 4.0, 3.8), bronze, outline=0.95)
        draw_gear(pen, CENTER + side * 11.6, 20.6 + top, 2.5, 8, side * pose.turn / 8, gold, 0.45)
    pen.paint(pen.ellipse(CENTER, 28 + top, 7.2, 7.2), bronze, outline=0.9)
    pen.paint(pen.ellipse(CENTER, 28 + top, 5.9, 5.9), face, outline=0.4)
    for index in range(12):
        angle = TAU * index / 12
        inner = 4.1 if index % 3 == 0 else 4.8
        pen.stroke(pen.line((CENTER + math.cos(angle) * inner, 28 + top + math.sin(angle) * inner),
                            (CENTER + math.cos(angle) * 5.4, 28 + top + math.sin(angle) * 5.4)), INK, 0.55)
    for reach, angle, width in ((4.4, pose.turn - TAU / 4, 0.8), (3.0, pose.turn / 4 + 0.6, 1.0)):
        pen.stroke(pen.line((CENTER, 28 + top), (CENTER + math.cos(angle) * reach, 28 + top + math.sin(angle) * reach)), INK, width)
    pen.stroke(pen.line((28.2, 23.4 + top), (26.4, 26 + top), (28.4, 28.4 + top), (27, 32.4 + top)), INK, 0.4, 0.7)
    pen.fill(pen.ellipse(CENTER, 28 + top, 1.0, 1.0), gold.dark)
    pen.paint(pen.polygon((CENTER - 1.6, 9 + top), (CENTER + 1.6, 9 + top), (CENTER, 2.6 + top)), gold, outline=0.8)
    pen.paint(pen.soft_polygon(1.6, (18, 9.4 + top), (21, 7.4 + top), (27, 7.4 + top), (30, 9.4 + top), (29.4, 17.8 + top), (18.6, 17.8 + top)), iron, outline=1.05)
    pen.paint(pen.box(17.4, 8.2 + top, 13.2, 2.4, 0.8), gold, outline=0.7)
    figure.glowing_eyes(13 + top, 2.8, rgb("ffe07a"), 1.4, 0.9, 0.2)
    pen.paint(pen.box(20.8, 15.2 + top + pose.jaw, 6.4, 2.4, 0.5), gold, outline=0.55)


def draw_robe(figure, tones, trim, points, hem_waves=5, sway=1.0):
    pen, pose = figure.pen, figure.pose
    left = [(CENTER - x, y) for x, y in points]
    right = [(CENTER + x, y) for x, y in reversed(points)]
    width, bottom = points[-1]
    hem = []
    for index in range(1, hem_waves * 2):
        share = index / (hem_waves * 2)
        wave = 1.6 if index % 2 else -1.2
        hem.append((CENTER - width + share * width * 2, bottom + wave + math.sin(pose.turn + index) * 0.5 * sway))
    shape = pen.blob(*left, *hem, *right)
    pen.paint(shape, tones, outline=1.1)
    with pen.inside(shape):
        for index in range(-2, 3):
            drift = math.sin(pose.turn + index) * 0.7 * sway + pose.step * 0.8
            pen.stroke(pen.curve((CENTER + index * 1.8, points[1][1] + 5), (CENTER + index * 3.0 + drift, (points[1][1] + bottom) / 2 + 3),
                                 (CENTER + index * width / 2.6 + drift, bottom + 2)), tones.dark, 0.9, 0.6)
        if trim is not None:
            pen.stroke(pen.curve(*[(x, y - 1.8) for x, y in [left[-1], *hem, right[0]]]), trim.base, 0.9, 0.9)
    return shape


def draw_hood(figure, tones, center_y, width=7.0, height=8.6, face=INK):
    pen = figure.pen
    pen.paint(pen.blob(
        (CENTER - width, center_y + height * 0.62), (CENTER - width * 0.98, center_y - height * 0.2), (CENTER - width * 0.5, center_y - height * 0.8),
        (CENTER, center_y - height * 1.05), (CENTER + width * 0.5, center_y - height * 0.8), (CENTER + width * 0.98, center_y - height * 0.2),
        (CENTER + width, center_y + height * 0.62), (CENTER, center_y + height * 0.9)), tones, outline=1.05)
    pen.fill(pen.blob(
        (CENTER - width * 0.62, center_y + height * 0.3), (CENTER - width * 0.55, center_y - height * 0.32), (CENTER, center_y - height * 0.62),
        (CENTER + width * 0.55, center_y - height * 0.32), (CENTER + width * 0.62, center_y + height * 0.3), (CENTER, center_y + height * 0.62)), face)


def draw_vexara(pen, pose):
    figure = Figure(pen, pose)
    robe, shell, crystal = ramp("5a2f96"), ramp("35205e"), Ramp(rgb("9a3ad8"), rgb("d98aff"), rgb("fdeaff"))
    top = figure.top - 1.4 + math.sin(pose.turn) * 0.7
    for side in (-1, 1):
        for index, (reach, height) in enumerate(((17, 9), (19.4, 19), (16.6, 29))):
            flap = math.sin(pose.turn + index) * 0.9 + pose.lift * -3 + pose.slam * 2
            pen.paint(pen.polygon(*figure.side_points(
                side, (6, 20 + index * 3 + top), (reach - 5, height + 1 + flap + top), (reach, height - 4.6 + flap + top), (reach - 1.4, height + 5 + flap + top))),
                shell, outline=0.95)
            pen.stroke(pen.line(*figure.side_points(side, (8, 20 + index * 3 + top), (reach - 1.4, height - 1.6 + flap + top))), crystal.base, 0.6, 0.85)
    draw_robe(figure, robe, crystal, [(4.6, 16 + top), (7.4, 19 + top), (6.4, 26 + top), (8.6, 35 + top), (10.4, 41.4 + top)], 5, 1.4)

    def hand(x, y, side):
        pen.glow(x, y - 1, 4.4 + pose.glow, crystal.base, 0.6)
        pen.paint(pen.ellipse(x, y, 1.8, 1.8), ramp("c8a8e8"), outline=0.7)

    for side in (-1, 1):
        figure.arm(side, (6.8, 20.4), (5.4, 7), (4.4, 3.0), robe, hand, lift=10)
    pen.paint(pen.blob((16.4, 18 + top), (24, 21.8 + top), (31.6, 18 + top), (29.4, 23 + top), (24, 25.4 + top), (18.6, 23 + top)), shell, outline=0.8)
    figure.gem(CENTER, 27.6 + top, 3.0, crystal, 0.75)
    draw_hood(figure, robe, 12.4 + top, 7.0, 8.4, rgb("12081e"))
    pen.stroke(pen.curve((17.6, 15 + top), (18.4, 9.4 + top), (24, 5.4 + top), (29.6, 9.4 + top), (30.4, 15 + top)), crystal.base, 0.7, 0.85)
    figure.glowing_eyes(12.8 + top, 2.5, crystal.base, 1.4, 0.8, 0.7)
    for index in range(3):
        angle = pose.turn + TAU * index / 3
        x, y = CENTER + math.cos(angle) * 14, 24 + math.sin(angle) * 5 + top
        pen.paint(pen.polygon((x, y - 1.8), (x + 1.1, y), (x, y + 1.8), (x - 1.1, y)), crystal, outline=0.45)


def draw_morvhal(pen, pose):
    figure = Figure(pen, pose)
    robe, flesh, wood, top = ramp("5e4632"), ramp("88a04e"), ramp("7a5a3a"), figure.top
    venom = Ramp(rgb("4a9a1c"), rgb("a4ec4a"), rgb("f2ffc0"))
    for side in (-1, 1):
        pen.limb([(CENTER + side * 4, 10 + top), (CENTER + side * 9, 7 + top), (CENTER + side * 12.6, 2.6 + top)], 2.4, 1.0, wood, 0.8)
        pen.limb([(CENTER + side * 8.6, 7.4 + top), (CENTER + side * 13.4, 7.6 + top), (CENTER + side * 16, 5.4 + top)], 1.8, 0.8, wood, 0.7)
    figure.legs(wood, 5, 5, 5, wood)
    draw_robe(figure, robe, venom, [(6, 15.6 + top), (10.8, 19 + top), (11.6, 28 + top), (12, 36 + top * 0.5), (12.6, 41)], 6)

    def fist(x, y, side):
        pen.paint(pen.ellipse(x, y, 2.6, 2.5), flesh, outline=0.9)
        if side > 0:
            swing = math.sin(pose.turn) * 1.4 + pose.step * 2
            pen.stroke(pen.line((x, y + 1.6), (x + swing * 0.5, y + 5)), INK, 1.0)
            pen.stroke(pen.line((x, y + 1.6), (x + swing * 0.5, y + 5)), ramp("c8b070").base, 0.5)
            pen.glow(x + swing, y + 7, 5 + pose.glow, venom.base, 0.6)
            pen.paint(pen.blob((x + swing - 2.4, y + 5.6), (x + swing + 2.4, y + 5.6), (x + swing + 2.2, y + 9), (x + swing, y + 10.2), (x + swing - 2.2, y + 9)), ramp("a88a44"), outline=0.7)
            pen.fill(pen.ellipse(x + swing, y + 7.8, 1.1, 1.1), venom.light)

    for side in (-1, 1):
        figure.arm(side, (11, 20.4), (4.6, 9), (5.8, 4.4), flesh, fist, lift=11)
        pen.paint(pen.blob(*figure.side_points(side, (6.4, 16 + top), (11.4, 15 + top), (15.8, 19 + top), (14.6, 24 + top), (10, 22.4 + top))), flesh, outline=0.95)
        for x, y, radius in ((10.4, 17.6, 1.3), (13.4, 20.2, 1.0)):
            pen.paint(pen.ellipse(CENTER + side * x, y + top, radius, radius), venom, outline=0.45)
    pen.paint(pen.blob((17.4, 20 + top), (24, 23.4 + top), (30.6, 20 + top), (30, 25 + top), (24, 27.4 + top), (18, 25 + top)), wood, outline=0.8)
    pen.glow(CENTER, 32 + top, 7 + 2 * pose.glow, venom.base, 0.45)
    pen.paint(pen.ellipse(CENTER, 32 + top * 0.8, 4.4, 3.7 + 0.4 * pose.glow), venom, outline=0.8)
    for x, y in ((22.4, 31), (25.6, 33), (24, 30)):
        pen.fill(pen.ellipse(x, y + top, 0.8, 0.8), WHITE, 0.5)
    draw_hood(figure, robe, 12.8 + top, 7.2, 8.2, rgb("120e08"))
    beak = pen.blob((21.4, 13.4 + top), (24, 12.4 + top), (26.6, 13.4 + top), (25.6, 18.6 + top), (24, 22.8 + top + pose.jaw), (22.4, 18.6 + top))
    pen.paint(beak, BONE, outline=0.75)
    figure.glowing_eyes(12.6 + top, 3.0, venom.base, 1.4, 1.0, 0.4)


def draw_nyxhar(pen, pose):
    figure = Figure(pen, pose)
    robe, shell = ramp("5a1f52"), ramp("33122f")
    heart = Ramp(rgb("c8285a"), rgb("ff7a9e"), rgb("fff0f4"))
    top = figure.top - 1 + math.sin(pose.turn) * 0.6
    orbs = ("ffb84a", "c88aff", "a4ec4a", "f0dc8a")
    pen.glow(CENTER, 26 + top, 20, heart.base, 0.16 + 0.14 * pose.glow)
    for side in (-1, 1):
        pen.limb([(CENTER + side * 3.6, 9.6 + top), (CENTER + side * 7.6, 6.4 + top), (CENTER + side * 7.2, 1.4 + top)], 2.6, 0.9, heart, 0.8)
        for index, (reach, height) in enumerate(((14.6, 12), (17.4, 21))):
            pen.paint(pen.polygon(*figure.side_points(
                side, (7, 18 + index * 5 + top), (reach, height - 4 + top - pose.lift * 2), (reach - 2, height + 6 + top))), shell, outline=0.95)
    draw_robe(figure, robe, heart, [(5.4, 15.6 + top), (9.6, 18.6 + top), (8.8, 26 + top), (11, 35 + top), (13, 41.4 + top)], 6, 1.4)
    for index, color in enumerate(orbs):
        angle = pose.turn * 0.25 + TAU * index / 4 + math.pi / 4
        x, y = CENTER + math.cos(angle) * (16.4 - pose.slam * 3), 25 + math.sin(angle) * (9.4 - pose.slam * 2) + top
        pen.glow(x, y, 4.4 + pose.glow, rgb(color), 0.6)
        pen.paint(pen.ellipse(x, y, 2.2, 2.2), ramp(color), outline=0.7)
        pen.fill(pen.ellipse(x - 0.7, y - 0.8, 0.7, 0.6), WHITE, 0.8)

    def hand(x, y, side):
        pen.paint(pen.ellipse(x, y, 1.9, 1.9), ramp("d8a0b8"), outline=0.75)
        for offset in (-1.0, 0.0, 1.0):
            pen.paint(pen.polygon((x + offset - 0.5, y + 1.0), (x + offset + 0.5, y + 1.0), (x + offset * 1.3, y + 3.6)), ramp("f0d0dc"), outline=0.35)

    for side in (-1, 1):
        figure.arm(side, (8.4, 19.8), (4.6, 8), (5.0, 3.4), robe, hand, lift=11)
        pen.paint(pen.polygon(*figure.side_points(side, (5.4, 17 + top), (9.6, 12.4 + top), (13.6, 18.4 + top), (10.4, 21.6 + top))), shell, outline=0.95)
    figure.gem(CENTER, 27 + top, 4.4, heart, 0.9)
    figure.cracks(heart.base, [(20, 25 + top), (17.6, 23 + top)], [(28, 25 + top), (30.4, 23 + top)], [(24, 32 + top), (23, 35 + top), (24.6, 38 + top)])
    draw_hood(figure, shell, 12 + top, 6.4, 7.8, rgb("0e040c"))
    figure.glowing_eyes(12.4 + top, 2.4, heart.base, 1.5, 0.9, 0.8)


def draw_umbrael(pen, pose):
    figure = Figure(pen, pose)
    robe, shell, halo = ramp("3a2f7c"), ramp("221a4a"), Ramp(rgb("7a3ad0"), rgb("c08aff"), rgb("f6eaff"))
    gold = ramp("d8b070")
    top = figure.top - 1 + math.sin(pose.turn) * 0.5
    pen.glow(CENTER, 13 + top, 17, halo.base, 0.28 + 0.2 * pose.glow)
    pen.stroke(pen.ellipse(CENTER, 13 + top, 11.4, 11.4), halo.ink, 3.0)
    pen.stroke(pen.ellipse(CENTER, 13 + top, 11.4, 11.4), halo.base, 1.5)
    for index in range(12):
        angle = TAU * index / 12 + pose.turn / 12
        inner, outer = 12.2, 14.6 if index % 2 else 16.2
        pen.paint(pen.polygon(
            (CENTER + math.cos(angle - 0.1) * inner, 13 + top + math.sin(angle - 0.1) * inner),
            (CENTER + math.cos(angle) * outer * 0.98, 13 + top + math.sin(angle) * outer * 0.8),
            (CENTER + math.cos(angle + 0.1) * inner, 13 + top + math.sin(angle + 0.1) * inner)), halo, outline=0.45)
    draw_robe(figure, robe, gold, [(6, 16 + top), (11.4, 19.4 + top), (11.8, 27 + top), (13, 35 + top), (15.4, 41.4 + top)], 6, 1.1)
    pen.paint(pen.blob((21.6, 22 + top), (26.4, 22 + top), (27.2, 40 + top), (24, 42 + top), (20.8, 40 + top)), shell, outline=0.6)
    pen.stroke(pen.line((24, 27 + top), (24, 40 + top)), halo.base, 0.9, 0.6 + 0.4 * pose.glow)

    def eclipse(x, y, side):
        pen.glow(x, y, 5.6 + pose.glow, halo.base, 0.7)
        pen.fill(pen.ellipse(x, y, 3.2, 3.2), halo.light)
        pen.fill(pen.ellipse(x, y, 2.5, 2.5), rgb("0a0616"))

    for side in (-1, 1):
        figure.arm(side, (10.6, 20.4), (4.8, 10), (5.8, 4.2), robe, eclipse, lift=12)
        pen.paint(pen.blob(*figure.side_points(side, (5.6, 17 + top), (10.6, 14.4 + top), (16, 18.6 + top), (14, 22.6 + top), (8.6, 21.6 + top))), shell, outline=1.0)
        pen.stroke(pen.curve(*figure.side_points(side, (7.4, 20.4 + top), (11.4, 20.8 + top), (15, 19.6 + top))), gold.base, 0.8)
    pen.fill(pen.ellipse(CENTER, 24.4 + top, 3.4, 3.4), halo.light)
    pen.fill(pen.ellipse(CENTER, 24.4 + top, 2.7, 2.7), rgb("0a0616"))
    draw_hood(figure, robe, 13 + top, 6.6, 7.8, rgb("0a0616"))
    pen.paint(pen.polygon((17.8, 10 + top), (17.2, 4.4 + top), (20.6, 7 + top), (24, 2.6 + top), (27.4, 7 + top), (30.8, 4.4 + top), (30.2, 10 + top), (24, 8.6 + top)), gold, outline=0.8)
    pen.fill(pen.ellipse(CENTER, 7 + top, 0.9, 1.1), halo.light)
    figure.glowing_eyes(13.4 + top, 2.4, halo.light, 1.4, 0.8, 0.8)


def draw_tide_mother(pen, pose):
    figure = Figure(pen, pose)
    skin, fin, tentacle, top = ramp("3a9a94"), ramp("f08a6a"), ramp("7a4a9e"), figure.top
    pearl = Ramp(rgb("6ab8c0"), rgb("d0fbf4"), WHITE)
    for index in range(6):
        side = -1 if index < 3 else 1
        order = index % 3
        reach = 5 + order * 5.4
        wave = math.sin(pose.turn + index * 1.1) * 1.6 + pose.step * side
        lift = pose.lift * (3 + order * 2)
        points = [(CENTER + side * (3 + order * 2.2), 33 + top), (CENTER + side * reach, 39 + wave * 0.4 - lift * 0.5),
                  (CENTER + side * (reach + 3.4 + pose.slam * 1.5), 42.4 - lift + wave * 0.3), (CENTER + side * (reach + 5.2), 38.6 - lift + wave)]
        pen.limb(points, 5.0, 1.8, tentacle, 0.95)
        for share in (0.45, 0.62, 0.78):
            steps = pen.trace(points)
            x, y = steps[int(share * (len(steps) - 1))]
            pen.fill(pen.ellipse(x, y + 0.6, 0.65, 0.55), rgb("e8c0e8"), 0.9)
    for side in (-1, 1):
        pen.paint(pen.polygon(*figure.side_points(side, (6, 13 + top), (15.4, 7.4 + top), (13.2, 13.4 + top), (16.6, 17 + top), (11.8, 18.6 + top), (12.4, 24 + top), (7, 22 + top))), fin, outline=0.9)
        for y in (10.2, 17, 22):
            pen.stroke(pen.line(*figure.side_points(side, (7, 17 + top), (13, y + top))), fin.dark, 0.5, 0.7)
    shape = figure.body(skin, [(5, 9.6 + top), (9.4, 13 + top), (10.4, 21 + top), (9.4, 29 + top), (7.4, 35.6), (3, 37.6)], 1.15)
    with pen.inside(shape):
        pen.fill(pen.blob((18, 24 + top), (30, 24 + top), (31, 38), (17, 38)), ramp("a6dcc8").base, 0.8)
        for y in (28, 31, 34):
            pen.stroke(pen.curve((18, y + top), (24, y + 1.4 + top), (30, y + top)), skin.dark, 0.5, 0.5)

    def webbed(x, y, side):
        pen.paint(pen.polygon((x - 2.2, y - 1), (x + 2.2, y - 1), (x + 3, y + 3.6), (x + 1, y + 2.4), (x, y + 4.4), (x - 1, y + 2.4), (x - 3, y + 3.6)), skin, outline=0.8)

    for side in (-1, 1):
        figure.arm(side, (9.4, 23), (5.6, 7.4), (4.8, 3.4), skin, webbed, lift=13)
    for index, (x, height) in enumerate(((-6.4, 6), (-3.4, 9), (0, 10.4), (3.4, 9), (6.4, 6))):
        base = 11.2 + abs(x) * 0.22 + top
        pen.paint(pen.blob((CENTER + x - 1.7, base), (CENTER + x * 1.16 - 0.5, base - height * 0.82), (CENTER + x * 1.2 + 0.5, base - height * 0.82), (CENTER + x + 1.7, base)), fin, outline=0.75)
    figure.gem(CENTER, 11.4 + top, 1.7, pearl, 0.7)
    for side in (-1, 1):
        x, y = CENTER + side * 4.1, 17 + top
        pen.paint(pen.ellipse(x, y, 2.9, 2.6), Ramp(rgb("e0a020"), rgb("ffd84a"), rgb("fff6b0")), outline=0.75)
        pen.fill(pen.ellipse(x - side * 0.5, y + 0.3, 0.85, 1.9), INK)
        pen.fill(pen.ellipse(x - 0.9, y - 0.9, 0.6, 0.6), WHITE)
        pen.stroke(pen.line((CENTER + side * 1.2, 15.4 + top), (CENTER + side * 7.2, 13.2 + top)), skin.ink, 1.5)
    jaw = 2.4 + pose.jaw * 2.4
    mouth = pen.blob((18.4, 21.4 + top), (24, 20.8 + top), (29.6, 21.4 + top), (28.4, 21.6 + jaw + top), (24, 22.4 + jaw + top), (19.6, 21.6 + jaw + top))
    pen.paint(mouth, Ramp(INK, rgb("3a1030"), rgb("6a2050")), outline=0.65)
    with pen.inside(mouth):
        for x in (20.4, 22.8, 25.2, 27.6):
            pen.fill(pen.polygon((x - 0.8, 20.6 + top), (x + 0.8, 20.6 + top), (x, 23.2 + top)), WHITE)


def draw_winter_queen(pen, pose):
    figure = Figure(pen, pose)
    gown, cape, ice = ramp("7fb0e8"), ramp("3f64ac"), Ramp(rgb("6ab0f0"), rgb("c8f0ff"), WHITE)
    skin, hair, top = ramp("cfe0f6"), ramp("eef6ff", 0.8), figure.top
    cape_shape = pen.blob((17, 17 + top), (11, 24 + top), (8.4 + pose.step, 36), (6.4 + pose.step * 1.4, 43.4), (15, 44.4), (24, 43.6), (33, 44.4), (41.6 + pose.step * 1.4, 43.4),
                          (39.6 + pose.step, 36), (37, 24 + top), (31, 17 + top))
    pen.paint(cape_shape, cape, outline=1.1)
    pen.stroke(pen.curve((7.4 + pose.step * 1.4, 42.2), (15, 43), (24, 42.2), (33, 43), (40.6 + pose.step * 1.4, 42.2)), WHITE, 1.4, 0.85)
    draw_robe(figure, gown, ice, [(4.2, 17.4 + top), (6.4, 20 + top), (4.8, 26 + top), (8.6, 35), (11.6, 42.4)], 5, 0.8)
    pen.paint(pen.blob((19.4, 20 + top), (24, 22 + top), (28.6, 20 + top), (27.6, 26.6 + top), (24, 29 + top), (20.4, 26.6 + top)), cape, outline=0.65)
    figure.gem(CENTER, 23.8 + top, 1.7, ice, 0.8)
    pen.paint(pen.blob((16.4, 9 + top), (24, 5.4 + top), (31.6, 9 + top), (32.8, 18 + top), (31.4, 26 + top), (28.4, 20 + top), (19.6, 20 + top), (16.6, 26 + top), (15.2, 18 + top)), hair, outline=0.9)

    def frost(x, y, side):
        pen.glow(x, y, 4.8 + pose.glow, ice.base, 0.65)
        pen.paint(pen.ellipse(x, y, 1.6, 1.6), skin, outline=0.65)
        for index in range(3):
            angle = pose.turn + TAU * index / 3
            cx, cy = x + math.cos(angle) * 3.2, y + math.sin(angle) * 3.2
            pen.paint(pen.polygon((cx, cy - 1.4), (cx + 0.8, cy), (cx, cy + 1.4), (cx - 0.8, cy)), ice, outline=0.35)

    for side in (-1, 1):
        figure.arm(side, (6.6, 20.4), (6.0, 8), (3.8, 2.6), gown, frost, lift=12)
        pen.paint(pen.polygon(*figure.side_points(side, (4.2, 19 + top), (6.4, 13.4 + top), (8.4, 16.4 + top), (11.8, 15 + top), (10.4, 21 + top))), ice, outline=0.75)
    pen.paint(pen.blob((19, 10 + top), (24, 8.4 + top), (29, 10 + top), (28.8, 15.4 + top), (24, 19 + top), (19.2, 15.4 + top)), skin, outline=0.7)
    pen.paint(pen.blob((18, 12.6 + top), (19, 8 + top), (24, 6.6 + top), (29, 8 + top), (30, 12.6 + top), (27.4, 10.4 + top), (24, 9.8 + top), (20.6, 10.4 + top)), hair, outline=0.6)
    for x, height in ((-5.4, 4.4), (-2.8, 6.4), (0, 8.2), (2.8, 6.4), (5.4, 4.4)):
        base = 8.4 + abs(x) * 0.14 + top
        pen.paint(pen.polygon((CENTER + x - 1.3, base), (CENTER + x * 1.12, base - height), (CENTER + x + 1.3, base)), ice, outline=0.65)
    for side in (-1, 1):
        x = CENTER + side * 2.2
        pen.fill(pen.ellipse(x, 13.4 + top, 1.0, 0.9), WHITE)
        pen.fill(pen.ellipse(x, 13.5 + top, 0.55, 0.8), rgb("1f5ab8"))
        pen.stroke(pen.line((x - side * 1.2, 12.7 + top), (x + side * 1.4, 12.0 + top)), cape.ink, 0.6)
    pen.stroke(pen.curve((22.8, 16.4 + top), (24, 16.8 + top + pose.jaw * 0.8), (25.2, 16.4 + top)), rgb("5a7ac0"), 0.6)


def draw_ember_crystal(pen, pose):
    figure = Figure(pen, pose)
    rock = ramp("4a2a26")
    pen.glow(CENTER, 30, 17, EMBER.base, 0.35 + 0.25 * pose.glow)
    for x, base, height, width in ((-8, 42, 15, 4.4), (8.4, 42, 13, 4.2), (0, 42, 27, 6.4)):
        cx = CENTER + x
        pen.paint(pen.polygon((cx - width, base), (cx - width * 0.9, base - height * 0.62), (cx, base - height), (cx + width * 0.9, base - height * 0.62), (cx + width, base)), EMBER, rgb("5a1408"), 1.05)
        pen.fill(pen.polygon((cx - width * 0.5, base), (cx - width * 0.45, base - height * 0.58), (cx, base - height * 0.94), (cx, base)), WHITE, 0.28)
    pen.paint(pen.blob((9.6, 41.4), (17, 38.6), (24, 40.4), (31, 38.6), (38.4, 41.4), (36.6, 45), (11.4, 45)), rock, outline=1.0)
    figure.cracks(EMBER.base, [(16, 42), (19, 43.4)], [(29, 42.6), (33, 42)])


def draw_ice_mirror(pen, pose):
    ice = Ramp(rgb("4a86d0"), rgb("9cd4ff"), WHITE)
    frame = ramp("4a6ab0")
    drift = pose.breath * 0.6
    pen.glow(CENTER, 28 + drift, 18, ice.base, 0.3 + 0.2 * pose.glow)
    pen.paint(pen.polygon((24, 9 + drift), (34.6, 16 + drift), (35.4, 34 + drift), (24, 43 + drift), (12.6, 34 + drift), (13.4, 16 + drift)), frame, outline=1.1)
    glass = pen.polygon((24, 12.4 + drift), (31.8, 17.8 + drift), (32.4, 32.8 + drift), (24, 39.4 + drift), (15.6, 32.8 + drift), (16.2, 17.8 + drift))
    pen.paint(glass, ice, outline=0.5)
    with pen.inside(glass):
        shine = 12 + pose.glow * 10
        pen.fill(pen.polygon((shine, 12), (shine + 4, 12), (shine - 4, 42), (shine - 8, 42)), WHITE, 0.6)
        pen.fill(pen.polygon((shine + 6, 12), (shine + 7.6, 12), (shine - 0.4, 42), (shine - 2, 42)), WHITE, 0.45)
    for x, y in ((24, 8), (35.6, 25), (12.4, 25)):
        pen.paint(pen.polygon((x, y - 3 + drift), (x + 1.8, y + drift), (x, y + 3 + drift), (x - 1.8, y + drift)), ice, outline=0.5)


def draw_plague_spore(pen, pose):
    flesh, venom = ramp("c87a6a"), Ramp(rgb("4a9a1c"), rgb("a4ec4a"), rgb("f2ffc0"))
    swell = 1 + pose.glow * 0.05
    pen.glow(CENTER, 33, 17, venom.base, 0.25 + 0.2 * pose.glow)
    for side in (-1, 1):
        pen.limb([(CENTER + side * 6, 41), (CENTER + side * 12, 42), (CENTER + side * 15, 44.4)], 3.4, 1.4, flesh, 0.8)
    with pen.moved(CENTER, 44.4, 0, swell, swell):
        for x, tilt in ((-7.4, -0.5), (0, 0.0), (7.4, 0.5)):
            with pen.moved(x, -14 - (4 - abs(x) * 0.4), tilt):
                pen.paint(pen.polygon((-1.8, 1), (0, -6.4), (1.8, 1)), BONE, outline=0.75)
        bulb = pen.blob((-12.4, -7), (-10.4, -14), (-4.6, -18), (4.6, -18), (10.4, -14), (12.4, -7), (8.6, -0.4), (-8.6, -0.4))
        pen.paint(bulb, flesh, outline=1.1)
        for x, y, radius in ((-6, -10.4, 3.0), (2.4, -13, 2.4), (6.6, -6.6, 2.8), (-1.6, -5, 1.9)):
            pen.paint(pen.ellipse(x, y, radius, radius), venom, outline=0.7)
            pen.fill(pen.ellipse(x - radius * 0.3, y - radius * 0.35, radius * 0.28, radius * 0.24), WHITE, 0.8)
        with pen.inside(bulb):
            pen.stroke(pen.curve((-8, -15), (-1, -18), (7, -15.4)), flesh.dark, 0.7, 0.6)
