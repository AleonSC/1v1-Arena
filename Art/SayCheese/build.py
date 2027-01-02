"""Makes Resources/SayCheese/World.bytes, Signs.png and Floor.png: the hall as it looks from the balcony, everybody who can be in it, and where they can stand.

python3 build.py          everything, in about three minutes
python3 build.py people   only the people, with the hall as it was
"""
import ctypes, gzip, math, multiprocessing, os, random, struct, sys, time
import numpy as np
from PIL import Image
from scipy.spatial import cKDTree
import fast_simplification, meshoptimizer, trimesh
import arms, folk, hall
from folk import *

OUT = os.path.join(folk.HERE, '..', '..', 'Assets', 'Resources', 'SayCheese')
EYE = np.array([0, 0, hall.EYE])
WIDE, LOW, HIGH, STEP = 78.0, -62.0, 22.0, .15  # the panorama of how far one can see: degrees to each side, down, up, and per pixel
LEVELS = (99999, 1700, 480, 96)  # near, further, far, furthest: triangles for somebody

facing = lambda t: (lambda n: n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9))(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]))


def fewer(p, n, agg=4):
    """The same with about n triangles, for things in the distance. Each takes its colour from the nearest one it had."""
    if len(p.f) <= n: return p
    v, inv = np.unique(np.round(p.v, 5), axis=0, return_inverse=True); f = inv.ravel()[p.f]; ok = (f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])
    v2, f2 = fast_simplification.simplify(v.astype(np.float32), f[ok].astype(np.int32), target_count=min(int(n), int(ok.sum()) - 1), agg=agg)
    if len(f2) < 4: return p
    size_ = max(np.ptp(p.v, 0).max(), .01); a, b = p.v[p.f], v2.astype(float)[f2]
    near = cKDTree(np.c_[a.mean(1), facing(a) * size_ * .08]).query(np.c_[b.mean(1), facing(b) * size_ * .08])[1]
    q = Part(v2, f2, p.c[near], p.m[near], p.s[near]); q.k = p.k[near] if hasattr(p, 'k') else None; return q


from meshoptimizer._loader import lib
SIMPLER = lib.meshopt_simplifyWithAttributes; SIMPLER.restype = ctypes.c_size_t; ptr = lambda a: a.ctypes.data_as(ctypes.c_void_p)

def careful(t, n, c, k, s, much, loose):
    """Triangles (corners, normals, colour, kind, whether it's rounded) down to about so many, without letting one colour run into the next."""
    if len(t) <= much: return t, n, c, k, s
    ks = np.repeat(k, 3); cs = np.repeat(c, 3, 0); sm = np.repeat(s, 3); rows = np.c_[np.round(t.reshape(-1, 3), 4), np.round(cs, 3), ks, sm]
    u, first, inv = np.unique(rows, axis=0, return_index=True, return_inverse=True); inv = inv.ravel(); m = np.zeros((len(u), 3)); np.add.at(m, inv, n.reshape(-1, 3)); m /= np.maximum(np.linalg.norm(m, axis=1, keepdims=True), 1e-9)
    f = inv.astype(np.uint32); g = f.reshape(-1, 3); f = g[(g[:, 0] != g[:, 1]) & (g[:, 1] != g[:, 2]) & (g[:, 0] != g[:, 2])].ravel().copy(); v = u[:, :3].astype(np.float32).copy(); out = np.zeros_like(f)
    att = np.c_[m * (0.25 if not loose else .08), u[:, 3:6] * (.6 if not loose else .3)].astype(np.float32).copy()
    z = ctypes.c_size_t; count = SIMPLER(ptr(out), ptr(f), z(len(f)), ptr(v), z(len(v)), z(12), ptr(att), z(24), ptr(np.ones(6, np.float32)), z(6), None, z(int(much) * 3), ctypes.c_float(1), ctypes.c_uint(0), None)
    h = out[:count].reshape(-1, 3).astype(int); t2 = v[h].astype(float); n2 = m[h]; flat = facing(t2); s2 = u[h[:, 0], 7] > .5
    n2 = np.where((s2[:, None] & ((n2 * flat[:, None]).sum(-1) > .1))[..., None], n2, flat[:, None]); return t2, n2, u[h[:, 0], 3:6], u[h[:, 0], 6].astype(int), s2


