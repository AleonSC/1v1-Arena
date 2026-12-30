"""Everybody on the platform, our own designs: heads and hair sculpted in sculpt.py, clothes cut in tailor.py, painted by paint.py
and stuffs.py. They stand on the skeleton of Model-Storage's Base Male and Base Female and borrow those two's hands, so
HushPerson.cs moves them.

Each comes out as Resources/Hush/<name>.fbx with two pictures in Resources/Hush/People. The model's first texture coordinate is
its place on the pictures; the second says which of a person's colours a face takes (SLOTS). The vertex colours are the shade that
falls on it from the rest of the body, and in their alpha how shiny it is (finish() in Masquerade/base.py).

python people.py [names]      SEE=1 also renders them into work/ (show.py)
"""
from base import *
from mathutils.bvhtree import BVHTree
import sculpt, tailor, paint, stuffs
from paint import smooth as step, line, noise, near
from tailor import v
from stuffs import Cloth, Flat

BASE = {'M': 'Custom Story Maker/Base Male', 'F': 'Custom Story Maker/Base Female'}
SLOTS = dict(none=0, coat=1, legs=2, hair=3, skin=4, extra=5)
WOOL, CLOTH, LEATHER, SKIN, SHINY, STEEL, HAIR, EYES, NYLON = finish(0.1), finish(0.18), finish(0.52), finish(0.36), finish(0.7), finish(0.75, True), finish(0.34), finish(0.82), finish(0.42)
FINE = {'crowd': dict(size=1024, head=2100, hair=900, hand=700, n=22, step=0.045, limb=10, ball=10, lid=8),
        'player': dict(size=2048, head=4200, hair=2000, hand=1800, n=30, step=0.028, limb=14, ball=14, lid=10)}
STRETCH = dict(head=2.1, eye=2.6, lid=1.8, hand=1.2)  # how much more of the picture than its size something gets
PEOPLE_OUT = os.path.join(OUT, 'People')


class Source:
    """One of the two bodies: its skeleton and its hands."""

    def __init__(self, who):
        with bpy.data.libraries.load(os.path.join(STORE, BASE[who], 'Source~', BASE[who].split('/')[-1] + '.blend')) as (src, dst): dst.objects = src.objects
        got = [o for o in dst.objects if o]
        for o in got: bpy.context.scene.collection.objects.link(o)
        bpy.context.view_layer.update()
        rig = [o for o in got if o.type == 'ARMATURE'][0]
        self.bones = {b.name: (np.array(rig.matrix_world @ b.head_local), np.array(rig.matrix_world @ b.tail_local), b.parent.name if b.parent else None) for b in rig.data.bones}
        self.names = list(self.bones)
        o = [o for o in got if o.type == 'MESH' and o.name.startswith('Hands')][0]
        me = o.data; w = o.matrix_world
        self.hand_v = np.array([w @ x.co for x in me.vertices]); self.hand_f = [list(p.vertices) for p in me.polygons]
        for o in got: bpy.data.objects.remove(o)


def lighter(vs, fs, faces, smoothing=2):
    """The same surface in fewer faces."""
    me = bpy.data.meshes.new('x'); me.from_pydata(np.asarray(vs).tolist(), [], [list(map(int, f)) for f in fs]); me.update()
    ob = kit.temp(me)
    if smoothing: s = ob.modifiers.new('s', 'SMOOTH'); s.factor, s.iterations = 0.5, smoothing
    n = sum(len(f) - 2 for f in fs)
    if n > faces: d = ob.modifiers.new('d', 'DECIMATE'); d.ratio, d.use_collapse_triangulate = faces / n, True
    me = kit.evaluated(ob)
    out = np.array([x.co for x in me.vertices]), [list(p.vertices) for p in me.polygons]
    bpy.data.meshes.remove(me)
    return out


