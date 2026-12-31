import math
from dataclasses import dataclass

FRAMES_PER_TRACK = 8
TRACKS = ("idle", "run", "attack", "death")
GROUND = 45
CENTER = 24


@dataclass(frozen=True)
class Pose:
    breath: float = 0.0
    step: float = 0.0
    bob: float = 0.0
    lift: float = 0.0
    slam: float = 0.0
    glow: float = 0.5
    turn: float = 0.0
    fall: float = 0.0

    @property
    def rise(self):
        return self.breath * 0.35 - self.bob * 0.9 + self.slam * 1.5 - self.lift * 0.7

    @property
    def jaw(self):
        return max(self.slam, self.lift * 0.35)


def smooth(value):
    value = max(0.0, min(1.0, value))
    return value * value * (3 - 2 * value)


def create_pose(track, frame):
    angle = math.tau * frame / FRAMES_PER_TRACK
    progress = frame / (FRAMES_PER_TRACK - 1)
    if track == "idle":
        return Pose(breath=math.sin(angle), glow=0.5 + 0.5 * math.sin(angle), turn=angle)
    if track == "run":
        return Pose(step=math.sin(angle), bob=abs(math.sin(angle)), glow=0.6, turn=angle)
    if track == "attack":
        lift = smooth(progress / 0.38) if progress < 0.38 else 1 - smooth((progress - 0.38) / 0.16)
        slam = smooth((progress - 0.38) / 0.16) if progress < 0.62 else 1 - smooth((progress - 0.62) / 0.38)
        return Pose(lift=lift, slam=slam, glow=0.5 + 0.5 * max(lift, slam), turn=angle)
    return Pose(fall=smooth(progress), glow=0.5 * (1 - progress), breath=-progress, turn=angle * 0.4)
