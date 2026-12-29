"""The farmer, the alien, their hands, and a cow. One mesh for each limb, which TakenBody.cs poses.

As in Dumpster Dive, every limb runs along +z of its own axes from the joint it hangs on, with +y to the outside of the elbow or the
front of the knee; torso and head stand upright. Given in the game's axes. The lengths are in TakenPose.cs too."""
import importlib.util
from yard import *
from inks import I
from mathutils.bvhtree import BVHTree

_spec = importlib.util.spec_from_file_location('diver', os.path.join(HERE, '..', 'Dump', 'diver.py'))
_diver = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(_diver)
finger, light, limb = _diver.finger, _diver.light, _diver.limb

#          upper arm, forearm, thigh, shin, hip, hip to shoulder, shoulder's width, hip to neck
FARMER = dict(upper=0.28, fore=0.26, thigh=0.42, shin=0.42, hip=0.93, shoulder=0.43, wide=0.215, neck=0.555, hips=0.095)
ALIEN = dict(upper=0.38, fore=0.42, thigh=0.53, shin=0.54, hip=1.14, shoulder=0.47, wide=0.185, neck=0.60, hips=0.085)

DENIM, BOOT = I('denim'), I('leather')
HIDE_ALIEN, HIDE_DARK, SUIT, CHROME = I('hide'), I('hidedark'), I('suit'), I('hull')


def limbs(p, joints):
    """joints: part -> shapes for soft() with its other arguments."""
    for part, (shapes, mat, col, k) in joints.items():
        p.part = part
        p.soft(shapes, mat, col, **k)


