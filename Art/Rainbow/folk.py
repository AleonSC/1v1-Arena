"""Whoever carries the gold, and what they carry it in.

A carrier is a row of stiff parts, each made round its own joint as it hangs when they stand with their arms down: hips, neck,
shoulders, elbows, wrists and so on. RainWalker.cs has the same measures (JOINTS). Parts called Coat take the player's colour."""
from base import *

# In the game's axes, from the hips: where each joint is on the one before it. RainWalker.cs has the same.
HIP, KNEE, ANKLE = (0.12, -0.02, 0), 0.20, 0.19          # hips are 0.46 above the soles
NECK, SHOULDER, ELBOW, WRIST = (0, 0.50, 0.01), (0.235, 0.41, 0), 0.30, 0.27
TWEED, TWEED_DARK, SHIRT, BREECHES, STOCKING, BOOT, SKIN, HAIR = '#8d7a55', '#5f5038', '#efe3c6', '#6a5236', '#e6d5ae', '#4f3522', '#f0b48c', '#c25a2a'


def soft(m, shapes, mat, col, voxel=0.016, faces=700, smooth=5):
    """shapes in the game's axes: (a, b, ra, rb) or (middle, radii)."""
    out = []
    for s in shapes:
        out.append((G(*s[0]), G(*s[1]), s[2], s[3]) if len(s) == 4 else (G(*s[0]), (s[1][0], s[1][2], s[1][1]) if isinstance(s[1], tuple) else s[1]))
    m.add_mesh(kit.melt(out, voxel, smooth, faces), mat, col, smooth=80)