def outside(parts):
    """Without what's never seen, such as the skin under a shirt: made of fewer triangles it would poke out."""
    t = np.concatenate([p.v[p.f] for p in parts]); n = facing(t); scene = trimesh.ray.ray_pyembree.RayMeshIntersector(trimesh.Trimesh(t.reshape(-1, 3), np.arange(len(t) * 3).reshape(-1, 3), process=False)); rs = np.random.RandomState(4); out = np.zeros(len(t), int)
    d = rs.normal(size=(40, 3)); d /= np.linalg.norm(d, axis=1, keepdims=True)
    for w in ((1, 1, 1), (5, 1, 1), (1, 5, 1), (1, 1, 5)):
        at = np.einsum('j,ijk->ik', np.array(w) / sum(w), t)
        for x in d: way = np.where(((n @ x) < 0)[:, None], -x, x); out += ~scene.intersects_any(at + n * .0008, way)
    keep = out >= 5; res = []; i = 0
    for p in parts:
        k = keep[i:i + len(p.f)]; i += len(p.f)
        if k.any(): q = Part(p.v, p.f[k], p.c[k], p.m[k], p.s[k]); q.k = p.k[k]; res.append(q)
    return res


def corners(p):
    """Its triangles one by one, each corner with the way it faces: rounded where the model is smooth."""
    t = p.v[p.f]; n = facing(t); every = np.repeat(n[:, None], 3, 1)
    if p.s.any():
        area = np.linalg.norm(np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]), axis=1); _, inv = np.unique(np.round(p.v, 4), axis=0, return_inverse=True); g = inv.ravel()[p.f]; tot = np.zeros((inv.max() + 1, 3))
        for j in range(3): np.add.at(tot, g[p.s, j], (n * area[:, None])[p.s])
        tot /= np.maximum(np.linalg.norm(tot, axis=1, keepdims=True), 1e-9); r = tot[g]; r = np.where(((r * every).sum(-1) > .35)[..., None], r, every); every = np.where(p.s[:, None, None], r, every)
    return t, every


class Palette:
    """256 colours for everything."""
    def __init__(s): s.seen = []
    def add(s, c): s.seen.append(np.asarray(c)); return s
    def fix(s):
        a = np.concatenate(s.seen); a = a[np.random.RandomState(1).permutation(len(a))[:400000]]; n = int(math.ceil(len(a) / 1000)); im = Image.fromarray((np.resize(a, (n, 1000, 3)) * 255 + .5).astype('u1'))
        q = im.quantize(256, Image.Quantize.MAXCOVERAGE, kmeans=6); s.c = np.zeros((256, 3)); k = np.array(q.getpalette(), float).reshape(-1, 3) / 255; s.c[:len(k)] = k; s.tree = cKDTree(s.c); return s
    def of(s, c): return s.tree.query(c)[1]


def packed(t, n, col, kind, light=None):
    """Corners that are the same are kept once. For Unity: y is up, and the corners go round the other way."""
    v = t.reshape(-1, 3)[:, [0, 2, 1]]; n = n.reshape(-1, 3)[:, [0, 2, 1]]; k = max(np.abs(v).max(), 1e-6) / 32767
    rows = np.c_[np.round(v / k), np.round(n * 127), np.repeat(col, 3), np.repeat(kind, 3), np.zeros(len(v)) if light is None else light.reshape(-1)].astype(np.int32)
    u, inv = np.unique(rows, axis=0, return_inverse=True); f = inv.ravel().reshape(-1, 3)[:, ::-1]
    # near each other in the list, for the graphics card
    order = np.full(len(u), -1); flat = f.ravel(); _, first = np.unique(flat, return_index=True); rank = np.argsort(np.argsort(first)); u = u[np.argsort(first)]; f = rank[f]
    b = [struct.pack('<IIf', len(u), f.size, k), u[:, :3].astype('<i2').tobytes(), u[:, 3:6].astype('i1').tobytes(), u[:, 6].astype('u1').tobytes(), u[:, 7].astype('u1').tobytes()]
    if light is not None: b.append(u[:, 8].astype('u1').tobytes())
    return b''.join(b + [f.astype('<u2' if len(u) < 65536 else '<u4').tobytes()]), len(f)


code = lambda e: np.clip(np.round(np.sqrt(np.asarray(e) / BRIGHTEST) * 255), 0, 255).astype(int)

CLOSED = 'Shark', 'Pumpkin', 'Cardboard', 'Robot'  # no hair comes out of these

def kinds(p): return np.where(p.m[:, 2] > .3, 3, p.k)  # 3 shines


