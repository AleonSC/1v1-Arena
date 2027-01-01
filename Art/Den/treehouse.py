"""The treehouse in the yard: a cabin that hangs on the oak, with a porch towards the house and stairs round the trunk. Nothing but the trunk and the stairs stands on the lawn. yard.py builds it
into the yard and lights it along with the rest.

Its measures are in Sim/Treehouse.cs, by way of layout.json. It's built in measures of its own: the trunk stands at (0, 0), the porch is at -y (in the yard that's towards the house), and +x is towards
the near fence. HOME is where that is. Parts: 'TreeRoof', 'TreeNear', 'TreeFar', 'TreeLeft' and 'TreeRight' come off for whoever looks into it from outside (Den/DenYard.cs).
"""
import contextlib, random
from base import *
import lounge, props
from furniture import smooth_grid
from stored import stored

UP = Vector((0, 0, 1)); BARK, ROPE = '#6b5340', '#c8b48a'
V = lambda *p: Vector(p)
TX, TZ, F, LEFT_, RIGHT_, NEAR_, FAR_, DOOR0, DOOR1, PORCH_, PORCH0, PORCH1, EAVE, PEAK, FIRST, ROUND, STEPS, RAD = PLAN['treehouse']; THINGS = PLAN['treethings']
HOME = standing(TX, TZ, 0, 270); own = lambda x, z: (TZ - z, x - TX)  # from the plan to its own measures
X0, X1, Y0, Y1 = TZ - FAR_, TZ - NEAR_, LEFT_ - TX, RIGHT_ - TX  # the cabin
PX, PX1, PY = TZ - PORCH1, TZ - PORCH0, PORCH_ - TX               # the porch: from there, to there, and how far out
MID = (X0 + X1) / 2; RISE = (PEAK - EAVE) / (MID - X0); mix = lambda a, b, t: a + (b - a) * t
WALLS, TRIM, SHAKE = ('#a8703c', '#b27a44', '#9c6636'), '#e9e2d0', ('#5e4a3c', '#6b5444', '#524036', '#74604e')
TRUNK = [(0, 0, -0.1, 0.42), (0.0, 0, 0.35, 0.31), (-0.02, 0.0, 1.4, 0.26), (0.02, 0.02, 2.8, 0.235), (-0.05, 0.05, 4.2, 0.20), (0.05, 0.1, 5.6, 0.11), (0.1, 0.1, 6.8, 0.03)]
LIMBS = [[(0, 0, 3.6, 0.14), (0.7, 0.1, 4.75, 0.105), (1.7, 0.2, 5.35, 0.085), (2.9, 0.29, 5.75, 0.06), (3.4, 0.35, 6.0, 0.03)], [(0, 0, 3.4, 0.14), (-0.28, -0.75, 4.25, 0.105), (-0.40, -1.55, 4.95, 0.07), (-0.43, -2.15, 5.35, 0.03)], [(0, 0, 3.8, 0.13), (0.35, -0.9, 4.85, 0.10), (1.2, -1.6, 5.35, 0.085), (2.45, -1.86, 5.65, 0.06), (3.0, -1.95, 5.9, 0.03)], [(0, 0.05, 3.9, 0.12), (0.1, 0.9, 4.75, 0.10), (1.0, 1.5, 5.25, 0.085), (2.35, 1.55, 5.55, 0.06), (2.9, 1.6, 5.8, 0.03)], [(0, 0, 3.3, 0.11), (-0.8, 0.3, 4.1, 0.08), (-1.5, 0.4, 4.9, 0.03)]]
CLUMPS = [(0.1, 0.1, 6.7, 1.0), (2.6, 0.35, 6.0, 0.95), (1.4, 0.2, 6.1, 0.95), (-1.4, 0.35, 5.15, 0.88), (0.5, -1.45, 5.9, 0.88), (-0.4, 1.4, 5.6, 0.92), (-0.9, -0.5, 5.6, 0.8), (1.2, 1.2, 5.9, 0.8), (-0.5, -1.9, 5.7, 0.78), (1.7, -0.8, 6.1, 0.75), (2.5, -1.8, 6.05, 0.72), (1.3, -1.6, 5.95, 0.6), (2.4, 1.5, 5.95, 0.75), (1.2, 1.5, 5.8, 0.6)]
# The ropes that carry it, from the branch to the deck. Those on the near side are out of the way when the roof is.
TIES = [((2.45, -1.86, 5.63), (X1 + 0.07, PY + 0.10, F - 0.12)), ((2.35, 1.55, 5.53), (X1 + 0.07, 1.42, F - 0.12)), ((-0.41, -1.84, 5.14), (-0.37, PY + 0.10, F - 0.12))]
# Its lamps: where, how strong, how large, and what colour. The last number is how high whatever it shines on has to be: the light in the cabin doesn't come through its floor.
STOVE, TABLE, GLASS = own(*THINGS['Stove'][:2]), own(*THINGS['Table'][:2]), own(*THINGS['Telescope'][:2])
POSTS = [(PX + 0.05, Y0 + 0.03), (PX + 0.05, PY + 0.05), (0.33, PY + 0.05), (1.08, PY + 0.05), (1.83, PY + 0.05), (X1, PY + 0.05), (X1, Y0 - 0.12)]; TALL_ = (1, 5)
HOOKS = [(POSTS[i][0], POSTS[i][1], F + 1.20) for i in TALL_]  # what the lights over the yard hang from
LAMPS = [((MID, 0.05, F + 1.44), 9.2, 0.07, (1.0, 0.72, 0.42), F), ((POSTS[1][0], PY + 0.24, F + 0.98), 1.1, 0.05, (1.0, 0.68, 0.34), 0), ((X1, PY + 0.24, F + 0.98), 1.1, 0.05, (1.0, 0.68, 0.34), 0), ((MID, -0.55, F - 0.42), 1.8, 0.06, (1.0, 0.70, 0.38), 0), ((STOVE[0] + 0.15, STOVE[1] - 0.27, F + 0.36), 0.42, 0.05, (1.0, 0.36, 0.10), F)]


