"""The street of Kick the Can, and the light on it. python3 street.py [samples]  ->  Assets/Resources/Tin/Street.bytes

The houses, trees and bins are those of the mockup (Mockups/KickTheCan/kids.py). Nothing on it ever moves, so Cycles works out once how much of the evening gets to
each point, and the game only has to draw it. What the two of them can run into is also in Scenarios/Tin/Sim/Street.cs: move something in both.
"""
import os, sys
from shapes import *
sys.path.insert(0, os.path.join(HERE, '..', '..', 'Mockups', 'KickTheCan'))
_argv, sys.argv = sys.argv, sys.argv[:1]
import kids
from kids import *
import kit as mock   # the mockups' own shapes
import bpy, bmesh
sys.argv = _argv
FROM = Vector((-.42, 1.0, .60)).normalized()   # where the light comes from: TinStage.cs has the same, with y up
clear()


def mat(c, *a, glow=0, kind=None, **k):
    name = f'{c}|{GLOW if glow else MATTE if kind is None else kind}'; return bpy.data.materials.get(name) or bpy.data.materials.new(name)


for m in (mock, kids): m.mat = mat
kids.STYLE[0] = mat
bevelled = mock.box
def box(loc, size, m, bevel=0, rot=(0, 0, 0)): return bevelled(loc, size, m, .0, rot)
def thinner(fn, most):
    def f(*a, **k): k['n'] = min(k.get('n', most), most); return fn(*a, **k)
    return f
kids.box = mock.box = box
for n, most in (('lathe', 18), ('cyl', 20), ('torus', 16)): f = thinner(getattr(mock, n), most); setattr(mock, n, f); setattr(kids, n, f); globals()[n] = f
def ball(loc, r, m, s=(1, 1, 1), rot=(0, 0, 0), n=12): return mock.lathe([(r * math.sin(i / 8 * math.pi), -r * math.cos(i / 8 * math.pi)) for i in range(9)], m, loc, rot, n=min(n, 12), s=s)
kids.ball = mock.ball = ball
rnd = random.Random(9)


def ground(x0, x1, y0, y1, z, c, kind, step, flat_=False):
    nx, ny = max(1, round((x1 - x0) / step)), max(1, round((y1 - y0) / step)); v = [(x0 + (x1 - x0) * i / nx, y0 + (y1 - y0) * j / ny, z) for j in range(ny + 1) for i in range(nx + 1)]
    mock.add(mock.mesh(v, [(j * (nx + 1) + i, j * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i + 1, (j + 1) * (nx + 1) + i) for j in range(ny) for i in range(nx)]), mat(c, kind=kind), smooth=False)


def ribbon(pts, w, c, z=.006, kind=MATTE):
    v, f = [], []
    for i, p in enumerate(pts):
        a, b = Vector(pts[max(0, i - 1)]), Vector(pts[min(len(pts) - 1, i + 1)]); d = (b - a).normalized(); s = Vector((-d.y, d.x)) * w / 2; v += [(p[0] + s.x, p[1] + s.y, z), (p[0] - s.x, p[1] - s.y, z)]
        if i: f.append((2 * i - 2, 2 * i - 1, 2 * i + 1, 2 * i))
    mock.add(mock.mesh(v, f), mat(c, kind=kind), smooth=False)


# ---------------------------------------------------------------- the road, the kerbs and the grass
ground(-5.3, 5.3, -14, 14, 0, '4d4b4d', ROAD, .15)
ground(-5.3, 5.3, 14, 34, 0, '4d4b4d', ROAD, .5); ground(-5.3, 5.3, 34, 110, 0, '4d4b4d', ROAD, 3); ground(-5.3, 5.3, -44, -14, 0, '4d4b4d', ROAD, .6)
for q in (-1, 1):
    for y0, y1, s in ((-14, 14, .25), (14, 40, .8), (40, 110, 5), (-44, -14, .9)):
        X = sorted((q * 5.45, q * 7.15)); ground(X[0], X[1], y0, y1, .10, '5f8a3a', GRASS, s)
        X = sorted((q * 7.15, q * 8.5)); ground(X[0], X[1], y0, y1, .115, 'c2bbad', MATTE, s * 1.4)
        X = sorted((q * 8.5, q * 40)); ground(X[0], X[1], y0, y1, .10, '5c8a38', GRASS, max(s * 4, 1.4))
    for y in range(-44, 60): box((q * 5.37, y + .5, .055), (.16, .985, .15), mat('b7b0a2'))
