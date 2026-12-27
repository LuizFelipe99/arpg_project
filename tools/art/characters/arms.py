import math

from PIL import Image

from brush import Brush, darker, ellipse, lighter, rgb, smooth

CELL = 96
PIVOT = (48, 24)
UPPER_LENGTH = 24
FOREARM_LENGTH = 24


def draw_arm_sheet(skin):
    sheet = Image.new("RGBA", (CELL * 4, CELL))
    for index, painter in enumerate((_draw_main_upper, _draw_off_upper, _draw_forearm, _draw_hand)):
        brush = Brush(CELL)
        painter(brush, skin)
        sheet.paste(brush.finish(), (index * CELL, 0))
    return sheet


def _draw_main_upper(brush, skin):
    x, y = PIVOT
    elbow = (x, y + UPPER_LENGTH)
    if skin.outfit == "viking":
        brush.tube([(x, y + 6), elbow], [9.5, 9], skin.forearm)
        _draw_fur_sleeve(brush, skin)
        return
    radius = {"wizard": 13, "duelist": 9.5, "ranger": 10.5}[skin.outfit]
    brush.tube([(x, y), elbow], [radius, radius - 0.5], skin.sleeve)


def _draw_off_upper(brush, skin):
    _draw_main_upper(brush, skin)
    x, y = PIVOT
    if skin.outfit == "duelist":
        plate = smooth([(x - 15, y + 5), (x - 11, y - 9), (x, y - 14), (x + 11, y - 9), (x + 15, y + 5), (x, y + 9)], 6)
        brush.shape(plate, rgb("c9d0da"), lambda details: details.line([(x - 13, y - 1), (x, y + 3), (x + 13, y - 1)], rgb("7f8898"), 3))
    if skin.outfit == "ranger":
        pad = smooth([(x - 14, y + 6), (x - 11, y - 8), (x, y - 13), (x + 11, y - 8), (x + 14, y + 6), (x, y + 10)], 6)
        brush.shape(pad, lighter(skin.sleeve, 0.12))


def _draw_fur_sleeve(brush, skin):
    x, y = PIVOT
    fur = [(x - 14, y + 7), (x - 13, y - 7), (x - 5, y - 13), (x + 5, y - 13), (x + 13, y - 7), (x + 14, y + 7),
           (x + 9, y + 15), (x + 5, y + 9), (x, y + 17), (x - 5, y + 9), (x - 9, y + 15)]
    brush.shape(fur, skin.sleeve, outline=4)


def _draw_forearm(brush, skin):
    x, y = PIVOT
    wrist = (x, y + FOREARM_LENGTH)
    if skin.outfit == "wizard":
        sleeve = [(x - 11, y - 6), (x, y - 11), (x + 11, y - 6), (x + 17, y + 19), (x, y + 24), (x - 17, y + 19)]
        brush.tube([(x, y + 10), wrist], [7, 7], skin.hand)
        brush.shape(smooth(sleeve, 6), skin.forearm, lambda details: details.line(
            smooth([(x - 20, y + 15), (x, y + 20), (x + 20, y + 15)], 6, False), skin.trim, 7))
        return
    brush.tube([(x, y), wrist], [9, 8], skin.forearm)
    if skin.outfit == "viking":
        brush.tube([(x, y + 7), (x, y + 17)], [10, 9.5], rgb("6b4026"), lambda details: details.line(
            [(x - 12, y + 12), (x + 12, y + 12)], rgb("e3b04a"), 4), outline=3.8)
    if skin.outfit in ("duelist", "ranger"):
        brush.tube([(x, y + 14), wrist], [10, 9], lighter(skin.hand, 0.08), outline=3.8)


def _draw_hand(brush, skin):
    center = (CELL / 2, CELL / 2)
    x, y = center
    fist = smooth([(x - 10, y - 11), (x, y - 13), (x + 10, y - 11), (x + 13, y), (x + 10, y + 11), (x, y + 13), (x - 10, y + 11), (x - 13, y)], 5)

    def fingers(details):
        for offset in (-5, 1.5, 8):
            details.line([(x + offset, y - 6), (x + offset + 1, y + 12)], darker(skin.hand, 0.55), 2.6)

    brush.shape(fist, skin.hand, fingers, outline=4)
