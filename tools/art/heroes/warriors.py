from anatomy import both_sides, draw_arm, draw_belt, draw_eyes, draw_legs, highlight
from brush import chain, darker, ellipse_path, lighter, rgb, shift, star_path

TORSO = "M 94 128 C 108 118 150 118 164 128 L 164 188 C 150 196 108 196 94 188 Z"
GOLD = rgb("e8b13f")

STEEL = rgb("b9c4d4")
TABARD = rgb("f3ead6")
SUN_CAPE = rgb("c4432e")


def draw_cape_front(brush, pose, color, lining_width=1.0):
    cape = pose.cape(130, 236, 2.4)
    left = 50 - 10 * lining_width
    brush.volume(
        f"M 98 126 C 76 150 62 190 {left} 222 C 80 236 146 236 178 224 L 158 126 Z", darker(color, 0.12), cape)


def draw_cape_back(brush, pose, color, trim, details=None):
    cape = pose.cape(130, 234, 1.6)

    def cape_details():
        for fold_x in (90, 110, 148, 168):
            spread = (fold_x - 128) * 0.25
            brush.line(f"M {fold_x} 154 Q {fold_x + spread * 0.5} 194 {fold_x + spread} 238", darker(color, 0.5), 5.5, cape, 0.7)
        if trim is not None:
            brush.line("M 66 224 C 96 236 160 236 190 224", trim, 8, cape)
        if details is not None:
            details(cape)

    brush.volume("M 92 124 L 164 124 C 176 158 186 196 189 226 C 160 238 96 238 67 226 C 70 196 80 158 92 124 Z", color, cape, details=cape_details)


def draw_pauldron(brush, warp, color, trim):
    brush.volume("M 72 146 C 66 122 82 112 102 120 C 108 128 104 142 98 150 C 90 154 78 152 72 146 Z", color, warp, gloss=0.4)
    brush.line("M 76 143 C 84 149 92 148 99 144", trim, 4, warp)


def draw_sun(brush, warp, center_x, center_y, radius):
    brush.volume(star_path(center_x, center_y, radius, 8, 0.6), GOLD, warp, 3, gloss=0.4)
    brush.flat(ellipse_path(center_x, center_y, radius * 0.42, radius * 0.42), lighter(GOLD, 0.6), warp)


def draw_paladin_front(brush, pose):
    draw_cape_front(brush, pose, SUN_CAPE)
    draw_legs(brush, pose, darker(STEEL, 0.25), STEEL, GOLD)
    draw_arm(brush, pose, -1, STEEL, darker(STEEL, 0.15), GOLD, width=15)
    draw_arm(brush, pose, 1, STEEL, darker(STEEL, 0.15), GOLD, width=15)
    brush.volume(TORSO, STEEL, pose.body, gloss=0.4)
    skirt = pose.cape(180, 226, 0.7)

    def tabard_trim():
        brush.line("M 108 126 L 104 222 Q 132 232 162 222 L 156 126", GOLD, 5, skirt)

    brush.volume("M 108 122 L 156 122 L 162 220 Q 132 232 104 220 Z", TABARD, skirt, details=tabard_trim)
    draw_sun(brush, pose.body, 132, 158, 15)
    draw_belt(brush, pose.body, rgb("7a4a2a"), GOLD, 182, 37)
    both_sides(lambda side: draw_pauldron(brush, chain(side, shift(3, 0), pose.body), STEEL, GOLD), 128)
    draw_paladin_helmet(brush, pose)


def draw_plume(brush, warp):
    brush.volume(
        "M 128 30 C 118 8 92 0 72 14 C 58 26 58 48 68 66 C 72 52 82 44 94 44 C 108 42 120 40 128 30 Z", SUN_CAPE, warp)
    brush.line("M 116 26 C 100 16 82 20 72 36 M 112 34 C 96 30 82 36 74 48", darker(SUN_CAPE, 0.35), 3, warp)


