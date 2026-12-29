"""The two places they fight in: a bowl of sandstone on top of a mesa, and one of black glass between columns in a sea of lava. The bowls
are worn smooth: whatever is rough stands outside them.

    python3 export.py Canyon Volcano

How the floor bends and where its edge is open is read out of Sim/Ground.cs, so that what is seen is what is
there. All it is painted with is in RipPlace.shader; a vertex colour only says how open to the sky a spot is (r) what kind of
thing it is (g: 0 the floor, 0.2 rock, 0.4 far off, 0.6 the mountain, 0.8 far off and thin), and whether the edge is open there (b).
"""
import re
from base import *

SIM = os.path.join(HERE, '..', '..', 'Assets', 'Scripts', 'Scenarios', 'Ripcord', 'Sim', 'Ground.cs')
K = 0.7727  # everything but the floor was drawn a little larger: see Mockups/Ripcord
FLOOR, ROCK, FAR, CONE, THIN = 0.0, 0.2, 0.4, 0.6, 0.8


class Ground:
    """What Ground.cs says about one of them."""
    def __init__(self, name):
        s = open(SIM).read(); num = r'(-?[\d.]+)f?'; const = lambda k: float(re.search(rf'\b{k} = {num}', s).group(1)); self.edge, self.foot, self.bowl, self.bank = (const(k) for k in ('Edge', 'Foot', 'Bowl', 'Bank'))
        s = s[s.index(f'{name} = new Ground('):]; s = s[:s.index(');\n')]; many = lambda what, n: [tuple(map(float, m)) for m in re.findall(rf'new {what}\({", ".join([num] * n)}\)', s)]
        self.open, (self.ledge,) = many('Vector2', 2), many('Vector3', 3); self.hill, self.wide = map(float, re.search(rf'new Ground\({num}, {num},', s).groups()); self.below = float(re.search(rf'\), {num}$', s).group(1))

    def height(self, r): return self.bowl * r * r + self.bank * np.maximum(0, r - self.foot) ** 2 + self.hill * np.maximum(0, 1 - (r / self.wide) ** 2) ** 2

    def walled(self, a, soft=6.0):
        """0 where the edge is open that way (degrees), 1 where there's a cliff, or a number for each of many."""
        out = 1.0
        for mid, half in self.open: out = out * np.clip((np.abs((np.asarray(a) - mid + 180) % 360 - 180) - half) / soft + .5, 0, 1)
        return out


def front(a):
    """1 where the camera stands, 0 on the sides and at the back. Nothing high may stand there."""
    return np.clip((-np.sin(np.radians(a)) - .10) / .25, 0, 1)


def bump(x, seed, n=64):
    """Straight lines between random heights, -1 to 1: corners, not waves."""
    r = np.random.RandomState(seed).uniform(-1, 1, n + 1); r[-1] = r[0]; x = np.asarray(x, float) % n; i = np.minimum(x.astype(int), n - 1); return r[i] + (r[i + 1] - r[i]) * (x - i)


