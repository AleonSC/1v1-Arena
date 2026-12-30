"""The attic over the game's own garage (Art/Den/garage.py): a hatch in the ceiling, the stairs folded up on it, and the trophy room above. In this order:

    python3 attic.py look [hatch stairs room back] [samples] [--small]    a try, into work/
    python3 attic.py build            both rooms with their light-map coordinates -> work/attic.blend
    python3 attic.py home 96          the garage's light, with the hatch shut   \\ side by side
    python3 attic.py attic 96         the attic's, and what falls through the hatch /
    python3 attic.py around 48        what the trophies mirror
    python3 attic.py pack             -> play/

Nothing in Art/Den is changed. Plan coordinates as in there: x to the right, z away from the camera, y up; spot() turns them into Blender's.
"""
import json, math, os, random, sys, time
HERE = os.path.dirname(os.path.abspath(__file__)); PAGE = os.path.join(HERE, 'play')
os.environ.setdefault('DEN_WORK', os.path.join(HERE, 'work')); os.makedirs(os.environ['DEN_WORK'], exist_ok=True); os.makedirs(PAGE, exist_ok=True)
sys.path.insert(0, os.path.join(HERE, '..', '..', 'Art', 'Den'))
from garage import *  # noqa: the garage, its measures, and the workbench
import garage, bake, furniture, pooltable, props, room
from stored import stored

# ---------------------------------------------------------------- where everything is

MID = (X0 + X1) / 2                      # under the ridge
UP = HIGH + 0.22                         # the attic's floor
KNEE, RIDGE = 0.85, 2.95                 # how high the low walls and the ridge are over it
HALF = (X1 - X0) / 2; PITCH = math.degrees(math.atan2(RIDGE - KNEE, HALF))
HX0, HX1, HZ0, HZ1 = -9.30, -7.84, -1.93, -1.17   # the hatch: it hangs from its left end
HZ, LEAN, LONG, FOLD = (HZ0 + HZ1) / 2, 57.0, 1.40, 0.85   # how steep the stairs are, how long the part on the hatch, and each of the two that fold
WINDOW = MID, UP + 1.72, 0.47            # the round one, in the gable over the big door
ROWS = [-0.42, 0.44, 1.30, 2.16]         # the plinths along both sides
SIDE = 0.50                              # how far their middle is from the low wall
STAND = 0.50                             # how high they are
STAGE = MID, 1.72, 0.30                  # the big one in the middle
RED, GOLD_, ROOF, BOARD, RAFTER = '#8e1f24', '#d9a441', '#a87848', '#96683e', '#7a5230'


def cached(name, make):
    """A model that takes a while to make, kept in work/ for as long as nobody has touched what makes it."""
    import hashlib, inspect, pickle
    path = os.path.join(WORK, name + '.' + hashlib.md5(inspect.getsource(make).encode()).hexdigest()[:8] + '.pickle')
    if os.path.exists(path): m = Model(name); m.bins = pickle.load(open(path, 'rb')); return m
    m = make(); pickle.dump(m.bins, open(path, 'wb')); return m


def high(x): return UP + KNEE + (HALF - abs(x - MID)) * (RIDGE - KNEE) / HALF


def quadz(m, x0, x1, z0, z1, y, mat, col, down=False, **k):
    q = [spot(x0, z1, y), spot(x1, z1, y), spot(x1, z0, y), spot(x0, z0, y)]; q = q if not down else q[::-1]
    a, b, c = q[0], q[1], q[2]; n = (b - a).cross(c - a)
    if (n.z < 0) != down: q = q[::-1]
    m.quad(q, mat, col, **k)


def beam(m, a, b, w, h, mat, col, bevel=0.006):
    """A timber from a to b (Blender's own axes), w across and h high."""
    a, b = Vector(a), Vector(b); d = b - a; x = d.normalized(); side = Vector((0, 0, 1)).cross(x); side = side.normalized() if side.length > 1e-4 else Vector((0, 1, 0)); up = x.cross(side)
    t = Matrix(((x.x, side.x, up.x, 0), (x.y, side.y, up.y, 0), (x.z, side.z, up.z, 0), (0, 0, 0, 1))); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(d.length, w, h), verts=bm.verts)
    if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=2, affect='EDGES', profile=0.5)
    m.add(bm, mat, col, Matrix.Translation((a + b) / 2) @ t, smooth=50)


# ---------------------------------------------------------------- the hatch and what's folded up on it, as they are when it's open

def along(u, v=0.0, z=0.0):
    """u: down the stairs from the hinge. v: out towards whoever climbs them."""
    a = math.radians(LEAN); return spot(HX0 + u * math.cos(a) + v * math.sin(a), HZ + z, HIGH - u * math.sin(a) + v * math.cos(a))


def stringers(m, u0, u1, col='#b98650'):
    for s in (-1, 1): beam(m, along(u0, 0.066, s * 0.27), along(u1, 0.066, s * 0.27), 0.028, 0.095, 'Panel', col)


