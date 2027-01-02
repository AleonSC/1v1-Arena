"""The picture on the menu, in three layers seen from one eye: the sky over the islands (Menu0), the blue plane getting away
(Menu1) and the red one behind it (Menu2). Core/GameArt.cs lays them over each other, lets them sway, and adds the tracers.

    python3 menu.py          Menu0-2.png
    python3 menu.py quick    small ones, in the work folder
"""
from base import *
import planes, islands, clouds
from bpy_extras.object_utils import world_to_camera_view

MENU = 1024  # a square, 330 x 330 on the canvas of Core/GameArt.cs, with (0, 0) in its middle; 300 x 240 of it is always seen


def put(make, m):
    model = planes.finished(make)
    root, parts = model.objects()
    root.matrix_world = m
    return parts, root


def pose(p, ahead, lean):
    """Where a plane is, where it flies to, and how far over it leans, in degrees."""
    y = -Vector(ahead).normalized(); x = Vector((0, 0, 1)).cross(-y).normalized(); z = x.cross(y)
    m = Matrix((x, y, z)).transposed().to_4x4()
    return Matrix.Translation(p) @ m @ Matrix.Rotation(math.radians(lean), 4, 'Y')


def sea():
    me = bpy.data.meshes.new('sea'); me.from_pydata([(-9000, -9000, 0), (9000, -9000, 0), (9000, 9000, 0), (-9000, 9000, 0)], [], [(0, 1, 2, 3)])
    m = bpy.data.materials.new('sea'); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (0.012, 0.16, 0.22, 1); b.inputs['Roughness'].default_value = 0.16
    n, bump = nt.nodes.new('ShaderNodeTexNoise'), nt.nodes.new('ShaderNodeBump')
    pos = nt.nodes.new('ShaderNodeNewGeometry')
    n.inputs['Scale'].default_value = 0.09; n.inputs['Detail'].default_value = 5; bump.inputs['Strength'].default_value = 0.55; bump.inputs['Distance'].default_value = 3
    nt.links.new(pos.outputs['Position'], n.inputs['Vector']); nt.links.new(n.outputs['Fac'], bump.inputs['Height']); nt.links.new(bump.outputs['Normal'], b.inputs['Normal'])
    me.materials.append(m)
    o = bpy.data.objects.new('sea', me); bpy.context.scene.collection.objects.link(o)
    return o


def cloud(name, p, size, seed, balls=2):
    rnd = np.random.default_rng(seed)
    b = []
    for t in range(3): b += clouds.billows(rnd, ((t - 1) * 0.75 + rnd.normal(0, 0.1), rnd.normal(0, 0.1), -0.35 + 0.3 * (t == 1)), 0.42 + 0.12 * (t == 1), balls, 0.55, 13, 0.25)
    cell = 1 / 64; shape = (224, 128, 144)
    g = clouds.heap(shape, cell, b, seed, 0.10, 0.10)
    z = (np.arange(shape[2]) - (shape[2] - 1) / 2) * cell
    g *= np.clip((z + 0.72) / 0.12, 0, 1)[None, None, :]
    o = clouds.fill(name, g, cell, 13.0)
    o.location, o.scale = p, (size,) * 3
    nt = o.data.materials[0].node_tree; vol = nt.nodes['Principled Volume']  # a glow for what more bounces of the light would add
    thick, some = nt.nodes.new('ShaderNodeAttribute'), nt.nodes.new('ShaderNodeMath')
    thick.attribute_name = 'density'; some.operation = 'MULTIPLY'; some.inputs[1].default_value = 0.17
    nt.links.new(thick.outputs['Fac'], some.inputs[0]); nt.links.new(some.outputs[0], vol.inputs['Emission Strength'])
    vol.inputs['Emission Color'].default_value = (0.74, 0.86, 1, 1)
    return o


def picture(size=MENU, samples=48):
    kit.clear()
    back = [o for o in islands.Islands().objects()[1]] + [sea()]
    back += [cloud('c0', (-170, -760, 235), 130, 3), cloud('c1', (250, -900, 190), 150, 8), cloud('c2', (40, -1250, 330), 190, 11)]
    red, _ = put(planes.Cardinal, pose((-3.0, 2, 199.8), (0.42, -1, 0.06), 24))
    blue, _ = put(planes.Kingfisher, pose((8.2, -24, 209.5), (-0.62, -1, 0.10), -46))
    studio(3.4, (0.16, 0.40, 0.90), 0.8)
    cam = eye((2.0, 23.0, 207.5), (1.0, -10, 202.0), 46)
    sc = bpy.context.scene
    sc.render.resolution_x = sc.render.resolution_y = size
    bpy.context.view_layer.update()
    layers = [back, blue, red]
    for n, o, p in (('guns', red[0], (2.12, -2.8, -0.92)), ('guns', red[0], (-2.12, -2.8, -0.92)), ('blue', blue[0], (0, 0, 0)), ('red', red[0], (0, 0, 0))):
        v = world_to_camera_view(sc, cam, o.matrix_world @ Vector(p))
        print(f'{n} at {(v.x - 0.5) * 330:.0f}, {(0.5 - v.y) * 330:.0f}', flush=True)
    sc.cycles.volume_bounces = 4; sc.cycles.max_bounces = 7
    for i, l in enumerate(layers):
        for j, k in enumerate(layers):
            for o in k: o.hide_render = j != i
        shoot(os.path.join(OUT if size == MENU else WORK, f'Menu{i}.png'), cam, (size, size), samples if i else max(12, samples // 2), i > 0, 'Standard')
        print('layer', i, flush=True)


if __name__ == '__main__':
    import time
    t = time.time()
    picture(*((300, 10) if 'quick' in sys.argv else ()))
    print(round(time.time() - t), 's')
