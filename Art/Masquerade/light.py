"""Lights the ballroom once, in Blender, so that Unity only has to look it up. In this order:

    python3 light.py build     everything that stands still, with its light-map coordinates  -> work/ball.blend and Ball.fbx
    python3 light.py around    what the room looks like all round from its middle            \\
    python3 light.py air       the light at chest height, all over the floor                  } side by side if you like
    python3 light.py still     the light on everything that never moves                      /
    python3 light.py pack      -> Light.png, Around.png, Air.png

All three come out as sqrt(light / 6).
"""
import sys, time
from base import *
import bake  # Heist's: ../Heist/bake.py
import ball

SIZE, TOP = 2048, 6.0
PANO, EYE = (1024, 512), 1.6
AIR = (96, 56)            # over 24 x 14 metres, from corner to corner of the floor and a little past the front
BLEND = os.path.join(WORK, 'ball.blend')
SHINING = ('Glow', 'Sky')


def sizes(v, f):
    """How big each loose piece should be on the light map: the floor and what stands on it get more, what's high up or small gets less."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9)
    np.minimum.at(lo, which, v); np.maximum.at(hi, which, v)
    big = (hi - lo).max(1)
    k = np.full(count, 1.0)
    k[lo[:, 2] > 3.2] = 0.5
    k[lo[:, 2] > 4.3] = 0.3
    k[big < 0.15] = 0.45
    k[(hi[:, 2] < 0.03) & (lo[:, 2] > -0.01)] = 1.25
    k[(lo[:, 2] < -0.3) & (big > 5)] = 0.4
    return k[which][:, None].astype(np.float32)


def build():
    import xatlas
    kit.clear()
    t = time.time()
    m = ball.Still()
    made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(m.bins.items())]
    for o in made:
        tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        me.name = o.name
        o.modifiers.clear(); o.data = me
    gone = bake.seen(made)
    print(f'{gone} hidden triangles taken out, {sum(len(o.data.polygons) for o in made)} left in {len(made)} meshes, {time.time() - t:.0f}s', flush=True)
    lit = [o for o in made if o.name.split('_')[-1] not in SHINING]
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
    lo, hi, p.texels_per_unit = 8.0, 200.0, 36.0
    for _ in range(8):
        atlas.generate(c, p)
        print(f'{p.texels_per_unit:.1f} texels a metre: {atlas.atlas_count} page(s), {atlas.chart_count} charts, {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if hi - lo < 1.5: break
        else:
            hi = p.texels_per_unit
            if hi - lo < 1.5:
                p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 200 else lo * 1.25
    for i, o in enumerate(lit):
        _, idx, uv = atlas.get_mesh(i)
        o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    for o in made:
        if 'Light' not in o.data.uv_layers: o.data.uv_layers.new(name='Light')
        o.data.uv_layers['UVMap'].active_render = True
    root = bpy.data.objects.new('Ball', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('Ball', [root] + made)
    print('Ball.fbx', os.path.getsize(os.path.join(OUT, 'Ball.fbx')) >> 10, f'KB, {time.time() - t:.0f}s', flush=True)
    # What only gives or takes light comes in after the export.
    for x in (ball.Lid(), ball.Flowers()):
        for (part, mat), b in sorted(x.bins.items()): kit.build(f'{x.name}_{mat}', b, mat)
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)


def begin(samples):
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    sc = bake.cycles(samples)
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
    sc.cycles.use_light_tree = True
    # The candles' own light, from balls the size of a chandelier: thousands of tiny flames would only make grain.
    def bulb(p, watt, size, color):
        l = bpy.data.lights.new('L', 'POINT'); l.energy, l.shadow_soft_size, l.color = watt, size, color
        o = bpy.data.objects.new('L', l); o.location = spot(*p); sc.collection.objects.link(o); o.visible_camera = o.visible_glossy = False
    for x, y in ball.CHANDELIERS: bulb((x, y, 4.3), 560, 0.55, (1, 0.72, 0.42))
    for x in ball.SCONCES: bulb((x, 5.85, 2.35), 26, 0.12, (1, 0.62, 0.3))
    for s in (-1, 1): bulb((s * 14.2, 1.0, 2.5), 60, 0.25, (1, 0.62, 0.32))
    bulb((ball.PAINTING[0], 5.7, 3.35), 9, 0.1, (1, 0.8, 0.5))
    # The moon, through the windows.
    l = bpy.data.lights.new('Moon', 'SUN'); l.energy, l.angle, l.color = 3.0, math.radians(1.6), (0.42, 0.6, 1)
    o = bpy.data.objects.new('Moon', l); sc.collection.objects.link(o)
    o.rotation_euler = (Vector(spot(0.32, -1.0, -0.95))).to_track_quat('-Z', 'Y').to_euler()
    for o in bpy.data.objects:  # the night behind the panes must not stand in its way
        if o.name.endswith('_Sky'): o.visible_shadow = o.visible_diffuse = False
    for m in bpy.data.materials:
        if m.name == 'Glow': [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0].inputs['Emission Strength'].default_value = 14
    return sc


def around():
    t = time.time()
    sc = begin(72)
    for o in bpy.data.objects:
        if o.name.endswith('_Glow'): o.visible_diffuse = False
        if o.name.startswith('Lid_') and o.name.split('_')[1] in ('Gold', 'Paint', 'Glow'):  # the chandelier overhead: MaskedDeep.shader shows its candles where they belong
            me = o.data; bm = kit.bmesh.new(); bm.from_mesh(me)
            kit.bmesh.ops.delete(bm, geom=[v for v in bm.verts if abs(v.co.x) < 3], context='VERTS'); bm.to_mesh(me); bm.free()
        # The game mirrors what stands on the floor by itself, sharply.
        if o.name.split('_')[0] in ('Props', 'Flowers', 'Floor'): o.visible_camera = o.name.startswith('Floor')
    cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam)
    cam.data.type, cam.data.panorama_type = 'PANO', 'EQUIRECTANGULAR'
    cam.location, cam.rotation_euler = (0, 0, EYE), (math.radians(90), 0, 0)  # the middle looks along +y: towards the camera, in the game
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


def dull():
    """Every surface as dull paint: what counts is how much light arrives. Flames don't count, the lamps stand in for them."""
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


