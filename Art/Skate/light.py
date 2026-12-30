"""Lights a map once, in Blender, so that Unity only has to look it up: the one that SKATE_MAP names, see maps.py. In this order:

    python3 skies.py           the sky it stands under, if that isn't there yet
    python3 light.py build     everything that stands still, with its light-map coordinates  -> work/canal.blend, Canal.fbx, Places.txt
    python3 light.py air       the light a metre above the ice and the streets, all along     \\
    python3 light.py fields    the light on the first half                                      } side by side if you like
    python3 light.py town      the light on the second                                         /
    python3 light.py pack      -> Fields.png, Town.png, Air.png, all as sqrt(light / 4)

Air.png runs along the canal: u from S0 on, 2.5 texels a metre, v from bank to bank. Skate.cginc has the same numbers.
"""
import sys, time
from base import *
import bake  # Heist's
import canal

land = maps.land()

SIZE = 2048
S0, LONG, WIDE, FINE = -64.0, 1088.0, 28.8, 2.5
AIR = (int(LONG * FINE), int(WIDE * FINE))
BLEND = os.path.join(WORK, 'canal.blend')
DARK = ('Glow', 'Twig', 'Ice')        # not on the light maps
HALFWAY = 'S06'

_S = np.arange(S0 - 40, S0 + LONG + 60, 0.5)
_C = np.array([(-course(s)[0], -course(s)[1]) for s in _S])
_W = np.array([course(s)[2] for s in _S])


def where(p):
    """(s, x) of points here, the nearest there is."""
    out = np.empty((len(p), 2))
    for i in range(0, len(p), 4000):
        q = p[i:i + 4000, :2]
        d = ((q[:, None] - _C[None]) ** 2).sum(-1).argmin(1)
        off = q - _C[d]; w = _W[d]
        out[i:i + 4000, 0] = _S[d] - off[:, 0] * np.sin(w) - off[:, 1] * np.cos(w)
        out[i:i + 4000, 1] = -off[:, 0] * np.cos(w) + off[:, 1] * np.sin(w)
    return out


def air_uv(sx):
    return np.stack([(sx[:, 0] - S0) / LONG, np.clip(sx[:, 1] / WIDE + 0.5, 0.5 / AIR[1], 1 - 0.5 / AIR[1])], 1)


def grids(me):
    v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v)
    f = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', f)
    return v.reshape(-1, 3), f.reshape(-1, 3)


def cull(objects):
    """Takes out every triangle that nobody on the ice can see, not even as a reflection."""
    from mathutils.bvhtree import BVHTree
    got = [grids(o.data) for o in objects]
    base = np.cumsum([0] + [len(v) for v, f in got])
    V, F = np.concatenate([v for v, f in got]), np.concatenate([f + b for (v, f), b in zip(got, base)])
    a, b, c = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]
    mid = (a + b + c) / 3
    n = np.cross(b - a, c - a); size = np.linalg.norm(n, axis=1); n /= np.maximum(size, 1e-12)[:, None]
    s = where(mid)[:, 0]
    r = np.random.default_rng(3)
    eyes = []  # places on the ice, or under it, around where the triangle is
    for ds in (-100, -60, -35, -22, -14, -8, -4, -1, 3, 8, 16, 34):
        for x, h in ((-3.5, 2.4), (3.5, 2.4), (0, -2.2)):
            q = np.clip(s + ds + r.uniform(-2, 2, len(s)), -40, 985)
            i = np.clip(((q - _S[0]) / 0.5).astype(int), 0, len(_S) - 1); w = _W[i]
            p = np.stack([_C[i, 0] - np.cos(w) * x, _C[i, 1] + np.sin(w) * x, np.full(len(s), float(h))], 1)
            eyes.append((p, ((p - mid) * n).sum(1) > 0.0005))
    keep = np.zeros(len(F), bool)
    facing = np.logical_or.reduce([e[1] for e in eyes])
    big = size > 1.2
    keep |= facing & big
    # What the light map hangs in the sky for the bake isn't in the way: bulbs, wires and twigs hide nothing.
    solid = np.concatenate([np.full(len(f), o.name.split('_')[-1] not in ('Glow', 'Twig')) for o, (v, f) in zip(objects, got)])
    tree = BVHTree.FromPolygons(V.tolist(), F[solid].tolist(), all_triangles=True)
    M = [Vector(x) for x in (mid + n * 0.004).tolist()]
    cast = tree.ray_cast
    for i in np.nonzero(facing & ~keep)[0]:
        m = M[i]
        for p, ok in eyes:
            if not ok[i]: continue
            d = Vector(p[i]) - m
            if cast(m, d, d.length)[0] is None: keep[i] = True; break
    i, out = 0, []
    for o in objects:
        me = o.data; k = keep[i:i + len(me.polygons)]; i += len(k)
        if not k.all():  # by itself: on top of what stays it would keep every light off that
            bm = bmesh.new(); bm.from_mesh(me)
            bmesh.ops.delete(bm, geom=[f for f, ok in zip(bm.faces, k) if ok], context='FACES')
            rest = bpy.data.meshes.new(me.name); bm.to_mesh(rest); bm.free()
            for x in me.materials: rest.materials.append(x)
            out.append((o.name, rest))
        bm = bmesh.new(); bm.from_mesh(me)
        gone = [f for f, ok in zip(bm.faces, k) if not ok]
        normals = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', normals)
        bmesh.ops.delete(bm, geom=gone, context='FACES')
        new = bpy.data.meshes.new(me.name); bm.to_mesh(new); bm.free()
        for x in me.materials: new.materials.append(x)
        new.normals_split_custom_set(normals.reshape(-1, 3, 3)[k].reshape(-1, 3))
        o.data = new
    return int((~keep).sum()), int(keep.sum()), out