class Rock:
    """Things of stone. Whoever puts them there thinks as the game does: x to the right, y away from the camera, z up."""
    def __init__(self): self.v, self.f, self.kind, self.soft = [], [], [], []

    def add(self, v, f, kind, soft=False, at=(0, 0, 0)):
        n = len(self.v); self.v += [tuple(np.add(p, at)) for p in np.asarray(v, float)]; self.f += [tuple(int(i) + n for i in q) for q in f]; self.kind += [kind] * len(f); self.soft += [soft] * len(f)

    def polar(self, rows, a, kind, soft=False, at=(0, 0, 0), ground=False):
        """A surface from rows of (radius, height), each as long as a (degrees), all the way round. It is seen from outside if they go up, or, if it is ground, from above if they go out."""
        n = len(a); k = np.radians(a); one = np.ones(n); v = np.concatenate([np.stack([r * np.cos(k) * one, r * np.sin(k) * one, z * one], 1) for r, z in rows]); j = np.arange(len(rows) - 1)[:, None] * n; i = np.arange(n); on = (i + 1) % n
        self.add(v, np.stack([j + i, j + on, j + n + on, j + n + i], -1).reshape(-1, 4)[:, ::-1 if ground else 1], kind, soft, at)

    def boulder(self, at, size, seed, squash=(1, 1, 1), n=16, kind=ROCK):
        r = np.random.RandomState(seed); p = r.normal(size=(n, 3)); p /= np.linalg.norm(p, axis=1)[:, None]; p *= r.uniform(.86, 1.08, (n, 1)) * size * np.array(squash); bm = bmesh.new(); h = bmesh.ops.convex_hull(bm, input=[bm.verts.new(q) for q in p]); bmesh.ops.delete(bm, geom=[g for g in set(h['geom_interior'] + h['geom_unused']) if isinstance(g, bmesh.types.BMVert)], context='VERTS')
        bm.verts.index_update(); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); self.add([q.co for q in bm.verts], [[q.index for q in f.verts] for f in bm.faces], kind, False, at); bm.free()

    def pillar(self, at, r, high, seed, kind=ROCK, sides=7, taper=.75, steps=3, deep=1.2):
        """Ledges of rock on top of each other."""
        q = np.random.RandomState(seed); a = np.sort(q.uniform(0, 360, sides) * .35 + np.arange(sides) * 360 / sides); rows, z = [], -deep
        for i in range(steps):
            k = r * (1 - (1 - taper) * i / max(1, steps - 1)) * q.uniform(.95, 1.05); w = q.uniform(.90, 1.10, sides); top = high * (i + 1) / steps; rows += [(k * w * 1.05, np.full(sides, z)), (k * w, np.full(sides, top - .10 * min(1, high))), (k * w * .9, np.full(sides, top))]; z = top
        rows.append((np.full(sides, .01), np.full(sides, high + .02))); self.polar(rows, a, kind, False, at)

    def bowl(self, g, a):
        """The floor, fine enough to be round, and the rim that goes all round it: rolled over, and lower where the edge is open. Gives back the last ring: how far out, and how high."""
        w, z = g.walled(a), g.height(g.edge); self.polar([(r, g.height(r)) for r in (.001, *np.linspace(.25, g.edge, 46))] + [(g.edge + d, z + up * (.12 * w + .02) - down * (1 - w)) for d, up, down in ((.05, .55, 0), (.13, .92, 0), (.23, 1, .01), (.33, .92, .04), (.42, .55, .10), (.48, -.3, .20))], a, FLOOR, True, ground=True)
        return g.edge + .48, z - .3 * (.12 * w + .02) - .20 * (1 - w)

    def object(self, name, shade=True, clear=(), ground=None):
        """shade: work out how open to the sky every spot is. clear: kinds that are out in the open anyway."""
        me = bpy.data.meshes.new(name); me.from_pydata(self.v, [], self.f); me.validate(clean_customdata=False); v = np.array(self.v); kinds, soft = np.array(self.kind), np.array(self.soft); me.polygons.foreach_set('use_smooth', soft); me.update()
        n = np.zeros((len(v), 3)); corner = np.array([i for p in me.polygons for i in p.vertices]); of = np.array([i for i, p in enumerate(me.polygons) for _ in p.vertices]); flat = np.array([p.normal for p in me.polygons]); seen = np.ones(len(corner))
        if shade:
            tree = BVHTree.FromPolygons(self.v, self.f); r = np.random.RandomState(4).normal(size=(28, 3)); r /= np.linalg.norm(r, axis=1)[:, None]; r[:, 2] = np.abs(r[:, 2]); known = {}
            for c, (i, f) in enumerate(zip(corner, of)):
                if kinds[f] in clear: continue
                m = flat[f]; key = (i, *np.round(m, 1))
                if key not in known:
                    p = Vector(v[i] * .97 + np.mean(v[list(me.polygons[f].vertices)], 0) * .03 + m * .03); w = r @ m; w = np.clip(w, 0, None); known[key] = sum(k for d, k in zip(r, w) if k > 0 and tree.ray_cast(p, Vector(d), 9)[0] is None) / max(w.sum(), 1e-6)
                seen[c] = known[key]
        col = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER'); a = np.ones((len(corner), 4), np.float32); a[:, 0] = seen; a[:, 1] = kinds[of]; a[:, 2] = 0
        if ground: spots = v[corner]; a[:, 2] = np.where(kinds[of] == FLOOR, 1 - ground.walled(np.degrees(np.arctan2(spots[:, 1], spots[:, 0])), 1.5), 0)
        col.data.foreach_set('color_srgb', a.ravel()); me.uv_layers.new(name='UVMap')
        me.transform(kit.turn(0, 0, 180)); ob = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(ob); return ob  # on its way into Unity it turns round once more

    @property
    def triangles(self): return sum(len(f) - 2 for f in self.f)


