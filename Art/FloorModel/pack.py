#!/usr/bin/env python3
"""Floor Model's furniture, guard, legs and grain, for the game.

    python3 Art/FloorModel/pack.py            into Assets/Resources/FloorModel/Showroom.bytes and Grain.png
    python3 Art/FloorModel/pack.py grain      only the grain

The shapes are those of the mockup: Art/FloorModel/source/store.py. Needs bpy, numpy, scipy and Pillow.

Showroom.bytes, all of it little endian. A list of models, in the order of `models` below (FloorModel/ShowLook.cs has the same one). Each:
  int corners, int indices, then for all corners the places (3 shorts of 0.1 mm), the ways they face (3 signed bytes), what they are
  made of (a byte: the number in `ROLE`, ShowWoods.cs has the same list) and which part of the thing they belong to (a byte); then the indices (ushorts).
Unity's x is Blender's -x, y is z, z is -y: things look towards z.
"""
import os, sys, math, struct
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); OUT = os.path.join(ROOT, 'Assets', 'Resources', 'FloorModel')
sys.path.insert(0, os.path.join(ROOT, 'Art', 'FloorModel', 'source'))
import numpy as np

ROLE = ['floor', 'wall', 'paper', 'skirting', 'frame', 'glass', 'brass', 'exit', 'exit_text', 'arrow', 'plinth', 'chair', 'chair_trim', 'you', 'you_trim', 'dent', 'gap', 'eye', 'pupil', 'tag', 'print', 'string', 'wood', 'wood_b', 'sheet', 'quilt',
        'headboard', 'pillow_a', 'pillow_b', 'ceramic', 'shade_a', 'shade_b', 'bulb', 'rug', 'rug_b', 'rug_c', 'sofa', 'seat', 'pot', 'leaf', 'dial', 'mount', 'uniform', 'uniform_b', 'boot', 'skin', 'hair', 'torch', 'lens', 'trousers', 'sock', 'shoe', 'sole', 'book_a', 'book_b', 'book_c', 'book_d']

