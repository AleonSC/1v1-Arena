"""python looks.py doomtown|tailor|ink|mall [size .5] [samples 12]: renders into $WATCH_WORK, and where things are on the screen into <look>.json"""
import importlib.util, json, pickle, hashlib
from figure import *
_s = importlib.util.spec_from_file_location('shotgun_looks', os.path.join(ART, 'Shotgun/source/looks.py')); S = importlib.util.module_from_spec(_s); _s.loader.exec_module(S)
camera, setup = S.camera, S.setup
def light(kind, *a, **k): o = S.light(kind, *a, **k); o.visible_glossy = kind == 'AREA'; return o
def sky(c, k): b = bpy.context.scene.world.node_tree.nodes['Background']; b.inputs[0].default_value = (*lin(rgb(c)), 1); b.inputs[1].default_value = k
EYE, IT, RIVAL = (0, 0, 1.56), (.37, 1.95, 0), (-1.72, 5.5, 0)


def kept(f, *a, **k):
    """Figures take seconds to make, so they're only made once."""
    n = os.path.join(OUT, f.__name__ + hashlib.md5((open(os.path.join(HERE, 'figure.py')).read() + repr((a, sorted(k.items())))).encode()).hexdigest()[:10] + '.pkl')
    if not os.path.exists(n): p = f(*a, **k); pickle.dump((p.v, p.f, p.c, p.m, p.s), open(n, 'wb'))
    return Part(*pickle.load(open(n, 'rb')))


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
C = lambda h: tuple(lin(rgb(h)))


def surface(name, paint, rough=.5, bump=None):
    """paint(n, x, y, z) gives a colour, rough may be one of those too."""
    n = Nodes(name); q = n('SeparateXYZ', n('NewGeometry').outputs['Position']); x, y, z = q.outputs; n.put(n.p.inputs['Base Color'], paint(n, x, y, z)); n.put(n.p.inputs['Roughness'], rough(n, x, y, z) if callable(rough) else rough)
    if bump: b = n('Bump'); b.inputs['Strength'].default_value = .5; b.inputs['Distance'].default_value = .004; n.put(b.inputs['Height'], bump(n, x, y, z)); n.L.new(b.outputs[0], n.p.inputs['Normal'])
    return n.m


def checks(a, b, s, ox=0., dirt=.0):
    def f(n, x, y, z):
        c = n('TexChecker', n('CombineXYZ', n.math('ADD', x, ox), y, .01).outputs[0], C(a), C(b), 1 / s).outputs[0]
        if dirt: d = n.ramp(n('TexNoise', n('NewGeometry').outputs['Position'], None, 1.3, 6.).outputs[0], .35, .65, 1 - dirt, 1.); c = n.mix(1., c, n('CombineColor', d, d, d).outputs[0], 'MULTIPLY')
        return c
    return f


def planks(a, b, w=.16, along='y'):
    def f(n, x, y, z):
        u, v = (x, y) if along == 'y' else (y, x); k = n.math('FLOOR', n.math('DIVIDE', u, w)); r = n('TexWhiteNoise', None, k, noise_dimensions='1D').outputs[0]; g = n('TexNoise', n('CombineXYZ', n.math('MULTIPLY', u, 16.), n.math('ADD', n.math('MULTIPLY', v, 1.1), n.math('MULTIPLY', r, 30.)), 0.).outputs[0], None, 1.6, 6.).outputs[0]
        c = n.mix(n.math('ADD', n.math('MULTIPLY', r, .5), n.math('MULTIPLY', g, .5)), C(a), C(b)); e = n.math('ABSOLUTE', n.math('SUBTRACT', n.math('FRACT', n.math('DIVIDE', u, w)), .5)); return n.mix(n.ramp(e, .475, .49), c, (.004, .003, .002))
    return f


class Room:
    """Everybody in their places: you've just looked up, your rival hasn't."""
    def __init__(s, it, you, rival=RIVAL_, turn=-8, at=IT, them=RIVAL, mats=None, face=16, **k):
        s.mats = mats or [material('all', **k), material('glass')]; s.it, s.them = at, them
        if it is not None: s.add(it, move(*at) @ rot('z', turn), 'it')
        if you is not None: s.add(you, None, 'you')
        if rival: s.add(human(rival, 'pick'), move(*them) @ rot('z', face) @ size(1.03), 'rival')
    def add(s, p, m=None, name='o', mats=None): return put(mesh(p, mats or s.mats, name), m, name)
    def plane(s, a, b, c, d, mat, name='wall'): return put(mesh(Part([a, b, c, d], [(0, 1, 2), (0, 2, 3)], rgb('#ffffff')), [mat], name), None, name)
    def get(s, name, x, y, z=0, turn=0, k=1, n=None, paint=None):
        p = thing(name)
        if paint: p = Part(p.v, p.f, paint(p.c), p.m, p.s)
        return s.add(p, np.array(move(x, y, z)) @ rot('z', turn) @ size(k), n or name)
    def word(s, t, at, size_, font, c, glow=0, turn=(90, 0, 0), deep=.002, tube_=None, name='word'):
        cu = bpy.data.curves.new('w', 'FONT'); cu.body = t; cu.font = bpy.data.fonts.load(os.path.join(HERE, 'fonts', font), check_existing=True); cu.size = size_; cu.align_x = cu.align_y = 'CENTER'; cu.extrude = deep
        if tube_: cu.bevel_depth = tube_; cu.fill_mode = 'NONE' if False else 'BOTH'
        m = Nodes('ink'); m.p.inputs['Base Color'].default_value = (*C(c), 1); m.p.inputs['Roughness'].default_value = .5; m.p.inputs['Emission Color'].default_value = (*C(c), 1); m.p.inputs['Emission Strength'].default_value = glow; cu.materials.append(m.m); return put(cu, move(*at) @ rot('z', turn[2]) @ rot('x', turn[0]), name)
    def spots(s, name, **k):
        from bpy_extras.object_utils import world_to_camera_view as wc; from mathutils import Vector; sc = bpy.context.scene; bpy.context.view_layer.update(); o = {}
        for n, p in {'it': (s.it[0], s.it[1], 1.95), 'rival': (s.them[0], s.them[1], 1.95), 'lock': (0, .5, 1.35), **k}.items(): q = wc(sc, sc.camera, Vector([float(x) for x in p])); o[n] = [round(q.x * 1920), round((1 - q.y) * 1080)]
        json.dump(o, open(os.path.join(OUT, name + '.json'), 'w')); print(name, o, flush=True)


