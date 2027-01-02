"""Lights the station once, in Blender, so that Unity only has to look it up. In this order:

    python3 light.py build     everything that stands still, with light-map coordinates -> work/station.blend, Station.fbx
    python3 light.py lamps     the light on all of it from the lamps and the Earth  \\
    python3 light.py alarm     the same from the alarm lights                         } side by side if you like
    python3 light.py air       both, all through the middle of the station           /
    python3 light.py around    what it looks like all round from the node           /
    python3 light.py pack      -> Light.png, Air.png, Around.png

    python3 light.py see <x> <y> <z> <yaw> <pitch> [name]     a picture from there, in Unity's terms, in work/

All as sqrt(light / 6), with the alarm in alpha. Express Lane's light.py was the model for this one.
"""
import sys, time
from base import *
import bake  # Heist's
import station

TOP, SIZE, PANO = 6.0, 2048, (1024, 512)
# The air's light: x from -3.5 to 8.5 and z from -8.5 to 8.5, eight texels a metre. Two sheets side by side: from above, from below
AIR_X, AIR_Z, FINE = (-3.5, 8.5), (-8.5, 8.5), 8
AIR = (int((AIR_X[1] - AIR_X[0]) * FINE), int((AIR_Z[1] - AIR_Z[0]) * FINE))
SHINING = ('Glow', 'Glass')
FILE = os.path.join(WORK, 'station.blend')
TINT = {GALLEY: (1, 0.84, 0.62), LAB: (0.90, 0.97, 1), CARGO: (0.95, 0.90, 1), NODE: (1, 0.94, 0.86)}
POWER = {GALLEY: 26, LAB: 30, CARGO: 24, NODE: 26}
EYE = (0, 0, 0)


def sizes(v, f):
    """How big each loose piece should be on the light map: small ones get less."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9)
    np.minimum.at(lo, which, v); np.maximum.at(hi, which, v)
    big = (hi - lo).max(1)
    k = np.ones(count); k[big < 0.5] = 0.7; k[big < 0.2] = 0.4; k[big < 0.07] = 0.25
    return k[which][:, None].astype(np.float32)


def eyes():
    """Where somebody's eyes may be: all through the rooms, and close to the walls."""
    boxes = [((-HALF, -HALF, -END), (HALF, HALF, -FAR)), ((-HALF, -HALF, FAR), (HALF, HALF, END)), ((FAR, -HALF, -HALF), (END, HALF, HALF)), ((-NEAR, -HALF, -NEAR), (NEAR, HALF, NEAR)), ((-BAY_END, -BAY, -BAY), (-FAR, BAY, BAY))]
    all_ = [(x, 0, z) for x, z in ((0, 1.8), (0, -1.8), (1.8, 0), (-1.8, 0))]
    for lo, hi in boxes:
        steps = [np.linspace(a + 0.2, c - 0.2, max(3, round((c - a) / 0.85))) for a, c in zip(lo, hi)]
        all_ += [(x, y, z) for x in steps[0] for y in steps[1] for z in steps[2]]
    return np.array([tuple(b(p)) for p in all_])


def lit_or_not(objects):
    """Takes out the small things nobody can see from anywhere inside, behind the walls. bake.seen() leaves those in: they see each other."""
    from mathutils.bvhtree import BVHTree
    from scipy.spatial import cKDTree
    vs, fs, base = [], [], 0
    for o in objects:
        me = o.data
        v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); f = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', f)
        vs.append(v.reshape(-1, 3)); fs.append(f.reshape(-1, 3) + base); base += len(me.vertices)
    v, f = np.concatenate(vs), np.concatenate(fs)
    tree = BVHTree.FromPolygons(v.tolist(), f.tolist(), all_triangles=True); see = eyes(); near = cKDTree(see)
    a, c, d = v[f[:, 0]], v[f[:, 1]], v[f[:, 2]]
    n = np.cross(c - a, d - a); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
    long = np.maximum(np.maximum(np.linalg.norm(c - a, axis=1), np.linalg.norm(d - a, axis=1)), np.linalg.norm(d - c, axis=1))
    _, order = near.query((a + c + d) / 3, 70)
    keep = np.zeros(len(f), bool)
    for i in range(len(f)):
        if long[i] > 0.3: keep[i] = True; continue  # may only show through a gap somewhere
        k = int(long[i] / 0.05)
        spots = [(1 / 3, 1 / 3), (0.8, 0.1), (0.1, 0.8), (0.1, 0.1)] if k < 3 else [((x + 0.5) / k, (y + 0.3) / k) for x in range(k) for y in range(k - x)]
        for p, q in spots:
            if p + q > 0.999: continue
            at_ = a[i] * p + c[i] * q + d[i] * (1 - p - q) + n[i] * 0.002
            for e in order[i][:70 if k < 3 else 24]:
                way = see[e] - at_; far = np.sqrt(way @ way)
                if way @ n[i] <= 0.01 * far: continue
                if tree.ray_cast(at_, way, far)[0] is None: keep[i] = True; break
            if keep[i]: break
    i = 0
    for o in objects:
        me = o.data; k = keep[i:i + len(me.polygons)]; i += len(k)
        normals = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', normals)
        bm = bmesh.new(); bm.from_mesh(me)
        bmesh.ops.delete(bm, geom=[q for q, ok in zip(bm.faces, k) if not ok], context='FACES')
        new = bpy.data.meshes.new(me.name); bm.to_mesh(new); bm.free()
        new.materials.append(me.materials[0]); new.normals_split_custom_set(normals.reshape(-1, 3, 3)[k].reshape(-1, 3)); o.data = new
    return int((~keep).sum())


