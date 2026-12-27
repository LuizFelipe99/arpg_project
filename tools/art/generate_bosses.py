import math
import sys
from pathlib import Path

from pixel_canvas import OUTLINE, PixelCanvas, preview, ramp, rgba
from shaded_shapes import line, shaded_polygon, sphere_ellipse

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
SPRITES_DIRECTORY = PROJECT_DIRECTORY / "tools" / "art" / "pixel_originals" / "sprites"

OBSIDIAN = ((22, 10, 12), (46, 18, 18), (76, 30, 26), (108, 46, 34), (140, 66, 44), (172, 92, 60))
LAVA = ((150, 40, 16), (222, 92, 26), (255, 150, 48), (255, 206, 96), (255, 244, 190))
BONE = ((96, 78, 62), (150, 126, 100), (204, 184, 150), (240, 228, 200))
BRASS = ((60, 36, 20), (102, 64, 30), (150, 100, 44), (200, 146, 64), (236, 196, 112), (255, 236, 176))
IRON = ((26, 24, 32), (46, 44, 56), (72, 70, 86), (104, 104, 122), (146, 148, 166), (196, 200, 214))
CRYSTAL_FIRE = ((120, 36, 18), (196, 74, 24), (246, 128, 40), (255, 186, 80), (255, 230, 160), (255, 250, 226))
ROCK = ((34, 26, 26), (58, 46, 44), (86, 72, 66), (116, 100, 90))
SEA_SKIN = ((14, 46, 48), (22, 74, 74), (36, 106, 102), (60, 142, 132), (100, 180, 164), (160, 220, 200))
TENTACLE = ((40, 18, 54), (66, 32, 88), (96, 52, 124), (128, 78, 158), (162, 112, 190), (200, 156, 220))
SUCKER = ((176, 110, 150), (226, 160, 196), (250, 210, 230))
CORAL = ((120, 40, 40), (196, 80, 64), (240, 130, 96), (255, 190, 150))
EYE_GOLD = ((150, 110, 20), (230, 196, 50), (255, 240, 140))
ICE = ((40, 60, 120), (66, 98, 170), (102, 144, 210), (150, 192, 236), (200, 228, 250), (244, 252, 255))
GOWN = ((60, 84, 150), (92, 124, 192), (132, 166, 222), (178, 206, 242), (216, 234, 252), (248, 252, 255))
SKIN_PALE = ((120, 132, 170), (164, 176, 210), (204, 214, 238), (236, 242, 252))
CAPE = ((24, 34, 80), (38, 54, 112), (58, 80, 150), (86, 112, 186), (122, 150, 214))
GRANITE = ((30, 26, 24), (52, 46, 42), (78, 70, 62), (106, 96, 84), (136, 124, 108), (170, 158, 138))
MOSS = ((34, 52, 26), (52, 78, 36), (76, 106, 48), (104, 136, 64))
AMBER = ((120, 60, 16), (190, 110, 34), (236, 164, 70), (255, 214, 130), (255, 244, 206))
VOID_ROBE = ((14, 8, 22), (30, 16, 46), (52, 28, 78), (78, 44, 112), (108, 66, 150), (146, 98, 190))
VOID_GLOW = ((90, 30, 140), (150, 70, 220), (200, 130, 255), (236, 200, 255), (252, 240, 255))
VOID_SKIN = ((70, 60, 96), (108, 98, 140), (150, 140, 180), (196, 188, 220))
ROT_CLOTH = ((24, 16, 18), (44, 30, 30), (66, 46, 42), (90, 66, 56), (116, 90, 72))
ROT_FLESH = ((70, 82, 48), (104, 122, 66), (140, 160, 88), (180, 196, 120))
PLAGUE_GLOW = ((60, 110, 20), (110, 180, 40), (170, 230, 80), (220, 255, 150), (246, 255, 210))
FUNGUS = ((90, 40, 40), (140, 66, 60), (186, 100, 84), (226, 150, 120), (250, 210, 180))
BONE_MASK = ((110, 100, 80), (160, 148, 120), (206, 196, 168), (240, 234, 214))
CLOCK_FACE = ((150, 140, 120), (200, 190, 168), (232, 224, 204), (250, 246, 232))
TIME_GLOW = ((120, 80, 20), (200, 150, 50), (245, 205, 100), (255, 240, 180))
RIFT_HEART = ((90, 14, 48), (150, 30, 82), (210, 64, 122), (246, 120, 168), (255, 186, 214), (255, 236, 246))
ECLIPSE_CLOTH = ((8, 6, 16), (18, 12, 32), (32, 22, 56), (50, 36, 84), (74, 56, 116), (104, 82, 150))
ECLIPSE_GLOW = ((58, 18, 110), (108, 42, 186), (158, 82, 240), (200, 138, 255), (230, 194, 255), (252, 244, 255))
ECLIPSE_CORE = ((4, 3, 8), (8, 6, 14), (14, 10, 24))
PALE_GOLD = ((90, 66, 60), (146, 112, 92), (200, 164, 126), (236, 210, 168), (255, 244, 216))
RIFT_ROBE = ((16, 8, 20), (32, 14, 36), (54, 22, 56), (80, 34, 80), (110, 50, 104))


