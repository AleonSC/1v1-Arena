"""The lair: a volcano cut open from top to bottom, with five floors in it. Everything here stands still; traps are in traps.py.

Every floor is a part of its own (F0 to F4), so that light.py can work out its reflections from where the game looks at it.
"""
from base import *

LAMPS = []  # (where, wide, deep, watts, colour, facing) for light.py: kept apart from what is seen of them
CUT = '#191a21'


def lamp(x, h, z, w, d, watts, col, face=(0, 0, -1)):
    LAMPS.append((tuple(spot(x, h, z)), w, d, watts, rgb(col) if isinstance(col, str) else col, face))


def strip(m, x, h, z, w, col, watts, d=0.22, body='#2a2c33'):
    """A lamp under the ceiling."""
    m.block(x, h + 0.05, z, w + 0.14, 0.10, d + 0.12, 'Paint', body, 0.02)
    m.block(x, h - 0.005, z, w, 0.03, d, 'Glow', mix(col, '#ffffff', 0.45))
    lamp(x, h - 0.06, z, w, d, watts, col)


def holes(f):
    """What the floor under storey f leaves open: (from x, to x, from z, to z)."""
    out = [(x - HATCH / 2, x + HATCH / 2, -1.25, 1.25) for g, kind, x in slots() if g == f and kind == 'T']
    out += [(x - SHARKS / 2, x + SHARKS / 2, -1.4, 1.7) for g, kind, x in slots() if g == f and kind == 'S']
    if f > 0:
        s = TUBE if (f - 1) % 2 == 0 else -TUBE
        out.append((s - 0.86, s + 0.86, -0.86, 0.86))
    return sorted(out)


def slab(m, f, mat, col, x0=-HALF, x1=HALF, under='#3a3c44', deep=0.7):
    y = f * PITCH
    x = x0
    pieces = []
    for a, b, za, zb in holes(f):
        pieces += [(x, a, FRONT, BACK), (a, b, FRONT, za), (a, b, zb, BACK)]
        x = b
    pieces.append((x, x1, FRONT, BACK))
    for a, b, za, zb in pieces:
        m.span(a, b, y - deep, y - 0.03, za, zb, 'Wall', under)
        m.span(a, b, y - 0.03, y, za, zb, mat, col)
    # The face of the cut, and what runs through it.
    x = x0
    for a, b, za, zb in holes(f) + [(x1, x1, 0, 0)]:
        m.span(x, a, y - deep, y - 0.05, FRONT - 0.03, FRONT, 'Paint', CUT)
        m.span(x, a, y - 0.05, y + 0.012, FRONT - 0.05, FRONT + 0.03, 'Steel', '#8d929c')
        x = b
    for a, b, za, zb in holes(f):
        if za > FRONT + 0.05:
            m.span(a, b, y - deep, y - 0.05, FRONT - 0.03, FRONT, 'Paint', CUT); m.span(a, b, y - 0.05, y + 0.012, FRONT - 0.05, FRONT + 0.03, 'Steel', '#8d929c')
        for s in (a, b):  # a steel lining
            m.span(s - 0.03, s + 0.03, y - deep, y + 0.006, za, zb, 'Steel', '#6d727c')


def pipes(m, y, x0, x1, z, rs, cols, clamp=2.6):
    for i, (r, c) in enumerate(zip(rs, cols)):
        yy = y - sum(rs[:i]) * 2 - r - 0.03 * i
        m.pipe([(x0, yy, z), (x1, yy, z)], r, 'Paint', c, seg=12)
        n = int((x1 - x0) / clamp)
        for k in range(n + 1):
            m.cyl(spot(x0 + (k + 0.5) * (x1 - x0) / (n + 1), yy, z), r * 1.22, 0.09, 'Steel', '#7c818b', rot=(0, 90, 0), seg=12)


def crate(m, x, h, z, s, col='#8a6a3f', words=None, turned=0):
    keep = m.place
    m.place = Matrix.Translation(spot(x, h, z)) @ turn(z=turned)
    m.box((0, 0, s / 2), (s * 0.94, s * 0.94, s * 0.94), 'Wood', shade(col, 0.8))
    for a in (-1, 1):
        for b in (-1, 1):
            m.box((a * s * 0.45, b * s * 0.45, s / 2), (s * 0.12, s * 0.12, s), 'Wood', col, 0.008)
            m.box((0, a * s * 0.45, s / 2 + b * s * 0.44), (s * 0.8, s * 0.11, s * 0.12), 'Wood', col, 0.008)
            m.box((a * s * 0.45, 0, s / 2 + b * s * 0.44), (s * 0.11, s * 0.8, s * 0.12), 'Wood', col, 0.008)
    if words:
        for i, w in enumerate(words):
            m.text(w, (0, s * 0.478, s * (0.62 - 0.17 * i)), s * 0.13, 'Paint', '#1c1510', 0.004, rot=(90, 0, 180))
    m.place = keep


def barrel(m, x, h, z, col, r=0.29, tall=0.88, sign=None):
    m.lathe([(r * 0.95, 0), (r, 0.02), (r, tall * 0.32), (r * 1.05, tall * 0.34), (r, tall * 0.36), (r, tall * 0.65), (r * 1.05, tall * 0.67), (r, tall * 0.69), (r, tall - 0.02), (r * 0.95, tall), (r * 0.9, tall - 0.03), (0, tall - 0.03)], 'Paint', col, spot(x, h, z), seg=24)
    if sign:
        m.disc(x, h + tall * 0.5, z - r - 0.002, r * 0.42, 0.012, 'Paint', sign, seg=20)


def frame(m, x, h, z, w, t, col, inner, lines=(), ink='#22242a', size=0.1, title=None):
    """A poster in a frame, on the back wall."""
    m.block(x, h, z - 0.02, w + 0.1, t + 0.1, 0.05, 'Wood', col, 0.012)
    m.block(x, h, z - 0.05, w, t, 0.02, 'Paint', inner)
    n = len(lines)
    for i, l in enumerate(lines):
        m.sign(l, x, h + (n / 2 - i - 0.5) * size * 1.45, z - 0.06, size, 'Paint', ink, 0.004)


