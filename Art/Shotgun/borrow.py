"""Models of the other games for Shotgun: the family's car and what else drives, what is on the shelves, trees, a dog, a cow, and people with pictures on.

They are .fbx files in Assets/Resources, and every corner of a triangle has its own normal, colour and shine in them. A Fine holds just that.
Blender's axes, metres, as in Art/Shotgun/source/folk.py.
"""
import math, os
import numpy as np
from folk import Part, rgb, move, rot, size

RES = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Resources')
# what a corner says it is, besides 0-100 (how shiny) and 101-200 (how much it glows)
PAINT, CHROME, DRY = 241, 242, 243  # a car's paint, which the game may pick; what mirrors; and what no rain gets to


class Fine:
    """Triangles. p: where the corners are, n: which way they face, c: colour, a: what it is, u: where on the picture, t: a colour that the picture lets through."""
    def __init__(s, p, n, c, a, u=None, t=None, w=None):
        k = len(p); s.p = np.asarray(p, float).reshape(k, 3, 3); s.n = np.asarray(n, float).reshape(k, 3, 3)
        s.c = np.broadcast_to(np.asarray(c, float), (k, 3, 3)).copy(); a = np.asarray(a, float); s.a = np.broadcast_to(a[:, None] if a.ndim == 1 else a, (k, 3)).copy()
        s.u = np.zeros((k, 3, 2)) if u is None else np.asarray(u, float); s.t = np.ones((k, 3, 3)) if t is None else np.asarray(t, float); s.w = w
    def __len__(s): return len(s.p)
    def pick(s, keep): return Fine(s.p[keep], s.n[keep], s.c[keep], s.a[keep], s.u[keep], s.t[keep], None if s.w is None else s.w[keep])
    def at(s, m):
        m = np.asarray(m, float)[:, :]; r = m[:3, :3]; p = s.p @ r.T + m[:3, 3]; n = s.n @ np.linalg.inv(r); n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-9)
        o = Fine(p, n, s.c, s.a, s.u, s.t, s.w)
        if np.linalg.det(r) < 0:
            for k in ('p', 'n', 'c', 'a', 'u', 't') + (() if s.w is None else ('w',)): setattr(o, k, getattr(o, k)[:, ::-1])
        return o
    @property
    def mid(s): return s.p.mean(1)
    @property
    def lo(s): return s.p.reshape(-1, 3).min(0)
    @property
    def hi(s): return s.p.reshape(-1, 3).max(0)


def fine(p, glass=False):
    """A Part as a Fine. glass: 'only' what one can see through, 'none' of it, or all of it, and that is dark then."""
    f, c, m, s, v = p.f, p.c, p.m, p.s, p.v; n = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); a = np.linalg.norm(n, axis=1); ok = a > 1e-10; clear = m[:, 3] > .5
    if glass == 'only': ok &= clear
    if glass == 'none': ok &= ~clear
    f, c, m, s, n, a, clear = f[ok], c[ok], m[ok], s[ok], n[ok], a[ok], clear[ok]
    key = np.round(v, 4); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); acc = np.zeros((inv.max() + 1, 3))
    for k in range(3): np.add.at(acc, inv[f[:, k]], np.where(s[:, None], n, 0))
    soft = acc[inv]; soft /= np.maximum(np.linalg.norm(soft, axis=1, keepdims=True), 1e-9); N = np.where(s[:, None, None], soft[f], (n / a[:, None])[:, None, :])
    shine = np.clip((1 - m[:, 0]) * 100, 0, 100); shine = np.where(m[:, 1] > .5, np.maximum(shine, 70), shine)
    code = np.where(m[:, 2] > .04, 101 + np.clip(m[:, 2], 0, 1) * 99, shine); code = np.where(m[:, 0] >= 200, m[:, 0], code)  # said outright
    if glass is False: code = np.where(clear, 96, code); c = np.where(clear[:, None], c * .35, c)
    return Fine(v[f], N, np.repeat(c[:, None], 3, 1), code)


def put(parts):
    parts = [fine(p) if isinstance(p, Part) else p for p in parts if p is not None]; parts = [p for p in parts if len(p)]
    return Fine(*(np.concatenate([getattr(p, k) for p in parts]) for k in 'pncaut'))


