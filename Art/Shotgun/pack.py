"""Builds the models of Shotgun: Assets/Resources/Shotgun/Dibs.bytes and Icons.bytes. Needs `pip install bpy numpy scipy pillow`, and MODEL_STORAGE set
to a checkout of the Model-Storage repository; README.md says more.

    python3 pack.py            all of it (about a minute)
    python3 pack.py icons      only what is in the bag

borrow.py gets models out of the other games, motor.py makes cars of them, and things.py is what Shotgun has of its own. Where things stand is what
the game says: Assets/Scripts/Scenarios/Shotgun/Sim/Place.cs.

Dibs.bytes, little-endian: how many meshes; for each a letter count and its name, another count and its picture (under Resources; mostly none), how many
bones it has, for each bone its parent (int) and joint (3 floats), then points, corners, 6 floats (the box it fits in), with a picture also 4 (the
box of what it shows of that), then all points (3 ushort in that box), normals (3 sbyte and a 0), colours (red, green, blue, and what it is, see
KIND), with a picture also where on it (2 ushort) and a colour that it lets through (3 bytes, and 255 if this corner has the picture on at all), with
bones also 4 bone numbers and 4 weights (bytes) for each, and corners (ushort, or int from 65536 points on).
Icons.bytes: 8 pictures of 128 x 128, red, green, blue and alpha, from the bottom up.
"""
import math, os, random, re, struct, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '../..'); sys.path.insert(0, os.path.join(ROOT, 'Art/Shotgun/source'))
from PIL import Image
from folk import thing, index
from borrow import *
import motor, things
OUT = os.path.join(ROOT, 'Assets/Resources/Shotgun')

# what a corner's alpha says: 0-100 how shiny, 101-200 how much it glows, and these; borrow.py has the rest
KIND = dict(asphalt=210, floor=220, glass=230, paint=240)
GOODS = 'ExpressLane/Goods'
MESHES = []


def lay(back=False):
    """Blender's axes to Unity's: right, up, ahead. back: it looks towards -y there, and ahead here."""
    return np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0.]]) if back else np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0.]])


def bake(name, q, back=False, kind=None, skin=None, picture=''):
    """picture: what is on every corner that has a place on it."""
    if isinstance(q, Part): q = fine(q)
    g = np.linalg.norm(np.cross(q.p[:, 1] - q.p[:, 0], q.p[:, 2] - q.p[:, 0]), axis=1); q = q.pick(g > 1e-9); k = len(q) * 3
    if kind: q.a[:] = KIND[kind]
    M = lay(back); P, N = q.p.reshape(-1, 3) @ M.T, q.n.reshape(-1, 3) @ M.T; C = np.c_[np.clip(q.c.reshape(-1, 3), 0, 1) * 255 + .5, q.a.reshape(-1) + .5].astype(np.uint8)
    squeeze = lambda v, lo, hi: np.ascontiguousarray(np.rint((v - lo) / np.maximum(hi - lo, 1e-6) * 65535).astype(np.uint16)).view(np.uint8).reshape(len(v), -1)
    lo, hi = P.min(0), P.max(0); row = [squeeze(P, lo, hi), np.ascontiguousarray(np.rint(N * 127).astype(np.int8)).view(np.uint8), C]; bones, box_ = [], None
    if picture:
        on = np.repeat((np.abs(q.u) > 0).any((1, 2)), 3); u = q.u.reshape(-1, 2); a, b = u[on].min(0), u[on].max(0); box_ = (*a, *(b - a)); T = np.c_[np.clip(q.t.reshape(-1, 3), 0, 1) * 255 + .5, on * 255].astype(np.uint8); row += [squeeze(np.where(on[:, None], u, a), a, b), T]
    if skin:
        H, par = skin; w = q.w.reshape(-1, 17); o = np.argsort(-w, 1)[:, :4]; ww = np.take_along_axis(w, o, 1); ww /= ww.sum(1, keepdims=True); b = np.rint(ww * 255); b[:, 0] += 255 - b.sum(1); row += [o.astype(np.uint8), b.astype(np.uint8)]
        bones = [(int(par[i]), *(H[i] @ M.T)) for i in range(len(H))]
    u, inv = np.unique(np.concatenate(row, 1), axis=0, return_inverse=True); I = inv.reshape(-1, 3)[:, [0, 2, 1]].reshape(-1).astype(np.uint32)
    MESHES.append((name, picture, bones, box_, len(u), len(I), lo, hi, np.ascontiguousarray(u), I)); print(f'{name}: {len(I) // 3}, {np.round(lo, 2).tolist()} to {np.round(hi, 2).tolist()}', flush=True)


