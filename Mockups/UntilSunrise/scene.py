"""Three moments of Until Sunrise with the game's own graveyard and models: where everything is and what light falls on it. film.py films them.
python3 scene.py prey|hunter|dawn [scale]   writes OUT/<name>.npz: colours, normals, places, and each light by itself."""
import bpy, json, math, os, random, struct, sys
import numpy as np
from mathutils import Matrix, Vector
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get('OUT', os.path.join(HERE, 'work'))
V = Vector
C = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))  # the game's axes to Blender's
G = lambda p: V((-p[0], -p[2], p[1]))
LOOKS = ['Lit', 'Unlit', 'Glow', 'Smoke', 'Mist', 'Beam', 'Sky', 'Stone', 'Blocks', 'Earth', 'Wood', 'Hedge', 'Hide', 'Plants']
MONSTER, SURVIVOR, TRAP, MARK = 20, 21, 22, 23
RED, BLUE = (1.0, .36, .32), (.28, .62, 1.0)


def load():
    """What Tools/NightShapes wrote."""
    f = open(os.path.join(OUT, 'night.bin'), 'rb').read(); p = 0; models, yard, flames = {}, [], []
    while True:
        n, = struct.unpack_from('<i', f, p); p += 4
        if not n: return models, yard, flames
        h = json.loads(f[p:p + n]); p += n; nv, nt = h['verts'], h['tris']
        take = lambda k, w, t: np.frombuffer(f, t, k * w, p).reshape(-1, w)
        h['v'] = take(nv, 3, '<f4'); p += nv * 12; h['n'] = take(nv, 3, '<f4'); p += nv * 12; h['c'] = take(nv, 4, '<f4'); p += nv * 16; h['t'] = take(nt, 3, '<i4'); p += nt * 12
        if not h['name'].startswith('yard'): models[h['name']] = h
        elif nt: yard.append(h)
        elif max(h['x']) < .1: flames.append(h['at'])


MODELS, YARD, FLAMES = load()


def paint():
    m = bpy.data.materials.get('data')
    if m: return m
    m = bpy.data.materials.new('data'); m.use_nodes = True; t = m.node_tree; n, l = t.nodes, t.links; n.clear()
    out = n.new('ShaderNodeOutputMaterial'); e = n.new('ShaderNodeEmission'); l.new(e.outputs[0], out.inputs[0])
    for name in ('Col', 'Made'):
        q, a = n.new('ShaderNodeVertexColor'), n.new('ShaderNodeOutputAOV'); q.layer_name = name; a.aov_name = name.lower(); l.new(q.outputs['Color'], a.inputs['Color'])
    q, a = n.new('ShaderNodeNewGeometry'), n.new('ShaderNodeOutputAOV'); a.aov_name = 'pos'; l.new(q.outputs['Position'], a.inputs['Color'])
    return m


parts = [0]


def mesh(name, v, n, c, t, kind, tint=(1, 1, 1)):
    """c: colour and alpha of every corner. Each shape that hangs together gets its own number."""
    _, same = np.unique(np.round(v, 4), axis=0, return_inverse=True); same = same.ravel(); q = same[t]; k = same.max() + 1
    _, whole = connected_components(coo_matrix((np.ones(len(q) * 2), (np.r_[q[:, 0], q[:, 1]], np.r_[q[:, 1], q[:, 2]])), shape=(k, k)), False); whole = whole[same] + parts[0]; parts[0] = whole.max() + 1
    me = bpy.data.meshes.new(name); b = np.stack([-v[:, 0], -v[:, 2], v[:, 1]], -1); f = t[:, ::-1]
    me.vertices.add(len(b)); me.vertices.foreach_set('co', b.astype('f').ravel()); me.loops.add(f.size); me.loops.foreach_set('vertex_index', f.ravel().astype('i')); me.polygons.add(len(f)); me.polygons.foreach_set('loop_start', np.arange(0, f.size, 3, 'i')); me.update(calc_edges=True)
    me.polygons.foreach_set('use_smooth', [True] * len(f)); me.normals_split_custom_set_from_vertices(np.stack([-n[:, 0], -n[:, 2], n[:, 1]], -1).tolist())
    for layer, d in (('Col', np.c_[c[:, :3] * tint, np.ones(len(c))]), ('Made', np.stack([np.full(len(c), kind), whole, c[:, 3], np.ones(len(c))], -1))):
        me.color_attributes.new(layer, 'FLOAT_COLOR', 'POINT').data.foreach_set('color', d.astype('f').ravel())
    me.materials.append(paint()); return me


