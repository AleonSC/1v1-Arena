"""The menu's picture: three layers from one eye, which Core/GameArt.cs moves a little against each other. After export.py:

    python3 menu.py            Menu0.png (the sandbox by night), Menu1.png (blue), Menu2.png (red)
    python3 menu.py quick      smaller and rougher, into work/
"""
import base as ours
import look
from look import *
_ = sys.modules['base']; sys.modules['base'] = ours; import places; sys.modules['base'] = _  # look.py leaves the den's there

SIZE = 1024  # a square, 330 x 330 on the canvas of GameArt.cs, with (0, 0) in its middle
BACK = 0.24  # the battle is in the castle's yard: so far behind its near gate
EYE, AIM, WIDE = (MID + 0.02, 0.112, -1.52 + BACK), (MID + 0.02, 0.100, -0.6 + BACK), 48  # x, height, z; lower than a soda can
# Pose, x, z, and which way they look.
RED = [('RocketAim', -0.200, -1.130, 62), ('RifleRun0', -0.262, -0.930, 60), ('CrawlAim', -0.172, -1.030, 74)]
BLUE = [('RifleKneel', 0.034, -1.130, -62), ('RifleAim', 0.052, -0.930, -66), ('Sweeper0', 0.150, -0.800, -80)]


def lamp(kind, at_, aim, watts, size, color, spread=None):
    d = bpy.data.lights.new('L', kind); d.energy, d.color = watts, color
    if kind == 'AREA': d.size = size
    else: d.shadow_soft_size = size
    if kind == 'SPOT': d.spot_size, d.spot_blend = math.radians(spread), 0.25
    o = bpy.data.objects.new('L', d); a, b = (spot(p[0], p[2], p[1]) for p in (at_, aim)); o.location = a; o.rotation_euler = (b - a).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(o)
    return o


def yard():
    """The sandbox, but with the castle's far wall as close as the picture wants it, and a moon where there's sky."""
    keep = places.MAPS[2]['things']; near = {('Tower', 0): (-.43, -.20), ('Tower', 1): (.43, -.20), ('Wall', 0): (-.22, -.20, .125), ('Wall', 1): (.22, -.20, .125)}; things = []
    for t in keep:
        at_ = near.get((t[0], t[1]))
        if at_: things.append([t[0], t[1], MID + at_[0], at_[1], t[4], *(at_[2:] or [t[5]]), *t[6:]])
        elif t[0] not in ('Shell', 'Wall', 'Tower', 'Weak'): things.append(t)
    places.MAPS[2]['things'] = things; m = places.Sandbox(); places.MAPS[2]['things'] = keep
    m.part = 'Moon'; m.ball(spot(MID + 2.9, 11.0, 5.0), .52, 'Glow', '#fff3cf', 40); return m


def menu(size=SIZE, samples=64, out=OUT):
    from PIL import Image
    kit.clear(); m = yard(); m.objects(); places.grain(); s = Stock(); tints = [men.painted(0), men.painted(1)]; sc = bpy.context.scene
    world = sc.world or bpy.data.worlds.new('W'); sc.world = world; world.use_nodes = True; world.node_tree.nodes['Background'].inputs[0].default_value = (*[0.8 * v for v in places.sandbox_light()], 1)
    for o in bpy.data.objects:
        if o.type == 'LIGHT' and o.data.type == 'SPOT': o.data.energy *= 0.30  # it's the game's, and there it has to be bright everywhere
    room = [o for o in bpy.data.objects if o.type == 'MESH' and not o.hide_render]
    room += s.put('Flag1', standing(MID + 0.01, -0.40), painted_grey(), others=('Cloth',))
    room += s.put('Mom', standing(-1.02, 1.50, places.LOW, 158), others=('Head', 'ArmR', 'Lens', 'ArmL', 'FootR', 'FootL'))
    who = [[], []]
    for side, squad in enumerate((RED, BLUE)):
        for name, px, pz, yaw in squad: who[side] += s.put(name, standing(px, pz + BACK, 0.0010, yaw) @ scale(TALL), tints[side])
    # A warm edge from behind for both sides, as from the lamp at the house, and the moon from the front.
    lamp('AREA', (MID, 0.42, -0.35 + BACK), (MID, 0.05, -1.0 + BACK), 1.3, 0.30, (1, 0.66, 0.36)); lamp('AREA', (0.5, 0.7, -1.9 + BACK), (0, 0.05, -1.0 + BACK), 1.5, 0.6, (0.70, 0.78, 1.0)); lamp('AREA', (-0.8, 0.6, -1.8 + BACK), (-0.2, 0.05, -1.1 + BACK), 1.2, 0.5, (1.0, 0.86, 0.74))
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
