"""Builds the models of Wish You Were Here: Assets/Resources/WishYouWereHere/Beach.bytes. Needs `pip install bpy numpy scipy scikit-image pillow`, and
MODEL_STORAGE set to a checkout of the Model-Storage repository; README.md says more.

    python3 pack.py            all of it (about a minute)

The workbench, the figures and where things stand come from the mock-up (Art/WishYouWereHere/source). The water's edge, the tanks and what is in the way are
what the game says: Assets/Scripts/Scenarios/WishYouWereHere/Sim/Shore.cs.

Beach.bytes, little-endian: how many meshes; for each a letter count, its name, points, corners, 6 floats (the box it fits in), then all points (3
ushort in that box), normals (3 sbyte and a 0), colours (red, green, blue, and what it is: 0 a thing, 1 sand and sea, 2 water in something, 3 always lit),
and corners (ushort, or int from 65536 points on). Grain.bytes: 256 x 256 dots, four rough numbers each.
"""
import math, os, struct, sys
import bpy, numpy as np
from mathutils import Matrix, Vector
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '../..'); sys.path.insert(0, os.path.join(ROOT, 'Art/WishYouWereHere/source'))
import people, scene, store
from people import A, cone, egg, smin, step, grid, SKIN, HAIR, INK, CREAM
from scene import T, R, BLUE, RED
OUT = os.path.join(ROOT, 'Assets/Resources/WishYouWereHere')

# --- the game's own beach (Shore.cs, and Height in BeachLook.cs)

scene.shore = lambda x: 4.75 + .28 * np.cos(x * .62) + .12 * np.cos(x * 1.5)
def height(x, y): d = y - scene.shore(x); return np.where(d < 0, .02 - .05 * d, np.maximum(.02 - .30 * d, -2.0))
scene.height = height
on = lambda x, y: float(height(np.float64(x), np.float64(y)))
scene.on = lambda x, y: max(on(x, y), -.05)
scene.FLAT = True
bpy.ops.wm.read_factory_settings(use_empty=True)
M = {n: scene.material(n, c) for n, c in dict(wood=(.72, .50, .30), white=(.97, .95, .90), red=RED, blue=BLUE, tank=(.16, .66, .78), rim=(.88, .95, .94), steel=(.80, .74, .55), pole=(.80, .60, .38)).items()}
M.update({n: scene.material(n, vertex=True) for n in ('skin', 'cloth', 'hair', 'gloss')})

# --- out of Blender

srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 0) ** (1 / 2.4) - .055)
MESHES, PICTURES = [], {}
def colour(m, me, p, uv, vc):
    if vc is not None: return None
    b = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None); s = b.inputs['Base Color']
    if s.links and s.links[0].from_node.type == 'TEX_IMAGE':
        im = s.links[0].from_node.image
        if im.name not in PICTURES: a = np.empty(len(im.pixels), np.float32); im.pixels.foreach_get(a); PICTURES[im.name] = a.reshape(im.size[1], im.size[0], -1)
        a = PICTURES[im.name]; u = uv[p.loop_start:p.loop_start + p.loop_total].mean(0) % 1; c = a[min(int(u[1] * a.shape[0]), a.shape[0] - 1), min(int(u[0] * a.shape[1]), a.shape[1] - 1), :3]
        return c if im.name.startswith('palette') else srgb(c)
    word = m.name.split()   # 'Wood D2AE7C 2' says its colour itself
    for w in word:
        if len(w) >= 6 and all(x in '0123456789ABCDEF' for x in w[:6]): return np.array([int(w[i:i + 2], 16) / 255 for i in (0, 2, 4)])
    return srgb(np.array(s.default_value[:3]))


# What the poster's inks make of the colours the models come in
def inked(c): return np.clip(c, 0, 1)


