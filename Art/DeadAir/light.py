"""Builds the ship and lights it once, in Blender, so that Unity only has to mix the result. In this order:

    python3 light.py build     the ship with its light-map coordinates  -> work/ship.blend and Ship.fbx
    python3 light.py lamp      \\
    python3 light.py alarm      } one light set each (they can run side by side) -> work/
    python3 light.py glow      /
    python3 light.py pack      -> Light.png, Air.png, Rooms.png

The three pictures are like the museum's (../Heist/bake.py), with the lamps in red, the alarm in green and what glows by
itself in blue, as sqrt(light / 4):
  Light.png  the light on everything that never moves
  Air.png    the light at chest height all over the deck, for everything that does
  Rooms.png  what each room looks like all round, for reflections: 4 x 4 panoramas, the 13th a control room
All doors are shut while this is done, so that each room's light is its own and can be put out by itself. The six control
rooms are one and the same (see Ship.Booth), so they share their light too.
"""
import json, time
from base import *
import bake, ship  # Heist's bake

SETS = ('lamp', 'alarm', 'glow')
FEED = {'lamp': 1.0, 'alarm': 0.5, 'glow': 0.0}  # which lamps shine in a set, by their vertex alpha
SIZE = 2048
FLOOR = (50, 26)   # metres that the air sheet covers, round the middle of the ship
AIR = (200, 104)
PANO = (512, 256)
BLEND = os.path.join(kit.WORK, 'ship.blend')


def eyes():
    """Where each room's panorama is taken from: as near its middle as the furniture lets you stand. DeadAirLook.cs has the same list."""
    out = []
    solid = [f['at'] for f in PLAN['furniture']]
    big = {'Reactor': 1.9, 'Pod': 1.7, 'Container': 1.8, 'Helm': 1.6}
    for i, r in enumerate(ROOMS):
        cx, cz = (r['low'][0] + r['high'][0]) / 2, (r['low'][1] + r['high'][1]) / 2
        best = None
        for dx in np.arange(-2.5, 2.51, 0.25):
            for dz in np.arange(-2.5, 2.51, 0.25):
                if abs(dz) > (r['high'][1] - r['low'][1]) / 2 - 1: continue
                p = (cx + dx, cz + dz)
                if any(math.hypot(p[0] - f['at'][0], p[1] - f['at'][1]) < big.get(f['what'], 1.35) for f in PLAN['furniture']): continue
                d = math.hypot(dx, dz)
                if best is None or d < best[0]: best = (d, p)
        out.append((best[1][0], 1.6, best[1][1]) if best else (cx, 1.6, cz))
    b = BOOTHS[0]
    return out + [(b['hatch'][0], 1.6, b['hatch'][1] + 1.0)]


WAYS = [(0.96, 0.2, 0.2), (0.5, 0.86, 0), (0.5, -0.43, 0.75), (0.5, -0.43, -0.75), (0.2, 0.0, 0.98), (0.2, 0.0, -0.98), (0.2, 0.98, 0.0), (0.2, -0.98, 0.0)]


def shown(job):
    """Which triangles of a room anyone could ever see, i.e. not the backs of things that stand against others. As in Heist's bake, but a room at a time."""
    from mathutils.bvhtree import BVHTree
    V, F = job
    tree = BVHTree.FromPolygons(V.tolist(), F.tolist(), all_triangles=True)
    a, b, c = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]
    n = np.cross(b - a, c - a); size = np.linalg.norm(n, axis=1, keepdims=True); n = n / np.maximum(size, 1e-12)
    t = np.where(np.abs(n[:, 2:3]) < 0.9, np.cross(n, [0, 0, 1]), np.cross(n, [1, 0, 0])); t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9)
    s = np.cross(n, t)
    dirs = [(n * x + t * y + s * z).tolist() for x, y, z in WAYS]
    long = np.maximum(np.maximum(np.linalg.norm(b - a, axis=1), np.linalg.norm(c - a, axis=1)), np.linalg.norm(c - b, axis=1))
    few, keep = [(1 / 3, 1 / 3), (0.8, 0.1), (0.1, 0.8), (0.1, 0.1)], np.zeros(len(F), bool)
    for i in range(len(F)):
        if size[i, 0] < 1e-9: continue
        k = min(40, int(long[i] / 0.15))
        some = few if k < 4 else few + [((x + 0.5) / k, (y + 0.3) / k) for x in range(k) for y in range(max(1, k - x - 1)) if size[i, 0] > 0.02]
        at_ = [Vector(a[i] * p + b[i] * q + c[i] * (1 - p - q) + n[i] * 0.002) for p, q in some if p + q < 0.999]
        for d in dirs:
            for p in at_:
                hit = tree.ray_cast(p, d[i])
                if hit[0] is None or (hit[3] > 0.05 and hit[1].dot(d[i]) < 0): keep[i] = True; break
            if keep[i]: break
    return keep


