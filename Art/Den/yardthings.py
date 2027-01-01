"""What lies and stands about in the yard (yard.py): toys on the lawn, things on the patio, and whatever grows in a box. Each is a model of its own, standing on the ground and looking along -y."""
import random
from base import *
import props

V = lambda *p: Vector(p)
CHALK, GALV, CLAY = '#f4f4ec', '#9aa0a3', '#b5623c'


def Football(size=1.0):
    """Lying on its side, its laces up: brown leather in four panels, a white stripe round either end."""
    m = Model('Football'); long, fat = 0.150 * size, 0.088 * size; r = lambda t: fat * (1 - abs(t) ** 2.1) ** 0.80  # a point at either end
    m.place = at((0, 0, fat), (0, 90, 0))
    for a, b, mat, col, out in ((-1, -0.66, 'Leather', '#8a3f1c', 0), (-0.66, -0.54, 'Paint', '#f4f0e4', 0.0012), (-0.54, 0.54, 'Leather', '#97471f', 0), (0.54, 0.66, 'Paint', '#f4f0e4', 0.0012), (0.66, 1, 'Leather', '#8a3f1c', 0)):
        n = 18 if b - a > 1 else 9 if b - a > 0.2 else 3; m.lathe([(max(0.0, r(a + (b - a) * i / n) + out * size), (a + (b - a) * i / n) * long) for i in range(n + 1)], mat, col, seg=36, caps=False)
    for k in range(4):  # the seams
        a = math.pi / 4 * (2 * k + 1); m.tube([((r(t) - 0.0006) * math.cos(a), (r(t) - 0.0006) * math.sin(a), t * long) for t in (i / 12 for i in range(-11, 12))], 0.0016 * size, 'Leather', '#4a2210', seg=5)
    top = lambda t, y, up=0.0: (-math.sqrt(max(r(t) ** 2 - y * y, 0)) - up, y, t * long); w = '#f8f5ea'  # -x is up
    m.tube([top(t, 0, 0.0035 * size) for t in (i / 20 for i in range(-9, 10))], 0.0036 * size, 'Cloth', w, seg=6)
    for i in range(8): t = (i - 3.5) * 0.115; m.tube([top(t, y * size, 0.0045 * size) for y in (-0.021, -0.010, 0, 0.010, 0.021)], 0.0038 * size, 'Cloth', w, seg=6)
    m.place = Matrix.Identity(4); return m


def SoccerBall(r=0.112):
    """Twelve black pieces and twenty white ones."""
    m = Model('SoccerBall'); g = (1 + 5 ** 0.5) / 2; vs = [Vector(p).normalized() for a in (-1, 1) for b in (-g, g) for p in ((0, a, b), (a, b, 0), (b, 0, a))]; edge = min((vs[0] - v).length for v in vs[1:]) * 1.01; by = lambda i: [j for j in range(12) if j != i and (vs[i] - vs[j]).length < edge]
    pieces = [([vs[i] * 2 / 3 + vs[j] / 3 for j in by(i)], vs[i], '#1f1f24') for i in range(12)]; pieces += [([p for a, b in ((i, j), (j, i), (j, k), (k, j), (k, i), (i, k)) for p in (vs[a] * 2 / 3 + vs[b] / 3,)], (vs[i] + vs[j] + vs[k]) / 3, '#f0ece0') for i in range(12) for j in by(i) for k in by(i) if i < j < k and k in by(j)]
    m.ball((0, 0, r), r * 0.985, 'Rubber', '#55555a', seg=20); tilt = Matrix.Rotation(0.5, 3, 'X') @ Matrix.Rotation(0.35, 3, 'Y'); sheets = {c: bmesh.new() for c in ('#1f1f24', '#f0ece0')}
    for corners, n, col in pieces:
        n = n.normalized(); u = n.orthogonal().normalized(); w = n.cross(u); corners = sorted(corners, key=lambda p: math.atan2(p.dot(w), p.dot(u))); mid = sum(corners, Vector()) / len(corners); corners = [mid + (p - mid) * 0.965 for p in corners]; bm = sheets[col]
        put = lambda p, q=1.0: bm.verts.new(tilt @ (p.normalized() * r * q) + V(0, 0, r)); c = put(mid, 1.006); inner = [put((mid + p) / 2, 1.004) for p in corners]; outer = [v for a, b in zip(corners, corners[1:] + corners[:1]) for v in (put(a, 0.998), put((a + b) / 2, 0.999))]; k = len(corners)
        for i in range(k): j = (i + 1) % k; bm.faces.new([c, inner[i], inner[j]]); bm.faces.new([inner[i], outer[2 * i], outer[2 * i + 1]]); bm.faces.new([inner[i], outer[2 * i + 1], inner[j]]); bm.faces.new([inner[j], outer[2 * i + 1], outer[2 * j]])
    for col, bm in sheets.items(): m.add(bm, 'Rubber', col, smooth=60)
    return m


