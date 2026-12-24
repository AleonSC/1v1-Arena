"""The Meridian Museum itself, built round layout.json: nine rooms, their lamps, and everything that never moves.

Museum(room) gives one Model per room; LIGHTS then holds the lights of all three sets the bake wants (see bake.py).
Spots are given as on the floor plan, (x, z), and turned over to Blender's axes in spot().
"""
import json, math, os, random
from mathutils import Vector, Matrix
import kit, props
from kit import Model, at, turn, move, scale, shade
from props import GOLD, BRASS, STEEL, IRON, INK, WALNUT, SAND

PLAN = json.load(open(os.path.join(kit.HERE, 'layout.json')))
EAST, NORTH = PLAN['size']
INNER, WALL, TALL = PLAN['inner'], PLAN['wall'], PLAN['tall']
DOOR, DOORTALL = PLAN['door']
MOON = (0.42, -1.0, 0.5)  # the way moonlight travels: x, up, z on the plan
LIGHTS = []  # (set, kind, position, direction, power, size, cone in degrees)


def spot(x, z, y=0.0):
    return Vector((-x, -z, y))


def standing(x, z, y=0.0, facing=0.0):
    """Where a model goes that stands at (x, z) and faces that many degrees clockwise from north."""
    return Matrix.Translation(spot(x, z, y)) @ turn(z=-facing)


def bounds(room):
    c, r = room % 3, room // 3
    xs, zs = (-EAST, -INNER, INNER, EAST), (-NORTH, -INNER, INNER, NORTH)
    return xs[c] + WALL, xs[c + 1] - WALL, zs[r] + WALL, zs[r + 1] - WALL


def light(which, kind, p, aim=(0, -1, 0), power=10.0, size=0.1, cone=60):
    """p and aim as (x, height, z)."""
    LIGHTS.append((which, kind, spot(p[0], p[2], p[1]), Vector((-aim[0], -aim[2], aim[1])).normalized(), power, size, cone))


class Side:
    """One wall of a room seen from inside: u runs to the right along it, h up, d out into the room."""

    def __init__(self, room, name):
        x0, x1, z0, z1 = bounds(room)
        self.room, self.name = room, name
        self.c, self.facing, self.long = {'S': (((x0 + x1) / 2, z0), 0, x1 - x0), 'N': (((x0 + x1) / 2, z1), 180, x1 - x0), 'W': ((x0, (z0 + z1) / 2), 90, z1 - z0), 'E': ((x1, (z0 + z1) / 2), 270, z1 - z0)}[name]
        a = math.radians(self.facing)
        self.right = (-math.cos(a), math.sin(a))
        self.out = (math.sin(a), math.cos(a))
        self.place = standing(self.c[0], self.c[1], 0, self.facing)
        self.outer = (name == 'S' and room < 3) or (name == 'N' and room > 5) or (name == 'W' and room % 3 == 0) or (name == 'E' and room % 3 == 2)
        self.doors = []  # (u, which way out it is or None)
        for i, d in enumerate(PLAN['doors']):
            if room in d['rooms'] and d['across'] == (name in 'WE') and abs(self.depth(d['at'])) < 0.6:
                self.doors.append((self.along(d['at']), None, d['rooms'][0] if d['rooms'][1] == room else d['rooms'][1]))
        for e in PLAN['exits']:
            if self.outer and abs(self.depth(e['at'])) < 0.6 and abs(self.along(e['at'])) < self.long / 2 and e['in'] == self.facing:
                self.doors.append((self.along(e['at']), e['name'], None))
        self.doors.sort()

    def along(self, p):
        return (p[0] - self.c[0]) * self.right[0] + (p[1] - self.c[1]) * self.right[1]

    def depth(self, p):
        return (p[0] - self.c[0]) * self.out[0] + (p[1] - self.c[1]) * self.out[1]

    def plan(self, u, d=0.0):
        return self.c[0] + self.right[0] * u + self.out[0] * d, self.c[1] + self.right[1] * u + self.out[1] * d

    def free(self, margin=0.0):
        """The stretches of wall between the doors."""
        out, a = [], -self.long / 2
        for u, _, _ in self.doors:
            out.append((a, u - DOOR - margin)); a = u + DOOR + margin
        out.append((a, self.long / 2))
        return [(a, b) for a, b in out if b - a > 0.05]


def sheet(m, M, us, hs, holes, mat, col, flip=False, back=0.0):
    """A flat sheet facing -y with rectangular holes in it (u0, u1, h0, h1)."""
    cu = sorted({*us, *(min(max(v, us[0]), us[1]) for h in holes for v in h[:2])})
    old = m.place; m.place = old @ M
    for a, b in zip(cu, cu[1:]):
        if b - a < 1e-4:
            continue
        mid = (a + b) / 2
        here = sorted((h[2], h[3]) for h in holes if h[0] < mid < h[1])
        z = hs[0]
        for lo, hi in here + [(hs[1], hs[1])]:
            if lo - z > 1e-4:
                q = [(a, back, z), (b, back, z), (b, back, lo), (a, back, lo)]
                m.quad(q if not flip else q[::-1], mat, col)
            z = max(z, hi)
    m.place = old


def bar(m, side, a, b, h, tall, deep, mat, col, bevel=0.0, off=0.0, **k):
    """A strip along a wall from u = a to b, its underside at h."""
    old = m.place; m.place = old @ side.place
    m.box(((a + b) / 2, -(deep / 2 + off), h + tall / 2), (b - a, deep, tall), mat, col, bevel, 1, **k)
    m.place = old


