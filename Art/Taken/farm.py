"""The farm itself: ground, barn, farmhouse, shed, fences and what's on the horizon. The roofs are in pieces of their own (Roof0...),
in the order of Farm.Roofs, since the beam pulls them off. Everything is given in the game's metres and turned by G()."""
from yard import *

THICK = FARM['wall']


# ---------------------------------------------------------------- boards

def plank(p, mat, col, corner, along, across, deep, cuts=1, gloss=None):
    """A board: from one corner, three vectors (game axes). Cut across its length so that shade can change along it."""
    c, u, v, w = (Vector(q) for q in (corner, along, across, deep))
    if u.cross(v).dot(w) > 0:
        v, c = -v, c + v
    vs, fs = [], []
    for i in range(cuts + 1):
        o = c + u * (i / cuts)
        vs += [o, o + v, o + v + w, o + w]
    for i in range(cuts):
        a, b = i * 4, i * 4 + 4
        for k in range(4):
            fs.append((a + k, a + (k + 1) % 4, b + (k + 1) % 4, b + k))
    e = cuts * 4
    fs += [(3, 2, 1, 0), (e, e + 1, e + 2, e + 3)]
    p.mesh([G(*q) for q in vs], fs, mat, col, smooth=1, **({} if gloss is None else {'gloss': gloss}))


def beam(p, a, b, wide, deep, col=BOARD_DARK, mat='Wood', up=(0, 1, 0), cuts=0):
    a, b = Vector(a), Vector(b)
    d = (b - a)
    side = d.cross(Vector(up))
    side = (side if side.length > 1e-4 else d.cross(Vector((1, 0, 0)))).normalized()
    top = side.cross(d).normalized()
    plank(p, mat, col, a - side * wide / 2 - top * deep / 2, d, side * wide, top * deep, cuts or max(1, int(d.length / 1.2)))


def shade_of(col, *seed, spread=0.16):
    return kit.shade(col, 1 - spread / 2 + spread * chance(*seed))


def grid(p, mat, col, corner, u, v, nu, nv, smooth=1, **k):
    """A flat piece of wall or floor in squares, facing u x v (game axes)."""
    c, u, v = Vector(corner), Vector(u), Vector(v)
    vs = [G(*(c + u * (i / nu) + v * (j / nv))) for j in range(nv + 1) for i in range(nu + 1)]
    fs = []
    for j in range(nv):
        for i in range(nu):
            a = j * (nu + 1) + i
            fs.append((a, a + nu + 1, a + nu + 2, a + 1) if u.cross(v).dot(Vector(k.get('face', u.cross(v)))) > 0 else (a, a + 1, a + nu + 2, a + nu + 1))
    k.pop('face', None)
    p.mesh(vs, fs, mat, col, smooth=smooth, **k)


# ---------------------------------------------------------------- the houses, as the rules have them

class House:
    def __init__(self, d):
        self.name, self.tall, self.ridge, self.wide, self.deep, self.doors = d['name'], d['tall'], d['ridge'], d['wide'], d['deep'], d['doors']
        self.x0, self.z0 = d['low']; self.x1, self.z1 = d['high']
        self.mid = (self.z0 + self.z1) / 2
        half = self.mid - self.z0
        # The roof from the wall to the ridge: (metres in, height).
        self.slope = [(0, self.tall), (2.2, 5.95), (half, self.ridge)] if self.name == 'BARN' else [(0, self.tall), (half, self.ridge)]

    def roof(self, z):
        d = min(z - self.z0, self.z1 - z)
        s = self.slope
        for (a, ya), (b, yb) in zip(s, s[1:]):
            if d <= b or (b, yb) == s[-1]:
                return ya + (yb - ya) * (d - a) / (b - a)

    def sides(self):
        """(runs north-south, where the line is, from, to, which way is out)"""
        return ((False, self.z0, self.x0, self.x1, -1), (False, self.z1, self.x0, self.x1, 1), (True, self.x0, self.z0, self.z1, -1), (True, self.x1, self.z0, self.z1, 1))

    def gaps(self, across, line):
        return sorted(((d['at'][1] if across else d['at'][0]), d['half']) for d in self.doors if d['across'] == across and abs((d['at'][0] if across else d['at'][1]) - line) < 0.1)


HOUSES = [House(h) for h in FARM['houses']]
BARN, HOME, SHED = HOUSES


def spot(across, line, t, y, out=0.0):
    return Vector((line + out, y, t)) if across else Vector((t, y, line + out))


def door_high(h, half):
    return 3.0 if half > 1.2 else 2.15


def stretches(h, across, line, a, b):
    """The wall from a to b as (from, to, foot): whole where there's no door, only the top above one."""
    out, t = [], a
    for mid, half in h.gaps(across, line):
        out.append((t, mid - half, 0.0)); out.append((mid - half, mid + half, door_high(h, half))); t = mid + half
    out.append((t, b, 0.0))
    return [q for q in out if q[1] - q[0] > 0.02]


def wall_tops(p, h, col):
    """What's seen of the walls from above, once the roof has gone."""
    t = THICK + 0.02
    for z in (h.z0, h.z1):
        plank(p, 'Wood', col, (h.x0 - t, h.tall - (0.10 if h is SHED else 0.08), z - t), (h.x1 - h.x0 + 2 * t, 0, 0), (0, 0, 2 * t), (0, 0.05, 0), 10)
    s = [(h.z0 + d, y) for d, y in h.slope] + [(h.z1 - d, y) for d, y in reversed(h.slope[:-1])]
    for x in (h.x0, h.x1):
        for (za, ya), (zb, yb) in zip(s, s[1:]):
            plank(p, 'Wood', col, (x - t, ya - 0.05, za), (0, yb - ya, zb - za), (2 * t, 0, 0), (0, 0.05, 0), 4)


def door_frames(p, h, col, wide=0.14):
    for across, line, a, b, out in h.sides():
        for mid, half in h.gaps(across, line):
            top = door_high(h, half)
            for s in (-1, 1):
                beam(p, spot(across, line, mid + s * (half + wide * 0.2), 0), spot(across, line, mid + s * (half + wide * 0.2), top), wide, 2 * THICK + 0.10, col, 'Paint', up=(0, 0, 1) if across else (1, 0, 0), cuts=4)
            beam(p, spot(across, line, mid - half - wide * 0.7, top + 0.05), spot(across, line, mid + half + wide * 0.7, top + 0.05), 2 * THICK + 0.12, wide, col, 'Paint')


