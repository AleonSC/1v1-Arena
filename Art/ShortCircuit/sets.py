"""The three places the cars race in, and the workbench they are chosen on, without anything that moves: see pack.py, which takes the pictures.
Where the track goes and what is on it is what the game says: Assets/Scripts/Scenarios/ShortCircuit/Sim/Track.cs. The rest comes from the mock-up (Art/ShortCircuit/source)."""
import math, os, sys
import bpy, numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '../..'); sys.path.insert(0, os.path.join(ROOT, 'Art/ShortCircuit/source'))
import paint
from kit import *
from looks import camera, light, sheet, on
from scipy.ndimage import gaussian_filter1d

# How much of the world is in a picture: half of its width and height, one metre from the camera. The game shows at least 0.3839 by 0.2159 of it, and more on
# screens of another shape.
WIDE, HIGH = .5119, .2879
START = dict(rug=.012, dirt=.030, chalk=.075); LINE = dict(rug=(paint.RUG, 1.9), dirt=(paint.DIRT, 2.0), chalk=(paint.CHALK, 1.75))
# From the camera's place to where it looks
EYES = dict(rug=((0, -13.2, 20.5), (0, -.35, 0)), dirt=((0, -13.6, 19.5), (0, -.5, 0)), chalk=((0, -9.5, 22), (0, -.15, 0)), bench=((0, -9.3, 4.5), (0, 0, -.05)))
# Where the sun stands, and how high, in degrees
SUNS = dict(rug=(38, 40), dirt=(55, 32), chalk=(-32, 46), bench=(-30, 50))
RAMPS = dict(rug=(6.1, .36, 1.6, 1.1, .40), dirt=(4.3, -.40, 1.6, 1.15, .42), chalk=(3.95, .34, 1.35, 1.05, .40))
MUD, BUMPS = (-6.98, .35, .80, .85), (26.7, 30.6)
BLOCKS = ((-2.15, 1.75), (-1.62, 1.92)); TYRES = ((1.75, -2.35), (-4.75, 1.95), (-5.05, 2.45), (.30, 1.75))

def eye(name):
    at, to = EYES[name]; return camera(at, to, 42 if name != 'bench' else 38)
def track(name): return Track(*LINE[name])
def along(name, t, s): return START[name] + s / t.long
def ramp(name, t):
    s, left, l, w, h = RAMPS[name]; return on(t, along(name, t, s), left), l, w, h, math.degrees(math.atan2(h, l))


