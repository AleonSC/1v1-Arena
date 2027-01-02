"""python looks.py card|inset|clay|contraption|thriller [size .5] [samples 12]: renders into $PRONE_WORK, for finish.py"""
import importlib.util, json
from house import *
from mathutils import Vector
_s = importlib.util.spec_from_file_location('shotgun_looks', os.path.join(figure.ART if os.path.isabs(figure.ART) else os.path.join(HERE, '../../Art'), 'Shotgun/source/looks.py')); S = importlib.util.module_from_spec(_s); _s.loader.exec_module(S)
camera, light = S.camera, S.light
def sky(c, k): b = bpy.context.scene.world.node_tree.nodes['Background']; b.inputs[0].default_value = (*lin(rgb(c)), 1); b.inputs[1].default_value = k


_w = open(os.path.join(figure.HERE, 'looks.py')).read(); exec(_w[_w.index('class Nodes:'):_w.index('def checks')])  # its way to write a shader, from You Watch It


def surface_(name, paint, rough=.5): n = Nodes(name); q = n('SeparateXYZ', n('NewGeometry').outputs['Position']); n.put(n.p.inputs['Base Color'], paint(n, *q.outputs)); n.put(n.p.inputs['Roughness'], rough); return n.m
def skinny():
    n = Nodes('skin'); c = n('VertexColor', layer_name='Col'); g = n('NewGeometry').outputs['Position']; n.put(n.p.inputs['Base Color'], n.mix(n.ramp(n('TexNoise', g, None, 38., 4.).outputs[0], .35, .7), c.outputs[0], n.mix(1., c.outputs[0], (1., .80, .74), 'MULTIPLY'))); n.put(n.p.inputs['Roughness'], .46); n.p.inputs['Subsurface Weight'].default_value = .22; n.p.inputs['Subsurface Radius'].default_value = (.010, .004, .002); n.p.inputs['Subsurface Scale'].default_value = 1.; b = n('Bump'); b.inputs['Strength'].default_value = .35; b.inputs['Distance'].default_value = .0007; n.put(b.inputs['Height'], n('TexNoise', g, None, 420., 3.).outputs[0]); n.L.new(b.outputs[0], n.p.inputs['Normal']); return n.m


class Room:
    def __init__(s, mats=None, **k): s.mats = mats or [material('all', **k), material('glass')]
    def add(s, p, m=None, name='o', mats=None): return put(mesh(p, mats or s.mats, name), m, name)
    def get(s, name, x, y, z=0, turn=0, k=1, n=None): return s.add(thing(name), np.array(move(x, y, z)) @ rot('z', turn) @ size(k), n or name)
    def spots(s, name, **k):
        from bpy_extras.object_utils import world_to_camera_view as wc; sc = bpy.context.scene; bpy.context.view_layer.update(); o = {}; w, h = sc.render.resolution_x, sc.render.resolution_y
        for n, p in k.items(): q = wc(sc, sc.camera, Vector([float(x) for x in p])); o[n] = [round(q.x * w), round((1 - q.y) * h)]
        json.dump(o, open(os.path.join(OUT, name + '.json'), 'w')); print(name, o, flush=True)
SPOTS = dict(tap=TAP, tub=(2.72, 1.6, F2 + .6), lamp=(LAMP[0], LAMP[1], 2.2), puddle=(FEET[0] + .5, FEET[1] - .1, 0), you=(FEET[0], FEET[1], 1.9), ball=BALL, board=(5.3, 2.3, 1.0), iron=(4.25, 2.3, 1.1), toaster=(3.84, D - .36, 1.15), skate=(6.05, 2.25, F2 + .2), door=(8.95, D, 1.1), fan=(7.1, 1.3, TOP - .3), clock=(8.95, D, 2.4))


def drawn(name, k, n, cam, **c):
    new(); sky('#ffffff', .35); R = Room(); house(R, c.pop('col', {}), **c); cam(); light('SUN', (0, 0, 9), 2.6, '#ffffff', None, angle=.02).rotation_euler = Vector((.45, .75, -.75)).to_track_quat('-Z', 'Y').to_euler()
    R.spots(name, **SPOTS); json.dump(S.passes(name, k, n), open(os.path.join(OUT, name + '_names.json'), 'w'))

def card(k, n): drawn('card', k, n, lambda: camera((4.8 - 6.6, -24, 2.6 + 5.9), (5.95, 1.5, 2.72), ortho=13.4))
def inset(k, n): drawn('inset', k, n, lambda: camera((5.02 - .5, .5, 2.08), (5.04, 2.6, 1.84), ortho=1.25, res=(760, 760)))
def contraption(k, n): drawn('contraption', k, n, lambda: camera((4.8, -24, 5.0), (4.8, 1.5, 2.12), ortho=13.4), big=3.1)


# ------------------------------------------------------------------ out of clay, one picture at a time

