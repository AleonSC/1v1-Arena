"""The guests: one mesh for every limb, each with its joint at the origin, hanging straight down and looking along -y.

Stance.cs says where the joints go. What a mesh's vertices take their colour from is in their alpha:
0 their own colour, 1 the garment's main colour, 0.5 its second one. DenKid.cs picks the parts an outfit needs.
Their right hand is at -x. Side parts end in L or R; the right one is modelled, the left one is its mirror image.
"""
from base import *
from props import rounded
import random

B = PLAN['body']
MAIN, TRIM = 1.0, 0.5
W = '#ffffff'


def both(model, name, make):
    """A part for the right side, and mirrored for the left."""
    for side, m in (('R', Matrix.Identity(4)), ('L', scale(-1, 1, 1))):
        t = Model(name); t.part = name + side; make(t); model.merge(t, m)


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


def Head(m):
    m.part = 'Head'
    m.blob([(MID, (0.158, 0.148, 0.160)), ((0, -0.016, 0.112), (0.134, 0.122, 0.094)), ((0, -0.150, 0.146), (0.021, 0.021, 0.017)), ((0, 0.006, -0.03), (0, 0.004, 0.08), 0.052, 0.054)]
           + [((s * 0.158, 0.012, 0.158), (0.020, 0.036, 0.042), (0, s * -10, s * 14)) for s in (-1, 1)], 'Skin', W, voxel=0.0105, smooth=5, faces=2600, alpha=MAIN)
    for s in (-1, 1):  # cheeks
        m.ball((s * 0.092, -0.1130, 0.120), (0.027, 0.0055, 0.017), 'Skin', W, seg=16, rot=(-10, 0, s * 38), alpha=TRIM)
    m.part = 'Eyes'  # round a point of their own, so that they can blink
    for s in (-1, 1):
        m.ball((s * 0.056, -0.1435, 0), (0.0205, 0.009, 0.031), 'Gloss', '#1b1416', seg=18, rot=(0, 0, s * 20), alpha=0.0)
        m.ball((s * 0.056 - 0.006, -0.1525, 0.011), (0.0062, 0.003, 0.0085), 'Glow', '#ffffff', seg=10, alpha=0.0); m.ball((s * 0.056 + 0.007, -0.1510, -0.013), (0.0035, 0.002, 0.0045), 'Glow', '#d8d8e8', seg=8, alpha=0.0)
    m.part = 'Brows'
    for s in (-1, 1): m.tube([(s * 0.034, -0.1490, 0.2245), (s * 0.058, -0.1435, 0.2335), (s * 0.082, -0.1300, 0.2275)], [0.0055, 0.0068, 0.004], 'Hair', W, seg=8, smooth_path=4, alpha=MAIN)
    m.part = 'Smile'
    m.tube([(x, -0.1335 + 2.2 * x * x, 0.0905 + 5.5 * x * x) for x in np.linspace(-0.045, 0.045, 9)], [0.002, 0.0042, 0.005, 0.0052, 0.0054, 0.0052, 0.005, 0.0042, 0.002], 'Paint', '#7a2c28', seg=8, alpha=0.0)
    m.part = 'Grin'
    lip = [(x, 0.100) for x in np.linspace(-0.047, 0.047, 7)] + [(0.047 * math.cos(a), 0.100 - 0.040 * math.sin(a)) for a in np.linspace(0, math.pi, 13)[1:-1]]
    bend = lambda x: -0.1285 + 2.2 * x * x
    def curved(pts, out, col, mat='Paint'):
        bm = bmesh.new(); f = bm.faces.new([bm.verts.new((x, bend(x) - out, z)) for x, z in pts]); bm.normal_update()
        if f.normal.y > 0: f.normal_flip()
        bmesh.ops.triangulate(bm, faces=bm.faces); m.add(bm, mat, col, smooth=1, alpha=0.0)
    curved(lip, 0.0035, '#5a1618')
    curved([(x, 0.0995) for x in np.linspace(-0.041, 0.041, 7)] + [(x, 0.0885) for x in np.linspace(0.038, -0.038, 7)], 0.0050, '#fbf6ea')
    curved([(0.024 * math.cos(a), 0.066 + 0.013 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 13)[:-1]], 0.0048, '#d8605c')
    m.part = 'Oh'
    m.ball((0, -0.1300, 0.088), (0.015, 0.006, 0.019), 'Paint', '#5a1618', seg=14, alpha=0.0)
    # For the face-off: gritted teeth, and brows that come down with the lids under them.
    m.part = 'Grit'
    frown = lambda x, z: (x, z - 4.5 * x * x)
    def teeth(wide, low, high): return [frown(x, high) for x in np.linspace(-wide, wide, 9)] + [frown(x, low) for x in np.linspace(wide, -wide, 9)]
    curved(teeth(0.047, 0.0765, 0.1070), 0.0035, '#5a1618'); curved(teeth(0.0425, 0.0810, 0.1025), 0.0050, '#fbf6ea'); curved(teeth(0.0425, 0.0909, 0.0924), 0.0056, '#5a1618')
    for x in np.linspace(-0.031, 0.031, 6): curved([frown(x - 0.0008, 0.1025), frown(x + 0.0008, 0.1025), frown(x + 0.0008, 0.0810), frown(x - 0.0008, 0.0810)], 0.0056, '#5a1618')
    m.part = 'Scowl'
    face = lambda x, z: 0.004 - 0.148 * math.sqrt(1 - (x / 0.158) ** 2 - ((z - 0.188) / 0.160) ** 2) - 0.0135
    for s in (-1, 1):
        m.tube([(s * x, face(x, z), z) for x, z in ((0.024, 0.2050), (0.056, 0.2235), (0.092, 0.2400))], [0.0070, 0.0092, 0.0045], 'Hair', W, seg=8, smooth_path=4, alpha=MAIN)
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=1.0)
        bmesh.ops.transform(bm, matrix=Matrix.Translation((s * 0.056, -0.1435, EYES)) @ turn(z=s * 20) @ scale(0.0245, 0.0125, 0.0345), verts=bm.verts)
        cut = bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(s * 0.056, -0.1435, EYES + 0.0130), plane_no=(-s * 0.46, 0, 1), clear_inner=True)
        bmesh.ops.holes_fill(bm, edges=[e for e in cut['geom_cut'] if isinstance(e, bmesh.types.BMEdge)]); m.add(bm, 'Skin', W, smooth=50, alpha=TRIM)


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

