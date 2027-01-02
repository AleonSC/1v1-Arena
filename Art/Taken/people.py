"""The farmer (farmer.py), the alien (alien.py), their hands, and a cow. One mesh for each limb, which TakenBody.cs poses.

As in Dumpster Dive, every limb runs along +z of its own axes from the joint it hangs on, with +y to the outside of the elbow or the
front of the knee; torso and head stand upright. Given in the game's axes. The lengths are in TakenPose.cs too."""
import importlib.util
from clothes import *
from farmer import farmer
from alien import alien

_spec = importlib.util.spec_from_file_location('diver', os.path.join(HERE, '..', 'DumpsterDive', 'diver.py'))
_diver = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(_diver)
finger, light, limb = _diver.finger, _diver.light, _diver.limb

HIDE_ALIEN, HIDE_DARK = I('hide'), I('hidedark')


def nail(p, one, size, col, up=Vector((0, 1, 0))):
    """On the back of a finger's last joint."""
    a, b = Vector(one[-1][0]), Vector(one[-1][1]); w = (b - a).normalized(); n = up - w * up.dot(w)
    if n.length < 0.3 and len(one) > 1: n = Vector(one[-2][1]) - Vector(one[-2][0]); n = n - w * n.dot(w)  # curled right over: its back looks the way the finger comes from
    n.normalize(); r = one[-1][-1] if isinstance(one[-1][-1], (int, float)) else 0.01; c = b + n * r * 1.10 - w * size * 0.30
    side = w.cross(n); k = [G(*(c + w * (math.cos(t) * size) + side * (math.sin(t) * size * 0.72) - n * (0.0022 * (math.sin(t) ** 2)))) for t in np.linspace(0, 2 * math.pi, 11)[:-1]]
    p.mesh(k + [G(*(c + n * 0.0022))], [(i, (i + 1) % 10, 10) for i in range(10)] + [((i + 1) % 10, i, 10) for i in range(10)], 'Skin', col, smooth=80)


def farmer_hands():
    """The right hand: wrist at (0, 0, 0), fingers along +z, palm down, thumb to the left."""
    p = Piece('Hands')
    skin = I('skin')
    shapes = {'Open': (9.0, (14, 18, 14), (-0.80, -0.32, 0.62), (8, 14, 10)), 'Grip': (4.0, (34, 46, 34), (-0.62, -0.74, 0.50), (6, 26, 26)), 'Fist': (0.5, (76, 92, 62), (-0.42, -0.55, 0.62), (4, 58, 40))}
    for name, (spread, curl, thumb, bent) in shapes.items():
        p.part = 'Hand' + name
        s = [((0, 0, -0.02), (0, 0, 0.03), 0.029, 0.032), ((0.004, 0.002, 0.058), (0.043, 0.020, 0.048)), ((-0.022, -0.008, 0.045), (0.022, 0.018, 0.034)), ((0.0, 0.002, 0.088), (0.043, 0.016, 0.02))]
        for i, (x, l) in enumerate(((-0.031, 0.90), (-0.0105, 1.0), (0.0105, 0.95), (0.031, 0.76))):
            a = math.radians(spread * (i - 1.5))
            one = finger((x * 1.08, 0.003 - 0.002 * abs(i - 1.5), 0.090), (math.sin(a), 0, math.cos(a)), (0, -1, 0), (0.048 * l, 0.031 * l, 0.024 * l), curl, 0.0122); nail(p, one, 0.0085, I('pink'))
            p.soft(one + [((x * 0.9, 0.001, 0.060), (x * 1.08, 0.003 - 0.002 * abs(i - 1.5), 0.090), 0.010, 0.0128)], 'Skin', skin, voxel=0.0042, smooth=3, faces=300)  # each a piece of its own, for the lines between them
        one = finger((-0.030, -0.006, 0.030), thumb, (0.55, -0.55, 0.45), (0.040, 0.034, 0.028), bent, 0.0148); nail(p, one, 0.0105, I('pink'), Vector((-0.3, 0.9, -0.1)))
        p.soft(one, 'Skin', skin, voxel=0.0045, smooth=3, faces=300)
        p.soft(s, 'Skin', skin, voxel=0.0050, smooth=4, faces=600)
    p.part = 'Body'
    return p


