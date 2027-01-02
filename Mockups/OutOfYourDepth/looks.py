"""python looks.py deepend|engraving|porthole|soundings [size .5] [samples 24]: renders into $DEPTH_WORK, and where things are on the screen into <look>.json"""
import importlib.util, json
from deep import *
_s = importlib.util.spec_from_file_location('shotgun_looks', os.path.join(HERE, '../../Art/Shotgun/source/looks.py')); S = importlib.util.module_from_spec(_s); _s.loader.exec_module(S)
camera, setup = S.camera, S.setup
def light(kind, *a, **k): o = S.light(kind, *a, **k); o.visible_glossy = kind == 'AREA'; return o
def sky(c, k): b = bpy.context.scene.world.node_tree.nodes['Background']; b.inputs[0].default_value = (*lin(rgb(c)), 1); b.inputs[1].default_value = k

YOU, RIVAL, LURE, THING, BIG = (-2.9, 1.2, -1.15), (6.1, 11.2, -2.5), (1.1, 14.2, 1.55), (.2, 27.0, .6), 1.32


class Nodes:
    """Shaders in fewer words."""
    def __init__(s, name): s.m = bpy.data.materials.new(name); s.m.use_nodes = True; s.N, s.L = s.m.node_tree.nodes, s.m.node_tree.links; s.p = s.N['Principled BSDF']; s.out = s.N['Material Output']; s.m.cycles.emission_sampling = 'NONE'
    def __call__(s, kind, *a, **k):
        n = s.N.new('ShaderNode' + kind)
        for q, v in k.items(): setattr(n, q, v)
        for i, v in enumerate(a):
            if v is not None: s.put(n.inputs[i], v)
        return n
    def put(s, i, v):
        if isinstance(v, bpy.types.Node): v = v.outputs[0]
        if isinstance(v, bpy.types.NodeSocket): s.L.new(v, i)
        else: i.default_value = (*v, 1) if isinstance(v, (tuple, list, np.ndarray)) and len(v) == 3 and i.type == 'RGBA' else v
    def math(s, op, *a): return s('Math', *a, operation=op)
    def ramp(s, v, a, b, lo=0., hi=1.): return s('MapRange', v, a, b, lo, hi, clamp=True)
    def mix(s, f, a, b, kind='MIX'): n = s.N.new('ShaderNodeMix'); n.data_type = 'RGBA'; n.blend_type = kind; s.put(n.inputs[0], f); s.put(n.inputs[6], a); s.put(n.inputs[7], b); return n.outputs[2]


def pinged(n, ping):
    """The front of the ping, running over whatever it meets. ping: where from, how far, colour, how bright, how long its tail."""
    at, far, col, k, tail = ping; g = n('NewGeometry'); d = n('VectorMath', g.outputs['Position'], tuple(at), operation='DISTANCE').outputs['Value']
    front = n.math('MULTIPLY', n.ramp(d, far - tail, far, 0, 1), n.ramp(d, far, far + .10, 1, 0)); front = n.math('POWER', front, 3.0); edge = n.math('MULTIPLY', n.ramp(d, far - .22, far - .05, 0, 1), n.ramp(d, far, far + .08, 1, 0)); e = n('Emission', tuple(lin(rgb(col))), n.math('MULTIPLY', n.math('ADD', front, n.math('MULTIPLY', edge, 5.0)), k))
    old = n.out.inputs[0].links[0].from_socket; n.L.new(n('AddShader', old, e).outputs[0], n.out.inputs[0])


def stuff(ping=None, glow=1.5, coat=0.0, name='all'):
    m = material(name, coat=coat, glow=glow)
    if ping: n = Nodes.__new__(Nodes); n.m = m; n.N, n.L = m.node_tree.nodes, m.node_tree.links; n.p = n.N['Principled BSDF']; n.out = n.N['Material Output']; pinged(n, ping)
    return m


def glass(tint='#dff4ff'):
    n = Nodes('glass'); f = n('Fresnel', 1.33); x = n('MixShader', n.math('ADD', n.math('MULTIPLY', f, .9), .03), n('BsdfTransparent', tuple(lin(rgb(tint)))), n('BsdfGlossy', (1., 1., 1.), .03)); n.L.new(x.outputs[0], n.out.inputs[0]); return n.m


def water(density, c, box, aniso=.55):
    n = Nodes('water'); n.N.remove(n.p); v = n('VolumeScatter', tuple(lin(rgb(c))), density, Anisotropy=None) if False else n('VolumeScatter'); v.inputs['Color'].default_value = (*lin(rgb(c)), 1); v.inputs['Density'].default_value = density; v.inputs['Anisotropy'].default_value = aniso; n.L.new(v.outputs[0], n.out.inputs['Volume']); return put(mesh(B(*box, '#ffffff'), [n.m], 'water'), None, 'water')


class Dive:
    """Everybody in their places: you (blue) have just pinged. To the right your rival (red). In the middle, something that looks like your rival."""
    def __init__(s, mats, flesh=None, skin={}, you=True, lit=1.0, turn=(188, 62, 74), lure_=True):
        s.mats, s.flesh = mats, flesh or mats; body, teeth, eyes, fins, st = leviathan(**skin); M = np.array(move(*THING)) @ size(BIG)
        for p, n in ((body, 'body'), (teeth, 'teeth'), (eyes, 'eyes'), (fins, 'fins')): s.add(p, M, n, s.flesh)
        a, b = lure(LURE, (M @ np.array([*st, 1]))[:3], skin.get('skin', '#2c2a33'), turn=turn[2], lamp=lit); s.add(a, None, 'lure'); s.add(b, None, 'flesh', s.flesh)
        if you: s.add(sub(BLUE, who=YOU_, number=1, lamp=lit), move(*YOU) @ rot('z', turn[0]) @ rot('x', 3), 'you')
        s.add(sub(RED, who=RIVAL_, number=2, lamp=lit), move(*RIVAL) @ rot('z', -turn[1]) @ rot('x', -7), 'rival')
        if lit: x, y, z = RIVAL; a = math.radians(-turn[1]); light('POINT', (x + 1.05 * math.sin(a), y - 1.05 * math.cos(a), z + .42), 70 * lit, '#ffe2b0', shadow_soft_size=.05)
        s.spots = dict(you=(YOU[0], YOU[1], YOU[2] + 1.7), rival=(RIVAL[0], RIVAL[1], RIVAL[2] + 1.75), rivallow=(RIVAL[0], RIVAL[1], RIVAL[2] - 1.0), lure=LURE, lurelow=(LURE[0], LURE[1], LURE[2] - 1.1), thing=(THING[0], THING[1] - 2, THING[2] + 4.4 * BIG))
    def add(s, p, m=None, name='o', mats=None): return put(mesh(p, mats or s.mats, name), m, name)


