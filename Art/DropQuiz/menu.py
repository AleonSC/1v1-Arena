"""The picture on the menu, in three layers seen from one eye: the studio, with the trapdoor open and the host in stitches (Menu0),
whoever stood on it (Menu1), and the slime that waits for them (Menu2). Core/GameArt.cs lays them over each other and lets them drop.

    dotnet run --project ../../Tools/DropPoses     their poses, first
    python3 menu.py          Menu0-2.png
    python3 menu.py quick    small ones, in the work folder
"""
import random, sys, os
from base import *
import studio
sys.path.append(os.path.join(HERE, '..', 'GoldenParachute'))
from kids import kid, poses, fetch, lamp, show

MENU = 1024  # a square, 330 x 330 on the canvas of Core/GameArt.cs, with (0, 0) in its middle; 300 x 240 of it is always seen
HIGH = 0.62  # the trapdoor hangs higher than in the game, so that there's room to fall
LAUGH = ['................................', '................................', '.....###................###.....', '....#####..............#####....', '...###.###............###.###...', '..###...###..........###...###..', '..##.....##..........##.....##..',
         '................................', '................................', '................................', '.....######################.....', '.....######################.....', '......####################......', '.......##################.......', '........################........', '..........############..........', '.............######.............', '................................']


def shoot(path, samples, clear):
    sc = bpy.context.scene
    sc.render.engine, sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces = 'CYCLES', samples, True, 5
    sc.view_settings.view_transform, sc.view_settings.exposure = 'Standard', 0.25
    sc.render.film_transparent = clear
    sc.render.filepath, sc.render.image_settings.file_format, sc.render.image_settings.color_mode = path, 'PNG', 'RGBA' if clear else 'RGB'
    bpy.ops.render.render(write_still=True)


def path(i, size):
    return os.path.join(OUT if size == MENU else WORK, f'Menu{i}.png')


def lit(name, color, strength):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED')
    b.inputs['Base Color'].default_value = b.inputs['Emission Color'].default_value = (*rgb(color), 1); b.inputs['Emission Strength'].default_value = strength; b.inputs['Roughness'].default_value = 0.12
    return m


