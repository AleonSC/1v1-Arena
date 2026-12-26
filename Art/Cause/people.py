"""The driver, the officer and the dog. One mesh for each limb, which CausePose.cs puts in place.

As in Dumpster Dive, every limb runs along +z of its own axes from the joint it hangs on, with +y to the outside of the elbow or the
front of the knee; torso and head stand upright. Given in the game's axes. The lengths are in CausePose.cs too."""
import importlib.util
from layby import *

_spec = importlib.util.spec_from_file_location('diver', os.path.join(HERE, '..', 'Dump', 'diver.py'))
_diver = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(_diver)
finger, limb = _diver.finger, _diver.limb

#          upper arm, forearm, thigh, shin, hip, hip to shoulder, shoulder's width, hip to neck
MAN = dict(upper=0.28, fore=0.26, thigh=0.42, shin=0.42, hip=0.93, shoulder=0.43, wide=0.215, neck=0.555, hips=0.095)
KHAKI, KHAKI_DARK, BELT, BRASS = '#b09a6b', '#5a4a34', '#1c1815', '#d2a83e'


def patterned(p):
    """Where on the cloth a spot is, in metres, which the shader's flowers go by."""
    for (part, mat), b in p.bins.items():
        if mat != 'Shirt': continue
        for k, i in enumerate(i for f in b['f'] for i in f):
            x, y, z = -b['v'][i][0], b['v'][i][2], -b['v'][i][1]
            b['uv'][k] = (math.atan2(x, z) * 0.17, y) if part == 'Torso' else (math.atan2(x, y) * 0.06 + 0.4, z)


def limbs(p, joints):
    for part, (shapes, mat, col, k) in joints.items():
        p.part = part; p.soft(shapes, mat, col, **k)


def shoe(p, col):
    p.part = 'Foot'  # from the ankle: +z ahead, +y up
    p.soft([((0, 0.05, -0.015), (0, -0.02, -0.01), 0.048, 0.050), ((0, -0.035, 0.0), (0, -0.052, 0.12), 0.049, 0.047), ((0, -0.05, 0.135), (0.047, 0.034, 0.045))], 'Leather', col, voxel=0.0115, faces=380)
    p.soft([((0, -0.082, -0.02), (0.048, 0.012, 0.042)), ((0, -0.082, 0.08), (0.050, 0.011, 0.096))], 'Rubber', '#15120f', voxel=0.010, faces=140)


def face(p, skin, eyes=0.0155, brow='#5a3a22', worry=0.0):
    """A head without hair. worry: how far the inner ends of the eyebrows go up."""
    p.soft([((0, 0.115, -0.005), (0.083, 0.108, 0.098)), ((0, 0.055, 0.030), (0.064, 0.062, 0.070)), ((0, 0.012, 0.052), (0.040, 0.030, 0.040)), ((0, -0.05, -0.012), (0, 0.05, -0.008), 0.056, 0.058), ((0, 0.085, 0.100), (0.017, 0.026, 0.024)), ((0, 0.072, 0.112), (0.020, 0.017, 0.018)),
            ((0.050, 0.075, 0.068), (0.022, 0.020, 0.022)), ((-0.050, 0.075, 0.068), (0.022, 0.020, 0.022)), ((0.086, 0.09, -0.005), (0.012, 0.032, 0.020)), ((-0.086, 0.09, -0.005), (0.012, 0.032, 0.020))], 'Skin', skin, voxel=0.0075, faces=1500)
    for s in (-1, 1):
        if eyes: p.ball(G(0.033 * s, 0.108, 0.080), (eyes, eyes * 0.94, 0.0125), 'Plain', '#f0ede2', seg=12, gloss=0.85); p.ball(G(0.033 * s, 0.107, 0.077 + eyes * 0.94), (0.0062, 0.0048, 0.0062), 'Plain', '#25201c', seg=8, gloss=0.9)
        p.soft([((0.016 * s, 0.131 + worry, 0.096), (0.052 * s, 0.133 - worry * 0.7, 0.082), 0.0075, 0.0060)], 'Hair', brow, voxel=0.005, faces=70)


