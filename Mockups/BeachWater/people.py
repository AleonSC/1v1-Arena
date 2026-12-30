"""The players: grown-up beachgoers as smooth cartoon figures, made of blended round shapes.

Taken from the user's reference photo: dark wavy bob, sunglasses pushed up, black and white striped swimwear, a chain on
the wrist, a beach paddle and a big laugh. The face is a cartoon's own. Nobody is a likeness of a real person.
A figure faces -y and stands on z=0. A pose names where its joints are, in metres.
"""
import hashlib, math, os, pickle
import bpy, numpy as np
from mathutils import Matrix
from skimage.measure import marching_cubes

A = lambda *v: np.array(v, np.float32)
STAND = dict(hip=(0, 0, .93), chest=(0, 0, 1.33), hip_r=0, chest_r=0, head=(0, -.01, 1.61), look=(0, 0),
             sl=(.165, 0, 1.395), el=(.25, .02, 1.16), hl=(.27, -.05, .93), sr=(-.165, 0, 1.395), er=(-.25, .02, 1.16), hr=(-.27, -.05, .93),
             kl=(.10, -.02, .5), al=(.11, .02, .075), tl=(.13, -.13, .03), kr=(-.10, -.02, .5), ar=(-.11, .02, .075), tr=(-.13, -.13, .03))
SKIN, HAIR, INK, CREAM = A(.87, .62, .46), A(.21, .125, .09), A(.09, .09, .12), A(.96, .94, .88)


MADE = None


def unit(v): return v / (np.linalg.norm(v) + 1e-9)
def smin(a, b, k):
    h = np.clip(.5 + .5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)
def cone(P, a, b, ra, rb):
    a, b = A(*a), A(*b); d = b - a
    t = np.clip(((P - a) @ d) / (d @ d + 1e-9), 0, 1)
    return np.linalg.norm(P - a - t[..., None] * d, axis=-1) - (ra + (rb - ra) * t)
def egg(P, c, r):
    r = A(*r); q = (P - A(*c)) / r; n = np.linalg.norm(q, axis=-1)
    return (n - 1) * n / (np.linalg.norm(q / r, axis=-1) + 1e-6)
def step(x, w): return np.clip(.5 - x / w, 0, 1)


def grid(lo, hi, s):
    ax = [np.arange(a, b, s, dtype=np.float32) for a, b in zip(lo, hi)]
    return np.stack(np.meshgrid(*ax, indexing='ij'), -1), A(*lo)


def mesh(name, F, lo, s, paint, mat, where):
    v, f, _, _ = marching_cubes(F, 0, spacing=(s,) * 3)
    v = v.astype(np.float32) + lo
    p = np.clip(paint(v), 0, 1); c = np.ones((len(v), 4), np.float32); c[:, :3] = np.where(p < .04045, p / 12.92, ((p + .055) / 1.055) ** 2.4)
    if MADE is not None: MADE.append((name, v, f, c))
    return solid(name, v, f, c, mat, where)


def solid(name, v, f, c, mat, where):
    me = bpy.data.meshes.new(name)
    me.from_pydata(v.tolist(), [], f[:, ::-1].tolist())
    me.polygons.foreach_set('use_smooth', [True] * len(f))
    at = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); at.data.foreach_set('color', c.ravel())
    if mat: me.materials.append(mat)
    o = bpy.data.objects.new(name if mat else 'made_' + name, me); bpy.context.scene.collection.objects.link(o); o.matrix_world = where
    # whichever way the triangles came out, the normals point outward
    me.update()
    if len(v):
        i = int(v[:, 2].argmax())
        n = me.vertices[i].normal
        if n.z < 0: me.flip_normals()
    return o


def person(pose, trim, where=Matrix(), mats=None, fine=1.0):
    """Shapes take ten seconds to work out, so BEACH_CACHE names a folder to keep them in."""
    global MADE
    keep = os.environ.get('BEACH_CACHE')
    if keep:
        name = f"{keep}/{hashlib.md5(repr((sorted(pose.items()), trim, fine, open(__file__).read())).encode()).hexdigest()}.pkl"
        if not os.path.exists(name):
            MADE = []; figure(pose, trim, Matrix(), None, fine)
            pickle.dump(MADE, open(name, 'wb')); MADE = None
            for o in [o for o in bpy.data.objects if o.name.startswith('made_')]: bpy.data.objects.remove(o)
        for n, v, f, c in pickle.load(open(name, 'rb')): solid(n, v, f, c, mats[WEARS[n]], where @ (Matrix() if n in ('body', 'suit') else head_at(pose)))
    else: figure(pose, trim, where, mats, fine)


WEARS = dict(body='skin', suit='cloth', head='skin', hair='hair', lens='gloss', rim='gloss')


