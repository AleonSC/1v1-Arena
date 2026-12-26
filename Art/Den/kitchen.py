"""The kitchen next to the nook: a fridge full of what the catalogue sends, a microwave, and the things a kitchen can't do without.

All of it but its floor and what stands on it is only shown with the wall in front of it, as with the nook: see DenRoom.cs. What moves is at the end: the two
doors, what there is to eat (DenKitchen.cs), and what it does to whoever has eaten it (DenTreats.cs).
"""
import random
from base import *
from stored import stored

LEFT, RIGHT, BACK, HIGH = PLAN['kitchen']  # Floor.cs: from where to where, how far it goes back, how high it is
MID, TOP, Z = (LEFT + RIGHT) / 2, 2.06, -(DEEP + BACK)  # TOP: of the opening. Z: the wall at the back
FX, FRONT, WIDTH, LOW, TALL_, STEP, SHELF_Z, *SHELVES = PLAN['fridge']
MX, MFRONT, MWIDE, MTALL, LEAF, WORK_TOP, *PLATE = PLAN['micro']
BULB = (MID, 1.93, -3.12)
INSIDE = (FX, 1.44, FRONT - 0.13)  # the fridge's own
HOOD = (-1.26, 1.49, Z + 0.20)     # the one over the stove, which stays on all night
BUTTER, CREAMY, FRAME, TOMATO, BOARD, ENAMEL = '#e2b75f', '#efe5cd', '#efe7d2', '#c43d2e', '#b98650', '#f3efe4'
EDGE = -3.58  # the worktop's
STOVE, SINK = (-1.50, -1.02), (-1.02, RIGHT)  # from where to where along the back


def Walls(m, wall, block):
    """wall, block: room.py's."""
    paper = dict(paper=('Plaster', BUTTER), tall=HIGH, planks=('Paint', CREAMY), rail='#d8c9a4')
    m.part = 'Near'
    wall(m, move(-LEFT, DEEP, 0) @ turn(z=-90) @ move(-BACK, 0, 0), BACK - 0.02, [], **paper); wall(m, move(-RIGHT, DEEP, 0) @ turn(z=90) @ move(0.02, 0, 0), BACK - 0.02, [], **paper)
    m.quad([spot(RIGHT, Z, 0), spot(LEFT, Z, 0), spot(LEFT, Z, HIGH), spot(RIGHT, Z, HIGH)], 'Plaster', BUTTER)
    m.quad([spot(LEFT, -DEEP, HIGH), spot(LEFT, Z, HIGH), spot(RIGHT, Z, HIGH), spot(RIGHT, -DEEP, HIGH)][::-1], 'Plaster', '#ece5d4')
    # Round the opening, like the nook's. The post between the two is only half as wide: the nook's own covers the rest of it.
    for x0, x1 in ((LEFT - 0.090, LEFT + 0.006), (RIGHT - 0.022, RIGHT + 0.029)): block(m, x0, x1, 0, TOP + 0.09, -DEEP - 0.045, -DEEP + 0.036, 'Paint', FRAME, bevel=0.008)
    block(m, LEFT - 0.1, RIGHT + 0.019, TOP, TOP + 0.1, -DEEP - 0.03, -DEEP + 0.040, 'Paint', FRAME, bevel=0.008); block(m, LEFT, RIGHT, TOP + 0.05, HIGH, -DEEP - 0.03, -DEEP - 0.012, 'Plaster', BUTTER)
    r = 0.30
    for x, s in ((LEFT, 1), (RIGHT, -1)):
        q = [(0, 0)] + [(r - r * math.sin(a), -r + r * math.cos(a)) for a in (math.radians(90 * k / 8) for k in range(9))][::-1]
        q = [(-s * u, v) for u, v in q]
        if sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(q, q[1:] + q[:1])) < 0: q = q[::-1]
        m.slab(q, 0.045, 'Paint', FRAME, m=move(-x, DEEP + 0.022, TOP) @ turn(x=90), bevel=0.004)
    c = spot(MID, -DEEP + 0.022, 2.335); m.box(tuple(c), (0.72, 0.030, 0.165), 'Panel', '#8f5f38', bevel=0.010); m.box(tuple(c + Vector((0, -0.0155, 0))), (0.68, 0.004, 0.128), 'Paint', '#7d2a20', bevel=0.002, seg=1)
    m.text('KITCHEN', tuple(c + Vector((0.004, -0.0185, -0.003))), 0.096, 'Paint', '#f6d99a', deep=0.0025, fine=4)
    for s in (-1, 1): m.cyl(tuple(c + Vector((s * 0.315, -0.019, 0))), 0.012, 0.005, 'Steel', BRASS, rot=(90, 0, 0), seg=16)
    Above(m, block); Sides(m, block); Lamp(m)
    m.part = 'Kitchen'
    Lino(m); Counter(m, block); Fridge(m, block); Micro(m, block)
    m.part = 'Body'


