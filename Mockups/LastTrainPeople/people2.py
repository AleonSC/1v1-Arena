"""Three ways to improve the two gunslingers of Last Train, on the game's own skeleton (Art/LastTrain/gunman.py), so that every move fits as it is.

    figure(look, who) -> (Model, skeleton), hat(look, who) -> Model.   look: 'tailored', 'outlaws' or 'heroes'; who: 0 red, 1 blue

The game only takes a flat ink from each material (TrainInk.cs): a dark Leather or Cloth is purple there, a light one tan or cream.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); TRAIN = os.path.join(HERE, '..', '..', 'Art', 'LastTrain')
os.environ.setdefault('TRAIN_WORK', os.path.join(HERE, 'work'))
sys.path.insert(0, TRAIN)
from base import *
import gunman, people
from gunman import z, hand_frame, GRIP, SINK
from people import limb

L, D = '#ffffff', '#181818'  # a material's light ink and its dark one
H = z(1.70)                  # the middle of the skull


# ---------------------------------------------------------------- tools

def clip(verts, faces, f):
    """The part of a mesh where f >= 0, with a clean edge."""
    val = [f(v) for v in verts]; new, out, faces2 = {}, [], []
    def corner(i):
        if i not in new: new[i] = len(out); out.append(Vector(verts[i]))
        return new[i]
    def cut(i, j):
        k = (min(i, j), max(i, j))
        if k not in new: t = val[i] / (val[i] - val[j]); new[k] = len(out); out.append(Vector(verts[i]).lerp(Vector(verts[j]), t))
        return new[k]
    for q in faces:
        p = []
        for a, b in zip(q, list(q[1:]) + [q[0]]):
            if val[a] >= 0: p.append(corner(a))
            if (val[a] >= 0) != (val[b] >= 0): p.append(cut(a, b))
        p = [a for a, b in zip(p, p[1:] + p[:1]) if a != b]
        if len(p) > 2: faces2.append(p)
    return out, faces2


def shell(m, shapes, keep, mat, col=L, thick=0.007, voxel=0.0125, smooth=4, faces=None, bend=None, trim=None):
    """A piece of cloth or leather: the skin over some shapes, cut out where keep(v) >= 0, with an edge that has a thickness."""
    me = kit.melt(shapes, voxel, smooth, faces)
    vs, fs = clip([v.co.copy() for v in me.vertices], [list(p.vertices) for p in me.polygons], keep)
    bpy.data.meshes.remove(me)
    if not fs: return
    if bend: vs = [bend(v) for v in vs]
    bm = bmesh.new(); bv = [bm.verts.new(v) for v in vs]
    for q in fs:
        try: bm.faces.new([bv[i] for i in q])
        except ValueError: pass
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0012); bmesh.ops.dissolve_degenerate(bm, dist=1e-5, edges=bm.edges)
    bm.normal_update()
    rim = [e for e in bm.edges if len(e.link_faces) == 1]; inner = {}
    for e in rim:
        for v in e.verts:
            if v not in inner: inner[v] = (v.co - v.normal * thick)
    inner = {v: bm.verts.new(p) for v, p in inner.items()}
    for e in rim:
        a, b = e.verts
        try: bm.faces.new((b, a, inner[a], inner[b]))
        except ValueError: pass
    if trim:  # a line along the edge
        way = {}
        for e in rim:
            a, b = e.verts; way.setdefault(a, []).append(b); way.setdefault(b, []).append(a)
        left = set(way); w, tm, tc, longest = trim
        while left:
            a = next((v for v in left if len(way[v]) == 1), None) or next(iter(left)); loop = [a]; left.discard(a)
            while True:
                n = next((v for v in way[loop[-1]] if v in left), None)
                if n is None: break
                loop.append(n); left.discard(n)
            if len(loop) < 12: continue
            closed = loop[0] in way[loop[-1]]; p = np.array([(v.co + v.normal * 0.0012)[:] for v in loop])
            for _ in range(3): q = (np.roll(p, 1, 0) + p * 2 + np.roll(p, -1, 0)) / 4; p = q if closed else np.vstack([p[:1], q[1:-1], p[-1:]])
            pts = [Vector(v) for v in p[::2]] + ([Vector(p[0])] if closed else [])
            m.tube(pts, w, tm, tc, seg=5)
    m.add(bm, mat, col, smooth=55)


def tree(m, *keys):
    vs, fs = [], []
    for k, b in m.bins.items():
        if keys and k[1] not in keys: continue
        n = len(vs); vs += b['v']; fs += [[i + n for i in f] for f in b['f']]
    return BVHTree.FromPolygons([Vector(v) for v in vs], fs)


def stroke(m, on, pts, wide=0.0035, mat='Hair', col=D, out=0.0008, taper=True, n=5, way=None):
    """A line drawn on a surface: a crease, a seam. way: from which side it is put on; else the nearest spot will do."""
    pts = [Vector(p) for p in pts]; path, _ = kit.spline(pts, [1] * len(pts), n) if len(pts) > 2 else ([pts[0].lerp(pts[1], i / 6) for i in range(7)], 0)
    q = []
    for p in path:
        hit = on.ray_cast(p - Vector(way) * 0.5, Vector(way)) if way else on.find_nearest(p)
        if hit[0] is not None: q.append(hit[0] + hit[1] * out)
    if len(q) < 3: return
    k = len(q) - 1
    m.tube(q, [wide * (0.25 + 0.75 * math.sin(math.pi * (0.12 + 0.76 * i / k))) if taper else wide for i in range(k + 1)], mat, col, seg=5)


def ramp(x, xs, ys): return float(np.interp(x, xs, ys))


# ---------------------------------------------------------------- how each of them is built

BASE = dict(cw=0.176, cd=0.124, belly=0.0, ww=0.143, wd=0.106, hw=0.150, hd=0.112, sr=0.076, trap=0.046, arm=(0.066, 0.054), fore=(0.056, 0.047), thigh=0.090, knee=0.070, calf=0.060,
            boot=1.0, hand=1.0, head=1.0, neck=0.057, hat=1.0)
BUILD = {
    ('tailored', 0): dict(BASE, cw=0.182),
    ('tailored', 1): dict(BASE, cw=0.174, sr=0.073),
    ('outlaws', 0): dict(BASE, cw=0.222, cd=0.158, belly=0.075, ww=0.196, wd=0.148, hw=0.184, hd=0.142, sr=0.098, trap=0.066, arm=(0.088, 0.074), fore=(0.074, 0.058), thigh=0.108, knee=0.084, calf=0.072, boot=1.12, hand=1.16, head=1.06, neck=0.074, hat=1.06),
    ('outlaws', 1): dict(BASE, cw=0.158, cd=0.108, ww=0.118, wd=0.092, hw=0.132, hd=0.100, sr=0.064, trap=0.036, arm=(0.056, 0.045), fore=(0.047, 0.039), thigh=0.076, knee=0.059, calf=0.050, boot=0.96, head=0.98, neck=0.050, hat=1.04),
    ('heroes', 0): dict(BASE, cw=0.226, cd=0.150, ww=0.140, wd=0.108, hw=0.142, hd=0.108, sr=0.104, trap=0.070, arm=(0.086, 0.062), fore=(0.062, 0.064), thigh=0.104, knee=0.072, calf=0.060, boot=1.28, hand=1.34, head=1.12, neck=0.070, hat=1.26),
    ('heroes', 1): dict(BASE, cw=0.206, cd=0.134, ww=0.124, wd=0.096, hw=0.132, hd=0.100, sr=0.092, trap=0.056, arm=(0.074, 0.054), fore=(0.055, 0.058), thigh=0.092, knee=0.064, calf=0.054, boot=1.24, hand=1.30, head=1.10, neck=0.060, hat=1.26),
}


def torso(P, g=0.0):
    """Chest, waist and shoulders, everything g larger."""
    s = [((0, 0.014, z(1.375)), (P['cw'] + g, P['cd'] + g, 0.150 + g)), ((0, 0.010, z(1.43)), (P['cw'] * 0.97 + g, P['cd'] * 0.90 + g, 0.09 + g)),
         ((0, 0.014, z(1.21)), (P['ww'] + g, P['wd'] + g, 0.16 + g)), ((0, 0.016, z(1.07)), (P['hw'] + g, P['hd'] + g, 0.09 + g))]
    if P['belly']: s.append(((0, -0.045, z(1.17)), (P['ww'] * 0.90 + g, 0.115 + P['belly'] * 0.5 + g, 0.135 + g)))
    s.append(((0, 0.034, z(1.535)), (P['neck'] + 0.026 + g, 0.050 + g, 0.040 + g)))
    for k in (-1, 1): s += [((k * 0.05, 0.024, z(1.515)), (k * 0.16, 0.014, z(1.465)), P['trap'] + g, P['sr'] * 0.80 + g)]
    return s


def sleeve(sk, P, n, g=0.0, upper=True, lower=True, end=1.0):
    J = sk['Arm' + n][0]; el = sk['Fore' + n][0]; s = 1 if n == 'L' else -1
    out = []
    if upper: out += [(J + Vector((0, 0, 0.004)), P['sr'] + g), (J + Vector((s * 0.012, 0, -0.05)), (P['sr'] * 0.96 + g, P['sr'] * 0.98 + g, P['sr'] * 1.3 + g)), limb(sk, 'Arm' + n, P['arm'][0] + g, P['arm'][1] + g)]
    if lower: out += [(el, P['arm'][1] * 1.06 + g), limb(sk, 'Fore' + n, P['fore'][0] + g, P['fore'][1] + g, b=end)]
    return out


# ---------------------------------------------------------------- hands, legs and boots

def hand(m, sk, n, P, mat, col):
    """Fingers that are drawn as fingers, thick enough to be seen."""
    w, d, back, thumb = hand_frame(sk, n)
    mid = w + d * GRIP - back * SINK; k = P['hand']
    big = lambda p: mid + (p - mid) * k
    spot = lambda a, b, c: big(w + d * a + back * b + thumb * c)
    bar = lambda ang, r, c: spot(GRIP + math.sin(ang) * r, -SINK + math.cos(ang) * r, c)
    r, sh = 0.0265, [(w - d * 0.02, spot(0.03, 0.004, 0), 0.030, 0.034 * k), (spot(0.045, 0.004, 0), 0.034 * k)]
    lines = []
    for i in range(4):
        c, t = (1.5 - i) * 0.0218, (0.0128, 0.0132, 0.0128, 0.0116)[i]
        sh.append((spot(0.030, 0.003, c * 0.8), bar(0.25, r + 0.003, c), 0.0190 * k, 0.0145 * k))
        if n == 'R' and i == 0: p = [bar(0.25, r, c), spot(GRIP + 0.052, -0.004, c + 0.004), spot(GRIP + 0.080, -0.018, c + 0.002), spot(GRIP + 0.090, -0.032, c - 0.006)]
        elif n == 'L': b = 0.62 + 0.10 * i; p = [bar(0.25, r, c), spot(GRIP + 0.048, -0.008, c * 1.05), spot(GRIP + 0.078 - 0.012 * i, -0.014 - 0.026 * b, c * 1.05), spot(GRIP + 0.088 - 0.018 * i, -0.028 - 0.046 * b, c)]
        else: p = [bar(a, r, c) for a in (0.25, 1.05, 1.9, 2.7, 3.45, 4.1)]
        sh += [(a, b, t * k, t * 0.95 * k) for a, b in zip(p, p[1:])]
    tip = [spot(0.018, -0.008, 0.026), spot(0.05, -0.022, 0.05), spot(0.085, -0.034, 0.056)] if n == 'L' else [spot(0.018, -0.008, 0.026), bar(4.75, r + 0.008, 0.04), bar(3.75, r + 0.004, 0.044), spot(GRIP + 0.036, -0.036, 0.046)]
    sh += [(p, q, a * k, b * k) for p, q, a, b in zip(tip, tip[1:], (0.0190, 0.0155, 0.0140), (0.0155, 0.0140, 0.0118))]
    m.part = 'Hand' + n; m.blob(sh, mat, col, *((0.0050, 3) if mat == 'Skin' else (0.0078, 5)), 2200); m.part = 'Soft'


def cuff(m, sk, n, P, look, who):
    """What there is round the wrist."""
    el, wr = sk['Fore' + n][0], sk['Hand' + n][0]; d = (wr - el).normalized(); r = P['fore'][1]; m.part = 'Fore' + n
    if look == 'heroes':  # gauntlets, wide open towards the elbow, with a star
        q = 1.12
        m.lathe([(r * 0.80, 0.022), (r * 1.06, 0.004), (r * 1.20, -0.05), (r * 1.62, -0.150), (r * 1.66, -0.156), (r * 1.52, -0.150), (r * 1.0, -0.06)], 'Leather', L if who else D, tuple(wr), rot=rot_to(d), seg=26, caps=False)
        m.lathe([(r * 1.60, -0.140), (r * 1.70, -0.138), (r * 1.74, -0.157), (r * 1.60, -0.159)], 'Brass', L, tuple(wr), rot=rot_to(d), seg=26, caps=False)
    elif look == 'outlaws' and who == 0:  # sleeves rolled up, a wide leather strap
        a = wr - d * 0.03
        m.lathe([(r * 0.92, -0.035), (r * 1.13, -0.033), (r * 1.10, 0.026), (r * 0.9, 0.028)], 'Leather', D, tuple(a), rot=rot_to(d), seg=24, caps=False)
        for t in (-0.018, 0.012): m.lathe([(r * 1.09, t - 0.004), (r * 1.17, t - 0.003), (r * 1.17, t + 0.003), (r * 1.09, t + 0.004)], 'Brass', L, tuple(a), rot=rot_to(d), seg=24, caps=False)
        m.part = 'Soft'; e2 = el + d * 0.045; q = P['arm'][1]
        m.lathe([(q * 0.95, 0.02), (q * 1.22, 0.026), (q * 1.32, 0.008), (q * 1.32, -0.020), (q * 1.18, -0.034)], 'Cloth', L, tuple(e2), rot=rot_to(d), seg=26, caps=False, wave=lambda a, t: 1 + 0.03 * math.sin(a * 3 + 4 * t))
    else:  # turned back, with buttons
        m.lathe([(r * 1.06, -0.088), (r * 1.34, -0.090), (r * 1.36, -0.078), (r * 1.24, -0.014), (r * 1.18, -0.010), (r * 0.95, -0.03)], 'Dyed', L, tuple(wr), rot=rot_to(d), seg=26, caps=False)
        m.lathe([(r * 0.72, -0.05), (r * 0.94, -0.012), (r * 0.92, 0.006), (r * 0.66, 0.004)], 'Cloth', L, tuple(wr), rot=rot_to(d), seg=22)
        s = 1 if n == 'L' else -1; side = Vector((s, 0.3, 0)); side = (side - d * side.dot(d)).normalized()
        for t in (0.030, 0.055): m.ball(wr - d * t + side * r * 1.29, 0.0085, 'Brass', L, seg=10)
    m.part = 'Soft'


def legs(m, sk, P, look, who):
    J = lambda n: sk[n][0]
    trousers = ('Cloth', D) if who == 0 or look == 'heroes' else ('Leather', L)
    if look == 'tailored' and who == 1: trousers = ('Cloth', L)
    if look == 'outlaws' and who == 1: trousers = ('Cloth', D)
    m.part = 'Soft'; hw = P['hw'] / 0.150
    m.blob([((0, 0.012, z(1.0)), (0.132 * hw, P['hd'] * 0.92, 0.095))] + [((s * 0.07 * hw, 0.034, z(0.965)), (0.078 * hw, 0.080, 0.088)) for s in (-1, 1)], *trousers, 0.0135, 4, 1600)
    for n in 'LR':
        s = 1 if n == 'L' else -1
        kn, an, hp = J('Shin' + n), J('Foot' + n), J('Leg' + n); t, k, c = P['thigh'], P['knee'], P['calf']
        leg = [(hp + Vector((s * 0.008, 0.005, 0.02)), kn + Vector((s * 0.004, 0.002, 0.06)), t, k * 1.02), (kn + Vector((0, -0.010, 0.0)), (k * 0.96, k * 1.02, k * 1.1)), (kn + Vector((s * 0.004, 0.002, 0.06)), kn + Vector((0, 0.010, -0.12)), k, c * 1.08), ((s * 0.07 * hw, 0.034, z(0.965)), (0.078 * hw, 0.080, 0.088))]
        only = Model('leg'); only.part = 'Soft'; only.blob(leg, *trousers, 0.0125, 4, 2200)
        for b in only.bins.values(): b['v'] = [(s * max(0.004, s * v[0]), v[1], v[2]) for v in b['v']]
        on = tree(only); m.merge(only, Matrix.Identity(4))
        # Creases where the cloth gathers, behind the knee and from the crotch
        ink = lambda pts, w=0.0032: stroke(m, on, pts, w)
        if trousers[1] == L or look == 'outlaws' and who == 0:
            for up, tilt in ((0.055, 0.02), (0.012, -0.015)): ink([kn + Vector((-s * 0.05, 0.05, up)), kn + Vector((0, 0.08, up + tilt)), kn + Vector((s * 0.05, 0.05, up + 0.01))])
            ink([hp + Vector((-s * 0.05, -0.08, -0.03)), hp + Vector((-s * 0.01, -0.09, -0.075)), hp + Vector((s * 0.05, -0.08, -0.10))])
        if trousers[1] == D and look != 'outlaws':  # a stripe down the side
            x = [hp + Vector((s * 0.2, 0.0, -0.02)), kn + Vector((s * 0.2, 0.0, 0.12)), kn + Vector((s * 0.2, 0.0, -0.08))]; stroke(m, on, x, 0.0095, 'Brass' if look == 'heroes' else 'Cloth', L, 0.0015, False, way=(-s, 0, 0))
        chaps = look == 'outlaws' and who == 0 or look == 'heroes' and who == 1 or look == 'tailored' and who == 0
        if chaps:
            big = [(a, b, c1 + 0.017, d1 + 0.015) if len(q) == 4 else (q[0], tuple(v + 0.017 for v in q[1])) for q in leg for a, b, c1, d1 in [q if len(q) == 4 else (0, 0, 0, 0)]]
            low = kn.z - 0.24
            big.append((kn + Vector((0, 0.010, -0.12)), an + Vector((s * 0.012, 0.014, 0.10)), c * 1.08 + 0.013, 0.095 * P['boot']))
            mat = ('Leather', L)
            shell(m, big, lambda v, s=s, hp=hp: min(hp.z + 0.012 + (v.x * s - 0.06) * 0.55 - v.z, v.z - low - 0.015 * math.sin(v.y * 40), (v.x * s - hp.x * s) + 0.045 + 0.03 * ramp(v.z, [low, kn.z, hp.z], [1.2, 0.6, 0.0])), *mat, voxel=0.0125, trim=(0.0035, 'Hair', D, 0))
            if look != 'tailored':  # tassels down the outside
                for i in range(15):
                    u = i / 14; p = Vector((0, 0, hp.z - 0.06)).lerp(Vector((0, 0, low + 0.03)), u); base = hp.lerp(kn, min(1, (hp.z - p.z) / (hp.z - kn.z))) if p.z > kn.z else kn.lerp(an, (kn.z - p.z) / (kn.z - an.z))
                    w = ramp(p.z, [low, kn.z, hp.z], [0.098 * P['boot'], k + 0.012, t + 0.010]); q = Vector((base.x + s * w, base.y + 0.012, p.z))
                    m.tube([q, q + Vector((s * 0.020, 0.010, -0.022)), q + Vector((s * 0.026, 0.016, -0.062))], [0.0085, 0.0075, 0.003], 'Leather', L, seg=5, flat=0.6)
            else:
                for u in (0.18, 0.42, 0.66): q = hp.lerp(kn, u); m.ball((q.x + s * (ramp(u, [0, 1], [t, k]) + 0.014), q.y + 0.004, q.z), (0.006, 0.015, 0.015), 'Brass', L, seg=12)
        boot(m, sk, n, P, look, who, chaps)


def boot(m, sk, n, P, look, who, hidden):
    s = 1 if n == 'L' else -1; an, kn = sk['Foot' + n][0], sk['Shin' + n][0]; d = (an - kn).normalized(); b = P['boot']; c = P['calf'] / 0.060
    col = {0: D, 1: L}[who]; m.part = 'Shin' + n; hem = 0.262 if look != 'heroes' else 0.285
    wave = lambda a, t: 1
    pr = [(0.058, 0.0), (0.064, 0.05), (0.077, 0.13), (0.086, 0.20), (0.091 if look != 'heroes' else 0.100, hem), (0.086, hem + 0.004), (0.070, 0.20)]
    # The top dips at the sides and is high in front and behind.
    bm = bmesh.new(); seg = 32; rings = []
    turn_ = Matrix.Translation(an + Vector((0, 0.006, -0.005))) @ Matrix.Rotation(0, 4, 'Z')
    for i, (r, up) in enumerate(pr):
        ring = []
        for j in range(seg):
            a = 2 * math.pi * j / seg; dip = -0.040 * abs(math.cos(a)) ** 2 * (1 if i in (4, 5) else 0)
            ring.append(bm.verts.new((math.cos(a) * r * c * (0.5 + 0.5 * b), math.sin(a) * r * 1.07 * c * (0.5 + 0.5 * b), up + dip)))
        rings.append(ring)
    for p, q in zip(rings, rings[1:]):
        for j in range(seg): bm.faces.new((p[j], p[(j + 1) % seg], q[(j + 1) % seg], q[j]))
    m.add(bm, 'Leather', col, turn_ @ Vector((0, 0, 1)).rotation_difference(-d).to_matrix().to_4x4(), smooth=60)
    if not hidden:
        only = Model('b'); only.bins[('B', 'Leather')] = m.bins[('Shin' + n, 'Leather')]; on = tree(only); mark = ('Brass', L) if who == 0 else ('Hair', D)
        for sx in (-1, 1): stroke(m, on, [an + Vector((sx * 0.012, -0.2, 0.05)), an + Vector((sx * 0.034, -0.2, 0.12)), an + Vector((sx * 0.012, -0.2, 0.19)), an + Vector((0, -0.2, 0.235))], 0.0034, *mark, way=(0, 1, 0), taper=False)
        # straps to pull them on by
        for sx in (-1, 1): m.tube([an + Vector((sx * 0.079 * b * c, 0.008, 0.17)), an + Vector((sx * 0.100 * b * c, 0.008, 0.222)), an + Vector((sx * 0.080 * b * c, 0.008, 0.225))], 0.0085, 'Leather', col, seg=6, smooth_path=3, flat=0.4)
    m.part = 'Foot' + n; f = lambda x, y, zz: an + Vector((x * b, y * b, zz * (0.9 + 0.1 * b)))
    m.blob([(f(0, 0.008, 0.03), f(0, 0.022, -0.030), 0.057 * b, 0.050 * b), (f(0, 0.022, -0.036), f(s * 0.004, -0.10, -0.040), 0.044 * b, 0.043 * b), (f(s * 0.004, -0.10, -0.042), f(s * 0.002, -0.172, -0.052), 0.041 * b, 0.022 * b), (f(0, -0.055, -0.010), 0.040 * b)], 'Leather', col, 0.0095, 3, 1500)
    low = an.z - 0.0925
    m.slab([(x * b, y * b) for x, y in ((-0.030, -0.02), (-0.045, -0.10), (-0.030, -0.176), (0, -0.206), (0.030, -0.176), (0.045, -0.10), (0.030, -0.02))], 0.013, 'Hair', D, move(an.x + s * 0.003, an.y, low))
    m.slab([(x * b, y * b) for x, y in ((-0.036, 0.070), (-0.034, 0.004), (0.034, 0.004), (0.036, 0.070), (0, 0.082))], 0.040, 'Hair', D, move(an.x, an.y, low))
    m.ring((an.x, an.y + 0.024 * b, an.z - 0.022), 0.060 * b, 0.0062, 'Brass', L, seg=22, sides=6)
    m.tube([f(0, 0.080, -0.022), f(0, 0.116, -0.016)], 0.0065, 'Brass', L, seg=6)
    bm = bmesh.new(); hub = bm.verts.new((0, 0, 0)); star = [bm.verts.new((math.cos(i * math.pi / 8) * (0.036 if i % 2 == 0 else 0.017) * b, math.sin(i * math.pi / 8) * (0.036 if i % 2 == 0 else 0.017) * b, 0)) for i in range(16)]
    for i in range(16): bm.faces.new((hub, star[i], star[(i + 1) % 16]))
    m.add(bm, 'Brass', L, Matrix.Translation(f(0, 0.128, -0.014)) @ turn(0, 90, 0), smooth=0)
    m.part = 'Soft'


# ---------------------------------------------------------------- the coat and what's under it

def coat(m, sk, P, look, who):
    bare = look == 'outlaws' and who == 0
    J = lambda n: sk[n][0]
    m.part = 'Soft'; shapes = torso(P)
    for n in 'LR': shapes += sleeve(sk, P, n, lower=not bare)
    if bare:  # a coat without sleeves over a shirt that has them
        arms = []
        for n in 'LR': arms += sleeve(sk, P, n, -0.006, lower=False) + [(J('Fore' + n), P['arm'][1] * 1.02)]
        for n in 'LR':
            s = 1 if n == 'L' else -1
            shell(m, [q for q in sleeve(sk, P, n, 0.004, lower=False)] + [(J('Fore' + n), P['arm'][1] * 1.04)], lambda v, s=s: v.x * s - 0.20, 'Cloth', L, voxel=0.0125)
            m.blob([limb(sk, 'Fore' + n, P['fore'][0], P['fore'][1]), (J('Fore' + n), P['fore'][0])], 'Skin', L, 0.011, 4, 900)
        cut = lambda v: 0.226 + 0.10 * max(0, (v.z - z(1.44)) / 0.1) - abs(v.x)
        shell(m, torso(P, 0.004) + [q for n in 'LR' for q in sleeve(sk, P, n, 0.004, lower=False)[:2]], cut, 'Dyed', L, 0.02, faces=9000)
    else: m.blob(shapes, 'Dyed', L, 0.0125, 4, 9500)
    on = tree(m, 'Dyed'); base = Model('t'); base.part = 'x'; base.blob(torso(P), 'Dyed', L, 0.0125, 4, 6000); body = tree(base)
    front = lambda x, up, out=0.0: (lambda h: (h[0] if h[0] else Vector((x, -0.1, z(up)))) + Vector((0, -out, 0)))(body.ray_cast(Vector((x, -1, z(up))), Vector((0, 1, 0))))
    back = lambda x, up: (lambda h: h[0] or Vector((x, 0.1, z(up))))(body.ray_cast(Vector((x, 1, z(up))), Vector((0, -1, 0))))

    # The opening: a shirt, a waistcoat over it, and lapels on the coat
    k = P['cw'] / 0.176
    wide = lambda u: ramp(u, [1.03, 1.10, 1.22, 1.33, 1.42, 1.49, 1.56], [v * k for v in (0.086, 0.066, 0.064, 0.082, 0.088, 0.078, 0.05)])
    neck = lambda u: ramp(u, [1.24, 1.47], [0.0, 0.074 * k])
    for part, us in (('Spine', np.linspace(1.03, 1.22, 9)), ('Chest', np.linspace(1.22, 1.55 if not bare else 1.44, 15))):
        m.part = part
        for mat, col, span, o in (('Cloth', L, lambda u: (-min(neck(u), wide(u)), min(neck(u), wide(u))), 0.005), ('Leather', D, lambda u: (-wide(u), -min(neck(u), wide(u))), 0.010), ('Leather', D, lambda u: (min(neck(u), wide(u)), wide(u)), 0.010)):
            bm = bmesh.new(); rows = [[bm.verts.new(front(l + (r - l) * i / 5, u, o)) for i in range(6)] for u in us for l, r in (span(u),)]
            for p, q in zip(rows, rows[1:]):
                for i in range(5):
                    if (p[i].co - p[i + 1].co).length + (q[i].co - q[i + 1].co).length > 1e-5: bm.faces.new([p[i], p[i + 1], q[i + 1], q[i]])
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6); bmesh.ops.dissolve_degenerate(bm, dist=1e-6, edges=bm.edges)
            if bm.faces: m.add(bm, mat, col, smooth=60)
    for u in (1.08, 1.13, 1.18, 1.23):
        m.part = 'Chest' if u >= 1.22 else 'Spine'; m.ball(front(0, u, 0.013), (0.0092, 0.005, 0.0092), 'Brass', L, seg=10)
    m.part = 'Spine'; m.tube([front(0.004, 1.155, 0.017), front(0.034 * k, 1.10, 0.019), front(0.060 * k, 1.145, 0.016)], 0.0042, 'Brass', L, seg=6, smooth_path=5)
    m.part = 'Chest'
    if look != 'outlaws' or who == 1:  # the coat's edges fold back: broad at the chest, to a point
        for s in (-1, 1):
            bm = bmesh.new(); rows = []
            for u, out in ((1.545, 0.030), (1.50, 0.050), (1.45, 0.064), (1.422, 0.070), (1.418, 0.046), (1.36, 0.040), (1.28, 0.018), (1.21, 0.002)):
                a, w = wide(u) - 0.006, out * k
                rows.append([bm.verts.new(front(s * (a + w * t), u, 0.016 + 0.006 * math.sin(math.pi * t))) for t in (0, 0.33, 0.67, 1)])
            for p, q in zip(rows, rows[1:]):
                for i in range(3): bm.faces.new([p[i], p[i + 1], q[i + 1], q[i]][::s])
            rim = bmesh.ops.extrude_face_region(bm, geom=bm.faces[:]); bmesh.ops.translate(bm, vec=(0, 0.012, 0), verts=[v for v in rim['geom'] if isinstance(v, bmesh.types.BMVert)])
            bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Dyed', L, smooth=40)
    # Its collar, standing up at the back
    if not bare:
        hi = 0.062 if look == 'outlaws' else 0.046; r = P['neck'] + 0.034
        m.lathe([(r * 1.10, -0.020), (r * 1.06, 0.010), (r * 1.13, hi), (r * 1.20, hi + 0.003), (r * 1.20, 0.004), (r * 1.34, -0.026), (r * 1.62, -0.056)], 'Dyed', L, (0, 0.022, z(1.545)), rot=(13, 0, 0), seg=30, caps=False, wave=lambda a, t: 1 - (0.45 * max(0, -math.sin(a)) ** 1.5 if t > 0.75 else 0))
    if look == 'heroes': m.blob([((0, 0.075, z(1.515)), (0.085, 0.045, 0.045))], 'Dyed', L, 0.0125, 3, 500)
    m.part = 'Soft'

    # Across the shoulders
    if look != 'outlaws' or who == 1:
        low = {'tailored': 1.335, 'heroes': 1.32, 'outlaws': 1.20}[look]; caped = look == 'outlaws'; g = 0.013 if not caped else 0.020
        cape = torso(P, g) + [q for n in 'LR' for q in sleeve(sk, P, n, g, lower=False)[: 2 if not caped else 3]]
        def keep(v):
            up = v.z / z(1); a = abs(v.x)
            if v.y > 0.0 or caped: hem = low + (0.055 * min(1, a / 0.2) if not caped else 0.02 * math.sin(a * 48))  # comes to a point in the middle of the back
            else: hem = 1.40 + 0.0 * a
            if not caped and v.y > 0: hem = low + 0.10 * abs(math.sin(math.pi * min(1, a / 0.19))) ** 0.8 * (0.45 if a < 0.095 else 0.6)
            side = a - (wide(min(1.55, max(1.05, up))) + (0.074 * k if up > 1.41 else 0.045 * k)) if v.y < -0.01 else 1
            arm = 0.285 * (0.6 + 0.4 * k) - a if not caped else 1
            return min(v.z - z(hem), side, arm)
        def flare(v):  # the long one stands away from the body, further down more so
            if not caped: return v
            t = max(0, z(1.47) - v.z) / 0.25; o = Vector((v.x, (v.y - 0.014) * 1.3, 0)); return v + o.normalized() * (0.060 * t * (1 + 0.22 * math.sin(math.atan2(v.x, v.y) * 11)))
        shell(m, cape, keep, 'Dyed', L, 0.012, voxel=0.0115, faces=9000, bend=flare, trim=(0.0042, 'Hair', D, 0) if look != 'heroes' else (0.0075, 'Brass', L, 0))
    on = tree(m, 'Dyed')
    ink = lambda pts, w=0.0032, **q: stroke(m, on, pts, w, **q)
    if bare: fur(m, P, body)
    # Creases: inside the elbows, under the arms, at the waist
    for n in 'LR':
        s = 1 if n == 'L' else -1; el, jo, wr = J('Fore' + n), J('Arm' + n), J('Hand' + n); r = P['arm'][1]
        if not bare:
            for up, w in ((0.050, 0.8), (0.016, 1.0), (-0.024, 0.75)):
                ink([el + Vector((-s * r * w, -r, up)), el + Vector((0, -r * 1.3, up - 0.014)), el + Vector((s * r * w, -r * 0.8, up + 0.016))], 0.0036)
            for up in (0.034, -0.012): ink([el + Vector((-s * r * 0.5, r, up)), el + Vector((s * r * 0.5, r * 1.2, up + 0.022))], 0.0032)
            ink([wr + (el - wr) * 0.5 + Vector((s * 0.05, 0.05, 0)), wr + (el - wr) * 0.72 + Vector((s * 0.05, 0.02, 0)), wr + (el - wr) * 0.80 + Vector((s * 0.03, -0.05, 0))], 0.003)
        ax = Vector((s * (P['cw'] - 0.012), 0, z(1.33)))
        for a, b, c in ((-0.02, -0.075, 0.075), (-0.05, -0.105, 0.06)): ink([ax + Vector((0, 0.10, a)), ax + Vector((-s * 0.035, 0.13, b)), ax + Vector((-s * c, 0.14, b - 0.025))], 0.0036)
        ink([Vector((s * P['ww'], 0.06, z(1.12))), Vector((s * P['ww'] * 0.72, 0.12, z(1.105))), Vector((s * P['ww'] * 0.45, 0.13, z(1.13)))], 0.0036)
        ink([Vector((s * P['ww'], -0.02, z(1.16))), Vector((s * P['ww'] * 0.9, 0.08, z(1.165))), Vector((s * P['ww'] * 0.6, 0.12, z(1.19)))], 0.003)
        if not bare:  # pocket flaps
            p = front(s * min(wide(1.12) + 0.050 * k, P['ww'] * 0.80), 1.115, 0.0); q = body.find_nearest(p); nrm = q[1]
            m.part = 'Spine'; m.box(p + nrm * 0.008, (0.070 * k, 0.012, 0.034), 'Dyed', L, bevel=0.005, rot=(0, 0, math.degrees(math.atan2(nrm.x, -nrm.y)))); m.part = 'Soft'
    ink([back(0, u) for u in (1.32 if not bare else 1.36, 1.24, 1.15, 1.06)], 0.0040, taper=False)  # the seam up the back, over the split
    m.part = 'Spine'  # and a strap across it with two buttons
    if look != 'outlaws' or who == 1:
        w = P['ww'] * 0.62; bm = bmesh.new(); rows = [[bm.verts.new(back(-w + 2 * w * i / 10, u) + Vector((0, o, 0))) for i in range(11)] for u, o in ((1.095, 0.002), (1.098, 0.013), (1.137, 0.013), (1.140, 0.002))]
        for p, q in zip(rows, rows[1:]):
            for i in range(10): bm.faces.new((p[i + 1], p[i], q[i], q[i + 1]))
        m.add(bm, 'Dyed', L, smooth=40)
        for s in (-1, 1): m.ball(back(s * w * 0.86, 1.118) + Vector((0, 0.015, 0)), (0.0125, 0.006, 0.0125), 'Brass', L, seg=12)
    m.part = 'Soft'
    return front, back, body


def fur(m, P, body):
    """A bearskin over the big one's shoulders: rows of tufts."""
    rs = np.random.RandomState(5); m.part = 'Soft'
    shell(m, torso(P, 0.030) + [((s * 0.215, 0.012, z(1.455)), P['sr'] + 0.018) for s in (-1, 1)], lambda v: min(v.z - z(1.425 - 0.05 * (v.y > 0.02) + 0.012 * math.sin(v.x * 60)), max(abs(v.x) - 0.115, v.y + 0.0), 0.30 - abs(v.x)), 'Leather', L, 0.02, voxel=0.0125)
    on = tree(m, 'Leather')
    for ring, (up, out) in enumerate(((1.385, 0.0), (1.43, 0.0), (1.47, 0.0), (1.51, 0.0))):
        for i in range(24):
            a = 2 * math.pi * (i + 0.5 * (ring % 2)) / 24; x, y = math.sin(a), math.cos(a)
            if y < -0.35 and abs(x) < 0.62 or up < 1.42 and y < 0.2: continue
            far = Vector((x * 0.5, y * 0.4, z(up))); h = on.ray_cast(far, Vector((-x, -y * 0.8, 0)).normalized())
            if h[0] is None: continue
            p, o = h[0], h[1]; dn = (Vector((0, 0, -1)) + o * 0.42).normalized(); q = rs.uniform(0.85, 1.25)
            m.tube([p + Vector((0, 0, 0.022)), p + o * 0.012 + dn * 0.012, p + o * 0.004 + dn * 0.062 * q], [0.013, 0.0185, 0.002], 'Leather', L, seg=6, flat=0.75)


