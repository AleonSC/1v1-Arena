"""Soft shapes out of distance functions, cut into triangles and hung on bones. Here x goes to somebody's left; Body.write turns it round for Unity."""
import struct
import numpy as np, fast_simplification
from skimage.measure import marching_cubes

V = lambda *a: np.array(a, np.float32)

class S:
    def __init__(s, f, lo, hi): s.f, s.lo, s.hi = f, V(*lo), V(*hi)
    def __call__(s, P): return s.f(P)

def rot(x=0, y=0, z=0):
    x, y, z = np.radians([x, y, z]); cx, sx, cy, sy, cz, sz = np.cos(x), np.sin(x), np.cos(y), np.sin(y), np.cos(z), np.sin(z)
    return (np.array([[cy,0,sy],[0,1,0],[-sy,0,cy]]) @ np.array([[1,0,0],[0,cx,-sx],[0,sx,cx]]) @ np.array([[cz,-sz,0],[sz,cz,0],[0,0,1]])).astype(np.float32)

def place(s, o, R=None):
    o = V(*o); R = np.eye(3, dtype=np.float32) if R is None else np.asarray(R, np.float32)
    c = np.array([[x, y, z] for x in (s.lo[0], s.hi[0]) for y in (s.lo[1], s.hi[1]) for z in (s.lo[2], s.hi[2])], np.float32) @ R.T + o
    return S(lambda P: s((P - o) @ R), c.min(0), c.max(0))

def ell(c, r, R=None):
    r = V(*(r if np.ndim(r) else (r, r, r)))
    def f(P):
        a = np.linalg.norm(P / r, axis=1); b = np.linalg.norm(P / (r * r), axis=1)
        return a * (a - 1) / np.maximum(b, 1e-6)
    return place(S(f, -r, r), c, R)

def cap(a, b, ra, rb=None):
    a, b = V(*a), V(*b); rb = ra if rb is None else rb; d = b - a; L = max(float(d @ d), 1e-9); m = max(ra, rb)
    def f(P):
        t = np.clip((P - a) @ d / L, 0, 1)
        return np.linalg.norm(P - a - t[:, None] * d, axis=1) - (ra + (rb - ra) * t)
    return S(f, np.minimum(a, b) - m, np.maximum(a, b) + m)

def box(c, h, r=.01, R=None):
    h = V(*h)
    def f(P):
        q = np.abs(P) - h + r
        return np.linalg.norm(np.maximum(q, 0), axis=1) + np.minimum(q.max(1), 0) - r
    return place(S(f, -h, h), c, R)

def tor(c, R0, r, R=None, sq=(1, 1)):
    def f(P):
        return np.hypot(np.hypot(P[:, 0] / sq[0], P[:, 2] / sq[1]) - R0, P[:, 1]) - r
    m = R0 * max(sq) + r
    return place(S(f, (-m, -r, -m), (m, r, m)), c, R)

def su(k, *ss):
    def f(P):
        d = ss[0](P)
        for s in ss[1:]:
            e = s(P); h = np.maximum(k - np.abs(d - e), 0) / k if k > 0 else 0; d = np.minimum(d, e) - h * h * k * .25
        return d
    return S(f, np.min([s.lo for s in ss], 0) - k * .25, np.max([s.hi for s in ss], 0) + k * .25)

def cut(a, b, k=.004):
    def f(P):
        d, e = a(P), -b(P); h = np.maximum(k - np.abs(d - e), 0) / k; return np.maximum(d, e) + h * h * k * .25
    return S(f, a.lo, a.hi)

