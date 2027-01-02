"""The hallway, with the light worked out for every corner: Room.fbx.

The colour of a corner isn't a colour. Red is how much of the bulbs on the walls gets there, green how much of the pale light from
both ends, blue how much of the lamp over the table: the game mixes them, so that each can flicker or go out on its own.
Alpha is how much something shines by itself.

    python room.py
"""
from base import *
from mathutils.bvhtree import BVHTree
from mathutils import Vector

XL, XR, HIGH, FAR, NEAR = -2.2, 0.95, 2.7, 12.0, -11.0
WINDOW, DOOR = (-1.98, -1.08, 0.72, 2.32), (-1.95, -0.95, 0.0, 2.12)
# Ways out of the hall: which wall, from, to, and whether it's open
OUTS = [(XR, 2.55, 3.45, True), (XR, 7.0, 7.9, False), (XR, -4.7, -3.8, False), (XR, -9.0, -8.1, True), (XL, 4.3, 5.2, True), (XL, 9.0, 9.9, False), (XL, -2.2, -1.3, False), (XL, -6.6, -5.7, True)]
SCONCES = [(XR, 1.78), (XL, -3.1), (XR, -6.2), (XL, 7.4)]
T = lambda n, i=0.5: place(THINGS, n, i)

wall, floor, wood, things, lit = Mesh('Room_Wall'), Mesh('Room_Floor'), Mesh('Room_Wood'), Mesh('Room_Things'), Mesh('Room_Lit')


def cuts(a, b, must, fine=0.42, coarse=0.95):
    """Where to cut something from a to b: finer close to the table, and always at these."""
    out = [a]; must = sorted([m for m in must if a < m < b] + [b])
    for m in must:
        while m - out[-1] > 1e-6:
            step = fine if abs(out[-1]) < 4.2 else coarse; left = m - out[-1]
            out.append(m if left < step * 1.4 else out[-1] + step)
    return out


def side(x):
    """A long wall, with its doorways. In: which way the room is."""
    into = 1 if x == XL else -1; outs = [o for o in OUTS if o[0] == x]
    zs = cuts(NEAR, FAR, [v for o in outs for v in o[1:3]]); ys = [0, 0.14, 0.5, 0.95, 1.4, 1.75, 2.05, 2.38, HIGH]
    for z0, z1 in zip(zs, zs[1:]):
        gone = any(o[1] - 1e-6 < z0 and z1 < o[2] + 1e-6 for o in outs)
        for y0, y1 in zip(ys, ys[1:]):
            if gone and y1 < 2.06: continue
            q = [(x, y0, z0), (x, y1, z0), (x, y1, z1), (x, y0, z1)]; t = [(z / 1.3, y / 1.3) for y, z in ((y0, z0), (y1, z0), (y1, z1), (y0, z1))]
            if into < 0: q, t = q[::-1], t[::-1]
            wall.face(q, t, soft=1)
        if not gone:
            for y0, h, o in ((0, 0.16, 0.025), (2.38, 0.06, 0.03)):
                f = x + into * o; q = [(f, y0, z0), (f, y0 + h, z0), (f, y0 + h, z1), (f, y0, z1)]; t = [(0.1, z0), (0.4, z0), (0.4, z1), (0.1, z1)]
                top = [(f, y0 + h, z0), (x, y0 + h, z0), (x, y0 + h, z1), (f, y0 + h, z1)]
                if into < 0: q, t, top = q[::-1], t[::-1], top[::-1]
                wood.face(q, t); wood.face(top, t)
    for _, z0, z1, open_ in outs:
        w = 0.09
        for a in (z0, z1): wood.box((x + into * 0.02, 1.05, a), (0.10, 2.10, w), (0, 0, 0.25, 2), n=(1, 5, 1))
        wood.box((x + into * 0.02, 2.09, (z0 + z1) / 2), (0.10, w, z1 - z0 + w), (0, 0, 0.25, 1), n=(1, 1, 3))
        deep = 0.9 if open_ else 0.05; b = x - into * deep
        q = [(b, 0, z0), (b, 2.05, z0), (b, 2.05, z1), (b, 0, z1)]
        if into < 0: q = [q[3], q[2], q[1], q[0]]
        things.quad(*q, T('Dark') if open_ else T('Door'), 3, 6)
        for a, sgn in ((z0, 1), (z1, -1)):
            r = [(x, 0, a), (x, 2.05, a), (b, 2.05, a), (b, 0, a)]
            if (sgn > 0) != (into > 0): r = [r[3], r[2], r[1], r[0]]
            things.quad(*r, T('Dark'), 2, 4)
        if open_:  # the floor goes on into the dark
            r = [(x, 0.001, z0), (x, 0.001, z1), (b, 0.001, z1), (b, 0.001, z0)]
            things.quad(*(r if into < 0 else [r[3], r[2], r[1], r[0]]), T('Dark'), 1, 1)