def air(samples=512):
    t = time.time()
    sc = begin(samples); dull()
    me = bpy.data.meshes.new('air')
    # Left to right and front to back as the game sees it.
    me.from_pydata([spot(-12, -7.5, 1.15), spot(12, -7.5, 1.15), spot(12, 6.5, 1.15), spot(-12, 6.5, 1.15)], [], [(0, 1, 2, 3)])
    me.uv_layers.new(name='Light').data.foreach_set('uv', [0, 0, 1, 0, 1, 1, 0, 1])
    sheet = bpy.data.objects.new('air', me); sc.collection.objects.link(sheet)
    mat = bpy.data.materials.new('air'); mat.use_nodes = True; me.materials.append(mat)
    for k in ('visible_diffuse', 'visible_glossy', 'visible_transmission', 'visible_shadow', 'visible_volume_scatter'): setattr(sheet, k, False)
    np.savez_compressed(os.path.join(WORK, 'air.npz'), a=onto([sheet], picture(*AIR))[:, :, :3].astype(np.float16))
    print(f'air {time.time() - t:.0f}s', flush=True)


def still(samples=64):
    t = time.time()
    begin(samples); dull()
    lit = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.split('_')[0] in ('Floor', 'Room', 'Props', 'Night') and o.name.split('_')[-1] not in SHINING]
    np.savez_compressed(os.path.join(WORK, 'still.npz'), a=onto(lit, picture(SIZE, SIZE)).astype(np.float16))
    print(f'still {time.time() - t:.0f}s', flush=True)


def pack():
    from PIL import Image
    code = lambda a: np.sqrt(np.clip(a / TOP, 0, 1))

    def save(name, a):
        Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, name + '.png'), optimize=True)
    read = lambda n: np.load(os.path.join(WORK, n + '.npz'))['a'].astype(np.float32)
    raw = read('still'); cover = raw[..., 3] > 0.5; raw = raw[..., :3]
    lit = np.stack([bake.denoise(bake.quiet(raw[..., i], cover), cover) for i in range(3)], -1)
    print('cover', cover.mean().round(2), 'mean light', raw[cover].mean(0).round(3), '99%', np.percentile(raw[cover], 99, 0).round(2))
    save('Light', bake.spread(code(lit), cover))
    a = read('air')
    for _ in range(3):  # no grain on the guests
        q = np.pad(a, ((1, 1), (1, 1), (0, 0)), 'edge')
        a = (q[1:-1, 1:-1] * 4 + q[:-2, 1:-1] * 2 + q[2:, 1:-1] * 2 + q[1:-1, :-2] * 2 + q[1:-1, 2:] * 2 + q[:-2, :-2] + q[2:, 2:] + q[:-2, 2:] + q[2:, :-2]) / 16
    print('air', a.mean((0, 1)).round(3), a.max().round(2))
    save('Air', code(a))
    # The middle of the picture looks along Unity's -z: turned round so that it looks along +z, and u runs clockwise from above.
    save('Around', code(np.roll(read('around'), PANO[0] // 2, 1)))
    print({n: os.path.getsize(os.path.join(OUT, n + '.png')) >> 10 for n in ('Light', 'Around', 'Air')}, 'KB')


if __name__ == '__main__':
    dict(build=build, around=around, air=air, still=still, pack=pack)[sys.argv[1]](*[int(a) for a in sys.argv[2:]])