def leaf(p, across, line, hinge, way, wide, high, out, col, trim, cross=False, off=0.0):
    """A door swung all the way open, flat against the wall outside: from its hinge `way` (+1 or -1) along the wall."""
    o = line + out * (THICK + 0.05 + off)
    a = spot(across, o, hinge, 0.06)
    along = spot(across, 0, wide * way, 0)
    n = max(3, round(wide / 0.24))
    for i in range(n):
        plank(p, 'Paint', lambda v, i=i: mix(shade_of(col, i, hinge), '#3b332a', 0.45 * max(0, 1 - v.z / 0.5)), a + along * (i / n + 0.004), Vector((0, high - 0.08, 0)), along * (1 / n - 0.008), spot(across, out * 0.035, 0, 0), 3)
    for y in (0.12, high - 0.26):
        plank(p, 'Paint', trim, a + Vector((0, y, 0)) + spot(across, out * 0.035, 0, 0), along, (0, 0.16, 0), spot(across, out * 0.03, 0, 0), 2)
    for t in (0.0, 1 - 0.16 / wide):
        plank(p, 'Paint', trim, a + along * t + Vector((0, 0.12, 0)) + spot(across, out * 0.035, 0, 0), (0, high - 0.24, 0), along * (0.16 / wide), spot(across, out * 0.032, 0, 0), 3)
    if cross:
        lo, hi = a + along * 0.08 + Vector((0, 0.3, 0)), a + along * 0.92 + Vector((0, high - 0.3, 0))
        beam(p, lo + spot(across, out * 0.05, 0, 0), hi + spot(across, out * 0.05, 0, 0), 0.03, 0.15, trim, 'Paint')
        lo.y, hi.y = hi.y, lo.y
        beam(p, lo + spot(across, out * 0.055, 0, 0), hi + spot(across, out * 0.055, 0, 0), 0.03, 0.15, trim, 'Paint')


def windows(p, h, places, lit, trim, wide=0.95, high=1.05, foot=1.0):
    """A sash window on both sides of the wall: warm curtains outside, dark panes within."""
    for across, line, t, out, on in places:
        for side in (out, -out):
            o = line + side * (THICK + (0.03 if side == out else 0.02))
            a = spot(across, o, t - wide / 2, foot)
            u, v = spot(across, 0, wide, 0), Vector((0, high, 0))
            col = lit if side == out and on else '#141a22'
            curtain = lambda q, on=on, side=side: kit.shade(col, (0.75 + 0.3 * math.sin((q.x + q.y) * 34)) * (0.72 + 0.5 * min(1, max(0, (q.z - foot) / high)))) if side == out and on else kit.rgb(col)
            face = spot(across, side, 0, 0)
            grid(p, 'Glow' if side == out and on else 'Glass', curtain, a, u, v, 8, 3, face=face, **({'gloss': 0.2} if on else {}))
            f = face * 0.05
            for k in (0, 0.5, 1):
                plank(p, 'Paint', trim, a + u * k - u.normalized() * (0.05 if k in (0, 1) else 0.018), v, u.normalized() * (0.10 if k in (0, 1) else 0.036), f)
            for k in (0, 0.5, 1):
                plank(p, 'Paint', trim, a + v * k - Vector((0, 0.05 if k in (0, 1) else 0.02, 0)) - u * 0.06, u * 1.12, (0, 0.10 if k in (0, 1) else 0.04, 0), f * (1.6 if k == 0 else 1.0))


# ---------------------------------------------------------------- the barn