def grain(N=1024):
    """Four sheets of wood without colour, grain running along x, one in each channel; they can be laid next to themselves. 0.5 is the wood's own colour."""
    import scipy.ndimage as nd
    from PIL import Image
    out = []
    for k in range(4):
        r = np.random.RandomState(40 + k); soft = lambda a, s: nd.gaussian_filter(a, s, mode='wrap'); z = lambda q: (q - q.mean()) / q.std()
        hills = lambda s: z(soft(r.rand(N, N).astype(np.float32), s))
        y = np.mgrid[0:N, 0:N][0] + hills((40, 150)) * (17 + 5 * k) + hills((16, 80)) * 3.5
        line = r.rand(4 * N).astype(np.float32)[:N]
        one = lambda c: nd.map_coordinates(z(nd.gaussian_filter1d(line, c, mode='wrap')), [y.ravel() % N], order=1, mode='grid-wrap').reshape(N, N)
        a = z(one(.8)) * .30 + z(one(2.8)) * .45 + z(one(12)) * .55; fibre = hills((.45, 14)); pore = soft((r.rand(N, N) > .9975).astype(np.float32), (.4, 6)); pore = np.clip(pore / pore.max() * 1.6, 0, 1)
        L = np.exp(.95 * (.15 * a + .10 * fibre)) * (1 - .42 * pore) + .10 * np.sin(z(soft(r.rand(N, N), 60)) * 9 + np.mgrid[0:N, 0:N][1] * 2 * math.pi * 24 / N) * .5 + .035 * hills((60, 120)); out.append(L / L.mean() * .5)
    Image.fromarray((np.clip(np.dstack(out), 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'Grain.png'), optimize=True); print('Grain.png')

if __name__ == '__main__' and sys.argv[1:] == ['grain']: grain(); sys.exit()

from store import *
import store
R, V = store.R, store.V

def limb(parts, role, voxel=.012, smooth=5): return blend(parts, R(role), voxel, smooth)
def is_leg(o):
    """A leg it stands on: a player pulls those in when they get up."""
    z = [(o.matrix_world @ V(c)).z for c in o.bound_box]; return min(z) < .01 and max(z) < .47 and o.material_slots[0].material.name.startswith('wood')

def nightstand():
    table(.46, .40, .5); sbox((.40, .34, .14), (0, 0, .41), 'wood', bev=.01); sbox((.30, .02, .09), (0, -.172, .41), 'wood_b', bev=.005); ball((0, -.19, .41), .014, R('brass'), sub=2); tablelamp().put((0, 0, .52))
def coffee():
    table(1.0, .55, .38); lathe([(0, 0), (.05, 0), (.09, .06), (.05, .16), (.03, .2), (.04, .23)], R('ceramic'), 24, loc=(-.2, .03, .40)); sbox((.26, .19, .03), (.25, -.05, .418), 'book_a', (0, 0, .4), .004); sbox((.22, .17, .025), (.25, -.05, .446), 'book_c', (0, 0, .15), .004)
def dining(): roundtable(); plant(.75, 9).put((0, 0, .74), scale=.5)
def charger():
    """A brass post with a cradle for the torch, and a lamp on top that says where it is."""
    lathe([(0, 0), (.20, 0), (.20, .03), (.05, .07), (.035, .12), (.03, .92), (.06, .96), (0, .96)], R('brass'), 32); sbox((.34, .24, .05), (0, 0, .98), 'wood', bev=.015); sbox((.10, .16, .09), (0, .0, 1.04), 'wood_b', bev=.02)
    tube((0, .09, 1.0), (0, .09, 1.42), .012, R('brass'), seg=10); lathe([(.09, 1.36), (.02, 1.46), (.017, 1.46), (.087, 1.36)], R('exit'), 24, loc=(0, .09, 0)); ball((0, .09, 1.37), .035, R('bulb'), sub=2)
def leaf(k): sbox((.92, .06, 2.16), (k * .46, 0, 1.1), 'glass', bev=.01); sbox((.05, .05, .7), (k * .86, -.05, 1.1), 'brass', bev=.015); sbox((.92, .07, .12), (k * .46, 0, .1), 'frame', bev=.01)      # one door, hinge at 0
def frame():
    for k in (-1, 1): sbox((.11, .16, 2.35), (k * 1.0, -.02, 1.17), 'frame', bev=.02)
    sbox((2.11, .16, .16), (0, -.02, 2.27), 'frame', bev=.02)
def sign(): sbox((1.15, .12, .36), (0, 0, 0), 'exit', bev=.03); from_text('EXIT', (0, -.07, 0), .3, 'exit_text')
def arrow(): o = flat([(-.07, -.42), (.07, -.42), (.07, .06), (.21, .06), (0, .38), (-.21, .06), (-.07, .06)], .008, R('arrow'), (0, 0, .004)); o.rotation_euler = (math.pi / 2, 0, 0)
def hanging(role): lathe([(.30, 0), (.27, .09), (.15, .2), (.05, .25), (.02, .3)], R(role), 40); tube((0, 0, .28), (0, 0, 2.6), .007, R('string'), seg=6); ball((0, 0, .06), .07, R('bulb'), sub=2)

def guard_part(name):
    U, L = 'uniform', 'uniform_b'
    def torso():
        limb([((0, 0, .06), (0, -.045, .18), .175, .215), ((0, -.045, .18), (0, .01, .42), .215, .165), ((-.15, .015, .48), (.15, .015, .48), .085, .085)], U); torus(.205, .024, R('boot'), (0, -.012, .045), seg=32, n=8); sbox((.07, .02, .05), (0, -.232, .045), 'brass', bev=.006)
        limb([((0, 0, .02), (0, 0, -.04), .165, .15)], L); ball((.12, -.20, .39), .034, R('brass'), (1, .5, 1.15), 2); torus(.05, .006, R('brass'), (-.2, -.1, -.02), (.3, 1.2, 0), 20, 6)
        for k in (0, .5, -.4): sbox((.014, .006, .09), (-.215 - .01 * k, -.10 + k * .05, -.10), 'brass', (.3 * k, 0, 0), .002, 1)
    def head():
        z = 1.50; ball((0, -.01, 1.66 - z), .135, R('skin'), (.95, 1, 1.08), 3); tube((0, 0, 1.40 - z), (0, 0, 1.58 - z), .06, R('skin')); ball((0, -.15, 1.645 - z), .03, R('skin'), (1, 1.1, 1), 2)
        for k in (-1, 1): ball((k * .13, .01, 1.655 - z), .032, R('skin'), (.5, 1, 1.2), 2); limb([((0, -.142, 1.605 - z), (k * .075, -.118, 1.592 - z), .024, .012)], 'hair', .006, 3); ball((k * .047, -.128, 1.69 - z), .013, R('pupil'), sub=2)
        limb([((-.09, .07, 1.63 - z), (.09, .07, 1.63 - z), .072, .072), ((0, .06, 1.66 - z), (0, .05, 1.70 - z), .105, .11)], 'hair', .012, 3)
        lathe([(.137, 0), (.14, .05), (.20, .10), (.195, .125), (.1, .15), (0, .155)], R(U), 40, loc=(0, -.012, 1.725 - z), rot=(.06, 0, 0)); torus(.140, .016, R('boot'), (0, -.012, 1.745 - z), (.06, 0, 0), 40, 8); ball((0, -.155, 1.785 - z), .03, R('brass'), (1, .4, 1.2), 2)
        o = flat(curve2([(-.12, 0), (.12, 0), (.11, -.09), (0, -.135), (-.11, -.09)], 6), .014, R('boot')); o.location = (0, -.10, 1.74 - z); o.rotation_euler = (math.pi / 2 + .28, 0, 0)
    # Limbs hang down from their joint, along -z
    def arm(): limb([((0, 0, 0), (0, 0, -.28), .084, .066)], U)
    def forearm(): limb([((0, 0, 0), (0, 0, -.25), .066, .050)], U); torus(.050, .012, R('uniform_b'), (0, 0, -.265), seg=24, n=8); hand()
    def hand():
        ball((0, 0, -.325), .052, R('skin'), (1, .8, 1.15), 3)
        for j in range(4): ball((.028, -.036 + j * .023, -.355), .019, R('skin'), (1.5, .8, .9), 2)
        ball((-.035, -.02, -.33), .019, R('skin'), (.9, 1, 1.7), 2)
    def thigh(): limb([((0, 0, 0), (0, 0, -.42), .118, .084)], L)
    def shin(): limb([((0, 0, 0), (0, 0, -.40), .083, .066)], L)
    def boot(): limb([((0, .03, -.02), (0, -.15, -.045), .062, .052), ((0, .02, .04), (0, .02, -.02), .062, .062)], 'boot', .01); sbox((.12, .30, .03), (0, -.06, -.085), 'hair', bev=.012)
    def torch(): tube((0, .10, 0), (0, -.15, 0), .03, R('torch'), seg=24); tube((0, -.15, 0), (0, -.22, 0), .032, R('torch'), .055, 24); tube((0, -.216, 0), (0, -.224, 0), .05, R('lens'), seg=24); sbox((.018, .05, .014), (0, -.03, .031), 'boot', bev=.004); torus(.034, .005, R('brass'), (0, .08, 0), (math.pi / 2, 0, 0), 24, 6)
    return locals()[name]
def leg_part(name):
    def thigh(): limb([((0, 0, 0), (0, 0, -.28), .085, .070)], 'trousers')
    def shin(): limb([((0, 0, 0), (0, 0, -.22), .068, .058)], 'trousers'); tube((0, 0, -.20), (0, 0, -.30), .046, R('sock'), .042)
    def shoe(): sneaker((0, 0, -.105), 0, 0, 'shoe')
    def fingers():
        for j in range(4): ball((0, -.05 + j * .034, 0), .02, R('skin'), (1, .85, 1.7), 2)
    return locals()[name]

NONE = lambda: None
hides = {'Armchair': lambda: armchair('chair', True, False, False), 'Diner': diner, 'Lamp': floorlamp, 'Plant': lambda: plant(1.35, 4), 'Clock': clock}
models = []         # name, what makes it, which corners there may be at most
for n, f in hides.items(): models += [(n, f, {'Armchair': 6500, 'Plant': 1800}.get(n, 2600), 0), (n + 'Feet', f, 900, 1)]
models += [('Sofa', sofa, 5200), ('Bed', bed, 5200), ('Wardrobe', wardrobe, 1700), ('Bookcase', lambda: bookcase(1.5, 2.0, 5), 5000), ('Coffee', coffee, 1700), ('Dining', dining, 3200), ('Nightstand', nightstand, 1900), ('Charger', charger, 1600),
           ('Pillow', lambda: cushion((.42, .15, .40), (0, 0, 0), 'pillow_b', puff=.8), 500), ('Tag', lambda: tag((0, 0, 0)), 250), ('Frame', frame, 700), ('DoorA', lambda: leaf(1), 500), ('DoorB', lambda: leaf(-1), 500), ('Sign', sign, 1200), ('Arrow', arrow, 60), ('PendantA', lambda: hanging('shade_a'), 600), ('PendantB', lambda: hanging('shade_b'), 600),
           ('PictureA', lambda: picture(.9, .7, 'pillow_a'), 500), ('PictureB', lambda: picture(.55, .7, 'leaf'), 500)]
models += [('Guard' + n.capitalize(), guard_part(n), c) for n, c in (('torso', 2600), ('head', 3000), ('arm', 700), ('forearm', 1500), ('thigh', 800), ('shin', 700), ('boot', 700), ('torch', 800))]
models += [('Leg' + n.capitalize(), leg_part(n), c) for n, c in (('thigh', 700), ('shin', 900), ('shoe', 1100), ('fingers', 300))]

def corners(o, dg, part):
    """An object as it is drawn: places, ways, and three of them for each triangle."""
    e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles(); n = len(me.loop_triangles)
    if not n: e.to_mesh_clear(); return None
    v = np.zeros(len(me.vertices) * 3, 'f'); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3); li = np.zeros(n * 3, 'i'); me.loop_triangles.foreach_get('loops', li); vi = np.zeros(n * 3, 'i'); me.loop_triangles.foreach_get('vertices', vi)
    cn = np.zeros(len(me.loops) * 3, 'f'); me.corner_normals.foreach_get('vector', cn); cn = cn.reshape(-1, 3)[li]; m = np.array(o.matrix_world); p = v[vi] @ m[:3, :3].T + m[:3, 3]; w = cn @ np.linalg.inv(m[:3, :3]); w /= np.maximum(1e-9, np.linalg.norm(w, axis=1))[:, None]
    if np.linalg.det(m[:3, :3]) < 0: p = p.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3); w = w.reshape(-1, 3, 3)[:, ::-1].reshape(-1, 3)
    role = ROLE.index(o.material_slots[0].material.name.split('.')[0]); e.to_mesh_clear(); return p, w, np.full(len(p), role), np.full(len(p), part)

