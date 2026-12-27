import sys
from pathlib import Path

from PIL import Image

from body import BodyPainter
from gait import WALK_FRAMES
from generate_characters import YAWS, list_steps
from puppet import CANVAS, Puppet
from skins import SKINS
from turn import Turn

GRASS = (112, 132, 108)
LOADOUTS = {"viking": ("axe_iron", "shield"), "wizard": ("staff_fire", None), "duelist": ("sword_north", None), "ranger": ("bow_hunting", None)}


def pose_rows(skin, weapon, shield):
    puppet = Puppet(skin, weapon, shield)
    for name, steps in zip(("parado", "andando"), list_steps(skin.build)):
        for yaw in YAWS:
            painter = BodyPainter(skin, Turn(yaw))
            yield (name, yaw), [puppet.compose(painter.draw(step), painter.shoulders(step), step, painter.turn) for step in steps]


def main():
    skin = next(entry for entry in SKINS if entry.id == sys.argv[1])
    folder = Path(sys.argv[2])
    default_weapon, default_shield = LOADOUTS[skin.outfit]
    weapon = sys.argv[3] if len(sys.argv) > 3 else default_weapon
    shield = sys.argv[4] if len(sys.argv) > 4 else default_shield if len(sys.argv) < 4 else None
    folder.mkdir(parents=True, exist_ok=True)
    rows = dict(pose_rows(skin, weapon, shield))
    cell = CANVAS // 2
    contact = Image.new("RGB", (cell * len(YAWS), cell * 4), GRASS)
    for column, yaw in enumerate(YAWS):
        walking = rows["andando", yaw]
        for row, frame in enumerate((rows["parado", yaw][0], walking[0], walking[3], walking[6])):
            small = frame.resize((cell, cell), Image.Resampling.LANCZOS)
            contact.paste(small, (column * cell, row * cell), small)
    contact.save(folder / f"{skin.id}_{weapon}.png")
    frames = []
    for index in range(WALK_FRAMES):
        frame = Image.new("RGB", (cell * len(YAWS), cell), GRASS)
        for column, yaw in enumerate(YAWS):
            small = rows["andando", yaw][index].resize((cell, cell), Image.Resampling.LANCZOS)
            frame.paste(small, (column * cell, 0), small)
        frames.append(frame)
    frames[0].save(folder / f"{skin.id}_{weapon}.gif", save_all=True, append_images=frames[1:], duration=50, loop=0)


if __name__ == "__main__":
    main()
