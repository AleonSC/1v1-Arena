"""Everybody on the platform, dressed: Model-Storage's Base Male and Base Female with coats, hats and bags made here, cut down to a
few thousand triangles each. They keep those models' own bones. HushPerson.cs moves them.

The first texture coordinate isn't one: it says which of a person's colours a face takes, see SLOTS. The vertex colours are only the
shades within it.
"""
from base import *
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree

BASE = {'M': 'Custom Story Maker/Base Male', 'F': 'Custom Story Maker/Base Female'}
SLOTS = dict(none=0, coat=1, legs=2, hair=3, skin=4, extra=5)
WOOL, CLOTH, LEATHER, SKIN, SHINY, STEEL = finish(0.12), finish(0.2), finish(0.52), finish(0.36), finish(0.7), finish(0.75, True)
FINE = {'crowd': dict(Head=850, Hair=650, Hands=440, Shoes=260, Bottoms=420, eye=70, Coat=1150, Body=120), 'player': dict(Head=3400, Hair=2600, Hands=2400, Shoes=900, Bottoms=1100, eye=420, Coat=4200, Body=300)}
_kept = {}


class Source:
    """One of the two bodies, in the pose it was made in."""

    def __init__(self, who):
        with bpy.data.libraries.load(os.path.join(STORE, BASE[who], 'Source~', BASE[who].split('/')[-1] + '.blend')) as (src, dst): dst.objects = src.objects
        got = [o for o in dst.objects if o]
        for o in got: bpy.context.scene.collection.objects.link(o)
        bpy.context.view_layer.update()
        rig = [o for o in got if o.type == 'ARMATURE'][0]
        self.bones = {b.name: (np.array(rig.matrix_world @ b.head_local), np.array(rig.matrix_world @ b.tail_local), b.parent.name if b.parent else None) for b in rig.data.bones}
        self.names = list(self.bones)
        self.parts = {}
        for o in got:
            if o.type != 'MESH': continue
            me = o.data; w = o.matrix_world
            v = np.array([w @ x.co for x in me.vertices])
            weight = np.zeros((len(v), len(self.names)))
            index = {g.index: self.names.index(g.name) for g in o.vertex_groups if g.name in self.names}
            for x in me.vertices:
                for g in x.groups:
                    if g.group in index: weight[x.index, index[g.group]] += g.weight
            if weight.sum() < 1e-6: weight[:, self.names.index('Head')] = 1
            weight /= np.maximum(weight.sum(1, keepdims=True), 1e-6)
            self.parts[o.name] = dict(v=v, f=[list(p.vertices) for p in me.polygons], m=[p.material_index for p in me.polygons], colours=['#' + re.match(r'\w+ ([0-9A-F]{6})', m.name)[1] for m in me.materials], w=weight)
        for o in got: bpy.data.objects.remove(o)
        self.k = self.bones['Head'][0][2] / 1.565  # how tall, next to the man
        self.trees = {}

    def weights(self, points, where):
        """The skin weights of the nearest corner of the named parts."""
        if where not in self.trees:
            v = np.concatenate([self.parts[p]['v'] for p in where]); t = KDTree(len(v))
            for i, x in enumerate(v): t.insert(x, i)
            t.balance(); self.trees[where] = t, np.concatenate([self.parts[p]['w'] for p in where])
        t, w = self.trees[where]
        out = np.zeros((len(points), len(self.names)))
        for i, p in enumerate(points):
            near = t.find_n(p, 4); k = np.array([1 / (d + 0.004) for _, _, d in near]); out[i] = (w[[j for _, j, _ in near]] * k[:, None]).sum(0) / k.sum()
        return out


def source(who):
    if who not in _kept: _kept[who] = Source(who)
    return _kept[who]


def mesh(v, f, m=None):
    me = bpy.data.meshes.new('x'); me.from_pydata([tuple(p) for p in v], [], f)
    if m is not None:
        for i in range(max(m) + 1): me.materials.append(bpy.data.materials.get(f'slot{i}') or bpy.data.materials.new(f'slot{i}'))
        me.polygons.foreach_set('material_index', m)
    me.update(); return me


def fewer(me, faces):
    ob = kit.temp(me)
    n = sum(len(p.vertices) - 2 for p in me.polygons)
    if n > faces:
        d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = faces / n; d.use_collapse_triangulate = True
    return kit.evaluated(ob)


