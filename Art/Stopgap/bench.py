"""Stopgap's workbench: Taken's (../Taken/yard.py, which brings Dumpster Dive's and Heist's along) with other materials.

A spot (x, y, z) of the canyon is at (-x, -z, y) here: G() turns one into the other. A model's front looks along -y, its right
hand is at -x. One material does for everything (GapSolid.shader). What a vertex carries besides its place and normal:
    colour  as picked by eye      alpha  how much light gets there (0 dark corner, 1 open)
    uv2     what it is made of (KINDS), and how much it shines
    uv      of wood: which way its grain runs, as Unity sees the mesh (0 x, 1 y, 2 z): see grain()
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('STOPGAP_WORK', os.path.join(HERE, 'work'))
os.environ['TAKEN_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Taken'))
sys.dont_write_bytecode = True
import yard
from yard import *

HERE = os.path.dirname(os.path.abspath(__file__))  # yard has one too
kit.OUT = base.OUT = OUT = os.path.join(kit.ROOT, 'Assets', 'Resources', 'Stopgap')
os.makedirs(OUT, exist_ok=True)
os.makedirs(WORK, exist_ok=True)

# What GapSolid.shader calls each material, and how much it shines unless told otherwise.
KINDS.clear()
KINDS.update({'Plain': (0, 0.35), 'Metal': (1, 0.6), 'Paint': (2, 0.4), 'Wood': (3, 0.15), 'Rubber': (4, 0.25), 'Cloth': (5, 0.05), 'Skin': (6, 0.35), 'Bark': (7, 0.05),
              'Glass': (8, 0.9), 'Glow': (9, 0.0), 'Stone': (10, 0.1), 'Sand': (11, 0.05), 'Leaf': (12, 0.25), 'Rust': (13, 0.2), 'Rock': (14, 0.1), 'Water': (15, 0.9), 'Shirt': (16, 0.1), 'Team': (17, 0.3)})
kit.MATERIALS.clear()
kit.MATERIALS.update({k: ('', 0.0, 0.3, 0.0) for k in KINDS})



def stored(*a, **k):
    """As in yard.py. Blender calls a second material of the same name 'Wood 5F4029.001', which wouldn't be read as a colour any more."""
    for m in [m for m in bpy.data.materials if m.name not in KINDS]:
        bpy.data.materials.remove(m)
    return yard.stored(*a, **k)


TEAMS = ((0.20, 0.55, 1.0), (1.0, 0.36, 0.22))  # whose colours the pictures are in: see Make.PlayerColors


def bounds(p):
    pts = [q for b in p.bins.values() for q in b['v']]
    return Vector(map(min, zip(*pts))), Vector(map(max, zip(*pts)))


def moved(p, m, part=None, name=None):
    """A copy somewhere else."""
    out = Piece(name or p.name)
    out.merge(p, m, part=part)
    return out


def loose(b):
    """The pieces of a mesh that don't touch: find(corner) -> which piece, and the lowest and highest corner of each."""
    root = list(range(len(b['v'])))

    def find(i):
        while root[i] != i:
            root[i] = root[root[i]]; i = root[i]
        return i
    for f in b['f']:
        for i in f[1:]:
            root[find(i)] = find(f[0])
    lo, hi = {}, {}
    for i, v in enumerate(b['v']):
        r = find(i)
        lo[r] = tuple(map(min, lo.get(r, v), v)); hi[r] = tuple(map(max, hi.get(r, v), v))
    return find, lo, hi


def grain(p):
    """Grain runs along a board: every loose piece of wood gets the number of its longest side."""
    for (_, mat), b in p.bins.items():
        if mat in ('Wood', 'Bark'):
            find, lo, hi = loose(b)
            way = {r: max(range(3), key=lambda k: hi[r][k] - lo[r][k]) for r in lo}
            b['uv'] = [(float(way[find(i)]), 0.0) for f in b['f'] for i in f]
    return p


def drop(p, gone):
    """Without the loose pieces for which gone(lowest corner, highest corner) is true."""
    for key, b in list(p.bins.items()):
        find, lo, hi = loose(b)
        out = {r for r in lo if gone(Vector(lo[r]), Vector(hi[r]))}
        if not out:
            continue
        keep = {i: n for n, i in enumerate(i for i in range(len(b['v'])) if find(i) not in out)}
        uv, c, g, s, fs, k = [], [], [], [], [], 0
        for f, sm in zip(b['f'], b['s']):
            if f[0] in keep:
                fs.append([keep[i] for i in f]); s.append(sm)
                uv += b['uv'][k:k + len(f)]; c += b['c'][k:k + len(f)]; g += p.gloss[key][k:k + len(f)]
            k += len(f)
        b['v'] = [v for i, v in enumerate(b['v']) if i in keep]
        b['e'] = {(keep[i], keep[j]) for i, j in b['e'] if i in keep and j in keep}
        b['f'], b['s'], b['uv'], b['c'], p.gloss[key] = fs, s, uv, c, g
        if not fs:
            del p.bins[key]; del p.gloss[key]
    return p


def turned(up, ahead):
    """Turns a stored model so that its `up` is the game's y and its `ahead` the game's z."""
    up, ahead = Vector(up), Vector(ahead)
    right = ahead.cross(up)
    a = Matrix((right, up, ahead))                       # stored to (right, up, ahead)
    b = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))      # and those to where the game's x, y and z are here
    return (b @ a).to_4x4()