def wall(m, f, col, low, mat='Wall', panels=2.2, y1=None, split=1.15, doors=True):
    """The back wall: upright panels, a darker foot, and an opening behind every henchmen's door."""
    y = f * PITCH
    top = y + HIGH if y1 is None else y1
    gaps = sorted((x - 0.85, x + 0.85) for g, kind, x in slots() if g == f and kind == 'H')
    x = -HALF
    for a, b in gaps + [(HALF, HALF)]:
        n = max(1, int(round((a - x) / panels)))
        for i in range(n):
            p, q = x + (a - x) * i / n, x + (a - x) * (i + 1) / n
            k = 0.94 + 0.12 * ((i * 7 + f * 3) % 5) / 4
            m.span(p + 0.02, q - 0.02, y + split, top, BACK, BACK + 0.12, mat, shade(col, k), 0.02)
            m.span(p + 0.02, q - 0.02, y, y + split - 0.03, BACK - 0.05, BACK + 0.12, 'Paint', shade(low, k), 0.02)
        x = b
    m.span(-HALF, HALF, y, top, BACK + 0.12, BACK + 0.2, 'Wall', '#1b1c20')
    for a, b in gaps:
        m.span(a, b, y + 2.55, top, BACK, BACK + 0.12, mat, col, 0.02)
        # The corridor behind.
        for p in (a, b): m.span(p - 0.1, p + 0.02 if p == b else p, y, y + 2.6, BACK, BACK + 1.6, 'Wall', '#6c6f78')
        m.span(a, b, y - 0.02, y, BACK - 0.05, BACK + 1.6, 'Deck', '#5a5d66'); m.span(a, b, y, y + 2.6, BACK + 1.6, BACK + 1.7, 'Paint', '#7d3b2a')
        m.span(a - 0.14, a, y, y + 2.68, BACK - 0.09, BACK + 0.05, 'Steel', '#9097a3', 0.015); m.span(b, b + 0.14, y, y + 2.68, BACK - 0.09, BACK + 0.05, 'Steel', '#9097a3', 0.015)
        m.span(a - 0.14, b + 0.14, y + 2.55, y + 2.72, BACK - 0.11, BACK + 0.05, 'Steel', '#9097a3', 0.015)
        m.block((a + b) / 2, y + 2.86, BACK - 0.05, 0.9, 0.2, 0.08, 'Glow', '#ff5a30'); m.sign('STAFF', (a + b) / 2, y + 2.86, BACK - 0.095, 0.15, 'Paint', '#1a0b06', 0.004)
        LAMPS.append((tuple(spot((a + b) / 2, y + 2.5, BACK + 0.8)), 0.9, 0.9, 26, rgb('#ffb070'), (0, 0, -1)))
    for s in (-1, 1): m.span(s * HALF, s * (HALF + 0.12), y - 0.7, top + 0.05, FRONT, BACK + 0.2, 'Wall', shade(col, 0.8))


def rails(m, f, x0, x1, z=2.6, col='#c9ccd3'):
    y = f * PITCH
    for h in (0.5, 1.0): m.pipe([(x0, y + h, z), (x1, y + h, z)], 0.025, 'Steel', col, seg=8)
    n = max(1, int((x1 - x0) / 1.5))
    for i in range(n + 1): m.post(x0 + (x1 - x0) * i / n, y, y + 1.0, z, 0.03, 'Steel', col, seg=8)


# ---------------------------------------------------------------- the five floors

def Dock(m):
    y = 0.0
    slab(m, 0, 'Deck', '#7f8c92', x0=-14.3)
    wall(m, 0, '#5f7f88', '#2e4c56')
    m.sign('DOCK', -10.4, 2.9, BACK - 0.005, 0.62, 'Paint', '#d8e6e6'); m.sign('0', -12.6, 2.9, BACK - 0.005, 1.7, 'Paint', '#e8b020')
    # The pool where the hero's little submarine lies: a cave out to the sea.
    for x0, x1, h0, h1 in ((-21.6, -HALF - 0.1, 3.2, 4.3),): m.span(x0, x1, h0, h1, FRONT, BACK, 'Rock', '#4b4a4e')
    m.span(-14.4, -14.25, -3.6, -0.02, FRONT, BACK, 'Wall', '#57666a')
    m.stripes(-14.3, -13.7, 0, FRONT + 0.05, BACK - 0.1, wide=0.6)
    for z in (0.4, 2.8):
        m.post(-14.0, 0, 0.4, z, 0.13, 'Steel', '#8a8f99', bevel=0.02); m.post(-14.0, 0.4, 0.5, z, 0.2, 'Steel', '#8a8f99', bevel=0.02)
    m.block(-17.8, 3.12, 1.4, 1.5, 0.12, 0.4, 'Paint', '#2a2c33', 0.02); m.block(-17.8, 3.05, 1.4, 1.36, 0.03, 0.26, 'Glow', '#ffd9a0'); lamp(-17.8, 2.98, 1.4, 1.4, 0.4, 90, '#ffcf98')
    # Goods.
    crate(m, -11.4, 0, 2.6, 1.15, words=('DEFINITELY', 'NOT A LASER', 'PART 3 OF 7')); crate(m, -11.0, 1.16, 2.75, 0.75, '#7a5c37', turned=14)
    crate(m, -9.9, 0, 3.1, 0.85, '#94713f', turned=-8, words=('SHARK', 'SNACKS'))
    for i, c in enumerate(('#b33a2c', '#b33a2c', '#c9a02c')): barrel(m, 3.5 + i * 0.66, 0, 3.3 - (i % 2) * 0.25, c, sign='#e9e4d6')
    # A torpedo on its trolley.
    m.lathe([(0.0, -1.5), (0.16, -1.42), (0.27, -1.2), (0.3, -0.9), (0.3, 1.0), (0.2, 1.35), (0.08, 1.5)], 'Shine', '#c7c0a8', spot(10.6, 0.85, 3.0), rot=(0, 90, 0), seg=28)
    for s in (0, 90): m.block(9.15, 0.85, 3.0, 0.3, 0.06 if s else 0.8, 0.8 if s else 0.04, 'Paint', '#a33327')
    for dx in (-0.8, 0.8): m.block(10.6 + dx, 0.38, 3.0, 0.12, 0.4, 0.62, 'Paint', '#e0a91e', 0.02); m.cyl(spot(10.6 + dx, 0.1, 2.72), 0.1, 0.08, 'Leather', '#111114', rot=(90, 0, 0), seg=16)
    m.block(10.6, 0.2, 3.0, 2.2, 0.08, 0.5, 'Paint', '#e0a91e', 0.02)
    # Over the shark tank.
    m.stripes(-SHARKS / 2 - 0.35, -SHARKS / 2 - 0.04, 0, -1.4, 1.7, wide=0.31); m.stripes(SHARKS / 2 + 0.04, SHARKS / 2 + 0.35, 0, -1.4, 1.7, wide=0.31)
    frame(m, 0, 2.6, BACK, 2.3, 1.1, '#caa02a', '#f1c52f', ('PLEASE DO NOT', 'FEED THE SHARKS', '(we do that)'), size=0.2)
    rails(m, 0, -2.6, 2.6, 2.3, '#e0b030')
    pipes(m, 4.25, -HALF, HALF, 3.75, (0.13, 0.08, 0.08), ('#3f6a74', '#a8492f', '#8b8f98'))
    for x in (-11.2, -3.6, 3.6, 11): strip(m, x, 4.2, 1.1, 3.0, '#cdf1ff', 300)
    # A crane.
    m.span(-14, 14, 4.0, 4.2, 2.3, 2.5, 'Paint', '#d79f1d', 0.02); m.span(7.2, 7.9, 3.75, 4.02, 2.15, 2.65, 'Paint', '#33353c', 0.03)
    m.pipe([(7.55, 3.8, 2.4), (7.55, 2.55, 2.4)], 0.02, 'Steel', '#a0a5ad', seg=6); m.ring(spot(7.55, 2.4, 2.4), 0.13, 0.035, 'Steel', '#c9932a', rot=(90, 0, 0), arc=290)
    # The shark tank, cut open.
    m.part = 'Tank'
    m.span(-6.4, 6.4, -3.75, -3.6, FRONT, 3.2, 'Rock', '#2f6f78'); m.span(-6.4, 6.4, -3.6, -0.7, 3.2, 3.35, 'Wall', '#3c8a95')
    for s in (-1, 1): m.span(s * 6.4, s * 6.55, -3.75, -0.7, FRONT, 3.35, 'Wall', '#3c8a95')
    r = np.random.default_rng(5)
    for i in range(16):
        x, z, s = r.uniform(-6, 6), r.uniform(-0.8, 2.8), r.uniform(0.12, 0.42)
        m.ball(spot(x, -3.6 + s * 0.3, z), (s, s * 0.8, s * 0.6), 'Rock', mix('#3b6a6c', '#8a7a62', r.random()), seg=10)
    for i in range(9):
        x, z = r.uniform(-6, 6), r.uniform(1.0, 3.0)
        m.pipe([(x + 0.16 * math.sin(k * 1.3 + i), -3.6 + k * 0.28, z) for k in range(6)], [0.05 - 0.007 * k for k in range(6)], 'Paint', '#2f8f5b', seg=6, smooth_path=3)
    # Somebody didn't make it.
    m.ball(spot(4.4, -3.42, 0.4), (0.13, 0.15, 0.15), 'Paint', '#e9e2cf', seg=14); m.block(4.4, -3.52, 0.28, 0.16, 0.08, 0.1, 'Paint', '#e9e2cf', 0.02)
    for s in (-1, 1): m.ball(spot(4.4 + s * 0.05, -3.4, 0.27), 0.035, 'Paint', '#141414', seg=8)
    m.lathe([(0.2, 0), (0.2, 0.015), (0.11, 0.02), (0.1, 0.14), (0, 0.15)], 'Suit', '#23252b', spot(4.4, -3.3, 0.4), seg=20, rot=(8, 6, 0))
    for x in (-4.5, 4.5): lamp(x, -0.95, 1.2, 2.2, 1.6, 120, '#35d8e8')
    lamp(0, -3.4, 0.6, 7, 1.4, 40, '#26c6c6', (0, 0, 1))


