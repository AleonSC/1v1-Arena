"""What's far away from the house: the sky, the hills and the town below, on a summer evening in the nineties. The street itself is street.py's.

    python3 outside.py            -> Outside.png  (a few minutes on 4 cores)
    python3 outside.py 4 24       a quick one, a quarter of the size and with 24 samples, into work/
    python3 outside.py 1 32 -30 0 only what lies between these two directions, into work/

One picture, all the way round, as seen from EYE, with nothing in it that's nearer than NEAR: that is all there to walk past, see street.py.
Street.shader puts it at the back of what the street's camera sees. Its alpha says what flickers there: stars, the drive-in.

Places are (x, z, y) as on the floor plan: x to the right, z out of the front door, y up. Directions are degrees clockwise from z.
"""
import random, time
from base import *
import bake

EYE = (-1.07, -1.25, 1.2)              # x, z, height: where you'd stand to see most of it through the open door
AROUND, UP = (-180.0, 180.0), (-10.0, 62.0)  # what the picture covers. Street.cginc and base.py have the same
SIZE = (5760, 1152)
NEAR = 165.0                           # what's closer than this is in street.py
HIGH = 17.0                            # nothing out there stands higher than this
FINE = SIZE[0] / (AROUND[1] - AROUND[0])  # dots to a degree
STREET = -16.0                         # which way the street runs that starts across from the door
SUN, MOON = -4.0, (81.0, 6.4)          # where the sun went down, and where the moon is
GLOWING, HAZE = 3.2, 1250.0
CARS = os.path.join(os.path.dirname(OUT), 'ProbableCause')

kit.MATERIALS.update({n: ('None', 1.0, s, 0.0) for n, s in (('Siding', 0.25), ('Shingle', 0.1), ('Coat', 0.3), ('Shiny', 0.8), ('Lawn', 0.05), ('Tar', 0.35), ('Leaves', 0.2), ('Bark', 0.1), ('Lit', 0), ('Alive', 0), ('Tower', 0.5))})
lin = lambda c: np.where(np.asarray(c, float) <= 0.04045, np.asarray(c, float) / 12.92, ((np.asarray(c, float) + 0.055) / 1.055) ** 2.4)
ease = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((np.asarray(v, float) - a) / (b - a), 0, 1))
D = math.radians
AHEAD, RIGHT = (math.sin(D(STREET)), math.cos(D(STREET))), (math.cos(D(STREET)), -math.sin(D(STREET)))
CORNER = (EYE[0] + (20 - EYE[1]) * math.tan(D(STREET)), 20.0)  # where the two streets meet


# ---------------------------------------------------------------- the lie of the land

def along(x, z):
    """How far up the street from the corner, and how far to the right of its middle."""
    a, b = np.asarray(x) - CORNER[0], np.asarray(z) - CORNER[1]
    return a * AHEAD[0] + b * AHEAD[1], a * RIGHT[0] + b * RIGHT[1]


def by_street(s, q): return CORNER[0] + AHEAD[0] * s + RIGHT[0] * q, CORNER[1] + AHEAD[1] * s + RIGHT[1] * q


def land(x, z):
    s, _ = along(x, z); x, z = np.asarray(x, float), np.asarray(z, float)
    right = x + 0.27 * np.maximum(z - 20, 0) - 21
    far = np.hypot(x, z)
    up = 8.5 * ease(8, 250, s) * (1 - ease(0, 130, right)) - 30 * ease(0, 300, right) - 9 * ease(30, 260, -right - 45)
    return -0.42 + up - 16 * ease(270, 900, s) * (1 - ease(0, 130, right)) + 3.0 * (np.sin(x * 0.011 + 1) * np.cos(z * 0.013)) * ease(120, 420, far)


def on(x, z, up=0.0): return spot(x, z, float(land(x, z)) + up)


def way(az, far): return EYE[0] + math.sin(D(az)) * far, EYE[1] + math.cos(D(az)) * far


# ---------------------------------------------------------------- the sky: worked out, not rendered

def grain(x, y, seed, octaves=5):
    """Smooth noise, about -1 to 1."""
    r = np.random.default_rng(seed); out, k, total = 0, 1.0, 0
    for _ in range(octaves):
        g = r.random((256, 256)); a, b = np.floor(x).astype(int), np.floor(y).astype(int); u, v = x - a, y - b; u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v)
        at_ = lambda i, j: g[(b + j) & 255, (a + i) & 255]
        out = out + k * ((at_(0, 0) * (1 - u) + at_(1, 0) * u) * (1 - v) + (at_(0, 1) * (1 - u) + at_(1, 1) * u) * v); total += k
        x, y, k = x * 2.03 + 11.3, y * 2.03 + 5.7, k * 0.5
    return out / total * 2 - 1


def heaven(az, el, clouds=True):
    """The colour of the sky, in linear light."""
    stops = [0, 2.5, 6, 11, 18, 30, 60]
    west = ['#ffb765', '#ff9360', '#e8686c', '#a24f86', '#5a4390', '#28306f', '#141b48']
    east = ['#7a5c93', '#66528f', '#4c4585', '#343a78', '#232d66', '#161f4e', '#0e1538']
    t = np.maximum(el, 0); pick = lambda cs: np.stack([np.interp(t, stops, [lin(rgb(c))[i] for c in cs]) for i in range(3)], -1)
    off = np.abs((az - SUN + 180) % 360 - 180); near = np.exp(-(off / 52.0) ** 2)[..., None]
    c = pick(west) * near + pick(east) * (1 - near)
    c = c + np.exp(-(off / 24.0) ** 2 - (np.maximum(el, 0) / 4.5) ** 2)[..., None] * np.array([0.55, 0.22, 0.05])
    if clouds:
        flat = 1 / np.maximum(np.sin(np.radians(np.maximum(el, 0) + 3.4)), 0.03)  # they lie in a layer, so they crowd together further down
        x, y = np.sin(np.radians(az)) * flat, np.cos(np.radians(az)) * flat
        n = grain(x * 0.62 + y * 0.25 + 40, y * 0.95 + 40, 5) + 0.35 * grain(x * 2.6 + 9, y * 4.4 + 9, 6, 4)
        thick = ease(0.02, 0.62, n) * ease(0.5, 3.5, el) * (1 - 0.55 * ease(16, 30, el))
        edge = ease(0.0, 0.35, thick) * (1 - ease(0.35, 1.0, thick))
        lit = lin(rgb('#ff8f66')) * near + lin(rgb('#8d6aa6')) * (1 - near); dark = lin(rgb('#6d3f72')) * near + lin(rgb('#2f3264')) * (1 - near)
        cloud = dark + (lit - dark) * (np.clip(0.18 + 0.9 * edge, 0, 1) * (1 - 0.6 * ease(8, 26, el)))[..., None]
        c = c + (cloud - c) * (0.78 * thick)[..., None]
        return c, thick
    return c, np.zeros(az.shape)


