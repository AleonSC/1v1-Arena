"""Look 2: a toy set. Smooth, shiny vinyl in candy colours, small faces, and big white gloves."""
from common import *
HEAD, SKIP = 1.0, ()
SKINS = {'driver': '#ffc7a6', 'officer': '#b0714f'}
COATS = {'driver': '#ff4438', 'officer': '#2f6bff'}
# What the car and the bridge become: a colour for each kind of surface, light or dark as the game has it there.
PALETTE = {'Paint': ('#2fd0b5', 0.33), 'Wood': ('#ff9d4d', 0.16), 'Vinyl': ('#8a66f0', 0.13), 'Leather': ('#6f4fd8', 0.16), 'Carpet': ('#4c3592', 0.05), 'Chrome': ('#fff0d8', 0.55), 'Metal': ('#8f7bea', 0.22), 'Rubber': ('#33246e', 0.02),
           'Tar': ('#54439e', 0.06), 'Gravel': ('#6a55b8', 0.2), 'Earth': ('#3f8f8a', 0.12), 'Grass': ('#35a08c', 0.10), 'Leaf': ('#2fae8e', 0.1), 'Rust': ('#8f7bea', 0.2), 'Bark': ('#5b3f96', 0.1), 'Paper': ('#ffb84a', 0.27), 'Skin': None}
GLOWS = {'Glow': 1.6, 'Head': 9, 'Dial': 1.8, 'Red': 9, 'Blue': 9, 'Tail': 5, 'Lens': 6, 'Moon': 1.15}
SOFT = ('Carpet', 'Tar', 'Earth', 'Grass', 'Gravel')