def Canteen(m):
    y = PITCH
    slab(m, 1, 'Check', '#e8dcc0')
    wall(m, 1, '#d9b86a', '#8d4a2c', 'Plaster')
    m.sign('CANTEEN', 8.9, y + 2.7, BACK - 0.005, 0.5, 'Paint', '#7a2f1d'); m.sign('1', 13.1, y + 2.9, BACK - 0.005, 1.7, 'Paint', '#7a2f1d')
    frame(m, -10.6, y + 2.45, BACK, 2.1, 1.3, '#5a3a20', '#f3efe2', ('DAYS SINCE', 'LAST INTRUDER', '0'), ink='#a8261b', size=0.24)
    m.sign('EMPLOYEE OF THE MONTH', 5.4, y + 2.35, BACK - 0.005, 0.17, 'Paint', '#7a2f1d')
    for i in range(3):  # the same henchman three times
        x = 4.55 + i * 0.85
        frame(m, x, y + 2.85, BACK, 0.56, 0.66, '#c99a2e', '#8fb0b8')
        m.disc(x, y + 2.88, BACK - 0.075, 0.16, 0.03, 'Paint', '#e9ebee', seg=20); m.block(x, y + 2.85, BACK - 0.1, 0.25, 0.09, 0.02, 'Shine', '#15171c', 0.01); m.block(x, y + 2.62, BACK - 0.075, 0.36, 0.17, 0.02, 'Paint', '#d9881c', 0.02)
    # The counter, with what's for lunch.
    m.span(-5.6, -1.7, y, y + 0.95, 3.2, 3.9, 'Steel', '#aab0ba', 0.02); m.span(-5.7, -1.6, y + 0.95, y + 1.02, 3.1, 3.95, 'Steel', '#d5dae2', 0.015)
    for i, c in enumerate(('#7a4a22', '#4d8a2f', '#d8c06a', '#b03a2a')):
        m.block(-5.0 + i * 0.92, y + 1.04, 3.5, 0.7, 0.05, 0.5, 'Steel', '#8d929c', 0.01); m.ball(spot(-5.0 + i * 0.92, y + 1.05, 3.5), (0.3, 0.2, 0.09), 'Paint', c, seg=14)
    m.lathe([(0.24, 0), (0.27, 0.42), (0.25, 0.44)], 'Steel', '#c7ccd4', spot(-1.95, y + 1.02, 3.5), seg=24); m.span(-5.7, -1.6, y + 1.95, y + 2.02, 3.3, 3.9, 'Steel', '#d5dae2', 0.01)
    frame(m, -3.6, y + 2.42, BACK, 2.6, 0.42, '#20201f', '#22251f', ('TODAY: FISH', ), ink='#f3efe2', size=0.24)
    for x in (-5.4, -1.9): m.post(x, y + 1.0, y + 1.98, 3.75, 0.02, 'Steel', '#c7ccd4', seg=8)
    # Tables.
    for tx in (-9.4, 3.6, 10.2):
        m.block(tx, y + 0.74, 2.7, 1.9, 0.06, 0.8, 'Paint', '#e9e4d6', 0.02); m.block(tx, y + 0.72, 2.7, 1.94, 0.03, 0.84, 'Steel', '#9aa0aa', 0.01)
        for s in (-0.75, 0.75): m.post(tx + s, y, y + 0.72, 2.7, 0.035, 'Steel', '#9aa0aa', seg=10); m.block(tx + s, y + 0.02, 2.7, 0.08, 0.04, 0.7, 'Steel', '#9aa0aa', 0.01)
        for s in (-0.55, 0.55):
            m.post(tx + s, y, y + 0.45, 2.05, 0.03, 'Steel', '#9aa0aa', seg=8); m.cyl(spot(tx + s, y + 0.47, 2.05), 0.19, 0.06, 'Leather', '#b3372a', seg=20, bevel=0.015)
        m.lathe([(0.035, 0), (0.045, 0.1), (0.04, 0.1), (0.03, 0.01)], 'Shine', '#f2f2ee', spot(tx - 0.3, y + 0.77, 2.6), seg=16); m.cyl(spot(tx + 0.35, y + 0.78, 2.6), 0.13, 0.015, 'Shine', '#f2f2ee', seg=20)
        m.ball(spot(tx + 0.35, y + 0.8, 2.6), (0.08, 0.05, 0.03), 'Paint', '#c98d3f', seg=10)
    # Two machines: coffee, and helmets.
    for x, c, w in ((-12.3, '#a22c22', 'COFFEE'), (12.6, '#24576e', 'SNACKS')):
        m.span(x - 0.55, x + 0.55, y, y + 2.1, 3.3, 4.1, 'Paint', c, 0.04); m.span(x - 0.45, x + 0.45, y + 1.7, y + 1.98, 3.27, 3.32, 'Glow', '#fff0c8'); m.sign(w, x, y + 1.84, 3.262, 0.15, 'Paint', '#3a120c', 0.003)
        m.span(x - 0.42, x + 0.2, y + 0.75, y + 1.55, 3.28, 3.32, 'Shine', '#10141a', 0.01)
        for r in range(3):
            for q in range(4): m.block(x - 0.33 + q * 0.145, y + 0.88 + r * 0.25, 3.27, 0.09, 0.14, 0.03, 'Paint', ('#e0b030', '#c94a34', '#4d9a5a', '#d8d4c8')[(q + r) % 4], 0.008)
        lamp(x, y + 1.84, 3.1, 0.8, 0.25, 10, '#ffe0a0', (0, 1, 0))
    for x in (-10.6, -3.6, 3.6, 10.6):  # hanging lamps
        m.pipe([(x, y + HIGH, 1.5), (x, y + 3.5, 1.5)], 0.015, 'Paint', '#222222', seg=6); m.lathe([(0.04, 0.32), (0.1, 0.3), (0.42, 0.04), (0.44, 0.0), (0.4, 0.02), (0.08, 0.25)], 'Paint', '#b3372a', spot(x, y + 3.2, 1.5), seg=28)
        m.ball(spot(x, y + 3.25, 1.5), 0.11, 'Glow', '#ffe2ac', seg=14); lamp(x, y + 3.12, 1.5, 0.9, 0.9, 330, '#ffdba8')
    pipes(m, y + 4.25, -HALF, HALF, 3.8, (0.1, 0.1), ('#c9bfa8', '#b3372a'))


