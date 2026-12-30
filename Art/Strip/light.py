"""Lights the strip once, in Blender, so that Unity only has to look it up. In this order:

    python3 light.py build     everything that stands still (world.py)              -> work/strip.blend, Places.txt
    python3 light.py ground    the light on the ground, by the lamps and headlights  \\ side by side if you like
    python3 light.py things    the light on everything else, kept in its vertices     /
    python3 light.py pack      -> Strip.fbx and Light.png, all as sqrt(light / 4)

That's the desert. The other places (places.py) go by name: `python3 light.py build City` and so on makes City.fbx, CityLight.png and
CityPlaces.txt. They can all be made at once; STRIP_THREADS keeps them from fighting over the processor.

Light.png lies along the strip: u from z = Z0 on, v from the left to the right. Strip.cginc has the same numbers.
"""
import json, time
from base import *
import places, world

Z0, LONG, WIDE = -72.0, 768.0, 64.0
SIZE = (4096, 384)
NAME = sys.argv[2] if len(sys.argv) > 2 and sys.argv[2] in places.BUILD else ''   # '' is the desert
BLEND, GROUND, THINGS = (os.path.join(WORK, (NAME.lower() + x) if NAME else y) for x, y in (('.blend', 'strip.blend'), ('_ground.npy', 'ground.npy'), ('_things.npz', 'things.npz')))


def build():
    kit.clear()
    w = places.build(NAME) if NAME else world.build()
    root, made = w.objects()
    for o in made:
        part, mat = o.name.split('_')
        if mat != 'Lit': continue
        # Light in the vertices needs vertices: more where people look longest.
        me = kit.evaluated(o); bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
        if part != 'Far': dice(bm, (1.6 if NAME else 1.3) if part in ('S01', 'S02') else 4.0 if NAME else 2.6)
        bmesh.ops.triangulate(bm, faces=bm.faces)
        me = bpy.data.meshes.new(part + '_Lit'); bm.to_mesh(me); bm.free(); me.materials.clear(); me.materials.append(material('Lit'))
        n = bpy.data.objects.new(part + '_Lit', me); bpy.context.scene.collection.objects.link(n); n.parent = root
    bpy.context.scene['lights'] = json.dumps(world.LIGHTS)
    open(os.path.join(OUT, NAME + 'Places.txt'), 'w').write(world.places())
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    print('built', sum(len(o.data.loops) for o in bpy.data.objects if o.type == 'MESH'), 'corners')


def heaven(h=512, below=0.02):
    """The sky as Blender wants it."""
    w = h * 2
    v, u = np.meshgrid((np.arange(h) + 0.5) / h, (np.arange(w) + 0.5) / w, indexing='ij')
    lat, a = (v - 0.5) * math.pi, -(u - 0.5) * 2 * math.pi
    d = np.stack([np.cos(lat) * np.cos(a), np.cos(lat) * np.sin(a), np.sin(lat)], -1)
    c = sky(d) if not NAME else np.broadcast_to(np.array(places.HEAVEN[NAME][0]), d.shape) * (0.75 + 0.5 * np.clip(d[..., 2:], 0, 1))
    c = c.copy(); c[d[..., 2] < -0.02] = below
    im = bpy.data.images.new('heaven', w, h, float_buffer=True); im.colorspace_settings.name = 'Non-Color'
    im.pixels.foreach_set(np.concatenate([c, np.ones((h, w, 1))], -1).astype(np.float32).ravel()); im.pack()
    wo = bpy.data.worlds.new('w'); wo.use_nodes = True; bpy.context.scene.world = wo
    n, l = wo.node_tree.nodes, wo.node_tree.links
    t = n.new('ShaderNodeTexEnvironment'); t.image = im; l.new(t.outputs[0], n['Background'].inputs[0])
    n['Background'].inputs[1].default_value = 1.0 if NAME else 1.7  # the last of the light: DUSK in Strip.cginc is what's left of it on bare ground


