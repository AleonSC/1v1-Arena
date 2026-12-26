"""The pictures on the buttons of the gadgets, and the bag's: Resources/Getaway/Icon*.png, made of the same models as the game's.
python3 icons.py draft [Spikes Oil ...] for a quick look (work/), python3 icons.py for the real thing."""
from bench import *
import cars, things
from PIL import Image, ImageEnhance, ImageFilter

COP, ROBBER = ((38, 92, 190), (8, 16, 46)), ((226, 128, 34), (60, 18, 10))  # the middle and the corners behind it
WHEELS = {'Robber': ('RobberWheel', 0.88, 1.36, 0.90, -1.40, 0.36)}


def shown(p, part=None, m=None):
    obs = p.objects(show=True)[1]
    for o in [o for o in obs if part and not o.name.startswith(part)]:
        obs.remove(o); bpy.data.objects.remove(o)
    for o in obs: o.parent = None; o.matrix_world = m or Matrix.Identity(4)
    return obs


def car(body, wheel, m=None, name='Saloon'):
    """With its wheels on."""
    _, fx, fy, bx, by, r = WHEELS.get(name, ('Wheel', 0.80, 1.32, 0.80, -1.31, 0.34))
    m = m or Matrix.Identity(4)
    obs = shown(body, None, m)
    for x, y in ((-fx, -fy), (fx, -fy), (-bx, -by), (bx, -by)):
        obs += shown(wheel(), None, m @ Matrix.Translation((x, y, r)) @ (kit.turn(0, 0, 180) if x > 0 else Matrix.Identity(4)))
    return obs


def plain(name, col, metal=0.0, rough_=0.5, glow=0.0, coat=0.0):
    mt = bpy.data.materials.new(name); mt.use_nodes = True
    b = [x for x in mt.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Base Color'].default_value = (*kit.rgb(col), 1); b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough_; b.inputs['Coat Weight'].default_value = coat
    if glow: b.inputs['Emission Color'].default_value = (*kit.rgb(col), 1); b.inputs['Emission Strength'].default_value = glow
    return mt


def solid(verts, faces, mt, smooth=False):
    me = bpy.data.meshes.new('solid'); me.from_pydata(verts, [], faces); me.materials.append(mt); me.polygons.foreach_set('use_smooth', [smooth] * len(me.polygons)); me.update()
    o = bpy.data.objects.new('solid', me); bpy.context.scene.collection.objects.link(o)
    return o


def spikes():
    """Three rows of teeth on a folding strip: larger than life, or nobody would see what they are."""
    steel, dark, warn = plain('steel', '#d5dbe6', 0.6, 0.28), plain('dark', '#23262c', 0.2, 0.5), plain('warn', '#ff3b22', 0, 0.4, 0.8)
    obs = []
    for k in range(3):
        x = (k - 1) * 1.0
        for s in (-1, 1):  # the scissors under them
            a = math.radians(38 * s); dx, dy = 0.72 * math.cos(a), 0.72 * math.sin(a); w = 0.07
            v = [(x - dx - w, -dy, 0), (x - dx + w, -dy, 0), (x + dx + w, dy, 0), (x + dx - w, dy, 0)]
            obs.append(solid(v + [(p, q, 0.10) for p, q, _ in v], [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], dark))
        for y, tall in ((0.0, 1.45), (-0.45, 1.1), (0.45, 1.1)):
            c = x + (0.5 if y else 0.0); r = 0.23
            if abs(c) > 1.2: continue
            obs.append(solid([(c + r * math.cos(i * math.pi / 2 + 0.6), y + r * math.sin(i * math.pi / 2 + 0.6), 0.08) for i in range(4)] + [(c, y, tall)], [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4)], steel))
    for x in (-1.6, 1.6):
        bpy.ops.mesh.primitive_uv_sphere_add(radius=0.2, location=(x, 0, 0.12)); o = bpy.context.object; o.data.materials.append(warn); obs.append(o)
    return obs, (0.42, -1, 0.50), 42


def roadblock():
    obs = car(cars.police(), lambda: cars.wheel('Wheel', cars.SALOON, cars.SALOON_WHEELS, 0.34), put(0.2, -2.3, 78))
    p = shown(things.props(), 'Plank', kit.scale(0.8))
    for x, col in ((-0.42, '#ff1408'), (0.42, '#1240ff')):  # the siren is on
        bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0)); o = bpy.context.object; o.matrix_world = put(0.2, -2.3, 78) @ Matrix.Translation((x, 0.10, 1.60)) @ Matrix.Diagonal((0.60, 0.36, 0.22, 1)); o.data.materials.append(plain(col, col, 0, 0.3, 5.0)); obs.append(o)
    return obs + p, (0.30, -1, 0.34), 50


