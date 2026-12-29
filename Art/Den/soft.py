"""Soft, smooth shapes, and what makes them bend.

A shape is a function: given many points at once it says how far each is from the surface, below 0 on the inside. join() melts two
shapes into one, thick() makes one fatter all round: a shirt is the trunk a little thicker, so it can never lie inside it. skinned()
turns a shape into a mesh whose normals come from the shape itself, so it looks round however few faces it has.

Everything that bends is made with the hips at 0, arms and legs a little out (Rig.cs: RestAt, RestTurn). weights() says how much each
bone moves a spot. It only depends on where the spot is, so whatever lies on top of something else stays on top of it.
"""
from base import *
from bend import BONES, N, matrices, moved, packed
from scipy.interpolate import PchipInterpolator

B = PLAN['body']
S45 = math.sin(math.radians(B['armout'])); C45 = math.cos(math.radians(B['armout']))
SL = math.sin(math.radians(B['legout'])); CL = math.cos(math.radians(B['legout']))
WAIST, NECK = B['waist'], B['waist'] + B['neck']
SHOULDER = np.array((B['shoulderout'], 0, B['waist'] + B['shoulder'])); ALONG = np.array((S45, 0, -C45))   # on the +x side; the other one is its mirror image
HIP = np.array((B['hipout'], 0, -B['hipdown'])); DOWN = np.array((SL, 0, -CL))
ARM, FORE, THIGH, SHIN = B['arm'], B['fore'], B['thigh'], B['shin']


# ---------------------------------------------------------------- shapes