def belts(m, P, look, who):
    m.part = 'Hips'; q = P['hw'] / 0.150; dy = P['hd'] / 0.112
    if P['belly']: q *= 1.07; dy *= 1.13
    def one(tilt, up, col):
        c = (0, 0.016, z(up)); sz = (q, 0.80 * dy, 1); ring = at(c, tilt)
        m.lathe([(0.152, -0.032), (0.160, -0.029), (0.160, 0.029), (0.152, 0.032)], 'Leather', col, c, seg=44, size=sz, rot=tilt)
        for i in range(-7, 17):
            a = math.radians(90 + i * 10.6 - 45); p = ring @ Vector((math.cos(a) * 0.1635 * q, math.sin(a) * 0.1635 * 0.80 * dy, 0))
            m.cyl(p, 0.0078, 0.040, 'Brass', L, seg=8)
        return ring
    two = look != 'tailored'
    ring = one((3, -8, 0), 1.0, L if who == 0 else D)
    if two and look == 'heroes': one((3, 9, 0), 0.985, L if who == 0 else D)
    f = ring @ Vector((0, -0.128 * dy, 0))
    m.box(f + Vector((0, -0.006, 0)), (0.088, 0.012, 0.066), 'Brass', L, bevel=0.006)
    if who == 0: m.box(f + Vector((0, -0.013, 0)), (0.050, 0.008, 0.034), 'Leather', D, bevel=0.004)
    else: m.ball(f + Vector((0, -0.012, 0)), (0.020, 0.006, 0.020), 'Leather', D, seg=12)
    for s in ((-1, 1) if look == 'heroes' else (-1,)):
        hip = Vector((s * 0.178 * q, 0.006, z(0.975))); side = Matrix.Translation(hip) @ turn(90, 0, 90 * s)
        m.slab([(-0.052, 0.050), (-0.058, -0.06), (-0.042, -0.215), (0.0, -0.24), (0.042, -0.215), (0.052, -0.06), (0.050, 0.050)], 0.014, 'Leather', D, Matrix.Translation(hip + Vector((-0.007, 0, 0))) @ turn(90, 0, 90), 0.004)
        m.tube([hip + Vector((s * 0.026, 0, 0.034)), hip + Vector((s * 0.029, -0.002, -0.08)), hip + Vector((s * 0.022, -0.010, -0.215))], [0.036, 0.033, 0.024], 'Leather', L if who == 1 else D, seg=14, flat=0.74, smooth_path=3)
        m.ball(hip + Vector((s * 0.054, -0.001, -0.055)), (0.005, 0.016, 0.016), 'Brass', L, seg=12)


