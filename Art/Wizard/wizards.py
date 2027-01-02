"""The two wizards: an old one in crimson with a crooked hat and a beard to his belt, and one in blue with nothing but two
eyes under a pointed hood.

Bodies, hands, boots and belts come from the duelists of Saber Duel (Art/Blender/duelist.py), as they are bent by the same
kind of code: Assets/Scripts/Scenarios/WizardDuel/Caster.cs. What hangs has chains of bones called name_chain_link.
"""
import math
import numpy as np
import bpy
from mathutils import Matrix
from sculpt import *
import duelist
from duelist import SIDES, NECK, THIGH, UPPER, TRUNK, arm, leg, frame, around, chain_weights, unit

LOOKS = {
    "Ember": dict(robe=(0.52, 0.10, 0.085), under=(0.30, 0.17, 0.10), trim=(0.80, 0.56, 0.22), hide=(0.23, 0.14, 0.085), sash=(0.62, 0.40, 0.14), skirt=(0.47, 0.085, 0.075), panel=(0.60, 0.38, 0.15), strip=(0.80, 0.56, 0.22),
                  cape=(0.36, 0.09, 0.08), metal=(0.86, 0.63, 0.27), skin=(0.78, 0.56, 0.44), hair=(0.80, 0.78, 0.74), hat=(0.44, 0.075, 0.07), hem=0.11),
    "Frost": dict(robe=(0.115, 0.215, 0.50), under=(0.10, 0.12, 0.22), trim=(0.62, 0.72, 0.86), hide=(0.12, 0.13, 0.19), sash=(0.42, 0.52, 0.72), skirt=(0.10, 0.19, 0.46), panel=(0.50, 0.60, 0.80), strip=(0.62, 0.72, 0.86),
                  cape=(0.10, 0.155, 0.40), metal=(0.74, 0.79, 0.88), eyes=(0.30, 0.85, 1.0), hem=0.11),
}


def fine():
    return duelist.DRAFT


def border(o, *lines):
    """Cuts the mesh along where each function of the points is zero, and just beside it, so that a trim painted there has a
    clean edge instead of the teeth of the triangles. Paint afterwards."""
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(o.data)
    for line in lines:
        for extra in (0.0, 0.0028):
            bm.verts.ensure_lookup_table()
            f = line(to_unity(np.array([v.co[:] for v in bm.verts]))) - extra
            f = np.where(np.abs(f) < 2e-4, 2e-4, f)
            for i, v in enumerate(bm.verts):
                v.index = i
            fresh = set()
            for e in list(bm.edges):
                a, b = e.verts
                fa, fb = f[a.index], f[b.index]
                if fa * fb < 0:
                    fresh.add(bmesh.utils.edge_split(e, a, float(fa / (fa - fb)))[1])
            for face in list(bm.faces):
                new = [v for v in face.verts if v in fresh]
                if len(new) == 2 and len(face.verts) > 3:
                    try:
                        bmesh.utils.face_split(face, new[0], new[1])
                    except ValueError:
                        pass
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    bm.to_mesh(o.data)
    bm.free()


# ---------------------------------------------------------------- clothes

def bell(c, s):
    """A sleeve that opens like a bell and hangs down under the wrist."""
    a, e, w, way = arm(s)
    ax = frame(way)
    lo, hi = UPPER - 0.045, UPPER + 0.27

    def local(P):
        q = (P - a) @ ax
        return -q[:, 1], q[:, 0], q[:, 2]

    def field(P):
        t, x, z = local(P)
        open_ = ease(lo, hi, t) ** 1.25
        r = 0.073 + 0.03 * open_
        drop = 0.135 * open_                    # the lower side falls away
        zz = z + drop * 0.45
        rz = r + drop * np.where(zz < 0, 0.62, 0.2)
        turn = np.arctan2(x, zz)
        d = (np.sqrt((x / r) ** 2 + (zz / rz) ** 2) - 1) * r
        d -= 0.0085 * np.sin(turn * 5 + 0.7 + t * 5) * open_ + 0.003 * np.sin(t * 70 + 2 * np.sin(turn * 2)) * (1 - open_) + 0.0025 * noise(P, 0.1, 21)
        return np.maximum(np.maximum(d, t - hi - 0.1), lo - 0.04 - t)

    def keep(P):
        t, x, z = local(P)
        return np.minimum(t - lo, hi + 0.045 * ease(0.04, -0.16, z) - t)

    def color(P):
        t, x, z = local(P)
        edge = hi + 0.045 * ease(0.04, -0.16, z) - t
        col = np.tile(V(*c["robe"]) * 0.96, (len(P), 1))
        col[(edge < 0.0305) | ((edge > 0.0395) & (edge < 0.0465))] = c["trim"]
        return col * (1 + 0.05 * noise(P, 0.06, 1))[:, None]

    mid = e + way * 0.12
    o = sheet("Bell " + s, field, keep, mid - V(0.3, 0.32, 0.26), mid + V(0.3, 0.3, 0.2), 0.0062 * fine(), "Cloth", color, 0.34, 5200, 2)

    def edge(P):
        t, x, z = local(P)
        return hi + 0.045 * ease(0.04, -0.16, z) - t
    border(o, lambda P: edge(P) - 0.030, lambda P: 0.040 - edge(P), lambda P: edge(P) - 0.046)
    paint(o, color(points_of(o)), 0.34)
    p = points_of(o)
    t = (p - a) @ way
    low = ease(UPPER - 0.05, UPPER + 0.04, t)
    weigh(o, {"UpperArm_" + s: 1 - low, "Forearm_" + s: low})
    return o


