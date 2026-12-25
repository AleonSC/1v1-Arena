"""The farmer, the alien, their hands, and a cow. One mesh for each limb, which TakenBody.cs poses.

As in Dumpster Dive, every limb runs along +z of its own axes from the joint it hangs on, with +y to the outside of the elbow or the
front of the knee; torso and head stand upright. Given in the game's axes. The lengths are in TakenPose.cs too."""
import importlib.util
from yard import *

_spec = importlib.util.spec_from_file_location('diver', os.path.join(HERE, '..', 'Dump', 'diver.py'))
_diver = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(_diver)
finger, light, limb = _diver.finger, _diver.light, _diver.limb

#          upper arm, forearm, thigh, shin, hip, hip to shoulder, shoulder's width, hip to neck
FARMER = dict(upper=0.28, fore=0.26, thigh=0.42, shin=0.42, hip=0.93, shoulder=0.43, wide=0.215, neck=0.555, hips=0.095)
ALIEN = dict(upper=0.38, fore=0.42, thigh=0.53, shin=0.54, hip=1.14, shoulder=0.47, wide=0.185, neck=0.60, hips=0.085)

DENIM, SHIRT_DARK, BOOT, LEATHER = '#4a6180', '#ffffff', '#4a3524', '#6b4a30'
HIDE_ALIEN, SUIT = '#7f9d8c', '#23282f'


def limbs(p, joints):
    """joints: part -> shapes for soft() with its other arguments."""
    for part, (shapes, mat, col, k) in joints.items():
        p.part = part
        p.soft(shapes, mat, col, **k)


