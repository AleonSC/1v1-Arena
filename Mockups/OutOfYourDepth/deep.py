"""What's down there: two little submarines, and the thing with a third one on its head. Blender's axes, metres, everything faces -y."""
import os, sys, math, random
HERE = os.path.dirname(os.path.abspath(__file__))
os.environ['SHOTGUN_WORK'] = os.environ.get('DEPTH_WORK', '/tmp/depth')  # folk.py and stage.py are the ones from Shotgun's mockup, tube() and ball() from Quiet Please's
sys.path.insert(0, os.path.join(HERE, '../../Art/Shotgun/source')); sys.path.insert(0, os.path.join(HERE, '../../Art/QuietPlease/source'))
os.environ.setdefault('QUIET_WORK', os.environ['SHOTGUN_WORK'])
from library import *
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = folk.WORK
BLUE, RED = '#2f7fe6', '#e23c30'
POSES['drive'] = {**POSES['sit'], **arms((R3(('x', -58), ('y', 34)), R3(('x', -34))), (R3(('x', -58), ('y', -34)), R3(('x', -34)))), 'Head': R3(('x', -4))}


def lathe(prof, c, n=40, m=(.35, 0, 0, 0), smooth=True):
    """(along y, radius) turned round the y axis. c: a colour, or one for each step."""
    a = np.arange(n) / n * 2 * np.pi; P = np.array(prof, float); k = len(P); V = np.concatenate([np.stack([np.sin(a) * max(r, 1e-4), a * 0 + y, np.cos(a) * max(r, 1e-4)], 1) for y, r in P]); F, C = [], []; c = [c] * (k - 1) if isinstance(c, str) else c
    for i in range(k - 1):
        for j in range(n): p, q, r, s = i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j; F += [(p, r, q), (p, s, r)]; C += [rgb(c[i])] * 2
    return Part(V, F, np.array(C), m, smooth)


def round_(pts, n=6, r=.5):
    """Rounds the corners of a profile."""
    P = [np.array(p, float) for p in pts]; o = [P[0]]
    for a, b, c in zip(P, P[1:], P[2:]): u, w = b + (a - b) * r, b + (c - b) * r; o += [(1 - t) ** 2 * u + 2 * t * (1 - t) * b + t * t * w for t in np.linspace(0, 1, n)]
    return o + [P[-1]]


