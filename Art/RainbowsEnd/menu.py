"""The picture on the menu, in three layers from the same eye so that they fit on top of each other:  python3 menu.py [size samples]

  Menu0.png  the sky, the rainbow and the pot it ends in      Menu1.png  the one in blue, over there      Menu2.png  the one in red, up close
Layers are moved and coins are dropped in GameArt.cs, which needs to know where the mouth of each sack is: this prints it.
"""
import sys
from PIL import Image
from base import *
from bpy_extras.object_utils import world_to_camera_view
import folk, things
from folk import ELBOW, WRIST, KNEE, ANKLE, HIP, NECK, SHOULDER

COATS = ('#e5342b', '#2f7de1')
HUES = ('#ff4b4b', '#ff9a3c', '#ffe14d', '#59d667', '#45b7ff', '#4a63f0', '#a45cf0')


def aim(a, b, front):
    """A limb from a towards b: it hangs down where it was made, with its front to -y."""
    z = (a - b).normalized()
    y = -(front - z * front.dot(z)).normalized()
    x = y.cross(z)
    return Matrix.Translation(a) @ Matrix((x, y, z)).transposed().to_4x4()


def limb(parts, a, end, one, two, bend, front, out):
    """Two bones from a to end, the joint between them pushed towards bend."""
    d = end - a
    long_ = min(d.length, (one + two) * 0.995)
    d.normalize()
    along = (one * one - two * two + long_ * long_) / (2 * long_)
    side = (bend - d * bend.dot(d)).normalized()
    mid = a + d * along + side * math.sqrt(max(0, one * one - along * along))
    end = a + d * long_
    out[parts[0]], out[parts[1]] = aim(a, mid, front), aim(mid, end, front)
    return end


def carrier(coat, root, step=0.0, lean=8, tilt=(0, 0), look=0):
    """One of them in mid stride with the sack over their head. Returns what was made and where the sack's mouth is."""
    P, front = {}, Vector((0, -1, 0))
    P['Trunk'] = at((0, 0, 0.46), (lean, 0, 0))
    P['Head'] = P['Trunk'] @ at((0, -NECK[2], NECK[1]), (-lean * 0.6, 0, look))
    sack = at((0, -0.10, 1.47), (tilt[0], tilt[1], 0))
    for s, x in (('R', -1), ('L', 1)):
        palm = sack @ Vector((x * 0.2, 0.0, -0.01))
        a = P['Trunk'] @ Vector((x * SHOULDER[0], 0, SHOULDER[1]))
        end = limb(('Arm' + s, 'Fore' + s), a, palm, ELBOW, WRIST, Vector((x, 0.1, -0.3)), Vector((-x, -0.4, 0)), P)
        P['Hand' + s] = aim(end, end + (palm - end).normalized() + Vector((0, 0, 0.6)), Vector((-x, 0, 0)))
        w = step * x
        foot = Vector((x * HIP[0], -0.30 * w + 0.03, 0.09 + (0.0 if w > 0 else 0.20 * abs(w))))
        end = limb(('Thigh' + s, 'Shin' + s), Vector((x * HIP[0], 0, 0.44)), foot, KNEE, ANKLE, Vector((0, -1, 0.2)), front, P)
        P['Foot' + s] = at(end, (0 if w > 0 else 48 * abs(w), 0, 0))
    made = []

    def put(model, where, high=1.0):
        for o in model.objects()[1]:
            o.parent = None
            o.matrix_world = root @ where(o.name.split('_')[0])
            made.append(o)
    who = folk.Carrier()
    put(who, lambda n: P[n])
    put(folk.Sack(), lambda n: sack)
    put(folk.Fill(), lambda n: sack @ at((0, 0, 0.47)))
    rnd = np.random.RandomState(5)
    for k in range(26):  # heaped up
        a, q = k * 2.4, 0.23 * math.sqrt((k + 0.5) / 26)
        put(things.Coin(), lambda n: sack @ at((math.cos(a) * q, math.sin(a) * q, 0.60 - q * 0.42), (rnd.uniform(-35, 35), rnd.uniform(-35, 35), 0)))
    for o in made:
        for slot in o.material_slots:
            if slot.material.name == 'Coat':
                slot.material = dyed(coat)
    return made, root @ sack @ Vector((0, 0, 0.55))


def dyed(col):
    name = 'Coat' + col
    mt = bpy.data.materials.get(name)
    if mt is None:
        mt = material('Coat').copy(); mt.name = name
        n, l = mt.node_tree.nodes, mt.node_tree.links
        b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
        mul = n.new('ShaderNodeVectorMath'); mul.operation = 'MULTIPLY'
        l.new(b.inputs['Base Color'].links[0].from_socket, mul.inputs[0])
        mul.inputs[1].default_value = [((v / 255 + 0.055) / 1.055) ** 2.4 for v in bytes.fromhex(col[1:])]
        l.new(mul.outputs[0], b.inputs['Base Color'])
    return mt


