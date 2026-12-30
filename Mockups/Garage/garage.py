"""Three garages on the left of the kitchen, made with the room's own tools (Art/Den). Nothing in there is changed: this only puts other numbers and walls into it for as long as it runs.

    python3 garage.py work|band|hall [kitchen inside back plan around sides ...] [samples] [--small]
    python3 garage.py now kitchen

around: what the page's game needs. sides: only the parts of it that aren't seen from above.
"""
import inspect, math, os, random, sys
HERE = os.path.dirname(os.path.abspath(__file__)); os.environ.setdefault('DEN_WORK', os.path.join(HERE, 'work')); sys.path.insert(0, os.path.join(HERE, '..', '..', 'Art', 'Den'))
PAGE = HERE
from base import *
import base
WHICH = next(a for a in sys.argv[1:] if a in ('now', 'work', 'band', 'hall')); T = PLAN['things']
X0, X1, Z0, Z1, HIGH = -10.40, -5.30, -2.50, 2.70, 2.60   # the garage: from where to where on the floor plan
D0, D1, DTALL = -2.32, -1.46, 2.04                         # its door from the kitchen, where the small table was
GX, GW, GH = -7.90, 2.70, 2.12                             # the big door to the street: its middle, how wide and how high
PX, PZ = -7.85, 0.05                                       # the pool table
if WHICH != 'now':  # the small table goes below the blackboard, and the fern where it's out of the way
    T['KitchenTable'] = [-3.80, 1.88, 180]
    for n, (dx, dz, a) in {'Catalogue': (0.16, -0.115, 0), 'Stash': (-0.23, -0.02, 3)}.items(): T[n] = [-3.80 + dx, 1.88 + dz, a]
    T['Fern'] = [-3.50, -2.24, 40]
import furniture, hall, kitchen, look, lounge, nook, props, room, table
from lounge import puff
from stored import plant, stored
from room import block, wall
from nook import *  # noqa: its bricks and pictures
kit.MATERIALS['Drive'] = ('Outside', 0.0, 0.9, 0.0); kit.MATERIALS['Floor'] = ('Concrete', 3.0, 0.42, 0.0)
code = inspect.getsource(base.pane).replace("'Pane'", "'Drive'").replace('(-2.3, 1.15, 2.5)', f'({GX}, 1.05, {Z1})').replace('-A0)', '-A0 - 47.0)', 1); exec(code.replace('def pane', 'def drive'), base.__dict__)
stock = base.material
def material(name): return bpy.data.materials.get(name) or (base.drive() if name == 'Drive' else stock(name))
kit.material = base.material = material

LOOK = {  # cloth, wood, its panels, lamp shades, warmth of the lamp
    'work': ('#12603a', '#8a5a34', '#5a371f', ('#2f6b4f',), (1.0, 0.80, 0.55)),
    'band': ('#164a86', '#5a371f', '#3a2417', ('#c0392f', '#f0b429', '#1f8a86'), (1.0, 0.74, 0.46)),
    'hall': ('#7a0f1a', '#4e2f1d', '#2c1a10', ('#1f5a44',), (1.0, 0.72, 0.42)),
    'now': ('#12603a', '#8a5a34', '#5a371f', ('#2f6b4f',), (1, 1, 1))}[WHICH]
LIGHTS = []


def lit(kind, x, y, z, power, size, col, to=None): LIGHTS.append((kind, spot(x, z, y), power, size, col, to and spot(to[0], to[2], to[1])))


# ---------------------------------------------------------------- pieces

def shell(m, col, planks=None, low='#7d8790', back='plain', ceiling='#cfc9bb'):
    """Walls, ceiling, and the holes for both doors. planks: as in the living room. Otherwise painted, darker below."""
    sides = ((move(-X0, -Z0, 0) @ turn(z=-90), Z1 - Z0, []), (move(-X0, -Z1, 0) @ turn(z=180), X1 - X0, [(GX - GW / 2 - X0, GX + GW / 2 - X0, 0, GH)]), (move(-X1, -Z1, 0) @ turn(z=90), Z1 - Z0, [(Z1 - D1, Z1 - D0, 0, DTALL)]), (move(-X1, -Z0, 0), X1 - X0, []))
    for i, (at_, long, holes) in enumerate(sides):
        m.part = 'Near' if i == 3 else 'Body'
        if planks: wall(m, at_, long, holes, paper=('Plaster', col), planks=('Panel', planks)); continue
        keep, m.place = m.place, at_; xs = sorted({0, long} | {h[0] for h in holes} | {h[1] for h in holes})
        for a, b in zip(xs, xs[1:]):
            hole = next((h for h in holes if h[0] < (a + b) / 2 < h[1]), None)
            if hole: m.quad([(a, 0, hole[3]), (b, 0, hole[3]), (b, 0, HIGH), (a, 0, HIGH)], 'Plaster', col); continue
            m.quad([(a, 0, 1.12), (b, 0, 1.12), (b, 0, HIGH), (a, 0, HIGH)], 'Plaster', col); m.quad([(a, 0, 0), (b, 0, 0), (b, 0, 1.10), (a, 0, 1.10)], 'Plaster', low); m.box(((a + b) / 2, -0.001, 1.11), (b - a, 0.004, 0.03), 'Paint', shade(low, 0.6)); m.box(((a + b) / 2, -0.008, 0.05), (b - a, 0.016, 0.10), 'Paint', shade(low, 0.6))
        m.place = keep
    m.part = 'Near'; m.quad([spot(X0, Z0, HIGH), spot(X0, Z1, HIGH), spot(X1, Z1, HIGH), spot(X1, Z0, HIGH)], 'Plaster', ceiling, cuts=2); m.part = 'Body'
    # The way in: dark wood, as everywhere, and its door, which stands open.
    for z in (D0, D1): block(m, X1 - 0.02, kitchen.LEFT + 0.02, 0, DTALL, z - 0.018, z + 0.018, 'Panel', TIMBER, bevel=0.005)
    block(m, X1 - 0.02, kitchen.LEFT + 0.02, DTALL, DTALL + 0.04, D0 - 0.02, D1 + 0.02, 'Panel', TIMBER, bevel=0.005); block(m, X1 - 0.02, kitchen.LEFT + 0.02, 0, 0.014, D0, D1, 'Steel', '#8d9296', bevel=0.004)
    for x in (X1, kitchen.LEFT):
        for z in (D0 - 0.035, D1 + 0.035): block(m, x - 0.024, x + 0.024, 0, DTALL + 0.08, z - 0.042, z + 0.042, 'Panel', TIMBER, bevel=0.008)
        block(m, x - 0.028, x + 0.028, DTALL, DTALL + 0.085, D0 - 0.078, D1 + 0.078, 'Panel', TIMBER, bevel=0.008)
    d = Model('Leaf'); w = D1 - D0 - 0.04; d.box((w / 2, 0, DTALL / 2), (w, 0.040, DTALL - 0.02), 'Paint', '#efe5cd', bevel=0.004)
    for z, h in ((0.52, 0.72), (1.46, 0.86)):
        for x in (0.27, 0.73): [d.box((x * w, s * 0.021, z), (w * 0.34, 0.010, h), 'Paint', '#dccfae', bevel=0.004) for s in (-1, 1)]
    for s in (-1, 1): d.cyl((w - 0.07, s * 0.045, 1.0), 0.010, 0.05, 'Steel', BRASS, rot=(90, 0, 0), seg=12); d.ball((w - 0.07, s * 0.075, 1.0), 0.028, 'Steel', BRASS, seg=16)
    m.merge(d, Matrix.Translation(spot(X1 - 0.03, D0 + 0.03)) @ turn(z=-4)); m.box(spot(X1 - 0.003, D1 + 0.24, 1.18), (0.012, 0.075, 0.115), 'Plastic', WHITE, bevel=0.004); m.box(spot(X1 - 0.012, D1 + 0.24, 1.185), (0.012, 0.014, 0.028), 'Plastic', CREAM, bevel=0.002, rot=(0, 15, 0))


