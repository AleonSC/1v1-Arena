"""Buzz Off's workbench: Heist's (../Heist/kit.py), with Masquerade's cloth (../Masquerade/base.py) and the way through a map.

BUZZ_MAP says which map: Garden, Arcade or Garage; without it, the house. "The house" below is whichever it is.

Everything is in units of ten centimetres. Models are written down in the house's own axes: x east, y north, z up. Unity's (x, y, z) is
(x, z, y) there, and Model.place turns it into Blender's own, half a turn round, which is what the kit's export expects.
The course comes straight from Sim/House.cs, or the map's own file there: move a knot in it, and near() here knows about it.
"""
import importlib.util, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__))
MAP = os.environ.get('BUZZ_MAP', '')
WORK = os.path.join(os.environ.get('BUZZ_WORK', os.path.join(HERE, 'work')), MAP)
os.makedirs(WORK, exist_ok=True)
os.environ['MASKED_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
_ = importlib.util.spec_from_file_location('masked', os.path.join(HERE, '..', 'Masquerade', 'base.py'))
masked = sys.modules['masked'] = importlib.util.module_from_spec(_); _.loader.exec_module(masked)
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, turn, move, rgb, shade
from masked import finish, ramp

HEIST = masked.HEIST
OUT = os.path.join(os.path.dirname(HEIST), 'BuzzOff')  # what every map uses
kit.OUT = OWN = os.path.join(OUT, MAP)              # what only this one does
os.makedirs(OWN, exist_ok=True)
SIM = os.path.join(kit.ROOT, 'Assets', 'Scripts', 'Scenarios', 'BuzzOff', 'Sim')
COURSE = os.path.join(SIM, (MAP or 'House') + '.cs')
masked.FINE = 1.0

# (texture, units per tile, smoothness, metalness). BuzzLook.cs has the same materials.
kit.MATERIALS.clear()
kit.MATERIALS.update({
    'Toy': ('Smooth', 1.0, 0.5, 0.0),          # painted things: every vertex says how shiny it is, see finish()
    'Grain': ('Grain', 4.0, 0.45, 0.0),        # planed wood
    'Rough': ('Grain', 3.0, 0.1, 0.0),         # sawn wood: studs, lath, crates
    'Weave': ('Weave', 1.6, 0.08, 0.0),        # cloth close up: the couch, stockings, felt
    'Pile': ('Pile', 1.6, 0.05, 0.0),          # the rug, in layers: alpha says how high
    'Paper': ('Paper', 4.0, 0.3, 0.0),         # crumpled paper, painted walls, books
    'Card': ('Card', 2.5, 0.12, 0.0),
    'Ginger': ('Ginger', 1.6, 0.25, 0.0),
    'Sheet': ('Sheet', 4.0, 0.62, 0.9),        # galvanised metal
    'Metal': ('Brushed', 2.0, 0.72, 1.0),
    'Plaster': ('Plaster', 6.0, 0.1, 0.0),
    'Brick': ('Brick', 10.0, 0.12, 0.0),
    'Stone': ('Granite', 5.0, 0.8, 0.0),       # the worktop
    'Print': ('Print', 0.0, 0.5, 0.0),         # one big sheet of labels, covers and dials
    'Twig': ('Twig', 0.0, 0.2, 0.0),           # cut out: needles
    'Fluff': ('Fluff', 0.0, 0.0, 0.0),         # cut out: dust, wadding
    'Glow': ('Smooth', 1.0, 0.5, 0.0),         # alpha: 0 steady, above that it twinkles in one of three beats
    'Glass': ('Smooth', 1.0, 0.97, 0.0),
    'Mist': ('Smooth', 1.0, 0.0, 0.0),         # halos and shafts of light, see BuzzMist.shader
    'Slab': ('Concrete', 5.0, 0.15, 0.0),      # paving, pots, floors
    'Lawn': ('Lawn', 3.2, 0.1, 0.0),
    'Damask': ('Damask', 9.0, 0.16, 0.0),      # Masquerade's wallpaper
    **{f'Wrap{i}': (f'Wrap{i}', 2.4, 0.62, 0.0) for i in range(6)},
})
SOFT = ('Twig', 'Fluff', 'Glow', 'Glass', 'Mist')   # not on the light maps
AIRY = ('Twig', 'Fluff', 'Mist')                    # and these one flies right through

MATT, WOOL, SATIN, SKIN, PLASTIC, CHINA, RUBBER = finish(0.05), finish(0.02), finish(0.45), finish(0.35), finish(0.68), finish(0.88), finish(0.25)
GOLD, STEEL, FOIL, IRON = finish(0.80, True), finish(0.84, True), finish(0.62, True), finish(0.45, True)
BRASS, SILVER, RED, GREEN, CREAM = '#d9a441', '#c9ccd2', '#a81e22', '#1f5a34', '#efe2c6'
AROUND = Matrix(((-1, 0, 0, 0), (0, -1, 0, 0), (0, 0, 1, 0), (0, 0, 0, 1)))

# ---------------------------------------------------------------- the course, as in the map's own file

def _knots():
    s = open(COURSE).read()
    s = s[s.index('knots =') + 7:]; s = re.sub(r'//.*', '', s[s.index('{') + 1:s.index('};')])
    return np.array([float(x.strip().rstrip('f')) for x in s.split(',') if x.strip()]).reshape(-1, 5)


KNOTS = _knots()
AREAS = [a.strip() for a in re.search(r'enum Area \{(.*?)\}', open(COURSE).read()).group(1).split(',')]


def _line(every=0.25, fine=24):
    p = KNOTS[:, [0, 2, 1]]; n = len(p); out, area = [], []
    for i in range(n):
        a, b, c, d = p[i - 1], p[i], p[(i + 1) % n], p[(i + 2) % n]
        ab, bc, cd = (np.sqrt(np.linalg.norm(q)) for q in (b - a, c - b, d - c))
        m = (c - b) + bc * ((b - a) / ab - (c - a) / (ab + bc)); w = (c - b) + bc * ((d - c) / cd - (d - b) / (bc + cd))
        for k in range(fine):
            t = k / fine
            out.append(b * (2 * t ** 3 - 3 * t * t + 1) + m * (t ** 3 - 2 * t * t + t) + c * (3 * t * t - 2 * t ** 3) + w * (t ** 3 - t * t)); area.append(int(KNOTS[i, 4]))
    out.append(p[0]); q = np.array(out)
    far = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))])
    count = int(round(far[-1] / every)); s = np.arange(count) * far[-1] / count
    return np.stack([np.interp(s, far, q[:, i]) for i in range(3)], 1), np.array(area)[np.clip(np.searchsorted(far, s, 'right') - 1, 0, len(area) - 1)], far[-1]


