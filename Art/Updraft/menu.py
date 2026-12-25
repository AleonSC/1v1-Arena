"""The picture on the menu, in three layers seen from one eye: the town in the evening (Menu0), the red plane (Menu1) and the
blue one (Menu2). Core/GameArt.cs lays them over each other and lets the planes ride the air.

    python3 menu.py          Menu0-2.png
    python3 menu.py quick    small ones, in the work folder

The things on the roofs are the ones that export.py made.
"""
import math, os, sys
import bpy
import numpy as np
from mathutils import Euler, Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Updraft')
WORK = os.environ.get('UPDRAFT_WORK', os.path.join(HERE, 'work'))
MENU = 1024  # a square, 330 x 330 on the canvas of Core/GameArt.cs, with (0, 0) in its middle; 300 x 240 of it is always seen
RED, BLUE = (0.90, 0.10, 0.07), (0.06, 0.27, 0.92)
SUN = Vector((0.42, 1.0, 0.17)).normalized()  # where it is
EYE = Vector((0, 0, 74))
HAZE = (1.05, 0.50, 0.24)
dice = np.random.RandomState(11)


def nodes(name):
    m = bpy.data.materials.new(name); m.use_nodes = True
    m.node_tree.nodes.clear()
    return m, m.node_tree.nodes, m.node_tree.links


def hazy(m, n, l, shader, far=520.0):
    """The further away, the more it is only evening light."""
    out, mix, air, eye, k = (n.new('ShaderNode' + t) for t in ('OutputMaterial', 'MixShader', 'Emission', 'CameraData', 'Math'))
    k.operation = 'MULTIPLY_ADD'; k.inputs[1].default_value, k.inputs[2].default_value, k.use_clamp = 1 / far, -0.06, True
    top = n.new('ShaderNodeMath'); top.operation = 'MINIMUM'; top.inputs[1].default_value = 0.86
    air.inputs['Color'].default_value = (*HAZE, 1); air.inputs['Strength'].default_value = 0.62
    l.new(eye.outputs['View Distance'], k.inputs[0]); l.new(k.outputs[0], top.inputs[0]); l.new(top.outputs[0], mix.inputs[0])
    l.new(shader, mix.inputs[1]); l.new(air.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], out.inputs['Surface'])
    return m


def picture_of(a, name):
    im = bpy.data.images.new(name, a.shape[1], a.shape[0], float_buffer=True)
    im.colorspace_settings.name = 'Linear Rec.709'
    im.pixels.foreach_set(np.concatenate([a, np.ones((*a.shape[:2], 1))], 2).astype(np.float32).ravel())
    return im


def walls(kind):
    """24 x 24 windows of one kind of house, some with the light on."""
    cell, n = 24, 24
    wall, glass, lit, x0, x1, y0, y1 = (((0.030, 0.036, 0.050), (0.030, 0.050, 0.090), 0.22, 1, 23, 2, 22), ((0.60, 0.44, 0.30), (0.05, 0.05, 0.07), 0.34, 6, 18, 5, 20),
                                        ((0.30, 0.085, 0.045), (0.05, 0.05, 0.07), 0.38, 7, 17, 5, 20), ((0.36, 0.33, 0.31), (0.05, 0.06, 0.09), 0.28, 2, 22, 7, 19))[kind]
    a, e = np.zeros((n * cell, n * cell, 3)), np.zeros((n * cell, n * cell, 3))
    a[:] = wall
    for i in range(n):
        for j in range(n):
            box = (slice(i * cell + y0, i * cell + y1), slice(j * cell + x0, j * cell + x1))
            a[box] = glass
            if dice.rand() < lit:
                e[box] = np.array((1.0, 0.52 + 0.22 * dice.rand(), 0.20 + 0.2 * dice.rand())) * (0.35 + 0.9 * dice.rand())
    m, nn, l = nodes('walls')
    b, col, glow = nn.new('ShaderNodeBsdfPrincipled'), nn.new('ShaderNodeTexImage'), nn.new('ShaderNodeTexImage')
    col.image, glow.image = picture_of(a, 'walls'), picture_of(e, 'light')
    l.new(col.outputs['Color'], b.inputs['Base Color']); l.new(glow.outputs['Color'], b.inputs['Emission Color'])
    b.inputs['Emission Strength'].default_value = 1.1; b.inputs['Roughness'].default_value = 0.35 if kind == 0 else 0.8
    return hazy(m, nn, l, b.outputs[0])