def setup(samples):
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    heaven()
    sc = bpy.context.scene
    for kind, x, z, h, to, power, colour, size, cone in json.loads(sc['lights']):
        L = bpy.data.lights.new('L', kind); L.energy, L.color = power, colour
        if kind == 'SPOT': L.spot_size, L.spot_blend, L.shadow_soft_size = math.radians(cone), 0.75, size
        elif kind == 'AREA': L.shape, L.size = 'DISK', size
        else: L.shadow_soft_size = size
        o = bpy.data.objects.new('L', L); o.location = (-x, -z, h); o.rotation_euler = Vector((-to[0], -to[2], to[1])).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    if NAME and places.HEAVEN[NAME][1]:
        _, (x, y, z), power, colour = places.HEAVEN[NAME]
        L = bpy.data.lights.new('Sun', 'SUN'); L.energy, L.color, L.angle = power, colour, 0.02
        o = bpy.data.objects.new('Sun', L); o.rotation_euler = Vector((x, z, -y)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    for o in bpy.data.objects:
        if o.name.endswith(('_Lamp', '_Bulb')): o.hide_render = True  # there are proper lights for them
    # Only what colours are, nothing shiny: light that isn't scattered doesn't keep.
    for m in bpy.data.materials:
        b = [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'] if m.node_tree else []
        for x in b:
            for s in ('Metallic', 'Roughness'):
                for k in list(x.inputs[s].links): m.node_tree.links.remove(k)
            x.inputs['Metallic'].default_value, x.inputs['Roughness'].default_value, x.inputs['Specular IOR Level'].default_value = 0, 1, 0
    sc.render.engine = 'CYCLES'; c = sc.cycles
    c.samples, c.use_denoising, c.max_bounces, c.diffuse_bounces = samples, False, 3, 2
    c.sample_clamp_indirect = 3.0
    if 'STRIP_THREADS' in os.environ: sc.render.threads_mode, sc.render.threads = 'FIXED', int(os.environ['STRIP_THREADS'])
    return sc


def pick(objects):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objects: o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]


def ground(samples=96):
    sc = setup(samples)
    dirt = bpy.data.objects['Ground_Dirt']; dirt.hide_render = True
    bm = bmesh.new(); uv = bm.loops.layers.uv.new('uv'); n = 48; m = 8
    grid = [[bm.verts.new((WIDE * (0.5 - j / m), -(Z0 + LONG * i / n), 0)) for j in range(m + 1)] for i in range(n + 1)]
    for i in range(n):
        for j in range(m):
            f = bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
            for l, (a, b) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[uv].uv = (a / n, b / m)
    me = bpy.data.meshes.new('flat'); bm.to_mesh(me); bm.free(); me.update()
    if me.polygons[0].normal.z < 0: me.flip_normals()
    o = bpy.data.objects.new('flat', me); sc.collection.objects.link(o)
    mat = bpy.data.materials.new('flat'); mat.use_nodes = True; b = [x for x in mat.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Base Color'].default_value = (0.14, 0.10, 0.08, 1); b.inputs['Roughness'].default_value = 1; b.inputs['Specular IOR Level'].default_value = 0
    im = bpy.data.images.new('light', SIZE[0], SIZE[1], float_buffer=True); im.colorspace_settings.name = 'Non-Color'
    t = mat.node_tree.nodes.new('ShaderNodeTexImage'); t.image = im; mat.node_tree.nodes.active = t; me.materials.append(mat)
    pick([o]); start = time.time()
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0)
    a = np.empty(SIZE[0] * SIZE[1] * 4, np.float32); im.pixels.foreach_get(a)
    np.save(GROUND, a.reshape(SIZE[1], SIZE[0], 4)[..., :3]); print('ground', round(time.time() - start), 's')


def things(samples=96):
    sc = setup(samples)
    todo = sorted((o for o in bpy.data.objects if o.name.endswith('_Lit')), key=lambda o: o.name); out = {}
    start = time.time()
    for o in todo:
        ca = o.data.color_attributes.new('Light', 'FLOAT_COLOR', 'CORNER'); o.data.color_attributes.active_color = ca
    sc.render.bake.target = 'VERTEX_COLORS'
    for o in todo:
        pick([o]); bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, target='VERTEX_COLORS')
        a = np.empty(len(o.data.loops) * 4, np.float32); o.data.color_attributes['Light'].data.foreach_get('color', a); out[o.name] = a.reshape(-1, 4)[:, :3]
        print(o.name, len(o.data.loops), round(time.time() - start), 's', flush=True)
    np.savez(THINGS, **out)