def moon(az, el, c, thick):
    """A crescent, with its dark side just visible, and its light on the haze around it."""
    a, b, r = (az - MOON[0]) * math.cos(D(MOON[1])), el - MOON[1], 1.15
    d = np.hypot(a, b); inside = ease(r + 0.04, r - 0.04, d)
    z = np.sqrt(np.maximum(r * r - d * d, 0)) / r; way_ = np.array([-0.78, -0.28, -0.42]); way_ = way_ / np.linalg.norm(way_)
    sun = np.clip((a / r * way_[0] + b / r * way_[1] + z * way_[2]) * 3.2, 0, 1) ** 0.6
    spots = 1 - 0.28 * ease(0.0, 0.5, grain(a * 2.1 + 20, b * 2.1 + 20, 9, 3))
    face = lin(rgb('#fff0cf')) * (sun * spots * 1.5)[..., None] + c * 0.75 + lin(rgb('#3a4274')) * 0.22
    c = c + (np.exp(-(d / 2.0) ** 1.3) * 0.075 + np.exp(-(d / 7.0) ** 1.4) * 0.030)[..., None] * np.array([1.0, 0.92, 0.85])
    k = (inside * (1 - 0.45 * thick))[..., None]; return c * (1 - k) + face * k


def stars(shape, thick):
    """Their light, and nothing else."""
    from scipy.ndimage import gaussian_filter
    h, w = shape; r = np.random.default_rng(12); k = w / (AROUND[1] - AROUND[0]) / FINE; out = np.zeros((h, w, 3))
    for n in range(2600):
        az, el = r.uniform(-180, 180), 32 - r.random() ** 1.3 * 27 if n < 1600 else math.degrees(math.asin(r.uniform(math.sin(D(32)), math.sin(D(UP[1])))))
        x, y = (az - AROUND[0]) / (AROUND[1] - AROUND[0]) * w, (el - UP[0]) / (UP[1] - UP[0]) * h; i, j = int(x), int(y)
        off = abs((az - SUN + 180) % 360 - 180); fade = ease(7, 24, el + 8 * ease(30, 95, off)) * (0.2 + 0.8 * ease(25, 95, off))
        if not (0 <= i < w and 0 <= j < h) or math.hypot(az - MOON[0], el - MOON[1]) < 1.8: continue
        p = (0.16 + 2.4 * r.random() ** 7) * fade * (1 - thick[j, i]) ** 2; out[j, i] += np.array([1, 0.92, 0.85] if r.random() < 0.3 else [0.82, 0.9, 1]) * p * 6.5 * k * k
    return gaussian_filter(out, (0.72 * max(k, 0.5), 0.72 * max(k, 0.5), 0))


# ---------------------------------------------------------------- materials

def stuff(name):
    """Paint is in the vertices' colours. On what shines by itself, alpha is how strongly. Everything drowns in the evening's haze further off."""
    m = bpy.data.materials.get('Out' + name)
    if m: return m
    m = bpy.data.materials.new('Out' + name); m.use_nodes = True; nt = m.node_tree; n, l = nt.nodes, nt.links; n.clear()
    def node(kind, inputs=(), **k):
        x = n.new('ShaderNode' + kind)
        for a, v in k.items(): setattr(x, a, v)
        for a, v in dict(inputs).items():
            if isinstance(v, bpy.types.NodeSocket): l.new(v, x.inputs[a])
            else: x.inputs[a].default_value = v
        return x
    def sums(op, a, b=0.0, c=0.0): return node('Math', {0: a, 1: b, 2: c}, operation=op).outputs[0]
    col = node('VertexColor', layer_name='Col'); paint = col.outputs['Color']; geo = node('NewGeometry'); xyz = node('SeparateXYZ', {0: geo.outputs['Position']})
    def times(c, k): return node('VectorMath', {0: c, 'Scale': k}, operation='SCALE').outputs[0]
    def noise(size, detail=3.0): return node('TexNoise', {'Vector': geo.outputs['Position'], 'Scale': size, 'Detail': detail}).outputs[0]
    if name in ('Lit', 'Alive'):
        s = node('Emission', {'Color': paint, 'Strength': sums('MULTIPLY', sums('MULTIPLY', col.outputs['Alpha'], GLOWING), sums('MULTIPLY_ADD', noise(1.3), 1.1, 0.45))})
        if name == 'Alive': l.new(sums('MULTIPLY', s.inputs['Strength'].links[0].from_socket, sums('MULTIPLY_ADD', node('LightPath').outputs['Is Camera Ray'], 0.9, 0.1)), s.inputs['Strength'])  # it flickers, so it can't light what's round it
    elif name == 'Tower':
        # Offices: a grid of windows, some of them still lit.
        cell = node('CombineXYZ', {0: sums('FLOOR', sums('DIVIDE', sums('ADD', xyz.outputs[0], xyz.outputs[1]), 3.0)), 1: sums('FLOOR', sums('DIVIDE', xyz.outputs[2], 3.4)), 2: node('ObjectInfo').outputs['Random']})
        luck = node('TexWhiteNoise', {'Vector': cell.outputs[0]})
        inx, iny = sums('FRACT', sums('DIVIDE', sums('ADD', xyz.outputs[0], xyz.outputs[1]), 3.0)), sums('FRACT', sums('DIVIDE', xyz.outputs[2], 3.4))
        pane = sums('MULTIPLY', sums('MULTIPLY', sums('GREATER_THAN', inx, 0.25), sums('GREATER_THAN', iny, 0.35)), sums('GREATER_THAN', luck.outputs[0], 0.58))
        tone = node('Mix', {'Factor': luck.outputs[0], 'A': (1.0, 0.62, 0.26, 1), 'B': (0.95, 0.9, 0.72, 1)}, data_type='RGBA')
        s = node('AddShader', {0: node('Emission', {'Color': tone.outputs['Result'], 'Strength': sums('MULTIPLY', pane, 1.25)}).outputs[0], 1: node('BsdfDiffuse', {'Color': paint}).outputs[0]})
    else:
        c, rough = paint, 1 - kit.MATERIALS[name][2]
        if name == 'Siding': c = times(paint, sums('MULTIPLY_ADD', sums('GREATER_THAN', sums('FRACT', sums('DIVIDE', xyz.outputs[2], 0.17)), 0.16), 0.45, 0.6))
        if name == 'Shingle': c = times(paint, sums('MULTIPLY', sums('MULTIPLY_ADD', sums('GREATER_THAN', sums('FRACT', sums('DIVIDE', xyz.outputs[2], 0.13)), 0.22), 0.4, 0.62), sums('MULTIPLY_ADD', noise(4.0), 0.8, 0.6)))
        if name == 'Lawn': c = times(times(paint, sums('MULTIPLY_ADD', noise(0.35), 1.0, 0.5)), sums('MULTIPLY_ADD', noise(14.0, 2.0), 1.2, 0.4))
        if name == 'Tar': c = times(paint, sums('MULTIPLY_ADD', noise(1.1, 5.0), 0.9, 0.55))
        s = node('BsdfPrincipled', {'Base Color': c, 'Roughness': rough})
        if name == 'Leaves':
            half = node('BsdfTranslucent', {'Color': paint}); s = node('MixShader', {0: 0.42, 1: s.outputs[0], 2: half.outputs[0]})
    # The haze takes the colour of the sky low over the place.
    off = node('VectorMath', {0: geo.outputs['Incoming'], 1: -spot(math.sin(D(SUN)), math.cos(D(SUN)))}, operation='DOT_PRODUCT').outputs['Value']
    tone = node('ValToRGB', {0: sums('MULTIPLY_ADD', off, 0.5, 0.5)}); e = tone.color_ramp.elements
    for x, (at_, c) in zip([e[0], e.new(0.72), e[1]], ((0.3, '#4b4478'), (0.78, '#8a5a86'), (1.0, '#e08a6c'))): x.position = at_; x.color = (*lin(rgb(c)), 1)
    far = sums('SUBTRACT', 1.0, sums('EXPONENT', sums('DIVIDE', node('CameraData').outputs['View Distance'], -HAZE)))
    fog = node('MixShader', {0: sums('MULTIPLY', far, node('LightPath').outputs['Is Camera Ray']), 1: s.outputs[0], 2: node('Emission', {'Color': tone.outputs[0], 'Strength': 0.85}).outputs[0]})
    l.new(fog.outputs[0], node('OutputMaterial').inputs[0]); return m


