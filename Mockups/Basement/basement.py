"""A basement under the garage, with its door in the kitchen's near wall, next to the height chart. What's been bought and isn't in the bedroom is kept there: on shelves, and in piles around them.
Made with the room's own tools (Art/Den). Nothing in there is changed: this only puts other numbers and walls into it for as long as it runs.

    python3 basement.py now|cellar [kitchen open down hallway plan cut below stairs room back shelf ...] [samples] [--small] [--have=34]

kitchen, open, down, hallway, plan, cut: the way there. below: the basement from above. stairs, room, back, shelf: inside. --have: how many of the 34 things there are in it.
"""
import ast, math, os, random, re, sys
HERE = os.path.dirname(os.path.abspath(__file__)); os.environ.setdefault('DEN_WORK', os.path.join(HERE, 'work')); sys.path.insert(0, os.path.join(HERE, '..', '..', 'Art', 'Den'))
PAGE = HERE
from base import *
import base
WHICH = next(a for a in sys.argv[1:] if a in ('now', 'cellar')); NOW = WHICH == 'now'

# ---------------------------------------------------------------- the floor plan, with room made for the stairs. x to the right, y up, z to the front door
BACK = 1.07                                                # how much further back the bedroom is
DOOR0, DOOR1, DTOP = -4.86, -4.06, 2.02                    # the new door, along the kitchen's near wall. The height chart is at -3.65
S0, S1, SX1, SX0 = -3.57, -2.62, -4.00, -8.68              # the stairwell, between that wall and the bedroom: from where to where
LOW, UNDER = -2.62, -0.24                                  # the basement's floor, and what's under the garage's
LIP, STEPS, TREAD = -4.90, 13, 0.235; RISE, FOOT = -LOW / STEPS, LIP - (STEPS - 1) * TREAD
OPEN = -5.90                                               # left of this there's a banister instead of a wall
TOP, TIP = 2.15, -4.95                                     # the ceiling over the stairs, and from where on it goes down with them
X0, X1, Z0, Z1 = -10.40, -5.30, -2.50, 2.70                # the basement: as large as the garage over it
BEDWAY = -6.11, -5.29                                      # the bedroom's doorway, now across from the bathroom's
if not NOW:
    b = PLAN['bedroom']; b[2] -= BACK; b[3] -= BACK; b[5], b[6] = BEDWAY; c = PLAN['closet']; c[0] -= BACK; c[1] -= BACK
    PLAN['switches']['Bed'] = [-2.02, BEDWAY[1] + 0.20, 1.14]
import furniture, garage, hall, kitchen, look, room
from room import block
if not NOW:
    hall.DOME = (hall.MID, 2.20, sum(BEDWAY) / 2); hall.BULB = (hall.BULB[0], hall.BULB[1], hall.BULB[2] - BACK)
    stock = room.wall
    def wall(m, frame, length, holes, **k):  # with the new door in it
        if frame == move(-kitchen.RIGHT, DEEP, 0) and abs(length - (kitchen.RIGHT - kitchen.LEFT)) < 1e-6: holes = [(kitchen.RIGHT - DOOR1, kitchen.RIGHT - DOOR0, 0, DTOP)]
        stock(m, frame, length, holes, **k)
    room.wall = wall
# What the garage's mockup had, and the game hasn't got.
for f in ast.parse(open(os.path.join(PAGE, '..', 'Garage', 'garage.py')).read()).body:
    if isinstance(f, ast.FunctionDef) and f.name in ('boxed',): exec(compile(ast.Module([f], []), 'garage', 'exec'))

kit.MATERIALS['Stock'] = ('Furniture', 0.0, 0.35, 0.0); kit.MATERIALS['Ad'] = ('ArcadeAd', 0.0, 0.35, 0.0); base.PICTURES += ('Stock', 'Ad')  # the catalogue's photos
HAVE = next((int(x[7:]) for x in sys.argv if x.startswith('--have=')), 34)
LIGHTS = []
CHROME, ENAMEL = '#d5d9dc', '#f3efe4'
def lit(kind, x, y, z, power, size, col, to=None): LIGHTS.append((kind, spot(x, z, y), power, size, col, to and spot(to[0], to[2], to[1])))


# ---------------------------------------------------------------- walls and stairs

def poly(m, pts, z, way, mat, col):
    """A flat piece of wall by its corners (x, y). way: 1 if it looks towards +z."""
    bm = bmesh.new(); f = bm.faces.new([bm.verts.new(spot(x, z, y)) for x, y in pts]); bm.normal_update()
    if f.normal.y * way > 0: bmesh.ops.reverse_faces(bm, faces=[f])
    m.add(bm, mat, col, smooth=0)


def less(a, b, holes):
    """What's left of a to b without the holes."""
    out = [(a, b)]
    for h0, h1 in holes: out = [q for u, v in out for q in ((u, min(v, h0)), (max(u, h1), v)) if q[1] - q[0] > 0.02]
    return out


