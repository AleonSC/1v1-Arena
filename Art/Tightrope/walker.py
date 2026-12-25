"""The rope-walker, on a skeleton of 17 bones, and the bamboo stick. WirePose.cs has the same lengths: change both.

One model does for both players. HairRed and HairBlue are only shown on the one or the other.
"""
from base import *
from kit import Model
import people  # Heist's: ../Heist/people.py
from people import limb

TALL = 1.74
SKIN, HAIR, LINEN, BAND, INK = '#cf966e', '#17120f', '#d3c8b0', '#c4b493', '#23232b'
GRIP, SINK, STICK = 0.078, 0.022, 0.0165  # where the stick runs through a fist: along the hand, into the palm, and how thick it is
z = lambda v: v * TALL / 1.8


def skeleton():
    return people.bones(TALL, 0.172, 0.088)


def fist(m, sk, n):
    """Closed round the stick. As the arms hang, the backs of the hands look ahead, and the stick runs from side to side."""
    s = 1 if n == 'L' else -1
    w, e = sk['Hand' + n][:2]
    d = (e - w).normalized()
    back = Vector((0, -1, 0)); back = (back - d * back.dot(d)).normalized()
    side = d.cross(back).normalized()
    if side.x * s > 0: side = -side  # the thumb is on the inside
    spot = lambda a, b, c: w + d * a + back * b + side * c
    bar = lambda ang, r, c: spot(GRIP + math.sin(ang) * r, -SINK + math.cos(ang) * r, c)
    r = STICK + 0.0098
    shapes = [(w - d * 0.012, spot(0.03, 0.004, 0), 0.0265, 0.029)]
    for i in range(4):
        c = (1.5 - i) * 0.0198
        t = (0.0108, 0.0112, 0.0108, 0.0098)[i]
        shapes.append((spot(0.022, 0.003, c * 0.75), bar(0.25, r + 0.003, c), 0.0175, 0.0125))
        pts = [bar(a, r, c) for a in (0.25, 1.05, 1.9, 2.7, 3.45, 4.1)]
        shapes += [(p, q, t, t * 0.96) for p, q in zip(pts, pts[1:])]
    thumb = [spot(0.018, -0.008, 0.024), bar(4.75, r + 0.006, 0.037), bar(3.75, r + 0.002, 0.036), bar(2.75, r + 0.002, 0.03)]
    shapes += [(p, q, a, b) for p, q, a, b in zip(thumb, thumb[1:], (0.0165, 0.0135, 0.0118), (0.0135, 0.0118, 0.0098))]
    m.part = 'Hand' + n
    m.blob(shapes, 'Skin', SKIN, 0.0046, 3, 2200)
    m.part = 'Soft'


def bandage(m, a, b, ra, rb, turns, col, bulge=0.0028):
    """A strip of linen wound round a limb."""
    a, b = Vector(a), Vector(b)
    n = turns * 4
    prof = []
    for i in range(n + 1):
        t = i / n
        prof.append((ra + (rb - ra) * t + bulge * (1 - (i % 4) / 4 if i % 4 else 0.0), (b - a).length * t))
    m.lathe(prof, 'Cloth', col, tuple(a), rot=rot_to(b - a), seg=20, smooth=25)


