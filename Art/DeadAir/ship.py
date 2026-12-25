"""The ship, built round layout.json: twelve compartments, six control rooms, and everything on board that never moves.

Ship() gives one Model for each compartment (the control rooms after them); LIGHTS then holds the lights of the three sets
that light.py bakes: the lamps, the red alarm, and what glows by itself. The same light has another colour in each room: see DeadAirLook.cs.
"""
import random
from base import *
import props

LIGHTS = []  # (set, kind, position, direction, power, size, cone in degrees)
HATCH, HATCHTALL = PLAN['hatch']
LOCK, LOCKTALL = PLAN['airlock']
REACH, VENTTALL, VENTROOF = PLAN['vent']
CABLE = 2.6  # how high the cables hang; DeadAirView.cs has the same

# Walls below and above the rail, the rail's colour, the floor, and how the ceiling is lit.
STYLE = [
    dict(low=('Panel', '#4e565c'), high=('Panel', '#6c7478'), rail=ORANGE, floor='#565a5e', ceil='#3c4044'),     # engine room
    dict(low=('Panel', '#8f8973'), high=('Quilt', '#c9c1aa'), rail='#7b3b20', floor='#6d6b64', ceil='#5a584f'),  # the spine
    dict(low=('Panel', '#8f8973'), high=('Quilt', '#c9c1aa'), rail=TEAL, floor='#6d6b64', ceil='#5a584f'),
    dict(low=('Panel', '#3f5053'), high=('Panel', '#7d8a88'), rail=CREAM, floor='#474d52', ceil='#33393d'),      # bridge
    dict(low=('Panel', '#7a6432'), high=('Panel', '#8a8270'), rail=YELLOW, floor='#5f5b52', ceil='#454239'),     # cargo
    dict(low=('Panel', '#b9bcab'), high=('Panel', '#c9cbbd'), rail='#4c7a3c', floor='#6f746a', ceil='#6b7066'),  # hydroponics
    dict(low=('Panel', '#59606a'), high=('Panel', '#8c9196'), rail=ORANGE, floor='#55585c', ceil='#44484c'),     # shuttle bay
    dict(low=('Panel', '#7a5233'), high=('Quilt', '#c4b28e'), rail='#8a4a2a', floor='#6a5a4a', ceil='#6a6150'),  # quarters
    dict(low=('Panel', '#5f7468'), high=('Panel', '#a3b0a4'), rail='#3f6f5c', floor='#5d655f', ceil='#4a524c'),  # life support
    dict(low=('Panel', '#5a4433'), high=('Panel', '#7f7362'), rail=RED, floor='#524c44', ceil='#3f3a33'),        # disposal
    dict(low=('Panel', '#a9bcbc'), high=('Panel', '#d3d8d2'), rail='#3b8a94', floor='#8a918f', ceil='#7d8583'),  # medbay
    dict(low=('Panel', '#6b6e70'), high=('Panel', '#a6a499'), rail=ORANGE, floor='#5a5c5c', ceil='#4b4d4d'),     # EVA bay
]
BOOTH = dict(low=('Panel', '#4d5548'), high=('Panel', '#77786a'), rail=OLIVE, floor='#4a4a44', ceil='#3a3b36')


def light(which, kind, p, aim=(0, -1, 0), power=10.0, size=0.1, cone=60):
    """p and aim as (x, height, z)."""
    LIGHTS.append((which, kind, spot(p[0], p[2], p[1]), Vector((-aim[0], -aim[2], aim[1])).normalized(), power, size, cone))


class Side:
    """One wall of a room seen from inside: u runs to the right along it, h up, d out into the room."""

    def __init__(self, low, high, name, own=None):
        x0, x1, z0, z1 = low[0] + WALL, high[0] - WALL, low[1] + WALL, high[1] - WALL
        self.name = name
        self.c, self.facing, self.long = {'S': (((x0 + x1) / 2, z0), 0, x1 - x0), 'N': (((x0 + x1) / 2, z1), 180, x1 - x0), 'W': ((x0, (z0 + z1) / 2), 90, z1 - z0), 'E': ((x1, (z0 + z1) / 2), 270, z1 - z0)}[name]
        a = math.radians(self.facing)
        self.right, self.out = (-math.cos(a), math.sin(a)), (math.sin(a), math.cos(a))
        self.place = standing(self.c[0], self.c[1], 0, self.facing)
        self.holes = []  # (u, half, tall, kind)
        for i, g in enumerate(GAPS):
            if g['across'] == (name in 'WE') and self.near(g['at'], g['half']): self.holes.append((self.along(g['at']), g['half'], VENTTALL if g['vent'] else DOORTALL, 'vent' if g['vent'] else 'door', i))
        if name in 'NS':
            for i, b in enumerate(BOOTHS):
                if self.near(b['hatch'], HATCH): self.holes.append((self.along(b['hatch']), HATCH, HATCHTALL, 'hatch', i))
            for i, r in enumerate(ROOMS):
                if r['airlock'] and self.near(r['trap'], LOCK): self.holes.append((self.along(r['trap']), LOCK, LOCKTALL, 'airlock', i))
        self.holes.sort()

    def near(self, p, half): return abs(self.depth(p)) < 0.2 and abs(self.along(p)) + half < self.long / 2 + 0.2
    def along(self, p): return (p[0] - self.c[0]) * self.right[0] + (p[1] - self.c[1]) * self.right[1]
    def depth(self, p): return (p[0] - self.c[0]) * self.out[0] + (p[1] - self.c[1]) * self.out[1]

    def free(self, margin=0.0, above=0.0):
        """The stretches of wall between the holes that are taller than `above`."""
        out, a = [], -self.long / 2
        for u, half, tall, kind, _ in self.holes:
            if tall <= above: continue
            k = half + margin + (0.12 if kind == 'vent' else 0)
            out.append((a, u - k)); a = u + k
        out.append((a, self.long / 2))
        return [(a, b) for a, b in out if b - a > 0.05]


