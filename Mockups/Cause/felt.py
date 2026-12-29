"""Look 1: a puppet show. Everything is felt, yarn, tinfoil and cardboard. The hands are stuffed mitts."""
from common import *
import common
random_ = __import__('random').Random(3)
HEAD, SKIP = 1.0, ()
SKINS = {'driver': '#e8954a', 'officer': '#d9776f'}
COATS = {'driver': RED, 'officer': '#c3a468'}
GLOWS = {'Glow': 1.5, 'Head': 9, 'Dial': 1.6, 'Red': 8, 'Blue': 8, 'Tail': 5, 'Lens': 6}


def cloth(kind, t):
    n, l = t.nodes, t.links; b = next(x for x in n if x.type == 'BSDF_PRINCIPLED'); N = n.new
    col = N('ShaderNodeVertexColor'); col.layer_name = 'Col'; hs = N('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value = 1.18; hs.inputs['Value'].default_value = 1.25; l.new(col.outputs[0], hs.inputs['Color'])
    out = hs.outputs[0]
    if kind in GLOWS:
        b.inputs['Base Color'].default_value = (0, 0, 0, 1); l.new(col.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = GLOWS[kind]; return
    way = N('ShaderNodeTexCoord').outputs['Object']
    def noise(scale, detail=4, rough_=0.6, warp=0.0, stretch=None):
        x = N('ShaderNodeTexNoise'); x.inputs['Scale'].default_value, x.inputs['Detail'].default_value, x.inputs['Roughness'].default_value, x.inputs['Distortion'].default_value = scale, detail, rough_, warp
        if stretch: m = N('ShaderNodeMapping'); m.inputs['Scale'].default_value = stretch; l.new(way, m.inputs[0]); l.new(m.outputs[0], x.inputs['Vector'])
        else: l.new(way, x.inputs['Vector'])
        return x.outputs[0]
    fine, big = noise(420, 5, 0.75, 1.5), noise(14, 3)
    if kind in ('Chrome', 'Metal'):  # tinfoil
        f = noise(38, 8, 0.7, 0.6); bump = N('ShaderNodeBump'); bump.inputs['Strength'].default_value, bump.inputs['Distance'].default_value = 0.8, 0.006
        l.new(f, bump.inputs['Height']); l.new(bump.outputs[0], b.inputs['Normal']); l.new(out, b.inputs['Base Color']); b.inputs['Metallic'].default_value, b.inputs['Roughness'].default_value = 0.85, 0.32; return
    if kind in ('Eye', 'Thread'):
        l.new(col.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = 0.22 if kind == 'Eye' else 0.8; return
    add = N('ShaderNodeMath'); add.operation = 'MULTIPLY_ADD'; l.new(fine, add.inputs[0]); add.inputs[1].default_value = 0.75; l.new(big, add.inputs[2])
    mr = N('ShaderNodeMapRange')
    for k, v in (('From Min', 0.5), ('From Max', 1.25), ('To Min', 0.62), ('To Max', 1.35)): mr.inputs[k].default_value = v
    l.new(add.outputs[0], mr.inputs[0]); s = N('ShaderNodeVectorMath'); s.operation = 'SCALE'; l.new(out, s.inputs[0]); l.new(mr.outputs[0], s.inputs['Scale']); l.new(s.outputs[0], b.inputs['Base Color'])
    bump = N('ShaderNodeBump'); bump.inputs['Strength'].default_value, bump.inputs['Distance'].default_value = 0.65, 0.0035; h = fine
    if kind in ('Wood', 'Vinyl', 'Leather'):  # corduroy
        w = N('ShaderNodeTexWave'); w.bands_direction = 'Z' if kind != 'Wood' else 'Y'; w.inputs['Scale'].default_value, w.inputs['Distortion'].default_value = 34, 0.3; l.new(way, w.inputs['Vector'])
        a = N('ShaderNodeMath'); a.operation = 'MULTIPLY_ADD'; l.new(w.outputs[1], a.inputs[0]); a.inputs[1].default_value = 0.9; l.new(fine, a.inputs[2]); h = a.outputs[0]
    l.new(h, bump.inputs['Height']); l.new(bump.outputs[0], b.inputs['Normal'])
    b.inputs['Roughness'].default_value = 1.0; b.inputs['Specular IOR Level'].default_value = 0.1
    if kind != 'Paper': b.inputs['Sheen Weight'].default_value = 0.35; b.inputs['Sheen Roughness'].default_value = 0.45; l.new(out, b.inputs['Sheen Tint'])


def fuzz(obs, many=16000, long=0.0034):
    """Fluff that stands off the felt."""
    for o in obs:
        if len(o.data.polygons) < 200 or Q < 0.3: continue
        md = o.modifiers.new('fuzz', 'PARTICLE_SYSTEM'); s = md.particle_system.settings
        s.type = 'HAIR'; s.count = many; s.hair_step = 2; s.display_step = 2; s.render_step = 2; s.use_advanced_hair = True; s.hair_length = long; s.brownian_factor = 0.0025; s.factor_random = 0.0015; s.use_modifier_stack = False
        s.root_radius, s.tip_radius, s.radius_scale = 1.0, 0.5, 0.00042
        s.material = 1 + next((i for i, m in enumerate(o.data.materials) if m.name in ('Skin', 'Shirt', 'Cloth', 'Hair')), 0)
        # nothing but the felt has any: not the thread, not the eyes
        vg = o.vertex_groups.new(name='felt'); ok = {i for i, m in enumerate(o.data.materials) if m.name in ('Skin', 'Shirt', 'Cloth', 'Hair')}
        vg.add(list({i for q in o.data.polygons if q.material_index in ok for i in q.vertices}), 1.0, 'REPLACE'); md.particle_system.vertex_group_density = 'felt'
    return obs


def yarn(p, pts, col, r=0.0065):
    p.pipe(pts, r, 'Hair', col, seg=7, smooth_path=3)


def head(who):
    """A mouth that a hand could open, ping-pong balls for eyes."""
    p = Piece('Head'); p.part = 'Head'; skin = SKINS[who]; stern = who == 'officer'
    wide, tall = (0.128, 0.150) if not stern else (0.138, 0.140)
    dome(p, (0, 0.0, 0), (wide, tall, 0.122), -0.040, 'Skin', skin, ('Cloth', '#5a1418'))
    jaw = Matrix.Translation(G(0, -0.046, -0.085)) @ E(pitch=17 if not stern else 7) @ Matrix.Translation(-G(0, -0.046, -0.085))
    dome(p, (0, -0.050, 0), (wide * 0.97, 0.078, 0.120), 0.004, 'Skin', skin, ('Cloth', '#5a1418'), m=jaw, keep=-1)
    p.ball(G(0, -0.046, 0.045), (0.050, 0.055, 0.010), 'Cloth', '#e8707a', seg=16, m=jaw)
    for s in (-1, 1):
        x, y, z = 0.048 * s, 0.070 if not stern else 0.058, 0.098
        p.ball(G(x, y, z), (0.040, 0.040, 0.042) if not stern else (0.034, 0.034, 0.034), 'Eye', '#fbf7ea', seg=26)
        if not stern: p.ball(G(x - 0.004 * s, y - 0.004, z + 0.0365), (0.0125, 0.006, 0.0125), 'Eye', '#15110f', seg=16)
        else:
            p.ball(G(x - 0.003 * s, y - 0.006, z + 0.0305), (0.0115, 0.006, 0.0115), 'Eye', '#15110f', seg=16)
            dome(p, (x, y, z), (0.0385, 0.0385, 0.0385), 0.006, 'Skin', '#b85c56', m=Matrix.Translation(G(x, y, z)) @ E(roll=-12 * s, pitch=10) @ Matrix.Translation(-G(x, y, z)))
        p.ball(G(wide * 1.0 * s, 0.0, -0.005), (0.016, 0.022, 0.030), 'Skin', skin, seg=14)
        p.soft([((0.018 * s, y + (0.066 if not stern else 0.040), 0.108), (0.078 * s, y + (0.046 if not stern else 0.052), 0.092), 0.0085, 0.0075)], 'Hair', '#6d3d1c' if not stern else '#33231a', voxel=0.004, faces=300)
    p.ball(G(0, 0.018, 0.128), (0.028, 0.028, 0.025) if not stern else (0.034, 0.036, 0.030), 'Skin', '#d6503f' if not stern else '#c4574f', seg=20)
    rnd = random_
    if not stern:  # a headband, and hair that is short only in front
        tree = tree_of(p)
        for k in range(120):
            a = math.tau * k / 120 + rnd.uniform(-.03, .03); back = max(0, -math.cos(a)); side = abs(math.sin(a)); front = math.cos(a) > 0.55
            r = lambda f: (wide * f * math.sin(a), 0.123 * f * math.cos(a))
            x0, z0 = r(0.35); x1, z1 = r(1.03); x2, z2 = r(1.15 + rnd.uniform(0, .06)); x3, z3 = r(1.10 + rnd.uniform(-.04, .08))
            top = 0.150; low = 0.088 if front else 0.05 - 0.02 * side
            pts = [(x0, top + 0.006, z0), ((x0 + x1) / 2, top * 0.97, (z0 + z1) / 2), (x1, 0.095 if not front else 0.120, z1)]
            if front: pts[2] = (x1 * 0.93, 0.112, z1 * 0.90)
            else: pts += [(x2, low, z2), (x3, -0.06 - 0.08 * back + rnd.uniform(-.02, .02) if side < 0.97 or back > 0.1 else 0.0, z3)]
            yarn(p, pts, mix('#8a4d20', '#c07a35', rnd.random()))
        ring = [onto(tree, (0, 0.100, 0), (math.sin(t), 0, math.cos(t))) for t in [math.tau * i / 40 for i in range(41)]]
        p.lathe([(1.0, -0.014), (1.05, -0.010), (1.05, 0.010), (1.0, 0.014)], 'Shirt', RED, m=Matrix.Translation(G(0, 0.108, 0)) @ Matrix.Diagonal((wide * 0.80, 0.123 * 0.80, 1, 1)), seg=40, caps=False)
        for s in (-1, 1):
            for k in range(5): yarn(p, [(0.004 * s, -0.012 - 0.003 * k, 0.126), (0.030 * s, -0.014 - 0.004 * k, 0.122), (0.058 * s, -0.030 - 0.005 * k, 0.104)], mix('#8a4d20', '#c07a35', rnd.random()), 0.005)
        for x, y, z in ((0.085, 0.05, 0.085), (-0.095, 0.02, 0.075), (0.088, 0.0, 0.090)): p.ball(G(x, y, z), (0.0075, 0.0075, 0.012), 'Eye', '#8fd0ee', seg=12)  # sweat, in beads
    else:
        for s in (-1, 1):
            for k in range(9): yarn(p, [(0.003 * s, -0.008 - 0.003 * k, 0.130 + 0.002 * (k % 3)), (0.040 * s, -0.010 - 0.004 * k, 0.126), (0.076 * s, -0.040 - 0.005 * k, 0.096), (0.082 * s, -0.062 - 0.004 * k, 0.088)], mix('#241712', '#4a3020', rnd.random()), 0.0065)
        for k in range(70):
            a = math.tau * k / 70
            if math.cos(a) > 0.45: continue
            yarn(p, [(wide * 0.98 * math.sin(a), 0.085, 0.122 * math.cos(a) * 0.98), (wide * 1.05 * math.sin(a), 0.02, 0.122 * 1.06 * math.cos(a)), (wide * 1.02 * math.sin(a), -0.02, 0.122 * 1.04 * math.cos(a))], mix('#241712', '#4a3020', rnd.random()))
    return p


def hat():
    p = Piece('Hat'); p.part = 'Hat'
    felt = '#a5834c'; m = M(0, 0.075, -0.006, 7, 0, 0)
    p.lathe([(0.0, 0.034), (0.110, 0.024), (0.170, 0.008), (0.222, 0.000), (0.230, 0.006), (0.222, 0.013), (0.170, 0.021), (0.122, 0.034), (0.118, 0.060), (0.112, 0.105), (0.092, 0.142), (0.045, 0.160), (0.0, 0.158)], 'Cloth', felt, m=m, seg=56, caps=False, smooth=60, wave=lambda a, t: 1 - 0.16 * max(0, math.cos(4 * a + math.pi)) * max(0, (t - 0.62) / 0.38))
    p.lathe([(0.1255, 0.032), (0.1225, 0.062)], 'Shirt', BLUE, m=m, seg=40, caps=False)
    stitches(p, [m @ Vector((0.211 * math.cos(a), 0.211 * math.sin(a), 0.0165)) for a in [math.tau * i / 90 for i in range(91)]], '#f0dfb4')
    star = m @ Matrix.Translation((0, -0.118, 0.086)) @ kit.turn(78, 0, 0); badge(p, star, 0.030)
    return p


def badge(p, m, r, col='#f2c23e'):
    """A star of yellow felt; it looks along its own +z."""
    v = [(0, 0, 0.006)] + [((r if i % 2 == 0 else r * 0.48) * math.sin(math.pi * i / 5), (r if i % 2 == 0 else r * 0.48) * math.cos(math.pi * i / 5), 0.003) for i in range(10)]
    w = [(x, y, -0.004) for x, y, _ in v[1:]]
    p.mesh([m @ Vector(q) for q in v + w], [(0, 1 + (i + 1) % 10, 1 + i) for i in range(10)] + [(1 + i, 1 + (i + 1) % 10, 11 + (i + 1) % 10, 11 + i) for i in range(10)], 'Cloth', col, smooth=0)


def torso(who):
    p = Piece('Torso'); p.part = 'Torso'; col = COATS[who]
    p.soft([((0, 0.05, 0), (0.185, 0.14, 0.155)), ((0, 0.24, 0.012), (0.190, 0.20, 0.150)), ((0, 0.42, 0), (0.150, 0.12, 0.112)), ((0, 0.46, 0), (0, 0.56, 0), 0.070, 0.060)], 'Shirt', col, voxel=0.011, faces=5000)
    tree = tree_of(p)
    if who == 'driver':
        rnd = __import__('random').Random(8); spots = []
        for _ in range(400):
            a, y = rnd.uniform(-2.2, 2.2), rnd.uniform(0.05, 0.47)
            if any((Vector((a * 0.17, y)) - q).length < 0.088 for q in spots): continue
            spots.append(Vector((a * 0.17, y))); m = onto(tree, (0, y, 0), (math.sin(a), 0, math.cos(a)), 0.001)
            if m: flower(p, m, rnd.uniform(0.030, 0.038), rnd.choice(('#fff2d8', '#ffd24a', '#fff2d8')), '#ff8a2a')
        for s in (-1, 1): p.soft([((0.02 * s, 0.50, 0.085), (0.085 * s, 0.525, 0.030), 0.018, 0.020), ((0.02 * s, 0.50, 0.085), (0.052 * s, 0.445, 0.112), 0.016, 0.022)], 'Shirt', '#c92a22', voxel=0.008, faces=500)
    else:
        front = lambda x, y, out=0.002: onto(tree, (x, y, 0), (0, 0, 1), out)
        badge(p, front(-0.082, 0.385), 0.042)
        for y in (0.45, 0.40, 0.35, 0.30, 0.25, 0.20, 0.15): p.ball((0, 0, 0), (0.021 if y > 0.2 else 0.026, 0.032, 0.009), 'Shirt', BLUE, seg=14, m=front(0, y))
        p.ball((0, 0, 0), (0.024, 0.018, 0.016), 'Shirt', '#2456c4', seg=14, m=front(0, 0.485))
        q = front(0.085, 0.33); p.box((0, 0, 0), (0.080, 0.080, 0.008), 'Cloth', '#ab8c52', bevel=0.004, m=q); stitches(p, [q @ Vector(v) for v in ((-0.033, 0.033, 0.0045), (-0.033, -0.033, 0.0045), (0.033, -0.033, 0.0045), (0.033, 0.033, 0.0045), (-0.033, 0.033, 0.0045))], '#f0dfb4')
        for s in (-1, 1): p.soft([((0.02 * s, 0.515, 0.080), (0.085 * s, 0.535, 0.030), 0.016, 0.018), ((0.02 * s, 0.515, 0.080), (0.050 * s, 0.465, 0.110), 0.015, 0.020)], 'Cloth', '#ab8c52', voxel=0.008, faces=500)
        p.lathe([(0.178, 0.0), (0.186, 0.006), (0.186, 0.048), (0.178, 0.054)], 'Leather', '#2a201a', c=G(0, 0.035, 0.006), seg=36, caps=False, wave=lambda a, t: 1 - 0.17 * abs(math.sin(a)))
    return p


def driver(): return {'Torso': torso('driver'), 'Head': head('driver')}
def officer(): return {'Torso': torso('officer'), 'Head': head('officer'), 'Hat': hat()}


def mitt(who, pose):
    def sleeve(p):
        col = COATS[who]; r = kit.turn(90, 0, 0)
        p.lathe([(0.0, -0.066), (0.050, -0.066), (0.060, -0.058), (0.062, -0.030), (0.060, -0.006), (0.052, 0.000), (0.040, -0.002)], 'Shirt', col, m=r, seg=30, caps=False)
        stitches(p, [r @ Vector((0.0625 * math.cos(a), 0.0625 * math.sin(a), -0.016)) for a in [math.tau * i / 40 for i in range(41)]], '#fff2d8')
    p = hand('Hand', pose, SKINS[who], fat=0.0172, sleeve=None)
    if pose in ('Open', 'Wave', 'Point'): seam(p, '#8a3f1c' if who == 'driver' else '#7d2f35', plane=((0, 0.002, 0), (0, 1, 0)), r=0.0018, long=0.009, gap=0.007)
    sleeve(p)
    return p


package = props.package


def beam(at_, way, who):
    way = Vector(way).normalized(); at_ = Vector(at_)
    return lamp('SPOT', at_ + way * 0.22, 10 if who == 'officer' else 7, '#ffeec4', at_ + way, 0.03, 50)


def backdrop():
    """Stars and a moon of felt, hung up on threads."""
    p = Piece('Sky'); p.part = 'Sky'; rnd = __import__('random').Random(12)
    for k in range(90):
        a = math.radians(rnd.uniform(-85, 200)); d = rnd.uniform(24, 34); y = rnd.uniform(4.5, 24) if k % 2 else rnd.uniform(3, 12); at_ = Vector((math.sin(a) * d, y, math.cos(a) * d))
        m = Matrix.Translation(G(*at_)) @ (G(0, 1.3, 0) - G(*at_)).to_track_quat('Z', 'Y').to_matrix().to_4x4() @ kit.turn(0, 0, 0) @ Matrix.Rotation(rnd.uniform(-.4, .4), 4, 'Z')
        r = rnd.uniform(0.35, 0.75); badge(p, m @ kit.scale(1) , r, '#ffe9a0'); p.tube([G(*at_), G(at_.x, 40, at_.z)], 0.018, 'Thread', '#aeb6d6', seg=4)
    a = math.radians(-24); at_ = Vector((math.sin(a) * 36, 11.5, math.cos(a) * 36)); m = Matrix.Translation(G(*at_)) @ (G(0, 1.3, 0) - G(*at_)).to_track_quat('Z', 'Y').to_matrix().to_4x4()
    p.ball((0, 0, 0), (2.6, 2.6, 0.35), 'Moon', '#ffe9b0', seg=48, m=m)
    for x, y, r in ((-0.9, 0.7, 0.5), (0.8, 1.1, 0.32), (0.5, -0.9, 0.62), (-0.7, -1.2, 0.28)): p.ball((x, y, 0.32), (r, r, 0.08), 'Moon', '#e8c884', seg=24, m=m)
    stitches(p, [m @ Vector((2.35 * math.cos(t), 2.35 * math.sin(t), 0.20)) for t in [math.tau * i / 120 for i in range(121)]], '#a8782f', r=0.03, long=0.26, gap=0.18)
    return shown(p)


def light():
    from_game('Bridge', ('Bridge', 'Banks', 'River'), keep=lambda c: c.length < 90); backdrop()
    sky([(-1, '#1c2550'), (0, '#3a4a92'), (0.25, '#2c3a80'), (1, '#1a2358')]).inputs[1].default_value = 0.55
    lamp('SUN', (0, 0, 0), 0.9, '#a8bcff', (0.55, -0.7, -0.55), 0.06)
    lamp('POINT', (0.02, 1.38, 0.20), 13, '#ffd2a0', size=0.12)
    lamp('SPOT', (-1.9, 2.5, -1.6), 70, '#ffe6c4', (-1.15, 1.2, 0.7), 0.25, 60); lamp('SPOT', (-0.2, 1.9, 1.9), 26, '#ffe2bc', (-1.15, 1.2, 0.7), 0.2, 40)
    lamp('SPOT', (-2.6, 1.7, -4.6), 260, '#ff3a30', (-0.9, 1.1, 0.5), 0.25, 60); lamp('SPOT', (1.9, 1.9, -4.8), 260, '#3a6cff', (0.0, 1.2, 0.4), 0.25, 60)
    p = Piece('Seams'); p.part = 'Seams'  # where the car is sewn together
    for y, x in ((1.012, -0.835), (0.62, -0.842)): stitches(p, [G(x + 0.006, y, z) for z in steps(-0.2, 1.1, 40)], '#ffe2b0', r=0.0028, long=0.018, gap=0.014)
    stitches(p, [G(-0.918 + 0.02, 1.048, z) for z in steps(-1.2, 1.12, 60)], '#ffe2b0', r=0.003, long=0.02, gap=0.016)
    shown(p)


def draw(path, samples):
    for o in bpy.data.objects:
        if o.type == 'MESH' and not o.hide_render and o.name.split('.')[0] in ('Hand', 'Head', 'Torso', 'Hat') and not o.particle_systems: fuzz([o])
    render(path, samples=samples, exposure=0.8)


GLOWS['Moon'] = 1.0
if __name__ == '__main__':
    kit.clear(); made_of(cloth); (clip if 'clip' in sys.argv else pictures)(sys.modules[__name__], '1-felt', 48)