def count(o, dg):
    e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles(); n = len(me.loop_triangles); e.to_mesh_clear(); return n

def build(name, make, most, feet=None):
    reset(); ROLES.clear(); make(); bpy.context.view_layer.update()
    all_ = [o for o in bpy.data.objects if o.type in ('MESH', 'CURVE', 'FONT')]
    if name == 'Sofa':
        for o in all_:
            for m in o.modifiers:
                if m.type == 'SUBSURF': m.levels = m.render_levels = 0
    if feet is not None and name[:5] in ('Armch', 'Diner'): all_ = [o for o in all_ if is_leg(o) == bool(feet)]
    elif feet: all_ = []
    if name.endswith('Feet') and not all_: return np.zeros((0, 3)), np.zeros((0, 3)), [], [], []
    # curves and letters become meshes, so that they can be thinned out too
    for i, o in enumerate(all_):
        if o.type == 'MESH': continue
        me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); q = bpy.data.objects.new(o.name, me); bpy.context.scene.collection.objects.link(q); q.matrix_world = o.matrix_world
        if not me.materials: me.materials.append(o.data.materials[0])
        all_[i] = q
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); n = np.array([count(o, dg) for o in all_], float); size = np.array([max(1e-3, (o.matrix_world.to_3x3() @ V(o.dimensions)).length) for o in all_])
    # large parts get more of them
    want = size ** .8; want = want / want.sum() * most
    for _ in range(4): full = n < want; spare = most - n[full].sum(); want = np.where(full, n, 0 if full.all() else size ** .8 / max(1e-9, (size[~full] ** .8).sum()) * max(spare, 50))
    for o, a, b in zip(all_, n, want):
        if a > b * 1.02 and a > 24: d = o.modifiers.new('less', 'DECIMATE'); d.ratio = max(12 / a, b / a); d.use_collapse_triangulate = True
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); got = [c for c in (corners(o, dg, i + 1) for i, o in enumerate(all_)) if c]
    p, w, r, k = (np.concatenate([g[i] for g in got]) for i in range(4)); p = np.stack([-p[:, 0], p[:, 2], -p[:, 1]], 1); w = np.stack([-w[:, 0], w[:, 2], -w[:, 1]], 1)
    row = np.column_stack([np.rint(p * 1e4), np.rint(w * 127), r, k]).astype(np.int32); assert np.abs(row[:, :3]).max() < 32767, name
    one, at = np.unique(row, axis=0, return_inverse=True); return one[:, :3], one[:, 3:6], one[:, 6], one[:, 7], at.reshape(-1, 3)[:, ::-1].ravel()      # Unity goes round the other way

if __name__ == '__main__':
    grain(); out = struct.pack('<i', len(models)); all_ = 0
    for m in models:
        p, w, r, k, i = build(*m); assert len(p) < 65536; out += struct.pack('<ii', len(p), len(i)) + np.asarray(p, '<i2').tobytes() + np.asarray(w, 'i1').tobytes() + np.asarray(r, 'u1').tobytes() + np.asarray(k, 'u1').tobytes() + np.asarray(i, '<u2').tobytes(); all_ += len(i) // 3
        lo, hi = (np.min(p, 0) / 1e4, np.max(p, 0) / 1e4) if len(p) else (np.zeros(3), np.zeros(3)); print(f'{m[0]:14} {len(p):5} corners {len(i) // 3:5} triangles   {np.round(lo, 2)} {np.round(hi, 2)}', flush=True)
    open(os.path.join(OUT, 'Showroom.bytes'), 'wb').write(out); print(len(out) // 1024, 'KB', all_, 'triangles', ', '.join('"%s"' % m[0] for m in models))