def draw_paladin_helmet(brush, pose):
    warp = pose.body
    draw_plume(brush, pose.cape(120, 10, 1))
    brush.volume(
        "M 90 78 C 88 42 108 24 134 24 C 162 24 180 44 176 78 L 172 106 C 160 120 148 124 138 126 C 118 124 102 116 94 106 Z",
        STEEL, warp, gloss=0.5)
    brush.volume("M 128 22 L 142 22 L 144 72 L 128 72 Z", GOLD, warp, 3.6, gloss=0.45)
    brush.flat("M 100 74 C 114 70 158 70 172 74 L 170 88 C 156 85 116 85 101 88 Z", rgb("150f1c"), warp)
    for eye_x in (124, 150):
        brush.flat(ellipse_path(eye_x, 80, 6, 4.2), rgb("ffe9a3"), warp)
        brush.flat(ellipse_path(eye_x + 1.4, 80, 2.6, 3.4), rgb("3a5fae"), warp)
    brush.line("M 98 70 C 114 66 158 66 174 70", GOLD, 5, warp)
    brush.line("M 101 92 C 116 89 156 89 170 92", GOLD, 5, warp)
    brush.line("M 138 92 L 138 122", darker(STEEL, 0.5), 3.4, warp)
    for hole_x in (114, 124, 150, 160):
        brush.line(f"M {hole_x} 100 L {hole_x} 109", rgb("201828"), 3.6, warp)
    both_sides(lambda side: brush.volume(ellipse_path(92, 80, 8, 10), GOLD, chain(side, warp), 3.6, gloss=0.4), 134)


def draw_paladin_back(brush, pose):
    draw_legs(brush, pose, darker(STEEL, 0.25), STEEL, GOLD)
    draw_arm(brush, pose, -1, STEEL, darker(STEEL, 0.15), GOLD, width=15)
    draw_arm(brush, pose, 1, STEEL, darker(STEEL, 0.15), GOLD, width=15)
    draw_cape_back(brush, pose, SUN_CAPE, GOLD, lambda cape: draw_sun(brush, cape, 128, 182, 24))
    both_sides(lambda side: draw_pauldron(brush, chain(side, pose.body), STEEL, GOLD), 128)
    warp = pose.body
    brush.volume(
        "M 84 78 C 82 42 102 24 128 24 C 154 24 174 42 172 78 L 168 108 C 154 124 102 124 88 108 Z", STEEL, warp, gloss=0.5)
    brush.line("M 86 84 C 104 92 152 92 170 84", GOLD, 6, warp)
    brush.line("M 91 108 C 106 118 150 118 165 108", GOLD, 5, warp)
    brush.volume(
        "M 114 18 C 122 6 136 6 144 18 C 152 44 150 76 138 104 C 132 112 124 112 118 104 C 106 76 106 44 114 18 Z",
        SUN_CAPE, pose.cape(20, 110, 0.8))
    brush.line("M 122 26 Q 116 60 124 98 M 134 24 Q 142 60 133 98", darker(SUN_CAPE, 0.35), 3, pose.cape(20, 110, 0.8))


LACQUER = rgb("a82430")
NIGHT_IRON = rgb("38333f")
CORD = rgb("e6cf9a")


def draw_shoulder_guard(brush, warp):
    for row in range(3):
        top = 122 + row * 14
        brush.volume(
            f"M {74 - row * 2} {top} L {100 - row} {top - 3} L {99 - row} {top + 13} L {70 - row * 2} {top + 16} Z",
            LACQUER, warp, 3.8, gloss=0.35)
        brush.line(f"M {80 - row * 2} {top + 4} L {79 - row * 2} {top + 11} M {90 - row} {top + 3} L {89 - row} {top + 10}", CORD, 3, warp)


def draw_skirt_plates(brush, warp, plates):
    for left, right in plates:
        lean = ((left + right) / 2 - 128) * 0.16
        for row in range(3):
            top = 190 + row * 11
            brush.volume(
                f"M {left + lean * row} {top} L {right + lean * row} {top} "
                f"L {right + lean * (row + 1)} {top + 12} L {left + lean * (row + 1)} {top + 12} Z",
                LACQUER, warp, 3.4, gloss=0.3)
        brush.line(f"M {(left + right) / 2} 194 L {(left + right) / 2 + lean * 2.6} 219", CORD, 3, warp)


