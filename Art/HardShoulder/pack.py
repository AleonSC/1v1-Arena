#!/usr/bin/env python3
"""Packs the models of Hard Shoulder into Assets/Resources/HardShoulder/Models.bytes. Run from anywhere: python3 Art/HardShoulder/pack.py
Needs bpy, numpy, scikit-image, scipy and pillow. What was made once is kept in $WORK (/tmp/hardshoulder).

They are the mockup's (Art/HardShoulder/source: cast.py, truck.py, road.py), with fewer corners, in Unity's axes (x right, y up, z ahead).
In the file, little-endian: how many joints (int) and three floats for each, first the hero's, then the villain's (Joints below); then how
many pieces (int), and for each its name (a byte, then letters), corners and indices (int), metres per step (float), places (int16 x 3),
normals (int8 x 3), and bytes x 4 three times: colour and how open it lies; rough, metal, varnish, dirt; how it glows, 1 what is painted
in the car's own colour, how far up the back (1: the chest), 1 what goes out with the battery. Then the indices (int32).
"""
import math, os, pathlib, struct, sys
import numpy as np
here = pathlib.Path(__file__).resolve().parent; root = here.parent.parent; mock = root / 'Art' / 'Shoulder' / 'source'
sys.path[:0] = [str(mock), str(here)]; os.environ.setdefault('WORK', '/tmp/hardshoulder'); os.makedirs(os.environ['WORK'], exist_ok=True)
import bpy, bmesh
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
import kit

# ---- materials that the mockup doesn't have
kit.COLOURS.update({'pupil': ('#070605', .12, 0, .8, 0), 'glove_tan': ('#5a3a22', .62, 0, .05, .35), 'stitch': ('#3a2415', .7, 0, 0, .2), 'boot_dark': ('#7a4a24', .55, 0, .12, .35), 'jeans_light': ('#6d86a8', .9, 0, 0, .3), 'lapel': ('#1b1c22', .60, 0, 0, 0), 'strap': ('#3a2418', .72, 0, 0, .25), 'gold': ('#c99a3a', .22, 1, 0, .05),
    'hair_dark': ('#23160e', .68, 0, 0, 0), 'hair_white': ('#cfcbc0', .46, 0, .06, 0), 'skin': ('#b87a55', .52, 0, 0, .12), 'lips': ('#a87468', .5, 0, 0, 0), 'iris_blue': ('#2a66a8', .1, 0, 1, 0)})

kit.COLOURS.update({'thread': ('#a58f6c', .8, 0, 0, .1), 'cream': ('#e6dcc2', .5, 0, .2, .25), 'stripe_red': ('#a81c18', .42, 0, .2, .35), 'grit': ('#6f7173', .95, 0, 0, .5), 'vinyl': ('#6b4029', .50, 0, .12, .25), 'vinyl_dark': ('#2e1d17', .52, 0, .12, .25), 'mat': ('#1b1a19', .95, 0, 0, .5), 'tape': ('#8d9094', .34, .5, 0, .25),
    'note': ('#f2d64a', .85, 0, 0, .05), 'ink': ('#15130f', .7, 0, 0, 0), 'mule': ('#7d6a58', .55, 0, .3, 0), 'muzzle': ('#d8cbb6', .55, 0, .3, 0), 'dice': ('#d8262a', .9, 0, 0, 0), 'sky': ('#6fa9c9', .4, 0, .3, 0)})
kit.GLOW.update({'glow_dial': ('#ffd09a', 1.5), 'glow_mark': ('#ff3a20', 2.0), 'glow_tell_green': ('#3cff6a', 3.0), 'glow_tell_red': ('#ff2a18', 4.0), 'glow_tell_amber': ('#ffa326', 3.0), 'glow_tape': ('#0c4f5c', .9), 'glow_lamp': ('#ffe2b0', 1.2), 'glow_head': ('#fff1d6', 22), 'glow_fog': ('#ffd27a', 9)})

# ---- the same shapes with fewer corners
def bevel(o, w, seg=1):
    if w >= .008:
        b = o.modifiers.new('b', 'BEVEL'); b.width = w; b.segments = 1; b.limit_method = 'ANGLE'; b.angle_limit = .6; o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons)); n = o.modifiers.new('n', 'WEIGHTED_NORMAL'); n.keep_sharp = False
    return o
