"""Builds the models of Moon Race: Assets/Resources/MoonRace/Lunar.bytes. Needs `pip install bpy==5.3.1 numpy`; README.md says more.

    python3 pack.py            all of it (about a minute)

The landers and the children come from the mock-up (Art/MoonRace/source). The ground isn't in here: the game makes it, from Luna.cs.

Lunar.bytes, little-endian: how many meshes; for each a letter count, its name, points, corners, 6 floats (the box it fits in), then all points (3
ushort in that box), normals (3 sbyte and a 0), colours (red, green, blue, and what it is made of: see KIND), and corners (ushort, or int from 65536
points on). East, up, ahead.
"""
import math, os, random, struct, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '../..'); sys.path.insert(0, os.path.join(ROOT, 'Art/MoonRace/source')); sys.dont_write_bytecode = True
from kit import *
import things
from things import carton
from mathutils.bvhtree import BVHTree
FONT = os.path.join(ROOT, 'Assets/Resources/Fonts/GochiHand-Regular.ttf'); OUT = os.path.join(ROOT, 'Assets/Resources/MoonRace'); I4 = Matrix.Identity(4)

# LunarCard.shader knows these
KIND = dict(matt=0, card=1, foil=2, tape=3, sheet=4, glow=5, blanket=6, tissue=7, shiny=8, wool=9)
COLOURS = dict(card=('#c8a06c', 'card'), card2=('#b48a5c', 'card'), tubes=('#c39a68', 'card'), foil=('#eceef0', 'foil'), gold=('#f2bd4a', 'foil'), pinkfoil=('#f36aa6', 'foil'), tape=('#c9c7c3', 'tape'), plate=('#f1efe9', 'matt'), cup=('#dd4a35', 'shiny'), stick=('#dcb880', 'matt'),
    dark=('#1a1716', 'matt'), cap=('#f0b21e', 'shiny'), cap2=('#2f9b6a', 'shiny'), pyjama=('#cfcfd4', 'wool'), mitten=('#ecebe8', 'wool'), skin=('#e0a883', 'matt'), hair=('#5b3720', 'wool'), steel=('#cfd0d4', 'foil'), ink=('#26242b', 'matt'), white=('#efeee9', 'matt'), wool=('#f4f3f1', 'wool'),
    egg=('#a3a3a6', 'wool'), rock=('#97938f', 'card'), t1=('#e2401c', 'tissue'), t2=('#f58a1e', 'tissue'), t3=('#ffd34d', 'tissue'), chalk=('#f2b52a', 'matt'), blanket=('#2a2d45', 'blanket'), flex=('#17301a', 'matt'), l1=('#ffd58f', 'glow'), l2=('#9fc4ff', 'glow'), bulb=('#fff0d0', 'glow'), blue=('#2b7de0', 'matt'), red=('#e0382c', 'matt'),
    sea=('#1f62b4', 'shiny'), land=('#4f9d49', 'shiny'), orange=('#ee7d22', 'tissue2'), cheese=('#f6c62f', 'wool'), hole=('#c8921a', 'matt'), green=('#3c9d5d', 'matt'), pink=('#d8418a', 'matt'), wood=('#a9784c', 'matt'))
KIND['tissue2'] = 0
bpy.ops.wm.read_factory_settings(use_empty=True)
M = {n: bpy.data.materials.new(n) for n in COLOURS}
RGBA = {n: [int(h[i:i + 2], 16) for i in (1, 3, 5)] + [KIND[k]] for n, (h, k) in COLOURS.items()}

# ------------------------------------------------------------------ out of Blender
MESHES = []
def split(P, N, C, most):
    """No edge longer than that, so that there are corners enough for soft shade."""
    for _ in range(12):
        far = np.stack([np.linalg.norm(P[:, (i + 1) % 3] - P[:, i], axis=1) for i in range(3)], 1) > most; many = far.sum(1)
        if not many.any(): break
        out = [(P[many == 0], N[many == 0], C[many == 0])]
        for n in (1, 2, 3):
            s = many == n
            if not s.any(): continue
            f = far[s]; first = np.argmax(f, 1) if n == 1 else (np.argmin(f, 1) + 1) % 3 if n == 2 else np.zeros(len(f), int)
            o = (first[:, None] + np.arange(3)) % 3; r = np.arange(len(f))[:, None]; trio = [a[s][r, o] for a in (P, N, C)]
            A, B, D = ([a[:, i] for a in trio] for i in range(3)); mid = lambda x, y: [(x[0] + y[0]) / 2, (x[1] + y[1]) / 2, x[2]]
            a, b, d = mid(A, B), mid(B, D), mid(D, A)
            for t in {1: ((A, a, D), (a, B, D)), 2: ((A, a, b), (a, B, b), (A, b, D)), 3: ((A, a, d), (a, B, b), (d, b, D), (a, b, d))}[n]: out.append(tuple(np.stack([v[i] for v in t], 1) for i in range(3)))
        P, N, C = (np.concatenate([o[i] for o in out]) for i in range(3))
    return P, N, C