def bring(name, where, parts=None, team=None):
    """A model in its own colours. parts: which of its parts are somewhere else, and how."""
    made = []
    for whole, me, own in fetch(os.path.join(OUT, name + '.fbx'), name):
        part, made_of = whole.rsplit('_', 1) if '_' in whole else (whole, 'Shiny')
        o = show(name, me, where @ (parts or {}).get(part, Matrix()) @ own, [(-1, 2, team)] if part == 'Team' else [], 0.15 if made_of == 'Cloth' else 0.62)
        if made_of == 'Glow':
            m = o.data.materials[0].copy(); o.data.materials[0] = m; b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
            m.node_tree.links.new(b.inputs['Base Color'].links[0].from_socket, b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1.2
        o['part'] = part; made.append(o)
    return made


def face(o):
    """What's on the television: big dots, as in QuizFace.shader."""
    img = bpy.data.images.new('laugh', 32, 18); px = np.ones((18, 32, 4), np.float32)
    for y, row in enumerate(LAUGH):
        for x, c in enumerate(row): px[17 - y, x, :3] = (0.45, 1.0, 0.55) if c == '#' else (0.012, 0.06, 0.055)
    img.pixels = px.ravel().tolist(); m = bpy.data.materials.new('face'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; n.clear()
    t, e, u = n.new('ShaderNodeTexImage'), n.new('ShaderNodeEmission'), n.new('ShaderNodeOutputMaterial'); t.image, t.interpolation = img, 'Closest'; e.inputs[1].default_value = 1.2
    l.new(t.outputs[0], e.inputs[0]); l.new(e.outputs[0], u.inputs[0]); o.data.materials.clear(); o.data.materials.append(m)


def goo(dice):
    """The slime, and what flies off it."""
    n, wide, deep = 160, 6.0, 2.6; bm = bmesh.new(); rows = []
    for j in range(n // 2 + 1):
        row = []
        for i in range(n + 1):
            x, y = (i / n - 0.5) * wide - 0.7, -2.3 + deep * j / (n // 2); d = math.hypot(x + STAND, (y + 0.1) * 1.3)
            z = SLIME + 0.045 * math.sin(x * 3.1 + 1) * math.sin(y * 2.7) + 0.03 * math.sin(x * 6.3 + y * 4) + 0.16 * math.exp(-((d - 0.62) / 0.13) ** 2) - 0.05 * math.exp(-(d / 0.4) ** 2) + 0.05 * math.exp(-((d - 1.05) / 0.12) ** 2)
            row.append(bm.verts.new((x, y, z)))
        rows.append(row)
    for j in range(n // 2):
        for i in range(n): bm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]))
    me = bpy.data.meshes.new('goo'); bm.to_mesh(me); me.shade_smooth(); o = bpy.data.objects.new('goo', me); bpy.context.scene.collection.objects.link(o)
    m = lit('goo', '#4fd012', 0.16); me.materials.append(m); made = [o]
    for k in range(26):  # bubbles, and drops on their way
        a = dice.uniform(0, math.tau); r = dice.uniform(0.55, 0.95) if k < 15 else dice.uniform(0.9, 2.4)
        z = SLIME + dice.uniform(0.15, 0.62) * (1 if k < 15 else 0) + 0.01; s = dice.uniform(0.022, 0.060) if k < 15 else dice.uniform(0.05, 0.13)
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14, radius=s, location=(-STAND + math.cos(a) * r, -0.35 - abs(math.sin(a)) * r * 0.7, z)); b = bpy.context.object
        b.scale = (1, 1, dice.uniform(1.0, 1.5) if k < 15 else 0.7); b.data.shade_smooth(); b.data.materials.append(m); made.append(b)
    return made


def everything(size, samples):
    kit.clear(); m = studio.Everything(); m.objects(); studio.lamps(); studio.shine()
    back = []
    door = lambda s: move(s * 0.45, 0, -0.03) @ turn(0, s * -97, 0) @ move(-s * 0.45, 0, 0.03)
    bring('Podium', move(-STAND, 0, HIGH), {'DoorL': door(-1), 'DoorR': door(1)}, '#e8392e')
    host = bring('Host', move(-0.30, 0.50, -0.82) @ turn(0, 0, -10) @ scale(1.12, 1.12, 1.12), {'Head': turn(0, 9, 0), 'Screen': turn(0, 9, 0), 'Tips': turn(0, 9, 0)})
    for o in host:
        if o['part'] == 'Screen': face(o)
    back = [o for o in bpy.data.objects if o.type == 'MESH']
    P = poses('DropQuiz')['cheer']; P['mouth'], P['eyes'], P['angry'] = 'Oh', 1.0, False
    one, _ = kid(0, P, move(-STAND + 0.04, -0.72, -0.98) @ turn(0, 0, 10) @ turn(0, -9, 0) @ scale(1.12, 1.12, 1.12))
    front = goo(random.Random(8))
    lamp((-3.6, -4.2, 1.9), (-1.4, 0, -0.4), 1.4, 260, (1, 0.93, 0.84)); lamp((0.4, -4.2, 0.9), (-1.3, 0, -0.3), 1.5, 110, (0.75, 0.80, 1))
    c = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); bpy.context.scene.collection.objects.link(c); at_, to = Vector((-0.98, -6.6, 0.02)), Vector((-1.02, 0, -0.12))
    c.location = at_; c.rotation_euler = (to - at_).to_track_quat('-Z', 'Y').to_euler(); c.data.angle = math.radians(25.5); bpy.context.scene.camera = c
    bpy.context.scene.render.resolution_x = bpy.context.scene.render.resolution_y = size
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True; b = [n for n in w.node_tree.nodes if n.type == 'BACKGROUND'][0]; b.inputs[0].default_value, b.inputs[1].default_value = (0.05, 0.04, 0.10, 1), 1.0
    for i, k in enumerate((back, one, front)):
        for o in back + one + front:
            o.hide_render = False
            o.visible_camera = o in k
        for o in one + front: o.hide_render = i == 0 and o in one  # nobody's shadow stays behind when they move
        shoot(path(i, size), samples, i > 0)


if __name__ == '__main__':
    size, samples = (400, 12) if 'quick' in sys.argv else (MENU, 64)
    everything(size, samples)
