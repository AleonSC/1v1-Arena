"""The guests: a head, a body and clothes that bend (see soft.py), and what's stiff.

What bends is made as one with the hips at the origin, arms and legs a little out: Rig.cs has the pose. What's stiff (hair, eyes, mouths,
shoes) has its joint at the origin. All of it looks along -y. What a mesh's vertices take their colour from is in their alpha:
0 their own colour, 1 the garment's main colour, 0.5 its second one. DenKid.cs picks the parts an outfit needs.
Their right hand is at -x. Side parts end in L or R.
"""
from soft import *
from props import rounded
import random

MAIN, TRIM = 1.0, 0.5
W = '#ffffff'


def both(model, name, make):
    """A part for the right side, and mirrored for the left."""
    for side, m in (('R', Matrix.Identity(4)), ('L', scale(-1, 1, 1))):
        t = Skin(name); t.part = name + side; make(t); model.merge(t, m)


def oval(rx, ry, z, n=28, power=2.35, dy=0.0, dx=0.0):
    out = []
    for i in range(n):
        a = i * 2 * math.pi / n; c, s = math.cos(a), math.sin(a)
        out.append((dx + math.copysign(abs(c) ** (2 / power), c) * rx, dy + math.copysign(abs(s) ** (2 / power), s) * ry, z))
    return out


def skin(m, rings, mat, alpha, caps=(True, True), smooth=60, col=W, **k):
    """Rings from the bottom up."""
    bm = bmesh.new(); vs = [[bm.verts.new(p) for p in r] for r in rings]; n = len(vs[0])
    for a, b in zip(vs, vs[1:]):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    if caps[0]: bm.faces.new(vs[0][::-1])
    if caps[1]: bm.faces.new(vs[-1])
    m.add(bm, mat, col, smooth=smooth, alpha=alpha, **k)


# ---------------------------------------------------------------- the head

MID = (0, 0.004, 0.188)
EYES = 0.178


def face(P):
    """The head, its joint at 0."""
    Q_ = right(P); d = join(egg(P, MID, (0.158, 0.148, 0.160)), egg(P, (0, -0.014, 0.112), (0.134, 0.124, 0.092)), k=0.06)
    d = join(d, egg(P, (0, -0.146, 0.146), (0.021, 0.020, 0.017)), k=0.016); d = join(d, cone(P, (0, 0.006, -0.08), (0, 0.004, 0.08), 0.046, 0.047), k=0.045)
    ear = cut(egg(Q_, (0.156, 0.012, 0.158), (0.021, 0.036, 0.041), (0, -10, 14)), -egg(Q_, (0.176, 0.000, 0.160), (0.012, 0.019, 0.024), (0, -10, 14)), k=0.010)
    return join(d, ear, k=0.014)


def smooth_face(P):
    """The same without a nose, for what's drawn on it."""
    return join(egg(P, MID, (0.158, 0.148, 0.160)), egg(P, (0, -0.014, 0.112), (0.134, 0.124, 0.092)), k=0.06)


def on_face(x, z, lift=0.0): return lay(smooth_face, [(x, 0, z)], (0, 1, 0), lift)[0]


