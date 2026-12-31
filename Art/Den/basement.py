"""The basement under the garage, and the way down to it: a door in the kitchen's near wall, next to the height chart, and the stairs behind that, which drop to the left past the bedroom's wall. A part of the lobby like the
garage, and a model of its own (DenBasement.cs). Whatever they've bought for the bedroom and don't use is kept there, each thing in the box it came in. In this order:

    python3 basement.py build        all of it but the boxes, with its light-map coordinates  -> work/basement.blend and Basement.fbx
    python3 basement.py lamp 128     the light of its bulbs, which have a switch  \\ side by side
    python3 basement.py night 128    what's always on: the window, the furnace     /
    python3 basement.py pack         -> BasementLamp.png and BasementNight.png: sqrt(light * 8 / 6), as the living room has them
    python3 basement.py air          the bulbs for whatever moves  -> DenBasement.cginc

    python3 basement.py look [room stairs down below ...] [samples]    pictures by Blender, with everything in it, into work/

The floor plan is in Floor.cs ("cellar" in layout.json), and what's kept where in Storeroom.cs ("storage": how large each box is). A new piece of furniture needs a place there, and then a box from here: python3 export.py Storage.
Parts: 'Body' is the basement itself. 'Close' is its near wall, which its picture is taken through. 'Stairs' is what the stairs' own picture shows, and 'Wall' the one to the bedroom, which that's taken through. 'Cut' is black: it's
what's round the stairs in that picture, so that nothing of the house shows but what's behind the door.
"""
import math, random, re, time
from base import *
import bake, hall, room

LOW, UNDER, DOOR0, DOOR1, DTOP, SX0, SX1, S0, S1, LIP, STEPS, TREAD, OPEN, HIGH, TIP = PLAN['cellar']; STEPS = int(STEPS)
# Its floor, what's under the garage's, the door from where to where and how high, the stairwell from where to where, and the stairs: where they begin, how many and how deep, left of what there's a banister instead of a wall, the ceiling over them and from where it goes down with them.
X0, X1, Z0, Z1 = PLAN['garage'][:4]; T = PLAN['cellarthings']
RISE, FOOT = -LOW / STEPS, LIP - (STEPS - 1) * TREAD
LINE = (S1 + Z0) / 2  # the middle of the wall that the door is in: this side of it is kitchen.py's
SIZE, TOP, GAIN = 2048, 6.0, 8.0
SETS = ('lamp', 'night')
BLEND = os.path.join(WORK, 'basement.blend')
DARK = ('Glow',)
WARM, COLD, EMBER = (1.0, 0.74, 0.46), (0.35, 0.48, 1.0), (1.0, 0.42, 0.14)
WINZ, WIN = 1.05, (-0.86, -0.46)  # the window: its middle, and from how low to how high
MIDDLE = (S0 + S1) / 2
BULBS = [(-6.75, -0.78, -0.95, 22), (-7.85, -0.78, 1.05, 22)]  # x, y, z as in Unity, and how strong
GREY, PLASTER = '#a39c8c', '#c9b98f'
CHROME, ENAMEL = '#d5d9dc', '#f3efe4'


def block(m, x0, x1, y0, y1, z0, z1, mat, col, **k): m.box((-(x0 + x1) / 2, -(z0 + z1) / 2, (y0 + y1) / 2), (abs(x1 - x0), abs(z1 - z0), abs(y1 - y0)), mat, col, **k)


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


def ceil_(x): return HIGH if x > TIP else max(UNDER, HIGH - (TIP - x) * (HIGH - UNDER) / (TIP - FOOT))
def tread(x): return 0.0 if x > LIP else max(LOW, -RISE * (1 + int((LIP - x) / TREAD)))

ONSTAIRS = [(-5.05, ceil_(-5.05) - 0.13, MIDDLE, 11), (-8.25, UNDER - 0.31, MIDDLE, 9)]  # over the landing, and at the foot of the stairs


def Way(m):
    """This side of the way in from the kitchen: the other is Down() in kitchen.py. The frame's lining goes right through to the kitchen's side, since from the stairs the kitchen's half of it
    isn't there while the door is shut: a hair thinner than that one, which is in front where both show."""
    through = -DEEP + 0.0095
    for x in (DOOR0, DOOR1): block(m, x - 0.0135, x + 0.0135, 0, DTOP, S1 - 0.01, through, 'Panel', TIMBER, bevel=0.004)
    block(m, DOOR0, DOOR1, DTOP - 0.0135, DTOP + 0.0135, S1 - 0.01, through, 'Panel', TIMBER, bevel=0.004); block(m, DOOR0, DOOR1, -0.02, 0.0115, S1, through, 'Panel', '#7c4f2e', bevel=0.004)
    for z, s in ((S1, -1),):
        for x, t in ((DOOR0 - 0.036, -1), (DOOR1 + 0.036, 1)):
            if s < 0 and t > 0: block(m, DOOR1 - 0.004, SX1, 0, DTOP + 0.075, z - 0.022, z + 0.004, 'Panel', TIMBER, bevel=0.005); continue
            a, b = sorted((z - s * 0.004, z + s * 0.024)); block(m, x - 0.040, x + 0.040, 0, DTOP + 0.075, a, b, 'Panel', TIMBER, bevel=0.007)
        a, b = sorted((z - s * 0.004, z + s * 0.028)); block(m, DOOR0 - 0.080, min(SX1, DOOR1 + 0.080) if s < 0 else DOOR1 + 0.080, DTOP, DTOP + 0.080, a, b, 'Panel', TIMBER, bevel=0.007)


