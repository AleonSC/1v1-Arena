"""Lights the museum once, in Blender, so that Unity only has to mix the result. In this order:

    python3 bake.py build     the museum with its light-map coordinates  -> work/museum.blend and Museum.fbx
    python3 bake.py moon      \\
    python3 bake.py lamp       } one light set each (they can run side by side) -> work/
    python3 bake.py alarm     /
    python3 bake.py pack      -> Light.png, Air.png, Rooms.png

Three pictures come out, each with moonlight in red, the lamps in green and the alarm in blue, as sqrt(light / 4):
  Light.png  the light on everything that never moves
  Air.png    the light at chest height all over the floor, for everything that does
  Rooms.png  what each room looks like all round from its middle, for reflections: 3 x 3 panoramas
"""
import json, math, os, sys, time
import bpy, bmesh
import numpy as np
from mathutils import Vector
import kit

SETS = ('moon', 'lamp', 'alarm')
SIZE = 2048
AIR = (168, 128)   # texels over the 42 x 32 m floor
PANO = (512, 256)
TOP = 4.0          # the brightest light that is kept
# Where each room's panorama is taken from (x, height, z). HeistLook.cs has the same list.
EYES = [(-11.6, 2.0, -11.0), (0, 2.0, -8.6), (13.5, 2.0, -11.2), (-13.5, 2.2, 1.9), (0, 2.4, 2.0), (13.5, 2.0, 1.6), (-12.0, 2.0, 11.6), (1.2, 2.2, 8.2), (15.6, 2.0, 9.4)]
BLEND = os.path.join(kit.WORK, 'museum.blend')


def lights(sets):
    """Puts the lights of some sets into the scene."""
    todo = json.loads(bpy.context.scene['lights']) if 'lights' in bpy.context.scene else None
    if todo is None:
        import museum
        todo = [(w, k, list(p), list(d), e, s, c) for w, k, p, d, e, s, c in museum.LIGHTS]
    for which, kind, p, d, power, size, cone in todo:
        if which not in sets:
            continue
        l = bpy.data.lights.new('L', kind)
        l.energy = power
        if kind == 'SPOT':
            l.spot_size, l.spot_blend, l.shadow_soft_size = math.radians(cone), 0.7, size
        elif kind == 'AREA':
            l.shape, l.size, l.size_y = 'RECTANGLE', size, 0.05
        else:
            l.shadow_soft_size = size
        o = bpy.data.objects.new('L', l)
        o.location = p
        o.rotation_euler = Vector(d).to_track_quat('-Z', 'Y').to_euler()
        bpy.context.scene.collection.objects.link(o)
    if 'moon' in sets:
        import museum
        l = bpy.data.lights.new('Moon', 'SUN')
        l.energy, l.angle = 3.4, math.radians(1.2)
        o = bpy.data.objects.new('Moon', l)
        o.rotation_euler = Vector((-museum.MOON[0], -museum.MOON[2], museum.MOON[1])).to_track_quat('-Z', 'Y').to_euler()
        bpy.context.scene.collection.objects.link(o)
    for o in bpy.data.objects:
        if o.name.split('.')[0].endswith('Sky_Glow'):
            o.hide_render = True