# ---------------------------------------------------------------- things

made = {}


def put(model, matrix):
    """Stands a model there. The same one again costs nearly nothing."""
    if id(model) not in made:
        _, objects = model.objects(False); made[id(model)] = [model, [o.data for o in objects]]
        for o in objects: bpy.data.objects.remove(o)
    for me in made[id(model)][1]:
        o = bpy.data.objects.new(me.name, me); o.matrix_world = matrix; bpy.context.scene.collection.objects.link(o)


def place(model, x, z, facing=0.0, up=0.0, size=1.0): put(model, Matrix.Translation(on(x, z, up)) @ turn(z=-facing) @ scale(size))


def raw(name, v, f, col, mat, smooth=False):
    """A mesh straight from numbers. col: one colour for each face."""
    me = bpy.data.meshes.new(name); me.from_pydata(v, [], f)
    n = len(f[0]); a = np.ones((len(f) * n, 4), np.float32); a[:, :3] = np.repeat(np.asarray(col, np.float32), n, 0)
    me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color_srgb', a.ravel())
    me.polygons.foreach_set('use_smooth', [smooth] * len(f)); me.materials.append(stuff(mat)); return me


class Meshes:
    """Like a Model, for meshes that are there already."""
    def __init__(self, *all_): made[id(self)] = [self, list(all_)]


def tree(seed, tall=8.5, wide=3.0, leaves=9000, tones=('#2f4a22', '#3d5c2a', '#4a6a2c')):
    """Leaves on the outsides of a heap of balls, and the branches that hold them up."""
    r = np.random.default_rng(seed); m = Model('t'); base = tall * 0.30; tips = []
    for i in range(15):
        a = i * 2.4 + r.uniform(-0.4, 0.4); k = (i + 0.5) / 15; h = base + (tall - base) * (0.12 + 0.76 * k); out = wide * math.sin(math.pi * (0.18 + 0.72 * k)) * r.uniform(0.5, 0.88)
        tips.append((np.array([math.cos(a) * out, math.sin(a) * out, h]), r.uniform(0.34, 0.52) * wide * (1.12 - 0.42 * k)))
    lean = r.uniform(-0.25, 0.25, 2); m.tube([(0, 0, -0.3), (lean[0] * 0.5, lean[1] * 0.5, base), (lean[0], lean[1], tall * 0.72)], [0.036 * tall, 0.024 * tall, 0.008 * tall], 'Bark', '#4a3a2c', seg=8, smooth_path=4)
    for p, _ in tips: t = min(0.9, max(0.25, p[2] / tall - 0.18)); m.tube([(lean[0] * t, lean[1] * t, tall * t * 0.8), tuple(p * np.array([0.55, 0.55, 0.92])), tuple(p)], [0.011 * tall, 0.007 * tall, 0.003 * tall], 'Bark', '#4a3a2c', seg=5, smooth_path=3)
    weight = np.array([q ** 2 for _, q in tips]); which = r.choice(len(tips), leaves, p=weight / weight.sum())
    d = r.normal(size=(leaves, 3)); d /= np.linalg.norm(d, axis=1, keepdims=True); d[:, 2] = np.where(d[:, 2] < -0.35, -d[:, 2] * 0.6, d[:, 2])
    c = np.array([tips[i][0] for i in which]) + d * (np.array([tips[i][1] for i in which]) * r.uniform(0.62, 1.10, leaves))[:, None] * np.array([1, 1, 0.82])
    n = d + r.normal(size=d.shape) * 0.6; n /= np.linalg.norm(n, axis=1, keepdims=True); u = np.cross(n, r.normal(size=d.shape)); u /= np.linalg.norm(u, axis=1, keepdims=True); w = np.cross(n, u)
    s = r.uniform(0.09, 0.17, leaves)[:, None] * tall / 8.5 * math.sqrt(9000 / leaves); v = np.stack([c - u * s, c - w * s * 0.6, c + u * s, c + w * s * 0.6], 1).reshape(-1, 3)
    pal = np.array([rgb(t) for t in tones]); col = pal[r.integers(0, len(pal), leaves)] * r.uniform(0.75, 1.2, (leaves, 1))
    _, wood = m.objects(False); bark = [o.data for o in wood]; [bpy.data.objects.remove(o) for o in wood]
    return Meshes(*bark, raw('leaves', v.tolist(), np.arange(leaves * 4).reshape(-1, 4).tolist(), np.clip(col, 0, 1), 'Leaves'))


def borrowed(file, name, paint=None):
    """A model from another game. paint: the colour of what is painted there."""
    bpy.ops.import_scene.fbx(filepath=os.path.join(CARS, file + '.fbx')); out = []
    for o in list(bpy.context.selected_objects):
        if o.type == 'MESH' and o.name.split('.')[0] == name:
            me = o.data.copy(); me.transform(o.matrix_world); me.materials.clear(); me.materials.append(stuff('Shiny'))
            if me.color_attributes and me.color_attributes[0].name != 'Col': me.color_attributes[0].name = 'Col'
            c = me.color_attributes['Col']; a = np.empty(len(c.data) * 4, np.float32); c.data.foreach_get('color_srgb', a); a = a.reshape(-1, 4)
            if paint: a[a[:, 3] > 0.75, :3] = rgb(paint)
            c.data.foreach_set('color_srgb', a.ravel()); out.append(me)
    for o in list(bpy.context.selected_objects): bpy.data.objects.remove(o)
    return Meshes(*out)


WARM = ['#ffc278', '#ffb45e', '#ffd598', '#ffa94e', '#ffe0ae']


