"""python looks.py rug|dirt|chalk|arcade|pick [size 1] [samples 64]   the same race in four looks, and the screen where you pick your car"""
import math, os, sys, tempfile, warnings
warnings.filterwarnings('ignore')
import bpy, numpy as np
from PIL import Image, ImageDraw, ImageFont
from kit import *
import paint, finish


def camera(at, look, wide, ortho=None):
    c = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', c); bpy.context.scene.collection.objects.link(o); at, look = Vector(at), Vector(look)
    o.matrix_world = T(at) @ (look - at).to_track_quat('-Z', 'Y').to_matrix().to_4x4(); c.angle = math.radians(wide); bpy.context.scene.camera = o; c.clip_end = 500
    if ortho: c.type = 'ORTHO'; c.ortho_scale = ortho
    return o


def light(sun, power, color, sky, k, size=.02):
    """sun is (where it stands, how high) in degrees."""
    l = bpy.data.lights.new('l', 'SUN'); l.energy = power; l.color = color; l.angle = size; o = bpy.data.objects.new('l', l); o.matrix_world = R(sun[0]) @ R(90 - sun[1], 'X'); bpy.context.scene.collection.objects.link(o)
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (*sky, 1); b.inputs[1].default_value = k


def sheet(img, x, y, z=0, m=None, n=2, **k):
    """A flat picture lying on the ground: x and y are (from, to)."""
    return mesh([(x[0], y[0], z), (x[1], y[0], z), (x[1], y[1], z), (x[0], y[1], z)], [(0, 1, 2, 3)], m or mat(image=img, **k), uv=[(0, 0), (1, 0), (1, 1), (0, 1)])


def on(track, u, off=0, z=0, yaw=0, pitch=0, roll=0): (x, y), a = track.at(u, off); return T((x, y, z)) @ R(a + yaw) @ R(pitch, 'Y') @ R(roll, 'X')


def puff(at, size, color, alpha, cam, seed):
    n = 128; y, x = np.mgrid[-1:1:n * 1j, -1:1:n * 1j]; a = soft(1 - np.hypot(x, y) - .55 * (fbm((n, n), 40, seed) - .35), 0, .7) * alpha
    m = mat(image=np.dstack([np.full((n, n, 3), color), a]), rough=1); sheet(None, (-size, size), (-size, size), m=m).matrix_world = T(at) @ cam.matrix_world.to_quaternion().to_matrix().to_4x4()


def tabby(p):
    a = np.argmax(np.ptp(p, axis=0)[:2]); v, z = p[:, a], p[:, 2]; c = np.array((.90, .50, .18)) + (np.array((.62, .27, .08)) - (.90, .50, .18)) * (soft(np.sin(v * 62 + np.sin(p[:, 1 - a] * 40) * .8), .15, .5) * soft(z, .14, .22))[:, None]
    return c + ((.97, .93, .86) - c) * (1 - soft(z, .03, .07))[:, None]


def lamp(cam, power):
    l = bpy.data.lights.new('l', 'AREA'); l.energy = power; l.size = 1.5; o = bpy.data.objects.new('l', l); bpy.context.scene.collection.objects.link(o); o.matrix_world = cam.matrix_world @ T((.6, 1.6, -3.4)) @ R(-32, 'X').inverted() @ R(12, 'Y')


