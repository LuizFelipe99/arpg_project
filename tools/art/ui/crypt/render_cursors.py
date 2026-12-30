import argparse
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import scene
from shapes import add_ball, add_gem, add_horn, add_mesh, add_plate
from surfaces import create_enamel, create_surfaces, create_worn

CANVAS = 60
TIP = (5, 5)
LEAN = math.radians(48)


def along(distance, side=0.0):
    direction = (math.cos(LEAN), math.sin(LEAN))
    return (
        TIP[0] + direction[0] * distance - direction[1] * side,
        TIP[1] + direction[1] * distance + direction[0] * side)


def add_shard(sections, material, floor=0.1):
    vertices, faces = [scene.to_world(*along(sections[0][0], sections[0][2]), 0.7)], []
    for distance, half_width, shift, height in sections[1:]:
        for side, level in ((-1, floor), (-0.72, height * 0.72), (0.1, height), (1, floor)):
            vertices.append(scene.to_world(*along(distance, shift + side * half_width), level))
    faces += [(0, 1 + corner, 2 + corner) for corner in range(3)]
    for section in range(len(sections) - 2):
        start = 1 + section * 4
        faces += [(start + corner, start + corner + 4, start + corner + 5, start + corner + 1) for corner in range(3)]
    add_mesh("Shard", vertices, faces, material, False)


def add_cross_plate(points, bottom, top, material, bevel):
    add_plate([along(distance, side) for distance, side in points], bottom, top, material, bevel)


def build_dagger(surfaces):
    steel = create_enamel("Steel", (0.52, 0.55, 0.62), 0, 0.2)
    add_shard([(0, 0, 0, 0), (13, 7, 0, 1.5), (33, 8.4, 0, 1.9), (38, 6, 0, 1.7)], steel)
    guard = [(34, -14), (39, -11), (38, 0), (39, 11), (34, 14), (41, 13), (45, 4), (45, -4), (41, -13)]
    add_cross_plate(guard, 0.3, 1.9, surfaces["gold"], 0.2)
    grip = [(44, -3.4), (60, -3), (60, 3), (44, 3.4)]
    add_cross_plate(grip, 0.2, 1.5, surfaces["horn"], 0.4)
    for distance in (48, 52, 56):
        band = [(distance, -3.9), (distance + 1.5, -3.9), (distance + 1.5, 3.9), (distance, 3.9)]
        add_cross_plate(band, 0.3, 1.75, surfaces["gold"], 0.12)
    add_gem(*along(41), 1.9, 0.36, surfaces["ruby"], surfaces["gold"])
    add_ball(scene.to_world(*along(62), 1.0), 0.42, surfaces["gold"])


def build_claw(surfaces):
    bone = create_worn(
        "Claw", [(0.3, (0.4, 0.29, 0.17)), (0.7, (0.82, 0.7, 0.5))], 0.9, 4, [(0.0, 1.0), (1.0, 1.0)], 0.35)
    add_horn([(46, 49, 1.0), (44, 32, 1.4), (30, 15, 1.4), (5, 5, 0.8)], 1.2, bone)
    base = [(33, 45), (58, 45), (56, 56), (47, 59), (36, 56)]
    add_plate(base, 0.2, 2.2, surfaces["iron"], 0.3)
    trim = [(31.5, 41.5), (59, 41.5), (59, 46), (31.5, 46)]
    add_plate(trim, 0.3, 2.45, surfaces["gold"], 0.2)
    add_gem(45.5, 51, 2.2, 0.42, surfaces["ruby"], surfaces["gold"])


def build_crystal(surfaces):
    crystal = create_enamel("Crystal", (0.012, 0.13, 0.62), 0.22, 0.1)
    add_shard([(20, 0, -13, 0), (30, 3.2, -10, 1.0), (46, 4, -5, 1.2)], crystal)
    add_shard([(24, 0, 13, 0), (32, 3, 10, 0.9), (46, 4, 5, 1.1)], crystal)
    add_shard([(0, 0, 0, 0), (15, 6.6, 0, 1.6), (36, 8.4, 0, 2.0), (47, 6, 0, 1.8)], crystal)
    setting = [(42, -10), (47, -11), (55, -6), (62, 0), (55, 6), (47, 11), (42, 10), (45, 0)]
    add_cross_plate(setting, 0.3, 2.3, surfaces["iron"], 0.25)
    rim = [(41, -10.5), (43.5, -10.5), (47, 0), (43.5, 10.5), (41, 10.5), (44, 0)]
    add_cross_plate(rim, 0.4, 2.5, surfaces["gold"], 0.12)
    add_ball(scene.to_world(*along(53), 2.3), 0.28, surfaces["gold"], (1, 1, 0.7))


CURSORS = {"dagger": build_dagger, "claw": build_claw, "crystal": build_crystal}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--cursors", nargs="*", choices=tuple(CURSORS), default=tuple(CURSORS))
    parser.add_argument("--samples", type=int, default=128)
    parser.add_argument("--density", type=float, default=10)
    arguments = parser.parse_args()
    arguments.output.mkdir(parents=True, exist_ok=True)
    for name in arguments.cursors:
        scene.prepare_scene(CANVAS, CANVAS, arguments.density, arguments.samples)
        CURSORS[name](create_surfaces())
        scene.render_to(arguments.output.resolve() / f"cursor_{name}.png")


if __name__ == "__main__":
    main()
