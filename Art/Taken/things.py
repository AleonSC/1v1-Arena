"""What stands about on the farm. Hideouts are models of their own (Props.fbx, by the names in Farm.cs), since the beam can take them;
the rest goes into the farm. All stand on the middle of their feet and face -y. Those marked `stored` come from the Model-Storage
repository, repainted; none of the hideouts do. Those are drawn for the comic (inks.py): every colour a piece of its own, few and big shapes."""
from farm import *
from inks import I

M = lambda k, c: (k, c)
OLD = {'Planks 9A6B42': M('Wood', '#8a6b4c'), 'Wood 5F4029': M('Wood', '#5a4433'), 'Wood 9A6B42': M('Wood', '#84664a'), 'Wood A9784D': M('Wood', '#957353')}


def b(p, x, y, z, w, h, d, mat, col, bevel=0.0, rot=(0, 0, 0), **k):
    """A box in the game's axes: middle, then full width, height, depth."""
    p.box(G(x, y, z), (w, d, h), mat, col, bevel=bevel, seg=1, rot=rot, **k)


def rod(p, a, c, r, mat, col, seg=8, r2=None, **k):
    p.tube([G(*a), G(*c)], r if r2 is None else [r, r2], mat, col, seg=seg, **k)


def straw(p, spots, col=STRAW, long=0.22, seed=0):
    """Loose straws sticking out: (place, way) in game axes."""
    for i, (q, way) in enumerate(spots):
        way = (Vector(way) + Vector((chance(i, seed, 1) - 0.5, chance(i, seed, 2) - 0.45, chance(i, seed, 3) - 0.5)) * 1.7).normalized()
        side = way.cross(Vector((0.3, 1, 0.2))).normalized() * 0.007
        l = long * (0.5 + chance(i, seed, 4))
        q = Vector(q) - way * 0.03
        vs = [G(*(q - side)), G(*(q + side)), G(*(q + way * l + side * 0.4 + Vector((0, -0.25 * l * l, 0)))), G(*(q + way * l - side * 0.4 + Vector((0, -0.25 * l * l, 0))))]
        c = shade_of(col, i, seed, spread=0.5)
        p.mesh(vs, [(0, 1, 2, 3), (3, 2, 1, 0)], 'Hay', c, smooth=1)


# ---------------------------------------------------------------- hideouts

def hay():
    p = Piece('Hay'); p.part = 'Hay'
    p.soft([((0, 0.42, 0), (1.18, 0.62, 1.08)), ((0.25, 0.95, 0.1), (0.72, 0.52, 0.66)), ((-0.4, 0.75, -0.15), (0.68, 0.55, 0.7)), ((-0.65, 0.3, 0.55), (0.55, 0.4, 0.5)), ((0.7, 0.3, -0.5), (0.55, 0.42, 0.55)), ((0, 0.05, 0), (1.22, 0.2, 1.12))], 'Hay', I('hay'), voxel=0.07, faces=2200, smooth=3, rough_=0.10)
    bin_ = p.bins[('Hay', 'Hay')]; faces = list(bin_['f']); points = [Vector(v) for v in bin_['v']]
    # tufts: a few thick ones that catch the light, and thin ones round the edge
    for i in range(150):
        q = points[faces[int(chance(i, 9) * len(faces))][0]]; g = Vector((-q.x, q.z, -q.y)); out = Vector((g.x, 0.7, g.z)).normalized()
        if g.y < 0.12: continue
        side = out.cross(Vector((chance(i, 4) - 0.5, 1, chance(i, 5) - 0.5))).normalized(); l = 0.26 + 0.24 * chance(i, 2); w = 0.013 + 0.008 * chance(i, 3); way = (out + side * (chance(i, 6) - 0.5) * 1.6 + Vector((0, 0.3, 0))).normalized()
        a = g - out * 0.04; m_ = a + way * l * 0.6; e = a + way * l + Vector((0, -0.35 * l, 0))
        p.mesh([G(*(a - side * w)), G(*(a + side * w)), G(*(m_ + side * w * 0.8)), G(*e), G(*(m_ - side * w * 0.8))], [(0, 1, 2, 3, 4), (4, 3, 2, 1, 0)], 'Hay', I('straw'), smooth=1)
    # a pitchfork left in it
    rod(p, (0.35, 1.2, 0.2), (0.75, 2.15, 0.6), 0.028, 'Wood', I('gunwood')); p.ball(G(0.755, 2.16, 0.605), 0.042, 'Wood', I('gunwood'), seg=10)
    return p


def crate():
    """1.5 m each way. Somebody sent for something."""
    p = Piece('Crate'); p.part = 'Crate'; h, t = 0.75, 1.52
    b(p, 0, t / 2, 0, 1.38, t - 0.08, 1.38, 'Plain', I('eye'))
    for k in range(4):
        q = Piece('side'); q.part = 'Crate'
        for i in range(6):
            b(q, -0.575 + 0.23 * i, t / 2, 0.695, 0.215, t - 0.06, 0.04, 'Wood', I('plank'), 0.008)
        for y in (0.10, t - 0.10): b(q, 0, y, 0.735, 1.50, 0.20, 0.05, 'Wood', I('wood'), 0.012)
        for x in (-0.65, 0.65): b(q, x, t / 2, 0.735, 0.20, t - 0.40, 0.05, 'Wood', I('wood'), 0.012)
        a = math.degrees(math.atan2(t - 0.42, 1.12)) * (1 if k % 2 else -1)
        if k: q.box(G(0, t / 2, 0.728), (1.55, 0.045, 0.17), 'Wood', I('wood'), bevel=0.012, rot=(0, a, 0))
        else:
            for i in range(2): b(q, 0, 0.50 + 0.52 * i, 0.722, 1.12, 0.035, 0.02, 'Wood', I('wood'), 0.006)
            q.text('EGGS', G(0, 0.80, 0.722), 0.36, 'Paint', I('red'), deep=0.006); q.text('MAYBE', G(0, 0.60, 0.722), 0.12, 'Paint', I('eye'), deep=0.006)
        for x in (-0.65, 0.65):
            for y in (0.10, t - 0.10): q.ball(G(x, y, 0.765), 0.022, 'Metal', I('iron'), seg=8)
        p.merge(q, spun(90 * k), part='Crate')
    for i in range(6): b(p, -0.62 + 0.248 * i, t + 0.012, 0, 0.225, 0.045, 1.50, 'Wood', I('plank'), 0.008, rot=(0, 0, 1.5 if i == 4 else 0))
    for z in (-0.5, 0.5): b(p, 0, t + 0.055, z, 1.50, 0.045, 0.17, 'Wood', I('wood'), 0.012)
    tuft(p, [((x, 1.50, z), (x * 0.4, -0.2, 1 if z > 0 else -1)) for x in (-0.5, -0.1, 0.42) for z in (-0.74, 0.74)])
    return p


def tuft(p, spots, col='hay', long=0.20):
    """Fat blades of straw: (place, way) in game axes."""
    for n, (q, way) in enumerate(spots):
        for i in range(4):
            w = (Vector(way) + Vector((chance(n, i, 1) - 0.5, chance(n, i, 2) - 0.5, chance(n, i, 3) - 0.5)) * 1.3).normalized(); side = w.cross(Vector((0.2, 1, 0.1))).normalized() * 0.016; l = long * (0.6 + 0.8 * chance(n, i, 4)); a = Vector(q) - w * 0.04
            p.mesh([G(*(a - side)), G(*(a + side)), G(*(a + w * l * 0.6 + side)), G(*(a + w * l + Vector((0, -0.05, 0)))), G(*(a + w * l * 0.6 - side))], [(0, 1, 2, 3, 4), (4, 3, 2, 1, 0)], 'Hay', I(col), smooth=1)


def wardrobe():
    """Grandmother's: 1.4 m wide, 2.15 high. A sleeve is caught in the door."""
    p = Piece('Wardrobe'); p.part = 'Wardrobe'; body, trim, panel = I('gunwood'), I('maroon'), I('plank')
    b(p, 0, 1.10, -0.02, 1.26, 1.76, 0.60, 'Wood', body, 0.012)
    b(p, 0, 0.17, 0, 1.38, 0.10, 0.68, 'Wood', trim, 0.02); b(p, 0, 1.99, 0, 1.36, 0.08, 0.66, 'Wood', trim, 0.02); b(p, 0, 2.05, 0, 1.42, 0.06, 0.70, 'Wood', body, 0.02)
    crown = [(-0.52, 0), (0.52, 0), (0.42, 0.035), (0.20, 0.045), (0.10, 0.085), (0, 0.095), (-0.10, 0.085), (-0.20, 0.045), (-0.42, 0.035)]; n = len(crown)
    p.mesh([G(x, 2.075 + y, z) for z in (0.33, 0.27) for x, y in crown], [tuple(range(n)), tuple(reversed(range(n, 2 * n)))] + [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)] + [((i + 1) % n, (i + 1) % n + n, i + n, i) for i in range(n)], 'Wood', trim, smooth=30)
    for sx in (-1, 1):
        for sz in (-1, 1): p.lathe([(0.0, 0.0), (0.045, 0.0), (0.065, 0.05), (0.05, 0.10), (0.07, 0.13)], 'Wood', trim, c=G(0.60 * sx, 0, 0.27 * sz), seg=14)
        b(p, 0.315 * sx, 1.18, 0.295, 0.605, 1.46, 0.045, 'Wood', body, 0.012)  # doors, with two panels each
        for y, h in ((1.50, 0.66), (0.81, 0.50)):
            b(p, 0.315 * sx, y, 0.318, 0.44, h, 0.025, 'Wood', trim, 0.012); b(p, 0.315 * sx, y, 0.330, 0.36, h - 0.08, 0.025, 'Wood', panel, 0.012)
        p.ball(G(0.055 * sx, 1.17, 0.345), 0.030, 'Metal', I('gold'), seg=12); p.lathe([(0.030, 0), (0.026, 0.010), (0, 0.012)], 'Metal', I('gold'), c=G(0.055 * sx, 1.09, 0.318), rot=(90, 0, 0), seg=12); b(p, 0.055 * sx, 1.085, 0.331, 0.009, 0.026, 0.004, 'Plain', I('eye'))
        for y in (0.62, 1.74): b(p, 0.622 * sx, y, 0.312, 0.022, 0.12, 0.030, 'Metal', I('gold'), 0.006)
        b(p, 0.315 * sx, 0.325, 0.300, 0.60, 0.17, 0.045, 'Wood', body, 0.012); p.ball(G(0.315 * sx, 0.325, 0.340), 0.026, 'Metal', I('gold'), seg=10)
        b(p, 0.632 * sx, 1.10, -0.02, 0.02, 1.50, 0.40, 'Wood', trim, 0.010); b(p, 0.640 * sx, 1.10, -0.02, 0.02, 1.38, 0.28, 'Wood', panel, 0.010)
    b(p, 0, 1.10, -0.325, 1.20, 1.70, 0.02, 'Wood', I('wood'))
    p.soft([((0.01, 0.98, 0.325), (0.02, 0.78, 0.365), 0.030, 0.045), ((0.02, 0.78, 0.365), (0.035, 0.58, 0.350), 0.045, 0.055)], 'Cloth', I('red'), voxel=0.012, faces=260); p.ring(G(0.035, 0.575, 0.350), 0.047, 0.013, 'Cloth', I('white'), seg=16, sides=6)
    return p