def claylike(bevel=.014, prints=1.0, gloss=.48, name='clay'):
    n = Nodes(name); c = n('VertexColor', layer_name='Col'); g = n('NewGeometry').outputs['Position']; big = n('TexNoise', g, None, 2.6, 3.).outputs[0]; n.put(n.p.inputs['Base Color'], n.mix(1., c.outputs[0], n('CombineColor', *[n.ramp(big, .3, .7, .84, 1.08)] * 3).outputs[0], 'MULTIPLY')); n.put(n.p.inputs['Roughness'], n.ramp(n('TexNoise', g, None, 9., 3.).outputs[0], .3, .7, gloss - .08, gloss + .14))
    n.p.inputs['Subsurface Weight'].default_value = .12; n.p.inputs['Subsurface Radius'].default_value = (.02, .012, .008)
    dent = n('TexNoise', g, None, 7.5, 2., .45).outputs[0]; fine = n('TexNoise', g, None, 42., 3.).outputs[0]; v = n('TexVoronoi', g, None, 6.5); q = n('VectorMath', g, v.outputs['Position'], operation='SUBTRACT'); d = n('VectorMath', q.outputs[0], operation='LENGTH').outputs['Value']  # a thumb was here
    ridge = n.math('SINE', n.math('ADD', n.math('MULTIPLY', d, 720.), n.math('MULTIPLY', n('TexNoise', g, None, 16., 2.).outputs[0], 22.))); here = n.math('MULTIPLY', n.ramp(d, .050, .022), n.ramp(n('TexWhiteNoise', v.outputs['Position']).outputs[0], .45, .5))
    h = n.math('ADD', n.math('ADD', n.math('MULTIPLY', dent, .046), n.math('MULTIPLY', fine, .0035)), n.math('MULTIPLY', n.math('SUBTRACT', n.math('MULTIPLY', ridge, .0011 * prints), n.math('MULTIPLY', n.ramp(d, .05, .0), .004)), here))
    b = n('Bump'); b.inputs['Strength'].default_value = .85; b.inputs['Distance'].default_value = 1.; n.put(b.inputs['Height'], h); w = n('Bevel'); w.samples = 6; w.inputs[0].default_value = bevel; n.L.new(w.outputs[0], b.inputs['Normal']); n.L.new(b.outputs[0], n.p.inputs['Normal']); return n.m


def soften(o, w=.016, seg=3):
    """Round off the corners of a model that only has flat sides."""
    a = o.modifiers.new('w', 'WELD'); a.merge_threshold = .0008; b = o.modifiers.new('b', 'BEVEL'); b.width = w; b.segments = seg; b.limit_method = 'ANGLE'; b.angle_limit = math.radians(28); b.use_clamp_overlap = True; b.harden_normals = False
    for p in o.data.polygons: p.use_smooth = True
    return o


