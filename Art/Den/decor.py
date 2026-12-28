"""Cuts what the lobby's editor can move out of the baked room, without baking it again.

    python3 decor.py            Room.fbx -> Room.fbx and Props.txt   (light.py build does this too)
    python3 decor.py light      how light it is without them      -> Bare.png and the Under parts (light.py air does this too)

In the bake everything that stands about is one mesh per material. Here each thing of movable() in room.py becomes a part of its own, by the same name
(`Couch_Plaid`), and keeps its light-map coordinates: where nobody has moved it, it looks as it always did. Two more kinds of parts are only shown by the editor:

    CouchRest_*   what was left out of the bake since nobody could see it, such as the couch's underside
    Under_*       what of the room itself was hidden behind one of them (UnderNear_* where that goes with the near wall)

Props.txt tells the game what there is, where it stands and how large it is, in the room's own directions: see Den/Sim/Decor.cs.
"""
import time
from base import *
import bake, room

REST, UNDER = 'Rest', ('Under', 'UnderNear')
SAME = 4e-4  # metres: two triangles this close are the same one


def triangles(o):
    """Everything about a mesh of triangles, corner by corner."""
    me = o.data; n = len(me.loops); get = lambda src, what, k, kind=np.float32: (lambda a: (src.foreach_get(what, a), a.reshape(-1, k))[1])(np.empty(n * k, kind))
    v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); at_ = np.array(o.matrix_world); v = v.reshape(-1, 3) @ at_[:3, :3].T + at_[:3, 3]
    idx = get(me.loops, 'vertex_index', 1, np.int32).ravel(); uv = [get(l.data, 'uv', 2) for l in me.uv_layers][:2]
    out = dict(v=v[idx], n=get(me.corner_normals, 'vector', 3) @ at_[:3, :3].T, uv=uv[0], light=uv[1] if len(uv) > 1 else np.zeros((n, 2), np.float32), c=get(me.color_attributes[0].data, 'color_srgb', 4))
    return {k: a.reshape(-1, 3, a.shape[1]) for k, a in out.items()}


def only(t, which): return {k: a[which] for k, a in t.items()}
def both(some): return {k: np.concatenate([t[k] for t in some]) for k in some[0]}
def middles(t): return t['v'].mean(1)


def facing(t):
    a = t['v']; n = np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]); return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)


def mesh(name, t):
    """An object of these triangles, looking just as they did."""
    corners = np.concatenate([t['v'].reshape(-1, 3), t['n'].reshape(-1, 3).round(3)], 1).round(6); _, first, idx = np.unique(corners, axis=0, return_index=True, return_inverse=True); idx = idx.reshape(-1, 3)
    good = (idx[:, 0] != idx[:, 1]) & (idx[:, 1] != idx[:, 2]) & (idx[:, 0] != idx[:, 2]); t, idx, spots, n = only(t, good), idx[good], corners[first][:, :3], good.sum()
    me = bpy.data.meshes.new(name)
    while True:
        me.from_pydata(spots.tolist(), [], idx.tolist()); me.polygons.foreach_set('use_smooth', np.ones(n, bool)); me.normals_split_custom_set(t['n'].reshape(-1, 3).tolist())
        got = np.empty(n * 9, np.float32); me.corner_normals.foreach_get('vector', got); off = (np.abs(got.reshape(-1, 9) - t['n'].reshape(-1, 9)).max(1) > 0.02) & (idx[:, 0] < len(first))
        if not off.any(): break
        # Next to a sliver Blender can't keep the light on it as it was: those get corners of their own.
        idx[off] = np.arange(off.sum() * 3).reshape(-1, 3) + len(spots); spots = np.concatenate([spots, t['v'][off].reshape(-1, 3)]); me.clear_geometry()
    for layer, key in (('UVMap', 'uv'), ('Light', 'light')): me.uv_layers.new(name=layer).data.foreach_set('uv', t[key].astype(np.float32).ravel())
    me.uv_layers['UVMap'].active_render = True; me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color_srgb', t['c'].astype(np.float32).ravel()); me.materials.append(kit.material(name.split('_')[-1]))
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return o


