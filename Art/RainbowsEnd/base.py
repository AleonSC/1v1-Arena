"""Rainbow's End's workbench: Heist's (../Heist/kit.py) with what islands, ivy and clouds need on top.

A spot (x, y, z) of the course is at (-x, -z, y) here: G() turns one into the other. A model's front looks along -y, its
right hand is at -x. What the course measures comes from course.json, which is written from Course.cs (see README.md).

What a vertex carries besides its place and normal:
    colour  as picked by eye          alpha   how much light gets there (0 dark corner, 1 open)
    u       how much sun gets there   v       what the shader needs to move it: how loose a leaf is, how high up the sack it is
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('RAINBOW_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at
from mathutils import noise
from mathutils.bvhtree import BVHTree

kit.OUT = OUT = os.path.join(os.path.dirname(kit.OUT), 'RainbowsEnd')
os.makedirs(OUT, exist_ok=True)

COURSE = json.load(open(os.path.join(HERE, 'course.json')))
SOLIDS = COURSE['solids']
# Towards the sun, in the game's axes and in Blender's: RainLook.cs has the same. It stands behind whoever runs, as it must for a rainbow.
SUN_GAME = Vector((-0.50, 0.60, -0.62)).normalized()
SUN = Vector((-SUN_GAME.x, -SUN_GAME.z, SUN_GAME.y))

KINDS = ('Grass', 'Rock', 'Wood', 'Leaf', 'Cloth', 'Coat', 'Skin', 'Hair', 'Leather', 'Gold', 'Iron', 'Cloud', 'Paint', 'Bow', 'Burlap', 'Glow')
kit.MATERIALS.clear()
kit.MATERIALS.update({k: ('', 0.0, 0.3, 0.0) for k in KINDS})

GRASS, GRASS_DARK, GRASS_LIGHT, PATH, EARTH = '#69ab3f', '#468f3a', '#a3cc55', '#c9a974', '#7d5a3d'
ROCK, ROCK_DARK, ROCK_LIGHT = '#938b84', '#655f6d', '#bdb2a2'
WOOD, WOOD_DARK, WOOD_LIGHT, ROPE = '#a2703f', '#6b4629', '#c99a5e', '#d9bf88'
IRON, GOLD, RED, CREAM = '#4a525e', '#f5b92e', '#cf3b2c', '#f6ecd2'


def G(x, y, z):
    return Vector((-x, -z, y))


def mix(a, b, t):
    a, b = (kit.rgb(c) if isinstance(c, str) else c for c in (a, b))
    t = min(1.0, max(0.0, t))
    return tuple(p + (q - p) * t for p, q in zip(a, b))


def rough(p, size=1.0, seed=0, octaves=3):
    """Smooth noise from about -1 to 1."""
    return noise.fractal(Vector(p) / size + Vector((seed * 7.13, seed * 3.71, seed * 1.37)), 1.0, 2.0, octaves, noise_basis='PERLIN_ORIGINAL')


class Piece(kit.Model):
    """A model whose vertices can each have their own colour. col may be a colour or a function of the place."""

    def __init__(self, name):
        super().__init__(name)
        self.loose = 0.0  # v of what is added

    def add(self, bm, mat, col, m=None, smooth=40, uv=None, part=None, alpha=None, free=True, loose=None, **_):
        paint = col if callable(col) else None
        key = (part or self.part, mat)
        before = len(self.bins.get(key, {'uv': []})['uv'])
        super().add(bm, mat, (1, 1, 1) if paint else col, m, smooth, uv, part, 1.0, free)
        b = self.bins[key]
        i, n = before, len(b['uv'])
        loops = [v for f in b['f'] for v in f][before:] if paint or callable(loose) else None
        for k in range(before, n):
            if paint:
                b['c'][k] = (*paint(Vector(b['v'][loops[k - before]])), 1.0)
            if uv != 'own':
                v = loose(Vector(b['v'][loops[k - before]])) if callable(loose) else self.loose if loose is None else loose
                b['uv'][k] = (1.0, v)

    def mesh(self, verts, faces, mat, col, smooth=40, m=None, **k):
        """Faces go round anticlockwise as seen from outside, or they are not there in the game."""
        bm = bmesh.new()
        vs = [bm.verts.new(v) for v in verts]
        for f in faces:
            if len(set(f)) > 2:
                try:
                    bm.faces.new([vs[i] for i in f])
                except ValueError:
                    pass
        self.add(bm, mat, col, m, smooth, **k)

    # ---- light

    def bake(self, others=(), rays=26, reach=2.6, strong=0.95, skip=('Bow', 'Glow'), sun=True, floor=0.12):
        """Works out how much of the sky and of the sun every vertex sees. others: more models that stand in the light."""
        verts, faces = [], []
        for model in (self, *others):
            for (part, mat), b in model.bins.items():
                if mat in skip or part.startswith('Ghost'):
                    continue
                base = len(verts)
                verts += b['v']
                faces += [[i + base for i in f] for f in b['f']]
        if not faces:
            return self
        tree = BVHTree.FromPolygons(verts, faces)
        rnd = np.random.RandomState(4)
        ways = rnd.normal(size=(rays, 3)); ways /= np.linalg.norm(ways, axis=1)[:, None]
        ways = [Vector(w) for w in ways]
        suns = [(SUN + Vector(w) * 0.05).normalized() for w in ways[:5]]
        for (part, mat), b in self.bins.items():
            if mat in skip:
                continue
            n = [Vector() for _ in b['v']]
            for f in b['f']:
                p = [Vector(b['v'][i]) for i in f]
                w = Vector()
                for j in range(1, len(p) - 1):
                    w += (p[j] - p[0]).cross(p[j + 1] - p[0])
                for i in f:
                    n[i] += w
            leaf = mat == 'Leaf'
            seen, lit = [], []
            for v, w in zip(b['v'], n):
                w = Vector((0, 0, 1)) if w.length < 1e-12 else w.normalized()
                if leaf and w.dot(SUN) < 0:
                    w = -w
                p = Vector(v) + w * (0.05 if leaf else 0.02)
                lost = total = 0.0
                for d in ways:
                    k = d.dot(w)
                    if k < 0:
                        d, k = -d, -k
                    total += k
                    hit = tree.ray_cast(p, d, reach)
                    if hit[0] is not None:
                        lost += k * (1 - hit[3] / reach) ** 0.7
                seen.append(max(floor, 1 - strong * min(1.0, 1.25 * lost / max(total, 1e-6))))
                lit.append(sum(tree.ray_cast(p, s, 60)[0] is None for s in suns) / len(suns) if sun else 1.0)
            i = 0
            for f in b['f']:
                for j in f:
                    c = b['c'][i]
                    b['c'][i] = (c[0], c[1], c[2], seen[j])
                    b['uv'][i] = (lit[j], b['uv'][i][1])
                    i += 1
        return self


# ---------------------------------------------------------------- land

def outline(wide, deep, corner=1.0, step=0.42, wobble=0.07, seed=0):
    """The edge of an island: a rectangle with round corners, a little uneven. Anticlockwise, in the game's x and z round 0."""
    w, d = wide / 2, deep / 2
    r = min(corner, w * 0.9, d * 0.9)
    pts = []

    def line(a, b):
        n = max(1, int(round(math.dist(a, b) / step)))
        pts.extend((a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n) for i in range(n))

    def arc(c, a0):
        n = max(2, int(r * 1.57 / step))
        pts.extend((c[0] + r * math.cos(math.radians(a0 + 90 * i / n)), c[1] + r * math.sin(math.radians(a0 + 90 * i / n))) for i in range(n))
    line((-w + r, -d), (w - r, -d)); arc((w - r, -d + r), -90)
    line((w, -d + r), (w, d - r)); arc((w - r, d - r), 0)
    line((w - r, d), (-w + r, d)); arc((-w + r, d - r), 90)
    line((-w, d - r), (-w, -d + r)); arc((-w + r, -d + r), 180)
    out = []
    for i, (x, z) in enumerate(pts):
        k = 1 + wobble * rough((x, z, 0), 0.9, seed) / max(w, d) * 2
        out.append((x * k, z * k))
    return out


