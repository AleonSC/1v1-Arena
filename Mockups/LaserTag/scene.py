"""One moment of laser tag, that looks.py dresses in four ways.

You are blue and have just hit the red player, who is firing back past your left ear. Each look has the same places
for its cover, its people and its two beams; what they are made of is its own. looks.py finishes the pictures.
Blender's axes: you stand at the origin and look along +y.
"""
import math, os, random, sys
HERE = os.path.dirname(os.path.abspath(__file__))
os.environ.setdefault('HEIST_WORK', '/tmp/lasertag')
sys.path.insert(0, os.path.join(HERE, '..', '..', 'Art', 'Heist'))
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix
from PIL import Image, ImageDraw, ImageFilter
import kit
from kit import Model, at, turn, move
import people

V = Vector
BLUE, RED = '#2a8bff', '#ff2a3c'
MAT = {}  # name: dict(image, tile, emit, rough, metal, coat)
EYE = V((0, 0, 1.6))


def material(name, image=None, tile=1.0, emit=0.0, rough=0.5, metal=0.0, coat=0.0, pixels=False, both=True):
    MAT[name] = dict(image=image, emit=emit, rough=rough, metal=metal, coat=coat, pixels=pixels)
    kit.MATERIALS[name] = (name, tile, 0, 0)


def lin(c):
    c = np.asarray(c, float)
    return np.where(c < .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)