def grow(a, r): return S(lambda P: a(P) - r, a.lo - r, a.hi + r)
def above(a, y, k=.004): return cut(a, S(lambda P: P[:, 1] - y, a.lo, a.hi), k)
def mir(s): return S(lambda P: s(P * V(-1, 1, 1)), (-s.hi[0], s.lo[1], s.lo[2]), (-s.lo[0], s.hi[1], s.hi[2]))
def both(s, k=0): return su(k, s, mir(s))
def folds(s, amp, fr, axis=1, seed=0):
    """Creases of cloth across an axis."""
    g = np.random.default_rng(seed); ph = g.uniform(0, 6.28, 4)
    def f(P):
        a = P[:, axis]; o = P[:, (axis + 1) % 3] + P[:, (axis + 2) % 3]
        w = np.sin(a * fr + 9 * o + ph[0]) + .6 * np.sin(a * fr * 1.7 - 14 * o + ph[1]) + .4 * np.sin(a * fr * .6 + 25 * o + ph[2])
        return s(P) + amp * w * .5
    return S(f, s.lo - amp, s.hi + amp)

def mesh(s, h, tris):
    lo, hi = s.lo - 2.5 * h, s.hi + 2.5 * h; n = np.ceil((hi - lo) / h).astype(int) + 1
    ax = [lo[i] + h * np.arange(n[i]) for i in range(3)]; G = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3).astype(np.float32)
    d = np.concatenate([s(G[i:i + 400000]) for i in range(0, len(G), 400000)]).reshape(n)
    v, f, _, _ = marching_cubes(d, 0, spacing=(h, h, h)); v = (v + lo).astype(np.float32); f = f[:, ::-1].astype(np.int32)
    if len(f) > tris: v, f = fast_simplification.simplify(v, f, target_reduction=1 - tris / len(f), agg=4)
    e = h * .6; g = np.stack([s(v + V(*(e * (np.arange(3) == i)))) - s(v - V(*(e * (np.arange(3) == i)))) for i in range(3)], 1)
    nrm = g / np.maximum(np.linalg.norm(g, axis=1), 1e-9)[:, None]
    a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]; fn = np.cross(b - a, c - a)
    if (np.einsum('ij,ij->i', fn, nrm[f[:, 0]]) < 0).mean() > .5: f = f[:, ::-1]
    return v.astype(np.float32), f, nrm.astype(np.float32)

NAMES = 'hips spine chest neck head armL foreL handL armR foreR handR thighL calfL footL thighR calfR footR sash beard'.split()   # as in Stance.cs; the last two swing (PostsBones.cs)
B = {n: i for i, n in enumerate(NAMES)}
KID = {'hips': 'spine', 'spine': 'chest', 'chest': 'neck', 'neck': 'head', 'armL': 'foreL', 'foreL': 'handL', 'armR': 'foreR', 'foreR': 'handR', 'thighL': 'calfL', 'calfL': 'footL', 'thighR': 'calfR', 'calfR': 'footR'}

class Rig:
    """The joints, the same as Rest in Stance.cs."""
    def __init__(s, hip, knee, ankle, spine, chest, neck, head, sh, up, fore, hw, sash, beard, ang=45):
        a = np.radians(ang); d = V(np.sin(a), -np.cos(a), 0)
        s.arm = d; J = {'hips': V(0, hip, 0), 'spine': V(0, spine, 0), 'chest': V(0, chest, -.005), 'neck': V(0, neck, -.015), 'head': V(0, head, -.005), 'sash': V(*sash), 'beard': V(*beard)}
        J['armL'] = V(sh[0], sh[1], -.01); J['foreL'] = J['armL'] + up * d; J['handL'] = J['foreL'] + fore * d
        J['thighL'] = V(hw, hip - .02, 0); J['calfL'] = V(hw * 1.05, knee, .01); J['footL'] = V(hw * 1.1, ankle, -.015)
        for n in ('arm', 'fore', 'hand', 'thigh', 'calf', 'foot'): J[n + 'R'] = J[n + 'L'] * V(-1, 1, 1)
        s.J = J
    def seg(s, n):
        a = s.J[n]
        if n in KID: return a, s.J[KID[n]]
        if n.startswith('hand'): return a, a + .12 * s.arm * V(1 if n[-1] == 'L' else -1, 1, 1)
        if n.startswith('foot'): return a, a + V(0, -.03, .12)
        if n in ('sash', 'beard'): return a, a + V(0, -.25, 0)
        return a, a + V(0, .12, 0)
    def hand(s, shape):
        """A shape in the frame of a left hand (y along the arm, x to the front), at the end of the arm."""
        d = s.arm; n = V(-d[1], d[0], 0); R = np.stack([V(0, 0, 1), d, n], 1)
        return place(shape, s.J['handL'], R)

