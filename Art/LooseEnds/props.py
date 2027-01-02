"""What floats about, and what holds it down: python3 props.py -> Things.fbx; python3 props.py look for a picture in work/

One of each of Sim/Labels.cs's shapes. Each has its middle at the origin and its label on its front, which gets its words from
Labels.png in the game. Straps and lights belong to a slot: their origin is the slot's. A strap's texture runs from its one end to
the other, so that the game can pull it tight bit by bit.
"""
import sys
from base import *

MATT, CARD, SOFT, SHINY, GLOSS = finish(0.1), finish(0.3), finish(0.5), finish(0.7), finish(0.85)
STEEL, CHROME, FOIL = finish(0.55, True), finish(0.82, True), finish(0.62, True)


class Thing(Model):
    def __init__(self, name):
        super().__init__(name); self.part = name

    def label(self, w, y, z=0.0, h=None, round_=None, back=False):
        """Flat on the front at depth y, or round a cylinder of radius round_."""
        h = h or w * labels.HIGH / labels.WIDE
        if round_ is None:
            self.quad([(-w / 2, y, z - h / 2), (w / 2, y, z - h / 2), (w / 2, y, z + h / 2), (-w / 2, y, z + h / 2)], 'Label', '#ffffff', uv=(0, 0, 1, 1)); return
        bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); n = 14; half = w / round_ / 2
        rows = [[(bm.verts.new((math.sin(a) * round_, -math.cos(a) * round_, zz)), (a + half) / (2 * half), v) for a in (half * (2 * i / n - 1) for i in range(n + 1))] for zz, v in ((z - h / 2, 0), (z + h / 2, 1))]
        for i in range(n):
            q = [rows[0][i], rows[0][i + 1], rows[1][i + 1], rows[1][i]]
            f = bm.faces.new([x[0] for x in q])
            for l, x in zip(f.loops, q): l[lay].uv = (x[1], x[2])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.faces.ensure_lookup_table(); f = bm.faces[n // 2]; f.normal_update()
        if f.normal.y > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        self.add(bm, 'Label', '#ffffff', smooth=80, uv='own')


def pouch():
    m = Thing('Pouch'); foil = ('#cfd4d8', FOIL)
    prof = [(-0.150, 0.004), (-0.135, 0.004), (-0.125, 0.012), (-0.09, 0.034), (0.0, 0.044), (0.09, 0.034), (0.125, 0.012), (0.135, 0.004), (0.150, 0.004)]
    bm = bmesh.new(); n = 12; grid = []
    for s in (-1, 1):
        rows = []
        for z, d in prof:
            rows.append([bm.verts.new((x, s * -d * (1 - 0.75 * abs(x / 0.115) ** 4) , z)) for x in (0.115 * (2 * i / n - 1) for i in range(n + 1))])
        for a, c in zip(rows, rows[1:]):
            for i in range(n): f = bm.faces.new((a[i], a[i + 1], c[i + 1], c[i])); (f.normal_flip() if s < 0 else None)
        grid.append(rows)
    a, c = grid
    ring = lambda r: r[0] + [q[-1] for q in r[1:-1]] + r[-1][::-1] + [q[0] for q in r[1:-1]][::-1]
    x, y = ring(a), ring(c)
    for i in range(len(x)): bm.faces.new((x[i], x[(i + 1) % len(x)], y[(i + 1) % len(x)], y[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, 'Kit', foil, smooth=50)
    for s in (-1, 1):
        for k in range(3): m.box((0, 0, s * (0.138 + 0.005 * k)), (0.228, 0.010, 0.002), 'Kit', ('#9aa1a8', FOIL), 0)
    m.cyl((0.062, 0, 0.170), 0.014, 0.05, 'Kit', ('#f08a24', SOFT), seg=14, bevel=0.003); m.cyl((0.062, 0, 0.200), 0.020, 0.022, 'Kit', ('#f7f5ee', SOFT), seg=16, bevel=0.004)
    m.label(0.198, -0.0455)
    return m


def can():
    m = Thing('Can'); r = 0.086
    m.cyl((0, 0, 0), r, 0.200, 'Kit', ('#d8dbde', CHROME), seg=32)
    for s in (-1, 1): m.ring((0, 0, s * 0.100), r, 0.006, 'Kit', ('#e4e7ea', CHROME), seg=32, sides=6)
    for z in (-0.082, -0.070, 0.070, 0.082): m.ring((0, 0, z), r, 0.0028, 'Kit', ('#c5cacf', CHROME), seg=32, sides=4)
    m.cyl((0, 0, 0), r + 0.0015, 0.118, 'Kit', ('#c8d6c0', CARD), seg=32)
    m.ring((0, -0.028, 0.106), 0.022, 0.004, 'Kit', ('#e4e7ea', CHROME), seg=16, sides=6)
    m.label(0.205, 0, round_=r + 0.003)
    return m


def mug():
    m = Thing('Mug'); r = 0.080
    m.lathe([(0.066, -0.105), (0.078, -0.098), (r, -0.085), (r, 0.075), (r - 0.004, 0.082)], 'Kit', ('#e8ecee', GLOSS), seg=32)
    m.lathe([(r + 0.005, 0.076), (r + 0.006, 0.096), (r - 0.012, 0.108), (0.03, 0.110)], 'Kit', ('#30363c', SOFT), seg=32); m.cyl((0, -0.045, 0.118), 0.012, 0.022, 'Kit', ('#30363c', SOFT), seg=12, bevel=0.003)
    m.tube([(-0.072, 0, 0.052), (-0.125, 0, 0.055), (-0.142, 0, 0.0), (-0.125, 0, -0.055), (-0.072, 0, -0.052)], 0.013, 'Kit', ('#e8ecee', GLOSS), seg=10, smooth_path=5)
    m.label(0.190, 0, -0.005, round_=r + 0.002)
    return m


def jar():
    m = Thing('Jar'); r = 0.084
    m.lathe([(0.070, -0.105), (r - 0.003, -0.100), (r, -0.088), (r, 0.055), (0.066, 0.078)], 'Kit', ('#b5533c', GLOSS), seg=32)
    m.cyl((0, 0, 0.092), 0.074, 0.034, 'Kit', ('#e7c25a', SHINY), seg=32, bevel=0.004)
    for i in range(24): a = i * math.pi / 12; m.box((0.0745 * math.cos(a), 0.0745 * math.sin(a), 0.092), (0.005, 0.005, 0.024), 'Kit', ('#cfa93f', SHINY), 0, rot=(0, 0, math.degrees(a)))
    m.label(0.200, 0, -0.016, round_=r + 0.002)
    return m


def wrench():
    """Its head tells which way is up, so whoever looks closely knows a 6 from a 9."""
    m = Thing('Wrench'); steel = ('#b7bdc4', STEEL)
    m.slab([(-0.024, -0.165), (0.024, -0.165), (0.030, 0.08), (-0.030, 0.08)], 0.026, 'Kit', steel, turn(90, 0, 0) @ move(0, 0, -0.013), bevel=0.006)
    m.slab([(-0.055, 0.075), (0.045, 0.075), (0.072, 0.105), (0.060, 0.128), (0.012, 0.118), (0.002, 0.142), (0.030, 0.185), (-0.016, 0.205), (-0.066, 0.165), (-0.074, 0.110)], 0.034, 'Kit', steel, turn(90, 0, 0) @ move(0, 0, -0.017), bevel=0.006)
    m.cyl((0.018, 0, 0.096), 0.014, 0.046, 'Kit', ('#8b9299', STEEL), seg=16, rot=(0, 90, 0))
    m.ring((0, 0, -0.178), 0.020, 0.008, 'Kit', steel, seg=20, rot=(90, 0, 0))
    m.box((0, 0, -0.035), (0.198, 0.040, 0.104), 'Kit', ('#2d8f63', SOFT), 0.014, 3)
    m.label(0.180, -0.0212, -0.035)
    return m


def laptop():
    m = Thing('Laptop')
    m.box((0, 0.010, 0), (0.320, 0.018, 0.225), 'Kit', ('#4a5158', SOFT), 0.007, 3); m.box((0, -0.010, 0), (0.320, 0.018, 0.225), 'Kit', ('#6a727a', SHINY), 0.007, 3)
    for s in (-1, 1): m.cyl((s * 0.10, 0.0, -0.110), 0.011, 0.05, 'Kit', ('#30363c', SOFT), seg=12, rot=(0, 90, 0))
    for x in (-0.13, 0.13): m.box((x, -0.020, -0.090), (0.036, 0.004, 0.022), 'Kit', ('#8d99a6', MATT), 0.001)
    m.label(0.235, -0.0197, 0.010)
    return m


def sample():
    m = Thing('Sample')
    for s in (-1, 1): m.box((0, 0, s * 0.095), (0.176, 0.150, 0.036), 'Kit', ('#dfe4e6', SOFT), 0.012, 3)
    for x in (-1, 1):
        for y in (-1, 1): m.cyl((x * 0.076, y * 0.062, 0), 0.007, 0.17, 'Kit', ('#b7bdc4', STEEL), seg=10)
    m.box((0, 0.004, 0), (0.140, 0.112, 0.155), 'Kit', ('#22323a', GLOSS), 0.008)
    m.blob([((0.05, 0.03, 0.062), 0.03), ((-0.03, 0.02, 0.075), 0.035), ((0.0, 0.05, 0.07), 0.03)], 'Kit', ('#b9a33c', SOFT), voxel=0.010, faces=160)
    m.box((0, -0.060, 0), (0.206, 0.020, 0.112), 'Kit', ('#2d8f63', SOFT), 0.008); m.label(0.196, -0.0712)
    return m


def box_():
    m = Thing('Box')
    m.box((0, 0, 0), (0.225, 0.150, 0.190), 'Kit', ('#d2a56b', CARD), 0.006); m.box((0, -0.0005, 0), (0.05, 0.153, 0.193), 'Kit', ('#e6d3a8', SHINY), 0.004)
    for x in range(5):
        for z in (-1, 1): m.cyl((-0.08 + 0.04 * x, 0, z * 0.070), 0.007, 0.152, 'Kit', ('#3a2c1c', MATT), seg=10, rot=(90, 0, 0))
    m.label(0.205, -0.0775)
    return m


def bag():
    m = Thing('Bag'); cloth, web = ('#efece3', MATT), ('#4a5158', MATT)
    m.box((0, 0, 0), (0.68, 0.40, 0.57), 'Kit', cloth, 0.075, 4)
    for x in (-0.24, 0.24):  # its own webbing, sewn on
        for y in (-1, 1): m.box((x, y * 0.201, 0), (0.040, 0.006, 0.44), 'Kit', web, 0.002)
    for z in (-1, 1): m.box((0, 0, z * 0.286), (0.52, 0.045, 0.006), 'Kit', web, 0.002)
    m.tube([(-0.09, 0, 0.286), (-0.08, 0, 0.325), (0.08, 0, 0.325), (0.09, 0, 0.286)], 0.013, 'Kit', web, seg=8, smooth_path=4)
    m.tube([(-0.29, -0.196, 0.235), (0, -0.207, 0.246), (0.29, -0.196, 0.235)], 0.005, 'Kit', ('#d9b13a', SOFT), seg=6)
    m.box((0, -0.202, 0), (0.376, 0.010, 0.190), 'Kit', ('#d9d5c8', MATT), 0.004); m.label(0.350, -0.2085)
    return m


def plug():
    """Its pins look back, into the wall; the cable leaves it downwards."""
    m = Thing('Plug')
    m.cyl((0, 0.012, 0), 0.066, 0.075, 'Kit', ('#3c434a', SOFT), seg=28, rot=(90, 0, 0), bevel=0.006); m.cyl((0, 0.058, 0), 0.056, 0.030, 'Kit', ('#c3c9ce', STEEL), seg=28, rot=(90, 0, 0))
    for i in range(12): a = i * math.pi / 6; m.box((0.066 * math.cos(a), 0.020, 0.066 * math.sin(a)), (0.012, 0.044, 0.012), 'Kit', ('#efbe25', SOFT), 0.003, rot=(0, -math.degrees(a), 0))
    for i in range(6): a = i * math.pi / 3; m.cyl((0.03 * math.cos(a), 0.078, 0.03 * math.sin(a)), 0.006, 0.020, 'Kit', ('#d9a441', CHROME), seg=8, rot=(90, 0, 0))
    m.cyl((0, 0.005, -0.082), 0.022, 0.055, 'Kit', ('#30363c', SOFT), r2=0.032, seg=16, bevel=0.003)
    m.box((0, -0.030, 0), (0.200, 0.014, 0.106), 'Kit', ('#efbe25', SOFT), 0.006); m.label(0.188, -0.0378)
    return m


# ---------------------------------------------------------------- straps, drawn tight from left to right as one looks at them, and lights

def band(m, points, width, mat='Strap', thick=0.004):
    """points: (x, y) seen from above. Its texture runs from 0 to 1 along it."""
    pts = [Vector((x, y, 0)) for x, y in points]
    pts, _ = kit.spline(pts, [1] * len(pts), 6)
    long = [0]
    for a, c in zip(pts, pts[1:]): long.append(long[-1] + (c - a).length)
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); rings = []
    for i, p in enumerate(pts):
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); out = Vector((d.y, -d.x, 0))
        rings.append(([bm.verts.new(p + out * thick * s + Vector((0, 0, z * width / 2))) for s, z in ((1, -1), (1, 1), (-1, 1), (-1, -1))], long[i] / long[-1]))
    for (a, u), (c, v) in zip(rings, rings[1:]):
        for j in range(4):
            f = bm.faces.new((a[j], c[j], c[(j + 1) % 4], a[(j + 1) % 4]))
            for l, q in zip(f.loops, ((u, j), (v, j), (v, j + 1), (u, j + 1))): l[lay].uv = (q[0], q[1] / 4)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, mat, '#ffffff', smooth=40, uv='own')


