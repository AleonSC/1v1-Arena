"""Shapes for Pop 'Em's fair, as plain lists of points. x to the right, y ahead, z up, in metres; the game has y and z the other way round.

What the game keeps of a surface is four numbers (see Resources/PopEm/Fair.cginc): how light it is, whose colour it has, a key that the ink lines are
found by, and how thick those are. Everything made within `one()` has the same key, so there's no line inside of it.
"""
import contextlib, math, os, random, struct
import numpy as np
FONTS = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Resources', 'Fonts')
RED, BLUE, DYED = 1, 2, 3  # as paint: grey is 0, and DYED is filled in by the game
FINE = [1.0]               # how many corners round things have
rnd = random.Random(7)


def G(v): return v ** (1 / 2.2), 0        # a grey, by how much light it gives back
K, D, M, S, L, W = G(.012), G(.07), G(.2), G(.36), G(.58), G(.9)
R, B, C = (.94, RED), (.94, BLUE), (.94, DYED)


class Shape:
    def __init__(self): self.v, self.n, self.c, self.u, self.f, self.at = [], [], [], [], [], 0


LIBRARY, PLACES = {}, []
now = [Shape()]
stack = [np.eye(4)]
state = dict(n=0, hold=False, ink=1.0, plain=False, bone=0, part=0, limb=None)


@contextlib.contextmanager
def shape(name):
    old = now[0], stack[:], dict(state); now[0] = Shape(); stack[:] = [np.eye(4)]
    try: yield
    finally:
        LIBRARY[name] = now[0]; now[0] = old[0]; stack[:] = old[1]; state.update(old[2])


def turn(rx, ry, rz):
    a, b, c = np.radians([rx, ry, rz]); ca, sa, cb, sb, cc, sc = np.cos(a), np.sin(a), np.cos(b), np.sin(b), np.cos(c), np.sin(c)
    X = np.array([[1, 0, 0], [0, ca, -sa], [0, sa, ca]]); Y = np.array([[cb, 0, sb], [0, 1, 0], [-sb, 0, cb]]); Z = np.array([[cc, -sc, 0], [sc, cc, 0], [0, 0, 1.0]]); return Z @ Y @ X


def matrix(loc=(0, 0, 0), rot=(0, 0, 0), s=1):
    m = np.eye(4); m[:3, :3] = (rot if isinstance(rot, np.ndarray) else turn(*rot)) @ np.diag(np.broadcast_to(np.asarray(s, float), 3)); m[:3, 3] = loc; return m


@contextlib.contextmanager
def at(loc=(0, 0, 0), rot=(0, 0, 0), s=1):
    stack.append(stack[-1] @ matrix(loc, rot, s))
    try: yield
    finally: stack.pop()


@contextlib.contextmanager
def put(**k):
    """ink: how thick the lines are. bone, part, limb: see toons.py. plain: no lines at all, not even round it."""
    old = {a: state[a] for a in k}; state.update(k)
    try: yield
    finally: state.update(old)


@contextlib.contextmanager
def one():
    old = state['hold']
    if not old: state['n'] += 1
    state['hold'] = True
    try: yield
    finally: state['hold'] = old


def place(name, loc=(0, 0, 0), rot=(0, 0, 0), s=1, tone=.7):
    """Another copy of something from the library, as part of what is being made."""
    m, src, dst = stack[-1] @ matrix(loc, rot, s), LIBRARY[name], now[0]; state['n'] += 1; shift = state['n'] * 7 % 24; base = dst.at
    for v, n, c, u, f in zip(src.v, src.n, src.c, src.u, src.f):
        w = v @ m[:3, :3].T + m[:3, 3]; q = n @ np.linalg.inv(m[:3, :3]); q /= np.linalg.norm(q, axis=1, keepdims=True) + 1e-9
        c = c.copy(); dyed = c[:, 1] == DYED; c[dyed, 0] = tone; c[dyed, 1] = 0; k = c[:, 2] >= 10; b = c[k, 2] // 10
        c[k, 2] = ((b - 1 + shift) % 24 + 1) * 10 + c[k, 2] % 10; c[:, 3] *= state['ink']
        if state['ink'] == 0: c[:, 2] = 1
        dst.v.append(w); dst.n.append(q); dst.c.append(c); dst.u.append(u); dst.f.append(f + base); dst.at += len(w)


