"""A small kit for models without Blender: rounded boxes, turned things, tubes and flat panels, and the file they go into.

Unity's axes: x right, y up, z forward; triangles run clockwise as seen from outside.
Every corner has a paint (rgb), how open it is to the light (a), and a look: smooth, metal, how much it shines by itself, and
which lamp of a chain it is or how much of the player's colour it takes (see Push.cginc).
"""
import struct, zlib
import numpy as np


def rgb(h):
    h = h.lstrip('#')
    return [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]


def paint(colour, smooth=0.6, metal=0.0, glow=0.0, of=0.0):
    return dict(colour=rgb(colour) if isinstance(colour, str) else list(colour), look=(smooth, metal, glow, of))


CHROME = paint('#dfe3ea', 0.90, 1.0)
GOLD = paint('#ffc64a', 0.80, 1.0)
BLACK = paint('#050308', 0.1)


class Mesh:
    def __init__(self):
        self.at, self.way, self.col, self.look, self.uv, self.tris = [], [], [], [], [], []
        self.n = 0

    def add(self, at, way, tris, mat=None, uv=None, open_=1.0, col=None, look=None):
        at = np.asarray(at, np.float32); n = len(at)
        c = np.ones((n, 4), np.float32)
        c[:, :3] = mat['colour'] if col is None else col
        c[:, 3] = open_
        self.at.append(at); self.way.append(np.asarray(way, np.float32)); self.col.append(c)
        self.look.append(np.broadcast_to(np.asarray(mat['look'] if look is None else look, np.float32), (n, 4)).copy())
        self.uv.append(np.zeros((n, 2), np.float32) if uv is None else np.asarray(uv, np.float32))
        tris = np.asarray(tris, np.int64).reshape(-1, 3)
        # Outside is where the corners' own directions point
        p = at[tris]; flat = np.cross(p[:, 1] - p[:, 0], p[:, 2] - p[:, 0])
        wrong = np.sum(flat * self.way[-1][tris].sum(1), 1) < 0
        tris[wrong] = tris[wrong][:, ::-1]
        self.tris.append(tris + self.n)
        self.n += n
        return self

    def box(self, lo, hi, mat, r=0.03, k=2, open_=1.0, sides='xXyYzZ', turn=None):
        """A box with round edges. sides: which it has; small letters are the lower ends."""
        lo, hi = np.array(lo, float), np.array(hi, float)
        r = min(r, (hi - lo).min() / 2 - 1e-4)
        t = np.concatenate([np.linspace(-1, 0, k + 1), np.linspace(0, 1, k + 1)]); far = np.array([0] * (k + 1) + [1] * (k + 1))
        for a in range(3):
            for s in (0, 1):
                if 'xXyYzZ'[a * 2 + s] not in sides:
                    continue
                b, c = (a + 1) % 3, (a + 2) % 3
                U, V = np.meshgrid(np.arange(len(t)), np.arange(len(t)), indexing='ij')
                d = np.zeros(U.shape + (3,)); d[..., a] = s * 2 - 1; d[..., b] = np.tan(t[U] * np.pi / 4); d[..., c] = np.tan(t[V] * np.pi / 4)
                d /= np.linalg.norm(d, axis=-1, keepdims=True)
                p = np.zeros_like(d)
                p[..., a] = lo[a] + r if s == 0 else hi[a] - r
                p[..., b] = np.where(far[U] == 0, lo[b] + r, hi[b] - r); p[..., c] = np.where(far[V] == 0, lo[c] + r, hi[c] - r)
                p = p + d * r
                p, d = p.reshape(-1, 3), d.reshape(-1, 3)
                if turn is not None:
                    mid = (lo + hi) / 2
                    p = (p - mid) @ turn.T + mid; d = d @ turn.T
                self.add(p, d, grid(len(t), len(t)), mat, open_=open_)
        return self

    def lathe(self, profile, mat, at=(0, 0, 0), axis='y', n=32, sharp=35, open_=1.0, uv=None):
        """profile: (radius, height) from the bottom up, seen with the outside to the right."""
        pr = np.array(profile, float)
        for i in range(len(pr) - 1):
            a, b = pr[i], pr[i + 1]
            if np.hypot(*(b - a)) < 1e-6:
                continue
            way = lambda u, w: np.array([w[1] - u[1], -(w[0] - u[0])]) / np.hypot(*(w - u))
            me = way(a, b); na, nb = me, me
            if i > 0 and np.hypot(*(a - pr[i - 1])) > 1e-6:
                o = way(pr[i - 1], a)
                if o @ me > np.cos(np.radians(sharp)): na = (o + me) / np.linalg.norm(o + me)
            if i < len(pr) - 2 and np.hypot(*(pr[i + 2] - b)) > 1e-6:
                o = way(b, pr[i + 2])
                if o @ me > np.cos(np.radians(sharp)): nb = (o + me) / np.linalg.norm(o + me)
            ang = np.linspace(0, 2 * np.pi, n + 1); c, s = np.cos(ang), np.sin(ang)
            p = np.concatenate([np.stack([c * q[0], np.full(n + 1, q[1]), s * q[0]], 1) for q in (a, b)])
            d = np.concatenate([np.stack([c * q[0], np.full(n + 1, q[1]), s * q[0]], 1) for q in (na, nb)])
            if axis == 'x': p, d = p[:, [1, 0, 2]], d[:, [1, 0, 2]]
            if axis == 'z': p, d = p[:, [0, 2, 1]], d[:, [0, 2, 1]]
            self.add(p + np.array(at), d, grid(2, n + 1), mat, open_=open_, uv=uv(p) if uv else None)
        return self

    def ball(self, at, r, mat, n=12, open_=1.0):
        a = np.linspace(-np.pi / 2, np.pi / 2, max(4, n // 2) + 1)
        return self.lathe([(np.cos(t) * r, np.sin(t) * r) for t in a], mat, at, n=n, sharp=180, open_=open_)

    def tube(self, path, r, mat, n=12, open_=1.0, caps=True):
        path = np.array(path, float)
        r = np.broadcast_to(np.asarray(r, float), len(path))
        t = np.gradient(path, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True)
        up = np.array([0, 1, 0]) if abs(t[0][1]) < 0.9 else np.array([1, 0, 0])
        ps, ds = [], []
        ang = np.linspace(0, 2 * np.pi, n + 1)
        for p, d, q in zip(path, t, r):
            a = np.cross(up, d); a /= np.linalg.norm(a); b = np.cross(d, a); up = b
            w = np.cos(ang)[:, None] * a + np.sin(ang)[:, None] * b
            ps.append(p + w * q); ds.append(w)
        self.add(np.concatenate(ps), np.concatenate(ds), grid(len(path), n + 1), mat, open_=open_)
        if caps:
            for e, s in ((0, -1), (-1, 1)):
                m = np.vstack([path[e], ps[e]]); self.add(m, np.repeat([t[e] * s], len(m), 0), [(0, k + 1, k + 2) for k in range(n)], mat, open_=open_)
        return self

    def panel(self, corners, mat, uv=((0, 0), (1, 0), (1, 1), (0, 1)), open_=1.0, cut=(1, 1), looks=None):
        """A flat one from four corners, seen from where they run anticlockwise in uv. looks: a direction its front is on."""
        q = np.array(corners, float); u = np.array(uv, float)
        o = np.broadcast_to(np.asarray(open_, float), 4)
        a, b = np.meshgrid(np.linspace(0, 1, cut[0] + 1), np.linspace(0, 1, cut[1] + 1), indexing='ij')
        w = np.stack([(1 - a) * (1 - b), a * (1 - b), a * b, (1 - a) * b], -1).reshape(-1, 4)
        d = np.cross(q[1] - q[0], q[3] - q[0]); d /= np.linalg.norm(d)
        if looks is not None and d @ np.array(looks) < 0: d = -d
        return self.add(w @ q, np.repeat([d], len(w), 0), grid(cut[0] + 1, cut[1] + 1), mat, uv=w @ u, open_=w @ o)

    def done(self):
        return tuple(np.concatenate(x) for x in (self.at, self.way, self.col, self.look, self.uv, self.tris))


def grid(a, b):
    i, j = np.meshgrid(np.arange(a - 1), np.arange(b - 1), indexing='ij')
    q = (i * b + j).ravel()
    return np.concatenate([np.stack([q, q + 1, q + b], 1), np.stack([q + 1, q + b + 1, q + b], 1)])


def save(path, models):
    """All models in one file, squeezed. PushLook.cs reads it: change both."""
    out = struct.pack('<i', len(models))
    for name, (at, way, col, look, uv, tris) in models.items():
        lo, hi = at.min(0), at.max(0)
        size = np.maximum(hi - lo, 1e-6)
        out += struct.pack('<B', len(name)) + name.encode() + struct.pack('<ii6f', len(at), len(tris) * 3, *lo, *size)
        out += np.round((at - lo) / size * 65535).astype('<u2').tobytes()
        out += np.round(way * 127).astype('i1').tobytes()
        out += np.round(np.clip(col, 0, 1) * 255).astype('u1').tobytes()
        out += np.round(np.clip(look, 0, 1) * 255).astype('u1').tobytes()
        out += uv.astype('<f4').tobytes()
        out += tris.astype('<i4').tobytes()
    squeeze = zlib.compressobj(9, zlib.DEFLATED, -15)
    data = squeeze.compress(out) + squeeze.flush()
    open(path, 'wb').write(data)
    return len(data)


def load(path):
    b = zlib.decompress(open(path, 'rb').read(), -15)
    n, o, all_ = struct.unpack_from('<i', b)[0], 4, {}
    for _ in range(n):
        k = b[o]; name = b[o + 1:o + 1 + k].decode(); o += 1 + k
        nv, ni, *f = struct.unpack_from('<ii6f', b, o); o += 32
        def take(kind, w):
            nonlocal o
            a = np.frombuffer(b, kind, nv * w, o).reshape(nv, w); o += a.nbytes
            return a
        at = take('<u2', 3) / 65535 * np.array(f[3:]) + np.array(f[:3]); way = take('i1', 3) / 127; col = take('u1', 4) / 255; look = take('u1', 4) / 255; uv = take('<f4', 2)
        tris = np.frombuffer(b, '<i4', ni, o).reshape(-1, 3); o += ni * 4
        all_[name] = tuple(x.astype(np.float32) for x in (at, way, col, look, uv)) + (tris,)
    return all_