RAYS = []
for i in range(28): z = math.sqrt(1 - (i + .5) / 28); a = i * 2.39996; r = math.sqrt(1 - z * z); RAYS.append((r * math.cos(a), r * math.sin(a), z))
def shade(P, N, far, deep, floor):
    """How shut in every corner is, by looking round from it."""
    n = len(P); q, inv = np.unique(np.round(np.concatenate([P.reshape(-1, 3), N.reshape(-1, 3) * .5], 1), 3), axis=0, return_inverse=True); inv = inv.reshape(-1)
    v = [tuple(p) for p in P.reshape(-1, 3)]; f = [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(n)]
    if floor is not None: k = len(v); v += [(-90, -90, floor), (90, -90, floor), (90, 90, floor), (-90, 90, floor)]; f += [(k, k + 1, k + 2), (k, k + 2, k + 3)]
    tree = BVHTree.FromPolygons(v, f); open_ = np.empty(len(q))
    for i, p in enumerate(q):
        up = V(p[3:]).normalized(); side = up.orthogonal().normalized(); fore = up.cross(side); at = V(p[:3]) + up * .012; hit = 0
        for x, y, z in RAYS:
            d = tree.ray_cast(at, side * x + fore * y + up * z, far)[3]
            if d is not None: hit += 1 - .5 * d / far
        open_[i] = 1 - hit / len(RAYS)
    return (1 - deep + deep * open_)[inv].reshape(n, 3)

def bake(name, most=9, ao=0, deep=.8, floor=None, keep=None, wide=None):
    """All that has been built since the last time becomes one mesh. most: the longest edge. ao: how far it looks round for shade, 0 not at all. wide: round caps and the like get this many corners at most."""
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); P, N, C = [], [], []
    for o in list(bpy.context.scene.collection.objects):
        if o.type == 'EMPTY': continue
        e = o.evaluated_get(dg); me = e.to_mesh()
        if len(me.polygons):
            me.calc_loop_triangles(); m = np.array(o.matrix_world); nm = np.linalg.inv(m[:3, :3]).T; k = len(me.loops)
            v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3) @ m[:3, :3].T + m[:3, 3]; li = np.empty(k, np.int32); me.loops.foreach_get('vertex_index', li)
            no = np.empty(k * 3, np.float32); me.corner_normals.foreach_get('vector', no); no = no.reshape(-1, 3) @ nm.T; no /= np.maximum(np.linalg.norm(no, axis=1, keepdims=True), 1e-9)
            pal = np.array([RGBA[s.name] for s in me.materials], float); t = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', t); t = t.reshape(-1, 3); w = np.empty(len(me.loop_triangles), np.int32); me.loop_triangles.foreach_get('material_index', w)
            if np.linalg.det(m[:3, :3]) < 0: t = t[:, ::-1]
            c = np.repeat(pal[np.minimum(w, len(pal) - 1)][:, None], 3, 1)
            if o.get('paint') is not None: c = globals()[o['paint']](v[li][t], c)
            P.append(v[li][t]); N.append(no[t]); C.append(c)
        e.to_mesh_clear()
    for o in list(bpy.data.objects): bpy.data.objects.remove(o)
    P, N, C = (np.concatenate(a).astype(float) for a in (P, N, C)); s = np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1) > 1e-8; P, N, C = P[s], N[s], C[s]; P, N, C = split(P, N, C, most)
    if ao: C[..., :3] *= shade(P, N, ao, deep, floor)[..., None] ** .6
    P, N = P[..., [0, 2, 1]].reshape(-1, 3), N[..., [0, 2, 1]].reshape(-1, 3); C = np.clip(C.reshape(-1, 4) + .5, 0, 255).astype(np.uint8); I = np.arange(len(P)).reshape(-1, 3)[:, [0, 2, 1]].reshape(-1)
    lo, hi = P.min(0), P.max(0); q = np.ascontiguousarray(np.rint((P - lo) / np.maximum(hi - lo, 1e-6) * 65535).astype(np.uint16)); nq = np.zeros((len(P), 4), np.int8); nq[:, :3] = np.rint(N / np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9) * 127)
    row = np.concatenate([q.view(np.uint8).reshape(-1, 6), nq.view(np.uint8), C], 1); u, inv = np.unique(row, axis=0, return_inverse=True); I = inv.reshape(-1)[I].astype(np.uint32); u = np.ascontiguousarray(u)
    MESHES.append((name, len(u), len(I), lo, hi, u[:, :6].tobytes(), u[:, 6:10].tobytes(), u[:, 10:14].tobytes(), I)); print(f'{name}: {len(u)} points, {len(I) // 3} faces, {np.round(hi - lo, 2)}', flush=True)

