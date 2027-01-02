"""The shop's workbench: Hush's (../Hush/base.py, for its way to fetch models from the Model-Storage repository), with the shop's
own materials and folder.

Same axes: z is up, a model's front looks along -y. A spot (x, z) in Unity's shop is at (-x, -z) here: see spot().
"""
import importlib.util, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('MART_WORK', os.path.join(HERE, 'work'))
os.environ['HUSH_WORK'] = WORK
_ = importlib.util.spec_from_file_location('hushed', os.path.join(HERE, '..', 'Hush', 'base.py'))
hushed = sys.modules['hushed'] = importlib.util.module_from_spec(_); _.loader.exec_module(hushed)
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, turn, move, scale, rgb, shade
from hushed import finish, spot, ramp, stand, fetch, recolour, STORE, HEIST
from plan import *
from textures import cell, PRINTED, ACROSS, GREEN, DARK, CREAM, YELLOW, INK
import hushed as _h

kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'ExpressLane')
os.makedirs(OUT, exist_ok=True); os.makedirs(WORK, exist_ok=True)
Model = _h.Model

# MartLook.cs has the same table.
kit.MATERIALS.update({
    'Floor': ('Vinyl', 1.0, 0.80, 0.0), 'Steel': ('Metal', 0.9, 0.55, 0.85), 'Picture': ('Posters', 0.0, 0.45, 0.0), 'Goods': ('Goods', 0.0, 0.5, 0.0),
    'Concrete': ('Concrete', 3.0, 0.2, 0.0), 'Outside': ('Smooth', 1.0, 0.0, 0.0), 'Ceiling': ('Vinyl', 2.4, 0.1, 0.0), 'Sign': ('Signs', 0.0, 0.45, 0.0),
})
_h.KINDS.update({'Planks': 'Wood', 'Brick': 'Concrete', 'Bark': 'Paint', 'Leaves': 'Paint', 'Dirt': 'Paint'})

MATT, CARD, PLASTIC, SHINY, TIN = finish(0.12), finish(0.38), finish(0.6), finish(0.85), finish(0.62, True)


def image(name, color=True):
    path = os.path.join(OUT, name + '.png')
    if not os.path.exists(path): path = os.path.join(HEIST, name + '.png')
    if not os.path.exists(path): return None
    im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
    im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
    im.alpha_mode = 'CHANNEL_PACKED'
    return im


def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = _h.masked.plain(name) if name != 'Goods' else kit_goods()
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = [x for x in n if x.type == 'VERTEX_COLOR'][0]
    if name in ('Picture', 'Sign'):
        t = [x for x in n if x.type == 'TEX_IMAGE'][0]
        for k in list(b.inputs['Base Color'].links): l.remove(k)
        l.new(t.outputs['Color'], b.inputs['Base Color'])
    if name in ('Glow', 'Outside'): l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 5 if name == 'Glow' else 1
    return m


def kit_goods():
    """The label times the colour of the corner; its alpha says how shiny it is and whether it's metal: see finish()."""
    m = bpy.data.materials.new('Goods'); m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    t = n.new('ShaderNodeTexImage'); t.image = image('Goods')
    mix = n.new('ShaderNodeMix'); mix.data_type, mix.blend_type = 'RGBA', 'MULTIPLY'; mix.inputs['Factor'].default_value = 1
    l.new(t.outputs['Color'], mix.inputs['A']); l.new(col.outputs['Color'], mix.inputs['B']); l.new(mix.outputs['Result'], b.inputs['Base Color'])

    def sums(op, a, v):
        x = n.new('ShaderNodeMath'); x.operation = op; l.new(a, x.inputs[0])
        if isinstance(v, (int, float)): x.inputs[1].default_value = v
        else: l.new(v, x.inputs[1])
        return x.outputs[0]
    metal = sums('GREATER_THAN', col.outputs['Alpha'], 0.5)
    low = sums('SUBTRACT', col.outputs['Alpha'], sums('MULTIPLY', metal, 0.51))
    l.new(metal, b.inputs['Metallic']); l.new(sums('ADD', sums('MULTIPLY', low, -1 / 0.48), 1.0), b.inputs['Roughness'])
    return m


kit.image, kit.material = image, material


# ---------------------------------------------------------------- models from the store, made to fit

def picked(mat):
    """For fetch(): the kind from a material's name, its colour from the material itself."""
    x = [n for n in bpy.data.materials[mat].node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0].inputs
    c = x['Emission Color' if mat.startswith('Glow') and x['Emission Strength'].default_value > 0 else 'Base Color'].default_value
    return _h.KINDS[mat.split()[0].split('.')[0]], '#' + ''.join('%02x' % round(255 * min(1, max(0, v)) ** (1 / 2.2)) for v in c[:3])