def driver():
    """Someone who should have stayed at home: a loud shirt, a moustache with nobody behind it, and hair that is short only in front."""
    p = Piece('Driver')
    shirt = lambda v: kit.shade('#e4e4e4', 1 + 0.08 * rough(v, 0.05, 2))
    jeans = lambda v: mix('#40536e', '#5d7391', 0.35 + 0.8 * rough(v, 0.12, 3))
    p.part = 'Torso'
    p.soft([((0, 0.0, 0.0), (0.168, 0.12, 0.128)), ((0, 0.13, 0.040), (0.178, 0.15, 0.155)), ((0, 0.30, 0.012), (0.176, 0.16, 0.126)), ((0, 0.40, 0.0), (0.158, 0.10, 0.10)), ((0.12, 0.42, 0), (0.205, 0.425, 0), 0.082, 0.076), ((-0.12, 0.42, 0), (-0.205, 0.425, 0), 0.082, 0.076)], 'Shirt', shirt, voxel=0.0145, faces=1500)
    p.soft([((0, -0.02, 0.0), (0.176, 0.10, 0.136))], 'Cloth', jeans, voxel=0.016, faces=400)
    p.soft([((0, 0.42, 0), (0, 0.56, 0.005), 0.062, 0.054), ((0, 0.40, 0.055), (0.050, 0.075, 0.042))], 'Skin', '#d9a583', voxel=0.012, faces=260)
    for s in (-1, 1):  # collar
        p.soft([((0.030 * s, 0.490, 0.075), (0.095 * s, 0.505, 0.010), 0.016, 0.018), ((0.030 * s, 0.490, 0.075), (0.050 * s, 0.445, 0.112), 0.016, 0.022), ((0.095 * s, 0.505, 0.010), (0.040 * s, 0.515, -0.060), 0.018, 0.018)], 'Shirt', shirt, voxel=0.009, faces=220)
    p.pipe([(-0.048, 0.500, 0.040), (-0.030, 0.430, 0.108), (0, 0.405, 0.118), (0.030, 0.430, 0.108), (0.048, 0.500, 0.040)], 0.0035, 'Metal', '#d9b13f', seg=5, smooth_path=3); p.disc((0, 0.392, 0.122), 0.014, 0.004, 'Metal', '#d9b13f', seg=14)
    for y in (0.33, 0.24, 0.15): p.ball(G(0, y, 0.150 + 0.045 * math.sin((0.36 - y) * 7)), (0.007, 0.004, 0.007), 'Plain', '#f4eee2', seg=8)

    p.part = 'Head'
    face(p, lambda v: mix('#dca888', '#c4856a', 0.3 + 0.6 * rough(v, 0.05, 2) + 0.5 * max(0, 1 - abs(v.z - 0.075) / 0.03) * (abs(v.x) > 0.02)), eyes=0.0185, worry=0.010)
    hair = lambda v: mix('#8a5a2c', '#b9853f', 0.5 + 0.8 * rough(v, 0.03, 4))
    p.soft([((0, 0.185, -0.020), (0.088, 0.050, 0.092)), ((0, 0.150, -0.055), (0.090, 0.075, 0.065)), ((0, 0.205, 0.045), (0.066, 0.028, 0.040)), ((0, 0.05, -0.080), (0.078, 0.08, 0.034)), ((0, -0.03, -0.095), (0.080, 0.060, 0.026)), ((0.082, 0.120, 0.000), (0.012, 0.045, 0.018)), ((-0.082, 0.120, 0.000), (0.012, 0.045, 0.018))], 'Hair', hair, voxel=0.0095, faces=800, rough_=0.004)
    for s in (-1, 1): p.soft([((0.004 * s, 0.047, 0.108), (0.026 * s, 0.043, 0.100), 0.0070, 0.0040)], 'Hair', hair, voxel=0.004, faces=70)
    p.soft([((0, 0.028, 0.090), (0.020, 0.004, 0.008))], 'Plain', '#7a3a34', voxel=0.004, faces=50)
    p.lathe([(0.0800, -0.017), (0.0905, -0.016), (0.0935, 0.0), (0.0905, 0.016)], 'Team', '#e8e8e8', c=G(0, 0.160, -0.006), seg=30, caps=False, rot=(-6, 0, 0), wave=lambda a, t: 1.0 + 0.055 * abs(math.sin(a)))  # a sweatband
    for k, (x, y, z) in enumerate(((0.060, 0.135, 0.075), (-0.066, 0.100, 0.066), (0.020, 0.140, 0.096))): p.ball(G(x, y, z), (0.0045, 0.0045, 0.007), 'Glass', '#cfe6ee', seg=7)  # sweat

    limbs(p, {
        'UpperArm': ([((0, 0, -0.005), (0, 0, 0.17), 0.072, 0.070), ((0, 0, 0.13), (0, 0, 0.185), 0.074, 0.078)], 'Shirt', shirt, dict(voxel=0.0115, faces=360)),
        'Forearm': ([((0, 0, 0.0), (0, 0, MAN['fore']), 0.045, 0.030), ((0, 0.003, 0.09), (0.043, 0.044, 0.08))], 'Skin', lambda v: mix('#d9a583', '#c58a68', 0.5 + 0.6 * rough(v, 0.05, 3)), dict(voxel=0.010, faces=380)),
        'Thigh': ([((0, 0, 0), (0, 0, MAN['thigh']), 0.100, 0.072), ((0, -0.012, 0.12), (0.094, 0.096, 0.13))], 'Cloth', jeans, dict(voxel=0.015, faces=420)),
        'Shin': ([((0, 0, 0), (0, 0, MAN['shin'] - 0.04), 0.070, 0.064), ((0, -0.016, 0.13), (0.060, 0.062, 0.11))], 'Cloth', jeans, dict(voxel=0.013, faces=400)),
    })
    p.part = 'UpperArm'; p.soft([((0, 0, 0.14), (0, 0, MAN['upper']), 0.047, 0.044)], 'Skin', '#d9a583', voxel=0.010, faces=240)
    p.part = 'Watch'  # on the left wrist: a part of its own, along the forearm
    p.lathe([(0.0345, -0.012), (0.0365, 0.0), (0.0345, 0.012)], 'Leather', '#2a1d14', c=G(0, 0, 0.225), rot=(90, 0, 0), seg=20, caps=False); p.disc((0, 0.036, 0.225), 0.017, 0.010, 'Metal', '#d9b13f', turn=(90, 0, 0), seg=18); p.disc((0, 0.0415, 0.225), 0.014, 0.002, 'Plain', '#f0ede2', turn=(90, 0, 0), seg=18)
    shoe(p, '#7a5236')
    patterned(p)
    p.part = 'Body'
    return p