def bed():
    """1.5 by 2.2 m, its head at the back, with a quilt out of whatever was left over."""
    p = Piece('Bed'); p.part = 'Bed'; wood, dark = I('gunwood'), I('maroon')
    for z, h in ((-1.05, 1.02), (1.05, 0.66)):
        for s in (-1, 1): p.lathe([(0.045, 0), (0.055, 0.03), (0.045, 0.08), (0.050, h * 0.5), (0.042, h - 0.06), (0.058, h - 0.03), (0.030, h - 0.01)], 'Wood', dark, c=G(0.69 * s, 0, z), seg=14); p.ball(G(0.69 * s, h + 0.030, z), 0.052, 'Metal', I('gold'), seg=14)
        top = [(x, h - 0.16 + (0.17 if z < 0 else 0.10) * (1 - (x / 0.66) ** 2)) for x in np.linspace(-0.66, 0.66, 13)]; low = 0.28; n = len(top)
        outline = [(-0.66, low), (0.66, low)] + top[::-1]; m = len(outline)
        p.mesh([G(x, y, z + d) for d in (0.030, -0.030) for x, y in outline], [tuple(range(m)), tuple(reversed(range(m, 2 * m)))] + [(i, i + m, (i + 1) % m + m, (i + 1) % m) for i in range(m)] + [((i + 1) % m, (i + 1) % m + m, i + m, i) for i in range(m)], 'Wood', wood, smooth=30)
        p.tube([G(x, y + 0.012, z) for x, y in top], 0.034, 'Wood', dark, seg=8)
        for i in range(3): b(p, -0.40 + 0.40 * i, (low + h - 0.14) / 2, z + 0.034, 0.27, h - 0.14 - low - 0.10, 0.018, 'Wood', I('plank'), 0.012)
    for s in (-1, 1): b(p, 0.68 * s, 0.33, 0, 0.055, 0.18, 2.05, 'Wood', wood, 0.012)
    b(p, 0, 0.45, 0, 1.30, 0.22, 2.02, 'Cloth', I('cream'), 0.05)
    for s in (-1, 1): p.soft([((0.33 * s, 0.65, -0.78), (0.27, 0.075, 0.17)), ((0.52 * s, 0.63, -0.90), (0.07, 0.05, 0.06)), ((0.14 * s, 0.63, -0.90), (0.07, 0.05, 0.06)), ((0.52 * s, 0.63, -0.66), (0.07, 0.05, 0.06)), ((0.14 * s, 0.63, -0.66), (0.07, 0.05, 0.06))], 'Cloth', I('white'), voxel=0.022, faces=300)
    b(p, 0, 0.590, -0.45, 1.40, 0.055, 0.17, 'Cloth', I('white'), 0.02)  # the sheet, turned down
    cols = ('red', 'cream', 'blue', 'gold', 'cream', 'truck', 'red', 'seat')
    for j in range(6):
        z = -0.29 + j * 0.24
        for i in range(6):
            x = -0.60 + 0.24 * i; lift = 0.020 * math.sin(x * 5 + 1) * math.sin(z * 4)
            b(p, x, 0.590 + lift, z, 0.236, 0.060, 0.236, 'Cloth', I(cols[(i * 3 + j * 5) % 8]), 0.018)
        for s in (-1, 1): b(p, 0.728 * s, 0.480, z, 0.030, 0.25, 0.236, 'Cloth', I(cols[(j * 3 + (2 if s > 0 else 5)) % 8]), 0.010)
    return p


def tub():
    """On claws, 1.8 m long; the taps are on its left. Somebody's duck is still in it."""
    p = Piece('Tub'); p.part = 'Tub'; enamel, gold = I('white'), I('gold')
    oval = lambda a, t: 1.0
    p.lathe([(0.0, 0.18), (0.55, 0.19), (0.74, 0.27), (0.84, 0.42), (0.90, 0.62)], 'Paint', I('truck'), size=(0.98, 0.455, 1), seg=44, caps=False, wave=oval, gloss=0.5)
    p.lathe([(0.875, 0.615), (0.84, 0.44), (0.70, 0.29), (0.0, 0.26)], 'Paint', enamel, size=(0.98, 0.455, 1), seg=44, caps=False, gloss=0.6)
    p.tube([G(0.885 * math.cos(a), 0.635, 0.405 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 45)], 0.034, 'Paint', enamel, seg=8, caps=False, gloss=0.6)
    p.lathe([(0.0, 0.0), (0.855, 0.0)], 'Plain', I('tin'), c=G(0, 0.50, 0), size=(0.98, 0.455, 1), seg=40, caps=False, gloss=0.9)
    for i, (x, z, r) in enumerate(((0.45, 0.10, 0.10), (0.56, 0.02, 0.12), (0.42, -0.08, 0.11), (0.62, 0.13, 0.07), (0.30, 0.02, 0.08), (0.60, -0.10, 0.08), (0.34, 0.16, 0.06))): p.ball(G(x, 0.51 + r * 0.25, z), (r, r, r * 0.8), 'Plain', I('white'), seg=14)  # foam
    for sx in (-1, 1):
        for sz in (-1, 1):
            p.soft([((0.56 * sx, 0.24, 0.23 * sz), (0.64 * sx, 0.12, 0.31 * sz), 0.060, 0.034), ((0.64 * sx, 0.12, 0.31 * sz), (0.65 * sx, 0.045, 0.32 * sz), 0.034, 0.045)] + [((0.65 * sx, 0.035, 0.32 * sz), ((0.65 + 0.06 * k) * sx, 0.020, (0.32 + 0.07 - 0.02 * abs(k)) * sz), 0.026, 0.020) for k in (-1, 0, 1)], 'Metal', gold, voxel=0.013, faces=260)
    for s in (-1, 1): p.tube([G(-0.93, 0.0, 0.07 * s), G(-0.93, 0.66, 0.07 * s), G(-0.86, 0.72, 0.07 * s)], 0.017, 'Metal', gold, seg=8, smooth_path=2); p.lathe([(0.0, 0.0), (0.018, 0.0), (0.018, 0.05)], 'Metal', gold, c=G(-0.86, 0.72, 0.07 * s), seg=8); [p.box(G(-0.86, 0.775, 0.07 * s), (0.085, 0.018, 0.018) if k else (0.018, 0.085, 0.018), 'Metal', gold, bevel=0.005) for k in (0, 1)]; p.ball(G(-0.86, 0.795, 0.07 * s), 0.016, 'Plain', I('red') if s > 0 else I('blue'), seg=8)
    p.tube([G(-0.88, 0.70, 0), G(-0.84, 0.79, 0), G(-0.74, 0.80, 0), G(-0.70, 0.70, 0)], 0.024, 'Metal', gold, seg=10, smooth_path=4)
    p.soft([((-0.12, 0.545, 0.05), (0.085, 0.050, 0.060)), ((-0.21, 0.570, 0.05), (0.030, 0.030, 0.030))], 'Plain', I('straw'), voxel=0.011, faces=200); p.ball(G(-0.055, 0.625, 0.05), 0.044, 'Plain', I('straw'), seg=14); p.soft([((-0.015, 0.615, 0.05), (0.030, 0.012, 0.022))], 'Plain', I('hay'), voxel=0.007, faces=60)
    for s in (-1, 1): p.ball(G(-0.028, 0.637, 0.05 + 0.028 * s), 0.009, 'Plain', I('eye'), seg=6)
    # a towel over the edge
    fold = [(0.300, 0.30), (0.420, 0.40), (0.442, 0.62), (0.432, 0.680), (0.395, 0.690), (0.355, 0.660), (0.340, 0.56)][1:]; w = 0.17; vs = [G(0.10 + dx, y, z + o) for o in (0.012, -0.002) for z, y in fold for dx in (-w, w)]; k = len(fold); f = [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(k - 1)]
    p.mesh(vs[:2 * k], f + [q[::-1] for q in f], 'Cloth', I('red'), smooth=60)
    return p