ground(-60, 60, -90, -44, .08, '5c8a38', GRASS, 6)
for i in range(9):  # cracks, mended with tar
    x, y = rnd.uniform(-4.5, 4.5), rnd.uniform(-12, 8); p = [(x, y)]
    for k in range(9): x = max(-5, min(5, x + rnd.uniform(-.35, .35))); y += rnd.uniform(.35, .7); p.append((x, y))
    ribbon(p, rnd.uniform(.014, .03), '2b2a2c')
mock.lathe([(.001, .004), (.36, .004), (.38, .008), (.40, .008), (.41, .001)], mat('3a3a3d'), (1.9, -7.2, 0)); [box((1.9 + x, -7.2, .008), (.05, .5, .006), mat('56565a')) for x in (-.2, -.1, 0, .1, .2)]
chalk = 'e9dcd2'
for k, (x, y) in enumerate([(0, 0), (0, .6), (-.3, 1.2), (.3, 1.2), (0, 1.8), (-.3, 2.4), (.3, 2.4), (0, 3.0)]):  # hopscotch
    x -= 2.6; y -= 6.4; e = .27; ribbon([(x - e, y - e), (x + e, y - e), (x + e + .01, y + e), (x - e, y + e + .01), (x - e, y - e)], .03, chalk if k % 3 else 'e8b7c4', .007)

# ---------------------------------------------------------------- the neighbours
cols = [('d8c6a4', '6d4238'), ('a9bcc4', '4d4a52'), ('e6dcc4', '59463a'), ('c49a86', '4a4246'), ('b9c2a0', '5a3f36')]
for i in range(-5, 9):
    for q in (-1, 1):
        a, b = cols[(i * 2 + (q > 0)) % 5]; y = 1.5 + i * 7.0 + (q > 0) * 1.6; kids.house(q * 11.9, y, -90 if q > 0 else 90, a, b, s=1.75, garage=(i + (q > 0)) % 2 == 0, lit=(i + (q > 0)) % 2 == 1)
        if abs(i) < 5: box((q * 8.9, y, .125), (1.0 if q else 1, 1.0, .03), mat('c2bbad'))
for i in range(-6, 9):
    for q in (-1, 1): kids.tree(q * 7.75, 5.0 + i * 6.6 + (q > 0) * 2.4, 1.7, '5d8038' if i % 2 else '6d7a30', rnd)
for x in range(-28, 29, 5): kids.tree(x + rnd.uniform(-1, 1), -47 + rnd.uniform(-2, 2), 2.8, '5d8038' if x % 2 else '55702e', rnd)
wood = mat('5a4636')
for i in range(-6, 9):
    y = 1.0 + i * 8; mock.cyl((-6.75, y, 0), (-6.75, y, 6.8), .09, wood); box((-6.75, y, 6.3), (1.8, .1, .12), wood)
    if i < 8:
        for X in (-7.55, -6.75, -5.95): mock.tube([(X, y, 6.4), (X, y + 4, 5.95), (X, y + 8, 6.4)], .016, mat('1a1a1c'))
for q in (-1, 1): kids.fence(9.4 if q > 0 else -10.2, 10.2 if q > 0 else -9.4, -.9)
# The street is closed for the evening
for e in (-1, 1):
    Y = e * 13.45
    for x in (-3.9, -1.3, 1.3, 3.9):
        for q in (-1, 1): box((x + q * .95, Y, .36), (.07, .07, .78), mat('c9a06a'), 0, (0, 0, 0)); box((x + q * .95, Y, .03), (.08, .62, .06), mat('c9a06a'))
        for z in (.36, .66):
            for k in range(8): box((x - .98 + k * .28, Y - e * .05, z), (.28, .03, .17), mat('f2ecdf' if k % 2 else 'e0662c'))