def window(m, r, x, z, w, h, lit, trim, y=0.0, near=True):
    """On a wall that looks along -y: frame, bars, and a lit room behind curtains, a television, or the dark."""
    if near:
        m.box((x, y - 0.03, z), (w + 0.2, 0.09, h + 0.2), 'Coat', trim); m.box((x, y - 0.07, z - h / 2 - 0.1), (w + 0.32, 0.16, 0.07), 'Coat', trim)
    e = y - 0.085 if near else y - 0.03; mat, tone, k = ('Alive', '#6f9cff', 0.5) if lit == 'tv' else ('Lit', r.choice(WARM), r.uniform(0.36, 0.72)) if lit else ('Shiny', '#141a30', 0)
    m.quad([(x - w / 2, e, z - h / 2), (x + w / 2, e, z - h / 2), (x + w / 2, e, z + h / 2), (x - w / 2, e, z + h / 2)], mat, tone, alpha=k)
    if not near: return
    if lit:  # curtains, lit from behind
        c = r.choice(['#c98a4a', '#b8744a', '#c9a05a', '#a8705a']) if lit != 'tv' else '#3c558c'
        for s in (-1, 1): q = w * r.uniform(0.16, 0.30); a = x + s * (w / 2 - q / 2); m.quad([(a - q / 2, e - 0.006, z - h / 2), (a + q / 2, e - 0.006, z - h / 2), (a + q / 2, e - 0.006, z + h / 2), (a - q / 2, e - 0.006, z + h / 2)], mat, c, alpha=k * 0.55)
    m.box((x, e - 0.012, z), (0.045, 0.03, h), 'Coat', trim); m.box((x, e - 0.012, z), (w, 0.03, 0.055), 'Coat', trim)
    if w > 1.5: [m.box((x + s * w / 4, e - 0.012, z), (0.035, 0.03, h), 'Coat', trim) for s in (-1, 1)]


def House(seed, w=9.5, d=8.0, floors=2, walls='#8d9a8a', roof='#3b3330', trim='#e9e2d0', door='#7c2f28', front=False, porch=True, garage=0, lights=0.6):
    """The neighbours'. Its front looks along -y. front: the gable faces the street. garage: which side it's on."""
    m = Model('h%d' % seed); r = random.Random(seed); h, step = 2.75 * floors + 0.35, 0.5
    m.box((0, 0, step / 2 - 0.5), (w - 0.1, d - 0.1, step + 1.0), 'Coat', '#6d655c'); m.box((0, 0, step + h / 2), (w, d, h), 'Siding', walls)
    for sx in (-1, 1):
        for sy in (-1, 1): m.box((sx * w / 2, sy * d / 2, step + h / 2), (0.17, 0.17, h), 'Coat', trim)
    top = step + h; over = 0.5
    def gable(ww, dd, x, y, z, turned, pitch=0.62):
        """A roof over ww by dd, its ridge along x unless it's turned."""
        keep, m.place = m.place, m.place @ move(x, y, z) @ turn(z=90 if turned else 0); a, b = (dd, ww) if turned else (ww, dd); rise = b / 2 * pitch; tilt = math.degrees(math.atan(pitch)); long = (b / 2 + over) / math.cos(math.radians(tilt))
        for s in (-1, 1):
            m.box((0, s * (b / 2 + over) / 2, rise - (b / 2 + over) / 2 * pitch + 0.08), (a + over * 1.4, long, 0.14), 'Shingle', roof, rot=(-s * tilt, 0, 0))
            m.box((0, s * (b / 2 + over), -over * pitch + 0.02), (a + over * 1.4, 0.07, 0.17), 'Coat', trim)
        for s in (-1, 1):
            q = s * a / 2; m.slab([(-b / 2, 0), (b / 2, 0), (0, rise)], 0.06, 'Siding', walls, m=move(q - 0.03, 0, 0) @ turn(z=90) @ turn(x=90) @ move(0, 0, -0.06))
            for t in (-1, 1): m.box((s * (a / 2 + over * 0.7), t * (b / 2 + over) / 2, rise - (b / 2 + over) / 2 * pitch + 0.03), (0.06, long, 0.2), 'Coat', trim, rot=(-t * tilt, 0, 0))
        m.place = keep; return rise
    rise = gable(w, d, 0, 0, top, front)
    if front: window(m, r, 0, top + rise * 0.36, 0.8, 0.95, r.random() < 0.5, trim, -d / 2 - 0.03)
    # The front: the door on one side of the middle, a big window on the other, bedrooms above.
    side = r.choice((-1, 1)); y = -d / 2; dx = side * w * 0.16
    m.box((dx, y - 0.02, step + 1.08), (1.12, 0.1, 2.2), 'Coat', trim); m.box((dx, y - 0.06, step + 1.03), (0.92, 0.08, 2.05), 'Shiny', door); m.box((dx, y - 0.105, step + 1.62), (0.5, 0.02, 0.4), 'Lit', '#ffcf8a', alpha=0.45)
    watching = r.random() < 0.45; window(m, r, -side * w * 0.22, step + 1.42, 2.1, 1.45, 'tv' if watching else r.random() < lights + 0.25, trim, y)
    if w > 9: window(m, r, side * w * 0.38, step + 1.5, 0.95, 1.3, r.random() < lights, trim, y)
    if floors > 1:
        for x in (-0.33, 0.0, 0.33): window(m, r, x * w, step + 2.75 + 1.55, 1.0, 1.35, r.random() < lights, trim, y)
    for s in (-1, 1):  # its sides
        keep, m.place = m.place, m.place @ turn(z=90 * s)
        for f in range(floors):
            for x in (-0.25, 0.25): window(m, r, x * d, step + 1.5 + 2.75 * f, 0.95, 1.3, r.random() < lights * 0.75, trim, -w / 2)
        m.place = keep
    m.lathe([(0.06, 0), (0.09, 0.08), (0.05, 0.2)], 'Lit', '#ffcf86', c=(dx + side * 0.8, y - 0.14, step + 1.9), seg=8, alpha=1.7)
    if porch:
        a, b = -w * 0.46, w * 0.46; m.box((0, y - 1.0, step - 0.12), (b - a, 2.0, 0.2), 'Coat', '#8b8173'); m.box((0, y - 1.0, step - 0.6), (b - a - 0.2, 1.8, 0.9), 'Coat', '#4a443e')
        m.box((0, y - 1.05, step + 2.62), (b - a + 0.4, 2.3, 0.16), 'Shingle', roof, rot=(7, 0, 0)); m.box((0, y - 2.12, step + 2.42), (b - a + 0.4, 0.1, 0.22), 'Coat', trim)
        for x in (a + 0.1, dx - 0.85, dx + 0.85, b - 0.1): m.box((x, y - 1.9, step + 1.2), (0.14, 0.14, 2.4), 'Coat', trim)
        for x0, x1 in ((a + 0.1, dx - 0.85), (dx + 0.85, b - 0.1)):
            if x1 - x0 < 0.5: continue
            m.box(((x0 + x1) / 2, y - 1.9, step + 0.85), (x1 - x0, 0.07, 0.07), 'Coat', trim); m.box(((x0 + x1) / 2, y - 1.9, step + 0.14), (x1 - x0, 0.05, 0.05), 'Coat', trim)
            for i in range(int((x1 - x0) / 0.16)): m.box((x0 + 0.12 + i * 0.16, y - 1.9, step + 0.5), (0.04, 0.04, 0.7), 'Coat', trim)
        for i in range(3): m.box((dx, y - 2.1 - i * 0.28, step - 0.17 - i * 0.17 - 0.2), (1.5, 0.32, 0.4), 'Coat', '#8b8173')
    else: m.box((dx, y - 0.55, step - 0.35), (1.7, 1.1, 0.6), 'Coat', '#8b8173'); m.box((dx, y - 0.6, step + 2.45), (1.9, 1.2, 0.12), 'Shingle', roof)
    if garage:
        x = garage * (w / 2 + 1.9); m.box((x, 0.8, 1.35), (3.8, 5.8, 2.7), 'Siding', walls); gable(3.8, 5.8, x, 0.8, 2.7, True, 0.5); m.box((x, -2.14, 1.12), (2.7, 0.08, 2.24), 'Coat', trim)
        for i in range(4): m.box((x, -2.19, 0.3 + i * 0.55), (2.6, 0.05, 0.49), 'Coat', shade(trim, 0.9), bevel=0.02, seg=1)
        m.quad([(x - 1.3, -2.2, 0.0), (x - 1.3, -11.5, -0.5), (x + 1.3, -11.5, -0.5), (x + 1.3, -2.2, 0.0)], 'Tar', '#77736c')
    m.box((side * w * -0.3, d * 0.12, top + rise * 0.75), (0.75, 0.6, rise * 1.1 + 0.8), 'Coat', '#6e4336'); m.box((side * w * -0.3, d * 0.12, top + rise * 1.3 + 0.42), (0.87, 0.72, 0.13), 'Coat', '#57352b')
    r2 = random.Random(seed + 50)  # bushes along the front
    for i in range(7):
        x = -w / 2 + (i + 0.5) * w / 7
        if abs(x - dx) > 1.1: m.ball((x, y - (2.45 if porch else 0.7), 0.25), (0.62, 0.5, r2.uniform(0.45, 0.8)), 'Leaves', shade('#2c4526', r2.uniform(0.8, 1.2)), seg=10)
    return m