def Frisbee():
    m = Model('Frisbee'); m.lathe([(0.118, 0.0), (0.134, 0.004), (0.137, 0.016), (0.126, 0.027), (0.108, 0.029), (0.105, 0.0275), (0.100, 0.0295), (0.097, 0.028), (0.092, 0.030)], 'Plastic', '#f0b429', seg=40, caps=False); m.lathe([(0.092, 0.030), (0.060, 0.031)], 'Paint', '#d8443a', seg=40, caps=False); m.lathe([(0.060, 0.031), (0, 0.0315)], 'Plastic', '#f0b429', seg=40, caps=False); return m


def Bone():
    m = Model('Bone'); w = '#efe6cf'; m.tube([(-0.07, 0, 0.018), (0.07, 0, 0.018)], 0.014, 'Plastic', w, seg=10); [m.ball((sx * 0.078, sy * 0.017, 0.020), 0.022, 'Plastic', w, seg=12) for sx in (-1, 1) for sy in (-1, 1)]; return m


def TennisBall(): m = Model('TennisBall'); m.ball((0, 0, 0.034), 0.034, 'Cloth', '#c8dc3a', seg=16); m.tube([(0.0345 * (0.75 * math.cos(a) + 0.25 * math.cos(3 * a)), 0.0345 * (0.75 * math.sin(a) - 0.25 * math.sin(3 * a)), 0.034 + 0.0345 * 0.866 * math.sin(2 * a)) for a in (i * math.tau / 30 for i in range(31))], 0.0018, 'Paint', '#f2eee4', seg=5); return m


def Pool():
    """To sit in up to the ankles, with a duck and a boat."""
    m = Model('Pool')
    for i, c in enumerate(('#2f7fb8', '#f2eee4', '#e0603a')): m.ring((0, 0, 0.055 + i * 0.085), 0.485 + 0.006 * (i == 0), 0.052, 'Gloss', c, seg=48, sides=12)
    m.lathe([(0, 0.155), (0.46, 0.155)][::-1], 'Gloss', '#3f9fc4', seg=40, caps=False)
    for q, a in ((0.10, 20), (0.16, 20)): m.ring((0.16, -0.10, 0.1555), q, 0.0022, 'Paint', '#9fd4e4', seg=30, sides=4, arc=320)
    y = '#f5c52c'; keep, m.place = m.place, m.place @ move(0.16, -0.10, 0.155) @ turn(z=35) @ scale(1.25)  # the duck
    m.ball((0, 0.01, 0.025), (0.048, 0.062, 0.036), 'Plastic', y, seg=18); m.ball((0, 0.062, 0.046), (0.020, 0.026, 0.018), 'Plastic', y, seg=12, rot=(35, 0, 0)); m.ball((0, -0.030, 0.078), 0.032, 'Plastic', y, seg=18); m.ball((0, -0.064, 0.072), (0.016, 0.018, 0.006), 'Plastic', '#e8702a', seg=10); [m.ball((s * 0.015, -0.056, 0.086), 0.005, 'Gloss', '#16161a', seg=8) for s in (-1, 1)]; [m.ball((s * 0.042, 0.016, 0.034), (0.014, 0.034, 0.018), 'Plastic', shade(y, 0.92), seg=10) for s in (-1, 1)]; m.place = keep
    keep, m.place = m.place, m.place @ move(-0.20, 0.14, 0.150) @ turn(z=-50); m.slab([(-0.05, -0.08), (0.0, -0.14), (0.05, -0.08), (0.05, 0.11), (-0.05, 0.11)], 0.045, 'Plastic', '#c0392f', bevel=0.006); m.box((0, 0.03, 0.065), (0.06, 0.08, 0.04), 'Plastic', '#f2eee4', bevel=0.006); m.cyl((0, 0.04, 0.105), 0.014, 0.05, 'Plastic', '#28507a', seg=12); m.place = keep; return m


