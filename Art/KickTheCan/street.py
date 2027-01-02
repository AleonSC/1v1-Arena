"""The street of Kick the Can, and the light on it. python3 street.py [samples]  ->  Assets/Resources/KickTheCan/Street.bytes

All of it is clay, with round edges; the houses, trees and bins are those of the mockup (Art/KickTheCan/source/kids.py). Nothing on it ever moves, so Cycles works out once
how much of the lamps gets to each point, and the game only has to draw it. What the two of them can run into is also in Scenarios/KickTheCan/Sim/Street.cs: move something in both.
"""
import os, sys
from shapes import *
sys.path.insert(0, os.path.join(HERE, '..', '..', 'Art', 'KickTheCan', 'source'))
_argv, sys.argv = sys.argv, sys.argv[:1]
import kids
from kids import *
import kit as mock   # the mockups' own shapes
import bpy, bmesh
sys.argv = _argv
FROM = Vector((-.50, .62, .86)).normalized()   # where the light comes from: TinEye.cs and press.py have the same, with y up
clear()


def mat(c, *a, glow=0, kind=None, **k):
    name = f'{c}|{GLOW if glow else MATTE if kind is None else kind}'; return bpy.data.materials.get(name) or bpy.data.materials.new(name)


for m in (mock, kids): m.mat = mat
kids.STYLE[0] = mat
bevelled = mock.box
def box(loc, size, m, bevel=None, rot=(0, 0, 0)):
    """Rounded as far as anybody comes close to it."""
    at_ = mock.W[-1] @ Vector(loc); near = abs(at_.y) < 19 and abs(at_.x) < 13 and min(size) * mock.W[-1].median_scale > .025; o = bevelled(loc, size, m, (min(.05, min(size) * .30) if bevel is None else bevel * 1.7) if near else 0, rot)
    for q in o.modifiers:
        if q.type == 'BEVEL': q.segments = 2 if min(size) > .4 else 1
    return o
def thinner(fn, most):
    def f(*a, **k): k['n'] = min(k.get('n', most), most); return fn(*a, **k)
    return f
kids.box = mock.box = box
for n, most in (('lathe', 18), ('cyl', 26), ('torus', 16)): f = thinner(getattr(mock, n), most); setattr(mock, n, f); setattr(kids, n, f); globals()[n] = f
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
ground(-5.3, 5.3, -14, 14, 0, '6d6763', ROAD, .15)
ground(-5.3, 5.3, 14, 34, 0, '6d6763', ROAD, .5); ground(-5.3, 5.3, 34, 110, 0, '6d6763', ROAD, 3); ground(-5.3, 5.3, -44, -14, 0, '6d6763', ROAD, .6)
for q in (-1, 1):
    for y0, y1, s in ((-14, 14, .25), (14, 40, .8), (40, 110, 5), (-44, -14, .9)):
        X = sorted((q * 5.45, q * 7.15)); ground(X[0], X[1], y0, y1, .10, '6fae4c', GRASS, s)
        X = sorted((q * 7.15, q * 8.5)); ground(X[0], X[1], y0, y1, .115, 'dccfb8', MATTE, s * 1.4)
        X = sorted((q * 8.5, q * 40)); ground(X[0], X[1], y0, y1, .10, '6aa848', GRASS, max(s * 4, 1.4))
    for y in range(-44, 60): box((q * 5.37, y + .5, .055 + rnd.uniform(-.006, .006)), (.17, .95, .16), mat(rnd.choice(('cfc6b4', 'c6bca9', 'd6cebd'))), .035, (0, 0, rnd.uniform(-.8, .8)))
ground(-60, 60, -90, -44, .08, '6aa848', GRASS, 6)
for i in range(9):  # cracks, mended with tar
    x, y = rnd.uniform(-4.5, 4.5), rnd.uniform(-12, 8); p = [(x, y)]
    for k in range(9): x = max(-5, min(5, x + rnd.uniform(-.35, .35))); y += rnd.uniform(.35, .7); p.append((x, y))
    ribbon(p, rnd.uniform(.020, .045), '4a4544')
