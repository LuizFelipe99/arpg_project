import argparse
import random
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import scene
from shapes import (
    add_ball, add_gem, add_horn, add_plate, add_ring, add_stone, add_wire, circle, cut_rectangle, shrink, trace)
from skull import add_skull
from surfaces import create_enamel, create_surfaces

WINDOW_PADDING = 16
WINDOW_CORNER = 112
WINDOW_TILE = 128
WINDOW_SIZE = 2 * WINDOW_CORNER + WINDOW_TILE
STONE_WIDTH = 14
BRACKET = [
    (8, 8), (58, 9), (86, 15.5), (98, 23), (82, 30.5), (52, 34),
    (42, 42), (34, 52), (30.5, 82), (23, 98), (15.5, 86), (9, 58)]
BRACKET_TRIM = [
    (12.5, 12.5), (57, 13.2), (83, 18.5), (90, 23), (80, 27), (50, 30),
    (39, 39), (30, 50), (27, 80), (23, 90), (18.5, 83), (13.2, 57)]
BUTTONS = [
    ("normal", (0.035, 0.032, 0.042), 0.0, "iron"), ("hover", (0.075, 0.022, 0.016), 0.1, "gold"),
    ("pressed", (0.05, 0.01, 0.008), 0.05, "gold"), ("active", (0.15, 0.012, 0.008), 0.1, "gold"),
    ("disabled", (0.016, 0.015, 0.019), 0.0, "dark_iron")]
PLAQUES = {
    "title": ((0.03, 0.027, 0.035), 0.0), "primary": ((0.14, 0.011, 0.008), 0.1),
    "primary_hover": ((0.27, 0.022, 0.01), 0.2), "primary_disabled": ((0.03, 0.028, 0.032), 0.0)}


def mirror(value, is_mirrored):
    return WINDOW_SIZE - value if is_mirrored else value


def add_window_edges(stone):
    start, end = WINDOW_PADDING, WINDOW_SIZE - WINDOW_PADDING
    joints = [WINDOW_CORNER, WINDOW_CORNER + 44, WINDOW_CORNER + 90, WINDOW_CORNER + WINDOW_TILE]
    for index, height in enumerate((0.95, 0.8, 1.02)):
        near, far = joints[index] + 0.6, joints[index + 1] - 0.6
        add_stone(near, start, far, start + STONE_WIDTH, height, stone, index + 1)
        add_stone(near, end - STONE_WIDTH, far, end, height, stone, index + 5)
        add_stone(start, near, start + STONE_WIDTH, far, height, stone, index + 9)
        add_stone(end - STONE_WIDTH, near, end, far, height, stone, index + 13)


def add_window_corner_stones(stone, flips_x, flips_y):
    start, inner = WINDOW_PADDING, WINDOW_PADDING + STONE_WIDTH
    blocks = [
        (start, start, inner + 16, inner, 0.9, 20), (inner + 17, start, WINDOW_CORNER - 0.6, inner, 1.0, 30),
        (start, inner + 1, inner, inner + 32, 0.95, 40), (start, inner + 33, inner, WINDOW_CORNER - 0.6, 0.85, 50)]
    for left, top, right, bottom, height, seed in blocks:
        sides_x = sorted((mirror(left, flips_x), mirror(right, flips_x)))
        sides_y = sorted((mirror(top, flips_y), mirror(bottom, flips_y)))
        add_stone(sides_x[0], sides_y[0], sides_x[1], sides_y[1], height, stone, seed + flips_x + flips_y * 2)


def add_window_bracket(surfaces, flips_x, flips_y):
    outline = [(mirror(x, flips_x), mirror(y, flips_y)) for x, y in BRACKET]
    trim = [(mirror(x, flips_x), mirror(y, flips_y)) for x, y in BRACKET_TRIM]
    add_plate(outline, 0.5, 1.35, surfaces["iron"], 0.2)
    add_wire(trace(trim, 8), 0.085, surfaces["gold"], 1.36)
    for x, y in ((68, 22.5), (22.5, 68)):
        rivet = scene.to_world(mirror(x, flips_x), mirror(y, flips_y), 1.36)
        add_ball(rivet, 0.22, surfaces["gold"], (1, 1, 0.7))


def add_window_skull(surfaces, flips_x):
    inward = [(30, 21, 1.7), (46, 15, 2.1), (60, 7, 2.2), (66, 2, 2.0)]
    downward = [(19, 26, 1.7), (12, 40, 2.1), (5, 54, 2.2), (3, 64, 2.0)]
    for path in (inward, downward):
        add_horn([(mirror(x, flips_x), y, height) for x, y, height in path], 0.62, surfaces["horn"])
    add_skull(mirror(25, flips_x), 27, 2.0, 1.72, surfaces["bone"], surfaces["ember"])