def barn():
    h, p = BARN, Piece('Barn')
    p.part = 'Barn'
    for across, line, a, b, out in h.sides():
        for t0, t1, foot in stretches(h, across, line, a, b):
            n = max(1, round((t1 - t0) / 0.27))
            for i in range(n):
                s, e = t0 + (t1 - t0) * i / n, t0 + (t1 - t0) * (i + 1) / n
                top0, top1 = (h.roof(s), h.roof(e)) if across else (h.tall, h.tall)
                off, gap = 0.018 * chance(i, line, t0), 0.007
                col = shade_of(RED, i, line, t0, spread=0.34)
                paint = lambda v, col=col: mix(mix(col, '#8d7a66', 0.55 * max(0, rough(v, 0.35, 5) - 0.12)), '#33281f', 0.55 * max(0.0, 1 - v.z / 0.75))
                cuts = 5 if foot == 0 else 2
                for side in (1, -1):
                    o = line + out * side * (THICK - 0.03)
                    d = out * side * (0.03 + (off if side > 0 else 0))
                    vs = []
                    for k in range(cuts + 1):
                        for q, tt in ((s + gap, top0), (e - gap, top1)):
                            y = foot + (tt - foot) * k / cuts
                            vs += [spot(across, o, q, y), spot(across, o + d, q, y)]
                    fs = []
                    for k in range(cuts):
                        m = k * 4
                        fs += [(m + 1, m + 3, m + 7, m + 5), (m, m + 1, m + 5, m + 4), (m + 3, m + 2, m + 6, m + 7)]
                    m = cuts * 4
                    fs += [(m, m + 1, m + 3, m + 2), (2, 3, 1, 0)]
                    face(p, vs, fs, 'Paint' if side > 0 else 'Wood', paint if side > 0 else shade_of(BOARD_DARK, i, line, spread=0.3), spot(across, d, 0, 0))
            # one dark sheet between the two skins, so that no light comes through the cracks
            if across:
                m = 14
                for i in range(m):
                    s, e = t0 + (t1 - t0) * i / m, t0 + (t1 - t0) * (i + 1) / m
                    for w in (0.05, -0.05):
                        face(p, [spot(across, line + w, s, foot), spot(across, line + w, e, foot), spot(across, line + w, e, h.roof(e) - 0.02), spot(across, line + w, s, h.roof(s) - 0.02)], [(0, 1, 2, 3)], 'Wood', '#17120e', spot(across, w, 0, 0))
            else:
                for w in (0.05, -0.05):
                    face(p, [spot(across, line + w, t0, foot), spot(across, line + w, t1, foot), spot(across, line + w, t1, h.tall), spot(across, line + w, t0, h.tall)], [(0, 1, 2, 3)], 'Wood', '#17120e', spot(across, w, 0, 0))
    door_frames(p, h, CREAM, 0.18); wall_tops(p, h, BOARD_DARK)
    # corners, and white boards along the edges of the gables
    for x in (h.x0, h.x1):
        for z in (h.z0, h.z1):
            beam(p, (x, 0, z), (x, h.tall, z), 0.32, 0.32, CREAM, 'Paint', cuts=5, up=(1, 0, 0))
        o = x + (-1 if x == h.x0 else 1) * (THICK + 0.05)
        s = [(h.z0 + d, y) for d, y in h.slope] + [(h.z1 - d, y) for d, y in reversed(h.slope[:-1])]
        for (za, ya), (zb, yb) in zip(s, s[1:]):
            beam(p, (o, ya - 0.10, za), (o, yb - 0.10, zb), 0.06, 0.22, CREAM, 'Paint')
        # the hay door up in the gable
        out = -1 if x == h.x0 else 1
        for i in range(5):
            plank(p, 'Paint', shade_of(RED_DARK, i, x), (o, 4.0, 9.3 + i * 0.28), (0, 1.5, 0), (0, 0, 0.27), (0.03 * out, 0, 0), 2)
        for y in (4.0, 5.4):
            plank(p, 'Paint', CREAM, (o + 0.03 * out, y, 9.24), (0, 0, 1.52), (0, 0.12, 0), (0.03 * out, 0, 0))
        for z in (9.24, 10.64):
            plank(p, 'Paint', CREAM, (o + 0.03 * out, 4.0, z), (0, 1.5, 0), (0, 0, 0.12), (0.03 * out, 0, 0))
        beam(p, (o + 0.03 * out, 4.1, 9.3), (o + 0.03 * out, 5.4, 10.7), 0.03, 0.12, CREAM, 'Paint'); beam(p, (o + 0.035 * out, 5.4, 9.3), (o + 0.035 * out, 4.1, 10.7), 0.03, 0.12, CREAM, 'Paint')
    # the big doors, slid aside on their rail; the small ones swung open
    mid, half = h.gaps(False, h.z0)[0]
    leaf(p, False, h.z0, mid - half - 0.1, -1, half + 0.05, 3.0, -1, RED, CREAM, True)
    leaf(p, False, h.z0, mid + half + 0.1, 1, half + 0.05, 3.0, -1, RED, CREAM, True)
    beam(p, (mid - 2 * half - 0.3, 3.16, h.z0 - 0.2), (mid + 2 * half + 0.3, 3.16, h.z0 - 0.2), 0.05, 0.07, IRON, 'Metal')
    leaf(p, False, h.z1, -10.9, -1, 1.7, 2.1, 1, RED, CREAM)
    leaf(p, True, h.x1, 10.8, 1, 1.5, 2.1, 1, RED, CREAM)

    # ---- inside: posts, tie beams and rafters, which stay when the roof goes
    for x in (-17, -13, -9):
        for z in (7.6, 12.4):
            beam(p, (x, 0, z), (x, 4.4, z), 0.2, 0.2, BOARD_DARK, up=(1, 0, 0), cuts=5) if (x, z) != (-13, 7.6) else None
        beam(p, (x, 3.5, h.z0 + 0.1), (x, 3.5, h.z1 - 0.1), 0.18, 0.24, BOARD_DARK)
        beam(p, (x, 5.7, 6.3), (x, 5.7, 13.7), 0.14, 0.18, BOARD_DARK)
    xs = [h.x0 + 0.25 + i * (h.x1 - h.x0 - 0.5) / 12 for i in range(13)]
    for i, x in enumerate(xs):
        for s in (-1, 1):
            edge_ = h.z0 if s < 0 else h.z1
            pts = [(x, y - 0.12, edge_ - s * d) for d, y in h.slope]
            for a, b in zip(pts, pts[1:]):
                beam(p, a, b, 0.07, 0.14, shade_of(BOARD_DARK, i, s, spread=0.3))
    beam(p, (h.x0 + 0.1, h.ridge - 0.2, h.mid), (h.x1 - 0.1, h.ridge - 0.2, h.mid), 0.08, 0.22, BOARD_DARK, cuts=8)
    for z in (h.z0 + 0.16, h.z1 - 0.16):
        beam(p, (h.x0, h.tall - 0.06, z), (h.x1, h.tall - 0.06, z), 0.16, 0.14, BOARD_DARK, cuts=10)
    for z, s in ((h.z0 + 0.14, 1), (h.z1 - 0.14, -1)):
        for y in (1.1, 2.4):
            for a, b in ((h.x0 + 0.15, -14.9), (-11.1, h.x1 - 0.15)) if s > 0 else ((h.x0 + 0.15, -11.1), (-8.9, h.x1 - 0.15)):
                beam(p, (a, y, z), (b, y, z), 0.06, 0.12, BOARD_DARK)
    # the floor: trodden earth with straw on it
    def floor(v):
        x, z = -v.x, -v.y
        straw = rough((x, z, 0), 1.6, 4) + 0.25 * rough((x, z, 0), 0.35, 9)
        return mix('#4e4030', STRAW_DARK, 0.15 + 0.9 * max(0, straw) + 0.35 * max(0, 1 - min(x - h.x0, h.x1 - x, z - h.z0, h.z1 - z) / 1.4))
    grid(p, 'Earth', floor, (h.x0, 0.025, h.z0), (h.x1 - h.x0, 0, 0), (0, 0, h.z1 - h.z0), 34, 26, face=(0, 1, 0), smooth=80)
    for i in range(420):
        x, z = h.x0 + 0.3 + 15.4 * chance(i, 1), h.z0 + 0.3 + 11.4 * chance(i, 2)
        a, l = 6.283 * chance(i, 3), 0.12 + 0.2 * chance(i, 4)
        d = Vector((math.cos(a), 0, math.sin(a))) * l
        side = Vector((-d.z, 0, d.x)).normalized() * 0.008
        q = Vector((x, 0.03 + 0.02 * chance(i, 5), z))
        face(p, [q - side, q + side, q + d + side + Vector((0, 0.015, 0)), q + d - side + Vector((0, 0.015, 0))], [(0, 1, 2, 3)], 'Hay', shade_of(STRAW, i, spread=0.5), (0, 1, 0))
    stalls(p, h)
    lamp(p, (-13, 3.05, 10.6), 3.38)
    p.bake(rays=22, reach=1.6, strong=0.85, floor=0.10)
    return p


def face(p, vs, fs, mat, col, way, **k):
    """Faces turned so that they can be seen from the side that `way` points to (or, for more than one, given that way round already)."""
    vs = [Vector(v) for v in vs]
    way = Vector(way)
    a, b, c = (vs[i] for i in fs[0][:3])
    n = (b - a).cross(c - a)
    # The game's axes are mirrored here, so what goes round one way there goes round the other way here.
    flip = n.dot(way) > 0
    p.mesh([G(*v) for v in vs], [tuple(reversed(f)) if flip else f for f in fs], mat, col, smooth=1, **k)


def stalls(p, h):
    for (ax, az), (bx, bz), high in FARM['inside']:
        if not (h.x0 < ax < h.x1 and h.z0 - 0.1 < min(az, bz) < h.z1):
            continue
        if high > 2:
            continue
        for y in (0.2, 0.52, 0.84, 1.16):
            for s in (-0.078, 0.048):
                plank(p, 'Wood', shade_of(BOARD, y, ax, s, spread=0.3), (ax + s, y - 0.12, min(az, bz)), (0, 0, abs(bz - az)), (0, 0.26, 0), (0.03, 0, 0), 5)
        for z in (min(az, bz) + 0.1, max(az, bz) - 0.05):
            beam(p, (ax, 0, z), (ax, high + 0.08, z), 0.14, 0.14, BOARD_DARK, up=(1, 0, 0), cuts=3)


def lamp(p, at_, top):
    """An oil lantern on a hook."""
    x, y, z = at_
    m = move_to(x, y - 0.42, z) @ kit.scale(1.6)
    stored('Forest Horror/Oil lantern', {'Lantern wire': ('Metal', '#2a2a2c'), 'Lantern tin': ('Metal', '#4b3a30'), 'Lantern glass': ('Glow', '#ffc06a')}, m, into=p)
    beam(p, (x, y, z), (x, top, z), 0.012, 0.012, IRON, 'Metal', up=(1, 0, 0))


