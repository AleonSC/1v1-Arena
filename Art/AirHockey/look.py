"""Quick pictures while modelling: python3 look.py out.png <view> [samples] [width]. Views: end, side, props, room"""
import sys, time
from base import *
from kit import at
import table, room, pieces as props

t = time.time()
kit.clear()
out, view = sys.argv[1], sys.argv[2]
samples, wide = int(sys.argv[3]) if len(sys.argv) > 3 else 32, int(sys.argv[4]) if len(sys.argv) > 4 else 1280


def put(model, m=None, tint=None):
    if tint:
        for (part, mat), b in model.bins.items():
            b['c'] = [tuple(v * (1 - c[3] + c[3] * t) for v, t in zip(c[:3], kit.rgb(tint))) + (c[3],) for c in b['c']]
    root, made = model.objects()
    if m is not None: root.matrix_world = m
    return made


def ends(gap=0.26, mid=0.0):
    for s, tint in ((1, table.RED), (-1, table.BLUE)):
        for e in (1, -1):
            edge = mid + e * gap
            m = at((e * GATE, s * HALF_L, 0), size=(abs(e * GATE - edge), 1, 1))
            flip = kit.scale(-e, s, 1)
            put(props.Gate(), Matrix.Translation((e * GATE, s * HALF_L, 0)) @ kit.scale(-e * abs(e * GATE - edge), s, 1), tint)
            put(props.Post(), Matrix.Translation((edge, s * HALF_L, 0)) @ kit.scale(1, s, 1), tint)


if view == 'props':
    x = 0
    objs = []
    for i, f in enumerate(props.MOVING):
        if f.__name__ in ('Gate', 'Post', 'Shield'): continue
        objs += put(f(), at((x % 1.5, -(x // 1.5) * 0.3, 0)), {'Mallet': table.RED, 'Bumper': '#ffe03a', 'Portal': '#ff8a1a', 'Hole': '#a05cff', 'Mill': '#19e3ff', 'Puck': '#7affc8'}.get(f.__name__)); x += 0.25
    kit.bpy.context.view_layer.update()
    kit.picture(out, objs, (1500, 800), view=(0.0, -0.75, 1), samples=samples, far=1.9, lens=50, world=0.5)
else:
    # Power-ups lean towards whoever is looking.
    FACE = kit.turn(0, -40, 0) @ kit.turn(0, 0, -90) if view == 'side' else kit.turn(-35, 0, 0) @ kit.turn(0, 0, 180)
    put(table.Table()); put(table.Ice()); ends()
    if view != 'table': put(room.Room())
    put(props.Mallet(), at((*spot(0.10, -0.86)[:2], 0)), table.RED); put(props.Mallet(), at((*spot(-0.16, 0.80)[:2], 0)), table.BLUE)
    put(props.Puck(), at((*spot(-0.20, -0.30)[:2], 0)), '#7affc8')
    put(props.TokenFire(), at((*spot(0.30, 0.05)[:2], 0.06), (0, 0, 0) if view == 'end' else (0, 0, 0)) @ FACE, '#ff8a1a')
    put(props.TokenFreeze(), at((*spot(-0.36, 0.22)[:2], 0.06)) @ FACE, '#5ad0ff')
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.data.sensor_fit = 'VERTICAL'
    eye, aim, fov = {'end': ((0, 2.34, 1.69), (0, 0.31, 0), 52), 'side': ((-2.40, 0, 2.01), (0.03, 0, 0), 48), 'table': ((-1.86, 3.0, 1.5), (0, 0, -0.2), 40), 'room': ((-2.6, 3.4, 1.0), (0.6, -0.8, -0.1), 62)}[view]
    cam.location = eye; cam.data.angle = math.radians(fov)
    cam.rotation_euler = (Vector(aim) - Vector(eye)).to_track_quat('-Z', 'Y').to_euler()
    for y in (LAMPS, -LAMPS):
        L = bpy.data.lights.new('l', 'SPOT'); L.energy, L.spot_size, L.spot_blend, L.shadow_soft_size = 38, math.radians(64), 0.6, 0.12
        o = bpy.data.objects.new('l', L); o.location = (0, y, 2.2); sc.collection.objects.link(o)
    print(f'built {time.time() - t:.1f}s', flush=True)
    kit.render(out, cam, (wide, wide * 9 // 16), samples, (0.01, 0.01, 0.02))
print(f'done {time.time() - t:.1f}s')