def freezer():
    """A chest freezer, 2 m wide. It hums. The key is with Father."""
    p = Piece('Freezer'); p.part = 'Freezer'; paint, trim = I('tin'), I('steel')
    b(p, 0, 0.45, 0, 1.96, 0.66, 0.86, 'Paint', paint, 0.03, gloss=0.5); b(p, 0, 0.075, 0, 1.88, 0.11, 0.80, 'Plain', I('eye'), 0.01); b(p, 0, 0.765, 0, 1.94, 0.03, 0.84, 'Plain', I('eye'))
    for s in (-1, 1):
        b(p, 0.492 * s, 0.835, 0, 0.965, 0.115, 0.90, 'Paint', I('white'), 0.035, gloss=0.5); b(p, 0.492 * s, 0.820, 0.455, 0.30, 0.040, 0.035, 'Metal', trim, 0.012); b(p, 0.492 * s, 0.795, 0.462, 0.24, 0.018, 0.012, 'Plain', I('eye'))
        for k in (-1, 1): p.box(G(0.492 * s + 0.36 * k, 0.835, -0.45), (0.10, 0.03, 0.08), 'Metal', trim, bevel=0.008)
        p.soft([((0.99 * s * 0.985, 0.22, 0.30), (0.012, 0.10, 0.08)), ((0.985 * s * 0.985, 0.15, 0.20), (0.012, 0.06, 0.09))], 'Rust', I('rust'), voxel=0.014, faces=120)
    b(p, 0, 0.40, 0.435, 1.97, 0.075, 0.012, 'Paint', I('truck'), 0.004)
    p.text('POLAR', G(-0.52, 0.55, 0.436), 0.20, 'Metal', I('red'), deep=0.010)
    for i in range(5): b(p, 0.66, 0.185 + 0.030 * i, 0.436, 0.42, 0.014, 0.012, 'Plain', I('eye'))
    p.lathe([(0.055, 0.0), (0.050, 0.018), (0.0, 0.020)], 'Metal', trim, c=G(0.80, 0.56, 0.43), rot=(90, 0, 0), seg=18); b(p, 0.80, 0.575, 0.455, 0.012, 0.045, 0.010, 'Plain', I('red'))
    p.ball(G(0.62, 0.56, 0.435), 0.018, 'Glow', '#ff3b22', seg=10)
    for x, y, r in ((-0.90, 0.17, 0.07), (-0.80, 0.14, 0.05), (0.30, 0.145, 0.045), (0.93, 0.70, 0.04)): p.ball(G(x, y, 0.430), (r, 0.006, r * 0.8), 'Rust', I('rust'), seg=12)
    b(p, 0.18, 0.60, 0.437, 0.17, 0.12, 0.006, 'Plain', I('straw'), rot=(0, 5, 0)); p.text('KEEP', G(0.18, 0.612, 0.443), 0.050, 'Plain', I('eye'), deep=0.002); p.text('SHUT', G(0.18, 0.568, 0.443), 0.050, 'Plain', I('eye'), deep=0.002)
    # what's been put down on it
    can(p, -0.70, 0.89, -0.10, 0.55); p.lathe([(0.10, 0), (0.11, 0.02), (0.11, 0.21), (0.10, 0.23), (0, 0.23)], 'Paint', I('red'), c=G(-0.42, 0.89, 0.02), seg=18); p.lathe([(0.112, 0.06), (0.112, 0.17)], 'Paint', I('cream'), c=G(-0.42, 0.89, 0.02), seg=18, caps=False)
    return p


def slab(p, points, thick, mat, col, z=0.0, m=None):
    """A flat shape standing up, seen from the front: its outline in the game's x and y, `thick` deep from z back."""
    n = len(points); area = sum(points[i][0] * points[(i + 1) % n][1] - points[(i + 1) % n][0] * points[i][1] for i in range(n)); points = list(points) if area > 0 else list(points)[::-1]
    vs = [G(x, y, z - d) for d in (0, thick) for x, y in points]; vs = [m @ v for v in vs] if m is not None else vs
    p.mesh(vs, [tuple(range(n)), tuple(reversed(range(n, 2 * n)))] + [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)], mat, col, smooth=1)


def outhouse():
    """1.44 m each way under a tin roof that slopes to the back. Not to be opened."""
    p = Piece('Outhouse'); p.part = 'Outhouse'; w = 0.72; board, frame, paint = I('plank'), I('wood'), I('truck')
    top = lambda z: 2.16 + 0.24 * z / w  # how high the walls are, here
    b(p, 0, 0.05, 0, 1.56, 0.10, 1.56, 'Wood', frame, 0.015); b(p, 0, 1.0, -0.06, 1.30, 1.90, 1.26, 'Plain', I('eye'))
    for s in (-1, 1):
        m = spun(90 * s)
        for i in range(6):
            x0, x1 = -w + 0.24 * i + 0.006, -w + 0.24 * (i + 1) - 0.006  # x along the wall; for the one on the right it runs the other way
            slab(p, [(x0, 0.10), (x1, 0.10), (x1, top(-x1 * s) - 0.01), (x0, top(-x0 * s) - 0.01)], 0.04, 'Wood', board, w, m)
        slab(p, [(-w, 1.05), (w, 1.05), (w, 1.19), (-w, 1.19)], 0.03, 'Wood', frame, w + 0.028, m)
        for z in (-1, 1): b(p, (w - 0.005) * s, top(z * w) / 2 + 0.05, (w - 0.005) * z, 0.13, top(z * w) - 0.10, 0.13, 'Wood', frame, 0.012)
    for i in range(6): slab(p, [(-w + 0.24 * i + 0.006, 0.10), (-w + 0.24 * i + 0.234, 0.10), (-w + 0.24 * i + 0.234, top(-w)), (-w + 0.24 * i + 0.006, top(-w))], 0.04, 'Wood', board, w, spun(180))
    for x in (-1, 1): b(p, 0.61 * x, 1.18, w - 0.01, 0.10, 2.14, 0.06, 'Wood', frame, 0.01)
    b(p, 0, 2.23, w - 0.01, 1.32, 0.26, 0.06, 'Wood', frame, 0.01)
    for i in range(4): b(p, -0.414 + 0.276 * i, 1.10, w - 0.005, 0.268, 1.96, 0.045, 'Paint', paint, 0.010)  # the door
    for y in (0.38, 1.74): b(p, 0, y, w + 0.025, 1.08, 0.13, 0.030, 'Paint', I('teal'), 0.008)
    for y in (0.38, 1.74): b(p, -0.50, y, w + 0.045, 0.22, 0.05, 0.014, 'Metal', I('iron'), 0.004)
    moon = [(0.15 * math.cos(a), 0.15 * math.sin(a)) for a in np.linspace(math.radians(60), math.radians(300), 14)] + [(0.062 + 0.115 * math.cos(a), 0.115 * math.sin(a)) for a in np.linspace(math.radians(280), math.radians(80), 12)]
    n = len(moon); p.mesh([G(x, 1.42 + y, w + 0.020) for x, y in moon], [tuple(range(n)), tuple(reversed(range(n)))], 'Plain', I('eye'), smooth=1)
    p.tube([G(0.44, 1.12, w + 0.02), G(0.44, 1.10, w + 0.075), G(0.44, 0.94, w + 0.075), G(0.44, 0.92, w + 0.02)], 0.013, 'Metal', I('gold'), seg=7, smooth_path=2)
    # its roof: waves in a sheet, both sides of it
    n = 60; wave = lambda x: 0.022 * math.sin(x * 2 * math.pi / 0.16); xs = [-0.90 + 1.80 * i / n for i in range(n + 1)]; vs = [G(x, top(z) + 0.055 + wave(x) + o, z) for o in (0.012, -0.012) for z in (-0.95, 1.02) for x in xs]; k = n + 1
    f = [(i, i + 1, i + 1 + k, i + k) for i in range(n)]; f = f + [tuple(2 * k + v for v in q[::-1]) for q in f] + [(i, i + 2 * k, i + 1 + 2 * k, i + 1) for i in range(n)] + [(i + k + 1, i + 1 + 3 * k, i + 3 * k, i + k) for i in range(n)]
    p.mesh(vs, [q[::-1] for q in f], 'Tin', I('tin'), smooth=40)
    p.lathe([(0.055, -0.1), (0.055, 0.42), (0.10, 0.43), (0.0, 0.52)], 'Tin', I('steel'), c=G(-0.45, top(-0.5), -0.5), seg=14, caps=False)  # and a pipe for the smell
    return p


