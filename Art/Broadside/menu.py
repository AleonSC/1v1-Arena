"""The menu's picture: one broadside, from low over the water. Three pictures from the same eye (what's behind, the rival's ship, one's own),
so that GameArt.cs can let the ships ride the swell by themselves. python3 textures.py menu; python3 menu.py draft for a quick look."""
import sys
import base, ship, crew, world
from base import *
from bpy_extras.object_utils import world_to_camera_view

RED, BLUE = (0.56, 0.035, 0.03), (0.04, 0.22, 0.66)  # Make.PlayerColors, as paint


def painted(objs, color):
    """The same materials again, in a player's colour."""
    done = {}
    for o in objs:
        for s in o.material_slots:
            if s.material is None: continue
            k = s.material.name
            if k not in done:
                done[k] = s.material.copy()
                for n in done[k].node_tree.nodes:
                    if n.type == 'MIX' and tuple(round(v, 3) for v in n.inputs['B'].default_value[:3]) == tuple(round(v, 3) for v in base.TEAM): n.inputs['B'].default_value = (*color, 1)
            s.material = done[k]
    return objs


def put(model, m):
    root, made = model.objects(); root.matrix_world = m
    return made


def canvas():
    """The sails, full, as Ships.cginc hangs them."""
    m = Model('Full')

    def grid(n, k, fn, col):
        bm = bmesh.new()
        vs = [[bm.verts.new(fn(i / n, j / k)) for i in range(n + 1)] for j in range(k + 1)]
        tints = []
        for j in range(k):
            for i in range(n):
                bm.faces.new((vs[j][i], vs[j + 1][i], vs[j + 1][i + 1], vs[j][i + 1])); tints.append(col((i + 0.5) / n, (j + 0.5) / k))
        m.add(bm, 'Canvas', (1, 1, 1), None, 80, uv='box', part='Sail', tints=tints)
    pale, dye = ((0.86, 0.80, 0.68), 0.0), ((1.0, 0.95, 0.9), 1.0)

    def mark(u, v):
        d = math.hypot((u - 0.5) * 6, (v - 0.47) * 4.6)
        return dye if d < 0.72 or 0.98 < d < 1.24 else pale
    grid(260, 210, lambda u, v: S((u * 2 - 1) * (SAIL_HALF + 0.1 * v), SAIL_HEAD + (SAIL_FOOT - SAIL_HEAD) * v + 0.35 * v * math.sin(math.pi * u), MAST_Z + 0.42 + 1.15 * math.sin(math.pi * u) ** 0.8 * math.sin(math.pi * min(1, v * 0.86 + 0.06))), mark)
    grid(24, 40, lambda u, v: S(0.1 + 0.55 * math.sin(math.pi * u) * math.sin(math.pi * v), 8.0 - 5.0 * v, 1.6 + 7 * v * (1 - u)), lambda u, v: pale)
    return m


def flag():
    m = Model('Streamer')
    bm = bmesh.new()
    vs = [[bm.verts.new(S(0.13 * math.sin(i * 0.42) * i / 20, 0.5 - j / 12 - i * 0.012, -i / 13)) for i in range(21)] for j in range(13)]
    tints = []
    for j in range(12):
        for i in range(20):
            bm.faces.new((vs[j][i], vs[j + 1][i], vs[j + 1][i + 1], vs[j][i + 1]))
            tints.append(((0.9, 0.88, 0.82), 0.0) if 4 < j < 7 or 5 < i < 9 else ((1, 0.95, 0.9), 1.0))
    m.add(bm, 'Canvas', (1, 1, 1), None, 80, uv='box', part='Flag', tints=tints)
    return m


def vessel(color, m, wheel=30, kick=()):
    objs = put(ship.Ship(), m) + put(canvas(), m) + put(flag(), m @ move(*S(0, 4.4, STERN - 0.5))) + put(ship.Wheel(), m @ move(*S(0, QUARTER + WHEEL_UP, WHEEL_Z - 0.2)) @ turn(0, wheel, 0))
    for x in (-1, 1):
        for z in GUN_Z:
            back = 0.42 if (x, z) in kick else 0
            objs += put(ship.Cannon(), m @ Matrix.Translation(S(x * (GUN_X - back), GUN_Y, z)) @ turn(0, 0, -90 * x))
    for part, body in crew.standing(): objs += put(body, m @ move(*S(0, QUARTER, -5.05)) @ part)
    return painted(objs, color)


def node(t, kind, **k):
    n = t.nodes.new(kind)
    for a, b in k.items():
        if hasattr(n, a): setattr(n, a, b)
        else: n.inputs[a].default_value = b
    return n


