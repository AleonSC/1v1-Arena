"""The menu's picture: two kids on their way to the couch over a living room full of lava, red in mid-jump, blue on the chandelier. Three
pictures from the same eye (the room, blue with the chandelier, red), so that GameArt.cs can move them by themselves.
python3 menu.py draft for a quick look (work/), python3 menu.py for the real thing."""
from base import *
import house, light, look, folk, toys

RED, BLUE = dict(Hat=1, Hair=0, Top=0, Legs=0, Shoes=0, Skin=1), dict(Hair=2, Dye=2, Top=12, Legs=2, Shoes=1, Skin=0)
EYE, TO, WIDE = (-8.35, 1.05, -0.95), (-11.4, 1.52, -0.80), 78
LAMP, LEAN = (-10.75, 0.42, 4.35), 12  # where the chandelier hangs here (x, z, y), and how far it has swung


def stand(o, pose, m):
    """A kid (feet at 0, looking along -y) put somewhere by a matrix in Blender's axes."""
    made = folk.guest(o, pose, (0, 0, 0)).objects(parent=False); made = made[1] if isinstance(made, tuple) else made
    for ob in made: ob.matrix_world = m @ ob.matrix_world
    return list(made)


def lava():
    """What Lava.shader does, near enough; the room keeps the light it was baked with."""
    m = bpy.data.materials.new('Molten'); m.use_nodes = True; t = m.node_tree; l = t.links; t.nodes.clear(); N = t.nodes.new
    where = N('ShaderNodeNewGeometry'); im = bpy.data.images.load(os.path.join(OUT, 'Flow.png')); im.colorspace_settings.name = 'Non-Color'; got = []
    for size, turn_ in ((0.23, 0.4), (0.61, 1.3)):
        way, tex, sep = N('ShaderNodeMapping'), N('ShaderNodeTexImage'), N('ShaderNodeSeparateColor'); tex.image = im; way.inputs['Scale'].default_value = (size,) * 3; way.inputs['Rotation'].default_value = (0, 0, turn_)
        l.new(where.outputs['Position'], way.inputs[0]); l.new(way.outputs[0], tex.inputs[0]); l.new(tex.outputs[0], sep.inputs[0]); got.append(sep)
    mix, ramp, glow, see, soft, both, out = N('ShaderNodeMath'), N('ShaderNodeValToRGB'), N('ShaderNodeEmission'), N('ShaderNodeLightPath'), N('ShaderNodeEmission'), N('ShaderNodeMixShader'), N('ShaderNodeOutputMaterial')
    mix.operation = 'MULTIPLY_ADD'; mix.inputs[1].default_value = 0.35; l.new(got[1].outputs[1], mix.inputs[0]); l.new(got[0].outputs[1], mix.inputs[2]); l.new(mix.outputs[0], ramp.inputs[0])
    e = ramp.color_ramp.elements; e[0].position, e[0].color = 0.08, (1.0, 0.70, 0.17, 1); e[1].position, e[1].color = 0.56, (0.016, 0.004, 0.004, 1)
    for at_, c in ((0.17, (1.0, 0.31, 0.012, 1)), (0.29, (0.56, 0.055, 0.004, 1)), (0.41, (0.12, 0.011, 0.005, 1))): x = e.new(at_); x.color = c
    glow.inputs[1].default_value = 1.1; l.new(ramp.outputs[0], glow.inputs[0]); soft.inputs[0].default_value, soft.inputs[1].default_value = (1, 0.27, 0.045, 1), 0.62
    l.new(see.outputs['Is Camera Ray'], both.inputs[0]); l.new(soft.outputs[0], both.inputs[1]); l.new(glow.outputs[0], both.inputs[2]); l.new(both.outputs[0], out.inputs[0]); return m