def spots(name, sp):
    from bpy_extras.object_utils import world_to_camera_view as wc; from mathutils import Vector; s = bpy.context.scene; bpy.context.view_layer.update(); o = {}
    for k, p in sp.items(): q = wc(s, s.camera, Vector([float(x) for x in p])); o[k] = [round(q.x * 1920), round((1 - q.y) * 1080)]
    json.dump(o, open(os.path.join(OUT, name + '.json'), 'w')); print(name, o, flush=True)


# ------------------------------------------------------------------ 1. the deep end of a swimming pool

def deepend(k, n):
    """A public pool after dark. The deep end goes on."""
    new(); ping = ((YOU[0], YOU[1] + 1, YOU[2]), 23.4, '#7dfff0', .20, 6.0); m = stuff(ping, 2.2, .3); fl = stuff(ping, 1.5, .7, 'flesh'); d = Dive([m, glass()], [fl, glass()], dict(skin='#1d2b31', belly='#6a5a55', gum='#7a2228', tooth='#f2e8c8', eye='#e9efc4')); sky('#04262c', .15)
    WL, WR, WB, TOP, LOW = -10.5, 12.0, 30.5, 9.2, -60
    def tiles(axis, stripes=()):
        """Little white tiles; stripes: (middle, width) of the black lanes."""
        q = Nodes('tiles'); g = q('SeparateXYZ', q('NewGeometry').outputs['Position']); u, v = g.outputs[axis], g.outputs[2]; b = q('TexBrick', q('CombineXYZ', u, v, 0.).outputs[0], offset=0., squash=1.); [q.put(b.inputs[i], x) for i, x in (('Color1', tuple(lin(rgb('#cfe9e4')))), ('Color2', tuple(lin(rgb('#9fcfca')))), ('Mortar', tuple(lin(rgb('#27474a')))), ('Scale', 1.), ('Mortar Size', .018), ('Mortar Smooth', .2), ('Brick Width', .42), ('Row Height', .42))]
        dirt = q.ramp(q('TexNoise', q('NewGeometry').outputs['Position'], None, .35, 5.).outputs[0], .38, .62, .45, 1.); c = q.mix(1., b.outputs[0], q('CombineColor', dirt, dirt, dirt).outputs[0], 'MULTIPLY')
        for mid, w in stripes: on = q.math('LESS_THAN', q.math('ABSOLUTE', q.math('SUBTRACT', u, mid)), w / 2); c = q.mix(on, c, q.mix(.06, tuple(lin(rgb('#0d1d2a'))), b.outputs[0]))
        q.put(q.p.inputs['Base Color'], c); q.p.inputs['Roughness'].default_value = .16; bu = q('Bump'); bu.inputs['Strength'].default_value = .5; bu.inputs['Distance'].default_value = .02; q.L.new(b.outputs[1], bu.inputs['Height']); bu.invert = True; q.L.new(bu.outputs[0], q.p.inputs['Normal']); pinged(q, ping); return q.m
    def plane(a, b, c, e, mat, name): return put(mesh(Part([a, b, c, e], [(0, 1, 2), (0, 2, 3)], rgb('#ffffff')), [mat], name), None, name)
    # the back wall, with a hole where the drain was
    hole = lambda a: (1 + .05 * math.sin(a * 5 + 1) + .05 * math.sin(a * 11)); r = 8.2; c0 = (THING[0], THING[2] + .2); A = np.linspace(0, 2 * np.pi, 121)[:-1]; V, F = [], []
    for a in A:
        sx, sz = math.cos(a), math.sin(a); R = r * hole(a); R = round(R * 4) / 4; t = min((WR - c0[0]) / sx if sx > 1e-6 else (WL - c0[0]) / sx if sx < -1e-6 else 1e9, (TOP + 2 - c0[1]) / sz if sz > 1e-6 else (LOW - c0[1]) / sz if sz < -1e-6 else 1e9); V += [(c0[0] + sx * R, WB, c0[1] + sz * R), (c0[0] + sx * t, WB, c0[1] + sz * t), (c0[0] + sx * R, WB + 1.4, c0[1] + sz * R)]
    q = len(A)
    for i in range(q): j = (i + 1) % q; F += [(i * 3, j * 3, j * 3 + 1), (i * 3, j * 3 + 1, i * 3 + 1), (i * 3, i * 3 + 2, j * 3 + 2), (i * 3, j * 3 + 2, j * 3)]
    put(mesh(Part(V, F, rgb('#ffffff')), [tiles(0, ((-6.6, 1.3), (8.6, 1.3)))], 'back'), None, 'back')
    d.add(B(-14, 14, WB + 6, WB + 6.2, -16, 16, '#020405', (1, 0, 0, 0)), None, 'dark'); d.add(join([B(-14, -13.8, WB + .6, WB + 6, -16, 16, '#020405', (1, 0, 0, 0)), B(13.8, 14, WB + .6, WB + 6, -16, 16, '#020405', (1, 0, 0, 0)), B(-14, 14, WB + .6, WB + 6, 14, 14.2, '#020405', (1, 0, 0, 0)), B(-14, 14, WB + .6, WB + 6, -14.2, -14, '#020405', (1, 0, 0, 0))]), None, 'dark'); side = tiles(1); plane((WL, -12, LOW), (WL, WB, LOW), (WL, WB, TOP + 2), (WL, -12, TOP + 2), side, 'left'); plane((WR, WB, LOW), (WR, -12, LOW), (WR, -12, TOP + 2), (WR, WB, TOP + 2), side, 'right')
    rr = random.Random(2)  # tiles that came off, and the grate
    for i in range(70): a = rr.uniform(0, 6.28); z = rr.uniform(.9, 1.25) * r; d.add(B(-.2, .2, -.2, .2, -.03, .03, '#cfe9e4', (.2, 0, 0, 0)), move(c0[0] + math.cos(a) * z, WB - rr.uniform(.5, 6), c0[1] + math.sin(a) * z - 1) @ rot('x', rr.uniform(0, 360)) @ rot('z', rr.uniform(0, 360)), 'loose')
    grate = join([tube([(6.4 * math.cos(a), 0, 6.4 * math.sin(a)) for a in np.linspace(0, 2 * np.pi, 49)], [.28] * 49, '#8fa3a6', 8, 2, (.3, .9, 0, 0))] + [tube([(x, .8 * math.exp(-((x + 1) / 2.5) ** 2) * math.cos(z), z) for z in np.linspace(-math.sqrt(6.4 ** 2 - x * x), math.sqrt(6.4 ** 2 - x * x), 7)], [.15] * 7, '#8fa3a6', 7, 3, (.3, .9, 0, 0)) for x in np.arange(-5.6, 5.7, 1.12)])
    d.add(grate, move(-7.6, 25.5, -10.6) @ rot('z', 28) @ rot('x', 62), 'grate')
    # how deep it is, painted on the wall
    f = bpy.data.fonts.load(os.path.join(HERE, 'fonts/Overpass-Black.ttf')); ink = Nodes('paint'); ink.p.inputs['Base Color'].default_value = (*lin(rgb('#0b1a26')), 1); ink.p.inputs['Roughness'].default_value = .3; pinged(ink, ping)
    def word(t, at, size_, turn): cu = bpy.data.curves.new('w', 'FONT'); cu.body = t; cu.font = f; cu.size = size_; cu.align_x = cu.align_y = 'CENTER'; cu.materials.append(ink.m); put(cu, move(*at) @ rot('z', turn) @ rot('x', 90), 'word')
    for t, y, z, sz in (('2 m', 17.5, 6.5, 2.3), ('20 m', 17.5, 2.9, 2.3), ('200 m', 17.5, -.7, 2.3)): word(t, (WL + .02, y, z), sz, 90)
    word('NO DIVING', (WR - .02, 19, 5.1), 1.9, -90)
    for z in (4.0, ): d.add(join([B(-.02, .02, -5.6, 5.6, z, z + .13, '#b3202a', (.3, 0, 0, 0))]), move(WR - .03, 19, 0), 'line')
    # lamps in the walls, a ladder, and what swimmers lose
    lamp = join([lathe(round_([(.1, .62), (-.1, .66), (-.16, .58), (-.1, .48)], 4), '#c9d6d8', 32, (.2, .95, 0, 0)), lathe([(-.08, 0), (-.08, .5)], '#eafff4', 28, (.2, 0, 4.0, 0))])
    for x, y, z, t, w in ((WL + .05, 11.5, 4.2, 90, 2400), (WL + .05, 27, -6.2, 90, 1500), (WR - .05, 12.4, -4.9, -90, 2100), (WR - .05, 27.5, 7.2, -90, 1100)):
        d.add(lamp, move(x, y, z) @ rot('z', t), 'lamp'); e = light('SPOT', (x + (.3 if t > 0 else -.3), y, z), w, '#b8fff0', (x + (10 if t > 0 else -10), y + 1.5, z - 1.5), spot_size=math.radians(105), spot_blend=.9, shadow_soft_size=.35)
    st = (.16, .95, 0, 0); d.add(join([tube([(0, y, 12), (0, y, -30)], [.055, .055], '#dfe8ea', 10, 2, st) for y in (-.35, .35)] + [tube([(0, -.35, z), (0, .35, z)], [.045, .045], '#dfe8ea', 8, 2, st) for z in np.arange(-30, 9.5, .62)]), move(WL + .45, 7.6, 0), 'ladder')
    top = Nodes('top'); w = top('TexNoise', top('NewGeometry').outputs['Position'], None, .55, 3., .55); w2 = top('TexVoronoi', top('VectorMath', top('NewGeometry').outputs['Position'], w.outputs[1], operation='ADD').outputs[0], None, .6, feature='DISTANCE_TO_EDGE'); top.L.new(top('Emission', tuple(lin(rgb('#8ffff0'))), top.math('ADD', top.ramp(w2.outputs[0], 0., .14, .55, .05), .01)).outputs[0], top.out.inputs[0]); plane((-40, -14, TOP), (40, -14, TOP), (40, WB, TOP), (-40, WB, TOP), top.m, 'top')
    for x in (-3.8, 4.3): d.add(join([ball((0, y, 0), (.17, .14, .17), ('#e8452f', '#f4f4ee')[int(y / 1.6) % 2], (.3, 0, .15, 0), 10) for y in np.arange(4, 30, .30)]), move(x, 0, TOP - .1), 'rope')
    d.add(thing('bird_rubber_duck'), move(2.3, 19, TOP - .3) @ rot('z', 130) @ size(6.5), 'duck')
    light('AREA', (1, 12, TOP - .3), 900, '#7ff3e6', (1, 12, -5), size=14); x, y, z = LURE; light('POINT', (x, y + .5, z - 1.5), 900, '#ff7a3c', shadow_soft_size=.3); light('SPOT', (x, y + 1.5, z + .4), 3200, '#ff9a5c', (THING[0], THING[1], THING[2] - .3), spot_size=math.radians(85), spot_blend=.8, shadow_soft_size=.3)
    light('SPOT', (YOU[0] + .6, YOU[1] + .9, YOU[2] + .6), 2600, '#fff0cc', (3.0, 20, .2), spot_size=math.radians(30), spot_blend=.6, shadow_soft_size=.08); light('SPOT', (-5.5, -4, 3.5), 420, '#9ffbef', YOU, spot_size=math.radians(36), spot_blend=.9, shadow_soft_size=.4); light('SPOT', (RIVAL[0] - 1.5, RIVAL[1] - 6, RIVAL[2] + 3.5), 420, '#d8fff6', RIVAL, spot_size=math.radians(34), spot_blend=.9, shadow_soft_size=.4); light('POINT', (THING[0], THING[1] + 1, THING[2] - 1), 260, '#ff5a3c', shadow_soft_size=.5)
    water(.013, '#4fd0c8', (WL - .5, WR + .5, -14, 34, LOW, TOP - .05)); setup(k, n, 4); bpy.context.scene.cycles.volume_bounces = 0
    camera((-1.1, -6.6, .75), (.75, 14, .35), 63, -2); spots('deepend', d.spots); S.render('deepend', k, n)


