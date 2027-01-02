"""Lights the shop once, in Blender, so that Unity only has to look it up. In this order:

    python3 light.py build     everything that stands still, with light-map coordinates -> work/shop.blend, Shop.fbx
    python3 light.py still     the light on all of it                      \\
    python3 light.py air       the light at chest height, all over the shop } side by side if you like
    python3 light.py around    what the shop looks like all round          /
    python3 light.py pack      -> Light.png, Air.png, Around.png

    python3 light.py see <x> <height> <z> <face> [name]     a picture from there, in work/

All as sqrt(light / 6). Hush's light.py was the model for this one.
"""
import sys, time
from base import *
import bake  # Heist's
import shop, goods

TOP, SIZE, AIR, PANO = 6.0, 2048, (104, 117), (1024, 512)
EYE = (0.0, 1.5, 13.4)
BRIGHT = 0.42          # what everything is multiplied by at the end
SHINING = ('Glow', 'Outside', 'Glass')
FILE = os.path.join(WORK, 'shop.blend')


def sizes(v, f):
    """How big each loose piece should be on the light map: the floor gets most, what's high up or small gets less."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9)
    np.minimum.at(lo, which, v); np.maximum.at(hi, which, v)
    big = (hi - lo).max(1)
    k = np.full(count, 0.75)
    k[big < 0.4] = 0.45
    k[big < 0.12] = 0.22
    k[lo[:, 2] > 2.3] = np.minimum(k[lo[:, 2] > 2.3], 0.35)
    k[(hi[:, 2] < 0.03) & (lo[:, 2] > -0.02)] = 1.2
    return k[which][:, None].astype(np.float32)


def full():
    """The shelves with something on them, in the order of the shop's bays: for pictures only."""
    s, spots = 1.95 - ROW_HALF, []
    for x, face in ((-WIDE + SIDE, 90), (WIDE - SIDE, -90)): spots += [(x, h + 1.2 + 2.4 * k, face) for h in HALVES for k in range(2)]
    spots += [(1.5 + 2.4 * k, DEEP - REAR, 180) for k in range(4)] + [(-1.5 - 2.4 * k, DEEP - REAR, 180) for k in range(4)]
    spots += [(a + e * s, h + 1.2 + 2.4 * k, -90 * e) for h in HALVES for a in AISLES[1:4] for e in (-1, 1) for k in range(2)]
    spots += [(ROWS[0] - ROW_HALF, h + 1.2 + 2.4 * k, -90) for h in HALVES for k in range(2)] + [(ROWS[3] + ROW_HALF, h + 1.2 + 2.4 * k, 90) for h in HALVES for k in range(2)]
    return spots


def build():
    import xatlas
    kit.clear(); t = time.time()
    m, out = shop.still(), shop.street()
    made = [kit.build(f'{part}_{mat}', b, mat) for x in (m, out) for (part, mat), b in sorted(x.bins.items())]
    for o in made: tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        me.name = o.name; o.modifiers.clear(); o.data = me
    inside = [o for o in made if not o.name.startswith('Out')]
    gone = bake.seen([o for o in inside if o.name.split('_')[-1] != 'Glass'])
    made = [o for o in made if len(o.data.polygons)]
    print(f'{gone} hidden triangles taken out, {sum(len(o.data.polygons) for o in made)} left in {len(made)} meshes, {time.time() - t:.0f}s', flush=True)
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
    lo, hi, p.texels_per_unit = 4.0, 300.0, 36.0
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
    root = bpy.data.objects.new('Shop', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('Shop', [root] + made)
    print('Shop.fbx', os.path.getsize(os.path.join(OUT, 'Shop.fbx')) >> 10, f'KB, {time.time() - t:.0f}s', flush=True)
    for i, (x, z, face) in enumerate(full()):
        b = goods.bay(i); kit.build(f'Bay{i}_Goods', b.bins[('Body', 'Goods')], 'Goods').matrix_world = stand(x, z, face)
    bpy.ops.wm.save_as_mainfile(filepath=FILE, compress=True)


def lamp(kind, p, watt, size, color, aim=None, y=None):
    l = bpy.data.lights.new('L', kind); l.energy, l.color = watt, color
    if kind == 'AREA':
        l.size = size
        if y: l.shape, l.size_y = 'RECTANGLE', y
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new('L', l); o.location = p
    if aim: o.rotation_euler = Vector(aim).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o); o.visible_camera = o.visible_glossy = False