_open = {}
def objects(file):
    """Every mesh of a file, as (triangles, what each corner is made of (Kind), how much it shines, rough colour, ...)."""
    if file in _open: return _open[file]
    import bpy
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(RES, file + '.fbx'), colors_type='SRGB'); new = [o for o in bpy.data.objects if o not in old]; out = {}
    for o in new:
        if o.type != 'MESH': continue
        me = o.data; me.calc_loop_triangles(); w = np.array(o.matrix_world); V = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', V); V = V.reshape(-1, 3) @ w[:3, :3].T + w[:3, 3]
        L = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', L); at = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', at)
        N = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', N); N = N.reshape(-1, 3) @ np.linalg.inv(w[:3, :3]); N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
        col = me.color_attributes['Col']; C = np.empty(len(col.data) * 4, np.float32); col.data.foreach_get('color_srgb', C); C = C.reshape(-1, 4)
        if col.domain == 'POINT': C = C[at]
        U = []
        for q in me.uv_layers: x = np.empty(len(me.loops) * 2, np.float32); q.data.foreach_get('uv', x); U.append(x.reshape(-1, 2)[L].reshape(-1, 3, 2))
        out[o.name] = dict(p=V[at[L]].reshape(-1, 3, 3), n=N[L].reshape(-1, 3, 3), c=C[L].reshape(-1, 3, 4), u=U, i=at[L].reshape(-1, 3), v=V, pivot=w[:3, 3], obj=o)
    for o in new: o.name = f'{len(_open)} {o.name}'  # so that the next file keeps its own names
    _open[file] = out
    arms = [o for o in new if o.type == 'ARMATURE']; out['bones'] = arms[0] if arms else None
    return out


# what Probable Cause and Getaway call their materials (Art/ProbableCause/layby.py)
METAL_, PAINT_, GLASS_, CHROME_, GLOW_, WOOD_, MINE_, HEAD_, TAIL_, LENS_, DIAL_ = 1, 2, 4, 5, 6, 7, 24, 22, 23, 29, 30
DRY_KINDS = (8, 11, 25, 26, 27, 28, 12)


def built(file, name, lights=False, own=False):
    """One of theirs. lights: its lamps are lit. own: the game picks its colour. Its Kind stays with it as .k."""
    o = objects(file)[name]; k = np.rint(o['u'][-1][..., 0]).astype(int)[:, 0]; shine = np.clip(o['u'][-1][..., 1], 0, 1); c = o['c'][..., :3].astype(float); shade = o['c'][..., 3:4]
    a = shine * 100; kk = k[:, None]
    a = np.where(kk == METAL_, 60, a); a = np.where(kk == CHROME_, CHROME, a); a = np.where(kk == GLASS_, 97, a)
    c = c * (.45 + .55 * shade)  # how much light gets there
    lum = np.isin(kk, (GLOW_, HEAD_, LENS_, DIAL_))
    a = np.where(lum | (kk == TAIL_), 201 - 1 - (0 if lights else 0), a) if lights else np.where(lum | (kk == TAIL_), 90, a)
    if lights: a = np.where(kk == TAIL_, 176, np.where(kk == HEAD_, 200, np.where(lum, 130, a)))
    if own: a = np.where(np.isin(kk, (MINE_, PAINT_)), PAINT, a); c = np.where(np.isin(kk, (MINE_, PAINT_))[..., None], np.clip(c.mean(2, keepdims=True) / max(np.quantile(c[np.isin(k, (MINE_, PAINT_))].mean(-1), .8), .01), 0, 1), c)
    r = Fine(o['p'], o['n'], c, a); r.k = k; r.pivot = o['pivot']; return r


def goods(file, name):
    """Something out of the supermarket, with its label. Every corner says how shiny it is, and from 0.51 on that it is metal."""
    o = objects(file)[name]; al = o['c'][..., 3]; metal = al >= .5; smooth = np.clip((al - .51 * metal) / .48, 0, 1)
    return Fine(o['p'], o['n'], o['c'][..., :3], np.where(metal & (smooth > .5), CHROME, smooth * 85), o['u'][0])


def plain(file, name, shine=12):
    """One of the den's street: its colour and nothing else."""
    o = objects(file)[name]; return Fine(o['p'], o['n'], o['c'][..., :3] , np.full(len(o['p']), float(shine)))


def cloth(name, coat, legs, hair, skin, extra):
    """Somebody out of Hush, with their picture: (Fine with weights, joints, parents). Colours: what the picture lets through."""
    all_ = objects('Hush/' + name); o = [v for v in all_.values() if isinstance(v, dict)][0]; arm = all_['bones']; me = o['obj']; names = [b.name for b in arm.data.bones]; assert len(names) == 17
    W = np.zeros((len(me.data.vertices), 17)); gi = {g.index: names.index(g.name) for g in me.vertex_groups if g.name in names}
    for x in me.data.vertices:
        for g in x.groups:
            if g.group in gi: W[x.index, gi[g.group]] += g.weight
    W /= np.maximum(W.sum(1, keepdims=True), 1e-6)
    mw = np.array(arm.matrix_world); H = np.array([(mw @ np.array([*b.head_local, 1]))[:3] for b in arm.data.bones]); par = np.array([names.index(b.parent.name) if b.parent else -1 for b in arm.data.bones])
    slot = np.clip(o['u'][-1][..., 0].astype(int), 0, 5); tab = np.array([(1, 1, 1), *map(rgb, (coat, legs, hair, skin, extra))]); al = o['c'][..., 3]; metal = al >= .5; smooth = np.clip((al - .51 * metal) / .48, 0, 1)
    low = o['v'][:, 2].min(); p = o['p'].copy(); p[..., 2] -= low; H[:, 2] -= low
    return Fine(p, o['n'], o['c'][..., :3], np.where(metal, 75, smooth * 70), o['u'][0], tab[slot], W[o['i']]), H, par


