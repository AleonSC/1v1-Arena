"""Pictures from Blender:

    python3 look.py out.png <view> [samples] [width]     quick ones while modelling: red, blue, back, face, faceblue, colt, the name of any model, or fight
    python3 look.py menu [0 1 2]                         Menu0-2.png, the picture on the menu: the train in the desert, blue, red
    python3 look.py cards [Shoot ...]                    CardShoot, CardDuck, CardKick and CardSwitch.png: the moves you pick
"""
import json, sys
from base import *
import export
material = kit.material
from desert import TILE, swell

with open(os.path.join(HERE, 'moment.json')) as f: MOMENT = json.load(f)  # moments of a fight, in the game's axes, as TrainPose had them
MIDDLE, ENGINE = (0, 11.8, 23.0), 28.3  # TrainLine.Middle and EngineAt
sc = None


def game(p): return Vector((-p[0], -p[2], p[1]))


def placed(where, forward, up):
    """Where something goes that faces -y with its head up."""
    f, u = game(forward).normalized(), game(up); u = (u - f * u.dot(f)).normalized()
    y = -f
    return Matrix.Translation(game(where)) @ Matrix((y.cross(u), y, u)).transposed().to_4x4()


def person(who, moment=None):
    """One of the two, standing about or as they are in moment.json, with everything they have on them."""
    import gunman
    dye[0] = who
    root, made = export.make('Gunman')
    for o in list(made):
        if o.name.startswith(('FaceBlue', 'FaceRed', 'FaceBlue')[who]): made.remove(o); bpy.data.objects.remove(o)
    hat, more = export.make(('HatRed', 'HatBlue', 'HatBlue')[who])
    if not moment:
        hat.location = (0, 0, gunman.z(1.70))
        bpy.context.view_layer.update()
        return made + more
    sk, bones = gunman.skeleton(), moment['bones']
    names = list(bones)
    for i, n in enumerate(names):
        side = 1 if n[-1] == 'L' else -1
        if n == 'Head': along, pole = (0, 0, 1), (0, -1, 0)
        elif n[:4] == 'Hand': along, pole = (side * 0.05, -0.015, -0.14), (0, -1, 0)
        elif n[:4] == 'Foot': along, pole = (0, -0.17, -0.065), (0, 0, 1)
        else: along, pole = sk[names[i + 1]][0] - sk[n][0], (0, 1, 0) if n[:3] in ('Arm', 'For') else (0, -1, 0)
        a, b, up = map(game, bones[n])
        turned = (frame(b - a, up) @ frame(along, pole).transposed()).to_4x4()
        root.pose.bones[n].matrix = Matrix.Translation(a) @ turned @ Matrix.Translation(-sk[n][0]) @ root.data.bones[n].matrix_local
        bpy.context.view_layer.update()
    hat.matrix_world = placed(moment['hat'][0], moment['hat'][2], moment['hat'][1])
    colt, gun = export.make('Colt')
    colt.matrix_world = placed(*moment['gun'])
    me = bpy.data.meshes.new('Coat')
    t = MOMENT['triangles']
    me.from_pydata([game(v) for v in moment['coat']], [], [t[i:i + 3] for i in range(0, len(t), 3)])
    col = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
    for c in col.data: c.color_srgb = (0.93, 0.91, 0.87, 1)
    me.shade_smooth()
    me.materials.append(material('Dyed'))
    coat = bpy.data.objects.new('Coat_Dyed', me); bpy.context.scene.collection.objects.link(coat)
    return made + more + gun + [coat]


def put(name, x, y, z, turned=0.0, size=1.0):
    root, _ = export.make(name)
    root.matrix_world = Matrix.Translation(game((x, y, z))) @ turn(0, 0, -turned) @ scale(size)
    return root


def daylight(strength=5.0):
    global sc
    sc = bpy.context.scene
    L = bpy.data.lights.new('sun', 'SUN'); L.energy, L.color, L.angle = strength, (1, 0.76, 0.50), 0.02
    o = bpy.data.objects.new('sun', L); o.rotation_euler = SUN.to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o)
    sc.view_settings.view_transform, sc.view_settings.look = 'AgX', 'AgX - Punchy'


