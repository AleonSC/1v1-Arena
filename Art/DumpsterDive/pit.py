"""The pit: a mountain of packed rubbish with everything that is stuck in it, the concrete walls round it, and what looks over the
edge. How high it is comes from ground.py. Whatever can be bumped into ends up in Resources/DumpsterDive/Ground.bytes, measured from the
finished model, so the rules feel exactly what is drawn. Game axes throughout."""
from base import *
import ground
import junk

HX, HZ, R, WALL = ground.HALF_X, ground.HALF_Z, ground.CORNER, ground.WALL
rnd = np.random.RandomState(11)
LITTER = ['#6d6a5e', '#7d6f58', '#59605f', '#8a7f6a', '#5a5248', '#6f5a48', '#4f5a52', '#77706a', '#8d8878', '#5e4f45']


def u(a, b):
    return float(rnd.uniform(a, b))


def place(x, y, z, yaw=0, tilt=0, roll=0, size=1.0):
    """Where to put a model that was made upright at (0, 0, 0). yaw clockwise from above; it leans over by tilt, then roll."""
    return at(G(x, y, z), (0, 0, 0), 1) @ kit.turn(0, 0, -yaw) @ kit.turn(tilt, roll, 0) @ kit.scale(size)


def lit(p, others=(), **k):
    return p.bake(others, **k)


# ---------------------------------------------------------------- big things that people throw away

def fridge():
    p = Piece('Fridge')
    w = lambda v: mix('#bcc2bd', '#7a5a44', max(0, 0.05 + 0.9 * rough(v, 0.4, 2)))
    p.box((0, 0, 0.85), (0.72, 0.62, 1.7), 'Plain', w, bevel=0.03, cuts=3, gloss=0.6)
    p.box((0, -0.335, 0.55), (0.70, 0.05, 1.06), 'Plain', w, bevel=0.015, cuts=2, gloss=0.6); p.box((0, -0.335, 1.38), (0.70, 0.05, 0.56), 'Plain', w, bevel=0.015, cuts=1, gloss=0.6)
    for z, l in ((0.9, 0.34), (1.3, 0.24)):
        p.tube([(-0.29, -0.36, z - l / 2), (-0.29, -0.40, z - l / 2 + 0.03), (-0.29, -0.40, z + l / 2 - 0.03), (-0.29, -0.36, z + l / 2)], 0.013, 'Metal', STEEL, seg=5)
    p.sheet([(0.05, -0.362, 1.5), (0.27, -0.362, 1.5), (0.27, -0.362, 1.585), (0.05, -0.362, 1.585)], 'fridge')
    p.sheet([(-0.10, -0.362, 0.70), (0.10, -0.362, 0.72), (0.09, -0.362, 0.96), (-0.11, -0.362, 0.94)], 'note')
    return p


def washer():
    p = Piece('Washer')
    p.box((0, 0, 0.42), (0.62, 0.6, 0.84), 'Plain', lambda v: mix('#c3c8c4', RUST, max(0, 0.5 * rough(v, 0.3, 5))), bevel=0.02, cuts=2, gloss=0.6)
    p.ring((0, -0.305, 0.40), 0.2, 0.03, 'Metal', STEEL, rot=(90, 0, 0), seg=20, sides=6)
    p.ball((0, -0.28, 0.40), (0.18, 0.06, 0.18), 'Glass', '#2b3438', seg=14)
    p.box((0, -0.30, 0.76), (0.58, 0.02, 0.12), 'Plain', '#8d9692', bevel=0.005, seg=1)
    p.cyl((0.2, -0.32, 0.76), 0.035, 0.03, 'Plain', '#e2e2da', rot=(90, 0, 0), seg=12)
    return p


def sofa():
    p = Piece('Sofa')
    c = lambda v: mix('#6a7a4c', '#4a4636', 0.35 + 0.8 * rough(v, 0.3, 6))
    p.box((0, 0, 0.22), (1.9, 0.86, 0.26), 'Cloth', c, bevel=0.05, cuts=2)
    p.box((0, 0.36, 0.56), (1.9, 0.24, 0.66), 'Cloth', c, bevel=0.09, seg=3, cuts=2, rot=(-8, 0, 0))
    for s in (-1, 1):
        p.box((s * 0.92, 0, 0.40), (0.24, 0.88, 0.50), 'Cloth', c, bevel=0.09, seg=3, cuts=1)
    p.box((-0.40, -0.05, 0.42), (0.76, 0.66, 0.18), 'Cloth', c, bevel=0.07, seg=3, cuts=1); p.box((0.42, -0.09, 0.47), (0.74, 0.66, 0.18), 'Cloth', c, bevel=0.07, seg=3, cuts=1, rot=(10, 6, 5))
    p.soft([(( 0.35, 0.60, 0.1), (0.13, 0.05, 0.10)), ((0.5, 0.62, 0.05), (0.09, 0.06, 0.08))], 'Cloth', '#c9c0a4', voxel=0.03, faces=120)
    return p


def bath():
    p = Piece('Bath')
    w = lambda v: mix('#cfd4cf', '#8a6a48', max(0, 0.1 + 0.8 * rough(v, 0.3, 4)))
    n, rings = 26, []
    prof = [(0.50, 0.02), (0.62, 0.10), (0.74, 0.50), (0.80, 0.56), (0.80, 0.60), (0.73, 0.60), (0.66, 0.50), (0.54, 0.14), (0.40, 0.10)]
    v, f = [], []
    for r, z in prof:
        for i in range(n):
            a = i / n * 2 * math.pi
            c, s = math.cos(a), math.sin(a)
            v.append((math.copysign(abs(c) ** 0.6, c) * (r + 0.05), math.copysign(abs(s) ** 0.7, s) * r * 0.48, z))
    for k in range(len(prof) - 1):
        for i in range(n):
            j = (i + 1) % n
            f.append((k * n + i, k * n + j, (k + 1) * n + j, (k + 1) * n + i))
    f.append(tuple((len(prof) - 1) * n + i for i in range(n)))
    p.mesh(v, f, 'Plain', w, smooth=50, gloss=0.8)
    p.tube([(0.72, 0.05, 0.60), (0.72, 0.05, 0.74), (0.60, 0.05, 0.76)], 0.02, 'Metal', STEEL, seg=6)
    for x in (-0.55, 0.55):
        for y in (-0.2, 0.2):
            p.ball((x, y, 0.03), (0.05, 0.05, 0.06), 'Metal', '#8a7a4a', seg=8)
    return p


