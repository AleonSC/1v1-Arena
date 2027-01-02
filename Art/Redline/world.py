"""Everything that stands still: the ground, the lamps, the fences, the gas station, whoever parked here, and the desert behind.
Most of it comes from Model-Storage. light.py puts light on it and writes the files.

Everything is cut into stretches of 60 metres (S00, S01...), so that the game only draws what's near.
"""
from base import *

r = np.random.default_rng(11)
STRETCH, FIRST = 60.0, -60.0
FOLK, LIGHTS = [], []   # where people stand: (x, z, height, face); and lamps for light.py: (kind, x, z, height, towards, power, colour, size, cone)

PAINTS = ('#7a1f1b', '#24406b', '#c9c4b6', '#3b4a3a', '#17181c', '#b8842c', '#5d6f78', '#6a2f45', '#a7a9a8', '#2f6a66', '#8a4a24')


def stretch(z): return f'S{int(np.clip((z - FIRST) // STRETCH, 0, 12)):02d}'


class World(Model):
    def bring(self, model, x, z, face=0.0, h=0.0, size=1):
        self.join(model, stand(x, z, face, h, size), part=stretch(z))


_kept = {}


def bring(path, how, keep=1.0, only=None, smooth=40, tag=''):
    """A model from the store with colours of its own. how(material name): (kind, colour, alpha), or None to leave it out. keep: how many of its triangles."""
    key = (path, tag)
    if key in _kept: return _kept[key]
    m = Model(path)
    for name, (bm, mats) in loose(path).items():
        if only and not only(name): bm.free(); continue
        for i, mt in enumerate(mats):
            got = how(mt)
            if not got or not any(f.material_index == i for f in bm.faces): continue
            part = single(bm, i)
            if keep < 1 and len(part.faces) > 60:
                ob = kit.temp(as_mesh(part)); d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = keep; me = kit.evaluated(ob)
                part = bmesh.new(); part.from_mesh(me); bpy.data.meshes.remove(me)
            m.add(part, got[0], got[1], None, smooth, alpha=got[2])
        bm.free()
    _kept[key] = m
    return m


def named(colours=None, shiny=None):
    """For the models whose materials are called 'Paint B8433A 2'."""
    swap = colours or {}

    def how(mat):
        g = re.match(r'(\w+) ([0-9A-F]{6})', mat)
        if not g: return ('Lit', '#808080', MATT)
        kind, c = g[1], '#' + g[2]
        c = swap.get(g[2], c)
        if c is None: return None
        if kind == 'Glow': return ('Lamp', c, 0.22)
        a = {'Paint': SATIN, 'Metallic': ALLOY, 'Metal': STEEL, 'Glass': GLASS}.get(kind, MATT)
        return ('Lit', '#0d1216' if kind == 'Glass' else c, a)
    return how


# ---------------------------------------------------------------- cars

