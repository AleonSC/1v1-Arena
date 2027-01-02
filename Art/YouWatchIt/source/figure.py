"""The thing that only moves while nobody's looking, and your own two hands with the padlock. Blender's axes, metres, everybody faces -y."""
import os, sys, math, random
HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.join(HERE, '../..')
os.environ['SHOTGUN_WORK'] = os.environ['QUIET_WORK'] = os.environ.get('WATCH_WORK', '/tmp/watch')  # folk.py and stage.py are Shotgun's, tube() and ball() Quiet Please's
sys.path.insert(0, os.path.join(ART, 'Shotgun/source')); sys.path.insert(0, os.path.join(ART, 'QuietPlease/source'))
from library import *
from skimage.measure import marching_cubes
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = folk.WORK
V3 = lambda *a: np.array(a, float)


def lathe(prof, c, n=40, m=(.35, 0, 0, 0), smooth=True):
    """(height, radius) turned round the z axis. c: a colour, or one for each step."""
    a = np.arange(n) / n * 2 * np.pi; P = np.array(prof, float); V = np.concatenate([np.stack([np.cos(a) * max(r, 1e-4), np.sin(a) * max(r, 1e-4), a * 0 + z], 1) for z, r in P]); F, C = [], []; c = [c] * (len(P) - 1) if isinstance(c, str) else c
    for i in range(len(P) - 1):
        for j in range(n): p, q, r, s = i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j; F += [(p, q, r), (p, r, s)]; C += [rgb(c[i])] * 2
    return Part(V, F, np.array(C), m, smooth)


def smin(a, b, k): h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b + (a - b) * h - k * h * (1 - h)
def smax(a, b, k): return -smin(-a, -b, k)


class Clay:
    """Soft shapes that run into each other, then a skin over them."""
    def __init__(s, lo, hi, step): s.lo = np.array(lo, float); n = np.ceil((np.array(hi) - s.lo) / step).astype(int) + 1; s.step = step; g = [s.lo[i] + np.arange(n[i]) * step for i in range(3)]; s.P = np.stack(np.meshgrid(*g, indexing='ij'), -1).astype(np.float32); s.d = np.full(s.P.shape[:3], 9., np.float32)
    def cone(s, a, b, ra, rb, k=.01, flat=None):
        """A rounded rod from a to b. flat: (direction, how much thinner that way)."""
        a, b = np.array(a, np.float32), np.array(b, np.float32); q = s.P - a; ab = b - a; t = np.clip(q @ ab / (ab @ ab + 1e-9), 0, 1); w = q - t[..., None] * ab
        if flat: u = np.array(flat[0], np.float32); u /= np.linalg.norm(u); w = w + (w @ u)[..., None] * u * (1 / flat[1] - 1)
        s.add(np.linalg.norm(w, axis=-1) - (ra + (rb - ra) * t), k); return s
    def egg(s, c, r, k=.01, cut=False, tilt=None):
        q = s.P - np.array(c, np.float32); q = q @ np.array(tilt, np.float32) if tilt is not None else q; r = np.array(r, np.float32); d = (np.linalg.norm(q / r, axis=-1) - 1) * r.min()
        if cut: s.d = smax(s.d, -d, k)
        else: s.add(d, k)
        return s
    def add(s, d, k): s.d = smin(s.d, d, k) if k else np.minimum(s.d, d)
    def skin(s, paint, m=(.4, 0, 0, 0), bump=None):
        lim = s.step * .14; s.d = np.where(np.abs(s.d) < lim, np.where(s.d < 0, -lim, lim), s.d)  # no slivers
        v, f, n, _ = marching_cubes(s.d, 0, spacing=(s.step,) * 3); q = np.rint(v / (s.step * .02)).astype(np.int64); _, i, j = np.unique(q, axis=0, return_index=True, return_inverse=True); v, f = v[i] + s.lo, j.ravel()[f]; f = f[(f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2])][:, ::-1]; t = v[f]; fn = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); mid = t.mean(1)
        g = np.stack([np.gradient(s.d, axis=i) for i in range(3)], -1); i = np.clip(np.rint((mid - s.lo) / s.step).astype(int), 0, np.array(s.d.shape) - 1)
        if (g[tuple(i.T)] * fn).sum(1).mean() < 0: f = f[:, ::-1]
        if bump is not None: nn = np.zeros_like(v); t = v[f]; fn = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); [np.add.at(nn, f[:, j], fn) for j in range(3)]; nn /= np.linalg.norm(nn, axis=1, keepdims=True) + 1e-9; v = v + nn * bump(v)[:, None]
        mid = v[f].mean(1); c = rgb(paint) if isinstance(paint, str) else paint(mid); mm = np.broadcast_to(np.array(m(mid) if callable(m) else m, float), (len(f), 4)); return Part(v, f, c, mm, True)