def street(m, col, up=0.0, trim=TIMBER):
    """The door for cars, in four panels, the top one with windows. up: how far it's open."""
    a, b = GX - GW / 2, GX + GW / 2; q = GH / 4
    for x in (a, b): block(m, x - 0.05, x + 0.05, 0, GH + 0.05, Z1 - 0.03, Z1 + 0.14, 'Panel', trim, bevel=0.008)
    block(m, a - 0.05, b + 0.05, GH, GH + 0.10, Z1 - 0.03, Z1 + 0.14, 'Panel', trim, bevel=0.008)
    for s, x in ((1, a + 0.06), (-1, b - 0.06)): m.tube([spot(x, Z1 - 0.05, 0.02), spot(x, Z1 - 0.05, GH - 0.10), spot(x, Z1 - 0.13, GH + 0.10), spot(x, Z1 - 0.36, GH + 0.17), spot(x, Z1 - 2.3, GH + 0.19)], 0.016, 'Steel', '#a9adb1', seg=8, smooth_path=4); [block(m, x - 0.012, x + 0.012, GH + 0.19, HIGH, Z1 - q_ - 0.01, Z1 - q_ + 0.01, 'Steel', '#a9adb1') for q_ in (0.9, 2.2)]
    for k in range(4):
        y0 = k * q + up
        if y0 + q > GH + 0.02:  # that one lies under the ceiling
            n = (y0 - GH) / q; z = Z1 - 0.40 - n * q; block(m, a + 0.07, b - 0.07, GH + 0.17, GH + 0.21, z - q + 0.01, z, 'Paint', col, bevel=0.006); continue
        z0 = Z1 + 0.012; hole = k == 3
        if not hole: block(m, a + 0.05, b - 0.05, y0 + 0.004, y0 + q - 0.004, z0, z0 + 0.04, 'Paint', col, bevel=0.006)
        for i in range(4):
            u0 = a + 0.05 + (GW - 0.10) * i / 4; u1 = u0 + (GW - 0.10) / 4
            if hole:
                for v0, v1, w0, w1 in ((u0, u1, y0 + 0.004, y0 + 0.10), (u0, u1, y0 + q - 0.10, y0 + q - 0.004), (u0, u0 + 0.06, y0, y0 + q), (u1 - 0.06, u1, y0, y0 + q)): block(m, v0, v1, w0, w1, z0, z0 + 0.04, 'Paint', col, bevel=0.003, seg=1)
                block(m, (u0 + u1) / 2 - 0.010, (u0 + u1) / 2 + 0.010, y0 + 0.09, y0 + q - 0.09, z0 + 0.008, z0 + 0.03, 'Paint', col)
            else: block(m, u0 + 0.05, u1 - 0.05, y0 + 0.075, y0 + q - 0.075, z0 - 0.010, z0 + 0.01, 'Paint', shade(col, 1.05), bevel=0.008)
    m.box(spot(GX, Z1 - 0.012, up + q * 0.9), (0.16, 0.03, 0.035), 'Steel', '#a9adb1', bevel=0.006)
    m.part = 'Drive'; z = Z1 + 2.6; m.quad([spot(GX - 5, z, -1.6), spot(GX + 5, z, -1.6), spot(GX + 5, z, 5), spot(GX - 5, z, 5)][::-1], 'Drive', WHITE); m.part = 'Body'
    if up: block(m, a - 0.6, b + 0.6, -0.06, -0.012, Z1 + 0.02, Z1 + 2.6, 'Floor', '#77757a'); block(m, a, b, -0.02, 0.0, Z1 - 0.02, Z1 + 0.14, 'Floor', '#6a6870')


def floor(m, col, tiles=None):
    if not tiles: m.quad([spot(X0, Z1), spot(X0, Z0), spot(X1, Z0), spot(X1, Z1)][::1], 'Floor', col, cuts=3); return
    nx, nz = 17, 17
    for i in range(nx):
        for j in range(nz): x, z = X0 + (X1 - X0) * i / nx, Z0 + (Z1 - Z0) * j / nz; m.quad([spot(x, z + (Z1 - Z0) / nz), spot(x, z), spot(x + (X1 - X0) / nx, z), spot(x + (X1 - X0) / nx, z + (Z1 - Z0) / nz)], 'Gloss', tiles[(i + j) % 2])