# ---------------------------------------------------------------- what they can run into
with mock.at((4.25, 5.2, 0)):
    P, G_, C_, wd = mat('8c3b2a', kind=SHINY), mat('20282c', kind=METAL), mat('c8c8c8', kind=METAL), mat('9a6a3c')
    def body(prof, w, m, bev):
        o = mock.add(mock.mesh([(s * w / 2, y, z) for s in (-1, 1) for y, z in prof], [tuple(range(len(prof)))[::-1], tuple(range(len(prof), 2 * len(prof)))] + [(i, (i + 1) % len(prof), len(prof) + (i + 1) % len(prof), len(prof) + i) for i in range(len(prof))]), m, smooth=False)
        b = o.modifiers.new('b', 'BEVEL'); b.width = bev; b.segments = 2; b.limit_method = 'ANGLE'; return o
    body([(-2.02, .34), (2.0, .34), (2.0, .92), (-1.0, .95), (-1.98, .86)], 1.62, P, .07); body([(-1.05, .9), (1.94, .88), (1.8, 1.36), (-.62, 1.38)], 1.42, P, .07)
    box((0, -.86, 1.14), (1.22, .03, .40), G_, 0, (-41.5, 0, 0)); box((0, 1.885, 1.14), (1.2, .03, .34), G_, 0, (16, 0, 0))
    for s in (-1, 1):
        for y, w in ((-.22, .62), (.52, .74), (1.32, .72)): box((s * .705, y, 1.145), (.03, w, .32), G_, 0, (0, -s * 1.5, 0))
        box((s * .815, .02, .64), (.02, 3.7, .24), wd); box((s * .82, .02, .77), (.02, 3.72, .03), mat('d9b98a')); box((s * .82, .02, .51), (.02, 3.72, .03), mat('d9b98a'))
        ball((s * .58, -2.02, .68), .13, mat('ffe9b8', glow=1), (1, .3, .9)); ball((s * .62, 2.01, .68), .1, mat('d2332a', glow=1), (.8, .3, 1.2)); ball((s * .9, -.75, .98), .07, C_, (1, .7, .8))
        for y in (-1.25, 1.25): mock.cyl((s * .62, y, .33), (s * .84, y, .33), .33, mat('1b1b1e'), n=18); mock.cyl((s * .8, y, .33), (s * .855, y, .33), .17, C_, n=14)
    box((0, -2.06, .40), (1.7, .12, .13), C_); box((0, 2.05, .40), (1.7, .12, .13), C_); box((0, -2.03, .66), (.8, .05, .16), C_); [box((0, -2.06, .60 + i * .04), (.78, .02, .012), mat('26262a')) for i in range(4)]
    for s in (-1, 1): box((s * .5, .5, 1.42), (.04, 2.0, .04), C_)
kids.bin_(-4.7, 3.4, 1.32, '8a9092'); kids.bin_(-4.85, 4.3, 1.32, '7a8083')
with mock.at((4.75, -4.6, 0)):
    box((0, 0, .02), (.44, .44, .04), mat('e0662c')); mock.lathe([(.17, .04), (.115, .3)], mat('e0662c')); mock.lathe([(.117, .3), (.085, .45)], mat('f2ecdf')); mock.lathe([(.085, .45), (.03, .74), (.001, .75)], mat('e0662c'))
with mock.at((-4.4, -7.2, 0), (0, 0, 0)):
    card = mat('b98a55'); box((0, 0, .29), (.96, .76, .58), card); box((0, 0, .583), (.96, .07, .008), mat('d9c08a')); box((-.62, 0, .53), (.36, .74, .014), card, 0, (0, -28, 0)); box((.60, 0, .50), (.36, .74, .014), card, 0, (0, 38, 0)); box((0, -.386, .3), (.3, .006, .2), mat('8d6438'))