def wob(p, f, seed, octs=3):
    r = np.random.RandomState(seed); o = 0; a = 1
    for _ in range(octs):
        q = 0
        for _ in range(4): d = r.normal(size=3); d /= np.linalg.norm(d); q = q + np.sin((p @ d) * f + r.uniform(0, 6.3))
        o = o + a * q / 4; a *= .52; f *= 1.93
    return o


def frame(wrist, out, back):
    """Turns (across, along the fingers, out of the back of the hand) into places."""
    y = np.array(out, float); y /= np.linalg.norm(y); z = np.array(back, float); z -= y * (z @ y); z /= np.linalg.norm(z); x = np.cross(y, z); return np.stack([x, y, z], 1), np.array(wrist, float)


def hand(wrist, out, back, left=False, curl=((.2, .3, .2),) * 4, thumb=(.5, .2, .3), spread=.10, big=1.0, paint='#e0ad88', m=(.45, 0, 0, 0), slim=1.0, long=1.0, step=.0016, nails=None):
    """curl: pinky to index, how far each joint bends. thumb: out to the side, across the palm, how bent. long: fingers only."""
    R, w = frame(wrist, out, back); sx = 1 if left else -1; to = lambda p: R @ (np.array(p, float) * V3(sx, 1, 1) * big) + w; C, tips = [], []
    C.append((V3(0, -.03, 0), V3(0, .012, 0), .024 * slim, .024 * slim, .02)); base = [(-.033, .080, .0), (-.011, .089, .003), (.012, .092, .003), (.034, .087, .0)]
    for i, b in enumerate(base): C.append((V3(b[0] * .55, .012, 0), V3(*b), .0155 * slim, .0118 * slim, .016))
    C.append((V3(.018, .018, -.008), V3(.026, .050, -.012), .016 * slim, .013 * slim, .016)); L = [(.033, .020, .018), (.040, .025, .020), (.044, .028, .021), (.039, .023, .020)]; W = (.0078, .0088, .0091, .0089)
    for i, b in enumerate(base):
        p, a, s = V3(*b), 0, (i - 1.5) * spread * 1.4
        for j in range(3): a += curl[i][j] * 1.57; d = V3(math.sin(s) * math.cos(a), math.cos(s) * math.cos(a), -math.sin(a)); q = p + d * L[i][j] * long; r = W[i] * slim * (1 - .09 * j); C.append((p, q, r * (1.10 if j else 1.14), r * .93, .004)); last = (p, q, d, r); p = q
        tips.append(last)
    p = V3(.026, .022, -.008); a, b, c = thumb; d = V3(math.sin(a * 1.57) * math.cos(b), math.cos(a * 1.57) * math.cos(b), -math.sin(b * 1.57)); d /= np.linalg.norm(d)
    for j, l in enumerate((.040, .032, .026)):
        q = p + d * l * (long if j else 1); r = (.0135, .0108, .0100)[j] * slim; C.append((p, q, r, r * .90, .010 if j == 0 else .004)); last = (p, q, d, r); p = q; d = d + V3(-c * .55, c * .35, -c * .25); d /= np.linalg.norm(d)
    tips.append(last); hand.grip = (to(tips[3][1]) + to(tips[4][1])) / 2; hand.gap = np.linalg.norm(to(tips[3][1]) - to(tips[4][1])); P = np.array([to(x) for q in C for x in q[:2]]); lo, hi = P.min(0) - .035 * big, P.max(0) + .035 * big; cl = Clay(lo, hi, step * big)
    for a, b, ra, rb, k in C: cl.cone(to(a), to(b), ra * big, rb * big, k * big, flat=(R[:, 2], .78) if k >= .016 and ra > .02 * slim else None)
    o = [cl.skin(paint, m)]
    if nails:
        for a, b, d, r in tips: up = V3(0, 0, 1) - d * d[2]; up /= np.linalg.norm(up) + 1e-9; c = (b - d * .002 + up * r * .62); o.append(ball((0, 0, 0), (r * .66 * big, r * .95 * big, r * .42 * big), nails, (.2, 0, 0, 0), 12).at(np.array(move(*to(c))) @ np.block([[np.stack(frame((0, 0, 0), R @ (d * V3(sx, 1, 1)), R @ (up * V3(sx, 1, 1)))[0].T, 1), np.zeros((3, 1))], [np.zeros((1, 3)), np.ones((1, 1))]])))
    return join(o)


