"""Everything of the remote control race that isn't a picture of a place (shoot.py takes those): python3 pack.py [cat|all]
Writes Assets/Resources/ShortCircuit/Rc.bytes: how many models, then for each its name (a byte for how long), how many points and corners, the lowest and highest point
(floats), then for all points together where (3 x 16 bits), which way it faces (4 bytes) and its colour (red, green, blue, and what it is: see what()), and then the corners.
And Assets/Resources/ShortCircuit/Ground.bytes: for each place where the sun gets to (512 x 320 bytes from the lower left, see SPAN), then the backyard's ground: from where,
how far one point is from the next, how many, and how high (floats)."""
import math, os, struct, sys, warnings
warnings.filterwarnings('ignore')
import bpy, numpy as np
from mathutils import Vector
import sets, kit
from kit import *
from looks import tabby
OUT = os.path.join(sets.ROOT, 'Assets/Resources/ShortCircuit'); SPAN = (-11.5, 11.5, -7.2, 7.2); MASK = (512, 320)
srgb = lambda c: np.where(c < .0031308, c * 12.92, 1.055 * np.maximum(c, 0) ** (1 / 2.4) - .055)
models = {}


def fresh(): bpy.ops.wm.read_factory_settings(use_empty=True); kit.mats.clear(); kit.stock.clear()
def everything(): return [o for o in bpy.context.scene.collection.objects if o.type in ('MESH', 'FONT')]


def what(m):
    """In one number what something is made of: 40 for each kind (0 dull, 1 lacquer, 2 metal, 3 shines by itself), and how rough it is, from 0 to 39."""
    if m is None or 'is' not in m: return 39, (1, 1, 1)
    r, g, b, rough, coat, metal, emit = m['is']; return int(40 * (3 if emit else 2 if metal else 1 if coat else 0) + round(39 * min(rough, 1))), (r, g, b)


def take(objects):
    """All of them as one: where, which way, colour, for every corner of every triangle."""
    g = bpy.context.evaluated_depsgraph_get(); g.update(); P, N, C = [], [], []
    for o in objects:
        e = o.evaluated_get(g); me = e.to_mesh(); me.calc_loop_triangles(); k = len(me.loop_triangles)
        if not k: continue
        co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co); no = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', no)
        v, l, mi = np.empty(k * 3, np.int32), np.empty(k * 3, np.int32), np.empty(k, np.int32); me.loop_triangles.foreach_get('vertices', v); me.loop_triangles.foreach_get('loops', l); me.loop_triangles.foreach_get('material_index', mi)
        M = np.array(o.matrix_world); co = co.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]; no = no.reshape(-1, 3) @ np.linalg.inv(M[:3, :3]); no /= np.maximum(np.linalg.norm(no, axis=1), 1e-9)[:, None]
        q = [what(s.material) for s in e.material_slots] or [what(None)]; kind = np.array([a for a, _ in q])[np.clip(mi, 0, len(q) - 1)].repeat(3); col = np.array([c for _, c in q], float)[np.clip(mi, 0, len(q) - 1)].repeat(3, 0); a = me.color_attributes.get('Col')
        if a: c = np.empty(len(a.data) * 4, np.float32); a.data.foreach_get('color', c); col = srgb(c.reshape(-1, 4)[v if a.domain == 'POINT' else l, :3])
        P.append(co[v]); N.append(no[l]); C.append(np.c_[np.clip(col * 255, 0, 255), kind].round()); e.to_mesh_clear()
    return np.concatenate(P), np.concatenate(N), np.concatenate(C)


def keep(name, pnc):
    """Unity's y is up: swapped with z, which turns the corners round as well, as Unity wants them."""
    P, N, C = pnc; lo, hi = P.min(0), P.max(0); size = np.maximum(hi - lo, 1e-6); rows = np.c_[((P - lo) / size * 65535).round(), (N * 127).round(), C].astype(np.int32); u, at = np.unique(rows, axis=0, return_inverse=True); t = at.reshape(-1, 3)[:, [0, 2, 1]]; t = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2])]; s = [0, 2, 1]
    models[name] = struct.pack('<B', len(name)) + name.encode() + struct.pack('<2i6f', len(u), t.size, *lo[s], *hi[s]) + u[:, s].astype('<u2').tobytes() + np.c_[u[:, 3:6][:, s], np.zeros(len(u))].astype(np.int8).tobytes() + u[:, 6:10].astype(np.uint8).tobytes() + t.astype('<u2' if len(u) < 65536 else '<i4').tobytes(); print(f'{name}: {len(u)} points, {len(t)} triangles')


