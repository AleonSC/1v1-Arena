"""Lights the house once, or the map in BUZZ_MAP, in Blender, so that Unity only has to look it up:

    python3 light.py build     everything that stands still, with its light-map coordinates  -> work/house.blend, House.fbx, Seen.txt
    python3 light.py page 0    one light map (0 to 3), lamps and fairy lights apart from the fire and the candles
    python3 light.py air       the light from six sides all along the course, and along the railway
    python3 light.py shine     what there is to see from twelve places, for whatever is shiny
    python3 light.py pack      (or pack 0, pack 1, pack 2, pack 3 and pack air, side by side)
                               -> Light0.png to Light3.png, Air.png, Shine.png: colours as sqrt(light / 4), alpha: how much of it flickers
"""
import json, subprocess, sys, time
from base import *
import base, bake, house
from scipy.spatial import cKDTree

SIZE, BLEND = 2048, os.path.join(WORK, 'house.blend')
PAGE = {'Living': 0, 'Couch': 0, 'Cat': 0, 'Rug': 0, 'Presents': 1, 'Tunnel': 1, 'Clock': 1, 'Mantel': 1, 'Doll': 1, 'Kitchen': 2, 'Ginger': 2, 'Wall': 3, 'Cupboard': 3, 'Duct': 3, 'Tree': 3}
DARK = ('Glow', 'Glass', 'Twig', 'Fluff', 'Mist')   # not on the light maps
AIR, RAIL = 1024, 64                                # columns along the course, and along the railway
PLACES = ('Presents 6', 'Tunnel 4', 'Couch 10', 'Clock 14', 'Heights 18', 'Mantel 10', 'Dollhouse 9', 'Wall 10', 'Cupboard 7', 'Counter 16', 'Duct 14', 'Tree 16')
here = importlib.import_module(MAP.lower()) if MAP else None   # another map says all this itself, and how its sun, sky and moon are
if MAP: PAGE, PLACES = here.PAGE, here.PLACES
PAGES, DAY = max(PAGE.values()) + 1, getattr(here, 'DAY', False)
_way = np.array([AROUND @ Vector(p) for p in LINE]); _tree = cKDTree(_way)


def grids(me):
    v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v)
    f = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', f)
    return v.reshape(-1, 3), f.reshape(-1, 3)


# ---------------------------------------------------------------- what can be seen at all

def sight():
    """One quarter of the triangles: which of them can anyone on the course see? And what do they see from where?"""
    from mathutils.bvhtree import BVHTree
    k = int(sys.argv[2]); z = np.load(os.path.join(WORK, 'sight.npz')); V, F, solid, part = z['V'], z['F'], z['solid'], z['part']
    tree = BVHTree.FromPolygons(V.tolist(), F[solid].tolist(), all_triangles=True); cast = tree.ray_cast; owner = part[solid]
    mine = np.arange(len(F))[k::4]; T = V[F[mine]]; mid = T.mean(1); n = np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]); size = np.linalg.norm(n, axis=1); n /= np.maximum(size, 1e-12)[:, None]
    r = np.random.default_rng(k); keep = size > 1.5; L = len(_way)
    d, close = _tree.query(mid); eyes = [(close + o) % L for o in (0, -4, 6, -12, 14, -24, 28, -40, 48, -64, 80, -100, 120)] + [r.integers(0, L, len(mine)) for _ in range(26)]
    P = [_way[e] + r.uniform(-0.55, 0.55, (len(mine), 3)) for e in eyes]; side = [((p - mid) * n).sum(1) for p in P]
    keep &= np.logical_or.reduce([s > 0.0005 for s in side])
    # Its middle, and near its corners: something may stand in front of only a part of it. From behind, too: an open shell has an
    # inside, and whatever is closed is in its own way there.
    spots_ = [mid] + [mid * 0.25 + T[:, c] * 0.75 for c in range(3)]
    def seen_(i):
        for at_ in spots_:
            for p, s in zip(P, side):
                if abs(s[i]) < 0.0005: continue
                m = Vector(at_[i] + n[i] * (0.004 if s[i] > 0 else -0.004)); w = Vector(p[i]) - m
                if cast(m, w, w.length)[0] is None: return True
        return False
    for i in np.nonzero(~keep)[0]: keep[i] = seen_(i)
    # Which parts are in sight from each area: rays every which way from every unit of the course.
    seen = np.zeros((len(AREAS), part.max() + 1), np.int64)
    for i in range(k, L, 8):
        for j in range(150):
            w = r.normal(0, 1, 3); h = cast(Vector(_way[i]), Vector(w))
            if h[0] is not None: seen[WHERE[i], owner[h[2]]] += 1
    np.savez(os.path.join(WORK, f'sight_{k}.npz'), keep=keep, seen=seen)