def rug(fine, pile=True):
    """A child's road rug on the bedroom floor. Gives what there is besides the pile, which comes later: it would be in the way of the light."""
    t = track('rug'); art = paint.rug(t); X, Y = (-9.3, 9.3), (-5.9, 5.9); h, w = art.shape[:2]
    # The books: one to go up, held up by two more
    at, l, wd, hi, a = ramp('rug', t); book = lambda m, c, s: (box(s, mat(c, .4, .4), m, .02), box((s[0] - .06, s[1] - .02, s[2] - .05), mat((.95, .92, .84), .9), m @ T((.05, 0, 0)), .005))
    book(at @ T((0, 0, hi / 2 - .02)) @ R(-a, 'Y'), (.93, .62, .12), (l / math.cos(math.radians(a)), wd, .11)); book(at @ T((l * .36, .02, .13)) @ R(3), (.16, .52, .42), (.42, wd * .94, .24)); book(at @ T((l * .02, -.01, .06)) @ R(-2), (.70, .20, .24), (.44, wd * .92, .10))
    blocks = [(.90, .22, .18), (.98, .76, .12), (.15, .55, .85), (.25, .65, .32)]; (x0, y0), (x1, y1) = BLOCKS
    for k, (x, y, z, a) in enumerate([(-8.75, -5.15, 0, 12), (-8.2, -5.35, 0, -8), (-8.5, -5.22, .46, 30), (8.85, 5.2, 0, 20), (8.3, 5.45, 0, 50), (x0, y0, 0, 15), (x1, y1, 0, -20), ((x0 + x1) / 2, (y0 + y1) / 2, .46, 40), (-8.9, 5.35, 0, 15)]):
        q = T((x, y, z + .28)) @ R(a); box((.46, .46, .46), mat((.90, .74, .50), .6), q, .04); box((.36, .36, .47), mat(blocks[k % 4], .5), q, .03); words('RACEPLAY'[k % 8], .30, mat(WHITE), q @ T((0, 0, .236)), 'LilitaOne')
    for x, y, a, c in ((-10.6, 1.0, 70, (.95, .75, .1)), (-10.3, 1.5, 95, (.85, .2, .2)), (10.4, -2.2, 60, (.2, .55, .85)), (10.8, .6, 112, (.3, .65, .3)), (-11.8, -3.4, 20, (.95, .55, .15)), (12.3, 3.6, 40, (.6, .3, .7))): q = T((x, y, .1)) @ R(a) @ R(90, 'Y'); lathe([(0, -1), (.09, -1), (.09, .75), (.025, .98), (0, 1)], mat(c, .4, .3), q, 6, False)
    solid = list(bpy.context.scene.collection.objects)
    # the window's shadow
    s = R(SUNS['rug'][0]) @ R(90 - SUNS['rug'][1], 'X'); dark = mat((.02, .02, .02), 1)
    for x in (-8.6, -2.6, 3.4, 9.4): box((.42, 26, .1), dark, s @ T((x, 0, 30)), 0)
    for y in (-7.9, -.2, 7.5): box((26, .34, .1), dark, s @ T((0, y, 30)), 0)
    for q in ((22, 0), (-22, 0)): box((24, 60, .1), dark, s @ T((q[0], 0, 30)), 0)
    shade = [o for o in bpy.context.scene.collection.objects if o not in solid]
    def rest():
        r = np.random.default_rng(2); n_ = int(620000 * fine); p = np.stack([r.uniform(*X, n_), r.uniform(*Y, n_)], -1); d, s_, o = t.near(p[:, 0], p[:, 1])
        i = np.clip(((Y[1] - p[:, 1]) / (Y[1] - Y[0]) * h).astype(int), 0, h - 1); j = np.clip(((p[:, 0] - X[0]) / (X[1] - X[0]) * w).astype(int), 0, w - 1); c = art[i, j] * r.uniform(.90, 1.08, (len(p), 1))
        n = fbm((600, 940), 90, 5)[np.clip(((p[:, 1] + 5.9) * 50).astype(int), 0, 599), np.clip(((p[:, 0] + 9.3) * 50).astype(int), 0, 939)] - .47
        trail = np.exp(-((np.abs(o) - .25) / .07) ** 2) * (d < .7); lean = r.normal(0, .016, (len(p), 2)) + n[:, None] * (.07, .05); hh = .085 * (1 - .4 * trail) * r.uniform(.8, 1.15, len(p))
        strands(np.c_[p, np.zeros(len(p))], c * (1 - .12 * trail[:, None]), hh, np.full(len(p), .042 / fine ** .3), lean, mat(vertex=True, rough=.95, sheen=.25))
        sheet(art * .7, X, Y, .004, rough=1)
        for a, b in (((X[0], Y[0]), (X[1], Y[0])), ((X[0], Y[1]), (X[1], Y[1])), ((X[0], Y[0]), (X[0], Y[1])), ((X[1], Y[0]), (X[1], Y[1]))): tube([(*a, .05), ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, .05), (*b, .05)], .085, mat((.13, .22, .45), .9, sheen=.4))
        sheet(paint.boards(), (-17, 17), (-10, 15.5), 0, rough=.32, coat=.15)
        light(SUNS['rug'], 6.2, (1, .88, .72), (.72, .80, 1), 1.25, .012); bpy.context.scene.view_settings.view_transform = 'Khronos PBR Neutral'
    return solid, shade, rest, None