def plastic(kind, t):
    n, l = t.nodes, t.links; b = next(x for x in n if x.type == 'BSDF_PRINCIPLED'); N = n.new
    col = N('ShaderNodeVertexColor'); col.layer_name = 'Col'; out = col.outputs[0]
    if kind in GLOWS:
        b.inputs['Base Color'].default_value = (0, 0, 0, 1); l.new(out, b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = GLOWS[kind]; return
    if PALETTE.get(kind):
        c, mean = PALETTE[kind]; bw, mr, s = N('ShaderNodeRGBToBW'), N('ShaderNodeMapRange'), N('ShaderNodeVectorMath'); s.operation = 'SCALE'
        for k, v in (('From Min', 0), ('From Max', mean * 1.6), ('To Min', 0.35), ('To Max', 1.12)): mr.inputs[k].default_value = v
        s.inputs[0].default_value = lin(c)[:3]; l.new(out, bw.inputs[0]); l.new(bw.outputs[0], mr.inputs[0]); l.new(mr.outputs[0], s.inputs['Scale']); out = s.outputs[0]
    else:
        hs = N('ShaderNodeHueSaturation'); hs.inputs['Saturation'].default_value = 1.25; l.new(out, hs.inputs['Color']); out = hs.outputs[0]
        if kind == 'Plain':  # nothing is quite black
            a = N('ShaderNodeVectorMath'); a.operation = 'ADD'; a.inputs[1].default_value = (0.022, 0.014, 0.060); l.new(out, a.inputs[0]); out = a.outputs[0]
    l.new(out, b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = 0.75 if kind in SOFT else 0.08 if kind == 'Eye' else 0.34
    b.inputs['Coat Weight'].default_value = 0.0 if kind in SOFT else 0.18 if kind == 'Skin' else 0.45; b.inputs['Coat Roughness'].default_value = 0.12
    if kind in ('Skin', 'Shirt', 'Hair', 'Cloth'): b.inputs['Subsurface Weight'].default_value = 0.25; b.inputs['Subsurface Radius'].default_value = (0.02, 0.01, 0.008)


def head(who):
    p = Piece('Head'); p.part = 'Head'; skin, cop = SKINS[who], who == 'officer'
    wide = 0.118 if not cop else 0.128
    # A soft brick
    q = [((x * (wide - 0.075), y, z * 0.036), 0.0) for x in (-1, 1) for y in (-0.058, 0.062) for z in (-1, 1)]
    p.soft([(a, (0.078, 0.082, 0.078)) for a, _ in q] + [((0, 0, 0), (wide * 0.92, 0.125, 0.105))] + ([((0, -0.085, 0.030), (0.085, 0.050, 0.075))] if cop else []), 'Skin', skin, voxel=0.008, smooth=14, faces=6000)
    tree = tree_of(p); on = lambda x, y, out=0.0: onto(tree, (x, y, 0), (0, 0, 1), out)
    p.soft([((0, -0.012, 0.112), (0.021, 0.018, 0.020))], 'Skin', mix(skin, '#ff5a4a', 0.35), voxel=0.004, faces=700)
    for s in (-1, 1):
        p.soft([((s * (wide + 0.002), -0.008, -0.004), (0.017, 0.028, 0.024))], 'Skin', skin, voxel=0.005, faces=600)
        if not cop:
            p.ball((0, 0, 0), (0.025, 0.033, 0.010), 'Eye', '#ffffff', seg=26, m=on(0.043 * s, 0.026)); p.ball((-0.004, 0.0, 0.0075), (0.012, 0.016, 0.006), 'Eye', '#1d1440', seg=20, m=on(0.043 * s, 0.024)); p.ball((0.001, 0.007, 0.0128), (0.0042, 0.0042, 0.002), 'Eye', '#ffffff', seg=10, m=on(0.043 * s, 0.024))
            p.soft([((0.020 * s, 0.083, 0.106), (0.066 * s, 0.069, 0.100), 0.0062, 0.0050)], 'Hair', '#c2541a', voxel=0.003, faces=300)
        else:
            p.soft([((0.012 * s, 0.056, 0.110), (0.070 * s, 0.066, 0.102), 0.0085, 0.0065)], 'Hair', '#2a1a4a', voxel=0.004, faces=300)
            m = on(0.047 * s, 0.018, 0.004); p.ball((0, -0.002, 0), (0.038, 0.030, 0.011), 'Eye', '#1b1238', seg=30, m=m); p.ball((-0.010, 0.010, 0.0096), (0.011, 0.0055, 0.002), 'Eye', '#ff8fc0', seg=14, m=m @ Matrix.Rotation(0.5, 4, 'Z'))
    if cop:
        p.pipe([(-0.014, 0.024, 0.124), (0, 0.028, 0.127), (0.014, 0.024, 0.124)], 0.004, 'Eye', '#1b1238', seg=8, smooth_path=2)
        for s in (-1, 1): p.soft([((0.004 * s, -0.040, 0.118), (0.040 * s, -0.046, 0.110), 0.017, 0.014), ((0.040 * s, -0.046, 0.110), (0.066 * s, -0.066, 0.094), 0.013, 0.006)], 'Hair', '#2a1a4a', voxel=0.004, faces=900)
        p.soft([((0, -0.074, 0.114), (0.022, 0.004, 0.006))], 'Hair', '#5a2a30', voxel=0.003, faces=200)
        p.soft([((0, 0.040, -0.030), (wide + 0.008, 0.095, 0.098)), ((wide * 0.97, 0.01, 0.018), (0.014, 0.045, 0.020)), ((-wide * 0.97, 0.01, 0.018), (0.014, 0.045, 0.020))], 'Hair', '#2a1a4a', voxel=0.007, faces=2500)
    else:
        m = on(0, -0.066, 0.001)  # a smile that takes some effort
        p.box((0, 0, 0), (0.076, 0.026, 0.010), 'Eye', '#ffffff', bevel=0.0048, seg=3, m=m)
        for k in (-2, -1, 0, 1, 2): p.box((k * 0.0135, 0, 0.0046), (0.0016, 0.022, 0.0016), 'Eye', '#1d1440', m=m)
        p.box((0, 0, 0.0046), (0.070, 0.0016, 0.0016), 'Eye', '#1d1440', m=m)
        for s in (-1, 1): p.soft([((0.004 * s, -0.036, 0.116), (0.046 * s, -0.042, 0.104), 0.010, 0.004)], 'Hair', '#ff8226', voxel=0.003, faces=600)
        hair = '#ff8226'
        p.soft([((0, 0.105, -0.010), (wide + 0.002, 0.052, 0.112)), ((0, 0.050, -0.062), (wide + 0.010, 0.095, 0.066)), ((0, -0.050, -0.085), (wide - 0.004, 0.085, 0.048)), ((0, -0.125, -0.105), (wide - 0.026, 0.045, 0.036)), ((0.05, 0.125, 0.070), (0.046, 0.034, 0.040)), ((-0.03, 0.130, 0.074), (0.052, 0.034, 0.040)),
                ((wide, 0.035, 0.022), (0.013, 0.050, 0.020)), ((-wide, 0.035, 0.022), (0.013, 0.050, 0.020))], 'Hair', hair, voxel=0.007, smooth=8, faces=4500)
        p.lathe([(1.0, -0.014), (1.07, -0.012), (1.09, 0.0), (1.07, 0.012), (1.0, 0.014)], 'Shirt', COATS['driver'], m=M(0, 0.094, 0.0, -4, 0, 0) @ Matrix.Diagonal((wide * 0.985, 0.111, 1, 1)), seg=44, caps=False, wave=lambda a, t: 1 + 0.045 * math.sin(2 * a) ** 2)
        for x, y in ((0.092, 0.050), (-0.086, 0.000), (0.080, -0.032)): p.ball((0, 0, 0.002), (0.0065, 0.0105, 0.005), 'Eye', '#6fd8ff', seg=14, m=on(x, y))
    return p


def hat():
    p = Piece('Hat'); p.part = 'Hat'; m = M(0, 0.082, -0.006, 6, 0, 0)
    p.lathe([(0.0, 0.030), (0.110, 0.020), (0.170, 0.004), (0.205, 0.000), (0.216, 0.010), (0.205, 0.021), (0.170, 0.026), (0.132, 0.040), (0.126, 0.070), (0.120, 0.112), (0.098, 0.146), (0.050, 0.160), (0.0, 0.160)], 'Shirt', '#ffc64a', m=m, seg=56, caps=False, smooth=70, wave=lambda a, t: 1 - 0.10 * max(0, math.cos(4 * a + math.pi)) * max(0, (t - 0.62) / 0.38))
    p.lathe([(0.130, 0.036), (0.139, 0.042), (0.138, 0.062), (0.126, 0.068)], 'Shirt', COATS['officer'], m=m, seg=44, caps=False)
    p.ball((0, 0, 0), (0.026, 0.026, 0.008), 'Chrome', '#fff0d8', seg=22, m=m @ Matrix.Translation((0, -0.129, 0.088)) @ kit.turn(80, 0, 0))
    return p


def torso(who):
    p = Piece('Torso'); p.part = 'Torso'
    p.soft([((0, 0.04, 0), (0.185, 0.14, 0.155)), ((0, 0.22, 0.008), (0.178, 0.20, 0.145)), ((0, 0.40, 0), (0.128, 0.13, 0.105)), ((0, 0.46, 0), (0, 0.56, 0), 0.060, 0.055)], 'Shirt', COATS['driver'] if who == 'driver' else '#ffc64a', voxel=0.010, smooth=10, faces=6000)
    tree = tree_of(p); on = lambda a, y, out=0.0: onto(tree, (0, y, 0), (math.sin(a), 0, math.cos(a)), out)
    if who == 'driver':
        for a, y, r in ((-0.55, 0.36, 0.036), (0.45, 0.30, 0.042), (-0.25, 0.18, 0.040), (0.85, 0.42, 0.030), (-1.15, 0.24, 0.040), (0.95, 0.15, 0.040), (0.20, 0.06, 0.036), (-1.0, 0.09, 0.036), (1.55, 0.29, 0.040), (-1.75, 0.36, 0.036)): flower(p, on(a, y, 0.001), r, '#fff4dc', '#ffc64a', kind='Shirt', thick=0.006)
    else:
        m = on(0, 0.40, 0.002)
        for y, w in ((0.44, 0.017), (0.38, 0.020), (0.31, 0.024), (0.24, 0.028), (0.17, 0.024)): p.ball((0, 0, 0), (w, 0.046, 0.010), 'Shirt', COATS['officer'], seg=18, m=on(0, y))
        p.ball((0, 0, 0), (0.034, 0.034, 0.010), 'Chrome', '#fff0d8', seg=24, m=on(-0.55, 0.36)); p.ball((0, 0, 0.006), (0.016, 0.016, 0.007), 'Shirt', COATS['officer'], seg=18, m=on(-0.55, 0.36))
        p.lathe([(0.176, 0.0), (0.188, 0.008), (0.188, 0.046), (0.176, 0.054)], 'Rubber', '#17181b', c=G(0, 0.030, 0.004), seg=40, caps=False, wave=lambda a, t: 1 - 0.165 * abs(math.sin(a)))
    return p


def driver(): return {'Torso': torso('driver'), 'Head': head('driver')}
def officer(): return {'Torso': torso('officer'), 'Head': head('officer'), 'Hat': hat()}


def mitt(who, pose):
    def sleeve(p):
        r = kit.turn(90, 0, 0)
        p.lathe([(0.0, -0.034), (0.044, -0.034), (0.057, -0.027), (0.061, -0.014), (0.057, -0.001), (0.044, 0.006), (0.030, 0.006)], 'Shirt', COATS[who], m=r, seg=40, caps=False)
    return hand('Hand', pose, '#fff8ee', fat=0.0205, sleeve=sleeve, voxel=0.0042, faces=6000)


package = props.package


def beam(at_, way, who):
    way = Vector(way).normalized(); at_ = Vector(at_)
    return lamp('SPOT', at_ + way * 0.22, 9 if who == 'officer' else 5, '#fff0c8', at_ + way, 0.03, 50)


def light():
    from_game('Bridge', ('Bridge', 'Banks', 'River'), keep=lambda c: c.length < 110)
    sky([(-1, '#3a2a86'), (0.0, '#ff8f8a'), (0.10, '#e2609e'), (0.30, '#7a3fb4'), (0.65, '#35247e'), (1, '#251a66')], 2.2, 46).inputs[1].default_value = 0.75
    p = Piece('Moon'); p.part = 'Moon'; a = math.radians(-24); at_ = Vector((math.sin(a) * 60, 17, math.cos(a) * 60)); p.ball(G(*at_), (5.2, 5.2, 5.2), 'Moon', '#fff0c0', seg=48); shown(p)
    lamp('SUN', (0, 0, 0), 1.5, '#b79cff', (0.55, -0.7, -0.55), 0.10)
    lamp('POINT', (0.02, 1.38, 0.20), 10, '#ffd9b0', size=0.14)
    lamp('SPOT', (-2.1, 2.5, -1.4), 60, '#ffe6d0', (-1.15, 1.2, 0.7), 0.35, 60); lamp('SPOT', (-0.2, 1.9, 1.9), 24, '#ffe2cc', (-1.15, 1.2, 0.7), 0.25, 40)
    lamp('SPOT', (-2.6, 1.7, -4.6), 260, '#ff3a50', (-0.9, 1.1, 0.5), 0.3, 60); lamp('SPOT', (1.9, 1.9, -4.8), 280, '#3a6cff', (0.0, 1.2, 0.4), 0.3, 60)


def draw(path, samples): render(path, samples=samples, exposure=0.55)


if __name__ == '__main__':
    kit.clear(); made_of(plastic); (clip if 'clip' in sys.argv else pictures)(sys.modules[__name__], '2-vinyl', 48)