def truck():
    """A farm pickup that was new in 1951. Faces -y, stands about 5 m long."""
    p = Piece('Truck'); p.part = 'Truck'
    body = lambda v: mix(mix('#3f6d73', '#7c4a30', 1.1 * max(0, rough(v, 0.5, 7) - 0.10)), '#5a4a38', 0.55 * max(0, 0.75 - v.z))
    dark = '#25282b'
    # cab: rounded squares, one on top of the other
    cab = [(0.97, 0.46), (1.0, 0.62), (1.02, 0.95), (1.0, 1.14), (0.96, 1.20), (0.85, 1.54), (0.79, 1.64), (0.66, 1.705), (0.40, 1.74), (0.0, 1.75)]
    square = lambda a, t: (abs(math.cos(a)) ** 5 + abs(math.sin(a)) ** 5) ** -0.2
    CW, CD, CZ = 0.80, 0.62, 0.22
    p.lathe(cab, 'Paint', body, c=G(0, 0, CZ), size=(CW, CD, 1), wave=square, seg=48, caps=False, smooth=30, gloss=0.45)
    def on(x, y, z=None, out=0.008):  # a spot on the cab: x and y given, front; or y and z, side (x is which)
        f = next(ra + (rb - ra) * (y - ya) / (yb - ya) for (ra, ya), (rb, yb) in zip(cab, cab[1:]) if ya <= y <= yb)
        return G(x, y, CZ + (CD * f + out)) if z is None else G(x * (CW * f + out), y, z)
    # bonnet and nose
    p.soft([((0, 1.00, 1.1), (0, 0.98, 2.05), 0.36, 0.33), ((0, 0.86, 1.6), (0.42, 0.26, 0.86)), ((0, 0.98, 2.1), (0.36, 0.28, 0.2))], 'Paint', body, voxel=0.035, faces=1200, smooth=3, gloss=0.45)
    # mudguards
    for s in (-1, 1):
        p.soft([((0.74 * s, 0.68, 1.15), (0.76 * s, 0.84, 1.62), 0.17, 0.20), ((0.76 * s, 0.84, 1.62), (0.74 * s, 0.62, 2.12), 0.20, 0.17), ((0.80 * s, 0.42, 0.75), (0.78 * s, 0.60, 1.12), 0.09, 0.15)], 'Paint', body, voxel=0.032, faces=700, smooth=3, gloss=0.45)
        p.soft([((0.86 * s, 0.62, -1.95), (0.88 * s, 0.86, -1.5), 0.10, 0.13), ((0.88 * s, 0.86, -1.5), (0.86 * s, 0.62, -1.05), 0.13, 0.10)], 'Paint', body, voxel=0.032, faces=500, smooth=3, gloss=0.45)
        b(p, 0.86 * s, 0.42, -0.05, 0.28, 0.06, 1.95, 'Paint', '#2f4a4d', 0.015)
        # headlamps
        p.lathe([(0.0, 0.0), (0.09, 0.03), (0.125, 0.14), (0.13, 0.20), (0.115, 0.21)], 'Paint', body, c=G(0.66 * s, 1.00, 1.98), rot=(90, 0, 0), seg=16, caps=False, gloss=0.5)
        p.lathe([(0.114, 0.0), (0.09, 0.022), (0.0, 0.035)], 'Glass', '#cfd0bd', c=G(0.66 * s, 1.00, 2.185), rot=(90, 0, 0), seg=16, caps=False)
        p.ring(G(0.66 * s, 1.0, 2.185), 0.12, 0.012, 'Metal', STEEL, rot=(90, 0, 0), seg=16, sides=5)
        for z in (1.62, -1.5):
            wheel(p, 0.74 * s, 0.38, z, 0.38, 0.2, s)
        # side windows, handles, mirror
        p.mesh([on(s, 1.22, 0.60), on(s, 1.22, -0.10), on(s, 1.52, -0.06), on(s, 1.52, 0.46)], [(0, 1, 2, 3), (3, 2, 1, 0)], 'Glass', '#26343a', smooth=1)
        p.tube([on(s, y, z, 0.006) for y, z in ((1.19, 0.63), (1.19, -0.13), (1.545, -0.09), (1.545, 0.48), (1.19, 0.63))], 0.012, 'Paint', '#2f5257', seg=5)
        p.tube([on(s, y, z, 0.002) for y, z in ((1.12, 0.66), (0.64, 0.66), (0.60, -0.14), (1.12, -0.16))], 0.006, 'Plain', '#1b2a2c', seg=4)
        b(p, 0.835 * s, 1.05, -0.04, 0.03, 0.03, 0.13, 'Metal', STEEL, 0.006)
        rod(p, (0.76 * s, 1.20, 0.68), (0.93 * s, 1.34, 0.74), 0.010, 'Metal', STEEL, seg=5); p.lathe([(0.0, 0.0), (0.075, 0.004), (0.075, 0.018), (0.0, 0.022)], 'Metal', STEEL, c=G(0.95 * s, 1.36, 0.74), rot=(-90, 0, 0), seg=12)
        # the sides of the bed
        for y in (0.78, 0.94, 1.10):
            plank(p, 'Paint', body, (0.74 * s, y - 0.065, -2.42), (0, 0, 2.05), (0, 0.15, 0), (0.035 * s, 0, 0), 5)
        for z in (-2.35, -1.75, -1.1, -0.45):
            b(p, 0.785 * s, 0.94, z, 0.03, 0.48, 0.06, 'Paint', '#2f5257', 0.008)
        # between the guards and the bonnet
        p.soft([((0.50 * s, 0.70, 1.00), (0.50 * s, 0.72, 2.08), 0.22, 0.20)], 'Paint', body, voxel=0.04, faces=260, smooth=3, gloss=0.45)
        p.soft([((0.80 * s, 0.44, 0.85), (0.80 * s, 0.44, -0.95), 0.075, 0.075)], 'Paint', '#2f4a4d', voxel=0.035, faces=160, smooth=3)
    # windscreen, back window, roof visor
    for q in (-1, 1):
        z = [on(0, y).y for y in (1.22, 1.52)]
        p.mesh([Vector((-x * 1.0, z[i], y)) for x, y, i in ((0.02 * q, 1.22, 0), (0.60 * q, 1.22, 0), (0.55 * q, 1.52, 1), (0.02 * q, 1.52, 1))], [(0, 1, 2, 3), (3, 2, 1, 0)], 'Glass', '#2a3a40', smooth=1)
    p.tube([on(x, y) for x, y in ((-0.63, 1.195), (0.63, 1.195), (0.57, 1.55), (-0.57, 1.55), (-0.63, 1.195))], 0.013, 'Paint', '#2f5257', seg=5); p.tube([on(0, 1.195), on(0, 1.55)], 0.013, 'Paint', '#2f5257', seg=5)
    back = lambda x, y: Vector((-x, -(2 * CZ + on(0, y).y), y))
    p.mesh([back(-0.36, 1.26), back(0.36, 1.26), back(0.34, 1.50), back(-0.34, 1.50)], [(0, 1, 2, 3), (3, 2, 1, 0)], 'Glass', '#1d272b', smooth=1)
    # grille and bumper
    b(p, 0, 0.88, 2.26, 0.66, 0.40, 0.06, 'Plain', '#15181a', 0.02)
    for i in range(5):
        b(p, 0, 0.74 + i * 0.075, 2.295, 0.70 - 0.02 * abs(i - 2), 0.028, 0.03, 'Metal', '#8f959a', 0.008)
    p.tube([G(-0.92, 0.55, 2.24), G(-0.6, 0.55, 2.36), G(0.6, 0.55, 2.36), G(0.92, 0.55, 2.24)], 0.055, 'Metal', '#868c90', seg=8, smooth_path=2)
    b(p, 0, 0.60, 2.44, 0.30, 0.13, 0.01, 'Paint', '#c9c08c', 0.004)
    # frame, floor, tailgate
    for s in (-1, 1):
        b(p, 0.36 * s, 0.48, 0, 0.09, 0.12, 4.5, 'Rust', '#3b2f28')
    b(p, 0, 0.72, -1.42, 1.48, 0.05, 2.1, 'Wood', '#6b5a48'); b(p, 0, 0.92, -2.44, 1.5, 0.44, 0.045, 'Paint', '#3f6d73', 0.01); b(p, 0, 0.92, -0.38, 1.5, 0.5, 0.045, 'Paint', '#355d62', 0.01)
    p.box(G(0, 0.38, 1.62), (1.4, 0.10, 0.10), 'Rust', '#3b2f28'); p.box(G(0, 0.38, -1.5), (1.4, 0.10, 0.10), 'Rust', '#3b2f28')
    for s in (-1, 1):
        b(p, 0.82 * s, 0.70, -2.42, 0.08, 0.12, 0.06, 'Plain', '#7e1d18', 0.02)
    # its load: a spare wheel, a milk can, some straw
    p.lathe([(0.12, 0.0), (0.34, 0.0), (0.38, 0.06), (0.38, 0.13), (0.34, 0.19), (0.12, 0.19)], 'Plain', dark, c=G(-0.25, 0.75, -1.9), seg=20, rot=(4, 8, 0), gloss=0.15)
    can(p, 0.45, 0.745, -0.8); straw(p, [((-0.6 + 1.2 * chance(i, 1), 0.75, -2.3 + 1.8 * chance(i, 2)), (0, 0.4, 0)) for i in range(60)], long=0.25)
    return p


def wheel(p, x, y, z, r, wide, s, hub='#a9a48c'):
    p.lathe([(r * 0.62, -wide / 2), (r * 0.92, -wide / 2), (r, -wide * 0.32), (r, wide * 0.32), (r * 0.92, wide / 2), (r * 0.62, wide / 2)], 'Plain', lambda v: mix('#1e2022', '#5a4a38', 0.35 * max(0, rough(v, 0.12, 5))), c=G(x, y, z), rot=(0, 90, 0), seg=22, caps=False, gloss=0.12)
    p.lathe([(r * 0.62, wide * 0.44), (r * 0.5, wide * 0.10), (r * 0.26, wide * 0.18), (r * 0.2, wide * 0.32), (0.0, wide * 0.30)], 'Paint', hub, c=G(x, y, z), rot=(0, -90 if s > 0 else 90, 0), seg=18, caps=False, gloss=0.4)
    p.lathe([(r * 0.62, 0.0), (0.0, -0.01)], 'Plain', '#17191b', c=G(x - s * wide * 0.1, y, z), rot=(0, 90 if s > 0 else -90, 0), seg=14, caps=False)


def can(p, x, y, z, k=1.0):
    p.lathe([(0.15, 0.0), (0.155, 0.02), (0.155, 0.34), (0.09, 0.44), (0.085, 0.52), (0.11, 0.53), (0.11, 0.56), (0.03, 0.59), (0.0, 0.60)], 'Metal', '#8d949a', c=G(x, y, z), size=k, seg=16)
    for s in (-1, 1):
        p.ring(G(x + 0.15 * s * k, y + 0.40 * k, z), 0.045 * k, 0.010, 'Metal', '#777e84', seg=10, sides=5, rot=(90, 0, 0))