def sub(col=BLUE, trim='#f2ead8', who=None, lamp=1.0, inside='#ffd58a', number=None, rough=.32):
    """2.9 m long, round and friendly, with a dome for a nose."""
    pt, br, dk = (rough, 0, 0, 0), (.28, .9, 0, 0), (.5, .3, 0, 0); hull = round_([(-.72, .735), (-.5, .80), (.1, .84), (.62, .72), (1.12, .36), (1.38, .17), (1.44, .0)], 7); band = [trim if -.16 < (a[0] + b[0]) / 2 < .06 else col for a, b in zip(hull, hull[1:])]
    o = [lathe([(-.20, .0), (-.20, .72)], '#5a4434', m=(.8, 0, 0, 0)), lathe(hull, band, 48, pt)]
    o += [lathe(round_([(-.80, .67), (-.84, .74), (-.76, .80), (-.66, .78), (-.64, .70)], 4), '#c99a45', 48, br)]
    dome = [(-.74 - .62 * math.sin(a), .70 * math.cos(a)) for a in np.linspace(0, math.pi / 2, 14)]; o.append(lathe(dome, '#cfeaf2', 40, (.02, 0, 0, 1)))
    for a in np.arange(16) / 16 * 2 * np.pi: o.append(ball((.765 * math.sin(a), -.80, .765 * math.cos(a)), .022, '#e0b560', br, 7))
    for y in (-.19, .09):
        for a in np.arange(26) / 26 * 2 * np.pi: R = np.interp(y, [h[0] for h in hull], [h[1] for h in hull]); o.append(ball((R * math.sin(a), y, R * math.cos(a)), .016, trim, pt, 6))
    # the little tower, its hatch and the periscope
    t = lathe(round_([(.60, .44), (.95, .36), (1.16, .335), (1.20, .0)], 5), col, 32, pt); t = t.at(rot('x', 90) @ size(1, 1, 1)); t.v[:, 1] *= 1.18; t.v[:, 1] += .02; o.append(t)
    o.append(lathe([(1.165, .0), (1.165, .36), (1.215, .36), (1.215, .30), (1.235, .28), (1.25, .0)], '#c99a45', 28, br).at(rot('x', 90))); o.append(tube([(.16, .10, 1.1), (.16, .10, 1.50), (.16, .07, 1.57), (.16, -.06, 1.58)], [.038, .038, .042, .05], '#c99a45', 10, 5, br)); o.append(ball((.16, -.075, 1.58), (.04, .012, .04), '#bfe8ff', (.05, 0, .5, 0), 10))
    # windows in the side
    for k in (-1, 1):
        for y in (-.36, .32):
            R = np.interp(y, [h[0] for h in hull], [h[1] for h in hull]); m = move(k * (R - .012), y, .10) @ rot('z', 90 * k); o.append(lathe(round_([(.05, .15), (-.03, .165), (-.05, .135), (-.01, .115)], 4), '#c99a45', 24, br).at(m)); o.append(lathe([(-.012, .0), (-.012, .12)], inside, 20, (.2, 0, lamp * .9, 0)).at(m))
        fin = [(.62, .0), (.98, -.34), (1.02, .16), (.66, .42)]; v = [(k * x, y - .05, -.12 + s * .035) for s in (-1, 1) for x, y in fin]; f = [(0, 1, 2), (0, 2, 3), (4, 6, 5), (4, 7, 6)] + [t for i in range(4) for t in ((i, (i + 1) % 4 + 4, (i + 1) % 4), (i, i + 4, (i + 1) % 4 + 4))]; o.append(Part(v, [q[::-1] for q in f] if k > 0 else f, rgb(trim), pt))
        o.append(tube([(k * .50, -.50, -.72), (k * .54, -.40, -.80), (k * .54, .55, -.80), (k * .48, .74, -.72)], [.05, .115, .115, .05], '#33363d', 14, 6, dk))  # ballast
        o += [tube([(k * .56, -.50, .52), (k * .66, -.60, .62)], [.03, .03], '#c99a45', 8, 2, br), lathe(round_([(.10, .0), (.06, .09), (-.08, .125), (-.09, .11)], 4), '#c99a45', 20, br).at(move(k * .67, -.66, .64)), lathe([(-.06, .0), (-.06, .11)], '#fff3cf', 18, (.2, 0, 2.4 * lamp, 0)).at(move(k * .67, -.66, .64))]
    # the tail: a cross, and a propeller in a ring
    for a in range(4):
        v = [(s * .025, y, r) for s in (-1, 1) for y, r in ((.74, .50), (1.30, .16), (1.40, .58), (1.12, .74))]; f = [(0, 2, 1), (0, 3, 2), (4, 5, 6), (4, 6, 7)] + [t for i in range(4) for t in ((i, (i + 1) % 4, (i + 1) % 4 + 4), (i, (i + 1) % 4 + 4, i + 4))]; o.append(Part(v, f, rgb(trim), pt).at(rot('y', 45 + 90 * a)))
    o.append(lathe(round_([(1.34, .60), (1.34, .665), (1.66, .64), (1.66, .60), (1.34, .60)], 4), col, 40, pt)); o.append(lathe(round_([(1.38, .09), (1.52, .10), (1.66, .0)], 4), '#c99a45', 16, br))
    for a in range(5): b = tube([(0, 1.5, .06), (.03, 1.5, .24), (.05, 1.5, .42), (.02, 1.5, .56)], [(.03, .05), (.02, .11), (.016, .14), (.01, .07)], '#d9ab55', 8, 5, br); o.append(b.at(rot('y', 72 * a + 20)))
    for k in (-1, 1): o.append(tube([(k * .55, 1.20, .0), (k * .62, 1.36, 0)], [.025, .025], col, 6, 2, pt))
    if who:  # only as much of them as there's room for
        p = human(who, 'drive').at(move(0, -.62, -.80) @ size(.88)); q = p.v[p.f].mean(1); k = np.hypot(q[:, 0], q[:, 2]) < .69 * np.sqrt(np.clip(1 - (np.minimum(q[:, 1] + .74, 0) / .60) ** 2, 0, 1)); o.append(Part(p.v, p.f[k], p.c[k], p.m[k], p.s[k]))
    o.append(ball((0, -.62, .60), .05, '#fff0c0', (.3, 0, 1.6 * lamp, 0), 10))
    if number: o += digits(number, hull, trim)
    return join(o)