def mantle(c, points):
    """A short cape over the shoulders, its edge cut into points."""
    def field(P):
        d = column(P, [(1.2, 0, -0.01, 0.33, 0.215), (1.3, 0, -0.012, 0.302, 0.198), (1.38, 0, -0.014, 0.272, 0.178), (1.44, 0, -0.016, 0.228, 0.152), (1.49, 0, -0.016, 0.16, 0.122), (1.53, 0, -0.01, 0.112, 0.1), (1.6, 0, -0.008, 0.1, 0.096)])
        turn = np.arctan2(P[:, 0], P[:, 2])
        d -= 0.006 * np.sin(turn * 15 + 1.5 * np.sin(turn * 3)) * ease(1.46, 1.3, P[:, 1]) + 0.003 * noise(P, 0.09, 31)
        return d

    def edge(P):
        turn = np.arctan2(P[:, 0], P[:, 2])
        saw = np.abs(((turn / (2 * math.pi) * points) % 1) * 2 - 1)
        return P[:, 1] - 1.305 - 0.045 * saw

    def color(P):
        far = edge(P)
        col = np.tile(V(*c["cape"]) * 1.25, (len(P), 1))
        col[(far < 0.0225) | (P[:, 1] > 1.5265)] = c["trim"]
        return col * (1 + 0.05 * noise(P, 0.06, 4))[:, None]

    o = sheet("Mantle", field, lambda P: np.minimum(edge(P), 1.548 - P[:, 1]), (-0.37, 1.22, -0.26), (0.37, 1.6, 0.22), 0.0062 * fine(), "Cloth", color, 0.34, 9000, 2)
    border(o, lambda P: edge(P) - 0.022, lambda P: 1.527 - P[:, 1])
    paint(o, color(points_of(o)), 0.34)
    p = points_of(o)
    w = {"Chest": np.ones(len(p))}
    for s, k in SIDES.items():
        out = ease(0.19, 0.30, p[:, 0] * k) * 0.45
        w["UpperArm_" + s] = out
        w["Chest"] = w["Chest"] - out
    weigh(o, w)
    return o


