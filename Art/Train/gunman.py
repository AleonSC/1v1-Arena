"""The two gunslingers, on a skeleton of 17 bones, their hats and their revolver. TrainPose.cs has the same lengths: change both.

One body does for both players. FaceRed and FaceBlue are only shown on the one or the other, and the hats come off, so those are
models of their own. The skirts of the coat aren't here either: the game hangs them on the belt as cloth (TrainCoat.cs).
"""
from base import *
import people  # Heist's: ../Heist/people.py
from people import limb

TALL = 1.78
SKIN, STUBBLE, LINEN, VEST, JEANS, HIDE, DARK = '#c68b63', '#9c6d50', '#cdbf9f', '#3c3029', '#3f3a37', '#5d3b22', '#2a1c13'
GRIP, SINK = 0.078, 0.022  # where the gun's handle runs through a fist: along the hand, and into the palm
z = lambda v: v * TALL / 1.8


def skeleton():
    return people.bones(TALL, 0.18, 0.092)


def hand_frame(sk, n):
    """Wrist, and three directions: along the hand, out of its back, towards the thumb. Arms hanging, the thumbs are in front."""
    s = 1 if n == 'L' else -1
    w, e = sk['Hand' + n][:2]
    d = (e - w).normalized()
    back = Vector((s, 0, 0)); back = (back - d * back.dot(d)).normalized()
    thumb = Vector((0, -1, 0)); thumb = (thumb - d * thumb.dot(d) - back * thumb.dot(back)).normalized()
    return w, d, back, thumb


def fist(m, sk, n, open_=False):
    """Right: closed round a handle, the first finger along the gun. Left: half open."""
    w, d, back, thumb = hand_frame(sk, n)
    spot = lambda a, b, c: w + d * a + back * b + thumb * c
    bar = lambda ang, r, c: spot(GRIP + math.sin(ang) * r, -SINK + math.cos(ang) * r, c)
    r = 0.0255
    shapes = [(w - d * 0.012, spot(0.03, 0.004, 0), 0.028, 0.031)]
    for i in range(4):
        c = (1.5 - i) * 0.0205
        t = (0.0115, 0.0118, 0.0113, 0.0102)[i]
        shapes.append((spot(0.022, 0.003, c * 0.75), bar(0.25, r + 0.003, c), 0.0185, 0.013))
        if i == 0 and not open_:
            pts = [bar(0.25, r, c), spot(GRIP + 0.052, -0.004, c + 0.004), spot(GRIP + 0.082, -0.016, c + 0.002), spot(GRIP + 0.092, -0.03, c - 0.006)]
        elif open_:
            k = 0.62 + 0.10 * i
            pts = [bar(0.25, r, c), spot(GRIP + 0.052, -0.006, c * 1.05), spot(GRIP + 0.088 - 0.012 * i, -0.012 - 0.022 * k, c * 1.05), spot(GRIP + 0.104 - 0.018 * i, -0.022 - 0.042 * k, c)]
        else: pts = [bar(a, r, c) for a in (0.25, 1.05, 1.9, 2.7, 3.45, 4.1)]
        shapes += [(p, q, t, t * 0.96) for p, q in zip(pts, pts[1:])]
    if open_: tip = [spot(0.018, -0.008, 0.026), spot(0.05, -0.022, 0.05), spot(0.085, -0.034, 0.056)]
    else: tip = [spot(0.018, -0.008, 0.026), bar(4.75, r + 0.008, 0.04), bar(3.75, r + 0.004, 0.044), spot(GRIP + 0.036, -0.036, 0.046)]
    shapes += [(p, q, a, b) for p, q, a, b in zip(tip, tip[1:], (0.0175, 0.0142, 0.0125), (0.0142, 0.0125, 0.0105))]
    m.part = 'Hand' + n
    m.blob(shapes, 'Leather' if n == 'R' else 'Skin', '#6d4a2c' if n == 'R' else SKIN, 0.0048, 3, 1900)
    m.part = 'Soft'