def sizes(v, f):
    """How big each loose piece should be on the light map: the closer to the ice, the bigger."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    x = np.abs(where(v)[:, 1])
    lo, hi, near = np.full((count, 3), 1e9), np.full((count, 3), -1e9), np.full(count, 1e9)
    np.minimum.at(lo, which, v); np.maximum.at(hi, which, v); np.minimum.at(near, which, x)
    big = (hi - lo).max(1)
    k = np.interp(near, (6, 13, 30, 60), (1.0, 0.75, 0.35, 0.2))
    k[big < 0.6] *= 0.6
    k[lo[:, 2] > 5] *= 0.7
    k[big > 60] *= 0.8
    return k[which][:, None].astype(np.float32)


def chart(lit, size):
    """Lays everything out on one page. A house front goes in flat, with its windows, sills and stones as they stand before it."""
    import xatlas
    here = [(np.linalg.inv(np.array(place)), w, h) for place, w, h in canal.fronts if (canal.part(where(np.array(place)[None, :3, 3])[0, 0]) < HALFWAY) == (lit[0].name < HALFWAY)]
    got, rest, flat = [], [], []
    for o in lit:
        v, f = grids(o.data)
        mid = v[f].mean(1); which = np.full(len(f), -1)
        for i, (inv, w, h) in enumerate(here):
            q = mid @ inv[:3, :3].T + inv[:3, 3]
            which[(np.abs(q[:, 0]) < w / 2 + 0.12) & (q[:, 1] > -0.42) & (q[:, 1] < 0.40) & (q[:, 2] > -0.05)] = i
        got.append((v, f, which)); rest.append(np.nonzero(which < 0)[0])
    atlas = xatlas.Atlas(); order = []
    for n, (v, f, which) in enumerate(got):
        g = f[rest[n]]
        if not len(g): continue
        used, g2 = np.unique(g, return_inverse=True); g2 = g2.reshape(-1, 3)
        k = sizes(v[used], g2)
        # Bits smaller than a hand get next to nothing.
        atlas.add_mesh((v[used] * k).astype(np.float32), g2.astype(np.uint32)); order.append(n)
    for inv, w, h in here:
        q = np.array([(-w / 2 - 0.2, 0, -0.1), (w / 2 + 0.2, 0, -0.1), (w / 2 + 0.2, 0, h), (-w / 2 - 0.2, 0, h)], np.float32)
        atlas.add_mesh(q, np.array([(0, 1, 2), (0, 2, 3)], np.uint32))
    c, p = xatlas.ChartOptions(), xatlas.PackOptions()
    c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 6.0
    p.resolution, p.padding, p.bilinear, p.rotate_charts = size, 2, True, True
    lo, hi, p.texels_per_unit = 1.0, 60.0, 6.0
    for _ in range(7):
        atlas.generate(c, p)
        print(f'{p.texels_per_unit:.2f} texels a metre: {atlas.atlas_count} page(s), {atlas.chart_count} charts, {atlas.utilization:.0%} full', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if hi - lo < 0.3 or atlas.utilization > 0.8: break
        else:
            hi = p.texels_per_unit
            if hi - lo < 0.3: p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 60 else lo * 1.3
    out = [np.zeros((len(f), 3, 2), np.float32) for v, f, _ in got]
    for i, n in enumerate(order):
        _, idx, uv = atlas.get_mesh(i)
        out[n][rest[n]] = uv[idx]
    for j, (inv, w, h) in enumerate(here):
        back, idx, uv = atlas.get_mesh(len(order) + j)
        at_ = np.zeros((4, 2)); at_[back] = uv
        o, ex, ez = at_[0], (at_[1] - at_[0]) / (w + 0.4), (at_[3] - at_[0]) / (h + 0.1)
        for n, (v, f, which) in enumerate(got):
            t = np.nonzero(which == j)[0]
            if not len(t): continue
            q = v[f[t]] @ inv[:3, :3].T + inv[:3, 3]
            x, z = np.clip(q[..., 0] + w / 2 + 0.2, 0.05, w + 0.35), np.clip(q[..., 2] + 0.1, 0.05, h)
            out[n][t] = o + x[..., None] * ex + z[..., None] * ez
    for o, uv in zip(lit, out): o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv.reshape(-1))


def Ice():
    """The ice itself. Its texture coordinates are metres: across, and along."""
    out = []
    kit.MATERIALS['Ice'] = ('Smooth', 1.0, 0.95, 0.0)
    for i in range(int((canal.LAST - canal.FIRST) / canal.STRETCH + 0.999)):
        a = canal.FIRST + i * canal.STRETCH; b = min(a + canal.STRETCH, canal.LAST)
        if i == 0: a -= 40
        n = int(round(b - a)); xs = np.array((-5.3, -3.6, -1.8, 0, 1.8, 3.6, 5.3))
        ss = np.linspace(a, b, n + 1)
        v = [tuple(spot(s, x, 0)) for s in ss for x in xs]; sx = np.array([(s, x) for s in ss for x in xs])
        f = [(j * 7 + k, j * 7 + k + 1, (j + 1) * 7 + k + 1, (j + 1) * 7 + k) for j in range(n) for k in range(6)]
        me = bpy.data.meshes.new(f'S{i:02d}_Ice'); me.from_pydata(v, [], f); me.materials.append(kit.material('Ice'))
        li = np.array(f).ravel()
        me.uv_layers.new(name='UVMap').data.foreach_set('uv', sx[li][:, ::-1].astype(np.float32).ravel())
        me.uv_layers.new(name='Light').data.foreach_set('uv', air_uv(sx)[li].astype(np.float32).ravel())
        if me.polygons[0].normal.z < 0: me.flip_normals()
        o = bpy.data.objects.new(f'S{i:02d}_Ice', me); bpy.context.scene.collection.objects.link(o); out.append(o)
    return out


def build():
    t = time.time(); kit.clear()
    m = land.Make()
    open(os.path.join(OWN, 'Places.txt'), 'w').write(land.places())
    made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(m.bins.items())]
    for o in made:
        tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
    print(f'{sum(len(o.data.polygons) for o in made)} triangles, {time.time() - t:.0f}s', flush=True)
    # The town's own shadow has to stay right, so whatever gets thrown out still stands in the way of the light.
    gone, left, hidden = cull(made)
    print(f'{gone} out of sight, {left} left in {len(made)} meshes, {time.time() - t:.0f}s', flush=True)
    for o in list(made):
        if not len(o.data.polygons): made.remove(o); bpy.data.objects.remove(o)
    lit = [o for o in made if o.name.split('_')[-1] not in DARK]
    chart([o for o in lit if o.name < HALFWAY], SIZE); print(f'fields {time.time() - t:.0f}s', flush=True)
    chart([o for o in lit if o.name >= HALFWAY], SIZE); print(f'town {time.time() - t:.0f}s', flush=True)
    for o in made:
        if 'Light' not in o.data.uv_layers:
            v, f = grids(o.data)
            o.data.uv_layers.new(name='Light').data.foreach_set('uv', air_uv(where(v))[f.ravel()].astype(np.float32).ravel())
        o.data.uv_layers['UVMap'].active_render = True
    made += Ice()
    root = bpy.data.objects.new('Canal', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.OUT = OWN; kit.export('Canal', [root] + made)
    print('Canal.fbx', os.path.getsize(os.path.join(OWN, 'Canal.fbx')) >> 10, f'KB, {time.time() - t:.0f}s', flush=True)
    for name, me in hidden:  # stand-ins for the light only
        if name.split('_')[-1] in DARK: continue
        o = bpy.data.objects.new('Hidden_' + name, me); bpy.context.scene.collection.objects.link(o)
    sc = bpy.context.scene
    import json
    sc['lamps'] = json.dumps([[*p, k] for p, k in canal.lamps]); sc['bulbs'] = json.dumps([[*p, *rgb(c)] for p, c in canal.bulbs])
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)


def begin(samples):
    import json, look_sky
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    sc = bake.cycles(samples); sc.cycles.use_light_tree = True; sc.cycles.sample_clamp_indirect = 2.0; sc.cycles.diffuse_bounces = sc.cycles.max_bounces = 3
    look_sky.evening(sc, maps.LIGHT['dim'])
    def shine(p, watt, size, color):
        l = bpy.data.lights.new('L', 'POINT'); l.energy, l.shadow_soft_size, l.color = watt, size, color
        o = bpy.data.objects.new('L', l); o.location = p; sc.collection.objects.link(o)
    for x, y, z, k in json.loads(sc['lamps']): shine((x, y, z), maps.LIGHT['lamp'] * k, 0.16, (1, 0.58, 0.26))
    # Eight bulbs to a light: thousands of little ones would only make grain.
    bulbs = json.loads(sc['bulbs']); i = 0
    while i < len(bulbs):
        j = i + 1
        while j < len(bulbs) and j - i < 8 and math.dist(bulbs[j][:3], bulbs[i][:3]) < 3: j += 1
        g = np.array(bulbs[i:j]); shine(g[:, :3].mean(0), maps.LIGHT['bulb'] * (j - i), 0.35, tuple(g[:, 3:].mean(0) ** 1.6)); i = j
    for o in bpy.data.objects:
        n = o.name.split('.')[0]
        if n.endswith('_Glow') or n.endswith('_Ice') or n.endswith('_Twig'): o.hide_render = True
    # Everything dull; only windows shine.
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']:
            for name in ('Metallic', 'Specular IOR Level') + (() if m.name == 'Panes' else ('Emission Strength',)):
                for k in list(b.inputs[name].links): m.node_tree.links.remove(k)
                b.inputs[name].default_value = 0
    return sc


def onto(objs, im):
    for o in objs:
        for m in o.data.materials:
            nt = m.node_tree; n = nt.nodes.get('onto') or nt.nodes.new('ShaderNodeTexImage')
            n.name, n.image = 'onto', im; nt.nodes.active = n
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True); o.data.uv_layers.active = o.data.uv_layers['Light']
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
    return bake.pixels(im)


def picture(w, h):
    im = bpy.data.images.new('bake', w, h, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'
    return im


def air(samples=256):
    t = time.time(); sc = begin(samples)
    v, f, uv = [], [], []
    ss = np.linspace(S0, S0 + LONG, int(LONG) + 1); xs = np.linspace(-WIDE / 2, WIDE / 2, 25)
    for s in ss:
        for x in xs:
            up = land.up(s)
            v.append(tuple(spot(s, x, 0.9 + (up if abs(x) > 5.4 else 0)))); uv.append(((s - S0) / LONG, x / WIDE + 0.5))
    k = len(xs)
    f = [(i * k + j, i * k + j + 1, (i + 1) * k + j + 1, (i + 1) * k + j) for i in range(len(ss) - 1) for j in range(k - 1)]
    me = bpy.data.meshes.new('air'); me.from_pydata(v, [], f)
    me.uv_layers.new(name='Light').data.foreach_set('uv', np.array(uv)[np.array(f).ravel()].astype(np.float32).ravel())
    if me.polygons[0].normal.z < 0: me.flip_normals()
    o = bpy.data.objects.new('air', me); sc.collection.objects.link(o)
    mat = bpy.data.materials.new('air'); mat.use_nodes = True; me.materials.append(mat)
    for n in ('visible_diffuse', 'visible_glossy', 'visible_transmission', 'visible_shadow', 'visible_volume_scatter'): setattr(o, n, False)
    np.savez_compressed(os.path.join(WORK, 'air.npz'), a=onto([o], picture(*AIR)).astype(np.float16))
    print(f'air {time.time() - t:.0f}s', flush=True)


def still(which, samples):
    t = time.time(); begin(samples)
    lit = [o for o in bpy.data.objects if o.type == 'MESH' and o.name[0] == 'S' and o.name.split('_')[-1] not in DARK and (o.name < HALFWAY) == (which == 'fields')]
    # As one mesh: Blender goes over the whole picture once for every object.
    bpy.ops.object.select_all(action='DESELECT')
    for o in lit: o.select_set(True)
    bpy.context.view_layer.objects.active = lit[0]; bpy.ops.object.join(); lit = lit[:1]
    # A window, a pillar and the wall behind them share a spot on a house front's piece of the map, and the last one keeps it: so what stands out furthest comes last.
    me = lit[0].data; v, f = grids(me); a, b, c = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]
    n = np.cross(b - a, c - a); out = (a * n).sum(1) / np.maximum(np.linalg.norm(n, axis=1), 1e-9)
    bm = bmesh.new(); bm.from_mesh(me); bm.faces.sort(key=lambda x: out[x.index]); bm.to_mesh(me); bm.free()
    np.savez_compressed(os.path.join(WORK, which + '.npz'), a=onto(lit, picture(SIZE, SIZE)).astype(np.float16))
    print(f'{which} {time.time() - t:.0f}s', flush=True)


def fields(samples=48): still('fields', samples)
def town(samples=48): still('town', samples)


def pack():
    from PIL import Image
    from scipy import ndimage
    code = lambda a: np.sqrt(np.clip(a / TOP, 0, 1))

    def save(name, a):
        a = np.clip(a[::-1], 0, 1) * 255 + np.random.default_rng(1).random(a.shape[:2] + (1,))
        Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), 'RGB').save(os.path.join(OWN, name + '.png'), optimize=True)
        print(name, os.path.getsize(os.path.join(OWN, name + '.png')) >> 10, 'KB', flush=True)
    read = lambda n: np.load(os.path.join(WORK, n + '.npz'))['a'].astype(np.float32)
    for n in ('fields', 'town'):
        if not os.path.exists(os.path.join(WORK, n + '.npz')): continue
        raw = read(n); cover = raw[..., 3] > 0.5; raw = raw[..., :3]
        # How bright and what colour apart: cleaned one colour at a time, the snow round the lamps would come out in rainbow patches.
        bright = raw @ np.array((0.30, 0.55, 0.15), np.float32)
        calm = bake.quiet(bright, cover)
        raw *= (calm / np.maximum(bright, 1e-5))[..., None]
        blur = lambda a: ndimage.gaussian_filter(np.where(cover, a, 0), 4.5)
        tint = np.stack([blur(raw[..., i]) for i in range(3)], -1) / np.maximum(blur(calm), 1e-5)[..., None]
        lit = bake.denoise(calm, cover)[..., None] * tint
        print('cover', cover.mean().round(2), 'mean light', raw[cover].mean(0).round(3), '99%', np.percentile(raw[cover], 99, 0).round(2))
        save(n.capitalize(), bake.spread(code(lit), cover))
    a = read('air')[..., :3]
    a = np.stack([ndimage.gaussian_filter(ndimage.median_filter(a[..., i], 3), 0.8, mode='nearest') for i in range(3)], -1)
    print('air', a.mean((0, 1)).round(3), a.max().round(2))
    save('Air', code(a))


if __name__ == '__main__':
    dict(build=build, air=air, fields=fields, town=town, pack=pack)[sys.argv[1]](*[int(a) for a in sys.argv[2:]])
