"""Everything the shop sells, in the order of Sim/Goods.cs, and how a bay full of it looks.

    python3 goods.py                  -> Goods.fbx (one of each), Bays.fbx (a bay of each), Icons.png
    python3 goods.py see Milk Cola    a picture of these, in work/goods.png

A product stands on the origin and looks along -y. They're somewhat bigger than life: they have to be recognised in passing.
"""
from base import *

GOODS, FIXTURE = [], ['Stand'] * 4 + ['Fridge'] * 8 + ['Chest'] * 4 + ['Shelf'] * 32
rand = np.random.default_rng(11)


def good(name, size=None, **how):
    """size: how much room one takes on a shelf (across, deep, high). how: see bay()."""
    def deco(fn): GOODS.append((name, fn, size, how)); return fn
    return deco


COARSE = False  # on the shelves, where there are hundreds of them, round things get fewer corners


# ---------------------------------------------------------------- shapes with a label

class Thing(Model):
    def __init__(self, name):
        super().__init__(name)
        self.label = PRINTED.index(name) if name in PRINTED else None

    def uv(self, u, v):
        x, y, s = cell(self.label); return x + s * (0.012 + 0.976 * u), y + s * (0.012 + 0.976 * v)

    def flat(self, fn, c, *a, **k):
        """A kit shape in one colour, as part of the Goods mesh: flat('ball', '#ff0000', centre, radius)."""
        shiny, keep = k.pop('shiny', PLASTIC), self.add
        if fn == 'ball' and (COARSE or k.get('seg', 9) < 7):
            bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1 if k.get('seg', 9) < 11 else 2, radius=1)
            r = a[1] if isinstance(a[1], tuple) else (a[1],) * 3; return plain(self, bm, c, shiny, at(a[0], (0, 0, 0), r), 80)
        if COARSE:
            for q, least in (('seg', 5), ('sides', 4)):
                if q in k: k[q] = max(least, int(k[q] * 0.6))
        self.add = lambda bm, mat, col, m=None, smooth=40, **kk: (setattr(self, 'add', keep), plain(self, bm, c, shiny, m, smooth))[-1]
        getattr(kit.Model, fn)(self, *a, 'Goods', c, **k)
        self.add = keep

    def carton(self, w, d, h, c, shiny=CARD, side=None, z=0.0, top=None, round_=True):
        """A box with the label in front and behind, and its colour round the sides. side: the label there as well."""
        bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); x, y = w / 2, d / 2
        def quad(p, on):
            f = bm.faces.new([bm.verts.new(q) for q in p])
            for l, (u, v) in zip(f.loops, ((0, 0), (1, 0), (1, 1), (0, 1))): l[lay].uv = self.uv(u, v) if on else WHITE
        quad([(-x, -y, z), (x, -y, z), (x, -y, z + h), (-x, -y, z + h)], True); quad([(x, y, z), (-x, y, z), (-x, y, z + h), (x, y, z + h)], True)
        self.add(bm, 'Goods', '#ffffff', None, 1, uv='own', alpha=shiny)
        bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv')
        quad([(x, -y, z), (x, y, z), (x, y, z + h), (x, -y, z + h)], side); quad([(-x, y, z), (-x, -y, z), (-x, -y, z + h), (-x, y, z + h)], side)
        self.add(bm, 'Goods', '#ffffff' if side else c, None, 1, uv='own', alpha=shiny)
        bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv')
        quad([(-x, -y, z + h), (x, -y, z + h), (x, y, z + h), (-x, y, z + h)], False); quad([(-x, y, z), (x, y, z), (x, -y, z), (-x, -y, z)], False)
        self.add(bm, 'Goods', top or c, None, 1, uv='own', alpha=shiny)

    def round(self, profile, c, seg=14, band=None, shiny=PLASTIC, wrap=2, oval=1.0, part=None):
        """Turned on a lathe. band: (from, to) height that has the label round it, once in front and once behind; the rest is c, or c(height)."""
        if COARSE: seg = max(8, seg * 2 // 3 // 2 * 2)
        bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); rings = []
        turn_ = -math.pi / 2 - math.pi / wrap  # the label's middle in front
        for r, z in profile: rings.append([bm.verts.new((math.cos(turn_ + j * 2 * math.pi / seg) * r, math.sin(turn_ + j * 2 * math.pi / seg) * r * oval, z)) for j in range(seg)])
        tints = []
        for i in range(len(profile) - 1):
            z0, z1 = profile[i][1], profile[i + 1][1]; on = band and band[0] - 1e-6 <= min(z0, z1) and max(z0, z1) <= band[1] + 1e-6 and abs(z1 - z0) > 1e-4
            for j in range(seg):
                f = bm.faces.new((rings[i][j], rings[i][(j + 1) % seg], rings[i + 1][(j + 1) % seg], rings[i + 1][j]))
                u0, u1 = (j * wrap / seg) % 1, (j * wrap / seg) % 1 + wrap / seg
                for l, (u, v) in zip(f.loops, ((u0, z0), (u1, z0), (u1, z1), (u0, z1))): l[lay].uv = self.uv(min(u, 1), (v - band[0]) / (band[1] - band[0])) if on else WHITE
                cc = '#ffffff' if on else c(0.5 * (z0 + z1)) if callable(c) else c
                tints.append(cc if isinstance(cc, tuple) else (cc, shiny))
        for ring, flip, z in ((rings[0], True, profile[0][1]), (rings[-1], False, profile[-1][1])):
            f = bm.faces.new(ring[::-1] if flip else ring)
            for l in f.loops: l[lay].uv = WHITE
            cc = c(z) if callable(c) else c; tints.append(cc if isinstance(cc, tuple) else (cc, shiny))
        self.add(bm, 'Goods', '#ffffff', None, 35, uv='own', tints=tints, alpha=shiny)

    def bag(self, w, d, h, c, shiny=PLASTIC, seam=0.022, n=(6, 7)):
        """A pillow with the label on both sides and a seam along the top and the bottom."""
        if COARSE: n = (4, 4)
        for face in (-1, 1):
            bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); nx, nz = n
            g = [[bm.verts.new(((i / nx - 0.5) * w * (1 - 0.05 * math.sin(math.pi * j / nz)) * -face, face * d / 2 * (max(0, math.sin(math.pi * j / nz)) ** 0.55) * (max(0, math.sin(math.pi * (0.06 + 0.88 * i / nx))) ** 0.5), seam + (h - 2 * seam) * j / nz)) for i in range(nx + 1)] for j in range(nz + 1)]
            for j in range(nz):
                for i in range(nx):
                    f = bm.faces.new((g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i]))
                    for l, (a, b) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[lay].uv = self.uv(a / nx, b / nz)
            self.add(bm, 'Goods', '#ffffff', None, 80, uv='own', alpha=shiny)
        for z in (seam / 2, h - seam / 2): self.flat('box', c, (0, 0, z), (w, 0.012, seam), shiny=shiny)