def evening():
    """A sky that goes from peach to violet, with long clouds in it."""
    w = sc.world = bpy.data.worlds.new('evening'); w.use_nodes = True
    n, l = w.node_tree.nodes, w.node_tree.links
    at_, part, ramp, long_, cloud, k, both = (n.new('ShaderNode' + q) for q in ('TexCoord', 'SeparateXYZ', 'ValToRGB', 'Mapping', 'TexNoise', 'MapRange', 'Mix'))
    l.new(at_.outputs['Generated'], part.inputs[0]); l.new(part.outputs['Z'], ramp.inputs[0])
    e = ramp.color_ramp.elements
    e[0].position, e[0].color, e[1].position, e[1].color = 0.0, (0.98, 0.47, 0.22, 1), 0.62, (0.075, 0.075, 0.24, 1)
    m = e.new(0.16); m.color = (0.62, 0.27, 0.27, 1)
    long_.inputs['Scale'].default_value, long_.inputs['Rotation'].default_value = (1.1, 3.2, 11), (0, 0, 0.5)
    l.new(at_.outputs['Generated'], long_.inputs[0]); l.new(long_.outputs[0], cloud.inputs['Vector']); cloud.inputs['Detail'].default_value = 5
    k.inputs['From Min'].default_value, k.inputs['From Max'].default_value, k.inputs['To Max'].default_value = 0.52, 0.72, 0.75
    l.new(cloud.outputs['Fac'], k.inputs['Value'])
    both.data_type = 'RGBA'; l.new(k.outputs[0], both.inputs['Factor']); l.new(ramp.outputs[0], both.inputs['A']); both.inputs['B'].default_value = (1.0, 0.50, 0.40, 1)
    l.new(both.outputs['Result'], n['Background'].inputs[0])


def hazy():
    """Everything takes on the colour of the horizon, the further away it is."""
    for m in bpy.data.materials:
        if not m.use_nodes or m.name in bpy.data.brushes: continue
        n, l = m.node_tree.nodes, m.node_tree.links
        out = next((x for x in n if x.type == 'OUTPUT_MATERIAL'), None)
        if out is None or not out.inputs['Surface'].links: continue
        was = out.inputs['Surface'].links[0].from_socket
        far, k, e, mix_ = n.new('ShaderNodeCameraData'), n.new('ShaderNodeMapRange'), n.new('ShaderNodeEmission'), n.new('ShaderNodeMixShader')
        l.new(far.outputs['View Distance'], k.inputs['Value'])
        k.inputs['From Min'].default_value, k.inputs['From Max'].default_value, k.inputs['To Max'].default_value = 40, 900, 0.85
        e.inputs['Color'].default_value = (0.86, 0.42, 0.24, 1)
        l.new(k.outputs['Result'], mix_.inputs['Fac']); l.new(was, mix_.inputs[1]); l.new(e.outputs[0], mix_.inputs[2]); l.new(mix_.outputs[0], out.inputs['Surface'])


def desert():
    for i in range(-1, 8): put('Desert', 0, RAIL, i * TILE)
    for i in range(-1, 5): put('Track', 0, RAIL, i * TILE)
    ground = lambda x, z: RAIL + float(swell(np.array([-x]), np.array([-z]))[0])
    for x, z in ((-5.6, 22), (-5.6, 58), (-5.6, 94)): put('Pole', x, ground(x, z), z)
    for name, x, z, a, s in (('Saguaro', -11, 17, 30, 1.3), ('Saguaro', -21, 34, 200, 1.0), ('Saguaro', 7.5, 38, 80, 1.1), ('Rocks', -13, 12, 60, 1.5), ('Rocks', -26, 52, 10, 2.2), ('Cactus', -6.8, 14, 0, 1.2), ('Brush', -8, 7, 0, 1.3), ('Brush', -15, 27, 90, 1.4), ('Saguaro', -40, 75, 0, 1.2)):
        put(name, x, ground(x, z) - 0.05, z, a, s)
    for name, x, z, a, s in (('Mesa1', -150, 250, 20, 1.0), ('Mesa3', -62, 300, 80, 1.0), ('Mesa2', -330, 300, 0, 1.1), ('Mesa4', 40, 520, 0, 1.0)): put(name, x, RAIL - 2, z, a, s)
    bpy.ops.mesh.primitive_plane_add(size=5000, location=(0, 0, RAIL - 1.6))
    o = bpy.context.object
    col = o.data.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
    for c in col.data: c.color_srgb = (0.80, 0.56, 0.37, 1)
    o.data.materials.append(material('Sand'))


def train():
    for i, n in enumerate(('Boxcar', 'Coach', 'Express')): put(n, 0, 0, MIDDLE[i])
    put('Engine', 0, 0, ENGINE)
    for z in (-4.25, -2.35, 2.35, 4.25, 7.35, 9.25): put('Wheels', 0, RAIL + 0.42, z)