def chest(c, edge, top=1.235, x=0, y=.63, w=.62, d=.40, h=.34, m=(.4, 0, 0, 0), em=(.28, .9, 0, 0)):
    """What the padlock is on: a box with a lid. y: its front."""
    o = [B(x - w / 2, x + w / 2, y, y + d, top - h, top - .085, c, m), B(x - w / 2 - .008, x + w / 2 + .008, y - .008, y + d + .008, top - .080, top, c, m)]
    for k in (-1, 1):
        o += [B(x + k * (w / 2 - .035) - .030, x + k * (w / 2 - .035) + .030, y - .012, y + d + .012, top - .084, top + .004, edge, em), B(x + k * (w / 2 - .035) - .030, x + k * (w / 2 - .035) + .030, y - .005, y + d, top - h, top - .09, edge, em)]
        for q in (.02, d - .02): o.append(ball((x + k * (w / 2 - .035), y + q, top + .005), .009, edge, em, 10))
    return join(o)


# ------------------------------------------------------------------ 1. a test house in the desert, a minute and a half before the bomb

def doomtown(k, n):
    new(); shine = dict(rough=.22); R = Room(kept(mom), kept(yours), turn=-6, them=(-1.62, 5.15, 0)); sky('#8fc4e8', 1.1); BACK, L, W = 7.0, -3.3, 3.3
    fl = surface('lino', checks('#f4efe2', '#e2574c', .42, .07, .10), .16); R.plane((-6, -2, 0), (6, -2, 0), (6, BACK, 0), (-6, BACK, 0), fl, 'floor'); cream, mint = '#f7efd8', '#8fd3c0'; flat = (.55, 0, 0, 0)
    x0, x1, z0, z1 = -1.02, 2.35, 1.02, 2.44  # the picture window
    R.add(join([B(-4, x0, BACK, BACK + .15, 1.0, 2.9, mint, flat), B(x1, 4, BACK, BACK + .15, 1.0, 2.9, mint, flat), B(x0, x1, BACK, BACK + .15, z1, 2.9, mint, flat), B(-4, 4, BACK, BACK + .15, 0, z0, cream, flat), B(-4, x0, BACK - .03, BACK, .98, 1.05, '#ffffff', flat), B(x1, 4, BACK - .03, BACK, .98, 1.05, '#ffffff', flat), B(-3.45, L, -2, BACK, 1.0, 2.9, mint, flat), B(-3.45, L, -2, BACK, 0, 1.0, cream, flat), B(W, W + .15, -2, BACK, 1.0, 2.9, mint, flat), B(W, W + .15, -2, BACK, 0, 1.0, cream, flat), B(-4, 4, -2, BACK + .2, 2.72, 2.85, '#fbf8ee', flat)]), None, 'wall')
    R.add(join([B(x0 - .07, x1 + .07, BACK - .09, BACK + .04, z0 - .07, z0, '#ffffff', flat), B(x0 - .07, x1 + .07, BACK - .05, BACK + .04, z1, z1 + .08, '#ffffff', flat)] + [B(x - .035, x + .035, BACK - .05, BACK + .04, z0, z1, '#ffffff', flat) for x in (x0 - .035, x0 + 1.12, x1 - .72, x1 + .035)]), None, 'frame')
    def drape(a, b, c):  # gingham curtains
        xs = np.linspace(a, b, 120); V = np.array([(x, BACK - .11 + .030 * math.sin(i * .55), z) for z in np.linspace(1.0, 2.56, 40) for i, x in enumerate(xs)]); F = [t for j in range(39) for i in range(119) for t in ((j * 120 + i, j * 120 + i + 1, j * 120 + i + 121), (j * 120 + i, j * 120 + i + 121, j * 120 + i + 120))]; p = Part(V, F, rgb(c), (.85, 0, 0, 0), True); m_ = V[p.f].mean(1); u = ((np.mod(m_[:, 0] * 11, 1) < .5) * 1 + (np.mod(m_[:, 2] * 11, 1) < .5)); p.c = rgb('#ffffff') * (1 - u[:, None] / 2) + rgb(c) * u[:, None] / 2; return p
    R.add(join([drape(x0 - .34, x0 + .06, '#e2483e'), drape(x1 - .16, x1 + .28, '#e2483e')]), None, 'drape')
    # outside: sand, hills, and a tower
    sand = surface('sand', lambda n, x, y, z: n.mix(n.ramp(n('TexNoise', n('NewGeometry').outputs['Position'], None, .25, 8.).outputs[0], .3, .7), C('#d8b27a'), C('#efd3a0')), .95); R.plane((-900, BACK + .3, -.3), (900, BACK + .3, -.3), (900, 900, -.3), (-900, 900, -.3), sand, 'sand')
    r = random.Random(2)
    for d, h, c in ((620, 46, '#9a8fb0'), (460, 27, '#b58f8a')): xs = np.linspace(-500, 700, 90); z = [h * (.45 + .3 * math.sin(x * .011 + d) + .2 * math.sin(x * .031 + 2) + .09 * math.sin(x * .11)) for x in xs]; V = [(x, d, -1) for x in xs] + [(x, d, q) for x, q in zip(xs, z)]; R.add(Part(V, [t for i in range(89) for t in ((i, i + 1, i + 91), (i, i + 91, i + 90))], rgb(c), (1, 0, .0, 0)), None, 'hills')
    tx, ty, th, st = -4.6, 92, 7.6, (.5, .3, 0, 0); leg = lambda q, t: (tx + q[0] * (1.9 - .8 * t), ty + q[1] * (1.9 - .8 * t), th * t); tw = []
    for i, q in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
        p = ((-1, -1), (1, -1), (1, 1), (-1, 1))[(i + 1) % 4]; tw.append(tube([leg(q, 0), leg(q, 1)], [.16, .16], '#5b5f66', 6, 2, st))
        for j in range(8): a, b = j / 8, (j + 1) / 8; tw += [tube([leg(q, a), leg(p, b)], [.07, .07], '#6b7078', 5, 2, st), tube([leg(p, a), leg(q, b)], [.07, .07], '#6b7078', 5, 2, st), tube([leg(q, b), leg(p, b)], [.07, .07], '#6b7078', 5, 2, st)]
    tw += [B(tx - 2, tx + 2, ty - 2, ty + 2, th, th + .3, '#5b5f66', st), B(tx - 1.5, tx + 1.5, ty - 1.5, ty + 1.5, th + .3, th + 3.1, '#c9ccc8', (.6, 0, 0, 0)), B(tx - 1.8, tx + 1.8, ty - 1.8, ty + 1.8, th + 3.1, th + 3.4, '#d8352c', (.6, 0, 0, 0)), ball((tx, ty - 1.6, th + 1.7), (1.02, .9, 1.02), '#2f3338', (.35, .5, 0, 0), 24)]; R.add(join(tw), np.array(move(tx, ty, 0)) @ size(1, 1, .92) @ move(-tx, -ty, 0), 'tower')
    for x, y, q in ((-5.2, 26, 'cactus_tall'), (9.6, 40, 'cactus_tall'), (4.0, 19, 'cactus_prickly'), (13, 60, 'cactus_tall')): R.get(q, x, y, -.3, r.uniform(0, 90))
    for i in range(9): x = 2.5 + i * 2.0; R.add(join([B(x - .05, x + .05, 30, 30.1, -.3, .8, '#7a5a3c'), B(x, x + 2, 30.03, 30.06, .2, .3, '#8a6a48'), B(x, x + 2, 30.03, 30.06, .6, .7, '#8a6a48')]), None, 'fence')
    # the kitchen along the left, and the family at dinner on the right
    R.get('kitchen_fridge_retro', -2.86, 5.62, 0, 70, 1.05); R.get('kitchen_stove', -2.9, 4.4, 0, 90, 1); R.add(join([B(-2.55, -.75, 4.45, 4.95, 0, .94, '#f0e3c0', (.3, 0, 0, 0)), B(-2.60, -.70, 4.40, 5.00, .94, .985, '#e2483e', (.15, 0, 0, 0)), B(-2.61, -.69, 4.392, 4.40, .945, .98, '#dfe6e8', (.15, 1, 0, 0))] + [B(-2.48 + i * .58, -1.96 + i * .58, 4.435, 4.45, .10, .86, '#8fd3c0', (.3, 0, 0, 0)) for i in range(3)] + [B(-2.05 + i * .58, -2.02 + i * .58, 4.41, 4.435, .5, .66, '#dfe6e8', (.15, 1, 0, 0)) for i in range(3)]), None, 'island'); R.add(chest('#d8352c', '#dfe6e8', 1.20, -1.62, 4.52, .42, .28, .22), None, 'box2')
    table = (2.05, 5.35); R.add(join([lathe([(.70, .0), (.70, .68), (.745, .69), (.745, 0)], '#f5e28a', 64, (.15, 0, 0, 0)), lathe([(.705, .69), (.74, .695)], '#dfe6e8', 64, (.12, 1, 0, 0)), lathe([(0, .30), (.03, .28), (.05, .05), (.70, .05)], '#dfe6e8', 30, (.12, 1, 0, 0))]), move(*table), 'table')
    dad = dict(RIVAL_, base='Hoodie', coat='#4a6fa8', legs='#5a5148', hair='#3a2417', skin='#eab596'); kid = dict(dad, coat='#58b05c', legs='#3f5f96', hair='#c9862c')
    for spec, x, y, t, s_ in ((dad, 2.72, 5.75, -62, 1.0), (kid, 1.55, 5.98, 20, .78)):
        p = human(spec, 'sit'); z_ = p.v[:, 2].max(); p.m[:, 0] = .2; bodyless = p; R.add(p, move(x, y, .03 if s_ == 1 else .22) @ rot('z', t) @ size(s_), 'family'); R.get('chair_dining', x + .0, y + .0, 0, t)
    for a in (200, 20, 110): R.get('kitchen_plate', table[0] + .42 * math.cos(math.radians(a)), table[1] + .42 * math.sin(math.radians(a)), .75)
    R.get('food_turkey' if 'food_turkey' in index() else 'kitchen_pot', *table, .75); R.get('device_radio_retro', -2.25, 4.68, .985, 12, 1.0); R.get('kitchen_toaster', -1.02, 4.72, .985, -14); R.get('decor_clock_wall', -3.02, BACK - .04, 2.28, 0, 1.1)
    R.get('door_bank_vault', -2.35, BACK - .12, 0, 0, .78); R.add(B(-2.95, -1.75, BACK - .06, BACK - .02, 2.02, 2.30, '#f2c230', flat), None, 'sign'); R.word('SHELTER', (-2.35, BACK - .07, 2.16), .24, 'Spartan.ttf', '#16130f'); R.get('lamp_ceiling', .3, 4.6, 2.05, 0, 1.0)
    R.add(chest('#f2c230', '#dfe6e8'), None, 'box'); R.add(B(-1.3, 1.3, .52, 1.12, .80, .895, '#e2483e', (.15, 0, 0, 0)), None, 'counter')
    sun = S.light('SUN', (0, 0, 9), 4.6, '#fff0cf', None, angle=.012); sun.rotation_euler = (Vector((-.50, -1.0, -.62))).to_track_quat('-Z', 'Y').to_euler(); light('AREA', (.9, BACK - .25, 1.7), 95, '#dff0ff', (.5, 2, 1.1), size=2.4); light('AREA', (-.6, .6, 2.68), 50, '#fff4dd', (0, 2.6, .9), size=2.4); light('AREA', (-1.5, 3.4, 2.66), 22, '#fff1d4', (-1.5, 5, 1), size=1.6); light('AREA', (-.9, -.5, 1.9), 9, '#eaf6ff', (.3, 2.0, 1.45), size=.8)
    camera(EYE, (.05, 3, 1.22), 70); R.spots('doomtown', tower=(tx, ty, th + 4)); S.render('doomtown', k, n)