def head(m, h):
    """What both have. h: the middle of the skull."""
    m.part = 'Head'
    m.blob([((0, 0.012, h + 0.012), (0.083, 0.098, 0.106)), ((0, -0.02, h - 0.056), (0.066, 0.068, 0.056)), ((0, -0.05, h - 0.095), (0.034, 0.03, 0.022)), ((-0.05, -0.01, h - 0.075), (0.02, 0.04, 0.026)), ((0.05, -0.01, h - 0.075), (0.02, 0.04, 0.026)),
            ((0, 0.018, h - 0.07), (0, 0.022, h - 0.19), 0.055, 0.062), ((0, -0.088, h + 0.014), (0, -0.115, h - 0.022), 0.0105, 0.0155), ((-0.012, -0.096, h - 0.027), 0.0095), ((0.012, -0.096, h - 0.027), 0.0095),
            ((0, -0.078, h - 0.056), (0.026, 0.017, 0.010)), ((0, -0.077, h - 0.069), (0.022, 0.016, 0.009)), ((-0.036, -0.072, h + 0.027), (0.032, 0.022, 0.0125)), ((0.036, -0.072, h + 0.027), (0.032, 0.022, 0.0125)),
            ((-0.047, -0.052, h - 0.022), (0.024, 0.026, 0.02)), ((0.047, -0.052, h - 0.022), (0.024, 0.026, 0.02)), ((-0.084, 0.014, h - 0.004), (0.011, 0.022, 0.032)), ((0.084, 0.014, h - 0.004), (0.011, 0.022, 0.032))], 'Skin', SKIN, 0.0078, 3, 5200)
    # A few days without a razor.
    b = m.bins[('Head', 'Skin')]
    i = 0
    for f in b['f']:
        for j in f:
            x, y, up = b['v'][j]
            k = min(1, max(0, (h - 0.036 - up) / 0.02)) * min(1, max(0, (up - h + 0.15) / 0.03)) * min(1, max(0, (0.02 - y) / 0.03)) * (0 if abs(x) < 0.024 and h - 0.074 < up < h - 0.05 else 1)
            b['c'][i] = (*mix(b['c'][i][:3], STUBBLE, 0.75 * k), 1.0)
            i += 1
    for s in (-1, 1):
        m.ball((s * 0.0325, -0.075, h + 0.0055), (0.013, 0.0105, 0.0056), 'Skin', '#e4dccf', seg=14)
        m.ball((s * 0.0318, -0.083, h + 0.0052), (0.0058, 0.0045, 0.0052), 'Hair', '#0f0b08', seg=10)
        m.tube([(s * 0.0165, -0.085, h + 0.0085), (s * 0.032, -0.0888, h + 0.0118), (s * 0.05, -0.076, h + 0.0075)], 0.0034, 'Skin', '#a8704e', seg=6, smooth_path=4)
        m.tube([(s * 0.0165, -0.083, h - 0.0005), (s * 0.032, -0.0858, h - 0.0015), (s * 0.05, -0.075, h + 0.001)], 0.0028, 'Skin', '#a8704e', seg=6, smooth_path=4)
        m.tube([(s * 0.0115, -0.0955, h + 0.023), (s * 0.033, -0.0965, h + 0.0325), (s * 0.0585, -0.075, h + 0.029)], [0.0052, 0.0072, 0.003], 'Hair', '#2b1b10', seg=6, smooth_path=4)
    m.tube([(-0.0215, -0.0878, h - 0.0625), (0, -0.0945, h - 0.0615), (0.0215, -0.0878, h - 0.0625)], 0.0021, 'Skin', '#7c4334', seg=6, smooth_path=3)
    m.blob([((0, 0.036, h + 0.03), (0.0885, 0.088, 0.09)), ((0, 0.012, h + 0.050), (0.0835, 0.088, 0.077)), ((-0.03, -0.055, h + 0.088), (0.04, 0.026, 0.020)), ((0, 0.056, h - 0.03), (0.074, 0.060, 0.075)), ((-0.079, 0.006, h + 0.015), (0.011, 0.024, 0.05)), ((0.079, 0.006, h + 0.015), (0.011, 0.024, 0.05))], 'Hair', '#2b1b10', 0.0075, 3, 2200, rough=0.008)