def crest(o, c, sun):
    """A sun or a snowflake on the back of the cape: it's what a player sees of themselves all game long."""
    import bmesh
    mid, reach = V(0, 0.93, 0), 0.135

    def field(P):
        x, y = P[:, 0] - mid[0], P[:, 1] - mid[1]
        r, a = np.hypot(x, y), np.arctan2(x, y)
        n = 8 if sun else 6
        a = (a + math.pi / n) % (2 * math.pi / n) - math.pi / n     # one ray, and the others the same
        if sun:
            long = (np.round((np.arctan2(x, y) + math.pi * 2) / (2 * math.pi / n)) % 2 == 0)
            tip = np.where(long, reach, reach * 0.74)
            ray = np.maximum(np.abs(a) * r - 0.021 * (tip - r) / (tip - 0.058), np.maximum(0.058 - r, r - tip))
            return np.minimum(ray, np.minimum(r - 0.030, np.abs(r - 0.044) - 0.0045))
        u, v = np.abs(np.sin(a) * r), np.cos(a) * r
        d = np.maximum(u - 0.0052, v - reach)
        for at, out in ((0.050, 0.030), (0.088, 0.034)):            # twigs, leaning outward
            t = np.clip((u * 0.7 + (v - at) * 0.714), 0, out)
            d = np.minimum(d, np.hypot(u - t * 0.7, v - at - t * 0.714) - 0.0046)
        return np.minimum(d, np.abs(r - 0.024) - 0.0042)

    bm = bmesh.new()
    bm.from_mesh(o.data)
    for _ in range(2):
        near = [e for e in bm.edges if e.calc_length() > 0.006 and all(np.hypot(*(to_unity(np.array([v.co[:]]))[0][:2] - mid[:2])) < reach + 0.02 for v in e.verts)]
        bmesh.ops.subdivide_edges(bm, edges=near, cuts=1, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
    bm.to_mesh(o.data)
    bm.free()
    border(o, field)
    P, col = points_of(o), colors_of(o)
    on = (field(P) < 0.0005) & (P[:, 2] < 0)
    fresh = linear(np.array([c["trim"]]))[0]
    layer = o.data.color_attributes["Col"]
    col[on, :3] = fresh
    layer.data.foreach_set("color", col.astype(np.float32).ravel())


def clasp(c, gem):
    parts = [lathe("Clasp", [(0, 0), (0.026, 0), (0.0295, 0.003), (0.0295, 0.007), (0.025, 0.0105), (0.019, 0.0095), (0.0175, 0.0065), (0, 0.0065)], "Metal", c["metal"], 0.75, 28),
             lathe("Gem", [(0.0165, 0.006), (0.0155, 0.0115), (0.0105, 0.0155), (0, 0.0175)], "Lamp", gem, 0.8, 20)]
    for o in parts:
        move_points(o, points_of(o) @ euler(78).T + V(0, 1.472, 0.124))
        face_out(o)
        weigh(o, {"Chest": 1.0})
    return parts


def vials(c):
    """Something in little bottles, on the belt."""
    out = []
    at = duelist.oval(0.985, 0.052)
    for deg, light in ((-26, (0.35, 1.0, 0.45)), (27, (0.75, 0.35, 1.0))):
        p = at(math.radians(deg))
        out.append(lathe("Vial", [(0, -0.036), (0.012, -0.035), (0.0155, -0.026), (0.0155, -0.006), (0.0145, 0.0)], "Lamp", V(*light) * 0.42, 0.8, 16, p))
        out.append(lathe("Vial neck", [(0.0155, -0.001), (0.0165, 0.004), (0.008, 0.012), (0.008, 0.022), (0.0095, 0.024), (0.0095, 0.031), (0, 0.032)], "Metal", c["metal"], 0.6, 16, p))
    for o in out:
        weigh(o, {"Hips": 1.0})
    return out


# ---------------------------------------------------------------- heads

HAT = [V(0, 1.765, -0.012), V(0.0, 1.93, -0.024), V(-0.014, 2.08, -0.062), V(-0.058, 2.195, -0.128), V(-0.135, 2.20, -0.235)]
HAT_WIDE = [0.123, 0.090, 0.056, 0.029, 0.006]


def hat(c):
    def bent(P):
        d = rod(P, HAT[0] - V(0, 0.02, 0), HAT[1], 0.126, HAT_WIDE[1])
        for i in range(1, 4):
            d = join(d, rod(P, HAT[i], HAT[i + 1], HAT_WIDE[i], HAT_WIDE[i + 1]), 0.02)
        return d

    def cone(P):
        d = bent(P)
        turn = np.arctan2(P[:, 0], P[:, 2] + 0.02)
        y = P[:, 1]
        d -= 0.0048 * np.sin(y * 52 + 2.2 * np.sin(turn + 0.6) + 1.4 * np.sin(turn * 2)) * ease(1.84, 1.95, y) * ease(2.17, 2.06, y) + 0.003 * noise(P, 0.08, 41)
        return np.maximum(d, 1.772 - y)

    def brim(P):
        x, z = P[:, 0], P[:, 2] + 0.012
        r, turn = np.sqrt(x * x + z * z), np.arctan2(x, z)
        out = ease(0.12, 0.30, r)
        y = 1.778 - 0.03 * out * np.cos(turn) - 0.018 * out + 0.05 * out * np.abs(np.sin(turn)) ** 2 + 0.012 * out * np.sin(turn * 3 + 0.5)
        return np.maximum(np.maximum(np.abs(P[:, 1] - y) - 0.0062, r - 0.285 - 0.01 * np.sin(turn * 2 + 1)), 0.09 - r)

    def field(P):
        return join(cone(P), brim(P), 0.022)

    def color(P):
        x, z = P[:, 0], P[:, 2] + 0.012
        r, y = np.sqrt(x * x + z * z), P[:, 1]
        col = np.tile(V(*c["hat"]), (len(P), 1))
        col[r > 0.2675] = c["trim"]
        return col * (1 + 0.09 * noise(P, 0.07, 1))[:, None]

    felt = sculpt("Hat", field, (-0.32, 1.66, -0.35), (0.32, 2.27, 0.32), 0.0062 * fine(), "Cloth", color, 0.3, 12000, 2)
    border(felt, lambda P: 0.268 - np.sqrt(P[:, 0] ** 2 + (P[:, 2] + 0.012) ** 2))
    paint(felt, color(points_of(felt)), 0.3)
    rows = [(1.79, 0.0025), (1.79, 0.007), (1.794, 0.009), (1.826, 0.009), (1.83, 0.007), (1.83, 0.0)]
    n, pts = 48, []
    for y, grow in rows:
        t = (y - HAT[0][1]) / (HAT[1][1] - HAT[0][1])
        r = 0.126 + (HAT_WIDE[1] - 0.126) * (t * 0.86 + 0.13) + 0.004 + grow
        pts += [(r * math.sin(2 * math.pi * i / n), y, r * math.cos(2 * math.pi * i / n) - 0.012 - 0.01 * t) for i in range(n)]
    band = make("Hat band", np.array(pts), [(r * n + i, r * n + (i + 1) % n, (r + 1) * n + (i + 1) % n, (r + 1) * n + i) for r in range(len(rows) - 1) for i in range(n)], "Leather", c["hide"], 0.5)
    face_out(band)
    buckle = block("Hat buckle", (0, 1.811, 0.124), (0.026, 0.023, 0.005), "Metal", c["metal"], 0.75, 0.004, euler(-12), 3)
    hole = block("Hat buckle hole", (0, 1.811, 0.1275), (0.016, 0.0135, 0.004), "Leather", V(*c["hide"]) * 0.7, 0.5, 0.002, euler(-12))
    for o in (band, buckle, hole):
        weigh(o, {"Head": 1.0})
    return [felt, band, buckle, hole]


def whiskers(c):
    """A beard down to the belt, a moustache, eyebrows that need cutting, and hair down the neck."""
    hair = V(*c["hair"])

    def comb(P, n):
        return 0.0022 * np.sin(P[:, 0] * n + 6 * noise(P * V(1, 0.4, 1), 0.12, 6)) + 0.0014 * noise(P * V(1, 0.2, 1), 0.012, 7)

    def beard(P):
        d = rod(P, (0, 1.60, 0.055), (0, 1.52, 0.10), 0.062, 0.058)
        d = join(d, rod(P, (0, 1.52, 0.10), (0.004, 1.38, 0.142), 0.056, 0.05, 0.62, (0, 0.25, 1)), 0.03)
        d = join(d, rod(P, (0.004, 1.38, 0.142), (-0.006, 1.24, 0.162), 0.05, 0.034, 0.55, (0, 0.15, 1)), 0.03)
        d = join(d, rod(P, (-0.006, 1.24, 0.162), (0.006, 1.10, 0.168), 0.034, 0.006, 0.6, (0, 0, 1)), 0.03)
        for k in (-1, 1):
            d = join(d, rod(P, (k * 0.062, 1.665, 0.022), (k * 0.045, 1.57, 0.06), 0.017, 0.03), 0.02)
        d = np.maximum(d, -(ball(P, (0, 1.70, 0.02), (0.07, 0.098, 0.095))))
        d = np.maximum(d, P[:, 1] - 1.672)
        return d - comb(P, 330)

    def lip(P):
        Q = np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1)
        d = rod(Q, (0.004, 1.643, 0.106), (0.034, 1.627, 0.099), 0.0095, 0.0125)
        d = join(d, rod(Q, (0.034, 1.627, 0.099), (0.06, 1.565, 0.104), 0.012, 0.0075), 0.01)
        d = join(d, rod(Q, (0.06, 1.565, 0.104), (0.066, 1.515, 0.118), 0.0075, 0.002), 0.008)
        return d - 0.0011 * np.sin((P[:, 1] + np.abs(P[:, 0]) * 0.5) * 900)

    def brows(P):
        Q = np.stack([np.abs(P[:, 0]), P[:, 1], P[:, 2]], 1)
        d = rod(Q, (0.012, 1.711, 0.098), (0.046, 1.722, 0.086), 0.0075, 0.006)
        return join(d, rod(Q, (0.046, 1.722, 0.086), (0.068, 1.709, 0.072), 0.006, 0.0015), 0.006) - 0.0011 * np.sin(Q[:, 0] * 800 + Q[:, 1] * 500)

    def mane(P):
        x, y, z = np.abs(P[:, 0]), P[:, 1], P[:, 2]
        d = column(P, [(1.36, 0, -0.115, 0.10, 0.032), (1.46, 0, -0.10, 0.118, 0.045), (1.56, 0, -0.055, 0.105, 0.075), (1.66, 0, -0.02, 0.093, 0.102), (1.8, 0, -0.012, 0.09, 0.106)])
        open_ = z - 0.028 + 0.06 * ease(1.62, 1.5, y)
        d = np.maximum(d, open_)
        return np.maximum(d, y - 1.79) - 0.0026 * np.sin(np.arctan2(P[:, 0], P[:, 2]) * 34 + 4 * noise(P * V(1, 0.4, 1), 0.1, 8)) - 0.0014 * noise(P * V(1, 0.2, 1), 0.012, 9)

    long_ = sculpt("Beard long", beard, (-0.12, 1.07, -0.02), (0.12, 1.70, 0.24), 0.0036 * fine(), "Plain", lambda P: hair * (1 - 0.13 * ease(1.45, 1.1, P[:, 1]))[:, None] * (1 + 0.1 * noise(P * V(1, 0.15, 1), 0.02, 3))[:, None], 0.42, 9000, 1)
    back = sculpt("Mane", mane, (-0.14, 1.34, -0.18), (0.14, 1.81, 0.06), 0.0044 * fine(), "Plain", lambda P: hair * 0.92 * (1 + 0.1 * noise(P * V(1, 0.15, 1), 0.02, 5))[:, None], 0.42, 6000, 1)
    y = points_of(back)[:, 1]
    up = ease(1.47, 1.6, y)
    weigh(back, {"Chest": 1 - up, "Head": up})
    face = [sculpt("Moustache", lip, (-0.09, 1.5, 0.07), (0.09, 1.665, 0.135), 0.0021 * fine(), "Plain", hair, 0.42, 2600, 1), sculpt("Bushy", brows, (-0.085, 1.69, 0.05), (0.085, 1.74, 0.115), 0.0019 * fine(), "Plain", hair * 0.95, 0.4, 1200, 0)]
    return long_, back, face