def thin(ratio):
    """Fewer faces for everything that has been melted together."""
    for o in bpy.data.objects:
        if o.name.startswith('skin'): d = o.modifiers.new('d', 'DECIMATE'); d.ratio = ratio
def words(txt, size, mat, at, rot=(math.pi / 2, 0, 0)):
    c = bpy.data.curves.new('t', 'FONT'); c.body = txt; c.size = size; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.offset = .004; c.resolution_u = 3; c.font = bpy.data.fonts.load(FONT, check_existing=True); c.materials.append(mat)
    o = bpy.data.objects.new('t', c); bpy.context.scene.collection.objects.link(o); o.location = at; o.rotation_euler = rot; return o
def only(group_, but):
    """Throws away what hangs on another one."""
    for o in list(but.all) + [but.at]: bpy.data.objects.remove(o)

# ------------------------------------------------------------------ the landers
for team, trim, name in (('Red', M['red'], "SAM'S"), ('Blue', M['blue'], 'MOON OR BUST')):
    for half in ('upper', 'lower'):
        up, low = carton(M, trim)
        if half == 'upper': only(up, low); words('THIS WAY UP', .2, M['ink'], (1.8, -.4, 3.32), (math.pi / 2, 0, .06)); words('EGGS', .36, M['ink'], (-1.8, -.4, 3.5), (math.pi / 2, 0, -.06)); words(name, .42 if len(name) < 8 else .3, M['ink'], (0, 1.31, 4.2), (math.pi / 2, 0, math.pi))
        else:
            only(low, up)
            for a in (-math.pi / 2, math.pi / 2, math.pi): words(name, .6 if len(name) < 8 else .36, M['ink'], (1.592 * math.sin(a), -1.592 * math.cos(a), 2.02), (math.pi / 2, 0, a))
        bake(f'{team} {half}', .42, 1.6, .85, 0 if half == 'lower' else None)
def strips(which):
    q = random.Random(5)
    for k in range(9 if which == 'upper' else 7):
        a = k * 2.4; s, c = math.sin(a), math.cos(a); half, z = (1.36, 3.0 + q.uniform(0, 1.5)) if which == 'upper' else (1.6, 1.6 + q.uniform(0, .9))
        side = k % 4; off = q.uniform(-.9, .9); r = Matrix.Rotation(side * math.pi / 2, 4, 'Z'); d = half if side % 2 else (half - .26 if side == 2 and which == 'upper' else 1.12 + .02 if which == 'upper' else half)
        for t in (.7, -.6): o = box((.95, .03, .17), mat=M['tape']); o.matrix_world = r @ Matrix.Translation((off, -d - .03, z)) @ Matrix.Rotation(t + q.uniform(-.2, .2), 4, 'Y')
for h in ('upper', 'lower'): strips(h); bake('Patch ' + h)

# Strips of tissue paper, one metre wide at the top and three long
q = random.Random(1)
for k in range(40):
    a = q.uniform(0, 6.28); s = q.uniform(.3, 1); d = V((math.cos(a), math.sin(a), 0)); n = V((-d.y, d.x, 0)); L = 3 * (1.25 - .7 * s) * q.uniform(.75, 1.1); w = q.uniform(.1, .2) * 1.1; v = []
    for j in range(8): t = j / 7; c = d * .5 * s * (1 + .8 * t + .16 * math.sin(t * 9 + a * 3)) - V((0, 0, L * t)) + n * .08 * math.sin(t * 8 + k); ww = w * (1 - t) ** .7; v += [c - n * ww, c + n * ww]
    mesh(v, [(2 * j, 2 * j + 1, 2 * j + 3, 2 * j + 2) for j in range(7)], M[('t1', 't2', 't3')[0 if s > .74 else 1 if s > .5 else 2]], True)