class Figure:
    """A person, piece by piece: its shape, what it's painted as, which of the person's colours it takes and which bones move it."""

    def __init__(self, name, who, fine):
        self.name, self.female, self.fine = name, who == 'F', FINE[fine]
        self.src = Source(who)
        self.J = {n: a for n, (a, b, up) in self.src.bones.items()}
        self.pieces, self.painters = [], []
        self.k = 0.975 if self.female else 1.045  # the head's size
        self.lift = np.array([0, 0, self.J['Head'][2] - (0.010 if self.female else 0.013)])

    # ---------------------------------------------------------------- measures

    def z(self, h):
        """A height on the man, on this one."""
        if not self.female: return h
        return np.interp(h, [0, 0.08, 0.514, 0.93, 1.08, 1.245, 1.404, 1.48, 1.565, 2.0], [0, 0.075, 0.483, 0.874, 1.015, 1.170, 1.301, 1.372, 1.452, 1.860])

    def mine(self, p):
        """A spot on the head as sculpted, on this one."""
        return (np.asarray(p) - v(0, 0, 1.565)) * self.k + self.lift

    # ---------------------------------------------------------------- taking pieces in

    def paint(self, painter):
        if painter not in self.painters: self.painters.append(painter)
        return self.painters.index(painter)

    def add(self, vs, fs, painter, slot, shine, weights, area='', sharp=65, shade=True):
        """weights: a bone's name, or a function giving a row of bone weights for each corner."""
        vs = np.asarray(vs, float)
        tris = [[f[0], f[i], f[i + 1]] for f in fs for i in range(1, len(f) - 1)]
        if isinstance(weights, str):
            w = np.zeros((len(vs), len(self.src.names))); w[:, self.src.names.index(weights)] = 1
        else: w = weights(vs)
        self.pieces.append(dict(v=vs, t=np.array(tris), paint=self.paint(painter), slot=SLOTS[slot], shine=shine, w=w, area=area, sharp=sharp, shade=shade))

    def rows(self, p, **parts):
        w = np.zeros((len(p), len(self.src.names)))
        for name, k in parts.items(): w[:, self.src.names.index(name)] = k
        return w / np.maximum(w.sum(1, keepdims=True), 1e-9)

    # ---------------------------------------------------------------- which bones carry what

    def trunk_w(self, p):
        J = self.J; z = p[:, 2]; x = np.abs(p[:, 0])
        hips = 1 - step((z - J['Spine'][2] + 0.06) / 0.12); chest = step((z - J['Chest'][2] + 0.06) / 0.12); spine = np.clip(1 - hips - chest, 0, 1)
        sx, sz = J['UpperArmL'][0], J['UpperArmL'][2]
        arm = 0.55 * step((x - sx + 0.045) / 0.08) * step((z - sz + 0.13) / 0.08)
        low = step((J['ThighL'][2] + 0.09 - z) / 0.42)  # a skirt goes with the legs
        side = np.clip(p[:, 0] / 0.09 * 0.5 + 0.5, 0, 1); leg = 0.62 * low
        w = self.rows(p, Hips=hips * (1 - leg), Spine=spine, Chest=chest * (1 - arm), UpperArmL=arm * (p[:, 0] > 0), UpperArmR=arm * (p[:, 0] < 0),
                      ThighL=hips * leg * side, ThighR=hips * leg * (1 - side))
        return w

    def sleeve_w(self, side, along):
        L1 = np.linalg.norm(self.J['ForearmL'] - self.J['UpperArmL'])

        def f(p):
            chest = 1 - step((along + 0.02) / 0.09); fore = step((along - L1 + 0.045) / 0.09)
            w = np.zeros((len(p), len(self.src.names)))
            w[:, self.src.names.index('Chest')] = chest
            w[:, self.src.names.index('UpperArm' + side)] = (1 - chest) * (1 - fore)
            w[:, self.src.names.index('Forearm' + side)] = (1 - chest) * fore
            return w / w.sum(1, keepdims=True)
        return f

    def leg_w(self, side):
        J = self.J

        def f(p):
            z = p[:, 2]
            hips = step((z - J['ThighL'][2] + 0.04) / 0.09); calf = 1 - step((z - J['CalfL'][2] + 0.05) / 0.10)
            w = np.zeros((len(p), len(self.src.names)))
            w[:, self.src.names.index('Hips')] = hips
            w[:, self.src.names.index('Thigh' + side)] = (1 - hips) * (1 - calf)
            w[:, self.src.names.index('Calf' + side)] = (1 - hips) * calf
            return w / w.sum(1, keepdims=True)
        return f

    def neck_w(self, p):
        h, c = self.J['Head'][2], self.J['Neck'][2]
        head = step((p[:, 2] - h + 0.03) / 0.07); chest = step((c + 0.02 - p[:, 2]) / 0.05)
        return self.rows(p, Head=head, Neck=np.clip(1 - head - chest, 0, 1), Chest=chest)

    def hands_w(self, p):
        w = np.zeros((len(p), len(self.src.names)))
        for side in 'LR':
            a = self.J['Hand' + side]; d = v(0.7071 if side == 'L' else -0.7071, 0, -0.7071)
            on = (p[:, 0] > 0) == (side == 'L'); t = np.clip((p @ d - a @ d) / 0.03 + 0.6, 0, 1)
            w[on, self.src.names.index('Hand' + side)] = t[on]; w[on, self.src.names.index('Forearm' + side)] = 1 - t[on]
        return w

    # ---------------------------------------------------------------- the person

    def head(self, face=None, hair='short', iris=(0.30, 0.19, 0.10), stubble=0.0, age=0.0, rouge=0.0, grey=0.0, hat=None):
        """hat: the height (on the man) above which the hair is hidden under one."""
        face = {**(face or {}), **(dict(female=True) if self.female else {})}
        if self.female: face = {**dict(jaw=0.84, chin=0.80, nose=0.80, nostril=0.84, lips=1.10, brow=0.58, cheek=1.10, wide=0.97), **face}
        F = self.fine
        kw = dict(k=self.k, lift=self.lift, face=face, stubble=stubble, age=age, rouge=rouge)
        skin = stuffs.Skin(**kw); self.skin = skin
        vs, fs = lighter(*sculpt.head(face), F['head'], 3)
        self.add(self.mine(vs), fs, skin, 'skin', SKIN, self.neck_w, 'head')
        centres = [self.mine(sculpt.EYE), self.mine(sculpt.EYE * v(-1, 1, 1))]
        eye = stuffs.Eye(centres, sculpt.EYE_R * self.k, iris)
        lines = []
        for side in (1, -1):
            vs, fs = sculpt.sphere(sculpt.EYE * v(side, 1, 1), sculpt.EYE_R, F['ball'], F['ball'] * 2 // 3)
            self.add(self.mine(vs), fs, eye, 'none', EYES, 'Head', 'eye')
            for upper in (True, False):
                vs, fs, ln = sculpt.lid(side, upper, 1.46 if self.female else 1.20, F['lid'])
                lines.append(self.mine(ln))
                self.add(self.mine(vs), fs, None, 'skin', SKIN, 'Head', 'lid')
        lid = stuffs.Lid(lines, **kw); i = self.paint(lid)
        for p in self.pieces:
            if p['area'] == 'lid': p['paint'] = i
        vs, fs = sculpt.hair(hair, face)
        if hat is not None:  # nothing of it where the hat is
            keep = [f for f in fs if vs[f][:, 2].mean() < hat]
            fs = keep
            used = sorted({int(x) for f in fs for x in f}); new = {a: b for b, a in enumerate(used)}
            vs, fs = vs[used], [[new[int(x)] for x in f] for f in fs]
        vs, fs = lighter(vs, fs, F['hair'], 3)
        chest = self.J['Neck'][2]

        def hair_w(p):
            low = step((chest + 0.06 - p[:, 2]) / 0.10)
            return self.rows(p, Head=1 - low, Chest=low)
        self.add(self.mine(vs), fs, stuffs.Hair(grey, self.lift - v(0, 0, 1.565) * self.k, self.k), 'hair', HAIR, hair_w, 'head')

    def hands(self, curl=0.0):
        """Base Male's or Female's, with the fingers bent towards the palm by curl: 1 is a fist round a handle."""
        x = self.src.hand_v.copy(); k = 0.928 if self.female else 1.0
        if curl > 0:
            for side in (1, -1):
                a = self.J['HandL' if side == 1 else 'HandR']; d, n = v(0.7071 * side, 0, -0.7071), v(-0.7071 * side, 0, -0.7071)
                on = x[:, 0] * side > 0; q = x - a; t, h = q @ d, q @ n
                t0, r = 0.088 * k, 0.026 * k / curl
                far = on & (t > t0)
                ang = np.minimum((t[far] - t0) / r, 3.6); left = np.maximum(0, (t[far] - t0) - 3.6 * r)
                hi = h[far]; mid = r + 0.008
                tt = t0 + np.sin(ang) * (mid - hi) + np.cos(ang) * left; hh = mid - np.cos(ang) * (mid - hi) + np.sin(ang) * left
                x[far] += d * (tt - t[far])[:, None] + n * (hh - h[far])[:, None]
        vs, fs = lighter(x, self.src.hand_f, self.fine['hand'], 0)
        self.add(vs, fs, self.skin, 'skin', SKIN, self.hands_w, 'hand')

    # ---------------------------------------------------------------- the body's clothes

    def shape(self, rows, grow=0.0, hem=None, flare=1.0):
        """A man's profile (height, half width, front, back, middle) made this body's, let out by grow, and carried down to hem."""
        out = []
        base = rows[-1]
        rows = list(rows)
        if hem is not None and hem < base[0]:
            for z in np.linspace(base[0], hem, max(2, int((base[0] - hem) / 0.06) + 1))[1:]:
                d = base[0] - z
                rows.append((z, base[1] + flare * d * 0.13, base[2] + flare * d * 0.07, base[3] + flare * d * 0.09, base[4]))
        elif hem is not None:
            rows = [r for r in rows if r[0] > hem + 0.02] + [tuple(np.interp(hem, [r[0] for r in rows[::-1]], [r[i] for r in rows[::-1]]) for i in range(5))]
        for z, a, f, b, cy in rows:
            g = grow * (0.3 if z > 1.50 else 0.6 if z > 1.45 else 1.0)
            if self.female:
                a *= np.interp(z, [0.5, 0.95, 1.11, 1.30, 1.43, 1.55], [0.92, 0.97, 0.82, 0.83, 0.80, 0.80])
                f *= 0.90 + 0.02 * (z > 0.9 and z < 1.0); b *= 0.90
            out.append((float(self.z(z)), a + g, f + g, b + g, cy))
        return out

    def bust(self, x, y, z):
        if not self.female: return 0 * x
        h = self.z(1.30)
        return 0.022 * np.exp(-((np.abs(x) - 0.062) / 0.042) ** 2 - ((z - h) / 0.050) ** 2) * (y < 0)

    def trunk(self, painter, slot, shine, rows=None, grow=0.0, hem=None, flare=1.0, fold=None, weights=None, shoulders=True):
        """The torso, or a coat: kept, so that things can be laid on it."""
        rows = self.shape(rows or TRUNK, grow, hem, flare)
        fine = tailor.filled(rows, self.fine['step'])
        ripple = fold or (lambda x, y, z: 0 * x)

        def folds(x, y, z):
            waist = 0.0028 * np.sin(z * 170 + x * 26) * np.exp(-((z - self.z(1.13)) / 0.05) ** 2)
            hang = 0.006 * np.sin(np.arctan2(y, x) * 9 + 1) * step((self.z(0.95) - z) / 0.25) * flare
            return waist + hang + self.bust(x, y, z) + ripple(x, y, z)
        vs, fs = tailor.trunk(fine, self.fine['n'], 2.3, folds)
        self.add(vs, fs, painter, slot, shine, weights or self.trunk_w)
        self.worn = rows
        self.on = tailor.Surface([(vs, fs)])
        return vs, fs

    def turned(self, vs, fs, painter, slot, shine, weights):
        """The inside of an open edge, turned back in a little, so that a hem or a cuff has some thickness."""
        self.add(vs, fs, painter, slot, shine, weights, shade=False)

    def hem(self, painter, slot, shine):
        """The edge turned in under the last trunk."""
        z, a, f, b, cy = self.worn[-1]
        n = self.fine['n']
        rings = []
        for dz, t in ((0.001, 0.0), (0.0, -0.006), (0.035, -0.012)):
            x, y = tailor.outline(n, a + t, f + t, b + t)
            rings.append(np.stack([x, y + cy, np.full(n, z + dz)], 1))
        vs, fs = tailor.strung(rings)
        self.add(vs, [q[::-1] for q in fs], painter, slot, shine, self.trunk_w, shade=False)

    def arm(self, side):
        """The joints of an arm, and its length against the man's."""
        a, b, c = self.J['UpperArm' + side], self.J['Forearm' + side], self.J['Hand' + side]
        return [a, b, c], (np.linalg.norm(b - a) + np.linalg.norm(c - b)) / 0.515

    def sleeves(self, painter, slot, shine, grow=0.0, short=0.0, puff=0.0, cuff=True):
        """short: how far before the wrist they stop."""
        for side in 'LR':
            path, k = self.arm(side)
            path = [path[0] + v(0, 0, -0.010), path[1], path[2]]  # set into the shoulder, not on top of it
            thin = 0.86 if self.female else 1.0
            end = 0.497 - short
            radii = [(s, r) for s, r in SLEEVE if s < end - 0.02] + [(end, np.interp(end, [s for s, _ in SLEEVE], [r for _, r in SLEEVE]))]
            radii = [(s * k, r * thin + grow) for s, r in radii]
            L1 = np.linalg.norm(path[1] - path[0])

            def fold(s, th, L1=L1):
                elbow = 0.11 * np.sin((s - L1) * 210 + np.cos(th) * 1.4) * np.exp(-((s - L1) / 0.045) ** 2)
                pit = 0.06 * np.sin(s * 160 + th * 2) * np.exp(-((s - 0.05) / 0.035) ** 2)
                quilt = puff * (np.abs(np.sin(s * np.pi / 0.085)) - 0.45) / 0.05
                return elbow + pit + quilt + 0.025 * np.sin(s * 60 + th * 3 + 1)
            vs, fs, along = tailor.limb(path, radii, self.fine['limb'], self.fine['step'] * (0.75 if not puff else 0.55), 1.0, fold)
            self.add(vs, fs, painter, slot, shine, self.sleeve_w(side, along))
            if cuff:  # turned in
                vs2, fs2, along2 = tailor.limb(path, [(end * k - 0.03, radii[-1][1] - 0.006), (end * k, radii[-1][1])], self.fine['limb'], 0.03)
                self.add(vs2, [q[::-1] for q in fs2], painter, slot, shine, self.sleeve_w(side, along2), shade=False)

    def trousers(self, painter, slot, shine, grow=0.0, top=True, hem=0.068):
        J = self.J; thin = 0.93 if self.female else 1.0
        for side in 'LR':
            hip = J['Thigh' + side] + v(0, 0, 0.03); knee = J['Calf' + side]; ankle = J['Foot' + side] + v(0.004 if side == 'L' else -0.004, 0, 0)
            path = [hip, knee, ankle + v(0, 0, -0.04)]
            L1 = np.linalg.norm(knee - hip); total = L1 + np.linalg.norm(path[2] - knee)
            k = total / 0.945
            end = total - 0.04 - (hem - J['Foot' + side][2])
            radii = [(s * k, r * thin + grow) for s, r in LEG if s * k < end - 0.02]
            radii.append((end, radii[-1][1]))

            def fold(s, th, L1=L1, end=end):
                knee_ = 0.09 * np.sin((s - L1) * 200 + np.sin(th) * 2) * np.exp(-((s - L1) / 0.055) ** 2)
                foot = 0.11 * np.sin(s * 190 + np.cos(th * 2) * 1.5) * np.exp(-((s - end + 0.05) / 0.05) ** 2)
                return knee_ + foot + 0.02 * np.sin(s * 55 + th * 3)
            vs, fs, _ = tailor.limb(path, radii, self.fine['limb'], self.fine['step'], 1.0, fold, (True, False))
            self.add(vs, fs, painter, slot, shine, self.leg_w(side))
        if top:
            rows = [(1.075, 0.140, 0.096, 0.094, 0.006), (1.02, 0.150, 0.104, 0.104, 0.008), (0.95, 0.163, 0.108, 0.112, 0.008), (0.905, 0.156, 0.098, 0.108, 0.008), (0.865, 0.105, 0.060, 0.070, 0.006), (0.850, 0.03, 0.02, 0.02, 0.006)]
            fine = tailor.filled(self.shape(rows, grow), self.fine['step'])
            vs, fs = tailor.trunk(fine, self.fine['n'])
            self.add(vs, fs, painter, slot, shine, self.trunk_w_hips)

    def trunk_w_hips(self, p):
        J = self.J
        leg = step((J['ThighL'][2] - p[:, 2] + 0.01) / 0.09) * 0.8; side = np.clip(p[:, 0] / 0.05 * 0.5 + 0.5, 0, 1)
        return self.rows(p, Hips=1 - leg, ThighL=leg * side, ThighR=leg * (1 - side))

    def shoes(self, upper, sole, slot='none', shine=LEATHER, sole_slot='none', heel=0.0, thick=0.022):
        J = self.J
        for side in 'LR':
            (uv_, uf), (sv, sf) = tailor.shoe(J['Foot' + side][0], 0.92 if self.female else 1.0, thick, heel, self.fine['limb'] + 2)

            def w(p, side=side):
                up = step((p[:, 2] - 0.075) / 0.05) * 0.5
                return self.rows(p, **{'Foot' + side: 1 - up, 'Calf' + side: up})
            self.add(uv_, uf, upper, slot, shine, w, sharp=70)
            self.add(sv, sf, sole, sole_slot, finish(0.2), w, sharp=40)

    # ---------------------------------------------------------------- things on top

    def patch(self, painter, slot, shine, fn, across, down, off=0.004, back=False, rim=0.004, weights=None):
        """fn(u, v) -> (x, height on the man)."""
        vs, fs = self.on.patch(lambda u, w: (fn(u, w)[0], float(self.z(fn(u, w)[1]))), across, down, off, back, rim)
        self.add(vs, fs, painter, slot, shine, weights or self.trunk_w, sharp=40, shade=False)

    def studs(self, painter, spots, r=0.0095, off=0.006, shine=SHINY, slot='none'):
        for x, z in spots:
            vs, fs = self.on.stud(x, float(self.z(z)), r, off)
            self.add(vs, fs, painter, slot, shine, self.trunk_w, sharp=50, shade=False)

    def belt(self, painter, z, high, slot='none', shine=LEATHER, buckle=None, lift=0.002):
        vs, fs = tailor.band(self.worn, float(self.z(z)), high, 0.006, self.fine['n'], lift=lift)
        self.add(vs, fs, painter, slot, shine, self.trunk_w, sharp=40)
        if buckle:
            x, y = self.on.depth(0.0, float(self.z(z)))
            for dx, dz, sx, sz in ((0, 0.022, 0.052, 0.008), (0, -0.022, 0.052, 0.008), (0.023, 0, 0.008, 0.05), (-0.023, 0, 0.008, 0.05), (-0.004, 0, 0.034, 0.005)):
                vs, fs = tailor.box((x + dx, y - 0.011 - lift, float(self.z(z)) + dz), (sx, 0.006, sz), 0.002)
                self.add(vs, fs, buckle, 'none', STEEL, self.trunk_w, sharp=40, shade=False)

    def lapels(self, painter, slot, shine, low=1.15, wide=0.062, top=1.478, neck=0.045, notch=True, shirt=None, tie=None, off=0.009):
        """A jacket's front, open down to low: the shirt and tie in the V, and the two lapels folded back beside it."""
        opening = lambda z: neck * np.clip((z - low) / (top - low), 0, 1) ** 0.82
        if shirt is not None:
            self.patch(shirt, 'none', finish(0.22), lambda u, w: ((u - 0.5) * 2 * (opening(top - (top - low) * w) + 0.004), top + 0.012 - (top + 0.012 - low) * w), 6, 14, 0.0045, rim=0.0)
        if tie is not None:
            half = lambda w: 0.0105 + 0.0165 * step(w * 1.15) if w < 0.90 else (0.027 * (1 - (w - 0.9) / 0.1) + 0.002)
            self.patch(tie, 'none', finish(0.45), lambda u, w: ((u - 0.5) * 2 * half(w), 1.448 - (1.448 - (low - 0.03)) * w), 3, 18, 0.0095, rim=0.004)
            self.patch(tie, 'none', finish(0.45), lambda u, w: ((u - 0.5) * (0.034 - 0.012 * w), 1.470 - 0.030 * w), 2, 2, 0.0135, rim=0.006)
        for s in (-1, 1):
            def broad(w):
                if not notch: return wide * (0.25 + 0.75 * np.sin(np.pi * min(1, w * 0.9 + 0.05))) * (1 - w ** 4)
                base = wide * np.interp(w, [0, 0.12, 0.24, 0.285, 0.335, 0.60, 1.0], [0.42, 0.72, 0.84, 0.46, 1.0, 0.70, 0.02])
                return base
            def lapel(u, w, s=s):
                z = top - (top - low) * w
                inner = opening(z) + 0.001
                t = u if s > 0 else 1 - u
                return s * (inner + broad(w) * t), z
            self.patch(painter, slot, shine, lapel, 3, 22 if notch else 14, off, rim=0.005)

    def pockets(self, painter, slot, shine, z=0.98, x=0.095, wide=0.098, high=0.026, tilt=0.012):
        for s in (-1, 1):
            self.patch(painter, slot, shine, lambda u, w, s=s: (s * x + (u - 0.5) * wide, z + (0.5 - w) * high - s * (u - 0.5) * tilt), 5, 2, 0.006)

    def collar(self, painter, slot, shine, high=0.040, out=0.030, gap=0.55, point=0.0, r=0.058, z=1.503):
        thin = 0.9 if self.female else 1.0
        vs, fs = tailor.collar(0.012, float(self.z(z)), r * thin, high, out, gap, point, self.fine['n'] - 8)
        chest = lambda p: self.rows(p, Chest=1 - 0.4 * step((p[:, 2] - self.z(1.50)) / 0.03), Neck=0.4 * step((p[:, 2] - self.z(1.50)) / 0.03))
        self.add(vs, fs, painter, slot, shine, chest, sharp=50)

    def scarf(self, painter, slot='extra', tail=0.3, shine=WOOL, thick=0.024):
        k = 0.9 if self.female else 1.0
        for n, (z, w, t) in enumerate(((1.502, 0.078, thick), (1.534, 0.064, thick * 0.9))):
            a = np.linspace(0, 2 * np.pi, 25)
            pts = [(np.cos(q) * w * 1.08 * k, 0.010 + np.sin(q) * w * 1.04 * k, float(self.z(z + 0.016 * np.sin(q) + 0.005 * np.sin(q * 3 + n)))) for q in a]
            pts[-1] = pts[0]
            vs, fs = tailor.tube(pts, [t * k * (1 + 0.13 * np.sin(i * 2.1 + n)) for i in range(25)], 8)
            self.add(vs, fs, painter, slot, shine, 'Chest', sharp=60)
        for x, length, off in ((0.036, tail, 0.022), (-0.014, tail * 0.74, 0.016)):
            if length:
                self.patch(painter, slot, shine, lambda u, w, x=x, length=length: (x + (u - 0.5) * 0.072 * (0.8 + 0.2 * w) + 0.012 * w + 0.004 * np.sin(u * 9), 1.505 - length * w), 6, 12, off, rim=0.008)

    def strap(self, painter, slot, shine, front, back, low_front, low_back, top=1.46, wide=0.030, off=0.012):
        """Over a shoulder. front(h), back(h): how far to the side it is at a height, on the man."""
        on = self.on; top_ = float(self.z(top))

        def edge(side):
            pts = []
            for h in np.linspace(low_front, top, 9):
                x, y = on.depth(front(h) + side, float(self.z(h)))
                pts.append((x, y - off, float(self.z(h))))
            y1 = pts[-1][1] + off; y2 = on.depth(back(top) + side, top_, True)[1]
            for k in np.linspace(0, 1, 8)[1:-1]:
                x = front(top) + (back(top) - front(top)) * k + side; y = y1 + (y2 - y1) * k
                z = on.top(x, y)
                pts.append((x, y, max(top_, z if z is not None else top_) + off))
            for h in np.linspace(top, low_back, 9):
                x, y = on.depth(back(h) + side, float(self.z(h)), True)
                pts.append((x, y + off, float(self.z(h))))
            return np.array(pts)
        a, b = edge(-wide / 2), edge(wide / 2)
        n = len(a); vs = np.concatenate([a, b]); fs = []
        for i in range(n - 1):
            q = [i, i + 1, n + i + 1, n + i]
            p = vs[q]; mid = p.mean(0)
            out = v(0, mid[1] - 0.008, max(0.0, mid[2] - float(self.z(1.38))) * 2.5)
            if np.cross(p - mid, np.roll(p, -1, 0) - mid).sum(0) @ out < 0: q = q[::-1]
            fs.append(q)
        self.add(vs, fs, painter, slot, shine, self.trunk_w, sharp=50, shade=False)

    def lathe(self, painter, slot, shine, profile, at, tilt=0.0, lean=0.0, bone='Head', sharp=45, n=None):
        vs, fs = tailor.lathe(profile, self.mine(at), n or self.fine['n'] - 6, tilt, lean)
        self.add(vs, fs, painter, slot, shine, bone, sharp=sharp)

    def block(self, painter, slot, shine, at, size, bone, bevel=0.01, sharp=40):
        vs, fs = tailor.box(at, size, bevel)
        self.add(vs, fs, painter, slot, shine, bone, sharp=sharp)

    def cord(self, painter, slot, shine, points, r, bone, n=6):
        vs, fs = tailor.tube(points, [r] * len(points), n)
        self.add(vs, fs, painter, slot, shine, bone)

    def glasses(self):
        frame = Flat((0.09, 0.08, 0.08), rough=0.06)
        for s in (-1, 1):
            a = np.linspace(0, 2 * np.pi, 17)
            pts = [self.mine((s * 0.033 + np.cos(q) * 0.0235, -0.1005 + 0.004 * np.cos(q) ** 2, 1.688 + np.sin(q) * 0.0165)) for q in a]
            pts[-1] = pts[0]
            self.cord(frame, 'none', SHINY, pts, 0.0017, 'Head', 4)
            self.cord(frame, 'none', SHINY, [self.mine(q) for q in ((s * 0.056, -0.096, 1.694), (s * 0.076, -0.060, 1.696), (s * 0.083, 0.004, 1.694), (s * 0.082, 0.028, 1.676))], 0.0018, 'Head', 4)
        self.cord(frame, 'none', SHINY, [self.mine(q) for q in ((-0.0095, -0.103, 1.694), (0, -0.106, 1.699), (0.0095, -0.103, 1.694))], 0.0016, 'Head', 4)

    def bag(self, painter, strap, slot='extra'):
        k = 0.9 if self.female else 1.0
        z = float(self.z(1.22))
        self.block(painter, slot, NYLON, (0, 0.175 * k, z), (0.27 * k, 0.13, 0.36 * k), 'Chest', 0.05, 60)
        self.block(painter, slot, NYLON, (0, 0.248 * k, z - 0.07), (0.21 * k, 0.05, 0.17 * k), 'Chest', 0.022, 60)
        self.block(Flat((0.08, 0.08, 0.09)), 'none', LEATHER, (0, 0.246 * k, z + 0.10), (0.20 * k, 0.012, 0.010), 'Chest', 0.004)
        for s in (-1, 1):
            self.strap(strap, slot, LEATHER, lambda h, s=s: s * (0.082 + 0.30 * max(0.0, 1.30 - h)), lambda h, s=s: s * 0.085, 1.12, 1.36)

    def satchel(self, painter, slot='extra'):
        k = 0.9 if self.female else 1.0
        x = 0.215 * k
        self.block(painter, slot, LEATHER, (x, 0.028, float(self.z(0.95))), (0.078, 0.26, 0.19), 'Hips', 0.026, 55)
        self.block(painter, slot, LEATHER, (x + 0.040, 0.028, float(self.z(0.986))), (0.016, 0.268, 0.12), 'Hips', 0.007)
        self.block(Flat((0.76, 0.62, 0.32), freq=500), 'none', STEEL, (x + 0.050, 0.028, float(self.z(0.945))), (0.008, 0.03, 0.028), 'Hips', 0.003)
        line_ = lambda h: -0.10 + 0.27 * (1.47 - h) / 0.42
        self.strap(painter, slot, LEATHER, line_, line_, 1.02, 1.02, top=1.45, wide=0.026)

    # ---------------------------------------------------------------- done

    def assemble(self):
        """All the pieces as one mesh: corners, triangles, and per triangle and corner what it needs."""
        base = 0; V, T, W, mat, slot, shine, area, normals = [], [], [], [], [], [], [], []
        for p in self.pieces:
            vs, t = p['v'], p['t']
            a, b, c = vs[t[:, 0]], vs[t[:, 1]], vs[t[:, 2]]
            fn = np.cross(b - a, c - a); size = np.linalg.norm(fn, axis=1, keepdims=True); unit = fn / np.maximum(size, 1e-12)
            around = [[] for _ in vs]
            for i, tri in enumerate(t):
                for x in tri: around[x].append(i)
            limit = math.cos(math.radians(p['sharp']))
            nor = np.zeros((len(t), 3, 3))
            for i, tri in enumerate(t):
                for k, x in enumerate(tri):
                    near_ = around[x]
                    n = (fn[near_] * ((unit[near_] @ unit[i]) > limit)[:, None]).sum(0)
                    nor[i, k] = n / max(np.linalg.norm(n), 1e-12)
            V.append(vs); T.append(t + base); W.append(p['w']); normals.append(nor)
            mat += [p['paint']] * len(t); slot += [p['slot']] * len(t); shine += [p['shine']] * len(t); area += [p['area']] * len(t)
            base += len(vs)
        return np.concatenate(V), np.concatenate(T), np.concatenate(W), np.array(mat), np.array(slot), np.array(shine), np.array(area), np.concatenate(normals)

    def shade(self, V, T, normals, reach=0.22, rays=18):
        """How much light gets to each corner of each triangle."""
        offset, base, fs, vs = 0, 0, [], []
        keep = []
        for p in self.pieces:
            if p['shade']:
                vs.append(p['v']); fs += (p['t'] + base).tolist(); base += len(p['v'])
        vs = np.concatenate(vs)
        vs = np.concatenate([vs, [(-3, -3, -0.001), (3, -3, -0.001), (3, 3, -0.001), (-3, 3, -0.001)]]); fs.append([base, base + 1, base + 2, base + 3])
        tree = BVHTree.FromPolygons(vs.tolist(), fs)
        ways = []
        for i in range(rays):
            u, a = (i + 0.5) / rays, i * 2.39996
            ways.append((math.sqrt(u) * math.cos(a), math.sqrt(u) * math.sin(a), math.sqrt(1 - u)))
        seen = {}
        out = np.ones((len(T), 3))
        for i, tri in enumerate(T):
            for k, x in enumerate(tri):
                n = Vector(normals[i, k])
                key = (int(x), round(n.x, 1), round(n.y, 1), round(n.z, 1))
                if key not in seen:
                    t = n.orthogonal().normalized(); s = n.cross(t); o = Vector(V[x]) + n * 0.004
                    got = 0.0
                    for a, b, c in ways:
                        hit = tree.ray_cast(o, t * a + s * b + n * c, reach)
                        got += 1.0 if hit[0] is None else (hit[3] / reach) ** 0.6
                    seen[key] = got / rays
                out[i, k] = 0.42 + 0.58 * min(1.0, seen[key] * 1.12)
        # Evened out over the neighbouring corners: long thin triangles would show it as stripes.
        each = np.zeros(len(V)); n = np.zeros(len(V))
        np.add.at(each, T.ravel(), out.ravel()); np.add.at(n, T.ravel(), 1); each /= np.maximum(n, 1)
        for _ in range(2):
            total, n = each.copy(), np.ones(len(V))
            for a, b in ((0, 1), (1, 2), (2, 0), (1, 0), (2, 1), (0, 2)):
                np.add.at(total, T[:, a], each[T[:, b]]); np.add.at(n, T[:, a], 1)
            each = total / n
        return each[T] * 0.75 + out * 0.25

    def finished(self):
        V, T, W, mat, slot, shine, area, normals = self.assemble()
        size = self.fine['size']
        uv = paint.unwrap(V, T, area, STRETCH, size)
        colour, bumps = paint.paint(V, T, uv, normals, mat, self.painters, size)
        os.makedirs(PEOPLE_OUT, exist_ok=True)
        colour.save(os.path.join(PEOPLE_OUT, self.name + '.png'), optimize=True)
        bumps.save(os.path.join(PEOPLE_OUT, self.name + 'Bumps.png'), optimize=True)
        light = self.shade(V, T, normals)

        me = bpy.data.meshes.new('Body_Suit'); me.from_pydata(V.tolist(), [], T.tolist()); me.update()
        assert len(me.polygons) == len(T), (len(me.polygons), len(T))
        me.uv_layers.new(name='UVMap').data.foreach_set('uv', uv.astype(np.float32).ravel())
        second = np.zeros((len(T), 3, 2), np.float32); second[..., 0] = (slot + 0.5)[:, None]; second[..., 1] = 0.5
        me.uv_layers.new(name='Slot').data.foreach_set('uv', second.ravel())
        col = np.ones((len(T), 3, 4), np.float32); col[..., :3] = light[..., None]; col[..., 3] = shine[:, None]
        me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER').data.foreach_set('color_srgb', col.ravel())
        me.polygons.foreach_set('use_smooth', [True] * len(T))
        me.normals_split_custom_set([tuple(n) for n in normals.reshape(-1, 3)])
        me.materials.append(material('Suit'))

        arm = bpy.data.armatures.new(self.name + 'Bones'); rig = bpy.data.objects.new(self.name, arm)
        bpy.context.scene.collection.objects.link(rig); bpy.context.view_layer.objects.active = rig
        bpy.ops.object.mode_set(mode='EDIT')
        for n, (a, b, up) in self.src.bones.items():
            e = arm.edit_bones.new(n); e.head, e.tail = a, b
            if up: e.parent = arm.edit_bones[up]
        bpy.ops.object.mode_set(mode='OBJECT')
        ob = bpy.data.objects.new('Body_Suit', me); bpy.context.scene.collection.objects.link(ob); ob.parent = rig
        np.put_along_axis(W, np.argsort(-W, 1)[:, 4:], 0, 1); W[W < 0.02] = 0; W /= np.maximum(W.sum(1, keepdims=True), 1e-6)
        for i, n in enumerate(self.src.names):
            g = ob.vertex_groups.new(name=n)
            for x in np.nonzero(W[:, i])[0]: g.add([int(x)], float(W[x, i]), 'REPLACE')
        ob.modifiers.new('Armature', 'ARMATURE').object = rig
        return rig, ob


# ---------------------------------------------------------------- the patterns, at the man's size

#        height  half width  front  back  middle
TRUNK = [(1.532, 0.060, 0.052, 0.058, 0.012), (1.512, 0.086, 0.062, 0.074, 0.012), (1.485, 0.142, 0.074, 0.088, 0.010), (1.452, 0.186, 0.086, 0.100, 0.009),
         (1.410, 0.195, 0.100, 0.106, 0.008), (1.345, 0.174, 0.116, 0.110, 0.008), (1.280, 0.163, 0.120, 0.108, 0.008), (1.200, 0.148, 0.106, 0.096, 0.006),
         (1.110, 0.142, 0.100, 0.092, 0.006), (1.030, 0.150, 0.106, 0.102, 0.008), (0.950, 0.165, 0.112, 0.114, 0.008), (0.880, 0.171, 0.112, 0.118, 0.008)]
# distance down the arm from the shoulder, and how thick
SLEEVE = [(-0.040, 0.010), (-0.012, 0.032), (0.012, 0.045), (0.055, 0.052), (0.140, 0.052), (0.240, 0.047), (0.300, 0.047), (0.390, 0.042), (0.470, 0.037), (0.497, 0.037)]
# distance down the leg from the hip
LEG = [(0.000, 0.082), (0.060, 0.082), (0.150, 0.073), (0.300, 0.060), (0.440, 0.054), (0.540, 0.055), (0.680, 0.050), (0.830, 0.049), (0.900, 0.052), (0.960, 0.052)]


# ---------------------------------------------------------------- seams: how far each spot is from one

def front(f, low, high, x=0.004):
    return lambda p: np.where((p[:, 1] < 0) & (p[:, 2] > f.z(low)) & (p[:, 2] < f.z(high)), np.abs(p[:, 0] - x), 9.0)


def back(f, low=0.4, high=1.46): return lambda p: np.where((p[:, 1] > 0.04) & (p[:, 2] > f.z(low)) & (p[:, 2] < f.z(high)), np.abs(p[:, 0]), 9.0)


def sides(f, low=0.4, high=1.33): return lambda p: np.where((np.abs(p[:, 0]) > 0.11) & (np.abs(p[:, 0]) < 0.3) & (p[:, 2] > f.z(low)) & (p[:, 2] < f.z(high)), np.abs(p[:, 1] - 0.008), 9.0)


def yoke(f): return lambda p: np.where((p[:, 2] > f.z(1.44)) & (np.abs(p[:, 0]) > 0.055) & (np.abs(p[:, 0]) < 0.17), np.abs(p[:, 1] - 0.014), 9.0)


def level(f, z, part='all'):
    """A line right round, or only across the front or back."""
    return lambda p: np.where((part == 'all') | ((p[:, 1] < 0) == (part == 'front')), np.abs(p[:, 2] - f.z(z)), 9.0)


def armholes(f):
    a = [f.J['UpperArmL'] + v(-0.008, 0, -0.012), f.J['UpperArmR'] + v(0.008, 0, -0.012)]
    r = 0.064 if f.female else 0.075
    return lambda p: np.minimum(np.abs(np.linalg.norm(p - a[0], axis=1) - r), np.abs(np.linalg.norm(p - a[1], axis=1) - r))


def cuffs(f, before=0.028):
    def fn(p):
        side = p[:, 0] > 0
        s = f.J['UpperArmL']
        along = (np.abs(p[:, 0]) - s[0]) * 0.7071 + (s[2] - p[:, 2]) * 0.7071
        path, k = f.arm('L')
        return np.where((np.abs(p[:, 0]) > 0.26) & (p[:, 2] > 0.8), np.abs(along - (0.497 - before) * k), 9.0)
    return fn


def inseam(f):
    """Down the outside of each leg."""
    return lambda p: np.where((np.abs(p[:, 0]) > f.J['ThighL'][0] + 0.02) & (p[:, 2] < f.z(1.0)), np.abs(p[:, 1] - 0.002), 9.0)


def crease(f, deep=0.0016):
    """Pressed down the front of each trouser leg."""
    def fn(p):
        x = np.abs(np.abs(p[:, 0]) - f.J['ThighL'][0] - 0.002)
        return deep * line(x, 0.001, 0.005) * (p[:, 1] < 0) * (p[:, 2] < f.z(0.86))
    return fn


def whiskers(f):
    """The creases a pair of jeans takes at the lap."""
    def fn(p):
        d = np.abs(p[:, 0]) - 0.02
        fan = np.sin((p[:, 2] - f.z(0.90) + d * 0.55) * 330) * np.exp(-((p[:, 2] - f.z(0.90)) / 0.04) ** 2 - ((d - 0.06) / 0.06) ** 2)
        return fan * 0.0012 * (p[:, 1] < 0)
    return fn


# ---------------------------------------------------------------- stuffs they share

def shirting(f, colour=(0.90, 0.89, 0.86), low=1.0, high=1.47):
    def buttons(p):
        zz = np.arange(low + 0.03, high - 0.04, 0.075)
        d = np.min([np.hypot(p[:, 0], p[:, 2] - f.z(z)) for z in zz], axis=0)
        return 1 - step((d - 0.0042) / 0.0015)
    return Cloth('cotton', colour, 0.0, seams=(front(f, low, high, 0.014), front(f, low, high, -0.014)), over=((( 0.55, 0.54, 0.52), buttons, 0.0),))


def tie_silk(colour, stripe):
    def bands(p): return step((np.sin((p[:, 2] + p[:, 0] * 0.9) * 520) - 0.55) * 4)
    return Cloth('cotton', colour, 0.0, over=((stripe, bands, 0.0),))


def hide(colour=(0.14, 0.10, 0.08), mask=0.0, **k): return Cloth('leather', colour, mask, **k)


def jeans(f, mask=1.0, colour=(0.86, 0.86, 0.86)):
    def worn(p):
        x = np.abs(np.abs(p[:, 0]) - f.J['ThighL'][0])
        thigh = np.exp(-((p[:, 2] - f.z(0.72)) / 0.11) ** 2 - (x / 0.045) ** 2) * (p[:, 1] < 0.02)
        knee = np.exp(-((p[:, 2] - f.z(0.50)) / 0.05) ** 2 - (x / 0.035) ** 2) * (p[:, 1] < 0)
        seat = np.exp(-((p[:, 2] - f.z(0.92)) / 0.06) ** 2 - (x / 0.05) ** 2) * (p[:, 1] > 0.04)
        return np.clip(thigh + knee * 0.8 + seat * 0.8, 0, 1) * 0.42
    fly = front(f, 0.88, 1.07, 0.016)
    pocket = lambda p: np.where((p[:, 1] < -0.02) & (p[:, 2] > f.z(0.95)) & (p[:, 2] < f.z(1.05)) & (np.abs(p[:, 0]) > 0.05), np.abs((p[:, 2] - f.z(1.02)) + (np.abs(p[:, 0]) - 0.10) * 0.9) * 0.74, 9.0)
    patch_ = lambda p: np.where((p[:, 1] > 0.02) & (p[:, 2] > f.z(0.85)) & (p[:, 2] < f.z(0.99)), np.abs(np.maximum(np.abs(np.abs(p[:, 0]) - 0.082) - 0.052, np.abs(p[:, 2] - f.z(0.92)) - 0.055)), 9.0)
    return Cloth('denim', colour, mask, seams=(inseam(f), level(f, 1.04)), stitches=(fly, pocket, patch_, level(f, 1.062), level(f, 0.115)),
                 creases=(whiskers(f),), over=(((0.98, 0.98, 1.0), worn, mask),), thread=(0.72, 0.52, 0.24))


def suiting(f, colour=(0.90, 0.90, 0.90), hem=0.075, mask=1.0):
    return Cloth('wool', colour, mask, seams=(inseam(f),), stitches=(level(f, hem + 0.022),), creases=(crease(f),))


def coating(f, hem, colour=(0.90, 0.90, 0.90), weave='wool', button_line=1.12, shut=True, extra=()):
    seams = [sides(f, hem), back(f, hem, 1.44), yoke(f)]
    if shut: seams.append(front(f, hem, button_line, 0.012))
    return Cloth(weave, colour, 1.0, seams=seams + list(extra), stitches=(level(f, hem + 0.018), cuffs(f)))


# ---------------------------------------------------------------- who there is. HushPeople.cs has the same names.

def dark_coat(f, hem, flare=1.0, grow=0.012, lapel_low=1.16, collar_high=0.040, buttons=(), bx=0.03, tie=None, shirt=(0.90, 0.89, 0.86), collar_point=0.02):
    wool = coating(f, hem, button_line=lapel_low)
    f.trunk(wool, 'coat', WOOL, grow=grow, hem=hem, flare=flare); f.hem(wool, 'coat', WOOL)
    f.sleeves(wool, 'coat', WOOL, grow=grow * 0.6)
    face = coating(f, hem, (0.99, 0.99, 0.99), shut=False)
    f.lapels(face, 'coat', finish(0.2), low=lapel_low, wide=0.058 if not f.female else 0.05, shirt=shirting(f, shirt) if shirt else None, tie=tie)
    f.collar(face, 'coat', WOOL, high=collar_high, point=collar_point, gap=0.72)
    horn = Flat((0.10, 0.085, 0.075), rough=0.2, freq=340)
    f.studs(horn, [(s * bx, z) for z in buttons for s in ((-1, 1) if bx else (0,))] if bx else [(0.012, z) for z in buttons])
    return wool, face


def Overcoat():
    f = Figure('Overcoat', 'M', 'crowd')
    f.head(dict(jaw=1.04, nose=1.04), 'short', stubble=0.55); f.hands()
    wool, face = dark_coat(f, 0.60, 0.8, buttons=(1.10, 0.99), bx=0, tie=tie_silk((0.36, 0.11, 0.14), (0.52, 0.22, 0.20)))
    f.pockets(face, 'coat', WOOL)
    f.trousers(suiting(f), 'legs', CLOTH)
    f.shoes(hide((0.15, 0.11, 0.09)), Flat((0.07, 0.06, 0.055)))
    f.scarf(Cloth('knit', (0.92, 0.92, 0.92)), tail=0.22, thick=0.020)
    return f


def Puffer():
    f = Figure('Puffer', 'M', 'crowd')
    f.head(dict(wide=1.03, nose=0.95, chin=0.96, cheek=1.08), 'crop', iris=(0.16, 0.10, 0.06), hat=1.738); f.hands()
    quilts = tuple(level(f, z) for z in (0.985, 1.07, 1.155, 1.24, 1.325, 1.41))
    nylon = Cloth('nylon', (0.90, 0.90, 0.90), 1.0, seams=quilts + (armholes(f),), stitches=(level(f, 0.93),), creases=(lambda p: 0.004 * (np.abs(np.sin((p[:, 2] - f.z(0.985)) * np.pi / 0.085)) - 0.6),))
    puff = lambda x, y, z: 0.012 * (np.abs(np.sin((z - f.z(0.985)) * np.pi / 0.085)) - 0.45)
    f.trunk(nylon, 'coat', NYLON, grow=0.030, hem=0.895, flare=0.0, fold=puff); f.hem(nylon, 'coat', NYLON)
    f.sleeves(nylon, 'coat', NYLON, grow=0.017, puff=0.004)
    f.collar(nylon, 'coat', NYLON, high=0.062, out=0.030, gap=0.30, r=0.064)
    zip_ = Flat((0.11, 0.11, 0.12), freq=900, rough=0.3)
    f.patch(zip_, 'none', SHINY, lambda u, w: ((u - 0.5) * 0.012, 1.46 - 0.55 * w), 1, 24, 0.0045)
    f.block(Flat((0.7, 0.7, 0.72)), 'none', STEEL, (0.0, -0.160, float(f.z(1.43))), (0.010, 0.006, 0.026), 'Chest', 0.003)
    f.pockets(nylon, 'coat', NYLON, z=1.005, x=0.10, wide=0.09, high=0.014, tilt=0.06)
    f.trousers(jeans(f), 'legs', CLOTH)
    f.shoes(Cloth('nylon', (0.30, 0.30, 0.32), 0.0, stitches=(level(f, 0.05),)), Flat((0.86, 0.84, 0.80)), shine=NYLON, thick=0.030)
    knit = Cloth('knit', (0.92, 0.92, 0.92))
    f.lathe(knit, 'extra', WOOL, [(0.0860, -0.048), (0.0945, -0.042), (0.0950, -0.006), (0.0872, -0.001), (0.0862, 0.022), (0.078, 0.052), (0.056, 0.076), (0.028, 0.090), (0.001, 0.094)], (0, 0.014, 1.742), tilt=-0.17)
    f.bag(Cloth('nylon', (0.90, 0.90, 0.90), 1.0, stitches=(level(f, 1.30), level(f, 1.10))), hide((0.55, 0.55, 0.55), 1.0))
    return f


def Suit():
    f = Figure('Suit', 'M', 'crowd')
    f.head(dict(chin=1.02, nose=1.06, lips=0.88), 'receding', iris=(0.24, 0.30, 0.36), age=0.5, stubble=0.15); f.hands()
    wool, face = dark_coat(f, 0.845, 0.5, grow=0.004, lapel_low=1.155, collar_high=0.026, buttons=(1.13, 1.05), bx=0, tie=tie_silk((0.13, 0.22, 0.38), (0.55, 0.60, 0.70)), collar_point=0.006)
    f.collar(shirting(f), 'none', finish(0.22), high=0.032, out=0.016, gap=0.20, point=0.016, r=0.055, z=1.509)
    f.pockets(face, 'coat', WOOL, z=0.985, wide=0.095, high=0.024, tilt=0.0)
    f.patch(face, 'coat', WOOL, lambda u, w: (0.092 + (u - 0.5) * 0.062, 1.318 + (0.5 - w) * 0.015 + (u - 0.5) * 0.012), 3, 1, 0.006)
    f.trousers(suiting(f), 'legs', CLOTH)
    f.shoes(hide((0.09, 0.075, 0.07)), Flat((0.05, 0.045, 0.04)), shine=SHINY)
    f.glasses()
    return f


def Trench():
    f = Figure('Trench', 'M', 'crowd')
    f.head(dict(jaw=1.06, brow=1.08, nose=1.08, cheek=0.94), 'short', iris=(0.28, 0.36, 0.40), age=0.9, stubble=0.3, grey=0.65, hat=1.755); f.hands()
    gab = coating(f, 0.50, weave='cotton', button_line=1.34, extra=(level(f, 1.31, 'back'),))
    f.trunk(gab, 'coat', CLOTH, grow=0.014, hem=0.50, flare=1.15); f.hem(gab, 'coat', CLOTH)
    f.sleeves(gab, 'coat', CLOTH, grow=0.008)
    trim = coating(f, 0.50, (0.99, 0.99, 0.99), weave='cotton', shut=False)
    f.lapels(trim, 'coat', CLOTH, low=1.27, wide=0.078, neck=0.040, shirt=shirting(f, (0.80, 0.82, 0.86)), tie=tie_silk((0.20, 0.17, 0.14), (0.36, 0.30, 0.22)))
    f.collar(trim, 'coat', CLOTH, high=0.052, out=0.044, point=0.028, gap=0.70)
    horn = Flat((0.16, 0.12, 0.08), rough=0.25, freq=340)
    f.studs(horn, [(s * 0.050, z) for z in (1.225, 1.13, 0.97, 0.87) for s in (-1, 1)], 0.0115)
    f.belt(trim, 1.075, 0.044, 'coat', CLOTH, buckle=Flat((0.42, 0.33, 0.22)))
    f.patch(trim, 'coat', CLOTH, lambda u, w: (-0.075 - 0.060 * u + (w - 0.5) * 0.012, 1.375 - 0.10 * w), 2, 6, 0.0075)  # the storm flap
    for s in (-1, 1):
        f.block(trim, 'coat', CLOTH, (s * 0.150, 0.006, float(f.z(1.462))), (0.078, 0.040, 0.010), 'Chest', 0.004)
    f.pockets(trim, 'coat', CLOTH, z=0.93, x=0.12, wide=0.05, high=0.105, tilt=0.05)
    f.trousers(suiting(f), 'legs', CLOTH)
    f.shoes(hide((0.20, 0.12, 0.07)), Flat((0.08, 0.06, 0.045)))
    felt = Cloth('felt', (0.90, 0.90, 0.90))
    f.lathe(felt, 'extra', WOOL, [(0.082, -0.014), (0.150, -0.030), (0.158, -0.022), (0.146, -0.018), (0.092, -0.004), (0.087, 0.034), (0.083, 0.072), (0.064, 0.090), (0.034, 0.076), (0.001, 0.072)], (0, 0.008, 1.772), tilt=-0.07)
    f.lathe(Flat((0.12, 0.10, 0.09)), 'none', CLOTH, [(0.0934, -0.001), (0.0898, 0.026), (0.0870, 0.030)], (0, 0.008, 1.772), tilt=-0.07)
    return f


def Lady():
    f = Figure('Lady', 'F', 'crowd')
    f.head(dict(nose=0.78), 'tied', iris=(0.20, 0.30, 0.20), rouge=0.5); f.hands()
    wool, face = dark_coat(f, 0.60, 1.4, grow=0.008, lapel_low=1.24, collar_high=0.034, buttons=(1.20,), bx=0.030, tie=None, shirt=(0.86, 0.84, 0.80))
    f.studs(Flat((0.10, 0.085, 0.075), rough=0.2, freq=340), [(s * 0.030, 0.98) for s in (-1, 1)])
    f.belt(face, 1.085, 0.036, 'coat', WOOL, buckle=Flat((0.70, 0.56, 0.30)))
    f.trousers(Cloth('cotton', (0.20, 0.20, 0.22), 0.0), 'none', CLOTH, grow=-0.006, top=False)  # tights
    f.shoes(hide((0.13, 0.08, 0.06)), Flat((0.07, 0.05, 0.04)), heel=0.022, thick=0.016)
    f.scarf(Cloth('knit', (0.92, 0.92, 0.92)), tail=0.0, thick=0.022)
    f.satchel(hide((0.88, 0.88, 0.88), 1.0, stitches=(level(f, 0.90), level(f, 1.04))))
    for s in (-1, 1): f.lathe(Flat((0.92, 0.80, 0.52), freq=600), 'none', STEEL, [(0.001, -0.007), (0.0052, -0.004), (0.0052, 0.003), (0.001, 0.006)], (s * 0.074, 0.006, 1.652), n=8)
    return f


def Denim():
    f = Figure('Denim', 'F', 'crowd')
    f.head(dict(lips=1.20, nose=0.86, wide=0.96), 'long', iris=(0.18, 0.11, 0.07), rouge=0.25); f.hands()
    yokes = (level(f, 1.36), front(f, 0.98, 1.36, 0.052), front(f, 0.98, 1.36, -0.052), sides(f, 0.98), armholes(f), back(f, 0.98, 1.36), level(f, 1.02))
    denim = Cloth('denim', (0.88, 0.88, 0.88), 1.0, seams=yokes, stitches=(level(f, 1.343), level(f, 0.995), front(f, 0.98, 1.44, 0.016), cuffs(f, 0.04)), thread=(0.74, 0.54, 0.26))
    f.trunk(denim, 'coat', CLOTH, grow=0.012, hem=0.975, flare=0.0); f.hem(denim, 'coat', CLOTH)
    f.sleeves(denim, 'coat', CLOTH, grow=0.006)
    f.lapels(denim, 'coat', CLOTH, low=1.16, wide=0.040, neck=0.046, notch=False, shirt=Cloth('cotton', (0.80, 0.76, 0.70), 0.0))
    f.collar(denim, 'coat', CLOTH, high=0.030, out=0.034, point=0.022, gap=0.75)
    f.pockets(denim, 'coat', CLOTH, z=1.272, x=0.098, wide=0.070, high=0.022, tilt=0.0)
    brass = Flat((0.62, 0.45, 0.24), freq=500)
    f.studs(brass, [(s * 0.098, 1.268) for s in (-1, 1)] + [(0.016, z) for z in (1.12, 1.045)], 0.0075, 0.009, STEEL)
    f.trousers(jeans(f, 1.0), 'legs', CLOTH, grow=-0.006, top=True)
    f.shoes(hide((0.34, 0.20, 0.11), stitches=(level(f, 0.042),)), Flat((0.10, 0.07, 0.05)), heel=0.010, thick=0.028)
    f.satchel(hide((0.88, 0.88, 0.88), 1.0, stitches=(level(f, 0.90), level(f, 1.04))))
    return f


def Beret():
    f = Figure('Beret', 'F', 'crowd')
    f.head(dict(chin=0.78, jaw=0.82, nose=0.76, lips=1.06, cheek=1.18), 'bob', iris=(0.26, 0.38, 0.52), rouge=0.6, hat=1.772); f.hands()
    wool = coating(f, 0.69, button_line=1.44)
    f.trunk(wool, 'coat', WOOL, grow=0.010, hem=0.69, flare=1.7); f.hem(wool, 'coat', WOOL)
    f.sleeves(wool, 'coat', WOOL, grow=0.005)
    trim = coating(f, 0.69, (0.99, 0.99, 0.99), shut=False)
    f.collar(trim, 'coat', WOOL, high=0.022, out=0.052, gap=0.16, point=0.004, r=0.060)
    f.studs(Flat((0.13, 0.10, 0.09), freq=340), [(0.030, z) for z in (1.37, 1.27, 1.17, 1.07, 0.97)], 0.0125)
    f.pockets(trim, 'coat', WOOL, z=0.93, x=0.115, wide=0.085, high=0.020, tilt=0.04)
    f.trousers(Cloth('cotton', (0.17, 0.16, 0.18), 0.0), 'none', CLOTH, grow=-0.008, top=False)
    f.shoes(hide((0.12, 0.07, 0.06)), Flat((0.06, 0.045, 0.04)), heel=0.012, thick=0.020)
    felt = Cloth('felt', (0.90, 0.90, 0.90))
    f.lathe(felt, 'extra', WOOL, [(0.080, -0.022), (0.092, -0.014), (0.128, 0.008), (0.122, 0.030), (0.078, 0.048), (0.030, 0.055), (0.001, 0.056)], (0.006, 0.016, 1.782), tilt=-0.10, lean=0.22)
    f.lathe(felt, 'extra', WOOL, [(0.006, 0.000), (0.004, 0.024), (0.001, 0.028)], (0.018, 0.016, 1.832), lean=0.22, n=8)
    return f


def Hoodie():
    f = Figure('Hoodie', 'F', 'crowd')
    f.head(dict(wide=0.97, nose=0.88, lips=1.12, cheek=1.04), 'tied', iris=(0.15, 0.09, 0.05)); f.hands()
    ribs = lambda p: 0.0012 * np.sin(p[:, 0] * 1100) * ((np.abs(p[:, 2] - f.z(0.955)) < 0.028) & (np.abs(p[:, 0]) < 0.25))
    fleece = Cloth('cotton', (0.90, 0.90, 0.90), 1.0, seams=(sides(f, 0.93), armholes(f), level(f, 0.985)), stitches=(cuffs(f, 0.05),), creases=(ribs, lambda p: noise(p, (22, 22, 40), 51) * 0.0012))
    f.trunk(fleece, 'coat', CLOTH, grow=0.016, hem=0.93, flare=0.0); f.hem(fleece, 'coat', CLOTH)
    f.sleeves(fleece, 'coat', CLOTH, grow=0.010)
    f.collar(fleece, 'coat', CLOTH, high=0.034, out=0.040, gap=0.34, r=0.064)
    f.patch(fleece, 'coat', CLOTH, lambda u, w: ((u - 0.5) * (0.17 + 0.07 * w), 1.135 - 0.135 * w), 10, 6, 0.008, rim=0.007)
    k = 0.9
    for name, size, at_ in (('a', (0.20, 0.085, 0.16), (0, 0.118, 1.40)), ('b', (0.15, 0.05, 0.12), (0, 0.150, 1.33))):  # the hood, down
        f.block(fleece, 'coat', CLOTH, (at_[0], at_[1] * k + 0.01, float(f.z(at_[2]))), (size[0] * k, size[1], size[2] * k), 'Chest', 0.045, 75)
    for s in (-1, 1):
        f.patch(Flat((0.85, 0.84, 0.82), freq=900, rough=0.2), 'none', CLOTH, lambda u, w, s=s: (s * (0.022 + 0.004 * w) + (u - 0.5) * 0.006, 1.45 - 0.17 * w), 1, 10, 0.011)
    f.trousers(Cloth('cotton', (0.90, 0.90, 0.90), 1.0, seams=(inseam(f),), stitches=(level(f, 0.12),)), 'legs', CLOTH, grow=0.002)
    f.shoes(Cloth('nylon', (0.82, 0.80, 0.77), 0.0, stitches=(level(f, 0.05),)), Flat((0.93, 0.92, 0.90)), shine=NYLON, thick=0.028)
    for s in (-1, 1):
        f.lathe(Flat((0.95, 0.95, 0.95), 1.0), 'extra', finish(0.5), [(0.001, -0.022), (0.030, -0.018), (0.036, 0.000), (0.030, 0.016), (0.001, 0.020)], (s * 0.093, 0.010, 1.680), lean=s * 1.5708, n=14)
    a = np.linspace(0.16, np.pi - 0.16, 13)
    f.cord(Flat((0.16, 0.16, 0.17)), 'none', NYLON, [f.mine((np.cos(q) * 0.099, 0.010, 1.682 + np.sin(q) * 0.137)) for q in a], 0.0075, 'Head', 8)
    f.bag(Cloth('nylon', (0.90, 0.90, 0.90), 1.0, stitches=(level(f, 1.30), level(f, 1.10))), hide((0.55, 0.55, 0.55), 1.0))
    return f


def Police():
    f = Figure('Police', 'M', 'crowd')
    f.head(dict(jaw=1.10, chin=1.06, brow=1.05, nose=1.02), 'crop', iris=(0.24, 0.20, 0.12), stubble=0.35, hat=1.750); f.hands()
    serge = coating(f, 0.90, button_line=1.44)
    f.trunk(serge, 'coat', CLOTH, grow=0.012, hem=0.90, flare=0.2); f.hem(serge, 'coat', CLOTH)
    f.sleeves(serge, 'coat', CLOTH, grow=0.007)
    f.collar(serge, 'coat', CLOTH, high=0.030, out=0.034, point=0.018, gap=0.40)
    f.patch(shirting(f, (0.72, 0.76, 0.84)), 'none', finish(0.22), lambda u, w: ((u - 0.5) * 0.075 * (1 - w * 0.95), 1.50 - 0.105 * w), 4, 8, 0.004, rim=0.0)
    f.patch(Flat((0.06, 0.06, 0.08)), 'none', finish(0.4), lambda u, w: ((u - 0.5) * (0.018 + 0.010 * w), 1.475 - 0.10 * w), 2, 8, 0.0065)
    # the bright vest, with its bands
    bands = lambda p: np.maximum(np.maximum(line(p[:, 2] - f.z(1.075), 0.022, 0.001), line(p[:, 2] - f.z(1.185), 0.022, 0.001)), line(np.abs(p[:, 0]) - 0.082, 0.019, 0.001) * (p[:, 2] > f.z(1.20)))
    vest = Cloth('nylon', (0.80, 0.90, 0.13), 0.0, stitches=(level(f, 1.012),), over=(((0.78, 0.80, 0.82), bands, 0.0),))
    for is_back in (False, True):
        f.patch(vest, 'none', finish(0.34), lambda u, w: ((u - 0.5) * (0.29 if w > 0.24 else 0.205 + w * 0.35), 1.458 - 0.455 * w), 14, 22, 0.010, is_back, 0.006)
    black = hide((0.07, 0.07, 0.08))
    f.belt(black, 0.975, 0.052, 'none', LEATHER, buckle=Flat((0.55, 0.56, 0.58)), lift=0.006)
    for x in (-0.135, -0.075, 0.085, 0.14):
        y = f.on.depth(x, float(f.z(0.975)))[1]
        f.block(black, 'none', LEATHER, (x, y - 0.024, float(f.z(0.955))), (0.046, 0.030, 0.072), 'Hips', 0.008)
    y = f.on.depth(0.095, float(f.z(1.33)))[1]
    f.block(black, 'none', NYLON, (0.095, y - 0.030, float(f.z(1.335))), (0.052, 0.028, 0.092), 'Chest', 0.008)  # the radio
    f.cord(black, 'none', NYLON, [(0.112, y - 0.03, float(f.z(1.37))), (0.112, y - 0.032, float(f.z(1.46)))], 0.0035, 'Chest')
    f.trousers(suiting(f, (0.90, 0.90, 0.90)), 'legs', CLOTH, grow=0.003)
    f.shoes(hide((0.06, 0.055, 0.055)), Flat((0.04, 0.035, 0.035)), thick=0.030)
    crown = Cloth('felt', (0.90, 0.90, 0.90))
    f.lathe(crown, 'extra', CLOTH, [(0.0885, -0.030), (0.0905, 0.008), (0.116, 0.040), (0.108, 0.058), (0.050, 0.070), (0.001, 0.072)], (0, 0.010, 1.770), tilt=-0.11, sharp=35)
    f.lathe(Flat((0.07, 0.07, 0.08)), 'none', LEATHER, [(0.0900, -0.030), (0.0925, -0.004)], (0, 0.010, 1.770), tilt=-0.11)
    a = np.linspace(-1.1, 1.1, 11)
    rings = [np.array([f.mine((np.sin(q) * (0.090 + out * np.cos(q * 1.35)), 0.010 - np.cos(q) * (0.090 + out * np.cos(q * 1.35) * 1.15), 1.744 - drop)) for q in a]) for out, drop in ((0.0, 0.0), (0.030, 0.010), (0.050, 0.020))]
    vs, fs = tailor.strung(rings, closed=False)
    peak = Flat((0.05, 0.05, 0.06))
    f.add(vs, fs, peak, 'none', SHINY, 'Head'); f.add(vs - v(0, 0, 0.0045), [q[::-1] for q in fs], peak, 'none', SHINY, 'Head')
    f.lathe(Flat((0.86, 0.84, 0.76), freq=700), 'none', STEEL, [(0.001, -0.004), (0.014, -0.002), (0.014, 0.002), (0.001, 0.004)], (0, -0.089, 1.778), tilt=1.45, n=8)
    return f


def Agent():
    f = Figure('Agent', 'M', 'player')
    f.head(dict(jaw=1.07, chin=1.09, brow=1.04, cheek=0.93, lips=0.92), 'swept', iris=(0.28, 0.38, 0.46), stubble=0.5); f.hands(curl=1.0)
    wool, face = dark_coat(f, 0.585, 1.1, grow=0.013, lapel_low=1.17, collar_high=0.052, buttons=(1.12, 1.015, 0.91), bx=0.0, tie=tie_silk((0.055, 0.06, 0.07), (0.10, 0.10, 0.12)), shirt=(0.86, 0.87, 0.90))
    f.pockets(face, 'coat', WOOL, z=0.95, x=0.11, tilt=0.03)
    f.belt(face, 1.07, 0.040, 'coat', WOOL, buckle=Flat((0.30, 0.30, 0.33)))
    f.patch(face, 'coat', WOOL, lambda u, w: (0.10 + (u - 0.5) * 0.06, 1.31 + (0.5 - w) * 0.012 + (u - 0.5) * 0.02), 4, 1, 0.006)
    f.trousers(suiting(f, (0.90, 0.90, 0.90)), 'legs', CLOTH)
    f.shoes(hide((0.075, 0.06, 0.055), stitches=(level(f, 0.045),)), Flat((0.04, 0.035, 0.03)), shine=SHINY)
    f.scarf(Cloth('knit', (0.95, 0.95, 0.95)), tail=0.36, thick=0.024)
    return f


def Shadow():
    f = Figure('Shadow', 'F', 'player')
    f.head(dict(chin=0.86, jaw=0.86, nose=0.78, cheek=1.02, lips=1.12), 'bob', iris=(0.20, 0.34, 0.30), rouge=0.7); f.hands(curl=1.0)
    wool, face = dark_coat(f, 0.62, 1.35, grow=0.009, lapel_low=1.20, collar_high=0.056, buttons=(1.15, 0.99, 0.89), bx=0.030, tie=None, shirt=(0.14, 0.145, 0.17))
    f.pockets(face, 'coat', WOOL, z=0.95, x=0.11, tilt=0.03)
    f.belt(face, 1.075, 0.040, 'coat', LEATHER, buckle=Flat((0.60, 0.62, 0.66)))
    f.trousers(Cloth('cotton', (0.16, 0.16, 0.18), 0.0, seams=(inseam(f),)), 'none', CLOTH, grow=-0.006)
    f.shoes(hide((0.07, 0.055, 0.055), stitches=(level(f, 0.05),)), Flat((0.04, 0.03, 0.03)), heel=0.028, thick=0.018, shine=SHINY)
    f.scarf(Cloth('knit', (0.95, 0.95, 0.95)), tail=0.36, thick=0.024)
    return f


LOOKS = (Overcoat, Puffer, Suit, Trench, Lady, Denim, Beret, Hoodie, Police, Agent, Shadow)
# Colours for a picture: coat, legs, hair, skin, extra.
SHOWN = dict(Overcoat=('#4a4f5c', '#2b2d33', '#3b2417', '#e8b894', '#8a5a3c'), Puffer=('#3f6a4e', '#39425a', '#1c1512', '#8a5a3c', '#c9a23a'), Suit=('#2f3646', '#2f3646', '#5a4030', '#d9a47e', '#ffffff'),
             Trench=('#b59b6c', '#3a3530', '#8a8580', '#f0c4a4', '#4a4038'), Lady=('#8a3a44', '#26262c', '#5e3a1f', '#e8b894', '#5a3a28'), Denim=('#5878a0', '#2c2c34', '#1c1512', '#6a4430', '#7a4a2a'),
             Beret=('#4a5a78', '#1e1e24', '#c98a4a', '#f0c8a8', '#a83238'), Hoodie=('#8a8f98', '#33405c', '#3a2418', '#c98a64', '#d8d8d8'), Police=('#1d2740', '#1b2236', '#3b2417', '#e8b894', '#1d2740'),
             Agent=('#24252b', '#191a1f', '#17110e', '#e0ae8a', '#e6453c'), Shadow=('#24252b', '#191a1f', '#2a1610', '#e8bc9c', '#3c82f0'))


def colour_in(ob, name):
    """For a picture made in Blender: what the shader does with somebody's pictures, and with the colours SHOWN gives them."""
    me = ob.data; n = len(me.loops)
    table = [(1, 1, 1)] + [rgb(c) for c in SHOWN[name]]
    slot = np.zeros(n * 2, np.float32); me.uv_layers[1].data.foreach_get('uv', slot)
    tint = np.ones((n, 4), np.float32); tint[:, :3] = np.array(table, np.float32)[slot[::2].astype(int)]
    (me.color_attributes.get('tint') or me.color_attributes.new('tint', 'BYTE_COLOR', 'CORNER')).data.foreach_set('color_srgb', tint.ravel())
    me.color_attributes.active_color_index = 0
    m = bpy.data.materials.new(name); m.use_nodes = True
    nodes, link = m.node_tree.nodes, m.node_tree.links
    out = nodes['Principled BSDF']; out.inputs['Roughness'].default_value = 0.62

    def picture(suffix, space='sRGB'):
        t = nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(PEOPLE_OUT, name + suffix + '.png'), check_existing=True)
        t.image.alpha_mode = 'CHANNEL_PACKED'; t.image.colorspace_settings.name = space
        return t
    colour = picture('')
    bumps = nodes.new('ShaderNodeNormalMap'); bumps.uv_map = 'UVMap'
    link.new(picture('Bumps', 'Non-Color').outputs['Color'], bumps.inputs['Color']); link.new(bumps.outputs['Normal'], out.inputs['Normal'])
    shade = nodes.new('ShaderNodeVertexColor'); shade.layer_name = 'Col'
    picked = nodes.new('ShaderNodeAttribute'); picked.attribute_name = 'tint'

    def times(a, b):
        x = nodes.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = 'MULTIPLY'; x.inputs['Factor'].default_value = 1
        link.new(a, x.inputs[6]); link.new(b, x.inputs[7])
        return x.outputs[2]
    share = nodes.new('ShaderNodeMix'); share.data_type = 'RGBA'; share.inputs[6].default_value = (1, 1, 1, 1)
    link.new(picked.outputs['Color'], share.inputs[7]); link.new(colour.outputs['Alpha'], share.inputs['Factor'])
    link.new(times(times(colour.outputs['Color'], share.outputs[2]), shade.outputs['Color']), out.inputs['Base Color'])
    me.materials.clear(); me.materials.append(m)


if __name__ == '__main__':
    import time
    for n in sys.argv[1:] or [f.__name__ for f in LOOKS]:
        t = time.time(); kit.clear()
        rig, ob = globals()[n]().finished()
        kit.export(n, [rig, ob])
        print(f'{n:10} {len(ob.data.polygons):6} triangles {len(ob.data.vertices):6} corners {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB {time.time() - t:.0f}s', flush=True)
    if os.environ.get('SEE'): import show; show.people(sys.argv[1:] or [f.__name__ for f in LOOKS])
