"""Last Train's workbench: Heist's (../Heist/kit.py), with light baked into the corners of every shape.

Same axes: z is up, a model's front looks along -y, its left hand is at +x. In the game a spot (x, y, z) is at (-x, -z, y) here.
Nought is on top of the carriages, where the feet go; the rails are at RAIL. The train drives towards the game's +z, so -y here.
A vertex colour is the colour itself; its alpha says how much of the sun gets there (see lit_by). What takes a player's
colour is made of 'Dyed', in near-white. There are no textures: the grain of rock, wood and cloth is in the shader (Train.cginc).
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('TRAIN_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, Model, move, turn, scale
from mathutils.bvhtree import BVHTree

kit.OUT = OUT = os.path.join(os.path.dirname(kit.OUT), 'LastTrain')
os.makedirs(OUT, exist_ok=True)

# Smoothness, for the pictures made here. The shader has the rest.
KINDS = {'Rock': 0.1, 'Sand': 0.05, 'Leaf': 0.2, 'Wood': 0.25, 'Paint': 0.5, 'Iron': 0.55, 'Brass': 0.75, 'Cloth': 0.08, 'Dyed': 0.12, 'Leather': 0.45, 'Skin': 0.42, 'Hair': 0.4, 'Glow': 0.5}
kit.MATERIALS.update({k: ('', 0.0, s, 1.0 if k in ('Iron', 'Brass') else 0.0) for k, s in KINDS.items()})

RAIL = -4.3
# A low sun, from the game's +x and a little from the back of the train. TrainLook.Sun says the same in its own axes.
SUN_GAME = (0.86, 0.36, -0.36)
SUN = Vector((-SUN_GAME[0], -SUN_GAME[2], SUN_GAME[1])).normalized()
DYES = ('#c4261c', '#1d56c0', '#eadfc6')  # red, blue, and nobody's: for the cards
dye = [0]


def mix(a, b, t):
    a, b = (kit.rgb(c) if isinstance(c, str) else c for c in (a, b))
    return tuple(x + (y - x) * t for x, y in zip(a, b))


def rot_to(d):
    """The turn, in degrees, that takes z to d."""
    return [math.degrees(q) for q in Vector(d).to_track_quat('Z', 'Y').to_euler()]


def frame(along, pole):
    """Three directions as a matrix: along, the part of pole that is square to it, and the third."""
    a = Vector(along).normalized(); p = Vector(pole); p = (p - a * p.dot(a)).normalized()
    return Matrix((a, p, a.cross(p))).transposed()


# ---------------------------------------------------------------- noise, the same every time

def grid_noise(seed, size=64):
    return np.random.RandomState(seed).rand(size, size, size)


def noise(p, g):
    """Smooth noise in space. p: n x 3."""
    s = g.shape[0]
    i = np.floor(p).astype(int); f = p - i; f = f * f * (3 - 2 * f)
    out = 0
    for dx in (0, 1):
        for dy in (0, 1):
            for dz in (0, 1):
                w = (f[:, 0] if dx else 1 - f[:, 0]) * (f[:, 1] if dy else 1 - f[:, 1]) * (f[:, 2] if dz else 1 - f[:, 2])
                out = out + w * g[(i[:, 0] + dx) % s, (i[:, 1] + dy) % s, (i[:, 2] + dz) % s]
    return out


def rough(p, g, parts=4):
    t, a, total = 0, 1.0, 0
    for k in range(parts):
        t = t + a * noise(p * 2.03 ** k + 11.3 * k, g); total += a; a *= 0.5
    return t / total


G = grid_noise(23)


# ---------------------------------------------------------------- light, baked into the corners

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
        n[f] += np.cross(p[1:-1] - p[0], p[2:] - p[0]).sum(0)
    return v, n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9)


def ways(count, seed=4):
    w = np.random.RandomState(seed).normal(size=(count, 3))
    return w / np.linalg.norm(w, axis=1)[:, None]


def lit_by(model, tree, reach=2.0, rays=24, strong=0.75, sun=None, only=None, but=()):
    """Colours get darker where a shape is tucked away. Alpha: whether the sun gets there (sun = how far off a shadow can come
    from), or 1 if it's something that turns about."""
    fan = [Vector(w) for w in ways(rays)]
    for (part, mat), b in model.bins.items():
        if (only and mat not in only) or mat in but: continue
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


def paint(b, colour):
    """Colours a bin's corners. colour(points, normals) -> n x 3."""
    v, n = normals(b)
    c = np.clip(colour(v, n), 0, 1)
    b['c'] = [(*c[j], 1.0) for f in b['f'] for j in f]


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
    b.inputs['Metallic'].default_value = {'Brass': 0.85, 'Iron': 0.6}.get(name, 0)
    if name == 'Skin': b.inputs['Subsurface Weight'].default_value = 0.12; b.inputs['Subsurface Radius'].default_value = (0.02, 0.008, 0.004)
    if name == 'Glow': l.new(out, b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 6
    if name in ('Rock', 'Sand', 'Wood'):
        g, t, k = n.new('ShaderNodeNewGeometry'), n.new('ShaderNodeTexNoise'), n.new('ShaderNodeBump')
        t.inputs['Scale'].default_value, t.inputs['Detail'].default_value = {'Rock': 1.1, 'Sand': 4, 'Wood': 12}[name], 9
        k.inputs['Strength'].default_value, k.inputs['Distance'].default_value = 0.6, {'Rock': 0.6, 'Sand': 0.05, 'Wood': 0.006}[name]
        l.new(g.outputs['Position'], t.inputs['Vector']); l.new(t.outputs['Fac'], k.inputs['Height']); l.new(k.outputs['Normal'], b.inputs['Normal'])
    return m


kit.material = material
