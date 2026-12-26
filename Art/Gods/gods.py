"""The two gods in pieces, what they hold, and the goose: Things.fbx. GodsBody.cs puts the pieces together.

Each piece lies where it is held: a torso at the hips, a head on top of its neck, an upper arm at the shoulder, a forearm at the
elbow and a hand at the wrist, all three running along +z. A hand's palm looks down, and its thumb to the left: it's a right hand,
and the left one is the same turned over. What comes after the last _ is the picture it uses.

    python gods.py
"""
from base import *
import faces

K = lambda n, i=0.5: place(SKIN, n, i)
T = lambda n, i=0.5: place(THINGS, n, i)
UNIT = 0.115            # metres to one of faces.py's
NECK = 1.300 - 0.0      # where a head is held, over the floor. The eyes are at 1.46, as in Globe.cs
EYES = 1.46
HIPS = 0.60
parts = []


def part(name):
    m = Mesh(name); parts.append(m); return m


def skin(w, y, deg, off=0.0):
    """How far out the head is at this height, in this direction. 0 is ahead."""
    a = math.radians(deg); d = np.array((math.sin(a), 0, math.cos(a))); c = np.array((0, y, -0.12)); r = 1.6
    for _ in range(60):
        h = float(faces.head((c + d * r)[None], w, faces.CALM)[0][0]) - off
        r -= h * 0.8
        if r < 0.02: return 0.02
    return r


def head(k, w):
    ys = [-1.30, -1.02, -0.93, -0.74, -0.53, -0.36, -0.20, 0.10, 0.34, 0.60, 0.80, 0.95]; angs = [0, 13, 30, 52, 78, 112, 150, 180, 210, 248, 282, 308, 330, 347]
    P = lambda y, a, r: (r * math.sin(math.radians(a)) * UNIT, y * UNIT + (EYES - 0.115 * UNIT - NECK), (-0.12 + r * math.cos(math.radians(a))) * UNIT)
    m = part('Face%d_Skin' % k); u0, v0, u1, v1 = K('Face%d' % k)
    grid = [[skin(w, y, a) for a in angs] for y in ys]; side = {y: skin(w, y, 90) for y in ys}
    def uv(y, a, r):
        most = 0.88 * side[y] / faces.WIDE                              # not quite to the edge of the picture's head, where the background begins
        x = np.clip(r * math.sin(math.radians(a)) / faces.WIDE, -most, most)
        if not (a < 95 or a > 265): x = math.copysign(most, x)          # the back of it: more of the sides
        return (u0 + (u1 - u0) * (x + 1) / 2, v0 + (v1 - v0) * np.clip((y - faces.LOW) / (faces.TOP - faces.LOW), 0.01, 0.99))
    shade = lambda y: 0.55 if y < -1.0 else 0.80 if y < -0.9 else 1.0
    for i in range(len(ys) - 1):
        for j in range(len(angs)):
            q = [(i, (j + 1) % len(angs)), (i + 1, (j + 1) % len(angs)), (i + 1, j), (i, j)]
            m.face([P(ys[a], angs[b], grid[a][b]) for a, b in q], [uv(ys[a], angs[b], grid[a][b]) for a, b in q], [(shade(ys[a]),) * 3 for a, b in q], 1)
    m.face([P(ys[-1], a, r) for a, r in zip(angs, grid[-1])], [uv(ys[-1], a, r) for a, r in zip(angs, grid[-1])], (1, 1, 1), 1)
    # The rest of it: the face's picture is moved to make another face, these must not be
    m = part('Hair%d_Skin' % k)
    for s in (-1, 1):
        r = skin(w, 0.02, 90) * UNIT; c = P(0.02, 90 * s, 0)
        m.on((s * r * 0.98, c[1], c[2] - 0.006), turn((0, 1, 0), 18 * s)); m.box((0, 0, 0), (0.014, 0.052, 0.030), K('Neck%d' % k), (0.95, 0.88, 0.85)); m.on()
    # Hair: a second skin that dives under the first one where there is none
    line = (lambda y, a: y > 0.60 + 0.12 * math.cos(math.radians(a) * 1) - 1.7 * max(0, (a if a < 180 else 360 - a) - 58) / 90) if k == 0 else (lambda y, a: y > 0.64 - 1.35 * max(0, (a if a < 180 else 360 - a) - 66) / 90 - (0.10 if 180 < a < 340 else 0))
    ys = [-0.95, -0.62, -0.28, 0.02, 0.30, 0.55, 0.76, 0.93, 1.04]; angs = list(range(0, 360, 24)); thick = 0.09 if k == 0 else 0.055
    G = []
    for y in ys:
        row = []
        for a in angs:
            on = line(y, a) and y > (-0.72 if k == 0 else -0.45); r = skin(w, min(y, 0.93), a, thick if on else -0.09)
            if y > 1.0: r *= 0.62
            row.append(P(y + (0.05 if y > 1.0 else 0), a, r))
        G.append(row)
    G.append([P(1.13 if k == 0 else 1.12, 0, 0)] * len(angs))
    top = [[(0.70 + 0.30 * min(1, (i + 2) / 6),) * 3 for _ in angs] for i in range(len(G))]
    m.rings(G, K('Hair%d' % k), soft=2, cols=top, us=[abs(((j * 3 / len(angs)) % 2) - 1) for j in range(len(angs) + 1)])
    if k == 0:  # a bun
        c = V(P(0.62, 180, 1.14)); m.lathe([(0, -0.040), (0.030, -0.024), (0.040, 0.002), (0.028, 0.030), (0, 0.040)], 7, K('Hair0'), (0.85,) * 3, 3, c=tuple(c))
    else:       # combed over
        for a, y in ((30, 0.90), (-24, 0.86)): c = V(P(y - 0.07, a, 0.54)); m.on(c, turn((0, 1, 0), a)); m.lathe([(0, -0.018), (0.034, -0.006), (0.026, 0.010), (0, 0.018)], 6, K('Hair1'), (0.9,) * 3, 3); m.on()


