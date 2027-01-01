"""The hallway behind the near wall, and what's off it: the bathroom on the left, whose door is ajar, the bedroom on the right, and at the end the parents' door, which is shut.

Three kinds of parts, for DenRoom.cs. Near_*: only there for a camera in one of the rooms, like the rest of that wall. Hall_*: the carpet, which shows whenever somebody of ours is back
here. Bed_*: a stand-in for the bedroom, for the light alone. The real one is in bedroom.py, with the closet and its door: its walls can be moved, so its light can't be baked.
"""
import random
from base import *
import props

X0, X1, END, TOP = PLAN['hall']  # Floor.cs: from where to where, how far back, and how high the way in is
BX0, BX1, BZ0, BZ1, BTALL, WAY0, WAY1, WAYTOP = PLAN['bedroom']  # from where to where, how high, and its doorway
TX0, TX1, TZ0, TZ1, GAP0, GAP1, AJAR = PLAN['bath']  # the same for the bathroom, and how far its door is open
CZ0, CZ1, CTOP, CDEEP, KNOB = PLAN['closet']
HIGH, MID = 2.3, (X0 + X1) / 2
THICK = 0.10  # the wall that the closet's door is in
WOOD, SHUT, FIELD = '#efe7d2', '#dcd2ba', '#e8dfc8'  # sockets and the like, doors, and what's raised on those
BARE, CEILING = '#cdc6b6', '#e6dfce'
BULB, DOME, GLOBE = ((BX0 + BX1) / 2, 1.93, (BZ0 + BZ1) / 2), (MID, 2.20, (WAY0 + WAY1) / 2), (TX1 - 0.16, 1.86, TZ1 - 0.44)  # what lights the bedroom, the hallway and the bathroom
SWITCH_PLATE, SWITCH_FLIP = TIMBER, '#7d5030'  # every light switch in the house, and what you flip on it
AQUA, WHITEWARE, TILE, GROUT = '#7fb8b0', '#f3efe4', '#ece8dc', '#b9b4a6'
GOLD = '#d9a441'


# ---------------------------------------------------------------- walls. As wall() in room.py has it, each is seen from the front, from x = 0 on

def looks_right(x, z0, z1): return move(-x, -z1, 0) @ turn(z=-90) @ move(-(z1 - z0), 0, 0), z1 - z0  # towards +x; its 0 is at z0
def looks_left(x, z0, z1): return move(-x, -z1, 0) @ turn(z=90), z1 - z0                             # towards -x; its 0 is at z1
def looks_in(z, x0, x1): return move(-x1, -z, 0), x1 - x0                                            # towards the TV; its 0 is at x1
def looks_out(z, x0, x1): return move(-x0, -z, 0) @ turn(z=180), x1 - x0                             # away from it; its 0 is at x0


def plain(m, side, tall, col, hole=None, low=0.0, skirt=TIMBER):
    """Painted, with a board along the floor. hole: (from, to, how high), always from the floor up."""
    frame, length = side; keep, m.place = m.place, m.place @ frame; a, b, top = hole or (length, length, tall)
    for x0, x1, z0 in ((0, a, low), (a, b, top), (b, length, low)):
        if x1 - x0 < 1e-3 or tall - z0 < 1e-3: continue
        m.quad([(x0, 0, z0), (x1, 0, z0), (x1, 0, tall), (x0, 0, tall)], 'Plaster', col)
        if skirt and z0 == 0: m.box(((x0 + x1) / 2, -0.006, 0.05), (x1 - x0, 0.016, 0.10), 'Panel', skirt, bevel=0.004, seg=1)
    m.place = keep


