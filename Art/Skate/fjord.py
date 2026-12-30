"""Northern Lights: from a camp on the frozen fjord, between the mountains and through a gorge, to a fishing village at its end.
Built like the canal (canal.py), out of the same pieces where they fit; its own are here.
"""
import canal
from canal import *
from canal import _box
from mathutils import noise as rough

VILLAGE = 700.0                     # where the piers begin
GORGE = (330.0, 512.0)
ARCH, BRIDGE, END = 384.0, 536.0, 1011.0
ROCK, ROCK2, TAR, ICY = '#474d57', '#363c46', '#2b2320', '#a9cfe2'
BOARDS = ['#8e2a22', '#a3372a', '#7c2220', '#b98a3a', '#d8d4c8', '#8e2a22', '#33506a', '#93422f']
PINE = ['#22332e', '#1c2c2a', '#2a3a32']


def up(s): return 0.95 if s < VILLAGE else STREET


def fbm(x, y, z=0.0, octaves=5): return rough.fractal((x, y, z), 0.9, 2.1, octaves, noise_basis='PERLIN_ORIGINAL')


def gorge(s): return float(ramp(GORGE[0], GORGE[0] + 34, s) * (1 - ramp(GORGE[1] - 30, GORGE[1], s)))


def rise(s, x, p):
    """How high the ground is, x metres to one side: the shore, the cliffs of the gorge, and the mountains."""
    d, side = abs(x), 1 if x > 0 else -1
    g = gorge(s); v = float(ramp(VILLAGE - 40, VILLAGE + 10, s))
    n, n2 = fbm(p.x * 0.020, p.y * 0.020, 3.0), fbm(p.x * 0.09, p.y * 0.09, 7.0, 4)
    foot = (38 + 9 * wob(s * 0.7, side * 2)) * (1 - g) + 11.5 * g + 4 * v
    h = 0.95 + 0.25 * n2 * float(ramp(12, 20, d))
    # The cliffs: steep, a ledge halfway, then steep again.
    wall = 19.0 + 7.0 * wob(s * 1.3, side) + 6 * n2
    e = d - foot + 2.2 * n2
    h += g * wall * (0.62 * float(ramp(0, 4.5, e)) + 0.38 * float(ramp(8.5, 15, e)))
    # The mountains, with ridges down to the water.
    far = max(0.0, d - foot - 12 * g)
    ridge = 1.0 - min(1.0, abs(fbm(p.x * 0.0105, p.y * 0.0105, 1.0, 3)) * 2.4)
    tall = 46 + 40 * ridge + 22 * n  # it bends over towards the top
    h += tall * (1 - math.exp(-far * 0.88 / tall)) * (0.62 + 0.38 * ridge) + min(far, 9) * (0.7 * n2 + 0.35 * fbm(p.x * 0.045, p.y * 0.045, 9.0, 3))
    return h


def ground(m):
    """The snow by the ice, then everything up to the tops of the mountains, bare rock where snow can't lie."""
    for side in (-1, 1):
        s = FIRST
        while s < LAST - 1:
            e = min(s + STRETCH, LAST); m.part = part(s)
            m.sweep(lambda q: heaped(q, side), s, e, 1.25, 'Snow', SNOW, side)
            if s < VILLAGE - 1:
                e = min(e, VILLAGE)
                def shore(q):
                    w, v = wob(q, side), wob(q * 0.6, side + 5)
                    return [(4.98, 0.04), (5.7, 0.24 + 0.05 * w), (6.5 + 0.2 * w, 0.42 + 0.06 * v), (7.4 + 0.25 * w, 0.78 + 0.06 * w), (8.2, 0.95), (9.2, 0.98), (10.6, 0.98), (11.6, 0.96)]
                m.sweep(shore, s, e, 2.0, 'Snow', SNOW, side, tint=grass)
            s += STRETCH
        m.part = part(FIRST)
        m.sweep(lambda q: [(4.98, 0.04), (7.4, 0.78), (8.2, 0.95), (11.6, 0.96)], FIRST - 60, FIRST, 20, 'Snow', SNOW, side); m.sweep(lambda q: heaped(FIRST, side), FIRST - 60, FIRST, 20, 'Snow', SNOW, side)
    # Close by it follows the ice, where a bend leaves room for that; further off it is laid out on the map.
    for side in (-1, 1):
        xs = [11.4, 12.6, 14, 15.6, 17.4, 19.6, 22, 25, 28.5, 32.5, 37]
        ss = np.arange(FIRST - 60, LAST + 60.1, 3.0)
        grid = []
        for s in ss:
            row = []
            for x in xs:
                p = spot(s, side * x); p.z = rise(s, side * x, p) if x > 11.5 else 0.94; row.append(p)
            grid.append(row)
        for i in range(len(ss) - 1): shell(m, part(ss[i]), [[a, b, c, d] if side > 0 else [b, a, d, c] for a, b, c, d in zip(grid[i], grid[i][1:], grid[i + 1][1:], grid[i + 1])])
    from light import where
    cell = 9.0
    a, b = LINE.min(0) - 200, LINE.max(0) + 200
    X, Y = np.arange(-b[0], -a[0], cell), np.arange(-b[1], -a[1], cell)
    P = np.array([(x, y) for x in X for y in Y]); sx = where(np.c_[P, np.zeros(len(P))])
    # Past the ends the nearest place along the line isn't square to it: how far away it really is, counts.
    C = np.array([tuple(spot(s, 0))[:2] for s in np.clip(sx[:, 0], -64, 1080)]); d = np.linalg.norm(P - C, axis=1)
    H = np.zeros(len(P))
    for i, (p, (s, x)) in enumerate(zip(P, sx)):
        if d[i] < 24 or d[i] > 215: continue
        r = float(np.random.default_rng(i).normal(0, 1))
        q = Vector((p[0] + r * 1.5, p[1] - r * 1.2, 0))
        H[i] = rise(s, math.copysign(d[i], x), q) - 5.0 * float(ramp(37, 29, d[i]))
    # Between two bends the nearest place along the line jumps, and the ground with it: smooth that out.
    from scipy import ndimage
    n = len(Y); there = ((d >= 24) & (d <= 215)).reshape(len(X), n).astype(float)
    H = (ndimage.gaussian_filter(H.reshape(len(X), n), 0.75) / np.maximum(ndimage.gaussian_filter(there, 0.75), 1e-3)).ravel()
    for i in range(len(X) - 1):
        for j in range(n - 1):
            k = [i * n + j, (i + 1) * n + j, (i + 1) * n + j + 1, i * n + j + 1]
            if min(d[k]) < 26 or max(d[k]) > 205: continue
            shell(m, part(sx[k[0], 0]), [[Vector((*P[t], H[t])) for t in k]])


