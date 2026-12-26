"""Lights the house once, in Blender, so that Unity only has to add it up. In this order:

    python3 light.py build     the house with its light-map coordinates -> work/house.blend and House.fbx
    python3 light.py room      \\  one light set each (they can run side by side) -> work/
    python3 light.py lava      /
    python3 light.py pack      -> Light.png, Heat.png, AirRoom.png, AirHeat.png
    python3 light.py map       -> Map.png: how far the nearest thing that stands in the lava is

All light is kept as sqrt(light / 4):
  Light.png    lamps, moon and all, in colour, on everything that never moves
  Heat.png     what the lava gives: red the bedroom's, green the rest upstairs and on the stairs, blue downstairs
  AirRoom.png  the light of the room on something at chest height that faces up; the lower half of the picture is downstairs
  AirHeat.png  the lava's light there: red and green from below (the bedroom's, all others'), blue from above
"""
import time
from base import *
import bake  # Heist's
import house

SIZE, TOP = 2048, 4.0
BLEND = os.path.join(WORK, 'house.blend')
DARK = ('Glow', 'Shade', 'Sky')
# The floor plan that the pictures from above cover: x and z from here, metres. LavaLight.cginc has the same.
FROM, SPAN = (-15.5, -7.0), (38.4, 36.0)
AIR = (192, 180)
MAP = (768, 720)


def scene(): kit.clear(); m = house.Everything(); return m, [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(m.bins.items())]


def sizes(v, f, part):
    """How big each loose piece should be on the light map: walls less than what stands in front of them, ceilings and trinkets least."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9)
    np.minimum.at(lo, which, v); np.maximum.at(hi, which, v)
    d = hi - lo; big, thick = d.max(1), np.sort(d, 1)[:, 1]; k = np.full(count, 1.0)
    k[thick < 0.12] = 0.7; k[big < 0.35] = 0.6; k[big < 0.1] = 0.35
    k[(np.sort(d, 1)[:, 0] < 0.002) & (thick > 0.6)] = 0.5  # wallpaper
    top = np.where(hi[:, 2] > house.U + 0.5, house.U + house.TALL, house.TALL); k[lo[:, 2] > top - 0.4] = 0.3
    return k[which][:, None].astype(np.float32)


def build():
    import xatlas
    t = time.time(); m, made = scene()
    for o in made: tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made: me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
    gone = bake.seen([o for o in made if not o.name.startswith('Sky')])
    print(f'{gone} hidden triangles taken out, {sum(len(o.data.polygons) for o in made)} left in {len(made)} meshes, {time.time() - t:.0f}s', flush=True)
    lit = [o for o in made if o.name.split('_')[-1] not in DARK]; atlas = xatlas.Atlas()
    for o in lit:
        me = o.data; v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f)
        v, f = v.reshape(-1, 3), f.reshape(-1, 3); atlas.add_mesh(v * sizes(v, f, o.name), f)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions(); c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0
    p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE, 2, True, True; lo, hi, p.texels_per_unit = 5.0, 200.0, 26.0
    for _ in range(9):
        atlas.generate(c, p); print(f'{p.texels_per_unit:.1f} texels a metre: {atlas.atlas_count} page(s), {atlas.chart_count} charts, {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if hi - lo < 1: break
        else:
            hi = p.texels_per_unit
            if hi - lo < 1: p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 200 else lo * 1.3
    for i, o in enumerate(lit): _, idx, uv = atlas.get_mesh(i); o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    for o in made:
        if 'Light' not in o.data.uv_layers: o.data.uv_layers.new(name='Light')
        o.data.uv_layers['UVMap'].active_render = True
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    root = bpy.data.objects.new('House', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('House', [root] + made); print('House.fbx', os.path.getsize(os.path.join(OUT, 'House.fbx')) >> 10, f'KB, {time.time() - t:.0f}s')


def lamp(kind, at_, power, size, col, to=None):
    l = bpy.data.lights.new('L', kind); l.energy, l.color = power, col
    if kind == 'AREA':
        if isinstance(size, tuple): l.shape, l.size, l.size_y = 'RECTANGLE', *size
        else: l.size = size
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new('L', l); o.location = at_; bpy.context.scene.collection.objects.link(o)
    if to is not None: o.rotation_euler = (to - o.location).to_track_quat('-Z', 'Y').to_euler()
    o.visible_camera = o.visible_glossy = False
    return o


HOT = 2.2  # how much light leaves the lava


def molten(tones):
    """The lava as light. tones: for the bedroom's, the rest upstairs with the stairs, and downstairs."""
    b = house.Lava().bins[('Lava', 'Glow')]; out = []
    for i, tone in enumerate(tones):
        v, f = [], []
        for face in b['f']:
            p = [Vector(b['v'][k]) for k in face]; c = sum(p, Vector()) / len(p)
            n = (p[1] - p[0]).cross(p[-1] - p[0]); c_z = -c.y
            which = 0 if c.z > house.U - 0.3 and c_z < 22.02 and -c.x < 5 else 1 if c.z > 0.02 else 2
            if which == i: f.append([len(v) + k for k in range(len(p))]); v += [tuple(q) for q in p]
        me = bpy.data.meshes.new('Molten'); me.from_pydata(v, [], f); o = bpy.data.objects.new('Molten%d' % i, me); bpy.context.scene.collection.objects.link(o)
        mat = bpy.data.materials.new('Molten%d' % i); mat.use_nodes = True; nt = mat.node_tree; nt.nodes.clear(); e = nt.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value = (*tone, 1); e.inputs[1].default_value = HOT
        out_ = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(e.outputs[0], out_.inputs[0]); mat.cycles.emission_sampling = 'FRONT_BACK'; me.materials.append(mat); out.append(o)
    return out