def blocks(m, side, y0, y1, col, holes=(), seed=1, joint='#8d877a', vary=0.10):
    """Cinder blocks, each by itself. side: hall.looks_...; holes: (from, to, y, y) along it."""
    frame, long = side; r = random.Random(seed); keep, m.place = m.place, m.place @ frame; W, H = 0.40, 0.198; row = 0; y = y0
    xs, ys = sorted({0, long} | {q for h in holes for q in h[:2]}), sorted({y0, y1} | {q for h in holes for q in h[2:]})
    for a, b in zip(xs, xs[1:]):
        for c, d in zip(ys, ys[1:]):
            if not any(h[0] < (a + b) / 2 < h[1] and h[2] < (c + d) / 2 < h[3] for h in holes): m.quad([(a, 0.007, c), (b, 0.007, c), (b, 0.007, d), (a, 0.007, d)], 'Concrete', joint)
    while y < y1 - 0.02:
        top = min(y1, y + H); x = -W / 2 * (row % 2)
        while x < long:
            tone = shade(col, 1 + r.uniform(-vary, vary))
            for a, b in less(max(0, x), min(long, x + W), [h[:2] for h in holes if h[2] < (y + top) / 2 < h[3]]): m.box(((a + b) / 2, 0.02, (y + top) / 2), (b - a - 0.010, 0.04, top - y - 0.010), 'Concrete', tone, bevel=0.005, seg=1)
            x += W
        y += H; row += 1
    m.place = keep


def ceil_(x): return TOP if x > TIP else max(UNDER, TOP - (TIP - x) * (TOP - UNDER) / (TIP - FOOT))
def tread(x): return 0.0 if x > LIP else max(LOW, -RISE * (1 + int((LIP - x) / TREAD)))


def Way(m, open_):
    """The door, on the kitchen's side and on the stairs'."""
    hole = move(-kitchen.RIGHT, DEEP, 0)
    for x in (DOOR0, DOOR1): block(m, x - 0.014, x + 0.014, 0, DTOP, S1 - 0.01, Z0 + 0.01, 'Panel', TIMBER, bevel=0.004)
    block(m, DOOR0, DOOR1, DTOP - 0.014, DTOP + 0.014, S1 - 0.01, Z0 + 0.01, 'Panel', TIMBER, bevel=0.004); block(m, DOOR0, DOOR1, -0.02, 0.012, S1, Z0 + 0.01, 'Panel', '#7c4f2e', bevel=0.004)
    for z, s in ((Z0, 1), (S1, -1)):
        for x, t in ((DOOR0 - 0.036, -1), (DOOR1 + 0.036, 1)):
            if s < 0 and t > 0: block(m, DOOR1 - 0.004, SX1, 0, DTOP + 0.075, z - 0.022, z + 0.004, 'Panel', TIMBER, bevel=0.005); continue
            a, b = sorted((z - s * 0.004, z + s * 0.024)); block(m, x - 0.040, x + 0.040, 0, DTOP + 0.075, a, b, 'Panel', TIMBER, bevel=0.007)
        a, b = sorted((z - s * 0.004, z + s * 0.028)); block(m, DOOR0 - 0.080, min(SX1, DOOR1 + 0.080) if s < 0 else DOOR1 + 0.080, DTOP, DTOP + 0.080, a, b, 'Panel', TIMBER, bevel=0.007)
    leaf = hall.Leaf(DOOR1 - DOOR0 - 0.032, DTOP - 0.016)  # on the chart's side, and it opens over the landing: against the wall there, out of everybody's way
    m.merge(leaf, Matrix.Translation(spot(DOOR1 - 0.016, S1 + 0.040)) @ turn(z=88 * open_ + 0) @ move(0, -0.036, 0) if not open_ else Matrix.Translation(spot(DOOR1 - 0.004, S1 - 0.004)) @ turn(z=86) @ move(0, -0.036, 0))


