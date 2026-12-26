"""What people have dumped at the canyon. Most of it comes from the Model-Storage repository (see README.md); the rest is made
here. Every piece fills the box that the rules give it (Sim/Junk.cs): longest along the game's z, flattest along y, and (0, 0, 0)
in the middle."""
from bench import *

CSM = 'Custom Story Maker/'


def along(profile, wave=None, **k):
    """For lathe(): something round that lies along the game's z. profile: (radius, z)."""
    return dict(profile=profile, rot=(90, 0, 0), wave=wave, **k)


# ---------------------------------------------------------------- made here

def board(name, half, broken=0):
    """A builder's plank. broken: 1 if its +z end has snapped off."""
    hx, hy, hz = half
    p = Piece(name); p.part = name
    n, m = 26, 5
    verts, faces = [], []

    def end(t, y):  # splinters
        return hz - (0.02 + 0.20 * abs(rough((t * 3.1, y * 40, 2), 0.35, 5)) + 0.10 * chance(int(t * 9 + 40), int(y * 99))) if broken else hz - 0.004 * abs(t)
    for side in (1, -1):
        for i in range(n + 1):
            for j in range(m):
                t = j / (m - 1) * 2 - 1
                z = -hz + (end(t, side) + hz) * i / n
                worn_ = 0.007 * max(0, rough((t, side, z), 0.5, 2)) + (0.006 if abs(t) == 1 else 0)
                verts.append(G(t * (hx - (0.004 if i in (0, n) else 0)), side * (hy - worn_), z))
    w = (n + 1) * m
    for i in range(n):
        for j in range(m - 1):
            a, b = i * m + j, (i + 1) * m + j
            faces += [(a, a + 1, b + 1, b), (w + b, w + b + 1, w + a + 1, w + a)]
        for j, f in ((0, 1), (m - 1, 0)):
            a, b, c, d = i * m + j, (i + 1) * m + j, w + (i + 1) * m + j, w + i * m + j
            faces.append((a, b, c, d) if f else (d, c, b, a))
    for i, f in ((0, 0), (n, 1)):
        for j in range(m - 1):
            a, b, c, d = i * m + j, i * m + j + 1, w + i * m + j + 1, w + i * m + j
            faces.append((a, b, c, d) if f else (d, c, b, a))

    def paint(v):
        z = -v.y
        c = mix('#c79a5e', '#8f6b40', 0.45 + 0.5 * rough((v.x * 3, z * 0.4, v.z * 5), 0.4, 1))
        c = mix(c, '#5d4a36', 0.6 * max(0, rough((v.x, z, 3), 0.25, 8)))
        return mix(c, '#e8c891', 0.85) if broken and z > hz - 0.16 else c
    p.mesh(verts, faces, 'Wood', paint, smooth=30)
    # Orange ends, as on a building site, and nails.
    for s in (-1,) if broken else (-1, 1):
        for y in (1, -1):
            q = [G(-hx - .001, y * (hy + 0.0012), s * hz * 0.996), G(hx + .001, y * (hy + 0.0012), s * hz * 0.996), G(hx + .001, y * (hy + 0.0012), s * (hz - 0.16)), G(-hx - .001, y * (hy + 0.0012), s * (hz - 0.16))]
            p.quad(q if s * y < 0 else q[::-1], 'Paint', worn('#e0762c', 0.25, 0.1, 3))
        for x in (-0.09, 0.09):
            p.cyl(G(x, hy + 0.002, s * (hz - 0.24)), 0.008, 0.006, 'Metal', '#6c6f72', seg=7)
    return p


