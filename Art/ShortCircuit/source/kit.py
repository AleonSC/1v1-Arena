"""Small things the looks share: materials, shapes, the track's line, the cars, and models borrowed from the game."""
import math, os
import bpy, numpy as np
from mathutils import Matrix, Vector
from scipy.spatial import cKDTree
from scipy.ndimage import zoom

HERE = os.path.dirname(os.path.abspath(__file__)); GAME = os.path.join(HERE, '../../../Assets/Resources')
BLUE, RED, WHITE, BLACK = (.05, .36, .92), (.92, .12, .10), (.95, .95, .93), (.05, .05, .06)
T = Matrix.Translation
R = lambda d, a='Z': Matrix.Rotation(math.radians(d), 4, a)
S = lambda x, y=None, z=None: Matrix.Diagonal((x, x if y is None else y, x if z is None else z, 1))
lin = lambda c: np.where(np.asarray(c) < .04045, np.asarray(c) / 12.92, ((np.asarray(c) + .055) / 1.055) ** 2.4)
soft = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(x, float) - a) / (b - a), 0, 1))
mats = {}


def noise(shape, cell, seed=0):
    r = np.random.default_rng(seed); h, w = shape; cell = max(2, int(cell))
    return np.clip(zoom(r.random((h // cell + 3, w // cell + 3)), cell, order=3)[:h, :w], 0, 1)
def fbm(shape, cell, seed=0, n=4): return sum(noise(shape, cell / 2 ** i, seed + i) / 2 ** (i + 1) for i in range(n)) / (1 - .5 ** n)


def mat(color=(1, 1, 1), rough=.5, coat=0., metal=0., vertex=False, image=None, emit=0., bump=None, alpha=None, sheen=0.):
    key = None if image is not None or bump is not None else (tuple(color), rough, coat, metal, vertex, emit, alpha, sheen)
    if key in mats: return mats[key]
    m = bpy.data.materials.new('m'); m.use_nodes = True; t = m.node_tree; p = t.nodes['Principled BSDF']; c = (*[float(v) for v in lin(color)], 1)
    p.inputs['Base Color'].default_value = c; p.inputs['Roughness'].default_value = rough; p.inputs['Metallic'].default_value = metal
    p.inputs['Coat Weight'].default_value = coat; p.inputs['Coat Roughness'].default_value = .04; p.inputs['Sheen Weight'].default_value = sheen
    if emit: p.inputs['Emission Color'].default_value = c; p.inputs['Emission Strength'].default_value = emit
    if vertex: a = t.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; t.links.new(a.outputs[0], p.inputs['Base Color'])
    if alpha is not None: p.inputs['Alpha'].default_value = alpha
    if image is not None:
        x = t.nodes.new('ShaderNodeTexImage'); x.image = picture(image); x.extension = 'EXTEND'; t.links.new(x.outputs[0], p.inputs['Base Color'])
        if image.shape[2] == 4: t.links.new(x.outputs[1], p.inputs['Alpha'])
    if bump is not None:
        x = t.nodes.new('ShaderNodeTexImage'); x.image = picture(np.repeat(bump[0][..., None], 3, 2), 'Non-Color'); b = t.nodes.new('ShaderNodeBump')
        b.inputs['Strength'].default_value = 1; b.inputs['Distance'].default_value = bump[1]; t.links.new(x.outputs[0], b.inputs['Height']); t.links.new(b.outputs[0], p.inputs['Normal'])
    m['is'] = (*[float(v) for v in color], rough, coat, metal, emit)  # for Art/ShortCircuit/pack.py
    if key: mats[key] = m
    return m


def picture(a, space='sRGB'):
    b = np.ones((*a.shape[:2], 4), np.float32); b[..., :a.shape[2]] = np.clip(a, 0, 1)
    im = bpy.data.images.new('i', a.shape[1], a.shape[0], alpha=True); im.colorspace_settings.name = space; im.pixels.foreach_set(b[::-1].ravel()); im.pack(); return im


def mesh(V, F, m, smooth=True, at=None, col=None, uv=None, pick=None):
    """F is one array of faces with the same number of corners, or a list of faces."""
    me = bpy.data.meshes.new('x')
    if isinstance(F, np.ndarray):
        k = F.shape[1]; me.vertices.add(len(V)); me.vertices.foreach_set('co', np.asarray(V, np.float32).ravel()); me.loops.add(F.size); me.loops.foreach_set('vertex_index', F.astype(np.int32).ravel())
        me.polygons.add(len(F)); me.polygons.foreach_set('loop_start', np.arange(0, F.size, k, dtype=np.int32)); me.update(calc_edges=True)
    else: me.from_pydata([tuple(v) for v in V], [], [tuple(f) for f in F]); me.update()
    for q in (m if isinstance(m, (list, tuple)) else [m]): me.materials.append(q)
    me.polygons.foreach_set('use_smooth', np.full(len(me.polygons), smooth))
    if pick is not None: me.polygons.foreach_set('material_index', np.asarray(pick, np.int32))
    if col is not None: a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[lin(col), np.ones(len(V))].astype(np.float32).ravel())
    if uv is not None: l = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', l); me.uv_layers.new().data.foreach_set('uv', np.asarray(uv, np.float32)[l].ravel())
    o = bpy.data.objects.new('x', me); bpy.context.scene.collection.objects.link(o)
    if at is not None: o.matrix_world = at
    return o


def box(size, m, at=Matrix(), round=.02):
    x, y, z = (s / 2 for s in size)
    o = mesh([(a * x, b * y, c * z) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)], [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)], m, False, at)
    if round: b = o.modifiers.new('b', 'BEVEL'); b.width = min(round, min(size) * .45); b.segments = 3
    return o


def lathe(prof, m, at=Matrix(), n=32, smooth=True):
    """prof is (radius, height) along z."""
    p = np.array(prof, float); k = len(p); a = np.arange(n) / n * math.tau
    V = np.stack([np.outer(np.cos(a), p[:, 0]), np.outer(np.sin(a), p[:, 0]), np.tile(p[:, 1], (n, 1))], -1).reshape(-1, 3)
    F = np.array([(i * k + j, (i + 1) % n * k + j, (i + 1) % n * k + j + 1, i * k + j + 1) for i in range(n) for j in range(k - 1)])
    return mesh(V, F, m, smooth, at)


def tube(pts, r, m, at=Matrix(), n=8):
    p = np.array(pts, float); t = np.gradient(p, axis=0); V = []
    for q, d in zip(p, t):
        d = d / np.linalg.norm(d); u = np.cross(d, (0, 0, 1) if abs(d[2]) < .9 else (1, 0, 0)); u /= np.linalg.norm(u); v = np.cross(d, u)
        V += [q + r * (math.cos(a) * u + math.sin(a) * v) for a in np.arange(n) / n * math.tau]
    F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(len(p) - 1) for j in range(n)]
    return mesh(V, F + [tuple(range(n))[::-1], tuple(range((len(p) - 1) * n, len(p) * n))], m, True, at)