def Lino(m):
    """Checks. One sheet, so that the light on it has no seams."""
    nx, nz = 8, 7; bm = bmesh.new(); a, b, d, e = -RIGHT, -LEFT, DEEP, DEEP + BACK
    g = [[bm.verts.new((a + (b - a) * i / nx, d + (e - d) * j / nz, 0)) for i in range(nx + 1)] for j in range(nz + 1)]
    for j in range(nz):
        for i in range(nx): bm.faces.new((g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i]))
    m.add(bm, 'Gloss', CREAMY, smooth=1); c = m.bins[(m.part, 'Gloss')]['c']; first = len(c) - nx * nz * 4
    for k in range(nx * nz):
        if (k // nx + k % nx) % 2: c[first + k * 4:first + k * 4 + 4] = [rgb('#a8452f') + (0.0,)] * 4


def Lamp(m):
    """A globe under the ceiling. The switch by the door is for this one too."""
    x, y, z = BULB; c = spot(x, z, 0)
    m.lathe([(0.075, 0), (0.075, 0.010), (0.030, 0.026), (0, 0.026)][::-1], 'Steel', BRASS, c=c + Vector((0, 0, HIGH)), rot=(180, 0, 0), seg=28); m.cyl(c + Vector((0, 0, y + 0.165)), 0.012, 0.16, 'Steel', BRASS, seg=12)
    m.lathe([(0.056, 0), (0.060, 0.030), (0.040, 0.044), (0, 0.044)], 'Steel', BRASS, c=c + Vector((0, 0, y + 0.078)), seg=28)
    m.lathe([(0, -0.098), (0.045, -0.092), (0.085, -0.066), (0.108, -0.022), (0.110, 0.022), (0.092, 0.060), (0.056, 0.084)], 'Glow', '#ffe0ae', c=c + Vector((0, 0, y)), seg=36, caps=False, alpha=0.25)


def leaf(m, x0, x1, y0, y1, front, col, knob, side):
    """A cupboard's door, with a frame round its middle. knob: how high, side: which end of it (-1 the one with the smaller x)."""
    cx, cy, w, h = -(x0 + x1) / 2, (y0 + y1) / 2, x1 - x0 - 0.008, y1 - y0 - 0.008
    m.box((cx, -front, cy), (w, 0.020, h), 'Paint', col, bevel=0.003); m.box((cx, -front - 0.0104, cy), (w - 0.075, 0.004, h - 0.075), 'Paint', shade(col, 0.86), bevel=0.002, seg=1); m.box((cx, -front - 0.0116, cy), (w - 0.092, 0.006, h - 0.092), 'Paint', col, bevel=0.003, seg=1)
    if knob: m.lathe([(0.006, 0), (0.006, 0.010), (0.014, 0.016), (0.014, 0.022), (0.008, 0.026), (0, 0.027)], 'Steel', BRASS, c=(cx - side * (w / 2 - 0.020), -front - 0.010, knob), rot=(90, 0, 0), seg=18)


def Counter(m, block):
    """Cupboards, the stove and the sink, below one worktop."""
    a, f = FX + WIDTH / 2 + 0.006, EDGE - 0.035
    for x0, x1 in ((a, STOVE[0]), SINK):
        block(m, x0, x1, 0.09, WORK_TOP - 0.03, Z, f - 0.012, 'Paint', shade(CREAMY, 0.9)); block(m, x0, x1, 0, 0.09, Z, f - 0.05, 'Paint', '#5a4632')
    leaf(m, a, STOVE[0], 0.09, 0.66, f, CREAMY, 0.60, 1); leaf(m, a, STOVE[0], 0.66, WORK_TOP - 0.03, f, CREAMY, None, 1); block(m, a + 0.14, STOVE[0] - 0.14, 0.738, 0.750, f, f + 0.034, 'Steel', STEEL, bevel=0.005)
    leaf(m, SINK[0], SINK[1], 0.09, WORK_TOP - 0.03, f, CREAMY, 0.70, -1)
    # A tea towel over the sink's door.
    x = -(SINK[0] + SINK[1]) / 2 - 0.02; m.box((x, -f - 0.022, 0.62), (0.17, 0.006, 0.36), 'Cloth', '#e9e3d2', bevel=0.003)
    for z in (0.47, 0.50, 0.74): m.box((x, -f - 0.0256, z), (0.171, 0.0012, 0.014), 'Cloth', TOMATO, smooth=1)
    block(m, a, STOVE[0], WORK_TOP - 0.03, WORK_TOP, Z, EDGE, 'Panel', BOARD, bevel=0.005)
    # Round the sink: a basin let into the worktop, and what's needed to get something clean.
    x0, x1 = SINK; s0, s1, b0, b1 = x0 + 0.055, x1 - 0.045, Z + 0.13, EDGE - 0.075
    for u0, u1, v0, v1 in ((x0, s0, Z, EDGE), (s1, x1, Z, EDGE), (s0, s1, Z, b0), (s0, s1, b1, EDGE)): block(m, u0, u1, WORK_TOP - 0.03, WORK_TOP, v0, v1, 'Panel', BOARD)
    t = 0.010; deep = 0.15
    for u0, u1, v0, v1 in ((s0 - t, s1 + t, b0 - t, b0), (s0 - t, s1 + t, b1, b1 + t), (s0 - t, s0, b0, b1), (s1, s1 + t, b0, b1)): block(m, u0, u1, WORK_TOP - deep, WORK_TOP + 0.004, v0, v1, 'Steel', '#c4c8cb', bevel=0.002, seg=1)
    block(m, s0, s1, WORK_TOP - deep, WORK_TOP - deep + 0.006, b0, b1, 'Steel', '#c4c8cb'); m.cyl(spot((s0 + s1) / 2, (b0 + b1) / 2, WORK_TOP - deep + 0.008), 0.022, 0.004, 'Steel', '#7d8184', seg=20)
    c = spot((s0 + s1) / 2, Z + 0.075, WORK_TOP); m.cyl(c + Vector((0, 0, 0.012)), 0.024, 0.024, 'Steel', '#d5d9dc', seg=20, bevel=0.004)
    m.tube([c + Vector(p) for p in ((0, 0, 0.02), (0, 0, 0.20), (0, -0.035, 0.255), (0, -0.095, 0.262), (0, -0.135, 0.225), (0, -0.138, 0.195))], 0.0095, 'Steel', '#d5d9dc', seg=12, smooth_path=5)
    for s, col in ((-1, '#c0392f'), (1, '#2a6fb0')): q = c + Vector((s * 0.075, 0, 0)); m.cyl(q + Vector((0, 0, 0.016)), 0.013, 0.032, 'Steel', '#d5d9dc', seg=16); m.box(q + Vector((0, -0.010, 0.036)), (0.014, 0.050, 0.009), 'Steel', '#d5d9dc', bevel=0.003); m.cyl(q + Vector((0, 0, 0.042)), 0.005, 0.003, 'Paint', col, seg=12)
    q = spot(x1 - 0.026, EDGE - 0.12, WORK_TOP); m.lathe([(0.021, 0), (0.023, 0.006), (0.023, 0.075), (0.012, 0.098), (0.009, 0.112)], 'Gloss', '#4fae5a', c=q, seg=20); m.cyl(q + Vector((0, 0, 0.121)), 0.008, 0.020, 'Plastic', WHITE, seg=14)
    m.box(spot(x0 + 0.030, EDGE - 0.10, WORK_TOP + 0.011), (0.044, 0.075, 0.022), 'Cloth', '#e8c93a', bevel=0.004, rot=(0, 0, 8)); m.box(spot(x0 + 0.030, EDGE - 0.10, WORK_TOP + 0.025), (0.043, 0.074, 0.007), 'Cloth', '#3f7a4d', bevel=0.002, rot=(0, 0, 8))
    Stove(m, block)


def Stove(m, block):
    x0, x1 = STOVE[0] + 0.004, STOVE[1] - 0.004; mid, f = (x0 + x1) / 2, EDGE - 0.01
    block(m, x0, x1, 0.05, WORK_TOP + 0.004, Z, f - 0.03, 'Gloss', ENAMEL, bevel=0.004); block(m, x0 + 0.02, x1 - 0.02, 0, 0.05, Z, f - 0.07, 'Plastic', INK)
    block(m, x0 - 0.002, x1 + 0.002, WORK_TOP - 0.012, WORK_TOP + 0.010, Z, f, 'Gloss', ENAMEL, bevel=0.006)
    # The oven: a door with a window and a rail, a drawer below it, and the knobs above.
    block(m, x0 + 0.006, x1 - 0.006, 0.22, 0.70, f - 0.032, f - 0.004, 'Gloss', ENAMEL, bevel=0.006); block(m, x0 + 0.07, x1 - 0.07, 0.31, 0.57, f - 0.012, f - 0.0015, 'Gloss', '#17151a', bevel=0.004)
    block(m, x0 + 0.006, x1 - 0.006, 0.065, 0.205, f - 0.032, f - 0.004, 'Gloss', ENAMEL, bevel=0.006); block(m, x0 + 0.006, x1 - 0.006, 0.715, WORK_TOP - 0.018, f - 0.032, f - 0.002, 'Gloss', '#dcd6c6', bevel=0.004)
    m.tube([spot(x0 + 0.05, f + 0.032, 0.645), spot(x1 - 0.05, f + 0.032, 0.645)], 0.0085, 'Steel', '#d5d9dc', seg=12)
    for x in (x0 + 0.075, x1 - 0.075): m.cyl(spot(x, f + 0.012, 0.645), 0.006, 0.040, 'Steel', '#d5d9dc', rot=(90, 0, 0), seg=10)
    for k in range(4):
        q = spot(x0 + 0.075 + k * (x1 - x0 - 0.15) / 3, f - 0.002, 0.778); m.cyl(q + Vector((0, -0.004, 0)), 0.026, 0.006, 'Steel', '#c4c8cb', rot=(90, 0, 0), seg=24); m.cyl(q + Vector((0, -0.015, 0)), 0.019, 0.020, 'Plastic', INK, r2=0.016, rot=(90, 0, 0), seg=20); m.box(q + Vector((0, -0.0258, 0.008)), (0.003, 0.002, 0.014), 'Paint', WHITE, smooth=1)
    # Four coils, a pan with an egg nobody has eaten, and the kettle.
    for k, (dx, dz, r) in enumerate(((-0.11, -0.13, 0.070), (0.11, -0.13, 0.058), (-0.11, -0.37, 0.058), (0.11, -0.37, 0.070))):
        q = spot(mid + dx, f + dz, WORK_TOP + 0.010); m.lathe([(0, 0.002), (r * 1.08, 0.002), (r * 1.2, 0.006), (r * 1.24, 0.001)], 'Steel', '#c4c8cb', c=q, seg=32)
        for j in range(3): m.ring(q + Vector((0, 0, 0.011)), r * (1 - 0.28 * j), 0.0052, 'Plastic', '#231f22', seg=32, sides=6)
    p = spot(mid - 0.11, f - 0.13, WORK_TOP + 0.028); m.lathe([(0, 0), (0.078, 0), (0.096, 0.030), (0.100, 0.030), (0.100, 0.033), (0.093, 0.033), (0.076, 0.006), (0, 0.006)], 'Plastic', '#26262a', c=p, seg=36); m.tube([p + Vector((0.080, -0.055, 0.026)), p + Vector((0.115, -0.080, 0.040)), p + Vector((0.190, -0.135, 0.046))], [0.007, 0.010, 0.009], 'Plastic', INK, seg=10, smooth_path=4)
    m.lathe([(0, 0.0085), (0.052, 0.008), (0.056, 0.006)][::-1], 'Gloss', '#f8f4ea', c=p + Vector((-0.008, 0.006, 0)), seg=26, wave=lambda a, t: 1 + 0.12 * math.sin(a * 3 + 1) + 0.06 * math.sin(a * 5)); m.ball(p + Vector((-0.004, 0.004, 0.009)), (0.020, 0.020, 0.011), 'Gloss', '#f2a81e', seg=18)
    p = spot(mid + 0.11, f - 0.37, WORK_TOP + 0.026); blue = '#2c6aa6'
    m.lathe([(0, 0), (0.076, 0), (0.086, 0.020), (0.082, 0.075), (0.056, 0.118), (0.040, 0.126)], 'Gloss', blue, c=p, seg=36); m.lathe([(0.042, 0.124), (0.036, 0.134), (0.010, 0.142), (0.010, 0.150), (0.014, 0.158), (0.008, 0.166), (0, 0.167)], 'Gloss', blue, c=p, seg=24)
    m.tube([p + Vector(q) for q in ((-0.070, -0.012, 0.045), (-0.100, -0.018, 0.072), (-0.118, -0.022, 0.108))], [0.018, 0.013, 0.010], 'Gloss', blue, seg=14, smooth_path=4); m.tube([p + Vector(q) for q in ((-0.055, 0, 0.112), (-0.050, 0, 0.180), (0, 0, 0.208), (0.050, 0, 0.180), (0.055, 0, 0.112))], 0.0065, 'Plastic', INK, seg=10, smooth_path=5)


def Fridge(m, block):
    """Round-shouldered and red, and open here: its door is one of the things that move. INSIDE is what lights it."""
    x0, x1, f, t = FX - WIDTH / 2 + 0.004, FX + WIDTH / 2 - 0.004, FRONT - 0.052, 0.038; top = TALL_ + 0.05; white = '#eef1ee'; back = Z + 0.075
    block(m, x0, x0 + t, LOW - 0.04, top - 0.012, Z + 0.01, f, 'Gloss', TOMATO, bevel=0.012); block(m, x1 - t, x1, LOW - 0.04, top - 0.012, Z + 0.01, f, 'Gloss', TOMATO, bevel=0.012)
    block(m, x0, x1, top - 0.060, top, Z + 0.01, f, 'Gloss', TOMATO, bevel=0.022, seg=4); block(m, x0 + 0.01, x1 - 0.01, 0.015, LOW + 0.03, Z + 0.01, f - 0.004, 'Plastic', '#2a2a2e', bevel=0.004)
    for x in (x0 + 0.06, x1 - 0.06): m.cyl(spot(x, f - 0.06, 0.01), 0.020, 0.020, 'Rubber', INK, seg=14)
    for k in range(9): block(m, x0 + 0.05 + k * 0.056, x0 + 0.085 + k * 0.056, 0.045, 0.075, f - 0.006, f - 0.001, 'Plastic', INK)
    # Inside: walls, three shelves of glass and wire, and the drawer nobody opens.
    a, b, lo, hi = x0 + t + 0.001, x1 - t - 0.001, LOW + 0.031, top - 0.061; q = lambda *p: m.quad([spot(*v) for v in p], 'Gloss', white)
    q((b, back, lo), (a, back, lo), (a, back, hi), (b, back, hi)); q((a, back, lo), (a, f, lo), (a, f, hi), (a, back, hi)); q((b, f, lo), (b, back, lo), (b, back, hi), (b, f, hi)); q((b, f, lo), (a, f, lo), (a, back, lo), (b, back, lo)); q((b, back, hi), (a, back, hi), (a, f, hi), (b, f, hi))
    m.box(spot(FX, INSIDE[2] + 0.02, hi - 0.012), (0.12, 0.07, 0.022), 'Glow', '#fff3d6', bevel=0.004, alpha=0.0)
    for y in SHELVES:
        block(m, a + 0.004, b - 0.004, y - 0.010, y, back + 0.01, f - 0.045, 'Gloss', '#cfe4e2', bevel=0.002, seg=1); block(m, a + 0.002, b - 0.002, y - 0.014, y + 0.003, f - 0.047, f - 0.036, 'Steel', '#d5d9dc', bevel=0.003, seg=1)
    block(m, a + 0.012, b - 0.012, lo + 0.012, SHELVES[2] - 0.045, back + 0.02, f - 0.055, 'Gloss', '#bcd8d4', bevel=0.012); block(m, a + 0.15, b - 0.15, SHELVES[2] - 0.095, SHELVES[2] - 0.075, f - 0.056, f - 0.040, 'Plastic', WHITE, bevel=0.005)
    # What's at the back of every fridge, behind the food.
    r = random.Random(6)
    jar = lambda x, z, y, w, h, col, lid: (m.lathe([(w * 0.92, 0), (w, 0.006), (w, h * 0.74), (w * 0.72, h * 0.86), (w * 0.72, h * 0.88)], 'Gloss', col, c=spot(x, z, y), seg=20), m.cyl(spot(x, z, y + h * 0.94), w * 0.78, h * 0.13, 'Plastic', lid, seg=20, bevel=0.002))
    jar(b - 0.045, back + 0.055, SHELVES[0], 0.030, 0.15, '#c22a1c', WHITE); jar(b - 0.115, back + 0.050, SHELVES[0], 0.027, 0.12, '#e8b820', '#2f6b4f'); jar(FX, back + 0.055, SHELVES[0], 0.033, 0.11, '#6b8f3a', '#d9d0b8'); jar(a + 0.10, back + 0.050, SHELVES[0], 0.024, 0.17, '#4a2a18', TOMATO)
    block(m, a + 0.02, a + 0.12, SHELVES[1], SHELVES[1] + 0.13, back + 0.02, back + 0.10, 'Paint', '#e9e3d2', bevel=0.003); block(m, a + 0.02, a + 0.12, SHELVES[1] + 0.045, SHELVES[1] + 0.085, back + 0.099, back + 0.1012, 'Paint', '#2a6fb0'); jar(b - 0.06, back + 0.055, SHELVES[1], 0.036, 0.14, '#8a4a9a', '#e9e3d2'); jar(FX + 0.01, back + 0.05, SHELVES[1], 0.026, 0.10, '#d8702a', INK)
    block(m, FX - 0.10, FX + 0.10, SHELVES[2], SHELVES[2] + 0.075, back + 0.015, back + 0.115, 'Cloth', '#b9b3a4', bevel=0.008)
    for k in range(6): m.ball(spot(FX - 0.078 + k * 0.031, back + 0.065, SHELVES[2] + 0.080), (0.0150, 0.0150, 0.021), 'Plastic', '#ead9bd' if k % 3 else '#d8b58c', seg=14)
    # On top of it, out of reach.
    y = top; z = Z + 0.17
    for x, w, h, d, col, ink, word, tw in ((b - 0.02, 0.19, 0.28, 0.065, '#e8b820', '#b8352c', 'OH OH!', -9), (a + 0.12, 0.18, 0.27, 0.060, '#2a6fb0', '#f6d99a', 'STARS', 12)):
        keep, m.place = m.place, m.place @ Matrix.Translation(spot(x - 0.06, z, y)) @ turn(z=tw); m.box((0, 0, h / 2), (w, d, h), 'Paint', col, bevel=0.002, seg=1); m.text(word, (0, -d / 2 - 0.0006, h * 0.78), 0.044, 'Paint', ink, deep=0.0008, fine=3); m.lathe([(0, 0), (0.058, 0), (0.062, 0.002), (0, 0.004)], 'Paint', WHITE, c=(0, -d / 2 - 0.0002, h * 0.36), rot=(90, 0, 0), seg=28)
        for k in range(7): u = k * 2.4; m.ring((math.cos(u) * 0.012 * k ** 0.6 * 1.5, -d / 2 - 0.005, h * 0.36 + math.sin(u) * 0.012 * k ** 0.6 * 1.5), 0.0085, 0.0038, 'Paint', ('#e07a3a', '#e8b820', TOMATO)[k % 3], rot=(90 + r.uniform(-20, 20), 0, 0), seg=14, sides=6)
        m.place = keep


def Micro(m, block):
    """Its light and its door are among the things that move."""
    x0, x1, y0, y1, f, b = MX - MWIDE / 2, MX + MWIDE / 2, WORK_TOP + 0.008, WORK_TOP + MTALL, MFRONT - 0.028, MFRONT - 0.34; hollow = x1 - 0.010 - LEAF; shell, dark = '#d9d4c6', '#3a3a40'
    for x in (x0 + 0.04, x1 - 0.04):
        for z in (f - 0.04, b + 0.04): m.cyl(spot(x, z, WORK_TOP + 0.005), 0.012, 0.010, 'Rubber', INK, seg=12)
    block(m, x0, x1, y1 - 0.018, y1, b, f, 'Plastic', shell, bevel=0.006); block(m, x0, x1, y0, y0 + 0.020, b, f, 'Plastic', shell, bevel=0.006); block(m, x1 - 0.018, x1, y0, y1, b, f, 'Plastic', shell, bevel=0.006); block(m, x0, hollow, y0, y1, b, f, 'Plastic', shell, bevel=0.006); block(m, x0, x1, y0, y1, b, b + 0.012, 'Plastic', shell, bevel=0.004)
    u0, u1, v0, v1, w = hollow + 0.001, x1 - 0.019, y0 + 0.021, y1 - 0.019, b + 0.013; q = lambda *p: m.quad([spot(*v) for v in p], 'Plastic', '#b9b7b0')
    q((u1, w, v0), (u0, w, v0), (u0, w, v1), (u1, w, v1)); q((u0, w, v0), (u0, f, v0), (u0, f, v1), (u0, w, v1)); q((u1, f, v0), (u1, w, v0), (u1, w, v1), (u1, f, v1)); q((u1, f, v0), (u0, f, v0), (u0, w, v0), (u1, w, v0)); q((u1, w, v1), (u0, w, v1), (u0, f, v1), (u1, f, v1))
    # The keys, and a clock that nobody has ever set.
    mid = (x0 + hollow) / 2; block(m, x0 + 0.006, hollow - 0.004, y0 + 0.010, y1 - 0.010, f - 0.004, f + 0.012, 'Plastic', dark, bevel=0.004); block(m, x0 + 0.016, hollow - 0.014, y1 - 0.056, y1 - 0.024, f + 0.010, f + 0.0132, 'Gloss', INK, bevel=0.001, seg=1)
    m.text('12:00', spot(mid, f + 0.0136, y1 - 0.041), 0.026, 'Glow', '#5affb0', deep=0.0005, fine=2, alpha=0.0)
    for r in range(4):
        for k in range(3): m.box(spot(mid + (1 - k) * 0.028, f + 0.0135, y1 - 0.082 - r * 0.026), (0.021, 0.005, 0.017), 'Plastic', '#c9c4b6' if r < 3 or k == 1 else ('#4fae5a' if k == 2 else TOMATO), bevel=0.002, seg=1)
    block(m, x0 + 0.018, hollow - 0.016, y0 + 0.018, y0 + 0.044, f + 0.010, f + 0.018, 'Plastic', '#c9c4b6', bevel=0.003)
    # The toaster lives on top of it.
    c = spot(MX + 0.03, (f + b) / 2, y1 + 0.004); m.box(c + Vector((0, 0, 0.080)), (0.23, 0.145, 0.150), 'Steel', '#d5d9dc', bevel=0.030, seg=4); m.box(c + Vector((0, 0, 0.010)), (0.215, 0.13, 0.020), 'Plastic', INK, bevel=0.004)
    for s in (-1, 1): m.box(c + Vector((0, s * 0.030, 0.1545)), (0.165, 0.022, 0.003), 'Plastic', INK, smooth=1); m.box(c + Vector((-0.005, s * 0.030, 0.160)), (0.110, 0.012, 0.050), 'Cloth', '#c98a42', bevel=0.005); m.box(c + Vector((-0.005, s * 0.030 - s * 0.0062, 0.162)), (0.094, 0.0010, 0.040), 'Cloth', '#efd6a0', smooth=1)
    m.box(c + Vector((-0.120, 0, 0.100)), (0.018, 0.034, 0.012), 'Plastic', INK, bevel=0.003)


def Above(m, block):
    """Tiles, two cupboards, and the hood between them."""
    a = FX + WIDTH / 2 + 0.006; n = round((RIGHT - a) / 0.111); w = (RIGHT - a) / n; r = random.Random(3)
    block(m, a, RIGHT, WORK_TOP, 1.47, Z, Z + 0.004, 'Paint', '#cfc6b0')
    for j in range(5):
        for i in range(n): m.box(spot(a + (i + 0.5) * w, Z + 0.0065, WORK_TOP + 0.010 + 0.058 + j * 0.1175), (w - 0.005, 0.009, 0.1125), 'Gloss', shade('#f4efe2' if (i * 3 + j * 5) % 11 else '#8fc0b4', r.uniform(0.95, 1.0)), bevel=0.0025, seg=1)
    f = Z + 0.30; y0, y1 = 1.47, HIGH - 0.10
    for x0, x1, side in ((a, STOVE[0], 1), (SINK[0], SINK[1], -1)):
        block(m, x0, x1, y0, y1, Z, f - 0.011, 'Paint', shade(CREAMY, 0.9)); leaf(m, x0, x1, y0, y1, f, CREAMY, y0 + 0.055, side)
    block(m, a - 0.004, RIGHT, y1, y1 + 0.030, Z, f + 0.016, 'Paint', '#d8c9a4', bevel=0.008)
    x0, x1 = STOVE; mid = (x0 + x1) / 2  # the hood
    q = [(-0.225, 0), (0.225, 0), (0.225, 0.05), (0.095, 0.27), (-0.095, 0.27), (-0.225, 0.05)]; m.slab(q, 0.33, 'Steel', '#c4c8cb', m=Matrix.Translation(spot(mid, Z + 0.006, 1.52)) @ turn(x=90), bevel=0.006)
    block(m, mid - 0.09, mid + 0.09, 1.78, y1, Z, Z + 0.24, 'Steel', '#c4c8cb', bevel=0.004); block(m, x0 + 0.02, x1 - 0.02, 1.528, 1.562, Z + 0.334, Z + 0.340, 'Paint', INK); m.box(spot(mid - 0.14, Z + 0.342, 1.545), (0.020, 0.004, 0.012), 'Glow', '#ff5a2a', alpha=0.0); m.box(spot(HOOD[0], HOOD[2], 1.517), (0.16, 0.06, 0.006), 'Glow', '#ffe2b0', bevel=0.002, alpha=0.0)
    # A rail with what you stir with.
    m.tube([spot(x0 + 0.05, Z + 0.035, 1.385), spot(x1 - 0.05, Z + 0.035, 1.385)], 0.005, 'Steel', BRASS, seg=8)
    for k, x in enumerate((x0 + 0.10, x0 + 0.19, x0 + 0.28, x0 + 0.37)):
        c = spot(x, Z + 0.040, 1.385); m.tube([c, c + Vector((0, 0, -0.15))], 0.0052, 'Wood' if k % 2 else 'Steel', OAK if k % 2 else '#c4c8cb', seg=8)
        if k == 0: m.ball(c + Vector((0, -0.006, -0.175)), (0.030, 0.016, 0.030), 'Steel', '#c4c8cb', seg=18)
        if k == 1: m.box(c + Vector((0, 0, -0.18)), (0.046, 0.006, 0.066), 'Wood', OAK, bevel=0.003)
        if k == 2:
            for s in range(4): m.ring(c + Vector((0, 0, -0.175)), 0.024, 0.0016, 'Steel', '#d5d9dc', rot=(90, 0, s * 45), seg=20, sides=4)
        if k == 3: m.ball(c + Vector((0, 0, -0.17)), (0.022, 0.008, 0.032), 'Wood', OAK, seg=16)


def Sides(m, block):
    """On the wall towards the nook a blackboard and a shelf, on the other one how much everybody has grown."""
    x, q = RIGHT, -2.93; frame = Matrix.Translation(spot(x - 0.010, q, 1.36)) @ turn(z=90); keep, m.place = m.place, m.place @ frame
    m.box((0, 0, 0), (0.50, 0.022, 0.46), 'Panel', '#7c4f2e', bevel=0.005); m.box((0, -0.0095, 0), (0.45, 0.006, 0.41), 'Paint', '#26302c', bevel=0.001, seg=1); chalk = lambda words, x_, y, s, col='#e6e2d4', rot=0: m.text(words, (x_, -0.0128, y), s, 'Paint', col, deep=0.0004, rot=(90, rot, 0), fine=3)
    chalk('EAT FIRST,', 0, 0.135, 0.066, '#f6d99a', 1.5); chalk('WIN LATER', 0, 0.065, 0.066, '#f6d99a', 1.5)
    for k, words in enumerate(('PIZZA  WINGS', 'MAC  SODA', 'ONE EACH!')): chalk(words, 0, -0.018 - 0.056 * k, 0.040, '#e6e2d4' if k < 2 else '#e88a7a', -1)
    m.box((0.05, -0.020, -0.222), (0.16, 0.022, 0.010), 'Panel', '#7c4f2e', bevel=0.002); m.cyl((0.06, -0.024, -0.2125), 0.005, 0.045, 'Paint', WHITE, rot=(0, 90, 0), seg=10); m.place = keep
    y = 1.76; block(m, x - 0.17, x, y - 0.022, y, -3.42, -2.62, 'Panel', BOARD, bevel=0.004)
    for z in (-3.30, -2.74): block(m, x - 0.13, x, y - 0.045, y - 0.022, z - 0.010, z + 0.010, 'Panel', '#7c4f2e', bevel=0.003); block(m, x - 0.022, x, y - 0.14, y - 0.022, z - 0.010, z + 0.010, 'Panel', '#7c4f2e', bevel=0.003)
    for k, (z, h, col, lid) in enumerate(((-3.33, 0.17, '#e2c79a', BRASS), (-3.21, 0.15, '#c9683a', BRASS), (-3.10, 0.13, '#5a3a20', BRASS))):
        p = spot(x - 0.085, z, y); m.lathe([(0.044, 0), (0.048, 0.005), (0.048, h * 0.80), (0.040, h * 0.88)], 'Gloss', col, c=p, seg=24); m.cyl(p + Vector((0, 0, h * 0.94)), 0.043, h * 0.12, 'Steel', lid, seg=24, bevel=0.003); m.box(p + Vector((0.0475, 0, h * 0.42)), (0.002, 0.044, 0.034), 'Paint', WHITE, smooth=1)
    for z, col in ((-2.96, TOMATO), (-2.865, '#2c6aa6'), (-2.77, '#e8b820')):  # mugs
        p = spot(x - 0.09, z, y); m.lathe([(0.030, 0), (0.034, 0.004), (0.036, 0.078), (0.033, 0.078), (0.031, 0.008), (0, 0.008)], 'Gloss', col, c=p, seg=24, caps=False); m.ring(p + Vector((0.044, 0, 0.040)), 0.020, 0.0045, 'Gloss', col, rot=(90, 0, 0), seg=18, sides=6)
    # Behind the opened fridge there's just enough room for this.
    x = LEFT; keep, m.place = m.place, m.place @ Matrix.Translation(spot(x + 0.002, -2.735, 0)) @ turn(z=-90)
    m.box((0, 0, 1.13), (0.095, 0.004, 0.62), 'Paint', '#f2ecdc', bevel=0.001, seg=1)
    for k in range(13): m.box((-0.036 + (0.006 if k % 4 == 0 else 0), -0.0024, 0.85 + k * 0.045), (0.036 if k % 4 == 0 else 0.022, 0.0010, 0.0035), 'Paint', INK, smooth=1)
    for h, col, words in ((0.93, '#c0392f', 'ME'), (0.985, '#2a6fb0', 'YOU'), (1.14, '#c0392f', 'ME'), (1.155, '#2a6fb0', 'YOU'), (1.29, '#2f6b4f', 'CAT')): m.box((0.020, -0.0028, h), (0.050, 0.0012, 0.0030), 'Paint', col, smooth=1); m.text(words, (0.024, -0.0030, h + 0.012), 0.017, 'Paint', col, deep=0.0004, fine=2)
    m.place = keep


def lights():
    """For light.py: [(set, kind, where, power, size, colour)], and two that are always on: the one in the fridge, which nobody knows because its door is shut, and the one under the hood."""
    return [('lamps', 'POINT', spot(BULB[0], BULB[2], BULB[1] - 0.02), 27, 0.09, (1.0, 0.74, 0.46))], spot(INSIDE[0], INSIDE[2], INSIDE[1]), spot(HOOD[0], HOOD[2], HOOD[1])


# ---------------------------------------------------------------- what moves

def FridgeDoor(m):
    """On its hinge at the origin, from the floor up; it reaches to -x here, and its front looks along -y."""
    m.part = 'FridgeDoor'; w, lo, hi = WIDTH - 0.020, LOW - 0.035, TALL_ + 0.036; mid, tall = -w / 2 - 0.002, hi - lo; r = random.Random(2)
    m.box((mid, -0.037, (lo + hi) / 2), (w, 0.050, tall), 'Gloss', TOMATO, bevel=0.022, seg=5); m.box((mid, -0.009, (lo + hi) / 2), (w - 0.030, 0.014, tall - 0.034), 'Rubber', '#d9d9d4', bevel=0.004); m.box((mid, 0.002, (lo + hi) / 2), (w - 0.090, 0.012, tall - 0.110), 'Gloss', '#eef1ee', bevel=0.005)
    m.tube([(-0.525, -0.062, 0.80), (-0.525, -0.092, 0.83), (-0.525, -0.092, 1.13), (-0.525, -0.062, 1.16)], 0.011, 'Steel', '#dfe3e6', seg=14, smooth_path=4)
    for z in (lo + 0.13, lo + 0.155): m.box((mid, -0.0625, z), (w - 0.06, 0.004, 0.008), 'Steel', '#dfe3e6', bevel=0.0015, seg=1)
    m.text('Polar', (-0.445, -0.0632, hi - 0.075), 0.055, 'Steel', '#dfe3e6', deep=0.003, fine=4)
    # What's stuck on it. The middle is for the players' own pictures: see polaroid.py.
    for k, (ch, col, tw) in enumerate((('1', '#e8b820', -8), ('V', '#2a8f96', 6), ('1', '#4fae5a', 10))): m.text(ch, (-0.30 + k * 0.052, -0.0645, 1.275 + 0.008 * (k % 2)), 0.075, 'Plastic', col, deep=0.004, rot=(90, tw, 0), fine=4)
    keep, m.place = m.place, m.place @ at((-0.150, -0.0632, 0.505), (0, 5, 0)); m.box((0, 0, 0), (0.155, 0.0012, 0.195), 'Paint', '#f6f1e2', smooth=1)  # drawn by somebody who lives here
    line = lambda pts, col, w_=0.0022: m.tube([(x, -0.0014, z) for x, z in pts], w_, 'Paint', col, seg=5, flat=0.4)
    m.box((0, -0.0010, -0.075), (0.150, 0.0008, 0.036), 'Paint', '#7fb867', smooth=1); m.cyl((0.048, -0.0012, 0.066), 0.017, 0.0010, 'Paint', '#f2c14a', rot=(90, 0, 0), seg=20)
    for s, col in ((-1, '#c0392f'), (1, '#2a6fb0')):
        c = s * 0.030; m.ring((c, -0.0014, 0.022), 0.0125, 0.0016, 'Paint', col, rot=(90, 0, 0), seg=18, sides=5); line([(c, 0.009), (c, -0.028)], col); line([(c - 0.012, -0.062), (c, -0.028), (c + 0.012, -0.062)], col); line([(c - 0.018, 0.004 + s * 0.006), (c, -0.004), (c + 0.018, 0.004 - s * 0.006)], col)
    m.place = keep; m.cyl((-0.158, -0.0665, 0.593), 0.011, 0.007, 'Plastic', '#e4528f', rot=(90, 0, 0), seg=18, bevel=0.002)
    keep, m.place = m.place, m.place @ at((-0.365, -0.0632, 0.495), (0, -4, 0)); picture(m, 'Pizza', (0, 0, 0), 0.12, 0.12); m.box((0.0, -0.003, 0.055), (0.030, 0.006, 0.012), 'Plastic', '#2f6b4f', bevel=0.002); m.place = keep
    # In the door: eggs' neighbours.
    for z, high in ((lo + 0.14, 0.085), (lo + 0.60, 0.070), (lo + 1.00, 0.060)):
        m.box((mid, 0.062, z), (w - 0.110, 0.110, 0.008), 'Gloss', '#e4eae8', bevel=0.002, seg=1); m.box((mid, 0.115, z + high / 2), (w - 0.110, 0.006, high), 'Gloss', '#cfe4e2', bevel=0.002, seg=1)
        for s in (-1, 1): m.box((mid + s * (w - 0.114) / 2, 0.062, z + high / 2), (0.006, 0.110, high), 'Gloss', '#cfe4e2', bevel=0.002, seg=1)
    z = lo + 0.144; m.box((-0.42, 0.060, z + 0.115), (0.085, 0.085, 0.23), 'Paint', '#f6f1e2', bevel=0.004); m.slab([(-0.0425, 0), (0.0425, 0), (0, 0.045)], 0.085, 'Paint', '#f6f1e2', m=at((-0.42, 0.1025, z + 0.23), (90, 0, 0))); m.box((-0.42, 0.1033, z + 0.12), (0.086, 0.0014, 0.075), 'Paint', '#2a6fb0', smooth=1); m.text('MILK', (-0.42, 0.1045, z + 0.12), 0.033, 'Paint', WHITE, deep=0.0006, rot=(90, 0, 180), fine=3)
    bottle = lambda x, z_, r_, h, col, cap: (m.lathe([(r_ * 0.94, 0), (r_, 0.008), (r_, h * 0.60), (r_ * 0.42, h * 0.84), (r_ * 0.42, h * 0.92)], 'Gloss', col, c=(x, 0.062, z_), seg=22), m.cyl((x, 0.062, z_ + h * 0.96), r_ * 0.50, h * 0.09, 'Plastic', cap, seg=18, bevel=0.002))
    bottle(-0.28, z, 0.040, 0.27, '#e07a1e', '#2f6b4f'); bottle(-0.17, z, 0.036, 0.24, '#7a1f2a', '#d9d0b8'); z = lo + 0.604; bottle(-0.45, z, 0.028, 0.18, '#c22a1c', WHITE); bottle(-0.37, z, 0.028, 0.17, '#e8b820', TOMATO); bottle(-0.14, z, 0.024, 0.15, '#3a6b2f', INK)
    m.box((-0.25, 0.060, z + 0.030), (0.11, 0.055, 0.052), 'Paint', '#f2d56a', bevel=0.004); z = lo + 1.004
    for k in range(7): m.ball((-0.46 + k * 0.058, 0.060, z + 0.026), (0.0185, 0.0185, 0.025), 'Plastic', ('#ead9bd', '#d8b58c', '#f2ecdc')[r.randrange(3)], seg=16)


def MicroDoor(m):
    """On its hinge at the origin; it reaches to +x here. You look through its grid at what's going round."""
    m.part = 'MicroDoor'; w, h, d = LEAF - 0.004, MTALL - 0.028, 0.022; z0 = 0.004; col, b = '#d9d4c6', 0.042
    for x, wide in ((b / 2, b), (w - b / 2, b)): m.box((x + 0.002, 0, z0 + h / 2), (wide, d, h), 'Plastic', col, bevel=0.004)
    for z in (z0 + b * 0.42, z0 + h - b * 0.42): m.box((w / 2 + 0.002, 0, z), (w - 0.004, d, b * 0.84), 'Plastic', col, bevel=0.004)
    n, k = 19, 14
    for i in range(1, n): m.box((b + (w - 2 * b) * i / n + 0.002, 0.001, z0 + h / 2), (0.0042, 0.003, h - b), 'Plastic', INK, smooth=1)
    for j in range(1, k): m.box((w / 2 + 0.002, 0.001, z0 + b * 0.8 + (h - 1.6 * b) * j / k), (w - 1.6 * b, 0.0032, 0.0040), 'Plastic', INK, smooth=1)
    m.tube([(w - 0.020, -0.010, z0 + 0.045), (w - 0.020, -0.034, z0 + 0.060), (w - 0.020, -0.034, z0 + h - 0.060), (w - 0.020, -0.010, z0 + h - 0.045)], 0.0065, 'Plastic', INK, seg=10, smooth_path=3)


def Turntable(m):
    m.part = 'Turntable'; m.lathe([(0.030, 0), (0.105, 0.004), (0.112, 0.012), (0.108, 0.012), (0.100, 0.007), (0, 0.007)], 'Gloss', '#cfe4e2', seg=36)
    m.part = 'MicroLight'  # on its back wall: seen from its plate
    m.quad([(-0.135, 0.128, -0.012), (0.135, 0.128, -0.012), (0.135, 0.128, 0.190), (-0.135, 0.128, 0.190)], 'Glow', '#ffc46a', alpha=0.0)


def Plate(m):
    m.part = 'Plate'; m.lathe([(0.034, 0), (0.040, 0.003), (0.074, 0.010), (0.078, 0.013), (0.073, 0.013), (0.040, 0.007), (0, 0.007)], 'Gloss', '#f6f3ea', seg=32); m.ring((0, 0, 0.0122), 0.070, 0.0014, 'Paint', '#2a6fb0', seg=32, sides=5)


# What you can eat. The fingers are at the origin, and the end they bite is at +y. One for every bite that's out of it: see Span() in Stance.Eat.cs.

def chewed(half, end, bitten, n=3, deep=0.007):
    """The edge a bite leaves, from one side to the other: teeth marks."""
    if not bitten: return [(0, end)]
    return [(half * math.cos(math.pi * k / (n * 6)), end - deep * (1 - abs(math.sin(n * math.pi * k / (n * 6)))) - 0.004 * math.sin(math.pi * k / (n * 6))) for k in range(n * 6 + 1)]


def Pizza(m):
    for n in range(3):
        m.part = 'Pizza%d' % n; end = 0.030 + 0.105 * (1 - n * 0.34); half = lambda y: 0.060 * (0.137 - y) / 0.167
        def cut(k, lift): return [(-half(-0.028) * k, -0.028), (half(-0.028) * k, -0.028)] + ([(half(end) * k + 1e-4, end - 0.004)] if n else []) + [(x * k, y) for x, y in chewed(half(end), end - lift, n)] + ([(-half(end) * k - 1e-4, end - 0.004)] if n else [])
        m.slab(cut(1, 0), 0.006, 'Cloth', '#d8a251', m=move(0, 0, -0.005)); m.slab(cut(0.96, 0.002), 0.0022, 'Gloss', '#b83220', m=move(0, 0, 0.001)); m.slab(cut(0.90, 0.004), 0.0030, 'Gloss', '#f0bb48', m=move(0, 0, 0.0025))
        m.tube([(-0.062, -0.024, 0.002), (-0.032, -0.033, 0.004), (0, -0.036, 0.004), (0.032, -0.033, 0.004), (0.062, -0.024, 0.002)], [0.009, 0.0115, 0.012, 0.0115, 0.009], 'Cloth', '#c4853c', seg=12, smooth_path=4)
        for x, y, r in ((0.018, 0.000, 0.014), (-0.021, 0.018, 0.014), (0.012, 0.045, 0.013), (-0.008, 0.076, 0.012)):
            if y + r * 0.6 < end - 0.006 * (n > 0): m.lathe([(0, 0.0072), (r * 0.86, 0.0072), (r, 0.0086), (r, 0.0050)], 'Gloss', '#a8281c', c=(x, y, 0), seg=18)
        if n == 0: m.tube([(0.002, 0.128, 0.004), (0.003, 0.136, -0.006), (0.002, 0.139, -0.024)], [0.004, 0.0032, 0.0042], 'Gloss', '#f0bb48', seg=8, smooth_path=3)


def Wings(m):
    for n in range(3):
        m.part = 'Wings%d' % n
        m.tube([(0, -0.036, 0), (0, 0, 0.001), (0, 0.046, 0)], [0.0068, 0.0055, 0.0065], 'Plastic', '#f0e6d2', seg=12, smooth_path=3)
        for y, s in ((-0.040, 1), (0.049, 0.9)):
            for x in (-0.0048, 0.0048): m.ball((x * s, y, 0), 0.0068 * s, 'Plastic', '#f0e6d2', seg=12)
        sauce = '#c23a12'
        if n == 0: m.blob([((0, 0.040, 0.001), (0.026, 0.033, 0.023)), ((0, 0.010, 0), (0.014, 0.022, 0.013)), ((0.010, 0.052, 0.007), (0.016, 0.018, 0.014))], 'Gloss', sauce, voxel=0.0035, smooth=5, faces=900)
        if n == 1: m.blob([((-0.004, 0.034, 0), (0.019, 0.030, 0.018)), ((0, 0.010, 0), (0.013, 0.022, 0.012))], 'Gloss', sauce, voxel=0.0035, smooth=5, faces=700); m.ball((0.006, 0.047, 0.007), (0.013, 0.014, 0.011), 'Cloth', '#e9c9a0', seg=16)
        if n == 2: m.blob([((-0.002, 0.014, 0), (0.0115, 0.020, 0.0105))], 'Gloss', sauce, voxel=0.0035, smooth=4, faces=400); m.ball((0.001, 0.030, 0.002), (0.0085, 0.010, 0.0085), 'Cloth', '#e9c9a0', seg=14)
        for x, y, z in ((0.012, 0.030, 0.021), (-0.012, 0.045, 0.019), (-0.004, 0.018, 0.013)):
            if n == 0: m.ball((x, y, z), 0.0022, 'Plastic', '#e8d9a0', seg=8)


def Cookie(m):
    """Folded over a slip of paper."""
    for n in range(3):
        m.part = 'Cookie%d' % n; end = 0.012 + 0.026 * (1 - n * 0.34); bm = bmesh.new()
        me = kit.melt([((-0.031, -0.010, -0.004), (-0.010, 0.018, 0.006), 0.0095, 0.0165), ((0.031, -0.010, -0.004), (0.010, 0.018, 0.006), 0.0095, 0.0165), ((0, 0.018, 0.010), (0.015, 0.018, 0.014))], 0.0035, 4, 900); bm.from_mesh(me); bpy.data.meshes.remove(me)
        if n:
            for a in (-28, 0, 28):
                w = Vector((math.sin(math.radians(a)), math.cos(math.radians(a)), 0)); out = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, end - 0.004, 0) if a else (0, end, 0), plane_no=w, clear_outer=True)
                bmesh.ops.holes_fill(bm, edges=[e for e in out['geom_cut'] if isinstance(e, bmesh.types.BMEdge)])
        m.add(bm, 'Plastic', '#dba04c', smooth=50); m.box((0.012, -0.004, -0.012), (0.012, 0.040, 0.0008), 'Paint', '#f8f5ea', rot=(0, 12, -18), smooth=1)


