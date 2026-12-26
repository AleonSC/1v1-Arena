"""The ninja: one mesh that MoonNinja.cs bends. Unity's axes, its right hand at +x, looking along +z, arms held out and down.

It's modelled finely first, and then brought down to TRIANGLES (see shrink): their colours go into one small texture, Skin.png, whose
alpha is how much of the player's colour goes there. Every corner carries what the shader needs to move it: the second set of texture
coordinates holds two bones, the third how much it follows the second of them.

Everything lies on a few surfaces (Round): the trunk, the head, an arm, a leg. A spot on one is how far along it (0 to 1) and at
which angle (degrees, 0 in front, 90 on the outside); cloth, bands and plates are laid over that, each a little further out.
"""
from base import *
from PIL import Image
from mathutils.kdtree import KDTree

kit.MATERIALS['Ninja'] = ('Skin', 1.0, 0.0, 0.0)
GAIN = 1.9
TRIANGLES, WIDE, CELL = 1000, 256, 8  # the last two: dots across the texture, and across the square that two triangles share

# The joints. MoonBody.cs has the same numbers.
S = math.sqrt(.5)
JOINTS = {'hips': (0, .95, 0), 'spine': (0, 1.08, 0), 'chest': (0, 1.24, -.005), 'head': (0, 1.5, .005),
          'shoulder': (.175, 1.4, -.005), 'elbow': (.175 + .27 * S, 1.4 - .27 * S, -.005), 'wrist': (.175 + .52 * S, 1.4 - .52 * S, .01), 'hip': (.092, .91, 0), 'knee': (.098, .5, .012), 'ankle': (.1, .085, -.012)}
BONES = ['hips', 'spine', 'chest', 'head', 'upperL', 'foreL', 'handL', 'upperR', 'foreR', 'handR', 'thighL', 'shinL', 'footL', 'thighR', 'shinR', 'footR',
         'shoulderL', 'shoulderR', 'elbowL', 'elbowR', 'hipL', 'hipR', 'kneeL', 'kneeR']
CLOTH, LEGS, DIM, INK, HIDE, SKIN = '#262b3b', '#20242f', '#191c26', '#12141b', '#33261d', '#b98a6a'
CORD, PLATE, STEEL, STRAW = '#5a5f70', '#2b2f38', '#98a2b0', '#7d6a48'
SOFT, DULL, SHINE, IRONISH = .04, .1, .3, .82  # smoothness halved; past a half it is metal


def ramp(a, b, v):
    t = min(1.0, max(0.0, (v - a) / (b - a)))
    return t * t * (3 - 2 * t)


def bump(x, mid, wide): return math.exp(-((x - mid) / wide) ** 2)
def polar(a): return (a + 180) % 360 - 180


def over(a, half, b, w):
    """From one bone to another, by way of the one between them."""
    B = BONES.index
    return (B(a), B(half), w * 2) if w < .5 else (B(half), B(b), w * 2 - 1)


def follow(part, p):
    """Which two bones move a spot (in Unity's axes), and how much of the second."""
    B = BONES.index
    side = part[-1]
    if part.startswith('Arm'):
        a, b, c = (Vector(JOINTS[k]) for k in ('shoulder', 'elbow', 'wrist'))
        q = Vector((abs(p.x), p.y, p.z)); d = (c - a).normalized(); s = (q - a).dot(d)
        if s < .12: return over('chest', 'shoulder' + side, 'upper' + side, ramp(-.06, .1, s))
        if s < .4: return over('upper' + side, 'elbow' + side, 'fore' + side, ramp(.2, .34, s))
        return B('fore' + side), B('hand' + side), ramp(.495, .54, s)
    if part.startswith('Sode'): return B('shoulder' + side), B('upper' + side), .35  # the plates on its shoulders
    if part.startswith('Leg'):
        if p.y > .72: return over('hips', 'hip' + side, 'thigh' + side, ramp(1.0, .82, p.y))
        if p.y > .3: return over('thigh' + side, 'knee' + side, 'shin' + side, ramp(.585, .415, p.y))
        return B('shin' + side), B('foot' + side), ramp(.135, .075, p.y)
    if part == 'Head': return B('chest'), B('head'), ramp(1.42, 1.51, p.y)
    if part == 'Hem':  # the skirt of the jacket lies on the thighs
        return B('hips'), B('thighL' if p.x < 0 else 'thighR'), .8 * ramp(.97, .8, p.y) * ramp(.0, .075, abs(p.x))
    if p.y < 1.1: return B('hips'), B('spine'), ramp(.98, 1.1, p.y)
    return B('spine'), B('chest'), ramp(1.1, 1.24, p.y)


class Round:
    """A round surface along a path of (x, y, z, how wide, how deep). side: which way 90 degrees is. square: 2 is an ellipse, more has corners.
    dent(t, a): how much further out it is at a spot."""

    def __init__(self, path, side=(1, 0, 0), front=(0, 0, 1), square=2.0, dent=None):
        P = [Vector(p[:3]) for p in path]
        mid, w = kit.spline(P, [p[3] for p in path], 8); _, h = kit.spline(P, [p[4] for p in path], 8)
        self.mid = np.array(mid); self.w, self.h = np.array(w), np.array(h)
        # Widths eased too: the kit's go in straight lines from one to the next
        k = np.array([.25, .5, .25])
        for _ in range(6):
            for x in (self.w, self.h): x[1:-1] = np.convolve(x, k, 'valid')
        run = np.r_[0, np.cumsum(np.linalg.norm(np.diff(self.mid, axis=0), axis=1))]
        self.long, self.t = run[-1], run / run[-1]
        self.marks = [self.t[i * 8] for i in range(len(path))]
        self.side, self.front, self.square, self.dent = np.array(side, float), np.array(front, float), square, dent

    def height(self, axis, v):
        """How far along it reaches a height (or another coordinate)."""
        c = self.mid[:, axis]
        return float(np.interp(v, c, self.t) if c[-1] > c[0] else np.interp(-v, -c, self.t))

    def at(self, t, a, lift=0.0):
        t = min(1.0, max(0.0, t))
        c = np.array([np.interp(t, self.t, self.mid[:, i]) for i in range(3)])
        w, h = np.interp(t, self.t, self.w), np.interp(t, self.t, self.h)
        e = .02
        d = np.array([np.interp(min(1, t + e), self.t, self.mid[:, i]) - np.interp(max(0, t - e), self.t, self.mid[:, i]) for i in range(3)])
        d /= np.linalg.norm(d) + 1e-12
        z = self.front - d * self.front.dot(d); z /= np.linalg.norm(z)
        x = np.cross(d, z); x *= 1 if x.dot(self.side) > 0 else -1
        s, k = math.sin(math.radians(a)), math.cos(math.radians(a))
        n = 2 / self.square
        s, k = math.copysign(abs(s) ** n, s), math.copysign(abs(k) ** n, k)
        far = lift + (self.dent(t, a) if self.dent else 0)
        out = x * s / max(w, 1e-4) + z * k / max(h, 1e-4); out /= np.linalg.norm(out) + 1e-12
        return Vector(c + x * (s * w) + z * (k * h) + out * far)

    def frame(self, t, a, lift=0.0):
        """A spot, how it moves with t and with a, and the way out."""
        p = self.at(t, a, lift)
        dt = (self.at(t + .004, a, lift) - self.at(t - .004, a, lift)) / .008
        da = (self.at(t, a + 2, lift) - self.at(t, a - 2, lift)) / 4
        n = dt.cross(da).normalized()
        if n.dot(self.at(t, a, lift + .01) - p) < 0: n = -n
        return p, dt, da, n


