"""Makes the game's heading font, with the letters from the logo. Run from the repository root:

    python tools/make_font.py

It writes game/mayhem.ttf, and Godot picks up the new file. Each letter is a set of square cells, and is drawn with
thick lines. Small letters look the same as big ones. Letters that are not here come from another font.
"""

import struct

HEIGHT = 17
THICK = 4.2
HALF = THICK / 2
LOW = HEIGHT - HALF
MIDDLE = HEIGHT / 2

# In font units. The heights are close to those of Godot's own font, so swapping the fonts moves nothing.
CELL = 64
EM = 24 * CELL
ASCENT = 1642
DESCENT = 450
GAP = 2


def draw(width, *lines, cut=(), size=2):
    """
    Fills the cells near each line, given as (x, y, x, y). Slanted lines are cut flat at their ends.
    cut names corners to take off: "tl", "tr", "bl" or "br".
    """
    cells = set()
    for x0, y0, x1, y1 in lines:
        for x in range(width):
            for y in range(HEIGHT):
                px, py = x + 0.5, y + 0.5
                if x0 != x1 and y0 != y1:
                    part = (py - y0) / (y1 - y0)
                    inside = -0.01 <= part <= 1.01 and abs(px - (x0 + part * (x1 - x0))) <= THICK * 0.6
                else:
                    inside = (min(x0, x1) - HALF <= px <= max(x0, x1) + HALF
                              and min(y0, y1) - HALF <= py <= max(y0, y1) + HALF)
                if inside:
                    cells.add((x, y))
    for corner in cut:
        for i in range(size):
            for j in range(size - i):
                cells.discard((i if "l" in corner else width - 1 - i, j if "t" in corner else HEIGHT - 1 - j))
    return cells


def box(x, y, width, height):
    return {(x + i, y + j) for i in range(width) for j in range(height)}


