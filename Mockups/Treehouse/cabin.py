"""3. The cabin: what a parent who means it would build. Its porch is at -y, the trunk stands at (0, 0) to the left of it, with the stairs round it. The tree alone holds it up, so the lawn below stays free."""
from parts import *

F = 2.24; X0, X1, Y0, Y1 = 0.48, 2.62, -1.02, 1.10   # the cabin
PX, PY = 0.06, -1.98                                  # the porch: from there, and how far out
EAVE, PEAK = 1.38, 2.42; MID = (X0 + X1) / 2
WALLS, TRIM, SHAKE = ('#a8703c', '#b27a44', '#9c6636'), '#e9e2d0', ('#5e4a3c', '#6b5444', '#524036', '#74604e')
FACING, HOOKS = 270, ((X0 - 0.15, Y0 - 0.30, F + 1.42), (X1 + 0.2, Y0 - 0.25, F + 1.30))
LAMPS = [((MID, 0.05, F + 1.44), 26, 0.07, (1.0, 0.72, 0.42)), ((0.62, PY + 0.06, F + 1.12), 3.0, 0.05, (1.0, 0.68, 0.34)), ((X1 - 0.05, PY + 0.06, F + 1.12), 3.0, 0.05, (1.0, 0.68, 0.34)), ((MID, -0.55, F - 0.42), 5.0, 0.06, (1.0, 0.70, 0.38)), ((X1 - 0.42, 0.72, F + 0.33), 1.2, 0.05, (1.0, 0.36, 0.10))]
TRUNK = [(0, 0, -0.1, 0.42), (0.0, 0, 0.35, 0.31), (-0.02, 0.0, 1.4, 0.26), (0.02, 0.02, 2.8, 0.235), (-0.05, 0.05, 4.2, 0.20), (0.05, 0.1, 5.6, 0.11), (0.1, 0.1, 6.8, 0.03)]
LIMBS = [[(0, 0, 3.6, 0.14), (0.7, 0.1, 4.75, 0.105), (1.7, 0.2, 5.35, 0.085), (2.9, 0.29, 5.75, 0.06), (3.4, 0.35, 6.0, 0.03)], [(0, 0, 3.4, 0.14), (-0.75, -0.15, 4.05, 0.105), (-1.5, -0.3, 4.9, 0.03)], [(0, 0, 3.8, 0.13), (0.35, -0.9, 4.85, 0.10), (1.2, -1.6, 5.35, 0.085), (2.45, -1.86, 5.65, 0.06), (3.0, -1.95, 5.9, 0.03)], [(0, 0.05, 3.9, 0.12), (0.1, 0.9, 4.75, 0.10), (1.0, 1.5, 5.25, 0.085), (2.35, 1.55, 5.55, 0.06), (2.9, 1.6, 5.8, 0.03)]]
CLUMPS = [(0.1, 0.1, 6.7, 1.0), (2.6, 0.35, 6.0, 0.95), (1.4, 0.2, 6.1, 0.95), (-1.5, -0.3, 5.15, 0.92), (0.5, -1.45, 5.9, 0.88), (-0.4, 1.4, 5.6, 0.92), (-1.0, 0.8, 5.4, 0.7), (1.2, 1.2, 5.9, 0.8), (-0.7, -1.1, 5.7, 0.75), (1.7, -0.8, 6.1, 0.75), (2.5, -1.8, 6.05, 0.72), (1.3, -1.6, 5.95, 0.6), (2.4, 1.5, 5.95, 0.75), (1.2, 1.5, 5.8, 0.6), (-2.0, 0.1, 4.7, 0.5)]
# The ropes that carry it, from the branch to the deck.
TIES = [((2.45, -1.86, 5.63), (X1 + 0.07, PY + 0.10, F - 0.12)), ((2.9, 0.29, 5.73), (X1 + 0.28, 0.29, F - 0.12)), ((2.35, 1.55, 5.53), (X1 + 0.07, 1.42, F - 0.12))]
RISE = (PEAK - EAVE) / (MID - X0)
mix = lambda a, b, t: a + (b - a) * t