def Stairs(m, blocks_, plaster):
    """The stairwell: plaster down to where the house ends, and the foundation below that."""
    slope = [(TIP, TOP), (FOOT, UNDER)]
    # The wall to the bedroom, and what's over the foundation on the garage's side.
    poly(m, [(SX1, UNDER), (SX1, TOP), *slope], S0, 1, 'Plaster', plaster); blocks(m, hall.looks_in(S0, SX0, SX1), LOW, UNDER, blocks_, seed=3)
    poly(m, [(DOOR0, UNDER), (DOOR0, TOP), *slope], S1, -1, 'Plaster', plaster); poly(m, [(DOOR0, DTOP), (DOOR0, TOP), (DOOR1, TOP), (DOOR1, DTOP)], S1, -1, 'Plaster', plaster); poly(m, [(DOOR1, 0), (DOOR1, TOP), (SX1, TOP), (SX1, 0)], S1, -1, 'Plaster', plaster)
    blocks(m, hall.looks_out(S1, OPEN, DOOR1), LOW, UNDER, blocks_, seed=4)
    m.quad([spot(SX1, S0, 0), spot(SX1, S1, 0), spot(SX1, S1, TOP), spot(SX1, S0, TOP)][::-1], 'Plaster', plaster); m.quad([spot(SX1, S0, 0), spot(SX1, S1, 0), spot(SX1, S1, TOP), spot(SX1, S0, TOP)], 'Plaster', plaster)
    blocks(m, hall.looks_right(SX0, S0, Z0), LOW, UNDER, blocks_, seed=5)
    m.part = 'Lid'
    for q in ([(SX1, TOP), (TIP, TOP)], slope, [(FOOT, UNDER), (SX0, UNDER)]):
        (a, h), (b, k) = q; m.quad([spot(a, S1, h), spot(a, S0, h), spot(b, S0, k), spot(b, S1, k)], 'Plaster', '#d8cdb4'); m.quad([spot(a, S1, h + 0.05), spot(a, S0, h + 0.05), spot(b, S0, k + 0.05), spot(b, S1, k + 0.05)][::-1], 'Plaster', '#b9b1a0')
    m.part = 'Body'
    # A board along the foundation's edge, down one side of it.
    for z in (S0 + 0.012,): block(m, FOOT - 0.0, SX1, UNDER - 0.03, UNDER + 0.03, z - 0.014, z + 0.014, 'Panel', TIMBER, bevel=0.005)
    # The landing, and the steps: worn wood on painted boards.
    n = 7; w = (S1 - S0) / n; r = random.Random(3)
    for i in range(n): block(m, LIP - 0.022, SX1, -0.030, 0, S0 + i * w + 0.0015, S0 + (i + 1) * w - 0.0015, 'Panel', shade('#8a5a34', r.uniform(0.86, 1.08)), bevel=0.004)
    for k in range(1, STEPS + 1):
        x, y = LIP - (k - 1) * TREAD, -k * RISE; block(m, x - 0.004, x + 0.016, y, y + RISE - 0.030, S0 + 0.03, S1 - 0.03 if x > OPEN else S1 + 0.05, 'Paint', shade('#d9cfb4', r.uniform(0.92, 1.0)))
        if k < STEPS: block(m, x - TREAD - 0.022, x, y - 0.030, y, S0 + 0.03, S1 - 0.03 if x > OPEN else S1 + 0.085, 'Panel', shade('#8a5a34', r.uniform(0.84, 1.06)), bevel=0.007, seg=2)
    dx, dy = LIP - FOOT, LOW + RISE; a = [(LIP + 0.10, 0.10), (LIP + 0.10, -0.24), (FOOT, LOW), (FOOT - 0.16, LOW), (FOOT - 0.16, LOW + 0.16)]  # the board that they're let into
    for z in (S0 + 0.001,):
        bm = bmesh.new(); f = bm.faces.new([bm.verts.new(spot(x, z, y)) for x, y in a]); g = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, -0.028, 0), verts=[v for v in g['geom'] if isinstance(v, bmesh.types.BMVert)]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Panel', TIMBER, smooth=1)
    # Boards under the open half, and the banister on it.
    n = 18; w = (OPEN - FOOT) / n
    for i in range(n):
        x = FOOT + (i + 0.5) * w; y = tread(x) - 0.030; block(m, x - w / 2 + 0.002, x + w / 2 - 0.002, LOW, y, Z0 - 0.035, Z0 - 0.015, 'Panel', shade('#7c4f2e', r.uniform(0.85, 1.08)), bevel=0.003, seg=1)
    zb = Z0 - 0.055; up = 0.80; line = lambda x: -(LIP - x) / TREAD * RISE - 0.02
    for k in range(5, STEPS):
        for t in (0.25, 0.75):
            x = LIP - (k - 1 + t) * TREAD
            if x < OPEN - 0.06: m.box(spot(x, zb, (tread(x) + line(x) + up) / 2), (0.026, 0.026, line(x) + up - tread(x)), 'Paint', '#e8dfc8', bevel=0.003, seg=1)
    p, q = spot(OPEN - 0.01, zb, line(OPEN) + up), spot(FOOT - 0.02, zb, line(FOOT) + up); m.tube([p, q], 0.030, 'Panel', TIMBER, seg=16)
    for x, y0, y1 in ((FOOT - 0.045, LOW, line(FOOT) + up + 0.10),): m.box(spot(x, zb, (y0 + y1) / 2), (0.085, 0.085, y1 - y0), 'Panel', TIMBER, bevel=0.008); m.box(spot(x, zb, y1 + 0.012), (0.11, 0.11, 0.024), 'Panel', TIMBER, bevel=0.008); m.ball(spot(x, zb, y1 + 0.058), 0.042, 'Panel', TIMBER, seg=20)
    block(m, OPEN - 0.05, OPEN + 0.05, LOW, UNDER, S1 - 0.012, Z0 + 0.012, 'Panel', TIMBER, bevel=0.006); block(m, SX0 - 0.05, SX0 + 0.05, LOW, UNDER, S1 - 0.02, Z0 + 0.012, 'Panel', TIMBER, bevel=0.006)
    block(m, SX0 - 0.05, OPEN + 0.05, UNDER - 0.17, UNDER, S1 - 0.012, Z0 + 0.014, 'Panel', TIMBER, bevel=0.008)  # the beam over it all
    # A rail along the other wall.
    z = S0 + 0.075; at_ = lambda x: spot(x, z, line(x) + 0.86); m.tube([at_(LIP + 0.10), at_(FOOT - 0.10)], 0.021, 'Panel', '#8a5a34', seg=14)
    for x in (-5.0, -6.0, -7.0, -7.7): m.tube([at_(x) + Vector((0, 0, -0.02)), at_(x) + Vector((0, 0, -0.07)), spot(x, S0, line(x) + 0.77)], 0.007, 'Steel', BRASS, seg=8, smooth_path=3)
    # The bulb over them, on a chain, and its switch by the door.
    c = spot(-5.05, (S0 + S1) / 2, 0); y = ceil_(-5.05); m.cyl(c + Vector((0, 0, y - 0.012)), 0.05, 0.03, 'Plastic', WHITE, seg=24); m.cyl(c + Vector((0, 0, y - 0.05)), 0.020, 0.05, 'Steel', BRASS, seg=16); m.ball(c + Vector((0, 0, y - 0.105)), (0.034, 0.034, 0.042), 'Glow', '#ffe0ae', seg=20)
    lit('POINT', -5.05, y - 0.13, (S0 + S1) / 2, 11, 0.035, (1.0, 0.74, 0.46)); bulb(m, -8.25, (S0 + S1) / 2, UNDER - 0.30, 9)
    hall.plate(m, hall.looks_out(S1, -8.0, SX1)[0], DOOR0 - 0.16 + 8.0, 1.18, 'switch')
    m.quad([spot(SX0, Z0, LOW), spot(SX0, S0, LOW), spot(FOOT + 0.05, S0, LOW), spot(FOOT + 0.05, Z0, LOW)], 'Floor', '#8f8a80')