def mattress():
    p = Piece('Mattress')
    n, m = 11, 7
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=8, use_grid_fill=True)
    for q in bm.verts:
        x, y, z = q.co
        q.co = Vector((x * 1.95, y * 0.98, z * 0.22 * (1 - 0.18 * (math.cos(x * 40) * math.cos(y * 22)) ** 2) + 0.16 * math.cos(x * 2.6) - 0.06))
    p.add(bm, 'Cloth', lambda v: mix('#b9b3a0', '#7a6040', max(0, 0.15 + 1.1 * rough(v, 0.35, 7))), None, smooth=60)
    return p


def barrel(col='#50707a'):
    p = Piece('Barrel')
    p.lathe([(0.27, 0), (0.29, 0.01), (0.29, 0.03), (0.28, 0.05), (0.28, 0.29), (0.295, 0.31), (0.28, 0.33), (0.28, 0.57), (0.295, 0.59), (0.28, 0.61), (0.28, 0.85), (0.29, 0.87), (0.29, 0.89), (0.27, 0.89), (0.265, 0.86), (0, 0.86)], 'Rust',
            lambda v: mix(col, RUST, max(0, min(1, 0.35 + 1.2 * rough(v, 0.25, 3)))), seg=20, smooth=50)
    p.cyl((0.15, 0, 0.87), 0.035, 0.03, 'Metal', IRON, seg=8)
    return p


def trolley():
    p = Piece('Trolley')
    wire = '#a4acae'
    for z, x, y in ((0.95, 0.44, 0.27), (0.78, 0.41, 0.25), (0.62, 0.38, 0.23), (0.48, 0.35, 0.21)):
        p.tube([(-x, -y, z), (x, -y, z), (x, y, z), (-x, y, z), (-x, -y, z)], 0.011 if z > 0.9 else 0.007, 'Metal', wire, seg=4)
    for t in np.linspace(-1, 1, 9):
        p.tube([(0.44 * t, -0.27, 0.95), (0.35 * t, -0.21, 0.48), (0.35 * t, 0.21, 0.48), (0.44 * t, 0.27, 0.95)], 0.0055, 'Metal', wire, seg=3)
    for t in np.linspace(-1, 1, 6):
        p.tube([(-0.44, 0.27 * t, 0.95), (-0.35, 0.21 * t, 0.48), (0.35, 0.21 * t, 0.48), (0.44, 0.27 * t, 0.95)], 0.0055, 'Metal', wire, seg=3)
    for s in (-1, 1):
        p.tube([(0.50, 0.25 * s, 1.02), (0.38, 0.24 * s, 0.70), (0.34, 0.22 * s, 0.2), (-0.38, 0.20 * s, 0.17)], 0.013, 'Metal', wire, seg=5)
        for x in (-0.36, 0.34):
            p.cyl((x, 0.21 * s, 0.07), 0.06, 0.03, 'Rubber', BLACK, seg=10, rot=(90, 0, 0))
    p.tube([(0.50, -0.27, 1.02), (0.50, 0.27, 1.02)], 0.018, 'Plain', '#a23c33', seg=6)
    return p


def car():
    p = Piece('Car')
    paint = lambda v: mix('#5f8a86', RUST, max(0, min(1, 0.25 + 1.0 * rough(v, 0.45, 9) + 0.3 * (0.5 - v.z))))
    # From the side: a small, square, unloved hatchback. y runs from the bonnet (-) to the boot (+).
    side = [(-1.72, 0.30), (-1.78, 0.42), (-1.74, 0.66), (-0.80, 0.86), (-0.34, 1.32), (0.90, 1.36), (1.52, 0.92), (1.66, 0.84), (1.70, 0.40), (1.62, 0.28)]
    hw = lambda z: 0.77 - max(0, z - 0.85) * 0.30
    v, f, n = [], [], len(side)
    for s in (-1, 1):
        v += [(s * hw(z), y, z) for y, z in side]
    f += [tuple(range(n)), tuple(n + i for i in reversed(range(n)))]
    f += [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)]
    bm = bmesh.new()
    vs = [bm.verts.new(q) for q in v]
    for q in f:
        bm.faces.new([vs[i] for i in q])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.bevel(bm, geom=[e for e in bm.edges if e.calc_face_angle(0) > 0.5], offset=0.05, segments=2, affect='EDGES', profile=0.5)
    bmesh.ops.triangulate(bm, faces=[q for q in bm.faces if len(q.verts) > 4])
    p.add(bm, 'Rust', paint, None, smooth=40, gloss=0.5)
    glass = '#232b2f'
    p.quad([(0.60, -0.775, 0.905), (-0.60, -0.775, 0.905), (-0.52, -0.40, 1.275), (0.52, -0.40, 1.275)][::-1][2:] + [(0.60, -0.775, 0.905), (-0.60, -0.775, 0.905), (-0.52, -0.40, 1.275), (0.52, -0.40, 1.275)][::-1][:2], 'Glass', glass)
    p.quad([(0.56, 1.02, 1.30), (-0.56, 1.02, 1.30), (-0.62, 1.49, 0.965), (0.62, 1.49, 0.965)][::-1], 'Glass', glass)
    for s in (-1, 1):
        for a, b_, c, d in (((-0.62, 0.92), (0.08, 0.92), (0.08, 1.27), (-0.30, 1.25)), ((0.16, 0.92), (1.22, 0.92), (0.86, 1.28), (0.16, 1.27))):
            q = [(s * (hw(z) + 0.012), y, z) for y, z in (a, b_, c, d)]
            p.quad(q if s > 0 else q[::-1], 'Glass', glass)
        for y in (-1.12, 1.08):
            p.cyl((s * 0.70, y, 0.30), 0.30, 0.2, 'Rubber', '#26272a', seg=18, rot=(0, 90, 0), bevel=0.03)
            p.cyl((s * 0.80, y, 0.30), 0.17, 0.03, 'Metal', '#8f979a', seg=12, rot=(0, 90, 0))
        p.cyl((s * 0.55, -1.775, 0.58), 0.10, 0.05, 'Glass', '#c9cdb8', seg=14, rot=(90, 0, 0)); p.box((s * 0.60, 1.70, 0.66), (0.20, 0.05, 0.14), 'Plain', '#8d2f2a', bevel=0.01, seg=1)
        p.tube([(s * 0.775, 0.02, 0.78), (s * 0.80, 0.04, 0.78), (s * 0.80, 0.14, 0.78), (s * 0.775, 0.16, 0.78)], 0.012, 'Metal', STEEL, seg=4)
    p.box((0, -1.80, 0.36), (1.5, 0.10, 0.14), 'Metal', '#8f979a', bevel=0.02, seg=1); p.box((0, 1.72, 0.38), (1.5, 0.10, 0.14), 'Metal', '#8f979a', bevel=0.02, seg=1)
    p.box((0, -1.785, 0.58), (0.72, 0.03, 0.12), 'Plain', '#22252a', bevel=0.01, seg=1)
    p.sheet([(-0.26, -1.852, 0.33), (0.26, -1.852, 0.33), (0.26, -1.852, 0.45), (-0.26, -1.852, 0.45)], 'plate')
    return p