def loft(rows, m, at=Matrix(), pick=None, n=28, power=3.5, steps=40):
    """rows are (x, half width, bottom, top): a smooth shell through them."""
    r = np.array(rows, float); xs = np.linspace(r[0, 0], r[-1, 0], steps); from_ = np.argsort(r[:, 0])
    w, lo, hi = (np.interp(xs, r[from_, 0], r[from_, i]) for i in (1, 2, 3)); a = (np.arange(n) + .5) / n * math.tau; c, s = np.cos(a), np.sin(a)
    y = np.sign(c) * abs(c) ** (2 / power); z = np.sign(s) * abs(s) ** (2 / power)
    V = np.stack([np.repeat(xs, n), (w[:, None] * y).ravel(), ((hi + lo)[:, None] / 2 + (hi - lo)[:, None] / 2 * z).ravel()], -1)
    F = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(steps - 1) for j in range(n)] + [tuple(range(n))[::-1], tuple(range((steps - 1) * n, steps * n))]
    if rows[0][0] > rows[-1][0]: F = [f[::-1] for f in F]
    o = mesh(V, F, m, True, at)
    if pick: o.data.polygons.foreach_set('material_index', [pick(p.center, p.normal) for p in o.data.polygons])
    return o


def words(t, size, m, at, font='BarlowCondensed-SemiBold'):
    c = bpy.data.curves.new('t', 'FONT'); c.body = t; c.size = size; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.extrude = .002
    f = next(os.path.join(d, x) for d, _, fs in os.walk(os.path.join(HERE, '../../..')) if '.git' not in d for x in fs if x.startswith(font) and x.endswith('.ttf')); c.font = bpy.data.fonts.load(f, check_existing=True)
    o = bpy.data.objects.new('t', c); c.materials.append(m); bpy.context.scene.collection.objects.link(o); o.matrix_world = at; return o