def joists(m, col, sub, step=0.46):
    """What holds the garage's floor up."""
    m.part = 'Over'; m.quad([spot(X0, Z0, UNDER), spot(X0, Z1, UNDER), spot(X1, Z1, UNDER), spot(X1, Z0, UNDER)], 'Panel', sub)
    n = round((X1 - X0) / step); [block(m, x - 0.024, x + 0.024, UNDER - 0.17, UNDER, Z0, Z1, 'Panel', shade(col, 0.9 + 0.2 * ((i * 5) % 7) / 6), bevel=0.003, seg=1) for i in range(1, n) for x in [X0 + (X1 - X0) * i / n]]
    m.part = 'Body'


def post(m, col, beam):
    """A steel one in the middle, under a beam: over it stands the pool table."""
    x, z = -7.30, 0.05; block(m, X0, X1, UNDER - 0.35, UNDER - 0.17, z - 0.07, z + 0.07, 'Panel', beam, bevel=0.006)
    m.cyl(spot(x, z, (LOW + UNDER - 0.35) / 2), 0.048, UNDER - 0.35 - LOW, 'Gloss', col, seg=28); [m.box(spot(x, z, y), (0.20, 0.20, 0.014), 'Gloss', col, bevel=0.003) for y in (LOW + 0.007, UNDER - 0.357)]


WINZ, WIN = 1.05, (-0.86, -0.46)
def window(m):
    """A small one, right under the ceiling, with the evening in it."""
    a, b = WINZ - 0.38, WINZ + 0.38; m.quad([spot(X0 - 0.14, a, WIN[0]), spot(X0 - 0.14, b, WIN[0]), spot(X0 - 0.14, b, WIN[1]), spot(X0 - 0.14, a, WIN[1])][::-1], 'Glow', '#16254e'); m.quad([spot(X0 - 0.14, a, WIN[0]), spot(X0 - 0.14, b, WIN[0]), spot(X0 - 0.14, b, WIN[1]), spot(X0 - 0.14, a, WIN[1])], 'Glow', '#16254e')
    for z in (a, b, WINZ): block(m, X0 - 0.15, X0 + (0.012 if z != WINZ else -0.10), WIN[0], WIN[1], z - 0.018, z + 0.018, 'Paint', '#e8dfc8', bevel=0.004)
    for y in WIN: block(m, X0 - 0.15, X0 + 0.016, y - 0.018, y + 0.018, a - 0.018, b + 0.018, 'Paint', '#e8dfc8', bevel=0.004)
    lit('AREA', X0 + 0.06, (WIN[0] + WIN[1]) / 2, WINZ, 5, 0.5, (0.35, 0.48, 1.0), (X0 + 2.5, LOW, WINZ - 0.3))


def around(m, make, col, holes={}, **k):
    """All four walls. The near one has the way to the stairs in it."""
    y1 = UNDER; near = [(X1 - OPEN, X1 - SX0, LOW - 1, UNDER + 1)]; w = (WINZ - 0.38 - Z0, WINZ + 0.38 - Z0, *WIN)
    make(m, hall.looks_right(X0, Z0, Z1), LOW, y1, col, holes=[w], seed=11, **k); make(m, hall.looks_left(X1, Z0, Z1), LOW, y1, col, seed=12, **k); make(m, hall.looks_out(Z1, X0, X1), LOW, y1, col, seed=13, **k)
    m.part = 'Close'; make(m, hall.looks_in(Z0, X0, X1), LOW, y1, col, holes=near, seed=14, **k); m.part = 'Body'


# ---------------------------------------------------------------- pieces. All of them look along -y, their backs at y = 0

def bulb(m, x, z, y=-0.78, power=16, col=(1.0, 0.74, 0.46), shade_=None):
    """Bare, on a wire, or under a tin shade."""
    c = spot(x, z, y); m.tube([spot(x, z, UNDER - 0.02), c + Vector((0, 0, 0.07))], 0.004, 'Rubber', INK, seg=8); m.cyl(c + Vector((0, 0, 0.050)), 0.019, 0.050, 'Plastic', INK, seg=16); m.ball(c, (0.033, 0.033, 0.040), 'Glow', '#ffe0ae', seg=20)
    if shade_: m.lathe([(0.030, 0.100), (0.050, 0.095), (0.200, 0.005), (0.206, 0.0), (0.200, -0.004), (0.046, 0.086), (0.030, 0.090)][::-1], 'Gloss', shade_, c=c, seg=40, caps=False)
    lit('POINT', x, y - 0.01, z, power, 0.035, col)