# ------------------------------------------------------------------ the sea floor, for the two that are out at sea

def ground(x, y):
    """How high the bottom is: a gully between two banks."""
    p = np.stack([np.ravel(x), np.ravel(y), 0 * np.ravel(x)], 1); h = wob(p, .16, 21, 5).reshape(np.shape(x)); return -7.6 + 1.5 * h + 11 * np.clip((np.abs(x - .6 + 1.5 * np.sin(y * .13)) - 9.5) / 13, 0, 1) ** 1.5 * (1 + .55 * h) + .05 * np.maximum(y - 20, 0)

def seabed(d, c='#6f6a5c', step=.5, mat=None):
    xs, ys = np.arange(-46, 47, step), np.arange(-9, 78, step); X, Y = np.meshgrid(xs, ys); Z = ground(X, Y); V = np.stack([X, Y, Z], -1).reshape(-1, 3); w = len(xs); i = (np.arange(len(ys) - 1)[:, None] * w + np.arange(w - 1)).ravel(); F = np.concatenate([np.stack([i, i + 1, i + w + 1], 1), np.stack([i, i + w + 1, i + w], 1)]); d.add(Part(V, F, rgb(c), (.9, 0, 0, 0), True), None, 'bed'); r = random.Random(5)
    def stand(name, x, y, k, turn=0, sink=0., tip=0): d.add(thing(name), move(x, y, float(ground(np.array([x]), np.array([y]))[0]) - sink) @ rot('z', turn) @ rot('x', tip) @ size(k), name)
    for i in range(46):
        x, y = r.uniform(-15, 16), r.uniform(4, 40)
        if abs(x) < 3.5 and y > 17: continue
        p = ball((0, 0, 0), 1, c, (.9, 0, 0, 0), 22); p.v *= (1 + .22 * wob(p.v, 2.1, i, 4))[:, None] * np.array([r.uniform(.6, 1.7), r.uniform(.6, 1.5), r.uniform(.4, 1.1)]) * r.uniform(.5, 1.5); d.add(p, move(x, y, float(ground(np.array([x]), np.array([y]))[0])) @ rot('z', r.uniform(0, 360)), 'rock')
    stand('pirate_town_shipwreck', -12.6, 24, 2.1, 35, .8, 8); stand('pirate_anchor', 2.6, 6.2, 2.0, 30, .3, 24)
    for n, x, y, k in (('coral_branch', -4.9, 5.2, 2.6), ('coral_fan', 8.6, 8.4, 2.4), ('coral_tube', 5.0, 7.0, 2.2), ('coral_brain', -1.0, 9.0, 2.2), ('coral_fan', -7.4, 10.5, 2.6), ('coral_tube', -6.0, 15, 2.5), ('coral_branch', 9.6, 15.5, 3.0)): stand(n, x, y, k, r.uniform(0, 360), .05)
    for i in range(26): x, y = r.choice((-1, 1)) * r.uniform(5.5, 13) + .6, r.uniform(5, 26); stand('seaweed', x, y, r.uniform(2.2, 4.6), r.uniform(0, 360), .1)