def draw(size=900, samples=96, out=OUT, only=None):
    look.house_scene(); sc = bpy.context.scene
    lamp = [o for o in sc.objects if o.type == 'MESH' and o.parent and o.parent.name.startswith('Chandelier')]; hub = lamp[0].parent
    back = [o for o in sc.objects if o.type == 'MESH' and o not in lamp]
    for o in back:
        if o.parent and o.parent.name.startswith('Vacuum'): o.hide_render = True
        if o.name.startswith('Molten'): o.data.materials.clear(); o.data.materials.append(lava())
    x, z, top = LAMP; L = toys.length('Chandelier'); hang = Matrix.Translation(spot(x, z, top)) @ Matrix.Rotation(math.radians(LEAN), 4, (0.35, 1, 0))
    hub.matrix_world = hang @ Matrix.Rotation(0.4, 4, 'Z')
    bpy.context.view_layer.update()
    blue = lamp + stand(BLUE, 'hang', hang @ Matrix.Translation((0, 0, -L - 1.5)) @ Matrix.Rotation(math.radians(215), 4, 'Z'))
    red = stand(RED, 'top', standing(-10.35, -1.78, 0.62, 292) @ Matrix.Rotation(math.radians(-8), 4, 'X') @ scale(1.0))
    cam = look.camera(EYE, TO, WIDE)
    def spotlight(p, to, power, color, wide, soft=0.3):
        l = bpy.data.lights.new('l', 'SPOT'); l.energy, l.color, l.spot_size, l.spot_blend, l.shadow_soft_size = power, color, math.radians(wide), 0.5, soft
        o = bpy.data.objects.new('l', l); a, b = spot(p[0], p[2], p[1]), spot(to[0], to[2], to[1]); o.location = a; o.rotation_euler = (b - a).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    spotlight((-7.6, 2.4, -3.2), (-10.35, 1.2, -1.78), 170, (1.0, 0.90, 0.80), 40)
    spotlight((-7.6, 2.4, 0.9), (x, 1.7, z), 170, (1.0, 0.92, 0.84), 42)
    layers = [back, blue, red]
    for i in range(3) if only is None else [only]:
        for j, k in enumerate(layers):
            for o in k: o.visible_camera = j == i
        sc.render.film_transparent = i > 0; sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples, (0, 0, 0), exposure=0.35)
        if i == 0: burn(os.path.join(out, 'Menu0.png'), back)


def burn(path, room):
    """The film look bleaches anything that bright: the lava is taken once more without it, put over the picture, and glows."""
    from PIL import Image
    from scipy.ndimage import gaussian_filter
    sc = bpy.context.scene; part = os.path.join(WORK, 'molten.png'); rest = [o for o in room if not o.name.startswith('Molten')]
    for o in rest: o.is_holdout = True
    sc.render.film_transparent = True; sc.render.image_settings.color_mode = 'RGBA'; sc.cycles.samples = 32; sc.view_settings.view_transform, sc.view_settings.exposure = 'Standard', 0; sc.render.filepath = part; bpy.ops.render.render(write_still=True)
    for o in rest: o.is_holdout = False
    hot = np.asarray(Image.open(part).convert('RGBA')).astype(np.float32) / 255; pic = np.asarray(Image.open(path).convert('RGB')).astype(np.float32) / 255; a = hot[..., 3:]; bright = hot[..., :3] * a
    halo = sum(np.stack([gaussian_filter(bright[..., k] ** 2, len(pic) * r) for k in range(3)], -1) * w for r, w in ((0.006, 0.30), (0.03, 0.34)))
    Image.fromarray((np.clip(1 - (1 - np.clip(pic * (1 - a) + bright, 0, 1)) * (1 - np.clip(halo, 0, 1)), 0, 1) * 255 + 0.5).astype(np.uint8)).save(path, optimize=True)


if __name__ == '__main__':
    one = [int(a) for a in sys.argv[1:] if a.isdigit()]
    draw(**(dict(size=420, samples=10, out=WORK) if 'draft' in sys.argv else {}), only=one[0] if one else None)