def Planter(tall=0.34):
    """A box of boards with tomatoes on sticks, and lettuces. What's green on them is in Plants() in yard.py."""
    m = Model('Planter'); r = random.Random(6); w, d = 0.58, 0.245; wood = '#a87243'
    for i in range(3):
        z = 0.06 + i * 0.108; [m.box((0, s * d, z), (2 * w, 0.026, 0.103), 'Panel', shade(wood, r.uniform(0.88, 1.1)), bevel=0.004) for s in (-1, 1)]; [m.box((s * w, 0, z), (0.026, 2 * d, 0.103), 'Panel', shade(wood, r.uniform(0.88, 1.1)), bevel=0.004) for s in (-1, 1)]
    for sx in (-1, 1): [m.box((sx * (w - 0.005), sy * (d - 0.005), 0.175), (0.055, 0.055, 0.36), 'Panel', shade(wood, 0.8), bevel=0.004) for sy in (-1, 1)]
    m.box((0, 0, tall - 0.06), (2 * w - 0.03, 2 * d - 0.03, 0.05), 'Cloth', '#42301f')
    for i, x in enumerate(TOMATOES):
        m.tube([(x, 0.05, tall - 0.05), (x + 0.01, 0.055, 1.02)], 0.009, 'Panel', '#c8a56a', seg=6); m.tube([(x - 0.02, 0.03, tall - 0.04), (x + 0.02, 0.02, 0.58), (x - 0.005, 0.04, 0.90)], 0.007, 'Cloth', '#4a7a34', seg=6, smooth_path=3)
        for k in range(6): a = k * 2.3 + i; p = V(x + 0.085 * math.cos(a), 0.03 - 0.075 * abs(math.sin(a)), 0.47 + 0.07 * k); m.ball(p, (0.031, 0.031, 0.027), 'Gloss', ('#d8301f', '#e0502a', '#d8301f', '#7fa03a')[(k + i) % 4], seg=12); m.ball(p + V(0, 0, 0.026), (0.014, 0.014, 0.004), 'Cloth', '#3f7a35', seg=6)
    m.box((0.43, -0.17, 0.44), (0.012, 0.012, 0.24), 'Panel', '#c8a56a'); m.box((0.43, -0.185, 0.53), (0.19, 0.010, 0.085), 'Paint', '#f2eee4', bevel=0.003); m.text('LUNCH', (0.43, -0.191, 0.53), 0.050, 'Paint', '#3f7a35', deep=0.001, fine=1); return m


TOMATOES = (-0.40, 0.0, 0.27); LETTUCE = (-0.20, 0.13, 0.50)