def arch(mid, r, wide):
    """The rainbow as one sees it from the ground."""
    m = Piece('Arch'); m.part = 'Arch'
    n, bands = 96, 42
    verts = [Vector(mid) + Vector((math.cos(a) * (r - wide * k / bands), 0, math.sin(a) * (r - wide * k / bands))) for a in (math.pi * i / n for i in range(n + 1)) for k in range(bands + 1)]
    faces = [(i * (bands + 1) + k, i * (bands + 1) + k + 1, (i + 1) * (bands + 1) + k + 1, (i + 1) * (bands + 1) + k) for i in range(n) for k in range(bands)]

    def hue(p):
        t = (r - math.hypot(p.x - mid[0], p.z - mid[2])) / wide * 7 - 0.5
        k = int(min(5, max(0, math.floor(t))))
        return mix(HUES[k], HUES[k + 1], min(1, max(0, (t - k - 0.25) * 2)))
    m.mesh(verts, faces, 'Bow', hue, smooth=60)
    return m


def heaven(size, seed=3):
    """Blue above, light towards the horizon."""
    y = np.linspace(0, 1, size)[:, None, None]
    top, low = np.array([52, 128, 214.0]), np.array([196, 226, 246.0])
    c = top + (low - top) * np.clip(y * 1.35, 0, 1) ** 0.85
    return Image.fromarray(np.broadcast_to(c, (size, size, 3)).astype(np.uint8))


def plain(scene, *_):
    """Colours as they were picked, as in the game; kit.render() would rather have a photograph."""
    scene.view_settings.view_transform = 'Standard'


def menu(size=1024, samples=64):
    kit.clear()
    bpy.app.handlers.render_pre.append(plain)
    sc = bpy.context.scene
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    sun.data.energy, sun.data.color, sun.data.angle = 3.1, (1, 0.93, 0.8), 0.05
    sun.rotation_euler = Vector((-0.55, -0.75, 0.8)).to_track_quat('Z', 'Y').to_euler()
    sc.collection.objects.link(sun)

    def lay(m, where=None):
        made = m.objects()[1]
        for o in made:
            o.parent = None; o.matrix_world = where or Matrix()
        return made

    def ground(name, x, y, top, wide, deep, seed):
        m = Piece(name); m.part = name
        island(m, -x, -y, top, wide, deep, seed=seed, keel=1.0, path=0.5)
        scatter(m, -x, -y, top, wide, deep, seed, tufts=26, flowers=9, keep=0.5)
        return lay(m.bake(sun=False))

    far = lay(arch((-6.0, 16, -1.2), 10.2, 2.5))
    far += ground('Home', 2.35, 10.2, -0.35, 5.0, 4.2, 4)
    far += lay(things.Pot(), at((2.35, 9.9, -0.35), (0, 0, 200))) + lay(things.Heap(), at((2.35, 9.9, 0.62), (0, 0, 0)) @ kit.scale(2.5, 2.5, 2.8))
    rnd = np.random.RandomState(8)
    for x, y, z, s in ((-9, 19, -3.0, 1.3), (-2, 17, -3.6, 1.2), (6, 18, -3.4, 1.4), (12, 22, -2.5, 1.5), (-5, 12, -3.6, 0.9), (2.5, 11.5, -3.4, 0.8), (8, 12, -3.5, 0.9), (-7.4, 15, 6.6, 0.33), (6.4, 15, 5.6, 0.3), (-13, 26, -3, 2)):
        far += lay(things.Drift(), at((x, y, z), (0, 0, rnd.uniform(-20, 20))) @ kit.scale(s, s, s))
    far += lay(things.IsleRuin(), at((-13.0, 44, 0.2), (0, 0, 30)))

    mouth = []
    there = ground('There', -2.15, 5.2, 0.0, 3.0, 2.2, 2)
    made, p = carrier(COATS[1], at((-2.0, 5.0, 0.0), (0, 0, 58)), step=-1.0, tilt=(12, 4)); there += made; mouth.append(p)
    here = ground('Here', -0.35, 0.15, 0.0, 2.7, 2.1, 6)
    made, p = carrier(COATS[0], at((-0.42, 0.0, 0.0), (0, 0, 44)), step=1.0, tilt=(24, 7), look=-16); here += made; mouth.append(p)

    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.location, cam.data.angle = (0.25, -7.1, 2.35), math.radians(28.5)
    cam.rotation_euler = (Vector((0.0, 0, 1.0)) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.view_layer.update()
    sc.render.resolution_x = sc.render.resolution_y = size  # world_to_camera_view() goes by it
    for p in mouth:
        q = world_to_camera_view(sc, cam, p)
        print(f'mouth at {(q.x - 0.5) * 330:.0f}, {(0.5 - q.y) * 330:.0f}', flush=True)
    sc.render.film_transparent = True
    layers = (far, there, here)
    for i, l in enumerate(layers):
        for j, k in enumerate(layers):
            for o in k: o.hide_render = j != i
        path = os.path.join(OUT if size == 1024 else WORK, f'Menu{i}.png')
        sc.render.image_settings.color_mode = 'RGBA'
        kit.render(path, cam, (size, size), samples, (0.40, 0.54, 0.80), -0.1)
        if i == 0:
            a = Image.open(path)
            b = heaven(size); b.paste(a, (0, 0), a); b.save(path)


if __name__ == '__main__':
    menu(*[int(v) for v in sys.argv[1:]])
