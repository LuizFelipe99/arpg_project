from anatomy import both_sides, draw_arm, draw_belt, draw_eyes, draw_face, draw_legs, draw_quiver, hair_strands, highlight
from brush import chain, darker, ellipse_path, lighter, rgb, shift

TORSO = "M 96 128 C 110 118 148 118 162 128 L 160 184 C 148 192 110 192 98 184 Z"
GOLD = rgb("e8b13f")

ELF_SKIN = rgb("f2c8a0")
ELF_HAIR = rgb("d8643a")
ELF_TUNIC = rgb("2f8a72")
ELF_CAPE = rgb("1f5a58")
ELF_LEATHER = rgb("7a4c2c")


def draw_skirt(brush, warp, color, hem, bottom=218):
    def trim():
        brush.line(f"M 88 {bottom} L 110 {bottom - 8} L 131 {bottom + 4} L 152 {bottom - 8} L 174 {bottom}", hem, 7, warp)

    brush.volume(
        f"M 98 180 L 160 180 L 172 {bottom} L 152 {bottom - 8} L 131 {bottom + 4} L 110 {bottom - 8} L 88 {bottom} Z",
        color, warp, details=trim)


def draw_bandolier(brush, warp, leather, is_back=False):
    path = "M 158 128 L 100 180" if is_back else "M 100 128 L 160 178"
    brush.line(path, darker(leather, 0.7), 12, warp)
    brush.line(path, leather, 6.5, warp)


def draw_long_cape(brush, pose, color, trim, pattern=None):
    cape = pose.cape(130, 236, 1.8)

    def details():
        for fold_x in (92, 112, 146, 166):
            spread = (fold_x - 128) * 0.22
            brush.line(f"M {fold_x} 156 Q {fold_x + spread * 0.5} 196 {fold_x + spread} 238", darker(color, 0.5), 5, cape, 0.7)
        brush.line("M 68 218 L 98 230 L 128 236 L 158 230 L 188 218", trim, 7, cape)
        if pattern is not None:
            pattern(cape)

    brush.volume("M 94 124 L 162 124 C 176 156 186 192 188 218 L 158 230 L 128 238 L 98 230 L 68 218 C 70 192 80 156 94 124 Z", color, cape, details=details)


def draw_elf_front(brush, pose):
    cape = pose.cape(130, 236, 2.4)
    brush.volume("M 98 126 C 74 150 60 188 48 218 L 84 230 L 150 230 L 176 218 L 158 126 Z", ELF_CAPE, cape)
    draw_quiver(brush, pose.body, ELF_LEATHER, GOLD, rgb("bfe8d2"), True)
    hair_back = pose.cape(80, 180, 1.8)
    brush.volume("M 92 66 C 78 100 72 140 82 172 C 92 180 102 172 104 160 L 112 100 Z", ELF_HAIR, hair_back)
    draw_legs(brush, pose, rgb("e8d9b8"), ELF_LEATHER, lighter(ELF_LEATHER, 0.2), 15)
    draw_arm(brush, pose, -1, rgb("e8d9b8"), ELF_SKIN, ELF_LEATHER, width=11, center_x=129)
    draw_arm(brush, pose, 1, rgb("e8d9b8"), ELF_SKIN, ELF_LEATHER, width=11, center_x=129)
    draw_skirt(brush, pose.cape(180, 222, 0.6), ELF_TUNIC, GOLD, 212)
    brush.volume(TORSO, ELF_TUNIC, pose.body)
    brush.volume("M 116 122 L 148 122 L 133 146 Z", ELF_SKIN, pose.body, 3.6)
    brush.line("M 114 122 L 133 148 L 150 122", GOLD, 4, pose.body)
    draw_bandolier(brush, pose.body, ELF_LEATHER)
    draw_belt(brush, pose.body, ELF_LEATHER, GOLD, 176, 33, 129)
    for offset, tone in ((12, 0.0), (4, 0.18)):
        both_sides(lambda side: brush.volume(
            f"M 102 120 C 84 116 74 {128 + offset} 72 {142 + offset} C 86 {140 + offset} 98 {136 + offset} 104 128 Z",
            lighter(ELF_TUNIC, tone), chain(side, pose.body), 3.8), 129)
    draw_elf_head(brush, pose)


