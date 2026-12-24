"""Everything that stands in the museum or can be carried out of it. Each function builds one model, on the floor at the origin."""
import math, random
from mathutils import Vector, Matrix
from kit import Model, at, turn, move, scale, melt, shade, rgb

BRASS, GOLD, STEEL, IRON, INK = '#c9a14e', '#ffc552', '#b4bac2', '#4a4e55', '#16181d'
WALNUT, OAK, WHITE, BONE = '#5a3320', '#9a6a3c', '#e9e5dc', '#d9c9a3'
SAND, BASALT = '#d2b27c', '#33353a'


# ---------------------------------------------------------------- showing things off

def Case():
    m = Model('Case')
    m.box((0, 0, 0.05), (1.0, 1.0, 0.1), 'Paint', INK, 0.015)
    m.box((0, 0, 0.49), (0.86, 0.86, 0.8), 'Paint', '#2a3140', 0.02)
    for s in (-1, 1):
        for k in (0, 90):
            m.box(tuple(turn(z=k) @ Vector((0, s * 0.434, 0.49))), (0.66, 0.012, 0.6), 'Paint', '#374054', 0.004, rot=(0, 0, k))
    m.box((0, 0, 0.905), (0.94, 0.94, 0.05), 'Metal', BRASS, 0.012)
    m.box((0, 0, 0.955), (1.0, 1.0, 0.07), 'Paint', INK, 0.015)
    m.box((0, 0, 0.996), (0.78, 0.78, 0.012), 'Fabric', '#7c1526', 0.004)
    m.box((0, -0.47, 0.8), (0.34, 0.03, 0.12), 'Metal', BRASS, 0.008, rot=(-12, 0, 0))
    m.box((0, -0.487, 0.8), (0.28, 0.006, 0.07), 'Paint', INK, 0, rot=(-12, 0, 0))
    for x in (-0.44, 0.44):
        for y in (-0.44, 0.44):
            m.cyl((x, y, 0.985), 0.022, 0.05, 'Glow', '#ffe3b0', seg=8)
    return m


def StarPlinth():
    m = Model('StarPlinth')
    m.lathe([(0.5, 0), (0.5, 0.1), (0.46, 0.14), (0.4, 0.17), (0.37, 0.24), (0.36, 0.72), (0.4, 0.8), (0.47, 0.85), (0.5, 0.88), (0.5, 0.96), (0.47, 0.985)], 'Marble', '#3b4a46', seg=40, wave=lambda a, t: 1 - 0.035 * abs(math.sin(a * 10)) * (1 if 0.3 < t < 0.6 else 0))
    for z, r in ((0.16, 0.42), (0.79, 0.41), (0.92, 0.505)):
        m.ring((0, 0, z), r, 0.016, 'Gold', GOLD)
    m.cyl((0, 0, 0.99), 0.4, 0.02, 'Fabric', '#1b2150', seg=40)
    for i in range(8):
        a = i * math.pi / 4
        m.ball((math.cos(a) * 0.44, math.sin(a) * 0.44, 0.99), 0.022, 'Glow', '#cfe4ff', seg=8)
    return m


def Glass():
    """The dome over a case. Part Body is whole; Hole shows once the cutter is through."""
    m = Model('Glass')
    m.tint = 1
    s, h, t = 0.8, 0.86, 0.012
    for x, y, w, d in ((0, -s / 2, s, t), (0, s / 2, s, t), (-s / 2, 0, t, s), (s / 2, 0, t, s)):
        m.box((x, y, 1.0 + h / 2), (w, d, h), 'Glass', '#dff4ff')
    m.box((0, 0, 1.0 + h), (s, s, t), 'Glass', '#dff4ff')
    for x in (-s / 2, s / 2):
        for y in (-s / 2, s / 2):
            m.box((x, y, 1.0 + h / 2), (0.018, 0.018, h), 'Metal', BRASS, 0.003)
    for k in range(4):
        m.box(tuple(turn(z=90 * k) @ Vector((0, s / 2, 1.0 + h))), (s, 0.018, 0.018), 'Metal', BRASS, 0.003, rot=(0, 0, 90 * k))
    return m


def Column():
    m = Model('Column')
    H = 5.0
    m.box((0, 0, 0.09), (0.94, 0.94, 0.18), 'Marble', '#cfc8ba', 0.02)
    m.lathe([(0.44, 0.18), (0.46, 0.22), (0.44, 0.27), (0.38, 0.3), (0.37, 0.33), (0.4, 0.36), (0.385, 0.4), (0.335, 0.44)], 'Marble', '#d8d1c2', seg=40)
    flutes = 20
    m.lathe([(0.335, 0.44), (0.335, 0.5), (0.34, 1.6), (0.325, 3.0), (0.295, 4.3), (0.293, 4.36)], 'Marble', '#ded8ca', seg=flutes * 3, wave=lambda a, t: 1 - 0.055 * (1 - abs(math.cos(a * flutes / 2)) ** 0.7) if 0.1 < t < 0.95 else 1, smooth=30)
    m.lathe([(0.3, 4.36), (0.33, 4.38), (0.3, 4.41), (0.31, 4.5), (0.42, 4.68), (0.44, 4.74)], 'Marble', '#d8d1c2', seg=40)
    for i in range(16):
        a = i * math.pi / 8
        r = 0.33 + 0.0 * (i % 2)
        h = 0.2 if i % 2 else 0.27
        m.tube([(math.cos(a) * r, math.sin(a) * r, 4.42), (math.cos(a) * (r + 0.05), math.sin(a) * (r + 0.05), 4.42 + h * 0.6), (math.cos(a) * (r + 0.13), math.sin(a) * (r + 0.13), 4.42 + h)], [0.05, 0.055, 0.02], 'Gold', '#d8b061', seg=6, flat=0.45, smooth_path=2)
    m.box((0, 0, 4.79), (0.92, 0.92, 0.1), 'Marble', '#cfc8ba', 0.02)
    m.box((0, 0, 4.92), (1.0, 1.0, 0.16), 'Marble', '#cfc8ba', 0.02)
    return m


def Bench():
    m = Model('Bench')
    m.box((0, 0, 0.42), (1.8, 0.6, 0.12), 'Leather', '#5a1a1d', 0.05, 3)
    for x in (-0.45, 0, 0.45):
        for y in (-0.14, 0.14):
            m.ball((x, y, 0.478), (0.018, 0.018, 0.008), 'Metal', BRASS, seg=5)
    m.box((0, 0, 0.335), (1.76, 0.56, 0.05), 'Wood', WALNUT, 0.01)
    for x in (-0.76, 0.76):
        for y in (-0.21, 0.21):
            m.cyl((x, y, 0.16), 0.02, 0.32, 'Metal', BRASS, r2=0.032, seg=12)
    return m


def Desk():
    """The front desk, 4 x 1.1; its front looks along -y."""
    m = Model('Desk')
    m.box((0, 0, 0.05), (3.9, 1.0, 0.1), 'Paint', INK, 0.01)
    m.box((0, 0, 0.53), (3.96, 1.04, 0.9), 'Wood', WALNUT, 0.02)
    for i in range(5):
        m.box((-1.56 + i * 0.78, -0.53, 0.53), (0.66, 0.03, 0.7), 'Wood', shade(WALNUT, 1.3), 0.015)
    m.box((0, 0, 1.01), (4.1, 1.16, 0.06), 'Marble', '#2f3d3a', 0.015)
    m.box((0, -0.555, 0.955), (4.0, 0.03, 0.04), 'Metal', BRASS, 0.006)
    m.text('INFORMATION', (0, -0.555, 0.53), 0.2, 'Gold', GOLD, 0.012)
    # A monitor, a bell, leaflets and a lamp.
    m.box((-1.1, 0.18, 1.29), (0.52, 0.035, 0.32), 'Paint', INK, 0.01, rot=(-8, 0, 180))
    m.box((-1.1, 0.201, 1.292), (0.48, 0.004, 0.28), 'Glow', '#1d5aa8', 0, rot=(8, 0, 0))
    m.cyl((-1.1, 0.18, 1.09), 0.02, 0.12, 'Metal', STEEL); m.cyl((-1.1, 0.18, 1.045), 0.12, 0.012, 'Metal', STEEL)
    m.ball((0.1, -0.3, 1.045), (0.055, 0.055, 0.04), 'Gold', GOLD, seg=16)
    for i, c in enumerate(('#c0392b', '#2f6f9f', '#d9a441')):
        m.box((0.75 + i * 0.2, -0.2, 1.1), (0.15, 0.06, 0.2), 'Paint', c, 0.003, rot=(14, 0, 0))
    m.cyl((1.7, 0.1, 1.05), 0.09, 0.02, 'Metal', BRASS); m.tube([(1.7, 0.1, 1.05), (1.7, 0.1, 1.35), (1.62, -0.02, 1.45)], 0.012, 'Metal', BRASS, smooth_path=3)
    m.lathe([(0.11, 0), (0.07, 0.09)], 'Paint', '#0f5b3c', (1.6, -0.05, 1.37), seg=20)
    m.ball((1.6, -0.05, 1.385), 0.04, 'Glow', '#ffd38a', seg=10)
    return m


def Screen():
    """A standing velvet screen, 5.2 wide."""
    m = Model('Screen')
    n = 4
    for i in range(n):
        x = -1.95 + i * 1.3
        y = 0.07 * (1 if i % 2 else -1)
        m.box((x, y, 1.45), (1.2, 0.07, 2.5), 'Fabric', '#4a1030', 0.02)
        for k in range(4):
            for j in range(9):
                m.box((x - 0.42 + k * 0.28, y, 0.38 + j * 0.27), (0.02, 0.082, 0.02), 'Gold', GOLD, rot=(0, 45, 0))
        m.box((x, y, 0.13), (1.26, 0.1, 0.12), 'Wood', '#2b1512', 0.015); m.box((x, y, 2.76), (1.26, 0.1, 0.12), 'Gold', '#d8a94c', 0.02)
    for i in range(n + 1):
        x = -2.55 + i * 1.275
        m.cyl((x, 0, 1.4), 0.045, 2.8, 'Wood', '#2b1512', seg=12); m.ball((x, 0, 2.86), 0.065, 'Gold', GOLD, seg=14)
        m.box((x, 0, 0.03), (0.09, 0.4, 0.06), 'Wood', '#2b1512', 0.015)
    return m


