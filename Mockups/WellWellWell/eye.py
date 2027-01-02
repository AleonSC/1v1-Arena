"""python eye.py [size .5] [samples 24]: the well through your own eyes, into $WELL_WORK/eye.png (and eye.json), for finish.py

Blender's axes, metres. Your eyes are in the origin of height, the wall you climb is at +y, and the sky is straight up."""
import os, sys, json
HERE = os.path.dirname(os.path.abspath(__file__)); os.environ.setdefault('WATCH_WORK', os.environ.get('WELL_WORK', '/tmp/well'))
sys.path.insert(0, os.path.join(HERE, '../../Art/YouWatchIt/source'))
from figure import *
from mathutils import Vector
import importlib.util
def borrow(name, path):  # two files are called looks.py
    s = importlib.util.spec_from_file_location(name, path); m = importlib.util.module_from_spec(s); s.loader.exec_module(m); return m
HERE = os.path.dirname(os.path.abspath(__file__)); S = borrow('shotgun_looks', os.path.join(HERE, '../../Art/Shotgun/source/looks.py')); camera, light = S.camera, S.light
_w = open(os.path.join(HERE, '../../Art/YouWatchIt/source/looks.py')).read(); exec(_w[_w.index('class Nodes:'):_w.index('def surface')])  # its way to write a shader

R, TOP = .98, 8.2            # the well: how wide, and how far up its mouth is
RIVAL = (.60, .30, 1.62)     # where your rival's feet are
SHUT = .52                   # how far the lid has come


def stones():
    """Courses of rough stones. Some stick out: those you can hold."""
    r = random.Random(7); rs = np.random.RandomState(3); kinds = []
    for i in range(18):
        c = Clay((-.70, -.72, -.70), (.70, .72, .70), .05); q = np.abs(c.P) - np.array([.36, .36, .36]); c.d = np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(-1), 0) - .13
        for _ in range(5): n = rs.normal(size=3); n /= np.linalg.norm(n); c.d = smax(c.d, c.P @ n - rs.uniform(.50, .66), .06)
        kinds.append(mesh(c.skin('#ffffff', bump=lambda p, i=i: .030 * wob(p, 5, i) + .012 * wob(p, 17, i + 50)), [STONE], 'stone'))
    z = -2.2
    while z < TOP:
        h = r.uniform(.13, .21); a = r.uniform(0, 6.3); end = a + 2 * math.pi
        while a < end - .05:
            w = r.uniform(.22, .44); w = end - a if end - a - w < .2 else w; m = a + w / 2; out = r.choice((0, 0, .01, .02, .035)) + (.085 if r.random() < .10 else 0)
            me = r.choice(kinds); put(me, np.array(move(math.cos(m) * (R + .12 - out), math.sin(m) * (R + .12 - out), z + h / 2)) @ rot('z', math.degrees(m) + r.uniform(-3, 3)) @ rot('x', r.uniform(-2.5, 2.5)) @ size(.27, w * (R + .02) * .985, h * .97), 'stone'); a += w
        z += h
    n = 64; a = np.arange(n + 1) / n * 2 * np.pi; V = np.concatenate([np.stack([np.cos(a) * (R + .09), np.sin(a) * (R + .09), a * 0 + q], 1) for q in (-2.4, TOP)]); put(mesh(Part(V, [t for j in range(n) for t in ((j, j + n + 2, j + 1), (j, j + n + 1, j + n + 2))], rgb('#15120f'), (.9, 0, 0, 0)), [material('mortar')]), None, 'mortar')


def rock():
    """Old and wet: every stone a bit different, green where water runs down."""
    n = Nodes('rock'); g = n('NewGeometry').outputs['Position']; own = n('ObjectInfo').outputs['Random']; x, y, z = n('SeparateXYZ', g).outputs
    grain = n('TexNoise', g, None, 26., 6., .62).outputs[0]; big = n('TexNoise', g, None, 3.1, 3.).outputs[0]
    c = n.mix(own, C('#6b6a66'), C('#9a9184')); c = n.mix(n.ramp(grain, .38, .66), n.mix(.5, c, C('#1d1c1e')), c)
    run = n('TexNoise', n('CombineXYZ', n.math('MULTIPLY', x, 7.), n.math('MULTIPLY', y, 7.), n.math('MULTIPLY', z, .7)).outputs[0], None, 1., 4.).outputs[0]; wet = n.ramp(run, .54, .66)
    moss = n.math('MULTIPLY', n.ramp(run, .54, .64), n.ramp(grain, .40, .55)); c = n.mix(n.math('MULTIPLY', moss, .8), c, C('#33482a')); c = n.mix(n.math('MULTIPLY', wet, .45), c, C('#101418'))
    n.put(n.p.inputs['Base Color'], n.mix(n.ramp(big, .3, .7), n.mix(.35, c, C('#141316')), c)); n.put(n.p.inputs['Roughness'], n.mix(wet, (.78, .78, .78), (.26, .26, .26)))
    b = n('Bump'); b.inputs['Strength'].default_value = .8; b.inputs['Distance'].default_value = .012; n.put(b.inputs['Height'], grain); n.L.new(b.outputs[0], n.p.inputs['Normal']); return n.m