def sheet(m, us, hs, holes, mat, col):
    """A flat sheet facing -y with holes from the floor up in it (u0, u1, tall)."""
    cu = sorted({*us, *(min(max(v, us[0]), us[1]) for h in holes for v in h[:2])})
    for a, b in zip(cu, cu[1:]):
        if b - a < 1e-4: continue
        z = max([hs[0]] + [h[2] for h in holes if h[0] < (a + b) / 2 < h[1]])
        if hs[1] - z > 1e-4: m.quad([(a, 0, z), (b, 0, z), (b, 0, hs[1]), (a, 0, hs[1])], mat, col)


def walls(m, sides, st, spine=False, window=None, seed=0, plainly=False):
    r = random.Random(seed)
    for s in sides:
        old = m.place; m.place = s.place
        holes = [(u - h, u + h, t) for u, h, t, *_ in s.holes]
        win = window if window and window[0] == s.name else None
        if win:
            _, wide, lo, hi = win
            sheet(m, (-s.long / 2, s.long / 2), (0, lo), holes, *st['low']); sheet(m, (-s.long / 2, s.long / 2), (hi, TALL), [], *st['high'])
            for a, b in ((-s.long / 2, -wide), (wide, s.long / 2)): sheet(m, (a, b), (lo, hi), [], *st['high'])
        else:
            sheet(m, (-s.long / 2, s.long / 2), (0, 1.0), holes, *st['low']); sheet(m, (-s.long / 2, s.long / 2), (1.0, TALL), holes, *st['high'])
        for a, b in s.free(0.14):
            m.box(((a + b) / 2, -0.03, 0.1), (b - a, 0.06, 0.2), 'Rubber', IRON, 0.012, 1)
        for a, b in s.free(0.14, 1.0):
            if win: continue
            m.box(((a + b) / 2, -0.025, 1.0), (b - a, 0.05, 0.09), 'Paint', st['rail'], 0.012, 1)
            # Ribs, and between them raised plates to break up the wall.
            n = max(1, round((b - a) / (1.6 if spine else 2.0))); w = (b - a) / n
            for i in range(n + 1):
                x = min(max(a + i * w, a + 0.06), b - 0.06)
                m.box((x, -0.05, TALL / 2), (0.12, 0.1, TALL), 'Paint', shade(st['low'][1], 0.7), 0.02, 1)
                if spine: m.box((x, -0.19, TALL - 0.2), (0.12, 0.42, 0.12), 'Paint', shade(st['low'][1], 0.7), 0.02, 1, rot=(45, 0, 0)); m.box((x, -0.13, 0.16), (0.12, 0.3, 0.12), 'Paint', shade(st['low'][1], 0.7), 0.02, 1, rot=(-45, 0, 0))
            for i in range(n):
                x = a + (i + 0.5) * w
                if w < 0.6 or plainly: continue
                m.box((x, -0.015, 0.58), (w - 0.3, 0.03, 0.62), st['low'][0], shade(st['low'][1], 1.12), 0.012, 1)
                if spine: continue
                k = r.random()
                if k < 0.3: m.box((x, -0.02, 1.58), (w - 0.34, 0.04, 0.78), 'Panel', shade(st['high'][1], 0.86), 0.014, 1); props.vents(m, x, -0.045, 1.72, min(0.7, w - 0.5), 0.3, 6)
                elif k < 0.5: m.box((x, -0.06, 1.55), (0.5, 0.12, 0.62), 'Paint', PUTTY, 0.02, 1); props.buttons(m, x - 0.2, x + 0.2, -0.12, 1.34, 1.6, 6, 4, r.randint(0, 999)); props.dial(m, (x - 0.1, -0.125, 1.72), 0.05, r.randint(-90, 90)); props.dial(m, (x + 0.08, -0.125, 1.72), 0.05, r.randint(-90, 90))
                else: m.box((x, -0.015, 1.56), (w - 0.3, 0.03, 0.84), st['high'][0], shade(st['high'][1], 1.06), 0.014, 1)
        # Pipes along the top.
        for a, b in s.free(0.0, TALL) if not plainly else []:
            for k, (z, rad, c) in enumerate(((2.48, 0.05, PUTTY), (2.36, 0.028, RUST), (2.6, 0.035, STEEL))[:3 if not spine else 2]):
                if spine: z -= 0.0
                m.cyl(((a + b) / 2, -0.1 - rad, z), rad, b - a, 'Steel', c, seg=10, rot=(0, 90, 0))
                for i in range(int((b - a) / 1.3)): m.cyl((a + 0.6 + i * 1.3, -0.1 - rad, z), rad * 1.4, 0.05, 'Steel', shade(c, 0.55), seg=10, rot=(0, 90, 0))
        m.place = old