def island(m, x, z, top, wide, deep, seed=0, keel=None, path=1.0, wall=0.0, corner=1.0, grass=True, wear=None, rock=ROCK):
    """Grass on earth on rock that hangs in the air. path: how wide it is trodden down the middle. wall: for so many metres
    below the grass the near side stays upright: something to climb."""
    ring = outline(wide + 0.12, deep + 0.12, corner, seed=seed)
    n = len(ring)
    keel = keel or 1.1 + 0.55 * min(wide, deep)
    front = -deep / 2 - 0.06

    # The grass: rings from the edge in, so that its colour and light have something to hold on to.
    rows = max(4, int(min(wide, deep) / 0.62))
    verts, faces = [], []
    for j in range(rows + 1):
        k = 1 - j / (rows + 0.35)
        for a, b in ring:
            sx, sz = (a * k, b * k) if deep < wide * 1.35 else (a * k, math.copysign(max(0.0, abs(b) - (1 - k) * wide / 2), b))
            lift = 0.012 * rough((sx + x, sz + z, 0), 1.3, seed) - (0.05 if j == 0 else 0.0)
            verts.append(G(x + sx, top + lift, z + sz))
    for j in range(rows):
        for i in range(n):
            a, b = j * n + i, j * n + (i + 1) % n
            faces.append((a, b, b + n, a + n))
    last = rows * n
    faces += [(last + i, last + i + 1, last + (n - 2 - i), last + (n - 1 - i)) for i in range(n // 2 - 1)]

    def lawn(p):
        gx, gz = -p.x, -p.y
        k = 0.5 + 0.5 * rough((gx, gz, 0), 1.6, seed + 3)
        c = mix(mix(GRASS_DARK, GRASS, k * 1.5), GRASS_LIGHT, (k - 0.55) * 1.5)
        if path > 0:
            off = abs(gx - 0.35 * rough((gz * 0.6, 0, seed), 2.0, seed)) / path + 0.45 * rough((gx, gz, 0), 0.5, seed + 9)
            c = mix(c, PATH, (0.95 - off) * 1.9 * (0.75 if grass else 1))
        return c
    m.mesh(verts, faces, 'Grass' if grass else 'Rock', lawn if grass else (lambda p: mix(rock, ROCK_LIGHT, 0.4 + 0.5 * rough(p, 0.8, seed))), smooth=60)

    # Its lip hangs over the edge, longer here and shorter there.
    lip = []
    for i, (a, b) in enumerate(ring):
        d = math.hypot(a, b)
        o = 0.05
        long_ = 0.16 + 0.15 * max(0, rough((a * 2.2, b * 2.2, 5), 0.8, seed)) + 0.09 * (i % 2)
        lip.append((G(x + a, top - 0.05, z + b), G(x + a + a / d * o, top - 0.11, z + b + b / d * o), G(x + a + a / d * o * 0.6, top - long_ - 0.1, z + b + b / d * o * 0.6), G(x + a * 0.97, top - long_ * 0.6 - 0.1, z + b * 0.97)))
    verts, faces = [v for col in lip for v in col], []
    for i in range(n):
        a, b = i * 4, (i + 1) % n * 4
        faces += [(a + k, a + k + 1, b + k + 1, b + k) for k in range(3)]
    if grass:
        m.mesh(verts, faces, 'Grass', lambda p: mix(GRASS_DARK, GRASS, 0.5 + (p.z - top + 0.15) * 4), smooth=70)

    # Earth, then rock in layers, down to a point.
    levels = [0.09, 0.24, 0.45]
    y = 0.45
    while y < wall:
        y += 0.5; levels.append(y)
    y0 = y
    while y < y0 + keel:
        y += 0.32 + 0.08 * (len(levels) % 3); levels.append(y)
    verts, faces = [], []
    lean = (0.4 * rough((seed, 1, 0), 1, seed), 0.4 * rough((seed, 2, 0), 1, seed))
    for j, y in enumerate(levels):
        t = max(0.0, (y - y0) / (levels[-1] - y0 + 0.2))
        s = (1 - t ** 1.45) ** 0.8 * (1 - 0.05 * (j % 3 == 1) * (t > 0)) * (0.965 if y > 0.3 else 0.955)
        for a, b in ring:
            sx = a * (s if y > wall else 0.985 if y > 0.3 else 0.955) + lean[0] * t * 2
            sz = front + (b - front) * s if wall and y <= wall + 0.6 else b * s + lean[1] * t * 2
            if wall and y > wall:
                sz = front + (b - front) * s + t * 0.4 * deep
            p = Vector((x + sx, top - y, z + sz))
            jag = (0.10 + 0.32 * min(1, t * 3)) if y > 0.3 else 0.02
            d = Vector((a, 0, b)).normalized()
            face = wall and y <= wall + 0.3 and b < front + 0.5  # what is climbed stays in its plane
            p += d * (jag * rough(p, 0.9, seed + 1) * (0.35 if face else 1.0) - (0.05 if face else 0))
            p.y += 0.08 * rough(p, 0.7, seed + 2) * (y > 0.3)
            verts.append(G(*p))
    for j in range(len(levels) - 1):
        for i in range(n):
            a, b = j * n + i, j * n + (i + 1) % n
            faces.append((a, a + n, b + n, b))
    tip = len(verts)
    verts.append(G(x + lean[0] * 2, top - levels[-1] - 0.4, z + lean[1] * 2 + (0.4 * deep if wall else 0)))
    low = (len(levels) - 1) * n
    faces += [(low + (i + 1) % n, low + i, tip) for i in range(n)]

    def stone(p):
        y = top - p.z
        k = 0.5 + 0.5 * rough(p, 1.1, seed + 4)
        band = 0.5 + 0.5 * math.sin((p.z + 0.35 * rough(p, 2.0, seed)) * 5.0)
        c = mix(mix(ROCK_DARK, rock, k * 1.4), ROCK_LIGHT, (band - 0.62) * 0.9 + (k - 0.6))
        c = mix(c, '#6f7f58', (rough(p, 0.8, seed + 6) - 0.25) * 1.3)  # moss
        return mix(EARTH, c, (y - 0.32 - 0.12 * rough(p, 0.5, seed)) * 4)
    m.mesh(verts, faces, 'Rock', stone if wear is None else (lambda p: wear(p, stone(p))), smooth=26)
    return ring


def tuft(m, p, size=1.0, seed=0, col=None, blades=6):
    """A few blades of grass. p in the game's axes."""
    rnd = np.random.RandomState(seed)
    c0 = G(*p)
    verts, faces = [], []
    for i in range(blades):
        a = 2 * math.pi * (i + rnd.uniform(-0.3, 0.3)) / blades
        d = Vector((math.cos(a), math.sin(a), 0))
        s = Vector((-d.y, d.x, 0))
        h, out, w = size * rnd.uniform(0.16, 0.34), size * rnd.uniform(0.04, 0.16), size * 0.022
        o = c0 + d * size * rnd.uniform(0, 0.05)
        k = len(verts)
        verts += [o - s * w, o + s * w, o + d * out * 0.45 + s * w * 0.75 + Vector((0, 0, h * 0.62)), o + d * out * 0.45 - s * w * 0.75 + Vector((0, 0, h * 0.62)), o + d * out + Vector((0, 0, h))]
        faces += [(k, k + 1, k + 2, k + 3), (k + 3, k + 2, k + 4)]
    low, high = col or (GRASS_DARK, GRASS_LIGHT)
    m.mesh(verts, faces, 'Leaf', lambda q: mix(low, high, (q.z - c0.z) / (0.3 * size)), smooth=0, loose=lambda q: min(1, max(0, (q.z - c0.z) * 2.2)))


def flower(m, p, col, size=1.0, seed=0):
    rnd = np.random.RandomState(seed)
    o = G(*p)
    lean = Vector((rnd.uniform(-0.05, 0.05), rnd.uniform(-0.05, 0.05), 0.2 * size * rnd.uniform(0.8, 1.3)))
    top = o + lean
    sway = lambda q: min(1, max(0, (q.z - o.z) * 2.2))
    m.mesh([o + Vector((-0.006, 0, 0)), o + Vector((0.006, 0, 0)), top], [(0, 1, 2)], 'Leaf', GRASS_DARK, smooth=0, loose=sway)
    verts, faces = [top + Vector((0, 0, 0.012 * size))], []
    n = 5
    for i in range(n):
        a = 2 * math.pi * i / n
        for da, r in ((-0.42, 0.045), (0, 0.062), (0.42, 0.045)):
            verts.append(top + Vector((math.cos(a + da) * r * size, math.sin(a + da) * r * size, 0.018 * size)))
        k = 1 + i * 3
        faces.append((0, k, k + 1, k + 2))
    m.mesh(verts, faces, 'Leaf', lambda q: mix('#ffd84a', col, ((q - top).length - 0.012 * size) * 60 / size), smooth=0, loose=sway)


def scatter(m, x, z, top, wide, deep, seed, tufts=26, flowers=8, keep=0.95, cols=('#ffffff', '#f7c6e0', '#ffe169')):
    """Tufts and flowers beside the path."""
    rnd = np.random.RandomState(seed + 50)
    for i in range(tufts + flowers):
        for _ in range(8):
            px, pz = rnd.uniform(-wide / 2 + 0.18, wide / 2 - 0.18), rnd.uniform(-deep / 2 + 0.2, deep / 2 - 0.2)
            if abs(px) > keep or rnd.uniform() < 0.08:
                break
        spot = (x + px, top - 0.01, z + pz)
        if i < tufts:
            tuft(m, spot, rnd.uniform(0.6, 1.15), seed * 100 + i)
        else:
            flower(m, spot, cols[rnd.randint(len(cols))], rnd.uniform(0.8, 1.3), seed * 100 + i)


def boulder(m, p, r, seed=0, col=ROCK):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1)
    r = r if isinstance(r, (tuple, list)) else (r, r, r)
    for v in bm.verts:
        v.co *= 1 + 0.28 * rough(v.co, 0.8, seed)
        v.co.z = max(v.co.z, -0.6)
    m.add(bm, 'Rock', lambda q: mix(mix(ROCK_DARK, col, 0.6 + 0.6 * rough(q, 0.4, seed)), '#7a8a58', (rough(q, 0.5, seed + 2) - 0.1) * 1.2), at(G(*p), (0, 0, seed * 47 % 360), (r[0], r[2], r[1])), smooth=24)


def cloud(m, balls, voxel=0.14, flat=None, faces=None, mat='Cloud', puff=0.05):
    """Balls melted into one cloud. balls: (x, y, z, radius) in the game's axes. flat: cut level at that height."""
    me = kit.melt([(G(x, y, z), r) for x, y, z, r in balls], voxel, 3, faces)
    bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    for v in bm.verts:
        v.co += v.normal * puff * rough(v.co, 0.7, 1)
        if flat is not None and v.co.z > flat:
            v.co.z = flat + 0.03 * rough(v.co, 0.8, 2)
    lo = min(v.co.z for v in bm.verts); hi = max(v.co.z for v in bm.verts)
    m.add(bm, mat, lambda p: mix('#c9cbe8', '#ffffff', 0.25 + (p.z - lo) / (hi - lo) * 0.9), smooth=180)


def plank(m, c, s, seed=0, col=WOOD, bevel=0.018, turn=(0, 0, 0), **k):
    """A board. c: middle, s: its size, both in the game's axes; turn in Blender's."""
    rnd = np.random.RandomState(seed)
    t = rnd.uniform(-0.18, 0.18)
    c1 = mix(col, WOOD_DARK if t < 0 else WOOD_LIGHT, abs(t) * 2.2)
    m.box(G(*c), (s[0], s[2], s[1]), 'Wood', c1, bevel=bevel, seg=1, rot=turn, **k)


def beam(m, a, b, r, col=WOOD, sides=8, mat='Wood', r2=None, **k):
    """A round pole from a to b, in the game's axes."""
    m.tube([G(*a), G(*b)], [r, r if r2 is None else r2], mat, col, seg=sides, **k)


def square(m, a, b, wide, high, col=WOOD, mat='Wood', bevel=0.02, **k):
    """A squared timber from a to b."""
    a, b = G(*a), G(*b)
    d = b - a
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=(wide, high, d.length), verts=bm.verts)
    if bevel:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=1, affect='EDGES', profile=0.5)
    m.add(bm, mat, col, Matrix.Translation((a + b) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4(), smooth=1, **k)


def rope(m, a, b, sag=0.0, r=0.03, col=ROPE, n=8, **k):
    a, b = Vector(a), Vector(b)
    m.tube([G(*(a.lerp(b, t) - Vector((0, sag * 4 * t * (1 - t), 0)))) for t in (i / n for i in range(n + 1))], r, 'Cloth', col, seg=6, **k)


# ---------------------------------------------------------------- how it looks in Blender

def material(name):
    """Something like RainSolid.shader, for pictures only: the vertex colours, with the dark corners in them."""
    mt = bpy.data.materials.get(name)
    if mt:
        return mt
    mt = bpy.data.materials.new(name)
    mt.use_nodes = True
    n, l = mt.node_tree.nodes, mt.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    l.new(col.outputs['Color'], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = {'Gold': 0.25, 'Iron': 0.4, 'Paint': 0.45, 'Skin': 0.6}.get(name, 0.85)
    b.inputs['Metallic'].default_value = 1.0 if name == 'Gold' else 0.7 if name == 'Iron' else 0.0
    if name in ('Bow', 'Glow'):
        l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 0.9
    if name == 'Cloud':
        b.inputs['Subsurface Weight'].default_value = 0.6
        b.inputs['Subsurface Radius'].default_value = (0.4, 0.4, 0.5)
    return mt


kit.material = material
