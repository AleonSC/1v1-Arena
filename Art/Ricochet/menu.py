"""The picture on the menu, in three layers seen from one eye: the court (Menu0), blue, who has just thrown (Menu1), and red, who bends
over backwards to let it by (Menu2). Core/GameArt.cs lays them over each other, lets them drift, and sends the ball through.
How both of them stand comes out of the game itself: first `dotnet run` in Tools/NeonPoses. body.py has to have been run too.

    python3 menu.py          Menu0-2.png
    python3 menu.py quick    small ones, in the work folder"""
import json, math, os, sys, time, warnings
warnings.simplefilter('ignore', DeprecationWarning)
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(1, os.path.join(HERE, '..', 'Heist'))
import numpy as np
from scipy.ndimage import gaussian_filter
from PIL import Image
import kit
from kit import bpy, Vector
from bpy_extras.object_utils import world_to_camera_view
import shape

WORK = os.environ.get('NEON_WORK', os.path.join(HERE, 'work'))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Ricochet')
MENU = 1024  # a square, 330 x 330 on the canvas of Core/GameArt.cs, with (0, 0) in its middle; 300 x 240 of it is always seen
MEET = 1.35, 2.55  # where it has met the wall: how far along, and how high
WIDE, HIGH, LONG = 4.2, 4.6, 8.0  # Rules.HalfWide, High, HalfLong
EYE, TO, FOV = (2.30, .58, -4.05), (-.80, 1.13, -1.05), 50
BALL = (.05, 1.22, -2.55)  # where it goes past red


def lin(h): return tuple((c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4) for c in kit.rgb(h))
RED, BLUE, WHITE = lin('#ff4a14'), lin('#1fb4ff'), lin('#d8f4ff')  # NeonLook.cs


def b(p): return Vector((-p[0], -p[2], p[1]))  # from the game's axes to Blender's


def link(o): bpy.context.scene.collection.objects.link(o); return o


def light(name, color, much):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    e, out = nt.nodes.new('ShaderNodeEmission'), nt.nodes.new('ShaderNodeOutputMaterial')
    e.inputs['Color'].default_value, e.inputs['Strength'].default_value = (*color, 1), much
    nt.links.new(e.outputs[0], out.inputs[0]); return m


def bars(name, lines, material):
    """Square bars of light: from, to, how thick."""
    v, f = [], []
    for p, q, w in lines:
        p, q = b(p), b(q); way = (q - p).normalized(); one = way.orthogonal().normalized() * w / 2; two = way.cross(one); k = len(v)
        for end in (p, q): v += [end + one + two, end - one + two, end - one - two, end + one - two]
        f += [(k + i, k + (i + 1) % 4, k + 4 + (i + 1) % 4, k + 4 + i) for i in range(4)]
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(x) for x in v], [], f); me.materials.append(material); return link(bpy.data.objects.new(name, me))


def side(z): return RED if z < 0 else BLUE