def Head(m):
    up = np.array((0, 0, NECK))
    def blush(V):  # their cheeks: skin times this is what flush is in DenKid.cs
        q = V - up; red = np.exp(-(((np.abs(q[:, 0]) - 0.090) / 0.026) ** 2 + ((q[:, 2] - 0.120) / 0.018) ** 2) ** 1.5) * (q[:, 1] < 0); return 1 - red[:, None] * (1 - np.array((1.0, 0.80, 0.76)))
    m.part = 'Head'; m.skinned(lambda P: face(P - up), (-0.19, -0.18, NECK - 0.075), (0.19, 0.17, NECK + 0.36), 0.0072, 'Skin', shades=blush, faces=5200, cuts=[((0, 0, NECK - 0.062), (0, 0, -1))])
    m.part = 'Eyes'; m.stiff.add('Eyes')  # round a point of their own, so that they can blink
    def button(x, z, rx, rz, deep, mat, col, out=0.0, **k):
        p = Vector(on_face(x, EYES + z, out)); n_ = Vector(slope(smooth_face, np.array([p]))[0]); q = (-n_).to_track_quat('Y', 'Z').to_matrix().to_4x4()
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=k.get('seg', 24), v_segments=k.get('seg', 24) * 2 // 3, radius=1)
        m.add(bm, mat, col, move(0, 0, -EYES) @ Matrix.Translation(p) @ q @ turn(x=90) @ scale(rx, rz, deep), smooth=80, alpha=0.0)
    for s in (-1, 1):
        button(s * 0.056, 0, 0.0205, 0.031, 0.0085, 'Gloss', '#1b1416'); button(s * 0.056 - 0.006, 0.011, 0.0062, 0.0085, 0.0022, 'Glow', '#ffffff', 0.0075, seg=12); button(s * 0.056 + 0.007, -0.013, 0.0035, 0.0045, 0.0016, 'Glow', '#d8d8e8', 0.0066, seg=10)
    lying = lambda pts, lift: lay(smooth_face, [(x, 0, z) for x, z in pts], (0, 1, 0), lift)
    m.part = 'Brows'; m.stiff.add('Brows')
    for s in (-1, 1): m.tube(lying([(s * 0.032, 0.2245), (s * 0.058, 0.2345), (s * 0.084, 0.2275)], 0.002), [0.0050, 0.0066, 0.0034], 'Hair', W, seg=10, smooth_path=6, alpha=MAIN)
    m.part = 'Smile'; m.stiff.add('Smile')
    m.tube(lying([(x, 0.0905 + 5.5 * x * x) for x in np.linspace(-0.045, 0.045, 13)], 0.0005), [0.0012, 0.0028, 0.0036, 0.0040, 0.0042, 0.0043, 0.0043, 0.0043, 0.0042, 0.0040, 0.0036, 0.0028, 0.0012], 'Paint', '#7a2c28', seg=8, alpha=0.0)
    m.part = 'Grin'; m.stiff.add('Grin')
    curved = lambda pts, lift, col: patch(m, smooth_face, [(x, 0, z) for x, z in pts], (0, 1, 0), 'Paint', col, lift=lift)
    curved([(x, 0.100) for x in np.linspace(-0.047, 0.047, 9)] + [(0.047 * math.cos(a), 0.100 - 0.040 * math.sin(a)) for a in np.linspace(0, math.pi, 21)[1:-1]], 0.0010, '#5a1618')
    curved([(x, 0.0995) for x in np.linspace(-0.041, 0.041, 9)] + [(x, 0.0885) for x in np.linspace(0.038, -0.038, 9)], 0.0018, '#fbf6ea')
    curved([(0.024 * math.cos(a), 0.0665 + 0.0060 * math.sin(a) * (1.0 if math.sin(a) < 0 else 1.6) + 0) for a in np.linspace(0, 2 * math.pi, 21)[:-1]], 0.0018, '#d8605c')
    m.part = 'Oh'; m.stiff.add('Oh')
    curved([(0.015 * math.cos(a), 0.088 + 0.019 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 25)[:-1]], 0.0010, '#5a1618')
    # For the face-off: gritted teeth, and brows that come down with the lids under them.
    m.part = 'Grit'; m.stiff.add('Grit')
    frown = lambda x, z: (x, z - 4.5 * x * x)
    def teeth(wide, low, high): return [frown(x, high) for x in np.linspace(-wide, wide, 11)] + [frown(x, low) for x in np.linspace(wide, -wide, 11)]
    curved(teeth(0.047, 0.0765, 0.1070), 0.0010, '#5a1618'); curved(teeth(0.0425, 0.0810, 0.1025), 0.0018, '#fbf6ea'); curved(teeth(0.0425, 0.0909, 0.0924), 0.0024, '#5a1618')
    for x in np.linspace(-0.031, 0.031, 6): curved([frown(x - 0.0008, 0.1025), frown(x + 0.0008, 0.1025), frown(x + 0.0008, 0.0810), frown(x - 0.0008, 0.0810)], 0.0024, '#5a1618')
    m.part = 'Scowl'; m.stiff.add('Scowl')
    for s in (-1, 1):
        m.tube(lying([(s * 0.022, 0.2060), (s * 0.056, 0.2235), (s * 0.094, 0.2390)], 0.0085), [0.0062, 0.0088, 0.0040], 'Hair', W, seg=10, smooth_path=6, alpha=MAIN)
        p = Vector(on_face(s * 0.056, EYES)); n_ = Vector(slope(smooth_face, np.array([p]))[0]); q = (-n_).to_track_quat('Y', 'Z').to_matrix().to_4x4()
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=28, v_segments=18, radius=1.0)
        bmesh.ops.transform(bm, matrix=Matrix.Translation(p) @ q @ turn(x=90) @ scale(0.0245, 0.0350, 0.0118), verts=bm.verts)
        slit = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(s * 0.056, p.y, EYES + 0.0120), plane_no=(-s * 0.46, 0, 1), clear_inner=True)
        bmesh.ops.holes_fill(bm, edges=[e for e in slit['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]); m.add(bm, 'Skin', W, smooth=50, alpha=TRIM)


def cap(m, line, size=(0.174, 0.168, 0.168), mid=(0, 0.008, 0.192), mat='Hair', lump=None, alpha=MAIN, thick=0.86, na=56, nt=14, col=W, **k):
    """Something that covers the head from its crown down to a line. line(a): how many degrees from the top it reaches, a from 0 at the front to +-180 at the back."""
    bm = bmesh.new(); top = bm.verts.new((mid[0], mid[1], mid[2] + size[2] * (1 + (lump(0, 0) if lump else 0)))); rings = []
    for j in range(1, nt + 2):
        t = min(1, j / nt); row = []
        for i in range(na):
            a = i * 360 / na; a = a - 360 if a > 180 else a
            f = math.radians(line(a) * t); q = (1 + (lump(a, t) if lump else 0)) * (thick if j > nt else 1)
            row.append(bm.verts.new((mid[0] + size[0] * q * math.sin(f) * math.sin(math.radians(a)), mid[1] - size[1] * q * math.sin(f) * math.cos(math.radians(a)), mid[2] + size[2] * q * math.cos(f))))
        rings.append(row)
    for i in range(na): bm.faces.new((top, rings[0][i], rings[0][(i + 1) % na]))
    for a, b in zip(rings, rings[1:]):
        for i in range(na): bm.faces.new((a[i], b[i], b[(i + 1) % na], a[(i + 1) % na]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, mat, col, smooth=k.pop('smooth', 55), alpha=alpha, **k)


def between(a, *points):
    """Reads a value off a line through (angle, value) points, the same on both sides."""
    a = abs(a); xs, ys = zip(*points)
    return float(np.interp(a, xs, ys))


def lathed(m, c, r, mat='Cloth', col='#e4528f', alpha=0.0, rot=(0, 0, 0), thick=0.008): m.ring(c, r, thick, mat, col, rot=rot, seg=18, sides=8, alpha=alpha)


def Hair(m):
    m.part = 'HairBowl'
    cap(m, lambda a: between(a, (0, 74), (52, 78), (66, 104), (105, 112), (125, 134), (180, 140)), lump=lambda a, t: 0.02 * t + 0.012 * math.sin(math.radians(a) * 14) * t ** 3)
    m.part = 'HairCurtains'
    cap(m, lambda a: between(a, (0, 40), (8, 52), (30, 80), (52, 94), (70, 112), (110, 116), (130, 136), (180, 142)), lump=lambda a, t: 0.075 * math.exp(-((abs(a) - 26) / 26) ** 2) * (0.4 + t) - 0.05 * math.exp(-(a / 7) ** 2) + 0.012 * math.sin(math.radians(a) * 17) * t ** 2, na=80)
    m.part = 'HairSpikes'
    cap(m, lambda a: between(a, (0, 60), (50, 66), (70, 92), (110, 104), (130, 128), (180, 134)))
    r = random.Random(4)
    for i in range(60):  # evenly round the crown, a sunflower's way
        t = (i + 0.5) / 60; f = math.acos(1 - t * 1.02); a = i * 2.39996
        d = Vector((math.sin(f) * math.sin(a), -math.sin(f) * math.cos(a), math.cos(f)))
        if d.y < -0.60 or (d.z < 0.25 and d.y < 0.2): continue
        p = Vector((0, 0.008, 0.192)) + Vector((d.x * 0.166, d.y * 0.160, d.z * 0.160)); up = (d + Vector((0, -0.18, 0.42))).normalized()
        q = up.to_track_quat('Z', 'Y').to_matrix().to_4x4(); bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=False, segments=8, radius1=0.036, radius2=0.002, depth=0.085 + r.uniform(0, 0.03))
        m.add(bm, 'Hair', W, Matrix.Translation(p + up * 0.036) @ q, smooth=70, alpha=MAIN)
    m.part = 'HairPonytail'
    cap(m, lambda a: between(a, (0, 56), (40, 72), (66, 98), (100, 104), (130, 128), (180, 134)), lump=lambda a, t: 0.012 * math.sin(math.radians(a) * 20) * t)
    m.blob([((0, 0.165, 0.275), (0, 0.235, 0.245), 0.030, 0.052), ((0, 0.235, 0.245), (0, 0.262, 0.14), 0.052, 0.046), ((0, 0.262, 0.14), (0, 0.246, 0.035), 0.044, 0.012)], 'Hair', W, voxel=0.011, smooth=3, faces=700, alpha=MAIN)
    lathed(m, (0, 0.178, 0.270), 0.031, rot=(68, 0, 0), thick=0.011)
    for s in (-1, 1): m.tube([(s * 0.100, -0.112, 0.255), (s * 0.140, -0.086, 0.19), (s * 0.146, -0.076, 0.115)], [0.014, 0.012, 0.003], 'Hair', W, seg=8, smooth_path=5, alpha=MAIN)
    m.part = 'HairLong'
    cap(m, lambda a: between(a, (0, 50), (12, 58), (44, 84), (62, 118), (100, 134), (180, 148)), lump=lambda a, t: 0.03 * t + 0.012 * math.sin(math.radians(a) * 15) * t, na=72)
    m.blob([((s * 0.09, 0.105, 0.17), (s * 0.10, 0.125, -0.055), 0.075, 0.038) for s in (-1, 1)] + [((0, 0.13, 0.17), (0, 0.145, -0.075), 0.075, 0.042)] + [((s * 0.150, 0.0, 0.17), (s * 0.142, 0.03, -0.01), 0.032, 0.022) for s in (-1, 1)], 'Hair', W, voxel=0.013, smooth=4, faces=1300, alpha=MAIN)
    m.part = 'HairAfro'
    r = random.Random(7); balls = [((0, 0.062, 0.300), (0.218, 0.190, 0.192))]
    for i in range(46):
        t = (i + 0.5) / 46; f = math.acos(1 - t * 1.5); a = i * 2.39996; d = Vector((math.sin(f) * math.sin(a), -math.sin(f) * math.cos(a), math.cos(f)))
        balls.append(((d.x * 0.202, 0.062 + d.y * 0.170, 0.300 + d.z * 0.178), 0.050 + r.uniform(0, 0.01)))
    m.blob(balls, 'Hair', W, voxel=0.017, smooth=2, faces=2600, alpha=MAIN, rough=0.012)
    m.part = 'HairBuzz'
    cap(m, lambda a: between(a, (0, 62), (48, 68), (64, 92), (100, 100), (130, 126), (180, 130)), size=(0.1655, 0.1565, 0.1645), mid=(0, 0.005, 0.189), thick=0.95)
    m.part = 'HairBuns'
    cap(m, lambda a: between(a, (0, 54), (40, 70), (66, 98), (100, 104), (130, 130), (180, 136)), lump=lambda a, t: 0.010 * math.sin(math.radians(a) * 18) * t - 0.03 * math.exp(-(a / 6) ** 2) * (t < 0.99))
    for s in (-1, 1):
        m.ball((s * 0.112, 0.025, 0.372), 0.062, 'Hair', W, seg=20, alpha=MAIN); lathed(m, (s * 0.090, 0.022, 0.328), 0.036, rot=(0, s * 26, 0), col='#f0b429', thick=0.010)
        m.ring((s * 0.112, 0.025, 0.372), 0.054, 0.012, 'Hair', W, rot=(0, s * 26, 0), seg=20, sides=6, alpha=MAIN)
    m.part = 'HairHiTop'
    cap(m, lambda a: between(a, (0, 60), (48, 66), (64, 92), (100, 100), (130, 126), (180, 130)), size=(0.1655, 0.1565, 0.1645), mid=(0, 0.005, 0.189), thick=0.95)
    skin(m, [oval(0.150, 0.140, 0.235, dy=0.008), oval(0.162, 0.150, 0.29, dy=0.008), oval(0.168, 0.156, 0.42, dy=0.008), oval(0.162, 0.150, 0.442, dy=0.008), oval(0.145, 0.134, 0.45, dy=0.008)], 'Hair', MAIN)


# ---------------------------------------------------------------- the body, dressed

SIDE = np.array((0.0, 1.0, 0.0))
on_arm = lambda s: SHOULDER + ALONG * s
on_leg = lambda s: HIP + DOWN * s
WRIST = ARM + FORE
ROOT = SHOULDER + np.array((-0.015, 0, -0.033))  # shoulders slope down a little

TEE = [(-0.03, 0.135, 0.112, 0.003), (0.0, 0.135, 0.111, 0.003), (0.08, 0.130, 0.105, 0), (0.16, 0.132, 0.106, -0.002), (0.24, 0.133, 0.102, 0), (0.30, 0.126, 0.092, 0.003), (0.342, 0.105, 0.074, 0.006), (0.366, 0.070, 0.062, 0.006), (0.42, 0.058, 0.058, 0.004)]
HOOD = [(-0.050, 0.138, 0.114, 0.003), (-0.022, 0.146, 0.121, 0.003), (0.02, 0.145, 0.119, 0.002), (0.08, 0.139, 0.113, 0), (0.16, 0.141, 0.114, -0.002), (0.24, 0.141, 0.110, 0), (0.30, 0.132, 0.099, 0.003), (0.347, 0.111, 0.080, 0.006), (0.376, 0.074, 0.067, 0.006), (0.42, 0.064, 0.064, 0.004)]
JACK = [(-0.038, 0.137, 0.114, 0.003), (-0.012, 0.145, 0.120, 0.003), (0.02, 0.144, 0.118, 0.002), (0.08, 0.139, 0.112, 0), (0.16, 0.141, 0.113, -0.002), (0.24, 0.141, 0.109, 0), (0.30, 0.132, 0.098, 0.003), (0.347, 0.111, 0.080, 0.006), (0.376, 0.076, 0.069, 0.006), (0.44, 0.066, 0.066, 0.004)]
HOLE = [(np.array((0.128, 0, 0.30)), np.array((0.985, 0, -0.17))), (np.array((0.113, 0, 0.223)), np.array((0.707, 0, 0.707)))]  # where a sleeve is sewn on: down the shoulder, and out under the arm


def under(P): return join(trousers(P), shorts(P), k=0.004)
def tee(P): Q_ = right(P); return join(join(stack(P, TEE), under(P) - 0.0055, k=0.02), chain(Q_, [ROOT, on_arm(0.06), on_arm(0.17)], [0.0440, 0.0515, 0.0625]), k=0.055)
def hoodie(P): Q_ = right(P); return join(join(stack(P, HOOD), under(P) - 0.0075, k=0.02), chain(Q_, [ROOT, on_arm(0.07), on_arm(ARM), on_arm(0.295), on_arm(0.338)], [0.0480, 0.0530, 0.0500, 0.0480, 0.0320], k=0.02), k=0.055)
def jacket(P): Q_ = right(P); return join(join(stack(P, JACK), under(P) - 0.0070, k=0.02), chain(Q_, [ROOT, on_arm(0.07), on_arm(ARM), on_arm(0.295), on_arm(0.338)], [0.0475, 0.0515, 0.0475, 0.0460, 0.0320], k=0.02), k=0.055)
def tops(P): return join(tee(P), hoodie(P), jacket(P), k=0.004)  # what goes over any of them


def hand(P):
    """Fingers down, a little bent; the palm looks to the body, the thumb is in front. Their left one, on its arm."""
    q = P - on_arm(WRIST); q = np.stack([-(q @ np.array((C45, 0, S45))), q[:, 1], -(q @ ALONG)], 1)
    palm = join(egg(q, (0.002, 0.000, -0.036), (0.0175, 0.0315, 0.030)), cone(q, (0, 0, 0.03), (0.001, 0, -0.026), 0.0225, 0.0205), k=0.022)
    fingers = [chain(q, [(0.002, y * 0.88, -0.046), (0.0055, y * 1.10, -0.071 - l), (0.0165, y * 1.06, -0.087 - l)], [0.0120, 0.0112, 0.0094], k=0.004) for y, l in ((-0.0225, 0.000), (-0.0075, 0.004), (0.0075, 0.003), (0.0225, -0.004))]
    thumb = chain(q, [(0.003, -0.014, -0.018), (0.008, -0.034, -0.040), (0.0145, -0.041, -0.060)], [0.0135, 0.0125, 0.0100], k=0.006)
    return join(join(palm, thumb, k=0.012), join(*fingers, k=0.0045), k=0.009)


def arm(P): return join(chain(P, [ROOT, on_arm(0.08), on_arm(ARM - 0.01), on_arm(ARM + 0.06), on_arm(WRIST)], [0.0370, 0.0365, 0.0315, 0.0315, 0.0228], k=0.02), hand(P), k=0.014)


def round_trunk(V, F, name=None):
    """How cloth goes round a trunk: up over the shoulders too."""
    a = np.degrees(np.arctan2(V[:, 0], V[:, 1] * 1.25)) % 360; r = np.hypot(V[:, 0], V[:, 1] * 1.25); v = V[:, 2] + np.maximum(0, 0.135 - r) * 0.9 * ease(0.27, 0.35, V[:, 2]); out = []
    for f in F:
        u = [a[i] for i in f]
        if max(u) - min(u) > 180: u = [x + 360 if x < 180 else x for x in u]
        out += [(x / 360 * 5, v[i] / 0.16) for x, i in zip(u, f)]
    return out


def dress(V, F, name):
    """Cloth on a top: round the arm on a sleeve, else round the trunk."""
    if not name.startswith('Arm'): return round_trunk(V, F)
    way = 1 if V[:, 0].mean() > 0 else -1; M_ = V * (way, 1, 1); uv = round_uv(SHOULDER, ALONG, SIDE, 2)(M_, F)
    return uv


def Tops(m):
    def cloth(name, shape, hem, neck, reach, voxel=0.0125):
        """The top itself, its sleeves as parts of their own. neck: where it's cut off there. reach: how far down the arm it goes."""
        flip = np.array((-1, 1, 1)); end = on_arm(reach)
        m.part = 'Chest' + name
        m.skinned(shape, (-0.52, -0.16, hem - 0.03), (0.52, 0.16, 0.47), voxel, 'Cloth', alpha=MAIN, uv=dress, cuts=[((0, 0, hem), (0, 0, -1)), (*neck, lambda c: abs(c.x) < 0.090 and c.z > 0.3), (end, ALONG, lambda c: c.x > 0.165), (end * flip, ALONG * flip, lambda c: c.x < -0.165)],
                  split=[(HOLE, 'Arm' + name + 'L', MAIN), ([(p * flip, n_ * flip) for p, n_ in HOLE], 'Arm' + name + 'R', MAIN)])
    tilt = lambda deg: np.array((0, -math.sin(math.radians(deg)), math.cos(math.radians(deg))))
    up, x = np.array((0, 0, 1.0)), np.array((1.0, 0, 0))

    # A tee
    neck = np.array((0, 0.004, 0.373)); cloth('Tee', tee, -0.012, (neck, tilt(16)), 0.112)
    m.part = 'ChestTee'
    band(m, tee, neck, tilt(16), x, -0.002, [(-0.004, -0.012), (0.0030, -0.010), (0.0052, -0.004), (0.0048, 0.004), (0.0015, 0.008), (-0.006, 0.006), (0.55, -0.004, 0.55), (0.10, -0.012, 0.10)], alpha=TRIM, tiles=6)
    band(m, tee, (0, 0.002, -0.012), up, x, 0, [(-0.003, 0.0185), (0.0022, 0.018), (0.0028, 0.011), (0.0024, 0.0), (0.0006, -0.005), (-0.005, -0.004), (0.86, 0.004, 0.86), (0.60, 0.012, 0.60)], alpha=MAIN, tiles=5, n=64)
    picture_on(m, tee, 0, 0.195, 0.17, 0.17, 'PrintTee')
    def sleeve(t): band(t, tee, SHOULDER, ALONG, SIDE, 0.112, [(-0.003, -0.0205), (0.0020, -0.020), (0.0026, -0.012), (0.0020, 0.0), (0.0002, 0.005), (-0.005, 0.004), (0.80, -0.004, 0.80), (0.30, -0.012, 0.30)], alpha=TRIM, tiles=2, n=36)
    pair(m, 'ArmTee', sleeve)

    # A hoodie
    m.calm['ChestHoodie'] = 0.5
    cloth('Hoodie', hoodie, -0.026, ((0, 0, 0.392), up), 0.328); m.part = 'ChestHoodie'
    band(m, hoodie, (0, 0.002, -0.042), up, x, 0, [(-0.004, 0.0345), (0.0012, 0.034), (0.0016, 0.022), (0.0010, 0.004), (-0.0010, -0.003), (-0.006, -0.003), (0.86, 0.004, 0.86), (0.60, 0.012, 0.60)], alpha=MAIN, tiles=5, n=64)
    def hood(P):
        q = P - np.array((0, 0, WAIST)); Q_ = right(q)
        d = join(egg(q, (0, 0.084, 0.284), (0.102, 0.054, 0.052)), egg(q, (0, 0.110, 0.235), (0.076, 0.036, 0.072)), egg(Q_, (0.066, 0.030, 0.290), (0.046, 0.066, 0.034), (0, 14, 0)), chain(Q_, [(0.074, 0.02, 0.296), (0.056, -0.040, 0.286), (0.0, -0.074, 0.270)], [0.026, 0.022, 0.017]), k=0.032)
        return cut(d, -cone(q, (0, -0.004, 0.20), (0, -0.012, 0.50), 0.053, 0.074), k=0.012)
    m.skinned(hood, (-0.16, -0.12, 0.23), (0.16, 0.18, 0.47), 0.0078, 'Cloth', alpha=MAIN, uv=round_trunk, faces=1900)
    pouch = [(-0.094, -0.022), (0.094, -0.022), (0.094, 0.018), (0.062, 0.088), (-0.062, 0.088), (-0.094, 0.018)]
    patch(m, hoodie, [(x_, 0, z) for x_, z in soft_corners(pouch, 0.014)], (0, 1, 0), 'Cloth', W, MAIN, high=0.0060, rim=0.10, uv=lambda p: (p[0] / 0.16, p[2] / 0.16))
    for s in (-1, 1): m.tube(lay(lambda P: join(hoodie(P), hood(P), k=0.01), [(s * x_, 0, z) for x_, z in ((0.026, 0.350), (0.030, 0.325), (0.033, 0.300), (0.034, 0.275), (0.033, 0.258 - 0.012 * s))], (0, 1, 0), 0.0025), [0.0042] * 4 + [0.0052], 'Cloth', W, seg=8, smooth_path=4, alpha=TRIM)
    picture_on(m, hoodie, 0, 0.200, 0.165, 0.165, 'PrintHoodie')
    def cuff(shape):
        pipe = lambda P: chain(P, [on_arm(0.30), on_arm(0.40)], [0.0355, 0.0325])
        return lambda t: band(t, pipe, SHOULDER, ALONG, SIDE, WRIST, [(-0.004, -0.0400), (0.0058, -0.0375), (0.0060, -0.031), (0.0028, -0.024), (0.0015, -0.012), (0.0020, -0.002), (0.0002, 0.003), (-0.004, 0.002), (0.72, -0.004, 0.72), (0.30, -0.012, 0.30)], alpha=TRIM, tiles=2, n=36)
    pair(m, 'ArmHoodie', cuff(hoodie))

    # A jacket, or a shirt
    m.calm['ChestJacket'] = 0.45
    neck = np.array((0, 0.006, 0.378)); cloth('Jacket', jacket, -0.018, (neck, tilt(12)), 0.328); m.part = 'ChestJacket'
    band(m, jacket, (0, 0.002, -0.033), up, x, 0, [(-0.004, 0.0325), (0.0012, 0.032), (0.0016, 0.020), (0.0010, 0.003), (-0.0010, -0.003), (-0.006, -0.003), (0.86, 0.004, 0.86), (0.60, 0.012, 0.60)], alpha=TRIM, tiles=5, n=64)
    stand = lambda P: stack(P, [(0.32, 0.082, 0.080, 0.006), (0.38, 0.072, 0.073, 0.004), (0.44, 0.079, 0.080, 0.002)])
    band(m, stand, neck, tilt(12), x, 0, [(0.004, -0.026), (0.0045, -0.016), (0.002, 0.0), (0.0030, 0.020), (0.0025, 0.028), (-0.0005, 0.032), (-0.0045, 0.030), (-0.007, 0.018), (-0.010, 0.0), (0.45, -0.010, 0.45)], alpha=TRIM, tiles=5, n=56, dark=0.8)
    path = [(0, 0, z) for z in (0.368, 0.34, 0.30, 0.24, 0.18, 0.12, 0.06, 0.0, -0.026)]
    strip(m, jacket, path, (0, 1, 0), 0.026, 0.0030, 'Cloth', W, MAIN); strip(m, jacket, path, (0, 1, 0), 0.0075, 0.0046, 'Steel', '#c9ced2')
    m.box(tuple(np.array(lay(jacket, [(0, 0, 0.338)], (0, 1, 0), 0.0068)[0])), (0.011, 0.005, 0.022), 'Steel', '#dfe3e6', bevel=0.002, seg=2, rot=(-28, 0, 0), alpha=0.0)
    for s in (-1, 1): strip(m, jacket, [(s * 0.066, 0, 0.086), (s * 0.082, 0, 0.060), (s * 0.097, 0, 0.034)], (0, 1, 0), 0.011, 0.0028, 'Cloth', W, TRIM)
    picture_on(m, jacket, -0.070, 0.245, 0.062, 0.062, 'PrintJacket', n=6)
    pair(m, 'ArmJacket', cuff(jacket))


def pair(m, name, make):
    """Their left one is made, the right one is its mirror image."""
    t = Skin(name); t.part = name + 'L'; make(t); m.merge(t, Matrix.Identity(4), part=name + 'L'); m.merge(t, scale(-1, 1, 1), part=name + 'R')


def soft_corners(pts, r, n=5, step=0.012):
    """An outline with its corners rounded off, and enough of them to lie on something round."""
    out = []; k = len(pts)
    for i in range(k):
        a, b, c = (np.array(pts[j % k], float) for j in (i - 1, i, i + 1)); u, v = (a - b) / np.linalg.norm(a - b), (c - b) / np.linalg.norm(c - b)
        p, q = b + u * r, b + v * r; out += [tuple(p * (1 - t) ** 2 + b * 2 * t * (1 - t) + q * t * t) for t in np.linspace(0, 1, n)]
    return [tuple(p) for p in fine(out, step)]


def Arms(m):
    low, high = (0.12, -0.06, -0.02), (0.54, 0.06, 0.40)
    pair(m, 'ArmSkin', lambda t: t.skinned(arm, low, high, 0.0042, 'Skin', alpha=MAIN, faces=2300, longest=0.018, cuts=[(on_arm(0.085), -ALONG)]))
    pair(m, 'Hand', lambda t: t.skinned(arm, low, high, 0.0042, 'Skin', alpha=MAIN, faces=2100, longest=0.018, cuts=[(on_arm(WRIST - 0.035), -ALONG)]))


SEAT = [(-0.105, 0.080, 0.070, 0.005), (-0.065, 0.118, 0.100, 0.007), (-0.02, 0.127, 0.104, 0.006), (0.03, 0.122, 0.099, 0.003), (0.10, 0.114, 0.092, 0)]
def trousers(P): return join(stack(P, SEAT), limb(right(P), HIP, DOWN, [(0.0, 0.053, 0.067), (0.10, 0.0590, 0.0655), (0.26, 0.0520, 0.0550), (0.36, 0.0510, 0.0545), (0.52, 0.0570, 0.0640)]), k=0.035)
def flares(P): return join(stack(P, SEAT), limb(right(P), HIP, DOWN, [(0.0, 0.054, 0.068), (0.10, 0.0630, 0.0700), (0.26, 0.0660, 0.0720), (0.40, 0.0790, 0.0860), (0.525, 0.0930, 0.1010)]), k=0.030)
def shorts(P): return join(stack(P, SEAT), limb(right(P), HIP, DOWN, [(0.0, 0.054, 0.068), (0.10, 0.0620, 0.0690), (0.24, 0.0690, 0.0720)]), k=0.035)
def leg(P): return join(limb(P, HIP, DOWN, [(0.0, 0.050, 0.056), (0.12, 0.0465, 0.0500), (0.25, 0.0385, 0.0410), (0.30, 0.0375, 0.0390), (0.42, 0.0330, 0.0340), (0.53, 0.0270, 0.0300)]), egg(P, on_leg(0.345) + np.array((0, 0.010, 0)), (0.034, 0.035, 0.062), (0, -6, 0)), k=0.03)


def leg_uv(V, F, name=None):
    """Cloth round each leg; both halves of the seat are each other's mirror image."""
    way = {i: 1 if np.mean([V[j][0] for j in f]) > 0 else -1 for i, f in enumerate(F)}; out = []; axis = lambda z: HIP[0] + SL / CL * np.maximum(0, HIP[2] - z)
    for i, f in enumerate(F):
        a = [math.degrees(math.atan2(V[j][1], V[j][0] * way[i] - axis(V[j][2]))) % 360 - 180 for j in f]
        if max(a) - min(a) > 180: a = [x + 360 if x < 0 else x for x in a]
        out += [(x / 360 * 3 * way[i], V[j][2] / 0.16) for x, j in zip(a, f)]
    return out


def Legs(m):
    flip = np.array((-1, 1, 1)); low, high = (-0.24, -0.14, -0.62), (0.24, 0.15, 0.09)
    def pair_of(name, shape, end, hem):
        m.part = name; e = on_leg(end); m.skinned(shape, low, high, 0.0125, 'Cloth', alpha=MAIN, uv=leg_uv, cuts=[((0, 0, 0.045), (0, 0, 1)), (e, DOWN, lambda c: c.x > 0), (e * flip, DOWN * flip, lambda c: c.x < 0)])
        pair_in(m, name, lambda t: band(t, lambda P: shape(P), HIP, DOWN, SIDE, end, hem, alpha=MAIN, tiles=3, n=44))
    pair_of('LegsLong', trousers, 0.503, [(-0.003, -0.0235), (0.0022, -0.023), (0.0028, -0.014), (0.0024, 0.0), (0.0004, 0.005), (-0.006, 0.004), (0.84, -0.006, 0.84), (0.25, -0.022, 0.25)])
    pair_of('LegsWide', flares, 0.512, [(-0.003, -0.0235), (0.0022, -0.023), (0.0028, -0.014), (0.0024, 0.0), (0.0004, 0.005), (-0.006, 0.004), (0.86, -0.006, 0.86), (0.30, -0.022, 0.30)])
    pair_of('LegsShort', shorts, 0.222, [(-0.003, -0.0235), (0.0022, -0.023), (0.0028, -0.014), (0.0024, 0.0), (0.0004, 0.005), (-0.006, 0.004), (0.80, -0.006, 0.80), (0.30, -0.022, 0.30)])
    m.part = 'LegsLong'  # the stripe of track pants; on jeans it's their own colour
    for s in (-1, 1): strip(m, trousers, [np.array((s, 1, 1)) * (HIP + DOWN * d) for d in (0.02, 0.10, 0.18, 0.26, 0.34, 0.42, 0.490)], (-s, 0, 0), 0.017, 0.0012, 'Cloth', W, TRIM, steps=5)
    m.part = 'LegsWide'  # big pockets, and a loop to hang a hammer from
    for s in (-1, 1):
        strip(m, flares, [(s * 0.055, 0.2, 0.020), (s * 0.055, 0.2, -0.020), (s * 0.055, 0.2, -0.058)], (0, 1, 0), [0.066, 0.064, 0.056], 0.0024, 'Cloth', '#e6e6e6', MAIN, steps=5)
        strip(m, flares, [np.array((s, 1, 1)) * (HIP + DOWN * d) for d in (0.20, 0.25, 0.30)], (-s, 0, 0), 0.016, 0.0040, 'Cloth', '#d6d6d6', TRIM, steps=5)
    m.part = 'LegsShort'
    for s in (-1, 1):  # cargo pockets
        c = HIP + DOWN * 0.135; box = [(0, y, z) for y, z in soft_corners([(-0.033, -0.036), (0.033, -0.036), (0.033, 0.034), (-0.033, 0.034)], 0.010)]; lid = [(0, y, z) for y, z in soft_corners([(-0.036, 0.012), (0.036, 0.012), (0.036, 0.040), (-0.036, 0.040)], 0.007)]
        for shape_, high_, a in ((box, 0.0070, MAIN), (lid, 0.0105, TRIM)): patch(m, shorts, [np.array((s * c[0], 0.004 + p[1], c[2] + p[2])) for p in shape_], (-s, 0, 0), 'Cloth', W, a, high=high_, rim=0.14)
    pair(m, 'LegSkin', lambda t: t.skinned(leg, (0.0, -0.09, -0.60), (0.24, 0.10, -0.02), 0.0110, 'Skin', alpha=MAIN, cuts=[(on_leg(0.15), -DOWN), (on_leg(0.50), DOWN)]))
    def sock(t):
        shape = lambda P: leg(P) - 0.0034; top = 0.392
        t.skinned(shape, (0.0, -0.09, -0.62), (0.24, 0.10, -0.30), 0.0100, 'Cloth', '#f2eee4', alpha=0.0, uv=round_uv(HIP, DOWN, SIDE, 2), cuts=[(on_leg(top), -DOWN), (on_leg(0.535), DOWN)])
        band(t, shape, HIP, DOWN, SIDE, top, [(-0.0032, -0.002), (0.0004, -0.004), (0.0020, -0.001), (0.0018, 0.012), (-0.001, 0.015)], col='#f2eee4', alpha=0.0, tiles=2, n=32)
        for d, c in ((0.024, '#c23a30'), (0.041, '#2c4a7c')): band(t, shape, HIP, DOWN, SIDE, top + d, [(-0.001, -0.0055), (0.0010, -0.0048), (0.0010, 0.0048), (-0.001, 0.0055)], col=c, alpha=0.0, tiles=2, n=32)
    pair(m, 'Sock', sock)


def pair_in(m, name, make):
    """As pair, but both in one part."""
    t = Skin(name); t.part = name; make(t); m.merge(t, Matrix.Identity(4)); m.merge(t, scale(-1, 1, 1))


ANKLE = B['ankle']
def outline(P): return chain(P * (1, 1, 0), [(0, 0.031, 0), (0.001, -0.012, 0), (-0.004, -0.080, 0)], [0.0375, 0.0365, 0.0450], k=0.02)
def sole(P): return cut(outline(P), np.abs(P[:, 2] + ANKLE - 0.0150) - 0.0140, k=0.010)
def upper(P):
    d = join(egg(P, (0, 0.027, -0.022), (0.0355, 0.0395, 0.044)), egg(P, (-0.004, -0.070, -0.040), (0.0405, 0.0520, 0.0300)), chain(P, [(0, 0.004, -0.004), (-0.002, -0.042, -0.026)], [0.0330, 0.0330]), cone(P, (0, 0.014, -0.01), (0, 0.013, 0.036), 0.0345, 0.0345), k=0.030)
    return cut(d, -(P[:, 2] + ANKLE - 0.020), k=0.004)


def Shoes(m):
    def shoe(t):
        t.skinned(sole, (-0.06, -0.14, -0.08), (0.06, 0.08, -0.03), 0.0052, 'Rubber', '#f2eee4', alpha=0.0, faces=700)
        t.skinned(upper, (-0.06, -0.14, -0.07), (0.06, 0.08, 0.08), 0.0060, 'Cloth', alpha=MAIN, faces=1500, cuts=[((0, 0, 0.040), (0, 0, 1))])
        t.skinned(lambda P: cut(upper(P) - 0.0018, (P @ np.array((0, 0.80, 0.60)) + 0.100), k=0.004), (-0.06, -0.14, -0.07), (0.06, -0.03, 0.0), 0.0050, 'Rubber', '#f2eee4', alpha=0.0, faces=500)
        band(t, upper, (0, 0.014, 0), (0, 0, 1), (1, 0, 0), 0.038, [(-0.002, -0.014), (0.0030, -0.010), (0.0048, -0.002), (0.0040, 0.006), (0.0, 0.0095), (-0.005, 0.006), (0.72, -0.006, 0.72), (0.05, -0.012, 0.05)], alpha=TRIM, tiles=2, n=32)
        for k in range(4):
            y = -0.026 - k * 0.0135; w = 0.0215 - k * 0.0012; t.tube(lay(upper, [(x_ * w, y + (0.003 if k % 2 else -0.003) * x_, 0) for x_ in (-1, -0.5, 0, 0.5, 1)], (0, 0.35, -0.94), 0.0016), [0.0022, 0.0030, 0.0031, 0.0030, 0.0022], 'Cloth', '#ffffff', seg=8, smooth_path=3, alpha=0.0)
        for s in (-1, 1): strip(t, upper, [(s * 0.05, 0.040, -0.030), (s * 0.05, 0.012, -0.024), (s * 0.05, -0.014, -0.018), (s * 0.05, -0.036, -0.028)], (-s, 0, 0), [0.004, 0.011, 0.009, 0.004], 0.0016, 'Cloth', W, TRIM, steps=4, start=0.05)
        strip(t, upper, [(0, 0.09, 0.028), (0, 0.09, 0.008), (0, 0.09, -0.016), (0, 0.09, -0.036)], (0, -1, 0), 0.018, 0.0020, 'Cloth', W, TRIM, steps=3, start=0.05)
    both(m, 'Foot', shoe)
    def lights(t):
        for s, n_ in ((-1, 3), (1, 2)):
            for k in range(n_):
                y = 0.034 - k * 0.034; p = meet(sole, [(s * 0.09, y, -ANKLE + 0.015)], (-s, 0, 0))[0]; t.box(tuple(p), (0.005, 0.018, 0.009), 'Glow', W, bevel=0.002, seg=2, alpha=MAIN)
        t.box((0, 0.0685, -ANKLE + 0.015), (0.030, 0.005, 0.009), 'Glow', W, bevel=0.002, seg=2, alpha=MAIN)
    both(m, 'FootLights', lights)
    m.stiff |= {n + s for n in ('Foot', 'FootLights') for s in 'LR'}


def Kid():
    m = Skin('Kid')
    Head(m); Hair(m); Tops(m); Arms(m); Legs(m); Shoes(m)
    m.stiff |= {part for part, _ in m.bins if part.startswith('Hair')}
    return m


def Pad():
    """The controller: buttons up, its cable leaves towards -y."""
    m = Model('Pad'); m.part = 'Pad'
    def half(s): return [(s * 0.052 + 0.036 * math.cos(a), 0.036 * math.sin(a)) for a in np.linspace(math.radians(-90 if s > 0 else 90), math.radians(90 if s > 0 else 270), 13)]
    out = half(1) + [(0.02, 0.029), (-0.02, 0.029)] + half(-1) + [(-0.02, -0.031), (0.02, -0.031)]
    m.slab(out, 0.017, 'Plastic', W, m=move(0, 0, -0.0085), bevel=0.0055, alpha=MAIN); m.slab([(x * 0.985, y * 0.97) for x, y in out], 0.0004, 'Plastic', W, m=move(0, 0, 0.0083), alpha=MAIN)
    for s in (-1, 1): m.box((s * 0.052, -0.032, 0.0035), (0.044, 0.010, 0.010), 'Plastic', W, bevel=0.0035, alpha=TRIM)
    # Its left is at +x here.
    m.cyl((0.052, 0, 0.0086), 0.021, 0.0012, 'Plastic', '#55534f', seg=24, alpha=0.0)
    for a, b in ((0.030, 0.0095), (0.0095, 0.030)): m.box((0.052, 0, 0.0108), (a, b, 0.0055), 'Plastic', '#1d1d20', bevel=0.0015, seg=1, alpha=0.0)
    for x, y, c in ((-0.0675, 0, '#d8352a'), (-0.052, 0.0145, '#f0b429'), (-0.052, -0.0145, '#3a7fe0'), (-0.0365, 0, '#3fae4a')): m.lathe([(0.0068, 0), (0.0068, 0.003), (0.0055, 0.0046), (0, 0.005)], 'Gloss', c, c=(x, y, 0.0085), seg=16, alpha=0.0)
    for x in (-0.010, 0.010): m.box((x, 0.004, 0.0092), (0.013, 0.0055, 0.004), 'Rubber', W, rot=(0, 0, -34), bevel=0.0018, seg=1, alpha=TRIM)
    m.box((0, -0.036, 0), (0.014, 0.014, 0.009), 'Rubber', INK, bevel=0.003, seg=1, alpha=0.0)
    m.part = 'Plug'; m.box((0, 0, 0), (0.036, 0.030, 0.015), 'Plastic', '#8b8882', bevel=0.004, seg=2, alpha=0.0); m.box((0, 0.018, 0), (0.030, 0.012, 0.010), 'Steel', STEEL, bevel=0.002, seg=1, alpha=0.0); m.cyl((0, -0.022, 0), 0.0055, 0.02, 'Rubber', INK, r2=0.0035, rot=(90, 0, 0), seg=10, alpha=0.0)
    m.part = 'PadLights'
    for s in (-1, 1): m.ring((s * 0.052, 0, 0.0), 0.0375, 0.0016, 'Glow', W, rot=(0, 0, -90 if s > 0 else 90), arc=180, seg=28, sides=5, alpha=MAIN)
    return m