def corners(low, high): return low[0] + WALL, high[0] - WALL, low[1] + WALL, high[1] - WALL


def floor(m, low, high, st):
    x0, x1, z0, z1 = corners(low, high)
    m.quad([spot(x1, z0), spot(x0, z0), spot(x0, z1), spot(x1, z1)][::-1], 'Deck', st['floor'])
    m.quad([spot(x1, z0, TALL), spot(x0, z0, TALL), spot(x0, z1, TALL), spot(x1, z1, TALL)], 'Panel', st['ceil'])


def ceiling(m, low, high, st, lamps, which, power=26.0, flat=True):
    """Beams across, a duct, and strip lamps: (x, z, length, along x?)."""
    x0, x1, z0, z1 = corners(low, high)
    along = x1 - x0 > z1 - z0
    n = max(1, round((x1 - x0 if along else z1 - z0) / 2))
    for i in range(1, n):
        if along: x = x0 + (x1 - x0) * i / n; m.box(spot(x, (z0 + z1) / 2, TALL - 0.05), (0.14, z1 - z0, 0.1), 'Paint', shade(st['ceil'], 0.8), 0.015, 1)
        else: z = z0 + (z1 - z0) * i / n; m.box(spot((x0 + x1) / 2, z, TALL - 0.05), (x1 - x0, 0.14, 0.1), 'Paint', shade(st['ceil'], 0.8), 0.015, 1)
    for x, z, long, flatways in lamps:
        size = (long, 0.26, 0.09) if flatways else (0.26, long, 0.09)
        m.box(spot(x, z, TALL - 0.11), size, 'Paint', PUTTY, 0.015, 1); m.box(spot(x, z, TALL - 0.16), (size[0] - 0.1, size[1] - 0.1, 0.03), 'Glow', WHITE, alpha=1)
        k = 3 if long > 0.8 else 1
        for i in range(k):
            d = long * ((i + 0.5) / k - 0.5)
            light('lamp', 'AREA', (x + (d if flatways else 0), TALL - 0.19, z + (0 if flatways else d)), (0, -1, 0), power * long / k / 1.2, 0.3)


def beacon(m, x, z, h, facing):
    """A red lamp in a cage on a wall: the alarm's."""
    old = m.place; m.place = standing(x, z, h, facing)
    m.cyl((0, -0.03, 0), 0.075, 0.06, 'Steel', IRON, seg=16, rot=(90, 0, 0)); m.ball((0, -0.07, 0), (0.055, 0.08, 0.055), 'Glow', '#ff3a26', seg=14, alpha=0.5)
    for a in (0, 90): m.ring((0, -0.06, 0), 0.075, 0.006, 'Steel', IRON, seg=16, sides=5, rot=(0, 90, a) if False else (0, a, 90) if a else (0, 0, 0), arc=360)
    m.place = old
    a = math.radians(facing)
    light('alarm', 'POINT', (x + math.sin(a) * 0.22, h, z + math.cos(a) * 0.22), power=26, size=0.07)


def frame(m, g):
    """The frame of a door, or the crawlway of a vent, from both sides."""
    old = m.place; m.place = standing(*g['at'], 0, 90 if g['across'] else 0)
    h = g['half']
    if g['vent']:
        for s in (-1, 1): m.box((s * (h + 0.05), 0, VENTROOF / 2), (0.1, REACH * 2, VENTROOF), 'Panel', '#77705c', 0.012, 1); m.box((s * (h - 0.004), 0, VENTTALL / 2), (0.01, REACH * 2 - 0.1, VENTTALL), 'Steel', IRON)
        m.box((0, 0, (VENTTALL + VENTROOF) / 2 + 0.01), (h * 2 + 0.2, REACH * 2, VENTROOF - VENTTALL), 'Panel', '#77705c', 0.012, 1); m.box((0, 0, 0.006), (h * 2, REACH * 2, 0.012), 'Steel', '#6a6e70')
        for s in (0, 180):
            q = m.place; m.place = q @ turn(z=s)
            y = -REACH - 0.012
            stripes(m, -h - 0.1, h + 0.1, y, VENTTALL + 0.07, 0.09); m.box((-h - 0.05, y, 0.52), (0.1, 0.03, 1.04), 'Paint', YELLOW, 0.004, 1); m.box((h + 0.05, y, 0.52), (0.1, 0.03, 1.04), 'Paint', YELLOW, 0.004, 1)
            for i in range(3): m.box((0, -REACH + 0.3 + i * 0.16, 0.014), (h * 1.7, 0.03, 0.006), 'Steel', STEEL)
            m.place = q
    else:
        t = 0.14
        for s in (-1, 1): m.box((s * (h + t / 2), 0, (DOORTALL + t) / 2), (t, 0.44, DOORTALL + t), 'Paint', '#6b6658', 0.025, 2)
        m.box((0, 0, DOORTALL + t / 2 + 0.03), (h * 2 + t * 2, 0.44, t + 0.06), 'Paint', '#6b6658', 0.025, 2); m.box((0, 0, 0.012), (h * 2, 0.4, 0.024), 'Steel', '#6a6e70', 0.004, 1); m.box((0, 0, 0.025), (h * 2, 0.05, 0.006), 'Rubber', INK)
        for i, s in enumerate((0, 180)):
            q = m.place; m.place = q @ turn(z=s)
            for x in (-1, 1): bolts(m, [(x * (h + t / 2), -0.225, z) for z in (0.3, 0.9, 1.5, 2.1)], 0.014)
            # Where it leads. The front of the frame faces +x or +z, so from there it leads back to the other side.
            room = other(g, i)
            m.box((0, -0.226, DOORTALL + t / 2 + 0.03), (h * 2 - 0.02, 0.012, 0.15), 'Paint', INK, 0.003, 1); name = ROOMS[room]['name']
            m.text(name, (0, -0.234, DOORTALL + t / 2 + 0.03), min(0.125, 2.0 * h / len(name) * 1.45), 'Glow', '#d8c890', 0.0015, fine=1, alpha=0)
            stripes(m, -h, h, -0.42, 0.006, 0.0, 1) if False else None
            m.place = q
    m.place = old