def Furnace():
    m = Model('Furnace'); c = '#5f7a78'; H = 1.46
    m.box((0, -0.36, H / 2 + 0.03), (0.62, 0.70, H), 'Paint', c, bevel=0.014); m.box((0, -0.36, 0.02), (0.58, 0.66, 0.04), 'Paint', INK)
    m.box((0, -0.715, 1.08), (0.50, 0.014, 0.62), 'Paint', shade(c, 1.12), bevel=0.006); m.box((0, -0.715, 0.42), (0.50, 0.014, 0.56), 'Paint', shade(c, 0.86), bevel=0.006)
    for k in range(8): m.box((0, -0.726, 1.16 + k * 0.026), (0.36, 0.006, 0.012), 'Paint', INK, rot=(25, 0, 0))
    m.box((0, -0.7235, 0.50), (0.30, 0.006, 0.075), 'Glow', '#ff7a2a'); [m.box((x, -0.728, 0.50), (0.012, 0.010, 0.095), 'Steel', INK) for x in (-0.15, -0.09, -0.03, 0.03, 0.09, 0.15)]; [m.box((0, -0.728, z), (0.33, 0.012, 0.014), 'Steel', INK, bevel=0.003) for z in (0.455, 0.545)]
    m.cyl((0.16, -0.728, 0.92), 0.045, 0.012, 'Steel', CHROME, rot=(90, 0, 0), seg=28); m.cyl((0.16, -0.735, 0.92), 0.038, 0.004, 'Paint', WHITE, rot=(90, 0, 0), seg=28); m.box((0.165, -0.7385, 0.932), (0.003, 0.002, 0.034), 'Paint', RED, rot=(0, 30, 0)); m.box((-0.12, -0.725, 0.92), (0.16, 0.004, 0.05), 'Steel', BRASS, bevel=0.002); m.text('INFERNO', (-0.12, -0.7285, 0.914), 0.026, 'Paint', INK, 0.0006)
    # What comes out of the top: warm air for the whole house, and the smoke.
    top = UNDER - 0.17 - LOW; m.box((0, -0.38, (H + top) / 2), (0.50, 0.50, top - H), 'Steel', '#aab0b4', bevel=0.004); m.tube([(0.24, -0.08, 1.30), (0.24, 0.00, 1.42), (0.24, 0.00, top + 0.16)], 0.062, 'Steel', '#8d9296', seg=20, smooth_path=4); return m


def Heater():
    m = Model('Heater'); m.lathe([(0.215, 0.05), (0.235, 0.06), (0.235, 1.36), (0.215, 1.40), (0.08, 1.425), (0, 1.425)], 'Gloss', '#d8cdb4', c=(0, -0.27, 0), seg=44); m.lathe([(0.237, 0.30), (0.2385, 0.31), (0.2385, 0.34), (0.237, 0.35)], 'Steel', '#9a917c', c=(0, -0.27, 0), seg=44, caps=False)
    [m.cyl((0.16 * math.cos(a), -0.27 + 0.16 * math.sin(a), 0.03), 0.018, 0.06, 'Steel', INK, seg=10) for a in (0.8, 2.4, 4.0, 5.5)]; m.box((0, -0.508, 0.22), (0.15, 0.03, 0.17), 'Paint', INK, bevel=0.006); m.cyl((0, -0.53, 0.24), 0.030, 0.02, 'Plastic', RED, rot=(90, 0, 0), seg=20); m.box((0, -0.5075, 0.95), (0.15, 0.004, 0.22), 'Paint', '#f0b429', bevel=0.002)
    top = UNDER - 0.10 - LOW
    for x, c in ((-0.11, '#b8693a'), (0.11, '#b8693a')): m.tube([(x, -0.27, 1.40), (x, -0.27, top)], 0.013, 'Steel', c, seg=12)
    m.cyl((0.11, -0.27, 1.60), 0.026, 0.05, 'Steel', BRASS, seg=14); m.ring((0.11, -0.32, 1.60), 0.030, 0.006, 'Gloss', RED, rot=(90, 0, 0), seg=20); return m


def piece(m, f, x, z, a, y=0.0):
    k = Model('K'); f(k); m.merge(k, standing(x, z, LOW + y, a))
def put(m, model, x, z, a, y=0.0): m.merge(model, standing(x, z, LOW + y, a))
# ---------------------------------------------------------------- what's kept there

ORDER = [n for n in re.findall(r'^\s*Make\("([^"]+)"', open(os.path.join(kit.ROOT, 'Assets', 'Scripts', 'Core', 'Den', 'Sim', 'Furniture.cs')).read(), re.M)]  # as in the catalogue, and in Furniture.png
WORKS = ('Wider Room Kit', 'Deeper Room Kit', 'Closet on Wheels')  # done to the room itself: nothing to put away
# Everything always has the same place. (name, how wide, how high); a list is a pile, from the bottom up. If something's in use, what was on it is that much further down.
FARRACK = [(0.14, [('Chest of Drawers', 0.80, 0.46), ('Cabin Bed', 1.10, 0.36)]), (0.74, [('Stereo Tower', 0.78, 0.47), ('Home Computer', 0.56, 0.45), ('Swivel Chair', 0.50, 0.46)]),
           (1.30, [('Desk Lamp', 0.32, 0.40), ('Neon Sign', 0.80, 0.38), ('Mega Lava Lamp', 0.27, 0.45), ('Mini Hoop', 0.48, 0.40)]), (1.84, [('Pocket Pet', 0.26, 0.26), ('Wall Shelf', 0.80, 0.22), ('Space Egg', 0.26, 0.26)])]
RIGHTRACK = [(0.14, [('Race Car Bed', 1.20, 0.42), ('Guitar and Amp', 0.62, 0.48)]), (0.74, [('Round Window', 0.76, 0.46), ('Telescope', 0.86, 0.32)]),
             (1.30, [[('Dog Bone 500', 0.90, 0.17), ('Thunder Oval', 0.80, 0.17)], ('Grand Prix Set', 0.96, 0.22)]), (1.84, [('Crazy Eight', 0.88, 0.20)])]