def arrays(me):
    v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v)
    f = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', f)
    return v.reshape(-1, 3), f.reshape(-1, 3)


def without(o, keep):
    """The mesh again, without some of its triangles, its normals as they were."""
    me = o.data
    bm = bmesh.new(); bm.from_mesh(me)
    normals = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', normals)
    bmesh.ops.delete(bm, geom=[f for f, ok in zip(bm.faces, keep) if not ok], context='FACES')
    new = bpy.data.meshes.new(me.name); bm.to_mesh(new); bm.free()
    new.materials.append(me.materials[0]); new.normals_split_custom_set(normals.reshape(-1, 3, 3)[keep].reshape(-1, 3))
    o.data = new


def build():
    import subprocess, xatlas
    kit.clear(); t = time.time()
    models = ship.Ship(); sc = bpy.context.scene
    sc['lights'] = json.dumps([(w, k, list(p), list(d), e, s, c) for w, k, p, d, e, s, c in ship.LIGHTS])
    twins = {f'R{len(ROOMS) + i}' for i in range(1, len(BOOTHS))}
    made = {}
    for m in models:
        made[m.name] = [kit.build(f'{m.name}_{mat}', b, mat) for (part, mat), b in sorted(m.bins.items())]
        m.bins.clear()
    every = [o for l in made.values() for o in l]
    for o in every:
        tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in every:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
    print(f'built, {time.time() - t:.0f}s', flush=True)
    jobs, names = [], [n for n in made if n not in twins]
    for n in names:
        vs, fs, base = [], [], 0
        for o in made[n]: v, f = arrays(o.data); vs.append(v); fs.append(f + base); base += len(v)
        jobs.append((np.concatenate(vs), np.concatenate(fs)))
    # Four at a time, each in a Blender of its own.
    order = sorted(range(len(jobs)), key=lambda i: -len(jobs[i][1]))
    for i, (v, f) in enumerate(jobs): np.savez(os.path.join(WORK, f'job{i}.npz'), v=v, f=f)
    for p in [subprocess.Popen([sys.executable, __file__, 'shown', *map(str, order[k::4])]) for k in range(4)]:
        if p.wait(): sys.exit('a helper failed')
    keeps = {n: np.load(os.path.join(WORK, f'keep{i}.npy')) for i, n in enumerate(names)}
    for n in twins: keeps[n] = keeps[f'R{len(ROOMS)}']  # the same thing, in the same order
    for n, l in made.items():
        i = 0
        for o in l: k = keeps[n][i:i + len(o.data.polygons)]; i += len(k); without(o, k)
    print(f'{sum((~k).sum() for k in keeps.values())} hidden triangles taken out; {sum(len(o.data.polygons) for o in every)} left in {len(every)} meshes, {time.time() - t:.0f}s', flush=True)
    atlas, kept = xatlas.Atlas(), [o for n in names for o in made[n]]
    for o in kept:
        v, f = arrays(o.data)
        atlas.add_mesh(v * scaled(v, f), f.astype(np.uint32))
    c, p = xatlas.ChartOptions(), xatlas.PackOptions()
    c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0
    p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE, 2, True, True
    lo, hi = 6.0, 40.0
    p.texels_per_unit = 15.0
    for _ in range(7):
        atlas.generate(c, p)
        print(f'{p.texels_per_unit:.1f} texels a metre: {atlas.atlas_count} page(s), {atlas.chart_count} charts, {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if atlas.utilization > 0.7 or hi - lo < 1: break
        else:
            hi = p.texels_per_unit
            if hi - lo < 0.6: p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 40 else lo * min(1.25, math.sqrt(0.72 / max(0.1, atlas.utilization)))
    for i, o in enumerate(kept):
        _, idx, uv = atlas.get_mesh(i)
        o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    for n in twins:
        for o, src in zip(made[n], made[f'R{len(ROOMS)}']):
            uv = np.empty(len(src.data.loops) * 2, np.float32); src.data.uv_layers['Light'].data.foreach_get('uv', uv)
            o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv); o['twin'] = 1
    for o in every: o.data.uv_layers['UVMap'].active_render = True
    root = bpy.data.objects.new('Ship', None); sc.collection.objects.link(root)
    for o in every: o.parent = root
    kit.export('Ship', [root] + every)
    print('Ship.fbx', os.path.getsize(os.path.join(OUT, 'Ship.fbx')) >> 10, f'KB, {time.time() - t:.0f}s')
    stops()
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)


