"""The factory hall and its two belts, and the light in it, worked out once in Blender. In this order (work/ keeps what lies between):

    python3 hall.py build [things]     the models -> Models.bytes; with `things`, those are made anew as well
    python3 hall.py things            only the things: the light needn't be done again
    python3 hall.py light [samples]    the light on everything that stands still   \\  side by side if you like
    python3 hall.py around [samples]   what the hall looks like all round          /
    python3 hall.py pack               -> Light.png, Around.png

The hall is the same from both ends: only the half behind Player 1's slots is made (z below 0), and drawn twice, the second time turned half
round. Metres, Unity's axes. Where the belt and the slots are has to match Place in Sim/Rules.cs.
"""
import math, os, sys, subprocess, time
import numpy as np
from clay import Mesh, paint, save, load, openness

HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.path.join(HERE, 'work'); RES = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'MixedSignals')
sys.path.insert(0, os.path.join(HERE, '..', 'Heist'))
MOUTH, END, HALF, TOP, RIM, APART, SLOT, WIDE, DEEP, MID = -3.9, 2.6, 0.26, 0.92, 0.985, 0.54, 0.47, 0.36, 0.27, -0.74
LONG, FAR, HIGH, SIZE = 9.0, 6.2, 4.4, 2048
LIGHT_TOP, GAIN, PANO = 4.0, 1.5, (1024, 512)       # the brightest the pictures hold (Belt.cginc has the same)
EYE = (0.0, 1.5, 0.0)

STEEL, SATIN, DULL = paint('#c9cccd', 0.66, 1.0), paint('#bcc0c1', 0.55, 1.0), paint('#a9aba9', 0.45, 1.0)
WHITE, CEIL, ENAMEL = paint('#dfe2e1', 0.25), paint('#e4e6e5', 0.1), paint('#e2e4e1', 0.62)
DARK, BLACK, RUBBER = paint('#2b2d30', 0.4), paint('#0b0c0d', 0.2), paint('#3a3c3f', 0.35)
FLOOR, SKIRT, JOINT = paint('#d9dcdb', 0.9), paint('#26282a', 0.5), paint('#b9bcbb', 0.6)
YELLOW, RED, GREEN = paint('#e9b51e', 0.55), paint('#d1331f', 0.7), paint('#1f9a5b', 0.7)
PANE, LAMP = paint('#f6fbff', 0.9, glow=1.0), paint('#fffaf0', 0.5, glow=1.0)


def bent(points, r=0.08, n=6):
    """A line through these with its corners rounded off, for pipes."""
    P = [np.array(p, float) for p in points]; out = [P[0]]
    for a, b, c in zip(P, P[1:], P[2:]):
        u, w = (a - b) / np.linalg.norm(a - b), (c - b) / np.linalg.norm(c - b)
        for t in np.linspace(0, 1, n): out.append((1 - t) ** 2 * (b + u * r) + 2 * t * (1 - t) * b + t * t * (b + w * r))
    return out + [P[-1]]


def prism(m, outline, x0, x1, mat, axis='x'):
    """A plate cut out along outline (points in z, y), from x0 to x1."""
    P = np.array(outline, float); n = len(P); area = sum(P[i][0] * P[(i + 1) % n][1] - P[(i + 1) % n][0] * P[i][1] for i in range(n)) / 2
    import mapbox_earcut as cut
    t = cut.triangulate_float64(P, np.array([n], 'u4')).reshape(-1, 3)
    put = (lambda q, x: np.stack([np.full(len(q), x), q[:, 1], q[:, 0]], 1)) if axis == 'x' else (lambda q, x: np.stack([q[:, 0], q[:, 1], np.full(len(q), x)], 1)); k = 0 if axis == 'x' else 2
    for x, s in ((x0, -1), (x1, 1)): w = np.zeros((n, 3)); w[:, k] = s; m.add(put(P, x), w, t, mat)
    for i in range(n):
        a, b = P[i], P[(i + 1) % n]; e = b - a
        if np.hypot(*e) < 1e-6: continue
        o = np.array([e[1], -e[0]]) * np.sign(area) / np.hypot(*e); q = np.concatenate([put(np.array([a, b]), x0), put(np.array([a, b]), x1)]); w = np.repeat([[0, o[1], o[0]] if axis == 'x' else [o[0], o[1], 0]], 4, 0)
        m.add(q, w, [(0, 1, 2), (1, 3, 2)], mat)


def bolt(m, at, axis='z', r=0.011): m.lathe([(r, 0.0), (r, 0.006), (0, 0.008)] if axis == 'y' else [(0, -0.008), (r, -0.006), (r, 0.0)], STEEL, at, axis, 8)