def Carrier():
    m = Piece('Carrier')
    # Trunk: a short coat over a round belly, a scarf, a wide belt.
    m.part = 'Trunk'
    soft(m, [((0, 0.05, 0.02), (0.205, 0.14, 0.18)), ((0, 0.2, 0.035), (0.215, 0.19, 0.195)), ((0, 0.34, 0.01), (0.2, 0.13, 0.155)), ((-0.15, 0.4, 0), (0.15, 0.4, 0), 0.085, 0.085)], 'Coat', lambda p: mix('#ffffff', '#c9c9c9', 0.5 - p.z * 1.2), faces=1500)
    m.lathe([(0.2, -0.13), (0.235, -0.1), (0.222, 0.02), (0.2, 0.05)], 'Coat', '#dddddd', G(0, 0, 0.02), seg=24, smooth=60, caps=False, wave=lambda a, t: 1 + 0.035 * math.sin(a * 7) * (1 - t))
    soft(m, [((0, 0.27, 0.13), (0.07, 0.15, 0.085))], 'Cloth', SHIRT, faces=220)
    m.lathe([(0.219, 0.045), (0.232, 0.05), (0.232, 0.105), (0.219, 0.11)], 'Leather', '#3d2a1c', G(0, 0, 0.03), seg=28, smooth=40, caps=False)
    m.box(G(0, 0.078, 0.262), (0.1, 0.02, 0.085), 'Gold', GOLD, bevel=0.008, seg=1)
    m.box(G(0, 0.078, 0.268), (0.06, 0.02, 0.045), 'Leather', '#3d2a1c')
    for h in (0.17, 0.25, 0.33):
        for sx in (-1, 1):
            m.ball(G(sx * 0.075, h, 0.222 - 0.09 * abs(h - 0.2)), 0.016, 'Gold', GOLD, seg=8)
    m.ring(G(0, 0.455, 0.01), 0.105, 0.052, 'Cloth', lambda p: mix('#e9b93c', '#c98f22', 0.5 + 0.5 * math.sin(math.atan2(p.y, p.x) * 12)), seg=26, sides=9, rot=(6, 0, 0))
    m.tube([G(-0.08, 0.45, -0.08), G(-0.12, 0.38, -0.19), G(-0.1, 0.24, -0.225)], [0.045, 0.04, 0.034], 'Cloth', '#e9b93c', seg=8, flat=0.5, smooth_path=3)
    # Straps that hold the sack on the back.
    for sx in (-1, 1):
        m.tube([G(sx * 0.12, 0.44, -0.12), G(sx * 0.15, 0.485, 0.0), G(sx * 0.14, 0.40, 0.135), G(sx * 0.15, 0.2, 0.19), G(sx * 0.19, 0.07, 0.12)], 0.017, 'Leather', '#6b4629', seg=6, smooth_path=3)

    m.part = 'Head'
    soft(m, [((0, 0.13, 0.02), (0.145, 0.14, 0.14)), ((0, 0.07, 0.05), (0.115, 0.08, 0.1)), ((-0.15, 0.11, 0.0), (0.03, 0.05, 0.035)), ((0.15, 0.11, 0.0), (0.03, 0.05, 0.035))], 'Skin', lambda p: mix(SKIN, '#e58a6c', 1 - ((abs(p.x) - 0.085) ** 2 + (p.z - 0.095) ** 2 + (p.y + 0.14) ** 2) * 160), faces=1100, voxel=0.013)
    m.ball(G(0, 0.115, 0.185), (0.042, 0.05, 0.04), 'Skin', '#e89a78', seg=14)
    for sx in (-1, 1):
        m.ball(G(sx * 0.056, 0.158, 0.143), (0.024, 0.016, 0.03), 'Paint', '#fffaf0', seg=12)
        m.ball(G(sx * 0.054, 0.158, 0.156), (0.013, 0.009, 0.017), 'Paint', '#2a2320', seg=10)
        m.tube([G(sx * 0.03, 0.2, 0.155), G(sx * 0.06, 0.207, 0.15), G(sx * 0.09, 0.193, 0.13)], [0.011, 0.013, 0.008], 'Hair', HAIR, seg=6)
    m.tube([G(-0.045, 0.062, 0.143), G(0, 0.05, 0.155), G(0.045, 0.062, 0.143)], 0.007, 'Paint', '#8c3f34', seg=5, smooth_path=3)
    soft(m, [((sx * 0.125, 0.15 - 0.05 * k, -0.035 - 0.02 * k), 0.052 - 0.008 * k) for sx in (-1, 1) for k in range(3)] + [((0.05 * k, 0.09 - 0.01 * abs(k), -0.115), 0.055) for k in (-2, -1, 0, 1, 2)] + [((0.05 * k, 0.15, -0.1), 0.06) for k in (-2, -1, 0, 1, 2)], 'Hair', lambda p: mix(HAIR, '#e58a45', 0.4 + 0.7 * rough(p, 0.05, 2)), faces=800, voxel=0.014, smooth=2)
    # A flat cap, with a band in their own colour.
    m.lathe([(0.152, 0.0), (0.163, 0.012), (0.158, 0.042), (0.148, 0.05)], 'Coat', '#ffffff', G(0, 0.198, 0.0), seg=28, rot=(-7, 0, 0), smooth=50, caps=False)
    soft(m, [((0, 0.262, -0.005), (0.185, 0.048, 0.185)), ((0, 0.275, -0.03), (0.15, 0.045, 0.15))], 'Cloth', lambda p: mix(TWEED, TWEED_DARK, 0.5 + 0.5 * math.sin(p.x * 95) * math.sin(p.y * 95)), faces=700)
    m.ball(G(0, 0.325, -0.02), 0.018, 'Cloth', TWEED_DARK, seg=8)
    bm = bmesh.new()
    rows = [[bm.verts.new(G(math.sin(a) * (0.135 + 0.095 * t * math.cos(a) ** 0.6), 0.222 - 0.028 * t, 0.012 + math.cos(a) * (0.135 + 0.095 * t))) for a in (math.radians(-68 + 136 * k / 14) for k in range(15))] for t in (0, 0.5, 1)]
    for p, q in zip(rows, rows[1:]):
        for k in range(14):
            bm.faces.new((p[k], q[k], q[k + 1], p[k + 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.014)
    m.add(bm, 'Cloth', TWEED_DARK, smooth=60)

    for side, sx in (('R', 1), ('L', -1)):
        m.part = 'Arm' + side
        soft(m, [((0, 0.0, 0), (0, -ELBOW, 0), 0.078, 0.058)], 'Coat', '#ffffff', faces=340)
        m.part = 'Fore' + side
        soft(m, [((0, 0.0, 0), (0, -WRIST + 0.035, 0), 0.058, 0.05)], 'Coat', '#f4f4f4', faces=300)
        m.lathe([(0.052, 0), (0.063, 0.006), (0.064, 0.045), (0.055, 0.052)], 'Cloth', SHIRT, G(0, -WRIST + 0.005, 0), seg=16, smooth=50, caps=False)
        m.part = 'Hand' + side
        fingers = [((0.012 * k * 1.7 - 0.028, -0.055, 0.004), (0.012 * k * 2.0 - 0.032, -0.105 - 0.008 * (1 if k in (1, 2) else 0), 0.014), 0.017, 0.014) for k in range(4)]
        soft(m, [((0, -0.032, 0), (0.044, 0.045, 0.028)), ((-sx * 0.032, -0.02, 0.012), (-sx * 0.066, -0.058, 0.026), 0.018, 0.014)] + fingers, 'Skin', SKIN, voxel=0.008, faces=420, smooth=3)
        m.part = 'Thigh' + side
        soft(m, [((0, 0.02, 0), (0, -KNEE, 0.0), 0.098, 0.078)], 'Cloth', BREECHES, faces=300)
        m.part = 'Shin' + side
        soft(m, [((0, 0.0, 0), (0, -0.05, 0), 0.077, 0.07)], 'Cloth', BREECHES, faces=160)
        soft(m, [((0, -0.04, 0), (0, -ANKLE + 0.01, 0), 0.054, 0.044)], 'Cloth', lambda p: mix(STOCKING, '#8b6f47', 0.5 + 0.5 * math.sin(p.z * 130)), faces=240, voxel=0.012)
        m.part = 'Foot' + side
        soft(m, [((0, 0.03, -0.005), (0, -0.02, -0.01), 0.062, 0.062), ((0, -0.03, 0.05), (0.06, 0.036, 0.115)), ((0, -0.018, 0.15), (0.042, 0.03, 0.04)), ((0, 0.018, 0.185), (0.02, 0.022, 0.02))], 'Leather', BOOT, faces=520, voxel=0.012)
        m.lathe([(0.06, 0), (0.075, 0.005), (0.077, 0.03), (0.062, 0.036)], 'Leather', '#7a5233', G(0, 0.03, -0.005), seg=16, smooth=50, caps=False)
        m.ball(G(0, -0.058, 0.055), (0.056, 0.118, 0.012), 'Leather', '#2c1d13', seg=14)
        m.box(G(0, 0.0, 0.112), (0.05, 0.016, 0.035), 'Gold', GOLD, bevel=0.005, seg=1, rot=(-30, 0, 0))
    # Every part is baked by itself: they move past each other.
    return shade(m)


def shade(m):
    """Dark corners within each part, but not from the others."""
    for part in {p for p, _ in m.bins}:
        one = Piece(part)
        one.bins = {k: b for k, b in m.bins.items() if k[0] == part}
        one.bake(sun=False, reach=0.12, strong=0.6, rays=16, floor=0.35)
    return m


# The sack's cloth from the side, as in Sack.cs: how wide, how high. What is seen goes round the outside of that.
CLOTH, BRIM = ((0.17, 0.0), (0.252, 0.085), (0.285, 0.22), (0.27, 0.35), (0.24, 0.45), (0.27, 0.53)), 0.53


def Sack():
    """Open and full. v says how high up a spot is (0 to 1): RainSolid.shader draws the neck in and lets it slump from that."""
    m = Piece('Sack'); m.part = 'Sack'
    high = lambda p: min(1.25, max(0.0, p.z / BRIM))
    n = 44
    fold = lambda a, t: 1 + (0.012 + 0.05 * max(0, t - 0.55)) * math.sin(a * 11 + 1.5 * math.sin(a * 2)) + 0.016 * math.sin(a * 4 + t * 5) + 0.012 * math.sin(a * 7 - t * 9)
    outer = [(0.0, -0.022), (0.12, -0.022), (0.2, -0.012), (0.262, 0.05), (0.292, 0.12), (0.308, 0.21), (0.304, 0.29), (0.288, 0.36), (0.266, 0.415), (0.258, 0.45), (0.27, 0.49), (0.298, 0.53), (0.318, 0.548), (0.322, 0.532)]
    inner = [(0.318, 0.548), (0.296, 0.546), (0.266, 0.52), (0.245, 0.46), (0.258, 0.4), (0.272, 0.34), (0.285, 0.22), (0.25, 0.085), (0.17, 0.004), (0.0, 0.0)]

    def weave(p):
        a, y = math.atan2(p.y, p.x), p.z
        c = mix('#c89f66', '#a27a48', 0.5 + 0.35 * math.sin(a * 11 + 1.5 * math.sin(a * 2)) + 0.4 * rough(p, 0.12, 3))
        return mix(c, '#8a6236', (0.05 - y) * 7)
    m.lathe(outer, 'Burlap', weave, seg=n, smooth=80, caps=False, wave=fold, loose=high)
    m.lathe(inner, 'Burlap', lambda p: mix('#3a2816', '#a27a48', (p.z - 0.4) * 7), seg=n, smooth=80, caps=False, wave=lambda a, t: 1 + 0.02 * math.sin(a * 11) * (1 - t), loose=high)
    # The string round its neck, and patches: one in the player's colour, on its front and on its back.
    m.ring(G(0, 0.452, 0), 0.268, 0.013, 'Cloth', '#e8d6a6', seg=40, sides=7, loose=high)
    for face in (1, -1):
        for k, (col, mat, grow) in enumerate((('#8a6236', 'Burlap', 1.1), ('#ffffff', 'Coat', 1.0))):
            verts, faces = [], []
            for i in range(7):
                for j in range(7):
                    u, v = (i / 6 - 0.5) * 0.24 * grow, (j / 6 - 0.5) * 0.23 * grow
                    y = 0.215 + v
                    r = float(np.interp(y, [p[1] for p in outer[3:9]], [p[0] for p in outer[3:9]]))
                    a = u / r
                    verts.append(G(math.sin(a) * r * 1.035 * (1 + 0.006 * k), y, face * math.cos(a) * r * 1.035 * (1 + 0.006 * k)))
            for i in range(6):
                for j in range(6):
                    q = i * 7 + j
                    faces.append((q, q + 7, q + 8, q + 1) if face < 0 else (q, q + 1, q + 8, q + 7))
            m.mesh(verts, faces, mat, col, smooth=60, loose=high)
        for k in range(4):  # a clover on it
            a = math.radians(90 + 120 * k)
            u, v, s = (math.cos(a) * 0.036, math.sin(a) * 0.036 + 0.012, 0.031) if k < 3 else (0.006, -0.05, 0.012)
            r = 0.326
            bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=True, segments=14, radius=s)
            t = Matrix.Translation(G(u, 0.215 + v, face * r)) @ kit.turn(90 if face > 0 else -90, 0, 0) @ kit.scale(1, 1 if k < 3 else 2.4, 1)
            m.add(bm, 'Cloth', '#fff3cf', t, smooth=0, loose=high)
    return m.bake(sun=False, reach=0.25, strong=0.85, rays=22)


def Fill():
    """What is at the top of a full sack besides the coins that can be counted: as wide as its neck."""
    m = Piece('Fill'); m.part = 'Fill'
    rnd = np.random.RandomState(12)
    m.lathe([(0.262, -0.05), (0.25, -0.012), (0.12, -0.002), (0, 0.002)], 'Gold', '#8a5a12', seg=24, smooth=60, caps=False)
    for k in range(44):
        a, q = k * 2.39996, math.sqrt((k + 0.5) / 44) * 0.205
        m.cyl(G(math.cos(a) * q, 0.004 + rnd.uniform(0, 0.016), math.sin(a) * q), 0.062, 0.015, 'Gold', mix('#d99a22', GOLD, rnd.uniform(0, 1)), seg=14, rot=(rnd.uniform(-20, 20), rnd.uniform(-20, 20), 0))
    return m.bake(sun=False, reach=0.12, rays=14, strong=0.75)


ALL = {f.__name__: f for f in (Carrier, Sack, Fill)}