def shows(V, F, eyes=(), which=None):
    """For each triangle, whether anybody can ever see it. which: only look at these, and take the others for hidden."""
    from mathutils.bvhtree import BVHTree
    tree = BVHTree.FromPolygons(V.tolist(), F.tolist(), all_triangles=True)
    a, b, c = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]
    n = np.cross(b - a, c - a)
    size = np.linalg.norm(n, axis=1, keepdims=True)
    n = n / np.maximum(size, 1e-12)
    t = np.where(np.abs(n[:, 2:3]) < 0.9, np.cross(n, [0, 0, 1]), np.cross(n, [1, 0, 0])); t /= np.maximum(np.linalg.norm(t, axis=1, keepdims=True), 1e-9)
    s = np.cross(n, t)
    ways = [(0.96, 0.2, 0.2), (0.5, 0.86, 0), (0.5, -0.43, 0.75), (0.5, -0.43, -0.75), (0.2, 0.0, 0.98), (0.2, 0.0, -0.98), (0.2, 0.98, 0.0), (0.2, -0.98, 0.0)]
    dirs = [(n * x + t * y + s * z).tolist() for x, y, z in ways]
    few = [(1 / 3, 1 / 3), (0.8, 0.1), (0.1, 0.8), (0.1, 0.1)]
    # A long wall may only show in the gaps between what hangs on it: look at one every hand's breadth or so.
    long = np.maximum(np.maximum(np.linalg.norm(b - a, axis=1), np.linalg.norm(c - a, axis=1)), np.linalg.norm(c - b, axis=1))

    def spots(i):
        k = min(60, int(long[i] / 0.12))
        some = few if k < 4 else few + [((x + 0.5) / k, (y + 0.3) / k) for x in range(k) for y in range(max(1, k - x - 1)) if size[i, 0] > 0.02]
        return [Vector(a[i] * p + b[i] * q + c[i] * (1 - p - q) + n[i] * 0.002) for p, q in some if p + q < 0.999]
    keep = np.zeros(len(F), bool)
    cast = tree.ray_cast
    for i in range(len(F)) if which is None else which:
        at = spots(i)
        for d in dirs:
            for p in at:
                hit = cast(p, d[i])
                if hit[0] is not None and hit[3] > 0.05 and hit[1].dot(d[i]) < 0:
                    keep[i] = True
                    break
            if keep[i]:
                break
        else:
            keep[i] = any(d.dot(n[i]) > 0 and cast(p, d, d.length)[0] is None for e in eyes for p in at for d in (e - p,))
    return keep


def seen(objects, eyes=()):
    """Takes out every triangle nobody can ever see: the backs of things that stand against others. eyes: whatever shows from one of these places stays, even deep in a fold."""
    vs, fs, base = [], [], 0
    for o in objects:
        me = o.data
        v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v)
        f = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', f)
        vs.append(v.reshape(-1, 3)); fs.append(f.reshape(-1, 3) + base); base += len(me.vertices)
    keep = shows(np.concatenate(vs), np.concatenate(fs), eyes)
    i = 0
    for o in objects:
        me = o.data
        k = keep[i:i + len(me.polygons)]; i += len(k)
        bm = bmesh.new(); bm.from_mesh(me)
        gone = [f for f, ok in zip(bm.faces, k) if not ok]
        normals = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', normals)
        bmesh.ops.delete(bm, geom=gone, context='FACES')
        new = bpy.data.meshes.new(me.name)
        bm.to_mesh(new); bm.free()
        new.materials.append(me.materials[0])
        new.normals_split_custom_set(normals.reshape(-1, 3, 3)[k].reshape(-1, 3))
        o.data = new
    return int((~keep).sum())