def bake(name, kind=0, turn=0, but=()):
    """All that has been built since the last time becomes one mesh. People and things look along +y there, and ahead here. but: colours that are left out."""
    dg = bpy.context.evaluated_depsgraph_get(); P, N, C, I = [], [], [], []; n = 0; T_ = np.array(Matrix.Rotation(math.radians(turn), 4, 'Z'))
    for o in list(bpy.context.scene.collection.objects):
        e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles(); m = T_ @ np.array(o.matrix_world); nm = np.linalg.inv(m[:3, :3]).T; k = len(me.loops)
        if k:
            v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3); li = np.empty(k, np.int32); me.loops.foreach_get('vertex_index', li)
            no = np.empty(k * 3, np.float32); me.corner_normals.foreach_get('vector', no); no = no.reshape(-1, 3) @ nm.T; no /= np.maximum(np.linalg.norm(no, axis=1, keepdims=True), 1e-9)
            col = np.zeros((k, 4)); vc = me.color_attributes.get('Col'); uv = None
            if me.uv_layers.active: uv = np.empty(k * 2, np.float32); me.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
            if vc is not None: a = np.empty(len(vc.data) * 4, np.float32); vc.data.foreach_get('color', a); col[:, :3] = srgb(a.reshape(-1, 4)[li, :3])
            else:
                known = {}
                for p in me.polygons:
                    mat = me.materials[p.material_index]; tex = uv is not None and any(q.type == 'TEX_IMAGE' for q in mat.node_tree.nodes)
                    if tex or mat.name not in known: known[mat.name] = colour(mat, me, p, uv, None)
                    col[p.loop_start:p.loop_start + p.loop_total, :3] = known[mat.name]
            col[:, :3] = inked(col[:, :3]) * 255 + .5; col[:, 3] = o.get('kind', kind)
            t = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', t); t = t.reshape(-1, 3)
            if np.linalg.det(m[:3, :3]) < 0: t = t[:, ::-1]
            for c in but: t = t[np.abs(col[t[:, 0], :3] / 255 - c).max(1) > .02]
            P.append(v[li] @ m[:3, :3].T + m[:3, 3]); N.append(no); C.append(col.astype(np.uint8)); I.append(t + n); n += k
        e.to_mesh_clear(); bpy.data.objects.remove(o)
    P, N, C, I = (np.concatenate(a) for a in (P, N, C, I)); a, b, c = (P[I[:, i]] for i in range(3)); I = I[np.linalg.norm(np.cross(b - a, c - a), axis=1) > 1e-9]
    P, N = P[:, [0, 2, 1]], N[:, [0, 2, 1]]; I = I[:, [0, 2, 1]]    # east, up, out to sea; and what is in front goes round the other way
    lo, hi = P.min(0), P.max(0); q = np.ascontiguousarray(np.rint((P - lo) / np.maximum(hi - lo, 1e-6) * 65535).astype(np.uint16)); nq = np.ascontiguousarray(np.rint(N * 127).astype(np.int8))
    row = np.concatenate([q.view(np.uint8).reshape(-1, 6), nq.view(np.uint8), C], 1); u, inv = np.unique(row[I.reshape(-1)], axis=0, return_inverse=True); I = inv.reshape(-1).astype(np.uint32); u = np.ascontiguousarray(u)
    MESHES.append((name, len(u), len(I), lo, hi, u[:, :6].copy().view(np.uint16), u[:, 6:9].copy(), u[:, 9:13].copy(), I)); print(f'{name}: {len(I) // 3}, {np.round(hi - lo, 2)}', flush=True)


# --- the two, in pieces. Hips at 0, chest .40 above; a limb runs along +y from its joint.

I4 = Matrix()
def solid(F, lo, s, paint, mat='skin', m=I4): return people.mesh('x', F, lo, s, paint, M[mat], m)
flat = lambda c: lambda v: np.tile(A(*c), (len(v), 1))
warm = lambda *at: lambda v: np.tile(SKIN, (len(v), 1)) * (1 - .22 * np.clip(sum(np.exp(-((v - A(*a)) ** 2).sum(-1) / .0035) for a in at), 0, 1)[:, None] * A(.25, 1, 1))
def stripes(h, trim, bands):
    w = np.abs(((h / .044) % 1) - .5) - .25; c = INK + (CREAM - INK) * step(w, .16)[:, None]; b = np.zeros(len(h))
    for lo, hi in bands: b = np.maximum(b, step(np.maximum(lo - h, h - hi), .004))
    return c * (1 - b[:, None]) + A(*trim) * b[:, None]