def can(m, r, h, c='#c9ced6', seg=14):
    e = h * 0.035
    m.round([(r * 0.94, 0), (r, e), (r, h - e), (r * 0.94, h), (r * 0.88, h - e * 0.6)], c, seg, (e, h - e), TIN)


def bottle(m, r, h, body, cap, band, neck=0.32, shiny=SHINY, seg=12, oval=1.0, capr=0.36, waist=1.0):
    b0, b1 = band[0] * h, band[1] * h
    m.round([(r * 0.92, 0), (r, h * 0.03), (r * waist, b0), (r * waist, b1), (r, h * 0.62), (r * neck, h * 0.86), (r * neck, h * 0.9)], body, seg, (b0, b1), shiny, oval=oval)
    m.round([(r * capr, h * 0.9), (r * capr, h)], cap, 10, None, PLASTIC)


# ---------------------------------------------------------------- the departments

@good('Bananas', how='heap', each=0.24)
def _(m):
    for i in range(5):
        a = (i - 2) * 0.36
        pts = [Vector((math.sin(a) * (0.02 + 0.075 * math.sin(t * math.pi) + 0.012 * t), 0.09 - 0.20 * t, 0.055 + 0.075 * math.sin(math.pi * (0.12 + 0.76 * t)) - 0.03 + 0.02 * math.cos(a))) for t in (0, 0.2, 0.45, 0.7, 0.92, 1.0)]
        m.flat('tube', '#ffd52e' if i % 2 else '#f7c81e', pts, [0.009, 0.019, 0.024, 0.022, 0.011, 0.006], seg=8, shiny=PLASTIC, smooth=80)
    m.flat('box', '#6d5a1c', (0, 0.10, 0.052), (0.05, 0.035, 0.024), shiny=MATT)


@good('Apples', how='heap', each=0.135)
def _(m):
    m.flat('lathe', '#d6261f', [(0, 0.012), (0.034, 0.0), (0.060, 0.03), (0.068, 0.068), (0.056, 0.104), (0.026, 0.116), (0, 0.102)], seg=12, shiny=SHINY)
    m.flat('tube', '#5a3a1a', [(0, 0, 0.10), (0.006, 0, 0.128), (0.014, 0, 0.142)], 0.0045, seg=4, shiny=MATT)
    m.flat('ball', '#4c9a2f', (0.03, 0, 0.136), (0.024, 0.012, 0.004), seg=6, shiny=CARD)


@good('Pineapple', how='heap', each=0.25, up=True)
def _(m):
    def scales(z): return '#e09a22' if int(z * 90) % 2 else '#b8701a'
    m.round([(0.045, 0), (0.078, 0.03), (0.092, 0.075), (0.094, 0.12), (0.084, 0.17), (0.055, 0.205), (0.03, 0.212)], scales, 10, None, CARD)
    for i in range(13):
        a, k = i * 2.4, i / 13
        b = Vector((math.cos(a), math.sin(a), 0)); out = 0.085 * (1 - k) + 0.02
        m.flat('tube', '#3f8f35' if i % 2 else '#2f7a3a', [b * 0.012 + Vector((0, 0, 0.205)), b * out * 0.6 + Vector((0, 0, 0.25 + 0.05 * k)), b * out + Vector((0, 0, 0.27 + 0.10 * k))], [0.014, 0.012, 0.001], seg=3, shiny=CARD, flat=0.5)