def move_to(x, y, z):
    return Matrix.Translation(G(x, y, z))


# ---------------------------------------------------------------- the farmhouse

def home():
    h, p = HOME, Piece('House')
    p.part = 'House'
    paint = lambda v: mix(mix(CREAM, '#a59c8a', 0.35 * max(0, rough(v, 0.6, 2))), '#4b463a', 0.55 * max(0.0, 1 - v.z / 0.55))
    row = 0.17
    for across, line, a, b, out in h.sides():
        for t0, t1, foot in stretches(h, across, line, a, b):
            y = foot
            while y < (h.ridge if across else h.tall) - 0.02:
                y1 = min(y + row, h.ridge if across else h.tall)
                s, e = t0, t1
                if across and y > h.tall - 0.01:  # up in the gable the rows get shorter
                    d = (y1 - h.tall) / (h.ridge - h.tall) * (h.mid - h.z0)
                    s, e = max(s, h.z0 + d), min(e, h.z1 - d)
                if e - s > 0.03:
                    n = max(1, int((e - s) / 1.1))
                    lo, hi = line + out * (THICK + 0.035), line + out * (THICK + 0.012)
                    for k in range(n):
                        u, w = s + (e - s) * k / n, s + (e - s) * (k + 1) / n
                        face(p, [spot(across, lo, u, y), spot(across, lo, w, y), spot(across, hi, w, y1), spot(across, hi, u, y1)], [(0, 1, 2, 3)], 'Paint', paint, spot(across, out, 0, 0))
                    face(p, [spot(across, lo, s, y), spot(across, lo, e, y), spot(across, hi - out * 0.02, e, y), spot(across, hi - out * 0.02, s, y)], [(0, 1, 2, 3)], 'Paint', '#8d8672', (0, -1, 0))
                y = y1
            # inside: paper above, boards below
            room = lambda v: mix('#8f9a82' if -v.x < 18.4 else '#a08a86', '#5c5a4c', 0.35 * max(0, rough(v, 0.9, 8)))
            stripes = lambda v: kit.shade(room(v), 1.0 if math.sin((v.x + v.y) * 21) > 0 else 0.93)
            i_ = line - out * THICK
            n = max(1, int((t1 - t0) / 0.5))
            tops = (lambda t: h.roof(t)) if across else (lambda t: h.tall)
            for k in range(n):
                u, w = t0 + (t1 - t0) * k / n, t0 + (t1 - t0) * (k + 1) / n
                ys = [max(foot, q) for q in (0, 0.9, 1.6, 2.2)] + [None]
                for q0, q1 in zip(ys, ys[1:]):
                    if q1 is not None and q1 <= q0:
                        continue
                    ya, yb = (q1, q1) if q1 is not None else (tops(u), tops(w))
                    low = q1 == 0.9
                    face(p, [spot(across, i_, u, q0), spot(across, i_, w, q0), spot(across, i_, w, yb), spot(across, i_, u, ya)], [(0, 1, 2, 3)], 'Paint' if low else 'Cloth', '#7d6a55' if low else stripes, spot(across, -out, 0, 0))
            if foot == 0:
                plank(p, 'Paint', '#6a5845', spot(across, i_, t0, 0.88), spot(across, 0, t1 - t0, 0), (0, 0.06, 0), spot(across, -out * 0.03, 0, 0), max(1, int(t1 - t0)))
                plank(p, 'Paint', '#6a5845', spot(across, i_, t0, 0.0), spot(across, 0, t1 - t0, 0), (0, 0.12, 0), spot(across, -out * 0.025, 0, 0), max(1, int(t1 - t0)))
    door_frames(p, h, '#e9e4d6'); wall_tops(p, h, BOARD)
    for x in (h.x0, h.x1):
        for z in (h.z0, h.z1):
            beam(p, (x, 0, z), (x, h.tall, z), 0.34, 0.34, '#e9e4d6', 'Paint', up=(1, 0, 0), cuts=4)
        o = x + (-1 if x == h.x0 else 1) * (THICK + 0.06)
        for za, zb in ((h.z0, h.mid), (h.z1, h.mid)):
            beam(p, (o, h.tall - 0.08, za), (o, h.ridge - 0.08, zb), 0.06, 0.2, '#e9e4d6', 'Paint')
    windows(p, h, [(True, 12, -9.6, -1, True), (True, 12, -15.4, -1, True), (True, 24, -10.4, 1, True), (True, 24, -16.4, 1, False), (False, -18, 14, -1, True), (False, -18, 22.6, -1, False), (False, -8, 13.6, 1, True), (False, -8, 20, 1, True)], '#ffb45c', '#e9e4d6')
    leaf(p, True, 12, -12.65, -1, 1.25, 2.1, -1, '#3f5e5a', '#e9e4d6'); leaf(p, True, 24, -12.75, 1, 1.25, 2.1, 1, '#3f5e5a', '#e9e4d6'); leaf(p, False, -18, 16.65, 1, 1.25, 2.1, -1, '#3f5e5a', '#e9e4d6')

    # the wall between the rooms
    for (ax, az), (bx, bz), high in FARM['inside']:
        if not (h.x0 < ax < h.x1 and h.z0 - 0.1 < min(az, bz) < h.z1 + 0.1):
            continue
        z0, z1 = min(az, bz), max(az, bz)
        n = int((z1 - z0) / 0.5)
        for s in (-1, 1):
            o = ax + s * THICK
            for k in range(n):
                u, w = z0 + (z1 - z0) * k / n, z0 + (z1 - z0) * (k + 1) / n
                for q0, q1 in ((0, 0.9), (0.9, 1.7), (1.7, h.tall)):
                    face(p, [(o, q0, u), (o, q0, w), (o, q1, w), (o, q1, u)], [(0, 1, 2, 3)], 'Paint' if q1 == 0.9 else 'Cloth', '#7d6a55' if q1 == 0.9 else ('#8f9a82' if s < 0 else '#a08a86'), (s, 0, 0))
            plank(p, 'Paint', '#6a5845', (o, 0.88, z0), (0, 0, z1 - z0), (0, 0.06, 0), (s * 0.03, 0, 0), 4)
        face(p, [(ax - THICK, h.tall, z0), (ax + THICK, h.tall, z0), (ax + THICK, h.tall, z1), (ax - THICK, h.tall, z1)], [(0, 1, 2, 3)], 'Paint', '#6a5845', (0, 1, 0))
        for z in (z0, z1):
            if h.z0 + 0.2 < z < h.z1 - 0.2:
                beam(p, (ax, 0, z), (ax, h.tall, z), 0.3, 0.1, '#6a5845', 'Paint', up=(1, 0, 0), cuts=4)
    beam(p, (18.4, 2.2, -14.2), (18.4, 2.2, -12.6), 0.3, 0.12, '#6a5845', 'Paint')
    face(p, [(18.4, 2.2, -14.2), (18.4, 2.2, -12.6), (18.4, h.tall, -12.6), (18.4, h.tall, -14.2)], [(0, 1, 2, 3)], 'Cloth', '#8f9a82', (-1, 0, 0), m=kit.move(THICK, 0, 0))
    face(p, [(18.4, 2.2, -14.2), (18.4, 2.2, -12.6), (18.4, h.tall, -12.6), (18.4, h.tall, -14.2)], [(0, 1, 2, 3)], 'Cloth', '#a08a86', (1, 0, 0), m=kit.move(-THICK, 0, 0))

    face(p, [(18.4 - THICK, h.tall, -14.2), (18.4 + THICK, h.tall, -14.2), (18.4 + THICK, h.tall, -12.6), (18.4 - THICK, h.tall, -12.6)], [(0, 1, 2, 3)], 'Paint', '#6a5845', (0, 1, 0))

    # floors: boards, and tiles where the stove and the tub are
    for i in range(40):
        z = h.z0 + i * 0.25
        for x0, x1 in ((h.x0, h.x1),):
            face(p, [(x0 + (x1 - x0) * k / 16, 0.03, z + dz) for k in range(17) for dz in (0.004, 0.246)], [(k * 2, k * 2 + 1, k * 2 + 3, k * 2 + 2) for k in range(16)], 'Wood', shade_of('#7a5c42', i, spread=0.3), (0, 1, 0), gloss=0.35)
    face(p, [(h.x0, 0.015, h.z0), (h.x1, 0.015, h.z0), (h.x1, 0.015, h.z1), (h.x0, 0.015, h.z1)], [(0, 1, 2, 3)], 'Wood', '#1c140e', (0, 1, 0))
    for i in range(12):
        for j in range(6):
            x, z = 12.12 + i * 0.5, -17.88 + j * 0.5
            if x < 18.0:
                face(p, [(x + 0.006, 0.045, z + 0.006), (x + 0.494, 0.045, z + 0.006), (x + 0.494, 0.045, z + 0.494), (x + 0.006, 0.045, z + 0.494)], [(0, 1, 2, 3)], 'Plain', '#b9b6a6' if (i + j) % 2 else '#4c5a5c', (0, 1, 0), gloss=0.6)
    # a rug, pictures, and a lamp in each room
    rug(p, 15, -11.6, 1.5, 1.0, '#7c3a34', '#c9b48a'); rug(p, 21.4, -13.6, 1.3, 0.9, '#3e5563', '#b7a98a')
    for x, y, z, w, hh, s, col in ((18.26, 1.55, -9.2, 0.7, 0.5, -1, '#5d7a86'), (18.26, 1.5, -10.3, 0.42, 0.55, -1, '#8d6a4a'), (18.54, 1.6, -15.6, 0.6, 0.5, 1, '#6d7d55')):
        plank(p, 'Wood', '#3b2a1e', (x, y - hh / 2 - 0.04, z - w / 2 - 0.04), (0, 0, w + 0.08), (0, hh + 0.08, 0), (s * 0.03, 0, 0))
        face(p, [(x + s * 0.032, y - hh / 2, z - w / 2), (x + s * 0.032, y - hh / 2, z + w / 2), (x + s * 0.032, y + hh / 2, z + w / 2), (x + s * 0.032, y + hh / 2, z - w / 2)], [(0, 1, 2, 3)], 'Plain', lambda v, col=col: mix(col, '#d8cfae', 0.5 + 0.8 * rough(v, 0.14, 3)), (s, 0, 0))
    for x, z in ((15, -12.6), (21.5, -13)):
        p.lathe([(0.03, 0.24), (0.24, 0.02), (0.27, 0.0), (0.26, 0.02), (0.05, 0.26), (0.03, 0.30)], 'Paint', '#46665f', c=G(x, 2.15, z), seg=18, caps=False)
        p.ball(G(x, 2.2, z), 0.07, 'Glow', '#ffd08a', seg=10)
        beam(p, (x, 2.42, z), (x, 2.95, z), 0.012, 0.012, IRON, 'Metal', up=(1, 0, 0))

    # rafters and ties
    for i in range(10):
        x = h.x0 + 0.3 + i * (h.x1 - h.x0 - 0.6) / 9
        for s in (-1, 1):
            beam(p, (x, h.tall - 0.08, h.z0 if s < 0 else h.z1), (x, h.ridge - 0.12, h.mid), 0.06, 0.13, shade_of(BOARD_DARK, i, s, spread=0.3))
        if i in (0, 3, 6, 9) or abs(x - 15) < 0.7 or abs(x - 21.5) < 0.7:
            beam(p, (x, 3.0, h.z0 + 0.3), (x, 3.0, h.z1 - 0.3), 0.08, 0.14, BOARD_DARK)
    beam(p, (h.x0, h.ridge - 0.12, h.mid), (h.x1, h.ridge - 0.12, h.mid), 0.06, 0.2, BOARD_DARK, cuts=6)

    # the porch: a step, a light by the door, and the chimney at the other end
    for i in range(6):
        plank(p, 'Wood', shade_of(BOARD, i, 3, spread=0.3), (10.35 + i * 0.25, 0.0, -13.1), (0, 0, 2.2), (0.24, 0, 0), (0, 0.05, 0), 4)
    p.ball(G(11.72, 2.28, -11.1), 0.075, 'Glow', '#ffcf8a', seg=10); beam(p, (11.72, 2.38, -11.1), (11.9, 2.42, -11.1), 0.03, 0.03, IRON, 'Metal')
    p.lathe([(0.10, 0.10), (0.09, 0.14), (0.02, 0.17)], 'Metal', IRON, c=G(11.72, 2.22, -11.1), seg=10)
    x0 = h.x1 + THICK
    for j in range(36):
        y = j * 0.18
        w = 0.62 if y < 2.4 else 0.42
        for k in range(4 if w > 0.5 else 3):
            n = 4 if w > 0.5 else 3
            z = -15 - w + (k + (0.5 if j % 2 else 0) * 0.5) * 2 * w / n
            col = shade_of('#7d4638', j, k, spread=0.45)
            plank(p, 'Stone', col, (x0, y, z), (0, 0, 2 * w / n - 0.012), (0, 0.168, 0), (0.62 + 0.012 * chance(j, k, 5), 0, 0))
    p.box(G(x0 + 0.31, 6.5, -15.0), (0.8, 1.0, 0.12), 'Stone', '#8d867a', bevel=0.02, seg=1)
    p.bake(rays=22, reach=1.4, strong=0.8, floor=0.12)
    return p