def other(g, side):
    """The room behind a door, seen from its front (0: standing at higher x or z than it) or its back."""
    x, z = g['at']
    d = -0.6 if side == 0 else 0.6
    p = (x + d, z) if g['across'] else (x, z + d)
    for i in g['rooms']:
        r = ROOMS[i]
        if r['low'][0] < p[0] < r['high'][0] and r['low'][1] < p[1] < r['high'][1]: return i
    return g['rooms'][0]


def airlock(m, i):
    r = ROOMS[i]
    x, z = r['trap']; way = 1 if z > 0 else -1
    old = m.place; m.place = standing(x, z, 0, 180 if way > 0 else 0)
    t = 0.3
    for s in (-1, 1): m.box((s * (LOCK + t / 2), 0.05, (LOCKTALL + 0.2) / 2), (t, 0.66, LOCKTALL + 0.2), 'Panel', '#5c4a34', 0.03, 2); q = m.place; m.place = q @ at((s * (LOCK + t / 2), -0.285, LOCKTALL / 2), (0, 90, 0)); stripes(m, -LOCKTALL / 2, LOCKTALL / 2, 0, 0, 0.2, 9); m.place = q
    m.box((0, 0.05, LOCKTALL + 0.13), (LOCK * 2 + t * 2, 0.66, 0.26), 'Panel', '#5c4a34', 0.03, 2); stripes(m, -LOCK - 0.1, LOCK + 0.1, -0.285, LOCKTALL + 0.2, 0.09)
    m.box((0, -0.288, LOCKTALL + 0.09), (1.1, 0.012, 0.13), 'Paint', INK); m.text('OUTER HULL', (0, -0.296, LOCKTALL + 0.09), 0.115, 'Glow', '#ff6a4a', 0.0015, fine=1, alpha=0)
    m.box((0, 0.05, 0.012), (LOCK * 2, 0.6, 0.024), 'Steel', '#6a6e70', 0.004, 1)
    # A collar outside, so that there is a way out to look down.
    for s in (-1, 1): m.box((s * (LOCK + 0.1), 0.75, LOCKTALL / 2), (0.2, 0.8, LOCKTALL + 0.4), 'Panel', '#5a5e60', 0.02, 1)
    for h in (-0.1, LOCKTALL + 0.1): m.box((0, 0.75, h), (LOCK * 2 + 0.4, 0.8, 0.2), 'Panel', '#5a5e60', 0.02, 1)
    for k in range(9): m.box((-LOCK + 0.13 + k * 0.27, -0.95, 0.004), (0.14, 0.09, 0.006), 'Paint', YELLOW, rot=(0, 0, 0))
    m.box((LOCK + 0.62, -0.06, 1.36), (0.3, 0.12, 0.44), 'Paint', PUTTY, 0.02, 2); props.lamp(m, (LOCK + 0.55, -0.12, 1.46), 0.03, '#ff4030', 0.5); props.lamp(m, (LOCK + 0.69, -0.12, 1.46), 0.03, GREEN); m.box((LOCK + 0.62, -0.13, 1.28), (0.06, 0.05, 0.16), 'Paint', RED, 0.01, 1)
    m.place = old
    beacon(m, x, z - way * 0.3, LOCKTALL + 0.36, 180 if way > 0 else 0)


