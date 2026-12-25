"""The cat: one skin over 28 bones, and apart from it what isn't fur (eyes, nose, collar, whiskers). CatPose.cs moves the bones; it
knows them by name and takes where they are from the file.

Both players' cats are this one. So the fur carries no colours, only what CatsFur.shader makes some from:
    colour  r: how dark a stripe, g: how white, b: spare        alpha  how much light gets there
    uv      x: how long the hair is, y: how pink (ears, pads)
    uv2,3   where it is on the cat while it stands still, in metres, x y and z: the hairs grow by that, so they stay where they are
"""
from bench import *

# In the game's axes: x to the right, y up, z ahead. Name: (from, to, parent, how wide it reaches)
SIDE = {
    'UpperArm': ((0.040, 0.190, 0.108), (0.043, 0.118, 0.074), 'Chest', 0.030), 'Forearm': ((0.043, 0.118, 0.074), (0.041, 0.036, 0.098), 'UpperArm', 0.018), 'Paw': ((0.041, 0.036, 0.098), (0.041, 0.012, 0.128), 'Forearm', 0.018),
    'Thigh': ((0.043, 0.205, -0.132), (0.054, 0.130, -0.080), 'Hips', 0.040), 'Shin': ((0.054, 0.130, -0.080), (0.049, 0.064, -0.164), 'Thigh', 0.024), 'Foot': ((0.049, 0.064, -0.164), (0.047, 0.016, -0.142), 'Shin', 0.015), 'Toe': ((0.047, 0.016, -0.142), (0.047, 0.012, -0.108), 'Foot', 0.016),
    'Ear': ((0.031, 0.362, 0.206), (0.044, 0.410, 0.200), 'Head', 0.016),
}
BONES = {
    'Hips': ((0, 0.222, -0.135), (0, 0.232, -0.045), None, 0.062), 'Spine': ((0, 0.232, -0.045), (0, 0.228, 0.055), 'Hips', 0.060), 'Chest': ((0, 0.228, 0.055), (0, 0.250, 0.135), 'Spine', 0.060),
    'Neck': ((0, 0.250, 0.135), (0, 0.302, 0.190), 'Chest', 0.040), 'Head': ((0, 0.302, 0.190), (0, 0.330, 0.270), 'Neck', 0.052), 'Jaw': ((0, 0.300, 0.232), (0, 0.291, 0.276), 'Head', 0.010),
}
TAIL = [(0, 0.250, -0.172), (0, 0.246, -0.225), (0, 0.226, -0.276), (0, 0.206, -0.328), (0, 0.200, -0.382), (0, 0.212, -0.434), (0, 0.240, -0.478)]
for _i in range(6):
    BONES[f'Tail{_i + 1}'] = (TAIL[_i], TAIL[_i + 1], f'Tail{_i}' if _i else 'Hips', 0.018)
for _n, (_a, _b, _p, _r) in SIDE.items():
    for _s, _k in (('L', -1), ('R', 1)):
        BONES[_n + _s] = ((_a[0] * _k, *_a[1:]), (_b[0] * _k, *_b[1:]), _p + _s if _p in SIDE else _p, _r)
NAMES = list(BONES)