def sizes(v, f):
    """How big each loose piece of a mesh should be on the light map, for every vertex: floors get more of it, ceilings and trinkets less."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]])
    count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9)
    np.minimum.at(lo, which, v); np.maximum.at(hi, which, v)
    d = hi - lo
    big, thick = d.max(1), np.sort(d, 1)[:, 1]
    k = np.ones(count)
    k[thick < 0.3] = 0.7
    k[big < 0.35] = 0.35
    k[lo[:, 2] > 4.6] = 0.5
    k[(hi[:, 2] < 0.03) & (thick > 0.5)] = 1.5
    return k[which][:, None].astype(np.float32)


def build():
    import museum, xatlas
    kit.clear()
    t = time.time()
    models = museum.Museum()
    sc = bpy.context.scene
    sc['lights'] = json.dumps([(w, k, list(p), list(d), e, s, c) for w, k, p, d, e, s, c in museum.LIGHTS])
    made = []
    for m in models:
        for (part, mat), b in sorted(m.bins.items()):
            made.append(kit.build(f'{m.name}{"Sky" if part == "Sky" else ""}_{mat}', b, mat))
        m.bins.clear()
    # Triangles only, with their normals fixed, before the light map is laid out.
    for o in made:
        tri = o.modifiers.new('tri', 'TRIANGULATE')
        tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        me.name = o.name
        o.modifiers.clear()
        o.data = me
    gone = seen([o for o in made if not o.name.endswith('Sky_Glow')])
    count = sum(len(o.data.polygons) for o in made)
    print(f'{gone} hidden triangles taken out')
    print(f'{count} triangles in {len(made)} meshes, {time.time() - t:.0f}s', flush=True)
    atlas, kept = xatlas.Atlas(), []
    for o in made:
        me = o.data
        if o.name.endswith('Sky_Glow'):
            continue
        v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v)
        f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f)
        v, f = v.reshape(-1, 3), f.reshape(-1, 3)
        atlas.add_mesh(v * sizes(v, f), f)
        kept.append(o)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions()
    c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0
    p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE, 2, True, True
    lo, hi = 8.0, 40.0  # the finest that still fits one page
    p.texels_per_unit = 15.0
    for _ in range(6):
        atlas.generate(c, p)
        print(f'{p.texels_per_unit:.1f} texels a metre: {atlas.atlas_count} page(s), {atlas.chart_count} charts, {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if atlas.utilization > 0.7 or hi - lo < 1:
                break
        else:
            hi = p.texels_per_unit
            if hi - lo < 0.6:
                p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 40 else lo * min(1.25, math.sqrt(0.72 / max(0.1, atlas.utilization)))
    for i, o in enumerate(kept):
        _, idx, uv = atlas.get_mesh(i)
        lay = o.data.uv_layers.new(name='Light')
        lay.data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
        o.data.uv_layers['UVMap'].active_render = True
    for o in made:
        if 'Light' not in o.data.uv_layers:
            o.data.uv_layers.new(name='Light')
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    root = bpy.data.objects.new('Museum', None)
    sc.collection.objects.link(root)
    for o in made:
        o.parent = root
    kit.export('Museum', [root] + made)
    print('Museum.fbx', os.path.getsize(os.path.join(kit.OUT, 'Museum.fbx')) >> 10, f'KB, {time.time() - t:.0f}s')


def plain():
    """Every material as dull paint: what the bake wants to know is how much light arrives, not what it does there."""
    for m in bpy.data.materials:
        if not m.use_nodes:
            continue
        nt = m.node_tree
        for b in [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED']:
            b.inputs['Metallic'].default_value = 0
            b.inputs['Emission Strength'].default_value = 0
            b.inputs['Specular IOR Level'].default_value = 0


def cycles(samples):
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'
    sc.cycles.samples, sc.cycles.use_adaptive_sampling = samples, False
    sc.cycles.max_bounces, sc.cycles.diffuse_bounces, sc.cycles.glossy_bounces = 4, 4, 1
    sc.cycles.sample_clamp_indirect = 3.0
    sc.cycles.caustics_reflective = sc.cycles.caustics_refractive = False
    if sc.world is None:
        sc.world = bpy.data.worlds.new('w')
    sc.world.use_nodes = True
    return sc


def pixels(im):
    a = np.empty(im.size[0] * im.size[1] * 4, np.float32)
    im.pixels.foreach_get(a)
    return a.reshape(im.size[1], im.size[0], 4)


def one(which, samples=48):
    t = time.time()
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    lights([which])
    sc = cycles(samples)
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.16, 0.16, 0.16, 1) if which == 'moon' else (0, 0, 0, 1)
    out = {}
    # 1: all round from the middle of each room, with shiny things shiny.
    cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye'))
    sc.collection.objects.link(cam)
    import museum
    cam.data.type, cam.data.panorama_type = 'PANO', 'EQUIRECTANGULAR'
    sc.camera = cam
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = *PANO, 100
    sc.view_settings.view_transform = 'Raw'
    sc.render.image_settings.file_format, sc.render.image_settings.color_depth = 'OPEN_EXR', '16'
    sc.cycles.use_denoising = True
    if which == 'alarm':  # the lamps are dead then, the beacons are not
        for m in bpy.data.materials:
            if m.name == 'Glow':
                [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0].inputs['Emission Strength'].default_value = 0
    if which == 'moon':
        for o in bpy.data.objects:
            if o.name.split('.')[0].endswith('Sky_Glow'):
                o.hide_render, o.visible_shadow, o.visible_diffuse = False, False, False
        [n for n in bpy.data.materials['Glow'].node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0].inputs['Emission Strength'].default_value = 0.0
    rooms = []
    for i, (x, h, z) in enumerate(EYES):
        cam.location = museum.spot(x, z, h)
        cam.rotation_euler = (math.radians(90), 0, 0)  # the middle of the picture looks along +y, which is south
        path = os.path.join(kit.WORK, f'pano{which}{i}.exr')
        sc.render.filepath = path
        sc.cycles.samples = 40
        bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(path); im.colorspace_settings.name = 'Non-Color'
        rooms.append(pixels(im)[:, :, :3].copy())
    out['rooms'] = np.stack(rooms)
    print(which, f'rooms {time.time() - t:.0f}s', flush=True)
    for o in bpy.data.objects:
        if o.name.split('.')[0].endswith('Sky_Glow'):
            o.hide_render = True
    # 2: the light on things.
    plain()
    sc.cycles.samples = samples
    im = bpy.data.images.new('bake', SIZE, SIZE, float_buffer=True, alpha=True)
    im.colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials:
        if m.use_nodes:
            n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im
            m.node_tree.nodes.active = n
    # The air: a sheet at chest height that nothing but the bake can see.
    air = bpy.data.images.new('air', *AIR, float_buffer=True); air.colorspace_settings.name = 'Non-Color'
    me = bpy.data.meshes.new('air')
    e, n = museum.EAST, museum.NORTH
    me.from_pydata([museum.spot(-e, -n, 1.15), museum.spot(e, -n, 1.15), museum.spot(e, n, 1.15), museum.spot(-e, n, 1.15)], [], [(0, 1, 2, 3)])
    me.uv_layers.new(name='Light').data.foreach_set('uv', [0, 0, 1, 0, 1, 1, 0, 1])
    sheet = bpy.data.objects.new('air', me); sc.collection.objects.link(sheet)
    am = bpy.data.materials.new('air'); am.use_nodes = True
    tn = am.node_tree.nodes.new('ShaderNodeTexImage'); tn.image = air; am.node_tree.nodes.active = tn
    me.materials.append(am)
    for k in ('visible_diffuse', 'visible_glossy', 'visible_transmission', 'visible_shadow', 'visible_volume_scatter'):
        setattr(sheet, k, False)
    sc.render.bake.use_clear, sc.render.bake.margin = True, 0
    for objs, img in (([sheet], air), ([o for o in bpy.data.objects if o.type == 'MESH' and o is not sheet and not o.hide_render], im)):
        bpy.ops.object.select_all(action='DESELECT')
        for o in objs:
            o.select_set(True); o.data.uv_layers.active = o.data.uv_layers['Light']
        bpy.context.view_layer.objects.active = objs[0]
        if img is im:
            sheet.hide_render = True
        else:
            sc.cycles.samples = 256
        bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light')
        sc.cycles.samples = samples
        out['air' if img is air else 'light'] = pixels(img).copy()
        print(which, 'baked', img.name, f'{time.time() - t:.0f}s', flush=True)
    np.savez_compressed(os.path.join(kit.WORK, which + '.npz'), **{k: v.astype(np.float16) for k, v in out.items()})


def smooth(light, cover, charts=None):
    """Takes the grain out without letting light run from one patch of the map into the next: only filled texels count."""
    a, w = light * cover, cover.astype(np.float32)
    for shift in ((1, 0), (0, 1)):
        k = np.array([1, 4, 6, 4, 1], np.float32) / 16
        s, sw = np.zeros_like(a), np.zeros_like(w)
        for i, f in enumerate(k):
            r = tuple(d * (i - 2) for d in shift)
            s += np.roll(a, r, (0, 1)) * f; sw += np.roll(w, r, (0, 1)) * f
        a, w = s, sw
    return a, w


def quiet(img, cover):
    """Takes out single texels, and pairs of them, that are far brighter than nearly all of those round them.
    Only filled texels count: a piece of a few texels has next to none round it, and would go black."""
    for reach in (1, 2, 1):
        ring = [(dy, dx) for dy in range(-reach, reach + 1) for dx in range(-reach, reach + 1) if max(abs(dx), abs(dy)) == reach]
        there = [np.roll(cover, d, (0, 1)) for d in ring]
        near = np.sort(np.stack([np.where(c, np.roll(img, d, (0, 1)), 0) for c, d in zip(there, ring)]), 0)
        count = np.sum(there, 0)
        rank = np.maximum(1, np.round(count * (3 / 8 if reach == 1 else 4 / 16)).astype(int))  # the third of eight, or the fourth of sixteen
        top = np.take_along_axis(near, (len(ring) - rank)[None], 0)[0]
        img = np.where(count > 0, np.minimum(img, top * 1.12 + 0.002), img)
    return img


def denoise(img, cover):
    """An edge-keeping filter (several rounds of a small bilateral one), in log light, over filled texels only."""
    v = np.log1p(img * 8)
    for step in (1, 2, 1):
        s, w = v * 1.0, np.ones_like(v)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if dx or dy:
                    q = np.roll(v, (dy * step, dx * step), (0, 1)); c = np.roll(cover, (dy * step, dx * step), (0, 1))
                    g = np.exp(-((q - v) / 0.28) ** 2) * c * (0.7 if dx and dy else 1)
                    s += q * g; w += g
        v = s / w
    return np.expm1(v) / 8


def spread(img, cover, steps=6):
    img, c = img.copy(), cover.copy()
    for _ in range(steps):
        s, w = np.zeros_like(img), np.zeros(c.shape, np.float32)
        for d in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            r = np.roll(c, d, (0, 1)); s += np.roll(img, d, (0, 1)) * r[..., None]; w += r
        new = ~c & (w > 0)
        img[new] = s[new] / w[new][:, None]
        c |= new
    return img


def save(name, a):
    """a: rows from the bottom up, 0 to 1."""
    from PIL import Image
    Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(kit.OUT, name + '.png'), optimize=True)


def pack():
    d = {k: np.load(os.path.join(kit.WORK, k + '.npz')) for k in SETS}
    grey = lambda a: a[..., :3].astype(np.float32) @ np.array([0.3, 0.5, 0.2], np.float32)
    cover = d['lamp']['light'][..., 3] > 0.5
    code = lambda a: np.sqrt(np.clip(a / TOP, 0, 1))
    raw = np.stack([grey(d[k]['light']) for k in SETS], -1)
    lit = np.stack([denoise(quiet(raw[..., i], cover), cover) for i in range(3)], -1)
    print('cover', cover.mean(), 'mean light', raw[cover].mean(0), '99%', np.percentile(raw[cover], 99, 0))
    save('Light', spread(code(lit), cover))
    air = np.stack([grey(d[k]['air']) for k in SETS], -1)
    save('Air', code(air))
    # Panoramas, turned so that the middle looks north and u runs clockwise (to the east), as HeistLook's shader wants them.
    P = np.stack([grey(d[k]['rooms']) for k in SETS], -1)
    P = np.roll(P, PANO[0] // 2, 2)
    save('Rooms', code(np.concatenate([np.concatenate([P[r * 3 + c] for c in range(3)], 1) for r in range(3)], 0)))
    print({n: os.path.getsize(os.path.join(kit.OUT, n + '.png')) >> 10 for n in ('Light', 'Air', 'Rooms')}, 'KB')


if __name__ == '__main__':
    what = sys.argv[1]
    build() if what == 'build' else pack() if what == 'pack' else one(what, int(sys.argv[2]) if len(sys.argv) > 2 else 48)
