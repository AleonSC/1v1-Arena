"""The garden on a summer afternoon: BUZZ_MAP=Garden. See README.md, and Sim/Garden.cs for the way through it and what moves.

    BUZZ_MAP=Garden python3 garden.py leaves     Garden/Twig.png: grass, apple leaves, a vegetable's leaf and a white flower, cut out
"""
import sys
from base import *
from packs import pack

DAY = True
SUN, SHADE = (-0.42, -0.55, 0.74), (0.42, 0.50, 0.66)   # towards the sun; and what is left of a leaf's colour where it can't be seen from
PAGE = {'Sky': 0, 'Yonder': 0, 'Ground': 0, 'Fence': 0, 'Wall': 1, 'Patio': 1, 'Pipe': 1, 'Glasshouse': 1, 'Beds': 2, 'Tree': 2, 'Toys': 0, 'Grill': 2, 'Washing': 2, 'Pond': 0, 'Log': 2, 'Mill': 2, 'Table': 1, 'Grass': 0}
PLACES = ('Patio 5', 'Pipe 5', 'Herbs 14', 'Greenhouse 14', 'Roof 8', 'Beds 24', 'Tree 20', 'Crown 14', 'Lawn 12', 'Washing 8', 'Pond 11', 'Mill 8')
GRASS, APPLE, LEAF, DAISY = (0, 0, 0.5, 0.5), (0.5, 0, 1, 0.5), (0, 0.5, 0.5, 1), (0.5, 0.5, 1, 1)
POND, WATER = (19.5, 10.4, 10.5, 6.6), -0.35            # middle and half axes; how high the water stands
WHITE, TERRA = '#ece8dc', '#b5613c'


def sky(sc, fire):
    if fire: return
    l = bpy.data.lights.new('Sun', 'SUN'); l.energy, l.angle, l.color = 5.6, math.radians(1.6), (1.0, 0.86, 0.66); o = bpy.data.objects.new('Sun', l)
    o.rotation_euler = (AROUND.to_3x3() @ Vector(SUN)).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o); o.visible_glossy = o.visible_camera = False
    b = sc.world.node_tree.nodes['Background']; b.inputs[0].default_value = (0.42, 0.64, 1.0, 1); b.inputs[1].default_value = 0.95


def lift(a):
    b = np.maximum(a @ np.array((0.30, 0.55, 0.15), np.float32), 1e-6)[..., None]; up = 1.12 * (b + 0.002) ** 0.86; return (a * 0.86 + b * 0.14) * (up / (1 + 0.38 * np.maximum(up - 0.8, 0)) / b)


def put(m, name, x, y, z=0.0, rot=0.0, size=10.0, tilt=(0, 0), **k): m.join(pack(name, size, **k), at((x, y, z), (*tilt, rot)))


def clear_(p, r=0.5, room=0.75): return near(p, r) > room


def hollow(m, pts, ro, ri, mat, col, inner=None, seg=30, steps=5, rough=0.0, seed=1, ends=None, **k):
    """A pipe one can fly through."""
    from mathutils import noise as nz
    pts, _ = kit.spline([Vector(p) for p in pts], [1.0] * len(pts), steps); n = len(pts) - 1
    ways = [(pts[min(i + 1, n)] - pts[max(i - 1, 0)]).normalized() for i in range(n + 1)]
    def spot_(u, v, r):
        i = min(n, int(round(v * n))); d = ways[i]; s = d.cross(Vector((0, 0, 1))).normalized(); w = s.cross(d); a = u * 2 * math.pi; q = s * math.cos(a) + w * math.sin(a)
        return tuple(pts[i] + q * r * (1 + rough * nz.noise(q * 2.2 + Vector((v * n * 0.35, seed, 0)))))
    for r, c, out in ((ro, col, 1), (ri, inner or col, -1)):
        bm = bmesh.new(); rings = [[bm.verts.new(spot_(u / seg, i / n, r)) for u in range(seg)] for i in range(n + 1)]
        for i, (a, b) in enumerate(zip(rings, rings[1:])):
            for j in range(seg):
                f = bm.faces.new((a[j], a[(j + 1) % seg], b[(j + 1) % seg], b[j])); f.normal_update()
                if f.normal.dot(f.calc_center_median() - (pts[i] + pts[i + 1]) / 2) * out < 0: f.normal_flip()
        m.add(bm, mat, c, None, smooth=60, **k)
    for e, i in ((0, 0), (1, n)):
        d = ways[i] * (-1 if e == 0 else 1); s = [(spot_(u / seg, e, ro), spot_(u / seg, e, ri)) for u in range(seg)]
        bm = bmesh.new(); r = [[bm.verts.new(p[q]) for p in s] for q in (0, 1)]
        for j in range(seg): bm.faces.new((r[0][j], r[0][(j + 1) % seg], r[1][(j + 1) % seg], r[1][j]))
        bm.normal_update()
        if sum((f.normal.dot(d) for f in bm.faces)) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        m.add(bm, mat, ends or col, None, smooth=20, **k)


def tuft(m, r, x, y, z, size, col=None, cell=GRASS):
    c = col or shade((0.93, 1.0, 0.80), r.uniform(0.72, 1.0)); a = r.uniform(0, 180)
    for q in (a, a + 90 + r.uniform(-20, 20)):
        q = math.radians(q); lean = Vector((r.uniform(-0.25, 0.25), r.uniform(-0.25, 0.25), 1)); m.card((x, y, z - 0.03), lean, (math.cos(q), math.sin(q), 0), (size, size * 1.05), 'Twig', c, cell)


# ---------------------------------------------------------------- what is round the garden

def Sky(m, R=150):
    m.part = 'Sky'; from mathutils import noise as nz; c = Vector((55, 31, -6)); bm = bmesh.new(); tints = []; N, K = 96, 30; rows = []
    for j in range(K + 1):
        e = math.radians(-3 + 93 * (j / K) ** 1.15); rows.append([bm.verts.new(c + Vector((math.cos(i * 2 * math.pi / N) * math.cos(e), math.sin(i * 2 * math.pi / N) * math.cos(e), math.sin(e))) * R) for i in range(N)])
    for a, b in zip(rows, rows[1:]):
        for i in range(N):
            f = bm.faces.new((a[i], b[i], b[(i + 1) % N], a[(i + 1) % N]))
    layer = {}
    def colour(p):
        d = (p - c).normalized(); h = max(0.0, d.z); low, high = Vector((0.93, 0.86, 0.72)), Vector((0.24, 0.52, 0.86)); k = ramp(0.0, 0.62, h) ** 0.6; col = low.lerp(high, k)
        q = Vector((d.x, d.y, 0)) / (h + 0.16) * 1.05; n = nz.noise(q * 1.1) * 0.6 + nz.noise(q * 2.7) * 0.3 + nz.noise(q * 6.1) * 0.14; w = ramp(0.06, 0.34, n) * ramp(0.02, 0.12, h); lit = 0.80 + 0.2 * ramp(-0.1, 0.4, nz.noise(q * 2.7 + Vector((0.12, 0.16, 0))) - n + 0.3)
        col = col.lerp(Vector((1.0, 0.97, 0.92)) * lit, w * 0.92); s = max(0.0, d.dot(Vector(SUN).normalized())); return col.lerp(Vector((1, 0.97, 0.86)), min(1.0, s ** 40 * 0.9 + s ** 6 * 0.25))
    out = m.bins.setdefault(('Sky', 'Glow'), dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[])); bm.verts.index_update(); base_ = len(out['v'])
    cols = [colour(v.co) for v in bm.verts]; out['v'].extend(tuple(m.place @ v.co) for v in bm.verts)
    for f in bm.faces: out['f'].append([v.index + base_ for v in f.verts]); out['s'].append(True); out['uv'].extend([(0, 0)] * 4); out['c'].extend((*[min(1, max(0, q)) for q in cols[v.index]], 1.0) for v in f.verts)
    bm.free()


def Yonder(m):
    """Over the fence: the neighbours' trees, and a roof or two."""
    m.part = 'Yonder'; r = np.random.default_rng(3)
    m.box((55, 31, -2.3), (420, 420, 0.4), 'Toy', '#5d8a3e', alpha=MATT)
    for i in range(46):
        a = i / 46 * 2 * math.pi + r.uniform(-0.05, 0.05); d = r.uniform(1.0, 1.35); x, y = 55 + math.cos(a) * 88 * d, 31 + math.sin(a) * 66 * d
        if y > 66 and x < 86: continue
        h = r.uniform(16, 30); g = ['#4c7a35', '#5b8a3c', '#3f6b34', '#6d9742'][int(r.integers(4))]
        for _ in range(7): q = r.normal(0, 1, 3); q /= np.linalg.norm(q); m.toy('ball', (x + q[0] * 4.2, y + q[1] * 4.2, h + q[2] * 4), tuple(r.uniform(4.0, 7.2, 3)), 'Toy', shade(g, r.uniform(0.85, 1.12)), seg=9, fin=MATT)
        m.cyl((x, y, h / 2 - 2), 1.1, h, 'Rough', '#6a5240', seg=8)
    for x, y, c, t in ((-34, 18, '#d9c9ac', '#8c4a34'), (142, 40, '#c9b9a4', '#5a5c66'), (60, -42, '#e4d6bc', '#94503a')):
        m.box((x, y, 14), (34, 26, 32), 'Plaster', c); m.slab([(-15, 0), (15, 0), (0, 13)], 38, 'Toy', t, at((x - 19, y, 30), (90, 0, 90)), alpha=MATT)
        for i in range(3):
            for w in (-1, 1): m.box((x - 10 + i * 10, y + w * 13.1, 20), (5, 0.3, 7), 'Toy', '#33485c', alpha=CHINA)