def cut(q, axis, at):
    """Cuts every triangle that crosses a plane."""
    d = q.p[..., axis] - at; hit = (d.max(1) > 1e-5) & (d.min(1) < -1e-5); keep = ~hit; out = {k: [getattr(q, k)[keep]] for k in 'pncaut'}; ks = [q.k[keep]] if hasattr(q, 'k') else None
    F = {k: getattr(q, k)[hit] for k in 'pncaut'}; D = d[hit]; new = {k: [] for k in 'pncaut'}; nk = []
    for i in range(len(D)):
        poly = {k: [F[k][i][j] for j in range(3)] for k in F}; dd = D[i]
        for sign in (1, -1):
            o = {k: [] for k in F}
            for j in range(3):
                a, b = dd[j] * sign, dd[(j + 1) % 3] * sign
                if a >= 0:
                    for k in F: o[k].append(poly[k][j])
                if a * b < 0:
                    t = a / (a - b)
                    for k in F: o[k].append(poly[k][j] if k == 'a' else poly[k][j] + (poly[k][(j + 1) % 3] - poly[k][j]) * t)
            for j in range(1, len(o['p']) - 1):
                for k in F: new[k].append(np.array([o[k][0], o[k][j], o[k][j + 1]]))
                if ks is not None: nk.append(q.k[hit][i])
    if len(D):
        for k in F: out[k].append(np.array(new[k]))
        if ks is not None: ks.append(np.array(nk))
    r = Fine(*(np.concatenate(out[k]) for k in 'pncaut'))
    if ks is not None: r.k = np.concatenate(ks)
    return r


def pieces(q):
    """Which triangles hang together: a number for each."""
    _, inv = np.unique(np.round(q.p.reshape(-1, 3), 4), axis=0, return_inverse=True); f = inv.reshape(-1, 3)
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    n = f.max() + 1; e = np.concatenate([f[:, [0, 1]], f[:, [1, 2]]]); return connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), (n, n)), False)[1][f[:, 0]]


def box(x0, x1, y0, y1, z0, z1, c, a=20, r=.02, sides=None):
    """A box between two corners with its edges rounded off, which is what makes it catch the light. r: how much. sides: in how many steps; the small ones hardly show."""
    if isinstance(c, str): c = rgb(c)
    if isinstance(a, tuple): a = a[0] if a[0] >= 200 else 101 + a[2] * 99 if a[2] > .04 else max(70, (1 - a[0]) * 100) if a[1] > .5 else (1 - a[0]) * 100
    lo, hi = np.array([x0, y0, z0], float), np.array([x1, y1, z1], float)
    if sides is None: sides = 0 if r < .0045 else 1 if r < .016 else 2
    if sides == 0:
        P, N = [], []
        for ax in range(3):
            for s in (0, 1):
                v = [np.where(np.arange(3) == ax, (lo, hi)[s], np.where(np.arange(3) == (ax + 1) % 3, (lo, hi)[i], (lo, hi)[j])) for i, j in ((0, 0), (1, 0), (1, 1), (0, 1))]; n = np.eye(3)[ax] * (2 * s - 1)
                for t in ((0, 1, 2), (0, 2, 3)): P.append([v[i] for i in (t if s else t[::-1])]); N.append([n] * 3)
        return Fine(P, N, c, np.full(12, float(a)))
    r = min(r, (hi - lo).min() * .49); mid, half = (lo + hi) / 2, (hi - lo) / 2 - r
    # a cube whose faces have extra rows near their edges, pushed out to a rounded one
    g = np.r_[-1 - np.linspace(1, 0, sides + 1)[:-1], -1., 1., 1 + np.linspace(0, 1, sides + 1)[1:]] if sides > 1 else np.array([-2., -1, 1, 2]); P = []; Nn = []
    for ax in range(3):
        for s in (-1, 1):
            u, v = np.meshgrid(g, g, indexing='ij'); q = np.zeros((*u.shape, 3)); q[..., ax] = 2 * s; q[..., (ax + 1) % 3] = u; q[..., (ax + 2) % 3] = v
            inner = np.clip(q, -1, 1); d = q - inner; d = np.tan(np.clip(d, -1, 1) * math.pi / 4) if sides > 1 else d; n = d / np.linalg.norm(d, axis=2, keepdims=True); p = mid + inner * half + n * r
            for i in range(len(g) - 1):
                for j in range(len(g) - 1):
                    for t in ((i, j), (i + 1, j), (i + 1, j + 1)), ((i, j), (i + 1, j + 1), (i, j + 1)): t = t if s > 0 else t[::-1]; P.append([p[k] for k in t]); Nn.append([n[k] for k in t])
    P, Nn = np.array(P), np.array(Nn); ok = np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1) > 1e-10; P, Nn = P[ok], Nn[ok]; return Fine(P, Nn, c, np.full(len(P), float(a)))