def officer():
    """All khaki, all creases, sunglasses after dark."""
    p = Piece('Officer')
    khaki = lambda v: mix(KHAKI, '#94815a', 0.35 + 0.8 * rough(v, 0.12, 3))
    brown = lambda v: mix(KHAKI_DARK, '#463a2a', 0.4 + 0.8 * rough(v, 0.12, 5))
    p.part = 'Torso'
    p.soft([((0, 0.0, 0.0), (0.172, 0.12, 0.130)), ((0, 0.12, 0.030), (0.180, 0.15, 0.150)), ((0, 0.31, 0.014), (0.190, 0.16, 0.134)), ((0, 0.40, 0.0), (0.168, 0.10, 0.102)), ((0.12, 0.42, 0), (0.205, 0.43, 0), 0.086, 0.078), ((-0.12, 0.42, 0), (-0.205, 0.43, 0), 0.086, 0.078), ((0, 0.42, 0), (0, 0.50, 0.0), 0.068, 0.060)], 'Cloth', khaki, voxel=0.0145, faces=1500)
    p.soft([((0, -0.03, 0.0), (0.178, 0.09, 0.138))], 'Cloth', brown, voxel=0.016, faces=400)
    p.soft([((0, 0.47, 0.0), (0, 0.57, 0.004), 0.056, 0.055)], 'Skin', '#b98464', voxel=0.012, faces=160)
    p.lathe([(0.182, 0.0), (0.190, 0.006), (0.190, 0.050), (0.182, 0.056)], 'Leather', BELT, c=G(0, 0.035, 0.012), seg=30, caps=False, wave=lambda a, t: 1 - 0.20 * abs(math.sin(a)))
    p.bx((0, 0.063, 0.165), (0.060, 0.050, 0.012), 'Metal', BRASS, bevel=0.005)
    for s, x, w, h, d in ((1, 0.172, 0.05, 0.16, 0.08), (-1, 0.172, 0.04, 0.09, 0.07)): p.bx((s * x, 0.02 - h * 0.25, 0.02), (w, h, d), 'Leather', BELT, bevel=0.012)
    p.bx((-0.12, 0.045, 0.128), (0.055, 0.075, 0.035), 'Leather', BELT, bevel=0.01, turn=(0, 35, 0)); p.ring(G(0.105, 0.030, 0.150), 0.026, 0.004, 'Chrome', '#c9ced6', rot=(80, 0, 30), seg=18, sides=5)
    front_ = lambda x, y: 0.014 + 0.134 * math.sqrt(max(0.05, 1 - (x / 0.19) ** 2)) * (1 if y > 0.20 else 1.06) + (0.018 if y < 0.24 else 0)
    # tie, badge, name, pockets, whatever was awarded to them
    p.soft([((0, 0.462, 0.078), (0.018, 0.018, 0.014))], 'Team', '#5a5a5a', voxel=0.007, faces=70)
    p.sheet3(lambda u, y: (u * (0.018 + 0.016 * min(1, (0.46 - y) / 0.22)), y, front_(0, y) + 0.008 - 0.055 * max(0, (y - 0.36) / 0.10) ** 1.5), [-1, 0, 1], steps(0.46, 0.16, 8), 'Team', '#5a5a5a', smooth=70)
    p.bx((0, 0.28, front_(0, 0.28) + 0.012), (0.056, 0.008, 0.006), 'Metal', BRASS, bevel=0.002)
    for s in (-1, 1):
        p.bx((s * 0.088, 0.315, front_(0.088, 0.32) + 0.000), (0.092, 0.100, 0.014), 'Cloth', khaki, bevel=0.006, turn=(0, -s * 24, 0)); p.bx((s * 0.088, 0.355, front_(0.088, 0.35) + 0.004), (0.096, 0.030, 0.014), 'Cloth', '#7d6c49', bevel=0.004, turn=(0, -s * 24, 0))
        p.bx((s * 0.165, 0.497, 0.0), (0.105, 0.014, 0.052), 'Cloth', '#7d6c49', bevel=0.005, turn=(0, 0, -s * 14)); p.soft([((s * 0.028, 0.480, 0.070), (s * 0.072, 0.502, 0.030), 0.014, 0.014), ((s * 0.028, 0.480, 0.070), (s * 0.046, 0.448, 0.098), 0.013, 0.015)], 'Cloth', '#7d6c49', voxel=0.008, faces=140)
    q = (-0.088, 0.400, front_(0.088, 0.40) + 0.004)
    p.lathe([(0.034, 0.0), (0.030, 0.006), (0.0, 0.010)], 'Metal', BRASS, m=M(*q, 0, 24, 0) @ kit.turn(90, 0, 0), seg=14, caps=False, wave=lambda a, t: 1 + 0.18 * math.cos(a * 7) * (t < 0.5)); p.disc((q[0], q[1], q[2] + 0.009), 0.012, 0.004, 'Plain', '#22406a', turn=(0, 24, 0), seg=12)
    p.bx((0.088, 0.383, front_(0.088, 0.38) + 0.006), (0.080, 0.018, 0.005), 'Metal', BRASS, turn=(0, -24, 0)); say(p, 'DOUGHTY', 0.016, (0.0865, 0.382, front_(0.088, 0.38) + 0.0092), 'Plain', '#1a1512', turn=(0, 156, 0), deep=0.001)
    # the radio on the shoulder
    p.bx((0.118, 0.452, 0.088), (0.046, 0.070, 0.030), 'Plain', '#17181a', bevel=0.008, turn=(-28, -18, 0)); p.pipe([(0.118, 0.420, 0.100), (0.135, 0.34, 0.135), (0.165, 0.22, 0.115), (0.175, 0.08, 0.06)], 0.0055, 'Rubber', '#17181a', seg=6, smooth_path=3)
    for k in range(3): p.bx((0.120, 0.462 - k * 0.012, 0.1045 + k * 0.0045), (0.028, 0.004, 0.003), 'Plain', '#55595f', turn=(-28, -18, 0))

    p.part = 'Head'
    skin = lambda v: mix('#b98464', '#a06a4c', 0.35 + 0.6 * rough(v, 0.05, 2))
    face(p, skin, eyes=0, brow='#2a1c12', worry=-0.005)
    p.soft([((0, 0.018, 0.060), (0.046, 0.026, 0.036))], 'Skin', skin, voxel=0.009, faces=140)  # a chin like a doorstep
    dark = '#33231a'
    p.soft([((0, 0.175, -0.020), (0.088, 0.050, 0.092)), ((0, 0.125, -0.060), (0.086, 0.080, 0.050)), ((0.084, 0.118, -0.010), (0.010, 0.038, 0.026)), ((-0.084, 0.118, -0.010), (0.010, 0.038, 0.026))], 'Hair', dark, voxel=0.0095, faces=420)
    for s in (-1, 1):
        p.soft([((0.006 * s, 0.050, 0.110), (0.036 * s, 0.045, 0.096), 0.0125, 0.010), ((0.036 * s, 0.045, 0.096), (0.048 * s, 0.018, 0.080), 0.010, 0.007)], 'Hair', dark, voxel=0.005, faces=150)
        # aviators
        p.lathe([(0.0, 0.006), (0.020, 0.004), (0.028, 0.0)][::-1], 'Glass', '#14100c', m=M(0.034 * s, 0.102, 0.094, 6, s * 14, 0) @ kit.turn(90, 0, 0), seg=18, caps=False, wave=lambda a, t: 1 + 0.10 * math.cos(2 * a) - 0.08 * math.sin(a), gloss=0.98)
        p.ring((0, 0, 0), 0.0285, 0.0018, 'Metal', BRASS, m=M(0.034 * s, 0.102, 0.093, 6, s * 14, 0) @ kit.turn(90, 0, 0), seg=20, sides=5); p.pipe([(0.062 * s, 0.112, 0.085), (0.088 * s, 0.108, 0.0)], 0.0018, 'Metal', BRASS, seg=5)
    p.pipe([(-0.010, 0.112, 0.099), (0.010, 0.112, 0.099)], 0.0018, 'Metal', BRASS, seg=5)
    p.pipe([(-0.018, 0.024, 0.092), (0, 0.027, 0.098), (0.018, 0.024, 0.092)], 0.003, 'Plain', '#6d3a30', seg=5)

    limbs(p, {
        'UpperArm': ([((0, 0, -0.005), (0, 0, MAN['upper']), 0.074, 0.056), ((0, -0.010, 0.13), (0.059, 0.066, 0.085))], 'Cloth', khaki, dict(voxel=0.0115, faces=420)),
        'Forearm': ([((0, 0, 0.0), (0, 0, MAN['fore'] - 0.02), 0.054, 0.040), ((0, 0, MAN['fore'] - 0.05), (0, 0, MAN['fore'] - 0.015), 0.043, 0.043)], 'Cloth', khaki, dict(voxel=0.0105, faces=380)),
        'Thigh': ([((0, 0, 0), (0, 0, MAN['thigh']), 0.104, 0.076), ((0, -0.012, 0.12), (0.098, 0.102, 0.13))], 'Cloth', brown, dict(voxel=0.015, faces=420)),
        'Shin': ([((0, 0, 0), (0, 0, MAN['shin'] - 0.02), 0.074, 0.058), ((0, -0.016, 0.13), (0.062, 0.066, 0.11))], 'Cloth', brown, dict(voxel=0.013, faces=400)),
    })
    p.part = 'UpperArm'; p.soft([((0, 0.056, 0.095), (0.030, 0.012, 0.036))], 'Plain', '#22406a', voxel=0.008, faces=90)
    p.part = 'Forearm'; p.soft([((0, 0, MAN['fore'] - 0.03), (0, 0, MAN['fore'] + 0.01), 0.034, 0.031)], 'Skin', '#b98464', voxel=0.009, faces=90)
    for part, y0, y1 in (('Thigh', 0.03, 0.42), ('Shin', 0.0, 0.38)): p.part = part; p.pipe([(0.102 if part == 'Thigh' else 0.072, 0, y0), (0.076 if part == 'Thigh' else 0.060, 0, y1)], 0.007, 'Cloth', '#d2b96a', seg=5, flat=1.0)
    shoe(p, '#15120f')
    p.part = 'Body'
    return p


