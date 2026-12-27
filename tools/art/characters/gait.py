import math
from dataclasses import dataclass

GROUND = 250
ANKLE_HEIGHT = 13
IDLE_FRAMES = 8
WALK_FRAMES = 12
LIFT_OFF = 10


@dataclass(frozen=True)
class Foot:
    along: float
    height: float
    pitch: float
    lift: float


@dataclass(frozen=True)
class Step:
    near: Foot
    far: Foot
    bob: float
    sway: float
    swing: float
    phase: float
    is_walking: bool


def solve_knee(hip, ankle, length):
    reach_x, reach_y = ankle[0] - hip[0], ankle[1] - hip[1]
    distance = min(math.hypot(reach_x, reach_y), length * 1.999)
    bend = math.sqrt(max(0.0, length * length - distance * distance / 4))
    scale = max(distance, 0.001)
    return hip[0] + reach_x / 2 + reach_y / scale * bend, hip[1] + reach_y / 2 - reach_x / scale * bend


def idle(frame):
    breath = math.sin(frame / IDLE_FRAMES * math.tau)
    return Step(Foot(4, 0, 0, 0), Foot(-4, 0, 0, 0), breath * 1.3, breath * 1.2, 0, 0, False)


def stride(frame, reach, height):
    phase = frame / WALK_FRAMES
    return Step(
        _place_foot(phase, reach, height),
        _place_foot((phase + 0.5) % 1, reach, height),
        3.2 * math.cos(phase * 2 * math.tau),
        math.sin(phase * math.tau),
        math.cos(phase * math.tau),
        phase,
        True)


def _place_foot(phase, reach, height):
    if phase < 0.5:
        ratio = phase * 2
        push = max(0.0, (ratio - 0.6) / 0.4)
        land = max(0.0, 1 - ratio / 0.25)
        return Foot(reach * (1 - 2 * ratio), push * LIFT_OFF + land * 1.5, push * 32 - land * 16, 0)
    ratio = (phase - 0.5) * 2
    ease = (1 - math.cos(ratio * math.pi)) / 2
    lift = math.sin(ratio * math.pi) ** 0.8
    return Foot(-reach + 2 * reach * ease, LIFT_OFF * (1 - ratio) + height * lift, 46 - 62 * ease, lift)
