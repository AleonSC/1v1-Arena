"""The menu's picture: three layers from one eye, which Core/GameArt.cs moves a little against each other. After light.py build:

    python3 menu.py            Menu0.png (the strip), Menu1.png (blue), Menu2.png (red)
    python3 menu.py quick      smaller and rougher, into work/
"""
import sys
from base import *
import car, light

SIZE = 1024  # a square, 330 x 330 on the canvas of GameArt.cs, with (0, 0) in its middle
EYE, AIM, LENS = (0.22, -3.1, 0.62), (0.18, 4.0, 0.96), 34
RED, BLUE = (-1.42, 3.0, 187), (1.95, 5.0, 171)  # x, z and which way it looks: at us, for once


def link(tree, a, b): tree.links.new(a, b)


def evening():
    """The sky, finer than the one that lights everything, and no brighter to look at than it is in the game."""
    bpy.data.images.remove(bpy.data.images['heaven']); light.heaven(1024, 0.0)
    from scipy.ndimage import gaussian_filter
    im = bpy.data.images['heaven']; w, h = im.size; c = np.empty(w * h * 4, np.float32); im.pixels.foreach_get(c); c = c.reshape(h, w, 4)
    rng = np.random.default_rng(4); streaks = sum(k * (lambda a: a / a.std())(gaussian_filter(rng.standard_normal((h, w)), s, mode=('nearest', 'wrap'))) for k, s in ((1, (9, 130)), (0.6, (4, 45)), (0.3, (2, 14))))
    up = (np.arange(h) + 0.5) / h * 180 - 90; there = np.clip((up - 5) / 6, 0, 1) * np.clip((42 - up) / 22, 0, 1)
    cloud = np.clip((streaks - 0.4) / 1.2, 0, 1)[..., None] * there[:, None, None] * 0.75
    c[..., :3] += (np.array((0.62, 0.17, 0.20)) - c[..., :3]) * cloud; im.pixels.foreach_set(c.astype(np.float32).ravel()); im.pack()
    t = bpy.context.scene.world.node_tree
    path, way = t.nodes.new('ShaderNodeLightPath'), t.nodes.new('ShaderNodeMapRange')
    way.inputs['To Min'].default_value, way.inputs['To Max'].default_value = 1.7, 1.0
    link(t, path.outputs['Is Camera Ray'], way.inputs[0]); link(t, way.outputs[0], t.nodes['Background'].inputs[1])


def through_air(m):
    """What Air in Strip.cginc does: far things take on the colour of the sky behind them."""
    t = m.node_tree; n = t.nodes
    out = [x for x in n if x.type == 'OUTPUT_MATERIAL'][0]; was = out.inputs[0].links[0].from_socket
    view, geo, flat, env = n.new('ShaderNodeCameraData'), n.new('ShaderNodeNewGeometry'), n.new('ShaderNodeVectorMath'), n.new('ShaderNodeTexEnvironment')
    flat.operation = 'MULTIPLY'; flat.inputs[1].default_value = (-1, -1, 0); link(t, geo.outputs['Incoming'], flat.inputs[0])
    up = n.new('ShaderNodeVectorMath'); up.operation = 'ADD'; up.inputs[1].default_value = (0, 0, 0.004); link(t, flat.outputs[0], up.inputs[0])
    env.image = bpy.data.images['heaven']; link(t, up.outputs[0], env.inputs[0])
    last = view.outputs['View Distance']
    for op, v in (('MULTIPLY', 0.0008), ('POWER', 1.2), ('MULTIPLY', -1.0), ('EXPONENT', None), ('SUBTRACT', None)):
        x = n.new('ShaderNodeMath'); x.operation = op
        if op == 'SUBTRACT': x.inputs[0].default_value = 1.0; link(t, last, x.inputs[1])
        else:
            link(t, last, x.inputs[0])
            if v is not None: x.inputs[1].default_value = v
        last = x.outputs[0]
    glow, mix = n.new('ShaderNodeEmission'), n.new('ShaderNodeMixShader'); glow.inputs[1].default_value = 0.8
    link(t, env.outputs[0], glow.inputs[0]); link(t, last, mix.inputs[0]); link(t, was, mix.inputs[1]); link(t, glow.outputs[0], mix.inputs[2]); link(t, mix.outputs[0], out.inputs[0])