def line(m):
    """Player 1's belt from its housing to its end, without the rubber."""
    z = lambda v: v + MID
    b = lambda x0, x1, y0, y1, z0, z1, mat=SATIN, r=0.006: m.box((x0, y0, z(z0)), (x1, y1, z(z1)), mat, r, 1)
    x0, x1 = MOUTH - 0.3, END
    # The two side rails: a tall profile with a dark groove, and a rounded lip on top
    for s in (-1, 1):
        e = lambda a, c: tuple(sorted((s * a, s * c)))
        b(x0, x1, 0.80, 0.925, *e(HALF + 0.012, HALF + 0.045)); b(x0, x1, 0.775, 0.802, *e(HALF + 0.020, HALF + 0.040), BLACK); b(x0, x1, 0.665, 0.778, *e(HALF + 0.004, HALF + 0.055))
        m.tube([(x0, 0.931, z(s * (HALF + 0.028))), (x1, 0.931, z(s * (HALF + 0.028)))], 0.0135, STEEL, 10)
        if s < 0:
            for x in np.arange(-3.4, x1, 0.9): bolt(m, (x, 0.72, z(s * (HALF + 0.055))))
    b(x0 + 0.1, x1 - 0.12, 0.70, 0.755, -HALF, HALF, DULL)   # what the belt slides on, and its way back
    b(x0 + 0.1, x1 - 0.12, 0.800, 0.905, -HALF + 0.02, HALF - 0.02, DULL)
    # Legs: a pair each, joined low down, on round feet; a bracket under the rail
    for x in (-3.3, -1.65, 0.0, 1.65):
        for s in (-1, 1):
            c = s * (HALF - 0.005); b(x - 0.03, x + 0.03, 0.10, 0.68, c - 0.028, c + 0.028)
            m.tube([(x, 0.02, z(c)), (x, 0.12, z(c))], 0.012, STEEL, 8); m.lathe([(0.052, 0), (0.052, 0.008), (0.02, 0.024), (0.012, 0.026)], SATIN, (x, 0, z(c)), n=16)
            for d in (-1, 1): m.tube([(x + d * 0.02, 0.45, z(c)), (x + d * 0.23, 0.675, z(c))], 0.011, SATIN, 8)
        b(x - 0.02, x + 0.02, 0.24, 0.285, -HALF, HALF); b(x - 0.02, x + 0.02, 0.60, 0.64, -HALF, HALF)
    b(-3.3, 1.65, 0.245, 0.28, HALF - 0.02, HALF + 0.015)
    # The far end: a roller, its motor, and the box for what nobody took
    m.tube([(END - 0.03, 0.873, z(-HALF)), (END - 0.03, 0.873, z(HALF))], 0.046, STEEL, 20)
    m.lathe([(0, -0.15), (0.058, -0.15), (0.062, -0.14), (0.062, 0.0), (0.045, 0.03), (0.045, 0.07)], ENAMEL, (END - 0.06, 0.80, z(-HALF - 0.12)), 'z', 20); b(END - 0.12, END, 0.75, 0.85, -HALF - 0.09, -HALF - 0.04, DARK)
    bx0, bx1, bz = END + 0.03, END + 0.68, 0.33
    for a in ((bx0, bx1, 0.08, 0.66, -bz, -bz + 0.012), (bx0, bx1, 0.08, 0.66, bz - 0.012, bz), (bx0, bx0 + 0.012, 0.08, 0.60, -bz, bz), (bx1 - 0.012, bx1, 0.08, 0.66, -bz, bz), (bx0, bx1, 0.07, 0.085, -bz, bz)): b(*a, ENAMEL, 0.004)
    m.tube(bent([(bx0, 0.66, z(-bz)), (bx1, 0.66, z(-bz)), (bx1, 0.66, z(bz)), (bx0, 0.66, z(bz))], 0.03), 0.012, SATIN, 8)
    for x in (bx0 + 0.09, bx1 - 0.09):
        for s in (-1, 1): m.tube([(x, 0.035, z(s * (bz - 0.08) - 0.012)), (x, 0.035, z(s * (bz - 0.08) + 0.012))], 0.035, DARK, 14)

    # The housing it all comes out of: a steel block with its upper corners cut off, a frame round the mouth, and a pipe out of its top
    hx = MOUTH - 1.15; w, h, c = 0.47, 1.52, 0.13; hole = 0.285; top = 1.33
    def outline(g): return [(z(-w - g), 0.60), (z(-hole), 0.60), (z(-hole), top), (z(hole), top), (z(hole), 0.60), (z(w + g), 0.60), (z(w + g), h - c), (z(w - c + g), h + g), (z(-w + c - g), h + g), (z(-w - g), h - c)]
    prism(m, outline(0), hx, MOUTH - 0.05, SATIN); prism(m, outline(0.018), MOUTH - 0.05, MOUTH - 0.012, STEEL)
    for s in (-1, 1): b(MOUTH - 0.06, MOUTH + 0.025, 0.93, top + 0.045, *sorted((s * hole, s * (hole + 0.045))), STEEL, 0.008)
    b(MOUTH - 0.06, MOUTH + 0.025, top, top + 0.045, -hole - 0.045, hole + 0.045, STEEL, 0.008)
    m.panel([(hx + 0.35, 0.6, z(-hole)), (hx + 0.35, 0.6, z(hole)), (hx + 0.35, top, z(hole)), (hx + 0.35, top, z(-hole))], BLACK, looks=(1, 0, 0))
    for k in range(6): c0 = -hole + 0.01 + k * 0.0945; b(MOUTH - 0.10, MOUTH - 0.094, 1.17, top + 0.02, c0, c0 + 0.088, RUBBER, 0.002)
    for s, x in ((-1, hx + 0.08), (1, hx + 0.08), (-1, MOUTH - 0.12), (1, MOUTH - 0.12)): b(x - 0.03, x + 0.03, 0.02, 0.61, s * (w - 0.07) - 0.03, s * (w - 0.07) + 0.03); m.lathe([(0.05, 0), (0.05, 0.01), (0.02, 0.024)], SATIN, (x, 0, z(s * (w - 0.07))), n=14)
    m.tube([(hx + 0.55, h - 0.02, z(-0.12)), (hx + 0.55, HIGH, z(-0.12))], 0.055, STEEL, 20); m.lathe([(0.10, 0), (0.10, 0.015), (0.056, 0.02)], SATIN, (hx + 0.55, h, z(-0.12)), n=20)
    m.lathe([(0.10, 0), (0.10, 0.02)], WHITE, (hx + 0.55, HIGH - 0.02, z(-0.12)), n=20)
    b(hx + 0.3, hx + 0.9, 0.85, 1.25, -w - 0.09, -w + 0.01, ENAMEL, 0.012); b(hx + 0.36, hx + 0.84, 0.90, 1.20, -w - 0.098, -w - 0.085, DARK, 0.004)
    for k, col in enumerate((GREEN, RED)): m.lathe([(0.027, 0), (0.027, 0.012), (0.019, 0.014), (0.019, 0.026), (0, 0.030)], col, (MOUTH - 0.012, 1.36 - k * 0.075, z(-0.385)), 'x', 16)
    for y in (0.72, 1.0, 1.28):
        for s in (-1, 1): bolt(m, (MOUTH - 0.03 + 0.02, y, z(s * 0.45)), 'z', 0.0)

    # The bank of slots, this side of it. Holes in a steel top, white lips round them, and a chute below each
    y0, y1 = 0.12, RIM; near, far = SLOT - 0.155, -MID; xs = [(k - 2.5) * APART for k in range(6)]; e0, e1 = xs[0] - 0.30, xs[-1] + 0.30
    z0, z1 = SLOT - DEEP / 2, SLOT + DEEP / 2
    b(e0, e1, y1 - 0.02, y1, near, z0, SATIN, 0.004); b(e0, e1, y1 - 0.02, y1, z1, far, SATIN, 0.004)
    edge = [e0] + [v for x in xs for v in (x - WIDE / 2, x + WIDE / 2)] + [e1]
    for a, c in zip(edge[::2], edge[1::2]): b(a, c, y1 - 0.02, y1, z0, z1, SATIN, 0.002)
    for i, x in enumerate(xs):
        t = i == 5; a, c, lip = x - WIDE / 2, x + WIDE / 2, 0.018
        for k, q in enumerate(((a - lip, c + lip, z0 - lip, z0 + 0.004), (a - lip, c + lip, z1 - 0.004, z1 + lip), (a - lip, a + 0.004, z0, z1), (c - 0.004, c + lip, z0, z1))):
            if not t: b(q[0], q[1], y1 - 0.01, y1 + 0.012, q[2], q[3], WHITE, 0.005); continue
            ax = 0 if k < 2 else 1; n = 11 if ax == 0 else 7; g = np.linspace(q[ax * 2], q[ax * 2 + 1], n + 1)
            for j in range(n): r = list(q); r[ax * 2], r[ax * 2 + 1] = g[j], g[j + 1]; b(r[0], r[1], y1 - 0.01, y1 + 0.012, r[2], r[3], YELLOW if j % 2 == 0 else DARK, 0.003)
        for q, look in (((a, z0, c, z0), (0, 0, 1)), ((a, z1, c, z1), (0, 0, -1)), ((a, z0, a, z1), (1, 0, 0)), ((c, z0, c, z1), (-1, 0, 0))): m.panel([(q[0], 0.35, z(q[1])), (q[2], 0.35, z(q[3])), (q[2], y1, z(q[3])), (q[0], y1, z(q[1]))], DULL if not t else DARK, cut=(2, 4), looks=look)
        m.panel([(a, 0.35, z(z0)), (c, 0.35, z(z0)), (c, 0.35, z(z1)), (a, 0.35, z(z1))], BLACK, looks=(0, 1, 0))
        b(x - 0.245, x + 0.245, y0 + 0.03, y1 - 0.055, near - 0.012, near + 0.004, ENAMEL, 0.006)
    b(e0, e1, y0, y1 - 0.02, near, near + 0.01, SATIN, 0.004); b(e0, e0 + 0.02, y0, y1, near, far, SATIN, 0.004); b(e1 - 0.02, e1, y0, y1, near, far, SATIN, 0.004); b(e0 + 0.05, e1 - 0.05, 0.0, y0, near + 0.05, far, DARK, 0.004)
    # What the plates hang on: posts and a rail, and a housing behind each plate
    for x in [e0 + 0.03] + [(xs[k] + xs[k + 1]) / 2 for k in range(5)] + [e1 - 0.03]: b(x - 0.014, x + 0.014, y1, 1.30, far - 0.034, far, STEEL, 0.004)
    b(e0, e1, 1.285, 1.315, far - 0.045, far, STEEL, 0.006)