def solid(m, name, c, s, u, col=('#d5dade', STEEL)):
    """A buckle: it shows once the strap has come as far as u."""
    k = m.bins.get((m.part, 'Strap')); before = len(k['uv']) if k else 0
    m.box(c, s, 'Strap', col[0], 0.004, alpha=0.4)
    k = m.bins[(m.part, 'Strap')]
    for i in range(before, len(k['uv'])): k['uv'][i] = (u, 0.5)


def straps():
    a = Thing('StrapItem'); a.tint = 1.0
    band(a, [(-0.262, -0.020), (-0.235, -0.080), (-0.150, -0.190), (0.0, -0.222), (0.150, -0.190), (0.235, -0.080), (0.262, -0.020)], 0.040)
    solid(a, 'buckle', (0.150, -0.196, 0), (0.060, 0.014, 0.056), 0.80); solid(a, 'end', (-0.262, -0.018, 0), (0.024, 0.024, 0.052), 0.0); solid(a, 'end', (0.262, -0.018, 0), (0.024, 0.024, 0.052), 1.0)
    c = Thing('StrapBag'); c.tint = 1.0
    band(c, [(-0.420, -0.075), (-0.385, -0.120), (-0.300, -0.205), (0.0, -0.222), (0.300, -0.205), (0.385, -0.120), (0.420, -0.075)], 0.058)
    solid(c, 'buckle', (0.20, -0.222, 0), (0.085, 0.018, 0.080), 0.74); solid(c, 'end', (-0.420, -0.070, 0), (0.034, 0.030, 0.074), 0.0); solid(c, 'end', (0.420, -0.070, 0), (0.034, 0.030, 0.074), 1.0)
    d = Thing('StrapPlug'); d.tint = 1.0  # a clamp that closes round it
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); n, r, w = 40, 0.083, 0.020; rings = []
    for i in range(n + 1):
        q = math.radians(-90 + 360 * i / n); o = Vector((math.cos(q), 0, math.sin(q)))
        rings.append(([bm.verts.new(o * (r + e) + Vector((0, y, 0))) for e, y in ((0, -0.030), (0.010, -0.030), (0.010, -0.030 - w), (0, -0.030 - w))], i / n))
    for (x, u), (y, v) in zip(rings, rings[1:]):
        for j in range(4):
            f = bm.faces.new((x[j], y[j], y[(j + 1) % 4], x[(j + 1) % 4]))
            for l, q in zip(f.loops, (u, v, v, u)): l[lay].uv = (q, 0.5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); d.add(bm, 'Strap', '#ffffff', smooth=40, uv='own')
    for s in (-1, 1): solid(d, 'latch', (s * 0.104, -0.040, 0), (0.032, 0.026, 0.040), 0.25 if s > 0 else 0.75)
    return [a, c, d]