def flat(m, y, up, scale, across):
    xs = np.linspace(XL, XR, 8); zs = cuts(NEAR, FAR, [])
    for x0, x1 in zip(xs, xs[1:]):
        for z0, z1 in zip(zs, zs[1:]):
            q = [(x0, y, z0), (x0, y, z1), (x1, y, z1), (x1, y, z0)]; t = [(x / scale, z / scale) for x, _, z in q]
            if not up: q, t = q[::-1], t[::-1]
            m.face(q, t, soft=1)


def end(z, hole, facing):
    """The wall at one end, round its window or door. facing: -1 looks back at -z."""
    a, b, c, d = hole; xs = sorted({XL, a, b, XR, -0.4, 0.3}); ys = sorted({0, c, d, HIGH, 1.4})
    for x0, x1 in zip(xs, xs[1:]):
        for y0, y1 in zip(ys, ys[1:]):
            if x0 >= a - 1e-6 and x1 <= b + 1e-6 and y0 >= c - 1e-6 and y1 <= d + 1e-6: continue
            q = [(x0, y0, z), (x0, y1, z), (x1, y1, z), (x1, y0, z)]; t = [(x / 1.3, y / 1.3) for x, y, _ in q]
            if facing > 0: q, t = q[::-1], t[::-1]
            wall.face(q, t)
    for x in (a, b): wood.box((x, (c + d) / 2, z + facing * 0.02), (0.09, d - c + 0.09, 0.12), (0, 0, 0.3, 1.5), n=(1, 4, 1))
    wood.box(((a + b) / 2, d, z + facing * 0.02), (b - a, 0.09, 0.12), (0, 0, 0.3, 1), n=(2, 1, 1))
    if c > 0: wood.box(((a + b) / 2, c, z + facing * 0.04), (b - a + 0.2, 0.08, 0.2), (0, 0, 0.3, 1), n=(2, 1, 1))


side(XL); side(XR); flat(floor, 0, True, 1.35, True); flat(wood, HIGH, False, 1.1, False)
end(FAR, WINDOW, -1); end(NEAR, DOOR, 1)
a, b, c, d = WINDOW; lit.quad((a, c, FAR + 0.02), (a, d, FAR + 0.02), (b, d, FAR + 0.02), (b, c, FAR + 0.02), T('Window'), 2, 4, (0, 1, 0, 0.95))
a, b, c, d = DOOR; lit.quad((b, c, NEAR - 0.4), (b, d, NEAR - 0.4), (a, d, NEAR - 0.4), (a, c, NEAR - 0.4), T('Space'), 2, 4, (0, 1, 0, 0.9))
# Beams, and what they lie on
z = NEAR + 0.55
while z < FAR:
    wood.box(((XL + XR) / 2, HIGH - 0.08, z), (XR - XL, 0.16, 0.13), (0, 0, 0.25, 3), n=(7, 1, 1), skip='ulr'); z += 1.12
for x in (XL + 0.08, -0.62, XR - 0.08):
    zs = cuts(NEAR, FAR, [], 0.8, 1.6)
    for z0, z1 in zip(zs, zs[1:]): wood.box((x, HIGH - 0.045, (z0 + z1) / 2), (0.10, 0.09, z1 - z0), (0, 0, 0.2, 1), skip='ubf')
# The runner
z = NEAR
while z < FAR - 0.1:
    e = min(z + 1.15, FAR); u = T('Rug'); r = lambda x, zz: (x, 0.012, zz)
    things.quad(r(-1.72, z), r(-1.72, e), r(-0.72, e), r(-0.72, z), u, 3, 3); z = e