def rug(fine):
    """A child's road rug on the bedroom floor, a cat in the way."""
    cam = camera((0, -13.2, 20.5), (0, -.35, 0), 42); t = Track(paint.RUG, 1.9)
    art = paint.rug(t); X, Y = (-9.3, 9.3), (-5.9, 5.9); h, w = art.shape[:2]
    pos = lambda n, r: np.stack([r.uniform(*X, n), r.uniform(*Y, n)], -1)
    r = np.random.default_rng(2); p = pos(int(620000 * fine), r); d, s, o = t.near(p[:, 0], p[:, 1])
    i = np.clip(((Y[1] - p[:, 1]) / (Y[1] - Y[0]) * h).astype(int), 0, h - 1); j = np.clip(((p[:, 0] - X[0]) / (X[1] - X[0]) * w).astype(int), 0, w - 1); c = art[i, j] * r.uniform(.90, 1.08, (len(p), 1))
    n = fbm((600, 940), 90, 5)[np.clip(((p[:, 1] + 5.9) * 50).astype(int), 0, 599), np.clip(((p[:, 0] + 9.3) * 50).astype(int), 0, 939)] - .47
    trail = np.exp(-((np.abs(o) - .25) / .07) ** 2) * (d < .7); lean = r.normal(0, .016, (len(p), 2)) + n[:, None] * (.07, .05); hh = .085 * (1 - .5 * trail) * r.uniform(.8, 1.15, len(p))
    strands(np.c_[p, np.zeros(len(p))], c * (1 - .16 * trail[:, None]), hh, np.full(len(p), .042 / fine ** .3), lean, mat(vertex=True, rough=.95, sheen=.25))
    sheet(art * .7, X, Y, .004, rough=1); L = .12
    for a, b in (((X[0], Y[0]), (X[1], Y[0])), ((X[0], Y[1]), (X[1], Y[1])), ((X[0], Y[0]), (X[0], Y[1])), ((X[1], Y[0]), (X[1], Y[1]))): tube([(*a, .05), ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, .05), (*b, .05)], .085, mat((.13, .22, .45), .9, sheen=.4))
    sheet(paint.boards(), (-16, 16), (-11, 13), 0, rough=.32, coat=.15)
    me, foe, u1, u2 = truck, buggy, .075, .035
    truck(on(t, u1, -.28, .07, -3), BLUE, 1, -10); buggy(on(t, u2, .38, .07, 8), RED, 2, 16)
    borrow('YoureWelcome/Cat', 'Fur', T((4.3, 1.7, .05)) @ R(118), 4.1, tabby, .9); borrow('YoureWelcome/Cat', 'Fur Bits', T((40, 0, 0)), 4.1)
    # things left lying about: a book for a ramp, blocks, a drink, pencils
    book = lambda at, c, s=(1.7, 1.25, .16): (box(s, mat(c, .4, .4), at, .02), box((s[0] - .06, s[1] - .02, s[2] - .05), mat((.95, .92, .84), .9), at @ T((.05, 0, 0)), .005))
    ramp = on(t, .148, 0, 0); book(ramp @ T((.0, 0, .27)) @ R(-15, 'Y'), (.93, .62, .12), (1.9, 1.6, .13)); book(ramp @ T((.72, 0, .16)) @ R(4), (.16, .52, .42), (.7, 1.5, .24))
    blocks = [(.90, .22, .18), (.98, .76, .12), (.15, .55, .85), (.25, .65, .32)]; rr = np.random.default_rng(3)
    for k, (x, y, z, a) in enumerate([(-8.3, -4.9, 0, 12), (-7.75, -5.1, 0, -8), (-8.05, -4.98, .46, 30), (8.45, 5.1, 0, 20), (7.9, 5.35, 0, 50), (-1.0, 1.9, 0, 15), (-.45, 2.1, 0, -20), (-.75, 1.95, .46, 40), (-8.6, 5.3, 0, 15)]):
        q = T((x, y, z + .30)) @ R(a); box((.46, .46, .46), mat((.90, .74, .50), .6), q, .04); box((.36, .36, .47), mat(blocks[k % 4], .5), q, .03); words('RACEPLAY'[k % 8], .30, mat(WHITE), q @ T((0, 0, .236)), 'LilitaOne')
    for x, y, a, c in ((-10.6, 1.0, 70, (.95, .75, .1)), (-10.3, 1.5, 95, (.85, .2, .2)), (10.4, -2.2, 60, (.2, .55, .85)), (10.8, .6, 112, (.3, .65, .3))): q = T((x, y, .1)) @ R(a) @ R(90, 'Y'); lathe([(0, -1), (.09, -1), (.09, .75), (.025, .98), (0, 1)], mat(c, .4, .3), q, 6, False)
    light((38, 40), 6.2, (1, .88, .72), (.72, .80, 1), 1.25, .012)
    # the window's shadow
    sun = R(38) @ R(50, 'X'); dark = mat((.02, .02, .02), 1)
    for x in (-8.6, -2.6, 3.4, 9.4): box((.42, 26, .1), dark, sun @ T((x, 0, 30)), 0)
    for y in (-7.9, -.2, 7.5): box((26, .34, .1), dark, sun @ T((0, y, 30)), 0)
    for q in ((22, 0), (-22, 0)): box((24, 60, .1), dark, sun @ T((q[0], 0, 30)), 0)
    radio(cam, T((1.74, -1.30, -6.6)) @ R(-28, 'X') @ R(-7)); bpy.context.scene.view_settings.view_transform = 'Khronos PBR Neutral'; lamp(cam, 90)
    return cam, {'You': on(t, u1, -.28, 1.0), 'Rival': on(t, u2, .38, 1.0)}