def pallet():
    p = Piece('Pallet')
    for i in range(7):
        p.box((0, -0.5 + i * 0.167, 0.135), (1.2, 0.11, 0.022), 'Wood', kit.shade(WOOD, u(0.75, 1.1)))
    for x in (-0.54, 0, 0.54):
        p.box((x, 0, 0.075), (0.1, 1.1, 0.09), 'Wood', kit.shade(WOOD, u(0.7, 0.95)))
    for y in (-0.46, 0, 0.46):
        p.box((0, y, 0.012), (1.2, 0.12, 0.022), 'Wood', kit.shade(WOOD, u(0.7, 1.0)))
    return p


def piano():
    p = Piece('Piano')
    w = lambda v: mix('#3d2a20', '#6b5240', max(0, 0.2 + 0.8 * rough(v, 0.4, 3)))
    p.box((0, 0.1, 0.62), (1.42, 0.42, 1.24), 'Wood', w, bevel=0.02, cuts=2, gloss=0.5); p.box((0, 0.08, 1.26), (1.50, 0.50, 0.05), 'Wood', w, bevel=0.01, seg=1, gloss=0.5)
    p.box((0, -0.25, 0.62), (1.42, 0.34, 0.10), 'Wood', w, bevel=0.015, seg=1, gloss=0.5)
    for i in range(24):
        if i in (5, 13, 14):
            continue  # missing teeth
        p.box((-0.64 + i * 0.0556, -0.30, 0.685 - (0.012 if i in (9, 18) else 0)), (0.051, 0.21, 0.03), 'Plain', '#d9d5c4', gloss=0.6)
        if i % 7 not in (2, 6):
            p.box((-0.612 + i * 0.0556, -0.25, 0.71), (0.026, 0.12, 0.03), 'Plain', '#1a1a1c')
    for s in (-1, 1):
        p.box((s * 0.66, -0.34, 0.29), (0.07, 0.07, 0.58), 'Wood', w, bevel=0.01, seg=1)
    return p


def boat():
    p = Piece('Boat')
    c = lambda v: mix('#8c5a48', '#6b6458', max(0, min(1, 0.3 + rough(v, 0.4, 8))))
    v, f, n = [], [], 9
    for i in range(n):
        t = i / (n - 1)
        w = 0.58 * math.sin(math.pi * min(1, 0.12 + t * 0.62)) if t < 0.98 else 0.42
        w = 0.60 * (1 - (1 - min(1, t / 0.62)) ** 2) if t < 0.62 else 0.60 - 0.12 * ((t - 0.62) / 0.38) ** 2
        y = -1.35 + 2.7 * t
        up = 0.62 + 0.18 * (1 - t) ** 2
        for s, z in ((-1.0, up), (-0.86, 0.30), (-0.35, 0.05), (0.35, 0.05), (0.86, 0.30), (1.0, up)):
            v.append((s * w, y, z))
    for i in range(n - 1):
        for k in range(5):
            f.append((i * 6 + k, (i + 1) * 6 + k, (i + 1) * 6 + k + 1, i * 6 + k + 1))
    f.append(tuple((n - 1) * 6 + k for k in range(6)))
    p.mesh(v, f, 'Wood', c, smooth=30); p.mesh([(a * 0.95, b_, z + 0.02) for a, b_, z in v], [tuple(reversed(q)) for q in f], 'Wood', '#75604a', smooth=30)
    for y in (-0.3, 0.55):
        p.box((0, y, 0.44), (1.08, 0.24, 0.035), 'Wood', WOOD)
    return p


# ---------------------------------------------------------------- small things pressed into the ground, seen but not touched