def kennel():
    """Buster's. He's under the porch, and has been since the lights came."""
    p = Piece('Kennel'); p.part = 'Kennel'; red, white, dark = I('red'), I('white'), I('eye')
    w, d, wall, peak = 0.55, 0.68, 0.62, 1.06; roof = lambda x: 0.06 + wall + (peak - wall) * (1 - abs(x) / w)
    b(p, 0, 0.035, 0, 1.18, 0.07, 1.44, 'Wood', I('wood'), 0.012); b(p, 0, 0.36, -0.10, 1.00, 0.60, 1.04, 'Plain', dark)
    for s in (-1, 1):
        for i in range(4): b(p, (w - 0.015) * s, 0.140 + 0.143 * i, 0, 0.035, 0.138, 2 * d, 'Paint', red, 0.006)
        for z in (-1, 1): b(p, (w - 0.008) * s, 0.345, (d - 0.008) * z, 0.09, 0.55, 0.09, 'Paint', white, 0.010)
    slab(p, [(-w, 0.07), (w, 0.07), (w, roof(w)), (0, roof(0)), (-w, roof(w))], 0.03, 'Paint', red, d, spun(180))
    arch = [(0.27, 0.07), (0.27, 0.42)] + [(0.27 * math.cos(a), 0.42 + 0.21 * math.sin(a)) for a in np.linspace(0.15, math.pi - 0.15, 13)] + [(-0.27, 0.42), (-0.27, 0.07)]
    half = lambda s: [(w * s, 0.07), (w * s, roof(w)), (0, roof(0)), (0, 0.63)] + [(x * 1, y) for x, y in (arch[:9][::-1] if s > 0 else arch[8:])]
    for s in (-1, 1): slab(p, half(s), 0.03, 'Paint', red, d)
    p.tube([G(x, y, d + 0.012) for x, y in arch], 0.030, 'Paint', white, seg=7)
    for s in (-1, 1):  # shingles, each row over the one below
        for i in range(5):
            t0, t1 = i / 5, (i + 1.18) / 5; q = lambda t, up, z: G(s * (w + 0.13) * (1 - t), 0.565 + 0.60 * t + up, z)
            z0, z1 = -d - 0.10, d + 0.13; vs = [q(t0, 0.055, z0), q(t0, 0.055, z1), q(min(t1, 1.0), 0.020, z1), q(min(t1, 1.0), 0.020, z0), q(t0, 0.0, z0), q(t0, 0.0, z1), q(min(t1, 1.0), -0.01, z1), q(min(t1, 1.0), -0.01, z0)]
            f = [(0, 1, 2, 3), (7, 6, 5, 4), (4, 5, 1, 0), (5, 6, 2, 1), (6, 7, 3, 2), (7, 4, 0, 3)]; p.mesh(vs, f if s < 0 else [k[::-1] for k in f], 'Wood', I('iron'), smooth=1)
        p.tube([G((w + 0.13) * s, 0.585, d + 0.15), G(0, 1.185, d + 0.15)], 0.032, 'Paint', white, seg=6)
    p.tube([G(0, 1.195, -d - 0.12), G(0, 1.195, d + 0.16)], 0.036, 'Wood', I('maroon'), seg=8)
    b(p, 0, 0.80, d + 0.030, 0.46, 0.15, 0.025, 'Wood', I('cream'), 0.010); p.text('BUSTER', G(0, 0.80, d + 0.044), 0.105, 'Paint', dark, deep=0.004)
    # his bowl, and what he was at
    p.lathe([(0.0, 0.015), (0.12, 0.015), (0.155, 0.0), (0.125, 0.10), (0.105, 0.10), (0.095, 0.05), (0.0, 0.045)], 'Metal', I('blue'), c=G(0.72, 0.0, 0.80), seg=20, caps=False); p.lathe([(0.098, 0.0), (0, 0.004)], 'Plain', I('leather'), c=G(0.72, 0.062, 0.80), seg=16, caps=False)
    p.soft([((-0.62, 0.035, 0.90), (-0.40, 0.035, 0.98), 0.024, 0.024)] + [((x + dx, 0.036, z + dz), 0.036) for x, z in ((-0.64, 0.89), (-0.38, 0.99)) for dx, dz in ((0.012, -0.030), (-0.012, 0.030))], 'Plain', white, voxel=0.011, faces=200)
    return p


def bale(p, m, tint=1.0):
    """A round one lying down, 1.2 m across and 1.25 long, rolled up tight; its ends look along z."""
    q = Piece('q'); q.part = 'Bale'; r, l = 0.60, 0.62; wob = lambda a, t: 1 + 0.012 * math.sin(a * 9 + 1) + 0.010 * math.sin(a * 23)
    q.lathe([(r * 0.93, -l), (r, -l + 0.05), (r * 1.01, -0.2), (r * 0.995, 0.1), (r, l - 0.05), (r * 0.93, l)], 'Hay', I('hay'), c=G(0, r, 0), rot=(90, 0, 0), seg=30, caps=False, wave=wob)
    for s in (-1, 1):
        q.lathe([(r * 0.94, 0.0), (r * 0.6, 0.02), (0.0, 0.03)], 'Hay', I('straw'), c=G(0, r, l * s), rot=(90 if s > 0 else -90, 0, 0), seg=30, caps=False)
        q.tube([G(k * math.cos(a), r + k * math.sin(a), (l + 0.030 - 0.026 * k / r) * s) for i in range(64) for a in [i * 0.30 + tint * 7] for k in [0.05 + 0.48 * i / 63]], 0.010, 'Hay', I('gunwood'), seg=5)
        q.ring(G(0, r, 0.26 * s), r * 1.012, 0.014, 'Cloth', I('leather'), rot=(90, 0, 0), seg=30, sides=5)
    p.merge(q, m if m is not None else Matrix.Identity(4), part=p.part)


def stack():
    """Round bales, three below and one on top."""
    p = Piece('Stack'); p.part = 'Stack'
    k = 1.06
    bale(p, G_at(-0.66, 0, -0.68, 0, k)); bale(p, G_at(0.68, 0, -0.64, 90, k), 0.92); bale(p, G_at(-0.64, 0, 0.68, 90, k), 0.95); bale(p, G_at(0.66, 0, 0.66, 0, k), 1.04)
    bale(p, G_at(0.05, 0.98, 0.0, 35, 0.9), 1.05)
    tuft(p, [((-1.25 + 2.5 * chance(i, 1), 0.02, -1.25 + 2.5 * chance(i, 2)), (0, 0.6, 0)) for i in range(26)] + [((x, 1.18, z), (x, 0.5, z)) for x, z in ((-0.9, 0.5), (0.9, 0.4), (0.2, 1.1), (-0.5, -1.0), (1.0, -0.6))])
    return p


def G_at(x, y, z, turn, k=1.0):
    return Matrix.Translation(G(x, y, z)) @ spun(turn) @ kit.scale(k)


HIDEOUTS = (hay, crate, wardrobe, bed, tub, freezer, outhouse, truck, kennel, stack)


# ---------------------------------------------------------------- the rest

def silo(p, m):
    q = Piece('q')
    stave = lambda v: mix('#8f9192', '#5d5a52', 0.4 + 0.9 * rough(v, 1.2, 4) + 0.5 * max(0, 1 - v.z / 1.0))
    q.lathe([(2.45, i * 0.75) for i in range(13)], 'Stone', stave, seg=36, caps=False)
    for i in range(16):
        q.ring((0, 0, 0.35 + i * 0.56), 2.47, 0.025, 'Rust', '#5b4a40', seg=36, sides=5)
    q.lathe([(2.6, 8.9), (2.6, 9.05), (2.35, 9.9), (1.7, 10.7), (0.8, 11.2), (0.0, 11.35)], 'Tin', lambda v: mix('#8a949a', '#7a4a33', 0.8 * max(0, rough(v, 0.8, 9))), seg=24, caps=False, smooth=20)
    q.lathe([(0.35, 11.2), (0.35, 11.5), (0.5, 11.52), (0.0, 11.8)], 'Tin', '#7b858b', seg=12)
    # ladder in its cage, and the chute
    for s in (-0.22, 0.22):
        beam(q, (s, 0.3, 2.62), (s, 9.4, 2.62), 0.04, 0.05, IRON, 'Metal', up=(0, 0, 1), cuts=4)
    for i in range(28):
        rod(q, (-0.22, 0.6 + i * 0.32, 2.62), (0.22, 0.6 + i * 0.32, 2.62), 0.014, 'Metal', IRON, seg=5)
    for i in range(6):
        q.ring(G(0, 3.0 + i * 1.2, 2.62), 0.38, 0.015, 'Metal', IRON, seg=16, sides=4)
    plank(q, 'Tin', '#7b858b', (-1.2, 0, 2.05), (0, 8.9, 0), (0.75, 0, 0), (0, 0, 0.55), 8)
    q.bake(rays=14, reach=1.2, strong=0.6); p.merge(q, m)


def pump(p, m):
    """The wind pump: a tower and its trough. The wheel is a model of its own, since it turns."""
    q = Piece('q')
    top = 7.6
    for sx in (-1, 1):
        for sz in (-1, 1):
            beam(q, (0.62 * sx, 0, 0.62 * sz), (0.12 * sx, top, 0.12 * sz), 0.08, 0.08, '#6b6459', 'Rust', up=(sx, 0, -sz), cuts=8)
    for i in range(6):
        y0, y1 = i * top / 6, (i + 1) * top / 6
        r0, r1 = 0.62 - 0.5 * y0 / top, 0.62 - 0.5 * y1 / top
        for (ax, az), (bx, bz) in (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1))):
            beam(q, (ax * r0, y0, az * r0), (bx * r1, y1, bz * r1), 0.025, 0.04, '#6b6459', 'Rust'); beam(q, (ax * r1, y1, az * r1), (bx * r1, y1, bz * r1), 0.04, 0.05, '#6b6459', 'Rust')
    rod(q, (0, 0.2, 0), (0, top, 0), 0.03, 'Metal', IRON, seg=6); b(q, 0, top + 0.12, 0, 0.3, 0.28, 0.5, 'Metal', '#5e6a6e', 0.04)
    q.lathe([(0.16, 0.0), (0.16, 0.25), (0.07, 0.35), (0.06, 0.95), (0.09, 1.0), (0.09, 1.1), (0.0, 1.15)], 'Rust', '#4d5b4c', seg=14); q.tube([G(0, 0.85, 0), G(0, 0.9, 0.3), G(0, 0.72, 0.42)], 0.04, 'Rust', '#4d5b4c', seg=8, smooth_path=3)
    q.bake(rays=14, reach=0.6, strong=0.6); p.merge(q, m)