# What each room is made of: floor, wall, dado, ceiling, trims, and the colour of its beams.
STYLE = {
    0: dict(floor=('Concrete', '#8b8d8f'), wall=('Plaster', '#7d8488'), dado=('Paint', '#3c5a66'), ceiling='#3d4146', trim=('Paint', '#2c3034')),
    1: dict(floor=('Tiles', '#c9c0ae'), wall=('Plaster', '#c9b792'), dado=('Marble', '#4a5a50'), ceiling='#c8bda5', trim=('Marble', '#e0d8c8')),
    2: dict(floor=('Parquet', '#8a5a36'), wall=('Fabric', '#6e2230'), dado=('Wood', '#4a2618'), ceiling='#b6a78e', trim=('Wood', '#5a3220')),
    3: dict(floor=('Marble', '#c4c2bc'), wall=('Plaster', '#7f93a6'), dado=('Marble', '#d8d4c9'), ceiling='#cfcdc6', trim=('Marble', '#e6e2d8')),
    4: dict(floor=('Marble', '#b9b2a4'), wall=('Plaster', '#3e5f63'), dado=('Marble', '#d9d2c2'), ceiling='#bfb8a8', trim=('Marble', '#e6e0d2')),
    5: dict(floor=('Marble', '#5a5e74'), wall=('Fabric', '#403884'), dado=('Wood', '#3d2234'), ceiling='#35324e', trim=('Gold', '#d2a850')),
    6: dict(floor=('Stone', '#c9ab78'), wall=('Stone', '#c39f69'), dado=('Stone', '#9a7848'), ceiling='#7f6741', trim=('Stone', '#dcbf8b')),
    7: dict(floor=('Tiles', '#6d7a80'), wall=('Plaster', '#5c7566'), dado=('Wood', '#5b3a24'), ceiling='#b5b6ae', trim=('Marble', '#d9d5c8')),
    8: dict(floor=('Stone', '#7f7a74'), wall=('Stone', '#857c72'), dado=('Wood', '#4a2c1c'), ceiling='#65513f', trim=('Wood', '#3d2417')),
}
# Skylights (x, z, half x, half z) and, for outside walls, windows (side, u, half width).
SKY = {0: [], 1: [(0, -8.2, 2.6, 1.1)], 2: [(13.5, -11, 4.2, 1.3)], 3: [(-13.4, 0, 1.6, 3.6)], 4: [], 5: [(13.5, 0.0, 1.5, 1.0)], 6: [], 7: [(0, 11, 3.6, 2.4)], 8: [(15.6, 11, 1.2, 2.6)]}
WINDOWS = {0: [('S', -4.7, 0.9), ('S', 0, 0.9), ('S', 4.7, 0.9)], 1: [('S', -3.6, 0.8), ('S', 3.6, 0.8)], 2: [], 3: [('W', -3.4, 0.8), ('W', 0, 0.8), ('W', 3.4, 0.8)], 5: [], 6: [('W', -2.6, 0.55), ('W', 1.2, 0.55)], 7: [('N', -2.4, 0.9), ('N', 0.4, 0.9)], 8: []}
GAPS = {k: [w for w in v] for k, v in WINDOWS.items()}


def Shell(room):
    """Floor, walls, ceiling, doors and windows."""
    m = Model(f'R{room}')
    st = STYLE[room]
    x0, x1, z0, z1 = bounds(room)
    fm, fc = st['floor']
    m.quad([spot(x1, z0), spot(x0, z0), spot(x0, z1), spot(x1, z1)][::-1], fm, fc)
    dado, dh = st['dado'], 1.0
    tm, tc = st['trim']
    for n in 'SNWE':
        s = Side(room, n)
        holes = [(u - DOOR, u + DOOR, 0, DOORTALL if e is None else 2.56) for u, e, _ in s.doors]
        wins = [(u - w, u + w, 2.1 if room else 3.0, 4.3) for side, u, w in WINDOWS.get(room, []) if side == n]
        sheet(m, s.place, (-s.long / 2, s.long / 2), (0, TALL), holes + wins, *st['wall'])
        for a, b in s.free(0.17):
            bar(m, s, a, b, 0, dh, 0.03, *dado)
            if room not in (0, 6):
                k = max(1, round((b - a) / 1.15)); w = (b - a) / k
                for i in range(k):
                    if w > 0.45:
                        bar(m, s, a + w * i + 0.11, a + w * (i + 1) - 0.11, 0.27, 0.58, 0.018, dado[0], shade(dado[1], 1.22), 0.008, off=0.03)
            bar(m, s, a, b, 0, 0.16, 0.06, tm, tc, 0.015); bar(m, s, a, b, dh, 0.07, 0.07, tm, tc, 0.018)
        L = s.long / 2
        if room != 0:  # cornice
            bar(m, s, -L, L, TALL - 0.16, 0.16, 0.26, tm, tc, 0.03); bar(m, s, -L, L, TALL - 0.28, 0.13, 0.15, tm, tc, 0.03); bar(m, s, -L, L, TALL - 0.55, 0.05, 0.05, tm, tc, 0.012)
        for u0, u1, h0, h1 in wins:
            window(m, s, (u0 + u1) / 2, (u1 - u0) / 2, h0, h1, (tm, tc))
        for u, e, other in s.doors:
            doorway(m, s, u, e, other, (tm, tc))
    # Ceiling, with wells for the skylights.
    cc = st['ceiling']
    if room == 4:
        dome(m, cc)
    else:
        M = Matrix.Translation(spot((x0 + x1) / 2, (z0 + z1) / 2, TALL)) @ turn(x=-90)  # a sheet facing down: u = Blender x, h = -y ... so h runs along +z of the plan
        cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
        hx, hz = (x1 - x0) / 2, (z1 - z0) / 2
        holes = [(-(x - cx) - a, -(x - cx) + a, (z - cz) - b, (z - cz) + b) for x, z, a, b in SKY[room]]
        ceiling(m, cx, cz, hx, hz, holes, cc)
        for x, z, a, b in SKY[room]:
            skylight(m, x, z, a, b, (tm, tc))
        beams(m, room, cx, cz, hx, hz, holes, (tm, tc))
    return m


def ceiling(m, cx, cz, hx, hz, holes, col):
    """Seen from below. holes are in (Blender x from the middle, plan z from the middle)."""
    xs = sorted({-hx, hx, *(v for h in holes for v in h[:2])})
    o = spot(cx, cz, TALL)
    for a, b in zip(xs, xs[1:]):
        z = -hz
        for lo, hi in sorted((h[2], h[3]) for h in holes if h[0] < (a + b) / 2 < h[1]) + [(hz, hz)]:
            if lo - z > 1e-4:
                m.quad([o + Vector((a, -z, 0)), o + Vector((a, -lo, 0)), o + Vector((b, -lo, 0)), o + Vector((b, -z, 0))][::-1] if False else [o + Vector((a, -z, 0)), o + Vector((b, -z, 0)), o + Vector((b, -lo, 0)), o + Vector((a, -lo, 0))][::1], 'Plaster', col)
            z = max(z, hi)


