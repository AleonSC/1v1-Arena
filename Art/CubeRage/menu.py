"""The picture on the menu, in three layers seen from one eye: the classroom (Menu0), the two of them slamming their cubes on the
table (Menu1), and the pieces (Menu2). Core/GameArt.cs lays them over each other and makes the pieces jump.

    dotnet run --project ../../Tools/CubePoses     their poses, first
    python3 menu.py          Menu0-2.png
    python3 menu.py quick    small ones, in the work folder

It needs work/room.blend, which room.py leaves there.
"""
import random
import look
from look import *
from bpy_extras.object_utils import world_to_camera_view

MENU = 1024  # a square, 330 x 330 on the canvas of Core/GameArt.cs, with (0, 0) in its middle; 300 x 240 of it is always seen


def lamp(p, to, size, energy, color):
    L = bpy.data.lights.new('l', 'AREA'); L.energy, L.size, L.color = energy, size, color
    o = bpy.data.objects.new('l', L); o.location = p
    o.rotation_euler = (Vector(to) - Vector(p)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)


def shoot(path, samples, exposure, clear):
    sc = bpy.context.scene
    sc.render.engine, sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces = 'CYCLES', samples, True, 4
    sc.view_settings.view_transform, sc.view_settings.exposure = 'Standard', exposure
    sc.render.film_transparent = clear
    sc.render.filepath, sc.render.image_settings.file_format, sc.render.image_settings.color_mode = path, 'PNG', 'RGBA' if clear else 'RGB'
    bpy.ops.render.render(write_still=True)


def heads_up():
    """They look at each other, not at the table: one has to see how angry they are. And a little to the front, too."""
    path = os.path.join(WORK, 'scenes.json')
    S = json.load(open(path))
    if S.get('up'): return S  # once is enough
    S['up'] = True
    for p, side in enumerate(S['menu']['sides']):
        v = side['limbs'][LIMBS.index('Head')]
        q = Quaternion((v[6], *v[3:6]))
        side['limbs'][LIMBS.index('Head')][3:] = (lambda n: [n.x, n.y, n.z, n.w])(Quaternion((0, 1, 0), math.radians(76 if p == 0 else -76)) @ Quaternion((1, 0, 0), math.radians(4)) @ Quaternion((1, 0, 0), -q.to_euler('YXZ').x) @ q)
        side['angry'], side['mouth'] = True, S['lift']['sides'][p]['mouth']
    json.dump(S, open(path, 'w'))
    return S


def fling(pieces, S, eye):
    """Out of both cubes, up and to all sides, each with its stickers to the eye. Not as the game has it, but it's what one remembers."""
    dice = random.Random(12)
    for p in range(2):
        whole = S['ready']['sides'][p]
        root = placed((-MIDDLE if p == 0 else MIDDLE, 0, 0, 0, math.sin(math.radians(45 if p == 0 else -45)), 0, math.cos(math.radians(45))))
        core = (root @ placed(whole['core'])).to_translation()
        for n, o in enumerate(pieces[p * 20:p * 20 + 20]):
            home = root @ placed(whole['pieces'][n])
            t = (n + 0.5) / 20
            way = math.radians(-24 + 82 * (n * 0.618 % 1)) * (1 if p == 0 else -1)
            far = 0.13 + 0.62 * t ** 0.8
            to = spot((-0.21 if p == 0 else 0.21) + math.sin(way) * far, 0.80 + math.cos(way) * far, dice.uniform(-0.22, 0.05))
            out = (home.to_translation() - core).normalized()
            q = out.rotation_difference((eye - to).normalized())
            q = Quaternion((dice.gauss(0, 1), dice.gauss(0, 1), dice.gauss(0, 1)), math.radians(dice.uniform(-32, 32))) @ q
            o.matrix_world = Matrix.Translation(to) @ (q @ home.to_quaternion()).to_matrix().to_4x4() @ scale(1.25, 1.25, 1.25)


def picture(size=MENU, samples=48):
    S = heads_up()
    look.room()
    sc = bpy.context.scene
    here = list(bpy.data.objects)
    desk = [o for o in here if o.name.startswith('Desk')]
    look.scene('menu', None)
    new = [o for o in bpy.data.objects if o not in here]
    pieces = [o for o in new if o.name.startswith('Piece')]
    kids = [o for o in new if o not in pieces]
    lamp((0.9, 2.6, 2.6), (0, 0, 0.8), 1.2, 95, (1, 0.93, 0.84)); lamp((-2.2, 1.2, 1.6), (0, 0, 0.8), 1.0, 26, (0.75, 0.85, 1)); lamp((0.3, -1.6, 2.4), (0, 0, 1), 1.0, 40, (1, 0.96, 0.9))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.location = spot(0.0, 1.34, -1.72)
    cam.rotation_euler = (spot(0, 0.90, 0.05) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    cam.data.angle = math.radians(47)
    sc.camera = cam
    sc.render.resolution_x = sc.render.resolution_y = size
    fling(pieces, S, cam.location)
    bpy.context.view_layer.update()
    for n, p in (('red cube', (-0.21, 0.80, 0)), ('blue cube', (0.21, 0.80, 0)), ('table', (0, 0.70, 0))):
        v = world_to_camera_view(sc, cam, spot(*p))
        print(f'{n} at {(v.x - 0.5) * 330:.0f}, {(0.5 - v.y) * 330:.0f}', flush=True)
    layers = [[o for o in here if o not in desk and o.type == 'MESH'], desk + kids, pieces]
    for i in range(3):
        for j, k in enumerate(layers):
            for o in k: o.hide_render = j != i
        shoot(os.path.join(OUT if size == MENU else WORK, f'Menu{i}.png'), samples, (-0.25, 0.1, 0.1)[i], i > 0)
        print('layer', i, flush=True)


if __name__ == '__main__':
    picture(*((400, 10) if 'quick' in sys.argv else ()))
