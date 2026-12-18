import math
import re
from pathlib import Path

PROJECT_DIRECTORY = Path(__file__).resolve().parents[2]
OUTPUT_DIRECTORY = PROJECT_DIRECTORY / "assets" / "paragon"

SIZE = 128
OUTLINE = "#120e16"

MECHANIC_COLORS = {
    "strongbox": (255, 194, 74),
    "altar": (127, 216, 255),
    "mini_boss": (255, 138, 74),
    "treasure": (255, 216, 74),
}
ORIGIN_COLOR = (214, 194, 255)


def mix(color, other, amount):
    return tuple(int(channel + (other_channel - channel) * amount) for channel, other_channel in zip(color, other))


def to_hex(color):
    return "#{:02x}{:02x}{:02x}".format(*color)


def polygon(points, fill, width=3):
    coordinates = " ".join(f"{x:.1f},{y:.1f}" for x, y in points)
    return f'<polygon points="{coordinates}" fill="{fill}" stroke="{OUTLINE}" stroke-width="{width}" stroke-linejoin="round"/>'


def ellipse(left, top, right, bottom, fill, width=3):
    stroke = f' stroke="{OUTLINE}" stroke-width="{width}"' if width else ""
    return (
        f'<ellipse cx="{(left + right) / 2:.1f}" cy="{(top + bottom) / 2:.1f}" '
        f'rx="{(right - left) / 2:.1f}" ry="{(bottom - top) / 2:.1f}" fill="{fill}"{stroke}/>'
    )


def star(color):
    points = []
    for index in range(8):
        radius = 40 if index % 2 == 0 else 13
        angle = math.pi / 4 * index - math.pi / 2
        points.append((64 + math.cos(angle) * radius, 64 + math.sin(angle) * radius))
    return [polygon(points, to_hex(mix(color, (255, 255, 255), 0.35))), ellipse(56, 56, 72, 72, "#ffffff", 0)]


def gem(color):
    return [
        polygon([(38, 50), (50, 34), (78, 34), (90, 50), (64, 96)], to_hex(mix(color, (0, 0, 0), 0.25))),
        polygon([(38, 50), (90, 50), (64, 96)], to_hex(mix(color, (255, 255, 255), 0.45))),
        polygon([(50, 34), (64, 50), (78, 34)], "#ffffff"),
    ]


def flame(color):
    outer = [(64, 22), (84, 52), (90, 74), (80, 96), (64, 102), (48, 96), (38, 74), (46, 56), (56, 66), (58, 44)]
    inner = [(64, 56), (76, 76), (72, 92), (64, 96), (56, 92), (52, 78)]
    return [
        polygon(outer, to_hex(mix(color, (255, 80, 40), 0.35))),
        polygon(inner, to_hex(mix(color, (255, 255, 220), 0.6))),
    ]


def coins(color):
    gold = mix(color, (255, 220, 90), 0.5)
    shapes = [ellipse(34, top + 18, 94, top + 40, to_hex(gold)) for top in (56, 44, 32)]
    shapes.append(ellipse(34, 22, 94, 44, to_hex(gold)))
    shapes.append(ellipse(48, 27, 80, 39, to_hex(mix(gold, (255, 255, 255), 0.5)), 0))
    return shapes


def chest(color):
    return [
        polygon([(30, 46), (98, 46), (98, 96), (30, 96)], "#464252"),
        polygon([(30, 46), (40, 30), (88, 30), (98, 46)], "#605c6c"),
        polygon([(30, 58), (98, 58), (98, 64), (30, 64)], "#705e48"),
        polygon([(54, 56), (74, 56), (74, 80), (54, 80)], to_hex(mix(color, (255, 255, 255), 0.2))),
    ]


def altar(color):
    return [
        polygon([(34, 86), (94, 86), (94, 100), (34, 100)], "#6e6c7e"),
        polygon([(46, 50), (82, 50), (78, 86), (50, 86)], "#6e6c7e"),
        polygon([(38, 42), (90, 42), (90, 52), (38, 52)], "#6e6c7e"),
        ellipse(50, 16, 78, 40, to_hex(mix(color, (255, 255, 255), 0.4))),
    ]


def crown(color):
    shapes = [polygon([(28, 90), (32, 44), (48, 66), (64, 34), (80, 66), (96, 44), (100, 90)],
                      to_hex(mix(color, (255, 214, 90), 0.4)))]
    shapes += [ellipse(x - 6, 74, x + 6, 86, "#d63846", 2) for x in (40, 64, 88)]
    return shapes


def sack(color):
    body = [(52, 30), (76, 30), (70, 42), (90, 58), (98, 84), (86, 100), (42, 100), (30, 84), (38, 58), (58, 42)]
    return [
        polygon(body, "#987046"),
        polygon([(52, 40), (76, 40), (76, 46), (52, 46)], "#5a4028"),
        ellipse(52, 62, 76, 86, to_hex(mix(color, (255, 230, 120), 0.4))),
    ]


def eye(color):
    light = to_hex(mix(color, (255, 255, 255), 0.3))
    shapes = []
    for index in range(12):
        angle = math.tau * index / 12
        inner = (64 + math.cos(angle) * 30, 64 + math.sin(angle) * 30)
        outer = (64 + math.cos(angle) * 46, 64 + math.sin(angle) * 46)
        shapes.append(
            f'<line x1="{inner[0]:.1f}" y1="{inner[1]:.1f}" x2="{outer[0]:.1f}" y2="{outer[1]:.1f}" '
            f'stroke="{light}" stroke-width="5" stroke-linecap="round"/>'
        )
    shapes.append(ellipse(38, 38, 90, 90, light))
    shapes.append(ellipse(54, 54, 74, 74, OUTLINE, 0))
    return shapes


EFFECT_GLYPHS = {
    "presence": star,
    "rarity": gem,
    "intensity": flame,
    "reward": coins,
}

KEYSTONE_GLYPHS = {
    "strongbox": chest,
    "altar": altar,
    "mini_boss": crown,
    "treasure": sack,
}


def render(color, draw_glyph):
    center_color = to_hex(mix(color, (0, 0, 0), 0.62))
    edge_color = to_hex(mix(color, (0, 0, 0), 0.82))
    glyph = "\n    ".join(draw_glyph(color))
    shadow = re.sub(r'(fill|stroke)="#[0-9a-f]{6}"', r'\1="#000000"', glyph)
    return f"""<svg xmlns="http://www.w3.org/2000/svg" width="{SIZE}" height="{SIZE}" viewBox="0 0 {SIZE} {SIZE}">
  <defs>
    <radialGradient id="background" cx="50%" cy="50%" r="50%">
      <stop offset="0%" stop-color="{center_color}"/>
      <stop offset="100%" stop-color="{edge_color}"/>
    </radialGradient>
  </defs>
  <circle cx="64" cy="64" r="64" fill="url(#background)"/>
  <g transform="translate(0 3)" opacity="0.45">
    {shadow}
  </g>
  <g>
    {glyph}
  </g>
</svg>
"""


def save(name, content):
    (OUTPUT_DIRECTORY / f"{name}.svg").write_text(content, encoding="utf-8")


def main():
    OUTPUT_DIRECTORY.mkdir(parents=True, exist_ok=True)
    save("origin", render(ORIGIN_COLOR, eye))
    for mechanic, color in MECHANIC_COLORS.items():
        for effect, draw_glyph in EFFECT_GLYPHS.items():
            save(f"{mechanic}_{effect}", render(color, draw_glyph))
        save(f"{mechanic}_keystone", render(color, KEYSTONE_GLYPHS[mechanic]))


if __name__ == "__main__":
    main()