def write():
    with open(os.path.join(OUT, 'Dibs.bytes'), 'wb') as o:
        o.write(struct.pack('<i', len(MESHES)))
        for name, picture, bones, box_, n, k, lo, hi, u, I in MESHES:
            for w in (name, picture): o.write(bytes([len(w)]) + w.encode())
            o.write(struct.pack('<i', len(bones)))
            for b in bones: o.write(struct.pack('<i3f', *b))
            o.write(struct.pack('<2i6f', n, k, *lo, *hi)); at = 13
            if box_: o.write(struct.pack('<4f', *box_))
            o.write(u[:, :6].tobytes()); o.write(np.c_[u[:, 6:9], np.zeros(n, np.uint8)].tobytes()); o.write(u[:, 9:13].tobytes())
            for w in ([4, 4] if picture else []) + ([8] if bones else []): o.write(u[:, at:at + w].tobytes()); at += w
            o.write((I.astype(np.uint16) if n < 65536 else I).tobytes())
    print('Dibs.bytes', round(os.path.getsize(os.path.join(OUT, 'Dibs.bytes')) / 1e6, 2), 'MB', sum(m[5] for m in MESHES) // 3, 'triangles')


# --- the game's own numbers

place = open(os.path.join(ROOT, 'Assets/Scripts/Scenarios/Shotgun/Sim/Place.cs')).read()
LANE, DEEP, WIDE, GOAL, ROAD0, ROAD1 = 4.3, 5.3, 2.85, 74., 39.8, 47.8; SIDE = LANE + DEEP
for n, v in (('Lane', LANE), ('Deep', DEEP), ('Space', WIDE), ('Goal', GOAL), ('RoadFrom', ROAD0), ('RoadTo', ROAD1)): assert float(re.search(r'\b' + n + r' = ([\d.]+)f', place)[1]) == v, n
row = lambda k: 3.2 + (k + .5) * WIDE
lit = lambda k: 101 + 99 * k
code = lambda k: (KIND[k], 0, 0, 0)

# --- goods, as they lie about; a little larger than life

upright = lambda q, high: things.stand(q, high)
def bag():
    t = things; return [(n, upright(f(), h), a, b) for n, f, h, a, b in (('Melon', t.melon, .42, 30, 14), ('Milk', t.carton, .55, 24, 12), ('Drink', t.can, .48, 0, 10), ('Umbrella', t.umbrella, .95, 25, 16), ('Bread', t.loaf, .20, 24, 30), ('Balloons', t.balloons, 1.35, 15, 4), ('Key', t.key, .62, -24, 6), ('Aerial', t.aerial, .95, 34, 24))]


def icons(goods_):
    """Drawn right here: every triangle from the front and a little above, the nearest one wins, four times as large and then smaller."""
    out = []; S = 512; pic = np.asarray(Image.open(os.path.join(RES, GOODS + '.png')).convert('RGB'), float)[::-1] / 255
    for _, g, a, b in goods_:
        q = g.at(rot('x', b) @ rot('z', a)); lo, hi = q.lo, q.hi; k = S * .88 / max(hi[0] - lo[0], hi[2] - lo[2]); X = (q.p[..., 0] - (lo[0] + hi[0]) / 2) * k + S / 2; Y = (q.p[..., 2] - (lo[2] + hi[2]) / 2) * k + S / 2; D = q.p[..., 1]
        im = np.zeros((S, S, 4)); z = np.full((S, S), 1e9); painted = (np.abs(q.u) > 0).any((1, 2)); H = np.array([-.45, -1.45, .7]); H /= np.linalg.norm(H)
        for i in range(len(q)):
            x, y, d = X[i], Y[i], D[i]; x0, x1, y0, y1 = int(max(x.min(), 0)), int(min(x.max() + 1, S - 1)), int(max(y.min(), 0)), int(min(y.max() + 1, S - 1)); e = (x[1] - x[0]) * (y[2] - y[0]) - (x[2] - x[0]) * (y[1] - y[0])
            if e < 1e-9 or x1 < x0 or y1 < y0: continue
            gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5); u = ((gx - x[0]) * (y[2] - y[0]) - (x[2] - x[0]) * (gy - y[0])) / e; w = ((x[1] - x[0]) * (gy - y[0]) - (gx - x[0]) * (y[1] - y[0])) / e
            dd = d[0] + u * (d[1] - d[0]) + w * (d[2] - d[0]); hit = (u >= -.001) & (w >= -.001) & (u + w <= 1.001) & (dd < z[y0:y1 + 1, x0:x1 + 1])
            if not hit.any(): continue
            r = np.stack([1 - u - w, u, w], -1)[hit]; n = r @ q.n[i]; n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9); c = r @ q.c[i]
            if painted[i]: t = r @ q.u[i]; c = c * pic[np.clip((t[:, 1] * len(pic)).astype(int), 0, len(pic) - 1), np.clip((t[:, 0] * pic.shape[1]).astype(int), 0, pic.shape[1] - 1)]
            shine = q.a[i, 0]; gloss = .75 if shine > 200 else min(shine, 100) / 100; light = .60 + .52 * np.clip(n @ np.array([-.45, -.55, .7]), 0, 1) + .10 * n[:, 2]; gleam = np.clip(n @ H, 0, 1) ** 40 * gloss * .8
            z[y0:y1 + 1, x0:x1 + 1][hit] = dd[hit]; im[y0:y1 + 1, x0:x1 + 1][hit] = np.c_[np.clip(c * light[:, None] + .02 + gleam[:, None], 0, 1), np.ones(len(c))]
        a_ = im[..., 3:]; c = (im[..., :3] * a_).reshape(128, 4, 128, 4, 3).sum((1, 3)); a4 = a_.reshape(128, 4, 128, 4).sum((1, 3)); out.append(np.dstack([c / np.maximum(a4, 1e-6)[..., None], a4 / 16]))
    all_ = (np.clip(np.concatenate(out), 0, 1) * 255 + .5).astype(np.uint8); open(os.path.join(OUT, 'Icons.bytes'), 'wb').write(all_.tobytes()); return all_


