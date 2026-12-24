"""Lights the lab once, in Blender, so that Unity only has to add it up. In this order:

    python3 light.py build     the room with its light-map coordinates  -> work/lab.blend and Lab.fbx
    python3 light.py bake      its light (64 samples; a number after it asks for more) -> work/lab.npz
    python3 light.py pack      -> Light.png, Around.png

Two pictures come out, both as sqrt(light / 4):
  Light.png   the light on everything that never moves
  Around.png  what the room looks like all round from head height in the middle, for reflections
"""
import os, sys, time
from base import *
import bake  # Heist's: ../Heist/bake.py

SIZE, PANO, EYE, TOP = 2048, (1024, 512), 1.45, 4.0
BLEND = os.path.join(WORK, 'lab.blend')
BRIGHT = 1.25  # what the middle of the floor comes out as: 1 shows its paint as it was picked


def sizes(v, f):
    """How big each loose piece should be on the light map: the floor gets more of it, what's high up or small gets less."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9)
    np.minimum.at(lo, which, v); np.maximum.at(hi, which, v)
    d = hi - lo
    big, thick = d.max(1), np.sort(d, 1)[:, 1]
    k = np.full(count, 0.8)
    k[lo[:, 2] > 2.9] = 0.4
    k[big < 0.3] = 0.35
    k[thick < 0.12] = 0.4
    k[(hi[:, 2] < 0.02) & (thick > 0.4)] = 1.3
    k[(lo[:, 2] > 3.5) & (big > 5)] = 0.3
    return k[which][:, None].astype(np.float32)


def build():
    import lab, xatlas
    kit.clear()
    t = time.time()
    m = lab.Lab()
    print(f'modelled {time.time() - t:.0f}s', flush=True)
    whole = kit.Model('Lab')  # one mesh for each material
    for (part, mat), b in sorted(m.bins.items()):
        one = kit.Model('x'); one.bins[(part, mat)] = b
        whole.merge(one, Matrix.Identity(4), part='Lab')
    made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(whole.bins.items())]
    for o in made:
        tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        me.name = o.name
        o.modifiers.clear(); o.data = me
    gone = bake.seen([o for o in made if not o.name.endswith('_Glass')])
    print(f'{gone} hidden triangles taken out, {sum(len(o.data.polygons) for o in made)} left in {len(made)} meshes, {time.time() - t:.0f}s', flush=True)
    lit = [o for o in made if o.name.split('_')[-1] not in ('Glow', 'Screen', 'Glass')]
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
    lo, hi, p.texels_per_unit = 10.0, 200.0, 50.0
    for _ in range(8):
        atlas.generate(c, p)
        print(f'{p.texels_per_unit:.1f} texels a metre: {atlas.atlas_count} page(s), {atlas.chart_count} charts, {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if hi - lo < 2: break
        else:
            hi = p.texels_per_unit
            if hi - lo < 2:
                p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 200 else lo * 1.3
    for i, o in enumerate(lit):
        _, idx, uv = atlas.get_mesh(i)
        o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    for o in made:
        if 'Light' not in o.data.uv_layers: o.data.uv_layers.new(name='Light')
        o.data.uv_layers['UVMap'].active_render = True
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    root = bpy.data.objects.new('Lab', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('Lab', [root] + made)
    print('Lab.fbx', os.path.getsize(os.path.join(OUT, 'Lab.fbx')) >> 10, f'KB, {time.time() - t:.0f}s')


def light(samples):
    t = time.time()
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    sc = bake.cycles(samples)
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
    sc.cycles.use_light_tree = True
    for o in [o for o in bpy.data.objects if o.name.endswith('_Glass')]: o.hide_render = True
    out = {}
    cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam)
    cam.data.type, cam.data.panorama_type = 'PANO', 'EQUIRECTANGULAR'
    cam.location, cam.rotation_euler = (0, 0, EYE), (math.radians(90), 0, 0)
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = *PANO, 100
    sc.view_settings.view_transform = 'Raw'
    sc.render.image_settings.file_format, sc.render.image_settings.color_depth = 'OPEN_EXR', '16'
    sc.cycles.use_denoising, sc.cycles.samples = True, 48
    path = sc.render.filepath = os.path.join(WORK, 'around.exr')
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(path); im.colorspace_settings.name = 'Non-Color'
    out['around'] = bake.pixels(im)[:, :, :3].copy()
    print(f'panorama {time.time() - t:.0f}s', flush=True)
    for m in bpy.data.materials:  # every surface as dull paint: what counts is how much light arrives
        if m.use_nodes:
            for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']:
                b.inputs['Metallic'].default_value = 0; b.inputs['Specular IOR Level'].default_value = 0
    im = bpy.data.images.new('bake', SIZE, SIZE, float_buffer=True, alpha=True)
    im.colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials:
        if m.use_nodes:
            n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    sc.cycles.samples, sc.cycles.use_denoising = samples, False
    lit = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.split('_')[-1] not in ('Glow', 'Screen', 'Glass')]
    bpy.ops.object.select_all(action='DESELECT')
    for o in lit:
        o.select_set(True); o.data.uv_layers.active = o.data.uv_layers['Light']
    bpy.context.view_layer.objects.active = lit[0]
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
    out['light'] = bake.pixels(im).copy()
    # How bright the middle of the floor is, from its own texels.
    fl = [o for o in lit if o.name.startswith('Lab_Floor')][0].data
    v = np.empty(len(fl.vertices) * 3, np.float32); fl.vertices.foreach_get('co', v); v = v.reshape(-1, 3)
    i = np.empty(len(fl.loops), np.int32); fl.loops.foreach_get('vertex_index', i)
    uv = np.empty(len(fl.loops) * 2, np.float32); fl.uv_layers['Light'].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)
    near = (np.abs(v[i][:, 0]) < 3) & (np.abs(v[i][:, 1]) < 2.5) & (v[i][:, 2] < 0.01)
    at_ = np.clip((uv[near] * SIZE).astype(int), 0, SIZE - 1)
    some = out['light'][at_[:, 1], at_[:, 0]]
    out['floor'] = np.array([np.median(some[some[:, 3] > 0.5][:, :3].mean(1))])
    print(f'baked {time.time() - t:.0f}s, floor {out["floor"][0]:.3f}', flush=True)
    np.savez_compressed(os.path.join(WORK, 'lab.npz'), **{k: v.astype(np.float16) for k, v in out.items()})


def seen(grey, cover):
    """Leaves out texels that something lies on, such as the lines on the floor, and lone dark ones: what's next to them is right for them too."""
    good = cover & (grey > 0.004)
    near = np.stack([np.where(np.roll(good, (dy, dx), (0, 1)), np.roll(grey, (dy, dx), (0, 1)), np.nan) for dy in range(-2, 3) for dx in range(-2, 3)])
    with np.errstate(all='ignore'):
        import warnings; warnings.simplefilter('ignore')
        return good & ~(grey < 0.82 * np.nanmedian(near, 0))