@good('Watermelon', how='heap', each=0.34, up=True)
def _(m):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=8, radius=1, matrix=at((0, 0, 0.125), (90, 0, 0), (0.125, 0.125, 0.165)))
    lay = bm.loops.layers.uv.new('uv'); tints = []
    for f in bm.faces:
        c = f.calc_center_median(); tints.append(('#1f6b2c' if int((math.atan2(c.z - 0.125, c.x) / math.pi + 1) * 8 + 0.5) % 2 else '#7fc24a', SHINY))
        for l in f.loops: l[lay].uv = WHITE
    m.add(bm, 'Goods', '#ffffff', None, 80, uv='own', tints=tints)


@good('Cola', (0.13, 0.13, 0.33))
def _(m): bottle(m, 0.058, 0.32, '#3b160f', '#d2262c', (0.24, 0.56), 0.3)
@good('Orange juice', (0.15, 0.12, 0.31))
def _(m): m.carton(0.135, 0.10, 0.23, '#ff9a1f'); gable(m, 0.135, 0.10, 0.23, '#ff9a1f', '#2f8f3c')
@good('Water', (0.13, 0.13, 0.34))
def _(m): bottle(m, 0.056, 0.33, '#a9dcf2', '#1c6fa3', (0.3, 0.56), 0.34)
@good('Lemonade', (0.13, 0.13, 0.30))
def _(m): bottle(m, 0.060, 0.28, '#f7e88a', '#2f8f3c', (0.2, 0.56), 0.42)


def gable(m, w, d, z, c, cap, up=0.055):
    x, y = w / 2, d / 2
    bm = bmesh.new(); v = [bm.verts.new(p) for p in ((-x, -y, z), (x, -y, z), (x, y, z), (-x, y, z), (-x, 0, z + up), (x, 0, z + up))]
    for f in ((0, 1, 5, 4), (2, 3, 4, 5), (3, 0, 4), (1, 2, 5)): bm.faces.new([v[i] for i in f])
    plain(m, bm, c, CARD, None, 1)
    m.flat('box', c, (0, 0, z + up + 0.01), (w, 0.008, 0.024), shiny=CARD)
    m.flat('cyl', cap, (0, -y * 0.55, z + up * 0.5 + 0.008), 0.019, 0.02, seg=10, rot=(48, 0, 0))


@good('Milk', (0.15, 0.13, 0.31))
def _(m): m.carton(0.13, 0.11, 0.23, '#ffffff'); gable(m, 0.13, 0.11, 0.23, '#2f7fd8', '#d2262c')


@good('Cheese', (0.26, 0.2, 0.13))
def _(m):
    out = [(-0.115, -0.075), (0.115, -0.075), (0.115, 0.03), (-0.115, 0.095)]
    m.carton(0.23, 0.001, 0.11, '#ffc832', PLASTIC); m.place = move(0, -0.0755, 0)
    m.place = Matrix.Identity(4)
    m.flat('slab', '#ffc832', [(-0.115, 0.002), (0.115, 0.002), (0.115, 0.10), (-0.115, 0.17)], 0.11, bevel=0.006)
    for x, z, r in ((-0.05, 0.115, 0.018), (0.04, 0.115, 0.013), (0.075, 0.115, 0.01), (-0.01, 0.115, 0.009)): m.flat('ball', '#e09c18', (x, 0.055, z - 0.004), (r, r, 0.004), seg=8)


@good('Yoghurt', (0.15, 0.15, 0.17))
def _(m): m.round([(0.050, 0), (0.064, 0.13)], '#fbeef4', 14, (0, 0.13), PLASTIC); m.round([(0.071, 0.13), (0.071, 0.14)], '#e0508c', 14, None, TIN)


@good('Eggs', (0.3, 0.16, 0.12))
def _(m):
    m.carton(0.27, 0.13, 0.085, '#8f9aa6', MATT)
    for i in range(3):
        for k in range(2): m.flat('ball', '#e9c49a' if (i + k) % 2 else '#f2e2cf', (-0.085 + 0.085 * i, -0.032 + 0.064 * k, 0.09), (0.028, 0.028, 0.034), seg=8, shiny=CARD)


@good('Ice cream', (0.19, 0.19, 0.17), how='chest')
def _(m): m.round([(0.070, 0), (0.086, 0.12)], '#ff9cc0', 14, (0, 0.12), CARD); m.round([(0.093, 0.12), (0.093, 0.143), (0.086, 0.148)], '#ffffff', 14, None, PLASTIC)
@good('Pizza', (0.33, 0.32, 0.05), how='chest', flat=True)
def _(m): m.carton(0.30, 0.045, 0.30, '#1f7a4a')
@good('Fish fingers', (0.28, 0.2, 0.075), how='chest', flat=True)
def _(m): m.carton(0.25, 0.07, 0.19, '#1d63b8')
@good('Peas', (0.26, 0.24, 0.08), how='chest', flat=True)
def _(m): m.bag(0.23, 0.09, 0.27, '#2f9e44')