mock.lathe([(.43, .001), (.42, .016), (.38, .018), (.36, .010), (.001, .010)], mat('6a676c'), (1.9, -7.2, 0)); [box((1.9 + x, -7.2, .013), (.05, .5, .014), mat('8b888e'), .003) for x in (-.2, -.1, 0, .1, .2)]
for i in range(110):  # crumbs
    x, y = rnd.uniform(-5.1, 5.1), rnd.uniform(-13, 13); q = rnd.uniform(.012, .035); mock.lathe([(q * math.sin(k / 4 * math.pi), -q * .6 * math.cos(k / 4 * math.pi)) for k in range(5)], mat(rnd.choice(('7d7672', '5f5a58', '8d8378', 'cfc6b4'))), (x, y, q * .3), n=7)
chalk = 'f4ead8'
for k, (x, y) in enumerate([(0, 0), (0, .6), (-.3, 1.2), (.3, 1.2), (0, 1.8), (-.3, 2.4), (.3, 2.4), (0, 3.0)]):  # hopscotch
    x -= 2.6; y -= 6.4; e = .27; ribbon([(x - e, y - e), (x + e, y - e), (x + e + .01, y + e), (x - e, y + e + .01), (x - e, y - e)], .03, chalk if k % 3 else 'e8b7c4', .007)

# ---------------------------------------------------------------- the neighbours
cols = [('f0c9a0', 'b04a38', 'c9503c'), ('9cc9c0', '6b4a7a', 'e8b23a'), ('f3dc86', '3f7f86', '7a3f6e'), ('eba392', '58708f', '3f8f8a'), ('c3d59a', 'a8603a', 'd8573f')]
for i in range(-5, 9):
    for q in (-1, 1):
        a, b, c = cols[(i * 2 + (q > 0)) % 5]; y = 1.5 + i * 7.0 + (q > 0) * 1.6; kids.house(q * 11.9, y, -90 if q > 0 else 90, a, b, s=1.75, garage=(i + (q > 0)) % 2 == 0, lit=(i + (q > 0)) % 2 == 1, door=c)
        if abs(i) < 5: box((q * 8.9, y, .125), (1.0 if q else 1, 1.0, .03), mat('dccfb8'))
for i in range(-6, 9):
    for q in (-1, 1): kids.tree(q * 7.75, 5.0 + i * 6.6 + (q > 0) * 2.4, 1.7, ('4f9a45', 'e08a35', '3f8a48', 'd9672f', '86ad3c')[(i * 2 + (q > 0) * 3) % 5], rnd)
for x in range(-28, 29, 5): kids.tree(x + rnd.uniform(-1, 1), -47 + rnd.uniform(-2, 2), 2.8, '4f9a45' if x % 2 else 'e08a35', rnd)
wood = mat('7d5a41')
for i in range(-6, 9):
    y = 1.0 + i * 8; mock.cyl((-6.75, y, 0), (-6.75, y, 6.8), .10, wood); box((-6.75, y, 6.3), (1.8, .1, .12), wood)
    if i < 8:
        for X in (-7.55, -6.75, -5.95): mock.tube([(X, y, 6.4), (X, y + 4, 5.95), (X, y + 8, 6.4)], .020, mat('3a3437'))
white = mat('f7efdd')
for i in range(-2, 4):  # picket fences, with a gap where the path goes
    for q in (-1, 1):
        if (i + (q > 0)) % 2 == 0: continue
        y = 1.5 + i * 7.0 + (q > 0) * 1.6
        for k in range(-12, 13):
            if abs(k) < 4: continue
            w, h, d = .066, .52 + rnd.uniform(-.02, .02), .022; p = [(-w, 0), (w, 0), (w * 1.02, h * .8), (w * .5, h * .95), (0, h), (-w * .5, h * .95), (-w * 1.02, h * .8)]; v = [(q * e * d, x, z) for e in (-1, 1) for x, z in p]
            with mock.at((q * 9.05, y + k * .20, .11), (rnd.uniform(-4, 4), 0, 0)): b = mock.add(mock.mesh(v, [tuple(range(7))[::-q], tuple(range(7, 14))[::q]] + [(a, (a + 1) % 7, 7 + (a + 1) % 7, 7 + a)[::q] for a in range(7)]), white, bevel=.012, seg=1)
        for e in (-1, 1):
            for z in (.17, .38): box((q * 9.09, y + e * 1.6, .11 + z), (.03, 1.75, .055), white, .008)
