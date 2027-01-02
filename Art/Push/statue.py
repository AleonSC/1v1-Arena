"""The golden monkey, as a formula: how far any spot is from its surface, and what it is made of there.

y is up, the foot stands on 0. It looks both ways: whoever sits at either end sees its face, so only z >= 0 is described.
The foot and the body have to fit Statue* in Assets/Scripts/Scenarios/Pushover/Sim/Rules.cs.
"""
import numpy as np
from scipy import ndimage
from skimage import measure

GOLD, EYE, RUBY, DARK, TOOTH = 0, 1, 2, 3, 4


def v(*a):
    return np.array(a, dtype=np.float32)


def length(x, y, z):
    return np.sqrt(x * x + y * y + z * z)


def ball(p, at, r):
    """r: one number, or three for an egg."""
    r = np.broadcast_to(np.asarray(r, np.float32), 3)
    x, y, z = [(p[k] - at[k]) / r[k] for k in range(3)]
    k0 = length(x, y, z)
    k1 = length(x / r[0], y / r[1], z / r[2])
    return k0 * (k0 - 1) / np.maximum(k1, 1e-6)


def limb(p, a, b, ra, rb):
    a, b = v(*a), v(*b)
    d = b - a
    t = np.clip(sum((p[k] - a[k]) * d[k] for k in range(3)) / float(d @ d), 0, 1)
    return length(*[p[k] - a[k] - d[k] * t for k in range(3)]) - (ra + (rb - ra) * t)


def post(p, low, high, r, soft=0.03):
    """A round one, standing."""
    dx = np.sqrt(p[0] ** 2 + p[2] ** 2) - r + soft
    dy = np.abs(p[1] - (low + high) / 2) - (high - low) / 2 + soft
    return np.sqrt(np.maximum(dx, 0) ** 2 + np.maximum(dy, 0) ** 2) + np.minimum(np.maximum(dx, dy), 0) - soft


def ring(p, y, r, thick):
    return np.sqrt((np.sqrt(p[0] ** 2 + p[2] ** 2) - r) ** 2 + (p[1] - y) ** 2) - thick


def beads(p, y, r, n, size):
    a = np.arctan2(p[2], p[0])
    step = 2 * np.pi / n
    a = (a + step / 2) % step - step / 2
    out = np.sqrt(p[0] ** 2 + p[2] ** 2)
    return length(out * np.cos(a) - r, p[1] - y, out * np.sin(a)) - size


def disc(p, at, way, r, thick, soft=0.02):
    way = v(*way) / np.linalg.norm(way)
    q = [p[k] - at[k] for k in range(3)]
    up = sum(q[k] * way[k] for k in range(3))
    out = np.sqrt(np.maximum(sum(q[k] ** 2 for k in range(3)) - up * up, 0)) - r + soft
    up = np.abs(up) - thick + soft
    return np.sqrt(np.maximum(out, 0) ** 2 + np.maximum(up, 0) ** 2) + np.minimum(np.maximum(out, up), 0) - soft


def join(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0) / k
    return np.minimum(a, b) - h * h * k * 0.25


class Shape:
    """What is added and carved away, one after the other. What isn't gold is a body of its own, so that its rim is sharp."""

    def __init__(self):
        self.d, self.other = None, {}

    def add(self, d, k=0.0, of=GOLD):
        if of != GOLD:
            self.other[of] = np.minimum(self.other[of], d) if of in self.other else d
        elif self.d is None:
            self.d = d
        else:
            self.d = join(self.d, d, k) if k > 0 else np.minimum(self.d, d)

    def carve(self, d, k=0.02):
        self.d = -join(-self.d, d, k)