def car(which, paint, lit):
    """lit: its lights are on."""
    head, tail = (0.75, 0.30) if lit else (0.0, 0.0)
    def lamp(c, a): return ('Lamp', c, a) if lit else ('Lit', shade(c, 0.6), GLOSS)
    if which == 'coupe':
        table = {'CarPaint': ('Lit', paint, GLOSS), 'CarPaint2': ('Lit', paint, GLOSS), 'CarPaint3': ('Lit', paint, GLOSS), 'CarGlass': ('Lit', '#0b0f14', GLASS), 'Rubber': ('Lit', '#131314', RUBBER), 'Chrome': ('Lit', '#b9bcc2', CHROME), 'LampRed': lamp('#ff2a18', tail), 'LampAmber': ('Lit', '#d9861c', GLOSS)}
        m = Model('c'); m.join(bring('Hanging Woman/Car A', lambda n: table.get(n), tag=(paint, lit)), turn(0, 0, 180))  # its front looks the other way
        for s in (-1, 1): m.ball((s * 0.66, -2.18, 0.63), (0.12, 0.05, 0.075), 'Lamp' if lit else 'Lit', '#ffe9c0', seg=10, alpha=head if lit else GLOSS)
        return m
    if which == 'saloon': path, n = 'RE4R/Saloon car 1', 0.8
    elif which == 'van': path, n = 'RE4R/Panel van 1', 0.9
    elif which == 'bus': path, n = 'RE4R/City bus', 1.0
    elif which == 'estate':
        table = {'Car paint': ('Lit', paint, SATIN), 'Chrome': ('Lit', '#b9bcc2', CHROME), 'Headlight lens': lamp('#ffe9c0', head), 'Indicator': ('Lit', '#d9861c', GLOSS), 'Number plate': ('Lit', '#e8e4d8', SATIN), 'Rust': ('Lit', '#5a3522', MATT), 'Tail light': lamp('#ff2a18', tail), 'Tinted glass': ('Lit', '#0b0f14', GLASS), 'Tyre': ('Lit', '#131314', RUBBER)}
        return bring('Forest Horror/Old estate car', lambda n: table.get(n), 0.75, tag=(paint, lit))
    else:
        mine = {'B8433A': paint, 'E3B23C': paint}
        path = {'little': 'Custom Story Maker/Car', 'taxi': 'Custom Story Maker/Taxi', 'police': 'Custom Story Maker/Police car'}[which]

        def how(mat):
            got = named(mine if which == 'little' else {})(re.sub('Checker', 'Paint', mat))
            if 'FFF6DC' in mat: return lamp('#ffe9c0', head)
            if 'E03A30' in mat and 'Glow' in mat and which != 'police': return lamp('#ff2a18', tail)
            if got and got[0] == 'Lit' and 'Paint' in mat and '1C1C1E' not in mat: return (got[0], got[1], GLOSS)
            return got
        return bring(path, how, 0.7, tag=(paint, lit))
    other = shade(paint, 0.7)
    table = {'Car paint 1': ('Lit', paint, GLOSS), 'Car paint 3': ('Lit', paint, GLOSS), 'Car paint 6': ('Lit', '#d8d2c2', GLOSS), 'Auto glass': ('Lit', '#0b0f14', GLASS), 'Chrome': ('Lit', '#b9bcc2', CHROME), 'Dark': ('Lit', '#17181a', SATIN), 'Headlamp': lamp('#ffe9c0', head), 'Tail lamp': lamp('#ff2a18', tail), 'Tyre': ('Lit', '#131314', RUBBER), 'Paper': ('Lit', '#e8e4d8', SATIN)}
    return bring(path, lambda m: table.get(m, ('Lit', other, SATIN)), n, tag=(paint, lit))


def park(w, which, x, z, face, paint=0, lit=False):
    c = PAINTS[paint % len(PAINTS)]
    w.bring(car(which, c, lit), x, z, face)
    if lit:  # its headlights
        a = math.radians(face); d = (math.sin(a), math.cos(a)); long = 5.4 if which == 'bus' else 2.6 if which == 'van' else 2.3
        for s in (-1, 1): LIGHTS.append(('SPOT', x + d[0] * long + d[1] * 0.62 * s, z + d[1] * long - d[0] * 0.62 * s, 0.66, (d[0], -0.10, d[1]), 260, (1.0, 0.87, 0.66), 0.10, 62))


# ---------------------------------------------------------------- things

def lamp():
    """One street lamp, over the strip towards -x here (Unity's +x)."""
    m = Model('lamp')
    arm = 2.0
    m.tube([(0, 0, 0), (0, 0, LAMP_H - 0.5), (-0.25, 0, LAMP_H - 0.08), (-arm, 0, LAMP_H + 0.12)], [0.085, 0.060, 0.045, 0.038], 'Lit', '#3c4046', seg=8, smooth_path=2, alpha=STEEL)
    m.lathe([(0.17, 0), (0.17, 0.32), (0.09, 0.42)], 'Lit', '#54575c', seg=10, alpha=MATT)
    m.box((-arm - 0.2, 0, LAMP_H + 0.13), (0.72, 0.24, 0.12), 'Lit', '#2b2e33', bevel=0.03, alpha=SATIN)
    m.box((-arm - 0.2, 0, LAMP_H + 0.062), (0.56, 0.17, 0.02), 'Lamp', '#ffb45e', alpha=1.0)
    return m


