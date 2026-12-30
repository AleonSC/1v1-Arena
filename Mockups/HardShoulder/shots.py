"""python shots.py <look> <moment> [size .4] [samples 24]: renders into $WORK, and writes where things are on the screen.
looks: summer rain cover titles; moments: drive attack climb stop"""
import sys, json, time
from kit import *
import kit, cast, truck, road
from truck import EYE, WHEEL, TILT, RIM
from bpy_extras.object_utils import world_to_camera_view
W, H = 1920, 1080

SKY = {  # horizon by the sun, horizon away from it, higher up, straight up, sun's colour, cloud colour lit / dark, strength
    'summer': dict(sun=(24, 11), power=7.5, col='#ffae62', near='#ffc078', far='#b9a79a', mid='#79a6b8', top='#2a6486', lit='#ffdcae', dark='#8f7672', s=1.15, disc=60, haze=640, exp=.35),
    'cover': dict(sun=(18, 9), power=8, col='#ff7a48', near='#ff6a2c', far='#c2387a', mid='#7a2a8e', top='#1b1450', lit='#ff9a4a', dark='#5a1f6a', s=1.0, disc=90, haze=560, exp=.35),
    'rain': dict(sun=(200, 40), power=.12, col='#8fb4ff', near='#17323a', far='#1b2030', mid='#0b1420', top='#05080f', lit='#27424a', dark='#070b12', s=.8, disc=0, haze=300, exp=.75)}

def direction(az, el): a, e = math.radians(az), math.radians(el); return Vector((math.sin(a) * math.cos(e), math.cos(a) * math.cos(e), math.sin(e)))

def sky(k):
    s = bpy.context.scene; c = SKY[k]; N, L = s.world.node_tree.nodes, s.world.node_tree.links; g = node(N, L, 'ShaderNodeTexCoord').outputs['Generated']; d = direction(*c['sun']); x = node(N, L, 'ShaderNodeSeparateXYZ', {0: g})
    def M(op, a, b=0.0): return node(N, L, 'ShaderNodeMath', {0: a, 1: b}, operation=op).outputs[0]
    def mix(f, a, b, mode='MIX'): return node(N, L, 'ShaderNodeMix', {0: f, 6: a if isinstance(a, bpy.types.NodeSocket) else (*lin(a), 1), 7: b if isinstance(b, bpy.types.NodeSocket) else (*lin(b), 1)}, data_type='RGBA', blend_type=mode).outputs[2]
    dot = node(N, L, 'ShaderNodeVectorMath', {0: g, 1: d}, operation='DOT_PRODUCT').outputs['Value']; near = node(N, L, 'ShaderNodeMapRange', {0: dot, 1: -.2, 2: 1, 3: 0, 4: 1}, interpolation_type='SMOOTHSTEP').outputs[0]; z = M('MAXIMUM', x.outputs[2], 0.0)
    base = mix(near, c['far'], c['near']); a = mix(node(N, L, 'ShaderNodeMapRange', {0: z, 1: .02, 2: .34}, interpolation_type='SMOOTHSTEP').outputs[0], base, c['mid']); a = mix(node(N, L, 'ShaderNodeMapRange', {0: z, 1: .25, 2: .9}).outputs[0], a, c['top'])
    pr = node(N, L, 'ShaderNodeCombineXYZ', {0: M('DIVIDE', x.outputs[0], M('ADD', z, .12)), 1: M('DIVIDE', x.outputs[1], M('ADD', z, .12)), 2: 0}); n = node(N, L, 'ShaderNodeTexNoise', {'Vector': pr.outputs[0], 'Scale': .85, 'Detail': 9, 'Roughness': .6, 'Distortion': .5}).outputs[0]; cl = node(N, L, 'ShaderNodeMapRange', {0: n, 1: .5, 2: .68}, interpolation_type='SMOOTHSTEP').outputs[0]; ed = node(N, L, 'ShaderNodeMapRange', {0: n, 1: .52, 2: .8}).outputs[0]; cl = M('MULTIPLY', cl, node(N, L, 'ShaderNodeMapRange', {0: z, 1: .015, 2: .14}).outputs[0]); a = mix(M('MULTIPLY', cl, .85), a, mix(ed, c['lit'], c['dark']))
    if c['disc']: gl = M('POWER', M('MAXIMUM', dot, 0.0), 260.0); a = mix(1.0, a, mix(M('MULTIPLY', gl, 1.0), '#000000', c['col']), 'ADD'); disc = node(N, L, 'ShaderNodeMapRange', {0: dot, 1: math.cos(math.radians(1.5)), 2: math.cos(math.radians(1.25)), 3: 0, 4: c['disc']}).outputs[0]; a = node(N, L, 'ShaderNodeVectorMath', {0: a, 1: node(N, L, 'ShaderNodeVectorMath', {0: lin(c['col']), 'Scale': disc}, operation='SCALE').outputs[0]}, operation='ADD').outputs[0]
    b = N['Background']; L.new(a, b.inputs[0]); b.inputs[1].default_value = c['s']; lamp('SUN', d * 50, c['power'], c['col'], (0, 0, 0), angle=.012); s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = c['exp']; return d