@contextlib.contextmanager
def part(m, name):
    keep, m.part = m.part, name
    try: yield
    finally: m.part = keep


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


def rope(m, pts, r=0.012, col=ROPE, fine=5, seg=7): m.tube(pts, r, 'Cloth', col, seg=seg, smooth_path=fine if len(pts) > 2 else 0)


def hang(a, b, sag, n=12):
    a, b = Vector(a), Vector(b); return [a.lerp(b, i / n) - UP * sag * 4 * (i / n) * (1 - i / n) for i in range(n + 1)]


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


def sign(m, words, c, size, rot=(0, 0, 0), board='#b98650', ink='#f2eee4', pad=0.05, high=None, mat='Panel'):
    """A board with words on it, that faces -y before it's turned."""
    keep, m.place = m.place, m.place @ at(c, rot); lines = words.split('\n'); w = max(len(l) for l in lines) * size * 0.68 + pad * 2; h = high or len(lines) * size * 1.12 + pad * 1.3
    beam(m, (-w / 2, 0, 0), (w / 2, 0, 0), 0.022, h, board, mat, bevel=0.005)
    for i, l in enumerate(lines): m.text(l, (0, -0.0125, (len(lines) - 1) / 2 * size * 1.12 - i * size * 1.12 - size * 0.02), size, 'Paint', ink, deep=0.002, fine=1)
    for x in (-1, 1): m.cyl((x * (w / 2 - 0.022), -0.012, 0), 0.007, 0.006, 'Steel', '#a9adb1', rot=(90, 0, 0), seg=8)
    m.place = keep


def Oak(m, trunk, limbs, roots=True):
    """trunk: [(x, y, z, thick)]. limbs: the same, one list for each."""
    m.tube([p[:3] for p in trunk], [p[3] for p in trunk], 'Stone', BARK, seg=18, smooth_path=5)
    for l in limbs: m.tube([p[:3] for p in l], [p[3] for p in l], 'Stone', BARK, seg=12, smooth_path=5)
    if roots:
        q = trunk[1][3]
        for k in range(8): a = k * math.tau / 8 + 0.3; far = 1.5 + 0.35 * (k * 5 % 3); m.tube([(q * 0.55 * math.cos(a), q * 0.55 * math.sin(a), 0.42), (q * 1.12 * math.cos(a), q * 1.12 * math.sin(a), 0.12), (q * (0.9 + far) * math.cos(a + 0.1), q * (0.9 + far) * math.sin(a + 0.1), -0.05)], [q * 0.42, q * 0.36, q * 0.12], 'Stone', BARK, seg=9, smooth_path=4)
    r = random.Random(3)
    for k in range(3): z = 0.7 + 0.55 * k; a = r.uniform(3.4, 6.0); q = trunk[1][3] * 0.93; m.ring((q * math.cos(a), q * math.sin(a), z), 0.045, 0.018, 'Stone', shade(BARK, 0.9), rot=(90, 0, math.degrees(a) + 90), seg=16, sides=7)