def Soda(m):
    """The same all the way down: nobody sees how much is left."""
    m.part = 'Soda0'; r, h = 0.0285, 0.052; grape, dark = '#7a35b8', '#4a1c78'
    m.lathe([(r * 0.62, -h + 0.004), (r * 0.80, -h), (r, -h + 0.009), (r, -h + 0.010)], 'Steel', STEEL, seg=28); m.lathe([(r, -h + 0.010), (r, h - 0.014)], 'Gloss', grape, seg=28, caps=False)
    m.lathe([(r, h - 0.014), (r * 0.83, h - 0.003), (r * 0.82, h), (r * 0.76, h), (r * 0.74, h - 0.005), (0, h - 0.005)], 'Steel', STEEL, seg=28, caps=False); m.cyl((0, 0.012, h - 0.0045), (0.0065), 0.0012, 'Plastic', INK, seg=12); m.box((0, -0.002, h - 0.0036), (0.010, 0.017, 0.0014), 'Steel', '#d5d9dc', bevel=0.0005, seg=1)
    for z in (-0.034, 0.031): m.lathe([(r + 0.0004, z - 0.0035), (r + 0.0004, z + 0.0035)], 'Paint', '#f2c14a', seg=28, caps=False)
    for a in (0, 180):  # a bunch on both sides
        for x, z in ((-0.0090, 0.0100), (0, 0.0100), (0.0090, 0.0100), (-0.0045, 0.0025), (0.0045, 0.0025), (0, -0.0050)):
            keep, m.place = m.place, m.place @ turn(z=a + math.degrees(x / r)); m.ball((0, -r, z + 0.001), (0.0050, 0.0026, 0.0050), 'Gloss', '#c79aec', seg=12); m.place = keep
        keep, m.place = m.place, m.place @ turn(z=a); m.ball((0.004, -r - 0.0004, 0.0195), (0.0075, 0.0014, 0.0040), 'Paint', '#5ab04f', rot=(0, -20, 0), seg=12); m.place = keep