def haze(k):
    """Far things fade into the sky's colour, in the mirrors too, as it goes by where they are."""
    c = SKY[k]; d = direction(*c['sun'])
    for m in {m for o in bpy.context.scene.objects if o.get('kind') in ('city', 'road', 'lines', 'barrier', 'lamps', 'sign', 'car', 'neon', 'barricade') and o.data and hasattr(o.data, 'materials') for m in o.data.materials if m}:
        N, L = nodes(m); out = N['Material Output']; q = out.inputs[0].links
        if not q: continue
        src = q[0].from_socket; p = node(N, L, 'ShaderNodeNewGeometry').outputs['Position']; l = node(N, L, 'ShaderNodeVectorMath', {0: p}, operation='LENGTH').outputs['Value']; f = node(N, L, 'ShaderNodeMath', {0: math.e, 1: node(N, L, 'ShaderNodeMath', {0: node(N, L, 'ShaderNodeMath', {0: l, 1: 25}, operation='SUBTRACT').outputs[0], 1: -c['haze']}, operation='DIVIDE').outputs[0]}, operation='POWER').outputs[0]; f = node(N, L, 'ShaderNodeMath', {0: 1.0, 1: f}, operation='SUBTRACT', use_clamp=True).outputs[0]; f = node(N, L, 'ShaderNodeMath', {0: f, 1: .93}, operation='MULTIPLY').outputs[0]
        dn = node(N, L, 'ShaderNodeVectorMath', {0: node(N, L, 'ShaderNodeVectorMath', {0: p}, operation='NORMALIZE').outputs[0], 1: d}, operation='DOT_PRODUCT').outputs['Value']; w = node(N, L, 'ShaderNodeMapRange', {0: dn, 1: -.2, 2: 1}, interpolation_type='SMOOTHSTEP').outputs[0]; cc = node(N, L, 'ShaderNodeMix', {0: w, 6: (*lin(c['far']), 1), 7: (*lin(c['near']), 1)}, data_type='RGBA').outputs[2]; e = node(N, L, 'ShaderNodeEmission', {0: cc, 1: c['s']}); x = node(N, L, 'ShaderNodeMixShader', {0: f, 1: src, 2: e.outputs[0]}); L.new(x.outputs[0], out.inputs[0]); m.cycles.emission_sampling = 'NONE'

def neon(seed=5):
    """Signs over the street, for the rain."""
    kind('neon'); r = random.Random(seed); glows = {'#ff2050': 16, '#0fd8b8': 13, '#ff3010': 16, '#2a8cff': 16, '#ffb81a': 12, '#ff2ad0': 14}; font = os.path.join(FONTS, 'NotoSansTC-Black.ttf'); W_ = ['大酒店', '夜總會', '麻雀', '海鮮', '金龍', '電器', '大押', '茶餐廳', '桑拿', '酒樓']
    for c, e in glows.items(): kit.GLOW['neon' + c] = (c, e * .22)
    for y in range(-120, 260, 9):
        for s in (-1, 1):
            c = r.choice(list(glows)); x = s * r.uniform(12, 22); z = r.uniform(2.5, 15); t = r.choice(W_); h = len(t) * 2.3; o = cube(x - 1.25, x + 1.25, y - .15, y + .15, z, z + h, 'black', .05)
            for f in (-1, 1): [words(ch, 1.9, (x, y + f * .19, z + h - 1.2 - i * 2.3), (90, 0, 0 if f < 0 else 180), 'neon' + c, 'NotoSansTC-Black.ttf', .02) for i, ch in enumerate(t)]; ring_ = [(x - 1.12, y + f * .2, z + .12), (x + 1.12, y + f * .2, z + .12), (x + 1.12, y + f * .2, z + h - .12), (x - 1.12, y + f * .2, z + h - .12)]; pipe(ring_, .045, 'neon' + r.choice(list(glows)), smooth=False, closed=True)
            if abs(y) < 95 and r.random() < .7: lamp('AREA', (x - s * 1.5, y, z + 1), 2600, c, (0, y, 0), size=4)

