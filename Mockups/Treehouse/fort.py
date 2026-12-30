"""1. The clubhouse: put together from whatever was lying about, by whoever is under twelve. Its front is -y, the trunk stands at (0, 0)."""
from parts import *

F = 2.10; X, Y0, YH, Y1 = 1.36, -1.88, -0.92, 0.92  # the deck: half as wide, its front, the hut's front, the back
HF, HB = 1.86, 1.50                                 # the roof, in front and at the back
SCRAP = RAW * 2 + ('#a8432f', '#3b6ea5', '#d9c9a3', '#5f8a86', '#e0a93a')
FACING, HOOKS = 215, ((-1.30, -1.05, F + 1.92), (1.40, -0.60, F + 1.80))
LAMPS = [((0.45, -0.25, F + 1.32), 15, 0.06, (1.0, 0.70, 0.38)), ((-1.05, -1.62, F + 0.95), 2.2, 0.05, (1.0, 0.66, 0.32))]
TRUNK = [(0, 0, -0.1, 0.42), (0.02, 0, 0.35, 0.31), (-0.03, 0.02, 1.4, 0.26), (0, 0.05, 2.6, 0.225), (0.06, 0.05, 4.0, 0.19), (0.0, 0.1, 5.4, 0.10), (0.1, 0.1, 6.4, 0.03)]
LIMBS = [[(0, 0, 1.35, 0.15), (-0.75, 0.05, 1.72, 0.135), (-1.65, -0.10, 2.35, 0.115), (-2.15, -0.40, 3.25, 0.085), (-2.45, -0.45, 4.4, 0.03)], [(0, 0.05, 1.5, 0.14), (0.8, 0.35, 1.80, 0.12), (1.72, 0.55, 2.5, 0.10), (2.05, 0.6, 3.6, 0.07), (2.1, 0.5, 4.7, 0.03)],
         [(0, 0.05, 4.0, 0.12), (-0.5, -0.4, 4.7, 0.08), (-1.0, -0.8, 5.4, 0.03)], [(0.05, 0.05, 4.1, 0.12), (0.7, -0.2, 4.8, 0.08), (1.2, -0.5, 5.5, 0.03)], [(0, 0.1, 4.3, 0.10), (0.0, 0.8, 5.0, 0.07), (-0.2, 1.3, 5.6, 0.03)]]
CLUMPS = [(0.1, 0.0, 6.35, 1.05), (-1.1, -0.7, 5.55, 0.95), (1.2, -0.5, 5.6, 0.95), (-0.2, 1.3, 5.6, 0.95), (-2.45, -0.4, 4.75, 0.85), (2.15, 0.55, 5.0, 0.85), (-1.7, 0.6, 5.3, 0.80), (1.4, 1.0, 5.7, 0.8), (0.1, -1.2, 5.75, 0.8), (-2.75, 0.15, 4.2, 0.5), (2.5, 0.2, 4.5, 0.5)]


def roof(s): return HF + (HB - HF) * s / (Y1 - YH)


def tin(m, x0, x1, y0, y1, z, tilt, col, r):
    """A corrugated sheet, z(y) high."""
    n = round((x1 - x0) / 0.0127); bm = bmesh.new(); g = [[bm.verts.new((x0 + (x1 - x0) * i / n, y, z(y) + 0.012 * math.sin(i * math.pi / 3) + tilt * (i / n - 0.5) + (0.02 * math.sin(i * 0.11 + y) if y == y0 else 0))) for i in range(n + 1)] for y in (y0, (y0 + y1) / 2, y1)]
    for a, b in zip(g, g[1:]):
        for i in range(n): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
    bm.normal_update(); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.004); m.add(bm, 'Steel', col, smooth=70)


def slide(m):
    """Yellow, out over the front."""
    x, w = 0.86, 0.23; path = spline_([(x, -1.80, F + 0.03), (x, -2.02, F - 0.02), (x, -2.55, 1.52), (x, -3.05, 1.02), (x, -3.55, 0.62), (x, -4.02, 0.24), (x, -4.40, 0.13), (x, -4.68, 0.12)], 6); n = len(path); cut = [(-w - 0.045, 0.125), (-w - 0.02, 0.145), (-w, 0.12), (-w + 0.03, 0.015), (0, 0), (w - 0.03, 0.015), (w, 0.12), (w + 0.02, 0.145), (w + 0.045, 0.125)]; k = len(cut)
    def ground(u, v):
        t = u * (n - 1); i = min(int(t), n - 2); p = path[i].lerp(path[i + 1], t - i); d = (path[min(i + 1, n - 1)] - path[max(i - 1, 0)]).normalized(); q = v * (k - 1); j = min(int(q), k - 2); c = [a + (b - a) * (q - j) for a, b in zip(cut[j], cut[j + 1])]; return p + V(1, 0, 0) * c[0] + V(1, 0, 0).cross(-d).normalized() * -c[1] * (-1 if V(1, 0, 0).cross(-d).z > 0 else 1)
    smooth_grid(m, 40, k - 1, ground, 'Gloss', '#f0b429', thick=0.012, smooth=50)
    for y, z in ((-3.05, 0.98), (-4.1, 0.20)): [beam(m, (x + s * 0.21, y, z), (x + s * 0.27, y, -0.05), 0.035, 0.035, '#a8432f', 'Paint') for s in (-1, 1)]