@good('Cereal', (0.24, 0.1, 0.34))
def _(m): m.carton(0.215, 0.08, 0.32, '#6a2ba6')
@good('Coffee', (0.14, 0.12, 0.23))
def _(m): m.bag(0.13, 0.11, 0.22, '#4a2a18', PLASTIC, 0.03, (5, 5)); m.flat('box', '#d9b98a', (0, 0, 0.215), (0.11, 0.02, 0.022), shiny=CARD)
@good('Jam', (0.14, 0.14, 0.17))
def _(m): m.round([(0.052, 0), (0.060, 0.008), (0.060, 0.105), (0.050, 0.122)], '#8e0f22', 14, (0.008, 0.105), SHINY); m.round([(0.055, 0.122), (0.055, 0.15)], '#d62840', 14, None, PLASTIC)
@good('Pancake mix', (0.2, 0.09, 0.29))
def _(m): m.carton(0.18, 0.075, 0.27, '#f2b62a')

@good('Crisps', (0.24, 0.11, 0.32))
def _(m): m.bag(0.215, 0.11, 0.30, '#e33a2c')
@good('Popcorn', (0.18, 0.18, 0.26))
def _(m):
    m.round([(0.060, 0), (0.084, 0.19)], '#ffffff', 14, (0, 0.19), CARD)
    for i in range(16):
        a, r = i * 2.4, 0.072 * math.sqrt((i + 0.5) / 16); m.flat('ball', '#fff1b8' if i % 3 else '#ffdf7a', (math.cos(a) * r, math.sin(a) * r, 0.20 + 0.022 * (1 - r / 0.075) + 0.006 * (i % 3)), 0.024, seg=5, shiny=MATT)
@good('Cookies', (0.26, 0.09, 0.2))
def _(m): m.carton(0.235, 0.075, 0.18, '#1f57a0')
@good('Gummy bears', (0.2, 0.09, 0.26))
def _(m): m.bag(0.18, 0.08, 0.24, '#19b3a6')

@good('Tomato soup', (0.14, 0.14, 0.18))
def _(m): can(m, 0.062, 0.17)
@good('Beans', (0.14, 0.14, 0.18))
def _(m): can(m, 0.062, 0.17)
@good('Tuna', (0.17, 0.17, 0.08))
def _(m): can(m, 0.076, 0.072)
@good('Sweetcorn', (0.14, 0.14, 0.155))
def _(m): can(m, 0.062, 0.145)

@good('Spaghetti', (0.15, 0.09, 0.34))
def _(m): m.carton(0.13, 0.065, 0.32, '#1b5fae')
@good('Ketchup', (0.14, 0.11, 0.3))
def _(m): m.round([(0.050, 0), (0.060, 0.02), (0.060, 0.17), (0.038, 0.225), (0.026, 0.235)], '#d21f14', 12, (0.02, 0.17), SHINY, oval=0.72); m.round([(0.030, 0.235), (0.016, 0.285)], '#ffffff', 10)
@good('Hot sauce', (0.12, 0.12, 0.27))
def _(m): bottle(m, 0.050, 0.26, '#c8301a', '#2f8f3c', (0.12, 0.52), 0.3)
@good('Rice', (0.2, 0.12, 0.27))
def _(m): m.bag(0.18, 0.12, 0.26, '#f7f3e6', CARD)

@good('Bread', (0.3, 0.17, 0.17))
def _(m):
    m.flat('box', '#c98a4a', (0, 0, 0.055), (0.27, 0.135, 0.11), bevel=0.03, shiny=CARD)
    for s in (-1, 1): m.flat('cyl', '#b8742f', (0, s * 0.034, 0.105), 0.042, 0.262, seg=10, rot=(0, 90, 0), shiny=CARD)
    m.place = move(0, 0, 0.008); m.carton(0.13, 0.142, 0.085, '#e07a2c', PLASTIC); m.place = Matrix.Identity(4)
    m.flat('box', '#f4d79c', (0, 0, 0.128), (0.13, 0.115, 0.044), bevel=0.016, shiny=PLASTIC)