def machines(m):
    """What stands further back. Seen from Player 2's belt, over their rival's head."""
    z = 0
    def cabinet(x, zz, w, d, h, mat=SATIN):
        m.box((x - w / 2, 0.10, zz - d / 2), (x + w / 2, h, zz + d / 2), mat, 0.012, 1); m.box((x - w / 2 + 0.05, 0, zz - d / 2 + 0.05), (x + w / 2 - 0.05, 0.1, zz + d / 2 - 0.05), DARK, 0.005, 1); f = zz + d / 2
        m.box((x - w / 2 + 0.05, 0.16, f), (x - 0.01, h - 0.06, f + 0.012), ENAMEL if mat is SATIN else SATIN, 0.005, 1); m.box((x + 0.01, 0.16, f), (x + w / 2 - 0.05, h - 0.06, f + 0.012), ENAMEL if mat is SATIN else SATIN, 0.005, 1)
        for s in (-1, 1): m.tube([(x + s * 0.05, h * 0.45, f + 0.035), (x + s * 0.05, h * 0.68, f + 0.035)], 0.009, STEEL, 8)
    def hopper(x, y, zz, r, h):
        m.lathe([(0.05, 0), (0.05, 0.10), (r, h * 0.55), (r, h), (r + 0.012, h), (r + 0.012, h - 0.02)], STEEL, (x, y, zz), n=36); m.lathe([(r + 0.004, h), (r - 0.01, h), (0.05, 0.16)], DULL, (x, y, zz), n=36)
    # A mixer with two drums on a cabinet
    x, zz = 3.9, -3.7; cabinet(x, zz, 1.7, 0.85, 0.92, ENAMEL)
    for dx in (-0.18, 0.40): m.lathe([(0.235, 0), (0.235, 0.62), (0.25, 0.62), (0.25, 0.65), (0.0, 0.67)], STEEL, (x + dx, 1.30, zz), n=40); m.tube([(x + dx, 0.92, zz), (x + dx, 1.3, zz)], 0.13, SATIN, 24)
    m.lathe([(0, -0.07), (0.26, -0.07), (0.27, -0.05), (0.27, 0.05), (0.24, 0.07), (0.10, 0.075), (0.08, 0.13), (0, 0.13)], SATIN, (x - 0.50, 1.24, zz + 0.12), 'z', 40)
    for k in range(4): t = k * np.pi / 2 + 0.4; m.tube([(x - 0.50, 1.24, zz + 0.24), (x - 0.50 + 0.17 * np.cos(t), 1.24 + 0.17 * np.sin(t), zz + 0.24)], 0.011, STEEL, 8)
    m.box((x - 0.72, 0.92, zz - 0.25), (x + 0.62, 1.02, zz + 0.25), DULL, 0.02, 1); m.tube(bent([(x + 0.40, 1.1, zz), (x + 0.78, 1.1, zz), (x + 0.78, 0.92, zz)], 0.07), 0.03, STEEL, 12)
    # A filling machine with a funnel
    x, zz = 6.7, -2.4; cabinet(x, zz, 1.5, 1.1, 1.05); hopper(x - 0.25, 1.38, zz, 0.36, 0.55); m.box((x - 0.5, 1.05, zz - 0.28), (x + 0.0, 1.40, zz + 0.28), ENAMEL, 0.02, 1); m.box((x + 0.15, 1.05, zz - 0.35), (x + 0.68, 1.62, zz + 0.35), SATIN, 0.02, 1); m.box((x + 0.21, 1.22, zz + 0.35), (x + 0.62, 1.54, zz + 0.36), DARK, 0.004, 1)
    for k, c in enumerate((GREEN, RED, YELLOW)): m.lathe([(0.02, 0), (0.02, 0.012), (0, 0.016)], c, (x + 0.29 + k * 0.10, 1.13, zz + 0.35), 'z', 12)
    # Pipes that go up, over and down again
    for k, (r, h) in enumerate(((0.045, 2.55), (0.04, 2.30))): d = 0.16 * k; m.tube(bent([(5.05 + d, 0, -1.75), (5.05 + d, h, -1.75), (8.25 - d, h, -1.75), (8.25 - d, 0, -1.75)], 0.28, 9), r, STEEL, 18, caps=False)
    for xx in (5.05, 8.25): m.lathe([(0.09, 0), (0.09, 0.012), (0.05, 0.03)], SATIN, (xx, 0, -1.75), n=18)
    # Two tanks at the other end, with a walkway of pipes between them
    for xx, r in ((-6.6, 0.62), (-4.9, 0.62)):
        zz = -4.6; m.lathe([(0.06, 0.38), (0.10, 0.42), (r, 0.72), (r, 2.25), (r * 0.92, 2.42), (r * 0.6, 2.55), (0.14, 2.60), (0.14, 2.72), (0, 2.73)], STEEL, (xx, 0, zz), n=56)
        for y in (0.76, 1.5, 2.22): m.lathe([(r + 0.001, y - 0.018), (r + 0.012, y - 0.014), (r + 0.012, y + 0.014), (r + 0.001, y + 0.018)], SATIN, (xx, 0, zz), n=56)
        for k in range(4): t = k * np.pi / 2 + np.pi / 4; m.tube([(xx + np.cos(t) * r * 0.9, 0, zz + np.sin(t) * r * 0.9), (xx + np.cos(t) * r * 0.9, 0.95, zz + np.sin(t) * r * 0.9)], 0.035, SATIN, 12)
        m.lathe([(0, 0.05), (0.10, 0.04), (0.12, 0.0), (0.135, 0.0), (0.135, -0.02)][::-1], DARK, (xx, 1.75, zz + r - 0.005), 'z', 24)
    m.tube(bent([(-6.6, 2.7, -4.6), (-6.6, 3.1, -4.6), (-4.9, 3.1, -4.6), (-4.9, 2.7, -4.6)], 0.16, 8), 0.05, STEEL, 16); m.tube(bent([(-4.9, 0.40, -4.6), (-4.9, 0.22, -4.6), (-3.2, 0.22, -4.6), (-3.2, 0.22, -5.95)], 0.12, 8), 0.045, STEEL, 16)
    # A trolley with trays, and a switch cabinet on the wall
    x, zz = -1.9, -4.9
    for sx in (-0.38, 0.38):
        for sz in (-0.27, 0.27): m.tube([(x + sx, 0.09, zz + sz), (x + sx, 1.75, zz + sz)], 0.014, STEEL, 8); m.tube([(x + sx - 0.012, 0.045, zz + sz), (x + sx + 0.012, 0.045, zz + sz)], 0.045, DARK, 14)
    for k in range(6): m.box((x - 0.37, 0.25 + k * 0.27, zz - 0.26), (x + 0.37, 0.275 + k * 0.27, zz + 0.26), SATIN, 0.008, 1)
    m.box((0.62, 0.9, -FAR), (1.32, 2.0, -FAR + 0.22), ENAMEL, 0.012, 1); m.box((0.66, 0.94, -FAR + 0.22), (1.28, 1.96, -FAR + 0.232), WHITE, 0.004, 1); m.tube([(0.97, 2.0, -FAR + 0.1), (0.97, HIGH, -FAR + 0.1)], 0.03, SATIN, 10)