def noodle(m, c, rot, s=1.0, **k): m.ring(c, 0.0085 * s, 0.0042 * s, 'Gloss', '#f2b02c', seg=20, sides=8, arc=150, rot=rot, **k)


def Mac(m):
    """In a paper tub, with less and less in it."""
    r = random.Random(9)
    for n in range(3):
        m.part = 'Mac%d' % n; lo, hi, h = 0.026, 0.036, 0.034; full = 0.024 - 0.019 * n
        m.lathe([(0, -h + 0.002), (lo, -h + 0.002), (lo + 0.001, -h), (hi, h), (hi + 0.0018, h + 0.001), (hi + 0.0012, h + 0.0035), (hi - 0.0015, h + 0.001), (lo - 0.0015, -h + 0.006), (0, -h + 0.006)], 'Paint', '#2c5fae', seg=32, caps=False)
        g = lambda z: lo + (hi - lo) * (z + h) / (2 * h) + 0.0005; m.lathe([(g(-0.012), -0.012), (g(0.014), 0.014)], 'Paint', '#f6d23a', seg=32, caps=False)
        for a in (0, 180): keep, m.place = m.place, m.place @ turn(z=a); m.text('MAC', (0, -g(0.001) - 0.0006, 0.001), 0.019, 'Paint', '#b8352c', deep=0.0008, rot=(82, 0, 0), fine=2); m.place = keep
        w = g(full) - 0.0035; m.lathe([(w, full - 0.004), (w * 0.8, full), (0, full + 0.002)], 'Gloss', '#e59a1c', seg=24, caps=False)
        for k in range(17): a = k * 2.4; q = (w - 0.008) * math.sqrt((k + 0.5) / 17); noodle(m, (math.cos(a) * q, math.sin(a) * q, full + 0.003 + r.uniform(0, 0.004)), (r.uniform(-50, 50), r.uniform(-50, 50), r.uniform(0, 360)), 0.82)
    m.part = 'Spoon'; m.tube([(0, -0.030, 0.002), (0, 0.030, 0), (0, 0.072, -0.004)], [0.0040, 0.0030, 0.0026], 'Steel', '#dfe3e6', seg=8, smooth_path=3); m.lathe([(0.0115, 0.004), (0.0085, -0.001), (0, -0.003)][::-1], 'Steel', '#dfe3e6', c=(0, 0.086, -0.003), size=(1, 1.35, 1), seg=20, caps=False); m.lathe([(0, -0.0024), (0.0082, -0.0004), (0.0112, 0.004)][::-1], 'Steel', '#dfe3e6', c=(0, 0.086, -0.003), size=(1, 1.35, 1), seg=20, caps=False)
    m.part = 'Spoonful'; noodle(m, (-0.003, 0.084, 0.002), (20, 10, 40), 0.8); noodle(m, (0.004, 0.090, 0.003), (-30, 20, 200), 0.8)


