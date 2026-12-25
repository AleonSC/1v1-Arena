"""Lights the station and the carriage once, in Blender, so that Unity only has to look it up. In this order:

    python3 light.py build     what stands still, and the train, with light-map coordinates  -> work/*.blend, Station.fbx, Car.fbx
    python3 light.py still     the light on everything in the station that never moves      \\
    python3 light.py air       the light at chest height, all over the platform              |
    python3 light.py around    what the station looks like all round                         } side by side if you like
    python3 light.py inside    the light inside the carriage                                 |
    python3 light.py window    what the carriage looks like all round                       /
    python3 light.py pack      -> Light.png, Air.png, Around.png, TrainLight.png, TrainAround.png

All as sqrt(light / 6). A lamp that is shot takes its share away in Hushed.cginc.
"""
import sys, time
from base import *
import bake  # Heist's
import station

TOP = 6.0
SIZE, CAR = 2048, 1024
AIR = (96, 208)        # over 20.8 x 45 metres round the middle
PANO = (1024, 512)
EYE, SEAT = (4.6, 1.7, 0.0), 1.5
SHINING = ('Glow', 'Night', 'Glass')
FILES = {k: os.path.join(WORK, k + '.blend') for k in ('station', 'car')}


def sizes(v, f):
    """How big each loose piece should be on the light map: the floor gets most, what's high up, small or down on the track gets less."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9)
    np.minimum.at(lo, which, v); np.maximum.at(hi, which, v)
    big = (hi - lo).max(1)
    k = np.ones(count)
    k[big < 0.4] = 0.6
    k[big < 0.12] = 0.35
    k[lo[:, 2] > 2.6] = np.minimum(k[lo[:, 2] > 2.6], 0.45)
    k[hi[:, 2] < -0.05] = 0.35
    k[np.abs(lo[:, 1]) > LONG + 0.4] = 0.25
    k[(hi[:, 2] < 0.03) & (lo[:, 2] > -0.02)] = 1.2
    return k[which][:, None].astype(np.float32)


def lay(name, model, size, texels, weigh, also=()):
    """Triangles, hidden ones out, light-map coordinates, FBX and .blend. also: models that only give or keep off light."""
    import xatlas
    t = time.time()
    made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(model.bins.items())]
    for o in made: tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        me.name = o.name; o.modifiers.clear(); o.data = me
    gone = bake.seen([o for o in made if o.name.split('_')[-1] != 'Glass'])
    made = [o for o in made if len(o.data.polygons)]
    print(f'{name}: {gone} hidden triangles taken out, {sum(len(o.data.polygons) for o in made)} left in {len(made)} meshes, {time.time() - t:.0f}s', flush=True)
    lit = [o for o in made if o.name.split('_')[-1] not in SHINING and not o.name.startswith('Out')]
    atlas = xatlas.Atlas()
    for o in lit:
        me = o.data
        v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v)
        f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f)
        v, f = v.reshape(-1, 3), f.reshape(-1, 3)
        atlas.add_mesh(v * weigh(v, f), f)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions()
    c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0
    p.resolution, p.padding, p.bilinear, p.rotate_charts = size, 2, True, True
    lo, hi, p.texels_per_unit = 4.0, 300.0, texels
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
    root = bpy.data.objects.new(name, None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export(name, [root] + made)
    print(f'{name}.fbx', os.path.getsize(os.path.join(OUT, name + '.fbx')) >> 10, f'KB, {time.time() - t:.0f}s', flush=True)
    for x, m in also:
        for (part, mat), b in sorted(x.bins.items()): kit.build(f'Also{x.name}_{mat}', b, mat).matrix_world = m
    bpy.ops.wm.save_as_mainfile(filepath=FILES[name.lower()], compress=True)


def build(which='both'):
    if which in ('both', 'station'):
        kit.clear(); m = station.still(); hood = station.lamp()
        hood.bins = {k: v for k, v in hood.bins.items() if k[1] != 'Glow'}
        lay('Station', m, SIZE, 34.0, sizes, [(hood, stand(x, z, 0, LAMP_HIGH)) for x, z in LAMPS] + [(station.machines('lit'), stand(0, e * MACHINE, 180 if e > 0 else 0)) for e in (-1, 1)] + [(station.glass(), stand(s * 1.17, 0, 90 * s)) for s in (-1, 1)])
    if which in ('both', 'car'):
        kit.clear(); m = station.car(); l = station.leaf()
        lay('Car', m, CAR, 60.0, lambda v, f: np.ones((len(v), 1), np.float32), [(l, at((s * 1.335, d, 0)) @ scale(-s, e, 1)) for d in (-4, 0, 4) for s in (-1, 1) for e in (-1, 1)] + [(station.strip(), Matrix.Identity(4))])


def lamp(kind, p, watt, size, color, aim=None, y=None):
    l = bpy.data.lights.new('L', kind); l.energy, l.color = watt, color
    if kind == 'AREA':
        l.size = size
        if y: l.shape, l.size_y = 'RECTANGLE', y
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new('L', l); o.location = p
    if aim: o.rotation_euler = Vector(aim).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o); o.visible_camera = o.visible_glossy = False


def begin(which, samples):
    bpy.ops.wm.open_mainfile(filepath=FILES[which])
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    sc = bake.cycles(samples)
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
    sc.cycles.use_light_tree = True
    if which == 'station':
        for x, z in LAMPS: lamp('POINT', spot(x, z, LAMP_HIGH - 0.03), 150, 0.17, (1, 0.83, 0.6))
        for e in (-1, 1):
            lamp('AREA', spot(0, e * 9.5, 6.7), 420, 2.2, (0.62, 0.76, 1), (0, 0, -1), 3.6)  # the street, up the stairs
            lamp('AREA', spot(0, e * 12.6, 3.6), 60, 1.8, (0.8, 0.9, 1), (0, 0, -1))
            for x, c in ((-0.46 * e, (0.8, 0.9, 1)), (0.5 * e, (0.65, 0.95, 1))): lamp('AREA', spot(x * 1, e * (MACHINE - 0.5), 1.25), 9, 0.7, c, (0, e, 0), 1.0)
            for s in (-1, 1): lamp('POINT', spot(s * TRACK, e * 26, 2.0), 30, 0.1, (1, 0.6, 0.3))
        for s in (-1, 1): lamp('AREA', spot(s * 1.24, 0, 1.46), 26, 1.7, (1, 0.74, 0.4), (-s, 0, 0), 0.95)
    else:
        for y in (-4.1, 0, 4.1): lamp('AREA', (0, y, 2.26), 52, 0.2, (0.86, 0.94, 1), (0, 0, -1), 3.4)
        for s in (-1, 1): lamp('AREA', (s * 0.1, 0, 2.27), 24, 0.05, (0.86, 0.94, 1), (s, 0, -0.2), 10.5)
    for m in bpy.data.materials:
        if m.name == 'Glow': [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0].inputs['Emission Strength'].default_value = 5
    return sc


def dull():
    """Every surface as dull paint: what counts is how much light arrives. What shines is left out, lamps stand in for it."""
    for m in bpy.data.materials:
        if m.use_nodes:
            for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']:
                for name, v in (('Metallic', 0), ('Specular IOR Level', 0), ('Emission Strength', 0)):
                    for k in list(b.inputs[name].links): m.node_tree.links.remove(k)
                    b.inputs[name].default_value = v


def onto(objs, im):
    for o in objs:
        for m in o.data.materials:
            nt = m.node_tree
            n = nt.nodes.get('onto') or nt.nodes.new('ShaderNodeTexImage')
            n.name, n.image = 'onto', im
            nt.nodes.active = n
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True); o.data.uv_layers.active = o.data.uv_layers['Light']
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
    return bake.pixels(im)


def picture(w, h):
    im = bpy.data.images.new('bake', w, h, float_buffer=True, alpha=True)
    im.colorspace_settings.name = 'Non-Color'
    return im


def maps(which, size, samples, out):
    t = time.time()
    begin(which, samples); dull()
    lit = [o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith(('Also', 'Out')) and o.name.split('_')[-1].split('.')[0] not in SHINING]
    np.savez_compressed(os.path.join(WORK, out + '.npz'), a=onto(lit, picture(size, size)).astype(np.float16))
    print(f'{out} {time.time() - t:.0f}s', flush=True)


def still(samples=40): maps('station', SIZE, samples, 'still')
def inside(samples=96): maps('car', CAR, samples, 'inside')


def air(samples=256):
    t = time.time()
    sc = begin('station', samples); dull()
    me = bpy.data.meshes.new('air')
    me.from_pydata([spot(-10.4, -22.5, 1.2), spot(10.4, -22.5, 1.2), spot(10.4, 22.5, 1.2), spot(-10.4, 22.5, 1.2)], [], [(0, 1, 2, 3)])
    me.uv_layers.new(name='Light').data.foreach_set('uv', [0, 0, 1, 0, 1, 1, 0, 1])
    sheet = bpy.data.objects.new('air', me); sc.collection.objects.link(sheet)
    mat = bpy.data.materials.new('air'); mat.use_nodes = True; me.materials.append(mat)
    for k in ('visible_diffuse', 'visible_glossy', 'visible_transmission', 'visible_shadow', 'visible_volume_scatter'): setattr(sheet, k, False)
    np.savez_compressed(os.path.join(WORK, 'air.npz'), a=onto([sheet], picture(*AIR))[:, :, :3].astype(np.float16))
    print(f'air {time.time() - t:.0f}s', flush=True)


def round_(which, eye, out, samples=48):
    t = time.time()
    sc = begin(which, samples)
    cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam)
    cam.data.type, cam.data.panorama_type = 'PANO', 'EQUIRECTANGULAR'
    cam.location, cam.rotation_euler = eye, (math.radians(90), 0, 0)
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = *PANO, 100
    sc.view_settings.view_transform = 'Raw'
    sc.render.image_settings.file_format, sc.render.image_settings.color_depth = 'OPEN_EXR', '16'
    sc.cycles.use_denoising = True
    path = sc.render.filepath = os.path.join(WORK, out + '.exr')
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path); im.colorspace_settings.name = 'Non-Color'
    np.savez_compressed(os.path.join(WORK, out + '.npz'), a=bake.pixels(im)[:, :, :3].astype(np.float16))
    print(f'{out} {time.time() - t:.0f}s', flush=True)


def around(): round_('station', spot(EYE[0], EYE[2], EYE[1]), 'around')
def window(): round_('car', (0, 0, SEAT), 'window')


def see(*a):
    """A picture of the station as Blender sees it, for whoever is working on it: see <x> <height> <z> <face> [name]"""
    x, h, z, face = [float(v) for v in a[:4]]
    sc = begin('car' if len(a) > 5 else 'station', 24)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); cam.data.lens = 22
    way = turn(0, 0, -face).to_3x3() @ Vector((0, -1, -0.06)); cam.location = spot(x, z, h); cam.rotation_euler = way.to_track_quat('-Z', 'Y').to_euler()
    kit.render(os.path.join(WORK, a[4] if len(a) > 4 else 'see.png'), cam, (960, 540), 24)


def pack():
    from PIL import Image
    code = lambda a: np.sqrt(np.clip(a / TOP, 0, 1))
    def save(name, a): Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, name + '.png'), optimize=True)
    read = lambda n: np.load(os.path.join(WORK, n + '.npz'))['a'].astype(np.float32)
    for src, dst in (('still', 'Light'), ('inside', 'TrainLight')):
        raw = read(src); cover = raw[..., 3] > 0.5; raw = raw[..., :3]
        lit = np.stack([bake.denoise(bake.quiet(raw[..., i], cover), cover) for i in range(3)], -1)
        print(dst, 'cover', cover.mean().round(2), 'mean', raw[cover].mean(0).round(3), '99%', np.percentile(raw[cover], 99, 0).round(2))
        save(dst, bake.spread(code(lit), cover, 8))
    a = read('air')
    # Inside pillars and walls it is dark: people lean on them, and are lit from outside.
    x, z = np.meshgrid((np.arange(AIR[0]) + 0.5) / AIR[0] * 20.8 - 10.4, (np.arange(AIR[1]) + 0.5) / AIR[1] * 45 - 22.5)
    free = np.ones(x.shape, bool)
    for bx, bz, hx, hz in [(s * PILLAR_X, p, PILLAR_HALF, PILLAR_HALF) for p in PILLAR_Z for s in (-1, 1)] + [(0, 0, 1.22, 1.22)] + [(0, e * STAIRS_AT, STAIRS_WIDE, STAIRS_HALF) for e in (-1, 1)] + [(0, e * MACHINE, 1, 0.44) for e in (-1, 1)] + [(*b, 0.31, 0.31) for b in BINS]:
        free &= ~((np.abs(x - bx) < hx + 0.16) & (np.abs(z - bz) < hz + 0.16))
    free &= np.abs(x) < TUNNEL - 0.15
    a = bake.spread(a, free, 16)
    for _ in range(2):
        q = np.pad(a, ((1, 1), (1, 1), (0, 0)), 'edge')
        a = (q[1:-1, 1:-1] * 4 + q[:-2, 1:-1] * 2 + q[2:, 1:-1] * 2 + q[1:-1, :-2] * 2 + q[1:-1, 2:] * 2 + q[:-2, :-2] + q[2:, 2:] + q[:-2, 2:] + q[2:, :-2]) / 16
    print('Air', a[free].mean(0).round(3), a.max().round(2)); save('Air', code(a))
    # Turned round so that the middle looks along Unity's +z, and u runs clockwise from above.
    for src, dst in (('around', 'Around'), ('window', 'TrainAround')): save(dst, code(np.roll(read(src), PANO[0] // 2, 1)))
    print({n: os.path.getsize(os.path.join(OUT, n + '.png')) >> 10 for n in ('Light', 'Air', 'Around', 'TrainLight', 'TrainAround')}, 'KB')


if __name__ == '__main__':
    dict(build=build, still=still, air=air, around=around, inside=inside, window=window, pack=pack, see=see)[sys.argv[1]](*sys.argv[2:])