THIGH, SHIN, ARM, FORE = .415, .415, .25, .245
S_ = A(-.12, -.05, .03, .12, .2, .28, .36, .43, .50); W_, D_ = A(.10, .155, .17, .145, .122, .138, .150, .145, .06), A(.08, .112, .118, .1, .09, .105, .108, .09, .05)
def trunk(name, trim):
    s = .0105; P, o = grid((-.26, -.17, -.16), (.26, .17, .66), s); x, y, h = P[..., 0], P[..., 1], P[..., 2]
    w, d = np.interp(h, S_, W_).astype(np.float32), np.interp(h, S_, D_).astype(np.float32)
    e = np.maximum((np.sqrt((x / w) ** 2 + (y / d) ** 2) - 1) * np.minimum(w, d), np.maximum(h - .46, -h - .035)); f = smin(e, cone(P, (0, 0, .47), (0, .01, .64), .056, .05), .045)
    for k in (-1, 1): f = smin(f, egg(P, (k * .165, 0, .462), (.054, .054, .054)), .03); f = smin(f, egg(P, (k * .088, 0, -.03), (.092, .092, .092)), .022)
    solid(f, o, s, lambda v: np.tile(SKIN, (len(v), 1)))
    ax = np.abs(x); neck = np.where(y > 0, .335, .37) + 1.98 * np.clip(ax - .035, 0, 1)
    top = np.maximum(np.maximum(np.maximum(.215 - h, np.minimum(h - neck, np.maximum(np.maximum(ax - .108, .062 - ax), h - .5))), ax - .15 - .02 * (h < .33)), e - .03)
    solid(np.minimum(np.maximum(f - .0085, top), np.maximum(f - .0085, h - .135)), o, s, lambda v: stripes(v[:, 2], trim, ((.108, .15), (.20, .238), (.412, 1))), 'cloth'); bake(name)

def limb(name, a, b, long, seen=(), more=None, s=.009, extra=None):
    P, o = grid((-.14, -.14, -.14), (.14, long + .2, .14), s); f = cone(P, (0, 0, 0), (0, long, 0), a, b)
    if more: f = more(P, f)
    solid(f, o, s, warm(*seen)); extra and extra(P, o, f, s); bake(name)

def shorts(trim=None):
    def put(P, o, f, s): solid(np.maximum(f - .0125, P[..., 1] - .175), o, s, lambda v: stripes(-.03 - v[:, 1], (1, 1, 1), ()), 'cloth')
    return put
calf = lambda P, f: smin(f, egg(P, (0, .13, -.012), (.047, .11, .054)), .03)
def hand(P, f):
    f = smin(f, cone(P, (0, FORE - .01, 0), (0, FORE + .035, 0), .027, .032), .015)
    for i in range(4): f = smin(f, cone(P, ((i - 1.5) * .017, FORE + .045, 0), ((i - 1.5) * .017, FORE + .083, .014), .0125, .0105), .008)
    return smin(f, cone(P, (0, FORE, .02), (0, FORE + .035, .045), .0135, .0115), .012)
def foot():
    s = .008; P, o = grid((-.07, -.09, -.08), (.07, .2, .07), s); f = smin(cone(P, (0, 0, 0), (0, -.02, -.035), .036, .032), cone(P, (0, -.02, -.04), (.005, .125, -.045), .034, .03), .02); solid(f, o, s, warm((0, .13, -.045))); bake('Foot')