bake('Flame')

# ------------------------------------------------------------------ the children, in pieces. Hips at 0; a limb runs along +y from its joint.
UPPER, LOWER = .305, .43
for team, trim in (('Red', M['red']), ('Blue', M['blue'])):
    blend([((0, 0, 0), (0, 0, .25), .19, .195), ((0, 0, .25), (0, 0, .48), .195, .16)] + [x for q in (-1, 1) for x in (((0, 0, .48), (q * .25, 0, .52), .13, .11), ((q * .08, 0, 0), (q * .13, 0, -.02), .15, .14))], M['pyjama'], .02, 5, .014, 8); thin(.3)
    for q in (-1, 1):
        lathe([(0, .26), (.035, .26), (.04, .2), (.095, .1), (.1, .05), (.1, -.26), (.08, -.28), (0, -.28)], M['foil'], 16, loc=(q * .11, -.29, .3)); lathe([(0, 0), (.04, 0), (.04, -.05), (0, -.05)], M['cap'], 12, loc=(q * .11, -.29, .02))
        p = [V(x) for x in ((q * .13, -.2, .5), (q * .16, .02, .575), (q * .15, .19, .42), (q * .15, .2, .2), (q * .16, .1, .06), (q * .13, -.2, .1))]
        for a, b in zip(p, p[1:]): tube(a, b, .024, trim, seg=8)
    box((.44, .23, .07), (0, -.29, .34), M['tape'], bev=.04); box((.2, .02, .15), (0, .205, .3), trim, (.05, 0, .04)); bake(team + ' trunk', .3, .5, .7)
    W, T = .5, .014; z = .28                                    # the box: its middle is .28 over the neck
    for p, s in (((-W / 2, 0, 0), (T, .46, .48)), ((W / 2, 0, 0), (T, .46, .48)), ((0, -.23, 0), (W, T, .48)), ((0, 0, .24), (W, .46, T)), ((0, .23, .19), (W, T, .1)), ((0, .23, -.17), (W, T, .14)), ((-.21, .23, 0), (.08, T, .48)), ((.21, .23, 0), (.08, T, .48))): box(s, V(p) + V((0, .03, z)), M['card'])
    for p, s in (((0, 0, .249), (.09, .47, .006)), ((0, -.239, .1), (.09, .006, .29)), ((0, -.239, -.12), (.3, .006, .07))): box(s, V(p) + V((0, .03, z)), M['tape'] if s[0] < .2 else trim)
    for q in (-1, 1): box((.006, .2, .1), (q * .26, .03, z), trim, (.15 * q, 0, 0))
    ball((0, .09, z - .06), .15, M['skin'], sub=3); ball((0, .055, z - .02), .165, M['hair'], (1, .95, 1), 3); tube((0, .05, -.1), (0, .05, .1), .07, M['skin'], seg=10)
    for q in (-1, 1): ball((q * .055, .228, z - .04), .021, M['ink'], (1, .6, 1.2), 2)
    for k in range(6): a, b = (-.055 + .022 * k, -.055 + .022 * (k + 1)); f = lambda x: V((x, .236 - x * x * 2, z - .125 + 7 * x * x)); tube(f(a), f(b), .008, M['ink'], seg=5)
    tube((.17, .03, z + .24), (.2, .03, z + .54), .008, M['steel'], seg=6); ball((.2, .03, z + .55), .045, trim, sub=2); bake(team + ' head', .16, .4, .8)
    blend([((0, 0, 0), (0, UPPER, 0), .11, .088)], M['pyjama'], .02, 4, .012, 8); thin(.35); band((0, 0, 0), (0, UPPER, 0), .55, .112, .075, trim); bake(team + ' arm')
    blend([((0, -.02, .12), (0, 0, 0), .092, .09), ((0, -.03, -.02), (0, .17, -.035), .088, .075)], trim, .018, 6); thin(.35); bake(team + ' boot')