class Figure:
    """A body and what it wears, piece by piece: every piece remembers which bones carry it."""

    def __init__(self, name, who, fine):
        self.name, self.src, self.fine = name, source(who), FINE[fine]
        self.model = Model(name); self.k = self.src.k
        self.pieces = []  # (from, to, weights or None: worked out from `where`)

    def put(self, me, slot, shine, colour='#ffffff', where=None, bone=None, colours=None, rule=None, smooth=70):
        """me: a mesh. where: whose skin weights it borrows; or bone: the one it hangs on; rule(points): its weights."""
        bm = bmesh.new(); bm.from_mesh(me)
        layer = bm.loops.layers.uv.new('slot')
        got = self.model.bins.get(('Body', 'Suit')); base = len(got['v']) if got else 0
        n0 = len(got['f']) if got else 0; c0 = len(got['c']) if got else 0
        kinds = [f.material_index for f in bm.faces]
        self.model.add(bm, 'Suit', colour, None, smooth, uv='own', alpha=shine)
        bins = self.model.bins[('Body', 'Suit')]
        s = SLOTS[slot] if isinstance(slot, str) else None
        i = c0
        for k, f in zip(kinds, bins['f'][n0:]):
            sl, col, sh = (s, None, None) if colours is None else colours[k]
            for j in range(i, i + len(f)):
                bins['uv'][j] = ((SLOTS[sl] if isinstance(sl, str) else sl) + 0.5, 0.5)
                if col is not None: bins['c'][j] = (*(rgb(col) if isinstance(col, str) else col), shine if sh is None else sh)
            i += len(f)
        p = np.array(bins['v'][base:])
        if bone: w = np.zeros((len(p), len(self.src.names))); w[:, self.src.names.index(bone)] = 1
        elif rule: w = rule(p)
        else: w = self.src.weights(p, where)
        self.pieces.append((base, len(bins['v']), w))
        bpy.data.meshes.remove(me)

    def cut(self, part, keep):
        """Which faces of a part to keep: keep(middle)."""
        p = self.src.parts[part]; v = p['v']
        ok = [i for i, f in enumerate(p['f']) if keep(v[f].mean(0))]
        used = sorted({x for i in ok for x in p['f'][i]}); new = {a: b for b, a in enumerate(used)}
        return v[used], [[new[x] for x in p['f'][i]] for i in ok], [p['m'][i] for i in ok]

    # ---- the body

    def body(self, hat=None, curl=0.0, legs=True):
        """hat: how far up the hair may show."""
        s = self.src; F = self.fine; k = self.k
        self.put(fewer(mesh(*self.cut('Head', lambda c: True)[:2]), F['Head']), 'skin', SKIN, where=('Head',))
        self.put(fewer(mesh(*self.cut('Body', lambda c: c[2] > 1.44 * k and abs(c[0]) < 0.12)[:2]), F['Body']), 'skin', SKIN, where=('Body',))
        for eye in ('Left eye', 'Right eye'):
            v, f, m = self.cut(eye, lambda c: True); cs = s.parts[eye]['colours']
            self.put(fewer(mesh(v, f, m), F['eye']), None, SHINY, bone='Head', colours=[('skin', '#f4ece6', SKIN) if i in (4, 5) else ('none', c, SHINY if i < 4 else SKIN) for i, c in enumerate(cs)])
        v, f, m = self.cut('Mouth', lambda c: True); self.put(mesh(v, f, m), None, SKIN, bone='Head', colours=[('skin', '#d98f86', SKIN), ('skin', '#5a2a2a', SKIN)])
        v, f, m = self.cut('Brows', lambda c: True); self.put(mesh(v, f), 'hair', WOOL, '#c8c8c8', bone='Head')
        v, f, m = self.cut('Hair', lambda c: hat is None or c[2] < hat * k)
        if f: self.put(fewer(mesh(v, f), F['Hair']), 'hair', finish(0.34), where=('Hair',))
        v, f, m = self.cut('Hands', lambda c: True); w = s.weights(v, ('Hands',))
        self.put(fewer(mesh(self.grip(v, curl), f), F['Hands']), 'skin', SKIN, rule=lambda p: self.hands(p))
        v, f, m = self.cut('Shoes', lambda c: True); self.put(fewer(mesh(v, f), F['Shoes']), 'none', LEATHER, '#2a2320', where=('Shoes',))
        if legs:
            v, f, m = self.cut('Bottoms', lambda c: c[2] < 1.02 * k); self.put(fewer(mesh(v, f), F['Bottoms']), 'legs', CLOTH, where=('Bottoms',))

    def hands(self, p):
        w = np.zeros((len(p), len(self.src.names)))
        for i, side in enumerate('LR'):
            a, _, _ = self.src.bones['Hand' + side]; d = np.array([0.7071 if side == 'L' else -0.7071, 0, -0.7071])
            on = (p[:, 0] > 0) == (side == 'L'); t = np.clip((p @ d - a @ d) / 0.03 + 0.6, 0, 1)
            w[on, self.src.names.index('Hand' + side)] = t[on]; w[on, self.src.names.index('Forearm' + side)] = 1 - t[on]
        return w

    def grip(self, v, curl):
        """Bends the fingers towards the palm. curl: 0 as they were, 1 a fist round a handle."""
        if curl <= 0: return v
        v = v.copy()
        for side in 'LR':
            s = 1 if side == 'L' else -1
            a = self.src.bones['Hand' + side][0]; d, n = np.array([0.7071 * s, 0, -0.7071]), np.array([-0.7071 * s, 0, -0.7071])
            on = v[:, 0] * s > 0; q = v - a; t, h = q @ d, q @ n
            t0, r = 0.088 * self.k, 0.026 * self.k / curl
            far = on & (t > t0)
            ang = np.minimum((t[far] - t0) / r, 3.6); left = np.maximum(0, (t[far] - t0) - 3.6 * r)
            hi = h[far]; mid = r + 0.008
            tt = t0 + np.sin(ang) * (mid - hi) + np.cos(ang) * left; hh = mid - np.cos(ang) * (mid - hi) + np.sin(ang) * left
            v[far] += d * (tt - t[far])[:, None] + n * (hh - h[far])[:, None]
        return v

    # ---- clothes

    def limbs(self, r0, r1, r2, to=0.93):
        """Two sleeves, as shapes for kit.melt."""
        out = []
        for s in 'LR':
            a, b, _ = self.src.bones['UpperArm' + s]; c, d, _ = self.src.bones['Forearm' + s]
            e = c + (d - c) * to
            out += [(a, b, r0 * self.k, r1 * self.k), (c, e, r1 * self.k, r2 * self.k)]
        return out

    def coat(self, hem, grow=0.014, sleeve=(0.066, 0.056, 0.047), flare=1.0, slot='coat', shine=WOOL, colour='#ffffff', puff=0.0, paint=None, voxel=0.017):
        """The torso let out a little, sleeves, and a skirt down to hem (metres above the floor, for the man)."""
        k, s = self.k, self.src
        v, f, m = self.cut('Top', lambda c: abs(c[0]) < 0.235 * k and c[2] < 1.5 * k)
        me = mesh(v, f); me.update()
        n = np.array([x.normal for x in me.vertices]); bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
        for x, y in zip(bm.verts, n): x.co += Vector(y * grow)
        edges = [e for e in bm.edges if len(e.link_faces) == 1]; bmesh.ops.holes_fill(bm, edges=edges, sides=0)
        chest = bpy.data.meshes.new('c'); bm.to_mesh(chest); bm.free()
        shapes = self.limbs(*sleeve)
        for sgn in (-1, 1): shapes.append(((sgn * 0.12 * k, 0.012 * k, 1.405 * k), (0.085 * k, 0.07 * k, 0.06 * k)))
        top, wide, deep = 1.03 * k, 0.165 * k, 0.128 * k
        rows = 7 if hem < 0.8 else 3
        bm = bmesh.new(); bm.from_mesh(chest); bpy.data.meshes.remove(chest)
        ring = []
        for i in range(rows + 1):
            t = i / rows; z = top + (hem * k - top) * t; rx, ry = wide * (1 + 0.24 * t * flare + 0.10 * min(1, t * 4)) + grow, deep * (1 + 0.3 * t * flare + 0.08 * min(1, t * 4)) + grow
            ring.append([bm.verts.new((math.cos(a) * rx, 0.012 * k + math.sin(a) * ry, z)) for a in (j * 2 * math.pi / 28 for j in range(28))])
        for a, b in zip(ring, ring[1:]):
            for j in range(28): bm.faces.new((a[j], b[j], b[(j + 1) % 28], a[(j + 1) % 28]))
        bm.faces.new(ring[0]); bm.faces.new(ring[-1][::-1])
        for q in shapes:
            if len(q) == 4:
                a, b = Vector(q[0]), Vector(q[1]); d = b - a
                bmesh.ops.create_cone(bm, cap_ends=True, segments=20, radius1=q[2], radius2=q[3], depth=d.length, matrix=Matrix.Translation((a + b) / 2) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4())
                for p, r in ((a, q[2]), (b, q[3] if q is not shapes[1] and q is not shapes[3] else q[3] * 0.4)): bmesh.ops.create_uvsphere(bm, u_segments=18, v_segments=12, radius=r, matrix=Matrix.Translation(p))
            else: bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=12, radius=1, matrix=at(q[0], (0, 0, 0), q[1]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        me = bpy.data.meshes.new('coat'); bm.to_mesh(me); bm.free()
        ob = kit.temp(me)
        r = ob.modifiers.new('r', 'REMESH'); r.mode, r.voxel_size = 'VOXEL', voxel * k
        sm = ob.modifiers.new('s', 'SMOOTH'); sm.factor, sm.iterations = 0.5, 4
        me = kit.evaluated(ob)
        if puff:
            n = np.array([x.normal for x in me.vertices]); q = np.array([x.co for x in me.vertices])
            arm = np.abs(q[:, 0]) > 0.2 * k; along = np.where(arm, (np.abs(q[:, 0]) - q[:, 2]) * 0.7071, q[:, 2])
            q += n * (puff * (np.abs(np.sin(along * math.pi / 0.085)) - 0.4))[:, None]; me.vertices.foreach_set('co', q.astype(np.float32).ravel()); me.update()
        self.skin = BVHTree.FromPolygons([x.co[:] for x in me.vertices], [p.vertices[:] for p in me.polygons])
        me = fewer(me, self.fine['Coat'])
        where, names = ('Top', 'Body'), s.names

        def rule(p):
            w = s.weights(p, where)
            low = np.clip((1.0 * k - p[:, 2]) / (0.42 * k), 0, 1); side = np.clip(p[:, 0] / (0.09 * k) * 0.5 + 0.5, 0, 1); skirt = np.clip((1.02 * k - p[:, 2]) / 0.06, 0, 1) * (np.abs(p[:, 0]) < 0.3 * k)
            h = np.zeros_like(w); leg = 0.62 * low; h[:, names.index('Hips')] = 1 - leg; h[:, names.index('ThighL')] = leg * side; h[:, names.index('ThighR')] = leg * (1 - side)
            return w * (1 - skirt[:, None]) + h * skirt[:, None]
        self.rule = rule
        self.put(me, slot, shine, colour, rule=rule)

    def patch(self, fn, across, down, slot, shine, colour, off=0.004, back=False, thick=0.0):
        """Something that lies on the coat: fn(u, v) gives (x, height), seen from the front, or from behind."""
        bm = bmesh.new(); rows = []
        for j in range(down + 1):
            row = []
            for i in range(across + 1):
                x, z = fn(i / across, j / down); y0 = 1.0 if back else -1.0
                for _ in range(30):  # past its side: come in until there is some coat
                    hit = self.skin.ray_cast(Vector((x, y0, z)), Vector((0, -y0, 0)))
                    if hit[0] is not None or abs(x) < 0.02: break
                    x *= 0.97
                y = hit[0].y if hit[0] is not None else (0.1 if back else -0.1)
                row.append(bm.verts.new((x, y + (off if back else -off), z)))
            rows.append(row)
        for a, b in zip(rows, rows[1:]):
            for i in range(across): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]) if back else (a[i], b[i], b[i + 1], a[i + 1]))
        me = bpy.data.meshes.new('p'); bm.to_mesh(me); bm.free()
        self.put(me, slot, shine, colour, rule=self.rule)

    def shirt(self, tie='#1a1b20', white='#e9e7e2', low=1.2, wide=0.062, slot='none'):
        k = self.k
        self.patch(lambda u, v: ((u - 0.5) * 2 * wide * k * (1 - v ** 1.3 * 0.93), (1.475 - (1.475 - low) * v) * k), 6, 10, slot, finish(0.25), white, 0.004)
        if tie: self.patch(lambda u, v: ((u - 0.5) * 2 * k * (0.011 + 0.014 * min(1, v * 1.4)) * (1 if v < 0.97 else 0.4), (1.462 - (1.45 - low) * v) * k), 2, 10, 'none', finish(0.45), tie, 0.009)
        for s in (-1, 1):  # lapels
            self.patch(lambda u, v, s=s: (s * k * (wide * (1 - v ** 1.3 * 0.93) + (0.004 + 0.046 * math.sin(min(1, v * 1.25) * math.pi) ** 0.6) * (u if s > 0 else 1 - u)), (1.48 - (1.48 - low) * v) * k), 2, 9, 'coat', finish(0.3), '#dcdcdc', 0.0075)

    def line(self, z0, z1, x=0.0, wide=0.006, slot='coat', colour='#808080', shine=WOOL): self.patch(lambda u, v: (x * self.k + (u - 0.5) * wide, (z0 + (z1 - z0) * v) * self.k), 1, 8, slot, shine, colour, 0.0045)

    def buttons(self, zs, x=0.03, colour='#2a2622'):
        for z in zs:
            for s in ((-1, 1) if x else (0,)): self.patch(lambda u, v: (s * x * self.k + (u - 0.5) * 0.02, z * self.k + (0.5 - v) * 0.02), 1, 1, 'none', SHINY, colour, 0.008)

    def pockets(self, z=1.0, x=0.1, wide=0.1, high=0.022):
        for s in (-1, 1): self.patch(lambda u, v: (s * x * self.k + (u - 0.5) * wide, (z + (0.5 - v) * high - s * (u - 0.5) * 0.02) * self.k), 3, 1, 'coat', WOOL, '#a8a8a8', 0.007)

    def cloth(self, fn, across, down, slot, shine, colour='#ffffff', bone='Chest', **k):
        m = Model('t'); m.cloth(fn, across, down, 'Suit', '#ffffff', **k); self.take(m, slot, shine, colour, bone)

    def take(self, m, slot, shine, colour='#ffffff', bone='Chest', own=False):
        """Everything in a small model, hung on one bone."""
        for (part, mat), b in m.bins.items():
            cs = sorted({tuple(c[:3]) for c in b['c']}); i, kinds = 0, []
            for f in b['f']: kinds.append(cs.index(tuple(b['c'][i][:3])) if own else 0); i += len(f)
            self.put(mesh([Vector(v) for v in b['v']], b['f'], kinds), slot, shine, colour, bone=bone, colours=[(slot, c, shine) for c in cs] if own else None)

    def collar(self, high=0.075, slot='coat', shine=WOOL, gap=0.55, out=0.022, base=1.468, colour='#e4e4e4'):
        k = self.k

        def fn(u, v):
            a = -math.pi / 2 + gap + (2 * math.pi - 2 * gap) * u; fold = 1 - (1 - math.sin(a)) * 0.12
            r = 0.082 + out * v + 0.006
            return (math.cos(a) * r * 1.06 * k, (0.012 + math.sin(a) * r * 1.0 + 0.012) * k, (base + (0.028 if math.sin(a) > 0 else 0.028 * (1 + math.sin(a)) - 0.012) + high * (1 - v) * fold) * k)
        self.cloth(fn, 18, 3, slot, shine, colour, thick=0.007)

    def scarf(self, slot='extra', tail=0.3, colour='#ffffff', shine=WOOL):
        k = self.k; m = Model('s'); r = np.random.default_rng(3)
        for n, (z, w, t) in enumerate(((1.478, 0.088, 0.027), (1.512, 0.08, 0.024))):
            pts = [(math.cos(a) * w * 1.08 * k, (0.012 + math.sin(a) * w * 1.02) * k, (z + 0.018 * math.sin(a) + 0.006 * math.sin(a * 3 + n)) * k) for a in (i / 18 * 2 * math.pi for i in range(19))]
            m.tube(pts, [t * k * (1 + 0.12 * math.sin(i * 2.1 + n)) for i in range(19)], 'Suit', '#ffffff', seg=8, caps=False)
        self.take(m, slot, shine, colour)
        for x, t in ((0.035, tail), (-0.012, tail * 0.72)):
            if t: self.patch(lambda u, v: ((x + (u - 0.5) * 0.075 * (0.8 + 0.2 * v) + 0.01 * v) * k, (1.49 - t * v) * k), 3, 8, slot, shine, colour, 0.018 if x > 0 else 0.012)

    def cap(self, top=1.0, slot='extra', kind='beanie', colour='#ffffff'):
        k = self.k; m = Model('h'); z = self.src.parts['Head']['v'][:, 2].max(); y = 0.014 * k
        if kind == 'beanie':
            m.lathe([(0.112, -0.095), (0.119, -0.088), (0.119, -0.052), (0.113, -0.048), (0.112, -0.02), (0.1, 0.02), (0.07, 0.048), (0.03, 0.062), (0.0, 0.064)], 'Suit', '#ffffff', seg=22, c=(0, 0, 0)); sh = WOOL
        elif kind == 'fedora':
            m.lathe([(0.108, -0.06), (0.19, -0.072), (0.198, -0.066), (0.19, -0.062), (0.112, -0.046), (0.108, -0.01), (0.1, 0.05), (0.078, 0.066), (0.03, 0.052), (0.0, 0.05)], 'Suit', '#ffffff', seg=26); m.lathe([(0.1115, -0.05), (0.1115, -0.018), (0.108, -0.018)], 'Suit', '#4a4a4a', seg=26, caps=False); sh = WOOL
        elif kind == 'beret':
            m.lathe([(0.1, -0.07), (0.112, -0.062), (0.148, -0.02), (0.13, 0.02), (0.06, 0.04), (0.0, 0.046)], 'Suit', '#ffffff', seg=22, rot=(6, -14, 0)); m.cyl((0.01, 0, 0.05), 0.006, 0.03, 'Suit', '#ffffff', seg=6); sh = WOOL
        else:  # police
            m.lathe([(0.11, -0.075), (0.113, -0.02), (0.143, 0.018), (0.136, 0.036), (0.06, 0.05), (0.0, 0.052)], 'Suit', '#ffffff', seg=26, rot=(7, 0, 0)); sh = CLOTH
            m.cloth(lambda u, v: (math.sin((u - 0.5) * 2.3) * (0.112 + 0.062 * v * math.cos((u - 0.5) * 2.2)), -math.cos((u - 0.5) * 2.3) * (0.112 + 0.062 * v) + 0.004, -0.062 - 0.03 * v), 10, 3, 'Suit', '#1a1a1c', thick=0.006); m.box((0, -0.122, -0.005), (0.036, 0.008, 0.04), 'Suit', '#e8e4d8', 0.004)
        for b in m.bins.values(): b['v'] = [tuple(Vector(v) * k + Vector((0, y, z - 0.028 * k))) for v in b['v']]
        self.take(m, slot, sh, colour, 'Head', own=kind != 'beanie')

    def bag(self, slot='extra'):
        k = self.k; m = Model('b')
        m.blob([((0, 0.185, 1.23), (0.135, 0.075, 0.2)), ((0, 0.2, 1.12), (0.13, 0.085, 0.11))], 'Suit', '#ffffff', voxel=0.02, faces=360)
        m.box((0, 0.265, 1.12), (0.17, 0.05, 0.13), 'Suit', '#d0d0d0', 0.02); m.box((0, 0.262, 1.3), (0.2, 0.012, 0.012), 'Suit', '#707070')
        for b in m.bins.values(): b['v'] = [tuple(Vector(v) * k) for v in b['v']]
        self.take(m, slot, finish(0.25), bone='Chest', own=True)
        for s in (-1, 1): self.patch(lambda u, v: ((s * (0.098 + 0.012 * v) + (u - 0.5) * 0.034) * k, (1.475 - 0.27 * v) * k), 2, 9, slot, finish(0.25), '#b8b8b8', 0.01)

    def satchel(self, slot='extra'):
        k = self.k; m = Model('b'); m.box((0.235, 0.03, 0.95), (0.075, 0.27, 0.2), 'Suit', '#ffffff', 0.025); m.box((0.275, 0.03, 0.985), (0.014, 0.275, 0.13), 'Suit', '#e2e2e2', 0.012); m.box((0.284, 0.03, 0.93), (0.008, 0.03, 0.03), 'Suit', '#c9a24a', 0.004)
        for b in m.bins.values(): b['v'] = [tuple(Vector(v) * k) for v in b['v']]
        self.take(m, slot, LEATHER, bone='Hips', own=True)
        self.patch(lambda u, v: ((-0.1 + 0.27 * v + (u - 0.5) * 0.03) * k, (1.47 - 0.4 * v) * k), 1, 12, slot, LEATHER, '#d0d0d0', 0.008)
        self.patch(lambda u, v: ((-0.1 + 0.27 * v + (u - 0.5) * 0.03) * k, (1.47 - 0.4 * v) * k), 1, 12, slot, LEATHER, '#d0d0d0', 0.008, back=True)

    def hood(self, slot='coat'):
        k = self.k; m = Model('h'); m.blob([((0, 0.085, 1.475), (0.125, 0.06, 0.06)), ((-0.075, 0.02, 1.485), (0.05, 0.07, 0.035)), ((0.075, 0.02, 1.485), (0.05, 0.07, 0.035)), ((0, 0.11, 1.42), (0.08, 0.04, 0.06))], 'Suit', '#e8e8e8', voxel=0.016, faces=260)
        for b in m.bins.values(): b['v'] = [tuple(Vector(v) * k) for v in b['v']]
        self.take(m, slot, WOOL, own=True)

    def phones(self, slot='extra'):
        k = self.k; m = Model('h'); m.ring((0, 0.012, 1.7), 0.112, 0.011, 'Suit', '#2a2a2c', seg=26, sides=6, rot=(90, 0, 0), arc=180)
        for s in (-1, 1): m.cyl((s * 0.105, 0.012, 1.69), 0.036, 0.035, 'Suit', '#ffffff', seg=14, rot=(0, 90, 0), bevel=0.008)
        for b in m.bins.values(): b['v'] = [tuple(Vector(v) * k) for v in b['v']]
        self.take(m, slot, finish(0.5), bone='Head', own=True)

    def glasses(self, dark=False):
        k = self.k; m = Model('g')
        for s in (-1, 1): m.ring((s * 0.035, -0.105, 1.683), 0.024, 0.0028, 'Suit', '#1a1a1c', seg=14, sides=4, rot=(90, 0, 0)); m.tube([(s * 0.06, -0.1, 1.688), (s * 0.092, -0.04, 1.69), (s * 0.095, 0.02, 1.682)], 0.0026, 'Suit', '#1a1a1c', seg=4)
        m.box((0, -0.109, 1.686), (0.02, 0.004, 0.004), 'Suit', '#1a1a1c')
        for b in m.bins.values(): b['v'] = [tuple(Vector(v) * k) for v in b['v']]
        self.take(m, 'none', SHINY, bone='Head', own=True)

    def band(self, z, high, colour, slot='none', shine=finish(0.4)):
        """All the way round the body."""
        for back in (False, True): self.patch(lambda u, v: ((u - 0.5) * 0.292 * self.k, (z + (0.5 - v) * high) * self.k), 10, 1, slot, shine, colour, 0.007, back=back)

    # ---- done

    def finished(self):
        self.model.shade_corners(0.3, 0.42, rays=14)
        arm = bpy.data.armatures.new(self.name + 'Bones'); rig = bpy.data.objects.new(self.name, arm)
        bpy.context.scene.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig
        bpy.ops.object.mode_set(mode='EDIT')
        for n, (a, b, up) in self.src.bones.items():
            e = arm.edit_bones.new(n); e.head, e.tail = a, b
            if up: e.parent = arm.edit_bones[up]
        bpy.ops.object.mode_set(mode='OBJECT')
        ob = kit.build('Body_Suit', self.model.bins[('Body', 'Suit')], 'Suit'); ob.parent = rig
        w = np.concatenate([p[2] for p in self.pieces]); assert len(w) == len(ob.data.vertices), (len(w), len(ob.data.vertices))
        np.put_along_axis(w, np.argsort(-w, 1)[:, 4:], 0, 1); w[w < 0.02] = 0; w /= np.maximum(w.sum(1, keepdims=True), 1e-6)
        for i, n in enumerate(self.src.names):
            g = ob.vertex_groups.new(name=n)
            for v in np.nonzero(w[:, i])[0]: g.add([int(v)], float(w[v, i]), 'REPLACE')
        ob.modifiers.new('Armature', 'ARMATURE').object = rig
        return rig, ob