def draw_devourer():
    canvas = PixelCanvas(32, 32)
    canvas.shadow(16, 30.5, 11, 1.4)
    for leg_x in (11, 21):
        sphere_ellipse(canvas, leg_x, 26.5, 3.4, 3.6, OBSIDIAN, base=1.6)
    for arm_x, direction in ((5.2, -1), (26.8, 1)):
        sphere_ellipse(canvas, arm_x, 19.5, 3.4, 5.4, OBSIDIAN, base=1.7)
        for claw in range(3):
            canvas.put(round(arm_x) - 2 + claw * 2, 25, ramp(BONE, 2 - claw * 0.4))
            canvas.put(round(arm_x) - 2 + claw * 2, 26, ramp(BONE, 1))
    sphere_ellipse(canvas, 16, 19, 10, 8.2, OBSIDIAN, base=1.9)
    sphere_ellipse(canvas, 16, 11, 8.4, 6.4, OBSIDIAN, base=2.1)
    for side in (-1, 1):
        horn = [(16 + side * 4, 8), (16 + side * 8, 4), (16 + side * 10.5, 1), (16 + side * 13.5, -0.5),
                (16 + side * 13, 2.5), (16 + side * 11, 6), (16 + side * 8.5, 9.5)]
        shaded_polygon(canvas, horn, BONE, base=1.5, strength=1.6)
    for x, y in ((10, 18), (11, 19), (12, 19), (13, 20), (22, 17), (21, 18), (20, 18), (19, 19), (14, 23), (15, 24), (18, 24), (19, 23),
                 (8, 21), (24, 21), (10, 13), (22, 13)):
        canvas.put(x, y, ramp(LAVA, 1 + (x + y) % 2))
    sphere_ellipse(canvas, 16, 19.5, 2.8, 2.6, LAVA, base=2.6, strength=1.6)
    for x in range(11, 22):
        canvas.put(x, 8, ramp(OBSIDIAN, 0))
    for x, y in ((12, 9), (13, 9), (19, 9), (20, 9)):
        canvas.put(x, y, ramp(LAVA, 3))
    canvas.put(13, 10, ramp(LAVA, 4))
    canvas.put(19, 10, ramp(LAVA, 4))
    for x in range(11, 22):
        for y in range(12, 16):
            canvas.put(x, y, ramp(LAVA, 1.6 + (y - 12) * 0.5) if y >= 14 else rgba((18, 6, 8)))
    for x in range(11, 22, 2):
        canvas.put(x, 12, ramp(BONE, 3))
        canvas.put(x, 13, ramp(BONE, 2))
    for x in range(12, 21, 3):
        canvas.put(x, 15, ramp(BONE, 2))
    canvas.outline()
    return canvas


def draw_forge_heart():
    canvas = PixelCanvas(32, 32)
    canvas.shadow(16, 30.5, 12, 1.4)
    for leg_x in (10.5, 21.5):
        shaded_polygon(canvas, [(leg_x - 3.5, 23), (leg_x + 3.5, 23), (leg_x + 4, 30), (leg_x - 4, 30)], IRON, base=2.2)
    for arm_x, side in ((3.5, -1), (28.5, 1)):
        shaded_polygon(canvas, [(arm_x - 3, 11), (arm_x + 3, 11), (arm_x + 3.5, 24), (arm_x - 3.5, 24)], IRON, base=2.4)
        sphere_ellipse(canvas, arm_x, 11.5, 3.6, 3, BRASS, base=2.6)
        for y in (15, 19):
            for x in range(round(arm_x) - 3, round(arm_x) + 4):
                canvas.put(x, y, ramp(BRASS, 2.2))
    shaded_polygon(canvas, [(7, 9), (25, 9), (27, 24), (5, 24)], IRON, base=2.6)
    for x in range(6, 27):
        canvas.put(x, 9, ramp(BRASS, 4))
        canvas.put(x, 24, ramp(BRASS, 1.6))
    for x, y in ((8, 11), (24, 11), (7, 22), (25, 22), (8, 16), (24, 16)):
        canvas.put(x, y, ramp(BRASS, 4.4))
    for x in range(11, 22):
        for y in range(12, 21):
            if (x in (11, 21)) or (y in (12, 20)):
                canvas.put(x, y, ramp(BRASS, 3 - (x == 21 or y == 20) * 1.4))
            else:
                distance = math.hypot(x + 0.5 - 16.5, y + 0.5 - 16.5)
                canvas.put(x, y, ramp(LAVA, 4 - distance * 0.7))
    for x in (13, 16, 19):
        for y in range(13, 20):
            canvas.put(x, y, ramp(IRON, 1.4))
    shaded_polygon(canvas, [(10, 2), (22, 2), (23, 9), (9, 9)], IRON, base=2.8)
    for x in range(10, 23):
        canvas.put(x, 2, ramp(BRASS, 3.6))
    for x, y in ((12, 5), (13, 5), (19, 5), (20, 5)):
        canvas.put(x, y, ramp(LAVA, 3.6))
    for x in range(13, 20):
        canvas.put(x, 7, ramp(LAVA, 1.6))
    for chimney_x in (7, 24):
        for y in range(0, 6):
            canvas.put(chimney_x, y, ramp(IRON, 3 - (y > 3)))
            canvas.put(chimney_x + 1, y, ramp(IRON, 1.8))
        canvas.put(chimney_x, 0, ramp(LAVA, 3))
    canvas.outline()
    return canvas