# ------------------------------------------------------------------ 2. a steel engraving

def engraving(k, n):
    """Only what the engraver needs: light, colour, place, which way it faces, and what it is. press.py draws the lines."""
    new(); m = stuff(None, 0); d = Dive([m, glass('#ffffff')], None, dict(skin='#4b4b4b', belly='#8a8a8a', gum='#3a3a3a', tooth='#ffffff', eye='#ffffff')); seabed(d, '#9a9a9a', .6); sky('#ffffff', .30); [d.spots.pop(q, None) for q in ()]
    light('SUN', (0, 0, 20), 3.4, '#ffffff', None, angle=math.radians(6)).rotation_euler = (math.radians(52), math.radians(-30), 0); x, y, z = LURE; light('POINT', (x, y - .3, z - 1.9), 1500, '#ffffff', shadow_soft_size=.3); light('SPOT', (YOU[0] + .6, YOU[1] + .9, YOU[2] + .6), 5000, '#ffffff', (1.5, 24, -2), spot_size=math.radians(44), spot_blend=.5, shadow_soft_size=.1)
    s = setup(k, n, 2); s.view_layers[0].use_pass_position = True; camera((-1.1, -6.6, .75), (.75, 14, .1), 63, 0); spots('engraving', d.spots); names = S.passes('engraving', k, n); json.dump(names, open(os.path.join(OUT, 'engraving_names.json'), 'w'))


