"""Two moments of Taken, with the game's own models: where everything is and what light falls on it. ink.py draws it in a style.
python3 scene.py fly|foot [scale]   writes OUT/<name>.npz: colours, normals, distances, and each light by itself."""
import bpy, math, os, random, sys
import numpy as np
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
GAME = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Taken')
OUT = os.environ.get('OUT', os.path.join(HERE, 'work'))
V = Vector
C = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))  # the game's axes to Blender's
G = lambda x, y, z: V((-x, -z, y))
rnd = random.Random(7)


def frame(at, z, y, flip=False):
    """Unity's LookRotation, as a matrix in the game's axes."""
    z = V(z).normalized(); y = V(y); y = (y - z * y.dot(z)).normalized(); x = y.cross(z)
    return Matrix.Translation(V(at)) @ Matrix((x, y, z)).transposed().to_4x4() @ (Matrix.Diagonal((-1, 1, 1, 1)) if flip else Matrix.Identity(4))


def turned(at, yaw=0, pitch=0, roll=0, size=1):
    e = lambda a, ax: Matrix.Rotation(math.radians(a), 4, ax)
    return Matrix.Translation(V(at)) @ e(yaw, 'Y') @ e(pitch, 'X') @ e(roll, 'Z') @ Matrix.Scale(size, 4)


files, number = {}, [0]


def model(name):
    """The parts of a file: meshes in Blender's axes, standing where the game has them."""
    if name not in files:
        old = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=os.path.join(GAME, name + '.fbx'))
        files[name] = {}
        for o in [o for o in bpy.data.objects if o not in old]:
            if o.type == 'MESH':
                me = o.data; me.transform(o.matrix_world); me.materials.clear(); me.materials.append(paint())
                files[name][o.name.split('.')[0]] = (me, o.matrix_world.translation.copy())
        for o in [o for o in bpy.data.objects if o not in old]: bpy.data.objects.remove(o)
    return files[name]


def put(file, part, m=Matrix.Identity(4), ident=None):
    """One part, moved by m (the game's axes). ident: things with the same number have no ink between them unless they stand apart."""
    if ident is None: number[0] += 1; ident = number[0]
    o = bpy.data.objects.new(part, model(file)[part][0]); o.matrix_world = C @ m @ C.inverted(); o.pass_index = ident
    bpy.context.scene.collection.objects.link(o)
    return o


def paint():
    m = bpy.data.materials.get('data')
    if m: return m
    m = bpy.data.materials.new('data'); m.use_nodes = True; t = m.node_tree; n, l = t.nodes, t.links; n.clear()
    out = n.new('ShaderNodeOutputMaterial'); e = n.new('ShaderNodeEmission'); l.new(e.outputs[0], out.inputs[0])
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    aov = lambda name: (lambda q: (setattr(q, 'aov_name', name), q)[1])(n.new('ShaderNodeOutputAOV'))
    l.new(col.outputs['Color'], aov('alb').inputs['Color'])
    kind, uv, geo = n.new('ShaderNodeUVMap'), n.new('ShaderNodeUVMap'), n.new('ShaderNodeTexCoord')
    kind.uv_map, uv.uv_map = 'Kind', 'UVMap'
    mix = n.new('ShaderNodeCombineXYZ'); s = n.new('ShaderNodeSeparateXYZ'); l.new(kind.outputs[0], s.inputs[0]); l.new(s.outputs[0], mix.inputs[0]); l.new(col.outputs['Alpha'], mix.inputs[1])
    tex = n.new('ShaderNodeTexNoise'); tex.inputs['Scale'].default_value, tex.inputs['Detail'].default_value = 1.6, 1; l.new(geo.outputs['Object'], tex.inputs['Vector']); l.new(tex.outputs[0], mix.inputs[2])
    l.new(mix.outputs[0], aov('made').inputs['Color']); l.new(uv.outputs[0], aov('uv').inputs['Color'])
    return m