def helicopter():
    h = things.heli()
    obs = shown(h)
    for o in obs:
        if o.name.startswith('Rotor'): o.location = (0, 0.12, 1.75)
        if o.name.startswith('TailRotor'): o.location = (0.12, 5.5, 1.2)
        if o.name.startswith('Searchlight'): o.location = (0, -1.5, -1.05)
    beam = plain('beam', '#ffffff'); t = beam.node_tree; t.nodes.clear()
    e, c, mix_, out = t.nodes.new('ShaderNodeEmission'), t.nodes.new('ShaderNodeBsdfTransparent'), t.nodes.new('ShaderNodeMixShader'), t.nodes.new('ShaderNodeOutputMaterial')
    e.inputs[0].default_value, e.inputs[1].default_value, mix_.inputs[0].default_value = (0.85, 0.94, 1, 1), 1.6, 0.34
    t.links.new(c.outputs[0], mix_.inputs[1]); t.links.new(e.outputs[0], mix_.inputs[2]); t.links.new(mix_.outputs[0], out.inputs[0])
    n, top, foot = 40, Vector((0, -1.6, -1.2)), Vector((0, -4.0, -4.6))
    ring_ = lambda at_, r: [(at_.x + r * math.cos(2 * math.pi * i / n), at_.y + r * math.sin(2 * math.pi * i / n), at_.z) for i in range(n)]
    b = solid(ring_(top, 0.25) + ring_(foot, 1.7), [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], beam, True); b.visible_shadow = b.visible_diffuse = b.visible_glossy = False
    return obs + [b], (0.95, -1, 0.10), 50


def oil():
    """A drum on its side, and what was in it."""
    red, rim, black = plain('drum', '#c8321e', 0.1, 0.35, coat=0.6), plain('rim', '#8d929b', 0.8, 0.35), plain('oil', '#040405', 0.0, 0.22)
    obs = []
    for r, w, x, mt in ((0.82, 1.9, 0.95, red), (0.88, 0.09, 0.02, rim), (0.86, 0.09, 0.66, rim), (0.86, 0.09, 1.28, rim), (0.88, 0.09, 1.9, rim), (0.70, 0.02, -0.02, black)):
        bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=w, vertices=48, location=(x, 0, 0.88), rotation=(0, math.radians(90), 0)); o = bpy.context.object; o.data.materials.append(mt); bpy.ops.object.shade_smooth_by_angle(angle=0.6); obs.append(o)
    n = 72
    edge = lambda i: 1.0 + 0.16 * math.sin(3 * i + 0.7) + 0.10 * math.sin(5 * i + 2.0) + 0.05 * math.sin(9 * i)
    v = [(-1.35 + 2.05 * edge(2 * math.pi * i / n) * math.cos(2 * math.pi * i / n) * k, -0.35 + 1.45 * edge(2 * math.pi * i / n) * math.sin(2 * math.pi * i / n) * k, z) for k, z in ((1.0, 0.0), (0.95, 0.07), (0.0, 0.09)) for i in range(n)]
    obs.append(solid(v, [(r * n + i, r * n + (i + 1) % n, (r + 1) * n + (i + 1) % n, (r + 1) * n + i) for r in range(2) for i in range(n)], black, True))
    w = 0.42  # what still runs out of it
    obs.append(solid([(-0.03, -w, 0.45), (-0.03, w, 0.45), (-0.42, w * 1.2, 0.05), (-0.42, -w * 1.2, 0.05), (-0.02, -w, 0.2), (-0.02, w, 0.2)], [(0, 3, 2, 1), (0, 4, 3), (1, 2, 5)], black, True))
    return obs, (-0.35, -1, 0.75), 45


def smoke():
    """The robber's car, and hardly any of it."""
    obs = car(cars.robber(), cars.racing_wheel, kit.turn(0, 0, 180) @ kit.turn(0, 0, -28), 'Robber')
    puff = plain('puff', '#e9ecf2', 0, 1.0); puff.node_tree.nodes['Principled BSDF'].inputs['Emission Color'].default_value = (0.75, 0.8, 0.9, 1); puff.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 0.22
    tex = bpy.data.textures.new('rough', 'CLOUDS'); tex.noise_scale = 0.8
    for i, (x, y, z, r) in enumerate(((-1.9, -2.6, 0.7, 1.05), (-0.5, -3.5, 0.35, 0.85), (0.9, -3.4, 0.45, 0.85), (2.1, -2.4, 0.8, 1.1), (-2.7, -1.7, 1.5, 0.95), (2.9, -1.4, 1.6, 0.95), (1.7, -2.0, 1.9, 0.75), (-1.6, -2.1, 1.9, 0.75), (3.3, -2.6, 0.6, 0.8), (-3.2, -2.7, 0.6, 0.75))):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=5, radius=r, location=(x, y, z)); o = bpy.context.object; o.data.materials.append(puff); bpy.ops.object.shade_smooth()
        d = o.modifiers.new('d', 'DISPLACE'); d.texture, d.strength, d.texture_coords = tex, 0.55, 'GLOBAL'; obs.append(o)
    return obs, (0.12, -1, 0.42), 50