def alien_hands():
    """Three long fingers and a thumb, with tips like a tree frog's."""
    p = Piece('AlienHands')
    shapes = {'Open': (13.0, (12, 16, 18), (-0.85, -0.25, 0.55), (8, 16, 14)), 'Grip': (7.0, (26, 44, 40), (-0.62, -0.74, 0.50), (6, 30, 30)), 'Fist': (2.0, (66, 88, 66), (-0.42, -0.55, 0.62), (4, 56, 44))}
    for name, (spread, curl, thumb, bent) in shapes.items():
        p.part = 'Hand' + name
        s = [((0, 0, -0.02), (0, 0, 0.03), 0.024, 0.027), ((0.0, 0.002, 0.062), (0.038, 0.018, 0.052)), ((-0.018, -0.006, 0.045), (0.018, 0.016, 0.034))]
        def more(one, r):
            tip = Vector(one[-1][1]); s.extend(one); s.append((tuple(tip), r)); w = (tip - Vector(one[-1][0])).normalized(); up = Vector((0, 1, 0)); up = up - w * up.dot(w)
            if up.length < 0.3: up = Vector(one[-2][1]) - Vector(one[-2][0]); up = up - w * up.dot(w)
            up.normalize(); p.ball(G(*(tip + up * r * 0.62)), (r * 0.66, r * 0.66, r * 0.55), 'Skin', HIDE_DARK, seg=10)
        for i, (x, l) in enumerate(((-0.025, 0.94), (0.0, 1.06), (0.025, 0.90))):
            a = math.radians(spread * (i - 1))
            more(finger((x, 0.002, 0.104), (math.sin(a), 0, math.cos(a)), (0, -1, 0), (0.062 * l, 0.048 * l, 0.040 * l), curl, 0.0122), 0.0165)
            p.ball(G(x * 1.1, 0.0165, 0.100), (0.0075, 0.0075, 0.005), 'Skin', HIDE_DARK, seg=8)
        more(finger((-0.024, -0.005, 0.034), thumb, (0.55, -0.55, 0.45), (0.050, 0.042, 0.034), bent, 0.0126), 0.0170)
        p.soft(s, 'Skin', HIDE_ALIEN, voxel=0.0048, smooth=4, faces=1700)
    p.part = 'Body'
    return p