def head_at(pose):
    p = {**STAND, **pose}; yaw, pitch = map(math.radians, p['look'])
    return Matrix.Translation(p['head']) @ Matrix.Rotation(math.pi + yaw, 4, 'Z') @ Matrix.Rotation(pitch, 4, 'X')


def figure(pose, trim, where, mats, fine):
    mats = mats or dict.fromkeys(('skin', 'cloth', 'hair', 'gloss'))
    p = {**STAND, **pose}
    j = {k: A(*v) if isinstance(v, (tuple, list)) else v for k, v in p.items()}
    up = unit(j['chest'] - j['hip']); L = np.linalg.norm(j['chest'] - j['hip']) / .40

    def right(deg):
        r = A(math.cos(math.radians(deg)), math.sin(math.radians(deg)), 0); return unit(r - up * (r @ up))

    def torso(P):
        """x across, y forward, s up the spine: 0 at the hips, .4 at the chest."""
        q = P - j['hip']; s = (q @ up) / L
        t = np.clip(s / .4, 0, 1)[..., None]
        r = right(j['hip_r']) * (1 - t) + right(j['chest_r']) * t
        r /= np.linalg.norm(r, axis=-1, keepdims=True)
        q = q - (q @ up)[..., None] * up
        x = (q * r).sum(-1); f = np.cross(r, up)
        return x, (q * f).sum(-1), s

    S = A(-.12, -.05, .03, .12, .2, .28, .36, .43, .50)
    W, D = A(.10, .155, .17, .145, .122, .138, .150, .145, .06), A(.08, .112, .118, .1, .09, .105, .108, .09, .05)

    def trunk(P):
        x, y, s = torso(P)
        w, d = np.interp(s, S, W).astype(np.float32), np.interp(s, S, D).astype(np.float32)
        e = (np.sqrt((x / w) ** 2 + (y / d) ** 2) - 1) * np.minimum(w, d)
        return np.maximum(e, np.maximum(s - .46, -s - .035) * L)

    hipj = lambda k: j['hip'] + right(j['hip_r']) * k * .088 - up * .03

    def hand(P, e, h, side):
        d = unit(h - e); a = unit(np.cross(d, A(0, 0, 1)) + 1e-4); b = np.cross(a, d)
        f = cone(P, h - d * .01, h + d * .035, .027, .032)
        for i in range(4):
            o = h + d * .045 + a * (i - 1.5) * .017
            f = smin(f, cone(P, o, o + d * .04 - b * .012, .0125, .0105), .008)
        return smin(f, cone(P, h + b * .02, h + b * .045 + d * .035, .0135, .0115), .012)

    def bare(P):
        f = smin(trunk(P), cone(P, j['chest'] + up * .07, j['head'] - A(0, 0, .05), .056, .05), .045)
        for q, k in (('l', 1), ('r', -1)):
            leg = smin(cone(P, hipj(k), j['k' + q], .09, .051), cone(P, j['k' + q], j['a' + q], .050, .031), .03)
            # a calf
            c = j['k' + q] * .68 + j['a' + q] * .32
            leg = smin(leg, egg(P, c + A(0, .012, 0), (.047, .054, .11)), .03)
            heel = j['a' + q] + unit(j['a' + q] - j['t' + q]) * .02 - A(0, 0, .03)
            foot = smin(cone(P, j['a' + q], heel, .036, .032), cone(P, heel, j['t' + q], .034, .03), .02)
            f = smin(f, smin(leg, foot, .025), .022)
            arm = smin(cone(P, j['s' + q], j['e' + q], .052, .037), cone(P, j['e' + q], j['h' + q], .038, .026), .015)
            f = smin(f, smin(arm, hand(P, j['e' + q], j['h' + q], k), .015), .03)
        return f

    pts = np.array([v for v in j.values() if isinstance(v, np.ndarray) and v.size == 3])
    lo, hi = pts.min(0) - .2, pts.max(0) + .2
    s = .0072 / fine
    P, o = grid(lo, hi, s)
    F = bare(P)

    def flesh(v):
        c = np.tile(SKIN, (len(v), 1))
        warm = np.zeros(len(v))
        for k in ('kl', 'kr', 'el', 'er', 'tl', 'tr', 'hl', 'hr'): warm += np.exp(-((v - j[k]) ** 2).sum(-1) / .0035)
        return c * (1 - .22 * np.clip(warm, 0, 1)[:, None] * A(.25, 1, 1))
    out = [mesh('body', F, o, s, flesh, mats['skin'], where)]

    # swimwear: a sporty top and high-waisted shorts, lying on the skin
    x, y, h = torso(P)
    ax = np.abs(x)
    neck = np.where(y > 0, .335, .37) + 2.2 * np.clip(ax - .035, 0, 1) ** 1.0 * .9
    strap = np.maximum(ax - .108, .062 - ax)
    top = np.maximum(np.maximum(.215 - h, np.minimum(h - neck, np.maximum(strap, h - .5))), ax - .15 - .02 * (h < .33))
    top = np.maximum(top, trunk(P) - .03)
    bottom = np.maximum(h - .135, -.125 - h)
    bottom = np.maximum(bottom, np.minimum(trunk(P), np.minimum(cone(P, hipj(1), j['kl'], .09, .051), cone(P, hipj(-1), j['kr'], .09, .051))) - .03)
    suit = np.minimum(np.maximum(F - .0085, top), np.maximum(F - .0085, bottom))

    def cloth(v):
        x, y, h = torso(v)
        w = np.abs(((h / .034) % 1) - .5) - .25
        c = INK + (CREAM - INK) * step(w, .16)[:, None]
        band = np.maximum(step(np.abs(h - .122) - .014, .004), step(np.abs(h - .226) - .012, .004))
        band = np.maximum(band, step(.412 - h, .004))
        return c * (1 - band[:, None]) + A(*trim) * band[:, None]
    out.append(mesh('suit', suit, o, s, cloth, mats['cloth'], where))

    # the head, in its own space: x to the figure's left, y forward, z up
    H = head_at(pose)
    s = .0034 / fine
    P, o = grid((-.2, -.21, -.29), (.2, .22, .24), s)
    face = smin(egg(P, (0, 0, .015), (.121, .132, .142)), egg(P, (0, .03, -.062), (.088, .093, .088)), .05)
    face = smin(face, egg(P, (0, .137, -.022), (.017, .021, .017)), .014)
    for k in (-1, 1):
        face = smin(face, egg(P, (k * .122, -.005, -.012), (.016, .024, .034)), .01)
        face = smin(face, egg(P, (k * .058, .088, -.038), (.034, .032, .028)), .025)

    def features(v):
        c = np.tile(SKIN, (len(v), 1)); x, y, z = v.T; ax = np.abs(x); front = y > .03
        def lay(m, col):
            m = np.clip(m * front, 0, 1)[:, None]; c[:] = c * (1 - m) + A(*col) * m
        lay(.42 * np.exp(-(((ax - .072) / .024) ** 2 + ((z + .036) / .017) ** 2)), (.86, .27, .22))
        e = lambda cx, cz, rx, rz, xx=ax: step(np.sqrt(((xx - cx) / rx) ** 2 + ((z - cz) / rz) ** 2) - 1, .14)
        eye = e(.047, .014, .0215, .023)
        lay(eye, (.95, .94, .91))
        lay(np.minimum(eye, e(.0455, .013, .0145, .0185)), (.20, .09, .04)); lay(np.minimum(eye, e(.0455, .013, .0085, .012)), (.015, .01, .01))
        lay(e(.053, .021, .0048, .0052, x) + e(-.041, .021, .0048, .0052, x), (1, 1, 1))
        lid = .0375 - 26 * (ax - .046) ** 2 + .12 * (ax - .046)
        lay(step(np.maximum(np.abs(z - lid + .001) - .0036, np.abs(ax - .049) - .027), .002), HAIR * .6)
        brow = .064 - 9 * (ax - .046) ** 2 + .10 * (ax - .046)
        lay(step(np.maximum(np.abs(z - brow) - (.0062 - .09 * np.clip(ax - .045, 0, 1)), np.abs(ax - .049) - .026), .002), HAIR)
        m = .043; hi_ = -.058 + 5.5 * x ** 2; lo_ = hi_ - .036 * np.sqrt(np.clip(1 - (x / m) ** 2, 0, 1))
        rim = np.maximum(np.maximum(z - hi_ - .0045, lo_ - .0045 - z), ax - m - .004); lay(step(rim, .002), (.60, .16, .14))
        inn = np.maximum(np.maximum(z - hi_, lo_ - z), ax - m); lay(step(inn, .002), (.22, .03, .035))
        lay(step(np.maximum(inn, hi_ - .0155 - z), .002), (.96, .95, .92))
        lay(step(np.maximum(inn, np.sqrt((x / .024) ** 2 + ((z + .098) / .014) ** 2) * .014 - .014), .002), (.80, .26, .26))
        return c
    W2 = where @ H
    out.append(mesh('head', face, o, s, features, mats['skin'], W2))

    hair = np.maximum(egg(P, (0, -.012, .022), (.137, .143, .152)), -egg(P, (.0, .15, -.045), (.125, .15, .137)))
    rng = np.random.default_rng(4)
    for i in range(27):
        a = math.radians(64 + 232 * i / 26)          # round the back, from one temple to the other
        long_ = -.150 + .014 * math.sin(i * 2.1)
        prev = None; ph = rng.uniform(0, 6.28)
        for n in range(9):
            t = n / 8
            z = .13 + (long_ - .13) * t
            out_ = 1.0 + .24 * t ** 1.4 + .055 * math.sin(t * 11 + ph) * t
            rad = math.sqrt(max(0, 1 - (max(z - .02, 0) / .16) ** 2))
            q = (math.sin(a) * .133 * rad * out_ + .012 * math.cos(t * 11 + ph) * math.cos(a) * t, math.cos(a) * .137 * rad * out_ - .012, z)
            if prev is not None: hair = smin(hair, cone(P, prev, q, .027 - .010 * (t - .12) , .027 - .010 * t), .009)
            prev = q
    for k, pts_ in ((1, ((.03, .075, .15), (.08, .098, .112), (.122, .062, .06), (.142, .02, -.01))), (-1, ((.02, .075, .152), (-.05, .108, .122), (-.112, .078, .068), (-.142, .025, -.005)))):
        for a, b in zip(pts_, pts_[1:]): hair = smin(hair, cone(P, a, b, .024, .021), .016)

    def strands(v):
        n = np.sin(np.arctan2(v[:, 0], v[:, 1]) * 46 + 9 * np.sin(v[:, 2] * 28)) * .5 + .5
        return HAIR * (1 + .22 * n[:, None]) + A(.07, .035, .015) * np.clip((v[:, 2:3]) / .15, 0, 1)
    out.append(mesh('hair', hair, o, s, strands, mats['hair'], W2))

    # sunglasses, pushed up into the hair
    G = Matrix.Translation((0, .125, .142)) @ Matrix.Rotation(math.radians(46), 4, 'X')
    Q = P @ np.array(G.inverted().to_3x3(), np.float32).T + A(*G.inverted().translation)
    bend = Q[..., 1] + 2.3 * Q[..., 0] ** 2
    q = np.sqrt(((np.abs(Q[..., 0]) - .053) / .043) ** 2 + (Q[..., 2] / .034) ** 2) - 1
    lens = np.maximum(q * .034, np.abs(bend - .012) - .004)
    rim = np.maximum(np.abs(q * .034 + .001) - .006, np.abs(bend - .012) - .0085)
    rim = np.minimum(rim, np.maximum(np.maximum(np.abs(Q[..., 2] - .012) - .005, np.abs(Q[..., 0]) - .014), np.abs(bend - .012) - .006))
    for k in (-1, 1): rim = np.minimum(rim, cone(P, (k * .096, .095, .148), (k * .15, -.02, .05), .0055, .005))
    out.append(mesh('lens', lens, o, s, lambda v: np.tile(A(.02, .022, .03), (len(v), 1)), mats['gloss'], W2))
    out.append(mesh('rim', rim, o, s, lambda v: np.tile(A(*trim), (len(v), 1)), mats['gloss'], W2))
    return out, j