def draw_ronin_front(brush, pose):
    hakama = rgb("2f3350")
    draw_legs(brush, pose, hakama, NIGHT_IRON, rgb("4a4456"), 18)
    draw_arm(brush, pose, -1, hakama, NIGHT_IRON, LACQUER, width=15)
    draw_arm(brush, pose, 1, hakama, NIGHT_IRON, LACQUER, width=15)

    def lamellae():
        for row_y in (142, 156, 170):
            brush.line(f"M 90 {row_y} Q 130 {row_y + 6} 168 {row_y}", darker(LACQUER, 0.55), 3, pose.body)
            for cord_x in (104, 118, 146, 160):
                brush.line(f"M {cord_x} {row_y - 8} L {cord_x} {row_y - 2}", CORD, 3, pose.body)

    brush.volume(TORSO, LACQUER, pose.body, details=lamellae)
    draw_skirt_plates(brush, pose.cape(186, 230, 0.5), ((86, 108), (150, 172), (109, 128), (130, 149)))
    draw_belt(brush, pose.body, rgb("efe4c8"), None, 180, 38)
    brush.volume("M 126 180 L 142 180 L 146 196 L 134 191 L 122 197 Z", rgb("efe4c8"), pose.body, 3.4)
    both_sides(lambda side: draw_shoulder_guard(brush, chain(side, pose.body)), 129)
    draw_ronin_head(brush, pose.body)


def draw_crest(brush, warp, center_x):
    brush.volume(
        f"M {center_x} 50 C {center_x - 24} 46 {center_x - 42} 28 {center_x - 44} 2 C {center_x - 34} 22 {center_x - 18} 34 {center_x} 36 "
        f"C {center_x + 18} 34 {center_x + 34} 22 {center_x + 44} 2 C {center_x + 42} 28 {center_x + 24} 46 {center_x} 50 Z",
        GOLD, warp, 4, gloss=0.5)
    brush.volume(ellipse_path(center_x, 44, 9, 9), LACQUER, warp, 3.4, gloss=0.4)


def draw_neck_guard(brush, warp):
    for row in range(3):
        top = 68 + row * 13
        spread = row * 6
        brush.volume(
            f"M {94 - spread} {top} L {108 - spread * 0.4} {top + 2} L {104 - spread * 0.4} {top + 17} L {83 - spread} {top + 15} Z",
            NIGHT_IRON, warp, 3.8, gloss=0.3)
        brush.line(f"M {92 - spread} {top + 7} L {101 - spread * 0.5} {top + 8}", LACQUER, 3.4, warp)


def draw_ronin_head(brush, warp):
    skin = rgb("e9b98d")
    brush.volume("M 98 60 L 172 60 C 174 92 160 116 136 120 C 112 118 98 94 98 60 Z", skin, warp)
    draw_eyes(brush, warp, rgb("6b3a22"), brow=rgb("231a1e"), brow_tilt=3.5, center_y=82)

    def mask_details():
        brush.line("M 118 110 Q 137 102 156 110", rgb("15101a"), 4, warp)
        for tooth_x in (126, 134, 142, 150):
            brush.line(f"M {tooth_x} 106 L {tooth_x} 111", CORD, 3, warp)

    brush.volume(
        "M 97 88 C 108 98 124 99 131 92 L 137 88 L 143 92 C 150 99 162 98 171 88 C 172 108 156 126 137 130 C 114 126 100 108 97 88 Z",
        LACQUER, warp, details=mask_details)
    both_sides(lambda side: draw_neck_guard(brush, chain(side, warp)), 134)
    brush.volume("M 90 66 C 88 36 108 20 134 20 C 162 20 182 36 178 66 C 160 58 110 58 90 66 Z", NIGHT_IRON, warp, gloss=0.4)
    for rib_x, end_x in ((116, 106), (152, 163)):
        brush.line(f"M {(rib_x + 134) / 2} 24 Q {rib_x} 36 {end_x} 58", darker(NIGHT_IRON, 0.5), 3, warp)
    brush.volume("M 84 68 C 108 54 160 54 184 68 C 176 76 170 74 162 71 C 144 66 124 66 106 71 C 98 74 92 76 84 68 Z", LACQUER, warp, 4)
    draw_crest(brush, warp, 135)