OPEN = ((.06, .10, .06), (.02, .12, .08), (-.02, .14, .10), (.03, .10, .08))  # reaching for you
LOOSE = ((.35, .35, .2), (.28, .32, .2), (.2, .28, .18), (.1, .2, .15))


def padlock(body='#c9962f', shackle='#cfd6da', k=1.0, hole='#120d08', opened=0.):
    """opened: 0 to 1, up first and then round. Faces -y, its middle in the origin, 9 cm wide."""
    br, st = (.24, .95, 0, 0), (.16, .95, 0, 0); c = Clay((-.06, -.03, -.055), (.06, .03, .045), .0011); q = np.abs(c.P) - np.array([.037, .010, .031]); c.d = np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(q.max(-1), 0) - .008
    for z in (-.020, .024): r = np.abs(c.P[..., 2] - z); c.d = smax(c.d, -(np.hypot(r, np.minimum(c.d, 0)) - .0016), .001)
    o = [c.skin(body, br), tube([(-.026, 0, .03), (-.026, 0, .062), (-.019, 0, .082), (0, 0, .091), (.019, 0, .082), (.026, 0, .062), (.026, 0, .03)], [.0072] * 7, shackle, 16, 7, st).at(move(.026, 0, .030 * min(1, opened * 2)) @ rot('z', -38 * max(0, opened * 2 - 1)) @ move(-.026, 0, 0) if opened else np.eye(4))]
    o += [lathe([(0, 0), (0, .0165), (.003, .0165), (.0045, .0145), (.0045, 0)], '#e2b552', 36, br).at(move(0, -.0185, -.002) @ rot('x', 90)), ball((0, -.0222, .003), (.0052, .0024, .0052), hole, (.9, 0, 0, 0), 16), B(-.0022, .0022, -.0242, -.0205, -.0115, .002, hole, (.9, 0, 0, 0))]
    return join(o).at(size(k))


def chain(path, k=1.0, c='#aab2b6'):
    """Links along a path, every other one on its edge."""
    t = tube(path, [.001] * len(path), c, 3, 24).v[:-2:3]; s_ = np.r_[0, np.cumsum(np.linalg.norm(np.diff(t, axis=0), axis=1))]; n = int(s_[-1] / (.0175 * k)); o = []; a = np.linspace(0, 2 * np.pi, 15); ring_ = tube([(.0068 * k * math.cos(q), .0128 * k * math.sin(q), 0) for q in a], [.0028 * k] * 15, c, 7, 1, (.22, .95, 0, 0))
    for i in range(n): u = (i + .5) / n * s_[-1]; p = V3(*[np.interp(u, s_, t[:, j]) for j in range(3)]); q = V3(*[np.interp(u + .004, s_, t[:, j]) for j in range(3)]); R, _ = frame((0, 0, 0), q - p, (0, .3, 1) if abs((q - p)[2]) < .0036 else (0, 1, 0)); M = np.eye(4); M[:3, :3] = R; o.append(ring_.at(np.array(move(*p)) @ M @ rot('y', 90 * (i % 2) + 12)))
    return join(o)


