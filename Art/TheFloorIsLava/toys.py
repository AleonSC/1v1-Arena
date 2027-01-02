"""What storage doesn't have: toys, boxes, the odd kitchen machine, and what swings, rolls and floats.

House.cs says how large each of them is to stand on. A model stands on its foot in the middle of the floor and faces -y;
what hangs has the end of its cord (at the ceiling) at the origin.
"""
from base import *
import random
import things, props
from things import stored

PLAN = json.load(open(os.path.join(HERE, 'layout.json')))
kit.MATERIALS.update({'Sky': ('Smooth', 1.0, 0.5, 0.0), 'Stars': ('Stars', 1.6, 0.12, 0.0), 'Leaves': ('Leaves', 1.8, 0.12, 0.0)})
KIDS = ['#e0452f', '#2f7fd0', '#f2b32c', '#3fa85a', '#8a52c0', '#ee7f2e']


def bolt(m, c, r=0.014, rot=(0, 0, 0)): m.ball(c, (r, r, r * 0.6), 'Steel', BRASS, seg=10, rot=rot)


def folded(name, tilt, hinge, above, drop=()):
    """The grand piano with its lid down: what is higher than `above` turns by tilt degrees round a line along y at hinge (x, z)."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    m = stored(name); t = Matrix.Translation((hinge[0], 0, hinge[1])) @ turn(y=tilt) @ Matrix.Translation((-hinge[0], 0, -hinge[1]))
    for b in m.bins.values():
        e = np.array([(f[i], f[(i + 1) % len(f)]) for f in b['f'] for i in range(len(f))]); n = len(b['v'])
        _, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(n, n)), directed=False)
        v = np.array(b['v']); high = np.full(which.max() + 1, -9.0); np.maximum.at(high, which, v[:, 2]); wide = np.zeros(which.max() + 1)
        for i in range(which.max() + 1): p = v[which == i]; wide[i] = np.ptp(p[:, 0]) * np.ptp(p[:, 1])
        lid, gone = (high > above) & (wide > 0.5), (high > above) & (wide <= 0.5)
        b['v'] = [tuple(t @ Vector(p)) if lid[which[i]] else (0, 0, 0.6) if gone[which[i]] else tuple(p) for i, p in enumerate(v)]
    return m


def Piano():
    m = folded('Piano', -32.6, (0.755, 0.972), 1.02)
    m.box((0.05, -0.42, 0.985), (0.34, 0.24, 0.012), 'Plastic', '#f2eee4', rot=(0, 0, 8), bevel=0.003)
    return m


def ToyChest():
    m = Model('ToyChest'); W, D, H = 1.2, 0.7, 0.55
    m.box((0, 0, 0.255), (W - 0.06, D - 0.06, 0.43), 'Wood', '#3f86b8', bevel=0.012)
    for x in (-1, 1):
        for y in (-1, 1): m.box((x * (W / 2 - 0.045), y * (D / 2 - 0.045), 0.235), (0.08, 0.08, 0.47), 'Wood', '#e8dfc8', bevel=0.012)
    m.box((0, 0, H - 0.04), (W, D, 0.08), 'Wood', '#e0452f', bevel=0.022, seg=3)
    m.box((0, -D / 2 + 0.005, H - 0.11), (0.13, 0.03, 0.10), 'Steel', BRASS, bevel=0.008); m.cyl((0, -D / 2 - 0.012, H - 0.12), 0.013, 0.012, 'Steel', INK, rot=(90, 0, 0), seg=12)
    m.text('TOYS', (0, -D / 2 + 0.022, 0.235), 0.22, 'Paint', '#f6d264', deep=0.008)
    for s in (-1, 1):
        star = [(math.cos(math.pi / 2 + i * math.pi / 5) * (0.075 if i % 2 == 0 else 0.032), math.sin(math.pi / 2 + i * math.pi / 5) * (0.075 if i % 2 == 0 else 0.032)) for i in range(10)]
        m.slab(star, 0.012, 'Paint', '#f6d264', at((s * 0.44, -D / 2 + 0.03, 0.235), (90, 0, 0)), bevel=0.003)
        m.tube([(s * (W / 2 - 0.02), -0.11, 0.33), (s * (W / 2 + 0.03), -0.09, 0.29), (s * (W / 2 + 0.03), 0.09, 0.29), (s * (W / 2 - 0.02), 0.11, 0.33)], 0.014, 'Cloth', '#c9a06a', seg=8, smooth_path=4)
    return m


def block(letters, tone):
    m = Model('Block'); s = 0.64
    m.box((0, 0, s / 2), (s - 0.012, s - 0.012, s - 0.012), 'Wood', '#d9b478', bevel=0.02, seg=3)
    for i in range(4):
        keep, m.place = m.place, m.place @ turn(z=90 * i); c = KIDS[(tone + i) % 6]
        for a in (-1, 1): m.box((0, -s / 2 + 0.002, s / 2 + a * (s / 2 - 0.045)), (s - 0.02, 0.016, 0.075), 'Paint', c, bevel=0.006, seg=1); m.box((a * (s / 2 - 0.045), -s / 2 + 0.002, s / 2), (0.075, 0.016, s - 0.11), 'Paint', c, bevel=0.006, seg=1)
        m.text(letters[i % len(letters)], (0, -s / 2 + 0.004, s / 2), 0.46, 'Paint', c, deep=0.010); m.place = keep
    m.box((0, 0, s - 0.006), (s - 0.16, s - 0.16, 0.012), 'Paint', KIDS[(tone + 4) % 6], bevel=0.004, seg=1)
    return m


def Block1(): return block('HOT', 0)
def Block2(): return block('LAVA', 2)
def Block3(): return block('RUN', 1)


def knitted(name, r, h, col, trim):
    """A round pouf: fat strands from a button on top to one below."""
    m = Model(name); n = 18; prof = [(0.0, 0.012), (r * 0.62, 0.0), (r * 0.9, h * 0.13), (r, h * 0.42), (r * 0.985, h * 0.66), (r * 0.88, h * 0.90), (r * 0.62, h * 0.995), (r * 0.25, h), (0.0, h * 0.965)]
    pts, _ = kit.spline([Vector((a, 0, b)) for a, b in prof], [1] * len(prof), 3)
    m.lathe([(max(0.0, p.x), p.z) for p in pts], 'Cloth', col, seg=n * 6, wave=lambda a, t: 1 + 0.05 * (abs(math.sin(a * n / 2)) ** 0.7 - 0.6) * math.sin(math.pi * min(1, t * 1.02)), smooth=70)
    m.ball((0, 0, h * 0.985), (0.055, 0.055, 0.022), 'Cloth', trim, seg=16)
    return m


def Pouf(): return knitted('Pouf', 0.55, 0.48, '#c9713f', '#7a3a22')
def Ottoman(): return knitted('Ottoman', 0.55, 0.48, '#b8527a', '#5e2440')
def Pouf2(): return knitted('Pouf2', 0.55, 0.48, '#d9a441', '#7a5420')


def Sill():
    """A doorstep as wide as the doorway, with a mat."""
    m = Model('Sill'); W, D, H = 2.4, 1.3, 0.12
    for i in range(5): y = -D / 2 + (i + 0.5) * D / 5; m.box((0, y, H / 2 - 0.01), (W, D / 5 - 0.006, H + 0.02), 'Panel', shade('#7a4a28', 0.92 + 0.05 * (i * 3 % 4)), bevel=0.014, seg=2)
    return m


def Mat(): m = Model('Mat'); m.box((0, 0, 0.004), (1.3, 0.75, 0.012), 'Cloth', '#4a3524', bevel=0.004); picture(m, 'Mat', (0, 0, 0.0108), 1.22, 0.61, rot=(-90, 0, 0)); return m


def bench(name, W):
    m = Model(name); D, H = 0.6, 0.5; n = 5
    for i in range(n): m.box((0, -D / 2 + (i + 0.5) * D / n, H - 0.025), (W, D / n - 0.012, 0.05), 'Wood', shade('#b07a45', 0.92 + 0.05 * (i * 2 % 3)), bevel=0.012)
    legs = [-W / 2 + 0.16, W / 2 - 0.16] + ([0] if W > 2.4 else [])
    for x in legs:
        for y in (-1, 1): m.box((x, y * (D / 2 - 0.07), (H - 0.05) / 2), (0.075, 0.075, H - 0.05), 'Wood', '#6b4326', bevel=0.012)
        m.box((x, 0, H - 0.10), (0.06, D - 0.12, 0.08), 'Wood', '#6b4326', bevel=0.01)
    m.box((0, 0, 0.17), (W - 0.32, 0.05, 0.06), 'Wood', '#6b4326', bevel=0.01)
    return m


def Bench(): return bench('Bench', 1.8)
def LongBench(): return bench('LongBench', 3.6)


def Laundry():
    """Everything nobody folded, in one heap: patches of cloth, each with its own colour, that sag where they meet."""
    m = Model('Laundry'); W, D, H = 4.4, 2.4, 0.5; r = random.Random(8); nx, ny = 104, 58
    tones = ['#e8dfc8', '#c0392f', '#2f6aa8', '#f0b429', '#3f7a4d', '#24324f', '#d9805c', '#f2eee4', '#7a5aa8', '#6fa8b8', '#b8b2a4', '#e4528f']
    seeds = []
    for _ in range(900):
        p = (r.uniform(-W / 2, W / 2), r.uniform(-D / 2, D / 2))
        if all((p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2 > 0.40 ** 2 for q, *_ in seeds): seeds.append((p, tones[len(seeds) * 5 % len(tones)], r.uniform(0, 6.28), r.uniform(0.6, 1.1)))
    bms = {}; S = np.array([s[0] for s in seeds])
    from mathutils import noise as nz
    def high(x, y):
        x2, y2 = x + 0.10 * nz.noise((x * 3, y * 3, 1.0)), y + 0.10 * nz.noise((x * 3, y * 3, 7.0))
        d = np.hypot(S[:, 0] - x2, S[:, 1] - y2); o = np.argsort(d); k = int(o[0]); rim = min(1.0, (d[o[1]] - d[o[0]]) / 0.13)
        ex, ey = 1 - abs(x) / (W / 2), 1 - abs(y) / (D / 2); body = min(1, (min(ex * W / 2, ey * D / 2) / 0.30)) ** 0.5
        a = seeds[k][2]; fold = 0.018 * math.sin((x * math.cos(a) + y * math.sin(a)) * 30 * seeds[k][3])
        return max(-0.05, (H + 0.02) * body + 0.05 * (rim - 1) + fold * rim + 0.03 * nz.noise((x * 2, y * 2, 3.0)) - (0.06 if body < 0.05 else 0)), k
    grid = [[None] * (nx + 1) for _ in range(ny + 1)]
    for j in range(ny + 1):
        for i in range(nx + 1):
            x, y = (i / nx - 0.5) * W, (j / ny - 0.5) * D; q = 0.06 * nz.noise((x * 1.7, y * 1.7, 5.0)); grid[j][i] = (x + q * (abs(x) > W / 2 - 0.05), y + q * (abs(y) > D / 2 - 0.05), *high(x, y))
    bm = bmesh.new(); vs = [[bm.verts.new(p[:3]) for p in row] for row in grid]; own = {}
    for j in range(ny):
        for i in range(nx): bm.faces.new((vs[j][i], vs[j][i + 1], vs[j + 1][i + 1], vs[j + 1][i])); own[len(own)] = [g[3] for g in (grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i])]
    before = len(m.bins.get(('Body', 'Cloth'), {}).get('c', ()))
    m.add(bm, 'Cloth', '#808080', smooth=80)
    c = m.bins[('Body', 'Cloth')]['c']
    for n, four in own.items(): c[before + n * 4:before + n * 4 + 4] = [(*rgb(seeds[k][1]), 0.0) for k in four]
    # A few things that can still be made out, and the basket it all came from.
    for x, y, a, col in ((-1.5, 0.35, 20, '#c0392f'), (0.9, -0.5, -35, '#2f6aa8'), (0.2, 0.62, 80, '#f0b429')):
        t = Matrix.Translation((x, y, H + 0.015)) @ turn(z=a)
        shirt = [(-0.17, -0.27), (0.17, -0.27), (0.17, 0.12), (0.30, 0.02), (0.38, 0.14), (0.18, 0.29), (0.07, 0.30), (0, 0.26), (-0.07, 0.30), (-0.18, 0.29), (-0.38, 0.14), (-0.30, 0.02), (-0.17, 0.12)]
        m.slab(shirt, 0.018, 'Cloth', col, t, bevel=0.007)
    for x, y, a in ((-0.5, -0.75, 15), (1.6, 0.5, 130)):
        m.tube([Matrix.Translation((x, y, H + 0.03)) @ turn(z=a) @ Vector(p) for p in ((0, 0, 0), (0.12, 0.01, 0.01), (0.22, 0.05, 0), (0.26, 0.14, 0), (0.27, 0.24, 0))], [0.05, 0.048, 0.05, 0.045, 0.03], 'Cloth', '#f2eee4', seg=10, flat=0.5, smooth_path=4)
    return m


def Stool():
    m = Model('Stool'); r, H = 0.28, 0.66
    m.lathe([(0, H - 0.075), (r - 0.03, H - 0.075), (r - 0.01, H - 0.06), (r, H - 0.04), (r - 0.008, H - 0.012), (r - 0.04, H), (0, H - 0.004)], 'Gloss', '#c0392f', seg=36); m.cyl((0, 0, H - 0.085), r - 0.03, 0.025, 'Steel', STEEL, seg=36)
    for i in range(4):
        a = math.radians(45 + 90 * i); p = lambda k, z: (math.cos(a) * k, math.sin(a) * k, z); m.tube([p(0.15, H - 0.09), p(0.23, 0.0)], 0.017, 'Steel', STEEL, seg=10)
    m.ring((0, 0, 0.24), 0.2, 0.011, 'Steel', STEEL, seg=32)
    return m


def Counter():
    m = Model('Counter'); W, D, H = 1.5, 0.66, 0.92
    m.box((0, 0.01, 0.48), (W - 0.02, D - 0.06, 0.80), 'Paint', '#e9e5da', bevel=0.004); m.box((0, 0.04, 0.045), (W - 0.04, D - 0.12, 0.09), 'Paint', '#2a2a2e'); m.box((0, 0, H - 0.022), (W + 0.02, D, 0.044), 'Stone', '#4a4744', bevel=0.008)
    for i in range(3):
        x = (i - 1) * (W / 3 - 0.008); m.box((x, -D / 2 + 0.03, 0.47), (W / 3 - 0.02, 0.024, 0.74), 'Paint', '#f2eee4', bevel=0.006)
        m.box((x, -D / 2 + 0.004, 0.76), (0.2, 0.014, 0.014), 'Steel', STEEL, bevel=0.005); [m.box((x + s * 0.085, -D / 2 + 0.012, 0.76), (0.012, 0.024, 0.012), 'Steel', STEEL) for s in (-1, 1)]
    return m


def Toaster():
    """For very large slices."""
    m = Model('Toaster'); W, D, H = 0.56, 0.40, 0.36
    ring = lambda x, k: [(x, p[0] * k, 0.03 + (H - 0.03) / 2 + p[1] * k) for p in props.rounded(D, H - 0.03, 0.10, 6)]
    props.loft(m, [ring(-W / 2 + 0.03, 0.9), ring(-W / 2 + 0.035, 0.985), ring(-W / 2 + 0.06, 1), ring(W / 2 - 0.06, 1), ring(W / 2 - 0.035, 0.985), ring(W / 2 - 0.03, 0.9)], 'Steel', '#d9d4c8', caps=(True, True), smooth=50)
    for s in (-1, 1): m.box((s * (W / 2 - 0.018), 0, H / 2 + 0.01), (0.036, D - 0.06, H - 0.07), 'Gloss', '#c0392f', bevel=0.016, seg=3)
    for y in (-0.085, 0.085):
        m.box((0, y, H - 0.004), (0.40, 0.066, 0.012), 'Plastic', INK, bevel=0.004); m.box((0, y, H - 0.035), (0.36, 0.036, 0.075), 'Cloth', '#c98a45', bevel=0.014)
    m.box((W / 2 + 0.008, 0, 0.24), (0.05, 0.07, 0.024), 'Gloss', INK, bevel=0.008); m.cyl((W / 2 + 0.002, 0.0, 0.1), 0.03, 0.02, 'Steel', STEEL, rot=(0, 90, 0), seg=18)
    for x in (-1, 1):
        for y in (-1, 1): m.cyl((x * 0.2, y * 0.13, 0.015), 0.022, 0.03, 'Rubber', INK, seg=12)
    m.box((0, -D / 2 - 0.002, 0.18), (0.2, 0.006, 0.03), 'Glow', '#ff5a20', alpha=0.0)
    return m


def Box():
    """A cardboard box that has been through a lot. Most of it is under when it floats."""
    m = Model('Box'); s, h = 0.95, 0.6; c = '#b98a55'
    m.box((0, 0, h / 2), (s, s, h), 'Cardboard', c, bevel=0.012)
    for x in (-1, 1): m.box((x * (s / 4 + 0.001), 0, h + 0.003), (s / 2 - 0.006, s - 0.01, 0.008), 'Cardboard', shade(c, 1.08), rot=(0, x * -0.7, 0), bevel=0.003, seg=1)
    m.box((0, 0, h + 0.009), (0.085, s + 0.006, 0.003), 'Gloss', '#d9b878'); [m.box((0, y * (s / 2 + 0.002), h - 0.09), (0.085, 0.003, 0.2), 'Gloss', '#d9b878') for y in (-1, 1)]
    m.text('THIS SIDE UP', (0, -s / 2 - 0.0005, h - 0.12), 0.085, 'Plastic', '#4a2f1a', deep=0.0008); m.text('MOVING', (0.0, s / 2 + 0.0005, h - 0.14), 0.13, 'Plastic', '#4a2f1a', deep=0.0008, rot=(90, 0, 180))
    m.text('FRAGILE', (-0.27, 0.02, h + 0.0085), 0.1, 'Plastic', '#b3271e', deep=0.001, rot=(0, 0, 90))
    return m


def Seat():
    """A cushion off some sofa: thick, square, buttoned."""
    m = Model('Seat'); s, h = 0.95, 0.6
    n = 14; bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=n, use_grid_fill=True)
    for v in bm.verts:
        p = v.co * 2; k = 6; f = (abs(p.x) ** k + abs(p.y) ** k + abs(p.z) ** k) ** (-1 / k)
        d = min(((p.x - a) ** 2 + (p.y - b) ** 2) ** 0.5 for a in (-0.45, 0.45) for b in (-0.45, 0.45)); dent = 0.10 * math.exp(-(d / 0.16) ** 2) if p.z > 0.9 else 0
        v.co = Vector((p.x * f * s / 2 * 1.01, p.y * f * s / 2 * 1.01, h / 2 + p.z * f * h / 2 * 1.02 - dent * h / 2))
    m.add(bm, 'Cloth', '#b54a3a', smooth=80)
    for a in (-0.45, 0.45):
        for b in (-0.45, 0.45): m.ball((a * s / 2, b * s / 2, h * 0.955), (0.026, 0.026, 0.012), 'Cloth', '#6a241c', seg=14)
    for z in (0.09, h - 0.09):
        e = props.rounded(s - 0.01, s - 0.01, 0.16, 6); m.tube([(x, y, z) for x, y in e + e[:1]], 0.012, 'Cloth', '#6a241c', seg=8, caps=False)
    return m


def Cushion():
    """To throw. The game picks its colour."""
    m = Model('Cushion'); m.tint = 1.0; s = 0.66; n = 16; bm = bmesh.new()
    for side in (1, -1):
        g = []
        for j in range(n + 1):
            for i in range(n + 1): u, v = i / n * 2 - 1, j / n * 2 - 1; p = (1 - u ** 4) * (1 - v ** 4); g.append(bm.verts.new((u * s / 2 * (1 - 0.07 * (1 - v * v)), v * s / 2 * (1 - 0.07 * (1 - u * u)), 0.085 + side * 0.084 * p ** 0.55)))
        for j in range(n):
            for i in range(n): q = [g[j * (n + 1) + i], g[j * (n + 1) + i + 1], g[(j + 1) * (n + 1) + i + 1], g[(j + 1) * (n + 1) + i]]; bm.faces.new(q if side > 0 else q[::-1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); m.add(bm, 'Cloth', '#ffffff', smooth=80)
    e = [(-1, -1), (1, -1), (1, 1), (-1, 1), (-1, -1)]
    for (x0, y0), (x1, y1) in zip(e, e[1:]):
        m.tube([(u * s / 2 * (1 - 0.07 * (1 - v * v)), v * s / 2 * (1 - 0.07 * (1 - u * u)), 0.085) for u, v in ((x0 + (x1 - x0) * t / 8, y0 + (y1 - y0) * t / 8) for t in range(9))], 0.012, 'Cloth', '#ffffff', seg=6, alpha=0.5)
        m.tube([(x0 * s / 2, y0 * s / 2, 0.085), (x0 * s / 2 * 1.10, y0 * s / 2 * 1.10, 0.075), (x0 * s / 2 * 1.17, y0 * s / 2 * 1.17, 0.05)], [0.013, 0.024, 0.03], 'Cloth', '#ffffff', seg=8, alpha=0.5)
    return m


# ---------------------------------------------------------------- the railway

def wheels(m, y, r=0.095, c='#f2b32c'):
    for s in (-1, 1):
        m.cyl((s * 0.235, y, r), r, 0.05, 'Wood', c, rot=(0, 90, 0), seg=24, bevel=0.008); m.cyl((s * 0.265, y, r), 0.03, 0.02, 'Steel', STEEL, rot=(0, 90, 0), seg=14)
    m.cyl((0, y, r), 0.016, 0.44, 'Steel', STEEL, rot=(0, 90, 0), seg=10)


def Engine():
    """Its foot is on the track, and its top is flat enough to stand on."""
    m = Model('Engine'); W, L, H = 0.62, 1.0, 0.5
    m.box((0, 0, 0.145), (W - 0.12, L - 0.02, 0.09), 'Wood', '#24324f', bevel=0.014)
    for y in (-0.30, 0.0, 0.30): wheels(m, y)
    m.cyl((0, -0.16, 0.335), 0.165, 0.62, 'Gloss', '#e0452f', rot=(90, 0, 0), seg=32, bevel=0.02); m.cyl((0, -0.475, 0.335), 0.172, 0.03, 'Steel', BRASS, rot=(90, 0, 0), seg=32, bevel=0.006)
    for y in (-0.30, -0.02): m.ring((0, y, 0.335), 0.166, 0.010, 'Steel', BRASS, rot=(90, 0, 0), seg=32, sides=6)
    m.box((0, 0.31, 0.32), (W, 0.36, 0.30), 'Gloss', '#e0452f', bevel=0.02); m.box((0, 0.31, H - 0.02), (W + 0.03, 0.42, 0.04), 'Gloss', '#24324f', bevel=0.014, seg=3)
    for s in (-1, 1): m.box((s * W / 2, 0.31, 0.375), (0.012, 0.20, 0.13), 'Gloss', '#f6d264', bevel=0.004)
    m.box((0, -0.17, H - 0.012), (0.34, 0.60, 0.024), 'Wood', '#24324f', bevel=0.008)
    m.lathe([(0.05, 0.42), (0.05, 0.53), (0.085, 0.60), (0.085, 0.62), (0.06, 0.62), (0.055, 0.60)], 'Steel', BRASS, c=(0, -0.40, 0), seg=24, caps=False); m.ball((0, -0.51, 0.335), (0.06, 0.03, 0.06), 'Glow', '#ffd98a', seg=16)
    m.slab([(-0.24, 0), (0.24, 0), (0.17, 0.12), (-0.17, 0.12)], 0.05, 'Steel', '#f2b32c', at((0, -0.50, 0.03), (75, 0, 0)), bevel=0.008)
    return m


def Wagon():
    m = Model('Wagon'); W, L, H = 0.62, 1.0, 0.5
    m.box((0, 0, 0.145), (W - 0.12, L - 0.06, 0.09), 'Wood', '#24324f', bevel=0.014)
    for y in (-0.30, 0.30): wheels(m, y, c='#e0452f')
    for s in (-1, 1):
        for k in range(3): m.box((s * (W / 2 - 0.018), 0, 0.225 + k * 0.095), (0.034, L - 0.06, 0.085), 'Wood', '#3fa85a', bevel=0.010, alpha=1.0); m.box((0, s * (L / 2 - 0.048), 0.225 + k * 0.095), (W - 0.02, 0.034, 0.085), 'Wood', '#3fa85a', bevel=0.010, alpha=1.0)
        for y in (-0.42, 0, 0.42): m.box((s * (W / 2 + 0.002), y, 0.32), (0.018, 0.05, 0.30), 'Wood', '#f2b32c', bevel=0.005)
    for i in range(4): m.box((-0.206 + i * 0.137, 0, H - 0.03), (0.128, L - 0.12, 0.05), 'Wood', shade('#d9b478', 0.9 + 0.06 * (i * 2 % 3)), bevel=0.012)
    m.tube([(0, -L / 2 + 0.02, 0.15), (0, -L / 2 - 0.07, 0.14), (0, -L / 2 - 0.12, 0.17)], 0.016, 'Steel', STEEL, seg=8)
    return m


def Track():
    """The loop, on blocks over the carpet. Its middle is at the origin."""
    m = Model('Track'); t = PLAN['track']; H, R = t['half'], t['round']
    loop = [(-R, -H + 2 * H * i / 8) for i in range(8)] + [(-R * math.cos(a), H + R * math.sin(a)) for a in (math.pi * i / 20 for i in range(20))] + [(R, H - 2 * H * i / 8) for i in range(8)] + [(R * math.cos(a), -H - R * math.sin(a)) for a in (math.pi * i / 20 for i in range(20))]
    n = len(loop); P = [spot(*p) for p in loop]; side = []
    for i in range(n): d = (P[(i + 1) % n] - P[i - 1]).normalized(); side.append(Vector((-d.y, d.x, 0)))
    def strip(o0, o1, z0, z1, mat, col):
        bm = bmesh.new(); rows = [[bm.verts.new(P[i] + side[i] * o + Vector((0, 0, z))) for o, z in ((o0, z0), (o1, z0), (o1, z1), (o0, z1))] for i in range(n)]
        for i in range(n):
            a, b = rows[i], rows[(i + 1) % n]
            for k in range(4): bm.faces.new((a[k], a[(k + 1) % 4], b[(k + 1) % 4], b[k]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, mat, col, smooth=35)
    strip(-0.31, 0.31, 0.02, 0.055, 'Wood', '#c99b62'); [strip(o - 0.03, o + 0.03, 0.05, 0.082, 'Steel', STEEL) for o in (-0.235, 0.235)]
    for i in range(0, n, 2): m.box(tuple(P[i] + Vector((0, 0, 0.055))), (0.09, 0.66, 0.022), 'Wood', '#7a4a28', bevel=0.005, seg=1, rot=(0, 0, math.degrees(math.atan2(side[i].y, side[i].x)) - 90))
    for i in range(0, n, 7): m.box(tuple(P[i] + Vector((0, 0, 0.0))), (0.2, 0.7, 0.08), 'Paint', KIDS[i // 7 % 6], bevel=0.01, rot=(0, 0, math.degrees(math.atan2(side[i].y, side[i].x)) - 90))
    return m


# ---------------------------------------------------------------- what hangs: the origin is where the cord meets the ceiling

def cord(m, length, top='#e8dfc8', r=0.011): m.lathe([(0.085, -0.05), (0.09, -0.02), (0.09, 0)], 'Paint', top, seg=24); m.tube([(0, 0, -0.03), (0, 0, -length)], r, 'Plastic', INK, seg=8)


def length(name): return next(g['length'] for g in PLAN['grips'] if g['name'] == name)


def Lamp():
    m = Model('Lamp'); L = length('Lamp1'); z = -L
    cord(m, L - 0.36); prof = [(0.05, 0.40), (0.07, 0.36), (0.10, 0.33), (0.23, 0.27), (0.33, 0.16), (0.375, 0.04), (0.385, 0.0)]
    m.lathe(prof[::-1], 'Gloss', '#2f8f86', c=(0, 0, z), seg=40, caps=False); m.lathe([(r - 0.012, h - 0.006) for r, h in prof], 'Gloss', '#f6efdc', c=(0, 0, z), seg=40, caps=False)
    m.ring((0, 0, z), 0.385, 0.018, 'Steel', BRASS, seg=40, sides=8); m.lathe([(0.0, 0.05), (0.06, 0.07), (0.075, 0.13), (0.045, 0.21), (0.03, 0.26)], 'Glow', '#ffdca0', c=(0, 0, z), seg=20, alpha=0.0)
    return m


def Chandelier():
    m = Model('Chandelier'); L = length('Chandelier'); c = stored('Chandelier'); size = 1.12
    m.merge(c, move(0, 0, -L - 0.06) @ scale(size)); top = -L - 0.06 + 1.36 * size
    m.tube([(0, 0, 0), (0, 0, top - 0.02)], 0.014, 'Steel', BRASS, seg=8); m.lathe([(0.10, -0.06), (0.11, -0.02), (0.11, 0)], 'Steel', BRASS, seg=24); m.ring((0, 0, -L), 0.24, 0.02, 'Steel', BRASS, seg=28)
    return m


def Plane():
    """A toy biplane on a string. The hands go on its skid."""
    m = Model('Plane'); L = length('Plane'); m.place = move(0, 0, -L); red, cream = '#e0452f', '#f2e6c8'
    m.blob([((0, -0.42, 0.24), (0, 0.10, 0.25), 0.095, 0.105), ((0, 0.10, 0.25), (0, 0.62, 0.30), 0.10, 0.04)], 'Gloss', red, voxel=0.018, smooth=4, faces=900)
    for z, w in ((0.145, 1.28), (0.44, 1.44)): m.slab(props.rounded(w, 0.27, 0.12, 6), 0.022, 'Wood', cream, move(0, -0.18, z), bevel=0.008); [m.box((s * w * 0.36, -0.18, z + 0.011), (0.13, 0.272, 0.026), 'Paint', red, bevel=0.004, seg=1) for s in (-1, 1)]
    for s in (-1, 1):
        for y in (-0.27, -0.09): m.tube([(s * 0.46, y, 0.16), (s * 0.50, y, 0.445)], 0.010, 'Wood', '#7a4a28', seg=8)
        m.tube([(s * 0.05, -0.24, 0.16), (s * 0.15, -0.24, 0.0)], 0.011, 'Steel', STEEL, seg=8); m.cyl((s * 0.17, -0.24, 0.0), 0.07, 0.04, 'Rubber', INK, rot=(0, 90, 0), seg=20, bevel=0.012)
    m.tube([(-0.17, -0.24, 0), (0.17, -0.24, 0)], 0.012, 'Steel', STEEL, seg=8); m.slab(props.rounded(0.46, 0.15, 0.07, 5), 0.016, 'Wood', cream, move(0, 0.58, 0.295), bevel=0.005)
    m.slab([(0, 0), (0.17, 0), (0.15, 0.17), (0.07, 0.19)], 0.016, 'Paint', red, at((0.008, 0.66, 0.30), (90, 0, -90)), bevel=0.004)
    m.cyl((0, -0.525, 0.24), 0.034, 0.05, 'Steel', BRASS, rot=(90, 0, 0), seg=16); m.box((0, -0.545, 0.24), (0.46, 0.014, 0.05), 'Wood', '#c99b62', rot=(0, 28, 0), bevel=0.006)
    m.ball((0, 0.02, 0.385), (0.05, 0.05, 0.055), 'Cloth', '#7a4a28', seg=16); m.ring((0, -0.03, 0.39), 0.045, 0.012, 'Gloss', INK, rot=(80, 0, 0), seg=16, arc=360)
    m.tube([(0, -0.10, 0.46), (0, 0, 0.75), (0, 0.42, 0.33)], 0.005, 'Plastic', INK, seg=6); m.place = Matrix.Identity(4); cord(m, L - 0.75, r=0.006)
    return m


def Fan():
    """The one on the ceiling: the origin is its hub, and it turns round z as a whole. Three blades, the first towards the game's +x."""
    m = Model('Fan'); n = PLAN['fan']; L, up = n['blade'], PLAN['tall'] - n['at'][1]
    m.lathe([(0.0, -0.10), (0.05, -0.10), (0.14, -0.075), (0.17, 0.0), (0.16, 0.09), (0.09, 0.14), (0.03, 0.17)], 'Steel', BRASS, seg=32); m.tube([(0, 0, 0.1), (0, 0, up)], 0.022, 'Steel', BRASS, seg=12); m.lathe([(0.03, up - 0.12), (0.10, up - 0.03), (0.105, up)], 'Steel', BRASS, seg=24)
    m.lathe([(0, -0.20), (0.08, -0.185), (0.115, -0.13), (0.10, -0.09)], 'Glow', '#ffe0a8', seg=24, alpha=0.0)
    for i in range(3):
        keep, m.place = m.place, turn(z=180 - 120 * i)  # clockwise from above in the game is the other way round here
        m.box((0.24, 0, 0.0), (0.20, 0.07, 0.016), 'Steel', BRASS, bevel=0.005); m.slab(props.rounded(L - 0.22, 0.26, 0.10, 6), 0.022, 'Wood', '#7a4a28', at(((L + 0.26) / 2, 0, -0.005), (6, 0, 0)), bevel=0.007)
        m.tube([(L - 0.10, 0, 0.02), (L - 0.02, 0, -0.05), (L, 0, -0.02), (L - 0.02, 0, 0.03)], 0.012, 'Steel', BRASS, seg=8, smooth_path=3); m.place = keep
    return m