def ease(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def join(*ds, k=0.02):
    """Melted together over about k."""
    out = ds[0]
    for d in ds[1:]:
        h = np.maximum(k - np.abs(out - d), 0) / k
        out = np.minimum(out, d) - h * h * h * k / 6
    return out


def cut(a, b, k=0.004):
    """What of a is in b too, with the edge rounded off."""
    return -join(-a, -b, k=k)


def egg(P, c, r, rot=None):
    q = P - np.asarray(c, float)
    if rot is not None: q = q @ np.array(turn(*rot).to_3x3())
    r = np.asarray(r, float); k0 = np.linalg.norm(q / r, axis=1); k1 = np.linalg.norm(q / (r * r), axis=1)
    return np.where(k1 > 1e-9, k0 * (k0 - 1) / np.maximum(k1, 1e-9), -r.min())


def cone(P, a, b, ra, rb):
    """A limb from a to b, round at both ends."""
    a, b = np.asarray(a, float), np.asarray(b, float); d = b - a; l = np.dot(d, d)
    t = np.clip((P - a) @ d / l, 0, 1)
    return np.linalg.norm(P - a - t[:, None] * d, axis=1) - (ra + (rb - ra) * t)


def chain(P, pts, rs, k=0.006):
    return join(*[cone(P, a, b, x, y) for a, b, x, y in zip(pts, pts[1:], rs, rs[1:])], k=k)


def limb(P, start, along, rows):
    """A round limb that starts at `start`: rows are (how far along, how wide, how deep). On the +x side."""
    s_, w_, h_ = zip(*rows); q = P - start; s = q @ along
    side = np.array((-along[2], 0, along[0]))
    x, y = q @ side, q[:, 1]; t = np.clip(s, s_[0], s_[-1])
    w, h = PchipInterpolator(s_, w_)(t), PchipInterpolator(s_, h_)(t)
    over = s - t  # past an end it's a ball
    r = np.sqrt((x / w) ** 2 + (y / h) ** 2 + (over / w) ** 2); g = np.sqrt((x / w ** 2) ** 2 + (y / h ** 2) ** 2 + (over / w ** 2) ** 2)
    return np.where(g > 1e-9, r * (r - 1) / np.maximum(g, 1e-9), -np.minimum(w, h))


def stack(P, rows, power=2.4):
    """A trunk: rows of (height, how wide, how deep, how far back its middle is)."""
    z_, w_, h_, d_ = zip(*rows); z = np.clip(P[:, 2], z_[0], z_[-1])
    w, h, d = (PchipInterpolator(z_, v)(z) for v in (w_, h_, d_)); x, y = np.abs(P[:, 0]) / w, np.abs(P[:, 1] - d) / h
    r = np.maximum((x ** power + y ** power) ** (1 / power), 1e-6)
    g = np.sqrt((x ** (power - 1) / w) ** 2 + (y ** (power - 1) / h) ** 2) / r ** (power - 1)
    flat = np.where(r > 0.25, (r - 1) / np.maximum(g, 1e-6), -np.minimum(w, h) * (1 - r)); over = np.abs(P[:, 2] - z)
    return np.where(over > 0, np.sqrt(np.maximum(flat, 0) ** 2 + over ** 2) + np.minimum(flat, 0) * (over <= 0), flat)


def right(P):
    """The same spot on the +x side: both halves of a body are alike."""
    Q_ = P.copy(); Q_[:, 0] = np.abs(Q_[:, 0]); return Q_


def slope(shape, P, e=0.0008):
    """Which way is out, at many points."""
    g = np.stack([shape(P + d) - shape(P - d) for d in np.eye(3) * e], 1) / (2 * e)
    return g / np.maximum(np.linalg.norm(g, axis=1, keepdims=True), 1e-9)


def settle(shape, P, steps=4, out=0.0):
    """Moves points onto the surface, or `out` above it."""
    for _ in range(steps):
        P = P - ((shape(P) - out) * 0.95)[:, None] * slope(shape, P)
    return P


def meet(shape, start, way, far=0.6, steps=60):
    """From start along way until the surface is met."""
    start, way = np.atleast_2d(np.asarray(start, float)), np.atleast_2d(np.asarray(way, float)); start, way = np.broadcast_arrays(start, way)
    way = way / np.linalg.norm(way, axis=1, keepdims=True); t = np.zeros(len(start))
    for _ in range(steps): t = np.minimum(t + shape(start + way * t[:, None]) * 0.8, far)
    return start + way * t[:, None]


def net(shape, low, high, voxel):
    """A mesh of quads round a shape (surface nets), and its normals."""
    low, high = np.asarray(low, float), np.asarray(high, float); n = np.ceil((high - low) / voxel).astype(int) + 1
    G = np.stack(np.meshgrid(*[low[i] + voxel * np.arange(n[i]) for i in range(3)], indexing='ij'), -1)
    D = shape(G.reshape(-1, 3)).reshape(n); I = D < 0
    corner = [(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)]
    at_ = lambda A, c: A[c[0]:n[0] - 1 + c[0], c[1]:n[1] - 1 + c[1], c[2]:n[2] - 1 + c[2]]
    inside = sum(at_(I, c).astype(int) for c in corner); cells = (inside > 0) & (inside < 8)
    total, count = np.zeros(cells.shape + (3,)), np.zeros(cells.shape)
    for a in corner:
        for ax in range(3):
            if a[ax]: continue
            b = tuple(1 if i == ax else a[i] for i in range(3)); da, db = at_(D, a), at_(D, b); cross = (da < 0) != (db < 0)
            t = np.where(cross, da / np.where(cross, da - db, 1), 0); p = np.array(a, float) + t[..., None] * np.eye(3)[ax]
            total += p * cross[..., None]; count += cross
    ids = np.full(cells.shape, -1); ids[cells] = np.arange(cells.sum())
    V = low + (np.argwhere(cells) + (total[cells] / count[cells][:, None])) * voxel
    F = []
    for ax in range(3):
        u, v = (ax + 1) % 3, (ax + 2) % 3; A = np.moveaxis(I, (ax, u, v), (0, 1, 2)); J = np.moveaxis(ids, (ax, u, v), (0, 1, 2))
        a, b = A[:-1, 1:-1, 1:-1], A[1:, 1:-1, 1:-1]
        q = np.stack([J[:, :-1, :-1], J[:, 1:, :-1], J[:, 1:, 1:], J[:, :-1, 1:]], -1)
        F.append(q[a & ~b]); F.append(q[~a & b][:, ::-1])
    F = np.concatenate(F)
    V = settle(shape, V)
    return V, F


def fewer(V, F, faces, longest=None):
    """The same mesh with about that many triangles. longest: an edge, where it has to bend."""
    me = bpy.data.meshes.new('few'); me.from_pydata(V.tolist(), [], F.tolist()); ob = kit.temp(me)
    m = ob.modifiers.new('d', 'DECIMATE'); m.ratio = min(1, faces / (len(F) * 2)); m.use_collapse_triangulate = True
    me = kit.evaluated(ob); bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    for _ in range(6 if longest else 0):
        long = [e for e in bm.edges if e.calc_length() > longest]
        if not long: break
        bmesh.ops.subdivide_edges(bm, edges=long, cuts=1); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3], quad_method='SHORT_EDGE')
    bm.verts.index_update(); V = np.array([v.co for v in bm.verts]); F = [tuple(v.index for v in f.verts) for f in bm.faces]; bm.free()
    times = {}
    for f in F: times[frozenset(f)] = times.get(frozenset(f), 0) + 1
    return V, [f for f in F if times[frozenset(f)] == 1]  # a tuft that has become flat has two faces in the same place: neither is of any use