@good('Donuts', (0.3, 0.22, 0.2), lean=38)
def _(m):
    m.flat('box', '#ff9cc0', (0, 0.0, 0.02), (0.27, 0.2, 0.04), shiny=CARD); m.flat('box', '#ffffff', (0, 0.0, 0.0405), (0.255, 0.185, 0.002), shiny=CARD)
    for i, c in enumerate(('#ff7fb0', '#6b3a22', '#ffffff', '#7fd6e8', '#ffd23c', '#ff7fb0')):
        x, y = -0.085 + 0.085 * (i % 3), -0.045 + 0.09 * (i // 3)
        m.flat('ring', '#d99848', (x, y, 0.056), 0.025, 0.0155, seg=10, sides=5, shiny=CARD); m.flat('ring', c, (x, y, 0.0625), 0.025, 0.0135, seg=10, sides=5, shiny=SHINY)


@good('Croissants', (0.26, 0.2, 0.14))
def _(m):
    for k, (y, z, t) in enumerate(((-0.045, 0.0, 0), (0.05, 0.0, 180), (0.0, 0.06, 20))):
        m.place = at((0, y, z), (0, 0, t))
        pts = [Vector((0.105 * math.sin(a), 0.055 * (1 - math.cos(a)) - 0.02, 0.034)) for a in np.radians(np.linspace(-78, 78, 9))]
        for i in range(8): m.flat('cyl', '#d98f3a' if i % 2 else '#c0752a', tuple((pts[i] + pts[i + 1]) / 2), 0.017 + 0.022 * math.sin(math.pi * (i + 0.5) / 8), (pts[i + 1] - pts[i]).length * 1.25, seg=9, smooth=80, rot=(0, 90, math.degrees(math.atan2(pts[i + 1].y - pts[i].y, pts[i + 1].x - pts[i].x))), shiny=CARD)
    m.place = Matrix.Identity(4)


@good('Birthday cake', (0.38, 0.36, 0.33))
def _(m): m.merge(fetch_painted('Space Game/Birthday cake', 350 if COARSE else 1100, shiny=CARD), scale(0.85))

@good('Toilet paper', (0.3, 0.16, 0.31))
def _(m):
    for x in (-0.068, 0.068):
        for z in (0, 0.13): m.flat('cyl', '#ffffff', (x, 0, z + 0.065), 0.066, 0.128, seg=12, shiny=MATT); m.flat('cyl', '#b99a72', (x, 0, z + 0.13), 0.021, 0.0015, seg=8, shiny=MATT)
    m.carton(0.262, 0.136, 0.15, '#d5e8f7', PLASTIC, z=0.055)
@good('Detergent', (0.25, 0.13, 0.33))
def _(m):
    m.carton(0.20, 0.10, 0.24, '#ff7a1a', PLASTIC); m.flat('box', '#ff7a1a', (0, 0, 0.25), (0.17, 0.085, 0.03), bevel=0.012); m.flat('cyl', '#1d63b8', (-0.045, 0, 0.285), 0.032, 0.05, seg=12)
    m.flat('tube', '#ff7a1a', [(0.075, 0, 0.245), (0.075, 0, 0.30), (0.0, 0, 0.30), (0.0, 0, 0.26)], 0.013, seg=6)
@good('Washing-up liquid', (0.13, 0.1, 0.31))
def _(m): m.round([(0.050, 0), (0.056, 0.012), (0.056, 0.15), (0.047, 0.19), (0.020, 0.235)], '#5fd48c', 12, (0.012, 0.15), SHINY, oval=0.68); m.round([(0.022, 0.235), (0.022, 0.26), (0.009, 0.265), (0.009, 0.295)], '#1f8a54', 10)
@good('Light bulbs', (0.16, 0.1, 0.2))
def _(m): m.carton(0.14, 0.08, 0.18, '#2b2f55')

@good('Teddy bear', (0.42, 0.36, 0.35))
def _(m): m.merge(fetch_painted('Space Game/Teddy bear', 380 if COARSE else 1400, how=lambda c: '#d2262c' if sum(rgb(c)) < 0.35 else c, shiny=MATT), scale(0.62))


@good('Rubber duck', (0.22, 0.24, 0.24))
def _(m):
    m.flat('ball', '#ffd21f', (0, 0.01, 0.07), (0.082, 0.105, 0.07), seg=12, shiny=SHINY); m.flat('ball', '#ffd21f', (0, -0.05, 0.165), 0.058, seg=12, shiny=SHINY)
    m.flat('ball', '#ff8a1f', (0, -0.115, 0.158), (0.03, 0.028, 0.011), seg=8, shiny=SHINY); m.flat('tube', '#ffd21f', [(0, 0.09, 0.085), (0, 0.13, 0.125)], [0.04, 0.006], seg=6, shiny=SHINY)
    for s in (-1, 1): m.flat('ball', INK, (s * 0.032, -0.096, 0.18), 0.0095, seg=6, shiny=SHINY); m.flat('ball', '#f5c010', (s * 0.076, 0.025, 0.08), (0.016, 0.055, 0.034), seg=8, shiny=SHINY)


@good('Football', (0.25, 0.25, 0.24))
def _(m):
    poles, bm = _ico(), bmesh.new()  # a black patch round each of its twelve corners
    bmesh.ops.create_icosphere(bm, subdivisions=2 if COARSE else 3, radius=0.11, matrix=move(0, 0, 0.11))
    lay = bm.loops.layers.uv.new('uv'); tints = []
    for f in bm.faces:
        d = (f.calc_center_median() - Vector((0, 0, 0.11))).normalized(); tints.append((INK if max(d.dot(p) for p in poles) > 0.945 else '#ffffff', SHINY))
        for l in f.loops: l[lay].uv = WHITE
    m.add(bm, 'Goods', '#ffffff', None, 80, uv='own', tints=tints)


def _ico():
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=1); p = [v.co.normalized() for v in bm.verts]; bm.free(); return p