def flesh(a='#d9a27e', b='#b9745a', vein=None, rough=.46, ss=.2, name='skin'):
    n = Nodes(name); g = n('NewGeometry').outputs['Position']; c = n('VertexColor', layer_name='Col').outputs[0]; q = n('TexNoise', g, None, 30., 4.).outputs[0]; c = n.mix(n.ramp(q, .35, .7), n.mix(1., c, C(b), 'MULTIPLY') if vein else c, n.mix(1., c, (1., .82, .76), 'MULTIPLY') if not vein else c)
    if vein:
        v = n('TexWave', g, None, 2.2, 14., 3., 1.6); c = n.mix(n.math('MULTIPLY', n.ramp(v.outputs[1], .90, .99), .55), c, C(vein)); d = n('TexNoise', g, None, 7., 4.).outputs[0]; c = n.mix(n.math('MULTIPLY', n.ramp(d, .52, .68), .6), c, C('#6a7268'))
    n.put(n.p.inputs['Base Color'], c); n.p.inputs['Roughness'].default_value = rough; n.p.inputs['Subsurface Weight'].default_value = ss; n.p.inputs['Subsurface Radius'].default_value = (.010, .004, .002); n.p.inputs['Subsurface Scale'].default_value = 1.
    b = n('Bump'); b.inputs['Strength'].default_value = .4; b.inputs['Distance'].default_value = .0012 if not vein else .004; n.put(b.inputs['Height'], n('TexNoise', g, None, 380. if not vein else 60., 4.).outputs[0]); n.L.new(b.outputs[0], n.p.inputs['Normal']); return n.m


def sleeve(w, e, d, col='#2f78d6', cuff='#2561b4'):
    d = d / np.linalg.norm(d); cu = Clay(np.minimum(w, e) - .13, np.maximum(w, e) + .13, .004); cu.cone(w - d * .07, e, .050, .070, 0); cu.cone(w - d * .035, w - d * .07, .043, .045, .006)
    return cu.skin(lambda p: np.where((((p - w) @ d) > -.075)[:, None], rgb(cuff), rgb(col)), (.85, 0, 0, 0), lambda p: wob(p, 24, 5) * .005)


def it():
    """An arm that has one elbow too many. It went past you: you aren't the highest."""
    P = [V3(-.86, .10, -.2), V3(-.80, .34, 1.02), V3(-.52, .66, 1.62), V3(-.50, .30, 2.12), V3(-.02, .18, 1.72)]; c = Clay((-1.05, -.1, .2), (.2, .95, 2.35), .008); W = (.058, .050, .046, .041, .031)
    for i, (a, b) in enumerate(zip(P, P[1:])):
        m = (a + b) / 2; c.cone(a, m, W[i] * 1.02, W[i] * .92, .02); c.cone(m, b, W[i] * .92, W[i + 1] * .86, .02); c.egg(b, (W[i + 1] * 1.22,) * 3, .03)
    d = P[-1] - P[-2]; far = V3(*RIVAL) + V3(-.10, 0, .10) - P[-1]; h = hand(P[-1], far + V3(0, .02, .02), (-.10, .25, 1), True, ((.10, .22, .22), (.02, .26, .25), (-.05, .28, .25), (.06, .20, .22)), (.55, .25, .25), .26, 1.75, '#dfe6e2', (.3, 0, 0, 0), slim=.90, long=1.6, step=.0026, nails='#4a4538')
    return join([c.skin('#dfe6e2', (.3, 0, 0, 0), lambda p: .004 * wob(p, 16, 4)), h])


