"""The two duelists: a hooded one in black with a mask and a cape, and a bareheaded one in pale robes.

They stand with their arms half down. Bones sit exactly where Assets/Scripts/Scenarios/SaberDuel/Duelist.cs bends them:
keep the lengths below in step with Figure.cs.
"""
import math
import numpy as np
import bpy
from sculpt import *

HIP, HIP_HALF, THIGH, SHIN, ANKLE = 0.955, 0.095, 0.45, 0.43, 0.08
SHOULDER, SHOULDER_HALF, UPPER, FORE, NECK = 1.445, 0.195, 0.31, 0.27, 1.5
PALM = (-0.03, -0.078, 0.0)

SIDES = {"L": -1.0, "R": 1.0}


def unit(*v):
    v = np.array(v, float)
    return v / np.linalg.norm(v)


def leg(s):
    k = SIDES[s]
    d = unit(k * 0.04, -1, 0)
    h = V(k * HIP_HALF, HIP, 0)
    return h, h + d * THIGH, h + d * (THIGH + SHIN), d


def arm(s):
    k = SIDES[s]
    d = unit(k * 0.72, -0.694, 0)
    a = V(k * SHOULDER_HALF, SHOULDER, 0)
    return a, a + d * UPPER, a + d * (UPPER + FORE), d


def frame(down):
    """Rest axes of something that hangs along `down` with its front ahead. Columns: x, y, z. As Figure.Hang."""
    y = -np.asarray(down, float)
    z = V(0, 0, 1) - y * y[2]
    z /= np.linalg.norm(z)
    return np.stack([np.cross(y, z), y, z], 1)


TRUNK = [(0.80, 0, -0.005, 0.158, 0.118), (0.90, 0, -0.008, 0.166, 0.124), (0.98, 0, -0.004, 0.148, 0.108), (1.05, 0, 0.0, 0.142, 0.102), (1.14, 0, 0.004, 0.153, 0.11),
         (1.25, 0, 0.006, 0.172, 0.122), (1.34, 0, 0.002, 0.182, 0.124), (1.41, 0, -0.006, 0.168, 0.112), (1.46, 0, -0.012, 0.128, 0.092), (1.50, 0, -0.012, 0.078, 0.074), (1.56, 0, -0.006, 0.062, 0.064), (1.60, 0, 0, 0.06, 0.062)]


def around(P):
    """Degrees round the body: 0 ahead, 90 on the right."""
    return np.degrees(np.arctan2(P[:, 0], P[:, 2]))


def lapels(P):
    """How far a point is past the edge of each half of the robe (outer, inner), metres. Positive: under the cloth."""
    x, y = P[:, 0], P[:, 1]
    d = unit(0.17, 0.47, 0)[:2]
    n = V(-d[1], d[0])  # towards the left
    outer = (x - 0.062) * n[0] + (y - 1.5) * n[1]
    inner = (-x - 0.062) * n[0] + (y - 1.5) * n[1]
    return -outer, -inner


# ---------------------------------------------------------------- clothes

def tunic(c, dark):
    def body(P):
        d = column(P, TRUNK)
        for s, k in SIDES.items():
            a, e, w, way = arm(s)
            d = join(d, rod(P, (k * 0.035, 1.492, -0.018), a + V(-k * 0.035, -0.012, -0.004), 0.045, 0.054), 0.06)
            d = join(d, ball(P, a + V(-k * 0.022, -0.026, 0), (0.066, 0.066, 0.076)), 0.05)
        return d

    def sleeve(P, s):
        a, e, w, way = arm(s)
        ax = frame(way)
        q = (P - a) @ ax
        t, x, z = -q[:, 1], q[:, 0], q[:, 2]
        flare = ease(UPPER - 0.05, UPPER + 0.23, t)
        r = np.interp(t, [-0.06, -0.01, 0.05, 0.15, UPPER, UPPER + 0.24], [0.02, 0.05, 0.067, 0.071, 0.066, 0.083])
        sag = flare * (0.05 if dark else 0.075)
        zz = z + sag * 0.75
        rz = r + sag * np.where(zz < 0, 1.0, 0.25)
        ring = np.sqrt((x / r) ** 2 + (zz / rz) ** 2)
        turn = np.arctan2(x, zz)
        folds = 0.0035 * np.sin(t * 95 + 2.2 * np.sin(turn + 0.6) + 1.3 * np.sin(2 * turn)) * (hill(t, UPPER, 0.09) + 0.45 * hill(t, 0.1, 0.09))
        folds += 0.007 * np.sin(turn * 4 + 1.1 + t * 4) * flare + 0.0025 * noise(P, 0.11, 3)
        side = (ring - 1) * r - folds
        return np.maximum(np.maximum(side, t - 0.62), -t - 0.055)

    def keep(P):
        m = P[:, 1] - 0.937
        for s in SIDES:
            a, e, w, way = arm(s)
            z = ((P - a) @ frame(way))[:, 2]
            m = np.minimum(m, UPPER + 0.205 + 0.05 * ease(0.03, -0.12, z) - (P - a) @ way)
        return m

    def field(P):
        turn = np.radians(around(P))
        y = P[:, 1]
        d = body(P)
        front = ease(-0.01, 0.04, P[:, 2])
        out, inn = lapels(P)
        high = ease(0.99, 1.02, y)
        # Pulled in by the belt, and blousing out over it.
        d -= 0.016 * hill(y, 1.1, 0.045) + 0.005 * np.sin(turn * 11 + 3 * np.sin(turn * 2) + 1) * hill(y, 1.065, 0.055)
        d -= 0.0028 * np.sin((P[:, 0] * 0.6 + y) * 62 + 3 * noise(P, 0.35, 5)) * hill(np.abs(P[:, 0]), 0.13, 0.07) * hill(y, 1.27, 0.12)
        d -= 0.0032 * noise(P * V(1, 0.45, 1), 0.10, 9)
        for s in SIDES:
            d = join(d, sleeve(P, s), 0.032)
        # Two halves, one over the other, each with a band along its edge.
        a, b = ease(-0.0025, 0.0025, out), ease(-0.0025, 0.0025, inn)
        layer = np.maximum(b * (0.006 + 0.0035 * ease(0.036, 0.031, inn)), a * (0.0125 + 0.0035 * ease(0.036, 0.031, out)))
        back = 0.008
        d -= (layer * front + back * (1 - front)) * high
        if not dark:  # two long strips over the shoulders, down to the belt
            strip = ease(0.052, 0.056, np.abs(P[:, 0])) * ease(0.150, 0.146, np.abs(P[:, 0])) * ease(1.0, 1.02, y) * ease(0.2, 0.17, np.abs(P[:, 0]))
            hem = ease(0.056, 0.060, np.abs(P[:, 0])) * ease(0.146, 0.142, np.abs(P[:, 0]))
            d -= strip * (0.0085 - 0.0022 * hem)
        return np.maximum(d, 0.92 - y)

    def color(P):
        y = P[:, 1]
        out, inn = lapels(P)
        front = P[:, 2] > 0.02
        col = np.tile(V(*c["robe"]), (len(P), 1))
        trunk = np.ones(len(P), bool)
        for s in SIDES:
            a, e, w, way = arm(s)
            t = (P - a) @ way
            far = length(P - a - np.outer(np.clip(t, 0, 1), way))
            on = (t > 0.05) & (far < 0.17)
            trunk &= ~on
            cuff = on & (t > UPPER + 0.183 + 0.05 * ease(0.03, -0.12, P[:, 2]))
            col[cuff] = c["trim"]
        band = trunk & front & (y > 0.98) & (((out > -0.001) & (out < 0.033)) | ((inn > -0.001) & (inn < 0.033) & (out < 0)))
        col[band] = c["trim"]
        col[trunk & front & (out < -0.001) & (inn < -0.001) & (y > 1.2)] = c["under"]
        col[trunk & (y > 1.525)] = c["under"]
        if not dark:
            strip = trunk & (np.abs(P[:, 0]) > 0.054) & (np.abs(P[:, 0]) < 0.148) & (y > 1.0) & (y < 1.52)
            col[strip] = c["strip"]
        return col * (1 + 0.06 * noise(P, 0.06, 1))[:, None]

    return sheet("Tunic", field, keep, (-0.7, 0.9, -0.2), (0.7, 1.62, 0.19), 0.006 * DRAFT, "Cloth", color, 0.34, 26000, 2)