class Body:
    def __init__(s, rig): s.rig, s.out, s.all = rig, [], []
    def add(s, shape, col, h=.01, bones='head', mat=0, ex=0, tris=1500, sharp=7):
        """h: how fine. mat: what it's made of (PostsBody.shader). ex: 1 only while they are well, 2 only while it hurts."""
        v, f, n = mesh(shape, h, tris); bones = bones.split(); D = []
        for b in bones:
            a, c = s.rig.seg(b); d = c - a; t = np.clip((v - a) @ d / (d @ d), 0, 1); D.append(np.linalg.norm(v - a - t[:, None] * d, axis=1))
        W = 1 / np.maximum(np.stack(D, 1), .004) ** sharp; o = np.argsort(-W, 1)[:, :4]
        bi = np.array([B[b] for b in bones])[o]; bw = np.take_along_axis(W, o, 1)
        if bi.shape[1] < 4: k = 4 - bi.shape[1]; bi = np.pad(bi, ((0, 0), (0, k))); bw = np.pad(bw, ((0, 0), (0, k)))
        bw = bw / bw.sum(1, keepdims=True); bw[bw < .02] = 0; bw = bw / bw.sum(1, keepdims=True)
        c = [int(col[i:i + 2], 16) for i in (1, 3, 5)]
        s.out.append((v, n, np.repeat([c], len(v), 0), np.repeat([[mat, ex]], len(v), 0), bi, bw, f))
        if ex != 2: s.all.append(shape)
        return s
    def pair(s, shape, col, h, bones, **k):
        s.add(shape, col, h, bones, **k); return s.add(mir(shape), col, h, bones.replace('L', 'R'), **k)
    def open(s, v, n):
        """How open a spot is, from 0 to 1: how much room there is above it, against how much there could be."""
        o = np.zeros(len(v))
        for r, w in ((.02, .30), (.05, .30), (.11, .25), (.20, .15)):
            p = v + n * r; d = np.full(len(v), r)
            for q in s.all:
                near = np.all((p > q.lo - r) & (p < q.hi + r), axis=1)
                if near.any(): d[near] = np.minimum(d[near], q(p[near]))
            o += w * np.clip(d / r, 0, 1)
        return o
    def write(s, path):
        """As Masters in PostsModel.cs reads it. Unity's x goes the other way, and so do the triangles."""
        cols = [np.concatenate([p[i] for p in s.out]) for i in range(6)]; F = []; o = 0
        for p in s.out: F.append(p[6] + o); o += len(p[0])
        v, n, c, m, bi, bw = cols; F = np.concatenate(F); a = s.open(v, n)
        w = np.round(bw * 255).astype(int); w[:, 0] += 255 - w.sum(1); flip = np.array([-1, 1, 1]); N = len(v); assert N < 65536
        d = np.zeros(N, dtype=[('at', '<i2', 3), ('kind', 'u1'), ('face', 'u1'), ('way', 'i1', 3), ('open', 'u1'), ('color', 'u1', 3), ('_', 'u1'), ('bone', 'u1', 4), ('much', 'u1', 4)])
        d['at'] = np.round(v * flip * 10000); d['kind'] = m[:, 0]; d['face'] = m[:, 1]; d['way'] = np.round(n * flip * 127); d['open'] = np.round(a * 255); d['color'] = c; d['bone'] = bi; d['much'] = w
        open(path, 'wb').write(struct.pack('<4sii', b'POST', N, len(F)) + d.tobytes() + F[:, [0, 2, 1]].astype('<u2').tobytes())
        return N, len(F)