def show(me, m=None, ident=1, alone=None):
    o = bpy.data.objects.new(me.name, me); o.pass_index = ident
    if m: o.matrix_world = C @ m @ C.inverted()
    if alone: o['alone'] = alone
    bpy.context.scene.collection.objects.link(o); return o


def at(x=0, y=0, z=0, pitch=0, yaw=0, roll=0, size=1):
    """A place and a turn, as Unity's Euler has them: roll, then pitch, then yaw."""
    e = lambda a, ax: Matrix.Rotation(math.radians(a), 4, ax)
    return Matrix.Translation(V((x, y, z))) @ e(yaw, 'Y') @ e(pitch, 'X') @ e(roll, 'Z') @ (Matrix.Diagonal((*size, 1)) if isinstance(size, tuple) else Matrix.Scale(size, 4))


made = {}


def put(name, m, ident, kind, tint=(1, 1, 1), alone=None):
    key = name, kind, tuple(tint)
    if key not in made: h = MODELS[name]; made[key] = mesh(name, h['v'], h['n'], h['c'], h['t'], kind, tint)
    return show(made[key], m, ident, alone)


def yard(gone=lambda h: False):
    for i, h in enumerate(YARD):
        r = np.array([h['x'], h['y'], h['z']]); v = h['v'] @ r + np.array(h['at']); n = h['n'] @ r; n /= np.linalg.norm(n, axis=1, keepdims=True) + 1e-9
        kind = LOOKS.index(h['look']); show(mesh(f"yard{i}", v.astype(np.float64), n, h['c'], h['t'], kind), ident=3 if kind == 1 else 4 if v[:, 1].min() > 5.5 else 1)


# ---------------------------------------------------------------- who is where; the joints are NightActors.cs's
def monster(root, legs=(35, -35), torso=(30, 0, 4), head=(-24, 0, 6), jaw=32, arms=((-60, 0, -14), (-125, 0, 22)), fore=(-38, -30), knee=0):
    M = lambda name, m, i: put(name, m, i, MONSTER)
    for s, a in zip((-1, 1), legs): M('MonsterLeg', root @ at(.17 * s, 1.15, 0, a), 30 + s)
    t = root @ at(0, 1.15, 0, *torso); M('MonsterTorso', t, 33); h = t @ at(0, 1.08, .22, *head)
    M('MonsterSkull', h, 34); M('MonsterJaw', h @ at(0, -.02, -.02, jaw), 35); M('AntlerLeft', h @ at(-.07, .2, -.04), 36); M('AntlerRight', h @ at(.07, .2, -.04), 36)
    for s, a, f in zip((-1, 1), arms, fore):
        q = t @ at(.36 * s, .86, 0, *a); M('MonsterArm', q, 38 + s); M('MonsterForearm', q @ at(0, -.68, 0, f), 41 + s)
    eyes = [h @ V((s * .112, .097, .118)) for s in (-1, 1)]
    return dict(eyes=eyes, heart=t @ V((0, .55, .2)), head=h @ V((0, .1, .1)), chest=t @ V((0, .6, 0)))


