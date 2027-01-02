"""The freeway, the city, the traffic and what goes wrong with it. All of it slides past the truck."""
from kit import *
RES = os.path.join(HERE, '../../../Assets/Resources/Getaway/Cars.fbx')

def facade(name, wall, lit=0.0, glass=(.03, .05, .07), w=1.7, h=3.5, tint='#ffb765', power=4.0, seed=0.0):
    m = bpy.data.materials.new(name); N, L = nodes(m); p = N['Principled BSDF']; co = node(N, L, 'ShaderNodeTexCoord').outputs['Object']; geo = node(N, L, 'ShaderNodeNewGeometry')
    x = node(N, L, 'ShaderNodeSeparateXYZ', {0: co}); nx = node(N, L, 'ShaderNodeSeparateXYZ', {0: geo.outputs['True Normal']})
    def M(op, a, b=0.0): return node(N, L, 'ShaderNodeMath', {0: a, 1: b}, operation=op).outputs[0]
    u = M('DIVIDE', M('ADD', x.outputs[0], x.outputs[1]), w); v = M('DIVIDE', x.outputs[2], h); fu, fv = M('FRACT', u), M('FRACT', v); win = M('MULTIPLY', M('MULTIPLY', M('GREATER_THAN', fu, .13), M('LESS_THAN', fu, .9)), M('MULTIPLY', M('GREATER_THAN', fv, .28), M('LESS_THAN', fv, .9))); win = M('MULTIPLY', win, M('LESS_THAN', M('ABSOLUTE', nx.outputs[2]), .5))
    cell = node(N, L, 'ShaderNodeCombineXYZ', {0: M('FLOOR', u), 1: M('FLOOR', v), 2: seed}); rnd = node(N, L, 'ShaderNodeTexWhiteNoise', {0: cell.outputs[0]}); on = M('MULTIPLY', M('LESS_THAN', rnd.outputs[0], lit), win); far = node(N, L, 'ShaderNodeTexNoise', {'Vector': co, 'Scale': .05}).outputs[0]
    c = node(N, L, 'ShaderNodeMix', {0: win, 6: (*lin(wall), 1), 7: (*glass, 1)}, data_type='RGBA'); L.new(c.outputs[2], p.inputs['Base Color']); r = node(N, L, 'ShaderNodeMix', {0: win, 2: .8, 3: .07}); L.new(r.outputs[0], p.inputs['Roughness'])
    tn = node(N, L, 'ShaderNodeMix', {0: rnd.outputs[0], 6: (*lin(tint), 1), 7: (*lin('#cfe4ff'), 1)}, data_type='RGBA'); L.new(tn.outputs[2], p.inputs['Emission Color']); L.new(M('MULTIPLY', on, power), p.inputs['Emission Strength']); m.cycles.emission_sampling = 'NONE'; b = node(N, L, 'ShaderNodeBump', {'Height': M('SUBTRACT', 1.0, win), 'Strength': .8, 'Distance': .12}); L.new(b.outputs[0], p.inputs['Normal']); return m

def asphalt(wet=False, tone=.06):
    m = bpy.data.materials.new('asphalt'); N, L = nodes(m); p = N['Principled BSDF']; co = node(N, L, 'ShaderNodeTexCoord').outputs['Object']; st = node(N, L, 'ShaderNodeMapping', {'Vector': co, 'Scale': (1, .06, 1)}); a = node(N, L, 'ShaderNodeTexNoise', {'Vector': st.outputs[0], 'Scale': 1.1, 'Detail': 5}).outputs[0]; g = node(N, L, 'ShaderNodeTexNoise', {'Vector': co, 'Scale': 45, 'Detail': 3}).outputs[0]; b = node(N, L, 'ShaderNodeTexNoise', {'Vector': co, 'Scale': .3, 'Detail': 4}).outputs[0]
    v = node(N, L, 'ShaderNodeMapRange', {0: a, 1: .3, 2: .7, 3: tone * .6, 4: tone * 1.5}).outputs[0]; v2 = node(N, L, 'ShaderNodeMath', {0: v, 1: node(N, L, 'ShaderNodeMapRange', {0: g, 1: .3, 2: .7, 3: .55, 4: 1.5}).outputs[0]}, operation='MULTIPLY').outputs[0]; c = node(N, L, 'ShaderNodeCombineColor', {0: v2, 1: v2, 2: v2}); L.new(c.outputs[0], p.inputs['Base Color'])
    if wet: L.new(node(N, L, 'ShaderNodeMapRange', {0: b, 1: .42, 2: .58, 3: .26, 4: .03}).outputs[0], p.inputs['Roughness']); L.new(node(N, L, 'ShaderNodeBump', {'Height': g, 'Strength': .12, 'Distance': .01}).outputs[0], p.inputs['Normal'])
    else: L.new(node(N, L, 'ShaderNodeMapRange', {0: a, 1: .3, 2: .7, 3: .5, 4: .8}).outputs[0], p.inputs['Roughness']); L.new(node(N, L, 'ShaderNodeBump', {'Height': g, 'Strength': .5, 'Distance': .012}).outputs[0], p.inputs['Normal'])
    return m