def beams(m, room, cx, cz, hx, hz, holes, trim):
    if room == 0:  # bare steel
        for i in range(5):
            x = cx - hx + (i + 0.5) * hx * 2 / 5
            m.box(spot(x, cz, TALL - 0.12), (0.16, hz * 2, 0.24), 'Metal', '#5d3a2a', 0.01, 1)
        return
    mat, col = trim
    nx, nz = max(2, round(hx * 2 / 2.9)), max(2, round(hz * 2 / 2.9))
    def clear(u0, u1, z0, z1):
        return all(u1 < h[0] - 0.02 or u0 > h[1] + 0.02 or z1 < h[2] - 0.02 or z0 > h[3] + 0.02 for h in holes)
    w = 0.13
    for i in range(1, nx):
        u = -hx + i * hx * 2 / nx
        for k in range(nz):
            a, b = -hz + k * hz * 2 / nz, -hz + (k + 1) * hz * 2 / nz
            if clear(u - w, u + w, a, b):
                m.box((o := spot(cx, cz, TALL - 0.07)) + Vector((u, -(a + b) / 2, 0)), (w * 2, b - a, 0.14), mat, col, 0.02, 1)
    for k in range(1, nz):
        z = -hz + k * hz * 2 / nz
        for i in range(nx):
            a, b = -hx + i * hx * 2 / nx, -hx + (i + 1) * hx * 2 / nx
            if clear(a, b, z - w, z + w):
                m.box(spot(cx, cz, TALL - 0.07) + Vector(((a + b) / 2, -z, 0)), (b - a, w * 2, 0.135), mat, col, 0.02, 1)


def skylight(m, x, z, a, b, trim):
    o = spot(x, z, TALL)
    up = 0.7
    for sx, sy, w in ((0, -1, a), (0, 1, a), (-1, 0, b), (1, 0, b)):
        # The four sides of the well, looking inwards.
        if sx == 0:
            c = [(-a * -sy, sy * b, 0), (a * -sy, sy * b, 0), (a * -sy, sy * b, up), (-a * -sy, sy * b, up)]
        else:
            c = [(sx * a, -b * sx, 0), (sx * a, b * sx, 0), (sx * a, b * sx, up), (sx * a, -b * sx, up)]
        c = [o + Vector(p) for p in c]
        n = (c[1] - c[0]).cross(c[2] - c[0])
        if n.dot(Vector((-sx, -sy, 0))) < 0:
            c.reverse()
        m.quad(c, 'Plaster', '#d8d4ca')
    t = 0.09
    for s in (-1, 1):
        m.box(o + Vector((0, s * (b + t / 2), -0.03)), (2 * a + 2 * t, t, 0.1), *trim, 0.02, 1); m.box(o + Vector((s * (a + t / 2), 0, -0.03)), (t, 2 * b, 0.1), *trim, 0.02, 1)
    for i in range(1, max(2, round(a * 2 / 0.9))):
        m.box(o + Vector((-a + i * 2 * a / max(2, round(a * 2 / 0.9)), 0, up - 0.05)), (0.06, 2 * b, 0.09), 'Metal', IRON)
    for i in range(1, max(2, round(b * 2 / 0.9))):
        m.box(o + Vector((0, -b + i * 2 * b / max(2, round(b * 2 / 0.9)), up - 0.05)), (2 * a, 0.06, 0.09), 'Metal', IRON)
    m.quad([o + Vector(p) for p in ((-a, -b, up), (-a, b, up), (a, b, up), (a, -b, up))], 'Glow', '#24406e', part='Sky')


def window(m, s, u, w, h0, h1, trim):
    old = m.place; m.place = old @ s.place
    d = 0.24
    for c, q in (((-1, 0), [(u - w, d, h0), (u - w, 0, h0), (u - w, 0, h1), (u - w, d, h1)]), ((1, 0), [(u + w, 0, h0), (u + w, d, h0), (u + w, d, h1), (u + w, 0, h1)]), ((0, -1), [(u - w, 0, h0), (u - w, d, h0), (u + w, d, h0), (u + w, 0, h0)]), ((0, 1), [(u - w, d, h1), (u - w, 0, h1), (u + w, 0, h1), (u + w, d, h1)])):
        n = (Vector(q[1]) - Vector(q[0])).cross(Vector(q[2]) - Vector(q[0]))
        if n.x * -c[0] + n.z * -c[1] < 0:
            q.reverse()
        m.quad(q, 'Plaster', '#d8d4ca')
    t = 0.1
    m.box((u, -0.05, h0 - 0.05), (2 * w + 0.34, 0.14, 0.1), *trim, 0.02, 1); m.box((u, -0.03, h1 + t / 2), (2 * w + 2 * t, 0.06, t), *trim, 0.015, 1)
    for x in (-1, 1):
        m.box((u + x * (w + t / 2), -0.03, (h0 + h1) / 2), (t, 0.06, h1 - h0), *trim, 0.015, 1)
    nx, nz = max(2, round(w * 2 / 0.5)), max(2, round((h1 - h0) / 0.6))
    for i in range(1, nx):
        m.box((u - w + 2 * w * i / nx, d - 0.05, (h0 + h1) / 2), (0.035, 0.04, h1 - h0), 'Metal', IRON)
    for i in range(1, nz):
        m.box((u, d - 0.05, h0 + (h1 - h0) * i / nz), (2 * w, 0.04, 0.035), 'Metal', IRON)
    m.quad([(u - w, d - 0.01, h0), (u + w, d - 0.01, h0), (u + w, d - 0.01, h1), (u - w, d - 0.01, h1)], 'Glow', '#24406e', part='Sky')
    m.place = old