def Hatch():
    m = Model('Hatch'); t = Matrix.Translation(spot(HX0, HZ, HIGH)) @ turn(y=-LEAN)  # its own x runs to -x, as spot() has it: away from the hinge
    L, W = HX1 - HX0 - 0.012, HZ1 - HZ0 - 0.012; m.part = 'HatchA'
    keep, m.place = m.place, t
    def b(u0, u1, z0, z1, v0, v1, mat, col, **k): m.box((-(u0 + u1) / 2, (z0 + z1) / 2, (v0 + v1) / 2), (u1 - u0, abs(z1 - z0), v1 - v0), mat, col, **k)
    b(0.006, L, -W / 2, W / 2, -0.004, 0.018, 'Paint', '#e6dbc0', bevel=0.004)
    for u0, u1 in ((0.10, 0.66), (0.80, 1.36)):   # two panels on its underside, as on the house's doors
        b(u0, u1, -0.25, 0.25, -0.010, -0.002, 'Paint', '#d6c9a8', bevel=0.004); b(u0 + 0.05, u1 - 0.05, -0.20, 0.20, -0.016, -0.008, 'Paint', '#e6dbc0', bevel=0.005)
    b(L - 0.035, L - 0.006, -0.05, 0.05, -0.012, -0.002, 'Steel', BRASS, bevel=0.003)
    m.place = keep
    a = math.radians(LEAN); steps = 9
    for part, u0, u1 in (('HatchA', 0.05, LONG), ('HatchB', LONG, LONG + FOLD), ('HatchC', LONG + FOLD, LONG + 2 * FOLD)):
        m.part = part; stringers(m, u0 + 0.004, u1 - 0.004)
        for i in range(steps):
            u = (i + 0.72) * (HIGH / math.sin(a)) / (steps + 0.18)
            if not u0 < u < u1: continue
            p = along(u, 0.066); m.box(tuple(p), (0.150, 0.524, 0.028), 'Panel', '#c79a62', bevel=0.006); m.box(tuple(p + Vector((0, 0, 0.0145))), (0.105, 0.44, 0.003), 'Rubber', '#3a3632', bevel=0.001, seg=1)
        if part != 'HatchC':
            for s in (-1, 1): m.cyl(tuple(along(u1, 0.112 if part == 'HatchA' else 0.018, s * 0.27)), 0.013, 0.045, 'Steel', '#a9adb1', rot=(90, 0, 0), seg=14); beam(m, along(u1 - 0.10, 0.066, s * 0.287), along(u1 - 0.01, 0.066, s * 0.287), 0.004, 0.05, 'Steel', '#a9adb1', 0.001)
        else:
            for s in (-1, 1): beam(m, along(u1 - 0.07, 0.066, s * 0.27), along(u1 - 0.002, 0.066, s * 0.27), 0.034, 0.10, 'Rubber', BLACK, 0.004)
    m.part = 'HatchA'; s = 0.345; m.tube([along(0.20, 0.10, s), along(0.24, 0.26, s), along(0.40, 0.30, s), along(1.10, 0.30, s), along(1.26, 0.26, s), along(1.30, 0.10, s)], 0.013, 'Steel', '#c0392f', seg=10, smooth_path=4)  # something to hold on to
    # The cord: hangs from the hatch's free end, straight down whatever that does.
    m.part = 'Cord'; e = along(L - 0.03, -0.012, -0.30); m.tube([e, e - Vector((0, 0, 0.62))], 0.0045, 'Cloth', '#e8dfc8', seg=8); m.lathe([(0, 0), (0.017, 0.004), (0.024, 0.022), (0.022, 0.040), (0.012, 0.062), (0.007, 0.070), (0, 0.072)], 'Gloss', '#c0392f', c=tuple(e - Vector((0, 0, 0.68))), seg=24)
    m.ring(tuple(e - Vector((0, 0, 0.640))), 0.0235, 0.003, 'Steel', BRASS, seg=24, sides=6)
    return m


# ---------------------------------------------------------------- what the trophies stand on