def plain(color, rough=0.9, corners=False, far=520.0):
    m, n, l = nodes('plain')
    b = n.new('ShaderNodeBsdfPrincipled'); b.inputs['Roughness'].default_value = rough
    b.inputs['Base Color'].default_value = (*color, 1)
    if corners:
        c = n.new('ShaderNodeVertexColor'); c.layer_name = 'Col'; l.new(c.outputs['Color'], b.inputs['Base Color'])
    return hazy(m, n, l, b.outputs[0], far)


def solid(verts, faces, mats, which, uvs=None):
    me = bpy.data.meshes.new('m'); me.from_pydata(verts, [], faces)
    for m in mats: me.materials.append(m)
    me.polygons.foreach_set('material_index', which)
    if uvs: me.uv_layers.new(name='uv').data.foreach_set('uv', np.array(uvs, dtype=np.float32).ravel())
    ob = bpy.data.objects.new('m', me); bpy.context.scene.collection.objects.link(ob)
    return ob


def town():
    kinds, tar, rim, green = [walls(k) for k in range(4)], plain((0.10, 0.085, 0.085)), plain((0.16, 0.13, 0.12)), plain((0.09, 0.15, 0.04))
    mats = [*kinds, tar, rim, green]
    v, f, which, uv, roofs = [], [], [], [], []

    def box(x0, y0, z0, x1, y1, z1, side, top, unit=2.6, floor=3.3):
        n = len(v); v.extend([(x, y, z) for z in (z0, z1) for x, y in ((x0, y0), (x1, y0), (x1, y1), (x0, y1))])
        off = dice.randint(0, 24, 2)
        for a, b in ((0, 1), (1, 2), (2, 3), (3, 0)):
            wide = math.dist(v[n + a], v[n + b])
            u, h = round(wide / unit) / 24, round((z1 - z0) / floor) / 24
            f.append((n + a, n + b, n + b + 4, n + a + 4)); which.append(side)
            o = off / 24 + (a * 5 / 24, 0); uv.extend([(o[0], o[1]), (o[0] + u, o[1]), (o[0] + u, o[1] + h), (o[0], o[1] + h)])
        f.append((n + 4, n + 5, n + 6, n + 7)); which.append(top); uv.extend([(0, 0)] * 4)

    pitch, lot = 34.0, 25.0
    for row in range(-1, 15):
        for col in range(-13, 13):
            x, y = col * pitch + 4.5, 18 + row * pitch
            near = abs(x + lot / 2) < 30
            for k in range(dice.randint(1, 3)):
                wide = lot / (k + 1) if k else lot
            parts = 1 if dice.rand() < 0.5 else 2
            for k in range(parts):
                w = lot / parts; x0 = x + k * w; kind = dice.randint(1, 4)
                high = 12 + 26 * dice.rand()
                if not near and dice.rand() < 0.30: high, kind = 42 + 52 * dice.rand() * (1 - row / 20), dice.choice((0, 0, 1, 3))
                if near and row < 3: high = min(high, 26)
                x1, y1 = x0 + w - (1.0 if parts > 1 else 0), y + lot - 5 * dice.rand()
                box(x0, y, 0, x1, y1, high, kind, 4, *((1.8, 3.6) if kind == 0 else (4.2, 3.3) if kind == 3 else (2.6, 3.3)))
                e = 0.5
                for a in ((x0, y, x1, y + e), (x0, y1 - e, x1, y1), (x0, y, x0 + e, y1), (x1 - e, y, x1, y1)):
                    box(a[0], a[1], high, a[2], a[3], high + 0.9, 5, 5)
                if kind == 2 and dice.rand() < 0.5: box(x0 + 1.2, y + 1.2, high, x0 + 4.6, y1 - 1.2, high + 0.6, 5, 6)
                roofs.append(((x0 + x1) / 2, (y + y1) / 2, high, (x1 - x0) / 2, (y1 - y) / 2, kind))
    solid(v, f, mats, which, uv)

    # The streets, with the light of the cars in them, and the water behind.
    m, n, l = nodes('street')
    pos, sep, b = n.new('ShaderNodeNewGeometry'), n.new('ShaderNodeSeparateXYZ'), n.new('ShaderNodeBsdfPrincipled')
    noise, k, mix = n.new('ShaderNodeTexNoise'), n.new('ShaderNodeMath'), n.new('ShaderNodeMix')
    noise.inputs['Scale'].default_value = 1.0; k.operation = 'GREATER_THAN'; k.inputs[1].default_value = 0.64
    l.new(pos.outputs['Position'], noise.inputs['Vector']); l.new(noise.outputs[0], k.inputs[0]); l.new(k.outputs[0], b.inputs['Emission Strength'])
    b.inputs['Base Color'].default_value = (0.10, 0.075, 0.065, 1); b.inputs['Emission Color'].default_value = (1.6, 0.75, 0.28, 1); b.inputs['Roughness'].default_value = 0.8
    hazy(m, n, l, b.outputs[0])
    shore = 18 + 15 * pitch - 6
    solid([(-900, -60, 0), (900, -60, 0), (900, shore, 0), (-900, shore, 0)], [(0, 1, 2, 3)], [m], [0])
    solid([(-6000, shore, -2), (6000, shore, -2), (6000, 6000, -2), (-6000, 6000, -2)], [(0, 1, 2, 3)], [plain((0.10, 0.12, 0.20), 0.25, far=1500.0)], [0])
    hills = [(x, 2600, 60 + 45 * math.sin(x * 0.0031 + 1) + 30 * math.sin(x * 0.0083) + 14 * math.sin(x * 0.023)) for x in range(-3600, 3601, 40)]
    solid([(x, y, -5) for x, y, _ in hills] + hills, [(i, i + 1, i + 1 + len(hills), i + len(hills)) for i in range(len(hills) - 1)], [plain((0.10, 0.07, 0.10), far=3300.0)], [0] * (len(hills) - 1))

    painted = plain((1, 1, 1), 0.6, corners=True)
    models = {}

    def put(name, at, turn, size=1.0):
        if name not in models:
            was = set(bpy.data.objects)
            bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'))
            new = [o for o in bpy.data.objects if o not in was]
            bpy.context.view_layer.update()
            o = next(o for o in new if o.type == 'MESH')
            me = o.data.copy(); me.transform(o.matrix_world); me.materials.clear(); me.materials.append(painted)
            for c in me.color_attributes: c.name = 'Col'
            models[name] = me
            for o in new: bpy.data.objects.remove(o)
        o = bpy.data.objects.new(name, models[name]); bpy.context.scene.collection.objects.link(o)
        o.matrix_world = Matrix.Translation(at) @ Matrix.Rotation(turn, 4, 'Z') @ Matrix.Scale(size, 4)

    for x, y, z, hx, hy, kind in roofs:
        if y > 330: continue
        for k in range(3):
            what = 'Tank Tower Stack Vent Bush Tree'.split() if kind == 2 else 'Tank Stack Vent Cooler'.split() if kind == 1 else 'Cooler Vent Dish Cooler'.split()
            a, b = dice.uniform(-1, 1, 2) * (max(0, hx - 3), max(0, hy - 3))
            put(what[dice.randint(len(what))], (x + a, y + b, z), dice.rand() * 6.3)
    put('Lighthouse', (120, shore + 190, -2), 0, 1.4)
    for x, y, s in ((-160, 90, 2.2), (-60, 330, 2.6), (40, 160, 2.2), (260, 420, 2.8), (-330, 300, 2.6)):
        put('Boat', (x, shore + y, -2), dice.rand() * 6.3, s)