# Bulbs on the walls
for x, z in SCONCES:
    i = 1 if x == XL else -1; y = 1.70
    for k in range(4):  # a bent plate
        y0, y1 = y - 0.17 + k * 0.085, y - 0.17 + (k + 1) * 0.085; o = lambda yy: 0.055 - 1.4 * (yy - y) ** 2
        q = [(x + i * o(y0), y0, z - 0.035), (x + i * o(y1), y1, z - 0.035), (x + i * o(y1), y1, z + 0.035), (x + i * o(y0), y0, z + 0.035)]
        things.face(q if i > 0 else q[::-1], [(T('Black')[0], T('Black')[1])] * 4); 
        for s_ in (-1, 1):
            e = [(x, y0, z + s_ * 0.035), (x, y1, z + s_ * 0.035), (x + i * o(y1), y1, z + s_ * 0.035), (x + i * o(y0), y0, z + s_ * 0.035)]; things.face(e if (s_ > 0) != (i > 0) else e[::-1], [(T('Black')[0], T('Black')[1])] * 4)
    things.box((x + i * 0.12, y - 0.03, z), (0.16, 0.026, 0.026), T('Black')); things.box((x + i * 0.19, y + 0.015, z), (0.034, 0.11, 0.034), T('Black'))
    lit.lathe([(0.0, 0.0), (0.020, 0.012), (0.033, 0.05), (0.024, 0.083), (0, 0.092)], 6, T('White'), (1, 0, 0, 1), c=(x + i * 0.19, y + 0.07, z))
# Pictures. The eye follows nobody, it's only painted
def frame(x, z, y, w, h, what, tilt=0):
    i = 1 if x == XL else -1; R = turn((1, 0, 0), tilt); things.on((x + i * 0.03, y, z), R)
    q = [(0, -h / 2, -i * w / 2), (0, h / 2, -i * w / 2), (0, h / 2, i * w / 2), (0, -h / 2, i * w / 2)]
    things.quad(*[(p[0], p[1], p[2]) for p in q], T(what), 2, 2)
    for s_, (cc, ss) in enumerate((((0, h / 2, 0), (0.05, 0.03, w + 0.03)), ((0, -h / 2, 0), (0.05, 0.03, w + 0.03)), ((0, 0, w / 2), (0.05, h, 0.03)), ((0, 0, -w / 2), (0.05, h, 0.03)))): things.box(cc, ss, T('Frame'))
    things.on()
frame(XR, 0.62, 1.72, 0.42, 0.56, 'Goose', 1.5); frame(XR, -1.35, 1.66, 0.40, 0.53, 'Sitter', -2); frame(XR, 5.1, 1.7, 0.44, 0.58, 'Eye'); frame(XR, -7.2, 1.65, 0.6, 0.45, 'Ship', 2)
frame(XL, 2.0, 1.70, 0.46, 0.61, 'Sitter', 2.5); frame(XL, 3.2, 1.74, 0.66, 0.50, 'Ship', -1); frame(XL, -0.45, 1.72, 0.44, 0.58, 'Eye', -1.5); frame(XL, -4.6, 1.7, 0.44, 0.58, 'Goose', 3); frame(XL, 6.3, 1.7, 0.4, 0.53, 'Goose', -4); frame(XL, 10.7, 1.7, 0.4, 0.53, 'Sitter')
# A radiator that hasn't worked for years
for k in range(9): things.box((XL + 0.11, 0.42, 0.72 + k * 0.088), (0.13, 0.56, 0.062), T('Iron'), n=(1, 2, 1))
things.box((XL + 0.11, 0.70, 1.07), (0.05, 0.04, 0.86), T('Iron'))

# ---- the table, laid for two
TX, TZ, TY = 0.47, 0.60, 0.74
cloth = T('Cloth'); drop = lambda k: 0.17 + 0.05 * math.sin(k * 2.4) 
for i in range(8):
    for k in range(10): x0, z0, w, d = -TX + i * TX / 4, -TZ + k * TZ / 5, TX / 4, TZ / 5; things.quad((x0, TY, z0), (x0, TY, z0 + d), (x0 + w, TY, z0 + d), (x0 + w, TY, z0), cloth)
edge = [(-TX, -TZ)] + [(-TX, -TZ + 2 * TZ * k / 5) for k in range(1, 5)] + [(-TX, TZ)] + [(-TX + 2 * TX * k / 4, TZ) for k in range(1, 4)] + [(TX, TZ)] + [(TX, TZ - 2 * TZ * k / 5) for k in range(1, 5)] + [(TX, -TZ)] + [(TX - 2 * TX * k / 4, -TZ) for k in range(1, 4)]
corner = {0, 5, 9, 14}
for k in range(len(edge)):
    (x0, z0), (x1, z1) = edge[k], edge[(k + 1) % len(edge)]; f = lambda x, z, j: (x * (1.05 if j % len(edge) in corner else 1.02 + 0.02 * (j % 2)), TY - (0.33 if j % len(edge) in corner else drop(j)), z * (1.04 if j % len(edge) in corner else 1.015 + 0.02 * (j % 2)))
    u0, v0, u1, v1 = cloth; things.face([f(x0, z0, k), (x0, TY, z0), (x1, TY, z1), f(x1, z1, k + 1)][::-1], [(u0, v0), (u0, v1), (u1, v1), (u1, v0)][::-1], soft=2)