def Laboratory(m):
    y = 2 * PITCH
    slab(m, 2, 'Deck', '#c9d6d2')
    wall(m, 2, '#cfdad8', '#4f8f86', 'Paint')
    m.sign('LABORATORY', -10.6, y + 3.1, BACK - 0.005, 0.42, 'Paint', '#2b6a60'); m.sign('2', -13.2, y + 2.9, BACK - 0.005, 1.7, 'Paint', '#2b6a60')
    # Vats of something green. One of them is occupied.
    for i, x in enumerate((-1.75, 0.0, 1.75)):
        m.cyl(spot(x, y + 0.2, 3.2), 0.62, 0.4, 'Steel', '#7c848e', seg=32, bevel=0.03); m.cyl(spot(x, y + 2.75, 3.2), 0.62, 0.3, 'Steel', '#7c848e', seg=32, bevel=0.03)
        m.cyl(spot(x, y + 1.5, 3.2), 0.53, 2.2, 'Glow', shade('#48e07a', 0.23), seg=32)
        m.pipe([(x, y + 2.9, 3.2), (x, y + 3.6, 3.2), (x, y + 4.2, 3.6)], 0.09, 'Paint', '#4f8f86', seg=10, smooth_path=4)
        LAMPS.append((tuple(spot(x, y + 1.5, 2.55)), 0.9, 1.9, 34, rgb('#4cff8c'), (0, 1, 0)))
    r = np.random.default_rng(2)
    for x in (-1.75, 0.0, 1.75):
        for _ in range(9):
            a, h = r.uniform(-1.1, 1.1), r.uniform(0.6, 2.4); m.ball(spot(x + 0.52 * math.sin(a), y + h, 3.2 - 0.53 * math.cos(a)), r.uniform(0.02, 0.05), 'Glow', '#c9ffd8', seg=8)
    for k in range(4):  # tentacles against the glass
        a0 = -0.8 + k * 0.5
        m.pipe([(0.545 * math.sin(a0 + 0.25 * math.sin(j * 0.9 + k)), y + 0.5 + j * 0.2 * (1 + 0.2 * k), 3.2 - 0.55 * math.cos(a0 + 0.25 * math.sin(j * 0.9 + k))) for j in range(8)], [0.085 - 0.009 * j for j in range(8)], 'Shine', '#5b2f6e', seg=8, smooth_path=3)
    # The plan.
    m.span(-7.0, -4.35, y + 1.35, y + 3.15, BACK - 0.08, BACK - 0.02, 'Wood', '#6a4b2a', 0.015); m.span(-6.9, -4.45, y + 1.45, y + 3.05, BACK - 0.1, BACK - 0.05, 'Paint', '#1f3a33')
    for i, l in enumerate(('THE PLAN', '1. BUILD LASER', '2. GIVE SPEECH', '3. FIRE LASER', '(NOT 3 BEFORE 2!!)')): m.sign(l, -5.68, y + 2.86 - i * 0.29, BACK - 0.105, 0.2 if i else 0.24, 'Paint', '#eef4ee' if i < 4 else '#f0c0b0', 0.003)
    # Benches, bottles, a microscope and an electric thing.
    for x0, x1 in ((-12.6, -9.0), (4.2, 5.6), (8.6, 12.4)):
        m.span(x0, x1, y + 0.86, y + 0.93, 2.7, 3.7, 'Shine', '#e9eef0', 0.015); m.span(x0 + 0.08, x1 - 0.08, y + 0.05, y + 0.86, 2.85, 3.6, 'Paint', '#8fb3ae', 0.015)
        for i in range(int((x1 - x0) / 0.6)): m.span(x0 + 0.14 + i * 0.6, x0 + 0.66 + i * 0.6, y + 0.14, y + 0.8, 2.83, 2.86, 'Paint', '#a9c9c4', 0.008); m.block(x0 + 0.4 + i * 0.6, y + 0.7, 2.82, 0.16, 0.02, 0.02, 'Steel', '#7c848e')
    glass = ('#ff7a3c', '#6fe3ff', '#ffe14a', '#c77dff', '#6dff8d')
    for i in range(13):
        x = (-12.3 + i * 0.42) if i < 7 else (9.0 + (i - 7) * 0.45)
        z, c = 3.0 + 0.3 * (i % 2), glass[i % 5]
        if i % 3 == 0: m.lathe([(0.02, 0), (0.12, 0.01), (0.125, 0.04), (0.035, 0.2), (0.03, 0.3), (0.045, 0.31)], 'Shine', c, spot(x, y + 0.93, z), seg=18)
        elif i % 3 == 1: m.lathe([(0.06, 0), (0.1, 0.05), (0.1, 0.12), (0.03, 0.19), (0.03, 0.27), (0.04, 0.28)], 'Shine', c, spot(x, y + 0.93, z), seg=18)
        else: m.cyl(spot(x, y + 1.02, z), 0.055, 0.18, 'Shine', c, seg=16)
    m.block(-9.5, y + 0.96, 3.1, 0.3, 0.05, 0.34, 'Paint', '#23262c', 0.01); m.pipe([(-9.5, y + 0.97, 3.25), (-9.48, y + 1.3, 3.28), (-9.5, y + 1.42, 3.1)], 0.035, 'Paint', '#e8ebee', seg=10, smooth_path=4); m.cyl(spot(-9.5, y + 1.36, 3.02), 0.035, 0.34, 'Paint', '#23262c', rot=(25, 0, 0), seg=14)
    for x in (4.55, 5.25):
        m.lathe([(0.2, 0), (0.2, 0.06), (0.05, 0.1), (0.05, 0.95)], 'Steel', '#7c848e', spot(x, y + 0.93, 3.2), seg=20)
        for k in range(7): m.ring(spot(x, y + 1.12 + k * 0.1, 3.2), 0.1, 0.028, 'Steel', '#c1703a', seg=18, sides=6)
        m.ball(spot(x, y + 1.98, 3.2), 0.15, 'Steel', '#dfe4ea', seg=20)
    # Shelves of jars.
    for h in (1.9, 2.5):
        m.span(8.8, 12.2, y + h, y + h + 0.04, 3.8, 4.15, 'Steel', '#9aa3ac')
        for i in range(8): m.cyl(spot(9.05 + i * 0.41, y + h + 0.17, 3.98), 0.1, 0.26, 'Shine', mix(glass[(i + int(h * 5)) % 5], '#dfe8e6', 0.55), seg=16, bevel=0.02)
    m.sign('NO EATING. NO EVIL LAUGHING', 10.5, y + 3.15, BACK - 0.005, 0.17, 'Paint', '#b33a2c')
    for x in (-11.0, -3.8, 3.8, 11.0): strip(m, x, y + 4.2, 1.2, 3.2, '#f2fff9', 230, 0.4, '#c9d6d2')
    pipes(m, y + 4.25, -HALF, HALF, 3.85, (0.07, 0.07), ('#cfdad8', '#4f8f86'))


