"""The beach: one moment of the game, and the two players up close. looks.py says how it is lit, painted and finished."""
import math, os, random
import bpy, numpy as np
from mathutils import Matrix, Vector
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter, zoom
import people, poses, store

HERE = os.path.dirname(os.path.abspath(__file__))
BLUE, RED = (.08, .42, .86), (.90, .18, .15)
T, R = Matrix.Translation, lambda d, a='Z': Matrix.Rotation(math.radians(d), 4, a)
lin = lambda c: tuple(x / 12.92 if x < .04045 else ((x + .055) / 1.055) ** 2.4 for x in c)
shore = lambda x: 4.9 + .5 * np.sin(x * .45 + 1) + .2 * np.sin(x * 1.3)
FLAT = False


def noise(shape, cell, seed):
    r = np.random.default_rng(seed); h, w = shape
    n = r.random((h // cell + 3, w // cell + 3)); n = zoom(n, cell, order=3)[:h, :w]
    return n


def material(name, color=(1, 1, 1), rough=.5, coat=0, vertex=False, image=None, metal=0, bump=0, alpha=None, glass=False, emit=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; p = t.nodes['Principled BSDF']
    p.inputs['Base Color'].default_value = (*lin(color), 1); p.inputs['Roughness'].default_value = 1 if FLAT else rough
    p.inputs['Metallic'].default_value = 0 if FLAT else metal; p.inputs['Coat Weight'].default_value = 0 if FLAT else coat
    if FLAT: p.inputs['Specular IOR Level'].default_value = 0
    if vertex:
        a = t.nodes.new('ShaderNodeVertexColor'); a.layer_name = 'Col'; t.links.new(a.outputs[0], p.inputs['Base Color'])
    if image is not None:
        a = np.ones((*image.shape[:2], 4), np.float32); a[..., :image.shape[2]] = np.clip(image, 0, 1)
        im = bpy.data.images.new(name, a.shape[1], a.shape[0], alpha=True); im.pixels.foreach_set(a[::-1].ravel())
        x = t.nodes.new('ShaderNodeTexImage'); x.image = im; x.extension = 'EXTEND'
        t.links.new(x.outputs[0], p.inputs['Base Color'])
        if image.shape[2] == 4: t.links.new(x.outputs[1], p.inputs['Alpha'])
    if bump and not FLAT:
        n = t.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = 260; n.inputs['Detail'].default_value = 3
        g = t.nodes.new('ShaderNodeTexCoord'); t.links.new(g.outputs['Object'], n.inputs['Vector'])
        b = t.nodes.new('ShaderNodeBump'); b.inputs['Strength'].default_value = bump; b.inputs['Distance'].default_value = .01
        t.links.new(n.outputs[0], b.inputs['Height']); t.links.new(b.outputs[0], p.inputs['Normal'])
    if glass:
        if FLAT: p.inputs['Alpha'].default_value = alpha or .3
        else: p.inputs['Transmission Weight'].default_value = 1; p.inputs['Roughness'].default_value = .02; p.inputs['IOR'].default_value = 1.12
    elif alpha is not None: p.inputs['Alpha'].default_value = alpha
    if emit: p.inputs['Emission Color'].default_value = (*lin(color), 1); p.inputs['Emission Strength'].default_value = emit
    return m


def obj(o, mat, smooth=True, m=None):
    o.data.materials.append(mat)
    if smooth: o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons))
    if m is not None: o.matrix_world = m
    return o
def cyl(at, r, h, mat, r2=None, m=None, seg=64):
    bpy.ops.mesh.primitive_cone_add(vertices=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
    o = obj(bpy.context.object, mat, True, (m or Matrix()) @ T(at)); o.data.set_sharp_from_angle(angle=.7); return o
def box(at, size, mat, m=None, bevel=.012):
    bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.object
    for v in o.data.vertices: v.co = [a * b for a, b in zip(v.co, size)]
    if bevel: b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = 3
    return obj(o, mat, False, (m or Matrix()) @ T(at))
def torus(at, r, t, mat, m=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=t, major_segments=72, minor_segments=12); return obj(bpy.context.object, mat, True, (m or Matrix()) @ T(at))
def ball(at, r, mat, stretch=(1, 1, 1), m=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=r); return obj(bpy.context.object, mat, True, (m or Matrix()) @ T(at) @ Matrix.Diagonal((*stretch, 1)))
def rod(a, b, r, mat):
    a, b = Vector(a), Vector(b); return cyl((0, 0, 0), r, (b - a).length, mat, m=T((a + b) / 2) @ (b - a).to_track_quat('Z', 'Y').to_matrix().to_4x4(), seg=20)


def height(x, y):
    d = y - shore(x)
    return np.where(d < 0, .02 - .055 * d, .02 - .13 * d) + .035 * np.sin(x * 1.7 + y * .8) * np.sin(y * 1.9 - x * .5) * np.clip(-d - .8, 0, 1)
def on(x, y): return float(max(height(np.float64(x), np.float64(y)), 0))


def sheet(name, x0, x1, y0, y1, step, z, mat):
    xs, ys = np.arange(x0, x1 + step, step), np.arange(y0, y1 + step, step); X, Y = np.meshgrid(xs, ys)
    v = np.stack([X, Y, z(X, Y)], -1).reshape(-1, 3); n = len(xs)
    i = (np.arange(len(ys) - 1)[:, None] * n + np.arange(n - 1)).ravel()
    f = np.stack([i, i + 1, i + n + 1, i + n], -1)
    me = bpy.data.meshes.new(name); me.from_pydata(v.tolist(), [], f.tolist())
    uv = np.stack([(X - xs[0]) / (xs[-1] - xs[0]), (Y - ys[0]) / (ys[-1] - ys[0])], -1).reshape(-1, 2)
    me.uv_layers.new(name='uv').data.foreach_set('uv', uv[f.ravel()].astype(np.float32).ravel())
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); return obj(o, mat)


def ground(look, trail):
    c = look['colors']; px = 60; x0, x1, y0, y1 = -18, 18, -9, 12
    h, w = (y1 - y0) * px, (x1 - x0) * px
    X, Y = np.meshgrid(np.linspace(x0, x1, w), np.linspace(y1, y0, h)); d = Y - shore(X)
    sand, wet = np.array(c['sand']), np.array(c['wet'])
    n = noise((h, w), 90, 1) * .6 + noise((h, w), 24, 2) * .4
    im = sand * (1 + .10 * (n[..., None] - .5))
    k = np.clip((d + 1.0 + .5 * (noise((h, w), 70, 3) - .5)) / .25, 0, 1)
    for a, b in zip(trail, trail[1:]):  # what has been spilled on the way
        rng = random.Random(str(a))
        for i in range(int(math.dist(a, b) * 3.2)):
            t = rng.random(); u, v, r = a[0] + (b[0] - a[0]) * t + rng.gauss(0, .13), a[1] + (b[1] - a[1]) * t + rng.gauss(0, .13), rng.uniform(.05, .17)
            k = np.maximum(k, np.clip((r - np.hypot(X - u, (Y - v) * 1.15) * (1 + .25 * np.sin(np.arctan2(Y - v, X - u) * 5 + i))) / .03, 0, 1) * .9)
        for i in range(int(math.dist(a, b) / .42)):  # and footprints
            t = (i + .5) * .42 / math.dist(a, b); s = .1 if i % 2 else -.1; dx, dy = (b[0] - a[0]), (b[1] - a[1]); q = math.hypot(dx, dy); dx, dy = dx / q, dy / q
            u, v = a[0] + dx * q * t - dy * s, a[1] + dy * q * t + dx * s
            l, m = (X - u) * dx + (Y - v) * dy, -(X - u) * dy + (Y - v) * dx
            im = im * (1 - .30 * np.clip((1 - np.hypot(l / .14, m / .06)) * 4, 0, 1))[..., None]
    im = im * (1 - k[..., None]) + wet * k[..., None]
    sheet('sand', x0, x1, y0, y1, .12, height, material('sand', image=im, rough=.95, bump=.5))

    px = 70; y0, y1 = 3, 23; h, w = (y1 - y0) * px, (x1 - x0) * px
    X, Y = np.meshgrid(np.linspace(x0, x1, w), np.linspace(y1, y0, h)); d = Y - shore(X)
    f = lambda lo, hi: np.clip((d - lo) / (hi - lo), 0, 1)[..., None]
    a, b, e = (np.array(c[k]) for k in ('shallow', 'sea', 'deep'))
    im = a + (b - a) * f(.4, 5) + (e - b) * f(5, 15)
    wob = .35 * (noise((h, w), 110, 5) - .5) + .12 * (noise((h, w), 26, 6) - .5)
    lace = noise((h, w), 16, 7) * .5 + noise((h, w), 34, 8) * .5
    foam = np.zeros((h, w))
    for at, wide, hole in ((.12, .17, .0), (.62, .09, .45), (1.75, .15, .40), (3.5, .13, .47), (5.9, .12, .50), (9, .12, .53), (13, .12, .55)):
        z = np.abs(d + wob * (1 + at * .25) - at) / wide
        foam = np.maximum(foam, np.clip((1 - z) * 5, 0, 1) * np.clip((lace - hole) * 14, 0, 1))
        tail = np.clip((d + wob - at) / (wide * 7), 0, 1); foam = np.maximum(foam, .55 * np.where(d + wob > at, 1 - tail, 0) * (np.abs(lace - .5) < .035) * (at < 6))
    im = im * (1 - foam[..., None]) + np.array(c['foam']) * foam[..., None]
    alpha = np.clip((d + wob + .02) / .05, 0, 1) * np.clip(.62 + .3 * d + foam, 0, 1)
    wave = lambda x, y: .02 + .035 * np.sin((y - .25 * np.sin(x * .6)) * 2.1) * np.clip((y - shore(x)) / 3, 0, 1) + .012 * np.sin(x * 3 + y * 5) * np.clip((y - shore(x)) / 2, 0, 1)
    sheet('sea', x0, x1, y0, y1, .1, wave, material('sea', image=np.concatenate([im, alpha[..., None]], -1), rough=.12, coat=.3))
    # out to the horizon, paler and calmer the further it is
    fx, fy = np.meshgrid(np.linspace(-1, 1, 1500), np.linspace(1, 0, 1500)); fy = 14 + 700 * fy ** 3
    n = noise((1500, 1500), 60, 41) * .5 + noise((1500, 1500), 9, 42) * .5
    streak = np.clip((np.repeat(noise((1500, 100), 5, 43), 15, 1) * .75 + n * .25 - .60) * 9, 0, 1) * np.clip(1 - (fy - 14) / 300, .15, 1)
    im = e + (np.array(c['sea']) * .9 + .1 - e) * np.clip((fy - 30) / 350, 0, 1)[..., None] * .8; im = im + (np.array(c['foam']) - im) * (streak * .22)[..., None]
    o = sheet('far', -420, 420, 0, 1, 1, lambda x, y: -.03 + 0 * x, material('far', image=im, rough=.12, coat=.3))
    me = o.data; me.clear_geometry(); ys = 14 + 700 * np.linspace(0, 1, 60) ** 3
    me.from_pydata([(x, y, -.03) for y in ys for x in (-420, 420)], [], [(2 * i, 2 * i + 1, 2 * i + 3, 2 * i + 2) for i in range(59)])
    uv = me.uv_layers.new(name='uv')
    for f in me.polygons:
        for l in f.loop_indices: v = me.loops[l].vertex_index; uv.data[l].uv = (v % 2, (v // 2) / 59)
    land = material('land', c['land'], .9)
    for x, y, r, z in ((-52, 120, 26, .30), (-30, 128, 17, .34), (-84, 116, 30, .42), (62, 150, 22, .20), (88, 150, 30, .30)): ball((x, y, -1), r, land, (1, .5, z))


def text_board(lines, size, bg, fg, font):
    im = Image.new('RGB', size, tuple(int(v * 255) for v in bg)); d = ImageDraw.Draw(im); w, h = size
    d.rounded_rectangle((14, 14, w - 14, h - 14), 18, outline=tuple(int(v * 255) for v in fg), width=8)
    for i, (t, s) in enumerate(lines): d.text((w / 2, h * (i + .5) / len(lines) + (8 if i == 0 else -8)), t, fill=tuple(int(v * 255) for v in fg), font=ImageFont.truetype(f'{HERE}/fonts/{font}.ttf', s), anchor='mm')
    a = np.asarray(im, np.float32) / 255; return np.where(a < .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4)


def tank(x, y, trim, full, M):
    """A see-through tank on a stand; full is 0 to 1."""
    z = on(x, y); m = T((x, y, z)); H = 1.75
    for a in range(4): box((.55 * (1 if a % 2 else -1), .55 * (1 if a > 1 else -1), .12), (.14, .14, .34), M['wood'], m)
    cyl((0, 0, .33), .98, .1, M['wood'], m=m); 
    cyl((0, 0, .38 + H * full / 2), .84, H * full, M['water'], m=m)
    if not FLAT: cyl((0, 0, .38 + H / 2), .9, H, M['glass'], m=m)
    P = material('tank' + str(trim), trim, .25, coat=1)
    for h, t in ((.42, .055), (.38 + H, .06)): torus((0, 0, h), .9, t, P, m)
    for i in range(1, 8):  # the scale on its front
        w = .30 if i % 4 == 0 else .16
        for k in range(6):
            a = -math.pi / 2 - w / 2 + w * (k + .5) / 6; box((0, 0, 0), (w / 6 * .93, .012, .022), M['white'], m @ T((math.cos(a) * .905, math.sin(a) * .905, .42 + H * i / 8)) @ Matrix.Rotation(a + math.pi / 2, 4, 'Z'), 0)
    for a in (0, 1.571, 3.1416, 4.712): rod(m @ Vector((math.cos(a + .785) * .9, math.sin(a + .785) * .9, .42)), m @ Vector((math.cos(a + .785) * .9, math.sin(a + .785) * .9, .38 + H)), .022, P)
    box((0, .0, .38 + H + .30), (.04, .04, .6), M['white'], m @ T((.0, .9, 0)))
    f = material('flag' + str(trim), trim, .8); box((.27, .9, .38 + H + .46), (.5, .02, .28), f, m, .004)


def tower(x, y, turn, M):
    """A lifeguard's chair, and the lifeguard."""
    m = T((x, y, on(x, y))) @ R(turn); W = M['white']; h = 1.75
    for a in (-1, 1):
        for b in (-1, 1): rod(m @ Vector((a * .62, b * .55, -.2)), m @ Vector((a * .45, b * .42, h)), .05, W)
    box((0, 0, h), (1.15, 1.05, .08), W, m)
    for i in range(5): box((0, -.55 + .02 * i, .25 + i * .3), (.95 - .06 * i, .06, .07), W, m)
    box((0, .40, h + .55), (.95, .06, .75), M['red'], m); box((0, .1, h + .27), (.9, .6, .07), W, m)
    for a in (-1, 1): box((a * .48, .08, h + .5), (.07, .7, .06), W, m); box((a * .48, -.22, h + .27), (.06, .06, .5), W, m)
    store.put('Pelican', size=1.0, matrix=m @ T((0, .06, h + .30)) @ R(-90))
    store.put('Parasol', size=2.3, matrix=m @ T((.55, .5, h - .45)) @ R(-6, 'Y'))
    torus((0, 0, 0), .24, .07, M['red'], m @ T((0, -.56, 1.15)) @ R(90, 'X'))


def bowl(m, M):
    """A goldfish bowl, brim full, with its owner still in it; m is where its foot stands."""
    o = ball((0, 0, .175), .195, M['bowl'], (1, 1, .92), m)
    for v in o.data.vertices: v.co.z = min(max(v.co.z, -.17), .135)
    if not FLAT:
        g = ball((0, 0, .175), .207, M['glass'], (1, 1, .92), m)
        for v in g.data.vertices: v.co.z = min(max(v.co.z, -.18), .165)
    torus((0, 0, .325), .138, .013, M['rim'], m); torus((0, 0, .012), .10, .012, M['rim'], m)
    store.put('Clownfish', size=.30, matrix=m @ T((.02, -.03, .30)) @ R(-60) @ R(-50, 'Y'))


def drops(points, M, seed=3, n=16, spread=.16, up=.35):
    r = random.Random(seed)
    for p in points:
        for i in range(n):
            s = r.uniform(.010, .034); ball((p[0] + r.gauss(0, spread), p[1] + r.gauss(0, spread), p[2] + abs(r.gauss(0, up))), s, M['splash'], (1, 1, r.uniform(1, 1.8)))


def build(shot, look):
    global FLAT
    FLAT = look['flat']
    M = dict(skin=material('skin', vertex=True, rough=.42, coat=.15), cloth=material('cloth', vertex=True, rough=.75), hair=material('hair', vertex=True, rough=.32), gloss=material('gloss', vertex=True, rough=.1, coat=1),
             wood=material('wood', (.72, .50, .30), .7), white=material('white', (.96, .95, .92), .4), red=material('red', RED, .4), bowl=material('bowl', look['colors']['tank'], .08, coat=1), rim=material('rim', (.86, .95, .97), .1, coat=1), steel=material('steel', (.80, .74, .55), .2, metal=1),
             water=material('water', look['colors']['tank'], .08, coat=1, alpha=None if FLAT else .86), glass=material('glass', (1, 1, 1), glass=True), splash=material('splash', (.88, .97, 1), .05, coat=1))
    trail = [(-.2, 4.8), (.3, 2.6), (-.3, .6), (-1.15, -1.3)]
    ground(look, trail)
    fine = look.get('fine', 1)
    put = lambda n, x, y, turn=0, size=1, dz=0, tilt=(0, 0): store.put(n, (x, y, on(x, y) + dz), turn, size, tilt)
    tank(-4.75, .3, BLUE, .62, M); tank(4.75, .3, RED, .44, M)
    tower(-3.1, 5.0, 14, M)
    # what there is to carry water in, and what there is not
    put('Wheelbarrow', 1.75, .5, 215, 1.7); put('Cool box', -.15, .35, 25, .85); put('Wellington boots', *((.55, -2.5, 20) if shot == 'game' else (-1.62, -1.0, 30)), .52)
    put('Potty', 2.75, -1.65, -25, .55); put('Teapot', -3.3, -1.9, 10, .5); put('Saucepan', -3.15, 1.5, 200, .7)
    put('tabletop/toy_bucket_spade', 3.35, 2.75, 10, .8); put('pirate/pirate_town_sandcastle', .75, 3.3, 0, 1.5)
    put('interior/bath_bathtub_claw', 6.6, 3.1, 25, 1.9); put('farm/farm_tool_bucket_metal', -.75, 3.05, 0, .55)
    put('Beach ball', -6.0, 2.4, 0, .75); put('Crab', *((-1.0, -3.35, 20) if shot == 'game' else (1.62, -1.75, -20)), .6); put('Mug (red)', 3.95, -2.55, 30, .3)
    put('Parasol', 5.0, 4.0, 0, 2.7, tilt=(4, 6)); put('Deckchair', 4.35, 3.6, -30, 1.5); put('Surfboard', -6.5, 3.7, 20, 2.3, -.15, (8, 6))
    put('nature/tree_palm_coconut', -8.1, 3.4, 40, 5.6, -.1); put('nature/tree_palm_bent', 8.3, 4.2, 200, 5.6, -.1)
    put('Pineapple', -5.55, -1.5, 0, .5); put('nature/seashell_starfish', -2.2, -2.9, 30, .32); put('nature/seashell_scallop', 1.75, -2.85, 200, .3)
    put('Rubber duck', .5, 7.6, 220, .8, .0); put('Custom Story Maker/Rowing boat', 5.8, 11.5, 60, 3.4, .0); put('Sea turtle', -.7, 6.5, 200, 1.0, .0)
    towel = np.array([[RED, (.97, .95, .9)][(i // 24) % 2] for i in range(240)], np.float32)[:, None].repeat(120, 1); towel = np.where(towel < .04045, towel / 12.92, ((towel + .055) / 1.055) ** 2.4)
    o = sheet('towel', -.45, .45, -.9, .9, .06, lambda x, y: .02 * np.sin(y * 6 + x * 3), material('towel', image=towel, rough=.95)); o.matrix_world = T((-2.05, 3.0, on(-2.05, 3.0) + .03)) @ R(70) @ R(-2, 'X')
    s = material('sign', image=text_board([('NO TAKING', 96), ('THE WATER', 96)], (640, 320), (.98, .96, .90), RED, look['font']), rough=.6)
    m = T((-.95, 4.35, on(-.95, 4.35) - (0 if shot == 'game' else 9))) @ R(6) @ R(-3, 'Y'); box((0, .04, .5), (.08, .05, 1.2), M['wood'], m)
    o = sheet('board', -.55, .55, -.28, .28, .28, lambda x, y: 0 * x, s); o.matrix_world = m @ T((0, .0, 1.08)) @ R(90, 'X')
    box((0, .025, 1.08), (1.14, .04, .60), M['wood'], m)

    def figure(pose, trim, m):
        people.person(getattr(poses, pose), trim, m, M, fine); q = getattr(poses, pose)
        e, h = Vector(q['er']), Vector(q['hr']); people.ring(e.lerp(h, .86), h - e, .030, .0055, M['steel'], m)
    if shot == 'game':
        a = T((-1.55, -2.1, on(-1.55, -2.1))) @ R(-42); figure('RUN', BLUE, a)
        bowl(a @ T((0, -.43, .90)) @ R(6, 'X'), M)
        drops([a @ Vector((.05, -.52, 1.20))], M, 5, 9, .07, .05); drops([a @ Vector((-.05, .30, .75)), a @ Vector((.05, .55, .35))], M, 8, 11, .10, .14)
        b = T((2.35, 5.65, .0)) @ R(28); figure('WADE', RED, b)
        store.put('Watering can', size=.56, matrix=b @ T((.29, -.03, .51)) @ R(-90) @ R(-12, 'Y'))
        people.paddle(b @ T((-.405, -.19, 1.49)) @ R(-14, 'Y') @ R(18, 'X'), RED, M)
        drops([b @ Vector((.11, -.25, .05)), b @ Vector((-.11, .15, .05))], M, 9, 22, .15, .17); drops([b @ Vector((.29, -.42, .55))], M, 2, 7, .04, .1)
        ringm = material('mark', BLUE, .6, emit=.6)
        torus((0, 0, 0), .46, .022, ringm, T((-1.55, -2.1, on(-1.55, -2.1) + .04)) @ R(-3.2, 'X')); torus((0, 0, 0), .46, .022, material('mark2', RED, .6, emit=.6), T((2.35, 5.65, .05)))
        torus((0, 0, 0), .42, .02, material('pick', (1, .85, .2), .6, emit=1), T((.55, -2.5, on(.55, -2.5) + .03)))
        eye, to, lens = Vector((0, -10.3, 4.5)), Vector((0, 2.75, .98)), 29
    else:
        a = T((-.56, -1.2, on(-.56, -1.2))) @ R(12); figure('LAUGH', BLUE, a)
        people.paddle(a @ T((-.35, -.115, .955)) @ R(196, 'Y') @ R(-12, 'X'), BLUE, M)
        b = T((.62, -1.12, on(.62, -1.12))) @ R(-12); figure('HUG', RED, b)
        bowl(b @ T((0, -.36, .93)), M)
        eye, to, lens = Vector((.03, -6.0, 1.72)), Vector((.03, -1.1, 1.31)), 44
    c = bpy.data.cameras.new('c'); c.lens = lens; o = bpy.data.objects.new('c', c); bpy.context.scene.collection.objects.link(o)
    o.location = eye; o.rotation_euler = (to - eye).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.camera = o
    return o
