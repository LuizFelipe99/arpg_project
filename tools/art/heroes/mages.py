import math

from anatomy import both_sides, draw_arm, draw_belt, draw_face, draw_legs, hair_strands, highlight
from brush import OUTLINE, chain, darker, ellipse_path, lighter, rgb, shift, star_path

ROBE_FRONT = "M 101 128 L 157 128 C 168 160 180 200 186 236 C 160 246 98 246 72 236 C 78 200 90 160 101 128 Z"
ROBE_BACK = "M 92 124 L 164 124 C 178 160 188 202 193 236 C 162 248 94 248 63 236 C 68 202 78 160 92 124 Z"
GOLD = rgb("e8b13f")


def draw_hem(brush, warp, color, width=8):
    brush.line("M 62 233 C 94 246 162 246 194 233", color, width, warp)


def draw_folds(brush, warp, color, positions=(98, 116, 146, 164), top=176):
    for fold_x in positions:
        spread = (fold_x - 128) * 0.35
        brush.line(
            f"M {fold_x} {top} Q {fold_x + spread * 0.5} 205 {fold_x + spread} 244", darker(color, 0.5), 5, warp, 0.7)


MIDNIGHT = rgb("27336f")
MIDNIGHT_LINING = rgb("5a4bb0")
ASTRONOMER_SKIN = rgb("a8693f")
ASTRONOMER_HAIR = rgb("eceef8")


def draw_orbit(brush, pose):
    warp = pose.body
    brush.line(ellipse_path(130, 72, 66, 62), OUTLINE, 11, warp)
    brush.line(ellipse_path(130, 72, 66, 62), GOLD, 5.6, warp)
    brush.line(ellipse_path(129, 71, 66, 62), lighter(GOLD, 0.55), 1.8, warp)
    for degrees, radius, color in ((-150, 9, "7fd2ff"), (-38, 7, "f7dc7a"), (22, 10, "c79bff"), (168, 6, "f7dc7a")):
        angle = math.radians(degrees + pose.cloth * 2)
        planet_x, planet_y = 130 + math.cos(angle) * 66, 72 + math.sin(angle) * 62
        brush.volume(ellipse_path(planet_x, planet_y, radius, radius), rgb(color), warp, 3.6, gloss=0.5)


def draw_stars(brush, warp, stars):
    for star_x, star_y, radius in stars:
        brush.flat(star_path(star_x, star_y, radius), rgb("ffe9a3"), warp)


def draw_astronomer_front(brush, pose):
    cape = pose.cape(130, 240, 2)
    draw_orbit(brush, pose)
    brush.volume("M 100 126 C 72 150 52 196 44 232 C 78 244 150 244 190 230 L 158 126 Z", MIDNIGHT_LINING, cape)
    draw_legs(brush, pose, rgb("2a2540"), rgb("4a3154"))
    robe = pose.cape(150, 244)

    def robe_details():
        draw_folds(brush, robe, MIDNIGHT, (96, 164))
        brush.flat("M 118 126 L 150 126 L 158 250 L 112 250 Z", rgb("4a58b0"), robe)
        brush.line("M 118 126 L 112 250", GOLD, 4, robe)
        brush.line("M 150 126 L 158 250", GOLD, 4, robe)
        draw_hem(brush, robe, GOLD)
        draw_stars(brush, robe, ((92, 214, 6), (173, 206, 6), (135, 222, 7), (102, 190, 4), (166, 180, 4), (128, 206, 4)))

    brush.volume(ROBE_FRONT, MIDNIGHT, robe, details=robe_details)
    draw_belt(brush, pose.body, rgb("6a4b9c"), GOLD, 178, 38)
    draw_arm(brush, pose, -1, MIDNIGHT, ASTRONOMER_SKIN, GOLD, width=16)
    draw_arm(brush, pose, 1, MIDNIGHT, ASTRONOMER_SKIN, GOLD, width=16)
    brush.volume("M 88 128 C 100 116 160 116 172 128 C 166 146 152 154 133 158 C 112 154 96 146 88 128 Z", rgb("35459a"), pose.body)
    brush.line("M 91 132 C 100 146 116 152 133 155 C 150 152 162 146 169 132", GOLD, 3.4, pose.body)
    brush.volume("M 128 134 C 120 138 120 152 130 154 C 138 155 143 150 143 146 C 134 149 128 143 128 134 Z", rgb("ffe08a"), pose.body, 3)
    draw_astronomer_head(brush, pose.body)