def draw_ember_crystal():
    canvas = PixelCanvas(16, 16)
    canvas.shadow(8, 14.5, 6, 1.2)
    for x in range(2, 14):
        for y in range(11, 15):
            if abs(x + 0.5 - 8) / 6 + abs(y + 0.5 - 13) / 2.4 <= 1:
                canvas.put(x, y, ramp(ROCK, 2.4 - (x - 2) * 0.15 - (y - 11) * 0.3))
    shaded_polygon(canvas, [(8, 0.5), (11, 6), (10, 12.5), (6, 12.5), (5, 6)], CRYSTAL_FIRE, base=2.8, strength=2)
    shaded_polygon(canvas, [(3.5, 5), (5.5, 8.5), (5.5, 12.5), (3, 12.5), (2, 9)], CRYSTAL_FIRE, base=2.2)
    shaded_polygon(canvas, [(12.5, 6.5), (14, 10), (13, 12.5), (10.5, 12.5), (11, 9)], CRYSTAL_FIRE, base=2)
    line(canvas, (8, 2), (8, 11), ramp(CRYSTAL_FIRE, 5))
    line(canvas, (7, 6), (6, 11), ramp(CRYSTAL_FIRE, 4))
    canvas.outline()
    return canvas


def draw_magma_core():
    canvas = PixelCanvas(16, 16)
    canvas.shadow(8, 14.5, 5.5, 1.2)
    sphere_ellipse(canvas, 8, 7.5, 5.6, 5.6, LAVA, base=2.8, strength=1.8)
    for x in range(2, 15):
        canvas.put(x, 7, ramp(IRON, 3 if x < 8 else 2))
    for y in range(2, 14):
        canvas.put(8, y, ramp(IRON, 3 if y < 7 else 2))
    for x, y in ((4, 3), (12, 3), (3, 11), (13, 11)):
        canvas.put(x, y, ramp(BRASS, 3))
    for x in range(5, 12):
        canvas.put(x, 14, ramp(IRON, 2.4))
    canvas.outline()
    return canvas


