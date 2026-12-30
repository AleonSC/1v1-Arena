"""What all three treehouses are made of: boards, rope, cloth, the tree and what lights them. On top of the living room's tools (Art/Den), which stay as they are."""
import math, os, random, sys
HERE = os.path.dirname(os.path.abspath(__file__)); os.environ.setdefault('DEN_WORK', os.path.join(HERE, 'work')); sys.path.insert(0, os.path.join(HERE, '..', '..', 'Art', 'Den'))
from base import *
import lounge, props, yard
from furniture import smooth_grid
from stored import stored

UP = Vector((0, 0, 1)); BARK = '#6b5340'; ROPE = '#c8b48a'; RAW = ('#9a734c', '#a9804f', '#8a5a34', '#b98650', '#94703f')
V = lambda *p: Vector(p)


def beam(m, a, b, w, h, col, mat='Panel', bevel=0.006, seg=1, up=UP, roll=0.0, r=random.Random(1)):
    """A piece of wood from a to b, w wide (level) and h high. The grain runs along it."""
    a, b = Vector(a), Vector(b); d = b - a; long = d.length; x = d / long; up = V(0, 1, 0) if abs(x.dot(up)) > 0.98 else Vector(up); y = up.cross(x).normalized(); z = x.cross(y)
    t = Matrix.Translation((a + b) / 2) @ Matrix(((x.x, y.x, z.x, 0), (x.y, y.y, z.y, 0), (x.z, y.z, z.z, 0), (0, 0, 0, 1))) @ turn(x=roll)
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(long, w, h), verts=bm.verts)
    if bevel: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, min(w, h, long) * 0.45), segments=seg, affect='EDGES', profile=0.5)
    lay = bm.loops.layers.uv.new('uv'); o = r.random(), r.random(); k = kit.MATERIALS[mat][1] or 1.0
    for f in bm.faces:
        side = abs(f.normal.y) > abs(f.normal.z)
        for l in f.loops: p = l.vert.co; l[lay].uv = ((p.z if side else p.y) / k + o[0], p.x / k + o[1])
    m.add(bm, mat, col, t, smooth=35 if bevel else 1, uv='own')


def post(m, x, y, z0, z1, w, col, **k): beam(m, (x, y, z0), (x, y, z1), w, w, col, **k)


def cutout(s0, s1, holes, least=0.02):
    """What's left between s0 and s1 once the holes [(from, to)] are taken out."""
    out, a = [], s0
    for h0, h1 in sorted(holes):
        if h0 - a > least: out.append((a, min(h0, s1)))
        a = max(a, h1)
    return out + ([(a, s1)] if s1 - a > least else [])


def upright(m, p0, p1, z0, top, cols, r, wide=0.13, holes=(), thick=0.024, ragged=0.0, mat='Panel'):
    """A wall of boards that stand, from p0 to p1. top(s): how high after s metres. holes: (s0, s1, z0, z1)."""
    p0, p1 = V(*p0, 0), V(*p1, 0); d = p1 - p0; long = d.length; d /= long; out = V(d.y, -d.x, 0); marks = [0.0]; stops = sorted({q for h in holes for q in h[:2]} | {long})
    while marks[-1] < long - 1e-4:
        s = marks[-1] + wide * r.uniform(0.75, 1.25); stop = next(q for q in stops if q > marks[-1] + 1e-4); marks.append(stop if s > stop - wide * 0.4 else s)
    for a, b in zip(marks, marks[1:]):
        mid = (a + b) / 2; col = shade(r.choice(cols), r.uniform(0.84, 1.10)); c = p0 + d * mid + out * r.uniform(-0.003, 0.004)
        for lo, hi in cutout(z0, top(mid) + r.uniform(-ragged, ragged), [(h[2], h[3]) for h in holes if h[0] - 1e-3 < mid < h[1] + 1e-3]): beam(m, c + UP * lo, c + UP * hi, b - a - 0.004, thick, col, mat, bevel=0.004, up=out, r=r)


def lying(m, p0, p1, z0, z1, high, cols, r, holes=(), ends=None, thick=0.022, mat='Panel', lap=4.0):
    """A wall of boards that lie on each other. ends(z): from where to where it goes at that height."""
    p0, p1 = V(*p0, 0), V(*p1, 0); d = p1 - p0; long = d.length; d /= long; out = V(d.y, -d.x, 0); n = round((z1 - z0) / high); h = (z1 - z0) / n
    for i in range(n):
        z = z0 + (i + 0.5) * h; a, b = ends(z) if ends else (0, long)
        for s, t in cutout(a, b, [(q[0], q[1]) for q in holes if q[2] < z < q[3]]): beam(m, p0 + d * s + UP * z, p0 + d * t + UP * z, thick, h + 0.012, shade(r.choice(cols), r.uniform(0.90, 1.08)), mat, bevel=0.003, roll=-lap if out.cross(d).z < 0 else lap, r=r)