def torso(top, low=-0.085, wide=1.0):
    """Rings of a shirt, from its hem to its collar. The waist is at 0."""
    rows = [(0.128, 0.100, low + 0.012), (0.137, 0.108, low), (0.141, 0.112, low + 0.004), (0.135, 0.107, 0.0), (0.134, 0.104, 0.06), (0.140, 0.104, 0.13), (0.146, 0.102, 0.19), (0.146, 0.094, 0.236), (0.130, 0.082, 0.268), (0.098, 0.070, 0.290), (0.066, 0.062, top)]
    return [oval(a * wide, b * wide, z, power=2.5 if z < 0.24 else 2.2) for a, b, z in rows]


def front(rings_model, name, x, z, w, h, part, out=0.0035, n=12):
    """A print on whatever is in front there: a sheet that follows the shirt."""
    from mathutils.bvhtree import BVHTree
    V, F = [], []
    for b in rings_model.bins.values(): k = len(V); V += [Vector(v) for v in b['v']]; F += [[i + k for i in f] for f in b['f']]
    tree = BVHTree.FromPolygons(V, F); bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); g = []
    for j in range(n + 1):
        for i in range(n + 1):
            u, v = i / n, j / n; p = tree.ray_cast(Vector((x + (u - 0.5) * w, -1, z + (v - 0.5) * h)), Vector((0, 1, 0)))[0]
            g.append((bm.verts.new((x + (u - 0.5) * w, p.y - out, z + (v - 0.5) * h)), (u, v)))
    for j in range(n):
        for i in range(n):
            q = [g[j * (n + 1) + i], g[j * (n + 1) + i + 1], g[(j + 1) * (n + 1) + i + 1], g[(j + 1) * (n + 1) + i]]; f = bm.faces.new([v for v, _ in q])
            for l, (_, uv) in zip(f.loops, q): l[lay].uv = uv
    rings_model.add(bm, 'Print', W, smooth=80, uv='own', part=part, alpha=0.0)