def fit(p, name, half, up=(0, 0, 1), ahead=(0, -1, 0), own=None, middle=(0, 0, 0)):
    """Turned, and stretched so that it fills `half` to each side of the game's `middle`, which is what the rules believe it does
    (Sim/Junk.cs). own: how big the model is itself where that isn't what it seems, as (None or half, ...)."""
    p = moved(p, turned(up, ahead))
    lo, hi = bounds(p)
    size = (hi - lo) / 2
    size = Vector((size.x, size.z, size.y))              # as the game's x, y, z
    k = [h / (o if o else s) for h, s, o in zip(half, size, own or (None,) * 3)]
    m = Matrix.Translation(G(*middle)) @ Matrix.Diagonal((k[0], k[2], k[1], 1)) @ Matrix.Translation(-(lo + hi) / 2)
    return moved(p, m, part=name, name=name)


def material(name):
    """Something like GapSolid.shader, for pictures only."""
    mt = bpy.data.materials.get(name)
    if mt:
        return mt
    mt = bpy.data.materials.new(name)
    mt.use_nodes = True
    n, l = mt.node_tree.nodes, mt.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    out = col.outputs['Color']
    geo = n.new('ShaderNodeTexCoord')
    if name in ('Shirt', 'Team'):  # red: how much of the player's colour, green: how bright
        team = n.new('ShaderNodeObjectInfo')
        sep = n.new('ShaderNodeSeparateColor'); l.new(out, sep.inputs[0])
        two = n.new('ShaderNodeMix'); two.data_type = 'RGBA'
        two.inputs['A'].default_value = (0.75, 0.72, 0.62, 1)
        l.new(team.outputs['Color'], two.inputs['B'])
        l.new(sep.outputs[0], two.inputs['Factor'])
        out = two.outputs['Result']
        if name == 'Shirt':
            v = n.new('ShaderNodeTexVoronoi'); v.inputs['Scale'].default_value = 11
            l.new(geo.outputs['Object'], v.inputs['Vector'])
            cut = n.new('ShaderNodeMath'); cut.operation = 'LESS_THAN'; cut.inputs[1].default_value = 0.30
            l.new(v.outputs['Distance'], cut.inputs[0])
            fl = n.new('ShaderNodeMix'); fl.data_type = 'RGBA'; fl.inputs['B'].default_value = (0.95, 0.85, 0.55, 1)
            l.new(cut.outputs[0], fl.inputs['Factor']); l.new(out, fl.inputs['A'])
            out = fl.outputs['Result']
    if name in ('Rock', 'Sand', 'Wood', 'Bark', 'Stone', 'Paint'):  # patches, and layers that lie flat
        tex = n.new('ShaderNodeTexNoise'); tex.inputs['Scale'].default_value = {'Rock': 0.9, 'Sand': 1.5, 'Paint': 3}.get(name, 7); tex.inputs['Detail'].default_value = 6
        mp = n.new('ShaderNodeMapping')
        mp.inputs['Scale'].default_value = {'Rock': (0.25, 0.25, 2.2), 'Wood': (6, 0.6, 6), 'Bark': (5, 0.8, 5)}.get(name, (1, 1, 1))
        l.new(geo.outputs['Object'], mp.inputs[0]); l.new(mp.outputs[0], tex.inputs['Vector'])
        ramp = n.new('ShaderNodeMapRange'); ramp.inputs['From Min'].default_value, ramp.inputs['From Max'].default_value = 0.3, 0.7
        ramp.inputs['To Min'].default_value, ramp.inputs['To Max'].default_value = {'Rock': (0.55, 1.35), 'Sand': (0.8, 1.15), 'Paint': (0.85, 1.05)}.get(name, (0.6, 1.25))
        l.new(tex.outputs[0], ramp.inputs[0])
        mul = n.new('ShaderNodeVectorMath'); mul.operation = 'SCALE'
        l.new(out, mul.inputs[0]); l.new(ramp.outputs[0], mul.inputs['Scale'])
        out = mul.outputs[0]
        if name != 'Paint':
            bump = n.new('ShaderNodeBump'); bump.inputs['Strength'].default_value = {'Rock': 0.9}.get(name, 0.35); bump.inputs['Distance'].default_value = {'Rock': 0.15}.get(name, 0.02)
            l.new(tex.outputs[0], bump.inputs['Height']); l.new(bump.outputs[0], b.inputs['Normal'])
    shade = n.new('ShaderNodeVectorMath'); shade.operation = 'SCALE'
    l.new(out, shade.inputs[0])
    dark = n.new('ShaderNodeMapRange'); dark.inputs['To Min'].default_value = 0.25
    l.new(col.outputs['Alpha'], dark.inputs[0]); l.new(dark.outputs[0], shade.inputs['Scale'])
    l.new(shade.outputs[0], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = 1 - KINDS[name][1] * 0.85
    b.inputs['Metallic'].default_value = 0.8 if name == 'Metal' else 0.3 if name == 'Rust' else 0.0
    if name == 'Glow':
        l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 2
    if name == 'Skin':
        b.inputs['Subsurface Weight'].default_value = 0.15
    return mt


kit.material = base.material = yard.material = material
