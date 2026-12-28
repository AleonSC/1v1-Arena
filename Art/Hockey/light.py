"""Lights the arcade once, in Blender, so that Unity only has to add it up. In this order:

    python3 light.py build     table and room with their light-map coordinates  -> work/arcade.blend and Arcade.fbx
    python3 light.py room      \\  one light set each (they can run side by side) -> work/
    python3 light.py table     /
    python3 light.py pack      -> Light.png, Strips.png, Around.png

Three pictures come out, all as sqrt(light / 6):
  Light.png   the light of everything in the room that is always on, in colour, on everything that never moves
  Strips.png  what the game turns up and down: the red end's lamps in red, the blue end's in green, the lamps over the table in blue
  Around.png  what the room looks like all round from the middle of the table, for reflections
"""
import os, sys, time
from base import *
import bake  # Heist's: ../Heist/bake.py

SIZE, HALF = 2048, 1024
PANO, EYE = (2048, 1024), 0.45
TOP = 6.0
BLEND = os.path.join(WORK, 'arcade.blend')
LAMP = 9.0  # how brightly a neon tube shines


def sizes(v, f):
    """How big each loose piece should be on the light map: the table gets more of it, what's high up or small gets less."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9)
    np.minimum.at(lo, which, v); np.maximum.at(hi, which, v)
    d, mid = hi - lo, (hi + lo) / 2
    big, thick = d.max(1), np.sort(d, 1)[:, 1]
    k = np.full(count, 0.8)
    k[lo[:, 2] > 1.0] = 0.35
    k[big < 0.12] = 0.4
    k[(big > 3) & (thick > 3) & (hi[:, 2] < 0)] = 1.0
    table = (np.abs(mid[:, 0]) < HALF_W + 0.3) & (np.abs(mid[:, 1]) < HALF_L + 0.55) & (hi[:, 2] < 0.7) & (big < 4)
    k[table & (big > 0.4)] = 1.7
    k[table & (lo[:, 2] > -0.03) & (big > 0.4)] = 2.4
    return k[which][:, None].astype(np.float32)


def build():
    import table, room, xatlas
    kit.clear()
    t = time.time()
    m = Model_of(table.Table(), room.Room())
    made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(m.bins.items())]
    for o in made:
        tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        me.name = o.name
        o.modifiers.clear(); o.data = me
    gone = bake.seen([o for o in made if not o.name.endswith('_Glass')])
    print(f'{gone} hidden triangles taken out, {sum(len(o.data.polygons) for o in made)} left in {len(made)} meshes, {time.time() - t:.0f}s', flush=True)
    # Lamps and screens shine by themselves, so they need no light on them.
    lit = [o for o in made if o.name.split('_')[-1] not in ('Glow', 'Screen', 'Glass', 'Board')]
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
    lo, hi, p.texels_per_unit = 10.0, 200.0, 60.0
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
    ice = [kit.build('Ice_Ice', b, 'Ice') for b in table.Ice().bins.values()][0]
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    root = bpy.data.objects.new('Arcade', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('Arcade', [root] + made)
    print('Arcade.fbx', os.path.getsize(os.path.join(OUT, 'Arcade.fbx')) >> 10, f'KB, {time.time() - t:.0f}s')


def Model_of(tab, rm):
    """The table keeps its parts apart from the room's, because the ice mirrors them."""
    m = kit.Model('Arcade')
    for model, name in ((tab, 'Table'), (rm, 'Room')):
        for (part, mat), b in model.bins.items():
            m.bins[(part if part.startswith('Board') else name, mat)] = b
    return m


def shine(which):
    """What gives light in this set, and only that. In the table's set the ends are told apart by colour, on grey surfaces."""
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        nt = m.node_tree
        b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED']
        if not b: continue
        b = b[0]
        color, strength = b.inputs['Emission Color'], b.inputs['Emission Strength']
        if m.name == 'Glow':
            col = [n for n in nt.nodes if n.type == 'VERTEX_COLOR'][0]
            def among(lo, hi):
                a = nt.nodes.new('ShaderNodeMath'); a.operation = 'GREATER_THAN'; a.inputs[1].default_value = lo; nt.links.new(col.outputs['Alpha'], a.inputs[0])
                c = nt.nodes.new('ShaderNodeMath'); c.operation = 'LESS_THAN'; c.inputs[1].default_value = hi; nt.links.new(col.outputs['Alpha'], c.inputs[0])
                k = nt.nodes.new('ShaderNodeMath'); k.operation = 'MULTIPLY'; nt.links.new(a.outputs[0], k.inputs[0]); nt.links.new(c.outputs[0], k.inputs[1])
                return k.outputs[0]
            if which == 'room':
                k = nt.nodes.new('ShaderNodeMath'); k.operation = 'MULTIPLY'; k.inputs[1].default_value = LAMP
                nt.links.new(among(-0.1, 0.1), k.inputs[0]); nt.links.new(k.outputs[0], strength)
            else:
                k = nt.nodes.new('ShaderNodeCombineColor')
                nt.links.new(among(0.15, 0.35), k.inputs[0]); nt.links.new(among(0.4, 0.6), k.inputs[1])
                nt.links.new(k.outputs[0], color); strength.default_value = LAMP
            for l in list(b.inputs['Base Color'].links): nt.links.remove(l)
            b.inputs['Base Color'].default_value = (0, 0, 0, 1)
        elif which == 'table':
            strength.default_value = 0
            if b.inputs['Base Color'].links:
                g = nt.nodes.new('ShaderNodeRGBToBW'); nt.links.new(b.inputs['Base Color'].links[0].from_socket, g.inputs[0]); nt.links.new(g.outputs[0], b.inputs['Base Color'])
        elif m.name in ('Board', 'Ice'):
            strength.default_value = 0
    if which == 'table':
        for y in (LAMPS, -LAMPS):
            l = bpy.data.lights.new('L', 'SPOT')
            l.energy, l.spot_size, l.spot_blend, l.shadow_soft_size, l.color = 46, math.radians(66), 0.7, 0.12, (0, 0, 1)
            o = bpy.data.objects.new('L', l); o.location = (0, y, 2.2); bpy.context.scene.collection.objects.link(o)