def head():
    s = .0052; P, o = grid((-.2, -.21, -.29), (.2, .22, .24), s)
    face = smin(egg(P, (0, 0, .015), (.121, .132, .142)), egg(P, (0, .03, -.062), (.088, .093, .088)), .05); face = smin(face, egg(P, (0, .137, -.022), (.017, .021, .017)), .014)
    for k in (-1, 1): face = smin(face, egg(P, (k * .122, -.005, -.012), (.016, .024, .034)), .01); face = smin(face, egg(P, (k * .058, .088, -.038), (.034, .032, .028)), .025)
    def features(mood):
        def paint(v):
            c = np.tile(SKIN, (len(v), 1)); x, y, z = v.T; ax = np.abs(x); front = y > .03
            def lay(m, col): m = np.clip(m * front, 0, 1)[:, None]; c[:] = c * (1 - m) + A(*col) * m
            lay(.42 * np.exp(-(((ax - .072) / .024) ** 2 + ((z + .036) / .017) ** 2)), (.86, .27, .22)); up = .006 if mood == 'gasp' else 0
            e = lambda cx, cz, rx, rz, xx=ax: step(np.sqrt(((xx - cx) / rx) ** 2 + ((z - cz) / rz) ** 2) - 1, .2); eye = e(.047, .014 + up / 2, .0235, .025 + up); lay(eye, (.95, .94, .91))
            lay(np.minimum(eye, e(.0455, .013, .0155, .0195)), (.16, .07, .03)); lay(e(.053, .022, .0055, .006, x) + e(-.041, .022, .0055, .006, x), (1, 1, 1))
            lid = .0375 + up * 1.5 - 26 * (ax - .046) ** 2 + .12 * (ax - .046); lay(step(np.maximum(np.abs(z - lid + .001) - .0042, np.abs(ax - .049) - .027), .003), HAIR * .6)
            brow = .066 + up * 2 - 9 * (ax - .046) ** 2 + (.10 if mood == 'laugh' else -.25) * (ax - .046); lay(step(np.maximum(np.abs(z - brow) - .0064, np.abs(ax - .049) - .026), .003), HAIR)
            if mood == 'gasp': q = np.sqrt((x / .021) ** 2 + ((z + .082) / .026) ** 2) - 1; lay(step(q - .22, .15), (.60, .16, .14)); lay(step(q, .15), (.22, .03, .035)); return c
            hi_ = -.058 + 5.5 * x ** 2; lo_ = hi_ - .037 * np.sqrt(np.clip(1 - (x / .044) ** 2, 0, 1)); lay(step(np.maximum(np.maximum(z - hi_ - .005, lo_ - .005 - z), ax - .048), .003), (.60, .16, .14))
            inn = np.maximum(np.maximum(z - hi_, lo_ - z), ax - .044); lay(step(inn, .003), (.22, .03, .035)); lay(step(np.maximum(inn, hi_ - .016 - z), .003), (.96, .95, .92)); return c
        return paint
    solid(face, o, s, features('laugh')); bake('Face laugh'); solid(face, o, s, features('gasp')); bake('Face gasp')
    s = .0068; P, o = grid((-.2, -.21, -.29), (.2, .22, .24), s); hair = np.maximum(egg(P, (0, -.012, .022), (.137, .143, .152)), -egg(P, (.0, .15, -.045), (.125, .15, .137))); rng = np.random.default_rng(4)
    for i in range(27):
        a = math.radians(64 + 232 * i / 26); long_ = -.150 + .014 * math.sin(i * 2.1); prev = None; ph = rng.uniform(0, 6.28)
        for n in range(9):
            t = n / 8; z = .13 + (long_ - .13) * t; w = 1.0 + .24 * t ** 1.4 + .055 * math.sin(t * 11 + ph) * t; rad = math.sqrt(max(0, 1 - (max(z - .02, 0) / .16) ** 2))
            q = (math.sin(a) * .133 * rad * w + .012 * math.cos(t * 11 + ph) * math.cos(a) * t, math.cos(a) * .137 * rad * w - .012, z)
            if prev is not None: hair = smin(hair, cone(P, prev, q, .027 - .010 * (t - .12), .027 - .010 * t), .009)
            prev = q
    for p in (((.03, .075, .15), (.08, .098, .112), (.122, .062, .06), (.142, .02, -.01)), ((.02, .075, .152), (-.05, .108, .122), (-.112, .078, .068), (-.142, .025, -.005))):
        for a, b in zip(p, p[1:]): hair = smin(hair, cone(P, a, b, .024, .021), .016)
    solid(hair, o, s, lambda v: HAIR * (1 + .22 * (np.sin(np.arctan2(v[:, 0], v[:, 1]) * 46 + 9 * np.sin(v[:, 2] * 28)) * .5 + .5)[:, None]) + A(.07, .035, .015) * np.clip(v[:, 2:3] / .15, 0, 1)); bake('Hair')
    s = .0045; P, o = grid((-.17, -.05, .03), (.17, .20, .22), s); G = Matrix.Translation((0, .125, .142)) @ Matrix.Rotation(math.radians(46), 4, 'X'); Q = P @ np.array(G.inverted().to_3x3(), np.float32).T + A(*G.inverted().translation)
    bend = Q[..., 1] + 2.3 * Q[..., 0] ** 2; q = np.sqrt(((np.abs(Q[..., 0]) - .053) / .043) ** 2 + (Q[..., 2] / .034) ** 2) - 1; lens = np.maximum(q * .034, np.abs(bend - .012) - .004); rim = np.maximum(np.abs(q * .034 + .001) - .0075, np.abs(bend - .012) - .0095)
    rim = np.minimum(rim, np.maximum(np.maximum(np.abs(Q[..., 2] - .012) - .006, np.abs(Q[..., 0]) - .014), np.abs(bend - .012) - .007))
    for k in (-1, 1): rim = np.minimum(rim, cone(P, (k * .096, .095, .148), (k * .15, -.02, .05), .0065, .006))
    for n, t in (('Blue', BLUE), ('Red', RED)): solid(lens, o, s, flat((.03, .03, .05))); solid(rim, o, s, flat(t)); bake(n + ' shades')