def road(sc):
    """StripGround.shader in short: tarmac between sand, and the lines on it."""
    m = bpy.data.materials['Dirt']; t = m.node_tree; n = t.nodes; b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    geo, part, side, edge, mix, rough = n.new('ShaderNodeNewGeometry'), n.new('ShaderNodeSeparateXYZ'), n.new('ShaderNodeMath'), n.new('ShaderNodeMath'), n.new('ShaderNodeMix'), n.new('ShaderNodeMapRange')
    noise = n.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value = 5
    link(t, geo.outputs['Position'], part.inputs[0]); link(t, geo.outputs['Position'], noise.inputs['Vector']); side.operation = 'ABSOLUTE'; link(t, part.outputs[0], side.inputs[0]); edge.operation = 'GREATER_THAN'; link(t, side.outputs[0], edge.inputs[0]); edge.inputs[1].default_value = PAVED
    mix.data_type = 'RGBA'; mix.inputs['A'].default_value, mix.inputs['B'].default_value = (0.055, 0.054, 0.062, 1), (0.205, 0.125, 0.075, 1); link(t, edge.outputs[0], mix.inputs['Factor'])
    link(t, mix.outputs['Result'], b.inputs['Base Color'])
    link(t, noise.outputs[0], rough.inputs[0]); rough.inputs['To Min'].default_value, rough.inputs['To Max'].default_value = 0.38, 0.62; link(t, rough.outputs[0], b.inputs['Roughness']); b.inputs['Specular IOR Level'].default_value = 0.5
    lines = Model('Lines'); lines.part = 'Lines'
    for x in (-5.49, 5.49): lines.box((x, -200, 0.004), (0.14, 520, 0.004), 'Paint', '#c8c6be')
    for x in (-0.12, 0.12): lines.box((x, -200, 0.004), (0.10, 520, 0.004), 'Paint', '#cf9e36')
    lines.box((0, -0.12, 0.007), (11, 0.26, 0.004), 'Paint', '#c8c6be')
    return lines.objects()[1]


def shine(m, team):
    """Lamps and the light under the car, as StripCar.shader has them."""
    t = m.node_tree; n = t.nodes; b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    uv, part, ramp_ = n.new('ShaderNodeUVMap'), n.new('ShaderNodeSeparateXYZ'), n.new('ShaderNodeValToRGB')
    link(t, uv.outputs[0], part.inputs[0]); by = n.new('ShaderNodeMath'); by.operation = 'DIVIDE'; by.inputs[1].default_value = 10; link(t, part.outputs[0], by.inputs[0]); link(t, by.outputs[0], ramp_.inputs[0])
    r = ramp_.color_ramp; r.interpolation = 'CONSTANT'; r.elements[0].color = (0, 0, 0, 1); r.elements[1].position, r.elements[1].color = 0.3, (1.0, 0.045, 0.02, 1)
    for at_, c in ((0.4, (1, 0.9, 0.75, 1)), (0.5, (*team, 1)), (0.6, (0, 0, 0, 1))): r.elements.new(at_).color = c
    link(t, ramp_.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 7


def racer(who, x, z, face):
    m = car.whole('#d9231c' if who == 0 else '#1747e0', who); m.name = 'Racer%d' % who
    root, made = m.objects()
    for o in made:
        o.data = o.data.copy(); o.data.materials[0] = o.data.materials[0].copy(); shine(o.data.materials[0], ((1, 0.08, 0.05), (0.08, 0.25, 1))[who])
        o.parent = None; o.matrix_world = stand(x, z, face) @ Matrix.Rotation(math.radians(-1.6), 4, 'X')  # its nose comes up
    d = bpy.data.lights.new('under', 'AREA'); d.shape, d.size, d.size_y, d.energy, d.color = 'RECTANGLE', 1.7, 3.6, 60, ((1, 0.05, 0.03), (0.05, 0.18, 1))[who]
    o = bpy.data.objects.new('under', d); o.matrix_world = stand(x, z, face, 0.16); bpy.context.scene.collection.objects.link(o)
    return made


def lamp(at_, aim, watts, size, color):
    d = bpy.data.lights.new('L', 'AREA'); d.energy, d.size, d.color = watts, size, color
    a, b = (Vector((-p[0], -p[1], p[2])) for p in (at_, aim))
    o = bpy.data.objects.new('L', d); o.location = a; o.rotation_euler = (b - a).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o)