def Counter():
    """A glass-topped jewellery counter, 2.6 x 0.84."""
    m = Model('Counter')
    m.box((0, 0, 0.05), (2.5, 0.76, 0.1), 'Paint', INK, 0.01)
    m.box((0, 0, 0.4), (2.56, 0.8, 0.62), 'Wood', '#3a1d17', 0.015)
    for i in range(4):
        m.box((-0.93 + i * 0.62, -0.405, 0.4), (0.5, 0.02, 0.46), 'Wood', '#57302a', 0.01)
        m.ball((-0.93 + i * 0.62, -0.425, 0.4), 0.014, 'Gold', GOLD, seg=8)
    m.box((0, 0, 0.73), (2.6, 0.84, 0.04), 'Metal', BRASS, 0.008)
    m.box((0, 0, 0.757), (2.44, 0.7, 0.015), 'Fabric', '#171c3d')
    for x in (-1.28, 1.28):
        for y in (-0.4, 0.4):
            m.box((x, y, 0.88), (0.025, 0.025, 0.27), 'Metal', BRASS, 0.004)
    for y in (-0.4, 0.4):
        m.box((0, y, 1.01), (2.58, 0.022, 0.022), 'Metal', BRASS, 0.004)
    for x in (-1.28, 1.28):
        m.box((x, 0, 1.01), (0.022, 0.8, 0.022), 'Metal', BRASS, 0.004)
    r = random.Random(5)
    for i in range(7):
        x = -1.02 + i * 0.34
        c = ('#e23a4b', '#2fbf71', '#3a7bff', '#f4f7ff', '#b14bff', '#ffb02e')[i % 6]
        if i % 2:
            m.ring((x, 0, 0.785), 0.075, 0.009, 'Gold', GOLD, seg=14, sides=5); m.ball((x, -0.075, 0.79), 0.022, 'Jewel', c, seg=8, smooth=1)
        else:
            m.lathe([(0.055, 0), (0.05, 0.05), (0.03, 0.12), (0.028, 0.15)], 'Fabric', '#c9c2b4', (x, 0.05, 0.765), seg=14)
            m.ring((x, 0.03, 0.83), 0.05, 0.006, 'Gold', GOLD, seg=12, sides=4, rot=(35, 0, 0)); m.ball((x, -0.018, 0.80), 0.02, 'Jewel', c, seg=8, smooth=1)
    m.box((0, 0.36, 1.0), (2.4, 0.02, 0.015), 'Glow', '#fff1d2')
    return m


def frame(m, w, h, col='#d8a94c', deep=0.06):
    """A picture frame round (0, 0), looking along -y."""
    t = 0.09
    for k, (c, s) in enumerate((((0, 0, h / 2 + t / 2), (w + 2 * t, deep, t)), ((0, 0, -h / 2 - t / 2), (w + 2 * t, deep, t)), ((-w / 2 - t / 2, 0, 0), (t, deep, h)), ((w / 2 + t / 2, 0, 0), (t, deep, h)))):
        m.box(c, s, 'Gold', col, 0.018, 1)
        m.box((c[0], -deep * 0.4, c[2]), (s[0] - 0.05 if s[0] > t else 0.03, deep * 0.55, s[2] - 0.05 if s[2] > t else 0.03), 'Gold', shade(col, 1.15), 0.008, 1)
    for x in (-1, 1):
        for z in (-1, 1):
            m.ball((x * (w / 2 + t / 2), -deep * 0.3, z * (h / 2 + t / 2)), (0.065, 0.035, 0.065), 'Gold', shade(col, 1.1), seg=8)