for q, side in ((-1, 'left'), (1, 'right')):
    blend([((0, 0, 0), (0, UPPER * .9, 0), .088, .07)], M['pyjama'], .02, 4, .012, 8); blend([((0, UPPER * .9, 0), (0, UPPER, 0), .062, .068), ((0, UPPER, 0), (0, UPPER + .1, 0), .068, .055), ((0, UPPER, 0), (-q * .06, UPPER + .04, .05), .04, .03)], M['mitten'], .015); thin(.35); band((0, 0, 0), (0, UPPER, 0), .5, .097, .075, M['foil']); bake('Fore ' + side)
blend([((0, 0, 0), (0, LOWER, 0), .137, .108)], M['pyjama'], .02, 4, .013, 8); thin(.35); band((0, 0, 0), (0, LOWER, 0), .62, .136, .08, M['foil']); bake('Thigh')
blend([((0, 0, 0), (0, LOWER, 0), .108, .085)], M['pyjama'], .02, 4, .013, 8); thin(.35); bake('Shin')

# What they carry
tube((0, -.1, 0), (0, .62, 0), .018, M['wood'], seg=8); o = lathe([(0, 0), (.07, .012), (.12, .08), (.112, .09), (.06, .025), (0, .018)], M['steel'], 18, loc=(0, .7, -.02)); bake('Scoop')
for team, trim in (('Red', M['red']), ('Blue', M['blue'])):
    lathe([(0, 0), (.16, 0), (.215, .34), (.205, .34), (.15, .02), (0, .02)], trim, 24, loc=(0, 0, -.50)); torus(.212, .012, M['white'], (0, 0, -.16), seg=24, n=6); p = [V((.21 * math.cos(a), 0, -.17 + .17 * math.sin(a))) for a in np.linspace(0, math.pi, 9)]
    for a, b in zip(p, p[1:]): tube(a, b, .01, M['steel'], seg=6)
    bake(team + ' bucket')
    tube((0, 0, -.25), (0, 0, 2.5), .035, M['stick'], seg=10); v = [(1.25 * i / 10, .09 * math.sin(i * .9) * i / 10, z + .05 * math.sin(i * .6)) for i in range(11) for z in (1.62, 2.44)]; mesh(v, [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(10)], trim, True); mesh([(x, y - .012, z) for x, y, z in v], [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(10)], trim, True)
    star = [((.24 if i % 2 == 0 else .1) * math.sin(i * math.pi / 5), (.24 if i % 2 == 0 else .1) * math.cos(i * math.pi / 5)) for i in range(10)]
    for y in (-.03, .07): flat(star, .01, M['white'], (.6, y, 2.03))
    ball((0, 0, 2.53), .06, M['gold'], sub=2); bake(team + ' flag')
    # A hula hoop on strings, wound with fairy lights
    torus(4.2, .15, trim, seg=72, n=10)
    for k in range(12): a = k * math.pi / 6; c, s = math.cos(a), math.sin(a); o = tube((4.2 * c + .3 * s, 4.2 * s - .3 * c, 0), (4.2 * c - .3 * s, 4.2 * s + .3 * c, 0), .185, M['tape'] if k % 3 else M['foil'], seg=10)
    for k in range(48): a = k * math.pi / 24; b = k * 1.1; r = 4.2 + .22 * math.cos(b); ball((r * math.cos(a), r * math.sin(a), .22 * math.sin(b)), .095, M['l1'], sub=1)
    for k in range(4): a = k * math.pi / 2 + .4; tube((4.2 * math.cos(a), 4.2 * math.sin(a), 0), (.3 * math.cos(a), .3 * math.sin(a), 13), .02, M['white'], seg=4)
    tube((0, 0, 13), (0, 0, 60), .03, M['white'], seg=4)
    for k in range(8): a = k * math.pi / 4; z = -1.1 - .5 * (k % 2); tube((4.2 * math.cos(a), 4.2 * math.sin(a), 0), (4.2 * math.cos(a), 4.2 * math.sin(a), z), .012, M['white'], seg=4); flat([(1.6 * x, 1.6 * y) for x, y in star], .03, M['foil'], (4.2 * math.cos(a), 4.2 * math.sin(a), z - .35), (0, 0, a))
    bake(team + ' hoop')