def trousers(c):
    def field(P):
        d = column(P, [(0.74, 0, -0.005, 0.12, 0.1), (0.82, 0, -0.008, 0.155, 0.115), (0.92, 0, -0.008, 0.16, 0.118), (1.0, 0, -0.004, 0.14, 0.1)])
        for s in SIDES:
            h, k, a, way = leg(s)
            t = (P - h) @ way
            r = rod(P, h, k, 0.092, 0.069)
            r = join(r, rod(P, k, k + way * 0.17, 0.069, 0.071), 0.03)
            r -= 0.005 * np.sin(t * 85 + 2 * np.sin(np.arctan2(P[:, 0] - h[0], P[:, 2]))) * (hill(t, THIGH, 0.07) + hill(t, THIGH + 0.13, 0.05)) + 0.003 * noise(P, 0.09, 4)
            d = join(d, np.maximum(r, t - THIGH - 0.16), 0.025)
        return d

    return sculpt("Trousers", field, (-0.24, 0.3, -0.15), (0.24, 1.01, 0.14), 0.0065 * DRAFT, "Cloth", c["under"], 0.32, 4500, 2)


def boot(c, s):
    h, k, a, way = leg(s)
    # The foot stands flat, right under the ankle.
    def upper(P):
        q = P - a
        d = rod(q, (0, -0.036, -0.028), (0, -0.046, 0.1), 0.0435, 0.041)
        d = join(d, rod(q, (0, -0.044, 0.09), (0, -0.05, 0.165), 0.042, 0.03), 0.02)
        d = join(d, rod(q, (0, 0.0, -0.012), -way * 0.12, 0.047, 0.049), 0.045)
        d = join(d, rod(q, -way * 0.1, -way * 0.3, 0.049, 0.064), 0.03)
        t = -(q @ way)
        d -= 0.0035 * np.sin(t * 150 + 2 * np.sin(np.arctan2(q[:, 0], q[:, 2]) * 2)) * hill(t, 0.055, 0.035)
        d -= 0.0055 * ease(0.283, 0.287, t) + 0.004 * sum(ease(m - 0.012, m - 0.0095, t) * ease(m + 0.012, m + 0.0095, t) for m in (0.1, 0.165, 0.23))
        d -= 0.004 * ease(-0.004, 0.0, q[:, 1] + 0.055)  * 0
        d = np.maximum(d, -0.066 - q[:, 1])
        return cut(np.maximum(d, t - 0.315), rod(q, -way * 0.27, -way * 0.4, 0.056, 0.058), 0.003)

    def color(P):
        t = -((P - a) @ way)
        strap = (np.abs(t[:, None] - V(0.1, 0.165, 0.23)) < 0.012).any(1) | (t > 0.284)
        col = np.tile(V(*c["hide"]), (len(P), 1))
        col[strap] = V(*c["hide"]) * 1.7
        return col

    lo, hi = a + V(-0.09, -0.09, -0.1), a + V(0.09, 0.34, 0.23)
    top = sculpt("Boot " + s, upper, lo, hi, 0.0045 * DRAFT, "Leather", color, 0.55, 3200, 2)

    def sole(P):
        q = P - a
        flat = q * V(1, 0, 1)
        d = join(rod(flat, (0, 0, -0.03), (0, 0, 0.09), 0.045, 0.045), rod(flat, (0, 0, 0.09), (0, 0, 0.168), 0.045, 0.034), 0.02)
        return np.maximum(d, np.abs(q[:, 1] + 0.071) - 0.009)

    base = sculpt("Sole " + s, sole, lo, a + V(0.09, -0.05, 0.23), 0.0045 * DRAFT, "Leather", V(*c["hide"]) * 0.5, 0.3, 700, 1)
    for o in (top, base):
        p = points_of(o)
        t = -((p - a) @ way)
        shin = ease(0.0, 0.07, t)
        weigh(o, {"Foot_" + s: 1 - shin, "Shin_" + s: shin})
    return [top, base]


def bracer(c, s):
    a, e, w, way = arm(s)
    ax = frame(way)
    rows = [(0.02, 0.047), (0.06, 0.05), (0.075, 0.05), (0.078, 0.053), (0.09, 0.053), (0.093, 0.049), (0.16, 0.044), (0.163, 0.047), (0.175, 0.0465), (0.178, 0.0425), (0.232, 0.0375), (0.235, 0.041), (0.25, 0.0405), (0.253, 0.036), (0.275, 0.0335)]
    n, pts = 28, []
    for t, r in rows:
        for i in range(n):
            g = 2 * math.pi * i / n
            pts.append(e + way * t + ax @ V(r * math.cos(g), 0, r * 1.12 * math.sin(g)))
    faces = [(r * n + i, r * n + (i + 1) % n, (r + 1) * n + (i + 1) % n, (r + 1) * n + i) for r in range(len(rows) - 1) for i in range(n)]
    o = make("Bracer " + s, np.array(pts), faces, "Leather", c["hide"], 0.55)
    face_out(o)
    crease(o, 50)
    weigh(o, {"Forearm_" + s: 1.0})
    return o


def oval(y, grow):
    """Points round the body at a height."""
    s = np.array(TRUNK)
    x0, z0, hw, hd = (np.interp(y, s[:, 0], s[:, i]) for i in range(1, 5))
    return lambda g: V(x0 + (hw + grow) * math.sin(g), y, z0 + (hd + grow) * math.cos(g))