def torso(k):
    """From the hips up. Two different backs, but the same shoulders."""
    m = part('Torso%d_Skin' % k)
    rows = [(0.50, .170, .105, -.120), (0.62, .158, .100, -.110), (0.76, .122, .086, -.092), (0.92, .142, .108, -.098), (1.02, .160, .136, -.104), (1.11, .164, .106, -.104), (1.185, .150, .058, -.088), (1.235, .080, .036, -.072), (1.268, .054, .028, -.062)] if k == 0 else \
           [(0.50, .182, .124, -.130), (0.62, .176, .140, -.120), (0.76, .168, .146, -.112), (0.92, .172, .134, -.112), (1.04, .188, .130, -.116), (1.13, .192, .108, -.112), (1.200, .172, .062, -.094), (1.246, .096, .042, -.080), (1.276, .066, .034, -.070)]
    angs = [180, 215, 250, 285, 318, 345, 15, 42, 75, 110, 145]     # start at the back; two corners side by side in front, for the buttons
    R = []
    for y, w, f, b in rows:
        mid, deep = (f + b) / 2, (f - b) / 2; R.append([(w * np.sign(math.sin(math.radians(a))) * abs(math.sin(math.radians(a))) ** 0.8, y - HIPS, mid + deep * math.cos(math.radians(a))) for a in angs])
    mid = R[4]; run = [0.0]                                          # the picture goes round once, evenly
    for i in range(len(mid)): run.append(run[-1] + np.linalg.norm(V(mid[(i + 1) % len(mid)]) - V(mid[i])))
    us = [r / run[-1] for r in run]; half = (us[5] + us[6]) / 2; us = [u + 0.5 - half for u in us]; us[0] = 0.0; us[-1] = 1.0
    shade = [0.55, 0.66, 0.78, 0.90, 1.0, 1.0, 1.0, 0.95, 0.80]
    m.rings(R, K('Knit%d' % k), cols=[[(s,) * 3 for _ in angs] for s in shade], us=us)
    # What shows above the buttons: a collar and a bit of neck
    front = lambda y, x: np.interp(y, [r[0] for r in rows], [r[2] for r in rows]) + 0.007
    P = lambda x, y, o=0: (x, y - HIPS, front(y, x) + o)
    lo, hi = (1.03, 1.262) if k == 0 else (0.98, 1.262); ys = [lo] + [r[0] for r in rows if lo + 0.02 < r[0] < hi - 0.01] + [hi]
    wide = lambda y: 0.062 * min(1, (y - lo) / (1.215 - lo)) * (1 if y < 1.23 else 0.88)
    def strip(cell, y0, y1, w, o, c):
        """Follows the chest down the middle."""
        u0, v0, u1, v1 = K(cell); yy = [y0] + [y for y in ys if y0 + 0.004 < y < y1 - 0.004] + [y1]; t = lambda y: v0 + (v1 - v0) * (y - y0) / (y1 - y0)
        for p, q in zip(yy, yy[1:]):
            for s in (-1, 1):
                f = [P(0, p, o), P(0, q, o), P(s * w(q), q, o - 0.004), P(s * w(p), p, o - 0.004)]; uv = [((u0 + u1) / 2 + (u1 - u0) / 2 * x, t(y)) for x, y in ((0, p), (0, q), (s * 0.95, q), (s * 0.95 * (w(p) > 0), p))]
                if w(p) < 1e-4: f, uv = f[:3], uv[:3]
                m.face(f if s > 0 else f[::-1], uv if s > 0 else uv[::-1], (c,) * 3)
    strip('Shirt%d' % k, lo, hi, wide, 0.003, 0.95)
    if k == 0: strip('Neck0', 1.12, 1.268, lambda y: 0.044 * min(1, (y - 1.12) / 0.09), 0.008, 0.85)
    for s in (-1, 1):
        if k == 1: t = [P(0.004 * s, 1.215, 0.012), P(s * 0.050, 1.268, 0.018), P(s * 0.076, 1.232, 0.014), P(s * 0.022, 1.170, 0.016)]; u0, v0, u1, v1 = K('Shirt1'); q = [(u0, v0), (u0, v1), (u0 + 0.02, v1), (u0 + 0.02, v0)]; m.face(t if s > 0 else t[::-1], q if s > 0 else q[::-1], (1.0,) * 3)
        # Legs, as far as the table shows them
        m.on((s * 0.092, 0.0, 0.0)); m.rings([[(x * 0.075, y * 0.065 - 0.02, z) for x, y in ((-1, -1), (-1, 1), (1, 1), (1, -1))][::-1] for z in (-0.05, 0.42)], K('Skirt%d' % k), (0.7,) * 3, 5); m.rings([[(x * 0.055, y, 0.36 + z * 0.055) for x, z in ((-1, -1), (-1, 1), (1, 1), (1, -1))] for y in (-0.56, 0.02)], K('Skirt%d' % k), (0.5,) * 3, 6); m.box((0, -0.565, 0.41), (0.085, 0.07, 0.20), K('Hair1'), (0.4,) * 3); m.on()


