import math
import sys
from pathlib import Path

from PIL import Image

import archers
import mages
import warriors
from anatomy import FRAME_COUNT, Pose
from brush import FRAME_SIZE, Brush

SKIN_DIRECTORY = Path(__file__).resolve().parents[3] / "assets" / "skins"
HEROES = {
    "mage_astronomer": (mages.draw_astronomer_front, mages.draw_astronomer_back),
    "mage_druid": (mages.draw_druid_front, mages.draw_druid_back),
    "mage_void": (mages.draw_herald_front, mages.draw_herald_back),
    "warrior_sun": (warriors.draw_paladin_front, warriors.draw_paladin_back),
    "warrior_ronin": (warriors.draw_ronin_front, warriors.draw_ronin_back),
    "warrior_dragon": (warriors.draw_dragon_front, warriors.draw_dragon_back),
    "archer_elf": (archers.draw_elf_front, archers.draw_elf_back),
    "archer_raven": (archers.draw_raven_front, archers.draw_raven_back),
    "archer_nomad": (archers.draw_nomad_front, archers.draw_nomad_back),
}

SPIN_FRAME_COUNT = 16
NARROWEST_TURN = 0.55
TURNED_HEROES = ("mage_astronomer", "mage_druid", "warrior_dragon")


def render_frame(draw_hero, pose):
    brush = Brush()
    draw_hero(brush, pose)
    brush.surface.flush()
    pixels = Image.frombuffer(
        "RGBa", (FRAME_SIZE, FRAME_SIZE), bytes(brush.surface.get_data()), "raw", "BGRa", 0, 1)
    return pixels.convert("RGBA")


def build_sheet(hero_id):
    draw_front, draw_back = HEROES[hero_id]
    sheet = Image.new("RGBA", (FRAME_SIZE * FRAME_COUNT, FRAME_SIZE * 4), (0, 0, 0, 0))
    rows = ((draw_front, False), (draw_front, True), (draw_back, False), (draw_back, True))
    for row, (draw_hero, is_walking) in enumerate(rows):
        for frame_index in range(FRAME_COUNT):
            frame = render_frame(draw_hero, Pose.at(frame_index, is_walking))
            sheet.paste(frame, (frame_index * FRAME_SIZE, row * FRAME_SIZE))
    return sheet


def turn_frame(front, back, angle):
    facing = math.cos(angle)
    is_front = facing > -0.01
    frame = front if is_front else back
    if is_front and math.sin(angle) > 0.01:
        frame = frame.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
    width = round(FRAME_SIZE * (NARROWEST_TURN + (1 - NARROWEST_TURN) * abs(facing)))
    turned = Image.new("RGBA", frame.size, (0, 0, 0, 0))
    turned.paste(frame.resize((width, FRAME_SIZE), Image.Resampling.LANCZOS), ((FRAME_SIZE - width) // 2, 0))
    return turned


def build_spin(hero_id):
    front, back = (render_frame(draw_hero, Pose.at(0, False)) for draw_hero in HEROES[hero_id])
    spin = Image.new("RGBA", (FRAME_SIZE * SPIN_FRAME_COUNT, FRAME_SIZE), (0, 0, 0, 0))
    for frame_index in range(SPIN_FRAME_COUNT):
        turned = turn_frame(front, back, frame_index / SPIN_FRAME_COUNT * math.tau)
        spin.paste(turned, (frame_index * FRAME_SIZE, 0))
    return spin


def main(hero_ids):
    for hero_id in hero_ids or HEROES:
        folder = SKIN_DIRECTORY / hero_id
        folder.mkdir(parents=True, exist_ok=True)
        build_sheet(hero_id).save(folder / "body.png", optimize=True)
        if hero_id in TURNED_HEROES:
            build_spin(hero_id).save(folder / "spin.png", optimize=True)
        print(hero_id)


if __name__ == "__main__":
    main(sys.argv[1:])
