"""Hush's workbench: Heist's (../Heist/kit.py) by way of Masquerade's (../Masquerade/base.py), and a way to fetch models from
the Model-Storage repository, which much of the station, the train and everybody in it are made from.

Same axes: z is up, a model's front looks along -y. A spot (x, z) in Unity's station is at (-x, -z) here: see spot().
"""
import importlib.util, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('HUSH_WORK', os.path.join(HERE, 'work'))
# A checkout of github.com/AleonSC/Model-Storage, with its large files.
STORE = os.environ.get('MODEL_STORAGE', os.path.join(HERE, '..', '..', '..', 'model-storage')) + '/Assets/Models/'
os.environ['MASKED_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
_ = importlib.util.spec_from_file_location('masked', os.path.join(HERE, '..', 'Masquerade', 'base.py'))
masked = sys.modules['masked'] = importlib.util.module_from_spec(_); _.loader.exec_module(masked)
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, turn, move, scale, rgb, shade
from masked import finish, spot, ramp

HEIST = masked.HEIST
kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'Hush')
os.makedirs(OUT, exist_ok=True); os.makedirs(WORK, exist_ok=True)

# HushLook.cs has the same table.
kit.MATERIALS.update({
    'Wall': ('Tile', 1.0, 0.72, 0.0), 'Floor': ('Tile', 2.4, 0.74, 0.0), 'Dots': ('Dots', 0.6, 0.35, 0.0), 'Steel': ('Metal', 0.9, 0.55, 0.85),
    'Concrete': ('Concrete', 3.0, 0.2, 0.0), 'Picture': ('Posters', 0.0, 0.55, 0.0), 'Suit': ('Smooth', 1.0, 0.5, 0.0), 'Night': ('Smooth', 1.0, 0.0, 0.0),
})
GREEN, DARKGREEN, CREAM, BLUE, YELLOW, IRON, INK = '#2f7d62', '#24513f', '#d9d6c9', '#28549a', '#f2b93b', '#3a3d42', '#17181b'

# The floor plan, in metres: Sim/Station.cs has the same numbers.
EDGE, LONG, CEILING, TUNNEL, ENDWALL = 6.6, 22.0, 3.9, 10.2, 22.3
PILLAR_X, PILLAR_HALF, PILLAR_Z = 3.3, 0.38, (-16, -10.5, -5, 5, 10.5, 16)
STAIRS_AT, STAIRS_HALF, STAIRS_WIDE, STEEP = 11.6, 3.0, 1.35, 0.66
MACHINE, BENCHES, BINS = 8.16, ((3.3, 1, 7.75), (-3.3, -1, -7.75), (-3.3, -1, 13.25), (3.3, 1, -13.25)), ((3.3, 9.81), (-3.3, -9.81), (-3.3, 11.19), (3.3, -11.19))
LAMP_HIGH = 2.85
LAMPS = [(s * 4.9, z) for z in (-13.3, -7.9, -2.6, 2.6, 7.9, 13.3) for s in (-1, 1)] + [(0, z) for z in (-18.6, -4.6, 4.6, 18.6)]
TRACK = 8.04  # the middle of each train


def stand(x, z, face=0.0, h=0.0, size=1):
    """Puts a model there. face: which way its front looks, in degrees from Unity's +z to the right."""
    return at((-x, -z, h), (0, 0, -face), size)


class Model(masked.Model):
    pass


# ---------------------------------------------------------------- models from Model-Storage

KINDS = {'Paint': 'Paint', 'Metal': 'Steel', 'Metallic': 'Metal', 'Glow': 'Glow', 'Glass': 'Glass', 'Fabric': 'Fabric', 'Dots': 'Dots', 'Wood': 'Wood', 'Concrete': 'Concrete', 'Tiles': 'Wall', 'Dirt': 'Concrete', 'Carpet': 'Fabric'}