def Stairs(m):
    """The stairwell: plaster down to where the house ends, and the foundation below that."""
    slope = [(TIP, HIGH), (FOOT, UNDER)]
    # The wall to the bedroom, with a rail along it, and what's over the foundation on the garage's side.
    m.part = 'Wall'; poly(m, [(SX1, UNDER), (SX1, HIGH), *slope], S0, 1, 'Plaster', PLASTER); blocks(m, hall.looks_in(S0, SX0, SX1), LOW, UNDER, GREY, seed=3)
    block(m, FOOT, SX1, UNDER - 0.03, UNDER + 0.03, S0 - 0.002, S0 + 0.026, 'Panel', TIMBER, bevel=0.005)  # a board along the foundation's edge
    line = lambda x: -(LIP - x) / TREAD * RISE - 0.02; z = S0 + 0.075; at_ = lambda x: spot(x, z, line(x) + 0.86); m.tube([at_(LIP + 0.10), at_(FOOT - 0.10)], 0.021, 'Panel', '#8a5a34', seg=14)
    for x in (-5.0, -6.0, -7.0, -7.7): m.tube([at_(x) + Vector((0, 0, -0.02)), at_(x) + Vector((0, 0, -0.07)), spot(x, S0, line(x) + 0.77)], 0.007, 'Steel', BRASS, seg=8, smooth_path=3)
    m.part = 'Stairs'
    poly(m, [(DOOR0, UNDER), (DOOR0, HIGH), *slope], S1, -1, 'Plaster', PLASTER); poly(m, [(DOOR0, DTOP), (DOOR0, HIGH), (DOOR1, HIGH), (DOOR1, DTOP)], S1, -1, 'Plaster', PLASTER); poly(m, [(DOOR1, 0), (DOOR1, HIGH), (SX1, HIGH), (SX1, 0)], S1, -1, 'Plaster', PLASTER)
    blocks(m, hall.looks_out(S1, OPEN, DOOR1), LOW, UNDER, GREY, seed=4)
    m.quad([spot(SX1, S1, 0), spot(SX1, S0, 0), spot(SX1, S0, HIGH), spot(SX1, S1, HIGH)], 'Plaster', PLASTER)  # the end of it, past the landing
    blocks(m, hall.looks_right(SX0, S0, Z0), LOW, UNDER, GREY, seed=5)
    for (a, h), (b, k) in ([(SX1, HIGH), (TIP, HIGH)], slope, [(FOOT, UNDER), (SX0, UNDER)]): m.quad([spot(a, S1, h), spot(a, S0, h), spot(b, S0, k), spot(b, S1, k)], 'Plaster', '#d8cdb4')
    # The landing, and the steps: worn wood on painted boards.
    n = 7; w = (S1 - S0) / n; r = random.Random(3)
    for i in range(n): block(m, LIP - 0.022, SX1, -0.030, 0, S0 + i * w + 0.0015, S0 + (i + 1) * w - 0.0015, 'Panel', shade('#8a5a34', r.uniform(0.86, 1.08)), bevel=0.004)
    for k in range(1, STEPS + 1):
        x, y = LIP - (k - 1) * TREAD, -k * RISE; block(m, x - 0.004, x + 0.016, y, y + RISE - 0.030, S0 + 0.03, S1 - 0.03 if x > OPEN else S1 + 0.05, 'Paint', shade('#d9cfb4', r.uniform(0.92, 1.0)))
        if k < STEPS: block(m, x - TREAD - 0.022, x, y - 0.030, y, S0 + 0.03, S1 - 0.03 if x > OPEN else S1 + 0.085, 'Panel', shade('#8a5a34', r.uniform(0.84, 1.06)), bevel=0.007, seg=2)
    # The boards that they're let into, on either side.
    a = [(LIP + 0.10, 0.10), (LIP + 0.10, -0.24), (FOOT, LOW), (FOOT - 0.16, LOW), (FOOT - 0.16, LOW + 0.16)]
    bm = bmesh.new(); f = bm.faces.new([bm.verts.new(spot(x, S0 + 0.001, y)) for x, y in a]); g = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, -0.028, 0), verts=[v for v in g['geom'] if isinstance(v, bmesh.types.BMVert)]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Panel', TIMBER, smooth=1)
    # Boards under the open half, and the banister on it.
    n = 18; w = (OPEN - FOOT) / n
    for i in range(n):
        x = FOOT + (i + 0.5) * w; y = tread(x) - 0.030; block(m, x - w / 2 + 0.002, x + w / 2 - 0.002, LOW, y, Z0 - 0.035, Z0 - 0.015, 'Panel', shade('#7c4f2e', r.uniform(0.85, 1.08)), bevel=0.003, seg=1)
    zb = Z0 - 0.055; up = 0.80
    for k in range(5, STEPS):
        for t in (0.25, 0.75):
            x = LIP - (k - 1 + t) * TREAD
            if x < OPEN - 0.06: m.box(spot(x, zb, (tread(x) + line(x) + up) / 2), (0.026, 0.026, line(x) + up - tread(x)), 'Paint', '#e8dfc8', bevel=0.003, seg=1)
    m.tube([spot(OPEN - 0.01, zb, line(OPEN) + up), spot(FOOT - 0.02, zb, line(FOOT) + up)], 0.030, 'Panel', TIMBER, seg=16)
    x, y0, y1 = FOOT - 0.045, LOW, line(FOOT) + up + 0.10; m.box(spot(x, zb, (y0 + y1) / 2), (0.085, 0.085, y1 - y0), 'Panel', TIMBER, bevel=0.008); m.box(spot(x, zb, y1 + 0.012), (0.11, 0.11, 0.024), 'Panel', TIMBER, bevel=0.008); m.ball(spot(x, zb, y1 + 0.058), 0.042, 'Panel', TIMBER, seg=20)
    block(m, OPEN - 0.05, OPEN + 0.05, LOW, UNDER, S1 - 0.012, Z0 + 0.012, 'Panel', TIMBER, bevel=0.006); block(m, SX0 - 0.05, SX0 + 0.05, LOW, UNDER, S1 - 0.02, Z0 + 0.012, 'Panel', TIMBER, bevel=0.006)
    block(m, SX0 - 0.05, OPEN + 0.05, UNDER - 0.17, UNDER, S1 - 0.012, Z0 + 0.014, 'Panel', TIMBER, bevel=0.008)  # the beam over it all
    # The bulb over them, and its switch by the door.
    x, y, z, _ = ONSTAIRS[0]; c = spot(x, z, 0); y += 0.13; m.cyl(c + Vector((0, 0, y - 0.012)), 0.05, 0.03, 'Plastic', WHITE, seg=24); m.cyl(c + Vector((0, 0, y - 0.05)), 0.020, 0.05, 'Steel', BRASS, seg=16); m.ball(c + Vector((0, 0, y - 0.105)), (0.034, 0.034, 0.042), 'Glow', '#ffe0ae', seg=20, alpha=0.25)
    x, y, z, _ = ONSTAIRS[1]; bulb(m, x, z, y + 0.01)
    x, z, y = PLAN['switches']['Cellar']; frame, _ = hall.looks_out(z, x - 1, SX1); hall.plate(m, frame, 1, y, 'switch')
    m.quad([spot(SX0, Z0, LOW), spot(SX0, S0, LOW), spot(FOOT + 0.05, S0, LOW), spot(FOOT + 0.05, Z0, LOW)], 'Floor', '#8f8a80')
    m.part = 'Cut'; far, z = 14, S1 + 0.004; black = lambda pts: poly(m, pts, z, -1, 'Glow', '#000000')
    black([(SX0, UNDER), (SX0, far), (SX0 - far, far), (SX0 - far, UNDER)]); black([(SX0, LOW - far), (SX0, UNDER), (SX0 - far, UNDER), (SX0 - far, LOW - far)]); black([(SX0, LOW - far), (SX1, LOW - far), (SX1, LOW), (SX0, LOW)]); black([(SX1, LOW - far), (SX1 + far, LOW - far), (SX1 + far, far), (SX1, far)])
    black([(SX0, UNDER), (FOOT, UNDER), (TIP, HIGH), (TIP, far), (SX0, far)]); black([(TIP, HIGH), (SX1, HIGH), (SX1, far), (TIP, far)])
    black([(LIP - 0.2, UNDER - 0.02), (SX1 + 0.01, UNDER - 0.02), (SX1 + 0.01, -0.005), (LIP - 0.2, -0.005)])  # under the landing
    for (a, h), (b, k) in ([(SX1, HIGH), (TIP, HIGH)], slope, [(FOOT, UNDER), (SX0, UNDER)]): m.quad([spot(a, S1, h + 0.02), spot(a, S0, h + 0.02), spot(b, S0, k + 0.02), spot(b, S1, k + 0.02)][::-1], 'Glow', '#000000')
    m.part = 'Body'