UPPER, FORE = 0.30, 0.275


def along(m, rows, uv, cols, seg=6, soft=1, turned=0.0):
    """(how far along z, how wide, how high, its middle's height) one after another."""
    R = [[(w * math.cos(turned + i * 2 * math.pi / seg), c + h * math.sin(turned + i * 2 * math.pi / seg), z) for i in range(seg)] for z, w, h, c in rows]
    m.rings(R, uv, soft=soft, cols=[[(c,) * 3 for _ in range(seg)] for c in cols])
    return R


def arms(k):
    f = 1.0 if k == 0 else 1.14; x0, y0, x1, y1 = K('Knit%d' % k); knit = (x0, y0, x0 + (x1 - x0) * 0.42, y1)
    m = part('Upper%d_Skin' % k); along(m, [(-0.030, .026 * f, .026 * f, 0), (0.0, .052 * f, .052 * f, 0), (0.09, .050 * f, .050 * f, 0), (0.20, .043 * f, .043 * f, 0), (UPPER + 0.012, .038 * f, .038 * f, 0), (UPPER + 0.030, .018 * f, .018 * f, 0)], knit, [0.9, 1, 1, 0.92, 0.85, 0.8])
    m = part('Fore%d_Skin' % k); R = along(m, [(-0.028, .020 * f, .020 * f, 0), (-0.008, .039 * f, .039 * f, 0), (0.08, .040 * f, .038 * f, 0), (0.185 + 0.045 * k, .031 * f, .029 * f, 0)], knit, [0.8, 0.88, 1, 1.05])
    m.face(R[-1], [(knit[0], knit[1])] * 6, (0.35,) * 3)
    along(m, [(0.150 + 0.045 * k, .0235 * f, .021 * f, 0), (FORE - 0.01, .0215 * f, .0165 * f, 0), (FORE + 0.012, .020 * f, .014 * f, 0)], K('Hand%d' % k), [0.62, 0.95, 1], soft=2)