def farmer():
    p = Piece('Farmer')
    denim = lambda v: mix(DENIM, '#6d86a6', 0.35 + 0.8 * rough(v, 0.12, 3))

    shirt = lambda v: kit.shade('#dcdcdc', 1 + 0.12 * rough(v, 0.05, 2))

    # ---- torso
    p.part = 'Torso'
    trunk = [((0, 0.0, 0.0), (0.170, 0.12, 0.130)), ((0, 0.12, 0.040), (0.180, 0.15, 0.160)), ((0, 0.30, 0.012), (0.182, 0.16, 0.130)), ((0, 0.40, 0.0), (0.162, 0.10, 0.10)), ((0.12, 0.42, 0), (0.205, 0.43, 0), 0.085, 0.078), ((-0.12, 0.42, 0), (-0.205, 0.43, 0), 0.085, 0.078), ((0, 0.42, 0), (0, 0.54, 0.005), 0.070, 0.055)]
    p.soft(trunk, 'Check', shirt, voxel=0.0145, faces=1500)
    p.soft([((0, -0.01, 0.0), (0.180, 0.13, 0.140)), ((0, 0.11, 0.040), (0.187, 0.13, 0.168))], 'Cloth', denim, voxel=0.016, faces=700)
    # the bib with its pocket, straps over the shoulders, buttons
    def bib(x, y):
        t = 1 - ((x / 0.182) ** 2)
        return Vector((x, y, 0.012 + (0.133 + 0.030 * max(0, 1 - abs(y - 0.17) / 0.12)) * math.sqrt(max(0.05, t)) + 0.012))
    vs = [G(*bib(-0.105 + 0.21 * i / 8, 0.18 + 0.19 * j / 6)) for j in range(7) for i in range(9)]
    p.mesh(vs, [(j * 9 + i + 9, j * 9 + i + 10, j * 9 + i + 1, j * 9 + i) for j in range(6) for i in range(8)], 'Cloth', denim, smooth=80)
    p.tube([G(*bib(q, y)) for q, y in ((-0.105, 0.20), (-0.105, 0.37), (0.105, 0.37), (0.105, 0.20))], 0.005, 'Cloth', '#c4a873', seg=5)
    vs = [G(*(bib(-0.05 + 0.10 * i / 4, 0.24 + 0.085 * j / 3) + Vector((0, 0, 0.006)))) for j in range(4) for i in range(5)]
    p.mesh(vs, [(j * 5 + i + 5, j * 5 + i + 6, j * 5 + i + 1, j * 5 + i) for j in range(3) for i in range(4)], 'Cloth', '#3f5470', smooth=80)
    for s in (-1, 1):
        p.tube([G(0.085 * s, 0.36, 0.137), G(0.092 * s, 0.44, 0.105), G(0.095 * s, 0.505, 0.02), G(0.085 * s, 0.47, -0.085), G(0.05 * s, 0.32, -0.136), G(0.02 * s, 0.15, -0.135)], 0.020, 'Cloth', denim, seg=6, flat=0.35, smooth_path=3)
        p.ball(G(0.085 * s, 0.355, 0.150), (0.012, 0.007, 0.012), 'Metal', '#c79a3f', seg=8)
    p.soft([((0, 0.505, 0.012), (0.075, 0.026, 0.068))], 'Cloth', '#9c3a30', voxel=0.012, faces=160)  # neckerchief
    p.soft([((0.02, 0.47, 0.095), (0.045, 0.045, 0.018))], 'Cloth', '#9c3a30', voxel=0.010, faces=120)

    # ---- head
    p.part = 'Head'
    face = lambda v: mix('#d19a76', '#b06f52', 0.35 + 0.6 * rough(v, 0.05, 2) + 0.5 * max(0, 1 - abs(v.z - 0.075) / 0.03) * (abs(v.x) > 0.02))
    p.soft([((0, 0.115, -0.005), (0.083, 0.108, 0.098)), ((0, 0.055, 0.030), (0.062, 0.062, 0.070)), ((0, 0.012, 0.052), (0.040, 0.030, 0.040)), ((0, -0.05, -0.012), (0, 0.05, -0.008), 0.056, 0.058), ((0, 0.085, 0.100), (0.019, 0.026, 0.026)), ((0, 0.072, 0.112), (0.021, 0.018, 0.019)),
            ((0.050, 0.075, 0.068), (0.024, 0.022, 0.024)), ((-0.050, 0.075, 0.068), (0.024, 0.022, 0.024)), ((0.086, 0.09, -0.005), (0.012, 0.032, 0.020)), ((-0.086, 0.09, -0.005), (0.012, 0.032, 0.020))], 'Skin', face, voxel=0.0075, faces=1500)
    for s in (-1, 1):
        p.ball(G(0.033 * s, 0.108, 0.080), (0.0155, 0.0145, 0.0125), 'Plain', '#f0ede2', seg=10, gloss=0.85); p.ball(G(0.033 * s, 0.107, 0.0905), (0.0066, 0.005, 0.0066), 'Plain', '#25201c', seg=8, gloss=0.9)
        p.soft([((0.018 * s, 0.129, 0.094), (0.052 * s, 0.131, 0.082), 0.008, 0.0065)], 'Hay', '#a59c8c', voxel=0.005, faces=70)
        p.soft([((0.006 * s, 0.052, 0.107), (0.036 * s, 0.043, 0.094), 0.0125, 0.010), ((0.036 * s, 0.043, 0.094), (0.050 * s, 0.022, 0.078), 0.010, 0.005)], 'Hay', '#b5ab99', voxel=0.005, faces=130)  # moustache
        p.soft([((0.078 * s, 0.105, -0.01), (0.011, 0.05, 0.042))], 'Hay', '#a59c8c', voxel=0.007, faces=90)
    p.soft([((0, 0.085, -0.058), (0.076, 0.062, 0.050))], 'Hay', '#a59c8c', voxel=0.010, faces=200)
    # the straw hat
    p.lathe([(0.196, -0.010), (0.199, -0.005), (0.192, 0.000), (0.150, 0.012), (0.106, 0.018), (0.098, 0.035), (0.094, 0.075), (0.082, 0.102), (0.055, 0.116), (0.0, 0.110)], 'Hay', lambda v: mix('#d8b566', '#b58d42', 0.5 + 0.8 * math.sin(math.hypot(v.x, v.y) * 420) * 0.4), c=G(0, 0.146, -0.004), rot=(6, 0, 0), seg=32, caps=False, wave=lambda a, t: 1 + 0.045 * math.sin(a * 2 + 1.2) * (t < 0.4))
    p.lathe([(0.100, 0.014), (0.150, 0.006), (0.196, -0.010)], 'Hay', '#a07c3a', c=G(0, 0.146, -0.004), rot=(6, 0, 0), seg=32, caps=False, wave=lambda a, t: 1 + 0.045 * math.sin(a * 2 + 1.2) * (t > 0.3))
    p.lathe([(0.1065, 0.019), (0.0995, 0.046)], 'Team', '#e8e8e8', c=G(0, 0.146, -0.004), rot=(6, 0, 0), seg=32, caps=False)

    limbs(p, {
        'UpperArm': ([((0, 0, -0.005), (0, 0, FARMER['upper']), 0.073, 0.056), ((0, -0.010, 0.13), (0.058, 0.066, 0.085))], 'Check', shirt, dict(voxel=0.0115, faces=420)),
        'Forearm': ([((0, 0, 0.09), (0, 0, FARMER['fore']), 0.042, 0.031), ((0, 0.003, 0.11), (0.044, 0.045, 0.07))], 'Skin', lambda v: mix('#c98f6c', '#b77a58', 0.5 + 0.6 * rough(v, 0.05, 3)), dict(voxel=0.010, faces=360)),
        'Thigh': ([((0, 0, 0), (0, 0, FARMER['thigh']), 0.106, 0.078), ((0, -0.012, 0.12), (0.098, 0.102, 0.13))], 'Cloth', denim, dict(voxel=0.015, faces=420)),
        'Shin': ([((0, 0, 0), (0, 0, FARMER['shin'] - 0.05), 0.078, 0.072), ((0, -0.016, 0.13), (0.064, 0.066, 0.11))], 'Cloth', denim, dict(voxel=0.013, faces=420)),
    })
    p.part = 'Forearm'
    p.soft([((0, 0, 0), (0, 0, 0.075), 0.056, 0.053)], 'Check', shirt, voxel=0.011, faces=240); p.ring(G(0, 0, 0.085), 0.049, 0.010, 'Check', '#cfcfcf', seg=18, sides=6, rot=(90, 0, 0))
    p.part = 'Shin'
    p.ring(G(0, 0, FARMER['shin'] - 0.055), 0.073, 0.011, 'Cloth', '#8ba0ba', seg=18, sides=6, rot=(90, 0, 0))
    p.box(G(0, 0.077, 0.02), (0.09, 0.09, 0.01), 'Cloth', '#7d4d3e', bevel=0.004, seg=1)
    p.part = 'Foot'  # from the ankle: +z ahead, +y up
    p.soft([((0, 0.05, -0.015), (0, -0.02, -0.01), 0.052, 0.056), ((0, -0.035, 0.0), (0, -0.052, 0.12), 0.052, 0.050), ((0, -0.05, 0.135), (0.050, 0.036, 0.045))], 'Cloth', BOOT, voxel=0.0115, faces=420, gloss=0.35)
    p.soft([((0, -0.084, -0.02), (0.050, 0.013, 0.042)), ((0, -0.084, 0.08), (0.052, 0.012, 0.098))], 'Plain', '#2a211a', voxel=0.010, faces=160)
    # where on the cloth a spot is, in metres, which the shader's checks go by; the same on both sides, so that there's no seam
    for (part, mat), b in p.bins.items():
        if mat == 'Check':
            for k, i in enumerate(i for f in b['f'] for i in f):
                x, y, z = -b['v'][i][0], b['v'][i][2], -b['v'][i][1]
                b['uv'][k] = (abs(math.atan2(x, z)) * 0.17, y) if part == 'Torso' else (abs(math.atan2(x, y)) * 0.06, z)
    p.part = 'Body'
    return p