def survivor(root, legs=(38, -38), lean=10, left=-48, right=(-75, 0, 0), turn=0, tint=RED):
    S = lambda name, m, i, c=(1, 1, 1): put(name, m, i, SURVIVOR, c)
    for s, a in zip((-1, 1), legs): S('Leg', root @ at(.11 * s, .88, 0, a), 50 + s)
    u = root @ at(0, .88, 0, lean, turn); S('Jacket', u, 53, tint); S('Gear', u, 54)
    l, r = u @ at(-.27, .5, 0, left), u @ at(.27, .5, 0, *right); S('Sleeve', l, 55, tint); S('Sleeve', r, 56, tint); S('Hand', l, 57)
    q = r @ at(0, -.56, 0, 90); S('HeldTorch', q, 58); return q


def bear(m, shut, i):
    put('BearBase', m, i, TRAP); put('BearJaw', m @ at(0, .05, 0, -82 * shut), i, TRAP); put('BearJaw', m @ at(0, .05, 0, 0, 180) @ at(0, 0, 0, -82 * shut), i, TRAP)


# ---------------------------------------------------------------- the picture
def camera(eye, to, fov, roll=0):
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s = bpy.context.scene; s.collection.objects.link(c); s.camera = c
    c.location = G(eye); q = (G(to) - G(eye)).to_track_quat('-Z', 'Y'); c.rotation_euler = (q.to_matrix() @ Matrix.Rotation(math.radians(roll), 3, 'Z')).to_euler(); c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(fov); c.data.clip_start, c.data.clip_end = .03, 600
    way = V(to) - V(eye); yaw = math.degrees(math.atan2(way.x, way.z)); pitch = -math.degrees(math.atan2(way.y, math.hypot(way.x, way.z)))
    return at(*eye, pitch, yaw, roll)


def light(group, kind, where, power, to=None, size=.05, spread=60, blend=.15):
    l = bpy.data.lights.new(group, kind); l.energy = power
    if kind == 'SUN': l.angle = size
    else: l.shadow_soft_size = size
    if kind == 'SPOT': l.spot_size, l.spot_blend = math.radians(spread), blend
    o = bpy.data.objects.new(group, l); o['group'] = group; o.location = G(where)
    if to is not None: o.rotation_euler = (G(to) - G(where)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)


LANTERNS = [(2.6, -7), (-8.6, 11.2), (14, 8.8), (-13.6, -9.2), (16.6, -6.4)]
SPOTS = {}  # places film.py wants to know about


def lamps():
    for x, z in LANTERNS:
        p = (x, 2.66, z); light('lamps', 'POINT', p, 150, size=.08); SPOTS.setdefault('lantern', []).append(p)
    light('lamps', 'POINT', (-1.6, 1.9, 2.5), 90, size=.15)
    SPOTS['flame'] = list(FLAMES)


def sunlike(group, way, power, size=.01): light(group, 'SUN', (0, 0, 0), power, tuple(-V(way)), size); SPOTS[group] = [tuple(V(way).normalized() * 400)]