def room(m):
    """Half of the hall: a long wall with windows, half of the two others, the ceiling and its lamps."""
    W, thick = 1.75, 0.34; lo, hi = 1.05, 3.15; xs = [-7.2, -3.9, -0.6 + 0.0, 2.7, 6.0]; xs = [-7.0, -3.5, 3.5, 7.0]
    e = -LONG
    P = lambda c, mat, look, cut=(4, 4): m.panel(c, mat, cut=cut, looks=look)
    spans = []
    for x in xs + [None]:
        r = LONG if x is None else x - W / 2
        spans.append((e, r)); e = 0 if x is None else x + W / 2
    for a, b in spans: P([(a, 0, -FAR), (b, 0, -FAR), (b, HIGH, -FAR), (a, HIGH, -FAR)], WHITE, (0, 0, 1), (6, 8))
    for x in xs:
        a, b, back = x - W / 2, x + W / 2, -FAR - thick
        P([(a, 0, -FAR), (b, 0, -FAR), (b, lo, -FAR), (a, lo, -FAR)], WHITE, (0, 0, 1)); P([(a, hi, -FAR), (b, hi, -FAR), (b, HIGH, -FAR), (a, HIGH, -FAR)], WHITE, (0, 0, 1))
        P([(a, lo, -FAR), (b, lo, -FAR), (b, lo, back), (a, lo, back)], WHITE, (0, 1, 0)); P([(a, hi, -FAR), (b, hi, -FAR), (b, hi, back), (a, hi, back)], WHITE, (0, -1, 0))
        for s, q in ((1, a), (-1, b)): P([(q, lo, -FAR), (q, lo, back), (q, hi, back), (q, hi, -FAR)], WHITE, (s, 0, 0))
        P([(a, lo, back), (b, lo, back), (b, hi, back), (a, hi, back)], PANE, (0, 0, 1), (1, 1))
        for q in (a, x - 0.022, b - 0.045): m.box((q, lo, back), (q + 0.045, hi, back + 0.05), WHITE, 0.004, 1)
        for q in (lo, hi - 0.045): m.box((a, q, back), (b, q + 0.045, back + 0.05), WHITE, 0.004, 1)
        m.box((a - 0.03, lo - 0.035, -FAR - 0.05), (b + 0.03, lo, -FAR + 0.035), WHITE, 0.006, 1)
    # Pillars, beams, and a dark skirting board
    for x in (-8.85, -5.25, -1.75, 1.75, 5.25, 8.85): m.box((x - 0.24, 0, -FAR - 0.02), (x + 0.24, HIGH, -FAR + 0.24), WHITE, 0.01, 1); m.box((x - 0.255, 0, -FAR - 0.02), (x + 0.255, 0.13, -FAR + 0.255), SKIRT, 0.006, 1); m.box((x - 0.20, HIGH - 0.40, -FAR), (x + 0.20, HIGH + 0.02, 0.0), CEIL, 0.01, 1)
    m.box((-LONG, 0, -FAR), (LONG, 0.13, -FAR + 0.018), SKIRT, 0.004, 1)
    # The walls at both ends. One has a wide window, the other a door
    for s in (-1, 1):
        x = s * LONG
        if s < 0:
            a, b, y0, y1 = -5.3, -2.3, 1.7, 3.5
            for q in ((-FAR, a, 0, HIGH), (b, 0, 0, HIGH), (a, b, 0, y0), (a, b, y1, HIGH)): P([(x, q[2], q[0]), (x, q[2], q[1]), (x, q[3], q[1]), (x, q[3], q[0])], WHITE, (-s, 0, 0), (6, 6))
            back = x + s * thick; P([(back, y0, a), (back, y0, b), (back, y1, b), (back, y1, a)], PANE, (-s, 0, 0), (1, 1))
            P([(x, y0, a), (x, y0, b), (back, y0, b), (back, y0, a)], WHITE, (0, 1, 0)); P([(x, y1, a), (x, y1, b), (back, y1, b), (back, y1, a)], WHITE, (0, -1, 0))
            for q, w in ((a, 1), (b, -1)): P([(x, y0, q), (back, y0, q), (back, y1, q), (x, y1, q)], WHITE, (0, 0, w))
            for q in (a, (a + b) / 2 - 0.022, b - 0.045): m.box((min(back, back - s * 0.05), y0, q), (max(back, back - s * 0.05), y1, q + 0.045), WHITE, 0.004, 1)
        else:
            P([(x, 0, -FAR), (x, 0, 0), (x, HIGH, 0), (x, HIGH, -FAR)], WHITE, (-s, 0, 0), (12, 8))
            m.box((x - 0.05, 0, -4.9), (x, 2.35, -3.1), SATIN, 0.008, 1); m.box((x - 0.06, 0.03, -4.82), (x - 0.045, 2.27, -4.01), ENAMEL, 0.004, 1); m.box((x - 0.06, 0.03, -3.99), (x - 0.045, 2.27, -3.18), ENAMEL, 0.004, 1)
            for q in (-4.42, -3.58): m.box((x - 0.066, 1.25, q - 0.16), (x - 0.058, 1.85, q + 0.16), DARK, 0.003, 1)
        m.box((min(x, x - s * 0.018), 0, -FAR), (max(x, x - s * 0.018), 0.13, 0.0), SKIRT, 0.004, 1)
    P([(-LONG, HIGH, -FAR), (LONG, HIGH, -FAR), (LONG, HIGH, 0), (-LONG, HIGH, 0)], CEIL, (0, -1, 0), (18, 8))
    # Long lamps in rows along the belts, on wires, and a duct
    for zz in (-1.35, -3.5):
        m.box((-LONG + 0.4, 3.52, zz - 0.045), (LONG - 0.4, 3.60, zz + 0.045), WHITE, 0.008, 1)
        for k in range(8):
            x = -7.7 + k * 2.2; m.box((x - 0.78, 3.495, zz - 0.034), (x + 0.78, 3.525, zz + 0.034), LAMP, 0.006, 1)
            m.tube([(x + 1.1, 3.6, zz), (x + 1.1, HIGH, zz)], 0.004, DULL, 5, caps=False)
    m.tube([(-LONG, 3.85, -5.35), (LONG, 3.85, -5.35)], 0.21, SATIN, 28, caps=False)
    for x in np.arange(-8, 8.1, 2): m.lathe([(0.212, -0.02), (0.225, -0.016), (0.225, 0.016), (0.212, 0.02)], SATIN, (x, 3.85, -5.35), 'x', 28); m.tube([(x, 4.05, -5.35), (x, HIGH, -5.35)], 0.006, DULL, 5, caps=False)


