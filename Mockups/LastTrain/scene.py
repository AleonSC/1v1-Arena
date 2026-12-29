"""Last Train's own models as the raw material for a print: where everything is, what it is, and what light falls on it.
press.py makes a picture of it in one of the looks.

    python3 scene.py plan|show|end|red|blue|Shoot|Duck|Kick|Switch [scale]      writes OUT/<name>.npz and, for the first five, OUT/<name>.png
"""
import copy, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
MINE = os.path.abspath(os.environ.get('OUT', os.path.join(HERE, 'work')))
os.environ.setdefault('TRAIN_WORK', MINE)
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(HERE, '..', '..', 'Art', 'Train'))
import look
from look import *
OUT = MINE  # base.py's is the game's own folder

# What each part of the picture belongs to: pass_index
GROUND, TRACK, MESA, PLANT, POLE, CAR, SMOKE, REDS, BLUES = 1, 2, 10, 30, 50, 60, 80, 101, 102
KIND = ('Rock', 'Sand', 'Leaf', 'Wood', 'Paint', 'Iron', 'Brass', 'Cloth', 'Dyed', 'Leather', 'Skin', 'Hair', 'Glow', 'Smoke')
count = {}


def number(first, objects):
    count[first] = count.get(first, -1) + 1
    for o in objects: o.pass_index = first + count[first]


def set_(name, x, y, z, turned=0.0, size=1.0, first=PLANT):
    was = set(bpy.data.objects)
    put(name, x, y, z, turned, size)
    number(first, [o for o in bpy.data.objects if o not in was and o.type == 'MESH'])


def smoke(x, y, z, away, puffs, seed=3):
    """Out of the chimney and back over the train, each puff larger than the last."""
    rs = np.random.RandomState(seed)
    m = bpy.data.materials.get('Smoke')
    if not m:
        m = bpy.data.materials.new('Smoke'); m.use_nodes = True
        b = next(q for q in m.node_tree.nodes if q.type == 'BSDF_PRINCIPLED'); rgb = m.node_tree.nodes.new('ShaderNodeRGB'); rgb.outputs[0].default_value = (0.80, 0.74, 0.68, 1)
        m.node_tree.links.new(rgb.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = 1
    made = []
    for i in range(puffs):
        t = i / max(1, puffs - 1); wide = 0.22 + 1.75 * t ** 0.8
        mid = np.array((x + away[0] * t, y + away[1] * t ** 0.55, z + away[2] * t)) + rs.randn(3) * wide * 0.18
        for j in range(16):
            d = rs.randn(3); d /= np.linalg.norm(d); r = wide * (0.62 if j == 0 else 0.20 + 0.24 * rs.rand())
            p = mid + (0 if j == 0 else d * wide * 0.62)
            bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3 if j else 4, radius=r, location=game(p)); o = bpy.context.object
            for f in o.data.polygons: f.use_smooth = True
            o.data.materials.append(m); made.append(o)
    for o in made: o.pass_index = SMOKE


def land(side):
    ground = lambda x, z: RAIL + float(swell(np.array([-x]), np.array([-z]))[0])
    was = set(bpy.data.objects)
    for i in range(-3, 8): put('Desert', 0, RAIL, i * TILE)
    bpy.ops.mesh.primitive_plane_add(size=5000, location=(0, 0, RAIL - 1.6)); o = bpy.context.object
    col = o.data.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
    for c in col.data: c.color_srgb = (0.80, 0.56, 0.37, 1)
    o.data.materials.append(material('Sand'))
    for o in bpy.data.objects:
        if o not in was and o.type == 'MESH': o.pass_index = GROUND
    was = set(bpy.data.objects)
    for i in range(-3, 6): put('Track', 0, RAIL, i * TILE)
    for o in bpy.data.objects:
        if o not in was and o.type == 'MESH': o.pass_index = TRACK
    if side:  # out over the desert, from beside the train
        poles = [(-9, z) for z in (-24, 6.6, 36)]
        plants = [('Saguaro', -15, -6.2, 30, 1.45), ('Saguaro', -34, 9.4, 200, 1.5), ('Saguaro', -52, -19, 80, 1.4), ('Rocks', -24, 1.0, 10, 2.0), ('Rocks', -40, -14, 60, 2.4), ('Cactus', -13, 4.4, 0, 1.5), ('Brush', -12, -2.2, 0, 1.5), ('Brush', -20, 7, 90, 1.7), ('Saguaro', -75, 26, 10, 1.5)]
        mesas = [('Mesa1', -330, -120, 20, 1.0), ('Mesa3', -420, 105, 80, 1.15), ('Mesa2', -640, 10, 0, 1.0), ('Mesa4', -520, 330, 0, 1.0), ('Mesa2', -520, -330, 60, 1.0), ('Mesa3', -300, -390, 10, 1.1), ('Mesa1', -150, -330, 140, .9)]
    else:
        poles = [(-5.6, z) for z in (6, 40, 74, 108)]
        plants = [('Saguaro', -11, 17, 30, 1.4), ('Saguaro', -21, 34, 200, 1.2), ('Saguaro', 9.5, 24, 80, 1.3), ('Rocks', -13, 12, 60, 1.5), ('Rocks', -26, 52, 10, 2.2), ('Cactus', -6.8, 14, 0, 1.2), ('Brush', -8, 7, 0, 1.3), ('Brush', -15, 27, 90, 1.4), ('Saguaro', -40, 75, 0, 1.3), ('Rocks', 18, 44, 30, 2.4), ('Saguaro', 26, 62, 10, 1.4)]
        mesas = [('Mesa1', -150, 250, 20, 1.0), ('Mesa3', -62, 300, 80, 1.0), ('Mesa2', -330, 300, 0, 1.1), ('Mesa4', 190, 420, 0, 1.0), ('Mesa1', 120, 330, 100, .8)]
    for x, z in poles: set_('Pole', x, ground(x, z), z, 0, 1.0, POLE)
    for n, x, z, a, s in plants: set_(n, x, ground(x, z) - 0.05, z, a, s)
    for n, x, z, a, s in mesas: set_(n, x, RAIL - 2, z, a, s, MESA)