def joists(m, col, sub, step=0.46):
    """What holds the garage's floor up."""
    m.quad([spot(X0, Z0, UNDER), spot(X0, Z1, UNDER), spot(X1, Z1, UNDER), spot(X1, Z0, UNDER)], 'Panel', sub)
    n = round((X1 - X0) / step); [block(m, x - 0.024, x + 0.024, UNDER - 0.17, UNDER, Z0, Z1, 'Panel', shade(col, 0.9 + 0.2 * ((i * 5) % 7) / 6), bevel=0.003, seg=1) for i in range(1, n) for x in [X0 + (X1 - X0) * i / n]]


def post(m, col, beam):
    """A steel one in the middle, under a beam: over it stands the pool table."""
    x, z, _ = T['Post']; block(m, X0, X1, UNDER - 0.35, UNDER - 0.17, z - 0.07, z + 0.07, 'Panel', beam, bevel=0.006)
    m.cyl(spot(x, z, (LOW + UNDER - 0.35) / 2), 0.048, UNDER - 0.35 - LOW, 'Gloss', col, seg=28); [m.box(spot(x, z, y), (0.20, 0.20, 0.014), 'Gloss', col, bevel=0.003) for y in (LOW + 0.007, UNDER - 0.357)]


def window(m):
    """A small one, right under the ceiling, with the evening in it."""
    a, b = WINZ - 0.38, WINZ + 0.38; m.quad([spot(X0 - 0.14, a, WIN[0]), spot(X0 - 0.14, b, WIN[0]), spot(X0 - 0.14, b, WIN[1]), spot(X0 - 0.14, a, WIN[1])][::-1], 'Glow', '#16254e', alpha=0.0); m.quad([spot(X0 - 0.14, a, WIN[0]), spot(X0 - 0.14, b, WIN[0]), spot(X0 - 0.14, b, WIN[1]), spot(X0 - 0.14, a, WIN[1])], 'Glow', '#16254e', alpha=0.0)
    for z in (a, b, WINZ): block(m, X0 - 0.15, X0 + (0.012 if z != WINZ else -0.10), WIN[0], WIN[1], z - 0.018, z + 0.018, 'Paint', '#e8dfc8', bevel=0.004)
    for y in WIN: block(m, X0 - 0.15, X0 + 0.016, y - 0.018, y + 0.018, a - 0.018, b + 0.018, 'Paint', '#e8dfc8', bevel=0.004)