# ---------------------------------------------------------------- what moves what

def core(P):
    """How far a spot is from the ribs, arms left out."""
    return stack(P, [(-0.12, 0.128, 0.110, 0), (0.08, 0.130, 0.110, 0), (0.22, 0.126, 0.108, 0), (0.30, 0.106, 0.10, 0), (0.36, 0.088, 0.09, 0), (0.50, 0.070, 0.08, 0)])


def weights(P, calm=0.0, only=None):
    """(spots, bones): how much each bone moves each spot. calm: how little the head and neck do, for hoods and collars. only: one bone, for what's stiff."""
    P = np.asarray(P, float); W = np.zeros((len(P), len(BONES)))
    if only is not None: W[:, N[only]] = 1; return W
    Q_ = right(P); ax, z = Q_[:, 0], P[:, 2]; left = P[:, 0] > 0  # their left is at +x here

    def path(t, *stops):
        """Along bones that follow each other. t: 0 at the first, 1 at the last. Returns a share for each."""
        n = len(stops) - 1; t = np.clip(t, 0, 1) * n; return {b: np.clip(1 - np.abs(t - i), 0, 1) for i, b in enumerate(stops)}

    # The trunk
    up, nod = path(ease(0.01, 0.155, z), 'Hips', 'Waist', 'Chest'), path(ease(NECK - 0.032, NECK + 0.030, z) * (1 - calm), 'Chest', 'Neck', 'Head')
    trunk = {'Hips': up['Hips'], 'Waist': up['Waist']}
    for b, v in nod.items(): trunk[b] = up['Chest'] * v
    # An arm: how far from the ribs says whether it's one at all.
    s = (Q_ - SHOULDER) @ ALONG; armed = ease(0.05, 0.12, z + np.maximum(0, ax - 0.16) * 2) * (z < NECK + 0.03)
    aside = P.copy(); aside[:, 1] = np.clip(P[:, 1], -0.05, 0.05); m = ease(0.004, 0.082, core(aside)) * armed  # sideways only: a hood is far behind them, but no arm
    out = path(m, 'Chest', 'Shoulder', 'Upper')
    roll = path(ease(0.025, 0.140, s), 'Upper', 'Twist', 'Arm'); bend = path(ease(ARM - 0.052, ARM + 0.052, s), 'Arm', 'Elbow', 'Fore'); hand = path(ease(ARM + FORE - 0.024, ARM + FORE + 0.020, s), 'Fore', 'Wrist', 'Hand')
    arm = {'Shoulder': out['Shoulder'], 'Upper': out['Upper'] * roll['Upper'], 'Twist': out['Upper'] * roll['Twist']}
    rest = out['Upper'] * roll['Arm']; arm['Arm'] = rest * bend['Arm']; arm['Elbow'] = rest * bend['Elbow']; rest = rest * bend['Fore']
    arm['Fore'] = rest * hand['Fore']; arm['Wrist'] = rest * hand['Wrist']; arm['Hand'] = rest * hand['Hand']
    chest = np.where(armed > 0, out['Chest'], 1.0)
    # A leg
    s = (Q_ - HIP) @ DOWN; low = (z < 0.06) & (ax < 0.27)
    g = ease(0.012, -0.108, z) * (1 - (1 - ease(0.0, 0.055 + 0.075 * ease(-0.09, -0.02, z), ax)) * (1 - ease(-0.105, -0.135, z)))
    off = path(g, 'Hips', 'Groin', 'Leg'); roll = path(ease(0.06, 0.20, s), 'Leg', 'Roll', 'Thigh'); bend = path(ease(THIGH - 0.062, THIGH + 0.062, s), 'Thigh', 'Knee', 'Shin'); foot = path(ease(THIGH + SHIN - 0.075, THIGH + SHIN + 0.045, s), 'Shin', 'Ankle', 'Foot')
    leg = {'Groin': off['Groin'], 'Leg': off['Leg'] * roll['Leg'], 'Roll': off['Leg'] * roll['Roll']}
    rest = off['Leg'] * roll['Thigh']; leg['Thigh'] = rest * bend['Thigh']; leg['Knee'] = rest * bend['Knee']; rest = rest * bend['Shin']
    leg['Shin'] = rest * foot['Shin']; leg['Ankle'] = rest * foot['Ankle']; leg['Foot'] = rest * foot['Foot']

    for b, v in trunk.items(): W[:, N[b]] += v * chest * np.where(low, off['Hips'], 1)
    for limbs, on in ((arm, armed > 0), (leg, low)):
        for b, v in limbs.items():
            v = v * on
            W[:, N[b + 'L']] += np.where(left, v, 0); W[:, N[b + 'R']] += np.where(left, 0, v)
    # Four of them are all there's room for.
    order = np.argsort(-W, axis=1)[:, 4:]; np.put_along_axis(W, order, 0, axis=1)
    return W / W.sum(axis=1, keepdims=True)