def finger(m, at, uv, wide, thick, lens, bends, out=0.0, c=1.0):
    """Bones one after another from `at`, each bent further down than the last. Four corners all round, and a point."""
    p = V(at); a = 0.0; R = []; W = [1.0] * len(lens) + [0.62]
    d = V(0, 0, 1)
    for i, l in enumerate(list(lens) + [0]):
        a0 = a; a += bends[i] if i < len(bends) else 0; b = math.radians((a0 + a) / 2 if i else a); up = V(0, math.cos(b), math.sin(b)); side = V(math.cos(math.radians(out)), 0, -math.sin(math.radians(out)))
        R.append([p + side * x * wide / 2 * W[i] + up * y * thick / 2 * W[i] for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))])
        r = math.radians(a); d = V(math.sin(math.radians(out)) * math.cos(r), -math.sin(r), math.cos(math.radians(out)) * math.cos(r)); p = p + d * l
    R = [[tuple(q) for q in r] for r in R]
    m.rings(R, uv, soft=0, cols=[[(c * (0.86 if i < 2 else 1.0),) * 3 for i in range(4)] for _ in R]); m.face(R[-1], [(uv[0], uv[1])] * 4, (c,) * 3)
    return p


def hand(k, pose):
    f = 1.0 if k == 0 else 1.13; m = part('%s%d_Skin' % (pose, k)); u0, v0, u1, v1 = K('Hand%d' % k); m.on(size=(f, f, f)); uv = (u0, v0, u1, v1); fuv = (u0, (v0 + v1) / 2, u1, v1)
    R = [[(x * w, y * h + c, z) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))] for z, w, h, c in ((-0.006, .0195, .0145, 0), (0.030, .034, .0155, 0), (0.078, .037, .0125, 0.001))]
    m.rings(R, uv, soft=0, cols=[[(0.84,) * 3, (0.84,) * 3, (1,) * 3, (1,) * 3]] * 3); m.face(R[-1], [(u0, v0)] * 4, (0.7,) * 3)
    xs = (-0.0275, -0.0092, 0.0092, 0.0275); L = ((.034, .024, .018), (.038, .027, .020), (.036, .025, .019), (.028, .019, .016))
    bends = {'Flat': [(8, 10, 8), (10, 12, 8), (12, 12, 10), (14, 14, 12)], 'Hold': [(34, 42, 24), (52, 58, 30), (60, 66, 30), (66, 70, 30)], 'Grip': [(66, 78, 40), (68, 80, 40), (70, 80, 40), (72, 80, 40)], 'Cup': [(24, 26, 20), (26, 28, 20), (28, 28, 20), (30, 30, 20)], 'Point': [(2, 4, 2), (70, 80, 40), (74, 80, 40), (76, 80, 40)]}[pose]
    for i in range(4): finger(m, (xs[i], 0.002, 0.074), fuv, 0.0165, 0.0165, L[i], bends[i], (i - 1.5) * (3 if pose == 'Flat' else 0.5), 1.0 if i % 2 else 0.93)
    way = {'Flat': (38, (6, 8)), 'Hold': (4, (30, 22)), 'Grip': (12, (58, 40)), 'Cup': (16, (18, 14)), 'Point': (10, (52, 40))}[pose]
    finger(m, (-0.027, -0.004, 0.018), fuv, 0.0195, 0.018, (.036, .030), way[1], -way[0], 1.0); m.on()


