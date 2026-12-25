"""Masquerade's workbench: Heist's (../Heist/kit.py) with the ball's own materials and folder.

Same axes: z is up, a model's front looks along -y. A spot (x, z) in Unity's ballroom is at (-x, -z) here: see spot().
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('MASKED_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))  # its kit; anything else here goes first
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, turn, move, rgb, shade

HEIST = kit.OUT
kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'Masquerade')
os.makedirs(OUT, exist_ok=True)

# The floor, in metres. Sim/Ballroom.cs has the same numbers.
HALF_W, HALF_D, DOOR = 12.0, 6.5, 1.0
PUNCH, PAINTING, CLOCK, PIANO, ROSES = (-8.6, -1.8), (-6.4, 6.5), (0.6, 6.3), (8.2, 4.95), (6.6, -3.0)

kit.MATERIALS.update({
    'Dress': ('Smooth', 1.0, 0.5, 0.0),      # guests: every vertex says how shiny it is, see finish()
    'Damask': ('Damask', 1.5, 0.22, 0.0), 'Portrait': ('Portrait', 0.0, 0.5, 0.0), 'Lacquer': ('Smooth', 1.0, 0.95, 0.0), 'Silver': ('Metal', 0.8, 0.9, 1.0),
    'Sky': ('Smooth', 1.0, 0.0, 0.0),
})


def finish(smooth, metal=False):
    """How shiny a bit of costume is, as it's kept in the vertices' alpha. Masked.cginc reads it back."""
    return (0.51 if metal else 0.0) + 0.48 * smooth


VELVET, WOOL, LEATHER, SKIN, SATIN, CHINA = finish(0.08), finish(0.2), finish(0.5), finish(0.42), finish(0.62), finish(0.85)
GOLD, STEEL = finish(0.72, True), finish(0.8, True)
GILT, BLACK = '#e3b04b', '#17141c'


def spot(x, z, h=0.0):
    return (-x, -z, h)


def ramp(a, b, v):
    t = min(1.0, max(0.0, (v - a) / (b - a)))
    return t * t * (3 - 2 * t)


FINE = 1.0  # how finely round things are cut up: less in the game, where a guest is a hundred pixels tall, more for close-ups


def cuts(n, least):
    return max(min(n, least), int(round(n * FINE)))


class Model(kit.Model):
    """As in the kit, and a shape can also be painted: paint(point) gives the colour, or (colour, finish), of the face there, or None."""

    def add(self, bm, mat, col, m=None, smooth=40, paint=None, tints=None, **k):
        out = self.bins.get((k.get('part') or self.part, mat))
        f0, c0 = (len(out['f']), len(out['c'])) if out else (0, 0)
        super().add(bm, mat, col, m, smooth, **k)
        if not paint and not tints:
            return
        out = self.bins[(k.get('part') or self.part, mat)]
        i = c0
        for n, f in enumerate(out['f'][f0:]):
            if tints: got = tints[n % len(tints)]
            else: got = paint(sum((Vector(out['v'][v]) for v in f), Vector()) / len(f))
            if got is not None:
                c, a = got if isinstance(got, tuple) and isinstance(got[0], (str, tuple)) else (got, None)
                c = rgb(c) if isinstance(c, str) else c
                for j in range(i, i + len(f)):
                    out['c'][j] = (*c, out['c'][j][3] if a is None else a)
            i += len(f)

    def ball(self, c, r, mat, col, seg=20, **k): super().ball(c, r, mat, col, seg=cuts(seg, 8), **k)
    def lathe(self, profile, mat, col, c=(0, 0, 0), seg=32, **k): super().lathe(profile, mat, col, c, seg=cuts(seg, 12), **k)
    def ring(self, c, r, thick, mat, col, seg=28, sides=8, **k): super().ring(c, r, thick, mat, col, seg=cuts(seg, 12), sides=cuts(sides, 4), **k)

    def tube(self, points, radius, mat, col, seg=10, smooth_path=0, **k):
        super().tube(points, radius, mat, col, seg=cuts(seg, 6), smooth_path=cuts(smooth_path, 2) if smooth_path else 0, **k)

    def cloth(self, fn, across, down, mat, col, thick=0.012, closed=False, smooth=70, least=4, sides=0, hem=0, tint=None, toward=None, **k):
        """A sheet: fn(u, v) gives the spot, u and v from 0 to 1. With `thick` it gets a back as well, that far behind the front.
        A single sheet looks away from the upright line through its middle, or towards `toward` ('in': the other way round).
        sides, hem: how wide a border to keep apart along the sides and the bottom. tint(u, v): the colour, or (colour, finish), there."""
        bm = bmesh.new()
        across, down = cuts(across, least), cuts(down, 3)
        us = [i / across for i in range(across + 1)]
        vs = [j / down for j in range(down + 1)]
        if sides: us = [0.0] + [sides + (1 - 2 * sides) * u for u in us] + [1.0]
        if hem: vs = [v * (1 - hem) for v in vs] + [1.0]
        n = len(us) - 1
        rows = [[bm.verts.new(fn(u, v)) for u in (us[:-1] if closed else us)] for v in vs]
        m, tints = len(rows[0]), []
        for j, (a, b) in enumerate(zip(rows, rows[1:])):
            for i in range(n):
                q = [a[i], b[i], b[(i + 1) % m], a[(i + 1) % m]]
                if len({tuple(round(c, 6) for c in v.co) for v in q}) == 4:
                    bm.faces.new(q)
                    if tint: tints.append(tint((us[i] + us[i + 1]) / 2, (vs[j] + vs[j + 1]) / 2))
        if thick:
            bmesh.ops.solidify(bm, geom=bm.faces[:] + bm.edges[:] + bm.verts[:], thickness=thick)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if not thick:
            mid = sum((v.co for v in bm.verts), Vector()) / len(bm.verts)
            way = 0.0
            for f in bm.faces:
                c = f.calc_center_median() - mid
                want = Vector((c.x, c.y, 0)) if toward in (None, 'in') else Vector(toward)
                way += f.normal.dot(want) * f.calc_area() * (-1 if toward == 'in' else 1)
            if way < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        self.add(bm, mat, col, None, smooth, tints=tints or None, **k)

    def harlequin(self, fn, across, down, mat, one, other, cut=3, smooth=70, **k):
        """A closed sheet, as cloth(), cut into diamonds that take turns: `across` halves of a diamond round it (even), `down` from top to bottom."""
        bm, tints = bmesh.new(), []
        kept = {}

        def spot(u, v):
            key = (round(u % 1.0, 5) % 1.0, round(v, 5))
            if key not in kept: kept[key] = bm.verts.new(fn(*key))
            return kept[key]
        for j in range(down + 1):
            for i in range(j % 2, across, 2):
                for a in range(cut):
                    for b in range(cut):
                        q = []
                        for s, t in ((a, b), (a + 1, b), (a + 1, b + 1), (a, b + 1)):
                            q.append(((i + (s - t) / cut) / across, min(1.0, max(0.0, (j - 1 + (s + t) / cut) / down))))
                        vs = [spot(*p) for p in q]
                        vs = [v for n, v in enumerate(vs) if v is not vs[n - 1]]
                        if len(set(vs)) < 3 or max(p[1] for p in q) - min(p[1] for p in q) < 1e-6 or bm.faces.get(vs): continue
                        bm.faces.new(vs); tints.append(one if i % 2 else other)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        self.add(bm, mat, '#ffffff', None, smooth, tints=tints, **k)

    def shade_corners(self, reach=0.5, dark=0.3, skip=(), rays=20):
        """Darkens the paint where little light gets in: folds, under hats, between arms and body. Parts named in skip throw no shade on the others."""
        from mathutils.bvhtree import BVHTree
        vs, fs = [], []
        for (part, _), b in self.bins.items():
            if part in skip: continue
            base = len(vs); vs += b['v']; fs += [[i + base for i in f] for f in b['f']]
        base = len(vs); vs += [(-3, -3, 0), (3, -3, 0), (3, 3, 0), (-3, 3, 0)]; fs.append([base, base + 1, base + 2, base + 3])
        tree = BVHTree.FromPolygons(vs, fs)
        r = np.random.default_rng(4)
        ways = []
        for i in range(rays):
            u, a = (i + 0.5) / rays, i * 2.39996
            ways.append((math.sqrt(u) * math.cos(a), math.sqrt(u) * math.sin(a), math.sqrt(1 - u)))
        for (part, _), b in self.bins.items():
            seen, corner = {}, []
            for f in b['f']:
                p = [Vector(b['v'][i]) for i in f]
                mid = sum(p, Vector()) / len(p)
                n = Vector()
                for i in range(len(p)): n += (p[i] - mid).cross(p[(i + 1) % len(p)] - mid)
                if n.length < 1e-14:
                    corner += [(i, None) for i in f]; continue
                n.normalize()
                t = n.orthogonal().normalized(); s = n.cross(t)
                k = 0.0
                for x, y, z in ways:
                    hit = tree.ray_cast(mid + n * 0.003, t * x + s * y + n * z, reach)
                    k += 1.0 if hit[0] is None else (hit[3] / reach) ** 0.7
                k /= rays
                for i in f:
                    a = seen.setdefault(i, [0.0, 0.0]); a[0] += k; a[1] += 1
                    corner.append((i, k))
            out = []
            soft = {i: v[0] / v[1] for i, v in seen.items()}
            for _ in range(2):  # evens out the grain
                more = {}
                for f in b['f']:
                    mean = sum(soft.get(i, 1.0) for i in f) / len(f)
                    for i in f:
                        a = more.setdefault(i, [0.0, 0.0]); a[0] += mean; a[1] += 1
                soft = {i: v[0] / v[1] for i, v in more.items()}
            for c, (i, own) in zip(b['c'], corner):
                k = 1.0
                if own is not None:
                    k = 0.85 * soft[i] + 0.15 * own
                low = dark + 0.3 * ramp(0.75, 0.95, min(c[:3]))  # lace and china let light through
                k = low + (1 - low) * k ** 0.9
                top = max(c[:3]) or 1.0  # light that has bounced about takes on the colour: skin goes warm in the shade, not grey
                out.append((*(v * k ** (1.3 - 0.75 * v / top) for v in c[:3]), c[3]))
            b['c'] = out


# ---------------------------------------------------------------- materials, as Blender shows them

def image(name, color=True):
    for folder in (OUT, HEIST, WORK):
        path = os.path.join(folder, name + '.png')
        if os.path.exists(path):
            im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
            im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
            im.alpha_mode = 'CHANNEL_PACKED'
            return im


plain = kit.material


def material(name):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = plain(name)
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = [x for x in n if x.type == 'VERTEX_COLOR'][0]
    if name == 'Dress':
        def sums(op, a, v):
            x = n.new('ShaderNodeMath'); x.operation = op; l.new(a, x.inputs[0]); x.inputs[1].default_value = v
            return x.outputs[0]
        metal = sums('GREATER_THAN', col.outputs['Alpha'], 0.5)
        low = n.new('ShaderNodeMath'); low.operation = 'SUBTRACT'; l.new(col.outputs['Alpha'], low.inputs[0]); l.new(sums('MULTIPLY', metal, 0.51), low.inputs[1])
        l.new(metal, b.inputs['Metallic'])
        l.new(sums('ADD', sums('MULTIPLY', low.outputs[0], -1 / 0.48), 1.0), b.inputs['Roughness'])
        for k in list(b.inputs['Base Color'].links): l.remove(k)
        l.new(col.outputs['Color'], b.inputs['Base Color'])
    if name == 'Portrait':
        for k in list(b.inputs['Base Color'].links): l.remove(k)
        im = image('Portrait')
        if im:
            t = n.new('ShaderNodeTexImage'); t.image = im; l.new(t.outputs['Color'], b.inputs['Base Color'])
    if name in ('Glow', 'Sky'):
        l.new(col.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 14 if name == 'Glow' else 1.0
    return m


kit.image, kit.material = image, material