def cue(m, a, b, col='#4e2f1d'):
    a, b = Vector(a), Vector(b); at_ = lambda t: a.lerp(b, t)
    m.tube([at_(0), at_(0.02)], 0.0145, 'Rubber', INK, seg=12); m.tube([at_(0.02), at_(0.24)], [0.0142, 0.0128], 'Panel', col, seg=12); m.tube([at_(0.24), at_(0.40)], [0.0129, 0.0118], 'Cloth', '#2b2b33', seg=12); m.tube([at_(0.40), at_(0.50)], [0.0118, 0.0108], 'Panel', col, seg=12); m.tube([at_(0.50), at_(0.985)], [0.0106, 0.0064], 'Panel', '#d9b27a', seg=12); m.tube([at_(0.985), at_(0.997)], 0.0064, 'Paint', WHITE, seg=12); m.tube([at_(0.997), at_(1)], 0.0060, 'Paint', '#2f6fc0', seg=12)


def rack(n=5, wood='#5a371f'):
    """For cues, on the wall. Faces -y."""
    m = Model('Rack'); w = 0.13 * n + 0.10
    m.box((0, -0.012, 1.02), (w, 0.024, 1.36), 'Panel', shade(wood, 0.8), bevel=0.008); m.box((0, -0.05, 0.40), (w, 0.10, 0.05), 'Panel', wood, bevel=0.008); m.box((0, -0.04, 1.42), (w, 0.08, 0.035), 'Panel', wood, bevel=0.008); m.box((0, -0.035, 1.70), (w + 0.06, 0.07, 0.05), 'Panel', wood, bevel=0.012)
    for k in range(n):
        x = (k - (n - 1) / 2) * 0.13
        if k != 1: cue(m, (x, -0.055, 0.428), (x, -0.055, 1.70 - 0.06), ('#4e2f1d', '#7a2f2a', '#24508a', '#2f6b4f', '#3a2417')[k % 5])
    return m


def posters(m, side, xs, names, y=1.72, w=0.46, h=0.69, framed=False):
    """side: a frame whose -y looks into the room, x along the wall."""
    for i, (x, n) in enumerate(zip(xs, names)): m.merge(lounge.Framed(n, w, h) if framed else room.Pinned(n, w, h, True), side @ at((x, -0.006, y), (0, (0 if framed else (-1.5, 1.2, 0.6)[i % 3]), 0)))


LEFT_, FAR_, RIGHT_, NEAR_ = move(-X0, 0, 0) @ turn(z=-90), move(0, -Z1, 0) @ turn(z=180), move(-X1, 0, 0) @ turn(z=90), move(0, -Z0, 0)
# On these x is: LEFT_ the plan's z, FAR_ the plan's x, RIGHT_ minus the plan's z, NEAR_ minus the plan's x.


def bike(m, col):
    """A BMX, standing. Its front to +x, on z = 0."""
    r = 0.245; W0, W1 = (-0.46, 0, r), (0.46, 0, r)
    for c in (W0, W1):
        m.ring(c, r - 0.024, 0.025, 'Rubber', BLACK, seg=44, sides=10, rot=(90, 0, 0)); m.ring(c, r - 0.052, 0.009, 'Steel', '#c4c8cb', seg=44, sides=6, rot=(90, 0, 0)); m.cyl(c, 0.022, 0.09, 'Steel', '#c4c8cb', rot=(90, 0, 0), seg=16)
        for k in range(18): a = k * math.tau / 18; m.tube([(c[0], 0.02 * (-1) ** k, c[2]), (c[0] + (r - 0.055) * math.cos(a), 0, c[2] + (r - 0.055) * math.sin(a))], 0.0015, 'Steel', '#d5d9dc', seg=4)
    B, S, H, F = (-0.09, 0, 0.27), (-0.17, 0, 0.56), (0.31, 0, 0.60), (0.335, 0, 0.51); t = lambda a, b, q=0.016: m.tube([a, b], q, 'Gloss', col, seg=12)
    t(B, S); t(S, H); t(B, F); t(H, F, 0.020)
    for s in (-1, 1): t((-0.46, s * 0.045, r), (-0.10, s * 0.02, 0.27), 0.009); t((-0.46, s * 0.045, r), (-0.17, s * 0.015, 0.53), 0.008); m.tube([(0.34, s * 0.02, 0.49), (0.36, s * 0.045, 0.46), (0.46, s * 0.05, r)], 0.012, 'Steel', '#d5d9dc', seg=10); m.tube([(0.285, 0, 0.70), (0.27, s * 0.12, 0.72), (0.25, s * 0.17, 0.86), (0.20, s * 0.32, 0.88)], 0.010, 'Steel', '#d5d9dc', seg=10, smooth_path=3); m.tube([(0.222, s * 0.25, 0.874), (0.20, s * 0.33, 0.88)], 0.016, 'Rubber', INK, seg=10); m.tube([(-0.09, s * 0.05, 0.27), (-0.09 + s * 0.11, s * 0.06, 0.27 - s * 0.10)], 0.008, 'Steel', '#d5d9dc', seg=8); m.box((-0.09 + s * 0.11, s * 0.10, 0.27 - s * 0.10), (0.09, 0.08, 0.018), 'Rubber', INK, bevel=0.004)
    m.tube([(0.31, 0, 0.58), (0.285, 0, 0.71)], 0.014, 'Steel', '#d5d9dc', seg=10); m.tube([S, (-0.19, 0, 0.64)], 0.012, 'Steel', '#d5d9dc', seg=10); m.box((-0.17, 0, 0.66), (0.24, 0.12, 0.04), 'Rubber', BLACK, bevel=0.018, seg=3); m.cyl((-0.09, 0.03, 0.27), 0.075, 0.006, 'Steel', '#c4c8cb', rot=(90, 0, 0), seg=28)
    m.box((0.30, -0.0, 0.79), (0.02, 0.17, 0.13), 'Paint', YELLOW, bevel=0.006); m.text('8', (0.314, 0, 0.79), 0.12, 'Paint', INK, 0.0005, rot=(90, 0, 90)); return m