def sleeper(skin='#f0b78e', blue='#3f86dd', white='#f4f1e6', hair='#5a3418'):
    """Somebody in pyjamas, out of clay, who hasn't noticed a thing. Faces -y, feet in the origin."""
    o = []; w = (.5, 0, 0, 0); c = Clay((-.34, -.30, .02), (.34, .30, .98), .007); c.egg((0, 0, .56), (.205, .175, .27), 0); c.egg((0, -.01, .44), (.225, .195, .17), .06); c.cone((0, 0, .72), (0, 0, .86), .135, .085, .06)
    for k in (-1, 1): c.cone((k * .105, 0, .38), (k * .125, -.005, .10), .090, .082, .05)
    def body(p): s = np.sin(p[:, 0] * 62 + .012 * np.sin(p[:, 2] * 20)) > .55; s = np.where(p[:, 2] < .36, np.sin((np.abs(p[:, 0]) - .12) * 62) > .55, s); b = (np.abs(p[:, 0]) < .012) & (p[:, 1] < 0) & (p[:, 2] > .36); return np.where((s & ~b)[:, None], rgb(white), rgb(blue))
    o.append(c.skin(body, w)); o += [ball((0, -.186 + .02 * i * i * .5, .50 + i * .10), (.018, .012, .018), '#f2c84b', w, 14) for i in range(3)]
    for k in (-1, 1): o += [ball((k * .135, -.055, .055), (.088, .145, .062), '#d9473c', w, 24), ball((k * .135, -.145, .098), (.030, .026, .026), white, w, 14), tube([(k * .09, .012, .83), (k * .05, -.09, .845), (0, -.118, .80)], [.030, .028, .012], white, 12, 6, w)]
    h = Clay((-.34, -.36, .78), (.34, .32, 1.50), .007); h.egg((0, 0, 1.12), (.200, .185, .225), 0); h.egg((0, -.02, .99), (.205, .180, .125), .07); h.cone((0, 0, .84), (0, 0, .96), .07, .08, .04)
    for k in (-1, 1): h.egg((k * .205, .02, 1.08), (.032, .050, .062), .015); h.egg((k * .212, -.005, 1.08), (.016, .034, .042), .01, True)
    h.cone((-.10, -.185, 1.005), (.10, -.185, 1.005), .020, .020, .02, ); m_ = lambda p: np.where((((p[:, 1] < -.13) & (np.abs(p[:, 2] - 1.000 - 1.6 * p[:, 0] ** 2) < .010 + .006 * np.cos(p[:, 0] * 14)) & (np.abs(p[:, 0]) < .105)))[:, None], rgb('#7a2f2a'), np.where(((np.hypot(np.abs(p[:, 0]) - .125, p[:, 2] - 1.045) < .038) & (p[:, 1] < 0))[:, None], rgb('#ee9a7c'), rgb(skin)))
    o.append(h.skin(m_, w)); o.append(ball((0, -.215, 1.085), (.050, .052, .044), '#ec9f7b', w, 24))
    for k in (-1, 1): o += [ball((k * .066, -.160, 1.165), (.060, .050, .066), '#fbfaf4', (.25, 0, 0, 0), 28), ball((k * .066 + .018, -.207, 1.150), (.0165, .010, .0175), '#16120f', (.2, 0, 0, 0), 16), tube([(k * .030, -.178, 1.282 + .008 * k), (k * .075, -.178, 1.318 + .010 * k), (k * .128, -.140, 1.268)], [.014, .019, .011], hair, 12, 6, w)]
    for i, (a, l, r) in enumerate(((-62, .10, .040), (-34, .13, .046), (-8, .17, .050), (18, .14, .048), (44, .12, .044), (66, .09, .038))):  # slept on it
        t = math.radians(a); b = V3(.165 * math.sin(t), .01, 1.16 + .175 * math.cos(t)); d = V3(math.sin(t) * .8 + .25, .15 * (-1) ** i, math.cos(t)); o.append(tube([b - d * .05, b, b + d * l * .6, b + d * l + V3(.045, 0, -.01)], [r, r * 1.05, r * .7, .006], hair, 14, 6, w)); o.append(tube([b + V3(0, .09, -.06), b + V3(.01, .12, 0), b + V3(.05, .13, .05)], [r * 1.2, r, .008], hair, 12, 5, w))
    o.append(ball((0, .05, 1.20), (.195, .165, .175), hair, w, 26))
    for k, hw, el, out, back, curl in ((1, V3(.18, -.36, .74), V3(.31, -.10, .60), (-.55, -.60, .50), (.3, -.85, -.35), ((.45, .6, .3),) * 4), (-1, V3(-.27, -.33, .78), V3(-.33, -.06, .58), (.45, -.78, .30), (-.25, .2, .95), ((.55, .75, .4),) * 4)):
        sh = V3(k * .165, 0, .76); d = (hw - el) / np.linalg.norm(hw - el); o += [tube([sh, sh * .5 + el * .5 + V3(k * .03, 0, .02), el, hw - d * .05], [.075, .068, .062, .064], blue, 18, 7, w), tube([hw - d * .075, hw - d * .035], [.070, .072], white, 18, 2, w), hand(hw, out, back, k > 0, curl, (.5, .5, .3), .09, 1.05, skin, w, 1.55, .86, .0034)]
    at = np.array(move(.055, -.455, .865)) @ rot('z', 12) @ rot('x', -24) @ rot('y', 6); o.append(join([B(-.095, .095, -.016, .016, -.095, .085, '#b9722f', w), B(-.082, .082, -.019, .019, -.082, .072, '#eebc72', w), ball((.01, -.022, .0), (.050, .010, .040), '#ffe27a', (.3, 0, 0, 0), 20)]).at(at))
    kn = V3(-.235, -.43, .80); u = V3(.35, -.50, .55); u /= np.linalg.norm(u); o += [tube([kn - u * .10, kn + u * .03], [.017, .014], '#8a5a34', 12, 2, w), tube([kn + u * .03, kn + u * .12, kn + u * .20], [(.006, .020), (.006, .024), (.004, .010)], '#c9ced2', 12, 5, (.3, .6, 0, 0))]
    return join(o)


