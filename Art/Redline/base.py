"""Redline's workbench: Heist's (../Heist/kit.py) by way of Hush's (../Hush/base.py), which fetches models from the
Model-Storage repository. The racers, everything parked along the strip and most of what stands around come from there.

Same axes: z is up, a model's front looks along -y. The strip runs along Unity's +z from the start line at 0; a spot (x, z)
there is at (-x, -z) here: see stand().
"""
import importlib.util, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('STRIP_WORK', os.path.join(HERE, 'work'))
os.environ['HUSH_WORK'] = WORK
_ = importlib.util.spec_from_file_location('hushed', os.path.join(HERE, '..', 'Hush', 'base.py'))
hushed = sys.modules['hushed'] = importlib.util.module_from_spec(_); _.loader.exec_module(hushed)
sys.path.insert(0, HERE)  # ours before theirs
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, turn, move, scale, rgb, shade
from hushed import finish, ramp, STORE
import masked

HEIST = masked.HEIST
kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'Redline')
os.makedirs(OUT, exist_ok=True); os.makedirs(WORK, exist_ok=True)

# StripLook.cs goes by these names.
kit.MATERIALS.update({
    'Lit': ('Smooth', 1.0, 0.5, 0.0),   # stands still: its light is worked out here and kept in its vertices. Alpha: how shiny, see finish()
    'Lamp': ('Smooth', 1.0, 0.5, 0.0),  # shines by itself. Alpha: how brightly
    'Suit': ('Smooth', 1.0, 0.5, 0.0),  # moves: lit in the game. u: what it is, see SLOTS
    'Bulb': ('Smooth', 1.0, 0.5, 0.0),  # a light the game switches on and off
    'Dirt': ('Smooth', 1.0, 0.5, 0.0),  # the ground, which has a shader and a light map of its own
})
SLOTS = dict(plain=0, paint=1, glass=2, tail=3, head=4, neon=5, tyre=6, rim=7, stripe=8, cloth=9)
MATT, CLOTH, RUBBER, SATIN, GLOSS, GLASS, SKIN = finish(0.05), finish(0.12), finish(0.25), finish(0.5), finish(0.82), finish(0.97), finish(0.35)
CHROME, STEEL, ALLOY = finish(0.9, True), finish(0.55, True), finish(0.72, True)

# ---------------------------------------------------------------- the strip, in metres. StripLook.cs and Strip.cginc have the same numbers.

LENGTH = 402.3
LANE = 2.7            # the middle of each lane
PAVED = 7.6           # half as wide as the tarmac
FENCE = 9.4           # concrete barriers
LAMP_X, LAMP_H, LAMP_0, LAMP_EVERY = 10.4, 7.6, 12.0, 42.0   # street lamps on both sides
LAMPS = [LAMP_0 + LAMP_EVERY * i for i in range(-2, 16)]
TREE_Z = 8.0


def stand(x, z, face=0.0, h=0.0, size=1):
    """Puts a model there. face: which way its front looks, in degrees from Unity's +z to the right."""
    return at((-x, -z, h), (0, 0, -face), size)


# ---------------------------------------------------------------- the sky, which lights everything. Strip.cginc has the same.

SUN = Vector((-0.0349, -0.99939, 0.0))  # nearly at the end of the road, half gone
TOP = 4.0  # the brightest light the pictures and vertices hold, as sqrt(light / TOP)