def bench():
    """A workbench with a board of tools over it. Faces -y."""
    m = Model('Bench'); W, D, H, r = 2.3, 0.56, 0.80, random.Random(5)
    for k in range(4): m.box((0, -0.03 - (k + 0.5) * D / 4, H - 0.03), (W, D / 4 - 0.003, 0.06), 'Panel', shade('#b98650', r.uniform(0.85, 1.1)), bevel=0.004)
    for x in (-W / 2 + 0.06, W / 2 - 0.06, 0.18): [m.box((x, y, (H - 0.06) / 2), (0.08, 0.08, H - 0.06), 'Panel', '#8a5a34', bevel=0.004) for y in (-0.09, -D + 0.02)]
    m.box((-0.45, -0.30, 0.18), (1.2, 0.48, 0.03), 'Panel', '#8a5a34', bevel=0.003)
    for k in range(4): m.box((0.67, -D + 0.01, 0.17 + k * 0.155), (0.84, 0.03, 0.145), 'Paint', RED, bevel=0.005); m.box((0.67, -D - 0.013, 0.205 + k * 0.155), (0.50, 0.022, 0.018), 'Steel', '#c4c8cb', bevel=0.004)
    m.box((0.67, -0.29, 0.40), (0.86, 0.50, 0.66), 'Paint', shade(RED, 0.8), bevel=0.006)
    m.box((0, -0.008, 1.52), (W, 0.016, 1.05), 'Panel', '#c79a62', bevel=0.003)
    for i in range(44):
        for j in range(20): m.cyl((-W / 2 + 0.04 + i * 0.0517, -0.0165, 1.04 + j * 0.0517), 0.0045, 0.001, 'Paint', '#5a4024', rot=(90, 0, 0), seg=6)
    y = -0.03; steel = '#c4c8cb'
    for k, L in enumerate((0.34, 0.30, 0.26, 0.23, 0.20, 0.17)):  # spanners
        x = -1.02 + k * 0.075; m.box((x, y, 1.86 - L / 2), (0.016, 0.007, L), 'Steel', steel, bevel=0.003); [m.ring((x, y, z), 0.016, 0.006, 'Steel', steel, rot=(90, 90 * s, 0), arc=280, seg=18, sides=6) for z, s in ((1.86, 1), (1.86 - L, -1))]
    for k, c in enumerate((RED, YELLOW, '#2c6aa6', RED, '#2f8f5b')):  # screwdrivers
        x = -0.46 + k * 0.065; m.cyl((x, y, 1.82), 0.014, 0.10, 'Gloss', c, seg=8, bevel=0.004); m.cyl((x, y, 1.70), 0.004, 0.16, 'Steel', steel, seg=8)
    for x, c in ((0.02, '#8a5a34'), (0.17, RED)): m.box((x, y, 1.66), (0.026, 0.02, 0.30), 'Panel', c, bevel=0.006); m.box((x, y, 1.82), (0.13, 0.034, 0.036), 'Steel', '#6d6e73', bevel=0.006)
    m.slab([(-0.26, 0.0), (0.26, 0.045), (0.26, 0.075), (-0.26, 0.13)], 0.003, 'Steel', steel, m=move(0.58, y, 1.70) @ turn(x=90)); m.box((0.36, y, 1.765), (0.12, 0.024, 0.14), 'Panel', '#8a5a34', bevel=0.012)
    m.ring((1.0, y - 0.02, 1.72), 0.12, 0.020, 'Rubber', '#e8792a', rot=(90, 0, 0)); m.ring((1.0, y - 0.03, 1.71), 0.085, 0.016, 'Rubber', '#e8792a', rot=(90, 0, 0))
    m.tube([(-0.95, y, 1.30), (-0.95, y, 1.38), (-0.62, y, 1.38), (-0.62, y, 1.30)], 0.008, 'Steel', steel, seg=8)
    # On it: a vise, a radio, paint, and a jar of screws.
    m.box((-0.92, -0.44, H + 0.05), (0.13, 0.16, 0.10), 'Steel', '#2c5a7a', bevel=0.012); [m.box((-0.92, q, H + 0.13), (0.17, 0.05, 0.08), 'Steel', '#2c5a7a', bevel=0.008) for q in (-0.40, -0.52)]; m.tube([(-1.02, -0.64, H + 0.06), (-0.82, -0.64, H + 0.06)], 0.007, 'Steel', steel, seg=8)
    m.merge(stored('Boombox'), move(0.75, -0.24, H) @ turn(z=8)); [(m.cyl((x, q, H + 0.065), 0.055, 0.13, 'Steel', steel, seg=24, bevel=0.004), m.cyl((x, q, H + 0.06), 0.0558, 0.085, 'Paint', c, seg=24)) for x, q, c in ((0.12, -0.16, '#2c6aa6'), (0.25, -0.20, RED), (0.17, -0.30, YELLOW))]
    for k in range(5): m.cyl((-0.52 + k * 0.10, -0.14, H + 0.045), 0.035, 0.09, 'Gloss', ('#b9a06a', '#9ba0a5', '#8a6a3a')[k % 3], seg=18, bevel=0.006); m.cyl((-0.52 + k * 0.10, -0.14, H + 0.098), 0.036, 0.018, 'Paint', RED, seg=18)
    return m


