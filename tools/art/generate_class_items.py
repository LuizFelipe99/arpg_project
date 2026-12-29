import colorsys
from pathlib import Path

from PIL import Image

ITEM_DIRECTORY = Path(__file__).resolve().parents[2] / "assets" / "items"
OUTLINE_LIGHTNESS = 0.14
GEM_SATURATION = 0.45

IRON = ((26, 24, 32), (74, 72, 88), (134, 132, 150), (214, 214, 226))
CRIMSON = ((44, 10, 16), (122, 24, 32), (188, 52, 48), (240, 150, 118))
GOLD = ((58, 34, 10), (150, 96, 26), (222, 164, 58), (255, 232, 158))
VIOLET = ((28, 18, 58), (74, 52, 140), (128, 100, 206), (212, 196, 255))
SILVER = ((34, 38, 58), (104, 114, 150), (172, 184, 214), (240, 246, 255))
CYAN = ((8, 48, 74), (24, 128, 176), (74, 204, 236), (208, 250, 255))
FOREST = ((14, 32, 20), (40, 84, 48), (86, 140, 74), (184, 214, 142))
LEATHER = ((38, 22, 14), (104, 64, 36), (164, 110, 62), (230, 186, 128))
AMBER = ((64, 32, 6), (184, 104, 16), (248, 176, 44), (255, 240, 170))

PLAIN_METAL_SOURCES = {"helmet_heavy", "amulet", "amulet_amber", "amulet_wolf"}

RECIPES = {
    "berserker_helmet": ("helmet_heavy", IRON, CRIMSON),
    "jarl_breastplate": ("armor_heavy", CRIMSON, GOLD),
    "war_greaves": ("pants_heavy", IRON, CRIMSON),
    "marching_boots": ("boots_heavy", CRIMSON, GOLD),
    "battle_belt": ("belt_iron", CRIMSON, GOLD),
    "bear_tooth": ("amulet_wolf", IRON, CRIMSON),
    "blood_ring": ("ring_ruby", IRON, CRIMSON),
    "oath_shield": ("shield_heavy", CRIMSON, GOLD),
    "arcane_hood": ("helmet_light", VIOLET, CYAN),
    "star_mantle": ("armor_light", VIOLET, CYAN),
    "ritual_pants": ("pants_light", VIOLET, CYAN),
    "ether_boots": ("boots_light", VIOLET, CYAN),
    "rune_belt": ("belt_cloth", CYAN, VIOLET),
    "arcane_eye": ("amulet", VIOLET, CYAN),
    "conjurer_ring": ("ring_sapphire", VIOLET, CYAN),
    "arcane_aegis": ("shield_light", VIOLET, CYAN),
    "hunter_helmet": ("helmet", FOREST, AMBER),
    "ranger_jerkin": ("armor", FOREST, AMBER),
    "scout_pants": ("pants", LEATHER, FOREST),
    "silent_boots": ("boots", FOREST, AMBER),
    "quiver_belt": ("belt_leather", FOREST, AMBER),
    "falcon_eye": ("amulet_amber", FOREST, AMBER),
    "aim_ring": ("ring", FOREST, AMBER),
}


def pick_color(ramp, lightness):
    position = min(max(lightness, 0.0), 1.0) * (len(ramp) - 1)
    index = min(int(position), len(ramp) - 2)
    blend = position - index
    return tuple(round(start + (end - start) * blend) for start, end in zip(ramp[index], ramp[index + 1]))


def is_accent(hue, saturation, main_hue):
    if main_hue is None:
        return saturation > GEM_SATURATION
    distance = abs(hue - main_hue)
    return saturation > GEM_SATURATION and min(distance, 1 - distance) > 0.09


def find_main_hue(pixels):
    weights = [0.0] * 24
    for red, green, blue, alpha in pixels:
        hue, _, saturation = colorsys.rgb_to_hls(red / 255, green / 255, blue / 255)
        weights[int(hue * 24) % 24] += alpha * min(saturation, 0.4)
    return (weights.index(max(weights)) + 0.5) / 24


def recolor(source_name, body_ramp, accent_ramp):
    image = Image.open(ITEM_DIRECTORY / f"{source_name}.png").convert("RGBA")
    pixels = list(image.getdata())
    main_hue = find_main_hue(pixels) if source_name not in PLAIN_METAL_SOURCES else None
    recolored = []
    for red, green, blue, alpha in pixels:
        hue, lightness, saturation = colorsys.rgb_to_hls(red / 255, green / 255, blue / 255)
        if alpha == 0 or lightness < OUTLINE_LIGHTNESS:
            recolored.append((red, green, blue, alpha))
            continue
        ramp = accent_ramp if is_accent(hue, saturation, main_hue) else body_ramp
        recolored.append((*pick_color(ramp, (lightness - 0.08) / 0.84), alpha))
    image.putdata(recolored)
    return image


def main():
    for name, recipe in RECIPES.items():
        recolor(*recipe).save(ITEM_DIRECTORY / f"{name}.png")


if __name__ == "__main__":
    main()