def scraps():
    """Cheap versions of what lies about, at most a couple of hundred faces each."""
    out = {}

    def new(name, often):
        p = Piece(name)
        out[name] = (p, often)
        return p
    for n, (c, w) in enumerate((('#26282e', 5), ('#2f3a2c', 3), ('#8f9696', 2), ('#3c4653', 2))):
        p = new(f'bag{n}', w)
        r = np.random.RandomState(40 + n)
        me = kit.melt([((0, 0, 0), (0.26, 0.25, 0.20))] + [((math.cos(i) * 0.15, math.sin(i) * 0.15, r.uniform(-0.06, 0.06)), r.uniform(0.11, 0.15)) for i in range(7)], 0.03, 3, 150)
        p.add_mesh(me, 'Bag', c, smooth=80)
        p.lathe([(0.03, 0.17), (0.02, 0.21), (0.07, 0.28)], 'Bag', c, seg=7, caps=True)
    for n, (label, c) in enumerate((('boxFish', CARD), ('boxUp', '#8f7455'), ('boxPlain', '#a38a68'))):
        p = new(f'box{n}', 2.5)
        x, y, z = (0.26, 0.2, 0.18) if n else (0.34, 0.24, 0.2)
        p.box((0, 0, 0), (x * 2, y * 2, z * 2), 'Card', c, bevel=0.012, seg=1)
        p.sheet([(-x + .02, -y - .002, -z + .02), (x - .02, -y - .002, -z + .02), (x - .02, -y - .002, z - .02), (-x + .02, -y - .002, z - .02)], label)
        p.sheet([(-x + .02, -y + .02, z + .002), (x - .02, -y + .02, z + .002), (x - .02, y - .02, z + .002), (-x + .02, y - .02, z + .002)], 'boxPlain')
        p.box((0, -y - 0.09, z + 0.03), (x * 1.9, 0.18, 0.008), 'Card', c, rot=(-20, 0, 0))
    p = new('card', 5); p.box((0, 0, 0), (0.62, 0.44, 0.02), 'Card', '#96795a', cuts=1); p.box((0.4, 0, 0.05), (0.24, 0.44, 0.015), 'Card', '#96795a', rot=(0, -25, 0))
    p = new('plank', 5); p.box((0, 0, 0), (1.1, 0.13, 0.03), 'Wood', WOOD)
    p = new('plank2', 3); p.box((0, 0, 0), (0.7, 0.09, 0.05), 'Wood', '#6a5644')
    p = new('pipe', 2); p.tube([(-0.5, 0, 0), (0.3, 0, 0), (0.42, 0, 0.12), (0.42, 0, 0.3)], 0.045, 'Rust', '#6d5346', seg=7)
    p = new('tyre', 2.6)
    p.lathe([(0.19, -0.07), (0.27, -0.085), (0.32, -0.05), (0.325, 0.05), (0.27, 0.085), (0.19, 0.07), (0.22, 0), (0.19, -0.07)], 'Rubber', '#2b2c2f', seg=16, caps=False)
    for n, k in enumerate(('canBeans', 'canTomato')):
        p = new(f'can{n}', 3); p.wrap(0.055, -0.07, 0.07, k, seg=9, gloss=0.35); p.lathe([(0.055, 0.07), (0.05, 0.06), (0, 0.06)], 'Metal', STEEL, seg=9, caps=False); p.lathe([(0, -0.07), (0.055, -0.07)], 'Metal', STEEL, seg=9, caps=False)
    p = new('news', 4)
    q = [(-0.2, -0.15, 0.0), (0.02, -0.16, 0.03), (0.2, -0.13, 0.0), (0.2, 0.15, 0.01), (0.0, 0.15, 0.04), (-0.2, 0.16, 0.0)]
    a, b_, c, d = spot('news'); mid = (a + c) / 2
    p.mesh(q, [(0, 1, 4, 5), (1, 2, 3, 4)], 'Print', '#ffffff', uvs=[(a, b_), (mid, b_), (c, b_), (c, d), (mid, d), (a, d)], gloss=0.05)
    p = new('pizza', 2.5); p.box((0, 0, 0), (0.42, 0.42, 0.05), 'Card', CREAM); p.sheet([(-0.2, -0.2, 0.027), (0.2, -0.2, 0.027), (0.2, 0.2, 0.027), (-0.2, 0.2, 0.027)], 'pizza')
    for n, (k, w, h, dd) in enumerate((('cereal', 0.2, 0.28, 0.06), ('sardines', 0.16, 0.10, 0.035))):
        p = new(f'pack{n}', 2.2); p.box((0, 0, 0), (w, dd, h), 'Card', '#8f8676'); p.sheet([(-w / 2, -dd / 2 - .002, -h / 2), (w / 2, -dd / 2 - .002, -h / 2), (w / 2, -dd / 2 - .002, h / 2), (-w / 2, -dd / 2 - .002, h / 2)], k); p.sheet([(w / 2, dd / 2 + .002, -h / 2), (-w / 2, dd / 2 + .002, -h / 2), (-w / 2, dd / 2 + .002, h / 2), (w / 2, dd / 2 + .002, h / 2)], k)
    p = new('bottle', 3); p.lathe([(0.03, -0.15), (0.045, -0.14), (0.045, 0.0), (0.02, 0.08), (0.017, 0.15), (0, 0.15)], 'Glass', '#4a6b3a', seg=8); p.wrap(0.0465, -0.10, -0.015, 'bottleBeer', seg=8)
    p = new('jug', 2); p.lathe([(0.07, -0.14), (0.095, -0.12), (0.09, 0.03), (0.035, 0.11), (0.03, 0.15), (0, 0.15)], 'Plain', '#aab1ac', seg=8)
    p = new('rag', 4)
    n = 6
    v = [((i / (n - 1) - 0.5) * 0.7, (j / (n - 1) - 0.5) * 0.5, 0.05 * math.sin(i * 1.9 + j) + 0.03 * math.cos(j * 2.3)) for j in range(n) for i in range(n)]
    p.mesh(v, [(j * n + i, j * n + i + 1, j * n + n + i + 1, j * n + n + i) for j in range(n - 1) for i in range(n - 1)], 'Cloth', '#7a5358', smooth=60)
    p = new('sheet', 2.2)  # corrugated iron
    n = 17
    v = [((i / (n - 1) - 0.5) * 1.2, y, 0.022 * math.sin(i * math.pi / 2)) for y in (-0.4, 0.4) for i in range(n)]
    f = [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)]
    p.mesh(v, f, 'Rust', '#7d7468', smooth=60); p.mesh(v, [tuple(reversed(q)) for q in f], 'Rust', '#6b5a4c', smooth=60)
    p = new('spring', 1); p.tube([(math.cos(a) * 0.07, math.sin(a) * 0.07, a * 0.012) for a in np.arange(0, 25, 0.8)], 0.008, 'Metal', '#8d8478', seg=3)
    p = new('book', 2); p.box((0, 0, 0), (0.2, 0.28, 0.04), 'Card', '#5a4450'); p.box((0.006, 0, 0), (0.2, 0.27, 0.03), 'Card', CREAM)
    p = new('bucket', 1.4); p.lathe([(0.10, -0.14), (0.135, 0.13), (0.12, 0.13), (0.095, -0.12), (0, -0.12)], 'Plain', '#5f7d86', seg=12)
    p = new('spoke', 1); p.ring((0, 0, 0), 0.31, 0.014, 'Metal', STEEL, seg=22, sides=4); [p.tube([(math.cos(a) * 0.3, math.sin(a) * 0.3, 0), (0, 0, 0.02)], 0.004, 'Metal', STEEL, seg=3) for a in np.arange(0, 6.28, 0.52)]
    p = new('cushion', 1.6); p.ball((0, 0, 0), (0.24, 0.22, 0.08), 'Cloth', '#6f5a45', seg=10)
    p = new('monitor', 1); p.box((0, 0, 0), (0.44, 0.38, 0.36), 'Plain', '#a29c8a', bevel=0.02, seg=1); p.box((0, -0.192, 0.01), (0.36, 0.01, 0.27), 'Glass', '#1e2726')
    return out


# ---------------------------------------------------------------- the ground

STEP = 0.36


def terrain():
    """The packed rubbish itself, coloured like shredded litter. The shader breaks it up further."""
    p = Piece('Ground')
    xs, zs = np.arange(-HX - 0.4, HX + 0.41, STEP), np.arange(-HZ - 0.4, HZ + 0.41, STEP)
    X, Z = np.meshgrid(xs, zs)
    X = X + 0.10 * ground.wavy(X, Z, 0.5, 31); Z = Z + 0.10 * ground.wavy(X, Z, 0.5, 32)
    H = ground.height(X, Z)
    nz, nx = X.shape
    keep = ground.inside(X, Z) > -0.5
    verts = [G(X[j, i], H[j, i], Z[j, i]) for j in range(nz) for i in range(nx)]
    faces = [(j * nx + i, j * nx + nx + i, j * nx + nx + i + 1, j * nx + i + 1) for j in range(nz - 1) for i in range(nx - 1) if keep[j, i] or keep[j + 1, i + 1] or keep[j, i + 1] or keep[j + 1, i]]
    # Seen from above, anticlockwise: x runs to the left here.
    pick = [kit.rgb(c) for c in LITTER]

    def paint(v):
        k = noise.cell(Vector((v.x * 1.7, v.y * 1.7, 0)))
        c = pick[int(abs(k) * 9.99) % len(pick)]
        return mix(mix(c, '#4a3f35', 0.45), '#2f2a26', max(0, 0.3 * rough(v, 1.6, 4)))
    a, b_, c = (Vector(verts[i]) for i in faces[0][:3])
    if (b_ - a).cross(c - a).z < 0:
        faces = [tuple(reversed(f)) for f in faces]
    p.mesh(verts, faces, 'Dirt', paint, smooth=65)
    # A clean floor in front of the incinerator: slabs, with a painted edge that nobody respects.
    for i in range(4):
        for j in range(2):
            x0, x1, z0, z1 = -4.0 + i * 2, -2.0 + i * 2, 10.7 + j * 1.8, 12.5 + j * 1.8
            p.box(G((x0 + x1) / 2, -0.03, (z0 + z1) / 2), (1.97, 1.77, 0.12), 'Stone', lambda v: mix('#8a8b86', '#5b564a', max(0, 0.35 + 0.9 * rough(v, 0.7, 5))), bevel=0.015, cuts=2)
    for i in range(3):
        facing_up(p, 'hazard', -3.9 + i * 2.6, -1.3 + i * 2.6, 10.78, 11.06, 0.034)
    return p