def draw_ronin_back(brush, pose):
    hakama = rgb("2f3350")
    draw_legs(brush, pose, hakama, NIGHT_IRON, rgb("4a4456"), 18)
    draw_arm(brush, pose, -1, hakama, NIGHT_IRON, LACQUER, width=15)
    draw_arm(brush, pose, 1, hakama, NIGHT_IRON, LACQUER, width=15)
    brush.volume(TORSO, LACQUER, pose.body)
    draw_skirt_plates(brush, pose.cape(186, 230, 0.5), ((84, 106), (150, 172), (107, 127), (129, 149)))
    draw_belt(brush, pose.body, rgb("efe4c8"), None, 180, 38)

    def banner_details():
        brush.volume(ellipse_path(128, 164, 13, 13), LACQUER, pose.body, 0)

    brush.volume("M 104 126 L 152 126 L 156 196 L 128 206 L 100 196 Z", rgb("efe4c8"), pose.cape(130, 206, 0.8), details=banner_details)
    both_sides(lambda side: draw_shoulder_guard(brush, chain(side, pose.body)), 128)
    for row in range(3):
        top = 78 + row * 14
        spread = row * 7
        brush.volume(
            f"M {88 - spread} {top} Q 128 {top + 12} {168 + spread} {top} L {173 + spread} {top + 15} Q 128 {top + 29} {83 - spread} {top + 15} Z",
            NIGHT_IRON, pose.body, 3.8, gloss=0.3)
        brush.line(f"M {92 - spread} {top + 8} Q 128 {top + 20} {164 + spread} {top + 8}", LACQUER, 3.6, pose.body)
    draw_crest(brush, chain(shift(0, 2), pose.body), 128)
    brush.volume("M 82 84 C 76 42 100 20 128 20 C 156 20 180 42 174 84 C 156 96 100 96 82 84 Z", NIGHT_IRON, pose.body, gloss=0.4)
    for rib_x in (104, 118, 138, 152):
        brush.line(f"M 128 24 Q {rib_x} 46 {rib_x + (rib_x - 128) * 0.4} 88", darker(NIGHT_IRON, 0.5), 3, pose.body)
    brush.volume(ellipse_path(128, 24, 9, 5), GOLD, pose.body, 3.4, gloss=0.5)


OBSIDIAN = rgb("3b3440")
EMBER = rgb("ff8a2b")
DRAGON_CAPE = rgb("6d1f24")
BONE = rgb("d9c6a0")
TATTERS_BACK = (
    "M 92 124 L 164 124 C 180 158 192 192 200 218 L 182 224 L 172 214 L 160 238 L 144 222 L 128 242 L 112 222 "
    "L 96 238 L 84 214 L 74 224 L 56 218 C 64 192 76 158 92 124 Z")


def draw_dragon_shoulder(brush, warp):
    brush.volume("M 84 126 L 58 98 L 72 128 Z", BONE, warp, 4, gloss=0.35)
    brush.volume("M 74 138 L 48 122 L 68 146 Z", BONE, warp, 4, gloss=0.35)
    brush.volume("M 68 150 C 64 124 82 112 104 120 C 108 132 104 146 96 154 C 86 158 74 156 68 150 Z", OBSIDIAN, warp, gloss=0.35)
    brush.line("M 78 136 Q 88 128 98 132 M 76 146 Q 88 138 99 143", EMBER, 2.8, warp)


def draw_scales(brush, warp, center_x):
    for row in range(4):
        for column in range(5):
            scale_x = center_x - 28 + column * 14 + (7 if row % 2 else 0)
            scale_y = 132 + row * 13
            brush.line(f"M {scale_x - 7} {scale_y} Q {scale_x} {scale_y + 12} {scale_x + 7} {scale_y}", darker(OBSIDIAN, 0.65), 2.8, warp)


def draw_dragon_front(brush, pose):
    cape = pose.cape(130, 236, 2.4)
    brush.volume("M 98 126 C 72 148 50 184 36 212 L 54 214 L 60 230 L 82 218 L 150 228 L 182 216 L 158 126 Z", DRAGON_CAPE, cape)
    draw_legs(brush, pose, rgb("2a2530"), OBSIDIAN, rgb("5a4d58"))
    draw_arm(brush, pose, -1, OBSIDIAN, rgb("2a2530"), rgb("5a4d58"), width=15)
    draw_arm(brush, pose, 1, OBSIDIAN, rgb("2a2530"), rgb("5a4d58"), width=15)
    brush.volume(TORSO, OBSIDIAN, pose.body, gloss=0.3, details=lambda: draw_scales(brush, pose.body, 128))
    brush.volume("M 104 186 L 158 186 L 164 212 L 146 208 L 132 224 L 118 208 L 98 212 Z", rgb("5a4d58"), pose.cape(186, 226, 0.5))
    brush.glow(133, 154, 24, EMBER, 0.7)
    brush.volume("M 133 138 L 145 152 L 133 172 L 121 152 Z", EMBER, pose.body, 3.6, gloss=0.6)
    draw_belt(brush, pose.body, rgb("4a2a24"), BONE, 180, 37)
    both_sides(lambda side: draw_dragon_shoulder(brush, chain(side, pose.body)), 129)
    draw_dragon_helmet(brush, pose.body)