def fence(paint):
    table = {'Stone': ('Lit', '#a29a8c', MATT), 'Yellow': ('Lit', paint, SATIN), 'Dark': ('Lit', '#26272a', MATT)}
    return bring('RE4R/Traffic barriers', lambda n: table[n], tag=paint)


def pole():
    m = Model('pole')
    m.tube([(0, 0, -0.3), (0.03, 0.02, 7.6)], [0.15, 0.105], 'Lit', '#4a3424', seg=8, alpha=MATT)
    for h, w in ((7.1, 2.3), (6.4, 1.8)):
        m.box((0, -0.14, h), (w, 0.10, 0.13), 'Lit', '#4a3424', alpha=MATT)
        for x in (-0.46, -0.22, 0.22, 0.46): m.lathe([(0.03, 0), (0.045, 0.05), (0.03, 0.09), (0.04, 0.13), (0, 0.14)], 'Lit', '#8fa8a0', (x * w, -0.14, h + 0.06), seg=6, alpha=GLOSS)
    return m


def billboard(lines, back, ink, small=''):
    m = Model('billboard')
    for x in (-3.2, 0, 3.2): m.tube([(x, 0.25, 0), (x, 0.25, 4.2)], 0.11, 'Lit', '#4c4f55', seg=6, alpha=STEEL); m.tube([(x, 0.3, 3.8), (x, 2.0, 0)], 0.06, 'Lit', '#4c4f55', seg=5, alpha=STEEL)
    m.box((0, 0.1, 5.1), (9.0, 0.16, 3.9), 'Lit', '#5b4a36', alpha=MATT)
    m.box((0, 0.0, 5.1), (8.7, 0.06, 3.6), 'Lit', back, alpha=SATIN)
    for i, (t, size, h) in enumerate(lines): m.text(t, (0, -0.035, h), size, 'Lit', ink[i % len(ink)], deep=0.008, alpha=SATIN)
    for x in (-2.6, 0, 2.6):
        m.tube([(x, 0, 7.05), (x, -0.9, 7.45)], 0.025, 'Lit', '#2b2e33', seg=5, alpha=STEEL); m.box((x, -1.0, 7.42), (0.5, 0.2, 0.1), 'Lit', '#2b2e33', alpha=STEEL); m.box((x, -0.98, 7.36), (0.42, 0.15, 0.02), 'Lamp', '#ffe2b0', alpha=0.8)
    return m


def neon(words, size, colour, back=True):
    """Letters of light on a dark board."""
    m = Model('neon')
    m.text(words, (0, -0.10, 0), size, 'Lamp', colour, deep=0.02, alpha=0.42)
    m.text(words, (0.03 * size, 0.0, -0.03 * size), size * 1.0, 'Lit', shade(colour, 0.25), deep=0.03, alpha=SATIN)
    return m


def tyres(n):
    m = Model('tyres')
    for i in range(n): m.lathe([(0.19, -0.1), (0.30, -0.1), (0.335, -0.06), (0.335, 0.06), (0.30, 0.1), (0.19, 0.1)], 'Lit', '#161617' if i % 3 else '#d9d3c5', (0.02 * (i % 2), 0.015 * (i % 3), 0.1 + i * 0.205), seg=16, caps=False, alpha=RUBBER)
    return m


def board(metres):
    """How far it still is."""
    m = Model('board')
    for x in (-0.55, 0.55): m.box((x, 0.03, 1.1), (0.07, 0.07, 2.2), 'Lit', '#5b5f66', alpha=STEEL)
    m.box((0, 0, 2.25), (1.7, 0.06, 1.0), 'Lit', '#f1ede2', bevel=0.02, alpha=SATIN); m.box((0, -0.005, 2.25), (1.56, 0.06, 0.86), 'Lit', '#14161b', bevel=0.02, alpha=SATIN)
    m.text(str(metres), (0, -0.04, 2.24), 0.74, 'Lamp', '#ffe9c0', deep=0.004, alpha=0.10)
    return m