# ------------------------------------------------------------------ 4. nothing but what came back

def soundings(k, n):
    """No picture at all: lines are sent out from your submarine and from the camera, and where they stop is kept."""
    from mathutils.bvhtree import BVHTree; from mathutils import Vector
    new(); d = Dive([stuff()], None, dict(fine=.07), lit=0); seabed(d, '#808080', .4); bpy.context.view_layer.update(); V, F, C, W = [], [], [], []; o = 0; kinds = {'you': 1, 'rival': 2, 'lure': 3, 'flesh': 4, 'body': 5, 'teeth': 6, 'eyes': 7, 'fins': 5}
    for ob in bpy.context.scene.objects:
        if ob.type != 'MESH': continue
        me = ob.data; me.calc_loop_triangles(); v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); M = np.array(ob.matrix_world); v = v.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]; f = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('vertices', f); f = f.reshape(-1, 3); c = np.empty(len(me.loops) * 4, np.float32); me.color_attributes['Col'].data.foreach_get('color', c); V.append(v); F.append(f + o); o += len(v); C.append(c.reshape(-1, 4)[::3, :3]); W.append(np.full(len(f), kinds.get(ob.name.split('.')[0], 0)))
    V, F, C, W = [np.concatenate(q) for q in (V, F, C, W)]; b = BVHTree.FromPolygons(V.tolist(), F.tolist()); print('cast', len(F), flush=True); rs = np.random.RandomState(1); cam = camera((-1.1, -6.6, .75), (.75, 14, .1), 63, 0); spots('soundings', d.spots); R = np.array(cam.matrix_world.to_3x3()); eye = np.array(cam.location); hits = []
    def cast(at, D, src):
        at = Vector([float(q) for q in at])
        for i, q in enumerate(D):
            h = b.ray_cast(at, Vector(q), 95)
            if h[0] is not None: hits.append((*h[0], *h[1], h[2], h[3], src))
    ping = np.array([YOU[0], YOU[1] + 1.8, YOU[2] + .3]); q = k * 2  # rings of rays, as a sounder turns
    el = np.radians(np.arange(-62, 48, .17 / q)); az = np.radians(np.arange(-84, 84, .17 / q)); E, A_ = np.meshgrid(el, az, indexing='ij'); A_ = A_ + rs.normal(size=A_.shape) * .0002; cast(ping, np.stack([np.sin(A_) * np.cos(E), np.cos(A_) * np.cos(E), np.sin(E)], -1).reshape(-1, 3), 0)
    # the thing and the submarines a second time, finer
    for c_, rad, cnt in ((np.array(THING) + np.array([0, -4, 0]), 9.5, 260000), (np.array(LURE), 2.2, 42000), (np.array(RIVAL), 2.2, 42000)):
        t = c_ + rs.normal(size=(int(cnt * k), 3)) * rad * .55; q_ = t - ping; cast(ping, q_ / np.linalg.norm(q_, axis=1, keepdims=True), 0)
    t = np.array(YOU) + rs.normal(size=(int(150000 * k), 3)) * .8; q_ = t - eye; cast(eye, q_ / np.linalg.norm(q_, axis=1, keepdims=True), 1)
    H = np.array(hits); i = H[:, 6].astype(int); P = H[:, :3]; see = np.ones(len(P), bool); print(len(P), 'echoes', flush=True)
    for j, p in enumerate(P): v = p - eye; l = np.linalg.norm(v); h = b.ray_cast(Vector(eye), Vector(v / l), l - .06); see[j] = h[0] is None
    np.savez_compressed(os.path.join(OUT, 'soundings.npz'), p=P, n=H[:, 3:6], far=np.linalg.norm(P - ping, axis=1), c=C[i], w=W[i], src=H[:, 8], see=see, R=R, eye=eye, ping=ping); print('soundings done', flush=True)


# ------------------------------------------------------------------ 3. from the driver's seat

def dial(name, title, lo, hi, step, at, red=None, unit='', side=512):
    """The face of a gauge, drawn."""
    from PIL import Image, ImageDraw, ImageFont
    k = 2; z = side * k; im = Image.new('RGB', (z, z), '#efe6cc'); d = ImageDraw.Draw(im); c = z / 2; f = lambda q: ImageFont.truetype(os.path.join(HERE, 'fonts/Overpass-Black.ttf'), int(q * k)); ang = lambda v: math.radians(225 - 270 * (v - lo) / (hi - lo)); p = lambda v, r: (c + math.cos(ang(v)) * r * c, c - math.sin(ang(v)) * r * c)
    if red: d.arc([c * .12, c * .12, c * 1.88, c * 1.88], -math.degrees(ang(red[0])), -math.degrees(ang(red[1])), '#c62a22', int(26 * k))
    n = int(round((hi - lo) / step))
    for i in range(n * 5 + 1): v = lo + i * step / 5; big = i % 5 == 0; d.line([p(v, .88), p(v, .74 if big else .81)], '#1b1a18', int((6 if big else 2.5) * k))
    for i in range(n + 1): v = lo + i * step; d.text(p(v, .58), f'{v:g}', '#1b1a18', f(38), anchor='mm')
    d.text((c, c * 1.36), title, '#1b1a18', f(40), anchor='mm'); d.text((c, c * 1.55), unit, '#7a705c', f(26), anchor='mm'); a = ang(at); q = lambda r, da: (c + math.cos(a + da) * r * c, c - math.sin(a + da) * r * c); d.polygon([q(.80, 0), q(.10, 1.5), q(.16, math.pi), q(.10, -1.5)], '#b3201a'); d.ellipse([c - 22 * k, c - 22 * k, c + 22 * k, c + 22 * k], '#2a2622'); o = os.path.join(OUT, name + '.png'); im.resize((side, side), Image.LANCZOS).save(o); return o