def digits(n, hull, c):
    """The number on both flanks, bent to the hull."""
    bpy.context.scene if bpy.context.scene else None; cu = bpy.data.curves.new('n', 'FONT'); cu.body = str(n); cu.font = bpy.data.fonts.load(os.path.join(HERE, '../../Art/QuietPlease/source/fonts/BowlbyOne-Regular.ttf'), check_existing=True); cu.size = .62; cu.align_x = cu.align_y = 'CENTER'; ob = bpy.data.objects.new('n', cu); bpy.context.scene.collection.objects.link(ob); bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(ob.evaluated_get(bpy.context.evaluated_depsgraph_get())); me.calc_loop_triangles(); V = np.array([v.co for v in me.vertices]); F = np.array([t.vertices for t in me.loop_triangles]); bpy.data.objects.remove(ob); out = []
    for k in (-1, 1): y = .62 + V[:, 0] * k * .8; a = V[:, 1] * 1.05 + .12; R = np.interp(y, [h[0] for h in hull], [h[1] for h in hull]) + .006; out.append(Part(np.stack([k * R * np.cos(a), y, R * np.sin(a)], 1), F, rgb(c), (.5, 0, 0, 0)))
    return out


def smin(a, b, k): h = np.clip(.5 + .5 * (b - a) / k, 0, 1); return b + (a - b) * h - k * h * (1 - h)
def smax(a, b, k): return -smin(-a, -b, k)
def wob(p, f, seed, octs=4):
    """Cheap lumps, from sums of sines."""
    r = np.random.RandomState(seed); o = 0; a = 1
    for _ in range(octs):
        q = 0
        for _ in range(4): d = r.normal(size=3); d /= np.linalg.norm(d); q = q + np.sin((p @ d) * f + r.uniform(0, 6.3))
        o = o + a * q / 4; a *= .52; f *= 1.93
    return o