def facing_up(p, name, x0, x1, z0, z1, y):
    p.sheet([G(x0, y, z0), G(x1, y, z0), G(x1, y, z1), G(x0, y, z1)], name)


def fits(x, z, r=0.0):
    """Clear of the loose heaps, of where people come down and of the incinerator."""
    if ground.inside(x, z) < 0.15 or abs(x) < 4.3 + r and z > 10.6 - r:
        return False
    if any(math.hypot(x - X, z - Z) < w * 0.98 + r for X, Z, w, _ in ground.drifts()):
        return False
    return min(math.hypot(x - 12.4, z - 3.2), math.hypot(x + 12.4, z - 3.2)) > 1.5 + r


def slope(x, z, e=0.4):
    h = lambda a, b: float(ground.height(np.array([a]), np.array([b]))[0])
    return h(x, z), (h(x + e, z) - h(x - e, z)) / (2 * e), (h(x, z + e) - h(x, z - e)) / (2 * e)


# What is stuck in it: name, x (also at -x, turned about), z, how deep it sits, yaw, tilt, roll. None: that one only once.
STUCK = [('car', 7.7, 3.9, -0.15, 205, -34, 8, 1), ('fridge', 3.6, -7.6, -0.45, 160, -24, 14, 1), ('sofa', 13.7, -6.6, 0.0, 215, -12, 6, 1), ('bath', 5.9, -4.6, -0.10, 110, 10, 24, 1), ('piano', 18.6, 3.2, -0.2, 262, -10, 7, 1),
         ('washer', 11.3, 11.3, -0.2, 200, -18, 20, 1), ('barrel', 15.4, 5.3, -0.15, 0, 12, 10, 1), ('barrel', 15.9, 5.9, -0.2, 60, 78, 0, 1), ('trolley', 7.6, -7.2, -0.12, 70, 14, 26, 1), ('mattress', 2.6, -1.6, 0.18, 25, -42, 10, 1),
         ('pallet', 18.3, -7.7, 0.05, 40, -28, 12, 1), ('boat', 17.9, 12.6, -0.1, 225, -8, 26, 1), ('barrel', 5.6, -14.4, -0.1, 0, 20, -18, 1), ('fridge', 18.9, -12.8, -0.35, 300, 18, -20, 1), ('mattress', 11.9, -7.9, 0.2, 80, -30, 0, 1),
         ('washer', 2.1, -5.9, -0.25, 20, 14, -18, 1), ('pallet', 8.5, -3.0, 0.08, 10, -16, 6, 1), ('sofa', 1.7, 0.9, -0.12, 15, 26, -10, 0), ('trolley', -1.9, 1.9, -0.05, 230, 40, 18, 0)]


def stuck():
    make = dict(car=car, fridge=fridge, sofa=sofa, bath=bath, piano=piano, washer=washer, barrel=barrel, trolley=trolley, mattress=mattress, pallet=pallet, boat=boat)
    p, made = Piece('Stuck'), {}
    for name, x, z, y, yaw, tilt, roll, twice in STUCK:
        if name not in made:
            made[name] = make[name]().bake(rays=16, reach=0.5, strong=0.8)
        for s in ((1, -1) if twice else (1,)):
            h = float(ground.height(np.array([x * s]), np.array([z]))[0])
            tint = (1, 1, 1) if s > 0 else (u(0.75, 1.0), u(0.75, 1.0), u(0.75, 1.0))
            p.merge(made[name], place(x * s, h + y, z, yaw * s + (0 if s > 0 else u(-14, 14)), tilt, roll * s), part='Ground', tint=tint, dirt=0.12)
    return p


def pressed(n):
    """Hundreds of small things half sunk into the ground, the more the steeper."""
    kinds = scraps()
    names = list(kinds)
    w = np.array([kinds[k][1] for k in names]); w = w / w.sum()
    for k in names:
        kinds[k][0].bake(rays=12, reach=0.2, strong=0.6)
    p, count, tries = Piece('Pressed'), 0, 0
    while count < n and tries < n * 30:
        tries += 1
        x, z = u(-HX, HX), u(-HZ, HZ)
        if not fits(x, z, 0.12):
            continue
        h, dx, dz = slope(x, z)
        steep = math.hypot(dx, dz)
        if u(0, 1) > 0.42 + steep * 0.7:
            continue
        name = names[rnd.choice(len(names), p=w)]
        flat = name in ('card', 'news', 'pizza', 'rag', 'sheet', 'book', 'cushion', 'plank', 'plank2')
        up = Vector(G(-dx, 1, -dz)).normalized()
        lean = kit.turn(u(-22, 22), u(-22, 22), 0) if flat else kit.turn(u(-70, 70), u(-70, 70), 0)
        m = Matrix.Translation(G(x, h + (0.02 if flat else u(-0.05, 0.04)), z)) @ up.to_track_quat('Z', 'Y').to_matrix().to_4x4() @ kit.turn(0, 0, u(0, 360)) @ lean @ kit.scale(u(0.85, 1.25))
        t = u(0.72, 1.02)
        p.merge(kinds[name][0], m, part='Ground', tint=(t * u(0.94, 1.05), t, t * u(0.92, 1.04)), dirt=u(0.10, 0.45))
        count += 1
    return p


# ---------------------------------------------------------------- round it

def around(inset=0.0, n=9):
    """The walls' line, anticlockwise from above in the game's x and z, and how far along each spot is."""
    pts = []
    for cx, cz, a0 in ((HX - R, HZ - R, 0), (-(HX - R), HZ - R, 90), (-(HX - R), -(HZ - R), 180), (HX - R, -(HZ - R), 270)):
        for i in range(n):
            a = math.radians(a0 + 90 * i / (n - 1))
            pts.append((cx + math.cos(a) * (R - inset), cz + math.sin(a) * (R - inset)))
    return pts


