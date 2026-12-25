"""The ninja: one mesh that MoonNinja.cs bends. Unity's axes, its right hand at +x, looking along +z, arms held out and down.

Every corner carries what the shader needs to move it: the second set of texture coordinates holds two bones, the third how much it
follows the second of them, and how much of the player's colour it takes. Its paint's alpha says how shiny it is.
"""
from base import *

kit.MATERIALS['Ninja'] = ('Fabric', 0.2, 0.2, 0.0)

# The joints. MoonBody.cs has the same numbers.
S = math.sqrt(.5)
JOINTS = {'hips': (0, .95, 0), 'spine': (0, 1.08, 0), 'chest': (0, 1.24, -.005), 'head': (0, 1.5, .005),
          'shoulder': (.175, 1.4, -.005), 'elbow': (.175 + .27 * S, 1.4 - .27 * S, -.005), 'wrist': (.175 + .52 * S, 1.4 - .52 * S, .01), 'hip': (.092, .91, 0), 'knee': (.098, .5, .012), 'ankle': (.1, .085, -.012)}
BONES = ['hips', 'spine', 'chest', 'head', 'upperL', 'foreL', 'handL', 'upperR', 'foreR', 'handR', 'thighL', 'shinL', 'footL', 'thighR', 'shinR', 'footR']
CLOTH, DIM, TRIM, HIDE, SKIN = '#262a38', '#1c1f2a', '#4a4f60', '#2d231d', '#b98a6a'
SOFT, DULL, SHINE, IRONISH = .04, .1, .3, .82  # smoothness halved; past a half it is metal


def ramp(a, b, v):
    t = min(1.0, max(0.0, (v - a) / (b - a)))
    return t * t * (3 - 2 * t)


def follow(part, p):
    """Which two bones move a spot (in Unity's axes), and how much of the second."""
    B = BONES.index
    side = part[-1]
    if part.startswith('Arm'):
        a, b, c = (Vector(JOINTS[k]) for k in ('shoulder', 'elbow', 'wrist'))
        q = Vector((abs(p.x), p.y, p.z)); d = (c - a).normalized(); s = (q - a).dot(d)
        if s < .07: return B('chest'), B('upper' + side), ramp(-.055, .055, s)
        if s < .4: return B('upper' + side), B('fore' + side), ramp(.21, .33, s)
        return B('fore' + side), B('hand' + side), ramp(.495, .54, s)
    if part.startswith('Leg'):
        if p.y > .72: return B('hips'), B('thigh' + side), ramp(1.0, .84, p.y)
        if p.y > .3: return B('thigh' + side), B('shin' + side), ramp(.58, .42, p.y)
        return B('shin' + side), B('foot' + side), ramp(.135, .075, p.y)
    if part == 'Head': return B('chest'), B('head'), ramp(1.42, 1.51, p.y)
    if part == 'Hem':  # the skirt of the jacket goes some of the way with the legs
        return B('hips'), B('thighL' if p.x < 0 else 'thighR'), .55 * ramp(.98, .78, p.y) * ramp(0, .07, abs(p.x))
    if p.y < 1.1: return B('hips'), B('spine'), ramp(.98, 1.1, p.y)
    return B('spine'), B('chest'), ramp(1.1, 1.24, p.y)