def Hut(seed):
    """A house down in the town: walls, a roof, and who's at home."""
    r = random.Random(seed); m = Model('u%d' % seed); w, d, floors = r.uniform(8, 12), r.uniform(7, 9), r.choice((1, 1, 2)); h = 2.8 * floors + 0.3
    wall = r.choice(['#8f8a80', '#7c8790', '#9c8f7a', '#75806f', '#8e7467', '#a29c90']); roof = r.choice(['#37302f', '#4a3a34', '#33363f', '#543f38'])
    m.box((0, 0, h / 2 - 1), (w, d, h + 2), 'Coat', wall); rise = d / 2 * 0.55
    m.slab([(-d / 2 - 0.4, 0), (d / 2 + 0.4, 0), (0, rise)], w + 0.7, 'Coat', roof, m=move(-w / 2 - 0.35, 0, h) @ turn(z=90) @ turn(x=90))
    for turned, wide, deep in ((0, w, d), (180, w, d), (90, d, w), (-90, d, w)):
        keep, m.place = m.place, turn(z=turned)
        for f in range(floors):
            for i in range(3):
                if r.random() < 0.40: window(m, r, (i - 1) * wide * 0.3, 1.55 + f * 2.8, r.choice((1.0, 1.0, 1.7)), 1.25, 'tv' if r.random() < 0.16 else True, '#ffffff', -deep / 2, False)
        m.place = keep
    return m


def Lamp(tall=6.6):
    """A street lamp with a long arm that reaches out over the road (along -y)."""
    m = Model('lamp'); m.cyl((0, 0, tall / 2), 0.085, tall, 'Coat', '#6f7274', r2=0.055, seg=8); m.cyl((0, 0, 0.3), 0.14, 0.6, 'Coat', '#6f7274', seg=8)
    m.tube([(0, 0, tall - 0.1), (0, -0.5, tall + 0.32), (0, -1.7, tall + 0.45)], 0.04, 'Coat', '#6f7274', seg=6, smooth_path=4); m.box((0, -1.95, tall + 0.43), (0.26, 0.62, 0.13), 'Coat', '#7d8082', bevel=0.04)
    m.ball((0, -1.98, tall + 0.35), (0.12, 0.24, 0.09), 'Lit', '#ffbe6e', seg=10, alpha=7.0); return m


def Bike():
    """Left lying on the lawn."""
    m = Model('bike'); k = '#1e1e22'; c = '#c22f3a'
    for x in (-0.48, 0.48): m.ring((x, 0, 0.30), 0.27, 0.022, 'Coat', k, rot=(90, 0, 0), seg=24, sides=6); m.cyl((x, 0, 0.30), 0.03, 0.07, 'Shiny', '#b8bcc0', rot=(90, 0, 0), seg=8); [m.tube([(x - math.cos(a) * 0.26, 0, 0.30 - math.sin(a) * 0.26), (x + math.cos(a) * 0.26, 0, 0.30 + math.sin(a) * 0.26)], 0.004, 'Shiny', '#b8bcc0', seg=4) for a in (i * math.pi / 7 for i in range(7))]
    for a, b in (((-0.48, 0.30), (-0.06, 0.28)), ((-0.06, 0.28), (-0.17, 0.66)), ((-0.17, 0.62), (0.34, 0.66)), ((-0.06, 0.28), (0.35, 0.60)), ((-0.48, 0.30), (-0.16, 0.62)), ((0.48, 0.30), (0.33, 0.78))): m.tube([(a[0], 0, a[1]), (b[0], 0, b[1])], 0.018, 'Shiny', c, seg=6)
    m.box((-0.18, 0, 0.71), (0.28, 0.13, 0.06), 'Coat', k, bevel=0.03); m.tube([(0.22, -0.28, 0.93), (0.33, -0.18, 0.82), (0.33, 0.18, 0.82), (0.22, 0.28, 0.93)], 0.014, 'Shiny', '#b8bcc0', seg=6); return m


def Flamingo():
    m = Model('flamingo'); p = '#f0648c'; m.ball((0, 0, 0.62), (0.13, 0.24, 0.13), 'Coat', p, seg=14, rot=(-12, 0, 0)); m.tube([(0, -0.18, 0.66), (0, -0.30, 0.80), (0, -0.20, 0.96), (0, -0.27, 1.08), (0, -0.36, 1.03)], [0.045, 0.035, 0.03, 0.045, 0.035], 'Coat', p, seg=8, smooth_path=4)
    m.tube([(0, -0.37, 1.03), (0, -0.44, 0.96)], [0.028, 0.008], 'Coat', '#26222a', seg=6); [m.tube([(x, 0, 0.55), (x, 0.02, -0.1)], 0.011, 'Coat', '#8a8d90', seg=5) for x in (-0.05, 0.05)]; return m


def Mailbox():
    m = Model('mail'); m.box((0, 0, 0.5), (0.1, 0.1, 1.05), 'Coat', '#d9d0bd'); m.box((0, -0.05, 1.10), (0.22, 0.52, 0.16), 'Shiny', '#30466e'); m.cyl((0, -0.05, 1.18), 0.11, 0.52, 'Shiny', '#30466e', rot=(90, 0, 0), seg=16); m.box((0.125, -0.1, 1.27), (0.015, 0.03, 0.2), 'Coat', '#d23a2c'); m.box((0.125, -0.15, 1.34), (0.015, 0.12, 0.08), 'Coat', '#d23a2c'); return m