def draw_elf_ear(brush, warp, tip_x=74):
    brush.volume(f"M 102 74 C 92 66 {tip_x + 6} 58 {tip_x} 50 C {tip_x + 2} 72 88 92 104 94 Z", ELF_SKIN, warp, 4, depth=0.18)
    brush.line(f"M 100 80 Q 90 74 {tip_x + 8} 62", darker(ELF_SKIN, 0.35), 2.6, warp)


def draw_elf_head(brush, pose):
    warp = pose.body
    draw_face(brush, warp, ELF_SKIN, rgb("2fa27c"), darker(ELF_HAIR, 0.35), -0.5)
    draw_elf_ear(brush, warp)
    brush.volume("M 168 74 C 174 68 184 60 192 52 C 192 70 182 88 168 92 Z", ELF_SKIN, warp, 4, depth=0.18)
    brush.volume(
        "M 94 78 C 84 44 106 18 136 18 C 168 18 184 44 175 80 C 172 66 166 58 156 52 C 146 60 130 64 116 62 C 106 64 98 70 94 78 Z",
        ELF_HAIR, warp)
    hair_strands(brush, warp, ELF_HAIR, ("M 104 60 Q 112 36 134 26", "M 128 60 Q 146 48 150 30", "M 164 56 Q 164 42 154 30"))
    highlight(brush, warp, ELF_HAIR, "M 106 44 Q 114 32 128 27", 5)
    brush.volume("M 100 76 C 94 92 94 112 100 128 C 108 122 108 100 106 76 Z", ELF_HAIR, pose.cape(80, 128, 0.7), 4)
    brush.line("M 95 62 Q 134 72 174 60", darker(GOLD, 0.6), 7, warp)
    brush.line("M 95 62 Q 134 72 174 60", GOLD, 3.6, warp)
    brush.volume("M 137 56 L 143 66 L 137 78 L 131 66 Z", rgb("5fe0b0"), warp, 3, gloss=0.6)


def draw_elf_back(brush, pose):
    draw_legs(brush, pose, rgb("e8d9b8"), ELF_LEATHER, lighter(ELF_LEATHER, 0.2), 15)
    draw_arm(brush, pose, -1, rgb("e8d9b8"), ELF_SKIN, ELF_LEATHER, width=11)
    draw_arm(brush, pose, 1, rgb("e8d9b8"), ELF_SKIN, ELF_LEATHER, width=11)
    draw_long_cape(brush, pose, ELF_CAPE, GOLD, lambda cape: brush.line(
        "M 128 222 Q 106 206 128 180 Q 150 206 128 222 M 128 180 L 128 222", rgb("7fd0b0"), 3.6, cape))
    both_sides(lambda side: draw_elf_ear(brush, chain(side, shift(-6, 0), pose.body)), 134)
    hair = pose.cape(80, 184, 1.2)
    brush.volume(
        "M 84 76 C 78 38 102 18 128 18 C 154 18 178 38 172 76 C 178 110 176 146 162 166 C 152 158 144 176 128 182 "
        "C 114 176 104 158 94 166 C 80 146 78 110 84 76 Z", ELF_HAIR, hair)
    hair_strands(brush, hair, ELF_HAIR, (
        "M 100 60 Q 90 110 98 154", "M 116 50 Q 110 110 118 166", "M 140 50 Q 146 110 138 166", "M 156 60 Q 166 110 158 154"), 3.4)
    highlight(brush, hair, ELF_HAIR, "M 96 58 Q 100 40 116 30", 6)
    brush.line("M 84 66 Q 128 82 172 66", darker(GOLD, 0.6), 8, pose.body)
    brush.line("M 84 66 Q 128 82 172 66", GOLD, 4, pose.body)
    draw_quiver(brush, chain(shift(6, 26), pose.body), ELF_LEATHER, GOLD, rgb("bfe8d2"), False)


RAVEN = rgb("343a52")
RAVEN_DARK = rgb("1f2234")
RAVEN_SHEEN = rgb("5870a8")
BEAK = rgb("e0b75a")
RAVEN_CLOTH = rgb("4b4a5e")