class Ninja(Model):
    def __init__(self):
        super().__init__('Ninja', 21)
        self.tinted = []

    def skin(self, part, path, col, finish, across=16, folds=0.0, seed=0, tint=0.0, steps=3, caps=(True, True), up=(0, 0, 1)):
        """A sleeve round a path of (x, y, z, how wide, how deep)."""
        r = np.random.default_rng(seed)
        ph = r.uniform(0, 6.28, 6)
        P = [Vector(p[:3]) for p in path]; W = [(p[3], p[4]) for p in path]
        full, w1 = kit.spline(P, [w[0] for w in W], steps); _, w2 = kit.spline(P, [w[1] for w in W], steps)
        n = len(full)
        pts, fs, uv = [], [], []
        run = 0.0; runs = []
        for i, p in enumerate(full):
            if i: run += (p - full[i - 1]).length
            runs.append(run)
            d = (full[min(i + 1, n - 1)] - full[max(0, i - 1)]).normalized()
            z = Vector(up); z = (z - d * z.dot(d)).normalized(); x = d.cross(z)
            for j in range(across):
                a = j * 2 * math.pi / across
                k = 1 + folds * (math.sin(run * 55 + ph[0] + 1.3 * math.sin(a + ph[1])) * .5 + math.sin(run * 31 + ph[2] + 2 * math.sin(a * 1 + ph[3])) * .5 + .4 * math.sin(a * 3 + ph[4] + run * 9)) * (0 if i in (0, n - 1) else 1)
                q = p + x * (math.cos(a) * w1[i] * k) + z * (math.sin(a) * w2[i] * k)
                pts.append(U(*q))
        for i in range(n - 1):
            for j in range(across):
                f = [i * across + j, i * across + (j + 1) % across, (i + 1) * across + (j + 1) % across, (i + 1) * across + j]
                c = [(j / across, runs[i]), ((j + 1) / across, runs[i]), ((j + 1) / across, runs[i + 1]), (j / across, runs[i + 1])]
                out = sum((pts[k] for k in f), Vector()) / 4 - (U(*full[i]) + U(*full[i + 1])) / 2
                if (pts[f[1]] - pts[f[0]]).cross(pts[f[2]] - pts[f[0]]).dot(out) < 0: f.reverse(); c.reverse()
                fs.append(f); uv += [(u * 3, v / .2) for u, v in c]
        for on, i in ((caps[0], 0), (caps[1], n - 1)):
            if not on: continue
            k = len(pts); pts.append(U(*full[i]))
            way = U(*(full[0] - full[1])) if i == 0 else U(*(full[-1] - full[-2]))
            for j in range(across):
                f = [i * across + j, i * across + (j + 1) % across, k]
                if (pts[f[1]] - pts[f[0]]).cross(pts[f[2]] - pts[f[0]]).dot(way) < 0: f.reverse()
                fs.append(f); uv += [(0, 0)] * 3
        self.put(part, pts, fs, uv, col, finish, tint)

    def put(self, part, pts, fs, uv, col, finish, tint, smooth=True):
        self.part = part
        self.raw(pts, fs, uv, 'Ninja', col, smooth, finish)
        self.tinted += [(part, tint)] * len(fs)

    def shape(self, part, make, finish, tint=0.0):
        """Something from the kit."""
        self.part = part
        b = self.bins.get((part, 'Ninja')); k = len(b['f']) if b else 0
        make()
        self.tinted += [(part, tint)] * (len(self.bins[(part, 'Ninja')]['f']) - k)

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


def body(m):
    # The jacket, and its skirt under the belt
    m.skin('Torso', [(0, .97, 0, .135, .1), (0, 1.04, 0, .128, .094), (0, 1.12, .002, .137, .1), (0, 1.22, .003, .158, .112), (0, 1.32, 0, .172, .11), (0, 1.4, -.006, .15, .092), (0, 1.455, -.008, .085, .07), (0, 1.48, -.006, .066, .06)], CLOTH, SOFT, 28, .035, 1)
    m.skin('Hem', [(0, 1.0, 0, .137, .103), (0, .93, 0, .158, .122), (0, .85, 0, .172, .137), (0, .775, .0, .183, .15)], CLOTH, SOFT, 28, .03, 2, caps=(False, False))
    m.skin('Hem', [(0, .776, 0, .181, .148), (0, .85, 0, .168, .133), (0, .93, 0, .15, .114)], DIM, SOFT, 28, .03, 2, caps=(False, False))
    # Lapels, crossed left over right
    for s, y0, z0 in ((1, 0, .004), (-1, .0, .0)):
        path = [(s * .07, 1.455, .03), (s * .085, 1.41, .085), (s * .05, 1.31, .117), (-s * .01, 1.2, .119), (-s * .07, 1.09, .1), (-s * .1, 1.03, .08)]
        m.shape('Torso', lambda: m.tube([U(x, y, z + z0) for x, y, z in path], [.018, .021, .022, .022, .022, .02], 'Ninja', TRIM, seg=8, smooth_path=4, flat=.42, alpha=SOFT), SOFT, .85)
    # The belt: twice round, knotted behind
    for y, w in ((1.005, 0), (1.04, .002)): m.skin('Torso', [(0, y - .02, 0, .14 + w, .106 + w), (0, y - .012, 0, .147 + w, .113 + w), (0, y + .012, 0, .147 + w, .113 + w), (0, y + .02, 0, .14 + w, .106 + w)], TRIM, SOFT, 28, 0, 3, 1.0, 1, (False, False))
    m.shape('Torso', lambda: m.ball(U(.03, 1.02, -.125), (.032, .022, .026), 'Ninja', TRIM, seg=12, alpha=SOFT), SOFT, 1.0)
    for x, l in ((.01, .2), (.055, .15)):
        m.shape('Hem', lambda: m.tube([U(x, 1.01, -.13), U(x + .01, .95, -.155), U(x + .02, 1.0 - l, -.165)], [.012, .02, .024], 'Ninja', TRIM, seg=8, smooth_path=3, flat=.3, alpha=SOFT), SOFT, 1.0)
    # Pouches on the belt
    for s in (-1, 1): m.shape('Torso', lambda: m.box(U(s * .125, .985, .058), (.075, .035, .07), 'Ninja', HIDE, bevel=.012, rot=(0, 0, s * 38), alpha=SHINE), SHINE)