def flesh():
    """What's melted into the skin."""
    s = [((0, 0.226, -0.140), (0.052, 0.058, 0.062)), ((0, 0.219, -0.075), (0.052, 0.058, 0.070)), ((0, 0.212, 0.000), (0.053, 0.060, 0.075)), ((0, 0.210, 0.065), (0.055, 0.064, 0.066)), ((0, 0.218, 0.112), (0.047, 0.056, 0.048)),
         ((0, 0.236, 0.125), (0, 0.300, 0.196), 0.044, 0.038),
         # the head: skull, brow, cheeks, muzzle, chin
         ((0, 0.327, 0.215), (0.050, 0.046, 0.050)), ((0, 0.338, 0.232), (0.040, 0.030, 0.034)), ((-0.027, 0.310, 0.236), (0.026, 0.025, 0.026)), ((0.027, 0.310, 0.236), (0.026, 0.025, 0.026)),
         ((-0.0105, 0.305, 0.268), (0.0155, 0.0125, 0.0150)), ((0.0105, 0.305, 0.268), (0.0155, 0.0125, 0.0150)), ((0, 0.317, 0.262), (0.0115, 0.0110, 0.0200)), ((0, 0.2925, 0.262), (0.0125, 0.0080, 0.0110))]
    for k in (-1, 1):
        s += [((k * 0.034, 0.196, 0.108), (k * 0.042, 0.120, 0.076), 0.034, 0.0185), ((k * 0.042, 0.120, 0.076), (k * 0.041, 0.036, 0.098), 0.0185, 0.0140), ((k * 0.041, 0.034, 0.099), (k * 0.041, 0.015, 0.118), 0.0145, 0.0155), ((k * 0.041, 0.013, 0.122), (0.0185, 0.0125, 0.0190)),
              ((k * 0.034, 0.206, -0.128), (k * 0.050, 0.136, -0.086), 0.046, 0.0270), ((k * 0.052, 0.130, -0.084), (k * 0.049, 0.066, -0.162), 0.0250, 0.0125), ((k * 0.049, 0.064, -0.163), (k * 0.047, 0.018, -0.140), 0.0125, 0.0135), ((k * 0.047, 0.013, -0.122), (0.0175, 0.0120, 0.0220))]
        # toes
        for z0, x0 in ((0.137, 0.041), (-0.104, 0.047)):
            for j in (-1, 0, 1):
                s.append(((k * x0 + j * 0.0098, 0.0095, z0 - abs(j) * 0.004), (0.0062, 0.0078, 0.0085)))
    for i in range(6):
        s.append((TAIL[i], TAIL[i + 1], 0.0175 - 0.0010 * i, 0.0165 - 0.0010 * i))
    s.append((TAIL[6], (0.0095, 0.0105, 0.0125)))
    return s


def ear(k):
    """A shell, open to the front: points and faces, the hollow side marked."""
    base, tip = Vector((k * 0.0305, 0.352, 0.208)), Vector((k * 0.0425, 0.4035, 0.202))
    out = Vector((k * 0.52, 0.05, 0.85)).normalized()  # which way it's open
    up = (tip - base); long = up.length; up.normalize(); side = up.cross(out).normalized(); out = side.cross(up)
    vs, fs, pink = [], [], []
    n, m = 8, 6
    for layer, off in ((0, 0.0), (1, 0.0034)):
        for j in range(m + 1):
            t = j / m; w = 0.0245 * (1 - t ** 1.7) * (1 + 0.15 * t) + 0.0008
            for i in range(n + 1):
                a = (i / n - 0.5) * 2
                q = base + up * long * (t - 0.12 * abs(a) ** 2 * 0) + side * a * w - out * (0.0125 * (1 - a * a) * (1 - t * 0.7)) + out * (off * (1 - t) * (1 if layer else 0))
                vs.append(q); pink.append(1.0 if layer else 0.0)
    w = n + 1; half = (m + 1) * w
    for j in range(m):
        for i in range(n):
            a = j * w + i
            back = (a, a + 1, a + w + 1, a + w); front = tuple(half + q for q in reversed(back))
            fs += [back, front]
    for i in list(range(m)):  # close the two sides
        for e in (0, n):
            a, b = i * w + e, (i + 1) * w + e
            fs.append((a, b, b + half, a + half) if e else (b, a, a + half, b + half))
    return vs, fs, pink


def segment(p, a, b):
    """How far points are from a line, and where along it they are."""
    a, b = np.array(a), np.array(b); d = b - a
    t = np.clip((p - a) @ d / (d @ d), 0, 1)
    return np.linalg.norm(p - a - t[:, None] * d, axis=1), t