for x in (-0.38, 0.38):
    for z in (-0.50, 0.50): wood.box((x, 0.36, z), (0.06, 0.72, 0.06), (0, 0, 0.2, 1), n=(1, 3, 1))
def saucer(x, z, k): things.lathe([(0.0, 0.004), (0.045 * k, 0.004), (0.095 * k, 0.026), (0.098 * k, 0.030), (0.05 * k, 0.012), (0, 0.010)], 10, T('China'), c=(x, TY, z), times=2)
saucer(0, -0.46, 1.0); saucer(0, 0.46, 1.0); saucer(0, 0, 0.72)
for s_ in (1, -1):  # a sugar bowl and somebody's cup each
    things.lathe([(0, 0.004), (0.036, 0.004), (0.058, 0.026), (0.062, 0.046), (0.054, 0.044), (0.046, 0.030), (0, 0.028)], 8, T('China'), c=(0.33 * s_, TY, -0.42 * s_), times=2)
    for k, (x, y, z) in enumerate(((-0.018, 0.036, -0.014), (0.016, 0.037, -0.017), (0.019, 0.036, 0.015), (-0.014, 0.037, 0.018), (0.001, 0.052, 0.000), (-0.022, 0.048, 0.003))): things.on((0.33 * s_ + x, TY + y, -0.42 * s_ + z), turn((0, 1, 0), 37 * k) @ turn((1, 0, 0), 13 * k)); things.box((0, 0, 0), (0.0155,) * 3, T('Sugar')); things.on()
    things.lathe([(0, 0.004), (0.050, 0.010), (0.056, 0.014), (0, 0.012)], 8, T('China'), c=(-0.35 * s_, TY, -0.36 * s_)); things.lathe([(0.018, 0.012), (0.036, 0.034), (0.040, 0.062), (0.034, 0.060), (0, 0.052)], 7, T('China'), c=(-0.35 * s_, TY, -0.36 * s_))
# A teapot, and a telephone that is off the hook when somebody important calls
things.on((0.29, TY, 0.07), turn((0, 1, 0), 35))
things.lathe([(0.035, 0.0), (0.062, 0.03), (0.070, 0.062), (0.050, 0.098), (0.030, 0.108)], 8, T('China'), times=2); things.lathe([(0.040, 0.100), (0.028, 0.120), (0.008, 0.127), (0.013, 0.140), (0, 0.148)], 7, T('Brass'))
things.tube((0.055, 0.045, 0), (0.118, 0.105, 0), 0.017, 0.009, 5, T('China'), caps=False)
for p, q in (((-0.060, 0.030, 0), (-0.100, 0.045, 0)), ((-0.100, 0.045, 0), (-0.102, 0.085, 0)), ((-0.102, 0.085, 0), (-0.052, 0.098, 0))): things.tube(p, q, 0.007, None, 4, T('China'))
things.on((-0.29, TY, -0.02), turn((0, 1, 0), 78))
f = lambda w0, d0, y0, w1, d1, y1: [[(x * w, y, z * d) for x, z in ((-1, -1), (-1, 1), (1, 1), (1, -1))] for w, d, y in ((w0, d0, y0), (w1, d1, y1))]
things.rings(f(0.085, 0.075, 0.0, 0.078, 0.066, 0.028), T('Black'), soft=0); things.rings([[(x, y + (0.0 if z < 0 else -0.030) * up, z) for x, z in ((-w, -d), (-w, d), (w, d), (w, -d))] for w, d, y, up in ((0.078, 0.066, 0.028, 0), (0.046, 0.036, 0.098, 1))], T('Black'), soft=0)
things.quad((-0.046, 0.0685, 0.036), (-0.046, 0.0985, -0.036), (0.046, 0.0985, -0.036), (0.046, 0.0685, 0.036), T('Black'))
things.quad((-0.038, 0.0405, 0.0635), (-0.038, 0.0845, 0.0405), (0.038, 0.0845, 0.0405), (0.038, 0.0405, 0.0635), T('Dial'), 2, 2)
things.box((0, 0.124, -0.012), (0.150, 0.020, 0.024), T('Black'), n=(3, 1, 1))
for x in (-0.080, 0.080): things.lathe([(0.026, -0.022), (0.022, 0.0), (0, 0.004)], 6, T('Black'), c=(x, 0.124, -0.012)); things.box((x * 0.42, 0.108, -0.012), (0.012, 0.024, 0.03), T('Black'))
things.on()
# The lamp over it
things.on((0, 2.04, 0)); things.lathe([(0.235, -0.12), (0.10, 0.075), (0.03, 0.09)], 9, T('Shade'), soft=0, times=9); things.lathe([(0.03, 0.09), (0.10, 0.073), (0.232, -0.12)], 9, T('White'), soft=0); things.box((0, 0.36, 0), (0.012, 0.60, 0.012), T('Black')); things.on()
lit.lathe([(0, -0.075), (0.028, -0.055), (0.034, -0.02), (0.018, 0.03), (0, 0.04)], 6, T('White'), (0, 0, 1, 1), c=(0, 2.04, 0))
# Two chairs, further back than anybody sees while somebody sits on them
for s_ in (1, -1):
    wood.on((0, 0, -1.10 * s_), turn((0, 1, 0), 0 if s_ > 0 else 180)); wood.box((0, 0.56, 0), (0.46, 0.05, 0.44), (0, 0, 0.5, 0.5))
    for x in (-0.20, 0.20): wood.box((x, 0.28, 0.18), (0.045, 0.56, 0.045), (0, 0, 0.2, 1)); wood.box((x, 0.72, -0.20), (0.045, 1.44, 0.045), (0, 0, 0.2, 1), n=(1, 4, 1))
    for y in (0.86, 1.06, 1.26, 1.40): wood.box((0, y, -0.20), (0.40, 0.07, 0.022), (0, 0, 0.25, 1), n=(3, 1, 1))
    wood.on()