def shader(name):
    d = MAT[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    t = m.node_tree
    p = t.nodes['Principled BSDF']
    vc = t.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'
    out = vc.outputs[0]
    if d['image'] is not None:
        w, h = d['image'].size
        im = bpy.data.images.new(name, w, h, alpha=False)
        a = np.ones((h, w, 4), np.float32); a[..., :3] = np.asarray(d['image'].convert('RGB'), np.float32)[::-1] / 255
        im.pixels.foreach_set(a.ravel())
        tx = t.nodes.new('ShaderNodeTexImage'); tx.image = im
        if d['pixels']: tx.interpolation = 'Closest'
        mx = t.nodes.new('ShaderNodeVectorMath'); mx.operation = 'MULTIPLY'
        t.links.new(tx.outputs[0], mx.inputs[0]); t.links.new(out, mx.inputs[1])
        out = mx.outputs[0]
    t.links.new(out, p.inputs['Base Color'])
    p.inputs['Roughness'].default_value = d['rough']; p.inputs['Metallic'].default_value = d['metal']; p.inputs['Coat Weight'].default_value = d['coat']
    p.inputs['Coat Roughness'].default_value = 0.06
    if d['emit']:
        t.links.new(out, p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value = d['emit']
    return m


def put(model, flat=False):
    """Into the scene, one object for each part and material."""
    made = []
    for (part, mat), b in sorted(model.bins.items()):
        me = bpy.data.meshes.new(part + mat)
        me.from_pydata(b['v'], [], b['f'])
        uv = me.uv_layers.new(name='uv'); uv.data.foreach_set('uv', np.array(b['uv'], np.float32).ravel())
        c = np.array(b['c'], np.float32); c[:, :3] = lin(c[:, :3]); c[:, 3] = 1
        at_ = me.color_attributes.new('Col', 'FLOAT_COLOR', 'CORNER'); at_.data.foreach_set('color', c.ravel())
        me.polygons.foreach_set('use_smooth', [False if flat or mat == 'Pane' else s for s in b['s']])
        sharp = b['e']
        for e in me.edges: e.use_edge_sharp = tuple(sorted(e.vertices)) in sharp
        if mat not in bpy.data.materials: shader(mat)
        me.materials.append(bpy.data.materials[mat])
        ob = bpy.data.objects.new(part + '_' + mat, me)
        bpy.context.scene.collection.objects.link(ob)
        made.append(ob)
    return made


# ---- people and what they carry

def phaser(m, c, style):
    """The gun. The hand's grip runs up through the origin; it points along -y. c: colours body, trim, glow."""
    body, trim, glow = c
    if style != 'vector': m.box((0, 0.012, -0.055), (0.034, 0.046, 0.12), 'Gun', trim, 0.008, rot=(-12, 0, 0))
    if style == 'vector':  # as few lines as will do
        m.box((0, -0.03, 0.045), (0.07, 0.24, 0.08), 'Gun', body); m.box((0, 0.0, 0.1), (0.03, 0.14, 0.03), 'Gun', trim)
        m.box((0, 0.03, -0.055), (0.04, 0.05, 0.12), 'Gun', trim); m.cyl((0, -0.25, 0.05), 0.024, 0.2, 'Gun', body, rot=(90, 0, 0), seg=6, smooth=20)
        for y in (-.2, -.26, -.32): m.cyl((0, y, 0.05), 0.045, 0.012, 'Gun', glow, rot=(90, 0, 0), seg=8, smooth=20)
        return
    if style == 'disco':  # a ray gun: fins, a bulb and a ring
        m.lathe([(0.0, .13), (0.03, .125), (0.055, .07), (0.062, 0.0), (0.05, -.07), (0.034, -.12), (0.026, -.2), (0.026, -.26), (0, -.26)][::-1], 'Gun', body, (0, -0.06, 0.055), rot=(90, 0, 0), seg=36)
        for y in (-0.2, -0.235, -0.27): m.ring((0, y, 0.055), 0.036, 0.007, 'Chrome', '#ffffff', rot=(90, 0, 0))
        m.ring((0, -0.05, 0.055), 0.063, 0.006, 'Chrome', '#ffffff', rot=(90, 0, 0), seg=40)
        m.slab([(-0.10, 0), (0.09, 0), (0.12, 0.05), (0.03, 0.042)], 0.008, 'Gun', trim, at((-0.004, -0.02, 0.105), (90, 0, 90)), 0.002)
        for s in (-1, 1): m.slab([(-0.05, 0), (0.09, 0), (0.13, 0.045), (0.05, 0.035)], 0.008, 'Gun', trim, at((s * 0.05, -0.02, 0.06 - .004), (0, 0 if s > 0 else 180, 90 if s < 0 else -90)) @ kit.scale(1, 1 , 1), 0.002)
        m.ball((0, -0.345, 0.055), 0.028, 'Beam', glow)
        m.ring((0, 0.03, 0.055), 0.056, 0.007, 'Chrome', '#ffffff', rot=(90, 0, 0), seg=40)
        for i in range(4): m.ball((0, -0.075 + i * .034, 0.1175 - .002 * i), 0.009, 'Lamp', glow, seg=12)
    else:
        m.box((0, -0.05, 0.045), (0.056, 0.27, 0.075), 'Gun', body, 0.014, 3)
        m.box((0, 0.02, 0.092), (0.04, 0.16, 0.03), 'Gun', trim, 0.008)
        m.box((0, -0.13, 0.0), (0.04, 0.09, 0.03), 'Gun', trim, 0.008)
        m.cyl((0, -0.255, 0.05), 0.026, 0.16, 'Gun', trim, rot=(90, 0, 0), seg=20)
        for i in range(4): m.ring((0, -0.2 - i * 0.034, 0.05), 0.031, 0.0065, 'Lamp', glow, rot=(90, 0, 0), seg=24, sides=6)
        m.cyl((0, -0.345, 0.05), 0.034, 0.03, 'Gun', body, r2=0.03, rot=(90, 0, 0), seg=20)
        m.cyl((0, -0.362, 0.05), 0.02, 0.012, 'Beam', glow, rot=(90, 0, 0), seg=16)
        for s in (-1, 1):
            m.box((s * 0.0285, -0.05, 0.055), (0.004, 0.19, 0.014), 'Lamp', glow)
            for i in range(3): m.box((s * 0.0285, 0.03 - i * 0.022, 0.03), (0.004, 0.012, 0.012), 'Gun', trim)
        for i in range(5): m.box((0, 0.075 - i * 0.026, 0.1085), (0.024, 0.016, 0.004), 'Lamp', glow if i < 4 else '#222222')
        m.box((0, -0.16, 0.093), (0.008, 0.02, 0.022), 'Gun', trim)
    m.ring((0, -0.045, -0.012), 0.024, 0.005, 'Gun', trim, rot=(0, 90, 0), seg=18, sides=6)


MUZZLE = V((0, -0.375, 0.05))


def coil(m, a, b, sag, turns, r, col):
    pts = []
    for i in range(turns * 10 + 1):
        t = i / (turns * 10)
        p = a.lerp(b, t) + V((0, 0, -sag * 4 * t * (1 - t)))
        g = t * turns * 2 * math.pi
        pts.append(p + V((math.cos(g) * r, 0, math.sin(g) * r)))
    m.tube(pts, r * 0.32, 'Gun', col, seg=6)


def hand(m, skin, sleeve=None):
    h = people.HandPistol()
    for (p, mat), b in h.bins.items():
        if mat == 'Skin' or sleeve:
            o = m.bins.setdefault((m.part, 'Skin' if mat == 'Skin' else 'Cloth'), dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[]))
            n = len(o['v']); col = kit.rgb(skin if mat == 'Skin' else sleeve)
            o['v'] += [tuple(m.place @ V(v)) for v in b['v']]; o['f'] += [[i + n for i in f] for f in b['f']]; o['uv'] += b['uv']
            o['c'] += [(*col, 1)] * len(b['c']); o['s'] += b['s']; o['e'] |= {(x + n, y + n) for x, y in b['e']}


def head(m, o):
    S = o['skin']; D = kit.shade(S, .62)
    m.blob([((0, 0.012, 0.012), (0.083, 0.098, 0.106)), ((0, -0.02, -0.056), (0.066, 0.068, 0.056)), ((0, -0.05, -0.095), (0.032, 0.03, 0.022)), ((0, 0.018, -0.07), (0, 0.03, -0.2), 0.05, 0.056), ((0, -0.088, 0.010), (0, -0.112, -0.022), 0.0095, 0.0145),
            ((-0.036, -0.072, 0.027), (0.032, 0.022, 0.0125)), ((0.036, -0.072, 0.027), (0.032, 0.022, 0.0125)), ((-0.047, -0.052, -0.022), (0.024, 0.026, 0.02)), ((0.047, -0.052, -0.022), (0.024, 0.026, 0.02)), ((-0.084, 0.014, -0.004), (0.011, 0.022, 0.032)), ((0.084, 0.014, -0.004), (0.011, 0.022, 0.032))], 'Skin', S, 0.0078, 3, o['poly'] and 260)
    for s in (-1, 1):
        m.ball((s * 0.034, -0.078, 0.004), (0.0165, 0.0115, 0.0095), 'Skin', '#f4efe6', seg=14)
        m.ball((s * 0.032, -0.088, 0.004), (0.0065, 0.004, 0.0072), 'Hair', '#120c08', seg=10)
        m.tube([(s * 0.012, -0.096, 0.020), (s * 0.034, -0.0965, 0.030), (s * 0.058, -0.076, 0.024)], [0.005, 0.0065, 0.003], 'Hair', o['hair'], seg=6, smooth_path=4)
    m.box((0, -0.0855, -0.062), (0.05, 0.012, 0.014), 'Skin', '#fbf7ee', 0.004)  # teeth: this is fun
    m.tube([(-0.03, -0.079, -0.056), (0, -0.092, -0.074), (0.03, -0.079, -0.056)], 0.004, 'Skin', D, seg=6, smooth_path=3)
    H = o['hair']
    if o['head'] == 'afro':
        m.blob([((0, 0.05, 0.085), (0.175, 0.16, 0.165)), ((-0.11, 0.05, 0.02), (0.08, 0.1, 0.1)), ((0.11, 0.05, 0.02), (0.08, 0.1, 0.1))], 'Hair', H, 0.012, 2, 6000, rough=0.03)
        m.ring((0, 0.008, 0.055), 0.098, 0.013, 'Cloth', '#ffb300', rot=(-8, 0, 0), sides=8)
    else:
        m.blob([((0, 0.036, 0.03), (0.0915, 0.09, 0.09)), ((0, 0.012, 0.055), (0.0865, 0.092, 0.078)), ((-0.03, -0.058, 0.086), (0.045, 0.03, 0.022)), ((0.03, -0.055, 0.088), (0.045, 0.03, 0.022)), ((0, 0.06, -0.05), (0.078, 0.06, 0.09)), ((-0.081, 0.006, 0.01), (0.012, 0.026, 0.055)), ((0.081, 0.006, 0.01), (0.012, 0.026, 0.055))], 'Hair', H, 0.0075, 3, 200 if o['poly'] else 2200, rough=0.008)
        # The headset: a band over the top, a lamp on each ear.
        m.ring((0, 0.012, 0.0), 0.108, 0.011, 'Gun', o['gear'], rot=(90, 0, 0), arc=180, seg=40)
        for s in (-1, 1):
            m.cyl((s * 0.105, 0.012, 0.0), 0.034, 0.03, 'Gun', o['gear'], rot=(0, 90, 0), seg=20, bevel=.004)
            m.cyl((s * 0.122, 0.012, 0.0), 0.02, 0.01, 'Lamp', RED, rot=(0, 90, 0), seg=16)
        m.box((0, -0.095, 0.062), (0.075, 0.02, 0.024), 'Gun', o['gear'], 0.006); m.box((0, -0.107, 0.062), (0.056, 0.004, 0.012), 'Lamp', RED)


AT = V((0.62, 3.65, 0))  # the red player's spot
LOOK = V((.56, 3.4, 1.33))  # you look at their vest
YAW = Matrix.Rotation(math.atan2(-LOOK.x, LOOK.y), 4, 'Z')


def rival(o):
    """The red player, mid-lunge out of cover."""
    m = Model('Rival'); m.part = 'Rival'
    P = o['poly']; f = lambda n, low: low if P else n
    up = 0.085 if o['skates'] else 0
    base = move(*(AT + V((0, 0, up)))); m.place = base
    J = lambda *a: V(a)
    hip, belly, chest, neck = J(0.02, 0, .84), J(-.02, -.01, 1.02), J(-.08, -.04, 1.26), J(-.105, -.05, 1.43)
    sR, sL = J(-.275, -.09, 1.37), J(.105, -.0, 1.37)
    eR, eL = J(-.40, -.30, 1.22), J(.19, -.27, 1.17)
    gun = J(-.235, -.62, 1.37)
    legs = [(J(-.08, 0, .84), J(-.27, -.20, .50), J(-.40, .02, .09), -1), (J(.11, 0, .84), J(.33, -.12, .47), J(.52, .16, .09), 1)]
    C, T = o['shirt'], o['legs']
    m.blob([(hip, (0.15, 0.11, 0.11))] + [((h.x, .03, .8), (.085, .085, .09)) for h, *_ in legs], 'Cloth', T, .0135, 4, f(1500, 60))
    for h, k, a, s in legs:
        flare = o['flare']
        m.blob([(h + J(0, 0, .0), k, .092, .068), (k, a + J(0, 0, .12), .068, .052 + flare * .6), (a + J(0, 0, .12), a + J(0, 0, .03), .052 + flare * .6, .056 + flare)], 'Cloth', T, .0125, 4, f(2200, 90))
        z = J(0, 0, -.045)
        toe = J(s * .10, -.16, 0) if s < 0 else J(.13, -.13, 0)
        m.blob([(a + J(0, 0, -.0), a + toe * .4 + z * .6, .05, .046), (a + toe * .4 + z * .8, a + toe + z, .046, .04), (a + J(0, 0, .05), a, .05, .05)], 'Shoe', o['shoes'], .009, 3, f(1500, 70))
        q = Matrix.Translation(a + toe * .42) @ turn(z=math.degrees(math.atan2(toe.x, -toe.y)))
        keep = m.place; m.place = base @ q
        m.box((0, 0, -.077), (.088, .27, .022), 'Shoe', '#f6f2e6', .008)
        m.box((0, -.09, -.022), (.05, .05, .012), 'Shoe', '#f6f2e6', .004)
        if up:
            m.box((0, 0, -.095), (.05, .24, .014), 'Chrome', '#ffffff', .003)
            for y in (-.09, .09):
                for x in (-.045, .045): m.cyl((x, y, -.128), .037, .036, 'Wheel', '#ffcf3a', rot=(0, 90, 0), seg=20, bevel=.006)
            m.cyl((0, -.14, -.095), .02, .04, 'Wheel', RED, rot=(35, 0, 0), seg=14)
        m.place = keep
    m.blob([(hip + J(0, 0, .06), (.14, .105, .1)), (belly, (.135, .1, .13)), (chest, (.168, .115, .15)), (chest + J(0, 0, .09), (.17, .095, .07)), (neck - J(0, 0, .08), neck, .085, .058)], 'Cloth', C, .013, 4, f(3000, 110))
    for s, e, w in ((sR, eR, gun + J(-.02, .16, -.04)), (sL, eL, gun + J(.045, .07, -.06))):
        cut = 1.0 if o['long'] else .62
        m.blob([(s, s.lerp(e, cut), .068, .056 if not o['long'] else .05)] + ([(e, w, .05, .042 + o['flare'] * .5)] if o['long'] else []), 'Cloth', C, .011, 4, f(1800, 60))
        m.blob([(s.lerp(e, .5), e, .046, .042), (e, w, .042, .031)], 'Skin', o['skin'], .01, 3, f(1200, 60))
    # The vest: a shell over the chest, a target that lights up, one more on each shoulder.
    G, E = o['gear'], o['trim']
    m.blob([(chest + J(0, -.0, .0), (.186, .138, .15)), (belly + J(0, 0, .05), (.158, .125, .12)), (chest + J(0, 0, .09), (.155, .118, .075))], 'Gun', G, .012, 5, f(2600, 90))
    keep = m.place
    m.place = keep @ Matrix.Translation(chest + J(0, -.135, .01)) @ turn(x=4, z=-4)
    m.box((0, 0, -.0), (.21, .035, .2), 'Gun', E, .014, 3)
    m.cyl((0, -.018, .02), .066, .02, 'Gun', G, rot=(90, 0, 0), seg=32)
    m.cyl((0, -.026, .02), .052, .014, 'Hit', RED, rot=(90, 0, 0), seg=32)
    m.ring((0, -.026, .02), .066, .006, 'Lamp', '#ffffff', rot=(90, 0, 0), seg=36, sides=6)
    for i in range(5): m.box((-.06 + i * .03, -.019, -.073), (.018, .006, .014), 'Lamp', RED)
    m.place = keep
    for q, s in ((sR, -1), (sL, 1)):
        m.blob([(q + J(s * -.02, 0, .045), (.085, .08, .038), (0, s * 22, 0))], 'Gun', E, .009, 3, f(900, 40))
        m.cyl(q + J(s * .012, -.02, .078), .028, .024, 'Lamp', RED, seg=18, rot=(20, s * 24, 0))
    coil(m, gun + J(0, .03, -.11), belly + J(.03, -.11, .02), .10, 13, .013, o['gear'])
    m.place = keep @ Matrix.Translation(J(-.135, -.095, 1.585)) @ turn(x=6, y=-7, z=-6) @ kit.scale(1.12)
    head(m, o)
    aim = V((-1.05, .3, 1.62)) - (AT + gun + J(0, 0, up))
    m.place = keep @ Matrix.Translation(gun) @ aim.to_track_quat('-Y', 'Z').to_matrix().to_4x4() @ kit.scale(1.05)
    phaser(m, o['gun'], o['style'])
    hand(m, o['skin']) if not P else m.ball((0, .02, -.04), (.04, .045, .055), 'Skin', o['skin'], seg=8)
    muzzle = m.place @ MUZZLE
    # The other hand, under the barrel.
    m.blob([((.045, .0, -.05), (.03, -.10, -.045), .032, .03)] + [((.03, -.06 - i * .02, -.04), (-.03, -.055 - i * .02, -.022), .012, .011) for i in range(4)], 'Skin', o['skin'], .006, 3, f(1500, 50))
    m.place = Matrix.Identity(4)
    hit = base @ (chest + J(0, -.175, .035))
    return m, muzzle, hit


def mine(o, hit):
    """Your own gun, bottom right, and the hand on it."""
    m = Model('Mine'); m.part = 'Mine'
    grip = EYE + YAW @ V((.25, .50, -.30))
    aim = hit - grip
    m.place = Matrix.Translation(grip) @ aim.to_track_quat('-Y', 'Z').to_matrix().to_4x4() @ turn(y=-6) @ kit.scale(.92)
    phaser(m, o['mygun'], o['style'])
    if o['style'] != 'vector': hand(m, o['myskin'], o['mysleeve'])
    muzzle = m.place @ MUZZLE
    m.place = Matrix.Identity(4)
    return m, muzzle


def beam(a, b, col, r):
    m = Model('Beam'); m.part = 'Beam'
    m.tube([a, b], r, 'Beam', col, seg=8)
    return m


def lamp(kind, p, col, watt, size=.2, to=None, spot=60, blend=.5):
    l = bpy.data.lights.new('l', kind); l.color = tuple(lin(kit.rgb(col))); l.energy = watt
    if kind == 'AREA': l.size = size if not isinstance(size, tuple) else size[0]
    elif kind != 'SUN': l.shadow_soft_size = size
    if isinstance(size, tuple): l.shape = 'RECTANGLE'; l.size_y = size[1]
    if kind == 'SPOT': l.spot_size, l.spot_blend = math.radians(spot), blend
    o = bpy.data.objects.new('l', l); o.location = p
    if to is not None: o.rotation_euler = (V(to) - V(p)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)
    return o


def world(col, strength=1.0):
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True
    b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (*lin(kit.rgb(col)), 1); b.inputs[1].default_value = strength


def fog(density, col='#ffffff', bias=.35):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 7, 2)); o = bpy.context.object; o.scale = (13.8, 19, 4.2)
    m = bpy.data.materials.new('fog'); m.use_nodes = True; t = m.node_tree; t.nodes.clear()
    v = t.nodes.new('ShaderNodeVolumeScatter'); v.inputs['Density'].default_value = density; v.inputs['Color'].default_value = (*lin(kit.rgb(col)), 1); v.inputs['Anisotropy'].default_value = bias
    out = t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(v.outputs[0], out.inputs['Volume']); o.data.materials.append(m)