def crowd_round():
    """What stands round somebody in a crowd: posts with heads."""
    r = np.random.RandomState(8); at = []
    while len(at) < 26:
        x = r.uniform(-3.2, 3.2, 2)
        if np.hypot(*x) > .72 and all(np.hypot(*(x - y)) > .7 for y in at): at.append(x)
    return posts(np.array(at), r.uniform(.94, 1.06, len(at)))


def post(sides=6):
    """Somebody in the simplest way: two legs, a body, a head."""
    def tube(x, r0, r1, z0, z1):
        a = np.arange(sides) * 2 * np.pi / sides; lo = np.c_[x + r0 * np.cos(a), r0 * np.sin(a), np.full(sides, z0)]; hi = np.c_[x + r1 * np.cos(a), r1 * np.sin(a), np.full(sides, z1)]; b = np.roll(np.arange(sides), -1); top = np.broadcast_to([x, 0, z1], (sides, 3))
        return np.concatenate([np.stack([lo, lo[b], hi[b]], 1), np.stack([lo, hi[b], hi], 1), np.stack([hi, hi[b], top], 1)])
    return np.concatenate([tube(-.1, .07, .08, 0, .85), tube(.1, .07, .08, 0, .85), tube(0, .19, .23, .8, 1.42), tube(0, .11, .10, 1.46, 1.74)])


def posts(at, tall=None):
    p = post(); r = np.random.RandomState(3).rand(len(at)) * 6.28; c, s = np.cos(r)[:, None, None], np.sin(r)[:, None, None]; q = np.stack([p[..., 0][None] * c - p[..., 1][None] * s, p[..., 0][None] * s + p[..., 1][None] * c, np.broadcast_to(p[..., 2], (len(at), *p.shape[:2]))], -1)
    if tall is not None: q[..., 2] *= tall[:, None, None]
    q[..., :2] += at[:, None, None]; return q.reshape(-1, 3, 3)


def solid(t): return trimesh.ray.ray_pyembree.RayMeshIntersector(trimesh.Trimesh(t.reshape(-1, 3), np.arange(len(t) * 3).reshape(-1, 3), process=False))


ROUND = None

def shaded(whole, t, n, count=72):
    """How much of the light from above gets to every corner of somebody in a crowd, 1 being all of it."""
    global ROUND
    if ROUND is None: ROUND = crowd_round()
    rows = np.c_[np.round(t.reshape(-1, 3), 3), np.round(n.reshape(-1, 3), 1)]; u, first, inv = np.unique(rows, axis=0, return_index=True, return_inverse=True); at, m = t.reshape(-1, 3)[first], n.reshape(-1, 3)[first]
    mid = np.repeat(t.mean(1), 3, 0)[first]; at = at + (mid - at) * .15 + m * .012; rs = np.random.RandomState(6); d = around(m, count, rs); o = np.repeat(at, count, 0); scene = solid(np.concatenate([whole, ROUND])); a = np.zeros(len(o))
    hit = scene.intersects_any(o, d); up = d[:, 2]
    a = np.where(hit, .10, np.where(up > .06, 1.0, .05)).reshape(-1, count).mean(1); return a[inv.ravel()].reshape(-1, 3)


def levels(parts, up=None):
    """Somebody at four distances: lists of triangles, normals, colours, kinds and light. up: what turns it to where it's worn."""
    closed = parts; parts = outside(parts); r = [corners(p) for p in parts]; t, n = (np.concatenate([x[i] for x in r]) for i in (0, 1)); c = np.concatenate([p.c for p in parts]); k = np.concatenate([kinds(p) for p in parts]); s = np.concatenate([p.s for p in parts]).astype(bool)
    place = lambda t, n: (t, n) if up is None else (t @ up[:3, :3].T + up[:3, 3], (lambda q: q / np.linalg.norm(q, axis=-1, keepdims=True))(n @ up[:3, :3].T)); whole = place(t, n)[0]; out = []; share = 1 if up is None else .22
    for i, much in enumerate(LEVELS):
        if i < 3: a, b, e, f, g = careful(t, n, c, k, s, much * share, i > 1)
        if i == 3 or i > 1 and len(a) > much * share * 1.5:  # shape by shape: what's cut open would fall apart
            q = [fewer(p, much * .85 if up is None and j == 0 and i == 3 else max(8 if i == 3 else 12, len(p.f) * (min(.12, 1.4 * much / max(sum(len(p.f) for p in closed[1:]), 1)) if i == 3 else much * share / len(t))), 7) for j, p in enumerate([p for p in closed if up is not None or np.ptp(p.v, 0).max() > .07] if i == 3 else parts)]; r = [corners(p) for p in q]
            a, b, e, f = np.concatenate([x[0] for x in r]), np.concatenate([x[1] for x in r]), np.concatenate([p.c for p in q]), np.concatenate([kinds(p) for p in q])
        light = shaded(whole, *place(a, b), 96 if i < 2 else 48); out.append((a, b, e, f, light))
    return out


