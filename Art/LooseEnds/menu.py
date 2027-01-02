"""The menu's picture: two who are sure they have the right bag, over the Earth, in three layers from one eye, which Core/GameArt.cs
moves by themselves. After light.py build:

    python3 menu.py            Menu0.png (the station), Menu1.png (blue), Menu2.png (red)
    python3 menu.py quick      smaller and rougher, into work/

crew.json says where every part of them is: written down from the game (DenKid.cs, Stance.Floating.cs), with each part's colours. What
bends goes by the limbs in the row before it instead: ../Den/bend.py.
"""
import json, sys
from base import *
import light, props
sys.path.append(os.path.join(HERE, '..', 'Den'))
import bend

SIZE = 1024  # a square, 330 x 330 on the canvas of GameArt.cs, with (0, 0) in its middle
EYE, AIM, LENS = (1.72, 0.0, 0.0), (-2.0, -0.04, 0.0), 33
# In Unity's terms: where their middle is, which way they face, and how far round they are; then what's written on their bag
RED, BLUE = ((-0.30, 0.13, -0.47), 72, 162, 'ROCKS'), ((-0.12, -0.12, 0.47), 106, 8, 'SOCKS')
LOOSE = ((-0.20, -0.76, 0.04), 80, 24, 'pouch', 'SOUP'), ((-0.55, 0.72, 0.06), 118, -28, 'mug', 'BOB')
SMALL = 0.76  # the bags: in the game they'd hide whoever carries them
MODELS = os.path.join(OUT, '..')
FROM = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))  # Blender's axes to the game's


def paint(row, layer):
    """What Den.shader does with a part's two colours."""
    m = bpy.data.materials.new(row['part']); m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links; p = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    look, linear = row['look'], lambda c: tuple(v ** 2.2 for v in (c or (1, 1, 1))[:3]) + (1,)

    def math_(op, a, v):
        x = n.new('ShaderNodeMath'); x.operation = op; l.new(a, x.inputs[0]); x.inputs[1].default_value = v
        return x.outputs[0]

    def mix(kind, a, c, k=1.0):
        x = n.new('ShaderNodeMix'); x.data_type, x.blend_type = 'RGBA', kind
        for socket, v in ((x.inputs['Factor'], k), (x.inputs['A'], a), (x.inputs['B'], c)):
            if isinstance(v, (float, tuple)): socket.default_value = v
            else: l.new(v, socket)
        return x.outputs['Result']
    col = n.new('ShaderNodeVertexColor'); col.layer_name = layer
    main = math_('GREATER_THAN', col.outputs['Alpha'], 0.75); any_ = math_('GREATER_THAN', col.outputs['Alpha'], 0.25)
    c = mix('MULTIPLY', col.outputs['Color'], mix('MIX', mix('MIX', (1, 1, 1, 1), linear(row['trim']), any_), linear(row['tint']), main))
    place = n.new('ShaderNodeMapping'); uv = n.new('ShaderNodeTexCoord'); l.new(uv.outputs['UV'], place.inputs[0])
    if row['cell']: place.inputs['Scale'].default_value = (*row['cell'][:2], 1); place.inputs['Location'].default_value = (*row['cell'][2:], 0)
    path = os.path.join(MODELS, (row['picture'] or '-') + '.png')
    if os.path.exists(path) and look[3] != 1:
        t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(path, check_existing=True); t.image.alpha_mode = 'CHANNEL_PACKED'; l.new(place.outputs[0], t.inputs[0])
        c = mix('MULTIPLY', c, t.outputs['Color'])
        if look[2] == 0: c = mix('MULTIPLY', c, (4.6, 4.6, 4.6, 1))
        if look[3] == 3: l.new(math_('GREATER_THAN', t.outputs['Alpha'], 0.5), p.inputs['Alpha'])
    l.new(c, p.inputs['Base Color']); p.inputs['Roughness'].default_value, p.inputs['Metallic'].default_value = 1 - look[0] * 0.9, look[1]
    if look[3] == 1: l.new(c, p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value = 3
    return m


def stand(middle, yaw, roll):
    """Somewhere in the station, as a matrix in the game's axes."""
    return Matrix.Translation(middle) @ Matrix.Rotation(math.radians(yaw), 4, 'Y') @ Matrix.Rotation(math.radians(roll), 4, 'Z')


def crew():
    """Both of them, each a list of parts."""
    with open(os.path.join(HERE, 'crew.json')) as f: rows = json.load(f)
    files = {}
    for name in sorted({r['file'] for who in rows for r in who if 'file' in r}):
        old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, name.replace('_', '/') + '.fbx'))
        files[name] = {o.name.split('.')[0]: o for o in set(bpy.data.objects) - old if o.type == 'MESH'}
    made = []
    for who, (mid, yaw, roll, word) in zip(rows, (RED, BLUE)):
        at_ = stand(mid, yaw, roll) @ Matrix.Translation((0, -0.72, 0)); parts = []
        for r in who:
            if 'limbs' in r: bones = bend.matrices(r['limbs'], r['long']); continue
            src = files[r['file']][r['part']]; p = r.get('place')
            o = bpy.data.objects.new(r['part'], src.data.copy()); bpy.context.scene.collection.objects.link(o); parts.append(o)
            if bend.bends(src.data): o.data = bend.bent(src.data, src.matrix_world, bones); o.matrix_world = FROM.inverted() @ at_ @ FROM
            else: o.matrix_world = FROM.inverted() @ at_ @ Matrix(((p[0], p[3], p[6], p[9]), (p[1], p[4], p[7], p[10]), (p[2], p[5], p[8], p[11]), (0, 0, 0, 1))) @ FROM @ src.matrix_world
            o.data.materials.clear(); o.data.materials.append(paint(r, o.data.color_attributes[0].name))
        parts += thing('bag', word, at_ @ Matrix.Translation((0, 0.64, 0.32)) @ Matrix.Rotation(math.radians(180 if roll > 90 else 0), 4, 'Z') @ Matrix.Scale(SMALL, 4))
        made.append(parts)
    for parts in files.values():
        for o in parts.values(): o.hide_render = True
    return made