def farmer_hands():
    """The right hand: wrist at (0, 0, 0), fingers along +z, palm down, thumb to the left."""
    p = Piece('Hands')
    skin = lambda v: mix('#cf9672', '#a8674a', 0.35 + 0.7 * rough(v, 0.04, 6))
    shapes = {'Open': (9.0, (14, 18, 14), (-0.80, -0.32, 0.62), (8, 14, 10)), 'Grip': (4.0, (34, 46, 34), (-0.62, -0.74, 0.50), (6, 26, 26)), 'Fist': (0.5, (76, 92, 62), (-0.42, -0.55, 0.62), (4, 58, 40))}
    for name, (spread, curl, thumb, bent) in shapes.items():
        p.part = 'Hand' + name
        s = [((0, 0, -0.02), (0, 0, 0.03), 0.029, 0.032), ((0.004, 0.002, 0.058), (0.043, 0.020, 0.048)), ((-0.022, -0.008, 0.045), (0.022, 0.018, 0.034)), ((0.0, 0.002, 0.088), (0.043, 0.016, 0.02))]
        for i, (x, l) in enumerate(((-0.031, 0.90), (-0.0105, 1.0), (0.0105, 0.95), (0.031, 0.76))):
            a = math.radians(spread * (i - 1.5))
            s += finger((x, 0.003 - 0.002 * abs(i - 1.5), 0.096), (math.sin(a), 0, math.cos(a)), (0, -1, 0), (0.044 * l, 0.030 * l, 0.024 * l), curl, 0.0120)
        s += finger((-0.030, -0.006, 0.030), thumb, (0.55, -0.55, 0.45), (0.040, 0.034, 0.028), bent, 0.0140)
        p.soft(s, 'Skin', skin, voxel=0.0050, smooth=4, faces=1500)
    p.part = 'Body'
    return p