def shelves(W=1.7, H=1.95):
    """Steel ones, with what every garage keeps. Faces -y."""
    m = Model('Shelves'); D = 0.42
    for x in (-W / 2, W / 2): [m.box((x, y, H / 2), (0.035, 0.035, H), 'Steel', '#6d7780', bevel=0.003) for y in (-0.03, -D)]
    for z in (0.18, 0.76, 1.32, 1.90): m.box((0, -D / 2 - 0.01, z), (W, D, 0.03), 'Steel', '#8a949c', bevel=0.004)
    def b(x, z, w, h, d=0.34, col='#b98c5a', words=None): m.merge(boxed(w, h, d, col, words), move(x, -D / 2 - 0.01, z + 0.015))
    b(-0.55, 0.18, 0.50, 0.38, words='XMAS'); b(0.02, 0.18, 0.46, 0.30, col='#c79a62', words='TAPES'); b(0.56, 0.18, 0.44, 0.42, words='DO NOT OPEN'); b(-0.58, 0.76, 0.40, 0.30, col='#c79a62', words='CAMPING'); b(0.50, 0.76, 0.54, 0.34, words='OLD GAMES'); b(-0.40, 1.32, 0.60, 0.36, words='HALLOWEEN'); b(0.30, 1.32, 0.42, 0.26, col='#2c6aa6'); b(0.55, 1.90, 0.40, 0.28, words='VHS')
    m.ball((-0.12, -0.2, 0.775 + 0.12), 0.12, 'Rubber', '#d8702a', seg=24); m.cyl((-0.45, -0.22, 2.02), 0.15, 0.20, 'Gloss', '#2a6fb0', seg=28, bevel=0.02); return m


def boxed(w, h, d, col, words):
    k = Model('Box'); k.box((0, 0, h / 2), (w, d, h), 'Paint', col, bevel=0.005); k.box((0, 0, h + 0.0005), (w * 0.99, 0.05, 0.002), 'Paint', shade(col, 1.25))
    if words: k.text(words, (0, -d / 2 - 0.001, h * 0.48), min(h * 0.34, w * 1.35 / max(4, len(words))), 'Paint', INK, 0.0004)
    return k


def tyres(m, x, z, n=3):
    for k in range(n): t = Model('T'); furniture.tyre(t, (0, 0, 0), 0.30, 0.19, 1); m.merge(t, Matrix.Translation(spot(x + 0.015 * (k % 2), z, 0.098 + k * 0.194)) @ turn(y=-90) @ turn(x=k * 25))


def tube_light(m, x, z, long=1.2):
    """A fluorescent one under the ceiling, along x."""
    c = spot(x, z, HIGH); m.part = 'Near'; m.box(c + Vector((0, 0, -0.03)), (long + 0.1, 0.16, 0.05), 'Paint', WHITE, bevel=0.006); [m.tube([c + Vector((-long / 2, y, -0.075)), c + Vector((long / 2, y, -0.075))], 0.014, 'Glow', '#dfeee8', seg=10) for y in (-0.04, 0.04)]; m.part = 'Body'


def stool(col, h=0.62):
    m = Model('Stool'); m.lathe([(0.16, h - 0.035), (0.172, h - 0.02), (0.165, h + 0.01), (0.12, h + 0.022), (0, h + 0.025)], 'Gloss', col, seg=36); m.lathe([(0.168, h - 0.052), (0.172, h - 0.045), (0.172, h - 0.022), (0.168, h - 0.018)], 'Steel', '#d5d9dc', seg=36); m.ring((0, 0, 0.20), 0.150, 0.008, 'Steel', '#d5d9dc', seg=36)
    for k in range(4): a = math.radians(45 + 90 * k); m.tube([(0.10 * math.cos(a), 0.10 * math.sin(a), h - 0.04), (0.175 * math.cos(a), 0.175 * math.sin(a), 0)], 0.011, 'Steel', '#d5d9dc', seg=10)
    return m


def neon(m, side, x, y, words, col, size=0.26, wide=None):
    keep, m.place = m.place, m.place @ side; w = wide or 0.62 * size * len(words) + 0.2; m.box((x, -0.018, y), (w, 0.024, size * 1.75), 'Paint', '#17181b', bevel=0.01); m.text(words, (x, -0.045, y), size, 'Glow', col, deep=0.007, fine=4)
    m.tube([(x + a * (w / 2 - 0.04), -0.045, y + b * (size * 0.875 - 0.04)) for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1), (-1, -0.98))], 0.006, 'Glow', '#4ad0ff' if col != '#4ad0ff' else '#ff3f8e', seg=8); m.place = keep


# ---------------------------------------------------------------- the three

def Work(m):
    """A garage first: a workbench, shelves and bikes, with room made for the table."""
    shell(m, '#d9d5c6', low='#76858c'); street(m, '#efe9d8'); floor(m, '#8d8b88')
    for x, z, r, c in ((-9.3, -1.55, 0.20, '#5d5b5a'), (-9.12, -1.42, 0.08, '#5d5b5a'), (-6.4, 1.6, 0.13, '#666463')): m.cyl(spot(x, z, 0.0006), r, 0.0008, 'Floor', c, seg=30)
    m.merge(bench(), LEFT_ @ move(0.35, 0, 0)); m.merge(shelves(), RIGHT_ @ move(-1.55, 0, 0)); m.merge(bike(Model('B'), RED), standing(-9.70, 2.28, 0, 8)); tyres(m, -6.02, 2.28); m.part = 'Near'; m.merge(rack(5), NEAR_ @ move(8.55, 0, 0)); m.part = 'Body'
    hung = Model('H'); bike(hung, '#2c6aa6'); m.part = 'Near'; m.merge(hung, Matrix.Translation(spot(-7.15, Z0 + 0.12, 1.22)) @ turn(y=0)); [m.tube([spot(-7.15 + s * 0.46, Z0, 1.72), spot(-7.15 + s * 0.46, Z0 + 0.16, 1.72), spot(-7.15 + s * 0.46, Z0 + 0.17, 1.76)], 0.009, 'Steel', INK, seg=8) for s in (-1, 1)]; m.part = 'Body'
    posters(m, LEFT_, (-1.35,), ('PosterApex',))
    for x in (-9.4, -6.3): tube_light(m, x, 0.05); lit('AREA', x, 2.48, 0.05, 34, 1.0, (0.86, 0.95, 1.0))