# ------------------------------------------------------------------ people

VISITORS = 110

def dressed(spec): return levels(human(*spec))

def people():
    r = random.Random(11); heads = []; bodies = []
    for name, wear in HEADS.items(): parts = [worn(w) for w in wear]; [setattr(p, 'k', np.zeros(len(p.f), int)) for p in parts]; heads.append((name, parts))
    with multiprocessing.get_context('fork').Pool(4) as pool: all_ = pool.map(dressed, [(b, b['pose']) for b in BODIES.values()] + [visitor(r, i) for i in range(VISITORS)], chunksize=4)
    for (name, b), l in zip(BODIES.items(), all_): bodies.append((name, l, on(b, b['pose'])))
    heads = [(name, levels(parts, bodies[0][2])) for name, parts in heads]
    others = all_[len(bodies):]
    return heads, bodies, others


# ------------------------------------------------------------------ the hall

def rays(scene, o, d):
    """Which triangle each one meets first, and how far away. -1: none."""
    hit = np.full(len(o), -1); far = np.full(len(o), 1e9)
    for i in range(0, len(o), 2000000):
        a, b = o[i:i + 2000000], d[i:i + 2000000]; tri, ray, at = scene.intersects_id(a, b, multiple_hits=False, return_locations=True); hit[i + ray] = tri; far[i + ray] = np.linalg.norm(at - a[ray], axis=1)
    return hit, far


def split(t, info):
    """Big triangles into smaller ones, so that the light can change across them: the further away, the bigger they may be."""
    while True:
        e = np.stack([np.linalg.norm(t[:, (j + 1) % 3] - t[:, j], axis=1) for j in range(3)], 1); far = np.linalg.norm(t.mean(1) - EYE, axis=1); big = e.max(1) > np.maximum(1.3, far * .07)
        if not big.any(): return t, info
        j = e[big].argmax(1); i = np.arange(len(j)); b = t[big]; a, c, z = b[i, j], b[i, (j + 1) % 3], b[i, (j + 2) % 3]; m = (a + c) / 2
        t = np.concatenate([t[~big], np.stack([a, m, z], 1), np.stack([m, c, z], 1)]); info = np.concatenate([info[~big], info[big], info[big]])


def around(n, count, rs):
    """Ways out from a surface, more of them straight up."""
    a, r = rs.rand(len(n), count) * 2 * np.pi, np.sqrt(rs.rand(len(n), count)); s = np.where(np.abs(n[:, 2:]) < .9, [[0, 0, 1.]], [[1., 0, 0]]); x = np.cross(n, s); x /= np.linalg.norm(x, axis=1, keepdims=True); y = np.cross(n, x)
    return (x[:, None] * (np.cos(a) * r)[..., None] + y[:, None] * (np.sin(a) * r)[..., None] + n[:, None] * np.sqrt(1 - r * r)[..., None]).reshape(-1, 3)


