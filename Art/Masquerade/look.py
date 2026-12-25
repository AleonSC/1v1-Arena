"""Quick pictures while modelling: python3 look.py out.png <view> [samples] [width]. Views: guests, faces, above, backs, room, near, left, right"""
import sys, time
from base import *

t = time.time()
kit.clear()
out, view = sys.argv[1], sys.argv[2]
samples, wide = int(sys.argv[3]) if len(sys.argv) > 3 else 24, int(sys.argv[4]) if len(sys.argv) > 4 else 1500


def put(model, m=None, hide=()):
    model.bins = {k: v for k, v in model.bins.items() if k[0] not in hide}
    root, made = model.objects()
    if m is not None: root.matrix_world = m
    return made


if view in ('guests', 'faces', 'above', 'backs'):
    import guests
    objs = []
    for i, f in enumerate(guests.LOOKS):
        g = guests.finished(f, 1.6 if view == 'faces' else 0.62)
        print(f.__name__, g.faces(), 'triangles', f'{time.time() - t:.1f}s', flush=True)
        objs += put(g, at((i * 1.05, 0, 0), (0, 0, 180 if view == 'backs' else 18)), ('Aim',) if i % 2 == 0 else ('ArmR',))
    kit.bpy.context.view_layer.update()
    if view == 'faces': kit.picture(out, objs, (wide, wide // 3), (0, -1, 0.28), samples, (2.1, 0, 1.52), 7.4, 58, 0.5)
    elif view == 'above': kit.picture(out, objs, (wide, wide // 2), (0, -0.56, 0.83), samples, (2.1, 0, 0.9), 14, 88, 0.5)
    else: kit.picture(out, objs, (wide, wide // 2), (0, -1, 0.3), samples, (2.1, 0, 0.95), 11, 68, 0.5)
if view in ('room', 'near', 'left', 'right'):
    import ball
    models = [ball.Still(), ball.Flowers()]
    print({m.name: m.faces() for m in models}, f'{time.time() - t:.1f}s', flush=True)
    for m in models: put(m)
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.data.sensor_fit = 'VERTICAL'
    tilt = math.radians(56)
    far = 28.6
    eye, aim, fov = {'room': ((0, 1.5 - far * math.cos(tilt), far * math.sin(tilt)), (0, 1.5, 0), 34), 'near': ((0, -8, 7), (0.5, 6, 1.5), 50), 'left': ((-2, -6, 6), (-9, 3, 1), 50), 'right': ((3, -7, 6), (8.6, 3, 1), 50)}[view]
    eye, aim = Vector(spot(*eye)), Vector(spot(*aim))
    cam.location = eye; cam.data.angle = math.radians(fov)
    cam.rotation_euler = (aim - eye).to_track_quat('-Z', 'Y').to_euler()
    for x, y in ball.CHANDELIERS:
        L = bpy.data.lights.new('l', 'POINT'); L.energy, L.shadow_soft_size, L.color = 620, 0.9, (1, 0.76, 0.5)
        o = bpy.data.objects.new('l', L); o.location = spot(x, y, 5.1); sc.collection.objects.link(o)
    kit.render(out, cam, (wide, wide * 9 // 16), samples, (0.03, 0.035, 0.06))
print(f'done {time.time() - t:.1f}s')