ROBOT = {'Trim': '#c9d2dc', 'Console': '#d2452c', 'Fabric': '#5a6472', 'Paper': '#f6f1e2', 'Brass': '#ffc93c', 'Red': '#d2262c', 'Neon Pink': '#ff5fa2', 'Lamp Glow': '#ffe23a', 'Tether Glow': '#4dd9ff', 'Accent': '#2a6fc2'}
@good('Robot', (0.34, 0.2, 0.35))
def _(m): m.merge(fetch_painted('Space Game/Toy robot', 420 if COARSE else 1600, names=ROBOT, shiny=PLASTIC), at((0, 0, 0), (0, 0, 0), 1.0))

@good('Dog food', (0.27, 0.15, 0.35))
def _(m): m.bag(0.24, 0.15, 0.335, '#c9402e', CARD, 0.03)
@good('Cat food', (0.21, 0.1, 0.27))
def _(m): m.carton(0.185, 0.085, 0.25, '#65399f')


@good('Goldfish', (0.24, 0.24, 0.23))
def _(m):
    # No glass: the water, a ring round the top, and the fish that shows on it.
    m.round([(0.050, 0), (0.090, 0.03), (0.103, 0.085), (0.092, 0.135)], lambda z: ('#e8d9a0', SHINY) if z < 0.02 else ('#9fdcf0', SHINY), 14, None, SHINY)
    m.flat('ring', '#f2fbff', (0, 0, 0.165), 0.068, 0.0065, seg=14, sides=5, shiny=SHINY); m.round([(0.092, 0.136), (0.070, 0.162)], '#dff4fb', 14, None, SHINY)
    for t in (0, 180):
        m.place = at((0, 0, 0.09), (0, 0, t))
        m.flat('ball', '#ff7a1a', (0.01, -0.092, 0), (0.046, 0.016, 0.026), seg=10, shiny=SHINY); m.flat('slab', '#ff9a2e', [(-0.03, 0), (-0.075, 0.032), (-0.062, 0), (-0.075, -0.032)][::-1], 0.012, m=at((0, -0.088, 0), (90, 0, 0))); m.flat('ball', INK, (0.035, -0.103, 0.006), 0.005, seg=5)
    m.place = Matrix.Identity(4)


@good('Dog bone', (0.3, 0.12, 0.1))
def _(m):
    m.flat('cyl', '#f3e6c8', (0, 0, 0.045), 0.026, 0.19, seg=8, rot=(0, 90, 0), shiny=CARD)
    for s in (-1, 1):
        for k in (-1, 1): m.flat('ball', '#f3e6c8', (s * 0.105, k * 0.028, 0.045), 0.040, seg=8, shiny=CARD)
    m.flat('cyl', '#d2262c', (0, 0, 0.045), 0.030, 0.03, seg=10, rot=(0, 90, 0))


NAMES = [g[0] for g in GOODS]


def make(i, coarse=False):
    global COARSE
    COARSE = coarse
    name, fn, size, how = GOODS[i]
    m = Thing(name); fn(m)
    return m


def bounds(m):
    v = np.array([p for b in m.bins.values() for p in b['v']]); return v.min(0), v.max(0)


# ---------------------------------------------------------------- a bay of them

LEVELS, CLEAR = (0.17, 0.56, 0.95, 1.34), 0.36        # the shelves, and how much room there is over each: shop.py has the same
COLD = (0.30, 0.68, 1.06, 1.44)                       # in the fridges
CHEST = 0.50                                          # the floor of the freezers
SLOPE = 19.5                                          # how steep the crates of the fruit stands are


def darken(m, how):
    """Less light further in and higher up under the next shelf: how(point) from 0 to 1."""
    for b in m.bins.values():
        i = 0
        k = [how(v) for v in b['v']]
        for f in b['f']:
            for v in f: c = b['c'][i]; b['c'][i] = (c[0] * k[v], c[1] * k[v], c[2] * k[v], c[3]); i += 1


def strip(m, gone):
    """Takes out the faces whose normal says that nobody can see them: the backs of what stands on a shelf."""
    for b in m.bins.values():
        v, i, f2, uv, c, s_ = [Vector(p) for p in b['v']], 0, [], [], [], []
        for f, s in zip(b['f'], b['s']):
            n = sum(((v[f[k]] - v[f[0]]).cross(v[f[k + 1]] - v[f[0]]) for k in range(1, len(f) - 1)), Vector())
            if not gone(n.normalized()): f2.append(f); uv += b['uv'][i:i + len(f)]; c += b['c'][i:i + len(f)]; s_.append(s)
            i += len(f)
        b['f'], b['uv'], b['c'], b['s'] = f2, uv, c, s_
        used = {q: k for k, q in enumerate(sorted({q for f in f2 for q in f}))}
        b['v'] = [b['v'][q] for q in used]; b['f'] = [[used[q] for q in f] for f in f2]; b['e'] = {(used[p], used[q]) for p, q in b['e'] if p in used and q in used}