def floor(m, x0, x1, y0, y1, z, cols, r, wide=0.14, thick=0.035, skip=None, along='x', mat='Panel'):
    """A deck. skip(across): what's cut out of the board there, as [(from, to)]."""
    a0, a1, c0, c1 = (x0, x1, y0, y1) if along == 'x' else (y0, y1, x0, x1); n = round((c1 - c0) / wide); w = (c1 - c0) / n
    for i in range(n):
        c = c0 + (i + 0.5) * w; e = 0.012
        for s, t in cutout(a0 + r.uniform(-e, e), a1 + r.uniform(-e, e), skip(c) if skip else []): beam(m, *((s, c, z - thick / 2), (t, c, z - thick / 2)) if along == 'x' else ((c, s, z - thick / 2), (c, t, z - thick / 2)), w - 0.007, thick, shade(r.choice(cols), r.uniform(0.86, 1.1)), mat, bevel=0.004, r=r)


def round_hole(x, y, rad):
    """For floor(): where a trunk comes through."""
    return lambda c: [(x - math.sqrt(rad * rad - (c - y) ** 2), x + math.sqrt(rad * rad - (c - y) ** 2))] if abs(c - y) < rad else []


def rope(m, pts, r=0.012, col=ROPE, fine=5, seg=7): m.tube(pts, r, 'Cloth', col, seg=seg, smooth_path=fine if len(pts) > 2 else 0)


def hang(a, b, sag, n=12):
    a, b = Vector(a), Vector(b); return [a.lerp(b, i / n) - UP * sag * 4 * (i / n) * (1 - i / n) for i in range(n + 1)]


def knot(m, c, q=0.026, col=ROPE): m.ball(c, (q, q, q * 0.8), 'Cloth', col, seg=9)


def bulbs(m, a, b, sag, n, cols, wire='#1f3a2a', big=1.0):
    """A string of lights."""
    line = hang(a, b, sag, 20); m.tube(line, 0.004, 'Plastic', wire, seg=5)
    for i in range(n): t = (i + 0.5) / n; p = Vector(a).lerp(Vector(b), t) - UP * sag * 4 * t * (1 - t); m.cyl(p - UP * 0.012, 0.009 * big, 0.024, 'Plastic', wire, seg=7); m.lathe([(0, -0.062), (0.010, -0.050), (0.017, -0.030), (0.010, -0.004)], 'Glow', cols[i % len(cols)], c=p - UP * 0.018, size=big, seg=10, caps=False, alpha=0.0)


def lantern(m, c, size=1.0, col='#2b2b30', glow='#ffc46a'):
    """Hangs from c."""
    c = Vector(c); keep, m.place = m.place, m.place @ at(c, size=size); m.ring((0, 0, -0.03), 0.026, 0.004, 'Steel', col, rot=(90, 0, 0), seg=16, sides=6); m.lathe([(0.020, -0.055), (0.075, -0.095), (0.075, -0.108), (0, -0.108)][::-1], 'Steel', col, seg=18)
    m.lathe([(0, -0.235), (0.048, -0.232), (0.056, -0.17), (0.044, -0.112), (0, -0.112)], 'Glow', glow, seg=16, alpha=0.0); m.lathe([(0, -0.262), (0.070, -0.262), (0.070, -0.236), (0, -0.236)], 'Steel', col, seg=18)
    for k in range(4): a = k * math.pi / 2 + 0.4; m.tube([(0.064 * math.cos(a), 0.064 * math.sin(a), -0.10), (0.070 * math.cos(a), 0.070 * math.sin(a), -0.17), (0.064 * math.cos(a), 0.064 * math.sin(a), -0.24)], 0.0045, 'Steel', col, seg=6)
    m.place = keep


def cloth(m, at_, col, mat='Cloth', nx=24, ny=16, uv=None, thick=0.006): smooth_grid(m, nx, ny, at_, mat, col, uv=uv, thick=thick)


def tyre(m, c, turned=24):
    p = Vector(c); m.ring(p, 0.245, 0.092, 'Rubber', '#26262a', rot=(90, 0, turned), seg=40, sides=14)
    for s in (-1, 1): m.ring(p + V(s * 0.02, 0, 0), 0.262, 0.081, 'Rubber', '#1b1b1e', rot=(90, 0, turned), seg=40, sides=10)