def strands(P, col, h, w, lean, m, blade=False, seed=0):
    """Many small upright things at once: a rug's pile, or grass."""
    n = len(P); r = np.random.default_rng(seed); a = r.random(n) * math.tau; k = 5 if blade else 4; V = np.empty((n, k, 3))
    if blade:
        d = np.stack([np.cos(a), np.sin(a), 0 * a], -1) * w[:, None] / 2; up = np.stack([lean[:, 0], lean[:, 1], h], -1)
        V[:, 0], V[:, 1] = P - d, P + d; mid = P + up * (.35, .35, .6); V[:, 2], V[:, 3] = mid + d * .75, mid - d * .75; V[:, 4] = P + up
        b = np.arange(n)[:, None] * 5; F = np.concatenate([b + (0, 1, 2), b + (0, 2, 3), b + (3, 2, 4)])
    else:
        for i in range(3): V[:, i] = P + np.stack([np.cos(a + i * 2.1) * w / 2, np.sin(a + i * 2.1) * w / 2, 0 * a], -1)
        V[:, 3] = P + np.stack([lean[:, 0], lean[:, 1], h], -1); b = np.arange(n)[:, None] * 4; F = np.concatenate([b + (0, 1, 3), b + (1, 2, 3), b + (2, 0, 3)])
    shade = np.linspace(.62, 1.08, k) if blade else np.array([.72, .72, .72, 1.06])
    return mesh(V.reshape(-1, 3), F, m, True, col=np.clip(col[:, None] * shade[None, :, None], 0, 1).reshape(-1, 3))


class Track:
    def __init__(self, pts, wide, n=4000):
        p = np.array(pts, float); k = len(p); t = np.arange(n) / n * k; i = t.astype(int); f = (t - i)[:, None]; g = lambda j: p[(i + j) % k]
        q = .5 * (2 * g(0) + (g(1) - g(-1)) * f + (2 * g(-1) - 5 * g(0) + 4 * g(1) - g(2)) * f ** 2 + (3 * g(0) - g(-1) - 3 * g(1) + g(2)) * f ** 3)
        d = np.r_[0, np.cumsum(np.linalg.norm(np.roll(q, -1, 0) - q, axis=1))]; self.long = d[-1]; s = np.arange(n) / n * self.long
        self.p = np.stack([np.interp(s, d, np.r_[q[:, j], q[0, j]]) for j in (0, 1)], -1); self.s = s; self.wide = wide; self.tree = cKDTree(self.p)
        g = np.roll(self.p, -4, 0) - np.roll(self.p, 4, 0); self.dir = g / np.linalg.norm(g, axis=1)[:, None]; self.side = np.stack([-self.dir[:, 1], self.dir[:, 0]], -1)
    def near(self, x, y):
        d, i = self.tree.query(np.stack([x, y], -1), workers=-1); return d, self.s[i], ((np.stack([x, y], -1) - self.p[i]) * self.side[i]).sum(-1)
    def at(self, u, off=0):
        i = int(u % 1 * len(self.p)); p = self.p[i] + self.side[i] * off; return p, math.degrees(math.atan2(self.dir[i, 1], self.dir[i, 0]))


def wheel(r, w, rim, at, turn=0, knobs=18):
    at = at @ R(turn) @ R(90, 'X'); rub = mat((.055, .055, .06), .8)
    lathe([(r * .56, -w * .46), (r * .80, -w * .5), (r * .95, -w * .40), (r * .98, -w * .2), (r * .98, w * .2), (r * .95, w * .40), (r * .80, w * .5), (r * .56, w * .46)], rub, at, 36)
    for z in (1, -1): lathe([(0, z * w * .30), (r * .16, z * w * .34), (r * .2, z * w * .2), (r * .46, z * w * .26), (r * .52, z * w * .47), (r * .6, z * w * .47)], mat(rim, .3, 1), at, 28)
    lathe([(0, w * .5), (r * .10, w * .5), (r * .10, 0)], mat((.8, .8, .82), .25, metal=1), at, 6, False)
    V, F = [], []
    for i in range(knobs):
        for row in (-1, 0, 1):
            a = (i + (.5 if row == 0 else 0)) / knobs * math.tau; u, v = np.array((math.cos(a), math.sin(a), 0)), np.array((-math.sin(a), math.cos(a), 0)); c = np.array((0, 0, row * w * .32)); b = len(V)
            V += [c + u * (r * e) + v * (f * r * .11) + np.array((0, 0, g * w * .12)) for e in (.93, 1.07) for f in (-1, 1) for g in (-1, 1)]
            F += [tuple(b + j for j in q) for q in ((4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3))]
    mesh(V, F, rub, False, at)