def Band(m):
    """Where the band practises: the door half up on the evening, drums and an amp in the corner, a couch to watch from."""
    shell(m, '#c9803c', planks='#8f5f38', ceiling='#d8cdb4'); street(m, '#b8432f', up=1.06); floor(m, '#86776a')
    oval(m)
    d = Model('D'); furniture.DrumKit(d); m.merge(d, standing(-9.62, 1.95, 0, 140)); a = Model('A'); furniture.GuitarAmp(a); m.merge(a, standing(-10.10, 0.88, 0, 90)); m.merge(stored('Guitar'), standing(-10.12, 0.30, 0, 90))
    couch = lounge.Loveseat(2, '#2f6b4f'); m.merge(couch, standing(-9.90, -1.05, 0, 90)); s = Model('S'); furniture.StereoTower(s); m.merge(s, standing(-5.62, 0.10, 0, 270)); m.merge(rack(4), RIGHT_ @ move(-1.05, 0, 0))
    neon(m, LEFT_, -1.05, 1.86, 'LOUD', '#ff5a4a', 0.27); lit('AREA', X0 + 0.25, 1.86, -1.05, 6, 0.6, (1.0, 0.35, 0.28), (X0 + 2, 1.4, -1.05))
    posters(m, LEFT_, (0.45, 1.10, 1.78), ('PosterAces', 'PosterSunrise', 'PosterBroadside')); posters(m, RIGHT_, (0.55,), ('PosterZombies',)); m.part = 'Near'; posters(m, NEAR_, (9.4, 8.75, 8.1), ('PosterMasquerade', 'PosterApex', 'PosterTightrope')); m.part = 'Body'
    m.merge(props.Beanbag(), standing(-5.95, 1.95, 0, 235)); m.merge(bike(Model('B'), '#1f8a86'), standing(-6.9, Z0 + 0.32, 0, 4), part='Near'); lit('AREA', PX, 2.52, PZ, 26, 2.4, (1.0, 0.76, 0.50))
    lit('AREA', GX, 0.6, Z1 + 1.1, 16, 1.6, (0.80, 0.50, 0.72), (GX, 0.3, 0))