def leviathan(skin='#2c2a33', belly='#57424a', tooth='#e8dfc0', gum='#5c2028', eye='#dfe6b8', fine=.085, glow=0.0):
    """Mostly a mouth. About 9 wide and 9 high; its back is at y = 15. Returns (body, teeth, eyes, where the stalk starts)."""
    from skimage.measure import marching_cubes
    lo, hi = np.array([-6.4, -6.6, -6.2]), np.array([6.4, 15., 7.4]); n = np.ceil((hi - lo) / (fine * 1.6)).astype(int); g = [np.linspace(lo[i], hi[i], n[i], dtype=np.float32) for i in range(3)]; X, Y, Z = np.meshgrid(*g, indexing='ij'); AX_ = np.abs(X)
    def el(c, r, ax=None): x = X if ax is None else ax; q = np.sqrt(((x - c[0]) / r[0]) ** 2 + ((Y - c[1]) / r[1]) ** 2 + ((Z - c[2]) / r[2]) ** 2); return (q - 1) * min(r)
    d = el((0, 3.2, 1.3), (4.5, 5.6, 4.0)); d = smin(d, el((0, 8.5, .8), (3.3, 7.2, 3.3)), 1.5)  # skull, body
    d = smin(d, el((0, -.6, 3.3), (2.9, 2.5, 1.5)), 1.0)  # brow and snout
    jaw = el((0, .2, -2.9), (4.9, 5.2, 2.2)); d = smin(d, jaw, .9)  # the jaw sticks out
    d = smin(d, el((3.9, 1.4, -.9), (1.0, 2.0, 2.2), AX_), .9)  # the corners of it
    mouth = el((0, -2.8, -.55), (3.95, 6.1, 2.55)); d = smax(d, -mouth, .42)
    d = smin(d, el((0, 1.0, -2.95), (1.5, 2.9, .55)), .5)  # tongue
    for s, c, r in ((1, (2.55, -1.15, 3.35), (1.05, 1.0, .95)),): d = smin(d, el(c, r, AX_), .5); d = smin(d, el((2.55, -1.75, 4.02), (1.0, .62, .34), AX_), .28); d = smax(d, -el((c[0] + .18, c[1] - .75, c[2] + .0), (.62, .62, .58), AX_), .14)  # eyes
    d = smax(d, -el((4.6, 4.3, -.2), (.5, .35, 2.4), AX_), .5); d = smax(d, -el((4.3, 5.2, .1), (.5, .25, 2.0), AX_), .45)  # gills
    v, f, *_ = marching_cubes(d, 0, spacing=[float(a[1] - a[0]) for a in g]); v = v + lo; f = f[:, ::-1]
    nor = np.zeros_like(v); t = v[f]; fn = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); [np.add.at(nor, f[:, i], fn) for i in range(3)]; nor /= np.linalg.norm(nor, axis=1, keepdims=True) + 1e-9
    if (nor * (v - np.array([0, 4, 0]))).sum(1).mean() < 0: f = f[:, ::-1]; nor = -nor
    inn = np.sqrt((v[:, 0] / 3.95) ** 2 + ((v[:, 1] + 2.8) / 6.1) ** 2 + ((v[:, 2] + .55) / 2.55) ** 2); deep = np.clip((1.06 - inn) / .08, 0, 1)
    ridge = np.abs(wob(v, 1.1, 5, 3)); L = wob(v, 1.6, 1, 5) * .16 - np.exp(-(ridge / .09) ** 2) * .10 + np.clip(wob(v, 4.2, 9, 2) - .55, 0, 1) * .40; v = v + nor * (L * (1 - deep * .6))[:, None]
    c = rgb(skin) * np.clip(1 + .55 * wob(v, 1.3, 3, 4), .35, 2)[:, None]; u = np.clip((-v[:, 2] - 1.6) / 2.4, 0, 1)[:, None]; c = c * (1 - u) + rgb(belly) * np.clip(1 + .4 * wob(v, 2.2, 8, 3), .5, 1.6)[:, None] * u; lip = np.exp(-((inn - 1.04) / .07) ** 2)[:, None]; c = c * (1 - .6 * lip) + rgb(gum) * .6 * lip; rib = .75 + .25 * np.sin(v[:, 1] * 5)[:, None]; c = c * (1 - deep[:, None]) + rgb(gum) * .75 * rib * deep[:, None]
    body = Part(v, f, np.clip(c[f].mean(1), 0, 1), (.42, 0, glow, 0), True); body.m[:, 0] = np.clip(.44 + .2 * wob(v, 3, 4, 2)[f].mean(1) - .16 * deep[f].mean(1), .16, .9)
    # teeth stand where a line from in front meets the lips
    from mathutils.bvhtree import BVHTree; from mathutils import Vector
    b = BVHTree.FromPolygons(v.tolist(), f.tolist()); r = random.Random(7); T = []
    def fang(root, tip, w, bend):
        root, tip = np.array(root), np.array(tip); m = (root + tip) / 2 + np.array([0, bend, 0]); T.append(tube([root - (tip - root) * .10, root + (m - root) * .55, m, tip], [w, w * .86, w * .55, .012], tooth, 9, 6, (.18, 0, glow, 0)))
    for row, (grow, L0, cnt) in enumerate(((1.06, 1.0, 38), (1.0, .55, 46))):
        for i in range(cnt):
            a = (i + r.uniform(-.25, .25)) / cnt * 2 * math.pi
            if abs(math.sin(a)) < .20: continue  # none in the corners
            x, z = math.cos(a) * 3.95 * grow * .97, -.55 + math.sin(a) * 2.55 * grow; up = math.sin(a) > 0
            h = b.ray_cast(Vector((x, -12, z)), Vector((0, 1, 0)))
            if h[0] is None or h[0].y > 2.5: continue
            p = np.array(h[0]) + np.array([0, .16 + row * .5, .05 if up else -.05]); l = L0 * r.uniform(.75, 1.9) * (1.35 if r.random() < .28 else 1) * (1 if up else 1.25) * (.6 + .55 * abs(math.sin(a)))
            fang(p, p + np.array([-math.cos(a) * .30 * l + r.uniform(-.14, .14), (-.25 if not up else .05) * l, (-1 if up else 1) * l]), .10 + .055 * l, -.16 * l)
    E = []
    for k in (-1, 1): E += [ball((k * 2.70, -1.56, 3.36), .50, eye, (.06, 0, .25 + glow, 0), 22), ball((k * 2.74, -2.02, 3.33), (.10, .06, .10), '#050506', (.05, 0, 0, 0), 14)]
    # fins on its cheeks and a torn sail on its back
    fins = []
    for k in (-1, 1):
        for i in range(9): a = math.radians(-50 + i * 13); q = np.array([k * 3.6, 5.6, -1.2]); w = np.array([k * .8, .55 * math.cos(a), math.sin(a)]); fins.append(tube([q + w * .2, q + w * 1.7, q + w * 2.9 + np.array([0, .7, 0])], [.13, .08, .012], skin, 7, 5, (.5, 0, glow, 0)))
    for i in range(11): y = 2.2 + i * 1.0; z = 5.1 - .035 * (y - 2) ** 2; l = 2.3 - .12 * abs(i - 3); fins.append(tube([(0, y, z - .5), (0, y + .35, z + l * .6), (0, y + 1.1 + .1 * i, z + l)], [.16, .09, .012], skin, 8, 5, (.5, 0, glow, 0)))
    for i in range(46):  # threads
        a = r.uniform(0, 2 * math.pi); h = b.ray_cast(Vector((math.cos(a) * r.uniform(4.0, 5.0), -12, -2.9 + math.sin(a) * 1.9)), Vector((0, 1, 0)))
        if h[0] is None or h[0].z > -1.6: continue
        p = np.array(h[0]); l = r.uniform(.6, 2.3); fins.append(tube([p + np.array([0, .1, 0]), p + np.array([r.uniform(-.2, .2), -.45, -.35 * l]), p + np.array([r.uniform(-.5, .5), -.2, -l])], [.05, .03, .008], belly, 6, 5, (.5, 0, glow, 0)))
    return body, join(T), join(E), join(fins), (0, -1.5, 4.5)