def menu(size=SIZE, samples=48, out=OUT):
    from PIL import Image
    sc = light.setup(samples)
    for o in bpy.data.objects:
        if o.name.endswith('_Lamp'): o.hide_render = False
    evening()
    for m in [m for m in bpy.data.materials if m.name in ('Lit', 'Dirt')]: through_air(m)
    ahead = road(sc)
    tree, made = car.Tree().objects()
    for o in made:
        o.parent = None; o.matrix_world = stand(0, TREE_Z)
        if o.name.endswith('_Bulb') and o.name[2] != '5':  # only the green ones are on
            o.data.materials[0] = off = o.data.materials[0].copy(); b = [x for x in off.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]
            for k in list(b.inputs['Emission Strength'].links): off.node_tree.links.remove(k)
            b.inputs['Emission Strength'].default_value = 0.03
    room = [o for o in bpy.data.objects if o.type == 'MESH']
    blue, red = racer(1, *BLUE), racer(0, *RED)
    lamp((-4.5, -5, 3.6), (-1.6, 2, 0.6), 330, 2.0, (1, 0.72, 0.55)); lamp((5.5, -3, 3.6), (2.3, 4, 0.6), 330, 2.0, (0.75, 0.72, 1.0)); lamp((0, 11, 3.4), (0, 3, 0.9), 900, 2.5, (1, 0.5, 0.2))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    a, b = (Vector((-p[0], -p[1], p[2])) for p in (EYE, AIM))
    cam.data.lens, cam.data.clip_end, cam.location, cam.rotation_euler = LENS, 6000, a, (b - a).to_track_quat('-Z', 'Y').to_euler()
    every = room + blue + red
    r = sc.render; r.resolution_x = r.resolution_y = size; r.resolution_percentage = 100; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 5
    r.image_settings.file_format, r.image_settings.color_mode = 'OPEN_EXR', 'RGBA'

    def shot(name, seen, clear):
        for o in every: o.visible_camera = o in seen
        r.film_transparent = clear; r.filepath = os.path.join(WORK, name + '.exr'); bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(r.filepath); im.colorspace_settings.name = 'Non-Color'
        c = np.empty(size * size * 4, np.float32); im.pixels.foreach_get(c); c = c.reshape(size, size, 4)[::-1]; bpy.data.images.remove(im)
        a = np.clip(c[..., 3:], 0, 1); c = c[..., :3] / np.maximum(a, 1e-4)
        c = c / (1 + c.max(-1, keepdims=True) * 0.30) * 1.12; c = np.clip(c, 0, 1)  # Calm in Strip.cginc
        c = np.where(c < 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - 0.055); c = c + (c * c * (3 - 2 * c) - c) * 0.16
        p = Image.fromarray((np.concatenate([c, a], -1) * 255 + 0.5).astype(np.uint8), 'RGBA')
        (p if clear else p.convert('RGB')).save(os.path.join(out, name + '.png'), optimize=True); print(name, flush=True)
    shot('Menu0', room, False); shot('Menu1', blue, True); shot('Menu2', red, True)


if __name__ == '__main__':
    if 'quick' in sys.argv: menu(420, 12, WORK)
    else: menu()