def Gunman():
    sk = skeleton()
    m = Model('Gunman')
    J = lambda n: sk[n][0]
    # Jeans. Each leg is a shape of its own: melted into one, they'd stay stuck together.
    m.part = 'Soft'
    m.blob([((0, 0.012, z(1.0)), (0.128, 0.098, 0.095))] + [((s * 0.07, 0.03, z(0.965)), (0.074, 0.074, 0.085)) for s in (-1, 1)], 'Cloth', JEANS, 0.0135, 4, 1500)
    for n in 'LR':
        s = 1 if n == 'L' else -1
        kn, an = J('Shin' + n), J('Foot' + n)
        before = len(m.bins[('Soft', 'Cloth')]['v'])
        m.blob([(J('Leg' + n) + Vector((s * 0.008, 0.005, 0.02)), kn + Vector((s * 0.004, 0.002, 0.06)), 0.084, 0.069), (kn + Vector((s * 0.004, 0.002, 0.06)), kn + Vector((0, 0.008, -0.07)), 0.069, 0.0665), (kn + Vector((0, 0.008, -0.07)), kn + Vector((0, 0.013, -0.21)), 0.0665, 0.055), ((s * 0.07, 0.03, z(0.965)), (0.074, 0.074, 0.085))], 'Cloth', JEANS, 0.0125, 4, 2000)
        v = m.bins[('Soft', 'Cloth')]['v']
        for i in range(before, len(v)): v[i] = (s * max(0.004, s * v[i][0]), *v[i][1:])
        # Boots up to the calf, with a heel and a spur.
        d = (an - kn).normalized()
        m.part = 'Shin' + n
        m.lathe([(0.056, 0.0), (0.061, 0.06), (0.0705, 0.14), (0.0775, 0.215), (0.0810, 0.262), (0.0775, 0.266), (0.068, 0.20)], 'Leather', HIDE, tuple(an + Vector((0, 0.006, -0.005))), rot=rot_to(-d), seg=26, caps=False, size=(1, 1.06, 1))
        m.lathe([(0.0790, -0.008), (0.0835, -0.005), (0.0835, 0.005), (0.0790, 0.008)], 'Leather', DARK, tuple(an + Vector((0, 0.006, -0.005)) - d * 0.258), rot=rot_to(-d), seg=26, size=(1, 1.06, 1))
        m.part = 'Foot' + n
        m.blob([(an + Vector((0, 0.008, 0.025)), an + Vector((0, 0.022, -0.035)), 0.054, 0.046), (an + Vector((0, 0.022, -0.04)), an + Vector((s * 0.004, -0.105, -0.042)), 0.04, 0.038), (an + Vector((s * 0.004, -0.115, -0.045)), an + Vector((s * 0.002, -0.17, -0.052)), 0.035, 0.02)], 'Leather', HIDE, 0.0095, 3, 1300)
        m.slab([(-0.033, -0.03), (-0.039, -0.11), (-0.026, -0.175), (0, -0.2), (0.026, -0.175), (0.039, -0.11), (0.033, -0.03)], 0.012, 'Leather', DARK, move(an.x + s * 0.003, an.y + 0.002, an.z - 0.0925))
        m.slab([(-0.033, 0.066), (-0.035, 0.004), (0.035, 0.004), (0.033, 0.066), (0, 0.077)], 0.036, 'Leather', DARK, move(an.x, an.y, an.z - 0.0925))
        m.ring((an.x, an.y + 0.03, an.z - 0.028), 0.052, 0.0036, 'Brass', '#b99a55', seg=20, sides=6)
        m.tube([(an.x, an.y + 0.08, an.z - 0.028), (an.x, an.y + 0.112, an.z - 0.024)], 0.004, 'Brass', '#b99a55', seg=6)
        for k in range(6):
            a = k * math.pi / 3
            m.tube([(an.x, an.y + 0.118, an.z - 0.023), (an.x, an.y + 0.118 + 0.017 * math.cos(a), an.z - 0.023 + 0.017 * math.sin(a))], [0.004, 0.001], 'Brass', '#c9ab66', seg=5)
        m.part = 'Soft'
    # The coat above the belt, with its sleeves; it hangs open over a waistcoat.
    body = [((0, 0.014, z(1.375)), (0.170, 0.116, 0.150)), ((0, 0.006, z(1.43)), (0.165, 0.104, 0.085)), ((0, 0.014, z(1.22)), (0.143, 0.104, 0.16)), ((0, 0.016, z(1.08)), (0.142, 0.108, 0.085)), ((-0.13, 0.012, z(1.455)), (0.13, 0.012, z(1.455)), 0.064, 0.064)]
    for n in 'LR':
        body += [limb(sk, 'Arm' + n, 0.066, 0.052), (J('Arm' + n) + Vector((0, 0, 0.004)), 0.0695), limb(sk, 'Fore' + n, 0.052, 0.044, b=0.86)]
    m.blob(body, 'Dyed', '#f6f0e6', 0.0125, 4, 7600, rough=0.013)
    for n in 'LR':
        el, wr = J('Fore' + n), J('Hand' + n)
        d = (wr - el).normalized()
        m.part = 'Fore' + n
        m.lathe([(0.0475, -0.062), (0.0555, -0.06), (0.0565, -0.018), (0.052, -0.014), (0.043, -0.03)], 'Dyed', '#d9d0c2', tuple(wr), rot=rot_to(d), seg=22, caps=False)
        m.lathe([(0.032, -0.05), (0.0355, 0.0), (0.0335, 0.004), (0.027, 0.0)], 'Cloth' if n == 'L' else 'Leather', LINEN if n == 'L' else '#6d4a2c', tuple(wr), rot=rot_to(d), seg=18)
        fist(m, sk, n, n == 'L')
    m.part = 'Chest'

    def front(x, up, out=0.0):  # on the coat
        return Vector((x, -0.118 * math.sqrt(max(0.05, 1 - (x / 0.186) ** 2)) - 0.012 * max(0, 1 - abs(up - 1.36) / 0.12) + 0.006 - out, z(up)))
    # Waistcoat, shirt and tie: a strip up the front that the coat leaves open.
    wide = lambda u: float(np.interp(u, [1.05, 1.13, 1.22, 1.31, 1.40, 1.47, 1.53], [0.052, 0.056, 0.062, 0.072, 0.077, 0.070, 0.052]))
    neck = lambda u: float(np.interp(u, [1.27, 1.46], [0.0, 0.066]))
    for part, us in (('Spine', np.linspace(1.05, 1.22, 7)), ('Chest', np.linspace(1.22, 1.53, 13))):
        m.part = part
        for mat, col, spans, out in (('Cloth', LINEN, lambda u: (-min(neck(u), wide(u)), min(neck(u), wide(u))), 0.004), ('Leather', VEST, lambda u: (-wide(u), -min(neck(u), wide(u))), 0.0085), ('Leather', VEST, lambda u: (min(neck(u), wide(u)), wide(u)), 0.0085)):
            bm = bmesh.new()
            rows = [[bm.verts.new(front(l + (r - l) * k / 4, u, out)) for k in range(5)] for u in us for l, r in (spans(u),)]
            for p, q in zip(rows, rows[1:]):
                for k in range(4):
                    if (p[k].co - p[k + 1].co).length + (q[k].co - q[k + 1].co).length > 1e-5: bm.faces.new([p[k], p[k + 1], q[k + 1], q[k]])
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
            bmesh.ops.dissolve_degenerate(bm, dist=1e-6, edges=bm.edges)
            if bm.faces: m.add(bm, mat, col, smooth=60)
    m.part = 'Chest'
    for s in (-1, 1): m.tube([front(s * neck(u), u, 0.0095) for u in np.linspace(1.275, 1.47, 7)], 0.0032, 'Leather', '#4d3d34', seg=6)
    m.tube([front(0, 1.475, 0.010), front(0.012, 1.43, 0.013), front(0.006, 1.36, 0.010)], [0.0045, 0.0055, 0.004], 'Leather', '#1b1614', seg=6, smooth_path=4)
    m.tube([front(0, 1.475, 0.010), front(-0.014, 1.44, 0.013), front(-0.010, 1.385, 0.010)], [0.0045, 0.0055, 0.004], 'Leather', '#1b1614', seg=6, smooth_path=4)
    for i, u in enumerate((1.085, 1.145, 1.205, 1.265)):
        m.part = 'Chest' if u >= 1.22 else 'Spine'
        m.ball(front(0, u, 0.010), (0.0065, 0.004, 0.0065), 'Brass', '#c7a558', seg=8)
    m.part = 'Spine'
    m.tube([front(0.004, 1.155, 0.013), front(0.03, 1.12, 0.014), front(0.05, 1.135, 0.012)], 0.0022, 'Brass', '#d9b765', seg=5, smooth_path=4)  # a watch chain
    m.part = 'Chest'
    for s in (-1, 1):
        m.tube([(s * 0.066, 0.058, z(1.545)), (s * 0.084, 0.008, z(1.543)), (s * 0.083, -0.055, z(1.512)), front(s * 0.092, 1.455, 0.004), front(s * 0.086, 1.375, 0.006), front(s * 0.070, 1.29, 0.004)], [0.02, 0.022, 0.024, 0.027, 0.024, 0.009], 'Dyed', '#dcd3c4', seg=8, flat=0.36, smooth_path=5)
    m.tube([(-0.067, 0.056, z(1.545)), (0, 0.086, z(1.546)), (0.067, 0.056, z(1.545))], 0.021, 'Dyed', '#dcd3c4', seg=8, flat=0.45, smooth_path=5)
    # The belt with its bullets, and the holster on the right hip.
    m.part = 'Hips'
    tilt = (3, -7, 0)
    m.lathe([(0.146, -0.029), (0.1515, -0.027), (0.1515, 0.027), (0.146, 0.029)], 'Leather', HIDE, (0, 0.016, z(1.01)), seg=40, size=(1, 0.80, 1), rot=tilt)
    ring = at((0, 0.016, z(1.01)), tilt)
    for k in range(-6, 15):
        a = math.radians(90 + k * 11)
        p = ring @ Vector((math.cos(a) * 0.1545, math.sin(a) * 0.1545 * 0.80, 0))
        m.cyl(p, 0.0056, 0.034, 'Brass', '#c08a42', seg=8); m.cyl(p + Vector((0, 0, 0.021)), 0.005, 0.01, 'Iron', '#8b8b88', r2=0.002, seg=8)
    m.box(ring @ Vector((0, -0.1235, 0)), (0.062, 0.008, 0.05), 'Brass', '#cda84f', bevel=0.004); m.box(ring @ Vector((0, -0.127, 0)), (0.04, 0.006, 0.03), 'Leather', DARK, bevel=0.003)
    hip = ring @ Vector((-0.158, -0.012, -0.02))
    m.slab([(-0.045, 0.045), (-0.05, -0.06), (-0.036, -0.2), (0.018, -0.215), (0.036, -0.08), (0.04, 0.045)], 0.012, 'Leather', '#6b4527', Matrix.Translation(hip + Vector((-0.004, 0, 0))) @ turn(90, 0, -90) @ turn(0, 0, -6), 0.004)
    m.tube([hip + Vector((-0.024, 0.0, 0.03)), hip + Vector((-0.026, -0.004, -0.08)), hip + Vector((-0.02, -0.018, -0.2))], [0.031, 0.029, 0.021], 'Leather', '#6b4527', seg=12, flat=0.72, smooth_path=3)
    # Something tied round the neck, in their colour.
    m.part = 'Chest'
    m.lathe([(0.062, -0.022), (0.077, -0.012), (0.0785, 0.008), (0.067, 0.026)], 'Dyed', '#fffaf0', (0, 0.012, z(1.535)), rot=(12, 0, 0), seg=28, size=(1, 1.02, 1), caps=False, wave=lambda a, t: 1 + 0.045 * math.sin(a * 7 + 5 * t))
    h = z(1.70)
    head(m, h)
    m.part = 'FaceRed'  # a moustache that hangs down past the mouth
    for s in (-1, 1):
        m.blob([((s * 0.004, -0.1, h - 0.043), (s * 0.026, -0.094, h - 0.049), 0.0085, 0.0095), ((s * 0.026, -0.094, h - 0.049), (s * 0.041, -0.08, h - 0.066), 0.0095, 0.008), ((s * 0.041, -0.08, h - 0.066), (s * 0.045, -0.073, h - 0.092), 0.008, 0.0045)], 'Hair', '#3a2415', 0.0042, 2, 500)
    m.part = 'FaceBlue'  # a scarf over nose and mouth
    m.lathe([(0.066, -0.095), (0.0775, -0.07), (0.083, -0.035), (0.086, -0.008), (0.0865, 0.002), (0.083, 0.0)], 'Dyed', '#f3ece0', (0, 0.004, h - 0.02), seg=40, size=(1, 1.19, 1), rot=(-7, 0, 0), caps=False, wave=lambda a, t: 1 + 0.02 * math.sin(a * 11) * (1 - t) + 0.07 * max(0, math.sin(-a)) ** 8 * (0.4 + 0.6 * t))
    m.slab([(-0.05, -0.02), (0, -0.115), (0.05, -0.02), (0.03, 0.03), (-0.03, 0.03)], 0.006, 'Dyed', '#e6ddcf', at((0, -0.083, h - 0.098), (70, 0, 0)), 0.002)
    solid = Model('x')
    for (p, mat), b in m.bins.items():
        if not p.startswith('Face'): solid.bins[(p, mat)] = b
    lit_by(m, tree_of(solid), reach=0.28, rays=26, strong=0.72, but=('Cloth',))
    del solid.bins[('Soft', 'Cloth')]  # the legs don't stay side by side, so they don't shade each other
    lit_by(m, tree_of(solid), reach=0.28, rays=26, strong=0.6, only=('Cloth',))
    return m, sk


