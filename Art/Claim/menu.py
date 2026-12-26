"""The picture on the menu, in three layers seen from one eye: the planet and its rocks (Menu0), blue with the cutter (Menu1), and red,
who tows gold home on a line (Menu2). Core/GameArt.cs lays them over each other, lets them drift, and adds the beam that cuts the line.

    python3 menu.py          Menu0-2.png
    python3 menu.py quick    small ones, in the work folder
"""
from base import *
import miner, ore
from bpy_extras.object_utils import world_to_camera_view
from mathutils import noise

MENU = 1024  # a square, 330 x 330 on the canvas of Core/GameArt.cs, with (0, 0) in its middle; 300 x 240 of it is always seen
SUN = Vector((-0.55, -0.62, 0.72)).normalized()
OLDER = dict(Spine='Hips', Chest='Spine', Neck='Chest', Head='Neck', UpperArmL='Chest', ForearmL='UpperArmL', HandL='ForearmL', UpperArmR='Chest', ForearmR='UpperArmR', HandR='ForearmR',
             ThighL='Hips', CalfL='ThighL', FootL='CalfL', ThighR='Hips', CalfR='ThighR', FootR='CalfR')


def astronaut(i, stand, turned, point, cutter=None):
    """turned: how far each bone of the trunk is turned (x, y, z). point: where the bones of the limbs point. cutter: which way it points.
    All as the astronaut sees it: up is z, forward -y, left +x. Returns what was made, and where its hook and the cutter's mouth are."""
    m = miner.Miner(i); root, made = m.objects(); me = made[0].data
    now = {}
    for name in m.names:
        h, t = (Vector(x) for x in m.bones[name])
        older = now[OLDER[name]] if name in OLDER else Matrix()
        spin = older.to_quaternion().to_matrix().to_4x4()
        if name in turned: spin = turn(*turned[name]) @ spin
        if name in point: spin = (t - h).rotation_difference(Vector(point[name])).to_matrix().to_4x4()
        now[name] = Matrix.Translation(older @ h) @ spin @ Matrix.Translation(-h)
    for v, (a, b, w) in zip(me.vertices, m.w): v.co = (now[m.names[a]] @ v.co).lerp(now[m.names[b]] @ v.co, w)
    if me.has_custom_normals: me.normals_split_custom_set([(0, 0, 0)] * len(me.loops))
    hook = now['Hips'] @ (Vector(m.bones['Hips'][0]) + Vector((0, .30, .06))); mouth = None
    if cutter:
        tool = [o for o in miner.Kit().objects()[1]]
        for o in tool[:]:
            if not o.name.startswith('Cutter'): bpy.data.objects.remove(o); tool.remove(o)
        q = Vector((0, -1, 0)).rotation_difference(Vector(cutter)).to_matrix().to_4x4()
        put = Matrix.Translation(now['HandR'] @ Vector(m.bones['HandR'][1])) @ q
        for o in tool: o.matrix_world = stand @ put
        made += tool; mouth = stand @ put @ Vector((0, -.70, .16))
    made[0].matrix_world = stand
    return made, stand @ hook, mouth