def sky(sc):
    w = sc.world = bpy.data.worlds.new('evening'); w.use_nodes = True
    t = w.node_tree; l = t.links
    t.nodes.clear()
    at, sep = node(t, 'ShaderNodeTexCoord'), node(t, 'ShaderNodeSeparateXYZ')
    l.new(at.outputs['Generated'], sep.inputs[0])
    ramp = node(t, 'ShaderNodeValToRGB')
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0.0, (1.0, 0.50, 0.20, 1); e[1].position, e[1].color = 0.62, (0.035, 0.09, 0.26, 1)
    for p, c in ((0.08, (0.98, 0.46, 0.24, 1)), (0.2, (0.55, 0.33, 0.36, 1)), (0.36, (0.16, 0.2, 0.38, 1))): x = e.new(p); x.color = c
    l.new(sep.outputs['Z'], ramp.inputs[0])
    # Long clouds, lit from below.
    m, n = node(t, 'ShaderNodeMapping'), node(t, 'ShaderNodeTexNoise', Scale=2.3, Detail=8, Roughness=0.62, Distortion=0.35)
    m.inputs['Scale'].default_value = (1, 1, 4.4); m.inputs['Location'].default_value = (3.1, 0.4, 0.2)
    c = node(t, 'ShaderNodeValToRGB'); c.color_ramp.elements[0].position, c.color_ramp.elements[1].position = 0.5, 0.7
    mix = node(t, 'ShaderNodeMix', data_type='RGBA'); mix.inputs['B'].default_value = (1.05, 0.56, 0.36, 1)
    k = node(t, 'ShaderNodeMath', operation='MULTIPLY'); k.inputs[1].default_value = 0.8
    l.new(at.outputs['Generated'], m.inputs[0]); l.new(m.outputs[0], n.inputs['Vector']); l.new(n.outputs[0], c.inputs[0]); l.new(c.outputs[0], k.inputs[0]); l.new(k.outputs[0], mix.inputs['Factor'])
    l.new(ramp.outputs[0], mix.inputs['A'])
    b = node(t, 'ShaderNodeBackground', Strength=1.0); o = node(t, 'ShaderNodeOutputWorld')
    l.new(mix.outputs['Result'], b.inputs[0]); l.new(b.outputs[0], o.inputs[0])


def water(sc):
    bpy.ops.mesh.primitive_plane_add(size=2)
    o = bpy.context.object
    s = o.modifiers.new('sea', 'OCEAN')
    s.geometry_mode, s.repeat_x, s.repeat_y, s.resolution, s.spatial_size = 'GENERATE', 9, 9, 11, 40
    s.wave_scale, s.choppiness, s.wind_velocity, s.wave_alignment, s.wave_direction, s.random_seed, s.time = 1.1, 1.2, 8.0, 0.4, 0.8, 3, 2.4
    m = bpy.data.materials.new('sea'); m.use_nodes = True
    t = m.node_tree; b = [n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Base Color'].default_value = (0.008, 0.075, 0.095, 1); b.inputs['Roughness'].default_value = 0.09; b.inputs['IOR'].default_value = 1.33
    at, n1, bump = node(t, 'ShaderNodeTexCoord'), node(t, 'ShaderNodeTexNoise', Scale=1.4, Detail=9, Roughness=0.6), node(t, 'ShaderNodeBump', Strength=0.5, Distance=0.14)
    t.links.new(at.outputs['Object'], n1.inputs['Vector']); t.links.new(n1.outputs[0], bump.inputs['Height']); t.links.new(bump.outputs[0], b.inputs['Normal'])
    o.data.materials.append(m)
    bpy.ops.object.shade_smooth()
    return o


NEAR = move(-2.2, -6.0, -0.25) @ turn(-3, 5, 150)
FAR = move(9.2, 19.0, -0.2) @ turn(2, -4, 118)


def draw(size=900, samples=64, out=OUT):
    kit.clear()
    sc = bpy.context.scene
    sky(sc)
    sea = water(sc)
    isle = put(world.Island(), move(15, 84, -0.6) @ turn(0, 0, 200))
    # Ships look along -y; the near one sails away to the left, the other one crosses behind it.
    near = vessel(RED, NEAR, 40, ((1, GUN_Z[1]),))
    far = vessel(BLUE, FAR, -20)
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy, sun.data.color, sun.data.angle = 7.5, (1.0, 0.62, 0.34), 0.02
    sun.rotation_euler = Vector((-0.62, 0.70, -0.36)).to_track_quat('-Z', 'Y').to_euler(); sc.collection.objects.link(sun)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.location, cam.data.angle, cam.data.clip_end = (3.0, -27.0, 2.7), math.radians(40), 900
    cam.rotation_euler = (Vector((1.6, 0, 4.3)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x = sc.render.resolution_y = size
    bpy.context.view_layer.update()
    for who, m in (('near', NEAR), ('far', FAR)):
        for z in GUN_Z:
            p = world_to_camera_view(sc, cam, m @ Vector(S(GUN_X + 1.0, GUN_Y + 0.1, z)))
            print(f'{who} muzzle at {(p.x - 0.5) * 330:.0f}, {(0.5 - p.y) * 330:.0f}', flush=True)
    sc.view_settings.look = 'AgX - Medium High Contrast'
    layers = [isle + [sea], far, near]
    for i, l in enumerate(layers):
        for j, k in enumerate(layers):
            for o in k: o.visible_camera, o.is_holdout = j == i or o == sea, o == sea and i > 0
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples, (0, 0, 0), 0.35)


if __name__ == '__main__': draw(480, 16, WORK)