# --- the shop

STEEL, CREAM, RED = '#d3d8de', '#efe9da', '#d8412c'
def shop():
    t = things; clear = []
    o = [Part([(-10, -16, 0), (10, -16, 0), (10, 0.2, 0), (-10, 0.2, 0)], [(0, 1, 2), (0, 2, 3)], rgb('#cfc8b6'), code('floor'))]
    b = lambda *k: ['%02d_Goods' % i for i in k]
    for x, bays, tint in ((-6.4, b(5, 13, 8, 16, 39, 22), '#2f7be8'), (-2.9, b(14, 28, 19, 20, 44, 23), '#2f7be8'), (2.9, b(29, 16, 36, 8, 31, 45), RED), (6.4, b(22, 39, 20, 5, 19, 13), RED)): o += t.shelf(x, -9.4, bays, tint)
    for x in (4.6, -4.6, 7.6, -7.6): o.append(t.counter().at(move(x, -2.9) @ rot('z', 0 if x > 0 else 180)))
    o.append(t.table(1.5, 1.5, .9, '#e8463c').at(move(0, -9.4)))
    for i, (x, y, w, d) in enumerate(((-4.65, -15.4, 1.1, .9), (0, -15.4, 1.1, .9), (4.65, -15.4, 1.1, .9), (-9.4, -9.4, .9, 1.1), (9.4, -9.4, .9, 1.1))): o.append(t.crate(w, d, .7, seed=i).at(move(x, y)))
    # along the walls
    sorts = [(('04_Goods', 0), ('06_Goods', 1), ('07_Goods', 0), ('10_Goods', 1)), (('06_Goods', 0), ('04_Goods', 1), ('10_Goods', 0), ('07_Goods', 1)), (('07_Goods', 0), ('07_Goods', 1), ('04_Goods', 2), ('06_Goods', 1))]
    for s in (-1, 1):
        for i, y in enumerate((-14.6, -13.7, -12.8, -11.9, -11.0)): g = []; m = move(s * 9.47, y) @ rot('z', -90 * s); o += [q.at(m) for q in t.fridge(sorts[(i + (s > 0)) % 3], glass=g)]; clear += [q.at(m) for q in g]
        for y in (-7.2, -5.4): o.append(t.chest().at(move(s * 9.44, y) @ rot('z', -90 * s)))
        for i, x in enumerate((1.8, 2.7, 6.4, 7.3, 8.2)): o.append(t.fridge(sorts[i % 3])[0].at(move(s * x, -15.58) @ rot('z', 180) @ size(1, .9, .62)))
        o += [box(s * 2.9 - .012, s * 2.9 + .012, -6.0, -5.976, 1.3, 1.75, STEEL, CHROME, .003), drum(.26, .26, 0, .03, '#e8341f', 60, 40, soft=.008).at(move(s * 2.9, -5.97, 1.88) @ rot('x', 90)), drum(.215, .215, .028, .034, '#ffd23a', 60, 40).at(move(s * 2.9, -5.97, 1.88) @ rot('x', 90)), drum(.17, .17, .033, .038, '#e8341f', 60, 40).at(move(s * 2.9, -5.97, 1.88) @ rot('x', 90))]
        for i in range(3): o.append(t.carts(1).at(move(s * (9.1 - i * .01), -1.25 - i * .27)))
        o += [box(s * 10 - .12, s * 10 + .12, -16.2, .2, 0, 3.6, '#cfc6ae', 12, .01), box(*sorted((s * 9.86, s * 9.89)), -16, 0, 1.0, 1.25, '#e8463c', 45, .008), box(*sorted((s * 9.86, s * 9.90)), -16, 0, 0, .14, '#5b3a2c', 30, .008), box(*sorted((s * 9.865, s * 9.89)), -16, 0, 1.28, 1.31, '#f2b632', 45, .004)]
    o.append(t.wet().at(move(1.9, -1.3) @ rot('z', 70)))
    # the front: a low wall, posts, and a beam over it all
    for s in (-1, 1):
        x = sorted((s * 2.3, s * 10)); o += [box(*x, -.12, .12, 0, .5, '#8c2f28', 25, .012), box(*x, -.15, .15, .49, .53, STEEL, CHROME, .012)]
        for x in (2.3, 4.2, 6.1, 8.05, 9.95): o.append(box(s * x - .055, s * x + .055, -.09, .09, 0, 3, STEEL, CHROME, .02, 3))
        o.append(box(*sorted((s * 2.36, s * 9.9)), -.045, .045, 1.9, 1.96, STEEL, CHROME, .014))
    o += [box(-10, 10, -.16, .16, 2.75, 3.05, RED, 55, .02, 3), box(-.7, .7, -.22, -.14, 2.79, 3.02, '#1c6b3f', 40, .015), box(-.62, .62, -.228, -.215, 2.83, 2.98, '#36d17a', lit(.9), .006), box(-2.3, 2.3, -.8, -.1, .002, .016, '#33363c', 8, .004)]
    for i in range(14): o.append(box(-2.2 + i * .33, -2.0 + i * .33, -.78, -.12, .016, .020, '#23252a', 8, .001))
    bake('Shop', put(o), picture=GOODS)
    bake('Fridge glass', put(clear))
    # what is only there once the camera has come inside: the wall behind it, and the ceiling with its lights
    o = [box(-10.12, 10.12, -16.3, -16.08, 0, 3.6, '#c9bfa6', 12, .01), box(-10.12, 10.12, -16.3, .3, 3.6, 3.8, '#a59c88', 10, .01)]
    for x in (-4.6, 0, 4.6):
        for y in (-13.5, -9.4, -5.4, -1.9): o += [box(x - .95, x + .95, y - .16, y + .16, 3.53, 3.6, '#e9ebee', 40, .012), box(x - .9, x + .9, y - .05, y + .05, 3.49, 3.55, '#fff2d8', lit(1), .02)]
    bake('Roof', put(o))
    f = [box(0, 2.3, -.045, .045, 0, .09, STEEL, CHROME, .012), box(0, 2.3, -.045, .045, 2.62, 2.74, STEEL, CHROME, .012), box(0, .08, -.045, .045, .06, 2.65, STEEL, CHROME, .012), box(2.22, 2.3, -.045, .045, .06, 2.65, STEEL, CHROME, .012)]
    for s in (-1, 1): f.append(tube([(.13, s * .02, .88), (.13, s * .085, .92), (.13, s * .085, 1.42), (.13, s * .02, 1.46)], .014, '#d5402c', 60, 10))
    bake('Door', put(f))
    pane = lambda x0, x1, y0, y1, z0, z1: box(x0, x1, y0, y1, z0, z1, '#9fc7d8', KIND['glass'], .001)
    bake('Door glass', pane(.08, 2.22, -.01, .01, .09, 2.62)); bake('Shop glass', put([pane(*sorted((s * 2.36, s * 9.9)), -.02, .02, .5, 2.75) for s in (-1, 1)]))
    # the outside of it
    o = []
    for s in (-1, 1): o += [box(*sorted((s * 10.1, s * 44)), -.3, .3, 0, 5.4, '#6b3a30', 15, .02), box(*sorted((s * 10.1, s * 44)), -.4, .45, 5.2, 5.5, '#c9bfa6', 25, .03), box(*sorted((s * 10.4, s * 44)), .3, 1.6, 0, .14, '#8d8a82', 20, .03), box(*sorted((s * 10.1, s * 44)), .3, .36, .14, .7, '#4c2a24', 15, .015)]
    for s in (-1, 1):
        for i in range(6): x = s * (13 + i * 5); o += [box(x - .10, x + .10, .28, .42, 0, 5.25, '#7a463a', 15, .02), box(x + 1.6, x + 1.9, .3, .42, 2.5, 2.9, '#ffce8a', lit(.8), .03), box(x + 1.55, x + 1.95, .28, .46, 2.88, 2.96, '#2b2e33', 40, .015)]
    o += [box(-10.1, 10.1, -.1, .35, 3.05, 5.4, RED, 50, .03), box(-10.2, 10.2, -.2, .45, 5.35, 5.6, '#f6f1e2', 40, .03), box(-10.1, 10.1, .34, .37, 3.35, 3.45, '#f6f1e2', 50, .01)]
    for i in range(20): x = -10 + i; o.append(awning(x, x + 1, '#f2b632' if i % 2 == 0 else '#fbf5e6'))
    bake('Front', put(o)); bake('Till', things.till())


