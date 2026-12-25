"""The menu's picture: two people in the evening crowd who walk side by side, look at each other, and shoot from under their coats.
Three pictures from the same eye (the station, Blue, Red), so that GameArt.cs can move them by themselves.
python menu.py draft for a quick look (work/), python menu.py for the real thing. Needs work/station.blend: python light.py build."""
from base import *
import light, people, station, things

BONES = 'Hips Spine Chest Neck Head UpperArmL ForearmL HandL UpperArmR ForearmR HandR ThighL CalfL FootL ThighR CalfR FootR'.split()
PARENT = dict(zip(BONES, (None, 'Hips', 'Spine', 'Chest', 'Neck', 'Chest', 'UpperArmL', 'ForearmL', 'Chest', 'UpperArmR', 'ForearmR', 'Hips', 'ThighL', 'CalfL', 'Hips', 'ThighR', 'CalfR')))
NEXT = {'UpperArmL': 'ForearmL', 'ForearmL': 'HandL', 'UpperArmR': 'ForearmR', 'ForearmR': 'HandR', 'ThighL': 'CalfL', 'CalfL': 'FootL', 'ThighR': 'CalfR', 'CalfR': 'FootR'}
B = np.array([[-1, 0, 0], [0, 0, -1], [0, 1, 0.0]])  # from the game's axes (x right, y up, z ahead) to Blender's
GRIP = (np.array([0.7071, -0.7071, 0]), np.array([-0.7071, -0.7071, 0]))  # as made: where the right hand's fingers point, and its palm


def unit(v): v = np.array(v, float); return v / np.linalg.norm(v)
def frame(a, b): a, b = unit(a), unit(np.array(b, float) - unit(a) * np.dot(unit(a), b)); return np.array([a, b, np.cross(a, b)]).T
def yaw(d): c, s = math.cos(math.radians(d)), math.sin(math.radians(d)); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])


def bring(a, b):
    """The smallest turn from a to b."""
    a, b = unit(a), unit(b); v, c = np.cross(a, b), np.dot(a, b); k = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + k + k @ k / (1 + c)


def somebody(name, x, z, face, limbs, chest=0.0, head=0.0, aim=None):
    """Somebody at (x, z) on the platform. limbs: where each points, in their own axes. aim: where the pistol in their right hand points."""
    rig, ob = getattr(people, name)().finished(); people.paint(ob, people.SHOWN[name])
    rest = {b: np.array(rig.matrix_world @ rig.data.bones[b].head_local) @ B for b in BONES}
    at_, R = {}, {}
    for b in BONES:
        p = PARENT[b]; at_[b] = rest[b] if p is None else at_[p] + R[p] @ (rest[b] - rest[p]); R[b] = np.eye(3) if p is None else R[p]
        if b == 'Chest': R[b] = yaw(chest)
        if b == 'Neck': R[b] = yaw(chest + (head - chest) * 0.5)
        if b == 'Head': R[b] = yaw(head)
        if b in limbs: R[b] = bring(rest[NEXT[b]] - rest[b], limbs[b])
        if b.startswith('Foot'): R[b] = np.eye(3)
        if b == 'HandR' and aim is not None: R[b] = frame(aim, np.cross((0, 1, 0), unit(aim)) * -1) @ frame(*GRIP).T
    low = min(at_['FootL'][1], at_['FootR'][1]) - rest['FootL'][1]
    turned, spot_ = yaw(face), np.array([x, -low, z])
    me = ob.data; names = {g.index: g.name for g in ob.vertex_groups}; mw = np.array(ob.matrix_world)
    for v in me.vertices:
        q = (mw[:3, :3] @ np.array(v.co) + mw[:3, 3]) @ B; w = [(g.weight, names[g.group]) for g in v.groups if names.get(g.group) in rest]; all_ = sum(k for k, _ in w) or 1
        v.co = B @ (turned @ sum(k / all_ * (at_[b] + R[b] @ (q - rest[b])) for k, b in w) + spot_)
    ob.modifiers.clear(); ob.parent = None; ob.matrix_world = Matrix.Identity(4); me.validate()
    made = [ob]; rig.hide_render = True; tip = None
    if aim is not None:
        f, n = GRIP; hand = R['HandR']; grip = at_['HandR'] + hand @ (f * 0.09 + n * 0.034)
        g = turned @ hand @ np.array([np.cross((0, 0, 1), f), (0, 0, 1), f]).T
        gun = things.Gun().objects()[1]; m = np.eye(4); m[:3, :3] = B @ g @ B.T; m[:3, 3] = B @ (turned @ grip + spot_)
        for o in gun: o.parent = None; o.matrix_world = Matrix(m.tolist())
        made += gun; tip = B @ (turned @ grip + spot_ + g @ np.array([0, 0.062, 0.36]))
    return made, tip