def one(which, samples):
    t = time.time(); bpy.ops.wm.open_mainfile(filepath=BLEND)
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    sc = bake.cycles(samples); sc.cycles.use_light_tree = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
    for o in bpy.data.objects:
        if o.name.startswith('Sky'): o.hide_render = True
        if o.name.split('_')[-1] in ('Glow', 'Shade'): o.visible_shadow = False
    for m in bpy.data.materials:  # every surface as dull paint: what counts is how much light arrives
        if not m.use_nodes: continue
        nt = m.node_tree
        for b in [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED']:
            b.inputs['Metallic'].default_value = 0; b.inputs['Specular IOR Level'].default_value = 0; b.inputs['Emission Strength'].default_value = 0
            if which == 'lava' and b.inputs['Base Color'].links:  # three lights told apart by colour, on grey surfaces
                g = nt.nodes.new('ShaderNodeRGBToBW'); nt.links.new(b.inputs['Base Color'].links[0].from_socket, g.inputs[0]); nt.links.new(g.outputs[0], b.inputs['Base Color'])
    if which == 'lava': molten(((1, 0, 0), (0, 1, 0), (0, 0, 1)))
    else:
        for _, kind, p, e, s, c, to in house.lights(): lamp(kind, p, e, s, c, to)
        for o in molten(((0, 0, 0),) * 3):  # it swallows the lamps' light
            pass
    out = {}
    im = bpy.data.images.new('bake', SIZE, SIZE, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials:
        if m.use_nodes and not m.name.startswith('Molten'): n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    # Four sheets that nothing but the bake can see: chest height on both floors, facing up and down.
    sheets = []
    for floor in (0, 1):
        for up in (1, 0):
            pic = bpy.data.images.new(f'air{floor}{up}', *AIR, float_buffer=True); pic.colorspace_settings.name = 'Non-Color'; y = 1.0 + floor * house.U
            (x0, z0), (w, d) = FROM, SPAN; q = [spot(x0, z0, y), spot(x0 + w, z0, y), spot(x0 + w, z0 + d, y), spot(x0, z0 + d, y)]; uv = [(0, 0), (1, 0), (1, 1), (0, 1)]
            me = bpy.data.meshes.new('air'); me.from_pydata([tuple(p) for p in q], [], [(0, 1, 2, 3)]); me.update()
            if (me.polygons[0].normal.z > 0) != bool(up): me.flip_normals(); me.update()
            me.uv_layers.new(name='Light').data.foreach_set('uv', [c for l in me.loops for c in uv[l.vertex_index]])
            o = bpy.data.objects.new('air', me); sc.collection.objects.link(o); mat = bpy.data.materials.new('air'); mat.use_nodes = True
            n = mat.node_tree.nodes.new('ShaderNodeTexImage'); n.image = pic; mat.node_tree.nodes.active = n; me.materials.append(mat)
            for k in ('visible_diffuse', 'visible_glossy', 'visible_transmission', 'visible_shadow', 'visible_volume_scatter', 'visible_camera'): setattr(o, k, False)
            sheets.append((o, pic))
    lit = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.split('_')[-1] not in DARK and not o.name.startswith(('Molten', 'air')) and not o.hide_render]
    def take(objs):
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs: o.select_set(True); o.data.uv_layers.active = o.data.uv_layers['Light']
        bpy.context.view_layer.objects.active = objs[0]; bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
    sc.cycles.samples = 200
    for o, pic in sheets: take([o]); out[pic.name] = bake.pixels(pic).astype(np.float16); o.hide_render = True
    print(which, f'air {time.time() - t:.0f}s', flush=True); sc.cycles.samples = samples; take(lit); out['light'] = bake.pixels(im).astype(np.float16)
    np.savez_compressed(os.path.join(WORK, which + '.npz'), **out); print(which, f'baked {time.time() - t:.0f}s', flush=True)


def save(name, a):
    from PIL import Image
    Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, name + '.png'), optimize=True); print(name, a.shape, os.path.getsize(os.path.join(OUT, name + '.png')) >> 10, 'KB', flush=True)