def draw_dragon_horn(brush, warp):
    brush.volume("M 100 52 C 84 46 70 34 66 4 C 78 20 94 26 114 34 Z", BONE, warp, 4.2, gloss=0.4)
    brush.line("M 78 28 L 86 24 M 87 38 L 95 29", darker(BONE, 0.45), 3, warp)
    brush.volume("M 96 78 C 82 78 70 72 62 58 C 76 62 88 60 100 60 Z", BONE, warp, 4, gloss=0.4)


def draw_dragon_helmet(brush, warp):
    both_sides(lambda side: draw_dragon_horn(brush, chain(side, warp)), 134)
    brush.volume(
        "M 90 76 C 88 42 108 24 134 24 C 162 24 180 42 177 76 C 176 100 164 118 140 126 C 112 120 94 102 90 76 Z",
        OBSIDIAN, warp, gloss=0.4)
    brush.flat("M 100 74 L 130 86 L 128 98 C 114 98 102 90 100 74 Z", rgb("120a10"), warp)
    brush.flat("M 172 74 L 146 86 L 148 98 C 160 98 170 90 172 74 Z", rgb("120a10"), warp)
    for eye_x in (117, 157):
        brush.glow(eye_x, 88, 13, EMBER, 0.8)
    brush.flat("M 106 82 L 127 90 L 122 95 C 114 95 108 90 106 82 Z", rgb("ffb14a"), warp)
    brush.flat("M 167 82 L 148 90 L 152 95 C 160 95 166 90 167 82 Z", rgb("ffb14a"), warp)
    brush.volume("M 94 66 L 130 82 L 138 76 L 146 82 L 176 66 L 166 58 L 138 66 L 106 56 Z", rgb("5a4d58"), warp, 3.8, gloss=0.35)
    brush.volume("M 130 80 L 146 80 L 156 108 L 139 126 L 120 108 Z", rgb("5a4d58"), warp, 4, gloss=0.35)
    brush.line("M 131 104 L 134 98 M 146 104 L 143 98", rgb("120a10"), 3.6, warp)
    for fang_x in (126, 150):
        brush.volume(f"M {fang_x - 5} 108 L {fang_x + 5} 108 L {fang_x} 122 Z", BONE, warp, 2.8)
    brush.volume("M 126 58 L 134 14 L 146 58 L 137 66 Z", rgb("5a4d58"), warp, 4, gloss=0.4)
    highlight(brush, warp, OBSIDIAN, "M 100 54 Q 106 40 118 34", 4)


def draw_dragon_back(brush, pose):
    draw_legs(brush, pose, rgb("2a2530"), OBSIDIAN, rgb("5a4d58"))
    draw_arm(brush, pose, -1, OBSIDIAN, rgb("2a2530"), rgb("5a4d58"), width=15)
    draw_arm(brush, pose, 1, OBSIDIAN, rgb("2a2530"), rgb("5a4d58"), width=15)
    cape = pose.cape(130, 236, 1.8)

    def ribs():
        for end_x, end_y in ((66, 218), (96, 236), (128, 240), (160, 236), (190, 218)):
            brush.line(f"M 128 130 Q {(128 + end_x) / 2 + (end_x - 128) * 0.15} 170 {end_x} {end_y}", darker(DRAGON_CAPE, 0.5), 5, cape)

    brush.volume(TATTERS_BACK, DRAGON_CAPE, cape, details=ribs)
    both_sides(lambda side: draw_dragon_shoulder(brush, chain(side, pose.body)), 128)
    warp = pose.body
    both_sides(lambda side: draw_dragon_horn(brush, chain(side, shift(-6, 0), warp)), 134)
    brush.volume("M 84 76 C 82 42 102 24 128 24 C 154 24 174 42 172 76 C 170 104 154 120 128 122 C 102 120 86 104 84 76 Z", OBSIDIAN, warp, gloss=0.4)
    for spike_y in (100, 78, 56, 34):
        brush.volume(f"M 116 {spike_y} L 128 {spike_y - 26} L 140 {spike_y} L 128 {spike_y + 8} Z", rgb("5a4d58"), warp, 3.8, gloss=0.4)
    highlight(brush, warp, OBSIDIAN, "M 94 60 Q 98 44 110 36", 4)