def face(m, h):
    """Head, features and what both kinds of hair have in common. h: the middle of the skull."""
    m.part = 'Head'
    m.blob([((0, 0.012, h + 0.012), (0.081, 0.097, 0.106)), ((0, -0.02, h - 0.055), (0.06, 0.066, 0.055)), ((0, -0.052, h - 0.092), (0.026, 0.026, 0.02)), ((0, 0.018, h - 0.07), (0, 0.022, h - 0.17), 0.05, 0.054),
            ((0, -0.086, h + 0.012), (0, -0.108, h - 0.022), 0.0095, 0.0135), ((-0.01, -0.095, h - 0.026), 0.0088), ((0.01, -0.095, h - 0.026), 0.0088),
            ((0, -0.078, h - 0.056), (0.025, 0.017, 0.011)), ((0, -0.077, h - 0.069), (0.021, 0.016, 0.009)),
            ((-0.036, -0.07, h + 0.03), (0.03, 0.02, 0.011)), ((0.036, -0.07, h + 0.03), (0.03, 0.02, 0.011)), ((-0.044, -0.05, h - 0.024), (0.022, 0.024, 0.023)), ((0.044, -0.05, h - 0.024), (0.022, 0.024, 0.023)),
            ((-0.082, 0.014, h - 0.004), (0.01, 0.021, 0.031)), ((0.082, 0.014, h - 0.004), (0.01, 0.021, 0.031))], 'Skin', SKIN, 0.0078, 3, 5200)
    for s in (-1, 1):
        m.ball((s * 0.0325, -0.0735, h + 0.0065), (0.0132, 0.0105, 0.0072), 'Skin', '#e9e2d8', seg=14)
        m.ball((s * 0.0318, -0.0815, h + 0.0065), (0.0066, 0.0045, 0.0066), 'Hair', '#120c08', seg=10)
        m.tube([(s * 0.0165, -0.083, h + 0.0105), (s * 0.032, -0.0868, h + 0.0165), (s * 0.05, -0.074, h + 0.012)], 0.0027, 'Hair', HAIR, seg=6, smooth_path=4)
        m.tube([(s * 0.0125, -0.0915, h + 0.0285), (s * 0.033, -0.0925, h + 0.037), (s * 0.0565, -0.073, h + 0.0305)], [0.0042, 0.006, 0.0026], 'Hair', HAIR, seg=6, smooth_path=4)
    m.tube([(-0.0195, -0.0878, h - 0.0615), (0, -0.0945, h - 0.0625), (0.0195, -0.0878, h - 0.0615)], 0.0021, 'Skin', '#8c4a3a', seg=6, smooth_path=3)
    # The hair on the skull, and the band round it.
    m.blob([((0, 0.03, h + 0.035), (0.0875, 0.091, 0.092)), ((0, 0.052, h - 0.02), (0.074, 0.062, 0.072)), ((0, -0.03, h + 0.083), (0.06, 0.048, 0.036)), ((-0.066, 0.006, h + 0.03), (0.022, 0.05, 0.045)), ((0.066, 0.006, h + 0.03), (0.022, 0.05, 0.045))], 'Hair', HAIR, 0.0095, 3, 2200)
    m.lathe([(0.0955, -0.0145), (0.0985, -0.012), (0.0985, 0.012), (0.0955, 0.0145)], 'Dyed', '#fffdf6', (0, 0.014, h + 0.05), seg=36, size=(0.945, 1.085, 1), rot=(-7, 0, 0))
    m.ball((0, 0.119, h + 0.036), (0.016, 0.0125, 0.015), 'Dyed', '#f4f0e8', seg=12)