def aerial(at, color, bend=.12):
    s = np.linspace(0, 1, 9); p = [(-.05 * v - bend * v * v, 0, .62 * v) for v in s]; tube(p, .0065, mat((.08, .08, .08), .4), at, 6); e = np.array(p[-1])
    mesh([e, e + (0, .004, -.13), e + (-.20, .02, -.07)], [(0, 1, 2)], mat(color, .6), False, at)


def shocks(at, x, y, z0, z1, lean):
    a, b = np.array((x, y, z0)), np.array((x + lean, y * .52, z1)); tube([a, b], .012, mat((.8, .8, .82), .25, metal=1), at)
    s = np.linspace(.12, .8, 70); w = s * 70; d = b - a; tube([a + d * q + np.array((math.cos(v), math.sin(v) * .8, 0)) * .026 for q, v in zip(s, w)], .0065, mat((.98, .78, .08), .35, .5), at, 5)


def buggy(at, color, number, steer=0):
    """An open-wheeled off-road racer, about a metre and a bit long in this world."""
    paint, trim, dark = mat(color, .25, 1), mat(WHITE, .25, 1), mat(BLACK, .5)
    for y in (1, -1):
        wheel(.135, .12, WHITE, at @ T((.36, .29 * y, .135)), steer); wheel(.165, .18, WHITE, at @ T((-.36, .30 * y, .165)))
        shocks(at, .34, .20 * y, .13, .30, -.03); shocks(at, -.33, .20 * y, .16, .36, .05)
        for x, z in ((.36, .12), (-.36, .14)):
            tube([(x + .06, .05 * y, z), (x, .25 * y, z)], .013, dark, at); tube([(x - .06, .05 * y, z), (x, .25 * y, z)], .013, dark, at)
        tube([(.10, .10 * y, .28), (.0, .095 * y, .47), (-.16, .085 * y, .46), (-.32, .06 * y, .31)], .0115, trim, at)
        loft([(.16, .02, .11, .17), (.08, .05, .09, .20), (-.16, .055, .09, .22), (-.22, .02, .11, .20)], paint, at @ T((0, .145 * y, 0)), steps=14, n=14)
    tube([(.0, -.095, .47), (.0, .095, .47)], .0115, trim, at); tube([(-.16, -.085, .46), (-.16, .085, .46)], .0115, trim, at)
    box((.98, .22, .03), dark, at @ T((0, 0, .09)))
    loft([(.56, .05, .10, .145), (.46, .085, .10, .20), (.26, .115, .10, .265), (.10, .135, .10, .315), (.03, .14, .10, .31), (-.18, .135, .10, .33), (-.34, .09, .11, .30), (-.46, .06, .13, .23)], [paint, trim, dark], at, lambda c, n: 2 if n.z > .3 and -.17 < c.x < .035 and abs(c.y) < .10 else 1 if n.z > .3 and (.028 < abs(c.y) < .058) else 0)
    lathe([(0, .105), (.045, .095), (.075, .055), (.082, .01), (.07, -.04), (.05, -.06)], trim, at @ T((-.07, 0, .37)), 20); box((.035, .11, .035), dark, at @ T((-.005, 0, .385)))
    box((.10, .30, .035), dark, at @ T((.565, 0, .10)))
    w = at @ T((-.50, 0, .42)) @ R(-14, 'Y'); box((.17, .50, .018), paint, w); box((.05, .50, .02), trim, w @ T((-.07, 0, .012)))
    for y in (1, -1): box((.20, .014, .10), trim, w @ T((0, .255 * y, .005))); tube([(-.40, .06 * y, .25), (-.50, .08 * y, .42)], .01, dark, at)
    words(str(number), .17, trim, w @ T((.012, 0, .013)) @ R(-90)); aerial(at @ T((-.30, .09, .28)), color)