def draw_astronomer_head(brush, warp):
    brush.volume(
        "M 94 88 C 82 78 84 58 94 52 C 92 36 108 26 120 30 C 130 20 152 22 158 34 C 174 36 180 54 174 66 "
        "C 180 78 176 88 170 92 Z", ASTRONOMER_HAIR, warp)
    draw_face(brush, warp, ASTRONOMER_SKIN, rgb("5a6cf0"), rgb("d9dcea"), -1)
    brush.volume(
        "M 97 76 C 92 58 98 44 112 40 C 122 30 148 30 158 42 C 170 48 172 62 170 74 C 164 70 160 62 156 56 "
        "C 146 62 126 62 114 56 C 108 62 102 68 97 76 Z", ASTRONOMER_HAIR, warp)
    hair_strands(brush, warp, ASTRONOMER_HAIR, (
        "M 112 52 Q 118 42 128 40", "M 132 56 Q 138 44 150 44", "M 104 62 Q 104 52 112 48"))
    brush.volume("M 122 108 Q 138 116 152 107 C 152 122 144 130 137 132 C 130 130 123 122 122 108 Z", ASTRONOMER_HAIR, warp, 3.8)
    brush.volume(star_path(134, 48, 9), GOLD, warp, 2.8, gloss=0.5)


def draw_astronomer_back(brush, pose):
    draw_orbit(brush, pose)
    draw_legs(brush, pose, rgb("2a2540"), rgb("4a3154"))
    draw_arm(brush, pose, -1, MIDNIGHT, ASTRONOMER_SKIN, GOLD, width=16)
    draw_arm(brush, pose, 1, MIDNIGHT, ASTRONOMER_SKIN, GOLD, width=16)
    cape = pose.cape(130, 244, 1.6)

    def cape_details():
        draw_folds(brush, cape, MIDNIGHT, (92, 112, 146, 166), 160)
        draw_hem(brush, cape, GOLD)
        draw_stars(brush, cape, (
            (128, 178, 10), (100, 160, 5), (156, 164, 6), (88, 206, 6), (112, 214, 5), (146, 210, 6), (172, 214, 5), (128, 146, 4)))
        brush.line("M 100 160 L 128 178 L 156 164 M 128 178 L 112 214 M 128 178 L 146 210", rgb("ffe9a3"), 1.6, cape, 0.7)

    brush.volume(ROBE_BACK, MIDNIGHT, cape, details=cape_details)
    brush.volume("M 84 130 C 96 114 160 114 172 130 C 160 146 96 146 84 130 Z", rgb("35459a"), pose.body)
    brush.line("M 88 133 C 100 144 156 144 168 133", GOLD, 3.4, pose.body)
    brush.volume(
        "M 90 92 C 78 80 82 58 92 52 C 92 36 108 26 120 30 C 130 22 150 24 156 34 C 172 38 178 56 172 66 "
        "C 178 80 174 92 164 98 C 156 114 142 112 134 108 C 122 116 104 112 100 102 C 96 100 92 98 90 92 Z",
        ASTRONOMER_HAIR, pose.body)
    hair_strands(brush, pose.body, ASTRONOMER_HAIR, (
        "M 104 50 Q 98 66 106 78", "M 126 44 Q 118 60 126 76", "M 150 48 Q 146 62 154 74", "M 114 84 Q 114 96 122 100",
        "M 140 82 Q 138 96 146 100"))


MOSS = rgb("4c7a35")
BARK = rgb("7a5130")
DRUID_BEARD = rgb("8b5a30")
DRUID_SKIN = rgb("eebb8b")
LEAF_TONES = (rgb("6fa23f"), rgb("4f8a39"), rgb("8dbb4b"))