def Chest(m):
    t = Model('t'); t.part = 'ChestTee'
    skin(t, torso(0.296), 'Cloth', MAIN); t.ring((0, 0.0, 0.297), 0.0625, 0.0085, 'Cloth', W, seg=28, sides=8, alpha=TRIM); front(t, 'p', 0, 0.115, 0.17, 0.17, 'PrintTee'); m.merge(t, Matrix.Identity(4))
    t = Model('t'); t.part = 'ChestHoodie'
    skin(t, torso(0.300, -0.10, 1.07), 'Cloth', MAIN); skin(t, [oval(0.139, 0.110, -0.128), oval(0.143, 0.114, -0.122), oval(0.143, 0.114, -0.096), oval(0.139, 0.110, -0.088)], 'Cloth', MAIN)
    t.blob([((0, 0.075, 0.315), (0.108, 0.060, 0.050)), ((0.07, 0.035, 0.302), (0.050, 0.060, 0.038)), ((-0.07, 0.035, 0.302), (0.050, 0.060, 0.038)), ((0, 0.105, 0.265), (0.075, 0.035, 0.07)), ((0, -0.045, 0.286), (0.066, 0.030, 0.020))], 'Cloth', W, voxel=0.012, smooth=5, faces=900, alpha=MAIN)
    front(t, 'p', 0, 0.120, 0.165, 0.165, 'PrintHoodie')
    t.slab([(-0.092, -0.088), (0.092, -0.088), (0.092, -0.050), (0.060, 0.012), (-0.060, 0.012), (-0.092, -0.050)], 0.012, 'Cloth', W, m=Matrix(((1, 0, 0, 0), (0, 0, -1, -0.1105), (0, 1, 0, 0), (0, 0, 0, 1))), bevel=0.005, alpha=MAIN)
    for s in (-1, 1): t.tube([(s * 0.030, -0.082, 0.285), (s * 0.034, -0.112, 0.25), (s * 0.032 , -0.118, 0.185 - 0.012 * s)], 0.0045, 'Cloth', W, seg=6, smooth_path=4, alpha=TRIM)
    m.merge(t, Matrix.Identity(4))
    t = Model('t'); t.part = 'ChestJacket'
    skin(t, torso(0.292, -0.085, 1.08), 'Cloth', MAIN); skin(t, [oval(0.140, 0.110, -0.112), oval(0.145, 0.115, -0.106), oval(0.145, 0.115, -0.080), oval(0.140, 0.110, -0.072)], 'Cloth', TRIM)
    skin(t, [oval(0.074, 0.068, 0.272, dy=0.004), oval(0.080, 0.074, 0.300, dy=0.006), oval(0.080, 0.074, 0.330, dy=0.010), oval(0.070, 0.064, 0.334, dy=0.010), oval(0.066, 0.060, 0.30, dy=0.006)], 'Cloth', TRIM, caps=(False, False))
    front(t, 'p', -0.072, 0.165, 0.062, 0.062, 'PrintJacket', n=6)
    # The zip, and the shirt that shows at the neck.
    for k in range(17):
        z = -0.10 + k * 0.0225; y = -np.interp(z, [-0.10, 0.0, 0.13, 0.19, 0.24, 0.30], [0.1255, 0.1165, 0.1125, 0.1105, 0.100, 0.076]); t.box((0, y, z), (0.010, 0.006, 0.016), 'Steel', '#c9ced2', bevel=0.002, seg=1, alpha=0.0)
    for s in (-1, 1): t.box((s * 0.085, -0.110, -0.015), (0.055, 0.007, 0.007), 'Cloth', W, rot=(0, s * -34, s * 14), bevel=0.003, seg=1, alpha=TRIM)
    m.merge(t, Matrix.Identity(4))