def one(which, samples):
    t = time.time()
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    # The pictures were found again by their paths; make sure of how they're read.
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    shine(which)
    sc = bake.cycles(samples)
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
    sc.cycles.use_light_tree = True
    out = {}
    glass = [o for o in bpy.data.objects if o.name.endswith('_Glass')]
    for o in glass: o.hide_render = True
    if which == 'room':
        cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam)
        cam.data.type, cam.data.panorama_type = 'PANO', 'EQUIRECTANGULAR'
        cam.location, cam.rotation_euler = (0, 0, EYE), (math.radians(90), 0, 0)  # the middle looks along +y, which is Player 1's end
        sc.camera = cam
        sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = *PANO, 100
        sc.view_settings.view_transform = 'Raw'
        sc.render.image_settings.file_format, sc.render.image_settings.color_depth = 'OPEN_EXR', '16'
        sc.cycles.use_denoising, sc.cycles.samples = True, 40
        # The table is left out: the ice mirrors it by itself, sharply.
        mine = [o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('Room')]
        for o in mine: o.hide_render = True
        path = sc.render.filepath = os.path.join(WORK, 'around.exr')
        bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(path); im.colorspace_settings.name = 'Non-Color'
        out['around'] = bake.pixels(im)[:, :, :3].copy()
        for o in mine: o.hide_render = False
        for o in glass: o.hide_render = True
        print(which, f'panorama {time.time() - t:.0f}s', flush=True)
    for m in bpy.data.materials:  # every surface as dull paint: what counts is how much light arrives
        if m.use_nodes:
            for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']:
                b.inputs['Metallic'].default_value = 0; b.inputs['Specular IOR Level'].default_value = 0
    size = SIZE if which == 'room' else HALF
    im = bpy.data.images.new('bake', size, size, float_buffer=True, alpha=True)
    im.colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials:
        if m.use_nodes:
            n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    sc.cycles.samples = samples
    lit = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.split('_')[-1] not in ('Glow', 'Screen', 'Glass', 'Board', 'Ice')]
    bpy.ops.object.select_all(action='DESELECT')
    for o in lit:
        o.select_set(True); o.data.uv_layers.active = o.data.uv_layers['Light']
    bpy.context.view_layer.objects.active = lit[0]
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
    out['light'] = bake.pixels(im).copy()
    print(which, f'baked {time.time() - t:.0f}s', flush=True)
    np.savez_compressed(os.path.join(WORK, which + '.npz'), **{k: v.astype(np.float16) for k, v in out.items()})


def pack():
    from PIL import Image
    bake.TOP = TOP
    code = lambda a: np.sqrt(np.clip(a / TOP, 0, 1))
    def save(name, a, quality=None):
        a = (np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8)
        Image.fromarray(a, 'RGB').save(os.path.join(OUT, name + '.png'), optimize=True)
    for which, name in (('room', 'Light'), ('table', 'Strips')):
        d = np.load(os.path.join(WORK, which + '.npz'))
        raw, cover = d['light'][..., :3].astype(np.float32), d['light'][..., 3] > 0.5
        lit = np.stack([bake.denoise(bake.quiet(raw[..., i], cover), cover) for i in range(3)], -1)
        print(name, 'cover', cover.mean().round(2), 'mean light', raw[cover].mean(0), '99%', np.percentile(raw[cover], 99, 0))
        save(name, bake.spread(code(lit), cover))
    a = np.load(os.path.join(WORK, 'room.npz'))['around'].astype(np.float32)
    # The middle of the picture looks along Unity's -z: turned round so that it looks along +z, and u runs clockwise from above.
    save('Around', code(np.roll(a, PANO[0] // 2, 1)))
    print({n: os.path.getsize(os.path.join(OUT, n + '.png')) >> 10 for n in ('Light', 'Strips', 'Around')}, 'KB')


if __name__ == '__main__':
    what = sys.argv[1]
    build() if what == 'build' else pack() if what == 'pack' else one(what, int(sys.argv[2]) if len(sys.argv) > 2 else 64)