def faces_apart(model):
    """What only one of them wears is a mesh of its own, so that it can be left out."""
    out = {}
    for kind in ('FaceRed', 'FaceBlue'):
        one = Model(kind)
        for key in [k for k in model.bins if k[0] == kind]: one.bins[('Head', key[1])] = model.bins.pop(key)
        out[kind] = one
    return out


# ---------------------------------------------------------------- hats. Nought is the middle of the skull.

def brim(m, wide, long, curl, col, dip=0.012):
    bm = bmesh.new()
    seg, steps = 48, 7
    for side in (0, 1):
        rings = []
        for k in range(steps + 1):
            t = k / steps
            ring = []
            for j in range(seg):
                a = 2 * math.pi * j / seg
                c, s = math.cos(a), math.sin(a)
                rx, ry = 0.083 + (wide - 0.083) * t, 0.101 + (long - 0.101) * t
                up = curl * (abs(c) ** 2.5) * t * t - dip * (abs(s) ** 3) * t * t
                ring.append(bm.verts.new((c * rx, s * ry + 0.012, up - (0.0055 if side else 0) * (1 - 0.3 * t))))
            rings.append(ring)
        for a, b in zip(rings, rings[1:]):
            for j in range(seg):
                f = [a[j], a[(j + 1) % seg], b[(j + 1) % seg], b[j]]
                bm.faces.new(f if side else f[::-1])
        if side == 0: rim = rings[-1]
        else:
            for j in range(seg): bm.faces.new([rim[j], rim[(j + 1) % seg], rings[-1][(j + 1) % seg], rings[-1][j]][::-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, 'Leather', col, move(0, 0, 0.052), smooth=50)


def crown(m, high, col, pinch, dent, top=0.72):
    """pinch: how far the front is pressed in from both sides. dent: how deep the crease on top is."""
    bm = bmesh.new()
    seg, steps = 48, 14
    prof = [(1.0, 0.0), (1.0, 0.012), (0.985, 0.2), (0.96, 0.45), (0.92, 0.7), (0.875, 0.88), (0.80, 0.97), (0.68, 1.0), (0.52, 1.0), (0.34, 1.0), (0.16, 1.0)]
    rings = []
    for r, t in prof:
        ring = []
        for j in range(seg):
            a = 2 * math.pi * j / seg
            c, s = math.cos(a), math.sin(a)
            x, y = c * 0.0865 * r, s * 0.1045 * r + 0.012
            x *= 1 - pinch * t * max(0, -s) ** 1.5 * (0.5 + 0.5 * r)
            zz = high * t * (1 + (0.06 if s < 0 else -0.05) * abs(s) * t)
            if t > 0.9: zz -= dent * math.exp(-(x / 0.024) ** 2) * (1 - max(0, r - 0.6) * 1.6)
            ring.append(bm.verts.new((x, y, zz)))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for j in range(seg): bm.faces.new([a[j], a[(j + 1) % seg], b[(j + 1) % seg], b[j]])
    bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, 'Leather', col, move(0, 0, 0.052), smooth=70)


