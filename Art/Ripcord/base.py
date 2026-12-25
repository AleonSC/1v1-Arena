"""Ripcord's workbench: Heist's (../Heist/kit.py) with what spinning things need on top.

Same axes: z is up, a model's front looks along -y. Seen from above, round is the same way round here as in the game.
A vertex colour's alpha says how much of the player's colour it takes; on Crowd, who it is, so that they don't all jump at once.
A Blur is the shell a spinning blade sweeps over (see Piece.blur): RipSpin.shader shows it instead of teeth too fast to see.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('RIPCORD_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, rgb, shade
from mathutils.bvhtree import BVHTree

kit.OUT = OUT = os.path.join(os.path.dirname(kit.OUT), 'Ripcord')
os.makedirs(OUT, exist_ok=True)

# How smooth and how much of a metal each one is. RipLook.cs has the same table.
SURFACES = {'Metal': (0.78, 1.0), 'Plastic': (0.72, 0.0), 'Rubber': (0.3, 0.0), 'Glow': (0.5, 0.0), 'Floor': (0.7, 0.2), 'Deck': (0.55, 0.3), 'Crowd': (0.2, 0.0), 'Blur': (0.6, 0.3)}
for k, (smooth, metal) in SURFACES.items():
    kit.MATERIALS[k] = ('', 0.0, smooth, metal)

PLAYER = {'now': '#ff5a52'}  # for the pictures made here; Make.PlayerColors has the game's

# Main colour, a second one, trim, and what glows. RipLook.cs has the last for the game's lights.
BEASTS = {
    'Phoenix': ('#e2411f', '#ff8a1e', '#ffc93c', '#ff9a2e'), 'Wyvern': ('#128c80', '#1fc1a6', '#e8b23a', '#35ffd0'),
    'Tortoise': ('#4d7a4a', '#7ba65a', '#b98b3e', '#a8ff5a'), 'Stag': ('#1f8a66', '#7fe0b6', '#f3ead2', '#b8ffe0'),
    'Mammoth': ('#5d3823', '#8a5636', '#f1e6cc', '#8fd8ff'), 'Octopus': ('#6a2fc4', '#a765f2', '#ff9ad5', '#d07bff'),
}
TEETH = {'Phoenix': 3, 'Wyvern': 4, 'Tortoise': 6, 'Stag': 5, 'Mammoth': 4, 'Octopus': 8}  # as Arena.Teeth


def way(a, r=1.0, z=0.0):
    """A spot r from the middle, a degrees round."""
    a = math.radians(a)
    return Vector((math.cos(a) * r, math.sin(a) * r, z))


class Piece(kit.Model):
    def round(self, n, make, start=0.0):
        """make(i) n times, each turned on by an nth of the way."""
        was = self.place
        for i in range(n):
            self.place = was @ kit.turn(0, 0, start + 360 * i / n)
            make(i)
        self.place = was

    def disc(self, outline, z, h, mat, col, bevel=0.01, **k):
        """outline(degrees): how far out it reaches that way."""
        steps = k.pop('steps', 144)
        self.slab([tuple(way(360 * i / steps, outline(360 * i / steps)).xy) for i in range(steps)], h, mat, col, at((0, 0, z)), bevel=bevel, **k)

    def leaf(self, a, b, wide, z, h, mat, col, bend=0.0, fat=0.5, bevel=0.006, steps=14, lift=0.0, **k):
        """A blade of grass, seen from above, from a to b, (radius, degrees) each: the way there runs evenly in both, and bows out by bend."""
        mid = []
        for i in range(steps + 1):
            t = i / steps
            r = a[0] + (b[0] - a[0]) * t + bend * math.sin(math.pi * t)
            mid.append((way(a[1] + (b[1] - a[1]) * t, r), t))
        left, right = [], []
        for i, (p, t) in enumerate(mid):
            d = (mid[min(i + 1, steps)][0] - mid[max(i - 1, 0)][0]).normalized()
            w = wide * math.sin(math.pi * t ** fat) ** 0.8 if 0 < t < 1 else 0
            n = Vector((-d.y, d.x, 0))
            left.append(p + n * w); right.append(p - n * w)
        out = left[:1] + right[1:-1] + left[-1:] + left[-2:0:-1]
        area = sum(p.x * q.y - q.x * p.y for p, q in zip(out, out[1:] + out[:1]))
        if area < 0:
            out.reverse()
        c = mid[steps // 2][0]
        tilt = Matrix.Translation((c.x, c.y, z)) @ (kit.turn(0, 0, 0) if not lift else Matrix.Rotation(lift, 4, Vector((-c.y, c.x, 0)))) @ Matrix.Translation((-c.x, -c.y, 0))
        self.slab([tuple(p.xy) for p in out], h, mat, col, tilt, bevel=bevel, **k)

    def hollow(self, strong=0.7, reach=0.25, rays=32, skip=('Glow', 'Crowd', 'Blur')):
        """Darkens what is tucked away."""
        verts, faces = [], []
        for (part, mat), b in self.bins.items():
            base = len(verts)
            verts += [Vector(v) for v in b['v']]
            faces += [[i + base for i in f] for f in b['f']]
        tree = BVHTree.FromPolygons(verts, faces)
        rnd = np.random.RandomState(4)
        ways = rnd.normal(size=(rays, 3)); ways /= np.linalg.norm(ways, axis=1)[:, None]
        ways = [Vector(w) for w in ways]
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
            seen = []
            for v, w in zip(b['v'], n):
                if w.length < 1e-14:
                    seen.append(1.0); continue
                w = w.normalized(); p = Vector(v) + w * reach * 0.012
                lost = total = 0.0
                for d in ways:
                    k = d.dot(w)
                    if k < 0:
                        d, k = -d, -k
                    total += k
                    hit = tree.ray_cast(p, d, reach)
                    if hit[0] is not None:
                        lost += k * (1 - hit[3] / reach)
                seen.append(1 - strong * min(1.0, 1.4 * lost / max(total, 1e-6)))
            i = 0
            for f in b['f']:
                for j in f:
                    c = b['c'][i]
                    b['c'][i] = (c[0] * seen[j], c[1] * seen[j], c[2] * seen[j], c[3])
                    i += 1


    def blur(self, inner=0.0, rows=20, turns=180):
        """The shell its shapes sweep over when it spins: how high they stand at every radius, their colours all run together, and
        in uv how much of the way round there is something at all, and how far out this is."""
        verts, faces, cols = [], [], []
        for (part, mat), b in self.bins.items():
            base, i = len(verts), 0
            verts += [Vector(v) for v in b['v']]
            for f in b['f']:
                faces.append([j + base for j in f]); cols.append(np.mean(b['c'][i:i + len(f)], axis=0)); i += len(f)
        tree = BVHTree.FromPolygons(verts, faces)
        far = max(math.hypot(v.x, v.y) for v in verts)
        low = min(v.z for v in verts if math.hypot(v.x, v.y) > far * 0.9)
        prof = []
        for k in range(rows + 1):
            r = inner + (far * 0.995 - inner) * k / rows
            highs, tints = [], []
            for a in range(turns):
                hit = tree.ray_cast(way(360 * a / turns, r, 2.0), Vector((0, 0, -1)))
                if hit[0] is not None:
                    highs.append(hit[0].z); tints.append(cols[hit[2]])
            if highs:
                prof.append((r, float(np.quantile(highs, 0.8)) + 0.012, np.mean(tints, axis=0), len(highs) / turns))
        # Its rim falls away to the lowest of it.
        r, z, c, full = prof[-1]
        prof += [(far * 1.004, (z + low) / 2, c, max(full, 0.35)), (far * 0.99, low, c, max(full, 0.35))]
        bm = bmesh.new()
        lay = bm.loops.layers.uv.new('uv')
        seg = 64
        rings = [[bm.verts.new(way(360 * i / seg, max(r, 1e-3), z)) for i in range(seg)] for r, z, _, _ in prof]
        made = []
        for k, (p, q) in enumerate(zip(rings, rings[1:])):
            for i in range(seg):
                f = bm.faces.new((p[i], q[i], q[(i + 1) % seg], p[(i + 1) % seg]))
                for l, j in zip(f.loops, (k, k + 1, k + 1, k)):
                    l[lay].uv = (prof[j][3], prof[j][0] / far)
                made += [prof[j][2] for j in (k, k + 1, k + 1, k)]
        self.add(bm, 'Blur', (1, 1, 1), smooth=80, uv='own', part='Blur')
        self.bins[('Blur', 'Blur')]['c'] = [tuple(float(x) for x in c) for c in made]


def material(name):
    """Vertex colours, with the player's laid over where they say so. For the pictures made here."""
    key = name + PLAYER['now'] if name in SURFACES else name
    m = bpy.data.materials.get(key)
    if m:
        return m
    smooth, metal = SURFACES[name]
    m = bpy.data.materials.new(key)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = n.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    mul = n.new('ShaderNodeMix'); mul.data_type, mul.blend_type = 'RGBA', 'MULTIPLY'
    l.new(col.outputs['Alpha'], mul.inputs['Factor']); l.new(col.outputs['Color'], mul.inputs['A'])
    mul.inputs['B'].default_value = (*(v ** 2.2 for v in rgb(PLAYER['now'])), 1)
    l.new(mul.outputs['Result'], b.inputs['Base Color'])
    b.inputs['Metallic'].default_value, b.inputs['Roughness'].default_value = metal, 1 - smooth
    if name == 'Glow':
        l.new(mul.outputs['Result'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 2.2
    return m


kit.material = material