def cars():
    where = {}
    for name in ('buggy', 'truck', 'rally'):
        for who, color in enumerate((RED, BLUE)):
            fresh(); real, spots = kit.wheel, []; kit.wheel = lambda r, w, rim, at, turn=0, knobs=18: spots.append((r, w, rim, at.translation.copy(), knobs)); getattr(kit, name)(Matrix(), color, who + 1); kit.wheel = real; pnc = take(everything())
            if name == 'rally': up = (pnc[0].reshape(-1, 3, 3)[:, :, 2].max(1) > .085).repeat(3); pnc = tuple(q[up] for q in pnc)  # its wings go all the way round the wheels: not under them
            keep(f'{name}{who}', pnc)
        where[name] = spots
        for front in ((True, False) if name == 'buggy' else (True,)): fresh(); r, w, rim, _, knobs = next(s for s in spots if (s[3].x > 0) == front); wheel(r, w, rim, Matrix(), 0, knobs); keep(name + ('Front' if front else 'Back'), take(everything()))
    for n, s in where.items(): print(n, [(round(q[0], 3), [round(v, 3) for v in q[3]]) for q in s])


def things():
    fresh(); radio(bpy.data.objects.new('c', None), Matrix(), (0, 0)); all_ = everything(); bpy.context.view_layer.update(); sticks = [o for o in all_ if o.type == 'MESH' and abs(o.dimensions.z - .255) < .01 and abs(o.dimensions.x - .11) < .02]; bars = [o for o in all_ if o.type == 'MESH' and abs(o.dimensions.y - .11) < .001 and abs(o.dimensions.x - .045) < .001]; assert len(sticks) == 2 and len(bars) == 5
    keep('remote', take([o for o in all_ if o not in sticks + bars])); sticks[0].matrix_world = Matrix(); bpy.context.view_layer.update(); keep('stick', take(sticks[:1]))
    fresh(); box((1, 1, 1), mat((.07, .13, .07), .6), round=0); keep('bar', take(everything()))
    fresh(); lathe([(0, -.24), (.10, -.24), (.115, -.225), (.115, .08)], mat((.10, .11, .13), .3, 1), n=26); lathe([(.115, .08), (.115, .205), (.10, .22), (.05, .222)], mat((.95, .60, .12), .3, 1), n=26); lathe([(.05, .222), (.05, .262), (.04, .27), (0, .27)], mat((.8, .8, .82), .25, metal=1), n=18)
    z = [(.02, .10), (-.055, -.015), (-.005, -.015), (-.03, -.12), (.055, .02), (.005, .02)]  # lightning, on both sides
    for s in (0, 180): mesh([(.119, y * 1.15, v * 1.15 - .07) for y, v in z], [(0, 1, 2, 5), (2, 3, 4, 5)], mat((1, .85, .15), .5, emit=1), False, R(s)); mesh([(-.119, y * 1.15, v * 1.15 - .07) for y, v in z], [(0, 5, 2, 1), (2, 5, 4, 3)], mat((1, .85, .15), .5, emit=1), False, R(s + 90))
    keep('battery', take(everything()))
    fresh(); borrow('DumpsterDive/Junk', 'Ball', T((0, 0, -.40)), .80, rough=.45); keep('ball', take(everything()))
    fresh(); lathe([(.90, .105), (.945, .105), (.95, .06), (.90, .06)], mat((1, 1, 1), .4, emit=1), n=72); keep('ring', take(everything()))