def hat():
    """A campaign hat, as state troopers wear: its brim is what the wind gets hold of. Sits on the head's own joint."""
    p = Piece('Hat'); p.part = 'Hat'
    felt = lambda v: mix('#8a6f45', '#6f5735', 0.4 + 0.9 * rough(v, 0.08, 6))
    m = M(0, 0.150, -0.002, 5, 0, 0)
    brim = lambda a, t: 1 + 0.03 * math.cos(2 * a)
    p.lathe([(0.0, 0.030), (0.100, 0.018), (0.150, 0.006), (0.190, 0.000), (0.196, 0.004), (0.190, 0.008), (0.150, 0.014), (0.104, 0.026), (0.100, 0.050), (0.096, 0.090), (0.080, 0.128), (0.040, 0.150), (0.0, 0.152)], 'Cloth', felt, m=m, seg=40, caps=False, smooth=60, wave=lambda a, t: brim(a, t) * (1 - 0.16 * max(0, math.cos(4 * a + math.pi)) * max(0, (t - 0.62) / 0.38)))
    p.lathe([(0.1055, 0.024), (0.1030, 0.048)], 'Team', '#c8c8c8', m=m, seg=36, caps=False); p.pipe([(0.085, 0.176, 0.075), (0.0, 0.180, 0.117), (-0.085, 0.176, 0.075)], 0.004, 'Metal', BRASS, seg=6, smooth_path=3)
    for s in (-1, 1): p.ball(G(s * 0.010, 0.170, 0.123), (0.006, 0.006, 0.013), 'Metal', BRASS, seg=8)
    p.disc((0, 0.198, 0.103), 0.016, 0.008, 'Metal', BRASS, turn=(-12, 0, 0), seg=14)
    return p