def cull(objects):
    got = [grids(o.data) for o in objects]; off = np.cumsum([0] + [len(v) for v, f in got]); parts = sorted({o.name.split('_')[0] for o in objects})
    V, F = np.concatenate([v for v, f in got]), np.concatenate([f + b for (v, f), b in zip(got, off)])
    solid = np.concatenate([np.full(len(f), o.name.split('_')[-1] not in DARK + ('Pile',)) for o, (v, f) in zip(objects, got)]); part = np.concatenate([np.full(len(f), parts.index(o.name.split('_')[0])) for o, (v, f) in zip(objects, got)])
    np.savez(os.path.join(WORK, 'sight.npz'), V=V, F=F, solid=solid, part=part)
    if any([p.wait() for p in [subprocess.Popen([sys.executable, __file__, 'sight', str(k)], cwd=HERE) for k in range(4)]]): sys.exit('went wrong')
    keep = np.zeros(len(F), bool); seen = 0
    for k in range(4): z = np.load(os.path.join(WORK, f'sight_{k}.npz')); keep[k::4] = z['keep']; seen = seen + z['seen']
    # Leaves, bulbs and the pile: two-sided or tiny, all of them stay.
    keep |= np.concatenate([np.full(len(f), o.name.split('_')[-1] in ('Twig', 'Fluff', 'Pile', 'Glass')) for o, (v, f) in zip(objects, got)])
    with open(os.path.join(OWN, 'Seen.txt'), 'w') as f:
        for i, a in enumerate(AREAS): f.write(a + ' ' + ' '.join(p for j, p in enumerate(parts) if seen[i, j] > 1 or p == 'Sky') + '\n')
    with open(os.path.join(OWN, 'Pages.txt'), 'w') as f: f.writelines(f'{p} {k}\n' for p, k in PAGE.items())
    with open(os.path.join(OWN, 'Places.txt'), 'w') as f: f.writelines(p + '\n' for p in PLACES)
    i = 0
    for o in objects:
        me = o.data; k = keep[i:i + len(me.polygons)]; i += len(k)
        if k.all(): continue
        bm = bmesh.new(); bm.from_mesh(me); gone = [f for f, ok in zip(bm.faces, k) if not ok]
        normals = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', normals); bmesh.ops.delete(bm, geom=gone, context='FACES')
        new = bpy.data.meshes.new(me.name); bm.to_mesh(new); bm.free()
        for x in me.materials: new.materials.append(x)
        new.normals_split_custom_set(normals.reshape(-1, 3, 3)[k].reshape(-1, 3)); o.data = new
    return int((~keep).sum()), int(keep.sum())


# ---------------------------------------------------------------- laying it out