def cactus(k):
    m = Model('cactus'); g = '#4b6b45'
    h = (3.4, 2.5, 4.2)[k % 3]

    def ribbed(pts, rad):
        m.tube([Vector(p) for p in pts], rad, 'Lit', g, seg=11, smooth_path=2, alpha=MATT)
    ribbed([(0, 0, -0.2), (0, 0, h * 0.5), (0, 0, h - 0.25), (0, 0, h)], [0.26, 0.29, 0.25, 0.08])
    if k % 3 != 1: ribbed([(0.2, 0, h * 0.38), (0.62, 0, h * 0.40), (0.78, 0.02, h * 0.52), (0.78, 0.02, h * 0.80), (0.78, 0.02, h * 0.85)], [0.14, 0.15, 0.16, 0.14, 0.05])
    ribbed([(-0.2, 0, h * 0.50), (-0.55, 0, h * 0.52), (-0.68, -0.03, h * 0.62), (-0.68, -0.03, h * 0.90), (-0.68, -0.03, h * 0.94)], [0.13, 0.13, 0.14, 0.12, 0.04])
    return m


def bush():
    m = Model('bush')
    for i in range(34):
        a, t = r.uniform(0, 6.28), r.uniform(0.35, 1.35); l = r.uniform(0.45, 0.95)
        d = Vector((math.cos(a) * math.sin(t), math.sin(a) * math.sin(t), math.cos(t))) * l
        p = d.cross(Vector((0, 0, 1))).normalized() * 0.045
        m.quad([tuple(p), tuple(-p), tuple(d - p * 0.3), tuple(d + p * 0.3)], 'Lit', shade('#6b6a44', r.uniform(0.7, 1.15)), alpha=MATT)
        m.quad([tuple(-p), tuple(p), tuple(d + p * 0.3), tuple(d - p * 0.3)], 'Lit', shade('#6b6a44', r.uniform(0.7, 1.15)), alpha=MATT)
    return m


def rock(k):
    bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1.0)
    q = np.random.default_rng(k)
    dirs = q.normal(size=(9, 3)); dirs /= np.linalg.norm(dirs, axis=1)[:, None]; off = q.uniform(0.55, 0.9, 9)
    for v in bm.verts:
        p = np.array(v.co)
        for d, o in zip(dirs, off):
            t = p @ d - o
            if t > 0: p -= d * t * 0.85
        v.co = Vector(p) * 1.0
        v.co.z *= 0.72
    m = Model('rock'); m.add(bm, 'Lit', ('#8a5f45', '#7c5440', '#94694c')[k % 3], None, 32, alpha=MATT); return m


def mesa(k):
    """A flat-topped mountain with a skirt of rubble, as tall as 1."""
    q = np.random.default_rng(100 + k); n = 56
    bm = bmesh.new(); rows = []
    wob = [q.uniform(-1, 1, 5) for _ in range(2)]
    base = lambda a: 1 + 0.20 * sum(w * math.sin((i + 1) * a + w * 9) for i, w in enumerate(wob[0])) / 2
    fine = q.uniform(0.94, 1.05, n)
    for z, k_, jag in ((-0.05, 1.9, 0), (0.10, 1.62, 0.3), (0.30, 1.30, 0.6), (0.46, 1.08, 1.0), (0.47, 1.05, 1.0), (0.70, 1.01, 1.0), (0.72, 1.05, 1.0), (0.97, 1.0, 1.0), (1.0, 0.95, 1.0)):
        rows.append([bm.verts.new((math.cos(a) * base(a) * k_ * (1 + (f - 1) * jag), math.sin(a) * base(a) * k_ * 0.62 * (1 + (f - 1) * jag), z * (1 + 0.03 * math.sin(a * 2 + k)))) for a, f in ((i / n * 2 * math.pi, fine[i]) for i in range(n))])
    cols = ['#9a5a3a', '#94543a', '#a8623e', '#7c4430', '#b06a44', '#874a33', '#b8744c', '#a8643f']
    tints = []
    for a, b, c in zip(rows, rows[1:], cols):
        for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i])); tints.append(shade(c, q.uniform(0.86, 1.1)))
    bm.faces.new(rows[-1]); tints.append('#a8643f')
    m = Model('mesa'); m.add(bm, 'Lit', '#ffffff', None, 30, tints=[rgb(t) if isinstance(t, str) else t for t in tints], alpha=MATT)
    return m