def hands(name, skin_, dark):
    """The right hand: wrist at (0, 0, 0), fingers along +z, palm down, thumb to the left."""
    p = Piece(name)
    skin = lambda v: mix(skin_, dark, 0.35 + 0.7 * rough(v, 0.04, 6))
    shapes = {'Open': (9.0, (14, 18, 14), (-0.80, -0.32, 0.62), (8, 14, 10)), 'Grip': (4.0, (34, 46, 34), (-0.62, -0.74, 0.50), (6, 26, 26)), 'Fist': (0.5, (76, 92, 62), (-0.42, -0.55, 0.62), (4, 58, 40))}
    for part, (spread, curl, thumb, bent) in shapes.items():
        p.part = 'Hand' + part
        s = [((0, 0, -0.02), (0, 0, 0.03), 0.028, 0.031), ((0.004, 0.002, 0.058), (0.042, 0.020, 0.048)), ((-0.022, -0.008, 0.045), (0.022, 0.018, 0.034)), ((0.0, 0.002, 0.088), (0.042, 0.016, 0.02))]
        for i, (x, l) in enumerate(((-0.031, 0.90), (-0.0105, 1.0), (0.0105, 0.95), (0.031, 0.76))):
            a = math.radians(spread * (i - 1.5))
            s += finger((x, 0.003 - 0.002 * abs(i - 1.5), 0.096), (math.sin(a), 0, math.cos(a)), (0, -1, 0), (0.044 * l, 0.030 * l, 0.024 * l), curl, 0.0118)
        s += finger((-0.030, -0.006, 0.030), thumb, (0.55, -0.55, 0.45), (0.040, 0.034, 0.028), bent, 0.0138)
        p.soft(s, 'Skin', skin, voxel=0.0050, smooth=4, faces=1500)
    return p