def dirt(fine):
    """A track somebody dug in the back garden, last light of a summer day."""
    cam = camera((0, -13.6, 19.5), (0, -.5, 0), 42); t = Track(paint.DIRT, 2.0)
    X, Y, st = (-13, 13), (-8.5, 11.5), .035 / fine ** .5; xs, ys = np.arange(*X, st), np.arange(*Y, st); gx, gy = np.meshgrid(xs, ys); d, s, o = t.near(gx.ravel(), gy.ravel()); d, s, o = (a.reshape(gx.shape) for a in (d, s, o)); u = s / t.long
    W = t.wide / 2 + .22 * (fbm(gx.shape, 1.1 / st, 3) - .47); lawn = soft(d - W, 0, .16); n1, n2 = fbm(gx.shape, .5 / st, 7) - .47, fbm(gx.shape, .16 / st, 8, 3) - .47
    ruts = sum(np.exp(-((o - q - .25 * np.sin(u * 40 + q * 5)) / .075) ** 2) for q in (-.55, -.12, .34)); z = -.10 * (1 - lawn) + .16 * np.exp(-((d - W) / .16) ** 2) * (1 + 1.3 * n1) + (1 - lawn) * (.05 * n1 + .035 * n2 - .035 * ruts) + lawn * .10 * n1
    bump = lambda a, l, q, h: h * soft(u, a, a + l) * (1 - soft(u, a + l + q, a + l + q + l * .8)) * (1 - lawn)
    z += bump(*paint.JUMP) + (1 - lawn) * .13 * np.maximum(0, np.sin((u - .60) * math.tau / .0165)) * soft(u, .60, .604) * (1 - soft(u, .682, .686))
    mud = soft(np.hypot((gx + 6.6) / 1.25, (gy - .6) / .95) + .5 * n1, 1.0, .72) * (1 - lawn); z = z * (1 - .8 * mud) - .20 * mud
    H = lambda x, y: float(z[int((y - Y[0]) / st), int((x - X[0]) / st)])
    c = np.array((.50, .31, .17)) * (1 + .5 * n1[..., None] + .5 * n2[..., None]) * (1 - .16 * ruts[..., None]); c = c + ((.24, .14, .08) - c) * soft(mud, .0, .4)[..., None]; c = c + (np.array((.20, .22, .07)) - c) * lawn[..., None] * .85
    ny, nx = gx.shape; I = np.arange(nx * ny).reshape(ny, nx); F = np.stack([I[:-1, :-1], I[:-1, 1:], I[1:, 1:], I[1:, :-1]], -1).reshape(-1, 4); mesh(np.stack([gx, gy, z], -1).reshape(-1, 3), F, mat(vertex=True, rough=.95), col=np.clip(c, 0, 1).reshape(-1, 3))
    sheet(None, (-9, -4), (-1, 2.4), -.17, m=mat((.10, .065, .04), .03, 1))
    r = np.random.default_rng(1); p = np.stack([r.uniform(X[0], X[1] - .1, int(620000 * fine)), r.uniform(Y[0], Y[1] - .1, int(620000 * fine))], -1); a, b = ((p[:, 1] - Y[0]) / st).astype(int), ((p[:, 0] - X[0]) / st).astype(int); keep = lawn[a, b] > r.uniform(.45, 1, len(p)); p, a, b = p[keep], a[keep], b[keep]
    patch = fbm(gx.shape, 2.2 / st, 12)[a, b]; col = np.array((.30, .44, .10)) * (1 + .9 * (patch[:, None] - .47)) + (r.random((len(p), 1)) < .10) * np.array((.24, .13, .03)); col = col * r.uniform(.75, 1.2, (len(p), 1)); hh = r.uniform(.12, .26, len(p)) * (.6 + .8 * patch)
    strands(np.c_[p, z[a, b] - .01], np.clip(col, 0, 1), hh, np.full(len(p), .034), r.normal(0, .06, (len(p), 2)) + (.03, .02), mat(vertex=True, rough=.6), True)
    q = r.uniform((-9, -6), (9, 6), (900, 2)); dq, sq, oq = t.near(q[:, 0], q[:, 1])
    for x, y in q[(dq < 1.05) & (np.abs(oq) > .35)][:260]: box(r.uniform(.03, .11, 3), mat((.42, .33, .25) if r.random() < .5 else (.55, .5, .44), .9), T((x, y, H(x, y) + .02)) @ R(r.uniform(0, 360)) @ R(r.uniform(0, 90), 'X'), .02)
    ground = lambda x, y, a=0: T((x, y, H(x, y))) @ R(a)
    u1, u2 = .152, .060; box((1.75, 1.45, .07), mat((.70, .52, .32), .8), on(t, .101, 0, .42) @ R(-20, 'Y'), .01); [box((.10, 1.5, .09), mat((.55, .38, .22), .8), on(t, .101, 0, .43) @ R(-20, 'Y') @ T((e, 0, 0)), .01) for e in (-.6, 0, .6)]; box((.12, 1.3, .8), mat((.60, .42, .26), .8), on(t, .114, 0, .28), .02); buggy(on(t, u1, -.1, .98, 0, -13, 5), BLUE, 1, -8); truck(on(t, u2, .30, H(*t.at(u2, .30)[0]) + .04, 2, 0), RED, 2)
    # what was in the shed
    for x, y, a in ((2.75, -2.9, 0), (3.35, -3.15, 40), (-4.75, 1.95, 10), (-5.05, 2.5, 60), (.3, 2.0, 30)): borrow('DumpsterDive/Junk', 'Tyre', ground(x, y, a), .95)
    borrow('DumpsterDive/Junk', 'Tyre', ground(3.05, -3.0, 70) @ T((0, 0, .26)), .95); borrow('DumpsterDive/Junk', 'Ball', ground(-2.4, -1.15), .95); borrow('DumpsterDive/Junk', 'Boot', ground(8.2, -2.0, 200) @ T((0, .1, .0)), 1.5); borrow('DumpsterDive/Junk', 'Boot', ground(8.85, -1.7, 165), 1.5); borrow('DumpsterDive/Junk', 'Bucket', ground(-9.3, -2.2, 30), 1.4)
    for x, y in ((.55, -1.95), (5.0, 2.7), (-3.2, -1.95), (7.7, 4.6)): borrow('DumpsterDive/Junk', 'Cone', ground(x, y, x * 40), .62)
    for x, y, s_ in ((-9.8, 7.4, 3.4), (-5.8, 7.9, 3.0), (-1.7, 8.3, 3.4), (3.2, 8.1, 3.0), (7.4, 7.8, 3.6), (10.9, 5.6, 3.2)): borrow('SmallTown/Props', 'Bush0', ground(x, y, x * 77), s_)
    hose = [(-10, -5.2), (-9.2, -4.3), (-9.5, -3.4), (-8.9, -1.2), (-8.4, .1), (-7.6, .6)]; k = np.array(hose); tt = np.linspace(0, len(k) - 1, 60); k = np.stack([np.interp(tt, range(len(k)), k[:, i]) for i in (0, 1)], -1); from scipy.ndimage import gaussian_filter1d as g1; k = g1(k, 3, axis=0, mode='nearest'); tube([(x, y, H(x, y) + .2) for x, y in k], .07, mat((.10, .50, .26), .35, .4))
    # start line on a plank arch
    f = on(t, .03, 0, 0); wood = mat((.62, .45, .27), .8)
    for y in (1.35, -1.35): box((.14, .14, 1.9), wood, f @ T((0, y, .85)))
    sheet(paint.banner(), (-1.6, 1.6), (-.28, .28), m=mat(image=paint.banner(), rough=.8)).matrix_world = f @ T((-.09, 0, 1.6)) @ R(-90) @ R(14, 'X')
    for b_, (uu, oo) in enumerate([(u2 - .012 * i, .30 + r.normal(0, .2)) for i in range(9)] + [(u1 - .018 - .008 * i, -.1 + r.normal(0, .2)) for i in range(6)]): i = b_ % 9; puff((on(t, uu, oo, .35 + .09 * i) @ Vector((-1.15, 0, 0))), .28 + .13 * i, (.86, .66, .44), .42 - .03 * i, cam, b_)
    light((55, 24), 6.5, (1, .70, .40), (.50, .62, .95), .95, .012)
    leaf = mat((.02, .04, .01), 1); sun = R(55) @ R(66, 'X')
    for _ in range(420):
        x, y = r.normal((-15 if _ % 2 else 14, 0), (3.6, 4.5)); box((r.uniform(.3, .9), r.uniform(.3, .9), .02), leaf, sun @ T((x, y, 34 + r.uniform(0, 3))) @ R(r.uniform(0, 90)), 0)
    radio(cam, T((1.74, -1.30, -6.6)) @ R(-28, 'X') @ R(-7)); v = bpy.context.scene.view_settings; v.view_transform = 'AgX'; v.look = 'AgX - Medium High Contrast'; v.exposure = .65; lamp(cam, 110)
    return cam, {'You': on(t, u1, -.1, 2.0), 'Rival': on(t, u2, .30, 1.1)}