def oval(m):
    """The rug under the table."""
    n = 60
    for k, (r0, r1, c) in enumerate(((0, 0.62, '#b8432f'), (0.62, 0.72, '#e8dfc8'), (0.72, 0.84, '#e0a93a'), (0.84, 0.89, '#e8dfc8'), (0.89, 1.0, '#274b47'))):
        bm = bmesh.new(); f = lambda r, i: spot(PX + 1.95 * r * math.cos(i * math.tau / n), PZ + 1.42 * r * math.sin(i * math.tau / n), 0.012); A, B = [[bm.verts.new(f(r, i)) for i in range(n)] for r in (max(r0, 0.02), r1)]
        for i in range(n): bm.faces.new((A[i], A[(i + 1) % n], B[(i + 1) % n], B[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update()
        if bm.faces[:][0].normal.z < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
        m.add(bm, 'Cloth', c, smooth=0)


def Hall(m):
    """No car will ever stand here again: dark green, brick and checks, a counter along the wall to lean on, and a board for the score."""
    green = '#2c5145'; shell(m, green, planks='#6b4326', ceiling='#3a3230'); street(m, '#23423a'); floor(m, None, ('#d9cfb8', '#23262a')); r = random.Random(4)
    z = 0
    while z < HIGH:  # brick on the left
        y = Z0 - (0.112 if round(z / 0.075) % 2 else 0)
        while y < Z1: a, b = max(y, Z0), min(y + 0.215, Z1); (b - a > 0.03) and block(m, X0 - 0.01, X0 + 0.028 + r.uniform(0, 0.005), z, min(z + 0.065, HIGH), a, b, 'Stone', shade(r.choice(['#a8482f', '#9a3f2a', '#b4553a', '#8a3a28']), r.uniform(0.86, 1.06))); y += 0.225
        z += 0.075
    m.quad([spot(X0 + 0.02, Z0, 0), spot(X0 + 0.02, Z1, 0), spot(X0 + 0.02, Z1, HIGH), spot(X0 + 0.02, Z0, HIGH)][::-1], 'Stone', '#93877a')
    brick = LEFT_ @ move(0, -0.035, 0); neon(m, brick, 0.05, 1.98, 'EIGHT BALL', '#ff5a4a', 0.25, 1.75); lit('AREA', X0 + 0.3, 1.98, 0.05, 9, 1.0, (1.0, 0.35, 0.28), (X0 + 2, 1.5, 0.05))
    block(m, X0 + 0.03, X0 + 0.34, 0.92, 0.965, -1.9, 1.9, 'Panel', '#7c4f2e', bevel=0.010); [block(m, X0 + 0.03, X0 + 0.28, 0.72, 0.92, q - 0.03, q + 0.03, 'Panel', '#4e2f1d', bevel=0.006) for q in (-1.7, 0, 1.7)]
    for q, c in ((-1.25, '#a3262c'), (-0.45, '#a3262c'), (0.45, '#a3262c'), (1.25, '#a3262c')): m.merge(stool(c, 0.66), standing(X0 + 0.60, q))
    for q, which in ((-0.85, 'Cola'), (0.80, 'Lime')): props.can(m, which, tuple(spot(X0 + 0.19, q, 0.965 + 0.061)))
    m.merge(rack(6), RIGHT_ @ move(-0.15, 0, 0)); posters(m, FAR_, (-9.85,), ('PosterAces',), framed=True); posters(m, FAR_, (-5.92,), ('PosterApex',), framed=True); posters(m, RIGHT_, (-1.05, -1.75), ('PosterBroadside', 'PosterMasquerade'), framed=True)
    # The score: a wooden board with beads on two wires, and what's chalked up below.
    m.part = 'Near'; keep, m.place = m.place, m.place @ NEAR_ @ move(8.35, 0, 1.68); m.box((0, -0.015, 0), (1.35, 0.03, 0.66), 'Panel', '#5a371f', bevel=0.010); m.box((0, -0.028, -0.09), (1.23, 0.012, 0.38), 'Paint', '#222a27', bevel=0.002)
    for y, a, c in ((0.235, 4, '#e8dfc8'), (0.165, 2, '#a3262c')): m.tube([(-0.60, -0.05, y), (0.60, -0.05, y)], 0.0035, 'Steel', BRASS, seg=6); [m.cyl((-0.56 + 0.042 * k + (0.55 if k >= a else 0), -0.05, y), 0.021, 0.034, 'Gloss', c, rot=(0, 90, 0), seg=16, bevel=0.005) for k in range(15)]
    for w, x, y, s, c in (('ME', -0.32, 0.04, 0.10, '#f6d99a'), ('YOU', 0.32, 0.04, 0.10, '#f6d99a'), ('IIII II', -0.32, -0.12, 0.13, '#e6e2d4'), ('IIII I', 0.32, -0.12, 0.13, '#e6e2d4')): m.text(w, (x, -0.0345, y), s, 'Paint', c, 0.0004)
    m.box((0, -0.0345, -0.08), (0.006, 0.001, 0.32), 'Paint', '#e6e2d4'); m.place = keep
    m.merge(lounge.Loveseat(3, '#7a2f2a', cushions=((-0.7, '#e0a93a', -8), (0.7, '#274b47', 8))), standing(-6.95, Z0 + 0.44, 0, 0)); m.part = 'Body'; m.merge(plant(), standing(-5.72, 2.28, 0, 20)); lit('AREA', PX, 2.54, PZ, 20, 2.6, (1.0, 0.72, 0.44))


MAKE = {'work': Work, 'band': Band, 'hall': Hall}.get(WHICH)
if WHICH != 'now':
    plain_room, plain_movable = kitchen.Room, room.movable
    def Room(m, wall, block):
        first = [True]
        def holed(m_, frame, length, holes, **k):
            if first[0]: first[0] = False; holes = [(D0 + DEEP, D1 + DEEP, 0, DTALL)]
            wall(m_, frame, length, holes, **k)
        plain_room(m, holed, block)
    kitchen.Room = Room
    room.movable = lambda: [x for x in plain_movable() if x[0] not in ('PosterBroadside', 'PosterSunrise')]

VIEWS = {'kitchen': ((-4.02, 1.62, -2.34), (-6.00, 0.92, -1.12), 66), 'inside': ((-5.80, 1.78, -2.15), (-8.35, 0.62, 0.65), 66), 'back': ((-10.02, 1.86, 2.40), (-7.30, 0.62, -0.60), 66)}
if WHICH == 'band': VIEWS['back'] = ((-6.2, 1.80, 2.45), (-8.35, 0.62, -0.60), 66); VIEWS['inside'] = ((-5.62, 1.72, -1.85), (-8.50, 0.66, 0.95), 66)
EYE = (PX, 1.28, PZ)  # where 'around' is seen from, for the page's game


def build(balls=True):
    cloth, wood, dark, shades, warm = LOOK; made = look.scene(True)
    if WHICH == 'now': look.light(); return made, [], []
    g = Model('Garage'); MAKE(g); _, a = g.objects(); t = table.Table(cloth, wood, dark); _, b = t.objects(False); l = table.Lamp(shades); _, c = l.objects(False)
    for o in b + c: o.location = spot(PX, PZ)
    if balls:
        k = Model('Balls'); R = table.BALL; cols = ['#f3efe4', '#f0b429', '#2456b0', '#c8322c', '#5b2f8f', '#e0701f', '#1f7a48', '#7a2030', '#17171a']; r = random.Random(12)
        def one(n, x, y):
            c = Vector((x, y, table.HIGH + R)); col = cols[n if n < 9 else n - 8]; q = turn(x=r.uniform(-50, 50), y=r.uniform(-60, 60), z=r.uniform(0, 360))
            if n < 9: k.ball(c, R, 'Gloss', col, seg=28)
            else: k.ball(c, R * 0.998, 'Gloss', '#f3efe4', seg=28); h = R * 0.56; k.lathe([(math.sqrt(max(0, (R * 1.002) ** 2 - z * z)), z) for z in [-h + 2 * h * i / 10 for i in range(11)]], 'Gloss', col, c=c, rot=(r.uniform(20, 70), r.uniform(-40, 40), 0), seg=32, caps=False)
        one(0, -0.52, 0.10); order = [1, 9, 2, 10, 8, 3, 11, 4, 12, 5, 13, 6, 14, 7, 15]; i = 0
        for row in range(5):
            for q in range(row + 1): one(order[i], table.HL / 2 + row * R * 1.745, (q - row / 2) * R * 2.02); i += 1
        _, d = k.objects(False)
        for o in d: o.location = spot(PX, PZ)
        k = Model('Cue'); cue(k, (-1.62, 0.32, table.HIGH + 0.205), (-0.56, 0.115, table.HIGH + 0.040)); [setattr(o, 'location', spot(PX, PZ)) for o in k.objects(False)[1]]; made += d
    look.light(('lamps',)); sc = bpy.context.scene
    for x in (-0.62, 0, 0.62): lit('POINT', PX - x, 1.60 + 0.03, PZ, 6, 0.045, warm)
    for kind, p, power, size, col, to in LIGHTS:
        q = bpy.data.lights.new('G', kind); q.energy, q.color = power, col; setattr(q, 'size' if kind == 'AREA' else 'shadow_soft_size', size); o = bpy.data.objects.new('G', q); o.location = p; sc.collection.objects.link(o)
        if to is not None: o.rotation_euler = (to - o.location).to_track_quat('-Z', 'Y').to_euler()
    for o in a + b + c:
        if o.name.startswith('Drive'): o.visible_shadow = o.visible_diffuse = False
        if o.name.split('.')[0].endswith('_Glow'): o.visible_shadow = False
    if 'Drive' in bpy.data.materials:
        for i in range(3): bpy.data.materials['Drive'].node_tree.nodes['Eye'].inputs[i].default_value = EYE[i]
    return made + a, b, c


def split(objs):
    """One mesh of these, and which of its triangles you see from above: those are painted from there."""
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    ob = objs[0]; bpy.context.view_layer.objects.active = ob; bpy.ops.object.join(); bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.normal_update()
    top = [f for f in bm.faces if f.normal.z > 0.3 and f.calc_center_median().z > table.HIGH - 0.02]; bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.z < -0.6 and f.calc_center_median().z > 0.3 and f.calc_center_median().z < 1], context='FACES')
    top = [f for f in bm.faces if f.normal.z > 0.3 and table.HIGH - 0.02 < f.calc_center_median().z < 1]; tris = [[tuple(v.co) for v in f.verts] for f in top]; bm.to_mesh(ob.data); bm.free(); return ob, tris


def write(name, tris):
    """tris: corners (x, y, z, u, v), three by three."""
    import json; seen, P, U, F = {}, [], [], []
    for c in tris:
        k = tuple(round(q * 10000) for q in c[:3]) + tuple(round(q * 20000) for q in c[3:])
        if k not in seen: seen[k] = len(seen); P += k[:3]; U += k[3:]
        F.append(seen[k])
    open(os.path.join(PAGE, f'{name}.js'), 'w').write(f'// Written by garage.py: corners in tenths of a millimetre, their place on the picture in 1/20000, and which three make a triangle.\nself.MESH=self.MESH||{{}};MESH.{name}={json.dumps(dict(p=P, u=U, f=F), separators=(",", ":"))};\n'); print(name, len(P) // 3, 'corners', len(F) // 3, 'triangles')


def bake(ob, name, size, samples, skip=()):
    """Paints it with the light that falls on it: name.png, and the mesh for the page's game. skip: triangles that have a picture already."""
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True); me = ob.data; bpy.context.view_layer.objects.active = ob; lay = me.uv_layers.new(name='Bake'); me.uv_layers.active = lay; done = {frozenset(tuple(round(q, 5) for q in c) for c in t) for t in skip}
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=math.radians(60), island_margin=0.003, area_weight=0.0, correct_aspect=True); bpy.ops.object.mode_set(mode='OBJECT')
    im = bpy.data.images.new(name, size, size, float_buffer=True)
    for s in ob.material_slots: n = s.material.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; s.material.node_tree.nodes.active = n
    sc = bpy.context.scene; sc.render.engine = 'CYCLES'; sc.cycles.samples = samples; sc.cycles.max_bounces = 5; sc.render.bake.margin = 6
    bpy.ops.object.bake(type='COMBINED', pass_filter={'EMIT', 'DIRECT', 'INDIRECT', 'DIFFUSE'}, use_clear=True); sc.view_settings.view_transform, sc.view_settings.exposure = 'AgX', EXPOSURE; sc.render.image_settings.file_format = 'PNG'; im.save_render(os.path.join(WORK, f'{WHICH}-{name}.png'), scene=sc)
    if WHICH == 'work':
        uv = me.uv_layers['Bake'].data; out = []
        for p in me.polygons:
            c = [tuple(me.vertices[v].co) for v in p.vertices]
            if frozenset(tuple(round(q, 5) for q in v) for v in c) not in done: out += [(*v, *uv[l].uv) for v, l in zip(c, p.loop_indices)]
        write(name, out)