def scope(side=900):
    """The sounder: two submarines the same, and one of them has something behind it."""
    from PIL import Image, ImageDraw, ImageFont, ImageFilter
    im = Image.new('L', (side, side)); d = ImageDraw.Draw(im); c = side / 2; cy = side * .80
    for i in range(1, 5): r = i * side * .18; d.ellipse([c - r, cy - r, c + r, cy + r], outline=70, width=3)
    for a in range(0, 181, 30): d.line([(c, cy), (c + math.cos(math.radians(a)) * side, cy - math.sin(math.radians(a)) * side)], fill=46, width=2)
    r_ = random.Random(3); beast = Image.new('L', (side, side)); b = ImageDraw.Draw(beast)
    for i in range(900): a = math.radians(r_.gauss(100, 15)); r = side * (.565 + .00006 * (math.degrees(a) - 100) ** 2 + abs(r_.gauss(0, .035))); x, y = c + math.cos(a) * r, cy - math.sin(a) * r; s_ = r_.uniform(2, 7); b.ellipse([x - s_, y - s_ * .6, x + s_, y + s_ * .6], fill=r_.randint(60, 190))
    im = Image.fromarray(np.maximum(np.asarray(im), np.asarray(beast.filter(ImageFilter.GaussianBlur(3))))); d = ImageDraw.Draw(im); f = ImageFont.truetype(os.path.join(HERE, 'fonts/ShareTechMono-Regular.ttf'), 46)
    for a, r, t in ((96, .47, 'SUB'), (47, .50, 'SUB')): x, y = c + math.cos(math.radians(a)) * r * side, cy - math.sin(math.radians(a)) * r * side; d.ellipse([x - 17, y - 11, x + 17, y + 11], fill=255); d.text((x + 30, y - 24), t, 235, f)
    d.polygon([(c, cy - 20), (c - 15, cy + 16), (c + 15, cy + 16)], fill=255); d.text((c, side * .90), 'RANGE 30 m', 150, f, anchor='mm')
    yy, xx = np.mgrid[0:side, 0:side]; a = np.degrees(np.arctan2(cy - yy, xx - c)); sweep = np.clip(1 - np.abs(a - 38) / 30, 0, 1) * (a > 38) * 48; v = np.asarray(im, float); g = np.asarray(im.filter(ImageFilter.GaussianBlur(9)), float); v = np.clip(v + g * .8 + sweep + 12, 0, 255) * (.82 + .18 * (yy % 6 > 2)); v *= np.clip((side * .497 - np.hypot(xx - c, yy - c)) / 6, 0, 1); o = os.path.join(OUT, 'scope.png'); Image.fromarray((v[..., None] / 255 * np.array([.55, 1., .62]) * 255 * .95).astype(np.uint8)).save(o); return o

def note(name, text, size_, bg='#f6e27a', fg='#22305a', wh=(420, 420), font='PermanentMarker-Regular.ttf', pad=0):
    from PIL import Image, ImageDraw, ImageFont
    im = Image.new('RGB', wh, bg); d = ImageDraw.Draw(im); d.multiline_text((wh[0] / 2, wh[1] / 2 + pad), text, fg, ImageFont.truetype(os.path.join(HERE, 'fonts', font), size_), anchor='mm', align='center', spacing=6); o = os.path.join(OUT, name + '.png'); im.save(o); return o