def cow():
    """About 2.2 m long, standing at y = 0: barrel of a body, thin legs, eyes that saw it coming. Its patches are the shader's. Head and tail swing from where they're joined on, legs from the hip."""
    p = Piece('Cow'); white, dark, pink, horn = I('cow'), I('cowdark'), I('blush'), I('cream')
    p.part = 'Body'
    p.soft([((0, 1.05, -0.50), (0, 1.03, 0.42), 0.335, 0.325), ((0, 0.90, -0.05), (0.400, 0.36, 0.62)), ((0, 1.27, -0.62), (0, 1.25, 0.50), 0.115, 0.125), ((0, 1.10, 0.55), (0, 1.29, 0.90), 0.235, 0.160), ((0, 0.86, 0.62), (0.13, 0.24, 0.13)), ((0.19, 1.27, -0.66), (0.10, 0.085, 0.13)), ((-0.19, 1.27, -0.66), (0.10, 0.085, 0.13)),
            ((0.17, 0.84, 0.50), (0.15, 0.28, 0.17)), ((-0.17, 0.84, 0.50), (0.15, 0.28, 0.17)), ((0.19, 0.90, -0.62), (0.17, 0.34, 0.24)), ((-0.19, 0.90, -0.62), (0.17, 0.34, 0.24))], 'Hide', white, voxel=0.034, faces=2600, smooth=6)
    p.soft([((0, 0.60, -0.42), (0.175, 0.13, 0.19))] + [((x, 0.54, z), (x * 1.15, 0.42, z), 0.030, 0.021) for x in (-0.07, 0.07) for z in (-0.35, -0.50)], 'Skin', pink, voxel=0.018, faces=460)
    p.part = 'Head'; p.pivots['Head'] = G(0, 1.32, 0.86)
    p.soft([((0, 1.38, 1.03), (0.155, 0.155, 0.165)), ((0, 1.31, 1.10), (0, 1.17, 1.32), 0.125, 0.105), ((0, 1.32, 0.86), (0, 1.36, 1.0), 0.135, 0.13)], 'Hide', white, voxel=0.021, faces=1000, smooth=4)
    p.soft([((0, 1.130, 1.370), (0.128, 0.092, 0.092)), ((0.055, 1.140, 1.395), (0.060, 0.060, 0.060)), ((-0.055, 1.140, 1.395), (0.060, 0.060, 0.060)), ((0, 1.065, 1.350), (0.085, 0.040, 0.075))], 'Skin', pink, voxel=0.015, faces=460)
    for s in (-1, 1):
        p.ball(G(0.112 * s, 1.415, 1.135), (0.046, 0.034, 0.052), 'Plain', I('white'), seg=16, rot=(0, 0, -30 * s), gloss=0.1); p.ball(G(0.122 * s, 1.408, 1.166), (0.021, 0.012, 0.026), 'Plain', I('eye'), seg=12, rot=(0, 0, -30 * s), gloss=0.1)
        p.soft([((0.070 * s, 1.462, 1.150), (0.160 * s, 1.455, 1.100), 0.018, 0.014)], 'Hide', white, voxel=0.010, faces=110)  # lids
        p.soft([((0.052 * s, 1.150, 1.452), (0.020, 0.014, 0.012))], 'Plain', I('eye'), voxel=0.007, faces=70)
        p.soft([((0.13 * s, 1.44, 0.96), (0.29 * s, 1.41, 0.93), 0.034, 0.058), ((0.29 * s, 1.41, 0.93), (0.40 * s, 1.35, 0.92), 0.058, 0.016)], 'Plain', dark, voxel=0.014, faces=200)
        p.soft([((0.20 * s, 1.415, 0.965), (0.33 * s, 1.375, 0.95), 0.016, 0.030)], 'Skin', pink, voxel=0.010, faces=120)
        p.tube([G(0.080 * s, 1.50, 0.99), G(0.150 * s, 1.57, 0.99), G(0.160 * s, 1.66, 1.03)], [0.030, 0.023, 0.005], 'Plain', horn, seg=9, smooth_path=3)
    p.box(G(0.315, 1.350, 0.975), (0.070, 0.010, 0.085), 'Paint', I('gold'), bevel=0.006, rot=(0, 0, 8))  # its number
    p.soft([((0.0, 1.535, 1.02), (0.02, 1.52, 1.13), 0.046, 0.020), ((0.03, 1.53, 1.01), (0.075, 1.50, 1.11), 0.036, 0.012), ((-0.03, 1.53, 1.01), (-0.060, 1.49, 1.12), 0.038, 0.012)], 'Hay', dark, voxel=0.011, faces=240)  # a quiff
    p.tube([G(-0.085, 1.080, 1.415), G(-0.03, 1.066, 1.440), G(0.03, 1.066, 1.440), G(0.085, 1.080, 1.415)], 0.008, 'Plain', I('eye'), seg=5, smooth_path=2)
    p.ring(G(0, 1.265, 0.845), 0.186, 0.024, 'Cloth', I('red'), seg=26, sides=7, rot=(60, 0, 0)); p.lathe([(0.062, 0.0), (0.060, 0.02), (0.040, 0.085), (0.018, 0.10), (0, 0.10)], 'Metal', I('gold'), c=G(0, 0.985, 0.965), seg=14); p.ball(G(0, 0.980, 0.965), 0.018, 'Plain', I('eye'), seg=8)
    p.part = 'Tail'; p.pivots['Tail'] = G(0, 1.28, -0.82)
    p.tube([G(0, 1.28, -0.80), G(0, 1.18, -0.92), G(0, 0.90, -0.94), G(0, 0.66, -0.92)], [0.034, 0.025, 0.019, 0.017], 'Hide', white, seg=8, smooth_path=3); p.soft([((0, 0.68, -0.92), (0, 0.58, -0.92), 0.030, 0.050), ((0, 0.58, -0.92), (0.01, 0.42, -0.93), 0.050, 0.010)], 'Hay', dark, voxel=0.012, faces=140)
    for name, z, hip in (('LegF', 0.52, 0.80), ('LegB', -0.62, 0.86)):
        p.part = name; p.pivots[name] = G(0, hip, z)
        back = -0.05 if name == 'LegB' else 0.0
        p.soft([((0, hip, z), (0, 0.46, z + back), 0.118, 0.066), ((0, 0.46, z + back), (0, 0.11, z), 0.060, 0.048), ((0, 0.45, z + back), 0.074), ((0, 0.15, z), 0.060)], 'Hide', white, voxel=0.019, faces=300, smooth=4)
        p.lathe([(0.078, 0.0), (0.062, 0.115), (0.0, 0.120)], 'Plain', I('eye'), c=G(0, 0.0, z + 0.01), seg=14)
    p.part = 'Body'
    return p