def weights(p):
    """Which bones carry which points, by how near they are; legs only get what's theirs."""
    w = np.zeros((len(p), len(NAMES)))
    for i, n in enumerate(NAMES):
        a, b, up, r = BONES[n]
        d, t = segment(p, a, b)
        k = np.exp(-((d / r) ** 2) * 1.15)
        x, y, z = p[:, 0], p[:, 1], p[:, 2]
        if n[-1] in 'LR' and n[:-1] in SIDE:
            s = -1 if n[-1] == 'L' else 1
            k *= np.clip((x * s + 0.004) / 0.012, 0, 1)
            if n[:-1] in ('UpperArm', 'Thigh'):
                k *= np.clip((0.235 - y) / 0.05, 0, 1) * np.clip((np.abs(x) - 0.008) / 0.026, 0, 1) * 1.6
        if n.startswith('Tail'): k *= np.clip((-0.168 - z) / 0.02, 0, 1) * 2
        if n in ('Hips', 'Spine', 'Chest'): k *= np.clip((y - 0.100) / 0.06, 0, 1) * np.where(z < -0.215, 0, 1)
        if n == 'Neck': k *= np.clip((z - 0.115) / 0.03, 0, 1)
        if n == 'Head': k = np.where((z > 0.205) & (y > 0.284), 6.0, k * np.clip((y - 0.275) / 0.03, 0, 1) * np.clip((z - 0.15) / 0.03, 0, 1))
        if n == 'Jaw': k = np.where((y < 0.2985) & (z > 0.246), 60.0 * np.clip((0.2985 - y) / 0.004, 0, 1) * np.clip((z - 0.246) / 0.012, 0, 1), 0)
        w[:, i] = k
    w[np.abs(p[:, 0]) > 1e9] = 0
    np.put_along_axis(w, np.argsort(-w, 1)[:, 4:], 0, 1)
    s = w.sum(1, keepdims=True)
    lost = s[:, 0] < 1e-5
    if lost.any():  # far from everything: the nearest bone
        d = np.stack([segment(p[lost], BONES[n][0], BONES[n][1])[0] / BONES[n][3] for n in NAMES], 1)
        w[lost] = 0; w[np.nonzero(lost)[0], d.argmin(1)] = 1; s = w.sum(1, keepdims=True)
    w /= s; w[w < 0.02] = 0; w /= w.sum(1, keepdims=True)
    return w