def TrashCans():
    """One of tin with its lid on crooked, one for what's used again."""
    m = Model('TrashCans'); m.lathe([(0, 0), (0.175, 0), (0.18, 0.02)] + [q for i in range(7) for q in ((0.182 + i * 0.005, 0.06 + i * 0.078), (0.190 + i * 0.005, 0.085 + i * 0.078), (0.184 + i * 0.005, 0.11 + i * 0.078))] + [(0.222, 0.62), (0.228, 0.635), (0.215, 0.64), (0.205, 0.60)], 'Steel', GALV, c=(-0.27, 0, 0), seg=32)
    for s in (-1, 1): m.ring((-0.27 + s * 0.225, 0, 0.45), 0.045, 0.008, 'Steel', shade(GALV, 0.8), rot=(0, 90, 0), seg=16, sides=6, arc=360)
    m.ball((-0.30, -0.03, 0.62), (0.16, 0.15, 0.11), 'Plastic', '#26262c', seg=16); m.lathe([(0.235, -0.03), (0.238, 0.0), (0.20, 0.03), (0.10, 0.055), (0, 0.06)], 'Steel', shade(GALV, 1.05), c=(-0.245, 0.04, 0.70), seg=32, rot=(-14, 12, 0)); m.ring((-0.235, 0.05, 0.765), 0.035, 0.008, 'Steel', shade(GALV, 0.8), rot=(76, 0, 0), seg=14, sides=6)
    b = '#28609a'; m.box((0.27, 0.0, 0.30), (0.38, 0.38, 0.56), 'Plastic', b, bevel=0.03, seg=3); m.box((0.27, -0.01, 0.60), (0.43, 0.44, 0.05), 'Plastic', shade(b, 0.85), bevel=0.018, seg=3); m.box((0.27, -0.235, 0.60), (0.16, 0.03, 0.025), 'Plastic', shade(b, 0.75), bevel=0.008); [m.cyl((0.27 + s * 0.17, 0.17, 0.05), 0.05, 0.04, 'Rubber', '#1b1b1e', rot=(0, 90, 0), seg=16) for s in (-1, 1)]
    keep, m.place = m.place, m.place @ move(0.27, -0.193, 0.34)  # three arrows that chase each other
    for k in range(3): a0 = k * math.tau / 3; m.tube([(0.07 * math.cos(a0 + q), 0, 0.07 * math.sin(a0 + q)) for q in (i * 1.35 / 6 for i in range(7))], 0.010, 'Paint', '#e8e4d8', seg=6); m.lathe([(0.024, 0), (0, 0.035)], 'Paint', '#e8e4d8', c=(0.07 * math.cos(a0 + 1.35), 0, 0.07 * math.sin(a0 + 1.35)), rot=(0, -math.degrees(a0 + 1.35), 0), seg=8)
    m.place = keep; return m


def Burger(m, c):
    c = V(*c); m.lathe([(0, 0), (0.046, 0.0), (0.050, 0.012), (0, 0.016)], 'Leather', '#c98a45', c=c, seg=18); m.cyl(c + V(0, 0, 0.022), 0.049, 0.014, 'Leather', '#5a2f1a', seg=18, bevel=0.005); m.box(c + V(0, 0, 0.0305), (0.082, 0.082, 0.003), 'Plastic', '#f0b429', rot=(0, 0, 30)); m.lathe([(0.030, 0), (0.055, 0.003), (0.050, 0.005), (0, 0.006)], 'Cloth', '#5fa03a', c=c + V(0, 0, 0.032), seg=14, wave=None)
    m.lathe([(0.050, 0), (0.052, 0.010), (0.040, 0.028), (0.020, 0.037), (0, 0.039)], 'Leather', '#cf8f48', c=c + V(0, 0, 0.038), seg=18); [m.ball(c + V(0.024 * math.cos(i * 2.4) * (i % 3) / 1.6, 0.024 * math.sin(i * 2.4) * (i % 3) / 1.6, 0.0765 - 0.006 * (i % 3) ** 1.5 / 1.6), 0.0026, 'Paint', '#f2e6c8', seg=5) for i in range(9)]


def plate(m, x, y, z, r=0.105): m.lathe([(r, 0.014), (r * 0.72, 0.003), (0, 0.003)][::-1], 'Paint', '#f2eee4', c=(x, y, z), seg=28); m.ring((x, y, z + 0.0135), r * 0.97, 0.0022, 'Paint', '#2f6b9e', seg=28, sides=5)


def melon(m, c, a):
    """A slice, standing on its rind."""
    keep, m.place = m.place, m.place @ at(c, (0, 0, a)); arc = lambda q, n=10: [(-q * math.cos(i * math.pi / n), -q * math.sin(i * math.pi / n)) for i in range(n + 1)]
    for q, t, col, up in ((0.092, 0.022, '#2f7a3a', 0), (0.085, 0.024, '#dfe8b8', 0.0008), (0.079, 0.026, '#e0403a', 0.0016)): m.slab(arc(q), t, 'Plastic', col, m=move(0, t / 2, 0.092 + up) @ turn(x=90), bevel=0.0)
    [m.ball((x, s * 0.0135, 0.092 - y), (0.004, 0.0015, 0.006), 'Gloss', '#1b1b1e', seg=6) for x, y in ((-0.045, 0.022), (-0.015, 0.045), (0.02, 0.03), (0.045, 0.018), (0.0, 0.014)) for s in (-1, 1)]; m.place = keep