def plain(name='white', shade=1.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = [x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]; b.inputs['Base Color'].default_value = (shade,) * 3 + (1,); b.inputs['Roughness'].default_value = 1; b.inputs['Specular IOR Level'].default_value = 0
    return m


# ---------------------------------------------------------------- who and what
FARMER = dict(upper=.28, fore=.26, thigh=.42, shin=.42, hip=.93, shoulder=.43, wide=.215, neck=.555, hips=.095)
ALIEN = dict(upper=.38, fore=.42, thigh=.53, shin=.54, hip=1.14, shoulder=.47, wide=.185, neck=.60, hips=.085)
PALM = V((0, -.045, .085))


def grasped(eye, at, way, top, lies):
    """How a hand has to be (in the game's axes) to hold something at `at` that points along `way`."""
    r = frame((0, 0, 0), way, top) @ frame((0, 0, 0), *lies).inverted()
    return V(at) - r @ PALM, r


def held(hand, part, ahead, top, ident):
    return put('Props', part, hand @ Matrix.Translation(PALM) @ frame((0, 0, 0), ahead, top), ident)


def body(who, root, arms, legs, lean=0, twist=0, head=(0, 0), low=0, gun=False, torch=False):
    """arms, legs: for the left and the right, which way each bone goes, seen from their own chest."""
    d, f = (FARMER, 'Farmer') if who == 'Farmer' else (ALIEN, 'Alien')
    number[0] += 20; i = number[0]
    hips = root @ Matrix.Translation(V((0, d['hip'] - low, 0))) @ turned((0, 0, 0), twist, lean)
    put(f, 'Torso', hips, i); put(f, 'Head', hips @ turned((0, d['neck'], .005), head[0], head[1] - lean), i + 1)
    for s, (up, fo, hand), (th, sh) in zip((-1, 1), arms, legs):
        a = V((d['wide'] * s, d['shoulder'], 0)); up, fo = V(up).normalized(), V(fo).normalized(); q = a + up * d['upper']; w = q + fo * d['fore']
        put(f, 'UpperArm', hips @ frame(a, up, (0, 0, -1), s < 0), i + 2 + s); put(f, 'Forearm', hips @ frame(q, fo, (.3 * s, .3, -1), s < 0), i + 2 + s)
        h = hips @ frame(w, fo, (0, 1, .2) if fo.y < .5 else (-.5 * s, .2, -1), s < 0); put(f, 'Hand' + hand, h, i + 5 + s)
        if who == 'Alien' and s > 0: put(f, 'Emitter', hips @ frame(q, fo, (.3 * s, .3, -1)), i + 7)
        if gun and s > 0: held(h, 'Gun', (-.64, 0, .77), (-.77, 0, -.64), i + 8)
        b = root @ Matrix.Translation(V((0, d['hip'] - low, 0))); q = V((d['hips'] * s, -.02, 0)); th, sh = V(th).normalized(), V(sh).normalized(); k = q + th * d['thigh']
        put(f, 'Thigh', b @ frame(q, th, (0, 0, 1), s < 0), i + 10 + s); put(f, 'Shin', b @ frame(k, sh, (0, 0, 1), s < 0), i + 10 + s)
        toe = V((.2 * s, 0, 1)); toe = toe - sh * toe.dot(sh) * .75
        put(f, 'Foot', b @ frame(k + sh * d['shin'], toe, -sh, s < 0), i + 13 + s)


def own(f, eye, k, want, shoulder, bend, fingers, palm, grasp, turn=None):
    """One arm seen by whose it is, as TakenPose.Own does it. eye: the camera (right, up, ahead)."""
    d = FARMER if f == 'Farmer' else ALIEN
    s = -1 if k == 0 else 1; want, shoulder, bend = V(want), V(shoulder), V(bend); arm = want - shoulder; most = (d['upper'] + d['fore']) * .96
    if arm.length > most: shoulder = want - arm.normalized() * most; arm = want - shoulder
    a, b, c = d['upper'], d['fore'], arm.length; x = (a * a - b * b + c * c) / (2 * c); h = math.sqrt(max(0, a * a - x * x)); n = arm.normalized(); out = (bend - n * bend.dot(n)).normalized(); elbow = shoulder + n * x + out * h
    number[0] += 5; i = number[0]
    put(f, 'UpperArm', eye @ frame(shoulder, elbow - shoulder, out, s < 0), i); put(f, 'Forearm', eye @ frame(elbow, want - elbow, out, s < 0), i)
    if f == 'Alien' and k: put(f, 'Emitter', eye @ frame(elbow, want - elbow, out), i + 2)
    hand = eye @ (Matrix.Translation(want) @ turn if turn else frame(want, (want - elbow).normalized() + V(fingers), palm, s < 0)); put(f, 'Hand' + grasp, hand, i + 1)
    return hand


def cow(m, swing=(25, -30, -20, 35), head=0):
    number[0] += 6; i = number[0]; p = model('Cow'); g = lambda q: V((-q.x, q.z, -q.y))
    put('Cow', 'Body', m, i)
    def hung(part, a, x=0, n=1):
        at = g(p[part][1]); put('Cow', part, m @ Matrix.Translation(V((x, 0, 0))) @ turned(at, 0, a) @ Matrix.Translation(-at), i + n)
    hung('Head', head, 0, 1); hung('Tail', -60, 0, 2)
    for n, (part, x) in enumerate((('LegF', -.19), ('LegF', .19), ('LegB', -.19), ('LegB', .19))): hung(part, swing[n], x, 3 + n % 2)


def ship(m, legs):
    i = number[0] = number[0] + 8
    for n, part in enumerate(('Hull', 'Ring', 'Emitter', 'Pod')): put('Ship', part, m, i + min(n, 2))
    if legs < 1: put('Ship', 'Pilot', m, i + 4)
    for k in range(3): put('Ship', 'Leg', m @ turned((0, 0, 0), 60 + 120 * k) @ Matrix.Diagonal((1, legs, 1, 1)) if legs == 1 else m @ turned((0, 0, 0), 60 + 120 * k) @ Matrix.Translation(V((0, 2.4, 0))) @ Matrix.Diagonal((1, .09, 1, 1)) @ Matrix.Translation(V((0, -.2, 0))), i + 5)
    d = put('Ship', 'Dome', m, 900); d['alone'] = 'dome'


def cone(top, high, wide0, wide1, name='beam', way=None):
    """Light that can be seen: from top, straight down (or along way)."""
    n = 96; way = V(way or (0, -1, 0)).normalized(); m = frame(top, way, (0, 0, 1) if abs(way.y) > .9 else (0, 1, 0))
    pts = [C @ (m @ V((r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), z))) for z, r in ((0, wide0), (high, wide1)) for i in range(n)]
    me = bpy.data.meshes.new(name); me.from_pydata(pts, [], [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]); me.polygons.foreach_set('use_smooth', [True] * n); me.materials.append(paint())
    o = bpy.data.objects.new(name, me); o['alone'] = name; o.pass_index = 901; bpy.context.scene.collection.objects.link(o)