# ---------------------------------------------------------------- who there is. HushPeople.cs has the same names.

def Overcoat():
    f = Figure('Overcoat', 'M', 'crowd'); f.body(); f.coat(0.62); f.collar(); f.shirt(low=1.28, tie='#5a2530'); f.line(1.27, 0.64); f.buttons((1.2, 1.08, 0.96)); f.pockets(0.93); f.scarf(tail=0.2); return f

def Puffer():
    f = Figure('Puffer', 'M', 'crowd'); f.body(hat=1.735); f.coat(0.93, 0.026, (0.078, 0.068, 0.056), 0.4, shine=finish(0.42), puff=0.013); f.collar(0.085, shine=finish(0.42), out=0.03, gap=0.35); f.line(1.45, 0.95, wide=0.01, colour='#3a3a3a'); f.cap(slot='extra'); f.bag(); return f

def Suit():
    f = Figure('Suit', 'M', 'crowd'); f.body(); f.coat(0.84, 0.009, (0.06, 0.05, 0.042), 0.5); f.collar(0.045, slot='none', shine=finish(0.25), colour='#e9e7e2', out=0.012); f.shirt(low=1.17, tie='#28406a'); f.line(1.17, 0.86); f.buttons((1.14, 1.06), 0); f.pockets(0.98, high=0.03); f.glasses(); return f