# ---------------------------------------------------------------- meshes that bend

class Skin(Model):
    """A Model whose parts bend, but for those in `stiff`. Parts can bring normals of their own."""

    def __init__(self, name):
        super().__init__(name); self.normals, self.stiff, self.calm = {}, set(), {}

    def sheet(self, V, F, nor, mat, col=(1, 1, 1), alpha=0.0, uv=None, part=None, smooth=True):
        """V: spots. F: faces. nor: a normal for each spot, or None. uv: one for every corner of every face. alpha, col: one, or one for each spot."""
        key = (part or self.part, mat); col = np.broadcast_to(rgb(col) if isinstance(col, str) else np.asarray(col, float), (len(V), 3)).tolist()
        o = self.bins.setdefault(key, dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[])); base = len(o['v']); o['v'].extend(map(tuple, np.asarray(V, float).tolist()))
        a = np.broadcast_to(alpha, len(V)); i = 0; tile = kit.MATERIALS[mat][1] or 1.0
        for f in F:
            o['f'].append([int(v) + base for v in f]); o['s'].append(smooth); o['c'].extend((*col[v], float(a[v])) for v in f)
            if uv is not None: o['uv'].extend(map(tuple, uv[i:i + len(f)]))
            else: o['uv'].extend((V[v][0] / tile, V[v][2] / tile) for v in f)
            i += len(f)
        if nor is not None:
            have = self.normals.setdefault(key, {})
            for j, n_ in enumerate(np.asarray(nor, float).tolist()): have[base + j] = n_

    def skinned(self, shape, low, high, voxel, mat, col=(1, 1, 1), alpha=1.0, uv=None, cuts=(), faces=None, longest=None, part=None, keep=None, split=None, shades=None):
        """A shape as a mesh. cuts: (a point, a way[, where]): what lies that way is cut off. split: ([(a point, a way)...], part, alpha): what lies all those ways becomes a part of its own; both get a lid there.
        shades: gives a colour for every spot."""
        V, F = net(shape, low, high, voxel)
        if faces: V, F = fewer(V, F, faces, longest); V = settle(shape, V, 2)
        bm = bmesh.new(); vs = [bm.verts.new(v) for v in V]
        for f in F: bm.faces.new([vs[i] for i in f])
        for p, n_, *where in cuts:
            mine = [f for f in bm.faces if not where or where[0](f.calc_center_median())]
            bmesh.ops.bisect_plane(bm, geom=list({v for f in mine for v in f.verts}) + list({e for f in mine for e in f.edges}) + mine, plane_co=p, plane_no=n_, clear_outer=True, dist=1e-6)
        for planes, *_ in split or ():
            for p, n_ in planes: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=p, plane_no=n_, dist=1e-6)
        if cuts or split: bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0006)
        bm.verts.index_update(); V = np.array([v.co for v in bm.verts]); F = [tuple(v.index for v in f.verts) for f in bm.faces]; bm.free()
        nor = slope(shape, V); mid = np.array([V[list(f)].mean(0) for f in F])
        home = np.zeros(len(F), int)
        for i, (planes, *_) in enumerate(split or ()): home[np.all([(mid - np.asarray(p)) @ np.asarray(n_) > 0 for p, n_ in planes], axis=0)] = i + 1
        for i in range(1 + len(split or ())):
            mine = [f for f, h in zip(F, home) if h == i]
            if keep: mine = [f for f in mine if keep(V[list(f)].mean(0))]
            used = sorted({v for f in mine for v in f}); new = {v: j for j, v in enumerate(used)}
            if not used: continue
            name, a = (part or self.part, alpha) if i == 0 else split[i - 1][1:3]
            v_ = V[used]; f_ = [tuple(new[v] for v in f) for f in mine]
            self.sheet(v_, f_, nor[used], mat, shades(v_) if shades else col, a, uv(v_, f_, name) if uv else None, name)
            for j, (planes, *_) in enumerate(split or ()):  # the lids: all but the edges that have a neighbour, where it was split
                if i not in (0, j + 1): continue
                on = [np.abs((v_ - np.asarray(p)) @ n_ / np.linalg.norm(n_)) < 2e-5 for p, n_ in planes]; edge = {(x, y) for f in f_ for x, y in zip(f, f[1:] + f[:1]) if any(q[x] and q[y] for q in on)}
                rim = [(x, y) for x, y in sorted(edge) if (y, x) not in edge and all((v_[[x, y]].mean(0) - np.asarray(p)) @ n_ > -1e-4 for p, n_ in planes)]
                if not rim: continue
                n_ = np.asarray(planes[0][1], float) / np.linalg.norm(planes[0][1])
                have = sorted({x for e in rim for x in e}); at__ = {v: q for q, v in enumerate(have)}; mid_ = v_[have].mean(0)
                self.sheet(np.concatenate([v_[have], mid_[None]]), [(at__[y], at__[x], len(have)) for x, y in rim], np.tile(n_ if i == 0 else -n_, (len(have) + 1, 1)), mat, col, a, None, name)

    def merge(self, other, m, **k):
        w = self.place @ m; n3 = np.array(w.to_3x3().inverted_safe().transposed()); start = {}
        for part, mat in other.bins: key = (k.get('part') or part, mat); start[(part, mat)] = len(self.bins[key]['v']) if key in self.bins else 0
        super().merge(other, m, **k)
        for (part, mat), have in getattr(other, 'normals', {}).items():
            if not have: continue
            to = self.normals.setdefault((k.get('part') or part, mat), {}); q = np.array(list(have.values())) @ n3.T; q /= np.maximum(np.linalg.norm(q, axis=1, keepdims=True), 1e-9)
            for i, v in zip(have, q.tolist()): to[i + start[(part, mat)]] = v
        self.stiff |= getattr(other, 'stiff', set()); self.calm.update(getattr(other, 'calm', {}))

    def objects(self, parent=True):
        root = None
        if parent: root = bpy.data.objects.new(self.name, None); bpy.context.scene.collection.objects.link(root)
        made = []
        for (part, mat), b in sorted(self.bins.items()):
            ob = kit.build(f'{part}_{mat}', b, mat); me = ob.data; have = self.normals.get((part, mat))
            if have:
                each = np.zeros((len(me.vertices), 3)); each[list(have)] = list(have.values()); known = np.zeros(len(me.vertices), bool); known[list(have)] = True
                loops = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', loops); own = np.empty(len(me.loops) * 3); me.corner_normals.foreach_get('vector', own); own = own.reshape(-1, 3)
                ob.modifiers.clear(); me.normals_split_custom_set(np.where(known[loops][:, None], each[loops], own).tolist())
            if part not in self.stiff:
                four = packed(weights(np.array(b['v']), self.calm.get(part, 0.0))); loops = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', loops)
                for i, n_ in enumerate(('Bones', 'Bones2')): me.uv_layers.new(name=n_).data.foreach_set('uv', four[loops, i * 2:i * 2 + 2].astype(np.float32).ravel())
                me.uv_layers.active_index = 0; me.uv_layers['UVMap'].active_render = True
            if root: ob.parent = root
            made.append(ob)
        return root, made