def Leaves(leaf, clumps=CLUMPS, seed=8, thick=680, tones=('#2f5a2a', '#3d6c2e', '#4d7f34', '#365f30')):
    """clumps: (x, y, z, how big). leaf: what yard.py makes one with. As there: a dark ball each, with leaves all over."""
    m = Model('Leaves'); r = random.Random(seed); sheets = {c: bmesh.new() for c in tones}
    for x, y, z, q in clumps:
        c = V(x, y, z); m.ball(c, (q * 0.72, q * 0.72, q * 0.54), 'Cloth', '#24441f', seg=12)
        for _ in range(int(thick * q * q)):
            d = V(r.gauss(0, 1), r.gauss(0, 1), r.gauss(0, 1)).normalized(); leaf(sheets[r.choice(tones)], c + V(d.x * q, d.y * q, d.z * q * 0.80) * r.uniform(0.70, 1.08), (d + V(r.gauss(0, 0.5), r.gauss(0, 0.5), r.gauss(0, 0.5))).normalized(), r.uniform(0.07, 0.12), r)
    for c, bm in sheets.items(): m.add(bm, 'Cloth', c, smooth=0)
    return m


def round_window(m, c, rad, rot, trim=TRIM):
    keep, m.place = m.place, m.place @ at(c, rot); m.ring((0, 0, 0), rad, 0.034, 'Paint', trim, rot=(90, 0, 0), seg=36); [m.box((0, 0, 0), q, 'Paint', trim) for q in ((0.022, 0.022, 2 * rad), (2 * rad, 0.022, 0.022))]; m.place = keep