def Trench():
    f = Figure('Trench', 'M', 'crowd'); f.body(hat=1.735); f.coat(0.55, flare=1.2); f.collar(0.09, out=0.035); f.line(1.45, 0.57); f.band(1.08, 0.04, '#9a9a9a', 'coat', WOOL); f.buttons((1.34, 1.24, 1.14, 0.98), 0.05); f.pockets(0.93); f.cap(kind='fedora', slot='extra'); return f

def Lady():
    f = Figure('Lady', 'F', 'crowd'); f.body(); f.coat(0.6, 0.012, (0.06, 0.052, 0.044), 1.3); f.collar(0.06, out=0.03); f.line(1.45, 0.62); f.band(1.07, 0.035, '#8a8a8a', 'coat', LEATHER); f.buttons((1.36, 1.26, 1.16), 0.035); f.scarf(tail=0.0); f.satchel(); return f

def Denim():
    f = Figure('Denim', 'F', 'crowd'); f.body(); f.coat(0.98, 0.012, (0.062, 0.054, 0.045), 0.3, shine=CLOTH); f.collar(0.05, shine=CLOTH, out=0.03); f.shirt(tie=None, white='#d8d2c6', low=1.12, wide=0.05); f.pockets(1.3, 0.075, 0.06); f.satchel(); return f