def hatchway(m, b, inside):
    """The frame of a control room's hatch; inside: seen from the control room."""
    w = b['way']
    old = m.place; m.place = standing(*b['hatch'], 0, 180 if w > 0 else 0)
    t = 0.16
    if not inside:
        for s in (-1, 1): m.box((s * (HATCH + t / 2), 0, (HATCHTALL + t) / 2), (t, 0.4, HATCHTALL + t), 'Panel', '#4d5a58', 0.03, 2)
        m.box((0, 0, HATCHTALL + t / 2), (HATCH * 2 + t * 2, 0.4, t), 'Panel', '#4d5a58', 0.03, 2); m.box((0, 0, 0.02), (HATCH * 2, 0.4, 0.04), 'Steel', '#6a6e70', 0.006, 1)
        n = BOOTHS.index(b) + 1
        m.box((0, -0.12, HATCHTALL + 0.33), (1.0, 0.24, 0.26), 'Paint', IRON, 0.02, 2); m.box((0, -0.243, HATCHTALL + 0.33), (0.9, 0.01, 0.18), 'Shell', '#1a0d04'); m.text(f'CONTROL {n}', (0, -0.25, HATCHTALL + 0.33), 0.15, 'Glow', AMBER, 0.002, fine=1, alpha=0)
        light('glow', 'AREA', (b['hatch'][0], HATCHTALL + 0.3, b['hatch'][1] - w * 0.36), (0, -0.7, -w), 5, 0.6)
    m.place = old


def cable(booth, device):
    """The same as Ship.Cable: the corners of the run from a control room to a switch."""
    b = BOOTHS[booth]
    leave = ROOMS[b['room']]['spur']
    out = [((b['low'][0] + b['high'][0]) / 2, (b['low'][1] + b['high'][1]) / 2), (leave, b['hatch'][1])]
    if device < len(GAPS):
        g = GAPS[device]; to = g['at']
        room = g['rooms'][1] if g['rooms'][0] <= 3 else g['rooms'][0]
        join = to[0] if abs(to[1]) < 0.1 else ROOMS[room]['spur']
    else: to = ROOMS[device - len(GAPS)]['trap']; join = ROOMS[device - len(GAPS)]['spur']
    if abs(join - leave) > 0.1: out += [(leave, 0.0), (join, 0.0)]
    if abs(to[1]) > 0.1: out.append((join, to[1]))
    if abs(out[-1][0] - to[0]) + abs(out[-1][1] - to[1]) > 0.1: out.append(tuple(to))
    return out


def cables(models):
    """Every run there is, once."""
    lines = {}
    for b in range(len(BOOTHS)):
        for d in range(len(GAPS) + len(ROOMS)):
            c = cable(b, d)
            for p, q in zip(c, c[1:]):
                flat = abs(p[1] - q[1]) < 0.01
                k = (flat, round(p[1] if flat else p[0], 2)); a, z = sorted((p[0], q[0]) if flat else (p[1], q[1]))
                if z - a > 0.05: lines.setdefault(k, []).append((a, z))
    m = models[-1]
    for (flat, off), runs in sorted(lines.items()):
        runs.sort(); done = [list(runs[0])]
        for a, z in runs[1:]:
            if a <= done[-1][1] + 0.01: done[-1][1] = max(done[-1][1], z)
            else: done.append([a, z])
        for a, z in done:
            P = lambda t: spot(t, off, CABLE) if flat else spot(off, t, CABLE)
            m.tube([P(a), P(z)], 0.034, 'Rubber', '#26282c', seg=8)
            m.tube([P(a) + Vector((0, 0, -0.026)), P(z) + Vector((0, 0, -0.026))], 0.016, 'Shell', '#5a4a20', seg=6)  # the glass tube the light runs in
            for i in range(int((z - a) / 1.0)):
                c = P(a + 0.5 + i); m.box(c + Vector((0, 0, 0.09)), (0.03, 0.03, 0.2), 'Steel', IRON); m.box(c, (0.05 if flat else 0.1, 0.1 if flat else 0.05, 0.085), 'Paint', ORANGE, 0.008, 1)


def put(m, f):
    m.merge(MADE.setdefault(f['what'], getattr(props, f['what'])()), standing(*f['at'], 0, f['turn']))


MADE = {}


# ---------------------------------------------------------------- the control rooms

DESK, SEAT = 0.74, 0.66  # DeadAirView.cs has the same numbers: how high the desk is, and how far the operator sits from the glass
GLASS = (0.0, 1.13, 0.62)  # the middle of the monitor's glass: across, up, and out from the back wall


def Booth(i):
    """All six control rooms are the first one again, moved or turned round: DeadAirLook.cs and light.py count on that."""
    if i == 0: MADE['Booth'] = control(0); return MADE['Booth']
    m = Model(f'R{len(ROOMS) + i}'); b, first = BOOTHS[i], BOOTHS[0]
    if 'Booth' not in MADE:
        keep = list(LIGHTS); MADE['Booth'] = control(0); LIGHTS[:] = keep
    m.merge(MADE['Booth'], standing(*b['hatch'], 0, 0 if b['way'] > 0 else 180) @ standing(*first['hatch']).inverted())
    return m