def surroundings(h):
    say = lambda *a: print('%4.0f s' % (time.time() - T0), *a, flush=True)
    kept = {}; T, C, K = [], [], []
    for p, name in h.parts:
        far = np.linalg.norm(p.v.mean(0)[:2]); n = len(p.f); p.k = np.zeros(n, int)
        if name not in ('shape', 'drape', 'lamp') and n > 60 and far > 28: p = fewer(p, max(40, n * (.45 if far < 55 else .2 if far < 90 else .08)))
        t, m = corners(p); k = np.where(p.m[:, 2] > .3, 3, 0) if name != 'lamp' else np.where(p.m[:, 2] > .3, 4, 0); T.append(np.concatenate([t, m], 1)); C.append(p.c); K.append(k)
    T, C, K = np.concatenate(T), np.concatenate(C), np.concatenate(K); say('hall', len(T))
    # split, with the normals along: a flat triangle's are all the same, and only those get big
    t, i = split(T[:, :3], np.arange(len(T))); n = T[i, 3:]; flat = facing(t); C, K = C[i], K[i]; n = np.where((np.linalg.norm(T[i, :3] - t, axis=(1, 2)) > 1e-9)[:, None, None], flat[:, None], n); say('split', len(t))
    scene = trimesh.ray.ray_pyembree.RayMeshIntersector(trimesh.Trimesh(t.reshape(-1, 3), np.arange(len(t) * 3).reshape(-1, 3), process=False))
    # only what can be seen from the balcony, which nobody leaves
    rs = np.random.RandomState(2); w = np.array([[1, 1, 1], [8, 1, 1], [1, 8, 1], [1, 1, 8], [4, 4, 1], [1, 4, 4], [4, 1, 4], [16, 1, 1], [1, 16, 1], [1, 1, 16]], float); w /= w.sum(1, keepdims=True); seen = np.zeros(len(t), bool)
    for q in w: at = np.einsum('j,ijk->ik', q, t); d = at - EYE; L = np.linalg.norm(d, axis=1); hit, far = rays(scene, np.broadcast_to(EYE, d.shape), d / L[:, None]); seen |= (hit == np.arange(len(t))) | (far > L - .004)
    mid = t.mean(1); seen &= np.abs(np.degrees(np.arctan2(mid[:, 0], mid[:, 1]))) < 88; say('seen', seen.sum())
    # how far one can see, all round
    A, E = np.arange(-WIDE + STEP / 2, WIDE, STEP), np.arange(LOW + STEP / 2, HIGH, STEP); a, e = np.meshgrid(np.radians(A), np.radians(E)); d = np.stack([np.sin(a) * np.cos(e), np.cos(a) * np.cos(e), np.sin(e)], -1).reshape(-1, 3)
    _, far = rays(scene, np.broadcast_to(EYE, d.shape), d); depth = np.minimum(far * 100, 65535).astype('<u2').reshape(len(E), len(A)); say('panorama', depth.shape)
    t, n, C, K = t[seen], n[seen], C[seen], K[seen]
    # every side that's seen faces the balcony
    away = (flat[seen] * (EYE - t.mean(1))).sum(1) < 0; t[away] = t[away][:, ::-1]; n[away] = -n[away][:, ::-1]; flat = facing(t)
    # the light, with everybody in place
    spots = standing(h, depth); say('people can stand', len(spots)); c = t.mean(1, keepdims=True); at = (t + (c - t) * .10 + flat[:, None] * .02).reshape(-1, 3); nn = n.reshape(-1, 3)
    _, first, inv = np.unique(np.c_[np.round(t.reshape(-1, 3), 2), np.round(nn, 1)], axis=0, return_index=True, return_inverse=True); inv = inv.ravel()
    light = Light(t, C, K, np.array([x[:2] for x in spots])); say('scene'); lit = light.on(at[first], nn[first], 64)[inv].reshape(-1, 3); say('light', *np.percentile(lit, (1, 25, 50, 75, 99)).round(1))
    floor = light.floor(); say('floor', floor.mean()); Image.fromarray(floor).save(os.path.join(OUT, 'Floor.png'), optimize=True)
    return t, n, C, K, lit, depth


BRIGHTEST = 24.0  # what 255 stands for
FLOOR = (-50.0, 0.0, 100.0, 1024)  # from this x and y, so many metres each way, in so many dots