def draw_antler(brush, warp):
    brush.ribbon("M 104 46 C 96 30 80 30 76 12", rgb("b98c5a"), 8, warp)
    brush.ribbon("M 91 29 C 80 34 68 30 62 22", rgb("b98c5a"), 6, warp)
    brush.ribbon("M 84 24 C 88 18 90 14 90 8", rgb("b98c5a"), 5, warp)


def draw_leaf(brush, warp, leaf_x, leaf_y, degrees, size, color):
    angle = math.radians(degrees)

    def place(x, y):
        return (leaf_x + (x * math.cos(angle) - y * math.sin(angle)) * size,
                leaf_y + (x * math.sin(angle) + y * math.cos(angle)) * size)

    placed = chain(place, warp)
    brush.volume("M 0 0 C -10 6 -10 18 0 28 C 10 18 10 6 0 0 Z", color, placed, 3.4)
    brush.line("M 0 4 L 0 22", darker(color, 0.4), 2, placed)


def draw_leaf_mantle(brush, warp, center_x=130):
    for row_y, half_width, size in ((136, 50, 1.05), (126, 42, 0.95)):
        for index in range(7):
            ratio = index / 6 * 2 - 1
            leaf_y = row_y - 12 * abs(ratio) ** 1.5
            draw_leaf(brush, warp, center_x + ratio * half_width, leaf_y, -ratio * 38, size, LEAF_TONES[(index + row_y) % 3])


def draw_druid_front(brush, pose):
    cape = pose.cape(130, 240, 2)
    brush.volume("M 100 126 C 74 150 56 196 50 230 C 82 242 150 242 188 228 L 158 126 Z", BARK, cape)
    draw_legs(brush, pose, rgb("5b3f28"), rgb("4a2f1c"))
    robe = pose.cape(150, 244)

    def robe_details():
        draw_folds(brush, robe, MOSS)
        draw_hem(brush, robe, rgb("b7cf6a"))
        brush.line("M 80 224 Q 96 214 108 226 Q 122 214 134 228 Q 148 216 160 226 Q 172 214 180 222",
                   rgb("a7c95c"), 3.4, robe)

    brush.volume(ROBE_FRONT, MOSS, robe, details=robe_details)
    draw_arm(brush, pose, -1, MOSS, DRUID_SKIN, BARK, width=16)
    draw_arm(brush, pose, 1, MOSS, DRUID_SKIN, BARK, width=16)
    draw_belt(brush, pose.body, BARK, None, 182, 38)
    draw_leaf_mantle(brush, pose.body, 131)
    draw_druid_head(brush, pose)


def draw_druid_head(brush, pose):
    warp = pose.body
    both_sides(lambda side: draw_antler(brush, chain(side, warp)), 133)
    draw_face(brush, warp, DRUID_SKIN, rgb("5d9a3a"), darker(DRUID_BEARD, 0.2), 2, False)
    beard = pose.cape(110, 184, 0.8)
    brush.volume(
        "M 98 84 C 96 122 106 156 134 184 C 160 158 172 122 169 84 C 164 94 156 98 150 98 C 142 94 134 94 126 98 "
        "C 114 100 104 94 98 84 Z", DRUID_BEARD, beard)
    hair_strands(brush, beard, DRUID_BEARD, (
        "M 112 108 Q 114 136 128 164", "M 126 112 Q 128 142 134 170", "M 144 112 Q 144 140 138 164", "M 157 106 Q 156 132 144 156"))
    highlight(brush, beard, DRUID_BEARD, "M 106 104 Q 106 122 114 138")
    brush.volume(ellipse_path(134, 160, 8, 5), GOLD, beard, 3)
    brush.volume("M 116 102 C 124 94 132 94 137 98 C 142 94 151 94 158 101 C 150 108 142 108 137 104 C 131 109 122 109 116 102 Z",
                 lighter(DRUID_BEARD, 0.18), warp, 3.4)
    brush.volume(
        "M 92 84 C 86 48 104 26 133 24 C 164 26 180 48 174 84 C 170 68 164 58 154 54 C 142 58 124 58 112 54 "
        "C 102 60 96 70 92 84 Z", MOSS, warp)
    brush.line("M 133 26 L 133 54", darker(MOSS, 0.45), 3, warp)
    for leaf_x, degrees, tone in ((112, 62, 0), (126, 20, 2), (142, -20, 1), (156, -62, 0)):
        draw_leaf(brush, warp, leaf_x, 44, degrees, 0.62, LEAF_TONES[tone])
    brush.volume(ellipse_path(134, 46, 6, 6), rgb("e4553a"), warp, 3, gloss=0.5)