def ribbon(name, low, high, grow, thick, skin, color, shine, sides=72):
    """A belt."""
    section = [(low, grow), (low, grow + thick * 0.7), (low + 0.004, grow + thick), (high - 0.004, grow + thick), (high, grow + thick * 0.7), (high, grow)]
    pts = [oval(y, g)(2 * math.pi * i / sides) for y, g in section for i in range(sides)]
    n = len(section)
    faces = [(r * sides + i, r * sides + (i + 1) % sides, ((r + 1) % n) * sides + (i + 1) % sides, ((r + 1) % n) * sides + i) for r in range(n) for i in range(sides)]
    o = make(name, np.array(pts), faces, skin, color, shine)
    face_out(o)
    crease(o)
    return o


def belt(c, dark):
    grow = 0.027
    out = [ribbon("Sash", 0.955, 1.052, grow - 0.004, 0.006, "Cloth", c["sash"], 0.36), ribbon("Belt", 0.978, 1.026, grow, 0.0085, "Leather", c["hide"], 0.58)]
    at = oval(1.002, grow + 0.009)
    def spot(deg, off=0.0):
        g = math.radians(deg)
        p, q = at(g), at(g + 0.01)
        t = (q - p) / np.linalg.norm(q - p)
        n = np.cross(V(0, 1, 0), t)
        n = -n if n @ (p - V(0, p[1], 0)) < 0 else n
        return p + n * off, np.stack([np.cross(V(0, 1, 0), n), V(0, 1, 0), n], 1)
    metal = c["metal"]
    p, t = spot(0, 0.004)
    if dark:
        out.append(block("Buckle", p, (0.036, 0.026, 0.006), "Metal", metal, 0.7, 0.007, t, 3))
        out.append(block("Buckle face", p + V(0, 0, 0.006), (0.024, 0.015, 0.004), "Metal", V(*metal) * 0.45, 0.6, 0.004, t))
        out.append(block("Buckle light", p + V(0, 0, 0.0105), (0.013, 0.0035, 0.001), "Metal", c["trim"], 0.8, 0.0008, t))
        for deg in (32, 48, -32, -48):
            q, t = spot(deg, 0.004)
            out.append(block("Case", q, (0.017, 0.022, 0.009), "Leather", V(*c["hide"]) * 1.4, 0.6, 0.004, t))
    else:
        o = lathe("Buckle", [(0, 0), (0.03, 0), (0.0335, 0.003), (0.0335, 0.006), (0.030, 0.0085), (0.024, 0.0085), (0.0225, 0.006), (0.010, 0.006), (0.0085, 0.0095), (0, 0.0105)], "Metal", metal, 0.75, 28)
        move_points(o, points_of(o) @ euler(90).T + p + V(0, 0, -0.004))
        face_out(o)
        out.append(o)
        for deg, big in ((-40, 1.0), (-62, 0.8), (118, 1.1)):
            q, t = spot(deg, 0.014)
            h = V(0.026, 0.034, 0.015) * big
            out.append(block("Pouch", q + V(0, -0.018, 0), h, "Leather", V(*c["hide"]) * 1.25, 0.5, 0.009, t, 3))
            out.append(block("Flap", q + V(0, 0.0, 0) + t[:, 2] * 0.003, h * V(1.06, 0.5, 1.02), "Leather", V(*c["hide"]) * 1.6, 0.5, 0.007, t, 3))
            out.append(block("Stud", q + V(0, -0.008, 0) + t[:, 2] * (h[2] + 0.005), (0.004, 0.004, 0.003), "Metal", metal, 0.75, 0.002, t))
    for o in out:
        y = points_of(o)[:, 1]
        weigh(o, {"Hips": 0.75, "Spine": 0.25})
    return out


# ---------------------------------------------------------------- cloth that hangs

def skirt(c, dark):
    """Open at the front, gathered at the belt."""
    hem = c.get("hem", 0.2 if dark else 0.4)
    rows, cols = int(44 / DRAFT), int(150 / DRAFT)
    grid = np.empty((rows, cols, 3))
    open_ = 9.0 if dark else 13.0
    for r in range(rows):
        t = r / (rows - 1)
        y = 1.0 + (hem - 1.0) * t
        for i in range(cols):
            g = math.radians(open_ + (360 - 2 * open_) * i / (cols - 1))
            pleat = 0.012 * math.sin(g * 21 + 1.5 * math.sin(3 * g)) * (0.35 + t)
            top = oval(1.0, 0.022 + pleat)(g)
            wide = 0.24 * t ** 0.75
            grid[r, i] = V(top[0] * (1 + 0.55 * wide / 0.15), y, top[2] * (1 + 0.9 * wide / 0.12)) if t else top
    pin = np.zeros((rows, cols))
    pin[:2] = 1.0
    pin[2:5] = 0.35

    def color(P):
        edge = ease(hem + 0.045, hem + 0.04, P[:, 1])
        base = V(*c["skirt"]) * (1 + 0.06 * noise(P, 0.07, 2))[:, None]
        return base * (1 - edge[:, None]) + V(*c["trim"]) * edge[:, None]

    on = form([(1.02, 0, 0.16, 0.118), (0.94, -0.006, 0.182, 0.138), (0.82, -0.008, 0.196, 0.152), (0.6, -0.012, 0.214, 0.18), (0.4, -0.018, 0.236, 0.212), (0.1, -0.025, 0.262, 0.25)])
    return drape("Skirt", grid, False, pin, int(64 / DRAFT ** 0.5), 0.006, "Cloth", color, 0.34, bodies=[on])


def panel(c, dark, back=False):
    """The long strip hanging from the middle of the belt."""
    rows, cols, half, low = int(36 / DRAFT), int(14 / DRAFT), 0.075 if dark else 0.085, 0.36 if dark else 0.5
    grid = np.empty((rows, cols, 3))
    for r in range(rows):
        t = r / (rows - 1)
        for i in range(cols):
            u = i / (cols - 1) * 2 - 1
            z = 0.158 + 0.02 * t - 0.022 * u * u + 0.007 * math.sin(u * 3 + t * 5) * t
            if back:
                z = -0.172 - 0.05 * t + 0.022 * u * u + 0.007 * math.sin(u * 3 + t * 5) * t
            grid[r, i] = (u * half * (1 - 0.05 * math.sin(t * 9)), 1.0 + (low - 1.0) * t - 0.03 * (1 - abs(u)) * t, z)
    faces = [(r * cols + i, r * cols + i + 1, (r + 1) * cols + i + 1, (r + 1) * cols + i) for r in range(rows - 1) for i in range(cols - 1)]
    p = grid.reshape(-1, 3)
    u = np.tile(np.linspace(-1, 1, cols), rows)
    t = np.repeat(np.linspace(0, 1, rows), cols)
    edge = (np.abs(u) > 0.8) | (t > 0.93)
    col = np.where(edge[:, None], V(*(c["trim"] if not dark else c["robe"])), V(*c["panel"]))
    o = make("Panel", p, faces, "Cloth", col, 0.36)
    face_out(o)
    apply(o, "SUBSURF", levels=1)
    o.data.polygons.foreach_set("use_smooth", [True] * len(o.data.polygons))
    return o