def cars():
    for i, n in enumerate(('Boxcar', 'Coach', 'Express')): set_(n, 0, 0, MIDDLE[i], first=CAR)
    set_('Engine', 0, 0, ENGINE, first=CAR)
    for z in (-4.25, -2.35, 2.35, 4.25, 7.35, 9.25): set_('Wheels', 0, RAIL + 0.42, z, first=CAR)


def moved(m, about=False, x=0.0, z=0.0):
    """A moment somewhere else on the roof, and perhaps looking the other way."""
    k = -1 if about else 1
    p = lambda v: [v[0] * k + x, v[1], v[2] * k + z]; d = lambda v: [v[0] * k, v[1], v[2] * k]
    m = copy.deepcopy(m)
    m['bones'] = {n: [p(a), p(b), d(u)] for n, (a, b, u) in m['bones'].items()}
    m['hat'] = [p(m['hat'][0]), d(m['hat'][1]), d(m['hat'][2])]; m['gun'] = [p(m['gun'][0]), d(m['gun'][1]), d(m['gun'][2])]
    m['coat'] = [p(v) for v in m['coat']]
    return m


def someone(who, moment, index):
    for o in person(who, moment):
        if o.type == 'MESH': o.pass_index = index


def camera(at_, aim, fov):
    c = eye(at_, aim, fov); c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(fov); c.data.clip_start = 0.05
    look.sc.camera = c
    bpy.context.view_layer.update()
    return c


def tell():
    """Every material also says what it is and what colour it has."""
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        n, l = m.node_tree.nodes, m.node_tree.links
        b = next((q for q in n if q.type == 'BSDF_PRINCIPLED'), None)
        if b is None: continue
        a = n.new('ShaderNodeOutputAOV'); a.aov_name = 'alb'
        if b.inputs['Base Color'].links: l.new(b.inputs['Base Color'].links[0].from_socket, a.inputs['Color'])
        k = n.new('ShaderNodeOutputAOV'); k.aov_name = 'made'; name = m.name.split('.')[0].split(' ')[0]
        rgb = n.new('ShaderNodeRGB'); rgb.outputs[0].default_value = (KIND.index(name) + 1 if name in KIND else 0, 0, 0, 1); l.new(rgb.outputs[0], k.inputs['Color'])
        g, w = n.new('ShaderNodeNewGeometry'), n.new('ShaderNodeOutputAOV'); w.aov_name = 'where'; l.new(g.outputs['Position'], w.inputs['Color'])