def control(i):
    """A control room: a desk full of old equipment against the back wall, and a chair with its back to the hatch."""
    b = BOOTHS[i]
    m = Model(f'R{len(ROOMS) + i}')
    st, low, high = BOOTH, b['low'], b['high']
    floor(m, low, high, st)
    sides = {n: Side(low, high, n) for n in 'NSWE'}
    back, front = ('N', 'S') if b['way'] > 0 else ('S', 'N')
    walls(m, sides.values(), st, seed=40, plainly=True)
    hatchway(m, b, True)
    cx = b['hatch'][0]
    ceiling(m, low, high, st, [(cx, b['hatch'][1] + b['way'] * 0.75, 0.6, True)], 'lamp', 9)
    old = m.place; m.place = sides[back].place
    r = random.Random(6)
    # The desk.
    m.box((0, -0.42, DESK - 0.025), (2.66, 0.84, 0.05), 'Paint', '#7d7460', 0.012, 2); m.box((0, -0.845, DESK - 0.025), (2.66, 0.02, 0.055), 'Steel', STEEL, 0.006, 1)
    for x in (-1.2, 1.2): m.box((x, -0.4, 0.35), (0.24, 0.74, 0.7), 'Panel', OLIVE, 0.012, 1)
    for k in range(3): m.box((1.2, -0.782, 0.16 + k * 0.21), (0.2, 0.02, 0.18), 'Paint', shade(OLIVE, 1.25), 0.006, 1); m.box((1.2, -0.8, 0.2 + k * 0.21), (0.08, 0.02, 0.014), 'Steel', STEEL)
    # A bridge over the back of the desk, full of switchgear, with the monitor in the middle of it.
    m.box((0, -0.14, 1.72), (2.66, 0.28, 0.42), 'Panel', PUTTY, 0.02, 2)
    for x, w in ((-0.9, 0.86), (0.9, 0.86)): m.box((x, -0.18, 1.12), (w, 0.36, 0.76), 'Panel', CREAM, 0.02, 2)
    screen_ = props.screen
    screen_(m, (-0.72, -0.385, 1.3), 0.3, 0.2, AMBER, 6, seed=2); screen_(m, (-1.12, -0.385, 1.3), 0.3, 0.2, GREEN, 5, seed=9); screen_(m, (0.72, -0.385, 1.3), 0.3, 0.2, GREEN, 7, seed=4)
    props.buttons(m, -1.3, -0.52, -0.36, 0.8, 1.1, 16, 6, 51); props.buttons(m, 0.5, 1.3, -0.36, 0.8, 1.08, 16, 6, 52); props.buttons(m, 0.96, 1.3, -0.36, 1.16, 1.46, 5, 5, 53)
    for k in range(9): props.dial(m, (-1.2 + k * 0.3, -0.285, 1.78), 0.075, r.randint(-100, 100), BONE if k % 3 else '#d8b060')
    for k in range(18): m.cyl((-1.25 + k * 0.147, -0.287, 1.6), 0.012, 0.03, 'Steel', STEEL, seg=8, rot=(100 if r.random() < 0.6 else 70, 0, 0)); props.lamp(m, (-1.25 + k * 0.147, -0.283, 1.655), 0.008, r.choice((AMBER, GREEN, '#ff5a3c', AMBER)), rim=False)
    # Odds and ends.
    m.lathe([(0.034, 0), (0.04, 0.09), (0.035, 0.088), (0.03, 0.012)], 'Paint', BONE, (0.62, -0.62, DESK), seg=18); m.cyl((0.62, -0.62, DESK + 0.072), 0.034, 0.002, 'Shell', '#1a0d06', seg=16); m.ring((0.665, -0.62, DESK + 0.048), 0.024, 0.006, 'Paint', BONE, seg=14, sides=6, rot=(90, 0, 0))
    m.box((-0.62, -0.62, DESK + 0.006), (0.3, 0.22, 0.012), 'Paint', '#6a5a34', 0.004, 1, rot=(0, 0, 12)); m.box((-0.62, -0.62, DESK + 0.014), (0.26, 0.19, 0.004), 'Paint', BONE, rot=(0, 0, 14)); m.cyl((-0.5, -0.66, DESK + 0.022), 0.005, 0.14, 'Paint', YELLOW, seg=6, rot=(90, 0, 40))
    for k in range(4): m.box((-1.0 + k * 0.055, -0.55, DESK + 0.13), (0.045, 0.2, 0.26), 'Paint', (RED, TEAL, OLIVE, RUST)[k], 0.004, 1, rot=(0, (0, 0, 0, 9)[k], 0))
    m.box((1.02, -0.58, DESK + 0.05), (0.3, 0.24, 0.1), 'Paint', PUTTY, 0.012, 2); m.cyl((1.02, -0.58, DESK + 0.13), 0.02, 0.06, 'Steel', IRON, seg=10); m.box((1.02, -0.56, DESK + 0.16), (0.26, 0.06, 0.05), 'Paint', INK, 0.02, 2)  # a telephone, of all things
    for x, z, c, t in ((0.42, 1.44, '#e8d26a', 6), (0.44, 1.32, '#d98a6a', -5), (-0.42, 1.4, '#e8d26a', -4)): m.box((x, -0.365, z), (0.07, 0.004, 0.07), 'Paint', c, rot=(0, t, 0))
    pipe(m, [(0.33, -0.3, 0.86), (0.4, -0.5, 0.78), (0.3, -0.64, 0.755)], 0.008, INK, 'Rubber'); pipe(m, [(-0.3, -0.12, 0.9), (-0.34, -0.1, 0.2), (-0.9, -0.1, 0.05)], 0.02, INK, 'Rubber'); pipe(m, [(0.3, -0.12, 0.9), (0.36, -0.1, 0.3), (1.0, -0.08, 0.3)], 0.016, RUST, 'Rubber')
    m.box((0, -0.2, DESK + 0.02), (0.5, 0.36, 0.04), 'Paint', IRON, 0.008, 1)
    # The cable everything is worked by goes up the wall and out.
    pipe(m, [(0, -0.06, 1.9), (0, -0.08, CABLE), (0, -1.3, CABLE)], 0.034, '#26282c', 'Rubber', 0.5)
    m.place = old
    # The chair, with its back to the hatch, and shelves at the sides.
    z = b['high'][1] - WALL - 1.32 if b['way'] > 0 else b['low'][1] + WALL + 1.32
    m.merge(MADE.setdefault('Chair', props.Chair()), standing(cx, z, 0, 0 if b['way'] > 0 else 180))
    for n, k in (('W', 1), ('E', 2)):
        s = sides[n]; m.place = s.place
        o = -0.25 if (n == 'W') == (b['way'] > 0) else 0.25
        for h in (1.25, 1.62, 1.99):
            m.box((o * -1.6, -0.14, h), (1.1, 0.26, 0.03), 'Steel', '#6d7276', 0.004, 1)
            x = o * -1.6 - 0.5
            while x < o * -1.6 + 0.42:
                w = r.uniform(0.05, 0.16); t = r.uniform(0.12, 0.27)
                if r.random() < 0.8: m.box((x + w / 2, -0.13, h + 0.015 + t / 2), (w - 0.008, r.uniform(0.14, 0.22), t), 'Paint', r.choice((PUTTY, RUST, TEAL, OLIVE, BONE, IRON, '#8a5a2b')), 0.006, 1)
                x += w
        if k == 1: m.box((o * 2.2, -0.012, 1.55), (0.42, 0.006, 0.58), 'Paint', '#b9a77a', rot=(0, 2, 0)); m.box((o * 2.2, -0.018, 1.6), (0.32, 0.004, 0.32), 'Paint', TEAL, rot=(0, 2, 0)); m.ball((o * 2.2, -0.02, 1.6), (0.09, 0.004, 0.09), 'Paint', ORANGE, seg=16)
        else: m.box((o * 2.2, -0.05, 1.5), (0.4, 0.1, 0.5), 'Paint', PUTTY, 0.015, 1); [m.box((o * 2.2 + dx, -0.11, 1.36 + dz * 0.1), (0.06, 0.03, 0.05), 'Paint', INK, 0.004, 1) for dx in (-0.1, 0.1) for dz in range(4)]
    m.place = old
    bx = cx + 0.95 * b['way']
    beacon(m, bx, (b['low'][1] + WALL) if b['way'] > 0 else (b['high'][1] - WALL), 2.25, 0 if b['way'] > 0 else 180)
    # The light of the screen on the room.
    zb = (b['high'][1] - WALL - GLASS[2]) if b['way'] > 0 else (b['low'][1] + WALL + GLASS[2])
    light('glow', 'AREA', (cx, GLASS[1], zb - b['way'] * 0.05), (0, -0.05, -b['way']), 9, 0.4)
    light('glow', 'POINT', (cx - 0.9, 1.4, zb - b['way'] * 0.05), power=1.2, size=0.1); light('glow', 'POINT', (cx + 0.9, 1.4, zb - b['way'] * 0.05), power=1.2, size=0.1)
    return m