def drum(r0, r1, z0, z1, c, a=20, seg=24, caps=True, soft=0.0):
    """A cylinder, or a cone. soft: how much its edges are rounded."""
    if isinstance(c, str): c = rgb(c)
    prof = [(0, z0)] if caps else []; prof += [(r0 - soft, z0), (r0, z0 + soft), (r1, z1 - soft), (r1 - soft, z1)] if soft else [(r0, z0), (r1, z1)]; prof += [(0, z1)] if caps else []
    return lathe(prof, c, a, seg)


def lathe(prof, c, a=20, seg=24, sharp=50):
    """A line (radius, height), from below up, turned round. Corners sharper than that stay corners."""
    if isinstance(c, str): c = rgb(c)
    P, N = [], []; pr = np.array(prof, float); d = np.diff(pr, axis=0); en = np.c_[d[:, 1], -d[:, 0]]; en /= np.maximum(np.linalg.norm(en, axis=1, keepdims=True), 1e-9); lim = math.cos(math.radians(sharp))
    for i in range(len(d)):
        n0 = en[i] + en[i - 1] if i and en[i] @ en[i - 1] > lim else en[i]; n1 = en[i] + en[i + 1] if i + 1 < len(d) and en[i] @ en[i + 1] > lim else en[i]; n0, n1 = n0 / np.linalg.norm(n0), n1 / np.linalg.norm(n1)
        for k in range(seg):
            ca = [(math.cos(t), math.sin(t)) for t in (2 * math.pi * k / seg, 2 * math.pi * (k + 1) / seg)]
            v = [(pr[i + e][0] * ca[j][0], pr[i + e][0] * ca[j][1], pr[i + e][1]) for e, j in ((0, 0), (0, 1), (1, 1), (1, 0))]; n = [(m[0] * ca[j][0], m[0] * ca[j][1], m[1]) for m, j in ((n0, 0), (n0, 1), (n1, 1), (n1, 0))]
            for t in ((0, 1, 2), (0, 2, 3)): P.append([v[x] for x in t]); N.append([n[x] for x in t])
    P, N = np.array(P), np.array(N); ok = np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1) > 1e-10; return Fine(P[ok], N[ok], c, np.full(ok.sum(), float(a)))


def tube(points, r, c, a=20, seg=8):
    """A pipe along these."""
    if isinstance(c, str): c = rgb(c)
    pts = np.array(points, float); r = np.broadcast_to(r, len(pts)); way = np.gradient(pts, axis=0) if len(pts) > 2 else np.repeat(np.diff(pts, axis=0), 2, 0); way /= np.maximum(np.linalg.norm(way, axis=1, keepdims=True), 1e-9)
    u = np.cross(way[0], (0, 0, 1) if abs(way[0][2]) < .9 else (1, 0, 0)); u /= np.linalg.norm(u); rings, nor = [], []
    for p, w, q in zip(pts, way, r):
        u = u - w * (u @ w); u /= np.linalg.norm(u); v = np.cross(w, u); an = 2 * math.pi * np.arange(seg) / seg; n = np.cos(an)[:, None] * u + np.sin(an)[:, None] * v; rings.append(p + n * q); nor.append(n)
    P, N = [], []
    for i in range(len(pts) - 1):
        for k in range(seg):
            m = (k + 1) % seg
            for t in (((i, k), (i, m), (i + 1, m)), ((i, k), (i + 1, m), (i + 1, k))): P.append([rings[x][y] for x, y in t]); N.append([nor[x][y] for x, y in t])
    for i, s in ((0, -1), (len(pts) - 1, 1)):
        for k in range(1, seg - 1): t = (0, k, k + 1) if s > 0 else (0, k + 1, k); P.append([rings[i][x] for x in t]); N.append([way[i] * s] * 3)
    return Fine(np.array(P), np.array(N), c, np.full(len(P), float(a)))


def ball(c, a=20, seg=20, rings=12, m=None):
    b = lathe([(math.sin(math.pi * i / rings), -math.cos(math.pi * i / rings)) for i in range(rings + 1)], c, a, seg, 180); b.n = b.p.copy(); return b if m is None else b.at(m)