# ------------------------------------------------------------ what happens
def place(g, at, along, up): x = Vector(along).cross(Vector(up)).normalized(); a = Vector(along).normalized(); g.matrix_world = basis(at, x, a, x.cross(a)); return g
def hold(P, k, thing, shift=0.0, barrel='fingers'):
    """Puts a gun or knife into a hand: barrel along the fingers, grip along the thumb."""
    c, f, t = cast.held(P, k); a, u = (f, t) if barrel == 'fingers' else (t, f); g = place(thing, Vector(c) + Vector(t) * 0 + Vector(a) * shift, a, u); return g

def driver_hands(left=205, right=-22, only='LR'):
    """Two hands on the wheel. Angles go round it from the right."""
    X = Vector((1, 0, 0)); Y = TILT.cross(X); h = {}
    for k, a in (('L', left), ('R', right)):
        if k not in only: continue
        t = math.radians(a); out = X * math.cos(t) + Y * math.sin(t); tan = (Y * math.cos(t) - X * math.sin(t)) * (1 if k == 'R' else -1); fing = (-TILT * .75 + out * -.12).normalized(); c = WHEEL + out * RIM; s = -1 if k == 'L' else 1; q = cast.frame(fing, tan) @ cast.frame((s, 0, 0), (0, 1, 0)).T; h[k] = (tuple(c - Vector(q @ (np.array([s * .086, 0, -.024]) * 1.12))), tuple(tan), tuple(fing))
    P = cast.pose('hero', (0, 0, -20), hands=h); keep = [o for o in person({'parts': [(m, v, f) for m, v, f in P['parts'] if v[:, 2].max() > 0]}, 'you')]; return P, keep

def villain(hips, k='rival', wind=(0, -1, .12), tails=True, **kw):
    P = cast.pose('villain', hips, **kw); person(P, k); R, t = P['G']['hips']; y = P['J']['hips'][2]; q = lambda x, d, z: tuple(R @ np.array([x, d, y + z]) + t)
    if tails: cloth((q(-.15, -.02, .0), q(-.02, -.125, .0)), Vector(wind) + Vector((-.12, 0, .03)), .36, .2, 'suit', k, waves=.9, amp=.045, phase=.4, droop=.05, taper=1.55); cloth((q(.02, -.125, .0), q(.15, -.02, .0)), Vector(wind) + Vector((.14, 0, .08)), .40, .2, 'suit', k, waves=.9, amp=.05, phase=1.5, droop=.03, taper=1.55)
    return P

def traffic_drive():
    road.car('Saloon', 'carwhite', -.6, 27, turn=64, roll=180, z=1.42, lights=False, tag_='wreck'); road.fire(-1.0, 27.6, 1.0, .95, seed=3, drift=(-1.6, -.5, 0)); road.sparks((.2, 26, .2), (.5, -1, .5), 60, .5, (.2, .7), 3.5, r=.007); road.rubble(.3, 22, 60, 2.4)
    road.car('Taxi', 'taxi', -4.6, 17.5, turn=-34, roll=4, z=.03); road.car('Saloon', 'carblue', 4.9, 62); road.car('Van', 'carwhite', -3.8, 74, turn=9); road.car('Saloon', 'carred', 1.6, 92, turn=-14)
    for i, (x, y) in enumerate(((1.7, 13), (2.0, 17), (2.25, 21.5), (2.4, 26), (2.5, 31))): road.cone(x, y, 0 if i else .05, (0, 0, 0) if i else (0, 74, 30))
    road.arrowboard(-.3, 40, True); road.barricade(-3.4, 36, 8)