def pattern(q):
    """What the fur looks like at a spot: stripe, white, length, pink."""
    x, y, z = q
    n = rough((x * 1.0, y, z), 0.05, 3)
    ax = abs(x)
    stripe = 0.0
    if z < 0.17 and z > -0.2 and y > 0.10:  # bars down the flanks, and a dark back
        bar = math.sin((z * 1.0 + 0.10 * ax * (1 if z > -0.05 else -1) + 0.020 * n) * 2 * math.pi / 0.052)
        stripe = max(0, min(1, bar * 2.2 - 0.15)) * max(0, min(1, (y - 0.165) / 0.03)) * (0.85 if ax > 0.02 else 1)
        stripe = max(stripe, max(0, min(1, (0.016 - ax + 0.006 * n) / 0.006)) * max(0, min(1, (y - 0.24) / 0.01)))
    if z < -0.185:  # rings on the tail
        stripe = max(0, min(1, math.sin((z + 0.006 * n) * 2 * math.pi / 0.056) * 3.0))
        if z < -0.452: stripe = 1
    if y < 0.17 and (z > 0.03 or z < -0.04):  # and round the legs
        stripe = max(stripe, 0.8 * max(0, min(1, math.sin((y + 0.10 * (z if z > 0 else -z) + 0.004 * n) * 2 * math.pi / 0.036) * 2.4 - 0.5)) * max(0, min(1, (y - 0.045) / 0.02)))
    if z > 0.185 and y > 0.285:  # an M on its forehead, a line from each eye
        if y > 0.345: stripe = max(0, min(1, (math.cos(ax * 2 * math.pi / 0.0165 + (z - 0.2) * 14) * 2.2 - 0.6))) * max(0, min(1, (0.262 - z) / 0.012 + 0.4))
        if ax > 0.034 and 0.305 < y < 0.330: stripe = max(0, min(1, math.cos((y - 0.317 + (ax - 0.034) * 0.3) * 2 * math.pi / 0.0135) * 2.4 - 0.7))
    white = 0.0
    white = max(white, max(0, min(1, (0.296 - y + 0.004 * n) / 0.010)) * max(0, min(1, (z - 0.105) / 0.03)) * max(0, min(1, (0.034 - ax + 0.012 * n) / 0.012)))  # chin, throat and bib
    if z > 0.246 and y < 0.3165: white = max(white, max(0, min(1, (z - 0.246) / 0.010)))
    white = max(white, max(0, min(1, (0.172 - y + 0.01 * n) / 0.012)) * max(0, min(1, (0.030 - ax) / 0.012)) * (1 if -0.15 < z < 0.16 else 0))  # belly
    white = max(white, max(0, min(1, (0.040 - y + 0.008 * n) / 0.008)))  # socks
    long = 0.75
    if y < 0.12: long = 0.42 + 0.33 * max(0, (y - 0.04) / 0.08)
    if y < 0.04: long = 0.30
    if z > 0.185 and y > 0.285: long = 0.46
    if z > 0.235 and y > 0.285: long = 0.24
    if z > 0.262 and y > 0.285: long = 0.10
    if 0.16 < z < 0.245 and y > 0.285 and ax > 0.036 and y < 0.33: long = 0.95  # cheeks
    if 0.09 < z < 0.19 and 0.17 < y < 0.285: long = 1.0  # bib
    if z < -0.185: long = 0.85
    if 0.12 < z < 0.21 and y > 0.215:  # flat under the collar
        off = abs((y - 0.268) * 0.76 + (z - 0.160) * 0.65)
        long *= min(1, 0.12 + max(0, off - 0.006) / 0.014)
    if y < 0.19 and ax < 0.04 and -0.14 < z < 0.1: long = 1.0
    return stripe, white, long, 0.0


EYE_AT, EYE_R = (0.0203, 0.3240, 0.2468), 0.0148


def skin():
    """The furry part, as a Blender mesh with everything CatsFur.shader wants."""
    me = kit.melt([(G(*s[0]), G(*s[1]), s[2], s[3]) if len(s) == 4 else (G(*s[0]), (s[1][0], s[1][2], s[1][1])) for s in flesh()], 0.0034, 5, 7600)
    v = [Vector(q.co) for q in me.vertices]; f = [tuple(q.vertices) for q in me.polygons]
    pts = [Vector((-q.x, q.z, -q.y)) for q in v]  # back into the game's axes
    # Hollows for the eyes, so that they lie in the face and not on it.
    for q in pts:
        for k in (-1, 1):
            d = q - Vector((EYE_AT[0] * k, EYE_AT[1], EYE_AT[2])); r = EYE_R * 1.12
            front = Vector((k * 0.30, 0.06, 1)).normalized()
            if d.length < r * 1.12 and d.dot(front) > -0.001:
                flat = d - front * d.dot(front)
                if flat.length < r: q -= front * max(0, d.dot(front) - 0.0008) * min(1, (r - flat.length) / (r * 0.18))
    faces = [f_ for f_ in f]
    pink = [0.0] * len(pts)
    bone_of = [None] * len(pts)
    for k in (-1, 1):
        ev, ef, ep = ear(k); base = len(pts)
        pts += ev; pink += ep; bone_of += [('EarL' if k < 0 else 'EarR', min(1.0, max(0.0, (q.y - 0.352) / 0.016))) for q in ev]
        faces += [tuple(i + base for i in q) for q in ef]
    arr = np.array([tuple(q) for q in pts])
    w = weights(arr)
    for i, b in enumerate(bone_of):
        if b:
            w[i] = 0; w[i, NAMES.index(b[0])] = b[1]; w[i, NAMES.index('Head')] = 1 - b[1]
    # Blender's faces run the other way round from the game's: G() mirrors nothing here, the melted ones are right already.
    look = [pattern(q) for q in arr]
    look = [(s if b is None else (0.55 if pk == 0 else 0), wh if b is None else 0.0, L if b is None else (0.30 if pk == 0 else 0.55), pk) for (s, wh, L, _), pk, b in zip(look, pink, bone_of)]
    me2 = bpy.data.meshes.new('Fur'); me2.from_pydata([G(*q) for q in arr], [], faces); me2.update()
    bm = bmesh.new(); bm.from_mesh(me2); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me2); bm.free()
    return me2, arr, w, look