def alien():
    p = Piece('Alien')
    skin = lambda v: mix(HIDE_ALIEN, '#56786c', 0.45 + 0.9 * rough(v, 0.07, 4))
    suit = lambda v: mix(SUIT, '#3b434d', 0.4 + 0.8 * rough(v, 0.10, 5))
    glow = lambda p, pts, r=0.0045: p.tube([G(*q) for q in pts], r, 'Glow', '#ff00ff', seg=5, smooth_path=3, caps=False)  # this pink is what the shader swaps for the player's own colour

    p.part = 'Torso'
    p.soft([((0, 0.0, 0.0), (0.118, 0.10, 0.092)), ((0, 0.14, 0.0), (0.095, 0.14, 0.078)), ((0, 0.33, 0.004), (0.142, 0.15, 0.104)), ((0, 0.42, -0.01), (0.120, 0.08, 0.085)), ((0.09, 0.455, -0.005), (0.18, 0.465, -0.005), 0.062, 0.058), ((-0.09, 0.455, -0.005), (-0.18, 0.465, -0.005), 0.062, 0.058)], 'Hull', suit, voxel=0.0125, faces=1500, gloss=0.55)
    p.soft([((0, 0.46, -0.012), (0, 0.63, 0.012), 0.045, 0.040)], 'Skin', skin, voxel=0.010, faces=220)
    p.lathe([(0.060, 0.0), (0.072, 0.008), (0.070, 0.030), (0.056, 0.036)], 'Hull', '#59636e', c=G(0, 0.485, -0.012), seg=22, caps=False)
    for s in (-1, 1):  # seams that glow
        glow(p, [(0.045 * s, 0.505, 0.050), (0.080 * s, 0.42, 0.090), (0.072 * s, 0.31, 0.112), (0.040 * s, 0.20, 0.090), (0.050 * s, 0.08, 0.082), (0.09 * s, -0.02, 0.065)])
        glow(p, [(0.040 * s, 0.49, -0.075), (0.070 * s, 0.38, -0.100), (0.055 * s, 0.20, -0.078), (0.080 * s, 0.02, -0.075)])
        p.soft([((0.185 * s, 0.485, -0.005), (0.062, 0.036, 0.066))], 'Hull', '#59636e', voxel=0.010, faces=180, gloss=0.8)
    p.lathe([(0.0, 0.010), (0.018, 0.008), (0.026, 0.0)], 'Glow', '#ff00ff', c=G(0, 0.34, 0.107), rot=(90, 0, 0), seg=16, caps=False); p.ring(G(0, 0.34, 0.107), 0.029, 0.006, 'Hull', '#59636e', rot=(90, 0, 0), seg=18, sides=6)
    p.lathe([(0.108, -0.018), (0.120, -0.012), (0.120, 0.012), (0.108, 0.018)], 'Hull', '#59636e', c=G(0, 0.02, 0.0), seg=24, caps=False, wave=lambda a, t: 1 - 0.16 * abs(math.sin(a)) ** 2)

    p.part = 'Head'
    p.soft([((0, 0.235, -0.030), (0.150, 0.145, 0.170)), ((0, 0.175, 0.020), (0.128, 0.115, 0.125)), ((0, 0.075, 0.050), (0.070, 0.080, 0.075)), ((0, 0.022, 0.070), (0.034, 0.030, 0.036)), ((0, -0.02, 0.0), (0, 0.10, 0.0), 0.040, 0.048), ((0.055, 0.125, 0.085), (0.034, 0.024, 0.032)), ((-0.055, 0.125, 0.085), (0.034, 0.024, 0.032))], 'Skin', skin, voxel=0.0095, faces=2000)
    for s in (-1, 1):
        p.ball(G(0.063 * s, 0.166, 0.099), (0.068, 0.030, 0.046), 'Glass', '#050608', seg=22, rot=(14, 30 * s, -36 * s), gloss=0.97)
        p.ball(G(0.009 * s, 0.078, 0.1235), (0.0035, 0.004, 0.006), 'Plain', '#2c3f38', seg=6)
        for i in range(3):  # ridges over the skull
            p.tube([G((0.030 + 0.034 * i) * s, 0.335 - 0.018 * i, 0.075 - 0.02 * i), G((0.034 + 0.040 * i) * s, 0.375 - 0.024 * i, -0.03), G((0.030 + 0.034 * i) * s, 0.325 - 0.026 * i, -0.145)], [0.004, 0.009, 0.003], 'Skin', '#5f8175', seg=6, smooth_path=3)
    p.tube([G(-0.026, 0.040, 0.099), G(0, 0.036, 0.106), G(0.026, 0.040, 0.099)], 0.0032, 'Plain', '#22332d', seg=5, smooth_path=2)

    limbs(p, {
        'UpperArm': ([((0, 0, -0.005), (0, 0, ALIEN['upper']), 0.048, 0.033), ((0, -0.006, 0.13), (0.042, 0.045, 0.09))], 'Hull', suit, dict(voxel=0.0095, faces=420, gloss=0.55)),
        'Forearm': ([((0, 0, 0), (0, 0, ALIEN['fore']), 0.036, 0.024), ((0, 0.0, 0.12), (0.040, 0.040, 0.10))], 'Hull', suit, dict(voxel=0.0085, faces=460, gloss=0.55)),
        'Thigh': ([((0, 0, 0), (0, 0, ALIEN['thigh']), 0.074, 0.046), ((0, -0.006, 0.15), (0.068, 0.074, 0.15))], 'Hull', suit, dict(voxel=0.012, faces=460, gloss=0.55)),
        'Shin': ([((0, 0, 0), (0, 0, ALIEN['shin']), 0.047, 0.029), ((0, -0.022, 0.16), (0.042, 0.046, 0.12))], 'Hull', suit, dict(voxel=0.010, faces=420, gloss=0.55)),
    })
    p.part = 'UpperArm'; glow(p, [(0, 0.045, 0.02), (0, 0.048, 0.14), (0, 0.038, 0.26), (0, 0.034, 0.37)])
    p.part = 'Forearm'; glow(p, [(0, 0.036, 0.02), (0, 0.040, 0.13), (0, 0.031, 0.26)]); p.lathe([(0.030, 0.0), (0.036, 0.006), (0.034, 0.05), (0.028, 0.055)], 'Hull', '#59636e', c=G(0, 0, ALIEN['fore'] - 0.06), rot=(90, 0, 0), seg=18, caps=False)
    p.part = 'Thigh'; glow(p, [(0.070, 0.0, 0.05), (0.075, 0.0, 0.2), (0.050, 0.0, 0.48)])
    p.part = 'Shin'; glow(p, [(0, 0.046, 0.03), (0, 0.030, 0.2), (0, 0.030, 0.46)]); p.soft([((0, 0.022, 0.0), (0.040, 0.034, 0.055))], 'Hull', '#59636e', voxel=0.009, faces=120, gloss=0.8)
    p.part = 'Foot'
    p.soft([((0, 0.03, -0.01), (0, -0.02, 0.0), 0.033, 0.036), ((0, -0.03, -0.02), (0, -0.062, 0.13), 0.034, 0.028)] + [((0.018 * k, -0.062, 0.12), (0.052 * k, -0.078, 0.245 - 0.02 * abs(k)), 0.024, 0.017) for k in (-1, 0, 1)], 'Hull', suit, voxel=0.0085, faces=520, gloss=0.55)
    # the ray, on the right wrist: its own part
    p.part = 'Emitter'
    p.soft([((0, 0.052, ALIEN['fore'] - 0.20), (0, 0.056, ALIEN['fore'] - 0.03), 0.018, 0.021)], 'Hull', '#6b7682', voxel=0.006, faces=220, gloss=0.8)
    for i in range(3):
        p.ring(G(0, 0.055, ALIEN['fore'] - 0.15 + i * 0.035), 0.022, 0.0035, 'Glow', '#ff00ff', rot=(90, 0, 0), seg=14, sides=5)
    p.lathe([(0.020, 0.0), (0.026, 0.010), (0.022, 0.026), (0.013, 0.028)], 'Hull', '#59636e', c=G(0, 0.056, ALIEN['fore'] - 0.03), rot=(90, 0, 0), seg=14, caps=False); p.ball(G(0, 0.056, ALIEN['fore'] - 0.006), 0.013, 'Glow', '#ff00ff', seg=10)
    p.part = 'Body'
    return p


