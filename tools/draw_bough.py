#!/usr/bin/env python3
"""Draws the bough of the spruces on trial, Assets/Trial/Ground/Loaded/Spruce bough.png, out of the twig that the project has (fir_bough.png, Poly Haven, CC0).

One bough of a grown spruce is 2 to 3 m long. The twig alone, drawn out to that length, has needles as long as a hand and no depth. So the bough is put together from many
small ones in three layers: those below are dark, those on top light, and each is lighter towards its tip. Needs Python only; takes about half a minute.

Run from anywhere:  python3 tools/draw_bough.py
"""
import math, pathlib, random, struct, zlib

ROOT = pathlib.Path(__file__).resolve().parent.parent
WIDE, HIGH = 512, 1024
FOOT, TOP, MIDDLE = 1010, 20, 256
# brightness, twigs on each side, how wide a twig is, how young its tip
LAYERS = [(0.60, 8, 0.80, 0.0), (1.00, 8, 0.72, 0.15), (1.45, 8, 0.62, 0.50)]


def read(path):
    """Rows of a PNG of 8 bits with four channels, colour times cover, 0 to 1."""
    data = path.read_bytes()
    at, packed = 8, b''
    while at < len(data):
        size, kind = struct.unpack('>I4s', data[at:at + 8])
        if kind == b'IHDR':
            wide, high, bits, colours, _, _, woven = struct.unpack('>IIBBBBB', data[at + 8:at + 21])
            assert bits == 8 and colours == 6 and woven == 0
        if kind == b'IDAT':
            packed += data[at + 8:at + 8 + size]
        at += size + 12
    raw, step, before, rows = zlib.decompress(packed), wide * 4, bytearray(wide * 4), []
    for y in range(high):
        way, line = raw[y * (step + 1)], bytearray(raw[y * (step + 1) + 1:(y + 1) * (step + 1)])
        for i in range(step):
            a, b, c = line[i - 4] if i > 3 else 0, before[i], before[i - 4] if i > 3 else 0
            if way == 1: line[i] = (line[i] + a) & 255
            elif way == 2: line[i] = (line[i] + b) & 255
            elif way == 3: line[i] = (line[i] + (a + b) // 2) & 255
            elif way == 4:
                p = a + b - c
                line[i] = (line[i] + min((abs(p - a), 0, a), (abs(p - b), 1, b), (abs(p - c), 2, c))[2]) & 255
        before = line
        rows.append([(line[x] * line[x + 3] / 65025, line[x + 1] * line[x + 3] / 65025, line[x + 2] * line[x + 3] / 65025, line[x + 3] / 255) for x in range(0, step, 4)])
    return rows


def halved(rows):
    return [[tuple((rows[y][x][k] + rows[y][x + 1][k] + rows[y + 1][x][k] + rows[y + 1][x + 1][k]) / 4 for k in range(4)) for x in range(0, len(rows[0]), 2)] for y in range(0, len(rows), 2)]


def write(path, picture):
    raw = b''.join(b'\0' + bytes(v for p in row for v in p) for row in picture)
    def part(kind, data): return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data))
    path.write_bytes(b'\x89PNG\r\n\x1a\n' + part(b'IHDR', struct.pack('>IIBBBBB', WIDE, HIGH, 8, 6, 0, 0, 0)) + part(b'IDAT', zlib.compress(raw, 9)) + part(b'IEND', b''))


def along(t, stops):
    for (a, u), (b, v) in zip(stops, stops[1:]):
        if t <= b: return u + (v - u) * max(0, (t - a) / (b - a))
    return stops[-1][1]


