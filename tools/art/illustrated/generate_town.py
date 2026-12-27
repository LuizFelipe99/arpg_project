from pathlib import Path

import numpy as np
from PIL import Image

import town
from pen import Pen, Ramp, ramp, rgb

PROJECT_DIRECTORY = Path(__file__).resolve().parents[3]
PROPS_DIRECTORY = PROJECT_DIRECTORY / "assets" / "pixel_crawler"
SPRITES_DIRECTORY = PROJECT_DIRECTORY / "assets" / "sprites"
FRAME_COUNT = 4

PLASTER = Ramp(rgb("c4ab8c"), rgb("efe0c4"), rgb("fff8e8"))
SOOTY_PLASTER = Ramp(rgb("8f7d70"), rgb("c4b2a0"), rgb("e2d6c8"))
NIGHT_PLASTER = Ramp(rgb("6a5c8c"), rgb("9a8cbe"), rgb("c8bee4"))
OAK = ramp("8a5230")
DARK_OAK = ramp("5c3a2c")
NIGHT_OAK = ramp("4a3666")
SKY_GLASS = Ramp(rgb("4a90b8"), rgb("8ad0ea"), rgb("d8f6ff"))
WARM_GLASS = Ramp(rgb("e88a2c"), rgb("ffc850"), rgb("fff2b8"))
VIOLET_GLASS = Ramp(rgb("b060f0"), rgb("e4a8ff"), rgb("fbeaff"))
ROSE = rgb("f06a78")

HOUSES = {
    "town/house_red": (ramp("b8483e"), PLASTER, OAK, SKY_GLASS, True, False, ROSE),
    "town/house_slate": (ramp("52809e"), PLASTER, OAK, SKY_GLASS, False, False, rgb("ffd25a")),
    "tide/house_blue_roof": (ramp("3f6c92"), PLASTER, OAK, SKY_GLASS, True, False, rgb("ffffff")),
    "tide/house_slate_roof": (ramp("5a626e"), PLASTER, OAK, SKY_GLASS, False, False, ROSE),
    "frost/house_snow": (ramp("5f7fa8"), PLASTER, OAK, WARM_GLASS, True, True, None),
    "frost/house_slate_snow": (ramp("6d7890"), PLASTER, OAK, WARM_GLASS, False, True, None),
    "cinder/house_ember_roof": (ramp("8e3c34"), SOOTY_PLASTER, DARK_OAK, WARM_GLASS, True, False, None),
    "cinder/house_soot_roof": (ramp("5a4c4a"), SOOTY_PLASTER, DARK_OAK, WARM_GLASS, False, False, None),
    "umbral/house_violet_roof": (ramp("7440b8"), NIGHT_PLASTER, NIGHT_OAK, VIOLET_GLASS, True, False, None),
    "umbral/house_night_roof": (ramp("3c2c62"), NIGHT_PLASTER, NIGHT_OAK, VIOLET_GLASS, False, False, None),
}
STANDS = {"town/merchant": town.merchant, "town/hunter": town.hunter, "town/market": town.market}
WORKBENCHES = ("town", "tide", "frost", "cinder")
SPRITES = {
    "fountain": ((40, 32), town.fountain),
    "waypoint_active": ((34, 22), lambda pen: town.waypoint(pen, True)),
    "waypoint_dormant": ((34, 22), lambda pen: town.waypoint(pen, False)),
    "stash": ((28, 24), town.stash),
    "training_dummy": ((18, 25), town.training_dummy),
    "torch": ((16, 16), town.torch),
    "cave": ((48, 40), town.cave),
    "lava_pool": ((64, 34), town.lava_pool),
    "gate_temple": ((48, 40), lambda pen: town.gate(pen, ramp("4f9088"), Ramp(rgb("2aa898"), rgb("6ae8d0"), rgb("d8fff4")))),
    "gate_citadel": ((48, 40), lambda pen: town.gate(pen, ramp("6c8ec8"), Ramp(rgb("4a90e8"), rgb("9cd4ff"), rgb("f0faff")))),
    "gate_eclipse": ((48, 40), lambda pen: town.gate(pen, ramp("5a4488"), Ramp(rgb("8a3ce8"), rgb("c88aff"), rgb("f6e4ff")))),
}


def save(pen, path):
    pen.to_image().save(path, optimize=True)


def main():
    for name, options in HOUSES.items():
        pen = Pen(96, 139 if options[4] else 135, name)
        town.house(pen, *options)
        save(pen, PROPS_DIRECTORY / f"{name}.png")
    for name, draw in STANDS.items():
        frames = []
        for frame in range(FRAME_COUNT):
            pen = Pen(84, 62, name)
            draw(pen, frame)
            frames.append(np.array(pen.to_image()))
        Image.fromarray(np.hstack(frames)).save(PROPS_DIRECTORY / f"{name}.png", optimize=True)
    for folder in WORKBENCHES:
        pen = Pen(73, 55, "workbench")
        town.workbench(pen)
        save(pen, PROPS_DIRECTORY / folder / "workbench.png")
    for name, (size, draw) in SPRITES.items():
        pen = Pen(*size, name)
        draw(pen)
        save(pen, SPRITES_DIRECTORY / f"{name}.png")


if __name__ == "__main__":
    main()