def round_uv(mid, along, side, tiles, tile=0.16, start=0.0, seam=180.0):
    """Texture coordinates round an axis. tiles: how often it repeats on the way round. start: where along it 0 is."""
    mid, along, side = (np.asarray(v, float) for v in (mid, along, side)); front = np.cross(along, side)
    def make(V, F, name=None):
        q = V - mid; a = (np.degrees(np.arctan2(q @ side, q @ front)) - seam) % 360; v = (start - q @ along) / tile; out = []
        for f in F:
            u = [a[i] for i in f]
            if max(u) - min(u) > 180: u = [x + 360 if x < 180 else x for x in u]
            out += [(x / 360 * tiles, v[i]) for x, i in zip(u, f)]
        return out
    return make


# ---------------------------------------------------------------- what's laid on a shape

def loop(shape, mid, along, side, s, n):
    """How far the surface is from an axis inside it, in n directions round it. Gives the directions too."""
    mid, along, side = (np.asarray(v, float) for v in (mid, along, side)); front = np.cross(along, side); a = np.arange(n) * 2 * math.pi / n
    d = np.cos(a)[:, None] * front + np.sin(a)[:, None] * side; c = mid + along * s; t = np.zeros(n)
    for _ in range(60): t = t - shape(c + d * t[:, None]) * 0.8
    return d, t