def doorway(m, s, u, exit_, other, trim):
    old = m.place; m.place = old @ s.place @ move(u, 0, 0)
    w, h = 0.17, DOORTALL
    if exit_ is None:
        # Each room builds its own half of the opening.
        for x in (-1, 1):
            m.box((x * (DOOR + w / 2), 0.1, h / 2 + 0.02), (w, 0.3, h + 0.04), *trim, 0.0); m.box((x * (DOOR + w / 2), -0.065, h / 2), (w + 0.04, 0.05, h), *trim, 0.012, 1); m.box((x * (DOOR + w / 2), -0.06, 0.13), (w + 0.09, 0.09, 0.26), *trim, 0.012, 1)
        m.box((0, 0.1, h + 0.11), (2 * DOOR + 2 * w, 0.3, 0.22), *trim); m.box((0, -0.06, h + 0.12), (2 * DOOR + 2 * w + 0.1, 0.08, 0.26), *trim, 0.015, 1); m.box((0, -0.1, h + 0.29), (2 * DOOR + 2 * w + 0.3, 0.2, 0.09), *trim, 0.025, 1)
        m.quad([(-DOOR, -0.0, 0.0), (DOOR, -0.0, 0.0), (DOOR, 0.25, 0.0), (-DOOR, 0.25, 0.0)], 'Marble', '#3a3f44'); m.box((0, 0.0, 0.001), (2 * DOOR, 0.05, 0.008), 'Metal', BRASS)
        m.box((0, -0.115, h + 0.53), (1.9, 0.03, 0.3), 'Wood', '#2b1812', 0.01, 1); m.text(PLAN['rooms'][other], (0, -0.132, h + 0.525), 0.17, 'Gold', GOLD, 0.004, fine=1)
    else:
        m.box((0, 0.22, 1.35), (2.75, 0.02, 2.7), 'Paint', '#07090d'); m.quad([(-1.4, 0.0, 0.0), (1.4, 0.0, 0.0), (1.4, 0.25, 0.0), (-1.4, 0.25, 0.0)], 'Concrete', '#4a4d50')
    m.place = old


def dome(m, col):
    """The rotunda's ceiling: a round opening on the columns, a coffered dome and an eye to the sky."""
    R, h = 4.95, TALL
    half = INNER - WALL
    n = 48
    ring = [Vector((math.cos(a) * R, math.sin(a) * R, h)) for a in (i * 2 * math.pi / n for i in range(n))]
    def edge(a):
        k = half / max(abs(math.cos(a)), abs(math.sin(a)))
        return Vector((math.cos(a) * k, math.sin(a) * k, h))
    for i in range(n):
        a, b = i * 2 * math.pi / n, (i + 1) * 2 * math.pi / n
        m.quad([ring[i], ring[(i + 1) % n], edge(b), edge(a)], 'Plaster', col)
    prof = [(R * math.cos(t), h + 0.55 + 3.0 * math.sin(t)) for t in (math.radians(v) for v in range(0, 79, 6))]
    top = prof[-1]
    m.lathe([(top[0] - 0.02, top[1] + 0.35)] + prof[::-1] + [(R, h)], 'Plaster', '#a9b7b9', seg=n, caps=False, smooth=30)
    for r, z, t in ((R - 0.01, h + 0.05, 0.09), (R - 0.03, h + 0.5, 0.07), (top[0] + 0.05, top[1] - 0.02, 0.08)):
        m.ring((0, 0, z), r, t, 'Gold', '#d8b061', seg=n, sides=6)
    for i in range(16):
        a = i * math.pi / 8 + math.pi / 16
        m.tube([(math.cos(a) * r * 0.99, math.sin(a) * r * 0.99, z) for r, z in prof[::2]] + [(math.cos(a) * top[0], math.sin(a) * top[0], top[1])], 0.06, 'Marble', '#e6e0d2', seg=6, caps=False)
    for t in (24, 46):
        t = math.radians(t)
        m.ring((0, 0, h + 0.55 + 3.0 * math.sin(t)), R * math.cos(t) * 0.99, 0.045, 'Marble', '#e6e0d2', seg=n, sides=6)
    for k in range(4):
        a = k * math.pi / 4
        m.box((0, 0, top[1] + 0.32), (top[0] * 2, 0.05, 0.05), 'Metal', IRON, rot=(0, 0, math.degrees(a)))
    m.cyl((0, 0, top[1] + 0.36), top[0], 0.01, 'Glow', '#6f97d8', seg=24, part='Sky')
    # A beam round the tops of the columns.
    m.lathe([(4.1, h - 0.22), (4.1, h), (4.95, h), (4.95, h - 0.22), (4.1, h - 0.22)][::-1], 'Marble', '#e6e0d2', seg=n, caps=False, smooth=20)
    light('moon', 'SPOT', (0, 8.3, 0), power=2400, size=0.5, cone=36)


# ---------------------------------------------------------------- lamps

def downlight(m, x, z, power, cone=50, aim=None, y=TALL):
    """A can on the ceiling that points at the floor, or at aim (x, height, z)."""
    d = Vector((0, 0, -1)) if aim is None else (spot(aim[0], aim[2], aim[1]) - spot(x, z, y - 0.18)).normalized()
    M = Matrix.Translation(spot(x, z, y - 0.18)) @ d.to_track_quat('-Z', 'Y').to_matrix().to_4x4()
    old = m.place; m.place = old @ M
    m.cyl((0, 0, 0.0), 0.06, 0.2, 'Paint', INK, r2=0.05, seg=14); m.cyl((0, 0, -0.1), 0.048, 0.006, 'Glow', '#ffe2b0', seg=14)
    m.place = old
    m.cyl(spot(x, z, y - 0.05), 0.012, 0.1, 'Metal', IRON, seg=6)
    p = spot(x, z, y - 0.18) + d * 0.13
    LIGHTS.append(('lamp', 'SPOT', p, d, power, 0.06, cone))