def walls():
    p = Piece('Walls')
    p.part = 'Walls'
    ring = around()
    n = len(ring)
    # More spots along the straight stretches, for stains.
    fine = []
    for i in range(n):
        a, c = Vector(ring[i]), Vector(ring[(i + 1) % n])
        k = max(1, int((c - a).length / 1.0))
        fine += [a + (c - a) * j / k for j in range(k)]
    n = len(fine)
    ys = [-0.5, 0.4, 1.2, 2.2, 3.4, 4.7, 5.9, WALL]

    def paint(v):
        drip = max(0, rough((v.x * 1.6, v.y * 1.6, v.z * 0.12), 1.0, 5)) * max(0.0, v.z / WALL) ** 0.6
        low = max(0, 1 - v.z / 3.2) * 0.75
        c = mix('#8d8f8b', '#5d5a4e', min(1, 0.9 * drip + 0.25 + 0.4 * rough(v, 2.5, 6)))
        return mix(c, '#4b4a34', low)
    verts = [G(q.x, y, q.y) for y in ys for q in fine]
    faces = [(k * n + i, k * n + n + i, k * n + n + (i + 1) % n, k * n + (i + 1) % n) for k in range(len(ys) - 1) for i in range(n)]
    p.mesh(verts, faces, 'Stone', paint, smooth=30)
    # the top edge: a kerb with yellow and black on it
    for inset, y0, y1, d in ((0.0, WALL, WALL + 0.28, 0.55),):
        inner, outer = [Vector(q) for q in around(0.10)], [Vector(q) for q in around(-d)]
        m = len(inner)
        v = [G(q.x, y0 - 0.12, q.y) for q in inner] + [G(q.x, y1, q.y) for q in inner] + [G(q.x, y1, q.y) for q in outer] + [G(q.x, y0 - 0.5, q.y) for q in outer]
        f = [(k * m + i, k * m + m + i, k * m + m + (i + 1) % m, k * m + (i + 1) % m) for k in range(3) for i in range(m)]
        p.mesh(v, f, 'Stone', '#9b9a90', smooth=30)
        p.mesh([G(q.x, y0 - 0.12, q.y) for q in inner] + [G(q.x, y0 - 0.12, q.y) for q in ring_vec(ring)], [(i, (i + 1) % m, m + (i + 1) % m, m + i) for i in range(m)], 'Stone', '#6d6c64', smooth=30)
    u0, v0, u1, v1 = spot('hazard')
    s = 0
    for i in range(len(ring)):
        a, c = Vector(around(0.108)[i]), Vector(around(0.108)[(i + 1) % len(ring)])
        l, w = (c - a).length, 2.4
        k = max(1, round(l / w))
        for j in range(k):
            q, r_ = a + (c - a) * j / k, a + (c - a) * (j + 1) / k
            t = min(1, l / k / w)
            p.quad([G(q.x, WALL - 0.10, q.y), G(r_.x, WALL - 0.10, r_.y), G(r_.x, WALL + 0.26, r_.y), G(q.x, WALL + 0.26, q.y)][::-1], 'Print', '#ffffff', uv=(u0, v0, u0 + (u1 - u0) * t, v1))
    # joints between the slabs, and rust that ran down from the bolts
    for i in range(n):
        q, r_ = fine[i], fine[(i + 1) % n]
        d = (r_ - q).normalized()
        if i % 4 == 0 and not (abs(q.x) < 3.4 and q.y > 0):
            inn = Vector((-d.y, d.x)) * 0.012
            p.quad([G(q.x + inn.x - d.x * 0.03, 0, q.y + inn.y - d.y * 0.03), G(q.x + inn.x + d.x * 0.03, 0, q.y + inn.y + d.y * 0.03), G(q.x + inn.x + d.x * 0.03, WALL - 0.13, q.y + inn.y + d.y * 0.03), G(q.x + inn.x - d.x * 0.03, WALL - 0.13, q.y + inn.y - d.y * 0.03)][::-1], 'Stone', '#4a4944')
    # signs
    def hang(name, x, y, z, w, h, way, lean=0):
        """way: which way the sign looks (game yaw)."""
        a = math.radians(way)
        f, r_ = Vector((math.sin(a), math.cos(a))), Vector((-math.cos(a), math.sin(a)))
        c = lambda i, j, o: G(x + r_.x * i + f.x * o, y + j + i * lean, z + r_.y * i + f.y * o)
        q = [(-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2)]
        p.quad([c(i, j, 0.09) for i, j in q], 'Metal', IRON); p.sheet([c(i * 0.97, j * 0.96, 0.10) for i, j in q], name)
        for (i, j), (k, l) in zip(q, q[1:] + q[:1]):
            p.quad([c(i, j, 0.0), c(k, l, 0.0), c(k, l, 0.09), c(i, j, 0.09)], 'Metal', IRON)
    for s in (-1, 1):
        hang('deep', 8.6 * s, 4.3, HZ, 2.2, 1.62, 180, 0.03 * s); hang('nodive', 12.2 * s, 4.6, HZ, 1.3, 1.3, 180)
        hang('nodive', 7.5 * s, 4.7, -HZ, 1.3, 1.3, 0); hang('deep', HX * s, 4.3, -5.5, 2.2, 1.62, -90 * s)
        # rungs that nobody can reach
        for i in range(9):
            y = 2.9 + i * 0.42
            p.tube([G(17.0 * s - 0.22, y, HZ - 0.02 - 0.0), G(17.0 * s - 0.22, y, HZ - 0.16), G(17.0 * s + 0.22, y, HZ - 0.16), G(17.0 * s + 0.22, y, HZ - 0.02)], 0.018, 'Rust', '#8a5a40', seg=5) if abs(17.0) < HX - R else None
    hang('tip', 0, 4.9, -HZ, 5.6, 1.28, 0)
    return p


def ring_vec(r):
    return [Vector(q) for q in r]


