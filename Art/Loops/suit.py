"""The suit both players wear: soft shapes that melt into each other, made once and bent in the game (Loops/Figure.cs has the bones),
and the loose pencil lines that are left of whoever is from long ago (Pencil.bytes).   python3 suit.py

Suit: colour says what it is made of (red: cloth in their colour, green: white, blue: the visor, none: dark), its alpha how much of the
second bone; uv2 which two bones; uv where the number goes. Pencil: each stroke has a number of points, two bones, a thickness and a
number of its own; each point where it is, which way the line runs, how far along that is, and how much of the second bone.
"""
import re
from base import *
from skimage.measure import marching_cubes

_cs = open(os.path.join(HERE, '..', '..', 'Assets', 'Scripts', 'Scenarios', 'Loops', 'Figure.cs'), encoding='utf-8').read()
REST = [V(*[float(x.strip().rstrip('f')) for x in m.split(',')]) for m in re.findall(r'new Vector3\(([^)]*)\),\s+// ', _cs)]
HIPS, CHEST, HEAD, ARML, FOREL, HANDL, ARMR, FORER, HANDR, THIGHL, SHINL, FOOTL, THIGHR, SHINR, FOOTR = range(15)
assert len(REST) == 15
CLOTH, WHITE, VISOR, DARK, DEEP = (1, 0, 0), (0, 1, 0), (0, 0, 1), (0, 0, 0), (.62, 0, 0)


def cone(P, a, b, ra, rb): ba = b - a; t = np.clip(((P - a) @ ba) / max(1e-9, ba @ ba), 0, 1); return np.linalg.norm(P - a - t[..., None] * ba, axis=-1) - (ra + (rb - ra) * t)
def ball(P, c, r): q = P - c; r = np.broadcast_to(np.array(r, float), 3); k = np.linalg.norm(q / r, axis=-1); return (k - 1) * r[0] if r.min() == r.max() else k * (k - 1) / np.maximum(1e-6, np.linalg.norm(q / (r * r), axis=-1))
def slab(P, c, half, r=.03, F=None): q = P - c; q = np.abs(q if F is None else q @ F) - (np.array(half) - r); return np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(-1), 0) - r


def melt(ds, k):
    o = ds[0]
    for d in ds[1:]: h = np.clip(.5 + .5 * (d - o) / k, 0, 1); o = d + (o - d) * h - k * h * (1 - h)
    return o


def carve(fn, lo, hi, step=.011):
    lo, hi = np.array(lo, float), np.array(hi, float); n = np.ceil((hi - lo) / step).astype(int); ax = [lo[i] + np.arange(n[i]) * step for i in range(3)]
    v, f, _, _ = marching_cubes(fn(np.stack(np.meshgrid(*ax, indexing='ij'), -1)), 0, spacing=(step,) * 3); v = v + lo
    a = v[f[:, 1]] - v[f[:, 0]]; b = v[f[:, 2]] - v[f[:, 0]]; m = v[f].mean(1); n_ = np.cross(a, b)
    if (n_ * (m - v.mean(0))).sum() < 0: f = f[:, ::-1]
    return v, f


def fewer(v, f, n):
    """The same with about so many triangles, and how it looks where it's smooth."""
    me = bpy.data.meshes.new('t'); me.from_pydata(v.tolist(), [], f.tolist()); o = bpy.data.objects.new('t', me); bpy.context.collection.objects.link(o)
    d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, n / len(f)); d.use_symmetry = False; me2 = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
    v = np.array([x.co[:] for x in me2.vertices]); f = np.array([p.vertices[:] for p in me2.polygons]); return v, f


def smooth(v, f, fn, e=.006):
    """Normals from the shape itself."""
    n = np.stack([fn(v + np.eye(3)[i] * e) - fn(v - np.eye(3)[i] * e) for i in range(3)], -1); return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)