def draw_feather(brush, warp, feather_x, feather_y, lean, length, color):
    def place(x, y):
        return feather_x + x + lean * y / length, feather_y + y

    placed = chain(place, warp)
    brush.volume(f"M -8 0 C -11 {length * 0.5} -6 {length * 0.85} 0 {length} C 6 {length * 0.85} 11 {length * 0.5} 8 0 Z", color, placed, 3.4)
    brush.line(f"M 0 5 L 0 {length * 0.78}", lighter(color, 0.3), 1.8, placed, 0.8)


def draw_feather_mantle(brush, warp, center_x, spread=1.0):
    for row_y, half_width, length, color in ((128, 54, 34, RAVEN), (120, 46, 28, RAVEN_SHEEN)):
        for index in range(8):
            ratio = index / 7 * 2 - 1
            draw_feather(brush, warp, center_x + ratio * half_width * spread, row_y - 5 * abs(ratio), ratio * 12, length, color)


def draw_raven_front(brush, pose):
    cape = pose.cape(130, 236, 2.4)
    for index in range(6):
        draw_feather(brush, cape, 98 - index * 5, 140 + index * 4, -16 - index * 4, 84 - index * 6, RAVEN_DARK if index % 2 else RAVEN)
    draw_quiver(brush, pose.body, RAVEN_CLOTH, BEAK, RAVEN_SHEEN, True)
    draw_legs(brush, pose, RAVEN_DARK, rgb("2b2733"), BEAK, 15)
    draw_arm(brush, pose, -1, RAVEN_CLOTH, RAVEN_DARK, rgb("7a5a3a"), width=12, center_x=129)
    draw_arm(brush, pose, 1, RAVEN_CLOTH, RAVEN_DARK, rgb("7a5a3a"), width=12, center_x=129)
    draw_skirt(brush, pose.cape(180, 222, 0.6), RAVEN_CLOTH, RAVEN_DARK, 216)
    brush.volume(TORSO, RAVEN_CLOTH, pose.body)
    draw_bandolier(brush, pose.body, rgb("7a5a3a"))
    draw_belt(brush, pose.body, rgb("7a5a3a"), BEAK, 176, 33, 129)
    draw_feather_mantle(brush, pose.body, 130)
    draw_raven_head(brush, pose.body)


def draw_raven_head(brush, warp):
    for lean, base_x, top in ((-18, 112, 10), (-6, 124, 4), (6, 136, 8)):
        brush.volume(f"M {base_x - 9} 40 Q {base_x + lean - 6} 24 {base_x + lean} {top} Q {base_x + 8} 20 {base_x + 11} 38 Z", RAVEN_SHEEN, warp, 3.8)
    brush.volume(
        "M 88 82 C 82 44 104 22 134 22 C 164 22 182 44 177 80 C 174 108 156 126 134 126 C 110 126 92 108 88 82 Z", RAVEN, warp)
    highlight(brush, warp, RAVEN, "M 98 60 Q 104 42 120 34", 6)
    for lens_x, radius in ((120, 14), (154, 12.5)):
        brush.volume(ellipse_path(lens_x, 78, radius, radius + 1), BEAK, warp, 3.8, gloss=0.4)
        brush.volume(ellipse_path(lens_x + 0.6, 78, radius - 5, radius - 4), rgb("ff9d3c"), warp, 2.8, gloss=0.6)
        brush.flat(ellipse_path(lens_x - 2, 74, 2.8, 3), rgb("fff4d8"), warp)
    brush.volume("M 122 92 C 130 82 146 82 156 90 C 174 96 188 108 194 126 C 176 120 158 120 142 116 C 130 112 124 104 122 92 Z", BEAK, warp, gloss=0.35)
    brush.line("M 130 102 C 150 104 170 110 188 122", darker(BEAK, 0.5), 3, warp)
    brush.flat(ellipse_path(144, 95, 3.4, 2), darker(BEAK, 0.7), warp)