def Engine(m):
    y = 3 * PITCH
    slab(m, 3, 'Deck', '#6f625a')
    wall(m, 3, '#6d4a3b', '#33251f')
    m.sign('ENGINE ROOM', 10.3, y + 3.1, BACK - 0.005, 0.44, 'Paint', '#ffb45a'); m.sign('3', 13.2, y + 2.9, BACK - 0.005, 1.7, 'Paint', '#ffb45a')
    # A furnace of lava, seen through three windows.
    for x in (-2.0, 0.0, 2.0):
        m.disc(x, y + 1.7, BACK - 0.08, 0.78, 0.18, 'Steel', '#4a4744', seg=36, bevel=0.03); m.disc(x, y + 1.7, BACK - 0.16, 0.6, 0.05, 'Glow', '#ff6a18', seg=36)
        for k in range(10):
            a = k * math.pi / 5; m.disc(x + 0.69 * math.cos(a), y + 1.7 + 0.69 * math.sin(a), BACK - 0.18, 0.035, 0.03, 'Steel', '#a7a29a', seg=8)
        for s in (-0.22, 0.22): m.block(x + s, y + 1.7, BACK - 0.2, 0.045, 1.2, 0.04, 'Steel', '#38342f')
        LAMPS.append((tuple(spot(x, y + 1.7, BACK - 0.35)), 1.1, 1.1, 120, rgb('#ff6a1e'), (0, 1, 0)))
    m.sign('CAUTION: ACTUAL VOLCANO', 0, y + 3.0, BACK - 0.005, 0.24, 'Paint', '#ffcf6a')
    # Boilers.
    for x in (-11.6, -9.9):
        m.lathe([(0.0, 0.0), (0.5, 0.02), (0.72, 0.2), (0.74, 0.4), (0.74, 2.2), (0.68, 2.5), (0.4, 2.75), (0, 2.82)], 'Steel', '#b5673a', spot(x, y + 0.25, 3.2), seg=36)
        for h in (0.55, 1.4, 2.25): m.ring(spot(x, y + 0.25 + h, 3.2), 0.745, 0.03, 'Steel', '#7d4526', seg=36, sides=6)
        m.disc(x, y + 1.65, 2.44, 0.2, 0.06, 'Shine', '#efe9da', seg=28); m.ring(spot(x, y + 1.65, 2.41), 0.2, 0.025, 'Gold', '#c9932a', rot=(90, 0, 0)); m.block(x + 0.05, y + 1.69, 2.4, 0.03, 0.14, 0.01, 'Paint', '#b3271c', rot=(0, 40, 0))
        for a in (-0.4, 0.4): m.post(x + a, y, y + 0.4, 3.0, 0.05, 'Steel', '#4a4744', seg=10)
        m.pipe([(x, y + 3.0, 3.2), (x, y + 3.7, 3.2), (x + 0.5, y + 4.0, 3.3), (x + 1.2, y + 4.0, 3.4)], 0.12, 'Steel', '#8d6a4a', seg=12, smooth_path=5)
    # Cogs.
    def cog(x, h, z, r, teeth, col, turned=0.0):
        out = []
        for i in range(teeth * 4):
            a = (i + 0.5) / (teeth * 4) * 2 * math.pi + turned
            q = r if i % 4 in (0, 1) else r * 0.84
            out.append((q * math.cos(a), q * math.sin(a)))
        m.slab(out, 0.16, 'Steel', col, Matrix.Translation(spot(x, h, z)) @ turn(90, 0, 0), 0.01)
        m.disc(x, h, z - 0.2, r * 0.26, 0.14, 'Steel', '#c9a04a', seg=20, bevel=0.015)
        for k in range(5): a = k * 1.2566 + turned; m.disc(x + 0.55 * r * math.cos(a), h + 0.55 * r * math.sin(a), z - 0.165, r * 0.14, 0.012, 'Paint', '#191512', seg=16)
    cog(5.0, y + 1.9, 3.95, 1.0, 14, '#8a6a4a'); cog(6.55, y + 2.75, 3.85, 0.72, 10, '#a58352', 0.12); cog(4.0, y + 3.1, 3.8, 0.5, 8, '#7a7470', 0.3)
    # A valve wall.
    for i in range(5):
        x = 9.0 + i * 0.75
        m.pipe([(x, y, 3.8), (x, y + 2.8, 3.8)], 0.08, 'Paint', ('#a8492f', '#7c818b', '#c9932a')[i % 3], seg=12)
        h = 1.0 + 0.35 * (i % 3); m.ring(spot(x, y + h, 3.6), 0.17, 0.025, 'Paint', '#c2281c', rot=(90, 0, 0), seg=24, sides=8); m.disc(x, y + h, 3.62, 0.05, 0.08, 'Steel', '#8a8580', seg=12)
        for k in range(3): a = k * math.pi / 3; m.block(x, y + h, 3.6, 0.32, 0.025, 0.02, 'Paint', '#c2281c', rot=(0, math.degrees(a), 0))
    barrel(m, -6.2, y, 3.4, '#4a4744', sign='#e8b020'); barrel(m, -5.5, y, 3.6, '#4a4744', sign='#e8b020')
    rails(m, 3, -4.4, 3.2, 2.5, '#d79f1d')
    pipes(m, y + 4.25, -HALF, HALF, 3.7, (0.16, 0.1, 0.1), ('#8d6a4a', '#a8492f', '#5e5a55'))
    for x in (-11.0, -3.7, 3.7, 11.0):
        strip(m, x, y + 4.2, 1.1, 2.2, '#ffcf9a', 260, 0.25, '#2a221d')