def court():
    made = []
    # The floor: black glass with a grid in it, red on red's half and blue on blue's
    for half, color in ((-1, RED), (1, BLUE)):
        n = 'red' if half < 0 else 'blue'
        made.append(bars('grid ' + n, [((x, .001, 0), (x, .001, half * LONG), .013) for x in np.arange(-WIDE, WIDE + .01, .6)] + [((-WIDE, .001, half * z), (WIDE, .001, half * z), .013) for z in np.arange(.6, LONG + .01, .6)], light('grid ' + n, color, 1.5)))
        made.append(bars('frame ' + n, [((s * WIDE, h, 0), (s * WIDE, h, half * LONG), .035) for s in (-1, 1) for h in (.0, HIGH)] + [((s * WIDE, 0, half * LONG), (s * WIDE, HIGH, half * LONG), .035) for s in (-1, 1)] +
                         [((-WIDE, h, half * LONG), (WIDE, h, half * LONG), .035) for h in (0, HIGH)], light('frame ' + n, color, 11)))
    made.append(bars('line', [((-WIDE, .002, 0), (WIDE, .002, 0), .06), ((-WIDE, 0, 0), (-WIDE, HIGH, 0), .02)], light('line', WHITE, 7)))
    # Honeycomb in the glass, bright where the ball has just met it
    hit, cells = MEET, {}
    size = .42
    def cell(place, u, v, near, color):
        ring = [(u + size * .97 * math.cos(math.radians(60 * k + 30)), v + size * .97 * math.sin(math.radians(60 * k + 30))) for k in range(6)]
        cells.setdefault((color, near), []).extend((place(*ring[k]), place(*ring[(k + 1) % 6]), .010 + .012 * near) for k in range(6))
        if near > 1: fills.append(([place(*r) for r in ring], color, near))
    fills = []
    dx, dy = size * math.sqrt(3), size * 1.5
    for r in range(-1, int(HIGH / dy) + 2):
        for c in range(-12, 13):
            u, v = c * dx + (r % 2) * dx / 2, r * dy + .2
            if abs(u) < LONG - .3 and .3 < v < HIGH - .3:
                d = math.hypot(u - hit[0], v - hit[1]); cell(lambda p, q: (-WIDE, q, p), u, v, 3 if d < .5 else 2 if d < 1.0 else 1 if d < 1.6 else 0, 'red' if u < 0 else 'blue')
            if abs(u) < WIDE - .3 and .3 < v < HIGH - .3: cell(lambda p, q: (p, q, LONG), u, v, 0, 'blue')
    for (color, near), lines in cells.items(): made.append(bars(f'comb {color} {near}', lines, light(f'comb {color} {near}', RED if color == 'red' else BLUE, (.30, 1.6, 5, 12)[near])))
    for ring, color, near in fills:
        me = bpy.data.meshes.new('fill'); me.from_pydata([tuple(b(p)) for p in ring], [], [tuple(range(6))]); me.materials.append(light(f'fill {near}', BLUE, (0, 0, .10, .55)[near])); made.append(link(bpy.data.objects.new('fill', me)))
    # Rings round red's feet, which are locked
    for r, w in ((.62, .022), (.74, .010)):
        made.append(bars('ring', [((r * math.cos(a), .004, -2.2 + r * math.sin(a)), (r * math.cos(a + .13), .004, -2.2 + r * math.sin(a + .13)), w) for a in np.arange(0, math.tau, math.tau / 48)], light('ring', RED, 9)))
    # People outside, no more than lights
    rnd = np.random.default_rng(7); dots = {}
    for _ in range(900):
        row = rnd.integers(0, 9); z = rnd.uniform(-9, 16); p = (-(8 + row * 1.1), .4 + row * .8 + rnd.normal(0, .08), z); dots.setdefault('red' if rnd.random() < (.8 if z < 0 else .2) else 'blue', []).append((p, (p[0], p[1] + rnd.uniform(.03, .16), p[2]), .035))
    for color, d in dots.items(): made.append(bars('folk ' + color, d, light('folk ' + color, RED if color == 'red' else BLUE, 1.1)))
    me = bpy.data.meshes.new('floor'); me.from_pydata([tuple(b(p)) for p in ((-30, 0, -30), (30, 0, -30), (30, 0, 30), (-30, 0, 30))], [], [(0, 1, 2, 3)])
    m = bpy.data.materials.new('floor'); m.use_nodes = True; s = m.node_tree.nodes['Principled BSDF']; s.inputs['Base Color'].default_value = (.004, .005, .007, 1); s.inputs['Roughness'].default_value = .16; s.inputs['IOR'].default_value = 1.9
    me.materials.append(m); made.append(link(bpy.data.objects.new('floor', me)))
    return made