def around(m):
    """All four walls. The near one has the way to the stairs in it."""
    w = (WINZ - 0.38 - Z0, WINZ + 0.38 - Z0, *WIN); blocks(m, hall.looks_right(X0, Z0, Z1), LOW, UNDER, GREY, holes=[w], seed=11); blocks(m, hall.looks_left(X1, Z0, Z1), LOW, UNDER, GREY, seed=12); blocks(m, hall.looks_out(Z1, X0, X1), LOW, UNDER, GREY, seed=13)
    m.part = 'Close'; blocks(m, hall.looks_in(Z0, X0, X1), LOW, UNDER, GREY, holes=[(X1 - OPEN, X1 - SX0, LOW - 1, UNDER + 1)], seed=14); m.part = 'Body'


def bulb(m, x, z, y):
    """Bare, on a wire."""
    c = spot(x, z, y); m.tube([spot(x, z, UNDER - 0.02), c + Vector((0, 0, 0.07))], 0.004, 'Rubber', INK, seg=8); m.cyl(c + Vector((0, 0, 0.050)), 0.019, 0.050, 'Plastic', INK, seg=16); m.ball(c, (0.033, 0.033, 0.040), 'Glow', '#ffe0ae', seg=20, alpha=0.25)


def Furnace():
    m = Model('Furnace'); c = '#5f7a78'; H = 1.46
    m.box((0, -0.36, H / 2 + 0.03), (0.62, 0.70, H), 'Paint', c, bevel=0.014); m.box((0, -0.36, 0.02), (0.58, 0.66, 0.04), 'Paint', INK)
    m.box((0, -0.715, 1.08), (0.50, 0.014, 0.62), 'Paint', shade(c, 1.12), bevel=0.006); m.box((0, -0.715, 0.42), (0.50, 0.014, 0.56), 'Paint', shade(c, 0.86), bevel=0.006)
    for k in range(8): m.box((0, -0.726, 1.16 + k * 0.026), (0.36, 0.006, 0.012), 'Paint', INK, rot=(25, 0, 0))
    m.box((0, -0.7235, 0.50), (0.30, 0.006, 0.075), 'Glow', '#ff7a2a', alpha=0.0); [m.box((x, -0.728, 0.50), (0.012, 0.010, 0.095), 'Steel', INK) for x in (-0.15, -0.09, -0.03, 0.03, 0.09, 0.15)]; [m.box((0, -0.728, z), (0.33, 0.012, 0.014), 'Steel', INK, bevel=0.003) for z in (0.455, 0.545)]
    m.cyl((0.16, -0.728, 0.92), 0.045, 0.012, 'Steel', CHROME, rot=(90, 0, 0), seg=28); m.cyl((0.16, -0.735, 0.92), 0.038, 0.004, 'Paint', WHITE, rot=(90, 0, 0), seg=28); m.box((0.165, -0.7385, 0.932), (0.003, 0.002, 0.034), 'Paint', RED, rot=(0, 30, 0)); m.box((-0.12, -0.725, 0.92), (0.16, 0.004, 0.05), 'Steel', BRASS, bevel=0.002); m.text('INFERNO', (-0.12, -0.7285, 0.914), 0.026, 'Paint', INK, 0.0006)
    # What comes out of the top: warm air for the whole house, and the smoke.
    top = UNDER - 0.17 - LOW; m.box((0, -0.38, (H + top) / 2), (0.50, 0.50, top - H), 'Steel', '#aab0b4', bevel=0.004); m.tube([(0.24, -0.08, 1.30), (0.24, 0.00, 1.42), (0.24, 0.00, top + 0.16)], 0.062, 'Steel', '#8d9296', seg=20, smooth_path=4); return m