def ring(at, axis, r, thick, mat, where):
    """A wristband."""
    from mathutils import Vector
    bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=thick, major_segments=40, minor_segments=10)
    o = bpy.context.object; o.matrix_world = where @ Matrix.Translation(at) @ Vector(axis).to_track_quat('Z', 'Y').to_matrix().to_4x4()
    o.data.materials.append(mat); o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); return o


def paddle(where, trim, mats):
    """A wooden beach paddle; the grip runs up through the origin."""
    P, o = grid((-.16, -.03, -.09), (.16, .03, .46), .0045)
    b = np.maximum(np.sqrt((P[..., 0] / .135) ** 2 + ((P[..., 2] - .29) / .145) ** 2) * .135 - .135, np.abs(P[..., 1]) - .006)
    b = smin(b, np.maximum(np.maximum(np.abs(P[..., 0]) - .05 + .2 * (P[..., 2] - .08), np.abs(P[..., 2] - .12) - .06), np.abs(P[..., 1]) - .006), .03)
    grip = cone(P, (0, 0, -.06), (0, 0, .085), .021, .017)

    def wood(v):
        c = A(.84, .63, .40) * (1 + .07 * np.sin(v[:, 0:1] * 190 + 3 * np.sin(v[:, 2:3] * 9)))
        m = step(np.abs(v[:, 2] - .29 - .0) - .022, .004)[:, None]
        return c * (1 - m) + A(*trim) * m
    mesh('blade', b, o, .0045, wood, mats['cloth'], where); mesh('grip', grip, o, .0045, lambda v: np.tile(INK, (len(v), 1)), mats['cloth'], where)