SEGMENTS = {HIPS: (REST[HIPS] - (0, .06, 0), REST[CHEST] - (0, .05, 0), .13), CHEST: (REST[CHEST] + (0, .05, 0), REST[HEAD] - (0, .02, 0), .15), HEAD: (REST[HEAD] + (0, .10, 0), REST[HEAD] + (0, .30, 0), .15)}
for a in (ARML, ARMR, THIGHL, THIGHR): SEGMENTS[a] = (REST[a], REST[a + 1], .06); SEGMENTS[a + 1] = (REST[a + 1], REST[a + 2], .05); SEGMENTS[a + 2] = (REST[a + 2], REST[a + 2] + (REST[a + 2] - REST[a + 1]) / np.linalg.norm(REST[a + 2] - REST[a + 1]) * .08, .05)
CHAINS = [(HIPS, CHEST), (CHEST, HEAD), (CHEST, ARML), (ARML, FOREL), (FOREL, HANDL), (CHEST, ARMR), (ARMR, FORER), (FORER, HANDR), (HIPS, THIGHL), (THIGHL, SHINL), (SHINL, FOOTL), (HIPS, THIGHR), (THIGHR, SHINR), (SHINR, FOOTR)]
SOFT = {(HIPS, CHEST): .10, (CHEST, ARML): .05, (CHEST, ARMR): .05, (HIPS, THIGHL): .07, (HIPS, THIGHR): .07}


def hold(v, only=None):
    """Which two bones move each corner, and how much of it is the second's."""
    if only is not None: return np.tile([only, only], (len(v), 1)), np.zeros(len(v))
    ds = np.stack([cone(v, *SEGMENTS[b][:2], SEGMENTS[b][2], SEGMENTS[b][2]) for b in range(15)], 1); two = np.zeros((len(v), 2), int); w = np.zeros(len(v)); near = ds.argmin(1)
    for i in range(len(v)):
        a = near[i]; best = None
        for x, y in CHAINS:
            if a in (x, y):
                o = y if a == x else x
                if best is None or ds[i, o] < ds[i, best]: best = o
        k = SOFT.get((min(a, best), max(a, best)), .045); share = np.clip(.5 - (ds[i, best] - ds[i, a]) / (2 * k), 0, .5); two[i] = a, best; w[i] = share * share * (3 - 4 * share) if share < .5 else .5
    return two, w