def Beret():
    f = Figure('Beret', 'F', 'crowd'); f.body(hat=1.76); f.coat(0.7, 0.012, (0.06, 0.052, 0.044), 1.6); f.collar(0.05); f.line(1.45, 0.72); f.buttons((1.34, 1.22, 1.1, 0.98), 0); f.pockets(0.95); f.cap(kind='beret'); return f

def Hoodie():
    f = Figure('Hoodie', 'F', 'crowd'); f.body(); f.coat(0.94, 0.016, (0.066, 0.058, 0.048), 0.3); f.hood(); f.patch(lambda u, v: ((u - 0.5) * (0.17 + 0.05 * v) * f.k, (1.12 - 0.13 * v) * f.k), 6, 3, 'coat', WOOL, '#c4c4c4', 0.008); f.phones(); f.bag(); return f

def Police():
    f = Figure('Police', 'M', 'crowd'); f.body(hat=1.735); f.coat(0.9, 0.018, (0.064, 0.055, 0.046), 0.3, shine=CLOTH); f.collar(0.045, shine=CLOTH)
    for back in (False, True):
        f.patch(lambda u, v: ((u - 0.5) * 0.28 * f.k * (1 if v > 0.25 else 0.72 + v), (1.47 - 0.47 * v) * f.k), 10, 10, 'none', finish(0.3), '#d6e637', 0.007, back=back)
        for z in (1.08, 1.2): f.patch(lambda u, v: ((u - 0.5) * 0.286 * f.k, (z + (0.5 - v) * 0.045) * f.k), 10, 1, 'none', finish(0.65), '#d9dde0', 0.0105, back=back)
        for s in (-1, 1): f.patch(lambda u, v: ((s * 0.075 + (u - 0.5) * 0.04) * f.k, (1.465 - 0.25 * v) * f.k), 1, 8, 'none', finish(0.65), '#d9dde0', 0.0105, back=back)
    m = Model('r'); m.box((0.1, -0.15, 1.36), (0.05, 0.03, 0.1), 'Suit', '#16171a', 0.008); m.cyl((0.115, -0.15, 1.43), 0.005, 0.07, 'Suit', '#16171a', seg=6)
    f.take(m, 'none', LEATHER, own=True); f.band(1.0, 0.05, '#16171a', 'none', LEATHER); f.cap(kind='police', slot='extra'); return f

