"""The menu's picture: somebody with a banana, and somebody with a telly who minds. Three pictures from the same eye (the pit, the one
behind, the one in front), so that GameArt.cs can move them by themselves; and the banana of the scoreboard.
python menu.py draft for a quick look (work/), python menu.py for the real thing."""
from base import *
import diver, furnace, ground, junk, pit

RED, BLUE = (0.80, 0.045, 0.03), (0.03, 0.19, 0.72)  # Make.PlayerColors, as paint
SUN = (-0.50, 0.55, -0.67)


def painted(objs, color):
    """The suits again, in a player's colour."""
    done = {}
    for o in objs:
        for s in o.material_slots:
            if s.material is None or not s.material.name.startswith('Suit'): continue
            if 'suit' not in done:
                done['suit'] = m = s.material.copy()
                [n for n in m.node_tree.nodes if n.type == 'MIX'][0].inputs['B'].default_value = (*color, 1)
            s.material = done['suit']
    return objs


def bend(a, b, one, two, way):
    """Two bones from a towards b: the joint between them, and where b ends up."""
    to = b - a; far = min(to.length, (one + two) * 0.985); to.normalize(); b = a + to * far
    along = (one * one - two * two + far * far) / (2 * far)
    way = Vector(way); way = (way - to * way.dot(to)).normalized()
    return a + to * along + way * math.sqrt(max(0, one * one - along * along)), b


def figure(p, h, hands, feet, up=(0, 1, 0), look=(0, 0, 1), hip=0.86, grasp=('HandGrip', 'HandGrip'), elbows=((-1, -0.4, -0.3), (1, -0.4, -0.3)), knees=(0, 0.1, 1), fingers=None):
    """Somebody who faces +z (game axes), with their hands and ankles where they are told to be, left first."""
    who = Piece('Posed'); up = Vector(up).normalized(); hip = Vector((0, hip, 0)); right = up.cross(Vector((0, 0, 1))).normalized(); ahead = right.cross(up)
    at_ = lambda x, y, z: hip + right * x + up * y + ahead * z
    diver.limb(who, p, 'Torso', hip, ahead, up); diver.limb(who, p, 'Head', at_(0, 0.555, 0.005), look, up)
    for i, s in enumerate((-1, 1)):
        a = at_(0.215 * s, 0.43, 0); b, c = bend(a, Vector(hands[i]), diver.UPPER, diver.FORE, elbows[i]); out = b - (a + c) / 2
        diver.limb(who, p, 'UpperArm', a, b - a, out, s < 0); diver.limb(who, p, 'Forearm', b, c - b, out, s < 0)
        way, palm = fingers[i] if fingers else (c - b, (0.4 * s, 1, 0.2))
        diver.limb(who, h, grasp[i], c, way, palm, s < 0)
        q = at_(0.095 * s, -0.02, 0); k, f = bend(q, Vector(feet[i]), diver.THIGH, diver.SHIN, knees); front = k - (q + f) / 2
        diver.limb(who, p, 'Thigh', q, k - q, front, s < 0); diver.limb(who, p, 'Shin', k, f - k, front, s < 0)
        toe = Vector((0.2 * s, 0, 1)) if f.y < 0.2 else Vector((0, -0.75, 0.6)); diver.limb(who, p, 'Foot', f, toe, (0, 1, 0.3) if f.y < 0.2 else (0, 0.6, 1), s < 0)
    return who


def put(model, x, y, z, yaw=0.0, tilt=0.0, roll=0.0, size=1.0):
    """Game axes: where, and turned the way Unity would."""
    root, made = model.objects(show=True)
    root.matrix_world = Matrix.Translation(G(x, y, z)) @ Matrix.Rotation(math.radians(-yaw), 4, 'Z') @ Matrix.Rotation(math.radians(tilt), 4, 'X') @ Matrix.Rotation(math.radians(roll), 4, 'Y') @ Matrix.Scale(size, 4)
    return made


def node(t, kind, **k):
    n = t.nodes.new(kind)
    for a, b in k.items():
        if hasattr(n, a): setattr(n, a, b)
        else: n.inputs[a].default_value = b
    return n