def yours(at=(-.035, .50, 1.412), skin='#e0ad88', sleeve='#2f78d6', cuff='#2561b4', lock=None, big=.98, m=(.5, 0, 0, 0), nails='#efc4a8', wool=.8, step=.0016, turn=(0, 0, 0), opened=0., arms_=False, inside='#173f78', grip='#b3282c'):
    """Your own hands, as you see them: the left one holds the padlock, the right one works the pick. turn: that hand and the pick turned round the keyhole, in degrees. Without arms they float, in a pair of cuffs."""
    x, y, z = at; o = [(lock or padlock(k=big, opened=opened)).at(move(*at) @ rot('z', -7) @ rot('x', -16))]
    ld, rd = V3(.50, .66, .56), V3(-.60, .55, .42); lw, rw = V3(x - .116, y - .068, z - .108), V3(x + .165, y - .130, z - .090)
    o.append(hand(lw, ld, (-.84, .46, .10), True, ((.34, .5, .35), (.32, .5, .35), (.30, .5, .35), (.28, .45, .3)), (.24, .50, .22), .05, .98, skin, m, step=step, nails=nails))
    rh = hand(rw, rd, (.50, -.30, .80), False, ((.66, .75, .45), (.60, .75, .45), (.46, .72, .42), (.55, .50, .30)), (.20, .70, .10), .02, .98, skin, m, step=step, nails=nails); g = V3(x + .062, y - .074, z - .026); go = g - hand.grip; rw = rw + go; right = [rh.at(move(*go))]  # its thumb and finger have the pick
    st = (.14, .95, 0, 0); tip = V3(x + .002, y - .028, z - .006); e = (g - tip) * 1.0; e = e / np.linalg.norm(e); l = np.linalg.norm(g - tip); q = tip + e * (l + .085); a = tip + e * (l - .034); right += [tube([tip, tip + e * .03, a], [.0016, .0024, .0030], '#e4eaee', 10, 5, st), tube([a, a + e * .006, q - e * .006, q], [.0042, .0060, .0066, .0042], grip, 14, 4, (.25, 0, 0, 0))]
    top = V3(x, y + .012, z + .083 * big); o.append(chain([(x - .20, y + .17, 1.245), (x - .11, y + .12, 1.285), (x - .045, y + .055, z + .030), top, (x + .045, y + .055, z + .030), (x + .11, y + .12, 1.285), (x + .20, y + .17, 1.245)]))
    def arm(w, d, e):
        d = np.array(d, float); d /= np.linalg.norm(d)
        if not arms_:
            c = lathe([(.006, .0285), (.009, .0325), (.005, .0365), (-.045, .0385), (-.060, .0400), (-.066, .0385), (-.066, .0330), (-.050, .0320), (-.050, 0)], [cuff] * 2 + [sleeve] + [cuff] * 2 + [inside] * 3, 120, (wool, 0, 0, 0)); a = np.arctan2(c.v[:, 1], c.v[:, 0]); c.v = c.v * (1 + .012 * np.sin(a * 30))[:, None] ** V3(1, 1, 0); M = np.eye(4); M[:3, :3] = np.stack([*frame((0, 0, 0), np.cross(d, V3(0, 0, 1)), d)[0].T], 1); return c.at(np.array(move(*w)) @ M)
        cu = Clay(np.minimum(w, e) - .12, np.maximum(w, e) + .12, .0035); cu.cone(w - d * .018, e, .041, .058, 0); cu.cone(w + d * .004, w - d * .024, .035, .036, .006); cuff_ = lambda p: np.where((((p - w) @ d) > -.030)[:, None], rgb(cuff), rgb(sleeve)) * (1 + .05 * np.sin(((p - w) @ np.cross(d, V3(0, 0, 1))) * 900))[:, None]; return cu.skin(cuff_, (wool, 0, 0, 0), lambda p: wob(p, 26, 5) * .0045)
    o.append(arm(lw, ld, lw + V3(-.25, -.12, -.10))); right.append(arm(rw, rd, rw + V3(.18, -.15, -.12))); T = np.array(move(*tip)) @ rot('x', turn[0]) @ rot('y', turn[1]) @ rot('z', turn[2]) @ move(*-tip); return join(o + [join(right).at(T)])