for k, w in enumerate((faces.ONE, faces.TWO)):
    head(k, w); torso(k); arms(k)
    for pose in ('Flat', 'Hold', 'Grip', 'Cup', 'Point'): hand(k, pose)

# ---- what they hold
m = part('Spoon_Things'); steel = T('White')  # a teaspoon, its bowl at the far end; and what is on it
m.rings([[(x * w, y * 0.0016 + h, z) for x, y in ((-1, -1), (-1, 1), (1, 1), (1, -1))][::-1] for z, w, h in ((-0.052, 0.0058, 0.004), (-0.030, 0.0050, 0.002), (0.020, 0.0026, 0.000), (0.052, 0.0030, 0.002))], steel, (0.78, 0.74, 0.64), 0)
for up in (1, -1):
    rim = [(0.0125 * math.sin(a), 0.004, 0.069 + 0.018 * math.cos(a)) for a in np.linspace(0, 2 * math.pi, 9)[:-1]]; low = (0, -0.0035 if up > 0 else -0.0055, 0.068); u0, v0, u1, v1 = steel
    for i in range(8): m.face([low, rim[i], rim[(i + 1) % 8]][::up], [(u0, v0), (u0, v1), (u1, v1)][::up], (0.62, 0.58, 0.50) if up > 0 else (0.80, 0.76, 0.66), 1)
m = part('Lump_Things'); m.on((0, 0.0065, 0.069), turn((0, 1, 0), 28)); m.box((0, 0, 0), (0.0135,) * 3, T('Sugar')); m.on()
m = part('Bulb_Things'); m.lathe([(0.0135, 0.034), (0.0135, 0.066), (0.006, 0.076)], 6, T('Brass')); m.box((0, 0.45, 0), (0.005, 0.76, 0.005), T('Black'))
m = part('Lit_Things'); m.lathe([(0, -0.036), (0.019, -0.026), (0.030, 0.0), (0.024, 0.022), (0.0135, 0.036)], 7, T('White'), (1.0, 0.92, 0.62, 0))
m = part('Cloud_Things')
for c, r in (((0, 0, 0), 0.050), ((0.050, -0.006, 0.006), 0.038), ((-0.050, -0.004, -0.004), 0.040), ((0.018, 0.022, -0.012), 0.036), ((-0.016, 0.006, 0.024), 0.036)): m.lathe([(0, -r * 0.72), (r * 0.82, -r * 0.42), (r, r * 0.06), (r * 0.66, r * 0.66), (0, r * 0.92)], 6, T('Cloud'), c=c, start=r * 40)
m = part('Goose_Things'); tris = store('animals/bird_goose', 0.6); lo = np.min([t[0].min(0) for t in tris], 0); hi = np.max([t[0].max(0) for t in tris], 0); k = 0.95 / (hi - lo)[1]
for p, n, c in tris:
    q = (p - (lo + hi) / 2) * k; q[:, 1] += 0.475; hue = c[0] - c[2]; face = 'Dark' if c.max() < 0.25 else 'Beak' if hue > 0.35 else 'Feather'; u0, v0, u1, v1 = T(face); f = 1.0 if face != 'Feather' else 0.55 + 0.45 * c.mean()
    m.face(list(q), [(u0 + (u1 - u0) * (a[2] * 1.6 % 1), v0 + (v1 - v0) * (a[1] * 1.05 % 1)) for a in q], (f * (0.9 if 'wing' in n else 1),) * 3, 1)
export('Things', parts)