def sky():
    sc = bpy.context.scene
    w = sc.world = bpy.data.worlds.new('sky'); w.use_nodes = True
    n, l = w.node_tree.nodes, w.node_tree.links; n.clear()
    pos, sep, ramp, out, bg = (n.new('ShaderNode' + t) for t in ('NewGeometry', 'SeparateXYZ', 'ValToRGB', 'OutputWorld', 'Background'))
    turn = n.new('ShaderNodeVectorMath'); turn.operation = 'SCALE'; turn.inputs[3].default_value = -1
    l.new(pos.outputs['Incoming'], turn.inputs[0]); l.new(turn.outputs[0], sep.inputs[0]); l.new(sep.outputs['Z'], ramp.inputs[0])
    for at, c in ((0.0, (1.25, 0.56, 0.24)), (0.10, (1.1, 0.52, 0.27)), (0.30, (0.52, 0.30, 0.34)), (0.62, (0.16, 0.16, 0.34))):
        e = ramp.color_ramp.elements.new(at); e.color = (*c, 1)
    ramp.color_ramp.elements.remove(ramp.color_ramp.elements[-1]); ramp.color_ramp.elements.remove(ramp.color_ramp.elements[0])
    # The glow around the sun, and flat clouds that catch it.
    dot = n.new('ShaderNodeVectorMath'); dot.operation = 'DOT_PRODUCT'; dot.inputs[1].default_value = SUN
    glow = n.new('ShaderNodeMath'); glow.operation = 'POWER'; glow.use_clamp = True; glow.inputs[1].default_value = 170
    l.new(turn.outputs[0], dot.inputs[0]); l.new(dot.outputs['Value'], glow.inputs[0])
    flat, noise, k = n.new('ShaderNodeMapping'), n.new('ShaderNodeTexNoise'), n.new('ShaderNodeMapRange')
    flat.inputs['Scale'].default_value = (2.2, 2.2, 17); noise.inputs['Detail'].default_value = 6
    k.inputs['From Min'].default_value, k.inputs['From Max'].default_value = 0.50, 0.72; k.interpolation_type = 'SMOOTHSTEP'
    l.new(turn.outputs[0], flat.inputs[0]); l.new(flat.outputs[0], noise.inputs['Vector']); l.new(noise.outputs[0], k.inputs[0])
    cloud = n.new('ShaderNodeMix'); cloud.data_type = 'RGBA'; cloud.inputs['B'].default_value = (1.9, 0.98, 0.52, 1)
    soft = n.new('ShaderNodeMath'); soft.operation = 'MULTIPLY'; soft.inputs[1].default_value = 0.62
    l.new(k.outputs[0], soft.inputs[0]); l.new(soft.outputs[0], cloud.inputs['Factor']); l.new(ramp.outputs[0], cloud.inputs['A'])
    sun = n.new('ShaderNodeMix'); sun.data_type = 'RGBA'; sun.inputs['B'].default_value = (4.2, 2.5, 1.25, 1)
    l.new(glow.outputs[0], sun.inputs['Factor']); l.new(cloud.outputs['Result'], sun.inputs['A']); l.new(sun.outputs['Result'], bg.inputs[0]); l.new(bg.outputs[0], out.inputs[0])
    bg.inputs[1].default_value = 0.8