def begin(samples, stocked):
    bpy.ops.wm.open_mainfile(filepath=FILE)
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    if not stocked:
        for o in [o for o in bpy.data.objects if o.name.startswith('Bay')]: bpy.data.objects.remove(o)
    sc = bake.cycles(samples)
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
    sc.cycles.use_light_tree = True
    warm, day, cold = (1, 0.94, 0.84), (0.80, 0.90, 1), (0.82, 0.92, 1)
    for x, z, w, d in shop.LIGHTS: lamp('AREA', spot(x, z, HIGH - 0.10), 95, w, warm, (0, 0, -1), d)
    for x0, x1, h0, h1 in shop.HOLES: lamp('AREA', spot((x0 + x1) / 2, 0.06, (h0 + h1) / 2), 70 * (x1 - x0) * (h1 - h0) / 4, x1 - x0, day, (0, -1, -0.25), h1 - h0)
    for z in HALVES: lamp('AREA', spot(WIDE - SIDE + 0.10, z + 2.4, 1.87), 16, 4.6, cold, (-0.8, 0, -1), 0.06)
    lamp('AREA', spot(5.1, DEEP - REAR + 0.10, 1.87), 32, 9.4, cold, (0, -0.8, -1), 0.06)
    lamp('AREA', spot(-5.1, DEEP - REAR + 0.13, 0.88), 12, 9.4, cold, (0, -1, -0.8), 0.04)
    for m in bpy.data.materials:
        if m.name == 'Glow': [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0].inputs['Emission Strength'].default_value = 4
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


def still(samples=60):
    t = time.time()
    begin(int(samples), False); dull()
    for o in bpy.data.objects: o.hide_render = o.hide_render or '_Glass' in o.name  # or it's dark in the fridges
    lit = [o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('Out') and o.name.split('_')[-1].split('.')[0] not in SHINING]
    np.savez_compressed(os.path.join(WORK, 'still.npz'), a=onto(lit, picture(SIZE, SIZE)).astype(np.float16))
    print(f'still {time.time() - t:.0f}s', flush=True)


def air(samples=200):
    t = time.time()
    sc = begin(int(samples), False); dull()
    me = bpy.data.meshes.new('air')
    me.from_pydata([spot(-WIDE, 0, 1.2), spot(WIDE, 0, 1.2), spot(WIDE, DEEP, 1.2), spot(-WIDE, DEEP, 1.2)], [], [(0, 1, 2, 3)])
    me.uv_layers.new(name='Light').data.foreach_set('uv', [0, 0, 1, 0, 1, 1, 0, 1])
    sheet = bpy.data.objects.new('air', me); sc.collection.objects.link(sheet)
    mat = bpy.data.materials.new('air'); mat.use_nodes = True; me.materials.append(mat)
    for k in ('visible_diffuse', 'visible_glossy', 'visible_transmission', 'visible_shadow', 'visible_volume_scatter'): setattr(sheet, k, False)
    np.savez_compressed(os.path.join(WORK, 'air.npz'), a=onto([sheet], picture(*AIR))[:, :, :3].astype(np.float16))
    print(f'air {time.time() - t:.0f}s', flush=True)


def around(samples=40):
    t = time.time()
    sc = begin(int(samples), True)
    cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam)
    cam.data.type, cam.data.panorama_type = 'PANO', 'EQUIRECTANGULAR'
    cam.location, cam.rotation_euler = spot(EYE[0], EYE[2], EYE[1]), (math.radians(90), 0, 0)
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