def places():
    masks, high = [], None
    for name in ('rug', 'dirt', 'chalk', 'bench'):
        fresh(); sets.eye(name); solid, shade, rest, grid = sets.ALL[name](.35); bpy.context.view_layer.update(); near = [o for o in solid if o.type in ('MESH', 'FONT') and (abs(o.matrix_world.translation.x) < 9.6 and abs(o.matrix_world.translation.y) < 5.4 or name == 'bench')]; P, N, C = take(near); flat = lambda x, y, z: (np.array([(x[0], y[0], z), (x[1], y[0], z), (x[1], y[1], z), (x[0], y[0], z), (x[1], y[1], z), (x[0], y[1], z)], float), np.tile((0, 0, 1.), (6, 1)), np.tile((255, 255, 255, 39.), (6, 1)))
        parts = [(P, N, C)]
        if name == 'rug': parts += [flat((-17, 17), (-10, 15), 0), flat((-9.3, 9.3), (-5.9, 5.9), .05)]
        if name == 'chalk': parts += [flat((-16.5, 16.5), (-9.5, 14.5), 0)]
        if name == 'bench': parts += [flat((-8.5, 8.5), (-5, 2.4), 0)]; w = flat((-9, 9), (0, 7.5), 0); parts += [(w[0][:, [0, 2, 1]] + (0, 2.4, 0), np.tile((0, -1., 0), (6, 1)), w[2])]
        if name == 'dirt':
            x0, y0, st, g = grid; high = grid; ny, nx = g.shape; X, Y = np.meshgrid(x0 + np.arange(nx) * st, y0 + np.arange(ny) * st); V = np.stack([X, Y, g], -1).reshape(-1, 3); dy, dx = np.gradient(g, st); n = np.stack([-dx, -dy, np.ones_like(g)], -1).reshape(-1, 3); n /= np.linalg.norm(n, axis=1)[:, None]; I = np.arange(nx * ny).reshape(ny, nx); f = np.concatenate([np.stack([I[:-1, :-1], I[:-1, 1:], I[1:, 1:]], -1).reshape(-1, 3), np.stack([I[:-1, :-1], I[1:, 1:], I[1:, :-1]], -1).reshape(-1, 3)]).ravel(); parts += [(V[f], n[f], np.tile((255, 255, 255, 39.), (len(f), 1)))]
        keep('set' + name.capitalize(), tuple(np.concatenate(q) for q in zip(*parts)))
        if name == 'bench': continue
        W, H = MASK; az, up = (math.radians(q) for q in sets.SUNS[name]); s = R(sets.SUNS[name][0]) @ R(90 - sets.SUNS[name][1], 'X'); way = (s.to_3x3() @ Vector((0, 0, 1))).normalized(); r = np.random.default_rng(1); m = np.zeros((H, W)); xs = SPAN[0] + (np.arange(W) + .5) / W * (SPAN[1] - SPAN[0]); ys = SPAN[2] + (np.arange(H) + .5) / H * (SPAN[3] - SPAN[2])
        for o in list(bpy.context.scene.collection.objects):
            if o not in solid and o not in shade: bpy.data.objects.remove(o)
        g = bpy.context.evaluated_depsgraph_get(); g.update(); cast = bpy.context.scene.ray_cast
        for i, y in enumerate(ys):
            for j, x in enumerate(xs): m[i, j] = not cast(g, Vector((x, y, .16)), way)[0]
        from scipy.ndimage import gaussian_filter; masks.append((gaussian_filter(m, 1.6) * 255).round().astype(np.uint8)); print(name, 'sunny', round(m.mean(), 2))
    x0, y0, st, g = high
    with open(OUT + '/Ground.bytes', 'wb') as f: [f.write(m.tobytes()) for m in masks]; f.write(struct.pack('<3f2i', x0, y0, st, g.shape[1], g.shape[0])); f.write(g.astype('<f4').tobytes())