def clay(k, n):
    new(); sky('#8fa6c0', .25); M = claylike(); R = Room([M, material('glass')]); w = (.5, 0, 0, 0); D_ = 1.75
    def add(p, m=None, name='o', bev=0): o = R.add(p, m, name); return soften(o, bev) if bev else o
    def get(name, x, y, z=0, a=0, k_=1, bev=.014, paint=None, n_=None):
        p = thing(name); p = Part(p.v, p.f, p.c, p.m, p.s)
        for a_, b_ in (paint or {}).items(): p.c[np.linalg.norm(p.c - rgb(a_), axis=1) < .07] = rgb(b_)
        p.m[:, 1] *= .25; p.m[:, 3] = 0; return add(p, np.array(move(x, y, z)) @ rot('z', a) @ size(k_), n_ or name, bev / k_)
    r = random.Random(4)
    for i in range(-7, 8):
        for j in range(-4, 4): add(B(-.215, .215, -.215, .215, -.05, 0, '#f3ead2' if (i + j) % 2 else '#4fa3a0', w), np.array(move(i * .44, j * .44 + .2, r.uniform(-.003, .004))) @ rot('z', r.uniform(-1.3, 1.3)), 'tile', .020)
    add(B(-4, 4, D_, D_ + .1, -.05, 2.9, '#f0a95c', w), None, 'wall'); add(B(-4, 4, D_ - .02, D_ + .05, .86, 1.34, '#f6e6c4', w), None, 'splash', .02); add(B(-4, 4, -2.0, D_ + .1, 2.46, 2.6, '#f7ecd6', w), None, 'ceiling')
    for i in range(-12, 13): add(ball((i * .235 + r.uniform(-.01, .01), D_ - .004, 1.53 + .235 * (i % 2)), (.030, .012, .030), '#f8cf86', w, 14), None, 'dots'); add(ball((i * .235 + r.uniform(-.01, .01), D_ - .004, 2.0 + .235 * (i % 2)), (.030, .012, .030), '#f8cf86', w, 14), None, 'dots')
    # cupboards: teal, a little crooked
    def unit(x, wd, drawer=True):
        o = [B(x - wd / 2 + .008, x + wd / 2 - .008, D_ - .56, D_, .06, .84, '#2f8f8c', w)]; add(join(o), None, 'unit', .02); add(B(x - wd / 2 + .04, x + wd / 2 - .04, D_ - .60, D_ - .55, .10, .58 if drawer else .80, '#48b0aa', w), np.array(move(x, 0, 0)) @ rot('y', r.uniform(-.9, .9)) @ move(-x, 0, 0), 'front', .022)
        if drawer: add(B(x - wd / 2 + .04, x + wd / 2 - .04, D_ - .60, D_ - .55, .63, .80, '#48b0aa', w), None, 'front', .022); add(ball((x, D_ - .62, .715), .024, '#f2c84b', w, 18), None, 'knob')
        add(ball((x + wd / 2 - .09, D_ - .62, .50), .024, '#f2c84b', w, 18), None, 'knob')
    for x, wd in ((-1.62, .56), (-1.04, .56), (.56, .60)): unit(x, wd)
    add(B(-1.92, -.34, D_ - .64, D_, .84, .91, '#fbf3e0', w), None, 'top', .03); add(B(.24, .90, D_ - .64, D_, .84, .91, '#fbf3e0', w), None, 'top', .03)
    get('kitchen_stove', -.05, D_ - .33, 0, 0, .94, .016, {'#dde5ea': '#f4efe2', '#c4c6cc': '#d8d2c4'}); get('kitchen_fridge_retro', -2.30, D_ - .38, 0, 6, 1.06, .05, {'#a5f0bf': '#ef8f8f'}); get('kitchen_kettle', -.17, D_ - .22, .93, 30, 1.15, .010); get('kitchen_knife_block', -1.50, D_ - .28, .91, 20, 1.15, .010); get('kitchen_coffee_machine' if 0 else 'kitchen_stand_mixer', -1.06, D_ - .30, .91, 20, 1.1, .010)
    t = np.array(move(.56, D_ - .34, .91)) @ rot('z', 8); add(thing('kitchen_toaster'), t @ size(1.45), 'toaster', .016); add(B(-.085, .085, -.014, .014, -.085, .085, '#e0a055', w), np.array(move(.62, D_ - .40, 1.50)) @ rot('y', 24) @ rot('x', -12), 'flying', .012)
    add(join([B(-1.56, -.66, D_ - .03, D_ + .02, 1.34, 2.08, '#a9d8f0', w)]), None, 'pane'); add(join([B(-1.62, -1.54, D_ - .07, D_, 1.33, 2.06, '#fbf3e0', w), B(-.68, -.60, D_ - .07, D_, 1.33, 2.06, '#fbf3e0', w), B(-1.15, -1.07, D_ - .06, D_, 1.3, 2.1, '#fbf3e0', w), B(-1.66, -.56, D_ - .12, D_, 1.24, 1.33, '#fbf3e0', w), B(-1.62, -.60, D_ - .07, D_, 2.06, 2.14, '#fbf3e0', w)]), None, 'frame', .018)
    for x, y, q in ((-1.36, 1.90, .07), (-1.28, 1.92, .09), (-1.20, 1.89, .065), (-.84, 1.72, .06), (-.77, 1.73, .075)): add(ball((x, D_ - .035, y), (q, .02, q * .75), '#ffffff', w, 18), None, 'cloud')
    hd = lambda a, l, q: tube([(0, 0, 0), (l * math.sin(math.radians(a)), 0, l * math.cos(math.radians(a)))], [q, q * .8], '#2a2633', 10, 2, w); add(join([lathe([(0, 0), (.0, .150), (.03, .158), (.05, .140), (.035, .125), (.035, 0)], ['#d9473c'] * 4 + ['#fffaf0'] * 2, 50, w).at(rot('x', 90))] + [ball((.100 * math.sin(a), -.036, .100 * math.cos(a)), (.009, .006, .009), '#2a2633', w, 10) for a in np.arange(12) * math.pi / 6] + [hd(236, .060, .012).at(move(0, -.045, 0)), hd(312, .092, .009).at(move(0, -.050, 0)), ball((0, -.05, 0), .014, '#2a2633', w, 12)]), move(.30, D_ - .01, 1.98), 'clock')  # eight to eight
    # the shelf, the ball on its edge, and the ironing board under it
    sz = 1.78; add(join([B(.98, 1.92, D_ - .36, D_, sz - .05, sz, '#a8683a', w)]), None, 'shelf', .018); [add(B(x - .03, x + .03, D_ - .28, D_, sz - .20, sz - .05, '#8a5230', w), None, 'bracket', .015) for x in (1.10, 1.72)]
    get('decor_cactus_pot', 1.10, D_ - .19, sz, 0, .62, .012); add(lathe([(0, .0), (0, .040), (.08, .066), (.15, .06), (.23, .026), (.28, .034), (.33, .026), (.35, 0)], ['#fbf7ea'] * 4 + ['#d9473c'] + ['#fbf7ea'] * 2, 30, w), np.array(move(1.34, D_ - .15, sz)) @ rot('y', -4), 'pin')
    bb = V3(1.885, D_ - .24, sz + .145); add(join([ball((0, 0, 0), .148, '#3a3f6b', (.3, 0, 0, 0), 44)] + [ball((-.045 + .042 * math.cos(a), -.138, .035 + .034 * math.sin(a)), (.017, .014, .017), '#14152a', w, 14) for a in (.5, 2.6, 4.7)]), np.array(move(*bb)) @ rot('y', 14), 'ball')
    get('decor_iron_board', 1.42, D_ - .62, 0, 0, .92, .012, {'#87c4ea': '#f2c84b'})
    # water
    wet = (.06, 0, 0, 0); lx, ly = -.62, .10; W2 = claylike(.01, .5, .16, 'wet'); R2 = Room([W2]); blue = '#3f9fe0'; dr = lambda x, y, z, q: lathe([(-q, 0), (-q * .7, q * .72), (0, q), (q * .8, q * .62), (q * 1.9, q * .16), (q * 2.3, 0)], blue, 22, wet).at(move(x, y, z))
    R2.add(join([dr(lx + .02, ly - .02, 1.74, .030), dr(lx - .10, ly, 2.06, .024), dr(lx + .17, ly + .02, 1.94, .028), dr(lx + .22, ly - .05, 1.30, .032), dr(lx + .24, ly - .05, .55, .034), dr(lx + .30, ly, .16, .030)]), None, 'drops'); add(join([lathe([(-.02, .16), (.01, .155), (.10, .10), (.17, .045), (.22, .03), (.22, 0)], '#d9473c', 30, w), ball((0, 0, -.015), .062, '#fff0b8', (.4, 0, .9, 0), 20), tube([(0, 0, .2), (0, 0, .32)], [.010, .010], '#3a2a20', 8, 2, w)]), move(lx, ly, 2.12), 'lamp')
    c = Clay((-.95, -.60, -.06), (1.0, .62, .07), .012); [c.egg((x, y, 0), (q, q * .7, .022), .05) for x, y, q in ((0, 0, .42), (.34, .10, .32), (-.34, -.06, .30), (.12, -.20, .30), (.62, -.04, .15), (-.62, .10, .12))]; R2.add(c.skin(blue, wet), move(-.28, -.10, .0), 'puddle'); R2.add(join([ball((x, y, 2.455), (q, q * .8, .018), blue, wet, 20) for x, y, q in ((lx - .1, ly, .22), (lx + .12, ly + .05, .19))]), None, 'damp')
    add(sleeper(), np.array(move(-.42, .12, .02)) @ rot('z', 16) @ size(1.13), 'you')
    tip = bb + V3(-.135, -.075, .03); add(deaths(tip, (.80, .42, -.22), (.10, -.52, .85), 3.6, '#f2ead2', '#2a2633', 1.5, .008), None, 'death')
    light('AREA', (-2.0, -2.2, 2.35), 120, '#ffe2b8', (0, .6, .9), size=.8); light('AREA', (2.3, -1.9, 1.7), 34, '#b8c8ff', (.6, .8, 1.1), size=1.4); light('POINT', (lx, ly, 2.02), 12, '#ffd08a', shadow_soft_size=.05); light('AREA', (1.2, -.3, 2.42), 14, '#fff0d8', (1.7, 1.6, 1.8), size=.5)
    c = camera((.06, -4.45, 1.36), (-.02, .6, 1.075), 50); c.data.dof.use_dof = True; c.data.dof.focus_distance = 4.75; c.data.dof.aperture_fstop = 1.1; R.spots('clay', ball=bb, you=(-.42, .12, 1.7), puddle=(.2, -.3, 0)); S.render('clay', k, n)