# ---------------------------------------------------------------- heads

def head(m, P, look, who):
    m.part = 'Head'; h = H; b = Model('head'); b.part = 'Head'
    jaw = {('outlaws', 0): 1.16, ('heroes', 0): 1.18, ('heroes', 1): 1.08}.get((look, who), 1.0)
    b.blob([((0, 0.012, h + 0.012), (0.083, 0.098, 0.106)), ((0, -0.018, h - 0.056), (0.067 * jaw, 0.070, 0.058)), ((0, -0.056, h - 0.098), (0.036 * jaw, 0.032, 0.024 * jaw)), ((-0.052 * jaw, -0.006, h - 0.078), (0.021, 0.042, 0.028)), ((0.052 * jaw, -0.006, h - 0.078), (0.021, 0.042, 0.028)),
            ((0, 0.018, h - 0.07), (0, 0.022, h - 0.20), P['neck'], P['neck'] * 1.14), ((0, -0.090, h + 0.016), (0, -0.126, h - 0.024), 0.0125, 0.0195), ((-0.015, -0.100, h - 0.028), 0.0112), ((0.015, -0.100, h - 0.028), 0.0112),
            ((0, -0.080, h - 0.056), (0.028, 0.018, 0.010)), ((0, -0.079, h - 0.070), (0.024, 0.017, 0.010)), ((-0.036, -0.074, h + 0.029), (0.036, 0.025, 0.0145)), ((0.036, -0.074, h + 0.029), (0.036, 0.025, 0.0145)),
            ((-0.050, -0.052, h - 0.020), (0.025, 0.027, 0.018)), ((0.050, -0.052, h - 0.020), (0.025, 0.027, 0.018)), ((-0.088, 0.016, h - 0.004), (0.014, 0.025, 0.036)), ((0.088, 0.016, h - 0.004), (0.014, 0.025, 0.036))], 'Skin', L, 0.0072, 3, 6500)
    if who == 1:  # the scarf presses the nose flat
        for q in b.bins.values(): q['v'] = [(v[0], max(v[1], -0.106), v[2]) if v[2] < h - 0.006 else v for v in q['v']]
    on = tree(b); m.merge(b, Matrix.Identity(4))
    ink = lambda pts, w=0.0028, mat='Hair', **q: stroke(m, on, pts, w, mat, D, way=(0, 1, 0), **q)
    for s in (-1, 1):
        m.ball((s * 0.0335, -0.079, h + 0.0055), (0.0150, 0.0105, 0.0066), 'Cloth', L, seg=14); m.ball((s * 0.0325, -0.0875, h + 0.0056), (0.0066, 0.0045, 0.0064), 'Hair', D, seg=10)
        m.tube([(s * 0.014, -0.090, h + 0.0095), (s * 0.033, -0.0935, h + 0.0140), (s * 0.055, -0.078, h + 0.0070)], [0.003, 0.0046, 0.0030], 'Hair', D, seg=6, smooth_path=4)
        low = 0.0 if look != 'heroes' else -0.006
        m.tube([(s * 0.0110, -0.1000, h + 0.0205 + low), (s * 0.034, -0.1025, h + 0.0365), (s * 0.066, -0.076, h + 0.0325)], [0.0078, 0.0098, 0.0035], 'Hair', D, seg=6, smooth_path=4)
        if look != 'outlaws': ink([(s * 0.050, 0, h - 0.030), (s * 0.058, 0, h - 0.050), (s * 0.056, 0, h - 0.072)], 0.0022)
        m.tube([(s * 0.099, 0.024, h + 0.020), (s * 0.103, 0.034, h + 0.004), (s * 0.097, 0.022, h - 0.020)], 0.003, 'Hair', D, seg=5, smooth_path=4)
    ink([(-0.024, 0, h - 0.063), (0, 0, h - 0.0615), (0.024, 0, h - 0.064)], 0.0032)
    # Hair that ends in locks, not in a cap
    long_ = look == 'outlaws' and who == 1; rs = np.random.RandomState(3 + who); ends = []
    b = Model('hair'); b.part = 'Head'
    cap = [((0, 0.034, h + 0.03), (0.0915, 0.090, 0.092)), ((0, 0.010, h + 0.052), (0.087, 0.090, 0.078)), ((0, 0.054, h - 0.018), (0.076, 0.062, 0.058)), ((-0.0835, 0.000, h + 0.020), (0.0095, 0.022, 0.046)), ((0.0835, 0.000, h + 0.020), (0.0095, 0.022, 0.046))]
    for i in range(9):
        a = math.radians(-74 + i * 18.5); x, y = math.sin(a), math.cos(a); down = (0.030 if not long_ else 0.125) * rs.uniform(0.7, 1.25)
        p = Vector((x * 0.079, 0.032 + y * 0.076, h - 0.045)); cap += [(p, p + Vector((x * 0.012, 0.012 + y * 0.004, -down)), 0.0185, 0.005)]
    b.blob(cap, 'Hair', D, 0.0068, 2, 3600); m.merge(b, Matrix.Identity(4))

    if who == 0:
        if look == 'outlaws':  # a beard like a bib
            tuft = [((0, -0.050, h - 0.088), (0.072, 0.052, 0.046)), ((0.060, -0.018, h - 0.052), (0.024, 0.036, 0.050)), ((-0.060, -0.018, h - 0.052), (0.024, 0.036, 0.050))]
            for x, dn in ((-0.052, 0.062), (-0.027, 0.098), (0.0, 0.122), (0.027, 0.098), (0.052, 0.062)): tuft.append(((x, -0.066, h - 0.100), (x * 0.80, -0.088, h - 0.100 - dn), 0.026, 0.005))
            for s in (-1, 1): tuft += [((s * 0.004, -0.110, h - 0.046), (s * 0.034, -0.102, h - 0.054), 0.0125, 0.0140), ((s * 0.034, -0.102, h - 0.054), (s * 0.066, -0.076, h - 0.082), 0.0140, 0.004)]
            m.blob(tuft, 'Hair', D, 0.0062, 2, 2600)
            m.box((0, -0.107, h - 0.0665), (0.026, 0.010, 0.0065), 'Skin', L, bevel=0.002)
        else:
            k = 1.0 if look == 'tailored' else 1.4  # a moustache that sweeps out, and up at the ends if there's enough of it
            up = 0.0 if look == 'tailored' else 0.034
            sh = [q for s in (-1, 1) for q in (((s * 0.004, -0.112, h - 0.044), (s * 0.030 * k, -0.105, h - 0.052), 0.0110, 0.0135 * k), ((s * 0.030 * k, -0.105, h - 0.052), (s * 0.050 * k, -0.088, h - 0.070), 0.0135 * k, 0.0100 * k), ((s * 0.050 * k, -0.088, h - 0.070), (s * (0.056 * k + up * 0.5), -0.080, h - 0.100 + up * 1.5), 0.0100 * k, 0.0035))]
            m.blob(sh, 'Hair', D, 0.0050, 2, 1100)
            m.tube([(0, -0.092, h - 0.082), (0, -0.092, h - 0.100)], [0.0085, 0.003], 'Hair', D, seg=6)
            for s in (-1, 1): m.tube([(s * 0.086, 0.000, h + 0.01), (s * 0.084, -0.012, h - 0.030), (s * 0.077, -0.022, h - 0.052)], [0.010, 0.012, 0.004], 'Hair', D, seg=6, smooth_path=3)
        if look == 'heroes':  # a cigar in the corner of the mouth
            m.tube([(0.020, -0.088, h - 0.062), (0.040, -0.150, h - 0.066)], 0.0082, 'Leather', L, seg=8); m.ball((0.0405, -0.152, h - 0.066), 0.0085, 'Glow', L, seg=8)
    else:  # the scarf over nose and mouth: folds, and a point that hangs down in front
        r = 1.0 + (jaw - 1) * 0.6
        m.lathe([(0.062, -0.112), (0.079, -0.080), (0.086, -0.040), (0.0905, -0.016), (0.0915, -0.004), (0.086, -0.008)], 'Dyed', L, (0, 0.002, h - 0.016), seg=44, size=(r, 1.32, 1), rot=(-8, 0, 0), caps=False, wave=lambda a, t: 1 + 0.024 * math.sin(a * 9) * (1 - t) + 0.120 * max(0, math.sin(-a)) ** 10 * (0.4 + 0.6 * t))
        m.slab([(-0.062, -0.02), (-0.030, -0.080), (0.004, -0.145), (0.034, -0.078), (0.062, -0.02), (0.036, 0.034), (-0.036, 0.034)], 0.008, 'Dyed', L, at((0, -0.094, h - 0.100), (72, 0, 0)), 0.002)
        scarf = tree(m, 'Dyed')
        for x0, x1, a, c in ((-0.076, -0.022, -0.030, -0.092), (0.076, 0.026, -0.030, -0.088), (-0.080, -0.044, -0.056, -0.104), (0.080, 0.046, -0.058, -0.104)): stroke(m, scarf, [(x0, 0, h + a), ((x0 + x1) / 2, 0, h + (a + c) / 2 - 0.004), (x1, 0, h + c)], 0.0028, way=(0, 1, 0))
        for s in (-1, 1): m.tube([(s * 0.006, 0.122, h - 0.030), (s * 0.030, 0.146, h - 0.062), (s * 0.044, 0.152, h - 0.125)], [0.012, 0.016, 0.006], 'Dyed', L, seg=7, smooth_path=4, flat=0.45)
        m.ball((0, 0.122, h - 0.030), (0.018, 0.014, 0.014), 'Dyed', L, seg=10)
    # Larger, about the neck
    s = P['head']
    if s != 1:
        low = Vector((0, 0.01, h - 0.11))
        for (part, mat), q in m.bins.items():
            if part == 'Head': q['v'] = [tuple(low + (Vector(v) - low) * s) if v[2] > low.z else (low.x + (v[0] - low.x) * s, low.y + (v[1] - low.y) * s, v[2]) for v in q['v']]
    m.part = 'Soft'