def porthole(k, n):
    """Everything there is to know is on the dashboard."""
    new(); m = stuff(None, 2.0, .15); fl = stuff(None, 1.2, .6, 'flesh'); gl = glass(); sky('#000000', 0); mats = [m, gl]; add = lambda p, t=None, name='o', q=None: put(mesh(p, q or mats, name), t, name); br, en, dk = (.25, .95, 0, 0), (.34, 0, 0, 0), (.55, .2, 0, 0); WALL, DARK = '#56766a', '#2b3a38'
    # outside
    global LURE, RIVAL, THING, BIG
    body, teeth, eyes, fins, st = leviathan('#26333a', '#6b5650', '#efe4c2', '#7c1f26', '#eef0c0'); at = np.array(move(.35, 14.2, -.75)) @ size(.80); [add(p, at, nm, [fl, gl]) for p, nm in ((body, 'body'), (teeth, 'teeth'), (eyes, 'eyes'), (fins, 'fins'))]; LURE = (.46, 5.9, .46); a, b = lure(LURE, (at @ np.array([*st, 1]))[:3], '#26333a', turn=42, big=.70); add(a, None, 'lure'); add(b, None, 'flesh', [fl, gl])
    x, y, z = LURE; light('POINT', (x - .1, y + .5, z - 1.2), 520, '#ff7a3c', shadow_soft_size=.15); light('SPOT', (x, y + .8, z + .2), 3200, '#ff9050', (.35, 13.5, -.9), spot_size=math.radians(100), spot_blend=.8, shadow_soft_size=.2); light('SPOT', (-.9, 1.5, -.5), 1500, '#bfeee6', (.5, 10, .1), spot_size=math.radians(50), spot_blend=.7, shadow_soft_size=.05); light('SPOT', (1.0, 1.5, -.5), 620, '#bfeee6', LURE, spot_size=math.radians(36), spot_blend=.8, shadow_soft_size=.05); light('AREA', (0, 9, 9), 2600, '#3fb0c0', (0, 11, 0), size=6); light('SPOT', (-3.2, 5, 4), 2600, '#8fd8e0', (.2, 13, 1.0), spot_size=math.radians(70), spot_blend=.8, shadow_soft_size=.3)
    water(.026, '#3f9fae', (-12, 12, 1.35, 30, -12, 12)); r = random.Random(9); add(join([ball((r.uniform(-2.4, 2.4), r.uniform(2, 7), r.uniform(-1.6, 2.2)), r.uniform(.003, .011), '#d8fff8', (.5, 0, .25, 0), 5) for _ in range(150)]), None, 'specks')
    # the wall with the window in it
    CZ, R, WY = .135, .385, 1.10; A = np.linspace(0, 2 * np.pi, 97)[:-1]; V, F = [], []
    for a in A: V += [(math.cos(a) * R, WY, CZ + math.sin(a) * R), (math.cos(a) * 1.9, WY, CZ + math.sin(a) * 1.9), (math.cos(a) * R, WY + .2, CZ + math.sin(a) * R)]
    for i in range(96): j = (i + 1) % 96; F += [(i * 3, j * 3, j * 3 + 1), (i * 3, j * 3 + 1, i * 3 + 1), (i * 3, j * 3 + 2, j * 3), (i * 3, i * 3 + 2, j * 3 + 2)]
    add(Part(V, F, rgb(WALL), en), None, 'wall'); add(lathe(round_([(-.0, R + .085), (-.045, R + .085), (-.07, R + .05), (-.07, R + .01), (-.03, R - .018), (.10, R - .018)], 5), '#b98a3c', 96, br), move(0, WY, CZ), 'ring'); add(join([lathe([(-.095, 0), (-.095, .014), (-.06, .016)], '#d9ae5c', 6, br, False).at(move(math.cos(a) * (R + .045), 0, math.sin(a) * (R + .045))) for a in np.arange(20) / 20 * 2 * np.pi + .1]), move(0, WY, CZ), 'bolts'); add(lathe([(0, 0), (.001, R)], '#ffffff', 64, (.02, 0, 0, 1)), move(0, WY + .06, CZ), 'pane')
    for x in (-.66, .66): add(join([B(x - .004, x + .004, WY - .012, WY, -1, 1.2, DARK, en)] + [ball((x + s_ * .03, WY - .002, z), (.008, .006, .008), '#7d9a8d', en, 7) for s_ in (-1, 1) for z in np.arange(-.6, .8, .075)]), None, 'seam')
    for s_ in (-1, 1): add(Part([(s_ * 1.06, -1, -1), (s_ * 1.06, 1.2, -1), (s_ * 1.06, 1.2, 1), (s_ * 1.06, -1, 1)], [(0, 1, 2), (0, 2, 3)], rgb('#3e574f'), en), None, 'side')
    def decal(img, w, h, t, glow_=0., name='decal', round_=False):
        q = Nodes(name); i = q.N.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(img, check_existing=True); q.L.new(i.outputs[0], q.p.inputs['Base Color']); q.L.new(i.outputs[0], q.p.inputs['Emission Color']); q.p.inputs['Emission Strength'].default_value = glow_; q.p.inputs['Roughness'].default_value = .6; me = bpy.data.meshes.new(name)
        if round_: t_ = np.arange(48) / 48 * 2 * np.pi; vs = [(math.cos(a) * w / 2, 0, math.sin(a) * h / 2) for a in t_]; me.from_pydata(vs, [], [tuple(range(48))])
        else: vs = [(-w / 2, 0, -h / 2), (w / 2, 0, -h / 2), (w / 2, 0, h / 2), (-w / 2, 0, h / 2)]; me.from_pydata(vs, [], [(0, 1, 2, 3)])
        uv = me.uv_layers.new(); [setattr(uv.data[l], 'uv', (vs[me.loops[l].vertex_index][0] / w + .5, vs[me.loops[l].vertex_index][2] / h + .5)) for l in range(len(me.loops))]; me.materials.append(q.m); return put(me, t, name)
    def gauge(img, r_, x, z, y=WY, g=.10): add(lathe(round_([(-.0, r_ * 1.16), (-.05, r_ * 1.16), (-.062, r_ * 1.08), (-.055, r_), (-.025, r_)], 4), '#b98a3c', 56, br), move(x, y, z), 'rim'); decal(img, r_ * 2, r_ * 2, move(x, y - .026, z), g, 'face', True); add(lathe([(-.048, 0), (-.046, r_)], '#ffffff', 40, (.02, 0, 0, 1)), move(x, y, z), 'pane')
    # the sounder, big, to the left
    T = np.array(move(-.655, .95, .085)) @ rot('z', 20) @ rot('x', -6); add(join([lathe(round_([(.16, .18), (.02, .215), (-.02, .215), (-.045, .20), (-.035, .172), (.0, .168)], 5), '#23282a', 64, (.45, .3, 0, 0))] + [B(-.235, .235, .0, .2, -.24, .24, '#31423f', en)] + [lathe([(-.03, 0), (-.03, .011), (.0, .013)], '#b98a3c', 10, br).at(move(a * .205, 0, b_ * .21)) for a in (-1, 1) for b_ in (-1, 1)]), T, 'set'); decal(scope(), .345, .345, T @ move(0, -.006, 0), 1.25, 'scope', True); dm = [(-.034 * math.cos(a) + .006, .171 * math.sin(a)) for a in np.linspace(0, math.pi / 2, 9)]; add(lathe(dm, '#ffffff', 48, (.02, 0, 0, 1)), T, 'bulge'); q = (T @ np.array([0, -.12, 0, 1]))[:3]; light('POINT', tuple(q), 1.3, '#6dff8c', shadow_soft_size=.12)
    gauge(dial('depth', 'DEPTH', 0, 250, 50, 212, (200, 250), 'metres'), .112, .635, .285, .98); gauge(dial('air', 'AIR', 0, 5, 1, 1.7, (0, 1), 'minutes'), .088, .665, .025, .96)
    # the dashboard
    D = np.array(move(0, .925, -.345)) @ rot('x', -42); add(join([B(-1.05, 1.05, 0, .04, -.17, .105, '#3a504a', en), tube([(-1.05, .0, .11), (1.05, .0, .11)], [.014, .014], '#b98a3c', 10, 2, br)]), D, 'dash')
    add(join([lathe(round_([(.0, .092), (-.018, .092), (-.03, .08), (-.022, .066), (.0, .066)], 4), '#b98a3c', 48, br), lathe(round_([(.0, .060), (-.045, .060), (-.060, .048), (-.064, 0)], 5), '#e0261c', 48, (.22, 0, .35, 0))]), D @ move(0, 0, -.018), 'ping'); decal(note('p_ping', 'PING', 120, '#3a504a', '#efe6cc', (400, 130), 'Overpass-Black.ttf', 8), .11, .036, D @ move(-.185, -.002, .035), .12)
    for i in range(3):  # three torpedoes, one of them gone
        x = .215 + i * .088; on = i < 2; add(join([lathe([(0, .03), (-.012, .028), (-.012, 0)], '#b98a3c', 20, br), tube([(0, -.01, 0), (0, -.05, .022 if on else -.022)], [.008, .011], '#d9dfe0', 10, 3, (.2, .95, 0, 0)), lathe(round_([(0, .016), (-.012, .016), (-.022, 0)], 4), '#ffb43a' if on else '#3a2a1c', 16, (.3, 0, 1.6 if on else 0, 0)).at(move(0, 0, .062))]), D @ move(x, 0, -.03), 'switch')
    decal(note('p_torp', 'TORPEDOES', 104, '#3a504a', '#efe6cc', (720, 130), 'Overpass-Black.ttf', 8), .165, .030, D @ move(.303, -.002, -.088), .12)
    decal(note('p_hull', 'HULL', 120, '#3a504a', '#efe6cc', (400, 130), 'Overpass-Black.ttf', 8), .095, .031, D @ move(-.335, -.002, -.088), .12)
    for i in range(3): on = i < 2; add(lathe(round_([(0, .022), (-.014, .022), (-.026, 0)], 4), '#6dff8c' if on else '#ff3a2a', 20, (.3, 0, 1.3 if on else 2.4, 0)), D @ move(-.385 + i * .052, 0, -.035), 'lamp')
    add(join([B(-.03, .03, -.012, 0, -.075, .075, '#1c2222', en), tube([(0, -.01, .01), (0, -.10, .045)], [.010, .010], '#d9dfe0', 10, 2, (.2, .95, 0, 0)), ball((0, -.115, .052), .027, '#22262a', (.3, 0, 0, 0), 14)]), D @ move(.56, 0, -.02), 'lever')
    decal(note('sticky', 'do NOT\npress\nthis', 108), .088, .088, D @ move(-.158, -.005, -.050) @ rot('y', -7) @ rot('x', 6), .05, 'sticky'); decal(note('two', 'i only saw\nONE sub\nleave port', 74, '#f2f0e6', '#a8201a', (460, 400)), .115, .10, move(.545, WY - .012, .50) @ rot('y', 8), .05, 'note2')
    add(thing('bird_rubber_duck'), move(.445, .86, -.262) @ rot('z', -28) @ size(.26), 'duck')
    st = (.3, .8, 0, 0); add(join([tube([(-1.0, 1.04, .46), (-.56, 1.04, .46), (-.50, 1.04, .50), (-.50, 1.04, .9)], [.022] * 4, '#8f6a3a', 12, 6, st), tube([(-1.0, 1.05, .39), (-.63, 1.05, .39), (-.58, 1.05, .44), (-.58, 1.05, .9)], [.014] * 4, '#9aa5a5', 10, 6, st), tube([(.82, 1.04, -.4), (.82, 1.04, .9)], [.024, .024], '#8f6a3a', 12, 2, st), tube([(.885, 1.05, -.4), (.885, 1.05, .9)], [.013, .013], '#b8352c', 10, 2, en)] + [lathe([(-.02, .033), (.02, .033)], '#b98a3c', 8, br, False).at(move(.82, 1.04, z) @ rot('x', 90)) for z in (-.1, .2, .42)]), None, 'pipes')
    t_ = np.linspace(0, 2 * np.pi, 25); add(join([tube([(.05 * math.cos(a), 0, .05 * math.sin(a)) for a in t_], [.008] * 25, '#c62a22', 8, 2, en)] + [tube([(0, 0, 0), (.05 * math.cos(a), 0, .05 * math.sin(a))], [.005, .005], '#c62a22', 6, 2, en) for a in np.arange(4) * 1.57] + [tube([(0, 0, 0), (0, .06, 0)], [.008, .008], '#b98a3c', 8, 2, br)]), move(.82, .965, .33) @ rot('z', -12), 'valve')
    light('POINT', (.1, .25, .62), 6.5, '#ffd2a0', shadow_soft_size=.12); light('POINT', (.48, .70, .14), 1.5, '#ffcf94', shadow_soft_size=.05); light('SPOT', (0, .5, .5), 1.6, '#ffe0b8', (0, .93, -.36), spot_size=math.radians(60), spot_blend=.9, shadow_soft_size=.05); light('AREA', (.12, 1.20, .22), 1.6, '#ff7a45', (0, -.2, -.35), size=.6); light('POINT', (-.28, .80, .50), 1.5, '#ffc890', shadow_soft_size=.04); light('POINT', (.10, .72, -.20), .8, '#ff9060', shadow_soft_size=.05)
    for ob in bpy.context.scene.objects: ob.visible_glossy = ob.visible_glossy and ob.type != 'LIGHT'
    setup(k, n, 4); bpy.context.scene.cycles.volume_bounces = 0; camera((0, -.04, .0), (0, 1, -.022), 84, 1.2); S.render('porthole', k, n)


if __name__ == '__main__': globals()[sys.argv[1]](float(sys.argv[2]) if len(sys.argv) > 2 else .5, int(sys.argv[3]) if len(sys.argv) > 3 else 24)