COWL = [V(0, 1.70, -0.075), V(0, 1.705, -0.20), V(0.0, 1.66, -0.315), V(0.006, 1.56, -0.385)]


def cowl(c):
    """A deep hood with a tip that hangs over behind."""
    def outer(P):
        d = ball(P, (0, 1.675, 0.0), (0.142, 0.162, 0.168))
        for i, (ra, rb) in enumerate(((0.128, 0.078), (0.078, 0.038), (0.038, 0.007))):
            d = join(d, rod(P, COWL[i], COWL[i + 1], ra, rb), 0.08)
        d = join(d, column(P, [(1.40, 0, -0.014, 0.235, 0.158), (1.465, 0, -0.016, 0.205, 0.146), (1.505, 0, -0.014, 0.165, 0.138), (1.55, 0, -0.006, 0.142, 0.135), (1.62, 0, 0.0, 0.135, 0.145)]), 0.05)
        d -= 0.016 * hill(P[:, 2], 0.12, 0.035) * ease(1.6, 1.74, P[:, 1])
        turn = np.arctan2(P[:, 0], P[:, 2])
        d -= 0.0065 * np.sin(P[:, 1] * 105 + 2.2 * np.cos(turn) + 1.2 * np.sin(turn * 3)) * hill(P[:, 1], 1.525, 0.05)
        d -= 0.005 * np.sin(P[:, 2] * 60 + 3 * np.sin(turn * 2)) * ease(-0.06, -0.16, P[:, 2]) * ease(1.6, 1.7, P[:, 1])
        return d - 0.0035 * noise(P, 0.09, 8)

    def keep(P):
        x, y, z = P[:, 0], P[:, 1], P[:, 2]
        arch = np.sqrt((x / (0.098 - 0.05 * ease(1.68, 1.81, y))) ** 2 + ((y - 1.655) / np.where(y > 1.655, 0.152, 0.135)) ** 2) - 1
        return np.minimum(np.maximum(arch * 0.09, -z), y - 1.43)

    def color(P):
        col = np.tile(V(*c["cape"]) * 1.35, (len(P), 1))
        col[(keep(P) < 0.0175) & (P[:, 1] > 1.48)] = c["trim"]
        return col * (1 + 0.05 * noise(P, 0.06, 2))[:, None]

    o = sheet("Cowl", outer, keep, (-0.27, 1.38, -0.44), (0.27, 1.90, 0.24), 0.0058 * fine(), "Cloth", color, 0.34, 13000, 2)
    border(o, lambda P: keep(P) - 0.017)
    paint(o, color(points_of(o)), 0.34)
    return o


