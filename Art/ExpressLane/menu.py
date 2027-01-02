"""The menu's picture: two who ride full carts at us, in three layers from one eye, which Core/GameArt.cs moves by themselves.
After light.py build:

    python3 menu.py            Menu0.png (the shop), Menu1.png (blue), Menu2.png (red)
    python3 menu.py quick      smaller and rougher, into work/

riders.json says where every part of them is: written down from the game (MartCart.cs, DenKid.cs), with each part's colours. What bends
goes by the limbs in the row before it instead: ../Den/bend.py.
"""
import json, sys
from base import *
import light, shop
sys.path.append(os.path.join(HERE, '..', 'Den'))
import bend

SIZE = 1024  # a square, 330 x 330 on the canvas of GameArt.cs, with (0, 0) in its middle
EYE, AIM, LENS = (0.10, 2.45, 1.34), (0.05, 5.2, 0.62), 27
RED, BLUE = (-0.42, 4.02, 166, -6), (0.72, 4.75, 199, 7)  # x, z, which way it goes, and how it leans
SIGNS = ('Fruit Household', 'Toys', 'Snacks Breakfast', 'Pets', 'Drinks Bakery'), ('Fruit', 'Tins', 'Pasta', 'Bakery', 'Drinks')  # over the aisles, in front and at the back
MODELS = os.path.join(OUT, '..')
FROM = Matrix(((-1, 0, 0, 0), (0, 0, 1, 0), (0, -1, 0, 0), (0, 0, 0, 1)))  # Blender's axes to the game's


def paint(row, layer):
    """What Den.shader does with a part's two colours, and Mart.shader with its one."""
    m = bpy.data.materials.new(row['part']); m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links; b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    look, linear = row['look'], lambda c: tuple(v ** 2.2 for v in (c or (1, 1, 1))[:3]) + (1,)

    def math_(op, a, v):
        x = n.new('ShaderNodeMath'); x.operation = op; l.new(a, x.inputs[0]); x.inputs[1].default_value = v
        return x.outputs[0]

    def mix(kind, a, b_, k=1.0):
        x = n.new('ShaderNodeMix'); x.data_type, x.blend_type = 'RGBA', kind
        for socket, v in ((x.inputs['Factor'], k), (x.inputs['A'], a), (x.inputs['B'], b_)):
            if isinstance(v, (float, tuple)): socket.default_value = v
            else: l.new(v, socket)
        return x.outputs['Result']
    col = n.new('ShaderNodeVertexColor'); col.layer_name = layer
    main = math_('GREATER_THAN', col.outputs['Alpha'], 0.75); any_ = math_('GREATER_THAN', col.outputs['Alpha'], 0.25)
    tint = linear(row['tint']) if row['file'].startswith('ExpressLane') else mix('MIX', mix('MIX', (1, 1, 1, 1), linear(row['trim']), any_), linear(row['tint']), main)
    c = mix('MULTIPLY', col.outputs['Color'], tint)
    place = n.new('ShaderNodeMapping'); uv = n.new('ShaderNodeTexCoord'); l.new(uv.outputs['UV'], place.inputs[0])
    if row['cell']: place.inputs['Scale'].default_value = (*row['cell'][:2], 1); place.inputs['Location'].default_value = (*row['cell'][2:], 0)
    path = os.path.join(MODELS, row['picture'] + '.png'); t = None
    if os.path.exists(path) and look[3] != 1:
        t = n.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(path, check_existing=True); t.image.alpha_mode = 'CHANNEL_PACKED'; l.new(place.outputs[0], t.inputs[0])
        c = mix('MULTIPLY', c, t.outputs['Color'])
        if look[2] == 0: c = mix('MULTIPLY', c, (4.6, 4.6, 4.6, 1))
        if look[3] == 3: l.new(math_('GREATER_THAN', t.outputs['Alpha'], 0.5), b.inputs['Alpha'])
    l.new(c, b.inputs['Base Color']); b.inputs['Roughness'].default_value, b.inputs['Metallic'].default_value = 1 - look[0] * 0.9, look[1]
    if look[3] == 1: l.new(c, b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 3
    return m


def riders():
    """Both of them, each a list of parts, going +z in the game's axes from the middle of their cart."""
    with open(os.path.join(HERE, 'riders.json')) as f: rows = json.load(f)
    files = {}
    for name in sorted({r['file'] for who in rows for r in who}):
        old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(MODELS, name.replace('_', '/') + '.fbx'))
        files[name] = {o.name.split('.')[0]: o for o in set(bpy.data.objects) - old if o.type == 'MESH'}
    made = []
    for who, (x, z, face, lean) in zip(rows, (RED, BLUE)):
        at_ = stand(x, z, 0) @ FROM.inverted() @ (Matrix.Rotation(math.radians(face), 4, 'Y') @ Matrix.Rotation(math.radians(lean), 4, 'Z')) @ Matrix.Diagonal((1, 1, 1, 1))
        parts = []
        for r in who:
            if 'limbs' in r: bones, size = bend.matrices(r['limbs']), Matrix.Scale(r['size'], 4); continue
            src = files[r['file']][r['part']]; p = r.get('place')
            o = bpy.data.objects.new(r['part'], src.data.copy()); bpy.context.scene.collection.objects.link(o); parts.append(o)
            if bend.bends(src.data): o.data = bend.bent(src.data, src.matrix_world, bones); o.matrix_world = at_ @ size @ FROM
            else: o.matrix_world = at_ @ Matrix(((p[0], p[3], p[6], p[9]), (p[1], p[4], p[7], p[10]), (p[2], p[5], p[8], p[11]), (0, 0, 0, 1))) @ FROM @ src.matrix_world
            o.data.materials.clear(); o.data.materials.append(material('Goods') if r['file'].startswith('ExpressLane') and not r['tint'] else paint(r, o.data.color_attributes[0].name))
            for a in o.data.color_attributes: a.name = 'Col' if a == o.data.color_attributes[0] else a.name
            for s in o.data.materials[0].node_tree.nodes:
                if s.type == 'VERTEX_COLOR': s.layer_name = 'Col'
        # Leaning, a cart would be in the floor on one side: up it goes, onto two wheels.
        low = min((o.matrix_world @ v.co).z for o in parts if o.name.startswith(('Frame', 'Tint')) for v in o.data.vertices)
        for o in parts: o.matrix_world.translation.z += 0.004 - low
        made.append(parts)
    for parts in files.values():
        for o in parts.values(): o.hide_render = True
    return made