LINE, WHERE, LENGTH = _line()  # in the house's axes, every quarter of a unit


def spot(s):
    """A place on the course, and the way it goes there."""
    k = (s % LENGTH) / LENGTH * len(LINE); i = int(k) % len(LINE); j = (i + 1) % len(LINE); t = k - int(k)
    return Vector(LINE[i] * (1 - t) + LINE[j] * t), Vector(LINE[j] - LINE[i - 1]).normalized()


def start(area):
    i = AREAS.index(area); k = np.nonzero(WHERE == i)[0]
    return k[0] * LENGTH / len(LINE)


def near(p, r=0.0):
    """How much room there is between something of size r at p and the way the drones fly."""
    return float(np.sqrt(((LINE - np.asarray(tuple(p))) ** 2).sum(1).min())) - r


# ---------------------------------------------------------------- the model

class Model(masked.Model):
    """As in the kit, but written down in the house's axes; and with a few things a house needs."""

    def __init__(self, name, house=True):
        super().__init__(name)
        if house: self.place = AROUND.copy()

    def inside(self, m):
        """For `with`: everything in it stands in that place."""
        return _Inside(self, m)

    def toy(self, kind, *a, fin=PLASTIC, **k):
        """A painted thing: kind is the shape, fin how shiny it is."""
        getattr(self, kind)(*a, alpha=fin, **k)

    def join(self, other, m, part=None):
        self.merge(other, m, part=part or self.part)

    def panel(self, x0, x1, z0, z1, y, thick, mat, col, holes=(), axis='y', **k):
        """An upright sheet with square holes in it: from x0 to x1, z0 to z1, at y, thick deep. holes: (x0, x1, z0, z1). axis: which way it's thin."""
        xs = sorted({x0, x1, *[min(max(v, x0), x1) for h in holes for v in h[:2]]}); zs = sorted({z0, z1, *[min(max(v, z0), z1) for h in holes for v in h[2:]]})
        for a, b in zip(xs, xs[1:]):
            run = None
            for c, d in list(zip(zs, zs[1:])) + [(None, None)]:
                full = c is not None and b - a > 1e-6 and d - c > 1e-6 and not any(h[0] < (a + b) / 2 < h[1] and h[2] < (c + d) / 2 < h[3] for h in holes)
                if full: run = (run[0] if run else c, d)
                elif run and c is not None or run:
                    m, s = ((a + b) / 2, y, (run[0] + run[1]) / 2), (b - a, thick, run[1] - run[0])
                    if axis == 'x': m, s = (m[1], m[0], m[2]), (s[1], s[0], s[2])
                    if axis == 'z': m, s = (m[0], m[2], m[1]), (s[0], s[2], s[1])
                    self.box(m, s, mat, col, **k); run = None

    def print(self, corners, what, col='#ffffff', **k):
        """Something off the printed sheet: what is a name in textures.PRINTS."""
        import textures
        x, y, w, h = textures.PRINTS[what]; n = textures.SHEET
        e = 1.5
        self.quad(corners, 'Print', col, uv=((x + e) / n, 1 - (y + h - e) / n, (x + w - e) / n, 1 - (y + e) / n), **k)

    def label(self, c, size, what, rot=(0, 0, 0), col='#ffffff', bend=0.0, **k):
        """The same as a flat sticker: looks along -y before it is turned; bend: round something of this radius."""
        import textures
        x, y, w, h = textures.PRINTS[what]; n = textures.SHEET; e = 1.5
        u0, u1, v0, v1 = (x + e) / n, (x + w - e) / n, 1 - (y + h - e) / n, 1 - (y + e) / n
        bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); cut = 10 if bend else 1
        cols = []
        for i in range(cut + 1):
            t = i / cut - 0.5; X = t * size[0]; Y = 0.0
            if bend: X, Y = math.sin(t * size[0] / bend) * bend, bend - math.cos(t * size[0] / bend) * bend
            cols.append([(bm.verts.new((X, Y, z * size[1])), (u0 + (t + 0.5) * (u1 - u0), v)) for z, v in ((-0.5, v0), (0.5, v1))])
        for a, b in zip(cols, cols[1:]):
            q = [a[0], b[0], b[1], a[1]]; f = bm.faces.new([v for v, _ in q])
            for l, (_, uv) in zip(f.loops, q): l[lay].uv = uv
        self.add(bm, 'Print', col, at(c, rot), smooth=60 if bend else 1, uv='own', **k)

    def card(self, c, along, up, size, mat, col='#ffffff', cell=None, **k):
        """One cut-out card with its stalk at c: it grows along `along`, `size` (long, wide). cell: which part of the picture (u0, v0, u1, v1)."""
        a, b = Vector(along).normalized(), Vector(up)
        s = a.cross(b).normalized() * size[1] / 2; e = a * size[0]; c = Vector(c)
        self.quad([c - s, c + s, c + s + e, c - s + e], mat, col, uv=cell or (0, 0, 1, 1), **k)

    def wire(self, points, r, mat, col, seg=6, steps=4, **k):
        self.tube(points, r, mat, col, seg=seg, smooth_path=steps, **k)

    def bulb(self, p, col, r=0.055, beat=0, cap=True, way=(0, 0, 1)):
        """A fairy light: a bead of light in a green cap. LIGHTS hears of it."""
        w = Vector(way).normalized(); p = Vector(p)
        q = w.to_track_quat('Z', 'Y').to_euler(); rot = tuple(math.degrees(v) for v in q)
        self.ball(p, (r, r, r * 1.6), 'Glow', col, seg=8, rot=rot, alpha=beat / 4)
        if cap: self.toy('cyl', p - w * r * 1.7, r * 0.8, r * 1.4, 'Toy', '#16351f', seg=7, rot=rot, fin=RUBBER)
        BULBS.append((tuple(self.world(p)), col, r, beat))

    def world(self, p):
        """In the house's axes, wherever `inside` has put this."""
        return AROUND @ self.place @ Vector(p)

    def lamp(self, p, watts, size, col, beat=0):
        """A light for the light maps, no more than that."""
        LAMPS.append((tuple(self.world(p)), watts, size, tuple(rgb(col) if isinstance(col, str) else col), beat))


