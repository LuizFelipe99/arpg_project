import math

from brush import darker, ellipse, lighter, rgb, smooth

SKIN = rgb("f2b98d")
WHITE = rgb("fbfbff")
INK = rgb("20141a")


class HeadPainter:
    def __init__(self, brush, skin, turn, center, sway):
        self.brush = brush
        self.skin = skin
        self.turn = turn
        self.face = turn.face
        self.x, self.y = center
        self.sway = sway
        self.flesh = skin.flesh or SKIN

    def draw(self):
        {"viking": self._viking, "wizard": self._wizard, "duelist": self._duelist, "ranger": self._ranger}[self.skin.outfit]()

    def _eyes(self, y, radius, size, iris, brow, brow_tilt, spread=23):
        for angle in (-spread, spread):
            depth = self.face.facing(angle)
            if depth < 0.22:
                continue
            x = self.face.at(self.x, radius, angle)
            width = size * max(0.5, depth)
            self.brush.shape(ellipse((x, y), width, size * 1.18), WHITE, outline=1.6, contrast=0.2)
            look = x + self.face.side * width * 0.32
            self.brush.shape(ellipse((look, y + 1), width * 0.58, size * 0.78), iris, outline=0, contrast=0.5)
            self.brush.shape(ellipse((look, y + 1), width * 0.3, size * 0.44), INK, outline=0, contrast=0)
            self.brush.shape(ellipse((look - 1.4, y - 2), 1.5, 1.7), WHITE, outline=0, contrast=0)
            inner = 1 if angle < 0 else -1
            brow_line = [(x - inner * width * 1.25, y - size * 1.75), (x + inner * width * 1.1, y - size * 1.75 + brow_tilt)]
            self.brush.line(brow_line, brow, 4)

    def _nose(self, y, radius, size, color=None):
        if self.face.facing() < -0.1:
            return
        x = self.face.at(self.x, radius + size * 0.55)
        self.brush.shape(ellipse((x, y), size * 0.9, size), color or self.flesh, outline=2.4)

    def _mouth(self, y, radius):
        ends = self.face.span(self.x, radius, 13)
        if ends and self.face.facing() > -0.05:
            left, right = ends
            self.brush.line(smooth([(left, y - 1), ((left + right) / 2, y + 2), (right, y - 1)], 5, False), rgb("a04a3c"), 2.4)

    def _face_patch(self, top, bottom, radius, half_angle, fringe=0):
        ends = self.face.span(self.x, radius, half_angle)
        if ends is None:
            return None
        left, right = ends
        middle, height = (left + right) / 2, bottom - top
        return smooth([
            (left, top + fringe), (middle, top), (right, top + fringe), (right + 0.5, top + height * 0.55),
            (middle + (right - left) * 0.27, bottom - 7), (middle, bottom), (middle - (right - left) * 0.27, bottom - 7),
            (left - 0.5, top + height * 0.55)], 7)

    def _viking(self):
        turn, brush, x, y = self.turn, self.brush, self.x, self.y
        beard = self.skin.beard
        self._horn(90 if turn.side >= 0 else -90)
        if turn.is_away or turn.side > 0.6:
            self._braid(beard, behind=not turn.is_away)
        hair = [(x - 37, y - 16), (x + 37, y - 16), (x + 38, y + 14), (x + 27, y + 36), (x, y + 41), (x - 27, y + 36), (x - 38, y + 14)]
        brush.shape(smooth(hair, 7), beard, lambda details: self._strands(details, beard, y - 10, y + 42, 36))
        face = self._face_patch(y - 14, y + 30, 37, 66)
        if face and turn.facing() > -0.3:
            brush.shape(face, SKIN, outline=3)
            self._eyes(y + 3, 35, 7, rgb("3f7f96"), darker(beard, 0.35), 5)
        self._viking_beard(beard)
        self._helmet()
        if turn.is_away:
            self._braid(beard, behind=False)
        self._horn(-90 if turn.side >= 0 else 90)

    def _viking_beard(self, color):
        turn, brush, x, y = self.face, self.brush, self.x, self.y
        ends = turn.span(x, 39, 72)
        if ends is None or turn.facing() < -0.45:
            return
        left, right = ends
        tip = turn.at(x, 17) + self.sway
        beard = [
            (left, y + 12), ((left + right) / 2, y + 17), (right, y + 12), (right + turn.side * 2, y + 36),
            ((right + tip * 2) / 3 + 5, y + 66), (tip + 6, y + 84), (tip - 6, y + 84), ((left + tip * 2) / 3 - 5, y + 66), (left - 1, y + 36)]
        brush.shape(smooth(beard, 7), color, lambda details: self._beard_folds(details, color, left, right, tip, y))
        if turn.facing() > -0.1:
            self._nose(y + 13, 36, 6)
            self._moustache(color, y + 21, 38, 46)
        ring = [(tip - 9, y + 75), (tip + 9, y + 75), (tip + 8, y + 85), (tip - 8, y + 85)]
        brush.shape(ring, self.skin.accent, outline=3.4)

    @staticmethod
    def _beard_folds(details, color, left, right, tip, y):
        for ratio in (0.25, 0.5, 0.75):
            start = left + (right - left) * ratio
            details.line(smooth([(start, y + 30), ((start + tip) / 2, y + 56), (tip + (ratio - 0.5) * 8, y + 78)], 5, False), darker(color, 0.35), 3, 0.7)
        shine = left + (right - left) * 0.16
        details.line([(shine, y + 26), (shine + 5, y + 48)], lighter(color, 0.5), 4, 0.7)

    def _moustache(self, color, y, radius, half_angle):
        left, right = self.face.span(self.x, radius, half_angle)
        middle = min(max(self.face.at(self.x, radius), left + 2), right)
        for end in (left - 3, right + 3):
            if abs(end - middle) < 7:
                continue
            wing = [(middle, y - 6), ((middle + end) / 2, y - 7), (end, y + 5), ((middle + end) / 2, y + 6), (middle, y + 2)]
            self.brush.shape(smooth(wing, 6), lighter(color, 0.1), outline=3)

    def _strands(self, details, color, top, bottom, width):
        for angle in range(-150, 181, 30):
            if self.turn.facing(angle) > 0.2:
                strand = self.turn.at(self.x, width, angle)
                details.line([(strand, top), (self.x + (strand - self.x) * 0.9, bottom)], darker(color, 0.35), 3, 0.7)

    def _braid(self, color, behind):
        x = self.turn.at(self.x, 30 if behind else 14, 180) + self.sway
        for knot in range(4):
            tone = lighter(color, 0.12) if knot % 2 else color
            self.brush.shape(ellipse((x + self.sway * 0.4 * knot, self.y + 36 + knot * 10), 8 - knot * 0.7, 7), tone, outline=3.4)
        tail = x + self.sway * 1.6
        self.brush.shape([(tail - 6, self.y + 72), (tail + 6, self.y + 72), (tail + 5, self.y + 80), (tail - 5, self.y + 80)], self.skin.accent, outline=3)

    def _helmet(self):
        turn, x, y = self.turn, self.x, self.y
        steel = rgb("a9b3c6")
        dome = [(x - 42, y - 14), (x - 40, y - 40), (x - 24, y - 60), (x, y - 67), (x + 24, y - 60), (x + 40, y - 40), (x + 42, y - 14)]

        def ridge(details):
            arc = [math.radians(angle) for angle in range(0, 181, 10)]
            visible = [
                (x + 42 * math.cos(angle) * turn.side, y - 14 - 53 * math.sin(angle)) for angle in arc
                if math.cos(angle) * turn.front > -0.12]
            if len(visible) > 1:
                details.line(visible, darker(self.skin.accent, 0.5), 15)
                details.line(visible, self.skin.accent, 10)
            details.line(smooth([(x - 32, y - 28), (x - 25, y - 46), (x - 12, y - 57)], 5, False), lighter(steel, 0.75), 6, 0.7)

        self.brush.shape(smooth(dome, 8, False), steel, ridge)
        band = [(x - 45, y - 20), (x, y - 15), (x + 45, y - 20), (x + 45, y - 9), (x, y - 3), (x - 45, y - 9)]
        self.brush.shape(band, self.skin.accent, outline=4)
        if turn.facing() > -0.1:
            guard = self.face.at(x, 40)
            width = 3 + 3 * max(0, turn.front)
            self.brush.shape([(guard - width, y - 20), (guard + width, y - 20), (guard + width - 1, y + 9), (guard, y + 13), (guard - width + 1, y + 9)], steel, outline=3)

    def _horn(self, angle):
        turn = self.turn
        reach = turn.at(0, 1, angle)
        inward = 1 - abs(reach)
        base_x, base_y = self.x + 36 * reach - 4 * inward * turn.side, self.y - 26
        out = reach * 46 - inward * turn.side * 26
        color = rgb("ead9b0") if turn.facing(angle) > -0.4 else rgb("c9b68d")
        curve = smooth([(base_x, base_y), (base_x + out * 0.5, base_y - 5), (base_x + out * 0.88, base_y - 21), (base_x + out, base_y - 44)], 6, False)
        radii = [10.5 - 8.5 * (step / (len(curve) - 1)) ** 1.2 for step in range(len(curve))]
        tip = ellipse(curve[-1], 12, 15)
        self.brush.tube(curve, radii, color, lambda details: details.patch(tip, rgb("a98a5e")), 4)

    def _wizard(self):
        turn, brush, x, y = self.turn, self.brush, self.x, self.y
        hair = rgb("eceef8")
        back = [(x - 33, y - 18), (x + 33, y - 18), (x + 35, y + 16), (x + 24, y + 44), (x, y + 50), (x - 24, y + 44), (x - 35, y + 16)]
        brush.shape(smooth(back, 7), hair, lambda details: self._strands(details, hair, y - 10, y + 52, 32), contrast=0.7)
        face = self._face_patch(y - 18, y + 26, 34, 62)
        if face and turn.facing() > -0.3:
            brush.shape(face, SKIN, outline=3)
            self._eyes(y + 1, 32, 7, rgb("31508f"), rgb("c3c8dc"), 2)
        ends = self.face.span(x, 35, 68)
        if ends and turn.facing() > -0.45:
            left, right = ends
            tip = self.face.at(x, 15) + self.sway * 1.4
            beard = [
                (left, y + 10), ((left + right) / 2, y + 15), (right, y + 10), (right + turn.side * 3, y + 38),
                ((right + tip) / 2 + 3, y + 76), (tip, y + 110), ((left + tip) / 2 - 3, y + 76), (left - 1, y + 38)]
            brush.shape(smooth(beard, 7), hair, lambda details: self._beard_folds_long(details, left, right, tip, y), contrast=0.7)
            if turn.facing() > -0.1:
                self._nose(y + 10, 33, 7, rgb("eea07c"))
                self._moustache(hair, y + 19, 35, 44)
        self._hat()

    @staticmethod
    def _beard_folds_long(details, left, right, tip, y):
        for ratio in (0.24, 0.5, 0.76):
            start = left + (right - left) * ratio
            details.line(smooth([(start, y + 28), ((start + tip) / 2, y + 66), (tip, y + 106)], 5, False), rgb("a9afc9"), 3.4, 0.8)

    def _hat(self):
        turn, brush, x, y = self.turn, self.brush, self.x, self.y
        felt = rgb("c23a30")
        curl = -turn.side * 44 - turn.front * 34 + self.sway * 2
        brush.shape(ellipse((x, y - 20), 71, 14), darker(felt, 0.12), outline=4.4)
        brush.tube(
            smooth([(x + curl * 0.12, y - 74), (x + curl * 0.45, y - 91), (x + curl * 0.85, y - 91), (x + curl * 1.15, y - 77)], 4, False),
            [15 - 11 * step / 12 for step in range(13)],
            felt)
        cone = [
            (x - 37, y - 22), (x - 31, y - 48), (x - 20 + curl * 0.16, y - 74), (x - 8 + curl * 0.34, y - 88),
            (x + 8 + curl * 0.3, y - 87), (x + 20 + curl * 0.12, y - 70), (x + 32, y - 46), (x + 37, y - 22), (x, y - 16)]

        def trim(details):
            band = smooth([(x - 46, y - 36), (x, y - 29), (x + 46, y - 36)], 6, False)
            details.line(band, rgb("e9ae3f"), 17)
            details.line(band, rgb("2f3672"), 11)
            details.line(smooth([(x - 22, y - 48), (x - 13, y - 66), (x - 8, y - 78)], 5, False), lighter(felt, 0.6), 5, 0.6)
            details.line(smooth([(x - 26, y - 56), (x, y - 50), (x + 28, y - 57)], 5, False), darker(felt, 0.35), 3, 0.7)

        brush.shape(smooth(cone, 7), felt, trim)
        if turn.facing() > -0.05:
            star_x, star_y = self.face.at(x, 34), y - 31
            width = 4 + 8 * self.face.facing()
            star = [(star_x, star_y - 13), (star_x + width * 0.3, star_y - 4), (star_x + width, star_y), (star_x + width * 0.3, star_y + 4),
                    (star_x, star_y + 13), (star_x - width * 0.3, star_y + 4), (star_x - width, star_y), (star_x - width * 0.3, star_y - 4)]
            brush.shape(star, rgb("ffd66b"), outline=2.6)

    def _duelist(self):
        turn, brush, x, y = self.turn, self.brush, self.x, self.y
        hair = self.skin.hair
        if not turn.is_away:
            self._ponytail(hair)
        skull = [(x - 40, y - 8), (x - 33, y - 36), (x, y - 51), (x + 33, y - 36), (x + 40, y - 8), (x + 34, y + 20), (x + 14, y + 38), (x - 14, y + 38), (x - 34, y + 20)]
        brush.shape(smooth(skull, 8), hair, lambda details: self._hair_shine(details, hair, x, y))
        face = self._face_patch(y - 20, y + 44, 38, 62, 8)
        if face and turn.facing() > -0.3:
            if turn.side > 0.6:
                self._nose(y + 14, 34, 6)
            brush.shape(face, SKIN, outline=3.4)
            self._eyes(y + 5, 34, 7.6, self.skin.eyes, darker(hair, 0.35), 1)
            self._soft_nose(y + 18, 36)
            self._mouth(y + 30, 33)
        self._fringe(hair)
        if turn.is_away:
            self._ponytail(hair)

    def _soft_nose(self, y, radius):
        if self.face.facing() > 0.3:
            x = self.face.at(self.x, radius)
            self.brush.line([(x, y - 5), (x + 2, y), (x - 1.5, y + 1)], darker(self.flesh, 0.3), 2.2)

    @staticmethod
    def _hair_shine(details, hair, x, y):
        details.line(smooth([(x - 27, y - 24), (x - 12, y - 38), (x + 10, y - 40)], 6, False), lighter(hair, 0.7), 7, 0.65)

    def _fringe(self, hair):
        ends = self.face.span(self.x, 40, 68)
        if ends is None or self.face.facing() < -0.45:
            return
        left, right = ends
        x, y = self.x, self.y
        part = left + (right - left) * 0.68
        fringe = [
            (left - 1, y - 12), (left + (right - left) * 0.14, y - 34), (part, y - 42), (right, y - 24), (right + 1, y + 2),
            (part + (right - part) * 0.4, y - 16), (part, y - 25), (left + (right - left) * 0.36, y - 10), (left + 3, y + 1)]
        self.brush.shape(smooth(fringe, 5), hair, outline=3.4)
        for angle in (-66, 66):
            if self.face.facing(angle) < 0.02:
                continue
            lock = self.face.at(x, 39, angle)
            strand = [(lock - 5, y - 16), (lock + 5, y - 16), (lock + 5, y + 10), (lock, y + 29), (lock - 5, y + 10)]
            self.brush.shape(smooth(strand, 5), hair, outline=3.2)

    def _ponytail(self, hair):
        turn = self.turn
        base_x, base_y = turn.at(self.x, 36, 180), self.y - 14
        if turn.is_away:
            base_x, base_y = turn.at(self.x, 16, 180), self.y + 2
        fall = -turn.side * 36 + max(0, turn.front) * 40 + self.sway * 3
        if turn.front > 0.9:
            base_x += 30
        tip = (base_x + fall, self.y + 62 + abs(turn.front) * 14)
        middle = ((base_x + tip[0]) / 2, (base_y + tip[1]) / 2)
        bulge = 10
        tail = [
            (base_x - 7, base_y), (base_x + 7, base_y - 4), (middle[0] + bulge, middle[1] - 6),
            (tip[0] + 2, tip[1] - 8), tip, (tip[0] - 5, tip[1] - 10), (middle[0] - bulge, middle[1] + 8)]
        self.brush.shape(smooth(tail, 7), hair, lambda details: details.line([(base_x + 1, base_y + 8), middle, (tip[0], tip[1] - 8)], darker(hair, 0.3), 3, 0.6))
        if turn.is_away or turn.side > 0.6:
            tie = ellipse((base_x, base_y + 1), 9, 5.5)
            self.brush.shape(tie, darker(self.skin.coat, 0.4), outline=3.2)

    def _ranger(self):
        turn, brush, x, y = self.turn, self.brush, self.x, self.y
        cloth = self.skin.accent
        point = -turn.side * 12
        hood = [
            (x + point * 0.5, y - 62), (x + 32 + point * 0.2, y - 46), (x + 48, y - 8), (x + 46, y + 28), (x + 30, y + 50),
            (x, y + 55), (x - 30, y + 50), (x - 46 + point * 0.4, y + 28), (x - 48 + point * 0.6, y - 8), (x - 32 + point, y - 46)]

        def folds(details):
            details.line(smooth([(x - 34, y - 22), (x - 22, y - 43), (x - 2, y - 52)], 6, False), lighter(cloth, 0.5), 8, 0.5)
            seam = turn.at(x, 38, 180)
            if turn.is_away:
                details.line(smooth([(x + point * 0.5, y - 62), (seam, y - 10), (seam, y + 54)], 6, False), darker(cloth, 0.45), 4, 0.8)
            for offset in (-20, 18):
                details.line(smooth([(x + offset * 1.7, y + 20), (x + offset, y + 40), (x + offset * 0.4, y + 47)], 5, False), darker(cloth, 0.4), 4, 0.6)

        brush.shape(smooth(hood, 8), cloth, folds)
        opening = self._face_patch(y - 32, y + 47, 47, 58, 12)
        if opening is None or turn.facing() < -0.3:
            return
        brush.shape(opening, darker(cloth, 0.62), outline=3.4)
        face = self._face_patch(y - 20, y + 40, 41, 50, 6)
        if face is None:
            return
        brush.shape(face, SKIN, outline=3)
        self._eyes(y + 6, 36, 7, rgb("6d6a35"), rgb("5a3420"), 2, 22)
        self._soft_nose(y + 18, 38)
        self._mouth(y + 28, 35)
        left, right = self.face.span(x, 41, 50)
        hair = [(left, y + 2), (left + 2, y - 14), ((left + right) / 2, y - 21), (right - 1, y - 14), (right, y + 2),
                (left + (right - left) * 0.74, y - 8), ((left + right) / 2, y - 4), (left + (right - left) * 0.26, y - 8)]
        brush.shape(smooth(hair, 5), rgb("6d4022"), outline=2.8)