def add(v, f, m, loc=(0, 0, 0), rot=(0, 0, 0), s=1, sharp=42):
    """Points and faces, all facing out. Edges sharper than so many degrees stay edges, with a thin line."""
    v = np.asarray(v, float); mt = stack[-1] @ matrix(loc, rot, s); v = v @ mt[:3, :3].T + mt[:3, 3]
    if not state['hold']: state['n'] += 1
    tri, src = [], []
    for i, q in enumerate(f):
        for k in range(1, len(q) - 1): tri.append((q[0], q[k], q[k + 1])); src.append(i)
    tri = np.array(tri); a, b, c = v[tri[:, 0]], v[tri[:, 1]], v[tri[:, 2]]; raw = np.cross(b - a, c - a); area = np.linalg.norm(raw, axis=1); ok = area > 1e-12; tri, raw, src = tri[ok], raw[ok], np.array(src)[ok]
    if np.linalg.det(mt[:3, :3]) < 0: tri = tri[:, ::-1]; raw = -raw
    face = np.zeros((len(f), 3)); np.add.at(face, src, raw); face /= np.linalg.norm(face, axis=1, keepdims=True) + 1e-12
    # Welded by place, so that a seam is no edge
    _, weld = np.unique(np.round(v, 5), axis=0, return_inverse=True); weld = weld.ravel()
    round_ = {}
    for t, q in enumerate(tri):
        for p in q: round_.setdefault(weld[p], []).append(t)
    limit = math.cos(math.radians(sharp)); group = np.arange(len(f))
    def root(x):
        while group[x] != x: group[x] = group[group[x]]; x = group[x]
        return x
    edges = {}
    for t, q in enumerate(tri):
        for e in ((0, 1), (1, 2), (2, 0)):
            k = tuple(sorted((weld[q[e[0]]], weld[q[e[1]]]))); o = edges.setdefault(k, src[t])
            if o != src[t] and face[o] @ face[src[t]] > limit: group[root(o)] = root(src[t])
    names = {}; pv, pn, pk, pf, seen = [], [], [], [], {}
    for t, q in enumerate(tri):
        g = names.setdefault(root(src[t]), len(names) % 5); fn = face[src[t]]
        for p in q:
            n = sum((raw[o] for o in round_[weld[p]] if face[src[o]] @ fn > limit), np.zeros(3)); n = n / (np.linalg.norm(n) + 1e-12)
            key = (weld[p], g, *np.round(n, 3))
            if key not in seen: seen[key] = len(pv); pv.append(v[p]); pn.append(n); pk.append(g)
            pf.append(seen[key])
    base = (state['n'] * 7 % 24 + 1) * 10
    keys = np.zeros(len(pv)) if state['plain'] else np.ones(len(pv)) if state['ink'] == 0 else base + np.array(pk)
    col = np.stack([np.full(len(pv), m[0]), np.full(len(pv), m[1]), keys, np.full(len(pv), state['ink'])], 1)
    o = now[0]; pv, pn = np.array(pv), np.array(pn); u = np.tile([state['bone'], 0, state['part']], (len(pv), 1)).astype(float)
    if state['limb'] is not None: u[:, 0] = 8 + state['limb'][0]; u[:, 1] = pv[:, 2]; pv = pv * [1, 1, 0]
    o.v.append(pv); o.n.append(pn); o.c.append(col); o.u.append(u); o.f.append(np.array(pf).reshape(-1, 3) + o.at); o.at += len(pv)


# ---------------------------------------------------------------- shapes

def count(n, least=6): return max(least, int(round(n * FINE[0])))


def box(loc, size, m, rot=(0, 0, 0)):
    x, y, z = [a / 2 for a in size]; v = [(a * x, b * y, c * z) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)]
    add(v, [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], m, loc, rot)


def lathe(prof, m, loc=(0, 0, 0), rot=(0, 0, 0), n=20, s=1, caps=True, sharp=42):
    n = count(n); v, f = [], []
    for r, z in prof:
        for i in range(n): a = i / n * math.tau; v.append((max(r, 1e-4) * math.cos(a), max(r, 1e-4) * math.sin(a), z))
    for j in range(len(prof) - 1):
        for i in range(n): k = (i + 1) % n; f.append((j * n + i, j * n + k, (j + 1) * n + k, (j + 1) * n + i))
    if caps: f.append(tuple(range(n))[::-1]); f.append(tuple((len(prof) - 1) * n + i for i in range(n)))
    add(v, f, m, loc, rot, s, sharp)