def rock(p, r, seed, stretch=(1, 1, 1)):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=6, radius=1); off = Vector((seed * 7.3, seed * 3.1, seed))
    for v in bm.verts:
        d = v.co.normalized(); h = 1 + .42 * noise.fractal(d * 1.1 + off, 1, 2.1, 5) - .16 * abs(noise.noise(d * 2.7 + off)) + .05 * noise.fractal(d * 6 + off, .8, 2.1, 4)
        for k in range(5):  # dents
            c = Vector((math.sin(seed + k * 2.4), math.cos(seed * 1.7 + k * 4.1), math.sin(seed * 2.3 + k * 5.7))).normalized(); a = d.angle(c) / (.22 + .1 * (k % 3))
            if a < 1.35: h += .10 * (a * a - 1) if a < 1 else .05 * (1.35 - a)
        v.co = d * h
    me = bpy.data.meshes.new('rock'); bm.to_mesh(me); bm.free()
    for f in me.polygons: f.use_smooth = True
    m = bpy.data.materials.get('stone')
    if not m:
        m = bpy.data.materials.new('stone'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .95; b.inputs['Specular IOR Level'].default_value = .15
        n, up, mix = nt.nodes.new('ShaderNodeTexNoise'), nt.nodes.new('ShaderNodeBump'), nt.nodes.new('ShaderNodeValToRGB')
        n.inputs['Scale'].default_value = 5; n.inputs['Detail'].default_value = 12; n.inputs['Roughness'].default_value = .68; up.inputs['Strength'].default_value = .7; up.inputs['Distance'].default_value = .12
        co = nt.nodes.new('ShaderNodeTexCoord'); nt.links.new(co.outputs['Object'], n.inputs['Vector'])
        mix.color_ramp.elements[0].color, mix.color_ramp.elements[1].color = (.10, .068, .05, 1), (.42, .33, .26, 1); mix.color_ramp.elements[0].position, mix.color_ramp.elements[1].position = .33, .68
        nt.links.new(n.outputs['Fac'], up.inputs['Height']); nt.links.new(up.outputs['Normal'], b.inputs['Normal']); nt.links.new(n.outputs['Fac'], mix.inputs['Fac']); nt.links.new(mix.outputs['Color'], b.inputs['Base Color'])
    me.materials.append(m)
    o = bpy.data.objects.new('rock', me); o.location, o.scale = p, [r * s for s in stretch]; o.rotation_euler = (seed, seed * 2, seed * 3); bpy.context.scene.collection.objects.link(o)
    return o


def painted(name, file, glow=0.0, clear=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = 1; b.inputs['Specular IOR Level'].default_value = 0
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(OUT, file)); t.extension = 'EXTEND' if clear else 'REPEAT'
    nt.links.new(t.outputs['Color'], b.inputs['Base Color'])
    if glow: nt.links.new(t.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = glow
    if clear: nt.links.new(t.outputs['Alpha'], b.inputs['Alpha'])
    return m


def planet(p, r, tilt):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=128, ring_count=64, radius=r, location=p, rotation=tilt); ball = bpy.context.object
    for f in ball.data.polygons: f.use_smooth = True
    ball.data.materials.append(painted('Goliath', 'Planet.png', .05))
    n, near_, far_ = 160, 1.35 * r, 2.35 * r; v, f, uv = [], [], []
    for i in range(n):
        a = i / n * math.tau; v += [(math.cos(a) * near_, math.sin(a) * near_, 0), (math.cos(a) * far_, math.sin(a) * far_, 0)]
        j = (i + 1) % n; f.append((2 * i, 2 * i + 1, 2 * j + 1, 2 * j)); uv += [(0, .5), (1, .5), (1, .5), (0, .5)]
    me = bpy.data.meshes.new('rings'); me.from_pydata(v, [], f); l = me.uv_layers.new()
    for i, x in enumerate(uv): l.data[i].uv = x
    me.materials.append(painted('Rings', 'Rings.png', .35, True))
    o = bpy.data.objects.new('rings', me); o.location, o.rotation_euler = p, tilt; bpy.context.scene.collection.objects.link(o)
    return [ball, o]


def sky(power=1.0):
    sc = bpy.context.scene; w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; nt = w.node_tree
    t = nt.nodes.new('ShaderNodeTexEnvironment'); t.image = bpy.data.images.load(os.path.join(OUT, 'Nebula.png'))
    co, turned = nt.nodes.new('ShaderNodeTexCoord'), nt.nodes.new('ShaderNodeMapping'); turned.inputs['Rotation'].default_value = (.35, 0, 2.5)
    nt.links.new(co.outputs['Generated'], turned.inputs['Vector']); nt.links.new(turned.outputs['Vector'], t.inputs['Vector']); nt.links.new(t.outputs['Color'], nt.nodes['Background'].inputs[0]); nt.nodes['Background'].inputs[1].default_value = power


def lamp(kind, p, power, col, size=2.0, to=None):
    l = bpy.data.lights.new('lamp', kind); l.energy, l.color = power, col
    if kind == 'SUN': l.angle = .03
    else: l.shape, l.size = 'DISK', size
    o = bpy.data.objects.new('lamp', l); o.location = p; o.rotation_euler = ((Vector(to) - Vector(p)) if to else -SUN).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o)
    return o