def rug(p, x, z, w, d, col, other):
    def paint(v):
        a, b = (-v.x - x) / w, (-v.y - z) / d
        e = max(abs(a), abs(b))
        return mix(col, other, 1.0 if 0.72 < e < 0.86 else 0.35 if (int((a + 1) * 6) + int((b + 1) * 4)) % 2 else 0.0)
    grid(p, 'Cloth', paint, (x - w, 0.055, z - d), (2 * w, 0, 0), (0, 0, 2 * d), 24, 16, face=(0, 1, 0))


# ---------------------------------------------------------------- the shed

def shed():
    h, p = SHED, Piece('Shed')
    p.part = 'Shed'
    tin = lambda v: mix(mix('#8d979b', '#73553f', 0.75 * max(0, rough(v, 0.7, 12) + 0.05)), '#4c3a2c', 0.6 * max(0, 1 - v.z / 0.5))
    for across, line, a, b, out in h.sides():
        for t0, t1, foot in stretches(h, across, line, a, b):
            ribbed(p, lambda t, y, o: spot(across, line + out * (THICK - 0.03 + o), t, y), t0, t1, lambda t: (foot, h.roof(t) if across else h.tall), tin, spot(across, out, 0, 0), 5)
            i_ = line - out * (THICK - 0.05)
            n = max(1, int((t1 - t0) / 0.5))
            for k in range(n):
                u, w = t0 + (t1 - t0) * k / n, t0 + (t1 - t0) * (k + 1) / n
                tops = (h.roof(u), h.roof(w)) if across else (h.tall, h.tall)
                for q in range(4):
                    ya = [foot + (tt - foot) * q / 4 for tt in tops]; yb = [foot + (tt - foot) * (q + 1) / 4 for tt in tops]
                    face(p, [spot(across, i_, u, ya[0]), spot(across, i_, w, ya[1]), spot(across, i_, w, yb[1]), spot(across, i_, u, yb[0])], [(0, 1, 2, 3)], 'Tin', '#6f7577', spot(across, -out, 0, 0), gloss=0.25)
                beam(p, spot(across, i_ - out * 0.04, u, foot), spot(across, i_ - out * 0.04, u, tops[0]), 0.07, 0.07, BOARD_DARK, up=(1, 0, 0), cuts=3)
            for y in (0.9, 1.9):
                if foot < y:
                    beam(p, spot(across, i_ - out * 0.05, t0, y), spot(across, i_ - out * 0.05, t1, y), 0.05, 0.09, BOARD_DARK)
    door_frames(p, h, BOARD, 0.14); wall_tops(p, h, BOARD_DARK)
    for x in (h.x0, h.x1):
        for z in (h.z0, h.z1):
            beam(p, (x, 0, z), (x, h.tall, z), 0.3, 0.3, BOARD, up=(1, 0, 0), cuts=4)
    leaf(p, True, 16, 9.9, -1, 1.55, 2.6, -1, BOARD, BOARD_DARK, True); leaf(p, True, 16, 13.1, 1, 1.55, 2.6, -1, BOARD, BOARD_DARK, True); leaf(p, False, 8, 22.55, -1, 1.25, 2.1, -1, BOARD, BOARD_DARK)
    for i in range(8):
        x = h.x0 + 0.25 + i * (h.x1 - h.x0 - 0.5) / 7
        for s in (-1, 1):
            beam(p, (x, h.tall - 0.05, h.z0 if s < 0 else h.z1), (x, h.ridge - 0.1, h.mid), 0.06, 0.11, BOARD_DARK)
        if i in (0, 2, 5, 7):
            beam(p, (x, h.tall, h.z0), (x, h.tall, h.z1), 0.08, 0.12, BOARD_DARK)
    grid(p, 'Stone', lambda v: mix('#6d6a63', '#34302b', 0.35 + 0.9 * rough(v, 0.8, 14)), (h.x0, 0.03, h.z0), (h.x1 - h.x0, 0, 0), (0, 0, h.z1 - h.z0), 20, 16, face=(0, 1, 0), smooth=80, gloss=0.3)
    # a bare bulb
    p.ball(G(20.2, 2.36, 10.4), 0.05, 'Glow', '#ffe0a8', seg=10); beam(p, (20.2, 2.42, 10.4), (20.2, 2.9, 10.4), 0.012, 0.012, IRON, 'Metal', up=(1, 0, 0))
    # a window with nothing lit behind it
    windows(p, h, [(False, 15, 23.4, 1, False)], '#ffb45c', BOARD, 0.8, 0.7, 1.2)
    p.bake(rays=22, reach=1.4, strong=0.8, floor=0.12)
    return p