# ---------------------------------------------------------------- the compartments

def Room(i):
    r, st = ROOMS[i], STYLE[i]
    m = Model(f'R{i}')
    low, high = r['low'], r['high']
    x0, x1, z0, z1 = corners(low, high)
    cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
    floor(m, low, high, st)
    sides = {n: Side(low, high, n) for n in 'NSWE'}
    window = ('E', 4.3, 1.02, 2.36) if i == 3 else None
    walls(m, sides.values(), st, spine=i in (1, 2), window=window, seed=i * 7 + 3)
    for f in PLAN['furniture'] + PLAN['lockers']:
        if x0 - 0.2 < f['at'][0] < x1 + 0.2 and z0 - 0.2 < f['at'][1] < z1 + 0.2: put(m, f)
    for k in PLAN['lockers']:
        if x0 < k['at'][0] < x1 and z0 < k['at'][1] < z1:
            a = math.radians(k['turn']); light('glow', 'POINT', (k['at'][0] + math.sin(a) * 0.3, 1.6, k['at'][1] + math.cos(a) * 0.3), power=2.5, size=0.05)
    for g in GAPS:
        if g['rooms'][0] == i: frame(m, g)
    for b in BOOTHS:
        if b['room'] == i: hatchway(m, b, False)
    if r['airlock']: airlock(m, i)
    spine = i in (1, 2)
    if spine:
        ceiling(m, low, high, st, [(x0 + (x1 - x0) * (k + 0.5) / 4, 0.62 * (-1) ** k, 1.1, True) for k in range(4)], 'lamp', 17)
        for k in (0.25, 0.75): beacon(m, x0 + (x1 - x0) * k, z1, 2.1, 180) if False else None
        beacon(m, cx - 3.6, z1, 2.12, 180); beacon(m, cx + 3.6, z0, 2.12, 0)
    elif i == 0:
        ceiling(m, low, high, st, [(-17.6, 4.2, 1.3, False), (-17.6, -4.2, 1.3, False), (-22.6, 4.4, 1.3, False), (-22.6, -4.4, 1.3, False)], 'lamp', 22)
        for z in (-3.2, 3.2): beacon(m, x1, z * 0.62, 2.12, 270)
        for a in range(8): q = math.radians(a * 45 + 22); light('glow', 'AREA', (-20.6 + math.cos(q) * 0.74, 1.42, math.sin(q) * 0.74), (math.cos(q), 0, math.sin(q)), 16, 0.6)
    elif i == 3:
        ceiling(m, low, high, st, [(18.2, 3.6, 1.2, False), (18.2, -3.6, 1.2, False), (21.2, 2.6, 1.2, False), (21.2, -2.6, 1.2, False)], 'lamp', 17)
        beacon(m, x0, 2.1, 2.12, 90); beacon(m, x0, -2.1, 2.12, 90)
        for z in (-3.4, -1.7, 0, 1.7, 3.4): light('glow', 'AREA', (24.6, 2.2, z), (-1, -0.45, 0.1), 40, 1.0)  # a planet's worth of daylight
        for z in (-1.6, 0, 1.6): light('glow', 'AREA', (21.9, 1.15, z), (-1, 0.3, 0), 3, 0.5)
        light('glow', 'POINT', (18.9, 1.1, 0), power=5, size=0.3)
        glazing(m, sides['E'], *window[1:])
    else:
        lamps = {7: [(10.2, 5.6, 1.1, False), (13.8, 5.6, 1.1, False)], 10: [(2.2, -4.4, 1.2, True), (5.8, -4.4, 1.2, True), (4.0, -8.0, 1.2, True)]}.get(i, [(cx - 1.9, cz + 1.6, 1.2, True), (cx + 1.9, cz + 1.6, 1.2, True), (cx - 1.9, cz - 1.9, 1.2, True), (cx + 1.9, cz - 1.9, 1.2, True)])
        ceiling(m, low, high, st, lamps, 'lamp', 60 / len(lamps))
        inner, face = (z0, 0) if cz > 0 else (z1, 180)
        beacon(m, cx + (2.6 if i in (5, 8) else -2.2), inner, 2.12, face)
    if i == 5:
        for f in PLAN['furniture']:
            if f['what'] == 'Planter': light('glow', 'AREA', (f['at'][0], 1.78, f['at'][1]), (0, -1, 0), 26, 1.6)
    if i == 10: light('glow', 'POINT', (6.8, 1.25, -8.9), power=10, size=0.4); light('glow', 'POINT', (6.8, 0.35, -8.9), power=5, size=0.4)
    for f in PLAN['furniture']:
        if f['what'] == 'Console' and x0 < f['at'][0] < x1 and z0 < f['at'][1] < z1:
            a = math.radians(f['turn']); light('glow', 'POINT', (f['at'][0] + math.sin(a) * 0.45, 1.25, f['at'][1] + math.cos(a) * 0.45), power=3, size=0.15)
    clutter(m, i, sides)
    return m