def add_window_gem(surfaces, flips_x):
    x, y = mirror(25, flips_x), mirror(25, True)
    add_plate(circle(x, y, 15, 8), 1.2, 1.75, surfaces["iron"], 0.16)
    add_gem(x, y, 1.75, 0.98, surfaces["ruby"], surfaces["gold"])


def add_square_wire(inset, radius, material, height):
    far = WINDOW_SIZE - inset
    add_wire(trace([(inset, inset), (far, inset), (far, far), (inset, far)], 60), radius, material, height)


def build_window(surfaces):
    start, end = WINDOW_PADDING + 1, WINDOW_SIZE - WINDOW_PADDING - 1
    depth = STONE_WIDTH + 2
    add_window_edges(surfaces["stone"])
    for left, top, right, bottom in (
            (start, start, end, start + depth), (start, end - depth, end, end),
            (start, start, start + depth, end), (end - depth, start, end, end)):
        add_plate([(left, top), (right, top), (right, bottom), (left, bottom)], -0.1, 0.3, surfaces["void"], 0.01)
    molding = WINDOW_PADDING + STONE_WIDTH + 3.2
    add_square_wire(molding, 0.3, surfaces["iron"], 0.42)
    add_square_wire(molding + 3.4, 0.12, surfaces["gold"], 0.5)
    for flips_x in (False, True):
        for flips_y in (False, True):
            add_window_corner_stones(surfaces["stone"], flips_x, flips_y)
            add_window_bracket(surfaces, flips_x, flips_y)
        add_window_skull(surfaces, flips_x)
        add_window_gem(surfaces, flips_x)


def build_buttons(surfaces):
    for index, (name, color, glow, trim) in enumerate(BUTTONS):
        x, y = 40 + index * 80, 40
        is_pressed, is_disabled = name == "pressed", name == "disabled"
        add_plate(cut_rectangle(x, y, 64, 64, 5), 0, 0.55, surfaces["dark_iron" if is_disabled else "iron"], 0.16)
        face_height, face_bevel = (0.62, 0.1) if is_pressed else (0.82, 0.24)
        add_plate(cut_rectangle(x, y, 54, 54, 3), 0.4, face_height, create_enamel(name, color, glow), face_bevel)
        trim_radius = 0.085 if trim == "gold" else 0.06
        add_wire(trace(cut_rectangle(x, y, 56.5, 56.5, 3.5)), trim_radius, surfaces[trim], 0.6)


def build_slot(surfaces):
    floor = create_enamel("Floor", (0.016, 0.014, 0.019), 0, 0.75)
    add_plate(cut_rectangle(32, 32, 55, 55, 3), -0.2, 0.12, floor, 0.02)
    add_wire(trace(cut_rectangle(32, 32, 56, 56, 3)), 0.2, surfaces["iron"], 0.22)


def build_plaque(name):
    def build(surfaces):
        color, glow = PLAQUES[name]
        outline = [(35, 11), (265, 11), (282, 28), (265, 45), (35, 45), (18, 28)]
        face = [(150 + (x - 150) * 0.965, 28 + (y - 28) * 0.74) for x, y in outline]
        add_plate(outline, 0, 0.6, surfaces["iron"], 0.2)
        add_plate(face, 0.5, 0.86, create_enamel(name, color, glow), 0.12)
        add_wire(trace(face, 16), 0.1, surfaces["gold"], 0.78)
        gem_size = 0.62 if name == "title" else 0.5
        for x in (23, 277):
            add_gem(x, 28, 0.62, gem_size, surfaces["ruby"], surfaces["gold"])
    return build


def build_alcove(surfaces):
    generator = random.Random(4)
    top, row = -6, 0
    while top < 284:
        height, left = generator.choice((40, 46, 52)), -30 - (row % 2) * 34
        while left < 438:
            width = generator.uniform(56, 92)
            add_stone(
                left + 0.8, top + 0.8, left + width - 0.8, top + height - 0.8, 0.55 + generator.random() * 0.35,
                surfaces["stone"], generator.randrange(999), 0.13, 0.22, 0.1)
            left += width
        top += height
        row += 1
    add_plate([(-200, -140), (630, -140), (630, 420), (-200, 420)], -0.6, 0.2, surfaces["void"], 0.01)
    scene.dim_lights(0.3)
    for x in (29, 399):
        scene.add_torch(scene.to_world(x, 45, 7), 2600)


def build_thin_frame(surfaces):
    outline = cut_rectangle(48, 48, 84, 84, 4)
    add_wire(trace(outline), 0.26, surfaces["iron"], 0.3)
    add_wire(trace(shrink(outline, 48, 48, 0.925)), 0.08, surfaces["gold"], 0.36)
    for x in (8.5, 87.5):
        for y in (8.5, 87.5):
            add_plate(cut_rectangle(x, y, 9, 9, 2.6), 0.2, 0.68, surfaces["iron"], 0.12)
            add_ball(scene.to_world(x, y, 0.68), 0.17, surfaces["gold"], (1, 1, 0.7))