def picture(i, w=1.4, h=1.1, col='#d8a94c'):
    """Painting number i of the sheet, in its frame; the middle of it is at the origin."""
    m = Model('Picture')
    u, v = (i % 4) / 4, 1 - (i // 4 + 1) / 2
    cut = 0.5 * (1 - min(1, h / w)) * 0.5, 0.5 * (1 - min(1, w / h)) * 0.25
    m.quad([(-w / 2, -0.012, -h / 2), (w / 2, -0.012, -h / 2), (w / 2, -0.012, h / 2), (-w / 2, -0.012, h / 2)], 'Art', '#ffffff', (u + cut[1] + 0.004, v + cut[0] + 0.006, u + 0.246 - cut[1], v + 0.494 - cut[0]))
    m.box((0, 0.01, 0), (w + 0.1, 0.03, h + 0.1), 'Wood', WALNUT)
    frame(m, w, h, col)
    return m


def Partition():
    """A hanging wall, 4.8 wide, with pictures on both sides."""
    m = Model('Partition')
    m.box((0, 0, 1.6), (4.8, 0.36, 3.2), 'Plaster', '#33524a', 0.01)
    m.box((0, 0, 0.08), (4.86, 0.42, 0.16), 'Wood', WALNUT, 0.015); m.box((0, 0, 3.2), (4.88, 0.44, 0.06), 'Wood', WALNUT, 0.012)
    for s, ids in ((0, (1, 5)), (180, (0, 4))):
        for x, i in zip((-1.15, 1.15), ids):
            m.merge(picture(i, 1.55, 1.2), turn(z=s) @ move(x, -0.2, 1.72))
            m.merge(plaque(), turn(z=s) @ move(x + 0.95, -0.186, 1.35))
            m.merge(picturelight(), turn(z=s) @ move(x, -0.2, 2.52))
    return m


def plaque():
    m = Model('Plaque')
    m.box((0, 0, 0), (0.16, 0.012, 0.11), 'Paint', WHITE)
    for k in range(4):
        m.box((-0.01 * (k % 2), -0.007, 0.035 - k * 0.02), (0.11, 0.002, 0.005 if k else 0.01), 'Paint', '#33363c')
    return m


def picturelight():
    m = Model('Light')
    m.tube([(0, 0.02, -0.05), (0, -0.08, 0.06), (0, -0.2, 0.05)], 0.012, 'Metal', BRASS, smooth_path=3)
    m.cyl((0, -0.21, 0.04), 0.028, 0.55, 'Metal', BRASS, rot=(0, 90, 0), seg=14)
    m.box((0, -0.205, 0.012), (0.5, 0.03, 0.008), 'Glow', '#ffdfa0')
    return m


def Planter():
    m = Model('Planter')
    m.lathe([(0.26, 0), (0.28, 0.03), (0.4, 0.5), (0.45, 0.55), (0.45, 0.62), (0.39, 0.62), (0.37, 0.56)], 'Paint', '#1d2a33', seg=32)
    m.cyl((0, 0, 0.55), 0.38, 0.02, 'Concrete', '#3a2a1c', seg=24)
    m.tube([(0, 0, 0.5), (0.02, 0.02, 0.8), (-0.02, 0, 1.0)], [0.05, 0.04, 0.035], 'Wood', '#5b4630', smooth_path=3)
    r = random.Random(3)
    for i in range(26):
        a = i * 2.39996
        lean = 0.2 + 0.75 * (i / 26)
        L = 0.95 - 0.15 * lean + r.uniform(-0.1, 0.1)
        d = Vector((math.cos(a), math.sin(a), 0))
        pts = [Vector((0, 0, 0.9)) + d * (L * t * (0.25 + 0.6 * lean)) + Vector((0, 0, L * (t * 1.05 - (0.25 + 0.75 * lean) * t * t))) for t in (0, 0.25, 0.5, 0.75, 1)]
        side = Vector((-d.y, d.x, 0))
        for p, q, w0, w1 in zip(pts, pts[1:], (0.015, 0.06, 0.065, 0.045), (0.06, 0.065, 0.045, 0.002)):
            for s in (-1, 1):
                k = [p, p + side * w0 * s + Vector((0, 0, w0 * 0.35)), q + side * w1 * s + Vector((0, 0, w1 * 0.35)), q]
                g = shade('#3d7a3a', 0.7 + 0.5 * r.random())
                m.quad(k if s < 0 else list(reversed(k)), 'Leather', g); m.quad(list(reversed(k)) if s < 0 else k, 'Leather', shade(g, 0.8))
    return m


# ---------------------------------------------------------------- bones and stones

def Dinosaur():
    """A tyrannosaur's skeleton on its island (6.2 x 2.3), looking along -x... its head is at +x."""
    m = Model('Dinosaur')
    m.box((0, 0, 0.2), (6.2, 2.3, 0.4), 'Marble', '#3a3f45', 0.03); m.box((0, 0, 0.41), (6.0, 2.1, 0.06), 'Concrete', '#a8895e', 0.02)
    m.box((0, 0, 0.36), (6.26, 2.36, 0.04), 'Metal', BRASS, 0.01)
    m.text('TYRANNOSAURUS REX', (0, -1.165, 0.2), 0.2, 'Gold', GOLD, 0.01)
    m.text('TYRANNOSAURUS REX', (0, 1.165, 0.2), 0.2, 'Gold', GOLD, 0.01, rot=(90, 0, 180))
    B = 'Bone'
    c = BONE
    spine = [(-3.0, 0.15, 2.0), (-2.4, 0.08, 2.05), (-1.7, 0, 2.2), (-1.0, 0, 2.42), (-0.4, 0, 2.55), (0.3, 0, 2.62), (0.9, 0, 2.75), (1.3, 0, 3.0), (1.55, 0, 3.3), (1.8, 0, 3.5)]
    from kit import spline
    pts, _ = spline([Vector(p) for p in spine], [1] * len(spine), 7)
    n = len(pts)
    for i, p in enumerate(pts):
        t = i / (n - 1)
        big = 0.035 + 0.075 * math.sin(math.pi * min(1, max(0, (t - 0.0) / 1.0)) ** 0.9)
        d = (pts[min(i + 1, n - 1)] - pts[max(i - 1, 0)]).normalized()
        q = d.to_track_quat('X', 'Z').to_matrix().to_4x4()
        m.ball(p, (0.045, big, big), B, shade(c, 0.92 + 0.12 * (i % 2)), seg=10, rot=[math.degrees(a) for a in q.to_euler()])
        up = (q @ Vector((0, 0, 1)))
        m.tube([p, p + up * big * 2.6 - d * 0.04], [big * 0.42, big * 0.16], B, c, seg=6)
        if t < 0.42:
            m.tube([p, p - up * big * 2.2 - d * 0.05], [big * 0.35, big * 0.12], B, c, seg=6)
    # Ribs.
    for i in range(11):
        x = -0.35 + i * 0.135
        z = 2.55 + 0.02 * i
        L = 0.72 * math.sin(math.pi * (0.28 + 0.62 * i / 10))
        for s in (-1, 1):
            m.tube([(x, 0, z), (x - 0.04, s * 0.32 * L / 0.7, z - 0.1), (x - 0.02, s * 0.44 * L / 0.7, z - L * 0.62), (x + 0.12, s * 0.2 * L / 0.7, z - L * 1.2)], [0.03, 0.032, 0.026, 0.014], B, c, seg=7, smooth_path=4)
    # Hips, shoulders.
    m.blob([((-0.75, -0.16, 2.6), (-0.05, -0.2, 2.75), 0.11, 0.09), ((-0.75, 0.16, 2.6), (-0.05, 0.2, 2.75), 0.11, 0.09), ((-0.4, -0.2, 2.6), (-0.1, -0.13, 1.85), 0.09, 0.07), ((-0.4, 0.2, 2.6), (-0.1, 0.13, 1.85), 0.09, 0.07),
            ((-0.45, -0.2, 2.55), (-0.9, -0.1, 1.95), 0.07, 0.04), ((-0.45, 0.2, 2.55), (-0.9, 0.1, 1.95), 0.07, 0.04), ((-0.1, 0.12, 1.85), (-0.1, -0.12, 1.85), 0.07, 0.07)], B, c, 0.03, 5, 2200)
    for s in (-1, 1):
        fwd = 0.55 if s < 0 else -0.35
        hip = (-0.42, s * 0.27, 2.5)
        knee = (0.1 + fwd * 0.45, s * 0.42, 1.75)
        ankle = (-0.55 + fwd * 0.75, s * 0.42, 1.05)
        foot = (-0.2 + fwd * 0.9, s * 0.42, 0.55)
        for a, b, r0, r1 in ((hip, knee, 0.075, 0.07), (knee, ankle, 0.06, 0.042), (ankle, foot, 0.045, 0.04)):
            a, b = Vector(a), Vector(b)
            m.tube([a, a.lerp(b, 0.12), a.lerp(b, 0.5), a.lerp(b, 0.9), b], [r0 * 1.5, r0 * 1.25, r0 * 0.75, r1 * 1.2, r1 * 1.55], B, c, seg=10, smooth_path=3)
            m.ball(b, r1 * 1.6, B, c, seg=10)
        for k in (-1, 0, 1):
            m.tube([foot, (foot[0] + 0.2, foot[1] + k * 0.12, 0.52), (foot[0] + 0.42, foot[1] + k * 0.2, 0.47), (foot[0] + 0.55, foot[1] + k * 0.24, 0.45)], [0.045, 0.042, 0.035, 0.008], B, c, seg=8, smooth_path=2)
        # The famous arms.
        sh = (1.02, s * 0.3, 2.42)
        m.tube([(0.75, s * 0.24, 2.85), sh], [0.03, 0.05], B, c, seg=8)
        m.tube([sh, (0.98, s * 0.38, 2.15), (1.18, s * 0.36, 2.0), (1.28, s * 0.33, 1.94)], [0.04, 0.032, 0.026, 0.02], B, c, seg=8)
        for k in (-1, 1):
            m.tube([(1.28, s * 0.33, 1.94), (1.36, s * 0.33 + k * 0.03, 1.88), (1.36, s * 0.33 + k * 0.035, 1.8)], [0.016, 0.014, 0.003], B, c, seg=6)
    # The skull: cheek arches with holes between them rather than a solid lump.
    H = at((1.86, 0, 3.5), (0, 8, 0))
    m.blob([((0.02, -0.13, 0.05), (0.02, 0.13, 0.05), 0.13, 0.13), ((0.1, 0, 0.2), (0.95, 0, 0.12), 0.085, 0.07), ((0.95, 0.0, 0.1), (1.08, 0, 0.0), 0.085, 0.06)] +
           [x for s in (-1, 1) for x in (((0.05, s * 0.19, 0.2), (0.45, s * 0.16, 0.22), 0.045, 0.05), ((0.45, s * 0.16, 0.22), (1.05, s * 0.07, 0.03), 0.045, 0.06), ((0.0, s * 0.2, -0.12), (0.5, s * 0.19, -0.1), 0.05, 0.045),
            ((0.5, s * 0.19, -0.1), (1.08, s * 0.08, -0.06), 0.06, 0.06), ((0.0, s * 0.2, 0.18), (0.0, s * 0.2, -0.12), 0.05, 0.05), ((0.28, s * 0.19, 0.2), (0.32, s * 0.2, -0.1), 0.04, 0.035), ((0.55, s * 0.15, 0.17), (0.56, s * 0.19, -0.1), 0.035, 0.035))], B, c, 0.022, 4, 5000, m=H)
    J = H @ at((0.03, 0, -0.16), (0, 24, 0))
    m.blob([x for s in (-1, 1) for x in (((0, s * 0.2, 0), (0.45, s * 0.18, -0.06), 0.06, 0.055), ((0.45, s * 0.18, -0.06), (1.0, s * 0.05, -0.02), 0.055, 0.05))] + [((1.0, -0.05, -0.02), (1.0, 0.05, -0.02), 0.05, 0.05)], B, c, 0.022, 4, 2000, m=J)
    for s in (-1, 1):
        for i in range(10):
            t = i / 9
            L = 0.13 * (0.65 + 0.5 * math.sin(math.pi * (0.25 + 0.6 * t)))
            y = s * (0.185 - 0.12 * t)
            m.cyl((0.42 + 0.64 * t, y, -0.13 - L / 2), 0.003, L, B, '#efe6cc', r2=0.026, seg=6, m=None) if False else m.tube([H @ Vector((0.42 + 0.64 * t, y, -0.1)), H @ Vector((0.40 + 0.64 * t, y, -0.1 - L))], [0.026, 0.003], B, '#efe6cc', seg=6)
            if i < 9:
                m.tube([J @ Vector((0.42 + 0.58 * t, s * (0.17 - 0.12 * t), 0.0)), J @ Vector((0.40 + 0.58 * t, s * (0.17 - 0.12 * t), L * 0.8))], [0.022, 0.003], B, '#efe6cc', seg=6)
    for x, y in ((-1.7, 0), (0.35, 0), (-0.42, 0)):
        m.cyl((x, y, 1.4), 0.018, 2.0 if x > -1 else 1.65, 'Metal', IRON, seg=8)
    return m


def figure(pose, robe=True, wings=False):
    """A marble person, 1.9 tall. pose: where the hands and feet are."""
    s = [((0, 0, 1.72), (0.085, 0.1, 0.125)), ((0, 0.01, 1.45), (0, 0, 1.62), 0.055, 0.05), ((0, 0.02, 1.32), (0.19, 0.115, 0.17)), ((0, 0.01, 1.12), (0.135, 0.1, 0.16)), ((0, 0.02, 0.97), (0.17, 0.125, 0.14)),
         ((0, 0.05, 1.77), (0.095, 0.095, 0.1)), ((0, 0.13, 1.74), 0.05), ((0, -0.1, 1.7), (0.018, 0.03, 0.03))]
    for side in (-1, 1):
        el, ha, kn, fo = [Vector(p) for p in pose['l' if side > 0 else 'r']]
        sh, hip = Vector((side * 0.19, 0.02, 1.42)), Vector((side * 0.09, 0.02, 0.94))
        s += [(sh, el, 0.058, 0.042), (el, ha, 0.042, 0.028), (ha, 0.04), (hip, kn, 0.095, 0.06), (kn, fo, 0.056, 0.036), (fo + Vector((0, 0.02, -0.03)), fo + Vector((0, -0.13, -0.045)), 0.038, 0.028)]
    return s


def Statue():
    m = Model('Statue')
    m.lathe([(0.6, 0), (0.6, 0.12), (0.52, 0.17), (0.48, 0.24), (0.47, 0.68), (0.52, 0.74), (0.56, 0.78), (0.56, 0.84)], 'Marble', '#8d8a82', seg=8, rot=(0, 0, 22.5), smooth=20)
    W = '#f0ede5'
    up = move(0, 0, 0.84) @ scale(0.98)
    pose = dict(l=((0.33, -0.05, 1.62), (0.27, -0.14, 1.9), (0.1, -0.07, 0.5), (0.11, 0.03, 0.07)), r=((-0.3, 0.02, 1.16), (-0.2, -0.2, 1.05), (-0.13, 0.02, 0.5), (-0.17, 0.1, 0.07)))
    m.blob(figure(pose), 'Marble', W, 0.017, 5, 4000, m=up)
    # A robe hanging in folds from the hips and over one shoulder.
    folds = lambda a, t: 1 + (0.05 + 0.09 * (1 - t)) * math.sin(a * 11 + 3 * t) * math.sin(a * 3 + 1) + 0.03 * math.sin(a * 23)
    m.lathe([(0.3, 0.02), (0.27, 0.2), (0.235, 0.5), (0.215, 0.75), (0.2, 0.93), (0.175, 1.03), (0.16, 1.05)], 'Marble', W, seg=96, wave=folds, size=(0.98, 0.8, 0.98), c=(0, 0.01, 0.84), smooth=70)
    m.tube([up @ Vector(p) for p in ((0.17, -0.02, 1.02), (0.05, -0.15, 1.18), (-0.1, -0.13, 1.38), (-0.17, 0.0, 1.5), (-0.13, 0.13, 1.35), (0.05, 0.15, 1.12), (0.18, 0.05, 1.0))], [0.05, 0.065, 0.06, 0.055, 0.06, 0.065, 0.05], 'Marble', W, seg=10, flat=0.5, smooth_path=4)
    # What she's holding up.
    m.ball(tuple(up @ Vector((0.27, -0.16, 2.0))), 0.075, 'Gold', GOLD, seg=18)
    return m


def Bust():
    m = Model('Bust')
    m.box((0, 0, 0.05), (0.62, 0.62, 0.1), 'Marble', '#2d3a36', 0.012); m.box((0, 0, 0.6), (0.44, 0.44, 1.0), 'Marble', '#3a4b46', 0.015); m.box((0, 0, 1.13), (0.56, 0.56, 0.07), 'Marble', '#2d3a36', 0.012)
    m.lathe([(0.12, 1.16), (0.11, 1.19), (0.07, 1.22), (0.075, 1.27)], 'Marble', '#e6e2d8', seg=24)
    s = 1.0
    o = Vector((0, 0, 1.2))
    p = lambda x, y, z: tuple(o + Vector((x, y, z)))
    m.blob([(p(0, 0, 0.14), (0.2, 0.11, 0.1)), (p(-0.17, 0.01, 0.17), 0.075), (p(0.17, 0.01, 0.17), 0.075), (p(0, 0.01, 0.2), p(0, 0, 0.36), 0.062, 0.055), (p(0, 0, 0.47), (0.082, 0.098, 0.12)), (p(0, 0.03, 0.52), (0.092, 0.1, 0.09)),
            (p(0, -0.1, 0.46), p(0, -0.108, 0.435), 0.012, 0.02), (p(0, -0.07, 0.385), (0.045, 0.045, 0.03)), (p(0, -0.088, 0.41), (0.03, 0.012, 0.008)), (p(-0.035, -0.082, 0.5), (0.028, 0.016, 0.01)), (p(0.035, -0.082, 0.5), (0.028, 0.016, 0.01)),
            (p(-0.085, 0.01, 0.465), (0.012, 0.022, 0.03)), (p(0.085, 0.01, 0.465), (0.012, 0.022, 0.03))] + [(p(math.sin(a) * 0.08, 0.02 - math.cos(a) * 0.09, 0.565 + 0.02 * math.sin(a * 5)), 0.03) for a in (i * 0.52 for i in range(12))]
           + [(p(-0.05 + 0.02 * i, -0.078, 0.37 - 0.02 * (i % 2)), 0.026) for i in range(6)], 'Marble', '#efece4', 0.009, 3, 4000)
    m.box((0, -0.226, 0.8), (0.24, 0.012, 0.09), 'Metal', BRASS, 0.004)
    return m


def Sarcophagus():
    """2.7 long, 1.24 wide; the head is at -x."""
    m = Model('Sarcophagus')
    m.box((0, 0, 0.14), (2.7, 1.24, 0.28), 'Stone', SAND, 0.02); m.box((0, 0, 0.3), (2.62, 1.16, 0.05), 'Stone', shade(SAND, 0.8), 0.01)
    def shape(k, z):
        out = []
        for i in range(40):
            a = i * 2 * math.pi / 40
            x, y = math.cos(a) * 1.18, math.sin(a)
            w = 0.4 + 0.1 * math.exp(-((x + 0.55) / 0.3) ** 2) - 0.1 * max(0, x) - 0.12 * max(0, -x - 0.8) / 0.4
            out.append((x * k, max(-1, min(1, y * 1.5)) * w * k))
        return out
    m.slab(shape(1, 0), 0.32, 'Gold', '#caa24a', move(0, 0, 0.32), 0.03)
    m.slab(shape(1.03, 0), 0.05, 'Paint', '#14407a', move(0, 0, 0.62), 0.015)
    m.blob([((-0.86, 0, 0.72), (0.2, 0.2, 0.2)), ((-0.42, 0, 0.66), (0.42, 0.43, 0.22)), ((0.25, 0, 0.62), (0.75, 0.33, 0.2)), ((0.98, 0, 0.72), (0.12, 0.2, 0.2))], 'Gold', '#e3b34f', 0.025, 8, 4000)
    for i in range(9):  # painted bands
        x = -0.12 + i * 0.125
        w = 0.335 - 0.012 * i
        m.tube([(x, -w, 0.68), (x, -w * 0.72, 0.785 - i * 0.004), (x, 0, 0.838 - i * 0.004), (x, w * 0.72, 0.785 - i * 0.004), (x, w, 0.68)], 0.014, 'Paint', ('#14407a', '#a5281d', '#0f6a5a')[i % 3], seg=6, smooth_path=4)
    # Headdress stripes, face, crossed arms with crook and flail.
    for s in (-1, 1):
        for i in range(5):
            m.tube([(-1.0 + i * 0.05, s * (0.13 + 0.02 * i), 0.89 - 0.02 * i), (-0.82 + i * 0.05, s * (0.2 + 0.018 * i), 0.8 - 0.012 * i), (-0.62 + i * 0.03, s * (0.24 + 0.012 * i), 0.72)], 0.013, 'Paint', '#14407a', seg=6, smooth_path=3)
        m.ball((-0.885, s * 0.055, 0.905), (0.012, 0.026, 0.01), 'Paint', INK, seg=10)
        m.tube([(-0.35, s * 0.34, 0.8), (-0.3, s * 0.1, 0.9), (-0.42, -s * 0.1, 0.915)], [0.05, 0.045, 0.035], 'Gold', GOLD, seg=8, smooth_path=3)
        m.tube([(-0.2, -s * 0.06, 0.92), (-0.55, -s * 0.16, 0.915), (-0.62, -s * 0.13, 0.91)], 0.014, 'Paint', '#a5281d', seg=6)
    m.ball((-0.9, 0, 0.925), (0.03, 0.018, 0.02), 'Gold', GOLD, seg=10); m.tube([(-0.72, 0, 0.87), (-0.58, 0, 0.9)], [0.02, 0.03], 'Paint', '#14407a', seg=8)
    for i in range(12):
        for s in (-1, 1):
            m.box((-1.1 + i * 0.2, s * 0.583, 0.17), (0.09, 0.01, 0.13), 'Paint', ('#14407a', '#a5281d', '#0f6a5a')[i % 3], 0.003)
    return m


def Anubis():
    m = Model('Anubis')
    m.box((0, 0, 0.2), (1.0, 1.1, 0.4), 'Stone', SAND, 0.02); m.box((0, 0, 0.42), (0.9, 1.0, 0.05), 'Gold', '#caa24a', 0.01)
    K = '#1d1f24'
    # Seated on a block throne, hands on knees.
    m.box((0, 0.2, 0.72), (0.52, 0.5, 0.58), 'Stone', '#54483a', 0.015); m.box((0, 0.42, 1.06), (0.52, 0.08, 0.3), 'Stone', '#54483a', 0.015)
    p = [((0, 0.17, 1.12), (0.16, 0.12, 0.18)), ((0, 0.16, 1.42), (0.24, 0.14, 0.2)), ((0, 0.16, 1.5), (0, 0.14, 1.75), 0.075, 0.07), ((0, 0.12, 1.88), (0.1, 0.12, 0.11)), ((0, 0.08, 1.87), (0, -0.2, 1.8), 0.07, 0.035), ((0, -0.2, 1.8), 0.036)]
    for s in (-1, 1):
        p += [((s * 0.28, 0.16, 1.52), (s * 0.31, 0.12, 1.2), 0.075, 0.055), ((s * 0.31, 0.12, 1.2), (s * 0.16, -0.16, 1.1), 0.052, 0.04), ((s * 0.16, -0.18, 1.09), (0.05, 0.07, 0.03)), ((s * 0.13, 0.12, 1.02), (s * 0.13, -0.22, 1.0), 0.1, 0.085), ((s * 0.13, -0.24, 0.99), (s * 0.13, -0.2, 0.5), 0.08, 0.055), ((s * 0.13, -0.2, 0.49), (s * 0.13, -0.38, 0.47), 0.05, 0.04),
              ((s * 0.06, 0.15, 1.97), (s * 0.1, 0.16, 2.24), 0.045, 0.012)]
    m.blob(p, 'Marble', K, 0.018, 4, 4000)
    m.lathe([(0.2, 0), (0.25, 0.03), (0.22, 0.09), (0.12, 0.13)], 'Gold', GOLD, (0, 0.15, 1.55), seg=28, size=(1, 0.75, 1))
    for i in range(7):
        m.box((0, -0.11 - 0.0 * i, 0.98 - 0.045 * i), (0.14, 0.02, 0.03), 'Gold' if i % 2 else 'Paint', GOLD if i % 2 else '#14407a', 0.004)
    for s in (-1, 1):
        m.ball((s * 0.062, 0.028, 1.905), (0.012, 0.022, 0.01), 'Glow', '#ffb84a', seg=8)
        m.ring((s * 0.31, 0.13, 1.28), 0.062, 0.014, 'Gold', GOLD, seg=16)
    return m


def Obelisk():
    m = Model('Obelisk')
    m.box((0, 0, 0.15), (0.94, 0.94, 0.3), 'Stone', shade(SAND, 0.85), 0.02)
    m.cyl((0, 0, 1.75), 0.44, 2.9, 'Stone', SAND, r2=0.3, seg=4, rot=(0, 0, 45), smooth=1); m.cyl((0, 0, 3.38), 0.3, 0.36, 'Gold', GOLD, r2=0.001, seg=4, rot=(0, 0, 45), smooth=1)
    r = random.Random(11)
    for k in range(4):
        T = turn(z=90 * k)
        for i in range(9):
            z = 0.55 + i * 0.29
            y = -(0.44 + (0.3 - 0.44) * (z - 0.3) / 2.9) * math.cos(math.pi / 4) - 0.004
            glyph(m, T @ at((0, y, z), (2.8, 0, 0)), r.randrange(8), 0.13, shade(SAND, 0.42))
    return m


def glyph(m, M, kind, s, col, mat='Paint'):
    """A made-up hieroglyph, `s` tall, on a surface that looks along -y."""
    P = lambda x, z: M @ Vector((x * s, 0, z * s))
    L = lambda *q, r=0.05: m.tube([P(*a) for a in q], r * s, mat, col, seg=3, caps=False, smooth=60)
    if kind == 0: L((-0.6, 0.1), (0, 0.35), (0.6, 0.1), (0, -0.15), (-0.6, 0.1)); m.ball(tuple(P(0, 0.1)), 0.1 * s, mat, col, seg=6); L((0, -0.15), (-0.15, -0.5)); L((0.1, -0.12), (0.45, -0.4))
    elif kind == 1: L((0, -0.5), (0, 0.1)); L((-0.35, 0.02), (0.35, 0.02)); L((0, 0.1), (-0.17, 0.3), (0, 0.5), (0.17, 0.3), (0, 0.1))
    elif kind == 2:
        for z in (-0.3, 0, 0.3): L((-0.6, z), (-0.4, z + 0.12), (-0.2, z), (0, z + 0.12), (0.2, z), (0.4, z + 0.12), (0.6, z))
    elif kind == 3: L((-0.4, -0.45), (-0.1, -0.1), (-0.15, 0.3), (0.05, 0.45), (0.25, 0.35), (0.1, 0.1), (0.35, -0.2), (0.6, -0.3), (0.1, -0.35), (-0.05, -0.5))
    elif kind == 4: L((-0.4, -0.3), (0.4, -0.3), (0.4, 0.3), (-0.4, 0.3), (-0.4, -0.3)); L((0, -0.3), (0, 0.3))
    elif kind == 5: m.ball(tuple(P(0, 0)), (0.3 * s, 0.05 * s, 0.3 * s), mat, col, seg=10); L((-0.5, -0.45), (0.5, -0.45))
    elif kind == 6: L((-0.5, -0.4), (-0.3, 0.4), (0, -0.1), (0.3, 0.4), (0.5, -0.4))
    else: L((-0.5, 0.0), (-0.2, 0.25), (0.2, 0.2), (0.5, 0.45)); L((-0.3, -0.4), (0.3, -0.4)); L((0, -0.4), (0, 0.2))


def Stele():
    """A carved slab, 2.2 wide."""
    m = Model('Stele')
    m.box((0, 0, 0.12), (2.2, 0.6, 0.24), 'Stone', shade(SAND, 0.7), 0.02)
    top = [(-1.0, 0.0), (1.0, 0.0), (1.0, 1.75)] + [(math.cos(a) * 1.0, 1.75 + math.sin(a) * 0.6) for a in (i * math.pi / 14 for i in range(1, 14))] + [(-1.0, 1.75)]
    m.slab(top, 0.26, 'Stone', SAND, at((0, 0.13, 0.24), (90, 0, 0)), 0.02)
    r = random.Random(2)
    for side in (0, 180):
        T = turn(z=side)
        for row in range(6):
            for i in range(8):
                glyph(m, T @ move(-0.8 + i * 0.228, -0.134, 0.5 + row * 0.25), r.randrange(8), 0.16, '#6b4a26' if row % 2 else '#254a6b')
        m.ball(tuple(T @ Vector((0, -0.13, 2.22))), (0.18, 0.02, 0.18), 'Gold', GOLD, seg=20)
        for s in (-1, 1):
            for k in range(4):
                m.tube([T @ Vector((s * 0.18, -0.135, 2.2 - k * 0.03)), T @ Vector((s * 0.5, -0.135, 2.26 - k * 0.06)), T @ Vector((s * (0.82 - k * 0.07), -0.135, 2.14 - k * 0.07))], 0.016, 'Paint', '#254a6b', seg=5, smooth_path=3)
    return m


# ---------------------------------------------------------------- arms and armour

def Armour():
    """A suit of plate with a halberd."""
    m = Model('Armour')
    P, D = '#c3c8d0', '#7f858e'
    m.box((0, 0, 0.07), (0.86, 0.86, 0.14), 'Wood', WALNUT, 0.015)
    z = 0.14
    for s in (-1, 1):
        x = s * 0.12
        m.blob([((x, 0.02, z + 0.05), (x, -0.16, z + 0.035), 0.05, 0.035)], 'Metal', P, 0.014, 3, 500)
        for k in range(4):
            m.box((x, -0.05 - 0.035 * k, z + 0.085 - 0.014 * k), (0.1 - 0.008 * k, 0.04, 0.012), 'Metal', D, 0.004, rot=(20, 0, 0))
        m.lathe([(0.052, 0), (0.05, 0.05), (0.07, 0.24), (0.058, 0.4)], 'Metal', P, (x, 0.02, z + 0.08), seg=20)
        m.ball((x, -0.005, z + 0.53), (0.066, 0.075, 0.075), 'Metal', P, seg=16); m.slab([(-0.05, -0.05), (0.05, -0.05), (0.09, 0), (0.05, 0.05), (-0.05, 0.05)], 0.012, 'Metal', D, at((x, -0.075, z + 0.53), (90, 0, 0)), 0.003)
        m.lathe([(0.062, 0), (0.09, 0.2), (0.1, 0.34)], 'Metal', P, (x, 0.01, z + 0.56), seg=20)
        # Arms.
        X = s * 0.27
        m.lathe([(0.12, 0), (0.115, 0.05), (0.08, 0.1), (0.02, 0.13)], 'Metal', P, (X - s * 0.02, 0.0, z + 1.36), seg=20, rot=(0, s * 18, 0))
        for k in range(3):
            m.lathe([(0.088 - 0.006 * k, 0), (0.095 - 0.006 * k, 0.035)], 'Metal', D, (X + s * 0.01, 0, z + 1.32 - 0.045 * k), seg=18, rot=(0, s * 12, 0))
        if s > 0:
            el, ha = (X + 0.03, 0.03, z + 1.02), (X - 0.02, -0.16, z + 0.86)
        else:
            el, ha = (X - 0.04, -0.02, z + 1.04), (X - 0.02, -0.24, z + 1.18)
        m.tube([(X, 0, z + 1.28), el], [0.055, 0.05], 'Metal', P, seg=14); m.ball(el, 0.06, 'Metal', P, seg=14); m.tube([el, ha], [0.048, 0.04], 'Metal', P, seg=14)
        m.ball(ha, (0.05, 0.055, 0.05), 'Metal', D, seg=12); m.lathe([(0.045, 0), (0.07, 0.08)], 'Metal', P, tuple((Vector(el) * 0.35 + Vector(ha) * 0.65)), seg=14, rot=[math.degrees(a) for a in (Vector(el) - Vector(ha)).to_track_quat('Z', 'Y').to_euler()])
    m.lathe([(0.24, 0), (0.22, 0.1), (0.16, 0.2), (0.155, 0.24), (0.2, 0.42), (0.21, 0.52), (0.17, 0.62), (0.09, 0.66)], 'Metal', P, (0, 0, z + 0.82), seg=36, size=(1, 0.78, 1), wave=lambda a, t: 1 + 0.05 * max(0, math.cos(a + math.pi / 2)) ** 6)
    for k in range(4):
        m.lathe([(0.245 - 0.02 * k, 0), (0.225 - 0.02 * k, 0.05)], 'Metal', D, (0, 0, z + 0.82 + 0.045 * k), seg=36, size=(1, 0.79, 1))
    m.ring((0, 0, z + 1.05), 0.17, 0.012, 'Leather', '#4a2a18', rot=(0, 0, 0))
    m.lathe([(0.09, 0), (0.095, 0.05), (0.115, 0.1), (0.12, 0.2), (0.105, 0.28), (0.06, 0.34), (0.0, 0.365)], 'Metal', P, (0, 0, z + 1.46), seg=28, size=(0.92, 1.08, 1))
    m.box((0, -0.122, z + 1.66), (0.16, 0.03, 0.014), 'Paint', '#050608'); m.slab([(-0.09, -0.06), (0, -0.1), (0.09, -0.06), (0.1, 0.03), (-0.1, 0.03)], 0.03, 'Metal', D, at((0, -0.105, z + 1.6), (90, 0, 0)), 0.006)
    for i in range(5):
        for k in range(3):
            m.ball(((-0.03 + 0.03 * k), -0.142, z + 1.56 + 0.012 * i - 0.02), 0.004, 'Paint', '#050608', seg=5)
    m.tube([(0, 0.02, z + 1.82), (0, 0.09, z + 1.95), (0, 0.2, z + 1.86), (0, 0.24, z + 1.66)], [0.02, 0.05, 0.055, 0.02], 'Fabric', '#9c1c22', seg=8, smooth_path=4)
    hx = -0.31
    m.cyl((hx, -0.26, 1.35), 0.017, 2.5, 'Wood', '#4b2c1a', seg=10)
    m.slab([(0, -0.1), (0.2, -0.17), (0.25, 0), (0.2, 0.17), (0, 0.1)], 0.012, 'Metal', P, at((hx - 0.0, -0.254, 2.35), (90, 0, 180)), 0.004); m.slab([(0, -0.03), (0.14, 0), (0, 0.03)], 0.012, 'Metal', P, at((hx, -0.254, 2.35), (90, 0, 0)), 0.003)
    m.cyl((hx, -0.26, 2.72), 0.026, 0.36, 'Metal', P, r2=0.001, seg=4)
    return m


def sword(kind=0):
    m = Model('Sword')
    L = (0.9, 0.78, 1.05)[kind]
    if kind == 1:  # sabre
        m.tube([(0, 0, 0.14), (0.02, 0, 0.45), (0.07, 0, 0.75), (0.17, 0, 1.0)], [0.026, 0.024, 0.02, 0.003], 'Metal', '#d0d5dc', seg=6, flat=0.2, smooth_path=4)
        m.ring((0.02, 0, 0.07), 0.065, 0.008, 'Gold', GOLD, arc=190, rot=(90, 90, 0))
    else:
        m.slab([(-0.026, 0), (0.026, 0), (0.02, L * 0.92), (0, L), (-0.02, L * 0.92)], 0.008, 'Metal', '#d0d5dc', at((0, 0.004, 0.14), (90, 0, 0)), 0.003)
    m.box((0, 0, 0.13), (0.2, 0.03, 0.022), 'Gold' if kind != 2 else 'Metal', GOLD if kind != 2 else IRON, 0.006); m.cyl((0, 0, 0.06), 0.014, 0.14, 'Leather', '#3a2114', seg=10); m.ball((0, 0, -0.02), 0.024, 'Gold', GOLD, seg=12)
    return m


def shield(kind, col, col2):
    """Hangs on a wall, looking along -y."""
    m = Model('Shield')
    if kind == 0:
        m.lathe([(0.34, 0), (0.34, 0.02), (0.3, 0.04), (0.12, 0.09), (0.1, 0.13), (0, 0.17)], 'Paint', col, seg=32, rot=(90, 0, 0)); m.ring((0, 0, 0), 0.34, 0.02, 'Metal', STEEL, rot=(90, 0, 0), seg=32)
        m.lathe([(0.1, 0), (0.09, 0.05), (0, 0.09)], 'Metal', STEEL, (0, -0.085, 0), seg=20, rot=(90, 0, 0))
    else:
        out = [(-0.3, 0.36), (-0.3, 0.0), (-0.2, -0.24), (0, -0.42), (0.2, -0.24), (0.3, 0.0), (0.3, 0.36)]
        m.slab(out, 0.04, 'Metal', STEEL, at((0, 0, 0), (90, 0, 0)), 0.01); m.slab([(x * 0.88, y * 0.88) for x, y in out], 0.03, 'Paint', col, at((0, -0.02, 0), (90, 0, 0)), 0.008)
        m.box((0, -0.05, -0.02), (0.07, 0.012, 0.62), 'Paint', col2, 0.002); m.box((0, -0.05, 0.12), (0.5, 0.012, 0.07), 'Paint', col2, 0.002)
    return m


def Rack():
    """A free-standing rack of weapons, 4.6 long, the same from both sides."""
    m = Model('Rack')
    m.box((0, 0, 0.08), (4.6, 0.6, 0.16), 'Wood', WALNUT, 0.015); m.box((0, 0, 1.36), (4.5, 0.1, 2.4), 'Wood', '#3d241a', 0.012); m.box((0, 0, 2.56), (4.6, 0.2, 0.09), 'Wood', WALNUT, 0.015)
    for x in (-2.25, 2.25):
        m.box((x, 0, 1.36), (0.12, 0.2, 2.44), 'Wood', WALNUT, 0.012)
    for side in (0, 180):
        T = turn(z=side)
        for i, k in enumerate((0, 2, 1, 0, 1, 2)):
            m.merge(sword(k), T @ at((-1.95 + i * 0.32, -0.08, 0.95), (0, 0, 0)))
        m.box(tuple(T @ Vector((-1.15, -0.09, 1.02))), (1.95, 0.08, 0.05), 'Wood', WALNUT, 0.01)
        m.merge(shield(1, '#8c1d22', '#e2b548'), T @ at((0.45, -0.07, 1.75), size=1.15)); m.merge(shield(0, '#1d3f7a', '#e2b548'), T @ at((1.25, -0.07, 1.3), size=1.1)); m.merge(shield(1, '#1f5b3a', '#e9e5dc'), T @ at((1.85, -0.07, 1.95)))
        for a in (-38, 38):
            m.merge(sword(2), T @ at((0.45 + (0.42 if a > 0 else -0.42), -0.12, 0.55), (0, -a, 0), 0.9))
    return m


def Cannon():
    """Points along -y; 1.5 x 2.2."""
    m = Model('Cannon')
    m.lathe([(0.0, -0.95), (0.05, -0.93), (0.06, -0.86), (0.035, -0.82), (0.2, -0.78), (0.215, -0.7), (0.19, -0.62), (0.175, 0.0), (0.185, 0.03), (0.165, 0.06), (0.125, 0.85), (0.13, 0.92), (0.165, 0.97), (0.165, 1.02), (0.08, 1.02), (0.075, 0.5)], 'Metal', '#8a6a34', (0, 0.05, 0.82), seg=32, rot=(84, 0, 0))
    m.cyl((0, 0.05, 0.82), 0.06, 0.62, 'Metal', '#8a6a34', rot=(0, 90, 0), seg=16)
    for s in (-1, 1):
        m.slab([(-0.95, 0.22), (0.35, 0.5), (0.45, 0.72), (0.2, 0.8), (-0.05, 0.62), (-0.95, 0.36)], 0.09, 'Wood', '#6e4426', Matrix(((0, 0, 1, s * 0.25 - 0.045), (-1, 0, 0, 0.1), (0, 1, 0, 0), (0, 0, 0, 1))), 0.012)
        x = s * 0.55
        m.ring((x, 0, 0.55), 0.49, 0.045, 'Wood', '#6e4426', rot=(0, 90, 0), seg=36); m.ring((x, 0, 0.55), 0.53, 0.02, 'Metal', IRON, rot=(0, 90, 0), seg=36)
        m.cyl((x, 0, 0.55), 0.1, 0.2, 'Wood', '#57341c', rot=(0, 90, 0), seg=16, bevel=0.015)
        for i in range(12):
            a = i * math.pi / 6
            m.tube([(x, math.cos(a) * 0.08, 0.55 + math.sin(a) * 0.08), (x, math.cos(a) * 0.46, 0.55 + math.sin(a) * 0.46)], [0.026, 0.02], 'Wood', '#6e4426', seg=8)
    m.cyl((0, 0, 0.55), 0.045, 1.25, 'Metal', IRON, rot=(0, 90, 0), seg=12)
    for i, (x, y, z) in enumerate(((-0.13, 0, 0), (0.13, 0, 0), (0, 0, 0.21))):
        m.ball((x, -0.85, 0.13 + z), 0.125, 'Metal', IRON, seg=16)
    m.box((0, -0.85, 0.015), (0.6, 0.35, 0.03), 'Wood', WALNUT, 0.006)
    return m


# ---------------------------------------------------------------- the loading bay

def crate(m, c, s, r=0, label=None):
    M = at(c, (0, 0, r))
    old = m.place
    m.place = old @ M
    x, y, z = s
    m.box((0, 0, z / 2), (x - 0.06, y - 0.06, z - 0.06), 'Wood', '#a07a4a')
    t = 0.09
    for k, (w, d) in ((0, (x, y)), (90, (y, x))):
        for side in (-1, 1):
            T = turn(z=k)
            for zz in (t / 2, z - t / 2):
                m.box(tuple(T @ Vector((0, side * (d / 2 - 0.015), zz))), (w, 0.03, t), 'Wood', '#b98f58', rot=(0, 0, k))
            for xx in (-1, 1):
                m.box(tuple(T @ Vector((xx * (w / 2 - t / 2), side * (d / 2 - 0.015), z / 2))), (t, 0.034, z), 'Wood', '#b98f58', rot=(0, 0, k))
            L = math.hypot(w - 2 * t, z - 2 * t)
            m.box(tuple(T @ Vector((0, side * (d / 2 - 0.02), z / 2))), (L, 0.022, t * 0.9), 'Wood', '#ad8450', rot=(0, math.degrees(math.atan2(z - 2 * t, w - 2 * t)) * side, k))
    if label:
        m.text(label, (0, -y / 2 - 0.002, z * 0.76), 0.13, 'Paint', '#7a1b14', 0.002)
    m.place = old


def Crate():
    m = Model('Crate')
    crate(m, (0, 0, 0), (1.5, 1.5, 1.35), 0, 'FRAGILE')
    return m


def Crates():
    m = Model('Crates')
    crate(m, (-0.5, -0.45, 0), (1.35, 1.4, 1.25), 0, 'FRAGILE'); crate(m, (0.72, -0.5, 0), (0.92, 1.3, 0.95)); crate(m, (0.35, 0.72, 0), (1.6, 0.92, 1.1), 0); crate(m, (-0.8, 0.76, 0), (0.7, 0.8, 0.8))
    crate(m, (-0.25, 0.0, 1.25), (1.1, 1.0, 1.02), 14, 'THIS WAY UP')
    return m


def Shelf():
    """Steel shelving with boxes, 4.4 x 1."""
    m = Model('Shelf')
    for x in (-2.15, 0, 2.15):
        for y in (-0.45, 0.45):
            m.box((x, y, 1.35), (0.06, 0.06, 2.7), 'Metal', '#2f6fb0', 0.006)
    r = random.Random(8)
    for z in (0.25, 1.1, 1.95):
        m.box((0, 0, z), (4.36, 0.96, 0.04), 'Metal', STEEL, 0.006)
        for y in (-0.46, 0.46):
            m.box((0, y, z), (4.36, 0.04, 0.1), 'Metal', '#d9642a', 0.006)
        x = -2.0
        while x < 1.75:
            w, h, d = r.uniform(0.28, 0.6), r.uniform(0.25, 0.55), r.uniform(0.4, 0.75)
            if r.random() < 0.85 and x + w < 2.05:
                c = ('#b08a5a', '#a37c4d', '#c2a06e', '#5a6a5e')[r.randrange(4)]
                m.box((x + w / 2, r.uniform(-0.06, 0.06), z + 0.02 + h / 2), (w, d, h), 'Paint', c, 0.006, rot=(0, 0, r.uniform(-5, 5)))
                m.box((x + w / 2, 0, z + 0.022 + h), (0.05, d, 0.003), 'Paint', '#d9c9a3')
            x += w + r.uniform(0.04, 0.14)
    return m


def Forklift():
    """2.5 long (forks towards +x), 1.3 wide."""
    m = Model('Forklift')
    Y = '#e8a21c'
    m.box((-0.45, 0, 0.5), (1.35, 1.0, 0.55), 'Paint', Y, 0.07, 3); m.box((-0.98, 0, 0.78), (0.42, 1.04, 0.62), 'Paint', '#2b2e33', 0.08, 3); m.box((-0.45, 0, 0.21), (1.5, 0.8, 0.12), 'Paint', INK, 0.02)
    m.box((-0.48, 0, 0.84), (0.48, 0.52, 0.12), 'Leather', INK, 0.04, 3); m.box((-0.72, 0, 1.08), (0.12, 0.5, 0.42), 'Leather', INK, 0.04, 3, rot=(0, -10, 0))
    m.tube([(0.12, 0, 0.8), (0.0, 0, 1.08)], 0.025, 'Paint', INK); m.ring((-0.02, 0, 1.12), 0.16, 0.018, 'Leather', INK, rot=(0, -28, 0))
    for y in (-0.46, 0.46):
        m.tube([(0.2, y, 0.7), (0.1, y, 1.98), (-0.72, y, 2.02), (-0.92, y, 1.0)], 0.03, 'Paint', INK, seg=8)
    for x in (0.05, -0.25, -0.55):
        m.tube([(x, -0.46, 1.99), (x, 0.46, 1.99)], 0.02, 'Paint', INK, seg=8)
    for x, r in ((0.22, 0.27), (-0.9, 0.22)):
        for y in (-0.47, 0.47):
            m.cyl((x, y, r), r, 0.2, 'Leather', '#1a1b1e', rot=(90, 0, 0), seg=28, bevel=0.03); m.cyl((x, y * 1.13, r), r * 0.55, 0.1, 'Paint', Y, rot=(90, 0, 0), seg=20, bevel=0.01)
    for y in (-0.3, 0.3):
        m.box((0.46, y, 1.05), (0.09, 0.08, 2.0), 'Metal', '#5b5f66', 0.01); m.box((0.88, y * 0.8, 0.1), (0.75, 0.12, 0.04), 'Metal', '#5b5f66', 0.01); m.box((0.53, y * 0.8, 0.35), (0.05, 0.12, 0.54), 'Metal', '#5b5f66', 0.01)
    for z in (0.3, 0.55, 2.0):
        m.box((0.5, 0, z), (0.06, 0.72, 0.08), 'Metal', '#5b5f66', 0.01)
    m.cyl((-0.3, 0.0, 2.07), 0.05, 0.1, 'Glow', '#ff9a1f', seg=12)
    return m


# ---------------------------------------------------------------- the loot

def Vase():
    m = Model('Vase')
    m.lathe([(0.09, 0), (0.095, 0.02), (0.08, 0.04), (0.13, 0.12), (0.185, 0.24), (0.19, 0.32), (0.15, 0.42), (0.075, 0.49), (0.06, 0.53), (0.085, 0.58), (0.09, 0.6), (0.075, 0.6), (0.05, 0.53)], 'Jewel', '#eef1f4', seg=40)
    B = '#1c3f9c'
    for z, r in ((0.05, 0.088), (0.43, 0.146), (0.485, 0.082), (0.575, 0.086)):
        m.ring((0, 0, z), r, 0.006, 'Jewel', B, seg=36, sides=6)
    prof = lambda z: 0.19 * math.sin(math.pi * min(1, max(0, (z + 0.06) / 0.62))) ** 0.62 + 0.004
    for k in range(3):  # a dragon, near enough
        a0 = k * 2.09
        pts = []
        for i in range(26):
            t = i / 25
            z, a = 0.13 + 0.24 * t + 0.03 * math.sin(t * 14), a0 + 1.9 * t + 0.25 * math.sin(t * 9)
            r = 0.105 + 0.088 * math.sin(math.pi * min(1, (z - 0.04) / 0.5)) ** 0.9
            pts.append((math.cos(a) * r, math.sin(a) * r, z))
        m.tube(pts, [0.004 + 0.009 * math.sin(math.pi * i / 25) for i in range(26)], 'Jewel', B, seg=6)
    return m


def Painting():
    m = Model('Painting')
    m.merge(picture(6, 0.52, 0.52, '#e0b050'), at((0, 0.02, 0.4), (-8, 0, 0), 0.86))
    for x in (-0.14, 0.14):
        m.tube([(x, -0.06, 0.02), (x, 0.0, 0.1), (x, 0.09, 0.42)], 0.012, 'Wood', WALNUT, seg=6)
    m.tube([(0, 0.07, 0.34), (0, 0.26, 0.01)], 0.011, 'Wood', WALNUT, seg=6); m.box((0, -0.05, 0.05), (0.42, 0.05, 0.02), 'Wood', WALNUT, 0.004)
    return m


def Idol():
    m = Model('Idol')
    G = '#ffc040'
    m.box((0, 0, 0.035), (0.3, 0.26, 0.07), 'Marble', BASALT, 0.01)
    s = [((0, 0.02, 0.17), (0.095, 0.085, 0.1)), ((0, 0.015, 0.29), (0.075, 0.065, 0.09)), ((0, 0.0, 0.42), (0.1, 0.085, 0.095)), ((0, -0.085, 0.405), (0.024, 0.03, 0.03)), ((0, -0.075, 0.37), (0.05, 0.02, 0.012))]
    for k in (-1, 1):
        s += [((k * 0.08, 0.01, 0.31), (k * 0.125, -0.03, 0.21), 0.03, 0.026), ((k * 0.125, -0.03, 0.21), (k * 0.045, -0.085, 0.2), 0.026, 0.022), ((k * 0.08, 0, 0.1), (k * 0.1, -0.09, 0.14), 0.045, 0.036), ((k * 0.1, -0.09, 0.14), (k * 0.07, -0.1, 0.075), 0.034, 0.03), ((k * 0.1, 0.01, 0.42), (0.02, 0.03, 0.045))]
    m.blob(s, 'Gold', G, 0.0085, 3, 6000)
    m.lathe([(0.09, 0), (0.12, 0.04), (0.115, 0.06), (0.06, 0.07), (0.045, 0.12), (0, 0.14)], 'Gold', G, (0, 0.01, 0.475), seg=24, wave=lambda a, t: 1 + 0.1 * math.cos(a * 8) if t < 0.6 else 1)
    for k in (-1, 1):
        m.ball((k * 0.038, -0.075, 0.437), (0.02, 0.014, 0.015), 'Jewel', '#1fd58a', seg=12)
    return m


def Star():
    """The Star of Meridian: a big cut diamond on a gold sunburst."""
    m = Model('Star')
    n = 16
    r = lambda k, z: [(k, z)]
    m.lathe([(0.0, 0.0), (0.155, 0.17), (0.155, 0.185), (0.115, 0.25), (0.095, 0.262)], 'Jewel', '#cfeaff', (0, 0, 0.2), seg=n, smooth=1, part='Gem')
    m.lathe([(0.0, 0.0), (0.1, 0.11), (0.1, 0.125), (0.06, 0.17)], 'Glow', '#8fd0ff', (0, 0, 0.245), seg=8, smooth=1, part='Core')
    m.lathe([(0.12, 0), (0.125, 0.02), (0.08, 0.04), (0.035, 0.08), (0.04, 0.13), (0.07, 0.18)], 'Gold', GOLD, seg=28)
    for i in range(12):
        a = i * math.pi / 6
        L = 0.3 if i % 3 == 0 else 0.22
        d = Vector((math.cos(a), 0, math.sin(a)))
        m.tube([Vector((0, 0.05, 0.36)) + d * 0.14, Vector((0, 0.05, 0.36)) + d * L], [0.018, 0.002], 'Gold', GOLD, seg=5)
    m.ring((0, 0.05, 0.36), 0.165, 0.014, 'Gold', GOLD, rot=(90, 0, 0), seg=36)
    for k in range(4):
        a = math.pi / 4 + k * math.pi / 2
        m.tube([(math.cos(a) * 0.05, math.sin(a) * 0.05, 0.15), (math.cos(a) * 0.13, math.sin(a) * 0.13, 0.3), (math.cos(a) * 0.155, math.sin(a) * 0.155, 0.39)], 0.008, 'Gold', GOLD, seg=6, smooth_path=2)
    return m


def Crown():
    m = Model('Crown')
    m.lathe([(0.2, 0), (0.215, 0.05), (0.22, 0.1), (0.05, 0.12), (0, 0.12)], 'Fabric', '#6b1020', (0, 0, 0.02), seg=24)
    z = 0.12
    m.lathe([(0.15, 0), (0.155, 0.0), (0.158, 0.07), (0.15, 0.07)], 'Gold', GOLD, (0, 0, z), seg=48)
    for zz in (0.004, 0.066):
        m.ring((0, 0, z + zz), 0.156, 0.009, 'Gold', GOLD, seg=48)
    m.blob([((0, 0, z + 0.11), (0.125, 0.125, 0.11))], 'Fabric', '#7a1024', 0.02, 4, 900)
    C = ('#e01f3c', '#1fa85a', '#2f5fe0')
    for i in range(8):
        a = i * math.pi / 4
        d = Vector((math.cos(a), math.sin(a), 0))
        m.ball(d * 0.162 + Vector((0, 0, z + 0.035)), (0.018, 0.018, 0.022), 'Jewel', C[i % 3], seg=8, smooth=1)
        p = [d * 0.157 + Vector((0, 0, z + 0.07)), d * 0.165 + Vector((0, 0, z + 0.13))]
        m.tube(p, [0.022, 0.006], 'Gold', GOLD, seg=8)
        m.ball(p[1] + Vector((0, 0, 0.012)), 0.014, 'Jewel', '#f4f4ff', seg=10)
        if i % 2 == 0:
            m.tube([d * 0.16 + Vector((0, 0, z + 0.07)), d * 0.15 + Vector((0, 0, z + 0.2)), d * 0.07 + Vector((0, 0, z + 0.265)), Vector((0, 0, z + 0.25))], 0.011, 'Gold', GOLD, seg=8, smooth_path=4)
    m.ball((0, 0, z + 0.275), 0.028, 'Gold', GOLD, seg=14); m.box((0, 0, z + 0.335), (0.012, 0.012, 0.07), 'Gold', GOLD, 0.002); m.box((0, 0, z + 0.34), (0.045, 0.012, 0.012), 'Gold', GOLD, 0.002)
    return m


def Mask():
    """The pharaoh's death mask."""
    m = Model('Mask')
    G, L = '#ffc445', '#1b3f9a'
    m.box((0, 0.02, 0.03), (0.36, 0.26, 0.06), 'Marble', BASALT, 0.01)
    M = move(0, 0, 0.06)
    m.blob([((0, 0, 0.3), (0.095, 0.095, 0.125)), ((0, -0.03, 0.2), (0.05, 0.055, 0.04)), ((0, -0.093, 0.295), (0, -0.112, 0.265), 0.011, 0.018), ((0, -0.095, 0.226), (0.032, 0.014, 0.011)), ((-0.04, -0.082, 0.33), (0.034, 0.016, 0.01)), ((0.04, -0.082, 0.33), (0.034, 0.016, 0.01)), ((0, 0.02, 0.12), (0.12, 0.08, 0.1))], 'Gold', G, 0.008, 3, 5000, m=M)
    for i in range(9):  # the striped headdress
        t = i / 8
        for k in (-1, 1):
            m.tube([M @ Vector(p) for p in ((0, 0.03 + 0.03 * t, 0.455 - 0.01 * i), (k * (0.09 + 0.02 * t), -0.01 + 0.03 * t, 0.42 - 0.022 * i), (k * (0.15 + 0.012 * t), 0.015 + 0.02 * t, 0.34 - 0.028 * i), (k * (0.17 - 0.03 * t), 0.02, 0.24 - 0.026 * i))], 0.0135, 'Gold' if i % 2 == 0 else 'Jewel', G if i % 2 == 0 else L, seg=7, smooth_path=4)
    for k in (-1, 1):
        for i in range(7):
            m.ball(M @ Vector((k * 0.105, -0.05 + 0.004 * i, 0.19 - 0.028 * i)), (0.034, 0.03, 0.015), 'Gold' if i % 2 else 'Jewel', G if i % 2 else L, seg=12)
        m.ball(M @ Vector((k * 0.04, -0.093, 0.322)), (0.026, 0.01, 0.012), 'Paint', '#f4f1e8', seg=12); m.ball(M @ Vector((k * 0.04, -0.102, 0.322)), (0.01, 0.005, 0.011), 'Paint', '#0a0a0c', seg=10)
        m.tube([M @ Vector((k * 0.012, -0.095, 0.345)), M @ Vector((k * 0.045, -0.096, 0.358)), M @ Vector((k * 0.085, -0.066, 0.345))], 0.0055, 'Jewel', L, seg=6, smooth_path=3)
    m.tube([M @ Vector((0, -0.085, 0.17)), M @ Vector((0, -0.1, 0.1)), M @ Vector((0, -0.12, 0.035))], [0.012, 0.016, 0.02], 'Jewel', L, seg=10, smooth_path=2)
    m.tube([M @ Vector((0, -0.09, 0.4)), M @ Vector((0, -0.125, 0.43)), M @ Vector((0, -0.12, 0.48)), M @ Vector((0, -0.14, 0.495))], [0.012, 0.018, 0.02, 0.007], 'Gold', G, seg=8, smooth_path=3)
    return m


def Astrolabe():
    m = Model('Astrolabe')
    m.lathe([(0.13, 0), (0.135, 0.02), (0.06, 0.05), (0.025, 0.08), (0.03, 0.12), (0.018, 0.15), (0.018, 0.2)], 'Gold', '#d9a13c', seg=28)
    c = (0, 0, 0.38)
    for rot, r in (((90, 0, 0), 0.2), ((90, 0, 60), 0.185), ((62, 20, 0), 0.17), ((15, 0, 0), 0.155), ((90, 0, 118), 0.14)):
        m.ring(c, r, 0.0075, 'Gold', GOLD, seg=44, rot=rot, sides=6)
    m.ball(c, 0.062, 'Jewel', '#1c55a8', seg=20)
    m.tube([(0, 0, 0.17), (0, 0, 0.6)], 0.006, 'Gold', GOLD, seg=6); m.ball((0, 0, 0.605), 0.014, 'Gold', GOLD, seg=10)
    for i in range(24):
        a = i * math.pi / 12
        m.box((math.cos(a) * 0.2, 0, 0.38 + math.sin(a) * 0.2), (0.018, 0.02, 0.004), 'Gold', '#d9a13c', 0, rot=(0, -math.degrees(a), 0))
    for a, d, s, col in ((0.6, 0.14, 0.018, '#d9462b'), (2.4, 0.155, 0.013, '#e8d9b0'), (4.1, 0.17, 0.02, '#c98b3c')):
        m.ball((math.cos(a) * d, math.sin(a) * d * 0.96, 0.38 - 0.03 * math.sin(a)), s, 'Jewel', col, seg=12)
    return m


def Helmet():
    """A samurai's kabuto, on its stand."""
    m = Model('Helmet')
    m.box((0, 0, 0.02), (0.24, 0.24, 0.04), 'Wood', '#2a1510', 0.008); m.cyl((0, 0, 0.13), 0.025, 0.2, 'Wood', '#2a1510', seg=12)
    R, K = '#8c1418', '#17181c'
    m.lathe([(0.128, 0), (0.132, 0.03), (0.118, 0.09), (0.08, 0.135), (0.03, 0.158), (0, 0.16)], 'Paint', K, (0, 0.01, 0.34), seg=48, wave=lambda a, t: 1 + 0.02 * abs(math.cos(a * 12)), size=(1, 1.14, 1))
    m.ring((0, 0.01, 0.505), 0.022, 0.008, 'Gold', GOLD, seg=16)
    for i in range(5):  # the neck guard, in lames
        r = 0.142 + 0.022 * i
        for k in range(18):
            a0 = math.radians(-20 + 220 * k / 18); a1 = math.radians(-20 + 220 * (k + 1) / 18 + 1)
            am = (a0 + a1) / 2
            m.box((math.cos(am) * r, 0.01 + math.sin(am) * r * 1.1, 0.34 - 0.032 * i), (0.008, 2 * r * math.sin((a1 - a0) / 2) * 1.12, 0.036), 'Paint', R if i % 2 == 0 else K, 0.002, rot=(0, -28, math.degrees(am)))
    m.box((0, -0.16, 0.35), (0.2, 0.075, 0.01), 'Paint', R, 0.004, rot=(18, 0, 0))
    for k in (-1, 1):  # the great horns
        m.tube([(k * 0.02, -0.15, 0.4), (k * 0.09, -0.165, 0.44), (k * 0.17, -0.17, 0.55), (k * 0.19, -0.165, 0.68)], [0.018, 0.026, 0.02, 0.003], 'Gold', GOLD, seg=8, flat=0.3, smooth_path=5)
        m.tube([(k * 0.1, -0.06, 0.32), (k * 0.09, -0.08, 0.22), (0, -0.13, 0.18)], 0.007, 'Fabric', '#b3262d', seg=6, smooth_path=3)
    m.cyl((0, -0.158, 0.405), 0.034, 0.016, 'Gold', GOLD, rot=(80, 0, 0), seg=20)
    m.blob([((0, -0.085, 0.25), (0.088, 0.06, 0.06)), ((0, -0.145, 0.275), (0, -0.155, 0.255), 0.012, 0.019)], 'Paint', R, 0.01, 3, 1200)  # the mask below
    m.box((0, -0.143, 0.228), (0.06, 0.02, 0.012), 'Paint', '#080808', 0.003)
    for k in range(7):
        m.box((-0.024 + 0.008 * k, -0.153, 0.229), (0.005, 0.006, 0.009), 'Paint', '#efe9d6')
    return m


# ---------------------------------------------------------------- the building's own things

def Watcher():
    """A security camera. Part Mount stays on the wall behind it (+y); part Head turns about the origin."""
    m = Model('Watcher')
    m.part = 'Mount'
    m.cyl((0, 0, 0.13), 0.035, 0.12, 'Paint', '#d7dade', seg=16); m.cyl((0, 0, 0.21), 0.09, 0.03, 'Paint', '#d7dade', seg=20, bevel=0.008)
    m.tube([(0, 0, 0.2), (0, 0, 0.55), (0, 0, 1.55)], 0.022, 'Paint', '#b7bbc0', seg=10)
    m.part = 'Head'
    m.box((0, -0.06, 0.01), (0.15, 0.4, 0.14), 'Paint', '#e4e6e9', 0.03, 3); m.box((0, -0.12, 0.085), (0.18, 0.46, 0.014), 'Paint', '#c5c8cd', 0.005)
    m.cyl((0, -0.285, 0.01), 0.058, 0.06, 'Paint', INK, rot=(90, 0, 0), seg=24); m.ball((0, -0.3, 0.01), (0.045, 0.02, 0.045), 'Jewel', '#10131c', seg=16)
    m.ring((0, -0.315, 0.01), 0.052, 0.006, 'Metal', IRON, rot=(90, 0, 0), seg=24)
    m.part = 'Light'
    m.ball((0.052, -0.265, 0.045), 0.013, 'Glow', '#ffffff', seg=10)
    for i in range(8):
        a = i * math.pi / 4
        m.ball((math.cos(a) * 0.03, -0.317, 0.01 + math.sin(a) * 0.03), 0.004, 'Glow', '#ffffff', seg=6)
    return m


def Grille():
    """A steel shutter for a doorway 2.6 wide and 2.7 tall. It hangs from the origin and reaches down."""
    m = Model('Grille')
    W, H = 2.56, 2.68
    for i in range(12):
        m.cyl((-W / 2 + 0.08 + i * (W - 0.16) / 11, 0, -H / 2), 0.021, H, 'Metal', '#8d939b', seg=10)
    for i in range(7):
        m.box((0, 0, -0.12 - i * (H - 0.24) / 6), (W, 0.05, 0.05), 'Metal', '#6b7078', 0.008)
    m.box((0, 0, -H + 0.05), (W, 0.09, 0.1), 'Paint', '#d9a21c', 0.012)
    for i in range(13):
        for s in (-1, 1):
            m.slab([(0, 0), (0.09, 0), (0.17, 0.1), (0.08, 0.1)], 0.003, 'Paint', INK, at((-W / 2 + 0.02 + i * 0.193 if s < 0 else W / 2 - 0.02 - i * 0.193, s * 0.046, -H), (90, 0, 0 if s < 0 else 180)))
    m.part = 'Light'
    for x in (-1.0, 0, 1.0):
        for s in (-1, 1):
            m.box((x, s * 0.05, -H + 0.16), (0.12, 0.012, 0.03), 'Glow', '#ffffff')
    return m


def Emitter():
    """A laser post for one side of a door: beams leave along +x at the heights in Rules.LaserHeights."""
    m = Model('Emitter')
    m.box((0, 0, 1.05), (0.07, 0.12, 2.1), 'Paint', '#2a2d33', 0.012)
    for z in (1.12, 1.5, 1.9):
        m.cyl((0.04, 0, z), 0.03, 0.03, 'Metal', STEEL, rot=(0, 90, 0), seg=16); m.ball((0.056, 0, z), 0.014, 'Glow', '#ff2a22', seg=10)
    return m


def Exit():
    """A way out: double doors 2.4 wide with a push bar, seen from inside (-y side). Part Light is the sign."""
    m = Model('Exit')
    m.box((0, 0.0, 2.52), (2.9, 0.16, 0.16), 'Metal', '#565b63', 0.012)
    for s in (-1, 1):
        m.box((s * 1.36, 0, 1.25), (0.18, 0.16, 2.5), 'Metal', '#565b63', 0.012)
        m.part = 'LeafR' if s < 0 else 'LeafL'
        m.box((s * 0.635, 0, 1.22), (1.25, 0.07, 2.42), 'Paint', '#7d1f22', 0.012); m.box((s * 0.635, -0.04, 1.75), (0.5, 0.012, 0.7), 'Jewel', '#1b2735', 0.004)
        m.box((s * 0.635, -0.04, 0.2), (1.15, 0.012, 0.3), 'Metal', STEEL, 0.003)
        m.box((s * 0.635, -0.1, 1.05), (1.0, 0.045, 0.07), 'Metal', STEEL, 0.012)
        for k in (-1, 1):
            m.box((s * 0.635 + k * 0.48, -0.065, 1.05), (0.06, 0.07, 0.1), 'Metal', IRON, 0.008)
        m.part = 'Body'
    m.box((0, -0.07, 2.82), (0.92, 0.1, 0.34), 'Paint', INK, 0.015)
    m.part = 'Light'
    m.text('EXIT', (0, -0.125, 2.82), 0.3, 'Glow', '#ffffff', 0.004)
    return m


def Beacon():
    """An alarm lamp for a wall, looking along -y. Part Light turns red."""
    m = Model('Beacon')
    m.box((0, -0.03, 0), (0.24, 0.06, 0.24), 'Paint', '#2a2d33', 0.02, 1)
    m.ring((0, -0.065, 0), 0.085, 0.012, 'Metal', STEEL, rot=(90, 0, 0), seg=14, sides=5)
    m.part = 'Light'
    m.ball((0, -0.075, 0), (0.075, 0.08, 0.075), 'Glow', '#ffffff', seg=10)
    return m


# ---------------------------------------------------------------- what the two of them carry

def Cutter():
    """The thief's glass cutter: a suction cup with an arm and a hot tip."""
    m = Model('Cutter')
    m.lathe([(0.05, 0), (0.045, 0.015), (0.02, 0.03), (0.015, 0.06)], 'Leather', '#a31f1f', seg=24, rot=(90, 0, 0), c=(0, 0, 0)); m.cyl((0, -0.09, 0), 0.016, 0.07, 'Metal', STEEL, rot=(90, 0, 0), seg=14)
    m.part = 'Arm'
    m.box((0.05, -0.05, 0), (0.12, 0.016, 0.02), 'Metal', STEEL, 0.004); m.cyl((0.11, -0.025, 0), 0.012, 0.07, 'Metal', IRON, rot=(90, 0, 0), seg=12)
    m.ball((0.11, 0.012, 0), 0.007, 'Glow', '#ffb060', seg=10)
    return m


def Torch():
    """The guard's torch: the beam leaves along -y."""
    m = Model('Torch')
    m.lathe([(0.019, -0.13), (0.021, -0.12), (0.021, 0.05), (0.024, 0.06), (0.036, 0.09), (0.037, 0.12), (0.032, 0.12), (0.028, 0.105)], 'Paint', '#1a1c20', seg=28, rot=(90, 0, 0))
    for i in range(10):
        m.ring((0, 0.1 - i * 0.012, 0), 0.0212, 0.0018, 'Metal', IRON, rot=(90, 0, 0), seg=20, sides=5)
    m.part = 'Light'
    m.cyl((0, -0.108, 0), 0.03, 0.004, 'Glow', '#fff4d8', rot=(90, 0, 0), seg=24)
    return m


def Pistol():
    """The dart gun: the muzzle is at -y."""
    m = Model('Pistol')
    m.tint = 0
    m.box((0, -0.05, 0.03), (0.034, 0.24, 0.045), 'Paint', '#2b2f36', 0.008); m.cyl((0, -0.2, 0.034), 0.011, 0.1, 'Metal', STEEL, rot=(90, 0, 0), seg=16); m.box((0, 0.045, -0.045), (0.032, 0.05, 0.12), 'Leather', '#17191d', 0.01, rot=(-14, 0, 0))
    m.ring((0, -0.01, -0.008), 0.024, 0.004, 'Metal', IRON, rot=(0, 90, 0), seg=16); m.box((0, -0.012, -0.005), (0.006, 0.006, 0.022), 'Metal', IRON)
    m.cyl((0, -0.06, 0.066), 0.014, 0.13, 'Metal', BRASS, rot=(90, 0, 0), seg=16); m.box((0, -0.13, 0.06), (0.008, 0.012, 0.018), 'Paint', INK); m.tint = 1; m.box((0, -0.05, 0.03), (0.037, 0.12, 0.012), 'Paint', '#ffffff', 0.002)
    return m


def Dart():
    """Flies along -y."""
    m = Model('Dart')
    m.cyl((0, 0, 0), 0.009, 0.06, 'Metal', STEEL, rot=(90, 0, 0), seg=10); m.cyl((0, -0.055, 0), 0.003, 0.05, 'Metal', STEEL, rot=(90, 0, 0), seg=6)
    m.tint = 1
    m.lathe([(0.008, 0), (0.022, 0.03), (0.026, 0.055), (0.012, 0.05)], 'Fabric', '#ffffff', (0, 0.025, 0), seg=14, rot=(-90, 0, 0), wave=lambda a, t: 1 + 0.2 * math.cos(a * 7) * t)
    return m


def Smoke():
    """A smoke canister."""
    m = Model('Smoke')
    m.cyl((0, 0, 0.07), 0.032, 0.13, 'Paint', '#454c40', seg=24, bevel=0.005); m.tint = 1; m.cyl((0, 0, 0.085), 0.0328, 0.03, 'Paint', '#ffffff', seg=24); m.tint = 0
    m.cyl((0, 0, 0.145), 0.014, 0.025, 'Metal', STEEL, seg=14); m.box((0.02, 0, 0.13), (0.01, 0.014, 0.08), 'Metal', STEEL, 0.002, rot=(0, 12, 0)); m.ring((-0.02, 0, 0.15), 0.014, 0.002, 'Metal', STEEL, rot=(90, 0, 0), seg=16)
    return m


def Tablet():
    """The guard's window on the cameras; its screen looks along +y, at whoever holds it. The picture is drawn by Unity."""
    m = Model('Tablet')
    m.box((0, 0, 0), (0.46, 0.02, 0.29), 'Paint', '#15171b', 0.008); m.box((0, 0.004, 0), (0.44, 0.016, 0.27), 'Paint', '#07080a', 0.004)
    m.part = 'Light'
    m.box((0, 0.0125, 0), (0.42, 0.001, 0.25), 'Glow', '#ffffff')
    return m


FIXTURES = [Case, StarPlinth, Column, Bench, Desk, Dinosaur, Statue, Bust, Sarcophagus, Anubis, Obelisk, Stele, Armour, Rack, Cannon, Screen, Counter, Partition, Crates, Crate, Shelf, Forklift, Planter]
LOOT = [Vase, Painting, Idol, Star, Crown, Mask, Astrolabe, Helmet]
MOVING = LOOT + [Glass, Watcher, Grille, Emitter, Exit, Beacon, Cutter, Torch, Pistol, Dart, Smoke, Tablet]