def awning(x0, x1, c):
    """A stripe of what keeps the rain off the shop's window: down to the street, with a rounded flap."""
    P, n = [], 8
    v = [(x0, .33, 3.12), (x1, .33, 3.12), (x1, 1.75, 2.92), (x0, 1.75, 2.92)]; P += [(v[1], v[0], v[3]), (v[1], v[3], v[2])]
    for i in range(n): a, b = i / n, (i + 1) / n; low = lambda t: 2.92 - .10 - .10 * math.sin(t * math.pi); xa, xb = x0 + a, x0 + b; q = [(xa, 1.75, 2.92), (xb, 1.75, 2.92), (xb, 1.78, low(b)), (xa, 1.78, low(a))]; P += [(q[1], q[0], q[3]), (q[1], q[3], q[2])]
    P = np.array(P); P = np.concatenate([P, P[:, ::-1] - (0, 0, .012)]); g = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); g /= np.linalg.norm(g, axis=1, keepdims=True); k = len(P) // 2; C = np.repeat(rgb(c)[None], len(P), 0); C[k:] *= .6; return Fine(P, np.repeat(g[:, None], 3, 1), np.repeat(C[:, None], 3, 1), np.full(len(P), 25.))


# --- outside

LIT = (.5, 0, 1, 0)
def lump(c, a, seed):
    """Something that was torn off: nothing about it is even."""
    q = ball(c, a, 9, 5); r = np.random.default_rng(seed); way = r.normal(size=(7, 3)); way /= np.linalg.norm(way, axis=1)[:, None]; far = r.uniform(.45, .8, 7)
    for w, d in zip(way, far): over = np.maximum(0, q.p @ w - d); q.p = q.p - over[..., None] * w  # cut flat on seven sides
    q.p = q.p * .62; n = np.cross(q.p[:, 1] - q.p[:, 0], q.p[:, 2] - q.p[:, 0]); q.n = np.repeat((n / np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None])[:, None], 3, 1); return q