def open_air(floor):
    """Where on the sheets it isn't inside a wall or a piece of furniture."""
    (x0, z0), (w, d) = FROM, SPAN; nx, nz = AIR; X, Z = np.meshgrid(x0 + (np.arange(nx) + 0.5) * w / nx, z0 + (np.arange(nz) + 0.5) * d / nz); y = 1.0 + floor * house.U; free = np.zeros(X.shape, bool); gap = 0.12
    for r in house.ROOMS.values():
        (a, lo, p), (b, hi, q) = r['from'], r['to']
        if lo < y < hi: free |= (X > a + gap) & (X < b - gap) & (Z > p + gap) & (Z < q - gap)
    for s in house.PLAN['solids']:
        if s['name'] in ('Train', 'Vacuum', 'Roller') or not s['at'][1] - s['half'][1] < y < s['at'][1] + s['half'][1] + 0.05: continue
        a = math.radians(s['turn']); dx, dz = X - s['at'][0], Z - s['at'][2]; u, v = dx * math.cos(a) - dz * math.sin(a), dx * math.sin(a) + dz * math.cos(a); free &= (np.abs(u) > s['half'][0] + gap) | (np.abs(v) > s['half'][2] + gap)
    if floor == 0: st = house.PLAN['stairs']; free &= ~((X > st['left'] - 0.2) & (X < st['right'] + 0.2) & (Z > st['to'] + 0.8))
    return free


def even(lit, cover):
    """A ceiling's light changes slowly, and its colour even more so: whatever else is there on a big piece is noise."""
    from scipy.ndimage import gaussian_filter, label, find_objects
    names, _ = label(cover); lit = lit.copy()
    for i, box in enumerate(find_objects(names)):
        mine = names[box] == i + 1
        if mine.sum() < 4000 or min(mine.shape) < 24: continue
        w = mine.astype(np.float32); blur = lambda a, r: gaussian_filter(a * w, r) / np.maximum(gaussian_filter(w, r), 1e-4)
        part = lit[box]; total = np.maximum(blur(part.mean(-1), 0.8), 1e-6); wide = np.maximum(blur(part.mean(-1), 9), 1e-6)
        part[mine] = np.stack([blur(part[..., k], 9) / wide * total for k in range(3)], -1)[mine]
    return lit