def scaled(v, f):
    k = bake.sizes(v, f)
    # Ceilings and what hangs there need less than what's at eye level; bake.sizes thinks of a taller building.
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo = np.full(count, 1e9); np.minimum.at(lo, which, v[:, 2])
    hi = np.full((count, 3), -1e9); low = np.full((count, 3), 1e9); np.maximum.at(hi, which, v); np.minimum.at(low, which, v)
    k = np.where(lo[which][:, None] > 2.3, k * 0.6, k)
    return np.where((hi - low).max(1)[which][:, None] < 0.16, 0.12, k).astype(np.float32)  # keys, bolts and lamps


def stops():
    """Shut doors, for the light alone."""
    m = Model('Stop')
    for g in GAPS: m.merge(slab(g['half'] * 2, PLAN['vent'][1] if g['vent'] else DOORTALL), standing(*g['at'], 0, 90 if g['across'] else 0))
    for b in BOOTHS: m.merge(slab(PLAN['hatch'][0] * 2, PLAN['hatch'][1], '#74827f'), standing(*b['hatch']))
    for r in ROOMS:
        if r['airlock']: m.merge(slab(PLAN['airlock'][0] * 2, PLAN['airlock'][1], '#a05a34'), standing(*r['trap']))
    for (part, mat), b in m.bins.items(): kit.build('Stop_' + mat, b, mat)


def slab(w, h, col='#a59f8a'):
    m = Model('slab'); m.box((0, 0, h / 2), (w + 0.04, 0.1, h + 0.04), 'Panel', col); return m


def lights(which):
    for w, kind, p, d, power, size, cone in json.loads(bpy.context.scene['lights']):
        if w != which: continue
        l = bpy.data.lights.new('L', kind); l.energy = power
        if kind == 'AREA': l.shape, l.size, l.size_y = 'RECTANGLE', size, size * 0.6
        else: l.shadow_soft_size = size
        o = bpy.data.objects.new('L', l); o.location = p; o.rotation_euler = Vector(d).to_track_quat('-Z', 'Y').to_euler()
        bpy.context.scene.collection.objects.link(o)


def feed(which):
    """Lets only the lamps of this set shine."""
    m = bpy.data.materials['Glow']; n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]; col = [x for x in n if x.type == 'VERTEX_COLOR'][0]
    c = n.new('ShaderNodeMath'); c.operation = 'COMPARE'; c.inputs[1].default_value = FEED[which]; c.inputs[2].default_value = 0.2; l.new(col.outputs['Alpha'], c.inputs[0])
    k = n.new('ShaderNodeMath'); k.operation = 'MULTIPLY'; k.inputs[1].default_value = 3.0; l.new(c.outputs[0], k.inputs[0]); l.new(k.outputs[0], b.inputs['Emission Strength'])