def sizes(v, f):
    """How big each loose piece should be on the light map: the closer to where they fly, the bigger."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]]); count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    x = _tree.query(v)[0]; c = _tree.query(v[f].mean(1))[0]; near_, lo, hi = np.full(count, 1e9), np.full((count, 3), 1e9), np.full((count, 3), -1e9)
    np.minimum.at(near_, which, x); np.minimum.at(near_, which[f[:, 0]], c); np.minimum.at(lo, which, v); np.maximum.at(hi, which, v); big = (hi - lo).max(1)
    k = np.interp(near_, (1, 3, 7, 14, 30), (1.0, 0.75, 0.42, 0.24, 0.14)); k[big < 0.35] *= 0.45; k[(big >= 0.35) & (big < 0.9)] *= 0.7; k[big > 25] = np.maximum(k[big > 25] * 0.7, 0.30)
    return k[which][:, None].astype(np.float32)


def chart(lit, page):
    import xatlas
    t = time.time(); atlas = xatlas.Atlas(); got = [grids(o.data) for o in lit]
    for v, f in got: atlas.add_mesh((v * sizes(v, f)).astype(np.float32), f.astype(np.uint32))
    c, p = xatlas.ChartOptions(), xatlas.PackOptions(); c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.2, 8.0
    p.resolution, p.padding, p.bilinear, p.rotate_charts, p.texels_per_unit = SIZE, 2, True, True, 16.0; lo, hi = 0.5, 200.0
    for _ in range(9):
        atlas.generate(c, p); print(f'page {page}: {p.texels_per_unit:.2f} texels a unit, {atlas.atlas_count} page(s), {atlas.chart_count} charts, {atlas.utilization:.0%} full {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if hi / lo < 1.05: break
            p.texels_per_unit = math.sqrt(lo * hi) if hi < 200 else lo * 1.35
        else:
            hi = p.texels_per_unit
            if hi / lo < 1.05: p.texels_per_unit = lo; atlas.generate(c, p); break
            p.texels_per_unit = math.sqrt(lo * hi) if lo > 0.5 else hi / 1.35
    np.savez(os.path.join(WORK, f'chart_{page}.npz'), **{o: atlas.get_mesh(i)[2][atlas.get_mesh(i)[1]].astype(np.float32) for i, o in enumerate(n.name for n in lit)})


def charts():
    """Run once for each page, side by side."""
    page = int(sys.argv[2]); bpy.ops.wm.open_mainfile(filepath=os.path.join(WORK, 'cut.blend'))
    chart([o for o in sorted(bpy.data.objects, key=lambda o: o.name) if lights(o) and PAGE[o.name.split('_')[0]] == page], page)


def sunlit(made):
    """Leaves have no light map: what of them the sun can't see is painted darker instead."""
    from mathutils.bvhtree import BVHTree
    v, f, n = [], [], 0
    for o in made:
        if o.name.split('_')[-1] in ('Glow', 'Glass', 'Mist', 'Fluff'): continue
        a, b = grids(o.data)
        if o.name.endswith('_Twig'): b = b[::3]   # they let some through
        v.append(a); f.append(b + n); n += len(a)
    cast = BVHTree.FromPolygons(np.concatenate(v).tolist(), np.concatenate(f).tolist(), all_triangles=True).ray_cast; to = (AROUND.to_3x3() @ Vector(here.SUN)).normalized()
    for o in made:
        if not o.name.endswith('_Twig'): continue
        a, b = grids(o.data); mid = a[b].mean(1); c = np.empty(len(o.data.loops) * 4, np.float32); ca = o.data.color_attributes['Col'].data; ca.foreach_get('color_srgb', c); c = c.reshape(-1, 3, 4)
        dark = np.array([cast(Vector(p) + to * 0.25, to)[0] is not None for p in mid]); c[dark, :, :3] *= np.array(here.SHADE, np.float32); ca.foreach_set('color_srgb', c.ravel()); print(o.name, f'{dark.mean():.0%} in the shade', flush=True)


def lights(o): return o.type == 'MESH' and '_' in o.name and not o.name.startswith('Whole_') and o.name.split('_')[-1] not in DARK + ('Pile',)