def band(m, col, width=0.02):
    m.lathe([(0.0868, 0.002), (0.0895, 0.004), (0.0888, width), (0.0862, width + 0.002)], 'Dyed', col, (0, 0.012, 0.052), seg=40, size=(1, 1.205, 1))


def HatRed():
    """Black, flat on top, with a wide straight brim."""
    m = Model('HatRed')
    brim(m, 0.205, 0.215, 0.010, '#2b2523', 0.010); crown(m, 0.098, '#2b2523', 0.05, 0.006); band(m, '#fff8ee', 0.026)
    for k in range(9):
        a = math.radians(-90 + (k - 4) * 14)
        m.ball((math.cos(a) * 0.0915, math.sin(a) * 0.110 + 0.012, 0.068), (0.0058, 0.0058, 0.0058), 'Brass', '#dcc07a', seg=8)
    lit_by(m, tree_of(m), reach=0.2, rays=22, strong=0.6)
    return m


def HatBlue():
    """Pale felt, tall and creased, the brim rolled up at the sides."""
    m = Model('HatBlue')
    brim(m, 0.185, 0.212, 0.062, '#b59a74', 0.026); crown(m, 0.136, '#b59a74', 0.30, 0.034); band(m, '#fff8ee', 0.018)
    lit_by(m, tree_of(m), reach=0.2, rays=22, strong=0.6)
    return m