def pieces():
    """(shape, from, to, how many triangles, what it's made of, one bone or None, what's the matter with it)"""
    R = REST; out = []; J = lambda *n: [R[i] for i in n]
    def body(P):
        # The legs get thin inside the boots, or they'd stick out when the ankle bends
        d = [cone(P, R[HIPS] - (0, .02, 0), R[CHEST] + (0, .06, 0), .125, .128), ball(P, R[CHEST] + (0, .17, 0), (.168, .165, .118)), cone(P, R[HEAD] - (0, .05, 0), R[HEAD] + (0, .05, 0), .078, .064)]
        for a, b, c, r in ((THIGHL, SHINL, FOOTL, (.100, .074, .038)), (THIGHR, SHINR, FOOTR, (.100, .074, .038)), (ARML, FOREL, HANDL, (.071, .057, .047)), (ARMR, FORER, HANDR, (.071, .057, .047))): d += [cone(P, R[a], R[b], r[0], r[1]), cone(P, R[b], R[c], r[1], r[2])]
        return melt(d, .05)
    out.append((body, (-.68, .05, -.20), (.68, 1.52, .20), 2900, CLOTH, None))
    for s, ft, sh, ha, fo in ((-1, FOOTL, SHINL, HANDL, FOREL), (1, FOOTR, SHINR, HANDR, FORER)):
        up = (R[sh] - R[ft]) / np.linalg.norm(R[sh] - R[ft]); f = R[ft] + V(s * .008, 0, 0)
        boot = lambda P, f=f, up=up: melt([cone(P, f + up * .15, f + up * .02, .078, .068), cone(P, f + V(0, -.034, -.03), f + V(s * .012, -.036, .115), .057, .050), slab(P, f + V(s * .006, -.071, .045), (.055, .018, .122), .017)], .028)
        out.append((boot, f - (.14, .12, .16), f + (.14, .30, .24), 520, WHITE, 'foot'))
        w = R[ha]; d = (w - R[fo]) / np.linalg.norm(w - R[fo]); n = V(0, 0, 1); side = np.cross(d, n)
        glove = lambda P, w=w, d=d, n=n, s=s: melt([cone(P, w - d * .035, w + d * .01, .060, .051), cone(P, w + d * .015, w + d * .075, .050, .046), cone(P, w + d * .03 + n * .03, w + d * .055 + n * .068, .023, .020)], .022)
        out.append((glove, w - .16, w + .16, 380, WHITE, ha))
        ring = lambda P, w=w, d=d: np.maximum(np.maximum(cone(P, w - d * .2, w + d * .2, .068, .068), np.abs((P - w) @ d + .046) - .016) , -1) ; out.append((ring, w - .16, w + .16, 150, DARK, ha))
    c = R[HEAD] + V(0, .22, 0); r = .178; q = c + V(0, -.004, .022); cut = lambda P, g=0: slab(P, c + V(0, .012, r), (.130 + g, .098 + g, r * .95), .078)
    out.append((lambda P: np.maximum(melt([ball(P, c, r), cone(P, R[HEAD] + V(0, .025, 0), R[HEAD] + V(0, .05, 0), .125, .125)], .04), -np.maximum(ball(P, q, r * .972), cut(P))), c - .27, c + .24, 1150, WHITE, HEAD))
    out.append((lambda P: np.maximum(ball(P, q, r * .958), cut(P, .010)), c - .2, c + .24, 420, VISOR, HEAD))
    out.append((lambda P: np.maximum(cone(P, R[HEAD] + V(0, .012, 0), R[HEAD] + V(0, .034, 0), .128, .128), np.abs(P[..., 1] - R[HEAD][1] - .020) - .020), R[HEAD] - .18, R[HEAD] + .18, 260, DARK, HEAD))
    for s in (-1, 1): out.append((lambda P, s=s: slab(P, c + V(s * r * .97, -.01, 0), (.022, .046, .046), .018), c + V(s * r, 0, 0) - .08, c + V(s * r, 0, 0) + .08, 120, CLOTH, HEAD))
    b = R[CHEST] + V(0, .165, -.176)
    out.append((lambda P: slab(P, b, (.156, .205, .080), .040), b - .25, b + .25, 420, WHITE, CHEST))
    out.append((lambda P: slab(P, b + V(0, -.205, .02), (.130, .030, .062), .022), b - .3, b + .25, 160, DARK, CHEST))
    out.append((lambda P: slab(P, R[CHEST] + V(0, .125, .125), (.075, .058, .030), .014), R[CHEST] + V(-.12, 0, .05), R[CHEST] + V(.12, .24, .2), 180, WHITE, CHEST))
    out.append((lambda P: np.maximum(np.abs(P[..., 1] - R[HIPS][1] - .055) - .020, np.maximum(cone(P, R[HIPS], R[HIPS] + V(0, .2, 0), .139, .139), -cone(P, R[HIPS], R[HIPS] + V(0, .2, 0), .10, .10))), R[HIPS] - .2, R[HIPS] + .2, 320, DARK, HIPS))
    for s in (-1, 1):
        x = s * .105; strap = lambda P, x=x: np.minimum.reduce([slab(P, R[CHEST] + V(x, .14, .110), (.020, .13, .016), .010)]); out.append((strap, R[CHEST] + V(x - .06, -.05, .04), R[CHEST] + V(x + .06, .32, .18), 90, DARK, CHEST))
    return out