def farm(gone=()):
    for part in model('Farm'):
        if part not in gone: put('Farm', part, ident=100 + number[0]); number[0] += 1
    import json
    plan = json.load(open(os.path.join(HERE, '..', '..', 'Art', 'Taken', 'farm.json')))
    for h in plan['hideouts']: put('Props', h['what'], turned((h['at'][0], 0, h['at'][1]), h['turn']), 60)


def corn(low=(-34, -28), high=(-9, -9), skip=lambda x, z: False):
    z = low[1] + .4
    while z < high[1]:
        x = low[0] + 2.4 * (.2 + .3 * rnd.random())
        while x < high[0] - .2:
            if not skip(x, z): put('Plants', 'Corn%d' % rnd.randrange(3), turned((min(x, high[0] - 1.2), 0, z + .1 * (rnd.random() - .5)), rnd.randrange(2) * 180) @ Matrix.Diagonal((1, .92 + .16 * rnd.random(), 1, 1)), 70 + rnd.randrange(9))
            x += 2.35
        z += .8


def grass(n, box, clear=lambda x, z: False):
    for _ in range(n):
        x, z = rnd.uniform(*box[0]), rnd.uniform(*box[1])
        if not clear(x, z): put('Plants', 'Grass%d' % rnd.choice((0, 0, 1, 1, 2)), turned((x, 0, z), 360 * rnd.random(), size=.8 + .6 * rnd.random()), 50)


# ---------------------------------------------------------------- the picture
def camera(eye, to, high_fov):
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s = bpy.context.scene; s.collection.objects.link(c); s.camera = c
    c.location = G(*eye); c.rotation_euler = (G(*to) - G(*eye)).to_track_quat('-Z', 'Y').to_euler(); c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(high_fov); c.data.clip_start, c.data.clip_end = .03, 600
    return c


def light(group, kind, at, power, to=None, size=.02, spread=60, blend=.15):
    l = bpy.data.lights.new(group, kind); l.energy = power
    if kind == 'SUN': l.angle = size
    else: l.shadow_soft_size = size
    if kind == 'SPOT': l.spot_size, l.spot_blend = math.radians(spread), blend
    o = bpy.data.objects.new(group, l); o['group'] = group; o.location = G(*at)
    if to is not None: o.rotation_euler = (G(*to) - G(*at)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)