PILES = [  # on the floor, next to the shelves: x, z, which way they look
    (-6.24, 2.64, 180, [('Giant Teddy', 0.60, 0.88), ('String Lights', 0.44, 0.26)]), (-5.36, -0.50, 270, [('Drum Kit', 0.92, 0.70), ('Bean Bag Chair', 0.74, 0.50)]), (-5.38, -1.52, 270, [('Toy Chest', 0.84, 0.46), ('Nightstand', 0.56, 0.44)]),
    (-10.32, 0.86, 90, [('Window Nook', 1.24, 0.40), ('Reading Nook', 1.14, 0.38), ('Homework Desk', 1.06, 0.24), ('Bookcase', 0.92, 0.28)])]
FIRST = ['Giant Teddy', 'Neon Sign', 'Bean Bag Chair', 'Desk Lamp', 'Cabin Bed', 'Drum Kit', 'Stereo Tower', 'Toy Chest', 'Checkerboard Rug', 'Thunder Oval', 'Race Car Bed', 'Nightstand', 'Space Egg', 'Window Nook', 'Homework Desk', 'Telescope', 'Monster Poster']
STOCK = (FIRST + [n for n in ORDER if n not in FIRST and n not in WORKS])
def got(name): return name in STOCK[:HAVE]


def photo(m, name, c, w):
    """Out of the catalogue, on whatever faces -y."""
    i = ORDER.index(name); q = 340 / 2048; u, v, e = i % 6 * q, 1 - (i // 6 + 1) * q, 0.006; x, y, z = c; uv = (u + e, v + e, u + q - e, v + q - e)
    if name == 'Vector Sector Cabinet': uv = (0.14, 0.27, 0.86, 0.27 + 0.72 * 1064 / 1480)  # that one has an ad to itself: see FurniturePhoto
    m.quad([(x - w / 2, y, z - w / 2), (x + w / 2, y, z - w / 2), (x + w / 2, y, z + w / 2), (x - w / 2, y, z + w / 2)], 'Ad' if name == 'Vector Sector Cabinet' else 'Stock', (1, 1, 1), uv=uv)


def Carton(name, w, h, d=0.46):
    """What it came in: brown cardboard, tape, its photo and its name."""
    m = Model('Carton'); r = random.Random(name); col = shade(r.choice(('#b98c5a', '#c1935f', '#b08250')), r.uniform(0.93, 1.05)); m.box((0, -d / 2, h / 2), (w, d, h), 'Paint', col, bevel=0.006)
    m.box((0, -d / 2, h + 0.0006), (w * 0.99, 0.055, 0.0016), 'Paint', '#d8b987'); m.box((w / 2 - 0.10, -d - 0.0004, h - 0.035), (0.055, 0.0012, 0.07), 'Paint', '#d8b987') if h > 0.3 else None
    k = min(h - 0.05, w * 0.52, 0.40); words = name.upper(); tall = w < 0.36
    if tall: k = min(w - 0.05, h - 0.12); m.box((0, -d - 0.0008, h - 0.03 - k / 2), (k + 0.012, 0.0016, k + 0.012), 'Paint', WHITE); photo(m, name, (0, -d - 0.0022, h - 0.03 - k / 2), k); parts, x, wide, z0 = words.rsplit(' ', 1), 0, w - 0.03, (h - 0.036 - k) / 2
    else: x0 = -w / 2 + 0.03 + k / 2; m.box((x0, -d - 0.0008, h / 2), (k + 0.012, 0.0016, k + 0.012), 'Paint', WHITE); photo(m, name, (x0, -d - 0.0022, h / 2), k); parts, wide = words.split(' ', 1) if ' ' in words else [words], w - k - 0.09; x, z0 = x0 + k / 2 + 0.03 + wide / 2, h / 2
    size = min(0.085, wide / (0.70 * max(map(len, parts))), (h - 0.06) / (1.35 * len(parts))) if not tall else min(0.030, wide / (0.70 * max(map(len, parts))), (h - 0.036 - k) / (1.45 * len(parts)))
    for i, t in enumerate(parts): m.text(t, (x, -d - 0.0010, z0 + ((len(parts) - 1) / 2 - i) * size * 1.25 - size * 0.10), size, 'Paint', INK, 0.0006, fine=2)
    return m


def Tube(name, r, h, col):
    m = Model('Tube'); m.cyl((0, 0, h / 2), r, h, 'Paint' if r < 0.06 else 'Cloth', col, seg=28, bevel=0.004)
    if r >= 0.06:
        for z in (h * 0.3, h * 0.72): m.ring((0, 0, z), r + 0.002, 0.006, 'Cloth', '#e8dfc8', seg=28, sides=6)
        [m.ring((0, 0, h + 0.001), r * q, 0.006, 'Cloth', shade(col, 0.6), seg=24, sides=6) for q in (0.3, 0.55, 0.8)]
    else: [m.cyl((0, 0, z), r + 0.003, 0.02, 'Plastic', WHITE, seg=24) for z in (0.01, h - 0.01)]
    k = 0.20 if r > 0.06 else 0.12; z = h * 0.5; m.box((0, -r - 0.010, z), (k + 0.012, 0.002, k + 0.012), 'Paint', WHITE); photo(m, name, (0, -r - 0.0118, z), k); return m


def line_up(m, row, x0, x1, y, frame, lean=1.0):
    """Boxes side by side. Every one always has the same place, so there are gaps where something's in use."""
    wide = lambda q: max(b[1] for b in q) if isinstance(q, list) else q[1]; gap = (x1 - x0 - sum(map(wide, row))) / (len(row) + 1); x = x0
    if gap < 0.01: raise ValueError(f'too much on one shelf: {row}')
    for q in row:
        x += gap + wide(q) / 2; up = y
        for n, w, h in q if isinstance(q, list) else [q]:
            if got(n): r = random.Random(n + 'x'); m.merge(Carton(n, w, h), frame @ move(x + r.uniform(-0.012, 0.012), -0.05, up) @ turn(z=r.uniform(-2.2, 2.2) * lean)); up += h + 0.002
        x += wide(q) / 2


def Rack(shelves_, L=2.18, D=0.54):
    """The garage's steel shelves, a little deeper, and what's on them."""
    m = Model('Rack')
    for x in (-L / 2, L / 2): [m.box((x, y, 0.98), (0.038, 0.038, 1.96), 'Steel', '#6d7780', bevel=0.003) for y in (-0.02, -D)]
    for y, row in shelves_: m.box((0, -D / 2 - 0.01, y - 0.016), (L, D, 0.030), 'Steel', '#8a949c', bevel=0.004); line_up(m, row, -L / 2 + 0.02, L / 2 - 0.02, y, Matrix.Identity(4))
    return m


def Pile(row, seed):
    """Boxes on top of each other, as they were put down."""
    m = Model('Pile'); r = random.Random(seed); up = 0
    for n, w, h in row:
        if got(n): m.merge(Carton(n, w, h, 0.48), move(r.uniform(-0.05, 0.05) if up else 0, 0.03 * r.uniform(-1, 0), up) @ move(0, -0.24, 0) @ turn(z=r.uniform(3, 9) * r.choice((-1, 1))) @ move(0, 0.24, 0)); up += h + 0.002
    return m


# ---------------------------------------------------------------- the basement

def Cellar(m):
    grey = '#a39c8c'; around(m, blocks, grey); joists(m, '#a9713f', '#7a5230'); post(m, '#7a2f2a', '#8a5a34'); m.quad([spot(X0, Z1, LOW), spot(X0, Z0, LOW), spot(X1, Z0, LOW), spot(X1, Z1, LOW)], 'Floor', '#8f8a80', cuts=3); window(m)
    # The furnace and the hot water in the corner, with their ducts and pipes.
    fx, hx = -9.98, -9.26; put(m, Furnace(), fx, 2.62, 180); put(m, Heater(), hx, 2.66, 180); y = UNDER - 0.17 - 0.11
    block(m, X0 + 0.10, hx + 0.30, y - 0.10, y + 0.10, 2.02, 2.42, 'Steel', '#aab0b4', bevel=0.005); [block(m, x - 0.012, x + 0.012, y - 0.108, y + 0.108, 2.012, 2.428, 'Steel', '#8d9296', bevel=0.003) for x in (-9.62, hx + 0.28)]
    for s, z, q in ((0.11, 1.90, 0), (-0.11, 1.82, 0.08)): m.tube([spot(hx + s, 2.39, UNDER - 0.12), spot(hx + s, z, UNDER - 0.20), spot(-9.95 + q, z, UNDER - 0.20), spot(-10.0 + q, z - 0.10, UNDER - 0.20), spot(-10.0 + q, Z0 + 0.05, UNDER - 0.20)], 0.013, 'Steel', '#b8693a', seg=12, smooth_path=1)
    # Everything that's theirs and isn't in use.
    put(m, Rack(FARRACK), -7.72, 2.66, 180); put(m, Rack(RIGHTRACK), -5.34, 1.24, 270)
    for i, (x, z, a, row) in enumerate(PILES): put(m, Pile(row, i + 5), x, z, a)
    if got('Vector Sector Cabinet'): put(m, Carton('Vector Sector Cabinet', 0.98, 1.68, 0.92), X0 + 0.10, -1.72, 90)
    for n, x, z, r_, h, c, a in (('Shag Rug', 0.19, -0.92, 0.135, 1.62, '#a8432f', 4), ('Checkerboard Rug', 0.17, -0.62, 0.095, 1.34, '#2b2b33', 5), ('Monster Poster', 0.11, -0.38, 0.042, 0.92, '#c9ab7c', 4)):
        if got(n): m.merge(Tube(n, r_, h, c), standing(X0 + x, z, LOW, 90) @ turn(x=-a))
    m.cyl(spot(-7.6, 0.55, LOW + 0.002), 0.09, 0.006, 'Steel', '#4a4d50', seg=28); bulb(m, -6.75, -0.95, power=22); bulb(m, -7.85, 1.05, power=22); lit('POINT', fx, LOW + 0.5, 1.75, 0.8, 0.05, (1.0, 0.42, 0.14))



LOOK = {'cellar': (Cellar, '#a39c8c', '#c9b98f', 1.35)}


# ---------------------------------------------------------------- pictures

VIEWS = {  # where from, where to, how wide; as look.py has them
    'kitchen': ((-4.11, 1.20, 0.66), (-4.20, 0.52, -2.5), 72), 'open': ((-4.02, 1.30, -0.35), (-4.55, 0.72, -3.0), 68), 'down': ((-4.14, 1.42, -3.12), (-6.80, -1.30, -3.02), 66), 'hallway': ((-1.42, 1.62, -2.20), (-1.40, 0.95, -6.0), 54),
    'stairs': ((-7.45, LOW + 1.95, -3.12), (-7.75, LOW + 0.80, 1.2), 78), 'room': ((-8.95, LOW + 1.62, -2.15), (-6.95, LOW + 0.80, 1.2), 74), 'back': ((-9.0, LOW + 1.68, 1.55), (-6.35, LOW + 0.72, -1.0), 72), 'shelf': ((-8.25, LOW + 1.48, -0.10), (-7.25, LOW + 0.98, 2.6), 60)}
HOME, BASE = [], []  # what's the house's own of all that's there, and what's the basement's
HOUSE = ('kitchen', 'open', 'down', 'hallway', 'plan', 'cut')


def build(house, open_=False):
    kit.clear(); LIGHTS.clear(); made = look.scene(True) if house else []; HOME[:] = made
    if house: look.light(('lamps',))
    if not NOW:
        make, stone, plaster, _ = LOOK[WHICH]; m = Model('Basement'); Way(m, open_); Stairs(m, stone, plaster); make(m); BASE[:] = m.objects(False)[1]; made += BASE
    if house == 'all': made += garage.Garage().objects(False)[1]; lit('POINT', -7.85, 1.7, 0.05, 40, 0.2, (1.0, 0.76, 0.5)) if not NOW else None
    for kind, p, power, size, col, to in LIGHTS:
        q = bpy.data.lights.new('G', kind); q.energy, q.color = power, col; setattr(q, 'size' if kind == 'AREA' else 'shadow_soft_size', size); o = bpy.data.objects.new('G', q); o.location = p; bpy.context.scene.collection.objects.link(o)
        if to is not None: o.rotation_euler = (to - o.location).to_track_quat('-Z', 'Y').to_euler()
    for o in made:
        if o.name.split('.')[0].endswith('_Glow'): o.visible_shadow = False
        if o.name.startswith('Sky'): o.visible_shadow = o.visible_diffuse = False
    return made


def cut(made, at_, no):
    """Takes away what's on one side of a plane."""
    for o in made:
        if o.type != 'MESH': continue
        w = o.matrix_world.inverted(); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=w @ at_, plane_no=w.to_3x3() @ Vector(no), clear_outer=True); bm.to_mesh(o.data); bm.free()