# ------------------------------------------------------------------ what there is to dig up, as they stand on the ground
def crumple(at, r, mat, seed, size=1): rock(at, r, mat, seed, .9, 4); bpy.data.objects[-1]
def lump(at, r, mat, seed, flatten=.9, deep=.25, sub=4):
    o = rock((0, 0, 0), 1, mat, seed, flatten, sub); o.scale = (r, r, r * flatten); o.location = at; t = bpy.data.textures.new('v', 'VORONOI'); t.noise_scale = .55; d = o.modifiers.new('d', 'DISPLACE'); d.texture = t; d.strength = deep; o.data.shade_flat() if deep > .3 else None; return o
lathe([(0, .30), (.1, .27), (.26, .12), (.42, .02), (.46, -.05)], M['foil'], 20, loc=(0, 0, 0)); q = random.Random(4)
for k in range(12): a, r = q.uniform(0, 6.28), q.uniform(.1, .5); ball((r * math.cos(a), r * math.sin(a), max(.03, .28 - r * .6)), q.uniform(.025, .05), M[q.choice(('l1', 'foil', 'l2'))], sub=1)
flat([(.6 * x, .6 * y) for x, y in star], .02, M['gold'], (.05, -.02, .42), (.2, .3, .4)); bake('Dust')
lump((0, 0, .18), .30, M['gold'], 3); lump((.31, .1, .08), .13, M['gold'], 7); bake('Rock')
lump((0, 0, .2), .34, M['orange'], 5, .85, .4); lump((-.33, .08, .09), .14, M['orange'], 8, .9, .4); lump((.24, -.25, .07), .11, M['orange'], 9, .9, .4); bake('Soil', 9, .5, .6)
for x, y, h, r, a, b in ((0, 0, .78, .15, .05, .1), (.2, .08, .5, .11, .4, .2), (-.19, .05, .56, .12, -.35, .1), (.04, -.2, .4, .1, .1, .5), (-.05, .2, .44, .1, -.1, -.45)):
    p = [(r * math.cos(k * math.pi / 3), r * math.sin(k * math.pi / 3), -.1) for k in range(6)] + [(r * .9 * math.cos(k * math.pi / 3), r * .9 * math.sin(k * math.pi / 3), h * .75) for k in range(6)] + [(0, 0, h)]
    hull(p, M['pinkfoil'], loc=(x, y, 0)).rotation_euler = (b, a, 0)
bake('Crystal')
p = [(-.42, -.3), (.42, 0), (-.42, .3)]; o = mesh([(x, y, z) for z in (.02, .42) for x, y in p], [(2, 1, 0), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], M['cheese']); bevel(o, .03)
for x, y, z, r in ((-.1, -.185, .24, .08), (.12, -.1, .14, .05), (-.29, -.25, .13, .045), (-.42, .08, .26, .09), (-.42, -.14, .14, .06), (-.2, .02, .42, .09), (.08, .02, .42, .05), (0, .15, .2, .08), (-.25, .235, .3, .05)): ball((x, y, z), r, M['hole'], (1, 1, 1), 2)
bake('Cheese', .3)
# A fuel can, made from a carton
box((.56, .30, .60), (0, 0, .31), M['green'], bev=.035); box((.57, .31, .20), (0, 0, .29), M['white']); box((.12, .312, .612), (-.19, 0, .31), M['tape'])
for a in (0, math.pi): words('FUEL', .2, M['ink'], (.158 * math.sin(a) + (.05 if a == 0 else -.05), -.158 * math.cos(a), .29), (math.pi / 2, 0, a))
for a, b in (((-.16, 0, .58), (-.16, 0, .72)), ((-.16, 0, .72), (.08, 0, .72)), ((.08, 0, .72), (.08, 0, .58))): tube(a, b, .028, M['green'], seg=8)
lathe([(0, 0), (.075, 0), (.075, .1), (.06, .12), (0, .12)], M['cap'], 16, loc=(.2, 0, .6)); bake('Fuel', .3, .5, .6)
torus(.66, .03, M['chalk'], (0, 0, .02), seg=36, n=5); bake('Ring')

# Cotton wool, scraps, and what lies about
def cotton(seed, sub=4):
    q = random.Random(seed)
    for k in range(3):
        s = .62 if k == 0 else q.uniform(.35, .5); a = q.uniform(0, 6.28); d = 0 if k == 0 else .55; o = ball((d * math.cos(a), d * math.sin(a), .1 * k), s, M['wool'], (1, 1, .9), sub if k == 0 else sub - 1)
        for sc, st in ((.7, .5), (.16, .14)): t = bpy.data.textures.new('c', 'CLOUDS'); t.noise_scale = s * sc; t.noise_depth = 2; d_ = o.modifiers.new('d', 'DISPLACE'); d_.texture = t; d_.strength = s * st; d_.texture_coords = 'GLOBAL'