def cape(c):
    rows, cols = int(60 / DRAFT), int(84 / DRAFT)
    grid = np.empty((rows, cols, 3))
    for r in range(rows):
        t = r / (rows - 1)
        for i in range(cols):
            u = i / (cols - 1) * 2 - 1
            g = math.radians(180 + u * 78)
            x, z = math.sin(g), math.cos(g)
            pleat = 0.016 * math.sin(u * 34 + 2 * math.sin(u * 5))
            wide, deep = 0.232 + 0.16 * t, 0.158 + 0.24 * t
            grid[r, i] = (-x * (wide + pleat * 0.5), 1.47 - 0.05 * abs(u) ** 2 - (1.27 - 0.03 * abs(u)) * t, z * (deep + pleat) - 0.012)
    pin = np.zeros((rows, cols))
    pin[:2] = 1.0

    def color(P):
        edge = ease(0.265, 0.26, P[:, 1])[:, None]
        return V(*c["cape"]) * (1 + 0.06 * noise(P, 0.08, 2))[:, None] * (1 - edge) + V(*c["trim"]) * edge

    on = form([(1.53, -0.01, 0.10, 0.09), (1.47, -0.012, 0.19, 0.118), (1.4, -0.012, 0.222, 0.142), (1.2, -0.012, 0.226, 0.156), (0.95, -0.014, 0.236, 0.182), (0.6, -0.02, 0.268, 0.238), (0.1, -0.03, 0.315, 0.32)])
    return drape("Cape", grid, False, pin, int(70 / DRAFT ** 0.5), 0.006, "Cloth", color, 0.34, bodies=[on])


# ---------------------------------------------------------------- heads. Heights are where they stand: the neck is at 1.5

def hood(c):
    def outer(P):
        d = ball(P, (0, 1.672, -0.012), (0.128, 0.15, 0.148))
        d = join(d, ball(P, (0, 1.72, -0.085), (0.082, 0.09, 0.095)), 0.06)
        d = join(d, column(P, [(1.36, 0, -0.012, 0.285, 0.185), (1.42, 0, -0.015, 0.268, 0.17), (1.465, 0, -0.018, 0.225, 0.152), (1.505, 0, -0.016, 0.165, 0.132), (1.55, 0, -0.01, 0.128, 0.122), (1.62, 0, -0.01, 0.118, 0.125)]), 0.05)
        # A ridge over the brow, and folds where it bunches round the neck.
        d -= 0.012 * hill(P[:, 2], 0.095, 0.03) * ease(1.6, 1.72, P[:, 1])
        turn = np.arctan2(P[:, 0], P[:, 2])
        d -= 0.006 * np.sin(P[:, 1] * 120 + 2.2 * np.cos(turn) + 1.2 * np.sin(turn * 3)) * hill(P[:, 1], 1.525, 0.04)
        d -= 0.0075 * np.sin(turn * 13 + 1.7 * np.sin(turn * 3)) * ease(1.5, 1.4, P[:, 1]) + 0.003 * noise(P, 0.09, 8)
        return d

    def keep(P):
        # An arch for the face, pointed at the top, and a hem that dips front and back.
        x, y, z = P[:, 0], P[:, 1], P[:, 2]
        arch = np.sqrt((x / (0.09 - 0.03 * ease(1.68, 1.8, y))) ** 2 + ((y - 1.665) / np.where(y > 1.665, 0.128, 0.118)) ** 2) - 1
        return np.minimum(np.maximum(arch * 0.085, -z), y - 1.405 - 0.012 * np.cos(np.arctan2(x, z) * 2))

    def color(P):
        col = np.tile(V(*c["robe"]) * 1.1, (len(P), 1))
        col[keep(P) < 0.014] = c["trim"]
        return col

    o = sheet("Hood", outer, keep, (-0.32, 1.33, -0.24), (0.32, 1.88, 0.21), 0.0056 * DRAFT, "Cloth", color, 0.34, 18000, 2)
    y = points_of(o)[:, 1]
    up = ease(1.47, 1.6, y)
    weigh(o, {"Chest": 1 - up, "Head": up})
    return o


def mask(c):
    """A plain steel face with two slits."""
    def skull(P):
        d = ball(P, (0, 1.69, -0.005), (0.082, 0.105, 0.1))
        return join(d, ball(P, (0, 1.622, 0.028), (0.056, 0.066, 0.066)), 0.045)

    def slit(P, grow=0.0):
        out = np.full(len(P), 9.0)
        for k in (-1, 1):
            a, b = V(k * 0.013, 1.667, 0.1), V(k * 0.062, 1.681, 0.07)
            q = P * V(1, 1, 0.35)
            out = np.minimum(out, rod(q, a * V(1, 1, 0.35), b * V(1, 1, 0.35), 0.0055 + grow, 0.0035 + grow))
        return out

    def plate(P):
        x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
        d = skull(P)
        d -= 0.011 * hill(x, 0.0, 0.012) * ease(1.62, 1.66, y) * ease(1.78, 1.7, y) * (z > 0)           # ridge down the middle
        d -= 0.012 * hill(y - x * 0.32, 1.688, 0.0085) * ease(0.078, 0.05, x) * (z > 0)                 # brow
        d -= 0.009 * hill(y + (x - 0.045) * 0.9, 1.64, 0.013) * hill(x, 0.05, 0.02) * (z > 0)           # cheeks
        d += 0.008 * hill(y, 1.603, 0.02) * hill(x, 0.045, 0.014) * (z > 0)                             # hollow beside the mouth
        d -= 0.006 * hill(y, 1.575, 0.014) * hill(x, 0, 0.03) * (z > 0)                                 # chin
        for k in range(-2, 3):                                                                          # breathing slots
            d += 0.007 * hill(P[:, 0], k * 0.0095, 0.0022) * ease(1.592, 1.597, y) * ease(1.628 - abs(k) * 0.004, 1.623 - abs(k) * 0.004, y) * (z > 0.03)
        d += 0.0035 * hill(x, 0.06 + 0.1 * (y - 1.62), 0.002) * ease(1.7, 1.66, y) * (z > 0)            # seam
        d = cut(d, np.maximum(slit(P), 0.045 - z), 0.0025)
        return np.maximum(d, 1.55 - y)

    o = sculpt("Mask", plate, (-0.1, 1.54, -0.12), (0.1, 1.81, 0.13), 0.0026 * DRAFT, "Metal", c["mask"], 0.66, 9000, 1)
    glow = sculpt("Mask glow", lambda P: np.maximum(np.maximum(slit(P, 0.001), skull(P) + 0.007), 0.04 - P[:, 2]), (-0.08, 1.65, 0.03), (0.08, 1.7, 0.11), 0.002, "Lamp", c["eyes"], 0.5, 400, 1)
    neck = sculpt("Throat", lambda P: column(P, [(1.46, 0, -0.01, 0.066, 0.068), (1.55, 0, -0.004, 0.056, 0.06), (1.63, 0, 0.0, 0.055, 0.058)]), (-0.08, 1.45, -0.09), (0.08, 1.64, 0.08), 0.006, "Leather", c["hide"], 0.4, 600, 1)
    return [o, glow, neck]