def Treehouse():
    m = Model('Treehouse'); r = random.Random(21); Oak(m, TRUNK, LIMBS); dark, wood = '#6b4a2e', ('#a9743f', '#b27f48', '#9c6b3a'); iron = '#3a3a42'
    # What holds it up: two heavy beams that hold on to the trunk from both sides, knees from an iron band, and ropes from the branches.
    low, under = 1.02, F - 0.345
    for y in (-0.29, 0.29): beam(m, (-0.46, y, F - 0.255), (X1 + 0.32 if y > 0 else X1 + 0.10, y, F - 0.255), 0.11, 0.20, dark, bevel=0.012); m.cyl((0, y * 1.20, F - 0.255), 0.045, 0.03, 'Steel', iron, rot=(90, 0, 0), seg=6)
    for z, q in ((low, 0.290), (F - 0.42, 0.262)): m.lathe([(q - 0.03, -0.055), (q + 0.012, -0.055), (q + 0.012, 0.055), (q - 0.03, 0.055)], 'Steel', iron, c=(0, 0, z), seg=32)
    for (ax, ay), (bx, by), w in (((0.23, -0.15), (1.72, -0.29), 0.12), ((0.23, 0.15), (1.72, 0.29), 0.12), ((0.16, -0.22), (1.20, -1.36), 0.10)):  # none where you step onto the stairs
        beam(m, (ax, ay, low + 0.02), (bx, by, under), w, w, dark, bevel=0.012); m.ball((ax * 1.12, ay * 1.12, low), (0.075, 0.075, 0.06), 'Steel', iron, seg=12)
    for x0_, x1_, y in ((PX + 0.04, X1 + 0.14, PY + 0.10), (0.30, 1.90, -1.36), (0.40, X1 + 0.14, 1.42)): beam(m, (x0_, y, F - 0.225), (x1_, y, F - 0.225), 0.10, 0.14, dark, bevel=0.01)
    for i in range(6): x = mix(0.34, X1 + 0.02, i / 5); beam(m, (x, PY + 0.02, F - 0.095), (x, 1.50, F - 0.095), 0.05, 0.12, shade(dark, 0.9))
    for x in (PX + 0.05, -0.05): beam(m, (x, PY + 0.02, F - 0.095), (x, Y0 + 0.02, F - 0.095), 0.05, 0.12, shade(dark, 0.9))
    for a, b in TIES:
        a, b = V(*a), V(*b); m.part = 'TreeRoof' if b.x > MID else 'Body'; rope(m, [a, b], 0.024, fine=0, seg=10); [m.ring(a + V(0, 0, 0.055 - 0.035 * k), 0.085 + 0.01 * k, 0.022, 'Cloth', ROPE, rot=(82, 0, 90 if abs(a.y) < 1 else 40), seg=18, sides=8) for k in range(3)]
        m.ring(b + V(0, 0, 0.03), 0.045, 0.013, 'Steel', iron, rot=(90, 0, 0), seg=18, sides=8); d = (a - b).normalized(); [m.tube([b + d * q, b + d * (q + 0.035)], 0.034, 'Cloth', shade(ROPE, 0.9), seg=10, caps=True) for q in (0.10, 0.15, 0.20)]
    m.part = 'Body'; floor(m, X0 - 0.06, X1 + 0.06, Y0, Y1 + 0.03, F, wood, r, along='y'); floor(m, PX, PX1, PY, Y0, F, wood, r, along='x', wide=0.12)
    # The cabin: boards that overlap, white trim, a door, a wide window, and a round one under the ridge.
    long, deep = X1 - X0, Y1 - Y0; door, win = (own(0, DOOR1)[0] - X0, own(0, DOOR0)[0] - X0, F, F + 1.42), (1.10, 1.92, F + 0.52, F + 1.22); gable = lambda z: (max(0, (z - F - EAVE) / RISE), long - max(0, (z - F - EAVE) / RISE)); eye = (long / 2 - 0.17, long / 2 + 0.17, F + 1.62, F + 1.96)
    side, back = (0.55, 1.45, F + 0.55, F + 1.12), (0.65, 1.50, F + 0.62, F + 1.18); q, pale = 0.035, ('#e6dcc4', '#ded3b8')  # inside it's painted, which makes it a good deal lighter
    under = lambda s: F + min(PEAK - 0.10, EAVE - 0.02 + RISE * min(s, long - 2 * q - s)); less = lambda hs: [(a - q, b - q, c, d) for a, b, c, d in hs]
    def frame(c, rot, w, h, bars=(1, 1), box=False):
        keep, m.place = m.place, m.place @ at(c, rot)
        for z, a in ((h / 2 + 0.03, 0.10), (-h / 2 - 0.03, 0.10)): beam(m, (-w / 2 - a, -0.022, z), (w / 2 + a, -0.022, z), 0.05 if z > 0 else 0.10, 0.07, TRIM, 'Paint')
        for x in (-1, 1): post(m, x * (w / 2 + 0.028), -0.020, -h / 2, h / 2, 0.055, TRIM, mat='Paint')
        for i in range(bars[0]): post(m, (i + 1) / (bars[0] + 1) * w - w / 2, 0, -h / 2, h / 2, 0.026, TRIM, mat='Paint')
        for i in range(bars[1]): z = (i + 1) / (bars[1] + 1) * h - h / 2; beam(m, (-w / 2, 0, z), (w / 2, 0, z), 0.026, 0.026, TRIM, 'Paint')
        if box:
            m.box((0, -0.115, -h / 2 - 0.13), (w + 0.06, 0.15, 0.14), 'Paint', '#2f6b5e', bevel=0.008); m.box((0, -0.115, -h / 2 - 0.062), (w, 0.11, 0.02), 'Cloth', '#4a3324'); g = random.Random(4)
            for i in range(26): p = V(g.uniform(-w / 2 + 0.03, w / 2 - 0.03), -0.115 + g.uniform(-0.05, 0.04), -h / 2 + g.uniform(-0.03, 0.05)); m.ball(p - UP * 0.03, 0.036, 'Cloth', g.choice(('#3f7a35', '#578f3f')), seg=6, smooth=0); m.ball(p + V(0, -0.012, 0.012), 0.021, 'Cloth', g.choice(('#e4528f', '#f0b429', '#e8e2d4', '#e0603a')), seg=7)
        m.place = keep
    with part(m, 'TreeLeft'):
        lying(m, (X0, Y0), (X1, Y0), F, F + PEAK - 0.06, 0.112, WALLS, r, holes=[door, win, eye], ends=gable); upright(m, (X0 + q, Y0 + q), (X1 - q, Y0 + q), F, under, pale, r, holes=less([door, win, eye]), thick=0.014, mat='Paint')
        cx = X0 + (win[0] + win[1]) / 2; frame((cx, Y0, (win[2] + win[3]) / 2), (0, 0, 0), win[1] - win[0], win[3] - win[2], (2, 1), True); round_window(m, (MID, Y0 - 0.012, F + 1.79), 0.19, (0, 0, 0))
        # The door stands open, in against the far wall, with a round light in it.
        a, b, hi = X0 + door[0], X0 + door[1], door[3]
        for x in (a - 0.03, b + 0.03): post(m, x, Y0 - 0.02, F, hi, 0.06, TRIM, mat='Paint')
        beam(m, (a - 0.12, Y0 - 0.022, hi + 0.035), (b + 0.12, Y0 - 0.022, hi + 0.035), 0.055, 0.08, TRIM, 'Paint'); m.box(((a + b) / 2, Y0 - 0.30, F + 0.007), (0.50, 0.34, 0.014), 'Cloth', '#6b4a2c', bevel=0.004)
        keep, m.place = m.place, at((a - 0.005, Y0 + 0.06, F + 0.01), (0, 0, 96)); w, h = b - a - 0.01, hi - F - 0.02; teal = '#1f8a86'
        for i in range(5): x = (i + 0.5) * w / 5; [beam(m, (x, 0, lo), (x, 0, up), 0.034, w / 5 - 0.003, shade(teal, 0.94 + 0.04 * (i % 3)), 'Paint', bevel=0.004, up=(1, 0, 0)) for lo, up in cutout(0, h, [(h * 0.76 - 0.10, h * 0.76 + 0.10)] if i in (1, 2, 3) else [])]
        m.ring((w / 2, 0, h * 0.76), 0.115, 0.022, 'Paint', TRIM, rot=(90, 0, 0), seg=28); [m.box((w / 2, 0, h * 0.76), q_, 'Paint', TRIM) for q_ in ((0.016, 0.02, 0.22), (0.22, 0.02, 0.016))]; [beam(m, (0.04, s * 0.022, z), (w - 0.04, s * 0.022, z), 0.012, 0.075, shade(teal, 0.8), 'Paint') for z in (0.18, 0.66) for s in (-1, 1)]; [m.ball((w - 0.06, s * 0.05, h * 0.48), 0.024, 'Steel', BRASS, seg=14) for s in (-1, 1)]; m.place = keep
    with part(m, 'TreeRight'):
        lying(m, (X1, Y1), (X0, Y1), F, F + PEAK - 0.06, 0.112, WALLS, r, holes=[back, eye], ends=gable); upright(m, (X1 - q, Y1 - q), (X0 + q, Y1 - q), F, under, pale, r, holes=less([back, eye]), thick=0.014, mat='Paint')
        frame((X1 - 1.075, Y1, F + 0.90), (0, 0, 180), 0.85, 0.56, (1, 1)); round_window(m, (MID, Y1 + 0.012, F + 1.79), 0.19, (0, 0, 180))
    with part(m, 'TreeNear'):
        lying(m, (X1, Y0), (X1, Y1), F, F + EAVE + 0.04, 0.112, WALLS, r, holes=[side]); upright(m, (X1 - q, Y0 + q), (X1 - q, Y1 - q), F, lambda s: F + EAVE - 0.03, pale, r, holes=less([side]), thick=0.014, mat='Paint')
        frame((X1, Y0 + (side[0] + side[1]) / 2, (side[2] + side[3]) / 2), (0, 0, 90), side[1] - side[0], side[3] - side[2], (2, 1), True); [post(m, X1, y, F - 0.02, F + EAVE, 0.075, TRIM, mat='Paint') for y in (Y0, Y1)]
    with part(m, 'TreeFar'):
        lying(m, (X0, Y1), (X0, Y0), F, F + EAVE + 0.04, 0.112, WALLS, r); upright(m, (X0 + q, Y1 - q), (X0 + q, Y0 + q), F, lambda s: F + EAVE - 0.03, pale, r, thick=0.014, mat='Paint'); [post(m, X0, y, F - 0.02, F + EAVE, 0.075, TRIM, mat='Paint') for y in (Y0, Y1)]
    # The roof: shakes in rows, boards along the gable, a ridge, and the stove's pipe.
    px, py = STOVE
    with part(m, 'TreeRoof'):
        over, y0, y1 = 0.26, Y0 - 0.32, Y1 + 0.22; ang = math.degrees(math.atan(RISE)); slope = math.hypot(MID - X0, PEAK - EAVE) + over; n = 11
        for s in (-1, 1):
            down = V(s * math.cos(math.radians(ang)), 0, -math.sin(math.radians(ang))); out = V(s * math.sin(math.radians(ang)), 0, math.cos(math.radians(ang))); top = V(MID, 0, F + PEAK + 0.03)
            m.quad([tuple(p) for p in (top + V(0, y0 + 0.03, 0), top + V(0, y1 - 0.03, 0), top + down * slope + V(0, y1 - 0.03, 0), top + down * slope + V(0, y0 + 0.03, 0))][::s], 'Panel', '#8a5a34'); m.quad([tuple(p + out * 0.02) for p in (top + V(0, y0, 0), top + V(0, y1, 0), top + down * slope + V(0, y1, 0), top + down * slope + V(0, y0, 0))][::-s], 'Panel', '#4a3a2e')
            for i in range(n):
                y = y0 - r.uniform(0, 0.05); d0 = slope * (n - i) / n + 0.035
                while y < y1: w_ = min(r.uniform(0.10, 0.19), y1 - y + 0.01); p = top + down * (d0 - 0.10 + r.uniform(-0.012, 0.012)) + out * 0.045 + V(0, y + w_ / 2, 0); t = Matrix(((down.x, 0, out.x, p.x), (0, 1, 0, p.y), (down.z, 0, out.z, p.z), (0, 0, 0, 1))); keep, m.place = m.place, m.place @ t @ turn(y=5); m.box((0, 0, 0), (0.21, w_ - 0.006, 0.016), 'Panel', shade(r.choice(SHAKE), r.uniform(0.85, 1.15))); m.place = keep; y += w_
            for y in (y0 - 0.012, y1 + 0.012): beam(m, top + V(0, y, 0.02), top + down * (slope + 0.03) + V(0, y, 0.02), 0.03, 0.13, TRIM, 'Paint')
            for i in range(5): y = mix(Y0 - 0.22, Y1 + 0.12, i / 4); beam(m, top + V(0, y, -0.045), top + down * (slope - 0.03) + V(0, y, -0.045), 0.04, 0.07, shade(dark, 1.1))
        beam(m, (MID, y0 - 0.03, F + PEAK + 0.075), (MID, y1 + 0.03, F + PEAK + 0.075), 0.16, 0.05, '#4a3a2e'); m.cyl((px, py, F + 2.30), 0.065, 1.90, 'Steel', '#4a4a52', seg=20); m.lathe([(0.085, 0), (0.13, 0.03), (0, 0.11)], 'Steel', '#4a4a52', c=(px, py, F + 3.30), seg=20); m.cyl((px, py, F + 3.24), 0.075, 0.03, 'Steel', '#6d6e73', seg=20)
        fairy = ('#ffc46a',); [bulbs(m, (x0, y0 + 0.02, z0), (x1, y0 + 0.02, z1), 0.05, 5, fairy, big=1.1) for x0, z0, x1, z1 in ((X0 - 0.17, F + EAVE - 0.27, MID, F + PEAK - 0.10), (MID, F + PEAK - 0.10, X1 + 0.17, F + EAVE - 0.27))]  # lights along the gable
        lantern(m, (MID, 0.05, F + 1.86), 1.2); rope(m, [(MID, 0.05, F + 1.86), (MID, 0.05, F + PEAK - 0.02)], 0.005)
    m.cyl((px, py, F + 0.98), 0.065, 0.74, 'Steel', '#4a4a52', seg=20)  # the pipe, as far up as it stays when the roof comes off
    # The porch: posts with rope between them, two lanterns, and a telescope.
    for i, (x, y) in enumerate(POSTS): h = 1.22 if i in TALL_ else 0.78; post(m, x, y, F - 0.12, F + h, 0.075, dark); m.box((x, y, F + h + 0.012), (0.10, 0.10, 0.024), 'Panel', shade(dark, 0.85), bevel=0.008)
    for (ax, ay), (bx, by) in zip(POSTS, POSTS[1:]):
        for z in (0.22, 0.46, 0.70): rope(m, hang((ax, ay, F + z), (bx, by, F + z), 0.03, 8), 0.014, fine=0); [m.ring((x_, y_, F + z), 0.052, 0.012, 'Cloth', ROPE, seg=14, sides=6) for x_, y_ in ((ax, ay), (bx, by))]
    for i in TALL_: x, y = POSTS[i]; beam(m, (x, y, F + 1.10), (x, y + 0.22, F + 1.10), 0.03, 0.03, dark); lantern(m, (x, y + 0.17, F + 1.09), 1.05)
    m.merge(small_(stored('Telescope'), 0.95), move(*GLASS, F) @ turn(z=150)); sign(m, 'THE BRANCH OFFICE', (1.10, PY - 0.035, F - 0.125), 0.135, (0, 0, 0), '#e8dfc8', '#5a371f', high=0.20)
    # The stairs: round the trunk, up to the porch.
    tip = []; c = lambda a, q: (q * math.cos(math.radians(a)), q * math.sin(math.radians(a)))
    for i in range(int(STEPS)):
        z = F * (i + 1) / (STEPS + 1); a = FIRST + ROUND * (i + 0.5) / STEPS; half = ROUND / STEPS * 0.62
        m.slab([c(a - half, 0.20), c(a - half, RAD), c(a, RAD * 1.02), c(a + half, RAD), c(a + half, 0.20)], 0.05, 'Wood', shade(r.choice(wood), r.uniform(0.92, 1.08)), m=move(0, 0, z - 0.05), bevel=0.006); d = V(*c(a, 1), 0); beam(m, d * 0.22 + UP * (z - 0.42), d * 0.80 + UP * (z - 0.05), 0.055, 0.06, dark)
        if i < STEPS - 1: p = d * (RAD - 0.05); beam(m, p + UP * (z - 0.10), p + UP * (z + 0.72), 0.045, 0.045, dark); tip.append(p + UP * (z + 0.66))
    last = FIRST + ROUND; m.slab([c(last, 0.20), (c(last, 1.02)[0], Y0 + 0.01), (X0 - 0.05, Y0 + 0.01), (X0 - 0.05, -0.12), c(last + 70, 0.20)], 0.05, 'Wood', wood[0], m=move(0, 0, F - 0.05), bevel=0.006)
    rope(m, [tip[0] + V(0, 0, -0.50), tip[0]] + tip[1:] + [V(*POSTS[0], F + 0.70)], 0.017, fine=4)
    lantern(m, (MID, -0.55, F - 0.19), 1.15)  # a lamp below
    inside(m, r, px, py); return m


