"""Pictures from Blender:

    python3 look.py out.png <view> [samples] [width]     quick ones while modelling: walker, back, face, stick, deck, gorge, fight
    python3 look.py menu                                 Menu0-2.png, the picture on the menu: the gorge, blue on the rope, red
"""
import json, sys
from base import *
import export

HALF = 6.55  # of the rope: WireRope.Half
with open(os.path.join(HERE, 'moment.json')) as f: MOMENT = json.load(f)  # a moment of a fight, in the game's axes, as WirePose had it
HAZE = (0.50, 0.74, 0.92)
sc = None


def game(p): return Vector((-p[0], -p[2], p[1]))


def rope_at(z):
    """As RopeAt in Wire.cginc has it."""
    s = min(1, abs(z) / HALF)
    x, y = 0, -0.1 * (1 - s * s)
    for ax, ay, az in MOMENT['rope']:
        k = max(0, (z + HALF) / (az + HALF) if z < az else (HALF - z) / (HALF - az))
        x += ax * k; y += ay * k
    return x, y


def rope():
    root, made = export.make('Rope')
    for o in made:
        for v in o.data.vertices:
            x, y = rope_at(-v.co.y)
            v.co.x -= x; v.co.z += y
    return made


def frame(along, pole):
    a = Vector(along).normalized(); p = Vector(pole); p = (p - a * p.dot(a)).normalized()
    return Matrix((a, p, a.cross(p))).transposed()


def walker(who):
    """One of the two, 0 or 1, as they stand in moment.json."""
    m, sk = MOMENT[('red', 'blue')[who]], export.walker.skeleton()
    dye[0] = who
    rig, made = export.make('Walker')
    other = ('HairBlue', 'HairRed')[who]
    for o in [o for o in made if o.name.startswith(other)]: made.remove(o); bpy.data.objects.remove(o)
    names = [n for n in m if n != 'stick']
    for i, n in enumerate(names):
        side = 1 if n[-1] == 'L' else -1
        if n == 'Head': along, pole = (0, 0, 1), (0, -1, 0)
        elif n[:4] == 'Hand': along, pole = (side * 0.05, -0.015, -0.14), (0, -1, 0)
        elif n[:4] == 'Foot': along, pole = (0, -0.17, -0.065), (0, 0, 1)
        else: along, pole = sk[names[i + 1]][0] - sk[n][0], (0, 1, 0) if n[:3] in ('Arm', 'For') else (0, -1, 0)
        a, b, up = map(game, m[n])
        turn = (frame(b - a, up) @ frame(along, pole).transposed()).to_4x4()
        rig.pose.bones[n].matrix = Matrix.Translation(a) @ turn @ Matrix.Translation(-sk[n][0]) @ rig.data.bones[n].matrix_local
        bpy.context.view_layer.update()
    root, stick = export.make('Stick')
    way = game(m['stick'][1]).normalized()  # from the left end to the right one; here +x is left
    root.matrix_world = Matrix.Translation(game(m['stick'][0])) @ frame(-way, (0, 0, 1)).to_4x4()
    return made + stick


def world():
    global sc
    sc = bpy.context.scene
    L = bpy.data.lights.new('sun', 'SUN'); L.energy, L.color, L.angle = 5.2, (1, 0.85, 0.63), 0.02
    o = bpy.data.objects.new('sun', L); o.rotation_euler = SUN.to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o)