def ground():
    m = Mesh(); m.panel([(-LONG, 0, -FAR), (LONG, 0, -FAR), (LONG, 0, 0), (-LONG, 0, 0)], FLOOR, cut=(36, 12), looks=(0, 1, 0)); return m


def rubber():
    """The belt itself. uv: across, and metres along it. It goes round the roller at the end."""
    m = Mesh(); q = lambda x, y, z: (x, y, z); n = 30; y = TOP
    m.panel([(MOUTH - 0.8, y, -HALF), (MOUTH - 0.8, y, HALF), (END - 0.03, y, HALF), (END - 0.03, y, -HALF)], paint('#e9ebe8', 0.45), [(0, MOUTH - 0.8), (1, MOUTH - 0.8), (1, END - 0.03), (0, END - 0.03)], cut=(4, n), looks=(0, 1, 0))
    a = np.linspace(0, np.pi * 0.75, 9); x = END - 0.03 + 0.047 * np.sin(a); h = y - 0.047 + 0.047 * np.cos(a); at, way, uv = [], [], []
    for s in (-1, 1): at += list(zip(x, h, np.full(9, s * HALF))); way += list(zip(np.sin(a), np.cos(a), np.zeros(9))); uv += [((s + 1) / 2, END - 0.03 + t * 0.047) for t in a]
    m.add(at, way, [t for k in range(8) for t in ((k, k + 1, k + 9), (k + 1, k + 10, k + 9))], paint('#e9ebe8', 0.45), uv)
    return m.done()