def head(kind='egg', skin='#e9b896', m=(.28, 0, 0, 0), step=.0016, seam=None):
    """Its middle is in the origin. 'mom' has a painted smile, 'sleek' only the idea of a face, 'egg' none."""
    c = Clay((-.12, -.15, -.20), (.12, .14, .15), step); X, Y, Z = c.P[..., 0], c.P[..., 1], c.P[..., 2]
    c.egg((0, .012, .030), (.076, .096, .092), .03); c.egg((0, -.022, -.045), (.058, .068, .078), .05); c.cone((0, .012, -.07), (0, .02, -.19), .050, .049, .03)
    if kind != 'egg':
        c.egg((0, -.062, -.098), (.020, .018, .016), .024); c.egg((0, -.045, -.060), (.050, .042, .045), .03)  # chin, jaw
        for k in (-1, 1): c.egg((k * .031, -.094, .003), (.022, .015, .014), .018, True); c.egg((k * .040, -.060, -.030), (.022, .022, .018), .025); c.cone((k * .012, -.083, .024), (k * .044, -.070, .026), .010, .008, .016)
        c.cone((0, -.086, .016), (0, -.109, -.024), .0066, .0098, .012); c.egg((0, -.103, -.029), (.0135, .009, .0065), .007)
        if kind == 'mom':
            for k in (-1, 1): c.egg((k * .031, -.077, .004), (.0165, .0125, .0105), .003); c.cone((0, -.096, -.0545), (k * .024, -.083, -.0490), .0062, .0030, .005); c.cone((0, -.094, -.0640), (k * .021, -.083, -.0530), .0068, .0030, .005); c.egg((k * .077, .012, -.008), (.009, .019, .027), .006)
        else: c.cone((-.014, -.091, -.056), (.014, -.091, -.056), .0062, .0062, .008); c.cone((-.011, -.090, -.066), (.011, -.090, -.066), .0066, .0066, .007); [c.egg((k * .077, .012, -.008), (.009, .019, .027), .006) for k in (-1, 1)]
    def mom(p):
        x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2]; o = np.tile(rgb(skin), (len(p), 1)); f = y < -.045
        def dab(on, col, a=1.): a = (np.asarray(on, float) * a)[:, None]; o[:] = o * (1 - a) + rgb(col) * a
        dab(f * np.exp(-(((x - .043) / .017) ** 2 + ((z + .032) / .014) ** 2)), '#f0705e', .75)
        e = ((x - .031) / .0165) ** 2 + ((z - .004) / .0098) ** 2; dab(f & (e < 1.32) & (z > .004), '#16100f'); dab(f & (x > .044) & (x < .054) & (np.abs(z - .008 - (x - .044) * .55) < .0016), '#16100f'); dab(f & (e < .92), '#fbfaf4'); i = np.hypot(p[:, 0] - np.sign(p[:, 0]) * .0310, z - .0045); dab(f & (i < .0076), '#2c6fb8'); dab(f & (i < .0042), '#0a0a0c'); dab(f & (np.hypot(p[:, 0] - np.sign(p[:, 0]) * .031 - .0026, z - .0075) < .0016), '#ffffff'); dab(f & (x > .012) & (x < .050) & (np.abs(z - (.0285 + .0075 * np.sin((x - .012) / .038 * 2.5))) < .0021 * (1.25 - (x - .012) / .05)), '#5a3316')
        top = -.0478 - .0016 * np.cos(x * 250) + np.clip(x - .010, 0, 1) * .25; low = -.0712 + x * x * 26; lip = f & (x < .0262) & (z < top) & (z > low); dab(lip, '#c8141e'); tee = lip & (x < .0195) & (z < -.0535 + x * .16) & (z > -.0628 + x * x * 17); dab(tee, '#fffdf2'); return o
    def plain(p):
        o = np.tile(rgb(skin), (len(p), 1))
        if seam: q = np.minimum(np.abs(p[:, 0]), np.abs(p[:, 2] - .0 - .18 * np.abs(p[:, 0]))); o = np.where((q < .0011)[:, None], rgb(seam), o)
        return o
    return c.skin(mom if kind == 'mom' else plain, m)


# where its joints are, with one arm out for you
LUNGE = dict(hip=(0, .03, .98), waist=(.00, -.02, 1.14), chest=(-.01, -.07, 1.36), neck=(-.01, -.10, 1.53), head=((-.015, -.155, 1.685), 6, 14, 8), sr=(-.185, -.10, 1.455), er=(-.275, -.36, 1.395), wr=(-.205, -.605, 1.475), rout=(.10, -.90, .42), rback=(-.15, .42, .9), sl=(.170, -.06, 1.465), el=(.335, -.16, 1.235), wl=(.275, -.410, 1.315), lout=(-.18, -.72, .66), lback=(.25, .66, .7), kr=(-.10, -.20, .53), ar=(-.11, -.20, .09), kl=(.105, .06, .52), al=(.12, .30, .13))