def face(c):
    """A bearded face with the hair tied back."""
    def head(P):
        x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
        d = ball(P, (0, 1.705, -0.012), (0.075, 0.098, 0.097))
        d = join(d, ball(P, (0, 1.64, 0.03), (0.055, 0.062, 0.058)), 0.04)                              # jaw
        d = join(d, ball(P, (0, 1.583, 0.066), (0.021, 0.017, 0.02)), 0.022)                            # chin
        d = join(d, rod(P, (0, 1.5, -0.022), (0, 1.62, -0.012), 0.056, 0.053), 0.03)                    # neck
        Q = np.stack([x, y, z], 1)
        d = join(d, ball(Q, (0.043, 1.652, 0.052), (0.021, 0.017, 0.02)), 0.022)                        # cheekbones
        d = join(d, rod(Q, (0.006, 1.706, 0.083), (0.05, 1.708, 0.064), 0.0085, 0.007), 0.014)          # brows
        d = cut(d, ball(Q, (0.031, 1.686, 0.095), (0.018, 0.0115, 0.019)), 0.014)                       # eye sockets
        d = join(d, rod(P, (0, 1.703, 0.087), (0, 1.661, 0.112), 0.0065, 0.0095), 0.012)                # nose
        d = join(d, ball(P, (0, 1.654, 0.108), (0.0105, 0.0085, 0.0105)), 0.007)
        d = join(d, ball(Q, (0.0105, 1.652, 0.099), (0.0075, 0.0068, 0.0095)), 0.006)                   # nostrils
        d = join(d, ball(P, (0, 1.625, 0.09), (0.022, 0.0065, 0.0105)), 0.008)                          # lips
        d = join(d, ball(P, (0, 1.6155, 0.088), (0.0185, 0.0065, 0.010)), 0.007)
        d = cut(d, rod(Q, (0, 1.6203, 0.102), (0.023, 1.619, 0.09), 0.0016), 0.003)
        d = join(d, ball(Q, (0.031, 1.685, 0.0735), 0.0138), 0.004)                                     # lids
        d = cut(d, rod(Q, (0.0215, 1.6835, 0.0885), (0.0405, 1.6855, 0.0835), 0.0042, 0.0034), 0.002)
        ear = ball((Q - V(0.078, 1.675, -0.012)) @ euler(0, 24, -6), (0, 0, 0), (0.0085, 0.03, 0.0185))
        ear = cut(ear, ball((Q - V(0.086, 1.678, -0.006)) @ euler(0, 24, -6), (0, 0, 0), (0.006, 0.019, 0.0105)), 0.004)
        return join(d, ear, 0.007)

    def skin(P):
        x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
        col = np.tile(V(*c["skin"]), (len(P), 1))
        red = 0.5 * hill(length((P - V(0, 1.655, 0.112))), 0, 0.022) + 0.4 * hill(x, 0.045, 0.02) * hill(y, 1.65, 0.018) * (z > 0)
        col *= 1 - np.outer(red, V(0.05, 0.22, 0.24))
        lips = ease(0.026, 0.020, x) * ease(0.0125, 0.0085, np.abs(y - 1.6205)) * (z > 0.075)
        col = col * (1 - 0.6 * lips[:, None]) + V(0.55, 0.27, 0.22) * 0.6 * lips[:, None]
        col *= 1 - 0.35 * (hill(length((np.stack([x, y], 1) - V(0.031, 1.688))), 0, 0.016) * (z > 0.04))[:, None]
        return col

    o = sculpt("Face", head, (-0.1, 1.49, -0.12), (0.1, 1.82, 0.135), 0.0024 * DRAFT, "Plain", skin, 0.4, 11000, 1)
    out = [o]
    # Eyes, half shut against the light.
    for k in (-1, 1):
        at = V(k * 0.031, 1.685, 0.0732)
        e = lathe("Eye", [(0, -0.0115), (0.0055, -0.0101), (0.0095, -0.0065), (0.0115, 0), (0.0095, 0.0065), (0.0058, 0.0099), (0.0026, 0.0112), (0, 0.0115)], "Plain", (0.85, 0.83, 0.8), 0.75, 16)
        r = length(points_of(e)[:, [0, 2]])
        y = points_of(e)[:, 1]
        paint(e, np.where(((y > 0.005) & (r < 0.0031))[:, None], V(0.01, 0.01, 0.01), np.where(((y > 0.005) & (r < 0.0062))[:, None], V(0.16, 0.24, 0.3), V(0.85, 0.83, 0.8))), 0.8)
        move_points(e, points_of(e) @ euler(86).T + at)
        face_out(e)
        out.append(e)
    hair = c["hair"]

    def strands(P):
        return 0.0016 * np.sin(np.arctan2(P[:, 0], P[:, 1] - 1.7) * 46 + 5 * P[:, 2] * 40) + 0.0014 * noise(P * V(1, 1, 0.3), 0.012, 6)

    def locks(P):
        x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
        d = ball(P, (0, 1.712, -0.02), (0.084, 0.104, 0.103))
        d = join(d, rod(P, (0, 1.66, -0.085), (0, 1.62, -0.07), 0.045, 0.035), 0.04)
        line = 1.752 - 0.03 * ease(0.03, 0.06, x) - 1.2 * np.maximum(0, 0.045 - z) * ease(0.05, 0.07, x) + 0.012 * hill(x, 0, 0.012)
        d = np.maximum(d, (line - y) * 0.7 * (z > -0.045) - 0.2 * (z <= -0.045))
        d = np.maximum(d, (1.6 - y))
        ear = ball(np.stack([x, y, z], 1), (0.082, 1.672, -0.008), (0.03, 0.036, 0.024))
        d = cut(d, ear, 0.008)
        d = join(d, ball(P, (0, 1.745, -0.128), (0.032, 0.03, 0.028)), 0.012)
        d = join(d, rod(P, (0, 1.742, -0.14), (0, 1.62, -0.152), 0.016, 0.007), 0.012)
        return d - strands(P)

    def beard(P):
        x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
        d = head(P) - 0.0075 - 0.009 * hill(y, 1.578, 0.02) * (z > 0.03) - 0.0022 * noise(P * V(1, 0.35, 1), 0.01, 2)
        top = 1.612 + 0.055 * ease(0.03, 0.07, x)
        lip = ease(0.031, 0.026, x) * ease(0.0135, 0.0105, np.abs(y - 1.6195))
        keep = np.minimum(np.maximum(y - top, 0.02 - z), np.maximum(np.abs(y - 1.6385) - 0.0065 + 0.10 * x, np.maximum(x - 0.032, 0.04 - z)))
        d = np.maximum(d, keep)
        d = np.maximum(d, lip * 0.01 - 0.002 * (1 - lip) - 0.001)
        d = np.maximum(d, 1.553 - y)
        return np.maximum(d, -0.012 - z + 0.0 * y)

    out.append(sculpt("Hair", locks, (-0.11, 1.58, -0.18), (0.11, 1.83, 0.1), 0.0028 * DRAFT, "Plain", hair, 0.46, 7000, 1))
    out.append(sculpt("Beard", beard, (-0.1, 1.54, -0.02), (0.1, 1.7, 0.13), 0.0024 * DRAFT, "Plain", V(*hair) * 0.95, 0.4, 4500, 1))
    brow = sculpt("Brows", lambda P: rod(np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1), (0.012, 1.7075, 0.0905), (0.047, 1.7135, 0.0735), 0.003, 0.0018) - 0.0008 * noise(P, 0.006, 3), (-0.06, 1.695, 0.06), (0.06, 1.725, 0.1), 0.0018, "Plain", hair, 0.4, 500, 0)
    tie = lathe("Tie", [(0.021, -0.006), (0.025, -0.003), (0.025, 0.003), (0.021, 0.006)], "Leather", c["hide"], 0.5, 20)
    move_points(tie, points_of(tie) @ euler(70).T + V(0, 1.742, -0.112))
    return out + [brow, tie]