# ---------------------------------------------------------------- the light
ALL = [wall, floor, wood, things]
verts, polys = [], []
for m in ALL + [lit]:
    if m is lit: continue
    p = m.arrays().reshape(-1, 3); o = len(verts); verts += [Vector(v) for v in p]; polys += [(o + i, o + i + 1, o + i + 2) for i in range(0, len(p), 3)]
tree = BVHTree.FromPolygons(verts, polys)
rng = np.random.default_rng(3)


def seen(a, b):
    w = b - a; l = w.length
    return l < 0.02 or tree.ray_cast(a, w / l, l - 0.015)[0] is None


def lamps(p, n):
    """How much of each light gets to a spot that faces n."""
    a = Vector(p + n * 0.012); out = np.zeros(3)
    def from_(q, soft): w = q - p; d = np.linalg.norm(w); w = w / d; return max(0.0, (float(n @ w) + soft) / (1 + soft)), d, w
    for x, z in SCONCES:
        i = 1 if x == XL else -1; q = V(x + i * 0.19, 1.82, z); f, d, _ = from_(q, 0.25)
        if f > 0 and d < 7: out[0] += f * 1.7 / (1 + (d / 0.50) ** 2.4) * (1.0 if seen(a, Vector(q)) else 0.06)
    for (x0, x1, y0, y1), z, k in ((WINDOW, FAR, 1.0), (DOOR, NEAR, 0.62)):
        got = 0.0
        for u, v in ((0.2, 0.2), (0.8, 0.2), (0.5, 0.5), (0.2, 0.8), (0.8, 0.8)):
            q = V(x0 + (x1 - x0) * u, y0 + (y1 - y0) * v, z + (-0.06 if z > 0 else 0.06)); f, d, w = from_(q, 0.2); out_ = max(0.0, abs(w[2])) ** 1.5
            if f > 0: got += f * out_ * 1.7 / (1 + (d / 2.6) ** 2) * (1.0 if seen(a, Vector(q)) else 0.05)
        out[1] += k * got / 5 + k * 0.06 * math.exp(-abs(p[2] - z) / 3.0)
    for q in (V(0.02, 1.97, 0.02), V(-0.02, 1.97, -0.02)):
        f, d, w = from_(q, 0.15); down = np.clip((w[1] - 0.10) * 3.0, 0, 1)   # only what's below the shade
        if f > 0: out[2] += 0.5 * f * down * 1.15 / (1 + (d / 1.05) ** 2) * (1.0 if seen(a, Vector(q)) else 0.10)
    out[2] += 0.06 * math.exp(-((p[0] / 1.6) ** 2 + (p[2] / 2.2) ** 2)); out[0] += 0.004
    return out


memo = {}
for m in ALL:
    p, n = m.arrays().reshape(-1, 3), m.normals()
    for i in range(len(p)):
        k = tuple(np.round(p[i], 3)) + tuple(np.round(n[i], 1))
        if k not in memo: memo[k] = lamps(p[i], n[i])
        m.c[i] = tuple(np.clip(memo[k] * 0.62, 0, 1) ** 0.5) + (0.0,)      # the root of it, for more steps in the dark. GodsRoom undoes that
export('Room', ALL + [lit])
