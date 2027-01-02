import sys
from pathlib import Path

from PIL import Image

import bosses
from boss_pose import CENTER, FRAMES_PER_TRACK, GROUND, TRACKS, Pose, create_pose
from pen import Pen

PROJECT_DIRECTORY = Path(__file__).resolve().parents[3]
OUTPUT_DIRECTORY = PROJECT_DIRECTORY / "assets" / "bosses"
PORTRAIT_DIRECTORY = PROJECT_DIRECTORY / "assets" / "sprites"
FRAME_SIZE = 48
FRAME_UNIT = 7
OVERSAMPLING = 2
FALL_FLATTENING = 0.3
FALL_SPREAD = 0.06
FLOOR_SHIFT = 2.6
MOVING = (
    "ember_devourer", "forge_heart", "gorrak", "kaelthar", "vexara", "morvhal", "nyxhar", "umbrael", "tide_mother", "winter_queen")
STANDING = ("ember_crystal", "ice_mirror", "plague_spore")


def draw_frame(name, pose, unit):
    pen = Pen(FRAME_SIZE, FRAME_SIZE, name, unit * OVERSAMPLING)
    with pen.moved(CENTER, GROUND + FLOOR_SHIFT, 0, 1 + pose.fall * FALL_SPREAD, 1 - pose.fall * FALL_FLATTENING):
        with pen.moved(-CENTER, -GROUND):
            getattr(bosses, f"draw_{name}")(pen, pose)
    size = FRAME_SIZE * unit
    return pen.to_image().resize((size, size), Image.LANCZOS)


def draw_sheet(name, tracks):
    size = FRAME_SIZE * FRAME_UNIT
    sheet = Image.new("RGBA", (size * FRAMES_PER_TRACK, size * len(tracks)))
    for row, track in enumerate(tracks):
        for column in range(FRAMES_PER_TRACK):
            sheet.paste(draw_frame(name, create_pose(track, column), FRAME_UNIT), (column * size, row * size))
    return sheet


def main(names):
    OUTPUT_DIRECTORY.mkdir(parents=True, exist_ok=True)
    for name in names or (*MOVING, *STANDING):
        tracks = TRACKS if name in MOVING else ("idle",)
        draw_sheet(name, tracks).save(OUTPUT_DIRECTORY / f"{name}.png", optimize=True)
        draw_frame(name, Pose(), FRAME_UNIT).save(PORTRAIT_DIRECTORY / f"{name}.png", optimize=True)
        print(name)


if __name__ == "__main__":
    main(sys.argv[1:])