POSES['climb'] = {**arms((R3(('x', -160), ('y', 24)), R3(('x', -18))), (R3(('x', -118), ('y', -30)), R3(('x', -62)))), 'Hips': R3(('x', 6)), 'Chest': R3(('x', -6), ('z', 8)), 'Head': R3(('x', -6), ('z', 44)), 'ThighL': R3(('x', -18), ('y', -10)), 'CalfL': R3(('x', 40)), 'ThighR': R3(('x', -88), ('y', 22)), 'CalfR': R3(('x', 92)), 'FootL': R3(('x', 20))}
RED = dict(base='Hoodie', coat='#d8322c', legs='#8f2320', hair='#1d1512', skin='#8d5a3e', extra='#f4f4f4')


def mouth():
    """The sky, and somebody who would rather not have you back."""
    n = Nodes('sky'); g = n('NewGeometry').outputs['Position']; d = n('VectorMath', n('VectorMath', g, (.30, -.05, TOP + 2.), operation='SUBTRACT').outputs[0], operation='LENGTH').outputs['Value']
    c = n.mix(n.ramp(d, .1, 1.5), C('#7fa0c4'), C('#16263c')); st = n('TexVoronoi', g, None, 9.).outputs[0]; c = n.mix(n.ramp(st, .055, .03), c, (2., 2.2, 2.4)); cr = n('TexNoise', g, None, 5., 3.).outputs[0]
    c = n.mix(n.ramp(d, .60, .585), c, n.mix(n.ramp(cr, .45, .62), (1.5, 1.46, 1.28), (.80, .82, .82))); n.put(n.p.inputs['Emission Color'], c); n.p.inputs['Emission Strength'].default_value = 1.; n.put(n.p.inputs['Base Color'], (0., 0., 0.))
    put(mesh(B(-4, 4, -4, 4, TOP + 2., TOP + 2.02, '#ffffff'), [n.m]), None, 'sky')
    wood = Nodes('wood'); g = wood('NewGeometry').outputs['Position']; x, y, z = wood('SeparateXYZ', g).outputs; w = wood('TexNoise', wood('CombineXYZ', wood.math('MULTIPLY', x, 2.), wood.math('MULTIPLY', y, 26.), 0.).outputs[0], None, 1., 5.).outputs[0]; wood.put(wood.p.inputs['Base Color'], wood.mix(wood.ramp(w, .3, .7), C('#2b1d14'), C('#7a5a3c'))); wood.put(wood.p.inputs['Roughness'], .7)
    o = []; lx = -1.16 * 2 * (1 - SHUT) ; rr = 1.16
    for i in range(9): y0 = -rr + i * 2 * rr / 9; m = y0 + rr / 9; half = math.sqrt(max(rr * rr - m * m, .02)); o.append(B(lx - half, lx + half, y0 + .006, y0 + 2 * rr / 9 - .006, TOP + .06, TOP + .14, '#ffffff'))
    o += [B(lx - .78, lx - .62, -.95, .95, TOP + .0, TOP + .06, '#ffffff'), B(lx + .62, lx + .78, -.85, .85, TOP + .0, TOP + .06, '#ffffff')]; put(mesh(join(o), [wood.m]), None, 'lid')
    rim = [lathe([(-.02, R + .02), (0, R - .02), (.05, R - .03), (.05, R + .5)], '#55524c', 72, (.9, 0, 0, 0)).at(move(0, 0, TOP))]; put(mesh(join(rim), [material('rim')]), None, 'rim')
    k = Clay((-1.5, -.8, TOP + .1), (1.0, .9, TOP + 1.5), .025); hx = lx + 1.30; k.egg((hx - .02, .10, TOP + .62), (.13, .12, .16), 0); k.cone((hx - .20, .08, TOP + .48), (hx - .75, .05, TOP + .55), .17, .24, .08); k.egg((hx - .10, .09, TOP + .55), (.16, .17, .16), .06)
    for s_ in (-1, 1): k.cone((hx - .32, .08 + s_ * .17, TOP + .46), (hx - .02, .08 + s_ * .42, TOP + .36), .07, .055, .05); k.cone((hx - .02, .08 + s_ * .42, TOP + .36), (hx + .22, .08 + s_ * .34, TOP + .17), .055, .035, .03)
    put(mesh(k.skin('#050507', (.95, 0, 0, 0)), [material('dark')]), None, 'somebody')


