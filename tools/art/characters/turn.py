import math
from dataclasses import dataclass


@dataclass(frozen=True)
class Turn:
    yaw: float

    @property
    def side(self):
        return math.sin(math.radians(self.yaw))

    @property
    def front(self):
        return math.cos(math.radians(self.yaw))

    @property
    def face(self):
        if self.yaw <= 40 or self.yaw >= 120:
            return self
        if self.yaw <= 90:
            return Turn(40 + (self.yaw - 40) * 0.6)
        return Turn(70 + (self.yaw - 90) * 5 / 3)

    @property
    def is_straight(self):
        return self.side < 0.35

    @property
    def is_away(self):
        return self.front < -0.05

    def at(self, center, radius, angle=0):
        return center + radius * math.sin(math.radians(self.yaw + angle))

    def facing(self, angle=0):
        return math.cos(math.radians(self.yaw + angle))

    def span(self, center, radius, half_angle, middle=0):
        start, end = self.yaw + middle - half_angle, self.yaw + middle + half_angle
        visible_start, visible_end = max(start, -90), min(end, 90)
        if middle and visible_end <= visible_start:
            visible_start, visible_end = max(start - 360, -90), min(end - 360, 90)
        if visible_end - visible_start < 4:
            return None
        return (
            center + radius * math.sin(math.radians(visible_start)),
            center + radius * math.sin(math.radians(visible_end)))