class Ninja(Model):
    def __init__(self):
        super().__init__('Ninja', 21)
        self.tinted = []

    def put(self, part, pts, fs, uv, col, finish, tint, smooth=True):
        self.part = part
        self.raw(pts, fs, uv, 'Ninja', col, smooth, finish)
        self.tinted += [(part, tint)] * len(fs)

    def grid(self, part, rows, out, col, finish, tint=0.0, ring=False):
        """Rows of spots (Unity's axes) with cloth between them. out: a way, for each spot, that it should face."""
        n, m = len(rows), len(rows[0])
        P = np.array([[tuple(p) for p in r] for r in rows]); O = np.array([[tuple(o) for o in r] for r in out])
        u = np.zeros((n, m + 1)); v = np.zeros((n, m + 1))
        for i in range(n):
            for j in range(1, m + 1): u[i, j] = u[i, j - 1] + np.linalg.norm(P[i, j % m] - P[i, j - 1])
        for i in range(1, n): v[i, :] = v[i - 1, :] + np.mean(np.linalg.norm(P[i] - P[i - 1], axis=1))
        u[:] = u.mean(axis=0) if n > 1 else u
        pts = [U(*P[i, j]) for i in range(n) for j in range(m)]
        fs, uv = [], []
        for i in range(n - 1):
            for j in range(m if ring else m - 1):
                k = (j + 1) % m
                f = [i * m + j, i * m + k, (i + 1) * m + k, (i + 1) * m + j]
                c = [(u[i, j], v[i, j]), (u[i, j + 1], v[i, j]), (u[i, j + 1], v[i + 1, j]), (u[i, j], v[i + 1, j])]
                o = U(*(O[i, j] + O[i + 1, k]))
                if ((pts[f[2]] - pts[f[0]]).cross(pts[f[3]] - pts[f[1]])).dot(o) < 0: f.reverse(); c.reverse()
                fs.append(f); uv += [(x / .2, y / .2) for x, y in c]
        self.put(part, pts, fs, uv, col, finish, tint)

    def cover(self, part, on, ts, a0, a1, m, col, finish, lift=0.0, tint=0.0):
        """Cloth over part of a surface. ts: the rows; a0, a1: from which angle to which, numbers or by row (t); lift: also by (t, how far across)."""
        f = lambda v, t: v(t) if callable(v) else v
        ring = not callable(a0) and not callable(a1) and abs(a1 - a0) >= 360
        rows, out = [], []
        for t in ts:
            r, o = [], []
            for j in range(m):
                k = j / (m if ring else m - 1); a = f(a0, t) + (f(a1, t) - f(a0, t)) * k
                l = lift(t, k) if callable(lift) else lift
                r.append(on.at(t, a, l)); o.append(on.at(t, a, l + .01) - r[-1])
            rows.append(r); out.append(o)
        self.grid(part, rows, out, col, finish, tint, ring)

    def cap(self, part, on, t, col, finish, lift=0.0, m=24, tint=0.0):
        """Closes an end."""
        ring = [on.at(t, j * 360 / m, lift) for j in range(m)]; mid = sum(ring, Vector()) / m
        way = (mid - on.at(.5, 0)).normalized() if t in (0, 1) else Vector((0, 1, 0))
        self.grid(part, [ring, [mid] * m], [[way] * m] * 2, col, finish, tint, True)

    def band(self, part, on, path, wide, thick, col, finish, tint=0.0, steps=4, ends=True, ring=False, soft=.3):
        """A flat strip on a surface, along spots (t, a, lift). ring: it goes all the way round and meets itself."""
        p = [Vector((q[0] * on.long * 100, q[1] * .15, (q[2] if len(q) > 2 else 0) * 100)) for q in path]
        w = [wide] * len(p) if isinstance(wide, (int, float)) else list(wide)
        if len(p) > 2 or steps > 1: p, w = kit.spline(p, w, steps)
        c = [(q.x / on.long / 100, q.y / .15, q.z / 100) for q in p]
        rows, out = [], []
        for i, (t, a, l) in enumerate(c):
            t0, a0, l0 = c[max(0, i - 1)]; t1, a1, l1 = c[min(len(c) - 1, i + 1)]
            if ring and i in (0, len(c) - 1): (t0, a0, l0), (t1, a1, l1) = (c[-2][0], c[-2][1] - 360 if c[-2][1] > a and i == 0 else c[-2][1], 0), (c[1][0], c[1][1] + (360 if i else 0), 0)
            q, dt, da, n = on.frame(t, a, l)
            along = (dt * (t1 - t0) + da * (a1 - a0)).normalized(); across = n.cross(along)
            # What goes across, in steps of t and a
            tt, aa, ta = dt.dot(dt), da.dot(da), dt.dot(da); x, y = across.dot(dt), across.dot(da); k = tt * aa - ta * ta
            st, sa = (x * aa - y * ta) / k, (y * tt - x * ta) / k
            r, o = [], []
            tip = 1.0 if not ends or 0 < i < len(c) - 1 else .97
            for s, h in ((-1, -.004), (-1, thick * (1 - soft)), (-.8, thick), (0, thick * 1.12), (.8, thick), (1, thick * (1 - soft)), (1, -.004)):
                e = s * w[i] / 2 * tip
                r.append(on.at(t + st * e, a + sa * e, l + h)); o.append(n * .6 + across * s if abs(s) == 1 else n)
            rows.append(r); out.append(o)
        self.grid(part, rows, out, col, finish, tint)
        if ends and not ring:
            for r, o, c_ in ((rows[0], rows[1], 0), (rows[-1], rows[-2], 1)):
                way = (r[3] - o[3]).normalized()
                self.grid(part, [r[:4], [r[6], r[5], r[4], r[3]]], [[way] * 4] * 2, col, finish, tint)

    def loop(self, part, on, t, wide, thick, col, finish, tint=0.0, lift=0.0, wave=0.0, m=11, turn=0.0):
        """A band all the way round. wave: how far one side of it lies further along."""
        self.band(part, on, [(t + wave * math.cos(math.radians(i * 360 / m)) / on.long, i * 360 / m + turn, lift(polar(i * 360 / m + turn)) if callable(lift) else lift) for i in range(m + 1)], wide, thick, col, finish, tint, 1 if m > 12 else 2, False, True)

    def wrap(self, part, spots, r, col, finish, tint=0.0, seg=8, flat=1.0, steps=3, up=None, crease=0.0, closed=False):
        """A cord or a roll of cloth through spots. r: a number or one for each; flat: how thick it is for its width, along `up`."""
        P = [Vector(p) for p in spots]; R = [r] * len(P) if isinstance(r, (int, float)) else list(r)
        if closed: P, R = [P[-1]] + P + P[:2], [R[-1]] + R + R[:2]
        if steps > 1: P, R = kit.spline(P, R, steps)
        if closed: P, R = P[steps:-steps], R[steps:-steps]
        rows, out = [], []
        z = None
        for i, p in enumerate(P):
            d = (P[min(i + 1, len(P) - 1)] - P[max(0, i - 1)]).normalized()
            if closed and i in (0, len(P) - 1): d = (P[1] - P[-2]).normalized()
            z = Vector(up) if up is not None else (z if z is not None else d.orthogonal())
            z = (z - d * z.dot(d)).normalized(); x = d.cross(z)
            ring = []
            for j in range(seg):
                a = 2 * math.pi * j / seg; k = 1 + crease * math.sin(a * 3 + i * .9) + crease * .6 * math.sin(a * 2 - i * .5)
                ring.append(p + (x * math.cos(a) + z * math.sin(a) * flat) * (R[i] * k))
            rows.append(ring); out.append([q - p for q in ring])
        self.grid(part, rows, out, col, finish, tint, True)
        if not closed:
            for r_, way in ((rows[0], P[0] - P[1]), (rows[-1], P[-1] - P[-2])):
                self.grid(part, [r_, [sum(r_, Vector()) / seg] * seg], [[way] * seg] * 2, col, finish, tint, True)

    def ball(self, part, c, r, col, finish, tint=0.0, seg=10):
        r = r if isinstance(r, tuple) else (r, r, r)
        rows, out = [], []
        for i in range(seg // 2 + 1):
            b = math.pi * i / (seg // 2)
            o = [Vector((math.sin(b) * math.cos(2 * math.pi * j / seg), math.cos(b), math.sin(b) * math.sin(2 * math.pi * j / seg))) for j in range(seg)]
            rows.append([Vector(c) + Vector((q.x * r[0], q.y * r[1], q.z * r[2])) for q in o]); out.append(o)
        self.grid(part, rows, out, col, finish, tint, True)

    def rig(self, meshes):
        """Gives every corner its bones, and makes one mesh of it all."""
        order = {}
        for part, t in self.tinted: order.setdefault(part, []).append(t)
        for ob in meshes:
            part = ob.name.split('_')[0]; me = ob.data
            one, two = me.uv_layers.new(name='Bones'), me.uv_layers.new(name='Weights')
            w = [follow(part, Vector((-v.co.x, v.co.z, -v.co.y))) for v in me.vertices]
            for f in me.polygons:
                for l in f.loop_indices:
                    a, b, k = w[me.loops[l].vertex_index]
                    one.data[l].uv = (a, b); two.data[l].uv = (k, order[part][f.index])
        bpy.ops.object.select_all(action='DESELECT')
        for ob in meshes: ob.select_set(True)
        bpy.context.view_layer.objects.active = meshes[0]
        bpy.ops.object.join()
        meshes[0].name = 'Body_Ninja'
        del meshes[1:]
        self.shrink(meshes[0])

    def shrink(self, ob):
        """Puts a skin of few triangles round it, and paints that with what lies under every dot."""
        me = ob.data
        one, two = me.uv_layers['Bones'].data, me.uv_layers['Weights'].data
        cols = np.empty(len(me.loops) * 4, np.float32); me.color_attributes['Col'].data.foreach_get('color_srgb', cols); cols = cols.reshape(-1, 4)
        moves, spots = {}, KDTree(len(me.vertices))
        for l in me.loops: moves[l.vertex_index] = (*one[l.index].uv, two[l.index].uv[0])
        for v in me.vertices: spots.insert(v.co, v.index)
        spots.balance()
        paint = [(*cols[list(f.loop_indices)][:, :3].mean(0), np.mean([two[i].uv[1] for i in f.loop_indices])) for f in me.polygons]
        tree = BVHTree.FromPolygons([v.co for v in me.vertices], [list(f.vertices) for f in me.polygons])

        def reduced(o, *how):
            for kind, sets in how:
                m = o.modifiers.new(kind, kind)
                for k, v in sets.items(): setattr(m, k, v)
            bpy.context.view_layer.update()
            deps = bpy.context.evaluated_depsgraph_get()
            got = bpy.data.meshes.new_from_object(o.evaluated_get(deps))
            o.modifiers.clear()
            return got
        # One skin first: of many loose parts each would keep a few corners
        skin = reduced(ob, ('REMESH', dict(mode='VOXEL', voxel_size=.011)), ('DECIMATE', dict(ratio=.5)))
        half = bpy.data.objects.new('half', skin); bpy.context.scene.collection.objects.link(half)
        few = reduced(half, ('DECIMATE', dict(ratio=TRIANGLES / sum(len(f.vertices) - 2 for f in skin.polygons), use_collapse_triangulate=True)))
        bpy.data.objects.remove(half)
        few.calc_loop_triangles()
        P = [v.co.copy() for v in few.vertices]; T = [tuple(t.vertices) for t in few.loop_triangles]
        across = WIDE // CELL; high = -(-((len(T) + 1) // 2) // across) * CELL
        img = np.zeros((high, WIDE, 4), np.float32); uv = np.zeros((len(T), 3, 2)); e = CELL - 1
        for i, t in enumerate(T):
            a, b, c = (P[k] for k in t)
            x0, y0, up = i // 2 % across * CELL, i // 2 // across * CELL, i % 2
            uv[i] = np.array(((e + .98, e + .98), (1.98, e + .98), (e + .98, 1.98)) if up else ((.02, .02), (e - 1, .02), (.02, e - 1))) + (x0, y0)
            for y in range(CELL):
                for x in range(CELL):
                    if (x + y <= e) == bool(up): continue
                    u, w = ((e - x) / (e - 1), (e - y) / (e - 1)) if up else (x / (e - 1), y / (e - 1))
                    g = max(1, u + w)
                    img[y0 + y, x0 + x] = paint[tree.find_nearest(a + (b - a) * (u / g) + (c - a) * (w / g))[2]]
        # Lighter than it was picked: those colours were for steel and cloth that shine. Few of them, and either dyed or not.
        rgb8 = (np.clip(img[..., :3] * GAIN, 0, 1) * 255 + .5).astype(np.uint8)
        dyed = img[..., 3] > .4
        grey = np.clip(img[..., :3].mean(-1) / .37 * .5, 0, 1)  # under the player's colour only its folds count
        rgb8[dyed] = (grey[dyed][:, None] * 255).astype(np.uint8)
        rgb8 = np.asarray(Image.fromarray(rgb8).quantize(48, dither=Image.Dither.NONE).convert('RGB'))
        Image.fromarray(np.dstack([rgb8, np.where(dyed, 255, 0).astype(np.uint8)])[::-1]).save(os.path.join(OUT, 'Skin.png'), optimize=True)
        new = bpy.data.meshes.new('Body_Ninja')
        new.from_pydata(P, [], T); new.shade_smooth()
        for n in ('UVMap', 'Bones', 'Weights'): new.uv_layers.new(name=n)
        lays = list(new.uv_layers)
        for f in new.polygons:
            for k, l in enumerate(f.loop_indices):
                x, y, w = moves[spots.find(P[new.loops[l].vertex_index])[1]]
                lays[0].data[l].uv = (uv[f.index][k][0] / WIDE, uv[f.index][k][1] / high); lays[1].data[l].uv = (x, y); lays[2].data[l].uv = (w, 0)
        new.materials.append(kit.material('Ninja'))
        ob.data = new
        self.faces = lambda: len(T)


def steps(a, b, n): return [a + (b - a) * i / (n - 1) for i in range(n)]


def folds(seed, *waves):
    """Creases in cloth. waves: (how deep, how many along it, how many round it, from t, upto t); sharp at the top and wide in between."""
    r = np.random.default_rng(seed); ph = r.uniform(0, 6.28, (len(waves), 3))

    def f(t, a):
        a = math.radians(a); d = 0.0
        for (deep, along, round_, t0, t1), (p, q, s) in zip(waves, ph):
            on = min(1.0, max(0.0, (t - t0) / .08)) * min(1.0, max(0.0, (t1 - t) / .08))
            if on <= 0: continue
            v = math.sin(t * along * 6.283 + round_ * a + p + .9 * math.sin(a + q) + .5 * math.sin(2 * a + s))
            d += deep * on * ((1 - abs(v)) ** 1.5 * 1.7 - .7)
        return d
    return f


# ---------------------------------------------------------------- the trunk

TRUNK = [(0, .95, 0, .138, .104), (0, 1.03, .002, .13, .097), (0, 1.12, .003, .138, .103), (0, 1.22, .005, .16, .117), (0, 1.31, .004, .176, .122), (0, 1.385, -.004, .172, .104), (0, 1.43, -.012, .125, .082), (0, 1.465, -.012, .078, .068), (0, 1.5, -.004, .06, .06)]


def body(m):
    crease = folds(3, (.0045, 3.2, 1, .12, .62), (.003, 1.0, 3, .3, .8), (.002, 6.0, 1, .1, .4))
    on = Round(TRUNK, square=2.3, dent=lambda t, a: crease(t, a) + .004 * bump(polar(a), 0, 40) * bump(t, .62, .12) - .006 * bump(abs(polar(a)), 180, 14) * bump(t, .55, .3))
    H = lambda y: on.height(1, y)
    # What it wears underneath, in the neck
    plain = Round(TRUNK, square=2.3)
    m.cover('Torso', plain, steps(H(1.2), 1, 12), -100, 100, 15, INK, SOFT, -.004)
    m.cap('Torso', plain, 1, INK, SOFT, -.004)
    # The jacket is one piece of cloth: from the edge under its left side, round the back, to the edge that lies on top
    top, low = H(1.452), H(.985)
    k = lambda t: ramp(top, H(1.1), t) * .55 + .45 * min(1, max(0, (top - t) / (top - low)))
    under, upper = lambda t: 62 - 128 * k(t), lambda t: 298 + 128 * k(t)
    m.cover('Torso', on, steps(low, top, 25), under, upper, 52, CLOTH, SOFT, lambda t, x: .002 + .007 * x)
    m.cap('Torso', on, low, DIM, SOFT, 0, 24)
    # Its collar: up one edge, behind the neck, and down the other, with a line of colour along it
    def collar(out, wide, thick, col, tint, lift):
        q = [(t, upper(t) - 360 + out, .009 + lift) for t in steps(low, top, 9)][::-1]
        r = [(t, under(t) - out, .003 + lift) for t in steps(H(1.262), top, 7)][::-1]
        behind = [(H(1.463), -100, .012 + lift), (H(1.472), -140, .012 + lift), (H(1.474), -180, .012 + lift), (H(1.472), -220, .011 + lift), (H(1.463), -260, .009 + lift)]
        path = q[::-1] + behind + [(t, a - 360, l) for t, a, l in r]
        m.band('Torso', on, path, wide, thick, col, SOFT, tint, 2)
    collar(0, .036, .0055, DIM, 0, 0)
    collar(-3, .007, .002, CORD, .95, .0055)
    # The belt: a broad sash wound round three times, tied behind
    sash = Round([(0, .955, 0, .149, .115), (0, 1.0, .001, .144, .111), (0, 1.075, .003, .143, .109)], square=2.3)
    for y, tilt, l in ((.985, .006, .0), (1.012, -.007, .0025), (1.038, .004, .001)): m.loop('Torso', sash, sash.height(1, y), .031, .006, CORD, SOFT, .92, l, tilt, 12, 140)
    m.loop('Torso', sash, sash.height(1, 1.012), .0085, .0045, INK, SOFT, 0, .0095, -.002, 12)
    back = lambda x, y, l=.0: Vector((x, y, -.126 - l))
    m.wrap('Torso', [back(-.045, 1.02), back(-.03, 1.03, .012), back(0, 1.015, .02), back(.03, 1.0, .012), back(.045, 1.0)], [.012, .021, .024, .021, .012], CORD, SOFT, 1.0, 10, .62, 3, (0, 0, 1), .06)
    m.wrap('Torso', [back(.004, 1.045, -.004), back(.004, 1.03, .018), back(-.002, 1.005, .02), back(-.004, .985, -.002)], [.012, .016, .016, .012], CORD, SOFT, 1.0, 8, .5, 3, (0, 0, 1))
    for x, l, dx in ((-.018, .235, -.035), (.022, .175, .04)):
        m.wrap('Hem', [back(x * .4, 1.005, .01), back(x, .96, .034), back(x + dx * .4, .99 - l * .6, .058), back(x + dx, .985 - l, .056)], [.012, .02, .025, .03], CORD, SOFT, 1.0, 8, .2, 4, (0, 0, 1), .05)
    # Pouches, and a coil of thin rope on its right hip
    for a, w in ((36, .06), (-33, .05)):
        m.band('Torso', sash, [(sash.height(1, .985), a - w * 190, .008), (sash.height(1, .985), a + w * 190, .008)], .052, .026, HIDE, SHINE, 0, 4, soft=.35)
        m.band('Torso', sash, [(sash.height(1, 1.0), a - w * 200, .012), (sash.height(1, 1.0), a + w * 200, .012)], .028, .0255, '#3d2e23', SHINE, 0, 4, soft=.35)
        m.ball('Torso', sash.at(sash.height(1, .992), a, .042), .0048, STEEL, IRONISH, 0, 8)
    for i in range(4):
        c, r = Vector((.176 + .006 * (i % 2), .915 - .004 * i, -.028 + .006 * i)), (.026, .062)
        m.wrap('Hem', [c + Vector((.018 * abs(math.sin(q)) + .004 * math.sin(q * 2 + i), math.cos(q) * r[1], math.sin(q) * r[0] * 1.5)) for q in (j * math.pi / 5 for j in range(10))], .0062, STRAW, DULL, 0, 6, 1, 2, closed=True)
    # The skirt of the jacket: its left side over its right, like the rest
    hang = folds(8, (.007, .4, 5, -.2, 1.2), (.003, 1.0, 8, -.2, 1.2))
    skirt = Round([(0, 1.0, 0, .132, .099), (0, .96, 0, .145, .112), (0, .92, 0, .165, .13), (0, .85, 0, .186, .148), (0, .765, 0, .201, .165)], square=2.2, dent=lambda t, a: hang(t, a) * ramp(.1, .7, t))
    lo = lambda t: -24 + 14 * t; hi = lambda t: 384 - 14 * t
    m.cover('Hem', skirt, steps(0, 1, 9), lo, hi, 48, CLOTH, SOFT, lambda t, x: .008 * x)
    m.cover('Hem', skirt, steps(1, .15, 6), lo, hi, 36, INK, SOFT, lambda t, x: .008 * x - .005)
    m.band('Hem', skirt, [(.965, a, .008 * (a + 10) / 380) for a in steps(-10, 370, 26)], .02, .0035, DIM, SOFT, 0, 2)
    # Down its back, the moon
    crest(m, on, H(1.325), 180, .05)


def crest(m, on, t, a, r):
    """A crescent in the player's colour."""
    _, dt, da, _ = on.frame(t, a)
    spot = lambda x, y, l: on.at(t + y / dt.length, a + x / da.length, l)
    rows, out = [], []
    n = 22
    for i in range(n + 1):
        q = math.radians(-132 + 264 * i / n) + math.radians(215)
        o = Vector((math.cos(q) * r, math.sin(q) * r, 0)); c = Vector((math.cos(math.radians(35)), math.sin(math.radians(35)), 0)) * r * .42
        d = o - c; inner = c + d.normalized() * r * .82 if d.length > r * .82 else o * .995
        rows.append([spot(o.x, o.y, .004), spot(*(o * .97)[:2], .0115), spot(*o.lerp(inner, .5)[:2], .012), spot(*inner[:2], .0115), spot(*(inner * .99)[:2], .004)])
        out.append([Vector((0, 0, -1))] * 5)
    m.grid('Torso', rows, out, CORD, SOFT, .95)


# ---------------------------------------------------------------- the head

SKULL = [(0, 1.44, -.006, .06, .062), (0, 1.48, -.002, .06, .064), (0, 1.505, .01, .058, .078), (0, 1.535, .014, .067, .094), (0, 1.58, .009, .078, .1), (0, 1.62, .006, .083, .1025), (0, 1.66, .0, .085, .104), (0, 1.7, -.006, .078, .096), (0, 1.73, -.012, .061, .075), (0, 1.75, -.015, .036, .045), (0, 1.757, -.015, .012, .015)]


def head(m):
    def face(t, a):
        y, a = 1.44 + .317 * t, abs(polar(a))
        nose = .0215 * bump(a, 0, 7.5) * ramp(1.632, 1.592, y) * ramp(1.566, 1.584, y) + .006 * bump(a, 0, 8) * bump(y, 1.62, .02)
        eye_ = -.009 * bump(a, 20, 10) * bump(y, 1.619, .0115)
        return nose + eye_ + .0045 * bump(y, 1.636, .007) * bump(a, 16, 16) + .003 * bump(a, 34, 14) * bump(y, 1.59, .016)
    on = Round(SKULL, square=2.15, dent=face)
    H = lambda y: on.height(1, y)
    m.cover('Head', on, [H(y) for y in steps(1.588, 1.664, 15)], -72, 72, 37, SKIN, .2)
    for s in (-1, 1):
        # An eye, narrowed: its outer corner a little higher than the inner one, the lid straight across it
        c = on.at(H(1.619), s * 19.5, 0) + Vector((0, 0, -.0035)); n = Vector((s * .16, 0, 1)).normalized()
        m.ball('Head', c, (.0152, .0082, .0112), '#d3cfc6', .42, 0, 14)
        m.ball('Head', c + n * .0078 + Vector((-s * .0008, -.0002, 0)), (.0062, .0062, .0044), '#1a100a', .46, 0, 10)
        lid = lambda y, w, z: [c + Vector((s * x, y(x / .0172) + .0014 * x / .0172, z - .0052 * (x / .0172) ** 2)) for x in (-.0172, -.0115, -.004, .004, .0115, .0172)]
        upper, lower = lambda k: .0036 - .0042 * k * k if k < 0 else .0036 - .0022 * k * k, lambda k: -.0056 * (1 - k * k) - .0004
        m.wrap('Head', [q + Vector((0, .0022, 0)) for q in lid(upper, 0, .0102)], [.0024, .0036, .004, .0042, .004, .0024], '#94694f', .16, 0, 7, .85, 2)
        m.wrap('Head', lid(lower, 0, .0092), [.0016, .0022, .0024, .0024, .0022, .0016], '#9c7055', .16, 0, 6, .8, 2)
        m.wrap('Head', [q + Vector((0, -.0008, .0022)) for q in lid(upper, 0, .0102)], [.0008, .0015, .0018, .0018, .0018, .0009], '#0d0a09', SOFT, 0, 5, 1, 2)
        m.wrap('Head', [on.at(H(1.6295), s * 6.5, .0035), on.at(H(1.6345), s * 15, .005), on.at(H(1.6405), s * 27, .004), on.at(H(1.6385), s * 38, .001)], [.003, .0046, .0038, .0012], '#120d0b', SOFT, 0, 6, .7, 2)
    # The mask over nose and mouth, drawn tight, up to under the eyes
    pull = folds(21, (.0026, 3.0, 2, .1, .5))
    mask = Round(SKULL, square=2.15, dent=lambda t, a: face(t, a) * .92 + pull(t, a) * ramp(10, 40, abs(polar(a))) + .0035 * bump(polar(a), 0, 26) * bump(t, H(1.55), .05))
    edge = lambda a: 1.6015 + .008 * bump(polar(a), 0, 9) + .012 * ramp(34, 70, abs(polar(a)))
    rows, out = [], []
    for i in range(15):
        r = [(H(1.45 + (edge(a) - 1.45) * i / 14), a) for a in steps(-86, 86, 41)]
        rows.append([mask.at(t, a, .0055) for t, a in r]); out.append([mask.at(t, a, .02) - p for (t, a), p in zip(r, rows[-1])])
    m.grid('Head', rows, out, DIM, SOFT)
    m.band('Head', mask, [(H(edge(a) - .001), a, .0045) for a in steps(-84, 84, 29)], .0085, .0035, DIM, SOFT, 0, 1)
    # The hood: one cloth over the skull, open in front, loose at the back of the neck
    drape = folds(5, (.0045, 1.6, 2, -.1, .8), (.003, .5, 5, .3, 1.0), (.002, 3.0, 1, -.1, .5))
    hood = Round(SKULL, square=2.15, dent=lambda t, a: drape(t, a) * ramp(.99, .8, t) * ramp(24, 70, abs(polar(a))) + .012 * bump(abs(polar(a)), 180, 60) * bump(t, H(1.55), .22) + .0025 * bump(polar(a), 0, 5) * ramp(H(1.67), H(1.7), t) + .003 * bump(abs(polar(a)), 0, 60) * bump(t, H(1.665), .05))
    brow = 1.6475
    open_ = lambda y: 0 if y >= brow else 62 * (1 - (1 - min(1, (brow - y) / .03)) ** 2.4) ** .5 - 14 * ramp(1.59, 1.5, y)
    ys = steps(1.45, 1.6, 9)[:-1] + steps(1.6, brow - .008, 6) + [brow - .004, brow - .0015, brow]
    m.cover('Head', hood, [H(y) for y in ys], lambda t: open_(float(np.interp(t, hood.t, hood.mid[:, 1]))), lambda t: 360 - open_(float(np.interp(t, hood.t, hood.mid[:, 1]))), 41, CLOTH, SOFT, .0125)
    m.cover('Head', hood, [H(y) for y in steps(brow, 1.745, 9)] + [.985, .999], 0, 360, 40, CLOTH, SOFT, .0125)
    m.cap('Head', hood, .999, CLOTH, SOFT, .0125, 40)
    rim = [(y, open_(y)) for y in [1.47, 1.5, 1.54, 1.575, 1.6, 1.618, 1.63, 1.6385, 1.6445, 1.647]]
    m.wrap('Head', [hood.at(H(y), a, .011) for y, a in rim] + [hood.at(H(brow + .0005), 0, .0115)] + [hood.at(H(y), -a, .011) for y, a in rim[::-1]], .0052, CLOTH, SOFT, 0, 7, 1, 2)
    # The band round the brow, with a steel plate, tied behind
    tie = lambda a: H(1.68 - .013 * (1 - math.cos(math.radians(a))) / 2 - .006 * bump(abs(polar(a)), 180, 40))
    flat = Round(SKULL, square=2.15, dent=lambda t, a: .012 * bump(abs(polar(a)), 180, 60) * bump(t, H(1.55), .22))
    m.band('Head', flat, [(tie(a), a, .0125) for a in steps(0, 360, 25)], .031, .0055, CORD, SOFT, 1.0, 2, False, True)
    m.band('Head', flat, [(tie(a), a, .0165) for a in steps(-31, 31, 9)], .0255, .0045, STEEL, IRONISH + .06, 0, 2, soft=.5)
    for s in (-1, 1): m.ball('Head', flat.at(tie(26), s * 26, .0215), .0026, '#5b6068', IRONISH, 0, 8)
    crescent = [(tie(0) + math.sin(q) * .0075 / on.long, math.degrees(math.cos(q) * .0075 / .118), .0215) for q in (math.radians(v) for v in steps(70, 290, 9))]
    m.band('Head', flat, crescent, [.0008, .002, .003, .0036, .0038, .0036, .003, .002, .0008], .0012, '#3a3e46', IRONISH, 0, 1)
    b = flat.at(tie(180), 180, .02)
    m.wrap('Head', [b + Vector(q) for q in ((-.026, .004, .006), (-.012, .002, -.007), (.004, -.002, -.01), (.024, -.004, .004))], [.008, .0145, .0145, .008], CORD, SOFT, 1.0, 8, .75, 3, (0, 0, 1), .06)
    for x, l, dx in ((-.008, .15, -.03), (.01, .115, .028)):
        m.wrap('Head', [b + Vector(q) for q in ((x * .3, -.004, -.006), (x, -.03, -.024), (x + dx * .5, -.03 - l * .5, -.028), (x + dx, -.03 - l, -.018))], [.006, .0115, .0135, .017], CORD, SOFT, 1.0, 7, .18, 4, (0, 0, 1), .04)
    # A scarf wound twice round the neck; MoonNinja.cs lets its ends fly
    for y, r, thick, tilt, ph in ((1.45, (.11, .099), .0225, .014, 0.4), (1.488, (.092, .097), .0205, -.004, 2.0), (1.47, (.114, .108), .0185, .004, 4.1)):
        ring = [(Vector((math.sin(q) * r[0], y - tilt * math.cos(q) - .006 * math.sin(2 * q + ph) - .014 * bump(q, 2 * math.pi, .7), .004 + math.cos(q) * r[1])), thick * (1 + .16 * math.sin(3 * q + ph))) for q in (math.pi + 2 * math.pi * j / 18 for j in range(18))]  # from the back, where its seam doesn't show
        m.wrap('Head', [q[0] for q in ring], [q[1] for q in ring], CORD, SOFT, 1.0, 11, .82, 2, (0, 1, 0), .09, True)


# ---------------------------------------------------------------- arms and legs

def arm(m, s, side):
    part = 'Arm' + side
    d = Vector((s * S, -S, 0)); a = Vector((s * .175, 1.4, -.005)); out = (s * S, S, 0)
    at_ = lambda k, z=0.0: a + d * k + Vector((0, 0, z))
    P = lambda k, w, e=None, z=0.0: (*at_(k, z), w, w if e is None else e)
    # A sleeve: full at the shoulder, bunched over the elbow, drawn in at the guard
    crease = folds(30 + s, (.0055, 5.0, 1, .5, .97), (.004, 2.0, 2, .1, .6), (.003, 8.0, 1, .6, 1.0))
    line = [(s * .085, 1.405, -.006, .06, .07), P(-.03, .068, .075), P(.05, .066, .071), P(.14, .059, .063), P(.22, .058, .062), P(.29, .061, .062), P(.34, .058, .059, .004), P(.372, .046, .048, .005)]
    on = Round(line, out, dent=crease)
    m.cover(part, on, steps(0, 1, 30), 0, 360, 22, CLOTH, SOFT)
    m.cap(part, on, 1, CLOTH, SOFT, 0, 22)
    # The guard: leather over the back of the forearm and the hand, laced underneath, with steel splints
    fore = Round([P(.33, .043, .045, .003), P(.38, .043, .045, .005), P(.44, .039, .04, .008), P(.5, .032, .033, .01), P(.53, .031, .036, .011)], out)
    m.cover(part, fore, steps(0, 1, 12), 0, 360, 18, HIDE, SHINE)
    for x in (-46, -15, 16, 47): m.band(part, fore, [(.2, 90 + x, .0), (.5, 90 + x, .0), (.8, 90 + x, .0)], [.0155, .015, .0125], .0062, STEEL if abs(x) < 30 else '#7d8693', IRONISH, 0, 2, soft=.45)
    for t, w in ((.1, .017), (.88, .014)): m.loop(part, fore, t, w, .0055, CORD, SOFT, .92, .0)
    m.loop(part, fore, .5, .008, .0085, INK, DULL, 0, .0)
    # The hand, closed round something that lies along z; the back of it under leather
    w = Vector(JOINTS['wrist']); w.x *= s; o = Vector(out)
    f = lambda along, up_, z: w + d * along + o * up_ + Vector((0, 0, z))
    palm = Round([(*f(-.02, 0, 0), .026, .029), (*f(.01, .004, 0), .0245, .034), (*f(.04, .007, 0), .024, .041), (*f(.066, .007, 0), .0215, .043), (*f(.082, .003, 0), .013, .037)], out, square=2.6)
    m.cover(part, palm, steps(0, 1, 11), 0, 360, 16, HIDE, DULL); m.cap(part, palm, 1, HIDE, DULL, 0, 16)
    m.band(part, palm, [(.28, 90, 0), (.55, 90, 0), (.86, 90, 0)], [.036, .05, .054], .005, '#3f3026', SHINE, 0, 2)
    for i in range(4):
        z = .033 - i * .0212; l = 1 - .1 * abs(i - 1.2)
        q = [f(.066, .009, z), f(.066 + .026 * l, .006, z), f(.074 + .032 * l, -.014, z), f(.071 + .03 * l, -.032, z), f(.052, -.044 * l, z), f(.034, -.036, z)]
        m.wrap(part, q[:3], [.0118, .0122, .0116], HIDE, DULL, 0, 8, 1, 2)
        m.wrap(part, q[2:], [.0106, .0102, .0096, .0078], SKIN, .2, 0, 8, 1, 2)
    m.wrap(part, [f(.012, .002, .034), f(.036, -.016, .046), f(.058, -.036, .036)], [.0145, .0138, .0122], HIDE, DULL, 0, 8, 1, 2)
    m.wrap(part, [f(.058, -.036, .036), f(.069, -.048, .02), f(.071, -.051, .004)], [.0112, .0106, .0084], SKIN, .2, 0, 8, 1, 2)
    # Three plates over the shoulder, laced together
    sode = Round([P(-.055, .052, .062), P(-.02, .08, .088), P(.03, .0875, .092), P(.08, .086, .09), P(.13, .083, .087)], out, square=2.2)
    for i, (t, l) in enumerate(((.33, .0), (.56, .003), (.8, .006))):
        wide = 66 - 3 * i
        m.band('Sode' + side, sode, [(t - .02 * abs(math.cos(math.radians(q))), 90 + (q - 90), l) for q in steps(90 - wide, 90 + wide, 11)], .05, .0062, PLATE, .36, 0, 1, soft=.4)
        m.band('Sode' + side, sode, [(t + .095, 90 + q, l + .001) for q in steps(-wide + 2, wide - 2, 11)], .0055, .0072, CORD, SOFT, .92, 1)
        for q in (-44, -22, 0, 22, 44):
            if i < 2: m.band('Sode' + side, sode, [(t + .02, 90 + q, l + .005), (t + .14, 90 + q, l + .0065)], .0075, .0032, CORD, SOFT, .92, 2)
    m.cover('Sode' + side, sode, steps(.0, .3, 6), 90 - 74, 90 + 74, 15, HIDE, SHINE, .003)


def leg(m, s, side):
    part = 'Leg' + side; o = (s, 0, 0)
    # Wide trousers, gathered under the knee
    crease = folds(40 + s, (.0075, .7, 4, .12, .9), (.006, 5.0, 1, .72, 1.02), (.0035, 1.6, 2, .1, .9))
    line = [(s * .06, 1.0, 0, .062, .082), (s * .08, .9, 0, .078, .108), (s * .093, .79, .003, .09, .113), (s * .102, .68, .008, .098, .109), (s * .105, .58, .014, .1, .105), (s * .103, .5, .016, .097, .104), (s * .101, .445, .01, .086, .09), (s * .1, .412, .004, .06, .063)]
    on = Round(line, o, dent=crease)
    m.cover(part, on, steps(.0, 1, 34), 0, 360, 26, LEGS, SOFT); m.cap(part, on, 1, LEGS, SOFT, 0, 26)
    # Below it a long strip of cloth wound round the shin, over split-toed boots
    wound = lambda t, a: .0042 * (1 - ((t * 9.5 + (a % 360) / 360 * s) % 1)) - .001
    shin = Round([(s * .1, .445, .008, .054, .056), (s * .1, .36, -.006, .0565, .061), (s * .1, .28, -.013, .053, .058), (s * .1, .2, -.015, .0445, .049), (s * .1, .13, -.013, .0385, .043), (s * .1, .085, -.01, .0385, .044)], o, dent=wound)
    m.cover(part, shin, steps(0, 1, 46), 0, 360, 16, '#343848', SOFT)
    T = lambda y: shin.height(1, y)
    for x in (-34, 0, 34): m.band(part, shin, [(T(y), x, .0045) for y in (.375, .31, .24, .165)], [.0225, .023, .021, .0165], .0065, PLATE if x else '#3b414c', .36 if x else IRONISH - .12, 0, 2, soft=.45)
    for y, w in ((.408, .017), (.118, .014)): m.loop(part, shin, T(y), w, .0055, CORD, SOFT, .92, .002, .004)
    for y in (.345, .195): m.loop(part, shin, T(y), .0095, .0032, INK, DULL, 0, lambda a: .0105 * ramp(68, 50, abs(a)) + .0012, .0, 18)
    for a, l in ((96, .062), (108, .045)): m.wrap(part, [shin.at(T(.41), a, .004), shin.at(T(.4), a + 2, .013), shin.at(T(.41 - l), a + 6, .013)], [.004, .0062, .0085], CORD, SOFT, .92, 7, .3, 3, (s, 0, 0))
    m.ball(part, shin.at(T(.408), 100, .008), (.0085, .0095, .0085), CORD, SOFT, .92, 8)
    # Tabi: the big toe by itself. Under them straw, tied over the instep
    foot = Round([(s * .1, .048, -.07, .022, .018), (s * .1, .05, -.052, .035, .044), (s * .1, .058, -.015, .0385, .054), (s * .1, .054, .025, .04, .049), (s * .101, .042, .065, .0425, .036), (s * .103, .031, .1, .0445, .0255), (s * .103, .028, .118, .042, .022)], o, (0, 1, 0), 2.3)
    m.cover(part, foot, steps(0, 1, 16), 0, 360, 16, DIM, DULL); m.cap(part, foot, 0, DIM, DULL, 0, 16)
    toe = lambda x, w, l: m.wrap(part, [(s * (.103 + x), .028, .108), (s * (.103 + x), .0275, .128), (s * (.103 + x * 1.05), .025, .15 + l), (s * (.103 + x * 1.02), .021, .163 + l)], [w * .98, w, w * .86, w * .42], DIM, DULL, 0, 10, .021 / w, 3, (0, 1, 0))
    toe(-.0285, .0165, .004); toe(.0165, .0268, -.002)
    m.wrap(part, [(s * .1, .008, -.074), (s * .1, .008, -.05), (s * .1, .008, .0), (s * .102, .008, .07), (s * .104, .008, .125), (s * .104, .008, .165), (s * .104, .008, .172)], [.016, .034, .04, .046, .0475, .036, .018], STRAW, SOFT, 0, 12, .0078 / .044, 3, (0, 1, 0))
    for q in ([(s * .062, .014, .02), (s * .072, .052, .046), (s * .1, .083, .05), (s * .128, .055, .044), (s * .142, .014, .02)], [(s * .085, .046, .125), (s * .084, .068, .09), (s * .098, .083, .05)], [(s * .062, .014, -.02), (s * .062, .062, -.012), (s * .078, .098, .012), (s * .1, .108, .024), (s * .122, .098, .012), (s * .14, .062, -.012), (s * .139, .014, -.02)]):
        m.wrap(part, q, .0048, STRAW, DULL, 0, 6, 1, 3)


def NinjaModel():
    m = Ninja()
    body(m); head(m)
    for s, side in ((-1, 'L'), (1, 'R')): arm(m, s, side); leg(m, s, side)
    m.part = 'Body'
    # Folds and hollows, painted in
    for b in m.bins.values(): b['v'] = [(x, y, z + 50) for x, y, z in b['v']]
    m.shade_corners(.22, .35)
    for b in m.bins.values(): b['v'] = [(x, y, z - 50) for x, y, z in b['v']]
    return m


ALL = {'Ninja': NinjaModel}