def suit(name, bones, color):
    """The model as the game bends it (NeonSuit.shader), and the same picture of what it is made of."""
    z = np.load(os.path.join(WORK, 'suit.npz')); v, uv, f, w = z['v'], z['uv'], z['f'], z['w'][:, None]
    rest = np.stack([shape.J[n] for n in shape.NAMES]); bones = np.array(bones, np.float32); at, turned = bones[:, :3], bones[:, 3:].reshape(-1, 3, 3)
    turned = np.stack([turned[:, 0], turned[:, 1], turned[:, 2]], -1)  # columns: where x, y and z went
    put = lambda i: at[i] + np.einsum('nij,nj->ni', turned[i], v - rest[i])
    p = put(z['one']) * (1 - w) + put(z['two']) * w; ways = turned[z['one']] * (1 - w[..., None]) + turned[z['two']] * w[..., None]
    n = np.einsum('nij,nj->ni', ways, z['n'])
    swap = lambda a: np.stack([-a[:, 0], -a[:, 2], a[:, 1]], -1)
    me = bpy.data.meshes.new(name); me.from_pydata(swap(p).tolist(), [], f[:, ::-1].tolist())
    layer = me.uv_layers.new(name='UVMap')
    for l in me.loops: layer.data[l.index].uv = uv[l.vertex_index]
    for q in me.polygons: q.use_smooth = True
    me.normals_split_custom_set_from_vertices([tuple(x) for x in swap(n)])
    mirror = np.where(v[:, 0:1] < 0, -1, 1)
    # Vertices on the middle line belong to whichever half their face is on
    for k in range(3):
        a = me.attributes.new('way' + 'xyz'[k], 'FLOAT_VECTOR', 'POINT'); a.data.foreach_set('vector', (swap(ways[:, :, k]) * (mirror if k == 0 else 1)).astype(np.float32).ravel())
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; new, wire = nt.nodes.new, nt.links.new; s = nt.nodes['Principled BSDF']
    def math_(op, x, y=None, z=None):
        o = new('ShaderNodeMath'); o.operation = op
        for i, q in enumerate((x, y, z)):
            if q is None: continue
            if isinstance(q, (int, float)): o.inputs[i].default_value = q
            else: wire(q, o.inputs[i])
        return o.outputs[0]
    def picture(file):
        t = new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(OUT, file + '.png')); t.image.colorspace_settings.name = 'Non-Color'
        q = new('ShaderNodeSeparateColor'); wire(t.outputs[0], q.inputs[0]); return q.outputs
    far, made, open_ = picture('SuitMade'); own = picture('SuitWay')
    total = None
    for k in range(3):
        a = new('ShaderNodeAttribute'); a.attribute_name = 'way' + 'xyz'[k]; o = new('ShaderNodeVectorMath'); o.operation = 'SCALE'; wire(a.outputs['Vector'], o.inputs[0]); wire(math_('MULTIPLY_ADD', own[k], 2, -1), o.inputs['Scale'])
        if total is None: total = o.outputs[0]
        else: q = new('ShaderNodeVectorMath'); q.operation = 'ADD'; wire(total, q.inputs[0]); wire(o.outputs[0], q.inputs[1]); total = q.outputs[0]
    q = new('ShaderNodeVectorMath'); q.operation = 'NORMALIZE'; wire(total, q.inputs[0]); wire(q.outputs[0], s.inputs['Normal'])
    plate, glass = math_('GREATER_THAN', made, .25), math_('GREATER_THAN', made, .75)
    c = new('ShaderNodeMix'); c.data_type = 'RGBA'; wire(plate, c.inputs['Factor']); c.inputs[6].default_value, c.inputs[7].default_value = (.018, .020, .024, 1), (.045, .049, .057, 1); wire(c.outputs[2], s.inputs['Base Color'])
    wire(math_('SUBTRACT', math_('SUBTRACT', .55, math_('MULTIPLY', plate, .27)), math_('MULTIPLY', glass, .22)), s.inputs['Roughness'])
    strip = math_('MULTIPLY', math_('SUBTRACT', .513, far), 60); strip = math_('MINIMUM', math_('MAXIMUM', strip, 0), 1)
    halo = math_('MULTIPLY', math_('POWER', math_('SUBTRACT', 1, math_('MINIMUM', math_('MAXIMUM', math_('MULTIPLY', math_('SUBTRACT', far, .5), 2.2), 0), 1)), 6), .12)
    s.inputs['Emission Color'].default_value = (*color, 1); wire(math_('ADD', math_('MULTIPLY', strip, 8), halo), s.inputs['Emission Strength'])
    me.materials.append(m); return [link(bpy.data.objects.new(name, me))]


def lamp(p, color, power, size, to=None):
    l = bpy.data.lights.new('lamp', 'AREA' if to else 'POINT'); l.energy, l.color = power, color
    if to: l.shape, l.size = 'DISK', size
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new('lamp', l); o.location = b(p); o.visible_camera = o.visible_glossy = False
    if to: o.rotation_euler = (b(to) - b(p)).to_track_quat('-Z', 'Y').to_euler()
    return link(o)