def dirt(fine):
    """A track somebody dug in the back garden, last light of a summer day."""
    t = track('dirt'); X, Y, st = (-17, 17), (-9.6, 15.5), .035 / fine ** .5; xs, ys = np.arange(*X, st), np.arange(*Y, st); gx, gy = np.meshgrid(xs, ys); d, s, o = t.near(gx.ravel(), gy.ravel()); d, s, o = (a.reshape(gx.shape) for a in (d, s, o)); u = s / t.long
    W = t.wide / 2 + .22 * (fbm(gx.shape, 1.1 / st, 3) - .47); lawn = soft(d - W, 0, .16); n1, n2 = fbm(gx.shape, .5 / st, 7) - .47, fbm(gx.shape, .16 / st, 8, 3) - .47
    ruts = sum(np.exp(-((o - q - .25 * np.sin(u * 40 + q * 5)) / .075) ** 2) for q in (-.55, -.12, .34)); z = -.10 * (1 - lawn) + .16 * np.exp(-((d - W) / .16) ** 2) * (1 + 1.3 * n1) + (1 - lawn) * (.05 * n1 + .035 * n2 - .035 * ruts) + lawn * .10 * n1
    a, b = (along('dirt', t, q) for q in BUMPS); z += (1 - lawn) * .11 * np.maximum(0, np.sin((u - a) * math.tau / ((b - a) / 5))) * soft(u, a, a + .004) * (1 - soft(u, b - .004, b))
    mud = soft(np.hypot((gx - MUD[0]) / MUD[2], (gy - MUD[1]) / MUD[3]) + .45 * n1, 1.06, .80); z = z * (1 - .8 * mud) - .16 * mud
    H = lambda x, y: float(z[int((y - Y[0]) / st), int((x - X[0]) / st)])
    c = np.array((.50, .31, .17)) * (1 + .5 * n1[..., None] + .5 * n2[..., None]) * (1 - .16 * ruts[..., None]); c = c + ((.24, .14, .08) - c) * soft(mud, .0, .4)[..., None]; c = c + (np.array((.20, .22, .07)) - c) * lawn[..., None] * .85
    ny, nx = gx.shape; I = np.arange(nx * ny).reshape(ny, nx); F = np.stack([I[:-1, :-1], I[:-1, 1:], I[1:, 1:], I[1:, :-1]], -1).reshape(-1, 4); land = mesh(np.stack([gx, gy, z], -1).reshape(-1, 3), F, mat(vertex=True, rough=.95), col=np.clip(c, 0, 1).reshape(-1, 3))
    r = np.random.default_rng(1); ground = lambda x, y, a=0: T((x, y, H(x, y))) @ R(a); keep = {land}
    # what was in the shed
    (x0, y0), *more = TYRES; borrow('DumpsterDive/Junk', 'Tyre', ground(x0, y0, 0), .95); borrow('DumpsterDive/Junk', 'Tyre', ground(x0 + .05, y0 - .03, 70) @ T((0, 0, .24)), .92)
    for i, (x, y) in enumerate(more): borrow('DumpsterDive/Junk', 'Tyre', ground(x, y, 10 + 50 * i) @ (T((0, .06, .12)) @ R(14, 'X') if i == 1 else T((0, 0, 0))), .95)
    borrow('DumpsterDive/Junk', 'Boot', ground(9.0, -2.3, 200) @ T((0, .1, 0)), 1.5); borrow('DumpsterDive/Junk', 'Boot', ground(9.6, -2.0, 165), 1.5); borrow('DumpsterDive/Junk', 'Bucket', ground(-10.2, -2.4, 30), 1.4)
    for x, y in ((5.0, 2.2), (-3.9, -1.7), (9.3, 4.1), (-9.2, 4.6)): borrow('DumpsterDive/Junk', 'Cone', ground(x, y, x * 40), .62)
    for x, y, s_ in ((-9.8, 7.4, 3.4), (-5.8, 7.9, 3.0), (-1.7, 8.3, 3.4), (3.2, 8.1, 3.0), (7.4, 7.8, 3.6), (10.9, 5.9, 3.2), (-12.6, 5.6, 3.6), (13.4, 3.4, 3.4), (-6.8, 9.6, 3.6), (.6, 10.0, 3.8), (6.2, 9.8, 3.8), (11.2, 8.6, 4), (-12, 9.0, 4)): borrow('SmallTown/Props', 'Bush0', ground(x, y, x * 77), s_)
    k = np.array([(-13, -6.4), (-10.8, -5.0), (-10.2, -4.0), (-9.9, -1.4), (-9.2, -.1), (-8.2, .45)]); tt = np.linspace(0, len(k) - 1, 60); k = np.stack([np.interp(tt, range(len(k)), k[:, i]) for i in (0, 1)], -1); k = gaussian_filter1d(k, 3, axis=0, mode='nearest'); tube([(x, y, H(x, y) + .2) for x, y in k], .07, mat((.10, .50, .26), .35, .4))
    # planks to jump from, and the start on two posts
    at, l, w, h, a = ramp('dirt', t); at = at @ T((0, 0, -.09)); q = at @ T((0, 0, h / 2)) @ R(-a, 'Y'); L = l / math.cos(math.radians(a))
    for i in range(5): box((L + r.uniform(-.05, .02), w / 5 - .015, .05), mat(tuple(np.array((.70, .52, .32)) * r.uniform(.82, 1.1)), .8), q @ T((0, (i - 2) * w / 5, -.025)), .008)
    [box((.09, w + .06, .06), mat((.55, .38, .22), .8), q @ T((e * L, 0, -.075)), .01) for e in (-.32, .05, .42)]; [box((.11, .11, h + .1), mat((.60, .42, .26), .8), at @ T((l * .44, e * w * .42, h * .42)), .01) for e in (-1, 1)]
    f = on(t, along('dirt', t, 0)); wood = mat((.62, .45, .27), .8)
    for y in (1.38, -1.38): box((.13, .13, 1.7), wood, f @ T((0, y, .75)))
    b = sheet(None, (-1.6, 1.6), (-.26, .26), m=mat(image=paint.banner(), rough=.8)); b.matrix_world = f @ T((-.09, 0, 1.42)) @ R(-90) @ R(14, 'X')
    solid = [o for o in bpy.context.scene.collection.objects if o not in keep]
    leaf = mat((.02, .04, .01), 1); sun = R(SUNS['dirt'][0]) @ R(90 - SUNS['dirt'][1], 'X')
    for _ in range(420): x, y = r.normal((-15 if _ % 2 else 14, 0), (3.4, 4.5)); box((r.uniform(.3, .9), r.uniform(.3, .9), .02), leaf, sun @ T((x, y, 34 + r.uniform(0, 3))) @ R(r.uniform(0, 90)), 0)
    shade = [o for o in bpy.context.scene.collection.objects if o not in solid and o not in keep]
    def rest():
        sheet(None, (-9.4, -5), (-1.2, 2.0), -.145, m=mat((.10, .065, .04), .03, 1)); n_ = int(620000 * fine * 1.64); p = np.stack([r.uniform(X[0], X[1] - .1, n_), r.uniform(Y[0], Y[1] - .1, n_)], -1); a, b = ((p[:, 1] - Y[0]) / st).astype(int), ((p[:, 0] - X[0]) / st).astype(int); on_ = lawn[a, b] > r.uniform(.45, 1, len(p)); p, a, b = p[on_], a[on_], b[on_]
        patch = fbm(gx.shape, 2.2 / st, 12)[a, b]; col = np.array((.30, .44, .10)) * (1 + .9 * (patch[:, None] - .47)) + (r.random((len(p), 1)) < .10) * np.array((.24, .13, .03)); col = col * r.uniform(.75, 1.2, (len(p), 1)); hh = r.uniform(.12, .26, len(p)) * (.6 + .8 * patch)
        strands(np.c_[p, z[a, b] - .01], np.clip(col, 0, 1), hh, np.full(len(p), .034), r.normal(0, .06, (len(p), 2)) + (.03, .02), mat(vertex=True, rough=.6), True)
        q = r.uniform((-9, -6), (9, 6), (900, 2)); dq, sq, oq = t.near(q[:, 0], q[:, 1])
        for x, y in q[(dq < 1.08) & (np.abs(oq) > .62)][:240]: box(r.uniform(.03, .10, 3), mat((.42, .33, .25) if r.random() < .5 else (.55, .5, .44), .9), T((x, y, H(x, y) + .02)) @ R(r.uniform(0, 360)) @ R(r.uniform(0, 90), 'X'), .02)
        light(SUNS['dirt'], 6.5, (1, .74, .46), (.50, .62, .95), .95, .012); v = bpy.context.scene.view_settings; v.view_transform = 'AgX'; v.look = 'AgX - Medium High Contrast'; v.exposure = .65
    n = max(1, round(.14 / st)); g = z[::n, ::n]; grid = (X[0], Y[0], st * n, g + .07 * lawn[::n, ::n])
    return solid, shade, rest, grid