PW, PH = 0.244, 0.0915  # half of a plate


def sign():
    """The frame of a plate, standing on its middle; the plate itself in two halves, hinged at y = 0."""
    m = Mesh(); w, h = PW, PH
    m.box((-w - 0.012, -h - 0.012, 0.006), (w + 0.012, h + 0.012, 0.030), DARK, 0.004, 1)
    for s in (-1, 1): m.box((-w - 0.012, min(s * (h + 0.002), s * (h + 0.013)), -0.012), (w + 0.012, max(s * (h + 0.002), s * (h + 0.013)), 0.02), SATIN, 0.003, 1); m.box((min(s * (w + 0.002), s * (w + 0.013)), -h - 0.012, -0.012), (max(s * (w + 0.002), s * (w + 0.013)), h + 0.012, 0.02), SATIN, 0.003, 1)
    out = [m.done()]
    for up in (1, -1):
        f = Mesh(); g = 0.0008; y0, y1 = (g, h) if up > 0 else (-h, -g); v0, v1 = (0.5, 1) if up > 0 else (0, 0.5)
        f.panel([(-w, y0, 0), (w, y0, 0), (w, y1, 0), (-w, y1, 0)], paint('#ffffff', 0.35), [(0, v0), (1, v0), (1, v1), (0, v1)], looks=(0, 0, -1)); out.append(f.done())
    return out


def lid():
    m = Mesh(); m.box((-0.195, 0, -0.15), (0.195, 0.016, 0.15), SATIN, 0.006); m.box((-0.06, 0.016, -0.10), (0.06, 0.03, -0.085), DARK, 0.005); return m.done()


def corners(m):
    """Triangles of their own as a mesh for the light map, with uv from xatlas. -> hall, floor"""
    import xatlas
    t = time.time(); at, way, col, look, uv, tris = m.done()
    glow = look[tris[:, 0], 2] > 0.5; p = at[tris]; big = np.linalg.norm(np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0]), axis=1) > 1e-9; tris, glow = tris[big], glow[big]
    lit = tris[~glow]
    # The closer to the players, the finer
    from scipy.sparse import coo_matrix; from scipy.sparse.csgraph import connected_components
    e = np.concatenate([lit[:, :2], lit[:, 1:]]); n, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(at), len(at))), directed=False)
    mid = np.zeros((n, 3)); lo = np.full((n, 3), 1e9); hi = -lo; np.minimum.at(lo, which, at); np.maximum.at(hi, which, at); mid = (lo + hi) / 2; near = np.clip(-(hi[:, 2] + 1.6) / 2.5, 0, 1); k = 1.0 - 0.72 * near; k[lo[:, 1] > 2.2] = 0.22
    longest = (hi - lo).max(1); k[longest < 0.10] *= 0.6; k[(hi[:, 1] < 0.001)] = 0.75; w = k[which][:, None]
    a = xatlas.Atlas(); a.add_mesh((at * w).astype('f4'), lit.astype('u4'), way.astype('f4')); c, o = xatlas.ChartOptions(), xatlas.PackOptions(); c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 0.5, 6.0; o.resolution, o.padding, o.bilinear, o.rotate_charts = SIZE, 2, True, True; low, high, o.texels_per_unit = 10.0, 400.0, 90.0
    for _ in range(9):
        a.generate(c, o); ok = a.atlas_count == 1
        if ok: low = o.texels_per_unit
        else: high = o.texels_per_unit
        if ok and high - low < 3: break
        o.texels_per_unit = low if high - low < 3 else (low + high) / 2
    print(f'{len(tris)} triangles, {o.texels_per_unit * 1:.0f} texels a metre, {a.utilization:.0%} full, {time.time() - t:.0f} s')
    old, idx, muv = a[0]; idx = idx.astype('i4'); off = len(old); glowing, back = np.unique(tris[glow], return_inverse=True)
    A = [np.concatenate([x[old], x[glowing]]) for x in (at, way, col, look)]; UV = np.concatenate([muv, np.zeros((len(glowing), 2), 'f4')]).astype('f4'); T = np.concatenate([idx, back.reshape(-1, 3) + off])
    ground_ = (A[0][T][:, :, 1] < 1e-6).all(1) & (A[1][T][:, 0, 1] > 0.99); out = {}
    for name, keep in (('hall', ~ground_), ('floor', ground_)): u, i = np.unique(T[keep], return_inverse=True); out[name] = (*[x[u] for x in A], UV[u], i.reshape(-1, 3))
    return out