def gull():
    """Looks along +z. The wings turn at the shoulders."""
    p = Piece('Gull')
    p.part = 'Bird'
    p.soft([((0, 0, 0), (0.09, 0.08, 0.21)), ((0, 0.05, 0.20), (0.06, 0.06, 0.07)), ((0, 0.01, -0.22), (0.05, 0.025, 0.10))], 'Cloth', '#e8e9e6', voxel=0.02, faces=260)
    p.lathe([(0.02, 0), (0.014, 0.05), (0, 0.08)], 'Plain', '#d99a2c', c=G(0, 0.045, 0.255), rot=(90, 0, 0), seg=8)
    for s in (-1, 1):
        p.ball(G(0.045 * s, 0.07, 0.235), 0.011, 'Plain', BLACK, seg=6)
        p.part = 'WingR' if s > 0 else 'WingL'; p.pivots[p.part] = G(0.06 * s, 0.03, 0.02)
        pts = [(0.05, 0.03, 0.12, -0.10), (0.30, 0.06, 0.15, -0.07), (0.55, 0.06, 0.07, -0.10), (0.78, 0.04, -0.10, -0.17)]
        v = [G(x * s, y, z) for x, y, a, b_ in pts for z in (a, b_)]
        f = [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(3)]
        c = lambda q: mix('#a9b0b4', '#2c2e31', max(0, (abs(q.x) - 0.6) * 8))
        for flip in (0, 1):
            p.mesh([q + Vector((0, 0, 0.006 * (1 if flip else -1))) for q in v], [tuple(reversed(q)) if flip else q for q in f], 'Cloth', c, smooth=60)
        p.part = 'Bird'
    return p.bake(rays=14, reach=0.2, strong=0.4)


def truck(side):
    """The back of a dustcart that hangs over the edge, tipped up. The players start in its mouth."""
    p = Piece('Truck')
    c = lambda v: mix('#6a8a5c' if side > 0 else '#5c7f8a', RUST, max(0, min(1, 0.15 + 0.9 * rough(v, 0.7, 4))))
    m = lambda x, y, z: G(side * (HX + x), WALL + y, 2.6 + z)
    v = [m(x, y, z) for z in (-1.15, 1.15) for x, y in ((-0.35, 0.30), (3.6, 1.7), (3.6, 4.6), (0.4, 3.3))]
    walls_ = [(0, 1, 2, 3), (4, 7, 6, 5), (3, 2, 6, 7), (1, 5, 6, 2), (0, 4, 5, 1)]
    if side < 0:
        walls_ = [tuple(reversed(f)) for f in walls_]
    inner = [(Vector(q)) for q in v]
    p.mesh(v, walls_, 'Rust', c, smooth=1, gloss=0.4)
    p.mesh([m(x, y, z * 0.95) for z in (-1.15, 1.15) for x, y in ((-0.35, 0.36), (3.5, 1.76), (3.5, 4.5), (0.42, 3.2))], [tuple(reversed(f)) for f in walls_], 'Rust', '#4a4640', smooth=1)
    for z in (-1.15, 1.15):
        p.tube([m(-0.35, 0.3, z), m(0.4, 3.3, z)], 0.09, 'Metal', '#8d969a', seg=8)
        p.tube([m(0.6, -0.1, z * 0.7), m(2.6, 1.4, z * 0.7)], 0.10, 'Metal', IRON, seg=8)
        p.cyl(m(0.9, 0.05, z * 0.9), 0.5, 0.4, 'Rubber', '#26272a', seg=18, rot=(90, 0, 0), bevel=0.04)
    p.tube([m(0.4, 3.3, -1.15), m(0.4, 3.3, 1.15)], 0.09, 'Metal', '#8d969a', seg=8); p.tube([m(-0.35, 0.3, -1.2), m(-0.35, 0.3, 1.2)], 0.10, 'Metal', '#8d969a', seg=8)
    q = [m(-0.02, 1.62, 1.18 * s) for s in (-1, 1)]
    return p


def skyline():
    """What sticks out above the walls: a crane over the pit, masts with lights, gulls' favourite chimneys, more rubbish."""
    p = Piece('Skyline')
    p.part = 'Skyline'
    steel = '#c08a2e'
    lattice(p, (-26, 13.6, 7.5), (26, 13.6, 7.5), 0.8, steel, 26)
    for x in (-24.5, 24.5):
        for z in (6.2, 8.8):
            lattice(p, (x, 0, z), (x, 13.4, 7.5), 0.5, steel, 9)
    # the trolley with its claw
    p.box(G(-6.4, 13.0, 7.5), (1.5, 1.2, 0.5), 'Metal', IRON, bevel=0.05, seg=1)
    for z in (-0.25, 0.25):
        p.tube([G(-6.4, 12.8, 7.5 + z), G(-6.4, 10.6, 7.5 + z * 0.6)], 0.025, 'Metal', BLACK, seg=5)
    p.cyl(G(-6.4, 10.4, 7.5), 0.35, 0.5, 'Metal', IRON, seg=12, bevel=0.04)
    for i in range(5):
        a = i * 1.2566
        c, s = math.cos(a), math.sin(a)
        p.tube([G(-6.4 + c * 0.25, 10.2, 7.5 + s * 0.25), G(-6.4 + c * 0.95, 9.75, 7.5 + s * 0.95), G(-6.4 + c * 0.9, 9.1, 7.5 + s * 0.9), G(-6.4 + c * 0.3, 8.6, 7.5 + s * 0.3)], [0.12, 0.14, 0.11, 0.02], 'Rust', '#8a5a3c', seg=6, smooth_path=3)
    # masts
    for x, z in ((-19.5, 18.5), (19.5, 18.5), (-19.5, -18.5), (19.5, -18.5)):
        lattice(p, (x, 4, z), (x, 14.5, z), 0.45, '#7d868a', 9)
        d = Vector((-x, -z)).normalized()
        for k in (-1, 0, 1):
            c = Vector((x - d.y * k * 0.75, z + d.x * k * 0.75))
            yaw = math.degrees(math.atan2(d.x, d.y))
            p.box(G(c.x, 14.8, c.y), (0.62, 0.3, 0.5), 'Metal', IRON, bevel=0.03, seg=1, rot=(25, 0, -yaw + 180))
    # far away: chimneys, sheds and hills of rubbish, already grey with haze
    for x, z, h, r in ((-60, 70, 34, 2.6), (-52, 76, 28, 2.4), (48, 82, 40, 3.0), (80, -30, 30, 2.6), (-78, -46, 26, 2.2)):
        p.lathe([(r, 0), (r * 0.7, h), (r * 0.75, h), (r * 0.75, h + 1), (0, h + 1)], 'Stone', '#a99c94', c=G(x, 0, z), seg=14)
    for i in range(26):
        a = i / 26 * 2 * math.pi + u(-0.1, 0.1)
        d, h, w = u(75, 110), u(9, 20), u(14, 30)
        c = (math.cos(a) * d * 1.15, math.sin(a) * d)
        r = np.random.RandomState(i)
        prof = [(w, 0), (w * 0.8, h * 0.45), (w * 0.45, h * 0.85), (w * 0.2, h), (0, h * 1.02)]
        p.lathe(prof, 'Stone', mix('#6e6459', '#857866', u(0, 1)), c=G(c[0], 0, c[1]), seg=12, wave=lambda t, q, r0=u(0, 6): 1 + 0.2 * math.sin(t * 3 + r0) + 0.1 * math.sin(t * 7 + r0), smooth=80)
    return p