def farmer():
    """Wiry, with a belly, and a face that has seen some weather. Everything a comic would draw a line round is a piece of its own."""
    p = Piece('Farmer')
    denim, shirt, straw, grey, skin, nose = DENIM, '#ffffff', I('hay'), I('stone'), I('skin'), I('blush')

    # ---- torso
    p.part = 'Torso'
    trunk = [((0, 0.0, 0.0), (0.172, 0.12, 0.134)), ((0, 0.11, 0.050), (0.188, 0.15, 0.172)), ((0, 0.30, 0.012), (0.186, 0.16, 0.134)), ((0, 0.40, 0.0), (0.165, 0.10, 0.10)), ((0.12, 0.42, 0), (0.210, 0.43, 0), 0.088, 0.082), ((-0.12, 0.42, 0), (-0.210, 0.43, 0), 0.088, 0.082), ((0, 0.42, 0), (0, 0.54, 0.005), 0.070, 0.055)]
    p.soft(trunk, 'Check', shirt, voxel=0.0145, faces=1500)
    p.soft([((0, -0.01, 0.0), (0.184, 0.13, 0.146)), ((0, 0.10, 0.052), (0.195, 0.13, 0.180))], 'Cloth', denim, voxel=0.016, faces=800)
    def bib(x, y, out=0.012):
        t = 1 - ((x / 0.190) ** 2)
        return Vector((x, y, 0.012 + (0.138 + 0.036 * max(0, 1 - abs(y - 0.17) / 0.14)) * math.sqrt(max(0.05, t)) + out))
    def patch(x0, x1, y0, y1, col, out, nx=8, ny=6, thick=0.010):
        front = [G(*bib(x0 + (x1 - x0) * i / nx, y0 + (y1 - y0) * j / ny, out)) for j in range(ny + 1) for i in range(nx + 1)]; back = [G(*bib(x0 + (x1 - x0) * i / nx, y0 + (y1 - y0) * j / ny, out - thick)) for j in range(ny + 1) for i in range(nx + 1)]
        n, w = len(front), nx + 1; faces = [(j * w + i + w, j * w + i + w + 1, j * w + i + 1, j * w + i) for j in range(ny) for i in range(nx)]
        ring = [i for i in range(w)] + [j * w + nx for j in range(1, ny + 1)] + [ny * w + i for i in range(nx - 1, -1, -1)] + [j * w for j in range(ny - 1, 0, -1)]
        p.mesh(front + back, faces + [(ring[k], ring[(k + 1) % len(ring)], ring[(k + 1) % len(ring)] + n, ring[k] + n) for k in range(len(ring))], 'Cloth', col, smooth=60)
    patch(-0.118, 0.118, 0.17, 0.385, denim, 0.016); patch(-0.062, 0.062, 0.235, 0.335, I('blue'), 0.026, 4, 3); patch(-0.066, 0.066, 0.318, 0.345, denim, 0.034, 4, 1)
    p.tube([G(0.030, 0.33, 0.175), G(0.034, 0.385, 0.182)], 0.010, 'Paint', I('gold'), seg=6)  # a pencil
    for s in (-1, 1):
        p.tube([G(0.092 * s, 0.355, 0.150), G(0.098 * s, 0.445, 0.112), G(0.102 * s, 0.516, 0.02), G(0.092 * s, 0.478, -0.092), G(0.05 * s, 0.32, -0.143), G(0.02 * s, 0.15, -0.142)], 0.027, 'Cloth', denim, seg=8, flat=0.38, smooth_path=4)
        p.ball(G(0.092 * s, 0.362, 0.166), (0.021, 0.012, 0.021), 'Metal', I('gold'), seg=12)
    p.soft([((0, 0.508, 0.012), (0.088, 0.034, 0.082)), ((0, 0.480, 0.070), (0.055, 0.040, 0.030)), ((0, 0.440, 0.105), (0.030, 0.038, 0.018))], 'Cloth', I('red'), voxel=0.010, faces=420)  # neckerchief
    p.soft([((0.02, 0.520, -0.080), (0.085, 0.500, -0.115), 0.020, 0.010), ((-0.02, 0.520, -0.080), (-0.080, 0.485, -0.120), 0.020, 0.010), ((0, 0.518, -0.080), 0.024)], 'Cloth', I('red'), voxel=0.008, faces=180)  # and its knot

    # ---- head
    p.part = 'Head'
    p.soft([((0, 0.118, -0.005), (0.090, 0.112, 0.104)), ((0, 0.055, 0.030), (0.070, 0.066, 0.076)), ((0, 0.006, 0.058), (0.044, 0.032, 0.040)), ((0, -0.05, -0.012), (0, 0.05, -0.008), 0.056, 0.060),
            ((0.054, 0.072, 0.070), (0.027, 0.024, 0.026)), ((-0.054, 0.072, 0.070), (0.027, 0.024, 0.026)), ((0.045, 0.136, 0.082), (0.030, 0.014, 0.022)), ((-0.045, 0.136, 0.082), (0.030, 0.014, 0.022))], 'Skin', skin, voxel=0.0075, faces=1500)
    p.soft([((0, 0.105, 0.098), (0, 0.082, 0.128), 0.015, 0.025), ((0.018, 0.070, 0.114), 0.014), ((-0.018, 0.070, 0.114), 0.014)], 'Skin', nose, voxel=0.006, faces=320)
    for s in (-1, 1):
        p.soft([((0.094 * s, 0.092, -0.006), (0.012, 0.038, 0.024)), ((0.096 * s, 0.062, 0.000), (0.010, 0.014, 0.012))], 'Skin', nose, voxel=0.006, faces=160)
        p.ball(G(0.036 * s, 0.110, 0.084), (0.0205, 0.0165, 0.0185), 'Plain', I('white'), seg=14, gloss=0.1); p.ball(G(0.030 * s, 0.109, 0.1010), (0.0078, 0.005, 0.0088), 'Plain', I('eye'), seg=10, gloss=0.1)
        p.soft([((0.010 * s, 0.138, 0.106), (0.040 * s, 0.149, 0.100), 0.013, 0.015), ((0.040 * s, 0.149, 0.100), (0.070 * s, 0.136, 0.074), 0.014, 0.007)], 'Hay', grey, voxel=0.005, faces=170)
        p.soft([((0.006 * s, 0.050, 0.114), (0.036 * s, 0.040, 0.104), 0.0165, 0.0165), ((0.036 * s, 0.040, 0.104), (0.062 * s, 0.006, 0.082), 0.016, 0.008), ((0.062 * s, 0.006, 0.082), (0.066 * s, -0.018, 0.072), 0.008, 0.003)], 'Hay', grey, voxel=0.005, faces=300)  # moustache
        p.soft([((0.082 * s, 0.125, 0.014), (0.080 * s, 0.040, 0.030), 0.016, 0.011), ((0.080 * s, 0.150, -0.02), (0.018, 0.035, 0.036))], 'Hay', grey, voxel=0.007, faces=200)
    p.soft([((0, 0.085, -0.062), (0.084, 0.070, 0.054)), ((0.03, 0.022, -0.080), (0.030, 0.026, 0.022)), ((-0.03, 0.018, -0.078), (0.028, 0.026, 0.022))], 'Hay', grey, voxel=0.010, faces=300)
    p.tube([G(0.030, 0.020, 0.100), G(0.058, 0.010, 0.128), G(0.086, 0.004, 0.158)], [0.0035, 0.0035, 0.0030], 'Hay', I('straw'), seg=5)  # a straw between his teeth
    # the hat: straw, with a brim that has been sat on
    bent = lambda a, t: 1 + (0.060 * math.sin(a * 2 + 1.2) + 0.022 * math.sin(a * 5 + 0.4) + 0.012 * math.sin(a * 13)) * (t < 0.4)
    p.lathe([(0.226, -0.022), (0.230, -0.012), (0.220, -0.004), (0.170, 0.014), (0.120, 0.022), (0.106, 0.036), (0.101, 0.082), (0.088, 0.116), (0.066, 0.132), (0.045, 0.122), (0.0, 0.116)], 'Hay', straw, c=G(0, 0.168, -0.012), rot=(-9, 0, 0), seg=40, caps=False, wave=bent)
    p.lathe([(0.100, 0.014), (0.165, 0.004), (0.226, -0.022)], 'Hay', I('wood'), c=G(0, 0.168, -0.012), rot=(-9, 0, 0), seg=40, caps=False, wave=lambda a, t: bent(a, 0.4 if t < 0.3 else 0.0))
    p.lathe([(0.1160, 0.021), (0.1120, 0.044), (0.1075, 0.056)], 'Team', '#ffffff', c=G(0, 0.168, -0.012), rot=(-9, 0, 0), seg=40, caps=False)

    limbs(p, {
        'UpperArm': ([((0, 0, -0.005), (0, 0, FARMER['upper']), 0.077, 0.062), ((0, -0.010, 0.13), (0.062, 0.070, 0.085))], 'Check', shirt, dict(voxel=0.0115, faces=420)),
        'Forearm': ([((0, 0, 0.09), (0, 0, FARMER['fore']), 0.044, 0.032), ((0, 0.003, 0.12), (0.048, 0.049, 0.07))], 'Skin', skin, dict(voxel=0.010, faces=360)),
        'Thigh': ([((0, 0, 0), (0, 0, FARMER['thigh']), 0.108, 0.080), ((0, -0.012, 0.12), (0.100, 0.104, 0.13))], 'Cloth', denim, dict(voxel=0.015, faces=420)),
        'Shin': ([((0, 0, 0), (0, 0, FARMER['shin'] - 0.06), 0.080, 0.078), ((0, -0.016, 0.13), (0.066, 0.068, 0.11))], 'Cloth', denim, dict(voxel=0.013, faces=420)),
    })
    p.part = 'Forearm'
    p.soft([((0, 0, 0), (0, 0, 0.075), 0.062, 0.060)], 'Check', shirt, voxel=0.011, faces=240); p.ring(G(0, 0, 0.086), 0.052, 0.014, 'Cloth', I('white'), seg=20, sides=8, rot=(90, 0, 0))
    p.ring(G(0, 0, FARMER['fore'] - 0.028), 0.0325, 0.0075, 'Cloth', I('leather'), seg=16, sides=6, rot=(90, 0, 0)); p.ball(G(0, 0.0385, FARMER['fore'] - 0.028), (0.015, 0.015, 0.007), 'Metal', I('gold'), seg=12)  # a watch
    p.part = 'Thigh'
    p.soft([((0.055, -0.080, 0.05), (0.045, 0.030, 0.055))], 'Cloth', I('blue'), voxel=0.012, faces=140)  # a back pocket
    p.part = 'Shin'
    p.ring(G(0, 0, FARMER['shin'] - 0.062), 0.080, 0.018, 'Cloth', I('stone'), seg=20, sides=8, rot=(90, 0, 0))
    p.soft([((0, 0.066, 0.02), (0.046, 0.022, 0.055))], 'Cloth', I('red'), voxel=0.010, faces=160)  # a patch on the knee
    p.part = 'Foot'  # from the ankle: +z ahead, +y up
    p.soft([((0, 0.05, -0.015), (0, -0.02, -0.01), 0.055, 0.058), ((0, -0.035, 0.0), (0, -0.050, 0.12), 0.054, 0.054), ((0, -0.048, 0.140), (0.057, 0.042, 0.050))], 'Cloth', BOOT, voxel=0.0115, faces=460, gloss=0.35)
    p.soft([((0, -0.084, -0.02), (0.056, 0.016, 0.046)), ((0, -0.084, 0.08), (0.060, 0.015, 0.106))], 'Plain', I('eye'), voxel=0.010, faces=180)
    for i in range(3): p.tube([G(-0.022, 0.012 - 0.016 * i, 0.050 + 0.018 * i), G(0.022, 0.012 - 0.016 * i, 0.050 + 0.018 * i)], 0.005, 'Cloth', I('cream'), seg=5)  # laces
    # where on the cloth a spot is, in metres, which the shader's checks go by; the same on both sides, so that there's no seam
    for (part, mat), b in p.bins.items():
        if mat == 'Check':
            for k, i in enumerate(i for f in b['f'] for i in f):
                x, y, z = -b['v'][i][0], b['v'][i][2], -b['v'][i][1]
                b['uv'][k] = (abs(math.atan2(x, z)) * 0.17, y) if part == 'Torso' else (abs(math.atan2(x, y)) * 0.06, z)
    p.part = 'Body'
    return p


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