def WaterTower():
    m = Model('water'); tone = '#b9bcc4'
    m.lathe([(0.6, 24), (3.4, 26), (6.0, 28.6), (6.6, 31.5), (6.2, 34.0), (4.4, 36.2), (1.6, 37.4), (0, 37.6)], 'Shiny', tone, seg=40); m.cyl((0, 0, 12), 0.9, 25, 'Coat', '#8f939c', seg=14); m.ring((0, 0, 30.0), 6.75, 0.14, 'Coat', '#6f737c', seg=40, sides=6)
    for i in range(6): a = i * math.pi / 3 + 0.3; m.tube([(math.cos(a) * 8.0, math.sin(a) * 8.0, -6), (math.cos(a) * 6.3, math.sin(a) * 6.3, 29.5)], 0.24, 'Coat', '#8f939c', seg=6)
    for z in (6, 16): m.ring((0, 0, z), 8.0 - (z + 6) * 0.048, 0.1, 'Coat', '#8f939c', seg=6, sides=5)
    # The town's name, all round.
    cu = bpy.data.curves.new('t', 'FONT'); cu.body, cu.size, cu.extrude, cu.align_x, cu.align_y = 'ARENA', 3.9, 0.05, 'CENTER', 'CENTER'; cu.offset = 0.06; me = kit.evaluated(kit.temp(cu)); bm = bmesh.new(); bm.from_mesh(me)
    for v in bm.verts: a = v.co.x / 6.7; z = 31.6 + v.co.y; q = 6.72 + v.co.z - 0.02 * (z - 31.4) ** 2; v.co = (math.sin(a) * q, -math.cos(a) * q, z)
    m.add(bm, 'Coat', '#a02a2a'); m.ball((0, 0, 38.0), 0.4, 'Lit', '#ff2a1e', seg=8, alpha=6.0); return m


def Church():
    m = Model('church'); w = '#d8d2c4'; m.box((0, 0, 3), (9, 17, 9), 'Siding', w); m.slab([(-5, 0), (5, 0), (0, 5.2)], 17.8, 'Coat', '#33323a', m=move(0, 8.9, 7.5) @ turn(x=90)); m.box((0, -9.5, 6), (4, 4, 15), 'Siding', w)
    m.cyl((0, -9.5, 18.6), 2.9, 10.5, 'Coat', '#33323a', r2=0.05, seg=4, rot=(0, 0, 45)); [m.quad([(x - .35, -11.55, 1), (x + .35, -11.55, 1), (x + .35, -11.55, 4), (x - .35, -11.55, 4)], 'Lit', '#ffc56a', alpha=0.6) for x in (-0.8, 0.8)]
    for s in (-1, 1):
        for i in range(4): y = -6 + i * 4; q = [(s * 4.53, y - .5, 2), (s * 4.53, y + .5, 2), (s * 4.53, y + .5, 5.4), (s * 4.53, y - .5, 5.4)]; m.quad(q[::s], 'Lit', '#ffb45a', alpha=0.55)
    m.box((0, -11.56, 11), (1.2, 0.05, 1.6), 'Lit', '#ffd48a', alpha=0.5); return m


def ribbon(name, points, half, mat, col, up=0.03, off=0.0, lines=2):
    """A strip over the land through points, this far to each side of the way."""
    p = np.array(points, float); d = np.gradient(p, axis=0); d /= np.linalg.norm(d, axis=1, keepdims=True); side = np.stack([d[:, 1], -d[:, 0]], 1); v, f = [], []
    for k in range(lines + 1): q = p + side * (off - half + 2 * half * k / lines); v += [tuple(on(x, z, up)) for x, z in q]
    n = len(p)
    for k in range(lines): f += [(k * n + i, (k + 1) * n + i, (k + 1) * n + i + 1, k * n + i + 1) for i in range(n - 1)]
    o = bpy.data.objects.new(name, raw(name, v, f, [rgb(col)] * len(f), mat, True)); bpy.context.scene.collection.objects.link(o)
    if o.data.polygons[0].normal.z < 0: o.data.flip_normals()


def ground():
    """The land itself, finer close by."""
    az, far = np.linspace(-180, 180, 361), np.geomspace(NEAR * 0.7, 5200, 120); a, r = np.meshgrid(np.radians(az), far); x, z = EYE[0] + np.sin(a) * r, EYE[1] + np.cos(a) * r; y = land(x, z)
    hills = ease(2300, 5000, r) * (95 + 90 * grain(np.degrees(a) * 0.045 + 30, r * 0 + 3.5, 21, 5) + 45 * np.exp(-((np.degrees(a) - 62) / 16) ** 2)); y = y + hills
    n = len(az); v = np.stack([-x, -z, y], -1).reshape(-1, 3); f = [(j * n + i, (j + 1) * n + i, (j + 1) * n + i + 1, j * n + i + 1) for j in range(len(far) - 1) for i in range(n - 1)]
    k = ease(90, 500, r)[:-1, :-1].reshape(-1, 1); tone = np.array(rgb('#4a6a34')) * (1 - k) + np.array(rgb('#2f3d33')) * k
    o = bpy.data.objects.new('land', raw('land', v.tolist(), f, tone, 'Lawn', True)); bpy.context.scene.collection.objects.link(o)
    if o.data.polygons[0].normal.z < 0: o.data.flip_normals()


def light(kind, at_, power, col, size=0.2, to=None):
    l = bpy.data.lights.new('L', kind); l.energy, l.color = power, tuple(lin(rgb(col)))
    if kind == 'SPOT': l.spot_size, l.spot_blend = math.radians(size), 0.6; l.shadow_soft_size = 0.2
    elif kind == 'SUN': l.angle = math.radians(size)
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new('L', l); o.location = at_; o.visible_camera = False; bpy.context.scene.collection.objects.link(o)
    if to is not None: o.rotation_euler = (to - o.location).to_track_quat('-Z', 'Y').to_euler()


SODIUM = '#ffb066'
sparks = []  # small lights too far off, or too small, to render: (place, colour, strength, how wide, flickers)