def shade(me, others=()):
    """How much light gets to each corner."""
    vs = [tuple(v.co) for v in me.vertices]; fs = [tuple(p.vertices) for p in me.polygons]
    tree = BVHTree.FromPolygons(vs, fs)
    rnd = np.random.RandomState(4); ways = rnd.normal(size=(40, 3)); ways /= np.linalg.norm(ways, axis=1)[:, None]; ways = [Vector(q) for q in ways]
    out = []
    for v in me.vertices:
        lost = total = 0.0
        for d in ways:
            k = d.dot(v.normal)
            if k < 0: d, k = -d, -k
            total += k; hit = tree.ray_cast(v.co + v.normal * 0.004, d, 0.12)
            if hit[0] is not None: lost += k * (1 - hit[3] / 0.12) ** 0.7
        out.append(max(0.2, 1 - 0.95 * lost / total))
    return out


def layers(me, corner):
    """corner(i): colour with alpha, uv, uv2, uv3 of vertex i."""
    ca = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER'); ls = [me.uv_layers.new(name=n) for n in ('UVMap', 'Kind', 'More')]
    vals = {}
    for l in me.loops:
        i = l.vertex_index
        if i not in vals: vals[i] = corner(i)
        c, a, b, d = vals[i]
        ca.data[l.index].color_srgb = c
        for lay, q in zip(ls, (a, b, d)): lay.data[l.index].uv = q