def chalk(fine):
    """Drawn on the road outside the house. The cars are real, the rest is chalk."""
    cam = camera((0, -9.5, 22), (0, -.15, 0), 42); t = Track(paint.CHALK, 1.75); X, Y = (-11.5, 11.5), (-8, 8); u1, u2 = .30, .262
    art, height = paint.chalk(t, X, Y, (u1, u2)); m = mat(image=art, rough=.95, bump=(height, .035)); sheet(None, X, Y, 0, m)
    rally(on(t, u1, -.15, .0, -14), BLUE, 1, 18); buggy(on(t, u2, .30, 0, 6), RED, 2, -8)
    colors = [(.96, .60, .72), (.45, .75, .95), (.98, .88, .40), (.60, .86, .55), (.97, .97, .95), (.98, .65, .35)]; r = np.random.default_rng(5)
    for i, (x, y, a) in enumerate([(-9.3, -3.9, 30), (-8.6, -4.35, 80), (-9.6, -4.6, 140), (9.6, 1.9, 60), (3.0, -5.35, 12), (9.9, 1.2, 100)]): lathe([(0, -.42), (.085, -.42), (.10, -.36), (.10, .34), (.075, .42), (0, .42)], mat(colors[i % 6], .95), T((x, y, .10)) @ R(a) @ R(90, 'Y'), 16)
    borrow('DumpsterDive/Junk', 'Bucket', T((-10.2, -2.6, 0)) @ R(30), 1.6)
    for i in range(7): lathe([(0, -.42), (.09, -.42), (.10, .36), (0, .42)], mat(colors[i % 6], .95), T((-10.2 + r.normal(0, .2), -2.6 + r.normal(0, .2), 1.05)) @ R(r.uniform(-25, 25), 'X') @ R(r.uniform(-25, 25), 'Y'), 14)
    for c, u, o in (((.55, .74, .98), u1, -.15), ((.98, .60, .60), u2, .30)):
        for i in range(7): puff(on(t, u - .009 * i, o + r.normal(0, .12), .18 + .05 * i) @ Vector((-.6, 0, 0)), .24 + .08 * i, c, .42 - .045 * i, cam, i)
    light((-32, 46), 4.6, (1, .93, .82), (.60, .74, 1), .62, .012); leaf = mat((.02, .04, .01), 1); sun = R(-32) @ R(44, 'X')
    for _ in range(520):
        x, y = r.normal((13, 6), (3.0, 2.8)); box((r.uniform(.25, .8), r.uniform(.25, .8), .02), leaf, sun @ T((x, y, 32 + r.uniform(0, 3))) @ R(r.uniform(0, 90)), 0)
    radio(cam, T((1.74, -1.30, -6.6)) @ R(-28, 'X') @ R(-7)); v = bpy.context.scene.view_settings; v.view_transform = 'Khronos PBR Neutral'; v.exposure = .15
    return cam, {'You': on(t, u1, -.15, .85), 'Rival': on(t, u2, .30, .9)}


