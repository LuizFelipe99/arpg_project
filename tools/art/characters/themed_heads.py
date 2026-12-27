import math

from brush import darker, ellipse, lighter, mix, rgb, smooth
from heads import INK, HeadPainter

GOLD = rgb("e8b13f")
NIGHT = rgb("150f1c")


class ThemedHeadPainter(HeadPainter):
    def draw(self):
        themed = {
            "elf": self._elf, "nomad": self._nomad, "raven": self._raven, "astronomer": self._astronomer,
            "druid": self._druid, "void": self._void, "paladin": self._paladin, "ronin": self._ronin, "dragon": self._dragon}
        themed.get(self.skin.head, super().draw)()

    def _skull(self, color, details=None, top=50, bottom=40, width=41):
        x, y = self.x, self.y
        outline = [
            (x - width, y - 6), (x - width * 0.82, y - top * 0.72), (x, y - top), (x + width * 0.82, y - top * 0.72), (x + width, y - 6),
            (x + width * 0.84, y + bottom * 0.55), (x + width * 0.36, y + bottom), (x - width * 0.36, y + bottom), (x - width * 0.84, y + bottom * 0.55)]
        self.brush.shape(smooth(outline, 8), color, details)

    def _shine(self, details, color, ratio=0.5):
        x, y = self.x, self.y
        details.line(smooth([(x - 28, y - 20), (x - 17, y - 36), (x - 1, y - 43)], 6, False), lighter(color, ratio), 6, 0.55)

    def _ridge(self, details, color, width, top=50):
        turn, x, y = self.turn, self.x, self.y
        arc = [math.radians(angle) for angle in range(0, 181, 10)]
        visible = [
            (x + 41 * math.cos(angle) * turn.side, y - 6 - (top - 6) * math.sin(angle)) for angle in arc
            if math.cos(angle) * turn.front > -0.12]
        if len(visible) > 1:
            details.line(visible, darker(color, 0.5), width + 4)
            details.line(visible, color, width)

    def _human_face(self, eyes, brow, brow_tilt, top=-20, bottom=43, half_angle=62):
        face = self._face_patch(self.y + top, self.y + bottom, 38, half_angle, 8)
        if face is None or self.turn.facing() < -0.3:
            return False
        self.brush.shape(face, self.flesh, outline=3.2)
        self._eyes(self.y + 5, 34, 7.4, eyes, brow, brow_tilt)
        return True

    def _band(self, y, color, width, half_angle=90, radius=42, middle=0, drop=5):
        ends = self.turn.span(self.x, radius, half_angle, middle)
        if ends is None:
            return
        left, right = ends
        curve = smooth([(left, y), ((left + right) / 2, y + drop), (right, y)], 6, False)
        self.brush.line(curve, darker(color, 0.75), width + 4)
        self.brush.line(curve, color, width)

    def _gem(self, y, color, size, radius=42):
        if self.turn.facing() < 0:
            return
        x, width = self.face.at(self.x, radius), size * max(0.5, self.face.facing())
        self.brush.shape([(x, y - size * 1.3), (x + width, y), (x, y + size * 1.3), (x - width, y)], color, outline=2.8)

    def _side_spike(self, angle, color, base, length, rise, thick):
        reach = self.turn.at(0, 1, angle)
        inward = 1 - abs(reach)
        out = reach * length - inward * self.turn.side * length * 0.55
        x, y = self.x + 38 * reach - inward * self.turn.side * 5, self.y + base
        spike = [(x - out * 0.15, y - thick), (x + out * 0.6, y - rise * 0.55 - thick * 0.5), (x + out, y - rise), (x + out * 0.65, y + thick * 0.4), (x - out * 0.1, y + thick)]
        if inward > 0.5:
            spike = [(x + thick, y + thick), (x + thick * 0.6, y - thick), (x + out, y - rise - 4), (x - thick * 0.8, y + thick * 0.6)]
        self.brush.shape(smooth(spike, 4), color, outline=3.6)

    def _pair(self, draw):
        far = -90 if self.turn.side >= 0 else 90
        return lambda: draw(far), lambda: draw(-far)

    def _elf(self):
        turn, x, y = self.turn, self.x, self.y
        hair = self.skin.hair
        far_ear, near_ear = self._pair(lambda angle: self._side_spike(angle, self.flesh, 4, 27, 20, 9))
        if not turn.is_away:
            self._long_hair(hair)
        far_ear()
        self._skull(hair, lambda details: self._hair_shine(details, hair, x, y))
        if self._human_face(self.skin.eyes, darker(hair, 0.35), 1):
            self._soft_nose(y + 18, 36)
            self._mouth(y + 30, 33)
        self._fringe(hair)
        if turn.is_away:
            near_ear()
            self._long_hair(hair)
        else:
            near_ear()
        self._band(y - 22, GOLD, 5)
        self._gem(y - 18, rgb("5fe0b0"), 7)

    def _long_hair(self, hair):
        turn, x, y = self.turn, self.x - self.turn.side * 14, self.y
        sway, wide = self.sway * 3 - turn.side * 5, 37 if turn.is_away or turn.is_straight else 27
        fall = [
            (x - wide + 3, y - 30), (x + wide - 3, y - 30), (x + wide, y + 20), (x + wide - 4 + sway, y + 60),
            (x + sway, y + 74), (x - wide + 4 + sway, y + 60), (x - wide, y + 20)]
        self.brush.shape(smooth(fall, 7), hair, lambda details: self._strands(details, hair, y - 24, y + 70, wide - 4))

    def _nomad(self):
        turn, x, y = self.turn, self.x, self.y
        sand, scarf = self.skin.hair, self.skin.accent
        if not turn.is_away:
            self._scarf_tail(scarf)
        self._skull(darker(sand, 0.12), lambda details: self._wraps(details, sand, y - 40, y + 34))
        self._human_face(self.skin.eyes, rgb("2a1a14"), 2, bottom=30)
        wrap = [(x - 39, y + 13), (x, y + 19), (x + 39, y + 13), (x + 41, y + 32), (x + 27, y + 48), (x, y + 53), (x - 27, y + 48), (x - 41, y + 32)]
        self.brush.shape(smooth(wrap, 7), scarf, lambda details: self._wraps(details, scarf, y + 27, y + 48))
        turban = [
            (x - 46, y - 14), (x - 43, y - 36), (x - 26, y - 55), (x, y - 61), (x + 26, y - 55), (x + 43, y - 36), (x + 46, y - 14),
            (x + 28, y - 7), (x, y - 5), (x - 28, y - 7)]
        self.brush.shape(smooth(turban, 7), sand, lambda details: self._wraps(details, sand, y - 46, y - 12))
        if turn.facing() > -0.05:
            self._turban_jewel()
        if turn.is_away:
            self._scarf_tail(scarf)

    def _wraps(self, details, color, top, bottom):
        lean = 7 * self.turn.front
        height = top
        while height < bottom:
            curve = [(self.x - 48, height + lean), (self.x, height + 6), (self.x + 48, height - lean)]
            details.line(smooth(curve, 6, False), darker(color, 0.4), 3.4, 0.7)
            height += 12
        self._shine(details, color)

    def _turban_jewel(self):
        x, y = self.face.at(self.x, 42), self.y - 30
        lean = -self.turn.side * 12
        feather = [(x - 5, y - 5), (x - 7 + lean * 0.5, y - 24), (x + 2 + lean, y - 40), (x + 7 + lean * 0.5, y - 24), (x + 5, y - 5)]
        self.brush.shape(smooth(feather, 5), self.skin.accent, outline=3)
        self.brush.shape(ellipse((x, y), 8 * max(0.6, self.face.facing()), 9), GOLD, outline=3)
        self.brush.shape(ellipse((x, y), 4.4 * max(0.6, self.face.facing()), 5.4), rgb("e2483d"), outline=0)

    def _scarf_tail(self, color):
        turn = self.turn
        x = turn.at(self.x, 32 if not turn.is_away else 16, 180) + (24 if turn.front > 0.9 else 0)
        drift = -turn.side * 22 + self.sway * 5
        for offset, length in ((6, 84), (-5, 98)):
            tail = [
                (x + offset - 7, self.y + 30), (x + offset + 7, self.y + 30), (x + offset + 8 + drift * 0.6, self.y + length * 0.72),
                (x + offset + 9 + drift, self.y + length), (x + offset - 8 + drift, self.y + length - 5), (x + offset - 8 + drift * 0.5, self.y + length * 0.66)]
            self.brush.shape(smooth(tail, 5), color, outline=3.6)

    def _raven(self):
        turn, x, y = self.turn, self.x, self.y
        plumage, sheen = self.skin.hair, self.skin.accent
        for offset, height in ((-13, 62), (13, 60), (0, 72)):
            root = x + offset - turn.side * 8
            tip = root + offset * 0.4 - turn.side * 14
            self.brush.shape([(root - 7, y - 38), (tip, y - height), (root + 7, y - 38)], sheen, outline=3.4)
        self._skull(plumage, lambda details: self._shine(details, sheen))
        self._band(y - 4, rgb("7a5a3a"), 7, 118, 41, 180)
        if turn.facing() < -0.3:
            return
        for angle in (-30, 30):
            depth = self.face.facing(angle)
            if depth < 0.2:
                continue
            lens, width = self.face.at(x, 36, angle), max(0.55, depth)
            self.brush.shape(ellipse((lens, y - 2), 12 * width, 12), GOLD, outline=3)
            self.brush.shape(ellipse((lens, y - 2), 8 * width, 8), rgb("ff9d3c"), outline=2.4)
            self.brush.shape(ellipse((lens - 2, y - 5), 2.2, 2.4), rgb("fff4d8"), outline=0, contrast=0)
        self._beak()

    def _beak(self):
        turn, y = self.turn, self.y
        root, reach = self.face.at(self.x, 36), turn.side * 38
        half = 11 * max(0.45, turn.front)
        beak = [
            (root - half, y + 9), (root + half * 0.6, y + 3), (root + reach * 0.6 + half * 0.5, y + 12), (root + reach + 2, y + 36),
            (root + reach * 0.45, y + 30), (root - half * 0.7, y + 24)]
        self.brush.shape(smooth(beak, 5), rgb("e0b75a"), outline=3.4)

    def _astronomer(self):
        turn, x, y = self.turn, self.x, self.y
        hair = self.skin.hair
        self._orbit()
        self._skull(hair, lambda details: self._strands(details, hair, y - 30, y + 36, 34), 48, 38)
        if self._human_face(self.skin.eyes, rgb("d9dcea"), -1):
            self._soft_nose(y + 18, 36)
            tip = self.face.at(x, 30)
            goatee = [(tip - 13, y + 31), (tip, y + 35), (tip + 13, y + 31), (tip + 7, y + 47), (tip, y + 57), (tip - 7, y + 47)]
            self.brush.shape(smooth(goatee, 5), hair, outline=3)
        self._curls(hair)
        self._band(y - 25, GOLD, 4)
        self._gem(y - 21, rgb("ffe08a"), 7)

    def _curls(self, hair):
        for angle in range(-180, 180, 30):
            depth = self.turn.facing(angle)
            if depth > -0.1:
                self.brush.shape(ellipse((self.turn.at(self.x, 32, angle), self.y - 30 - 9 * max(0, depth)), 11, 11), hair, outline=2.6, contrast=0.6)

    def _orbit(self):
        width = 62 * max(0.34, abs(self.turn.front))
        x, y = self.x - self.turn.side * 10, self.y - 8
        ring = ellipse((x, y), width, 62)
        self.brush.line([*ring, ring[0]], INK, 9)
        self.brush.line([*ring, ring[0]], GOLD, 5)
        for degrees, size, color in ((-150, 8, "7fd2ff"), (-38, 6, "f7dc7a"), (22, 9, "c79bff"), (168, 5, "f7dc7a")):
            angle = math.radians(degrees)
            self.brush.shape(ellipse((x + math.cos(angle) * width, y + math.sin(angle) * 62), size, size), rgb(color), outline=3)

    def _druid(self):
        turn, x, y = self.turn, self.x, self.y
        cloth, beard = self.skin.coat, self.skin.beard
        far_antler, near_antler = self._pair(self._antler)
        far_antler()
        self._skull(cloth, lambda details: self._shine(details, cloth), 52, 42, 42)
        if self._human_face(self.skin.eyes, darker(beard, 0.25), 3, -16, 36, 56):
            self._viking_beard(beard)
        near_antler()
        for angle in range(-180, 180, 24):
            if turn.facing(angle) > 0:
                leaf, lean = turn.at(x, 42, angle), turn.at(0, 6, angle)
                tone = (rgb("6fa23f"), rgb("8dbb4b"))[angle // 24 % 2]
                self.brush.shape(smooth([(leaf - 6, y - 24), (leaf + lean, y - 37), (leaf + 6, y - 24), (leaf, y - 15)], 4), tone, outline=2.8)
        self._gem(y - 27, rgb("e4553a"), 6)

    def _antler(self, angle):
        reach = self.turn.at(0, 1, angle)
        spread = reach * 30 - (1 - abs(reach)) * self.turn.side * 16
        x, y = self.x + 24 * reach, self.y - 38
        color = rgb("b98c5a")
        self.brush.tube([(x + spread * 0.5, y - 12), (x + spread * 0.42 + 2, y - 31)], [4.5, 2.5], color, outline=3.4)
        self.brush.tube(smooth([(x, y), (x + spread * 0.55, y - 13), (x + spread, y - 34)], 5, False), [7 - step * 0.45 for step in range(11)], color, outline=3.6)
        self.brush.tube([(x + spread * 0.72, y - 19), (x + spread * 1.35, y - 24)], [4, 2.4], color, outline=3.4)

    def _void(self):
        turn, x, y = self.turn, self.x, self.y
        cloth, glow = self.skin.coat, self.skin.trim
        point = -turn.side * 22 + 6 * turn.front
        hood = [
            (x + point, y - 76), (x + 17 + point * 0.4, y - 52), (x + 41, y - 20), (x + 46, y + 18), (x + 31, y + 46), (x, y + 53),
            (x - 31, y + 46), (x - 46, y + 18), (x - 41 + point * 0.2, y - 20), (x - 17 + point * 0.6, y - 52)]

        def folds(details):
            self._shine(details, cloth)
            if turn.is_away:
                seam = turn.at(x, 34, 180)
                details.line(smooth([(x + point, y - 76), (seam, y - 10), (seam, y + 54)], 6, False), darker(cloth, 0.5), 4, 0.8)

        self.brush.shape(smooth(hood, 7), cloth, folds)
        opening = self._face_patch(y - 34, y + 42, 45, 56, 14)
        if opening is None or turn.facing() < -0.3:
            return
        self.brush.shape(opening, mix(cloth, glow, 0.35), outline=3.4)
        inner = self._face_patch(y - 28, y + 36, 40, 50, 12)
        if inner:
            self.brush.shape(inner, rgb("120a1e"), outline=0, contrast=0.2)
        self._slanted_eyes(rgb("d98aff"), rgb("ffe9ff"), y + 2, 9)

    def _slanted_eyes(self, color, core, y, size):
        for angle in (-24, 24):
            depth = self.face.facing(angle)
            if depth < 0.22:
                continue
            x, width = self.face.at(self.x, 36, angle), size * max(0.55, depth)
            inner = 1 if angle < 0 else -1
            eye = [(x - inner * width, y - size * 0.7), (x, y - size * 0.35), (x + inner * width, y + size * 0.55), (x - inner * width * 0.3, y + size * 0.6)]
            self.brush.shape(smooth(eye, 4), color, outline=0, contrast=0.2)
            self.brush.shape(ellipse((x, y + 0.5), size * 0.3 * max(0.6, depth), size * 0.34), core, outline=0, contrast=0)

    def _paladin(self):
        turn, x, y = self.turn, self.x, self.y
        steel = self.skin.hair
        if not turn.is_away:
            self._plume()

        def ridge(details):
            self._ridge(details, GOLD, 9)
            self._shine(details, steel, 0.8)

        self._skull(steel, ridge, 52, 42)
        self._band(y - 14, GOLD, 6)
        slit = self._face_patch(y - 8, y + 16, 41, 60)
        if slit and turn.facing() > -0.2:
            self.brush.shape(slit, NIGHT, outline=3)
            self._eyes_in_slit()
            for angle in (-34, -20, 20, 34):
                if self.face.facing(angle) > 0.3:
                    hole = self.face.at(x, 38, angle)
                    self.brush.line([(hole, y + 24), (hole, y + 33)], rgb("201828"), 3.4)
        for angle in (-90, 90):
            if turn.facing(angle) > -0.2:
                self.brush.shape(ellipse((turn.at(x, 41, angle), y + 2), 6 + 3 * max(0, turn.facing(angle)), 9), GOLD, outline=3.2)
        if turn.is_away:
            self._plume()

    def _eyes_in_slit(self):
        for angle in (-22, 22):
            depth = self.face.facing(angle)
            if depth > 0.22:
                x = self.face.at(self.x, 36, angle)
                self.brush.shape(ellipse((x, self.y + 3), 6 * max(0.5, depth), 4.4), rgb("ffe9a3"), outline=0, contrast=0)
                self.brush.shape(ellipse((x + self.face.side * 2, self.y + 3), 2.6, 3.6), self.skin.eyes, outline=0, contrast=0)

    def _plume(self):
        turn, x, y = self.turn, self.x, self.y
        color = self.skin.cape
        if turn.is_away and turn.is_straight:
            plume = [(x - 11, y - 50), (x, y - 70), (x + 11, y - 50), (x + 10 + self.sway * 2, y + 6), (x + self.sway * 3, y + 24), (x - 10 + self.sway * 2, y + 6)]
        else:
            back = turn.at(0, 1, 180) if turn.side > 0.3 else -0.6
            tip = x + back * 58 + self.sway * 2
            plume = [
                (x + 5, y - 46), (x + back * 4, y - 68), (x + back * 34, y - 74), (tip, y - 52), (tip - back * 2, y - 20),
                (x + back * 44, y - 40), (x + back * 24, y - 48)]
        self.brush.shape(smooth(plume, 6), color, lambda details: self._shine(details, color, 0.3))

    def _ronin(self):
        turn, x, y = self.turn, self.x, self.y
        iron, lacquer = self.skin.hair, self.skin.coat
        if not turn.is_away:
            self._neck_guard(iron, lacquer)
        self._skull(iron, None, 48, 40, 38)
        if self._human_face(self.skin.eyes, rgb("231a1e"), 4, -16, 40, 60):
            mask = self._face_patch(y + 13, y + 47, 40, 62)
            self.brush.shape(mask, lacquer, outline=3.2)
            mouth = self.face.span(x, 38, 24)
            if mouth:
                self.brush.line([(mouth[0], y + 31), (mouth[1], y + 31)], NIGHT, 7)
                for ratio in (0.2, 0.5, 0.8):
                    tooth = mouth[0] + (mouth[1] - mouth[0]) * ratio
                    self.brush.line([(tooth, y + 29), (tooth, y + 32)], rgb("f3ead6"), 2.6)
        if turn.is_away:
            self._neck_guard(iron, lacquer)
        dome = [(x - 42, y - 10), (x - 40, y - 34), (x - 23, y - 53), (x, y - 59), (x + 23, y - 53), (x + 40, y - 34), (x + 42, y - 10), (x, y - 6)]

        def ribs(details):
            for angle in range(-150, 181, 30):
                if turn.facing(angle) > 0.1:
                    rib = turn.at(x, 40, angle)
                    details.line(smooth([(x, y - 58), ((x + rib) / 2, y - 46), (rib, y - 8)], 5, False), lighter(iron, 0.25), 3, 0.7)
            self._shine(details, iron)

        self.brush.shape(smooth(dome, 7), iron, ribs)
        self._band(y - 13, lacquer, 8, 100, 45)
        self._crest()

    def _neck_guard(self, iron, lacquer):
        x, y = self.x - self.turn.side * 6, self.y
        for level in range(3):
            top, wide = y - 10 + level * 13, 43 + level * 5
            plate = [(x - wide + 3, top), (x + wide - 3, top), (x + wide + 3, top + 15), (x, top + 19), (x - wide - 3, top + 15)]
            self.brush.shape(plate, iron, lambda details, low=top + 11, half=wide: details.line(
                smooth([(x - half - 4, low), (x, low + 4), (x + half + 4, low)], 5, False), lacquer, 5), 3.6)

    def _crest(self):
        turn, y = self.turn, self.y
        if turn.facing() < -0.05:
            for angle in (-1, 1):
                x = self.x + angle * 25 * abs(turn.front)
                self.brush.shape([(x - 5, y - 46), (x + angle * 11, y - 72), (x + 6, y - 44)], GOLD, outline=3.2)
            return
        x = self.face.at(self.x, 42)
        for side in (-1, 1):
            out = side * 33 * max(0.25, turn.front) + turn.side * 7
            horn = [(x - 4, y - 24), (x + out * 0.7, y - 34), (x + out, y - 66), (x + out * 0.45, y - 46), (x + 4, y - 36)]
            self.brush.shape(smooth(horn, 5), GOLD, outline=3.2)
        self.brush.shape(ellipse((x, y - 27), 7 * max(0.6, turn.front), 7), rgb("d23a3a"), outline=3)

    def _dragon(self):
        turn, x, y = self.turn, self.x, self.y
        plate, bone, edge = self.skin.hair, rgb("d9c6a0"), rgb("5a4d58")
        far_horn, near_horn = self._pair(self._horn)
        far_spike, near_spike = self._pair(lambda angle: self._side_spike(angle, bone, 6, 25, 5, 7))
        far_horn()
        far_spike()

        def scales(details):
            self._shine(details, edge)
            self._ridge(details, edge, 8)

        self._skull(plate, scales, 52, 40)
        mask = self._face_patch(y - 14, y + 46, 41, 60)
        if mask and turn.facing() > -0.3:
            self.brush.shape(mask, darker(plate, 0.3), outline=3.2)
            self._slanted_eyes(rgb("ffa03a"), rgb("fff0b8"), y + 4, 11)
            self._snout(edge)
        near_horn()
        near_spike()
        for level in range(4):
            height = y - 46 + level * 17
            if turn.is_away:
                spine = turn.at(x, 30 + level * 4, 180)
                self.brush.shape([(spine - 9, height + 9), (spine - turn.side * 9, height - 11), (spine + 9, height + 9), (spine, height + 15)], edge, outline=3.2)
        if not turn.is_away:
            tip = x - turn.side * 16
            self.brush.shape([(x - 9, y - 44), (tip, y - 74), (x + 9, y - 44)], edge, outline=3.4)

    def _snout(self, color):
        y = self.y
        middle = self.face.at(self.x, 38) + self.turn.side * 6
        half = 14 * max(0.6, self.face.facing())
        snout = [(middle - half * 0.6, y + 6), (middle + half * 0.6, y + 6), (middle + half, y + 26), (middle, y + 50), (middle - half, y + 26)]
        self.brush.shape(snout, color, outline=3.4)
        for side in (-0.35, 0.35):
            nostril = middle + half * side
            self.brush.line([(nostril, y + 24), (nostril + side * 6, y + 29)], NIGHT, 3)