def ribbed(p, where, t0, t1, high, col, way, cuts, pitch=0.21, deep=0.035, mat='Tin'):
    """Corrugated sheet: where(along, up, out). high(along): from, to."""
    n = max(1, round((t1 - t0) / pitch))
    ts = []
    for i in range(n):
        s = t0 + (t1 - t0) * i / n
        d = (t1 - t0) / n
        ts += [(s, 0), (s + d * 0.16, deep), (s + d * 0.44, deep), (s + d * 0.60, 0)]
    ts.append((t1, 0))
    vs = [where(t, lo + (hi - lo) * k / cuts, o) for k in range(cuts + 1) for t, o in ts for lo, hi in (high(t),)]
    m = len(ts)
    fs = [(k * m + i, k * m + i + 1, k * m + m + i + 1, k * m + m + i) for k in range(cuts) for i in range(m - 1)]
    face(p, vs, fs, mat, col, way)


# ---------------------------------------------------------------- roofs

def roofs():
    p = Piece('Roofs')
    n = 0
    for h in HOUSES:
        for zi in range(h.deep):
            for xi in range(h.wide):
                x0, x1 = h.x0 + (h.x1 - h.x0) * xi / h.wide, h.x0 + (h.x1 - h.x0) * (xi + 1) / h.wide
                z0, z1 = h.z0 + (h.z1 - h.z0) * zi / h.deep, h.z0 + (h.z1 - h.z0) * (zi + 1) / h.deep
                if xi == 0: x0 -= 0.45
                if xi == h.wide - 1: x1 += 0.45
                p.part = f'Roof{n}'
                p.pivots[p.part] = G((x0 + x1) / 2, (h.tall + h.ridge) / 2, (z0 + z1) / 2)
                for s in ((-1, 1) if h.deep == 1 else (-1,) if zi == 0 else (1,)):
                    edge_ = h.z0 if s < 0 else h.z1
                    # from the eave, which hangs over, up to the ridge
                    (d0, y0), (d1, y1) = h.slope[0], h.slope[1]
                    over = 0.55
                    line = [(-over, y0 - over * (y1 - y0) / (d1 - d0))] + h.slope
                    line[0] = (line[0][0] * 0.75, line[0][1] if h is not BARN else y0 - 0.25)
                    pts = [(edge_ - s * d, y) for d, y in line]
                    for (za, ya), (zb, yb) in zip(pts, pts[1:]):
                        up = Vector((0, abs(zb - za), 0)) + Vector((0, 0, s * (yb - ya)))
                        up.normalize()
                        length = math.hypot(zb - za, yb - ya)
                        cover(p, h, n, x0, x1, za, ya, zb, yb, up, length)
                        # boards on the inside, and the dark behind them
                        face(p, [(x0, ya, za), (x1, ya, za), (x1, yb, zb), (x0, yb, zb)], [(0, 1, 2, 3)], 'Wood', '#17120e', -up)
                        m = max(1, round(length / 0.3))
                        for i in range(m):
                            a, b = i / m + 0.006 / length, (i + 1) / m - 0.006 / length
                            face(p, [(x, ya + (yb - ya) * t - 0.03 * up.y, za + (zb - za) * t - 0.03 * up.z) for t in (a, b) for x in (x0, (x0 + x1) / 2, x1)], [(0, 1, 4, 3), (1, 2, 5, 4)], 'Wood', shade_of(BOARD, i, n, spread=0.4), -up)
                    # the cut ends of the boards
                    for x, w in ((x0, -1), (x1, 1)):
                        for (za, ya), (zb, yb) in zip(pts, pts[1:]):
                            face(p, [(x, ya - 0.05, za), (x, yb - 0.05, zb), (x, yb + 0.03, zb), (x, ya + 0.03, za)], [(0, 1, 2, 3)], 'Wood', '#b99a72', (w, 0, 0))
                    za, ya = pts[0]
                    face(p, [(x0, ya - 0.07, za), (x1, ya - 0.07, za), (x1, ya + 0.08, za), (x0, ya + 0.08, za)], [(0, 1, 2, 3)], 'Paint', CREAM if h is not SHED else BOARD, (0, 0, s))
                    # half of the ridge cap
                    za, ya = pts[-1]
                    face(p, [(x0, ya + 0.12, za), (x1, ya + 0.12, za), (x1, ya + 0.02, za + s * 0.22), (x0, ya + 0.02, za + s * 0.22)], [(0, 1, 2, 3)], 'Tin', '#59616a', (0, 1, s))
                    face(p, [(x0, ya + 0.12, za), (x1, ya + 0.12, za), (x1, ya - 0.12, za), (x0, ya - 0.12, za)], [(0, 1, 2, 3)], 'Wood', '#b99a72', (0, 0, -s))
                n += 1
    p.bake(rays=16, reach=0.6, strong=0.7, floor=0.3)
    return p