def rest():
    """Eyes, nose, collar with its bell, whiskers, claws... each hung on one bone (or two)."""
    p = Piece('Bits'); p.part = 'Bits'
    on = {}
    def hang(bone, make):
        start = {k: len(b['v']) for k, b in p.bins.items()}
        make()
        for k, b in p.bins.items(): on.setdefault(k, []).extend([bone] * (len(b['v']) - start.get(k, 0)))
    def face():
        p.soft([((0, 0.3105, 0.2835), (0.0058, 0.0040, 0.0036)), ((0, 0.3070, 0.2825), (0.0032, 0.0036, 0.0030))], 'Skin', '#d98a80', voxel=0.0009, faces=160, smooth=3, gloss=0.75)
        for k in (-1, 1):
            p.tube([G(0, 0.3045, 0.2842), G(k * 0.0030, 0.2992, 0.2832), G(k * 0.0088, 0.2982, 0.2795), G(k * 0.0145, 0.3005, 0.2740)], [0.0006, 0.0009, 0.0008, 0.0004], 'Plain', '#4a2c2a', seg=5, smooth_path=3)
            for j, (up, out, long) in enumerate(((0.20, 0.10, 0.060), (0.05, 0.02, 0.066), (-0.12, 0.05, 0.060), (-0.28, 0.12, 0.048))):
                a = Vector((k * (0.0150 + 0.001 * j), 0.3085 - 0.0028 * j, 0.2745)); w = Vector((k, up, -0.10 - out)).normalized()
                pts = [a + w * long * t + Vector((0, -0.010 * t * t, -0.006 * t * t)) for t in (0, 0.33, 0.66, 1)]
                p.tube([G(*q) for q in pts], [0.00042, 0.00036, 0.00025, 0.00010], 'Plain', '#f3efe6', seg=3, caps=False)
        for k in (-1, 1):
            for j in range(2):
                a = Vector((k * (0.018 + 0.006 * j), 0.3435, 0.2540)); p.tube([G(*a), G(*(a + Vector((k * 0.006, 0.022, 0.004)))), G(*(a + Vector((k * 0.014, 0.036, -0.004))))], [0.0004, 0.0003, 0.0001], 'Plain', '#f3efe6', seg=3, caps=False)
    hang('Head', face)
    for k in (-1, 1):
        def eye(k=k):
            c = Vector((EYE_AT[0] * k, EYE_AT[1], EYE_AT[2])); front = Vector((k * 0.30, 0.06, 1)).normalized(); right = Vector((0, 1, 0)).cross(front).normalized(); up = front.cross(right)
            vs, uvs, fs = [], [], []
            n, m = 18, 7
            for j in range(m + 1):
                a = j / m * 1.35
                for i in range(n):
                    b = 6.283185 * i / n; d = right * (math.sin(a) * math.cos(b)) + up * (math.sin(a) * math.sin(b)) + front * math.cos(a)
                    vs.append(G(*(c + d * EYE_R))); uvs.append((math.sin(a) * math.cos(b) * k, math.sin(a) * math.sin(b)))
            for j in range(m):
                for i in range(n):
                    a, b = j * n + i, j * n + (i + 1) % n
                    fs.append((a, a + n, b + n, b))
            bm = bmesh.new(); q = [bm.verts.new(v) for v in vs]
            for f in fs: bm.faces.new([q[i] for i in f])
            bmesh.ops.remove_doubles(bm, verts=bm.verts[:n], dist=1e-6); bm.free()
            p.mesh(vs, fs, 'Eye', '#ffffff', uvs=uvs, smooth=180)
        hang('Head', eye)
    def lid():  # the rims of the eyes
        for k in (-1, 1):
            c = Vector((EYE_AT[0] * k, EYE_AT[1], EYE_AT[2])); front = Vector((k * 0.30, 0.06, 1)).normalized(); right = Vector((0, 1, 0)).cross(front).normalized(); up = front.cross(right)
            pts = []
            for i in range(20):
                b = 6.283185 * i / 20; r = EYE_R * (0.80 + 0.05 * abs(math.cos(b))); slant = 0.045 * k * math.cos(b)
                pts.append(G(*(c + right * r * math.cos(b) * 1.04 + up * r * (math.sin(b) * 0.93 + slant) + front * EYE_R * 0.56)))
            p.tube(pts + pts[:1], 0.0011, 'Plain', '#2a1c1a', seg=5, caps=False, gloss=0.5)
    hang('Head', lid)
    def collar():
        a = Vector((0, 0.268, 0.160)); up = Vector((0, 0.72, 0.62)).normalized(); side = Vector((1, 0, 0)); fr = side.cross(up)
        ring = [a + side * math.cos(t) * 0.0432 + fr * math.sin(t) * 0.0455 for t in (6.283185 * i / 30 for i in range(31))]
        p.tube([G(*q) for q in ring], 0.0052, 'Team', '#ffffff', seg=8, caps=False, flat=0.6)
        q = a - fr * 0.0 + (fr if fr.z > 0 else -fr) * 0.0505 + Vector((0, -0.0075, 0.002))
        p.ball(G(*q), 0.0088, 'Metal', '#e8c050', seg=14, gloss=0.9); p.ring(G(*q), 0.0090, 0.0011, 'Metal', '#c79a34', seg=18, sides=5, gloss=0.9); p.cyl(G(q.x, q.y + 0.0098, q.z - 0.002), 0.0022, 0.004, 'Metal', '#c79a34', seg=8)
        p.box(G(q.x, q.y - 0.0045, q.z + 0.0078), (0.0070, 0.0016, 0.0014), 'Plain', '#2a2014')
    hang('Neck', collar)
    return p, on