# ------------------------------------------------------------------ through your own eyes, and something's behind you

def reaper(c='#121116'):
    """Only ever seen in something shiny."""
    k = Clay((-.50, -.34, .0), (.50, .40, 1.98), .013); k.egg((0, 0, 1.70), (.150, .165, .20), 0); k.cone((0, .05, 1.84), (0, .16, 1.80), .05, .03, .08); k.cone((-.20, .03, 1.42), (.20, .03, 1.42), .10, .10, .09); k.cone((0, .04, 1.35), (0, .05, .05), .21, .36, .12); k.egg((0, -.16, 1.685), (.098, .14, .145), .02, True)
    fold = lambda p: (.014 * np.sin(np.arctan2(p[:, 1], p[:, 0]) * 11 + p[:, 2] * 1.5) + .008 * np.sin(np.arctan2(p[:, 1], p[:, 0]) * 23 + 2)) * np.clip((1.55 - p[:, 2]) * 2, 0, 1); o = [k.skin(c, (.92, 0, 0, 0), fold)]
    h = Clay((-.13, -.20, 1.50), (.13, .14, 1.86), .004); h.egg((0, -.005, 1.715), (.078, .092, .086), 0); h.egg((0, -.045, 1.640), (.050, .052, .050), .03); h.egg((0, -.06, 1.606), (.036, .034, .022), .02)
    for s_ in (-1, 1): h.egg((s_ * .032, -.100, 1.700), (.024, .034, .024), .008, True); h.egg((s_ * .050, -.060, 1.664), (.020, .030, .012), .014)
    h.egg((0, -.098, 1.660), (.010, .022, .016), .005, True); o.append(h.skin(lambda p: np.where((np.abs(p[:, 2] - 1.622) < .012)[:, None] & ((np.abs(np.mod(p[:, 0] + .005, .010) - .005) < .0012) | (np.abs(p[:, 2] - 1.622) < .0016))[:, None] & (p[:, 1] < -.05)[:, None], rgb('#2a241c'), rgb('#d9d0ba')), (.6, 0, 0, 0))); return join(o)