def cover(p, h, n, x0, x1, za, ya, zb, yb, up, length):
    def at_(x, t, o=0.0):
        return Vector((x, ya + (yb - ya) * t, za + (zb - za) * t)) + up * (0.03 + o)
    if h is HOME:  # shingles in rows
        rows = max(2, round(length / 0.21))
        m = round((x1 - x0) / 0.30)
        for i in range(rows):
            for k in range(m):
                a = x0 + (x1 - x0) * (k + (0.5 if i % 2 else 0)) / m
                b = min(x1, a + (x1 - x0) / m - 0.012)
                j = 0.02 * chance(i, k, n)
                face(p, [at_(a, i / rows - j / length, 0.035), at_(b, i / rows - j / length, 0.035), at_(b, min(1, (i + 1.08) / rows), 0.004), at_(a, min(1, (i + 1.08) / rows), 0.004)], [(0, 1, 2, 3)], 'Stone', shade_of('#4d4f57' if chance(i, k, 7) > 0.12 else '#5d5048', i, k, n, spread=0.55), up)
        face(p, [at_(x0, 0), at_(x1, 0), at_(x1, 1), at_(x0, 1)], [(0, 1, 2, 3)], 'Stone', '#1d1e22', up)
    else:
        rust = lambda v: mix(mix('#7f8a90' if h is SHED else '#6d7379', '#7a4a33', min(1, 1.2 * max(0, rough(v, 0.9, 21) + (0.12 if h is BARN else 0.0)))), '#33373b', 0.3 * max(0, rough(v, 2.5, 22)))
        ribbed(p, lambda t, y, o: at_(t, y, o), x0, x1, lambda t: (0.0, 1.0), rust, up, 4, pitch=0.25)


# ---------------------------------------------------------------- the ground, fences and everything far away

TRACKS = FARM['tracks']


def on_track(x, z):
    """How far off the middle of the nearest track, in its own widths, and across it."""
    best = 9.0
    for pts, w in TRACKS:
        for (ax, az), (bx, bz) in zip(pts, pts[1:]):
            dx, dz = bx - ax, bz - az
            t = max(0, min(1, ((x - ax) * dx + (z - az) * dz) / (dx * dx + dz * dz)))
            best = min(best, math.hypot(x - ax - dx * t, z - az - dz * t) / w)
    return best


def in_corn(x, z, more=0.0):
    (a, b), (c, d), _ = FARM['corn']
    return a - more < x < c + more and b - more < z < d + more


def in_house(x, z, more=0.0):
    return any(h.x0 - more < x < h.x1 + more and h.z0 - more < z < h.z1 + more for h in HOUSES)


def ground_col(x, z):
    n, m = rough((x, z, 0), 4.0, 31), rough((x, z, 0), 0.9, 32)
    c = mix(GRASS, '#6f7340', 0.35 + 0.8 * n)
    c = mix(c, '#3a4a2c', 0.35 * max(0, m))
    near = min((max(h.x0 - x, x - h.x1, h.z0 - z, z - h.z1, 0) for h in HOUSES), key=lambda q: q)
    dirt = max(0.0, 1.15 - on_track(x, z) * 0.75) + 0.55 * max(0, 1 - near / 1.6)
    dirt += 0.75 * max(0, 1 - math.hypot((x + 1) / 9, (z - 6) / 9)) + 0.3 * m
    soil = mix(SOIL, '#8b7455', 0.4 + 0.7 * n)
    ruts = on_track(x, z)
    if ruts < 1.1:  # two wheels wore it down, and grass grows between them
        soil = mix(kit.shade(soil, 1.0 - 0.22 * math.exp(-((ruts - 0.5) / 0.16) ** 2)), '#5f6a3c', 0.45 * math.exp(-(ruts / 0.16) ** 2) * (0.6 + 0.4 * m))
    c = mix(c, soil, min(1, max(0, dirt * 1.3 - 0.25)))
    if in_corn(x, z, 0.4):
        c = mix('#54432f', '#6b563b', 0.5 + 0.8 * m + 0.3 * math.sin(z * 2 * math.pi / 0.8))
    return c