kit.bevel = bevel
_lathe, _pipe = kit.lathe, kit.pipe
def lathe(p0, p1, prof, m, seg=40, name='lathe', smooth=True, cap=True): return _lathe(p0, p1, prof, m, max(6, min(20, seg // 2 + 2)), name, smooth, cap)
def pipe(pts, r, m, res=8, name='pipe', smooth=True, closed=False):
    if name == 'ring' and len(pts) > 28: pts = pts[::2]
    o = _pipe(pts, r, m, min(res, 3), name, smooth, closed); o.data.bevel_resolution = 1 if r < .03 else 2; return o
kit.lathe, kit.pipe = lathe, pipe
_words = kit.words
def words(*a, **k): o = _words(*a, **k); o.data.resolution_u = 3; return o # letters don't need more corners than that
kit.words = words
import cast, truck, road, people, rig, traffic, roadside
from kit import *
from truck import EYE, WHEEL, TILT

pieces = {}

def look(name):
    """What a material is, in numbers: colour, rough, metal, varnish, dirt, glow, paint."""
    if name in GLOW: c, e = GLOW[name]; return (*[int(c[i:i + 2], 16) for i in (1, 3, 5)], .5, 0, 0, 0, min(1, math.sqrt(e / 130)), 0)
    if name == 'paint': return (255, 255, 255, .3, 0, .9, .15, 0, 1)
    if name == 'darkglass': return (14, 16, 20, .05, 0, 1, 0, 0, 0)
    c, r, me, co, d = COLOURS[name]; return (*[int(c[i:i + 2], 16) for i in (1, 3, 5)], r, me, co, d, math.sqrt(.6 / 130) if name.startswith('ad_') else 0, 0) # billboards have lamps

def corners(objs, into=None):
    """All of it as triangles with a corner of its own wherever something changes: place, normal, look, where in the picture."""
    out = []; dg = bpy.context.evaluated_depsgraph_get()
    for o in objs:
        if o.type not in ('MESH', 'CURVE', 'FONT'): continue
        e = o.evaluated_get(dg); me = e.to_mesh(); M = o.matrix_world if into is None else into @ o.matrix_world; me.calc_loop_triangles()
        n = len(me.loop_triangles)
        if not n: e.to_mesh_clear(); continue
        li = np.empty(n * 3, 'i'); me.loop_triangles.foreach_get('loops', li); vi = np.empty(len(me.loops), 'i'); me.loops.foreach_get('vertex_index', vi); co_ = np.empty(len(me.vertices) * 3, 'f'); me.vertices.foreach_get('co', co_); no = np.empty(len(me.loops) * 3, 'f'); me.corner_normals.foreach_get('vector', no)
        R = np.array(M.to_3x3()); T = np.array(M.translation); p = co_.reshape(-1, 3)[vi[li]] @ R.T + T; N = no.reshape(-1, 3)[li] @ np.linalg.inv(R); N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-9)
        if np.linalg.det(R) < 0: p = p.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3); N = N.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3)
        L_ = np.tile(np.array(look(o['mat']), 'f'), (n * 3, 1))
        if o.get('mat') == 'paint' and me.color_attributes:
            a = me.color_attributes[0]; c = np.empty(len(a.data) * 4, 'f'); a.data.foreach_get('color_srgb', c); c = c.reshape(-1, 4)[li if a.domain == 'CORNER' else vi[li], :3]; hi, lo = c.max(1), c.min(1); k = np.clip((hi - .78) / .12, 0, 1) * ((hi - lo) / np.maximum(hi, .01) < .25); L_[:, :3] = c * 255 * (1 - k[:, None]) + 255 * k[:, None]; L_[:, 8] = k; dark = (hi < .35) & (c[:, 2] >= c[:, 0]); L_[dark, 3] = .06
        out.append((p, N, L_)); e.to_mesh_clear()
    return [np.concatenate(x) for x in zip(*out)]