def build():
    import xatlas, json
    kit.clear(); t = time.time()
    m = station.still()
    made = [kit.build(f'{part}_{mat}', q, mat) for (part, mat), q in sorted(m.bins.items())]
    for o in made: tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        me.name = o.name; o.modifiers.clear(); o.data = me
    gone = bake.seen([o for o in made if not o.name.startswith('Out')])
    gone += lit_or_not([o for o in made if not o.name.startswith('Out')])
    print(f'{gone} hidden triangles taken out, {sum(len(o.data.polygons) for o in made)} left, {time.time() - t:.0f}s', flush=True)
    lit = [o for o in made if o.name.split('_')[-1] not in SHINING and not o.name.startswith('Out')]
    atlas = xatlas.Atlas()
    for o in lit:
        me = o.data
        v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v)
        f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f)
        v, f = v.reshape(-1, 3), f.reshape(-1, 3)
        atlas.add_mesh(v * sizes(v, f), f)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions()
    c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0
    p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE, 2, True, True
    lo, hi, p.texels_per_unit = 4.0, 300.0, 44.0
    for _ in range(8):
        atlas.generate(c, p)
        print(f'{p.texels_per_unit:.1f} texels a metre: {atlas.atlas_count} page(s), {atlas.chart_count} charts, {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if hi - lo < 1.5: break
        else:
            hi = p.texels_per_unit
            if hi - lo < 1.5: p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 300 else lo * 1.25
    for i, o in enumerate(lit):
        _, idx, uv = atlas.get_mesh(i)
        o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    for o in made:
        if 'Light' not in o.data.uv_layers: o.data.uv_layers.new(name='Light')
        o.data.uv_layers['UVMap'].active_render = True
    root = bpy.data.objects.new('Station', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('Station', [root] + made)
    print('Station.fbx', os.path.getsize(os.path.join(OUT, 'Station.fbx')) >> 10, f'KB, {time.time() - t:.0f}s', flush=True)
    sc = bpy.context.scene
    sc['lamps'] = json.dumps([(r, list(p), list(a), list(o)) for r, p, a, o in station.LAMPS]); sc['alarms'] = json.dumps([list(p) for p in station.ALARMS])
    bpy.ops.wm.save_as_mainfile(filepath=FILE, compress=True)


def lamp(kind, p, watt, size, color, aim=None, y=None, along=None):
    l = bpy.data.lights.new('L', kind); l.energy, l.color = watt, color
    if kind == 'AREA':
        l.size = size
        if y: l.shape, l.size_y = 'RECTANGLE', y
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new('L', l)
    if aim is not None and along is not None:  # its long side that way
        z = -b(aim).normalized(); q = b(along).normalized(); x = q.cross(z)
        o.matrix_world = Matrix(((x.x, q.x, z.x, 0), (x.y, q.y, z.y, 0), (x.z, q.z, z.z, 0), (0, 0, 0, 1)))
    o.location = b(p)
    bpy.context.scene.collection.objects.link(o); o.visible_camera = o.visible_glossy = False


def begin(samples, lamps=True, alarm=False):
    import json
    bpy.ops.wm.open_mainfile(filepath=FILE)
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    sc = bake.cycles(samples)
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
    sc.cycles.use_light_tree = True
    if lamps:
        for room, p, along, out in json.loads(sc['lamps']): lamp('AREA', p, POWER[room], 0.15, TINT[room], Vector(out), 1.2 if room == NODE else 1.5, Vector(along))
        # The day side of the Earth fills the cupola's windows, with a bit of sun
        lamp('AREA', (-4.6, -0.5, 0), 150, 2.6, (0.46, 0.68, 1), Vector((1, 0.22, 0)), 2.6, Vector((0, 0, 1)))
        lamp('SPOT', (-6.5, 2.6, -2.2), 900, 0.12, (1, 0.95, 0.86)); o = bpy.context.scene.collection.objects[-1]; o.rotation_euler = b(Vector((6.5, -2.9, 2.6))).to_track_quat('-Z', 'Y').to_euler(); o.data.spot_size = 0.5
    if alarm:
        for p in json.loads(sc['alarms']): lamp('POINT', p, 14, 0.06, (1, 1, 1))
    for m in bpy.data.materials:
        if m.name == 'Glow': [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0].inputs['Emission Strength'].default_value = 4 if lamps else 0
    for o in bpy.data.objects:
        if 'Glass' in o.name: o.hide_render = True
    return sc


def dull():
    """Every surface as dull paint: what counts is how much light arrives. What shines is left out, lamps stand in for it."""
    for m in bpy.data.materials:
        if m.use_nodes:
            for q in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']:
                for name, v in (('Metallic', 0), ('Specular IOR Level', 0), ('Emission Strength', 0)):
                    for k in list(q.inputs[name].links): m.node_tree.links.remove(k)
                    q.inputs[name].default_value = v


def onto(objs, im):
    for o in objs:
        for m in o.data.materials:
            nt = m.node_tree
            n = nt.nodes.get('onto') or nt.nodes.new('ShaderNodeTexImage')
            n.name, n.image = 'onto', im
            nt.nodes.active = n
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True); o.data.uv_layers.active = o.data.uv_layers['Light']
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
    return bake.pixels(im)


def picture(w, h):
    im = bpy.data.images.new('bake', w, h, float_buffer=True, alpha=True)
    im.colorspace_settings.name = 'Non-Color'
    return im


def still(which, samples):
    t = time.time()
    begin(int(samples), which == 'lamps', which == 'alarm'); dull()
    lit = [o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('Out') and o.name.split('_')[-1].split('.')[0] not in SHINING]
    np.savez_compressed(os.path.join(WORK, which + '.npz'), a=onto(lit, picture(SIZE, SIZE)).astype(np.float16))
    print(f'{which} {time.time() - t:.0f}s', flush=True)


def lamps(samples=48): still('lamps', samples)
def alarm(samples=24): still('alarm', samples)


def air(samples=160):
    t = time.time()
    for which in ('lamps', 'alarm'):
        for way in (1, -1):
            sc = begin(int(samples), which == 'lamps', which == 'alarm'); dull()
            me = bpy.data.meshes.new('air')
            c = [b((AIR_X[i], 0, AIR_Z[j])) for i, j in ((0, 0), (1, 0), (1, 1), (0, 1))]
            face = (0, 1, 2, 3); me.from_pydata(c, [], [face]); me.update()
            if me.polygons[0].normal.z * way < 0: me.clear_geometry(); face = (3, 2, 1, 0); me.from_pydata(c, [], [face]); me.update()
            uv = [(0, 0), (1, 0), (1, 1), (0, 1)]
            me.uv_layers.new(name='Light').data.foreach_set('uv', [q for i in face for q in uv[i]])
            sheet = bpy.data.objects.new('air', me); sc.collection.objects.link(sheet)
            mat = bpy.data.materials.new('air'); mat.use_nodes = True; me.materials.append(mat)
            for k in ('visible_diffuse', 'visible_glossy', 'visible_transmission', 'visible_shadow', 'visible_volume_scatter'): setattr(sheet, k, False)
            np.savez_compressed(os.path.join(WORK, f'air_{which}_{"up" if way > 0 else "down"}.npz'), a=onto([sheet], picture(*AIR))[:, :, :3].astype(np.float16))
    print(f'air {time.time() - t:.0f}s', flush=True)


def around(samples=40):
    t = time.time()
    sc = begin(int(samples))
    cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam)
    cam.data.type, cam.data.panorama_type = 'PANO', 'EQUIRECTANGULAR'
    cam.location, cam.rotation_euler = b(EYE), (math.radians(90), 0, 0)
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = *PANO, 100
    sc.view_settings.view_transform = 'Raw'
    sc.render.image_settings.file_format, sc.render.image_settings.color_depth = 'OPEN_EXR', '16'
    sc.cycles.use_denoising = True
    path = sc.render.filepath = os.path.join(WORK, 'around.exr')
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path); im.colorspace_settings.name = 'Non-Color'
    np.savez_compressed(os.path.join(WORK, 'around.npz'), a=bake.pixels(im)[:, :, :3].astype(np.float16))
    print(f'around {time.time() - t:.0f}s', flush=True)


