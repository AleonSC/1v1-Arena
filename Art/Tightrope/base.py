"""Tightrope's workbench: Heist's (../Heist/kit.py), with light baked into the corners of every shape.

Same axes: z is up, a model's front looks along -y, its left hand is at +x. In the game a spot (x, y, z) is at (-x, -z, y) here.
A vertex colour is the colour itself; its alpha says how much light gets there (see lit_by). What takes a player's colour is
made of 'Dyed', in near-white. There are no textures: the grain of rock, wood and cloth is in the shader (Wire.cginc).
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('WIRE_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at
from mathutils.bvhtree import BVHTree

kit.OUT = OUT = os.path.join(os.path.dirname(kit.OUT), 'Tightrope')
os.makedirs(OUT, exist_ok=True)

# Smoothness, for the pictures made here. WireLook.cs has the rest.
KINDS = {'Rock': 0.2, 'Leaf': 0.15, 'Wood': 0.35, 'Rope': 0.1, 'Cloth': 0.08, 'Dyed': 0.12, 'Skin': 0.42, 'Hair': 0.5, 'Gloss': 0.8, 'Cane': 0.62}
kit.MATERIALS.update({k: ('', 0.0, s, 1.0 if k == 'Gloss' else 0.0) for k, s in KINDS.items()})

SUN = Vector((-0.74, 0.0, 0.67)).normalized()  # from the game's +x, straight across the rope, so that it's in nobody's eyes: WireLook.Sun says the same in its own axes
DYES = ('#c4261c', '#1d56c0')
dye = [0]


def mix(a, b, t):
    a, b = (kit.rgb(c) if isinstance(c, str) else c for c in (a, b))
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def rot_to(d):
    """The turn, in degrees, that takes z to d."""
    return [math.degrees(q) for q in Vector(d).to_track_quat('Z', 'Y').to_euler()]


def tree_of(*models):
    """Everything in these models, to throw shadows with."""
    verts, faces = [], []
    for m in models:
        for b in m.bins.values():
            base = len(verts)
            verts += b['v']
            faces += [[i + base for i in f] for f in b['f']]
    return BVHTree.FromPolygons([Vector(v) for v in verts], faces)


def normals(b):
    v = np.array(b['v'], dtype=np.float64)
    n = np.zeros_like(v)
    for f in b['f']:
        p = v[f]
        w = np.cross(p[1:-1] - p[0], p[2:] - p[0]).sum(0)
        n[f] += w
    return v, n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)


def ways(count, seed=4):
    w = np.random.RandomState(seed).normal(size=(count, 3))
    return w / np.linalg.norm(w, axis=1)[:, None]


def lit_by(model, tree, reach=2.0, rays=24, strong=0.75, sun=None, parts=None, only=None, but=None):
    """Colours get darker where a shape is tucked away. Alpha: how much of the sun gets there (sun = how far off a shadow can
    come from), or 1 if it's something that moves about."""
    fan = [Vector(w) for w in ways(rays)]
    for (part, mat), b in model.bins.items():
        if (parts and part not in parts) or (only and mat != only) or mat == but: continue
        v, n = normals(b)
        open_, sunny = np.ones(len(v)), np.ones(len(v))
        for i in range(len(v)):
            w = Vector(n[i])
            if w.length < 0.5: continue
            p = Vector(v[i]) + w * 0.01 * max(1.0, reach)
            lost = total = 0.0
            for d in fan:
                k = d.dot(w)
                if k < 0: d, k = -d, -k
                total += k
                hit = tree.ray_cast(p, d, reach)
                if hit[0] is not None: lost += k * (1 - hit[3] / reach)
            open_[i] = 1 - strong * min(1.0, 1.35 * lost / max(total, 1e-6))
            if sun: sunny[i] = 0.0 if tree.ray_cast(p, SUN, sun)[0] is not None else 1.0
        i = 0
        for f in b['f']:
            for j in f:
                c = b['c'][i]
                k = open_[j]
                b['c'][i] = (c[0] * k, c[1] * k, c[2] * (k + (1 - k) * 0.12), sunny[j])
                i += 1


# ---------------------------------------------------------------- how it looks in Blender

def material(name):
    name = name.split('.')[0]
    full = f'{name} {dye[0]}' if name == 'Dyed' else name
    m = bpy.data.materials.get(full)
    if m: return m
    m = bpy.data.materials.new(full)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    out = col.outputs['Color']
    if name == 'Dyed':
        k = n.new('ShaderNodeMix'); k.data_type, k.blend_type = 'RGBA', 'MULTIPLY'; k.inputs['Factor'].default_value = 1
        l.new(out, k.inputs['A']); k.inputs['B'].default_value = tuple(v ** 2.2 for v in kit.rgb(DYES[dye[0]])) + (1,)
        out = k.outputs['Result']
    l.new(out, b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = 1 - KINDS.get(name, 0.3)
    b.inputs['Metallic'].default_value = 0.8 if name == 'Gloss' else 0
    if name == 'Skin': b.inputs['Subsurface Weight'].default_value = 0.12; b.inputs['Subsurface Radius'].default_value = (0.02, 0.008, 0.004)
    return m


kit.material = material