def Fence(m):
    m.part = 'Fence'; r = np.random.default_rng(5)
    def run(a, b, h):
        a, b = Vector((*a, 0)), Vector((*b, 0)); d = (b - a).normalized(); L = (b - a).length; s = 0.0; q = math.degrees(math.atan2(d.y, d.x)); n = d.cross(Vector((0, 0, 1)))
        while s < L:
            w = r.uniform(1.25, 1.65); p = a + d * (s + w / 2); t = h + r.uniform(-0.25, 0.25); c = shade('#a9764a', r.uniform(0.80, 1.12))
            m.slab([(-w / 2, 0), (w / 2, 0), (w / 2, t - 0.6), (0, t), (-w / 2, t - 0.6)], 0.22, 'Rough', c, at(p - n * -0.11, (90, 0, q))); s += w + 0.12
        for z in (3.2, h - 3.6): m.box(tuple((a + b) / 2 + n * 0.35 + Vector((0, 0, z))), (L, 0.5, 0.9), 'Rough', '#8e6240', rot=(0, 0, q), bevel=0.05, seg=1)
        for i in range(int(L // 18) + 1): p = a + d * min(L, i * 18.0) + n * 0.7; m.box((p.x, p.y, h / 2), (1.0, 1.0, h + 0.8), 'Rough', '#80573a', rot=(0, 0, q), bevel=0.08, seg=1)
    run((0, 61.5), (0, 0), 16.5); run((0, 0), (110, 0), 16.5); run((110, 0), (110, 61.5), 16.5); run((110, 61.5), (76, 61.5), 16.5)
    put(m, 'farm_tool_trellis', 30, 0.9, 0, 180, 8.5); put(m, 'farm_tool_trellis', 0.9, 8, 0, 90, 8.5); put(m, 'farm_tool_rake', 44, 1.0, 0, 0, 9, tilt=(-7, 0)); put(m, 'farm_tool_spade', 47, 1.0, 0, 10, 9, tilt=(-7, 0))
    for i in range(9): x = 50 + i * 6.4 + r.uniform(-1, 1); (x < 74) and put(m, ('bush_round', 'bush_flower', 'bush_wide')[i % 3], x, 4.0 + r.uniform(-0.6, 0.6), 0, r.uniform(0, 360), r.uniform(5.5, 8.0), bevel=0, smooth=75)
    put(m, 'farm_building_beehive_box', 104.5, 8.5, 0, 150, 9); put(m, 'farm_building_doghouse', 6.5, 55.5, 0, 90, 7.5)


def Ground(m):
    m.part = 'Ground'; from mathutils import noise as nz; bm = bmesh.new(); xs, ys = np.linspace(-1, 111, 113), np.linspace(-1, 62, 64); g = {}
    def deep(x, y): e = math.hypot((x - POND[0]) / POND[2], (y - POND[1]) / POND[3]); return -1.9 * (1 - ramp(0.72, 1.06, e))
    def z(x, y): return deep(x, y) + (nz.noise(Vector((x * 0.11, y * 0.11, 2))) * 0.35 + nz.noise(Vector((x * 0.5, y * 0.5, 5))) * 0.07 if y < 48 else 0) - 0.02
    for i, x in enumerate(xs):
        for j, y in enumerate(ys): g[i, j] = bm.verts.new((x, y, z(x, y)))
    for i in range(len(xs) - 1):
        for j in range(len(ys) - 1): bm.faces.new((g[i, j], g[i + 1, j], g[i + 1, j + 1], g[i, j + 1]))
    soil = lambda x, y: (56 < x < 81 and y > 54.6) or (76 < x < 104 and 4 < y < 27)
    earth = bm.copy()
    for q, want in ((bm, False), (earth, True)): bmesh.ops.delete(q, geom=[f for f in q.faces if (soil(*f.calc_center_median()[:2]) or f.calc_center_median().z < -0.6) != want], context='FACES')
    def paint(p):
        x, y = -p.x, -p.y; n = nz.noise(Vector((x * 0.3, y * 0.3, 1))) * 0.5 + nz.noise(Vector((x * 1.3, y * 1.3, 7))) * 0.5
        return shade('#527d30', (1 + 0.24 * n) * (1.06 if int((x + 2) // 4.6) % 2 else 0.94))
    m.add(bm, 'Lawn', '#ffffff', None, smooth=80, paint=paint); m.add(earth, 'Ginger', '#ffffff', None, smooth=80, paint=lambda p: shade('#5a5a3a' if p.z < -0.5 else '#5d432c', 1 + 0.35 * nz.noise(Vector((p.x * 0.4, p.y * 0.4, 1)))))
    # Paving, with a step down to the lawn
    r = np.random.default_rng(8); m.box((36, 55.6, 0.0), (68, 12.4, 0.5), 'Slab', '#6a6458')
    for i in range(12):
        for j in range(3): m.box((5.0 + i * 5.6, 51.6 + j * 4.15, 0.24 + r.uniform(-0.02, 0.03)), (5.45, 4.0, 0.36), 'Slab', shade(['#b3aa98', '#a69c8a', '#bdb29c'][int(r.integers(3))], r.uniform(0.9, 1.06)), bevel=0.07, seg=1, rot=(0, 0, r.uniform(-0.4, 0.4)))
    for i in range(6): put(m, 'boulder_flat', 72 + i * 4.3, 51.4 + (0.5 if i % 2 else -0.5), -1.2, r.uniform(0, 360), 3.3, bevel=0.06)


def Grass(m):
    """Blades wherever one flies low; further off the ground's own green will do."""
    m.part = 'Grass'; r = np.random.default_rng(9); low = LINE[LINE[:, 2] < 6.5]
    n = 0
    for _ in range(150000):
        q = low[int(r.integers(len(low)))]; a, d = r.uniform(0, 2 * math.pi), abs(r.normal(0, 4.2)); x, y = q[0] + math.cos(a) * d, q[1] + math.sin(a) * d
        if not (1 < x < 109 and 1.5 < y < 49.0) or n >= 5200: continue
        if math.hypot((x - POND[0]) / (POND[2] + 0.4), (y - POND[1]) / (POND[3] + 0.4)) < 1.05 or (75 < x < 105 and 4 < y < 28) or x > 80 or (31 < x < 46 and near((x, y, 1.5)) < 2.1): continue
        n += 1; tuft(m, r, x, y, 0.0, r.uniform(0.55, 1.0) if near((x, y, 0.6)) < 2.2 or r.random() < 0.7 else r.uniform(0.9, 1.5))
        if r.random() < 0.025 and near((x, y, 0.9)) > 0.9: m.wire([(x, y, 0), (x + 0.1, y, 0.85)], 0.025, 'Toy', '#5d9040', seg=4, alpha=MATT); m.card((x + 0.1, y - 0.4, 0.86), (0, 1, 0.15), (1, 0, 0), (0.8, 0.8), 'Twig', ['#ffffff', '#ffe070', '#ffffff'][n % 3], DAISY)
    for i in range(150):   # round the pond, by the wall and along the fence
        a = r.uniform(0, 2 * math.pi); x, y = POND[0] + math.cos(a) * (POND[2] + 0.2), POND[1] + math.sin(a) * (POND[3] + 0.2); s = r.uniform(1.6, 3.4)
        if near((x, y, 1.6), 1.0) > 0.7: tuft(m, r, x, y, -0.2, s, shade((0.80, 0.95, 0.62), r.uniform(0.8, 1.05)))
    for i in range(420):
        x, y = ((r.uniform(1, 109), r.uniform(1.0, 2.0)) if i % 3 else (r.uniform(1.0, 1.9), r.uniform(1, 48))) if i % 5 else (r.uniform(3, 70), 49.3)
        s = r.uniform(1.2, 2.6)
        if near((x, y, 1.2), 1.0) > 0.7: tuft(m, r, x, y, 0, s if i % 5 else s * 0.5)


# ---------------------------------------------------------------- the back of the house, and the terrace

def Wall(m):
    m.part = 'Wall'; y = 62.0; door, win, small = (40, 50, 0.4, 21), (12, 28, 9, 20), (58, 66, 11, 19)
    m.panel(-1, 76, 0, 34, y + 1.0, 2.0, 'Brick', '#c98a6a', holes=(door, win, small)); m.box((37, 60.6, 34.4), (80, 5.0, 0.8), 'Rough', '#e9e4d6', bevel=0.05); m.box((37, 58.5, 34.9), (80, 1.2, 1.2), 'Toy', '#d9d6cc', bevel=0.2, alpha=SATIN)
    m.slab([(-2, 0), (4, 0), (14, 11), (12, 12)], 80, 'Toy', '#8a4836', at((-3, 61, 35), (90, 0, 90)), alpha=MATT)
    for x0, x1, z0, z1 in (win, small):   # frames, a sill, and curtains in the dark behind
        w, h, cx, cz = x1 - x0, z1 - z0, (x0 + x1) / 2, (z0 + z1) / 2
        for a, b, s in (((x0 + 0.3, cz), None, (0.6, 0.7, h)), ((x1 - 0.3, cz), None, (0.6, 0.7, h)), ((cx, z0 + 0.3), None, (w, 0.7, 0.6)), ((cx, z1 - 0.3), None, (w, 0.7, 0.6)), ((cx, cz), None, (0.45, 0.6, h))): m.box((a[0], y + 0.8, a[1]), s, 'Toy', WHITE, bevel=0.05, alpha=SATIN)
        m.quad([(x0, y + 0.9, z0), (x1, y + 0.9, z0), (x1, y + 0.9, z1), (x0, y + 0.9, z1)], 'Glass', '#cfe4ee'); m.box((cx, y + 6, cz), (w + 4, 0.2, h + 4), 'Toy', '#2c2622', alpha=MATT); m.box((cx, y - 0.4, z0 - 0.3), (w + 1.4, 2.0, 0.6), 'Slab', '#d8d0bd', bevel=0.08)
        for s, e in ((x0 + 1.6, 1), (x1 - 1.6, -1)): m.cloth(lambda u, v, s=s: (s + (u - 0.5) * 3.2, y + 1.7 + 0.28 * math.sin(u * 26), z1 - v * h), 40, 4, 'Weave', '#d8b45a', thick=0.04)
    x0, x1, z0, z1 = door; m.box(((x0 + x1) / 2, y + 0.9, 10.7), (10, 0.5, 20.6), 'Toy', '#3f7f86', bevel=0.05, alpha=SATIN)
    for z, h in ((15.3, 8.2), (5.2, 6.4)): m.box((45, y + 0.6, z), (7, 0.16, h), 'Toy', '#33686f' if z < 9 else '#1d2c33', bevel=0.05, alpha=SATIN if z < 9 else CHINA)
    m.toy('ball', (48.6, y + 0.3, 9.6), 0.42, 'Toy', BRASS, seg=16, fin=GOLD); m.box((45, 60.6, 0.7), (11, 2.6, 0.9), 'Slab', '#c4baa6', bevel=0.1); m.box((45, 58.0, 0.52), (8, 3.4, 0.22), 'Weave', '#8a6a42', bevel=0.05)
    for s in (39.6, 50.4): m.box((s, y - 0.1, 10.7), (0.9, 0.6, 21.6), 'Toy', WHITE, bevel=0.06, alpha=SATIN)
    m.box((45, y - 0.1, 21.7), (11.8, 0.7, 1.0), 'Toy', WHITE, bevel=0.06, alpha=SATIN)
    # the lamp, the downpipe with its barrel, the tap with its hose
    m.box((53, y - 0.3, 17), (1.0, 0.5, 1.6), 'Toy', '#25282c', bevel=0.06, alpha=IRON); m.box((53, y - 1.6, 16.6), (1.5, 1.5, 2.1), 'Glass', '#fff0d0'); m.box((53, y - 1.6, 17.9), (1.9, 1.9, 0.3), 'Toy', '#25282c', bevel=0.05, alpha=IRON); m.ball((53, y - 1.6, 16.5), 0.4, 'Glow', '#ffdca0', seg=12, alpha=0)
    m.wire([(72, 58.8, 34.6), (72, 60.0, 32.8), (72, 61.4, 31.4), (72, 61.4, 9.0), (72, 60.4, 7.6)], 0.5, 'Toy', '#8d9094', seg=14, alpha=SATIN)
    m.lathe([(2.3, 0.3), (2.75, 2.4), (2.85, 4.2), (2.75, 6.0), (2.35, 7.8), (2.1, 7.8), (2.4, 6)], 'Grain', '#9a6a3f', c=(72, 58.8, 0), seg=26)
    for z in (1.5, 4.2, 6.8): m.toy('ring', (72, 58.8, z), 2.78 if z == 4.2 else 2.62, 0.09, 'Toy', '#5a5f66', seg=34, fin=IRON)
    m.toy('cyl', (72, 58.8, 7.3), 2.1, 0.1, 'Toy', '#1b2a2c', seg=26, fin=CHINA)
    m.toy('cyl', (34.6, y - 0.6, 5.0), 0.22, 1.4, 'Toy', BRASS, rot=(90, 0, 0), seg=12, fin=GOLD); m.toy('tube', [(34.6, y - 1.2, 5.0), (34.6, y - 1.7, 4.9), (34.6, y - 1.75, 4.2)], 0.22, 'Toy', BRASS, seg=10, fin=GOLD, smooth_path=3); m.toy('ring', (34.6, y - 0.8, 5.6), 0.42, 0.1, 'Toy', '#b3202a', seg=16)
    put(m, 'farm_tool_hose_reel', 33.4, 59.8, 0.42, 160, 6); put(m, 'farm_tool_birdhouse', 6, 59, 0.4, 175, 10)
    for x, c in ((56, '#f07aa0'), (68, '#ffd34d')):   # hanging baskets
        m.wire([(x, y, 24), (x, y - 2.6, 24.6), (x, y - 3.0, 23.6)], 0.09, 'Toy', '#25282c', seg=6, alpha=IRON); m.lathe([(0.5, 0), (1.5, 0.9), (1.8, 1.9), (1.5, 1.9)], 'Weave', '#7d5a36', c=(x, y - 3.0, 19.4), seg=18)
        r = np.random.default_rng(int(x))
        for i in range(60): a, d = r.uniform(0, 6.3), r.uniform(0.2, 2.2); p = (x + math.cos(a) * d, y - 3.0 + math.sin(a) * d, 21.2 + r.uniform(-0.8, 0.6) - max(0, d - 1.5)); m.card(p, r.normal(0, 1, 3) + (0, 0, 0.8), r.normal(0, 1, 3), (1.1, 1.1), 'Twig', c if i % 3 == 0 else shade((0.8, 1, 0.7), r.uniform(0.7, 1)), DAISY if i % 3 == 0 else LEAF)
        for i in range(3): a = i * 2.1; m.wire([(x + math.cos(a) * 1.7, y - 3 + math.sin(a) * 1.7, 21.2), (x, y - 3, 23.7)], 0.03, 'Toy', '#777777', seg=4, alpha=STEEL)


def pot(m, x, y, z, r, col=TERRA, soil=True):
    m.lathe([(r * 0.62, 0), (r * 0.82, r * 1.25), (r, r * 1.3), (r, r * 1.62), (r * 0.86, r * 1.62), (r * 0.80, r * 1.25)], 'Slab', col, c=(x, y, z), seg=22, caps=False)
    if soil: m.cyl((x, y, z + r * 1.36), r * 0.82, 0.05, 'Ginger', '#4a3322', seg=18)


def plant(m, r, x, y, z, high, wide, n, cell=LEAF, col=(0.85, 1.0, 0.75), size=1.4, flower=None, stalk=True):
    """A bushy thing: leaves round a stalk."""
    if stalk: m.wire([(x, y, z), (x + r.uniform(-0.1, 0.1) * wide, y + r.uniform(-0.1, 0.1) * wide, z + high)], 0.06, 'Toy', '#5f8a3c', seg=5, alpha=MATT)
    for i in range(n):
        t = (i + r.random()) / n; a = i * 2.4 + r.uniform(-0.4, 0.4); d = wide * (0.25 + 0.75 * math.sin(math.pi * min(1, 0.2 + t * 0.75))) * 0.35; p = (x + math.cos(a) * d * 0.4, y + math.sin(a) * d * 0.4, z + high * t)
        if not clear_(p, size, 0.1): continue
        m.card(p, (math.cos(a), math.sin(a), r.uniform(-0.1, 0.8)), (0, 0.2, 1), (size * r.uniform(0.8, 1.2), size * r.uniform(0.8, 1.1)), 'Twig', shade(col, r.uniform(0.7, 1.08)), cell)
        if flower and i % 4 == 0: q = Vector((math.cos(a), math.sin(a), 0.9)); m.card(Vector(p) + q * 0.4, q.cross(Vector((0.3, 0.1, 1))), q, (size * 0.8, size * 0.8), 'Twig', flower, DAISY)


def Patio(m):
    m.part = 'Patio'; r = np.random.default_rng(12); g = 0.42
    for x, y, s, c in ((36.5, 60.2, 1.7, TERRA), (39.0, 53.0, 1.3, '#8f9a78'), (36.0, 52.4, 1.9, TERRA), (43.5, 52.3, 1.5, '#c9a24a'), (52.8, 58.8, 1.7, '#5a7f9a'), (55.6, 59.6, 2.0, TERRA), (31.2, 53.0, 1.2, TERRA), (60.3, 59.6, 1.6, TERRA)):
        pot(m, x, y, g, s, c); plant(m, r, x, y, g + s * 1.3, s * 2.0, s * 3.4, 26, col=[(0.8, 1, 0.7), (0.95, 1.0, 0.7), (0.7, 0.95, 0.75)][int(r.integers(3))], size=s * 0.95, flower=['#ff6a5a', '#ffffff', '#ffb0d0', '#ffd860', None][int(r.integers(5))])
    pot(m, 47.6, 52.0, g, 1.5); m.lathe([(0.9, 0), (1.2, 1.9), (1.5, 1.95), (1.5, 2.4), (1.25, 2.4), (1.1, 1.9)], 'Slab', TERRA, c=(40.2, 59.6, g + 1.35), rot=(0, 96, 35), seg=22, caps=False)
    put(m, 'farm_tool_rubber_boots', 51.6, 60.6, g, -10, 7.5, smooth=70); put(m, 'farm_tool_watering_can', 35.0, 49.9, 0.42, 120, 8, smooth=70); put(m, 'farm_tool_gnome', 48.9, 50.9, g, 150, 7, smooth=60); put(m, 'farm_tool_gnome', 62.5, 50.4, 0, -30, 6, smooth=60); put(m, 'farm_tool_bucket_metal', 58.2, 50.2, 0, 0, 6, smooth=70)
    put(m, 'toy_car', 36.6, 58.8, g, 70, 7); put(m, 'toy_ball', 33.2, 51.4, g, 0, 7, smooth=80); put(m, 'dog_golden', 9.0, 53.6, g, 60, 6.5, bevel=0, smooth=70); put(m, 'farm_tool_wheelbarrow_red', 104.6, 35.6, 0, 200, 7.5)
    # Herbs either side of the way to the greenhouse
    for i in range(34):
        x, y = r.uniform(57, 80), r.uniform(54.9, 58.6) if i % 2 else r.uniform(46.6, 48.8)
        if not clear_((x, y, 3), 1.2, 0.3) or (x < 71 and y > 55 and i % 3): continue
        if i % 3 == 0:
            for _ in range(16): a, d = r.uniform(0, 6.3), r.uniform(0, 0.9); q = Vector((x + math.cos(a) * d, y + math.sin(a) * d, 0)); t = q + Vector((math.cos(a) * 0.5, math.sin(a) * 0.5, r.uniform(2.6, 4.0))); m.wire([q, t], 0.035, 'Toy', '#7d9a62', seg=4, alpha=MATT); m.toy('ball', t, (0.13, 0.13, 0.5), 'Toy', shade('#8a62c0', r.uniform(0.85, 1.2)), seg=6, fin=MATT)
        else: plant(m, r, x, y, 0, r.uniform(1.4, 3.0), r.uniform(2.5, 4), 22, size=1.3, flower=[None, '#ffffff', '#ffcf40'][i % 3])
    for i in range(5): put(m, 'farm_tool_seed_packet', 58 + i * 3.0, 54.2, 0.6, 180 + r.uniform(-15, 15), 5) if clear_((58 + i * 3.0, 54.2, 1), 0.8, 0.3) else None
    put(m, 'bug_snail', 38.2, 52.2, g + 3.2, 60, 9, smooth=70); put(m, 'bug_ladybug', 46.2, 53.2, g, 100, 7, smooth=70)


def Pipe(m):
    m.part = 'Pipe'; pts = [spot(start('Pipe') + s)[0] for s in np.linspace(-1.2, 10.8, 7)]; col = '#c96a34'
    hollow(m, pts, 1.62, 1.44, 'Toy', col, shade(col, 0.9), seg=34, steps=3, alpha=SATIN)
    for i in (0, 6): d = (pts[1] - pts[0] if i == 0 else pts[6] - pts[5]).normalized(); hollow(m, [pts[i] - d * 0.5, pts[i], pts[i] + d * 0.5], 1.85, 1.63, 'Toy', shade(col, 1.08), seg=34, steps=2, alpha=SATIN)
    for i in (1, 5):
        for s in (-1, 1): d = (pts[i + 1] - pts[i]).normalized().cross(Vector((0, 0, 1))) * s; m.slab([(-0.5, 0), (0.5, 0), (0.5, 0.2), (-0.5, 0.75)], 0.9, 'Rough', '#b98a58', at(pts[i] + d * 1.75 + Vector((0, 0, -pts[i].z + 0.42)), (90, 0, 90 if s < 0 else -90)))
    m.label(tuple(pts[3] + Vector((0, -1.66, 0.3))), (3.2, 0.9), 'fragile')


# ---------------------------------------------------------------- the greenhouse

HOUSE = (82.0, 106.0, 42.0, 60.0); EAVE, RIDGE, MID = 13.0, 20.0, 51.0


def Glasshouse(m):
    m.part = 'Glasshouse'; x0, x1, y0, y1 = HOUSE; r = np.random.default_rng(15); W = '#e8ece6'
    roof = lambda y: EAVE + (RIDGE - EAVE) * (1 - abs(y - MID) / 9.0)
    k = next(i for i in range(int(start('Greenhouse') * 4), len(LINE)) if LINE[i][2] > roof(LINE[i][1]) and i / 4 > start('Greenhouse') + 12); hole = LINE[k]   # where they fly out
    bar = lambda a, b, w=0.42, c=W: m.tube([a, b], w / 2 * 1.2, 'Toy', c, seg=4, smooth=20, alpha=SATIN)
    pane = lambda q: m.quad(q, 'Glass', '#d6ece6')
    m.panel(x0, x1, 0, 2.4, y0, 0.9, 'Brick', '#b9714f'); m.panel(x0, x1, 0, 2.4, y1, 0.9, 'Brick', '#b9714f'); m.panel(y0, y1, 0, 2.4, x1, 0.9, 'Brick', '#b9714f', axis='x'); m.panel(y0, y1, 0, 2.4, x0, 0.9, 'Brick', '#b9714f', holes=((48.2, 53.8, -1, 3),), axis='x')
    n = 6; xs = np.linspace(x0, x1, n + 1)
    for y in (y0, y1):
        for x in xs: bar((x, y, 2.4), (x, y, EAVE)); bar((x, y, EAVE), (x, MID, RIDGE))
        for a, b in zip(xs, xs[1:]): pane([(a, y, 2.4), (b, y, 2.4), (b, y, EAVE), (a, y, EAVE)])
        bar((x0, y, EAVE), (x1, y, EAVE), 0.6); bar((x0, y, 7.8), (x1, y, 7.8), 0.25); bar((x0, y, 2.5), (x1, y, 2.5), 0.5)
    bar((x0, MID, RIDGE), (x1, MID, RIDGE), 0.7)
    wx0 = max(a for a in xs if a < hole[0] - 1.2); wx1 = min(b for b in xs if b > hole[0] + 1.2); wy0, wy1 = hole[1] - 2.1, hole[1] + 2.1; wy0 = max(wy0, y0 + 0.4)
    for side in (y0, y1):
        for a, b in zip(xs, xs[1:]):
            if side == y0 and a >= wx0 - 0.1 and b <= wx1 + 0.1:
                pane([(a, wy1, roof(wy1)), (b, wy1, roof(wy1)), (b, MID, RIDGE), (a, MID, RIDGE)]); pane([(a, y0, EAVE), (b, y0, EAVE), (b, wy0, roof(wy0)), (a, wy0, roof(wy0))])
                for y in (wy0, wy1): bar((a, y, roof(y)), (b, y, roof(y)), 0.45, '#4f8f6a')
            else: pane([(a, side, EAVE), (b, side, EAVE), (b, MID, RIDGE), (a, MID, RIDGE)])
    for x in xs:   # no bar across the window
        if wx0 + 0.1 < x < wx1 - 0.1: raise SystemExit('a bar in the way out: move the greenhouse')
    # the window itself, propped open
    a, b, c, d = (wx0, wy1, roof(wy1) + 0.3), (wx1, wy1, roof(wy1) + 0.3), (wx1, wy1 - 2.6, roof(wy1) + 3.6), (wx0, wy1 - 2.6, roof(wy1) + 3.6); pane([a, b, c, d])
    for p, q in ((a, b), (b, c), (c, d), (d, a)): bar(p, q, 0.4, '#4f8f6a')
    for x, solid in ((x0, False), (x1, True)):   # the ends
        for y in (45, 48.2, 53.8, 57): bar((x, y, 2.4 if y in (45, 57) or solid else 0), (x, y, roof(y)))
        bar((x, y0, 7.8), (x, 48.2, 7.8), 0.25); bar((x, 53.8, 7.8), (x, y1, 7.8), 0.25); bar((x, 48.2, 11.4), (x, 53.8, 11.4), 0.5)
        for a, b in ((y0, 45), (45, 48.2), (53.8, 57), (57, y1)): pane([(x, a, 2.4), (x, b, 2.4), (x, b, roof(b)), (x, a, roof(a))])
        pane([(x, 48.2, 11.4), (x, 53.8, 11.4), (x, 53.8, roof(53.8)), (x, MID, RIDGE), (x, 48.2, roof(48.2))][:4])
        if solid: pane([(x, 48.2, 2.4), (x, 53.8, 2.4), (x, 53.8, 11.4), (x, 48.2, 11.4)])
    with m.inside(at((x0, 53.8, 0), (0, 0, 112))):   # the door, wide open
        for p, q in (((0, 0, 0.2), (0, 0, 11.2)), ((0, -5.4, 0.2), (0, -5.4, 11.2)), ((0, 0, 0.4), (0, -5.4, 0.4)), ((0, 0, 11), (0, -5.4, 11)), ((0, 0, 4), (0, -5.4, 4))): bar(p, q, 0.4, '#4f8f6a')
        pane([(0, 0, 0.4), (0, -5.4, 0.4), (0, -5.4, 11), (0, 0, 11)])
    m.box((94, 51, 0.1), (24, 5.4, 0.2), 'Slab', '#a89f8c')
    # Benches with seedlings, tomatoes up their strings, and what one needs for them
    for y, w in ((44.6, 4.2), (57.6, 4.0)):
        for i in range(12): m.box((x0 + 2 + i * 1.86, y, 6.4), (1.7, w, 0.24), 'Rough', shade('#b88a58', r.uniform(0.85, 1.1)), bevel=0.04, seg=1)
        for x in (83.5, 94, 104):
            for s in (-1, 1): m.box((x, y + s * (w / 2 - 0.4), 3.2), (0.6, 0.6, 6.3), 'Rough', '#8f6540', bevel=0.05, seg=1)
        for i in range(9):
            x = x0 + 2.4 + i * 2.5; s = r.uniform(0.75, 1.15); q = y + r.uniform(-0.9, 0.9)
            if not clear_((x, q, 8), 1.6, 0.4): continue
            pot(m, x, q, 6.5, s, TERRA if i % 3 else '#5e8f8a'); plant(m, r, x, q, 6.5 + s * 1.3, r.uniform(1.6, 3.4), 2.6, 15, size=1.0, flower=[None, None, '#ffcf40', '#ff8aa8'][int(r.integers(4))])
    for i, x in enumerate((86.5, 90.5, 94.5, 98.5)):
        for y in (47.6, 55.4):
            if not clear_((x, y, 6), 1.0, 0.5): continue
            m.wire([(x, y, 0), (x + 0.15, y, 5), (x - 0.1, y, 11)], 0.07, 'Toy', '#6a9a48', seg=5, alpha=MATT); m.wire([(x, y, 11), (x, y, roof(y))], 0.02, 'Toy', '#d8d0b0', seg=4, alpha=MATT); m.box((x, y, 0.8), (2.6, 1.4, 1.6), 'Rough', '#9a6a3f', bevel=0.06, seg=1)
            plant(m, r, x, y, 1.6, 9.6, 3.6, 40, size=1.5, stalk=False)
            for _ in range(13): a, z = r.uniform(0, 6.3), r.uniform(2.4, 9.8); p = (x + math.cos(a) * 0.55, y + math.sin(a) * 0.55, z); clear_(p, 0.3) and m.toy('ball', p, (0.30, 0.30, 0.27), 'Toy', ['#d8301c', '#e0481e', '#e8922a', '#9ab83a'][int(r.integers(4))], seg=12, fin=CHINA)
    for x in (87, 103):
        for i in range(24): a, d = r.uniform(0, 6.3), r.uniform(0.2, 1.4); m.card((x + math.cos(a) * d, 51 + math.sin(a) * d, 15.4 - d * 1.2), (math.cos(a), math.sin(a), -0.7), (0, 0, 1), (1.4, 1.1), 'Twig', shade((0.8, 1, 0.75), r.uniform(0.7, 1.05)), LEAF)
        m.lathe([(0.4, 0), (1.1, 0.8), (1.25, 1.5), (1.0, 1.5)], 'Weave', '#8a6238', c=(x, 51, 13.8), seg=16); m.wire([(x, 51, 15.2), (x, 51, 19.8)], 0.03, 'Toy', '#888888', seg=4, alpha=STEEL)
    put(m, 'farm_tool_watering_can', 104.2, 54.8, 0.2, -30, 9, smooth=70); put(m, 'farmland_seed_bag', 104.0, 47.6, 0.2, 80, 8); put(m, 'farm_tool_trowel', 91.8, 44.2, 6.9, 70, 7, tilt=(90, 0)); put(m, 'farm_tool_gloves', 97.6, 43.6, 6.55, 20, 7); put(m, 'farm_tool_pruner', 86.0, 58.3, 6.7, 40, 6, tilt=(90, 0)); put(m, 'farm_tool_flower_pots', 104.4, 58.0, 6.5, 20, 5, smooth=60)
    m.label((105.4, 51, 9.0), (4.4, 3.4), 'honey', rot=(0, 0, -90)); m.toy('cyl', (105.3, 49.0, 6.6), 0.5, 0.2, 'Toy', '#c8352c', rot=(0, 90, 0), seg=20)


# ---------------------------------------------------------------- vegetables, and the tree

def Beds(m):
    m.part = 'Beds'; r = np.random.default_rng(18)
    def bed(x0, x1, y0, y1, h=1.5):
        m.box(((x0 + x1) / 2, (y0 + y1) / 2, h / 2), (x1 - x0, y1 - y0, h - 0.2), 'Ginger', '#4d3524')
        for y in (y0, y1): m.box(((x0 + x1) / 2, y, h / 2), (x1 - x0 + 0.5, 0.4, h), 'Rough', '#a87848', bevel=0.06, seg=1)
        for x in (x0, x1): m.box((x, (y0 + y1) / 2, h / 2), (0.4, y1 - y0, h), 'Rough', '#9c6e42', bevel=0.06, seg=1)
        for x in (x0, x1):
            for y in (y0, y1): m.box((x, y, h / 2 + 0.2), (0.7, 0.7, h + 0.5), 'Rough', '#8a5f38', bevel=0.08, seg=1)
    bed(77, 98, 9.6, 15.6); bed(77, 95.0, 19.9, 25.6)
    def row(name, x0, x1, y, n, size, **k):
        for i in range(n):
            x = x0 + (x1 - x0) * (i + 0.5) / n + r.uniform(-0.15, 0.15); q = y + r.uniform(-0.12, 0.12)
            if clear_((x, q, 2.3), 0.9 * size / 8, 0.35): put(m, name, x, q, 1.35, r.uniform(0, 360), size * r.uniform(0.88, 1.12), bevel=0, smooth=70, **k)
    row('crop_lettuce_3', 78, 88, 14.4, 5, 7); row('crop_cabbage_3', 88, 97.4, 14.3, 4, 6.5); row('crop_carrot_3', 78, 87, 21.2, 6, 7.5); row('crop_beet_3', 87, 94.6, 21.2, 5, 7.5); row('crop_strawberry_3', 78, 94, 23.0, 7, 7)
    row('crop_tomato_3', 78, 92, 12.2, 6, 8); row('crop_pumpkin_3', 92, 97, 11.8, 2, 7); row('crop_corn_3', 78, 90, 25.0, 6, 9); row('crop_lettuce_3', 78, 86, 10.6, 4, 6)
    for i in range(11): x = 77 + i * 2.7; put(m, 'crop_sunflower_3', x, 5.4 + r.uniform(-0.5, 0.5), 0, r.uniform(-30, 30) + 180, r.uniform(8.5, 11), bevel=0, smooth=70)
    # beans up their poles: a gate to fly through
    c, w = spot(start('Beds') + 30); side = w.cross(Vector((0, 0, 1))).normalized(); w = Vector((w.x, w.y, 0)).normalized()
    for s in (-1, 1):
        for d in (-1.4, 0, 1.4):
            a, b = c + side * s * 2.1 + w * d, c + side * -s * 0.5 + w * d * 0.3 + Vector((0, 0, 10)); a.z = 0; m.tube([a, b], 0.11, 'Rough', '#b08a58', seg=6)
            for i in range(26):
                t = r.uniform(0.05, 0.95); p = a.lerp(b, t) + Vector(r.uniform(-0.3, 0.3, 3))
                if clear_(p, 0.8, 0.35): m.card(p, (*(side * s)[:2], r.uniform(-0.5, 0.5)), r.normal(0, 1, 3), (1.1, 1.0), 'Twig', shade((0.8, 1.0, 0.68), r.uniform(0.7, 1.05)), LEAF)
                if i % 9 == 0 and clear_(p, 0.3): m.wire([p, p + Vector((0.05, 0, -1.3))], 0.07, 'Toy', '#6fa83e', seg=6, alpha=SATIN)
    put(m, 'farm_building_scarecrow', 102.6, 14.0, 0, 60, 8.0); put(m, 'farm_tool_pitchfork', 75.6, 12.8, 0, 20, 8.5); put(m, 'farmland_compost', 70.4, 8.6, 0, 10, 7); put(m, 'farmland_apple_basket', 72.4, 23.4, 0, 0, 7, smooth=60)
    for x, y, n in ((90.5, 15.9, 'bug_ladybug'), (83.2, 19.6, 'bug_snail'), (93.6, 19.6, 'bug_ladybug')): put(m, n, x, y, 1.5, r.uniform(0, 360), 8, smooth=70)
    for i in range(4): put(m, 'farm_tool_seed_packet', 79.5 + i * 4.4, 15.9, 0.9, 180 + r.uniform(-10, 10), 5)
    m.box((87, 17.6, -0.02), (22, 3.0, 0.14), 'Weave', '#b89a5e')


TRUNK = Vector((60, 20, 0))


def Tree(m):
    m.part = 'Tree'; r = np.random.default_rng(21); from mathutils import noise as nz; bark = '#7d6450'; tips = []
    def limb(pts, ra, rb, seg=12):
        full, _ = kit.spline([Vector(p) for p in pts], [1.0] * len(pts), 5); n = len(full)
        m.tube(full, [(ra + (rb - ra) * i / (n - 1)) * (1 + 0.10 * nz.noise(full[i] * 0.9)) for i in range(n)], 'Rough', bark, seg=seg, smooth=70, paint=lambda p: shade(bark, 1 + 0.35 * nz.noise(p * 1.7)))
        return full
    limb([(60, 20, -0.6), (60.1, 19.9, 1.0), (60.0, 20.1, 5), (60.3, 20.0, 10), (60.0, 20.2, 15), (60.1, 20, 18)], 2.7, 1.5, 22)
    for i in range(7): a = i * 0.9 + 0.2; limb([(60 + math.cos(a) * 1.4, 20 + math.sin(a) * 1.4, 1.8), (60 + math.cos(a) * 2.6, 20 + math.sin(a) * 2.6, 0.5), (60 + math.cos(a) * 4.0, 20 + math.sin(a) * 4.0, -0.4)], 0.9, 0.35, 8)
    ways = [[(60, 20, 17), (56, 24, 20.8), (51.5, 29, 23.2), (47.0, 33.5, 23.9), (43.6, 36.2, 24.4)]]   # the first holds the swing
    for i in range(9):
        a = i * 2.4 + 0.5; up = 0.35 + 0.25 * (i % 3); L = 11 - (i % 3) * 1.5; ways.append([(60, 20, 16 + i % 3)] + [(60 + math.cos(a + 0.15 * k) * L * k / 3, 20 + math.sin(a + 0.15 * k) * L * k / 3, 17 + i % 3 + L * up * k / 3 * (1.6 if k > 1 else 1) + 1.5 * k) for k in (1, 2, 3)])
    for j, w in enumerate(ways):
        w = [Vector(p) for p in w]
        for p in w[1:]:   # out of the way
            for _ in range(12):
                k = int(np.argmin(((LINE - np.array(p)) ** 2).sum(1)))
                if j and near(p, 0.8) < 0.9: p += (p - Vector(LINE[k])).normalized() * 0.5 + Vector((0, 0, 0.35))
        full = limb(w, 1.05 if j == 0 else 0.8, 0.3 if j == 0 else 0.16)
        for t in range(len(full) // 3, len(full)): tips.append(full[t])
        for _ in range(5):
            b = full[int(r.integers(len(full) // 2, len(full)))]; e = b + Vector((*r.normal(0, 2.6, 2), r.uniform(0.2, 3.6)))
            if near((b + e) / 2, 0.3) > 0.8 and near(e, 0.3) > 0.8: m.tube([b, (b + e) / 2 + Vector(r.normal(0, 0.3, 3)), e], [0.2, 0.13, 0.05], 'Rough', bark, seg=6, smooth_path=3); tips += [e, (b + e) / 2]
    n = 0
    while n < 4300:   # leaves, thick at the outside, with a way through
        if r.random() < 0.55: p = tips[int(r.integers(len(tips)))] + Vector(r.normal(0, 1.7, 3))
        else: q = r.normal(0, 1, 3); q /= np.linalg.norm(q); p = Vector((60 + q[0] * 13.2, 20 + q[1] * 12.4, 27 + q[2] * (9 if q[2] > 0 else 6.5))) * 1.0 + Vector(r.normal(0, 0.9, 3))
        n += 1
        if near(p, 1.5) < 0.35 or (p - Vector((47, 33.5, 12))).length < 6: continue
        o = (p - Vector((60, 20, 22))).normalized() + Vector(r.normal(0, 0.55, 3)); m.card(p, o, r.normal(0, 1, 3), (r.uniform(1.6, 2.5), r.uniform(1.5, 2.2)), 'Twig', shade((0.88, 1.0, 0.72), r.uniform(0.68, 1.05)), APPLE)
        if n % 46 == 0 and near(p, 0.5) > 0.6: m.toy('ball', p - Vector((0, 0, 0.7)), (0.5, 0.5, 0.46), 'Toy', ['#c8281e', '#d8502a', '#b8c040', '#c0202a'][int(r.integers(4))], seg=16, fin=CHINA); m.wire([p - Vector((0, 0, 0.3)), p + Vector((0, 0, 0.3))], 0.035, 'Toy', '#5a4028', seg=4, alpha=MATT)
    for i in range(14): a, d = r.uniform(0, 6.3), r.uniform(3.2, 9); p = (60 + math.cos(a) * d, 20 + math.sin(a) * d, 0.42); clear_(p, 0.5) and m.toy('ball', p, 0.46, 'Toy', ['#c8281e', '#d8502a', '#a08a3a'][i % 3], seg=14, fin=SATIN)
    # Who lives here: a nesting box, a robin, a squirrel, and somebody has cut a heart
    m.box((60.2, 17.6, 9.6), (1.9, 1.6, 2.6), 'Grain', '#c98f58', bevel=0.06, seg=1); m.slab([(-1.3, 0), (1.3, 0), (0, 1.0)], 2.3, 'Toy', '#b3382c', at((60.2, 18.6, 10.9), (90, 0, 0)), alpha=SATIN); m.toy('cyl', (60.2, 16.75, 9.9), 0.42, 0.08, 'Toy', '#1a120c', rot=(90, 0, 0), seg=18, fin=MATT); m.toy('cyl', (60.2, 16.5, 9.1), 0.08, 0.8, 'Toy', '#8a5f38', rot=(90, 0, 0), seg=8)
    put(m, 'bird_robin', 60.2, 17.6, 11.75, 20, 7, smooth=70, bevel=0); put(m, 'critter_squirrel', 57.4, 23.2, 20.6, 200, 8, smooth=70, bevel=0); put(m, 'bird_bluebird', 51.4, 29.2, 23.9, 40, 7, smooth=70, bevel=0)
    for i in range(5): z = 2.0 + i * 2.5; m.box((62.3 - z * 0.03, 20.2, z), (0.5, 2.4, 0.45), 'Rough', '#b98a58', rot=(r.uniform(-6, 6), 0, 0), bevel=0.05, seg=1)
    m.lathe([(0.8, 0), (1.3, 0.3), (1.5, 0.9), (1.1, 0.95), (0.7, 0.45)], 'Weave', '#6d5438', c=(63.2, 18.6, 19.2 if near((63.2, 18.6, 19.6)) > 2 else 23), seg=18)
    m.wire([(46.7, 33.3, 22.9), (47, 33.1, 24.6), (47.3, 33.5, 23.2), (47, 33.9, 24.5), (46.7, 33.6, 23.0)], 0.13, 'Weave', '#d8c49a', seg=8)


# ---------------------------------------------------------------- the lawn and round it

def Toys(m):
    m.part = 'Toys'; r = np.random.default_rng(24)
    from_ = lambda n, x, y, rot=0, s=8, **k: put(m, n, x, y, 0, rot, s, smooth=60, **k) if clear_((x, y, 1.2), 1.0, 0.4) else print(n, 'is in the way')
    for n, x, y, a, s in (('toy_ball', 28.4, 38.8, 0, 12), ('toy_dinosaur', 43.6, 42.6, 40, 8), ('toy_water_gun', 35.8, 49.0, 80, 7), ('toy_bucket_spade', 53.4, 40.2, 0, 8), ('toy_rocket', 54.6, 44.6, 0, 9), ('toy_robot', 50.6, 47.6, -140, 9), ('toy_duck', 47.4, 9.4, 90, 9), ('critter_hedgehog', 53.0, 13.8, 130, 8), ('play_spring_duck', 63.0, 40.0, 160, 7), ('farm_tool_lawnmower', 6.4, 48.0, 30, 7), ('bicycle_kids', 70.6, 44.6, 80, 7.5), ('play_slide', 70.0, 34.2, 190, 6.5), ('play_sandbox', 59.0, 33.6, 10, 5.0), ('street_picnic_table', 39.0, 19.6, 60, 4.2), ('farm_tool_birdbath', 30.4, 21.6, 0, 8.5), ('mushroom_red', 33.0, 8.4, 0, 6), ('mushroom_brown', 34.2, 7.8, 40, 5), ('mushroom_red', 51.6, 20.8, 0, 5), ('bug_snail', 42.6, 48.4, 80, 9), ('grocery_picnic_basket', 45.6, 19.4, 20, 8)): from_(n, x, y, a, s)
    x, y = 30.6, 38.8   # the sprinkler's foot, and its hose to the tap
    for i in range(3): a = i * 2.09; m.tube([(x, y, 0.5), (x + math.cos(a) * 1.3, y + math.sin(a) * 1.3, 0.1)], 0.14, 'Toy', '#2f8f4a', seg=8, alpha=PLASTIC)
    m.toy('cyl', (x, y, 0.7), 0.24, 1.0, 'Toy', '#2f8f4a', seg=14); m.wire([(x, y, 0.35), (31, 41, 0.12), (28.5, 45, 0.12), (30.5, 48, 0.14), (30.0, 49.6, 0.5), (32.0, 53.4, 0.55), (30.4, 57.0, 0.55), (32.6, 59.4, 1.4)], 0.13, 'Toy', '#4aa03c', seg=8, steps=8, alpha=PLASTIC)
    m.box((39.5, 36.4, 0.45), (4.2, 5.0, 0.3), 'Toy', '#2c3036', bevel=0.1, alpha=PLASTIC); m.box((39.5, 34.2, 1.6), (3.0, 0.7, 2.6), 'Toy', '#3b4048', bevel=0.12, alpha=PLASTIC); m.ball((39.5, 33.86, 2.4), 0.16, 'Glow', '#4dff7a', seg=8, alpha=0)


def Grill(m):
    m.part = 'Grill'; x, y, z = 15.2, 45.4, 8.1; r = np.random.default_rng(27); k = '#1d2024'
    m.toy('lathe', [(0.9, -3.0), (2.0, -2.6), (2.9, -1.5), (3.25, -0.1), (3.4, 0), (3.3, 0.1), (3.1, 0), (2.7, -1.4), (1.8, -2.3), (0, -2.6)], 'Toy', '#b3262a', c=(x, y, z), seg=44, fin=CHINA)
    for i in range(3): a = i * 2.09 + 0.4; m.toy('tube', [(x + math.cos(a) * 1.8, y + math.sin(a) * 1.8, z - 2.4), (x + math.cos(a) * 3.0, y + math.sin(a) * 3.0, 0.1)], 0.16, 'Toy', '#9aa0a6', seg=8, fin=STEEL)
    for i in range(80): a, d = r.uniform(0, 6.3), 2.5 * math.sqrt(r.random()); hot = r.random() < 0.55; p = (x + math.cos(a) * d, y + math.sin(a) * d, z - 0.95 - (2.6 - d) * -0.05); m.toy('ball', p, tuple(r.uniform(0.22, 0.4, 3)), 'Glow' if hot else 'Toy', ['#ff6a1c', '#ff9a30', '#e8401a'][i % 3] if hot else '#2a2624', seg=7, **({'fin': 0} if hot else {'fin': MATT}))
    for i in range(-11, 12): d = i * 0.27; h = math.sqrt(3.05 ** 2 - d * d); m.toy('tube', [(x - h, y + d, z), (x + h, y + d, z)], 0.035, 'Toy', '#b9bec4', seg=5, fin=STEEL)
    m.toy('ring', (x, y, z), 3.08, 0.06, 'Toy', '#b9bec4', seg=44, fin=STEEL)
    for i, (dx, dy, a) in enumerate(((-1.5, 1.4, 10), (-0.4, 1.7, -8), (1.0, 1.5, 14), (-1.7, -1.4, 80), (1.6, -1.2, 100), (0.2, -1.9, 5))): q = math.radians(a); m.toy('tube', [(x + dx - math.cos(q) * 0.8, y + dy - math.sin(q) * 0.8, z + 0.24), (x + dx, y + dy, z + 0.30), (x + dx + math.cos(q) * 0.8, y + dy + math.sin(q) * 0.8, z + 0.24)], [0.2, 0.25, 0.2], 'Toy', ['#8a3f22', '#a0522c', '#7a3218'][i % 3], seg=12, smooth_path=3, fin=PLASTIC)
    for dx, dy in ((2.1, 0.5), (-2.3, 0.1)): m.toy('cyl', (x + dx, y + dy, z + 0.18), 0.62, 0.28, 'Toy', '#6a3420', seg=22, bevel=0.08, fin=SATIN)
    for a, h in ((0.5, 1.3), (2.2, 1.0), (4.0, 1.5), (5.3, 0.9)): FLAMES.append((tuple(m.world((x + math.cos(a) * 1.5, y + math.sin(a) * 1.5, z - 0.6))), h * 0.5))
    with m.inside(at((x - 4.4, y + 0.6, z - 0.6), (0, -98, 10))): m.toy('lathe', [(3.35, 0), (3.2, 0.8), (2.5, 1.9), (1.3, 2.5), (0, 2.65)], 'Toy', '#b3262a', seg=40, fin=CHINA, caps=False); m.toy('ring', (0, 0, 2.9), 0.5, 0.12, 'Toy', k, rot=(90, 0, 0), seg=16)
    # The table beside it
    m.box((17.4, 50.6, 6.6), (6.0, 3.0, 0.3), 'Grain', '#b0804e', bevel=0.06)
    for a in (-1, 1):
        for b in (-1, 1): m.box((17.4 + a * 2.6, 50.6 + b * 1.2, 3.3), (0.4, 0.4, 6.5), 'Rough', '#9a6e44', bevel=0.05, seg=1)
    for i, (dx, c) in enumerate(((-1.9, '#c8281e'), (-1.1, '#e8b62a'), (-0.4, '#5a2a18'))): m.toy('lathe', [(0.32, 0), (0.34, 1.2), (0.2, 1.6), (0.12, 1.65), (0.05, 2.2)], 'Toy', c, c=(17.4 + dx, 50.9, 6.75), seg=16); m.toy('cyl', (17.4 + dx, 50.9, 7.25), 0.345, 0.5, 'Toy', '#f4efe0', seg=16, fin=SATIN)
    m.toy('lathe', [(1.1, 0), (1.35, 0.18), (1.2, 0.14), (0, 0.1)], 'Toy', '#f2f0ea', c=(19.0, 50.4, 6.75), seg=28, fin=CHINA); [m.toy('ball', (18.6 + i * 0.4, 50.4 + 0.2 * (i % 2), 7.1), (0.5, 0.24, 0.24), 'Toy', '#d8a058', seg=12, rot=(0, 0, 40 * i), fin=SATIN) for i in range(3)]
    put(m, 'bug_ant', 16.2, 49.6, 6.75, 100, 9); put(m, 'bug_ant', 15.6, 50.0, 6.75, 80, 9)


def Washing(m):
    m.part = 'Washing'; r = np.random.default_rng(29)
    for y in (37.2, 31.0, 25.0):
        m.cyl((16.6, y, 9.0), 0.36, 18.4, 'Rough', '#a8794c', seg=12); m.box((0.8, y, 17.2), (0.8, 0.5, 0.8), 'Toy', '#777b80', bevel=0.08, alpha=IRON)
        m.wire([(0.8, y, 17.3), (6, y, 17.02), (11, y, 17.0), (16.6, y, 17.4)], 0.04, 'Toy', '#e8e4d8', seg=5, alpha=SATIN); m.toy('tube', [(16.6, y, 17.4), (18.6, y - 0.5, 0.0)], 0.04, 'Toy', '#d8d0bc', seg=5, fin=MATT)
    for y, xs in ((37.2, (1.0, 5.4, 10.4, 14.0)), (31.0, (7.0, 10.2)), (25.0, (1.0, 5.4, 10.4, 14.0))):
        for x in xs:
            for s in (-0.06, 0.06): m.box((x, y + s, 17.1), (0.16, 0.10, 0.75), 'Grain', '#d8b078', bevel=0.02, seg=1)
    for i, (x, y, c) in enumerate(((2.4, 31, '#e8a43a'), (4.0, 31, '#e8a43a'), (14.0, 31, '#4a7fc0'), (15.4, 31, '#d85a6a'))):   # socks that are nobody's pair
        m.cloth(lambda u, v, x=x, y=y: (x + (u - 0.5) * 0.9 + max(0, v - 0.7) * 1.6, y + 0.05 * math.sin(v * 5), 17 - 2.6 * v), 6, 9, 'Weave', c, thick=0.12, tint=lambda u, v, c=c: '#f2eee2' if int(v * 9) % 3 == 1 else c)
    x, y = 13.4, 34.0; m.lathe([(1.7, 0), (2.1, 1.2), (2.3, 2.3), (2.15, 2.3), (1.6, 0.4)], 'Weave', '#c9a468', c=(x, y, 0), seg=26); [m.blob([((x + math.cos(i * 1.6) * 0.9, y + math.sin(i * 1.6) * 0.9, 2.1), (1.0, 0.8, 0.6))], 'Weave', c, voxel=0.2, smooth=3) for i, c in enumerate(('#f2f0ea', '#7fb0d8', '#e8a0a8', '#f0dc9a'))]
    put(m, 'farm_tool_basket', 3.6, 28.2, 0, 40, 7, smooth=60)


def Pond(m):
    m.part = 'Pond'; r = np.random.default_rng(31); cx, cy, a, b = POND
    ring_ = [(cx + math.cos(i * math.pi / 24) * a * 1.0, cy + math.sin(i * math.pi / 24) * b * 1.0) for i in range(48)]
    bm = bmesh.new(); bm.faces.new([bm.verts.new((x, y, WATER)) for x, y in ring_]); bmesh.ops.triangulate(bm, faces=bm.faces); m.add(bm, 'Glass', '#5fae9a', None, smooth=1)
    for i in range(44):
        q = i * 2 * math.pi / 44 + r.uniform(-0.04, 0.04); x, y = cx + math.cos(q) * (a + 0.35), cy + math.sin(q) * (b + 0.35); s = r.uniform(0.7, 1.25)
        if near((x, y, 0.2), 0.8) < 0.45: s *= 0.62
        m.toy('ball', (x, y, -0.05), (s, s * r.uniform(0.7, 1), s * 0.55), 'Slab', shade(['#9a958a', '#87857c', '#b0a898'][i % 3], r.uniform(0.85, 1.1)), seg=9, rot=(0, 0, r.uniform(0, 180)), smooth=50, fin=1.0)
    for n, x, y, s in (('lily_pad_lotus', 14.6, 12.8, 2.6), ('lily_pad_plain', 16.8, 7.4, 2.4), ('lily_pad_flower', 22.0, 6.6, 2.6), ('lily_pad_plain', 24.0, 13.4, 2.2), ('lily_pad_plain', 12.4, 9.4, 2.0), ('lily_pad_lotus', 25.4, 8.2, 2.0)): put(m, n, x, y, WATER + 0.02, r.uniform(0, 360), s, bevel=0, smooth=60)
    m.toy('ball', (20.4, 15.9, -0.2), (1.8, 1.3, 0.85), 'Slab', '#8d8a80', seg=14, fin=1.0); put(m, 'critter_frog', 20.4, 15.75, 0.62, 0, 13, smooth=75, bevel=0); put(m, 'bird_rubber_duck', 14.2, 6.8, WATER, 120, 12, smooth=75, bevel=0)
    # a bridge no wider than a cat, and reeds
    n = 17
    for i in range(n): t = i / (n - 1); y = 3.0 + 15.4 * t; z = 2.55 + 1.5 * math.sin(math.pi * t); m.box((27.2, y, z), (3.0, 0.82, 0.22), 'Rough', shade('#b88654', r.uniform(0.85, 1.1)), rot=(math.degrees(math.atan(1.5 * math.pi / 15.4 * math.cos(math.pi * t))), 0, 0), bevel=0.04, seg=1)
    for s in (-1, 1):
        for lift_, w in ((-0.35, 0.22), (2.3, 0.14)): m.tube([(27.2 + s * 1.35, 3.0 + 15.4 * t, 2.55 + lift_ + 1.5 * math.sin(math.pi * t)) for t in np.linspace(0, 1, 14)], w, 'Rough', '#9c6f44', seg=6)
        for t in (0, 0.25, 0.5, 0.75, 1): z = 2.55 + 1.5 * math.sin(math.pi * t); m.box((27.2 + s * 1.35, 3.0 + 15.4 * t, z + 1.0), (0.24, 0.24, 2.8), 'Rough', '#9c6f44', bevel=0.03, seg=1)
        for y in (3.0, 18.4): m.box((27.2 + s * 1.35, y, 1.2), (0.4, 0.4, 2.6), 'Rough', '#8a6038', bevel=0.04, seg=1)
    for i in range(30):
        q = r.uniform(1.9, 3.4) if i % 2 else r.uniform(3.9, 5.2); x, y = cx + math.cos(q) * a * r.uniform(0.85, 0.99), cy + math.sin(q) * b * r.uniform(0.85, 0.99); h = r.uniform(3.4, 6.6)
        if min(near((x, y, q), 0.4) for q in (0.5, 1.5, 2.5, 3.5, 4.5, h)) < 0.6: continue
        m.wire([(x, y, -0.6), (x + r.uniform(-0.3, 0.3), y, h)], 0.05, 'Toy', '#6f8f45', seg=5, alpha=MATT); m.toy('cyl', (x, y, h - 0.4), 0.17, 1.3, 'Toy', '#5a3a20', seg=9, fin=WOOL)
    put(m, 'bug_dragonfly', 23.8, 13.4, 0.1, 60, 9)


def Log(m):
    m.part = 'Log'; r = np.random.default_rng(33); s0 = start('Log'); pts = [spot(s0 + s)[0] for s in np.linspace(-0.6, 12.2, 7)]
    hollow(m, pts, 2.05, 1.5, 'Rough', '#7a5f48', '#a07a52', seg=30, steps=3, rough=0.12, ends='#caa06c')
    for i in range(16):
        k = int(r.integers(1, 6)); a = r.uniform(0.2, 2.9); p = pts[k] + Vector((r.uniform(-0.8, 0.8), math.cos(a) * 2.0, math.sin(a) * 2.0)); m.toy('ball', p, tuple(r.uniform(0.35, 0.9, 2)) + (0.22,), 'Toy', shade('#6f9a3a', r.uniform(0.8, 1.2)), seg=9, rot=(math.degrees(a) - 90, 0, 0), fin=MATT)
    for x, k, z in ((-0.6, 2, 2.0), (0.5, 2, 2.05), (0.1, 4, 2.0)): put(m, 'mushroom_brown', pts[k].x + x, pts[k].y, pts[k].z + z - 0.1, r.uniform(0, 360), 4.5, smooth=70)
    m.tube([pts[4] + Vector((0, 1.6, 0.9)), pts[4] + Vector((0.3, 2.9, 2.2)), pts[4] + Vector((0.2, 3.4, 3.6))], [0.55, 0.42, 0.3], 'Rough', '#7a5f48', seg=10, smooth_path=3); put(m, 'bug_ladybug', pts[1].x, pts[1].y - 1.0, pts[1].z + 1.85, 40, 9, smooth=70, tilt=(25, 0)); put(m, 'bug_snail', pts[5].x, pts[5].y, pts[5].z + 2.0, 70, 10, smooth=70)


HUB, FACES = Vector((32.9, 26.9, 9.6)), Vector((-0.7986, 0.6018, 0))   # as in Garden.cs


def Mill(m):
    m.part = 'Mill'; c = HUB + FACES * 2.3; c.z = 0; w = '#e8dfca'; q = math.degrees(math.atan2(FACES.y, FACES.x))
    with m.inside(at(c, (0, 0, q))):
        m.lathe([(2.5, 0.8), (1.6, 8.6)], 'Rough', w, seg=8, smooth=10); m.lathe([(2.8, 0), (2.7, 0.9), (2.4, 1.0)], 'Slab', '#a49c8c', seg=8, smooth=10); m.lathe([(2.05, 8.5), (2.05, 8.8), (1.5, 10.6), (0.7, 11.8), (0, 12.2)], 'Rough', '#a8452f', seg=16, smooth=30)
        m.toy('cyl', (-1.5, 0, 9.6), 0.24, 1.6, 'Toy', '#5a5f66', rot=(0, 90, 0), seg=12, fin=IRON); m.box((2.3, 0, 2.6), (0.5, 1.7, 3.2), 'Grain', '#4a7f8a', rot=(0, -6.6, 0), bevel=0.08)
        for z in (5.0, 7.0): m.box((1.95 if z == 7 else 2.2, 0, z), (0.2, 0.8, 0.9), 'Toy', '#26343c', rot=(0, -6.6, 0), bevel=0.03, alpha=CHINA)
        for i in range(8): a = (i + 0.5) * math.pi / 4; m.tube([(math.cos(a) * 2.62, math.sin(a) * 2.62, 0.9), (math.cos(a) * 1.68, math.sin(a) * 1.68, 8.6)], 0.11, 'Rough', '#c9bfa6', seg=5)
    r = np.random.default_rng(35)
    for i in range(26): a = r.uniform(0, 6.3); d = r.uniform(3.0, 4.2); x, y = c.x + math.cos(a) * d, c.y + math.sin(a) * d; clear_((x, y, 1.5), 1) and plant(m, r, x, y, 0, r.uniform(0.7, 1.5), 1.6, 8, size=0.9, flower=['#ff7a90', '#ffffff', '#ffd050', '#a88cff'][i % 4])
    put(m, 'farm_tool_gnome', c.x - 1.6, c.y + 3.6, 0, 200, 5, smooth=60)


def Table(m):
    m.part = 'Table'; x, y, z = 24.6, 51.2, 7.2; r = np.random.default_rng(37); g = 0.42
    m.toy('cyl', (x, y, z), 4.3, 0.26, 'Toy', '#e8e4d8', seg=56, bevel=0.08, fin=PLASTIC); m.toy('ring', (x, y, z - 0.05), 4.3, 0.12, 'Toy', '#d4d0c4', seg=56); m.toy('lathe', [(1.9, 0), (0.5, 0.6), (0.36, 1.2), (0.36, 6.2), (1.2, 7.0)], 'Toy', '#e8e4d8', c=(x, y, g), seg=24)
    m.cloth(lambda u, v: (lambda a, d: (x + math.cos(a) * d, y + math.sin(a) * d, z + 0.16 if v < 0.72 else z + 0.16 - (v - 0.72) * 3.4 + 0.0))(u * 2 * math.pi, min(1, v / 0.72) * 4.36 + max(0, v - 0.72) * (0.5 + 0.8 * math.sin(u * 2 * math.pi * 9))), 90, 14, 'Weave', '#f2ece0', thick=0, closed=True, tint=lambda u, v: '#d8483c' if (int((math.cos(u * 6.283) * min(1, v / 0.72) * 4.36 + 20) / 0.8) + int((math.sin(u * 6.283) * min(1, v / 0.72) * 4.36 + 20) / 0.8)) % 2 else '#f4efe4', toward=(0, 0, 1))
    t = z + 0.18; f = lambda *a, **k: m.toy(*a, **k)
    jx, jy = 21.9, 52.2; f('lathe', [(0.75, 0), (0.8, 0.1), (0.75, 1.9), (0.72, 1.9), (0.7, 0.2)], 'Toy', '#f0d860', c=(jx, jy, t), seg=24, fin=CHINA); m.lathe([(0.82, 0), (0.84, 2.8), (0.95, 3.1)], 'Glass', '#fff4c0', c=(jx, jy, t), seg=24, caps=False); f('tube', [(jx - 0.8, jy, t + 2.6), (jx - 1.5, jy, t + 2.2), (jx - 1.45, jy, t + 1.0), (jx - 0.8, jy, t + 0.6)], 0.1, 'Glass', '#e8f4f0', seg=8, smooth_path=4, fin=0.5)
    for i in range(3): f('cyl', (jx + 0.2 * i - 0.2, jy + 0.25 * (i % 2), t + 1.95), 0.4, 0.09, 'Toy', '#f4d040', rot=(20 * i - 15, 12, 0), seg=18, fin=SATIN)
    for gx, gy, h in ((26.9, 53.4, 0.8), (22.6, 48.7, 0.5), (27.7, 50.2, 1.0)): m.lathe([(0.42, 0), (0.5, 1.6)], 'Glass', '#fff4c0', c=(gx, gy, t), seg=18, caps=False); f('cyl', (gx, gy, t + h / 2 + 0.03), 0.42, h, 'Toy', '#f0d860', seg=18, fin=CHINA); f('tube', [(gx - 0.2, gy, t + 0.1), (gx + 0.35, gy, t + 2.4)], 0.05, 'Toy', '#e8505a', seg=6)
    for px, py in ((27.3, 51.8), (22.0, 50.2)): f('lathe', [(0.8, 0), (1.15, 0.16), (1.1, 0.2), (0.75, 0.06), (0, 0.06)], 'Toy', '#f4f2ec', c=(px, py, t), seg=28, fin=CHINA)
    f('lathe', [(1.2, 0), (1.2, 0.9), (1.05, 1.0), (0, 1.0)], 'Ginger', '#d8a050', c=(27.3, 48.8, t), seg=28, fin=1.0); f('lathe', [(1.24, 0.75), (1.24, 0.98), (1.0, 1.1), (0, 1.12)], 'Toy', '#f6e8dc', c=(27.3, 48.8, t), seg=28, fin=SATIN)
    for i in range(7): a = i * 0.9; f('ball', (27.3 + math.cos(a) * 0.8, 48.8 + math.sin(a) * 0.8, t + 1.2), 0.17, 'Toy', '#c81e2a', seg=10, fin=CHINA)
    put(m, 'bug_ladybug', 26.2, 49.6, t, 30, 8, smooth=70)
    def chair(cx, cy, rot, c):
        with m.inside(at((cx, cy, g), (0, 0, rot))):
            f('cyl', (0, 0, 4.4), 1.9, 0.22, 'Toy', c, seg=30, bevel=0.06)
            for a in range(4): q = a * math.pi / 2 + 0.785; f('tube', [(math.cos(q) * 1.6, math.sin(q) * 1.6, 4.3), (math.cos(q) * 2.0, math.sin(q) * 2.0, 0)], 0.12, 'Toy', c, seg=8)
            f('tube', [(-1.5, 1.2, 4.3), (-1.6, 1.8, 7.4), (0, 2.1, 9.2), (1.6, 1.8, 7.4), (1.5, 1.2, 4.3)], 0.13, 'Toy', c, seg=8, smooth_path=6)
            for q in (-0.7, 0, 0.7): f('tube', [(q, 1.5, 4.4), (q, 2.05, 9.0 - abs(q) * 0.7)], 0.07, 'Toy', c, seg=6)
            m.box((0, 0, 4.75), (2.8, 2.8, 0.55), 'Weave', '#e8b83a', bevel=0.24)
    chair(17.6, 53.6, 65, '#5a9a94'); chair(30.8, 51.9, -90, '#5a9a94')


PARTS = {f.__name__: f for f in (Grass, Tree, Glasshouse, Beds, Patio, Ground, Wall, Fence, Yonder, Pond, Toys, Table, Washing, Grill, Mill, Log, Pipe, Sky)}


# ---------------------------------------------------------------- what moves: forward is y, up is z

def _new(name): m = Model(name); m.part = 'Body'; return m


def Mower():
    """It mows by itself: 3.4 wide, 4.6 long, 1.95 high, its blades nobody's business."""
    m = _new('Mower'); t = lambda k, *a, f=PLASTIC, **q: m.toy(k, *a, fin=f, **q)
    m.blob([((0, 0, 1.0), (1.72, 2.3, 0.62)), ((0, 0.2, 1.1), (1.6, 1.9, 0.6))], 'Toy', '#e8872a', voxel=0.09, smooth=4, faces=2600, alpha=PLASTIC); t('box', (0, 0, 0.62), (3.3, 4.4, 0.5), 'Toy', '#24272c', bevel=0.22); t('box', (0, -0.35, 1.62), (1.9, 2.5, 0.36), 'Toy', '#24272c', bevel=0.16)
    t('box', (0, -1.1, 1.86), (0.8, 0.5, 0.1), 'Toy', '#c8281e', bevel=0.04); m.box((0, 0.2, 1.83), (0.9, 0.5, 0.04), 'Glow', '#7dffa0', alpha=0)
    for s in (-1, 1): t('cyl', (s * 1.62, -1.1, 0.72), 0.72, 0.42, 'Toy', '#1b1c1f', rot=(0, 90, 0), seg=26, bevel=0.06, f=RUBBER); t('cyl', (s * 1.85, -1.1, 0.72), 0.42, 0.06, 'Toy', '#e8872a', rot=(0, 90, 0), seg=20); t('cyl', (s * 1.1, 1.6, 0.35), 0.35, 0.3, 'Toy', '#1b1c1f', rot=(0, 90, 0), seg=18, f=RUBBER)
    for s in (-1, 1): t('ball', (s * 0.55, 2.02, 1.18), 0.27, 'Toy', '#ffffff', seg=18, f=CHINA); t('ball', (s * 0.55, 2.23, 1.2), 0.13, 'Toy', '#111111', seg=12, f=CHINA)
    return m


def Sprinkler():
    m = _new('Sprinkler'); m.toy('cyl', (0, 0, -0.15), 0.26, 0.34, 'Toy', '#e8b62a', seg=16, bevel=0.05); m.toy('tube', [(-0.62, 0, 0.02), (0, 0, -0.08), (0.62, 0, 0.02)], 0.11, 'Toy', BRASS, seg=10, smooth_path=3, fin=GOLD); m.toy('ball', (0, 0, 0.05), 0.17, 'Toy', '#c8281e', seg=12); return m


def Tyre():
    m = _new('Tyre'); z, r, h = -15.0, 2.6, 0.62
    with m.inside(at((0, 0, z), (90, 0, 0))):
        m.toy('lathe', [(r - h + 0.02, -0.85), (r - 0.2, -1.0), (r + 0.3, -0.98), (r + h, -0.72), (r + h + 0.04, 0), (r + h, 0.72), (r + 0.3, 0.98), (r - 0.2, 1.0), (r - h + 0.02, 0.85), (r - h + 0.16, 0.62), (r + h - 0.18, 0.5), (r + h - 0.18, -0.5), (r - h + 0.16, -0.62), (r - h + 0.02, -0.85)], 'Toy', '#232427', seg=56, smooth=30, caps=False, fin=RUBBER)
        for i in range(44): a = i * 2 * math.pi / 44; m.toy('box', (math.cos(a) * (r + h + 0.02), math.sin(a) * (r + h + 0.02), 0.36 * (1 if i % 2 else -1)), (0.12, 0.26, 0.62), 'Toy', '#1b1c1e', rot=(0, 0, math.degrees(a)), fin=RUBBER)
        for s in (-1, 1): m.toy('ring', (0, 0, s * 1.0), r + 0.1, 0.05, 'Toy', '#e8e4d8', seg=56, sides=6)
    m.tube([(0, 0, 0.2), (0.03, 0, -7), (0, 0, z + r + h + 0.1)], 0.12, 'Weave', '#d8c49a', seg=10, smooth_path=4); m.ring((0, 0, z + r), h + 0.42, 0.12, 'Weave', '#d8c49a', seg=24, rot=(0, 90, 0))
    return m


def _wave(x, z, k=1.0): return 0.10 * k * math.sin(x * 2.1 + z * 0.5) + 0.07 * k * math.sin(x * 3.7 - z * 0.9)


def Towel():
    m = _new('Towel'); m.cloth(lambda u, v: ((u - 0.5) * 5.4, _wave((u - 0.5) * 5.4, v * 8.8, 1.2) * min(1, v * 3), -v * 8.8), 30, 34, 'Weave', '#f2eee4', thick=0.08, tint=lambda u, v: '#3f8fb0' if int(v * 17) % 2 and 0.06 < v < 0.94 else '#f4f0e6'); return m


def Shirt():
    m = _new('Shirt'); red = '#d8503c'
    def body(u, v): w = 2.2 + 0.15 * v; s = 0.16 + 0.10 * math.sin(math.pi * u); return ((u - 0.5) * 2 * w, _wave(u * 4, v * 6), -0.1 - v * 6.7)
    for s in (-1, 1): m.cloth(lambda u, v: tuple(Vector(body(u, v)) + Vector((0, s * 0.12, 0))), 24, 26, 'Weave', red, thick=0.05, tint=lambda u, v: '#f4e8d0' if int(u * 12) % 3 == 0 or int(v * 16) % 4 == 0 else red)
    for s in (-1, 1): m.tube([(s * 2.0, 0, -0.8), (s * 2.6, 0, -2.6), (s * 3.0, 0, -4.6)], [0.5, 0.52, 0.48], 'Weave', red, seg=14, flat=0.45, smooth_path=4); m.ring((s * 3.0, 0, -4.55), 0.44, 0.09, 'Weave', '#f4e8d0', seg=16)
    m.box((0, 0, -0.15), (1.7, 0.4, 0.5), 'Weave', '#f4e8d0', bevel=0.12)
    for i in range(5): m.toy('cyl', (0, 0.22, -0.9 - i * 1.25), 0.12, 0.05, 'Toy', '#ffffff', rot=(90, 0, 0), seg=12); m.toy('cyl', (0, -0.22, -0.9 - i * 1.25), 0.12, 0.05, 'Toy', '#ffffff', rot=(90, 0, 0), seg=12)
    return m


def Trousers():
    m = _new('Trousers'); blue = '#3a5f96'; m.box((0, 0, -0.3), (3.9, 0.42, 0.6), 'Weave', shade(blue, 0.85), bevel=0.1)
    m.cloth(lambda u, v: ((u - 0.5) * (3.8 + 0.3 * v), 0, -0.4 - v * 3.0), 16, 8, 'Weave', blue, thick=0.32)
    for s in (-1, 1): m.tube([(s * 1.12, 0, -2.8), (s * 1.35, 0.05, -5.8), (s * 1.62, 0, -9.4)], [0.86, 0.74, 0.66], 'Weave', blue, seg=18, flat=0.5, smooth_path=5); m.ring((s * 1.62, 0, -9.3), 0.6, 0.1, 'Weave', '#c8d4e4', seg=18); m.box((s * 1.0, -0.24, -1.5), (1.0, 0.06, 1.1), 'Weave', shade(blue, 1.15), bevel=0.02)
    m.box((1.5, -0.36, -5.4), (0.9, 0.05, 1.0), 'Weave', '#d8503c', rot=(4, 0, 8), bevel=0.02)
    return m


def Bee():
    m = _new('Bee'); m.join(pack('bug_bee', 9.0, bevel=0, smooth=75, look={'black': ('Weave', '#2a2018'), 'yellow': ('Weave', '#f0b424')}), at((0, 0, -0.3), (0, 0, 180))); return m


def Sails():
    m = _new('Sails'); m.toy('cyl', (0, 0.05, 0), 0.45, 0.8, 'Toy', '#c8402c', rot=(90, 0, 0), seg=20, bevel=0.08); m.toy('ball', (0, 0.5, 0), (0.42, 0.3, 0.42), 'Toy', BRASS, seg=18, fin=GOLD)
    for i in range(4):
        with m.inside(turn(y=i * 90)):
            m.box((0, 0, 2.7), (0.2, 0.14, 5.0), 'Rough', '#8a6038', bevel=0.03, seg=1)
            for k in range(8): m.box((0.0, 0.02, 0.8 + k * 0.62), (1.22, 0.08, 0.10), 'Rough', '#a87a4a')
            for s in (-0.58, 0.58): m.box((s, 0.02, 2.95), (0.10, 0.09, 4.5), 'Rough', '#a87a4a')
            m.quad([(-0.56, -0.03, 0.8), (0.56, -0.03, 0.8), (0.56, -0.03, 5.15), (-0.56, -0.03, 5.15)], 'Weave', '#f2ead6' if i % 2 else '#e8a03a')
    return m


def Tongue():
    m = _new('Tongue'); m.blob([((0, 0, 0), (0.36, 0.40, 0.24)), ((0, -0.1, 0.02), (0, -0.55, 0.0), 0.24, 0.16)], 'Toy', '#e8607a', voxel=0.035, smooth=5, faces=900, alpha=CHINA); return m


def TongueArm():
    m = _new('TongueArm'); m.toy('tube', [(0, t, 0) for t in np.linspace(0, 1, 9)], [0.15, 0.14, 0.12, 0.11, 0.10, 0.10, 0.11, 0.12, 0.15], 'Toy', '#e8607a', seg=12, fin=CHINA); return m


MOVING = {f.__name__: f for f in (Mower, Sprinkler, Tyre, Towel, Shirt, Trousers, Bee, Sails, Tongue, TongueArm)}


# ---------------------------------------------------------------- the leaves

def leaves():
    import textures; textures.__dict__.update({k: v for k, v in globals().items() if k not in textures.__dict__ and not k.startswith('__')}); textures.OUT = OWN
    kit.clear(); m = Model('leaves', house=False); r = np.random.default_rng(80)
    def blade(a, b, w, col, fold=0.0, sides=9):
        """One leaf from a to b, w wide in its middle."""
        a, b = Vector(a), Vector(b); d = b - a; s = d.cross(Vector((0, 0, 1))).normalized(); bm = bmesh.new(); rows = []
        for i in range(sides + 1): t = i / sides; k = math.sin(math.pi * min(1, t * 0.92 + 0.08)) ** 0.8 * (1 - t ** 6) * w / 2; p = a + d * t; rows.append((bm.verts.new(p + s * k + Vector((0, 0, fold * k))), bm.verts.new(p), bm.verts.new(p - s * k + Vector((0, 0, fold * k)))))
        for p, q in zip(rows, rows[1:]):
            for i in (0, 1): bm.faces.new((p[i], q[i], q[i + 1], p[i + 1]))
        m.add(bm, 'Toy', col, None, smooth=80, alpha=MATT)
    G = ['#5f8f35', '#6f9f3c', '#4f7f2f', '#82ad48', '#43702b']; g = lambda: shade(G[int(r.integers(5))], r.uniform(0.9, 1.12))
    for i in range(46):   # grass: lower left, from the bottom edge up
        x = -1 + r.uniform(-0.62, 0.62); h = r.uniform(0.9, 1.88); lean = (x + 1) * 0.55 + r.uniform(-0.25, 0.25); p = [Vector((x, -2.02, i * 0.004)), Vector((x + lean * 0.35, -2 + h * 0.55, i * 0.004)), Vector((x + lean, -2 + h, i * 0.004))]; p[2].x = min(-0.05, max(-1.95, p[2].x)); m.tube(p, [0.034, 0.028, 0.004], 'Toy', g(), seg=5, flat=0.3, smooth_path=4, alpha=MATT)
    m.tube([(1, -2.02, 0), (1.05, -1.0, 0), (1.0, -0.25, 0)], [0.035, 0.025, 0.01], 'Toy', '#6a5238', seg=6, alpha=MATT)   # apple: lower right
    for i in range(15): y = -1.75 + i * 0.105; s = 1 if i % 2 else -1; e = (1 + s * r.uniform(0.45, 0.9), y + r.uniform(0.25, 0.55), 0.03 + i * 0.01); blade((1.02, y, 0.02 + i * 0.01), e, r.uniform(0.30, 0.42), g(), 0.35)
    blade((1.0, -0.5, 0.2), (1.02, -0.04, 0.2), 0.34, g(), 0.35)
    m.tube([(-1, -0.02, 0), (-1, 1.6, 0)], [0.04, 0.015], 'Toy', '#7a9a48', seg=6, alpha=MATT)   # a vegetable's leaf: upper left
    for i, (y, L, w) in enumerate(((0.35, 0.62, 0.42), (0.75, 0.80, 0.50), (1.15, 0.66, 0.42))):
        for s in (-1, 1): blade((-1, y, 0.02 * i), (-1 + s * L, y + 0.34, 0.05 + 0.02 * i), w, g(), 0.3)
    blade((-1, 1.2, 0.1), (-1, 1.97, 0.12), 0.62, g(), 0.3)
    for i in range(18): a = i * 2 * math.pi / 18; blade((1 + math.cos(a) * 0.22, 1 + math.sin(a) * 0.22, 0.02 * (i % 2)), (1 + math.cos(a) * 0.95, 1 + math.sin(a) * 0.95, 0.03 * (i % 2)), 0.30, shade('#f4f2ee', r.uniform(0.93, 1.0)), 0.15)   # a flower
    m.ball((1, 1, 0.05), (0.30, 0.30, 0.12), 'Toy', '#c8962a', seg=20, alpha=MATT)
    m.objects(); textures.flat(None, (1024, 1024), os.path.join(WORK, 'Twig_raw.png'), 4, 4); textures.cut('Twig', 0)


if __name__ == '__main__' and sys.argv[1:] == ['leaves']: leaves()