def void(c):
    """What is under it: next to nothing."""
    dark = sculpt("Void", lambda P: join(ball(P, (0, 1.68, -0.004), (0.098, 0.122, 0.105)), column(P, [(1.42, 0, -0.01, 0.075, 0.075), (1.6, 0, -0.004, 0.06, 0.066)]), 0.03), (-0.12, 1.41, -0.13), (0.12, 1.82, 0.13), 0.006, "Cloth", V(0.012, 0.014, 0.03), 0.15, 1200, 1)

    def slit(P):
        out = np.full(len(P), 9.0)
        for k in (-1, 1):
            q = P * V(1, 1, 0.6)
            out = np.minimum(out, rod(q, V(k * 0.017, 1.683, 0.0606), V(k * 0.052, 1.7, 0.0535), 0.0085, 0.004))
        return out

    eyes = sculpt("Eyes", slit, (-0.075, 1.66, 0.05), (0.075, 1.72, 0.125), 0.0021, "Lamp", c["eyes"], 0.5, 700, 1)
    return [dark, eyes]


# ---------------------------------------------------------------- wands, along +y; held at 0, the light leaves them at 0.4

TIP = 0.4


def wand(kind, c):
    if kind == "Ember":
        def path(y):
            return 0.007 * np.sin(y * 17 + 0.6) * ease(-0.02, 0.1, y), 0.006 * np.sin(y * 13 + 2.0) * ease(-0.02, 0.1, y)

        def stick(P):
            y = P[:, 1]
            x0, z0 = path(y)
            x, z = P[:, 0] - x0, P[:, 2] - z0
            r = np.interp(y, [-0.12, -0.11, -0.08, -0.05, 0.05, 0.075, 0.1, 0.22, 0.33, 0.36], [0.012, 0.018, 0.0155, 0.0128, 0.0125, 0.0172, 0.0125, 0.0098, 0.0085, 0.010])
            turn = np.arctan2(x, z)
            d = np.sqrt(x * x + z * z) - r
            d += 0.0013 * np.sin(turn * 4 + y * 55) + 0.0009 * noise(P * V(1, 0.3, 1), 0.012, 3)
            for h, a in ((0.135, 1.0), (0.21, 3.6), (0.28, 5.2)):   # knots
                hx, hz = path(np.array(h))
                d = join(d, ball(P, (hx + 0.009 * math.sin(a), h, hz + 0.009 * math.cos(a)), (0.0075, 0.011, 0.0075)), 0.007)
            d = np.maximum(np.maximum(d, y - 0.362), -0.122 - y)
            hx, hz = path(np.array(0.35))                               # roots that close round the stone
            for i in range(4):
                a = 2 * math.pi * i / 4 + 0.4
                u = V(math.sin(a), 0, math.cos(a))
                b = V(hx, 0.345, hz)
                d = join(d, rod(P, b, b + u * 0.0165 + V(0, 0.025, 0), 0.006, 0.0046), 0.006)
                d = join(d, rod(P, b + u * 0.0165 + V(0, 0.025, 0), b + u * 0.010 + V(0, 0.062, 0), 0.0046, 0.0022), 0.003)
            return d
        wood = sculpt("Stick", stick, (-0.04, -0.13, -0.04), (0.04, 0.42, 0.04), 0.0022, "Plain", lambda P: V(0.30, 0.185, 0.105) * (1 + 0.35 * noise(P * V(1, 0.18, 1), 0.012, 5))[:, None], 0.42, 7000, 1)
        grip = [lathe("Wrap", [(0.0128, y), (0.0158, y + 0.002), (0.0161, y + 0.006), (0.0128, y + 0.0085)], "Leather", c["hide"], 0.5, 20) for y in np.arange(-0.05, 0.045, 0.0086)]
        rings = [lathe("Ring", [(0.013, y), (0.0185, y + 0.001), (0.0185, y + 0.0045), (0.013, y + 0.0055)], "Metal", c["metal"], 0.8, 24) for y in (-0.0565, 0.047)]
        hx, hz = path(np.array(0.35))
        stone = jewel((hx, 0.386, hz), 0.0125, 0.024, (1.0, 0.42, 0.10), 5)
        return merge("Wand", [wood] + grip + rings + [stone])
    silver, dark = c["metal"], (0.10, 0.12, 0.2)
    rod_ = lathe("Rod", [(0, -0.128), (0.006, -0.127), (0.0105, -0.119), (0.0115, -0.11), (0.0085, -0.101), (0.0105, -0.095), (0.0135, -0.085), (0.0135, 0.05), (0.0165, 0.056), (0.0165, 0.062), (0.0115, 0.068), (0.0098, 0.08), (0.0078, 0.2), (0.0062, 0.325), (0.0095, 0.333), (0.0105, 0.34), (0.0075, 0.348), (0, 0.349)], "Metal", silver, 0.78, 28)
    hold = lathe("Hold", [(0.0134, -0.078), (0.0147, -0.075), (0.0147, 0.04), (0.0134, 0.043)], "Leather", dark, 0.45, 24)
    pts, faces, n, steps = [], [], 5, 120
    for i in range(steps):              # a thread of silver winding up it
        t = i / (steps - 1)
        y, a = 0.075 + 0.25 * t, t * 2 * math.pi * 5
        r = np.interp(y, [0.068, 0.2, 0.325], [0.0115, 0.0092, 0.0074])
        mid, u = V(r * math.sin(a), y, r * math.cos(a)), V(math.sin(a), 0, math.cos(a))
        for j in range(n):
            g = 2 * math.pi * j / n
            pts.append(mid + (u * math.cos(g) + V(0, 1, 0) * math.sin(g)) * 0.0022)
        if i:
            faces += [((i - 1) * n + j, (i - 1) * n + (j + 1) % n, i * n + (j + 1) % n, i * n + j) for j in range(n)]
    thread = make("Thread", np.array(pts), faces, "Metal", V(*silver) * 1.1, 0.85)
    face_out(thread)
    prongs = [block("Prong", euler(0, 120 * i) @ V(0, 0.362, 0.0115), (0.0018, 0.017, 0.0018), "Metal", silver, 0.8, 0.0008, euler(0, 120 * i) @ euler(10)) for i in range(3)]
    return merge("Wand", [rod_, hold, thread] + prongs + [jewel((0, 0.382, 0), 0.0115, 0.034, (0.25, 0.75, 1.0), 6)])