def along(d):
    """Turns z that way, and y as far up as it goes."""
    z = np.asarray(d, float); z = z / np.linalg.norm(z); up = np.array([0, 0, 1.0]) if abs(z[2]) < .99 else np.array([0, 1.0, 0]); x = np.cross(up, z); x /= np.linalg.norm(x); return np.stack([x, np.cross(z, x), z], 1)


def facing(d, up=(0, 0, 1)):
    """Turns y that way."""
    y = np.asarray(d, float); y = y / np.linalg.norm(y); up = np.asarray(up, float) if abs(y @ np.asarray(up, float)) < .99 else np.array([0, -1.0, 0]); x = np.cross(y, up); x /= np.linalg.norm(x); return np.stack([x, y, np.cross(x, y)], 1)


def cyl(a, b, r, m, r2=None, n=12):
    a, b = np.asarray(a, float), np.asarray(b, float); lathe([(r, 0), (r if r2 is None else r2, np.linalg.norm(b - a))], m, a, along(b - a), n)


def ball(loc, r, m, s=(1, 1, 1), rot=(0, 0, 0), n=18):
    k = count(n * .55, 4); lathe([(r * math.sin(i / k * math.pi), -r * math.cos(i / k * math.pi)) for i in range(k + 1)], m, loc, rot, n, s, caps=False, sharp=80)


def torus(loc, R_, r, m, rot=(0, 0, 0), n=24, k=8, arc=1.0):
    n, k = count(n), count(k, 5); N = n if arc == 1 else n + 1
    v = [((R_ + r * math.cos(b)) * math.cos(a), (R_ + r * math.cos(b)) * math.sin(a), r * math.sin(b)) for a in (i / n * math.tau * arc for i in range(N)) for b in (j / k * math.tau for j in range(k))]
    add(v, [(i * k + j, (i + 1) % N * k + j, (i + 1) % N * k + (j + 1) % k, i * k + (j + 1) % k) for i in range(n) for j in range(k)], m, loc, rot, sharp=80)


def tube(pts, r, m, radii=None, each=5, n=8):
    """Through these points, softly."""
    p = np.asarray(pts, float); q = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]]); rr = np.asarray(radii if radii else [1] * len(p), float) * r; c, w = [], []
    for i in range(len(p) - 1):
        for t in np.linspace(0, 1, each, endpoint=i == len(p) - 2):
            a, b, e, d = q[i:i + 4]; c.append(.5 * (2 * b + (e - a) * t + (2 * a - 5 * b + 4 * e - d) * t * t + (3 * b - a - 3 * e + d) * t ** 3)); w.append(rr[i] + (rr[i + 1] - rr[i]) * t)
    c = np.array(c); g = np.gradient(c, axis=0); g /= np.linalg.norm(g, axis=1, keepdims=True) + 1e-9; up = np.array([0, 0, 1.0]) if abs(g[0][2]) < .9 else np.array([0, 1.0, 0]); n = count(n, 5); v = []
    for o, t, rad in zip(c, g, w):
        x = np.cross(up, t); x /= np.linalg.norm(x) + 1e-9; up = np.cross(t, x); v += [o + rad * (math.cos(a) * x + math.sin(a) * up) for a in (i / n * math.tau for i in range(n))]
    k = len(c); f = [(j * n + i, j * n + (i + 1) % n, (j + 1) * n + (i + 1) % n, (j + 1) * n + i) for j in range(k - 1) for i in range(n)] + [tuple(range(n))[::-1], tuple((k - 1) * n + i for i in range(n))]
    add(v, f, m, sharp=60)


def _bpy():
    import bpy; return bpy


def flat(pts, holes=()):
    """Triangles for an outline in two dimensions."""
    bpy = _bpy(); from mathutils import Vector; from mathutils.geometry import tessellate_polygon
    loops = [[Vector((x, y, 0)) for x, y in q] for q in (pts,) + tuple(holes)]; return [p for q in loops for p in ((a.x, a.y) for a in q)], tessellate_polygon(loops), [len(q) for q in loops]