LANES = (-5.55, -1.85, 1.85, 5.55); EDGE = (-8.3, 9.2)
def freeway(wet=False, y0=-260, y1=520, sign='DOWNTOWN', lamps=True, night=False, signs=((70, 'CITY LIMIT', '3 MILES'), (-60, 'DOWNTOWN', 'EXIT 9'))):
    kind('road'); raw('road', [(-30, y0, 0), (30, y0, 0), (30, y1, 0), (-30, y1, 0)], [(0, 1, 2, 3)], asphalt(wet)); kind('lines'); v, f = [], []
    def strip(x, a, b, w=.09): n = len(v); v.extend([(x - w, a, .006), (x + w, a, .006), (x + w, b, .006), (x - w, b, .006)]); f.append((n, n + 1, n + 2, n + 3))
    for x in LANES: [strip(x, y, y + 3.4) for y in range(y0, y1, 11)]
    strip(EDGE[1] - 1.6, y0, y1); raw('lines', v, f, 'white'); v, f = [], []; strip(EDGE[0] + .8, y0, y1); raw('line2', v, f, 'yellow')
    kind('barrier'); prof = [(-.32, 0), (.32, 0), (.30, .12), (.12, .38), (.09, .95), (-.09, .95), (-.12, .38), (-.30, .12)]
    for x in EDGE:
        prism([(x + a, b) for a, b in prof], 'y', y0, y1, 'concrete', 0); [cube(x - .325, x + .325, y - .012, y + .012, 0, .955, 'black', 0) for y in range(-60, 160, 6)]; [cube(x - .05, x + .05, y - .02, y + .02, .97, 1.07, 'glow_amber' if night else 'orange', .005) for y in range(-60, 160, 6)]
    if lamps:
        kind('lamps')
        for y in range(-150, 330, 34):
            for s, x in ((1, EDGE[0]), (-1, EDGE[1])): pipe([(x, y, .9), (x, y, 8.2), (x + s * .5, y, 9.2), (x + s * 2.6, y, 9.5)], .08, 'gunmetal'); cube(x + s * 2.2, x + s * 3.2, y - .16, y + .16, 9.42, 9.55, 'gunmetal', .03); cube(x + s * 2.3, x + s * 3.1, y - .12, y + .12, 9.40, 9.425, 'glow_amber' if night else 'white', 0)
    kind('sign')
    for y, a, b in signs:
        t = 1 if y > 0 else -1; [rod((x, y, 0), (x, y, 7.6), .16, 'trailer_rail') for x in (EDGE[0] - .5, EDGE[1] + .5)]; [cube(EDGE[0] - .5, EDGE[1] + .5, y - .08, y + .08, z - .07, z + .07, 'trailer_rail', .02) for z in (6.6, 7.6)]
        for q in range(16): x = EDGE[0] + q * 1.17; rod((x, y, 6.6), (x + 1.17 / 2, y, 7.6), .035, 'trailer_rail', seg=8)
        for x, w, l1, l2 in ((-3.6, 5.0, a, b), (3.7, 5.6, 'HARBOR TUNNEL', 'KEEP LEFT')): cube(x - w / 2, x + w / 2, y - t * .22, y - t * .14, 5.6, 8.3, 'signgreen', .03); cube(x - w / 2 + .1, x + w / 2 - .1, y - t * .235, y - t * .22, 5.7, 5.74, 'signwhite', 0); cube(x - w / 2 + .1, x + w / 2 - .1, y - t * .235, y - t * .22, 8.16, 8.2, 'signwhite', 0); words(l1, .92, (x, y - t * .24, 7.42), (90, 0, 0 if t > 0 else 180), 'signwhite', 'Overpass.ttf', .002, weight=.02); words(l2, .72, (x, y - t * .24, 6.4), (90, 0, 0 if t > 0 else 180), 'signwhite', 'Overpass.ttf', .002, weight=.016)