def pendant(m, x, z, y, power, col='#ffdca2', shape=0):
    o = spot(x, z)
    m.cyl(o + Vector((0, 0, (TALL + y) / 2)), 0.01, TALL - y, 'Metal', IRON, seg=6)
    if shape == 0:  # a works lamp
        m.lathe([(0.27, 0), (0.24, 0.1), (0.08, 0.2), (0.05, 0.28)], 'Paint', '#2f4a40', tuple(o + Vector((0, 0, y - 0.05))), seg=20); m.ball(o + Vector((0, 0, y - 0.02)), 0.09, 'Glow', col, seg=12)
    else:  # a globe on brass
        m.ball(o + Vector((0, 0, y)), 0.19, 'Glow', col, seg=18); m.cyl(o + Vector((0, 0, y + 0.2)), 0.07, 0.07, 'Metal', BRASS, seg=14); m.ring(o + Vector((0, 0, y)), 0.2, 0.012, 'Metal', BRASS, seg=22, sides=6)
    light('lamp', 'POINT', (x, y - 0.25, z), power=power, size=0.12)


def sconce(m, s, u, h, power):
    old = m.place; m.place = old @ s.place @ move(u, 0, h)
    m.box((0, -0.02, 0), (0.1, 0.04, 0.3), 'Metal', BRASS, 0.01, 1); m.tube([(0, -0.03, -0.08), (0, -0.14, -0.1), (0, -0.16, 0.0)], 0.012, 'Metal', BRASS, seg=6, smooth_path=2)
    m.lathe([(0.05, 0), (0.1, 0.1), (0.11, 0.13)], 'Glow', '#ffd9a0', (0, -0.16, 0.0), seg=16)
    m.place = old
    x, z = s.plan(u, 0.24)
    light('lamp', 'POINT', (x, h + 0.2, z), power=power, size=0.07)


def beacon(m, s, u, h, power=34):
    m.merge(props.Beacon(), s.place @ move(u, 0, h), part='Body')
    x, z = s.plan(u, 0.3)
    light('alarm', 'POINT', (x, h, z), power=power, size=0.12)


def hung(m, s, u, i, w, h, y=1.95, lit=7):
    """A painting on a wall."""
    m.merge(props.picture(i, w, h), s.place @ move(u, -0.045, y)); m.merge(props.picturelight(), s.place @ move(u, -0.04, y + h / 2 + 0.2)); m.merge(props.plaque(), s.place @ move(u + w / 2 + 0.28, -0.012, 1.4))
    x, z = s.plan(u, 0.27)
    LIGHTS.append(('lamp', 'AREA', spot(x, z, y + h / 2 + 0.2), Vector((-s.out[0] * -0.55, -s.out[1] * -0.55, -1)).normalized(), lit, 0.45, 0))


def banner(m, s, u, top, w, long, col, mark):
    old = m.place; m.place = old @ s.place @ move(u, -0.07, top)
    m.cyl((0, -0.02, 0), 0.022, w + 0.2, 'Gold', GOLD, rot=(0, 90, 0), seg=10)
    n = 8
    pts = [(-w / 2 + w * i / n, -0.02 - 0.022 * math.sin(i * 1.7)) for i in range(n + 1)]
    for (xa, ya), (xb, yb) in zip(pts, pts[1:]):
        for k in range(2):
            tail = lambda x: -long + 0.22 * abs(x) / (w / 2) if k == 1 else -long * 0.5
            a, b = (0 if k == 0 else -long * 0.5), None
            m.quad([(xa, ya, tail(xa)), (xb, yb, tail(xb)), (xb, yb, a), (xa, ya, a)], 'Fabric', col)
    m.slab([(math.sin(i * math.pi / 5) * (0.24 if i % 2 == 0 else 0.1), math.cos(i * math.pi / 5) * (0.24 if i % 2 == 0 else 0.1)) for i in range(10)][::-1], 0.012, 'Gold', mark, at((0, -0.045, -long * 0.38), (90, 0, 0)))
    m.place = old


# ---------------------------------------------------------------- what makes each room itself

