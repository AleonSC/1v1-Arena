"""Lights the ship once, in Blender, so that Unity only has to look it up:

    python3 light.py build            the ship with light-map coordinates -> work/ship.blend, Ship.fbx (faces and lines)
    python3 light.py bake <part>      the light on it; part 0 to 3 can run side by side
    python3 light.py pack             -> Light.png, as sqrt(light / 5)
    python3 light.py see <x> <y> <z> <yaw> <pitch> <name>     a picture from there, in Unity's terms, in work/

The strokes and the steps between light and dark aren't in there. Ship.shader paints those.
"""
import sys, time
from base import *
import bake  # Heist's
import ship

TOP_, SIZE = 5.0, 2048
FILE = os.path.join(WORK, 'ship.blend')


def sizes(v, f):
    """Small pieces get less of the light map."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]]); count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9); np.minimum.at(lo, which, v); np.maximum.at(hi, which, v); big = (hi - lo).max(1)
    k = np.ones(count); k[big < .6] = .7; k[big < .3] = .45; k[big < .1] = .2
    return k[which][:, None]


def build():
    import xatlas
    begin(); t = time.time(); m = ship.still(); p = np.array(m.p); n, uv, c = np.array(m.n), np.array(m.uv), np.array(m.c); tri = p.reshape(-1, 3, 3)
    area = np.linalg.norm(np.cross(tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0]), axis=1); ok = np.repeat(area > 1e-7, 3); p, n, uv, c = p[ok], n[ok], uv[ok], c[ok]
    key = {}; idx = np.empty(len(p), np.uint32); co = []; q = np.round(p, 4)
    for i, k in enumerate(map(tuple, q)):
        idx[i] = key.setdefault(k, len(co)); idx[i] == len(co) and co.append(p[i])
    co = np.array(co, np.float32); f = idx.reshape(-1, 3); a = xatlas.Atlas(); a.add_mesh((co * sizes(co, f)).astype(np.float32), f); ch, pk = xatlas.ChartOptions(), xatlas.PackOptions()
    ch.max_iterations, ch.normal_deviation_weight, ch.max_cost = 1, 1.0, 4.0; pk.resolution, pk.padding, pk.bilinear, pk.rotate_charts = SIZE, 2, True, True; lo, hi, pk.texels_per_unit = 4.0, 300.0, 30.0
    for _ in range(9):
        a.generate(ch, pk); print(f'{pk.texels_per_unit:.1f} texels a metre: {a.atlas_count} page(s), {a.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if a.atlas_count == 1:
            lo = pk.texels_per_unit
            if hi - lo < 1: break
        else:
            hi = pk.texels_per_unit
            if hi - lo < 1: pk.texels_per_unit = lo; a.generate(ch, pk); break
        pk.texels_per_unit = (lo + hi) / 2 if hi < 300 else lo * 1.25
    _, ix, luv = a.get_mesh(0); luv = luv[ix.ravel()]
    put('Ship', p, n, uv, c, luv); inked('Ship', m.ink); export('Ship')
    mat = bpy.data.materials.new('all'); mat.use_nodes = True; bpy.data.objects['Ship'].data.materials.append(mat)
    import json
    bpy.context.scene['lamps'] = json.dumps([(k, list(map(float, w)), None if o is None else list(map(float, o)), float(e), col, size if isinstance(size, float) else list(size)) for k, w, o, e, col, size in ship.LAMPS])
    bpy.ops.wm.save_as_mainfile(filepath=FILE, compress=True)


def lit(samples, colour):
    """The scene as it was built, with its lamps. colour: what it looks like; without, everything is plain and grey."""
    import json
    from mathutils import Vector
    bpy.ops.wm.open_mainfile(filepath=FILE); sc = bake.cycles(samples); sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.10, .08, .30, 1); sc.world.node_tree.nodes['Background'].inputs[1].default_value = .55; sc.cycles.use_light_tree = True
    lin = lambda h: tuple(((x + .055) / 1.055) ** 2.4 if x > .04045 else x / 12.92 for x in rgb(h)[:3])
    for kind, at, way, watt, col, size in json.loads(sc['lamps']):
        l = bpy.data.lights.new('L', kind); l.energy, l.color = watt, lin(col); o = bpy.data.objects.new('L', l); sc.collection.objects.link(o); o.location = b_(at); o.visible_camera = o.visible_glossy = False
        if way: o.rotation_euler = Vector(b_(way)).to_track_quat('-Z', 'Y').to_euler()
        if kind == 'AREA':
            l.shape, l.size, l.size_y = 'RECTANGLE', *size
            if abs(way[1]) > .9: o.rotation_euler = (0, 0, 0) if way[1] < 0 else (math.pi, 0, 0)
        elif kind == 'SUN': l.angle = size
        else: l.shadow_soft_size = size
    nt = bpy.data.materials['all'].node_tree; pr = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]; pr.inputs['Specular IOR Level'].default_value = 0; pr.inputs['Roughness'].default_value = 1
    vc = nt.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'c'
    # Light bounces off in the colour of what it hits, whichever picture is asked for
    nt.links.new(vc.outputs['Color'], pr.inputs['Base Color']); tr = nt.nodes.new('ShaderNodeEmission'); mix_ = nt.nodes.new('ShaderNodeMixShader'); out = [n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'][0]; ma = nt.nodes.new('ShaderNodeMath'); ma.operation = 'LESS_THAN'; ma.inputs[1].default_value = .3
    nt.links.new(vc.outputs['Alpha'], ma.inputs[0]); nt.links.new(vc.outputs['Color'], tr.inputs[0]); tr.inputs[1].default_value = 1.6 if colour else 1.0; nt.links.new(ma.outputs[0], mix_.inputs[0]); nt.links.new(pr.outputs[0], mix_.inputs[1]); nt.links.new(tr.outputs[0], mix_.inputs[2]); nt.links.new(mix_.outputs[0], out.inputs[0])
    return sc, nt


def bake_(part=0, samples=40):
    t = time.time(); sc, nt = lit(int(samples), False); sc.cycles.seed = int(part) * 17 + 3; sc.render.threads_mode = 'FIXED'; sc.render.threads = int(os.environ.get('THREADS', 4))
    im = bpy.data.images.new('bake', SIZE, SIZE, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'; n = nt.nodes.new('ShaderNodeTexImage'); n.image = im; nt.nodes.active = n
    o = bpy.data.objects['Ship']; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; o.data.uv_layers.active = o.data.uv_layers['Light']
    bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=True, uv_layer='Light'); np.savez_compressed(os.path.join(WORK, f'light{part}.npz'), a=bake.pixels(im).astype(np.float16)); print(f'light {part} {time.time() - t:.0f}s', flush=True)


def pack():
    from PIL import Image
    import glob
    fs = sorted(glob.glob(os.path.join(WORK, 'light?.npz'))); raw = np.mean([np.load(f)['a'].astype(np.float32) for f in fs], 0); cover = raw[..., 3] > .5; a = raw[..., :3]; print(len(fs), 'parts, cover', cover.mean().round(2), 'mean', a[cover].mean(0).round(3), '99%', np.percentile(a[cover], 99, 0).round(2))
    cover &= a.max(-1) > .003; near = bake.spread(a, cover, 4); all_ = np.ones_like(cover); a = np.stack([bake.denoise(bake.quiet(near[..., i], all_), cover) for i in range(3)], -1); a = bake.spread(a, cover, 8)
    Image.fromarray((np.sqrt(np.clip(a / TOP_, 0, 1))[::-1] * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, 'Light.png'), optimize=True); print(os.path.getsize(os.path.join(OUT, 'Light.png')) >> 10, 'KB')


def see(*a):
    from mathutils import Vector
    x, y, z, yaw, pitch = map(float, a[:5]); sc, _ = lit(int(a[6]) if len(a) > 6 else 24, True); cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); sc.collection.objects.link(cam); cam.data.lens = 22; cam.data.clip_start = .03; sc.camera = cam; q, p = math.radians(yaw), math.radians(pitch)
    cam.location = b_((x, y, z)); cam.rotation_euler = Vector(b_((math.sin(q) * math.cos(p), math.sin(p), math.cos(q) * math.cos(p)))).to_track_quat('-Z', 'Y').to_euler(); sc.render.resolution_x, sc.render.resolution_y = 960, 540; sc.view_settings.view_transform = 'Standard'; sc.cycles.use_denoising = True; sc.render.filepath = os.path.join(WORK, a[5] + '.png'); bpy.ops.render.render(write_still=True)


if __name__ == '__main__': dict(build=build, bake=bake_, pack=pack, see=see)[sys.argv[1]](*sys.argv[2:])