def letters():
    a, z, m, h = HALF, LOW, MIDDLE, HEIGHT

    def top(w):
        return a, a, w - a, a

    def middle(w):
        return a, m, w - a, m

    def bottom(w):
        return a, z, w - a, z

    def left(from_y=a, to_y=z):
        return a, from_y, a, to_y

    def right(w, from_y=a, to_y=z):
        return w - a, from_y, w - a, to_y

    round_corners = ("tl", "tr", "bl", "br")
    ring = draw(14, top(14), bottom(14), left(), right(14), cut=round_corners)
    glyphs = {
        "A": draw(16, (8, 0, a, h), (8, 0, 16 - a, h), (a + 2, h * 0.7, 14 - a, h * 0.7)),
        "B": draw(13, top(13), middle(13), bottom(13), left(), right(13), cut=("tr", "br")) - box(12, 8, 1, 1),
        "C": draw(12, top(12), bottom(12), left(), right(12, a, 4), right(12, 13, z), cut=round_corners),
        "D": draw(13, top(13), bottom(13), left(), right(13), cut=("tr", "br"), size=3),
        "E": draw(11, top(11), (a, m, 10 - a, m), bottom(11), left()),
        "F": draw(11, top(11), (a, m, 10 - a, m), left()),
        "G": draw(13, top(13), bottom(13), left(), right(13, a, 3), right(13, 10.5, z), (8.5, 10, 13 - a, 10),
                  cut=round_corners),
        "H": draw(14, left(), right(14), middle(14)),
        "I": box(0, 0, 4, h),
        "J": draw(11, right(11), bottom(11), left(12.5, z), cut=("bl", "br")),
        "K": draw(14, left(), (14 - a, 0, a + 2, m), (a + 2, m, 14 - a, h)),
        "L": draw(10, left(), bottom(10)),
        "M": draw(19, left(), right(19), (a, 0, 9.5, h * 0.68), (19 - a, 0, 9.5, h * 0.68)),
        "N": draw(15, left(), right(15), (a, 0, 15 - a, h)),
        "O": ring,
        "P": draw(13, top(13), (a, 9.5, 13 - a, 9.5), left(), right(13, a, 9.5), cut=("tr",)) - box(12, 11, 1, 1),
        "Q": ring | box(8, 11, 3, 3) | box(10, 13, 4, 4) | box(12, 15, 3, 3),
        "R": draw(14, top(13), (a, 9, 13 - a, 9), left(), right(13, a, 9), (6, 9, 14 - a, h), cut=())
             - {(12, 0), (11, 0), (12, 1)},
        "S": draw(12, top(12), middle(12), bottom(12), left(a, m), right(12, m, z), right(12, a, 3), left(14, z),
                  cut=round_corners),
        "T": draw(14, top(14), (7, a, 7, z)),
        "U": draw(14, left(), right(14), bottom(14), cut=("bl", "br")),
        "V": draw(15, (a, 0, 7.5, h), (15 - a, 0, 7.5, h)),
        "W": draw(19, left(), right(19), (a, h, 9.5, h * 0.32), (19 - a, h, 9.5, h * 0.32)),
        "X": draw(15, (a, 0, 15 - a, h), (15 - a, 0, a, h)),
        "Y": draw(15, (a, 0, 7.5, h * 0.55), (15 - a, 0, 7.5, h * 0.55), (7.5, h * 0.5, 7.5, z)),
        "Z": draw(13, top(13), bottom(13), (13 - a, 2, a, h - 2)),
        "0": draw(12, top(12), bottom(12), left(), right(12), cut=round_corners),
        "1": draw(8, (8 - a, a, 8 - a, z), (a, 4.9, 6, 4.9)) - {(0, 3), (1, 3), (0, 4)} | {(3, 2), (2, 2), (3, 1)},
        "2": draw(12, top(12), middle(12), bottom(12), right(12, a, m), left(m, z), left(a, 3), cut=("tl", "tr")),
        "3": draw(12, top(12), (5, m, 12 - a, m), bottom(12), right(12), cut=("tr", "br")) - box(11, 8, 1, 1),
        "4": draw(13, (a, a, a, 10), (a, 10.5, 13 - a, 10.5), (9, a, 9, z)),
        "5": draw(12, top(12), middle(12), bottom(12), left(a, m), right(12, m, z), cut=("br",)) - {(11, 7), (11, 6)},
        "6": draw(12, top(12), middle(12), bottom(12), left(), right(12, m, z), cut=("tl", "bl", "br")),
        "7": draw(12, top(12), (12 - a, 3, 5, h)),
        "8": draw(12, top(12), middle(12), bottom(12), left(), right(12), cut=round_corners)
             - box(0, 8, 1, 1) - box(11, 8, 1, 1),
        "9": draw(12, top(12), middle(12), bottom(12), right(12), left(a, m), cut=("tl", "tr", "br")),
        ".": box(0, 13, 4, 4),
        ",": box(0, 13, 4, 4) | box(1, 17, 3, 1) | box(0, 18, 3, 1),
        ":": box(0, 4, 4, 4) | box(0, 12, 4, 4),
        ";": box(0, 4, 4, 4) | box(0, 12, 4, 4) | box(1, 16, 3, 1) | box(0, 17, 3, 1),
        "!": box(0, 0, 4, 11) | box(0, 13, 4, 4),
        "?": (draw(12, top(12), right(12, a, 6), (6, 8, 12 - a, 8), left(a, 3), cut=("tl", "tr")) - box(0, 11, 12, 6)
              - {(11, 9), (11, 8), (10, 9)}) | box(4, 7, 4, 4) | box(4, 13, 4, 4),
        "'": box(0, 0, 4, 5) | box(1, 5, 2, 1),
        '"': box(0, 0, 3, 5) | box(5, 0, 3, 5),
        "-": box(0, 7, 8, 4),
        "–": box(0, 7, 12, 4),
        "_": box(0, 15, 13, 3),
        "+": box(0, 7, 11, 3) | box(4, 3, 3, 11),
        "=": box(0, 4, 10, 3) | box(0, 10, 10, 3),
        "/": draw(12, (12 - a, 0, a, h)),
        "(": draw(8, left(), (a, a, 8 - a, a), (a, z, 8 - a, z), cut=("tl", "bl"), size=3),
        ")": draw(8, right(8), (a, a, 8 - a, a), (a, z, 8 - a, z), cut=("tr", "br"), size=3),
        "%": box(0, 0, 5, 5) | box(11, 12, 5, 5) | {(x + 1, y) for x, y in draw(14, (12 - a, 0, a + 2, h))},
        "×": {(x, y + 4) for x in range(10) for y in range(10) if abs(x - y) < 2 or abs(x + y - 9) < 2},
        "…": box(0, 13, 4, 4) | box(6, 13, 4, 4) | box(12, 13, 4, 4),
        " ": set(),
    }
    glyphs["’"] = glyphs["'"]
    glyphs["Æ"] = glyphs["A"] | {(x + 10, y) for x, y in glyphs["E"]}
    glyphs["Ø"] = ring | {(x, y) for x, y in draw(14, (14 - a, 0, a, h)) if 3 < x < 10}

    marks = {
        "dots": lambda w: box(w // 2 - 5, -5, 4, 3) | box(w // 2 + 1, -5, 4, 3),
        "ring": lambda w: box(w // 2 - 3, -6, 6, 5) - box(w // 2 - 1, -4, 2, 1),
        "acute": lambda w: box(w // 2 - 1, -3, 3, 1) | box(w // 2, -4, 3, 1) | box(w // 2 + 1, -5, 3, 1),
        "grave": lambda w: box(w // 2 - 1, -3, 3, 1) | box(w // 2 - 2, -4, 3, 1) | box(w // 2 - 3, -5, 3, 1),
    }
    for mark, pairs in (("dots", "AÄOÖUÜEËIÏ"), ("ring", "AÅ"), ("acute", "AÁEÉIÍOÓUÚYÝ"), ("grave", "AÀEÈOÒUÙ")):
        for plain, marked in zip(pairs[::2], pairs[1::2], strict=True):
            width = max(x for x, _ in glyphs[plain]) + 1
            glyphs[marked] = glyphs[plain] | marks[mark](width)

    # Nothing may stick out to the left.
    shifted = {}
    for name, cells in glyphs.items():
        first = min((x for x, _ in cells), default=0)
        shifted[name] = {(x - first, y) for x, y in cells}
    return shifted


def outline(cells):
    """Walks along the edges of the cells, with the filled side on the right. Returns closed paths."""
    edges = {}
    for x, y in cells:
        for start, end, neighbour in (
            ((x, y), (x + 1, y), (x, y - 1)),
            ((x + 1, y), (x + 1, y + 1), (x + 1, y)),
            ((x + 1, y + 1), (x, y + 1), (x, y + 1)),
            ((x, y + 1), (x, y), (x - 1, y)),
        ):
            if neighbour not in cells:
                edges.setdefault(start, []).append(end)

    paths = []
    while edges:
        start = min(edges)
        path = [start]
        point, direction = start, None
        while True:
            ends = edges[point]
            # Where two cells only touch at a corner, turn right, so each stays a shape of its own.
            end = ends[0] if len(ends) == 1 else next(
                e for e in ends if (e[0] - point[0], e[1] - point[1]) == (-direction[1], direction[0]))
            ends.remove(end)
            if not ends:
                del edges[point]
            step = end[0] - point[0], end[1] - point[1]
            if step == direction:
                path.pop()
            path.append(end)
            point, direction = end, step
            if point == start:
                break
        paths.append(path[:-1])
    return paths


def glyph_data(cells):
    if not cells:
        return b""
    # Font units count upwards from the line the letters stand on.
    paths = [[(x * CELL, (HEIGHT - y) * CELL) for x, y in path] for path in outline(cells)]
    points = [point for path in paths for point in path]
    xs, ys = [x for x, _ in points], [y for _, y in points]
    data = struct.pack(">hhhhh", len(paths), min(xs), min(ys), max(xs), max(ys))
    last = -1
    for path in paths:
        last += len(path)
        data += struct.pack(">H", last)
    data += struct.pack(">H", 0) + b"\x01" * len(points)
    for values in (xs, ys):
        previous = 0
        for value in values:
            data += struct.pack(">h", value - previous)
            previous = value
    return data + b"\0" * (-len(data) % 4)


def character_map(codes):
    """Format 4, with one segment for each character."""
    items = sorted(codes.items()) + [(0xFFFF, 0)]
    count = len(items)
    power = 1
    while power * 2 <= count:
        power *= 2
    table = struct.pack(">HHHH", count * 2, power * 2, power.bit_length() - 1, (count - power) * 2)
    table += b"".join(struct.pack(">H", code) for code, _ in items) + b"\0\0"
    table += b"".join(struct.pack(">H", code) for code, _ in items)
    table += b"".join(struct.pack(">H", (glyph - code) % 65536) for code, glyph in items)
    table += b"\0\0" * count
    table = struct.pack(">HHH", 4, len(table) + 6, 0) + table
    return struct.pack(">HHHHL", 0, 1, 3, 1, 12) + table


def names(entries):
    records, text = b"", b""
    for number, value in sorted(entries.items()):
        value = value.encode("utf-16-be")
        records += struct.pack(">HHHHHH", 3, 1, 0x409, number, len(value), len(text))
        text += value
    return struct.pack(">HHH", 0, len(entries), 6 + len(records)) + records + text


def checksum(data):
    data += b"\0" * (-len(data) % 4)
    return sum(struct.unpack(f">{len(data) // 4}L", data)) % 2**32


def build(glyphs):
    missing = box(0, 0, 9, HEIGHT) - box(2, 2, 5, HEIGHT - 4)
    order = [missing] + list(glyphs.values())
    codes = {ord(name): i for i, name in enumerate(glyphs, start=1)}
    for name, i in list(codes.items()):
        small = chr(name).lower()
        if len(small) == 1:
            codes.setdefault(ord(small), i)

    data = [glyph_data(cells) for cells in order]
    offsets = [0]
    for item in data:
        offsets.append(offsets[-1] + len(item))
    widths = [(max(x for x, _ in cells) + 1 + GAP if cells else 7) * CELL for cells in order]
    boxes = [struct.unpack(">hhhhh", item[:10]) for item in data if item]
    x0, y0 = min(b[1] for b in boxes), min(b[2] for b in boxes)
    x1, y1 = max(b[3] for b in boxes), max(b[4] for b in boxes)
    most_points = max(sum(map(len, outline(cells))) for cells in order)
    most_paths = max(b[0] for b in boxes)
    side = GAP * CELL // 2

    # Half of the gap goes on each side of a letter.
    metrics = b"".join(struct.pack(">Hh", width, side if item else 0) for width, item in zip(widths, data, strict=True))
    moved = []
    for item in data:
        if item:
            count, left, low, right, high = struct.unpack(">hhhhh", item[:10])
            first = 10 + 2 * count + 2 + struct.unpack(">H", item[8 + 2 * count:10 + 2 * count])[0] + 1
            value = struct.unpack(">h", item[first:first + 2])[0] + side
            item = struct.pack(">hhhhh", count, left + side, low, right + side, high) + item[10:first] \
                + struct.pack(">h", value) + item[first + 2:]
        moved.append(item)

    tables = {
        "OS/2": struct.pack(
            ">HhHHHhhhhhhhhhhh10sLLLL4sHHHhhhHHLLhhHHH",
            4, sum(widths) // len(widths), 900, 5, 0, 700, 650, 0, 140, 700, 650, 0, 480, 80, 400, 0, bytes(10),
            3, 0, 0, 0, b"MAYH", 0x40, min(codes), max(c for c in codes if c < 0xFFFF), ASCENT, -DESCENT, 0,
            ASCENT, DESCENT, 1, 0, HEIGHT * CELL, HEIGHT * CELL, 0, 32, 1),
        "cmap": character_map(codes),
        "glyf": b"".join(moved),
        "head": struct.pack(
            ">LLLLHHQQhhhhHHhhh",
            0x10000, 0x10000, 0, 0x5F0F3CF5, 3, EM, 0, 0, x0 + side, y0, x1 + side, y1, 0, 8, 2, 1, 0),
        "hhea": struct.pack(
            ">LhhhHhhhhhhhhhhhH",
            0x10000, ASCENT, -DESCENT, 0, max(widths), 0, 0, x1 + side, 1, 0, 0, 0, 0, 0, 0, 0, len(order)),
        "hmtx": metrics,
        "loca": struct.pack(f">{len(offsets)}L", *offsets),
        "maxp": struct.pack(">LHHHHHHHHHHHHHH", 0x10000, len(order), most_points, most_paths, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0),
        "name": names({1: "Mayhem", 2: "Regular", 3: "Mayhem Below heading font", 4: "Mayhem", 5: "Version 1.0", 6: "Mayhem"}),
        "post": struct.pack(">LLhhLLLLL", 0x30000, 0, -160, 80, 0, 0, 0, 0, 0),
    }
    count = len(tables)
    header = struct.pack(">LHHHH", 0x10000, count, 128, 3, count * 16 - 128)
    offset = len(header) + 16 * count
    directory, body = b"", b""
    head_at = 0
    for tag, table in sorted(tables.items()):
        if tag == "head":
            head_at = offset + len(body)
        directory += struct.pack(">4sLLL", tag.encode(), checksum(table), offset + len(body), len(table))
        body += table + b"\0" * (-len(table) % 4)
    font = bytearray(header + directory + body)
    struct.pack_into(">L", font, head_at + 8, (0xB1B0AFBA - checksum(bytes(font))) % 2**32)
    return bytes(font)


if __name__ == "__main__":
    with open("game/mayhem.ttf", "wb") as file:
        file.write(build(letters()))