def round_window(m, c, rad, rot, trim=TRIM):
    keep, m.place = m.place, m.place @ at(c, rot); m.ring((0, 0, 0), rad, 0.034, 'Paint', trim, rot=(90, 0, 0), seg=36); [m.box((0, 0, 0), q, 'Paint', trim) for q in ((0.022, 0.022, 2 * rad), (2 * rad, 0.022, 0.022))]; m.place = keep


def Cabin():
    m = Model('Cabin'); r = random.Random(21); Oak(m, TRUNK, LIMBS); dark, wood = '#6b4a2e', ('#a9743f', '#b27f48', '#9c6b3a')
    # Nothing stands on the lawn: two heavy beams hold on to the trunk from both sides, knees from an iron band prop them up, and three ropes from the branches carry the far corners.
    iron = '#3a3a42'; low, under = 1.02, F - 0.345
    for y in (-0.29, 0.29): beam(m, (-0.46, y, F - 0.255), (X1 + 0.32 if y > 0 else X1 + 0.10, y, F - 0.255), 0.11, 0.20, dark, bevel=0.012); m.cyl((0, y * 1.20, F - 0.255), 0.045, 0.03, 'Steel', iron, rot=(90, 0, 0), seg=6)
    for z, q in ((low, 0.290), (F - 0.42, 0.262)): m.lathe([(q - 0.03, -0.055), (q + 0.012, -0.055), (q + 0.012, 0.055), (q - 0.03, 0.055)], 'Steel', iron, c=(0, 0, z), seg=32)
    for (ax, ay), (bx, by), w in (((0.23, -0.15), (1.72, -0.29), 0.12), ((0.23, 0.15), (1.72, 0.29), 0.12), ((0.16, -0.22), (1.20, -1.36), 0.10), ((0.14, 0.24), (0.86, 1.14), 0.10)):
        beam(m, (ax, ay, low + 0.02), (bx, by, under), w, w, dark, bevel=0.012); m.ball((ax * 1.12, ay * 1.12, low), (0.075, 0.075, 0.06), 'Steel', iron, seg=12)
    for x0_, x1_, y in ((0.26, X1 + 0.14, PY + 0.10), (0.60, 1.90, -1.36), (0.40, X1 + 0.14, 1.42)): beam(m, (x0_, y, F - 0.225), (x1_, y, F - 0.225), 0.10, 0.14, dark, bevel=0.01)
    for i in range(6): x = mix(0.32, X1 + 0.02, i / 5); beam(m, (x, PY + 0.02, F - 0.095), (x, 1.50, F - 0.095), 0.05, 0.12, shade(dark, 0.9))
    for a, b in TIES:
        a, b = V(*a), V(*b); rope(m, [a, b], 0.024, fine=0, seg=10); [m.ring(a + V(0, 0, 0.055 - 0.035 * k), 0.085 + 0.01 * k, 0.022, 'Cloth', ROPE, rot=(82, 0, 90 if abs(a.y) < 1 else 40), seg=18, sides=8) for k in range(3)]
        m.ring(b + V(0, 0, 0.03), 0.045, 0.013, 'Steel', iron, rot=(90, 0, 0), seg=18, sides=8); d = (a - b).normalized(); [m.tube([b + d * q, b + d * (q + 0.035)], 0.034, 'Cloth', shade(ROPE, 0.9), seg=10, caps=True) for q in (0.10, 0.15, 0.20)]
    floor(m, X0 - 0.06, X1 + 0.06, Y0, Y1 + 0.03, F, wood, r, along='y'); floor(m, PX, X1 + 0.06, PY, Y0, F, wood, r, along='x', wide=0.12)
    # The cabin: boards that overlap, white trim, a door, a wide window, and a round one under the ridge.
    long, deep = X1 - X0, Y1 - Y0; door, win = (0.20, 0.84, F, F + 1.42), (1.10, 1.92, F + 0.52, F + 1.22); gable = lambda z: (max(0, (z - F - EAVE) / RISE), long - max(0, (z - F - EAVE) / RISE)); eye = (long / 2 - 0.17, long / 2 + 0.17, F + 1.62, F + 1.96)
    lying(m, (X0, Y0), (X1, Y0), F, F + PEAK - 0.06, 0.112, WALLS, r, holes=[door, win, eye], ends=gable); lying(m, (X1, Y1), (X0, Y1), F, F + PEAK - 0.06, 0.112, WALLS, r, holes=[(0.65, 1.50, F + 0.62, F + 1.18), eye], ends=gable)
    side = (0.55, 1.45, F + 0.55, F + 1.12); lying(m, (X1, Y0), (X1, Y1), F, F + EAVE + 0.04, 0.112, WALLS, r, holes=[side]); lying(m, (X0, Y1), (X0, Y0), F, F + EAVE + 0.04, 0.112, WALLS, r)
    # Inside it's painted, which makes it a good deal lighter.
    q, pale = 0.035, ('#e6dcc4', '#ded3b8'); under = lambda s: F + min(PEAK - 0.10, EAVE - 0.02 + RISE * min(s, long - 2 * q - s)); less = lambda hs: [(a - q, b - q, c, d) for a, b, c, d in hs]
    upright(m, (X0 + q, Y0 + q), (X1 - q, Y0 + q), F, under, pale, r, holes=less([door, win, eye]), thick=0.014, mat='Paint'); upright(m, (X1 - q, Y1 - q), (X0 + q, Y1 - q), F, under, pale, r, holes=less([(0.65, 1.50, F + 0.62, F + 1.18), eye]), thick=0.014, mat='Paint')
    upright(m, (X1 - q, Y0 + q), (X1 - q, Y1 - q), F, lambda s: F + EAVE - 0.03, pale, r, holes=less([side]), thick=0.014, mat='Paint'); upright(m, (X0 + q, Y1 - q), (X0 + q, Y0 + q), F, lambda s: F + EAVE - 0.03, pale, r, thick=0.014, mat='Paint')
    for x in (X0, X1):
        for y in (Y0, Y1): post(m, x, y, F - 0.02, F + EAVE, 0.075, TRIM, mat='Paint')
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
    cx = X0 + (win[0] + win[1]) / 2; frame((cx, Y0, (win[2] + win[3]) / 2), (0, 0, 0), win[1] - win[0], win[3] - win[2], (2, 1), True); frame((X1, Y0 + (side[0] + side[1]) / 2, (side[2] + side[3]) / 2), (0, 0, 90), side[1] - side[0], side[3] - side[2], (2, 1), True); frame((X1 - 1.075, Y1, F + 0.90), (0, 0, 180), 0.85, 0.56, (1, 1))
    round_window(m, (MID, Y0 - 0.012, F + 1.79), 0.19, (0, 0, 0)); round_window(m, (MID, Y1 + 0.012, F + 1.79), 0.19, (0, 0, 180))
    # The door stands open, with a round light in it.
    a, b, hi = X0 + door[0], X0 + door[1], door[3]
    for x in (a - 0.03, b + 0.03): post(m, x, Y0 - 0.02, F, hi, 0.06, TRIM, mat='Paint')
    beam(m, (a - 0.12, Y0 - 0.022, hi + 0.035), (b + 0.12, Y0 - 0.022, hi + 0.035), 0.055, 0.08, TRIM, 'Paint'); keep, m.place = m.place, at((a + 0.005, Y0 - 0.03, F + 0.01), (0, 0, -104)); w, h = b - a - 0.01, hi - F - 0.02; teal = '#1f8a86'
    for i in range(5): x = (i + 0.5) * w / 5; [beam(m, (x, 0, lo), (x, 0, up), 0.034, w / 5 - 0.003, shade(teal, 0.94 + 0.04 * (i % 3)), 'Paint', bevel=0.004, up=(1, 0, 0)) for lo, up in cutout(0, h, [(h * 0.76 - 0.10, h * 0.76 + 0.10)] if i in (1, 2, 3) else [])]
    m.ring((w / 2, 0, h * 0.76), 0.115, 0.022, 'Paint', TRIM, rot=(90, 0, 0), seg=28); [m.box((w / 2, 0, h * 0.76), q, 'Paint', TRIM) for q in ((0.016, 0.02, 0.22), (0.22, 0.02, 0.016))]; [beam(m, (0.04, s * 0.022, z), (w - 0.04, s * 0.022, z), 0.012, 0.075, shade(teal, 0.8), 'Paint') for z in (0.18, 0.66) for s in (-1, 1)]; [m.ball((w - 0.06, s * 0.05, h * 0.48), 0.024, 'Steel', BRASS, seg=14) for s in (-1, 1)]; m.place = keep
    # The roof: shakes in rows, boards along the gable, a ridge, and the stove's pipe.
    over, y0, y1 = 0.26, Y0 - 0.32, Y1 + 0.22; ang = math.degrees(math.atan(RISE)); slope = math.hypot(MID - X0, PEAK - EAVE) + over; n = 11
    for s in (-1, 1):
        down = V(s * math.cos(math.radians(ang)), 0, -math.sin(math.radians(ang))); out = V(s * math.sin(math.radians(ang)), 0, math.cos(math.radians(ang))); top = V(MID, 0, F + PEAK + 0.03)
        m.quad([tuple(p) for p in (top + V(0, y0 + 0.03, 0), top + V(0, y1 - 0.03, 0), top + down * slope + V(0, y1 - 0.03, 0), top + down * slope + V(0, y0 + 0.03, 0))][::s], 'Panel', '#8a5a34'); m.quad([tuple(p + out * 0.02) for p in (top + V(0, y0, 0), top + V(0, y1, 0), top + down * slope + V(0, y1, 0), top + down * slope + V(0, y0, 0))][::-s], 'Panel', '#4a3a2e')
        for i in range(n):
            y = y0 - r.uniform(0, 0.05); d0 = slope * (n - i) / n + 0.035
            while y < y1: w_ = min(r.uniform(0.09, 0.17), y1 - y + 0.01); q = top + down * (d0 - 0.10 + r.uniform(-0.012, 0.012)) + out * (0.045 + 0.0 * i) + V(0, y + w_ / 2, 0); t = Matrix((( down.x, 0, out.x, q.x), (0, 1 if s > 0 else 1, 0, q.y), (down.z, 0, out.z, q.z), (0, 0, 0, 1))); keep, m.place = m.place, m.place @ t @ turn(y=5); m.box((0, 0, 0), (0.21, w_ - 0.006, 0.016), 'Panel', shade(r.choice(SHAKE), r.uniform(0.85, 1.15)), bevel=0.003, seg=1); m.place = keep; y += w_
        for y in (y0 - 0.012, y1 + 0.012): beam(m, top + V(0, y, 0.02), top + down * (slope + 0.03) + V(0, y, 0.02), 0.03, 0.13, TRIM, 'Paint')
        for i in range(5): y = mix(Y0 - 0.22, Y1 + 0.12, i / 4); beam(m, top + V(0, y, -0.045), top + down * (slope - 0.03) + V(0, y, -0.045), 0.04, 0.07, shade(dark, 1.1))
    beam(m, (MID, y0 - 0.03, F + PEAK + 0.075), (MID, y1 + 0.03, F + PEAK + 0.075), 0.16, 0.05, '#4a3a2e'); px, py = X1 - 0.42, 0.72; m.cyl((px, py, F + 1.93), 0.065, 2.64, 'Steel', '#4a4a52', seg=20); m.lathe([(0.085, 0), (0.13, 0.03), (0, 0.11)], 'Steel', '#4a4a52', c=(px, py, F + 3.30), seg=20); m.cyl((px, py, F + 3.24), 0.075, 0.03, 'Steel', '#6d6e73', seg=20)
    # The porch: posts with rope between them.
    y = PY + 0.05; ps = [(PX + 0.62, y), (1.34, y), (1.98, y), (X1 + 0.0, y), (X1 + 0.0, Y0 - 0.12)]
    for i, (x, q) in enumerate(ps): h = 1.22 if i in (0, 3) else 0.78; post(m, x, q, F - 0.12, F + h, 0.075, dark); m.box((x, q, F + h + 0.012), (0.10, 0.10, 0.024), 'Panel', shade(dark, 0.85), bevel=0.008)
    for (ax, ay), (bx, by) in zip(ps, ps[1:]):
        for z in (0.22, 0.46, 0.70): rope(m, hang((ax, ay, F + z), (bx, by, F + z), 0.03, 8), 0.014, fine=0); [m.ring((x_, y_, F + z), 0.052, 0.012, 'Cloth', ROPE, seg=14, sides=6) for x_, y_ in ((ax, ay), (bx, by))]
    for i in (0, 3): x, q = ps[i]; beam(m, (x, q, F + 1.17), (x, q - 0.0 + 0.22, F + 1.17), 0.03, 0.03, dark); lantern(m, (x, q + 0.17, F + 1.16), 1.05)
    # The stairs: round the trunk, from behind it to the porch.
    n, a0, sweep = 10, 118.0, 188.0; rad, tip = 0.98, []
    for i in range(n):
        z = F * (i + 1) / (n + 1); a = math.radians(a0 + sweep * (i + 0.5) / n); half = math.radians(sweep / n * 0.62); pts = [(0.20 * math.cos(a - half), 0.20 * math.sin(a - half)), (rad * math.cos(a - half), rad * math.sin(a - half)), (rad * 1.02 * math.cos(a), rad * 1.02 * math.sin(a)), (rad * math.cos(a + half), rad * math.sin(a + half)), (0.20 * math.cos(a + half), 0.20 * math.sin(a + half))]
        m.slab(pts, 0.05, 'Wood', shade(r.choice(wood), r.uniform(0.92, 1.08)), m=move(0, 0, z - 0.05), bevel=0.006); d = V(math.cos(a), math.sin(a), 0); beam(m, d * 0.22 + UP * (z - 0.42), d * 0.80 + UP * (z - 0.05), 0.055, 0.06, dark); p = d * (rad - 0.05); beam(m, p + UP * (z - 0.10), p + UP * (z + 0.72), 0.045, 0.045, dark); tip.append(p + UP * (z + 0.66))
    rope(m, tip + [V(PX + 0.62, y, F + 0.70)], 0.017, fine=4)
    # A lamp below, and lights along the gable.
    lantern(m, (MID, -0.55, F - 0.19), 1.15); fairy = ('#ffc46a',); [bulbs(m, (x0, y0 + 0.02, z0), (x1, y0 + 0.02, z1), 0.05, 5, fairy, big=1.1) for x0, z0, x1, z1 in ((X0 - 0.17, F + EAVE - 0.27, MID, F + PEAK - 0.10), (MID, F + PEAK - 0.10, X1 + 0.17, F + EAVE - 0.27))]
    m.merge(small_(stored('Telescope'), 0.95), move(2.28, PY + 0.42, F) @ turn(z=150)); sign(m, 'THE BRANCH OFFICE', (1.50, PY - 0.035, F - 0.125), 0.135, (0, 0, 0), '#e8dfc8', '#5a371f', high=0.20); inside(m, r, px, py); return m