def weld(p, N, L_, X):
    key = np.concatenate([np.round(p * 2e4), np.round(N * 60), np.round(L_ * 200), np.round(X * 250)], 1).astype('i8'); key = key @ np.random.default_rng(1).integers(1, 1 << 40, key.shape[1]); _, first, back = np.unique(key, return_index=True, return_inverse=True); return first, back.reshape(-1)

def shade(p, N, tree, reach, rays=40):
    """How open each corner lies."""
    g = np.random.default_rng(3); k = np.arange(rays); r = np.sqrt((k + .5) / rays); t = k * 2.39996; h = np.stack([r * np.cos(t), r * np.sin(t), np.sqrt(1 - r * r)], 1); out = np.ones(len(p))
    for i in range(len(p)):
        n = Vector(N[i]); q = n.to_track_quat('Z', 'Y').to_matrix(); at = Vector(p[i]) + n * .004; s = 0.
        for d in h:
            hit = tree.ray_cast(at, q @ Vector(d), reach)[3]
            if hit is not None: s += (1 - hit / reach) ** .7
        out[i] = 1 - s / rays
    return out

def keep(name, objs, into=None, extra=None, near=None, reach=.8, uv=None):
    p, N, L_ = corners(objs, into); X = np.zeros((len(p), 2)) if extra is None else extra(p, L_)
    first, back = weld(p, N, L_, X); f = back.reshape(-1, 3); f = f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])]; pieces[name] = dict(p=p[first], n=N[first], l=L_[first], x=X[first], f=f, near=near, reach=reach, uv=uv(p[first]) if uv else None)
    print(name, len(first), 'corners', len(f), 'triangles', flush=True)

def off(p, L_): return np.stack([np.zeros(len(p)), (L_[:, 7] > 0) * 1.], 1) # what goes out with the battery
def box_of(o): bpy.context.view_layer.update(); c = np.array([o.matrix_world @ Vector(v) for v in o.bound_box]); return c.min(0), c.max(0)
fresh = start
def made(f, *a, **k):
    with new() as n: f(*a, **k)
    bpy.context.view_layer.update(); return n.objs
def family(objs): return [c for o in objs for c in ([o] if o.type != 'EMPTY' else o.children_recursive)]

# ---------------------------------------------------------------- the truck
fresh(); wheels = []; truck.wheel_ = lambda c, r=.52, w=.28, out=1: wheels.append((*c, w, out)); truck.screen = lambda power: None; glass = []
_mirror = truck.mirror
def mirror(c, w, h, *a, **k): M = _mirror(c, w, h, *a, **k); glass.append((M, w, h)); return M
truck.mirror = mirror
all_ = made(truck.cab, True) + made(rig.cab_outside) + made(rig.dash_more) + made(rig.inside) + made(rig.overhead) + made(rig.wheel_more)
cut = cube(-.42, .42, -.14, .70, 2.9, 3.5, 'black', 0); cut.hide_render = True; cab, doors, wheel = [], ([], []), []
for o in all_:
    lo, hi = box_of(o); k = o['kind']
    if k == 'glass' or o['mat'] == 'mirror': continue
    if k == 'wheel': wheel.append(o); continue
    if rig.replaced(o, lo, hi): continue
    if o['mat'] == 'glow_red' and hi[1] < 1.05: continue # needles: the game turns them
    if k == 'truck' and lo[1] > -.12 and hi[1] < 1.45 and lo[2] > 1.2 and hi[2] < 3.06 and (lo[0] > .9 or hi[0] < -.9): doors[int(lo[0] > 0)].append(o); continue
    if lo[2] > 2.9 and hi[2] > 3.0 and hi[0] > .8 and lo[0] < -.8 and hi[1] - lo[1] > 1: b = o.modifiers.new('hole', 'BOOLEAN'); b.object = cut; b.operation = 'DIFFERENCE'; b.solver = 'EXACT'
    cab.append(o)