def city(lit=0.0, seed=3, tints=('#8a7a68', '#6d7680', '#a58f78', '#54585e', '#8c5b48'), tint='#ffb765', power=4.0, near=True):
    kind('city'); r = random.Random(seed); ms = [facade(f'f{i}', t, lit * r.uniform(.6, 1.4), w=r.choice((1.4, 1.9, 2.6)), h=r.choice((3.2, 3.6, 4.0)), seed=i * 7.0, tint=tint, power=power) for i, t in enumerate(tints)] + [facade('g0', '#2b3640', lit, w=1.2, h=3.8, tint=tint, power=power), facade('g1', '#39434a', lit * .8, w=3.0, h=1.9, tint=tint, power=power)]
    def tower(x, y, w, d, h):
        az = math.degrees(math.atan2(x, y)); far = math.hypot(x, y)
        if -4 < az < 46: h = min(h, far * r.uniform(.05, .10) + 2)  # the sun has to get through
        m = r.choice(ms); cube(x - w / 2, x + w / 2, y - d / 2, y + d / 2, -14, h, m, 0, 'tower')
        if h > 70 and r.random() < .7: k = r.uniform(.5, .75); cube(x - w * k / 2, x + w * k / 2, y - d * k / 2, y + d * k / 2, h, h * r.uniform(1.12, 1.3), m, 0, 'tower')
        if h > 90 and r.random() < .5: rod((x, y, h), (x, y, h * 1.5), .5, 'gunmetal', .1)
        elif h < 45: [cube(x + a - 1.5, x + a + 1.5, y - 1.5, y + 1.5, h, h + r.uniform(1, 3), 'concrete', 0) for a in (r.uniform(-w / 4, w / 4),)]
    if near:
        for s in (-1, 1):
            y = -240
            while y < 330: d = r.uniform(14, 28); w = r.uniform(14, 26); tower(s * (30 + w / 2 + r.uniform(0, 14)), y + d / 2, w, d, r.uniform(5, 34) if r.random() < .75 else r.uniform(40, 75)); y += d + r.uniform(2, 12)
    for sgn in (1, -1):  # downtown, before and behind
        for _ in range(75): x = r.gauss(-70 if sgn > 0 else 0, 150); y = sgn * r.uniform(300, 640); h = 55 + 190 * math.exp(-(x / 120) ** 2) * r.uniform(.45, 1.1) * (1.25 if sgn > 0 else 1); (tower(x, y, r.uniform(24, 44), r.uniform(24, 40), h) if abs(x) > 26 or abs(y) > 520 else None)
    raw('ground', [(-900, -900, -14), (900, -900, -14), (900, 900, -14), (-900, 900, -14)], [(0, 1, 2, 3)], 'concrete')

_cars = {}
def car(kind_, paint, x, y, turn=0, roll=0, z=0, pitch=0, lights=True, tag_='car'):
    kind(tag_)
    if not _cars or 'Saloon' not in _cars or _cars['Saloon'].users == 0:
        old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=RES); new_ = [o for o in bpy.data.objects if o not in old]; _cars.clear()
        for o in new_:
            if o.type == 'MESH': me = o.data; me.transform(o.matrix_world); _cars[o.name.split('.')[0]] = me; me.use_fake_user = True
        for o in new_: bpy.data.objects.remove(o)
    n = 'paint_' + paint
    if n not in bpy.data.materials:
        m = bpy.data.materials.new(n); N, L = nodes(m); p = N['Principled BSDF']; a = node(N, L, 'ShaderNodeVertexColor'); a.layer_name = _cars['Saloon'].color_attributes[0].name; s = node(N, L, 'ShaderNodeSeparateColor', {0: a.outputs[0]}, mode='HSV'); k = node(N, L, 'ShaderNodeMapRange', {0: s.outputs[2], 1: .6, 2: .8, 3: 0, 4: 1}); sat = node(N, L, 'ShaderNodeMath', {0: s.outputs[1], 1: .25}, operation='LESS_THAN'); f = node(N, L, 'ShaderNodeMath', {0: k.outputs[0], 1: sat.outputs[0]}, operation='MULTIPLY'); x_ = node(N, L, 'ShaderNodeMix', {0: f.outputs[0], 6: a.outputs[0], 7: (*lin(COLOURS[paint][0]), 1)}, data_type='RGBA'); L.new(x_.outputs[2], p.inputs['Base Color']); p.inputs['Roughness'].default_value = .3; p.inputs['Coat Weight'].default_value = .9; p.inputs['Coat Roughness'].default_value = .05
    me = _cars[kind_].copy(); me.materials.clear(); me.materials.append(bpy.data.materials[n]); me.polygons.foreach_set('material_index', [0] * len(me.polygons)); o = link(bpy.data.objects.new('car', me)); o['mat'] = paint; tag(o); parts = [o]
    L_, W_ = me_size(me); base = 0
    for sx in (-1, 1):
        for sy in (-1, 1): q = link(bpy.data.objects.new('w', _wheel())); q.location = (sx * (W_ / 2 - .14), sy * L_ * .31, .31); q['mat'] = 'tyre'; tag(q); parts.append(q)
    if lights:
        for sx in (-1, 1): parts += [cube(sx * W_ * .36 - .16, sx * W_ * .36 + .16, -L_ / 2 - .015, -L_ / 2 + .05, .66, .78, 'glow_red', .01), cube(sx * W_ * .36 - .13, sx * W_ * .36 + .13, L_ / 2 - .05, L_ / 2 + .012, .58, .7, 'glow_white', .01)]
    M = Matrix.Translation((x, y, z)) @ Euler([math.radians(a) for a in (pitch, roll, turn)]).to_matrix().to_4x4(); return group(parts, 'car', M)