def monkey(p):
    x, y, z = p
    s = np.abs(x)
    q = (s, y, np.abs(z))
    m = Shape()

    # What it sits on: two steps, a band of rubies between them
    m.add(post(p, 0.0, 0.20, 1.15, 0.05))
    m.add(post(p, 0.10, 0.46, 1.02, 0.02))
    m.add(post(p, 0.40, 0.56, 1.10, 0.05))
    m.add(beads(p, 0.305, 1.03, 22, 0.062), 0.0, RUBY)
    m.add(ring(p, 0.56, 0.93, 0.045), 0.02)
    m.add(post(p, 0.5, 0.70, 0.80, 0.08), 0.05)

    # Body
    b = Shape()
    b.add(ball(q, (0, 1.16, 0), (0.60, 0.56, 0.54)))
    b.add(ball(q, (0, 1.52, 0), (0.47, 0.36, 0.38)), 0.20)
    b.add(ball(q, (0, 1.10, 0.36), (0.40, 0.40, 0.24)), 0.12)
    # Legs, crossed in front
    b.add(limb(q, (0.30, 0.84, 0.18), (0.68, 0.82, 0.40), 0.24, 0.18), 0.10)
    b.add(limb(q, (0.68, 0.82, 0.40), (0.24, 0.74, 0.66), 0.17, 0.12), 0.05)
    for t in range(4):
        b.add(ball(q, (0.30 - t * 0.085, 0.73 - 0.005 * t, 0.77 + 0.012 * t), (0.050, 0.055, 0.085)), 0.025)
    # Arms, one pair for either side, and what they hold
    b.add(ball(q, (0.50, 1.60, 0.02), (0.21, 0.20, 0.22)), 0.10)
    b.add(limb(q, (0.52, 1.58, 0.05), (0.72, 1.22, 0.24), 0.15, 0.115), 0.06)
    b.add(limb(q, (0.72, 1.22, 0.24), (0.36, 1.16, 0.62), 0.115, 0.085), 0.03)
    m.add(b.d, 0.04)
    m.add(disc(q, (0, 1.22, 0.63), (0, 0.22, 1), 0.34, 0.055))
    m.carve(np.abs(disc(q, (0, 1.235, 0.70), (0, 0.22, 1), 0.265, 0.05)) - 0.012, 0.012)
    m.add(disc(q, (0, 1.225, 0.68), (0, 0.22, 1), 0.15, 0.055, 0.04), 0.0, RUBY)
    for t in range(4):
        a = -0.5 + t * 0.33
        m.add(limb(q, (0.385, 1.16 + 0.075 * (t - 1.2), 0.66), (0.27 - 0.01 * t, 1.17 + 0.082 * (t - 1.2), 0.715), 0.046, 0.040), 0.018)

    # Collar
    m.add(ring(p, 1.80, 0.36, 0.055), 0.02)
    m.add(beads(p, 1.735, 0.415, 18, 0.045), 0.012)

    # Head
    h = Shape()
    h.add(ball(q, (0, 2.27, 0), (0.55, 0.49, 0.48)))
    h.add(ball(q, (0.17, 2.36, 0.30), (0.225, 0.225, 0.20)), 0.06)          # round the eyes
    h.add(ball(q, (0, 2.06, 0.38), (0.36, 0.245, 0.255)), 0.05)             # muzzle
    h.add(limb(q, (0.0, 2.505, 0.475), (0.30, 2.52, 0.37), 0.045, 0.05), 0.05)  # brow
    h.add(ball(q, (0, 2.225, 0.585), (0.085, 0.055, 0.06)), 0.04)            # nose
    m.add(h.d, 0.04)
    m.carve(ball(q, (0.036, 2.215, 0.65), (0.020, 0.026, 0.045)), 0.012)
    # A wide smile: a half moon, dark inside, with one row of teeth at the top
    bow = 2.085 + 0.75 * x * x
    deep = 0.165 * np.sqrt(np.maximum(1 - (x / 0.27) ** 2, 0))
    front = 0.40 - q[2]
    smile = np.maximum(np.maximum(y - bow, bow - deep - y), np.maximum(s - 0.27, front))
    m.carve(smile, 0.022)
    m.add(np.maximum(np.maximum(smile - 0.02, h.d + 0.045), front), 0.0, DARK)
    tooth = np.maximum(np.maximum(y - bow - 0.012, bow - np.minimum(deep, 0.062) - y), np.maximum(s - 0.27, front))
    m.add(np.maximum(tooth, h.d + 0.018), 0.0, TOOTH)
    # Eyes
    m.carve(ball(q, (0.172, 2.36, 0.492), 0.112), 0.02)
    m.add(ball(q, (0.172, 2.36, 0.455), 0.104), 0.0, EYE)
    m.add(ball(q, (0.158, 2.352, 0.515), (0.052, 0.066, 0.049)), 0.0, DARK)
    m.add(ball(q, (0.180, 2.384, 0.552), 0.017), 0.0, TOOTH)
    # Ears
    m.add(disc(q, (0.63, 2.30, 0), (0.12, 0, 1), 0.225, 0.075, 0.05), 0.05)
    m.carve(ball(q, (0.655, 2.30, 0.115), (0.135, 0.145, 0.075)), 0.04)

    # Crown
    m.add(post((x, y, z), 2.60, 2.755, 0.415, 0.03))
    m.add(ring(p, 2.625, 0.425, 0.035), 0.01)
    m.add(beads(p, 2.69, 0.42, 14, 0.042), 0.0, RUBY)
    a = np.arctan2(z, x)
    step = 2 * np.pi / 8
    a = (a + step / 2) % step - step / 2
    out = np.sqrt(x * x + z * z)
    tall = np.clip((y - 2.72) / 0.21, 0, 1)
    spike = np.maximum(np.maximum(np.abs(out - 0.385) - 0.032, np.abs(a) * out - 0.135 * (1 - tall)), np.maximum(2.72 - y, y - 2.95))
    m.add(spike * 0.8, 0.02)
    m.carve(post(p, 2.765, 3.2, 0.335, 0.02), 0.02)
    m.add(beads(p, 2.955, 0.385, 8, 0.046), 0.01)
    m.add(ball(p, (0, 2.74, 0), (0.33, 0.13, 0.33)), 0.0, RUBY)
    return m