def ladder(name, half, rungs, broken=0):
    hx, hy, hz = half
    p = Piece(name); p.part = name
    wood = lambda v: mix(mix('#d7b77c', '#a88650', 0.5 + 0.5 * rough((v.x * 3, v.y * 0.5, v.z * 3), 0.4, 4)), '#6d5638', 0.5 * max(0, rough(v, 0.3, 9)))
    for s in (-1, 1):
        off = (0.16 if s > 0 else 0.03) if broken else 0
        p.box(G(s * (hx - 0.022), 0, -off / 2), (0.044, hz * 2 - off, hy * 2), 'Wood', wood, bevel=0.008, seg=1, cuts=2)
        if broken:  # splinters
            for k in range(3):
                l = 0.05 + 0.07 * chance(k, s + 2)
                p.cyl(G(s * (hx - 0.022) + (k - 1) * 0.013, (chance(k, 5) - 0.5) * 0.05, hz - off + l / 2), 0.010, l, 'Wood', '#ecd3a0', r2=0.002, seg=4, rot=(90, 0, 0))
        else:
            for e in (-1, 1):
                p.box(G(s * (hx - 0.022), 0, e * (hz - 0.05)), (0.05, 0.10, hy * 2 + 0.004), 'Rubber', '#2b2c2f', bevel=0.006, seg=1)
    for i in range(rungs):
        z = -hz + (i + 0.55) * (hz * 2 / rungs)
        if broken and i == rungs - 1:
            continue
        p.cyl(G(0, 0, z), 0.019, hx * 2 - 0.06, 'Wood', '#c9a76c', seg=8, rot=(0, 90, 0))
    return p


def log(half):
    r, _, hz = half
    p = Piece('Log'); p.part = 'Log'
    n = 22
    prof = [(r * (0.97 + 0.05 * rough((0, 0, i), 3, 3)), -hz + 2 * hz * i / n) for i in range(n + 1)]
    wave = lambda a, t: 0.985 + 0.045 * rough((math.cos(a) * 2, math.sin(a) * 2, t * 9), 0.7, 5)
    bark = lambda v: mix(mix('#6d4f38', '#4b3627', 0.5 + 0.6 * rough((v.x * 6, v.y, v.z * 6), 0.4, 3)), '#a58a63', 0.75 * max(0, rough(v, 0.5, 11) - 0.12))
    p.lathe(prof, 'Bark', bark, seg=18, rot=(90, 0, 0), wave=wave, caps=False, smooth=60)
    for s in (-1, 1):  # sawn ends, with rings
        for i in range(5):
            a, b = r * 0.985 * i / 5, r * 0.985 * (i + 1) / 5
            p.lathe([(b, 0.0), (a, 0.0)] if i else [(b, 0.0), (0, 0.0)], 'Wood', '#dcb57c' if i % 2 else '#c39459', c=G(0, 0, s * hz * 0.999), rot=(90, 0, 0) if s < 0 else (-90, 0, 0), seg=18, caps=False)
    for z, a, l in ((-1.3, 40, 0.07), (0.35, 200, 0.05), (1.2, 118, 0.08)):  # where branches were
        q = math.radians(a); d = Vector((math.cos(q), 0, math.sin(q)))
        c = Vector((0, -z, 0)) + d * (r + l * 0.3)
        p.tube([c - d * 0.08, c + d * l * 0.5], [0.05, 0.036], 'Bark', '#59412e', seg=8)
        p.tube([c + d * l * 0.45, c + d * (l * 0.5 + 0.004)], 0.031, 'Wood', '#c39459', seg=8)
    return p


def pole(half):
    r, _, hz = half
    p = Piece('Pole'); p.part = 'Pole'
    tar = lambda v: mix(mix('#6a5140', '#46362b', 0.5 + 0.6 * rough((v.x * 5, v.y * 0.4, v.z * 5), 0.4, 7)), '#2c2521', 0.55 if v.y > 1.9 else 0)
    p.lathe([(r * 1.0, -hz), (r * 0.99, -hz + 0.9), (r * 0.94, 0), (r * 0.9, hz - 0.5), (r * 0.88, hz - 0.03), (r * 0.7, hz)], 'Wood', tar, seg=14, rot=(90, 0, 0), smooth=40)
    p.box(G(0, 0.17, 2.2), (1.5, 0.12, 0.10), 'Wood', lambda v: mix('#8a6a4a', '#5d4734', 0.5 + 0.6 * rough(v * 4, 0.6, 2)), bevel=0.01, seg=1, cuts=2)
    for x in (-0.65, -0.33, 0.33, 0.65):
        p.lathe([(0.012, 0), (0.012, 0.03), (0.036, 0.032), (0.040, 0.06), (0.026, 0.075), (0.030, 0.095), (0.012, 0.115), (0, 0.118)], 'Glass', '#4fae98', c=G(x, 0.17, 2.26), rot=(90, 0, 0), seg=10)
    for s in (-1, 1):
        p.tube([G(s * 0.42, 0.145, 2.2), G(s * 0.08, 0.12, 1.72)], 0.012, 'Metal', '#8b8f92', seg=6)
    p.box(G(0, 0.122, 1.05), (0.13, 0.16, 0.006), 'Metal', '#c9b23c', rot=(0, 0, 0)); p.box(G(0, 0.12, -1.2), (0.09, 0.09, 0.006), 'Metal', '#c5c9cc')
    # A wire that somebody cut.
    p.tube([G(0.65, 0.17, 2.33), G(0.70, 0.10, 2.05), G(0.74, 0.02, 1.7), G(0.70, -0.06, 1.42)], 0.007, 'Rubber', '#1d1e20', seg=5, smooth_path=4)
    return p