def draw_druid_back(brush, pose):
    draw_legs(brush, pose, rgb("5b3f28"), rgb("4a2f1c"))
    draw_arm(brush, pose, -1, MOSS, DRUID_SKIN, BARK, width=16)
    draw_arm(brush, pose, 1, MOSS, DRUID_SKIN, BARK, width=16)
    cape = pose.cape(130, 244, 1.6)

    def cape_details():
        draw_folds(brush, cape, BARK, (92, 112, 146, 166), 168)
        draw_hem(brush, cape, rgb("a7c95c"))
        brush.line("M 128 240 C 128 210 126 196 128 176 M 128 214 Q 110 208 104 192 M 128 200 Q 146 196 152 180", rgb("a7c95c"), 4, cape)

    brush.volume(ROBE_BACK, BARK, cape, details=cape_details)
    draw_leaf_mantle(brush, pose.body, 128)
    both_sides(lambda side: draw_antler(brush, chain(side, shift(-4, 0), pose.body)), 132)
    brush.volume(
        "M 86 84 C 80 46 100 24 128 24 C 156 24 176 46 170 84 C 168 108 150 122 128 124 C 106 122 88 108 86 84 Z",
        MOSS, pose.body)
    brush.line("M 128 26 Q 130 70 128 122", darker(MOSS, 0.45), 3.4, pose.body)
    highlight(brush, pose.body, MOSS, "M 98 60 Q 102 44 114 38", 6)
    for leaf_x, leaf_y, degrees, tone in ((100, 52, 40, 0), (116, 42, 14, 2), (140, 42, -14, 1), (156, 52, -40, 0)):
        draw_leaf(brush, pose.body, leaf_x, leaf_y, degrees, 0.72, LEAF_TONES[tone])


VOID = rgb("4a2a78")
VOID_DARK = rgb("241538")
VOID_LIGHT = rgb("c56bff")
TATTERED_FRONT = (
    "M 101 128 L 157 128 C 168 160 182 196 192 226 L 180 234 L 172 224 L 160 246 L 148 230 L 134 248 L 120 232 "
    "L 106 246 L 96 226 L 84 240 L 68 226 C 78 196 90 160 101 128 Z")
TATTERED_BACK = (
    "M 92 124 L 164 124 C 178 160 190 198 198 228 L 184 236 L 174 224 L 160 248 L 146 232 L 128 250 L 112 232 "
    "L 98 248 L 84 226 L 72 238 L 58 228 C 66 198 78 160 92 124 Z")


def draw_crystals(brush, warp):
    brush.volume("M 92 132 L 74 118 L 60 88 L 82 104 L 104 124 Z", VOID_LIGHT, warp, 4, gloss=0.45)
    brush.volume("M 84 140 L 64 138 L 46 122 L 70 124 L 92 130 Z", rgb("9a4ee0"), warp, 4, gloss=0.45)
    brush.line("M 66 96 L 88 124", lighter(VOID_LIGHT, 0.7), 2.4, warp)