def truck(at, color, number, steer=0):
    """A pickup shell on monster truck wheels."""
    paint, trim, dark, glass = mat(color, .25, 1), mat(WHITE, .25, 1), mat(BLACK, .5), mat((.03, .05, .08), .08, 1)
    for y in (1, -1):
        for x in (.36, -.36): wheel(.20, .20, (.98, .80, .10), at @ T((x, .34 * y, .20)), steer if x > 0 else 0, 14); shocks(at, x, .24 * y, .20, .38, 0)
    box((.86, .2, .06), dark, at @ T((0, 0, .22))); tube([(.36, -.3, .2), (.36, .3, .2)], .025, dark, at); tube([(-.36, -.3, .2), (-.36, .3, .2)], .025, dark, at)
    b = at @ T((0, 0, .07))
    loft([(.56, .20, .24, .36), (.53, .23, .22, .40), (.20, .245, .22, .44), (.05, .25, .22, .46), (-.52, .245, .22, .45), (-.56, .23, .24, .43)], [paint, trim, dark], b, lambda c, n: 2 if n.z > .5 and c.x < -.21 and abs(c.y) < .20 else 1 if n.z > .5 and .05 < abs(c.y) < .10 else 0, power=6)
    loft([(.22, .20, .40, .43), (.08, .195, .40, .60), (.04, .19, .40, .63), (-.13, .19, .40, .63), (-.17, .195, .40, .60), (-.20, .20, .40, .43)], [glass, paint], b, lambda c, n: 1 if n.z > .85 or (abs(n.y) > .25 and abs(n.x) > .3) else 0, power=6)
    words(str(number), .2, trim, b @ T((-.045, 0, .631)) @ R(-90))
    tube([(-.24, -.19, .42), (-.25, -.18, .66), (-.25, .18, .66), (-.24, .19, .42)], .014, dark, b)
    for y in (-.12, -.04, .04, .12): lathe([(0, .03), (.03, .03), (.026, -.02), (0, -.02)], mat((1, .95, .7), .2, emit=1.5), b @ T((-.235, y, .685)) @ R(90, 'Y'), 14)
    for y in (1, -1): lathe([(0, .012), (.036, .01), (.04, -.01)], mat((1, .97, .8), .1, 1, emit=.8), b @ T((.555, .155 * y, .33)) @ R(90, 'Y'), 16)
    box((.04, .44, .05), mat((.8, .8, .82), .2, metal=1), b @ T((.575, 0, .25))); aerial(b @ T((-.46, .16, .43)), color)


def rally(at, color, number, steer=0):
    """A little box-shaped rally car."""
    paint, trim, dark, glass = mat(color, .25, 1), mat(WHITE, .25, 1), mat(BLACK, .5), mat((.03, .05, .08), .08, 1)
    for y in (1, -1):
        for x in (.34, -.34): wheel(.13, .11, WHITE, at @ T((x, .235 * y, .13)), steer if x > 0 else 0); lathe([(.150, -.05), (.168, -.05), (.168, .05), (.150, .05)], paint, at @ T((x, .235 * y, .15)) @ R(90, 'X'), 26)
    loft([(.56, .20, .10, .20), (.54, .235, .08, .25), (.22, .25, .08, .31), (.0, .255, .08, .325), (-.48, .25, .08, .325), (-.55, .235, .10, .30)], [paint, trim], at, lambda c, n: 1 if n.z > .5 and -.09 < c.y < .09 else 0, power=6)
    loft([(.24, .215, .27, .30), (.06, .195, .28, .47), (.02, .19, .28, .485), (-.36, .185, .28, .48), (-.50, .21, .28, .32)], [glass, paint, trim], at, lambda c, n: (2 if abs(c.y) < .09 else 1) if n.z > .85 else 1 if (abs(n.y) > .25 and abs(n.x) > .25) or abs(c.x + .15) < .02 and abs(n.y) > .5 else 0, power=6)
    words(str(number), .2, mat(color, .3), at @ T((-.15, 0, .487)) @ R(-90))
    w = at @ T((-.50, 0, .47)) @ R(-10, 'Y'); box((.13, .44, .02), paint, w)
    for y in (1, -1): box((.13, .015, .15), paint, w @ T((0, .21 * y, -.05))); lathe([(0, .012), (.04, .01), (.045, -.01)], mat((1, .97, .8), .1, 1, emit=1), at @ T((.55, .16 * y, .19)) @ R(90, 'Y'), 16)
    for y in (-.09, 0, .09): lathe([(0, .012), (.04, .01), (.045, -.02)], mat((1, .95, .7), .1, 1, emit=1.2), at @ T((.57, y, .255)) @ R(90, 'Y'), 14)
    aerial(at @ T((-.40, .13, .46)), color)