# ---------------------------------------------------------------- all of it in one piece
def joined():
    for o in bpy.context.scene.objects:
        if o.type == 'CURVE': o.data.bevel_resolution, o.data.resolution_u = 1, 4
    dg = bpy.context.evaluated_depsgraph_get(); V, F, N_, K = [], [], [], []; at = 0
    for o in list(bpy.context.scene.objects):
        if o.type not in ('MESH', 'CURVE'): continue
        d = bpy.data.meshes.new_from_object(o.evaluated_get(dg)); d.transform(o.matrix_world); flip = o.matrix_world.determinant() < 0; b = bmesh.new(); b.from_mesh(d); bmesh.ops.triangulate(b, faces=b.faces)
        for _ in range(4):  # so that light can change along long walls
            long = []
            for e in b.edges:
                m = (e.verts[0].co + e.verts[1].co) / 2; far = max(0, math.hypot(max(0, abs(m.x) - 5), max(0, abs(m.y) - 13)))
                if e.calc_length() > .42 + far * .10 and abs(m.y) < 26 and m.z > .02: long.append(e)
            if not long: break
            bmesh.ops.subdivide_edges(b, edges=long, cuts=1); bmesh.ops.triangulate(b, faces=b.faces)
        c, kind = o.data.materials[0].name.split('.')[0].split('|') if o.data.materials else ('ffffff', 0); smooth = [p.smooth for p in b.faces]; b.to_mesh(d); b.free()
        no = [tuple(x.vector) for x in d.corner_normals]
        for p in d.polygons:
            t = list(p.loop_indices); t = t[::-1] if flip else t; F.append([at + d.loops[i].vertex_index for i in t]); N_.append([no[i] for i in t]); K.append((c, int(kind)))
        V += [tuple(v.co) for v in d.vertices]; at += len(d.vertices); bpy.data.objects.remove(o); bpy.data.meshes.remove(d)
    return np.array(V), np.array(F), np.array(N_), K


V, F, NO, K = joined(); print('points', len(V), 'triangles', len(F), flush=True)
rgb = np.array([[int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)] for c, _ in K]); kind = np.array([k for _, k in K]); real = np.where(rgb <= .04045, rgb / 12.92, ((rgb + .055) / 1.055) ** 2.4)
d = bpy.data.meshes.new('street'); d.from_pydata(V.tolist(), [], F.tolist()); d.update(); d.normals_split_custom_set(NO.reshape(-1, 3).tolist())
o = bpy.data.objects.new('street', d); bpy.context.scene.collection.objects.link(o)
paint = d.attributes.new('paint', 'FLOAT_COLOR', 'CORNER'); paint.data.foreach_set('color', np.concatenate([np.repeat(real, 3, 0), np.ones((len(F) * 3, 1))], 1).ravel().astype('f4'))
light = d.color_attributes.new('light', 'FLOAT_COLOR', 'CORNER'); d.color_attributes.active_color = light
m = bpy.data.materials.new('bake'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); a = t.nodes.new('ShaderNodeAttribute'); a.attribute_name = 'paint'; b = t.nodes.new('ShaderNodeBsdfDiffuse'); out = t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(a.outputs[0], b.inputs[0]); t.links.new(b.outputs[0], out.inputs[0]); d.materials.append(m)
S = bpy.context.scene; S.world = None; mock.world('ffb968', .95, top=('f7a765', 'd59a8c', '8f9ec4', '5f7fb8'))
sun = bpy.data.lights.new('s', 'SUN'); sun.energy = 5.0; sun.angle = math.radians(1.6); sun.color = (1.0, .62, .30); so = bpy.data.objects.new('s', sun); so.rotation_euler = FROM.to_track_quat('Z', 'Y').to_euler(); S.collection.objects.link(so)
S.render.engine = 'CYCLES'; S.cycles.samples = int(sys.argv[1]) if len(sys.argv) > 1 else 128; S.cycles.max_bounces = 3; S.cycles.use_denoising = False
b = S.render.bake; b.target = 'VERTEX_COLORS'; b.use_pass_color = False; b.use_pass_direct = b.use_pass_indirect = True; b.margin = 0
bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.bake(type='DIFFUSE')
L = np.empty(len(F) * 12, 'f4'); light.data.foreach_get('color', L); L = L.reshape(-1, 4)[:, :3].astype(float)

