"""The picture on the menu, in three layers seen from one eye: between the presents, up to the tunnel (Menu0), the blue drone getting
away (Menu1) and the red one behind it (Menu2). Core/GameArt.cs lays them over each other, lets them bob, and adds the lights.

    python3 menu.py          Menu0-2.png (light.py build must have run: it takes the house from there)
    python3 menu.py quick    small ones, in the work folder
"""
import sys, time
from base import *
import light, pieces
from bpy_extras.object_utils import world_to_camera_view

MENU = 1024  # a square, 330 x 330 on the canvas of Core/GameArt.cs, with (0, 0) in its middle; 300 x 240 of it is always seen
EYE, TO, FOV = (36.6, 20.55, 1.62), (30.0, 19.9, 2.25), 68
RED, BLUE = '#ff4238', '#3f97ff'


def drone(team, place, ahead, lean, sc):
    """One drone in its colours, with its rotors: where it is, where its nose points, and how far over it leans."""
    root, parts = pieces.Drone().objects(); parts = list(parts); empties = [root]
    for i, (x, y) in enumerate(((-1, -1), (-1, 1), (1, -1), (1, 1))):
        hub, blades = pieces.Rotor().objects(); hub.parent = root; hub.location = AROUND @ Vector((x * 0.112, y * 0.108, 0.012)); hub.rotation_euler = (0, 0, i * 0.8); parts += blades; empties.append(hub)
    tint = np.array(rgb(team)[:3]) ** 2.2
    for o in parts:
        if not o.name.startswith('Shell'): continue
        c = o.data.color_attributes['Col']; a = np.empty(len(c.data) * 4, np.float32); c.data.foreach_get('color', a); a = a.reshape(-1, 4); a[:, :3] *= tint; c.data.foreach_set('color', a.ravel())
    f = (AROUND.to_3x3() @ Vector(ahead)).normalized(); y = -f; x = Vector((0, 0, 1)).cross(-y).normalized(); z = x.cross(-y) * -1
    x = y.cross(z).normalized(); root.matrix_world = Matrix.Translation(AROUND @ Vector(place)) @ Matrix((x, y, z)).transposed().to_4x4() @ Matrix.Rotation(math.radians(lean), 4, 'Y')
    return root, parts


def picture(size=MENU, samples=96, out=OUT):
    sc = light.begin(samples, None, dull=False); sc.cycles.use_denoising = True; sc.cycles.transparent_max_bounces = 16; sc.cycles.max_bounces = 5; sc.cycles.diffuse_bounces = 4
    sc.render.resolution_x = sc.render.resolution_y = size; sc.render.resolution_percentage = 100; sc.view_settings.view_transform, sc.view_settings.exposure, sc.view_settings.gamma = 'Standard', 1.35, 1.0
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam; cam.data.angle, cam.data.clip_start = math.radians(FOV), 0.02
    p, to = AROUND @ Vector(EYE), AROUND @ Vector(TO); cam.location = p; cam.rotation_euler = (to - p).to_track_quat('-Z', 'Y').to_euler()
    house = [o for o in bpy.data.objects if o.type == 'MESH' and not o.name.startswith('Whole_')]
    look = (Vector(TO) - Vector(EYE)).normalized(); right = look.cross(Vector((0, 0, 1))).normalized(); up = right.cross(look)
    spot_ = lambda far, x, y: tuple(Vector(EYE) + look * far + right * x * far + up * y * far)
    blue, bp = drone(BLUE, spot_(1.05, 0.30, 0.20), tuple(look * 0.8 + right * -0.62 + up * 0.18), 24, sc)
    red, rp = drone(RED, spot_(0.60, -0.17, -0.13), tuple(look * 0.9 + right * 0.50 + up * 0.30), -26, sc)
    def lamp(q, w, s, c):
        l = bpy.data.lights.new('Key', 'POINT'); l.energy, l.shadow_soft_size, l.color = w, s, c; o = bpy.data.objects.new('Key', l); o.location = AROUND @ Vector(q); sc.collection.objects.link(o); return o
    keys = [lamp(spot_(0.1, -3, 4), 5.0, 0.12, (1, 0.86, 0.70)), lamp(spot_(1.6, 0.9, 0.7), 9.0, 0.2, (1.0, 0.62, 0.34)), lamp(spot_(1.4, -0.9, 0.1), 5.0, 0.2, (0.5, 0.7, 1.0))]
    bpy.context.view_layer.update()
    for n, r in (('blue', blue), ('red', red)):
        for q in ((0, 0, 0), (-0.112, -0.115, 0.0), (0.112, -0.115, 0.0), (0, 0.13, 0.03)):
            v = world_to_camera_view(sc, cam, r.matrix_world @ (AROUND @ Vector(q))); print(f'{n} {q} at {(v.x - 0.5) * 330:.0f}, {(0.5 - v.y) * 330:.0f}', flush=True)
    for i, mine in enumerate((house, bp, rp)):
        for o in house + bp + rp: o.hide_render = o not in mine
        for o in keys: o.hide_render = i == 0
        sc.view_settings.exposure = 1.0 if i else 0.35  # the room stays behind them
        sc.render.film_transparent = i > 0; sc.render.image_settings.file_format, sc.render.image_settings.color_mode = 'PNG', 'RGBA' if i else 'RGB'
        sc.render.filepath = os.path.join(out, f'Menu{i}.png'); bpy.ops.render.render(write_still=True); print('layer', i, flush=True)


if __name__ == '__main__':
    t = time.time()
    picture(*((330, 12, WORK) if 'quick' in sys.argv else ()))
    print(round(time.time() - t), 's')