def Walker():
    sk = skeleton()
    m = Model('Walker')
    m.part = 'Soft'
    J = lambda n: sk[n][0]
    # Bare arms and neck.
    skin = [((0, 0.012, z(1.47)), (0, 0.004, z(1.57)), 0.056, 0.05)]
    for n in 'LR':
        s = 1 if n == 'L' else -1
        d = (J('Fore' + n) - J('Arm' + n)).normalized()
        skin += [limb(sk, 'Arm' + n, 0.047, 0.037), (J('Arm' + n) + d * 0.1 + Vector((s * 0.006, -0.004, 0)), J('Arm' + n) + d * 0.19, 0.046, 0.041), limb(sk, 'Fore' + n, 0.0385, 0.0262), (J('Arm' + n) + Vector((-s * 0.012, 0, 0.0)), 0.054)]
    m.blob(skin, 'Skin', SKIN, 0.0115, 4, 3600)
    # Wide trousers, gathered under the knee. Each leg is a shape of its own: melted into one, they'd stay stuck together.
    m.blob([((0, 0.012, z(1.0)), (0.122, 0.094, 0.095))] + [((s * 0.068, 0.026, z(0.965)), (0.07, 0.07, 0.085)) for s in (-1, 1)], 'Cloth', LINEN, 0.0135, 4, 1500)
    for n in 'LR':
        s = 1 if n == 'L' else -1
        kn = J('Shin' + n)
        before = len(m.bins[('Soft', 'Cloth')]['v'])
        m.blob([(J('Leg' + n) + Vector((s * 0.008, 0.005, 0.02)), kn + Vector((s * 0.006, 0.004, 0.09)), 0.08, 0.095), (kn + Vector((s * 0.006, 0.004, 0.09)), kn + Vector((0, 0.008, -0.075)), 0.1, 0.082), ((s * 0.068, 0.026, z(0.965)), (0.066, 0.068, 0.082))], 'Cloth', LINEN, 0.0135, 4, 2700, rough=0.02)
        v = m.bins[('Soft', 'Cloth')]['v']
        for i in range(before, len(v)): v[i] = (s * max(0.004, s * v[i][0]), *v[i][1:])
    for n in 'LR':
        s = 1 if n == 'L' else -1
        kn, an = J('Shin' + n), J('Foot' + n)
        d = (an - kn).normalized()
        m.part = 'Shin' + n
        m.ring(tuple(kn + d * 0.098), 0.069, 0.0105, 'Cloth', BAND, seg=24, sides=8, rot=rot_to(d))
        bandage(m, kn + d * 0.092 + Vector((0, 0.008, 0)), an - d * 0.02, 0.068, 0.0425, 8, BAND)
        # Cloth shoes with a thin sole, soft enough to feel the rope.
        m.part = 'Foot' + n
        m.blob([(an + Vector((0, 0.008, 0.012)), an + Vector((0, 0.022, -0.035)), 0.043, 0.042), (an + Vector((0, 0.022, -0.045)), an + Vector((s * 0.004, -0.105, -0.05)), 0.036, 0.036), (an + Vector((s * 0.004, -0.115, -0.052)), an + Vector((s * 0.004, -0.158, -0.056)), 0.036, 0.025)], 'Cloth', INK, 0.0085, 3, 1300)
        m.slab([(-0.03, 0.062), (-0.036, 0.0), (-0.037, -0.11), (-0.028, -0.165), (0, -0.187), (0.028, -0.165), (0.037, -0.11), (0.036, 0.0), (0.03, 0.062), (0, 0.073)], 0.013, 'Cloth', '#efe9dc', kit.move(an.x + s * 0.003, an.y + 0.002, an.z - 0.087), 0.0035)
        m.tube([an + Vector((-0.034, -0.045, -0.018)), an + Vector((0, -0.062, -0.006)), an + Vector((0.034, -0.045, -0.018))], 0.006, 'Dyed', '#fff8ec', seg=6, smooth_path=3, flat=0.5)
        # Linen round the wrists.
        el, wr = J('Fore' + n), J('Hand' + n)
        d = (wr - el).normalized()
        m.part = 'Fore' + n
        bandage(m, el + d * 0.095, wr + d * 0.004, 0.0405, 0.0305, 6, BAND, 0.0024)
        fist(m, sk, n)
        # Short sleeves of the jacket.
        sh, el = J('Arm' + n), J('Fore' + n)
        d = (el - sh).normalized()
        m.part = 'Soft'
        m.lathe([(0.049, 0.128), (0.06, 0.131), (0.0685, 0.137), (0.0705, 0.13), (0.069, 0.085), (0.066, 0.05)][::-1], 'Dyed', '#fbf6ec', tuple(sh), rot=rot_to(d), seg=26, caps=False)
        m.lathe([(0.0695, 0.117), (0.0735, 0.12), (0.0735, 0.136), (0.0695, 0.139)], 'Cloth', LINEN, tuple(sh), rot=rot_to(d), seg=26)
    # A jacket wrapped left over right, belted, its hem split at the sides.
    body = [((0, 0.012, z(1.375)), (0.158, 0.107, 0.155)), ((0, 0.004, z(1.43)), (0.155, 0.1, 0.085)), ((0, 0.012, z(1.22)), (0.13, 0.094, 0.16)), ((0, 0.016, z(1.09)), (0.133, 0.1, 0.09)), ((-0.12, 0.012, z(1.452)), (0.12, 0.012, z(1.452)), 0.06, 0.06)]
    for n in 'LR':
        d = (J('Fore' + n) - J('Arm' + n)).normalized()
        body.append((J('Arm' + n) + Vector((0, 0, 0.004)), J('Arm' + n) + d * 0.1, 0.0655, 0.0655))
    m.blob(body, 'Dyed', '#fbf6ec', 0.0125, 4, 5600, rough=0.012)
    m.lathe([(0.146, 0.13), (0.188, 0.05), (0.21, -0.05), (0.213, -0.048), (0.192, 0.05), (0.166, 0.11), (0.142, 0.16)], 'Dyed', '#f1ebe0', (0, 0.018, z(0.92)), seg=48, size=(1, 0.89, 1), caps=False, smooth=60,
            wave=lambda a, t: 1 + (0.045 * math.sin(a * 9) + 0.02 * math.sin(a * 5 + 1)) * (1 - abs(2 * t - 1)))  # in and out at the same heights
    m.part = 'Chest'
    def front(x, up):  # on the jacket
        y = -0.107 * math.sqrt(max(0.05, 1 - (x / 0.172) ** 2)) - 0.012 * max(0, 1 - abs(up - 1.36) / 0.12)
        return (x, y + 0.006, z(up))
    m.tube([(0.054, 0.05, z(1.545)), (0.068, 0.01, z(1.54)), (0.064, -0.052, z(1.508)), front(0.042, 1.455), front(0.0, 1.375), front(-0.05, 1.29), front(-0.098, 1.215)], 0.0165, 'Cloth', LINEN, seg=8, flat=0.42, smooth_path=5)
    m.tube([(-0.054, 0.05, z(1.545)), (-0.068, 0.01, z(1.54)), (-0.064, -0.052, z(1.508)), front(-0.042, 1.455), front(-0.012, 1.402)], 0.0165, 'Cloth', LINEN, seg=8, flat=0.42, smooth_path=5)
    m.tube([(-0.055, 0.047, z(1.544)), (0, 0.074, z(1.538)), (0.055, 0.047, z(1.544))], 0.017, 'Cloth', LINEN, seg=8, flat=0.5, smooth_path=5)
    # The sash: three turns of it, and a knot at the back.
    m.part = 'Hips'
    m.lathe([(0.134, 0), (0.1455, 0.006), (0.1475, 0.022), (0.1435, 0.029), (0.148, 0.036), (0.1495, 0.054), (0.144, 0.061), (0.1475, 0.068), (0.147, 0.084), (0.132, 0.092)], 'Cloth', INK, (0, 0.014, z(1.045)), seg=40, size=(1, 0.8, 1), smooth=70)
    m.lathe([(0.1495, 0.0385), (0.1525, 0.041), (0.1525, 0.049), (0.1495, 0.0515)], 'Cloth', '#b98a3a', (0, 0.014, z(1.045)), seg=40, size=(1, 0.8, 1))
    m.blob([((0, 0.142, z(1.09)), (0.034, 0.022, 0.028)), ((-0.04, 0.142, z(1.105)), (0.03, 0.014, 0.017), (0, 24, 0)), ((0.04, 0.142, z(1.105)), (0.03, 0.014, 0.017), (0, -24, 0))], 'Cloth', INK, 0.0075, 2, 600)
    # Heads.
    h = z(1.695)
    face(m, h)
    m.part = 'HairRed'  # tied up in a knot, with a pin through it
    m.blob([((0, 0.05, h + 0.128), (0.043, 0.043, 0.036)), ((0, 0.05, h + 0.1), (0.03, 0.03, 0.03))], 'Hair', HAIR, 0.008, 2, 800)
    m.ring((0, 0.05, h + 0.107), 0.031, 0.0075, 'Dyed', '#fffaf0', seg=20, sides=6)
    m.tube([(-0.085, 0.035, h + 0.128), (0.085, 0.065, h + 0.128)], 0.0036, 'Gloss', '#d8a545', seg=8); m.ball((-0.087, 0.0347, h + 0.128), 0.0085, 'Gloss', '#e0b458', seg=10)
    m.part = 'HairBlue'  # a tail, bound high, and a few loose strands
    m.ring((0, 0.106, h + 0.088), 0.02, 0.0085, 'Dyed', '#fffaf0', seg=20, sides=6, rot=(58, 0, 0))
    m.blob([((0, 0.095, h + 0.078), (0, 0.128, h + 0.1), 0.023, 0.021), ((0, 0.128, h + 0.1), (0, 0.165, h + 0.075), 0.026, 0.031), ((0, 0.165, h + 0.075), (0, 0.186, h - 0.01), 0.031, 0.034), ((0, 0.186, h - 0.01), (0, 0.178, h - 0.115), 0.033, 0.025), ((0, 0.178, h - 0.115), (0, 0.168, h - 0.2), 0.024, 0.006)], 'Hair', HAIR, 0.0085, 2, 1100)
    for s in (-1, 1):
        m.tube([(s * 0.055, -0.052, h + 0.088), (s * 0.083, -0.05, h + 0.045), (s * 0.084, -0.035, h - 0.03), (s * 0.078, -0.04, h - 0.075)], [0.008, 0.0095, 0.0065, 0.0015], 'Hair', HAIR, seg=7, smooth_path=4)
    # One head shades the other's hair only a little: each kind is lit without the other.
    solid = Model('x')
    for (p, mat), b in m.bins.items():
        if not p.startswith('Hair'): solid.bins[(p, mat)] = b
    lit_by(m, tree_of(solid), reach=0.28, rays=30, strong=0.72, but='Cloth')
    del solid.bins[('Soft', 'Cloth')]  # the legs don't stay side by side, so they don't shade each other
    lit_by(m, tree_of(solid), reach=0.28, rays=30, strong=0.6, only='Cloth')
    return m, sk