def shoot(name, scale):
    import OpenEXR
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; W, H = int(1920 * scale), int(1080 * scale)
    s.render.image_settings.media_type = 'MULTI_LAYER_IMAGE'; s.render.image_settings.file_format = 'OPEN_EXR_MULTILAYER'; s.render.image_settings.color_depth = '32'
    s.view_settings.view_transform = 'Raw'; vl = s.view_layers[0]; vl.use_pass_normal = vl.use_pass_z = vl.use_pass_object_index = True
    for a in ('alb', 'made', 'uv'):
        q = vl.aovs.add(); q.name = a; q.type = 'COLOR'
    w = s.world = bpy.data.worlds.new('w'); w.use_nodes = True; bg = w.node_tree.nodes['Background']; bg.inputs[0].default_value = (0, 0, 0, 1)
    s.cycles.max_bounces = 0; alone = {}; solid = []
    for o in s.objects:
        if o.type == 'MESH': (alone.setdefault(o['alone'], []) if 'alone' in o else solid).append(o)
    lamps = [o for o in s.objects if o.type == 'LIGHT']; out = {}

    def go(tag, size, samples, keep):
        s.render.resolution_x, s.render.resolution_y = size; s.cycles.samples = samples; s.cycles.use_denoising = samples > 1; s.cycles.pixel_filter_type = 'BOX' if samples == 1 else 'BLACKMAN_HARRIS'; s.cycles.filter_width = .01 if samples == 1 else 1.5
        f = os.path.join(OUT, f'{name}_{tag}.exr'); s.render.filepath = f; bpy.ops.render.render(write_still=True); ch = {}
        for part in OpenEXR.File(f, separate_channels=True).parts:
            for k, v in part.channels.items(): ch[k] = np.asarray(v.pixels, np.float32)
        os.remove(f); get = lambda *e: np.stack([next(v for k, v in ch.items() if k.endswith(q)) for q in e], -1).squeeze()
        for k, e in keep.items(): out[f'{tag}_{k}' if tag != 'a' else k] = get(*e).astype(np.float16 if k not in ('z', 'id') else np.float32)

    data = dict(alb=('alb.R', 'alb.G', 'alb.B'), made=('made.R', 'made.G', 'made.B'), uv=('uv.R', 'uv.G'), n=('Normal.X', 'Normal.Y', 'Normal.Z'), z=('Depth.Z',), id=('Object Index.X',))
    for o in lamps: o.hide_render = True
    for q in alone.values():
        for o in q: o.hide_render = True
    go('a', (W * 2, H * 2), 1, data)
    for o in solid: o.hide_render = True
    for tag, obs in alone.items():
        for o in obs: o.hide_render = False
        go(tag, (W * 2, H * 2), 1, dict(n=data['n'], z=data['z'], id=data['id']))
        for o in obs: o.hide_render = True
    for o in solid: o.hide_render = False
    vl.material_override = plain(); s.cycles.max_bounces = 1
    for g in dict.fromkeys(o['group'] for o in lamps):
        for o in lamps: o.hide_render = o['group'] != g
        go('l_' + g, (W, H), 24, dict(v=('Combined.G',)))
    c = s.camera; out['cam'] = np.array(c.matrix_world, np.float32); out['fov'] = np.array([c.data.angle]); out['spots'] = np.array([seen(c, *p) for p in SPOTS], np.float32)
    np.savez(os.path.join(OUT, name + '.npz'), **out); print(name, {k: v.shape for k, v in out.items()}, flush=True)


SPOTS = []  # places the lettering wants to know about: x, y (0 to 1, from the top left)


def seen(c, x, y, z):
    from bpy_extras.object_utils import world_to_camera_view
    q = world_to_camera_view(bpy.context.scene, c, G(x, y, z)); return q.x, 1 - q.y