def dog():
    """The storage repository's dog in a uniform, cut at the neck: it looks out of the cruiser and barks."""
    p = Piece('Dog')
    kinds = {'Black': ('Plain', '#15120f'), 'Dark brown': ('Fur', '#4a2f1c'), 'Dog brown': ('Fur', '#8a5a34'), 'Glossy black': ('Plain', '#100d0c', 0.95), 'Glossy red': ('Leather', '#23457a'), 'Gold': ('Metal', BRASS), 'White': ('Plain', '#f0ede2')}
    p.part = 'Dog'
    stored(p, 'General/Dog (brown)', lambda mt, col: kinds.get(mt, ('Fur', '#8a5a34')), size=1.25)
    return p


def standing(p, h, extra=(), arms=None):
    """Put together, for a picture."""
    whole, d = Piece('Posed'), MAN
    put_ = lambda *a: limb(whole, *a)
    hip = d['hip']; whole.part = 'All'
    put_(p, 'Torso', (0, hip, 0), (0, 0, 1), (0, 1, 0)); put_(p, 'Head', (0, hip + d['neck'], 0.005), (0, 0, 1), (0, 1, 0))
    for q, part in extra: put_(q, part, (0, hip + d['neck'], 0.005), (0, 0, 1), (0, 1, 0))
    for s, (up, fo, hand), (t, u) in zip((-1, 1), arms or [((-0.35, -1, 0.1), (0.1, -0.7, 0.7), 'Open'), ((0.3, -0.9, 0.35), (-0.3, 0.55, 1), 'Fist')], [((-0.08, -1, 0.02), (-0.02, -1, -0.05)), ((0.10, -1, 0.05), (0.02, -1, -0.1))]):
        a = Vector((d['wide'] * s, hip + d['shoulder'], 0)); up, fo = Vector(up).normalized(), Vector(fo).normalized()
        put_(p, 'UpperArm', a, up, (0, 0, -1), s < 0); q = a + up * d['upper']
        put_(p, 'Forearm', q, fo, (0.3 * s, 0.3, -1), s < 0); c = q + fo * d['fore']
        put_(h, 'Hand' + hand, c, fo, (0, 1, 0.2), s < 0)
        q = Vector((d['hips'] * s, hip - 0.02, 0)); t, u = Vector(t).normalized(), Vector(u).normalized(); k = q + t * d['thigh']
        put_(p, 'Thigh', q, t, (0, 0, 1), s < 0); put_(p, 'Shin', k, u, (0, 0, 1), s < 0); put_(p, 'Foot', k + u * d['shin'], (0.2 * s, 0, 1), (0, 1, 0), s < 0)
    return whole


def people():
    """Everything that goes into People.fbx, file by file."""
    return {'Driver': [driver(), hands('DriverHands', '#d9a583', '#b97c5c')], 'Officer': [officer(), hands('OfficerHands', '#b98464', '#96634a'), hat()], 'Dog': [dog()]}


if __name__ == '__main__':
    kit.clear()
    h = hands('H', '#b98464', '#96634a')
    who = sys.argv[1:] or ['driver', 'officer', 'dog']
    if 'driver' in who: show(standing(driver(), h), 'driver', view=(-0.35, -1, 0.12), size=(420, 820), samples=10)
    if 'officer' in who: show(standing(officer(), h, [(hat(), 'Hat')]), 'officer', view=(-0.35, -1, 0.12), size=(420, 820), samples=10)
    if 'dog' in who: show(dog(), 'dog', view=(-0.6, -1, 0.3), size=(420, 420), samples=10)