def lay(onto, sizes, x, y, turn, long, wide, bright, young):
    """Lays the twig over the picture: its foot at x, y, turned to the right by an angle, so many points long."""
    step, small = 1024 / long, sizes[0]
    for s in sizes:
        if len(s) >= 1024 / max(1, step) * 0.99: small = s
    high, across, c, s = len(small), len(small[0]), math.cos(turn), math.sin(turn)
    reach = long * 1.05
    for py in range(max(0, int(y - reach)), min(HIGH, int(y + reach))):
        for px in range(max(0, int(x - reach)), min(WIDE, int(x + reach))):
            dx, dy = px + 0.5 - x, py + 0.5 - y
            u, v = (dx * c + dy * s) / (wide * long) * 2 + 0.52, (-dx * s + dy * c) / long + 0.935
            if not (0 < u < 1 and 0 < v < 1): continue
            fx, fy = u * across - 0.5, v * high - 0.5
            ix, iy = int(fx), int(fy)
            if ix < 0 or iy < 0 or ix + 1 >= across or iy + 1 >= high: continue
            fx, fy, one, two = fx - ix, fy - iy, small[iy], small[iy + 1]
            r, g, b, a = ((one[ix][k] * (1 - fx) + one[ix + 1][k] * fx) * (1 - fy) + (two[ix][k] * (1 - fx) + two[ix + 1][k] * fx) * fy for k in range(4))
            if a < 0.004: continue
            t = 1 - v
            light = min(1, max(0, bright * along(t, [(0.04, 0.35), (0.5, 0.75), (0.86, 1.15)])))
            tip = young * max(0, (t - 0.45) / 0.53)
            r, g, b = (o * light * (1 - tip) + n * a * tip for o, n in ((r, 0.667), (g, 0.729), (b, 0.361)))
            under = onto[py][px]
            onto[py][px] = (r + under[0] * (1 - a), g + under[1] * (1 - a), b + under[2] * (1 - a), a + under[3] * (1 - a))


def main():
    sizes = [read(ROOT / 'Assets/Offroad/Textures/fir_bough.png')]
    for _ in range(3): sizes.append(halved(sizes[-1]))
    dice, picture = random.Random(7), [[(0, 0, 0, 0)] * WIDE for _ in range(HIGH)]
    between = dice.uniform
    for layer, (bright, count, wide, young) in enumerate(LAYERS):
        for i in range(count):
            t = (i + between(0, 0.5) + layer % 2 * 0.5) / (count + 0.3) * 0.95
            half = min(1, 0.5 + t * 2) * (1 - t) ** 0.6 * 245 + 26 # how far the twigs reach to the side there
            for side in (-1, 1):
                turn = between(0.72, 1.05) * (1 - 0.30 * t)
                long = min(360, half / math.sin(turn + 0.12) * between(0.62, 1.12) * (1.05, 1, 0.92)[layer])
                lay(picture, sizes, MIDDLE, FOOT - (FOOT - TOP) * t - between(0, 30), side * turn, long, between(0.85, 1.15) * wide * dice.choice((-1, 1)), bright * between(0.85, 1.1), young)
        lay(picture, sizes, MIDDLE, FOOT - (FOOT - TOP) * 0.66, between(-0.05, 0.05), (FOOT - TOP) * 0.36, 0.9, bright, young)
    # The wood in the middle, thinner towards the tip.
    for y in range(HIGH):
        thick = max(0.6, 3.5 * y / FOOT)
        for x in range(MIDDLE - 5, MIDDLE + 5):
            a = 0.6 * min(1, max(0, thick + 0.5 - abs(x + 0.5 - MIDDLE)))
            o = picture[y][x]
            picture[y][x] = (0.18 * a + o[0] * (1 - a), 0.14 * a + o[1] * (1 - a), 0.094 * a + o[2] * (1 - a), a + o[3] * (1 - a))
    solid = [p for row in picture for p in row if p[3] > 0.8]
    mean = [sum(p[k] for p in solid) / len(solid) for k in range(3)]
    # Where nothing is, the colour of needles in shade: small copies of the picture mix it in at the edges.
    def stored(p): return tuple(round(255 * min(1, p[k] + mean[k] * 0.7 * (1 - p[3]))) for k in range(3)) + (round(255 * min(1, p[3])),)
    picture = [[stored(p) for p in row] for row in picture]
    write(ROOT / 'Assets/Trial/Ground/Loaded/Spruce bough.png', picture)
    print(f'{sum(p[3] for row in picture for p in row) / 255 / WIDE / HIGH:.3f} of the picture is covered, that of the twig {sum(p[3] for row in sizes[0] for p in row) / WIDE / HIGH:.3f}')


if __name__ == '__main__':
    main()