def Arms(m):
    A, F = B['arm'], B['fore']
    def tee(t):
        skin(t, [oval(0.048, 0.046, -0.112, 18), oval(0.055, 0.053, -0.118, 18), oval(0.057, 0.055, -0.110, 18), oval(0.056, 0.055, -0.05, 18), oval(0.055, 0.056, 0.0, 18), oval(0.048, 0.050, 0.030, 18), oval(0.028, 0.032, 0.046, 18)], 'Cloth', MAIN)
        skin(t, [oval(0.0572, 0.0552, -0.117, 18), oval(0.0585, 0.0565, -0.112, 18), oval(0.0585, 0.0565, -0.100, 18), oval(0.057, 0.055, -0.096, 18)], 'Cloth', TRIM, caps=(False, False))
    both(m, 'ArmTee', tee)
    both(m, 'ArmSkin', lambda t: t.blob([((0, 0, -0.06), (0, 0, -A), 0.037, 0.033)], 'Skin', W, voxel=0.009, smooth=2, faces=320, alpha=MAIN))
    both(m, 'ArmLong', lambda t: skin(t, [oval(0.020, 0.020, -A - 0.040, 18), oval(0.040, 0.040, -A - 0.022, 18), oval(0.046, 0.046, -A, 18), oval(0.049, 0.048, -A + 0.03, 18), oval(0.055, 0.054, -0.06, 18), oval(0.057, 0.058, -0.005, 18), oval(0.050, 0.052, 0.030, 18), oval(0.030, 0.034, 0.047, 18)], 'Cloth', MAIN, smooth=80))
    both(m, 'ForeSkin', lambda t: t.blob([((0, 0, 0), (0, 0, -F), 0.033, 0.026)], 'Skin', W, voxel=0.009, smooth=2, faces=320, alpha=MAIN))
    def cuff(t):
        skin(t, [oval(0.036, 0.036, -F + 0.028, 18), oval(0.043, 0.043, -F + 0.034, 18), oval(0.045, 0.045, -F * 0.5, 18), oval(0.045, 0.045, 0.0, 18), oval(0.037, 0.037, 0.026, 18), oval(0.018, 0.018, 0.040, 18)], 'Cloth', MAIN, smooth=80)
        skin(t, [oval(0.030, 0.030, -F + 0.004, 18), oval(0.036, 0.036, -F, 18), oval(0.0375, 0.0375, -F + 0.006, 18), oval(0.0375, 0.0375, -F + 0.032, 18), oval(0.034, 0.034, -F + 0.036, 18)], 'Cloth', TRIM)
    both(m, 'ForeLong', cuff)
    # Fingers down, a little bent; the palm looks to the body (+x for the right hand), the thumb is in front.
    both(m, 'Hand', lambda t: t.blob([((0, 0, 0.006), (0.001, 0, -0.020), 0.024, 0.028), ((0.002, 0.0, -0.036), (0.019, 0.032, 0.026))]
         + [((0.002, y, -0.045), (0.006, y * 1.08, -0.073), 0.0125, 0.0115) for y in (-0.022, -0.007, 0.008, 0.022)] + [((0.006, y * 1.08, -0.073), (0.018, y, -0.088), 0.0115, 0.0105) for y in (-0.022, -0.007, 0.008, 0.022)]
         + [((0.004, -0.022, -0.022), (0.012, -0.040, -0.046), 0.013, 0.0118)], 'Skin', W, voxel=0.0058, smooth=2, faces=900, alpha=MAIN))


def Legs(m):
    T, S = B['thigh'], B['shin']
    m.part = 'Hips'
    skin(m, [oval(0.070, 0.070, -0.080), oval(0.112, 0.094, -0.066), oval(0.130, 0.101, -0.030), oval(0.130, 0.100, 0.02), oval(0.124, 0.096, 0.070), oval(0.110, 0.086, 0.085)], 'Cloth', MAIN, smooth=70)
    m.part = 'Belt'; skin(m, [oval(0.120, 0.093, 0.028), oval(0.1285, 0.100, 0.030), oval(0.128, 0.100, 0.056), oval(0.120, 0.093, 0.058)], 'Leather', 0.0, col='#4a2f1c', caps=(False, False)); m.box((0, -0.101, 0.043), (0.036, 0.008, 0.030), 'Steel', BRASS, bevel=0.003, seg=1, alpha=0.0)
    both(m, 'ThighLong', lambda t: skin(t, [oval(0.022, 0.022, -T - 0.050, 20), oval(0.045, 0.045, -T - 0.030, 20), oval(0.054, 0.055, -T, 20), oval(0.057, 0.058, -T + 0.06, 20), oval(0.066, 0.068, -0.08, 20), oval(0.070, 0.074, -0.01, 20), oval(0.058, 0.062, 0.035, 20), oval(0.03, 0.034, 0.052, 20)], 'Cloth', MAIN, smooth=80))
    def shorts(t):
        skin(t, [oval(0.060, 0.060, -T + 0.012, 20), oval(0.070, 0.071, -T + 0.004, 20), oval(0.072, 0.073, -T + 0.012, 20), oval(0.071, 0.073, -0.10, 20), oval(0.072, 0.076, -0.01, 20), oval(0.058, 0.062, 0.035, 20), oval(0.03, 0.034, 0.052, 20)], 'Cloth', MAIN, smooth=80)
        t.box((-0.068, 0.004, -0.13), (0.016, 0.062, 0.066), 'Cloth', W, bevel=0.005, alpha=MAIN); t.box((-0.0735, 0.004, -0.108), (0.010, 0.066, 0.022), 'Cloth', W, bevel=0.003, seg=1, alpha=TRIM)
    both(m, 'ThighShort', shorts)
    both(m, 'ThighSkin', lambda t: t.blob([((0, 0, -0.16), (0, 0, -T), 0.044, 0.041)], 'Skin', W, voxel=0.011, smooth=2, faces=260, alpha=MAIN))
    def jeans(t):
        skin(t, [oval(0.054, 0.056, -S + 0.030, 20), oval(0.064, 0.068, -S + 0.018, 20), oval(0.066, 0.070, -S + 0.026, 20), oval(0.060, 0.062, -S * 0.6, 20), oval(0.054, 0.055, -0.03, 20), oval(0.052, 0.052, 0.0, 20), oval(0.040, 0.040, 0.030, 20), oval(0.018, 0.018, 0.045, 20)], 'Cloth', MAIN, smooth=80)
        t.box((-0.0615, 0.0, -0.11), (0.006, 0.016, 0.17), 'Cloth', W, bevel=0.002, seg=1, alpha=TRIM, rot=(0, 3.4, 0))  # the stripe of track pants; on jeans it's their own colour
    both(m, 'ShinLong', jeans)
    def bare(t):
        t.blob([((0, 0, 0), (0, 0.006, -0.10), 0.041, 0.041), ((0, 0.006, -0.10), (0, 0, -S), 0.041, 0.030)], 'Skin', W, voxel=0.010, smooth=2, faces=360, alpha=MAIN)
    both(m, 'ShinSkin', bare)
    def sock(t):
        skin(t, [oval(0.036, 0.037, -S - 0.01, 20), oval(0.040, 0.041, -S + 0.07, 20), oval(0.0455, 0.048, -S + 0.13, 20), oval(0.047, 0.0495, -S + 0.148, 20), oval(0.040, 0.043, -S + 0.152, 20)], 'Cloth', 0.0, col='#f2eee4', smooth=80)
        for z, c in ((0.128, '#c23a30'), (0.110, '#2c4a7c')): skin(t, [oval(0.0452, 0.0478, -S + z - 0.006, 20), oval(0.0468, 0.0494, -S + z - 0.004, 20), oval(0.0470, 0.0496, -S + z + 0.004, 20), oval(0.0455, 0.048, -S + z + 0.006, 20)], 'Cloth', 0.0, col=c, caps=(False, False))
    both(m, 'Sock', sock)