def head(m):
    # The hood, drawn in at the neck and open over the eyes
    m.skin('Head', [(0, 1.425, -.008, .1, .085), (0, 1.47, -.004, .078, .076), (0, 1.52, .004, .082, .09), (0, 1.575, .008, .091, .106), (0, 1.63, .006, .094, .11), (0, 1.69, -.002, .087, .102), (0, 1.735, -.01, .062, .074), (0, 1.757, -.014, .02, .026)], CLOTH, SOFT, 26, .02, 4)
    f = lambda a, r, y, z0: (math.sin(a) * r[0], y, z0 + math.cos(a) * r[1])
    # Skin and eyes in the slit, with cloth rolled round it
    pts, fs, uv = [], [], []
    for i in range(13):
        a = math.radians(-58 + 116 * i / 12)
        for y in (1.6, 1.622, 1.645): pts.append(U(*f(a, (.0965, .1135), y, .0065)))
    for i in range(12):
        for j in range(2):
            q = [i * 3 + j, i * 3 + j + 1, i * 3 + j + 4, i * 3 + j + 3]
            if (pts[q[1]] - pts[q[0]]).cross(pts[q[2]] - pts[q[0]]).dot(pts[q[0]] - U(0, 1.62, 0)) < 0: q.reverse()
            fs.append(q); uv += [(0, 0)] * 4
    m.put('Head', pts, fs, uv, SKIN, .2, 0)
    for y, w in ((1.597, .011), (1.648, .012)):
        m.shape('Head', lambda: m.tube([U(*f(math.radians(-64 + 128 * i / 14), (.0975, .1145), y - .004 * math.cos((i - 7) / 7 * 2) * (1 if y < 1.62 else -1), .006)) for i in range(15)], w, 'Ninja', CLOTH, seg=7, alpha=SOFT), SOFT)
    m.shape('Head', lambda: m.ball(U(0, 1.612, .119), (.012, .013, .02), 'Ninja', SKIN, seg=10, alpha=.2), .2)
    for s in (-1, 1):
        m.shape('Head', lambda: m.ball(U(s * .034, 1.621, .107), (.0165, .01, .0085), 'Ninja', '#e9e6de', seg=12, alpha=.42), .42)
        m.shape('Head', lambda: m.ball(U(s * .033, 1.621, .115), (.0078, .0045, .0082), 'Ninja', '#17110d', seg=10, alpha=.45), .45)
        m.shape('Head', lambda: m.tube([U(s * .014, 1.632, .118), U(s * .034, 1.638, .115), U(s * .056, 1.634, .1)], [.004, .0055, .003], 'Ninja', '#17120f', seg=6, smooth_path=2, alpha=SOFT), SOFT)
    # The band round the brow, with a steel plate, tied behind
    m.skin('Head', [(0, 1.655, .004, .094, .11), (0, 1.662, .004, .1, .117), (0, 1.688, .001, .096, .113), (0, 1.695, .0, .089, .105)], TRIM, SOFT, 26, 0, 5, 1.0, 1, (False, False))
    pts, fs, uv = [], [], []
    for i in range(7):
        a = math.radians(-27 + 54 * i / 6)
        for y in (1.66, 1.692): pts.append(U(*f(a, (.103, .121), y, .002)))
    for i in range(6):
        q = [i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2]
        if (pts[q[1]] - pts[q[0]]).cross(pts[q[2]] - pts[q[0]]).dot(pts[q[0]] - U(0, 1.67, 0)) < 0: q.reverse()
        fs.append(q); uv += [(0, 0)] * 4
    m.put('Head', pts, fs, uv, '#aab3c0', IRONISH + .08, 0)
    m.shape('Head', lambda: m.ball(U(0, 1.672, -.118), (.022, .016, .016), 'Ninja', TRIM, seg=10, alpha=SOFT), SOFT, 1.0)
    # A scarf wound round the neck; MoonNinja.cs lets its ends fly
    m.skin('Head', [(0, 1.43, -.004, .088, .08), (0, 1.445, 0, .108, .1), (0, 1.475, .003, .108, .103), (0, 1.497, .004, .088, .088)], TRIM, SOFT, 24, .05, 6, 1.0, 2, (False, False))