def scarf(m, P, front):
    """The red one's, round the neck."""
    m.part = 'Chest'; r = P['neck'] + 0.016
    m.lathe([(r, -0.034), (r * 1.34, -0.022), (r * 1.40, 0.004), (r * 1.20, 0.030), (r * 0.98, 0.032)], 'Dyed', L, (0, 0.006, z(1.548)), rot=(12, 0, 0), seg=32, caps=False, wave=lambda a, t: 1 + 0.05 * math.sin(a * 6 + 5 * t))
    a, b = front(0, 1.525, 0.012), front(0, 1.44, 0.020); a.y = min(a.y, 0.012 - r * 1.36); up = (a - b).normalized(); out = Vector((1, 0, 0)).cross(up)  # its point lies on the chest
    lie = Matrix.Translation(a) @ Matrix((Vector((1, 0, 0)), up, out)).transposed().to_4x4()
    m.slab([(-0.058, 0.0), (-0.024, -0.058), (0.0, -0.092), (0.024, -0.058), (0.058, 0.0), (0.03, 0.03), (-0.03, 0.03)], 0.009, 'Dyed', L, lie, 0.002)


def star(m, front, x, u, size=0.034):
    p = front(x, u, 0.034); bm = bmesh.new(); hub = bm.verts.new((0, 0, 0.007)); r = [bm.verts.new((math.sin(i * math.pi / 5) * (size if i % 2 == 0 else size * 0.46), math.cos(i * math.pi / 5) * (size if i % 2 == 0 else size * 0.46), 0)) for i in range(10)]
    for i in range(10): bm.faces.new((hub, r[(i + 1) % 10], r[i]))
    m.part = 'Chest'; m.add(bm, 'Brass', L, Matrix.Translation(p) @ turn(90, 0, math.degrees(math.atan2(x, 0.34))), smooth=0); m.part = 'Soft'