for i in (1, 2): cotton(i); bake(f'Wool {i}', 9, .5, .5)
for n, m in (('Bit card', 'card'), ('Bit foil', 'foil'), ('Bit tissue', 'orange'), ('Bit yellow', 'cap')): box((.24, .15, .012), mat=M[m]); bake(n)
for i in range(3): lump((0, 0, .5), 1, M['rock'], 20 + i, .75, .3, 3); bake(f'Stone {i + 1}', 9, 1, .5, 0)
for i in range(5):
    for j in range(3): lathe([(.02, .02), (.2, .03), (.3, .2), (.4, .5), (.43, .5), (.36, .2), (.42, -.3)], M['egg'], 14, loc=((i - 2) * .82, (j - 1) * .82, .1))
bake('Eggs', 9, .7, .7)

# ------------------------------------------------------------------ the room: 60 metres to the blankets on every side
R = 63; H = 104; n = 720; v = []
for i in range(n):
    a = 2 * math.pi * i / n; r = R + .9 * math.sin(a * 90) + .5 * math.sin(a * 37 + 1) + .5 * math.sin(a * 143)
    for z in (-5, 30, 65, H): v.append((r * math.cos(a), r * math.sin(a), z))
mesh(v, [(i * 4 + k, i * 4 + k + 1, ((i + 1) % n) * 4 + k + 1, ((i + 1) % n) * 4 + k) for i in range(n) for k in range(3)], M['blanket'], True)
q = random.Random(9)
def string(p, r, mat):
    v = []
    for i, x in enumerate(p): v += [V(x) + V((0, 0, r)), V(x) - V((0, 0, r))]
    mesh(v, [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(len(p) - 1)], mat); mesh(v, [(2 * i, 2 * i + 2, 2 * i + 3, 2 * i + 1) for i in range(len(p) - 1)], mat)
for row in range(12):                                       # fairy lights in long loops
    z0 = 11 + row * 6.6; p = []; hooks = 13 + row % 3; many = 140
    for k in range(many + 1): a = 2 * math.pi * k / many + row * .3; s = (k * hooks / many + row * .37) % 1; p.append(((R - 2) * math.cos(a), (R - 2) * math.sin(a), z0 + 4.2 * (4 * (s - .5) ** 2) + .35 * math.sin(k * 1.7 + row)))
    string(p, .04, M['flex'])
    for x in p[:-1]: ball((x[0] * .998, x[1] * .998, x[2] - .25), .21, M[q.choice(('l1', 'l1', 'l1', 'l2'))], (1, 1, 1.5), 1)
for k in range(70):                                         # stars cut from foil
    a, r, z, s = q.uniform(0, 6.28), q.uniform(46, 58), q.uniform(9, 78), q.uniform(.8, 1.9); p = [((s if i % 2 == 0 else s * .45) * math.sin(i * math.pi / 5), (s if i % 2 == 0 else s * .45) * math.cos(i * math.pi / 5)) for i in range(10)]
    x, y = r * math.cos(a), r * math.sin(a); flat(p, .06, M['foil'], (x, y, z), (0, 0, a + math.pi / 2 + q.uniform(-.7, .7))); tube((x, y, z + s * .9), (x, y, H), .025, M['white'], seg=3)
