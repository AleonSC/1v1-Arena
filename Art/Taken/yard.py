"""Taken's workbench: Dumpster Dive's (../DumpsterDive/base.py) with other materials, and a way to bring in models from the Model-Storage
repository.

A spot (x, y, z) of the farm is at (-x, -z, y) here: G() turns one into the other. A model's front looks along -y, its right hand
is at -x. One material does for everything (TakenSolid.shader). What a vertex carries besides its place and normal:
    colour  as picked by eye                         alpha  how much light gets there (0 dark corner, 1 open)
    uv      x: how much it sways, y: spare           uv2    what it is made of (KINDS), and how much it shines
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('TAKEN_WORK', os.path.join(HERE, 'work'))
os.environ['DUMP_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'DumpsterDive'))
sys.dont_write_bytecode = True
import base
from base import *

HERE = os.path.dirname(os.path.abspath(__file__))  # base has one too
kit.OUT = base.OUT = OUT = os.path.join(kit.ROOT, 'Assets', 'Resources', 'Taken')
os.makedirs(OUT, exist_ok=True)

# What TakenSolid.shader calls each material, and how much it shines unless told otherwise.
KINDS.clear()
KINDS.update({'Plain': (0, 0.35), 'Metal': (1, 0.6), 'Paint': (2, 0.25), 'Wood': (3, 0.12), 'Hay': (4, 0.05), 'Cloth': (5, 0.05), 'Skin': (6, 0.35), 'Hide': (7, 0.15),
              'Glass': (8, 0.92), 'Glow': (9, 0.0), 'Stone': (10, 0.1), 'Earth': (11, 0.08), 'Leaf': (12, 0.25), 'Rust': (13, 0.2), 'Tin': (14, 0.45), 'Hull': (15, 0.8), 'Team': (16, 0.2), 'Check': (17, 0.05)})
kit.MATERIALS.clear()
kit.MATERIALS.update({k: ('', 0.0, 0.3, 0.0) for k in KINDS})


class Piece(base.Piece):
    def mesh(self, verts, faces, *a, **k):
        """As it was, but a face may also be given both ways round, to be seen from both sides."""
        one, two, seen = [], [], set()
        for f in faces:
            (two if frozenset(f) in seen else one).append(f); seen.add(frozenset(f))
        for part in (one, two):
            if part:
                used = sorted({i for f in part for i in f}); new = {i: n for n, i in enumerate(used)}
                uvs = k.get('uvs')
                super().mesh([verts[i] for i in used], [tuple(new[i] for i in f) for f in part], *a, **{**k, **({'uvs': [uvs[i] for i in used]} if uvs else {})})


FARM = json.load(open(os.path.join(HERE, 'farm.json')))
STORAGE = os.environ.get('MODEL_STORAGE', os.path.join(kit.ROOT, '..', 'Model-Storage'))

RED, RED_DARK, CREAM, BOARD, BOARD_DARK, STRAW, STRAW_DARK, IRON, STEEL, GRASS, SOIL = \
    '#8e2f26', '#5f211c', '#d9d2c0', '#8b7862', '#5c4d3e', '#d3b05f', '#9a7a3a', '#3c4146', '#a3abb0', '#4f6b3a', '#6f5a41'


def spun(turn):
    """How something that faces `turn` degrees (0 north, 90 east) on the farm is turned here."""
    return kit.turn(0, 0, -turn)


def put(x, z, turn=0.0, y=0.0, size=1.0):
    return Matrix.Translation(G(x, y, z)) @ spun(turn) @ kit.scale(size)


def chance(*seed):
    """Something from 0 to 1 that is always the same for the same numbers."""
    v = 0.37
    for s in seed:
        v = math.sin(v * 91.7 + s * 12.9898 + 4.1) * 43758.5453
        v -= math.floor(v)
    return v


def worn(col, spread=0.10, size=0.5, seed=0, dirt=0.0, dirt_col='#4a4034', dirt_high=0.5):
    """A paint that isn't the same everywhere: patchy, and dirty towards the ground."""
    def paint(v):
        n = rough(v, size, seed)
        c = tuple(q * (1 + spread * n) for q in kit.rgb(col) if True)
        if dirt > 0:
            c = mix(c, dirt_col, dirt * min(1.0, max(0.0, 1.0 - v.z / dirt_high) + 0.25 * max(0.0, n)))
        return c
    return paint


WORDS = (('Planks', 'Wood'), ('Wood', 'Wood'), ('Bark', 'Wood'), ('Shingles', 'Wood'), ('Metal', 'Metal'), ('Paint', 'Paint'), ('Fabric', 'Cloth'), ('Carpet', 'Cloth'), ('Glow', 'Glow'),
         ('Glass', 'Glass'), ('Water', 'Glass'), ('Cobblestone', 'Stone'))