def lattice(p, a, b_, w, col, n):
    """A beam of thin bars."""
    a, b_ = Vector(a), Vector(b_)
    d = (b_ - a).normalized()
    s = d.cross(Vector((0, 1, 0)) if abs(d.y) < 0.9 else Vector((0, 0, 1))).normalized()
    t = d.cross(s)
    legs = [(s * i + t * j) * w / 2 for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    for l in legs:
        p.tube([G(*(a + l)), G(*(b_ + l))], w * 0.075, 'Metal', col, seg=4)
    for i in range(n):
        q, r_ = a + (b_ - a) * i / n, a + (b_ - a) * (i + 1) / n
        for k in range(4):
            l, m = legs[k], legs[(k + 1) % 4]
            p.tube([G(*(q + (l if i % 2 else m))), G(*(r_ + (m if i % 2 else l)))], w * 0.045, 'Metal', col, seg=3, caps=False)


# ---------------------------------------------------------------- the lot

def split(p, name, nx=4, nz=3):
    """Cut into tiles, so that what is behind the camera isn't drawn."""
    tiles = {}
    for (part, mat), b in p.bins.items():
        g, i = p.gloss[(part, mat)], 0
        for f, s in zip(b['f'], b['s']):
            c = sum((Vector(b['v'][j]) for j in f), Vector()) / len(f)
            x, z = -c.x, -c.y
            key = (min(nx - 1, max(0, int((x + HX) / (2 * HX) * nx))), min(nz - 1, max(0, int((z + HZ) / (2 * HZ) * nz))))
            t = tiles.setdefault(key, {}).setdefault(mat, dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[], ix={}))
            ids = []
            for k, j in enumerate(f):
                if j not in t['ix']:
                    t['ix'][j] = len(t['v']); t['v'].append(b['v'][j])
                ids.append(t['ix'][j])
                t['uv'].append(b['uv'][i + k]); t['c'].append(b['c'][i + k]); t['g'].append(g[i + k])
            t['f'].append(ids); t['s'].append(s)
            for a, q in zip(f, f[1:] + f[:1]):
                if (min(a, q), max(a, q)) in b['e']:
                    x_, y_ = t['ix'][a], t['ix'][q]
                    t['e'].add((min(x_, y_), max(x_, y_)))
            i += len(f)
    out = Piece(p.name)
    for (i, j), mats in tiles.items():
        for mat, t in mats.items():
            t.pop('ix'); g = t.pop('g')
            out.bins[(f'{name}{i}{j}', mat)] = dict(t, g=[])
            out.gloss[(f'{name}{i}{j}', mat)] = g
    return out


def measure(models, path, cell=0.25):
    """The highest thing at every spot, as the rules feel it."""
    v, f = [], []
    for p in models:
        for b in p.bins.values():
            n = len(v)
            v += b['v']; f += [[i + n for i in q] for q in b['f']]
    tree = BVHTree.FromPolygons(v, f)
    xs, zs = np.arange(-22, 22.01, cell), np.arange(-17, 17.01, cell)
    up = np.zeros((len(zs), len(xs)))
    for j, z in enumerate(zs):
        for i, x in enumerate(xs):
            best = []
            for dx, dz in ((0, 0), (0.08, 0.05), (-0.07, 0.07), (0.05, -0.08), (-0.06, -0.06)):
                hit = tree.ray_cast(G(x + dx, 12, z + dz), Vector((0, 0, -1)))
                if hit[0] is not None:
                    best.append(hit[0].z)
            up[j, i] = np.mean(sorted(best)[1:]) if best else float(ground.height(np.array([x]), np.array([z]))[0])
    ground.save(path, up, xs[0], zs[0], cell)
    return up


def build(small=3300):
    """The pit's floor (in tiles), and everything round it."""
    floor, big, little = terrain(), stuck(), pressed(small)
    floor.bake((big,), rays=24, reach=1.8, strong=0.9)
    big.bake((floor,), rays=16, reach=1.2, strong=0.75)
    whole = Piece('Pit')
    little.bake((floor, big), rays=12, reach=0.45, strong=0.8)
    for p in (floor, big, little):
        whole.merge(p, Matrix.Identity(4), part='Ground')
    return whole, (floor, big, little)


def rim(floor):
    p = walls()
    p.bake((floor,), rays=20, reach=2.2, strong=0.8)
    for s in (-1, 1):
        t = truck(s)
        t.bake(rays=16, reach=1.6, strong=0.8)
        p.merge(t, Matrix.Identity(4), part='Walls')
    return p


def look(what='all', *_):
    if what == 'big':
        obs = []
        for i, make in enumerate((car, fridge, washer, sofa, bath, mattress, barrel, trolley, pallet, piano, boat)):
            p = make().bake(rays=12, reach=0.5, strong=0.8)
            print(p.name, p.faces())
            root, made = p.objects(show=True)
            root.location = (i % 4 * 2.6, -(i // 4) * 3.2, 0); root.rotation_euler = (0, 0, 0.5)
            obs += made
        bpy.context.view_layer.update()
        kit.picture(os.path.join(WORK, 'big.png'), obs, size=(1500, 1100), view=(0, -1, 0.7), samples=14, far=14, lens=50, world=0.8)
        return
    whole, parts = build(700 if what == 'quick' else 3300)
    r, sky = rim(parts[0]), skyline()
    print('floor', whole.faces(), 'rim', r.faces(), 'sky', sky.faces())
    import furnace
    obs = [o for p in (whole, r, sky, furnace.furnace()) for o in p.objects(show=True)[1]]
    import mathutils
    for name, eye, to, lens in (('pitA', (-12.4, 2.4, 3.2), (0, 2.6, -1.5), 22), ('pitB', (-19, 10, -13), (3, 0, 3), 22), ('pitC', (3, 2.2, 7.5), (-1, 2.0, 15), 24)):
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); cam.data.lens = lens
        cam.location = G(*eye); cam.rotation_euler = (G(*to) - G(*eye)).to_track_quat('-Z', 'Y').to_euler()
        bpy.context.scene.collection.objects.link(cam)
        if name == 'pitA':
            L = bpy.data.lights.new('sun', 'SUN'); L.energy = 5; L.color = (1, 0.84, 0.64); L.angle = 0.03
            o = bpy.data.objects.new('sun', L); o.rotation_euler = (-G(-0.62, 0.55, -0.45)).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o)
        kit.render(os.path.join(WORK, name + '.png'), cam, (1280, 720), 12, (0.42, 0.52, 0.62))