def shell(m, where_, quads):
    """Ground: every triangle is snow or, where it's steep, rock."""
    bins = {}
    for q in quads:
        for t in ((q[0], q[1], q[2]), (q[0], q[2], q[3])):
            n = (t[1] - t[0]).cross(t[2] - t[0])
            if n.length < 1e-6: continue
            n.normalize()
            if n.z < 0: t, n = t[::-1], -n
            mid = (t[0] + t[1] + t[2]) / 3
            steep = n.z + 0.10 * fbm(mid.x * 0.13, mid.y * 0.13, mid.z * 0.13, 3)
            bins.setdefault('Snow' if steep > 0.63 else 'Rock' if steep > 0.40 else 'Dark', []).append(t)
    for k, ts in bins.items():
        bm = bmesh.new(); seen = {}
        for t in ts:
            vs = []
            for v in t:
                key = (round(v.x, 3), round(v.y, 3), round(v.z, 3))
                if key not in seen: seen[key] = bm.verts.new(v)
                vs.append(seen[key])
            if len({id(v) for v in vs}) == 3 and not bm.faces.get(vs): bm.faces.new(vs)
        m.add(bm, 'Snow' if k == 'Snow' else 'Stone', SNOW if k == 'Snow' else ROCK if k == 'Rock' else ROCK2, smooth=62 if k == 'Snow' else 24, part=where_)


# ---------------------------------------------------------------- what grows and lies about

def pine(seed, tall):
    """Drooping tiers of branches, each with its snow."""
    r = np.random.default_rng(seed); m = Model('p'); m.part = 'x'
    m.cyl((0, 0, tall * 0.08), tall * 0.022, tall * 0.18, 'Twig', '#2e251e', seg=5)
    n, tiers = 7, max(4, int(tall * 0.75))
    col = PINE[seed % 3]
    for i in range(tiers):
        k = i / tiers; z, w, hh = tall * (0.10 + 0.80 * k), tall * 0.21 * (1 - k) ** 0.85 + 0.10, tall * (0.30 - 0.11 * k)
        turn_ = r.uniform(0, 6.28)
        for layer in (0, 1):
            bm = bmesh.new(); top = bm.verts.new((0, 0, z + hh * (1.0 if not layer else 1.03)))
            ring = []
            for j in range(n * 2):
                a = turn_ + j * math.pi / n; out = (1.0 if j % 2 == 0 else 0.52) * w * (r.uniform(0.85, 1.12) if not layer else r.uniform(0.62, 0.80))
                ring.append(bm.verts.new((math.cos(a) * out, math.sin(a) * out, z + (0 if j % 2 == 0 else hh * 0.16) + layer * (hh * 0.30 if j % 2 == 0 else hh * 0.30) )))
            for j in range(n * 2): bm.faces.new((ring[j], ring[(j + 1) % (n * 2)], top))
            m.add(bm, 'Twig', SNOW if layer else shade(col, r.uniform(0.85, 1.2)), smooth=30)
    return m


def boulder(seed, k=1.0):
    r = np.random.default_rng(seed); m = Model('b'); m.part = 'x'
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1)
    for v in bm.verts: v.co *= 1 + 0.45 * fbm(v.co.x * 0.9 + seed * 7, v.co.y * 0.9, v.co.z * 0.9, 3); v.co.z *= 0.72
    m.add(bm, 'Stone', ROCK, at((0, 0, 0.25 * k), (0, 0, 0), k), smooth=28)
    m.ball((0, 0, 0.72 * k), (0.66 * k, 0.6 * k, 0.24 * k), 'Snow', SNOW, seg=10)
    return m


def icicles(m, s, x, h, wide, long, n, seed, face):
    """A frozen waterfall, or a row of icicles: its top is at h."""
    r = np.random.default_rng(seed); w = Model('i'); w.part = 'x'
    for i in range(n):
        a = (i + r.uniform(0.2, 0.8)) / n - 0.5
        l = long * (0.55 + 0.45 * r.random()) * (1 - 0.8 * abs(a)); k = r.uniform(0.16, 0.42) * min(1.0, long / 7)
        y = r.normal(0, 0.18)
        w.tube([(a * wide, y + 0.25, 0.2), (a * wide + r.normal(0, 0.1), y, -l * 0.3), (a * wide + r.normal(0, 0.12), y - 0.1, -l * 0.7), (a * wide, y - 0.05, -l)], [k * 0.7, k * 1.1, k * 0.75, 0.03], 'Paint', shade(ICY, r.uniform(0.75, 1.1)), seg=6, caps=False, smooth=80)
    m.put(w, s, x, h, face)