def velvet(m, x, z, y, w, d, seed=0, drop=0.13, col=RED):
    """A cloth over a plinth's top, hanging down all round."""
    r = random.Random(seed); n = 34; p = [r.uniform(0, 6) for _ in range(4)]; W, D = w / 2 + 0.022, d / 2 + 0.022; bm = bmesh.new(); full_x, full_z = W + drop, D + drop
    def at_(i, j):
        u, v = (i / n * 2 - 1) * full_x, (j / n * 2 - 1) * full_z; ox, oz = max(0, abs(u) - W), max(0, abs(v) - D); down = max(ox, oz) if not (ox and oz) else math.hypot(ox, oz) * 0.92
        out = 0.016 + 0.008 * math.sin((v if ox > oz else u) * 34 + p[0]) * min(1, down / 0.05) + 0.02 * down; px = max(-W, min(W, u)) + (math.copysign(out, u) if ox else 0); pz = max(-D, min(D, v)) + (math.copysign(out, v) if oz else 0)
        return spot(x + px, z + pz, y + 0.006 - down + 0.0015 * math.sin(u * 21 + p[1]) * math.sin(v * 17 + p[2]))
    g = [[bm.verts.new(at_(i, j)) for j in range(n + 1)] for i in range(n + 1)]
    for i in range(n):
        for j in range(n): bm.faces.new((g[i][j], g[i + 1][j], g[i + 1][j + 1], g[i][j + 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update(); c = max(bm.faces, key=lambda f: f.calc_center_median().z)
    if c.normal.z < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    edge = [f for f in bm.faces if any(len(e.link_faces) == 1 for e in f.edges)]; hem = bmesh.new(); keep = set(edge); src = bm.copy(); bmesh.ops.delete(src, geom=[f for i, f in enumerate(src.faces) if bm.faces[:][i] not in keep], context='FACES'); hem.free()
    bmesh.ops.delete(bm, geom=edge, context='FACES'); m.add(bm, 'Cloth', col, smooth=80); m.add(src, 'Cloth', GOLD_, smooth=80)


def Crate(m, w, d, h, col='#b98650'):
    m.box((0, 0, h / 2), (w - 0.05, d - 0.05, h - 0.03), 'Panel', shade(col, 0.45))
    for s in (-1, 1):
        for k in range(4): z = 0.055 + k * (h - 0.11) / 3; m.box((0, s * (d / 2 - 0.012), z), (w - 0.02, 0.02, 0.088), 'Panel', shade(col, 0.88 + 0.07 * ((k * 5 + s) % 4)), bevel=0.004, seg=1); m.box((s * (w / 2 - 0.012), 0, z), (0.02, d - 0.05, 0.088), 'Panel', shade(col, 0.86 + 0.06 * ((k * 3 + s) % 4)), bevel=0.004, seg=1)
        for t in (-1, 1): m.box((s * (w / 2 - 0.04), t * (d / 2 + 0.004), h / 2), (0.055, 0.016, h - 0.01), 'Panel', shade(col, 1.06), bevel=0.004, seg=1); [m.cyl((s * (w / 2 - 0.04), t * (d / 2 + 0.013), 0.055 + k * (h - 0.11) / 3), 0.006, 0.004, 'Steel', '#6d6e73', rot=(90, 0, 0), seg=10) for k in range(4)]
    m.box((0, 0, h - 0.01), (w, d, 0.02), 'Panel', col, bevel=0.004)


def Trunk(m, w, d, h, col='#2f5a52'):
    m.box((0, 0, h * 0.32 + 0.01), (w - 0.02, d - 0.02, h * 0.62), 'Leather', col, bevel=0.012); m.box((0, 0, h * 0.82), (w - 0.02, d - 0.02, h * 0.35), 'Leather', shade(col, 1.08), bevel=0.02)
    for z in (0.02, h * 0.63, h - 0.012): m.box((0, 0, z), (w, d, 0.022), 'Steel', BRASS, bevel=0.004)
    for x in (-0.30, 0.30): m.box((x * w, 0, h / 2), (0.045, d + 0.012, h - 0.02), 'Panel', OAK, bevel=0.005)
    for sx in (-1, 1):
        for sy in (-1, 1): m.box((sx * (w / 2 - 0.02), sy * (d / 2 - 0.02), h / 2), (0.05, 0.05, h - 0.015), 'Steel', shade(BRASS, 0.9), bevel=0.006)
    m.box((0, -d / 2 - 0.006, h * 0.63), (0.075, 0.018, 0.095), 'Steel', BRASS, bevel=0.005); m.cyl((0, -d / 2 - 0.017, h * 0.60), 0.009, 0.005, 'Steel', '#3a2a16', rot=(90, 0, 0), seg=14)


def Cases(m, w, d, h, cols=('#8a4b2a', '#c9a15a')):
    z = 0
    for i, (c, q, a, k) in enumerate(((cols[0], 0.55, 0, 1.0), (cols[1], 0.45, 0, 0.95))):
        t = h * q; keep, m.place = m.place, m.place @ move(0, 0, z) @ turn(z=a); W, D = w * k, d * k; m.box((0, 0, t / 2), (W, D, t - 0.006), 'Leather', c, bevel=0.03, seg=3); m.box((0, 0, t / 2), (W + 0.006, D + 0.006, 0.014), 'Steel', BRASS, bevel=0.003)
        for x in (-0.28, 0.28): m.box((x * W, 0, t / 2), (0.04, D + 0.010, t + 0.002), 'Leather', shade(c, 0.6), bevel=0.006) if i == 0 else m.box((x * W, 0, t * 0.30), (0.04, D + 0.010, t * 0.56), 'Leather', shade(c, 0.6), bevel=0.006); m.box((x * W, -D / 2 - 0.008, t * 0.55), (0.05, 0.010, 0.045), 'Steel', BRASS, bevel=0.003)
        m.tube([(-0.07, -D / 2, t * 0.62), (-0.06, -D / 2 - 0.035, t * 0.60), (0.06, -D / 2 - 0.035, t * 0.60), (0.07, -D / 2, t * 0.62)], 0.010, 'Leather', shade(c, 0.5), seg=8, smooth_path=4); m.place = keep; z += t


def Drum(m, w, d, h, col='#24508a'):
    r = min(w, d) / 2; m.cyl((0, 0, h / 2), r - 0.012, h - 0.02, 'Gloss', col, seg=48)
    for z in (0.025, h - 0.025): m.ring((0, 0, z), r - 0.004, 0.014, 'Steel', '#c4c8cb', seg=48, sides=8)
    m.cyl((0, 0, h - 0.006), r - 0.014, 0.012, 'Plastic', '#efe9da', seg=48)
    for k in range(10): a = (k + 0.5) * math.tau / 10; x, y = r * math.cos(a), r * math.sin(a); m.cyl((x, y, h / 2), 0.004, h - 0.05, 'Steel', '#d5d9dc', seg=8); m.box((x * 0.99, y * 0.99, h / 2), (0.028, 0.028, 0.06), 'Steel', '#c4c8cb', bevel=0.006, rot=(0, 0, math.degrees(a)))


STANDS = [Trunk, Crate, Cases, Drum]


def spots():
    """Where a trophy can stand: (x, z, y, which way it faces, how large it may be). The one in the middle comes last."""
    return [(X0 + SIDE, z, UP + STAND, 90) for z in ROWS] + [(X1 - SIDE, z, UP + STAND, 270) for z in ROWS] + [(STAGE[0], STAGE[1], UP + STAGE[2], 180)]


def plinths(m):
    for i, (x, z, y, a) in enumerate(spots()[:-1]):
        f = (Trunk, Crate, Drum, Cases, Crate, Cases, Trunk, Drum)[i]; k = Model('k'); more = {} if f is not Trunk or i < 4 else dict(col='#5a2f4a'); f(k, 0.50, 0.60, STAND, **more) if f is Drum else f(k, 0.62, 0.46, STAND, **more)
        m.merge(k, standing(x, z, UP, a + (3 if i % 2 else -3))); r = f is Drum
        velvet(m, x, z, y, *((0.34, 0.34) if r else (0.46, 0.62)), seed=i, drop=0.07 if r else 0.11)
    x, z, h = STAGE
    for r, y0, y1, c in ((0.62, 0, h * 0.5, '#6b4326'), (0.48, h * 0.5, h, '#7a4d2c')): m.cyl(spot(x, z, UP + (y0 + y1) / 2), r, y1 - y0, 'Panel', c, seg=8, bevel=0.012, rot=(0, 0, 22.5)); m.cyl(spot(x, z, UP + y1 + 0.002), r - 0.05, 0.006, 'Cloth', RED, seg=8, rot=(0, 0, 22.5))


# ---------------------------------------------------------------- the attic

def planks(m, x0, x1, y, z0, z1, hole):
    """Its floor, with the way up left open."""
    r = random.Random(3); n = round((x1 - x0) / 0.165); w = (x1 - x0) / n
    for i in range(n):
        a, b = x0 + i * w, x0 + (i + 1) * w; cut = hole and b > hole[0] + 0.01 and a < hole[1] - 0.01; ends = [(z0, hole[2]), (hole[3], z1)] if cut else [(z0, z1)]
        if cut: a, b = (max(a, x0), b)
        for p, q in ends:
            at_ = p
            while at_ < q - 0.01:
                e = min(q, at_ + r.uniform(1.3, 2.6)); e = q if q - e < 0.5 else e; block(m, a + 0.0015, b - 0.0015, y - 0.03, y, at_ + 0.001, e - 0.001, 'Panel', shade(BOARD, r.uniform(0.84, 1.10)), bevel=0.003, seg=1); at_ = e
    quadz(m, x0, x1, z0, z1, y - 0.028, 'Panel', '#241a12') if not hole else [quadz(m, a, b, c, d, y - 0.028, 'Panel', '#241a12') for a, b, c, d in ((x0, hole[0], z0, z1), (hole[1], x1, z0, z1), (hole[0], hole[1], z0, hole[2]), (hole[0], hole[1], hole[3], z1))]


def roof(m):
    """Boards along the house, and the rafters under them."""
    s = math.hypot(HALF, RIDGE - KNEE); r = random.Random(8); n = 17
    for side in (-1, 1):
        for i in range(n):
            t0, t1 = i / n, (i + 1) / n; p = lambda t: (MID + side * HALF * (1 - t), UP + KNEE + (RIDGE - KNEE) * t)
            z = Z0 - 0.02
            while z < Z1:
                e = min(Z1 + 0.02, z + r.uniform(1.2, 2.4)); e = Z1 + 0.02 if Z1 - e < 0.5 else e; (xa, ya), (xb, yb) = p(t0), p(t1); mid = spot((xa + xb) / 2, (z + e) / 2, (ya + yb) / 2); m.box(tuple(mid), (s / n - 0.004, e - z - 0.003, 0.022), 'Panel', shade(ROOF, r.uniform(0.80, 1.06)), rot=(0, -side * PITCH, 0), bevel=0.003, seg=1); z = e
    for k in range(9):
        z = Z0 + 0.07 + k * (Z1 - Z0 - 0.14) / 8
        for side in (-1, 1): off = 0.066; nx, ny = -side * math.sin(math.radians(PITCH)), -math.cos(math.radians(PITCH)); a = spot(MID + side * (HALF + 0.02) + nx * off, z, UP + KNEE - 0.015 + ny * off); b = spot(MID + nx * off, z, UP + RIDGE + ny * off); beam(m, a, b, 0.065, 0.115, 'Panel', shade(RAFTER, 0.92 + 0.05 * (k % 3)))
        if k in (2, 4, 6): y = UP + 2.42; h = (RIDGE - 2.42) / (RIDGE - KNEE) * HALF; beam(m, spot(MID - h, z + 0.055, y), spot(MID + h, z + 0.055, y), 0.045, 0.10, 'Panel', RAFTER)
    beam(m, spot(MID, Z0, UP + RIDGE - 0.10), spot(MID, Z1, UP + RIDGE - 0.10), 0.06, 0.17, 'Panel', shade(RAFTER, 0.85))
    for side in (-1, 1):   # the low walls
        n_ = 5
        for i in range(n_): h = KNEE / n_; block(m, MID + side * (HALF - 0.012), MID + side * (HALF + 0.012), UP + i * h + 0.0015, UP + (i + 1) * h - 0.0015, Z0, Z1, 'Panel', shade(ROOF, 0.78 + 0.05 * ((i * 3 + side) % 4)), bevel=0.003, seg=1)
        block(m, MID + side * (HALF - 0.03), MID + side * HALF, UP, UP + 0.09, Z0, Z1, 'Panel', RAFTER, bevel=0.005)


def gable(m, z, inwards, hole=None):
    """An end wall of upright boards. inwards: +1 if the room is on its -z side."""
    n = 30; w = 2 * HALF / n; r = random.Random(int(z * 10)); f = -0.012 * inwards
    for i in range(n):
        a, b = X0 + i * w, X0 + (i + 1) * w; col = shade(ROOF, r.uniform(0.74, 0.98)); lots = [(None, None)]
        def strip(lo, hi):   # lo, hi: heights at a and b
            q = [spot(a + 0.002, z + f, lo[0]), spot(b - 0.002, z + f, lo[1]), spot(b - 0.002, z + f, hi[1]), spot(a + 0.002, z + f, hi[0])]; m.quad(q if inwards > 0 else q[::-1], 'Panel', col)
        top = (min(high(a), high(b) if (a < MID < b) else 9), high(b)); low = (UP, UP)
        if hole and abs((a + b) / 2 - hole[0]) < hole[2] + w / 2:
            c = lambda x: math.sqrt(max(0, (hole[2]) ** 2 - (x - hole[0]) ** 2)); strip(low, (hole[1] - c(a), hole[1] - c(b))); strip((hole[1] + c(a), hole[1] + c(b)), (high(a), high(b)))
        else: strip(low, (high(a), high(b)))
    q = [spot(X0, z, UP), spot(X1, z, UP), spot(X1, z, UP + KNEE), spot(MID, z, UP + RIDGE), spot(X0, z, UP + KNEE)]
    if not hole: bm = bmesh.new(); bm.faces.new([bm.verts.new(p) for p in (q if inwards > 0 else q[::-1])]); m.add(bm, 'Panel', '#241a12', smooth=0)
    block(m, X0, X1, UP, UP + 0.09, z - 0.03 * inwards, z, 'Panel', RAFTER, bevel=0.005)


def porthole(m):
    x, y, r = WINDOW; c = spot(x, Z1 - 0.02, y); m.ring(tuple(c), r + 0.025, 0.045, 'Panel', '#efe5cd', seg=56, sides=10, rot=(90, 0, 0)); m.ring(tuple(c + Vector((0, -0.04, 0))), r - 0.012, 0.02, 'Panel', '#efe5cd', seg=56, sides=8, rot=(90, 0, 0))
    for q in (0, 90): m.box(tuple(c + Vector((0, -0.045, 0))), (2 * r - 0.01, 0.025, 0.028), 'Panel', '#efe5cd', rot=(0, q, 0), bevel=0.005)
    m.ring(tuple(c + Vector((0, -0.045, 0))), 0.075, 0.016, 'Panel', '#efe5cd', seg=28, sides=8, rot=(90, 0, 0))
    m.part = 'SkyAttic'; m.quad([spot(x - 0.8, Z1 + 0.12, y - 0.8), spot(x + 0.8, Z1 + 0.12, y - 0.8), spot(x + 0.8, Z1 + 0.12, y + 0.8), spot(x - 0.8, Z1 + 0.12, y + 0.8)], 'Pane', WHITE, alpha=0.0); m.part = 'Attic'
    m.cyl(tuple(c + Vector((0, -0.07, 0))), r + 0.0, 0.10, 'Panel', '#6b4326', seg=56, rot=(90, 0, 0)) if False else None


def rail(m, col='#8a5a34'):
    """Round the hole, but for where you come up."""
    a, b, c = (HX0 + 0.05, HZ1 + 0.06), (HX1 + 0.06, HZ1 + 0.06), (HX1 + 0.06, HZ0 - 0.05); d = (HX0 + 0.05, HZ0 - 0.05); h = 0.62
    for x, z in (a, b, c, d, ((a[0] + b[0]) / 2, a[1]), ((a[0] + b[0]) / 2, c[1])): m.box(spot(x, z, UP + h / 2), (0.05, 0.05, h), 'Panel', col, bevel=0.008); m.ball(spot(x, z, UP + h + 0.02), 0.033, 'Panel', shade(col, 1.1), seg=16)
    for p, q in ((a, b), (b, c), (d, c)):
        for y in (0.16, 0.36, 0.56): beam(m, spot(*p, UP + y), spot(*q, UP + y), 0.028, 0.045, 'Panel', shade(col, 1.06))


def boxes(m):
    """What's always been up here. Whatever is stowed from your own room would go on this pile."""
    def carton(x, z, y, w, h, d, a, words, col='#b98c5a', open_=False):
        k = Model('k'); k.box((0, 0, h / 2), (w, d, h), 'Cloth', col, bevel=0.004, seg=1); k.box((0, 0, h - 0.0005), (w + 0.001, 0.055, 0.003), 'Plastic', '#c9b183'); k.box((0, -d / 2 - 0.0005, h - 0.035), (0.055, 0.002, 0.075), 'Plastic', '#c9b183'); k.box((0, 0, h + 0.0002), (0.004, d, 0.002), 'Cloth', shade(col, 0.6))
        for s in (-1, 1): k.text(words, (0, s * (d / 2 + 0.002), h * 0.42), min(0.10, w * 1.12 / max(4, len(words))), 'Rubber', '#2a2320', 0.0006, rot=(90, 0, 0 if s < 0 else 180))
        m.merge(k, standing(x, z, UP + y, a))
    carton(-5.85, -2.10, 0, 0.62, 0.42, 0.48, 20, 'XMAS'); carton(-5.80, -2.12, 0.42, 0.46, 0.32, 0.40, 8, 'BABY STUFF', '#c49a66'); carton(-6.52, -2.18, 0, 0.50, 0.36, 0.44, -4, 'TAXES 1987', '#a97f50'); carton(-5.72, -1.45, 0, 0.44, 0.34, 0.50, 268, 'NOT YOURS', '#b98c5a')
    m.merge(props.TinyTv(), standing(-6.52, -2.16, UP + 0.36, -14)); m.merge(stored('Teddy'), standing(-5.74, -1.46, UP + 0.34, -62) @ scale(1.0)); m.merge(props.Records(), standing(-9.98, -2.16, UP, 160) @ scale(0.9))
    m.merge(stored('ToyRobot'), standing(-5.80, -2.10, UP + 0.74, -30))
    x, z = -10.12, -1.35   # rolled-up carpets, leaning
    for k, (c, h, dx) in enumerate((('#8a5a7a', 0.98, 0), ('#3f6f6a', 0.88, 0.13))): m.cyl(spot(x + 0.03, z + dx * 1.2, UP + h / 2), 0.062, h, 'Cloth', c, seg=20, bevel=0.01, rot=(3, 4, 0)); m.cyl(spot(x + 0.03 , z + dx * 1.2, UP + h / 2), 0.030, h + 0.002, 'Cloth', shade(c, 0.45), seg=14, rot=(3, 4, 0))


def runner(m):
    """The red carpet, from the hatch to the one in the middle."""
    z0, z1, w = -0.92, STAGE[1] - 0.42, 0.42; quadz(m, MID - w, MID + w, z0, z1, UP + 0.008, 'Cloth', RED, cuts=2)
    for s in (-1, 1): quadz(m, *sorted((MID + s * (w - 0.075), MID + s * (w - 0.045))), z0, z1, UP + 0.0095, 'Cloth', GOLD_)
    quadz(m, MID - w + 0.045, MID + w - 0.045, z0 + 0.045, z0 + 0.075, UP + 0.0095, 'Cloth', GOLD_)
    r = random.Random(1)
    for i in range(34): x = MID - w + 0.012 + i * (2 * w - 0.024) / 33; m.box(spot(x, z0 - 0.022, UP + 0.004), (0.007, 0.05, 0.004), 'Cloth', GOLD_, rot=(0, 0, r.uniform(-9, 9)))


BULBS = []; SPOTS = []


def fairy(m):
    """Bulbs on a wire along both slopes, from rafter to rafter."""
    for side in (-1, 1):
        d = 0.74; x = MID + side * (HALF - d); y = high(x) - 0.16; zs = [Z0 + 0.07 + k * (Z1 - Z0 - 0.14) / 8 for k in range(9)]; zs = zs if side > 0 else [q for q in zs if q > -0.9]; line = []  # not across the way up
        for a, b in zip(zs, zs[1:]):
            for k in range(10): t = k / 10; line.append(spot(x, a + (b - a) * t, y - 0.30 * t * (1 - t)))
        line.append(spot(x, zs[-1], y)); m.tube(line, 0.004, 'Rubber', '#23201e', seg=6)
        for i in range(5, len(line), 10): p = line[i]; m.lathe([(0.010, 0.0), (0.012, -0.004), (0.012, -0.030), (0.009, -0.034)][::-1], 'Plastic', '#23201e', c=tuple(p), seg=12); m.ball(tuple(p + Vector((0, 0, -0.058))), (0.024, 0.024, 0.029), 'Glow', '#ffc67a', seg=16, alpha=0.0); BULBS.append(p + Vector((0, 0, -0.06)))


def lamps_(m):
    """A small lamp on the rafters for everything that's won."""
    for i, (x, z, y, a) in enumerate(spots()):
        big = i == 8; s = 0 if big else (1 if x > MID else -1); lx = MID if big else MID + s * 0.86; lz = 0.72 if big else z; ly = (UP + 2.34) if big else high(lx) - 0.20; to = spot(x, z, y + (0.95 if big else 0.16)); p = spot(lx, lz, ly); d = (to - p).normalized(); q = d.to_track_quat('-Z', 'Y').to_matrix().to_4x4()
        k = Model('k'); k.lathe([(0.056, -0.075), (0.050, -0.030), (0.030, 0.012), (0.020, 0.040), (0, 0.044)], 'Paint', '#2a2a2e', seg=28, caps=False); k.lathe([(0.053, -0.074), (0.047, -0.030), (0.028, 0.008), (0, 0.010)][::-1], 'Paint', '#d9d2c0', seg=28, caps=False); k.ball((0, 0, -0.030), 0.026, 'Glow', '#ffe2b0', seg=16, alpha=0.0); m.merge(k, Matrix.Translation(p) @ q)
        m.tube([p - d * 0.03, p + Vector((0, 0, 0.09)) - d * 0.05, spot(lx, lz, ly + (0.10 if big else 0.16))], 0.007, 'Steel', '#2a2a2e', seg=8, smooth_path=4); SPOTS.append((p + d * 0.08, to, big))


def Attic():
    m = Model('Attic'); m.part = 'Attic'; BULBS.clear(); SPOTS.clear()
    planks(m, X0, X1, UP, Z0, Z1, (HX0, HX1, HZ0, HZ1)); roof(m); gable(m, Z1, 1, WINDOW); porthole(m); runner(m); plinths(m); fairy(m); lamps_(m); boxes(m); rail(m)
    neon(m, FAR_ @ move(0, -0.01, 0), MID, UP + 2.44, 'CHAMP', '#ffb52e', 0.17)
    # The hole's own four sides, and a frame round it on the garage's ceiling.
    for x0, x1, z0, z1 in ((HX0 - 0.03, HX0, HZ0, HZ1), (HX1, HX1 + 0.03, HZ0, HZ1), (HX0 - 0.03, HX1 + 0.03, HZ0 - 0.03, HZ0), (HX0 - 0.03, HX1 + 0.03, HZ1, HZ1 + 0.03)): block(m, x0, x1, HIGH + 0.002, UP + 0.012, z0, z1, 'Panel', '#8a5a34', bevel=0.004)
    m.part = 'Frame'
    for x0, x1, z0, z1 in ((HX0 - 0.075, HX0 - 0.002, HZ0 - 0.075, HZ1 + 0.075), (HX1 + 0.002, HX1 + 0.075, HZ0 - 0.075, HZ1 + 0.075), (HX0 - 0.075, HX1 + 0.075, HZ0 - 0.075, HZ0 - 0.002), (HX0 - 0.075, HX1 + 0.075, HZ1 + 0.002, HZ1 + 0.075)): block(m, x0, x1, HIGH - 0.022, HIGH + 0.01, z0, z1, 'Panel', TIMBER, bevel=0.007)
    f = Model('Front'); gable(f, Z0, -1); posters(f, NEAR_ @ move(0, -0.018, UP), (7.10, 7.68, 8.26), ('PosterSunrise', 'PosterBroadside', 'PosterDeadAir'), y=1.62, w=0.40, h=0.60)
    out = Model('Attic')
    for part in {k[0] for k in m.bins}: t = Model('t'); t.bins = {k: b for k, b in m.bins.items() if k[0] == part}; out.merge(t, Matrix.Identity(4), part=part if part in ('Frame', 'SkyAttic') else 'Attic')
    out.merge(f, Matrix.Identity(4), part='Front'); return out


def Below():
    """The game's garage with a hole in its ceiling, and only one of its games on the table."""
    m = garage.Garage()
    for k in [k for k in m.bins if k[0] == 'TopHockey']: del m.bins[k]
    b = m.bins[('Near', 'Plaster')]; keep = dict(b, f=[], uv=[], c=[], s=[]); i = 0
    for f, s in zip(b['f'], b['s']):
        n = len(f)
        if not all(abs(b['v'][v][2] - HIGH) < 1e-4 for v in f): keep['f'].append(f); keep['uv'] += b['uv'][i:i + n]; keep['c'] += b['c'][i:i + n]; keep['s'].append(s)
        i += n
    m.bins[('Near', 'Plaster')] = keep; m.part = 'Near'
    for x0, x1, z0, z1 in ((X0, HX0, Z0, Z1), (HX1, X1, Z0, Z1), (HX0, HX1, Z0, HZ0), (HX0, HX1, HZ1, Z1)): quadz(m, x0, x1, z0, z1, HIGH, 'Plaster', '#d8cdb4', down=True)
    m.part = 'Body'; r = 0.0286; n = 1   # racked, and the white one on its spot
    for row in range(5):
        for k in range(row + 1): m.merge(pooltable.Ball(n), Matrix.Translation(spot(PX - 0.50 - row * 0.0505, PZ + (k - row / 2) * 0.0580, pooltable.HIGH + r)) @ turn(n * 50, n * 77, n * 31)); n += 1
    m.merge(pooltable.Ball(0), Matrix.Translation(spot(PX + 0.52, PZ, pooltable.HIGH + r))); return m


# ---------------------------------------------------------------- light

def shine_(which):
    from light import lamp
    if which == 'home':
        garage.shine('lamp'); garage.shine('night')
    else:
        for p in BULBS: lamp('POINT', p, 0.55, 0.03, (1.0, 0.66, 0.34))
        for p, to, big in SPOTS:
            o = lamp('SPOT', p, 44 if big else 15, 0.03, (1.0, 0.80, 0.55), to); o.data.spot_size = math.radians(48 if big else 62); o.data.spot_blend = 0.75
        lamp('AREA', spot(MID + 0.3, Z0 + 0.75, UP + 2.0), 3.6, 0.9, (1.0, 0.74, 0.48), spot(MID + 0.3, Z0 + 0.6, UP))
        lamp('AREA', spot(MID, 0.1, UP + 2.3), 2.4, 2.2, (1.0, 0.74, 0.48), spot(MID, 0.1, UP)); lamp('AREA', spot(MID, Z1 - 0.16, UP + 2.40), 3.0, 0.5, (1.0, 0.62, 0.20), spot(MID, 0, UP + 1.2)); lamp('AREA', spot(MID, Z1 - 0.02, WINDOW[1]), 7, 0.8, (0.62, 0.46, 0.85), spot(MID, 0, UP + 0.6))
    for o in bpy.data.objects:
        if o.name.endswith('_Glow'): o.visible_shadow = False
        if o.name.startswith('Sky'): o.hide_render = True


VIEWS = {  # from (x, y, z), to (x, y, z), how wide
    'hatch': ((-5.55, 1.45, -1.75), (-8.9, 1.75, -1.35), 84), 'stairs': ((-6.35, 1.15, -1.30), (-9.0, 2.05, -1.65), 74), 'room': ((-7.85, UP + 1.42, -2.15), (-7.85, UP + 0.95, 2.4), 84), 'back': ((-7.2, UP + 1.55, 2.25), (-8.0, UP + 0.7, -2.0), 84),
    'left': ((-7.5, UP + 1.25, 0.4), (-10.2, UP + 0.75, 1.0), 76), 'cut': ((-7.85, UP + 0.9, -9.0), (-7.85, UP - 0.2, 0), 46)}


def look_(views, samples, size):
    import look
    for v in views:
        kit.clear(); a = Attic(); h = Hatch(); b = cached('Below', Below)
        import trophies; t = trophies.placed(won=99)
        for m in (a, h, b, t): m.objects(parent=False)
        shine_('attic'); garage.shine('lamp'); garage.shine('night')
        at_, to, wide = VIEWS[v]
        if v == 'cut': [setattr(o, 'hide_render', True) for o in bpy.data.objects if o.name.startswith(('Front', 'Near'))]
        kit.render(os.path.join(WORK, f'look-{v}.png'), look.camera(at_, to, math.degrees(2 * math.atan(math.tan(math.radians(wide / 2)) * size[1] / size[0])), size), size, samples, (0.012, 0.013, 0.02), exposure=2.9)


if __name__ == '__main__':
    a = [x for x in sys.argv[1:] if x[0] != '-']; what = a.pop(0); n = int(a.pop()) if a and a[-1].isdigit() else 32
    if what == 'look': look_(a or list(VIEWS), n, (640, 360) if '--small' in sys.argv else (1280, 720))
    else:
        import paint; getattr(paint, 'attic_' if what == 'attic' else what)(n)