def alien_hands():
    """Three long fingers and a thumb."""
    p = Piece('AlienHands')
    skin = lambda v: mix('#86a493', '#56786c', 0.3 + 0.9 * rough(v, 0.05, 6) + 0.7 * max(0, -v.y - 0.17) * 4)
    shapes = {'Open': (13.0, (12, 16, 18), (-0.85, -0.25, 0.55), (8, 16, 14)), 'Grip': (7.0, (26, 44, 40), (-0.62, -0.74, 0.50), (6, 30, 30)), 'Fist': (2.0, (66, 88, 66), (-0.42, -0.55, 0.62), (4, 56, 44))}
    for name, (spread, curl, thumb, bent) in shapes.items():
        p.part = 'Hand' + name
        s = [((0, 0, -0.02), (0, 0, 0.03), 0.022, 0.025), ((0.0, 0.002, 0.062), (0.035, 0.0165, 0.052)), ((-0.018, -0.006, 0.045), (0.018, 0.015, 0.034))]
        for i, (x, l) in enumerate(((-0.025, 0.94), (0.0, 1.06), (0.025, 0.90))):
            a = math.radians(spread * (i - 1))
            s += finger((x, 0.002, 0.104), (math.sin(a), 0, math.cos(a)), (0, -1, 0), (0.062 * l, 0.048 * l, 0.040 * l), curl, 0.0108)
        s += finger((-0.024, -0.005, 0.034), thumb, (0.55, -0.55, 0.45), (0.050, 0.042, 0.034), bent, 0.0112)
        p.soft(s, 'Skin', skin, voxel=0.0048, smooth=4, faces=1500)
    p.part = 'Body'
    return p


