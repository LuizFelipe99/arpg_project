from dataclasses import dataclass

from brush import rgb


@dataclass(frozen=True)
class Build:
    shoulder: float
    waist: float
    hem: float
    hip: float
    shoulder_width: float
    waist_width: float
    hem_width: float
    leg: float
    leg_radius: float
    reach: float
    lift: float


@dataclass(frozen=True)
class Skin:
    id: str
    outfit: str
    build: Build
    coat: tuple
    trim: tuple
    cape: tuple | None
    trousers: tuple
    boots: tuple
    sleeve: tuple
    forearm: tuple
    hand: tuple
    accent: tuple
    hair: tuple | None = None
    eyes: tuple | None = None
    beard: tuple | None = None
    head_height: float = 0


STOCKY = Build(134, 178, 206, 200, 37, 37, 41, 24, 11, 27, 17)
ROBED = Build(130, 178, 220, 198, 29, 32, 44, 24, 10, 26, 16)
LIGHT = Build(125, 166, 196, 190, 27, 23, 31, 28, 9.5, 31, 20)
SCOUT = Build(125, 168, 196, 190, 28, 26, 31, 28, 10, 31, 20)

SKINS = [
    Skin("archmage", "wizard", ROBED, rgb("b32a28"), rgb("e9ae3f"), rgb("a02224"), rgb("35397c"), rgb("6b3c1c"),
         rgb("b32a28"), rgb("b32a28"), rgb("f2b98d"), rgb("3a4190"), head_height=110),
    Skin("viking_raider", "viking", STOCKY, rgb("48608c"), rgb("c99a5b"), rgb("c0342f"), rgb("5a3a22"), rgb("7a4826"),
         rgb("8a684e"), rgb("f0b487"), rgb("f0b487"), rgb("e3a63a"), head_height=102, beard=rgb("dd8a26")),
    Skin("viking_frost", "viking", STOCKY, rgb("23708c"), rgb("e6f2fb"), rgb("2f86bf"), rgb("56616f"), rgb("7a4826"),
         rgb("cfdbe8"), rgb("f0b487"), rgb("f0b487"), rgb("e3a63a"), head_height=102, beard=rgb("bcc3dc")),
    Skin("duelist_blade", "duelist", LIGHT, rgb("5b473a"), rgb("f0e9da"), rgb("4c7a2c"), rgb("3f322b"), rgb("3a2c26"),
         rgb("f0e9da"), rgb("f0e9da"), rgb("4a362b"), rgb("c4ccd8"), rgb("ecc34f"), rgb("3f73c4"), head_height=70),
    Skin("duelist_shadow", "duelist", LIGHT, rgb("33425c"), rgb("eef1f6"), rgb("2f5a8a"), rgb("2a3346"), rgb("232b3d"),
         rgb("eef1f6"), rgb("eef1f6"), rgb("2b3650"), rgb("c4ccd8"), rgb("e2e7f0"), rgb("58a8dc"), head_height=70),
    Skin("ranger", "ranger", SCOUT, rgb("6e5038"), rgb("d3b578"), None, rgb("5d4a38"), rgb("3f2f28"),
         rgb("7d5c40"), rgb("5a3f2c"), rgb("59402f"), rgb("9a4632"), head_height=70),
]