def turned(x, neck, rx, ry, rz): n = np.array(neck, float); return np.array(move(*n)) @ rot('z', rz) @ rot('y', ry) @ rot('x', rx) @ move(*(np.array(x, float) - n))


def limb(a, b, ra, rb, paint, m, mid=None, step=.003):
    """One piece of an arm or a leg, with a muscle in it."""
    a, b = np.array(a, float), np.array(b, float); R = max(ra, rb, mid or 0) + .012; c = Clay(np.minimum(a, b) - R, np.maximum(a, b) + R, step)
    if mid: q = a + (b - a) * .36; c.cone(a, q, ra, mid, 0); c.cone(q, b, mid, rb, .012)
    else: c.cone(a, b, ra, rb, 0)
    return c.skin(paint, m)


def trunk(J, paint, m, wide=1.0, bust=0.0, step=.0035, puff=0.0, belt=.0, low=.90):
    """From the hips to the neck."""
    h, w, c, n, sr, sl = [np.array(J[k], float) for k in ('hip', 'waist', 'chest', 'neck', 'sr', 'sl')]; k = Clay((-.34, -.36, low - .08), (.34, .24, 1.58), step); f = V3(0, 1, 0)
    k.cone(h + V3(-.055, 0, -.02), h + V3(.055, 0, -.02), .118 + puff, .118 + puff, .05, (f, .82)); k.cone(w + V3(-.035, 0, 0), w + V3(.035, 0, 0), .088 + puff - belt, .088 + puff - belt, .08, (f, .86)); k.cone(c + V3(-.060 * wide, .0, -.02), c + V3(.060 * wide, .0, -.02), .118 + puff, .118 + puff, .08, (f, .84)); k.cone(sr * .88 + c * .12 + V3(0, 0, -.01), sl * .88 + c * .12 + V3(0, 0, -.01), .058 + puff, .058 + puff, .05)
    if bust: [k.egg(c + V3(x * .068, -.085, .0), (.058, .050, .055), .03) for x in (-1, 1)]
    k.cone(c + V3(0, .01, .10), n, .060 + puff * .5, .049 + puff * .4, .03); return k.skin(paint, m)