for k in range(26):                                         # hills are cartons
    a = 2 * math.pi * (k + q.uniform(-.3, .3)) / 26; r = q.uniform(47, 56); w, d, h = q.uniform(7, 14), q.uniform(4, 7), q.uniform(4, 13) * (.6 if k % 3 else 1.2); g = Matrix.Translation((r * math.cos(a), r * math.sin(a), h / 2 - 1)) @ Matrix.Rotation(a + math.pi / 2 + q.uniform(-.3, .3), 4, 'Z') @ Matrix.Rotation(q.uniform(-.03, .03), 4, 'Y')
    box((w, d, h), mat=M['card' if k % 2 else 'card2']).matrix_world = g; box((w * .14, d + .06, h + .06), mat=M['tape']).matrix_world = g
    if k % 4 == 0:
        o = words(('BOOKS', 'KITCHEN', 'TOYS', 'FRAGILE', 'ATTIC', 'SHOES', 'LAMPS')[k // 4], 2, M['ink'], (0, 0, 0)); o.matrix_world = g @ Matrix.Translation((w * .28 * (-1) ** (k // 4), d / 2 + .02, h * .12)) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Rotation(math.pi / 2, 4, 'X')
for a, r, s, l, m in ((.62, 44.5, 3.4, 'A', 'red'), (.70, 43.5, 3.0, 'B', 'green'), (3.9, 45, 3.6, 'M', 'blue'), (3.83, 43.7, 2.8, 'O', 'pink'), (5.5, 45, 3.4, 'Z', 'green')):     # building blocks
    g = Matrix.Translation((r * math.cos(a), r * math.sin(a), s / 2 + .55)) @ Matrix.Rotation(a + math.pi / 2 + q.uniform(-.4, .4), 4, 'Z'); box((s, s, s), mat=M['wood'], bev=.18).matrix_world = g
    for t in range(4): f = g @ Matrix.Rotation(t * math.pi / 2, 4, 'Z'); box((s * .74, .06, s * .74), mat=M['white']).matrix_world = f @ Matrix.Translation((0, s / 2, 0)); words(l, s * .9, M[m], (0, 0, 0)).matrix_world = f @ Matrix.Translation((0, s / 2 + .05, 0)) @ Matrix.Rotation(math.pi, 4, 'Z') @ Matrix.Rotation(math.pi / 2, 4, 'X')
for a, r, m, turn in ((2.2, 42.5, 'red', .4), (2.35, 43.5, 'cap', 1.1), (5.0, 43, 'blue', -.5), (.1, 43, 'cap2', .9)):    # crayons
    g = Matrix.Translation((r * math.cos(a), r * math.sin(a), 1.5)) @ Matrix.Rotation(a + turn, 4, 'Z') @ Matrix.Rotation(math.pi / 2, 4, 'Y'); lathe([(0, -4), (.8, -4), (.8, 3.4), (.3, 4.7), (0, 4.8)], M[m], 24).matrix_world = g; lathe([(.82, -3.2), (.84, -3.2), (.84, 2.6), (.82, 2.6)], M['white'], 24).matrix_world = g
def earth(P, c):
    mid = V((14, 47, 33)); d = P.mean(1) - np.array(mid); d /= np.linalg.norm(d, axis=1, keepdims=True); f = fbm(d[:, :2] * 1.7 + d[:, 2:] * 1.3, 4, 4); c = c.copy(); c[f > .05] = RGBA['land']; c[np.abs(d[:, 2]) > .93] = RGBA['white']; return c
o = ball((14, 47, 33), 6.4, M['sea'], sub=6); o['paint'] = 'earth'; tube((14, 47, 39.3), (14, 47, H), .05, M['white'], seg=4); lathe([(0, 0), (.7, 0), (.6, .5), (0, .5)], M['white'], 16, loc=(14, 47, 39.3))
# The lamp that lights it all: behind you, over your left shoulder
key = V((-26, -8, 22)).normalized(); head = key * 58; foot = V((head.x * 1.02, head.y * 1.02 - 9, 1)); knee = foot.lerp(head, .55) + V((4, -9, 4))
lathe([(0, 0), (4, 0), (4, .8), (.6, 1.4), (0, 1.4)], M['green'], 32, loc=foot); tube(foot, knee, .4, M['steel'], seg=10); tube(knee, head, .4, M['steel'], seg=10); ball(knee, .8, M['green'], sub=2); m = Matrix.Translation(head) @ aim((0, 0, 0), -key)[0]
lathe([(0, -3.2), (1.3, -3.2), (1.6, -1.4), (4.6, 2.6), (4.5, 2.6), (1.4, -1.2), (0, -1.2)], M['green'], 40).matrix_world = m; ball((0, 0, 0), 1.5, M['bulb'], sub=3).matrix_world = m
bake('Room', 16)

with open(os.path.join(OUT, 'Lunar.bytes'), 'wb') as f:
    f.write(struct.pack('<i', len(MESHES)))
    for name, p, c, lo, hi, a, b, d, I in MESHES: f.write(struct.pack('<B', len(name)) + name.encode() + struct.pack('<ii6f', p, c, *lo, *hi) + a + b + d + (I.astype(np.uint16) if p < 65536 else I).tobytes())
print(round(os.path.getsize(f.name) / 1e6, 1), 'MB')