def Garlic(m):
    r = random.Random(5)
    for n in range(3):
        m.part = 'Garlic%d' % n; end = 0.030 + 0.080 * (1 - n * 0.34)
        def cut(k):
            w = 0.034 * k; rear = [(-w * math.cos(a), -0.032 * k + 0.0 - 0.018 * k * math.sin(a) + 0.010) for a in (math.pi * i / 10 for i in range(11))]
            if n: return rear + [(x, y) for x, y in chewed(w, end - (1 - k) * 0.05, 1)]
            return rear + [(w * math.cos(a), end - 0.026 + 0.026 * k * math.sin(a)) for a in (math.pi * i / 10 for i in range(11))]
        m.slab(cut(1), 0.015, 'Cloth', '#b9772f', m=move(0, 0, -0.009), bevel=0.003); m.slab(cut(0.90), 0.0030, 'Cloth', '#f0d48c', m=move(0, 0, 0.0052)); m.slab(cut(0.72), 0.0016, 'Gloss', '#f2c552', m=move(0, 0, 0.0078))
        for k in range(26):
            x, y = r.uniform(-0.024, 0.024), r.uniform(-0.030, 0.098)
            if y < end - 0.012: m.box((x, y, 0.0096), (r.uniform(0.002, 0.005), r.uniform(0.002, 0.004), 0.0012), 'Paint', '#3f8a3a' if k % 3 else '#f8f0d8', rot=(0, 0, r.uniform(0, 180)), smooth=1)