def flat(at_, rot, wide):
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(c); c.location = at_; c.rotation_euler = rot; c.data.type = 'ORTHO'; c.data.sensor_fit = 'HORIZONTAL'; c.data.ortho_scale = wide; return c


def sun(at_, to, power, size=8.0, col=(1.0, 0.94, 0.86)):
    q = bpy.data.lights.new('L', 'AREA'); q.energy, q.size, q.color = power, size, col; o = bpy.data.objects.new('L', q); o.location = at_; o.rotation_euler = (to - at_).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o)


if __name__ == '__main__':
    a = [x for x in sys.argv[1:] if x[0] != '-' and x != WHICH]; small = '--small' in sys.argv; size = (640, 360) if small else (1280, 720); samples = int(a.pop()) if a and a[-1].isdigit() else 24; dark = (0.012, 0.013, 0.02); had = None
    for v in a or list(VIEWS):
        kind = ('all' if v in ('plan', 'cut', 'open', 'kitchen', 'down') else 'house' if v in HOUSE else '', v in ('open', 'down', 'cut', 'plan'))
        if kind != had or v in ('plan', 'below', 'cut'): made = build(*kind); had = kind if v not in ('plan', 'below', 'cut') else None
        path = os.path.join(os.environ['DEN_WORK'], f'{WHICH}-{v}{HAVE if any("--have" in x for x in sys.argv) else ""}.png'); lightness = 1.0 if NOW else LOOK[WHICH][3]
        if v in ('plan', 'below', 'cut'):
            for o in [o for o in made if o.name.startswith(('Sky',) if v == 'cut' else ('Sky', 'Lid', 'Lamp', 'Over'))]: [q.remove(o) for q in (made, HOME, BASE) if o in q]; bpy.data.objects.remove(o)
        if v == 'plan':
            cut(made, Vector((0, 0, 1.52)), (0, 0, 1)); sun(spot(-3.4, -2.4, 8), spot(-3.4, -2.4), 1700, 10); c = flat(spot(-2.9, -2.45, 12), (0, 0, math.pi), 19.8); kit.render(path, c, size, samples, dark, exposure=0.1)
        elif v == 'below':
            cut(made, Vector((0, 0, LOW + 1.95)), (0, 0, 1)); sun(spot(-6.0, -0.4, 6), spot(-6.0, -0.4, LOW), 900, 8); kit.render(path, flat(spot(-6.0, -0.45, 12), (0, 0, math.pi), 12.0), size, samples, dark, exposure=0.1)
        elif v == 'cut':  # the house without its front, from the same side as whoever stands in the kitchen
            cut(made, spot(0, 0.75), (0, -1, 0)); cut(HOME, spot(0, -1.10), (0, -1, 0)); cut(BASE, spot(0, 0.13), (0, -1, 0)); cut(HOME, spot(-1.70, 0), (-1, 0, 0)); sun(spot(-6.6, 8, 3.5), spot(-6.8, -1, -0.4), 420, 5); c = look.camera((-5.35, 1.25, 10.2), (-6.05, -0.10, -1.0), 31, size); kit.render(path, c, size, samples, dark, exposure=0.5)
        else: kit.render(path, look.camera(*VIEWS[v], size), size, samples, dark, exposure=0.9 if v in HOUSE else lightness)
        print(path, flush=True)