def ice_arch(m, s):
    """The fjord's own gate: a bow of old ice with lanterns in it."""
    a = Model('a'); a.part = 'x'
    n, sides = 22, 9
    bm = bmesh.new(); rings = []
    for i in range(n + 1):
        t = math.pi * i / n; c, z = math.cos(t), math.sin(t) ** 0.85
        mid = Vector((c * 8.0, 0, z * 7.4 - 0.4)); out = Vector((c, 0, z * 1.05)).normalized()
        ring = []
        for j in range(sides):
            b = 2 * math.pi * j / sides
            k = (1.9 + 0.9 * abs(c) ** 1.6) * (1 + 0.42 * fbm(i * 0.42, math.cos(b) * 0.9, math.sin(b) * 0.9 + 5, 3))
            p = mid + out * math.cos(b) * k * 0.92 + Vector((0, 1, 0)) * math.sin(b) * k * 1.25
            if abs(p.x) < 5.35 and p.z < 4.7: p += out * 0.7
            ring.append(bm.verts.new(p))
        rings.append(ring)
    for q, r in zip(rings, rings[1:]):
        for j in range(sides): bm.faces.new((q[j], q[(j + 1) % sides], r[(j + 1) % sides], r[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    a.add(bm, 'Paint', '#8fbdd6', smooth=34)
    for x, w in ((0, 5.2), (-4.4, 3.0), (4.5, 3.1)): a.blob([((x, 0, 7.4 - 0.55 * abs(x) * 0.55 + 1.55 - 0.02 * x * x * 1.2), (w * 0.62, 1.7, 0.5))], 'Snow', SNOW, 0.2, 3, 220)
    m.put(a, s, 0, 0, 180)
    for f, y in ((180, 2.2), (180, -1.9)):
        icicles(m, s - y, 0, 5.75, 7.2, 1.25, 15, int(80 + y * 3), f)
    place = stand(s, 0, 0, 180)
    for x, y, z in ((-5.7, -2.7, 2.2), (5.7, -2.7, 2.2), (-5.6, 2.6, 2.4), (5.6, 2.6, 2.4)):
        l = Model('l'); l.part = 'x'; lantern(l, (0, 0, 0), 1.0); l.tube([(0, 0, 0.45), (0, 0, 0.9)], 0.02, 'Twig', DARK, seg=4); m.join(l, place @ at((x, y, z)), part(s)); lamps.append((place @ Vector((x, y, z)), 0.9))


def tent(m, s, x, face, k=1.0):
    """A lavvu: poles, hides, and a fire inside that shines through."""
    t = Model('t'); t.part = 'x'
    n = 12
    for i in range(n):
        a, b = 2 * math.pi * i / n + 0.26, 2 * math.pi * (i + 1) / n + 0.26
        door_ = i == 8
        f = lambda q, r, z: (math.cos(q) * r, math.sin(q) * r, z)
        t.quad([f(a, 2.3, 0), f(b, 2.3, 0), f(b, 0.32, 3.3), f(a, 0.32, 3.3)], 'Glow' if door_ else 'Paint', '#7a3410' if door_ else ('#b59a74', '#a88c66')[i % 2])
        t.tube([f(a, 2.36, 0), f(a, -0.25, 4.0)], 0.035, 'Twig', '#3a2c22', seg=4, caps=False)
        if i in (1, 2, 3, 4, 10, 11): t.quad([f(a, 2.34, 0.02), f(b, 2.34, 0.02), f(b, 1.35, 1.65), f(a, 1.35, 1.65)], 'Snow', SNOW)
    place = stand(s, x, 0.93, face, k); m.join(t, place, part(s)); lamps.append((place @ Vector((0, -2.9, 1.0)), 0.7))


def fire(m, s, x, h):
    f = Model('f'); f.part = 'x'
    for i in range(6):
        a = i * math.pi / 3; f.tube([(math.cos(a) * 0.55, math.sin(a) * 0.55, 0.05), (0, 0, 0.42)], 0.07, 'Twig', '#2a1d16', seg=5)
    for i, (z, r) in enumerate(((0.38, 0.24), (0.62, 0.17), (0.86, 0.09))): f.ball((0.03 * i, 0, z), (r, r, r * 1.7), 'Glow', ('#ff9a3c', '#ffb04a', '#ffd27a')[i], seg=8)
    m.put(f, s, x, h); lamps.append((spot(s, x, h + 0.9), 1.6))


def rack(m, s, x, face, long=9.0):
    """Cod, hung out to dry till spring."""
    r = np.random.default_rng(int(s * 3)); f = Model('r'); f.part = 'x'
    for y in np.arange(-long / 2, long / 2 + 0.1, long / 3):
        for q in (-1, 1): f.tube([(q * 1.7, y, 0), (q * -0.12, y, 4.1)], 0.07, 'Twig', '#5a4c40', seg=5, caps=False)
    for q, z in ((-0.95, 2.35), (0.95, 2.35), (-0.5, 3.25), (0.5, 3.25), (0, 4.0)):
        f.tube([(q, -long / 2 - 0.3, z), (q, long / 2 + 0.3, z)], 0.05, 'Twig', '#5a4c40', seg=5); f.box((q, 0, z + 0.06), (0.12, long + 0.5, 0.05), 'Twig', SNOW)
        if z > 3.9: continue
        for y in np.arange(-long / 2 + 0.2, long / 2, 0.30):
            if r.random() < 0.12: continue
            l, a = r.uniform(0.45, 0.68), r.normal(0, 0.05); c = shade('#a8926a', r.uniform(0.7, 1.15))
            bm = bmesh.new(); vs = [bm.verts.new(v) for v in ((q, y, z), (q + a, y - 0.07, z - l * 0.5), (q + a, y, z - l), (q + a, y + 0.07, z - l * 0.5))]; bm.faces.new(vs); f.add(bm, 'Twig', c, smooth=0)
    m.put(f, s, x, 0.95, face)


def rowboat(m, s, x, h, face, col, over=False):
    """Clinker-built, pointed at both ends. over: upside down for the winter."""
    b = Model('b'); b.part = 'x'
    ys = np.linspace(-2.6, 2.6, 11); wide = lambda y: 0.86 * (1 - (abs(y) / 2.65) ** 2.4); keel = lambda y: 0.05 + 0.42 * (abs(y) / 2.6) ** 3; rim = lambda y: 0.62 + 0.38 * (abs(y) / 2.6) ** 2.6
    for k in range(4):
        for q in (-1, 1):
            for y0, y1 in zip(ys, ys[1:]):
                f = lambda y, t: (q * wide(y) * (0.12 + 0.88 * math.sin(t * math.pi / 2)) + q * 0.012 * k, y, keel(y) + (rim(y) - keel(y)) * (1 - math.cos(t * math.pi / 2)))
                c = [f(y0, k / 4), f(y1, k / 4), f(y1, (k + 1) / 4 + 0.03), f(y0, (k + 1) / 4 + 0.03)]
                b.quad(c if q > 0 else c[::-1], 'Paint', col if k > 2 else shade('#7a5a3a', 0.9 + 0.1 * k))
    if not over:
        for y in (-1.2, 0.1, 1.3): b.box((0, y, 0.44), (wide(y) * 1.8, 0.24, 0.04), 'Wood', '#7a5a3a')
        b.blob([((0, 0, 0.32), (0.62, 1.9, 0.16))], 'Snow', SNOW, 0.10, 3, 160)
        m.put(b, s, x, h, face)
    else:
        b2 = Model('b'); b2.part = 'x'; b2.merge(b, at((0, 0, 1.0), (180, 0, 0))); b2.blob([((0, 0, 0.92), (0.42, 2.1, 0.14))], 'Snow', SNOW, 0.10, 3, 160)
        for y in (-1.5, 1.5): b2.box((0, y, 0.18), (1.9, 0.16, 0.3), 'Wood', '#5a4a3a')
        m.put(b2, s, x, h, face)


def longship(m, s, x, face):
    """An old one, caught by the ice, with its shields out."""
    b = Model('l'); b.part = 'x'
    L = 9.5; ys = np.linspace(-L, L, 25)
    wide = lambda y: 2.05 * max(0.0, 1 - (abs(y) / L) ** 2.6) ** 0.8; keel = lambda y: -0.5 + 3.4 * (abs(y) / L) ** 5; rim = lambda y: 1.15 + 2.5 * (abs(y) / L) ** 3.6
    f = lambda y, t, q: (q * wide(y) * math.sin((0.08 + 0.92 * t) * math.pi / 2), y, keel(y) + (rim(y) - keel(y)) * (1 - math.cos(t * math.pi / 2)) ** 0.9)
    for q in (-1, 1):
        for k in range(6):
            for y0, y1 in zip(ys, ys[1:]):
                c = [f(y0, k / 6, q), f(y1, k / 6, q), f(y1, (k + 1) / 6 + 0.02, q), f(y0, (k + 1) / 6 + 0.02, q)]
                b.quad(c if q > 0 else c[::-1], 'Wood', shade('#4a3426', 0.85 + 0.22 * (k % 2)))
        b.tube([f(y, 1.0, q) for y in ys], 0.07, 'Wood', '#6a4c34', seg=5)
        for i, y in enumerate(np.arange(-5.4, 5.5, 1.08)):
            p = Vector(f(y, 0.93, q)); t = Model('s'); t.part = 'x'
            t.lathe([(0.46, 0), (0.44, 0.05), (0.16, 0.08), (0.14, 0.15), (0, 0.18)], 'Paint', ('#a3201f', '#d8c9a0', '#23435f', '#b98a3a')[i % 4], seg=14); t.ring((0, 0, 0.03), 0.45, 0.03, 'Metal', '#8a8f94', seg=14, sides=4)
            b.merge(t, at((p.x + q * 0.10, p.y, p.z + 0.12), (0, 90 * q, 0)))
    for e in (-1, 1):  # stem and stern curl up; the one in front has a head
        pts = [(0, e * L * 0.985, 3.35), (0, e * (L + 0.55), 4.4), (0, e * (L + 0.55), 5.3), (0, e * (L + 0.05), 5.9), (0, e * (L - 0.45), 5.75)] if e > 0 else [(0, -L * 0.985, 3.35), (0, -L - 0.6, 4.4), (0, -L - 0.65, 5.4), (0, -L - 1.15, 6.0)]
        b.tube(pts, [0.28, 0.24, 0.2, 0.16, 0.05] if e > 0 else [0.28, 0.25, 0.23, 0.24], 'Wood', '#5a3f2a', seg=8, smooth_path=3)
    y = -L - 1.4
    b.blob([((0, y, 6.05), (0.24, 0.46, 0.26)), ((0, y - 0.5, 5.95), (0.17, 0.42, 0.15)), ((0, y - 0.45, 5.76), (0.13, 0.34, 0.07))], 'Wood', '#6a4a30', 0.07, 3, 420)
    for q in (-1, 1): b.tube([(q * 0.12, y + 0.2, 6.25), (q * 0.2, y + 0.55, 6.62)], [0.07, 0.01], 'Wood', '#6a4a30', seg=5); b.ball((q * 0.19, y - 0.2, 6.13), 0.05, 'Glow', '#ff8a30', seg=6)
    b.tube([(0, 0.4, 0.2), (0, 0.4, 9.2)], [0.16, 0.10], 'Wood', '#6a4c34', seg=7); b.tube([(-3.4, 0.4, 7.5), (3.4, 0.4, 7.5)], 0.08, 'Wood', '#6a4c34', seg=6)
    for i in range(9): b.ball((-3.0 + i * 0.75, 0.25, 7.3), (0.46, 0.24, 0.26), 'Paint', ('#a3201f', '#dcd2b8')[i % 2], seg=8)  # the sail, furled
    b.box((0, 0.4, 7.62), (6.4, 0.34, 0.12), 'Snow', SNOW, 0.05, 1)
    for q in (-1, 1): b.tube([(0, 0.4, 9.0), (q * 1.9, 2.0, 1.25)], 0.02, 'Twig', '#2a2320', seg=3); b.tube([(0, 0.4, 9.0), (0, q * 8.9, 3.0)], 0.02, 'Twig', '#2a2320', seg=3)
    b.blob([((0, 0, 0.55), (1.6, 6.8, 0.5))], 'Snow', SNOW, 0.22, 3, 420)
    place = stand(s, x, 0.25, face) @ at((0, 0, 0), (0, 7, 0)); m.join(b, place, part(s)); m.part = part(s)
    garland(m, place @ Vector((0, 0.4, 9.0)), place @ Vector((0, -L - 0.6, 5.6)), 0.4, 16); garland(m, place @ Vector((0, 0.4, 9.0)), place @ Vector((0, L + 0.3, 5.6)), 0.4, 16)
    lamps.append((place @ Vector((0, -3, 3.0)), 1.2))


# ---------------------------------------------------------------- the village

def cabin(seed, w, deep, col, stilts=1.3, floors=1):
    """A rorbu: boards, white corners, snow a hand thick on the roof. Its gable is at y = 0 and looks along -y. Returns it, its lamp, how high it is."""
    r = np.random.default_rng(seed); m = Model('c'); m.part = 'x'
    half, eaves = w / 2, 2.55 + 2.3 * (floors - 1); top = eaves + half * 1.02
    white = '#dfe0dc' if col != '#d8d4c8' else '#5a2420'
    m.slab([(half, 0), (half, eaves), (0, top), (-half, eaves), (-half, 0)], 0.12, 'Wood', col, at((0, 0.12, 0), (90, 0, 0)))
    for x in np.arange(-half + 0.32, half - 0.1, 0.36):  # battens
        z = eaves + (half - abs(x)) * 1.02 - 0.05; m.box((x, -0.012, z / 2), (0.05, 0.03, z), 'Wood', shade(col, 0.8))
    for q in (1, -1):
        c = [(q * half, 0.05, 0), (q * half, deep, 0), (q * half, deep, eaves), (q * half, 0.05, eaves)]; m.quad(c if q > 0 else c[::-1], 'Wood', shade(col, 0.95))
        m.box((q * half, -0.02, eaves / 2), (0.16, 0.1, eaves), 'Paint', white)
        o = 0.45
        a, b = (q * (half + o), eaves - o * 1.02), (0, top + 0.02)
        for z, t, mat, cc in ((0.0, 0.10, 'Wood', '#5a4a3a'), (0.10, 0.34, 'Snow', SNOW)):
            y0, y1 = -0.55 + (0.06 if z else 0), deep + 0.35
            p = [(a[0], y0, a[1] + z), (a[0], y1, a[1] + z), (b[0], y1, b[1] + z), (b[0], y0, b[1] + z)]; p2 = [(x, y, zz + t) for x, y, zz in p]
            m.quad(p2 if q > 0 else p2[::-1], mat, cc)
            e = [p[0], p[3], p2[3], p2[0]]; m.quad(e if q > 0 else e[::-1], mat, cc); e = [p[1], p[0], p2[0], p2[1]]; m.quad(e if q > 0 else e[::-1], mat, cc)
            if not z: m.quad(p[::-1] if q > 0 else p, mat, shade(cc, 0.6))
        m.tube([(a[0], -0.57, a[1] + 0.02), (0, -0.57, b[1] + 0.02)], 0.07, 'Paint', white, seg=4)
        for y in np.arange(1.6, deep - 0.8, 2.6): window(m, at((q * (half + 0.005), y, 1.45), (0, 0, 90 * q)), 0.85, 1.0, int(r.choice([8, 9, 10])), 1.0, white, False)
    dx = (-1 if r.random() < 0.5 else 1) * w * 0.22
    m.box((dx, -0.03, 1.02), (0.98, 0.06, 2.05), 'Paint', white); m.box((dx, -0.055, 1.0), (0.80, 0.05, 1.92), 'Wood', ('#2a4a5a', '#3a5a40', '#6a2a22')[seed % 3]); window(m, at((dx, -0.06, 1.5)), 0.42, 0.5, 9, 1.0, white, False)
    window(m, at((-dx, 0, 1.45)), 1.0, 1.05, int(r.choice([8, 9, 10])), 1.0, white)
    if floors > 1:
        for x in (-w * 0.24, w * 0.24): window(m, at((x, 0, 1.45 + 2.3)), 0.9, 1.05, int(r.choice([8, 9, 5])), 1.0, white)
    window(m, at((0, 0, eaves + half * 0.42)), 0.6, 0.7, 9 if r.random() < 0.7 else 7, 0.9, white)
    m.box((half * 0.42, deep * 0.62, top + 0.25), (0.6, 0.6, 1.5), 'Brick', '#6b3a32'); m.box((half * 0.42, deep * 0.62, top + 1.04), (0.7, 0.7, 0.14), 'Snow', SNOW, 0.05, 1)
    if stilts:
        for x in (-half + 0.2, half - 0.2):
            for y in (0.2, deep * 0.5, deep - 0.2): m.box((x, y, -stilts / 2), (0.22, 0.22, stilts), 'Wood', '#4b4036')
    m.box((dx + 0.75, -0.16, 2.15), (0.05, 0.28, 0.05), 'Paint', DARK); lantern(m, (dx + 0.75, -0.3, 1.92), 0.62)
    return m, Vector((dx + 0.75, -0.3, 1.92)), top


def piers(m):
    """Decks along both sides of the ice on posts, cabins on them and more of them up the hill."""
    for side in (-1, 1):
        s = VILLAGE
        r = np.random.default_rng(60 + side)
        while s < LAST - 0.5:
            e = min(FIRST + STRETCH * (math.floor((s - FIRST) / STRETCH + 1e-6) + 1), LAST); m.part = part(s)
            m.sweep(lambda q: [(4.98, 0.04), (5.9, 0.14), (12, 0.2)], s, e, 4, 'Snow', SNOW, side)
            m.sweep(lambda q: [(5.25, STREET - 0.34), (5.25, STREET)], s, e, 2, 'Wood', '#54463a', side)
            m.sweep(lambda q: [(5.25, STREET), (12.0, STREET)], s, e, 2, 'Wood', '#6d5c4b', side)
            m.sweep(lambda q: [(5.27, STREET + 0.02), (5.34 + 0.03 * wob(q * 3, side), STREET + 0.12), (5.7 + 0.1 * wob(q * 2.2, side), STREET + 0.10), (6.05 + 0.12 * wob(q * 4, 1), STREET + 0.01)], s, e, 2, 'Snow', SNOW, side)
            m.sweep(lambda q: [(9.3 + 0.3 * wob(q * 2.6, side), STREET + 0.005), (10.0, STREET + 0.13), (11.2, STREET + 0.17), (12.2, STREET + 0.1)], s, e, 2, 'Snow', SNOW, side)
            s = e
        for s in np.arange(VILLAGE + 0.6, LAST, 3.4):
            m.part = part(s); m.box(tuple(spot(s, side * 5.32, 0.5)), (0.26, 0.26, 1.5), 'Wood', '#4b4036')
        m.join(_box((0, 0, 0.5), (0.3, 7.0, 1.24), 'Wood', '#54463a'), stand(VILLAGE + 0.1, side * 8.7, 0, 90), part(VILLAGE + 1))
        s, i = VILLAGE + 5, 0
        while s < LAST + 6:
            w = float(r.uniform(4.6, 6.2)); mid = s + w / 2; room = 1 - bend(mid) * side * 12.2
            floors = 1 if r.random() < 0.66 else 2
            h, lamp, top = cabin(3000 + i + 400 * side, w, float(r.uniform(6, 8)), BOARDS[int(r.integers(8))], 1.1, floors)
            if abs(mid - END) > 5:
                place = stand(mid, side * 12.2, STREET, -90 * side); m.join(h, place, part(mid)); fronts.append((place, w, top + 0.9)); lamps.append((place @ lamp, 0.40))
            s += (w + float(r.uniform(0.9, 2.6))) / room; i += 1
        # A second row, higher up, turned any which way.
        for s in np.arange(VILLAGE + 8, LAST + 20, 15.0):
            x = side * float(r.uniform(27, 35)); p = spot(s, x); h, lamp, top = cabin(3900 + int(s) + side, float(r.uniform(4.6, 6)), 6.5, BOARDS[int(r.integers(8))], 2.6)
            place = stand(s, x, rise(s, x, p) + 1.4, -90 * side + r.normal(0, 16)); m.join(h, place, part(s)); lamps.append((place @ lamp, 0.4))
        for k, s in enumerate(np.arange(VILLAGE + 7, LAST - 12, 15.0)): light_up(m, s + (7 if side > 0 else 0), side * 6.5, STREET - 0.05, 'field', 90 * side, 1.0)
        for s in np.arange(VILLAGE + 4, LAST - 6, 5.3):
            m.part = part(s); k = r.random()
            if k < 0.30: barrel(m, s, side * 6.7, STREET)
            elif k < 0.55: [m.put(_box((0, 0, 0.26), (0.9, 0.6, 0.5), 'Wood', ('#7a5a3a', '#6b4d33')[j % 2]), s + (j % 2) * 0.95, side * 8.9, STREET + 0.52 * (j // 2), 90 + r.normal(0, 7)) for j in range(int(r.integers(1, 4)))]
            elif k < 0.70: sledge(m, s, side * 7.0, STREET, r.uniform(-30, 30))


def barrel(m, s, x, h):
    b = Model('b'); b.part = 'x'; b.lathe([(0.27, 0), (0.33, 0.3), (0.33, 0.5), (0.27, 0.82)], 'Wood', '#6d4c33', seg=12); b.lathe([(0.27, 0.80), (0.25, 0.92), (0, 0.95)], 'Snow', SNOW, seg=12, caps=False)
    for z in (0.15, 0.66): b.ring((0, 0, z), 0.31, 0.02, 'Metal', '#4a4c50', seg=12, sides=4)
    m.put(b, s, x, h)


def sledge(m, s, x, h, face):
    b = Model('s'); b.part = 'x'
    for q in (-1, 1):
        b.tube([(q * 0.34, 1.0, 0.04), (q * 0.34, -0.8, 0.04), (q * 0.34, -1.15, 0.16), (q * 0.32, -1.25, 0.42)], 0.03, 'Twig', '#6d4c33', seg=4)
        for y in (-0.6, 0.1, 0.8): b.box((q * 0.34, y, 0.17), (0.04, 0.04, 0.28), 'Twig', '#6d4c33')
    b.box((0, 0.1, 0.33), (0.82, 1.9, 0.04), 'Twig', '#8a6644'); b.box((0, 0.35, 0.52), (0.6, 1.0, 0.34), 'Twig', '#a3201f', 0.05, 1); b.box((0, 0.3, 0.72), (0.55, 0.9, 0.08), 'Twig', SNOW, 0.03, 1)
    m.put(b, s, x, h, face)


def stave_church(m, s, x, h, face, k=1.0):
    """Roof upon roof, tarred black, dragons on the gables, light in every little window."""
    c = Model('s'); c.part = 'x'
    def tier(w, d, z, wall, pitch, over=0.6, y=0.0):
        c.box((0, y, z + wall / 2), (w, d, wall), 'Wood', TAR)
        for q in np.arange(-w / 2 + 0.3, w / 2, 0.6):
            for f in (-1, 1): c.box((q, y + f * d / 2, z + wall / 2), (0.08, 0.06, wall), 'Wood', '#3a2e28')
        hw, hd, zz = w / 2 + over, d / 2 + over, z + wall
        ridge = zz + hw * pitch
        for q in (1, -1):
            r = [(q * hw, y - hd, zz - 0.2), (q * hw, y + hd, zz - 0.2), (0, y + hd, ridge), (0, y - hd, ridge)]; c.quad(r if q > 0 else r[::-1], 'Wood', '#2e2622')
            t = lambda a, b: tuple(Vector(r[0]) * (1 - a) * (1 - b) + Vector(r[1]) * a * (1 - b) + Vector(r[2]) * a * b + Vector(r[3]) * (1 - a) * b + Vector((q * 0.10, 0, 0.12)))
            sn = [t(0.02, 0.06), t(0.98, 0.06), t(0.98, 0.93), t(0.02, 0.93)]; c.quad(sn if q > 0 else sn[::-1], 'Snow', SNOW)
            c.tube([(q * hw, y - hd, zz - 0.2), (0, y - hd, ridge + 0.05)], 0.09, 'Wood', '#4a3426', seg=4)
        for f in (-1, 1):
            g = [(hw - over * 0.9, y + f * d / 2, zz), (0, y + f * d / 2, ridge - 0.15), (-hw + over * 0.9, y + f * d / 2, zz)]
            bm = bmesh.new(); bm.faces.new([bm.verts.new(v) for v in (g if f < 0 else g[::-1])]); c.add(bm, 'Wood', TAR, smooth=0)
            c.tube([(0, y + f * hd, ridge), (0, y + f * (hd + 0.7), ridge + 0.55), (0, y + f * (hd + 0.75), ridge + 1.15), (0, y + f * (hd + 1.35), ridge + 1.35)], [0.10, 0.10, 0.08, 0.02], 'Wood', '#4a3426', seg=5, smooth_path=2)
        return ridge
    tier(8.6, 10.5, 0, 2.5, 0.75); tier(5.6, 7.6, 4.2, 2.3, 1.25); r = tier(3.0, 4.6, 8.4, 1.8, 1.6, 0.45)
    for z, w, hh in ((r - 1.0, 1.7, 1.6), (r + 1.4, 1.1, 1.2)):
        c.box((0, 0, z + hh / 2), (w, w, hh), 'Wood', TAR)
        bm = bmesh.new(); e = w / 2 + 0.35; top_ = z + hh + (2.0 if w > 1.5 else 4.2); q = [bm.verts.new(v) for v in ((-e, -e, z + hh), (e, -e, z + hh), (e, e, z + hh), (-e, e, z + hh))]; p = bm.verts.new((0, 0, top_))
        for i in range(4): bm.faces.new((q[i], q[(i + 1) % 4], p))
        c.add(bm, 'Snow' if w > 1.5 else 'Wood', SNOW if w > 1.5 else '#2e2622', smooth=1)
    c.tube([(0, 0, top_), (0, 0, top_ + 1.2)], 0.05, 'Metal', '#d9a441', seg=4); c.box((0, 0, top_ + 0.75), (0.5, 0.05, 0.06), 'Metal', '#d9a441')
    # The porch, and windows under every roof.
    c.box((0, -5.9, 1.3), (2.6, 1.6, 2.6), 'Wood', TAR)
    for q in (1, -1): v = [(q * 1.9, -7.0, 2.4), (q * 1.9, -5.0, 2.4), (0, -5.0, 4.6), (0, -7.0, 4.6)]; c.quad(v if q > 0 else v[::-1], 'Snow', SNOW)
    bm = bmesh.new(); bm.faces.new([bm.verts.new(v) for v in ((-1.3, -6.72, 2.6), (1.3, -6.72, 2.6), (0, -6.72, 4.2))]); c.add(bm, 'Wood', '#3a2e28', smooth=0)
    c.merge(door(RED, cell=15), at((0, -6.71, 0), (0, 0, 0), (1, 1, 0.9)))
    for q in np.arange(-3.4, 3.5, 1.13):
        if abs(q) > 1.6: window(c, at((q, -5.27, 1.6)), 0.5, 1.0, 9, 1.0, '#4a3426', False)
    for q in (-1.9, -0.65, 0.65, 1.9): window(c, at((q, -3.82, 5.5)), 0.5, 0.9, 9, 1.0, '#4a3426', False)
    for q in (-0.8, 0.8): window(c, at((q, -2.32, 9.4)), 0.45, 0.8, 9, 1.0, '#4a3426', False)
    for f in (-1, 1):
        for y in np.arange(-3.6, 4, 1.8): window(c, at((f * 4.32, y, 1.6), (0, 0, 90 * f)), 0.5, 1.0, 9, 1.0, '#4a3426', False)
        for y in (-2.2, 0, 2.2): window(c, at((f * 2.82, y, 5.5), (0, 0, 90 * f)), 0.5, 0.9, 9, 1.0, '#4a3426', False)
    place = stand(s, x, h, face, k); m.join(c, place, part(s))
    for v, w in (((-1.9, -7.4, 2.4), 1.2), ((1.9, -7.4, 2.4), 1.2), ((0, -6.5, 7.0), 1.0)): lamps.append((place @ Vector(v), w))


def timber_bridge(m, s, crowd=False):
    """Logs, across from cliff to cliff."""
    b = Model('b'); b.part = 'x'
    y, z = 1.9, 6.1
    for q in (-y, y):
        b.tube([(-15, q, z), (15, q, z)], 0.30, 'Wood', '#5a4636', seg=8)
        for f in (-1, 1): b.tube([(f * 12.6, q, 0.4), (f * 4.4, q, z - 0.1)], 0.22, 'Wood', '#4f3d30', seg=7); b.tube([(f * 6.4, q, 0.3), (f * 6.4, q, z)], 0.20, 'Wood', '#4f3d30', seg=7)
        for x in np.arange(-14, 14.1, 2.0): b.box((x, q, z + 0.85), (0.14, 0.14, 1.3), 'Wood', '#6d5c4b')
        for h in (0.95, 1.45): b.tube([(-14.4, q, z + h), (14.4, q, z + h)], 0.06, 'Wood', '#6d5c4b', seg=5)
        b.box((0, q, z + 1.55), (28.6, 0.14, 0.1), 'Snow', SNOW, 0.04, 1)
    for x in np.arange(-14.6, 14.7, 0.44): b.box((x, 0, z + 0.30), (0.40, 4.3, 0.09), 'Wood', shade('#6d5c4b', 0.85 + 0.3 * ((x * 7.3) % 1)))
    b.box((0, 0, z + 0.40), (29, 2.6, 0.12), 'Snow', '#d5d8dc', 0.05, 1)
    place = stand(s, 0, 0, 180); m.join(b, place, part(s)); m.part = part(s)
    for q in (-y - 0.1, y + 0.1): garland(m, place @ Vector((-13, q, z + 1.3)), place @ Vector((13, q, z + 1.3)), 0.35, 40)
    for x in (-5.4, 5.4):
        for q in (-1, 1):
            l = Model('l'); l.part = 'x'; lantern(l, (0, 0, 0), 0.95); l.tube([(0, 0, 0.45), (0, 0, 1.0)], 0.02, 'Twig', DARK, seg=4); m.join(l, place @ at((x, q * (y + 0.1), z - 1.1)), part(s)); lamps.append((place @ Vector((x, q * (y + 0.1), z - 1.1)), 1.0))
    for x in np.arange(-8.0, 8.1, 0.75 if crowd else 2.4):
        if dice.random() < 0.85: people_at(s - 1.35, x + dice.normal(0, 0.1), z + 0.42, 180)


def Make():
    for l in (lamps, bulbs, folk, fronts): l.clear()
    m = Land(); r = np.random.default_rng(21)
    ground(m)
    trees = [pine(i, t) for i, t in enumerate((5.5, 7, 8.5, 10, 6.2, 9.2))]
    # Woods: thick on both shores after the first bend, thin elsewhere, none on the rock.
    k = 0
    for i in range(2600):
        s, side = float(r.uniform(-60, 1040)), 1 if r.random() < 0.5 else -1
        x = 13.2 + float(r.random() ** 1.7) * 62
        thick = 0.30 + 0.75 * float(ramp(190, 230, s) * (1 - ramp(330, 350, s))) + 0.35 * float(ramp(505, 530, s) * (1 - ramp(660, 690, s)))
        if r.random() > thick or s > VILLAGE - 14 and x < 38 or s < 60 and x < 21: continue
        p = spot(s, side * x); h = rise(s, side * x, p); q = spot(s + 1.5, side * (x + 1.5)); h2 = rise(s + 1.5, side * (x + 1.5), q)
        if abs(h2 - h) > 2.2 or h > 46: continue
        if abs(s - 598) < 15 and side < 0 and x < 34 or abs(s - 664) < 14 and side > 0 and x < 40 or abs(s - BRIDGE) < 5 and x < 17: continue
        m.put(trees[k % 6], s, side * x, h - 0.25, r.uniform(0, 360), r.uniform(0.75, 1.25)); k += 1
    print(k, 'pines')
    rocks = [boulder(i) for i in range(5)]
    for i in range(90):
        s, side = float(r.uniform(-20, VILLAGE - 10)), 1 if r.random() < 0.5 else -1; x = side * float(r.uniform(11.5, 24)); g = gorge(s)
        if g > 0.5: x = side * float(r.uniform(9.8, 12.5))
        m.put(rocks[i % 5], s, x, rise(s, x, spot(s, x)) - 0.2 if abs(x) > 11.5 else 0.9, r.uniform(0, 360), r.uniform(0.5, 1.7))
    for s in np.arange(FIRST - 10, VILLAGE - 6, 0.5):
        for side in (-1, 1):
            if r.random() < 0.10 and abs(s) > 5: tuft(m, s, side * r.uniform(5.7, 8.0))
    # The gorge: frozen falls down its walls, lit from below.
    for i, s in enumerate((352, 366, 402, 418, 436, 452, 470, 486)):
        side = 1 if i % 2 else -1; h = 9.0 + 3 * float(r.random())
        icicles(m, s, side * 12.6, h, 6.5, h - 1.0, 15, 200 + i, -90 * side); lamps.append((spot(s, side * 10.4, 1.7), 1.1))
        l = Model('l'); l.part = 'x'; lantern(l, (0, 0, 0.25), 1.0); m.put(l, s, side * 10.4, 0.97)
    ice_arch(m, ARCH); timber_bridge(m, BRIDGE); timber_bridge(m, END, True)
    for i, s in enumerate(np.arange(10, VILLAGE - 10, 27)):
        if min(abs(s - ARCH), abs(s - BRIDGE)) < 8: s += 9
        light_up(m, s, (7.9 if i % 2 else -7.9), 0.86, 'field', -90 if i % 2 else 90)
    # The camp at the start.
    for s, x, k in ((-12, 15, 1.1), (3, 17.5, 1.25), (21, 15, 1.0), (-6, -15.5, 1.2), (12, -17, 1.05), (30, -15, 1.1)): tent(m, s, x, -90 if x > 0 else 90, k)
    fire(m, 11, 12.6, 0.95); fire(m, 2, -12.4, 0.95)
    for s, x in ((-3, 11.2), (17, 11.4), (22, -11.2)): sledge(m, s, x, 0.97, float(r.uniform(0, 360)))
    for s, side in ((8, 1), (16, 1), (-1, -1), (6, -1)): people_at(s, side * 11.3, 0.97, 90 * side + r.normal(0, 25))
    # Along the way: boats laid up, racks full of fish, the longship.
    for i, (s, x, over) in enumerate(((52, 13, 1), (55, 15.2, 1), (206, -12.8, 1), (300, 12.6, 0), (560, 12.6, 1), (563, 14.9, 1), (640, -12.6, 0), (684, 11.9, 1), (690, -12, 1))): rowboat(m, s, x, 0.92, 90 + r.normal(0, 12), ('#2a4f94', '#a3201f', '#d8d4c8')[i % 3], over)
    rack(m, 572, 17, 0, 12); rack(m, 588, 17, 0, 12); rack(m, 634, -17, 0, 12); rack(m, 86, -17, 0, 9)
    longship(m, 598, -13.5, 172)
    for s, x, f in ((218, 22, -90), (318, -20, 90), (556, -21, 80), (622, 20, -90), (676, -20, 90), (104, 24, -80)):
        p = spot(s, x); h, lamp, top = cabin(int(s), 5.4, 7, BOARDS[int(s) % 8], 0.9); place = stand(s, x, rise(s, x, p) + 0.25, f); m.join(h, place, part(s)); lamps.append((place @ lamp, 0.6))
    stave_church(m, 664, 25, rise(664, 25, spot(664, 25)) - 0.2, -90, 1.25)
    piers(m)
    gate(m, 2.0, 'START', BLUE); gate(m, LENGTH, 'FINISH', '#a3201f')
    for s in (716, 742, 766, 792, 818, 844, 870, 894, 914, 928, 956, 976):
        m.part = part(s); garland(m, spot(s, -11.9, STREET + 4.3), spot(s + 1.5, 11.9, STREET + 4.5), 1.0, 24, (WHITE, WHITE, '#ffb35a'))
    for s in (-8, 14, 26): m.part = part(s); [m.box(tuple(spot(s, q * 6.2, 2.0)), (0.1, 0.1, 3.8), 'Wood', '#5a4a3a') for q in (-1, 1)]; flags(m, spot(s, -6.2, 3.8), spot(s, 6.2, 3.8), 22)
    for s in (933, 949, 967): m.part = part(s); flags(m, spot(s, -11.9, 5.6), spot(s, 11.9, 5.6), 40)
    stall(m, 44, 10.4, 'KAKAO', -90, RED); stall(m, 246, -10.4, 'FISKESUPPE', 90, BLUE); stall(m, 610, 10.4, 'GLØGG', -90, RED); stall(m, 758, 8.6, 'VAFLER', -90, BLUE); stall(m, 890, -8.6, 'KAFFE', 90, '#a8762a')
    stand_rows(m, 928, 952, -1); stand_rows(m, 928, 952, 1)
    # What closes the view: the big hall behind the last bridge.
    for i, x in enumerate((-19, -11.5, 11.5, 19)):
        h, lamp, top = cabin(4100 + i, 6.4, 8, BOARDS[(i * 3) % 8], 0, 2); place = stand(1036, x, STREET, 180); m.join(h, place, part(LAST - 1)); lamps.append((place @ lamp, 0.5))
    stave_church(m, 1040, 0, STREET + 0.1, 180, 1.5)
    m.part = part(LAST - 1); m.sweep(lambda q: [(-24, STREET), (24, STREET)], 1020, 1060, 8, 'Snow', SNOW); m.join(_box((0, 0, 0.5), (10.6, 0.4, 1.3), 'Wood', '#54463a'), stand(1020.2, 0), part(LAST - 1))
    crowds()
    return m


def crowds():
    for side in (-1, 1):
        for s in np.arange(-14, 30, 0.8):
            if dice.random() < 0.5: people_at(s + dice.normal(0, 0.2), side * (8.6 + dice.uniform(-0.2, 1.6)), 0.97, -90 * side + dice.normal(0, 20))
        s = 34.0
        while s < VILLAGE - 10:
            for i in range(int(dice.integers(1, 4))):
                if abs(s - ARCH) > 7: people_at(s + i * 0.65 + dice.normal(0, 0.1), side * dice.uniform(8.5, 9.4), 0.98, -90 * side + dice.normal(0, 28))
            s += dice.uniform(10, 26)
        s = VILLAGE + 6
        while s < LENGTH - 14:
            k = ramp(VILLAGE, LENGTH - 60, s)
            for i in range(int(dice.integers(1, 5))): people_at(s + i * 0.62 + dice.normal(0, 0.1), side * dice.uniform(6.4, 7.9), STREET + 0.02, -90 * side + dice.normal(0, 22))
            s += dice.uniform(2.5, 5) + (1 - k) * 5
        for s in np.arange(LENGTH + 36, LAST - 12, 0.9): people_at(s, side * dice.uniform(6.2, 7.9), STREET + 0.02, -90 * side + dice.normal(0, 22))


def places(): return canal.places(mills=())