cab += made(rig.nose)
bpy.context.view_layer.update()
trail = made(truck.trailer) + made(truck.back, True) + made(rig.trailer_more) + made(rig.back_more); kind('truck')
hatch = made(lambda: (cube(-.45, .45, -.45, .45, 0, .045, 'truck', .015), cube(-.4, .4, -.4, .4, -.02, 0, 'dash', 0), pipe([(-.12, .3, .04), (-.12, .3, .09), (.12, .3, .09), (.12, .3, .04)], .012, 'chrome', smooth=False)))
rim = made(lambda: [cube(*q, 3.255, 3.3, 'black', .01) for q in ((-.49, -.42, -.21, .77), (.42, .49, -.21, .77), (-.49, .49, -.21, -.14), (-.49, .49, .70, .77))]); cab += rim
back_ = made(rig.seat_back, -.55)
solid = lambda objs: corners(objs)[0]
def tree(*sets, ground=True):
    p = np.concatenate([solid(s) for s in sets]); f = np.arange(len(p)).reshape(-1, 3).tolist(); p = p.tolist()
    if ground: n = len(p); p += [(-40, -40, 0), (40, -40, 0), (40, 40, 0), (-40, 40, 0)]; f += [(n, n + 1, n + 2), (n, n + 2, n + 3)]
    return BVHTree.FromPolygons(p, f)
T = tree(cab, *doors, trail, wheel)
keep('cab', cab, extra=off, near=T, reach=1.1); keep('doorL', doors[0], near=T, reach=.9); keep('doorR', doors[1], near=T, reach=.9); keep('trailer', trail, extra=off, near=T, reach=1.1); keep('seat', back_, near=T)
keep('wheel', wheel, Matrix.Translation(-WHEEL)); keep('hatch', hatch)
keep('tyre', made(rig.tyre)); keep('charm', made(rig.charm)); keep('nodder', made(rig.nodder))
keep('needle', made(lambda: pipe([(-.009, 0, 0), (.056, 0, 0)], .0026, 'glow_red', smooth=False)))
flat = lambda name, v, m='black', uv=None: keep(name, made(lambda: raw(name, v, [tuple(range(len(v)))], m)), uv=uv)
flat('paneL', [(-1.09, -.04, 2.14), (-1.075, -.04, 3.0), (-1.075, 1.38, 3.0), (-1.08, 1.5, 2.7), (-1.09, 1.7, 2.14)]); flat('paneR', [(1.09, -.04, 2.14), (1.09, 1.7, 2.14), (1.08, 1.5, 2.7), (1.075, 1.38, 3.0), (1.075, -.04, 3.0)]); flat('shield', [(-1.06, 1.83, 2.14), (-1.04, 1.43, 3.05), (1.04, 1.43, 3.05), (1.06, 1.83, 2.14)])
S = Matrix.Translation((.07, 1.14, 2.235)) @ Euler([math.radians(a) for a in (-14, 0, -8)]).to_matrix().to_4x4() @ Matrix.Translation((0, -.0435, 0)); square = lambda p: np.array([(0, 0), (1, 0), (1, 1), (0, 1)])[[int(np.argmin(np.linalg.norm(q_ - x, axis=1))) for x in p]]
q_ = np.array([S @ Vector(v) for v in ((-.17, 0, -.095), (.17, 0, -.095), (.17, 0, .095), (-.17, 0, .095))]); flat('screen', q_, uv=square)
for name, (M, w, h) in zip(('mirrorL', 'mirrorR'), glass):
    q_ = np.array([M @ Vector((x * w / 2, y * h / 2, .012)) for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]); flat(name, q_, uv=square); print(name, 'middle', [round(v, 3) for v in M.translation], 'normal', [round(v, 3) for v in M.to_3x3().col[2]], w, h)
r = random.Random(4)
def shards(edge, k):
    out = []
    for a, b in zip(edge, edge[1:] + edge[:1]):
        a, b = Vector(a), Vector(b); mid = sum((Vector(v) for v in edge), Vector()) / len(edge); n = max(2, int((b - a).length / .07))
        for i in range(n):
            t = i / n; w = r.uniform(.6, 1.1) / n; p, q = a.lerp(b, t), a.lerp(b, min(1, t + w)); tip = p.lerp(q, r.uniform(.2, .8)); out.append(raw('s', [p, q, tip + (mid - tip).normalized() * r.uniform(.03, .17)], [(0, 1, 2)], 'black'))
    return out