def lights():
    """A frame round every place: it takes the colour of whoever did the job."""
    a = Thing('FrameItem'); a.tint = 1.0; r = 0.232
    for s in (-1, 1): a.box((s * r, -0.013, 0), (0.014, 0.010, 2 * r + 0.014), 'Lit', '#ffffff', 0.003); a.box((0, -0.013, s * r), (2 * r - 0.014, 0.010, 0.014), 'Lit', '#ffffff', 0.003)
    c = Thing('FramePlug'); c.tint = 1.0; c.ring((0, -0.022, 0), 0.112, 0.008, 'Lit', '#ffffff', seg=40, sides=8, rot=(90, 0, 0))
    d = Thing('FrameBag'); d.tint = 1.0; w, h = 0.448, 0.398
    for s in (-1, 1): d.box((s * w, -0.070, 0), (0.018, 0.012, 2 * h + 0.018), 'Lit', '#ffffff', 0.004); d.box((0, -0.070, s * h), (2 * w - 0.018, 0.012, 0.018), 'Lit', '#ffffff', 0.004)
    return [a, c, d]


kit.MATERIALS.update({'Strap': ('', 0.0, 0.4, 0.0), 'Lit': ('', 1.0, 0.5, 0.0)})
ALL = (pouch, can, mug, jar, wrench, laptop, sample, box_, bag, plug)