def Feast(m, z):
    """What's on the picnic table, besides the pizza."""
    for x, y, a in ((-0.17, 0.20, 0), (0.03, -0.20, 1)): plate(m, x, y, z); Burger(m, (x - 0.02, y, z + 0.004)); [m.box((x + 0.055 + 0.006 * (i % 3), y - 0.035 + i * 0.010, z + 0.012 + 0.003 * (i % 2)), (0.045, 0.006, 0.006), 'Leather', '#f0c24a', rot=(0, 6, i * 37 % 50 - 25)) for i in range(8)]
    plate(m, -0.72, -0.10, z, 0.135); [melon(m, (-0.72 + dx, -0.10 + dy, z + 0.002), a) for dx, dy, a in ((-0.01, 0.045, 12), (0.01, -0.005, -6), (0.0, -0.055, 9))]
    m.lathe([(0, 0.0), (0.06, 0.0), (0.105, 0.045), (0.115, 0.07), (0.109, 0.07), (0.08, 0.035), (0, 0.03)], 'Paint', '#2f6b5e', c=(0.72, 0.14, z), seg=28); r = random.Random(3); [m.lathe([(0.024, 0), (0.012, 0.004), (0, 0.003)][::-1], 'Leather', '#e8b04a', c=(0.72 + r.uniform(-0.065, 0.065), 0.14 + r.uniform(-0.065, 0.065), z + r.uniform(0.045, 0.075)), rot=(r.uniform(-50, 50), r.uniform(-50, 50), 0), seg=8) for _ in range(26)]
    for x, y in ((-0.30, -0.22), (-0.30, 0.02 + 0.28)): m.lathe([(0, 0), (0.026, 0), (0.036, 0.095), (0.0335, 0.095), (0.030, 0.075), (0, 0.075)], 'Paint', '#c0392f', c=(x, y, z), seg=18); m.tube([(x - 0.005, y, z + 0.07), (x + 0.012, y, z + 0.14), (x + 0.03, y, z + 0.155)], 0.0035, 'Plastic', '#f2eee4', seg=6)


def Gnome():
    m = Model('Gnome'); skin = '#e0a07a'; m.lathe([(0, 0), (0.085, 0), (0.092, 0.03), (0.075, 0.14), (0.05, 0.19), (0, 0.20)], 'Gloss', '#28609a', seg=20); m.cyl((0, 0, 0.085), 0.0885, 0.018, 'Gloss', '#3a2416', seg=20); m.box((0, -0.09, 0.085), (0.026, 0.008, 0.022), 'Gloss', '#d8a83a', bevel=0.003)
    m.ball((0, -0.005, 0.215), 0.052, 'Gloss', skin, seg=16); m.ball((0, -0.060, 0.212), 0.014, 'Gloss', shade(skin, 0.9), seg=10); [m.ball((s * 0.020, -0.050, 0.229), 0.005, 'Gloss', '#16161a', seg=8) for s in (-1, 1)]; m.ball((0, -0.042, 0.172), (0.046, 0.026, 0.058), 'Gloss', '#f2eee4', seg=14); m.lathe([(0.060, 0), (0.056, 0.02), (0.034, 0.09), (0.012, 0.15), (0, 0.165)], 'Gloss', '#c0392f', c=(0, 0, 0.238), seg=18, rot=(6, 0, 0))
    for s in (-1, 1): m.ball((s * 0.045, -0.05, 0.012), (0.035, 0.05, 0.022), 'Gloss', '#3a2416', seg=12); m.tube([(s * 0.066, 0, 0.165), (s * 0.095, -0.03, 0.125), (s * 0.055, -0.075, 0.115)], 0.018, 'Gloss', '#28609a', seg=8, smooth_path=2); m.ball((s * 0.05, -0.08, 0.115), 0.017, 'Gloss', skin, seg=10)
    return m