# ------------------------------------------------------------------ 2. a tailor's workshop with one bulb

def tailor(k, n):
    new(); R = Room(kept(dummy), kept(yours), turn=-8, them=(-1.70, 5.2, 0)); sky('#0a0f18', .25); BACK = 7.2; wd = (.55, 0, 0, 0)
    floor = surface('boards', planks('#2b1b10', '#5e3c22', .19), lambda n, x, y, z: n.ramp(n('TexNoise', n('NewGeometry').outputs['Position'], None, 3., 4.).outputs[0], .3, .7, .38, .7)); R.plane((-6, -2, 0), (6, -2, 0), (6, BACK, 0), (-6, BACK, 0), floor, 'floor')
    wall = surface('plaster', lambda n, x, y, z: n.mix(n.ramp(n('TexNoise', n('NewGeometry').outputs['Position'], None, .9, 8., .65).outputs[0], .35, .7), C('#2f3a30'), C('#56604a')), .85); pan = surface('panel', planks('#3a2415', '#5a3a22', .22, 'x'), .55)
    R.plane((-6, BACK, 1.0), (6, BACK, 1.0), (6, BACK, 3.2), (-6, BACK, 3.2), wall); R.plane((-3.5, -2, 0), (-3.5, BACK, 0), (-3.5, BACK, 3.2), (-3.5, -2, 3.2), wall); R.plane((3.4, BACK, 0), (3.4, -2, 0), (3.4, -2, 3.2), (3.4, BACK, 3.2), wall); R.plane((-6, BACK, 3.1), (6, BACK, 3.1), (6, -2, 3.1), (-6, -2, 3.1), pan, 'ceiling'); R.add(join([B(-6, 6, BACK - .03, BACK, 0, 1.0, '#3a2415', wd), B(-6, 6, BACK - .07, BACK, 1.0, 1.06, '#4d321d', wd)] + [B(x, x + .06, -2, BACK, 2.9, 3.1, '#2a1a10', wd) for x in (-2.4, -.8, .8, 2.4)]), None, 'beams')
    # bolts of cloth on shelves
    r = random.Random(5); cols = ['#7a2430', '#2f4a63', '#b08a3c', '#4b5a3a', '#8d8577', '#5a3350', '#a4522e', '#1f2a3a', '#c9b995', '#3f6a66']; o = []
    for x0, x1 in ((-.35, 3.2),):
        o += [B(x0 - .06, x0, BACK - .50, BACK, 0, 2.75, '#4d321d', wd), B(x1, x1 + .06, BACK - .50, BACK, 0, 2.75, '#4d321d', wd)]
        for z in (.32, .80, 1.28, 1.76, 2.24): 
            o.append(B(x0, x1, BACK - .50, BACK, z - .035, z, '#5a3a22', wd)); x = x0 + .09
            while x < x1 - .12:
                q = r.uniform(.055, .085); c = r.choice(cols)
                for row in (0, 1):
                    if row and r.random() < .35: continue
                    b = lathe([(0, 0), (0, .012), (.003, .018), (.003, q * .9), (.012, q), (.42, q), (.42, 0)], ['#e8dcc0', '#1a1410', c, c, c, c], 22, (.9, 0, 0, 0)); o.append(b.at(np.array(move(x + (q if row else 0), BACK - .52 - r.uniform(0, .05), z + q + row * q * 1.75)) @ rot('x', -90)))
                x += q * 2 + .012
    R.add(join(o), None, 'cloth')
    def ghost(x, y, t, tall=1.0, seed=1):  # a dummy under a sheet
        c = Clay((-.34, -.34, 0), (.34, .34, 1.78), .012); c.cone((-.14, 0, 1.36), (.14, 0, 1.36), .10, .10, 0); c.egg((0, -.02, 1.60), (.085, .10, .12), .10); c.cone((0, 0, 1.2), (0, 0, .05), .17, .25, .15); R.add(c.skin('#b9b4a4', (.95, 0, 0, 0), lambda p: (.018 * np.sin(np.arctan2(p[:, 1], p[:, 0]) * 9 + seed + p[:, 2] * 2) + .010 * np.sin(np.arctan2(p[:, 1], p[:, 0]) * 21 + seed * 3)) * np.clip((1.36 - p[:, 2]) * 2.2, .10, 1)), np.array(move(x, y, 0)) @ rot('z', t) @ size(1, 1, tall), 'sheet')
    ghost(-.62, 6.15, 20, 1.0, 1); ghost(1.55, 5.75, -10, 1.06, 2); ghost(2.45, 5.0, -30, .96, 5); ghost(-2.95, 6.5, 40, 1.02, 9)
    R.get('studio_dress_form', 2.85, 3.5, 0, -50, 1); R.get('decor_mirror_standing', .55, 6.35, 0, 8, 1.1)
    # the cutting table, with your rival behind it
    R.add(join([B(-2.9, -.72, 4.28, 4.98, .90, .96, '#6d4628', (.4, 0, 0, 0))] + [B(x, x + .09, y, y + .09, 0, .90, '#4d321d', wd) for x in (-2.85, -.86) for y in (4.33, 4.84)] + [B(-2.8, -.8, 4.4, 4.9, .24, .28, '#4d321d', wd)]), None, 'bench'); R.add(chest('#6d2a24', '#c79a48', 1.19, -1.70, 4.42, .42, .28, .23), None, 'box2'); R.get('device_sewing_machine', -2.42, 4.62, .96, 20, 1.15); R.get('lamp_desk', -1.10, 4.66, .96, 200, 1.1); light('POINT', (-1.28, 4.72, 1.42), 3, '#ffb45e', shadow_soft_size=.06); light('SPOT', (-1.1, 4.1, 2.2), 16, '#ffc27a', (-1.72, 5.15, 1.4), spot_size=math.radians(44), spot_blend=.9, shadow_soft_size=.1)
    # moonlight through a window on the left
    R.add(join([B(-3.5, -3.44, 2.55, 2.63, .9, 2.5, '#4d321d', wd), B(-3.5, -3.44, 4.05, 4.13, .9, 2.5, '#4d321d', wd), B(-3.5, -3.45, 2.6, 4.1, 1.66, 1.71, '#4d321d', wd), B(-3.5, -3.45, 3.31, 3.36, .9, 2.5, '#4d321d', wd), B(-3.495, -3.49, 2.63, 4.05, .95, 2.45, '#5f86b8', (.2, 0, .5, 0))]), None, 'window'); light('SPOT', (-3.3, 3.3, 2.5), 420, '#7fa8ea', (.6, 5.4, .3), spot_size=math.radians(70), spot_blend=.5, shadow_soft_size=.12)
    # where it has been: four scratches from the far wall to you
    V, F = [], []; path = [(.2, 6.5), (1.0, 5.3), (2.15, 4.6), (2.2, 3.7), (1.35, 2.9), (IT[0], IT[1])]
    for j, off in enumerate((-.24, .02, .25)): R.add(tube([(x + off, y, .0015) for x, y in path], [(.010, .0015)] * len(path), '#d9b98a', 6, 8, (.8, 0, 0, 0)), None, 'scratch')
    # the bulb
    bx, by, bz = .95, 2.62, 2.16; R.add(join([tube([(bx, by, 3.1), (bx + .015, by, 2.6), (bx, by, bz + .10)], [.006] * 3, '#15100c', 6, 5), lathe([(.03, .0), (.03, .020), (.10, .022), (.11, 0)], '#8a6a30', 18, (.3, .9, 0, 0)).at(move(bx, by, bz)), ball((bx, by, bz), (.034, .034, .042), '#ffd9a0', (.2, 0, 6, 0), 18)]), None, 'bulb'); light('POINT', (bx, by, bz - .02), 260, '#ffb765', shadow_soft_size=.035); light('POINT', (-.45, .2, 1.95), 12, '#ffc07a', shadow_soft_size=.12); light('AREA', (-1.5, .9, 2.0), 46, '#ffcf98', (.3, 2.05, 1.5), size=.5); light('AREA', (-.25, -.25, 1.75), 3.0, '#ffc88a', (0, .5, 1.38), size=.3).visible_glossy = False
    R.add(chest('#5c3a22', '#c79a48'), None, 'box'); R.add(B(-1.6, 1.6, .50, 1.10, .80, .895, '#6d4628', (.4, 0, 0, 0)), None, 'bench'); R.get('tool_shears' if 'tool_shears' in index() else 'desk_item_scissors', .55, .80, .90, 30) if any(q in index() for q in ('tool_shears', 'desk_item_scissors')) else None
    camera(EYE, (.05, 3, 1.22), 70, 1.2); R.spots('tailor'); S.render('tailor', k, n)