def shoot(name, size, spots, samples):
    import OpenEXR
    s = look.sc; s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; vl = s.view_layers[0]
    s.render.image_settings.media_type = 'MULTI_LAYER_IMAGE'; s.render.image_settings.file_format = 'OPEN_EXR_MULTILAYER'; s.render.image_settings.color_depth = '32'
    s.view_settings.view_transform = 'Raw'; vl.use_pass_normal = vl.use_pass_z = vl.use_pass_object_index = True
    for a in ('alb', 'made', 'where'): q = vl.aovs.add(); q.name = a; q.type = 'COLOR'
    s.render.film_transparent = False; s.cycles.max_bounces = 0; out = {}
    lamps = [o for o in s.objects if o.type == 'LIGHT']

    def world(v):
        w = s.world = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (v, v, v, 1)

    def go(tag, k, n, keep):
        s.render.resolution_x, s.render.resolution_y, s.render.resolution_percentage = size[0] * k, size[1] * k, 100
        s.cycles.samples = n; s.cycles.use_denoising = n > 1; s.cycles.pixel_filter_type = 'BOX' if n == 1 else 'BLACKMAN_HARRIS'; s.cycles.filter_width = .01 if n == 1 else 1.5
        f = os.path.join(OUT, f'{name}_{tag}.exr'); s.render.filepath = f; bpy.ops.render.render(write_still=True); ch = {}
        for part in OpenEXR.File(f, separate_channels=True).parts:
            for c, v in part.channels.items(): ch[c] = np.asarray(v.pixels, np.float32)
        os.remove(f)
        for c, ends in keep.items(): out[c] = np.stack([next(v for q, v in ch.items() if q.endswith(e)) for e in ends], -1).squeeze().astype(np.float32 if c in ('z', 'where', 'id') else np.float16)

    for o in lamps: o.hide_render = True
    world(0)
    go('a', 2, 1, dict(alb=('alb.R', 'alb.G', 'alb.B'), made=('made.R',), where=('where.R', 'where.G', 'where.B'), n=('Normal.X', 'Normal.Y', 'Normal.Z'), z=('Depth.Z',), id=('Object Index.X',)))
    plain = bpy.data.materials.new('plain'); plain.use_nodes = True; b = next(q for q in plain.node_tree.nodes if q.type == 'BSDF_PRINCIPLED'); b.inputs['Base Color'].default_value = (1, 1, 1, 1); b.inputs['Roughness'].default_value = 1; b.inputs['Specular IOR Level'].default_value = 0
    vl.material_override = plain
    world(1); go('sky', 1, samples, dict(sky=('Combined.G',)))
    world(0)
    for o in lamps: o.hide_render = False
    go('sun', 1, samples, dict(sun=('Combined.G',)))
    from bpy_extras.object_utils import world_to_camera_view
    c = s.camera; q = {k: world_to_camera_view(s, c, game(p)) for k, p in spots.items()}
    np.savez(os.path.join(OUT, name + '.npz'), cam=np.array(c.matrix_world, np.float32), fov=np.array([c.data.angle]), names=np.array(list(q)), spots=np.array([(p.x, 1 - p.y) for p in q.values()], np.float32), **out)
    print(name, {k: v.shape for k, v in out.items()}, flush=True)


def muzzle(m): p = placed(*m['gun']) @ Vector((0, -0.262, 0.071)); return (-p.x, p.z, -p.y)


def main(name, scale):
    os.makedirs(OUT, exist_ok=True); kit.clear()
    if name in ('plan', 'show', 'end'):
        size = (int(1920 * scale), int(1080 * scale)); daylight(8.0); evening(); land(name != 'plan'); cars()
        if name == 'plan':  # over Red's shoulder, as in TrainEye
            red, blue = MOMENT['red'], MOMENT['blue']
            smoke(0, 0.9, 40.5, (-4.2, 3.9, -17), 15)
            cam = lambda: camera((-0.455, 1.92, -4.65), (0.42, 1.07, 1.12), 46)
        elif name == 'end':  # the one who's left, as TrainFilm ends
            red, blue = MOMENT['red'], None
            cam = lambda: camera((2.35, 1.12, -0.2), (-0.16, 1.27, -2.02), 34)
        else:  # beside the train, as in TrainFilm: Red shoots, Blue is down
            red, blue = moved(MOMENT['Shoot'], z=0.75), moved(MOMENT['Duck'], True, z=-0.95)
            cam = lambda: camera((8.0, 1.52, -0.45), (0, 1.12, 0.05), 34)
        someone(0, red, REDS); blue and someone(1, blue, BLUES)
        spots = dict(muzzle=muzzle(red), red=red['bones']['Head'][1])
        tell(); hazy(); c = cam()
        kit.render(os.path.join(OUT, name + '.png'), c, size, int(24 * max(scale, .5)), exposure=0.75)
        shoot(name, size, spots, 16)
    elif name in ('red', 'blue'):  # a face for a poster
        who = 0 if name == 'red' else 1; size = (int(720 * scale), int(840 * scale)); daylight(4.6)
        m = MOMENT['Switch'] if name == 'red' else moved(MOMENT[name], True)
        someone(who, m, REDS + who); h = m['bones']['Head'][1]; tell()
        for o in bpy.data.objects:
            if o.name.startswith('Colt') or (o.type == 'MESH' and o.data.name.startswith('Colt')): o.hide_render = True
        c = camera((h[0] + (-.62 if who == 0 else .62), h[1] - .04, h[2] + 1.8), (h[0] + (.01 if who == 0 else .0), h[1] - .10, h[2]), 19.5)
        look.sc.render.film_transparent = True; look.sc.render.image_settings.color_mode = 'RGBA'
        kit.render(os.path.join(OUT, name + '.png'), c, size, 24, (.36, .32, .34), .75)
        shoot(name, size, dict(head=h), 16)
    else:  # one of the moves, for its card
        size = (int(640 * scale),) * 2; daylight(4.6)
        someone(2, MOMENT[name], REDS); tell(); camera(*VIEWS[name]); shoot(name, size, dict(muzzle=muzzle(MOMENT[name])), 16)


if __name__ == '__main__': main(sys.argv[1], float(sys.argv[2]) if len(sys.argv) > 2 else 1.0)
