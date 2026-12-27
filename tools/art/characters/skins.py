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
    head: str = ""
    flesh: tuple | None = None
    mantle: str = ""
    pads: str = ""
    pattern: str = ""
    emblem: str = ""
    cape_emblem: str = ""


STOCKY = Build(134, 178, 206, 200, 37, 37, 41, 24, 11, 27, 17)
ROBED = Build(130, 178, 220, 198, 29, 32, 44, 24, 10, 26, 16)
LIGHT = Build(125, 166, 196, 190, 27, 23, 31, 28, 9.5, 31, 20)
SCOUT = Build(125, 168, 196, 190, 28, 26, 31, 28, 10, 31, 20)
PLATED = Build(130, 176, 204, 197, 33, 32, 38, 25, 11.5, 27, 17)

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
    Skin("mage_astronomer", "wizard", ROBED, rgb("27336f"), rgb("e8b13f"), rgb("27336f"), rgb("2a2540"), rgb("4a3154"),
         rgb("27336f"), rgb("27336f"), rgb("a8693f"), rgb("4a58b0"), rgb("eceef8"), rgb("5a6cf0"), head_height=78,
         head="astronomer", flesh=rgb("a8693f"), mantle="collar", emblem="stars", cape_emblem="stars"),
    Skin("mage_druid", "wizard", ROBED, rgb("4c7a35"), rgb("a7c95c"), rgb("7a5130"), rgb("5b3f28"), rgb("4a2f1c"),
         rgb("4c7a35"), rgb("4c7a35"), rgb("eebb8b"), rgb("e8b13f"), None, rgb("5d9a3a"), rgb("8b5a30"), 80,
         head="druid", flesh=rgb("eebb8b"), mantle="leaves", cape_emblem="branch"),
    Skin("mage_void", "wizard", ROBED, rgb("4a2a78"), rgb("c56bff"), rgb("38215c"), rgb("241538"), rgb("1a1226"),
         rgb("4a2a78"), rgb("4a2a78"), rgb("8f86a8"), rgb("241538"), head_height=78,
         head="void", mantle="crystals", emblem="gem", cape_emblem="rune"),
    Skin("warrior_sun", "plate", PLATED, rgb("f3ead6"), rgb("e8b13f"), rgb("c4432e"), rgb("98a4b8"), rgb("b9c4d4"),
         rgb("b9c4d4"), rgb("b9c4d4"), rgb("a3afc2"), rgb("e8b13f"), rgb("b9c4d4"), rgb("3a5fae"), head_height=78,
         head="paladin", pads="steel", emblem="sun", cape_emblem="sun"),
    Skin("warrior_ronin", "plate", PLATED, rgb("a82430"), rgb("e6cf9a"), None, rgb("2f3350"), rgb("38333f"),
         rgb("a82430"), rgb("a82430"), rgb("4a4456"), rgb("efe4c8"), rgb("38333f"), rgb("6b3a22"), head_height=78,
         head="ronin", flesh=rgb("e9b98d"), pads="lacquer", pattern="lacquer"),
    Skin("warrior_dragon", "plate", PLATED, rgb("4a4150"), rgb("5a4d58"), rgb("6d1f24"), rgb("2a2530"), rgb("3b3440"),
         rgb("3b3440"), rgb("3b3440"), rgb("5a4d58"), rgb("ff8a2b"), rgb("3b3440"), head_height=78,
         head="dragon", pads="ember", pattern="scales", emblem="gem"),
    Skin("archer_elf", "ranger", SCOUT, rgb("2f8a72"), rgb("e8b13f"), rgb("1f5a58"), rgb("e8d9b8"), rgb("7a4c2c"),
         rgb("e8d9b8"), rgb("f2c8a0"), rgb("f2c8a0"), rgb("7a4c2c"), rgb("d8643a"), rgb("2fa27c"), head_height=70,
         head="elf", flesh=rgb("f2c8a0"), pads="leaf"),
    Skin("archer_raven", "ranger", SCOUT, rgb("4b4a5e"), rgb("e0b75a"), rgb("2a2f45"), rgb("1f2234"), rgb("2b2733"),
         rgb("4b4a5e"), rgb("2b2e42"), rgb("2b2e42"), rgb("5870a8"), rgb("343a52"), head_height=70,
         head="raven", mantle="feathers"),
    Skin("archer_nomad", "ranger", SCOUT, rgb("c99a5b"), rgb("2ea3a5"), None, rgb("ead2a0"), rgb("7a4428"),
         rgb("ead2a0"), rgb("ead2a0"), rgb("9a6238"), rgb("2ea3a5"), rgb("ead2a0"), rgb("3fae9c"), head_height=70,
         head="nomad", flesh=rgb("b87a4c")),
]
