"""Crash Test's workbench: Heist's (../Heist/kit.py) with this game's own materials and folder.

Same axes: z is up, a model's front looks along -y, and its right hand is at -x. A spot (x, z) on Unity's floor is at (-x, -z) here.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('CRASH_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))  # its kit; anything else here goes first
import kit
from kit import bpy, math, np, Matrix, Vector, at, turn, move, scale, shade, rgb

HEIST = kit.OUT
kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'CrashTest')
os.makedirs(OUT, exist_ok=True)
FONTS = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts')

# The floor between the barriers, in metres: Lab.cs has the same numbers. The room is larger.
WIDE, DEEP = 6.4, 4.4
ROOM_X, ROOM_Y, HIGH = 8.4, 6.4, 4.4
# The sled's lane, along x through the middle: half as wide as the sled, where its rails lie, and how wide the gates in the barriers are.
SLED_WIDE, SLED_LONG, SLED_PARK, RAIL, GATE = 0.52, 0.8, 7.47, 0.36, 1.5
# The dummies: x, z and yaw in Unity, and how far the ones on rails ride to either side.
DUMMIES = [(-2.7, 2.2, 130, 0), (2.7, -2.2, -50, 0), (-5.2, -2.9, 55, 0), (5.2, 2.9, -125, 0), (-1.2, -3.5, 0, 2), (1.2, 3.5, 180, 2)]

kit.MATERIALS.update({
    'Decal': ('Decals', 0.0, 0.4, 0.0), 'Screen': ('Decals', 0.0, 0.5, 0.0), 'Rubber': ('Smooth', 1.0, 0.3, 0.0), 'Vinyl': ('Smooth', 1.0, 0.52, 0.0),
    'Visor': ('Smooth', 1.0, 0.97, 0.25), 'Steel': ('Metal', 0.8, 0.8, 1.0), 'Floor': ('Plaster', 3.0, 0.7, 0.0), 'Glove': ('Leather', 0.07, 0.4, 0.0), 'Foam': ('Plaster', 0.3, 0.05, 0.0),
})
PICTURES = ('Decal', 'Screen')
STRONG = {'Glow': 6.0, 'Screen': 1.6}  # how brightly lamps shine in Blender

YELLOW, BLACK, WHITE, GREY, DARK, STEEL = '#f2b705', '#17181a', '#eceef0', '#8d9296', '#2b2e33', '#a9adb2'
SKIN = '#dd9a2e'  # the dummies'


def image(name, color=True):
    for folder in (OUT, HEIST, WORK):
        path = os.path.join(folder, name + '.png')
        if os.path.exists(path):
            im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
            im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
            im.alpha_mode = 'CHANNEL_PACKED'
            return im


plain = kit.material


def material(name):
    m = bpy.data.materials.get(name)
    if m:
        return m
    if name not in PICTURES:
        m = plain(name)
        if name == 'Glow':
            [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0].inputs['Emission Strength'].default_value = STRONG['Glow']
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Roughness'].default_value = 0.5
    im = image('Decals')
    if im:
        t = n.new('ShaderNodeTexImage'); t.image = im
        if name == 'Screen':
            l.new(t.outputs['Color'], b.inputs['Emission Color'])
            b.inputs['Emission Strength'].default_value, b.inputs['Base Color'].default_value = STRONG['Screen'], (0.01, 0.01, 0.01, 1)
        else:
            l.new(t.outputs['Color'], b.inputs['Base Color'])
    return m


kit.image, kit.material = image, material

fonts = {}


def letters(m, words, c, size, mat, col, deep=0.002, rot=(90, 0, 0), font='Outfit-SemiBold', align='CENTER', fine=3, **k):
    """Raised letters in one of the game's own fonts. As turned by default they are read from the front (-y)."""
    f = fonts.get(font)
    try:
        f and f.name
    except ReferenceError:
        f = None
    if not f:
        f = fonts[font] = bpy.data.fonts.load(os.path.join(FONTS, font + '.ttf'))
    cu = bpy.data.curves.new('t', 'FONT')
    cu.body, cu.size, cu.extrude, cu.font = words, size, deep, f
    cu.align_x, cu.align_y, cu.resolution_u = align, 'CENTER', fine
    m.add_mesh(kit.evaluated(kit.temp(cu)), mat, col, at(c, rot), smooth=30, **k)