keep('shardL', made(shards, [(-1.09, -.04, 2.14), (-1.075, -.04, 3.0), (-1.075, 1.38, 3.0), (-1.09, 1.34, 2.14)], 0)); keep('shardR', made(shards, [(1.09, -.04, 2.14), (1.09, 1.34, 2.14), (1.075, 1.38, 3.0), (1.075, -.04, 3.0)], 0)); keep('shardW', made(shards, [(-1.06, 1.83, 2.14), (-1.04, 1.43, 3.05), (1.04, 1.43, 3.05), (1.06, 1.83, 2.14)], 0))
print('wheels', wheels)

# ---------------------------------------------------------------- the road
fresh()
def own(name, f, reach=.6, ground=True, **k): o = family(made(f)); keep(name, o, near=tree(o, ground=ground), reach=reach, **k)
for name in traffic.CARS: fresh(); own(name, traffic.CARS[name], .9)
for name in roadside.SCENERY: fresh(); own(name, roadside.SCENERY[name], 1.6, False)
fresh(); own('cones', lambda: [road.cone(x, y) for x, y in ((-.75, 0), (0, .1), (.75, -.05))]); own('board', lambda: road.arrowboard(0, 0, True)); own('boardL', lambda: road.arrowboard(0, 0, False)); own('fence', lambda: (road.barricade(-.35, 0, 3), road.barricade(.4, .35, -5)))
prof = [(-.32, 0), (.32, 0), (.30, .12), (.12, .38), (.09, .95), (-.09, .95), (-.12, .38), (-.30, .12)]
def barrier(): kind('barrier'); [(prism(prof, 'y', y + .012, y + 5.988, 'concrete', 0), cube(-.05, .05, y - .02, y + .02, .94, 1.07, 'orange', 0)) for y in (0, 6)]
own('barrier', barrier)
def lamp_(): pipe([(0, 0, .9), (0, 0, 8.2), (.5, 0, 9.2), (2.6, 0, 9.5)], .08, 'gunmetal'); cube(2.2, 3.2, -.16, .16, 9.42, 9.55, 'gunmetal', .03); cube(2.3, 3.1, -.12, .12, 9.39, 9.425, 'glow_amber', 0)
own('lamp', lamp_, ground=False)
def frame(z0, z1): [rod((x, 0, 0), (x, 0, z1), .16, 'trailer_rail') for x in (-9.2, 9.2)]; [cube(-9.2, 9.2, -.08, .08, z - .07, z + .07, 'trailer_rail', .02) for z in (z0, z1)]; [rod((-9.2 + q * 1.15, 0, z0), (-9.2 + (q + .5) * 1.15, 0, z1), .035, 'trailer_rail', seg=8) for q in range(16)]
def gantry(a, b, c, d):
    frame(6.6, 7.6)
    for x, w, l1, l2 in ((-3.6, 5.0, a, b), (3.7, 5.6, c, d)): cube(x - w / 2, x + w / 2, -.22, -.14, 5.6, 8.3, 'signgreen', .03); [cube(x - w / 2 + .1, x + w / 2 - .1, -.235, -.22, z, z + .04, 'signwhite', 0) for z in (5.7, 8.16)]; words(l1, .92, (x, -.24, 7.42), (90, 0, 0), 'signwhite', 'Overpass.ttf', .002, weight=.02); words(l2, .72, (x, -.24, 6.4), (90, 0, 0), 'signwhite', 'Overpass.ttf', .002, weight=.016)