def jewel(at, wide, high, color, sides):
    """A cut stone, pointed at both ends."""
    o = lathe("Stone", [(0, -high * 0.8), (wide, -high * 0.15), (wide * 0.92, high * 0.25), (0, high)], "Lamp", color, 0.9, sides, at)
    o.data.polygons.foreach_set("use_smooth", [False] * len(o.data.polygons))
    return o


# ---------------------------------------------------------------- putting it together

def hang(joints, o, name, parent, heads, across, held):
    """Gives a piece chains of bones. heads: (chains, links + 1, 3). held: how much of each point stays with the parent."""
    for i in range(heads.shape[0]):
        for j in range(heads.shape[1] - 1):
            joints["%s_%d_%d" % (name, i, j)] = (parent if j == 0 else "%s_%d_%d" % (name, i, j - 1), heads[i, j], heads[i, j + 1])
    w = chain_weights(points_of(o), heads, across, name + "_%d_%d")
    w = {n: v * (1 - held) for n, v in w.items()}
    w[parent] = held
    weigh(o, w)


def along(p, path):
    """For a chain that isn't upright: how far along it each point is, in joints."""
    best, where = np.full(len(p), 9e9), np.zeros(len(p))
    for i in range(len(path) - 1):
        a, d = path[i], path[i + 1] - path[i]
        t = np.clip((p - a) @ d / (d @ d), 0, 1)
        far = length(p - a - t[:, None] * d)
        on = far < best
        best, where = np.where(on, far, best), np.where(on, i + t, where)
    return where