def sky(sc):
    w = sc.world = bpy.data.worlds.new('afternoon'); w.use_nodes = True
    t = w.node_tree; l = t.links; t.nodes.clear()
    at_, sep, ramp = node(t, 'ShaderNodeTexCoord'), node(t, 'ShaderNodeSeparateXYZ'), node(t, 'ShaderNodeValToRGB')
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0.02, (0.88, 0.74, 0.58, 1); e[1].position, e[1].color = 0.75, (0.06, 0.20, 0.48, 1); x = e.new(0.28); x.color = (0.30, 0.52, 0.74, 1)
    m, n = node(t, 'ShaderNodeMapping'), node(t, 'ShaderNodeTexNoise', Scale=2.6, Detail=8, Roughness=0.6, Distortion=0.4); m.inputs['Scale'].default_value = (1, 1, 3.4)
    c, over = node(t, 'ShaderNodeValToRGB'), node(t, 'ShaderNodeMix', data_type='RGBA'); c.color_ramp.elements[0].position, c.color_ramp.elements[1].position = 0.50, 0.70; over.inputs['B'].default_value = (1.05, 0.92, 0.78, 1)
    b, o = node(t, 'ShaderNodeBackground', Strength=0.95), node(t, 'ShaderNodeOutputWorld')
    l.new(at_.outputs['Generated'], sep.inputs[0]); l.new(sep.outputs['Z'], ramp.inputs[0]); l.new(at_.outputs['Generated'], m.inputs[0]); l.new(m.outputs[0], n.inputs['Vector']); l.new(n.outputs[0], c.inputs[0])
    l.new(c.outputs[0], over.inputs['Factor']); l.new(ramp.outputs[0], over.inputs['A']); l.new(over.outputs['Result'], b.inputs[0]); l.new(b.outputs[0], o.inputs[0])


def bulb(color, bright):
    m = bpy.data.materials.new('bulb'); m.use_nodes = True
    b = [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Base Color'].default_value = b.inputs['Emission Color'].default_value = (*color, 1); b.inputs['Emission Strength'].default_value = bright
    return m


def lamp(kind, where, power, color, to=None, size=0.03):
    l = bpy.data.lights.new('lamp', kind); l.energy, l.color = power, color
    if kind == 'SUN': l.angle = size
    elif kind == 'AREA': l.size = size
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new('lamp', l); o.location = G(*where)
    if to is not None: o.rotation_euler = (G(*to) - G(*where)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)


def camera(eye, to, angle):
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(cam)
    cam.location, cam.data.angle, cam.data.clip_end = G(*eye), math.radians(angle), 400
    cam.rotation_euler = (G(*to) - G(*eye)).to_track_quat('-Z', 'Y').to_euler()
    return cam


def heap(things, x, y, z, wide, deep, n, seed):
    """Rubbish strewn round somebody's feet."""
    r = np.random.default_rng(seed); names = [k for k in things if not k.startswith(('Banana', 'Peel', 'Tv', 'Paper'))]; made = []
    for _ in range(n):
        a, b = r.uniform(-1, 1), r.uniform(-1, 1)
        made += put(things[names[r.integers(len(names))]], x + a * wide, y + 0.16 * (1 - a * a) - 0.10 + r.uniform(0, 0.08), z + b * deep, r.uniform(0, 360), r.uniform(-50, 50), r.uniform(-50, 50))
    return made


def draw(size=900, samples=72, out=OUT):
    kit.clear()
    sc = bpy.context.scene
    sky(sc)
    things = junk.everything()
    whole, parts = pit.build(1200)
    back = [o for m in (whole, pit.rim(parts[0]), pit.skyline(), furnace.furnace()) for o in m.objects(show=True)[1]]
    for o in back:
        if o.name.startswith('Flap'): o.hide_render = True  # open, so that the fire shows
        if o.name.startswith('Fire'): o.material_slots[0].material = bulb((1.0, 0.16, 0.015), 7)
        if o.name.startswith('Bulb'): o.material_slots[0].material = bulb(RED if o.name[4] == '0' else BLUE, 5 if o.name[4:6] in ('00', '01', '10') else 0.05)
    p, h = diver.light(diver.body()), diver.light(diver.hands())

    # Behind: the telly goes up over their head.
    foe = figure(p, h, hands=((-0.27, 1.92, 0.10), (0.27, 1.92, 0.10)), feet=((-0.24, 0.08, 0.16), (0.26, 0.08, -0.30)), up=(0, 1, -0.10), look=(0.05, -0.16, 1), hip=0.84, grasp=('HandOpen', 'HandOpen'),
                 elbows=((-1, 0, 0.5), (1, 0, 0.5)), fingers=(((0.35, 0.95, 0), (-1, 0.3, 0)), ((-0.35, 0.95, 0), (1, 0.3, 0))))
    X, Z, YAW = 1.25, 11.3, 192; Y = float(ground.height(X, Z)) + 0.30
    behind = painted(put(foe, X, Y, Z, YAW), BLUE) + put(things['Tv'], X, Y + 2.10, Z - 0.05, YAW, 14, 5) + heap(things, X, Y + 0.02, Z - 0.1, 0.95, 0.55, 34, 4)
    # In front: off with the banana.
    me = figure(p, h, hands=((-0.34, 1.88, 0.22), (0.55, 1.00, 0.10)), feet=((-0.14, 0.44, -0.62), (0.12, 0.08, 0.34)), up=(0.04, 1, 0.20), look=(-0.05, 0.12, 1), hip=0.80, grasp=('HandGrip', 'HandFist'),
                elbows=((-1, 0.1, 0.2), (1, 0.1, -0.7)), fingers=(((0.1, 1, 0.25), (-0.5, -0.2, -1)), ((-0.2, 0.5, 1), (0.8, 0.6, 0))))
    X, Z, YAW = -0.80, 9.25, 168; Y = float(ground.height(X, Z)) + 0.05
    front = painted(put(me, X, Y, Z, YAW), RED) + put(things['Banana'], X + 0.33, Y + 1.98, Z - 0.30, 25, 0, 38, 1.5) + heap(things, X, Y - 0.12, Z - 0.05, 0.85, 0.5, 30, 9)
    for name, x, y, z, a, b, c in (('Duck', 1.02, 1.42, 0.3, 30, -30, 20), ('Can', 0.72, 0.85, -0.4, 40, 60, 30), ('Pizza', -1.02, 1.35, 0.5, 160, 60, 30), ('Boot', -0.80, 2.05, 0.4, 90, 40, 60)):
        front += put(things[name], X + x, Y + y, Z + z, a, b, c)

    lamp('SUN', (0, 0, 0), 5.2, (1.0, 0.82, 0.60), [-v for v in SUN], 0.025)
    lamp('POINT', (-0.9, 1.75, 14.35), 130, (1.0, 0.36, 0.08), size=0.12)
    lamp('AREA', (2.4, 3.0, 6.0), 60, (0.65, 0.80, 1.0), (-0.6, 1.3, 9.2), 2.0)
    eye = (0.25, float(ground.height(0.25, 6.4)) + 0.75, 6.4)
    cam = camera(eye, (0.10, 1.95, 11.0), 58)
    bpy.context.view_layer.update()
    sc.render.resolution_x = sc.render.resolution_y = size
    from bpy_extras.object_utils import world_to_camera_view
    q = world_to_camera_view(sc, cam, G(*(-0.9, 1.55, 14.2))); print(f'the fire at {(q.x - 0.5) * 330:.0f}, {(0.5 - q.y) * 330:.0f}', flush=True)
    sc.view_settings.look = 'AgX - Medium High Contrast'
    layers = [back, behind, front]
    for i, l in enumerate(layers):
        for j, k in enumerate(layers):
            for o in k: o.visible_camera = j == i
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples, (0, 0, 0), 0.75)