def Agent():
    f = Figure('Agent', 'M', 'player'); f.body(curl=1.0); f.coat(0.6, 0.013, (0.063, 0.053, 0.045), 1.1, voxel=0.012); f.collar(0.08, out=0.03); f.shirt(low=1.16, tie='#101114'); f.line(1.16, 0.62); f.buttons((1.12, 1.02, 0.92), 0.0, '#101010'); f.pockets(0.95); f.scarf(tail=0.36); return f

def Shadow():
    f = Figure('Shadow', 'F', 'player'); f.body(curl=1.0); f.coat(0.64, 0.012, (0.058, 0.05, 0.043), 1.3, voxel=0.012); f.collar(0.09, out=0.035); f.shirt(low=1.2, tie=None, white='#17181c', wide=0.05); f.line(1.2, 0.66); f.band(1.07, 0.036, '#707070', 'coat', LEATHER); f.buttons((1.16, 0.98, 0.88), 0.032, '#101010'); f.pockets(0.95); f.scarf(tail=0.36); return f


LOOKS = (Overcoat, Puffer, Suit, Trench, Lady, Denim, Beret, Hoodie, Police, Agent, Shadow)
# Colours for a picture: coat, legs, hair, skin, extra.
SHOWN = dict(Overcoat=('#4a4f5c', '#2b2d33', '#3b2417', '#e8b894', '#8a5a3a'), Puffer=('#3f6a4e', '#39425a', '#1c1512', '#8a5a3c', '#c9a23a'), Suit=('#2f3646', '#2f3646', '#5a4030', '#d9a47e', '#ffffff'),
             Trench=('#b59b6c', '#3a3530', '#8a8580', '#f0c4a4', '#4a4038'), Lady=('#8a3a44', '#26262c', '#5e3a1f', '#e8b894', '#5a3a28'), Denim=('#5878a0', '#2c2c34', '#1c1512', '#6a4430', '#7a4a2a'),
             Beret=('#4a5a78', '#1e1e24', '#c98a4a', '#f0c8a8', '#a83238'), Hoodie=('#8a8f98', '#33405c', '#3a2418', '#c98a64', '#d8d8d8'), Police=('#1d2740', '#1b2236', '#3b2417', '#e8b894', '#1d2740'),
             Agent=('#1d1e23', '#17181c', '#17110e', '#e0ae8a', '#e0463a'), Shadow=('#1d1e23', '#17181c', '#2a1610', '#e8bc9c', '#3a86e0'))