def shoot(name, scale):
    import OpenEXR
    from bpy_extras.object_utils import world_to_camera_view
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; W, H = int(1920 * scale), int(1080 * scale); s.render.use_persistent_data = True
    s.render.image_settings.media_type = 'MULTI_LAYER_IMAGE'; s.render.image_settings.file_format = 'OPEN_EXR_MULTILAYER'; s.render.image_settings.color_depth = '32'
    s.view_settings.view_transform = 'Raw'; vl = s.view_layers[0]; vl.use_pass_normal = vl.use_pass_z = vl.use_pass_object_index = True
    for a in ('col', 'made', 'pos'):
        q = vl.aovs.add(); q.name = a; q.type = 'COLOR'
    w = s.world = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0, 0, 0, 1)
    s.cycles.max_bounces = 0; alone = {}; solid = []
    for o in s.objects:
        if o.type == 'MESH': (alone.setdefault(o['alone'], []) if 'alone' in o else solid).append(o)
    lights = [o for o in s.objects if o.type == 'LIGHT']; out = {}

    def go(tag, size, samples, keep):
        s.render.resolution_x, s.render.resolution_y = size; s.cycles.samples = samples; s.cycles.use_denoising = samples > 1; s.cycles.pixel_filter_type = 'BOX' if samples == 1 else 'BLACKMAN_HARRIS'; s.cycles.filter_width = .01 if samples == 1 else 1.5
        f = os.path.join(OUT, f'{name}_{tag}.exr'); s.render.filepath = f; bpy.ops.render.render(write_still=True); ch = {}
        for part in OpenEXR.File(f, separate_channels=True).parts:
            for k, v in part.channels.items(): ch[k] = np.asarray(v.pixels, np.float32)
        os.remove(f); get = lambda e: next(v for k, v in ch.items() if k.endswith(e))
        for k, e in keep.items(): out[k if tag == 'a' else f'{tag}_{k}'] = np.stack([get(q) for q in e], -1).squeeze().astype(np.float32 if k in ('z', 'id', 'made', 'pos') else np.float16)

    data = dict(alb=('col.R', 'col.G', 'col.B'), made=('made.R', 'made.G', 'made.B'), pos=('pos.R', 'pos.G', 'pos.B'), n=('Normal.X', 'Normal.Y', 'Normal.Z'), z=('Depth.Z',), id=('Object Index.X',))
    for o in lights: o.hide_render = True
    for q in alone.values():
        for o in q: o.hide_render = True
    go('a', (W * 2, H * 2), 1, data)
    for o in solid: o.hide_render = True
    for tag, obs in alone.items():
        for o in obs: o.hide_render = False
        go(tag, (W * 2, H * 2), 1, dict(z=data['z'], id=data['id'], made=data['made'], pos=data['pos']))
        for o in obs: o.hide_render = True
    for o in solid: o.hide_render = False
    m = bpy.data.materials.new('white'); m.use_nodes = True; b = [x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]; b.inputs['Base Color'].default_value = (1, 1, 1, 1); b.inputs['Roughness'].default_value = 1; b.inputs['Specular IOR Level'].default_value = 0
    vl.material_override = m; s.cycles.max_bounces = 1
    for g in dict.fromkeys(o['group'] for o in lights):
        for o in lights: o.hide_render = o['group'] != g
        for o in solid: o.visible_shadow = not (g == 'torch' and o.pass_index >= 90)  # our own hands
        go('l_' + g, (W, H), 16, dict(v=('Combined.G',)))
    for o in lights: o.hide_render = True
    for o in solid: o.visible_shadow = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); s.cycles.max_bounces = 0; go('l_open', (W, H), 24, dict(v=('Combined.G',)))  # how much sky each place sees
    c = s.camera; out['cam'] = np.array(c.matrix_world, np.float32); out['fov'] = np.array([c.data.angle])
    for k, ps in SPOTS.items():
        q = [world_to_camera_view(s, c, G(p)) for p in ps]; out['s_' + k] = np.array([(p.x, 1 - p.y, p.z) for p in q], np.float32)
    np.savez(os.path.join(OUT, name + '.npz'), **out); print(name, len(out), flush=True)