def canyon(shade=True):
    """Walls in steps on both sides, and nothing at all at the ends."""
    g, m = Ground('canyon'), Rock(); a = np.arange(384) * 360 / 384; s = a / 360 * 64; w = g.walled(a); lx, lz, ly = g.ledge; stand, far = np.degrees(np.arctan2(ly, np.array((lx, -lx)))), math.hypot(lx, ly)
    near = np.max([np.clip((17 - np.abs((a - q + 180) % 360 - 180)) / 5, 0, 1) for q in stand], 0); out, low = m.bowl(g, a); z = g.height(g.edge); rim = out + .06 + K * (.42 * np.abs(bump(s, 1)) + .22 * np.abs(bump(s * 3, 2))) * (1 - .8 * near)
    r, top, rows = rim, z, [(out, low), (rim, low)]
    for i, (step, high) in enumerate(((3.4, 2.0), (3.6, 3.6), (5.0, 4.6), (12, 6.5))):
        up = top + high * K * (1 + .25 * bump(s * .5 + 9, 11 + i)) * (1 - front(a) * (.72 if i == 0 else 1)); up = up + (lz - up) * near if i == 0 else up; wall = r + K * (.18 + .10 * i); drop = z - 5.0 * (i + 1) ** 1.6; out = r + .27 + .8 * i; mix = lambda p, q: p * w + q * (1 - w)
        rows += [(mix(wall, out), mix(up - .17, drop)), (mix(wall + .17, out + .15), mix(up, drop - .3))]; r = wall + K * (step + 1.1 * bump(s * (1 + .4 * i) + 5, 21 + i) * (1 + .4 * i)); r = np.maximum(r, far + 1.0) * near + r * (1 - near) if i == 0 else r; top = up + .04 * (1 - near); rows.append((mix(r, out + .4), mix(top, drop - .8)))
    m.polar(rows, a, ROCK, ground=True)
    land = m.object('Ground_Rock', shade, ground=g)
    # the arch behind it, and mesas out to the horizon, further round than anybody ever looks
    m = Rock(); n = 26; t = np.linspace(0, math.pi, n); mid = K * np.stack([17 + 7.5 * np.cos(t), 25 + 3 * np.cos(t), -4 + 17 * np.sin(t) ** .8], 1); k = 9; ring = []
    for i in range(n):
        d = Vector(mid[min(i + 1, n - 1)] - mid[max(i - 1, 0)]).normalized(); side = Vector((0, 1, 0)); u = d.cross(side).normalized(); wide = K * (1.9 + 1.5 * abs(math.cos(t[i])) + .35 * bump(i * 1.7, 71)); ring += [tuple(Vector(mid[i]) + (side * math.cos(b) * 1.2 + u * math.sin(b)) * wide * (1 + .16 * bump(j * 3 + i * .5, 72))) for j in range(k) for b in [math.tau * j / k]]
    m.add(ring, [(i * k + j, (i + 1) * k + j, (i + 1) * k + (j + 1) % k, i * k + (j + 1) % k) for i in range(n - 1) for j in range(k)], FAR)
    for i, (x, y, r, h) in enumerate(((-30, 66, 8, 9), (-52, 100, 16, 19), (-20, 150, 13, 15), (24, 170, 20, 13), (62, 130, 17, 22), (-6, 330, 40, 16), (-130, 260, 40, 30), (130, 300, 50, 26), (-150, 110, 26, 24), (150, 120, 22, 30), (-210, 20, 34, 30), (220, 10, 40, 24), (-95, 40, 9, 14), (100, 30, 10, 17))):
        q = 22; b = np.arange(q) * 360 / q; c = 1 + .22 * bump(np.arange(q) * 1.0, 80 + i); m.polar([(K * r * 1.5 * c, np.full(q, -31.)), (K * r * 1.12 * c, np.full(q, K * h * .45)), (K * r * c, np.full(q, K * h * .55)), (K * r * .96 * c, np.full(q, K * h)), (np.full(q, .1), np.full(q, K * h + .1))], b, FAR, False, (K * x, K * y, 0))
    return land, m.object('Far_Rock', False)