# ------------------------------------------------------------------ 3. pen and ink: a parlour, for finish.py to draw

def ink(k, n):
    new(); at = (.44, 2.45, 0); R = Room(kept(gent), kept(yours), turn=-7, at=at, them=(-1.95, 5.6, 0)); sky('#ffffff', .22); BACK = 7.6
    paper = surface('wallpaper', lambda n, x, y, z: n.mix(n.math('GREATER_THAN', n.math('FRACT', n.math('MULTIPLY', x, 2.6)), .5), C('#8a8a8a'), C('#d8d8d8')), .9); side = surface('side', lambda n, x, y, z: n.mix(n.math('GREATER_THAN', n.math('FRACT', n.math('MULTIPLY', y, 2.6)), .5), C('#707070'), C('#b8b8b8')), .9)
    R.plane((-6, -2, 0), (6, -2, 0), (6, BACK, 0), (-6, BACK, 0), surface('tiles', checks('#f4f4f4', '#3a3a3a', .62, .1), .9), 'floor'); R.plane((-6, BACK, 0), (6, BACK, 0), (6, BACK, 4.6), (-6, BACK, 4.6), paper, 'back'); R.plane((-3.7, -2, 0), (-3.7, BACK, 0), (-3.7, BACK, 4.6), (-3.7, -2, 4.6), side, 'left'); R.plane((3.7, BACK, 0), (3.7, -2, 0), (3.7, -2, 4.6), (3.7, BACK, 4.6), side, 'right'); g = lambda c: (lambda q: np.repeat(np.clip(q @ V3(.3, .59, .11), 0, 1)[:, None], 3, 1) * c)
    w = (.9, 0, 0, 0); R.add(join([B(-6, 6, BACK - .05, BACK, 0, .95, '#9a9a9a', w), B(-6, 6, BACK - .10, BACK, .95, 1.03, '#e0e0e0', w)] + [B(x, x + .70, BACK - .075, BACK - .05, .16, .82, '#b8b8b8', w) for x in np.arange(-3.6, 3.6, .86)]), None, 'wainscot')
    R.get('decor_fireplace', 1.95, BACK - .42, 0, 0, 1.12, paint=g(.9)); R.get('decor_clock_grandfather', -.55, BACK - .26, 0, 0, 1.25, paint=g(.8)); R.get('lamp_chandelier', -.9, 5.2, 2.55, 15, 1.35, paint=g(1)); R.get('chair_armchair', 2.75, 4.9, 0, -58, 1.1, paint=g(.8))
    # a window with a moon in it, and a tree
    a, b, z0, z1 = -3.05, -1.12, 1.15, 3.3; R.add(B(a, b, BACK - .03, BACK - .01, z0, z1, '#101010', w), None, 'night'); R.add(ball((0, 0, 0), (.27, .01, .27), '#ffffff', (.9, 0, 1, 0), 30), move(-1.74, BACK - .05, 2.80), 'moon')
    R.add(join([tube(p, [.055, .04, .022, .006], '#000000', 7, 5, w) for p in ([(-2.9, BACK - .06, 1.15), (-2.6, BACK - .06, 1.9), (-2.3, BACK - .06, 2.5), (-1.9, BACK - .06, 3.1)], [(-2.62, BACK - .06, 1.85), (-2.2, BACK - .06, 2.05), (-1.8, BACK - .06, 2.35), (-1.45, BACK - .06, 2.35)], [(-2.45, BACK - .06, 2.2), (-2.7, BACK - .06, 2.6), (-2.75, BACK - .06, 2.95), (-2.95, BACK - .06, 3.2)])]), None, 'tree')
    R.add(join([B(x - .03, x + .03, BACK - .09, BACK, z0, z1, '#f0f0f0', w) for x in (a, (a + b) / 2, b)] + [B(a, b, BACK - .09, BACK, z - .03, z + .03, '#f0f0f0', w) for z in (z0, (z0 + z1) / 2, z1)]), None, 'frame')
    def curtain(a_, b_): xs = np.linspace(a_, b_, 80); V = np.array([(x, BACK - .2 + .05 * math.sin(i * .7), z) for z in (.05, 3.5) for i, x in enumerate(xs)]); return Part(V, [t for i in range(79) for t in ((i, i + 1, i + 81), (i, i + 81, i + 80))], rgb('#4a4a4a'), w, True)
    R.add(join([curtain(a - .35, a + .18), curtain(b - .18, b + .35)]), None, 'curtain')
    # relatives: three portraits, and none of them has a face either
    for x, y_, z, s_ in ((.55, 0, 2.45, 1.0), (3.05, 0, 2.95, .85)):
        R.add(join([B(x - .33 * s_, x + .33 * s_, BACK - .08, BACK - .01, z - .42 * s_, z + .42 * s_, '#e8e8e8', w), B(x - .26 * s_, x + .26 * s_, BACK - .085, BACK - .07, z - .35 * s_, z + .35 * s_, '#303030', w), ball((x, BACK - .085, z + .06 * s_), (.10 * s_, .01, .135 * s_), '#ffffff', w, 24), ball((x, BACK - .083, z - .30 * s_), (.20 * s_, .008, .20 * s_), '#0c0c0c', w, 24), B(x - .085 * s_, x + .085 * s_, BACK - .095, BACK - .08, z + .16 * s_, z + .31 * s_, '#0c0c0c', w), B(x - .14 * s_, x + .14 * s_, BACK - .095, BACK - .08, z + .15 * s_, z + .175 * s_, '#0c0c0c', w)]), None, 'portrait')
    R.add(join([B(-2.95, -.95, 4.6, 5.3, .90, .98, '#a0a0a0', w), B(-2.85, -1.05, 4.68, 5.22, .62, .90, '#808080', w)] + [lathe([(0, .03), (.1, .055), (.2, .03), (.45, .06), (.62, .045)], '#707070', 14, w).at(move(x, y, 0)) for x in (-2.8, -1.1) for y in (4.73, 5.17)]), None, 'desk'); R.add(chest('#c0c0c0', '#505050', 1.22, -1.95, 4.75, .44, .30, .24, m=w, em=w), None, 'box2'); R.get('lantern_candelabra', -1.22, 4.9, .98, 0, 1, paint=g(1))
    R.add(chest('#b0b0b0', '#404040', m=w, em=w), None, 'box'); R.add(B(-1.6, 1.6, .50, 1.10, .80, .895, '#8a8a8a', w), None, 'table')
    light('AREA', (-2.4, .6, 3.6), 420, '#ffffff', (.5, 3, 1.1), size=.7); light('POINT', (-1.3, 4.5, 1.9), 60, '#ffffff', shadow_soft_size=.1); light('AREA', (0, -.3, 2.3), 10, '#ffffff', (0, .6, 1.3), size=.5)
    c = camera((0, -.02, 1.60), (.02, 3, 1.47), 78); c.data.shift_y = -.045; R.spots('ink'); bpy.context.scene.view_layers[0].use_pass_position = True; json.dump(S.passes('ink', k, n), open(os.path.join(OUT, 'ink_names.json'), 'w'))


