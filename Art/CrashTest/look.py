"""Quick pictures while modelling: python3 look.py out.png <view> [samples] [width]. Views: pieces, sled, dummy, tester, head, room, room2, window"""
import sys, time
from base import *
import pieces

t = time.time()
kit.clear()
out, view = sys.argv[1], sys.argv[2]
samples, wide = int(sys.argv[3]) if len(sys.argv) > 3 else 24, int(sys.argv[4]) if len(sys.argv) > 4 else 1280
RED, BLUE = '#ff5c52', '#479eff'


def put(model, m=None, tint=None):
    if tint:
        for (part, mat), b in model.bins.items():
            b['c'] = [tuple(v * (1 - c[3] + c[3] * t) for v, t in zip(c[:3], rgb(tint))) + (c[3],) for c in b['c']]
    root, made = model.objects()
    if m is not None: root.matrix_world = m
    return made


if view == 'pieces':
    objs = put(pieces.Knife(), at((0, 0, 0), (0, 0, 90))) + put(pieces.Knife(), at((0, 0, -0.3), (0, 0, 90))) + put(pieces.FistKnifeR(), at((0, 0, -0.3), (0, 0, 90)), RED)
    objs += put(pieces.Shield(), at((0.6, 0, -0.15), (0, 0, 20)), RED) + put(pieces.FistShield(), at((0.6, 0, -0.15), (0, 0, 20)), RED)
    objs += put(pieces.Shield(), at((1.0, 0, -0.15), (0, 0, 150)), BLUE) + put(pieces.FistShield(), at((1.0, 0, -0.15), (0, 0, 150)), BLUE)
    objs += put(pieces.LimpR(), at((-0.2, 0, 0.1), (0, 0, 70)), RED) + put(pieces.LimpL(), at((-0.2, 0, -0.35), (0, 0, 110)), RED)
    kit.bpy.context.view_layer.update()
    kit.picture(out, objs, (1500, 800), view=(0.0, -1, 0.25), samples=samples, far=3.2, lens=60, world=0.7)
elif view == 'sled':
    objs = put(pieces.Sled(), at((0, 0, 0), (0, 0, 90))) + put(pieces.Gate(), at((1.4, 0, 0), (0, 0, -90))) + put(pieces.Beacon(), at((1.53, -0.85, 0))) + put(pieces.Beacon(), at((1.53, 0.85, 0)))
    kit.bpy.context.view_layer.update()
    kit.picture(out, objs, (1300, 800), view=(0.7, -1, 0.45), samples=samples, far=4.6, lens=50, world=0.7)
elif view == 'dummy':
    objs = put(pieces.Dummy(), None, SKIN) + put(pieces.Stand()) + put(pieces.Dummy(), at((1.0, 0, 0), (0, 0, 150)), SKIN) + put(pieces.Carriage(), at((1.0, 0, 0), (0, 0, 150)))
    objs += put(pieces.Dummy(), at((-1.0, 0, 0), (0, 0, -70)), SKIN) + put(pieces.Stand(), at((-1.0, 0, 0), (0, 0, -70)))
    kit.bpy.context.view_layer.update()
    kit.picture(out, objs, (1300, 1000), view=(0.1, -1, 0.15), samples=samples, far=4.6, lens=60, world=0.7)
elif view in ('tester', 'head'):
    import tester
    m, sk = tester.Tester()
    objs = put(m, None, RED) + put(tester.Tester()[0], at((0.9, 0, 0), (0, 0, 180)), BLUE) + put(tester.Tester()[0], at((-0.9, 0, 0), (0, 0, 75)), RED)
    kit.bpy.context.view_layer.update()
    kit.picture(out, objs, (1300, 1000), view=(0.1, -1, 0.15), samples=samples, far=4.4 if view == 'tester' else 1.6, target=None if view == 'tester' else (0, 0, 1.6), lens=60, world=0.7)
else:
    import lab
    put(lab.Lab())
    for x, z, yaw, ride in DUMMIES:
        put(pieces.Dummy(), at((-x, -z, 0), (0, 0, -yaw)), SKIN); put(pieces.Carriage() if ride else pieces.Stand(), at((-x, -z, 0), (0, 0, -yaw)))
    put(pieces.Sled(), at((-SLED_PARK, 0, 0), (0, 0, 90)))
    for s in (-1, 1):
        put(pieces.Gate(), at((s * WIDE, 0, 0), (0, 0, -90 * s)))
        for y in (-1, 1): put(pieces.Beacon(), at((s * (WIDE + 0.45), y * (GATE / 2 + 0.12), 0)))
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.data.sensor_fit = 'VERTICAL'
    eye, aim, fov = {'room': ((5.6, 1.2, 1.62), (-2, -0.6, 1.1), 66), 'room2': ((-5.6, -2.6, 1.62), (3, 1.5, 1.0), 66), 'window': ((1.5, -3.0, 1.62), (0, 6, 1.5), 66), 'rails': ((3.4, 1.7, 1.62), (-6.4, -0.3, 0.5), 66)}[view]
    cam.location = eye; cam.data.angle = math.radians(fov)
    cam.rotation_euler = (Vector(aim) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler()
    print(f'built {time.time() - t:.1f}s', flush=True)
    kit.render(out, cam, (wide, wide * 9 // 16), samples, (0.0, 0.0, 0.0))
print(f'done {time.time() - t:.1f}s')