def hazy():
    """Everything turns bluer the further away it is."""
    for m in bpy.data.materials:
        if not m.use_nodes or m.name in bpy.data.brushes: continue
        n, l = m.node_tree.nodes, m.node_tree.links
        out = next((x for x in n if x.type == 'OUTPUT_MATERIAL'), None)
        if out is None or not out.inputs['Surface'].links: continue
        if m.name.startswith('Rock'):
            b = next(x for x in n if x.type == 'BSDF_PRINCIPLED')
            t, k = n.new('ShaderNodeTexNoise'), n.new('ShaderNodeBump')
            t.inputs['Scale'].default_value, t.inputs['Detail'].default_value = 2.2, 9; k.inputs['Strength'].default_value, k.inputs['Distance'].default_value = 0.9, 0.35
            g = n.new('ShaderNodeNewGeometry'); l.new(g.outputs['Position'], t.inputs['Vector']); l.new(t.outputs['Fac'], k.inputs['Height']); l.new(k.outputs['Normal'], b.inputs['Normal'])
        was = out.inputs['Surface'].links[0].from_socket
        far, k, e, mix_ = n.new('ShaderNodeCameraData'), n.new('ShaderNodeMapRange'), n.new('ShaderNodeEmission'), n.new('ShaderNodeMixShader')
        l.new(far.outputs['View Distance'], k.inputs['Value'])
        k.inputs['From Min'].default_value, k.inputs['From Max'].default_value, k.inputs['To Max'].default_value = 13, 130, 0.9
        e.inputs['Color'].default_value = (*HAZE, 1)
        l.new(k.outputs['Result'], mix_.inputs['Fac']); l.new(was, mix_.inputs[1]); l.new(e.outputs[0], mix_.inputs[2]); l.new(mix_.outputs[0], out.inputs['Surface'])


def gorge():
    export.make('Gorge')
    for s in (0, 1):
        dye[0] = s
        root, _ = export.make('Deck')
        root.rotation_euler, root.location = (0, 0, math.pi * s), (0, HALF * (1 - 2 * s), 0)
    bpy.ops.mesh.primitive_plane_add(size=600, location=(0, 0, -30))
    m = bpy.data.materials.new('river'); m.use_nodes = True
    b = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value, b.inputs['Roughness'].default_value = (0.05, 0.2, 0.19, 1), 0.2
    bpy.context.object.data.materials.append(m)


def eye(at, aim, fov):
    c = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(c)
    c.location, c.data.angle, c.data.clip_end = at, math.radians(fov), 900
    c.rotation_euler = (Vector(aim) - Vector(at)).to_track_quat('-Z', 'Y').to_euler()
    return c


def fight(path, size, samples, only=None):
    """path: with a {} where the number of the layer goes, or just one picture of everything."""
    world(); gorge()
    layers = [[], rope() + walker(1), walker(0)]
    hazy()
    red = game(MOMENT['red']['Hips'][0])
    sc.view_settings.view_transform, sc.view_settings.look = 'AgX', 'AgX - Punchy'
    cam = eye(red + game((2.95, 0.55, -0.35)), red + game((0, 0.10, 0.86)), 49)
    people = layers[1] + layers[2]
    place = [o for o in bpy.data.objects if o.type == 'MESH' and o not in people]
    sky = (0.26, 0.50, 0.80)
    if '{}' not in path: return kit.render(path, cam, size, samples, sky, 0.85)
    for i in range(3):
        for o in people: o.visible_camera = o in layers[i]
        for o in place: o.visible_camera = i == 0
        for j in range(3):  # nobody is in anybody's picture but the ones behind them
            for o in layers[j]: o.hide_render = j > i
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(path.format(i), cam, size, samples, sky, 0.85)


if __name__ == '__main__':
    kit.clear()
    if sys.argv[1] == 'menu': fight(os.path.join(OUT, 'Menu{}.png'), (1024, 1024), 64)
    else:
        out, view = sys.argv[1], sys.argv[2]
        samples, wide = int(sys.argv[3]) if len(sys.argv) > 3 else 16, int(sys.argv[4]) if len(sys.argv) > 4 else 900
        if view == 'fight': fight(out, (wide, wide), samples)
        elif view == 'gorge':
            world(); gorge(); export.make('Rope'); hazy()
            kit.render(out, eye((1.2, 9.3, 2.4), (0, -3, 0.6), 75), (wide, wide * 5 // 8), samples, (0.34, 0.55, 0.80), 0.1)
        else:
            _, made = export.make({'stick': 'Stick', 'deck': 'Deck'}.get(view, 'Walker'))
            shown = [o for o in made if not o.name.startswith('HairBlue')]
            for o in made: o.hide_render = o not in shown
            how = {'walker': dict(view=(0.35, -1, 0.12), lens=70, far=4.6), 'back': dict(view=(-0.6, 1, 0.25), lens=70, far=4.6), 'face': dict(view=(0.45, -1, 0.05), target=(0, 0, 1.63), lens=90, far=1.35)}
            kit.picture(out, shown, (wide, wide), samples=samples, **how.get(view, {}))