def Control(m):
    y = 4 * PITCH
    slab(m, 4, 'Deck', '#4d4a63')
    wall(m, 4, '#474464', '#24223a', 'Paint', y1=y + HIGH)
    m.sign('CONTROL ROOM', -10.6, y + 3.0, BACK - 0.005, 0.38, 'Paint', '#ffcf6a'); m.sign('4', -13.2, y + 2.9, BACK - 0.005, 1.7, 'Paint', '#ffcf6a')
    # The world, and what is to become of it.
    m.span(-2.35, 2.35, y + 1.25, y + 3.75, BACK - 0.12, BACK, 'Paint', '#15141f', 0.03); m.picture(-2.2, 2.2, y + 1.4, y + 3.6, BACK - 0.13, 'Screen', '#ffffff')
    LAMPS.append((tuple(spot(0, y + 2.5, BACK - 0.3)), 4.0, 2.0, 60, rgb('#5a8cff'), (0, 1, 0)))
    # Desks with buttons.
    for x0, x1 in ((-12.4, -9.3), (-5.6, -2.8), (2.7, 4.9)):
        prof = [(3.0, 0.0), (3.7, 0.0), (3.7, 1.0), (3.5, 1.05), (3.02, 0.82)]
        bm = bmesh.new(); a = [bm.verts.new(spot(x0, y + h, z)) for z, h in prof]; b = [bm.verts.new(spot(x1, y + h, z)) for z, h in prof]
        n = len(prof); bm.faces.new(a); bm.faces.new(list(reversed(b)))
        for i in range(n): bm.faces.new((a[i], b[i], b[(i + 1) % n], a[(i + 1) % n]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Paint', '#6a668c', smooth=1)
        r = np.random.default_rng(int(x0 * 10) + 200)
        for i in range(int((x1 - x0) / 0.16)):
            for k in range(3):
                if r.random() < 0.75:
                    c = ('#ff4a3a', '#ffd24a', '#5ad0ff', '#7dff8a', '#d8d8e8')[r.integers(5)]
                    t = 0.18 + k * 0.28; m.block(x0 + 0.12 + i * 0.16, y + 0.82 + 0.23 * t + 0.012, 3.02 + 0.48 * t, 0.08, 0.03, 0.07, 'Glow' if r.random() < 0.6 else 'Paint', shade(c, 0.75), rot=(25, 0, 0))
        for i in range(int((x1 - x0) / 1.4)):  # a chair for whoever isn't there
            x = x0 + 0.8 + i * 1.4
            m.post(x, y, y + 0.45, 2.45, 0.035, 'Steel', '#8d929c', seg=10); m.cyl(spot(x, y + 0.03, 2.45), 0.22, 0.05, 'Steel', '#8d929c', seg=20); m.block(x, y + 0.5, 2.45, 0.46, 0.09, 0.44, 'Leather', '#8c2f3f', 0.03); m.block(x, y + 0.85, 2.24, 0.44, 0.55, 0.07, 'Leather', '#8c2f3f', 0.03)
    # Servers.
    for i in range(3):
        x = 5.55 + i * 0.68
        m.span(x - 0.31, x + 0.31, y, y + 2.3, 3.5, 4.15, 'Paint', '#1d1c2a', 0.02)
        r = np.random.default_rng(i + 4)
        for k in range(12):
            for q in range(4):
                if r.random() < 0.55: m.block(x - 0.2 + q * 0.13, y + 0.25 + k * 0.165, 3.49, 0.05, 0.03, 0.02, 'Glow', ('#5ad0ff', '#ff5a4a', '#7dff8a')[r.integers(3)])
    for x in (-10.8, -3.8, 3.2): strip(m, x, y + 4.2, 1.2, 3.0, '#c4ccff', 280, 0.3, '#24223a')
    pipes(m, y + 4.25, -HALF, 7.4, 3.85, (0.08, 0.08), ('#6a668c', '#8c2f3f'))
    # A red carpet up to the stage, and the stage.
    m.span(STAGE - 1.6, HALF, y, y + 0.012, -0.75, 0.75, 'Fabric', '#a81f2a'); m.span(STAGE - 1.6, HALF, y, y + 0.014, -0.82, -0.75, 'Fabric', '#d8a93a'); m.span(STAGE - 1.6, HALF, y, y + 0.014, 0.75, 0.82, 'Fabric', '#d8a93a')
    for k in range(3):
        m.span(9.3, HALF, y + 0.2 * k, y + 0.2 * (k + 1), 0.85 + 0.12 * k, BACK, 'Shine', '#2a2740', 0.012)
        m.span(9.28, HALF, y + 0.2 * (k + 1) - 0.035, y + 0.2 * (k + 1) + 0.004, 0.835 + 0.12 * k, 0.86 + 0.12 * k, 'Glow', '#c9283a')
    # Banners.
    for x in (9.15, 14.75):
        m.span(x - 0.5, x + 0.5, y + 2.0, y + 6.6, BACK - 0.14, BACK - 0.1, 'Fabric', '#a81f2a'); m.span(x - 0.5, x + 0.5, y + 1.92, y + 2.0, BACK - 0.15, BACK - 0.09, 'Gold', '#d8a93a')
        m.disc(x, y + 4.6, BACK - 0.15, 0.36, 0.02, 'Paint', '#f3ead2', seg=32); emblem(m, x, y + 4.6, BACK - 0.17, 0.27)
    lamp(9.6, y + 5.6, 0.2, 1.2, 1.2, 330, '#fff0d8', (-0.45, -0.25, -1)); lamp(14.2, y + 6.0, -0.6, 1.4, 1.4, 300, '#ff5a6a', (0.45, -0.3, -1)); lamp(12.0, y + 0.4, 3.9, 3.0, 0.5, 90, '#ff3a5a', (0, 0, 1))


def emblem(m, x, h, z, s, col='#1a1420'):
    """The villain's sign: a cat with crossed lasers."""
    m.ball(spot(x, h, z), (s * 0.62, 0.02, s * 0.52), 'Paint', col, seg=24)
    for k in (-1, 1):
        m.slab([(-0.24 * s, 0), (0.24 * s, 0), (0.05 * s * k, 0.52 * s)], 0.02, 'Paint', col, Matrix.Translation(spot(x + k * s * 0.34, h + s * 0.3, z + 0.01)) @ turn(90, 0, 180))
        m.ball(spot(x + k * s * 0.24, h + s * 0.08, z - 0.015), (s * 0.13, 0.015, s * 0.09), 'Glow', '#ff3030', seg=12)
        m.block(x, h - s * 0.72, z, s * 1.7, s * 0.1, 0.02, 'Paint', col, rot=(0, k * 22, 0))


def Submarine(m):
    """How the hero got in. Nobody noticed the periscope."""
    m.part, x, z = 'F0', -17.6, 0.7
    m.lathe([(0.0, -1.75), (0.3, -1.68), (0.52, -1.4), (0.62, -0.9), (0.62, 0.7), (0.45, 1.3), (0.2, 1.75), (0.0, 1.8)], 'Shine', '#e8b52a', spot(x, -1.0, z), rot=(0, -90, 0), seg=36)
    m.lathe([(0.3, 0), (0.3, 0.42), (0.24, 0.5), (0.0, 0.52)], 'Shine', '#e8b52a', spot(x - 0.1, -0.5, z), seg=28, size=(1.5, 1, 1)); m.pipe([(x + 0.1, 0.0, z), (x + 0.1, 0.55, z), (x + 0.28, 0.6, z)], 0.035, 'Steel', '#c7ccd4', seg=10)
    for k in (-0.75, 0.0, 0.75): m.disc(x + k, -0.78, z - 0.59, 0.13, 0.08, 'Steel', '#8d929c', seg=24); m.disc(x + k, -0.78, z - 0.635, 0.09, 0.02, 'Glow', '#ffe9b0', seg=20)
    m.pipe([(x + 1.5, -0.6, z), (-14.8, -0.35, z), (-14.05, 0.38, 0.4)], 0.018, 'Fabric', '#c9b98a', seg=6, smooth_path=5)


def Cannon(m):
    """The doomsday laser: from the stage up through the crater."""
    y, x, z = 4 * PITCH + 0.6, 11.7, 3.1
    m.part = 'F4'
    m.lathe([(1.1, 0), (1.1, 0.25), (0.92, 0.4), (0.82, 0.9), (0.82, 1.5), (0.98, 1.7), (0.98, 2.0), (0.66, 2.2), (0.62, 3.2)], 'Steel', '#b9bcc9', spot(x, y, z), seg=40)
    m.lathe([(0.62, 3.2), (0.5, 3.4), (0.42, 8.2), (0.5, 8.3), (0.5, 8.6), (0.3, 8.8), (0.12, 10.8), (0.05, 10.9)], 'Steel', '#d5d8e2', spot(x, y, z), seg=36)
    for k in range(5): m.lathe([(0.5, 0), (0.92 - k * 0.07, 0.06), (0.92 - k * 0.07, 0.16), (0.5, 0.22)], 'Steel', '#8c2f3f', spot(x, y + 3.4 + k * 0.85, z), seg=36)
    for k in range(6):
        a = k * math.pi / 3 + 0.3; m.pipe([(x + 1.02 * math.cos(a), y + 0.3, z + 1.02 * math.sin(a)), (x + 1.12 * math.cos(a), y + 1.4, z + 1.08 * math.sin(a)), (x + 0.6 * math.cos(a), y + 2.4, z + 0.6 * math.sin(a))], 0.07, 'Paint', '#d8a93a', seg=10, smooth_path=5)
    lamp(x, y + 4.6, z - 1.2, 1.0, 3.0, 60, '#ff5a78', (0, 1, 0))


# ---------------------------------------------------------------- the mountain round it

def outline(h):
    """How far left and right the mountain reaches at a height."""
    t = (TOP - h) / (TOP + 6)
    n = lambda s: 0.5 * math.sin(h * 0.9 + s) + 0.35 * math.sin(h * 2.3 + s * 2) + 0.2 * math.sin(h * 5.1 + s * 3)
    ridge = 4 * PITCH + HIGH + 1.2
    left = 8.0 - 26.4 * ((TOP - h) / (TOP - ridge)) ** 0.8 if h > ridge else -18.4 - 24 * ((ridge - h) / (ridge + 6)) ** 1.5
    return left + n(1), 15.6 + 26 * t ** 1.3 + 2.4 * min(1.0, t * 8) + n(4)


def inside(h):
    """Where the rooms are at a height, or None under the lowest."""
    if h < -3.75: return None
    if h < -0.7: return -21.6, 6.55
    if h < 3.2: return -21.6, HALF + 0.12
    if h < 4 * PITCH + HIGH: return -HALF - 0.12, HALF + 0.12
    t = (h - 4 * PITCH - HIGH) / (TOP - 4 * PITCH - HIGH)
    n = 0.18 * math.sin(h * 3.1) + 0.12 * math.sin(h * 7.7)
    return 7.6 + 1.3 * t + n, HALF + 0.12 - 0.9 * t - n


def Rock(m):
    m.part = 'Rock'
    r = np.random.default_rng(9)
    hs = sorted(set([-6.0, -4.9, -3.75, -2.7, -1.7, -0.701, -0.7, 1.2, 3.199, 3.2] + list(np.arange(4.3, 23.9, 0.95)) + [24.299, 24.3] + list(np.arange(25.0, TOP, 0.7)) + [TOP]))

    def tone(x, h):
        k = 0.5 + 0.5 * math.sin(h * 1.7 + 0.35 * math.sin(x * 0.4) + x * 0.07); j = 0.5 + 0.5 * math.sin(h * 4.3 + x * 0.21)
        c = mix(mix('#4a3d4c', '#6d5558', k), '#94674f', 0.4 * j)
        return shade(c, 0.85 + 0.3 * r.random())
    for h0, h1 in zip(hs, hs[1:]):
        if h1 - h0 < 0.01: continue
        i0, i1 = inside(h0 + 1e-4), inside(h1 - 1e-4)
        a0, b0 = outline(h0); a1, b1 = outline(h1)
        rows = [((a0, i0[0]), (a1, i1[0])), ((i0[1], b0), (i1[1], b1))] if i0 and i1 else [((a0, b0), (a1, b1))]
        for (p0, q0), (p1, q1) in rows:
            m.quad([spot(p0, h0, FRONT + 0.3), spot(q0, h0, FRONT + 0.3), spot(q1, h1, FRONT + 0.3), spot(p1, h1, FRONT + 0.3)], 'Rock', '#3a3038')  # behind the seams
            n = max(2, int(max(q0 - p0, q1 - p1) / 1.3))
            for k in range(n):
                t0, t1 = k / n, (k + 1) / n
                z = lambda x, h: FRONT + 0.0 + 0.12 * math.sin(x * 1.9 + h * 2.7) * math.sin(h * 3.3 - x)  # not quite flat
                c = [(p0 + (q0 - p0) * t0, h0), (p0 + (q0 - p0) * t1, h0), (p1 + (q1 - p1) * t1, h1), (p1 + (q1 - p1) * t0, h1)]
                m.quad([spot(x, h, z(x, h) if 0 < t < 1 else FRONT) for (x, h), t in zip(c, (t0, t1, t1, t0))], 'Rock', tone((p0 + q0) / 2 + k, h0))
        if i0 and i1:  # the inside of the crater and of the cave, going back
            for s in (0, 1):
                if h0 > 24.29 or s == 0 and h1 <= 3.21:
                    q = [spot(i0[s], h0, FRONT), spot(i0[s], h0, BACK), spot(i1[s], h1, BACK), spot(i1[s], h1, FRONT)]
                    m.quad(q if s == 0 else q[::-1], 'Rock', tone(s * 30, h0), cuts=1)
            if h0 > 24.29:
                m.quad([spot(i0[0], h0, BACK), spot(i0[1], h0, BACK), spot(i1[1], h1, BACK), spot(i1[0], h1, BACK)], 'Rock', shade(tone(11, h0), 1.5), cuts=2)
    # Between the control room's ceiling and the crater.
    y = 4 * PITCH + HIGH
    m.part = 'F4'
    m.span(-HALF - 0.12, 7.6, y, y + 0.32, FRONT, BACK + 0.2, 'Wall', '#33313f'); m.span(-HALF - 0.12, 7.6, y, y + 0.32, FRONT - 0.03, FRONT, 'Paint', CUT)
    m.part = 'Rock'
    m.quad([spot(-22, 3.2, BACK), spot(-HALF, 3.2, BACK), spot(-HALF, -4, BACK), spot(-22, -4, BACK)][::-1], 'Rock', '#4a4a55', cuts=3)
    m.span(-22, -14.3, -3.9, -3.75, FRONT, BACK, 'Rock', '#3a3a44')


def Night(m):
    """The evening behind it all. Its colours are light, not paint."""
    m.part = 'Night'
    far, w = 70, 170
    rows = [(-8, '#3a2346'), (0, '#ff9a5c'), (2.5, '#ff8a5a'), (7, '#e8607a'), (14, '#9a4a92'), (26, '#4a3488'), (45, '#1e1c54'), (100, '#0c0f30')]
    for (h0, c0), (h1, c1) in zip(rows, rows[1:]):
        m.fade([spot(-w, h0, far), spot(w, h0, far), spot(w, h1, far), spot(-w, h1, far)], (c0, c0, c1, c1))
    r = np.random.default_rng(3)
    for _ in range(90):
        x, h = r.uniform(-120, 120), r.uniform(24, 80); s = r.uniform(0.08, 0.22); m.quad([spot(x - s, h, far - 2), spot(x, h - s, far - 2), spot(x + s, h, far - 2), spot(x, h + s, far - 2)], 'Sky', '#ffffff')
    for i in range(7):  # islands on the horizon
        x, s = -120 + i * 38 + r.uniform(-8, 8), r.uniform(5, 14)
        q = [spot(x + s * 1.6 * math.cos(a), -1 + s * 0.42 * max(0, math.sin(a)) * (1 + 0.2 * math.sin(a * 5 + i)), far - 4) for a in np.linspace(0, math.pi, 14)]
        bm = bmesh.new(); bm.faces.new([bm.verts.new(p) for p in q]); m.add(bm, 'Sky', '#5a3464', smooth=0)
    # The sea: its top, and the face where it is cut.
    sea = ['#1f5470', '#2f5a78', '#7a5a78', '#d8765e', '#ffa070']
    ds = [FRONT, 6, 20, 45, far]
    for i in range(4): m.fade([spot(-w, SEA, ds[i]), spot(w, SEA, ds[i]), spot(w, SEA, ds[i + 1]), spot(-w, SEA, ds[i + 1])], (sea[i], sea[i], sea[i + 1], sea[i + 1]))
    for k in range(6):
        a, b = SEA - k * 1.1, SEA - (k + 1) * 1.1
        c, d = (mix('#2a7f9a', '#07121f', q / 6) for q in (k, k + 1))
        for x0, x1 in ((-w, outline((a + b) / 2)[0] + 1.2), (outline((a + b) / 2)[1] - 1.2, w)): m.fade([spot(x0, b, FRONT + 0.16), spot(x1, b, FRONT + 0.16), spot(x1, a, FRONT + 0.16), spot(x0, a, FRONT + 0.16)], (d, d, c, c))
    for x0, x1 in ((-w, outline(SEA)[0] + 0.3), (outline(SEA)[1] - 0.3, w)): m.span(x0, x1, SEA - 0.03, SEA + 0.02, FRONT + 0.1, FRONT + 0.15, 'Sky', '#8fd8e8')


def Clear():
    """What one can see through: the glass of the tubes between the floors, and the water."""
    m = Model('Clear'); m.part = 'Glass'
    for f in range(FLOORS - 1):
        x = TUBE if f % 2 == 0 else -TUBE
        m.lathe([(0.78, 0.1), (0.78, PITCH + 2.45), (0.66, PITCH + 2.75), (0.35, PITCH + 2.95), (0.0, PITCH + 3.0)], 'Pane', '#ffffff', spot(x, f * PITCH, 0), seg=40, caps=False)
    # The water in the cave and in the shark tank, from the front and from above.
    m.part = 'Water'
    for x0, x1, h0, h1, z in ((-21.6, -14.42, -3.75, SEA, BACK), (-6.4, 6.4, -3.6, SEA, 3.2)):
        m.quad([spot(x0, h0, FRONT + 0.02), spot(x1, h0, FRONT + 0.02), spot(x1, h1, FRONT + 0.02), spot(x0, h1, FRONT + 0.02)], 'Water', '#1f8fa6')
        m.quad([spot(x0, h1, FRONT + 0.02), spot(x1, h1, FRONT + 0.02), spot(x1, h1, z), spot(x0, h1, z)], 'Water', '#5fd0e0')
    return m


def rings(m):
    for f in range(FLOORS - 1):
        x, y, m.part = TUBE if f % 2 == 0 else -TUBE, f * PITCH, f'F{f}'
        def ring(h, r=0.82, t=0.05, c='#c3c8d2'): m.ring(spot(x, h, 0), r, t, 'Steel', c, seg=36, sides=8)
        m.lathe([(0.98, 0), (0.98, 0.07), (0.84, 0.14), (0.78, 0.14), (0.78, 0.06), (0, 0.06)], 'Steel', '#9aa0ac', spot(x, y, 0), seg=40); m.ring(spot(x, y + 0.12, 0), 0.7, 0.03, 'Glow', '#7affc8', seg=36, sides=6)
        ring(y + 2.35); ring(y + 2.5, c='#e0a91e'); ring(y + 3.4); ring(y + 4.25)
        m.part = f'F{f + 1}'
        ring(y + PITCH + 0.06, 0.88, 0.07); ring(y + PITCH + 2.3); m.ball(spot(x, y + PITCH + 3.05, 0), 0.1, 'Glow', '#7affc8', seg=14)
        m.part = f'F{f}'
        s = 1 if x > 0 else -1
        m.sign('UP', x - s * 1.25, y + 2.35, BACK - 0.01, 0.4, 'Paint', '#f4f4ee'); 
        for k in range(2): m.slab([(-0.3, 0), (0, 0.22), (0.3, 0), (0.3, 0.1), (0, 0.32), (-0.3, 0.1)], 0.01, 'Glow', '#7affc8', Matrix.Translation(spot(x - s * 1.25, y + 2.7 + k * 0.26, BACK - 0.01)) @ turn(90, 0, 180))


def marks(m):
    """What shows where a trap is, for whoever pays attention."""
    for f, kind, x in slots():
        y, m.part = f * PITCH, f'F{f}'
        if kind == 'T':
            for s in (-1, 1): m.stripes(x + s * (HATCH / 2 + 0.03) - (0.24 if s < 0 else 0), x + s * (HATCH / 2 + 0.03) + (0.24 if s > 0 else 0), y, -1.25, 1.25, wide=0.24)
        if kind == 'P':
            for s in (-1, 1): m.stripes(x + s * 1.12 - (0.2 if s < 0 else 0), x + s * 1.12 + (0.2 if s > 0 else 0), y, -1.2, 1.2, wide=0.2)
            m.span(x - 1.08, x + 1.08, y, y + 0.02, -1.2, 1.2, 'Steel', '#6f747e', 0.005)
            for a in (-1, 1): m.span(x + a * 1.2 - 0.14, x + a * 1.2 + 0.14, y, y + HIGH, 1.25, 1.55, 'Steel', '#5b606a', 0.02)  # the uprights it runs along
            m.span(x - 1.4, x + 1.4, y + HIGH - 0.42, y + HIGH, -1.1, 1.5, 'Paint', '#d79f1d', 0.04); m.span(x - 1.0, x + 1.0, y + HIGH - 0.36, y + HIGH - 0.08, -1.13, -1.09, 'Paint', '#1d1d20')
            m.sign('PRESS', x, y + HIGH - 0.22, -1.135, 0.2, 'Paint', '#e8b020')
        if kind == 'L':
            for s in (-1, 1): m.span(x + s * 3.5 - 0.3, x + s * 3.5 + 0.3, y + HIGH - 0.2, y + HIGH, -0.35, 0.35, 'Steel', '#5b606a', 0.03)


def Lair():
    LAMPS.clear()
    m = Model('Lair')
    for f, make in enumerate((Dock, Canteen, Laboratory, Engine, Control)):
        m.part = f'F{f}'; make(m)
    Submarine(m); Cannon(m); rings(m); marks(m); Rock(m); Night(m)
    return m