# ---------------------------------------------------------------- the ground

def rise(x, z):
    """How high the desert is. Flat for a good way on both sides."""
    a = abs(x); k = ramp(34, 95, a)
    far = ramp(150, 700, a)
    end = ramp(700, 900, z) * ramp(20, 60, a)
    return (k * (0.9 + 0.8 * math.sin(x * 0.045 + 1.3) * math.cos(z * 0.031) + 0.55 * math.sin(z * 0.071 + x * 0.02)) + far * 9 * (0.6 + 0.4 * math.sin(z * 0.006 + (1 if x > 0 else 4))) + end * 2) if a > 34 else 0.0


def ground():
    m = Model('Ground'); m.part = 'Ground'
    xs = [0, 8, 20, 34, 42, 52, 64, 80, 100, 130, 170, 230, 320, 450, 650, 1000, 1600, 2600]; xs = [-x for x in xs[:0:-1]] + xs
    zs = [-400, -200, -120, -80] + list(range(-60, 760, 20)) + [800, 900, 1050, 1300, 1700, 2300, 3200]
    bm = bmesh.new(); grid = [[bm.verts.new((-x, -z, rise(x, z))) for x in xs] for z in zs]
    for a, b in zip(grid, grid[1:]):
        for i in range(len(xs) - 1): bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
    m.add(bm, 'Dirt', '#ffffff', None, 80, alpha=0.0)
    return m


# ---------------------------------------------------------------- all of it