def draw_herald_front(brush, pose):
    cape = pose.cape(130, 240, 2.4)
    brush.volume("M 100 126 C 72 150 50 190 38 222 L 56 226 L 62 240 L 84 228 L 150 236 L 190 224 L 158 126 Z", VOID_DARK, cape)
    draw_legs(brush, pose, VOID_DARK, rgb("1a1226"))
    robe = pose.cape(150, 244, 1.4)

    def robe_details():
        draw_folds(brush, robe, VOID)
        brush.flat("M 122 126 L 146 126 L 152 250 L 116 250 Z", VOID_DARK, robe)
        for rune_y in (200, 218):
            brush.line(f"M 128 {rune_y} L 134 {rune_y - 6} L 140 {rune_y} L 134 {rune_y + 6} Z", VOID_LIGHT, 2.6, robe)

    brush.volume(TATTERED_FRONT, VOID, robe, details=robe_details)
    draw_arm(brush, pose, -1, VOID, rgb("8f86a8"), VOID_DARK, width=16)
    draw_arm(brush, pose, 1, VOID, rgb("8f86a8"), VOID_DARK, width=16)
    draw_belt(brush, pose.body, VOID_DARK, None, 180, 38)
    both_sides(lambda side: draw_crystals(brush, chain(side, pose.body)), 131)
    brush.volume("M 88 134 C 98 116 164 116 174 134 C 164 150 150 156 132 162 C 112 156 98 150 88 134 Z", VOID, pose.body)
    brush.glow(133, 144, 20, VOID_LIGHT, 0.6)
    brush.volume("M 133 130 L 143 143 L 133 158 L 123 143 Z", VOID_LIGHT, pose.body, 3.4, gloss=0.6)
    draw_herald_hood(brush, pose.body)


def draw_herald_hood(brush, warp):
    brush.volume(
        "M 84 98 C 74 58 92 30 118 14 C 126 8 132 4 140 2 C 140 12 146 18 154 26 C 178 44 188 70 178 100 "
        "C 168 122 150 128 134 128 C 112 128 92 120 84 98 Z", VOID, warp)
    brush.volume(
        "M 100 90 C 96 62 112 44 137 42 C 160 44 172 62 168 90 C 162 108 150 116 136 117 C 118 116 106 108 100 90 Z",
        rgb("120a1e"), warp, 4, gloss=0.02, depth=0.1)
    brush.line("M 96 90 C 92 58 110 39 137 37 C 164 39 176 60 172 90", rgb("8a5bc4"), 3.6, warp)
    highlight(brush, warp, VOID, "M 92 66 Q 98 44 116 30", 5)
    for side, eye_x in ((-1, 124), (1, 150)):
        brush.glow(eye_x, 84, 16, VOID_LIGHT, 0.75)
        brush.flat(f"M {eye_x - side * 9} {88} Q {eye_x} {74} {eye_x + side * 10} {77} Q {eye_x + side * 4} {93} {eye_x - side * 9} 88 Z", rgb("d98aff"), warp)
        brush.flat(ellipse_path(eye_x, 84, 3.4, 3.6), rgb("ffe9ff"), warp)


def draw_herald_back(brush, pose):
    draw_legs(brush, pose, VOID_DARK, rgb("1a1226"))
    draw_arm(brush, pose, -1, VOID, rgb("8f86a8"), VOID_DARK, width=16)
    draw_arm(brush, pose, 1, VOID, rgb("8f86a8"), VOID_DARK, width=16)
    cape = pose.cape(130, 244, 1.8)

    def cape_details():
        draw_folds(brush, cape, VOID_DARK, (88, 110, 146, 168), 160)
        brush.line("M 128 166 L 144 186 L 128 210 L 112 186 Z M 128 156 L 128 222 M 104 186 L 152 186", VOID_LIGHT, 3.2, cape)

    brush.volume(TATTERED_BACK, rgb("38215c"), cape, details=cape_details)
    both_sides(lambda side: draw_crystals(brush, chain(side, pose.body)), 128)
    brush.volume(
        "M 78 100 C 68 58 86 30 108 16 C 116 10 118 6 116 0 C 132 4 142 14 150 24 C 176 42 186 68 178 100 "
        "C 170 126 150 134 128 134 C 106 134 86 126 78 100 Z", VOID, pose.body)
    brush.line("M 122 12 Q 134 70 128 132", darker(VOID, 0.5), 3.6, pose.body)
    highlight(brush, pose.body, VOID, "M 88 66 Q 94 44 110 32", 6)