# Grain goes out where a point has neighbours on the same smooth face
key = np.round(np.concatenate([np.repeat(V[F.ravel()], 1, 0), NO.reshape(-1, 3) * .5], 1), 3); _, w = np.unique(key, axis=0, return_inverse=True); w = w.ravel(); n = w.max() + 1
cnt = np.bincount(w, minlength=n); L = np.stack([np.bincount(w, L[:, i], n) / cnt for i in range(3)], 1)[w]
col = np.repeat(real, 3, 0) * L; gl = np.repeat(kind == GLOW, 3); col[gl] = np.repeat(real, 3, 0)[gl] * (1.9, 1.35, .75)
P, N_, KI = V[F.ravel()], NO.reshape(-1, 3), np.repeat(kind, 3)

# Grass that stands up takes the light of the ground under it
from scipy.spatial import cKDTree
g = (KI == GRASS) & (np.abs(P[:, 1]) < 16); T = cKDTree(P[g][:, :2]); LG = L[g]; bp, bn, bc = [], [], []; np.random.seed(4)
blades = [np.array([int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]) ** 2.2 for c in ('6f9a3e', '587f30', '86a848')]
for i in range(7000):
    q = rnd.choice((-1, 1)); x = q * (5.5 + 1.6 * rnd.random() ** 1.7) if i % 5 else q * rnd.uniform(8.55, 9.6); y = rnd.uniform(-15, 15); s = rnd.uniform(.6, 1.35); a = rnd.uniform(0, math.tau); lean = rnd.uniform(-.04, .07) * s
    l = LG[T.query((x, y))[1]] * blades[i % 3]; dx, dy = math.cos(a), math.sin(a); r = .013 * s
    p = [(x - dx * r, y - dy * r, .1), (x + dx * r, y + dy * r, .1), (x + dx * r * .6 - dy * lean, y + dy * r * .6 + dx * lean, .1 + .09 * s), (x - dy * lean * 2, y + dx * lean * 2, .1 + .16 * s)]
    for tri in ((0, 1, 2), (0, 2, 3)):
        for k in tri: bp.append(p[k]); bn.append((0, 0, 1)); bc.append(l * (.7 if k < 2 else 1.15 if k == 2 else 1.5))
P = np.concatenate([P, bp]); N_ = np.concatenate([N_, bn]); col = np.concatenate([col, bc]); KI = np.concatenate([KI, np.zeros(len(bp), int)])
# Half as light as it is, as a screen would have it: the shader doubles it again
c8 = np.round(np.clip(col / 2, 0, 1) ** (1 / 2.2) * 255); full = np.concatenate([np.round(P, 4), np.round(N_ * 127), c8, KI[:, None] * 20], 1); u, idx = np.unique(full, axis=0, return_inverse=True); idx = idx.ravel().reshape(-1, 3)
a, b_, c_ = u[idx[:, 0], :3], u[idx[:, 1], :3], u[idx[:, 2], :3]; idx = idx[np.linalg.norm(np.cross(b_ - a, c_ - a), axis=1) > 1e-9]
path = os.path.join(MADE, 'Street.bytes'); write(path, {'Street': (u[:, [0, 2, 1]], u[:, [3, 5, 4]] / 127, u[:, 6:10], None, idx[:, [0, 2, 1]])}); print('Street', len(u), len(idx), os.path.getsize(path), 'mean', col.mean(0), 'most', np.percentile(col, 99))