def scene(look, moment):
    stopped = moment == 'stop'; night = look == 'rain'
    if moment == 'drive':
        truck.cab(inside=True, target_l=(-2.0, -3.4, 3.15), target_r=(2.6, -9, 2.4)); truck.trailer(); driver_hands(152, 28); eye = Vector(EYE) + Vector((.02, -.10, .06)); cam = camera(eye, (eye.x - .16, eye.y + 3, eye.z - .50), 86, roll=-1.2)
        P = villain((-1.66, -3.3, 3.05), wind=(-.12, -1, .1), facing=(.35, .94, 0), up=(-.12, .3, .95), spine=(8, 0, -6), chest=(6, 0, -8), look=(-1.5, 3, 2.9), hands={'R': ((-1.46, -2.95, 4.02), (0, .3, 1), (1, .3, -.2)), 'L': ((-1.72, -2.72, 3.55), (0, 0, 1), (.1, 1, .02))}, feet={'L': ((-1.48, -3.62, 2.12), (.3, .9, .3), (-.8, .1, .5)), 'R': ((-1.44, -3.2, 2.3), (.3, .9, .3), (-.8, .1, .5))}); hold(P, 'L', truck.pistol('rival', True))
        kind('gun'); b = truck.bat(); place(b, (.2, 1.56, 2.17), (-.1, .1, 1), (1, .1, .035)) if 0 else None; b.matrix_world = basis((.24, 1.62, 2.16), (0, 0, 1), (.10, -1, 0), (1, .10, .03)); p = place(truck.pistol(), (-.02, 1.2, 2.155), (.5, .8, .02), (0.8, -.5, .25)) if 0 else None
        truck.crack((.42, 1.62, 2.66), (0, -.9, .4), .62, 3); traffic = traffic_drive; spots = {'rival': (-1.66, -3.3, 3.4)}
    elif moment == 'attack':
        truck.cab(inside=True, broken=True); truck.trailer(); eye = Vector((-.12, .02, 2.40)); cam = camera(eye, (-1.12, .80, 2.52), 80, roll=8)
        P = villain((-1.58, .98, 2.10), wind=(-.25, -1, .1), facing=(1, -.42, 0), up=(.10, .1, 1), spine=(12, 6, 0), chest=(12, 4, 6), look=(-.1, .1, 2.45), hands={'R': ((-1.02, .46, 2.43), (.05, .1, 1), (.90, -.27, -.17)), 'L': ((-1.24, 1.42, 2.97), (-.2, 1, .1), (.8, .2, -.5))}, feet={'L': ((-1.5, 1.4, 1.02), (.9, .3, 0)), 'R': ((-1.5, .75, 1.02), (.9, -.2, 0))}); g = hold(P, 'R', truck.pistol('rival', True)); mz = g.matrix_world @ Vector((0, .34, .062)); way = g.matrix_world.to_3x3() @ Vector((0, 1, 0))
        # the driver: one hand on the wheel, one holding a steel clipboard in front of the face
        driver_hands(150, 0, 'L'); cb = Vector((-.54, .33, 2.13)); fr = basis(cb, Vector((.48, .88, 0)).normalized(), Vector((.88, -.48, 0)).normalized(), Vector((0, 0, 1))); fr = fr @ Matrix.Rotation(math.radians(-16), 4, 'Y')
        with new() as n: kind('shield'); cube(-.135, .135, -.004, .004, -.18, .18, 'steel', .004); cube(-.115, .115, .004, .0065, -.165, .13, 'paper', 0); [cube(-.095, .095 - (i % 3) * .03, .0065, .007, .1 - i * .026, .106 - i * .026, 'black', 0) for i in range(9)]; cube(-.055, .055, .002, .02, .135, .175, 'chrome', .006)
        group(n.objs, 'shield', fr); s = 1; P2 = cast.pose('hero', (0, 0, -20), hands={'R': (tuple(fr @ Vector((-.235, .06, -.04))), tuple(fr.to_3x3() @ Vector((.25, .0, .95))), tuple(fr.to_3x3() @ Vector((.93, -.2, -.25))))}); person({'parts': [q for q in P2['parts'] if q[1][:, 2].max() > 0]}, 'you')
        hit = fr @ Vector((-.03, -.006, .13)); road.sparks(hit, fr.to_3x3() @ Vector((-.2, -.7, .9)), 70, .55, (.015, .07), .34, 4, .0006); road.sparks(mz, way, 24, .35, (.02, .05), .16, 5, .0007); kind('flash')
        for i in range(9): a = i * 1.3; d = (way + Vector((math.cos(a) * .5, math.sin(a * 1.7) * .4, math.sin(a) * .6))).normalized(); lathe(mz, mz + d * (.03 + .035 * (i % 3)), [(0, .006), (.3, .012), (1, .0005)], 'glow_hot', 8)
        kind('tracer'); lathe(mz + way * .05, hit, [(0, .0006), (1, .0022)], 'glow_hot', 8).visible_shadow = False; lamp('POINT', mz + way * .05, 9, '#ffb060', shadow_soft_size=.03); lamp('POINT', hit, 3, '#ffb060', shadow_soft_size=.02)
        def traffic(): road.car('Van', 'carwhite', -5.6, 6.5, turn=2); road.car('Saloon', 'carred', -5.4, 17); road.car('Saloon', 'cargold', -5.6, -8)
        spots = {'rival': (-1.4, .9, 2.8), 'muzzle': tuple(mz), 'hit': tuple(hit)}
    elif moment == 'climb':
        truck.cab(target_l=(-4, -8, 3.2)); truck.trailer(); cam = camera((-4.15, -8.3, 3.75), (-.75, -1.2, 2.86), 64, roll=-4)
        P = villain((-1.72, -4.35, 3.02), wind=(-.16, -1, .14), facing=(.22, .97, .05), up=(-.22, .42, .88), spine=(10, 0, 4), chest=(10, 0, 14), look=(-4.2, 2.5, 2.9), hands={'R': ((-1.44, -3.55, 4.05), (-.1, 1, .25), (1, .1, -.45)), 'L': ((-2.18, -3.72, 3.42), (0, .15, 1), (.12, 1, .04))}, feet={'L': ((-1.53, -4.95, 2.06), (.25, .9, .35), (-.9, .1, .3)), 'R': ((-1.50, -4.45, 2.28), (.25, .9, .35), (-.9, .1, .3))}); hold(P, 'L', truck.pistol('rival', True)); kind('rival')
        g = truck.knife('rival'); R, t = P['G']['hips']; y = P['J']['hips'][2]; place(g, R @ np.array([.12, -.13, y + .12]) + t, R @ np.array([.3, 0, -1]), R @ np.array([1, 0, .3])); cube(-.03, .03, -.09, .09, -.02, .02, 'glove', .006).matrix_world = g.matrix_world @ Matrix.Translation((0, .14, 0))
        def traffic(): road.car('Taxi', 'taxi', -5.0, 6.5, turn=-7); road.car('Saloon', 'carblue', -5.6, 28); road.car('Van', 'carwhite', 4.2, 30, turn=-5); road.car('Saloon', 'carred', .6, 44, turn=24); road.fire(-.6, 60, .5, 1.6, seed=7, drift=(-2.5, -1, 0)); road.barricade(1.8, 36, -10); [road.cone(-2.6 + i * .25, 14 + i * 5) for i in range(5)]
        spots = {'rival': (-1.72, -4.35, 4.0), 'window': (-1.12, .7, 2.6), 'hatch': (0, 0.3, 3.35), 'roof': (0, -5, 4.1), 'windshield': (0, 1.6, 2.7)}
    else:
        truck.cab(door_open=True, power=False, broken=True, target_l=(-4, -8, 3)); truck.trailer(False); truck.back(False); cam = camera((-5.0, 6.7, 1.72), (-2.62, -1.0, 1.42), 60, roll=2)
        A = cast.pose('hero', (-2.05, 2.75, .84), facing=(-.22, -1, 0), spine=(8, 0, 0), chest=(6, 0, -12), look=(-3.6, -4, 2.6), hands={'R': ((-2.42, 2.22, 1.38), (.05, -.15, 1), (-.22, -1, .18)), 'L': ((-2.62, 1.72, 1.44), (-.75, -.1, .66), (.72, -.2, .66))}, feet={'L': ((-1.85, 2.3, .1), (.1, -1, 0)), 'R': ((-2.35, 3.15, .1), (-.5, -.8, 0))}); person(A, 'you'); c, f, t = cast.held(A, 'R'); place(truck.shotgun('you'), c, f, t)
        B = villain((-3.95, -1.2, 2.15), wind=(.15, -.75, .75), facing=(.12, 1, 0), up=(.12, -.15, 1), spine=(14, 0, 0), chest=(8, 0, 10), look=(-2.4, 3.6, 1.7), hands={'R': ((-3.64, -.35, 2.60), (0, .1, 1), (.26, 1, -.16)), 'L': ((-4.62, -1.05, 3.05), (.3, .5, .8), (-.7, .2, .6))}, feet={'L': ((-4.16, -.62, 1.62), (0, .9, -.45), (0, .45, .9)), 'R': ((-3.80, -1.75, 1.36), (0, .75, -.66), (0, .66, .75))}); g = hold(B, 'R', truck.pistol('rival', True)); mz = g.matrix_world @ Vector((0, .34, .062)); way = g.matrix_world.to_3x3() @ Vector((0, 1, 0)); hold(B, 'L', truck.knife('rival'), barrel='thumb')
        road.sparks(mz, way, 40, .3, (.05, .16), .5, 5, .002); kind('flash'); [lathe(mz, mz + (way + Vector((math.cos(i * 1.3) * .5, math.sin(i) * .3, math.sin(i * 1.9) * .5))).normalized() * (.09 + .06 * (i % 3)), [(0, .01), (.3, .02), (1, .001)], 'glow_hot', 8) for i in range(9)]; kind('tracer'); e = Vector((-2.0, .95, 2.05)); lathe(mz + way * .1, e, [(0, .002), (1, .006)], 'glow_hot', 8).visible_shadow = False; road.sparks(e, (-.6, .9, .7), 70, .55, (.03, .15), .7, 9, .0022); lamp('POINT', mz, 60, '#ffb060', shadow_soft_size=.05); lamp('POINT', e, 10, '#ffb060', shadow_soft_size=.05)
        def traffic():
            road.car('Saloon', 'carwhite', -5.7, -11, turn=140, roll=0, lights=False); road.car('Police', 'carwhite', -5.6, -27, turn=30, roll=180, z=1.5, lights=False, tag_='wreck'); road.fire(-6.6, -27, .6, 1.5, seed=11, drift=(1.0, -1, 0)); road.car('Taxi', 'taxi', 4.8, -20, turn=70); road.rubble(-4.0, -6, 90, 2.6); road.rubble(-2.6, 1.5, 30, 1.0, 5, m=('steel', 'carwhite')); [road.cone(x, y, z, r) for x, y, z, r in ((-4.6, -1.2, .12, (0, 80, 20)), (-5.2, -4.5, 0, (0, 0, 0)), (-4.3, 1.9, .12, (78, 0, 60)))]
            kind('lines')
            for x in (-2.35, -.35): raw('skid', [(x - .16, -90, .009), (x + .16, -90, .009), (x + .2, -13, .009), (x - .2, -13, .009)], [(0, 1, 2, 3)], 'black')
        spots = {'rival': (-3.95, -1.2, 3.15), 'you': (-2.05, 2.75, 1.3), 'door': tuple(e)}
    before = set(bpy.data.objects); traffic(); near = [o for o in bpy.data.objects if o not in before and o.parent is None]; before = set(bpy.data.objects)
    road.freeway(wet=night, night=night); road.city(lit=.11 if night else .02, tint='#ff9a4a', power=1.5); 
    if night: neon()
    world = [o for o in bpy.data.objects if o not in before and o.parent is None]
    if not stopped and look != 'titles':  # the road rushes by, the traffic only creeps
        bpy.context.preferences.edit.keyframe_new_interpolation_type = 'LINEAR'; bpy.context.view_layer.update()
        for objs, d in ((world, 1.1 if moment != 'attack' else .9), (near, .32)):
            for o in objs:
                if o.type == 'LIGHT': continue
                y = o.location.y
                for f, k in ((0, 1), (2, -1)): o.location.y = y + k * d; o.keyframe_insert('location', index=1, frame=f)
                o.location.y = y
        bpy.context.scene.frame_set(1)
    return {**spots}

