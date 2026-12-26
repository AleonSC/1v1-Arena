"""The ventilation duct over the ceilings, from the kitchen to right over the tree. Its fan is a moving piece."""
from base import *
from living import GRILLE
from kitchen import VENT

FLOOR, ROOF, HALF = 25.6, 28.4, 1.5
FAN = (48.5, 31.2, 27.0)


def Duct(m):
    m.part = 'Duct'; r = np.random.default_rng(101); tin = '#b4b9bf'
    v, g = VENT, GRILLE; xc = (v[0] + v[1]) / 2
    way, _ = kit.spline([Vector(p) for p in ((xc, v[2] - 0.3, 0), (xc, 20.6, 0), (xc - 0.05, 23.4, 0), (59.35, 26.5, 0), (56.75, 29.35, 0), (53.0, 30.95, 0), (49.6, 31.2, 0), (45, 31.2, 0), (40.5, 31.2, 0), (g[0] - 0.3, 31.2, 0))], [1] * 10, 5)
    run = [0.0]
    for a, b in zip(way, way[1:]): run.append(run[-1] + (b - a).length)
    def side(i): d = (way[min(i + 1, len(way) - 1)] - way[max(i - 1, 0)]).normalized(); return Vector((-d.y, d.x, 0))
    def inside(p, box): return box[0] < p.x < box[1] and box[2] < p.y < box[3]
    # Four sheets, drawn from within; the floor stops at both grilles.
    corner = lambda i, s, z: way[i] + side(i) * HALF * s + Vector((0, 0, z))
    for i in range(len(way) - 1):
        k = shade(tin, 0.92 + 0.12 * ((i * 7) % 5) / 5)
        mid = (way[i] + way[i + 1]) / 2; hole = v[2] - 0.05 < mid.y < v[3] + 0.05 and mid.x > v[0] or mid.x < g[1] + 0.05
        sheets = [((1, FLOOR), (1, ROOF)), ((-1, ROOF), (-1, FLOOR)), ((1, ROOF), (-1, ROOF))] + ([] if hole else [((-1, FLOOR), (1, FLOOR))])
        for (s0, z0), (s1, z1) in sheets: q = [corner(i, s0, z0), corner(i, s1, z1), corner(i + 1, s1, z1), corner(i + 1, s0, z0)]; m.quad(q[::-1], 'Sheet', k); m.quad([p + (Vector((0, 0, 0.06 if z0 == z1 == ROOF else -0.06)) if z0 == z1 else side(i) * 0.06 * s0) for p in q], 'Sheet', shade(k, 0.6))
    # Collars down through the ceilings, and the ends.
    for (x0, x1, y0, y1) in (v, g):
        for a, b in (((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))): m.box(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, 25.28), (abs(a[0] - b[0]) + 0.08, abs(a[1] - b[1]) + 0.08, 0.7), 'Sheet', tin)
    m.box((xc, v[2] - 0.3, 27.0), (3.1, 0.08, 2.8), 'Sheet', tin); m.box((g[0] - 0.3, 31.2, 27.0), (0.08, 3.1, 2.8), 'Sheet', tin)
        # Seams with rivets, every sheet's length; a strap over each.
    for t in np.arange(3.0, run[-1] - 0.5, 3.1):
        i = min(range(len(run)), key=lambda k: abs(run[k] - t)); s = side(i); d = Vector((s.y, -s.x, 0)); deg = math.degrees(math.atan2(d.y, d.x)); p = way[i]
        if p.x < g[1] or (v[2] < p.y < v[3] and p.x > v[0]): continue
        with m.inside(at((p.x, p.y, 0), (0, 0, deg))):
            for y in (-HALF + 0.035, HALF - 0.035): m.box((0, y, 27.0), (0.22, 0.07, 2.8), 'Sheet', '#9ba1a8')
            for z in (FLOOR + 0.03, ROOF - 0.03): m.box((0, 0, z), (0.22, 3.0, 0.06), 'Sheet', '#9ba1a8')
            for q in np.linspace(-1.25, 1.25, 7): m.toy('ball', (0, q, FLOOR + 0.06), (0.05, 0.05, 0.03), 'Toy', SILVER, seg=6, fin=STEEL); [m.toy('ball', (0, s_ * (HALF - 0.075), 27.0 + q), (0.05, 0.03, 0.05), 'Toy', SILVER, seg=6, fin=STEEL) for s_ in (-1, 1)]
    # The fan's housing: a ring, a motor behind it on one strut.
    x, y, z = FAN
    m.toy('ring', (x, y, z), 1.44, 0.10, 'Toy', '#d8a030', seg=40, rot=(0, 90, 0), fin=PLASTIC)
    for a in (45, 135, 225, 315): q = math.radians(a); m.slab([(0, 0), (0.8, 0), (0, 0.8)], 0.12, 'Sheet', '#8d9298', Matrix.Translation((x + 0.0, y + math.copysign(HALF, math.cos(q)), z + math.copysign(1.4, math.sin(q)))) @ Matrix(((0, 0, 1, -0.06), (-math.copysign(1, math.cos(q)), 0, 0, 0), (0, -math.copysign(1, math.sin(q)), 0, 0), (0, 0, 0, 1))))
    m.toy('cyl', (x - 0.62, y, z), 0.27, 0.6, 'Toy', '#3a4048', rot=(0, 90, 0), seg=20, bevel=0.05, fin=IRON); m.toy('box', (x - 0.62, y, z + 0.82), (0.14, 0.10, 1.2), 'Toy', '#3a4048', fin=IRON); m.toy('tube', [(x - 0.7, y + 0.1, z + 1.35), (x - 1.6, y + 0.6, z + 1.34), (x - 5, y + 1.3, z + 1.32), (x - 9, y + 1.38, z + 1.3)], 0.035, 'Toy', '#c8352c', seg=5, fin=RUBBER)
    # What ended up here: a dead letter to Father Christmas, dust, a lost sock, chalk arrows some earlier pilot drew.
    for i, (t, q, a) in enumerate(((9.5, 0.75, 20), (17.0, -0.8, 140), (28.5, 0.85, 60))):
        i_ = min(range(len(run)), key=lambda k: abs(run[k] - t)); p = way[i_] + side(i_) * q; from_ = ['santa', 'airmail', 'ticket'][i]; m.label((p.x, p.y, FLOOR + 0.02), ((0.9, 1.2), (1.1, 0.75), (0.7, 0.36))[i], from_, rot=(-90, 0, a))
    from living import bunny
    for i, (t, q) in enumerate(((7.5, -1.1), (13.0, 1.15), (21.5, -1.15), (26.0, 1.15), (31.0, -1.1))): i_ = min(range(len(run)), key=lambda k: abs(run[k] - t)); p = way[i_] + side(i_) * q; bunny(m, (p.x, p.y, FLOOR + 0.24), 0.27, 9, 110 + i)
    # Light: small red and green lamps along one top corner, and a yellow one behind the fan that throws its blades' shadows.
    for t in np.arange(5.0, run[-1] - 5, 2.6): i_ = min(range(len(run)), key=lambda k: abs(run[k] - t)); p = way[i_] + side(i_) * (HALF - 0.12) + Vector((0, 0, ROOF - 0.16)); m.bulb(p, FAIRY[int(t / 2.6) % 5], 0.06, 1 + int(t / 2.6) % 3, way=(0, 0, -1)); m.lamp(p - side(i_) * 0.25 - Vector((0, 0, 0.2)), 2.2, 0.12, FAIRY[int(t / 2.6) % 5])
    m.ball((44.0, 31.2, ROOF - 0.12), (0.2, 0.2, 0.12), 'Glow', '#ffc25a', seg=12, alpha=0); m.lamp((44.0, 31.2, ROOF - 0.4), 16, 0.15, '#ffb84a'); m.lamp((xc, 24.0, ROOF - 0.4), 8, 0.2, '#ffd8a0'); m.ball((xc, 24.0, ROOF - 0.1), (0.16, 0.16, 0.1), 'Glow', '#ffe0b0', seg=10, alpha=0)
