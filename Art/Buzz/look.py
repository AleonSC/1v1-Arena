"""Quick pictures while modelling: python3 look.py out.png <what> [samples] [width] [s | x,y,z,tox,toy,toz] [fov]

what: names of builders, separated by commas (see house.PARTS), or a model from export.ALL, or 'all'.
A number s looks along the course from there; six numbers say where the eye is and what it looks at, in the house's axes.
"""
import sys, time
from base import *

t = time.time(); kit.clear()
out, what = sys.argv[1], sys.argv[2]
samples, wide = int(sys.argv[3]) if len(sys.argv) > 3 else 16, int(sys.argv[4]) if len(sys.argv) > 4 else 900
view, fov = sys.argv[5] if len(sys.argv) > 5 else None, float(sys.argv[6]) if len(sys.argv) > 6 else 95


def lamps(sc, dim=1.0):
    for p, w, size, col, _ in LAMPS:
        l = bpy.data.lights.new('L', 'POINT'); l.energy, l.shadow_soft_size, l.color = w * dim, size, col
        o = bpy.data.objects.new('L', l); o.location = AROUND @ Vector(p); sc.collection.objects.link(o)


def shoot(cam, path, size, samples, exposure=0.0, world=(0.01, 0.014, 0.03)):
    sc = bpy.context.scene; sc.camera = cam; sc.render.engine = 'CYCLES'
    sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces, sc.cycles.transparent_max_bounces = samples, True, 3, 24; sc.render.use_persistent_data = True
    sc.cycles.use_light_tree = True; sc.cycles.sample_clamp_indirect = 2.0
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = *size, 100
    sc.view_settings.view_transform, sc.view_settings.exposure = 'Standard', exposure
    if sc.world is None: sc.world = bpy.data.worlds.new('w')
    if world: sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (*world, 1)
    sc.render.filepath, sc.render.image_settings.file_format = path, 'PNG'; bpy.ops.render.render(write_still=True)


def eye(p, to, fov):
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(cam)
    cam.data.angle, cam.data.clip_start, cam.data.clip_end = math.radians(fov), 0.02, 400
    p, to = AROUND @ Vector(p), AROUND @ Vector(to); cam.location = p; cam.rotation_euler = (to - p).to_track_quat('-Z', 'Y').to_euler()
    return cam


if __name__ == '__main__':
    import house
    import pieces
    if MAP: pieces.MOVING.update(importlib.import_module(MAP.lower()).MOVING)
    sc = bpy.context.scene
    if what in pieces.MOVING or what.startswith('stored:'):
        if what.startswith('stored:'):
            from stored import stored
            m = Model('x'); x = 0
            import packs
            for n in what[7:].split('+'): s = packs.pack(n) if '_' in n else stored(n); w = max((v[0] for b in s.bins.values() for v in b['v'])); m.join(s, move(x + w, 0, 0)); x += 2 * w + 0.6
        else: m = pieces.MOVING[what]()
        root, objs = m.objects(); print(what, m.faces(), 'triangles', ' '.join(o.name for o in objs))
        kit.picture(out, objs, (wide, wide * 3 // 4), tuple(float(v) for v in view.split(',')) if view else (0.7, -1, 0.45), samples, world=0.6)
        sys.exit()
    m = house.build(what.split(',') if what != 'all' else None)
    print(m.faces(), 'triangles', f'{time.time() - t:.0f}s', {k: sum(len(f) - 2 for f in b['f']) for k, b in sorted(m.bins.items())} if len(m.bins) < 40 else '', flush=True)
    m.objects()
    if os.environ.get('LAMPS'): lamps(sc, float(os.environ['LAMPS']))
    elif MAP and hasattr(importlib.import_module(MAP.lower()), 'sky'):   # its own sun, or whatever it has
        sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; importlib.import_module(MAP.lower()).sky(sc, False); lamps(sc, 1.5)
        for o in bpy.data.objects: o.hide_render = o.name.startswith('Sky_')
    else:  # work lights, all along the way
        for a in np.arange(0, LENGTH, 3.0):
            l = bpy.data.lights.new('L', 'POINT'); l.energy, l.shadow_soft_size = 55, 0.3
            o = bpy.data.objects.new('L', l); o.location = AROUND @ spot(a)[0]; sc.collection.objects.link(o); o.visible_glossy = False
    made = []
    for i, v in enumerate(view.split(';')):  # more than one: a sheet of them
        if ',' in v: v = [float(q) for q in v.split(',')]; p, to = v[:3], v[3:]
        else: p, w = spot(float(v)); to = spot(float(v) + 2.5)[0]
        f = out if ';' not in view else os.path.join(WORK, f'{os.path.basename(out)}{i}.png')
        shoot(eye(p, to, fov), f, (wide, wide * 9 // 16), samples, world=None if MAP else (0.10, 0.12, 0.18)); made.append(f)
    if len(made) > 1:
        from PIL import Image
        cols = 2; ims = [Image.open(f) for f in made]; a, b = ims[0].size; sheet = Image.new('RGB', (a * cols, b * ((len(ims) + 1) // cols)))
        for i, im in enumerate(ims): sheet.paste(im.convert('RGB'), (i % cols * a, i // cols * b))
        sheet.save(out)
    print(f'{time.time() - t:.0f}s')
