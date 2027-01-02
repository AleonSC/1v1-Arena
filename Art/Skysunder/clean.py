"""The two fighters made anew for a drawn look: few, large, smooth shapes, one flat colour each, and ink where they meet.
Same joints, same four paints and the same names for parts as Art/Skysunder, so the game could take them as they are.

Limbs and trunks are skins: rings along z, pushed out where there is muscle. Armour is a patch of that same skin, lifted off it,
so it always sits close. Angles go round z: 0 the left hand's side (+x), -90 the front, 90 the back."""
from base import *
import kiln as was_kiln, tarn as was_tarn

move = kit.move
INK = 0.1  # a shade this dark is drawn as ink


class Skin:
    def __init__(self, rings, bumps=(), square=2.0):
        """rings: (z, x, y, rx, ry), in either order. bumps: (z, angle, how far, half height, half angle)."""
        r = np.array(sorted(rings), float)
        self.z, self.v, self.bumps, self.square = r[:, 0], r[:, 1:], bumps, square
        d = np.diff(self.v, axis=0) / np.diff(self.z)[:, None]
        m = np.vstack([d[:1], (d[1:] + d[:-1]) / 2, d[-1:]])
        for i in range(len(d)):  # never past what was asked for
            flat = np.abs(d[i]) < 1e-9
            m[i][flat] = 0; m[i + 1][flat] = 0
        m[1:-1][(d[1:] * d[:-1]) <= 0] = 0
        self.m = m

    def ring(self, z):
        z = min(max(z, self.z[0]), self.z[-1])
        i = min(max(int(np.searchsorted(self.z, z)) - 1, 0), len(self.z) - 2)
        h = self.z[i + 1] - self.z[i]; t = (z - self.z[i]) / h
        a, b, c, d = 2 * t ** 3 - 3 * t * t + 1, t ** 3 - 2 * t * t + t, -2 * t ** 3 + 3 * t * t, t ** 3 - t * t
        return a * self.v[i] + b * h * self.m[i] + c * self.v[i + 1] + d * h * self.m[i + 1]

    def at(self, z, a, lift=0.0):
        x, y, rx, ry = self.ring(z)
        for bz, ba, far, hz, ha in self.bumps:
            off = (a - ba + 180) % 360 - 180
            lift += far * math.exp(-((z - bz) / hz) ** 2 - (off / ha) ** 2)
        c, s, p = math.cos(math.radians(a)), math.sin(math.radians(a)), 2 / self.square
        c, s = math.copysign(abs(c) ** p, c), math.copysign(abs(s) ** p, s)
        return Vector((x + (rx + lift) * c, y + (ry + lift) * s, z))


def both_ways(*b):
    """Bumps on the left and the same on the right."""
    return [q for z, a, far, hz, ha in b for q in ((z, a, far, hz, ha), (z, 180 - a, far, hz, ha))]