def chrome(lift=.5, name='chrome'):
    n = Nodes(name); g = n('NewGeometry'); up = n('VectorMath', n('VectorMath', g.outputs['Normal'], (0., 0., lift), operation='ADD').outputs[0], operation='NORMALIZE'); n.put(n.p.inputs['Base Color'], (.86, .88, .90)); n.put(n.p.inputs['Metallic'], 1.); n.put(n.p.inputs['Roughness'], .035); n.L.new(up.outputs[0], n.p.inputs['Normal']); return n.m


def slab(w, d, h, r, top=.03, n=64, bulge=.0):
    """A rounded block, its foot in the origin. bulge: how far its front comes forward in the middle."""
    a = np.arange(n) / n * 2 * np.pi; ca, sa = np.cos(a), np.sin(a); q = lambda t, e_: np.sign(t) * np.abs(t) ** e_; V = []; prof = [(0, 1), (h * .25, 1.0), (h * .5, 1.0), (h - top, .985)] + [(h - top + top * math.sin(t), .985 - top / (w / 2) * (1 - math.cos(t)) * .9) for t in np.linspace(.2, 1.57, 7)]
    for z, k in prof: x, y = q(ca, r) * w / 2 * k, q(sa, r) * (d / 2 - (1 - k) * w / 2); y = y * (1 + bulge * (1 - (x / (w / 2)) ** 2)); V.append(np.stack([x, y, a * 0 + z], 1))
    V = np.concatenate(V + [[(0, 0, h)]]); m = len(prof); F = [t for i in range(m - 1) for j in range(n) for t in ((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n), (i * n + j, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))] + [((m - 1) * n + j, (m - 1) * n + (j + 1) % n, m * n) for j in range(n)]; return Part(V, F, rgb('#d8dde0'), (.05, 1, 0, 0), True)