def row(out, one, size, z, front, wide, deep, clear, name, lean=0.0):
    """One shelf of it: as many as fit side by side and on top of each other, two deep where somebody has taken one from the front."""
    w, d, h = size
    n, up = max(1, int(wide / w)), max(1, min(3, int(clear / h)))
    if name in ('Teddy bear', 'Robot', 'Birthday cake', 'Goldfish', 'Popcorn', 'Rubber duck', 'Football', 'Croissants', 'Donuts', 'Eggs'): up = 1 if h > 0.13 or name in ('Eggs', 'Donuts') else up
    pitch = wide / n
    for i in range(n):
        x = -wide / 2 + pitch * (i + 0.5)
        gone = rand.random() < 0.10
        high = up - (1 if up > 1 and rand.random() < 0.16 else 0)
        for k in range(high):
            y = front + d / 2 + 0.012 + (d if gone and d * 2 < deep else 0) + rand.uniform(0, 0.012)
            out.merge(one, at((x + rand.uniform(-1, 1) * min(0.006, (pitch - w) / 2 + 0.004), y, z + k * h + 0.002), (lean, 0, rand.uniform(-4, 4) if w < 0.3 else rand.uniform(-2, 2))))


def bay(i):
    """2.4 m of shelf, its front in the middle of the origin."""
    name, _, size, how = GOODS[i]
    one, fixture = make(i, True), FIXTURE[i]
    out = Model(name)
    if fixture == 'Shelf':
        top = Model(name)   # whoever looks over the row sees the backs of what's on top
        for z in LEVELS: row(top if z == LEVELS[-1] else out, one, size, z, 0.03, BAY - 0.10, 0.42, CLEAR, name, how.get('lean', 0))
        strip(out, lambda n: n.y > 0.35 or n.z < -0.6); strip(top, lambda n: n.z < -0.6)
        out.merge(top, Matrix.Identity(4))
        darken(out, lambda p: ramp(0.55, 0.0, p[1]) ** 0.8 * 0.72 + 0.28 - 0.22 * ramp(CLEAR * 0.55, CLEAR, (p[2] - LEVELS[0]) % 0.39) * ramp(0, 0.2, p[1]))
    elif fixture == 'Fridge':
        for z in COLD: row(out, one, size, z, 0.12, BAY - 0.14, 0.5, CLEAR, name)
        strip(out, lambda n: n.y > 0.35 or n.z < -0.6)
        darken(out, lambda p: 1.0 - 0.45 * ramp(0.15, 0.75, p[1]))
    elif fixture == 'Chest':
        w, d, h = size
        flat = how.get('flat')
        n, rows = int((BAY - 0.2) / w), int(0.84 / d)
        for a in range(n):
            for b in range(rows):
                for k in range(max(1, int((0.30 - (0.04 if b == 0 else 0) - rand.random() * 0.09) / h))):
                    x, y, z = (a + 0.5 - n / 2) * (BAY - 0.2) / n, 0.13 + (b + 0.5) * 0.84 / rows, CHEST + 0.005 + k * h
                    # What lies flat has its label up, the right way round for whoever stands in front of it.
                    out.merge(one, at((x, y - d / 2 + 0.02, z + h / 2) if flat else (x, y, z), (-90, 0, 0) if flat else (0, 0, rand.uniform(-20, 20))) @ (turn(0, 0, 0) if not flat else Matrix.Identity(4)))
        darken(out, lambda p: 0.5 + 0.5 * ramp(CHEST, CHEST + 0.26, p[2]))
    else:
        # Six crates, as on the stand from Model-Storage: see shop.stand_().
        each, lift = how['each'], how.get('up')
        for cx in (-0.68, 0, 0.68):
            for cy in range(2):
                nx, ny = max(1, int(0.56 / each)), max(1, int(0.45 / each))
                layers = 1 if each > 0.2 else 2
                for k in range(layers):
                    for a in range(nx - k):
                        for b in range(ny - k):
                            x, y = cx + (a + 0.5 - (nx - k) / 2) * 0.56 / nx, (b + 0.5 - (ny - k) / 2) * 0.45 / ny
                            p = crate(cy) @ Vector((x, y, 0.01 + k * each * 0.72))
                            t = rand.uniform(0, 360) if not lift and name != 'Bananas' else rand.uniform(-18, 18)
                            out.merge(one, Matrix.Translation(p) @ turn(SLOPE if name != 'Pineapple' else 8, 0, 0) @ turn(0, 0, t))
        darken(out, lambda p: 0.55 + 0.45 * ramp(-0.02, 0.10, p[2] - 0.765 - (p[1] - 0.255) * math.tan(math.radians(SLOPE))))
        strip(out, lambda n: n.z < -0.5)
    return out