# ---------------------------------------------------------------- the three moments
def prey():
    """Out of the survivor's eyes, in the dead of night: it comes down the path from the chapel, and there's a trap between them."""
    me = (1.0, 1.62, -15.3); yard(); eye = camera(me, (-.05, 1.92, -8.0), 64, -2)
    it = monster(at(-.45, 0, -11.35, 0, 172), arms=((-78, 0, -26), (-138, 0, 26)), torso=(26, 0, -5), head=(-22, 6, 8))
    bear(at(-.02, 0, -12.45, 0, 24), 0, 60); put('Ring', at(-.02, .035, -12.45, size=(.85, 1, .85)), 61, MARK, alone='marks')
    r = eye @ at(.24, -.24, .46, -3, -5); put('HeldTorch', r, 90, SURVIVOR); put('HeldSleeve', r, 91, SURVIVOR, RED)
    bear(eye @ at(-.47, -.37, .66, -20, 25, 8, .30), .80, 92)
    t = eye @ V((.25, -.18, .75)); light('torch', 'SPOT', t, 900, it['chest'] + V((0, .2, 0)), .03, 50, .12); SPOTS['torch'] = [tuple(t)]
    sunlike('moon', (-.42, .50, .80), 2.6); lamps(); SPOTS['eyes'] = it['eyes']; SPOTS['heart'] = [it['heart']]; SPOTS['head'] = [it['head']]


def hunter():
    """Out of the monster's: glowing tracks between the headstones, and who left them."""
    me = (9.35, 2.0, -5.65); yard(); eye = camera(me, (10.15, 1.22, -13.0), 68, 1.5)
    run = (8.98, 0, -10.3); q = survivor(at(*run, 0, 187), legs=(46, -44), lean=13, left=-52, right=(-78, 0, -8), turn=-8)
    way = [(9.75, -6.9), (9.55, -7.8), (9.3, -8.7), (9.12, -9.5)]
    for i, ((x, z), (x2, z2)) in enumerate(zip(way, way[1:] + [run[::2]])):
        for k in (0, .5):
            a, b = x + (x2 - x) * k, z + (z2 - z) * k; yaw = math.degrees(math.atan2(x2 - x, z2 - z)); s = -1 if (2 * i + 2 * k) % 2 else 1; side = V((math.cos(math.radians(yaw)), 0, -math.sin(math.radians(yaw)))) * .17 * s
            put('Footprint', at(a + side.x, .04, b + side.z, 0, yaw, size=.52), 70 + 2 * i + int(k * 2), MARK, alone='marks')
    for s, name, lift, turn in ((-1, 'ClawLeft', .05, 0), (1, 'ClawRight', .11, 12)): put(name, eye @ at(s * (.40 if s < 0 else .47), -.40 + lift, .40, -14, -8 * s, turn), 95 + s, MONSTER)
    t = q @ V((0, .018, .26)); a = q @ V((0, .018, 4)); light('torch', 'SPOT', t, 700, a, .03, 58, .15); SPOTS['torch'] = [tuple(t), tuple(a)]
    light('aura', 'POINT', eye @ V((0, -.4, .9)), 90, size=.3); sunlike('moon', (.42, .42, -.81), 2.6); lamps(); SPOTS['prey'] = [(run[0], 1.2, run[2])]


def dawn():
    """The survivor's eyes again, two minutes later: in the chapel, as the sun comes up behind it."""
    me = (-.45, 1.62, -2.75); yard(); eye = camera(me, (.62, 2.78, 4.7), 70, 0)
    it = monster(at(1.32, 0, 2.05, 0, 196), legs=(14, -20), torso=(-12, 6, 6), head=(-38, 10, 14), jaw=46, arms=((-128, 0, -50), (-150, 0, 42)), fore=(-30, -52))
    r = eye @ at(.27, -.33, .46, 10, -9); put('HeldTorch', r, 90, SURVIVOR); put('HeldSleeve', r, 91, SURVIVOR, RED)
    sunlike('sun', (.345, .50, .93), 3.2); light('fire', 'POINT', tuple(V(it['chest']) + V((0, 0, -.4))), 160, size=.4); lamps()
    SPOTS['eyes'] = it['eyes']; SPOTS['heart'] = [it['heart']]; SPOTS['head'] = [it['head']]; SPOTS['chest'] = [it['chest']]


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True); name = sys.argv[1]
    {'prey': prey, 'hunter': hunter, 'dawn': dawn}[name](); shoot(name, float(sys.argv[2]) if len(sys.argv) > 2 else 1)