def paper(ink):
    """White, with faint blue lines, and the player's colour towards the tips. A little light comes through."""
    m, n, l = nodes('paper')
    b, thin, mix, out, c = (n.new('ShaderNode' + t) for t in ('BsdfPrincipled', 'BsdfTranslucent', 'MixShader', 'OutputMaterial', 'VertexColor'))
    c.layer_name = 'Col'; b.inputs['Roughness'].default_value = 0.75; mix.inputs[0].default_value = 0.42
    # The lines: how far down the sheet a spot is stands in the second set of colours.
    far, sep, lines, k, tint = (n.new('ShaderNode' + t) for t in ('VertexColor', 'SeparateColor', 'Math', 'Math', 'Mix'))
    far.layer_name = 'Far'; lines.operation, k.operation = 'FRACT', 'LESS_THAN'; k.inputs[1].default_value = 0.10
    tint.data_type = 'RGBA'; tint.inputs['B'].default_value = (0.36, 0.50, 0.86, 1)
    of = n.new('ShaderNodeMath'); of.operation = 'MULTIPLY'
    l.new(far.outputs[0], sep.inputs[0]); l.new(sep.outputs[0], lines.inputs[0]); l.new(lines.outputs[0], k.inputs[0])
    l.new(k.outputs[0], of.inputs[0]); l.new(sep.outputs[1], of.inputs[1]); l.new(of.outputs[0], tint.inputs['Factor']); l.new(c.outputs[0], tint.inputs['A'])
    l.new(tint.outputs['Result'], b.inputs['Base Color']); l.new(tint.outputs['Result'], thin.inputs[0])
    l.new(b.outputs[0], mix.inputs[1]); l.new(thin.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], out.inputs[0])
    return m


