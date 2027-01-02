"""Small Town's workbench: Dumpster Dive's (../DumpsterDive/base.py) with the materials of a model railway.

The town is measured in its own metres (a door is 3 high) and a spot (x, y) of it, x east and y north, at height z is at (-x, -y, z)
here: T() turns one into the other. A model's front looks along -y, its right hand is at -x. One material does for everything
(TownSolid.shader). What a vertex carries besides its place and normal:
    colour  as picked by eye                         alpha  how much light gets there (0 dark corner, 1 open)
    uv      metres along and up it, for bricks, boards and tiles
    uv2     what it is made of (KINDS), and how much it shines
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('TOWN_WORK', os.path.join(HERE, 'work'))
os.environ['DUMP_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'DumpsterDive'))
sys.dont_write_bytecode = True
import base
from base import *

HERE = os.path.dirname(os.path.abspath(__file__))  # base has one too
kit.OUT = base.OUT = OUT = os.path.join(kit.ROOT, 'Assets', 'Resources', 'SmallTown')
os.makedirs(OUT, exist_ok=True)
os.makedirs(WORK, exist_ok=True)

# What TownSolid.shader calls each material, and how much it shines unless told otherwise.
KINDS.clear()
KINDS.update({'Plain': (0, 0.45), 'Metal': (1, 0.65), 'Card': (2, 0.12), 'Wood': (3, 0.2), 'Plaster': (4, 0.06), 'Cloth': (5, 0.04), 'Skin': (6, 0.35), 'Flock': (7, 0.02),
              'Glass': (8, 0.95), 'Glow': (9, 0.0), 'Stone': (10, 0.12), 'Ground': (11, 0.1), 'Leaf': (12, 0.05), 'Brick': (13, 0.12), 'Boards': (14, 0.2), 'Tiles': (15, 0.25), 'Gem': (16, 0.95)})
kit.MATERIALS.clear()
kit.MATERIALS.update({k: ('', 0.0, 0.3, 0.0) for k in KINDS})
kit.rgb = (lambda plain: lambda h: tuple(h) if not isinstance(h, str) else plain(h))(kit.rgb)

TOWN = json.load(open(os.path.join(HERE, 'town.json')))
rgb, shade = kit.rgb, kit.shade


def T(x, y, z=0.0):
    return Vector((-x, -y, z))


def spun(turn):
    """How something that faces `turn` degrees (0 north, 90 east) in the town is turned here."""
    return kit.turn(0, 0, -turn)


def put(x, y, turn=0.0, z=0.0, size=1.0):
    return Matrix.Translation(T(x, y, z)) @ spun(turn) @ kit.scale(size)


def chance(*seed):
    """Something from 0 to 1 that is always the same for the same numbers."""
    v = 0.37
    for s in seed:
        v = math.sin(v * 91.7 + s * 12.9898 + 4.1) * 43758.5453
        v -= math.floor(v)
    return v


def pick(options, *seed):
    return options[int(chance(*seed) * len(options)) % len(options)]


def worn(col, spread=0.08, size=0.8, seed=0, dirt=0.0, dirt_col='#5b4d3c', dirt_high=1.2):
    """A paint that isn't the same everywhere: patchy, and dirty towards the ground."""
    def paint(v):
        n = rough(v, size, seed)
        c = tuple(q * (1 + spread * n) for q in rgb(col))
        if dirt > 0:
            c = mix(c, dirt_col, dirt * min(1.0, max(0.0, 1.0 - v.z / dirt_high) + 0.2 * max(0.0, n)))
        return c
    return paint