def dress(m, room):
    S = {n: Side(room, n) for n in 'SNWE'}
    r = random.Random(room)
    x0, x1, z0, z1 = bounds(room)
    for i, (x, z) in enumerate(PLAN['cases']):
        if inside(room, x, z):
            m.merge(props.StarPlinth() if i == PLAN['star'] else props.Case(), standing(x, z))
    for f in PLAN['furniture']:
        if inside(room, *f['at']):
            M = standing(f['at'][0], f['at'][1], 0, f['turn'])
            m.merge(getattr(props, f['what'])(), M)
            if f['what'] == 'Partition':  # the lamps over its pictures
                for s in (0, 180):
                    for u in (-1.15, 1.15):
                        T = M @ turn(z=s)
                        LIGHTS.append(('lamp', 'AREA', T @ Vector((u, -0.47, 2.52)), (T.to_3x3() @ Vector((0, 0.55, -1))).normalized(), 7, 0.45, 0))
    if room == 0:
        for x in (-17.5, -13.4, -9.3):
            pendant(m, x, -13.2 if x < -10 else -11.6, 3.5, 60)
        pendant(m, -17.0, -8.2, 3.5, 45)
        for i in range(22):  # hazard paint in front of the dock
            m.slab([(0, 0), (0.18, 0), (0.42, 0.36), (0.24, 0.36)], 0.004, 'Paint', '#d9a21c' if i % 2 == 0 else INK, Matrix.Translation(spot(-20.3, -9.55 - i * 0.18, 0)) @ turn(z=90))
        for h, rad, c in ((4.45, 0.09, '#7c8a90'), (4.2, 0.05, '#a53a2a'), (4.08, 0.035, '#7c8a90')):
            m.cyl(spot(-13.5, -15.6, h), rad, 14.4, 'Metal', c, rot=(0, 90, 0), seg=12); m.cyl(spot(-6.4, -11, h), rad, 9.0, 'Metal', c, rot=(90, 0, 0), seg=12)
        # The fuse box the whole power cut is about.
        k = S['N']
        m.merge(fusebox(), k.place @ move(-2.0, 0, 1.6)); m.merge(extinguisher(), k.place @ move(2.4, 0, 1.0))
        m.quad([spot(-7.6, -13.6, 0.004), spot(-14.6, -13.6, 0.004), spot(-14.6, -13.5, 0.004), spot(-7.6, -13.5, 0.004)][::-1], 'Paint', '#c9971c')
        beacon(m, S['E'], S['E'].along((-6, -8.0)), 3.4); beacon(m, S['W'], S['W'].along((-21, -14.4)), 3.4)
    if room == 1:
        m.box(spot(0, -12.9, 0.004), (2.2, 5.6, 0.012), 'Fabric', '#8c1a26'); m.box(spot(0, -7.6, 0.004), (2.2, 3.6, 0.012), 'Fabric', '#8c1a26')
        for x in (-1.04, 1.04):
            m.box(spot(x, -12.9, 0.006), (0.06, 5.6, 0.012), 'Gold', GOLD); m.box(spot(x, -7.6, 0.006), (0.06, 3.6, 0.012), 'Gold', GOLD)
        old = m.place; m.place = old @ S['S'].place
        m.text('MERIDIAN MUSEUM', (0, -0.05, 3.55), 0.5, 'Gold', GOLD, 0.03); m.place = old
        pendant(m, -2.9, -10.6, 3.5, 42, shape=1); pendant(m, 2.9, -10.6, 3.5, 42, shape=1)
        downlight(m, 0, -9.4, 260, 60, (0, 1.0, -10.6))
        for n, u in (('W', S['W'].along((-6, -8.6))), ('E', S['E'].along((6, -13.2)))):
            banner(m, S[n], u, 3.9, 1.3, 2.5, '#1c2f5e', GOLD)
        beacon(m, S['N'], 2.6, 3.9); beacon(m, S['S'], -2.3, 4.0) if False else None
        for u in (-4.6, 4.6):
            sconce(m, S['N'], u, 2.6, 14)
    if room == 2:
        for n, us in (('S', (-5.4, -2.2, 2.2, 5.4)), ('E', (-3.0, 0.4, 3.4)), ('N', (-5.2, 0.2, -2.4))):
            for j, u in enumerate(us):
                if all(abs(u - d) > 2.4 for d, _, _ in S[n].doors):
                    w = (1.9, 1.25, 1.6)[j % 3]
                    hung(m, S[n], u, (j * 3 + 'SEN'.index(n) * 2) % 8 if (j * 3 + 'SEN'.index(n) * 2) % 8 != 6 else 3, w, (1.35, 1.25, 1.2)[j % 3])
        downlight(m, 13.5, -11.6, 420, 34, (13.5, 1.2, -13.4)); downlight(m, 8.4, -9.4, 170, 75); downlight(m, 18.6, -8.4, 170, 75); downlight(m, 13.5, -9.4, 260, 85); downlight(m, 19.4, -12.4, 170, 80)
        beacon(m, S['N'], S['N'].along((7.0, -6)), 3.7); beacon(m, S['E'], S['E'].along((21, -15.2)), 3.7)
    if room == 3:
        for n in 'SN':
            for x in (-19.4, -14.6, -12.4, -7.4):
                u = S[n].along((x, 0))
                if all(abs(u - d) > 1.8 for d, _, _ in S[n].doors):
                    pilaster(m, S[n], u)
        for z in (-4.6, 4.6):
            pilaster(m, S['E'], S['E'].along((0, z)))
        for x, z in ((-17.6, -2.9), (-17.6, 2.6), (-9.3, -3), (-9.3, 3)):
            downlight(m, x + (1.6 if x < -13 else -1.6), z, 230, 40, (x, 1.9, z))
        downlight(m, -13.5, 0.9 + 3.4, 300, 30, (-13.5, 1.2, 0)); downlight(m, -13.5, -4.3, 120, 40, (-13.5, 1.5, -3.9)); downlight(m, -13.5, 2.6, 90, 36, (-13.5, 1.5, 3.9))
        m.ring(spot(-13.5, 0, 0.0), 2.3, 0.05, 'Marble', '#2f3b46', seg=48, sides=4); m.ring(spot(-13.5, 0, 0.0), 2.05, 0.02, 'Gold', GOLD, seg=48, sides=4)
        beacon(m, S['W'], 1.7, 4.0) if False else beacon(m, S['N'], S['N'].along((-13.5, 0)), 3.9); beacon(m, S['S'], S['S'].along((-9.6, 0)), 3.9)
    if room == 4:
        inlay(m)
        for k in range(4):
            a = math.radians(45 + 90 * k)
            x, z = math.sin(a) * 3.3, math.cos(a) * 3.3
            LIGHTS.append(('lamp', 'SPOT', spot(math.sin(a) * 4.3, math.cos(a) * 4.3, 4.72), (spot(0, 0, 1.2) - spot(math.sin(a) * 4.3, math.cos(a) * 4.3, 4.72)).normalized(), 260, 0.05, 26))
            m.cyl(spot(math.sin(a) * 4.3, math.cos(a) * 4.3, 4.74), 0.07, 0.08, 'Glow', '#ffeccc', seg=14)
        for n in 'SNWE':
            for u in (-3.6, 3.6):
                sconce(m, S[n], u, 2.7, 16)
                pilaster(m, S[n], u * 1.42)
        beacon(m, S['N'], 2.3, 3.9); beacon(m, S['S'], 2.3, 3.9)
    if room == 5:
        downlight(m, 13.5, 1.6, 520, 26, (13.5, 1.2, 0)); downlight(m, 13.5, -1.6, 380, 26, (13.5, 1.2, 0))
        for x, z, tx, tz in ((8.8, 3.0, 8.8, 4.4), (17.6, -3.1, 17.6, -4.5), (17.5, 0.2, 18.9, 0.2)):
            downlight(m, x, z, 200, 50, (tx, 0.8, tz))
        for x, z in ((9.4, -2.6), (10.0, 0.6), (17.4, 3.2), (15.8, -4.2)):
            downlight(m, x, z, 240, 85)
        for n in 'SNEW':
            for i in range(-6, 7):
                u = i * 1.15
                if abs(u) < S[n].long / 2 - 0.2 and all(abs(u - d) > 1.75 for d, _, _ in S[n].doors):
                    bar(m, S[n], u - 0.02, u + 0.02, 1.07, 3.38, 0.02, 'Gold', '#b98f3c')
        for u, col in ((-6.0, '#ff4058'), (-4.4, '#35e08a'), (3.6, '#4aa0ff'), (5.4, '#ffd24a')):
            niche(m, S['S'], u, col)
        m.box(spot(13.5, 0, 0.003), (4.4, 4.2, 0.01), 'Fabric', '#3d1140'); m.box(spot(13.5, 0, 0.002), (4.7, 4.5, 0.008), 'Gold', '#b98f3c')
        beacon(m, S['W'], S['W'].along((6, 3.6)), 3.9); beacon(m, S['E'], S['E'].along((21, -3.2)), 3.9)
    if room == 6:
        for n in 'SNE':
            for a, b in S[n].free(0.6):
                c = int((b - a) / 0.62)
                for i in range(c):
                    old = m.place; m.place = old @ S[n].place
                    props.glyph(m, Matrix.Translation(((a + b) / 2 + (i - (c - 1) / 2) * 0.62, -0.012, 3.3)), r.randrange(8), 0.42, '#5a2f16' if i % 3 else '#1c4a63')
                    m.place = old
                bar(m, S[n], a, b, 2.9, 0.05, 0.03, 'Paint', '#1c4a63'); bar(m, S[n], a, b, 3.65, 0.05, 0.03, 'Paint', '#8a2a1a')
        for x, z in ((-20.2, 12.5), (-16.2, 6.7), (-7.0, 15.2), (-12.0, 15.2), (-7.0, 7.4)):
            brazier(m, x, z)
        downlight(m, -17.0, 11.3, 420, 30, (-17.8, 1.2, 13.0)); downlight(m, -14.2, 11.6, 130, 70); downlight(m, -11.6, 10.2, 170, 48, (-10.2, 1.5, 10.2))
        beacon(m, S['S'], S['S'].along((-14.5, 0)), 4.3); beacon(m, S['N'], S['N'].along((-9.3, 0)), 4.3)
    if room == 7:
        for x, z, tx, tz in ((-3.4, 8.2, -1.0, 10.6), (3.6, 9.6, 1.4, 10.6), (-2.6, 13.4, -0.4, 10.8)):
            downlight(m, x, z, 420, 46, (tx, 1.9, tz))
        downlight(m, 3.8, 12.2, 330, 30, (3.8, 1.2, 13.6))
        for u in (-4.2, 4.2):
            sconce(m, S['S'], u, 2.6, 15)
        for n, u, k in (('W', S['W'].along((-6, 8.9)), 1.0), ('E', S['E'].along((6, 12.9)), 0.8), ('W', S['W'].along((-6, 7.3)), 0.55)):
            ammonite(m, S[n], u, 2.1, k)
        banner(m, S['E'], S['E'].along((6, 14.9)), 3.9, 1.2, 2.2, '#23482f', GOLD)
        beacon(m, S['S'], 2.5, 3.95); beacon(m, S['N'], -4.9, 3.95)
    if room == 8:
        for u, c, d in ((S['S'].along((8.4, 0)), '#8c1d22', '#e2b548'), (S['S'].along((11.6, 0)), '#1d3f7a', '#e9e5dc'), (S['S'].along((14.6, 0)), '#1f5b3a', '#e2b548')):
            for a in (-40, 40):
                m.merge(props.sword(2), S['S'].place @ at((u - math.sin(math.radians(a)) * 0.6, -0.07, 2.15), (0, a, 0), 1.15))
            m.merge(props.shield(1, c, d), S['S'].place @ at((u, -0.1, 2.55), size=1.3))
        for n, x, z, c in (('N', 9.8, 16, '#6d1519'), ('N', 14.4, 16, '#1b2f5c'), ('N', 18.4, 16, '#6d1519'), ('E', 21, 13.6, '#1b2f5c')):
            banner(m, S[n], S[n].along((x, z)), 4.2, 1.25, 2.3, c, GOLD)
        chandelier(m, 10.4, 9.0, 3.7, 50); chandelier(m, 18.2, 8.6, 3.7, 40)
        downlight(m, 17.0, 11.2, 420, 30, (17.8, 1.2, 12.6)); downlight(m, 9.8, 12.8, 170, 46, (9.8, 1.4, 14.8)); downlight(m, 18.6, 9.2, 120, 46, (20.1, 1.4, 9.2)); downlight(m, 11.4, 10.6, 150, 55, (13.0, 1.2, 11.4)); downlight(m, 15.2, 12.6, 150, 55, (13.4, 1.2, 11.4))
        beacon(m, S['W'], S['W'].along((6, 6.9)), 3.9); beacon(m, S['E'], S['E'].along((21, 6.9)), 3.9)