def folk():
    for n, t in (('Blue', BLUE), ('Red', RED)):
        trunk(n + ' trunk', t)
        people.paddle(R(-90, 'X'), t, M); bake(n + ' paddle')     # the blade ahead of the hand
    limb('Thigh', .09, .052, THIGH, ((0, THIGH, 0),), extra=shorts()); limb('Shin', .052, .031, SHIN, ((0, 0, 0),), calf); foot()
    limb('Arm', .052, .037, ARM, ((0, ARM, 0),))
    band = lambda P, o, f, s: people.ring((0, FORE * .86, 0), (0, 1, 0), .031, .0065, M['steel'], I4)
    limb('Fore left', .038, .026, FORE, ((0, 0, 0), (0, FORE + .05, 0)), hand, .0075); limb('Fore right', .038, .026, FORE, ((0, 0, 0), (0, FORE + .05, 0)), hand, .0075, band); head()

# --- what there is to carry water in: standing on 0, its front ahead

def vessels():
    for n, model, size, turn in (('Teapot', 'Teapot', .50, 0), ('Bucket', 'tabletop/toy_bucket_spade', .78, 0), ('Potty', 'Potty', .55, 0), ('Pail', 'farm/farm_tool_bucket_metal', .58, 0), ('Can', 'Watering can', .72, 180), ('Wellies', 'Wellington boots', .56, 0), ('Pot', 'Stock pot', .66, 0), ('Cooler', 'Cool box', .82, 0), ('Barrow', 'Wheelbarrow', 1.75, 180), ('Tub', 'interior/bath_bathtub_claw', 1.7, 0)):
        store.put(model, size=size, turn=turn); bake(n, but=((.25, .58, .81), (.91, .95, .97)) if n == 'Tub' else ())    # somebody has left their bath in it
    m = scene.ball((0, 0, .175), .205, M['tank'], (1, 1, .92))
    for v in m.data.vertices: v.co.z = min(max(v.co.z, -.17), .135)
    scene.torus((0, 0, .325), .142, .015, M['rim']); scene.torus((0, 0, .012), .10, .012, M['rim']); store.put('Clownfish', size=.30, matrix=T((.02, -.03, .30)) @ R(-60) @ R(-50, 'Y')); bake('Bowl')

# --- the beach