def pack():
    code = lambda a: np.sqrt(np.clip(a / TOP, 0, 1)); D = {k: np.load(os.path.join(WORK, k + '.npz')) for k in ('room', 'lava')}
    for which, name in (('room', 'Light'), ('lava', 'Heat')):
        d = D[which]['light']; raw, cover = d[..., :3].astype(np.float32), d[..., 3] > 0.5; lit = even(np.stack([bake.denoise(bake.quiet(raw[..., i], cover), cover) for i in range(3)], -1), cover)
        print(which, 'cover', cover.mean().round(2), 'mean', raw[cover].mean(0).round(3), '99%', np.percentile(raw[cover], 99, 0).round(2)); save(name, bake.spread(code(lit), cover))
    from scipy.ndimage import gaussian_filter
    soft = lambda a: np.stack([gaussian_filter(np.minimum(a[..., i], np.percentile(a[..., i], 99.7)), 0.7) for i in range(3)], -1); free = [open_air(0), open_air(1)]; get = lambda k, n: soft(bake.spread(D[k][n][..., :3].astype(np.float32), free[int(n[3])], 14))
    both = lambda f: np.concatenate([f(0), f(1)], 0)
    save('AirRoom', code(both(lambda i: get('room', f'air{i}1'))))
    def heat(i): lo, hi = get('lava', f'air{i}0'), get('lava', f'air{i}1'); return np.stack([lo[..., 0], lo[..., 1] + lo[..., 2], hi.sum(-1)], -1)
    save('AirHeat', code(both(heat))); print('air', [D[k][n][..., :3].astype(np.float32).mean((0, 1)).round(3).tolist() for k in D for n in ('air01', 'air00', 'air11', 'air10')])


def map_():
    """Map.png: 0 to 0.8 m from whatever stands in it or round it, red upstairs, green downstairs; blue: how far down the wall of a doorstep or box is, for the crust."""
    P = PLAN = house.PLAN; (x0, z0), (w, d) = FROM, SPAN; nx, nz = MAP; X, Z = np.meshgrid(x0 + (np.arange(nx) + 0.5) * w / nx, z0 + (np.arange(nz) + 0.5) * d / nz); out = []
    for y in (house.U, 0.0):
        far = np.full(X.shape, 9.0)
        for s in PLAN['solids']:
            low = s['at'][1] - s['half'][1]
            if s['name'] in ('Train', 'Vacuum', 'Roller', 'Shelf') or 'Box' in s['name'] and len(s['name']) == 4 or s['name'].startswith('Raft') or not y - 0.1 <= low <= y + 0.12: continue
            a = math.radians(s['turn']); dx, dz = X - s['at'][0], Z - s['at'][2]; u, v = dx * math.cos(a) - dz * math.sin(a), dx * math.sin(a) + dz * math.cos(a)
            if s['drum']: far = np.minimum(far, np.hypot(u, v) - s['half'][0])
            else: p, q = np.abs(u) - s['half'][0], np.abs(v) - s['half'][2]; far = np.minimum(far, np.hypot(np.maximum(p, 0), np.maximum(q, 0)) + np.minimum(np.maximum(p, q), 0))
        for s in PLAN['walls']:
            (a, lo, p), (b, hi, q) = s['from'], s['to']
            if lo > y + 0.2 or hi < y + 0.5: continue
            u, v = np.abs(X - (a + b) / 2) - (b - a) / 2, np.abs(Z - (p + q) / 2) - (q - p) / 2; far = np.minimum(far, np.hypot(np.maximum(u, 0), np.maximum(v, 0)) + np.minimum(np.maximum(u, v), 0))
        out.append(np.clip(far / 0.8, 0, 1))
    save('Map', np.stack([out[0], out[1], np.zeros_like(out[0])], -1))


if __name__ == '__main__':
    what = sys.argv[1]; n = int(sys.argv[2]) if len(sys.argv) > 2 else 48
    build() if what == 'build' else pack() if what == 'pack' else map_() if what == 'map' else one(what, n)
