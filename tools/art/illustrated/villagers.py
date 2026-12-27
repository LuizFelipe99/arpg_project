import json
from pathlib import Path

from pen import INK, WHITE, Pen, Ramp, mix, ramp, rgb
from ruins import GOLD, STEEL, WOOD

PROJECT_DIRECTORY = Path(__file__).resolve().parents[3]
VILLAGERS_PATH = PROJECT_DIRECTORY / "data" / "villagers.json"
OUTPUT_DIRECTORY = PROJECT_DIRECTORY / "assets" / "villagers"
WIDTH, HEIGHT = 20, 24
CENTER = 9.4


class Villager:
    def __init__(self, definition, default_colors):
        self.parts = set(definition["parts"])
        self.colors = {**default_colors, **definition["colors"]}
        self.pen = Pen(WIDTH, HEIGHT, definition["name"])

    def tones(self, code):
        return ramp(self.colors[code])

    def draw(self):
        self.draw_back()
        self.draw_legs()
        self.draw_body()
        self.draw_head()
        self.draw_tool()
        return self.pen

    def draw_back(self):
        if "longhair" in self.parts:
            hair = self.tones("H")
            self.pen.paint(self.pen.blob(
                (CENTER - 5.4, 5), (CENTER - 5.8, 12), (CENTER - 4.4, 15), (CENTER + 4.4, 15), (CENTER + 5.8, 12), (CENTER + 5.4, 5)), hair, outline=0.7)
        if "bun" in self.parts:
            self.pen.paint(self.pen.ellipse(CENTER, 1.9, 2.3, 1.6), self.tones("H"), outline=0.6)

    def draw_legs(self):
        if "dress" in self.parts:
            return
        boots = self.tones("B")
        for side in (-1, 1):
            x = CENTER + side * 1.75
            self.pen.paint(self.pen.box(x - 1.3, 17.2, 2.6, 4.6, 0.6), self.tones("P"), outline=0.65)
            self.pen.paint(self.pen.blob((x - 1.5, 20.4), (x + 1.5, 20.4), (x + 1.7 + side * 0.4, 23), (x - 1.7 + side * 0.4, 23)), boots, outline=0.65)

    def draw_body(self):
        cloth, belt = self.tones("C"), self.tones("W")
        for side in (-1, 1):
            shoulder = CENTER + side * 3.7
            self.pen.limb([(shoulder, 12.4), (shoulder + side * 1.3, 14.4), (shoulder + side * 1.5, 16.4)], 2.5, 2.2, cloth, 0.65)
            self.pen.paint(self.pen.ellipse(shoulder + side * 1.5, 17, 1.25, 1.2), self.tones("S"), outline=0.55)
        hem, spread = (22.8, 5.4) if "dress" in self.parts else (18.6, 4.2)
        body = self.pen.blob(
            (CENTER - 3.4, 11.4), (CENTER, 10.8), (CENTER + 3.4, 11.4), (CENTER + 3.7, 15.4), (CENTER + spread, hem),
            (CENTER, hem + 0.5), (CENTER - spread, hem), (CENTER - 3.7, 15.4))
        self.pen.paint(body, cloth, outline=0.75)
        with self.pen.inside(body):
            for x in (-1.9, 0.2, 2.2):
                self.pen.stroke(self.pen.curve((CENTER + x, 16.8), (CENTER + x * 1.2, hem)), cloth.dark, 0.45, 0.8)
            if "apron" in self.parts:
                self.pen.paint(self.pen.box(CENTER - 2.7, 12.2, 5.4, 6.2, 0.9), self.tones("A"), outline=0.5)
            self.pen.paint(self.pen.box(CENTER - 5.4, 15.4, 10.8, 1.3, 0.2), belt, outline=0.4)
            self.pen.paint(self.pen.box(CENTER - 0.8, 15.3, 1.6, 1.5, 0.3), GOLD, outline=0.35)

    def draw_head(self):
        skin, hair = self.tones("S"), self.tones("H")
        pen, x, y = self.pen, CENTER, 7.2
        if "hood" in self.parts:
            self.hood(self.tones("C"))
        else:
            pen.paint(pen.ellipse(x, y - 0.5, 4.9, 4.7), hair, outline=0.7)
        pen.paint(pen.blob((x - 3.9, y - 0.6), (x - 3.3, y + 2.8), (x, y + 4.2), (x + 3.3, y + 2.8), (x + 3.9, y - 0.6), (x, y - 3)), skin, outline=0.45)
        for side in (-1, 1):
            if side == 1 and "eyepatch" in self.parts:
                pen.stroke(pen.line((x - 3.4, y - 2.4), (x + 3.6, y + 0.4)), INK, 0.6)
                pen.fill(pen.ellipse(x + 1.7, y + 0.5, 1.15, 1.1), INK)
                continue
            pen.fill(pen.ellipse(x + side * 1.6, y + 0.6, 0.72, 1.0), INK)
            pen.fill(pen.ellipse(x + side * 1.6 - 0.2, y + 0.2, 0.24, 0.28), WHITE)
            pen.fill(pen.ellipse(x + side * 2.6, y + 1.9, 0.6, 0.36), rgb("f0806a"), 0.5)
        if "beard" in self.parts:
            pen.paint(pen.blob((x - 3.7, y + 1.4), (x - 1.6, y + 2), (x, y + 1.6), (x + 1.6, y + 2), (x + 3.7, y + 1.4), (x + 2.7, y + 5), (x, y + 6.8), (x - 2.7, y + 5)), hair, outline=0.5)
            pen.stroke(pen.curve((x - 1, y + 2.9), (x, y + 3.2), (x + 1, y + 2.9)), INK, 0.4)
        else:
            pen.stroke(pen.curve((x - 0.9, y + 2.4), (x, y + 2.8), (x + 0.9, y + 2.4)), rgb("8a3a34"), 0.4)
        self.draw_headwear(x, y, hair)

    def draw_headwear(self, x, y, hair):
        pen = self.pen
        if "hood" in self.parts:
            return
        pen.paint(pen.blob((x - 4.6, y + 0.4), (x - 4.4, y - 3.4), (x, y - 5.2), (x + 4.4, y - 3.4), (x + 4.6, y + 0.4), (x + 2.6, y - 1.8),
                           (x + 0.6, y - 1), (x - 1.4, y - 2), (x - 3.2, y - 0.7)), hair, outline=0.4)
        if "helmet" in self.parts:
            pen.paint(pen.blob((x - 4.9, y - 1), (x - 4.4, y - 4.2), (x, y - 6), (x + 4.4, y - 4.2), (x + 4.9, y - 1), (x, y - 1.7)), STEEL, outline=0.7)
            pen.paint(pen.box(x - 0.6, y - 5.8, 1.2, 6.4, 0.3), GOLD, outline=0.4)
        if "cap" in self.parts:
            pen.paint(pen.blob((x - 4.8, y - 1.6), (x - 4.2, y - 4.8), (x, y - 5.8), (x + 4.2, y - 4.8), (x + 4.8, y - 1.6)), self.tones("C"), outline=0.65)
            pen.paint(pen.box(x - 5, y - 2.6, 10, 1.6, 0.6), self.tones("P"), outline=0.5)
        if "hat" in self.parts:
            brim = self.tones("C")
            pen.paint(pen.ellipse(x, y - 2.6, 7.4, 1.8), brim, outline=0.7)
            pen.paint(pen.blob((x - 4, y - 2.8), (x - 3.6, y - 6), (x, y - 6.6), (x + 3.6, y - 6), (x + 4, y - 2.8), (x, y - 2.2)), brim, outline=0.65)
            pen.stroke(pen.curve((x - 3.9, y - 3.5), (x, y - 2.9), (x + 3.9, y - 3.5)), GOLD.base, 0.9)

    def hood(self, cloth):
        self.pen.paint(self.pen.blob(
            (CENTER - 5.2, 11.4), (CENTER - 5.5, 6.4), (CENTER - 3.4, 2.4), (CENTER, 0.9), (CENTER + 3.4, 2.4), (CENTER + 5.5, 6.4),
            (CENTER + 5.2, 11.4), (CENTER, 12.8)), cloth, outline=0.75)
        self.pen.fill(self.pen.ellipse(CENTER, 7, 4.4, 4.7), mix(cloth.dark, INK, 0.45))

    def draw_tool(self):
        pen, x = self.pen, CENTER + 5.4
        if self.parts & {"axe", "spear", "shovel"}:
            top = 3 if "spear" in self.parts else 7
            pen.paint(pen.box(x - 0.5, top, 1, 22.6 - top, 0.3), WOOD, outline=0.5, light_from=(-1, 0))
            pen.paint(pen.ellipse(x - 0.2, 17, 1.3, 1.15), self.tones("S"), outline=0.5)
        if "spear" in self.parts:
            pen.paint(pen.polygon((x, 0.7), (x + 1.4, 3), (x, 5), (x - 1.4, 3)), STEEL, outline=0.5)
        if "axe" in self.parts:
            pen.paint(pen.blob((x + 0.3, 8), (x + 2.6, 6.8), (x + 3.8, 9), (x + 2.8, 11.8), (x + 0.3, 10.6)), STEEL, outline=0.55)
        if "shovel" in self.parts:
            pen.paint(pen.blob((x - 1.5, 19.4), (x + 1.5, 19.4), (x + 1.5, 21.8), (x, 23.3), (x - 1.5, 21.8)), STEEL, outline=0.5)
            pen.paint(pen.box(x - 1.3, 6.4, 2.6, 1, 0.4), WOOD, outline=0.45)
        if "hammer" in self.parts:
            pen.paint(pen.box(x - 0.5, 12.6, 1, 5.8, 0.3), WOOD, outline=0.5)
            pen.paint(pen.box(x - 2, 10.8, 4, 2.4, 0.5), STEEL, outline=0.55)
        if "book" in self.parts:
            pen.paint(pen.box(x - 2.6, 14.4, 4.6, 5.2, 0.5), self.tones("K"), outline=0.55)
            pen.paint(pen.ellipse(x - 0.3, 17, 1, 1), GOLD, outline=0.35)
        if "lantern" in self.parts:
            pen.glow(x, 19.6, 4, rgb("ffd060"), 0.55)
            pen.stroke(pen.curve((x - 1, 18.2), (x, 16.9), (x + 1, 18.2)), INK, 0.6)
            pen.paint(pen.box(x - 1.3, 18, 2.6, 3.6, 0.5), Ramp(rgb("f0962c"), rgb("ffd060"), rgb("fff6c8")), INK, 0.55)


def main():
    rules = json.loads(VILLAGERS_PATH.read_text(encoding="utf-8"))
    for definition in rules["villagers"]:
        pen = Villager(definition, rules["colors"]).draw()
        pen.to_image().save(OUTPUT_DIRECTORY / Path(definition["texturePath"]).name, optimize=True)


if __name__ == "__main__":
    main()