def draw_raven_back(brush, pose):
    draw_legs(brush, pose, RAVEN_DARK, rgb("2b2733"), BEAK, 15)
    draw_arm(brush, pose, -1, RAVEN_CLOTH, RAVEN_DARK, rgb("7a5a3a"), width=12)
    draw_arm(brush, pose, 1, RAVEN_CLOTH, RAVEN_DARK, rgb("7a5a3a"), width=12)
    cape = pose.cape(130, 240, 1.8)
    brush.volume("M 92 124 L 164 124 L 182 200 L 128 220 L 74 200 Z", RAVEN_DARK, cape)
    for row_y, half_width, length, count, color in (
            (174, 48, 62, 7, RAVEN_DARK), (152, 44, 54, 6, RAVEN), (134, 40, 46, 5, RAVEN_DARK)):
        for index in range(count):
            ratio = index / (count - 1) * 2 - 1
            draw_feather(brush, cape, 128 + ratio * half_width, row_y, ratio * 14, length - 6 * abs(ratio), color)
    draw_feather_mantle(brush, pose.body, 128)
    for lean, base_x, top in ((-8, 116, 8), (0, 128, 2), (8, 140, 8)):
        brush.volume(f"M {base_x - 10} 42 Q {base_x + lean - 6} 24 {base_x + lean} {top} Q {base_x + 8} 20 {base_x + 10} 42 Z", RAVEN_SHEEN, pose.body, 3.8)
    brush.volume("M 82 80 C 78 42 102 22 128 22 C 154 22 178 42 174 80 C 172 108 152 126 128 126 C 104 126 84 108 82 80 Z", RAVEN, pose.body)
    highlight(brush, pose.body, RAVEN, "M 92 60 Q 98 42 112 34", 6)
    brush.line("M 84 80 Q 128 96 172 80", rgb("7a5a3a"), 8, pose.body)
    draw_quiver(brush, chain(shift(6, 26), pose.body), RAVEN_CLOTH, BEAK, RAVEN_SHEEN, False)


SAND = rgb("ead2a0")
NOMAD_CLOTH = rgb("c99a5b")
TURQUOISE = rgb("2ea3a5")
NOMAD_SKIN = rgb("b87a4c")
NOMAD_LEATHER = rgb("7a4428")


def draw_scarf_tail(brush, pose, start_x, start_y):
    tail = pose.cape(start_y, start_y + 90, 4)
    for offset, width in ((0, 13), (13, 11)):
        brush.ribbon(
            f"M {start_x} {start_y} C {start_x - 18} {start_y + 14 + offset} {start_x - 22} {start_y + 40} {start_x - 42 + offset} {start_y + 70 + offset * 0.6}",
            TURQUOISE, width, tail)


def draw_nomad_front(brush, pose):
    draw_scarf_tail(brush, pose, 98, 120)
    draw_quiver(brush, pose.body, NOMAD_LEATHER, GOLD, TURQUOISE, True)
    draw_legs(brush, pose, SAND, NOMAD_LEATHER, NOMAD_CLOTH, 16)
    draw_arm(brush, pose, -1, SAND, NOMAD_SKIN, NOMAD_LEATHER, width=15, center_x=129)
    draw_arm(brush, pose, 1, SAND, NOMAD_SKIN, NOMAD_LEATHER, width=15, center_x=129)
    skirt = pose.cape(180, 232, 0.9)

    def skirt_trim():
        brush.line("M 82 224 Q 130 238 178 224", TURQUOISE, 9, skirt)
        for diamond_x in (92, 112, 150, 168):
            brush.flat(f"M {diamond_x} 204 L {diamond_x + 5} 211 L {diamond_x} 218 L {diamond_x - 5} 211 Z", NOMAD_LEATHER, skirt)
        brush.flat("M 126 180 L 138 180 L 148 240 L 118 240 Z", darker(SAND, 0.4), skirt)

    brush.volume("M 98 178 L 160 178 C 168 194 174 210 176 226 Q 130 240 84 226 C 86 210 92 194 98 178 Z", SAND, skirt, details=skirt_trim)
    brush.volume(TORSO, SAND, pose.body)
    brush.volume("M 98 126 L 120 120 L 124 186 L 98 184 Z", NOMAD_CLOTH, pose.body, 4)
    brush.volume("M 162 126 L 146 120 L 144 186 L 161 184 Z", NOMAD_CLOTH, pose.body, 4)
    draw_bandolier(brush, pose.body, NOMAD_LEATHER)
    draw_belt(brush, pose.body, TURQUOISE, GOLD, 174, 34, 129)
    draw_nomad_head(brush, pose.body)