def scene():
    """Everything further off than NEAR."""
    r = random.Random(8); kit.clear(); made.clear(); sparks.clear(); kit.material = stuff
    ground()
    gone = lambda x, z, more=0.0: math.hypot(x - EYE[0], z - EYE[1]) < NEAR + more  # nearer than that: street.py's
    pines = [borrowed('Road', 'Pine%d' % i) for i in range(3)]
    for p in pines:
        for me in made[id(p)][1]: me.materials.clear(); me.materials.append(stuff('Leaves'))
    trees = [tree(i, tall, wide, 9000, tones) for i, (tall, wide, tones) in enumerate(((8.5, 3.0, ('#2f4a22', '#3d5c2a', '#4a6a2c')), (10.5, 3.8, ('#26401f', '#325026', '#3f5e2b')), (7.0, 2.6, ('#48612a', '#5a6f2e', '#3c5526'))))]
    def road(points, half=3.45, tone='#3c3d42', up=0.1):
        points = [p for p in points if not gone(*p, -14)]
        for i in range(0, len(points) - 1, 40): ribbon('road', points[i:i + 41], half, 'Tar', tone, up)

    # The street in front runs on both ways, and the other one over the hill.
    road([(x, 16.4) for x in np.arange(-900, -140, 12.0)]); road([(x, 16.4) for x in np.arange(140, 1000, 8.0)]); road([by_street(s, 0) for s in np.arange(140, 420, 5.0)])
    for x in np.concatenate([np.arange(-820, -150, 36.0), np.arange(158, 370, 36.0)]): sparks.append((on(x, 13.9, 6.9), SODIUM, 1.0, 1.25, 0))
    for i in range(6): s = 159 + i * 23.0; sparks.append((on(*by_street(s, 2.3 * (-1) ** i), 6.9), SODIUM, 1.0, 1.25, 0))

    # The town below. Streets both ways, houses along them, trees in the yards.
    huts = [Hut(i) for i in range(14)]
    def free(x, z): return x + 0.27 * max(z - 20, 0) > 52 and not gone(x, z) and not (math.hypot(x, z) < 430 and 18 < math.degrees(math.atan2(x - EYE[0], z - EYE[1])) < 35)  # that's where the window shows the skyline
    for z0 in (-330, -262, -194, -126, -58, 16.4, 84, 152, 220, 288, 356, 424, 492, 560):
        if z0 != 16.4: road([(x, z0) for x in np.arange(max(58, 66 - 0.27 * max(z0 - 20, 0)), 1000, 12.0)], 3.4, '#45464c', 0.12)
        for x in np.arange(58, 780, 15.5):
            for s in (-1, 1):
                if r.random() < 0.88 and abs((x - 70) % 93 - 0) > 9 and free(x, z0): place(huts[r.randrange(14)], x + r.uniform(-1, 1), z0 + s * (13 + r.uniform(0, 2)), 0 if s < 0 else 180)
                if r.random() < 0.8 and free(x, z0): place(trees[r.randrange(3)], x + 7.5 + r.uniform(-2, 2), z0 + s * r.uniform(8, 26), r.uniform(0, 360), size=r.uniform(0.7, 1.15))
        for x in np.arange(74, 1500, 31.0):
            if not free(x, z0) or z0 == 16.4 and x < 370: continue
            if x < 300 and abs(z0) < 240: light('POINT', on(x, z0, 6.5), 2600, SODIUM, 0.2)
            sparks.append((on(x, z0 + 2.5, 7.0), SODIUM, 1.0, 1.0, 0))
    for x0 in np.arange(70, 1000, 93.0):
        for zs in (np.arange(-420, 0, 12.0), np.arange(0, 640, 12.0)): road([(x0, z) for z in zs], 3.4, '#45464c', 0.11)
        [sparks.append((on(x0 + 3, z, 7.0), SODIUM, 0.8, 1.0, 0)) for z in np.arange(-410, 640, 38.0) if free(x0, z)]
    for _ in range(1500):  # further off, only their lights are left
        a, d = r.uniform(20, 172), r.uniform(780, 2700); x, z = way(a, d); c, k = r.choice([(SODIUM, 1), ('#ffd9a0', .7), ('#ffe9cf', .6), ('#ffc27a', .8), ('#bfd8ff', .4)]); sparks.append((on(x, z, r.uniform(3, 10)), c, k * r.uniform(0.3, 1.0), 0.9, 0))
    for _ in range(420):
        a, d = r.uniform(20, 172), r.uniform(330, 1500); x, z = way(a, d); place(trees[r.randrange(3)], x, z, r.uniform(0, 360), size=r.uniform(0.9, 1.6))
    # The other side, where the town ends: woods, and a farm here and there.
    for _ in range(1300):
        a, d = r.uniform(172, 380), NEAR * (1 + 7 * r.random() ** 2.2); x, z = way(a, d)
        if abs(z - 16.4) > 12 and abs(float(along(x, z)[1])) > 12: place(pines[r.randrange(3)] if r.random() < 0.45 else trees[r.randrange(3)], x, z, r.uniform(0, 360), size=r.uniform(0.9, 1.5))
    for _ in range(70):
        a, d = r.uniform(172, 335), NEAR + 40 + 1100 * r.random(); x, z = way(a, d)
        if abs(z - 16.4) < 25: continue
        if r.random() < 0.6: place(huts[r.randrange(14)], x, z, a + r.choice((0, 90, 180)) + r.uniform(-15, 15))
        sparks.append((on(x, z, r.uniform(3, 8)), r.choice([SODIUM, '#ffd9a0', '#ffc27a']), r.uniform(0.4, 0.9), 0.9, 0))
    # What stands out down there: offices, the church, the water tower, a mast, and the drive-in, where the film has just begun.
    for i in range(46):
        a = r.gauss(27.5, 3.4) if i < 32 else r.gauss(58, 2.6); d = r.uniform(1150, 1500); x, z = way(a, d); mid = math.exp(-((a - 27.5) / 2.8) ** 2) if i < 32 else 0.35 * math.exp(-((a - 58) / 2) ** 2)
        w, h = r.uniform(15, 30), 22 + 105 * mid * r.uniform(0.45, 1.0); m = Model('tower'); m.box((0, 0, h / 2), (w, r.uniform(15, 28), h), 'Tower', shade('#4a4e66', r.uniform(0.7, 1.2)))
        if h > 85: m.box((0, 0, h + 4), (w * 0.5, w * 0.5, 9), 'Tower', '#4a4e66'); m.cyl((0, 0, h + 17), 0.7, 20, 'Coat', '#33343c', seg=5); sparks.append((on(x, z, h + 28), '#ff3a2a', 1.6, 1.3, 0))
        place(m, x, z, a + r.uniform(-8, 8))
    x, z = way(88, 205); place(WaterTower(), x, z, 88 + 180); p = on(x, z, 31); [light('SPOT', on(*way(88 + s, 178), 1.5), 26000, '#fff0d8', 34, p) for s in (-4, 4)]; sparks.append((on(x, z, 38.4), '#ff3a2a', 1.8, 1.7, 0))
    x, z = way(69, 196); place(Church(), x, z, 69 + 158); light('SPOT', on(*way(67, 168), 1.5), 9000, '#ffe6bd', 40, on(x, z, 13))
    x, z = way(102, 400); m = Model('drivein'); m.box((0, 0, 11), (31, 0.8, 15), 'Coat', '#2b2d36'); m.quad([(-14.6, -0.45, 4.4), (14.6, -0.45, 4.4), (14.6, -0.45, 17.6), (-14.6, -0.45, 17.6)], 'Alive', '#a9c4ff', alpha=0.62); m.quad([(-14.6, -0.47, 4.4), (14.6, -0.47, 4.4), (14.6, -0.47, 8.4), (-14.6, -0.47, 7.0)], 'Alive', '#ff9a62', alpha=0.42)
    [m.box((s * 11, 1.5, 3), (0.8, 3, 14), 'Coat', '#2b2d36') for s in (-1, 1)]; place(m, x, z, 102 + 180, 3)
    x, z = way(44, 620); m = Model('mast'); [m.tube([(math.cos(a) * 3, math.sin(a) * 3, -5), (0, 0, 74)], 0.3, 'Coat', '#5a4a52', seg=4) for a in (0, 2.09, 4.19)]; place(m, x, z); [sparks.append((on(x, z, h), '#ff3a2a', 1.5, 1.5, 0)) for h in (74, 50, 26)]
    light('SUN', spot(*way(MOON[0], 50), 40), 0.22, '#b8c8ff', 1.0, spot(0, 0, 0)); light('SUN', spot(*way(SUN, 50), 9), 0.16, '#ff9a6a', 14, spot(0, 0, 0))