class Light:
    """The lamps of the mockup: big soft ones below the ceiling, and one over the balcony. What the hall and the people in it throw back goes round twice."""
    def __init__(s, t, C, K, spots):
        s.hall = solid(t); q = [hall.HALL @ np.array([a, b, 0, 1]) for a in range(-20, 90, 22) for b in range(12, 180, 24)]; s.at = np.array([[*x[:2], 11.1] for x in q] + [[-2, 9, 11.3]]); turn = lambda d: np.array([[math.cos(d), math.sin(d), 0], [-math.sin(d), math.cos(d), 0]])
        r = math.radians(20); s.side = np.array([turn(math.radians(28)) * 5] * len(q) + [np.array([[7, 0, 0], [0, 4 * math.cos(r), 4 * math.sin(r)]])]); s.way = np.array([[0, 0, -1.]] * len(q) + [[0, math.sin(r), -math.cos(r)]]); s.flux = np.array([3600 / math.pi] * len(q) + [2200 / math.pi])
        p = posts(spots); s.t = np.concatenate([t, p]); s.scene = solid(s.t); s.rs = np.random.RandomState(7); a = np.concatenate([np.where((K == 3)[:, None], 0, C) ** 2.2, np.full((len(p), 3), .16)]).mean(1); s.albedo = a; mid = s.t.mean(1); n = facing(s.t); n = np.where(((n * (EYE - mid)).sum(1) < 0)[:, None], -n, n); m = len(t)
        way = mid[m:] - np.repeat(np.c_[spots, np.zeros(len(spots))], len(post()), 0); way[:, 2] = 0; flip = (n[m:] * way).sum(1) < 0; pn = facing(s.t)[m:]; n[m:] = np.where(((pn * way).sum(1) < 0)[:, None], -pn, pn); n[m:] = np.where((np.abs(n[m:, 2]) > .9)[:, None], [0, 0, 1.], n[m:])
        s.back = np.zeros(len(s.t)); o = mid + n * .02; one = s.direct(o, n, 4); hit, far = rays(s.scene, np.repeat(o, 12, 0), around(n, 12, s.rs)); s.back = one * a
        for _ in range(2): s.back = (one + np.where(hit >= 0, s.back[hit], 0).reshape(-1, 12).mean(1)) * a
    def direct(s, o, n, count, scene=None, best=6):
        scene = scene or s.scene; d = s.at[None] - o[:, None]; L2 = (d ** 2).sum(-1); g = np.maximum((d * n[:, None]).sum(-1) + .5, 0) * np.maximum(-(d * s.way).sum(-1) + .5, 0) / np.maximum(L2, 4) ** 2 * s.flux; pick = np.argsort(-g, 1)[:, :best]; e = np.zeros(len(o))
        for j in range(best):
            k = pick[:, j]
            for _ in range(count):
                x = s.at[k] + np.einsum('ij,ijk->ik', s.rs.rand(len(o), 2) - .5, s.side[k]); w = x - o; l = np.linalg.norm(w, axis=1); w /= l[:, None]; v = np.maximum((w * n).sum(1), 0) * np.maximum(-(w * s.way[k]).sum(1), 0) / np.maximum(l, 1) ** 2 * s.flux[k] / count; go = np.flatnonzero(v > .002)
                if len(go): ok = rays(scene, o[go], w[go])[1] > l[go] - .3; e[go] += v[go] * ok
        return e
    def on(s, o, n, count):
        out = np.zeros(len(o))
        for i in range(0, len(o), 40000):
            a, b = o[i:i + 40000], n[i:i + 40000]; hit, _ = rays(s.scene, np.repeat(a, count, 0), around(b, count, s.rs)); out[i:i + 40000] = s.direct(a, b, 6) + np.where(hit >= 0, s.back[hit], .1).reshape(-1, count).mean(1)
        return out
    def floor(s):
        x0, y0, wide, dots = FLOOR; x, y = np.meshgrid((np.arange(dots) + .5) / dots * wide + x0, (np.arange(dots) + .5) / dots * wide + y0); o = np.c_[x.ravel(), y.ravel(), np.full(x.size, .02)]; ok = (np.abs(np.degrees(np.arctan2(o[:, 0], o[:, 1]))) < 66) & (np.hypot(o[:, 0], o[:, 1]) > 6); n = np.broadcast_to([0, 0, 1.], o.shape); e = np.zeros(len(o)); parts = np.array_split(np.flatnonzero(ok), 48)
        global LIGHT; LIGHT = (s, o, n)
        with multiprocessing.get_context('fork').Pool(4) as pool:
            for i, v in zip(parts, pool.imap(floor_part, parts)): e[i] = v
        from scipy.ndimage import gaussian_filter; e = gaussian_filter(e.reshape(dots, dots), 1.0); return np.clip(np.round(np.sqrt(e / BRIGHTEST) * 255), 0, 255).astype('u1')[::-1]
    def over(s, spots):
        """For everybody: how much light there is over their head, and where most of it comes from."""
        o = np.c_[np.array([x[:2] for x in spots]), np.full(len(spots), 1.75)]; w = s.at[None] - o[:, None]; l = np.linalg.norm(w, axis=-1); w /= l[..., None]; v = np.maximum(w[..., 2], 0) * np.maximum(-(w * s.way).sum(-1), 0) / l ** 2 * s.flux
        near = np.argsort(-v, 1)[:, :5]
        for j in range(5): k = near[:, j]; i = np.arange(len(o)); v[i, k] *= rays(s.hall, o, w[i, k])[1] > l[i, k] - .6
        e = v.sum(1) + 1.0; d = (w * v[..., None]).sum(1) / np.maximum(v.sum(1), 1e-6)[:, None]; d /= np.maximum(np.linalg.norm(d, axis=1, keepdims=True), 1e-6); return e, d