def glazing(m, s, wide, lo, hi):
    """The bridge's front window: five panes in a heavy frame. The glass itself is left out: it would only show dust."""
    old = m.place; m.place = s.place
    n = 5
    for k in range(n + 1): m.box((-wide + 2 * wide * k / n, 0.1, (lo + hi) / 2), (0.16, 0.36, hi - lo), 'Paint', IRON, 0.03, 2)
    for z in (lo, hi): m.box((0, 0.1, z), (wide * 2 + 0.16, 0.4, 0.14), 'Paint', IRON, 0.03, 2)
    m.place = old


def clutter(m, i, sides):
    """The small things that make a place lived in, and the room's name on a wall in letters a hand high."""
    r = random.Random(90 + i)
    long = max((s for s in sides.values()), key=lambda s: max(b - a for a, b in s.free(0.2, 1.0)))
    if i not in (1, 2):
        s = long; a, b = max(s.free(0.2, 1.0), key=lambda q: q[1] - q[0])
        old = m.place; m.place = s.place
        m.place = old
    x0, x1, z0, z1 = corners(ROOMS[i]['low'], ROOMS[i]['high'])
    # Hoses and a duct under the ceiling.
    if i not in (1, 2, 3):
        x = x0 + 0.42; m.box(spot(x, (z0 + z1) / 2, TALL - 0.24), (0.5, z1 - z0 - 0.02, 0.34), 'Panel', shade(STYLE[i]['ceil'], 1.6), 0.02, 1)
        for k in range(int((z1 - z0) / 1.4)): m.box(spot(x, z0 + 0.7 + k * 1.4, TALL - 0.24), (0.54, 0.06, 0.38), 'Steel', IRON, 0.01, 1)


def Ship(only=None):
    LIGHTS.clear()
    models = [Room(i) for i in range(len(ROOMS)) if only is None or i in only]
    models += [Booth(i) for i in range(len(BOOTHS)) if only is None or len(ROOMS) + i in only]
    c = Model('Cables'); models.append(c); cables([c])
    return models