def suit():
    p, n, c, uv, uv2 = [], [], [], [], []; back = REST[CHEST] + V(0, .165, 0)
    for fn, lo, hi, tris, made, bone in pieces():
        v, f = carve(fn, lo, hi, .011 if tris > 400 else .008); v, f = fewer(v, f, tris); m = smooth(v, f, fn)
        if bone == 'foot': ft = FOOTL if v[:, 0].mean() < 0 else FOOTR; two, w = np.tile([ft, ft - 1], (len(v), 1)), np.clip((v[:, 1] - REST[ft][1] - .02) / .10, 0, 1)
        else: two, w = hold(v, bone)
        deep = made == CLOTH and bone is None
        for t in f:
            fnn = np.cross(v[t[1]] - v[t[0]], v[t[2]] - v[t[0]])
            if fnn @ m[t].sum(0) < 0: t = t[::-1]
            # Two bones have to be the same three times over, or a triangle would be torn between them: each corner says its own
            for i in t:
                p.append(v[i]); n.append(m[i]); c.append((*made, w[i])); uv2.append(((two[i][0] + .5) / 32, (two[i][1] + .5) / 32)); pack = made == WHITE and bone == CHEST and v[i][2] < 0
                uv.append(((v[i][0]) / .22 + .5, (v[i][1] - back[1]) / .293 + .5) if pack else (-3, -3))
    print('Suit', len(p) // 3, 'triangles'); return put('Suit', p, n, uv, c, uv2)


def pencil():
    """How somebody would begin to draw it: a ball with a cross for the head, boxes for the trunk, sticks and rings, everything twice, and none of it ends where it should."""
    r = np.random.default_rng(3); strokes = []; R = REST
    def stroke(pts, bones, wide=1.0): strokes.append((np.array(pts, float), bones, wide))
    ring = lambda c, a, b, n=22, over=.35, k=0: [c + V(a) * math.cos(t) + V(b) * math.sin(t) for t in np.linspace(k, k + 2 * math.pi + over, n)]
    c = R[HEAD] + V(0, .22, 0)
    for i in range(3): e = r.normal(0, .007, 3); q = .178 * r.uniform(.97, 1.05); k = r.uniform(0, 6); stroke(ring(c + e, (q, 0, 0), (0, q, 0), k=k), HEAD, 1.2 - .3 * i); stroke(ring(c + e, (0, 0, q), (0, q, 0), k=k), HEAD, 1.2 - .3 * i); i < 2 and stroke(ring(c + e, (q, 0, 0), (0, 0, q), k=k), HEAD, .8)
    lines = [(HIPS, R[HIPS] - (0, .05, 0), CHEST, R[HEAD] + (0, .06, 0))]
    for a in (ARML, ARMR, THIGHL, THIGHR): lines += [(a, R[a], a, R[a + 1]), (a + 1, R[a + 1], a + 1, R[a + 2])]
    for b0, a, b1, b in lines:
        d = b - a
        for i in range(2): e = r.normal(0, .010, (2, 3)); a2, b2 = a - d * r.uniform(.04, .16) + e[0], b + d * r.uniform(.04, .16) + e[1]; m = (a2 + b2) / 2 + r.normal(0, .012, 3); stroke([a2 * (1 - t) ** 2 + m * 2 * t * (1 - t) + b2 * t * t for t in np.linspace(0, 1, 7)], (b0, b1), 1.0 - .3 * i)
    # Outlines of the limbs, either side
    for a, ra, rb in ((ARML, .068, .055), (FOREL, .055, .050), (ARMR, .068, .055), (FORER, .055, .050), (THIGHL, .098, .074), (SHINL, .074, .066), (THIGHR, .098, .074), (SHINR, .074, .066)):
        x, y = R[a], R[a + 1]; d = (y - x) / np.linalg.norm(y - x)
        for u in (V(0, 0, 1), np.cross(d, V(0, 0, 1))):
            for s in (-1, 1): e = r.normal(0, .008, (2, 3)); stroke([x + (y - x) * t + u * s * (ra + (rb - ra) * t) * (1 + .15 * math.sin(t * 3.1)) + e[0] * (1 - t) + e[1] * t for t in np.linspace(-.08, 1.08, 6)], a, .75)
        stroke(ring(y, np.cross(d, V(0, 0, 1)) * rb * 1.05, V(0, 0, 1) * rb * 1.05, 12, k=r.uniform(0, 6)), a, .7)
    for y, a, b, bone in ((R[HIPS][1], .145, .12, HIPS), (R[CHEST][1] + .02, .13, .11, CHEST), (R[CHEST][1] + .24, .17, .115, CHEST)):
        for i in range(2): stroke(ring(V(0, y, 0) + r.normal(0, .008, 3), (a, 0, 0), (0, 0, b), 18, k=r.uniform(0, 6)), bone, .8)
    for s in (-1, 1): stroke([V(s * .17, R[CHEST][1] + .27, 0), V(s * .165, R[CHEST][1] + .12, .02), V(s * .13, R[CHEST][1], .0), V(s * .14, R[HIPS][1] - .02, 0)], (HIPS, CHEST), .9)
    b = R[CHEST] + V(0, .165, -.176)
    for z in (-.08, .07):
        q = [b + V(x * .156, y * .205, z) for x, y in ((-1, -1), (-1, 1), (1, 1), (1, -1))]
        for i in range(4): d = q[(i + 1) % 4] - q[i]; stroke([q[i] - d * r.uniform(.03, .14), q[i] + d * .5 + r.normal(0, .006, 3), q[(i + 1) % 4] + d * r.uniform(.03, .14)], CHEST, .9)
    for ft in (FOOTL, FOOTR): f = R[ft]; q = [f + V(0, .02, -.05), f + V(0, -.085, -.05), f + V(0, -.085, .165), f + V(0, .0, .06)]; [stroke([q[i], (q[i] + q[(i + 1) % 4]) / 2 + r.normal(0, .005, 3), q[(i + 1) % 4]], ft, .9) for i in range(4)]
    for ha in (HANDL, HANDR): d = (R[ha] - R[ha - 1]); d /= np.linalg.norm(d); stroke(ring(R[ha] + d * .045, d * .062, V(0, 0, 1) * .052, 12), ha, .9)
    # Guide lines, right through
    stroke([c + V(0, .34, 0), R[CHEST], R[HIPS] - V(0, .02, 0)], (CHEST, CHEST), .55); stroke([c + V(-.30, .02, .02), c + V(.30, -.02, .02)], HEAD, .55); stroke([R[ARML] + V(-.12, .02, 0), R[ARMR] + V(.12, -.01, 0)], CHEST, .55); stroke([R[THIGHL] + V(-.16, .02, 0), R[THIGHR] + V(.16, .03, 0)], HIPS, .55)
    out = []
    for j, (pts, bones, wide) in enumerate(strokes):
        b0, b1 = bones if isinstance(bones, tuple) else (bones, bones); seed = (j * .618034) % 1; m = len(pts); along = np.r_[0, np.cumsum(np.linalg.norm(np.diff(pts, axis=0), axis=1))]; along /= along[-1]
        tan = np.gradient(pts, axis=0); tan /= np.maximum(np.linalg.norm(tan, axis=1, keepdims=True), 1e-9)
        w = np.clip((pts[:, 1] - REST[HIPS][1]) / .2, 0, 1) if (b0, b1) == (HIPS, CHEST) else np.zeros(m)
        out.append(struct.pack('<4B2f', m, b0, b1, 0, wide, seed) + b''.join(struct.pack('<8f', *pts[i], *tan[i], along[i], w[i]) for i in range(m)))
    with open(os.path.join(OUT, 'Pencil.bytes'), 'wb') as f: f.write(struct.pack('<i', len(out)) + b''.join(out))
    print('Pencil', len(out), 'strokes')


if __name__ == '__main__': begin(); suit(); pencil(); export('Suit')