def words():
    """What the game writes on the signs over the aisles."""
    from textures import DEPARTMENTS
    m = shop.Room('Words')
    mid, strip = shop.SIGN_LOW + 0.42, lambda d: (d % 2 * 0.5, 1 - (d // 2 + 1) / 8, d % 2 * 0.5 + 0.5, 1 - d // 2 / 8)
    for z, row in zip(HALVES, SIGNS):
        for i, x in enumerate(AISLES):
            here = [DEPARTMENTS.index(n) for n in row[i].split()]
            m.picture(x + 0.76, z - 0.2, 180, mid - 0.34, 0.34, 0.68, shop.digit(i + 1), 'Sign', 0.036)
            for d, up in zip(here, (0,) if len(here) == 1 else (0.185, -0.185)): m.picture(x - 0.20, z - 0.2, 180, mid + up - 0.1775, 1.42, 0.355, strip(d), 'Sign', 0.036)
    return m.objects()[1]


def menu(size=SIZE, samples=40, out=OUT):
    from PIL import Image
    sc = light.begin(samples, True)
    words()
    room = [o for o in bpy.data.objects if o.type == 'MESH']
    red, blue = riders()
    light.lamp('AREA', spot(-1.8, 2.2, 2.6), 26, 1.2, (1, 0.90, 0.78), (0.35, -1, -0.7)); light.lamp('AREA', spot(0.4, 8.4, 2.9), 60, 1.6, (1, 0.94, 0.86), (0, 1, -0.75))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    a, b = (spot(p[0], p[1], p[2]) for p in (EYE, AIM)); a, b = Vector(a), Vector(b)
    cam.data.lens, cam.location, cam.rotation_euler = LENS, a, (b - a).to_track_quat('-Z', 'Y').to_euler()
    every = room + blue + red
    r = sc.render; r.resolution_x = r.resolution_y = size; r.resolution_percentage = 100; sc.cycles.use_denoising = True
    sc.view_settings.view_transform = 'Raw'; r.image_settings.file_format, r.image_settings.color_mode = 'OPEN_EXR', 'RGBA'

    def shot(name, seen, clear):
        for o in every: o.visible_camera = o in seen
        r.film_transparent = clear; r.filepath = os.path.join(WORK, name + '.exr'); bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(r.filepath); im.colorspace_settings.name = 'Non-Color'
        c = np.empty(size * size * 4, np.float32); im.pixels.foreach_get(c); c = c.reshape(size, size, 4)[::-1]; bpy.data.images.remove(im)
        a = np.clip(c[..., 3:], 0, 1); c = c[..., :3] / np.maximum(a, 1e-4) * light.BRIGHT * 1.15
        c = np.clip(c / (1 + c.max(-1, keepdims=True) * 0.18), 0, 1) ** (1 / 2.2); c = c + (c * c * (3 - 2 * c) - c) * 0.2  # Calm in Mart.cginc, and a little more contrast
        p = Image.fromarray((np.concatenate([c, a], -1) * 255 + 0.5).astype(np.uint8), 'RGBA')
        (p if clear else p.convert('RGB')).save(os.path.join(out, name + '.png'), optimize=True); print(name, flush=True)
    shot('Menu0', room, False); shot('Menu1', blue, True); shot('Menu2', red, True)
    from bpy_extras.object_utils import world_to_camera_view
    for who, parts in (('Red', red), ('Blue', blue)):
        for o in parts:
            if o.name.startswith('Frame'): q = world_to_camera_view(sc, cam, o.matrix_world @ Vector(np.mean([tuple(v) for v in o.bound_box], 0))); print(f'{who}: middle of the cart at {(q.x - 0.5) * 330:.0f}, {(0.5 - q.y) * 330:.0f}', flush=True)


if __name__ == '__main__':
    if 'quick' in sys.argv: menu(420, 12, WORK)
    else: menu()