def eye(sc, x, y, z, yaw, pitch, lens=18):
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); cam.data.lens = lens; cam.data.clip_start = 0.02
    a, p = math.radians(float(yaw)), math.radians(float(pitch))
    way = Vector((math.sin(a) * math.cos(p), math.sin(p), math.cos(a) * math.cos(p)))
    cam.location = b((float(x), float(y), float(z))); cam.rotation_euler = b(way).to_track_quat('-Z', 'Y').to_euler()
    return cam


def see(x, y, z, yaw, pitch=0, name='see', samples=12, w=800, h=450):
    sc = begin(int(samples))
    kit.render(os.path.join(WORK, name + '.png'), eye(sc, x, y, z, yaw, pitch), (int(w), int(h)), int(samples))


def lift(img):
    """The other way round from quiet(): takes out single texels that are far darker than those round them. A dark line stays."""
    near = np.sort(np.stack([np.roll(img, (dy, dx), (0, 1)) for dy in (-1, 0, 1) for dx in (-1, 0, 1) if dx or dy]), 0)
    return np.maximum(img, near[2] * 0.9)


BRIGHT, LOUD = 0.55, 0.9   # what the lamps and the alarm are multiplied by at the end


def pack():
    from PIL import Image
    code = lambda a, k: np.sqrt(np.clip(a * k / TOP, 0, 1))
    def save(name, a): Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name + '.png'), optimize=True)
    read = lambda n: np.load(os.path.join(WORK, n + '.npz'))['a'].astype(np.float32)
    raw = read('lamps'); cover = raw[..., 3] > 0.5; all_ = np.ones_like(cover)
    cover &= (raw[..., :3].max(-1) > 0.004) | (read('alarm')[..., 0] > 0.004)  # what's quite black is inside something else, and no business of its neighbours
    def clean(a):
        near = bake.spread(a, cover, 4)
        return np.stack([bake.denoise(lift(bake.quiet(near[..., i], all_)), cover) for i in range(a.shape[-1])], -1)
    lit, loud = clean(raw[..., :3]), clean(read('alarm')[..., :1])
    print('Light', 'cover', cover.mean().round(2), 'mean', raw[..., :3][cover].mean(0).round(3), '99%', np.percentile(raw[..., :3][cover], 99, 0).round(2), 'alarm', loud[cover].mean().round(3), np.percentile(loud[cover], 99).round(2))
    save('Light', bake.spread(np.dstack([code(lit, BRIGHT), code(loud, LOUD)]), cover, 8))
    x, z = np.meshgrid((np.arange(AIR[0]) + 0.5) / FINE + AIR_X[0], (np.arange(AIR[1]) + 0.5) / FINE + AIR_Z[0])
    in_ = lambda x0, x1, z0, z1: (x > x0) & (x < x1) & (z > z0) & (z < z1)
    free = in_(-1.35, 1.35, -8.1, 8.1) & ~((np.abs(x) > 0.75) & (np.abs(z) > 1.55) & (np.abs(z) < 2.05)) | in_(1.0, 8.1, -1.35, 1.35) & ~((np.abs(z) > 0.75) & (x > 1.55) & (x < 2.05)) | in_(-3.1, 0, -1.0, 1.0) & ~((np.abs(z) > 0.75) & (x < -1.55) & (x > -2.05))
    out = []
    for way in ('up', 'down'):
        a = np.dstack([read(f'air_lamps_{way}') * BRIGHT, read(f'air_alarm_{way}')[..., :1] * LOUD])
        a = bake.spread(a, free, 16)
        for _ in range(3):
            q = np.pad(a, ((1, 1), (1, 1), (0, 0)), 'edge')
            a = (q[1:-1, 1:-1] * 4 + q[:-2, 1:-1] * 2 + q[2:, 1:-1] * 2 + q[1:-1, :-2] * 2 + q[1:-1, 2:] * 2 + q[:-2, :-2] + q[2:, 2:] + q[:-2, 2:] + q[2:, :-2]) / 16
        print('Air', way, a[free].mean(0).round(3), a.max().round(2)); out.append(code(a, 1))
    save('Air', np.concatenate(out, 1))
    # Turned round so that the middle looks along Unity's +z, and u runs clockwise from above.
    save('Around', code(np.roll(read('around'), PANO[0] // 2, 1), BRIGHT))
    print({n: os.path.getsize(os.path.join(OUT, n + '.png')) >> 10 for n in ('Light', 'Air', 'Around')}, 'KB')


if __name__ == '__main__':
    dict(build=build, lamps=lamps, alarm=alarm, air=air, around=around, pack=pack, see=see)[sys.argv[1]](*sys.argv[2:])