def smooth(img, cover, reach=4, eps=0.012):
    """A guided filter: evens out what the few samples left, and keeps the edges of shadows."""
    from scipy.ndimage import uniform_filter
    c = cover.astype(np.float32); size = reach * 2 + 1
    n = np.maximum(uniform_filter(c, size), 1e-4)
    mean = lambda a: uniform_filter(a * c, size) / n
    m = mean(img); var = np.maximum(mean(img * img) - m * m, 0)
    a = var / (var + eps * np.maximum(m, 0.05) ** 2)
    return np.where(cover, mean(a) * img + mean(m * (1 - a)), img)


def pack():
    from PIL import Image
    code = lambda a: np.sqrt(np.clip(a / TOP, 0, 1))
    def save(name, a):
        Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, name + '.png'), optimize=True)
    d = np.load(os.path.join(WORK, 'lab.npz'))
    k = BRIGHT / float(d['floor'][0])
    raw, cover = d['light'][..., :3].astype(np.float32) * k, d['light'][..., 3] > 0.5
    print('covered up or speckled:', (good := seen(raw.mean(-1), cover)).sum() / cover.sum())
    raw = bake.spread(raw, good)
    lit = np.stack([smooth(bake.denoise(bake.quiet(raw[..., i], cover), cover), cover) for i in range(3)], -1)
    print(f'x{k:.2f}, cover', cover.mean().round(2), 'mean light', raw[cover].mean(0), '99%', np.percentile(raw[cover], 99, 0))
    save('Light', bake.spread(code(lit), cover))
    # The middle of the picture looks along Unity's -z: turned round so that it looks along +z, and u runs clockwise from above.
    save('Around', code(np.roll(d['around'].astype(np.float32) * k, PANO[0] // 2, 1)))
    print({n: os.path.getsize(os.path.join(OUT, n + '.png')) >> 10 for n in ('Light', 'Around')}, 'KB')


if __name__ == '__main__':
    what = sys.argv[1]
    build() if what == 'build' else pack() if what == 'pack' else light(int(sys.argv[2]) if len(sys.argv) > 2 else 64)