def cowl(c):
    """A hood that is down: rolls of cloth round the neck and over the back."""
    def field(P):
        x, y, z = P[:, 0], P[:, 1], P[:, 2]
        turn = np.arctan2(x, z)
        back = 0.5 - 0.5 * np.cos(turn)
        # A lying ring, fatter and lower behind.
        wide, deep = 0.108 + 0.03 * back, 0.098 + 0.045 * back
        r = np.sqrt((x / wide) ** 2 + ((z + 0.012) / deep) ** 2)
        out = (r - 1) * wide
        mid = 1.505 - 0.022 * (1 - back) + 0.012 * back
        thick, tall = 0.017 + 0.026 * back, 0.025 + 0.026 * back
        q = np.sqrt((out / thick) ** 2 + ((y - mid) / tall) ** 2)
        d = (q - 1) * thick
        swirl = np.arctan2(y - mid, out)
        d -= 0.006 * np.sin(swirl * 3 + turn * 2.0 + 1.5 * np.sin(turn * 3)) + 0.003 * noise(P, 0.05, 11)
        # The hood itself, lying on the back.
        sack = ball((P - V(0, 1.43, -0.15)) @ euler(-14), (0, 0, 0), (0.105, 0.105, 0.036))
        sack -= 0.007 * np.sin(y * 55 + 14 * np.abs(x)) + 0.003 * noise(P, 0.07, 12)
        return join(d, sack, 0.03)

    o = sculpt("Cowl", field, (-0.2, 1.3, -0.24), (0.2, 1.6, 0.15), 0.0052 * DRAFT, "Cloth", c["cowl"], 0.34, 5000, 2)
    weigh(o, {"Chest": 1.0})
    return o


# ---------------------------------------------------------------- hands, in the place of the right one: hanging down, thumb ahead

FINGERS = [(0.0285, 1.0), (0.0095, 1.08), (-0.0095, 1.0), (-0.0275, 0.8)]  # place across the palm, length


def hand(c, s, closed, dark):
    k = SIDES[s]
    grip = V(*PALM)

    def field(P):
        P = P * V(k, 1, 1)
        d = rod(P, (0, -0.014, 0.004), (0, -0.06, 0.004), 0.03, 0.036, 0.44, (1, 0, 0))
        d = join(d, rod(P, (0, 0.035, 0), (0, -0.004, 0), 0.0275, 0.0265, 0.82, (1, 0, 0)), 0.02)
        d = join(d, ball(P, (-0.009, -0.034, 0.024), (0.013, 0.024, 0.014)), 0.014)
        for i, (z, long) in enumerate(FINGERS):
            r = 0.0098 * (0.86 if i == 3 else 1)
            p = V(0.001, -0.086 + (0.006 if i == 3 else 0.0), z)
            if closed:  # round a bar through the palm
                turn, reach = [28, 100, 172], [0.032, 0.026, 0.02]
            else:
                turn, reach = [6 + i * 4, 16 + i * 6, 26 + i * 7], [0.038, 0.026, 0.022]
            for t, l in zip(turn, reach):
                a = math.radians(t)
                q = p + V(-math.sin(a), -math.cos(a), (0.0 if closed else (z * 1.6) * 0.12)) * l * long
                d = join(d, rod(P, p, q, r, r * 0.92), 0.0045)
                p, r = q, r * 0.94
        if closed:
            path = [V(-0.004, -0.022, 0.028), V(-0.022, -0.046, 0.043), V(-0.05, -0.062, 0.046), V(-0.068, -0.083, 0.04)]
        else:
            path = [V(-0.004, -0.02, 0.026), V(-0.012, -0.045, 0.05), V(-0.016, -0.076, 0.066), V(-0.02, -0.102, 0.072)]
        for i, r in enumerate((0.0135, 0.0118, 0.0108)):
            d = join(d, rod(P, path[i], path[i + 1], r, r * 0.92), 0.006)
        if dark:
            d -= 0.0016 + 0.0012 * np.sin(P[:, 1] * 300) * hill(P[:, 1], -0.004, 0.018)
        else:
            d -= 0.0022 * ease(-0.036, -0.032, P[:, 1])  # half a glove
        if closed:
            d = cut(d, rod(P, grip - V(0, 0, 0.2), grip + V(0, 0, 0.2), 0.0172), 0.003)
        return d

    def color(P):
        y = P[:, 1]
        if dark:
            col = np.tile(V(*c["hide"]) * 1.15, (len(P), 1))
            col[y > 0.012] = V(*c["hide"]) * 1.9
            return col
        return np.where((y > -0.034)[:, None], V(*c["hide"]), V(*c["skin"]))

    lo, hi = sorted((k * -0.095, k * 0.04))
    return sculpt(("Grip" if closed else "Open") + "_" + s, field, (lo, -0.2, -0.06), (hi, 0.05, 0.095), 0.0026 * DRAFT, "Leather" if dark else "Plain", color, 0.5 if dark else 0.42, 3600, 1)


# ---------------------------------------------------------------- hilts, along +y round their middle. The blade starts at 0.15