def words(text, size, m, mat):
    c = bpy.data.curves.new('t', 'FONT'); c.body = text; c.font = bpy.data.fonts.load(os.path.join(ROOT, 'Art/WishYouWereHere/source/fonts/Limelight-Regular.ttf')); c.size = size; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.extrude = .002; c.resolution_u = 4
    o = bpy.data.objects.new('t', c); bpy.context.scene.collection.objects.link(o); o.matrix_world = m; bpy.context.view_layer.update()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); me.materials.clear(); me.materials.append(mat); o = bpy.data.objects.new('w', me); bpy.context.scene.collection.objects.link(o); o.matrix_world = m

def tank(trim, n):
    H = 1.3; r = 1.0
    for a in range(4): scene.box((.62 * (1 if a % 2 else -1), .62 * (1 if a > 1 else -1), .06), (.16, .16, .3), M['wood'])
    scene.cyl((0, 0, .20), 1.08, .1, M['wood'])
    for h, t in ((.29, .06), (.25 + H, .065)): scene.torus((0, 0, h), r, t, M[trim])
    for a in range(4): b = a * math.pi / 2 + math.pi / 4; scene.rod((math.cos(b) * r, math.sin(b) * r, .29), (math.cos(b) * r, math.sin(b) * r, .25 + H), .026, M[trim])
    o = -1 if n == 'Red' else 1     # the flag is on the outer side, where nobody stands behind it
    scene.box((o * r, 0, .25 + H + .32), (.045, .045, .7), M['white']); scene.box((o * (r - .31), 0, .25 + H + .50), (.58, .022, .32), M[trim], bevel=.004); bake(n + ' tank')