def main(k=.5, n=24):
    global STONE
    new(); s = bpy.context.scene; b = s.world.node_tree.nodes['Background']; b.inputs[0].default_value = (0, 0, 0, 1); b.inputs[1].default_value = 0; STONE = rock(); ALL = [material('all'), material('glass')]; add = lambda p, m=None, name='o', mats=None: put(mesh(p, mats or ALL, name), m, name)
    stones(); mouth(); add(it(), None, 'it', [flesh(b='#eceee6', vein='#5d7076', rough=.24, ss=.15, name='its')])
    add(human(RED, 'climb'), np.array(move(*RIVAL)) @ rot('z', 74), 'rival')
    # your hands, each on a stone that sticks out
    skin, m, o = '#d9a27e', (.46, 0, 0, 0), []; lw, rw = V3(-.27, .53, .62), V3(.20, .55, .80); ledge = mesh(Clay((-.2, -.2, -.2), (.2, .2, .2), .01).egg((0, 0, 0), (.17, .17, .060), 0).skin('#ffffff', bump=lambda p: .010 * wob(p, 22, 9)), [STONE], 'hold')
    for w, tilt in ((lw, 6), (rw, -8)): put(ledge, np.array(move(w[0], w[1] + .215, w[2] + .135)) @ rot('y', tilt), 'hold')
    ld, rd = V3(.16, .22, .96), V3(-.20, .22, .95); grip = ((.20, .62, .55), (.16, .64, .55), (.14, .64, .55), (.16, .58, .50))
    o += [hand(lw, ld, (-.05, -.96, .22), True, grip, (.55, .15, .35), .14, 1.36, skin, m, step=.0017, nails='#ecc3a6'), hand(rw, rd, (.05, -.96, .22), False, grip, (.55, .15, .35), .14, 1.36, skin, m, step=.0017, nails='#ecc3a6')]
    add(join(o), None, 'you', [flesh()]); wool = Nodes('wool'); wool.put(wool.p.inputs['Base Color'], wool('VertexColor', layer_name='Col').outputs[0]); wool.p.inputs['Roughness'].default_value = .9; 0
    add(join([sleeve(lw, lw + V3(-.10, -.16, -.62), ld), sleeve(rw, rw + V3(.11, -.18, -.74), rd)]), None, 'sleeves', [wool.m])
    # grit that comes down from your rival's feet
    r = random.Random(5); add(join([ball((0, 0, 0), (q, q * .8, q * .7), '#8d877c', (.8, 0, 0, 0), 9).at(np.array(move(.36 + r.gauss(0, .10), .42 + r.gauss(0, .10), 1.3 + 1.3 * r.random())) @ rot('x', r.uniform(0, 180)) @ rot('z', r.uniform(0, 180))) for q in [r.choice((.005, .007, .010, .016)) for _ in range(34)]]), None, 'grit')
    light('AREA', (.45, -.1, TOP + 1.6), 620, '#a9c8ff', (.15, .1, 0), size=1.1); light('SPOT', (.20, .02, -.16), 30, '#ffc98a', (-.10, .62, 1.75), spot_size=1.45, spot_blend=.9, shadow_soft_size=.03); light('SPOT', (-.55, -.45, 2.6), 26, '#bcd2ff', (.55, .35, 2.1), spot_size=.9, spot_blend=.8, shadow_soft_size=.1); light('AREA', (.0, -.55, 1.2), 1.6, '#6f93c8', (0, .6, 1.6), size=.7)
    camera((.0, -.06, .0), (.02, -.06 + math.cos(math.radians(71)), math.sin(math.radians(71))), 88, 2).data.clip_start = .02
    from bpy_extras.object_utils import world_to_camera_view as wc; bpy.context.view_layer.update(); q = {}
    for a, p in dict(moon=(.45, 0, TOP), rival=(.5, .36, 3.9), ankle=RIVAL, lh=lw, rh=rw).items(): v = wc(s, s.camera, Vector(p)); q[a] = [round(v.x * 1920), round((1 - v.y) * 1080)]
    json.dump(q, open(os.path.join(OUT, 'eye.json'), 'w')); print(q, flush=True); S.render('eye', k, n)


if __name__ == '__main__': main(float(sys.argv[1]) if len(sys.argv) > 1 else .5, int(sys.argv[2]) if len(sys.argv) > 2 else 24)