def small_(t, tall):
    """A model, this tall and standing on the middle of its foot."""
    vs = np.array([v for b in t.bins.values() for v in b['v']]); lo, hi = vs.min(0), vs.max(0); k = tall / (hi[2] - lo[2]); o = Model('small'); o.merge(t, at((-(lo[0] + hi[0]) / 2 * k, -(lo[1] + hi[1]) / 2 * k, -lo[2] * k), size=k)); return o


def inside(m, r, px, py):
    z = F + 0.002; m.merge(lounge.Oval(1.35, 1.05, ('#2f6b5e', '#e8dfc8', '#c0392f', '#e8dfc8', '#e0a93a', '#e8dfc8', '#2f6b5e')), move(TABLE[0] - 0.05, TABLE[1] + 0.02, z))
    # The stove, with a fire in it.
    keep, m.place = m.place, at((px, py, z), (0, 0, 32)); m.box((0, 0, 0.012), (0.56, 0.52, 0.024), 'Stone', '#8f8a80', bevel=0.006); [m.tube([(x, y, 0.02), (x * 0.9, y * 0.9, 0.15)], 0.016, 'Steel', '#2b2b30', seg=8) for x in (-0.15, 0.15) for y in (-0.12, 0.12)]; m.box((0, 0, 0.36), (0.40, 0.34, 0.44), 'Steel', '#3a3a42', bevel=0.025, seg=3); m.box((0, 0, 0.595), (0.45, 0.39, 0.03), 'Steel', '#2b2b30', bevel=0.010); m.box((0, -0.172, 0.36), (0.30, 0.02, 0.30), 'Steel', '#2b2b30', bevel=0.012); m.box((0, -0.184, 0.37), (0.21, 0.004, 0.19), 'Glow', '#d8560e', alpha=0.0); [m.box((x, -0.188, 0.37), (0.010, 0.006, 0.20), 'Steel', '#2b2b30') for x in (-0.05, 0.05)]; m.ball((0.13, -0.20, 0.30), 0.013, 'Steel', BRASS, seg=10)
    m.lathe([(0, 0), (0.07, 0.0), (0.085, 0.04), (0.06, 0.10), (0.02, 0.12), (0, 0.13)], 'Paint', '#c0392f', c=(-0.08, 0.02, 0.61), seg=22); m.tube([(-0.02, 0.0, 0.66), (0.04, -0.02, 0.70), (0.06, -0.03, 0.73)], [0.014, 0.010, 0.008], 'Paint', '#c0392f', seg=8); m.place = keep
    # A bench below the back window with cushions, a low table with a game on it, and shelves.
    y = Y1 - 0.30; x0, x1 = X0 + 0.06, X1 - 0.86; [upright(m, (x0, y - 0.25), (x1, y - 0.25), z, lambda s: z + 0.30, ('#a9743f', '#b27f48'), r, wide=0.16)]; beam(m, (x0, y, z + 0.315), (x1, y, z + 0.315), 0.54, 0.03, '#b98650'); lounge.puff(m, ((x0 + x1) / 2, y, z + 0.385), (x1 - x0 - 0.02, 0.52, 0.11), 'Cloth', '#2f6b5e', 0.04, (0, 0, 0.015)); [props.cushion(m, (x, y + 0.170, z + 0.594), (69, 0, a), c, t, 0.32, lambda p: Vector((p.x, min(p.y, y + 0.252), max(p.z, z + 0.457)))) for x, a, c, t in ((x0 + 0.22, 10, '#e0a93a', '#a87a20'), (x1 - 0.24, -12, '#a8432f', '#7a2f2a'))]; m.merge(stored('Teddy'), move((x0 + x1) / 2 - 0.02, y + 0.05, z + 0.44) @ scale(0.62))
    c = V(*TABLE, z + 0.02); m.cyl(c + V(0, 0, 0.30), 0.24, 0.035, 'Wood', '#8a5a34', seg=32, bevel=0.008); [m.tube([c + V(0.17 * math.cos(a), 0.17 * math.sin(a), 0.29), c + V(0.22 * math.cos(a), 0.22 * math.sin(a), 0)], [0.020, 0.013], 'Panel', '#6b4a2e', seg=8) for a in (0.5, 2.6, 4.7)]
    for i in range(6):
        for j in range(6): m.box(c + V((i - 2.5) * 0.042, (j - 2.5) * 0.042, 0.322), (0.0415, 0.0415, 0.008), 'Panel', '#e8dfc8' if (i + j) % 2 else '#4e2f1d'); (i + j) % 2 == 0 and j in (0, 1, 4, 5) and m.cyl(c + V((i - 2.5) * 0.042, (j - 2.5) * 0.042, 0.332), 0.016, 0.010, 'Plastic', '#c0392f' if j < 3 else '#28507a', seg=16, bevel=0.002)
    x = X0 + 0.10; o = 0.21; keep, m.part, m.place = (m.part, m.place), 'TreeFar', m.place @ move(0, o, 0)  # what's on the far wall comes off with it
    for h in (0.78, 1.10): beam(m, (x, -0.52, F + h), (x, 0.42, F + h), 0.17, 0.028, '#8a5a34'); [beam(m, (x - 0.06, y_, F + h - 0.13), (x + 0.05, y_, F + h - 0.015), 0.03, 0.03, '#6b4a2e') for y_ in (-0.40, 0.30)]
    for i in range(9): props.tape(m, 8 + i, (x + 0.085, -0.46 + i * 0.030, F + 0.795), (0, 0, 90))
    [m.merge(a, b, part=m.part) for a, b in ((small_(stored('Books'), 0.17), move(x + 0.01, 0.18, F + 0.794) @ turn(z=90)), (stored('ToyRobot'), move(x, -0.30, F + 1.114) @ turn(z=80) @ scale(0.72)), (small_(stored('Plant'), 0.24), move(x, 0.26, F + 1.114)), (small_(stored('LavaLamp'), 0.24), move(x, -0.02, F + 1.114)))]
    m.part, m.place = keep; keep = m.part, m.place; m.part, m.place = 'TreeNear', at((X1 - 0.045, -0.72, F + 1.02), (0, 0, -90)); picture(m, 'PosterSunrise', (0, 0, 0), 0.30, 0.44); m.part, m.place = keep