class _Inside:
    def __init__(self, model, m): self.model, self.m = model, m
    def __enter__(self): self.kept = self.model.place; self.model.place = self.kept @ self.m; return self.model
    def __exit__(self, *_): self.model.place = self.kept


FLAMES = []  # where a candle burns, or the fire: (where, how high)
BULBS = []   # (where, colour, how big, beat): every fairy light
LAMPS = []   # (where, how strong, how big, colour, beat): beat 1 is the fire, which flickers
FAIRY = ['#ff3a2c', '#ffb02e', '#38d06a', '#3c8cff', '#ff5ec4']


def string(m, points, every=0.9, r=0.05, cols=FAIRY, sag=0.0, wire=True, start=0, hang=None):
    """A string of fairy lights through points, sagging in between."""
    pts = [Vector(p) for p in points]; full = []
    for a, b in zip(pts, pts[1:]):
        n = max(2, int((b - a).length / 0.35))
        for i in range(n): t = i / n; full.append(a.lerp(b, t) + Vector((0, 0, -4 * sag * t * (1 - t))))
    full.append(pts[-1])
    if wire: m.toy('tube', full, 0.018, 'Toy', '#173a22', seg=4, fin=RUBBER, caps=False)
    run, i = 0.0, start
    for a, b in zip(full, full[1:]):
        run += (b - a).length
        if run >= every:
            run = 0.0; way = Vector(hang) if hang else Vector((math.sin(i * 2.4) * 0.6, math.cos(i * 2.4) * 0.6, -0.8 if i % 3 else 0.7))
            m.bulb(b + way.normalized() * r * 2.4, cols[i % len(cols)], r, 1 + i % 3, way=way); i += 1