def cat(show=None):
    """The game's own cat, walking (10 pictures of one stride) and sitting (2: it looks one way and the other). Its bones turn round the axis across its body."""
    fresh(); bpy.ops.import_scene.fbx(filepath=f'{kit.GAME}/YoureWelcome/Cat.fbx'); bpy.context.view_layer.update(); arm = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); W = arm.matrix_world; bones = arm.data.bones; heads = {b.name: np.array(W @ b.head_local) for b in bones}; up = {b.name: b.parent.name if b.parent else None for b in bones}; order = []
    while len(order) < len(bones): order += [b.name for b in bones if b.name not in order and (up[b.name] is None or up[b.name] in order)]
    V, F, Q, C = [], [], [], []; n0 = 0
    for o in (bpy.data.objects['Fur'], bpy.data.objects['Bits']):
        o.modifiers.clear(); me = o.data; M = np.array(o.matrix_world); co = np.array([v.co for v in me.vertices]) @ M[:3, :3].T + M[:3, 3]; w = np.zeros((len(co), len(order))); me.calc_loop_triangles()
        for v in me.vertices:
            for g in v.groups:
                b = o.vertex_groups[g.group].name
                if b in order: w[v.index, order.index(b)] = g.weight
        w[w.sum(1) == 0, order.index('Head')] = 1; a = me.color_attributes.get('Col'); c = np.full((len(co), 3), .2)
        if a: d = np.empty(len(a.data) * 4, np.float32); a.data.foreach_get('color', d); d = srgb(d.reshape(-1, 4)[:, :3]); c = d if a.domain == 'POINT' else c; [c.__setitem__(l.vertex_index, d[l.index]) for l in me.loops] if a.domain != 'POINT' else None
        V.append(co); Q.append(w / w.sum(1, keepdims=True)); C.append(c); F.append(np.array([t.vertices for t in me.loop_triangles]) + n0); n0 += len(co)
    fur = len(V[0]); V, F, Q, C = (np.concatenate(q) for q in (V, F, Q, C)); front = 1 if heads['Head'][1] > heads['Hips'][1] else -1; low = V[:, 2].min(); long = V[:, 1].max() - V[:, 1].min(); C[:fur] = tabby(np.c_[V[:fur, 0], V[:fur, 1], V[:fur, 2] - low] / long)
    print('looks along y', front, {k: heads[k].round(3).tolist() for k in ('Hips', 'Head', 'UpperArmL', 'ForearmL', 'PawL', 'ThighL', 'ShinL', 'FootL', 'ToeL', 'Tail1')})
    def pose(turns, moved=(0, 0, 0), side={}):
        """turns: by how many degrees each bone nods forward; side: to its left."""
        G = {}
        for b in order:
            A = np.eye(4) if up[b] is None else G[up[b]]; m = T(Vector(heads[b])) @ R(side.get(b, 0)) @ R(-turns.get(b, 0) * front, 'X') @ T(-Vector(heads[b])); G[b] = A @ np.array(m)
            if up[b] is None: G[b] = np.array(T(Vector(moved))) @ G[b]
        A = np.stack([G[b] for b in order]); P = np.einsum('vb,bij,vj->vi', Q, A, np.c_[V, np.ones(len(V))])[:, :3]
        return P
    def store(name, P):
        P = P.copy(); P[:, 2] -= P[:, 2].min(); P[:, 1] -= (V[:, 1].max() + V[:, 1].min()) / 2 * 0 + (heads['Hips'][1] + heads['UpperArmL'][1]) / 2; P = np.stack([P[:, 1] * front, -P[:, 0] * front, P[:, 2]], -1) * 2.6  # it looks along x now
        n = np.zeros_like(P); f = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); [np.add.at(n, F[:, i], f) for i in range(3)]; n /= np.maximum(np.linalg.norm(n, axis=1), 1e-12)[:, None]; i = F.ravel(); keep(name, (P[i], n[i], np.c_[np.clip(C[i] * 255, 0, 255), np.full(len(i), 36)]))
    for k in range(10):
        t, s = {}, {'Tail2': 6 * math.sin(k / 10 * math.tau), 'Tail4': 9 * math.sin(k / 10 * math.tau - 1)}
        for leg, late in (('L', 0), ('R', .5)):
            for hind, off in ((True, 0), (False, .25)):
                p = (k / 10 + late + off) % 1; stands = p < .62; a = 1 - 2 * p / .62 if stands else -math.cos((p - .62) / .38 * math.pi); lift = 0 if stands else math.sin((p - .62) / .38 * math.pi)
                if hind: t['Thigh' + leg] = -21 * a - 16 * lift; t['Shin' + leg] = 34 * lift + 5 * a; t['Foot' + leg] = -22 * lift - 4 * a; t['Toe' + leg] = 14 * lift + 16 * a
                else: t['UpperArm' + leg] = -21 * a - 10 * lift; t['Forearm' + leg] = -38 * lift + 2 * a; t['Paw' + leg] = 40 * lift + 14 * a
        t['Head'] = 2 * math.sin(k / 5 * math.tau); store('cat%d' % k, pose(t, side=s))
    sit = {'Hips': -34, 'Spine': -8, 'Chest': -4, 'Neck': 16, 'Head': 26, 'UpperArmL': 38, 'UpperArmR': 38, 'ForearmL': 6, 'ForearmR': 6, 'PawL': 0, 'PawR': 0, 'ThighL': -42, 'ThighR': -42, 'ShinL': 62, 'ShinR': 62, 'FootL': 8, 'FootR': 8, 'ToeL': 8, 'ToeR': 8, 'Tail1': 48, 'Tail2': 4, 'Tail3': -6}
    for k, s in enumerate((-32, 34)): store('sit%d' % k, pose(sit, side={'Neck': s * .4, 'Head': s * .6, 'Tail2': 26, 'Tail3': 26, 'Tail4': 26, 'Tail5': 24}))


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); cat()
    if sys.argv[1:] != ['cat']:
        cars(); things(); places()
        with open(OUT + '/Rc.bytes', 'wb') as f: f.write(struct.pack('<i', len(models))); [f.write(m) for m in models.values()]
        print(os.path.getsize(OUT + '/Rc.bytes'))