def poly(pts, depth, m, loc=(0, 0, 0), rot=(0, 0, 0), holes=(), s=1, side=None, thin=False):
    """A shape in x and z, facing -y, with its front at loc and going back by depth. thin: only the front."""
    p, tri, loops = flat(pts, holes); n = len(p); v = [(x, 0, z) for x, z in p]; f = []
    for a, b, c in tri:
        q = (p[b][0] - p[a][0]) * (p[c][1] - p[a][1]) - (p[b][1] - p[a][1]) * (p[c][0] - p[a][0]); f.append((a, b, c) if q > 0 else (a, c, b))
    if thin: add(v, f, m, loc, rot, s); return
    with one():
        add(v + [(x, depth, z) for x, z in p], f + [(a + n, c + n, b + n) for a, b, c in f], m, loc, rot, s); o, q = 0, []
        for k, size in enumerate(loops):
            area = sum(p[o + i][0] * p[o + (i + 1) % size][1] - p[o + (i + 1) % size][0] * p[o + i][1] for i in range(size))
            for i in range(size): a, b = o + i, o + (i + 1) % size; q.append((a, a + n, b + n, b) if (area > 0) == (k == 0) else (a, b, b + n, a + n))
            o += size
        add(v + [(x, depth, z) for x, z in p], q, side or m, loc, rot, s)


def say(text, size, m, loc, rot=(0, 0, 0), font='Bangers-Regular.ttf'):
    """Words, painted on: flat, and without lines of their own."""
    bpy = _bpy(); c = bpy.data.curves.new('t', 'FONT'); c.body = text; c.size = size; c.font = bpy.data.fonts.load(os.path.join(FONTS, font), check_existing=True); c.align_x = c.align_y = 'CENTER'; c.resolution_u = 3
    o = bpy.data.objects.new('t', c); bpy.context.scene.collection.objects.link(o); d = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get()))
    v = [(p.co.x, 0, p.co.y) for p in d.vertices]; f = [tuple(p.vertices) for p in d.polygons]; bpy.data.objects.remove(o)
    if f:
        with put(plain=True): add(v, f, m, loc, rot)


def circle(r, n=20, sx=1, sz=1, a0=0, a1=360, c=(0, 0)):
    n = count(n); k = n if a1 - a0 == 360 else n - 1; return [(c[0] + r * sx * math.cos(math.radians(a0 + (a1 - a0) * i / k)), c[1] + r * sz * math.sin(math.radians(a0 + (a1 - a0) * i / k))) for i in range(n)]
def star(R_, r, n, jit=0): return [((R_ if i % 2 == 0 else r) * (1 + rnd.uniform(-jit, jit)) * math.sin(i * math.pi / n), (R_ if i % 2 == 0 else r) * (1 + rnd.uniform(-jit, jit)) * math.cos(i * math.pi / n)) for i in range(2 * n)]
def rect(w, h, c=(0, 0)): return [(c[0] - w / 2, c[1] - h / 2), (c[0] + w / 2, c[1] - h / 2), (c[0] + w / 2, c[1] + h / 2), (c[0] - w / 2, c[1] + h / 2)]


# ---------------------------------------------------------------- the file

def merged(o):
    v, n, c, u = (np.concatenate(a) for a in (o.v, o.n, o.c, o.u)); return v[:, [0, 2, 1]], n[:, [0, 2, 1]], c, u, np.concatenate(o.f)[:, [0, 2, 1]]


def write(path, names):
    """How many; and for each its name, how many points and corners, whether it has bones, and then all of them. FairStage.cs reads it."""
    with open(path, 'wb') as f:
        f.write(struct.pack('<i', len(names)))
        for name in names:
            v, n, c, u, t = merged(LIBRARY[name]); rig = bool(np.any(u)); f.write(struct.pack('<B', len(name)) + name.encode()); f.write(struct.pack('<iiB', len(v), t.size, rig))
            f.write(v.astype('<f4').tobytes()); f.write(np.clip(np.round(n * 127), -127, 127).astype('i1').tobytes())
            q = np.stack([np.round(np.clip(c[:, 0], 0, 1) * 255), c[:, 1], c[:, 2], np.round(np.clip(c[:, 3], 0, 1) * 255)], 1); f.write(q.astype('u1').tobytes())
            if rig: f.write(np.stack([u[:, 0], u[:, 2]], 1).astype('u1').tobytes()); f.write(u[:, 1].astype('<f4').tobytes())
            f.write(t.astype('<u2' if len(v) < 65536 else '<u4').tobytes())