def trail(joints, o, name, parent, path, held):
    """One chain along a path."""
    links = len(path) - 1
    where = along(points_of(o), path)
    for j in range(links):
        joints["%s_0_%d" % (name, j)] = (parent if j == 0 else "%s_0_%d" % (name, j - 1), path[j], path[j + 1])
    w = {}
    for j in range(links):
        lo = 1.0 if j == 0 else ease(j - 0.45, j + 0.45, where)
        hi = 1.0 if j == links - 1 else 1 - ease(j + 0.55, j + 1.45, where)
        w["%s_0_%d" % (name, j)] = lo * hi * (1 - held)
    w[parent] = held
    weigh(o, w)


def seat(o, at, turn=np.eye(3), about=(0, 0, 0)):
    """Loose parts turn about their joint."""
    move_points(o, points_of(o) - V(*about))
    b = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0]], float)  # Unity's axes to Blender's
    m = np.eye(4)
    m[:3, :3] = b @ turn @ b.T
    m[:3, 3] = to_blender(np.asarray(at, float))
    o.matrix_world = Matrix(m.tolist())


THIGH_CUT = 0.50  # the robe hides what's above, and nothing can poke through it


def shorten(o, top):
    """Takes away everything over a height."""
    import bmesh
    bm = bmesh.new()
    bm.from_mesh(o.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(to_unity(np.array([v.co[:]]))[0][1] > top for v in f.verts)], context="FACES")
    bm.to_mesh(o.data)
    bm.free()