def marker(m, c, r, mat='Paint', rot=(0, 0, 0), h=0.002, colors=(BLACK, YELLOW), rim=0.0, seg=32, **k):
    """The mark crash labs stick on everything: a disc in quarters. It lies flat, facing up, unless turned."""
    w = at(c, rot)
    if rim:
        m.cyl((0, 0, 0), r + rim, h, mat, WHITE, seg=seg, **k) if False else m.slab([(math.cos(a) * (r + rim), math.sin(a) * (r + rim)) for a in (i * 2 * math.pi / seg for i in range(seg))], h * 0.6, mat, WHITE, w, **k)
    for q in range(4):
        n = seg // 4
        m.slab([(0, 0)] + [(math.cos(a) * r, math.sin(a) * r) for a in (math.pi / 2 * (q + i / n) for i in range(n + 1))], h, mat, colors[q % 2], w, **k)


def stuck(m, on, c, way, r, colors=(BLACK, YELLOW), mat='Paint', lift=0.0012, spin=0, seg=32, **k):
    """The same mark as a sticker: it follows the surface of what was built last with the part and material `on`. It is
    looked for from c, the way it says, so c has to be outside."""
    from mathutils.bvhtree import BVHTree
    b = m.bins[on]
    tree = BVHTree.FromPolygons([Vector(v) for v in b['v']], [tuple(f) for f in b['f']])
    c, way = Vector(c), Vector(way).normalized()
    q = way.to_track_quat('-Z', 'Y') @ Matrix.Rotation(math.radians(spin), 3, 'Z').to_quaternion()
    middle = tree.ray_cast(c, way)[3]
    if middle is None: raise ValueError(f'nothing to stick a mark on at {tuple(c)}')
    rings, n = 5, seg // 4
    def spot(rad, a):
        p = c + q @ Vector((math.cos(a) * rad, math.sin(a) * rad, 0))
        hit, nor, _, far = tree.ray_cast(p, way)
        if hit is None or far > middle + r: return p + way * (middle + r * 0.3)
        return hit + (nor if nor.dot(way) < 0 else -nor) * lift
    for quarter in range(4):
        bm = kit.bmesh.new()
        grid = [[bm.verts.new(spot(r * i / rings, math.pi / 2 * (quarter + j / n))) for j in range(n + 1)] for i in range(1, rings + 1)]
        tip = bm.verts.new(spot(0, 0))
        for j in range(n): bm.faces.new((tip, grid[0][j], grid[0][j + 1]))
        for a, d in zip(grid, grid[1:]):
            for j in range(n): bm.faces.new((a[j], d[j], d[j + 1], a[j + 1]))
        bm.normal_update()
        if sum(f.normal.dot(way) for f in bm.faces) > 0:
            for f in bm.faces: f.normal_flip()
        m.add(bm, mat, colors[quarter % 2], smooth=60, **k)


def rested(objects):
    """Writes every vertex's place into two more sets of texture coordinates, so the shader can tell where on the body a wound is
    however the bones have moved it: x and height in the second, depth in the third, as Unity counts them."""
    for o in objects:
        me = o.data
        p = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', p)
        i = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', i)
        p = p.reshape(-1, 3)[i]
        for name, uv in (('RestA', np.stack([-p[:, 0], p[:, 2]], 1)), ('RestB', np.stack([-p[:, 1], p[:, 1] * 0], 1))):
            me.uv_layers.new(name=name).data.foreach_set('uv', uv.astype(np.float32).ravel())
        me.uv_layers['UVMap'].active_render = True
        me.uv_layers.active = me.uv_layers['UVMap']
