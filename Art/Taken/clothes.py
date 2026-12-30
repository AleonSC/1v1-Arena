"""What people are dressed with: clothes, straps and pen creases that are laid on a body, wherever its skin happens to be. And how long the
bones are, which is in TakenPose.cs too."""
from yard import *
from inks import I
from mathutils.bvhtree import BVHTree

#          upper arm, forearm, thigh, shin, hip, hip to shoulder, shoulder's width, hip to neck
FARMER = dict(upper=0.28, fore=0.26, thigh=0.42, shin=0.42, hip=0.93, shoulder=0.43, wide=0.215, neck=0.555, hips=0.095)
ALIEN = dict(upper=0.38, fore=0.42, thigh=0.53, shin=0.54, hip=1.14, shoulder=0.47, wide=0.185, neck=0.60, hips=0.085)
PI = math.pi


def spline(q, n=8):
    """A smooth way through some points, each a tuple."""
    q = [np.array(p, float) for p in q]; q = [2 * q[0] - q[1]] + q + [2 * q[-1] - q[-2]]; out = []
    for a, b, c, d in zip(q, q[1:], q[2:], q[3:]):
        for i in range(n): t = i / n; out.append(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return out + [q[-2]]


class Skin:
    """The outside of some of a part's pieces. A spot on it is an angle (0 the front or, on a limb, +y; quarter of a turn: +x) and a height."""
    def __init__(self, p, part, kinds, limb=False, mid=(0, 0)):
        v, f = [], []
        for k in kinds:
            b = p.bins[(part, k)]; n = len(v); v += b['v']; f += [[i + n for i in q] for q in b['f']]
        self.tree = BVHTree.FromPolygons(v, f); self.limb, self.mid, self.p, self.part = limb, mid, p, part

    def way(self, a): return Vector((math.sin(a), math.cos(a), 0)) if self.limb else Vector((math.sin(a), 0, math.cos(a)))
    def axis(self, h): return Vector((self.mid[0], self.mid[1], h)) if self.limb else Vector((self.mid[0], h, self.mid[1]))

    def at(self, a, h, out=0.0):
        """In the game's axes."""
        c, w = self.axis(h), self.way(a); g = G(*w); hit, _, _, far = self.tree.ray_cast(G(*(c + w * 0.7)), -g, 0.7)
        return c + w * ((0.7 - far if hit else 0.02) + out)

    def cloth(self, low, high, out, kind, col, seg=48, rows=10, arc=(-PI, PI), rim=0.0, rimcol=None, rimkind=None, smooth=3, flare=None, **k):
        """Something worn: from low(a) to high(a), `out` off the skin. flare(a, t): how much further out. rim: how thick its edges are."""
        low, high = (f if callable(f) else (lambda a, v=f: v) for f in (low, high)); whole = arc[1] - arc[0] > 2 * PI - 1e-6; n = seg if whole else seg + 1
        ang = [arc[0] + (arc[1] - arc[0]) * i / seg for i in range(n)]; r = np.zeros((rows + 1, n)); hs = np.zeros((rows + 1, n))
        for j in range(rows + 1):
            for i, a in enumerate(ang):
                h = low(a) + (high(a) - low(a)) * j / rows; hs[j, i] = h; r[j, i] = (self.at(a, h) - self.axis(h)).length
        for _ in range(smooth):  # cloth doesn't go into every hollow
            left, right = (np.roll(r, 1, 1), np.roll(r, -1, 1)) if whole else (np.concatenate([r[:, :1], r[:, :-1]], 1), np.concatenate([r[:, 1:], r[:, -1:]], 1)); down, up = np.concatenate([r[:1], r[:-1]]), np.concatenate([r[1:], r[-1:]]); r = np.maximum(r, (left + right + up + down) / 4)
        put = lambda j, i, o: self.axis(hs[j, i]) + self.way(ang[i]) * (r[j, i] + o + (flare(ang[i], j / rows) if flare else 0))
        vs = [G(*put(j, i, out)) for j in range(rows + 1) for i in range(n)]; m = seg; fs = []
        for j in range(rows):
            for i in range(m): b = (i + 1) % n; fs.append((j * n + i, j * n + b, j * n + n + b, j * n + n + i))
        w = G(*self.way(ang[fs[len(fs) // 2][0] % n])); f = fs[len(fs) // 2]; no = (vs[f[1]] - vs[f[0]]).cross(vs[f[2]] - vs[f[0]])
        if no.dot(w) < 0: fs = [q[::-1] for q in fs]
        if k.pop('both', False): fs += [q[::-1] for q in fs]
        self.p.mesh(vs, fs, kind, col, smooth=70, **k)
        if rim:
            for j in (0, rows):
                line = [G(*put(j, i, out - rim * 0.4)) for i in range(n)] + ([G(*put(j, 0, out - rim * 0.4))] if whole else []); self.p.tube(line, rim, rimkind or kind, rimcol or col, seg=6)
            if not whole:
                for i in (0, n - 1): self.p.tube([G(*put(j, i, out - rim * 0.4)) for j in range(rows + 1)], rim, rimkind or kind, rimcol or col, seg=6)
        return put

    def strap(self, spots, wide, out, kind, col, thick=0.010, n=8, **k):
        """A band laid along (angle, height) or, off the skin, along points of three."""
        path = [Vector(q) for q in spline([tuple(self.at(*q, out)) if len(q) == 2 else q for q in spots], n)]; vs = []
        for i, q in enumerate(path):
            t = (path[min(i + 1, len(path) - 1)] - path[max(i - 1, 0)]).normalized(); c = self.axis(q.z if self.limb else q.y); o = q - c; o = o - t * o.dot(t)
            if len(spots[0]) == 2 and abs(t.y) < 0.75 and q.y > 0.47 and not self.limb: o = o + Vector((0, 0.3, 0)); o = o - t * o.dot(t)
            o.normalize(); s = t.cross(o); vs += [q - s * wide / 2 - o * thick, q - s * wide / 2, q + s * wide / 2, q + s * wide / 2 - o * thick]
        bm = bmesh.new(); vs = [bm.verts.new(G(*v)) for v in vs]; m = len(path)
        for i in range(m - 1):
            for j in range(4): bm.faces.new((vs[i * 4 + j], vs[i * 4 + (j + 1) % 4], vs[i * 4 + 4 + (j + 1) % 4], vs[i * 4 + 4 + j]))
        bm.faces.new(vs[:4]); bm.faces.new(vs[-4:][::-1]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); self.p.add(bm, kind, col, smooth=50, **k)

    def crease(self, spots, r=0.0035, out=0.001, col=None):
        """A stroke of the pen, thin at both ends."""
        path = spline(spots, 5); m = len(path) - 1
        self.p.tube([G(*self.at(a, h, out)) for a, h in path], [r * (0.15 + 0.85 * math.sin(PI * i / m) ** 0.7) for i in range(m + 1)], 'Plain', col or I('eye'), seg=5)

    def button(self, a, h, r, out, kind, col, deep=0.4, seg=12):
        q = self.at(a, h, out); w = self.way(a); self.p.ball(G(*q), (r, r, r * deep), kind, col, seg=seg, rot=tuple(math.degrees(x) for x in G(*w).to_track_quat('Z', 'Y').to_euler()))


def bigger(p, part, k, mid=(0, 0, 0)):
    c = G(*mid); k = k if isinstance(k, tuple) else (k, k, k); k = (k[0], k[2], k[1])
    for (q, _), b in p.bins.items():
        if q == part: b['v'] = [tuple(c[i] + (v[i] - c[i]) * k[i] for i in range(3)) for v in b['v']]


def checked(p, torso=0.17, limb=0.06):
    """Where on the cloth a spot is, for the shader's checks."""
    for (part, mat), b in p.bins.items():
        if mat == 'Check':
            for k, i in enumerate(i for f in b['f'] for i in f):
                x, y, z = -b['v'][i][0], b['v'][i][2], -b['v'][i][1]
                b['uv'][k] = (abs(math.atan2(x, z)) * torso, y) if part == 'Torso' else (abs(math.atan2(x, y)) * limb, z)


def along(p, profile, kind, col, seg=24, **k):
    """Something round a limb: (radius, how far down it)."""
    p.lathe(profile, kind, col, c=G(0, 0, 0), rot=(90, 0, 0), seg=seg, caps=False, **k)


def hoop(p, z, r, thick, kind, col, seg=22): p.ring(G(0, 0, z), r, thick, kind, col, seg=seg, sides=6, rot=(90, 0, 0))


def eye(p, s, mid, size, look=(0, 0), pupil=0.4, white='white', dark='eye', lid=None, lidcol=None, low=None):
    """An eyeball with a pupil on it, and lids: lid, low are how far they've come down or up, 0 to 1."""
    mid = Vector(mid); p.ball(G(*mid), size, 'Plain', I(white), seg=18, gloss=0.1); d = Vector((look[0], look[1], 1)).normalized()
    r = size * pupil; p.ball(G(*(mid + d * (size * 0.93))), (r, r * 0.35, r * 1.1), 'Plain', I(dark), seg=12, gloss=0.1); p.ball(G(*(mid + d * size * 1.05 + Vector((-r * 0.35, r * 0.45, 0)))), r * 0.28, 'Plain', I('white'), seg=8, gloss=0.1)
    for much, sign in ((lid, 1), (low, -1)):
        if much is not None:
            # half a ball that's a little larger, turned down over the eye
            n, m = 16, 6; vs, fs = [], []; tilt = (0.5 - much) * 1.9
            for j in range(m + 1):
                for i in range(n + 1):
                    b = PI * i / n; e = tilt + (PI / 2 + 0.5 - tilt) * j / m; q = Vector((math.cos(b), 0, 0)) + Vector((0, math.sin(e), math.cos(e))) * math.sin(b); vs.append(G(*(mid + Vector((q.x, q.y * sign, q.z)) * size * 1.13)))
            for j in range(m):
                for i in range(n): a = j * (n + 1) + i; fs.append((a, a + 1, a + n + 2, a + n + 1))
            p.mesh(vs, fs + [f[::-1] for f in fs], 'Skin', lidcol, smooth=80)


def limbs(p, joints):
    """joints: part -> shapes for soft() with its other arguments."""
    for part, (shapes, mat, col, k) in joints.items():
        p.part = part
        p.soft(shapes, mat, col, **k)