def room(m, floor, wall, ceil, back='Back', w=6.5, d=16, h=4.2):
    m.quad([(-w, -3, 0), (w, -3, 0), (w, d, 0), (-w, d, 0)], floor, '#ffffff')
    m.quad([(-w, d, 0), (w, d, 0), (w, d, h), (-w, d, h)], back, '#ffffff', uv=(0, 0, 1, 1))
    m.quad([(-w, -3, 0), (-w, d, 0), (-w, d, h), (-w, -3, h)], wall, '#ffffff', uv=(0, 0, 1.46, 1))
    m.quad([(w, d, 0), (w, -3, 0), (w, -3, h), (w, d, h)], wall, '#ffffff', uv=(0, 0, 1.46, 1))
    m.quad([(-w, d, h), (w, d, h), (w, -3, h), (-w, -3, h)], ceil, '#ffffff')


def panel(m, c, w, h, mat, edge, turned=0, t=.12, holes=(), slant=0, uv=None):
    """A piece of cover: a board with a lit or taped edge. holes: (x, z, r) round windows, cut for real."""
    out = [(-w / 2, 0), (w / 2, 0), (w / 2, h - max(0, slant)), (w / 2 - min(.25, w / 4), h - max(0, slant)), (-w / 2 + min(.25, w / 4), h + min(0, slant)), (-w / 2, h + min(0, slant) - .25)]
    bm = bmesh.new(); f = bm.faces.new([bm.verts.new((x, z, 0)) for x, z in out])
    r = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, 0, t), verts=[v for v in r['geom'] if isinstance(v, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new('p'); bm.to_mesh(me); bm.free(); ob = kit.temp(me)
    for x, z, rr in holes:
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=rr, depth=1, location=(x, z, 0)); k = bpy.context.object
        b = ob.modifiers.new('b', 'BOOLEAN'); b.operation = 'DIFFERENCE'; b.object = k; b.solver = 'EXACT'; me2 = None
        bpy.context.view_layer.update(); new = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get())); ob.modifiers.clear(); ob.data = new; bpy.data.objects.remove(k)
    me = ob.data; bpy.data.objects.remove(ob)
    M = Matrix.Translation(c) @ turn(z=turned) @ Matrix.Translation((0, t / 2, 0)) @ turn(x=90)
    m.add_mesh(me, mat, '#ffffff', M, smooth=30)
    if edge:
        k = .022
        pts = [V((x, z, t + .004)) for x, z in out]
        for a, b in zip(pts, pts[1:] + pts[:1]):
            m.tube([a, b], k, 'Edge', edge, seg=6, m=M)
        keep = m.place; m.place = keep @ M
        for x, z, rr in holes: m.ring((x, z, t + .004), rr, k, 'Edge', edge, seg=40, sides=6)
        m.place = keep


def camera(look, lens=20.5):
    s = bpy.context.scene
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(c); s.camera = c
    c.location = EYE; c.rotation_euler = (LOOK - EYE).to_track_quat('-Z', 'Y').to_euler(); c.data.lens = lens; c.data.sensor_width = 36; c.data.clip_start = .02
    return c


def shoot(path, size, samples, exposure=0, bounces=5):
    s = bpy.context.scene
    s.render.engine = 'CYCLES'; s.cycles.samples = samples; s.cycles.use_denoising = samples > 8; s.cycles.max_bounces = bounces; s.cycles.volume_bounces = 0
    s.cycles.sample_clamp_indirect = 4; s.cycles.use_adaptive_sampling = True; s.cycles.adaptive_threshold = .02; s.cycles.caustics_reflective = False
    s.render.resolution_x, s.render.resolution_y = size
    s.view_settings.view_transform = 'Raw'
    s.render.image_settings.file_format = 'OPEN_EXR'; s.render.image_settings.color_depth = '32'; s.render.filepath = path
    bpy.ops.render.render(write_still=True)