class Clean(Piece):
    def skin(self, s, col, seg=36, rows=22, m=None):
        seg, rows = int(seg * 0.84), max(5, int(rows * 0.72))
        bm = bmesh.new()
        lo, hi = s.z[0], s.z[-1]
        grid = [[bm.verts.new(s.at(lo + (hi - lo) * (0.5 - 0.5 * math.cos(math.pi * i / rows)), 360 * j / seg)) for j in range(seg)] for i in range(rows + 1)]
        for a, b in zip(grid, grid[1:]):
            for j in range(seg):
                bm.faces.new((a[j], a[(j + 1) % seg], b[(j + 1) % seg], b[j]))
        for g, up in ((grid[0], -1), (grid[-1], 1)):
            mid = bm.verts.new(sum((v.co for v in g), Vector()) / seg + Vector((0, 0, up * 0.004)))
            for j in range(seg):
                f = (g[j], g[(j + 1) % seg], mid)
                bm.faces.new(f if up > 0 else f[::-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        self.add(bm, None, col, m, smooth=75)

    def patch(self, s, sides, ends, lift, col, nu=22, nv=16, crown=0.0, under=-0.004, m=None):
        """Armour on a skin. sides(v): its two angles at that height; ends(u): its lowest and highest z at that angle; both take 0 to 1.
        crown: how much further out its middle is."""
        sides = sides if callable(sides) else (lambda v, k=sides: k)
        ends = ends if callable(ends) else (lambda u, k=ends: k)

        def spot(u, v, up):
            a, b = sides(v); lo, hi = ends(u)
            k = 1 - (2 * u - 1) ** 4, 1 - (2 * v - 1) ** 4
            return s.at(lo + (hi - lo) * v, a + (b - a) * u, up + crown * k[0] * k[1])
        bm = bmesh.new()
        nu, nv = max(2, int(nu * 0.8)), max(2, int(nv * 0.75))
        U = [i / nu for i in range(nu + 1)]; V = [i / nv for i in range(nv + 1)]
        top = [[bm.verts.new(spot(u, v, lift)) for u in U] for v in V]
        for a, b in zip(top, top[1:]):
            for j in range(nu):
                bm.faces.new((a[j], a[j + 1], b[j + 1], b[j]))
        rim = [(u, 0) for u in U] + [(1, v) for v in V[1:]] + [(u, 1) for u in U[::-1][1:]] + [(0, v) for v in V[::-1][1:-1]]
        edge = [top[0][j] for j in range(nu + 1)] + [top[i][nu] for i in range(1, nv + 1)] + [top[nv][j] for j in range(nu - 1, -1, -1)] + [top[i][0] for i in range(nv - 1, 0, -1)]
        low = [bm.verts.new(spot(u, v, under)) for u, v in rim]
        for i in range(len(edge)):
            j = (i + 1) % len(edge)
            bm.faces.new((edge[j], edge[i], low[i], low[j]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        self.add(bm, None, col, m, smooth=48)

    def ink(self, s, path, wide, slot, lift=0.0, m=None):
        """A pen stroke on a skin, through (z, angle), thin at both ends."""
        pts = [Vector((z, a, 0)) for z, a in path]
        pts, _ = kit.spline(pts, [1] * len(pts), 6)
        n = len(pts) - 1
        self.tube([s.at(p.x, p.y, lift) for p in pts], [max(0.0004, wide * math.sin(math.pi * (0.06 + 0.88 * i / n)) ** 0.7) for i in range(n + 1)], None, (slot, INK, 0, 0), seg=5, m=m)

    def flame(self, a, way, long, wide, col, curl=0.25, flat=0.55, m=None, n=12):
        """One solid tongue of fire from a: fat low down, a bent tip."""
        a, way = Vector(a), Vector(way).normalized()
        side = way.cross(Vector((1, 0, 0))).normalized()
        line = [a + way * long * t + side * (curl * long * math.sin(t * 2.6) * t) for t in (i / n for i in range(n + 1))]
        self.tube(line, [max(0.0006, wide * (0.55 + 1.9 * t) * (1 - t) ** 0.85 if t < 0.35 else wide * 1.215 * ((1 - t) / 0.65) ** 1.05) for t in (i / n for i in range(n + 1))], None, col, seg=14, flat=flat, m=m, smooth=80)

    def ring(self, c, r, thick, mat, col, seg=28, sides=8, **k):
        super().ring(c, r, thick, mat, col, seg=max(16, int(seg * 0.72)), sides=max(6, sides - 3), **k)

    def dome(self, r, high, col, rim, m, thick=0.016, seg=36, wide=1.0):
        """A round cap with a rolled edge, open below; stands on its rim."""
        w = m @ kit.scale(1, wide, 1)
        prof = [(r * math.cos(t), high * math.sin(t)) for t in (math.pi / 2 * i / 9 for i in range(10))]
        me = Clean('dome'); me.part = self.part
        me.lathe([(0, high - thick), (r * 0.6, high * 0.72 - thick), (r - thick, 0.0)] + prof[:-1] + [(0, high)], None, col, seg=seg, caps=False)
        if rim:
            me.ring((0, 0, 0.002), r - 0.002, thick * 0.82, None, rim, seg=seg, sides=10)
        self.merge(me, w, part=self.part)


# ---------------------------------------------------------------- KILN

P, T, U, A = (PLATE, 1, 0, 0.75), (TRIM, 1, 0, 0.3), (UNDER, 1, 0, 0.35), (ACCENT, 1, 0, 0.9)
FIRE = (ACCENT, 1, LIT, 0)


def Kiln():
    m = Clean('Kiln')
    # ---- hips: a wide sash over trousers, and four plates that hang from it
    m.part = 'Hips'
    hips = Skin([(-0.16, 0, 0.005, 0.10, 0.09), (-0.12, 0, 0.005, 0.185, 0.135), (-0.04, 0, 0.005, 0.215, 0.158), (0.05, 0, 0, 0.195, 0.144), (0.11, 0, 0, 0.13, 0.10)], both_ways((-0.07, 60, 0.022, 0.08, 34)))
    m.skin(hips, T)
    sash = Skin([(0.03, 0, 0, 0.208, 0.156), (0.05, 0, 0, 0.222, 0.17), (0.10, 0, 0, 0.214, 0.164), (0.15, 0, 0, 0.196, 0.152), (0.165, 0, 0, 0.182, 0.14)])
    m.skin(sash, A, seg=44, rows=10)
    m.ink(sash, [(0.095, -170), (0.105, -120), (0.09, -60), (0.1, -10)], 0.0035, ACCENT, 0.001)
    m.ink(sash, [(0.1, 170), (0.088, 120), (0.104, 60), (0.092, 10)], 0.0035, ACCENT, 0.001)
    out = Skin([(-0.30, 0, 0, 0.385, 0.275), (-0.16, 0, 0, 0.352, 0.248), (-0.05, 0, 0, 0.298, 0.212), (0.03, 0, 0, 0.238, 0.184), (0.07, 0, 0, 0.222, 0.17)])
    for s in (0, 1):
        f = (lambda a, b, s=s: (a, b) if not s else (180 - b, 180 - a))
        m.patch(out, lambda v, f=f: f(-27 + 5 * (1 - v), 50 - 4 * (1 - v)), lambda u: (-0.17 - 0.055 * math.sin(math.pi * u), 0.06), 0.02, P, crown=0.012, under=0.002)
        m.patch(out, lambda v, f=f: f(-27 + 5 * (1 - v), 50 - 4 * (1 - v)), lambda u: (-0.17 - 0.055 * math.sin(math.pi * u), -0.142 - 0.055 * math.sin(math.pi * u)), 0.027, A, nv=3, under=0.004)
    # cloth in front and behind
    for a, long in ((-90, 0.36), (90, 0.42)):
        cloth = Skin([(-long - 0.05, 0, 0, 0.27, 0.275), (-0.2, 0, 0, 0.25, 0.236), (-0.06, 0, 0, 0.228, 0.194), (0.0, 0, 0, 0.216, 0.176), (0.06, 0, 0, 0.212, 0.168)])
        m.patch(cloth, lambda v, a=a: (a - 25 - 3 * (1 - v), a + 25 + 3 * (1 - v)), lambda u, long=long: (-long + 0.09 * abs(2 * u - 1) ** 1.3, 0.05), 0.006, P, under=-0.006)
        m.patch(cloth, lambda v, a=a: (a - 28.2, a + 28.2), lambda u, long=long: (-long + 0.09 * abs(2 * u - 1) ** 1.3 - 0.002, -long + 0.026 + 0.09 * abs(2 * u - 1) ** 1.3), 0.011, A, nv=2, under=-0.008)
        m.ink(cloth, [(-0.02, a + 9), (-0.12, a + 12), (-long * 0.7, a + 10)], 0.004, PLATE, 0.006)
        m.ink(cloth, [(-0.01, a - 11), (-0.09, a - 13), (-long * 0.5, a - 14)], 0.0035, PLATE, 0.006)
    m.cyl((0, -0.182, 0.098), 0.062, 0.026, None, A, seg=6, rot=(90, 0, 0), bevel=0.006)
    m.cyl((0, -0.2, 0.098), 0.034, 0.012, None, FIRE, seg=28, rot=(90, 0, 0))

    # ---- chest: a dark suit that shows the belly's muscles, a breastplate, and a back with the fire's sign on it
    m.part = 'Chest'
    front = both_ways((0.245, -62, 0.022, 0.075, 27), (0.05, -72, 0.012, 0.028, 11), (-0.015, -72, 0.012, 0.026, 11), (-0.08, -72, 0.010, 0.026, 11), (0.10, -8, 0.016, 0.09, 24), (0.27, 60, 0.02, 0.09, 26), (0.12, 30, 0.018, 0.10, 26))
    body = Skin([(-0.15, 0, 0, 0.145, 0.11), (-0.10, 0, 0, 0.158, 0.12), (-0.02, 0, 0, 0.168, 0.124), (0.08, 0, 0, 0.20, 0.138), (0.19, 0, 0.004, 0.252, 0.158), (0.29, 0, 0.006, 0.275, 0.16), (0.355, 0, 0.008, 0.235, 0.135), (0.40, 0, 0.01, 0.145, 0.105), (0.44, 0, 0.006, 0.092, 0.09), (0.52, 0, 0, 0.08, 0.082)],
                front + [(0.0, -90, -0.012, 0.12, 6), (0.2, 90, -0.02, 0.2, 9)])
    m.skin(body, U, seg=56, rows=34)
    m.ink(body, [(0.09, -90), (0.0, -90), (-0.1, -90)], 0.0035, UNDER, 0.001)
    for s in (0, 1):
        f = (lambda a, s=s: a if not s else 180 - a)
        for z in (0.02, -0.048):
            m.ink(body, [(z + 0.004, f(-86)), (z - 0.003, f(-72)), (z + 0.01, f(-55))], 0.0034, UNDER, 0.001)
        m.ink(body, [(0.12, f(-52)), (0.04, f(-46)), (-0.08, f(-50))], 0.0036, UNDER, 0.001)
        # the breastplate, in two halves, and the shoulder blades
        m.patch(body, lambda v, f=f, s=s: tuple(sorted((f(-88.5), f(-12 - 6 * (1 - v))))), lambda u, s=s: ((0.125 + 0.05 * (u if not s else 1 - u) ** 1.6 - 0.018 * math.sin(math.pi * u)), 0.352 - 0.02 * (1 - (u if not s else 1 - u))), 0.024, P, crown=0.02, nu=26, nv=18)
        m.patch(body, lambda v, f=f: tuple(sorted((f(88.5), f(10 + 8 * (1 - v))))), lambda u, s=s: ((0.075 + 0.075 * ((1 - u) if not s else u) ** 1.2), 0.36 - 0.014 * math.sin(math.pi * u)), 0.022, P, crown=0.016, nu=26, nv=18)
        m.patch(body, lambda v, f=f: tuple(sorted((f(-52), f(18)))), (0.035, 0.082), 0.014, T, nv=5)
        m.patch(body, lambda v, f=f: tuple(sorted((f(-48), f(18)))), (-0.032, 0.012), 0.014, T, nv=5)
    m.ring((0, 0.004, 0.415), 0.128, 0.026, None, A, seg=48, sides=14, rot=(7, 0, 0))
    m.lathe([(0.052, -0.02), (0.075, -0.02), (0.08, 0.008), (0.074, 0.02), (0.058, 0.02), (0.052, 0.008)], None, A, c=(0, -0.206, 0.215), rot=(84, 0, 0), seg=40, caps=False)
    m.cyl((0, -0.206, 0.215), 0.057, 0.02, None, FIRE, seg=36, rot=(84, 0, 0))
    for x in (-0.024, 0, 0.024):
        h = math.sqrt(0.054 ** 2 - x * x)
        m.tube([(x, -0.216, 0.215 - h), (x, -0.226, 0.215 + h)], 0.0056, None, (TRIM, 1, 0, 0), seg=8)
    # the sign on its back: a ring, and a flame of three tongues in it
    back = at((0, 0.207, 0.235), (90, 0, 180)) @ at((0, 0, 0), (-3, 0, 0))
    m.cyl((0, 0.2, 0.235), 0.088, 0.018, None, (UNDER, 1, 0, 0), seg=44, rot=(87, 0, 0))
    m.ring((0, 0.21, 0.235), 0.088, 0.0095, None, A, seg=48, sides=8, rot=(87, 0, 0))
    sign = [(0, -0.062), (0.030, -0.052), (0.047, -0.024), (0.045, 0.006), (0.030, 0.034), (0.027, 0.010), (0.016, 0.022), (0.012, 0.046), (0.0, 0.068), (-0.010, 0.040), (-0.022, 0.016), (-0.028, 0.034), (-0.044, 0.004), (-0.046, -0.026), (-0.030, -0.052)]
    m.slab(sign, 0.008, None, FIRE, m=back)
    for s in (-1, 1):  # two flues
        m.tube([(s * 0.15, 0.13, 0.17), (s * 0.165, 0.2, 0.25), (s * 0.175, 0.215, 0.36), (s * 0.18, 0.222, 0.43)], [0.036, 0.036, 0.036, 0.036], None, T, seg=18, smooth_path=5)
        m.ring((s * 0.18, 0.222, 0.43), 0.036, 0.011, None, A, seg=28, sides=10)
        m.cyl((s * 0.18, 0.222, 0.428), 0.032, 0.012, None, FIRE, seg=24)

    # ---- the helm: an egg with a jaw, two burning eyes under one brow, and fire for hair
    m.part = 'Head'
    m.skin(Skin([(-0.06, 0, 0.004, 0.074, 0.078), (0.0, 0, 0.004, 0.07, 0.076), (0.06, 0, 0, 0.07, 0.08)]), U, seg=28, rows=6)
    helm = Skin([(-0.022, 0, -0.028, 0.03, 0.05), (-0.012, 0, -0.026, 0.062, 0.088), (0.02, 0, -0.012, 0.093, 0.118), (0.07, 0, 0, 0.12, 0.138), (0.13, 0, 0.004, 0.134, 0.148), (0.19, 0, 0.008, 0.131, 0.145), (0.24, 0, 0.012, 0.108, 0.121), (0.275, 0, 0.016, 0.07, 0.08), (0.29, 0, 0.018, 0.025, 0.03)], both_ways((0.03, -60, -0.008, 0.05, 20)))
    m.skin(helm, P, seg=52, rows=30)
    m.patch(helm, (-158, -22), (0.098, 0.152), 0.0015, (UNDER, 0.7, 0, 0), nu=30, nv=5)   # the dark behind the eyes
    for s in (0, 1):
        f = (lambda a, s=s: a if not s else 180 - a)
        m.patch(helm, lambda v, f=f: tuple(sorted((f(-80 + 4 * v), f(-40)))), lambda u, s=s: ((0.108 + 0.013 * (u if not s else 1 - u)), 0.121 + 0.026 * (u if not s else 1 - u)), 0.005, FIRE, nu=10, nv=4)
        m.patch(helm, lambda v, f=f: tuple(sorted((f(-24 + 8 * v), f(34)))), lambda u, s=s: (0.03 + 0.045 * (u if not s else 1 - u), 0.165), 0.014, T, nu=14, nv=8, crown=0.006)  # cheeks
        m.cyl((0.152 if not s else -0.152, 0.012, 0.115), 0.03, 0.024, None, A, seg=6, rot=(0, 90, 0), bevel=0.004)
    m.patch(helm, lambda v: (-164 + 8 * v, -16 - 8 * v), lambda u: (0.142 + 0.022 * abs(2 * u - 1) ** 1.2, 0.176 + 0.018 * abs(2 * u - 1)), 0.017, A, nu=34, nv=5, crown=0.004)  # the brow
    m.patch(helm, lambda v: (90 - 11 - 5 * v, 90 + 11 + 5 * v), (0.045, 0.272), 0.01, T, nu=8, nv=18, crown=0.006)  # a comb over the back of it
    m.patch(helm, lambda v: (28 - 6 * (1 - v), 152 + 6 * (1 - v)), lambda u: (-0.012 + 0.02 * abs(2 * u - 1), 0.05), 0.022, A, nu=24, nv=4, crown=0.006)  # and a guard for the neck
    for x in (-19, -9.5, 0, 9.5, 19):  # the grate
        m.patch(helm, (-90 + x - 2.5, -90 + x + 2.5), (0.012 + 0.0004 * abs(x), 0.076), 0.003, FIRE, nu=2, nv=6)
    m.ink(helm, [(0.082, -130), (0.088, -110), (0.09, -90), (0.088, -70), (0.082, -50)], 0.0034, PLATE, 0.001)
    m.lathe([(0.066, -0.03), (0.056, 0.01), (0.054, 0.045), (0.07, 0.056), (0.07, 0.072), (0.05, 0.072), (0.046, 0.05), (0, 0.05)], None, T, c=(0, 0.03, 0.278), rot=(-12, 0, 0), seg=30, caps=False)
    m.ring((0, 0.043, 0.342), 0.063, 0.0105, None, A, seg=36, sides=10, rot=(-12, 0, 0))
    HOT, WARM = (ACCENT, 1.25, LIT, 0), (ACCENT, 0.8, LIT, 0)

    def hair(forms, big, more):
        m.part = 'Head-' + forms
        root = Vector((0, 0.045, 0.33))
        m.flame(root, (0, 0.24, 1), 0.27 * big, 0.052, HOT, 0.2)
        for i in range(more):
            t = (i + 0.5) / more
            for s in (-1, 1):
                m.flame(root + Vector((s * 0.02, 0.004 * i, -0.006)), (s * (0.28 + 0.62 * t), 0.34 + 0.35 * t, 1 - 0.42 * t), (0.22 - 0.055 * t) * big, 0.04, WARM if i % 2 == 0 else HOT, 0.26)
    hair('0', 0.9, 1)
    hair('1', 1.15, 2)
    hair('2', 1.2, 2)
    hair('3', 1.45, 3)
    hair('4', 1.65, 3)
    m.part = 'Head-3'  # obsidian: two horns
    for s in (-1, 1):
        m.tube([(s * 0.1, 0.0, 0.215), (s * 0.19, 0.0, 0.265), (s * 0.235, -0.02, 0.36), (s * 0.215, -0.05, 0.46)], [0.034, 0.03, 0.019, 0.001], None, (PLATE, 1.5, 0, 0.95), seg=14, smooth_path=6)
    m.part = 'Head-4'  # white heat: a ring of gold behind the head
    m.ring((0, 0.16, 0.14), 0.34, 0.013, None, FIRE, seg=80, sides=8, rot=(90, 0, 0))
    for a in range(0, 360, 45):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        m.tube([(0.36 * c, 0.16, 0.14 + 0.36 * s), (0.40 * c, 0.16, 0.14 + 0.40 * s), ((0.52 if a % 90 == 0 else 0.46) * c, 0.16, 0.14 + (0.52 if a % 90 == 0 else 0.46) * s)], [0.004, 0.02, 0.001], None, FIRE, seg=8)

    def side(s):
        # ---- arms
        m.part = 'Upper' + s
        arm = Skin([(0.085, -0.01, 0, 0.03, 0.03), (0.06, -0.005, 0, 0.085, 0.085), (0.0, 0, 0, 0.118, 0.112), (-0.08, 0, 0, 0.108, 0.106), (-0.17, 0, 0, 0.094, 0.096), (-0.26, 0, 0, 0.08, 0.083), (-0.32, 0, 0, 0.078, 0.079), (-0.36, 0, 0, 0.05, 0.05)],
                   ((-0.17, -95, 0.03, 0.075, 42), (-0.13, 85, 0.027, 0.085, 42)))
        m.skin(arm, U, seg=36, rows=22)
        m.ink(arm, [(-0.08, -40), (-0.17, -36), (-0.25, -52)], 0.0036, UNDER, 0.001)
        m.ink(arm, [(-0.09, 30), (-0.17, 28), (-0.23, 44)], 0.0036, UNDER, 0.001)
        m.dome(0.17, 0.168, P, A, at((0.034, 0, 0.0), (0, 33, 0)), thick=0.018, wide=1.02)
        m.dome(0.15, 0.10, T, None, at((0.05, 0, -0.052), (0, 28, 0)), thick=0.016)
        m.part = 'Fore' + s
        fore = Skin([(0.045, 0, 0, 0.03, 0.03), (0.03, 0, 0, 0.062, 0.062), (0.0, 0, 0, 0.074, 0.074), (-0.07, 0, 0, 0.084, 0.086), (-0.15, 0, 0, 0.082, 0.084), (-0.25, 0, 0, 0.064, 0.068), (-0.30, 0, 0, 0.06, 0.064)])
        m.skin(fore, U, seg=32, rows=16)
        cuff = Skin([(-0.29, 0, 0, 0.088, 0.09), (-0.275, 0, 0, 0.105, 0.107), (-0.2, 0, 0, 0.103, 0.105), (-0.11, 0, 0, 0.106, 0.108), (-0.065, 0, 0, 0.118, 0.12), (-0.05, 0, 0, 0.11, 0.112), (-0.052, 0, 0, 0.08, 0.08)][:-1])
        m.skin(cuff, P, seg=40, rows=18)
        m.ring((0, 0, -0.058), 0.112, 0.0135, None, A, seg=44, sides=10)
        m.ring((0, 0, -0.278), 0.099, 0.0135, None, A, seg=44, sides=10)
        for a in (-26, 0, 26):
            m.patch(cuff, (a - 5, a + 5), (-0.225, -0.115), 0.003, FIRE, nu=2, nv=8)
        keep, m.place = m.place, m.place @ move(0, 0, -0.29) @ kit.scale(1.14) @ move(0, 0, 0.29)
        # the fist
        m.box((0.004, 0.002, -0.338), (0.098, 0.132, 0.105), None, U, bevel=0.034, seg=5)
        for k in range(4):
            y = -0.052 + k * 0.0355
            m.box((0.006, y, -0.39), (0.104, 0.0335, 0.056), None, (UNDER, 1.15, 0, 0.35), bevel=0.0135, seg=4)
            m.box((-0.05, y, -0.358), (0.03, 0.0325, 0.07), None, (UNDER, 1.15, 0, 0.35), bevel=0.012, seg=4)
        m.tube([(-0.022, -0.066, -0.31), (-0.05, -0.082, -0.35), (-0.066, -0.05, -0.386)], [0.021, 0.02, 0.017], None, (UNDER, 1.15, 0, 0.35), seg=14, smooth_path=5)
        hand = Skin([(-0.40, 0.012, 0, 0.05, 0.066), (-0.36, 0.01, 0, 0.055, 0.074), (-0.30, 0.004, 0, 0.056, 0.074)], square=3.2)
        m.patch(hand, (-52, 52), (-0.385, -0.298), 0.012, P, nu=12, nv=8, crown=0.006)
        m.place = keep
        m.part = 'Fore' + s + '-234'  # forge: hammers for hands
        m.lathe([(0.1, -0.2), (0.142, -0.215), (0.15, -0.232), (0.15, -0.318), (0.142, -0.335), (0.1, -0.345)], None, P, seg=6, caps=False, smooth=20)
        m.lathe([(0.151, -0.262), (0.158, -0.266), (0.158, -0.286), (0.151, -0.29)], None, A, seg=6, caps=False, smooth=20)
        m.part = 'Upper' + s + '-234'  # and a second, taller plate on the shoulder
        m.tube([(0.02, 0, 0.17), (0.11, 0, 0.225), (0.2, 0, 0.24), (0.31, 0, 0.30)], [0.05, 0.06, 0.04, 0.001], None, A, seg=16, smooth_path=6, flat=0.8)
        m.part = 'Upper' + s + '-3'
        for k, (y, up, far) in enumerate(((0.10, 0.40, 0.27), (-0.09, 0.34, 0.25), (0.15, 0.22, 0.36))):
            m.tube([(0.07, y * 0.6, 0.1), (far * 0.62, y, up * 0.62), (far, y * 1.35, up)], [0.04, 0.034, 0.001], None, (PLATE, 1.5, 0, 0.95), seg=6, smooth=20, smooth_path=3)
        # ---- legs: wide trousers, caught by the greaves
        m.part = 'Thigh' + s
        leg = Skin([(0.08, -0.03, 0, 0.05, 0.06), (0.05, -0.018, 0, 0.115, 0.115), (-0.02, 0.0, 0.002, 0.142, 0.142), (-0.14, 0.012, 0.002, 0.152, 0.152), (-0.26, 0.012, 0, 0.148, 0.148), (-0.35, 0.006, 0, 0.134, 0.138), (-0.42, 0, 0, 0.118, 0.122), (-0.48, 0, 0, 0.095, 0.1), (-0.52, 0, 0, 0.05, 0.05)],
                   ((-0.36, 100, 0.014, 0.03, 50), (-0.43, 80, 0.012, 0.022, 60), (-0.40, -20, 0.012, 0.03, 40), (-0.3, 10, 0.010, 0.05, 40)))
        m.skin(leg, T, seg=40, rows=28)
        for path in (((-0.06, -60), (-0.18, -68), (-0.31, -58)), ((-0.33, -8), (-0.375, 22), (-0.36, 58)), ((-0.39, 130), (-0.41, 95), (-0.385, 62)), ((-0.1, 60), (-0.2, 74), (-0.29, 70)), ((-0.35, -120), (-0.385, -96), (-0.375, -66))):
            m.ink(leg, path, 0.0045, TRIM, 0.0015)
        m.part = 'Shin' + s
        shin = Skin([(0.09, 0, 0, 0.03, 0.03), (0.07, 0, 0, 0.08, 0.085), (0.0, 0, 0, 0.108, 0.112), (-0.05, 0, 0, 0.108, 0.114), (-0.12, 0, 0.008, 0.104, 0.112), (-0.22, 0, 0.01, 0.092, 0.1), (-0.33, 0, 0.004, 0.072, 0.078), (-0.39, 0, 0, 0.07, 0.076), (-0.43, 0, 0, 0.074, 0.082)], ((-0.13, 90, 0.014, 0.08, 40),))
        m.skin(shin, T, seg=32, rows=22)
        greave = Skin([(-0.415, 0, 0, 0.082, 0.09), (-0.4, 0, 0, 0.095, 0.103), (-0.34, 0, 0.004, 0.086, 0.094), (-0.22, 0, 0.012, 0.107, 0.116), (-0.13, 0, 0.012, 0.121, 0.129), (-0.09, 0, 0.008, 0.124, 0.13), (-0.08, 0, 0.008, 0.116, 0.122)], ((-0.17, 90, 0.012, 0.08, 40),))
        m.skin(greave, P, seg=40, rows=22)
        m.ring((0, 0.008, -0.085), 0.12, 0.0135, None, A, seg=44, sides=10)
        m.ring((0, 0, -0.402), 0.091, 0.0125, None, A, seg=40, sides=10)
        m.ink(greave, [(-0.11, -90), (-0.24, -90), (-0.38, -90)], 0.004, PLATE, 0.001)
        m.ink(greave, [(-0.12, 84), (-0.22, 90), (-0.32, 86)], 0.004, PLATE, 0.001)
        m.dome(0.084, 0.06, P, A, at((0, -0.078, -0.005), (84, 0, 0)), thick=0.012, wide=1.18)
        m.part = 'Foot' + s
        m.blob([((0, 0.012, 0.03), (0, 0.022, -0.045), 0.07, 0.076), ((0, 0.01, -0.03), (0, -0.13, -0.052), 0.068, 0.05), ((0, 0.03, -0.05), 0.058)], None, P, voxel=0.0115, smooth=14)
        m.slab([(-0.052, -0.172), (0, -0.196), (0.052, -0.172), (0.076, -0.1), (0.07, 0.03), (0.055, 0.082), (-0.055, 0.082), (-0.07, 0.03), (-0.076, -0.1)], 0.03, None, T, m=at((0, 0, -0.104)), bevel=0.007)
        m.dome(0.056, 0.036, A, None, at((0, -0.135, -0.055), (28, 0, 0)), thick=0.01, wide=1.1)
    m.both(side)
    m.part = 'Orbit-4'  # white heat: sparks of gold that circle it
    for i in range(8):
        a, z = i * math.pi / 4, 0.16 * math.sin(i * 2.4)
        r = 0.86 + 0.08 * math.cos(i * 1.7)
        c = Vector((r * math.cos(a), r * math.sin(a), z))
        m.tube([c + Vector((0, 0, -0.09)), c, c + Vector((0, 0, 0.12))], [0.001, 0.026, 0.001], None, FIRE, seg=6)
    m.hollow(was_kiln.REST, strong=0.5, reach=0.4)
    return m


# ---------------------------------------------------------------- TARN

FIN, LAMP, ICE, W = (TRIM, 1, 0, 0.8), (ACCENT, 1, LIT, 0), (PLATE, 1.25, 0, 1.0), (TRIM, 1, 0, 0.85)


def Tarn():
    m = Clean('Tarn')
    sail = lambda n, f: [f(k / (n - 1)) for k in range(n)]
    # ---- hips: a belt of white, and a coat of four long fins, open in front
    m.part = 'Hips'
    hips = Skin([(-0.14, 0, 0.005, 0.07, 0.065), (-0.11, 0, 0.006, 0.135, 0.105), (-0.04, 0, 0.008, 0.166, 0.126), (0.04, 0, 0.004, 0.15, 0.112), (0.12, 0, 0, 0.126, 0.096), (0.2, 0, 0, 0.115, 0.092)], both_ways((-0.05, 58, 0.018, 0.07, 32)))
    m.skin(hips, U)
    belt = Skin([(-0.06, 0, 0.006, 0.198, 0.150), (0.0, 0, 0.004, 0.188, 0.144), (0.05, 0, 0.002, 0.168, 0.128), (0.11, 0, 0, 0.146, 0.113)])
    for s in (0, 1):
        f = (lambda a, s=s: a if not s else 180 - a)
        m.patch(belt, lambda v, f=f: tuple(sorted((f(-88), f(89)))), lambda u, s=s: (-0.052 + 0.07 * math.sin(math.pi * 0.62 * (u if not s else 1 - u)), 0.0 + 0.07 * math.sin(math.pi * 0.62 * (u if not s else 1 - u))), 0.008, W, nu=34, nv=5, crown=0.004)
    m.lathe([(0, 0.02), (0.026, 0.014), (0.034, 0.0), (0.034, -0.012)], None, LAMP, c=(0, -0.166, -0.018), rot=(90, 0, 0), seg=28, caps=False)
    m.ring((0, -0.16, -0.018), 0.036, 0.0085, None, A, seg=36, sides=10, rot=(90, 0, 0))
    for s in (0, 1):
        for i, (a, wide, long, slot) in enumerate(((58, 34, 0.60, P), (8, 34, 0.50, P), (-38, 26, 0.34, W))):
            f = (lambda q, s=s: q if not s else 180 - q)
            coat = Skin([(-0.72, 0, 0.03, 0.335, 0.33), (-0.45, 0, 0.02, 0.265, 0.25), (-0.2, 0, 0.01, 0.228, 0.19), (-0.06, 0, 0.006, 0.206, 0.158), (0.0, 0, 0.004, 0.194, 0.15), (0.06, 0, 0.002, 0.172, 0.133)])
            m.patch(coat, lambda v, f=f, a=a, wide=wide: tuple(sorted((f(a - wide * (0.42 + 0.58 * min(1, v * 1.9) ** 0.7)), f(a + wide * (0.42 + 0.58 * min(1, v * 1.9) ** 0.7))))),
                    lambda u, long=long: (-long + 0.16 * abs(2 * u - 1) ** 1.5, 0.028), 0.009 + 0.006 * (2 - i), slot, nu=18, nv=22, under=-0.001 + 0.006 * (2 - i))
            m.ink(coat, [(-0.03, f(a)), (-long * 0.5, f(a + 2)), (-long * 0.86, f(a))], 0.0045, slot[0], 0.01 + 0.006 * (2 - i))

    # ---- chest: lean, a breastplate with a keel, gills that shine
    m.part = 'Chest'
    body = Skin([(-0.13, 0, 0, 0.105, 0.084), (-0.08, 0, 0, 0.112, 0.088), (-0.01, 0, 0, 0.12, 0.09), (0.08, 0, 0, 0.145, 0.104), (0.17, 0, 0.002, 0.178, 0.12), (0.255, 0, 0.004, 0.196, 0.122), (0.315, 0, 0.006, 0.168, 0.1), (0.36, 0, 0.006, 0.105, 0.078), (0.40, 0, 0.002, 0.066, 0.064), (0.47, 0, -0.002, 0.056, 0.058)],
                both_ways((0.225, -52, 0.014, 0.075, 30), (0.24, 58, 0.016, 0.08, 26), (0.1, 25, 0.012, 0.09, 26), (0.03, -70, 0.008, 0.03, 12), (-0.04, -70, 0.008, 0.03, 12)) + [(0.0, -90, -0.01, 0.1, 7), (0.15, 90, -0.016, 0.2, 9)])
    m.skin(body, U, seg=52, rows=32)
    m.ink(body, [(0.05, -90), (-0.02, -90), (-0.11, -90)], 0.003, UNDER, 0.001)
    for s in (0, 1):
        f = (lambda a, s=s: a if not s else 180 - a)
        w = (lambda u, s=s: u if not s else 1 - u)
        m.patch(body, lambda v, f=f: tuple(sorted((f(-88), f(-8 - 10 * (1 - v))))), lambda u, w=w: (0.095 + 0.075 * w(u) ** 1.1, 0.312 - 0.018 * (1 - w(u))), 0.016, P, crown=0.007, nu=24, nv=18)
        m.patch(body, lambda v, f=f: tuple(sorted((f(86), f(6 + 12 * (1 - v))))), lambda u, w=w: (0.06 + 0.10 * (1 - w(u)) ** 1.1, 0.318 - 0.012 * math.sin(math.pi * u)), 0.017, P, crown=0.012, nu=24, nv=18)
        for k in range(3):
            z = 0.062 - 0.05 * k
            m.patch(body, lambda v, f=f, k=k: tuple(sorted((f(-66 + 4 * k), f(-14 + 2 * k)))), lambda u, w=w, z=z: (z + 0.03 * w(u) - 0.0095 * math.sin(math.pi * u) ** 0.7, z + 0.03 * w(u) + 0.0095 * math.sin(math.pi * u) ** 0.7 + 0.0005), 0.004, LAMP, nu=16, nv=2)
    m.tube([(0, -0.145, 0.315), (0, -0.172, 0.22), (0, -0.158, 0.12), (0, -0.12, 0.035)], [0.012, 0.019, 0.015, 0.001], None, W, seg=12, smooth_path=7)
    m.lathe([(0, 0.024), (0.022, 0.017), (0.03, 0.0), (0.03, -0.014)], None, LAMP, c=(0, -0.176, 0.235), rot=(86, 0, 0), seg=28, caps=False)
    m.ring((0, -0.17, 0.235), 0.032, 0.008, None, A, seg=36, sides=10, rot=(86, 0, 0))
    collar = Skin([(0.32, 0, 0.004, 0.118, 0.09), (0.36, 0, 0.004, 0.1, 0.088), (0.40, 0, 0.004, 0.098, 0.094)])
    m.patch(collar, (-246, 66), lambda u: (0.325, 0.352 + 0.045 * abs(2 * u - 1) ** 1.4), 0.012, W, nu=44, nv=6)
    m.fin(sail(15, lambda t: (0, 0.128 + 0.012 * math.sin(math.pi * t), 0.33 - 0.36 * t)), sail(15, lambda t: (0, 0.14 + 0.15 * math.sin(math.pi * min(1, 0.16 + t)) ** 0.8, 0.37 - 0.44 * t)), W, thick=0.012)

    # ---- the helm: a drop of water, swept back; a dark pane with two eyes; three gills a side
    m.part = 'Head'
    m.skin(Skin([(-0.05, 0, 0, 0.052, 0.056), (0.0, 0, 0, 0.05, 0.055), (0.05, 0, 0, 0.052, 0.06)]), U, seg=24, rows=6)
    helm = Skin([(-0.012, 0, -0.05, 0.014, 0.022), (-0.004, 0, -0.046, 0.036, 0.055), (0.03, 0, -0.022, 0.069, 0.092), (0.08, 0, -0.002, 0.094, 0.118), (0.135, 0, 0.008, 0.106, 0.133), (0.19, 0, 0.02, 0.1, 0.13), (0.235, 0, 0.034, 0.074, 0.102), (0.262, 0, 0.045, 0.04, 0.06), (0.27, 0, 0.05, 0.012, 0.02)])
    m.skin(helm, P, seg=48, rows=30)
    m.tube([(0, 0.05, 0.20), (0, 0.15, 0.235), (0, 0.25, 0.27), (0, 0.36, 0.335)], [0.078, 0.062, 0.036, 0.001], None, P, seg=26, smooth_path=7)  # its tail
    m.patch(helm, lambda v: (-160 + 10 * (1 - v), -20 - 10 * (1 - v)), lambda u: (0.055 + 0.028 * abs(2 * u - 1) ** 1.5, 0.158 + 0.012 * abs(2 * u - 1)), 0.003, (UNDER, 0.75, 0, 1.0), nu=34, nv=10)
    for s in (0, 1):
        f = (lambda a, s=s: a if not s else 180 - a)
        w = (lambda u, s=s: u if not s else 1 - u)
        m.patch(helm, lambda v, f=f: tuple(sorted((f(-79 + 3 * v), f(-38)))), lambda u, w=w: (0.103 + 0.026 * w(u), 0.117 + 0.034 * w(u) - 0.010 * w(u) ** 3), 0.0065, LAMP, nu=12, nv=4)
        sgn = 1 if not s else -1
        for i in range(3):
            tip = Vector((sgn * (0.17 - 0.012 * i), 0.17 - 0.02 * i, 0.115 - 0.095 * i))
            root = Vector((sgn * 0.09, 0.03, 0.17 - 0.045 * i))
            up = Vector((0, 0.03, 0.028))
            m.fin(sail(11, lambda t: root + tip * t + up * 1.1 * math.sin(math.pi * t) * (1 - 0.3 * t) + Vector((0, 0, 0.012 * (1 - t)))), sail(11, lambda t: root + tip * t - up * 0.7 * math.sin(math.pi * t) - Vector((0, 0, 0.012 * (1 - t)))), W if i != 1 else A, thick=0.009)
    m.patch(helm, lambda v: (-168 + 6 * v, -12 - 6 * v), lambda u: (0.150 + 0.026 * abs(2 * u - 1), 0.172 + 0.032 * abs(2 * u - 1)), 0.011, W, nu=34, nv=4, crown=0.003)
    m.part = 'Head-1234'  # the lantern on its stalk
    m.tube([(0, 0.0, 0.262), (0, -0.03, 0.37), (0, -0.13, 0.43), (0, -0.225, 0.40), (0, -0.25, 0.355)], [0.014, 0.011, 0.009, 0.008, 0.007], None, W, seg=12, smooth_path=8)
    m.ball((0, -0.252, 0.315), 0.038, None, LAMP, seg=26)
    m.ring((0, -0.252, 0.348), 0.017, 0.007, None, A, seg=24, sides=8)
    m.part = 'Head-23'  # frost: antlers of ice
    for s in (-1, 1):
        a, b, c, d = Vector((s * 0.06, 0.03, 0.235)), Vector((s * 0.15, 0.06, 0.36)), Vector((s * 0.235, 0.11, 0.49)), Vector((s * 0.25, 0.16, 0.66))
        m.tube([a, b, c, d], [0.026, 0.023, 0.018, 0.001], None, ICE, seg=12, smooth_path=6)
        m.tube([b, (s * 0.24, 0.05, 0.40), (s * 0.31, 0.03, 0.48)], [0.019, 0.017, 0.001], None, ICE, seg=12, smooth_path=5)
        m.tube([c, (s * 0.31, 0.12, 0.54), (s * 0.38, 0.12, 0.63)], [0.016, 0.014, 0.001], None, ICE, seg=12, smooth_path=5)
    m.part = 'Head-4'  # the deep: a bell over the helm, with a few long arms
    m.lathe([(0.0, 0.40), (0.08, 0.392), (0.155, 0.36), (0.21, 0.305), (0.232, 0.245), (0.222, 0.235), (0.2, 0.29), (0.147, 0.342), (0.07, 0.374), (0, 0.38)][::-1], None, (PLATE, 1.0, 0, 1.0), seg=64, caps=False, c=(0, 0.045, 0), wave=lambda a, t: 1 + 0.035 * math.cos(a * 8) * math.sin(math.pi * t))
    m.ring((0, 0.045, 0.24), 0.228, 0.0105, None, LAMP, seg=64, sides=8)
    for k in range(7):
        a = math.radians(-10 + 200 * k / 6)
        x, y = math.cos(a) * 0.226, math.sin(a) * 0.226 + 0.045
        long = 0.42 + 0.14 * (k % 2)
        m.tube([(x, y, 0.235), (x * 1.18, y * 1.15 + 0.02, 0.235 - long * 0.4), (x * 1.02, y * 1.1 + 0.05, 0.235 - long * 0.75), (x * 1.16, y * 1.2 + 0.08, 0.235 - long)], [0.013, 0.011, 0.008, 0.001], None, LAMP, seg=8, smooth_path=6)

    def side(s):
        # ---- arms: slim, a long fin along the forearm
        m.part = 'Upper' + s
        arm = Skin([(0.06, -0.006, 0, 0.02, 0.02), (0.042, -0.004, 0, 0.058, 0.058), (0.0, 0, 0, 0.074, 0.072), (-0.07, 0, 0, 0.064, 0.066), (-0.16, 0, 0, 0.054, 0.058), (-0.25, 0, 0, 0.048, 0.05), (-0.30, 0, 0, 0.047, 0.048), (-0.33, 0, 0, 0.03, 0.03)], ((-0.14, -92, 0.014, 0.065, 42), (-0.11, 88, 0.013, 0.08, 42)))
        m.skin(arm, U, seg=30, rows=20)
        m.ink(arm, [(-0.09, -38), (-0.15, -34), (-0.21, -50)], 0.003, UNDER, 0.001)
        m.dome(0.121, 0.115, P, W, at((0.022, 0, -0.002), (0, 30, 0)), thick=0.0125, wide=1.02)
        m.dome(0.107, 0.07, W, None, at((0.034, 0, -0.045), (0, 26, 0)), thick=0.011)
        m.part = 'Fore' + s
        fore = Skin([(0.034, 0, 0, 0.02, 0.02), (0.022, 0, 0, 0.04, 0.041), (0.0, 0, 0, 0.049, 0.05), (-0.06, 0, 0, 0.055, 0.058), (-0.13, 0, 0, 0.051, 0.055), (-0.22, 0, 0, 0.038, 0.043), (-0.29, 0, 0, 0.032, 0.038), (-0.31, 0, 0, 0.028, 0.034)])
        m.skin(fore, U, seg=28, rows=16)
        cuff = Skin([(-0.275, 0, 0, 0.044, 0.05), (-0.262, 0, 0, 0.053, 0.059), (-0.2, 0, 0, 0.054, 0.059), (-0.1, 0, 0, 0.069, 0.072), (-0.05, 0, 0, 0.074, 0.077), (-0.04, 0, 0, 0.066, 0.069)])
        m.skin(cuff, P, seg=36, rows=18)
        m.ring((0, 0, -0.045), 0.0705, 0.0085, None, W, seg=40, sides=8)
        m.ring((0, 0, -0.266), 0.05, 0.0085, None, W, seg=36, sides=8)
        m.fin(sail(13, lambda t: (0.05, 0.045, -0.255 + 0.21 * t)), sail(13, lambda t: (0.07 + 0.05 * t, 0.055 + 0.17 * math.sin(math.pi * min(1, 0.08 + t * 0.66)) ** 1.1, -0.27 + 0.36 * t)), W, thick=0.011)
        m.box((0, -0.002, -0.334), (0.04, 0.076, 0.088), None, U, bevel=0.017, seg=5)
        for k in range(4):
            y = -0.0295 + k * 0.0188
            long = (0.072, 0.086, 0.081, 0.062)[k]
            m.tube([(0, y, -0.362), (-0.005, y, -0.372 - long * 0.55), (-0.014, y, -0.374 - long)], [0.0112, 0.0102, 0.0062], None, (UNDER, 1.15, 0, 0.4), seg=12, smooth_path=3)
        m.tube([(-0.004, -0.032, -0.31), (-0.014, -0.06, -0.345), (-0.02, -0.062, -0.388)], [0.0135, 0.012, 0.007], None, (UNDER, 1.15, 0, 0.4), seg=12, smooth_path=4)
        m.part = 'Fore' + s + '-1234'  # current: the fin grows to a blade
        m.fin(sail(13, lambda t: (0.056, 0.05, -0.29 + 0.30 * t)), sail(13, lambda t: (0.09 + 0.05 * t, 0.06 + 0.25 * math.sin(math.pi * min(1, 0.05 + 0.66 * t)), -0.38 + 0.60 * t)), (PLATE, 1, 0, 0.85), thick=0.011)
        m.part = 'Upper' + s + '-23'  # frost: ice on the shoulders
        for x, y, z, r in ((0.235, 0.0, 0.29, 0.043), (0.29, 0.06, 0.165, 0.036), (0.2, -0.08, 0.2, 0.034)):
            m.shard((0.05, y * 0.4, 0.03), (x, y, z), r, ICE, sides=6, flat=0.85, seed=2)
        m.part = 'Upper' + s + '-34'  # storm: long fins sweep back from the shoulders
        m.fin(sail(15, lambda t: (0.06 + 0.10 * t, 0.06 + 0.50 * t, 0.06 + 0.20 * math.sin(t * 2.4))), sail(15, lambda t: (0.08 + 0.16 * t, 0.05 + 0.50 * t, 0.02 - 0.20 * math.sin(math.pi * min(1, t * 0.92 + 0.06)) + 0.06 * t)), W, thick=0.011)
        # ---- legs
        m.part = 'Thigh' + s
        leg = Skin([(0.06, -0.02, 0, 0.03, 0.04), (0.035, -0.012, 0, 0.082, 0.088), (-0.03, 0, 0, 0.098, 0.102), (-0.13, 0.004, -0.004, 0.096, 0.104), (-0.26, 0.002, -0.004, 0.08, 0.087), (-0.38, 0, 0, 0.062, 0.067), (-0.47, 0, 0, 0.056, 0.06), (-0.505, 0, 0, 0.03, 0.03)], ((-0.33, -120, 0.01, 0.06, 32), (-0.2, 85, 0.010, 0.1, 40)))
        m.skin(leg, U, seg=34, rows=24)
        m.patch(leg, lambda v: (-128 + 14 * (1 - v), 42 - 26 * (1 - v)), lambda u: (-0.315 - 0.05 * math.sin(math.pi * u), -0.075 + 0.05 * u), 0.013, P, nu=26, nv=18, crown=0.01)
        m.ink(leg, [(-0.08, 60), (-0.2, 72), (-0.33, 76)], 0.0034, UNDER, 0.001)
        m.part = 'Shin' + s
        shin = Skin([(0.04, 0, 0, 0.02, 0.02), (0.025, 0, 0, 0.048, 0.05), (0.0, 0, 0, 0.058, 0.06), (-0.06, 0, 0.006, 0.058, 0.064), (-0.14, 0, 0.012, 0.062, 0.072), (-0.25, 0, 0.008, 0.049, 0.057), (-0.37, 0, 0, 0.037, 0.042), (-0.46, 0, 0, 0.036, 0.04)], ((-0.13, 90, 0.012, 0.07, 40),))
        m.skin(shin, U, seg=30, rows=22)
        greave = Skin([(-0.43, 0, 0, 0.046, 0.052), (-0.415, 0, 0, 0.055, 0.061), (-0.36, 0, 0.0, 0.052, 0.058), (-0.24, 0, 0.01, 0.066, 0.075), (-0.13, 0, 0.012, 0.08, 0.09), (-0.085, 0, 0.008, 0.079, 0.087), (-0.075, 0, 0.008, 0.07, 0.078)], ((-0.15, 90, 0.010, 0.07, 40),))
        m.skin(greave, P, seg=38, rows=24)
        m.ring((0, 0.008, -0.08), 0.0775, 0.0085, None, W, seg=40, sides=8)
        m.ring((0, 0, -0.418), 0.0535, 0.0085, None, W, seg=36, sides=8)
        m.ink(greave, [(-0.1, -90), (-0.23, -90), (-0.39, -90)], 0.0034, PLATE, 0.001)
        m.dome(0.056, 0.044, W, None, at((0, -0.044, -0.004), (84, 0, 0)), thick=0.009, wide=1.3)
        m.fin(sail(13, lambda t: (0.03, 0.078 - 0.03 * t, -0.11 - 0.26 * t)), sail(13, lambda t: (0.045, 0.085 + 0.13 * math.sin(math.pi * min(1, 0.10 + t * 0.86)) ** 1.1, -0.03 - 0.34 * t)), W, thick=0.01)
        m.part = 'Foot' + s
        m.blob([((0, 0.012, 0.02), (0, 0.022, -0.045), 0.042, 0.045), ((0, 0.005, -0.03), (0, -0.13, -0.062), 0.042, 0.022), ((0, 0.024, -0.05), 0.036)], None, P, voxel=0.0085, smooth=12)
        m.slab([(-0.022, -0.166), (0, -0.182), (0.022, -0.166), (0.045, -0.08), (0.04, 0.03), (0.03, 0.062), (-0.03, 0.062), (-0.04, 0.03), (-0.045, -0.08)], 0.018, None, W, m=at((0, 0, -0.094)), bevel=0.005)
    m.both(side)
    m.part = 'Orbit-4'  # the deep: pearls that drift round it
    rnd = np.random.RandomState(3)
    for i in range(10):
        a, r, z = i * 2.399, 0.74 + 0.16 * rnd.rand(), rnd.uniform(-0.5, 0.4)
        m.ball((r * math.cos(a), r * math.sin(a), z), 0.022 + 0.02 * (i % 3), None, LAMP, seg=18)
    m.hollow(was_tarn.REST, strong=0.45, reach=0.35)
    return m