def volcano(shade=True):
    """A bowl of glass, and round it columns: some have sunk, some stand up. Each is a cell round a point; the first of them lie so that they end where the bowl does."""
    from scipy.spatial import Voronoi
    g, m, rnd = Ground('volcano'), Rock(), np.random.RandomState(4); R = .757; a = np.arange(384) * 360 / 384; out, low = m.bowl(g, a); m.polar([(out, low), (out - .10, low - .5), (out - .55, low - 1.3), (out - .9, low - 3.6)], a, ROCK, True, ground=True)
    fixed = [(r * math.cos(b), r * math.sin(b)) for i in range(40) for b in [math.tau * i / 40] for r in (out - .62, out + .62)]
    loose = []
    for i in range(-24, 25):
        for j in range(-26, 27):
            p = (i * 1.5 * R, (j + (i % 2) * .5) * math.sqrt(3) * R)
            if math.hypot(*p) < 17.5 and min(math.dist(p, q) for q in fixed) > 1.02: loose.append(p)
    fixed, loose = np.array(fixed), np.array(loose)
    for _ in range(12):  # until they are all about as large
        both = np.concatenate([fixed, loose]); vor = Voronoi(both); mid = loose.copy()
        for i in range(len(loose)):
            c = vor.regions[vor.point_region[len(fixed) + i]]
            if -1 in c or math.hypot(*loose[i]) > 16: continue
            mid[i] = vor.vertices[c].mean(0)
        loose = loose + (mid - loose) * .8
    both = np.concatenate([fixed, loose]); vor = Voronoi(both); lx, lz, ly = g.ledge
    for i, (x, y) in enumerate(both):
        c = vor.regions[vor.point_region[i]]; r = math.hypot(x, y)
        if -1 in c or r > 15.2: continue
        if r < out: continue
        z = g.height(min(r, g.edge)) + rnd.uniform(-.018, .018); w = float(g.walled(math.degrees(math.atan2(y, x)), 8)); step = r + .5 * bump(math.atan2(y, x) / math.tau * 64, 5)
        near = float(front(math.degrees(math.atan2(y, x))))
        if w > .3: z += ((1.6 + rnd.uniform(-.05, .05) if step < 10.9 else 3.2 + rnd.uniform(0, 2.5)) * (1 - near) + rnd.uniform(.38, .5) * near) * min(1, w + .2)
        elif r > g.edge + 1.5 or rnd.rand() < .25: continue
        else: z -= rnd.uniform(.55, 1.9)
        if min(math.hypot(x - s * lx, y - ly) for s in (-1, 1)) < 1.35: z = lz + (0 if min(math.hypot(x - s * lx, y - ly) for s in (-1, 1)) < .9 else rnd.uniform(-.03, .0))
        p = vor.vertices[c]; q = p.mean(0); p = p[np.argsort(np.arctan2(p[:, 1] - q[1], p[:, 0] - q[0]))]; e = np.linalg.norm(p - np.roll(p, -1, 0), axis=1)
        p = p[e > .05] if (e > .05).sum() > 2 else p; s = len(p); wide = np.linalg.norm(p - q, axis=1).mean(); ring = lambda by, zz: [(*(q + (o - q) * (1 - by / wide)), zz) for o in p]; v = ring(.030, -2.6) + ring(.030, z - .075) + ring(.095, z)
        m.add(v, [f for k in range(s) for j in [(k + 1) % s] for f in ((k, j, s + j, s + k), (s + k, s + j, 2 * s + j, 2 * s + k))] + [tuple(range(2 * s, 3 * s))], ROCK)
    land = m.object('Ground_Rock', shade, ground=g); m = Rock()
    for i, (x, y, r, h) in enumerate(((-24, 24, 2.6, 8), (-19, 33, 2.0, 5), (27, 30, 3.0, 10), (21, 40, 2.0, 5.5), (-46, 60, 6, 17), (50, 66, 6, 18), (-30, 80, 4, 9), (34, 95, 5, 9), (-60, 22, 5, 15), (64, 18, 5, 13), (-90, 50, 9, 24), (95, 55, 9, 22), (-40, -4, 3, 7), (42, -6, 3, 8))): m.pillar((K * x, K * y, g.below), K * r, K * h, 90 + i, FAR, steps=4, taper=.35, deep=1)
    q = 40; b = np.arange(q) * 360 / q; k = K * (1 + .10 * bump(np.arange(q) * 1.6, 97)); m.polar([(125 * k, np.full(q, K * -2.)), (74 * k, np.full(q, K * 11.)), (40 * k, np.full(q, K * 26.)), (20 * k, K * (39. + 3 * bump(np.arange(q) * 2.0, 98))), (14 * k, np.full(q, K * 34.))], b, CONE, False, (K * 14, K * 420, 0))
    far = m.object('Far_Rock', False); m = Rock(); e = 760.; m.add([(-e, -e, g.below), (e, -e, g.below), (e, e, g.below), (-e, e, g.below)], [(0, 1, 2, 3)], FAR)
    return land, far, m.object('Sea_Lava', False)


PLACES = {'Canyon': canyon, 'Volcano': volcano}


if __name__ == '__main__':  # what Ground.cs says, to see whether it is still understood
    for n in ('canyon', 'volcano'): g = Ground(n); print(n, g.edge, g.foot, g.bowl, g.bank, g.hill, g.wide, g.open, g.ledge, g.below)