def Heater():
    m = Model('Heater'); m.lathe([(0.215, 0.05), (0.235, 0.06), (0.235, 1.36), (0.215, 1.40), (0.08, 1.425), (0, 1.425)], 'Gloss', '#d8cdb4', c=(0, -0.27, 0), seg=44); m.lathe([(0.237, 0.30), (0.2385, 0.31), (0.2385, 0.34), (0.237, 0.35)], 'Steel', '#9a917c', c=(0, -0.27, 0), seg=44, caps=False)
    [m.cyl((0.16 * math.cos(a), -0.27 + 0.16 * math.sin(a), 0.03), 0.018, 0.06, 'Steel', INK, seg=10) for a in (0.8, 2.4, 4.0, 5.5)]; m.box((0, -0.508, 0.22), (0.15, 0.03, 0.17), 'Paint', INK, bevel=0.006); m.cyl((0, -0.53, 0.24), 0.030, 0.02, 'Plastic', RED, rot=(90, 0, 0), seg=20); m.box((0, -0.5075, 0.95), (0.15, 0.004, 0.22), 'Paint', '#f0b429', bevel=0.002)
    top = UNDER - 0.10 - LOW
    for x, c in ((-0.11, '#b8693a'), (0.11, '#b8693a')): m.tube([(x, -0.27, 1.40), (x, -0.27, top)], 0.013, 'Steel', c, seg=12)
    m.cyl((0.11, -0.27, 1.60), 0.026, 0.05, 'Steel', BRASS, seg=14); m.ring((0.11, -0.32, 1.60), 0.030, 0.006, 'Gloss', RED, rot=(90, 0, 0), seg=20); return m


def put(m, model, x, z, a, y=0.0): m.merge(model, standing(x, z, LOW + y, a))


ORDER = [n for n in re.findall(r'^\s*Make\("([^"]+)"', open(os.path.join(kit.ROOT, 'Assets', 'Scripts', 'Core', 'Den', 'Sim', 'Furniture.cs')).read(), re.M)]  # as in the catalogue, and in Furniture.png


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


def Rack(L=2.18, D=0.54):
    """Steel shelves. How high they are is in Storeroom.cs too."""
    m = Model('Rack')
    for x in (-L / 2, L / 2): [m.box((x, y, 0.98), (0.038, 0.038, 1.96), 'Steel', '#6d7780', bevel=0.003) for y in (-0.02, -D)]
    for y in (0.14, 0.74, 1.30, 1.84): m.box((0, -D / 2 - 0.01, y - 0.016), (L, D, 0.030), 'Steel', '#8a949c', bevel=0.004)
    return m


# ---------------------------------------------------------------- all of it

def Basement():
    m = Model('Basement'); Way(m); Stairs(m); m.part = 'Body'; around(m); joists(m, '#a9713f', '#7a5230'); post(m, '#7a2f2a', '#8a5a34'); window(m)
    m.quad([spot(X0, Z1, LOW), spot(X0, Z0, LOW), spot(X1, Z0, LOW), spot(X1, Z1, LOW)], 'Floor', '#8f8a80', cuts=3); m.cyl(spot(-7.6, 0.55, LOW + 0.002), 0.09, 0.006, 'Steel', '#4a4d50', seg=28)
    # The furnace and the hot water in the corner, with their ducts and pipes.
    fx, hx = T['Furnace'][0], T['Heater'][0]; put(m, Furnace(), fx, 2.62, 180); put(m, Heater(), hx, 2.66, 180); y = UNDER - 0.17 - 0.11
    block(m, X0 + 0.10, hx + 0.30, y - 0.10, y + 0.10, 2.02, 2.42, 'Steel', '#aab0b4', bevel=0.005); [block(m, x - 0.012, x + 0.012, y - 0.108, y + 0.108, 2.012, 2.428, 'Steel', '#8d9296', bevel=0.003) for x in (-9.62, hx + 0.28)]
    for s, z, q in ((0.11, 1.90, 0), (-0.11, 1.82, 0.08)): m.tube([spot(hx + s, 2.39, UNDER - 0.12), spot(hx + s, z, UNDER - 0.20), spot(-9.95 + q, z, UNDER - 0.20), spot(-10.0 + q, z - 0.10, UNDER - 0.20), spot(-10.0 + q, Z0 + 0.05, UNDER - 0.20)], 0.013, 'Steel', '#b8693a', seg=12, smooth_path=1)
    put(m, Rack(), T['ShelvesFar'][0], 2.66, 180); put(m, Rack(), -5.34, T['ShelvesRight'][1], 270)
    for x, y, z, _ in BULBS: bulb(m, x, z, y)
    return m


def Storage():
    """Everything that can be kept there, each in its box: a part for each, called what it's called, without the spaces. Its origin is the middle of what it stands on."""
    m = Model('Storage'); rolls = {'Shag Rug': '#a8432f', 'Checkerboard Rug': '#2b2b33', 'Monster Poster': '#c9ab7c'}
    for name, (w, h, d, lean, *_) in PLAN['storage'].items():
        box = Tube(name, w / 2, h, rolls[name]) if lean else Carton(name, w, h, d); m.merge(box, Matrix.Identity(4) if lean else move(0, d / 2, 0), part=name.replace(' ', ''))
    return m


def CellarDoor():
    """On its hinge at the origin: shut, it reaches to the left from there, level with the kitchen's side of the wall (see CellarDoor.Hinge in Slider.cs). It opens towards the stairs."""
    m = Model('CellarDoor'); m.merge(hall.Leaf(DOOR1 - DOOR0 - 0.032, DTOP - 0.016), move(0.012, -0.040, 0), part='Leaf'); return m


# ---------------------------------------------------------------- its light