def spline_(p, n): return kit.spline([Vector(q) for q in p], [1] * len(p), n)[0]


def Fort():
    m = Model('Fort'); r = random.Random(12); Oak(m, TRUNK, LIMBS)
    # What it rests on: two posts in front, beams, and struts from the trunk.
    dark = '#7a5a3a'
    for x in (-1.2, 1.2): post(m, x, -1.66, -0.1, F - 0.17, 0.11, shade(dark, 1.05)); beam(m, (x, -1.66, F - 0.62), (x * 0.62, -1.66, F - 0.19), 0.07, 0.07, dark)
    for y in (-1.66, -0.32, 0.72): beam(m, (-X - 0.05, y, F - 0.215), (X + 0.05, y, F - 0.215), 0.08, 0.13, shade(dark, 0.95))
    for x in (-1.22, -0.42, 0.42, 1.22): beam(m, (x, Y0 + 0.02, F - 0.095), (x, Y1 - 0.02, F - 0.095), 0.05, 0.11, shade(dark, 0.9))
    for x in (-1, 1): beam(m, (0.18 * x, 0.02, 0.95), (1.12 * x, 0.70, F - 0.28), 0.09, 0.09, dark); beam(m, (0.18 * x, -0.05, 1.0), (1.12 * x, -0.34, F - 0.28), 0.09, 0.09, dark)
    floor(m, -X, X, Y0, Y1, F, RAW, r, skip=round_hole(0.0, 0.05, 0.27))
    # The hut: boards of every colour, a door, a window, and a hatch to sell things through.
    W = X - 0.06; door, win = (W + 0.20, W + 0.88, F, F + 1.50), (W - 0.98, W - 0.30, F + 0.70, F + 1.28); hatch = (0.45, 1.35, F + 0.72, F + 1.24)
    upright(m, (-W, YH), (W, YH), F, lambda s: F + HF - 0.03, SCRAP, r, holes=[door, win]); upright(m, (W, Y1), (-W, Y1), F, lambda s: F + HB, SCRAP, r, ragged=0.02)
    long = Y1 - YH; upright(m, (W, YH), (W, Y1), F, lambda s: F + roof(s) - 0.02, SCRAP, r, holes=[hatch]); upright(m, (-W, Y1), (-W, YH), F, lambda s: F + roof(long - s) - 0.02, SCRAP, r, holes=[(0.60, 1.20, F + 0.75, F + 1.25)])
    for x in (-W + 0.05, W - 0.05): post(m, x, YH + 0.05, F, F + HF - 0.05, 0.07, dark); post(m, x, Y1 - 0.05, F, F + HB - 0.05, 0.07, dark)
    for z in (0.55, 1.42): beam(m, (-W, Y1 - 0.045, F + z), (W, Y1 - 0.045, F + z), 0.04, 0.08, dark)
    f = YH - 0.026  # frames
    for s0, s1, lo, hi in (door, win):
        a, b = s0 - W, s1 - W; [post(m, x, f, lo if lo > F else F, hi + 0.03, 0.055, '#d9c9a3') for x in (a - 0.02, b + 0.02)]; beam(m, (a - 0.09, f, hi + 0.045), (b + 0.10, f - 0.004, hi + 0.06), 0.045, 0.075, '#d9c9a3')
    a, b, lo, hi = win[0] - W, win[1] - W, win[2], win[3]; beam(m, (a - 0.08, f - 0.02, lo - 0.02), (b + 0.08, f - 0.02, lo - 0.025), 0.09, 0.045, '#d9c9a3'); post(m, (a + b) / 2, f, lo, hi, 0.030, '#d9c9a3'); beam(m, (a, f, (lo + hi) / 2), (b, f, (lo + hi) / 2), 0.03, 0.03, '#d9c9a3')
    for s, x, tip in ((-1, a - 0.05, 3), (1, b + 0.05, -8)):  # shutters, one of them loose
        keep, m.place = m.place, m.place @ at((x, f - 0.03, hi), (0, tip, s * 14)); [beam(m, (s * (0.06 + 0.115 * i), 0, 0), (s * (0.06 + 0.115 * i), 0, lo - hi), 0.018, 0.108, shade('#3b6ea5', r.uniform(0.85, 1.1)), up=(1, 0, 0)) for i in range(3)]; [beam(m, (s * 0.01, -0.015, z), (s * 0.35, -0.015, z), 0.016, 0.055, shade('#3b6ea5', 0.8)) for z in (-0.10, lo - hi + 0.10)]; m.place = keep
    # A blanket for a door, pulled to one side.
    a, b, hi = door[0] - W, door[1] - W, door[3]; m.tube([(a - 0.08, YH + 0.05, hi - 0.03), (b + 0.08, YH + 0.05, hi - 0.03)], 0.011, 'Steel', '#a9adb1', seg=8)
    cloth(m, lambda u, v: (b + 0.03 - (0.24 + 0.16 * (1 - v) + 0.10 * abs(2 * v - 0.75)) * u, YH + 0.055 + 0.028 * math.sin(u * 21), hi - 0.04 - (1 - v) * 1.36), '#ffffff', 'Plaid', 40, 14, uv=lambda u, v: (u * 1.5, v * 2.5))
    # The hatch, propped open with a stick, and its counter.
    y0, y1, lo, hi = YH + hatch[0], YH + hatch[1], hatch[2], hatch[3]; x = W + 0.02; beam(m, (x + 0.09, y0 - 0.05, lo - 0.015), (x + 0.09, y1 + 0.05, lo - 0.015), 0.22, 0.035, '#d9c9a3')
    for i in range(4): t = (i + 0.5) / 4; beam(m, (x + 0.02 + 0.44 * t, y0, hi + 0.03 + 0.20 * t), (x + 0.02 + 0.44 * t, y1, hi + 0.03 + 0.20 * t), 0.115, 0.02, shade('#e0a93a', r.uniform(0.85, 1.05)), roll=24)
    beam(m, (x + 0.12, y1 - 0.08, lo), (x + 0.36, y1 - 0.08, hi + 0.16), 0.022, 0.022, RAW[2]); props.can(m, 'Cola', (x + 0.12, y0 + 0.12, lo + 0.004)); props.can(m, 'Lime', (x + 0.10, y0 + 0.24, lo + 0.004)); sign(m, 'SODA 5c', (x + 0.012, (y0 + y1) / 2, lo - 0.17), 0.105, (0, 3, 90), '#f2eee4', '#a8432f', mat='Paint')
    # The roof: rafters, three sheets of tin that don't match, a tyre to hold them down.
    z = lambda y: F + HF + 0.075 + (HB - HF) * (y - YH) / long
    for x in (-1.15, -0.45, 0.45, 1.15): beam(m, (x, YH - 0.30, z(YH - 0.30) - 0.065), (x, Y1 + 0.12, z(Y1 + 0.12) - 0.065), 0.045, 0.08, dark)
    for x0, x1, a, b, up, tilt, c in ((-1.52, -0.50, YH - 0.42, Y1 + 0.18, 0.0, 0.01, '#8f9498'), (0.36, 1.54, YH - 0.36, Y1 + 0.22, 0.0, -0.012, '#8a5a3c'), (-0.60, -0.25, YH - 0.46, Y1 + 0.15, 0.022, 0.01, '#6f8f86'), (0.24, 0.46, YH - 0.46, Y1 + 0.15, 0.022, 0.01, '#6f8f86'), (-0.27, 0.26, YH - 0.46, -0.28, 0.022, 0.0, '#6f8f86'), (-0.27, 0.26, 0.36, Y1 + 0.15, 0.022, 0.0, '#6f8f86')): tin(m, x0, x1, a, b, lambda y, up=up: z(y) + up, tilt, c, r)
    keep, m.place = m.place, at((0.92, 0.30, z(0.30) + 0.095), (90 - 11, 0, 0)); tyre(m, (0, 0, 0), 0); m.place = keep
    # A flag, higher than anything else.
    fx, fy = -X + 0.05, Y0 + 0.02; m.tube([(fx, fy, F), (fx - 0.05, fy - 0.03, F + 2.42)], 0.016, 'Panel', '#b98650', seg=8); cloth(m, lambda u, v: (fx - 0.05 - 0.70 * u, fy - 0.03 + 0.05 * math.sin(u * 7) * u, F + 2.38 - 0.46 * (1 - v) - 0.05 * u + 0.02 * math.sin(u * 6)), '#c0392f', thick=0.004); skull(m, (fx - 0.40, fy - 0.030, F + 2.15), 0.19, bones=False)
    # The porch: a rail of sticks, with a gap for the ladder and one for the slide.
    y = Y0 + 0.05; gaps = ((-0.98, -0.40), (0.58, 1.14))
    for x in (-X + 0.05, -1.03, -0.35, 0.54, 1.18, X - 0.05): post(m, x, y, F, F + 0.72 + r.uniform(-0.03, 0.05), 0.055, shade(dark, 1.15))
    for x in (-X + 0.05, X - 0.05): post(m, x, YH - 0.05, F, F + 0.70, 0.055, dark)
    def rail(a, b):
        for z_ in (0.34, 0.66): beam(m, V(*a, F + z_ + r.uniform(-0.02, 0.02)), V(*b, F + z_ + r.uniform(-0.02, 0.02)), 0.03, 0.06, shade(r.choice(RAW), 0.95))
        n = max(1, round((V(*b, 0) - V(*a, 0)).length / 0.16))
        for i in range(1, n): p = V(*a, F).lerp(V(*b, F), i / n); q = r.uniform(-0.04, 0.04); m.tube([p, p + V(q * 0.5, q * 0.3, 0.36), p + V(q, q, 0.70 + r.uniform(0, 0.06))], [0.016, 0.013, 0.010], 'Stone', shade(BARK, r.uniform(0.9, 1.2)), seg=7, smooth_path=2)
    rail((-0.35, y), (0.54, y)); rail((-X + 0.05, y), (-X + 0.05, YH - 0.05)); rail((X - 0.05, y), (X - 0.05, YH - 0.05)); rail((-X + 0.05, y), (-1.03, y))
    # The ladder: rope, with steps that nobody has sawn straight.
    lx = -0.69; [rope(m, [(lx + s * 0.21, y + 0.02, F + 0.60), (lx + s * 0.215, y - 0.03, F), (lx + s * 0.21, y - 0.10, 1.2), (lx + s * 0.22, y - 0.14, 0.06)], 0.013) for s in (-1, 1)]
    for i in range(7): z_ = 0.24 + i * 0.275; c = V(lx, y - 0.135 + 0.0 * i + 0.028 * max(0, i - 3), z_); beam(m, c - V(0.27, 0, r.uniform(-0.012, 0.012)), c + V(0.27, 0, 0), 0.075, 0.03, shade(r.choice(SCRAP), 0.95)); [knot(m, c + V(s * 0.215, 0, -0.028)) for s in (-1, 1)]
    slide(m)
    # The swing, on the left limb, and a bucket on a pulley.
    rope(m, [(-1.98, -0.30, 2.83), (-1.98, -0.32, 1.09)], 0.014); m.ring((-1.98, -0.30, 2.85), 0.105, 0.016, 'Cloth', ROPE, rot=(0, 60, 30), seg=18, sides=6); tyre(m, (-1.98, -0.32, 0.76), 8)
    beam(m, (1.10, -1.0, F + 1.72), (1.12, -2.02, F + 1.70), 0.05, 0.07, dark); m.cyl((1.12, -1.95, F + 1.60), 0.055, 0.03, 'Steel', '#6d6e73', rot=(0, 90, 0), seg=18); [rope(m, [(1.12, -1.95 + s * 0.055, F + 1.60), (1.12, -1.95 + s * 0.055, F + (0.42 if s < 0 else 0.66))], 0.007) for s in (-1, 1)]
    m.lathe([(0, 0), (0.075, 0), (0.10, 0.17), (0.106, 0.17), (0.106, 0.18), (0.095, 0.18), (0.07, 0.015), (0, 0.015)], 'Steel', '#8d9296', c=(1.12, -2.005, F + 0.14), seg=24); m.ring((1.12, -2.005, F + 0.32), 0.098, 0.005, 'Steel', '#6d6e73', rot=(90, 0, 0), arc=180, seg=24, sides=6)
    # Signs, a road sign that nobody has missed yet, and coloured lights.
    sign(m, 'KEEP OUT', (0.09, y - 0.045, F + 0.50), 0.155, (0, -5, 0), '#e8dfc8', '#a8302a', high=0.24); sign(m, 'NO GROWN UPS', (0.44, YH - 0.055, F + 1.685), 0.098, (0, 3, 0), '#3b6ea5', '#f2eee4')
    k = [(0.23 * math.cos(a), 0.23 * math.sin(a)) for a in (math.radians(22.5 + 45 * i) for i in range(8))]; keep, m.place = m.place, at((-W - 0.016, YH + 0.33, F + 1.02), (0, 9, -90)) @ turn(x=90); m.slab(k, 0.006, 'Paint', '#f2eee4'); m.slab([(x * 0.93, y_ * 0.93) for x, y_ in k], 0.008, 'Paint', '#b8302a'); m.text('STOP', (0, 0, 0.0085), 0.15, 'Paint', '#f2eee4', deep=0.002, rot=(0, 0, 0), fine=1); m.place = keep
    cols = ('#ff4a3a', '#ffc12e', '#3fd45a', '#38a8ff', '#ff5ac8'); e = YH - 0.44; [bulbs(m, (x0, e, z(e) - 0.02), (x1, e, z(e) - 0.02), 0.09, 5, cols, big=1.35) for x0, x1 in ((-1.5, -0.5), (-0.5, 0.5), (0.5, 1.5))]; lantern(m, (-1.05, y - 0.02, F + 1.04), 1.0); beam(m, (-1.03, y, F + 0.70), (-1.03, y, F + 1.08), 0.04, 0.04, dark)
    inside(m, r, W); return m