def field(step, lo, hi):
    lo, hi = v(*lo), v(*hi)
    n = np.ceil((hi - lo) / step).astype(int) + 1
    return np.meshgrid(*[lo[k] + np.arange(n[k], dtype=np.float32) * step for k in range(3)], indexing='ij'), lo


def skin(d, lo, step, faces):
    """The surface of a body, with fewer corners where it is flat: at, way, tris."""
    at, tris, _, _ = measure.marching_cubes(d, 0.0)
    import bpy
    me = bpy.data.meshes.new('m')
    me.from_pydata(at.tolist(), [], tris[:, ::-1].tolist())
    ob = bpy.data.objects.new('m', me)
    bpy.context.scene.collection.objects.link(ob)
    mod = ob.modifiers.new('d', 'DECIMATE')
    mod.ratio = min(1.0, faces / len(tris))
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    at = np.array([q.co for q in ev.vertices], np.float32)
    tris = np.array([list(f.vertices) for f in ev.polygons], np.int32)
    bpy.data.objects.remove(ob)

    way = np.stack([ndimage.map_coordinates(g, at.T, order=1) for g in np.gradient(ndimage.gaussian_filter(d, 0.8))], 1)
    way /= np.linalg.norm(way, axis=1, keepdims=True) + 1e-9
    # Which way the triangles wind, so that Unity sees their front
    a, b, c = at[tris[:, 0]], at[tris[:, 1]], at[tris[:, 2]]
    flat = np.cross(b - a, c - a)
    if (np.sum(flat * way[tris[:, 0]], 1) < 0).mean() < 0.5:
        tris = tris[:, ::-1]
    return at * step + lo, way.astype(np.float32), tris


def openness(at, way, d, lo, step):
    """How much sky a spot sees: how far off the surface is, going outwards in a few directions."""
    at = (at - lo) / step
    rng = np.random.default_rng(1)
    dirs = rng.normal(size=(48, 3)); dirs /= np.linalg.norm(dirs, axis=1, keepdims=True)
    see = np.zeros(len(at)); all_ = np.zeros(len(at))
    for w in dirs:
        face = way @ w
        on = face > 0.05
        hid = np.zeros(len(at), bool)
        for far in (0.05, 0.10, 0.17, 0.27, 0.42, 0.62):
            q = at + way * 1.2 + w * (far / step)
            hid |= ndimage.map_coordinates(d, q.T, order=1, mode='nearest') < 0.0
        see += np.where(on & ~hid, face, 0); all_ += np.where(on, face, 0)
    return (see / np.maximum(all_, 1e-6)).astype(np.float32)


def make(step=0.0125, faces=31000):
    """at, way, open (how much sky it sees), of (what it is made of), tris"""
    p, lo = field(step, (-1.22, -0.06, -1.22), (1.22, 3.08, 1.22))
    m = monkey(p)
    bodies = [(GOLD, *skin(m.d, lo, step, faces)), (RUBY, *skin(m.other[RUBY], lo, step, 6000))]
    # The face, twice as fine, and once more for the other side
    q, low = field(step / 2, (-0.34, 1.86, 0.36), (0.34, 2.56, 0.78))
    face = monkey(q)
    for of, n in ((EYE, 1400), (DARK, 1800), (TOOTH, 1600)):
        at, way, tris = skin(face.other[of], low, step / 2, n)
        for turn in (1, -1): bodies.append((of, at * (turn, 1, turn), way * (turn, 1, turn), tris))
    ats, ways, opens, kinds, all_, n = [], [], [], [], [], 0
    for of, at, way, tris in bodies:
        at, way = at.astype(np.float32), way.astype(np.float32)
        ats.append(at); ways.append(way); opens.append(openness(at, way, m.d, lo, step)); kinds.append(np.full(len(at), of, np.uint8)); all_.append(tris + n); n += len(at)
    return tuple(np.concatenate(k) for k in (ats, ways, opens, kinds, all_))


if __name__ == '__main__':
    import sys, time
    t = time.time()
    at, way, open_, kind, tris = make(*(float(sys.argv[2]), int(sys.argv[3])) if len(sys.argv) > 3 else ())
    print(len(at), 'corners', len(tris), 'triangles', at.min(0), at.max(0), round(time.time() - t, 1), 's')
    np.savez(sys.argv[1], at=at, way=way, open=open_, kind=kind, tris=tris)