def fan():
    """The wheel of the wind pump with its tail. Turns round its own middle; faces -y."""
    p = Piece('Fan'); p.part = 'Fan'
    n = 16
    for i in range(n):
        a = 2 * math.pi * i / n
        d, s = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        q = [d * 0.42 - s * 0.05, d * 1.2 - s * 0.14, d * 1.2 + s * 0.14 + Vector((0, 0, 0.13)), d * 0.42 + s * 0.05 + Vector((0, 0, 0.06))]
        col = lambda v, i=i: mix(shade_of('#a9b0b2', i, 2, spread=0.25), '#7a4a33', 0.8 * max(0, rough(v, 0.3, i)))
        p.mesh([G(*v) for v in q], [(0, 1, 2, 3), (3, 2, 1, 0)], 'Tin', col, smooth=1, gloss=0.3)
        rod(p, (0, 0, 0), tuple(d * 1.18), 0.012, 'Metal', IRON, seg=4)
    for r in (0.45, 1.05):
        p.ring((0, 0, 0), r, 0.014, 'Metal', IRON, seg=24, sides=4, rot=(90, 0, 0))
    p.lathe([(0.0, -0.08), (0.09, -0.06), (0.09, 0.06), (0.0, 0.08)], 'Metal', IRON, rot=(90, 0, 0), seg=10)
    p.part = 'Tail'
    rod(p, (0, 0, -0.1), (0, 0.05, -1.7), 0.02, 'Metal', IRON, seg=5)
    p.mesh([G(0.006 * s, y, z) for s in (1, -1) for y, z in ((-0.22, -1.15), (0.28, -1.15), (0.46, -2.0), (-0.36, -2.0))], [(0, 1, 2, 3), (7, 6, 5, 4)], 'Paint', lambda v: kit.rgb('#9d3a2c' if v.y > 1.45 else '#c9c3b2'), smooth=1)
    return p


def well(p, m):
    q = Piece('q'); stored('Custom Story Maker/Well', {'Cobble': M('Stone', '#84817a'), 'Shingles': M('Wood', '#5c4a3f'), 'Water': M('Glass', '#16222a')}, into=q); q.bake(rays=16, reach=0.7, strong=0.8); p.merge(q, m)