def stored(path, looks=None, m=None, part=None, into=None, skip=(), tint=1.0, thin=1.0):
    """A model from the storage repository, in our own materials. looks: what a material there becomes here, as (kind, colour), by the
    start of its name; the ones named after their colour (Wood 5F4029) needn't be in it. Moved so that it stands on the middle of its feet."""
    name = path.split('/')[-1]
    f = os.path.join(STORAGE, 'Assets', 'Models', *path.split('/'), name + '.fbx')
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=f)
    bpy.context.view_layer.update()
    new = [o for o in bpy.data.objects if o not in before]
    p = into or Piece(name)
    old = p.part
    if part:
        p.part = part
    meshes = [o for o in new if o.type == 'MESH' and not any(o.name.startswith(s) for s in skip)]
    if thin < 1:  # with fewer faces
        for o in meshes:
            d = o.modifiers.new('thin', 'DECIMATE'); d.ratio = thin
        bpy.context.view_layer.update()
        dg = bpy.context.evaluated_depsgraph_get()
        for o in meshes:
            me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); o.modifiers.clear(); o.data = me
    pts = [o.matrix_world @ v.co for o in meshes for v in o.data.vertices]
    lo, hi = Vector(map(min, zip(*pts))), Vector(map(max, zip(*pts)))
    rest = Matrix.Translation((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z))
    for o in meshes:
        flip = o.matrix_world.determinant() < 0
        groups = {}
        for q in o.data.polygons:
            mt = o.data.materials[q.material_index].name if o.data.materials and o.data.materials[q.material_index] else ''
            kind, col = 'Plain', '#808080'
            words = mt.split()
            for w, k in WORDS:
                if mt.startswith(w):
                    kind = k
            for w in words:
                if len(w) == 6 and all(ch in '0123456789ABCDEF' for ch in w):
                    col = '#' + w.lower()
            for start, look in (looks or {}).items():
                if mt.startswith(start):
                    kind, col = look
            groups.setdefault((kind, col), []).append(q)
        w = rest @ o.matrix_world
        for (kind, col), faces in groups.items():
            bm = bmesh.new()
            made = {}
            for q in faces:
                vs = []
                for i in q.vertices:
                    if i not in made:
                        made[i] = bm.verts.new(w @ o.data.vertices[i].co)
                    vs.append(made[i])
                if len(set(vs)) < 3:
                    continue
                try:
                    bm.faces.new(list(reversed(vs)) if flip else vs)
                except ValueError:
                    pass
            bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0004)
            paint = col if callable(col) else worn(kit.shade(col, tint) if tint != 1 else col, 0.07, 0.35)
            p.add(bm, kind, paint, m, smooth=38)
    for o in new:
        bpy.data.objects.remove(o)
    p.part = old
    return p


kit.rgb = (lambda plain: lambda h: tuple(h) if not isinstance(h, str) else plain(h))(kit.rgb)

TEAM = (0.22, 0.5, 1.1)  # whose colours the pictures are in
TEAM_GLOW = (1.0, 0.22, 0.05)