# Clouds are balls on a wire
for i in range(17):
    a = i / 17 * math.tau + rnd.uniform(-.12, .12); far = rnd.uniform(34, 52); x, y, z = far * math.sin(a), far * math.cos(a), far * rnd.uniform(.26, .52); big = rnd.uniform(1.5, 2.6); side = Vector((math.cos(a), -math.sin(a), 0))
    for k in range(-3, 4):
        r_ = big * (1 - abs(k) * .20) * rnd.uniform(.85, 1.1); p = Vector((x, y, z)) + side * k * big * .72 + Vector((0, 0, r_ * .30)); mock.lathe([(r_ * math.sin(j / 9 * math.pi), -r_ * .92 * math.cos(j / 9 * math.pi)) for j in range(10)], mat('fff3e0'), tuple(p), n=13)
    for k in (-1.4, 1.4): p = Vector((x, y, z)) + side * k * big * .72; mock.cyl(tuple(p), (p.x, p.y, 60), .035, mat('8d8a88'), n=5)
# The street is closed for the evening
for e in (-1, 1):
    Y = e * 13.45
    for x in (-3.9, -1.3, 1.3, 3.9):
        for q in (-1, 1): box((x + q * .95, Y, .36), (.07, .07, .78), mat('d6a765'), 0, (0, 0, 0)); box((x + q * .95, Y, .03), (.08, .62, .06), mat('d6a765'))
        for z in (.36, .66):
            for k in range(8): box((x - .98 + k * .28, Y - e * .05, z), (.28, .045, .17), mat('f7efdd' if k % 2 else 'ee7434'), .010)

# ---------------------------------------------------------------- what they can run into
with mock.at((4.25, 5.2, 0)):
    P, G_, C_, wd = mat('3f9a94', kind=SHINY), mat('3b4a58', kind=SHINY), mat('d3d5d6'), mat('f3e2b8')
    def body(prof, w, m, bev):
        o = mock.add(mock.mesh([(s * w / 2, y, z) for s in (-1, 1) for y, z in prof], [tuple(range(len(prof)))[::-1], tuple(range(len(prof), 2 * len(prof)))] + [(i, (i + 1) % len(prof), len(prof) + (i + 1) % len(prof), len(prof) + i) for i in range(len(prof))]), m, smooth=False)
        b = o.modifiers.new('b', 'BEVEL'); b.width = bev; b.segments = 3; b.limit_method = 'ANGLE'; o.data.shade_smooth(); w = o.modifiers.new('w', 'WEIGHTED_NORMAL'); return o
    body([(-2.02, .34), (2.0, .34), (2.0, .92), (-1.0, .95), (-1.98, .86)], 1.62, P, .13); body([(-1.05, .9), (1.94, .88), (1.8, 1.36), (-.62, 1.38)], 1.42, P, .12)
    box((0, -.86, 1.14), (1.22, .03, .40), G_, 0, (-41.5, 0, 0)); box((0, 1.885, 1.14), (1.2, .03, .34), G_, 0, (16, 0, 0))
    for s in (-1, 1):
        for y, w in ((-.22, .62), (.52, .74), (1.32, .72)): box((s * .705, y, 1.145), (.03, w, .32), G_, 0, (0, -s * 1.5, 0))
        box((s * .815, .02, .64), (.02, 3.7, .24), wd); box((s * .82, .02, .77), (.02, 3.72, .03), mat('e8b23a')); box((s * .82, .02, .51), (.02, 3.72, .03), mat('e8b23a'))
        ball((s * .58, -2.02, .68), .13, mat('ffe9b8', glow=1), (1, .3, .9)); ball((s * .62, 2.01, .68), .1, mat('d2332a', glow=1), (.8, .3, 1.2)); ball((s * .9, -.75, .98), .07, C_, (1, .7, .8))
        for y in (-1.25, 1.25): mock.cyl((s * .62, y, .33), (s * .84, y, .33), .33, mat('3a383d'), n=26, bevel=.05); mock.cyl((s * .8, y, .33), (s * .862, y, .33), .17, C_, n=20, bevel=.015)
    box((0, -2.06, .40), (1.7, .12, .13), C_); box((0, 2.05, .40), (1.7, .12, .13), C_); box((0, -2.03, .66), (.8, .05, .16), C_); [box((0, -2.06, .60 + i * .04), (.78, .02, .012), mat('26262a')) for i in range(4)]
    for s in (-1, 1): box((s * .5, .5, 1.42), (.04, 2.0, .04), C_)