def build():
    t = time.time(); kit.clear(); m = house.build(); print(f'{m.faces()} triangles {time.time() - t:.0f}s', flush=True)
    made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(m.bins.items())]
    for o in made: tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made: me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
    whole = [(o.name, o.data.copy()) for o in made if o.name.split('_')[-1] not in ('Glow', 'Glass', 'Mist', 'Twig', 'Fluff', 'Pile')]   # what's out of sight still stands in the light's way
    gone, left = cull(made); print(f'{gone} out of sight, {left} left in {len(made)} meshes, {time.time() - t:.0f}s', flush=True)
    for o in list(made):
        if not len(o.data.polygons): made.remove(o); bpy.data.objects.remove(o)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, 'cut.blend'))
    if any([p.wait() for p in [subprocess.Popen([sys.executable, __file__, 'charts', str(k)], cwd=HERE) for k in range(PAGES)]]): sys.exit('went wrong')
    for k in range(PAGES):
        for n, uv in np.load(os.path.join(WORK, f'chart_{k}.npz')).items(): bpy.data.objects[n].data.uv_layers.new(name='Light').data.foreach_set('uv', uv.reshape(-1))
    for o in made:
        me = o.data
        if 'Light' not in me.uv_layers:  # by the air instead: which column of Air.png is nearest
            v, f = grids(me); i = _tree.query(v)[1]; u = (i / len(_way) * AIR + 0.5) / (AIR + RAIL); uv = np.stack([u, np.zeros(len(u))], 1)
            if o.name == 'Rug_Pile': uv = np.empty(len(me.loops) * 2, np.float32); me.uv_layers['UVMap'].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
            else: uv = uv[f.ravel()]
            me.uv_layers.new(name='Light').data.foreach_set('uv', uv.astype(np.float32).ravel())
        me.uv_layers['UVMap'].active_render = True
    if DAY: sunlit(made)
    root = bpy.data.objects.new(MAP or 'House', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export(MAP or 'House', [root] + made); print((MAP or 'House') + '.fbx', os.path.getsize(os.path.join(OWN, (MAP or 'House') + '.fbx')) >> 10, f'KB, {time.time() - t:.0f}s', flush=True)
    for name, me in whole: o = bpy.data.objects.new('Whole_' + name, me); bpy.context.scene.collection.objects.link(o)
    sc = bpy.context.scene; sc['lamps'] = json.dumps(base.LAMPS); sc['bulbs'] = json.dumps(base.BULBS); json.dump(base.FLAMES, open(os.path.join(WORK, 'flames.json'), 'w'))
    with open(os.path.join(OWN, 'Flames.txt'), 'w') as f:   # Unity's axes
        for (x, y, z), h in base.FLAMES: f.write(f'{x:.3f} {z:.3f} {y:.3f} {h:.2f}\n')
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)


# ---------------------------------------------------------------- lighting it

def begin(samples, fire, dull=True):
    """fire: None everything, False all but the fire and candles, True only those."""
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    sc = bake.cycles(samples); sc.cycles.use_light_tree = True; sc.cycles.sample_clamp_indirect = 2.0; sc.cycles.diffuse_bounces = sc.cycles.max_bounces = 4
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1) if fire else (0.010, 0.016, 0.036, 1)
    def shine_(p, watt, size, color):
        l = bpy.data.lights.new('L', 'POINT'); l.energy, l.shadow_soft_size, l.color = watt, size, color
        o = bpy.data.objects.new('L', l); o.location = AROUND @ Vector(p); sc.collection.objects.link(o); o.visible_glossy = o.visible_camera = False
    for p, w, size, col, beat in json.loads(sc['lamps']):
        if fire is None or (beat == 1) == fire: shine_(p, w * 1.5, size, tuple(c ** 2.2 for c in col))
    if not fire:   # eight bulbs to a light
        bulbs = json.loads(sc['bulbs']); i = 0
        while i < len(bulbs):
            j = i + 1
            while j < len(bulbs) and j - i < 8 and math.dist(bulbs[j][0], bulbs[i][0]) < 2.5: j += 1
            g = bulbs[i:j]; shine_(np.mean([b[0] for b in g], 0), sum(260 * b[2] ** 2 for b in g), 0.25, tuple(np.mean([[c ** 2.2 for c in rgb(b[1])] for b in g], 0))); i = j
        if MAP: getattr(here, "sky", lambda *a: None)(sc, fire)
        for x, z in () if MAP else ((15.2, 15), (34, 14)):   # the moon at the windows
            l = bpy.data.lights.new('Moon', 'AREA'); l.shape, l.size, l.size_y, l.energy, l.color = 'RECTANGLE', 11, 12, 260, (0.45, 0.62, 1.0); o = bpy.data.objects.new('Moon', l); o.location = AROUND @ Vector((x, 41.0, z)); o.rotation_euler = (math.radians(68), 0, 0); sc.collection.objects.link(o); o.visible_camera = o.visible_glossy = False
    for o in bpy.data.objects:
        n = o.name.split('.')[0]; mat = n.split('_')[-1]
        if o.type != 'MESH': continue
        if n.startswith('Sky_'): o.hide_render = True   # the world is the sky
        elif n.startswith('Whole_'): o.hide_render = not dull
        elif dull and mat in ('Glow', 'Glass', 'Fluff', 'Pile', 'Mist'): o.hide_render = True
        elif dull and mat == 'Twig': o.visible_shadow = True; o.hide_render = False
        elif dull:
            for k in ('visible_diffuse', 'visible_glossy', 'visible_transmission', 'visible_shadow', 'visible_volume_scatter'): setattr(o, k, False)
    if dull:
        for m in bpy.data.materials:
            if not m.use_nodes: continue
            for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']:
                for name in ('Metallic', 'Specular IOR Level', 'Emission Strength'):
                    for k in list(b.inputs[name].links): m.node_tree.links.remove(k)
                    b.inputs[name].default_value = 0
    return sc