class Piece(base.Piece):
    def quads(self, quads, mat, col, uv=None, smooth=1, **k):
        """Many four-cornered pieces at once: each a list of corners, anticlockwise from the front. uv: the same for their textures."""
        v, f, t = [], [], []
        for i, q in enumerate(quads):
            f.append(tuple(range(len(v), len(v) + len(q)))); v += [Vector(p) for p in q]
            if uv: t += uv[i]
        self.mesh(v, f, mat, col, smooth=smooth, uvs=t or None, **k)

    def mesh(self, verts, faces, mat, col, smooth=40, m=None, uvs=None, **k):
        """What's there from behind as well gets corners of its own for that: no two faces can have the same ones."""
        seen, front, back = set(), [], []
        for f in faces: (back if frozenset(f) in seen else front).append(f); seen.add(frozenset(f))
        super().mesh(verts, front, mat, col, smooth, m, uvs, **k)
        for f in back:
            q = [Vector(verts[i]) for i in f]; out = (q[1] - q[0]).cross(q[2] - q[0]).normalized() * 0.004  # not in the very same spot, or they fight
            super().mesh([v + out for v in q], [tuple(range(len(q)))], mat, col, smooth, m, [uvs[i] for i in f] if uvs else None, **k)

    def block(self, x0, y0, x1, y1, z0, z1, mat, col, bevel=0.05, cuts=0, **k):
        """A box in the town's own directions."""
        self.box(T((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), (abs(x1 - x0), abs(y1 - y0), z1 - z0), mat, col, bevel=bevel, cuts=cuts, **k)


def material(name):
    """Something like TownSolid.shader, for pictures only."""
    mt = bpy.data.materials.get(name)
    if mt:
        return mt
    mt = bpy.data.materials.new(name)
    mt.use_nodes = True
    n, l = mt.node_tree.nodes, mt.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    out = col.outputs['Color']
    if name in ('Brick', 'Tiles', 'Boards'):
        uv = n.new('ShaderNodeUVMap'); uv.uv_map = 'UVMap'
        t = n.new('ShaderNodeTexBrick'); l.new(uv.outputs[0], t.inputs['Vector'])
        t.inputs['Scale'].default_value = 1.0
        t.inputs['Brick Width'].default_value, t.inputs['Row Height'].default_value = {'Brick': (0.62, 0.22), 'Tiles': (0.62, 0.55), 'Boards': (90.0, 0.42)}[name]
        t.inputs['Mortar Size'].default_value = 0.02
        t.inputs['Color1'].default_value = (1, 1, 1, 1); t.inputs['Color2'].default_value = (0.75, 0.75, 0.75, 1); t.inputs['Mortar'].default_value = (0.45, 0.45, 0.45, 1)
        mul = n.new('ShaderNodeVectorMath'); mul.operation = 'MULTIPLY'; l.new(out, mul.inputs[0]); l.new(t.outputs['Color'], mul.inputs[1]); out = mul.outputs[0]
    dim = n.new('ShaderNodeVectorMath'); dim.operation = 'SCALE'; l.new(out, dim.inputs[0])
    dark = n.new('ShaderNodeMapRange'); dark.inputs['To Min'].default_value = 0.25; l.new(col.outputs['Alpha'], dark.inputs[0]); l.new(dark.outputs[0], dim.inputs['Scale'])
    l.new(dim.outputs[0], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = 1 - KINDS[name][1] * 0.85
    b.inputs['Metallic'].default_value = 0.8 if name == 'Metal' else 0.0
    if name == 'Glow':
        l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 3
    if name in ('Skin', 'Leaf'):
        b.inputs['Subsurface Weight'].default_value = 0.2
    if name == 'Glass':
        b.inputs['Alpha'].default_value = 0.35
    if name in ('Flock', 'Ground', 'Leaf', 'Plaster', 'Stone', 'Wood'):
        tex = n.new('ShaderNodeTexNoise'); tex.inputs['Scale'].default_value = {'Flock': 9, 'Ground': 6, 'Leaf': 7, 'Wood': 3}.get(name, 5)
        bump = n.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = {'Leaf': 0.9, 'Flock': 0.8, 'Ground': 0.8}.get(name, 0.3); bump.inputs['Distance'].default_value = 0.12
        geo = n.new('ShaderNodeTexCoord'); l.new(geo.outputs['Object'], tex.inputs['Vector']); l.new(tex.outputs[0], bump.inputs['Height']); l.new(bump.outputs[0], b.inputs['Normal'])
    return mt


kit.material = base.material = material


def send(name, *models):
    """Into the game's folder it goes."""
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    obs = [root]
    for p in models:
        for o in p.objects(parent=False)[1]:
            o.parent = root
            obs.append(o)
    kit.export(name, obs)
    print(name, sum(p.faces() for p in models), 'triangles,', round(os.path.getsize(os.path.join(OUT, name + '.fbx')) / 1e6, 2), 'MB', flush=True)


def look(models, name, eye, to, wide=50, size=(1200, 760), samples=24, lamp=(0.45, -0.35, 0.82), power=3.2, world=0.35, hide=()):
    """A quick picture into the work folder. eye and to: spots of the town."""
    obs = [o for p in models for o in p.objects(show=True)[1]]
    for o in list(obs):
        if any(o.name.startswith(h) for h in hide):
            obs.remove(o); bpy.data.objects.remove(o)
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.location, cam.data.angle, cam.data.clip_end, cam.data.clip_start = T(*eye), math.radians(wide), 900, 0.05
    cam.rotation_euler = (T(*to) - T(*eye)).to_track_quat('-Z', 'Y').to_euler()
    l = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sc.collection.objects.link(l)
    l.data.energy, l.data.color, l.data.angle = power, (1.0, 0.9, 0.76), 0.06
    l.rotation_euler = T(*lamp).to_track_quat('Z', 'Y').to_euler()
    w = sc.world = bpy.data.worlds.new('w'); w.use_nodes = True
    bg = [x for x in w.node_tree.nodes if x.type == 'BACKGROUND'][0]; bg.inputs[0].default_value = (0.55, 0.66, 1.0, 1); bg.inputs[1].default_value = world
    sc.render.engine = 'CYCLES'; sc.cycles.samples, sc.cycles.use_denoising = samples, True
    try: sc.cycles.denoiser = 'OPENIMAGEDENOISE'
    except TypeError: sc.cycles.use_denoising = False
    sc.render.resolution_x, sc.render.resolution_y = size
    sc.view_settings.view_transform = 'AgX'
    sc.render.filepath = os.path.join(WORK, name + '.png')
    bpy.ops.render.render(write_still=True)
    for o in (cam, l): bpy.data.objects.remove(o)
    return obs