def Shoes(m):
    A = B['ankle']
    def shoe(t):
        sole = [(x * (1.0 if y < 0 else 0.92) - 0.004 * (y < 0), y - 0.030) for x, y in rounded(0.088, 0.196, 0.040, 6)]
        t.slab(sole, 0.026, 'Rubber', '#f2eee4', m=move(0, 0, -A + 0.001), bevel=0.006, alpha=0.0)
        t.blob([((0, 0.026, -0.020), (0.039, 0.050, 0.044)), ((-0.003, -0.062, -0.034), (0.0405, 0.066, 0.030)), ((0, 0.010, 0.010), (0, 0.012, 0.034), 0.040, 0.041)], 'Cloth', W, voxel=0.0085, smooth=4, faces=900, alpha=MAIN)
        t.ring((0, 0.012, 0.050), 0.036, 0.0095, 'Cloth', W, seg=18, sides=6, alpha=TRIM)
        t.blob([((-0.003, -0.108, -0.042), (0.0385, 0.026, 0.022))], 'Rubber', '#f2eee4', voxel=0.008, smooth=3, faces=260, alpha=0.0)
        for k in range(4): t.box((-0.002, -0.026 - k * 0.0155, 0.0085 - k * 0.0068), (0.050 - k * 0.003, 0.0055, 0.005), 'Cloth', '#ffffff', rot=(23, 0, (6 if k % 2 else -6)), bevel=0.002, seg=1, alpha=0.0)
        for s in (-1, 1): t.tube([(s * 0.039, 0.030, -0.034), (s * 0.0445, 0.000, -0.020), (s * 0.0420, -0.032, -0.036)], [0.004, 0.0065, 0.003], 'Cloth', W, seg=6, smooth_path=5, alpha=TRIM)
        t.box((0, 0.076, -0.010), (0.022, 0.008, 0.040), 'Cloth', W, bevel=0.003, seg=1, alpha=TRIM)
    both(m, 'Foot', shoe)
    def lights(t):
        for k in range(5): t.box((-0.0455 if k < 3 else 0.0405, 0.034 - (k % 3) * 0.034, -A + 0.014), (0.007, 0.018, 0.010), 'Glow', W, bevel=0.002, seg=1, alpha=MAIN)
        t.box((0, 0.0685, -A + 0.014), (0.036, 0.007, 0.010), 'Glow', W, bevel=0.002, seg=1, alpha=MAIN)
    both(m, 'FootLights', lights)


def Kid():
    m = Model('Kid')
    Head(m); Hair(m); Chest(m); Arms(m); Legs(m); Shoes(m)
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
