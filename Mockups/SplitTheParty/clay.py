"""The clay the miniatures are made of: shapes as distances, melted together, turned into painted meshes.
A model is a list of Parts, one per paint. Every Part becomes its own mesh, so paint never bleeds into its neighbour."""
import numpy as np
from skimage.measure import marching_cubes
import fast_simplification as fs

F = np.float32
v3 = lambda *a: np.array(a, F)
clip = np.clip


def norm(p): return np.sqrt((p * p).sum(-1))


def turn(rx=0, ry=0, rz=0):
    a, b, c = np.radians([rx, ry, rz])
    X = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])
    Y = np.array([[np.cos(b), 0, np.sin(b)], [0, 1, 0], [-np.sin(b), 0, np.cos(b)]])
    Z = np.array([[np.cos(c), -np.sin(c), 0], [np.sin(c), np.cos(c), 0], [0, 0, 1]])
    return (Y @ X @ Z).astype(F)


class S:
    """One shape: f(points) -> distance, and the box it fits in."""
    def __init__(s, f, lo, hi): s.f, s.lo, s.hi = f, np.array(lo, F), np.array(hi, F)

    def carve(s, o, k=.01):
        return S(lambda p: -smin(-s.f(p), o.f(p), k), s.lo, s.hi)

    def keep(s, o, k=.01):
        return S(lambda p: -smin(-s.f(p), -o.f(p), k), np.maximum(s.lo, o.lo), np.minimum(s.hi, o.hi))

    def shell(s, t): return S(lambda p: np.abs(s.f(p)) - t, s.lo - t, s.hi + t)

    def bump(s, g, a): return S(lambda p: s.f(p) + g(p) * a, s.lo - a, s.hi + a)