EXPOSURE = 1.15
if __name__ == '__main__':
    a = [x for x in sys.argv[1:] if x[0] != '-' and x != WHICH]; small = '--small' in sys.argv; size = (640, 360) if small else (1280, 720); samples = int(a.pop()) if a and a[-1].isdigit() else 32; views = a or ['kitchen', 'inside', 'back', 'plan']
    game = 'around' in views or 'sides' in views; stills = [v for v in views if v in VIEWS] + [v for v in views if v == 'plan']
    if stills:
        kit.clear(); LIGHTS.clear(); made, t, l = build()
        for v in stills:
            if v == 'plan':
                for o in made + t + l:
                    if o.type != 'MESH': continue
                    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=o.matrix_world.inverted() @ Vector((0, 0, 1.52)), plane_no=(0, 0, 1), clear_outer=True); bm.to_mesh(o.data); bm.free()
                q = bpy.data.lights.new('L', 'AREA'); q.energy, q.size, q.color = 1500, 10.0, (1.0, 0.94, 0.86); o = bpy.data.objects.new('L', q); o.location = spot(-3, -2.0, 7); bpy.context.scene.collection.objects.link(o)
                c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(c); c.location = spot(-2.9, -2.15, 9); c.rotation_euler = (0, 0, math.pi); c.data.type = 'ORTHO'; c.data.sensor_fit = 'HORIZONTAL'; c.data.ortho_scale = 19.4
            else:
                c = look.camera(*VIEWS[v], size)
                if 'Drive' in bpy.data.materials:
                    for i in range(3): bpy.data.materials['Drive'].node_tree.nodes['Eye'].inputs[i].default_value = VIEWS[v][0][i]
            kit.render(os.path.join(WORK, f'{WHICH}-{v}.png'), c, size, samples, (0.012, 0.013, 0.02), exposure=0.25 if v == 'plan' else EXPOSURE)
    if game:  # the garage all round, without the table and its lamp but with their shadows, and those two by themselves
        kit.clear(); LIGHTS.clear(); made, t, l = build(False)
        for o in t + l: o.visible_camera = o.visible_glossy = False
        c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(c); c.location = spot(EYE[0], EYE[2], EYE[1]); c.rotation_euler = (math.radians(90), 0, 0); c.data.type = 'PANO'
        try: c.data.panorama_type = 'EQUIRECTANGULAR'
        except Exception: c.data.cycles.panorama_type = 'EQUIRECTANGULAR'
        if 'around' in views: kit.render(os.path.join(WORK, f'{WHICH}-around.png'), c, (1024, 512) if small else (3072, 1536), max(4, samples // 2), (0.012, 0.013, 0.02), exposure=EXPOSURE)
        t, top = split(t); l, _ = split(l); t.visible_camera = True; w, h = 2 * table.OUTX + 0.02, 2 * table.OUTY + 0.02; wide = 512 if small else 2048
        c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(c); c.location = spot(PX, PZ, 1.5); c.data.type = 'ORTHO'; c.data.sensor_fit = 'HORIZONTAL'; c.data.ortho_scale = w
        if 'around' in views: kit.render(os.path.join(WORK, f'{WHICH}-top.png'), c, (wide, round(wide * h / w)), samples, (0.012, 0.013, 0.02), exposure=EXPOSURE)
        if WHICH == 'work': write('top', [(x, y, z, x / w + 0.5, y / h + 0.5) for f in top for x, y, z in f])
        bake(t, 'sides', 256 if small else 1024, samples if small else 64, top); bake(l, 'lamp', 256 if small else 512, samples if small else 64)