def draw_tide_mother():
    canvas = PixelCanvas(40, 40)
    canvas.shadow(20, 38.5, 17, 1.4)
    tentacles = ((6, 30, -1), (11, 33, -1), (16, 35, -1), (24, 35, 1), (29, 33, 1), (34, 30, 1))
    for base_x, tip_y, side in tentacles:
        for step in range(10):
            x = base_x + side * round(math.sin(step * 0.55) * 2.2 + step * 0.25)
            y = tip_y - 9 + step
            radius = 2.4 - step * 0.18
            sphere_ellipse(canvas, x, y, max(0.9, radius), 1.4, TENTACLE, base=2.4, strength=1.6)
            if step % 2 == 0 and step < 8:
                canvas.put(x, y + 1, ramp(SUCKER, 1 + step % 3 // 2))
    sphere_ellipse(canvas, 20, 25, 13, 6, TENTACLE, base=2.2)
    sphere_ellipse(canvas, 20, 16, 14, 12.5, SEA_SKIN, base=2.6, strength=2.4)
    for spine_x, height in ((9, 4), (13, 6), (17, 7), (23, 7), (27, 6), (31, 4)):
        top = 16 - round(12.5 * math.sqrt(max(0, 1 - ((spine_x + 0.5 - 20) / 14) ** 2)))
        shaded_polygon(canvas, [(spine_x - 1.5, top + 2), (spine_x + 0.5, top - height + 2), (spine_x + 2, top + 2)], CORAL, base=2.4)
    for x, y in ((11, 11), (12, 20), (28, 12), (27, 21), (16, 8), (25, 8)):
        canvas.put(x, y, ramp(SEA_SKIN, 5))
        canvas.put(x + 1, y + 1, ramp(SEA_SKIN, 1))
    for eye_x, side in ((14, -1), (26, 1)):
        for x in range(eye_x - 4, eye_x + 4):
            for y in range(12, 18):
                if abs(x + 0.5 - eye_x) / 4 + abs(y + 0.5 - 15) / 2.6 <= 1:
                    canvas.put(x, y, ramp(EYE_GOLD, 1 + (y < 15)))
        canvas.put(eye_x, 15, OUTLINE)
        canvas.put(eye_x - 1, 15, OUTLINE)
        canvas.put(eye_x, 16, OUTLINE)
        line(canvas, (eye_x - 5, 11 - (side < 0) * 2), (eye_x + 4, 11 - (side > 0) * 2), ramp(SEA_SKIN, 0))
        line(canvas, (eye_x - 5, 12 - (side < 0) * 2), (eye_x + 4, 12 - (side > 0) * 2), ramp(SEA_SKIN, 0))
    for x in range(13, 28):
        for y in range(20, 24):
            canvas.put(x, y, rgba((12, 6, 18)) if y > 20 else ramp(SEA_SKIN, 1))
    for x in (14, 17, 23, 26):
        canvas.put(x, 21, ramp(BONE, 3))
        canvas.put(x, 22, ramp(BONE, 2))
    canvas.outline()
    return canvas


def draw_tentacle():
    canvas = PixelCanvas(16, 16)
    for x in range(1, 15):
        for y in range(12, 16):
            if ((x + 0.5 - 8) / 7) ** 2 + ((y + 0.5 - 14) / 2) ** 2 <= 1:
                canvas.put(x, y, ramp(SEA_SKIN, 2.6 if y == 13 else 1.6))
    for step in range(12):
        x = 7 + round(math.sin(step * 0.6) * 2.6)
        y = 13 - step
        radius = 3.2 - step * 0.2
        sphere_ellipse(canvas, x, y, max(1, radius), 1.4, TENTACLE, base=2.6, strength=1.6)
        if step % 2 == 1 and step < 10:
            canvas.put(x + 1, y, ramp(SUCKER, 1))
    canvas.outline()
    return canvas


def draw_winter_queen():
    canvas = PixelCanvas(40, 40)
    canvas.shadow(20, 38.5, 15, 1.4)
    for side in (-1, 1):
        cape = [(20 + side * 6, 12), (20 + side * 15, 24), (20 + side * 16, 37), (20 + side * 6, 37)]
        shaded_polygon(canvas, cape, CAPE, base=2.4)
    gown = [(15, 16), (25, 16), (30, 37), (10, 37)]
    shaded_polygon(canvas, gown, GOWN, base=2.2, strength=1.8)
    for fold_x in (15, 18, 22, 25):
        for y in range(21, 37):
            spread = round((y - 21) * (fold_x - 20) / 30)
            canvas.put(fold_x + spread, y, ramp(GOWN, 1.2))
    for x in range(15, 26):
        canvas.put(x, 19, ramp(ICE, 1))
    for y in range(22, 37, 3):
        for x in range(12, 29):
            if (x * 3 + y) % 13 == 0 and canvas.get(x, y)[3]:
                canvas.put(x, y, ramp(ICE, 5))
    for x in range(14, 27):
        canvas.put(x, 37, ramp(GOWN, 1))
    sphere_ellipse(canvas, 20, 15.5, 5.6, 3.6, GOWN, base=2.6)
    for arm_x, side in ((12, -1), (28, 1)):
        shaded_polygon(canvas, [(arm_x - 1.5, 15), (arm_x + 1.5, 15), (arm_x + 1.5 + side, 24), (arm_x - 1.5 + side, 24)], GOWN, base=2.2)
        sphere_ellipse(canvas, arm_x + side, 25, 1.8, 1.6, SKIN_PALE, base=2.4)
    for side in (-1, 1):
        shaded_polygon(canvas, [(20 + side * 2, 3.5), (20 + side * 7.5, 6), (20 + side * 9, 19), (20 + side * 5, 19)], CAPE, base=1.6)
    sphere_ellipse(canvas, 20, 9.5, 4.8, 5.2, SKIN_PALE, base=2.4)
    for eye_x in (17, 22):
        canvas.put(eye_x, 9, ramp(ICE, 3))
        canvas.put(eye_x + 1, 9, ramp(ICE, 2))
        canvas.put(eye_x, 10, ramp(ICE, 1))
        canvas.put(eye_x + 1, 10, ramp(CAPE, 0))
        canvas.put(eye_x, 8, ramp(SKIN_PALE, 0))
        canvas.put(eye_x + 1, 8, ramp(SKIN_PALE, 0))
    canvas.put(19, 12, ramp(SKIN_PALE, 0))
    canvas.put(20, 12, ramp(SKIN_PALE, 0))
    for spike_x, height in ((15, 4), (17, 6), (20, 9), (23, 6), (25, 4)):
        shaded_polygon(canvas, [(spike_x - 1.2, 5), (spike_x + 0.5, 5 - height), (spike_x + 1.8, 5)], ICE, base=3.4, strength=2)
    for x in range(15, 26):
        canvas.put(x, 5, ramp(ICE, 2))
    canvas.put(20, 3, ramp(ICE, 5))
    canvas.outline()
    return canvas


def draw_ice_mirror():
    canvas = PixelCanvas(16, 16)
    canvas.shadow(8, 14.8, 5, 1)
    shaded_polygon(canvas, [(8, 0.5), (13, 4), (13, 11), (8, 14.5), (3, 11), (3, 4)], ICE, base=3, strength=2)
    for x in range(5, 11):
        for y in range(4, 11):
            if abs(x + 0.5 - 8) / 3 + abs(y + 0.5 - 7.5) / 4 <= 1:
                canvas.put(x, y, ramp(ICE, 4 if x + y < 14 else 2.4))
    line(canvas, (5, 5), (7, 3), ramp(ICE, 5))
    canvas.put(9, 9, ramp(ICE, 5))
    canvas.outline()
    return canvas


def draw_gorrak():
    canvas = PixelCanvas(32, 32)
    canvas.shadow(16, 30.5, 13, 1.5)
    for leg_x in (11, 21):
        shaded_polygon(canvas, [(leg_x - 3.6, 22), (leg_x + 3.6, 22), (leg_x + 4.2, 30), (leg_x - 4.2, 30)], GRANITE, base=1.9)
        for x in range(round(leg_x) - 3, round(leg_x) + 4):
            canvas.put(x, 30, ramp(GRANITE, 0.6))
    sphere_ellipse(canvas, 16, 17, 9, 8.2, GRANITE, base=2.2)
    for x in range(8, 25):
        canvas.put(x, 9, ramp(GRANITE, 0.5))
    for fist_x in (4, 28):
        shaded_polygon(canvas, [(fist_x - 2.6, 11), (fist_x + 2.6, 11), (fist_x + 3.2, 20), (fist_x - 3.2, 20)], GRANITE, base=2.4)
        sphere_ellipse(canvas, fist_x, 23, 4.1, 3.7, GRANITE, base=2.3)
        for knuckle in range(3):
            canvas.put(fist_x - 2 + knuckle * 2, 20, ramp(GRANITE, 4.4))
    for fist_x, gap_x in ((4, 7), (28, 24)):
        for y in range(12, 22):
            canvas.put(gap_x, y, ramp(GRANITE, 0.2))
    for shoulder_x in (6, 26):
        sphere_ellipse(canvas, shoulder_x, 11, 4, 3.2, GRANITE, base=2.7)
        for x in range(shoulder_x - 3, shoulder_x + 3):
            canvas.put(x, 8, ramp(MOSS, 2 + (x % 2)))
            canvas.put(x, 9, ramp(MOSS, 1.2))
    sphere_ellipse(canvas, 16, 6.5, 4.6, 4.6, GRANITE, base=2.5)
    for x in range(12, 21):
        canvas.put(x, 5, ramp(GRANITE, 0.6))
    for x in (13, 14, 18, 19):
        canvas.put(x, 6, ramp(AMBER, 3.8))
    canvas.put(14, 7, ramp(AMBER, 4.4))
    canvas.put(18, 7, ramp(AMBER, 4.4))
    for x in range(14, 19):
        canvas.put(x, 9, ramp(GRANITE, 0.4))
    crack_path = [(16, 12), (15, 13), (16, 14), (17, 15), (16, 16), (15, 17), (14, 18), (15, 19), (17, 19), (18, 20), (19, 21),
                  (12, 15), (11, 16), (20, 14), (21, 15), (13, 21), (12, 22)]
    for x, y in crack_path:
        canvas.put(x, y, ramp(AMBER, 2.2 + ((x * 3 + y) % 3) * 0.6))
    sphere_ellipse(canvas, 16, 16.5, 2.2, 2, AMBER, base=3, strength=1.4)
    for x, y in ((10, 13), (22, 12), (11, 20), (21, 21)):
        canvas.put(x, y, ramp(GRANITE, 0.4))
        canvas.put(x + 1, y, ramp(GRANITE, 4.4))
    canvas.outline()
    return canvas


def draw_vexara():
    canvas = PixelCanvas(32, 32)
    canvas.shadow(16, 30.5, 8, 1.1)
    for side in (-1, 1):
        for leg in range(3):
            base_x = round(16 + side * (4 + leg * 2.5))
            base_y = 13 + leg * 2
            tip_x = 16 + side * (10 + leg * 3)
            tip_y = 6 + leg * 6
            line(canvas, (base_x, base_y), (tip_x, tip_y), ramp(VOID_ROBE, 1.4))
            line(canvas, (tip_x, tip_y), (tip_x + side * 2, tip_y + 5), ramp(VOID_ROBE, 0.8))
            canvas.put(tip_x, tip_y, ramp(VOID_GLOW, 2))
    robe = [(16, 8), (21, 11), (23, 18), (24.5, 27), (21, 25.5), (19, 28), (16, 26), (13, 28), (11, 25.5), (7.5, 27), (9, 18), (11, 11)]
    shaded_polygon(canvas, robe, VOID_ROBE, base=2.4, strength=1.9)
    for x, y in ((12, 20), (13, 22), (19, 21), (20, 23), (16, 18), (15, 24), (17, 25)):
        canvas.put(x, y, ramp(VOID_GLOW, 1 + (x + y) % 2))
    sphere_ellipse(canvas, 16, 17, 2.6, 2.6, VOID_GLOW, base=2.8, strength=1.5)
    for side in (-1, 1):
        sphere_ellipse(canvas, 16 + side * 4.5, 16.5, 1.3, 1.3, VOID_SKIN, base=2.4)
    hood = [(16, 1.5), (20.5, 4), (22, 9), (20, 12.5), (12, 12.5), (10, 9), (11.5, 4)]
    shaded_polygon(canvas, hood, VOID_ROBE, base=2.8, strength=1.8)
    for x in range(13, 20):
        for y in range(6, 11):
            canvas.put(x, y, ramp(VOID_ROBE, 0.15))
    for x, y in ((14, 8), (18, 8), (15, 9), (17, 9), (16, 7)):
        canvas.put(x, y, ramp(VOID_GLOW, 3.4 if y < 9 else 2.4))
    canvas.outline()
    return canvas


def draw_morvhal():
    canvas = PixelCanvas(32, 32)
    canvas.shadow(16, 30.5, 11, 1.3)
    robe = [(16, 9), (22, 11), (25, 18), (26.5, 28), (22, 27), (19, 29), (16, 27.5), (13, 29), (10, 27), (5.5, 28), (7, 18), (10, 11)]
    shaded_polygon(canvas, robe, ROT_CLOTH, base=2.3, strength=1.8)
    for x, y in ((9, 25), (12, 26), (20, 26), (23, 25), (14, 22), (18, 21), (11, 19), (21, 18)):
        canvas.put(x, y, ramp(ROT_CLOTH, 0.4))
        canvas.put(x, y + 1, ramp(ROT_FLESH, 1))
    for side in (-1, 1):
        sphere_ellipse(canvas, 16 + side * 8.5, 11.5, 4.2, 3.4, ROT_FLESH, base=2.2)
        for cap in range(3):
            cap_x = 16 + side * (6 + cap * 2.5)
            sphere_ellipse(canvas, cap_x, 8.5 - cap * 0.8, 1.8, 1.2, FUNGUS, base=2.6)
            canvas.put(round(cap_x), round(9.6 - cap * 0.8), ramp(BONE_MASK, 2))
    arm_points = [(24, 13), (27, 17), (28, 21)]
    for start, end in zip(arm_points, arm_points[1:]):
        line(canvas, start, end, ramp(ROT_FLESH, 1.2))
    line(canvas, (28, 21), (28, 25), ramp(IRON, 2))
    sphere_ellipse(canvas, 28, 26.5, 2.4, 2.2, IRON, base=2.2)
    for x, y in ((27, 26), (28, 25), (29, 26), (28, 27)):
        canvas.put(x, y, ramp(PLAGUE_GLOW, 3))
    hood = [(16, 2), (20.5, 4.5), (21.5, 10), (19, 13), (13, 13), (10.5, 10), (11.5, 4.5)]
    shaded_polygon(canvas, hood, ROT_CLOTH, base=2.7, strength=1.8)
    for x in range(12, 21):
        for y in range(6, 10):
            canvas.put(x, y, ramp(ROT_CLOTH, 0.1))
    beak = [(14, 9.5), (18, 9.5), (17.2, 13.5), (16, 16), (14.8, 13.5)]
    shaded_polygon(canvas, beak, BONE_MASK, base=2.6, strength=1.6)
    for x, y in ((13, 7), (14, 7), (18, 7), (19, 7)):
        canvas.put(x, y, ramp(PLAGUE_GLOW, 4))
    sphere_ellipse(canvas, 15, 20, 2.6, 2.4, PLAGUE_GLOW, base=2.4, strength=1.4)
    canvas.outline()
    return canvas


def draw_plague_spore():
    canvas = PixelCanvas(16, 16)
    canvas.shadow(8, 14.5, 4.5, 0.9)
    sphere_ellipse(canvas, 8, 9, 5, 5, FUNGUS, base=2.4, strength=1.8)
    for x, y in ((6, 7), (10, 8), (8, 11), (5, 10), (11, 11)):
        canvas.put(x, y, ramp(PLAGUE_GLOW, 3))
    for stalk in range(3):
        canvas.put(6 + stalk * 2, 13, ramp(ROT_FLESH, 1.5))
    canvas.put(8, 3, ramp(PLAGUE_GLOW, 4))
    canvas.put(7, 4, ramp(PLAGUE_GLOW, 2))
    canvas.outline()
    return canvas


def draw_kaelthar():
    canvas = PixelCanvas(32, 32)
    canvas.shadow(16, 30.5, 11, 1.3)
    for leg_x in (11.5, 20.5):
        shaded_polygon(canvas, [(leg_x - 2.2, 22), (leg_x + 2.2, 22), (leg_x + 2.8, 30), (leg_x - 2.8, 30)], BRASS, base=2.0)
        canvas.put(round(leg_x), 26, ramp(IRON, 2))
    for arm_x, side in ((5, -1), (27, 1)):
        shaded_polygon(canvas, [(arm_x - 2, 10), (arm_x + 2, 10), (arm_x + 2.5, 20), (arm_x - 2.5, 20)], BRASS, base=2.3)
        sphere_ellipse(canvas, arm_x, 10.5, 2.8, 2.4, IRON, base=2.4)
    line(canvas, (27, 20), (30, 27), ramp(IRON, 3))
    line(canvas, (28, 20), (31, 27), ramp(IRON, 1.6))
    line(canvas, (5, 20), (2, 25), ramp(IRON, 3))
    shaded_polygon(canvas, [(8, 9), (24, 9), (25.5, 23), (6.5, 23)], BRASS, base=2.5)
    for x in range(8, 25):
        canvas.put(x, 9, ramp(BRASS, 4.4))
    center_x, center_y, radius = 16, 15.5, 5.6
    for x in range(9, 24):
        for y in range(9, 23):
            distance = math.hypot(x + 0.5 - center_x, y + 0.5 - center_y)
            if distance <= radius - 0.4:
                canvas.put(x, y, ramp(CLOCK_FACE, 3 - distance * 0.25))
            elif distance <= radius + 0.6:
                canvas.put(x, y, ramp(IRON, 2.6))
    for tick in range(12):
        angle = math.tau * tick / 12
        canvas.put(round(center_x - 0.5 + math.cos(angle) * 4.3), round(center_y - 0.5 + math.sin(angle) * 4.3), ramp(IRON, 1))
    line(canvas, (15, 15), (15, 11), ramp(IRON, 0.4))
    line(canvas, (15, 15), (18, 17), ramp(IRON, 0.4))
    canvas.put(15, 15, ramp(TIME_GLOW, 3))
    for x, y in ((18, 11), (18, 12), (19, 13), (19, 14), (20, 15), (21, 16), (20, 13)):
        canvas.put(x, y, ramp(IRON, 0.2))
    for x, y in ((7, 12), (25, 12), (7, 20), (25, 20)):
        canvas.put(x, y, ramp(TIME_GLOW, 2.6))
    shaded_polygon(canvas, [(11.5, 2), (20.5, 2), (21, 8.5), (11, 8.5)], IRON, base=2.6)
    for x in range(12, 21):
        canvas.put(x, 2, ramp(BRASS, 4))
    for x, y in ((13, 5), (14, 5), (18, 5), (19, 5)):
        canvas.put(x, y, ramp(TIME_GLOW, 3.6))
    for x, y in ((14, 0), (15, 0), (16, 0), (17, 0), (15, 1), (16, 1)):
        canvas.put(x, y, ramp(BRASS, 3.4))
    canvas.outline()
    return canvas


def draw_nyxhar():
    canvas = PixelCanvas(32, 32)
    canvas.shadow(16, 30.5, 12, 1.4)
    shaded_polygon(canvas, [(9, 14), (23, 14), (27, 30), (5, 30)], RIFT_ROBE, base=2.1)
    for x in range(6, 27):
        canvas.put(x, 29, ramp(RIFT_ROBE, 0.6 + (x % 3) * 0.4))
    for fold_x in (10, 14, 18, 22):
        for y in range(18, 29):
            canvas.put(fold_x, y, ramp(RIFT_ROBE, 0.8))
    shaded_polygon(canvas, [(9, 9), (23, 9), (26, 16), (6, 16)], RIFT_ROBE, base=2.6)
    for shoulder_x in (8, 24):
        sphere_ellipse(canvas, shoulder_x, 11, 3.2, 2.6, RIFT_ROBE, base=3.0)
    for horn_x, tip_x in ((12, 9), (20, 23)):
        line(canvas, (horn_x, 4), (tip_x, 0), ramp(RIFT_HEART, 2.4))
        line(canvas, (horn_x, 5), (tip_x, 1), ramp(RIFT_HEART, 1.4))
        canvas.put(tip_x, 0, ramp(RIFT_HEART, 5))
    sphere_ellipse(canvas, 16, 6, 4.4, 4.6, RIFT_ROBE, base=2.0)
    for x, y in ((14, 6), (18, 6)):
        canvas.put(x, y, ramp(RIFT_HEART, 4.6))
        canvas.put(x, y + 1, ramp(RIFT_HEART, 3.2))
    core = [(16, 9.5), (20, 14.5), (16, 20.5), (12, 14.5)]
    shaded_polygon(canvas, core, RIFT_HEART, base=3.2, strength=2.4)
    line(canvas, (16, 11), (16, 19), ramp(RIFT_HEART, 5.4))
    line(canvas, (14, 14), (18, 15), ramp(RIFT_HEART, 4.6))
    shards = (
        ((4, 9), GRANITE, 2.4),
        ((28, 9), VOID_GLOW, 2.6),
        ((4, 21), PLAGUE_GLOW, 2.4),
        ((28, 21), BRASS, 3.0),
    )
    for (shard_x, shard_y), palette, level in shards:
        shaded_polygon(
            canvas,
            [(shard_x, shard_y - 3.2), (shard_x + 2.4, shard_y), (shard_x, shard_y + 3.2), (shard_x - 2.4, shard_y)],
            palette,
            base=level,
        )
        canvas.put(shard_x, shard_y - 1, ramp(palette, 4.8))
    for x, y in ((7, 10), (25, 10), (7, 20), (25, 20), (9, 13), (23, 13), (9, 18), (23, 18)):
        canvas.put(x, y, ramp(RIFT_HEART, 3.6))
    canvas.outline()
    return canvas


def draw_umbrael():
    canvas = PixelCanvas(40, 40)
    canvas.shadow(20, 38.5, 14, 1.4)
    for x in range(8, 33):
        for y in range(0, 24):
            distance = math.hypot(x + 0.5 - 20, y + 0.5 - 11.5)
            if 9.6 <= distance <= 11.4:
                canvas.put(x, y, ramp(ECLIPSE_GLOW, 4.6 - abs(distance - 10.5) * 2.4))
    for ray in range(12):
        angle = math.tau * ray / 12 + math.pi / 12
        for step, level in ((12.4, 3), (13.4, 2)):
            ray_x, ray_y = round(19.5 + math.cos(angle) * step), round(11 + math.sin(angle) * step)
            if 0 <= ray_y < 22:
                canvas.put(ray_x, ray_y, ramp(ECLIPSE_GLOW, level))
    for side in (-1, 1):
        wing = [(20 + side * 5, 14), (20 + side * 13, 17), (20 + side * 18, 27), (20 + side * 16, 37), (20 + side * 12, 32), (20 + side * 8, 37)]
        shaded_polygon(canvas, wing, ECLIPSE_CLOTH, base=1.7, strength=1.6)
        for step in range(8):
            canvas.put(20 + side * (9 + step), 20 + step * 2, ramp(ECLIPSE_GLOW, 0.6))
    robe = [(14, 15), (26, 15), (29, 27), (31, 38), (27, 36), (24, 38), (20, 36), (16, 38), (13, 36), (9, 38), (11, 27)]
    shaded_polygon(canvas, robe, ECLIPSE_CLOTH, base=2.7, strength=1.8)
    for fold_x in (14, 17, 23, 26):
        for y in range(24, 36):
            canvas.put(fold_x + round((y - 24) * (fold_x - 20) / 26), y, ramp(ECLIPSE_CLOTH, 0.9))
    for y in range(20, 36):
        canvas.put(19, y, ramp(ECLIPSE_GLOW, 1.4 + (y % 3) * 0.5))
        canvas.put(20, y, ramp(ECLIPSE_GLOW, 0.8 + (y % 2) * 0.5))
    for shoulder_x, side in ((12.5, -1), (27.5, 1)):
        sphere_ellipse(canvas, shoulder_x, 16.5, 4, 3, ECLIPSE_CLOTH, base=3.6)
        shaded_polygon(canvas, [(shoulder_x - 1.4, 15), (shoulder_x + side * 4, 9.5), (shoulder_x + 1.6, 15)], PALE_GOLD, base=1.8)
    for arm_x, side in ((9.5, -1), (30.5, 1)):
        shaded_polygon(canvas, [(arm_x - 2, 18), (arm_x + 2, 18), (arm_x + 2 + side, 25), (arm_x - 2 + side, 25)], ECLIPSE_CLOTH, base=2.9)
        sphere_ellipse(canvas, arm_x + side, 26.5, 1.9, 1.7, PALE_GOLD, base=1.6)
        sphere_ellipse(canvas, arm_x + side, 30, 2.4, 2.4, ECLIPSE_CORE, base=1)
        for angle_step in range(10):
            angle = math.tau * angle_step / 10
            canvas.put(round(arm_x + side - 0.5 + math.cos(angle) * 3), round(29.5 + math.sin(angle) * 3), ramp(ECLIPSE_GLOW, 2.6))
    sphere_ellipse(canvas, 20, 20, 3.2, 3.2, ECLIPSE_GLOW, base=2.8, strength=1.6)
    sphere_ellipse(canvas, 20, 20, 2, 2, ECLIPSE_CORE, base=1)
    hood = [(20, 4), (24.5, 6.5), (25.5, 12), (23.5, 16), (16.5, 16), (14.5, 12), (15.5, 6.5)]
    shaded_polygon(canvas, hood, ECLIPSE_CLOTH, base=3.4, strength=1.8)
    for x in range(17, 23):
        for y in range(8, 15):
            canvas.put(x, y, ramp(ECLIPSE_CORE, 0.4))
    for x, y, level in ((17, 10, 4), (18, 11, 5), (22, 10, 4), (21, 11, 5), (17, 11, 2), (22, 11, 2)):
        canvas.put(x, y, ramp(ECLIPSE_GLOW, level))
    for spike_x, height in ((15, 4), (17, 5), (20, 7), (23, 5), (25, 4)):
        shaded_polygon(canvas, [(spike_x - 1.1, 7), (spike_x + 0.5, 7 - height), (spike_x + 1.7, 7)], PALE_GOLD, base=2.6, strength=1.8)
    for x in range(15, 26):
        canvas.put(x, 7, ramp(PALE_GOLD, 1.6 + (x < 20) * 0.8))
    canvas.put(20, 5, ramp(ECLIPSE_GLOW, 4))
    canvas.outline()
    return canvas


def draw_shadow_lantern():
    canvas = PixelCanvas(16, 16)
    canvas.shadow(8, 14.6, 5, 1)
    for x in range(4, 12):
        canvas.put(x, 14, ramp(ECLIPSE_CLOTH, 3))
        canvas.put(x, 13, ramp(ECLIPSE_CLOTH, 4 if x < 8 else 2.4))
        canvas.put(x, 4, ramp(ECLIPSE_CLOTH, 4 if x < 8 else 2.4))
    sphere_ellipse(canvas, 8, 8.6, 3.6, 4.2, ECLIPSE_GLOW, base=2.8, strength=2)
    sphere_ellipse(canvas, 8, 8.6, 1.8, 2.2, ECLIPSE_CORE, base=1)
    for y in range(5, 13):
        canvas.put(4, y, ramp(ECLIPSE_CLOTH, 4))
        canvas.put(11, y, ramp(ECLIPSE_CLOTH, 2))
    shaded_polygon(canvas, [(5, 4), (8, 1), (11, 4)], ECLIPSE_CLOTH, base=3.4)
    canvas.put(7, 0, ramp(PALE_GOLD, 3))
    canvas.put(8, 0, ramp(PALE_GOLD, 2))
    canvas.outline()
    return canvas


SPRITES = {
    "ember_devourer": draw_devourer,
    "forge_heart": draw_forge_heart,
    "ember_crystal": draw_ember_crystal,
    "magma_core": draw_magma_core,
    "tide_mother": draw_tide_mother,
    "tide_tentacle": draw_tentacle,
    "winter_queen": draw_winter_queen,
    "ice_mirror": draw_ice_mirror,
    "gorrak": draw_gorrak,
    "vexara": draw_vexara,
    "morvhal": draw_morvhal,
    "plague_spore": draw_plague_spore,
    "kaelthar": draw_kaelthar,
    "nyxhar": draw_nyxhar,
    "umbrael": draw_umbrael,
    "shadow_lantern": draw_shadow_lantern,
}


def main(preview_scale, names):
    for name, draw in SPRITES.items():
        if names and name not in names:
            continue

        canvas = draw()
        canvas.save(SPRITES_DIRECTORY / f"{name}.png")
        print(f"arte {name}.png {canvas.width}x{canvas.height}")
        if preview_scale > 0:
            preview(canvas.image, Path("/tmp") / f"boss_{name}.png", preview_scale)


if __name__ == "__main__":
    main(int(sys.argv[1]) if len(sys.argv) > 1 else 0, sys.argv[2:])
