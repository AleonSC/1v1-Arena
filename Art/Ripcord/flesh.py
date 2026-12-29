"""What the beasts are sculpted with: flesh that melts together, feathers, fur, horns and skin laid on it, and bones to move it all.

Flesh is a field of distances to balls and limbs, blended where they meet; its skin is pulled out of that. Every shape hangs on a
bone, and whatever is laid on top moves with the flesh under its root.

A bone turns by  a * s + b * s * s + c * k  degrees, with s = sin(time - phase) and k = cos(time - phase): there and back, there
twice as often, and a quarter late, which makes a foot go round instead of to and fro. RipBeast.shader does the same sum.
"""
from base import *
from scipy.ndimage import map_coordinates
from scipy.spatial import cKDTree
from skimage.measure import marching_cubes

V = lambda *a: np.array(a, float)
mix = lambda a, b, t: a + (b - a) * t


def unit(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-9)


def ease(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def paint(c):
    return np.array(rgb(c) if isinstance(c, str) else c, float)


def curve(pts, n):
    """n spots along a smooth way through pts, evenly in their numbering."""
    p = np.asarray(pts, float); p = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    out = []
    for t in np.linspace(0, len(pts) - 1, n):
        i = min(int(t), len(pts) - 2); f = t - i; a, b, c, d = p[i:i + 4]
        out.append(0.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f * f + (3 * b - a - 3 * c + d) * f ** 3))
    return np.array(out)


def noise(p, seed=0):
    """Smooth lumps about 1 across, -1..1."""
    i = np.floor(p).astype(np.int64); f = p - i; f = f * f * (3 - 2 * f); out = 0
    for k in range(8):
        o = np.array([k & 1, k >> 1 & 1, k >> 2 & 1]); q = i + o
        h = (q[..., 0] * 73856093 ^ q[..., 1] * 19349663 ^ q[..., 2] * 83492791 ^ seed * 2654435) & 0xffffff
        h = (h * 1103515245 + 12345 & 0x7fffffff) / 0x40000000 - 1
        out = out + h * np.prod(np.where(o, f, 1 - f), -1)
    return out


def about(axis, deg):
    """Matrices that turn round one axis by each of these angles."""
    k = unit(np.asarray(axis, float)); a = np.radians(np.asarray(deg, float)); K = np.array([[0, -k[2], k[1]], [k[2], 0, -k[0]], [-k[1], k[0], 0]])
    return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * (K @ K)


