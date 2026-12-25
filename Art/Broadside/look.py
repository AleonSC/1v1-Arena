"""Quick pictures while modelling: python3 look.py out.png <view> [samples] [width]"""
import sys, time
from base import *

t = time.time()
kit.clear()
out, view = sys.argv[1], sys.argv[2]
samples, wide = int(sys.argv[3]) if len(sys.argv) > 3 else 12, int(sys.argv[4]) if len(sys.argv) > 4 else 1200


def put(model, m=None):
    root, made = model.objects()
    if m is not None: root.matrix_world = m
    print(model.name, model.faces(), 'triangles', f'{time.time() - t:.1f}s', flush=True)
    return made


def shot(objs, eye, aim, lens=35, tall=0.6):
    kit.bpy.context.view_layer.update()
    eye, aim = Vector(eye), Vector(aim)
    far = (eye - aim).length
    kit.picture(out, objs, (wide, int(wide * tall)), tuple((eye - aim) / far), samples, tuple(aim), far, lens, 0.9)


if view in ('ship', 'stern', 'deck', 'wheel', 'waist', 'bow', 'gun'):
    import ship
    objs = put(ship.Ship()) + put(ship.Wheel(), move(*S(0, QUARTER + WHEEL_UP, WHEEL_Z - 0.2)))
    for x in (-1, 1):
        for z in GUN_Z: objs += put(ship.Cannon(), Matrix.Translation(S(x * GUN_X, GUN_Y, z)) @ turn(0, 0, -90 * x))
    if view in ('ship', 'stern', 'bow'): objs += put(ship.Sail()) + put(ship.Flag(), move(*S(0, 4.7, STERN - 0.55)))
    eye, aim, lens, tall = {'ship': (S(15, 6, 9), S(0, 3.6, 0.5), 32, 0.85), 'stern': (S(-7, 4, -13), S(0, 2, -3), 32, 0.75), 'bow': (S(8, 2.5, 11), S(0, 1, 3), 32, 0.7),
                            'wheel': (S(0, 2.62, -5.05), S(0, 2.1, 0), 19, 0.6), 'waist': (S(0, 1.62, -1.6), S(1.2, 0.75, 2.4), 18, 0.6), 'deck': (S(0, 7, -9), S(0, 0, 0.5), 28, 0.75), 'gun': (S(0.55, 1.62, -0.75), S(3.5, 0.9, -0.75), 19, 0.6)}[view]
    shot(objs, eye, aim, lens, tall)
if view in ('crew', 'hands', 'world', 'island', 'bits'):
    import crew, world
    if view == 'crew':
        objs = []
        for i in range(2):
            for part, m in crew.standing(): objs += put(m, move(i * 0.95, 0, 0) @ turn(0, 0, (-25, 150)[i]) @ part)
        shot(objs, (0.45, -4.2, 1.3), (0.45, 0, 0.93), 50, 0.8)
    if view == 'hands':
        objs = []
        for i, f in enumerate(crew.HANDS): objs += put(f(), move(i * 0.4, 0, 0))
        shot(objs, (0.8, 1.6, 1.3), (0.8, 0.1, 0), 40, 0.5)
    if view == 'bits':
        objs = put(world.Splinters(), move(0, 0, 0)) + put(world.Scraps(), move(0.9, 0, 0)) + put(world.Shot(), move(1.6, 0, 0)) + put(world.Gull(), move(2.4, 0, 0))
        shot(objs, (1.0, -2.6, 1.0), (1.2, 0, 0), 40, 0.5)
    if view == 'world':
        objs = put(world.Rock1()) + put(world.Rock2(), move(16, 0, 0))
        shot(objs, (8, -34, 9), (8, 0, 4), 40, 0.6)
    if view == 'island': shot(put(world.Island()), (-18, -44, 16), (0, 0, 7), 36, 0.75)
print(f'done {time.time() - t:.1f}s')