def bin_(x, y, s, c, tilt):
    with mock.at((x, y, 0), (0, 0, x * 40), s):
        ribs = [(.12, 1), (.30, 1), (.48, 1)]; body = [(.19, .0), (.205, .012)] + [(.205 + .05 * z + .020 * math.exp(-min((z - q) ** 2 for q, _ in ribs) / .00032), z) for z in [.03 + i * .02 for i in range(31)]] + [(.20, .645)]
        mock.lathe(body, mat(c), n=18); mock.lathe([(.18, .0), (.270, .004), (.285, .022), (.274, .045), (.20, .092), (.10, .120), (.001, .126)], mat(c), (0, .01, .648), (tilt, 0, 0), n=18); mock.torus((0, .01, .785), .052, .017, mat(c), (90, 0, 0), n=12, k=6)
bin_(-4.7, 3.4, 1.32, 'b3babd', 5); bin_(-4.85, 4.3, 1.32, 'a1a9ae', -4)
with mock.at((4.75, -4.6, 0)):
    box((0, 0, .02), (.44, .44, .04), mat('ee7434')); mock.lathe([(.17, .04), (.115, .3)], mat('ee7434')); mock.lathe([(.117, .3), (.085, .45)], mat('f2ecdf')); mock.lathe([(.085, .45), (.03, .74), (.001, .75)], mat('ee7434'))
with mock.at((-4.4, -7.2, 0), (0, 0, 0)):
    card = mat('d6a463'); box((0, 0, .29), (.96, .76, .58), card); box((0, 0, .583), (.96, .07, .008), mat('f0dcae')); box((-.62, 0, .53), (.36, .74, .014), card, 0, (0, -28, 0)); box((.60, 0, .50), (.36, .74, .014), card, 0, (0, 38, 0)); box((0, -.386, .3), (.3, .006, .2), mat('8d6438'))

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
S = bpy.context.scene; S.world = None; mock.world('ffd9ae', 1.05, top=('fbcf9c', 'f0c4ae', 'c3cfe2', 'a3c3e2'))
sun = bpy.data.lights.new('s', 'SUN'); sun.energy = 4.2; sun.angle = math.radians(5); sun.color = (1.0, .75, .50); so = bpy.data.objects.new('s', sun); so.rotation_euler = FROM.to_track_quat('Z', 'Y').to_euler(); S.collection.objects.link(so)
S.render.engine = 'CYCLES'; S.cycles.samples = int(sys.argv[1]) if len(sys.argv) > 1 else 128; S.cycles.max_bounces = 3; S.cycles.use_denoising = False
b = S.render.bake; b.target = 'VERTEX_COLORS'; b.use_pass_color = False; b.use_pass_direct = b.use_pass_indirect = True; b.margin = 0
bpy.context.view_layer.objects.active = o; o.select_set(True); bpy.ops.object.bake(type='DIFFUSE')
L = np.empty(len(F) * 12, 'f4'); light.data.foreach_get('color', L); L = L.reshape(-1, 4)[:, :3].astype(float)