def tree(seed=1, tall=7.2):
    """An old oak. The leaves are little leaves, turned as if they covered a ball: that lights them softly."""
    p = Piece('Tree')
    bark = lambda v: mix('#5b4a3a', '#3b3027', 0.4 + 0.9 * rough(v, 0.25, seed))
    ends = []

    def grow(a, way, r, l, level, n):
        pts, w = [Vector(a)], Vector(way).normalized()
        for i in range(4):
            w = (w + Vector((chance(seed, n, i, 1) - 0.5, chance(seed, n, i, 2) - 0.35, chance(seed, n, i, 3) - 0.5)) * (0.35 + 0.15 * level)).normalized()
            pts.append(pts[-1] + w * l / 4)
        p.tube([G(*q) for q in pts], [r * (1 - 0.13 * i) for i in range(5)], 'Wood', bark, seg=9 if level == 0 else 6 if level == 1 else 4, caps=False)
        if level >= 2:
            ends.append((pts[-1], l)); ends.append((pts[2], l * 0.8))
            if level == 3:
                return
        kids = (5, 3, 2)[level] if level < 3 else 0
        for k in range(kids):
            t = 0.55 + 0.45 * (k + 1) / kids if level == 0 else 0.45 + 0.55 * (k + 1) / kids
            i = min(3, int(t * 4)); q = pts[i].lerp(pts[i + 1], t * 4 - i) if i < 4 else pts[4]
            a_ = 2 * math.pi * (k / kids + chance(seed, n, k, 5) * 0.6) + n
            out = Vector((math.cos(a_), 0.35 + 0.5 * chance(seed, n, k, 6), math.sin(a_)))
            grow(q, (w * 0.55 + out * 0.8), r * (0.52 - 0.04 * level), l * (0.62 + 0.1 * chance(seed, n, k, 7)), level + 1, n * 7 + k + 1)

    grow((0, -0.1, 0), (0.05, 1, 0.02), 0.36, tall * 0.42, 0, 1)
    for k in range(5):
        a = 2 * math.pi * k / 5 + 0.4
        p.tube([G(0.15 * math.cos(a), 0.55, 0.15 * math.sin(a)), G(0.42 * math.cos(a), 0.12, 0.42 * math.sin(a)), G(0.8 * math.cos(a), -0.08, 0.8 * math.sin(a))], [0.16, 0.13, 0.05], 'Wood', bark, seg=6, smooth_path=2)
    mid = Vector((0, tall * 0.68, 0))
    vs, fs, cs = [], [], []
    per = max(6, 2300 // max(1, len(ends)))
    for n, (e, l) in enumerate(ends):
        for i in range(per):
            d = Vector((chance(n, i, 1) - 0.5, (chance(n, i, 2) - 0.45) * 0.8, chance(n, i, 3) - 0.5)) * 2.0
            q = e + d
            w = Vector((chance(n, i, 4) - 0.5, chance(n, i, 5) - 0.7, chance(n, i, 6) - 0.5)).normalized()
            s = w.cross(Vector((0.2, 1, 0.3))).normalized()
            k = 0.18 + 0.13 * chance(n, i, 7)
            j = len(vs)
            vs += [q, q + w * k + s * k * 0.55, q + w * k * 2.1, q + w * k - s * k * 0.55]
            fs += [(j, j + 1, j + 2, j + 3), (j + 3, j + 2, j + 1, j)]
    col = lambda v: mix('#3d5230', '#66753c', 0.4 + 0.5 * rough(v, 1.1, seed) + 0.5 * chance(round(v.x * 5), round(v.y * 5), round(v.z * 5)) - 0.2)
    p.mesh([G(*v) for v in vs], fs, 'Leaf', col, smooth=1)
    p.bake(rays=8, reach=1.6, strong=0.75, floor=0.25)
    return p


def tractor(p, m):
    q = Piece('q')
    red = lambda v: mix(mix('#a5392a', '#6d3b2a', 1.0 * max(0, rough(v, 0.35, 4) - 0.05)), '#5a4a38', 0.4 * max(0, 0.8 - v.z))
    b(q, 0, 0.92, 0.75, 0.52, 0.52, 1.35, 'Paint', red, 0.09, gloss=0.45); b(q, 0, 0.72, 0.62, 0.34, 0.34, 1.5, 'Metal', '#3a3d40', 0.03)
    b(q, 0, 0.92, 1.45, 0.48, 0.60, 0.05, 'Paint', '#2a2c2e', 0.02)
    for i in range(7):
        b(q, -0.18 + i * 0.06, 0.92, 1.48, 0.018, 0.54, 0.02, 'Metal', '#8f959a')
    b(q, 0, 0.66, -0.35, 0.44, 0.44, 0.9, 'Metal', '#3a3d40', 0.05); q.box(G(0, 0.72, -0.72), (1.3, 0.22, 0.22), 'Metal', '#3a3d40', bevel=0.04)
    for s in (-1, 1):
        big(q, 0.70 * s, 0.72, -0.72, 0.72, 0.32, s)
        wheel(q, 0.52 * s, 0.34, 1.25, 0.34, 0.16, s, '#c9b36a')
        q.soft([((0.66 * s, 1.30, -1.2), (0.66 * s, 1.52, -0.72), 0.10, 0.10), ((0.66 * s, 1.52, -0.72), (0.66 * s, 1.28, -0.22), 0.10, 0.09)], 'Paint', red, voxel=0.04, faces=260, gloss=0.4)
        q.lathe([(0.0, 0.0), (0.07, 0.03), (0.09, 0.10)], 'Metal', '#6d7378', c=G(0.34 * s, 1.18, 1.15), rot=(90, 0, 0), seg=12, caps=False); q.lathe([(0.088, 0.0), (0.0, 0.02)], 'Glass', '#d6d2b2', c=G(0.34 * s, 1.18, 1.25), rot=(90, 0, 0), seg=12, caps=False)
    q.box(G(0, 0.36, 1.25), (0.95, 0.07, 0.09), 'Metal', '#3a3d40')
    rod(q, (0.0, 1.0, 0.2), (0.0, 1.42, -0.16), 0.022, 'Metal', IRON, seg=6); q.ring(G(0, 1.44, -0.18), 0.19, 0.017, 'Plain', '#1b1c1e', seg=20, sides=6, rot=(-38, 0, 0))
    rod(q, (0.16, 1.16, 0.95), (0.16, 1.92, 0.95), 0.035, 'Rust', '#4a3a30', seg=8); q.lathe([(0.02, 0), (0.045, 0.02), (0.02, 0.05)], 'Rust', '#4a3a30', c=G(0.16, 1.9, 0.95), seg=8)
    q.soft([((0, 1.02, -0.62), (0.22, 0.05, 0.2)), ((0, 1.16, -0.80), (0.20, 0.14, 0.05))], 'Metal', '#53585c', voxel=0.025, faces=260); rod(q, (0, 0.8, -0.55), (0, 1.0, -0.62), 0.04, 'Metal', IRON)
    q.bake(rays=18, reach=0.6, strong=0.8); p.merge(q, m)


def big(q, x, y, z, r, wide, s):
    wheel(q, x, y, z, r, wide, s, '#c9b36a')
    for i in range(20):
        for k in (-1, 1):
            a = 2 * math.pi * (i + (0.5 if k > 0 else 0)) / 20
            q.box((0, 0, 0), (wide * 0.52, 0.06, 0.05), 'Plain', '#242628', m=None) if False else None
            c, d = math.cos(a), math.sin(a)
            u = Vector((k * wide * 0.25, d * r, c * r))
            q.mesh([G(x + u.x + dx * wide * 0.24, y + (r + h) * math.sin(a + da + 0.16 * dx * k), z + (r + h) * math.cos(a + da + 0.16 * dx * k)) for h in (-0.01, 0.045) for da, dx in ((-0.04, -1), (0.04, -1), (0.04, 1), (-0.04, 1))],
                   [(4, 5, 6, 7), (7, 6, 5, 4), (0, 1, 5, 4), (4, 5, 1, 0), (2, 3, 7, 6), (6, 7, 3, 2)], 'Plain', '#242628', smooth=1, gloss=0.12)


def sofa(p, m):
    q = Piece('q'); stored('Hotel Game/Sofa', {'VelvetCoral': M('Cloth', '#7f4a3c'), 'Cushion': M('Cloth', '#cbbd9d'), 'VelvetMustard': M('Cloth', '#b08a3c'), 'Brass': M('Wood', '#4a3527')}, into=q); q.bake(rays=16, reach=0.4, strong=0.8); p.merge(q, m)


def table(p, m):
    q = Piece('q')
    for i in range(5):
        plank(q, 'Wood', shade_of('#7b5f45', i, 1, spread=0.25), (-0.8, 0.72, -0.52 + i * 0.208), (1.6, 0, 0), (0, 0, 0.2), (0, 0.035, 0), 4, gloss=0.35)
    for sx in (-1, 1):
        for sz in (-1, 1):
            beam(q, (0.70 * sx, 0, 0.42 * sz), (0.70 * sx, 0.72, 0.42 * sz), 0.07, 0.07, '#5a4433', up=(1, 0, 0), cuts=2)
    b(q, 0, 0.66, 0, 1.4, 0.09, 0.86, 'Wood', '#5a4433')
    for x, z, t in ((-0.3, 0.5, 200), (0.95, 0.05, 95)):
        stored('Forest Horror/Kitchen chair', {'Phantom worn': M('Paint', '#6f7a66'), 'Phantom wood': M('Wood', '#5a4433')}, G_at(x, 0, z + 0.1 if x < 0 else z, t), into=q)
    # supper, left standing
    for x, z in ((-0.35, 0.22), (0.45, 0.05)):
        q.lathe([(0.0, 0.0), (0.09, 0.004), (0.13, 0.02), (0.125, 0.024), (0.085, 0.010), (0.0, 0.008)], 'Plain', '#d6d2c2', c=G(x, 0.755, z), seg=18, gloss=0.7)
        q.lathe([(0.035, 0), (0.038, 0.09), (0.034, 0.09), (0.03, 0.01)], 'Plain', '#8d4a3a', c=G(x + 0.2, 0.755, z - 0.12), seg=12, caps=False, gloss=0.6)
    q.lathe([(0.055, 0.0), (0.06, 0.02), (0.06, 0.16), (0.022, 0.23), (0.022, 0.29), (0.0, 0.29)], 'Glass', '#39503a', c=G(0.05, 0.755, -0.12), seg=14)
    q.bake(rays=16, reach=0.4, strong=0.8); p.merge(q, m)


def simple(path, looks, reach=0.4, m0=None):
    def make(p, m):
        q = Piece('q'); stored(path, looks, m0, into=q); q.bake(rays=16, reach=reach, strong=0.8); p.merge(q, m)
    return make


stove = simple('Custom Story Maker/Stove', {'Paint E9': M('Plain', '#cfccbd'), 'Glow': M('Plain', '#2a2a2c')})
cart = simple('Custom Story Maker/Cart', dict(OLD, Carpet=M('Hay', STRAW)))
barrel_ = simple('Custom Story Maker/Barrel', {'Planks': M('Wood', '#7a6048'), 'Metallic': M('Rust', '#54453b')})
clock = simple('Space Game/Grandfather clock', {'Dark Wood': M('Wood', '#4a3224'), 'Paint': M('Plain', '#d8cfae')})
rocker = simple('Space Game/Rocking chair', {'Wood': M('Wood', '#6b4c35'), 'Fabric': M('Cloth', '#5f7a72')})
sink = simple('Custom Story Maker/Bathroom sink', {'Paint': M('Plain', '#cfccc0')})
fridge = simple('Custom Story Maker/Fridge', {'Paint D5': M('Paint', '#b9c4b4'), 'Paint E4': M('Paint', '#c5cfbf')})
bale_ = lambda p, m: baked(p, m, lambda q: (bale(q, None), straw(q, [((-0.8 + 1.6 * chance(i, 1), 0.02, -0.8 + 1.6 * chance(i, 2)), (0, 0.3, 0)) for i in range(60)])))


def baked(p, m, make, reach=0.4):
    q = Piece('q'); make(q); q.bake(rays=16, reach=reach, strong=0.8); p.merge(q, m)


def barrel(p, m):
    barrel_(p, m)
    stored('Space Game/Radio', {'Wood': M('Wood', '#7f4f33'), 'Paint': M('Plain', '#cdbf97')}, m @ Matrix.Translation((0, 0.02, 1.0)) @ kit.turn(0, 0, 20) @ kit.scale(0.9), into=p)


def tv(p, m):
    stored('Forest Horror/Old television', {'Phantom rubber': M('Plain', '#1a1a1b'), 'Phantom wood': M('Wood', '#5f432f'), 'Phantom chrome': M('Metal', STEEL), 'Phantom brass': M('Metal', '#9a7a42'), 'Phantom black': M('Plain', '#111214'), 'TV static': M('Glow', '#000001')}, m @ kit.scale(0.8), into=p)


def bench(p, m):
    def make(q):
        for i in range(3):
            plank(q, 'Wood', shade_of('#80664c', i, 4, spread=0.3), (-1.3, 0.86, -0.34 + i * 0.23), (2.6, 0, 0), (0, 0, 0.222), (0, 0.06, 0), 6)
        for x in (-1.15, 0, 1.15):
            for z in (-0.26, 0.26):
                beam(q, (x, 0, z), (x, 0.86, z), 0.09, 0.09, BOARD_DARK, up=(1, 0, 0), cuts=2)
        b(q, 0, 0.28, 0, 2.4, 0.04, 0.55, 'Wood', BOARD_DARK)
        stored('Space Game/Toolbox', {'Accent': M('Metal', STEEL), 'Paint': M('Paint', '#8e3a2c'), 'Wood': M('Wood', '#a5814f')}, G_at(-0.6, 0.92, 0, 15), into=q)
        b(q, 0.75, 1.0, -0.05, 0.16, 0.15, 0.3, 'Metal', '#4d5b66', 0.02); b(q, 0.75, 1.0, 0.18, 0.18, 0.12, 0.05, 'Metal', '#4d5b66', 0.01); rod(q, (0.75, 0.98, 0.2), (0.75, 0.98, 0.42), 0.014, 'Metal', STEEL)
        for i, x in enumerate((-0.9, -0.3, 0.35, 0.9)):
            can(q, x, 0.31, 0.02, 0.6) if i % 2 else q.lathe([(0.12, 0), (0.12, 0.26), (0.0, 0.265)], 'Paint', ('#8a7a3a', '#3f6d73')[i // 2], c=G(x, 0.31, 0.02), seg=14)
    baked(p, m, make)


def trough(p, m):
    def make(q):
        tin = lambda v: mix('#7f8a90', '#7a4a33', 0.9 * max(0, rough(v, 0.3, 5)))
        plank(q, 'Tin', tin, (-1.2, 0.12, 0.38), (2.4, 0, 0), (0, 0.45, 0.02), (0, 0, -0.02), 6); plank(q, 'Tin', tin, (-1.2, 0.12, -0.38), (2.4, 0, 0), (0, 0.45, -0.02), (0, 0, 0.02), 6)
        for x in (-1.2, 1.18):
            plank(q, 'Tin', tin, (x, 0.12, -0.38), (0, 0, 0.76), (0, 0.45, 0), (0.02, 0, 0), 2)
        b(q, 0, 0.14, 0, 2.38, 0.03, 0.74, 'Tin', tin); b(q, 0, 0.48, 0, 2.36, 0.01, 0.74, 'Glass', '#1c2a30')
        for x in (-0.9, 0.9):
            b(q, x, 0.07, 0, 0.1, 0.14, 0.8, 'Wood', BOARD_DARK)
        q.tube([G(-1.2, 0.57, 0.4), G(1.2, 0.57, 0.4), G(1.2, 0.57, -0.4), G(-1.2, 0.57, -0.4), G(-1.2, 0.57, 0.4)], 0.018, 'Tin', '#8a949a', seg=5)
    baked(p, m, make)


def scarecrow(p, m):
    def make(q):
        beam(q, (0, -0.1, 0), (0, 2.0, 0), 0.07, 0.07, BOARD, up=(1, 0, 0), cuts=4); beam(q, (-0.85, 1.52, 0), (0.85, 1.55, 0), 0.06, 0.06, BOARD)
        shirt = lambda v: mix('#5c6d7a', '#3c4954', 1.0 if (math.floor(v.x / 0.09) % 2) != (math.floor(v.z / 0.09) % 2) else 0.0)
        q.soft([((0, 1.28, 0.02), (0.24, 0.36, 0.15)), ((0.15, 1.5, 0.02), (0.72, 1.5, 0.0), 0.09, 0.08), ((-0.15, 1.5, 0.02), (-0.72, 1.46, 0.0), 0.09, 0.08), ((0, 0.92, 0.02), (0.22, 0.2, 0.15))], 'Cloth', shirt, voxel=0.03, faces=900, smooth=3)
        q.soft([((0, 1.83, 0.02), (0.135, 0.16, 0.135))], 'Cloth', '#b59c6d', voxel=0.02, faces=300)
        for s in (-1, 1):
            for d in (-1, 1):
                beam(q, (0.05 * s - 0.022, 1.86 - 0.022 * d, 0.152), (0.05 * s + 0.022, 1.86 + 0.022 * d, 0.152), 0.008, 0.008, '#1c1512')
        q.tube([G(-0.06, 1.76, 0.140), G(-0.02, 1.745, 0.15), G(0.03, 1.75, 0.15), G(0.065, 1.775, 0.138)], 0.005, 'Plain', '#1c1512', seg=4)
        q.lathe([(0.27, 0.0), (0.24, 0.015), (0.135, 0.02), (0.12, 0.15), (0.06, 0.18), (0.0, 0.175)], 'Hay', '#a5854a', c=G(0, 1.93, 0.0), rot=(6, 7, 0), seg=18, caps=False, wave=lambda a, t: 1 + 0.06 * math.sin(a * 3))
        straw(q, [((s * 0.76, 1.49, 0), (s, 0, 0)) for s in (-1, 1) for _ in range(16)] + [((0.18 * math.cos(i), 0.78, 0.12 * math.sin(i)), (0, -1, 0)) for i in range(26)], long=0.3)
    baked(p, m, make)


def rack(p, m):
    """Tools along a wall."""
    def make(q):
        for y in (0.55, 1.35):
            beam(q, (-1.0, y, -0.2), (1.0, y, -0.2), 0.05, 0.12, BOARD)
        for i, x in enumerate((-0.8, -0.45, -0.1, 0.3, 0.7)):
            rod(q, (x, 0.05, -0.02), (x + 0.02, 1.62, -0.15), 0.017, 'Wood', shade_of('#9a7b57', i, spread=0.3), seg=6)
            if i in (0, 3):
                for k in range(4):
                    q.tube([G(x - 0.09 + k * 0.06, 1.68, -0.15), G(x - 0.09 + k * 0.06, 1.86, -0.12), G(x - 0.09 + k * 0.06, 2.0, -0.15)], 0.006, 'Metal', IRON, seg=4)
                rod(q, (x - 0.1, 1.67, -0.15), (x + 0.1, 1.67, -0.15), 0.01, 'Metal', IRON, seg=5)
            elif i in (1, 4):
                q.box(G(x, 0.18, 0.0), (0.21, 0.02, 0.28), 'Rust', '#5b5550', bevel=0.008)
            else:
                q.box(G(x, 1.68, -0.12), (0.5, 0.03, 0.05), 'Wood', '#7b6248')
                for k in range(8):
                    rod(q, (x - 0.22 + k * 0.063, 1.68, -0.12), (x - 0.22 + k * 0.063, 1.62, -0.06), 0.005, 'Metal', IRON, seg=4)
        q.tube([G(0.95 + 0.17 * math.cos(a), 1.15 + 0.2 * math.sin(a), -0.12 + 0.004 * k) for k in range(3) for a in np.linspace(0, 6.1, 14)], 0.012, 'Cloth', '#a58d62', seg=5)
    baked(p, m, make)


def pole(p, m):
    def make(q):
        beam(q, (0, -0.2, 0), (0, 7.2, 0), 0.2, 0.2, BOARD_DARK, up=(1, 0, 0), cuts=8)
        rod(q, (0, 6.9, 0), (0, 7.05, 0.85), 0.03, 'Metal', IRON, seg=6)
        q.lathe([(0.09, 0.09), (0.22, 0.0), (0.24, 0.0), (0.10, 0.12), (0.04, 0.16)], 'Tin', '#7f8a8f', c=G(0, 6.88, 0.85), seg=16, caps=False); q.ball(G(0, 6.9, 0.85), 0.085, 'Glow', '#cfeee2', seg=10)
        b(q, 0.12, 1.5, 0, 0.1, 0.3, 0.2, 'Metal', '#7f8a8f', 0.01)
    baked(p, m, make)


THINGS = {'Silo': silo, 'Pump': pump, 'Well': well, 'Tractor': tractor, 'Sofa': sofa, 'Table': table, 'Stove': stove, 'Bench': bench, 'Trough': trough, 'Bale': bale_, 'Scarecrow': scarecrow, 'Cart': cart, 'Rack': rack,
          'Barrel': barrel, 'TvStand': tv, 'Fridge': fridge, 'Clock': clock, 'Sink': sink, 'Rocker': rocker, 'Pole': pole}


def yard_():
    """Everything of FARM's list, where it stands; the trees are the same one, turned."""
    p = Piece('Yard'); p.part = 'Yard'
    fences(p)
    p.bake(rays=8, reach=0.5, strong=0.6)
    oaks = [tree(1), tree(5, 6.4)]
    n = 0
    for t in FARM['things']:
        m = put(t['at'][0], t['at'][1], t['turn'])
        x, z = t['at']
        inside = next((h.name for h in HOUSES if h.x0 < x < h.x1 and h.z0 < z < h.z1), None)
        p.part = {'BARN': 'BarnThings', 'FARMHOUSE': 'HouseThings', 'SHED': 'ShedThings'}.get(inside, 'Yard')
        if inside:
            m = Matrix.Translation((0, 0, 0.045 if inside == 'FARMHOUSE' else 0.03)) @ m
        if t['what'] == 'Tree':
            p.merge(oaks[n % 2], m @ kit.scale(0.95 + 0.12 * (n % 3)), part='Trees')
            n += 1
        else:
            q = Piece('T'); THINGS[t['what']](q, m); p.merge(q, Matrix.Identity(4), part=p.part)
    return p


def props():
    p = Piece('Props')
    for make in HIDEOUTS:
        q = make()
        q.bake(rays=20, reach=0.5, strong=0.7, floor=0.45)
        p.merge(q, Matrix.Identity(4))
    q = gun(); q.bake(rays=16, reach=0.06, strong=0.6); p.merge(q, Matrix.Identity(4))
    q = torch(); q.bake(rays=16, reach=0.05, strong=0.6); p.merge(q, Matrix.Identity(4))
    q = fan(); p.merge(q, Matrix.Identity(4))
    return p


def gun():
    """The shotgun: the middle of its grip at (0, 0, 0), barrels along +z of the game (-y here), which end where TakenPose.Muzzle says."""
    p = Piece('Gun'); p.part = 'Gun'; steel, dark, wood = I('steel'), I('iron'), I('gunwood')
    for s in (-1, 1):
        rod(p, (0.0195 * s, 0.092, 0.085), (0.0195 * s, 0.086, 0.645), 0.0205, 'Metal', steel, seg=14); p.lathe([(0.013, 0.0), (0.024, 0.0), (0.024, 0.022), (0.021, 0.026)], 'Metal', steel, c=G(0.0195 * s, 0.086, 0.655), rot=(-90, 0, 0), seg=16, caps=False)
        p.lathe([(0.0145, 0.0), (0.0, 0.001)], 'Plain', I('eye'), c=G(0.0195 * s, 0.086, 0.6545), rot=(90, 0, 0), seg=14, caps=False)
        p.tube([G(0.016 * s, 0.098, 0.030), G(0.018 * s, 0.128, 0.018), G(0.018 * s, 0.136, -0.004)], [0.0085, 0.007, 0.006], 'Metal', I('gold'), seg=7, smooth_path=2)  # its cocks
    b(p, 0, 0.108, 0.36, 0.010, 0.010, 0.55, 'Metal', dark, 0.002); p.ball(G(0, 0.116, 0.632), 0.0065, 'Metal', I('gold'), seg=8)
    p.soft([((0, 0.078, 0.02), (0, 0.076, 0.105), 0.034, 0.036), ((0, 0.060, 0.005), (0.026, 0.030, 0.045)), ((0, 0.055, 0.085), (0.030, 0.026, 0.035))], 'Metal', I('gold'), voxel=0.0065, faces=460)
    for s in (-1, 1): p.lathe([(0.013, 0.0), (0.011, 0.005), (0.0, 0.006)], 'Metal', dark, c=G(0.0335 * s, 0.070, 0.085), rot=(0, 90 * -s, 0), seg=12)
    p.soft([((0, 0.050, 0.16), (0, 0.054, 0.38), 0.034, 0.027), ((0, 0.040, 0.24), (0.031, 0.026, 0.08))], 'Wood', wood, voxel=0.0075, faces=420, gloss=0.5)
    for i in range(4): p.ring(G(0, 0.052, 0.20 + 0.028 * i), 0.0345 - 0.0012 * i, 0.0025, 'Wood', I('maroon'), rot=(90, 0, 0), seg=18, sides=4)
    p.soft([((0, 0.066, 0.0), (0, 0.020, -0.075), 0.027, 0.025), ((0, 0.020, -0.075), (0, 0.004, -0.15), 0.025, 0.030), ((0, 0.002, -0.15), (0, -0.012, -0.285), 0.032, 0.036), ((0, -0.030, -0.20), (0, -0.058, -0.285), 0.026, 0.032)], 'Wood', wood, voxel=0.0075, faces=620, gloss=0.5)
    p.soft([((0, 0.018, -0.312), (0, -0.075, -0.318), 0.026, 0.028)], 'Plain', I('eye'), voxel=0.007, faces=160)
    p.tube([G(0, 0.035, 0.070), G(0, 0.000, 0.066), G(0, -0.012, 0.030), G(0, 0.000, -0.010), G(0, 0.022, -0.030)], 0.0048, 'Metal', dark, seg=6, smooth_path=4)
    for z in (0.018, 0.040): p.tube([G(0, 0.034, z), G(0, 0.018, z + 0.006), G(0, 0.004, z + 0.001)], 0.0034, 'Metal', steel, seg=5, smooth_path=2)
    return p


def torch():
    """The farmer's torch: held at (0, 0, 0), shines along -y."""
    p = Piece('Torch'); p.part = 'Torch'
    p.lathe([(0.0, -0.105), (0.019, -0.105), (0.023, -0.098), (0.023, 0.055)], 'Paint', I('red'), rot=(90, 0, 0), seg=18, caps=False); p.lathe([(0.023, 0.052), (0.034, 0.085), (0.041, 0.09), (0.041, 0.118), (0.034, 0.119), (0.031, 0.104)], 'Metal', I('steel'), rot=(90, 0, 0), seg=20, caps=False)
    p.lathe([(0.032, 0.110), (0.0, 0.106)], 'Glow', '#fff2cf', rot=(90, 0, 0), seg=16, caps=False)
    for z in (-0.085, -0.070, 0.040): p.ring((0, -z, 0), 0.0235, 0.0028, 'Metal', I('steel'), rot=(90, 0, 0), seg=18, sides=5)
    p.box((0, -0.018, 0.0245), (0.013, 0.034, 0.010), 'Plain', I('eye'), bevel=0.003)
    return p


def one(name):
    """One of the hideouts, or what's held, by its name."""
    p = globals()[name](); p.bake(rays=12, reach=0.5 if globals()[name] in HIDEOUTS else 0.06, strong=0.7, floor=0.45); return p