LIGHT = {  # extra lamps, so that faces can be read
    'summer': {'drive': [('AREA', (-.2, -.3, 2.9), 26, '#ffd2a0', (-.4, 1.2, 2), 1.0), ('AREA', (-3.4, -.8, 4.0), 260, '#ffe2c0', (-1.6, -3.3, 3.2), 1.0)], 'attack': [('AREA', (.6, .9, 2.7), 26, '#ffc48a', (-1.2, .8, 2.5), .6)], 'climb': [('AREA', (-7, -8, 6), 700, '#9fd0ff', (-1.7, -4.4, 3), 3)], 'stop': [('AREA', (-5, 7, 4), 420, '#ffd0a0', (-2.6, 0, 1.6), 2)]},
    'cover': {'drive': [('AREA', (-.2, -.3, 2.9), 34, '#ff6ab0', (-.4, 1.2, 2), 1.0), ('AREA', (-3.4, -.8, 4.0), 420, '#ffb0c0', (-1.6, -3.3, 3.2), 1.0)], 'attack': [('AREA', (.6, .9, 2.7), 34, '#ff8a4a', (-1.2, .8, 2.5), .6), ('AREA', (-2.6, -.8, 3), 80, '#7a4aff', (-1.5, .9, 2.6), .6)], 'climb': [('AREA', (-7, -8, 6), 1500, '#9a5cff', (-1.7, -4.4, 3), 3)], 'stop': [('AREA', (-6, 6, 4), 900, '#ff5aa0', (-2.6, 0, 1.6), 2), ('AREA', (-7, -4, 5), 700, '#7a4aff', (-3, -3.5, 2.6), 2)]},
    'rain': {'drive': [('AREA', (-1.9, 1.0, 3.2), 16, '#17c0c4', (-.4, 1.0, 2), .8), ('AREA', (-3.6, -1.0, 4.0), 260, '#ff5a7e', (-1.6, -3.3, 3.2), 1.0), ('AREA', (1.4, .2, 2.7), 9, '#ff2050', (-.3, 1.2, 2), .5)], 'attack': [('AREA', (.6, .9, 2.7), 22, '#ff3a5e', (-1.2, .8, 2.5), .5), ('AREA', (-2.9, -.6, 3.2), 70, '#17c0c4', (-1.5, .9, 2.6), .8)], 'climb': [('AREA', (-7, -7, 5), 330, '#17c0c4', (-1.7, -4.4, 3), 2), ('AREA', (-3.0, -1.2, 5.0), 260, '#ff2050', (-1.7, -4.2, 3.3), 1)], 'stop': [('AREA', (-7, 8, 5), 520, '#17c0c4', (-2.6, 0, 1.6), 2), ('AREA', (-6.5, -4, 5), 190, '#ff2050', (-3.4, .8, 1.8), 2)]}}