def inside(room, x, z):
    x0, x1, z0, z1 = bounds(room)
    return x0 < x < x1 and z0 < z < z1


def pilaster(m, s, u):
    bar(m, s, u - 0.2, u + 0.2, 0, 0.3, 0.13, 'Marble', '#e6e2d8', 0.015); bar(m, s, u - 0.15, u + 0.15, 0.3, 3.85, 0.08, 'Marble', '#e6e2d8', 0.01); bar(m, s, u - 0.2, u + 0.2, 4.15, 0.28, 0.14, 'Marble', '#e6e2d8', 0.02)


def niche(m, s, u, col):
    old = m.place; m.place = old @ s.place @ move(u, 0, 1.85)
    m.box((0, -0.03, 0), (0.62, 0.06, 0.82), 'Gold', '#b98f3c', 0.012, 1); m.box((0, -0.062, 0), (0.5, 0.01, 0.7), 'Fabric', '#0c0a16'); m.ball((0, -0.1, -0.02), (0.07, 0.045, 0.085), 'Jewel', col, seg=8, smooth=1); m.ring((0, -0.075, 0.02), 0.15, 0.01, 'Gold', GOLD, rot=(90, 0, 0), seg=24, sides=5)
    m.box((0, -0.08, 0.33), (0.3, 0.03, 0.012), 'Glow', '#fff0d0')
    m.place = old
    x, z = s.plan(u, 0.12)
    LIGHTS.append(('lamp', 'AREA', spot(x, z, 2.17), Vector((0, 0, -1)), 1.6, 0.2, 0))


