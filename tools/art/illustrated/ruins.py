from pen import INK, WHITE, Ramp, mix, ramp, rgb

STEEL = Ramp(rgb("5c6478"), rgb("a4adc0"), rgb("eef2fa"))
GOLD = Ramp(rgb("8a5a1c"), rgb("d8a43c"), rgb("ffe69a"))
WOOD = ramp("8a5a34")


def stone_base(pen, tones, width):
    x, bottom = pen.width / 2, pen.height - 1.2
    pen.shadow(x, bottom - 0.2, width * 0.75, 1.6)
    pen.paint(pen.soft_polygon(0.8, (x - width / 2, bottom), (x - width * 0.4, bottom - 3.4), (x + width * 0.4, bottom - 3.4), (x + width / 2, bottom)),
              tones, outline=0.75)


def sword_stand(pen, tones):
    x = pen.width / 2
    stone_base(pen, tones, 8.4)
    pen.paint(pen.polygon((x - 1.15, 6.6), (x + 1.15, 6.6), (x + 1, 14.6), (x - 1, 14.6)), STEEL, outline=0.6, light_from=(-1, 0))
    pen.stroke(pen.line((x, 7), (x, 14.4)), STEEL.dark, 0.35, 0.8)
    pen.paint(pen.box(x - 3.4, 5.2, 6.8, 1.5, 0.6), GOLD, outline=0.55)
    pen.paint(pen.box(x - 0.7, 2.2, 1.4, 3.1, 0.4), ramp("6a2c2c"), outline=0.5)
    pen.paint(pen.ellipse(x, 1.8, 1.05, 1.05), GOLD, outline=0.5)


def axe_stand(pen, tones):
    x = pen.width / 2
    stone_base(pen, tones, 8.4)
    pen.paint(pen.box(x - 0.65, 2, 1.3, 16.4, 0.5), WOOD, outline=0.55, light_from=(-1, 0))
    for side in (-1, 1):
        blade = pen.blob((x + side * 0.6, 4.2), (x + side * 2.6, 3), (x + side * 4.1, 2.6), (x + side * 4.3, 6.2),
                         (x + side * 4, 9.4), (x + side * 2.4, 8.6), (x + side * 0.6, 7.6))
        pen.paint(blade, STEEL, outline=0.6)
        pen.stroke(pen.curve((x + side * 3.7, 3.4), (x + side * 3.8, 6.2), (x + side * 3.6, 8.7)), WHITE, 0.4, 0.8)
    pen.paint(pen.box(x - 1, 3.8, 2, 4.2, 0.5), GOLD, outline=0.5)


def spear_stand(pen, tones):
    x = pen.width / 2
    stone_base(pen, tones, 8.4)
    pen.paint(pen.box(x - 0.6, 7, 1.2, 12.6, 0.4), WOOD, outline=0.55, light_from=(-1, 0))
    pen.paint(pen.polygon((x, 0.9), (x + 2, 4.8), (x + 0.9, 8), (x - 0.9, 8), (x - 2, 4.8)), STEEL, outline=0.6)
    pen.stroke(pen.line((x, 1.8), (x, 7.6)), STEEL.dark, 0.35, 0.8)
    pen.fill(pen.blob((x + 0.5, 8.4), (x + 3, 9.6), (x + 2.4, 12.4), (x + 0.5, 11)), rgb("b03038"))
    pen.paint(pen.box(x - 1.1, 7.7, 2.2, 1.3, 0.4), GOLD, outline=0.45)


def tomb(pen, tones):
    x = pen.width / 2
    pen.shadow(x, pen.height - 1.6, 7, 1.8)
    slab = pen.blob((2.2, 18.4), (2, 7), (3.6, 2.6), (7, 1.2), (10.4, 2.6), (12, 7), (11.8, 18.4))
    pen.paint(slab, tones, outline=0.95)
    inner = pen.blob((4.1, 16.4), (4, 7.6), (5, 4.4), (7, 3.4), (9, 4.4), (10, 7.6), (9.9, 16.4))
    pen.paint(inner, Ramp(mix(tones.dark, INK, 0.25), tones.dark, tones.base), outline=0.4, light_from=(0.6, 0.8))
    for path in (pen.line((7, 6), (7, 12.4)), pen.line((5.2, 8), (8.8, 8))):
        pen.stroke(path, tones.ink, 1.5)
        pen.stroke(path, tones.light, 0.8)
    pen.stroke(pen.line((10.6, 5), (9.4, 7), (10.4, 9)), tones.ink, 0.45, 0.8)
    pen.paint(pen.box(0.9, 17.4, 12.2, 3, 0.8), tones, outline=0.8)


def stone_slab(pen, tones):
    pen.shadow(21, 10.4, 20.6, 2.4)
    pen.paint(pen.box(1.6, 5.6, 38.8, 4.8, 1), Ramp(mix(tones.dark, INK, 0.2), tones.dark, tones.base), tones.ink, 1)
    pen.paint(pen.soft_polygon(1, (3.4, 1.6), (38.6, 1.6), (40.8, 6.4), (1.2, 6.4)), tones, outline=0.9)
    pen.stroke(pen.polygon((6, 2.8), (36, 2.8), (37.4, 5.2), (4.6, 5.2)), tones.dark, 0.5, 0.8)
    pen.stroke(pen.line((4, 2), (37.8, 2)), mix(tones.light, WHITE, 0.4), 0.45, 0.8)
    for x in (14, 21, 28):
        with pen.moved(x, 4, 0, 1, 0.6):
            pen.stroke(pen.ellipse(0, 0, 1.3, 1.3), tones.dark, 0.5)
    pen.stroke(pen.line((31, 6.6), (32.4, 8.2), (31.6, 10)), tones.ink, 0.45, 0.8)