def alien():
    """Something from the cover of a very old magazine: all skull and eyes, in a purple suit with a high collar. Gauntlets, boots and belt are in the player's colour."""
    p = Piece('Alien')
    skin, dark, suit, chrome, deep = HIDE_ALIEN, HIDE_DARK, SUIT, CHROME, I('hullshade')
    glow = lambda p, pts, r=0.0045: p.tube([G(*q) for q in pts], r, 'Glow', '#ff00ff', seg=5, smooth_path=3, caps=False)  # this pink is what the shader swaps for the player's own colour
    own = lambda shapes, **k: p.soft(shapes, 'Team', '#ffffff', **k)

    p.part = 'Torso'
    p.soft([((0, 0.0, 0.0), (0.122, 0.10, 0.096)), ((0, 0.14, 0.0), (0.090, 0.14, 0.076)), ((0, 0.33, 0.004), (0.152, 0.15, 0.112)), ((0, 0.42, -0.01), (0.124, 0.08, 0.088)), ((0.09, 0.455, -0.005), (0.18, 0.465, -0.005), 0.062, 0.058), ((-0.09, 0.455, -0.005), (-0.18, 0.465, -0.005), 0.062, 0.058)], 'Cloth', suit, voxel=0.0125, faces=1500, gloss=0.45)
    p.soft([((0, 0.46, -0.012), (0, 0.63, 0.012), 0.044, 0.039)], 'Skin', skin, voxel=0.010, faces=220)
    # the collar: high behind, open in front
    n = 28; tall = lambda a: 0.075 + 0.135 * (0.5 - 0.5 * math.cos(a)) ** 1.5
    rim = [2 * math.pi * (0.11 + 0.78 * i / n) for i in range(n + 1)]; one = []
    for off in (0.0, 0.010):
        for t in (0.0, 0.5, 1.0): one += [G(math.sin(a) * (0.088 + off + 0.058 * t * t + 0.02 * t), 0.475 + tall(a) * t, -0.012 + math.cos(a) * (0.080 + off + 0.066 * t * t + 0.02 * t)) for a in rim]
    w = n + 1; faces = [(j * w + i, j * w + i + 1, j * w + w + i + 1, j * w + w + i) for j in (0, 1) for i in range(n)]
    p.mesh(one[:3 * w], faces + [f[::-1] for f in faces], 'Cloth', I('gold'), smooth=80)
    p.mesh(one[3 * w:], faces + [f[::-1] for f in faces], 'Cloth', suit, smooth=80)
    p.tube([one[2 * w + i].lerp(one[5 * w + i], 0.5) for i in range(w)], 0.0085, 'Metal', I('gold'), seg=6)
    # breastplate, with a lamp in it
    def front(x, y, out=0.0): return G(x, y, 0.004 + 0.112 * math.sqrt(max(0.04, 1 - (x / 0.165) ** 2 - ((y - 0.33) / 0.185) ** 2)) + out)
    for col, k, out, kind in ((I('gold'), 1.0, 0.010, 'Cloth'), (suit, 0.80, 0.017, 'Cloth')):
        shape = [(-0.118, 0.425), (0.0, 0.400), (0.118, 0.425), (0.085, 0.310), (0.0, 0.205), (-0.085, 0.310)]; cy = 0.335; pts, m = [], 6
        edge = [((a[0] + (b[0] - a[0]) * i / m) * k, cy + (a[1] + (b[1] - a[1]) * i / m - cy) * k) for a, b in zip(shape, shape[1:] + shape[:1]) for i in range(m)]
        rows = [[front(x * r, cy + (y - cy) * r, out if r < 1 else out - 0.012) for x, y in edge] for r in (0.35, 0.70, 0.985, 1.0)]; e = len(edge); vs = [front(0, cy, out)] + [v for row in rows for v in row]
        fs = [(0, 1 + i, 1 + (i + 1) % e) for i in range(e)] + [(1 + j * e + i, 1 + j * e + e + i, 1 + j * e + e + (i + 1) % e, 1 + j * e + (i + 1) % e) for j in range(3) for i in range(e)]
        p.mesh(vs, fs + [f[::-1] for f in fs], kind, col, smooth=50)
    p.lathe([(0.0, 0.014), (0.022, 0.011), (0.032, 0.0)], 'Glow', '#ff00ff', c=G(0, 0.345, 0.128), rot=(90, 0, 0), seg=20, caps=False); p.ring(G(0, 0.345, 0.128), 0.036, 0.009, 'Metal', I('gold'), rot=(90, 0, 0), seg=22, sides=8)
    for s in (-1, 1):
        # shoulders that stick out, in the player's colour, and hoses from the back
        p.lathe([(0.100, -0.012), (0.106, 0.000), (0.098, 0.020), (0.070, 0.044), (0.035, 0.056), (0.0, 0.060)], 'Team', '#ffffff', c=G(0.190 * s, 0.478, -0.005), rot=(0, 24 * s, 0), seg=26, caps=False)
        p.lathe([(0.0, -0.010), (0.100, -0.012)], 'Cloth', suit, c=G(0.190 * s, 0.478, -0.005), rot=(0, 24 * s, 0), seg=26, caps=False)
        p.tube([G(0.055 * s, 0.215, 0.080), G(0.120 * s, 0.200, 0.060), G(0.140 * s, 0.240, -0.030), G(0.085 * s, 0.320, -0.110)], 0.014, 'Metal', I('steel'), seg=8, smooth_path=4)
        p.ring(G(0.128 * s, 0.205, 0.040), 0.016, 0.006, 'Metal', I('gold'), seg=12, sides=5, rot=(0, 0, 60 * s))
    p.soft([((0, 0.32, -0.115), (0.075, 0.095, 0.040))], 'Metal', deep, voxel=0.012, faces=260); glow(p, [(-0.035, 0.36, -0.156), (0.035, 0.36, -0.156)], 0.007); glow(p, [(-0.035, 0.33, -0.156), (0.035, 0.33, -0.156)], 0.007)
    p.lathe([(0.112, -0.026), (0.128, -0.020), (0.128, 0.020), (0.112, 0.026)], 'Team', '#ffffff', c=G(0, 0.02, 0.0), seg=28, caps=False, wave=lambda a, t: 1 - 0.16 * abs(math.sin(a)) ** 2)
    p.lathe([(0.0, 0.014), (0.030, 0.012), (0.038, 0.0)], 'Metal', I('gold'), c=G(0, 0.02, 0.108), rot=(90, 0, 0), seg=6, caps=False)
    for s in (-1, 1): p.box(G(0.085 * s, 0.012, 0.088), (0.042, 0.026, 0.055), 'Metal', I('gold'), bevel=0.008, rot=(0, 0, -32 * s))

    p.part = 'Head'
    p.soft([((0, 0.270, -0.035), (0.186, 0.170, 0.205)), ((0.070, 0.330, -0.020), (0.110, 0.095, 0.150)), ((-0.070, 0.330, -0.020), (0.110, 0.095, 0.150)), ((0, 0.185, 0.030), (0.142, 0.125, 0.128)), ((0, 0.078, 0.058), (0.070, 0.082, 0.074)), ((0, 0.014, 0.082), (0.034, 0.030, 0.034)), ((0, -0.02, 0.0), (0, 0.10, 0.0), 0.040, 0.050),
            ((0.066, 0.104, 0.092), (0.034, 0.022, 0.032)), ((-0.066, 0.104, 0.092), (0.034, 0.022, 0.032)), ((0.030, 0.246, 0.140), (0.105, 0.272, 0.112), 0.022, 0.018), ((-0.030, 0.246, 0.140), (-0.105, 0.272, 0.112), 0.022, 0.018)], 'Skin', skin, voxel=0.0095, faces=2400)
    for s in (-1, 1):
        turn = (14, 30 * s, -34 * s); mid = Vector((0.074 * s, 0.178, 0.118))
        p.ball(G(*mid), (0.087, 0.036, 0.060), 'Skin', dark, seg=26, rot=turn); p.ball(G(*(mid + Vector((0.006 * s, 0, 0.012)))), (0.078, 0.036, 0.052), 'Glass', I('eye'), seg=26, rot=turn, gloss=0.1)
        p.ball(G(*(mid + Vector((-0.004 + 0.018 * s, 0.024, 0.046)))), (0.020, 0.006, 0.011), 'Plain', I('white'), seg=12, rot=turn, gloss=0.1)
        p.ball(G(0.011 * s, 0.079, 0.1325), (0.0045, 0.005, 0.0085), 'Plain', I('eye'), seg=8)
    skull = p.bins[('Head', 'Skin')]; tree = BVHTree.FromPolygons(skull['v'], skull['f']); mid = G(0, 0.27, -0.035)
    for s in (-1, 1):  # spots, where the skull happens to be
        for x, y, z, r in ((0.120, 0.375, 0.070, 0.024), (0.150, 0.330, 0.050, 0.014), (0.085, 0.420, 0.040, 0.013), (0.165, 0.290, -0.03, 0.019), (0.120, 0.400, -0.06, 0.026), (0.070, 0.430, -0.09, 0.015), (0.10, 0.36, -0.18, 0.022), (0.15, 0.30, -0.13, 0.013)):
            way = (G(x * s, y, z) - mid).normalized(); q, n, _, _ = tree.ray_cast(mid + way * 0.6, -way)
            if q: p.ball(q, (r, r * 0.8, 0.0045), 'Skin', dark, seg=14, rot=tuple(math.degrees(a) for a in n.to_track_quat('Z', 'Y').to_euler()))
    p.tube([G(-0.036, 0.034, 0.108), G(-0.016, 0.036, 0.117), G(0, 0.034, 0.119), G(0.016, 0.036, 0.117), G(0.036, 0.034, 0.108)], [0.002, 0.0045, 0.0045, 0.0045, 0.002], 'Plain', I('eye'), seg=6, smooth_path=2)

    limbs(p, {
        'UpperArm': ([((0, 0, -0.005), (0, 0, ALIEN['upper']), 0.050, 0.036), ((0, -0.006, 0.13), (0.045, 0.048, 0.09))], 'Cloth', suit, dict(voxel=0.0095, faces=420, gloss=0.45)),
        'Forearm': ([((0, 0, 0), (0, 0, ALIEN['fore'] - 0.10), 0.038, 0.030)], 'Cloth', suit, dict(voxel=0.0085, faces=260, gloss=0.45)),
        'Thigh': ([((0, 0, 0), (0, 0, ALIEN['thigh']), 0.078, 0.048), ((0, -0.006, 0.15), (0.072, 0.078, 0.15))], 'Cloth', suit, dict(voxel=0.012, faces=460, gloss=0.45)),
        'Shin': ([((0, 0, 0), (0, 0, 0.24), 0.049, 0.044)], 'Cloth', suit, dict(voxel=0.010, faces=260, gloss=0.45)),
    })
    p.part = 'UpperArm'
    for z in (0.17, 0.205): p.ring(G(0, 0, z), 0.047 - 0.03 * (z - 0.17), 0.007, 'Metal', I('gold'), seg=18, sides=6, rot=(90, 0, 0))
    p.part = 'Forearm'  # a gauntlet that opens towards the elbow
    f = ALIEN['fore']; p.lathe([(0.074, 0.115), (0.078, 0.122), (0.062, 0.17), (0.046, 0.25), (0.036, f - 0.045), (0.038, f - 0.012), (0.030, f - 0.004)], 'Team', '#ffffff', c=G(0, 0, 0), rot=(90, 0, 0), seg=24, caps=False)
    p.lathe([(0.034, 0.150), (0.074, 0.115)], 'Plain', I('eye'), c=G(0, 0, 0), rot=(90, 0, 0), seg=24, caps=False); p.ring(G(0, 0, 0.120), 0.076, 0.0075, 'Metal', I('gold'), seg=26, sides=6, rot=(90, 0, 0)); p.ring(G(0, 0, f - 0.030), 0.037, 0.0075, 'Metal', I('gold'), seg=20, sides=6, rot=(90, 0, 0))
    p.part = 'Thigh'; glow(p, [(0.073, 0.0, 0.05), (0.079, 0.0, 0.2), (0.053, 0.0, 0.48)], 0.006)
    p.part = 'Shin'  # boots to the knee
    k = ALIEN['shin']; p.lathe([(0.070, 0.165), (0.074, 0.173), (0.060, 0.23), (0.050, 0.34), (0.040, 0.47), (0.044, k + 0.01)], 'Team', '#ffffff', c=G(0, 0, 0), rot=(90, 0, 0), seg=24, caps=False)
    p.lathe([(0.040, 0.19), (0.070, 0.165)], 'Plain', I('eye'), c=G(0, 0, 0), rot=(90, 0, 0), seg=24, caps=False); p.ring(G(0, 0, 0.171), 0.072, 0.0075, 'Metal', I('gold'), seg=26, sides=6, rot=(90, 0, 0)); p.soft([((0, 0.026, 0.0), (0.042, 0.036, 0.058))], 'Metal', I('gold'), voxel=0.009, faces=140)
    p.part = 'Foot'
    own([((0, 0.03, -0.01), (0, -0.02, 0.0), 0.040, 0.042), ((0, -0.03, -0.02), (0, -0.056, 0.13), 0.042, 0.038)] + [((0.020 * i, -0.056, 0.12), (0.058 * i, -0.070, 0.250 - 0.02 * abs(i)), 0.030, 0.024) for i in (-1, 0, 1)], voxel=0.0085, faces=620, gloss=0.45)
    p.soft([((0, -0.088, -0.02), (0.040, 0.012, 0.040)), ((0, -0.088, 0.09), (0.052, 0.011, 0.10))], 'Plain', I('eye'), voxel=0.009, faces=160)
    # the ray, on the right wrist: its own part
    p.part = 'Emitter'; h = 0.066
    p.lathe([(0.0, f - 0.235), (0.020, f - 0.230), (0.026, f - 0.200), (0.026, f - 0.110), (0.018, f - 0.095), (0.018, f - 0.045), (0.034, f - 0.020), (0.036, f - 0.008), (0.020, f - 0.012), (0.0, f - 0.012)], 'Metal', chrome, c=G(0, h, 0), rot=(90, 0, 0), seg=20, caps=False)
    p.soft([((0, 0.040, f - 0.20), (0, 0.040, f - 0.12), 0.016, 0.016)], 'Metal', deep, voxel=0.006, faces=120)
    for i in range(3):
        p.ring(G(0, h, f - 0.085 + i * 0.017), 0.024 + 0.003 * i, 0.0052, 'Glow', '#ff00ff', rot=(90, 0, 0), seg=18, sides=6)
    p.ball(G(0, h, f - 0.006), 0.017, 'Glow', '#ff00ff', seg=12)
    p.tube([G(0, h + 0.026, f - 0.17), G(0, h + 0.060, f - 0.18)], [0.006, 0.003], 'Metal', I('gold'), seg=6); p.ball(G(0, h + 0.062, f - 0.18), 0.010, 'Glow', '#ff5a3c', seg=10)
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
