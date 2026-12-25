"""Broadside's workbench: Heist's kit with the ball's painter's tools (../Masquerade/base.py), this game's materials and the shape of a ship.

Blender's axes: z is up, a model's front looks along -y. Ships are given in the metres Hull.cs uses (x starboard, y up from the
waterline, z ahead): S() turns a spot on a ship into one here.
"""
import importlib.util, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('SHIPS_WORK', os.path.join(HERE, 'work'))
os.environ['MASKED_WORK'] = WORK
spec = importlib.util.spec_from_file_location('ballbase', os.path.join(HERE, '..', 'Masquerade', 'base.py'))
ballbase = importlib.util.module_from_spec(spec)
spec.loader.exec_module(ballbase)
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, turn, move, rgb, shade

HEIST = ballbase.HEIST
kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'Broadside')
os.makedirs(OUT, exist_ok=True)

# Texture, metres per tile, smoothness, metalness. ShipLook.cs has the same table.
kit.MATERIALS.update({
    'Oak': ('Grain', 1.0, 0.3, 0.0), 'Canvas': ('Canvas', 1.5, 0.1, 0.0), 'Rope': ('Fabric', 0.2, 0.08, 0.0), 'Iron': ('Metal', 0.8, 0.45, 0.85),
    'Brass': ('Metal', 0.8, 0.75, 1.0), 'Cloth': ('Fabric', 0.2, 0.1, 0.0), 'Striped': ('Fabric', 0.2, 0.1, 0.0), 'Hide': ('Leather', 0.16, 0.4, 0.0), 'Flesh': ('Plaster', 0.5, 0.35, 0.0),
    'Rock': ('Stone', 4.0, 0.2, 0.0), 'Lamp': ('Smooth', 1.0, 0.5, 0.0), 'Paint': ('Smooth', 1.0, 0.45, 0.0),
})

# The shape of a ship: the same numbers as Hull.cs and Ships.cginc.
STERN, BEAM, KEEL, SKIN = -7.0, 2.42, -1.25, 0.12
WAIST_AFT, WAIST_FORE, QUARTER, FORE = -3.4, 3.6, 1.0, 0.8
STAIR_TOP, STAIR_FOOT, STAIR_HALF = -3.45, -2.45, 0.72
MAST_Z, MAST_R = 0.85, 0.2
SAIL_HALF, SAIL_FOOT, SAIL_HEAD = 3.0, 3.9, 8.7
WHEEL_Z, WHEEL_UP = -4.3, 0.88
GUN_X, GUN_Y, GUN_Z, PORT_HALF, PORT = 1.62, 0.72, (-0.75, 2.35), 0.62, 0.42


def bow(y): return 6.56 + 0.56 * y


def half(z, y):
    b = bow(y)
    if z <= STERN - 1e-6 or z >= b or y <= KEEL: return 0.0
    plan = (1 - (z / b) ** 2.4) ** 0.78 if z > 0 else 1 - 0.28 * (z / STERN) ** 2.2
    return BEAM * plan * (1 + 0.03 * y if y >= 0 else math.sqrt(max(0.0, 1 - (y / KEEL) ** 2.2)))


def rail(z):
    if z < WAIST_AFT: return 1.85
    if z > WAIST_FORE: return 1.5 + 0.1 * (z - WAIST_FORE)
    return PORT if any(abs(z - g) < PORT_HALF for g in GUN_Z) else 1.2


def S(x, y, z): return Vector((-x, -z, y))


OAK, TAR, PALE, WORN = '#8a5e36', '#4a3323', '#c69a63', '#a88058'
IRON, BRASS, ROPE = '#3b3d42', '#c79a4a', '#a88c5c'