def Kitchen():
    m = Model('Kitchen')
    for f in (FridgeDoor, MicroDoor, Turntable, Plate, Pizza, Wings, Cookie, Soda, Mac, Garlic): f(m)
    return m


# What it does to them. Each of these is made once and used as often as it takes: DenTreats.cs has where they go.

def Treats():
    m = Model('Treats')
    m.part = 'Slice'; t = Model('t'); Pizza(t)
    for (part, mat), b in t.bins.items():
        if part == 'Pizza0': m.bins[('Slice', mat)] = b
    m.part = 'Noodle'; noodle(m, (0, -0.006, 0), (0, 0, 15), 2.4)
    m.part = 'Bubble'; m.ball((0, 0, 0), 0.02, 'Gloss', '#b07ae6', seg=20); m.ball((-0.006, -0.0165, 0.008), (0.0045, 0.002, 0.0045), 'Glow', '#ffffff', seg=10, alpha=0.0)
    m.part = 'Puff'; m.blob([((0, 0, 0), (0.030, 0.030, 0.028)), ((0.024, 0.004, -0.004), (0.020, 0.020, 0.019)), ((-0.023, 0.006, -0.002), (0.021, 0.021, 0.020)), ((0.004, -0.014, 0.018), (0.021, 0.020, 0.018)), ((-0.006, 0.020, 0.012), (0.019, 0.018, 0.018))], 'Cloth', '#ffffff', voxel=0.005, smooth=4, faces=500, alpha=1.0)
    m.part = 'Flame'
    for r, h, col, y in ((0.030, 0.105, '#ff5a14', 0.0), (0.0195, 0.066, '#ffc23a', -0.0125)):  # the inner one looks out of the front, and the back
        m.lathe([(0, -0.010), (r * 0.62, -0.002), (r, 0.022), (r * 0.80, h * 0.50), (r * 0.34, h * 0.80), (0, h)], 'Glow', col, c=(0, y, 0.001), seg=14, wave=lambda a, t: 1 + 0.10 * math.cos(a * 3), alpha=0.0)
        if y: m.lathe([(0, -0.010), (r * 0.62, -0.002), (r, 0.022), (r * 0.80, h * 0.50), (r * 0.34, h * 0.80), (0, h)], 'Glow', col, c=(0, -y, 0.001), seg=14, alpha=0.0)
    m.part = 'Spark'; n = 4; q = [((0.030 if k % 2 == 0 else 0.0075) * math.sin(math.pi * k / n), (0.030 if k % 2 == 0 else 0.0075) * math.cos(math.pi * k / n)) for k in range(2 * n)][::-1]
    m.slab(q, 0.004, 'Glow', '#ffdf6a', m=turn(x=90) @ move(0, 0, -0.002), alpha=0.0)
    # The fortune: what it says is always true.
    m.part = 'Slip'; bm = bmesh.new(); w, h, k = 0.30, 0.066, 12; row = [[bm.verts.new(((i / k - 0.5) * w, -0.010 * math.sin(i / k * math.pi * 2), (j - 0.5) * h)) for i in range(k + 1)] for j in range(2)]
    for i in range(k): bm.faces.new((row[0][i], row[0][i + 1], row[1][i + 1], row[1][i]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.0012); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Paint', '#fbf7ea', smooth=60)
    for s in (0, 180):
        t = Model('t'); t.text('A WIN IS COMING', (0, 0, 0.007), 0.0265, 'Paint', '#b8352c', deep=0.0003, fine=2); t.text('4  8  15  16  23  42', (0, 0, -0.018), 0.0165, 'Paint', '#5a5a66', deep=0.0003, fine=2)
        for (_, mat), b in t.bins.items(): b['v'] = [(x, (-0.010 * math.sin((x * (1 if s == 0 else -1) / w + 0.5) * math.pi * 2)) * (1 if s == 0 else -1) + y - 0.0016, z) for x, y, z in b['v']]
        m.merge(t, turn(z=s), part='Slip')
    m.part = 'Fly'; m.ball((0, 0.004, 0), (0.0062, 0.0100, 0.0058), 'Gloss', '#1f2a24', seg=14); m.ball((0, -0.0075, 0.001), 0.0050, 'Gloss', '#1f2a24', seg=12)
    for s in (-1, 1): m.ball((s * 0.0032, -0.0105, 0.0024), 0.0027, 'Gloss', '#c0392f', seg=10)
    m.part = 'FlyWing'; m.ball((0.0110, 0.005, 0.0042), (0.0110, 0.0052, 0.0006), 'Gloss', '#dbe8ee', rot=(0, -8, 24), seg=14)
    return m


def only(model, *parts):
    for k in [k for k in model.bins if k[0] not in parts]: del model.bins[k]
    return model