def me_size(me): c = np.array([v.co for v in me.vertices]); return c[:, 1].max() - c[:, 1].min(), c[:, 0].max() - c[:, 0].min()
def _wheel():
    if 'carwheel' not in bpy.data.meshes: o = lathe((-.11, 0, 0), (.11, 0, 0), [(0, .19), (.02, .28), (.12, .31), (.88, .31), (.98, .28), (1, .19)], 'tyre', 28); m = o.data; m.name = 'carwheel'; bpy.data.objects.remove(o); return m
    return bpy.data.meshes['carwheel']

def cone(x, y, z=0, rot=(0, 0, 0)):
    with new() as n: kind('cone'); cube(-.2, .2, -.2, .2, 0, .035, 'black', .01); lathe((0, 0, .03), (0, 0, .72), [(0, .15), (.35, .11), (.351, .111), (.6, .073), (1, .03)], 'orange', 24); lathe((0, 0, .03), (0, 0, .72), [(.36, .112), (.6, .076)], 'white', 24)
    return group(n.objs, 'cone', Matrix.Translation((x, y, z)) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4())

def barricade(x, y, turn=0, arrow=1):
    with new() as n:
        kind('barricade'); [cube(s * .8 - .04, s * .8 + .04, -.3, .3, 0, .06, 'orange', .01) for s in (-1, 1)]; [cube(s * .8 - .035, s * .8 + .035, -.03, .03, 0, 1.3, 'white', .01) for s in (-1, 1)]
        for z in (.45, .8, 1.15):
            cube(-1.0, 1.0, -.055, -.03, z, z + .22, 'white', .004)
            for i in range(5): u = -.92 + i * .42; raw('stripe', [(u, -.058, z), (u + .2, -.058, z), (u + .34, -.058, z + .22), (u + .14, -.058, z + .22)], [(0, 1, 2, 3)], 'orange')
        [lathe((s * .8, -.05, 1.46), (s * .8, .03, 1.46), [(0, .09), (.5, .1), (1, .09)], 'glow_amber', 20) for s in (-1, 1)]
    return group(n.objs, 'barricade', Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(turn), 4, 'Z'))

def arrowboard(x, y, right=True):
    with new() as n:
        kind('barricade'); cube(-1.3, 1.3, -.06, .06, 1.5, 2.9, 'black', .03); cube(-1.2, 1.2, -.5, .5, .35, .7, 'orange', .04); [rod((s * .9, 0, .6), (s * .9, 0, 1.6), .05, 'orange') for s in (-1, 1)]; [lathe((s * 1.0, -.1, .3), (s * 1.0, .1, .3), [(0, .3), (1, .3)], 'tyre', 24) for s in (-1, 1)]; k = 1 if right else -1
        for u, z in [(-.95 + i * .32, 2.2) for i in range(6)] + [(.6, 2.45), (.35, 2.7), (.6, 1.95), (.35, 1.7)]: lathe((k * u, -.075, z), (k * u, -.10, z), [(0, .085), (1, .07)], 'glow_amber', 16)
    return group(n.objs, 'arrow', Matrix.Translation((x, y, 0)))