def hilt(dark):
    steel, black, brass = (0.62, 0.64, 0.68), (0.06, 0.06, 0.07), (0.72, 0.55, 0.3)
    parts = []
    if dark:
        body = (0.16, 0.16, 0.18)
        parts.append(lathe("Body", [(0, -0.146), (0.012, -0.146), (0.0185, -0.141), (0.0195, -0.134), (0.0195, -0.121), (0.0165, -0.117), (0.0155, -0.112), (0.0155, 0.083), (0.0195, 0.089), (0.0205, 0.094), (0.0205, 0.112), (0.0165, 0.119), (0.0165, 0.136), (0.0205, 0.143), (0.0215, 0.15), (0.0195, 0.154), (0.0125, 0.154), (0.0115, 0.138), (0, 0.138)], "Metal", body, 0.68, 40))
        for i in range(6):  # ribs to hold on to
            g = 2 * math.pi * i / 6
            t = euler(0, math.degrees(g))
            parts.append(block("Rib", t @ V(0, -0.015, 0.0168), (0.0036, 0.086, 0.0028), "Leather", black, 0.4, 0.0015, t))
        for i in range(3):  # claws round the blade
            g = 2 * math.pi * i / 3
            t = euler(0, math.degrees(g)) @ euler(-9)
            parts.append(block("Claw", euler(0, math.degrees(g)) @ V(0, 0.158, 0.0235), (0.0042, 0.03, 0.0026), "Metal", steel, 0.75, 0.0016, t))
        parts.append(block("Box", (0, 0.1, 0.0205), (0.0085, 0.014, 0.005), "Metal", steel, 0.7, 0.0018))
        light = (1.0, 0.14, 0.08)
        parts.append(lathe("Ring", [(0.0205, 0.114), (0.0222, 0.1145), (0.0222, 0.1165), (0.0205, 0.117)], "Metal", (0.6, 0.12, 0.1), 0.75, 40))
    else:
        parts.append(lathe("Body", [(0, -0.148), (0.008, -0.148), (0.013, -0.144), (0.0185, -0.14), (0.0205, -0.132), (0.0185, -0.124), (0.0145, -0.119), (0.0145, -0.1), (0.016, -0.096), (0.016, 0.05), (0.0145, 0.054), (0.0145, 0.066), (0.019, 0.072), (0.019, 0.108), (0.0135, 0.118), (0.0125, 0.128), (0.0145, 0.136), (0.0215, 0.143), (0.0225, 0.15), (0.0205, 0.1535), (0.0125, 0.1535), (0.0115, 0.138), (0, 0.138)], "Metal", steel, 0.72, 40))
        for i in range(9):  # wound with leather
            y = -0.092 + i * 0.0158
            parts.append(lathe("Wrap", [(0.0155, y), (0.0184, y + 0.002), (0.0188, y + 0.0072), (0.0184, y + 0.0125), (0.0155, y + 0.0145)], "Leather", (0.19, 0.12, 0.075), 0.45, 32))
        for y in (0.076, 0.1):
            parts.append(lathe("Band", [(0.019, y), (0.0208, y + 0.001), (0.0208, y + 0.0045), (0.019, y + 0.0055)], "Metal", brass, 0.78, 40))
        parts.append(block("Plate", (0, 0.09, 0.0188), (0.0055, 0.0075, 0.0025), "Metal", brass, 0.75, 0.0014))
        light = (0.2, 0.5, 1.0)
    b = lathe("Button", [(0, 0), (0.0034, 0), (0.0034, 0.0014), (0, 0.0022)], "Lamp", light, 0.5, 16)
    move_points(b, points_of(b) @ euler(90).T + (V(0, 0.104, 0.0254) if dark else V(0, 0.09, 0.0212)))
    face_out(b)
    return merge("Hilt", parts + [b])


# ---------------------------------------------------------------- putting it together

LOOKS = {
    "Dark": dict(robe=(0.27, 0.26, 0.29), under=(0.19, 0.185, 0.2), trim=(0.52, 0.09, 0.075), hide=(0.17, 0.155, 0.15), sash=(0.42, 0.08, 0.07), skirt=(0.25, 0.24, 0.27), panel=(0.45, 0.08, 0.07),
                 cape=(0.225, 0.215, 0.245), metal=(0.55, 0.55, 0.6), mask=(0.5, 0.5, 0.55), eyes=(1.0, 0.16, 0.07)),
    "Light": dict(robe=(0.74, 0.69, 0.59), under=(0.52, 0.45, 0.36), trim=(0.40, 0.30, 0.21), hide=(0.27, 0.18, 0.115), sash=(0.20, 0.33, 0.50), skirt=(0.68, 0.62, 0.52), panel=(0.76, 0.71, 0.61), strip=(0.44, 0.35, 0.26),
                  cowl=(0.42, 0.33, 0.24), metal=(0.74, 0.58, 0.34), skin=(0.80, 0.58, 0.45), hair=(0.17, 0.10, 0.06)),
}
SKIRT_CHAINS, SKIRT_BONES = 8, 3
CAPE_CHAINS, CAPE_BONES = 5, 4
DRAFT = 1.0


def chain_weights(p, heads, across, top):
    """
    heads: (chains, bones + 1, 3) where the joints are. across: how far along the chains each point is (0 .. chains - 1).
    Between four bones at a time: two chains, two links.
    """
    chains, links = heads.shape[0], heads.shape[1] - 1
    out = {}
    across = np.clip(across, 0, chains - 1)
    y = p[:, 1]
    level = heads[:, :, 1].mean(0)
    down = np.interp(-y, -level, np.arange(links + 1))
    for c in range(chains):
        side = np.clip(1 - np.abs(across - c), 0, 1)
        for j in range(links):
            lo = 1.0 if j == 0 else ease(j - 0.4, j + 0.4, down)
            hi = 1.0 if j == links - 1 else 1 - ease(j + 0.6, j + 1.4, down)
            out[top % (c, j)] = side * lo * hi
    return out