def floor_part(i): s, o, n = LIGHT; s.rs = np.random.RandomState(int(i[0]) % 99991); return s.direct(o[i], n[i], 3, best=5) + (lambda h: np.where(h >= 0, s.back[h], .1).reshape(-1, 10).mean(1))(rays(s.scene, np.repeat(o[i], 10, 0), around(n[i], 10, s.rs))[0])


def standing(h, depth):
    """Where people stand: x, y, how much of them shows past the hall, and whether that's on the carpet."""
    rs = np.random.RandomState(5); U, V = h.cells.shape; g = .5; out = []; near = {}
    X, Y = np.meshgrid(np.arange(-150, 150, g), np.arange(2, 158, g)); p = np.c_[X.ravel(), Y.ravel()] + rs.uniform(-.24, .24, (X.size, 2)); L = np.hypot(*p.T); a = np.degrees(np.arctan2(p[:, 0], p[:, 1]))
    ok = (L > 8.5) & (L < 158) & (np.abs(a) < 71); p, L = p[ok], L[ok]; q = np.c_[p, np.zeros(len(p)), np.ones(len(p))] @ np.linalg.inv(hall.HALL).T; i = ((q[:, :2] - [h.U0, h.V0]) / h.cell).astype(int); ok = (i >= 0).all(1) & (i[:, 0] < U) & (i[:, 1] < V); p, L, i, q = p[ok], L[ok], i[ok], q[ok]
    dense = h.cells[i[:, 0], i[:, 1]] * np.interp(L, [20, 60, 110, 158], [.90, .62, .32, .17]); go = rs.rand(len(p)) < dense
    for j in rs.permutation(np.flatnonzero(go)):
        x, y = p[j]; k = int(x // .7), int(y // .7)
        if any((x - b) ** 2 + (y - c) ** 2 < .66 ** 2 for dx in (-1, 0, 1) for dy in (-1, 0, 1) for b, c in near.get((k[0] + dx, k[1] + dy), ())): continue
        show = 0
        s = np.array([x, y]) / L[j]; side = np.array([s[1], -s[0]])
        for up in (.5, .8, 1.1, 1.35, 1.6, 1.8):
            for off in (-.16, 0, .16):
                w = np.array([*(np.array([x, y]) + side * off), up]) - EYE; l = np.linalg.norm(w); u = int((math.degrees(math.atan2(w[0], w[1])) + WIDE) / STEP); v = int((math.degrees(math.asin(w[2] / l)) - LOW) / STEP)
                if 0 <= v < depth.shape[0] and depth[v, u] / 100 > l - .35: show += 1
        if show == 0: continue
        near.setdefault(k, []).append((x, y)); carpet = any(b <= q[j, 0] <= d and c <= q[j, 1] <= e for b, c, d, e in h.carpet); out.append((x, y, show, carpet))
    return out


def signs(h, depth):
    """All the pictures on one sheet, and the boards that show them."""
    sheet = Image.new('RGB', (2048, 2048), '#17171c'); where = {}; quads = []; todo = []
    for im, q, glow in h.boards:
        n = np.cross(q[1] - q[0], q[3] - q[0]); n /= np.linalg.norm(n); c = q.mean(0); away = EYE - c
        if n @ away <= 0: continue  # its back
        tall = np.linalg.norm(q[3] - q[0]); d = np.linalg.norm(away); pts = [c * .5 + x * .5 for x in q] + [c]
        def free(x): w = x - EYE; l = np.linalg.norm(w); u = int((math.degrees(math.atan2(w[0], w[1])) + WIDE) / STEP); v = int((math.degrees(math.asin(w[2] / l)) - LOW) / STEP); return 0 <= u < depth.shape[1] and 0 <= v < depth.shape[0] and depth[v, u] / 100 > l - .3
        if not any(free(x) for x in pts): continue
        todo.append((im, q, glow, min(im.height, 300, math.degrees(tall / d) * 60)))
    want = {}
    for im, q, glow, px in todo: k = im.tobytes(); want[k] = (im, max(px, want.get(k, (0, 0))[1]))
    x = y = row = 0
    for k, (im, px) in sorted(want.items(), key=lambda i: -i[1][1]):
        hi = max(24, int(px)); wi = min(1000, max(8, int(im.width * hi / im.height)))
        if x + wi + 4 > 2048: x, y, row = 0, y + row, 0
        assert y + hi + 4 <= 2048, 'too many signs'
        b = im.convert('RGB').resize((wi, hi), Image.Resampling.LANCZOS); sheet.paste(b.resize((wi + 4, hi + 4)), (x, y)); sheet.paste(b, (x + 2, y + 2)); where[k] = (x + 2, y + 2, wi, hi); x += wi + 4; row = max(row, hi + 4)
    for im, q, glow, _ in todo: quads.append((q, where[im.tobytes()], glow))
    sheet = sheet.crop((0, 0, 2048, 2 ** math.ceil(math.log2(y + row)))); print('signs', len(want), sheet.size, len(quads)); return sheet, quads


def main(only):
    os.makedirs(OUT, exist_ok=True); saved = os.path.join(folk.WORK, 'hall.npz'); h = hall.Hall()
    if only and os.path.exists(saved): z = np.load(saved); world = [z[k] for k in ('t', 'n', 'C', 'K', 'lit', 'depth')]
    else: world = surroundings(h); np.savez(saved, **dict(zip(('t', 'n', 'C', 'K', 'lit', 'depth'), world)))
    t, n, C, K, lit, depth = world; heads, bodies, others = people(); pal = Palette(); pal.add(np.repeat(C[::3], 2, 0))
    for l in [x[1] for x in heads] + [x[1] for x in bodies] + others: pal.add(l[0][2]).add(l[1][2])
    pal.fix(); text = lambda s: bytes([len(s.encode())]) + s.encode(); count = [0] * len(LEVELS)
    def person(l):
        b = []
        for i, (a, m, c, k, e) in enumerate(l): x, tris = packed(a, m, pal.of(c), k, np.clip(np.round(e * 255), 0, 255)); b.append(x); count[i] += tris
        return b''.join(b)
    out = [b'CON3', np.round(pal.c * 255).astype('u1').tobytes(), struct.pack('<B', len(heads))]
    for name, l in heads: out += [text(name), bytes([name in CLOSED]), person(l)]
    out.append(struct.pack('<B', len(bodies)))
    for name, l, m in bodies: s = np.eye(4)[[0, 2, 1, 3]]; out += [text(name), person(l), (s @ m @ s)[:3].astype('<f4').tobytes()]
    out.append(struct.pack('<H', len(others))); out += [person(l) for l in others]; a = sum(map(len, out)); k = len(heads) + len(bodies) + len(others); print('people', [c // k for c in count], a // 1024, 'KB')
    b, tris = packed(t, n, pal.of(C), K, code(lit)); out.append(b); print('hall', tris, len(b) // 1024, 'KB')
    s = standing(h, depth); light = Light(t, C, K, np.array([x[:2] for x in s])); sheet, quads = signs(h, depth); mid = np.array([q.mean(0) for q, _, _ in quads]); m = np.array([np.cross(q[1] - q[0], q[3] - q[0]) for q, _, _ in quads]); m /= np.linalg.norm(m, axis=1, keepdims=True); glare = light.on(mid + m * .3, m, 48)
    sheet.save(os.path.join(OUT, 'Signs.png'), optimize=True); out.append(struct.pack('<H', len(quads)))
    for (q, (x, y, w, hi), glow), g in zip(quads, glare): out += [q[:, [0, 2, 1]].astype('<f4').tobytes(), struct.pack('<6f', x / sheet.width, 1 - (y + hi) / sheet.height, w / sheet.width, hi / sheet.height, glow, math.sqrt(min(g / BRIGHTEST, 1)))]
    e, d = light.over(s); print('people can stand', len(s), 'well seen', sum(x[2] >= 14 for x in s), 'light', np.percentile(e, (5, 50, 95)).round(1)); out.append(struct.pack('<H', len(s))); out += [struct.pack('<2f3B3b', *x, code(a), *np.round(b[[0, 2, 1]] * 127).astype(int)) for x, a, b in zip(s, e, d)]
    out.append(struct.pack('<B', len(h.where))); out += [text(name) + struct.pack('<2f', *w) for name, w in h.where.items()]
    out += [struct.pack('<2H4f', depth.shape[1], depth.shape[0], WIDE, LOW, STEP, hall.EYE), depth.tobytes()]
    raw = b''.join(out); z = gzip.compress(raw, 9, mtime=0); open(os.path.join(OUT, 'World.bytes'), 'wb').write(z); print('World.bytes', len(raw) // 1024, 'KB,', len(z) // 1024, 'packed'); arms.mark()


T0 = time.time()
if __name__ == '__main__': main('people' in sys.argv[1:])