def sign(m, words, c, size, rot=(0, 0, 0), board='#b98650', ink='#f2eee4', pad=0.05, high=None, mat='Panel'):
    """A board with words on it, that faces -y before it's turned."""
    keep, m.place = m.place, m.place @ at(c, rot); lines = words.split('\n'); w = max(len(l) for l in lines) * size * 0.68 + pad * 2; h = high or len(lines) * size * 1.12 + pad * 1.3
    beam(m, (-w / 2, 0, 0), (w / 2, 0, 0), 0.022, h, board, mat, bevel=0.005)
    for i, l in enumerate(lines): m.text(l, (0, -0.0125, (len(lines) - 1) / 2 * size * 1.12 - i * size * 1.12 - size * 0.02), size, 'Paint', ink, deep=0.002, fine=1)
    for x in (-1, 1): m.cyl((x * (w / 2 - 0.022), -0.012, 0), 0.007, 0.006, 'Steel', '#a9adb1', rot=(90, 0, 0), seg=8)
    m.place = keep


def skull(m, c, s, rot=(0, 0, 0), col='#f2eee4', dark='#17161a', bones=True):
    """Flat, on cloth or on a board, and faces -y."""
    keep, m.place = m.place, m.place @ at(c, rot, s); f = 0.010 / s
    if bones:
        for q in (-1, 1): m.tube([(-0.62 * q, 0, -0.62), (0.62 * q, 0, 0.30)], 0.075, 'Paint', col, seg=8, flat=0.2, caps=True); [m.ball((q * x + dx, 0, z + dz), (0.105, f, 0.105), 'Paint', col, seg=12) for x, z, e in ((-0.62, -0.62, -1), (0.62, 0.30, 1)) for dx, dz in ((0.07 * e * q, -0.05 * e), (-0.05 * e * q, 0.07 * e))]
    m.ball((0, -f * 0.6, 0.14), (0.44, f * 1.3, 0.40), 'Paint', col, seg=26); m.box((0, -f * 0.6, -0.24), (0.42, f * 2.2, 0.26), 'Paint', col, bevel=f)
    for x in (-1, 1): m.ball((x * 0.17, -f * 1.7, 0.10), (0.115, f, 0.13), 'Paint', dark, seg=16)
    m.slab([(-0.055, 0), (0.055, 0), (0, 0.11)], f * 0.8, 'Paint', dark, m=move(0, -f * 1.4, -0.10) @ turn(x=90)); [m.box((x, -f * 1.8, -0.28), (0.018, f * 0.6, 0.17), 'Paint', dark) for x in (-0.12, -0.04, 0.04, 0.12)]; m.place = keep


# ---------------------------------------------------------------- the tree

def Oak(m, trunk, limbs, roots=True):
    """trunk: [(x, y, z, thick)]. limbs: the same, one list for each."""
    m.tube([p[:3] for p in trunk], [p[3] for p in trunk], 'Stone', BARK, seg=18, smooth_path=5)
    for l in limbs: m.tube([p[:3] for p in l], [p[3] for p in l], 'Stone', BARK, seg=12, smooth_path=5)
    if roots:
        q = trunk[1][3]
        for k in range(8): a = k * math.tau / 8 + 0.3; far = 1.5 + 0.35 * (k * 5 % 3); m.tube([(q * 0.55 * math.cos(a), q * 0.55 * math.sin(a), 0.42), (q * 1.12 * math.cos(a), q * 1.12 * math.sin(a), 0.12), (q * (0.9 + far) * math.cos(a + 0.1), q * (0.9 + far) * math.sin(a + 0.1), -0.05)], [q * 0.42, q * 0.36, q * 0.12], 'Stone', BARK, seg=9, smooth_path=4)
    r = random.Random(3)
    for k in range(3): z = 0.7 + 0.55 * k; a = r.uniform(3.4, 6.0); q = trunk[1][3] * 0.93; m.ring((q * math.cos(a), q * math.sin(a), z), 0.045, 0.018, 'Stone', shade(BARK, 0.9), rot=(90, 0, math.degrees(a) + 90), seg=16, sides=7)


def Leaves(clumps, seed=8, thick=680, tones=('#2f5a2a', '#3d6c2e', '#4d7f34', '#365f30')):
    """clumps: (x, y, z, how big). As in yard.py: a dark ball each, with leaves all over."""
    m = Model('Leaves'); r = random.Random(seed); sheets = {c: bmesh.new() for c in tones}
    for x, y, z, q in clumps:
        c = V(x, y, z); m.ball(c, (q * 0.72, q * 0.72, q * 0.54), 'Cloth', '#24441f', seg=12)
        for _ in range(int(thick * q * q)):
            d = V(r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1)).normalized(); yard.leaf(sheets[r.choice(tones)], c + V(d.x * q, d.y * q, d.z * q * 0.80) * r.uniform(0.70, 1.08), (d + V(r.gauss(0, 0.5), r.gauss(0, 0.5), r.gauss(0, 0.5))).normalized(), r.uniform(0.07, 0.12), r)
    for c, bm in sheets.items(): m.add(bm, 'Cloth', c, smooth=0)
    return m