def arm(m, s, side):
    part = 'Arm' + side
    d = Vector((s * S, -S, 0)); a = Vector((s * .175, 1.4, -.005))
    at_ = lambda k, z=0.0: a + d * k + Vector((0, 0, z))
    P = lambda k, w, e=None, z=0.0: (*at_(k, z), w, w if e is None else e)
    m.skin(part, [(s * .1, 1.415, -.005, .055, .07), P(-.015, .073, .079), P(.06, .07, .072), P(.16, .062, .064), P(.27, .06, .061, .0), P(.35, .058, .058, .004), P(.385, .043, .043, .006)], CLOTH, SOFT, 16, .07, 7 + s, up=(0, 0, 1))
    # The guard on the forearm: leather, laced, with steel splints
    m.skin(part, [P(.345, .041, .043, .004), P(.4, .042, .044, .006), P(.47, .036, .037, .009), P(.515, .032, .033, .011)], HIDE, SHINE, 14, 0, 9, steps=2)
    out = Vector((s * S, S, 0))
    for k in (-1, 0, 1):
        o = (out + Vector((0, 0, k * .85))).normalized()
        m.shape(part, lambda: m.bar(at_(.365, .005) + o * .043, at_(.495, .01) + o * .034, .017, .007, 'Ninja', '#8f98a6', up=o, much=0, cut=9), IRONISH)
    n = len(m.tinted); b = m.bins[(part, 'Ninja')]
    for k in (.375, .43, .485): m.skin(part, [P(k - .009, .0425 - (k - .375) * .07, None, .007), P(k, .047 - (k - .375) * .09, None, .007), P(k + .009, .0425 - (k - .375) * .07, None, .007)], TRIM, SOFT, 14, 0, 9, .9, 1, (False, False))
    # A hand closed round something that lies along z
    w = Vector(JOINTS['wrist']); w.x *= s
    f = lambda along, up_, z: w + d * along + out * up_ + Vector((0, 0, z))
    m.skin(part, [(*f(-.01, 0, 0), .027, .03), (*f(.03, .006, 0), .028, .04), (*f(.065, .008, .0), .025, .043), (*f(.085, .004, 0), .016, .036)], HIDE, DULL, 12, 0, 9, steps=2, up=(0, 0, 1))
    for i in range(4):
        z = .032 - i * .0205; l = 1 - .12 * abs(i - 1.2)
        q = [f(.068, .008, z), f(.068 + .035 * l, -.002, z), f(.072 + .032 * l, -.03, z), f(.05, -.042 * l, z), f(.032, -.034, z)]
        m.shape(part, lambda: m.tube([U(*p) for p in q], [.0112, .0112, .0105, .0098, .008], 'Ninja', SKIN if i % 1 == 0 else HIDE, seg=7, smooth_path=2, alpha=.2), .2)
    q = [f(.02, .0, .036), f(.045, -.022, .045), f(.066, -.044, .03), f(.07, -.05, .008)]
    m.shape(part, lambda: m.tube([U(*p) for p in q], [.0135, .0125, .011, .0085], 'Ninja', SKIN, seg=7, smooth_path=2, alpha=.2), .2)


def leg(m, s, side):
    part = 'Leg' + side
    m.skin(part, [(s * .07, .99, 0, .075, .09), (s * .09, .9, 0, .094, .108), (s * .098, .78, .004, .098, .108), (s * .102, .64, .008, .096, .102), (s * .102, .53, .012, .092, .098), (s * .1, .445, .008, .084, .088), (s * .1, .405, .004, .056, .058)], CLOTH, SOFT, 18, .06, 11 + s)
    # Wrapped from the knee down, over split-toed boots
    m.skin(part, [(s * .1, .43, .006, .056, .058), (s * .1, .34, -.008, .057, .062), (s * .1, .22, -.014, .046, .05), (s * .1, .12, -.012, .038, .042), (s * .1, .075, -.01, .04, .045)], '#2f3240', SOFT, 14, .015, 13)
    for i, y in enumerate((.405, .355, .305, .255, .205, .155, .115)):
        w = np.interp(y, (.075, .12, .22, .34, .43), (.043, .041, .049, .06, .059))
        m.skin(part, [(s * .1, y - .02, -.01, w, w * 1.07), (s * .1 + .004, y - .003, -.01, w + .0045, w * 1.07 + .0045), (s * .1, y + .018, -.01, w, w * 1.07)], TRIM if i in (0, 6) else '#3a3e4d', SOFT, 14, 0, 9, .9 if i in (0, 6) else 0, 1, (False, False))
    m.skin(part, [(s * .1, .05, -.066, .026, .022), (s * .1, .055, -.045, .037, .046), (s * .1, .058, .0, .039, .05), (s * .101, .045, .06, .043, .037), (s * .103, .032, .11, .045, .026), (s * .104, .026, .148, .036, .018), (s * .104, .024, .162, .018, .01)], DIM, DULL, 14, 0, 9, up=(0, 1, 0))
    m.skin(part, [(s * .1, .008, -.062, .028, .008), (s * .1, .008, .0, .038, .008), (s * .103, .008, .1, .046, .008), (s * .104, .008, .152, .032, .008)], HIDE, DULL, 12, 0, 9, up=(0, 1, 0))
    m.shape(part, lambda: m.ball(U(s * .1, .505, .1), (.036, .016, .042), 'Ninja', HIDE, seg=10, alpha=SHINE), SHINE)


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
