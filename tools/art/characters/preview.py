import sys
from pathlib import Path

from PIL import Image

from body import BodyPainter
from gait import WALK_FRAMES, idle
from generate_characters import YAWS, list_steps
from puppet import CANVAS, Aim, Puppet, blend, load_table
from skins import SKINS
from turn import Turn

GRASS = (112, 132, 108)
ATTACK_TIMES = (0, 0.14, 0.24, 0.32, 0.42, 0.7, 0.85)
ATTACKS = {"viking": "slash", "plate": "slash", "duelist": "backslash", "wizard": "cast_swing", "ranger": "bow_shot"}
BLADE_REST_ANGLE = -29
LOADOUTS = {"viking": ("axe_iron", "shield"), "wizard": ("staff_fire", None), "duelist": ("sword_north", None), "ranger": ("bow_hunting", None), "plate": ("axe_iron", "shield")}


def pose_rows(skin, weapon, shield):
    puppet = Puppet(skin, weapon, shield)
    for name, steps in zip(("parado", "andando"), list_steps(skin.build)):
        for yaw in YAWS:
            painter = BodyPainter(skin, Turn(yaw))
            yield (name, yaw), [puppet.compose(painter.draw(step), painter.shoulders(step), step, painter.turn) for step in steps]


def soften(ratio, ease):
    if ease == "In":
        return ratio * ratio
    if ease == "Out":
        return 1 - (1 - ratio) ** 2
    return ratio if ease == "Linear" else ratio * ratio * (3 - 2 * ratio)


def sample_motion(motion, progress):
    previous = [key for key in motion["keys"] if key["at"] <= progress][-1]
    following = next((key for key in motion["keys"] if key["at"] > progress), previous)
    span = following["at"] - previous["at"]
    ratio = soften((progress - previous["at"]) / span, following.get("ease")) if span else 0
    return [blend(previous.get(name, 0), following.get(name, 0), ratio) for name in ("weaponAngle", "weaponReach", "weaponRaise", "draw", "hold")]


def save_attack_sheet(skin, weapon, shield, path):
    puppet, step = Puppet(skin, weapon, shield), idle(0)
    motion = next(entry for entry in load_table("hero_motions")["motions"] if entry["id"] == ATTACKS[skin.outfit])
    rest = 0 if skin.outfit in ("wizard", "ranger") else BLADE_REST_ANGLE
    cell = CANVAS // 2
    sheet = Image.new("RGB", (cell * len(ATTACK_TIMES), cell * len(YAWS)), GRASS)
    for row, yaw in enumerate(YAWS):
        painter = BodyPainter(skin, Turn(yaw))
        body = painter.draw(step)
        for column, progress in enumerate(ATTACK_TIMES):
            angle, *pose = sample_motion(motion, progress)
            frame = puppet.compose(body, painter.shoulders(step), step, painter.turn, Aim(90 - yaw, rest + angle, *pose))
            small = frame.resize((cell, cell), Image.Resampling.LANCZOS)
            sheet.paste(small, (column * cell, row * cell), small)
    sheet.save(path)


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
    save_attack_sheet(skin, weapon, shield, folder / f"{skin.id}_{weapon}_ataque.png")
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