def half():
    m = Mesh(); line(m); machines(m); room(m); g = ground().done(); m.add(g[0], g[1], g[5], FLOOR); return m


def build(*a):
    os.makedirs(WORK, exist_ok=True)
    if 'things' in a or not os.path.exists(os.path.join(WORK, 'things.bytes')): subprocess.run([sys.executable, 'things.py'], cwd=HERE, check=True)
    all_ = load(os.path.join(WORK, 'things.bytes')); all_.update(corners(half())); all_['belt'] = rubber(); all_['sign'], all_['upper'], all_['lower'] = sign(); all_['lid'] = lid()
    print(save(os.path.join(RES, 'Models.bytes'), all_), 'bytes')


def things():
    """Only the things anew. The hall stays as it is, and with it the light that was worked out for it."""
    subprocess.run([sys.executable, 'things.py'], cwd=HERE, check=True); p = os.path.join(RES, 'Models.bytes'); old = load(p); print(save(p, {**load(os.path.join(WORK, 'things.bytes')), **{k: old[k] for k in ('hall', 'floor', 'belt', 'sign', 'upper', 'lower', 'lid')}}), 'bytes')


# ---------------------------------------------------------------- light

def scene(samples, colours=True):
    import bpy
    from mathutils import Matrix
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.context.preferences.filepaths.save_version = 0; sc = bpy.context.scene; got = load(os.path.join(RES, 'Models.bytes')); u = lambda a: np.stack([-a[:, 0], -a[:, 2], a[:, 1]], 1)  # Unity -> Blender
    mats = {}
    for name, glow, metal in (('plain', 0, 0), ('metal', 0, 1), ('glow', 1, 0)):
        x = mats[name] = bpy.data.materials.new(name); x.use_nodes = True; b = x.node_tree.nodes['Principled BSDF']; c = x.node_tree.nodes.new('ShaderNodeVertexColor'); c.layer_name = 'Col'; x.node_tree.links.new(c.outputs[0], b.inputs['Base Color'])
        b.inputs['Roughness'].default_value = 0.35 if metal else 0.6
        if metal and colours: b.inputs['Metallic'].default_value = 1
        if glow: x.node_tree.links.new(c.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 5.0
    obs = []
    for name in ('hall', 'floor', 'belt'):
        at, way, col, look, uv, tris = got[name]; me = bpy.data.meshes.new(name); at = at.copy()
        if name == 'belt': at[:, 2] += MID
        me.from_pydata(u(at).tolist(), [], tris[:, ::-1].tolist()); me.uv_layers.new(name='Light').data.foreach_set('uv', uv[tris[:, ::-1].ravel()].ravel()); lin = np.where(col[:, :3] <= 0.04045, col[:, :3] / 12.92, ((col[:, :3] + 0.055) / 1.055) ** 2.4)
        me.attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.concatenate([lin, np.ones((len(lin), 1))], 1).astype('f4').ravel())
        for k in ('plain', 'metal', 'glow'): me.materials.append(mats[k])
        me.polygons.foreach_set('material_index', np.where(look[tris[:, 0], 2] > 0.5, 2, np.where(look[tris[:, 0], 1] > 0.5, 1, 0))); me.normals_split_custom_set_from_vertices(u(way).tolist()); me.update()
        o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); obs.append(o); q = bpy.data.objects.new(name + ' 2', me); q.matrix_world = Matrix.Rotation(math.pi, 4, 'Z'); sc.collection.objects.link(q)
    import bake as heist
    heist.cycles(samples); sc.cycles.use_light_tree = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1); sc.render.threads_mode = 'FIXED'; sc.render.threads = 4
    def area(p, way, a, b, watt, colour):
        for half_ in (0, 1):
            l = bpy.data.lights.new('l', 'AREA'); l.shape, l.size, l.size_y, l.energy, l.color = 'RECTANGLE', a, b, watt * 0.21, colour; o = bpy.data.objects.new('l', l); m = Matrix.LocRotScale(p, way, None); o.matrix_world = Matrix.Rotation(math.pi * half_, 4, 'Z') @ m; sc.collection.objects.link(o); o.visible_camera = o.visible_glossy = False
    from mathutils import Vector
    aim = lambda v: Vector(v).to_track_quat('-Z', 'Y')
    for x in (-7.0, -3.5, 3.5, 7.0): area(Vector((-x, FAR + 0.25, 2.1)), aim((0, -1, -0.25)), 1.6, 2.0, 420, (0.93, 0.97, 1.0))
    area(Vector((LONG + 0.25, 3.8, 2.6)), aim((-1, 0, -0.2)), 2.8, 1.7, 420, (0.93, 0.97, 1.0))
    for zz in (-1.35, -3.5):
        for k in range(8): area(Vector((7.7 - k * 2.2, -zz, 3.48)), aim((0, 0, -1)), 1.56, 0.07, 30, (1.0, 0.965, 0.91))
    for x in mats.values():
        if x.name == 'glow' and not colours: x.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 0.0
    return sc, obs, heist