def material(name):
    """Something like TakenSolid.shader, for pictures only."""
    mt = bpy.data.materials.get(name)
    if mt:
        return mt
    mt = bpy.data.materials.new(name)
    mt.use_nodes = True
    n, l = mt.node_tree.nodes, mt.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    shade = n.new('ShaderNodeVectorMath'); shade.operation = 'SCALE'
    l.new(col.outputs['Color'], shade.inputs[0])
    dark = n.new('ShaderNodeMapRange'); dark.inputs['To Min'].default_value = 0.2
    l.new(col.outputs['Alpha'], dark.inputs[0]); l.new(dark.outputs[0], shade.inputs['Scale'])
    out = shade.outputs[0]
    if name == 'Check':  # squares of cloth, 5 cm across, by the texture coordinates
        uv = n.new('ShaderNodeUVMap'); uv.uv_map = 'UVMap'; sep = n.new('ShaderNodeSeparateXYZ'); l.new(uv.outputs[0], sep.inputs[0])
        total = n.new('ShaderNodeMath'); total.operation = 'ADD'
        for i in (0, 1):
            wave = n.new('ShaderNodeMath'); wave.operation = 'PINGPONG'; wave.inputs[1].default_value = 0.026; l.new(sep.outputs[i], wave.inputs[0])
            cut = n.new('ShaderNodeMath'); cut.operation = 'GREATER_THAN'; cut.inputs[1].default_value = 0.013; l.new(wave.outputs[0], cut.inputs[0]); l.new(cut.outputs[0], total.inputs[i])
        less = n.new('ShaderNodeMapRange'); less.inputs['From Max'].default_value = 2; less.inputs['To Min'].default_value = 1.0; less.inputs['To Max'].default_value = 0.16; l.new(total.outputs[0], less.inputs[0])
        cloth = n.new('ShaderNodeVectorMath'); cloth.operation = 'SCALE'; l.new(out, cloth.inputs[0]); l.new(less.outputs[0], cloth.inputs['Scale']); out = cloth.outputs[0]
    if name == 'Hide':  # patches
        tex = n.new('ShaderNodeTexNoise'); tex.inputs['Scale'].default_value = 1.6; tex.inputs['Detail'].default_value = 1; geo_ = n.new('ShaderNodeTexCoord'); l.new(geo_.outputs['Object'], tex.inputs['Vector'])
        cut = n.new('ShaderNodeMapRange'); cut.inputs['From Min'].default_value, cut.inputs['From Max'].default_value, cut.inputs['To Min'].default_value = 0.50, 0.52, 0.08; l.new(tex.outputs[0], cut.inputs[0])
        coat = n.new('ShaderNodeVectorMath'); coat.operation = 'SCALE'; l.new(out, coat.inputs[0]); l.new(cut.outputs[0], coat.inputs['Scale']); out = coat.outputs[0]
    if name in ('Team', 'Check'):
        two = n.new('ShaderNodeVectorMath'); two.operation = 'MULTIPLY'; two.inputs[1].default_value = TEAM
        l.new(out, two.inputs[0]); out = two.outputs[0]
    l.new(out, b.inputs['Base Color'])
    shine = KINDS[name][1]
    b.inputs['Roughness'].default_value = 1 - shine * 0.85
    b.inputs['Metallic'].default_value = {'Metal': 0.8, 'Hull': 0.85, 'Tin': 0.7, 'Rust': 0.3}.get(name, 0.0)
    if name in ('Glow',):
        l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 4
        # pink stands for the player's own colour, light blue for the beam's
        hue = n.new('ShaderNodeSeparateColor'); l.new(col.outputs['Color'], hue.inputs[0])
        less = n.new('ShaderNodeMath'); less.operation = 'SUBTRACT'; l.new(hue.outputs[0], less.inputs[0]); l.new(hue.outputs[1], less.inputs[1])
        sure = n.new('ShaderNodeMath'); sure.operation = 'MULTIPLY'; l.new(less.outputs[0], sure.inputs[0]); l.new(hue.outputs[2], sure.inputs[1])
        both = n.new('ShaderNodeMath'); both.operation = 'GREATER_THAN'; both.inputs[1].default_value = 0.9; l.new(sure.outputs[0], both.inputs[0])
        own = n.new('ShaderNodeMix'); own.data_type = 'RGBA'; own.inputs['B'].default_value = (*TEAM_GLOW, 1); l.new(col.outputs['Color'], own.inputs['A']); l.new(both.outputs[0], own.inputs['Factor'])
        l.new(own.outputs['Result'], b.inputs['Emission Color'])
    if name in ('Skin', 'Leaf'):
        b.inputs['Subsurface Weight'].default_value = 0.2
    if name == 'Glass':
        b.inputs['Alpha'].default_value = 0.6
    if name in ('Wood', 'Hay', 'Earth', 'Stone', 'Cloth', 'Rust', 'Check'):
        tex = n.new('ShaderNodeTexNoise'); tex.inputs['Scale'].default_value = {'Earth': 5, 'Hay': 45}.get(name, 18)
        if name == 'Wood':
            stretch = n.new('ShaderNodeMapping'); stretch.inputs['Scale'].default_value = (1, 1, 0.12)
        bump = n.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = 0.35; bump.inputs['Distance'].default_value = 0.02
        geo = n.new('ShaderNodeTexCoord')
        if name == 'Wood':
            l.new(geo.outputs['Object'], stretch.inputs[0]); l.new(stretch.outputs[0], tex.inputs['Vector'])
        else:
            l.new(geo.outputs['Object'], tex.inputs['Vector'])
        l.new(tex.outputs[0], bump.inputs['Height']); l.new(bump.outputs[0], b.inputs['Normal'])
    return mt


kit.material = base.material = material


def show(p, name, view=(0.7, -1, 0.45), size=(700, 560), samples=10, **k):
    """A quick picture of one model in the work folder."""
    obs = p.objects(show=True)[1]
    kit.picture(os.path.join(WORK, name + '.png'), obs, size=size, view=view, samples=samples, world=k.pop('world', 0.9), **k)
    for o in obs:
        bpy.data.objects.remove(o)