def fresh(model):
    """A model's triangles by material, just as light.py builds them, and gone again."""
    out = {}
    for (_, mat), b in sorted(model.bins.items()):
        o = kit.build('fresh_' + mat, b, mat); tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
        dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); old = o.data; o.modifiers.clear(); o.data = me; t = triangles(o); out[mat] = both([out[mat], t]) if mat in out else t
        bpy.data.objects.remove(o); bpy.data.meshes.remove(me); bpy.data.meshes.remove(old)
    return out


def match(t, pool, free):
    """For each triangle of t, which one of the pool it is, or -1. free: those nobody has taken yet."""
    from scipy.spatial import cKDTree
    left = np.flatnonzero(free); got = np.full(len(t['v']), -1)
    if not len(left): return got
    far, near = cKDTree(middles(pool)[left]).query(middles(t), k=min(6, len(left)), distance_upper_bound=SAME); far, near = far.reshape(len(got), -1), near.reshape(len(got), -1); a, b = facing(t), facing(pool)[left]
    for i in range(len(got)):
        for d, k in zip(far[i], near[i]):
            if d < SAME and free[left[k]] and a[i] @ b[k] > 0.8: got[i] = left[k]; free[left[k]] = False; break
    return got


def inside(p, n, a, m):
    """Whether each of the points p, on something that faces n, lies on one of the triangles a, which face m."""
    out = np.zeros(len(p), bool)
    for i in range(len(p)):
        d = p[i] - a; k = (m @ n[i] > 0.8) & (np.abs((d[:, 0] * m).sum(1)) < SAME)
        for j in range(3): k &= (np.cross(a[:, (j + 1) % 3] - a[:, j], d[:, j]) * m).sum(1) > -1e-7
        out[i] = k.any()
    return out


def recut(t, pool, got, free):
    """A flat shape with many corners may have been cut into other triangles than now. Takes those of the pool that lie on what's left of t, and says which of t they are."""
    from scipy.spatial import cKDTree
    left, there = np.flatnonzero(got < 0), np.flatnonzero(free); none = np.zeros(0, int)
    if not len(left) or not len(there): return none, none
    known = cKDTree(t['v'][left].reshape(-1, 3)).query(pool['v'][there].reshape(-1, 3), distance_upper_bound=SAME)[0].reshape(-1, 3).max(1) < SAME; there = there[known]
    if not len(there): return none, none
    a, m, b, n = t['v'][left], facing(only(t, left)), pool['v'][there], facing(only(pool, there)); k = inside(b.mean(1), n, a, m); there, b, n = there[k], b[k], n[k]
    if not len(there): return none, none
    free[there] = False; return there, left[inside(a.mean(1), m, b, n)]


def pose(place):
    """A place as the game sees it: where, which way it's turned, and how far it leans to the side, both clockwise in degrees."""
    to = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], float); r = to @ np.array(place.to_3x3()) @ to.T; x, y, z = to @ np.array(place.translation)
    return x, y, z, math.degrees(math.atan2(r[0, 2], r[2, 2])) % 360, math.degrees(math.atan2(r[1, 0], r[1, 1]))