def inside(m, r, W):
    z = F + 0.002; back = Y1 - 0.030
    m.merge(lounge.Oval(1.25, 0.95, ('#a8432f', '#e8dfc8', '#e0a93a', '#e8dfc8', '#2f6b4f')), move(0.55, -0.25, z)); m.merge(props.Beanbag(), move(-0.80, 0.10, z) @ turn(z=35) @ scale(0.78))
    for i, n in enumerate(('PosterZombies', 'PosterAces')): picture(m, n, ((-0.93, 0.62)[i], back - 0.004, F + (1.02, 0.98)[i]), 0.34, 0.50, rot=(0, (-3, 2.5)[i], 0))
    # A crate for a table, with cards on it, and one for a shelf with tapes.
    def crate(c, a, w, d, h):
        keep, m.place = m.place, m.place @ at(c, (0, 0, a))
        for k in range(3): [beam(m, (-w / 2, s * d / 2, h * (k + 0.5) / 3), (w / 2, s * d / 2, h * (k + 0.5) / 3), 0.014, h / 3 - 0.018, shade(RAW[3], r.uniform(0.9, 1.1))) for s in (-1, 1)]; [beam(m, (s * w / 2, -d / 2, h * (k + 0.5) / 3), (s * w / 2, d / 2, h * (k + 0.5) / 3), 0.014, h / 3 - 0.018, shade(RAW[3], r.uniform(0.9, 1.1))) for s in (-1, 1)]
        for k in range(4): beam(m, (-w / 2, d * ((k + 0.5) / 4 - 0.5), h + 0.006), (w / 2, d * ((k + 0.5) / 4 - 0.5), h + 0.006), d / 4 - 0.008, 0.014, shade(RAW[1], r.uniform(0.9, 1.1)))
        m.place = keep
    crate((0.55, -0.22, z + 0.018), 8, 0.52, 0.38, 0.30); top = z + 0.018 + 0.320
    for i, (x, y, a, c) in enumerate(((0.44, -0.27, 12, 'Card3'), (0.50, -0.26, -4, 'Card7'), (0.56, -0.25, -18, 'Card15'), (0.66, -0.14, 60, 'CardBack'), (0.68, -0.15, 75, 'CardBack'))): keep, m.place = m.place, at((x, y, top + 0.001 + i * 0.0006), (-90, 0, a)); picture(m, c, (0, 0, 0), 0.063, 0.088); m.place = keep
    props.can(m, 'Cola', (0.36, -0.12, top)); crate((0.96, 0.70, z), 0, 0.56, 0.30, 0.34); [props.tape(m, 3 + i, (0.76 + i * 0.030, 0.62, z + 0.356)) for i in range(7)]; m.merge(stored('LavaLamp'), move(1.13, 0.68, z + 0.355) @ scale(0.8)); m.merge(stored('Boombox'), move(-0.42, 0.74, z) @ turn(z=-8) @ scale(0.9))
    lantern(m, (0.45, -0.25, F + 1.62), 0.85); beam(m, (0.45, -0.95, F + 1.645), (0.45, 0.9, F + 1.40), 0.03, 0.03, RAW[2])