def ground():
    p = Piece('Ground')
    p.part = 'Ground'
    E, N = FARM['east'] + 6, FARM['north'] + 6
    nx, nz = 150, 130
    def high(x, z):
        out = max(abs(x) - FARM['east'], abs(z) - FARM['north'], 0)
        return (0.03 * rough((x, z, 0), 1.2, 33) if not in_house(x, z, 0.4) else -0.02) + 0.02 * out * (1 + rough((x, z, 0), 5, 34))
    vs = [(x, high(x, z), z) for j in range(nz + 1) for i in range(nx + 1) for x, z in ((-E + 2 * E * i / nx, -N + 2 * N * j / nz),)]
    fs = [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(nz) for i in range(nx)]
    p.mesh([G(*v) for v in vs], fs, 'Earth', lambda v: ground_col(-v.x, -v.y), smooth=90)
    # beyond the edge: fields and low hills, coarser and coarser
    rings = [0, 6, 14, 26, 44, 70, 110, 170]
    m = 96
    edge_ = []
    for k in range(m):
        a = 2 * math.pi * k / m
        c, s = math.cos(a), math.sin(a)
        r = min(E / max(1e-6, abs(c)), N / max(1e-6, abs(s)))
        edge_.append((c, s, r))
    vs = []
    for d in rings:
        for c, s, r in edge_:
            q = (r - 0.5) * (1 - min(1, d / 60)) + 48 * min(1, d / 60) + d
            x, z = c * q, s * q
            vs.append((x, (0.10 if d == 0 else 0.25 + 0.035 * d + 0.0009 * d * d * (0.6 + 0.5 * rough((x, z, 0), 60, 35))) - (0.12 if d == 0 else 0), z))
    fs = [(i * m + k, i * m + (k + 1) % m, i * m + m + (k + 1) % m, i * m + m + k) for i in range(len(rings) - 1) for k in range(m)]
    p.mesh([G(*v) for v in vs], [tuple(reversed(f)) for f in fs], 'Earth', lambda v: mix(ground_col(-v.x, -v.y), '#5a6338', 0.6), smooth=90)
    # darker under the houses' edges
    b = p.bins[('Ground', 'Earth')]
    loops = [i for f in b['f'] for i in f]
    for k, i in enumerate(loops):
        x, z = -b['v'][i][0], -b['v'][i][1]
        near = min(max(h.x0 - x, x - h.x1, h.z0 - z, z - h.z1) for h in HOUSES)
        o = 0.35 + 0.65 * min(1, max(0, near / 0.9)) if near > -0.3 else 0.15
        c = b['c'][k]
        b['c'][k] = (c[0], c[1], c[2], o)
    b['lit'] = True
    return p


def fences(p):
    for (a, b) in FARM['fences']:
        a, b = Vector((a[0], 0, a[1])), Vector((b[0], 0, b[1]))
        n = max(1, round((b - a).length / 1.9))
        along = (b - a).normalized()
        side = Vector((-along.z, 0, along.x))
        for i in range(n + 1):
            q = a.lerp(b, i / n)
            lean = Vector((0.05 * (chance(i, a.x) - 0.5), 0, 0.05 * (chance(i, a.z) - 0.5)))
            beam(p, q, q + Vector((0, 1.18 + 0.08 * chance(i, 4), 0)) + lean, 0.12, 0.12, shade_of(BOARD, i, a.x, spread=0.3), up=along, cuts=3)
        for y in (0.42, 0.74, 1.04):
            for i in range(n):
                q, r = a.lerp(b, i / n), a.lerp(b, (i + 1) / n)
                j, k = 0.05 * (chance(i, y, a.x) - 0.5), 0.05 * (chance(i, y, a.z) - 0.5)
                beam(p, q + side * 0.075 + Vector((0, y + j, 0)) - along * 0.05, r + side * 0.075 + Vector((0, y + k, 0)) + along * 0.05, 0.035, 0.13, shade_of(BOARD, i, y, a.z, spread=0.35), cuts=2)


def far():
    """The line of trees, some hills, and a neighbour's windmill, a long way off."""
    p = Piece('Far')
    p.part = 'Far'
    for i in range(230):
        a = 2 * math.pi * (i + 0.8 * chance(i, 1)) / 230
        r = 74 + 46 * chance(i, 2) + 10 * math.sin(a * 5)
        x, z = math.cos(a) * r, math.sin(a) * r
        if abs(a - 1.5 * math.pi) < 0.05:  # where the road goes
            continue
        d = r - 48
        y = 0.25 + 0.035 * d + 0.0006 * d * d
        tall = 7 + 8 * chance(i, 3)
        col = mix('#2c3a26', '#3c4a2c', chance(i, 4))
        if chance(i, 5) > 0.45:
            p.lathe([(tall * 0.05, 0), (tall * 0.05, tall * 0.12), (tall * 0.24, tall * 0.14), (tall * 0.13, tall * 0.48), (tall * 0.17, tall * 0.46), (0.0, tall)], 'Leaf', col, c=G(x, y, z), seg=9, caps=False, smooth=80, wave=lambda q, t, i=i: 1 + 0.25 * math.sin(q * 3 + i))
        else:
            p.lathe([(tall * 0.03, 0), (tall * 0.035, tall * 0.3), (tall * 0.26, tall * 0.36), (tall * 0.36, tall * 0.62), (tall * 0.24, tall * 0.9), (0.0, tall)], 'Leaf', col, c=G(x, y, z), seg=10, caps=False, smooth=80, wave=lambda q, t, i=i: 1 + 0.22 * math.sin(q * 2 + i) + 0.12 * math.sin(q * 5 + i * 2))
    for q, k in p.bins.items():
        pass
    # poles along the road, with a wire
    last = None
    for z in range(-34, -92, -12):
        x = 6.2 + 0.02 * z
        y = 0.25 + 0.03 * max(0, -z - 36)
        beam(p, (x, y - 0.4, z), (x, y + 6.6, z), 0.2, 0.2, BOARD_DARK, up=(1, 0, 0)); beam(p, (x - 0.8, y + 6.2, z), (x + 0.8, y + 6.2, z), 0.1, 0.12, BOARD_DARK)
        if last:
            for s in (-0.7, 0.7):
                a, b = Vector((last[0] + s, last[1] + 6.3, last[2])), Vector((x + s, y + 6.3, z))
                pts = [a.lerp(b, t / 6) - Vector((0, 0.5 * math.sin(math.pi * t / 6), 0)) for t in range(7)]
                p.tube([G(*q) for q in pts], 0.018, 'Plain', '#1b1c1e', seg=3, caps=False)
        last = (x, y, z)
    stored('Custom Story Maker/Windmill', {}, put(-64, 58, 140, 1.6, 1.25), into=p, tint=0.7)
    stored('Custom Story Maker/Mailbox', {}, put(4.6, -29.2, 270), into=p)
    p.bake(rays=8, reach=1.5, strong=0.4, floor=0.5)
    return p


def look(*names):
    obs = []
    for make in (ground, barn, home, shed, roofs):
        if names and make.__name__ not in names:
            continue
        q = make()
        print(make.__name__, q.faces(), flush=True)
        made = q.objects(show=True)[1]
        if make is roofs and 'open' in names:
            for o in made:
                o.location.x += 0
                if o.name.startswith(('Roof0', 'Roof1', 'Roof2', 'Roof3', 'Roof8', 'Roof9', 'Roof10', 'Roof14')):
                    bpy.data.objects.remove(o); continue
                obs.append(o)
        else:
            obs += made
    return obs