def brazier(m, x, z):
    o = spot(x, z)
    for k in range(3):
        a = k * 2.094
        m.tube([o + Vector((math.cos(a) * 0.2, math.sin(a) * 0.2, 0)), o + Vector((math.cos(a) * 0.07, math.sin(a) * 0.07, 0.65)), o + Vector((math.cos(a) * 0.16, math.sin(a) * 0.16, 1.12))], 0.018, 'Metal', '#6b4a24', seg=6, smooth_path=2)
    m.lathe([(0.05, 1.02), (0.2, 1.1), (0.24, 1.2), (0.21, 1.2), (0.16, 1.13)], 'Metal', '#8a6a34', tuple(o), seg=20)
    # Coals; HeistView puts the flames on them.
    m.lathe([(0.19, 1.175), (0.12, 1.2), (0, 1.215)], 'Glow', '#c23a10', tuple(o), seg=14)
    light('lamp', 'POINT', (x, 1.5, z), power=34, size=0.12)


def chandelier(m, x, z, y, power):
    o = spot(x, z, y)
    m.ring(o, 0.62, 0.03, 'Metal', IRON, seg=28, sides=6)
    for k in range(4):
        a = k * math.pi / 2
        m.tube([o + Vector((math.cos(a) * 0.62, math.sin(a) * 0.62, 0)), o + Vector((0, 0, 0.7))], 0.012, 'Metal', IRON, seg=5)
    m.cyl(o + Vector((0, 0, (TALL - y + 0.7) / 2)), 0.015, TALL - y - 0.7, 'Metal', IRON, seg=6)
    for k in range(8):
        a = k * math.pi / 4
        p = o + Vector((math.cos(a) * 0.62, math.sin(a) * 0.62, 0))
        m.cyl(p + Vector((0, 0, 0.09)), 0.022, 0.13, 'Paint', '#e8dcc0', seg=8); m.ball(p + Vector((0, 0, 0.19)), (0.018, 0.018, 0.04), 'Glow', '#ffc877', seg=8)
    light('lamp', 'POINT', (x, y + 0.25, z), power=power, size=0.5)


def ammonite(m, s, u, h, k):
    old = m.place; m.place = old @ s.place @ at((u, -0.05, h), size=k)
    m.slab([(math.cos(a) * (0.52 + 0.05 * math.sin(a * 5)), math.sin(a) * (0.5 + 0.04 * math.sin(a * 7 + 1))) for a in (i * 2 * math.pi / 26 for i in range(26))], 0.06, 'Stone', '#8f8574', at((0, 0.05, 0), (90, 0, 0)), 0.015)
    pts, rad = [], []
    for i in range(90):
        a = i * 0.24
        r = 0.035 * math.exp(a * 0.11)
        pts.append((math.cos(a) * r, -0.03, math.sin(a) * r)); rad.append(r * 0.33 * (1.0 if i % 3 else 0.86))
    m.tube(pts, rad, 'Bone', '#b89a6a', seg=8); m.place = old


def fusebox():
    m = Model('Fuse')
    m.box((0, -0.09, 0), (0.7, 0.18, 0.95), 'Paint', '#6f777d', 0.015); m.box((0, -0.185, 0), (0.6, 0.02, 0.85), 'Paint', '#8a9298', 0.01); m.box((0.25, -0.205, 0), (0.03, 0.03, 0.14), 'Metal', STEEL, 0.006)
    m.slab([(-0.11, 0), (0.11, 0), (0, 0.19)], 0.004, 'Paint', '#e0b01c', at((-0.05, -0.196, 0.12), (90, 0, 0))); m.slab([(-0.005, 0.03), (0.02, 0.09), (0.005, 0.09), (0.02, 0.145), (-0.02, 0.08), (0.0, 0.08)], 0.004, 'Paint', INK, at((-0.05, -0.2, 0.12), (90, 0, 0)))
    m.cyl((0, -0.08, 1.4), 0.04, 1.9, 'Metal', '#7c8a90', seg=10); m.ball((-0.2, -0.2, 0.36), 0.016, 'Glow', '#4aff7a', seg=8)
    return m


def extinguisher():
    m = Model('Ext')
    m.cyl((0, -0.1, 0), 0.075, 0.45, 'Paint', '#b01a1a', seg=18, bevel=0.02); m.cyl((0, -0.1, 0.27), 0.025, 0.08, 'Metal', IRON, seg=10); m.tube([(0.02, -0.1, 0.3), (0.12, -0.12, 0.22), (0.1, -0.14, -0.05)], 0.013, 'Leather', INK, seg=6, smooth_path=3)
    m.box((0, -0.012, 0.0), (0.24, 0.02, 0.62), 'Paint', '#e9e5dc', 0.004)
    return m


def inlay(m):
    """The compass rose in the rotunda's floor."""
    h = 0.004
    m.lathe([(3.55, 0), (3.55, h), (3.2, h), (3.2, 0)], 'Marble', '#2f4745', seg=64, caps=False, smooth=1); m.lathe([(3.2, 0), (3.2, h + 0.001), (3.14, h + 0.001), (3.14, 0)], 'Gold', '#d2a850', seg=64, caps=False, smooth=1)
    m.lathe([(3.61, 0), (3.61, h + 0.001), (3.55, h + 0.001), (3.55, 0)], 'Gold', '#d2a850', seg=64, caps=False, smooth=1)
    for k in range(16):
        L = (3.05, 1.9, 2.5, 1.9)[k % 4]
        a = k * math.pi / 8
        w = 0.3 if k % 4 == 0 else 0.22
        d, s = Vector((math.cos(a), math.sin(a), 0)), Vector((-math.sin(a), math.cos(a), 0))
        z = h * (1 + 0.5 * (3 - k % 4)) if k % 2 == 0 else h * 0.8
        for q, c in ((1, '#7a2230'), (-1, '#d9cfba')):
            p = [(0, 0), tuple((d * 0.7 + s * w * q).xy), tuple((d * L).xy)]
            m.slab(p if q < 0 else p, z, 'Marble', c if k % 4 == 0 else ('#2f4745' if q > 0 else '#cdbf9f'))


def Museum():
    LIGHTS.clear()
    out = []
    for room in range(9):
        m = Shell(room)
        dress(m, room)
        for (part, mat), b in m.bins.items():
            if mat == 'Glow' and part != 'Sky':
                b['c'] = [(c[0], c[1], c[2], 0.5 if part == 'Light' or c[:3] == (1, 1, 1) else 1.0) for c in b['c']]
        out.append(m)
    return out