def eye(at_, aim, fov):
    c = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(c)
    c.location, c.data.angle, c.data.clip_end = game(at_), math.radians(fov), 3000
    c.rotation_euler = (game(aim) - game(at_)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.view_layer.update()
    return c


def fight(path, size, samples, only=(0, 1, 2)):
    """path: with a {} where the number of the layer goes, or just one picture of everything."""
    from bpy_extras.object_utils import world_to_camera_view
    daylight(8.0); evening(); desert(); train()
    layers = [[], person(1, MOMENT['blue']), person(0, MOMENT['red'])]
    hazy()
    cam = eye((1.95, 0.95, -4.75), (0.02, 1.13, 0), 45)
    sc.render.resolution_x = sc.render.resolution_y = size[0]
    gun = MOMENT['red']['gun']; muzzle = Matrix.Translation((0, -0.262, 0.071))
    p = world_to_camera_view(sc, cam, (placed(*gun) @ muzzle).translation)
    print('red\'s muzzle on the canvas: %.0f, %.0f' % ((p.x - 0.5) * 300, (0.5 - p.y) * 300))
    people = layers[1] + layers[2]
    place = [o for o in bpy.data.objects if o.type == 'MESH' and o not in people]
    if '{}' not in path: return kit.render(path, cam, size, samples, exposure=0.75)
    for i in only:
        for o in people: o.visible_camera = o in layers[i]
        for o in place: o.visible_camera = i == 0
        for j in range(3):  # nobody is in anybody's picture but the ones behind them
            for o in layers[j]: o.hide_render = j > i
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(path.format(i), cam, size, samples, exposure=0.75)


# Each move, and where to look at it from: a spot, what's in the middle, and how wide.
VIEWS = {'Shoot': ((5.0, 1.35, -2.75), (0.42, 0.93, -2.27), 23.5), 'Duck': ((5.0, 1.0, -3.15), (0.42, 0.52, -2.68), 17.5), 'Kick': ((5.0, 1.0, -0.95), (0.42, 0.48, -0.36), 22), 'Switch': ((1.1, 1.2, 2.2), (0.09, 0.93, -2.6), 22.5)}


def card(name, path, size, samples):
    """Somebody in a pale coat, on nothing: whose card it is, the card itself says."""
    daylight(4.0)
    person(2, MOMENT[name])
    cam = eye(*VIEWS[name])
    for where, power, colour in (((-3.5, 2.6, VIEWS[name][1][2] - 2.0), 260, (0.62, 0.70, 1)), ((2.5, 3.2, VIEWS[name][1][2] + 3.2), 130, (1, 0.9, 0.8))):
        L = bpy.data.lights.new('l', 'AREA'); L.energy, L.size, L.color = power, 2.0, colour
        o = bpy.data.objects.new('l', L); o.location = game(where); o.rotation_euler = (game(VIEWS[name][1]) - o.location).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(o)
    sc.render.film_transparent = True
    sc.render.image_settings.color_mode = 'RGBA'
    kit.render(path, cam, (size, size), samples, (0.36, 0.32, 0.34), 0.75)


if __name__ == '__main__':
    kit.clear()
    if sys.argv[1] == 'menu': fight(os.path.join(OUT, 'Menu{}.png'), (1024, 1024), 40, [int(v) for v in sys.argv[2:]] or (0, 1, 2))
    elif sys.argv[1] == 'cards':
        for n in sys.argv[2:] or VIEWS: kit.clear(); card(n, os.path.join(OUT, f'Card{n}.png'), 320, 48)
    else:
        out, view = sys.argv[1], sys.argv[2]
        samples, wide = int(sys.argv[3]) if len(sys.argv) > 3 else 10, int(sys.argv[4]) if len(sys.argv) > 4 else 700
        if view == 'fight': fight(out, (wide, wide), samples); sys.exit()
        if view in VIEWS: card(view, out, wide, samples); sys.exit()
        how = {'red': dict(view=(0.35, -1, 0.12), lens=70, far=4.6), 'blue': dict(view=(-0.35, -1, 0.12), lens=70, far=4.6), 'back': dict(view=(-0.6, 1, 0.25), lens=70, far=4.6),
               'face': dict(view=(0.45, -1, 0.0), target=(0, 0, 1.68), lens=90, far=1.6), 'faceblue': dict(view=(0.45, -1, 0.0), target=(0, 0, 1.68), lens=90, far=1.6),
               'Colt': dict(view=(1, -0.35, 0.2), lens=50, far=0.55),
               'Ridge': dict(view=(0.35, -1, 0.10), target=(0, -11, 4), lens=40, far=17)}.get(view, dict(view=(0.8, -1, 0.45)))
        shown = person(1 if view in ('blue', 'faceblue') else 0) if view in ('red', 'blue', 'back', 'face', 'faceblue') else export.make(view)[1]
        kit.picture(out, shown, (wide, wide), samples=samples, **how)