STROLL = dict(ThighL=(0, -0.96, 0.28), CalfL=(0, -0.98, -0.15), ThighR=(0, -0.97, -0.22), CalfR=(0, -0.86, -0.5), UpperArmL=(-0.16, -0.96, -0.2), ForearmL=(-0.05, -0.97, 0.12), UpperArmR=(0.16, -0.95, 0.2), ForearmR=(0.03, -0.9, 0.42))
OTHER = {k[:-1] + ('R' if k[-1] == 'L' else 'L'): (-v[0], v[1], v[2]) for k, v in STROLL.items()}
WAIT = dict(UpperArmL=(-0.14, -0.99, -0.02), ForearmL=(-0.04, -0.99, 0.1), UpperArmR=(0.14, -0.99, -0.02), ForearmR=(0.04, -0.99, 0.1), ThighL=(-0.05, -1, 0), ThighR=(0.05, -1, 0))


def draw(size=900, samples=96, out=OUT):
    sc = light.begin('station', samples)
    for m in bpy.data.materials:
        if m.name == 'Glow': [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0].inputs['Emission Strength'].default_value = 3
    back = [o for o in sc.objects if o.type == 'MESH']
    for x, z in LAMPS:
        for o in station.lamp().objects()[1]: o.parent = None; o.matrix_world = stand(x, z, 0, LAMP_HIGH); back.append(o)
    # The train that hides the noise.
    for k in range(3):
        for m in (station.car(True), station.strip()):
            for o in m.objects()[1]: o.parent = None; o.matrix_world = stand(TRACK, 3 + k * 12.2); back.append(o)
        light.lamp('AREA', spot(TRACK, 3 + k * 12.2, 2.25), 160, 0.3, (0.86, 0.94, 1), (0, 0, -1), 10)
    for name, x, z, face, limbs, turn_ in (('Trench', 4.80, 2.3, 172, STROLL, 0), ('Puffer', 3.95, 3.3, 185, OTHER, 0), ('Lady', 5.70, 2.7, 178, OTHER, 10), ('Hoodie', 5.05, 4.6, 5, STROLL, 0), ('Suit', 5.95, 5.4, 90, WAIT, 0), ('Beret', 4.2, 5.8, 176, STROLL, 0),
                                           ('Overcoat', 5.5, 7.6, 183, OTHER, 0), ('Denim', 4.75, 9.2, 178, STROLL, 0)):
        back += somebody(name, x, z, face, limbs, 0, turn_)[0]
    red, tip0 = somebody('Agent', 4.12, -0.15, 176, {**STROLL, 'UpperArmR': (0.30, -0.92, -0.20), 'ForearmR': (-0.72, 0.10, 0.62), 'UpperArmL': (-0.40, -0.88, 0.2), 'ForearmL': (0.30, -0.1, 0.9)}, -8, -52, (-1, 0.04, 0.10))
    blue, tip1 = somebody('Shadow', 5.52, 0.10, 184, {**OTHER, 'UpperArmR': (0.24, -0.92, -0.30), 'ForearmR': (0.62, -0.02, 0.72)}, 8, 54, (1, 0.02, 0.10))
    light.lamp('AREA', spot(4.8, -3.2, 2.7), 55, 1.6, (1, 0.86, 0.68), (0, -1, -0.45))
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    eye, to = Vector(spot(4.82, -2.75, 1.46)), Vector(spot(4.82, 1.0, 1.24)); cam.location, cam.data.angle = eye, math.radians(45); cam.rotation_euler = (to - eye).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.view_layer.update()
    sc.render.resolution_x = sc.render.resolution_y = size
    from bpy_extras.object_utils import world_to_camera_view
    for who, tip in (('Red', tip0), ('Blue', tip1)): q = world_to_camera_view(sc, cam, Vector(tip)); print(f'{who} shoots from {(q.x - 0.5) * 330:.0f}, {(0.5 - q.y) * 330:.0f}', flush=True)
    sc.view_settings.look = 'AgX - Medium High Contrast'
    layers = [back, blue, red]
    for i in range(3):
        for j, l in enumerate(layers):
            for o in l: o.visible_camera = j == i
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples if i else samples * 2 // 3, (0, 0, 0), 1.3)


def board(out=OUT):
    """Lights up the departure board. Its letters are the game's to write, so it is blank here; they go round the lamp that hangs in front."""
    from PIL import Image, ImageDraw, ImageFilter
    from textures import DOTS, LETTERS
    path = os.path.join(out, 'Menu0.png'); im = Image.open(path).convert('RGB'); k = im.width / 900
    glow = Image.new('RGB', im.size); d = ImageDraw.Draw(glow)
    for text, x, y in (('EXPRESS', 304, 106), ('0:00', 550, 106), ('STAND BACK', 362, 146)):
        for i, c in enumerate(text):
            for q, column in enumerate(bytes.fromhex(DOTS[LETTERS.index(c)])):
                for r in range(7):
                    if column >> r & 1: a, b = (x + (i * 6 + q) * 3.4) * k, (y + r * 3.4) * k; d.ellipse([a, b, a + 2.9 * k, b + 2.9 * k], fill=(255, 168, 44))
    a = np.asarray(im, np.float32) + np.asarray(glow, np.float32) + 0.5 * np.asarray(glow.filter(ImageFilter.GaussianBlur(5 * k)), np.float32)
    Image.fromarray(np.clip(a, 0, 255).astype(np.uint8)).save(path, optimize=True)


if __name__ == '__main__':
    draw(**(dict(size=420, samples=10, out=WORK) if 'draft' in sys.argv else {}))
    board(WORK if 'draft' in sys.argv else OUT)