def smooth(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return (t * t * (3 - 2 * t))[..., None]


def sky(d, disc=True):
    """Light from a direction (unit vectors here, n x 3)."""
    d = np.asarray(d, float)
    flat = np.maximum(np.hypot(d[..., 0], d[..., 1]), 1e-6)
    k = (d[..., 0] * SUN.x + d[..., 1] * SUN.y) / flat * 0.5 + 0.5
    h = np.maximum(d[..., 2], 0)
    cold, rose, warm = np.array((0.050, 0.044, 0.125)), np.array((0.62, 0.135, 0.20)), np.array((2.1, 0.66, 0.15))
    low = cold + (rose - cold) * smooth(0.30, 0.92, k); b = np.clip((k - 0.80) / 0.20, 0, 1)[..., None] ** 2; low = low + (warm - low) * b
    mid = np.array((0.032, 0.030, 0.115)) + (np.array((0.25, 0.062, 0.215)) - np.array((0.032, 0.030, 0.115))) * smooth(0.25, 1.0, k)
    high = np.array((0.010, 0.013, 0.048))
    c = low + (mid - low) * smooth(0.0, 0.20, h)
    c = c + (high - c) * smooth(0.10, 0.70, h)
    if disc:
        near = d @ np.array(SUN)
        c = c + np.array((1.0, 0.32, 0.07)) * (np.clip(near, 0, 1) ** 90)[..., None] * 1.6
        c = c + np.array((16.0, 5.2, 1.1)) * smooth(0.99905, 0.99935, near)
    return c


def haze(d):
    d = np.array(d, float); d[..., 2] = 0
    return sky(d / np.maximum(np.linalg.norm(d, axis=-1, keepdims=True), 1e-6), False)


# ---------------------------------------------------------------- the model

class Model(hushed.Model):
    def join(self, other, m, part=None):
        """Another model as it is."""
        kept, self.place = self.place, Matrix.Identity(4)
        self.merge(other, m, part=part)
        self.place = kept

    def slot(self, what, since=0):
        """Marks what was added to Suit since then: u says what it is."""
        for (part, mat), b in self.bins.items():
            if mat != 'Suit': continue
            for i in range(self._marks.get((part, mat), 0) if since else 0, len(b['uv'])): b['uv'][i] = (SLOTS[what] + 0.5, 0.5)

    _marks = {}

    def mark(self): self._marks = {k: len(b['uv']) for k, b in self.bins.items()}

    def put(self, what):
        """with model.put('paint'): whatever is added inside is that."""
        model = self

        class Within:
            def __enter__(s): model.mark()
            def __exit__(s, *a): model.slot(what, 1)
        return Within()


def bevelled(me, width, angle=25, segments=2):
    """A mesh with its hard edges rounded off a little: that's where the light catches."""
    ob = kit.temp(me)
    b = ob.modifiers.new('b', 'BEVEL'); b.width, b.segments, b.limit_method, b.angle_limit, b.harden_normals = width, segments, 'ANGLE', math.radians(angle), False
    return kit.evaluated(ob)


def loose(path, by=None):
    """The objects of a model in the store, by name: a bmesh each, in place, and the names of its materials."""
    file = os.path.join(STORE, path, 'Source~', path.split('/')[-1] + '.blend')
    with bpy.data.libraries.load(file) as (src, dst): dst.objects = src.objects
    got = [o for o in dst.objects if o]; out = {}
    for o in got: bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.update()
    for o in got:
        if o.type != 'MESH': continue
        bm = bmesh.new(); bm.from_mesh(o.data); bm.transform(o.matrix_world); out[o.name] = (bm, [re.sub(r'\.\d+$', '', m.name) for m in o.data.materials])
    for o in got: bpy.data.objects.remove(o)
    return out


def single(bm, index):
    """A copy with just the faces of one material."""
    c = bm.copy(); bmesh.ops.delete(c, geom=[f for f in c.faces if f.material_index != index], context='FACES'); return c


def as_mesh(bm):
    me = bpy.data.meshes.new('m'); bm.to_mesh(me); bm.free(); return me


def dice(bm, longest):
    """Cuts up long edges: light that is kept in vertices needs some."""
    for _ in range(7):
        long = [e for e in bm.edges if e.calc_length() > longest]
        if not long: break
        bmesh.ops.subdivide_edges(bm, edges=long, cuts=1, use_grid_fill=True)
    return bm


# ---------------------------------------------------------------- materials, as Blender shows them

def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    l.new(col.outputs['Color'], b.inputs['Base Color'])

    def sums(op, a, v):
        x = n.new('ShaderNodeMath'); x.operation = op; l.new(a, x.inputs[0])
        if isinstance(v, (int, float)): x.inputs[1].default_value = v
        else: l.new(v, x.inputs[1])
        return x.outputs[0]
    if name in ('Lamp', 'Bulb'):
        l.new(col.outputs['Color'], b.inputs['Emission Color']); l.new(sums('MULTIPLY', col.outputs['Alpha'], LAMP_POWER), b.inputs['Emission Strength'])
        b.inputs['Base Color'].default_value = (0, 0, 0, 1)
        for k in list(b.inputs['Base Color'].links): l.remove(k)
    else:
        metal = sums('GREATER_THAN', col.outputs['Alpha'], 0.5)
        shine = sums('DIVIDE', sums('SUBTRACT', col.outputs['Alpha'], sums('MULTIPLY', metal, 0.51)), 0.48)
        l.new(metal, b.inputs['Metallic']); l.new(sums('SUBTRACT', sums('MULTIPLY', shine, -1.0), -1.0), b.inputs['Roughness'])
    return m


LAMP_POWER = 14.0  # how bright a Lamp with alpha 1 is
kit.material = material