def tiles(m, frame, wide, high, step, paint, gap=0.007, hole=None, mat='Gloss'):
    """Tiles and what's between them, all one sheet, so that the light on it has no seams. paint(i, j): the colour of one. It lies in x and z, seen from the front."""
    def cuts(size):
        n = max(1, round(size / step)); w = size / n; return [0.0] + [q for k in range(1, n) for q in (k * w - gap / 2, k * w + gap / 2)] + [size]
    xs, zs = cuts(wide), cuts(high)
    for h in (hole or ())[:2]: xs[min(range(len(xs)), key=lambda i: abs(xs[i] - h))] = h
    bm = bmesh.new(); g = [[bm.verts.new((x, 0, z)) for x in xs] for z in zs]; cols = []
    for j in range(len(zs) - 1):
        for i in range(len(xs) - 1):
            x, z = (xs[i] + xs[i + 1]) / 2, (zs[j] + zs[j + 1]) / 2
            if hole and hole[0] < x < hole[1] and z < hole[2]: continue
            bm.faces.new((g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i])); cols.append(GROUT if i % 2 or j % 2 else paint(i // 2, j // 2))
    keep, m.place = m.place, m.place @ frame; m.add(bm, mat, TILE, smooth=1); c = m.bins[(m.part, mat)]['c']; first = len(c) - 4 * len(cols); m.place = keep
    for k, col in enumerate(cols): c[first + 4 * k:first + 4 * k + 4] = [(*(rgb(col) if isinstance(col, str) else col), 0.0)] * 4


def frame_round(m, block, x, z0, z1, top, side):
    """Dark wood round a doorway in a wall along the hallway, on one face of it. side: 1 if that looks towards +x."""
    a, b = sorted((x - side * 0.004, x + side * 0.022)); c, d = sorted((x - side * 0.004, x + side * 0.025))
    for z in (z0 - 0.036, z1 + 0.036): block(m, a, b, 0, top + 0.072, z - 0.036, z + 0.036, 'Panel', TIMBER, bevel=0.007)
    block(m, c, d, top, top + 0.075, z0 - 0.076, z1 + 0.076, 'Panel', TIMBER, bevel=0.007)


def lining(m, block, x0, x1, z0, z1, top):
    """What's in between its two faces."""
    for z in (z0, z1): block(m, x0, x1, 0, top, z - 0.012, z + 0.012, 'Panel', TIMBER, bevel=0.003, seg=1)
    block(m, x0, x1, top - 0.012, top + 0.012, z0 - 0.012, z1 + 0.012, 'Panel', TIMBER, bevel=0.003, seg=1)


def Leaf(wide, high):
    """A door with four fields, on its hinge at the origin; it reaches to +x, its front looks along -y."""
    m = Model('Leaf'); d = 0.036; m.box((wide / 2, d / 2, high / 2 + 0.010), (wide, d, high - 0.010), 'Paint', SHUT, bevel=0.003)
    for y, s in ((0, -1), (d, 1)):
        for a, b in ((0.16, 0.84), (0.98, high - 0.14)):
            for x in (0.095 + (wide - 0.26) / 4, wide - 0.095 - (wide - 0.26) / 4): m.box((x, y + s * 0.003, (a + b) / 2), ((wide - 0.26) / 2, 0.010, b - a), 'Paint', FIELD, bevel=0.005)
        m.lathe([(0.026, 0), (0.026, 0.005), (0.010, 0.010), (0.010, 0.028), (0.024, 0.036), (0.027, 0.048), (0.018, 0.060), (0, 0.062)], 'Steel', BRASS, c=(wide - 0.065, y, 0.94), rot=(90 if s < 0 else -90, 0, 0), seg=20)
    for z in (0.22, high - 0.22): m.cyl((0, 0, z), 0.008, 0.085, 'Steel', BRASS, seg=10)
    return m


# ---------------------------------------------------------------- the hallway

def Hallway(m, wall, block):
    m.part = 'Near'; deep = -DEEP - END
    wall(m, looks_right(X0, END, -DEEP)[0], deep, [(WAY0 - END, WAY1 - END, 0, WAYTOP)], tall=HIGH); wall(m, looks_left(X1, END, -DEEP)[0], deep, [(-DEEP - GAP1, -DEEP - GAP0, 0, WAYTOP)], tall=HIGH); wall(m, looks_in(END, X0, X1)[0], X1 - X0, [], tall=HIGH)
    m.quad([spot(X0, -DEEP, HIGH), spot(X0, END, HIGH), spot(X1, END, HIGH), spot(X1, -DEEP, HIGH)][::-1], 'Plaster', CEILING)
    block(m, X0, X1, TOP + 0.05, HIGH, -DEEP - 0.036, -DEEP - 0.012, 'Plaster', CEILING)  # over the way in, for whoever comes out
    lining(m, block, X1, TX0, GAP0, GAP1, WAYTOP); frame_round(m, block, X0, WAY0, WAY1, WAYTOP, 1); frame_round(m, block, X1, GAP0, GAP1, WAYTOP, -1)
    # The parents' door.
    block(m, MID - 0.43, MID + 0.43, 0, 2.04, END - 0.01, END + 0.030, 'Panel', TIMBER, bevel=0.008); m.merge(Leaf(0.72, 1.96), move(-MID - 0.36, -END - 0.040, 0), part='Near')
    # A round lamp under the ceiling.
    x, y, z = DOME; c = spot(x, z, 0); m.lathe([(0.150, 0), (0.150, 0.016), (0.135, 0.022), (0, 0.022)], 'Steel', BRASS, c=c + Vector((0, 0, HIGH - 0.022)), seg=36)
    m.lathe([(0, -0.075), (0.045, -0.071), (0.088, -0.056), (0.118, -0.030), (0.128, 0)], 'Glow', '#ffe0ae', c=c + Vector((0, 0, HIGH - 0.021)), seg=36, caps=False, alpha=0.25); m.cyl(c + Vector((0, 0, HIGH - 0.102)), 0.008, 0.016, 'Steel', BRASS, seg=12)
    x, z, y = PLAN['switches']['Hall']; plate(m, looks_right(X0, END, -DEEP)[0], z - END, y, 'switch')
    m.part = 'Hall'
    m.quad([spot(X0, -DEEP, 0), spot(X0, END, 0), spot(X1, END, 0), spot(X1, -DEEP, 0)], 'Carpet', NEUTRAL, cuts=2); m.quad([spot(BX1, WAY1, 0), spot(BX1, WAY0, 0), spot(X0, WAY0, 0), spot(X0, WAY1, 0)], 'Carpet', NEUTRAL)
    Runner(m)
    m.part = 'Body'


# The family, on the right wall: (name, z, height, wide, high, who).
PHOTOS = ('Photo1', -2.98, 1.55, 0.26, 0.33, (('#e0a93a', '#8a5a34', '#f0c49a'),)), ('Photo2', -3.42, 1.50, 0.40, 0.30, (('#a8432f', '#2b2320', '#e8b48a'), ('#2f5d8a', '#c98f2c', '#f0c49a'))), ('Photo3', -3.86, 1.57, 0.26, 0.33, (('#3b7d4f', '#5a3a26', '#d99a6c'),))


def Photo(w, h, who):
    """Somebody's portrait in a frame, cut out of paper. who: (shirt, hair, skin) for each."""
    m = Model('Photo')
    m.box((0, 0, 0), (w + 0.05, 0.022, h + 0.05), 'Panel', '#5a3a26', bevel=0.006); m.box((0, -0.0095, 0), (w + 0.008, 0.006, h + 0.008), 'Paint', '#f2ecdc', bevel=0.002, seg=1); m.box((0, -0.0130, 0), (w - 0.040, 0.0025, h - 0.040), 'Paint', '#9fb9c4', smooth=1)
    low = -h / 2 + 0.020; n = len(who)
    for k, (shirt, hair, skin) in enumerate(who):
        x = (k - (n - 1) / 2) * 0.150; up = 0.012 * (k % 2); disc = lambda r, z, col, y, flat=1.0, from_=0, to=360: m.slab([(x + r * math.cos(math.radians(a)), z + r * flat * math.sin(math.radians(a))) for a in range(from_, to, 15)], 0.0012, 'Paint', col, m=move(0, y, 0) @ turn(x=90))
        disc(0.080, low, shirt, -0.0143, 1.25, 0, 195); m.box((x, -0.0160, low + 0.108 + up), (0.030, 0.0012, 0.040), 'Paint', shade(skin, 0.88), smooth=1); disc(0.050, low + 0.166 + up, hair, -0.0156, 1.10); disc(0.042, low + 0.153 + up, skin, -0.0170, 1.12)
    return m


def Runner(m):
    """A long narrow rug, down the middle."""
    z0, z1, w = END + 0.62, -DEEP - 0.62, 0.60; r = random.Random(7)
    m.box(spot(MID, (z0 + z1) / 2, 0.004), (w, z1 - z0, 0.008), 'Cloth', '#7a2f2a', smooth=1)
    for a, b, col in ((0.028, 0.044, GOLD), (0.066, 0.074, '#e8dfc8')):  # borders
        for s in (-1, 1): m.box(spot(MID + s * (w / 2 - (a + b) / 2), (z0 + z1) / 2, 0.0084), (b - a, z1 - z0 - 2 * a, 0.0012), 'Cloth', col, smooth=1); m.box(spot(MID, (z0 + a if s < 0 else z1 - a) + (b - a) / 2 * -s, 0.0084), (w - 2 * a, b - a, 0.0012), 'Cloth', col, smooth=1)
    n = round((z1 - z0 - 0.44) / 0.33) + 1
    for k in range(n):
        z = z0 + 0.22 + (z1 - z0 - 0.44) * k / (n - 1); at_ = Matrix.Translation(spot(MID, z, 0.0080))
        for q, col, up in ((0.128, '#24324f', 0.0008), (0.088, GOLD, 0.0014), (0.050, '#7a2f2a', 0.0020)): m.slab([(0, -q * 1.15), (q, 0), (0, q * 1.15), (-q, 0)], up, 'Cloth', col, m=at_, smooth=1)
    for z, s in ((z0, 1), (z1, -1)):
        for i in range(40): m.box(spot(MID + (i - 19.5) * w / 40, z - s * 0.022, 0.003), (0.007, 0.046, 0.004), 'Cloth', '#e8dfc8', rot=(0, 0, r.uniform(-14, 14)), smooth=1)


# ---------------------------------------------------------------- the bedroom, and the closet in it

def panelled(m, side, hole=None, high=0.86):
    """What makes a plain wall look like somebody's house: grooved boards up to a rail, a tall skirting board, and a moulding under the ceiling."""
    frame, length = side; keep, m.place = m.place, m.place @ frame; spans = [(0, hole[0] - 0.074), (hole[1] + 0.074, length)] if hole else [(0, length)]
    def run(x0, x1, profile, mat, col):  # a profile (how far out, how high) along the wall
        bm = bmesh.new(); ends = [[bm.verts.new((x, -d, z)) for d, z in profile] for x in (x0, x1)]
        for a, b in zip(range(len(profile) - 1), range(1, len(profile))): bm.faces.new((ends[0][a], ends[1][a], ends[1][b], ends[0][b]))
        m.add(bm, mat, col, smooth=1)
    for x0, x1 in spans:
        if x1 - x0 < 0.03: continue
        n = max(1, round((x1 - x0) / 0.088)); w = (x1 - x0) / n; bm = bmesh.new(); xs = []
        for k in range(n): xs += [(x0 + k * w, 0.004), (x0 + k * w + 0.005, 0.010), (x0 + (k + 1) * w - 0.012, 0.010), (x0 + (k + 1) * w - 0.009, 0.013), (x0 + (k + 1) * w - 0.005, 0.010)]  # each with a bead along its edge
        xs.append((x1, 0.004)); low, top = [[bm.verts.new((x, -d, z)) for x, d in xs] for z in (0.10, high)]
        for k in range(len(xs) - 1): bm.faces.new((low[k], low[k + 1], top[k + 1], top[k]))
        m.add(bm, 'Paint', FIELD, smooth=1)
        run(x0, x1, [(0.022, 0), (0.022, 0.105), (0.017, 0.118), (0.017, 0.124), (0.010, 0.136)], 'Panel', TIMBER)
        run(x0, x1, [(0.010, high - 0.030), (0.018, high - 0.024), (0.018, high - 0.006), (0.030, high), (0.034, high + 0.007), (0.030, high + 0.014), (0.0, high + 0.016)], 'Panel', TIMBER)
        for x in (x0, x1): m.box((x + (0.004 if x == x0 else -0.004), -0.008, (high + 0.10) / 2), (0.008, 0.016, high - 0.10), 'Panel', TIMBER, smooth=1)
    run(0, length, [(0.0, BTALL - 0.092), (0.010, BTALL - 0.088), (0.012, BTALL - 0.070), (0.026, BTALL - 0.052), (0.046, BTALL - 0.030), (0.052, BTALL - 0.018), (0.066, BTALL - 0.014), (0.066, BTALL)], 'Panel', TIMBER)
    m.place = keep


def plate(m, frame, x, z, kind):
    """A socket for two plugs, or a light switch, on the wall."""
    keep, m.place = m.place, m.place @ frame @ move(x, -0.0005, z); m.box((0, -0.003, 0), (0.072, 0.006, 0.116), 'Plastic', WHITEWARE if kind == 'socket' else SWITCH_PLATE, bevel=0.0025)
    for s in (-1, 1): m.cyl((0, -0.0065, s * (0.0 if kind == 'socket' else 0.044)), 0.0032, 0.002, 'Steel', '#c4c8cb' if kind == 'socket' else BRASS, rot=(90, 0, 0), seg=10)
    if kind == 'socket':
        for s in (-1, 1):
            m.box((0, -0.0068, s * 0.0265), (0.034, 0.003, 0.030), 'Plastic', WOOD, bevel=0.001, seg=1)
            for q in (-0.0065, 0.0065): m.box((q, -0.0085, s * 0.0265 + 0.004), (0.0022, 0.001, 0.009), 'Plastic', INK)
            m.cyl((0, -0.0085, s * 0.0265 - 0.007), 0.0024, 0.001, 'Plastic', INK, rot=(90, 0, 0), seg=8)
    else: m.box((0, -0.010, 0.004), (0.010, 0.016, 0.022), 'Plastic', SWITCH_FLIP, bevel=0.002, rot=(24, 0, 0))
    m.place = keep


def vent(m, frame, x, z, w=0.32, h=0.15):
    """Warm air comes out of it."""
    keep, m.place = m.place, m.place @ frame @ move(x, 0, z); m.box((0, -0.004, 0), (w - 0.02, 0.004, h - 0.02), 'Paint', INK)
    for s in (-1, 1): m.box((0, -0.009, s * (h / 2 - 0.010)), (w, 0.014, 0.020), 'Paint', WOOD, bevel=0.003); m.box((s * (w / 2 - 0.010), -0.009, 0), (0.020, 0.014, h), 'Paint', WOOD, bevel=0.003); m.cyl((s * (w / 2 - 0.010), -0.0165, 0), 0.004, 0.002, 'Steel', '#c4c8cb', rot=(90, 0, 0), seg=10)
    for k in range(7): m.box((0, -0.009, (k - 3) * (h - 0.045) / 7), (w - 0.03, 0.002, 0.016), 'Paint', WOOD, rot=(-38, 0, 0), smooth=1)
    m.place = keep



def Bedroom(m, block):
    """Only what the light needs to come out of its door as it should. Its walls move and whoever lives there furnishes it, so the game builds it itself: see bedroom.py. DenRoom.cs never shows this part."""
    m.part = 'Bed'
    plain(m, looks_out(BZ1, BX0, BX1), BTALL, BARE); plain(m, looks_right(BX0, BZ0, BZ1), BTALL, BARE); plain(m, looks_left(BX1, BZ0, BZ1), BTALL, BARE, (BZ1 - WAY1, BZ1 - WAY0, WAYTOP)); plain(m, looks_in(BZ0, BX0, BX1), BTALL, BARE)
    m.quad([spot(BX0, BZ1, BTALL), spot(BX0, BZ0, BTALL), spot(BX1, BZ0, BTALL), spot(BX1, BZ1, BTALL)][::-1], 'Plaster', CEILING)
    m.quad([spot(BX0, BZ1, 0), spot(BX0, BZ0, 0), spot(BX1, BZ0, 0), spot(BX1, BZ1, 0)], 'Carpet', NEUTRAL, cuts=2)
    m.part = 'Body'


def Closet(m, block):
    """What's behind the closet's door: everything there is to wear."""
    x1, x0, z0, z1, tall = BX0 - THICK, BX0 - THICK - CDEEP, CZ0 - 0.20, CZ1 + 0.12, 2.16; pale = '#d8d0bf'
    plain(m, looks_right(x0, z0, z1), tall, pale); plain(m, looks_in(z0, x0, x1), tall, pale); plain(m, looks_out(z1, x0, x1), tall, pale)
    m.quad([spot(x0, z1, tall), spot(x0, z0, tall), spot(x1, z0, tall), spot(x1, z1, tall)][::-1], 'Plaster', pale); m.quad([spot(x0, z1, 0), spot(x0, z0, 0), spot(BX0, z0, 0), spot(BX0, z1, 0)], 'Carpet', NEUTRAL)
    for z in (CZ0, CZ1): block(m, x1, BX0, 0, CTOP, z - 0.012, z + 0.012, 'Panel', TIMBER, bevel=0.003, seg=1)
    block(m, x1, BX0, CTOP - 0.012, CTOP + 0.012, CZ0 - 0.012, CZ1 + 0.012, 'Panel', TIMBER, bevel=0.003, seg=1); frame_round(m, block, BX0, CZ0, CZ1, CTOP, 1)
    # A shelf over a rail.
    up, rail, x = 1.72, 1.62, x0 + 0.29; block(m, x0, x0 + 0.40, up, up + 0.020, z0, z1, 'Paint', WOOD, bevel=0.003)
    for z in (z0 + 0.004, z1 - 0.004): block(m, x0, x0 + 0.40, up - 0.06, up, z - 0.010, z + 0.010, 'Paint', WOOD, bevel=0.003, seg=1)
    m.tube([spot(x, z0, rail), spot(x, z1, rail)], 0.013, 'Steel', '#c4c8cb', seg=14)
    # From the far end, where the light gets to first.
    rack = [('shirt', '#c0392f'), ('shirt', '#2f5d8a'), ('coat', '#24324f'), ('shirt', '#e8b02a'), ('plaid', '#808080'), ('shirt', '#3b7d4f'), ('coat', '#6b4326'), ('shirt', '#e9e4d6'), ('shirt', '#6a3fa0'), ('plaid', '#808080'), ('shirt', '#1f8a86')]; r = random.Random(12)
    for k, (kind, col) in enumerate(rack): Hung(m, spot(x, z1 - 0.10 - 0.088 * k + r.uniform(-0.010, 0.010), rail), kind, col, r)
    # Up there: jumpers, a shoe box, and a cap.
    for k, col in enumerate(('#7a2f2a', '#e0a93a', '#2f5d8a')): props.folded(m, tuple(spot(x0 + 0.20, z1 - 0.24, up + 0.020 + 0.040 * (k + 1))), 0.30, 0.25, col, layers=3, rot=90 + 2 * k, seed=60 + k)
    for k, (col, lid) in enumerate((('#c43d2e', '#f2eee4'), ('#2c6aa6', '#e8b02a'))):
        q = spot(x0 + 0.19 + 0.01 * k, z1 - 0.62, up + 0.020 + 0.118 * k); m.box(q + Vector((0, 0, 0.045)), (0.20, 0.32, 0.090), 'Paint', col, bevel=0.002, seg=1, rot=(0, 0, 3 - 7 * k)); m.box(q + Vector((0, 0, 0.100)), (0.208, 0.328, 0.026), 'Paint', lid, bevel=0.003, seg=1, rot=(0, 0, 3 - 7 * k))
    keep, m.place = m.place, m.place @ Matrix.Translation(spot(x0 + 0.21, z0 + 0.13, up + 0.020)) @ turn(z=-62)
    m.lathe([(0.088, 0), (0.089, 0.02), (0.08, 0.06), (0.055, 0.088), (0.02, 0.1), (0, 0.101)], 'Cloth', '#2f5d8a', seg=24); m.ball((0, 0, 0.101), 0.007, 'Cloth', '#e0a93a', seg=10)
    m.slab([(0.075 * math.cos(math.radians(a)) * 1.02, -0.045 - 0.115 * math.sin(math.radians(a))) for a in range(180, -1, -15)], 0.006, 'Cloth', '#e0a93a', m=move(0, 0, 0.004)); m.place = keep
    props.Sneakers(m, spot(x0 + 0.34, z1 - 0.28), 96, '#c0392f', '#f2eee4'); props.Sneakers(m, spot(x0 + 0.33, z1 - 0.66), 84, '#2b2b33', '#e0a93a')


def Hung(m, c, kind, col, r):
    """Something on a hanger, its side to whoever looks in. c: on the rail."""
    keep, m.place = m.place, m.place @ Matrix.Translation(c) @ turn(z=r.uniform(-9, 9)); y = -0.052; mat = 'Plaid' if kind == 'plaid' else 'Cloth'; long, deep = (0.80, 0.066) if kind == 'coat' else (0.56 + r.uniform(-0.03, 0.03), 0.050)
    m.tube([(0.004, 0, y - 0.004), (0, 0, y + 0.034), (-0.016, 0, 0.004), (0, 0, 0.0165), (0.016, 0, 0.004), (0.012, 0, -0.006)], 0.0022, 'Steel', '#c4c8cb', seg=6, smooth_path=4)
    m.tube([(-0.195, 0, y - 0.066), (-0.07, 0, y - 0.016), (0, 0, y - 0.004), (0.07, 0, y - 0.016), (0.195, 0, y - 0.066)], 0.008, 'Panel', PINE, seg=8, smooth_path=3)
    n, tall = 10, 14; bm = bmesh.new(); a = r.uniform(0, 6)  # one closed bag, thickest at the shoulders, and in folds further down
    def out(t): return 0.052 + (0.206 - 0.052) * min(1, t / 0.16) ** 0.62 - 0.030 * max(0, t - 0.16) if kind != 'coat' else 0.052 + 0.162 * min(1, t / 0.13) ** 0.62 + 0.012 * t
    rows = []
    for j in range(tall + 1):
        t = j / tall; h = y - 0.010 - long * t; w = out(t); ring = []
        for i in range(2 * n):
            u = math.cos(math.pi * i / n); v = math.sin(math.pi * i / n); thick = deep / 2 * (0.62 + 0.38 * min(1, t * 5)); s = 1 if v >= 0 else -1
            x = u * w; fold = 0.0075 * t * math.sin(x * 46 + a + s) + 0.004 * t * math.sin(x * 97 + a * 2)
            ring.append(bm.verts.new((x, s * abs(v) ** 0.5 * thick + fold, h + 0.006 * t * math.sin(x * 31 + a) - 0.050 * (abs(u) ** 1.6) * (1 - t) * (t > 0))))
        rows.append(ring)
    for p, q in zip(rows, rows[1:]):
        for i in range(2 * n): bm.faces.new((p[i], p[(i + 1) % (2 * n)], q[(i + 1) % (2 * n)], q[i]))
    bm.faces.new(rows[0]); bm.faces.new(rows[-1][::-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, mat, col, smooth=70)
    for s in (-1, 1):  # sleeves
        top = Vector((s * 0.190, 0, y - 0.076)); end = 0.50 if kind != 'shirt' else 0.21
        m.tube([top, top + Vector((s * 0.022, 0.004, -end * 0.45)), top + Vector((s * 0.012, -0.004, -end))], [deep * 0.62, deep * 0.60, deep * 0.52], mat, col if mat == 'Plaid' else shade(col, 0.95), seg=10, flat=0.72, smooth_path=3, smooth=80)
        if kind == 'coat': m.tube([top + Vector((s * 0.012, -0.004, -end + 0.030)), top + Vector((s * 0.012, -0.004, -end - 0.004))], deep * 0.56, 'Cloth', '#c9c0aa', seg=10, flat=0.76)
    m.place = keep


def ClosetDoor():
    """On its hinge at the origin, from the floor up. Shut, it reaches away from the TV (+y here), and its front looks into the room (-x). Two fields of slats, to let some air at the clothes."""
    m = Model('Closet'); m.part = 'Leaf'; W, H, D = CZ1 - CZ0 - 0.016, CTOP - 0.024, 0.032; side, col = 0.075, SHUT; keep, m.place = m.place, turn(z=90)  # from here on it reaches to +x, and its front looks along +y
    fields = ((0.17, 0.93), (1.05, H - 0.10))
    for x in (side / 2, W - side / 2): m.box((x, 0, H / 2 + 0.010), (side, D, H), 'Paint', col, bevel=0.004)
    for a, b in ((0.0, 0.17), (0.93, 1.05), (H - 0.10, H)): m.box((W / 2, 0, (a + b) / 2 + 0.010), (W - 2 * side + 0.004, D - 0.004, b - a), 'Paint', col, bevel=0.003)
    for a, b in fields:
        n = round((b - a) / 0.044)
        for k in range(n): m.box((W / 2, 0, a + 0.010 + (k + 0.5) * (b - a) / n), (W - 2 * side + 0.010, 0.0065, 0.052), 'Paint', FIELD, rot=(38, 0, 0), smooth=1)
    for s in (-1, 1): m.lathe([(0.021, 0), (0.021, 0.004), (0.008, 0.008), (0.008, 0.020), (0.019, 0.028), (0.021, 0.038), (0.014, 0.047), (0, 0.048)], 'Steel', BRASS, c=(W - 0.082 + 0.045, s * D / 2, KNOB), rot=(-90 * s, 0, 0), seg=20)
    for z in (0.22, H - 0.22): m.cyl((0, D / 2, z), 0.007, 0.080, 'Steel', BRASS, seg=10)
    # On its inside: a hook, with a scarf on it.
    m.lathe([(0.013, 0), (0.013, 0.004), (0, 0.005)], 'Steel', BRASS, c=(W / 2, -D / 2 + 0.002, 1.62), rot=(90, 0, 0), seg=14); m.tube([(W / 2, -D / 2, 1.62), (W / 2, -D / 2 - 0.030, 1.612), (W / 2, -D / 2 - 0.040, 1.632)], 0.0042, 'Steel', BRASS, seg=8, smooth_path=4)
    for s, low in ((-1, 0.95), (1, 1.06)):
        way = [(W / 2, -D / 2 - 0.028, 1.632), (W / 2 + s * 0.018, -D / 2 - 0.030, 1.58), (W / 2 + s * 0.034, -D / 2 - 0.020, 1.40), (W / 2 + s * 0.040, -D / 2 - 0.018, low)]
        m.tube(way, [0.018, 0.030, 0.036, 0.038], 'Cloth', '#a8432f', seg=12, flat=0.34, smooth_path=5, smooth=80)
        for k in range(3): m.tube([(W / 2 + s * 0.040, -D / 2 - 0.018, low + 0.040 + 0.055 * k), (W / 2 + s * 0.040, -D / 2 - 0.018, low + 0.062 + 0.055 * k)], 0.0395, 'Cloth', '#e8dfc8', seg=12, flat=0.36)
    m.place = keep; return m


# ---------------------------------------------------------------- the bathroom: you only ever see into it, past the door

def Bathroom(m, block):
    m.part = 'Near'; r = random.Random(3); up = 1.24; seams = lambda i, j: shade(TILE, 0.95 + 0.07 * r.random()); hole = (GAP0 - TZ0, GAP1 - TZ0, WAYTOP); wet = 1.95
    for side, gap, high in ((looks_right(TX0, TZ0, TZ1), hole, up), (looks_left(TX1, TZ0, TZ1), None, up), (looks_in(TZ0, TX0, TX1), None, wet), (looks_out(TZ1, TX0, TX1), None, up)):
        frame, length = side; tiles(m, frame, length, high, 0.155, seams, hole=gap); plain(m, side, HIGH, AQUA, gap, low=high, skirt=None)
        keep, m.place = m.place, m.place @ frame
        for a, b in ((0, gap[0]), (gap[1], length)) if gap else ((0, length),): m.box(((a + b) / 2, -0.004, high), (b - a, 0.014, 0.030), 'Gloss', '#2f7f78', bevel=0.004, seg=1)
        m.place = keep
    floor = move(-TX1, -TZ1, 0) @ turn(x=-90); tiles(m, floor, TX1 - TX0, TZ1 - TZ0, 0.19, lambda i, j: '#2f7f78' if (i + j) % 2 else '#efe9da')
    m.quad([spot(TX0, TZ1, HIGH), spot(TX0, TZ0, HIGH), spot(TX1, TZ0, HIGH), spot(TX1, TZ1, HIGH)][::-1], 'Plaster', CEILING); frame_round(m, block, TX0, GAP0, GAP1, WAYTOP, 1)
    m.quad([spot(X1, GAP1, 0.001), spot(X1, GAP0, 0.001), spot(TX0, GAP0, 0.001), spot(TX0, GAP1, 0.001)], 'Panel', '#7c4f2e')
    m.merge(Leaf(GAP1 - GAP0 - 0.02, WAYTOP - 0.02), Matrix.Translation(spot(TX0 + 0.024, GAP1 - 0.012)) @ turn(z=90 + AJAR), part='NearDoor')  # a part of its own: see DenEgg.cs
    Tub(m, block); Toilet(m); Sink(m, block)
    # A mat to step out onto, and a towel over the edge of the tub.
    m.box(spot(0.30, TZ0 + 0.98, 0.010), (0.66, 0.42, 0.020), 'Cloth', '#e8b02a', bevel=0.009, seg=2, rot=(0, 0, 4)); m.box(spot(0.30, TZ0 + 0.98, 0.021), (0.54, 0.30, 0.004), 'Cloth', '#f2eee4', bevel=0.002, seg=1, rot=(0, 0, 4))
    m.part = 'Body'


def Tub(m, block):
    x0, x1, z0, z1, high = TX0 + 0.10, TX1, TZ0, TZ0 + 0.74, 0.52; mid = spot((x0 + x1) / 2, (z0 + z1) / 2); w, d = x1 - x0, z1 - z0
    ring = lambda inset, z, r, extra=0.0: [mid + Vector((x, y, z)) for x, y in props.rounded(w - 2 * inset - extra, d - 2 * inset, r)]
    props.loft(m, [ring(0.0, 0.0, 0.02), ring(0.0, high - 0.05, 0.02), ring(-0.012, high - 0.040, 0.03), ring(-0.012, high - 0.012, 0.03), ring(0.0, high, 0.03), ring(0.055, high, 0.12), ring(0.068, high - 0.012, 0.13), ring(0.080, high - 0.10, 0.14), ring(0.105, 0.20, 0.16, 0.06), ring(0.15, 0.13, 0.15, 0.10), ring(0.24, 0.115, 0.10, 0.12)], 'Gloss', WHITEWARE, caps=(False, True))
    # The tap at its end, the shower over it, and what hides whoever is under that.
    q = spot(x1, (z0 + z1) / 2); steel = '#d5d9dc'; m.tube([q + Vector((0.0, 0, 0.70)), q + Vector((0.11, 0, 0.71)), q + Vector((0.135, 0, 0.67))], [0.016, 0.017, 0.015], 'Steel', steel, seg=14, smooth_path=4)
    for s, c in ((-1, '#2a6fb0'), (1, '#c0392f')): p = q + Vector((0.012, s * 0.10, 0.78)); m.cyl(p, 0.030, 0.012, 'Steel', steel, rot=(0, 90, 0), seg=18); m.cyl(p + Vector((0.030, 0, 0)), 0.021, 0.034, 'Gloss', c, rot=(0, 90, 0), seg=8, bevel=0.004)
    m.tube([q + Vector((0, 0, 1.78)), q + Vector((0.10, 0, 1.83)), q + Vector((0.18, 0, 1.79))], 0.009, 'Steel', steel, seg=10, smooth_path=4); m.lathe([(0.014, 0.03), (0.016, 0.02), (0.052, 0), (0, -0.002)], 'Steel', steel, c=q + Vector((0.186, 0, 1.765)), rot=(0, 18, 0), seg=20)
    rod, low, z = 1.90, 0.18, z1 + 0.030; m.tube([spot(TX0, z, rod), spot(TX1, z, rod)], 0.011, 'Steel', steel, seg=12)
    a, b, n, folds = x1 - 0.03, x1 - 0.70, 96, 8; bm = bmesh.new(); rows = []
    for t in (0, 0.10, 0.35, 0.7, 1): rows.append([bm.verts.new(spot(a + (b - a) * i / n * (0.94 + 0.06 * t), z + (0.020 + 0.012 * t) * math.cos(i / n * folds * 2 * math.pi) + 0.004 * math.sin(i * 0.31 + 5 * t), rod - 0.030 + (low - rod) * t)) for i in range(n + 1)])
    for p, q_ in zip(rows, rows[1:]):
        for i in range(n): bm.faces.new((p[i], p[i + 1], q_[i + 1], q_[i]))
    bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.002); since = props.count(m, 'Cloth'); m.add(bm, 'Cloth', '#e58f7b', smooth=80)
    props.repaint(m, 'Cloth', since, lambda p, mid, c: rgb('#f2eee4') if int((mid.x + 10) / 0.055) % 3 == 0 else c)
    for i in range(folds + 1): m.ring(spot(a + (b - a) * 0.94 * i / folds, z, rod - 0.006), 0.017, 0.0022, 'Steel', steel, rot=(0, 90, 0), seg=14, sides=5)
    # A duck, a bottle, and a towel over the side.
    p = spot(x0 + 0.42, z1 - 0.030, high); yellow = '#f0c02a'; m.ball(p + Vector((0, 0, 0.030)), (0.042, 0.032, 0.029), 'Gloss', yellow, seg=20); m.ball(p + Vector((0.022, 0, 0.070)), 0.024, 'Gloss', yellow, seg=18); m.ball(p + Vector((0.046, 0, 0.066)), (0.012, 0.012, 0.005), 'Gloss', '#e8762a', seg=12); m.ball(p + Vector((-0.038, 0, 0.042)), (0.016, 0.012, 0.010), 'Gloss', yellow, seg=12, rot=(0, 35, 0))
    for s in (-1, 1): m.ball(p + Vector((0.036, s * 0.014, 0.078)), 0.0035, 'Gloss', INK, seg=8)
    p = spot(x0 + 0.035, z0 + 0.10, high); m.lathe([(0.026, 0), (0.028, 0.008), (0.028, 0.120), (0.012, 0.142), (0.010, 0.165), (0, 0.166)], 'Gloss', '#6a3fa0', c=p, seg=20); m.box(spot(x0 + 0.034, z0 + 0.24, high + 0.014), (0.045, 0.075, 0.026), 'Paint', '#f2c6c0', bevel=0.010)
    keep, m.place = m.place, m.place @ Matrix.Translation(spot(x0 + 0.72, z1 - 0.030, 0)); props.draped(m, 0, [(0.050, high - 0.10), (0.036, high - 0.010), (0.022, high + 0.008), (-0.010, high + 0.010), (-0.040, high + 0.004), (-0.048, high - 0.04), (-0.040, high - 0.14), (-0.038, 0.17)], lambda t: 0.34, '#2f5d8a', lambda t, u: rgb('#f2eee4') if t > 0.88 and t < 0.94 else None, seed=3); m.place = keep


def Toilet(m):
    """Against the back wall, facing the door."""
    keep, m.place = m.place, m.place @ standing(TX1, TZ1 - 0.94, 0, 270); c = WHITEWARE  # from here on its back is at y = 0, and it looks along -y
    m.box((0, -0.095, 0.60), (0.40, 0.17, 0.36), 'Gloss', c, bevel=0.022, seg=3); m.box((0, -0.095, 0.795), (0.42, 0.19, 0.034), 'Gloss', c, bevel=0.012, seg=3)
    m.cyl((-0.15, -0.185, 0.70), 0.012, 0.014, 'Steel', '#d5d9dc', rot=(90, 0, 0), seg=14); m.box((-0.125, -0.196, 0.698), (0.070, 0.010, 0.014), 'Steel', '#d5d9dc', bevel=0.004)
    egg = lambda s, y, z: [(0.185 * s * math.cos(a), y + (0.245 if a > math.pi else 0.165) * s * math.sin(a), z) for a in (2 * math.pi * k / 32 for k in range(32))]
    props.loft(m, [egg(0.62, -0.33, 0.0), egg(0.60, -0.33, 0.02), egg(0.50, -0.33, 0.14), egg(0.62, -0.35, 0.24), egg(0.92, -0.385, 0.34), egg(1.0, -0.39, 0.385), egg(0.98, -0.39, 0.395)], 'Gloss', c, caps=(False, True)); m.box((0, -0.17, 0.22), (0.22, 0.20, 0.36), 'Gloss', c, bevel=0.03, seg=3)
    props.loft(m, [egg(1.02, -0.39, 0.396), egg(1.04, -0.39, 0.402), egg(1.04, -0.39, 0.426), egg(1.01, -0.39, 0.434)], 'Paint', '#e9d9b0', caps=(False, True))  # the lid, down
    m.lathe([(0.052, 0), (0.054, 0.002), (0.054, 0.100), (0.020, 0.100)], 'Cloth', '#f6f3ea', c=(0, -0.095, 0.813), seg=26); m.place = keep


def Sink(m, block):
    keep, m.place = m.place, m.place @ standing(TX1, GLOBE[2], 0, 270); c = WHITEWARE
    m.lathe([(0.105, 0), (0.095, 0.03), (0.065, 0.12), (0.060, 0.45), (0.085, 0.68)], 'Gloss', c, c=(0, -0.17, 0), seg=28)
    ring = lambda w, d, z, r, y=-0.205: [(x, y + q, z) for x, q in props.rounded(w, d, r)]
    props.loft(m, [ring(0.22, 0.20, 0.64, 0.08, -0.18), ring(0.40, 0.34, 0.72, 0.10), ring(0.50, 0.41, 0.79, 0.08), ring(0.50, 0.41, 0.815, 0.08), ring(0.485, 0.395, 0.822, 0.075), ring(0.38, 0.27, 0.820, 0.10, -0.225), ring(0.35, 0.24, 0.79, 0.10, -0.225), ring(0.24, 0.16, 0.73, 0.07, -0.225), ring(0.06, 0.05, 0.715, 0.02, -0.225)], 'Gloss', c, caps=(False, True))
    m.tube([(0, -0.050, 0.82), (0, -0.050, 0.90), (0, -0.090, 0.925), (0, -0.135, 0.905)], 0.011, 'Steel', '#d5d9dc', seg=12, smooth_path=4)
    for s, col in ((-1, '#c0392f'), (1, '#2a6fb0')): m.cyl((s * 0.10, -0.050, 0.835), 0.016, 0.030, 'Steel', '#d5d9dc', seg=14); m.cyl((s * 0.10, -0.050, 0.858), 0.019, 0.016, 'Gloss', col, seg=8, bevel=0.003)
    m.lathe([(0.026, 0), (0.030, 0.085), (0.027, 0.085), (0.023, 0.006), (0, 0.006)], 'Gloss', '#e8b02a', c=(-0.195, -0.075, 0.822), seg=20)
    for x, a, col in ((-0.205, -9, '#c0392f'), (-0.188, 8, '#2f7f78')): m.box((x, -0.075, 0.91), (0.007, 0.007, 0.165), 'Plastic', col, rot=(4, a, 0), smooth=1); m.box((x + 0.082 * math.sin(math.radians(a)), -0.088, 0.985), (0.009, 0.014, 0.024), 'Plastic', WHITE, rot=(4, a, 0), smooth=1)
    m.box((0, -0.010, 1.40), (0.48, 0.022, 0.62), 'Paint', WHITEWARE, bevel=0.006); m.box((0, -0.0225, 1.40), (0.42, 0.004, 0.56), 'Mirror', '#dfe6ea')
    m.box((0, -0.030, GLOBE[1] - 0.004), (0.44, 0.050, 0.070), 'Steel', '#d5d9dc', bevel=0.010)
    for x in (-0.14, 0, 0.14): m.ball((x, -0.080, GLOBE[1]), 0.036, 'Glow', '#fff0d0', seg=18, alpha=0.0)  # somebody has left the light on: no switch turns it off
    m.place = keep


def Rooms(m, wall, block):
    """All of it but the closet's door. wall, block: room.py's."""
    Hallway(m, wall, block); Bedroom(m, block); Bathroom(m, block)


def lights():
    """For light.py: [(set, kind, where, power, size, colour)], and the bathroom's, which is always on."""
    p = lambda q, down=0.0: spot(q[0], q[2], q[1] - down); warm = (1.0, 0.74, 0.46)
    return [('bed', 'POINT', p(BULB), 60, 0.040, warm), ('hall', 'POINT', p(DOME, 0.03), 26, 0.090, warm)], p((GLOBE[0] - 0.05, GLOBE[1], GLOBE[2]))