def small_(t, tall):
    """A model, this tall and standing on the middle of its foot."""
    vs = np.array([v for b in t.bins.values() for v in b['v']]); lo, hi = vs.min(0), vs.max(0); k = tall / (hi[2] - lo[2]); o = Model('small'); o.merge(t, at((-(lo[0] + hi[0]) / 2 * k, -(lo[1] + hi[1]) / 2 * k, -lo[2] * k), size=k)); return o


def inside(m, r, px, py):
    z = F + 0.002; m.merge(lounge.Oval(1.35, 1.05, ('#2f6b5e', '#e8dfc8', '#c0392f', '#e8dfc8', '#e0a93a', '#e8dfc8', '#2f6b5e')), move(MID + 0.12, -0.18, z))
    # The stove, with a fire in it.
    keep, m.place = m.place, at((px, py, z), (0, 0, -32)); m.box((0, 0, 0.012), (0.56, 0.52, 0.024), 'Stone', '#8f8a80', bevel=0.006); [m.tube([(x, y, 0.02), (x * 0.9, y * 0.9, 0.15)], 0.016, 'Steel', '#2b2b30', seg=8) for x in (-0.15, 0.15) for y in (-0.12, 0.12)]; m.box((0, 0, 0.36), (0.40, 0.34, 0.44), 'Steel', '#3a3a42', bevel=0.025, seg=3); m.box((0, 0, 0.595), (0.45, 0.39, 0.03), 'Steel', '#2b2b30', bevel=0.010); m.box((0, -0.172, 0.36), (0.30, 0.02, 0.30), 'Steel', '#2b2b30', bevel=0.012); m.box((0, -0.184, 0.37), (0.21, 0.004, 0.19), 'Glow', '#d8560e', alpha=0.0); [m.box((x, -0.188, 0.37), (0.010, 0.006, 0.20), 'Steel', '#2b2b30') for x in (-0.05, 0.05)]; m.ball((0.13, -0.20, 0.30), 0.013, 'Steel', BRASS, seg=10)
    m.lathe([(0, 0), (0.07, 0.0), (0.085, 0.04), (0.06, 0.10), (0.02, 0.12), (0, 0.13)], 'Paint', '#c0392f', c=(-0.08, 0.02, 0.61), seg=22); m.tube([(-0.02, 0.0, 0.66), (0.04, -0.02, 0.70), (0.06, -0.03, 0.73)], [0.014, 0.010, 0.008], 'Paint', '#c0392f', seg=8); m.place = keep
    # A bench below the back window with cushions, a low table with a game on it, and shelves.
    y = Y1 - 0.30; x0, x1 = X0 + 0.06, X1 - 0.86; [upright(m, (x0, y - 0.25), (x1, y - 0.25), z, lambda s: z + 0.30, ('#a9743f', '#b27f48'), r, wide=0.16)]; beam(m, (x0, y, z + 0.315), (x1, y, z + 0.315), 0.54, 0.03, '#b98650'); lounge.puff(m, ((x0 + x1) / 2, y, z + 0.385), (x1 - x0 - 0.02, 0.52, 0.11), 'Cloth', '#2f6b5e', 0.04, (0, 0, 0.015)); [props.cushion(m, (x, y + 0.12, z + 0.60), (-18, 0, a), c, t, 0.32) for x, a, c, t in ((x0 + 0.22, 8, '#e0a93a', '#a87a20'), (x1 - 0.24, -9, '#a8432f', '#7a2f2a'))]; m.merge(stored('Teddy'), move((x0 + x1) / 2 - 0.02, y + 0.05, z + 0.44) @ scale(0.62))
    c = V(MID + 0.12, -0.20, z + 0.02); m.cyl(c + V(0, 0, 0.30), 0.27, 0.035, 'Wood', '#8a5a34', seg=32, bevel=0.008); [m.tube([c + V(0.17 * math.cos(a), 0.17 * math.sin(a), 0.29), c + V(0.22 * math.cos(a), 0.22 * math.sin(a), 0)], [0.020, 0.013], 'Panel', '#6b4a2e', seg=8) for a in (0.5, 2.6, 4.7)]
    for i in range(6):
        for j in range(6): m.box(c + V((i - 2.5) * 0.042, (j - 2.5) * 0.042, 0.322), (0.0415, 0.0415, 0.008), 'Panel', '#e8dfc8' if (i + j) % 2 else '#4e2f1d'); (i + j) % 2 == 0 and j in (0, 1, 4, 5) and m.cyl(c + V((i - 2.5) * 0.042, (j - 2.5) * 0.042, 0.332), 0.016, 0.010, 'Plastic', '#c0392f' if j < 3 else '#28507a', seg=16, bevel=0.002)
    x = X0 + 0.10
    for h in (0.78, 1.10): beam(m, (x, -0.52, F + h), (x, 0.42, F + h), 0.17, 0.028, '#8a5a34'); [beam(m, (x - 0.06, y_, F + h - 0.13), (x + 0.05, y_, F + h - 0.015), 0.03, 0.03, '#6b4a2e') for y_ in (-0.40, 0.30)]
    for i in range(9): props.tape(m, 8 + i, (x + 0.085, -0.46 + i * 0.030, F + 0.795), (0, 0, 90))
    m.merge(small_(stored('Books'), 0.17), move(x + 0.01, 0.18, F + 0.794) @ turn(z=90)); m.merge(stored('ToyRobot'), move(x, -0.30, F + 1.114) @ turn(z=80) @ scale(0.72)); m.merge(small_(stored('Plant'), 0.24), move(x, 0.26, F + 1.114)); m.merge(small_(stored('LavaLamp'), 0.24), move(x, -0.02, F + 1.114))
    keep, m.place = m.place, at((X1 - 0.022, -0.62, F + 1.12), (0, 0, -90)); picture(m, 'PosterSunrise', (0, 0, 0), 0.30, 0.44); m.place = keep; lantern(m, (MID, 0.05, F + 1.86), 1.2); rope(m, [(MID, 0.05, F + 1.86), (MID, 0.05, F + PEAK - 0.02)], 0.005)