def lure(at, start, skin='#3b3038', col=RED, lamp=1.0, glow=0.0, turn=60, big=1.0):
    """A red submarine on a stalk. Nobody's in it. Returns (the sub, the flesh)."""
    at, s = np.array(at, float), np.array(start, float); top = at + np.array([0, .0, 1.12 * big]); M = np.array(move(*at)) @ rot('z', turn) @ rot('y', 7) @ size(big); up = max(s[2], top[2]) + 3.2; P = [s + np.array([0, .8, -.8]), s + np.array([0, -.1, .9]), s * .75 + np.array([at[0], at[1], 0]) * .25, None, None, top + np.array([0, .3, .9]), top]; P[2][2] = up - .5; P[3] = s * .42 + at * .58; P[3][2] = up + .3; P[4] = s * .10 + at * .90; P[4][2] = up - .7
    f = [tube(P, [.62, .34, .20, .15, .12, .12, .30 * big], skin, 14, 12, (.4, 0, glow, 0))]; r = random.Random(3)
    for i in range(11):  # roots of it, over the hull
        a = i / 11 * 2 * math.pi + r.uniform(-.2, .2); L = r.uniform(.6, 1.25); pts = []
        for t in np.linspace(0, 1, 6):
            y = math.cos(a + t * .5) * L * t * 1.05; ang = math.sin(a + t * .5) * L * t * 1.25; R = np.interp(y, [-.72, -.3, .1, .62, 1.12, 1.4], [.735, .81, .84, .72, .36, .17]) + .012; z_ = max(0, 1 - t * 3.0); q = np.array([R * math.sin(ang), y, R * math.cos(ang) + .36 * z_, 1]); pts.append((M @ q)[:3])
        f.append(tube(pts, np.array([.10, .075, .055, .04, .028, .008]) * big, skin, 7, 5, (.35, 0, glow, 0)))
    for i in range(7): a = r.uniform(0, 6.28); q = M @ np.array([.25 * math.cos(a), .2 + .5 * math.sin(a), -.84, 1]); l = r.uniform(.7, 1.9); f.append(tube([q[:3], q[:3] + np.array([r.uniform(-.15, .15), .1, -l * .5]), q[:3] + np.array([r.uniform(-.3, .3), .25, -l])], [.05, .03, .01], skin, 6, 5, (.4, 0, glow, 0)))
    return sub(col, lamp=lamp, number=2).at(M), join(f)


YOU_ = dict(base='Hoodie', coat='#2f78d6', legs='#2a3040', hair='#3a2415', skin='#e0ad88', extra='#f4f4f4')
RIVAL_ = dict(base='Hoodie', coat='#d83a34', legs='#33303a', hair='#1b1412', skin='#a9714a', extra='#f4f4f4')