def build(kind):
    ember = kind == "Ember"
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

    legs, top = duelist.trousers(c), duelist.tunic(dict(c, trim=c["robe"]), True)
    p = points_of(legs)
    w = {"Hips": np.ones(len(p))}
    for s, k in SIDES.items():
        h, knee, a, way = leg(s)
        t = (p - h) @ way
        on = ease(-0.06, 0.09, t) * ease(-0.02, 0.02, p[:, 0] * k)
        low = ease(THIGH - 0.06, THIGH + 0.06, t)
        w["Thigh_" + s], w["Shin_" + s] = on * (1 - low), on * low
        w["Hips"] = w["Hips"] - on
    weigh(legs, w)
    for s, k in SIDES.items():      # thin above the boots, for the same reason
        h, knee, a, way = leg(s)
        mine = p[:, 0] * k > 0
        t = (p - h) @ way
        slim = 0.5 * ease(0.40, 0.45, p[:, 1]) * mine
        p = p - (p - h - t[:, None] * way) * slim[:, None]
    move_points(legs, p)
    shorten(legs, THIGH_CUT)
    p = points_of(top)
    arms, w = np.zeros(len(p)), {}
    trunk = column(p, TRUNK)
    for s in SIDES:
        h, e, wr, way = arm(s)
        t = (p - h) @ way
        on = ease(-0.045, 0.05, trunk - rod(p, h, wr, 0.07, 0.09)) * ease(-0.05, 0.09, t)
        low = ease(UPPER - 0.05, UPPER + 0.05, t)
        w["UpperArm_" + s], w["Forearm_" + s] = on * (1 - low), on * low
        arms = arms + on
    y = p[:, 1]
    spine, chest = ease(1.0, 1.14, y), ease(1.14, 1.32, y)
    w["Hips"], w["Spine"], w["Chest"] = (1 - arms) * (1 - spine), (1 - arms) * spine * (1 - chest), (1 - arms) * chest
    weigh(top, w)

    robe = duelist.skirt(c, True)
    p = points_of(robe)
    turn, hem = around(p) % 360, p[:, 1].min()
    spots, levels = np.linspace(18, 342, 8), np.linspace(0.955, hem + 0.01, 4)
    heads = np.empty((8, 4, 3))
    for i, g in enumerate(spots):
        for j, y in enumerate(levels):
            near = (np.abs((turn - g + 180) % 360 - 180) < 14) & (np.abs(p[:, 1] - y) < 0.05)
            r = length(p[near][:, [0, 2]]).mean()
            heads[i, j] = (r * math.sin(math.radians(g)), y, r * math.cos(math.radians(g)))
    hang(joints, robe, "Skirt", "Hips", heads, (turn - 18) / 324 * 7, ease(0.90, 0.985, p[:, 1]))

    front = duelist.panel(c, True)
    p = points_of(front)
    heads = np.array([[(0, y, p[np.abs(p[:, 1] - y) < 0.04][:, 2].mean()) for y in np.linspace(0.96, p[:, 1].min() + 0.02, 4)]])
    hang(joints, front, "Front", "Hips", heads, np.zeros(len(p)), ease(0.93, 0.98, p[:, 1]))

    cloak = duelist.cape(c)
    crest(cloak, c, ember)
    p = points_of(cloak)
    g = around(p) % 360 - 180
    spots, levels = np.linspace(-58, 58, 5), np.linspace(1.42, p[:, 1].min() + 0.02, 5)
    heads = np.empty((5, 5, 3))
    for i, a in enumerate(spots):
        for j, y in enumerate(levels):
            near = (np.abs(g - a) < 14) & (np.abs(p[:, 1] - y) < 0.05)
            heads[i, j] = p[near].mean(0) if near.any() else heads[i, j - 1]
            heads[i, j, 1] = y
    hang(joints, cloak, "Cape", "Chest", heads, (g + 58) / 116 * 4, ease(1.38, 1.45, p[:, 1]))

    pieces = [legs, top, robe, front, cloak, mantle(c, 9 if ember else 7)] + clasp(c, (1.0, 0.35, 0.10) if ember else (0.25, 0.7, 1.0)) + duelist.belt(c, not ember) + vials(c)
    for s in SIDES:
        pieces += duelist.boot(c, s) + [duelist.bracer(c, s), bell(c, s)]
    if ember:
        parts = duelist.face(c)
        for o in parts[3:]:  # his hair is another matter
            bpy.data.objects.remove(o)
        beard, mane, more = whiskers(c)
        path = [V(0, 1.55, 0.085), V(0, 1.44, 0.125), V(0, 1.33, 0.15), V(0, 1.22, 0.163), V(0, 1.10, 0.168)]
        trail(joints, beard, "Beard", "Head", path, ease(1.50, 1.56, points_of(beard)[:, 1]))
        felt = hat(c)
        q = points_of(felt[0])
        trail(joints, felt[0], "Hat", "Head", HAT[1:], ease(1.96, 1.88, q[:, 1]))
        pieces += [beard, mane] + felt
        head = merge("Face", parts[:3] + more)
    else:
        o = cowl(c)
        p = points_of(o)
        up = ease(1.47, 1.58, p[:, 1])
        tail = ease(-0.17, -0.24, p[:, 2]) * ease(1.58, 1.66, p[:, 1])
        trail(joints, o, "Hat", "Head", COWL[1:], 1 - tail)
        g, chest = o.vertex_groups["Head"], o.vertex_groups.new(name="Chest")
        for i in np.nonzero(up < 0.995)[0]:
            g.add([int(i)], float(up[i]), "REPLACE")
            chest.add([int(i)], float(1 - up[i]), "REPLACE")
        pieces.append(o)
        head = merge("Face", void(c))

    hands = [duelist.hand(c, "R", True, not ember), duelist.hand(c, "L", False, not ember)]
    stick = wand(kind, c)
    shade(pieces + [head], 0.75, 0.25, 32)
    for o in sorted(pieces, key=lambda o: -len(o.data.polygons))[:9]:
        print("   ", o.name, sum(len(p.vertices) - 2 for p in o.data.polygons))
    body = merge("Body", pieces)
    for o in hands + [stick]:
        shade([o], 0.6, 0.04, 32)
    seat(head, (0, NECK, 0), about=(0, NECK, 0))
    for o in hands:
        _, _, w, way = arm(o.name[-1])
        seat(o, w, frame(way))
    seat(stick, (0.62, 1.0, 0.25))
    for o in [body, head, stick] + hands:
        unwrap(o)
    rig = skeleton("Rig", joints)
    body.modifiers.new("Armature", "ARMATURE").object = rig
    for o in [body, head, stick] + hands:
        o.parent = rig
