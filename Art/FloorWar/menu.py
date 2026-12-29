"""The menu's picture: three layers from one eye, which Core/GameArt.cs moves a little against each other. After export.py:

    python3 menu.py            Menu0.png (the living room), Menu1.png (blue), Menu2.png (red)
    python3 menu.py quick      smaller and rougher, into work/
"""
import look
from look import *

SIZE = 1024  # a square, 330 x 330 on the canvas of GameArt.cs, with (0, 0) in its middle
EYE, AIM, WIDE = (MID + 0.02, 0.112, -1.52), (MID + 0.02, 0.100, -0.6), 48  # x, height, z; lower than a soda can
# Pose, x, z, and which way they look.
RED = [('RocketAim', -0.200, -1.130, 62), ('RifleRun0', -0.262, -0.930, 60), ('CrawlAim', -0.172, -1.030, 74)]
BLUE = [('RifleKneel', 0.034, -1.130, -62), ('RifleAim', 0.052, -0.930, -66), ('Sweeper0', 0.150, -0.800, -80)]
DOOR = (-1.86, 1.05, 2.35)


def lamp(kind, at_, aim, watts, size, color, spread=None):
    d = bpy.data.lights.new('L', kind); d.energy, d.color = watts, color
    if kind == 'AREA': d.size = size
    else: d.shadow_soft_size = size
    if kind == 'SPOT': d.spot_size, d.spot_blend = math.radians(spread), 0.25
    o = bpy.data.objects.new('L', d); a, b = (spot(p[0], p[2], p[1]) for p in (at_, aim)); o.location = a; o.rotation_euler = (b - a).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o)
    return o


def menu(size=SIZE, samples=64, out=OUT):
    from PIL import Image
    clear(); denlook.scene(); denlook.light(('lamps',)); sc = bpy.context.scene; s = Stock(); tints = [men.painted(0), men.painted(1)]
    room = [o for o in bpy.data.objects if o.type == 'MESH' and not o.hide_render]
    for n in bpy.data.materials['Screen'].node_tree.nodes:  # the TV is as good as off
        for k in ('Strength', 'Emission Strength'):
            if k in n.inputs and not n.inputs[k].links: n.inputs[k].default_value *= 0.25
    x, z = SPOTS[1]
    room += s.put('Lamp', standing(x, z + 0.04, 0, 0), others=('Bulb',)) + s.put('Flag1', standing(x, z), painted_grey(), others=('Cloth',))
    room += s.put('Blocks1', standing(-0.46, -0.72, 0, 24)) + s.put('Blocks4', standing(0.33, -0.62, 0, -18)) + s.put('BoardGame', standing(0.42, 0.72, 0.014, 16)) + s.put('Video1', standing(-0.62, -0.22, 0, 30))
    room += s.put('Mom', standing(-1.35, 1.35, 0, 160), others=('Head', 'ArmR', 'Lens', 'ArmL', 'FootR', 'FootL'))
    who = [[], []]
    for side, squad in enumerate((RED, BLUE)):
        for name, px, pz, yaw in squad: who[side] += s.put(name, standing(px, pz, 0.0018, yaw) @ scale(TALL), tints[side])
    # The desk lamp's cone, a warm edge from behind for both sides, and a little moon from the front.
    lamp('SPOT', (x, 0.33, z), (x, 0, z), 6.0, 0.03, (1, 0.72, 0.38), 95)
    lamp('AREA', (x, 0.42, -0.35), (x, 0.05, -1.0), 1.3, 0.30, (1, 0.66, 0.36)); lamp('AREA', (0.5, 0.7, -1.9), (0, 0.05, -1.0), 1.5, 0.6, (0.70, 0.78, 1.0)); lamp('AREA', (-0.8, 0.6, -1.8), (-0.2, 0.05, -1.1), 1.2, 0.5, (1.0, 0.86, 0.74))
    cam = denlook.camera(EYE, AIM, WIDE, (size, size)) or sc.camera; sc.camera = cam
    cam.data.dof.use_dof = True; cam.data.dof.focus_distance = 0.42; cam.data.dof.aperture_fstop = 5.0; cam.data.clip_start = 0.01
    every = room + who[0] + who[1]
    r = sc.render; r.engine = 'CYCLES'; r.resolution_x = r.resolution_y = size; r.resolution_percentage = 100; sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 5; sc.cycles.device = 'CPU'
    r.image_settings.file_format, r.image_settings.color_mode = 'OPEN_EXR', 'RGBA'

    def shot(name, seen, clear):
        for o in every: o.visible_camera = o in seen
        r.film_transparent = clear; r.filepath = os.path.join(WORK, name + '.exr'); bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(r.filepath); im.colorspace_settings.name = 'Non-Color'
        c = np.empty(size * size * 4, np.float32); im.pixels.foreach_get(c); c = c.reshape(size, size, 4)[::-1]; bpy.data.images.remove(im)
        a = np.clip(c[..., 3:], 0, 1); c = c[..., :3] / np.maximum(a, 1e-4) * 1.9
        c = c / (1 + c.max(-1, keepdims=True) * 0.25); c = np.clip(c, 0, 1)
        c = np.where(c < 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - 0.055); c = c + (c * c * (3 - 2 * c) - c) * 0.16
        p = Image.fromarray((np.concatenate([c, a], -1) * 255 + 0.5).astype(np.uint8), 'RGBA')
        (p if clear else p.convert('RGB')).save(os.path.join(out, name + '.png'), optimize=True); print(name, flush=True)
    shot('Menu0', room, False); shot('Menu1', who[1], True); shot('Menu2', who[0], True)


if __name__ == '__main__':
    if 'quick' in sys.argv: menu(420, 12, WORK)
    else: menu()