def finish(c, a, size):
    """What shines spills over, and all of it is pressed into a picture. A layer keeps its light: where that is, it covers."""
    k = size / 1024; spill = sum(gaussian_filter(np.minimum(c, 12), (r * k, r * k, 0)) * m for r, m in ((3, .16), (10, .10), (34, .06)))
    c = c + spill; c = 1 - np.exp(-c * 1.25)
    c = c + (c.max(-1, keepdims=True) - c) * np.clip(c.max(-1, keepdims=True) - .93, 0, 1) * 5 * .5
    c = np.clip(c, 0, 1); c = np.where(c <= .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
    if a is None: return c
    a = np.maximum(a, np.clip(c.max(-1, keepdims=True) * 1.0, 0, 1) * (c.max(-1, keepdims=True) > .012)); return np.concatenate([np.clip(c / np.maximum(a, 1e-4), 0, 1), a], -1)


def picture(size=MENU, samples=96):
    kit.clear(); sc = bpy.context.scene
    poses = json.load(open(os.path.join(WORK, 'poses.json')))
    back, blue, red = court(), suit('blue', poses['blue'], BLUE), suit('red', poses['red'], RED)
    lamp((-3.0, 4.3, -3.4), (.55, .75, 1), 150, 2.5, (0, .8, -2.2)); lamp((2.4, 3.8, .8), BLUE, 90, 1.5, (0, .8, -2.2)); lamp((-3.6, 1.2, -4.6), RED, 90, 1.5, (0, .8, -2.2))
    lamp((2.2, 3.6, 3.6), (.55, .75, 1), 110, 2, (-.7, 1, 1.9)); lamp((-3.8, 1.2, 3.4), BLUE, 90, 1.5, (-.7, 1, 1.9)); lamp(BALL, BLUE, 40, .17)
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.0035, .0055, .010, 1)
    cam = link(bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))); cam.location = b(EYE); cam.data.angle = math.radians(FOV); cam.data.clip_start = .05
    cam.rotation_euler = (b(TO) - b(EYE)).to_track_quat('-Z', 'Y').to_euler(); sc.camera = cam
    sc.render.resolution_x = sc.render.resolution_y = size; bpy.context.view_layer.update()
    hand = poses['blue'][10][:3]
    for n, p in (('blue\'s hand', hand), ('the wall', (-WIDE, MEET[1], MEET[0])), ('past red', BALL), ('red\'s chest', poses['red'][2][:3])):
        v = world_to_camera_view(sc, cam, b(p)); print(f'{n} at {(v.x - .5) * 330:.0f}, {(.5 - v.y) * 330:.0f}, {v.z:.1f} away', flush=True)
    sc.render.engine = 'CYCLES'; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 4; sc.view_settings.view_transform = 'Raw'; sc.render.image_settings.file_format = 'OPEN_EXR'; sc.render.image_settings.color_mode = 'RGBA'; sc.cycles.sample_clamp_indirect = 6
    for i, (name, own) in enumerate((('court', back), ('blue', blue), ('red', red))):
        for part in (back, blue, red):
            for o in part: o.visible_camera = part is own  # but they are still seen in the floor, and light each other up
        sc.cycles.samples = samples; sc.render.film_transparent = i > 0
        sc.render.filepath = os.path.join(WORK, f'menu{i}.exr'); bpy.ops.render.render(write_still=True)
        im = bpy.data.images.load(sc.render.filepath); im.colorspace_settings.name = 'Non-Color'; p = np.array(im.pixels[:], np.float32).reshape(size, size, 4)[::-1]
        p = finish(p[..., :3], p[..., 3:] if i else None, size)
        Image.fromarray((p * 255 + .5).astype(np.uint8)).save(os.path.join(OUT if size == MENU else WORK, f'Menu{i}.png'), optimize=True); os.remove(sc.render.filepath); print('layer', name, flush=True)


if __name__ == '__main__':
    t = time.time()
    picture(*((400, 16) if 'quick' in sys.argv else ()))
    print(round(time.time() - t), 's')