def arcade(fine):
    """An arcade cabinet of 1990: a stadium, a dirt track and very few pixels."""
    cam = camera((0, -24, 26), (0, .55, 0), 40, 19.6); t = Track(paint.ARCADE, 2.0); st = .05; X, Y = (-12, 12), (-9, 9)
    gx, gy = np.meshgrid(np.arange(*X, st), np.arange(*Y, st)); d, s, o = (a.reshape(gx.shape) for a in t.near(gx.ravel(), gy.ravel())); u = s / t.long; off = soft(d, 1.0, 1.05)
    hill = lambda a, l, q, h: h * soft(u, a, a + l) * (1 - soft(u, a + l + q, a + l + q + l)) * (1 - off); z = hill(.105, .022, .02, .55) + hill(.355, .018, .0, .36) + hill(.40, .018, .0, .36) + hill(.445, .018, .0, .36) + hill(.80, .022, .02, .5)
    n = np.random.default_rng(3).random(gx.shape); c = np.where(((gx * 1.0 + gy * .0) // 1.2 % 2 == 0)[..., None], (.16, .50, .20), (.20, .57, .22)); road = np.array((.74, .45, .22)) * (1 - .10 * (n > .86))[..., None]; rut = (np.abs(np.abs(o + .12 * np.sin(u * 50)) - .34) < .07) | (np.abs(o + .5) < .05); road = np.where(rut[..., None], (.60, .34, .16), road); road = np.where((z > .06)[..., None], road * 1.12, road)
    c = np.where((off < .5)[..., None], road, c); c = np.where(((d > .90) & (d < 1.10))[..., None], np.where((np.floor(u * 116) % 2 == 0)[..., None], (.90, .16, .14), (.96, .96, .94)), c); f = np.abs(u - .035) * t.long
    c = np.where(((f < .34) & (d < .9))[..., None], np.where((((s / .17).astype(int) + np.floor(o / .17).astype(int)) % 2 == 0)[..., None], (.08, .08, .10), (.97, .97, .97)), c); H = lambda x, y: float(z[int((y - Y[0]) / st), int((x - X[0]) / st)])
    ny, nx = gx.shape; I = np.arange(nx * ny).reshape(ny, nx); mesh(np.stack([gx, gy, z], -1).reshape(-1, 3), np.stack([I[:-1, :-1], I[:-1, 1:], I[1:, 1:], I[1:, :-1]], -1).reshape(-1, 4), mat(vertex=True, rough=1), col=c.reshape(-1, 3))
    r = np.random.default_rng(4); wall = mat((.20, .22, .38), 1); shirts = [mat(q, 1) for q in ((.92, .25, .2), (.98, .8, .2), (.95, .95, .95), (.25, .5, .95), (.3, .75, .4), (.95, .5, .75))]; skin = [mat(q, 1) for q in ((.98, .78, .60), (.72, .48, .32), (.45, .28, .18))]
    for k in range(6):
        y = 6.1 + k * .75; h = .75 + k * .62; box((26, .75, h), wall, T((0, y, h / 2)), 0)
        for x in np.arange(-11, 11, .52): j = r.uniform(0, .22); (box((.34, .22, .42), shirts[r.integers(6)], T((x, y, h + .2 + j)), 0), box((.24, .22, .24), skin[r.integers(3)], T((x, y, h + .53 + j)), 0)) if r.random() < .93 else None
    for i, (w_, tx, bg, fg) in enumerate([(4.2, 'TURBO', (.95, .75, .1), (.8, .1, .1)), (4.2, 'ARENA', (.9, .15, .15), WHITE), (4.2, 'NITRO', (.1, .35, .85), WHITE), (4.2, 'ZOOM!', (.12, .12, .16), (.98, .82, .1)), (4.2, 'TURBO', (.95, .75, .1), (.8, .1, .1))]): x = -8.8 + i * 4.4; box((w_, .1, .80), mat(bg, 1), T((x, 5.68, .42)), 0); words(tx, .74, mat(fg, 1), T((x, 5.61, .43)) @ R(90, 'X'), 'PressStart2P')
    for x, y in paint.HAY: box((.85, .5, .5), mat((.95, .78, .30), 1), T((x, y, .25)) @ R(0), .0); [box((.06, .52, .52), mat((.7, .5, .15), 1), T((x + e, y, .25)), 0) for e in (-.2, .2)]
    for x, y in paint.TYRES: [lathe([(.16, -.1), (.34, -.1), (.36, 0), (.34, .1), (.16, .1)], mat(WHITE if k == 1 else (.13, .13, .16), 1), T((x, y, .11 + k * .22)), 14) for k in range(3)]
    for i, (x, y) in enumerate(paint.TREES): lathe([(0, 1.5), (.32, .95), (.2, .95), (.46, .45), (0, .45)], mat((.08, .38, .20), 1), T((x, y, 0)), 9, False); box((.14, .14, .5), mat((.4, .25, .12), 1), T((x, y, .25)), 0)
    x = Matrix.Scale(1.22, 4); u1, u2 = .137, .085; truck(on(t, u1, .1, 1.05, 0, -4) @ x, BLUE, 1, 0); rally(on(t, u2, -.35, .0, 5) @ x, RED, 2, 6)
    for i in range(8): p = on(t, u2 - .008 * i, -.35, .1) @ Vector((-.8, 0, 0)); box([.30 - .028 * i] * 3, mat((.96, .82, .60), 1), T(p + Vector((0, r.normal(0, .15), .08 * i))), 0)
    for i, uu in enumerate((.24, .52, .70)): borrow('DumpsterDive/Junk', 'Can', on(t, uu, (-.3, .35, 0)[i], .15), .8, (.98, .85, .15), 1)
    light((-40, 48), 3.4, (1, 1, 1), (.62, .66, .85), .8, .002); return cam, {'You': on(t, u1, .1, 2.0), 'Rival': on(t, u2, -.35, 1.1)}


def pick(fine):
    """Three cars on the workbench: choose yours."""
    cam = camera((0, -9.3, 4.5), (0, .0, -.05), 38); sheet(paint.bench(), (-6, 6), (-4, 2.4), 0, rough=.45, coat=.15); wall = paint.peg(); sheet(None, (-7, 7), (0, 5.5), m=mat(image=wall, rough=.8)).matrix_world = T((0, 2.4, 0)) @ R(90, 'X')
    for i, (x, f, c, k) in enumerate(((-2.2, buggy, BLUE, 1), (0, truck, RED, 2), (2.2, rally, (.98, .74, .08), 3))):
        lathe([(0, .10), (.90, .10), (.94, .07), (.94, 0)], mat((.16, .17, .20), .35, .5), T((x, 0, 0)), 64); lathe([(.90, .105), (.94, .105), (.945, .07), (.90, .07)], mat((c if i < 2 else (.45, .46, .5)), .4, emit=1.2 if i < 2 else 0), T((x, 0, .004)), 64); f(T((x, 0, .10)) @ R(-128 if i < 2 else -52) @ Matrix.Scale(1.18, 4), c, k, 14)
    steel, grip = mat((.75, .76, .8), .25, metal=1), mat((.9, .2, .12), .4)
    for x, l in ((-4.3, 1.3), (-3.95, 1.0), (-3.6, .8)): q = T((x, 2.2, 2.55)); tube([(0, 0, 0), (0, 0, -l)], .03, steel, q); lathe([(0, .34), (.075, .30), (.085, 0), (.05, -.05)], grip, q, 14)
    for i, x in enumerate((3.4, 3.95, 4.5)): wheel(.24, .2, WHITE if i % 2 else (.98, .8, .1), T((x, 2.25, 2.1 + .1 * (i % 2))))
    tube([(-1.2, 2.25, 2.62), (-.6, 2.25, 2.62)], .02, steel); borrow('DumpsterDive/Junk', 'Can3', T((-4.4, 1.3, 0)), .9); borrow('DumpsterDive/Junk', 'Cup', T((4.35, 1.1, 0)), .75)
    for x, y, a in ((-1.2, -1.75, 20), (3.7, -.9, 75)): q = T((x, y, .05)) @ R(a) @ R(90, 'Y'); tube([(0, 0, -.1), (0, 0, .5)], .018, steel, q); lathe([(0, -.5), (.055, -.48), (.06, -.12), (.03, -.08)], grip, q, 12)
    light((-30, 50), .7, (1, .95, .9), (.35, .45, .7), .35, .3)
    for x, p in ((-3, 300), (3.4, 220), (0, 200)): l = bpy.data.lights.new('l', 'AREA'); l.energy = p; l.size = 1.6; l.color = (1, .86, .68); o = bpy.data.objects.new('l', l); a = Vector((x, -2.2 if x else 1.5, 5)); o.matrix_world = T(a) @ (Vector((x * .5, 0, 0)) - a).to_track_quat('-Z', 'Y').to_matrix().to_4x4(); bpy.context.scene.collection.objects.link(o)
    bpy.context.scene.view_settings.view_transform = 'Khronos PBR Neutral'; cam.data.dof.use_dof = True; cam.data.dof.focus_distance = 9.9; cam.data.dof.aperture_fstop = 1.6
    return cam, {k: T((x, 0, z)) for k, x, z in (('You', -2.2, .98), ('Rival', 0, 1.18))}


def main(name, size=1., samples=64):
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; cam, tags = globals()[name](1 if size > .7 else .35); pix = name == 'arcade'
    if pix: size = .25
    c = s.cycles if hasattr(s, 'cycles') else None; s.render.engine = 'CYCLES'; c = s.cycles; c.samples = samples; c.use_denoising = not pix; c.max_bounces = 5; c.transparent_max_bounces = 40; c.use_adaptive_sampling = True; c.adaptive_threshold = .03
    s.render.resolution_x, s.render.resolution_y = int(1920 * size), int(1080 * size); tmp = tempfile.mkdtemp(); bpy.context.view_layer.update()
    if pix:
        c.pixel_filter_type = 'BOX'; c.filter_width = .01; v = s.view_layers[0]; v.use_pass_diffuse_color = v.use_pass_diffuse_direct = v.use_pass_diffuse_indirect = v.use_pass_normal = v.use_pass_z = True; i = s.render.image_settings
        if hasattr(i, 'media_type'): i.media_type = 'MULTI_LAYER_IMAGE'
        i.file_format = 'OPEN_EXR_MULTILAYER'; i.color_depth = '32'; s.render.filepath = tmp + '/a.exr'
    else: s.render.filepath = tmp + '/a.png'
    bpy.ops.render.render(write_still=True)
    from bpy_extras.object_utils import world_to_camera_view as see
    spots = {k: (lambda q: (q.x * 1920, (1 - q.y) * 1080))(see(s, cam, m.translation)) for k, m in tags.items()}
    im = finish.pixels(tmp + '/a.exr') if pix else Image.open(tmp + '/a.png').convert('RGB')
    finish.hud(im, name, spots).save(f'{HERE}/pictures/{name}.jpg' if size >= 1 or pix else f'{tempfile.gettempdir()}/{name}.jpg', quality=93); print('done', name)


if __name__ == '__main__': main(sys.argv[1], *(f(a) for f, a in zip((float, int), sys.argv[2:])))
