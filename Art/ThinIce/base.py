"""Thin Ice's workbench: Heist's (../Heist/kit.py), with Masquerade's cloth (../Masquerade/base.py) and the canal's own line.

Same axes: z is up, a model's front looks along -y. The canal is told by how far along it (s) and how far to the right of its
middle (x) things are, as in Sim/Course.cs: spot() and stand() say where that is here. maps.py says which map this is about.
"""
import importlib.util, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(HERE)
import maps
WORK = os.path.join(os.environ.get('SKATE_WORK', os.path.join(HERE, 'work')), maps.NOW)
os.makedirs(WORK, exist_ok=True)
os.environ['MASKED_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
_ = importlib.util.spec_from_file_location('masked', os.path.join(HERE, '..', 'Masquerade', 'base.py'))
masked = sys.modules['masked'] = importlib.util.module_from_spec(_); _.loader.exec_module(masked)
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, turn, move, rgb, shade
from masked import finish, ramp

HEIST = masked.HEIST
kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'ThinIce')
OWN = os.path.join(OUT, maps.FOLDER)  # what only this map has
os.makedirs(OWN, exist_ok=True)

kit.MATERIALS.update({
    'Snow': ('Snow', 4.0, 0.35, 0.0), 'Brick': ('Brick', 2.0, 0.2, 0.0), 'Paving': ('Paving', 3.0, 0.35, 0.0), 'Roof': ('Pantiles', 1.6, 0.35, 0.0), 'Thatch': ('Thatch', 1.5, 0.08, 0.0),
    'Panes': ('Panes', 0.0, 0.9, 0.0),   # windows: a picture of sixteen
    'Twig': ('Smooth', 1.0, 0.1, 0.0),   # too thin for the light map: lit by where on the canal it stands
    'Suit': ('Smooth', 1.0, 0.5, 0.0),   # skaters and onlookers: every vertex says how shiny it is, see finish()
})
kit.MATERIALS['One'] = kit.MATERIALS['Two'] = kit.MATERIALS['Suit']  # the numbers on their backs
GOLD, STEEL, WOOL, LYCRA, SKIN, LEATHER, SHELL = finish(0.72, True), finish(0.82, True), finish(0.06), finish(0.5), finish(0.4), finish(0.55), finish(0.85)

# ---------------------------------------------------------------- the line, as in Course.cs

LENGTH, RUNOUT, BEFORE, EASE, EVERY = 940.0, 80.0, 24.0, 16.0, 0.5
HALF = 5.0
BENDS = maps.BENDS


def bend(s):
    for a, b, r in BENDS:
        if a < s < b: return min(1.0, min(s - a, b - s) / EASE) / r
    return 0.0


def _line():
    n, start = int((LENGTH + RUNOUT + BEFORE) / EVERY) + 2, int(BEFORE / EVERY)
    ways, line = np.zeros(n), np.zeros((n, 2))
    for i in range(start + 1, n):
        half = ways[i - 1] + bend((i - start - 0.75) * EVERY) * EVERY / 2
        ways[i] = ways[i - 1] + bend((i - start - 0.5) * EVERY) * EVERY
        line[i] = line[i - 1] + np.array((math.sin(half), math.cos(half))) * EVERY
    for i in range(start - 1, -1, -1): line[i] = line[i + 1] - np.array((0, EVERY))
    return ways, line


WAYS, LINE = _line()


def course(s, x=0.0):
    """Unity's (x, z) of a place on the canal, and which way the canal goes there (radians from +z to the right). Past its ends it goes straight on."""
    t = (s + BEFORE) / EVERY
    i = int(min(max(t, 0), len(WAYS) - 1.001)); f = t - i
    k = min(max(f, 0.0), 1.0)
    way = WAYS[i] * (1 - k) + WAYS[i + 1] * k
    p = LINE[i] * (1 - f) + LINE[i + 1] * f
    return p[0] + math.cos(way) * x, p[1] - math.sin(way) * x, way


def spot(s, x, h=0.0):
    a, b, _ = course(s, x)
    return Vector((-a, -b, h))


def stand(s, x, h=0.0, face=0.0, size=1):
    """Puts a model there. face: which way its front looks, in degrees to the right of the way the canal goes."""
    a, b, way = course(s, x)
    return at((-a, -b, h), (0, 0, -math.degrees(way) - face), size)


# ---------------------------------------------------------------- the sky, which lights everything

SUN = Vector((-math.sin(maps.SUN), -math.cos(maps.SUN), 0))  # where it is, or went down, or whatever else is brightest
TOP = 4.0  # the brightest light the pictures hold, as sqrt(light / TOP)