class Model(ballbase.Model):
    """As at the ball, with timber: everything here has its grain running along it."""

    def __init__(self, name, seed=1):
        super().__init__(name)
        self.dice = np.random.default_rng(seed)

    def jitter(self, col, much=0.1):
        k = 1 + self.dice.uniform(-much, much)
        w = self.dice.uniform(-0.02, 0.02)
        r, g, b = rgb(col) if isinstance(col, str) else col
        return (min(1, r * k + w), min(1, g * k), min(1, b * k - w))

    def beam(self, a, b, wide, thick, col=OAK, up=(0, 0, 1), bevel=0.008, mat='Oak', much=0.08, taper=1.0, **k):
        """A squared timber from a to b. wide: across, thick: along `up`."""
        a, b = Vector(a), Vector(b)
        d = b - a
        n = d.normalized()
        v = Vector(up); v = (v - n * v.dot(n))
        v = v.normalized() if v.length > 1e-5 else n.orthogonal().normalized()
        s = n.cross(v)
        bm = bmesh.new()
        lay = bm.loops.layers.uv.new('uv')
        bmesh.ops.create_cube(bm, size=1)
        for q in bm.verts:
            far = q.co.z > 0
            q.co = Vector((q.co.x * wide * (taper if far else 1), q.co.y * thick * (taper if far else 1), q.co.z * d.length))
        if bevel > 0: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=min(bevel, wide * 0.3, thick * 0.3), segments=1, affect='EDGES')
        u0, v0 = self.dice.uniform(0, 1, 2)
        bm.normal_update()
        for f in bm.faces:
            ax = max(range(3), key=lambda i: abs(f.normal[i]))
            for l in f.loops:
                c = l.vert.co
                l[lay].uv = ((c.x if ax != 0 else c.y) + u0, (c.z if ax != 2 else c.y * 0.2) * 0.5 + v0)
        m = Matrix((s, v, n)).transposed().to_4x4()
        m.translation = (a + b) / 2
        self.add(bm, mat, self.jitter(col, much), m, smooth=20, uv='own', **k)

    def sheet(self, rows, col, mat='Oak', across=1.0, tints=None, smooth=35, flip=False, **k):
        """Planking over a grid of spots: rows[j][i], the grain running along i. Quads with no size are left out; None makes a gap."""
        bm = bmesh.new()
        lay = bm.loops.layers.uv.new('uv')
        u0, v0 = self.dice.uniform(0, 1, 2)
        kept, got = {}, []

        def vert(p):
            key = tuple(round(c, 5) for c in p)
            if key not in kept: kept[key] = bm.verts.new(p)
            return kept[key]
        for j in range(len(rows) - 1):
            run = 0.0
            for i in range(len(rows[0]) - 1):
                q = [rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i]]
                if any(p is None for p in q): continue
                long = ((q[1] - q[0]).length + (q[2] - q[3]).length) / 2
                w0, w1 = (q[3] - q[0]).length, (q[2] - q[1]).length
                uv = [(u0 + j * 0.23, run), (u0 + j * 0.23, run + long), (u0 + j * 0.23 + w1 * across, run + long), (u0 + j * 0.23 + w0 * across, run)]
                run += long
                vs = [vert(p) for p in q]
                pairs = [(v, c) for n, (v, c) in enumerate(zip(vs, uv)) if v is not vs[n - 1]]
                if len(pairs) < 3 or len({id(p[0]) for p in pairs}) < 3: continue
                if flip: pairs.reverse()
                try: f = bm.faces.new([p[0] for p in pairs])
                except ValueError: continue
                for l, (_, c) in zip(f.loops, pairs): l[lay].uv = (c[0], c[1] * 0.5 + v0)
                got.append(tints(j, i) if tints else col)
        self.add(bm, mat, col, None, smooth, uv='own', tints=got, **k)

    def rope(self, pts, r=0.014, col=ROPE, seg=5, **k):
        self.tube(pts, r, 'Rope', col, seg=seg, **k)

    def coil(self, c, r=0.17, turns=3, thick=0.02, col=ROPE):
        for i in range(turns): self.ring((c[0], c[1], c[2] + thick * (0.9 + 1.7 * i)), r - 0.008 * i, thick, 'Rope', self.jitter(col), seg=20, sides=6)

    def stripe(self, way, part=None):
        """Striped cloth has its stripes across `way`: its texture coordinates run along that, in metres / 0.2."""
        way = Vector(way).normalized()
        for (p, mat), b in self.bins.items():
            if mat != 'Striped' or part and p != part: continue
            i = 0
            for f in b['f']:
                for j, v in enumerate(f): b['uv'][i + j] = (b['uv'][i + j][0], Vector(b['v'][v]).dot(way) / 0.2)
                i += len(f)

    def shaded(self, reach=0.5, dark=0.35, **k):
        """Corners darkened, as at the ball, but with no floor underneath."""
        for b in self.bins.values(): b['v'] = [(x, y, z + 50) for x, y, z in b['v']]
        self.shade_corners(reach, dark, **k)
        for b in self.bins.values(): b['v'] = [(x, y, z - 50) for x, y, z in b['v']]
        return self

    def ball_of_iron(self, c, r=0.075): self.ball(c, r, 'Iron', IRON, seg=14)


# ---------------------------------------------------------------- materials, as Blender shows them

def image(name, color=True):
    for folder in (OUT, HEIST):
        path = os.path.join(folder, name + '.png')
        if os.path.exists(path):
            im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
            im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
            im.alpha_mode = 'CHANNEL_PACKED'
            return im


TEAM = (0.70, 0.10, 0.08)


def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = ballbase.plain(name)
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = [x for x in n if x.type == 'VERTEX_COLOR'][0]
    if name == 'Lamp':
        l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 6
        return m
    amount = col.outputs['Alpha']
    if name == 'Striped':  # the same stripes as in Ships.cginc
        uv, sep = n.new('ShaderNodeTexCoord'), n.new('ShaderNodeSeparateXYZ')
        l.new(uv.outputs['UV'], sep.inputs[0])
        k, f, s = n.new('ShaderNodeMath'), n.new('ShaderNodeMath'), n.new('ShaderNodeMath')
        k.operation, f.operation, s.operation = 'MULTIPLY', 'FRACT', 'LESS_THAN'
        k.inputs[1].default_value, s.inputs[1].default_value = 0.2 / 0.056, 0.45
        l.new(sep.outputs['Y'], k.inputs[0]); l.new(k.outputs[0], f.inputs[0]); l.new(f.outputs[0], s.inputs[0])
        amount = s.outputs[0]
    # The player's colour, where the paint takes it.
    src = b.inputs['Base Color'].links[0].from_socket if b.inputs['Base Color'].links else col.outputs['Color']
    tinted = n.new('ShaderNodeMix'); tinted.data_type, tinted.blend_type = 'RGBA', 'MULTIPLY'
    tinted.inputs['B'].default_value = (*TEAM, 1)
    l.new(amount, tinted.inputs['Factor']); l.new(src, tinted.inputs['A']); l.new(tinted.outputs['Result'], b.inputs['Base Color'])
    return m


kit.image, kit.material = image, material