stock = {}
def borrow(path, names, at, size, color=None, rough=.6):
    """Put one of the game's own models, standing on `at` and `size` long."""
    key = (path, names, color)
    if key not in stock:
        old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f'{GAME}/{path}.fbx'); bpy.context.view_layer.update(); new = [o for o in bpy.data.objects if o not in old]; got = []
        for o in new:
            if o.type == 'MESH' and any(o.name.split('.')[0] == n or n == '*' for n in names.split()): got.append((o.data, o.matrix_world.copy()))
        P = np.concatenate([np.array([w @ v.co for v in d.vertices]) for d, w in got]); lo, hi = P.min(0), P.max(0)
        stock[key] = got, T((-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2])), (hi - lo).max()
        for o in new: bpy.data.objects.remove(o)
    got, home, big = stock[key]
    for d, w in got:
        if callable(color) and not d.get('painted'):
            P = np.array([(home @ w @ v.co) / big for v in d.vertices]); a = d.color_attributes['Col']; k = 'POINT' if a.domain == 'POINT' else None; C = lin(color(P)); idx = np.arange(len(P))
            if not k: idx = np.empty(len(d.loops), np.int32); d.loops.foreach_get('vertex_index', idx)
            d.color_attributes.remove(a); a = d.color_attributes.new('Col', 'FLOAT_COLOR', k or 'CORNER'); a.data.foreach_set('color', np.c_[C[idx], np.ones(len(idx))].astype(np.float32).ravel()); d['painted'] = 1
        d.materials.clear(); d.materials.append(mat(color, rough) if color and not callable(color) else mat(vertex=True, rough=rough)); o = bpy.data.objects.new(path, d); bpy.context.scene.collection.objects.link(o); o.matrix_world = at @ S(size / big) @ home @ w


def radio(cam, at, stick=(18, -14)):
    """The remote in your own hands: held under the camera."""
    k = cam.matrix_world @ at; shell, dark, steel = mat((.13, .14, .16), .45), mat((.04, .04, .05), .5), mat((.8, .8, .83), .2, metal=1)
    box((1.5, .92, .22), shell, k, .10); box((1.38, .80, .02), mat((.20, .21, .24), .5), k @ T((0, 0, .115)), .008)
    for x, a in ((-.44, stick[0]), (.44, stick[1])):
        q = k @ T((x, .10, .12)); lathe([(0, .012), (.20, .012), (.225, .02), (.235, .0)], steel, q, 36); lathe([(0, .02), (.15, .03), (.18, .012)], dark, q, 30)
        j = q @ (R(a, 'X') if x < 0 else R(-a, 'Y')); lathe([(.02, 0), (.02, .17), (.055, .18), (.055, .24), (.045, .255), (0, .245)], steel, j, 16)
    box((.40, .30, .02), dark, k @ T((0, .16, .122)), .02); box((.35, .25, .02), mat((.62, .80, .52), .3, emit=.35), k @ T((0, .16, .127)), .01)
    ink = mat((.07, .13, .07), .6); words('BOOST', .085, ink, k @ T((0, .235, .139)))
    for i in range(5): box((.045, .11, .004), ink if i < 4 else mat((.52, .70, .44), .5), k @ T((-.12 + .06 * i, .115, .139)), .005)
    box((.10, .05, .04), mat((.9, .15, .1), .4), k @ T((0, -.16, .13)), .01); words('ON', .055, mat(WHITE), k @ T((-.13, -.16, .127)))
    words('ARENA RC', .075, mat(WHITE), k @ T((0, -.31, .127))); tube([(0, .44, .02), (.0, .62, .06)], .035, dark, k); tube([(0, .6, .06), (0, 1.35, .22)], .014, steel, k); lathe([(0, .03), (.03, 0), (0, -.03)], steel, k @ T((0, 1.35, .22)), 12)


CARS = dict(buggy=buggy, truck=truck, rally=rally)
