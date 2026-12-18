import math
from pathlib import Path

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
OUTPUT_DIRECTORY = PROJECT_DIRECTORY / "assets" / "buffs"

SIZE = 64
OUTLINE = "#120e16"
LIGHT = "#f4eee0"
MID = "#c9c0ae"
SHADE = "#8d8577"
ACCENT = "#ffd27a"


def polygon(points, fill, width=3):
    coordinates = " ".join(f"{x:.1f},{y:.1f}" for x, y in points)
    return f'<polygon points="{coordinates}" fill="{fill}" stroke="{OUTLINE}" stroke-width="{width}" stroke-linejoin="round"/>'


def line(start, end, color, width):
    return (
        f'<line x1="{start[0]:.1f}" y1="{start[1]:.1f}" x2="{end[0]:.1f}" y2="{end[1]:.1f}" '
        f'stroke="{color}" stroke-width="{width}" stroke-linecap="round"/>'
    )


def circle(center, radius, fill, stroke=OUTLINE, width=3):
    stroke_text = f' stroke="{stroke}" stroke-width="{width}"' if stroke else ""
    return f'<circle cx="{center[0]:.1f}" cy="{center[1]:.1f}" r="{radius:.1f}" fill="{fill}"{stroke_text}/>'


def sword():
    blade = [(46, 10), (54, 10), (54, 18), (26, 46), (18, 38)]
    return [
        polygon(blade, LIGHT),
        line((44, 14), (24, 34), MID, 3),
        polygon([(14, 34), (20, 28), (36, 44), (30, 50)], ACCENT),
        polygon([(12, 46), (18, 40), (24, 46), (18, 52)], SHADE),
        polygon([(8, 52), (12, 48), (16, 52), (12, 56)], ACCENT),
    ]


def boot():
    shape = [(22, 10), (38, 10), (38, 34), (52, 40), (54, 50), (18, 50), (18, 30)]
    return [
        line((4, 22), (14, 22), MID, 3),
        line((2, 32), (12, 32), MID, 3),
        line((6, 42), (14, 42), MID, 3),
        polygon(shape, LIGHT),
        polygon([(18, 46), (54, 46), (54, 54), (18, 54)], SHADE),
        line((24, 18), (36, 18), SHADE, 3),
        polygon([(38, 14), (46, 8), (48, 18), (40, 22)], ACCENT, 2),
    ]


def chevrons():
    shapes = []
    for offset in (0, 16):
        shapes.append(polygon(
            [(10 + offset, 12), (22 + offset, 12), (40 + offset, 32), (22 + offset, 52), (10 + offset, 52), (28 + offset, 32)],
            LIGHT if offset else MID))
    shapes.append(polygon([(36, 6), (30, 26), (38, 26), (32, 44), (46, 20), (38, 20), (44, 6)], ACCENT, 2))
    return shapes


def crosshair():
    return [
        circle((32, 32), 20, "none", LIGHT, 5),
        circle((32, 32), 20, "none", OUTLINE, 1.5),
        line((32, 4), (32, 20), LIGHT, 5),
        line((32, 44), (32, 60), LIGHT, 5),
        line((4, 32), (20, 32), LIGHT, 5),
        line((44, 32), (60, 32), LIGHT, 5),
        circle((32, 32), 6, ACCENT),
    ]


ICONS = {
    "damage": sword,
    "move_speed": boot,
    "class_speed": chevrons,
    "critical_chance": crosshair,
}


def render(draw_glyph):
    glyph = "\n  ".join(draw_glyph())
    return f"""<svg xmlns="http://www.w3.org/2000/svg" width="{SIZE}" height="{SIZE}" viewBox="0 0 {SIZE} {SIZE}">
  {glyph}
</svg>
"""


def main():
    OUTPUT_DIRECTORY.mkdir(parents=True, exist_ok=True)
    for name, draw_glyph in ICONS.items():
        (OUTPUT_DIRECTORY / f"{name}.svg").write_text(render(draw_glyph), encoding="utf-8")
        print(f"arte {name}.svg")


if __name__ == "__main__":
    main()