def one(which, samples=40):
    t = time.time()
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    lights(which); sc = bake.cycles(samples)
    sc.render.threads_mode = 'AUTO'
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
    out = {}
    cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type, cam.data.panorama_type = 'PANO', 'EQUIRECTANGULAR'
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = *PANO, 100
    sc.view_settings.view_transform = 'Raw'
    sc.render.image_settings.file_format, sc.render.image_settings.color_depth = 'OPEN_EXR', '16'
    sc.cycles.use_denoising = True; sc.cycles.samples = 32
    feed(which)
    rooms = []
    for i, (x, h, z) in enumerate(eyes()):
        cam.location = spot(x, z, h); cam.rotation_euler = (math.radians(90), 0, 0)  # the middle of the picture looks along +y, which is -z in the game
        sc.render.filepath = path = os.path.join(kit.WORK, f'pano{which}{i}.exr')
        bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(path); im.colorspace_settings.name = 'Non-Color'; rooms.append(bake.pixels(im)[:, :, :3].copy())
    out['rooms'] = np.stack(rooms)
    print(which, f'rooms {time.time() - t:.0f}s', flush=True)
    b = [x for x in bpy.data.materials['Glow'].node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]
    for l in list(b.inputs['Emission Strength'].links): bpy.data.materials['Glow'].node_tree.links.remove(l)
    bake.plain()
    im = bpy.data.images.new('bake', SIZE, SIZE, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials:
        if m.use_nodes: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    air = bpy.data.images.new('air', *AIR, float_buffer=True); air.colorspace_settings.name = 'Non-Color'
    e, n = FLOOR[0] / 2, FLOOR[1] / 2
    me = bpy.data.meshes.new('air'); me.from_pydata([spot(-e, -n, 1.15), spot(e, -n, 1.15), spot(e, n, 1.15), spot(-e, n, 1.15)], [], [(0, 1, 2, 3)])
    me.uv_layers.new(name='Light').data.foreach_set('uv', [0, 0, 1, 0, 1, 1, 0, 1])
    sheet = bpy.data.objects.new('air', me); sc.collection.objects.link(sheet)
    am = bpy.data.materials.new('air'); am.use_nodes = True; tn = am.node_tree.nodes.new('ShaderNodeTexImage'); tn.image = air; am.node_tree.nodes.active = tn; me.materials.append(am)
    for k in ('visible_diffuse', 'visible_glossy', 'visible_transmission', 'visible_shadow', 'visible_volume_scatter'): setattr(sheet, k, False)
    sc.render.bake.use_clear, sc.render.bake.margin = True, 0
    still = [o for o in bpy.data.objects if o.type == 'MESH' and o is not sheet and 'twin' not in o and not o.name.startswith('Stop')]
    for objs, img, count in (([sheet], air, 200), (still, im, samples)):
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs: o.select_set(True); o.data.uv_layers.active = o.data.uv_layers['Light']
        bpy.context.view_layer.objects.active = objs[0]
        sheet.hide_render = img is im
        sc.cycles.samples = count
        bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
        out['air' if img is air else 'light'] = bake.pixels(img).copy()
        print(which, 'baked', img.name, f'{time.time() - t:.0f}s', flush=True)
    np.savez_compressed(os.path.join(kit.WORK, which + '.npz'), **{k: v.astype(np.float16) for k, v in out.items()})


def pack():
    d = {k: np.load(os.path.join(kit.WORK, k + '.npz')) for k in SETS}
    grey = lambda a: a[..., :3].astype(np.float32) @ np.array([0.3, 0.5, 0.2], np.float32)
    cover = d['lamp']['light'][..., 3] > 0.5
    code = lambda a: np.sqrt(np.clip(a / bake.TOP, 0, 1))
    raw = np.stack([grey(d[k]['light']) for k in SETS], -1)
    lit = np.stack([bake.denoise(bake.quiet(raw[..., i], cover), cover) for i in range(3)], -1)
    print('cover', cover.mean(), 'mean light', raw[cover].mean(0), '99%', np.percentile(raw[cover], 99, 0))
    bake.save('Light', bake.spread(code(lit), cover))
    air = np.stack([grey(d[k]['air']) for k in SETS], -1)
    # The first control room's air, for the other five.
    k = AIR[0] / FLOOR[0]; cell = lambda x, z: (int(round((x + FLOOR[0] / 2) * k)), int(round((z + FLOOR[1] / 2) * k)))
    a, b = BOOTHS[0], BOOTHS[1:]
    (x0, z0), (x1, z1) = cell(a['low'][0], a['low'][1] + 0.2), cell(a['high'][0], a['high'][1] + 0.2)
    own = air[z0:z1, x0:x1].copy()
    for o in b:
        x, z = cell(o['low'][0], o['low'][1] + (0.2 if o['way'] > 0 else -0.2)); air[z:z + own.shape[0], x:x + own.shape[1]] = own if o['way'] > 0 else own[::-1, ::-1]
    bake.save('Air', code(air))
    P = np.roll(np.stack([grey(d[k]['rooms']) for k in SETS], -1), PANO[0] // 2, 2)
    P = np.concatenate([P, np.zeros((16 - len(P), *P.shape[1:]), np.float32)])
    bake.save('Rooms', code(np.concatenate([np.concatenate([P[r * 4 + c] for c in range(4)], 1) for r in range(4)], 0)))
    print({n: os.path.getsize(os.path.join(OUT, n + '.png')) >> 10 for n in ('Light', 'Air', 'Rooms')}, 'KB')


if __name__ == '__main__':
    what = sys.argv[1]
    if what == 'shown':
        for i in sys.argv[2:]: j = np.load(os.path.join(WORK, f'job{i}.npz')); np.save(os.path.join(WORK, f'keep{i}.npy'), shown((j['v'], j['f'])))
    elif what == 'eyes': [print(f'            new Vector4({x:g}f, {h:g}f, {z:g}f),') for x, h, z in eyes()]
    else: build() if what == 'build' else pack() if what == 'pack' else one(what, int(sys.argv[2]) if len(sys.argv) > 2 else 40)