def chalk(fine):
    """Drawn on the road outside the house. Whatever isn't lying there is chalk."""
    t = track('chalk'); X, Y = (-16.5, 16.5), (-9.5, 14.5); colors = [(.96, .60, .72), (.45, .75, .95), (.98, .88, .40), (.60, .86, .55), (.97, .97, .95), (.98, .65, .35)]; r = np.random.default_rng(5)
    for i, (x, y, a) in enumerate([(-9.9, -4.1, 30), (-9.2, -4.75, 80), (-10.4, -4.9, 140), (10.1, 1.9, 60), (2.9, -5.6, 12), (10.4, 1.2, 100), (-11.6, 3.4, 45), (12.2, 5.4, 160)]): lathe([(0, -.42), (.085, -.42), (.10, -.36), (.10, .34), (.075, .42), (0, .42)], mat(colors[i % 6], .95), T((x, y, .10)) @ R(a) @ R(90, 'Y'), 16)
    borrow('DumpsterDive/Junk', 'Bucket', T((-11.0, -2.9, 0)) @ R(30), 1.6)
    for i in range(7): lathe([(0, -.42), (.09, -.42), (.10, .36), (0, .42)], mat(colors[i % 6], .95), T((-11.0 + r.normal(0, .2), -2.9 + r.normal(0, .2), 1.05)) @ R(r.uniform(-25, 25), 'X') @ R(r.uniform(-25, 25), 'Y'), 14)
    # a board on two bricks
    at, l, w, h, a = ramp('chalk', t); q = at @ T((0, 0, h / 2)) @ R(-a, 'Y'); L = l / math.cos(math.radians(a)); box((L, w, .055), mat((.86, .68, .44), .55), q @ T((0, 0, -.028)), .01)
    for e, c in ((-.18, WHITE), (.02, (.93, .30, .25)), (.22, WHITE)):
        for s in (1, -1): box((.30, .11, .006), mat(c, .7), q @ T((e * L, s * w * .16, .002)) @ R(-s * 38), 0)
    for e in (-1, 1): [box((.22, .42, .13), mat((.66, .27, .18), .9), at @ T((l * .38, e * w * .24, .07 + .135 * k)) @ R(4 * e * (1 - 2 * k)), .012) for k in (0, 1)]
    solid = list(bpy.context.scene.collection.objects); leaf = mat((.02, .04, .01), 1); sun = R(SUNS['chalk'][0]) @ R(90 - SUNS['chalk'][1], 'X')
    for _ in range(620): x, y = r.normal((13, 6), (3.2, 3.2)); box((r.uniform(.25, .8), r.uniform(.25, .8), .02), leaf, sun @ T((x, y, 32 + r.uniform(0, 3))) @ R(r.uniform(0, 90)), 0)
    shade = [o for o in bpy.context.scene.collection.objects if o not in solid]
    def rest():
        art, height = paint.chalk(t, X, Y, None); sheet(None, X, Y, 0, mat(image=art, rough=.95, bump=(height, .035)))
        light(SUNS['chalk'], 4.6, (1, .93, .82), (.60, .74, 1), .62, .012); v = bpy.context.scene.view_settings; v.view_transform = 'Khronos PBR Neutral'; v.exposure = .15
    return solid, shade, rest, None