def icon(size=256, samples=48, out=OUT):
    kit.clear()
    sc = bpy.context.scene
    sc.world = bpy.data.worlds.new('white'); sc.world.use_nodes = True
    root, made = junk.everything()['Banana'].objects(show=True)
    root.rotation_euler = [math.radians(v) for v in (0, 0, 0)]
    bpy.context.view_layer.update()
    spots = [o.matrix_world @ v.co for o in made for v in o.data.vertices]
    low, high = (Vector([f(v[k] for v in spots) for k in range(3)]) for f in (min, max))
    mid = (low + high) / 2
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(high - low) * 1.08
    cam.location = mid + Vector((0.12, -1.0, 0.35)); cam.rotation_euler = (mid - cam.location).to_track_quat('-Z', 'Y').to_euler()
    l = bpy.data.lights.new('sun', 'SUN'); l.energy, l.angle = 3.4, 0.2; o = bpy.data.objects.new('sun', l); o.rotation_euler = Vector((0.5, 0.8, -0.7)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    sc.render.film_transparent = True; sc.render.image_settings.color_mode = 'RGBA'; sc.view_settings.look = 'AgX - Medium High Contrast'
    path = os.path.join(out, 'Banana.png')
    kit.render(path, cam, (size, size), samples, (0.9, 0.9, 0.9), 0.5)
    from PIL import Image, ImageEnhance
    pic = Image.open(path).convert('RGBA')
    bright = ImageEnhance.Color(pic.convert('RGB')).enhance(2.3); bright.putalpha(pic.getchannel('A')); bright.save(path)  # small and seen in passing


if __name__ == '__main__':
    quick = 'draft' in sys.argv
    if 'icon' in sys.argv or len(sys.argv) == 1: icon(**(dict(out=WORK) if quick else {}))
    if 'icon' not in sys.argv: draw(**(dict(size=420, samples=10, out=WORK) if quick else {}))