def thing(shape, word, place):
    """One of the things, with its word on it."""
    m = getattr(props, shape)(); made = []
    for (part, mat), q in sorted(m.bins.items()):
        o = kit.build(f'{part}_{mat}', q, mat); o.matrix_world = FROM.inverted() @ place @ FROM; made.append(o)
        if mat == 'Label':
            n = labels.WORDS.index(word)
            for d in o.data.uv_layers['UVMap'].data: d.uv = ((n % 5 + d.uv[0]) / 5, 1 - (n // 5 + 1 - d.uv[1]) / 8)
    return made


def earth(size, lens):
    """What EndsEarth.shader paints behind the windows, for this eye. Linear light."""
    from PIL import Image
    unit = lambda v: v / np.linalg.norm(v, axis=-1, keepdims=True)
    fore = unit(np.array(AIM, float) - EYE); right = unit(np.cross((0, 1, 0), fore)); up = np.cross(fore, right)
    s = (np.arange(size) + 0.5) / size * 2 - 1; x, y = np.meshgrid(s, -s); k = 18 / lens
    d = unit(fore + right * (x * k)[..., None] + up * (y * k)[..., None])
    sun, ball, axis = unit(np.array((-0.36, 0.74, -0.57))), np.array((-1.02, -0.66, 0.10)), unit(np.array((0.33, 0.12, 0.94)))
    dot = lambda a, c: (a * c).sum(-1); soft = lambda v: np.clip(v, 0, 1)[..., None]
    along = dot(d, ball); off2 = ball @ ball - along ** 2; high = np.sqrt(np.maximum(0, off2)) - 1
    edge = unit(d * along[..., None] - ball)
    air = (np.array((0.24, 0.55, 1.3)) * np.exp(-high * 95)[..., None] * 1.5 + np.array((0.45, 0.75, 1.1)) * np.exp(-high * 420)[..., None]) * soft(dot(edge, sun) * 1.5 + 0.35)
    n = d * (along - np.sqrt(np.maximum(0, 1 - off2)))[..., None] - ball
    a = 5.45; g = n * math.cos(a) + np.cross(axis, n) * math.sin(a) + axis * dot(axis, n)[..., None] * (1 - math.cos(a))
    im = np.asarray(Image.open(os.path.join(OUT, 'Earth.png')).convert('RGBA'), float) / 255; h, w = im.shape[:2]
    from scipy.ndimage import map_coordinates
    u, v = (np.arctan2(g[..., 0], g[..., 2]) / 2 / math.pi + 0.5) * w - 0.5, (0.5 - np.arcsin(np.clip(g[..., 1], -1, 1)) / math.pi) * h - 0.5
    ground = np.stack([map_coordinates(im[..., i], (v, u), order=1, mode='grid-wrap') for i in range(4)], -1)
    lit = soft(dot(n, sun) * 1.15 + 0.08)
    c = (ground[..., :3] ** 2.2 * 1.35 * (1 - ground[..., 3:] * 0.92) + np.array((0.95, 0.97, 1)) * ground[..., 3:] * 0.92) * lit * 1.55
    t = soft((1 - np.clip(dot(n, -d), 0, 1)) ** 2.6 * 0.95 + 0.07)
    c = c * (1 - t) + np.array((0.32, 0.60, 1.10)) * lit * 1.4 * t
    return np.where(((along < 0) | (high > 0))[..., None], np.where(along[..., None] > 0, air, 0), c)


def menu(size=SIZE, samples=48, out=OUT):
    from PIL import Image
    sc = light.begin(samples)
    room = [o for o in bpy.data.objects if o.type == 'MESH']
    red, blue = crew()
    for k, (mid, yaw, roll, shape, word) in enumerate(LOOSE): (red, blue)[k].extend(thing(shape, word, stand(mid, yaw, roll)))
    # Something warm from beside the eye, and the Earth's own blue round their edges
    light.lamp('AREA', (1.5, 1.1, -0.9), 26, 0.9, (1, 0.91, 0.80), Vector((-1, -0.55, 0.45))); light.lamp('AREA', (1.4, -0.9, 1.0), 9, 0.9, (0.75, 0.86, 1), Vector((-1, 0.4, -0.5)))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.clip_start = 0.02
    a, c = b(EYE), b(AIM); cam.data.lens, cam.location, cam.rotation_euler = LENS, a, (c - a).to_track_quat('-Z', 'Y').to_euler()
    every = room + blue + red
    r = sc.render; r.resolution_x = r.resolution_y = size; r.resolution_percentage = 100; sc.cycles.use_denoising = True; r.film_transparent = True
    sc.view_settings.view_transform = 'Raw'; r.image_settings.file_format, r.image_settings.color_mode = 'OPEN_EXR', 'RGBA'

    def shot(name, seen, behind=None):
        for o in every: o.visible_camera = o in seen
        r.filepath = os.path.join(WORK, name + '.exr'); bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(r.filepath); im.colorspace_settings.name = 'Non-Color'
        c = np.empty(size * size * 4, np.float32); im.pixels.foreach_get(c); c = c.reshape(size, size, 4)[::-1]; bpy.data.images.remove(im)
        a = np.clip(c[..., 3:], 0, 1); c = c[..., :3] * light.BRIGHT * (1.15 if behind is None else 0.8)
        c = c + behind * (1 - a) if behind is not None else c / np.maximum(a, 1e-4)
        c = np.clip(c / (1 + c.max(-1, keepdims=True) * 0.18), 0, 1) ** (1 / 2.2); c = c + (c * c * (3 - 2 * c) - c) * 0.2  # as in Ends.cginc, and a little more contrast
        p = Image.fromarray((np.concatenate([c, a], -1) * 255 + 0.5).astype(np.uint8), 'RGBA')
        (p if behind is None else p.convert('RGB')).save(os.path.join(out, name + '.png'), optimize=True); print(name, flush=True)
    shot('Menu0', room, earth(size, LENS)); shot('Menu1', blue); shot('Menu2', red)


if __name__ == '__main__':
    if 'quick' in sys.argv: menu(420, 10, WORK)
    else: menu()