class Beast:
    def __init__(self, voxel=0.014):
        self.voxel = voxel
        self.bones, self.order, self.flesh, self.bits, self.grooves, self.paints = {}, [], [], [], [], []
        self.rnd = np.random.RandomState(7)
        self.bone('root')

    # ---------------------------------------------------------------- bones

    def bone(self, name, under=None, at=(0, 0, 0), axis=(1, 0, 0), by=(0, 0, 0), phase=0.0, move=((0, 0, 0),) * 3):
        self.bones[name] = dict(under=under or (None if name == 'root' else 'root'), at=V(*at), axis=V(*axis), by=by, phase=phase, move=np.array(move, float)); self.order.append(name)

    def pair(self, name, under, at, axis=(1, 0, 0), by=(0, 0, 0), phase=0.0, apart=False, move=((0, 0, 0),) * 3):
        """One on either side: name + 'l' at +x, name + 'r' mirrored. apart: the second one does it half a turn later, as legs do."""
        for side, s in (('l', 1), ('r', -1)):
            up = under + side if under + side in self.bones else under; way = np.array([-1, 1, -1] if apart and s < 0 else [1, 1, 1])
            self.bone(name + side, up, (at[0] * s, at[1], at[2]), (axis[0], axis[1] * s, axis[2] * s), tuple(np.array(by) * way), phase, np.array(move, float) * [s, 1, 1] * way[:, None])

    def chain(self, name, pts, axis, by, phase=0.0, lag=0.3, under=None):
        """A tail, a neck, an arm: a bone at each of pts but the last. by: one for each, or one for all."""
        for i, p in enumerate(pts[:-1]):
            b = by[i] if isinstance(by, list) else by
            self.bone(f'{name}{i}', f'{name}{i - 1}' if i else under, p, axis, b, phase + lag * i)

    def turn(self, s, k):
        """Where every bone has gone: (turn, shift) each."""
        out = {}
        for n in self.order:
            b = self.bones[n]
            r = about(b['axis'], b['by'][0] * s + b['by'][1] * s * s + b['by'][2] * k)
            t = b['at'] - r @ b['at'] + b['move'][0] * s + b['move'][1] * s * s + b['move'][2] * k
            if b['under']:
                R, T = out[b['under']]; r, t = R @ r, R @ t + T
            out[n] = (r, t)
        return out

    # ---------------------------------------------------------------- flesh

    def limb(self, pts, radii, col, bone, k=0.05, both=False, flat=None, fine=0, tint=None):
        """A run of limbs through pts. bone: its name, or one for each stretch. fine: smooths the way with so many steps between.
        flat: (axis, how much) squashes it. both: its mirror image too, on the bones of that side. tint: colour at the far end."""
        pts = np.asarray(pts, float); radii = np.asarray(radii if np.ndim(radii) else [radii] * len(pts), float)
        names = bone if isinstance(bone, list) else [bone] * (len(pts) - 1)
        if fine:
            n = (len(pts) - 1) * fine + 1; at_ = np.linspace(0, len(pts) - 1, n)
            names = [names[min(int(t), len(names) - 1)] for t in at_[:-1]]; radii = np.interp(at_, range(len(pts)), radii); pts = curve(pts, n)
        a, b = paint(col), paint(tint or col)
        cols = [mix(a, b, i / max(1, len(pts) - 2)) for i in range(len(pts) - 1)]
        for s in ((1, -1) if both else (1,)):
            q = pts * [s, 1, 1]
            self.flesh.append(dict(kind='limb', a=q[:-1], b=q[1:], ra=radii[:-1], rb=radii[1:], cols=cols, k=k, flat=flat and (unit(V(*flat[0]) * [s, 1, 1]), flat[1]),
                                   bones=[self.side(n, s) if both else n for n in names]))

    def guide(self, pts, bones, both=False):
        """Nothing to see: only what things laid near it move with."""
        self.limb(pts, 0.01, '#000000', bones, both=both)
        for f in self.flesh[-2 if both else -1:]: f['ghost'] = True

    def ball(self, c, r, col, bone, k=0.05, turn=(0, 0, 0), both=False):
        r = np.broadcast_to(np.asarray(r, float), 3)
        for s in ((1, -1) if both else (1,)):
            m = np.array(kit.turn(turn[0], turn[1] * s, turn[2] * s).to_3x3())
            self.flesh.append(dict(kind='ball', c=V(*c) * [s, 1, 1], r=r, m=m, cols=[paint(col)], k=k, bones=[self.side(bone, s) if both else bone]))

    def cut(self, c, r, both=False, k=0.03, turn=(0, 0, 0)):
        """Takes a ball away: an eye socket, a mouth."""
        self.ball(c, r, '#000000', 'root', k, turn, both)
        for f in self.flesh[-2 if both else -1:]: f['cut'] = True

    def side(self, name, s):
        return name + ('l' if s > 0 else 'r') if name + 'l' in self.bones else name

    def far(self, f, p):
        """How far each of p is from one shape, for each of its stretches."""
        if f['kind'] == 'ball':
            q = (p - f['c']) @ f['m']; a, b = np.linalg.norm(q / f['r'], axis=-1), np.linalg.norm(q / f['r'] ** 2, axis=-1)
            return (a * (a - 1) / np.maximum(b, 1e-6))[None]
        out = []
        for a, b, ra, rb in zip(f['a'], f['b'], f['ra'], f['rb']):
            q, d = p - a, b - a; t = np.clip(q @ d / max(d @ d, 1e-9), 0, 1); w = q - t[..., None] * d; less = 1.0
            if f['flat']:
                x, how = f['flat']; w = w + (w @ x)[..., None] * x * (1 / how - 1); less = min(1.0, how) ** 0.5
            out.append((np.linalg.norm(w, axis=-1) - (ra + (rb - ra) * t)) * less)
        return np.array(out)

    def box(self, f):
        if f['kind'] == 'ball': return f['c'] - f['r'].max(), f['c'] + f['r'].max()
        r = np.maximum(f['ra'], f['rb'])[:, None] * (f['flat'] and max(1, f['flat'][1]) or 1)
        return np.minimum(f['a'], f['b']).min(0) - r.max(), np.maximum(f['a'], f['b']).max(0) + r.max()

    def field(self):
        solid = [f for f in self.flesh if not f.get('cut') and not f.get('ghost')]
        lo = np.min([self.box(f)[0] for f in solid], 0) - 0.06; hi = np.max([self.box(f)[1] for f in solid], 0) + 0.06
        h = self.voxel; n = np.ceil((hi - lo) / h).astype(int) + 1
        d = np.full(n, 0.5, np.float32); axes = [lo[i] + h * np.arange(n[i]) for i in range(3)]
        for f in self.flesh:
            if f.get('ghost'): continue
            a, b = self.box(f); m = f['k'] + 0.05
            i0 = np.maximum(np.floor((a - m - lo) / h).astype(int), 0); i1 = np.minimum(np.ceil((b + m - lo) / h).astype(int) + 1, n)
            where = tuple(slice(*q) for q in zip(i0, i1))
            p = np.stack(np.meshgrid(*(axes[i][where[i]] for i in range(3)), indexing='ij'), -1).astype(np.float32)
            e = self.far(f, p).min(0); was = d[where]; k = f['k']
            if f.get('cut'): e = -e; d[where] = np.maximum(was, e) + np.maximum(k - np.abs(was - e), 0) ** 2 / (4 * k)
            else: d[where] = np.minimum(was, e) - np.maximum(k - np.abs(was - e), 0) ** 2 / (4 * k)
        near = np.abs(d) < 0.06
        if self.grooves:
            p = np.stack([axes[i][w] for i, w in enumerate(np.nonzero(near))], -1); more = sum(g(p) for g in self.grooves); d[near] += more.astype(np.float32)
        return d, lo

    def skin(self, faces, keep=None):
        """The flesh's own surface. faces: how many triangles. keep(p): 0..1, where it should lose the fewest of them."""
        d, lo = self.field(); h = self.voxel
        v, f, _, _ = marching_cubes(d, 0.0)
        me = bpy.data.meshes.new('skin'); me.from_pydata((v * h + lo).tolist(), [], f[:, ::-1].tolist()); ob = kit.temp(me)
        mod = ob.modifiers.new('less', 'DECIMATE'); mod.ratio = min(1, faces / len(f))
        if keep:
            g = ob.vertex_groups.new(name='g')
            w = 1 - keep(v * h + lo); lv = np.round(w * 8) / 8
            for x in np.unique(lv): g.add(np.nonzero(lv == x)[0].tolist(), float(x), 'REPLACE')
            mod.vertex_group, mod.vertex_group_factor = 'g', 3.0
        me = kit.evaluated(ob); me.calc_loop_triangles()
        p = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', p); p = p.reshape(-1, 3)
        t = np.empty(len(me.loop_triangles) * 3, 'i4'); me.loop_triangles.foreach_get('vertices', t); t = t.reshape(-1, 3)
        bpy.data.meshes.remove(me)
        slopes = np.gradient(d)
        for _ in range(2):  # back onto the surface, which taking triangles away has cut into
            q = ((p - lo) / h).T; n = unit(np.stack([map_coordinates(s, q, order=1, mode='nearest') for s in slopes], -1))
            p = p - n * np.clip(map_coordinates(d, q, order=1, mode='nearest'), -h, h)[:, None] * 0.8
        flat = np.cross(p[t[:, 1]] - p[t[:, 0]], p[t[:, 2]] - p[t[:, 0]])
        if (flat * n[t].sum(1)).sum() < 0: t = t[:, ::-1]
        c = self.colours(p)
        self.body = dict(v=p, n=n, c=c, t=t, w=self.weights(p), ph=self.when(p), glow=np.zeros(len(p)), wisp=np.zeros(len(p)), lag=np.zeros(len(p)))
        self.bits.insert(0, self.body)
        self.near = cKDTree(p)
        return p, n

    def shares(self, p, soft, seen=False):
        """How much each stretch of flesh has to say at p."""
        rows, bones, cols = [], [], []
        for f in self.flesh:
            if f.get('cut') or seen and f.get('ghost'): continue
            rows.append(self.far(f, p)); bones += f['bones']; cols += f['cols'] if len(f['cols']) == len(f['bones']) else f['cols'] * len(f['bones'])
        d = np.concatenate(rows); w = np.exp(-(d - d.min(0)) / soft)
        return w / w.sum(0), bones, cols

    def weights(self, p, soft=0.03):
        w, bones, _ = self.shares(p, soft); out = np.zeros((len(p), len(self.order)))
        for r, b in zip(w, bones): out[:, self.order.index(b)] += r
        return out

    def when(self, p):
        """The phase there: it changes more gently than the weights, or a wing would break at its elbow."""
        return self.weights(p, 0.11) @ np.array([self.bones[b]['phase'] for b in self.order])

    def only(self, bone, n):
        out = np.zeros((n, len(self.order))); out[:, self.order.index(bone)] = 1
        return out

    def colours(self, p, soft=0.022):
        w, _, cols = self.shares(p, soft, True)
        return w.T @ np.array(cols)

    # ---------------------------------------------------------------- what lies on it

    def lay(self, v, n, c, t, w, glow=0.0, wisp=0.0, lag=0.0, ph=None, bare=False):
        """w: weights, or the name of a bone, or spots of the flesh to move with. ph: when it moves; as its first corner's place does otherwise. bare: nothing burns round it."""
        k = len(v); flat = lambda a: np.broadcast_to(np.asarray(a, float), k).copy()
        if isinstance(w, str): ph = self.bones[w]['phase'] if ph is None else ph; w = self.only(w, k)
        elif w.shape[1] == 3: ph = self.when(w) if ph is None else ph; w = self.weights(w)
        w = np.broadcast_to(w, (k, w.shape[1])); ph = flat(self.when(v[:1]) if ph is None else ph)
        t = np.asarray(t, int); tri = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); wrong = (tri * n[t].sum(1)).sum(1) < 0
        t[wrong] = t[wrong][:, ::-1]
        self.bits.append(dict(v=v, n=unit(n), c=np.broadcast_to(np.asarray(c, float), (k, 3)).copy(), t=t, w=w, ph=ph, glow=flat(glow), wisp=flat(wisp) + 2 * bare, lag=flat(lag)))

    def spread(self, gap, where, tries=30000):
        """Spots on the flesh about `gap` apart: (spot, straight out). where(p, n): how likely one is there; gap may be a function of p too."""
        b = self.body; q = b['v'][b['t']]; area = np.linalg.norm(np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0]), axis=1)
        i = self.rnd.choice(len(area), tries, p=area / area.sum()); u = self.rnd.rand(tries, 2); u = np.where(u.sum(1, keepdims=True) > 1, 1 - u, u)
        k = np.stack([1 - u.sum(1), u[:, 0], u[:, 1]], 1)[..., None]
        p, n = (q[i] * k).sum(1), unit((b['n'][b['t'][i]] * k).sum(1))
        on = where(p, n) > self.rnd.rand(tries); p, n = p[on], n[on]
        g = gap(p) if callable(gap) else np.full(len(p), gap)
        tree, gone, out = cKDTree(p), np.zeros(len(p), bool), []
        for j in range(len(p)):
            if gone[j]: continue
            out.append(j); gone[tree.query_ball_point(p[j], g[j])] = True
        return p[out], n[out]

    def blades(self, root, way, up, long, wide, base, tip, shape='feather', bend=0.0, thick=0.12, steps=5, both=False, wisp=0.0, lag=0.0, glow=0.0, hold=None, ridge=1.0):
        """Feathers, locks of fur, scales, spines: many at once. way: where they point, up: which side is out. bend: how far the tip
        curls towards up, in lengths. both: has an underside. hold: what they move with (their roots otherwise)."""
        root = np.atleast_2d(np.asarray(root, float)); m = len(root); full = lambda a, d: np.broadcast_to(np.asarray(a, float), (m, d) if d else (m,)).copy()
        way, up = unit(full(way, 3)), full(up, 3); up = unit(up - (up * way).sum(1, keepdims=True) * way); side = np.cross(way, up)
        long, wide, bend = full(long, 0), full(wide, 0), full(bend, 0); a, b = full(paint(base), 3), full(paint(tip), 3)
        t = np.linspace(0, 1, steps + 1)
        prof = {'feather': np.sin(np.pi * np.clip(t * 0.86 + 0.14, 0, 1) ** 0.9) ** 0.75, 'lock': (1 - t) ** 0.62 * (0.75 + 0.25 * np.sin(np.pi * t)), 'scale': np.sqrt(np.clip(1 - np.clip(t * 1.6 - 0.6, 0, 1) ** 2, 0, 1)),
                'spine': 1 - t, 'flame': np.sin(np.pi * np.clip(t * 0.78 + 0.22, 0, 1)) ** 1.0}[shape]
        prof[-1] = 0.02
        mid = root[:, None] + way[:, None] * (t * long[:, None])[..., None] + up[:, None] * (t * t * (long * bend)[:, None])[..., None]
        run = unit(way[:, None] + up[:, None] * (2 * t * bend[:, None])[..., None]); out = unit(up[:, None] - run * (up[:, None] * run).sum(-1, keepdims=True))
        w = (prof * wide[:, None] * 0.5)[..., None]; s = side[:, None]; high = w * thick * 2 * ridge
        rows = [mid - s * w, mid + out * high, mid + s * w]; ways = [unit(out - s * 0.9), out, unit(out + s * 0.9)]
        k = steps + 1; idx = lambda i, j: j * k + i
        quads = [(idx(i, j), idx(i, j + 1), idx(i + 1, j + 1), idx(i + 1, j)) for j in (0, 1) for i in range(steps)]
        one = np.array([(q[0], q[1], q[2]) for q in quads] + [(q[0], q[2], q[3]) for q in quads])
        shade_ = np.stack([np.full(k, 0.82), np.full(k, 1.12), np.full(k, 0.82)])  # its quill catches the light
        c = mix(a[:, None], b[:, None], (t ** 1.3)[None, :, None]); c = np.stack([c * shade_[j][None, :, None] for j in range(3)], 1)
        v, n = np.stack(rows, 1), np.stack(ways, 1); along = np.broadcast_to(t, (m, 3, k))
        if both:
            under = np.stack([rows[0], mid - out * high * 0.4, rows[2]], 1); v = np.concatenate([v, under], 1)
            n = np.concatenate([n, np.stack([unit(-out - s * 0.5), -out, unit(-out + s * 0.5)], 1)], 1); c = np.concatenate([c, c * 0.8], 1); along = np.broadcast_to(t, (m, 6, k)); one = np.vstack([one, one + 3 * k])
        per = v.shape[1] * k; tris = (one[None] + np.arange(m)[:, None, None] * per).reshape(-1, 3)
        held = self.weights(root) if hold is None else self.only(hold, m) if isinstance(hold, str) else hold if hold.shape[1] != 3 else self.weights(hold)
        al = along.reshape(-1); full2 = lambda a: np.repeat(full(a, 0), per)
        self.lay(v.reshape(-1, 3), n.reshape(-1, 3), np.clip(c.reshape(-1, 3), 0, 1), tris, np.repeat(held, per, 0), full2(glow) * al, full2(wisp) * ease(al, 0.25, 1), full2(lag) * al ** 1.5, np.repeat(full(self.bones[hold]['phase'], 0) if isinstance(hold, str) else self.when(root if hold is None or hold.shape[1] != 3 else hold), per), True)

    def horn(self, pts, radii, base, tip=None, hold='root', seg=8, fine=3, both=False, flat=1.0, glow=0.0, wisp=0.0, lag=0.0, rings=0.0, shine_from=0.0, bare=False, facet=False):
        """A bent, tapering pipe: horns, claws, tusks, antlers, arms of light. rings: how deep it is ringed. shine_from: where along it the glow starts. facet: cut like a crystal."""
        n = (len(pts) - 1) * fine + 1
        rad = np.interp(np.linspace(0, len(pts) - 1, n), range(len(pts)), radii); way = curve(pts, n); t = np.linspace(0, 1, n)
        if rings: rad = rad * (1 - rings * (np.arange(n) % 2))
        for s in ((1, -1) if both else (1,)):
            p = way * [s, 1, 1]; run = unit(np.gradient(p, axis=0)); side = np.cross(run[0], [0, 0, 1] if abs(run[0][2]) < 0.9 else [0, 1, 0]); vs, ns = [], []
            for i in range(n):
                side = unit(side - run[i] * (side @ run[i])); other = np.cross(run[i], side); a = np.arange(seg) * math.tau / seg
                ring = np.cos(a)[:, None] * side + np.sin(a)[:, None] * other * flat; vs.append(p[i] + ring * rad[i]); ns.append(unit(np.cos(a)[:, None] * side * flat + np.sin(a)[:, None] * other))
            v = np.concatenate(vs + [p[-1:] + run[-1] * rad[-1] * 0.6]); nn = np.concatenate(ns + [run[-1:]]); al = np.append(np.repeat(t, seg), 1.0)
            tr = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg) for i in range(n - 1) for j in range(seg)] + [(i * seg + j, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(n - 1) for j in range(seg)]
            tr += [((n - 1) * seg + j, (n - 1) * seg + (j + 1) % seg, n * seg) for j in range(seg)]
            c = mix(paint(base), paint(tip or base), al[:, None] ** 0.8)
            h = hold if not isinstance(hold, str) else self.side(hold, s) if both else hold
            if not isinstance(h, str): h = np.concatenate([np.repeat(h[np.minimum((t * (len(h) - 1) + 0.5).astype(int), len(h) - 1)], seg, 0), h[-1:]]) * ([s, 1, 1] if h.shape[1] == 3 else 1)
            tr = np.array(tr)
            if facet:
                bare = True
                f = v[tr]; m = unit(np.cross(f[:, 1] - f[:, 0], f[:, 2] - f[:, 0])); m *= np.sign((m * nn[tr].sum(1)).sum(1, keepdims=True)); q = tr.ravel(); h = h if isinstance(h, str) or len(h) == 1 else h[q]
                v, nn, c, al, tr = f.reshape(-1, 3), np.repeat(m, 3, 0), c[q], al[q], np.arange(len(q)).reshape(-1, 3)
            self.lay(v, nn, c, tr, h, glow * ease(al, shine_from, 1) if shine_from else glow, wisp * ease(al, 0.2, 1), lag * al, bare=bare or max(radii) < 0.028)

    def bead(self, c, r, col, hold, glow=0.0, both=False, turn=(0, 0, 0), seg=10, ph=None):
        """An eye, a gem, a sucker."""
        r = np.broadcast_to(np.asarray(r, float), 3); a, b = np.meshgrid(np.arange(seg) * math.tau / seg, np.linspace(0, math.pi, seg // 2 + 1)); p = np.stack([np.sin(b) * np.cos(a), np.sin(b) * np.sin(a), np.cos(b)], -1).reshape(-1, 3)
        tr = [(i * seg + j, i * seg + (j + 1) % seg, (i + 1) * seg + (j + 1) % seg) for i in range(seg // 2) for j in range(seg)] + [(i * seg + j, (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j) for i in range(seg // 2) for j in range(seg)]
        for s in ((1, -1) if both else (1,)):
            m = np.array(kit.turn(turn[0], turn[1] * s, turn[2] * s).to_3x3())
            self.lay((p * r) @ m.T + V(*c) * [s, 1, 1], unit(p / r) @ m.T, paint(col), np.array(tr), self.side(hold, s) if both and isinstance(hold, str) else hold, glow, ph=ph, bare=True)

    def sheet(self, grid, col, hold, ph, glow=0.0, wisp=0.0, lag=0.0, thick=0.006):
        """Skin stretched over a grid of spots [row][column], seen from both sides. col, glow, wisp, lag: one, or one for each spot. hold, ph: weights and when, for each."""
        a, b = grid.shape[:2]; full = lambda x, d: np.broadcast_to(np.asarray(x, float), (a, b, d) if d else (a, b)).reshape((-1, d) if d else -1)
        n = unit(np.cross(np.gradient(grid, axis=0), np.gradient(grid, axis=1))); i = np.arange(a * b).reshape(a, b); q = [i[:-1, :-1].ravel(), i[1:, :-1].ravel(), i[1:, 1:].ravel(), i[:-1, 1:].ravel()]
        t = np.vstack([np.stack([q[0], q[1], q[2]], 1), np.stack([q[0], q[2], q[3]], 1)])
        for s in (1, -1):
            self.lay((grid + n * thick * s).reshape(-1, 3), (n * s).reshape(-1, 3), full(col, 3), t.copy(), hold.reshape(a * b, -1), full(glow, 0), full(wisp, 0), full(lag, 0), ph.reshape(-1), True)

    def plate(self, c, out, r, high, col, top, hold, sides=6, turn=0.0, up=None, inner=0.72, glow_edge=0.0, long=1.0):
        """An armoured scute: a low, bevelled n-gon standing on c."""
        out = unit(V(*out)); x = unit(np.cross(out, up if up is not None else ([0, 0, 1] if abs(out[2]) < 0.9 else [0, 1, 0]))); y = np.cross(out, x); a = np.radians(turn) + (np.arange(sides) + 0.5) * math.tau / sides
        ring = lambda k, h: np.asarray(c) + np.outer(np.cos(a) * r * k, x) + np.outer(np.sin(a) * r * k * long, y) + out * h
        flat = np.outer(np.cos(a), x) + np.outer(np.sin(a), y); v, n, cc, gl, tr = [], [], [], [], []
        rows = [(ring(1.0, -0.5 * high), flat, 0.45, glow_edge), (ring(0.97, 0.35 * high), flat + out * 0.4, 0.8, 0), (ring(inner, 0.85 * high), out * 1.2 + flat * 0.7, 1.0, 0), (ring(inner * 0.45, high), out * 2 + flat * 0.4, 1.0, 0)]
        for k, (p, nn, s, g) in enumerate(rows):
            v.append(p); n.append(unit(nn)); cc.append(np.tile(mix(paint(col), paint(top), k / 3) * s, (sides, 1))); gl.append(np.full(sides, g))
            if k: tr += [((k - 1) * sides + j, (k - 1) * sides + (j + 1) % sides, k * sides + (j + 1) % sides) for j in range(sides)] + [((k - 1) * sides + j, k * sides + (j + 1) % sides, k * sides + j) for j in range(sides)]
        v.append(np.asarray(c)[None] + out * high * 1.02); n.append(out[None]); cc.append(paint(top)[None]); gl.append([0]); tr += [(3 * sides + j, 3 * sides + (j + 1) % sides, 4 * sides) for j in range(sides)]
        self.lay(np.concatenate(v), np.concatenate(n), np.concatenate(cc), np.array(tr), hold, np.concatenate(gl))

    # ---------------------------------------------------------------- done

    def finish(self, name, size=1.0, dark=0.75, reach=0.22, rays=26):
        """One Blender object, with its movement in its texture coordinates as RipBeast.shader wants it."""
        off = np.cumsum([0] + [len(b['v']) for b in self.bits]); cat = lambda k: np.concatenate([b[k] for b in self.bits])
        v, n, c, w, ph, glow, wisp, lag = (cat(k) for k in ('v', 'n', 'c', 'w', 'ph', 'glow', 'wisp', 'lag')); t = np.concatenate([b['t'] + o for b, o in zip(self.bits, off)])
        for f in self.paints: c, glow, wisp = f(v, n, c, glow, wisp)
        # dark where it is tucked away
        tree = BVHTree.FromPolygons(v.tolist(), t.tolist()); ways = unit(np.random.RandomState(4).normal(size=(rays, 3))); open_ = np.empty(len(v)); up = 0.35 + 0.65 * ease(ways[:, 2], -0.7, 0.5)
        for i in range(len(v)):
            k = ways @ n[i]; lost = total = 0.0; p = Vector(v[i] + n[i] * 0.012)
            for j in np.nonzero(k > 0.08)[0]:
                total += k[j] * up[j]; hit = tree.ray_cast(p, Vector(ways[j]), reach)
                if hit[0] is not None: lost += k[j] * up[j] * (1 - 0.6 * hit[3] / reach)
            open_[i] = 1 - dark * min(1, 1.15 * lost / max(total, 1e-6))
        c = np.clip(c * mix(open_[:, None], 1, glow[:, None]), 0, 1)
        phase = ph + lag
        def pose(s, k):
            out = 0
            for i, (r, m) in enumerate(self.turn(s, k).values()): out = out + w[:, i:i + 1] * (v @ r.T + m)
            return out
        rest, a, b, x, y = pose(0, 0), pose(1, 0), pose(-1, 0), pose(0, 1), pose(0, -1)
        one, two, three = ((a - b) / 2 * size, ((a + b) / 2 - rest) * size, (x - y) / 2 * size); rest = rest * size; low = min(p[:, 2].min() for p in (rest, rest + one + two, rest - one + two))
        rest = rest - [0, 0, low]; tall = rest[:, 2].max()
        me = bpy.data.meshes.new(name); me.from_pydata(rest.tolist(), [], t.tolist()); vi = t.ravel()
        for i, (p, q) in enumerate(((phase, rest[:, 2] / tall), (one[:, 0], one[:, 1]), (one[:, 2], two[:, 0]), (two[:, 1], two[:, 2]), (three[:, 0], three[:, 1]), (three[:, 2], wisp))):
            me.uv_layers.new(name=f'UV{i}').data.foreach_set('uv', np.stack([p, q], 1)[vi].astype(np.float32).ravel())
        me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color_srgb', np.concatenate([c, glow[:, None]], 1)[vi].astype(np.float32).ravel())
        me.polygons.foreach_set('use_smooth', [True] * len(t)); me.normals_split_custom_set(n[vi].tolist())
        me.materials.append(kit.material('Plastic')); me.update()
        ob = bpy.data.objects.new('Beast_Spirit', me); bpy.context.scene.collection.objects.link(ob)
        ob['moves'] = np.stack([one, two, three]).astype(float).ravel().tolist()
        wide = rest.max(0) - rest.min(0)
        print(f'   {name}: {len(t)} triangles, moves up to {np.linalg.norm(one, axis=1).max():.2f}, size {wide.round(2)}, high {tall:.2f}', flush=True)
        return ob