def paint(ob, colours):
    """For a look in Blender: what the shader does with the slots."""
    me = ob.data; ca = me.color_attributes['Col'].data; uv = me.uv_layers['UVMap'].data
    table = [(1, 1, 1)] + [rgb(c) for c in colours]
    for i in range(len(me.loops)):
        c = ca[i].color_srgb; t = table[int(uv[i].uv[0])]; ca[i].color_srgb = (c[0] * t[0], c[1] * t[1], c[2] * t[2], c[3])


if __name__ == '__main__':
    import time
    for n in sys.argv[1:] or [f.__name__ for f in LOOKS]:
        t = time.time(); kit.clear(); _kept.clear()
        rig, ob = globals()[n]().finished()
        kit.export(n, [rig, ob])
        print(f'{n:10} {sum(len(p.vertices) - 2 for p in ob.data.polygons):6} triangles {len(ob.data.vertices)} corners {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB {time.time() - t:.0f}s', flush=True)
        if os.environ.get('SEE'):
            paint(ob, SHOWN[n]); kit.picture(os.path.join(WORK, n + '.png'), [ob], (360, 560), (0.45, -1, 0.12), 12, far=4.4, lens=70); kit.picture(os.path.join(WORK, n + 'Back.png'), [ob], (360, 560), (-0.6, 1, 0.12), 8, far=4.4, lens=70)