def BirdHouse():
    """Hangs on something behind it."""
    m = Model('BirdHouse'); w, d, h = 0.17, 0.16, 0.19; c = '#e0a93a'
    for y in (-1, 1): m.slab([(-w / 2, 0), (w / 2, 0), (w / 2, h), (0, h + w / 2), (-w / 2, h)], 0.014, 'Paint', c, m=move(0, y * d / 2 - d / 2 + 0.007, 0) @ turn(x=90), bevel=0.002)
    for s in (-1, 1): m.box((s * w / 2, -d / 2, h / 2), (0.014, d, h), 'Paint', shade(c, 0.9)); m.box((s * (w / 4 + 0.006), -d / 2 - 0.01, h + w / 4 + 0.014), (w / 2 * 1.414 + 0.04, d + 0.06, 0.014), 'Paint', '#2f6b9e', rot=(0, s * 45, 0))
    m.box((0, -d / 2, 0), (w + 0.03, d + 0.05, 0.014), 'Paint', TRIMMED); m.cyl((0, -d - 0.0085, 0.125), 0.028, 0.004, 'Plastic', '#0c0c10', rot=(90, 0, 0), seg=18); m.tube([(0, -d, 0.075), (0, -d - 0.045, 0.075)], 0.006, 'Wood', '#8a5a34', seg=8); return m


TRIMMED = '#e9e2d0'


def WateringCan():
    m = Model('WateringCan'); c = '#3f8a5a'; m.lathe([(0, 0), (0.088, 0), (0.092, 0.01), (0.080, 0.17), (0.084, 0.178), (0.074, 0.178), (0.07, 0.15)], 'Gloss', c, seg=24); m.tube([(0.075, 0, 0.05), (0.16, 0, 0.13), (0.22, 0, 0.22)], [0.020, 0.014, 0.011], 'Gloss', c, seg=10); m.lathe([(0.011, 0), (0.036, 0.03), (0, 0.036)], 'Gloss', shade(c, 0.85), c=(0.216, 0, 0.212), rot=(0, 35, 0), seg=16); m.tube([(-0.075, 0, 0.15), (-0.15, 0, 0.15), (-0.145, 0, 0.07), (-0.085, 0, 0.04)], 0.008, 'Gloss', c, seg=8, smooth_path=4); m.tube([(-0.07, 0, 0.175), (0, 0, 0.235), (0.07, 0, 0.175)], 0.008, 'Gloss', c, seg=8, smooth_path=4); return m


def Pot(r=0.13):
    m = Model('Pot'); m.lathe([(0, 0.004), (r * 1.05, 0.004), (r * 1.12, 0.022), (r * 1.0, 0.022), (r * 0.72, 0.014)], 'Stone', shade(CLAY, 0.9), seg=24); m.lathe([(r * 0.68, 0.014), (r * 0.94, r * 1.5), (r * 1.06, r * 1.5), (r * 1.08, r * 1.82), (r * 0.94, r * 1.82), (r * 0.90, r * 1.6), (0, r * 1.6)], 'Stone', CLAY, seg=26); m.lathe([(r * 0.92, r * 1.68), (0, r * 1.72)], 'Cloth', '#42301f', seg=20, caps=False); return m


def Sprinkler():
    m = Model('Sprinkler'); [m.tube([(0, 0, 0.03), (0.11 * math.cos(a), 0.11 * math.sin(a), 0.006)], 0.007, 'Steel', '#c0392f', seg=6) for a in (0.4, 2.5, 4.6)]; m.cyl((0, 0, 0.05), 0.016, 0.08, 'Steel', BRASS, seg=12); [m.tube([(0, 0, 0.088), (0.07 * math.cos(a), 0.07 * math.sin(a), 0.096), (0.10 * math.cos(a + 0.3), 0.10 * math.sin(a + 0.3), 0.108)], 0.006, 'Steel', BRASS, seg=6) for a in (0.9, 3.0, 5.1)]; return m


def PathLight(): m = Model('PathLight'); m.tube([(0, 0, -0.02), (0, 0, 0.24)], 0.007, 'Steel', '#2b2b30', seg=6); m.lathe([(0.026, 0), (0.032, 0.045)], 'Glow', '#ffd090', c=(0, 0, 0.235), seg=14, alpha=0.0); m.lathe([(0.055, 0), (0.05, 0.010), (0.012, 0.030), (0, 0.032)], 'Steel', '#2b2b30', c=(0, 0, 0.280), seg=16); return m