def dummy(linen='#cdbb98', wood='#8a5630', shine=.38, pose=None):
    """A tailor's dummy that somebody has given arms. It has no legs, only a stand."""
    J = {**LUNGE, 'head': ((-.02, -.165, 1.70), 10, 17, 6), **(pose or {})}; cr, cl_ = J.get('curl', (OPEN, OPEN)); ln, wd, ir = (.9, 0, 0, 0), (shine, 0, 0, 0), (.45, .8, 0, 0); o = []
    weave = lambda p: 1 + .05 * np.sin(p[:, 2] * 1500)[:, None] * np.sin(p[:, 0] * 1500)[:, None] + .07 * wob(p, 9, 3)[:, None]
    def body(p):
        x, z = p[:, 0] + .01, p[:, 2]; c = rgb(linen) * weave(p); s = (np.abs(np.abs(x) - .070 - .25 * np.abs(z - 1.14) ** 1.4) < .0016) | (np.abs(x) < .0014) | (np.abs(z - 1.135) < .0016) | (np.abs(z - 1.36 - .2 * x * x) < .0014); c = np.where(s[:, None], rgb('#5d4a36'), c)
        co = (x > .016 + .20 * np.clip(z - 1.28, 0, 1)) | (p[:, 1] > .03); d = np.abs(x - (.016 + .20 * np.clip(z - 1.28, 0, 1)) - .020); st = co & (d < .0016) & (np.mod(z * 46, 1) < .55); pin = .88 + .12 * (np.mod(p[:, 0] * 42, 1) > .10)[:, None]; c = np.where(co[:, None], rgb('#39415a') * pin * (1 + .1 * wob(p, 14, 4)[:, None]), c); return np.where(st[:, None], rgb('#f4f0e4'), c)
    o.append(trunk(J, body, ln, 1.0, .5, .0022, .004)); hp = np.array(J['hip'])
    x, rx, ry, rz = J['head'][0], *J['head'][1:]; H = turned(x, J['neck'], rx, ry, rz); h = head('egg', linen, ln, .0015, '#4a3826'); h.c = h.c * weave(h.v[h.f].mean(1)); o.append(h.at(H)); r = random.Random(4)
    for i in range(15): a, b = r.uniform(-1.2, 1.2), r.uniform(-.2, .85); d = V3(math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), math.sin(b)); p = d * V3(.076, .094, .092) + V3(0, .006, .024); o += [tube([p * .95, p + d * .024], [.0008, .0008], '#dfe5e8', 5, 2, (.2, 1, 0, 0)).at(H), ball(p + d * .026, .0042, r.choice(['#d8352c', '#f0c03a', '#f4f0e6', '#3a7fd0']), (.2, 0, 0, 0), 8).at(H)]
    grain = lambda p: rgb(wood) * (1 + .16 * np.sin(p[:, 0] * 260 + 5 * np.sin(p[:, 1] * 40) + p[:, 2] * 60))[:, None]
    for s, e, wr, coat in (('sr', 'er', 'wr', 0), ('sl', 'el', 'wl', 1)):
        S, E, Wr = [np.array(J[k], float) for k in (s, e, wr)]; d = (E - S) / np.linalg.norm(E - S); g = (Wr - E) / np.linalg.norm(Wr - E); o += [ball(S + d * .005, .046, wood, wd, 22), ball(E, .033, '#6d4022', wd, 20), ball(Wr, .022, '#6d4022', wd, 16)]
        if coat: c = Clay(np.minimum(S, E) - .1, np.maximum(S, E) + .1, .003); c.cone(S - d * .01, E - d * .03, .066, .060, 0); o.append(c.skin(lambda p: rgb('#39415a') * (1 + .1 * wob(p, 14, 4)[:, None]), ln, lambda p: wob(p, 24, 8) * .006))
        else: o.append(limb(S + d * .045, E - d * .035, .034, .026, grain, wd, .038))
        o.append(limb(E + g * .035, Wr - g * .024, .029, .017, grain, wd, .032))
    o += [hand(J['wr'], J['rout'], J['rback'], False, cr, (.62, .18, .15), .17, 1.06, grain, wd, .80, 1.16, .0015), hand(J['wl'], J['lout'], J['lback'], True, cl_, (.60, .2, .2), .15, 1.06, grain, wd, .80, 1.16, .0015)]
    n = np.array(J['neck']); tp = [(-.075, -.17, 1.13), (-.072, -.215, 1.30), (-.060, -.165, 1.50), (-.02, .0, 1.56), (.055, -.05, 1.545), (.064, -.19, 1.42), (.074, -.215, 1.28), (.082, -.19, 1.05)]; o.append(tube(tp, [(.011, .0012)] * 8, '#f0cf3c', 8, 9, (.5, 0, 0, 0)))
    o += [lathe([(.02, .0), (.02, .135), (.05, .15), (.07, .10), (.09, .022), (.70, .020), (.74, .030), (.80, .028), (.90, .03)], '#3a2a1e', 28, wd).at(move(hp[0], hp[1], 0)), lathe([(.80, .11), (.84, .135), (.88, .132)], wood, 36, wd).at(move(hp[0], hp[1], 0))]
    for a in (100, 220, 340): t = math.radians(a); o += [tube([(hp[0], hp[1], .20), (hp[0] + .14 * math.cos(t), hp[1] + .14 * math.sin(t), .14), (hp[0] + .27 * math.cos(t), hp[1] + .27 * math.sin(t), .055)], [.018, .016, .014], '#2b2a2c', 10, 5, ir), ball((hp[0] + .27 * math.cos(t), hp[1] + .27 * math.sin(t), .030), .030, '#c79a48', (.3, .9, 0, 0), 14)]
    return join(o)


YOU_ = dict(base='Hoodie', coat='#2f78d6', legs='#2a3040', hair='#3a2415', skin='#e0ad88', extra='#f4f4f4')
RIVAL_ = dict(base='Hoodie', coat='#d83a34', legs='#33303a', hair='#1b1412', skin='#a9714a', extra='#f4f4f4')
POSES['pick'] = {**arms((R3(('x', -34), ('y', 42)), R3(('x', -58), ('z', -26))), (R3(('x', -34), ('y', -42)), R3(('x', -58), ('z', 26)))), 'Chest': R3(('x', 20)), 'Head': R3(('x', 34))}