def band(m, shape, mid, along, side, s, profile, mat='Cloth', col='#ffffff', alpha=0.0, n=48, tiles=2, tile=0.16, dark=0.55, part=None, smooth=50):
    """A hem, cuff or collar round an opening. profile: (how far out from the surface, how far along), the way it's rolled; a third number other than 0
    says how much of the surface's own distance is taken instead, for the lining that closes it."""
    mid, along, side = (np.asarray(v, float) for v in (mid, along, side)); V = []; cache = {}; shades = []
    for row in profile:
        out, ds = row[:2]; part_of = row[2] if len(row) > 2 else 0
        if ds not in cache: cache[ds] = loop(shape, mid, along, side, s + ds, n)
        d, r = cache[ds]; r = r * part_of if part_of else r + out
        V.append(mid + along * (s + ds) + d * r[:, None]); shades.append(dark if part_of else 1.0)
    run = [0.0]
    for a, b in zip(V, V[1:]): run.append(run[-1] + float(np.linalg.norm(b - a, axis=1).mean()))
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); rows = [[bm.verts.new(p) for p in r] for r in V]
    for j in range(len(rows) - 1):
        for i in range(n):
            k = (i + 1) % n; f = bm.faces.new((rows[j][i], rows[j][k], rows[j + 1][k], rows[j + 1][i]))
            for l, (u, v) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[lay].uv = (u / n * tiles, run[v] / tile)
    bm.normal_update(); mid_ = sum((f.normal.dot(Vector(f.calc_center_median()) - Vector(mid + along * np.dot(np.array(f.calc_center_median()) - mid, along))) * f.calc_area() for f in list(bm.faces)[:n * 2]))
    if mid_ < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    keep = [f for f in bm.faces]; inner = [j for j, s_ in enumerate(shades) if s_ < 1]
    m.add(bm, mat, col, smooth=smooth, uv='own', alpha=alpha, part=part)
    if inner:  # the lining is in the shade
        o = m.bins[(part or m.part, mat)]; faces = (len(profile) - 1) * n; at_ = len(o['c']) - faces * 4; c = rgb(col)
        for j in range(len(profile) - 1):
            if shades[j + 1] < 1:
                for q in range(at_ + j * n * 4, at_ + (j + 1) * n * 4): o['c'][q] = (c[0] * dark, c[1] * dark, c[2] * dark, o['c'][q][3])