def main(look, moment, k=.4, n=24):
    t = time.time(); s = start(); spots = scene(look, moment); name = f'{look}-{moment}'
    if look != 'titles':
        sky(look); haze(look); [lamp(a, b, p, c, l, size=z) for a, b, p, c, l, z in LIGHT[look].get(moment, [])]
    bpy.context.view_layer.update(); o = {}
    s.render.resolution_x, s.render.resolution_y = W, H
    for q, p in spots.items(): v = world_to_camera_view(s, s.camera, Vector(p)); o[q] = [round(v.x * W), round((1 - v.y) * H)]
    v = s.camera.matrix_world.inverted() @ (s.camera.location + Vector((0, 1000, 0))); f_ = W / 2 / math.tan(s.camera.data.angle / 2); o['vp'] = [round(W / 2 - v.x / v.z * f_), round(H / 2 + v.y / v.z * f_)]; json.dump(o, open(os.path.join(WORK, name + '.json'), 'w')); t1 = time.time()
    if look == 'titles': import paper; paper.passes(name, k)
    else: draw(os.path.join(WORK, name + '.png'), W, H, n, k, motion=moment != 'stop')
    print(name, 'made in', round(t1 - t), 'drawn in', round(time.time() - t1), o, flush=True)
if __name__ == '__main__': main(sys.argv[1], sys.argv[2], *(f(x) for f, x in zip((float, int), sys.argv[3:])))