def lines():
    c, w, z, o = '#aeb6bd', .11, .012, []; paint = code('paint')
    def bar(x0, x1, y0, y1): o.append(Part([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [(0, 1, 2), (0, 2, 3)], rgb(c), paint))
    for side in (-1, 1):
        for a in (LANE, SIDE + .8):
            x0, x1 = sorted((side * a, side * (a + DEEP)))
            for k in range(0, 25):
                y = 3.2 + k * WIDE
                if ROAD0 - 1 < y < ROAD1 + 1: continue
                bar(x0, x1, y - w / 2, y + w / 2)
        for y0, y1 in ((3.2, ROAD0 - 1.9), (ROAD1 + 2, 3.2 + 24 * WIDE)): x = side * SIDE; bar(x - w / 2, x + w / 2, y0, y1)
    for x, y, up in ((2.2, 14.5, 1), (-2.2, 18, -1), (-2.2, 31, -1), (2.2, 36, 1), (2.2, 58, 1), (-2.2, 64, -1)):
        bar(x - .09, x + .09, y - .9, y + .4); o.append(Part([(x - .38, y + (.4 if up > 0 else -.9), z), (x + .38, y + (.4 if up > 0 else -.9), z), (x, y + (1.15 if up > 0 else -1.65), z)], [(0, 1, 2) if up > 0 else (0, 2, 1)], rgb(c), paint))
    for k in (-1, 1):
        for y in (ROAD0 - .35, ROAD1 + .35): bar(*sorted((k * .3, k * LANE)), y - .15, y + .15)
    for i in range(-14, 15): bar(i * 4 - 1, i * 4 + 1, 43.7, 43.9)
    for i in range(9): bar(-3.9 + i * .92, -3.4 + i * .92, 1.4, 2.8)  # where one crosses in front of the shop
    # the fire lane before the family car
    c = '#e8b92c'
    for i in range(8): bar(-3.3 + i * .95, -2.75 + i * .95, GOAL - 3.6, GOAL - 3.35)
    return put(o)

def outside():
    g = lambda x0, x1, y0, y1, z, c, k: Part([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [(0, 1, 2), (0, 2, 3)], rgb(c), code(k))
    bake('Ground', put([g(-90, 90, 0, 150, 0, '#2b2e33', 'asphalt'), g(-90, -10, -40, 0, 0, '#2b2e33', 'asphalt'), g(10, 90, -40, 0, 0, '#2b2e33', 'asphalt'), g(-10, 10, -40, -16, 0, '#2b2e33', 'asphalt')]))
    bake('Lines', lines())
    o = []; kerb, grass = lambda *k: box(*k, '#8d8a82', 18, .035, 3), lambda *k: box(*k, '#33502c', 6, .02)
    for s in (-1, 1):
        # islands at the ends of the rows, and where the road is
        for a in (LANE, SIDE + .8):
            for y0, y1 in ((ROAD0 - 1.7, ROAD0 - .5), (ROAD1 + .6, ROAD1 + 1.7), (3.2 + 24 * WIDE + .1, 3.2 + 24 * WIDE + 1.5)): x = sorted((s * (a + .2), s * (a + DEEP - .1))); o += [kerb(*x, y0, y1, 0, .16), grass(x[0] + .12, x[1] - .12, y0 + .12, y1 - .12, .1, .2)]; o += [plain('Den/Street', f'Bush{i % 2}_Street').at(move(x[0] + .75 + i * 1.2, (y0 + y1) / 2, .02) @ rot('z', i * 70 + y0 * 31) @ size(.36, .36, .34)) for i in range(4)]
        o += [grass(*sorted((s * 16.2, s * 90)), 2, ROAD0 - .6, 0, .16), grass(*sorted((s * 16.2, s * 90)), ROAD1 + .6, 80, 0, .16), kerb(*sorted((s * 15.9, s * 16.2)), 2, ROAD0 - .6, 0, .2), kerb(*sorted((s * 15.9, s * 16.2)), ROAD1 + .6, 80, 0, .2)]
        for y in range(9, 80, 7):  # and what grows between the trees
            if not ROAD0 - 2 < y < ROAD1 + 2: o.append(plain('Den/Street', f'Bush{y % 2}_Street').at(move(s * (17.8 + (y * 37 % 10) / 8), y + 1.2, -.05) @ rot('z', y * 53) @ size(.8)))
    o += [kerb(-90, 90, 80, 82, 0, .16), kerb(-90, 90, 93, 95, 0, .16)]
    q = put(o); bush = q.a < 13; q.c[bush] *= .62; bake('Verge', q)
    # what is across the street: shops, half of them without lights
    row_, x, o = ['shop_pizza', 'shop_books', 'shop_cafe', 'shop_flowers', 'shop_bakery', 'shop_arcade', 'shop_market'], -46, []
    for i in range(12): n = row_[i * 3 % 7]; w = index()[n]['size'][0]; o.append(thing(n).at(move(x + w / 2, 99, .15))); x += w + .4
    bake('Shops', put(o))
    r = random.Random(4); o = []
    for s in (-1, 1):
        for y in range(6, 80, 7):
            if ROAD0 - 3 < y < ROAD1 + 3: continue
            o.append(plain('Den/Street', f'Tree{y % 4}_Street', 8).at(move(s * (20 + r.uniform(0, 2.5)), y + r.uniform(-1.5, 1.5), .1) @ rot('z', r.uniform(0, 360)) @ size(r.uniform(.68, .92))))
    q = put(o); q.c *= .72; bake('Trees', q)
    sign = [box(-.2, .2, -.2, .2, 0, 6, STEEL, CHROME, .04, 3), box(-3.4, 3.4, -.38, .38, 5.95, 9.25, '#3a2220', 40, .08, 3), box(-3.2, 3.2, -.41, .41, 6.1, 9.1, RED, lit(.55), .05), box(-2.7, 2.7, -.36, .36, 4.65, 5.85, '#2b2e33', 40, .05, 3), box(-2.6, 2.6, -.39, .39, 4.75, 5.75, '#f6f1e2', lit(.7), .04)]
    # a cart, for whoever can't read
    for f in (-1, 1): sign.append(put([tube([(x, f * .43, z) for x, z in line], w, '#fff6e0', lit(.9), 8) for line, w in ((((-1.9, 8.55), (-1.35, 8.55), (-.75, 7.25), (1.15, 7.25)), .09), (((-1.18, 8.15), (1.65, 8.15), (1.2, 7.25)), .09), (((-1.0, 7.7), (1.42, 7.7)), .06), (((-.2, 8.15), (-.05, 7.25)), .06), (((.7, 8.15), (.6, 7.25)), .06))] + [ball('#fff6e0', lit(.9), 16, 10, move(x, f * .43, 6.75) @ size(.2, .06, .2)) for x in (-.6, 1.0)]))
    bake('Sign', put(sign)); lamp = things.lamp(); bake('Lamp', lamp)
    pole = lamp.at(rot('y', 90) @ rot('z', 90)); lo, hi = pole.lo, pole.hi; bake('Lamp down', pole.at(move(-(lo[0] + hi[0]) / 2, 0, .16)))
    # cars, looking ahead. Whatever is PAINT gets its colour from the game
    m = motor; bake('Saloon', m.other('Saloon'), True); bake('Estate', m.estate(), True); bake('Van', m.other('Van'), True); bake('Sport', m.sport(), True); bake('Taxi', m.taxi(), True)
    for i, q in enumerate((m.taxi(True), m.other('Van', True), m.other('Saloon', True), m.other('Cruiser', True, False))): bake(f'Fast {i}', q, True)
    bake('Burnt', m.burnt(), True); car, door, glass = m.family(); bake('Ride', car, True); bake('Ride door', door, True); bake('Ride glass', glass, True)
    t = things; bake('Carts', t.carts(9)); one = t.carts(1); one = one.at(move(*(-(one.lo + one.hi) / 2 * (1, 1, 0)))).at(rot('z', 180)); bake('Cart', one, True)
    full = [one] + [t.sack(k).at(move(x, y, .42) @ rot('z', a)) for k, (x, y, a) in enumerate(((-.09, .12, 10), (.09, -.14, 60), (.02, .30, 100)))]; bake('Mom cart', put(full), True, picture=GOODS)
    bake('Cone', put([t.cone().at(move(x, y * .1) @ rot('z', x * 90)) for x, y in ((-1.4, 1), (-.7, -1), (0, 1), (.7, -1), (1.4, 0))])); bake('Hole', t.hole())
    bake('Crates', put([t.cardboard(c, i).at(move(x, y, z) @ rot('z', a)) for i, (x, y, z, a, c) in enumerate(((-1.2, 0, 0, 8, '#bd8850'), (-.6, .05, 0, -14, '#a97340'), (0, -.03, 0, 22, '#bd8850'), (.6, .04, 0, 3, '#a97340'), (1.2, 0, 0, -9, '#bd8850'), (-.35, 0, .4, 30, '#bd8850')))]))
    # up in the air, and down again
    bake('Heli', motor.heli(), True); bake('Tornado', t.tornado()); bake('Cow', motor.cow(), True); bake('Dog', motor.dog(), True)
    for i in range(4): bake(f'Goose {i}', motor.goose(i / 4), True)
    bake('Boom', t.boom()); bake('Flame', t.flame()); sm = t.cloud(3); sm.c[:] = rgb('#3c3e42'); sm.a[:] = 0; bake('Smoke', sm)
    bake('Bit', ball('#ffffff', lit(1), 10, 6, np.diag([.55, .55, .55, 1.]))); bake('Chunk', lump('#23252a', 20, 3)); bake('Rind', lump('#e8303a', 75, 5))
    zig, o, at = random.Random(5), [], (0., 0.)
    for i in range(14):
        to = (0, 0) if i == 13 else (zig.uniform(-1.3, 1.3), zig.uniform(-.7, .7)); z1, z0 = 40 - i * 40 / 14, 40 - (i + 1) * 40 / 14; w = .11
        v = [(at[0] + sx * w, at[1] + sy * w, z1) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] + [(to[0] + sx * w, to[1] + sy * w, z0) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        o.append(Part(v, [t for k in range(4) for t in ((k, 4 + k, 4 + (k + 1) % 4), (k, 4 + (k + 1) % 4, (k + 1) % 4))], rgb('#dff3ff'), LIT)); at = to
    bake('Strike', put(o)); bake('Milk pool', things.pool())
    n = 48; ring = [(math.cos(i * 2 * math.pi / n) * r_, math.sin(i * 2 * math.pi / n) * r_, 0) for r_ in (.86, 1) for i in range(n)]; f = [t for i in range(n) for t in ((i, n + i, n + (i + 1) % n), (i, n + (i + 1) % n, (i + 1) % n))]
    bake('Ring', Part(ring, f, (1, 1, 1), LIT)); bake('Disc', Part([(0, 0, 0)] + ring[n:], [(0, i + 1, (i + 1) % n + 1) for i in range(n)], (1, 1, 1), LIT))
    m = 24; cone = [(0, 0, 0)] + [(math.cos(i * 2 * math.pi / m), math.sin(i * 2 * math.pi / m), 1) for i in range(m)]; bake('Beam', Part(cone, [(0, (i + 1) % m + 1, i + 1) for i in range(m)], (1, 1, 1), LIT, True))
    dome = []; faces = []; a_, b_ = 32, 9
    for j in range(b_ + 1):
        e = math.radians(-6 + 96 * j / b_)
        for i in range(a_): t = i * 2 * math.pi / a_; dome.append((math.cos(t) * math.cos(e), math.sin(t) * math.cos(e), math.sin(e)))
    for j in range(b_):
        for i in range(a_): p0, p1, p2, p3 = j * a_ + i, j * a_ + (i + 1) % a_, (j + 1) * a_ + (i + 1) % a_, (j + 1) * a_ + i; faces += [(p0, p2, p1), (p0, p3, p2)]
    bake('Sky', Part(dome, faces, (0, 0, 0), code('glass'), True))


# --- people, with Hush's bodies; the bones come along

def somebody(name, base, *hues):
    q, H, par = cloth(base, *hues); bake(name, q, True, skin=(H, par), picture='Hush/People/' + base)


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); all_ = bag(); icons(all_)
    if sys.argv[1:] == ['icons']: sys.exit()
    for n, q, *_ in all_: bake(n, q, True, picture=GOODS if n == 'Milk' else '')
    for i, (n, h) in enumerate((('16', .34), ('29', .30), ('02', .36), ('32', .2))): bake(f'Food {i}', upright(goods('ExpressLane/Goods', n + '_Goods'), h), picture=GOODS)
    shop(); outside()
    somebody('Red', 'Denim', '#e23b30', '#23252e', '#7a4a24', '#f0c4a0', '#f4f4f0'); somebody('Blue', 'Hoodie', '#2f7be8', '#2a3350', '#2c1d14', '#e2ab84', '#f4f4f0'); somebody('Mom', 'Lady', '#c8504a', '#30343f', '#4a2d1a', '#e2ab84', '#eeeeee'); somebody('Clerk', 'Hoodie', '#3f9e4d', '#2b2d36', '#1b1512', '#8a5a3a', '#f4f4f0')
    write()