def beach():
    s = scene.sheet('sand', -30, 30, -9, 9, .5, height, M['pole']); s['kind'] = 1
    s = scene.sheet('sea', 0, 1, 0, 1, 1, lambda x, y: 0 * x, M['tank']); me = s.data; me.clear_geometry(); ys = [3.6, 6, 9, 14, 25, 60, 200, 900]
    me.from_pydata([(x * max(1, y / 25) * 30, y, .0) for y in ys for x in (-1, 1)], [], [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(len(ys) - 1)]); s['kind'] = 1; bake('Ground')
    land = scene.material('land', (.52, .44, .58))
    for x, y, r, z in ((-52, 120, 26, .30), (-30, 128, 17, .34), (-84, 116, 30, .42), (62, 150, 22, .20), (88, 150, 30, .30)): scene.ball((x, y, -1), r, land, (1, .5, z))
    bake('Hills')
    put = lambda n, x, y, turn=0, size=1, dz=0, tilt=(0, 0): store.put(n, (x, y, on(x, y) + dz), turn, size, tilt)
    # the lifeguard's chair, without the lifeguard
    m = T((0, 5.15, -.12)); W = M['white']; h = 1.95
    for a in (-1, 1):
        for b in (-1, 1): scene.rod(m @ Vector((a * .66, b * .58, -.3)), m @ Vector((a * .45, b * .42, h)), .052, W)
    scene.box((0, 0, h), (1.15, 1.05, .08), W, m); [scene.box((0, -.585 + .025 * i, .25 + i * .32), (1.06 - .07 * i, .06, .07), W, m) for i in range(5)]
    scene.box((0, .40, h + .50), (.95, .06, .62), M['red'], m); [scene.box((a * .48, .08, h + .5), (.07, .7, .06), W, m) for a in (-1, 1)]; [scene.box((a * .48, -.22, h + .27), (.06, .06, .5), W, m) for a in (-1, 1)]
    store.put('Parasol', size=2.5, matrix=m @ T((.62, .5, h - .45)) @ R(-6, 'Y')); scene.torus((0, 0, 0), .25, .075, M['red'], m @ T((0, -.69, .72)) @ R(90, 'X'))
    put('pirate/pirate_town_sandcastle', -2.7, 3.1, 0, 1.45); put('Deckchair', 2.75, 3.1, -200, 1.5); put('Parasol', 8.9, 1.9, 0, 2.7, tilt=(4, 6)); put('Surfboard', -8.5, 3.5, 20, 2.3, -.15, (8, 6))
    put('Pineapple', -4.4, -3.2, 0, .5); put('nature/seashell_starfish', -1.2, -3.45, 30, .36); put('nature/seashell_scallop', 1.35, -3.3, 200, .32); put('nature/seashell_starfish', 6.6, 1.5, 70, .32); put('nature/seashell_scallop', -6.7, 1.4, 20, .28); put('Mug (red)', 3.9, 3.05, 30, .24)
    towel = np.array([[RED, (.97, .95, .9)][(i // 24) % 2] for i in range(240)], np.float32)[:, None].repeat(120, 1); towel = np.where(towel < .04045, towel / 12.92, ((towel + .055) / 1.055) ** 2.4)
    o = scene.sheet('towel', -.5, .5, -.9, .9, .06, lambda x, y: .02 * np.sin(y * 6 + x * 3), scene.material('towel', image=towel)); o.matrix_world = T((-4.4, 3.55, on(-4.4, 3.55) + .04)) @ R(75) @ R(-2, 'X')
    m = m @ T((0, -.62, .42)); scene.box((0, .025, 1.08), (1.24, .04, .62), M['red'], m, .004); scene.box((0, .0, 1.08), (1.16, .02, .54), M['white'], m, .002)     # and a sign on it
    for i, t in enumerate(('NO TAKING', 'THE WATER')): words(t, .19, m @ T((0, -.014, 1.19 - .22 * i)) @ R(90, 'X'), M['red'])
    bake('Beach')
    put('nature/tree_palm_coconut', -9.6, 3.0, 40, 5.6, -.1); put('nature/tree_palm_bent', 9.9, 3.4, 200, 5.8, -.1); put('nature/tree_palm_bent', -11.6, .8, 60, 5.0, -.1); put('nature/tree_palm_coconut', 11.6, .2, 100, 5.4, -.1); bake('Palms')     # apart, because their shade would lie on the players
    store.put('Pelican', size=1.05); bake('Pelican'); store.put('Crab', size=.6); bake('Crab'); store.put('Rubber duck', size=.8); bake('Duck'); store.put('Custom Story Maker/Rowing boat', size=3.4); bake('Boat'); store.put('Sea turtle', size=1.0); bake('Turtle'); store.put('Beach ball', size=.72); bake('Ball'); store.put('Toy sailing boat', size=1.0); bake('Yacht')

def rest():
    tank('blue', 'Blue'); tank('red', 'Red')
    m = M['tank']; scene.cyl((0, 0, .5), 1, 1, m, seg=40); bake('Water', 2)             # 1 wide and 1 high, to be made as large as needed
    scene.cyl((0, 0, 0), 1, .002, m, seg=24); bake('Disc', 2); scene.box((0, 0, 0), (2, 2, .002), m, bevel=0); bake('Sheet', 2); scene.ball((0, 0, 0), 1, scene.material('drop', (.80, .95, .96))); bake('Drop', 3)

def grain():
    """What the page is printed with: the paper's own dots, coarser ones that light breaks off in, and two sizes of blotches."""
    from scipy.ndimage import gaussian_filter
    r = np.random.default_rng(2); n = 256; a = np.empty((n, n, 4), np.float32)
    for i, s in enumerate((.8, 1.7, 9, 22)): g = gaussian_filter(r.normal(size=(n, n)), s, mode='wrap'); a[..., i] = g / g.std() / 6
    open(f'{OUT}/Grain.bytes', 'wb').write((np.clip(a + .5, 0, 1) * 255 + .5).astype(np.uint8).tobytes())

def write():
    out = bytearray(struct.pack('<i', len(MESHES)))
    for n, k, t, lo, hi, p, no, c, i in MESHES: out += bytes([len(n)]) + n.encode() + struct.pack('<ii6f', k, t, *lo, *hi) + p.tobytes() + np.concatenate([no, np.zeros((k, 1), np.uint8)], 1).tobytes() + c.tobytes() + i.astype(np.uint16 if k < 65536 else np.int32).tobytes()
    open(f'{OUT}/Beach.bytes', 'wb').write(out); print(f'{len(out) / 1e6:.2f} MB, {len(MESHES)} meshes, {sum(m[2] for m in MESHES) // 3} triangles')

if __name__ == '__main__': os.makedirs(OUT, exist_ok=True); vessels(); beach(); rest(); folk(); grain(); write()