def taxi(): return car(cars.taxi(), lambda: cars.wheel('Wheel', cars.SALOON, cars.SALOON_WHEELS, 0.34), kit.turn(0, 0, 0)), (0.75, -1, 0.42), 50
def bag():
    """Only this large on the screen as a fingernail, so it says what's in it."""
    p = Piece('Sack'); tan = '#d9a24a'
    p.lathe([(0, 0), (0.62, 0.02), (0.86, 0.25), (0.90, 0.62), (0.74, 1.05), (0.42, 1.36), (0.24, 1.48), (0.22, 1.56), (0.34, 1.72), (0.46, 1.92), (0.30, 1.88), (0, 1.80)], 'Cloth', tan, seg=40)
    p.ring((0, 0, 1.51), 0.245, 0.06, 'Cloth', '#7a3d14', seg=28, sides=8)
    obs = shown(p)
    q = Piece('Sign'); words(q, '$', 1.05, Matrix.Translation((0, -0.90, 0.66)) @ kit.turn(-6, 0, 0), 'Cloth', '#2f6b2c', deep=0.16, fine=4)
    return obs + shown(q), (0.0, -1, 0.10), 60


ICONS = {'Spikes': (spikes, COP), 'Roadblock': (roadblock, COP), 'Helicopter': (helicopter, COP), 'Oil': (oil, ROBBER), 'Smoke': (smoke, ROBBER), 'Taxi': (taxi, ROBBER), 'Bag': (bag, None)}
CLOSER = {'Roadblock': 1.18, 'Helicopter': 1.12, 'Smoke': 1.25}


def make(name, draft):
    kit.clear()
    f, back = ICONS[name]
    obs, view, lens = f()
    size, raw = 256, 620 if not draft else 320
    bpy.context.scene.render.film_transparent = True; bpy.context.scene.render.image_settings.color_mode = 'RGBA'
    path = os.path.join(WORK, 'icon_%s.png' % name)
    bpy.context.scene.view_settings.look = 'AgX - High Contrast'
    kit.picture(path, obs, size=(raw, raw), view=view, samples=12 if draft else 64, world=0.75, lens=lens)
    im = Image.open(path).convert('RGBA'); box = im.getchannel('A').point(lambda v: 255 if v > 40 else 0).getbbox()
    side = max(box[2] - box[0], box[3] - box[1]) * (1.10 if back else 1.03) / CLOSER.get(name, 1.0); cx, cy = (box[0] + box[2]) / 2, (box[1] + box[3]) / 2
    im = im.transform((size, size), Image.EXTENT, (cx - side / 2, cy - side / 2, cx + side / 2, cy + side / 2), Image.BICUBIC) if side < size else im.crop([round(v) for v in (cx - side / 2, cy - side / 2, cx + side / 2, cy + side / 2)]).resize((size, size), Image.LANCZOS)
    a = im.getchannel('A'); im = ImageEnhance.Color(im.convert('RGB')).enhance(1.35); im.putalpha(a)
    if back:
        y, x = np.mgrid[0:size, 0:size] / (size - 1.0) - 0.5; k = np.clip(np.hypot(x, y - 0.02) * 1.55, 0, 1)[..., None]
        bg = Image.fromarray((np.array(back[0]) * (1 - k) + np.array(back[1]) * k).astype(np.uint8)).convert('RGBA')
        dark = Image.new('RGBA', im.size, (0, 0, 0, 0)); dark.putalpha(im.getchannel('A').filter(ImageFilter.GaussianBlur(7)).point(lambda v: int(v * 0.75)))
        bg.alpha_composite(dark, (0, 0)); bg.alpha_composite(im); im = bg.convert('RGB')
    im.save(os.path.join(WORK if draft else OUT, 'Icon%s.png' % name), optimize=True)
    print(name, flush=True)


if __name__ == '__main__':
    draft = 'draft' in sys.argv
    for name in [a for a in sys.argv[1:] if a in ICONS] or ICONS: make(name, draft)