def fetch(path, only=None, name=None, how=None, smooth=40, **k):
    """A model from the store, such as 'Custom Story Maker/Vending machine'. only(low, high, material): which loose pieces to keep.
    how(material): (kind, colour) for materials whose names don't say, or None to leave them out."""
    m = Model(name or path.split('/')[-1])
    file = os.path.join(STORE, path, 'Source~', path.split('/')[-1] + '.blend')
    with bpy.data.libraries.load(file) as (src, dst): dst.objects = src.objects
    got = [o for o in dst.objects if o]
    for o in got: bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.update()
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    for o in got:
        if o.type not in ('MESH', 'FONT') or o.hide_render: continue
        e = o.evaluated_get(dg)
        whole = bmesh.new(); me = bpy.data.meshes.new_from_object(e, depsgraph=dg); whole.from_mesh(me)
        whole.transform(o.matrix_world)
        if o.matrix_world.determinant() < 0: bmesh.ops.reverse_faces(whole, faces=whole.faces)
        mats = [x.name for x in me.materials] or ['Paint FFFFFF']
        drop = []
        if only:
            whole.verts.ensure_lookup_table(); seen = set()
            for v in whole.verts:
                if v.index in seen: continue
                stack, piece = [v], []
                seen.add(v.index)
                while stack:
                    x = stack.pop(); piece.append(x)
                    for y in (q.other_vert(x) for q in x.link_edges):
                        if y.index not in seen: seen.add(y.index); stack.append(y)
                if not piece[0].link_faces: continue
                lo = Vector([min(p.co[i] for p in piece) for i in range(3)]); hi = Vector([max(p.co[i] for p in piece) for i in range(3)])
                if not only(lo, hi, mats[piece[0].link_faces[0].material_index]): drop += piece
            bmesh.ops.delete(whole, geom=drop, context='VERTS')
        for i, mat in enumerate(mats):
            if not any(f.material_index == i for f in whole.faces): continue
            part = whole.copy()
            bmesh.ops.delete(part, geom=[f for f in part.faces if f.material_index != i], context='FACES')
            word = re.match(r'(\w+) ([0-9A-F]{6})', mat)
            kind = how(mat) if how else (KINDS[word[1]], '#' + word[2])
            if kind is None or kind[0] is None: part.free(); continue
            m.add(part, kind[0], kind[1], None, smooth, **k)
        whole.free(); bpy.data.meshes.remove(me)
    for o in got: bpy.data.objects.remove(o)
    return m


def recolour(model, colours):
    """Swaps colours: {'#c93a34': '#1d5a48'}."""
    swap = [(np.array(rgb(a)), rgb(b)) for a, b in colours.items()]
    for b in model.bins.values():
        for i, c in enumerate(b['c']):
            for a, new in swap:
                if abs(c[0] - a[0]) + abs(c[1] - a[1]) + abs(c[2] - a[2]) < 0.01: b['c'][i] = (*new, c[3])
    return model


# ---------------------------------------------------------------- materials, as Blender shows them

def image(name, color=True):
    for folder in (OUT, HEIST):
        path = os.path.join(folder, name + '.png')
        if os.path.exists(path):
            im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
            im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
            im.alpha_mode = 'CHANNEL_PACKED'
            return im


def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = masked.plain(name)
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = [x for x in n if x.type == 'VERTEX_COLOR'][0]
    if name == 'Picture':
        t = [x for x in n if x.type == 'TEX_IMAGE'][0]
        for k in list(b.inputs['Base Color'].links): l.remove(k)
        l.new(t.outputs['Color'], b.inputs['Base Color'])
    if name in ('Glow', 'Night'):
        l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 5 if name == 'Glow' else 0.5
    if name == 'Suit':  # see finish()
        def sums(op, a, v):
            x = n.new('ShaderNodeMath'); x.operation = op; l.new(a, x.inputs[0])
            if isinstance(v, (int, float)): x.inputs[1].default_value = v
            else: l.new(v, x.inputs[1])
            return x.outputs[0]
        metal = sums('GREATER_THAN', col.outputs['Alpha'], 0.5)
        low = sums('SUBTRACT', col.outputs['Alpha'], sums('MULTIPLY', metal, 0.51))
        l.new(metal, b.inputs['Metallic']); l.new(sums('ADD', sums('MULTIPLY', low, -1 / 0.48), 1.0), b.inputs['Roughness'])
        for k in list(b.inputs['Base Color'].links): l.remove(k)
        l.new(col.outputs['Color'], b.inputs['Base Color'])
    return m


kit.image, kit.material = image, material