def patch(m, shape, outline, way, mat, col='#ffffff', alpha=0.0, lift=0.0008, high=0.0, rim=0.12, rings=6, start=0.30, uv=None, part=None, dome=False, tile=0.16, lie=False):
    """Something flat laid on a shape: outline is a list of spots round it, way the direction they're pressed on from. high: how much
    thicker it is inside its rim; dome: like a lens instead."""
    pts = np.array(outline, float); way = np.asarray(way, float); way = way / np.linalg.norm(way); mid = pts.mean(0); n = len(pts)
    ts = [1.0] + ([1 - rim * 0.35, 1 - rim] if high and not dome else []) ; ts += list(np.linspace(ts[-1], 0, rings + 1)[1:-1])
    V, up = [], []
    for t in ts: V.append(mid + (pts - mid) * t); up += [t] * n
    V = np.concatenate(V + [mid[None]]); up = np.array(up + [0.0])
    P = meet(shape, V - way * start, way); nor = slope(shape, P)
    if dome: over = lift + high * np.sqrt(np.maximum(0, 1 - up ** 2))
    elif high: over = np.where(up > 1 - rim * 0.2, -0.0012, np.where(up > 1 - rim * 0.7, lift + high * 0.72, lift + high))
    else: over = np.full(len(up), lift)
    P = P + nor * over[:, None]; F = []; last = len(ts) * n
    for j in range(len(ts) - 1):
        for i in range(n): k = (i + 1) % n; F.append((j * n + i, j * n + k, (j + 1) * n + k, (j + 1) * n + i))
    j = len(ts) - 1
    for i in range(n): F.append((j * n + i, j * n + (i + 1) % n, last))
    T = np.array([f[:3] for f in F]); g = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]).sum(0)  # all of them: the first few can stand on edge
    if g @ way > 0: F = [f[::-1] for f in F]
    if high and dome: nor = None
    if high and not dome: nor = None
    side = np.cross(way, (0, 0, 1)); side = side / np.linalg.norm(side) if np.linalg.norm(side) > 1e-6 else np.array((1.0, 0, 0))
    uvs = [(uv(P[v]) if uv else ((P[v] @ side) / tile, P[v][2] / tile)) for f in F for v in f]
    m.sheet(P, F, nor, mat, col, alpha, uvs, part)


