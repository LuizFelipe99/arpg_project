import math

from brush import Brush, darker, ellipse, lighter, rgb, rotate, smooth
from gait import ANKLE_HEIGHT, GROUND, solve_knee
from ornaments import draw_emblem, draw_mantle, draw_pattern
from themed_heads import ThemedHeadPainter

FRAME_SIZE = 256
CENTER = 128
HEAD_FOLLOW = 0.8
SIDE_THICKNESS = 0.6
CHEST_BULGE = 5
BACK_BULGE = 4
BACK_ARCH = 4
HIP_BULGE = 4
HIP_SPREAD = 11
DEPTH = 0.2


class BodyPainter:
    def __init__(self, skin, turn):
        self.skin = skin
        self.build = skin.build
        self.turn = turn

    def draw(self, step):
        brush = Brush(FRAME_SIZE)
        if self.turn.is_away:
            self._draw_away(brush, step)
        else:
            self._draw_facing(brush, step)
        return brush.finish()

    def shoulders(self, step):
        height = self.build.shoulder + 10 + step.bob
        spread = (self.build.shoulder_width - 4) * self.turn.front
        twist = step.swing * 3 * self.turn.side
        depth = 3 * self.turn.side
        return (CENTER - spread - twist, height + depth), (CENTER + spread + twist, height - depth)

    def _draw_facing(self, brush, step):
        if self.skin.cape:
            self._cape_behind(brush, step)
        if self.skin.outfit == "ranger":
            self._quiver(brush, step)
        knees = self._legs(brush, step)
        self._torso(brush, step, knees)
        self._head(brush, step)

    def _draw_away(self, brush, step):
        knees = self._legs(brush, step)
        self._torso(brush, step, knees)
        if self.skin.cape:
            self._hanging_cape(brush, step, 10 * self.turn.side)
        if self.skin.outfit == "viking":
            self._fur(brush, self.build.shoulder + step.bob)
        self._head(brush, step)
        if self.skin.outfit == "ranger":
            self._quiver(brush, step)

    def _head(self, brush, step):
        x = CENTER + 3 * self.turn.side + (step.sway * 1.6 * abs(self.turn.front) if step.is_walking else 0)
        y = self.skin.head_height + step.bob * HEAD_FOLLOW
        self._mantle(brush, step)
        ThemedHeadPainter(brush, self.skin, self.turn, (x, y), step.sway * (1.6 if step.is_walking else 1)).draw()

    def _mantle(self, brush, step):
        width = self._narrow(self.build.shoulder_width)
        draw_mantle(brush, self.skin.mantle, self.skin, self.turn, CENTER, width, self.build.shoulder + step.bob)

    def _legs(self, brush, step):
        legs = [(step.far, 1), (step.near, -1)]
        if self.turn.is_straight:
            legs.sort(key=lambda leg: leg[0].along * self.turn.front)
        return [self._leg(brush, foot, side, step) for foot, side in legs]

    def _leg(self, brush, foot, side, step):
        build, turn = self.build, self.turn
        spread = side * HIP_SPREAD * turn.front
        near = -side * turn.side
        hip = (CENTER + spread + near * 2, build.hip + step.bob)
        standing = GROUND - ANKLE_HEIGHT - 4 * abs(turn.front)
        ankle = (
            CENTER + spread * (1.1 - 0.2 * foot.lift) + foot.along * turn.side,
            standing + foot.along * turn.front * DEPTH + near * 1.5 - foot.height * (1.15 if turn.is_straight else 1))
        slack = math.dist(hip, ankle) / 2 * (1.03 + 0.4 * foot.lift * turn.side)
        knee = solve_knee(hip, ankle, min(build.leg, slack))
        if turn.is_straight:
            knee = (hip[0] + ankle[0]) / 2 + side * 3 * foot.lift, (hip[1] + ankle[1]) / 2 + 3 * foot.lift * turn.front
        shade = 0.2 if side > 0 and turn.side > 0.5 else 0
        trousers, boots = (darker(color, shade) for color in (self.skin.trousers, self.skin.boots))
        radius = build.leg_radius
        brush.tube([hip, knee, ankle], [radius + 1.5, radius, radius - 1.5], trousers)
        if turn.is_straight:
            brush.tube([(knee[0] * 0.4 + ankle[0] * 0.6, knee[1] * 0.4 + ankle[1] * 0.6), ankle], [radius + 1.5, radius + 0.5], boots)
            self._straight_boot(brush, ankle, foot.lift, boots)
        else:
            self._turned_boot(brush, knee, ankle, foot.pitch, boots)
        return knee

    def _turned_boot(self, brush, knee, ankle, pitch, color):
        lean = math.degrees(math.atan2(ankle[0] - knee[0], ankle[1] - knee[1]))
        radius = self.build.leg_radius
        shaft = [(-radius - 1.5, -15), (radius + 1.5, -15), (radius, 2), (-radius, 2)]
        brush.shape([rotate((ankle[0] + x, ankle[1] + y), -lean, ankle) for x, y in shaft], color, outline=4)
        length = 0.45 + 0.55 * self.turn.side
        slope = self.turn.front * 0.22
        outline = [(-10, -4), (0, -8), (9, -5), (19, 1), (24, 7), (22, 12), (6, 13), (-9, 13), (-12, 6)]
        sole = [(-14, 9), (26, 9), (26, 16), (-14, 16)]

        def place(points):
            return [rotate((ankle[0] + x * (length if x > 0 else 0.92), ankle[1] + y + x * slope), pitch * self.turn.side, ankle) for x, y in points]

        brush.shape(place(smooth(outline, 6)), color, lambda details: details.patch(place(sole), darker(color, 0.6)), 4)

    def _straight_boot(self, brush, ankle, lift, color):
        if self.turn.is_away:
            sole = ellipse((ankle[0], ankle[1] + 8 + lift * 2), 8, 7 * lift + 1)
            heel = smooth(ellipse((ankle[0], ankle[1] + 5), 12.5, 9 + 6 * lift, 10), 4)
            brush.shape(heel, color, lambda details: details.patch(sole, darker(color, 0.65)), 4)
            return
        x, y = ankle[0], ankle[1] + 5 + lift * 3
        toe = smooth([(x - 9, y + 6), (x, y + 9), (x + 9, y + 6)], 6, False)
        brush.shape(smooth(ellipse((x, y), 13 + lift, 9 + lift * 3, 10), 4), color, lambda details: details.line(toe, darker(color, 0.6), 5), 4)

    def _narrow(self, width):
        return width * math.hypot(self.turn.front, self.turn.side * SIDE_THICKNESS)

    def _torso(self, brush, step, knees):
        build = self.build
        top = build.shoulder + step.bob
        waist = build.waist + step.bob * 0.9
        hem = build.hem + step.bob * 0.6
        front, back = self._find_hem_push(knees, step)
        wide, narrow, flare = (self._narrow(width) for width in (build.shoulder_width, build.waist_width, build.hem_width))
        profile = self.turn.side ** 4
        outline = [
            (CENTER - wide * 0.55, top - 4), (CENTER + wide * 0.55, top - 4), (CENTER + wide, top + 8),
            (CENTER + (wide + narrow) / 2 + CHEST_BULGE * profile, (top + waist) / 2),
            (CENTER + narrow + profile, waist), (CENTER + flare + front, hem - 2), (CENTER + flare * 0.4 + front * 0.6, hem + 3),
            (CENTER - flare * 0.4 - back * 0.6, hem + 3), (CENTER - flare - back - HIP_BULGE * profile, hem - 2),
            (CENTER - narrow + BACK_ARCH * profile, waist), (CENTER - wide - BACK_BULGE * profile, top + 14),
            (CENTER - wide, top + 6)]
        brush.shape(smooth(outline, 8), self.skin.coat, lambda details: self._dress(details, top, waist, hem, front, back))
        self._belt(brush, waist, narrow - 2 * profile)

    def _find_hem_push(self, knees, step):
        if not step.is_walking:
            return 0, 0
        if self.turn.is_straight:
            return 2 + step.sway * 3, 2 - step.sway * 3
        ratio = 0.8 if self.skin.outfit == "wizard" else 0.45
        front = max(knee[0] for knee in knees) - CENTER - 6
        back = CENTER - min(knee[0] for knee in knees) - 4
        return max(0, front) * ratio, max(0, back) * ratio

    def _dress(self, details, top, waist, hem, front, back):
        skin, turn = self.skin, self.turn
        wide, flare = self._narrow(self.build.shoulder_width), self._narrow(self.build.hem_width)
        left, right = CENTER - flare - back - 6, CENTER + flare + front + 6
        push = front * turn.side
        chest = turn.at(CENTER, wide)
        lap = turn.at(CENTER, flare) + push
        is_open = turn.facing() > 0.15
        is_profile = turn.side > 0.9
        draw_pattern(details, skin.pattern, skin.coat, CENTER, flare + 20, top, hem)
        if skin.outfit == "wizard" and (is_open or is_profile) and skin.head != "druid":
            half = 13 * max(0.45, turn.facing())
            panel = [(chest - half, top), (chest + half, top), (lap + half * 1.5, hem + 8), (lap - half * 1.5, hem + 8)]
            details.patch(panel, skin.accent)
            details.line([panel[0], panel[3]], skin.trim, 4.5)
            details.line([panel[1], panel[2]], skin.trim, 4.5)
        if skin.outfit == "duelist" and is_open:
            half = 12 * max(0.5, turn.facing())
            details.patch([(chest - half, top - 8), (chest + half, top - 8), (chest, top + 26)], skin.trim)
        if skin.outfit in ("duelist", "ranger") and is_open:
            details.line([(chest, waist), (lap, hem + 6)], darker(skin.coat, 0.75), 4)
        if skin.outfit == "ranger" and is_profile:
            strap = [(CENTER - wide - 8, top + 34), (CENTER - 2, top - 6), (CENTER + wide + 8, top + 30)]
            details.line(strap, darker(skin.coat, 0.55), 9)
        elif skin.outfit == "ranger":
            direction = 1 if turn.is_away else -1
            details.line([(CENTER - wide * direction, top + 2), (CENTER + wide * direction * 0.8, waist)], darker(skin.coat, 0.55), 9)
        for ratio in (-0.6, 0.55):
            fold = CENTER + flare * ratio
            shift = front if ratio > 0 else -back
            details.line([(fold * 0.9 + CENTER * 0.1, waist + 8), (fold + shift * 0.7, hem + 4)], darker(skin.coat, 0.4), 4, 0.6)
        if skin.outfit in ("wizard", "viking", "plate") or skin.head:
            edge = [(left, hem - 5), (CENTER - 20, hem - 0.5), (CENTER + 20, hem - 0.5), (right, hem - 5)]
            details.line(smooth(edge, 6, False), skin.trim, 7)
        if skin.emblem and is_open:
            height = waist + 22 if skin.outfit == "wizard" else (top + waist) / 2 + 4
            place = lap if skin.outfit == "wizard" else chest
            draw_emblem(details, skin.emblem, skin.accent if skin.outfit == "plate" else rgb("ffe9a3"), (place, height), max(0.5, turn.facing()), False)

    def _belt(self, brush, waist, width):
        leather = rgb("4a2c1a") if self.skin.outfit != "duelist" else darker(self.skin.boots, 0.2)
        belt = [
            (CENTER - width - 1, waist - 6), (CENTER, waist - 3), (CENTER + width + 1, waist - 6),
            (CENTER + width + 2, waist + 5), (CENTER, waist + 8), (CENTER - width - 2, waist + 5)]
        brush.shape(belt, leather, outline=3.6)
        if self.skin.outfit in ("ranger", "wizard"):
            self._pouch(brush, waist, width)
        if self.turn.facing() < -0.05:
            return
        buckle = self.turn.at(CENTER, width)
        half = 7 * max(0.45, self.turn.facing())
        plate = [(buckle - half, waist - 6), (buckle + half, waist - 6), (buckle + half, waist + 9), (buckle - half, waist + 9)]
        brush.shape(plate, self.skin.accent if self.skin.outfit in ("viking", "duelist", "plate") else rgb("e3b04a"), outline=3.4)

    def _pouch(self, brush, waist, width):
        if self.turn.facing(-70) < 0.1:
            return
        x = self.turn.at(CENTER, width, -70)
        pouch = [(x - 8, waist + 2), (x + 8, waist + 2), (x + 9, waist + 17), (x, waist + 21), (x - 9, waist + 17)]
        brush.shape(smooth(pouch, 5), rgb("85562f"), outline=3.4)

    def _cape_behind(self, brush, step):
        if self.turn.is_straight:
            self._hanging_cape(brush, step, 0)
            return
        self._trailing_cape(brush, step)

    def _trailing_cape(self, brush, step):
        top = self.build.shoulder + step.bob
        length = self.build.hem + 14
        flow = (16 + 5 * math.sin(step.phase * 2 * math.tau + 0.9)) if step.is_walking else step.sway * 1.2
        rise = flow * 0.5 if step.is_walking else 0
        ripple = 5 * math.cos(step.phase * 2 * math.tau) if step.is_walking else 0
        back = CENTER - self._narrow(self.build.shoulder_width)
        cape = [
            (CENTER + 10, top - 2), (back + 6, top), (back - 8 - flow * 0.35, (top + length) / 2 - rise * 0.2),
            (back - 20 - flow, length - rise), (back - 2 - flow * 0.8, length + 4 - rise * 0.6 + ripple),
            (CENTER - 14 - flow * 0.3, length - 2 - ripple * 0.5), (CENTER + 8, length - 16)]
        color = self.skin.cape

        def folds(details):
            for start, end in ((0.35, 0.3), (0.7, 0.62)):
                x_top = back + (CENTER - back) * start
                x_low = back - 14 - flow + (CENTER - back) * end
                fold = [(x_top, top + 14), ((x_top + x_low) / 2 - 3, (top + length) / 2), (x_low, length + 4 - rise)]
                details.line(smooth(fold, 6, False), darker(color, 0.45), 4.5, 0.7)
            if self.skin.outfit in ("viking", "wizard") or self.skin.head and self.skin.head != "raven":
                edge = [(back - 24 - flow, length - rise - 4), (back - 2 - flow * 0.8, length - rise * 0.6 + ripple), (CENTER, length - 9)]
                details.line(smooth(edge, 6, False), self.skin.trim, 6)

        brush.shape(smooth(cape, 8), color, folds)

    def _hanging_cape(self, brush, step, trail):
        top = self.build.shoulder + step.bob
        length = self.build.hem + (2 if self.skin.outfit == "wizard" else 8)
        sway = step.sway * 5
        rise = 2 + 3 * abs(step.sway) if step.is_walking else 0
        wide, flare = self._narrow(self.build.shoulder_width) * 0.9, self._narrow(self.build.hem_width) + 4
        if step.is_walking:
            sway -= trail
        cape = [
            (CENTER - wide * 0.6, top - 5), (CENTER + wide * 0.6, top - 5), (CENTER + wide, top + 10),
            (CENTER + flare - 6 + sway * 0.5, (top + length) / 2 + 10), (CENTER + flare + sway, length - 4 - rise),
            (CENTER + flare * 0.4 + sway * 1.2, length + 3 - rise), (CENTER - flare * 0.4 + sway * 1.2, length + 1 - rise),
            (CENTER - flare + sway, length - 4 - rise), (CENTER - flare + 6 + sway * 0.5, (top + length) / 2 + 10),
            (CENTER - wide, top + 10)]
        color = self.skin.cape
        turn_ratio = -self.turn.front

        def folds(details):
            for ratio in (-0.6, -0.15, 0.35, 0.72):
                fold = [
                    (CENTER + wide * ratio * 0.8, top + 16), (CENTER + flare * ratio * 0.9 + sway * 0.4, (top + length) / 2),
                    (CENTER + flare * ratio + sway * 1.3, length + 4)]
                details.line(smooth(fold, 6, False), darker(color, 0.4), 5, 0.7)
            shine = [(CENTER - wide + 7, top + 14), (CENTER - flare + 12 + sway * 0.4, (top + length) / 2), (CENTER - flare + 9 + sway, length - 10)]
            details.line(smooth(shine, 6, False), lighter(color, 0.35), 4, 0.6)
            if self.skin.cape_emblem and turn_ratio > 0.3:
                middle = (self.turn.at(CENTER, wide * 0.8, 180) + sway * 0.5, (top + length) / 2 + 4)
                draw_emblem(details, self.skin.cape_emblem, self._cape_color(), middle, turn_ratio, True)
            if self.skin.outfit in ("viking", "wizard") or self.skin.head and self.skin.head != "raven":
                edge = [(CENTER - flare - 4 + sway, length - 8 - rise), (CENTER + sway, length - 1 - rise), (CENTER + flare + 4 + sway, length - 8 - rise)]
                details.line(smooth(edge, 6, False), self.skin.trim, 6)

        brush.shape(smooth(cape, 8), color, folds)

    def _cape_color(self):
        return rgb("ffe9a3") if self.skin.cape_emblem == "stars" else self.skin.trim

    def _fur(self, brush, top):
        width = self._narrow(self.build.shoulder_width) + 3
        tufts = []
        for index in range(9):
            x = CENTER - width + index * width / 4
            tufts += [(x, top + 13 - abs(index - 4) * 1.2), (x + width / 8, top + 21 - abs(index - 4) * 1.2)]
        fur = [(CENTER - width + 2, top + 2), *tufts[:-1], (CENTER + width - 2, top + 2), (CENTER + width * 0.5, top - 8), (CENTER - width * 0.5, top - 8)]
        brush.shape(fur, self.skin.sleeve, outline=4)

    def _quiver(self, brush, step):
        turn = self.turn
        height = self.build.shoulder + step.bob - (10 if turn.is_away else 4)
        top = (CENTER - 25 * turn.side - 22 * abs(turn.front), height)
        tilt = -9 * turn.side + (24 * -turn.front if turn.is_away else 0)
        leather = rgb("7b4a27")

        def place(points):
            return [rotate((top[0] + x, top[1] + y), -tilt, top) for x, y in points]

        for x, height in ((-6, -27), (1, -31), (7, -26)):
            brush.line(place([(x, 0), (x, height + 8)]), rgb("d9b888"), 3)
            brush.shape(place([(x - 4, height), (x + 4, height), (x + 3, height + 12), (x - 3, height + 12)]), rgb("f2ead9"), outline=3)
        brush.shape(
            place(smooth([(-12, -6), (12, -6), (12, 30), (8, 58), (-8, 58), (-12, 30)], 5)),
            leather,
            lambda details: details.line(place([(-16, 34), (16, 34)]), darker(leather, 0.5), 5))
        brush.shape(place([(-14, -9), (14, -9), (14, 2), (-14, 2)]), lighter(leather, 0.12), outline=3.6)
