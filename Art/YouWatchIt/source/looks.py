"""The tailor's workshop, and what it's built with. ../render.py takes the pictures."""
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


# ------------------------------------------------------------------ a tailor's workshop with one bulb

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