# ------------------------------------------------------------------ 4. a shopping mall in 1986, after closing

def mall(k, n):
    new(); R = Room(kept(model), kept(yours, lock=None), turn=-8, them=(-1.75, 5.4, 0)); sky('#1a0b33', .10); gl = (.06, 0, 0, 0); pink, cyan, vio, yel = '#ff2f92', '#19e3ff', '#8a4dff', '#ffd23a'; E = lambda k: (.3, 0, k, 0)
    R.plane((-9, -2, 0), (9, -2, 0), (9, 30, 0), (-9, 30, 0), surface('marble', checks('#e9e4f2', '#15121f', .70, .2), .06), 'floor'); dark = '#241a3a'
    # shops down both sides, each with its own colour round the window
    def shop(side, y0, y1, c, name, font, sz, fill, back):
        X = side * 3.25; f = lambda a, b: (min(a, b), max(a, b)); o = [B(*f(X, X + side * .3), y0 - .18, y0 + .05, 0, 3.6, '#d9cfe6', gl), B(*f(X, X + side * .3), y1 - .05, y1 + .18, 0, 3.6, '#d9cfe6', gl), B(*f(X, X + side * .3), y0, y1, 2.35, 3.6, '#3a2860', (.3, 0, 0, 0)), B(*f(X, X + side * .25), y0, y1, 0, .42, '#2a1f45', (.2, 0, 0, 0)), B(*f(X + side * 1.6, X + side * 1.65), y0, y1, 0, 2.4, back, (.8, 0, .45, 0)), B(*f(X + side * .3, X + side * 1.6), y0, y1, .40, .42, '#f0e9f7', gl)]; R.add(join(o), None, 'shop')
        x = X - side * .03; R.add(join([tube(p, [.017] * len(p), c, 8, 1, E(5)) for p in ([(x, y0 + .12, .50), (x, y0 + .12, 2.25), (x, y1 - .12, 2.25), (x, y1 - .12, .50), (x, y0 + .12, .50)],)]), None, 'neon'); R.word(name, (X - side * .05, (y0 + y1) / 2, 2.95), sz, font, c, 7, (90, 0, -90 if side > 0 else 90), .008); light('AREA', (X + side * .9, (y0 + y1) / 2, 2.3), 50, fill, (X + side * .9, (y0 + y1) / 2, 0), size=1.3); light('AREA', (X - side * .15, (y0 + y1) / 2, 2.9), 34, c, (0, (y0 + y1) / 2, 1), size=1.2)
    shop(1, 2.9, 5.2, cyan, 'TAPES', 'Righteous.ttf', .62, '#c9f6ff', '#2a8fb0'); shop(1, 5.7, 9.2, pink, 'Flash!', 'Dafoe.ttf', 1.15, '#ffc9e6', '#c93a86'); shop(1, 9.7, 13.2, yel, 'Pretzels', 'Dafoe.ttf', .9, '#ffe9b0', '#b07a2a'); shop(-1, 3.4, 6.4, cyan, 'Aerobix', 'Dafoe.ttf', .85, '#c9f6ff', '#2a6fb0'); shop(-1, 6.9, 10.0, pink, 'ARCADE', 'Righteous.ttf', .62, '#ffb9ec', '#6a2ab0'); shop(-1, 10.5, 13.5, vio, 'Shoes', 'Dafoe.ttf', .95, '#dcc9ff', '#5a3ab0')
    R.add(join([B(-3.2, 3.2, 13.9, 14.1, 0, 5, '#2a1c48', (.4, 0, 0, 0))] + [B(-9, 9, y, y + .10, 3.55, 3.7, dark, (.4, 0, 0, 0)) for y in np.arange(1, 14, 1.3)] + [B(x, x + .10, -2, 14, 3.55, 3.7, dark, (.4, 0, 0, 0)) for x in (-2.2, -.05, 2.1)] + [B(-9, 9, -2, 14, 3.9, 4.0, '#0e0818', (.9, 0, 0, 0))]), None, 'ceiling'); R.add(join([tube([(x, -1, 3.50), (x, 13.8, 3.50)], [.020, .020], c, 8, 2, E(4)) for x, c in ((-2.9, cyan), (2.9, pink))]), None, 'neon')
    # the far end: a sunset out of glass blocks over the way out
    sun = Nodes('sunset'); q = sun('SeparateXYZ', sun('NewGeometry').outputs['Position']); d = sun.math('SQRT', sun.math('ADD', sun.math('POWER', sun.math('SUBTRACT', q.outputs[0], .2), 2.), sun.math('POWER', sun.math('SUBTRACT', q.outputs[2], 1.9), 2.))); bar = sun.math('GREATER_THAN', sun.math('FRACT', sun.math('MULTIPLY', q.outputs[2], 5.2)), sun.ramp(q.outputs[2], .8, 2.3, .62, .0)); on = sun.math('MULTIPLY', sun.math('LESS_THAN', d, 1.25), bar); col = sun.mix(sun.ramp(q.outputs[2], .8, 3.0), C('#ff2f92'), C('#ffd23a')); sun.L.new(sun('Emission', sun.mix(on, C('#1c0f3a'), col), 1.6).outputs[0], sun.out.inputs[0]); R.plane((-3.2, 13.85, 0), (3.2, 13.85, 0), (3.2, 13.85, 3.55), (-3.2, 13.85, 3.55), sun.m, 'sunset')
    for x, y, s_ in ((-.35, 10.6, .62), (1.75, 8.4, .55)): R.get('tree_palm_short', x, y, .55, 30 * y, s_); R.add(join([lathe([(0, .46), (.52, .52), (.58, .55), (.60, .50), (.55, .0)], '#f2eaf6', 48, gl), lathe([(.53, .556), (.55, .565), (.57, .556)], cyan, 48, E(4))]), move(x, y, 0), 'pot')
    # two more in the window, standing the way they should
    for (x, y, t, c) in ((3.95, 6.55, -62, '#ffd23a'), (4.05, 7.9, -70, '#8a4dff')): R.add(kept(model, '#f6f4f8', c, '#19e3ff'), np.array(move(x, y, .42)) @ rot('z', t) @ size(.92), 'others')
    # a kiosk, with your rival behind it
    R.add(join([B(-2.55, -.95, 4.45, 4.95, 0, .94, '#f0e9f7', gl), B(-2.62, -.88, 4.38, 5.02, .94, .985, '#2b2145', gl)] + [B(-2.55, -.95, 4.44, 4.45, z, z + .06, c, (.2, 0, .5, 0)) for z, c in ((.30, pink), (.42, '#ff9a3a'), (.54, yel))] + [tube([(-2.6, 4.37, .90), (-.9, 4.37, .90)], [.013, .013], cyan, 8, 2, E(5))]), None, 'kiosk'); R.add(chest('#19b8b4', '#dfe6ee', 1.21, -1.75, 4.55, .42, .28, .23), None, 'box2'); light('SPOT', (-1.5, 4.0, 3.2), 120, '#ffe2f2', (-1.75, 5.35, 1.35), spot_size=math.radians(42), spot_blend=.8, shadow_soft_size=.15)
    R.add(chest('#ff4fa0', '#dfe6ee'), None, 'box'); R.add(join([B(-1.6, 1.6, .50, 1.10, .80, .895, '#2b2145', gl), tube([(-1.6, .51, .90), (1.6, .51, .90)], [.01, .01], cyan, 8, 2, E(4))]), None, 'counter')
    light('AREA', (2.2, 1.5, 2.4), 62, pink, (.35, 2.1, 1.4), size=.9); light('AREA', (-1.9, 1.6, 2.1), 62, cyan, (.3, 2.1, 1.4), size=.9); light('AREA', (.2, .5, 2.7), 20, '#fff2fb', (.3, 2.1, 1.4), size=.7); light('AREA', (.9, 3.6, 2.9), 46, '#b48aff', (.35, 2.2, 1.5), size=.8); light('AREA', (-.2, -.3, 2.2), 7, '#ffe6f4', (0, .6, 1.3), size=.5)
    camera(EYE, (.05, 3, 1.24), 70, -1); R.spots('mall'); S.render('mall', k, n)


if __name__ == '__main__': from mathutils import Vector; globals()[sys.argv[1]](float(sys.argv[2]) if len(sys.argv) > 2 else .5, int(sys.argv[3]) if len(sys.argv) > 3 else 12)