def hair_apart(model):
    """What only one of them wears is a mesh of its own, so that it can be left out."""
    out = {}
    for kind in ('HairRed', 'HairBlue'):
        one = Model(kind)
        for key in [k for k in model.bins if k[0] == kind]: one.bins[('Head', key[1])] = model.bins.pop(key)
        out[kind] = one
    return out


def Stick():
    """Bamboo, along x, with its middle at nought. Bound where the hands go, tufts at both ends."""
    m = Model('Stick')
    long, r = 1.42, STICK
    knots = [-1.40, -1.17, -0.93, -0.68, -0.43, -0.17, 0.10, 0.36, 0.61, 0.86, 1.11, 1.36]
    prof = []
    edge = [-long] + knots + [long]
    for a, b in zip(edge, edge[1:]):
        if b - a > 0.08: prof += [(r * 1.0, a + 0.012), (r * 0.965, a * 0.75 + b * 0.25), (r * 0.96, (a + b) / 2), (r * 0.975, a * 0.2 + b * 0.8), (r * 1.02, b - 0.008)]
        if b in knots: prof += [(r * 1.17, b - 0.0035), (r * 1.17, b + 0.0015), (r * 1.0, b + 0.004)]
    prof = [(r * 0.8, -long)] + prof + [(r * 0.8, long)]
    m.lathe(prof, 'Cane', '#c9a75a', seg=14, rot=(0, 90, 0), smooth=50)
    b = m.bins[('Body', 'Cane')]
    rnd = np.random.RandomState(3)
    tone = {i: rnd.uniform(0.86, 1.1) for i in range(20)}
    i = 0
    for f in b['f']:
        for j in f:  # every length a little different, green left at the knots
            x = b['v'][j][0]
            k = sum(x > q for q in knots)
            near = min(abs(x - q) for q in knots)
            b['c'][i] = (*mix(mix((0.80 * tone[k], 0.66 * tone[k], 0.35 * tone[k]), (0.55, 0.60, 0.26), 0.55 * math.exp(-near / 0.03)), (0.36, 0.25, 0.12), 0.75 if near < 0.0035 else 0), 1.0)
            i += 1
    for s in (-1, 1):
        a, e = s * 0.19, s * 0.40
        n = 26
        m.lathe([(r * 1.02 + 0.0026 * (1 if i % 2 else 0.25), (e - a) * i / n) for i in range(n + 1)][::1 if s > 0 else -1], 'Dyed', '#f3ede0', (a, 0, 0), seg=12, rot=(0, 90, 0), smooth=40)
        x = s * (long - 0.05)
        m.lathe([(r * 1.05, -0.022), (r * 1.36, -0.018), (r * 1.36, 0.018), (r * 1.05, 0.022)], 'Gloss', '#c9993c', (x, 0, 0), seg=16, rot=(0, 90, 0))
        m.lathe([(r * 1.05, -0.03), (r * 1.3, -0.028), (r * 1.3, 0.028), (r * 1.05, 0.03)], 'Dyed', '#fbf5ea', (s * (long - 0.12), 0, 0), seg=16, rot=(0, 90, 0))
    return m