def build(kind):
    dark = kind == "Dark"
    c = LOOKS[kind]
    joints = {"Hips": (None, (0, 0.94, 0), (0, 1.08, 0)), "Spine": ("Hips", (0, 1.08, 0), (0, 1.25, 0)), "Chest": ("Spine", (0, 1.25, 0), (0, 1.5, 0)), "Head": ("Chest", (0, NECK, 0), (0, 1.8, 0))}
    for s in SIDES:
        h, k, a, _ = leg(s)
        joints["Thigh_" + s] = ("Hips", h, k)
        joints["Shin_" + s] = ("Thigh_" + s, k, a)
        joints["Foot_" + s] = ("Shin_" + s, a, a + V(0, -0.04, 0.16))
        h, e, w, d = arm(s)
        joints["UpperArm_" + s] = ("Chest", h, e)
        joints["Forearm_" + s] = ("UpperArm_" + s, e, w)
        joints["Hand_" + s] = ("Forearm_" + s, w, w + d * 0.1)

    # Clothes, from the inside out.
    legs, top = trousers(c), tunic(c, dark)
    p = points_of(legs)
    w = {"Hips": np.ones(len(p))}
    for s, k in SIDES.items():
        h, knee, a, way = leg(s)
        t = (p - h) @ way
        mine = ease(-0.02, 0.02, p[:, 0] * k)
        on = ease(-0.06, 0.09, t) * mine
        low = ease(THIGH - 0.06, THIGH + 0.06, t)
        w["Thigh_" + s], w["Shin_" + s] = on * (1 - low), on * low
        w["Hips"] = w["Hips"] - on
    weigh(legs, w)
    p = points_of(top)
    arms, w = np.zeros(len(p)), {}
    trunk = column(p, TRUNK)
    for s in SIDES:
        h, e, wr, way = arm(s)
        t = (p - h) @ way
        near = rod(p, h, wr, 0.07, 0.09)
        on = ease(-0.045, 0.05, trunk - near) * ease(-0.05, 0.09, t)
        low = ease(UPPER - 0.05, UPPER + 0.05, t)
        w["UpperArm_" + s], w["Forearm_" + s] = on * (1 - low), on * low
        arms = arms + on
    y = p[:, 1]
    spine, chest = ease(1.0, 1.14, y), ease(1.14, 1.32, y)
    w["Hips"], w["Spine"], w["Chest"] = (1 - arms) * (1 - spine), (1 - arms) * spine * (1 - chest), (1 - arms) * chest
    weigh(top, w)

    robe = skirt(c, dark)
    p = points_of(robe)
    turn = around(p) % 360
    hem = p[:, 1].min()
    spots = [18 + (360 - 36) * i / (SKIRT_CHAINS - 1) for i in range(SKIRT_CHAINS)]
    levels = np.linspace(0.955, hem + 0.01, SKIRT_BONES + 1)
    heads = np.empty((SKIRT_CHAINS, SKIRT_BONES + 1, 3))
    for i, g in enumerate(spots):
        for j, y in enumerate(levels):
            near = (np.abs((turn - g + 180) % 360 - 180) < 14) & (np.abs(p[:, 1] - y) < 0.05)
            r = length(p[near][:, [0, 2]]).mean()
            heads[i, j] = (r * math.sin(math.radians(g)), y, r * math.cos(math.radians(g)))
        for j in range(SKIRT_BONES):
            joints["Skirt_%d_%d" % (i, j)] = ("Hips" if j == 0 else "Skirt_%d_%d" % (i, j - 1), heads[i, j], heads[i, j + 1])
    w = chain_weights(p, heads, (turn - spots[0]) / (spots[-1] - spots[0]) * (SKIRT_CHAINS - 1), "Skirt_%d_%d")
    fixed = ease(0.90, 0.985, p[:, 1])
    w = {n: v * (1 - fixed) for n, v in w.items()}
    w["Hips"] = fixed
    weigh(robe, w)
    pieces = [legs, top, robe]

    for name, back in (("Front", False),) if dark else (("Front", False), ("Back", True)):
        o = panel(c, dark, back)
        p = points_of(o)
        z = p[:, 2].mean()
        heads = np.array([[(0, y, p[np.abs(p[:, 1] - y) < 0.04][:, 2].mean()) for y in np.linspace(0.96, p[:, 1].min() + 0.02, 4)]])
        for j in range(3):
            joints["%s_0_%d" % (name, j)] = ("Hips" if j == 0 else "%s_0_%d" % (name, j - 1), heads[0, j], heads[0, j + 1])
        w = chain_weights(p, heads, np.zeros(len(p)), name + "_%d_%d")
        fixed = ease(0.93, 0.98, p[:, 1])
        w = {n: v * (1 - fixed) for n, v in w.items()}
        w["Hips"] = fixed
        weigh(o, w)
        pieces.append(o)

    if dark:
        o = cape(c)
        p = points_of(o)
        g = around(p) % 360 - 180  # 0 behind, to the left positive
        spots = np.linspace(-58, 58, CAPE_CHAINS)
        levels = np.linspace(1.42, p[:, 1].min() + 0.02, CAPE_BONES + 1)
        heads = np.empty((CAPE_CHAINS, CAPE_BONES + 1, 3))
        for i, a in enumerate(spots):
            for j, y in enumerate(levels):
                near = (np.abs(g - a) < 14) & (np.abs(p[:, 1] - y) < 0.05)
                heads[i, j] = p[near].mean(0) if near.any() else heads[i, j - 1]
                heads[i, j, 1] = y
            for j in range(CAPE_BONES):
                joints["Cape_%d_%d" % (i, j)] = ("Chest" if j == 0 else "Cape_%d_%d" % (i, j - 1), heads[i, j], heads[i, j + 1])
        w = chain_weights(p, heads, (g - spots[0]) / (spots[-1] - spots[0]) * (CAPE_CHAINS - 1), "Cape_%d_%d")
        fixed = ease(1.38, 1.45, p[:, 1])
        w = {n: v * (1 - fixed) for n, v in w.items()}
        w["Chest"] = fixed
        weigh(o, w)
        pieces += [o, hood(c)]
    else:
        pieces.append(cowl(c))

    pieces += belt(c, dark)
    for s in SIDES:
        pieces += boot(c, s) + [bracer(c, s)]
    head = merge("Face", mask(c) if dark else face(c))
    hands = []
    for s, closed in (("R", True), ("L", True), ("L", False)):
        o = hand(c, s, closed, dark)
        hands.append(o)
    grip = hilt(dark)

    shade(pieces + [head], 0.75, 0.25)
    body = merge("Body", pieces)
    for o in hands + [grip]:
        shade([o], 0.7, 0.05)

    # Loose parts turn about their joint. Hands go where they belong; the hilt waits beside the duelist.
    def seat(o, at, turn=np.eye(3), about=None):
        p = points_of(o)
        p = (p if about is None else p - V(*about))
        move_points(o, p)
        m = np.eye(4)
        # Unity-space rotation -> Blender-space.
        b = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]], float)
        m[:3, :3] = b @ turn @ b.T
        m[:3, 3] = to_blender(np.asarray(at, float))
        from mathutils import Matrix
        o.matrix_world = Matrix(m.tolist())

    seat(head, (0, NECK, 0), about=(0, NECK, 0))
    for o in hands:
        s = o.name[-1]
        _, _, w, way = arm(s)
        seat(o, w, frame(way))
    seat(grip, (0.62, 1.0, 0.25))
    for o in [body, head] + hands + [grip]:
        unwrap(o)

    rig = skeleton("Rig", joints)
    m = body.modifiers.new("Armature", "ARMATURE")
    m.object = rig
    body.parent = rig
    for o in [head] + hands + [grip]:
        o.parent = rig
    return rig, body, head, hands, grip