def onto(objs, im):
    for o in objs:
        for m in o.data.materials:
            nt = m.node_tree; n = nt.nodes.get('onto') or nt.nodes.new('ShaderNodeTexImage'); n.name, n.image = 'onto', im; nt.nodes.active = n
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True); o.data.uv_layers.active = o.data.uv_layers['Light']
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
    return bake.pixels(im)


def picture(w, h):
    im = bpy.data.images.new('bake', w, h, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'; return im


def rug():
    """The rug as one flat sheet, on a page of its own corner: its pile takes the light from there."""
    from living import RUG
    x0, x1, y0, y1 = RUG; me = bpy.data.meshes.new('rug'); me.from_pydata([tuple(AROUND @ Vector(p)) for p in ((x0, y0, 0.32), (x1, y0, 0.32), (x1, y1, 0.32), (x0, y1, 0.32))], [], [(0, 1, 2, 3)]); me.uv_layers.new(name='Light').data.foreach_set('uv', np.array([0, 0, 1, 0, 1, 1, 0, 1], np.float32))
    return me


def loose(name, me, sc):
    o = bpy.data.objects.new(name, me); sc.collection.objects.link(o); mat = bpy.data.materials.new(name); mat.use_nodes = True; me.materials.append(mat)
    for n in ('visible_diffuse', 'visible_glossy', 'visible_transmission', 'visible_shadow', 'visible_volume_scatter'): setattr(o, n, False)
    return o


def flickers(): return not MAP or any(l[4] == 1 for l in json.loads(bpy.context.scene['lamps']))


def page(k, samples=40):
    for fire in (False, True):
        t = time.time(); size = SIZE // 2 if fire else SIZE; sc = begin(samples if not fire else samples * 2 // 3, fire); dead = fire and not flickers(); lit = [o for o in bpy.data.objects if lights(o) and PAGE[o.name.split('_')[0]] == k]
        bpy.ops.object.select_all(action='DESELECT')
        for o in lit: o.select_set(True)
        bpy.context.view_layer.objects.active = lit[0]; bpy.ops.object.join(); lit = lit[:1]
        me = lit[0].data; co, no = np.empty(len(me.vertices) * 3, np.float32), np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co); me.vertices.foreach_get('normal', no)
        me.vertices.foreach_set('co', co + no * 0.008); me.update()   # just clear of its own copy among the Whole_ ones, or that would shade it
        np.savez_compressed(os.path.join(WORK, f'page_{k}_{int(fire)}.npz'), a=(np.dstack([np.zeros((size, size, 3)), np.ones((size, size))]) if dead else onto(lit, picture(size, size))).astype(np.float16)); print(f'page {k} fire {fire} {time.time() - t:.0f}s', flush=True)


def spots():
    """The places Air.png knows, in the house's axes: along the course, then round the railway from its south-east corner."""
    out = [spot(i / AIR * LENGTH)[0] for i in range(AIR)]
    if MAP: return out + out[:RAIL]
    w, e, a, b = 14.0, 38.0, 20.0, 26.0; r = (b - a) / 2; whole = 2 * (e - w) + 2 * math.pi * r
    for i in range(RAIL):
        s = i / RAIL * whole
        if s < e - w: p = (e - s, a)
        elif s < e - w + math.pi * r: q = (s - (e - w)) / r; p = (w - math.sin(q) * r, a + r - math.cos(q) * r)
        elif s < 2 * (e - w) + math.pi * r: p = (w + s - (e - w) - math.pi * r, b)
        else: q = (s - 2 * (e - w) - math.pi * r) / r; p = (e + math.sin(q) * r, a + r + math.cos(q) * r)
        out.append(Vector((*p, 0.95)))
    return out