def pose(p, h, d, arms, legs, lean=0.0):
    """Put together, for a picture. arms and legs: for the left and the right, which way each bone goes."""
    whole = Piece('Posed')
    put_ = lambda *a: limb(whole, *a)
    hip = d['hip']
    put_(p, 'Torso', (0, hip, 0), (0, 0, 1), (0, 1, 0)); put_(p, 'Head', (0, hip + d['neck'], 0.005), (0, 0, 1), (0, 1, 0))
    for s, (up, fo, hand), (t, u) in zip((-1, 1), arms, legs):
        a = Vector((d['wide'] * s, hip + d['shoulder'], 0)); up, fo = Vector(up).normalized(), Vector(fo).normalized()
        put_(p, 'UpperArm', a, up, (0, 0, -1), s < 0); q = a + up * d['upper']
        put_(p, 'Forearm', q, fo, (0.3 * s, 0.3, -1), s < 0); c = q + fo * d['fore']
        if s > 0 and any(k[0] == 'Emitter' for k in p.bins):
            put_(p, 'Emitter', q, fo, (0.3 * s, 0.3, -1), False)
        put_(h, 'Hand' + hand, c, fo, (0, 1, 0.2), s < 0)
        q = Vector((d['hips'] * s, hip - 0.02, 0)); t, u = Vector(t).normalized(), Vector(u).normalized(); k = q + t * d['thigh']
        put_(p, 'Thigh', q, t, (0, 0, 1), s < 0); put_(p, 'Shin', k, u, (0, 0, 1), s < 0); put_(p, 'Foot', k + u * d['shin'], (0.2 * s, 0, 1), (0, 1, 0), s < 0)
    return whole


def standing(who):
    if who == 'farmer':
        return pose(light(farmer()), light(farmer_hands()), FARMER, [((-0.35, -1, 0.1), (0.1, -0.7, 0.7), 'Fist'), ((0.3, -0.9, 0.35), (-0.1, 0.35, 1), 'Grip')], [((-0.08, -1, -0.12), (-0.02, -1, -0.15)), ((0.10, -1, 0.15), (0.02, -1, -0.2))])
    return pose(light(alien()), light(alien_hands()), ALIEN, [((-0.35, -1, 0.15), (-0.15, -0.6, 0.8), 'Open'), ((0.4, -0.7, 0.5), (0.0, 0.25, 1), 'Open')], [((-0.10, -1, -0.10), (-0.02, -1, -0.2)), ((0.12, -1, 0.25), (0.02, -1, -0.15))])


def whole(p, part='All'):
    q = Piece('w'); q.merge(p, Matrix.Identity(4), part=part); return q