def see(x, h, z, face, name='see', samples=16, down=0.12):
    sc = begin(int(samples), True); x, h, z, face = float(x), float(h), float(z), float(face)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); cam.data.lens = 20
    way = turn(0, 0, -face).to_3x3() @ Vector((0, -1, -float(down))); cam.location = spot(x, z, h); cam.rotation_euler = way.to_track_quat('-Z', 'Y').to_euler()
    kit.render(os.path.join(WORK, name + '.png'), cam, (800, 450), int(samples))


def lift(img):
    """The other way round from quiet(): takes out single texels that are far darker than those round them. A dark line stays."""
    near = np.sort(np.stack([np.roll(img, (dy, dx), (0, 1)) for dy in (-1, 0, 1) for dx in (-1, 0, 1) if dx or dy]), 0)
    return np.maximum(img, near[2] * 0.9)


def pack():
    from PIL import Image
    code = lambda a: np.sqrt(np.clip(a * BRIGHT / TOP, 0, 1))
    def save(name, a): Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, name + '.png'), optimize=True)
    read = lambda n: np.load(os.path.join(WORK, n + '.npz'))['a'].astype(np.float32)
    raw = read('still'); cover = raw[..., 3] > 0.5; raw = raw[..., :3]
    # Many pieces are a texel or two: they lend their neighbours some light first, or they'd count as lost in the dark.
    near, all_ = bake.spread(raw, cover, 4), np.ones_like(cover)
    lit = np.stack([bake.denoise(lift(bake.quiet(near[..., i], all_)), cover) for i in range(3)], -1)
    print('Light', 'cover', cover.mean().round(2), 'mean', raw[cover].mean(0).round(3), '99%', np.percentile(raw[cover], 99, 0).round(2))
    save('Light', bake.spread(code(lit), cover, 8))
    a = read('air')
    # Inside the shelves it is dark: what stands on them is lit from the aisle.
    x, z = np.meshgrid((np.arange(AIR[0]) + 0.5) / AIR[0] * 2 * WIDE - WIDE, (np.arange(AIR[1]) + 0.5) / AIR[1] * DEEP)
    free = np.ones(x.shape, bool)
    walls = [(-WIDE, 0, -CORNER_FROM, COUNTER_TO), (CORNER_FROM, 0, WIDE, COUNTER_TO), (-WIDE, FRONT_FROM, -WIDE + SIDE, BACK_TO), (WIDE - SIDE, FRONT_FROM, WIDE, BACK_TO), (-WIDE, DEEP - REAR, WIDE, DEEP)]
    for r in ROWS: walls += [(r - ROW_HALF, h, r + ROW_HALF, h + 4.8) for h in HALVES] + [(r - COUNTER_HALF, COUNTER_FROM, r + COUNTER_HALF, COUNTER_TO)]
    for x0, z0, x1, z1 in walls: free &= ~((x > x0 - 0.1) & (x < x1 + 0.1) & (z > z0 - 0.1) & (z < z1 + 0.1))
    a = bake.spread(a, free, 12)
    for _ in range(2):
        q = np.pad(a, ((1, 1), (1, 1), (0, 0)), 'edge')
        a = (q[1:-1, 1:-1] * 4 + q[:-2, 1:-1] * 2 + q[2:, 1:-1] * 2 + q[1:-1, :-2] * 2 + q[1:-1, 2:] * 2 + q[:-2, :-2] + q[2:, 2:] + q[:-2, 2:] + q[2:, :-2]) / 16
    print('Air', a[free].mean(0).round(3), a.min().round(2), a.max().round(2)); save('Air', code(a))
    # Turned round so that the middle looks along Unity's +z, and u runs clockwise from above.
    save('Around', code(np.roll(read('around'), PANO[0] // 2, 1)))
    print({n: os.path.getsize(os.path.join(OUT, n + '.png')) >> 10 for n in ('Light', 'Air', 'Around')}, 'KB')


if __name__ == '__main__':
    dict(build=build, still=still, air=air, around=around, pack=pack, see=see)[sys.argv[1]](*sys.argv[2:])