def cow():
    """About 2.2 m long, standing at y = 0. Its patches are the shader's. Head and tail swing from where they're joined on, legs from the hip."""
    p = Piece('Cow'); white = '#e6e0d3'
    p.part = 'Body'
    p.soft([((0, 1.05, -0.50), (0, 1.03, 0.42), 0.325, 0.315), ((0, 0.93, -0.05), (0.365, 0.34, 0.60)), ((0, 1.27, -0.62), (0, 1.25, 0.50), 0.115, 0.125), ((0, 1.10, 0.55), (0, 1.29, 0.90), 0.235, 0.155), ((0, 0.86, 0.62), (0.13, 0.22, 0.13)), ((0.19, 1.25, -0.66), (0.11, 0.085, 0.13)), ((-0.19, 1.25, -0.66), (0.11, 0.085, 0.13)),
            ((0.17, 0.84, 0.50), (0.15, 0.28, 0.17)), ((-0.17, 0.84, 0.50), (0.15, 0.28, 0.17)), ((0.19, 0.90, -0.62), (0.16, 0.34, 0.23)), ((-0.19, 0.90, -0.62), (0.16, 0.34, 0.23))], 'Hide', white, voxel=0.034, faces=2400, smooth=6)
    p.soft([((0, 0.62, -0.42), (0.15, 0.12, 0.17))] + [((x, 0.56, z), (x, 0.47, z), 0.026, 0.018) for x in (-0.06, 0.06) for z in (-0.36, -0.49)], 'Skin', '#d99a90', voxel=0.018, faces=420)
    p.part = 'Head'; p.pivots['Head'] = G(0, 1.32, 0.86)
    p.soft([((0, 1.36, 1.02), (0.135, 0.145, 0.16)), ((0, 1.30, 1.10), (0, 1.17, 1.30), 0.115, 0.090), ((0, 1.32, 0.86), (0, 1.36, 1.0), 0.13, 0.12)], 'Hide', white, voxel=0.021, faces=900, smooth=4)
    p.soft([((0, 1.135, 1.345), (0.092, 0.075, 0.075))], 'Skin', '#d4a096', voxel=0.016, faces=260)
    for s in (-1, 1):
        p.ball(G(0.118 * s, 1.385, 1.10), (0.022, 0.030, 0.026), 'Glass', '#0c0a09', seg=10); p.ball(G(0.040 * s, 1.150, 1.413), (0.015, 0.008, 0.011), 'Plain', '#3b2320', seg=8)
        p.soft([((0.13 * s, 1.43, 0.96), (0.27 * s, 1.40, 0.93), 0.030, 0.045), ((0.27 * s, 1.40, 0.93), (0.36 * s, 1.36, 0.92), 0.045, 0.016)], 'Hide', '#4a3c34', voxel=0.014, faces=160)
        p.tube([G(0.075 * s, 1.49, 0.99), G(0.115 * s, 1.56, 0.99), G(0.115 * s, 1.62, 1.02)], [0.022, 0.016, 0.005], 'Plain', '#c9bfa6', seg=7, smooth_path=2)
    p.tube([G(-0.06, 1.095, 1.395), G(0, 1.085, 1.415), G(0.06, 1.095, 1.395)], 0.006, 'Plain', '#5b3a34', seg=4, smooth_path=2)
    p.ring(G(0, 1.265, 0.845), 0.178, 0.017, 'Cloth', '#8a2f22', seg=24, sides=5, rot=(60, 0, 0)); p.lathe([(0.042, 0.0), (0.040, 0.02), (0.026, 0.06), (0.012, 0.07), (0, 0.07)], 'Metal', '#b08a3a', c=G(0, 1.03, 0.955), seg=12)
    p.part = 'Tail'; p.pivots['Tail'] = G(0, 1.28, -0.82)
    p.tube([G(0, 1.28, -0.80), G(0, 1.18, -0.90), G(0, 0.90, -0.92), G(0, 0.66, -0.90)], [0.030, 0.022, 0.016, 0.014], 'Hide', white, seg=7, smooth_path=3); p.soft([((0, 0.66, -0.90), (0, 0.48, -0.90), 0.030, 0.014)], 'Hay', '#4a3c34', voxel=0.012, faces=90)
    for name, z, hip in (('LegF', 0.52, 0.80), ('LegB', -0.62, 0.86)):
        p.part = name; p.pivots[name] = G(0, hip, z)
        back = -0.05 if name == 'LegB' else 0.0
        p.soft([((0, hip, z), (0, 0.46, z + back), 0.115, 0.064), ((0, 0.46, z + back), (0, 0.11, z), 0.060, 0.045), ((0, 0.45, z + back), 0.068), ((0, 0.15, z), 0.056)], 'Hide', white, voxel=0.019, faces=300, smooth=4)
        p.lathe([(0.068, 0.0), (0.056, 0.10), (0.0, 0.105)], 'Plain', '#3a3029', c=G(0, 0.0, z + 0.01), seg=12)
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