def air(samples=160):
    for fire in (False, True):
        t = time.time(); sc = begin(samples, fire); v, f, uv = [], [], []; way = spots(); n = len(way); e = 0.02
        for i, p in enumerate(way):
            for k, d in enumerate(((1, 0, 0), (-1, 0, 0), (0, 0, 1), (0, 0, -1), (0, 1, 0), (0, -1, 0))):   # Unity's +x, -x, +y, -y, +z, -z
                d = Vector(d); a = d.orthogonal().normalized(); b = d.cross(a); c = p + d * 0.05; j = len(v); v += [tuple(AROUND @ (c + a * s * e + b * u * e)) for s, u in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; f.append((j, j + 1, j + 2, j + 3))
                uv += [(i / n, k / 6), ((i + 1) / n, k / 6), ((i + 1) / n, (k + 1) / 6), (i / n, (k + 1) / 6)]
        me = bpy.data.meshes.new('air'); me.from_pydata(v, [], f); me.uv_layers.new(name='Light').data.foreach_set('uv', np.array(uv, np.float32).ravel())
        np.savez_compressed(os.path.join(WORK, f'air_{int(fire)}.npz'), a=onto([loose('air', me, sc)], picture(n, 6)).astype(np.float16))
        if MAP: print(f'air, fire {fire} {time.time() - t:.0f}s', flush=True); continue
        np.savez_compressed(os.path.join(WORK, f'rug_{int(fire)}.npz'), a=onto([loose('rug', rug(), sc)], picture(256, 154)).astype(np.float16)); print(f'air and rug, fire {fire} {time.time() - t:.0f}s', flush=True)


def shine(samples=24):
    """Twelve looks all round, 512 x 256 each. In Unity's directions: u from -z over +x, v from below."""
    t = time.time(); sc = begin(samples, None, dull=False); sc.render.engine = 'CYCLES'; sc.cycles.use_denoising = True; sc.render.film_transparent = False; sc.cycles.transparent_max_bounces = 16; sc.cycles.max_bounces = 5
    sc.render.image_settings.file_format, sc.render.image_settings.color_depth = 'OPEN_EXR', '16'; sc.view_settings.view_transform = 'Raw'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = 512, 256, 100
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.type = 'PANO'; cam.data.panorama_type = 'EQUIRECTANGULAR'; cam.data.clip_start = 0.05
    cam.rotation_euler = (math.radians(90), 0, math.radians(180))   # looks north, which is Unity's +z
    for i, q in enumerate(PLACES):
        a, into = q.split(); cam.location = AROUND @ spot(start(a) + float(into))[0]; sc.render.filepath = os.path.join(WORK, f'shine_{i}.exr'); bpy.ops.render.render(write_still=True)
    print(f'shine {time.time() - t:.0f}s', flush=True)


# ---------------------------------------------------------------- packing it

TOP = 4.0


def lift(a):
    if MAP: return here.lift(a)
    """As if the eye had got used to the dark: whatever is dim comes up a lot, whatever is bright a little, and all of it loses some colour."""
    b = np.maximum(a @ np.array((0.30, 0.55, 0.15), np.float32), 1e-6)[..., None]; return (a * 0.68 + b * 0.32) * (1.9 * (b + 0.0015) ** 0.70 / b)


def pack():
    from PIL import Image
    from scipy import ndimage
    code = lambda a: np.sqrt(np.clip(a / TOP, 0, 1)); read = lambda n: np.load(os.path.join(WORK, n + '.npz'))['a'].astype(np.float32); W = np.array((0.30, 0.55, 0.15), np.float32)
    def save(name, a):
        a = np.clip(a[::-1], 0, 1) * 255 + np.random.default_rng(1).random(a.shape[:2] + (1,)); Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(os.path.join(OWN, name + '.png'), optimize=True); print(name, os.path.getsize(os.path.join(OWN, name + '.png')) >> 10, 'KB', flush=True)
    def clean(raw):
        """How bright and what colour apart: cleaned one colour at a time it would come out in rainbow patches."""
        cover = raw[..., 3] > 0.5; raw = raw[..., :3]; bright = raw @ W; calm = bake.quiet(bright, cover); raw = raw * (calm / np.maximum(bright, 1e-5))[..., None]
        blur = lambda a: ndimage.gaussian_filter(np.where(cover, a, 0), 3.0); tint = np.stack([blur(raw[..., i]) for i in range(3)], -1) / np.maximum(blur(calm), 1e-5)[..., None]
        return bake.denoise(even(calm, cover), cover)[..., None] * tint, cover
    def even(img, cover):
        """Where many lamps are half in the way, texels are either lit or not: evened out with those where it is about as bright all round."""
        if not MAP or not img.any(): return img
        v = np.log1p(img * 8).astype(np.float32); w = cover.astype(np.float32); mean = lambda a, r: ndimage.gaussian_filter(a * w, r) / np.maximum(ndimage.gaussian_filter(w, r), 1e-3); g = mean(v, 1.3); sum_, all_ = v * 0, v * 0
        for dy in range(-3, 4):
            for dx in range(-3, 4):
                if dx * dx + dy * dy > 10: continue
                roll = lambda a: np.roll(a, (dy, dx), (0, 1)); k = roll(w) * np.exp(-((roll(g) - g) / 0.16) ** 2 - (dx * dx + dy * dy) / 7.0); sum_ += roll(v) * k; all_ += k
        return np.where(cover, np.expm1(sum_ / np.maximum(all_, 1e-6)) / 8, img)
    def both(steady, fire):
        whole = steady + fire; share = (fire @ W) / np.maximum(whole @ W, 1e-5); return np.dstack([code(lift(whole)), np.clip(share, 0, 1)])
    for k in [int(a) for a in sys.argv[2:] if a != 'air'] if sys.argv[2:] else range(PAGES):
        if not os.path.exists(os.path.join(WORK, f'page_{k}_1.npz')): continue
        a, cover = clean(read(f'page_{k}_0')); b, thin = clean(read(f'page_{k}_1')); b = np.stack([bake.spread(b[..., i:i + 1].repeat(3, 2), thin)[..., 0] for i in range(3)], -1); b = np.stack([ndimage.zoom(b[..., i], 2, order=1) for i in range(3)], -1)
        out = both(a, b); print('page', k, 'cover', cover.mean().round(2), 'mean light', (a + b)[cover].mean(0).round(3), '99%', np.percentile((a + b)[cover], 99, 0).round(2), 'fire', out[..., 3][cover].mean().round(2))
        rgb_, fire_ = bake.spread(out[..., :3], cover), bake.spread(out[..., 3:].repeat(3, 2), cover)[..., :1]; save(f'Light{k}', np.dstack([rgb_, fire_]))
    if sys.argv[2:] and 'air' not in sys.argv: return
    if os.path.exists(os.path.join(WORK, 'air_1.npz')):
        soft = lambda a, s: np.stack([ndimage.gaussian_filter1d(ndimage.median_filter(a[..., i], (1, 3)), s, axis=1, mode='wrap') for i in range(3)], -1)
        def lane(a): return np.concatenate([soft(a[:, :AIR], 1.0), soft(a[:, AIR:], 0.7)], 1)
        a, b = lane(read('air_0')[..., :3]), lane(read('air_1')[..., :3]); print('air', (a + b).mean((0, 1)).round(3), (a + b).max().round(2)); save('Air', both(a, b))
        if not MAP: flat = lambda a: np.stack([ndimage.gaussian_filter(a[..., i], 1.2, mode='nearest') for i in range(3)], -1); save('RugLight', both(flat(read('rug_0')[..., :3]), flat(read('rug_1')[..., :3])))
    if os.path.exists(os.path.join(WORK, f'shine_{len(PLACES) - 1}.exr')):
        # Four across, three down; and every one three times: as it is, blurred, and blurred a lot.
        page_ = np.zeros((9 * 128, 4 * 256, 3), np.float32)
        for i in range(len(PLACES)):
            im = bpy.data.images.load(os.path.join(WORK, f'shine_{i}.exr')); a = np.array(im.pixels[:], np.float32).reshape(im.size[1], im.size[0], -1)[..., :3]; a = np.minimum(a, 12); a = a.reshape(128, 2, 256, 2, 3).mean((1, 3))
            for l, s in enumerate((0, 5, 18)):
                q = a if not s else np.stack([ndimage.gaussian_filter(a[..., c], s, mode=('nearest', 'wrap')) for c in range(3)], -1); y, x = (l * 3 + i // 4) * 128, i % 4 * 256; page_[y:y + 128, x:x + 256] = q
        save('Shine', code(lift(page_)))


if __name__ == '__main__':
    a = sys.argv[1]; (dict(build=build, sight=sight, charts=charts, air=air, shine=shine, pack=pack)[a]() if a != 'page' else page(int(sys.argv[2]), *[int(q) for q in sys.argv[3:]]))