# ---------------------------------------------------------------- materials, as Blender shows them

def image(name, color=True):
    for folder in (OWN, OUT, WORK, os.path.join(os.path.dirname(OUT), 'Masquerade')):
        path = os.path.join(folder, name + '.png')
        if os.path.exists(path):
            im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
            im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
            im.alpha_mode = 'CHANNEL_PACKED'
            return im


GLOWS = 6.0  # how much brighter than its colour a bulb is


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
    if name == 'Toy':
        metal = sums('GREATER_THAN', col.outputs['Alpha'], 0.5)
        low = sums('SUBTRACT', col.outputs['Alpha'], sums('MULTIPLY', metal, 0.51))
        l.new(metal, b.inputs['Metallic']); l.new(sums('ADD', sums('MULTIPLY', low, -1 / 0.48), 1.0), b.inputs['Roughness'])
        for k in list(b.inputs['Base Color'].links): l.remove(k)
        l.new(col.outputs['Color'], b.inputs['Base Color'])
    if name in ('Print', 'Twig', 'Fluff'):
        t = [x for x in n if x.type == 'TEX_IMAGE']
        if t:
            mix = n.new('ShaderNodeMix'); mix.data_type, mix.blend_type = 'RGBA', 'MULTIPLY'; mix.inputs['Factor'].default_value = 1
            l.new(t[0].outputs['Color'], mix.inputs['A']); l.new(col.outputs['Color'], mix.inputs['B']); l.new(mix.outputs['Result'], b.inputs['Base Color'])
            if name != 'Print': l.new(sums('GREATER_THAN', t[0].outputs['Alpha'], 0.4), b.inputs['Alpha'])
    if name == 'Pile':  # only the lowest layer, for Blender's eye: Unity cuts the pile out of the others
        t = n.new('ShaderNodeTexImage'); t.image = image('Rug'); l.new(t.outputs['Color'], b.inputs['Base Color'])
        l.new(sums('LESS_THAN', col.outputs['Alpha'], 0.05), b.inputs['Alpha'])
    if name == 'Glow':
        l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = GLOWS
    if name == 'Mist': b.inputs['Alpha'].default_value = 0.0
    return m


kit.image, kit.material = image, material