def make(): return [f() for f in ALL] + straps() + lights()


if __name__ == '__main__':
    kit.clear()
    made, roots = [], []
    root = bpy.data.objects.new('Things', None); bpy.context.scene.collection.objects.link(root)
    for m in make():
        for (part, mat), q in sorted(m.bins.items()): o = kit.build(f'{part}_{mat}', q, mat); o.parent = root; made.append(o)
        print(m.name, m.faces(), end='  ')
    kit.export('Things', [root] + made)
    print('\nThings.fbx', os.path.getsize(os.path.join(OUT, 'Things.fbx')) >> 10, 'KB')
    if 'look' in sys.argv:
        which = {'Pouch': 0, 'Can': 2, 'Mug': 4, 'Jar': 6, 'Wrench': 9, 'Laptop': 10, 'Sample': 12, 'Box': 14, 'Bag': 20, 'Plug': 24}
        names = list(which) + ['StrapItem', 'StrapBag', 'StrapPlug', 'FrameItem', 'FramePlug', 'FrameBag']
        for o in made:
            name = o.name.split('_')[0]; i = names.index(name)
            o.location = ((i - 4) * 0.36, 0, 0) if i < 8 else ((i - 11.6) * 0.62, 0, -0.62)
            if name.startswith(('Strap', 'Frame')) and len(o.data.materials): pass
            if '_Label' in o.name:
                n = which[name]; lay = o.data.uv_layers['UVMap'].data
                for l in lay: l.uv = ((n % 5 + l.uv[0]) / 5, 1 - (n // 5 + 1 - l.uv[1]) / 8)
        kit.picture(os.path.join(WORK, 'things.png'), made, (1500, 700), view=(0.10, -1, 0.14), samples=16, far=4.6, lens=48, target=(-0.1, 0, -0.32), world=0.8)