own('gantryA', lambda: gantry('CITY LIMIT', '3 MILES', 'HARBOR TUNNEL', 'KEEP LEFT'), ground=False); own('gantryB', lambda: gantry('DOWNTOWN', 'TURN BACK', 'QUARRY ROAD', 'EXIT 9'), ground=False)
def low():
    frame(5.5, 6.3); cube(-9.0, 9.0, -.16, .10, 4.52, 4.98, 'yellow', .02); [rod((x, 0, 4.95), (x, 0, 5.5), .05, 'trailer_rail', seg=8) for x in np.arange(-8.4, 8.5, 1.4)]
    for i in range(45): x = -8.95 + i * .4; raw('stripe', [(x, -.165, 4.53), (x + .2, -.165, 4.53), (x + .38, -.165, 4.97), (x + .18, -.165, 4.97)], [(0, 1, 2, 3)], 'black') if x < 8.5 else None
    for x in (-5.5, 0, 5.5): cube(x - 1.9, x + 1.9, -.2, -.1, 5.02, 6.35, 'yellow', .03); words('LOW BRIDGE', .56, (x, -.21, 5.98), (90, 0, 0), 'black', 'Anton.ttf', .002); words('限高 4.2m', .5, (x, -.21, 5.35), (90, 0, 0), 'black', 'NotoSansTC-Black.ttf', .002)
    [lathe((x, -.12, 4.42), (x, -.12, 4.52), [(0, .06), (1, .09)], 'glow_amber', 16) for x in (-7.4, -3.7, 0, 3.7, 7.4)]
own('low', low, ground=False)

# ---------------------------------------------------------------- what they carry
fresh(); own('pistol', truck.pistol, .1, False); own('silenced', lambda: truck.pistol('s', True), .1, False); own('shotgun', truck.shotgun, .12, False); own('knife', truck.knife, .06, False)
o = family(made(truck.bat)); keep('bat', o, Matrix.Rotation(math.radians(-90), 4, 'X'), near=None) # its long way ahead
def board(): cube(-.006, .002, .05, .33, -.19, .19, 'steel', .004); cube(.002, .005, .07, .31, -.175, .14, 'paper', 0); [cube(.005, .0056, .09, .29 - (i % 3) * .03, .11 - i * .026, .116 - i * .026, 'black', 0) for i in range(9)]; cube(.001, .02, .135, .245, .145, .185, 'chrome', .008)
own('clipboard', board, .1, False)
own('canister', lambda: (lathe((0, 0, -.07), (0, 0, .07), [(0, .03), (.05, .036), (.9, .036), (1, .022)], 'green', 40), lathe((0, 0, -.02), (0, 0, .015), [(0, .0365), (1, .0365)], 'yellow', 40), lathe((0, 0, .07), (0, 0, .1), [(0, .012), (1, .015)], 'steel', 20), cube(-.006, .006, -.02, .03, .085, .105, 'steel', 0)), .1, False)
own('charge', lambda: (cube(-.13, .13, -.08, .08, 0, .06, 'cardboard', .01), cube(-.05, .05, -.045, .045, .06, .075, 'black', .008), cube(-.03, .03, -.02, .02, .075, .078, 'glow_red', 0), pipe([(-.05, 0, .07), (-.09, .05, .08), (-.12, .02, .03)], .004, 'red'), cube(-.135, .135, -.015, .015, -.001, .062, 'gunmetal', 0)), .1, False)
own('bandage', lambda: (lathe((0, -.035, 0), (0, .035, 0), [(0, .034), (1, .034)], 'gauze', 40), cube(-.001, .003, -.033, .033, -.12, 0, 'gauze', 0, at=(.033, 0, -.06))), .1, False)