def fire(x, y, z=0, size=1.0, seed=1, smoke=1.0, drift=(0, 0, 0), hot=1.0, blast=False, blobs=34):
    """Fireballs that cool into smoke: lumps whose noise says how hot they are."""
    kind('fire'); r = random.Random(seed); out = []
    for i in range(blobs):
        t = (i + .5) / blobs if not blast else r.random() ** .8; a = r.uniform(0, math.tau); sp = (.25 + t * 1.1) if not blast else t * 1.6; el = r.uniform(-.1, 1)
        p = Vector((math.cos(a) * sp * r.random() ** .5, math.sin(a) * sp * r.random() ** .5, t * 5.2)) if not blast else Vector((math.cos(a) * math.cos(el), math.sin(a) * math.cos(el), .15 + math.sin(el))) * sp; p = p * size + Vector(drift) * t * t * size; R = size * ((.35 + t * 1.15) if not blast else .95 - t * .42) * r.uniform(.8, 1.2)
        n = f'fire{seed}_{min(int(t * 6), 5)}_{int(blast)}_{int(hot * 10)}'
        if n not in bpy.data.materials:
            m = bpy.data.materials.new(n); N, L = nodes(m); q = N['Principled BSDF']; k = (min(int(t * 6), 5) + .5) / 6; heat = max(0, 1.25 - k * 1.5 / max(smoke, .01)) if not blast else 1.15 - k * .75; co = node(N, L, 'ShaderNodeNewGeometry').outputs['Position']; no = node(N, L, 'ShaderNodeTexNoise', {'Vector': co, 'Scale': 1.5 / size, 'Detail': 7, 'Roughness': .68, 'Distortion': .6}).outputs[0]
            v = node(N, L, 'ShaderNodeMapRange', {0: no, 1: .36, 2: .66, 3: heat, 4: heat - 1.0}); rp = node(N, L, 'ShaderNodeValToRGB', {0: v.outputs[0]}); e = rp.color_ramp.elements; e[0].position = 0; e[0].color = (0, 0, 0, 1); e[1].position = 1; e[1].color = (1, .82, .42, 1)
            for ps, cc in ((.18, (.09, .008, .001, 1)), (.42, (.75, .10, .01, 1)), (.7, (1, .38, .06, 1))): z_ = e.new(ps); z_.color = cc
            L.new(rp.outputs[0], q.inputs['Emission Color']); q.inputs['Emission Strength'].default_value = 26 * hot; q.inputs['Base Color'].default_value = (.075, .062, .058, 1); q.inputs['Roughness'].default_value = 1; q.inputs['Specular IOR Level'].default_value = 0; m.cycles.emission_sampling = 'NONE'
        o = bpy.data.meshes.new('blob'); bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=5, radius=R); s1 = r.uniform(0, 99)
        from mathutils import noise as mn
        for v_ in bm.verts: d = v_.co.normalized(); q_ = d * 1.7 + Vector((s1, 0, 0)); v_.co += d * R * (.42 * mn.fractal(q_, 1, 2, 5) + .12 * abs(mn.noise(q_ * 3)))
        bm.to_mesh(o); bm.free(); o.polygons.foreach_set('use_smooth', [True] * len(o.polygons)); o.materials.append(bpy.data.materials[n]); ob = link(bpy.data.objects.new('fire', o)); ob.location = Vector((x, y, z)) + p; ob['mat'] = 'fire'; tag(ob); out.append(ob)
    return out

def sparks(at, way, n=60, spread=.5, length=(.1, .5), reach=2.5, seed=1, r=.004, m='glow_hot'):
    kind('sparks'); q = random.Random(seed); w = Vector(way).normalized()
    for _ in range(n):
        d = (w + Vector((q.gauss(0, spread), q.gauss(0, spread), q.gauss(0, spread)))).normalized(); t = q.random() ** 1.6 * reach; p = Vector(at) + d * t - Vector((0, 0, t * t * .06)); l = q.uniform(*length) * (1 - .5 * t / reach); rod(p, p + d * l, r * q.uniform(.5, 1.4), m, r * .3, 6, 'spark').visible_shadow = False

def rubble(x, y, n=40, spread=3, seed=2, z=0, m=('black', 'tyre', 'steel', 'carwhite')):
    kind('rubble'); q = random.Random(seed)
    for _ in range(n): s = q.uniform(.03, .16); cube(-s, s, -s * q.uniform(.3, 1), s * q.uniform(.3, 1), -s * .15, s * .15, q.choice(m), 0, rot=[q.uniform(0, 360) for _ in range(3)], at=(x + q.gauss(0, spread), y + q.gauss(0, spread), z + abs(q.gauss(0, .04)) + s * .2))