def cat():
    me, pts, w, look = skin()
    light = shade(me)
    layers(me, lambda i: ((look[i][0], look[i][1], 0.5, light[i]), (look[i][2], look[i][3]), (pts[i][0], pts[i][1]), (pts[i][2], 0.0)))
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.materials.append(material('Fur'))
    fur = bpy.data.objects.new('Fur', me); bpy.context.scene.collection.objects.link(fur)
    p, on = rest()
    p.bake(rays=16, reach=0.05, strong=0.5, floor=0.4)
    order = [b for (part, mat), _ in sorted(p.bins.items()) for b in on[(part, mat)]]
    bits = p.objects(parent=False)[1][0]
    assert len(order) == len(bits.data.vertices), (len(order), len(bits.data.vertices))
    arm = bpy.data.armatures.new('CatBones'); rig = bpy.data.objects.new('Cat', arm); bpy.context.scene.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    for n, (a, b, up, r) in BONES.items():
        e = arm.edit_bones.new(n); e.head, e.tail = G(*a), G(*b)
        if up: e.parent = arm.edit_bones[up]
    bpy.ops.object.mode_set(mode='OBJECT')
    for ob in (fur, bits):
        ob.parent = rig
        for i, n in enumerate(NAMES):
            g = ob.vertex_groups.new(name=n)
            if ob is fur:
                for v in np.nonzero(w[:, i] > 0)[0]: g.add([int(v)], float(w[v, i]), 'REPLACE')
            else:
                g.add([k for k, b in enumerate(order) if b == n], 1.0, 'REPLACE')
        ob.modifiers.new('Armature', 'ARMATURE').object = rig
    return rig, fur, bits


COATS = {'ginger': ('#e08a3c', '#b0561f', '#f6ead8'), 'smoke': ('#8e98a6', '#5f6876', '#e9ecef')}


def dressed(fur, coat):
    """For pictures: the pattern turned into colours, and hair on it."""
    a, b, c = (kit.rgb(q) for q in COATS[coat]); ca = fur.data.color_attributes['Col'].data; uv = fur.data.uv_layers['UVMap'].data
    for i in range(len(ca)):
        s, w, _, l = ca[i].color_srgb
        q = mix(mix(a, b, s), c, w); q = mix(q, '#e2a596', uv[i].uv[1] * 0.8); ca[i].color_srgb = (*q, l)


if __name__ == '__main__':
    kit.clear()
    rig, fur, bits = cat()
    print('Fur', sum(len(p.vertices) - 2 for p in fur.data.polygons), 'triangles, bits', sum(len(p.vertices) - 2 for p in bits.data.polygons))
    kit.export('Cat', [rig, fur, bits]); print(round(os.path.getsize(os.path.join(OUT, 'Cat.fbx')) / 1e6, 2), 'MB')
    if 'see' in sys.argv:
        bits.data.materials.clear()
        dressed(fur, 'ginger')
        # the bits in their own materials
        q, _ = rest(); q.bake(rays=8, reach=0.05, strong=0.5, floor=0.4); shown = q.objects(parent=False, show=True)[1]; bits.hide_render = True
        for n, v, t, far in (('cat1', (0.75, -1, 0.35), None, 0.95), ('cat2', (0.25, -1, 0.10), G(0, 0.32, 0.23), 0.42), ('cat3', (1, 0.25, 0.25), None, 0.95), ('cat4', (0.5, 1, 0.55), None, 0.95)):
            kit.picture(os.path.join(WORK, n + '.png'), [fur] + shown, size=(720, 560), view=v, samples=10, target=t, far=far, lens=60, world=0.9)