def light(samples=64):
    import bpy
    t = time.time(); sc, obs, heist = scene(int(samples), False); im = bpy.data.images.new('bake', SIZE, SIZE, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    bpy.ops.object.select_all(action='DESELECT')
    for o in obs[:2]: o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
    np.save(os.path.join(WORK, 'light.npy'), heist.pixels(im).astype('f2')); print(f'light {time.time() - t:.0f} s')


def around(samples=96):
    import bpy
    t = time.time(); sc, obs, heist = scene(int(samples)); cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam); sc.camera = cam
    # The belts are too close to be in it
    for o in bpy.data.objects:
        if o.type != 'MESH': continue
        if o.name.startswith('belt'): o.hide_render = True
    import bmesh
    me = obs[0].data; b = bmesh.new(); b.from_mesh(me); bmesh.ops.delete(b, geom=[v for v in b.verts if v.co.y < 1.25 and v.co.z < 3.4 and abs(v.co.x) < 5.2], context='VERTS'); b.to_mesh(me); b.free()
    cam.data.type, cam.data.panorama_type = 'PANO', 'EQUIRECTANGULAR'; cam.location = (-EYE[0], -EYE[2], EYE[1]); cam.rotation_euler = (math.pi / 2, 0, 0)
    sc.render.resolution_x, sc.render.resolution_y = PANO; sc.view_settings.view_transform = 'Raw'; sc.render.image_settings.file_format, sc.render.image_settings.color_depth = 'OPEN_EXR', '16'; sc.cycles.use_denoising = True
    path = sc.render.filepath = os.path.join(WORK, 'around.exr'); bpy.ops.render.render(write_still=True); im = bpy.data.images.load(path); im.colorspace_settings.name = 'Non-Color'; np.save(os.path.join(WORK, 'around.npy'), heist.pixels(im)[:, :, :3].astype('f2')); print(f'around {time.time() - t:.0f} s')


def see(out, x=0.75, y=1.95, z=-2.5, tx=-0.8, ty=0.95, tz=-0.44, fov=62):
    """What Blender makes of it, to compare with."""
    import bpy
    from mathutils import Vector
    sc, obs, heist = scene(48); u = lambda *p: Vector((-float(p[0]), -float(p[2]), float(p[1]))); cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam); sc.camera = cam
    cam.location = u(x, y, z); cam.rotation_euler = (u(tx, ty, tz) - u(x, y, z)).to_track_quat('-Z', 'Y').to_euler(); cam.data.angle = math.radians(float(fov)); sc.render.resolution_x, sc.render.resolution_y = 960, 640; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'; sc.view_settings.exposure = -0.2; sc.render.filepath = os.path.abspath(out); bpy.ops.render.render(write_still=True)


def calm(a, cover):
    """Takes the noise out without washing out edges: ever wider steps, over filled texels only."""
    v = np.log1p(a * 8)
    for step, near in ((1, 0.30), (2, 0.22), (4, 0.16), (2, 0.14), (1, 0.12)):
        s, w = v.copy(), np.ones(cover.shape, 'f4')
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if not dx and not dy: continue
                q = np.roll(v, (dy * step, dx * step), (0, 1)); g = np.exp(-((q - v).mean(-1) / near) ** 2) * np.roll(cover, (dy * step, dx * step), (0, 1)) * (0.7 if dx and dy else 1); s += q * g[..., None]; w += g
        v = s / w[..., None]
    return np.expm1(v) / 8


def pack():
    from PIL import Image
    import bake as heist
    a = np.load(os.path.join(WORK, 'light.npy')).astype('f4'); cover = a[..., 3] > 0.5; a = a[..., :3]
    dark = cover & (a.mean(-1) < 0.012); cover &= ~dark  # inside something else: what's next to it shows there instead
    lit = calm(np.stack([heist.quiet(a[..., i], cover) for i in range(3)], -1), cover); print('light: mean', lit[cover].mean(0).round(3), '99%', np.percentile(lit[cover], 99, 0).round(2))
    code = lambda x: (np.sqrt(np.clip(x / LIGHT_TOP, 0, 1)) * 255 + 0.5).astype('u1')
    Image.fromarray(code(heist.spread(lit, cover, 8) * GAIN)[::-1]).save(os.path.join(RES, 'Light.png'), optimize=True)
    # All round: as sharp as it is, then ever blurrier for duller things, and last what falls on something that faces that way
    import cv2
    p = np.load(os.path.join(WORK, 'around.npy')).astype('f4'); shine = p.mean(-1, keepdims=True) > 3.5; p = np.where(shine, p, p * 1.15); p = np.roll(p, PANO[0] // 2, 1)[:, ::1]; W, H = 256, 128; s = cv2.resize(p, (W, H), interpolation=cv2.INTER_AREA)
    lon = ((np.arange(W) + 0.5) / W - 0.5) * 2 * np.pi; lat = ((np.arange(H) + 0.5) / H - 0.5) * np.pi; L, B = np.meshgrid(lon, lat); d = np.stack([np.sin(L) * np.cos(B), np.sin(B), np.cos(L) * np.cos(B)], -1).reshape(-1, 3).astype('f4'); area = np.cos(B).reshape(-1, 1).astype('f4'); c = s.reshape(-1, 3)
    rows = [cv2.resize(p, (512, 256), interpolation=cv2.INTER_AREA)]
    for rough in (0.12, 0.28, 0.5, 0.75, None):
        o = np.zeros_like(c)
        for i in range(0, len(d), 2048):
            dot = d[i:i + 2048] @ d.T
            if rough is None: w = np.clip(dot, 0, 1)
            else: al = rough * rough; h2 = (1 + np.clip(dot, 0, 1)) / 2; w = np.where(dot > 0, dot, 0) / (h2 * (al * al - 1) + 1) ** 2
            w = w * area.T; o[i:i + 2048] = (w @ c) / w.sum(1, keepdims=True)
        rows.append(cv2.resize(np.pad(o.reshape(H, W, 3), ((0, 0), (8, 8), (0, 0)), 'wrap'), (512 + 32, 256), interpolation=cv2.INTER_LINEAR)[:, 16:-16])
    Image.fromarray(code(np.concatenate(rows))[::-1]).save(os.path.join(RES, 'Around.png'), optimize=True); print({n: os.path.getsize(os.path.join(RES, n + '.png')) >> 10 for n in ('Light', 'Around')}, 'KB; falls in from above', o.reshape(H, W, 3)[-1].mean(0).round(2), 'from below', o.reshape(H, W, 3)[0].mean(0).round(2))


if __name__ == '__main__': dict(build=build, things=things, light=light, around=around, pack=pack, see=see)[sys.argv[1]](*sys.argv[2:])