def crate(k):
    """Where the bottom of a crate is: the front ones (0) and the ones behind them (1)."""
    return at((0, 0.255 + 0.51 * k, 0.745 + 0.18 * k), (SLOPE, 0, 0))


# ---------------------------------------------------------------- out

def every(fn, name):
    kit.clear()
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    made, total = [], 0
    for i in range(len(GOODS)):
        m = fn(i); b = m.bins[('Body', 'Goods')]
        ob = kit.build(f'{i:02d}_Goods', b, 'Goods'); ob.parent = root; made.append(ob); total += m.faces()
        print(f'{GOODS[i][0]:18}{m.faces():6}', bounds(m)[0].round(2), bounds(m)[1].round(2), flush=True)
    kit.export(name, [root] + made)
    print(name, total, 'triangles', os.path.getsize(os.path.join(OUT, name + '.fbx')) >> 10, 'KB', flush=True)


def shown(objs, path, size, eye=(-0.55, -1, 0.42), samples=24, lens=85, clear=True):
    """A picture of something on nothing."""
    sc = bpy.context.scene
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    lo, hi = Vector(map(min, zip(*pts))), Vector(map(max, zip(*pts))); mid, r = (lo + hi) / 2, (hi - lo).length / 2
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); cam.data.lens = lens
    d = Vector(eye).normalized(); cam.location = mid + d * (r / math.sin(cam.data.angle / 2) * 0.93); cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler(); cam.data.clip_start = 0.01
    lamps = []
    for way, e, c, s in (((-0.6, -0.7, 1.2), 3.2, (1, 0.97, 0.92), 0.4), ((1.2, -0.3, 0.3), 1.2, (0.85, 0.92, 1), 0.6)):
        l = bpy.data.lights.new('l', 'SUN'); l.energy, l.color, l.angle = e, c, s; o = bpy.data.objects.new('l', l); o.rotation_euler = Vector(way).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o); lamps.append(o)
    w = sc.world or bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; bg = w.node_tree.nodes['Background'].inputs; bg[0].default_value, bg[1].default_value = (0.9, 0.95, 1, 1), 0.75
    sc.camera, sc.render.film_transparent = cam, clear
    sc.render.engine, sc.cycles.samples, sc.cycles.use_denoising = 'CYCLES', samples, True
    sc.render.resolution_x = sc.render.resolution_y = size; sc.render.resolution_percentage = 100
    sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format, sc.render.image_settings.color_mode = 'PNG', 'RGBA'
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)
    for o in lamps + [cam]: bpy.data.objects.remove(o)


ICON = 128
ROUND = {4, 6, 7, 10, 12, 18, 21, 24, 25, 26, 27, 29, 30, 38}  # their label only faces the front
def icons(first=0, last=48, step=1):
    """Eight across, six down, on nothing: for the list and the marks over the shelves."""
    kit.clear()
    for i in range(int(first), int(last), int(step)):
        m = make(i); ob = kit.build('one', m.bins[('Body', 'Goods')], 'Goods')
        shown([ob], os.path.join(WORK, f'icon{i:02d}.png'), ICON * 2, (-0.12 if i in ROUND else -0.55, -1, 0.42))
        bpy.data.objects.remove(ob)


def sheet():
    from PIL import Image
    im = Image.new('RGBA', (ICON * 8, ICON * 6))
    for i in range(len(GOODS)):
        one = Image.open(os.path.join(WORK, f'icon{i:02d}.png')).convert('RGBA'); box = one.getchannel('A').point(lambda v: 255 if v > 20 else 0).getbbox(); one = one.crop(box)
        k = (ICON - 10) / max(one.size); one = one.resize((max(1, round(one.width * k)), max(1, round(one.height * k))), Image.LANCZOS)
        im.alpha_composite(one, (i % 8 * ICON + (ICON - one.width) // 2, i // 8 * ICON + (ICON - one.height) // 2))
    im.save(os.path.join(OUT, 'Icons.png'), optimize=True); print('Icons.png')


def see(*names):
    kit.clear(); made = []
    for k, n in enumerate(names):
        i = NAMES.index(n); m = bay(i); ob = kit.build('b', m.bins[('Body', 'Goods')], 'Goods'); ob.location.x = k * 2.6; made.append(ob); print(n, m.faces(), 'triangles in a bay')
    bpy.context.view_layer.update(); shown(made, os.path.join(WORK, 'goods.png'), 900, (0.0, -1, 0.25), 16, 50, False)


if __name__ == '__main__':
    a = sys.argv[1:]
    if a and a[0] == 'see': see(*a[1:])
    elif a and a[0] == 'icons': icons(*a[1:])
    elif a and a[0] == 'sheet': sheet()
    elif a: every(dict(Goods=make, Bays=bay)[a[0]], a[0])
    else: every(make, 'Goods'); every(bay, 'Bays'); icons(); sheet()