# ---------------------------------------------------------------- the two of them
fresh(); joints = []; Names = 'spine chest neck head armL armR handL handR footL footR'.split(); AX = cast.AX
want = {'body': 12000, 'head': 13000, 'handL': 5200, 'handR': 5200, 'footL': 2600, 'footR': 2600}
for who in ('hero', 'villain'):
    J, parts = people.load(who); B = {k: AX @ v for k, v in J.items()}; joints += [B[n] - B['hips'] for n in Names]; sets = {k: [] for k in want}
    for mat_, v, t, w in parts:
        q = v @ AX.T; t = t[:, ::-1]; b = cast.BONES[int(np.argmax(w.sum(0)))]; part = b if b in want else 'body'
        up = w @ np.array([{'hips': 0, 'spine': .5}.get(n, 1.) for n in cast.BONES]); sets[part].append((mat_, q, t, up if part == 'body' else np.zeros(len(q))))
    for part, all_ in sets.items():
        tris = sum(len(t) for _, _, t, _ in all_); objs = []
        if part.startswith('hand'): s = -1 if part[-1] == 'L' else 1; c = B[part] + np.array([s * .086, 0, -.024]) * (1.12 if who == 'hero' else 1.04); R = np.array([np.cross((s, 0, 0), (0, 1, 0)), (s, 0, 0), (0, 1, 0)]) # x, then along the fingers, then along the thumb
        else: c = B['hips' if part == 'body' else part]; R = np.eye(3)
        bends = []
        for mat_, q, t, up in all_:
            o = raw(part, (q - c) @ R.T, t if np.linalg.det(R) > 0 else t[:, ::-1], mat_, True); d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, max(want[part] / tris, 60 / len(t))); objs.append(o); bends.append(((q - c) @ R.T, up))
        from scipy.spatial import cKDTree
        P_, U_ = np.concatenate([a for a, _ in bends]), np.concatenate([b for _, b in bends]); k = cKDTree(P_); 
        def extra(p, L_):
            tone = np.array(look('skin' if who == 'hero' else 'pale')[:3]); people.paint(who, part, p if not part.startswith('hand') else p @ R, L_, np.abs(L_[:, :3] - tone).max(1) < 1); return np.stack([U_[k.query(p)[1]] if part == 'body' else np.zeros(len(p)), np.zeros(len(p))], 1)
        keep(f'{who}.{part}', objs, extra=extra, near=tree(objs, ground=False), reach=.16)
        for o in objs: bpy.data.objects.remove(o)

# ---------------------------------------------------------------- down it goes
turn_ = lambda a: a[:, [0, 2, 1]]
out = bytearray(struct.pack('<i', len(joints))) + turn_(np.array(joints)).astype('<f4').tobytes() + struct.pack('<i', len(pieces))
from concurrent.futures import ProcessPoolExecutor
def dark(name):
    d = pieces[name]
    if not d['near']: return np.ones(len(d['p']))
    out = shade(d['p'], d['n'], d['near'], d['reach'])
    # A big flat face has its corners under rails and edges: there it's how open the face is that counts
    a, b, c = (d['p'][d['f'][:, k]] for k in range(3)); big = np.linalg.norm(np.cross(b - a, c - a), axis=1) / 2 > .4; f = d['f'][big]
    if not len(f): return out
    g = np.random.default_rng(5); w = g.dirichlet((1.5, 1.5, 1.5), (len(f), 14)); at = np.einsum('fsk,fkx->fsx', w, d['p'][f]); n = np.repeat(d['n'][f[:, 0]][:, None], 14, 1)
    face = shade(at.reshape(-1, 3), n.reshape(-1, 3), d['near'], d['reach']).reshape(len(f), 14).mean(1); best = np.zeros(len(out)); np.maximum.at(best, f.reshape(-1), np.repeat(face, 3)); return np.maximum(out, best)
import multiprocessing as mp
with ProcessPoolExecutor(max(1, (os.cpu_count() or 2)), mp_context=mp.get_context('fork')) as x: ao = dict(zip(pieces, x.map(dark, pieces)))
byte = lambda a: np.clip(np.round(a), 0, 255).astype('u1')
for name, d in pieces.items():
    p, n, l, X, f = turn_(d['p']), turn_(d['n']), d['l'], d['x'], d['f'][:, ::-1]; step = max(np.abs(p).max() / 32000, 1e-6); a = ao[name]
    look_ = np.stack([l[:, 3], l[:, 4], l[:, 5], l[:, 6]], 1) * 255; more = np.stack([l[:, 7], l[:, 8], X[:, 0], X[:, 1]], 1) * 255
    if d['uv'] is not None: look_[:, :2] = d['uv'] * 255
    b = name.encode(); out += bytes([len(b)]) + b + struct.pack('<iif', len(p), f.size, step) + np.round(p / step).astype('<i2').tobytes() + np.round(n * 127).astype('i1').tobytes() + byte(np.concatenate([l[:, :3], a[:, None] * 255], 1)).tobytes() + byte(look_).tobytes() + byte(more).tobytes() + f.astype('<i4').tobytes()
to = root / 'Assets' / 'Resources' / 'Shoulder' / 'Models.bytes'; to.parent.mkdir(exist_ok=True); to.write_bytes(out); print(to, len(out) // 1024, 'KB', sum(len(d['f']) for d in pieces.values()), 'triangles')