def surfboard(half):
    hx, hy, hz = half
    p = Piece('Surfboard'); p.part = 'Surfboard'
    n, m = 30, 9
    verts, faces = [], []

    def wide(z):
        t = (z + hz) / (2 * hz)
        return hx * min(1.0, (0.52 + 1.5 * t) if t < 0.32 else math.sqrt(max(0.0, 1 - ((t - 0.42) / 0.585) ** 2.4)) if t > 0.42 else 1.0)
    for side in (1, -1):
        for i in range(n + 1):
            z = -hz + 2 * hz * i / n
            w = max(0.012, wide(z))
            rocker = 0.045 * max(0, (z / hz) - 0.55) ** 1.3 * 2
            for j in range(m):
                a = (j / (m - 1) * 2 - 1)
                x = math.sin(a * math.pi / 2) * w
                verts.append(G(x, rocker - 0.01 + side * hy * 0.92 * math.sqrt(max(0.0, 1 - abs(a) ** 3.2)) * min(1, w / hx + 0.2), z))
    k = (n + 1) * m
    for i in range(n):
        for j in range(m - 1):
            a, b = i * m + j, (i + 1) * m + j
            faces += [(a, a + 1, b + 1, b), (k + b, k + b + 1, k + a + 1, k + a)]
    for j in range(m - 1):
        faces += [(k + j, k + j + 1, j + 1, j), (n * m + j, n * m + j + 1, k + n * m + j + 1, k + n * m + j)]
    bm = bmesh.new(); vs = [bm.verts.new(v) for v in verts]
    for f in faces:
        try:
            bm.faces.new([vs[i] for i in f])
        except ValueError:
            pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0005); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    def paint(v):
        x, z = -v.x, -v.y
        if v.z < -0.012:
            return kit.rgb('#f4ead2')
        s = z + 0.55 * abs(x)
        for a, b, c in ((-0.75, -0.55, '#e2503a'), (-0.50, -0.38, '#f0b13a'), (0.35, 0.47, '#f0b13a'), (0.52, 0.78, '#e2503a')):
            if a < s < b:
                return kit.rgb(c)
        return kit.rgb('#8a5b3a') if abs(x) < 0.012 else kit.rgb('#35b0a6')
    bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > 0.05], cuts=2, use_grid_fill=True)
    p.add(bm, 'Paint', paint, smooth=70, gloss=0.75)
    for x, z in ((0, -1.12), (-0.11, -0.98), (0.11, -0.98)):
        p.slab([(0, 0), (0.12, 0), (0.05, 0.09), (0.0, 0.10)], 0.008, 'Plain', '#26323c', m=Matrix.Translation(G(x + 0.004, -0.03, z)) @ kit.turn(0, 0, 90) @ kit.turn(-90, 0, 0))
    return p