# ---------------------------------------------------------------- the revolver. Nought is where it's held; the muzzle points along -y, the handle down.

MUZZLE = Vector((0, -0.262, 0.071))
CYLINDER = Vector((0, -0.07, 0.057))


def Colt():
    m = Model('Colt')
    steel, blue, nut = '#5b5e63', '#34373d', '#6a3d22'
    m.part = 'Body'
    m.cyl((0, -0.182, 0.071), 0.0092, 0.16, 'Iron', blue, seg=16, rot=(90, 0, 0)); m.cyl((0, -0.261, 0.071), 0.0060, 0.0025, 'Iron', '#08080a', seg=12, rot=(90, 0, 0))
    m.cyl((0.0035, -0.165, 0.053), 0.0052, 0.115, 'Iron', blue, seg=10, rot=(90, 0, 0))
    m.slab([(-0.255, 0.079), (-0.245, 0.0895), (-0.236, 0.079)], 0.0026, 'Iron', blue, Matrix.Translation((-0.0013, 0, 0)) @ turn(90, 0, 90))
    side = Matrix.Translation((-0.0115, 0, 0)) @ turn(90, 0, 90)
    m.slab([(-0.036, 0.036), (-0.018, 0.034), (0.002, 0.027), (0.013, 0.045), (0.006, 0.074), (-0.012, 0.0845), (-0.036, 0.0845)], 0.023, 'Iron', steel, side, 0.0016)
    m.box((0, -0.068, 0.0812), (0.0215, 0.070, 0.0066), 'Iron', steel, bevel=0.0016); m.box((0, -0.068, 0.0338), (0.0215, 0.070, 0.0060), 'Iron', steel, bevel=0.0016)
    m.box((0, -0.100, 0.058), (0.0225, 0.007, 0.047), 'Iron', steel, bevel=0.002)
    m.tube([(0, -0.062, 0.038), (0, -0.058, 0.016), (0, -0.036, 0.008), (0, -0.016, 0.016), (0, -0.010, 0.034)], 0.0034, 'Brass', '#b98f45', seg=8, smooth_path=5, flat=1.6)
    m.tube([(0, -0.040, 0.036), (0, -0.034, 0.024), (0, -0.039, 0.015)], 0.0026, 'Iron', steel, seg=6, smooth_path=4)
    m.part = 'Grip'
    m.tube([(0, -0.006, 0.05), (0, 0.004, 0.024), (0, 0.003, -0.01), (0, 0.010, -0.038), (0, 0.022, -0.052)], [0.0135, 0.0145, 0.0155, 0.0185, 0.0165], 'Wood', nut, seg=14, smooth_path=5, flat=1.0)
    m.tube([(0, -0.0145, 0.046), (0, -0.0095, 0.022), (0, -0.0115, -0.008), (0, -0.007, -0.036), (0, 0.004, -0.058)], 0.0042, 'Brass', '#b98f45', seg=6, smooth_path=5)
    m.part = 'Hammer'
    m.tube([(0, 0.004, 0.066), (0, 0.014, 0.082), (0, 0.026, 0.088), (0, 0.036, 0.084)], [0.0055, 0.005, 0.0042, 0.003], 'Iron', steel, seg=8, smooth_path=4)
    # It turns, so it's a part of its own, about CYLINDER.
    m.part = 'Cylinder'
    c = CYLINDER
    flutes = lambda a, t: 1 - 0.13 * max(0, math.cos(a * 6)) ** 6 * (1 if t < 0.62 else 0)
    m.lathe([(0.0185, -0.0255), (0.0205, -0.0235), (0.0208, 0.004), (0.0208, 0.021), (0.0195, 0.0245)], 'Iron', '#6d7076', tuple(c), seg=48, rot=(-90, 0, 0), wave=flutes)
    for k in range(6):
        a = k * math.pi / 3
        m.cyl(c + Vector((math.cos(a) * 0.0128, 0.0246, math.sin(a) * 0.0128)), 0.0052, 0.0022, 'Brass', '#c99a52', seg=10, rot=(90, 0, 0))
        m.cyl(c + Vector((math.cos(a) * 0.0128, -0.0252, math.sin(a) * 0.0128)), 0.0046, 0.0012, 'Iron', '#0b0b0d', seg=10, rot=(90, 0, 0))
    lit_by(m, tree_of(m), reach=0.05, rays=20, strong=0.55)
    return m


def Bullet():
    """What is pushed into it, a little large."""
    m = Model('Bullet')
    m.lathe([(0.0062, -0.017), (0.0070, -0.0165), (0.0070, -0.0145), (0.0060, -0.014), (0.0060, 0.006), (0.0056, 0.0065), (0.0052, 0.012), (0.0032, 0.0175), (0.0, 0.0195)], 'Brass', '#d8a352', seg=14)
    return m