def fly():
    """From behind the ship: it has a cow in its beam and is at the barn's roof; the farmer runs."""
    at = V((-7.6, 0, .6)); high = 9.2
    farm(gone=('Roof2', 'Roof3')); corn(skip=lambda x, z: False)
    ship(turned((at.x, high, at.z), 20, 9, 5), 0)
    put('Farm', 'Roof3', turned((-9.6, 3.3, 1.9), 24, 30, -20) @ Matrix.Translation(V((6.78, -5.4, -7))))
    cow(turned((at.x - .05, 9.0, at.z - .3), -112, 10, -20, 1.2) @ Matrix.Translation(V((0, -.9, 0))), head=-18)
    body('Farmer', turned((.3, 0, 1.6), 140), [((-.35, -.75, -.6), (-.1, -.25, 1), 'Fist'), ((.35, -.6, .7), (-.1, .75, .7), 'Fist')], [((-.05, -.75, .65), (0, -.85, -.55)), ((.05, -.9, -.45), (0, -.35, -.95))], lean=20, head=(-35, -14), low=.03)
    for x, z, y in ((4.6, 22.6, 80), (8, 24.4, 200), (13.5, 21.6, 300)): cow(turned((x, 0, z), y), (0, 0, 0, 0), 20)
    grass(700, ((-9, 34), (-30, 28)), lambda x, z: abs(x + 1) < 5 and -4 < z < 12 or (-21.5 < x < -4.5 and 3.5 < z < 16.5) or (11.5 < x < 24.5 and -18.5 < z < -7.5))
    cone((at.x, high + 2.3, at.z), high + 2.27, .62, 2.6)
    light('moon', 'SUN', (0, 0, 0), 3.1, (-.62, -.62, .30), .004)
    light('beam', 'SPOT', (at.x, high + 2.2, at.z), 9000, (at.x, 0, at.z), .25, 28, .1); light('beam', 'POINT', (at.x, 1.2, at.z - .3), 260, size=.6)
    for p, w in (((-13, 2.6, 9.5), 700), ((18, 2.2, -13), 420), ((16.5, 2.4, 11.5), 260), ((-3.4, 4.6, 1.6), 260)): light('warm', 'POINT', p, w, size=.1)
    SPOTS[:] = [(at.x, high + 3, at.z), (at.x, 9.0, at.z), (.3, 1, 1.6), (at.x, 0, at.z), (-13, 5, 8), (.3, 1.9, 1.6)]
    camera((.2, 9.5, -14.6), (-5.0, 6.75, 1.0), 57)


def foot():
    """Out of the farmer's eyes: the alien comes for them, its ship behind it."""
    me = V((2.6, 1.62, -4.6)); alien = V((1.80, 0, -2.15)); parked = V((-1.5, 0, 5.4))
    farm(gone=('Roof2', 'Roof3', 'Roof6')); corn(low=(-20, -20)); ship(turned(parked, 15), 1)
    look = V((1.86, 1.66, -2.15)) - me; yaw = math.degrees(math.atan2(look.x, look.z)); pitch = -math.degrees(math.atan2(look.y, math.hypot(look.x, look.z)))
    body('Alien', turned(alien, yaw + 180 + 6), [((-.80, .02, .62), (-.02, .80, .62), 'Open'), ((.82, -.10, .55), (.10, .72, .74), 'Open')], [((-.10, -.80, .62), (-.02, -.95, -.38)), ((.12, -.95, -.30), (.02, -.72, -.70))], lean=17, head=(0, 6), low=.13)
    eye = turned(me, yaw, pitch)
    lies = (-.64, 0, .77), (-.77, 0, -.64); wrist, turn = grasped(eye, (.20, -.20, .40), (-.16, .035, 1), (0, 1, 0), lies)
    r = own('Farmer', eye, 1, wrist, (.24, -.32, -.06), (.75, -1, -.2), (0, 0, 1), (1, 0, 0), 'Grip', turn); held(r, 'Gun', *lies, number[0] + 3)
    l = own('Farmer', eye, 0, (-.22, -.20, .46), (-.24, -.32, -.06), (-.75, -1, -.2), V((.95, .3, 0)) * 14, (.3, -.95, 0), 'Grip')
    held(l, 'Torch', (-1, 0, 0), (0, 1, 0), number[0] + 3)
    grass(700, ((-9, 16), (-5, 14)), lambda x, z: (x + 1) ** 2 + (z - 5) ** 2 < 16 or math.hypot(x - me.x, z - me.z) < 1.3)
    t = eye @ V((-.10, -.16, .60)); light('torch', 'SPOT', tuple(t), 700, tuple(alien + V((.05, 1.55, 0))), .02, 47, .10)
    light('moon', 'SUN', (0, 0, 0), 3.1, (-.62, -.50, .05), .004)
    light('beam', 'SPOT', (parked.x, 2.25, parked.z), 1600, (parked.x, 0, parked.z), .3, 110, .5); light('beam', 'POINT', (parked.x, 1.0, parked.z), 160, size=.4)
    for p, w in (((-13, 2.6, 9.5), 700), ((-3.4, 4.6, 1.6), 200)): light('warm', 'POINT', p, w, size=.1)
    SPOTS[:] = [(alien.x, 1.95, alien.z), tuple(parked + V((0, 3, 0))), tuple(alien + V((0, 1.2, 0)))]
    camera(tuple(me), tuple(me + look), 62)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True)
    {'fly': fly, 'foot': foot}[sys.argv[1]](); shoot(sys.argv[1], float(sys.argv[2]) if len(sys.argv) > 2 else 1)