def mattress(half):
    hx, hy, hz = half
    p = Piece('Mattress'); p.part = 'Mattress'

    def stripes(v):
        s = (v.x + 10) * 9 % 1
        c = kit.rgb('#e9e1cf') if s > 0.34 else kit.rgb('#7b93b4') if s > 0.12 else kit.rgb('#b9665a')
        stain = rough((v.x, v.y, v.z * 4), 0.55, 6)
        return mix(c, '#a08a5c', 0.55 * max(0, stain - 0.16) * 3 if stain > 0.16 else 0)
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=(hx * 2, hz * 2, hy * 2), verts=bm.verts)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=23, use_grid_fill=True)
    for v in bm.verts:
        x, y, z = v.co.x / hx, v.co.y / hz, v.co.z / hy
        if abs(z) > 0.99:  # tufts, and rounded off at the edges
            u, w = v.co.x / 0.31, v.co.y / 0.326
            tuft = math.exp(-((u - round(u - 0.5) - 0.5) ** 2 + (w - round(w - 0.5) - 0.5) ** 2) * 22)
            e = max(abs(x), abs(y)) ** 10
            v.co.z *= 1 - 0.26 * tuft - 0.16 * e
        elif abs(z) < 0.95:
            v.co.x *= 1 - 0.02 * (1 - z * z); v.co.y *= 1 - 0.012 * (1 - z * z)
    p.add(bm, 'Cloth', stripes, smooth=50)
    for s in (-1, 1):  # piping
        r = [(-hx + .03, -hz + .03), (hx - .03, -hz + .03), (hx - .03, hz - .03), (-hx + .03, hz - .03)]
        r = [(x * 0.992, y * 0.995) for x, y in r]
        for a, b in zip(r, r[1:] + r[:1]):
            p.tube([(a[0], a[1], s * hy * 0.86), (b[0], b[1], s * hy * 0.86)], 0.013, 'Cloth', '#7b93b4', seg=6)
    for x in (-0.465, -0.155, 0.155, 0.465):
        for y in (-0.815, -0.489, -0.163, 0.163, 0.489, 0.815):
            for s in (-1, 1):
                p.ball((x, y, s * hy * 0.75), (0.014, 0.014, 0.006), 'Cloth', '#54637a', seg=7)
    return p


def tyre(half):
    r, hy, _ = half
    p = Piece('Tyre'); p.part = 'Tyre'
    w = hy
    prof = [(0.205, -w * 0.72), (0.23, -w * 0.96), (0.30, -w), (0.335, -w * 0.80), (r, -w * 0.55), (r, w * 0.55), (0.335, w * 0.80), (0.30, w), (0.23, w * 0.96), (0.205, w * 0.72)]
    dust = lambda v: mix('#2a2a2d', '#8a7050', 0.35 + 0.35 * rough(v, 0.12, 4))
    p.lathe(prof, 'Rubber', dust, seg=40, wave=lambda a, t: 1 + (0.0 if t < 0.3 or t > 0.7 else 0.018 * (1 if int(a * 20 / math.pi) % 2 else -1)), caps=False, smooth=28)
    p.lathe([(0.205, w * 0.72), (0.217, w * 0.3), (0.217, -w * 0.3), (0.205, -w * 0.72)], 'Rubber', '#1b1b1d', seg=40, caps=False)
    return p


# ---------------------------------------------------------------- from the storage repository

def vending():
    """Its pane is left out, so that what it sells can be seen."""
    p = stored(CSM + 'Vending machine', {'Paint D5': ('Paint', '#c9372f'), 'Glow F2': ('Paint', '#f2f2ee'), 'Glow 22': ('Plain', '#22262c')})
    for key in [k for k in p.bins if k[1] == 'Glass']:
        del p.bins[key]; del p.gloss[key]
    return fit(p, 'Vending', (0.5, 0.42, 0.95), up=(0, -1, 0), ahead=(0, 0, 1))