def soften(me, light):
    """Evens out the noise: corners that share a place and nearly a direction share their light, and take a little of their neighbours'."""
    n = len(me.loops)
    co = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', co); co = co.reshape(-1, 3)
    vi = np.empty(n, np.int32); me.loops.foreach_get('vertex_index', vi)
    nr = np.empty(n * 3, np.float32); me.corner_normals.foreach_get('vector', nr); nr = nr.reshape(-1, 3)
    key = np.concatenate([np.round(co[vi] * 200).astype(np.int64), np.round(nr * 2.5).astype(np.int64)], 1)
    _, at_ = np.unique(key, axis=0, return_inverse=True); at_ = at_.ravel(); count = np.bincount(at_)
    mean = lambda v: np.stack([np.bincount(at_, v[:, i]) / count for i in range(3)], 1)[at_]
    light = mean(light)
    tri = np.arange(n).reshape(-1, 3)
    flat = (nr[tri[:, 0]] * nr[tri[:, 1]]).sum(1) > 0.8
    for _ in range(2):
        avg = light[tri].mean(1, keepdims=True); mixed = light[tri] * 0.62 + avg * 0.38; mixed[~flat] = light[tri][~flat]
        light = light.copy(); light[tri.ravel()] = mixed.reshape(-1, 3); light = mean(light)
    return light


def linear(c): return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def save(name, a):
    from PIL import Image
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name + '.png'), optimize=True)


def pack():
    from scipy.ndimage import gaussian_filter
    a = np.load(GROUND).astype(np.float64)
    a = np.minimum(a, 8); a = np.stack([gaussian_filter(a[..., i], 0.8) for i in range(3)], -1)
    print('ground: middling', a.mean((0, 1)).round(3), 'brightest', a.max((0, 1)).round(2))
    save(NAME + 'Light', np.sqrt(a / TOP)[::-1])  # the first row is v = 1
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    light = np.load(THINGS)
    keep = []
    for o in list(bpy.data.objects):
        if o.type == 'EMPTY': keep.insert(0, o); continue
        keep.append(o)
        if not o.name.endswith('_Lit'): continue
        me = o.data; n = len(me.loops)
        c = np.empty(n * 4, np.float32); me.color_attributes['Col'].data.foreach_get('color_srgb', c); c = c.reshape(-1, 4)
        own = linear(c[:, :3]); got = soften(me, light[o.name])
        c5 = np.clip(np.round(np.sqrt(own) * 31), 0, 31)  # its own colour goes into the texture coordinates, for light that moves
        me.uv_layers[0].data.foreach_set('uv', np.stack([(c5[:, 0] * 32 + c5[:, 1] + 0.5) / 1024, (c5[:, 2] + 0.5) / 32], 1).astype(np.float32).ravel())
        lit = np.sqrt(np.clip(own * got / TOP, 0, 1))
        me.color_attributes['Col'].data.foreach_set('color_srgb', np.concatenate([lit, c[:, 3:]], 1).astype(np.float32).ravel())
        if o.name.startswith('S01'): print('S01: middling', got.mean(0).round(3), 'brightest', got.max(0).round(1))
    kit.export(NAME or 'Strip', keep)
    print((NAME or 'Strip') + '.fbx', os.path.getsize(os.path.join(OUT, (NAME or 'Strip') + '.fbx')) >> 10, 'KB,', sum(len(o.data.polygons) for o in keep[1:]), 'triangles')


if __name__ == '__main__': {'build': build, 'ground': ground, 'things': things, 'pack': pack}[sys.argv[1]](*[int(x) for x in sys.argv[2:] if x != NAME])