# Grain goes out where a point has neighbours on the same smooth face
key = np.round(np.concatenate([np.repeat(V[F.ravel()], 1, 0), NO.reshape(-1, 3) * .5], 1), 3); _, w = np.unique(key, axis=0, return_inverse=True); w = w.ravel(); n = w.max() + 1
cnt = np.bincount(w, minlength=n); L = np.stack([np.bincount(w, L[:, i], n) / cnt for i in range(3)], 1)[w]
col = np.repeat(real, 3, 0) * L; gl = np.repeat(kind == GLOW, 3); col[gl] = np.repeat(real, 3, 0)[gl] * (1.9, 1.35, .75)
P, N_, KI = V[F.ravel()], NO.reshape(-1, 3), np.repeat(kind, 3)

# Grass that stands up is rolled between two fingers, and takes the light of the ground under it
from scipy.spatial import cKDTree
g = (KI == GRASS) & (np.abs(P[:, 1]) < 16); T = cKDTree(P[g][:, :2]); LG = L[g]; bp, bn, bc = [], [], []; np.random.seed(4)
blades = [np.array([int(c[i:i + 2], 16) / 255 for i in (0, 2, 4)]) ** 2.2 for c in ('7cbc52', '64a044', '93c85e', '58933f')]
for i in range(520):
    q = rnd.choice((-1, 1)); x0 = q * (5.62 + 1.4 * rnd.random() ** 1.5) if i % 5 else q * rnd.uniform(8.6, 8.95); y0 = rnd.uniform(-15, 15); l0 = LG[T.query((x0, y0))[1]]; own = blades[i % 4]
    for k in range(rnd.choice((3, 3, 4))):
        s = rnd.uniform(.7, 1.3); a = rnd.uniform(0, math.tau); lean = rnd.uniform(.01, .055) * s; x, y = x0 + math.cos(a) * .022, y0 + math.sin(a) * .022; dx, dy = math.cos(a) * lean, math.sin(a) * lean; r = .017 * s; n = 4
        rings = [[((x + dx * t ** 1.5 + r * w * math.cos(e), y + dy * t ** 1.5 + r * w * math.sin(e), .095 + .15 * s * t), (math.cos(e), math.sin(e), up), own * l0 * dark) for e in (j / n * math.tau for j in range(n))] for t, w, up, dark in ((0, 1.15, .2, .62), (.6, .95, .4, 1.0), (1, .15, 1, 1.35))]
        for b0, b1 in zip(rings, rings[1:]):
            for j in range(n):
                for z in (b0[j], b0[(j + 1) % n], b1[(j + 1) % n], b0[j], b1[(j + 1) % n], b1[j]): bp.append(z[0]); bn.append(z[1]); bc.append(z[2])
P = np.concatenate([P, bp]); N_ = np.concatenate([N_, bn]); col = np.concatenate([col, bc]); KI = np.concatenate([KI, np.zeros(len(bp), int)])
# Half as light as it is, as a screen would have it: the shader doubles it again
c8 = np.round(np.clip(col / 2, 0, 1) ** (1 / 2.2) * 255); full = np.concatenate([np.round(P, 4), np.round(N_ * 127), c8, KI[:, None] * 20], 1); u, idx = np.unique(full, axis=0, return_inverse=True); idx = idx.ravel().reshape(-1, 3)
a, b_, c_ = u[idx[:, 0], :3], u[idx[:, 1], :3], u[idx[:, 2], :3]; idx = idx[np.linalg.norm(np.cross(b_ - a, c_ - a), axis=1) > 1e-9]
path = os.path.join(MADE, 'Street.bytes'); write(path, {'Street': (u[:, [0, 2, 1]], u[:, [3, 5, 4]] / 127, u[:, 6:10], None, idx[:, [0, 2, 1]])}); print('Street', len(u), len(idx), os.path.getsize(path), 'mean', col.mean(0), 'most', np.percentile(col, 99))