def cut():
    import light
    t0 = time.time(); kit.clear(); path = os.path.join(OUT, 'Room.fbx'); bpy.ops.import_scene.fbx(filepath=path); root = bpy.data.objects['Room']; things = room.movable(); home = {name: part for name, _, _, _, part in things}
    # What there is, by part and material. If it has been cut before, that's put together again first.
    pool, rest = {}, []
    for o in [o for o in root.children]:
        part, mat = o.name.rsplit('_', 1)
        if part in UNDER or part.endswith(REST) and part[:-len(REST)] in home: bpy.data.objects.remove(o); continue
        if part in home or part in ('Body', 'Near'): pool.setdefault((home.get(part, part), mat), []).append(triangles(o)); bpy.data.objects.remove(o)
        else: rest.append(o)
    pool = {k: both(v) for k, v in pool.items()}; free = {k: np.ones(len(t['v']), bool) for k, t in pool.items()}; made, lines, hidden = [], [], 0
    print(f'{len(rest)} parts stay as they are, {sum(map(len, free.values()))} triangles in the others, {time.time() - t0:.0f}s', flush=True)
    for name, label, model, place, part in things:
        own, whole = [], Model(name); whole.merge(model, place, part='Body'); box = []
        for mat, t in fresh(whole).items():
            own.append(middles(t)); key = (part, mat); got = match(t, pool[key], free[key]) if key in pool else np.full(len(t['v']), -1); box.append(t['v'].reshape(-1, 3))
            more, those = recut(t, pool[key], got, free[key]) if key in pool else ([], []); take = np.concatenate([got[got >= 0], more]).astype(int); lost = got < 0; lost[those] = False
            if len(take): made.append(mesh(f'{name}_{mat}', only(pool[key], take)))
            if lost.any(): made.append(mesh(f'{name}{REST}_{mat}', only(t, lost))); hidden += lost.sum()
        # How large it is, as it stands on the floor plan before it's turned: x to its right, y up, z ahead.
        back = np.array(place.inverted()); v = np.concatenate(box) @ back[:3, :3].T + back[:3, 3]; v = np.stack([-v[:, 0], v[:, 2], -v[:, 1]], 1); lo, hi = v.min(0), v.max(0)
        x, y, z, a, lean = pose(place); show = lambda *q: ' '.join('%g' % (round(float(k), 3) + 0.0) for k in q); lines.append(' | '.join((name, label, show(x, y, z, a, lean), show(*(lo + hi) / 2), show(*(hi - lo) / 2), 'near' if part == 'Near' else '-')))
    print(f'{len(things)} things cut out, {hidden} hidden triangles put back, {time.time() - t0:.0f}s', flush=True)
    # The room behind them: what was hidden of it, and isn't without them.
    shell = Model('Shell'); movable = room.movable; room.movable = lambda: []
    try: shell = room.Everything()
    finally: room.movable = movable
    F, V, base, keep, odd = [], [], 0, [], {}
    for (part, mat), b in sorted(shell.bins.items()):
        if part == 'Sky': continue
        one = Model('one'); one.bins[(part, mat)] = b; t = fresh(one)[mat]; n = len(t['v']); V.append(t['v'].reshape(-1, 3)); F.append(np.arange(n * 3).reshape(-1, 3) + base)
        lost = np.zeros(n, bool)
        if (part, mat) in pool: still = free[(part, mat)].copy(); got = match(t, pool[(part, mat)], still); lost = got < 0; lost[recut(t, pool[(part, mat)], got, still)[1]] = False; odd[f'{part}_{mat}'] = still.sum()
        elif part in ('Body', 'Near'): lost[:] = True
        keep.append((UNDER[part == 'Near'], mat, t, lost, base // 3)); base += n * 3
    print('of nobody:', {k: int(n) for k, n in odd.items() if n})
    ask = np.concatenate([np.flatnonzero(k) + at_ for *_, k, at_ in keep]); sees = bake.shows(np.concatenate(V), np.concatenate(F), light.eyes(), ask.tolist()); under = {}
    for part, mat, t, k, at_ in keep:
        k = k & sees[at_:at_ + len(k)]
        if k.any(): under.setdefault((part, mat), []).append(only(t, k))
    made += [mesh(f'{part}_{mat}', both(some)) for (part, mat), some in under.items()]; print(f'{len(ask)} triangles of the room itself were hidden, {sum(len(t["v"]) for some in under.values() for t in some)} of them behind these, {time.time() - t0:.0f}s', flush=True)
    made += [mesh(f'{part}_{mat}', only(pool[(part, mat)], free[(part, mat)])) for part, mat in pool if free[(part, mat)].any()]
    for o in made: o.parent = root
    kit.export('Room', [root] + sorted(made + rest, key=lambda o: o.name)); open(os.path.join(OUT, 'Props.txt'), 'w').write('\n'.join(lines) + '\n')
    print('Room.fbx', os.path.getsize(path) >> 10, f'KB, {time.time() - t0:.0f}s')


def light():
    """What's behind each of them, and in its shadow, as light as what's round it: that's what it looks like once somebody has moved the thing away. -> Bare.png, by the same coordinates as Lamps.png
    (the lamps in red, what's always on in green, the big TV in blue), and the Under parts, which have no place in there, carry how light they are in their second coordinates."""
    import light
    from PIL import Image
    from scipy.spatial import cKDTree
    t0 = time.time(); kit.clear(); bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, 'Room.fbx')); root = bpy.data.objects['Room']; dice = np.random.default_rng(3); size = 1024; boxes = []
    game = lambda a: np.stack([-a[:, 0], a[:, 2], -a[:, 1]], 1)
    for line in open(os.path.join(OUT, 'Props.txt')):
        part = [q.strip() for q in line.split('|')]; at_, mid, half = (np.array([float(q) for q in p.split()]) for p in part[2:5]); boxes.append((part[0], at_, mid, half))
    def close(P, but):
        """How far each place is from the nearest of the boxes, counted in how far that one's shadow gets: Close() in Den.cginc."""
        out = np.full(len(P), 9.0)
        for name, at_, mid, half in boxes:
            if name == but: continue
            s, c = math.sin(math.radians(at_[3])), math.cos(math.radians(at_[3])); d = P - at_[:3]; d = np.stack([d[:, 0] * c - d[:, 2] * s, d[:, 1], d[:, 0] * s + d[:, 2] * c], 1) - mid; out = np.minimum(out, np.linalg.norm(np.maximum(np.abs(d) - half, 0), axis=1) / (0.10 + 0.24 * min(half[1], 1)))
        return out
    baked = [np.asarray(Image.open(os.path.join(OUT, n + '.png')), np.float32)[::-1] / 255 for n in ('Lamps', 'Night', 'Extra')]
    def seen(U):
        out = []
        for m in baked: h, w = m.shape[:2]; out.append(m[np.clip((U[:, 1] * h).astype(int), 0, h - 1), np.clip((U[:, 0] * w).astype(int), 0, w - 1)] ** 2 * light.TOP)
        return np.stack([out[0].mean(1), out[1].mean(1), out[2][:, 0]], 1)
    # Places that are close together, face the same way, lie in the same plane and are made of the same stuff are lit alike.
    kinds = sorted({o.name.rsplit('_', 1)[1] for o in root.children}); alike = lambda P, N, mat: np.concatenate([P, N * 0.8, (P * N).sum(1, keepdims=True) * 4, np.broadcast_to(np.reshape(mat, (-1, 1)) * 3, (len(P), 1))], 1)
    spots, lit, wanted, under = [], [], [], []
    for o in [o for o in root.children if o.type == 'MESH']:
        part, mat = o.name.rsplit('_', 1)
        if part in UNDER: under.append(o); continue
        if part not in ('Body', 'Near') and part not in [b[0] for b in boxes] or mat in ('Glow', 'Shade', 'Screen'): continue
        t = triangles(o); a, uv, n = t['v'], t['light'], facing(t); room_ = np.linalg.norm(np.cross(a[:, 1] - a[:, 0], a[:, 2] - a[:, 0]), axis=1) / 2; u, v = uv[:, 1] - uv[:, 0], uv[:, 2] - uv[:, 0]; there = np.abs(u[:, 0] * v[:, 1] - u[:, 1] * v[:, 0]) / 2 * size * size
        for each, more in ((dice.poisson(room_ * 1200), 1), (np.minimum(dice.poisson(there * 5 + 4), 4000000), 0)):
            which = np.repeat(np.arange(len(a)), each); k = dice.dirichlet((1, 1, 1), len(which)).astype(np.float32)[:, :, None]; P, N, U = game((a[which] * k).sum(1)), game(n[which]), (uv[which] * k).sum(1); far = close(P, part)
            if more: k = far > 1.1; spots.append(alike(P[k], N[k], kinds.index(mat))); lit.append(seen(U[k]))
            else: k = far < 1; wanted.append((P[k], N[k], U[k], np.full(k.sum(), kinds.index(mat)), room_[which][k]))
    # Those within a hand's breadth count as one, and one that's far darker than those round it is under or behind something else.
    spots, lit = np.concatenate(spots), np.concatenate(lit); _, which, n = np.unique((spots / 0.12).round().astype(int), axis=0, return_inverse=True, return_counts=True); which = which.ravel(); few = lambda a: np.stack([np.bincount(which, a[:, i]) / n for i in range(a.shape[1])], 1); spots, lit = few(spots), few(lit)
    _, near = cKDTree(spots).query(spots, k=16, workers=-1); k = (lit[:, 0] > np.median(lit[near, 0], 1) * 0.6) & (n > 4); spots, lit = spots[k], lit[k]; tree = cKDTree(spots); print(len(lit), f'places that nothing keeps the light off, {time.time() - t0:.0f}s', flush=True)
    anywhere = cKDTree(spots[:, :3])
    def open_(P, N, mat):
        def mean(tree, at_): d, near = tree.query(at_, k=120, workers=-1); w = ((d[:, -1:] - d) / np.maximum(d, 0.05) / d[:, -1:]) ** 3 * (lit[near, 0] + 0.02); w /= np.maximum(w.sum(1, keepdims=True), 1e-9); return (lit[near] * w[:, :, None]).sum(1), d[:, :1]
        a, d = mean(tree, alike(P, N, mat)); k = np.clip((1.6 - d) / 0.4, 0, 1); return a * k + mean(anywhere, P)[0] * 0.6 * (1 - k)  # nothing is like the side of a groove
    P, N, U, mat, large = (np.concatenate(q) for q in zip(*wanted)); P, N, U, mat = (q[np.argsort(-large, kind='stable')] for q in (P, N, U, mat));  # a pixel that several share goes to the largest
    y, x = np.clip((U[:, 1] * size).astype(int), 0, size - 1), np.clip((U[:, 0] * size).astype(int), 0, size - 1); _, first, which = np.unique(y * size + x, return_index=True, return_inverse=True)
    got = open_(P[first], N[first], mat[first]); img = np.zeros((size, size, 3), np.float32); have = np.zeros((size, size), bool); img[y[first], x[first]] = got; have[y[first], x[first]] = True; print(len(first), f'pixels, {time.time() - t0:.0f}s', flush=True)
    for _ in range(6):  # a bit further than it goes, for whatever lies between two pixels
        more, n = np.zeros_like(img), np.zeros((size, size, 1), np.float32)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1): k = np.roll(have, (dy, dx), (0, 1)); more += np.roll(img, (dy, dx), (0, 1)) * k[..., None]; n += k[..., None]
        new = ~have & (n[..., 0] > 0); img[new] = (more / np.maximum(n, 1))[new]; have |= new
    Image.fromarray((np.clip(np.sqrt(img[::-1] / light.TOP), 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, 'Bare.png'), optimize=True)
    for o in under:
        bm = bmesh.new(); bm.from_mesh(o.data)
        for _ in range(6):
            long = [e for e in bm.edges if e.calc_length() > 0.2]
            if not long: break
            bmesh.ops.subdivide_edges(bm, edges=long, cuts=1); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 3])
        bm.to_mesh(o.data); bm.free(); t = triangles(o); a = t['v'].reshape(-1, 3); b = open_(game(a), game(np.repeat(facing(t), 3, 0)), kinds.index(o.name.rsplit('_', 1)[1])); o.data.uv_layers['Light'].data.foreach_set('uv', b[:, :2].astype(np.float32).ravel())
    kit.export('Room', [root] + sorted(root.children, key=lambda o: o.name)); print('Bare.png', os.path.getsize(os.path.join(OUT, 'Bare.png')) >> 10, f'KB, {time.time() - t0:.0f}s')


if __name__ == '__main__': light() if sys.argv[1:] == ['light'] else cut()