def eyes():
    """Where somebody could be who looks at it: down there, on the stairs, or at the door. And where the two pictures of it are taken from."""
    inside = [spot(x, z, LOW + y) for x in (-9.9, -8.8, -7.6, -6.5, -5.7) for z in (-2.1, -1.2, -0.2, 0.9, 1.7) for y in (0.35, 0.9, 1.5, 2.0)]
    down = [spot(x, z, tread(x) + y) for x in (-4.3, -5.0, -5.6, -6.2, -6.8, -7.4, -8.2) for z in (S0 + 0.25, S1 - 0.2) for y in (0.5, 1.1, 1.65)] + [spot(x, -2.0, y) for x in (-3.7, -4.4, -5.0) for y in (0.8, 1.6)]
    return inside + down, [spot(x, Z0 - 2.35, LOW + y) for x in (-9.6, -8.6, -7.85, -7.1, -6.1) for y in (1.2, 1.9, 2.3)], [spot(x, S0 - 3.1, y) for x in (-8.4, -7.6, -6.8, -6.0, -5.1, -4.4) for y in (LOW + 1.0, LOW + 2.2, -0.2, 1.4)]


def build():
    import xatlas
    from light import pieces_
    def sizes(v, f):
        which, lo, hi = pieces_(v, f); big = (hi - lo).max(1); k = np.full(len(big), 1.0); k[big < 0.45] = 0.72; k[big < 0.12] = 0.45; k[lo[:, 2] > UNDER - 0.2] = 0.5; k[big < 0.01] = 0.4; return k[which][:, None].astype(np.float32)
    kit.clear(); t = time.time(); made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(Basement().bins.items())]
    for o in made: tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made: me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
    # What shows from down there, and what each of the two pictures shows past what's left out of it. A triangle stays if any of them needs it.
    every = [o for o in made if not o.name.startswith('Cut')]; keep = {o.name: np.zeros(len(o.data.polygons), bool) for o in every}
    for look, gone in zip(eyes(), ((), ('Close', 'Stairs', 'Wall'), ('Wall',))):
        these = [o for o in every if not o.name.startswith(gone)] if gone else every; vs, fs, n = [], [], 0
        for o in these:
            v = np.empty(len(o.data.vertices) * 3, np.float32); o.data.vertices.foreach_get('co', v); f = np.empty(len(o.data.loops), np.int32); o.data.loops.foreach_get('vertex_index', f); vs.append(v.reshape(-1, 3)); fs.append(f.reshape(-1, 3) + n); n += len(o.data.vertices)
        shown = bake.shows(np.concatenate(vs), np.concatenate(fs), look); i = 0
        for o in these: k = len(o.data.polygons); keep[o.name] |= shown[i:i + k]; i += k
    gone = 0
    for o in every:
        me, k = o.data, keep[o.name]; gone += int((~k).sum()); normals = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', normals); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.delete(bm, geom=[f for f, ok in zip(bm.faces, k) if not ok], context='FACES')
        new = bpy.data.meshes.new(me.name); bm.to_mesh(new); bm.free(); new.materials.append(me.materials[0]); new.normals_split_custom_set(normals.reshape(-1, 3, 3)[k].reshape(-1, 3)); o.data = new
    for o in [o for o in made if not len(o.data.polygons)]: made.remove(o); bpy.data.objects.remove(o)
    print(f'{gone} hidden triangles taken out, {sum(len(o.data.polygons) for o in made)} left, {time.time() - t:.0f}s', flush=True)
    lit = [o for o in made if o.name.split('_')[-1] not in DARK]; atlas = xatlas.Atlas()
    for o in lit:
        me = o.data; v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f); v, f = v.reshape(-1, 3), f.reshape(-1, 3); atlas.add_mesh(v * sizes(v, f), f)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions(); c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0; p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE, 2, True, True; lo, hi, p.texels_per_unit = 8.0, 300.0, 90.0
    for _ in range(9):
        atlas.generate(c, p); print(f'{p.texels_per_unit:.1f} texels a metre: {atlas.atlas_count} page(s), {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if hi - lo < 3: break
        else:
            hi = p.texels_per_unit
            if hi - lo < 3: p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 300 else lo * 1.3
    for i, o in enumerate(lit): _, idx, uv = atlas.get_mesh(i); o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    for o in made:
        if 'Light' not in o.data.uv_layers: o.data.uv_layers.new(name='Light')
        o.data.uv_layers['UVMap'].active_render = True
    root = bpy.data.objects.new('Basement', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('Basement', [root] + made); bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True); print('Basement.fbx', os.path.getsize(os.path.join(OUT, 'Basement.fbx')) >> 10, 'KB')


up_ = lambda p: spot(p[0], p[2], p[1])
MOON, FIRE = (X0 + 0.06, sum(WIN) / 2, WINZ), (T['Furnace'][0], LOW + 0.5, 1.75)


def shine(which):
    from light import lamp
    if which == 'lamp':
        for x, y, z, power in BULBS + ONSTAIRS: lamp('POINT', up_((x, y - 0.01, z)), power, 0.035, WARM)
    else: lamp('AREA', up_(MOON), 5, 0.5, COLD, up_((X0 + 2.5, LOW, WINZ - 0.3))); lamp('POINT', up_(FIRE), 2.0, 0.05, EMBER)
    # The door is shut while it's baked: it has a light of its own, by where it is.
    me = bpy.data.meshes.new('Shut'); me.from_pydata([spot(x, -DEEP - 0.034, y) for x, y in ((DOOR0, 0), (DOOR1, 0), (DOOR1, DTOP), (DOOR0, DTOP))], [], [(0, 1, 2, 3)]); me.materials.append(bpy.data.materials.new('Shut')); bpy.context.scene.collection.objects.link(bpy.data.objects.new('Shut_Glow', me))
    for o in bpy.data.objects:
        if o.name.endswith('_Glow') and o.name != 'Shut_Glow': o.visible_shadow = False
        if o.name.startswith('Cut'): o.hide_render = True


def light(which, samples):
    t = time.time(); bpy.ops.wm.open_mainfile(filepath=BLEND); shine(which); sc = bake.cycles(samples); sc.cycles.use_light_tree = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
    im = bpy.data.images.new('bake', SIZE, SIZE, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']: b.inputs['Metallic'].default_value = 0; b.inputs['Specular IOR Level'].default_value = 0; b.inputs['Emission Strength'].default_value = 0
        n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    lit = [o for o in bpy.data.objects['Basement'].children if o.name.split('_')[-1] not in DARK and len(o.data.polygons)]; bpy.ops.object.select_all(action='DESELECT')
    for o in lit: o.data.uv_layers.active = o.data.uv_layers['Light']; o.select_set(True)
    bpy.context.view_layer.objects.active = lit[0]; bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
    np.savez_compressed(os.path.join(WORK, f'basement-{which}.npz'), light=bake.pixels(im).astype(np.float16)); print(which, f'baked, {time.time() - t:.0f}s', flush=True)


def pack():
    from light import calm, quiet
    from PIL import Image
    light_ = {which: np.load(os.path.join(WORK, f'basement-{which}.npz'))['light'].astype(np.float32) for which in SETS}; every = sum(d[..., :3].mean(-1) for d in light_.values())
    for which, d in light_.items():
        raw, cover = d[..., :3] * GAIN, (d[..., 3] > 0.5) & (every > 1e-5); near = bake.spread(raw, cover, 3); all_ = np.ones_like(cover); out = calm(np.stack([bake.denoise(quiet(near[..., i], all_), cover) for i in range(3)], -1), cover)
        print(which, 'mean light', raw[cover].mean(0) / GAIN, '99%', np.percentile(raw[cover], 99, 0) / GAIN); a = bake.spread(np.sqrt(np.clip(out / TOP, 0, 1)), cover); path = os.path.join(OUT, f'Basement{which.title()}.png')
        Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(path, optimize=True); print(path, os.path.getsize(path) >> 10, 'KB')


def air():
    """What reaches things that move, as in garage.py: how strong the bulbs are follows from the light on the walls, the floor and the stairs."""
    from PIL import Image
    from scipy.optimize import nnls
    bpy.ops.wm.open_mainfile(filepath=BLEND); P, N, U, dice = [], [], [], np.random.default_rng(4)
    for o in bpy.data.objects:  # 150 places on every square metre
        if o.type != 'MESH' or o.name.split('_')[-1] in DARK: continue
        me = o.data; me.calc_loop_triangles(); uv = me.uv_layers['Light'].data
        for t in me.loop_triangles:
            for _ in range(dice.poisson(t.area * 150)):
                a, b = dice.random(2); a, b = (1 - a, 1 - b) if a + b > 1 else (a, b); k = (1 - a - b, a, b); c = o.matrix_world @ sum((me.vertices[v].co * w for v, w in zip(t.vertices, k)), Vector()); n = t.normal
                P.append((-c.x, c.z, -c.y)); N.append((-n.x, n.z, -n.y)); U.append([sum(uv[l].uv[i] * w for l, w in zip(t.loops, k)) for i in (0, 1)])
    P, N, U = map(np.array, (P, N, U)); up = N[:, 1] * 0.5 + 0.5; well = P[:, 2] < LINE; print(len(P), 'places')
    def seen(name): a = np.asarray(Image.open(os.path.join(OUT, name + '.png')), np.float32)[::-1] / 255; h, w = a.shape[:2]; return a[np.clip((U[:, 1] * h).astype(int), 0, h - 1), np.clip((U[:, 0] * w).astype(int), 0, w - 1)] ** 2 * TOP
    step = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
    def term(at_, size):  # From() in Den.cginc, and Past() of what's below for the wall between the basement and the stairs
        d = np.array(at_[:3]) - P; far = (d * d).sum(1); other = well != (at_[2] < LINE); x = P[:, 0] + d[:, 0] * (LINE - P[:, 2]) / np.where(np.abs(d[:, 2]) < 1e-6, 1e-6, d[:, 2]); through = step(SX0 - 0.05, SX0 + 0.1, x) * step(OPEN + 0.05, OPEN - 0.1, x)
        return np.clip((N * d).sum(1) / np.sqrt(far) * 0.8 + 0.2, 0, 1) / (far + size) * np.where(other, through, 1)
    def fit(name, basis):
        light_ = seen(name); A = np.stack(basis, 1); w = np.ones(len(A))
        for _ in range(12): out = np.stack([nnls(A * w[:, None], light_[:, c] * w)[0] for c in range(3)], 1); off = (light_ - A @ out).mean(1); w = np.where(off < 0, 0.6, 1) / np.sqrt((np.abs(off) + 0.03) * (0.3 + (A @ out).mean(1)))
        print(name, 'off by', np.abs(A @ out - light_).mean().round(3), 'of', light_.mean().round(3)); return out
    lamp_ = fit('BasementLamp', [(1 - up) * ~well, up * ~well, (1 - up) * well, up * well, sum(term(b, 0.12) * b[3] / 22 for b in BULBS), sum(term(b, 0.12) * b[3] / 22 for b in ONSTAIRS)]); night = fit('BasementNight', [1 - up, up, term(MOON, 0.2), term(FIRE, 0.1)])
    v = lambda c: ', '.join(f'{q:.3f}' for q in c)
    open(os.path.join(OUT, 'DenBasement.cginc'), 'w').write(f"""// Written by Art/Den/basement.py: where the basement and its stairs are, and the light in there for whatever moves about in it.
#define CELLAR float4({v((X0, X1, Z0, Z1))}) // the basement: from which x to which, and the same for z
#define CELLAR_FLOOR {LOW:.3f}
#define CELLAR_ROOF {UNDER:.3f} // what's lower than this is down there
#define CELLAR_STAIRS float4({v((SX0, SX1, S0, LINE))}) // and the stairs the same, up to the middle of the wall between
#define CELLAR_DOOR float4({v((DOOR0, DOOR1, -1, DTOP))}) // the door from the kitchen, in the wall at the last of those
#define CELLAR_OPEN {OPEN:.3f} // left of this there's no wall between them
#define CELLAR_LAMP_LOW half3({v(lamp_[0])})
#define CELLAR_LAMP_HIGH half3({v(lamp_[1])})
#define CELLAR_STAIRS_LOW half3({v(lamp_[2])})
#define CELLAR_STAIRS_HIGH half3({v(lamp_[3])})
#define CELLAR_BULB half3({v(lamp_[4])}) // each of the two down there
#define CELLAR_STAIRS_BULB half3({v(lamp_[5])}) // and of those over the stairs, times w
#define CELLAR_NIGHT_LOW half3({v(night[0])})
#define CELLAR_NIGHT_HIGH half3({v(night[1])})
#define CELLAR_MOON half3({v(night[2])})
#define CELLAR_MOON_AT float3({v(MOON)})
#define CELLAR_FIRE half3({v(night[3])})
#define CELLAR_FIRE_AT float3({v(FIRE)})
#define CELLAR_RACKS float4({v((T['ShelvesFar'][0], 2.66, -5.34, T['ShelvesRight'][1]))}) // the shelves: the middle of the back of those at the far wall, and of those on the right
static const float4 CELLAR_BULB_AT[4] = {{ {', '.join(f'float4({v((*b[:3], b[3] / 22))})' for b in BULBS + ONSTAIRS)} }};
"""); print('DenBasement.cginc')


# ---------------------------------------------------------------- pictures

VIEWS = {'room': ((-7.85, LOW + 1.88, Z0 - 2.35), (-7.85, LOW + 0.72, 0.40), 55, ('Close', 'Stairs', 'Wall', 'Cut')), 'stairs': ((-6.3, 0.15, S0 - 3.1), (-6.4, -0.2, S1), 48, ('Wall',)), 'in': ((-8.95, LOW + 1.62, -2.15), (-6.95, LOW + 0.80, 1.2), 74, ('Cut',)), 'down': ((-4.14, 1.42, -3.12), (-6.80, -1.30, -3.02), 66, ('Cut',)), 'back': ((-9.0, LOW + 1.68, 1.55), (-6.35, LOW + 0.72, -1.0), 72, ('Cut',))}


def pictures(which, samples):
    import look
    from light import lamp
    for v in which:
        a, b, wide, without = VIEWS[v]; kit.clear(); m = Basement(); boxes = Storage()
        for n, (_, _, _, lean, x, z, y, a_) in PLAN['storage'].items():
            k = Model('K'); k.bins = {q: w for q, w in boxes.bins.items() if q[0] == n.replace(' ', '')}; m.merge(k, standing(x, z, LOW + y, a_) @ turn(x=-lean), part='Body')
        for k in [k for k in m.bins if k[0] in without]: del m.bins[k]
        m.objects(); [lamp('POINT', up_((x, y - 0.01, z)), power, 0.035, WARM) for x, y, z, power in BULBS + ONSTAIRS]
        for o in bpy.data.objects:
            if o.name.split('.')[0].endswith('_Glow'): o.visible_shadow = False
        kit.render(os.path.join(WORK, f'basement-{v}.png'), look.camera(a, b, wide, (1280, 720)), (1280, 720), samples, (0.012, 0.013, 0.02), exposure=1.35); print(v, flush=True)


if __name__ == '__main__':
    what = sys.argv[1]; n = int(sys.argv[-1]) if sys.argv[-1].isdigit() else 96
    if what in SETS: light(what, n)
    elif what == 'look': pictures([v for v in sys.argv[2:] if v in VIEWS] or list(VIEWS), n if n != 96 else 24)
    else: {'build': build, 'pack': pack, 'air': air}[what]()