def smin(a, b, k):
    if k <= 0: return np.minimum(a, b)
    h = clip(.5 + .5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def melt(shapes, p, k):
    d = None
    for s in shapes:
        e = s.f(p)
        d = e if d is None else smin(d, e, k)
    return d


def limb(a, b, r1, r2=None):
    """A sausage from a to b."""
    a, b, r2 = v3(*a), v3(*b), r1 if r2 is None else r2
    ba = b - a; L = max((ba @ ba), 1e-9); m = max(r1, r2)
    def f(p):
        q = p - a; h = clip((q @ ba) / L, 0, 1)
        return norm(q - h[..., None] * ba) - (r1 + (r2 - r1) * h)
    return S(f, np.minimum(a, b) - m, np.maximum(a, b) + m)


def path(pts, rs):
    """Sausages through many points, each with its own thickness."""
    return [limb(pts[i], pts[i + 1], rs[i], rs[i + 1]) for i in range(len(pts) - 1)]


def ball(c, r, rot=(0, 0, 0)):
    c = v3(*c); r = np.array(r if np.ndim(r) else (r, r, r), F); M = turn(*rot); m = r.max()
    def f(p):
        q = (p - c) @ M; k0 = norm(q / r); k1 = norm(q / (r * r))
        return k0 * (k0 - 1) / np.maximum(k1, 1e-6)
    return S(f, c - m, c + m)


def box(c, h, r=.01, rot=(0, 0, 0)):
    c = v3(*c); h = np.array(h, F); M = turn(*rot); m = np.linalg.norm(h)
    if not any(rot): m = h
    def f(p):
        q = np.abs((p - c) @ M) - (h - r)
        return norm(np.maximum(q, 0)) + np.minimum(q.max(-1), 0) - r
    return S(f, c - m, c + m)


def rod(a, b, r1, r2=None, rnd=.006, folds=0, deep=0, turnby=0):
    """A cone or cylinder with flat ends. With folds it's a skirt or a robe, deeper towards b."""
    a, b, r2 = v3(*a), v3(*b), r1 if r2 is None else r2
    ax = b - a; L = np.linalg.norm(ax); ax = ax / L; m = max(r1, r2) + deep
    u = np.cross(ax, v3(0, 0, 1) if abs(ax[2]) < .9 else v3(1, 0, 0)); u /= np.linalg.norm(u); w = np.cross(ax, u)
    def f(p):
        q = p - a; t = q @ ax; x, y = q @ u, q @ w; r = np.hypot(x, y); h = clip(t / L, 0, 1)
        R = r1 + (r2 - r1) * h
        if folds: R = R + deep * h * np.cos(folds * np.arctan2(y, x) + turnby + 1.3 * np.sin(2 * np.arctan2(y, x)))
        s = (r - R) * L / np.hypot(L, r2 - r1) + rnd; e = np.abs(t - L / 2) - L / 2 + rnd
        return np.minimum(np.maximum(s, e), 0) + np.hypot(np.maximum(s, 0), np.maximum(e, 0)) - rnd
    return S(f, np.minimum(a, b) - m, np.maximum(a, b) + m)


def ring(c, R, r, rot=(0, 0, 0), flat=1):
    c = v3(*c); M = turn(*rot); m = R + r * max(1, flat)
    def f(p):
        q = (p - c) @ M
        return np.hypot(np.hypot(q[..., 0], q[..., 2]) - R, q[..., 1] / flat) - r
    return S(f, c - m, c + m)


def cut(pts, c, t=.02, rot=(0, 0, 0), r=.006, size=1):
    """A flat shape cut from a sheet, t thick each way: blades, shields, ears. Drawn in x and y."""
    P = np.array(pts, F) * size; c = v3(*c); M = turn(*rot); m = np.abs(P).max() * 1.45 + t
    def f(p):
        q = (p - c) @ M; x = q[..., :2]; d = np.full(x.shape[:-1], 1e9, F); s = np.ones(x.shape[:-1], F)
        for i in range(len(P)):
            a, b = P[i], P[i - 1]; e = b - a; w = x - a
            g = w - clip((w @ e) / max(e @ e, 1e-9), 0, 1)[..., None] * e
            d = np.minimum(d, (g * g).sum(-1))
            c1 = x[..., 1] >= a[1]; c2 = x[..., 1] < b[1]; c3 = e[0] * w[..., 1] > e[1] * w[..., 0]
            s = np.where((c1 & c2 & c3) | (~c1 & ~c2 & ~c3), -s, s)
        d = s * np.sqrt(d); z = np.abs(q[..., 2]) - t
        # thinner towards the edge, like something ground sharp
        d, z = d + r, z + r
        return np.minimum(np.maximum(d, z), 0) + np.hypot(np.maximum(d, 0), np.maximum(z, 0)) - r
    return S(f, c - m, c + m)


def sheet(rows, t=.02, k=.03):
    """Cloth or skin over a grid of points: capes and wings."""
    G = np.array(rows, F); tri = []
    for i in range(len(G) - 1):
        for j in range(len(G[0]) - 1):
            a, b, c, d = G[i, j], G[i, j + 1], G[i + 1, j + 1], G[i + 1, j]
            tri += [(a, b, c), (a, c, d)]
    dot = lambda a, b: (a * b).sum(-1)
    def one(p, a, b, c):
        ba, cb, ac = b - a, c - b, a - c; pa, pb, pc = p - a, p - b, p - c; n = np.cross(ba, ac)
        if n @ n < 1e-12: return np.full(p.shape[:-1], 1e9, F)
        ins = np.sign(pa @ np.cross(ba, n)) + np.sign(pb @ np.cross(cb, n)) + np.sign(pc @ np.cross(ac, n))
        e = lambda q, v: ((v * clip((q @ v) / (v @ v), 0, 1)[..., None] - q) ** 2).sum(-1)
        return np.sqrt(np.where(ins < 2, np.minimum(np.minimum(e(pa, ba), e(pb, cb)), e(pc, ac)), (pa @ n) ** 2 / (n @ n)))
    def f(p):
        d = None
        for T in tri:
            e = one(p, *T); d = e if d is None else np.minimum(d, e)
        return d - t
    P = G.reshape(-1, 3)
    return S(f, P.min(0) - t, P.max(0) + t)


def noise(p, s=1., seed=0):
    """Smooth lumps between -1 and 1."""
    q = p * s; i = np.floor(q).astype(np.int64); f = q - i; f = f * f * (3 - 2 * f); out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                h = ((i[..., 0] + dx) * 374761393 + (i[..., 1] + dy) * 668265263 + (i[..., 2] + dz) * 2147483647 + seed * 974711) & 0xffffffff
                h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff; h = (h ^ (h >> 16)) / 2147483648. - 1
                w = (f[..., 0] if dx else 1 - f[..., 0]) * (f[..., 1] if dy else 1 - f[..., 1]) * (f[..., 2] if dz else 1 - f[..., 2])
                out = out + h * w
    return np.asarray(out, F)


class Part:
    def __init__(s, paint, shapes, k=.02, res=None, keep=1.):
        s.paint, s.k, s.res, s.keep = paint, k, res, keep
        s.shapes = [x for y in shapes for x in (y if isinstance(y, list) else [y])]
        s.lo = np.min([x.lo for x in s.shapes], 0); s.hi = np.max([x.hi for x in s.shapes], 0)

    def f(s, p): return melt(s.shapes, p, s.k)


def moved(parts, by=(0, 0, 0), rot=(0, 0, 0), size=1.):
    by = v3(*by); M = turn(*rot); out = []
    for P in parts:
        Q = Part.__new__(Part); Q.paint, Q.k, Q.res, Q.keep = P.paint, P.k, P.res, P.keep
        Q.f = lambda p, P=P: P.f(((p - by) @ M) / size) * size
        c = np.array([[x, y, z] for x in (P.lo[0], P.hi[0]) for y in (P.lo[1], P.hi[1]) for z in (P.lo[2], P.hi[2])], F)
        c = (c * size) @ M.T + by; Q.lo, Q.hi = c.min(0), c.max(0); Q.shapes = [None]; out.append(Q)
    return out


def bake(parts, res=.016, tris=9000):
    """Meshes, with how much light reaches every point and where a dry brush would catch."""
    out = []; vol = [float(np.prod(P.hi - P.lo) ** (2 / 3)) for P in parts]
    def near(p, floor=True):
        d = np.full(len(p), 9, F)
        for P in parts:
            m = np.all((p > P.lo - .3) & (p < P.hi + .3), 1)
            if m.any(): d[m] = np.minimum(d[m], P.f(p[m]))
        return np.minimum(d, p[:, 1]) if floor else d
    for P, V in zip(parts, vol):
        r = P.res or res; n = np.ceil((P.hi - P.lo) / r).astype(int) + 5; o = P.lo - 2 * r
        ax = [o[i] + np.arange(n[i], dtype=F) * r for i in range(3)]; D = np.empty(n, F)
        for i in range(0, n[0], 24):
            g = np.stack(np.meshgrid(ax[0][i:i + 24], ax[1], ax[2], indexing='ij'), -1); D[i:i + 24] = P.f(g)
        if not (D.min() < 0 < D.max()): print('  empty part', P.paint); continue
        v, t, _, _ = marching_cubes(D, 0, spacing=(r,) * 3); v = (v + o).astype(F)
        want = int(max(160, tris * V * P.keep / sum(vol)))
        if len(t) > want: v, t = fs.simplify(v, t.astype(np.int64), target_reduction=1 - want / len(t), agg=4)
        v = v.astype(F); e = .004
        n_ = np.stack([P.f(v + v3(*(e * (i == k) for k in range(3)))) - P.f(v - v3(*(e * (i == k) for k in range(3)))) for i in range(3)], -1)
        n_ /= np.maximum(norm(n_), 1e-6)[:, None]
        ao = np.zeros(len(v), F); w = 0
        for d_, w_ in ((.03, 1.), (.07, .8), (.14, .6), (.24, .4)):
            ao += w_ * clip(near(v + n_ * d_) / d_, 0, 1); w += w_
        ao /= w; h = .022
        # convex where the surface falls away all round
        a = np.cross(n_, v3(.31, .87, .39)); a /= np.maximum(norm(a), 1e-6)[:, None]; b = np.cross(n_, a)
        edge = sum(P.f(v + d_ * h) for d_ in (a, -a, b, -b)) / 4 / h
        f = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
        if ((f * n_[t].sum(1)).sum(-1)).sum() < 0: t = t[:, ::-1]
        out.append(dict(paint=P.paint, v=v, n=n_, ao=ao, edge=clip(edge * 1.6, 0, 1), t=t))
    return out