# ---------------------------------------------------------------- what rolls

def Vacuum():
    """A round one that goes about by itself. It doesn't mind the lava."""
    m = Model('Vacuum'); R, H = 0.55, 0.26
    m.lathe([(R - 0.07, 0.03), (R - 0.02, 0.045), (R, 0.08), (R, 0.17), (R - 0.02, 0.205), (R - 0.05, 0.215)], 'Plastic', '#2a2c32', seg=56); m.lathe([(R - 0.045, 0.205), (R - 0.06, 0.24), (R - 0.10, H), (0, H)], 'Gloss', '#e9e5da', seg=56)
    m.ring((0, 0, H - 0.002), 0.30, 0.008, 'Steel', STEEL, seg=48); m.cyl((0, 0, H + 0.002), 0.075, 0.016, 'Gloss', '#2f8f86', seg=28, bevel=0.005); m.ring((0, 0, H + 0.004), 0.092, 0.007, 'Glow', '#7af0d0', seg=32, alpha=0.0)
    m.lathe([(0.10, H - 0.01), (0.10, H + 0.03), (0.085, H + 0.042), (0, H + 0.042)], 'Gloss', '#24262c', c=(0, 0.33, 0), seg=28)
    for s in (-1, 1): m.ball((s * 0.13, -R + 0.055, 0.155), (0.035, 0.03, 0.045), 'Glow', '#8affdc', seg=16, alpha=0.0)
    m.tube([(-0.09, -R + 0.012, 0.10), (0, -R + 0.002, 0.075), (0.09, -R + 0.012, 0.10)], 0.008, 'Glow', '#8affdc', seg=8, smooth_path=5, alpha=0.0)
    return m


def OfficeChair(): return stored('OfficeChair')


def Bookcase():
    """It falls away from whoever runs into its books, so they are on what the game takes for its back."""
    m = Model('Bookcase'); m.merge(stored('Bookshelf'), turn(z=180)); m.box((0, -0.178, 1.0), (1.17, 0.02, 1.94), 'Wood', '#8a5a34'); return m


def Couch(): return props.Couch()


MOVING = [Box, Seat, Cushion, Engine, Wagon, Lamp, Chandelier, Plane, Fan, Vacuum, OfficeChair, Bookcase]