def bench(fine):
    """The workbench on which a car is chosen: three stands with nothing on them."""
    for i, x in enumerate((-2.2, 0, 2.2)): lathe([(0, .10), (.90, .10), (.94, .07), (.94, 0)], mat((.16, .17, .20), .35, .5), T((x, 0, 0)), 64)
    solid = list(bpy.context.scene.collection.objects)
    def rest():
        sheet(paint.bench(), (-8.5, 8.5), (-5, 2.4), 0, rough=.45, coat=.15); sheet(None, (-9, 9), (0, 7.5), m=mat(image=paint.peg(), rough=.8)).matrix_world = T((0, 2.4, 0)) @ R(90, 'X')
        steel, grip = mat((.75, .76, .8), .25, metal=1), mat((.9, .2, .12), .4)
        for x, l in ((-4.3, 1.3), (-3.95, 1.0), (-3.6, .8), (5.9, 1.2)): q = T((x, 2.2, 2.55)); tube([(0, 0, 0), (0, 0, -l)], .03, steel, q); lathe([(0, .34), (.075, .30), (.085, 0), (.05, -.05)], grip, q, 14)
        for i, x in enumerate((3.4, 3.95, 4.5)): wheel(.24, .2, WHITE if i % 2 else (.98, .8, .1), T((x, 2.25, 2.1 + .1 * (i % 2))))
        borrow('DumpsterDive/Junk', 'Can3', T((-4.9, 1.3, 0)), .9); borrow('DumpsterDive/Junk', 'Cup', T((4.6, 1.1, 0)), .75)
        for x, y, a in ((-1.2, -1.75, 20), (3.7, -.9, 75)): q = T((x, y, .05)) @ R(a) @ R(90, 'Y'); tube([(0, 0, -.1), (0, 0, .5)], .018, steel, q); lathe([(0, -.5), (.055, -.48), (.06, -.12), (.03, -.08)], grip, q, 12)
        light(SUNS['bench'], .7, (1, .95, .9), (.35, .45, .7), .35, .3)
        for x, p in ((-3, 300), (3.4, 220), (0, 200)): l = bpy.data.lights.new('l', 'AREA'); l.energy = p; l.size = 1.6; l.color = (1, .86, .68); o = bpy.data.objects.new('l', l); a = Vector((x, -2.2 if x else 1.5, 5)); o.visible_glossy = x != 0; o.matrix_world = T(a) @ (Vector((x * .5, 0, 0)) - a).to_track_quat('-Z', 'Y').to_matrix().to_4x4(); bpy.context.scene.collection.objects.link(o)
        bpy.context.scene.view_settings.view_transform = 'Khronos PBR Neutral'
    return solid, [], rest, None


ALL = dict(rug=rug, dirt=dirt, chalk=chalk, bench=bench)
