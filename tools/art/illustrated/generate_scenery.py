import sys
from pathlib import Path

import numpy as np
from PIL import Image

import nature
import ruins
from pen import Pen, Ramp, mix, ramp, rgb, sample_ramp

PROJECT_DIRECTORY = Path(__file__).resolve().parents[3]
REFERENCES_DIRECTORY = Path(__file__).resolve().parent / "color_references"
OUTPUT_DIRECTORY = PROJECT_DIRECTORY / "assets" / "pixel_crawler"
CROWN = (0, 0, 1, 0.68)
TRUNK = (0.3, 0.78, 0.7, 0.95)
SNOW_CAP = Ramp(rgb("a9bfde"), rgb("e4eefa"), rgb("ffffff"))
FLOWER_COLORS = {"flower_white": "f4f2ea", "flower_blue": "58b4f0", "flower_yellow": "ffc23c"}


def vivid(tones, amount=0.12):
    def boost(color):
        gray = sum(color) / 3
        return tuple(max(0, min(1, channel + (channel - gray) * amount)) for channel in color)
    return Ramp(mix(boost(tones.dark), (0.05, 0.05, 0.15), 0.12), boost(tones.base), boost(tones.light))


def draw_oak(pen, pixels, name):
    nature.oak(pen, vivid(sample_ramp(pixels, CROWN)), vivid(sample_ramp(pixels, TRUNK)))


def draw_dead_tree(pen, pixels, name):
    nature.dead_tree(pen, vivid(sample_ramp(pixels)))


def draw_pine(pen, pixels, name):
    bark = vivid(sample_ramp(pixels, (0.35, 0.88, 0.65, 0.97)))
    is_snowy = name.startswith("frost/")
    leaves = vivid(sample_ramp(pixels, (0, 0.1, 1, 0.85), (24, 50, 76) if is_snowy else (26, 58, 90)))
    nature.pine(pen, leaves, bark, is_snowy)


def draw_bush(pen, pixels, name):
    nature.bush(pen, vivid(sample_ramp(pixels, (0, 0, 1, 0.86))))


def draw_rock(pen, pixels, name):
    tones = vivid(sample_ramp(pixels, (0, 0, 1, 0.86), (22, 55, 88)))
    moss = ramp("6a8a3e") if "mossy" in name else None
    nature.rock(pen, tones, SNOW_CAP if name.startswith("frost/") else moss)


def draw_crystal(pen, pixels, name):
    nature.crystal(pen, vivid(sample_ramp(pixels), 0.3))


def draw_shard(pen, pixels, name):
    nature.prism(pen, 3, 7.2, 6.2, 3, 0.12, vivid(sample_ramp(pixels), 0.3))


def draw_pebbles(pen, pixels, name):
    nature.pebbles(pen, vivid(sample_ramp(pixels)), 2 if pen.width < 9 else 3)


def draw_fern(pen, pixels, name):
    nature.fern(pen, vivid(sample_ramp(pixels)))


def draw_reeds(pen, pixels, name):
    nature.reeds(pen, vivid(sample_ramp(pixels), 0.3))


def draw_flower(pen, pixels, name):
    key = name.split("/")[-1]
    heart = ramp("e0762c") if key == "flower_yellow" else ramp("ffd23c")
    nature.flower(pen, ramp(FLOWER_COLORS[key], 0.8), heart)


def with_tones(draw, *options):
    def paint(pen, pixels, name):
        draw(pen, vivid(sample_ramp(pixels)), *options)
    return paint


def plain(draw):
    return lambda pen, pixels, name: draw(pen)


DRAWINGS = (
    (("oak", "tree_large", "tree_swamp_large"), draw_oak),
    (("dead_fern", "fern"), draw_fern),
    (("dead", "tree"), draw_dead_tree),
    (("pine",), draw_pine),
    (("bush",), draw_bush),
    (("rock", "boulder"), draw_rock),
    (("crystal",), draw_crystal),
    (("shard",), draw_shard),
    (("pebbles", "rubble"), draw_pebbles),
    (("reeds",), draw_reeds),
    (("flower",), draw_flower),
    (("clover",), with_tones(nature.sprout, 3)),
    (("sprout",), with_tones(nature.sprout, 2)),
    (("leaves",), with_tones(nature.leafy_plant)),
    (("mushroom",), with_tones(nature.mushroom)),
    (("snow_tuft",), plain(nature.snow_tuft)),
    (("shells",), plain(nature.shell)),
    (("log", "driftwood"), with_tones(nature.log)),
    (("stump",), with_tones(nature.stump)),
    (("sticks",), with_tones(nature.sticks)),
    (("firepit",), lambda pen, pixels, name: nature.firepit(pen, ramp("77707a"))),
    (("embers",), plain(nature.embers)),
    (("skull",), with_tones(nature.skull)),
    (("sword_stand",), with_tones(ruins.sword_stand)),
    (("weapon_rack",), with_tones(ruins.axe_stand)),
    (("spear_rack",), with_tones(ruins.spear_stand)),
    (("tomb",), with_tones(ruins.tomb)),
    (("stone_slab",), with_tones(ruins.stone_slab)),
)


def find_drawing(name):
    for prefixes, draw in DRAWINGS:
        if name.startswith(prefixes):
            return draw
    return None


def main():
    requested = sys.argv[1:]
    for folder in ("trees", "bushes", "rocks", "details", "crypt", "ember", "frost", "tide", "cinder", "umbral"):
        for original_path in sorted((REFERENCES_DIRECTORY / folder).glob("*.png")):
            name = f"{folder}/{original_path.stem}"
            draw = find_drawing(original_path.stem)
            if draw is None or (requested and not any(part in name for part in requested)):
                continue
            pixels = np.array(Image.open(original_path).convert("RGBA"))
            pen = Pen(pixels.shape[1], pixels.shape[0], name)
            draw(pen, pixels, name)
            pen.to_image().save(OUTPUT_DIRECTORY / f"{name}.png", optimize=True)


if __name__ == "__main__":
    main()