def haze(x, y):
    """The colour of the air towards (x, y), low down. Skate.cginc has the same."""
    k = np.clip((x * SUN.x + y * SUN.y) * 0.5 + 0.5, 0, 1)
    cold, rose, warm = np.array(maps.COLD), np.array(maps.SIDE), np.array(maps.WARM)
    a = np.clip((k - 0.25) / 0.5, 0, 1)[..., None]; a = a * a * (3 - 2 * a)
    b = np.clip((k - 0.72) / 0.28, 0, 1)[..., None]; b = b * b
    c = cold * (1 - a) + rose * a
    return c * (1 - b) + warm * b


# ---------------------------------------------------------------- the model

class Model(masked.Model):
    """As in the kit; and join() takes in another model as it is, with its own texture coordinates."""

    def join(self, other, m, part=None):
        kept, self.place = self.place, Matrix.Identity(4)
        self.merge(other, m, part=part)
        self.place = kept

    def sweep(self, profile, s0, s1, step, mat, col, side=1, close=False, tint=None, smooth=60, **k):
        """Pulls a line of (x, height) spots along the canal. profile(s) gives them; side: -1 for the left bank. Its texture runs along with it."""
        n = max(1, int(round((s1 - s0) / step)))
        tile = kit.MATERIALS[mat][1] or 1.0
        bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv')
        rows, tints = [], []
        for i in range(n + 1):
            s = s0 + (s1 - s0) * i / n
            line, run, last, row = profile(s), 0.0, None, []
            for p in line:
                if last is not None: run += math.hypot(p[0] - last[0], p[1] - last[1])
                last = p
                row.append((bm.verts.new(spot(s, p[0] * side, p[1])), run, s, p[0]))
            rows.append(row)
        for a, b in zip(rows, rows[1:]):
            for i in range(len(a) - 1):
                q = [a[i], a[i + 1], b[i + 1], b[i]] if side > 0 else [a[i + 1], a[i], b[i], b[i + 1]]
                f = bm.faces.new([v[0] for v in q])
                for l, v in zip(f.loops, q): l[lay].uv = (v[2] / tile, v[1] * side / tile)
                if tint: tints.append(tint(sum(v[2] for v in q) / 4, sum(v[3] for v in q) / 4))
        self.add(bm, mat, col, None, smooth, uv='own', tints=tints or None, **k)


# ---------------------------------------------------------------- materials, as Blender shows them

def image(name, color=True):
    for folder in (OUT, HEIST, WORK):
        path = os.path.join(folder, name + '.png')
        if os.path.exists(path):
            im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
            im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
            im.alpha_mode = 'CHANNEL_PACKED'
            return im


GLOWS = 9.0  # how much brighter than its colour a flame or a bulb is
PANES = 2.6  # and a lit window


def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = masked.plain(name)
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = [x for x in n if x.type == 'VERTEX_COLOR'][0]
    def sums(op, a, v):
        x = n.new('ShaderNodeMath'); x.operation = op; l.new(a, x.inputs[0])
        if isinstance(v, (int, float)): x.inputs[1].default_value = v
        else: l.new(v, x.inputs[1])
        return x.outputs[0]
    if name in ('Suit', 'One', 'Two'):
        metal = sums('GREATER_THAN', col.outputs['Alpha'], 0.5)
        low = sums('SUBTRACT', col.outputs['Alpha'], sums('MULTIPLY', metal, 0.51))
        l.new(metal, b.inputs['Metallic']); l.new(sums('ADD', sums('MULTIPLY', low, -1 / 0.48), 1.0), b.inputs['Roughness'])
        for k in list(b.inputs['Base Color'].links): l.remove(k)
        l.new(col.outputs['Color'], b.inputs['Base Color'])
        uv = n.new('ShaderNodeSeparateXYZ'); l.new(n.new('ShaderNodeUVMap').outputs[0], uv.inputs[0])  # where it is tinted: see skater.py
        mix = n.new('ShaderNodeMix'); mix.data_type, mix.blend_type = 'RGBA', 'MULTIPLY'; l.new(sums('MAXIMUM', uv.outputs[0], uv.outputs[1]), mix.inputs['Factor'])
        mix.inputs['B'].default_value = (*TEAM, 1); l.new(col.outputs['Color'], mix.inputs['A']); l.new(mix.outputs['Result'], b.inputs['Base Color'])
    if name == 'Panes':
        t = [x for x in n if x.type == 'TEX_IMAGE'][0]
        for k in list(b.inputs['Base Color'].links): l.remove(k)
        l.new(t.outputs['Color'], b.inputs['Base Color']); l.new(t.outputs['Color'], b.inputs['Emission Color'])
        l.new(sums('MULTIPLY', sums('MULTIPLY', t.outputs['Alpha'], col.outputs['Alpha']), PANES), b.inputs['Emission Strength'])
    if name == 'Glow':
        l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = GLOWS
    return m


TEAM = (0.02, 0.12, 0.75)
kit.image, kit.material = image, material