def draw_nomad_head(brush, warp):
    brush.volume("M 98 62 L 172 62 C 174 96 158 118 136 120 C 112 118 98 96 98 62 Z", NOMAD_SKIN, warp)
    draw_eyes(brush, warp, rgb("3fae9c"), brow=rgb("2a1a14"), brow_tilt=2, center_y=80)
    brush.volume(
        "M 92 90 C 106 98 122 96 138 92 C 154 96 166 96 176 88 C 180 106 172 124 156 134 C 164 140 160 148 146 150 "
        "C 122 154 100 146 90 132 C 86 118 88 102 92 90 Z", TURQUOISE, warp)
    brush.line("M 98 104 Q 132 112 170 102 M 96 120 Q 128 130 160 122 M 102 134 Q 126 142 148 136", darker(TURQUOISE, 0.4), 3.4, warp)
    brush.volume(
        "M 86 72 C 78 40 100 14 134 14 C 170 14 188 42 180 72 C 164 60 150 62 134 64 C 116 62 102 62 86 72 Z", SAND, warp)
    brush.line("M 92 58 C 110 38 134 32 162 22 M 88 44 C 106 28 124 20 144 16 M 112 62 C 134 54 158 46 178 48", darker(SAND, 0.32), 3.6, warp)
    brush.volume("M 86 72 C 104 56 164 54 181 70 C 178 78 174 76 168 73 C 146 66 118 66 98 76 C 92 78 88 78 86 72 Z", NOMAD_CLOTH, warp, 4)
    brush.volume("M 138 34 C 134 18 142 8 152 2 C 154 14 152 26 146 38 Z", TURQUOISE, warp, 3.8)
    brush.volume(ellipse_path(140, 46, 9, 10), GOLD, warp, 3.4, gloss=0.4)
    brush.volume(ellipse_path(140, 46, 5, 6), rgb("e2483d"), warp, 2.4, gloss=0.6)


def draw_nomad_back(brush, pose):
    draw_legs(brush, pose, SAND, NOMAD_LEATHER, NOMAD_CLOTH, 16)
    draw_arm(brush, pose, -1, SAND, NOMAD_SKIN, NOMAD_LEATHER, width=15)
    draw_arm(brush, pose, 1, SAND, NOMAD_SKIN, NOMAD_LEATHER, width=15)
    robe = pose.cape(150, 236, 1)

    def robe_trim():
        brush.line("M 78 222 Q 128 238 178 222", TURQUOISE, 9, robe)
        for diamond_x in (92, 110, 128, 146, 164):
            brush.flat(f"M {diamond_x} 200 L {diamond_x + 5} 207 L {diamond_x} 214 L {diamond_x - 5} 207 Z", NOMAD_LEATHER, robe)

    brush.volume("M 92 124 L 164 124 C 166 160 174 200 178 224 Q 128 242 78 224 C 82 200 90 160 92 124 Z", NOMAD_CLOTH, robe, details=robe_trim)
    draw_belt(brush, pose.body, TURQUOISE, None, 174, 38)
    draw_bandolier(brush, pose.body, NOMAD_LEATHER, True)
    brush.volume("M 88 112 C 100 104 156 104 168 112 C 178 126 170 142 154 144 C 138 150 116 150 100 144 C 84 140 80 126 88 112 Z", TURQUOISE, pose.body)
    brush.line("M 90 124 Q 128 138 166 124 M 100 138 Q 128 146 156 136", darker(TURQUOISE, 0.4), 3.4, pose.body)
    draw_scarf_tail(brush, pose, 106, 132)
    brush.volume("M 82 78 C 74 38 98 14 128 14 C 158 14 182 38 174 78 C 172 104 154 118 128 118 C 102 118 84 104 82 78 Z", SAND, pose.body)
    brush.line(
        "M 86 62 C 106 40 132 30 158 26 M 84 86 C 108 62 144 46 172 50 M 94 104 C 116 82 150 66 176 72 M 116 116 C 136 100 158 90 172 92",
        darker(SAND, 0.32), 3.8, pose.body)
    draw_quiver(brush, chain(shift(8, 28), pose.body), NOMAD_LEATHER, GOLD, TURQUOISE, False)