def add_portrait_corner(surfaces, flips_x, flips_y):
    def flip(points):
        return [(120 - x if flips_x else x, 120 - y if flips_y else y) for x, y in points]
    add_plate(flip([(6, 6), (24, 10), (44, 11), (36, 20), (24, 24), (20, 36), (11, 44), (10, 24)]), 0.4, 1.0, surfaces["iron"], 0.18)
    add_wire(trace(flip([(12, 12), (24, 13.5), (37, 14), (33, 17.5), (22, 22), (17.5, 33), (14, 37), (13.5, 24)])), 0.07, surfaces["gold"], 1.02)
    x, y = flip([(17.5, 17.5)])[0]
    add_ball(scene.to_world(x, y, 1.0), 0.22, surfaces["gold"], (1, 1, 0.7))


def build_portrait(surfaces):
    for side in ([(12, 12), (108, 12), (98, 22), (22, 22)], [(12, 108), (108, 108), (98, 98), (22, 98)],
                 [(12, 12), (22, 22), (22, 98), (12, 108)], [(108, 12), (98, 22), (98, 98), (108, 108)]):
        add_plate(side, 0, 0.5, surfaces["dark_iron"], 0.04)
    add_wire(trace(cut_rectangle(60, 60, 94, 94, 6)), 0.3, surfaces["iron"], 0.45)
    add_wire(trace(cut_rectangle(60, 60, 77, 77, 2)), 0.16, surfaces["gold"], 0.52)
    for flips_x in (False, True):
        for flips_y in (False, True):
            add_portrait_corner(surfaces, flips_x, flips_y)
    add_skull(60, 15, 0.9, 1.05, surfaces["bone"], surfaces["ember"])


def build_level_badge(surfaces):
    outline = [(8, 6), (52, 6), (54, 34), (30, 64), (6, 34)]
    face = shrink(outline, 30, 30, 0.8)
    add_plate(outline, 0, 0.6, surfaces["iron"], 0.2)
    add_plate(face, 0.5, 0.84, create_enamel("Badge", (0.15, 0.012, 0.008), 0.08), 0.14)
    add_wire(trace(face), 0.13, surfaces["gold"], 0.74)


def build_paragon_badge(surfaces):
    outline = [(30, 4), (56, 30), (30, 56), (4, 30)]
    face = shrink(outline, 30, 30, 0.76)
    add_plate(outline, 0, 0.6, surfaces["iron"], 0.2)
    add_plate(face, 0.5, 0.84, create_enamel("Paragon", (0.07, 0.02, 0.17), 0.1), 0.14)
    add_wire(trace(face), 0.14, surfaces["gold"], 0.74)


def build_round_buttons(surfaces):
    for x, color, glow in ((48, (0.03, 0.026, 0.034), 0.0), (144, (0.13, 0.014, 0.01), 0.12)):
        add_plate(circle(x, 48, 41), 0, 0.3, create_enamel(f"Round{x}", color, glow, 0.5), 0.1)
        add_ring(x, 48, 0.3, 4.15, 0.36, surfaces["iron"])
        add_ring(x, 48, 0.42, 3.72, 0.1, surfaces["gold"])


def build_bar(surfaces):
    trough = create_enamel("Trough", (0.012, 0.01, 0.013), 0, 0.8)
    add_plate(cut_rectangle(60, 16, 108, 22, 2), -0.2, 0.05, trough, 0.02)
    add_wire(trace(cut_rectangle(60, 16, 109, 23, 3)), 0.2, surfaces["iron"], 0.2)


PIECES = {
    "window": (WINDOW_SIZE, WINDOW_SIZE, build_window),
    "buttons": (400, 80, build_buttons),
    "slot": (64, 64, build_slot),
    "alcove": (428, 280, build_alcove),
    "thin_frame": (96, 96, build_thin_frame),
    "portrait": (120, 120, build_portrait),
    "level_badge": (60, 70, build_level_badge),
    "paragon_badge": (60, 60, build_paragon_badge),
    "round_buttons": (192, 96, build_round_buttons),
    "bar": (120, 32, build_bar),
    **{name: (300, 56, build_plaque(name)) for name in PLAQUES},
}


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--pieces", nargs="*", choices=tuple(PIECES), default=tuple(PIECES))
    parser.add_argument("--samples", type=int, default=128)
    parser.add_argument("--density", type=float, default=4)
    arguments = parser.parse_args()
    arguments.output.mkdir(parents=True, exist_ok=True)
    for name in arguments.pieces:
        width, height, build = PIECES[name]
        scene.prepare_scene(width, height, arguments.density, arguments.samples)
        build(create_surfaces())
        scene.render_to(arguments.output.resolve() / f"{name}.png")


if __name__ == "__main__":
    main()