def bandolier(m, body, P, way=1, col=D):
    """Across the chest with its cartridges, and over the back."""
    m.part = 'Chest'; pts = []
    for i in range(40):
        a = 2 * math.pi * i / 40; c = Vector((0, 0.014, z(1.30))); up = Vector((0.80 * way, 0, 0.60)); out = Vector((0, -1, 0)); d = up * math.cos(a) + out * math.sin(a)
        h = body.ray_cast(c + d * 0.8, -d)
        if h[0]: pts.append((h[0], h[1], d))
    for w0, o, mat, cc in ((0.026, 0.020, 'Leather', col),):
        bm = bmesh.new(); ax = Vector((0.60 * way, 0, -0.80)); rows = []
        for p, n, d in pts: rows.append([bm.verts.new(p + n * q + ax * w) for w, q in ((-w0, 0.0), (-w0, o), (w0, o), (w0, 0.0))])
        for p, q in zip(rows, rows[1:] + rows[:1]):
            for i in range(3): bm.faces.new((p[i], p[i + 1], q[i + 1], q[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, mat, cc, smooth=40)
    for (p, n, d), (q, _, _) in zip(pts, pts[1:]):
        for t in (0.0, 0.5): c = p.lerp(q, t) + n * 0.022; ax = Vector((0.60 * way, 0, -0.80)); m.tube([c - ax * 0.021, c + ax * 0.021], 0.0070, 'Brass', L, seg=7)
    m.part = 'Soft'


def figure(look, who):
    sk = gunman.skeleton(); m = Model('Gunman'); P = BUILD[look, who]
    legs(m, sk, P, look, who)
    front, back, body = coat(m, sk, P, look, who)
    for n in 'LR':
        cuff(m, sk, n, P, look, who)
        glove = look == 'heroes' or n == 'R' and not (look == 'outlaws' and who == 0)
        hand(m, sk, n, P, *(('Leather', L if who else D) if glove else ('Skin', L)))
    belts(m, P, look, who); head(m, P, look, who)
    if who == 0: scarf(m, P, front)
    if look == 'heroes' and who == 0: star(m, front, 0.168, 1.375, 0.046)
    if (look, who) in (('outlaws', 1), ('outlaws', 0)): bandolier(m, body, dict(P), 1 if who else -1, D if who else L)
    return m, sk


# ---------------------------------------------------------------- hats

def hat(look, who):
    m = Model('Hat'); k = BUILD[look, who]['hat'] * BUILD[look, who]['head'] ** 0.0
    if who == 0 and look == 'outlaws':  # low and battered, the brim down in front
        gunman.brim(m, 0.215, 0.226, 0.020, D, 0.020); gunman.crown(m, 0.088, D, 0.16, 0.030); gunman.band(m, L, 0.024)
        m.bins = {(p, 'Leather' if q == 'Dyed' else q): b for (p, q), b in m.bins.items()} if False else m.bins
        for s in (-1, 1): m.tube([(s * 0.10, 0.03, 0.070), (s * 0.118, 0.005, 0.088), (s * 0.126, -0.02, 0.120)], [0.010, 0.009, 0.001], 'Cloth', L, seg=7, smooth_path=4)  # two teeth on the band
    elif who == 0:
        gunman.brim(m, 0.212, 0.216, 0.034, D, 0.012); gunman.crown(m, 0.112, D, 0.14, 0.022); gunman.band(m, L, 0.028)
        for i in range(-4, 5): a = math.radians(-90 + i * 15); m.ball((math.cos(a) * 0.0925, math.sin(a) * 0.1115 + 0.012, 0.069), 0.0080, 'Brass', L, seg=9)
    else:
        high = {'tailored': 0.140, 'outlaws': 0.168, 'heroes': 0.146}[look]; curl = {'tailored': 0.070, 'outlaws': 0.050, 'heroes': 0.086}[look]
        gunman.brim(m, 0.196, 0.220, curl, L, 0.016); gunman.crown(m, high, L, 0.32, 0.040); gunman.band(m, L, 0.024)
        if look != 'tailored':  # a feather stuck in the band
            bm = bmesh.new(); n = 9; rows = [[bm.verts.new((x * w, 0, t * 0.185)) for x in (-1, 0, 1)] for t, w in ((i / (n - 1), 0.024 * math.sin(math.pi * (0.10 + 0.86 * i / (n - 1))) ** 0.7) for i in range(n))]
            for v in bm.verts: v.co.y = 0.30 * v.co.z ** 1.0 * 0.6 + 1.6 * v.co.z ** 2
            for p, q in zip(rows, rows[1:]):
                for i in range(2): bm.faces.new((p[i], p[i + 1], q[i + 1], q[i]))
            m.add(bm, 'Cloth', L, at((0.094, 0.030, 0.062), (0, 14, 12)), smooth=60)
            m.tube([Vector((0.094, 0.030, 0.062)) + turn(0, 14, 12).to_3x3() @ Vector((0, 0.18 * t + 1.6 * t * t, t)) for t in (0.0, 0.05, 0.1, 0.15)], 0.003, 'Hair', D, seg=5)
    # The edge of the brim is bound
    e = tree(m, 'Leather')
    P = BUILD[look, who]; up = (P['head'] - 1) * 0.11  # a larger head is higher, too
    for b in m.bins.values(): b['v'] = [(v[0] * k, v[1] * k, v[2] * (0.5 + 0.5 * k) + up + (k - 1) * 0.0) for v in b['v']]
    return m
