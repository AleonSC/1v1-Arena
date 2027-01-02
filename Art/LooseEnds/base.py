"""Loose Ends' workbench: Heist's (../Heist/kit.py), in the station's own terms.

Everything on a wall is built flat, as seen by whoever looks at that wall (x to the right, y up, z out of it), and put in its
place by on(), which takes places in Unity's metres. What floats about is modelled as usual: z up, its front along -y.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('ENDS_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path[:0] = [HERE]
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, turn, move, scale, rgb, shade
import labels
from plan import *

HEIST = kit.OUT
kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'LooseEnds')
os.makedirs(OUT, exist_ok=True); os.makedirs(WORK, exist_ok=True)

# EndsLook.cs has the same table: texture, metres per tile, smoothness, metalness.
kit.MATERIALS.update({
    'Pad': ('Fabric', 0.34, 0.14, 0.0), 'Paint': ('Smooth', 1.0, 0.55, 0.0), 'Steel': ('Metal', 0.8, 0.6, 0.85),
    'Print': ('Prints', 0.0, 0.45, 0.0), 'Label': ('Labels', 0.0, 0.4, 0.0), 'Kit': ('', 1.0, 0.5, 0.0),
    'Glow': ('Smooth', 1.0, 0.5, 0.0), 'Glass': ('Smooth', 1.0, 0.97, 0.0),
})
WHITE, CREAM, PALE, GREY, MID, DARK, INK = '#eceae4', '#e4dccb', '#cfd3d5', '#9aa2a8', '#6d757c', '#3b4147', '#1c1f23'
RAIL, GOLD = '#2f6fd0', '#c9973c'
COLORS = {GALLEY: labels.ORANGE, LAB: labels.GREEN, CARGO: labels.PURPLE, NODE: '#5c6b78', CUPOLA: '#4c5661'}


def finish(smooth, metal=False): return (0.51 if metal else 0.0) + 0.48 * smooth


def b(v): return Vector((-v[0], -v[2], v[1]))


def frame(pos, up, out):
    """From a wall's own terms to Blender's."""
    u, o = b(up), b(out); r = u.cross(o); p = b(pos)
    return Matrix(((r.x, u.x, o.x, p.x), (r.y, u.y, o.y, p.y), (r.z, u.z, o.z, p.z), (0, 0, 0, 1)))


class Model(kit.Model):
    def on(self, pos, up, out):
        self.place = frame(pos, up, out)
        return self

    def add(self, bm, mat, col, m=None, smooth=40, alpha=None, **k):
        """col: a colour, or for Kit (colour, finish)."""
        if isinstance(col, tuple) and len(col) == 2: col, alpha = col
        super().add(bm, mat, col, m, smooth, alpha=alpha, **k)

    def box(self, c, s, mat, col, bevel=0.0, seg=2, **k):
        """Small ones get by with plainer edges."""
        super().box(c, s, mat, col, bevel, 1 if min(s) < 0.04 else seg, **k)

    def print(self, name, c, w, h, z=0.0, turned=0, mat='Print'):
        """A picture from the sheet, flat on the wall, w by h, middle at c."""
        co, si = math.cos(math.radians(turned)), math.sin(math.radians(turned))
        P = lambda x, y: (c[0] + x * co - y * si, c[1] + x * si + y * co, z)
        self.quad([P(-w / 2, -h / 2), P(w / 2, -h / 2), P(w / 2, h / 2), P(-w / 2, h / 2)], mat, '#ffffff', uv=labels.place(name) if mat == 'Print' else (0, 0, 1, 1))

    def rail(self, a, c, high=0.055, r=0.013, col=RAIL):
        """A handrail between two spots on the wall."""
        a, c = Vector((*a, 0)), Vector((*c, 0)); way = (c - a).normalized(); up = Vector((0, 0, high))
        self.tube([a, a + up * 0.8, a + up + way * high * 0.4, c + up - way * high * 0.4, c + up * 0.8, c], r, 'Paint', col, seg=8, caps=False)
        for p in (a, c): self.cyl((p.x, p.y, 0.004), 0.026, 0.008, 'Steel', PALE, seg=12)


def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = old(name)
    n, l = m.node_tree.nodes, m.node_tree.links
    p = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = [x for x in n if x.type == 'VERTEX_COLOR'][0]
    def sums(op, a, v):
        x = n.new('ShaderNodeMath'); x.operation = op; l.new(a, x.inputs[0])
        if isinstance(v, (int, float)): x.inputs[1].default_value = v
        else: l.new(v, x.inputs[1])
        return x.outputs[0]
    if name in ('Print', 'Label'):
        t = [x for x in n if x.type == 'TEX_IMAGE'][0]
        for k in list(p.inputs['Base Color'].links): l.remove(k)
        l.new(t.outputs['Color'], p.inputs['Base Color'])
        if name == 'Print': l.new(t.outputs['Color'], p.inputs['Emission Color']); l.new(sums('MULTIPLY', t.outputs['Alpha'], 2.0), p.inputs['Emission Strength'])
    if name == 'Kit':
        metal = sums('GREATER_THAN', col.outputs['Alpha'], 0.5)
        low = sums('SUBTRACT', col.outputs['Alpha'], sums('MULTIPLY', metal, 0.51))
        l.new(metal, p.inputs['Metallic']); l.new(sums('ADD', sums('MULTIPLY', low, -1 / 0.48), 1.0), p.inputs['Roughness'])
        l.new(col.outputs['Color'], p.inputs['Base Color'])
    return m


def image(name, color=True):
    if not name: return None
    for folder in (OUT, HEIST):
        path = os.path.join(folder, name + '.png')
        if os.path.exists(path):
            im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
            im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'
            return im


# A checkout of github.com/AleonSC/Model-Storage; only the plain .glb files in packs/ are used.
STORE = os.environ.get('MODEL_STORAGE', os.path.join(HERE, '..', '..', '..', 'model-storage'))


def fetch(name, m=None, how='Paint'):
    """A model from the store, such as 'interior/device_camera', painted corner by corner. Its bottom middle is at the origin; if
    m is given, it is turned and moved with that."""
    from PIL import Image
    sheet = np.asarray(Image.open(os.path.join(STORE, 'packs', 'palette.png')).convert('RGB'), float) / 255
    out, was = Model(name.split('/')[-1]), set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=os.path.join(STORE, 'packs', name + '.glb')); bpy.context.view_layer.update()
    got = [o for o in bpy.data.objects if o not in was]
    for o in got:
        if o.type != 'MESH': continue
        bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
        uv, kinds = bm.loops.layers.uv.active, {}
        for i, f in enumerate(bm.faces):
            q = sum((l[uv].uv for l in f.loops), Vector((0, 0))) / len(f.loops)
            c = sheet[int(np.clip((1 - q.y) * len(sheet), 0, len(sheet) - 1)), int(np.clip(q.x * sheet.shape[1], 0, sheet.shape[1] - 1))]
            kinds.setdefault(tuple(c), set()).add(i)
        bm.faces.index_update()
        for c, which in kinds.items():
            part = bm.copy(); part.faces.ensure_lookup_table()
            bmesh.ops.delete(part, geom=[f for f in part.faces if f.index not in which], context='FACES')
            out.add(part, how, c, m, 35)
        bm.free()
    for o in got: bpy.data.objects.remove(o)
    return out


old = kit.material
kit.material, kit.image = material, image