def thin(m, faces):
    """The same with about so many triangles."""
    ratio = faces / m.faces()
    if ratio >= 1: return m
    out = Model(m.name)
    for (part, mat), b in m.bins.items():
        ob = kit.build('thin', b, mat); ob.modifiers.clear()
        d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = ratio
        dg = bpy.context.evaluated_depsgraph_get(); me = ob.evaluated_get(dg).data
        uv, col = me.uv_layers[0].data, me.color_attributes['Col'].data
        n = dict(v=[tuple(v.co) for v in me.vertices], f=[list(p.vertices) for p in me.polygons], uv=[tuple(l.uv) for l in uv], c=[tuple(l.color_srgb) for l in col],
                 s=[p.use_smooth for p in me.polygons], e={tuple(sorted(e.vertices)) for e in me.edges if e.use_edge_sharp}, g=[])
        out.bins[(part, mat)] = n
        bpy.data.objects.remove(ob)
    return out


def into(m, mat, paint=None):
    """Everything in one material. paint(colour, normal, old material): the new colour."""
    out = Model(m.name)
    for (part, old), b in m.bins.items():
        one = Model('one'); one.bins[(part, mat)] = dict(b, c=list(b['c']))
        if paint:
            v, i = [Vector(p) for p in b['v']], 0
            for f in b['f']:
                n = sum(((v[f[k]] - v[f[0]]).cross(v[f[k + 1]] - v[f[0]]) for k in range(1, len(f) - 1)), Vector()).normalized()
                for _ in f: one.bins[(part, mat)]['c'][i] = (*paint(b['c'][i], n, old), b['c'][i][3]); i += 1
        out.merge(one, Matrix.Identity(4))
    return out


SUN = Vector((0.42, -0.5, 0.76)).normalized()
def sunlit(m):
    """What's out in the street: always the same light, so it's painted on."""
    def paint(c, n, old):
        if old == 'Glow': return c[:3]
        k = 0.50 + 0.10 * n.z + 0.62 * max(0.0, n.dot(SUN))
        return tuple(min(1.0, c[i] * k * t) for i, t in enumerate((1.02, 1.0, 0.98) if n.dot(SUN) > 0 else (0.92, 0.98, 1.08)))
    return into(m, 'Outside', paint)


# ---------------------------------------------------------------- models that take their colours from a palette (Space Game's)

def fetch_painted(path, faces, how=None, shiny=PLASTIC, names=None):
    """An FBX from the store whose colours are texels of Palette.png, thinned out to about so many triangles, in one Goods mesh.
    how(colour) or names[material]: another colour, or None to leave it out."""
    folder = STORE + path
    file = [f for f in os.listdir(folder) if f.endswith('.fbx')][0]
    had = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(folder, file))
    got = [o for o in bpy.data.objects if o not in had]
    bpy.context.view_layer.update()
    pal = os.path.join(folder, 'Textures', 'Palette.png')
    px = None
    if os.path.exists(pal):
        from PIL import Image
        px = np.asarray(Image.open(pal).convert('RGB'))[::-1]
    m = Model(path.split('/')[-1])
    for o in got:
        if o.type != 'MESH': continue
        whole = bmesh.new(); whole.from_mesh(o.data); whole.transform(o.matrix_world)
        if o.matrix_world.determinant() < 0: bmesh.ops.reverse_faces(whole, faces=whole.faces)
        uv, total, kinds = whole.loops.layers.uv.active, sum(len(f.verts) - 2 for f in whole.faces), {}
        for f in whole.faces:
            if px is not None:
                u, v = f.loops[0][uv].uv; c = '#%02x%02x%02x' % tuple(px[min(px.shape[0] - 1, int(v % 1 * px.shape[0])), min(px.shape[1] - 1, int(u % 1 * px.shape[1]))])
            if names: c = names.get(re.sub(r'\.\d+$', '', o.data.materials[f.material_index].name))
            if how: c = how(c)
            if c: kinds.setdefault(c, []).append(f.index)
        for c, keep in kinds.items():
            part = whole.copy(); part.faces.ensure_lookup_table(); ok = set(keep)
            bmesh.ops.delete(part, geom=[f for f in part.faces if f.index not in ok], context='FACES')
            bmesh.ops.remove_doubles(part, verts=part.verts, dist=1e-4)
            me = bpy.data.meshes.new('t'); part.to_mesh(me); part.free()
            ob = kit.temp(me)
            ratio = faces / total
            if ratio < 0.95: d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = max(ratio, 12 / max(12, len(me.polygons)))
            plain(m, kit.evaluated(ob), c, shiny)
        whole.free()
    for o in got: bpy.data.objects.remove(o)
    return m


WHITE = ((ACROSS - 0.5) / ACROSS, 0.5 / ACROSS)  # the middle of the white cell


def plain(m, me, c, shiny=PLASTIC, place=None, smooth=50):
    """A mesh in one colour, as part of a Goods mesh."""
    bm = me if isinstance(me, bmesh.types.BMesh) else bmesh.new()
    if bm is not me: bm.from_mesh(me); bpy.data.meshes.remove(me)
    lay = bm.loops.layers.uv.active or bm.loops.layers.uv.new('uv')
    for f in bm.faces:
        for l in f.loops: l[lay].uv = WHITE
    m.add(bm, 'Goods', c, place, smooth, uv='own', alpha=shiny)