def thriller(k, n):
    new(); sky('#1b2c3c', .35); R = Room([material('all', bevel=.004), material('glass')]); flat = (.8, 0, 0, 0); gl = (.18, 0, 0, 0); CT, BK = .92, 1.18  # the worktop, the wall behind it
    def get(name, x, y, z=0, a=0, k_=1, shade=.8, **kw): p = thing(name); return R.add(Part(p.v, p.f, p.c * shade, p.m, p.s), np.array(move(x, y, z)) @ rot('z', a) @ size(k_), kw.get('n') or name)
    top = surface_('top', lambda n_, x, y, z: n_.mix(n_.ramp(n_('TexNoise', n_('NewGeometry').outputs['Position'], None, 60., 5.).outputs[0], .45, .62), C('#23282a'), C('#4c5453')), .16); R.add(B(-2.6, 2.6, .50, BK, CT - .04, CT, '#333333'), None, 'top', [top])
    r = random.Random(3); tile = []
    for i in range(-14, 15):
        for j in range(6): s_ = r.uniform(.92, 1.0); tile.append(B(i * .152 + .076 * (j % 2) + .003, i * .152 + .076 * (j % 2) + .149, BK - .012, BK, CT + j * .076 + .003, CT + j * .076 + .073, tuple(rgb('#b9c9bd') * s_) if 0 else '#b7c8bc', (.12, 0, 0, 0)))
    R.add(join(tile + [B(-2.6, 2.6, BK - .004, BK + .05, CT, CT + .46, '#5b665f', flat), B(-2.6, 2.6, BK, BK + .05, CT + .44, 2.7, '#5f6f68', flat), B(-2.6, 2.6, BK - .02, BK, CT + .455, CT + .475, '#8d9a90', flat), B(-2.6, 2.6, .52, BK, 0, CT - .04, '#4d6a63', flat), B(-3, 3, -3, BK, 2.55, 2.6, '#8d928a', flat)]), None, 'wall')
    # a window with the rain on it, before it's light
    x0, x1, z0, z1 = -1.22, -.40, 1.22, 2.05; rain = Nodes('rain'); g = rain('NewGeometry').outputs['Position']; q = rain('SeparateXYZ', g); d = rain('TexNoise', rain('CombineXYZ', rain.math('MULTIPLY', q.outputs[0], 34.), 0., rain.math('MULTIPLY', q.outputs[2], 9.)).outputs[0], None, 1., 3.).outputs[0]; rain.put(rain.p.inputs['Emission Color'], rain.mix(rain.ramp(d, .35, .7), C('#20384c'), C('#86a9c4'))); rain.p.inputs['Emission Strength'].default_value = 1.5; R.add(B(x0, x1, BK - .006, BK + .01, z0, z1, '#ffffff'), None, 'pane', [rain.m]); wd = (.5, 0, 0, 0)
    R.add(join([B(x0 - .05, x0, BK - .05, BK, z0 - .05, z1 + .05, '#c9cdc4', wd), B(x1, x1 + .05, BK - .05, BK, z0 - .05, z1 + .05, '#c9cdc4', wd), B(x0, x1, BK - .05, BK, z1, z1 + .05, '#c9cdc4', wd), B(x0 - .08, x1 + .08, BK - .11, BK, z0 - .05, z0, '#c9cdc4', wd), B((x0 + x1) / 2 - .015, (x0 + x1) / 2 + .015, BK - .035, BK, z0, z1, '#c9cdc4', wd), B(x0, x1, BK - .035, BK, 1.63, 1.66, '#c9cdc4', wd)]), None, 'frame')
    get('kitchen_sink', 0, 50); get('kitchen_kettle', .74, .98, CT, 40, 1.0, .9); get('kitchen_knife_block', -.56, .89, CT, 25, 1.0); get('kitchen_mug', .47, 1.03, CT, -30, 1.0); get('sweet_bread', -.93, .95, CT, 20, 1.0); get('decor_plant_pot', -1.05, 1.08, 1.22, 0, .45)
    # the shelf with the ball
    sz, bx = 1.50, .44; R.add(join([B(.30, 1.9, BK - .24, BK, sz - .028, sz, '#6d4a2e', wd), B(.44, .465, BK - .20, BK, sz - .15, sz - .028, '#4b3220', wd), B(1.25, 1.275, BK - .20, BK, sz - .15, sz - .028, '#4b3220', wd)]), None, 'shelf'); R.add(join([ball((0, 0, 0), .108, '#15203a', (.06, 0, 0, 0), 60)] + [ball((-.012 + .026 * math.cos(a), -.1035, .036 + .024 * math.sin(a)), (.0115, .007, .0115), '#020203', flat, 16) for a in (.5, 2.6, 4.7)]), move(.325, BK - .13, sz + .104), 'ball')
    for i, x in enumerate((.62, .76, .90)): R.add(lathe([(0, .0), (0, .032), (.07, .055), (.13, .05), (.20, .022), (.25, .028), (.29, .02), (.30, 0)], ['#e9e4d6'] * 4 + ['#a8221c'] + ['#e9e4d6'] * 2, 40, gl), move(x, BK - .12 + .02 * (i % 2), sz), 'pin')
    get('grocery_cereal', 1.10, BK - .12, sz, 8, .9)
    # the toaster: a piece of toast is stuck in it, and you have a knife
    T = np.array(move(.0, .80, CT + .018)) @ rot('z', -5); M = chrome(.50); body = slab(.345, .215, .205, .34, .035, 96, .05); R.add(body, T, 'toaster', [M]); blk = (.35, 0, 0, 0); cr = (.06, 1, 0, 0)
    R.add(join([slab(.362, .232, .030, .34, .008).at(move(0, 0, -.016)), B(-.118, .118, -.062, -.026, .203, .2062, '#070605', flat), B(-.118, .118, .026, .062, .203, .2062, '#070605', flat), B(-.112, .112, -.058, -.030, .2062, .2066, '#ff5a1c', (.5, 0, .9, 0)), B(-.112, .112, .030, .058, .2062, .2066, '#ff5a1c', (.5, 0, .9, 0)), B(.168, .205, -.016, .016, .115, .137, '#0b0b0c', blk), lathe([(0, .0), (0, .021), (.014, .018), (.016, 0)], '#0b0b0c', 30, blk).at(move(.168, 0, .055) @ rot('y', 90))]), T, 'trim')
    to = slab(.118, .030, .118, .3, .012); to.c[:] = rgb('#8a4f22'); to.m[:] = (.9, 0, 0, 0); R.add(to, T @ move(-.03, -.044, .135) @ rot('y', 11), 'toast', [surface_('crumb', lambda n_, x, y, z: n_.mix(n_.ramp(n_('TexNoise', n_('NewGeometry').outputs['Position'], None, 70., 4.).outputs[0], .35, .65), C('#5d3214'), C('#c48a4a')), .9)])
    cord = [(.17, .87, CT + .03), (.26, .90, CT + .008), (.34, .82, CT + .007), (.47, .84, CT + .007), (.55, 1.0, CT + .007), (.50, 1.14, CT + .05), (.50, 1.165, CT + .16)]; R.add(join([tube(cord, [.0052] * 7, '#0c0c0e', 10, 8, blk), B(.455, .545, BK - .022, BK - .010, CT + .13, CT + .27, '#e6e2d4', gl), B(.478, .522, BK - .055, BK - .02, CT + .145, CT + .185, '#0c0c0e', blk)]), None, 'cord')
    # the tub's water: it comes through the ceiling, and it's nearly there
    wet = Nodes('wet'); wet.p.inputs['Base Color'].default_value = (.02, .025, .03, 1); wet.p.inputs['Roughness'].default_value = .02; wet.p.inputs['Coat Weight'].default_value = 1; c = Clay((-.62, -.30, -.03), (.62, .30, .03), .0045)
    for x, y, q in ((-.30, 0, .17), (-.14, .03, .13), (-.42, .08, .10), (-.16, -.07, .08), (-.02, -.02, .045), (.05, .055, .018), (-.30, -.15, .025), (.10, -.06, .012)): c.egg((x, y, 0), (q, q * .8, .0052), .02)
    R.add(c.skin('#0a0f14', gl), move(-.04, .70, CT + .0005), 'puddle', [wet.m]); dr = lambda x, y, z, q: lathe([(-q, 0), (-q * .7, q * .72), (0, q), (q * .8, q * .62), (q * 2.2, q * .16), (q * 3.2, 0)], '#cfe6f2', 26, (.03, .9, 0, 0)).at(move(x, y, z)); R.add(join([dr(-.33, .72, 1.52, .0085), dr(-.33, .72, 1.19, .0095), dr(-.335, .72, 1.035, .0075)] + [ball((-.33 + q * math.cos(a), .72 + q * math.sin(a) * .8, CT + .012 + .018 * math.sin(a * 2.3) ** 2), .0032, '#cfe6f2', (.03, .9, 0, 0), 10) for a in np.linspace(0, 6.3, 9) for q in (.035,)] + [tube([(-.33 + .030 * math.cos(a), .72 + .026 * math.sin(a), CT + .006) for a in np.linspace(0, 6.3, 20)], [.0022] * 20, '#cfe6f2', 8, 2, (.03, .9, 0, 0))]), None, 'drops')
    # your hands
    skin, m = '#d9a27e', (.46, 0, 0, 0); sc = .98; ld, lw = V3(.62, .62, .05), V3(-.235, .585, CT + .105); L_ = hand(lw, ld, (-.35, .30, .90), True, ((.30, .45, .3), (.26, .42, .3), (.22, .40, .3), (.20, .34, .25)), (.45, .35, .2), .10, sc, skin, m, step=.0015, nails='#ecc3a6')
    tip = (T @ np.array([.055, -.044, .212, 1]))[:3]; u = V3(.42, -.50, .62); u /= np.linalg.norm(u); g = tip + u * .215; rd = V3(-.62, .62, -.18); rw0 = g - rd / np.linalg.norm(rd) * .12 + V3(0, 0, .03); rh = hand(rw0, rd, (.30, .05, .95), False, ((.62, .8, .5), (.58, .8, .5), (.50, .72, .45), (.34, .55, .35)), (.30, .55, .25), .04, sc, skin, m, step=.0015, nails='#ecc3a6'); go = g - hand.grip; rw = rw0 + go
    R.add(join([L_, rh.at(move(*go))]), None, 'you', [skinny()]); kn = [tip - V3(0, 0, .012), tip + u * .02, tip + u * .08, tip + u * .135, tip + u * .15]; R.add(join([tube(kn, [(.002, .006), (.0022, .0095), (.0022, .0100), (.0024, .0085), (.004, .005)], '#dfe4e6', 16, 6, (.10, 1, 0, 0)), tube([tip + u * .15, tip + u * .17, tip + u * .22, tip + u * .275, tip + u * .285], [.0055, .0085, .0095, .0090, .005], '#e6dcc0', 18, 5, (.25, 0, 0, 0))]), None, 'knife')
    def cuff(w_, d_): d_ = d_ / np.linalg.norm(d_); c_ = lathe([(.006, .0300), (.009, .0340), (.005, .0385), (-.045, .0420), (-.110, .0480), (-.118, .0460), (-.118, .040), (-.05, .034), (-.05, 0)], ['#2561b4'] * 2 + ['#2f78d6'] * 2 + ['#2561b4'] + ['#122a4e'] * 3, 120, (.85, 0, 0, 0)); a = np.arctan2(c_.v[:, 1], c_.v[:, 0]); c_.v = c_.v * (1 + .010 * np.sin(a * 30))[:, None] ** V3(1, 1, 0); M_ = np.eye(4); M_[:3, :3] = np.stack([*frame((0, 0, 0), np.cross(d_, V3(0, 0, 1)), d_)[0].T], 1); return c_.at(np.array(move(*w_)) @ M_)
    R.add(join([cuff(lw, ld), cuff(rw, rd)]), None, 'cuffs')
    # behind you
    o = R.add(reaper(), np.array(move(.13, -.62, .02)) @ rot('z', 180), 'death'); o.visible_diffuse = o.visible_shadow = False; R.add(B(-3, 3, -2.9, -2.8, 0, 2.6, '#6d6a5c', flat), None, 'back'); R.add(B(-.40, .66, -2.79, -2.78, 0, 2.15, '#ffc98a', (.5, 0, .55, 0)), None, 'doorway')
    light('AREA', ((x0 + x1) / 2, BK - .10, 1.65), 16, '#8fb8dc', (-.1, .3, 1.0), size=.8); light('AREA', (1.25, .35, 2.3), 15, '#ffc07a', (.15, .85, 1.0), size=.30); light('POINT', (.0, .79, CT + .30), .55, '#ff6a22', shadow_soft_size=.05); light('AREA', (-.5, -.6, 1.9), 2.2, '#9fb4c6', (0, .7, 1.0), size=.8).visible_glossy = False; light('AREA', (.75, -.15, 1.9), 12, '#ffcf9c', (.13, -.62, 1.65), size=.25).visible_glossy = False
    c = camera((0, .02, 1.42), (.0, .84, 1.125), 64, -1.5); c.data.clip_start = .02; c.data.dof.use_dof = True; c.data.dof.focus_distance = .84; c.data.dof.aperture_fstop = 5.6; R.spots('thriller', toaster=(0, .7, 1.03), ball=(.325, BK, sz + .1)); S.render('thriller', k, n)


if __name__ == '__main__': globals()[sys.argv[1]](float(sys.argv[2]) if len(sys.argv) > 2 else .5, int(sys.argv[3]) if len(sys.argv) > 3 else 12)