def picture(size=MENU, samples=64):
    kit.clear(); sc = bpy.context.scene
    lift = lambda p, a, s=1.0: Matrix.Translation(p) @ turn(*a) @ scale(s) @ Matrix.Translation((0, 0, -1.35))
    # Red comes at us, and looks back over a shoulder at nothing yet; the gold hangs on behind
    red, hook, _ = astronaut(0, lift((-.66, -.25, -.10), (26, -16, 24)), dict(Chest=(6, 0, -8), Head=(-24, 0, -10)),
                             dict(UpperArmL=(.62, -.55, .35), ForearmL=(.38, -.42, .82), HandL=(.2, -.35, .9), UpperArmR=(-.75, -.25, -.45), ForearmR=(-.5, -.75, -.2), HandR=(-.4, -.8, -.2),
                                  ThighL=(.12, .35, -.95), CalfL=(.05, .85, -.55), ThighR=(-.2, -.15, -1), CalfR=(-.1, .6, -.8)))
    gold = [o for o in ore.Ore().objects()[1]]; line = [hook]
    piece = [o for o in gold if o.name.startswith('Gold')][0]
    for o in gold:
        if o is not piece: bpy.data.objects.remove(o)
    spots = [(Vector((1.12, 1.35, -1.02)), .78, 20), (Vector((2.45, 2.2, -1.12)), .84, 130)]
    for k, (p, s, a) in enumerate(spots):
        o = piece if k == 0 else piece.copy()
        if k: sc.collection.objects.link(o)
        o.matrix_world = Matrix.Translation(p) @ turn(a, a * 2, a) @ scale(s); red.append(o); line.append(p)
    rope = Model('Rope')
    for a, b in zip(line, line[1:]): mid = (a + b) / 2 - Vector((0, 0, .10)); rope.tube([a, mid, b], [.032] * 3, 'Skin', (GREY, ALLOY), seg=10, smooth_path=6); rope.tube([a + Vector((0, -.02, .02)), mid + Vector((0, -.02, .02)), b + Vector((0, -.02, .02))], [.02] * 3, 'Skin', ('#ffffff', MATT), seg=8, smooth_path=6, slot='teamglow')
    red += rope.objects()[1]
    cut = line[1].lerp(line[2], .5) - Vector((0, 0, .1))
    # Blue is after that gold
    stand = lift((1.95, .55, 1.12), (24, 14, -48)); way = (stand.inverted().to_3x3() @ (cut - Vector((1.55, .4, .85)))).normalized()
    blue, _, mouth = astronaut(1, stand, dict(Chest=(14, 0, 8), Head=(14, 0, 10)),
                               dict(UpperArmR=tuple(way + Vector((-.45, .1, -.1))), ForearmR=tuple(way + Vector((.12, 0, .05))), HandR=tuple(way), UpperArmL=(.8, .2, .35), ForearmL=(.75, -.5, .3), HandL=(.7, -.6, .2),
                                    ThighL=(.3, -.75, -.6), CalfL=(.2, .75, -.7), ThighR=(-.05, .35, -1), CalfR=(0, .95, -.45)), tuple(way))
    for o in blue:  # the same paint, for the other side
        for s in o.material_slots: s.material = material('SkinBlue', 'blue')
    back = planet((-95, 330, -42), 88, (math.radians(24), math.radians(-14), 0))
    back += [rock((-4.6, 10.5, 3.0), 1.3, 3, (1.2, 1, .9)), rock((8.6, 15, -4.6), 2.7, 5), rock((-9.5, 22, -4.2), 2.2, 8, (1.2, 1, .8)), rock((1.2, 30, 7.4), 1.7, 11)]
    rnd = np.random.default_rng(4)
    for i in range(46): x = rnd.uniform(-34, 34); back.append(rock((x, rnd.uniform(46, 90), 1.5 + x * -.12 + rnd.normal(0, 3.2)), rnd.uniform(.35, 1.2), 20 + i % 6, tuple(rnd.uniform(.7, 1.3, 3))))
    sky(2.1)
    lamp('SUN', (0, 0, 0), 4.4, (1, .92, .80)); lamp('AREA', (3.5, 4.5, 2.5), 260, (.45, .62, 1), 3, (0, 0, 0)); lamp('AREA', (-5, 3.5, -1), 200, (1, .5, .25), 3, (0, 0, 0)); lamp('AREA', (1, -6, 1), 90, (.75, .85, 1), 4, (0, 0, 0))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); cam.location = (.15, -6.4, -.15); cam.data.angle = math.radians(38); cam.data.clip_end = 2000
    cam.rotation_euler = (Vector((.42, 0, .12)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x = sc.render.resolution_y = size; bpy.context.view_layer.update()
    for n, p in (('cutter', mouth), ('cut', cut), ('red', hook), ('gold', line[1]), ('gold', line[2])):
        v = world_to_camera_view(sc, cam, p); print(f'{n} at {(v.x - .5) * 330:.0f}, {(.5 - v.y) * 330:.0f}', flush=True)
    layers = [back, blue, red]
    sc.render.engine = 'CYCLES'; sc.cycles.use_denoising = True; sc.view_settings.view_transform = 'Standard'; sc.camera = cam; sc.render.image_settings.file_format = 'PNG'
    for i, l in enumerate(layers):
        for j, k in enumerate(layers):
            for o in k: o.hide_render = j != i
        sc.cycles.samples = samples if i else max(12, samples // 2); sc.render.film_transparent = i > 0; sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        sc.render.filepath = os.path.join(OUT if size == MENU else WORK, f'Menu{i}.png'); bpy.ops.render.render(write_still=True); print('layer', i, flush=True)


if __name__ == '__main__':
    import time
    t = time.time()
    picture(*((360, 16) if 'quick' in sys.argv else ()))
    print(round(time.time() - t), 's')