def strip(m, shape, points, way, width, high, mat, col='#ffffff', alpha=0.0, steps=4, part=None, tile=0.16, sink=0.0015, start=0.30, flat=False):
    """A ribbon laid along a path on a shape. way: which way it's pressed on, one for all or one for each point; None: the points are near enough."""
    pts = [Vector(p) for p in points]; ways = None if way is None else np.broadcast_to(np.asarray(way, float), (len(pts), 3))
    wide = [width] * len(pts) if isinstance(width, (int, float)) else list(width)
    P = settle(shape, np.array(pts, float), 10) if ways is None else meet(shape, np.array(pts, float) - ways * start, ways)
    path, wide = kit.spline([Vector(p) for p in P], wide, steps); P = settle(shape, np.array(path)); wide = np.array(wide)[:, None]
    t = np.gradient(P, axis=0); t /= np.linalg.norm(t, axis=1, keepdims=True); n_ = slope(shape, P); side = np.cross(t, n_); side /= np.linalg.norm(side, axis=1, keepdims=True)
    rows = [(-0.5, -sink), (-0.46, high * 0.75), (-0.36, high), (0, high), (0.36, high), (0.46, high * 0.75), (0.5, -sink)]; V = []
    for u, h in rows: q = settle(shape, P + side * wide * u, 3); V.append(q + slope(shape, q) * h)
    k = len(P); run = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]); V = np.concatenate(V); F, uv = [], []
    for j in range(len(rows) - 1):
        for i in range(k - 1):
            F.append((j * k + i, j * k + i + 1, (j + 1) * k + i + 1, (j + 1) * k + i)); uv += [(run[a] / tile, rows[b][0] * width_ / tile) for a, b, width_ in ((i, j, wide[i, 0]), (i + 1, j, wide[i + 1, 0]), (i + 1, j + 1, wide[i + 1, 0]), (i, j + 1, wide[i, 0]))]
    for i, turned in ((0, False), (k - 1, True)):
        f = [j * k + i for j in range(len(rows))]; F.append(tuple(f[::-1] if turned else f)); uv += [(0, 0)] * len(rows)
    f = F[(len(rows) // 2) * (k - 1)]; g = np.cross(V[f[1]] - V[f[0]], V[f[3]] - V[f[0]])
    if g @ n_[0] < 0:
        at_ = 0; new = []
        for f in F: new += uv[at_:at_ + len(f)][::-1]; at_ += len(f)
        F, uv = [f[::-1] for f in F], new
    m.sheet(V, F, None, mat, col, alpha, uv, part)


def picture_on(m, shape, x, z, w, h, part, out=0.0012, n=12, way=(0, 1, 0)):
    """A print: a sheet that follows what's under it."""
    u, v = np.meshgrid(np.linspace(0, 1, n + 1), np.linspace(0, 1, n + 1)); u, v = u.ravel(), v.ravel()
    P = meet(shape, np.stack([x + (u - 0.5) * w, np.full(len(u), -0.4), z + (v - 0.5) * h], 1), way); nor = slope(shape, P); P = P + nor * out; F = []
    for j in range(n):
        for i in range(n): a = j * (n + 1) + i; F.append((a, a + 1, a + n + 2, a + n + 1))
    m.sheet(P, F, nor, 'Print', '#ffffff', 0.0, [(u[i], v[i]) for f in F for i in f], part)


def oval_line(cx, cz, rx, rz, n=28, y=0.0, tilt=0.0):
    a = np.arange(n) * 2 * math.pi / n; x, z = np.cos(a) * rx, np.sin(a) * rz; t = math.radians(tilt)
    return [(cx + p * math.cos(t) - q * math.sin(t), y, cz + p * math.sin(t) + q * math.cos(t)) for p, q in zip(x, z)]


def fine(points, step):
    """The same outline with more corners."""
    out = []
    for a, b in zip(points, points[1:] + points[:1]):
        a, b = np.array(a, float), np.array(b, float); n = max(1, int(np.linalg.norm(b - a) / step)); out += [tuple(a + (b - a) * i / n) for i in range(n)]
    return out


def lay(shape, points, way, lift, start=0.30):
    """Spots pressed on to a shape along way, `lift` above it."""
    P = meet(shape, np.array(points, float) - np.asarray(way, float) * start, way); return [tuple(p) for p in P + slope(shape, P) * lift]