def everything(only=None):
    s = lambda name, looks=None, **k: stored((CSM if '/' not in name else '') + name, looks, **k)
    U, F = (0, 0, 1), (0, -1, 0)  # up and front, as they are stored
    out = {}

    def keep(kind, make, rays=22, reach=0.3, strong=0.85):
        if only and kind not in only:
            return
        p = make()
        for m in list(p.bins):
            assert m[0] == kind, (kind, m)
        out[kind] = p.bake(rays=rays, reach=reach, strong=strong)
    keep('Plank', lambda: board('Plank', (0.15, 0.03, 2.2)))
    keep('HalfPlank', lambda: board('HalfPlank', (0.15, 0.03, 1.08), 1))
    keep('Ladder', lambda: ladder('Ladder', (0.24, 0.04, 2.1), 13))
    keep('HalfLadder', lambda: ladder('HalfLadder', (0.24, 0.04, 1.03), 7, 1))
    keep('Log', lambda: log((0.17, 0.17, 2.25)))
    keep('Pole', lambda: pole((0.13, 0.13, 2.75)))
    keep('Surfboard', lambda: surfboard((0.27, 0.045, 1.3)))
    keep('Mattress', lambda: mattress((0.62, 0.12, 0.98)))
    keep('Tyre', lambda: tyre((0.35, 0.11, 0.35)))
    keep('Lamp', lambda: fit(s('Street lamp', {'Paint 2E3236': ('Paint', '#3d5a50'), 'Glow': ('Glass', '#fff0c8')}), 'Lamp', (0.2, 0.2, 2.1), up=F, ahead=U))
    keep('Door', lambda: fit(s('Door', {'Planks': ('Paint', '#3f8f8a'), 'Metallic D8': ('Metal', '#d8b04a'), 'Metallic 2C': ('Metal', '#4a4a4c')}), 'Door', (0.46, 0.035, 1.02), up=F, ahead=U, own=(None, 0.04, None)))
    keep('Boat', lambda: fit(drop(s('Rowing boat', {'Planks': ('Paint', '#c5473a'), 'Wood 9A': ('Wood', '#b98a56'), 'Wood D2': ('Paint', '#efe6d2')}), lambda lo, hi: max(abs(lo.x), abs(hi.x)) > 0.9), 'Boat', (0.62, 0.27, 1.65)))
    keep('Sofa', lambda: fit(s('Sofa', {'Fabric 65': ('Cloth', '#b5762e'), 'Fabric 6E': ('Cloth', '#c78636'), 'Fabric 7D': ('Cloth', '#d79a48')}), 'Sofa', (0.47, 0.45, 1.08), ahead=(1, 0, 0)))
    keep('Bench', lambda: fit(s('Park bench', {'Paint 2E': ('Paint', '#2f6a48'), 'Wood': ('Wood', '#b07a45')}), 'Bench', (0.3, 0.45, 0.8), ahead=(1, 0, 0)))
    keep('Fridge', lambda: fit(s('Fridge', {'Paint D5': ('Paint', '#8fc4bd'), 'Paint E4': ('Paint', '#a5d6cd')}), 'Fridge', (0.38, 0.36, 0.92), up=F, ahead=U))
    keep('Bathtub', lambda: fit(drop(s('Bathtub', {'Water': ('Paint', '#e8e6de')}), lambda lo, hi: False), 'Bathtub', (0.42, 0.32, 0.9)))
    keep('Bookshelf', lambda: fit(s('Bookshelf'), 'Bookshelf', (0.55, 0.18, 1.0), up=F, ahead=U))
    keep('Cart', lambda: fit(s('Shopping cart', {'Paint C93': ('Paint', '#d8392f'), 'Paint 1C': ('Rubber', '#232326')}), 'Cart', (0.26, 0.45, 0.47)))
    keep('Barrel', lambda: fit(s('Barrel', {'Planks': ('Paint', '#2f78b8'), 'Metallic': ('Paint', '#255f94')}), 'Barrel', (0.31, 0.31, 0.46), up=F, ahead=U))
    keep('Crate', lambda: fit(s('Crate', {'Planks': ('Wood', '#c08f55'), 'Wood': ('Wood', '#8a6238')}), 'Crate', (0.42, 0.42, 0.42)))
    keep('Cone', lambda: fit(s('Traffic cone', thin=0.6), 'Cone', (0.2, 0.2, 0.32), up=F, ahead=U))
    keep('Whiteboard', lambda: fit(drop(s('Whiteboard'), lambda lo, hi: lo.z < 0.62), 'Whiteboard', (0.6, 0.03, 1.2), up=F, ahead=(1, 0, 0)))
    keep('Fence', lambda: fit(s('Fence panel', {'Paint': ('Wood', '#e9e2d2')}), 'Fence', (0.5, 0.04, 1.0), up=F, ahead=(1, 0, 0)))
    keep('Sign', lambda: fit(s('Forest Horror/Stop sign', {'Phantom red': ('Paint', '#c0251f'), 'Phantom white': ('Paint', '#f3efe6'), 'Phantom metal': ('Metal', '#a9adb0'), 'Phantom black': ('Paint', '#3a3a3c'), 'Rust': ('Rust', '#7c4a30')}), 'Sign', (0.36, 0.1, 1.25), up=F, ahead=U, own=(None, 0.13, None)))
    keep('Toilet', lambda: fit(s('Toilet', thin=0.6), 'Toilet', (0.22, 0.4, 0.34)))
    keep('Vending', vending)
    return out