def Kite():
    """Caught in the tree: its middle is at (0, 0, 0) and its tail hangs down."""
    m = Model('Kite'); k = 0.34; top, side, low = V(0, 0, k), k * 0.72, V(0, 0, -k * 1.35); a, b = V(-side, 0.03, 0), V(side, 0.03, 0); mid = V(0, -0.03, 0)
    for p, q, c in ((a, top, '#e0603a'), (top, b, '#f0b429'), (b, low, '#2f7fb8'), (low, a, '#3f9a5a')): bm = bmesh.new(); bm.faces.new([bm.verts.new(v) for v in (mid, p, q)]); bm.faces.new([bm.verts.new(v + V(0, 0.003, 0)) for v in (mid, q, p)]); m.add(bm, 'Cloth', c, smooth=0)
    m.tube([low + V(0, 0.006, 0), top + V(0, 0.006, 0)], 0.006, 'Wood', '#c8a56a', seg=6); m.tube([a + V(0, 0.006, 0), V(0, 0.0, 0), b + V(0, 0.006, 0)], 0.006, 'Wood', '#c8a56a', seg=6)
    tail = [low + V(0.05 * math.sin(i * 1.1), 0.02 * math.cos(i), -0.10 * i) for i in range(8)]; m.tube(tail, 0.0035, 'Cloth', '#efe7d2', seg=5, smooth_path=2)
    for i, c in zip(range(1, 8), ('#e0603a', '#f0b429', '#2f7fb8', '#3f9a5a') * 2): [m.lathe([(0.0, 0), (0.030, 0.055), (0, 0.056)], 'Cloth', c, c=tail[i], rot=(0, s * 90, 0), seg=6) for s in (-1, 1)]
    return m


def Chalk(m, x, y, z):
    """Hopscotch, flat on the ground. (x, y) is where the first square starts; it goes on along -x, and is read from +y."""
    k, t = 0.31, 0.024; line = lambda a, b: m.box(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, z), (abs(a[0] - b[0]) + t, abs(a[1] - b[1]) + t, 0.0015), 'Cloth', CHALK)
    def square(i, side, n, big=1.0): x0, y0 = x - i * k, y + side * k / 2; h = k / 2 * 0.97; [line(*e) for e in (((x0 - k * 0.97, y0 - h), (x0, y0 - h)), ((x0 - k * 0.97, y0 + h), (x0, y0 + h)), ((x0, y0 - h), (x0, y0 + h)), ((x0 - k * 0.97, y0 - h), (x0 - k * 0.97, y0 + h)))]; m.text(n, (x0 - k / 2, y0, z), 0.15, 'Cloth', ('#e8a0b0', '#a8cfe0', '#ecd890')[int(n) % 3], deep=0.001, rot=(0, 0, 180), fine=1)
    for i, side, n in ((0, 0, '1'), (1, 0, '2'), (2, -1, '3'), (2, 1, '4'), (3, 0, '5'), (4, -1, '6'), (4, 1, '7'), (5, 0, '8')): square(i, side, n)


def Rules():
    """A board for the fence."""
    m = Model('Rules'); r = random.Random(2)
    for i in range(3): m.box((0, 0, (i - 1) * 0.165), (1.02, 0.022, 0.158), 'Panel', shade('#c79a63', r.uniform(0.9, 1.1)), bevel=0.004, rot=(0, r.uniform(-0.6, 0.6), 0))
    for x in (-0.38, 0.38): m.box((x, 0.014, 0), (0.06, 0.02, 0.52), 'Panel', '#8a5a34')
    m.text('YARD RULES', (0, -0.0125, 0.150), 0.125, 'Paint', '#a8302a', deep=0.002, fine=1); m.text('1. NO PHONES', (0, -0.0125, -0.010), 0.088, 'Paint', '#2b2b30', deep=0.002, fine=1); m.text("2. THAT DIDN'T COUNT", (0, -0.0125, -0.170), 0.078, 'Paint', '#2b2b30', deep=0.002, fine=1); return m