def plane(ink, half, root, tip, sweep, tilt, keel, at, turn):
    """One sheet, folded: nose to +y, balanced on the origin. In metres on the picture."""
    v, f, cols, fars = [], [], [], []
    m, k_ = 30, 40
    white = np.array((0.88, 0.86, 0.82))

    def patch(spot, front, back, lift, stripe):
        n = len(v)
        for i in range(m + 1):
            for j in range(k_ + 1):
                k, z = i / m, front(i / m) + (back(i / m) - front(i / m)) * j / k_
                v.append(spot(k, z, lift))
                c = white * (0.93 if lift else 1.0)
                edge = min(1, max(0, (k - 0.70) / 0.02))
                c = c * (1 - edge) + np.array(ink) * edge
                if stripe: c = c * 0.12 + np.array(ink) * 0.88
                cols.append((*c, 1)); fars.append((z / root * 13, 0 if lift or edge else 0.7, 0, 1))
        for i in range(m):
            for j in range(k_):
                a = n + i * (k_ + 1) + j; f.append((a, a + k_ + 1, a + k_ + 2, a + 1))

    for side in (-1, 1):
        def wing(k, z, lift):
            y, up = half * k, lift - 0.03 * math.sin(k * math.pi) * half
            hinge = sweep * k + (root + (tip - root) * k) * 0.88
            if z > hinge: up += 0.16 * (z - hinge)
            t = math.radians(tilt)
            fin = max(0.0, k - 0.9) * half  # the bent-up ends
            y -= fin * 0.8; up += fin * 1.1
            return (side * (0.012 + math.cos(t) * y - math.sin(t) * up), root * 0.45 - z, math.sin(t) * y + math.cos(t) * up)

        patch(wing, lambda k: sweep * k, lambda k: sweep * k + root + (tip - root) * k, 0, False)
        patch(wing, lambda k: sweep * k + 0.004, lambda k: sweep * k + (root + (tip - root) * k) * 0.17, 0.007, True)
        body = lambda k, z, lift: (side * 0.012 * (1 - k), root * 0.45 - z, -keel * k)
        patch(body, lambda k: root * 0.16 * k * k, lambda k: root * (1 - 0.06 * k), 0, False)
    me = bpy.data.meshes.new('plane'); me.from_pydata(v, [], f)
    me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.array(cols, dtype=np.float32).ravel())
    me.color_attributes.new('Far', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.array(fars, dtype=np.float32).ravel())
    me.materials.append(paper(ink))
    ob = bpy.data.objects.new('plane', me); bpy.context.scene.collection.objects.link(ob)
    ob.matrix_world = Matrix.Translation(at) @ Euler([math.radians(a) for a in turn], 'ZXY').to_matrix().to_4x4()
    return ob


def shoot(path, samples, clear):
    sc = bpy.context.scene
    sc.render.engine, sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces = 'CYCLES', samples, True, 4
    sc.render.threads_mode, sc.render.threads = 'FIXED', 3
    sc.view_settings.view_transform, sc.view_settings.look = 'Standard', 'None'
    sc.render.film_transparent = clear
    sc.render.image_settings.file_format, sc.render.image_settings.color_mode = 'PNG', 'RGBA' if clear else 'RGB'
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def picture(out, size, samples):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.resolution_x = sc.render.resolution_y = size
    sky()
    L = bpy.data.lights.new('sun', 'SUN'); L.energy, L.color, L.angle = 4.6, (1.0, 0.60, 0.30), 0.02
    o = bpy.data.objects.new('sun', L); o.rotation_euler = SUN.to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o)
    L = bpy.data.lights.new('fill', 'SUN'); L.energy, L.color, L.angle = 1.5, (0.62, 0.62, 1.0), 1.0
    o = bpy.data.objects.new('fill', L); o.rotation_euler = Vector((-0.3, -1, 0.9)).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o)
    cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.angle = math.radians(56); cam.data.clip_end = 9000
    cam.matrix_world = Matrix.Translation(EYE) @ Vector((0.02, 1, -0.24)).to_track_quat('-Z', 'Y').to_matrix().to_4x4()
    town()
    rest = list(sc.objects)
    # A glider in front, on its way out and leaning into a turn, and a dart that has got ahead of it.
    red = plane(RED, 1.25, 1.55, 0.62, 0.86, 12, 0.26, EYE + Vector((-0.90, 5.4, -2.25)), (20, 0, -26))
    blue = plane(BLUE, 1.00, 2.25, 0.60, 1.62, 13, 0.32, EYE + Vector((1.55, 7.0, -0.70)), (17, 0, 30))
    red.hide_render = blue.hide_render = True
    shoot(os.path.join(out, 'Menu0.png'), samples, False)
    for ob in rest:
        if ob.type == 'MESH': ob.hide_render = True
    for i, ob in ((1, red), (2, blue)):
        red.hide_render = blue.hide_render = True; ob.hide_render = False
        shoot(os.path.join(out, f'Menu{i}.png'), samples, True)


if __name__ == '__main__':
    quick = 'quick' in sys.argv[1:]
    os.makedirs(WORK, exist_ok=True)
    picture(WORK if quick else OUT, 512 if quick else MENU, 24 if quick else 96)
