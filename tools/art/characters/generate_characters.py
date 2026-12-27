import json
import os
import sys
from multiprocessing import Pool
from pathlib import Path

from PIL import Image

from arms import UPPER_LENGTH, draw_arm_sheet
from body import CENTER, FRAME_SIZE, BodyPainter
from gait import IDLE_FRAMES, WALK_FRAMES, idle, stride
from puppet import ORIGIN, Puppet
from skins import SKINS
from turn import Turn

ART_DIRECTORY = Path(__file__).resolve().parent
PROJECT_DIRECTORY = ART_DIRECTORY.parents[2]
SKIN_DIRECTORY = PROJECT_DIRECTORY / "assets" / "skins"


YAWS = (0, 45, 90, 135, 180)
SPIN_FRAMES = 16


def list_steps(build):
    return [idle(frame) for frame in range(IDLE_FRAMES)], [stride(frame, build.reach, build.lift) for frame in range(WALK_FRAMES)]


def draw_body_sheet(skin):
    rows = [(yaw, steps) for steps in list_steps(skin.build) for yaw in YAWS]
    sheet = Image.new("RGBA", (FRAME_SIZE * WALK_FRAMES, FRAME_SIZE * len(rows)))
    for row, (yaw, steps) in enumerate(rows):
        painter = BodyPainter(skin, Turn(yaw))
        for column, step in enumerate(steps):
            sheet.paste(painter.draw(step), (column * FRAME_SIZE, row * FRAME_SIZE))
    return sheet


def draw_spin_sheet(skin):
    sheet = Image.new("RGBA", (FRAME_SIZE * SPIN_FRAMES, FRAME_SIZE))
    for column in range(SPIN_FRAMES // 2 + 1):
        frame = BodyPainter(skin, Turn(column * 360 / SPIN_FRAMES)).draw(idle(0))
        sheet.paste(frame.transpose(Image.Transpose.FLIP_LEFT_RIGHT), (column * FRAME_SIZE, 0))
        sheet.paste(frame, ((SPIN_FRAMES - column) % SPIN_FRAMES * FRAME_SIZE, 0))
    return sheet


def save_skin(skin):
    folder = SKIN_DIRECTORY / skin.id
    draw_body_sheet(skin).save(folder / "body.png")
    draw_spin_sheet(skin).save(folder / "spin.png")
    draw_arm_sheet(skin).save(folder / "arms.png")
    draw_portrait(skin).save(folder / "portrait.png")
    return skin.id


def draw_portrait(skin):
    painter = BodyPainter(skin, Turn(0))
    step = idle(0)
    portrait = Puppet(skin).compose(painter.draw(step), painter.shoulders(step), step, painter.turn)
    left, top = ORIGIN[0] - CENTER, ORIGIN[1] - 250
    return portrait.crop((left, top, left + FRAME_SIZE, top + FRAME_SIZE))


def list_shoulders(skin, steps):
    painters = [BodyPainter(skin, Turn(yaw)) for yaw in YAWS]
    return [
        [[round(value - CENTER, 1) for point in painter.shoulders(step) for value in point] for step in steps] for painter in painters]


def save_rigs():
    lines = []
    for skin in SKINS:
        standing, walking = (list_shoulders(skin, steps) for steps in list_steps(skin.build))
        lines.append(json.dumps({"skinId": skin.id, "armSegment": UPPER_LENGTH, "idle": standing, "walk": walking}, separators=(",", ":")))
    (PROJECT_DIRECTORY / "data" / "skin_rigs.json").write_text("[\n  " + ",\n  ".join(lines) + "\n]\n", encoding="utf-8", newline="\n")


def main():
    wanted = sys.argv[1:]
    skins = [skin for skin in SKINS if not wanted or skin.id in wanted]
    save_rigs()
    with Pool(min(8, os.cpu_count() or 1)) as pool:
        for skin_id in pool.imap(save_skin, skins):
            print(skin_id, flush=True)


if __name__ == "__main__":
    main()
