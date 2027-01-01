"""Draws the textures for the buttons and panels in the menu, in the style of the logo. Writes them to game/buttons.

Run it again after changing something: python tools/make_buttons.py
Godot keeps the edges as they are and repeats the middle, so one texture fits buttons of all sizes. That is set up in
game/menu_theme.tres.
"""
import random
import struct
import zlib
from pathlib import Path

FOLDER = Path(__file__).parent.parent / "game" / "buttons"

# Each drawn pixel covers this many pixels on the screen.
PIXEL = 3
EDGE = 5
WIDTH, HEIGHT = 80 + 2 * EDGE, 16 + 2 * EDGE

CLEAR = (0, 0, 0, 0)
WHITE = (255, 255, 255, 255)
OUTLINE = (27, 17, 13, 255)
DIRT = (100, 63, 40, 255)
GOLD = (255, 183, 50, 255)
GOLD_SHADE = (200, 100, 28, 255)
GRASS = (87, 145, 58, 255)
ROW = (62, 45, 37, 255)
PANEL = (46, 33, 28, 255)
PANEL_EDGE = (85, 54, 34, 255)
FIELD = (25, 20, 20, 255)

# How far down the grass hangs, from left to right.
GRASS_DEPTHS = [2, 3, 3, 4, 2, 3, 4, 2, 3, 2, 4, 3, 2, 3, 2, 4]


def mix(color, other, amount):
    return tuple(round(a + (b - a) * amount) for a, b in zip(color, other))


def lighter(color, amount):
    return mix(color, WHITE, amount)


def darker(color, amount):
    return mix(color, (0, 0, 0, 255), amount)


class Texture:
    def __init__(self, color, width=WIDTH, height=HEIGHT):
        self.width, self.height = width, height
        self.rows = [[color] * width for _ in range(height)]

    def fill(self, left, top, width, height, color):
        for y in range(top, top + height):
            for x in range(left, left + width):
                self.rows[y][x] = color

    def frame(self, inset, color):
        width, height = self.width - 2 * inset, self.height - 2 * inset
        self.fill(inset, inset, width, 1, color)
        self.fill(inset, self.height - 1 - inset, width, 1, color)
        self.fill(inset, inset, 1, height, color)
        self.fill(self.width - 1 - inset, inset, 1, height, color)

    def add_spots(self, color, light, dark):
        """Blocky spots, like the ground in the game."""
        chance = random.Random(7)
        for y in range(0, self.height, 2):
            for x in range(0, self.width, 2):
                spot = lighter(color, chance.random() * light) if chance.random() < 0.5 else darker(color, chance.random() * dark)
                self.fill(x, y, 2, 2, spot)

    def add_bevel(self, light, shade, is_down):
        """Light from above makes it stand out. When it is down, only its upper edge is in the shade."""
        if is_down:
            self.fill(1, 1, self.width - 2, 2, shade)
            return

        self.fill(1, 1, self.width - 2, 1, light)
        self.fill(1, 1, 1, self.height - 3, light)
        self.fill(1, self.height - 3, self.width - 2, 2, shade)
        self.fill(self.width - 2, 2, 1, self.height - 3, shade)

    def add_grass(self, color, top, shadow):
        for x in range(1, self.width - 1):
            depth = GRASS_DEPTHS[x % len(GRASS_DEPTHS)]
            self.fill(x, top, 1, depth, color if x % 3 else darker(color, 0.12))
            self.fill(x, top, 1, 1, lighter(color, 0.28))
            self.fill(x, top + depth, 1, 1, shadow)

    def add_outline(self, color=OUTLINE):
        self.frame(0, color)
        for x, inner_x in (0, 1), (self.width - 1, self.width - 2):
            for y, inner_y in (0, 1), (self.height - 1, self.height - 2):
                self.rows[y][x] = CLEAR
                self.rows[inner_y][inner_x] = color

    def save(self, name):
        lines = []
        for row in self.rows:
            line = b"\0" + b"".join(bytes(color) * PIXEL for color in row)
            lines += [line] * PIXEL
        head = struct.pack(">IIBBBBB", self.width * PIXEL, self.height * PIXEL, 8, 6, 0, 0, 0)
        parts = (b"IHDR", head), (b"IDAT", zlib.compress(b"".join(lines), 9)), (b"IEND", b"")
        data = b"".join(struct.pack(">I", len(body)) + kind + body + struct.pack(">I", zlib.crc32(kind + body)) for kind, body in parts)
        (FOLDER / f"{name}.png").write_bytes(b"\x89PNG\r\n\x1a\n" + data)


def draw_button(name, color, shade=None, has_grass=False, is_down=False, grass=GRASS):
    texture = Texture(color)
    texture.add_spots(color, 0.07, 0.11)
    texture.add_bevel(lighter(color, 0.25), shade or darker(color, 0.4), is_down)
    if has_grass:
        texture.add_grass(grass, 2 if is_down else 1, mix(OUTLINE, color, 0.4))
    texture.add_outline()
    texture.save(name)


def draw_flat(name, color, edge, size=(WIDTH, HEIGHT)):
    texture = Texture(color, *size)
    texture.add_spots(color, 0.025, 0.05)
    texture.frame(1, edge)
    texture.add_outline()
    texture.save(name)


def main():
    FOLDER.mkdir(exist_ok=True)
    light_gold = lighter(GOLD, 0.25)
    light_grass = lighter(GRASS, 0.15)
    draw_button("dirt", DIRT)
    draw_button("dirt_hover", lighter(DIRT, 0.12))
    draw_button("gold", GOLD, GOLD_SHADE)
    draw_button("gold_hover", light_gold, GOLD_SHADE)
    draw_button("grass", DIRT, has_grass=True)
    draw_button("grass_hover", lighter(DIRT, 0.12), has_grass=True, grass=light_grass)
    draw_button("grass_down", darker(DIRT, 0.15), has_grass=True, is_down=True)
    draw_button("grass_disabled", darker(DIRT, 0.45), has_grass=True, grass=darker(GRASS, 0.45))
    draw_button("gold_grass", GOLD, GOLD_SHADE, has_grass=True)
    draw_button("gold_grass_hover", light_gold, GOLD_SHADE, has_grass=True, grass=light_grass)
    draw_button("gold_grass_down", darker(GOLD, 0.1), GOLD_SHADE, has_grass=True, is_down=True)
    draw_flat("row", ROW, darker(ROW, 0.12))
    draw_flat("row_hover", lighter(ROW, 0.07), ROW)
    draw_flat("field", FIELD, darker(FIELD, 0.4))
    draw_flat("panel", PANEL, PANEL_EDGE, (80 + 2 * EDGE, 80 + 2 * EDGE))

    focus = Texture(CLEAR)
    focus.add_outline(WHITE)
    for x in 1, WIDTH - 2:
        for y in 1, HEIGHT - 2:
            focus.rows[y][x] = CLEAR
    focus.save("focus")


if __name__ == "__main__":
    main()