def build():
    w = World('Strip'); FOLK.clear(); LIGHTS.clear(); r.bit_generator.state = np.random.default_rng(11).bit_generator.state
    w.join(ground(), Matrix.Identity(4))

    L = lamp()
    for z in LAMPS:
        for s in (-1, 1):
            w.bring(L, s * LAMP_X, z, 0 if s < 0 else 180)
            LIGHTS.append(('SPOT', s * (LAMP_X - 2.2), z, LAMP_H, (-s * 0.12, -1, 0), 1500, (1.0, 0.60, 0.28), 0.30, 150))

    a, b = fence('#b3392c'), fence('#3558a8')
    z = -34.0
    while z < 446:
        for s in (-1, 1): w.bring(a if s < 0 else b, s * FENCE, z + 3.4, 90)
        z += 6.83

    # The gas station, on the left, where everybody meets.
    def station(mat):
        g = re.match(r'(\w+) ([0-9A-F]{6})', mat)
        if not g: return ('Lit', '#777a7d', MATT)
        kind, c = g[1], g[2]
        if kind == 'Glow': return ('Lamp', {'C93A34': '#ff3a2a', 'F2B93B': '#ffb52e'}.get(c, '#' + c), 0.42 if c in ('C93A34', 'F2B93B') else 0.75)
        if kind == 'Glass': return ('Lamp', '#ffd9a0', 0.10)   # somebody's in
        return named()(mat)
    w.bring(bring('Custom Story Maker/Gas station', station, 0.42, only=lambda n: not n.startswith(('Text REG', 'Text CASH', 'Car', 'Traffic', 'Bush'))), -27.5, 38, 90)
    for x, zz in ((-22.5, 33), (-22.5, 41), (-27, 37)): LIGHTS.append(('AREA', x, zz, 4.35, (0, -1, 0), 620, (0.80, 0.93, 1.0), 2.4, 0))
    LIGHTS.append(('AREA', -33.0, 38, 2.5, (1, -0.35, 0), 220, (1.0, 0.80, 0.50), 3.0, 0))
    w.bring(neon('GAS', 2.3, '#ff3a5a'), -15.2, 52, 180, 6.4); w.bring(neon('LAST CHANCE', 0.85, '#38e0e6'), -15.2, 52, 180, 4.7)
    m = Model('p')
    for x in (-1.9, 1.9): m.tube([(x, 0.1, 0), (x, 0.1, 7.6)], 0.09, 'Lit', '#3c4046', seg=7, alpha=STEEL)
    w.bring(m, -15.2, 52, 180)
    LIGHTS.append(('AREA', -15.2, 50.9, 5.8, (0.15, -0.3, -1), 170, (1.0, 0.25, 0.36), 2.6, 0))

    # Whoever came to watch.
    park(w, 'coupe', -14.6, 7, 118, 3, True); park(w, 'saloon', -14.2, 13, 100, 0, True); park(w, 'estate', -14.8, 19.5, 80, 1); park(w, 'little', -14.0, 62, 112, 6, True)
    park(w, 'taxi', -14.6, 68.5, 96); park(w, 'van', -15.2, 76, 86, 10, True); park(w, 'saloon', -14.4, 83.5, 104, 8); park(w, 'coupe', -14.2, 90, 92, 5, True)
    park(w, 'saloon', 14.4, 4, -112, 9); park(w, 'little', 14.2, 11, -96, 1, True); park(w, 'coupe', 14.4, 18, -84, 0); park(w, 'van', 15.0, 26, -98, 2); park(w, 'estate', 14.6, 34, -108, 6, True); park(w, 'saloon', 14.2, 41, -90, 4, True); park(w, 'coupe', 14.5, 48, -76, 2, True)
    park(w, 'bus', 16.2, 64, -4, 5, False); park(w, 'police', 14.4, 82, -120); park(w, 'little', 14.2, 90, -88, 3); park(w, 'saloon', 14.6, 97, -101, 7, True)
    for i, (x, zz, f) in enumerate(((-14.4, 118, 95), (-14.6, 126, 82), (14.5, 124, -94), (14.2, 131, -80), (-14.3, 176, 100), (14.4, 188, -97), (14.6, 195, -88), (-14.4, 238, 86), (-14.6, 245, 102), (14.4, 262, -92), (-14.5, 301, 98), (14.5, 330, -84), (14.3, 337, -99), (-14.4, 362, 91), (-14.6, 369, 80), (14.4, 383, -96), (-14.3, 392, 96), (14.6, 391, -83), (-14.4, 414, 88), (14.4, 418, -92))):
        park(w, ('saloon', 'coupe', 'little', 'estate', 'van', 'coupe', 'saloon')[i % 7], x, zz, f, i * 3 + 1, i % 3 != 1)
    q = np.random.default_rng(5)
    def crowd(side, z0, z1, n, near=10.2, far=12.0, h=0.0):
        for _ in range(n):
            zz = q.uniform(z0, z1); x = q.uniform(near, far) if q.random() < 0.35 else near + abs(q.normal(0, 0.25))
            if any(abs(zz - l) < 0.55 and abs(x - LAMP_X) < 0.6 for l in LAMPS): x += 0.9
            if any(abs(f[1] - zz) < 0.45 and abs(abs(f[0]) - x) < 0.45 and f[0] * side > 0 for f in FOLK): continue
            FOLK.append((side * x, zz, h, -side * 90 + q.uniform(-35, 25) * side))
    for s in (-1, 1): crowd(s, -3, 48, 58); crowd(s, 48, 104, 40); crowd(s, 104, 200, 26); crowd(s, 200, 360, 24); crowd(s, 366, 424, 38)
    for i in range(9): FOLK.append((16.2 + (i % 2) * 0.6 - 0.9, 60.4 + i * 0.9, 3.12, -90 + q.uniform(-20, 20)))  # on the bus

    # Signs.
    w.bring(billboard([('REDLINE', 1.75, 5.55), ('QUARTER MILE  ·  FRIDAYS', 0.52, 4.10)], '#1b2140', ('#ff5a3c', '#f4e7c5')), 23, 146, 200)
    w.bring(billboard([('EAT AT JOLENE\'S', 1.02, 5.7), ('NEXT EXIT  ·  90 MILES', 0.56, 4.35)], '#e9d9b0', ('#a3271f', '#2a2f45')), -24, 214, 158)
    w.bring(billboard([('SHIFT HAPPENS', 1.10, 5.6), ('TRANSMISSION REPAIR', 0.60, 4.3)], '#24584f', ('#ffd36b', '#f4e7c5')), 24, 292, 200)
    for z in (146, 214, 292): x = 23 if z != 214 else -24; LIGHTS.append(('AREA', x * 0.955, z - 1.2, 7.3, (0.0, -0.75, 0.6), 230, (1.0, 0.86, 0.62), 5.0, 0))
    for left in (300, 200, 100):
        for s in (-1, 1): w.bring(board(left), s * 8.75, LENGTH - left, 180)

    # Start and finish.
    gantry = bring('Racing Game/Start gantry', lambda n: {'Trim': ('Lit', '#23262d', STEEL), 'Checker': ('Lit', '#15171c', SATIN), 'Glow blue': ('Lamp', '#3aa0ff', 0.5), 'Glow pink': ('Lamp', '#ff3a4e', 0.5)}[n])
    w.bring(gantry, 0, LENGTH, 180, 0, (0.93, 1, 0.92))
    sign = Model('f')
    sign.text('FINISH', (0, -0.62, 0), 1.55, 'Lamp', '#ffe9c0', deep=0.02, alpha=0.55)
    for i in range(44):
        for j in range(2): sign.box((-9.15 + i * 0.4255, -0.56, -1.05 + j * 0.34), (0.4255, 0.03, 0.34), 'Lit', '#eae6dc' if (i + j) % 2 else '#101216', alpha=SATIN)
    w.bring(sign, 0, LENGTH, 180, 7.05)
    LIGHTS.append(('AREA', 0, LENGTH - 1.0, 7.0, (0, -1, -0.35), 700, (1.0, 0.88, 0.70), 9.0, 0))
    for s in (-1, 1): LIGHTS.append(('AREA', s * 9.9, LENGTH, 4.2, (-s, -0.2, 0), 160, (0.30, 0.62, 1.0) if s < 0 else (1.0, 0.25, 0.32), 3.0, 0))
    for s in (-1, 1):
        for i, n in enumerate((3, 4, 3, 2)): w.bring(tyres(n), s * (8.55 + 0.05 * (i % 2)), -5.0 - i * 0.72)
        for i, n in enumerate((4, 5, 4, 5, 3)): w.bring(tyres(n), s * 8.6, LENGTH + 2 + i * 0.72)
    cone = bring('Custom Story Maker/Traffic cone', named(), 0.4)
    for z in range(-30, 0, 6): w.bring(cone, 0, z, 15 * z)
    drum = bring('Forest Horror/Oil drum fire', lambda n: ('Lamp', '#ff7a1e', 0.55) if n == 'Inside the drum' else ('Lit', {'Split wood': '#5a3a22', 'Soot': '#0d0c0b', 'Drum paint': '#6b2f22'}.get(n, '#5a3a2a'), MATT), 0.6)
    for x, z in ((-12.6, 25.5), (13.0, 57), (-12.8, 104)):
        w.bring(drum, x, z); LIGHTS.append(('POINT', x, z, 1.5, (0, -1, 0), 130, (1.0, 0.42, 0.12), 0.25, 0))

    # The desert.
    tower = bring('Custom Story Maker/Water tower', named(), 0.9); w.bring(tower, 38, 74, 30, 0, 1.25)
    palm = bring('Custom Story Maker/Palm tree', named(), 0.30)
    for i, (x, z) in enumerate(((-19.5, 1), (19.8, 21), (-18.6, 63), (19.2, 49), (-20.2, 97), (20.0, 104), (-18.4, 139), (18.6, 167), (-19.2, 186), (19.4, 226), (-18.8, 262), (19.0, 312), (-19.4, 327), (18.8, 356), (-18.2, 384), (18.4, 402), (-18.6, 432), (18.2, 446))):
        w.bring(palm, x, z, i * 71, 0, 1.55 + 0.35 * math.sin(i * 2.3))
    P = pole(); wires = []
    for z in range(-70, 700, 48):
        w.bring(P, 27, z, 0)
        if z + 48 < 700:
            for x in (-1.06, -0.5, 0.5, 1.06):
                pts = [(-(27 + x), -(z + 48 * t), 7.28 - 1.0 * 4 * t * (1 - t)) for t in np.linspace(0, 1, 9)]
                w.part = stretch(z); w.tube([Vector(p) for p in pts], 0.014, 'Lit', '#17181b', seg=3, caps=False, alpha=MATT)
    C, B, R = [cactus(k) for k in range(3)], [bush() for _ in range(4)], [rock(k) for k in range(5)]
    for i in range(330):
        z = r.uniform(-60, 690); x = (17 + abs(r.normal(0, 26))) * r.choice((-1, 1))
        if x < 0 and 20 < z < 60 and x > -46 or x > 0 and 20 < x < 25 or any(abs(x - bx) < 6 and abs(z - bz) < 5 for bx, bz in ((23, 146), (-24, 214), (24, 292), (38, 74))): continue
        k = r.random(); h = rise(x, z) - 0.05
        if k < 0.13 and abs(x) > 20: w.bring(C[i % 3], x, z, r.uniform(0, 360), h, r.uniform(0.8, 1.25))
        elif k < 0.40: s = r.uniform(0.25, 1.1) * (1.9 if abs(x) > 34 and k < 0.2 else 1); w.bring(R[i % 5], x, z, r.uniform(0, 360), h, s)
        else: w.bring(B[i % 4], x, z, r.uniform(0, 360), h, r.uniform(0.6, 1.5))
    for i, (x, z, wide, tall) in enumerate(((-520, 1500, 230, 150), (420, 1750, 300, 190), (980, 1250, 260, 210), (-1150, 1150, 330, 230), (-170, 2350, 150, 120), (1500, 500, 330, 260), (-1600, 350, 380, 240), (190, 2700, 120, 150), (700, 2500, 260, 165), (-820, 2500, 300, 200))):
        w.join(mesa(i), stand(x, z, i * 40, -4, (wide, wide, tall)), part='Far')
    # A ridge all along the horizon.
    q = np.random.default_rng(21); w.part = 'Far'
    n = 150; ang = np.linspace(0, 2 * math.pi, n + 1); top = np.convolve(np.concatenate([q.uniform(0, 1, n)] * 3), np.array([1, 2, 3, 2, 1]) / 9, 'same')[n:2 * n]; top = np.append(top, top[0])
    bm = bmesh.new(); low, hi = [], []
    for a, t in zip(ang, top): low.append(bm.verts.new((math.sin(a) * 3300, -math.cos(a) * 3300, -8))); hi.append(bm.verts.new((math.sin(a) * 3300, -math.cos(a) * 3300, 38 + 190 * t * (0.45 + 0.55 * (1 - ramp(0.80, 0.995, math.cos(a)))))))
    for i in range(n): bm.faces.new((low[i], hi[i], hi[i + 1], low[i + 1]))
    w.add(bm, 'Lit', '#5a3f3c', None, 60, alpha=MATT)
    return w


def places():
    return ''.join(f'folk {x:.2f} {z:.2f} {h:.2f} {f:.0f}\n' for x, z, h, f in FOLK)


if __name__ == '__main__':
    kit.clear(); w = build()
    count = {}
    for (p, mat), b in w.bins.items(): count[p] = count.get(p, 0) + sum(len(f) - 2 for f in b['f'])
    print(count, sum(count.values()), len(FOLK), 'people', len(LIGHTS), 'lights')