# ---------------------------------------------------------------- the picture

def grid(w, h):
    az, el = AROUND[0] + (np.arange(w) + 0.5) / w * (AROUND[1] - AROUND[0]), UP[0] + (np.arange(h) + 0.5) / h * (UP[1] - UP[0]); return np.meshgrid(az, el)


def world():
    """The sky as a lamp: brighter than you see it, as the eye makes up for it."""
    w, h = 256, 128; u, v = np.meshgrid((np.arange(w) + 0.5) / w, (np.arange(h) + 0.5) / h); a = (0.5 - u) * 2 * math.pi; e = (v - 0.5) * math.pi
    x, y = np.cos(a), np.sin(a); c, _ = heaven(np.degrees(np.arctan2(-x, -y)), np.degrees(e), False); c = c * np.where(v > 0.5, 1, 0.15)[..., None]
    im = bpy.data.images.new('sky', w, h, float_buffer=True); im.colorspace_settings.name = 'Non-Color'; im.pixels.foreach_set(np.concatenate([c, np.ones((h, w, 1))], -1).astype(np.float32).ravel())
    n = bpy.context.scene.world.node_tree; t = n.nodes.new('ShaderNodeTexEnvironment'); t.image = im; b = n.nodes['Background']; n.links.new(t.outputs[0], b.inputs[0]); b.inputs[1].default_value = 1.5


def shoot(name, size, samples, camera=None):
    sc = bpy.context.scene; sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = *size, 100; sc.cycles.samples = samples
    sc.render.film_transparent = True; sc.render.image_settings.file_format, sc.render.image_settings.color_mode, sc.render.image_settings.color_depth = 'OPEN_EXR', 'RGBA', '16'; sc.view_settings.view_transform = 'Raw'
    sc.render.filepath = os.path.join(WORK, name + '.exr'); bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(sc.render.filepath); im.colorspace_settings.name = 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'; a = bake.pixels(im).copy(); bpy.data.images.remove(im); return a


def lights_(size, cover):
    """The small lights, as an eye sees them: a point and a little shine around it. (steady, flickering)"""
    w, h = size; k = w / (AROUND[1] - AROUND[0]) / FINE; out = np.zeros((2, h, w, 3), np.float32); dg = bpy.context.evaluated_depsgraph_get(); eye = spot(*EYE); sc = bpy.context.scene
    for p, col, strength, wide, alive in sparks:
        d = p - eye; far = d.length; d.normalize(); az, el = math.degrees(math.atan2(-d.x, -d.y)), math.degrees(math.asin(d.z)); x, y = (az - AROUND[0]) / (AROUND[1] - AROUND[0]) * w - 0.5, (el - UP[0]) / (UP[1] - UP[0]) * h - 0.5
        if not (4 < x < w - 5 and 4 < y < h - 5) or sc.ray_cast(dg, eye, d, distance=far - 1.0)[0]: continue
        c = lin(rgb(col)); s = max(0.5, wide * k * (1 if far > 300 or alive else min(3.0, 60 / far + 0.9))); n = int(s * 9) + 2; i, j = int(round(x)), int(round(y)); yy, xx = np.mgrid[max(0, j - n):min(h, j + n + 1), max(0, i - n):min(w, i + n + 1)]
        q = np.hypot(xx - x, yy - y) / s; fade = strength * math.exp(-far / 3200) * (1.0 if far > 300 else 1.6); g = np.exp(-q * q / 1.6) * 1.5 + 0.10 * np.exp(-q / 2.2); out[alive][yy, xx] += (g * fade)[..., None].astype(np.float32) * c
    return out


def picture_(part=1, samples=64, *only):
    global AROUND
    from PIL import Image
    from scipy.ndimage import gaussian_filter
    t = time.time(); AROUND = only or AROUND; w, h = round(FINE * (AROUND[1] - AROUND[0])) // part, SIZE[1] // part; scene(); sc = bake.cycles(samples); sc.cycles.use_light_tree = True; sc.cycles.use_denoising = True; sc.cycles.sample_clamp_indirect = 2.0; world(); print(f'{len(bpy.data.objects)} things, {time.time() - t:.0f}s', flush=True)
    cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam); sc.camera = cam; c = cam.data; mid = (AROUND[0] + AROUND[1]) / 2; half = math.radians(AROUND[1] - AROUND[0]) / 2
    c.type, c.panorama_type, c.clip_end = 'PANO', 'EQUIRECTANGULAR', 9000; c.longitude_min, c.longitude_max, c.latitude_min, c.latitude_max = -half, half, math.radians(UP[0]), math.radians(HIGH)
    cam.location, cam.rotation_euler = spot(*EYE), (math.radians(90), 0, math.radians(180 - mid))
    low = round(h * (HIGH - UP[0]) / (UP[1] - UP[0])); rest = lambda a: np.concatenate([a, np.zeros((h - low, w, 4), a.dtype)])  # above that there's only sky
    a = rest(shoot('outside', (w, low), samples)); print(f'drawn, {time.time() - t:.0f}s', flush=True)
    # Once more with nothing but what flickers, to know where that is.
    for l in bpy.data.lights: l.energy = 0
    sc.world.node_tree.nodes['Background'].inputs[1].default_value = 0
    for m in bpy.data.materials:
        if m.use_nodes and m.name != 'OutAlive':
            for n in m.node_tree.nodes:
                if n.type == 'EMISSION':
                    for x in list(n.inputs['Strength'].links): m.node_tree.links.remove(x)
                    n.inputs['Strength'].default_value = 0
    b = rest(shoot('alive', (w, low), max(16, samples // 4))); print(f'what flickers, {time.time() - t:.0f}s', flush=True)
    az, el = grid(w, h); sky, thick = heaven(az, el); sky = moon(az, el, sky, thick); star = stars((h, w), thick); cover = a[..., 3:]; small = lights_((w, h), cover)
    alive = b[..., :3] + small[1] + star * (1 - cover); c = a[..., :3] + sky * (1 - cover) + star * (1 - cover) + small[0] + small[1]
    shine = np.maximum(c - 0.75, 0); k = w / (AROUND[1] - AROUND[0]) / FINE; c = c + sum(gaussian_filter(shine, (s * k, s * k, 0)) * g for s, g in ((5, 0.20), (22, 0.14), (70, 0.08)))
    grey = lambda v: v @ np.array([0.3, 0.55, 0.15]); part_ = np.clip(grey(alive) / np.maximum(grey(c), 1e-4), 0, 1)
    c = np.where(c > 0.5, 0.5 + 0.5 * (1 - np.exp(-(c - 0.5) / 0.5)), c); c = np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - 0.055)
    out = (np.clip(np.concatenate([c, 1 - part_[..., None]], -1)[::-1], 0, 1) * 255 + np.random.default_rng(1).random((h, w, 1)) ).clip(0, 255).astype(np.uint8)  # a little noise: no steps in the sky
    path = os.path.join(OUT if part == 1 and not only else WORK, 'Outside.png'); Image.fromarray(out, 'RGBA').save(path, optimize=True); print(path, os.path.getsize(path) >> 10, f'KB, {time.time() - t:.0f}s')


if __name__ == '__main__': picture_(*[int(v) for v in sys.argv[1:]])
