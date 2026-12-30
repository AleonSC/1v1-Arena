"""Builds the models of Shotgun: Assets/Resources/Dibs/Dibs.bytes and Icons.bytes. Needs `pip install bpy numpy pillow`, and MODEL_STORAGE set to a
checkout of the Model-Storage repository; README.md says more.

    python3 pack.py            all of it (about a minute)
    python3 pack.py icons      only what is in the bag

The tools and the people come from the mock-up (Mockups/Shotgun). Where things stand is what the game says: Assets/Scripts/Scenarios/Dibs/Sim/Place.cs.

Dibs.bytes, little-endian: how many meshes; for each a letter count, its name, how many bones it has, for each bone its parent (int) and joint (3
floats), then points, corners, 6 floats (the box it fits in), then all points (3 ushort in that box), normals (3 sbyte and a 0), colours (red, green,
blue, and what it is, see KIND), with bones also 4 bone numbers and 4 weights (bytes) for each, and corners (ushort, or int from 65536 points on).
Icons.bytes: 8 pictures of 128 x 128, red, green, blue and alpha, from the bottom up.
"""
import math, os, random, re, struct, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '../..'); sys.path.insert(0, os.path.join(ROOT, 'Mockups/Shotgun'))
import folk
from folk import Part, join, move, rot, size, rgb, thing, hush, index
from lot import B, ride, fob, puddle, tinted, pushed
OUT = os.path.join(ROOT, 'Assets/Resources/Dibs')

# what a corner's alpha says: 0-100 how shiny, 101-200 how much it glows, and these
KIND = dict(asphalt=210, floor=220, glass=230, paint=240)
MESHES = []


def lay(p, back=False):
    """Blender's axes to Unity's: right, up, ahead. back: it looks towards -y there, and ahead here."""
    M = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0.]]) if back else np.array([[1, 0, 0], [0, 0, 1], [0, 1, 0.]])
    return M


def bake(name, p, back=False, kind=None, skin=None, glass=False):
    """glass: only what one can see through; otherwise that is dark and shiny."""
    f, c, m, s = p.f, p.c, p.m, p.s
    v = p.v; n = np.cross(v[f[:, 1]] - v[f[:, 0]], v[f[:, 2]] - v[f[:, 0]]); a = np.linalg.norm(n, axis=1); ok = a > 1e-10
    clear = m[:, 3] > .5
    if glass == 'only': ok &= clear
    if glass == 'none': ok &= ~clear
    f, c, m, s, n, a = f[ok], c[ok], m[ok], s[ok], n[ok], a[ok]; clear = clear[ok]
    flat = n / a[:, None]; soft = np.zeros_like(v); key = np.round(v, 4); _, inv = np.unique(key, axis=0, return_inverse=True); inv = inv.ravel(); acc = np.zeros((inv.max() + 1, 3))
    for k in range(3): np.add.at(acc, inv[f[:, k]], np.where(s[:, None], n, 0))
    soft = acc[inv]; soft /= np.maximum(np.linalg.norm(soft, axis=1, keepdims=True), 1e-9)
    N = np.where(s[:, None, None], soft[f], flat[:, None, :]); P = v[f]
    shine = np.clip((1 - m[:, 0]) * 100, 0, 100); shine = np.where(m[:, 1] > .5, np.maximum(shine, 70), shine)
    code = np.where(m[:, 2] > .04, 101 + np.clip(m[:, 2], 0, 1) * 99, shine)
    code = np.where(m[:, 0] >= 200, m[:, 0], code)  # said outright
    if glass is False: code = np.where(clear, 96, code); c = np.where(clear[:, None], c * .35, c)
    if kind: code = np.full(len(f), KIND[kind])
    C = np.repeat(np.c_[np.clip(c, 0, 1) * 255 + .5, code][:, None], 3, 1).astype(np.uint8)
    M = lay(p, back); P = P.reshape(-1, 3) @ M.T; N = N.reshape(-1, 3) @ M.T; C = C.reshape(-1, 4)
    I = np.arange(len(P)).reshape(-1, 3)[:, [0, 2, 1]]
    lo, hi = P.min(0), P.max(0); q = np.ascontiguousarray(np.rint((P - lo) / np.maximum(hi - lo, 1e-6) * 65535).astype(np.uint16)); nq = np.ascontiguousarray(np.rint(N * 127).astype(np.int8))
    row = [q.view(np.uint8).reshape(-1, 6), nq.view(np.uint8), C]; bones = []
    if skin:
        W, H, par = skin; w = W[f.reshape(-1)]; o = np.argsort(-w, 1)[:, :4]; ww = np.take_along_axis(w, o, 1); ww /= ww.sum(1, keepdims=True); b = np.rint(ww * 255); b[:, 0] += 255 - b.sum(1); row += [o.astype(np.uint8), b.astype(np.uint8)]
        bones = [(int(par[i]), *(H[i] @ M.T)) for i in range(len(H))]
    u, inv = np.unique(np.concatenate(row, 1), axis=0, return_inverse=True); I = inv.reshape(-1)[I.reshape(-1)].astype(np.uint32); u = np.ascontiguousarray(u)
    MESHES.append((name, bones, len(u), len(I), lo, hi, u, I)); print(f'{name}: {len(I) // 3}, {np.round(hi - lo, 2)}', flush=True)


def write():
    with open(os.path.join(OUT, 'Dibs.bytes'), 'wb') as o:
        o.write(struct.pack('<i', len(MESHES)))
        for name, bones, n, k, lo, hi, u, I in MESHES:
            o.write(bytes([len(name)]) + name.encode()); o.write(struct.pack('<i', len(bones)))
            for b in bones: o.write(struct.pack('<i3f', *b))
            o.write(struct.pack('<2i6f', n, k, *lo, *hi)); o.write(u[:, :6].tobytes()); o.write(np.c_[u[:, 6:9], np.zeros(n, np.uint8)].tobytes()); o.write(u[:, 9:13].tobytes())
            if bones: o.write(u[:, 13:21].tobytes())
            o.write((I.astype(np.uint16) if n < 65536 else I).tobytes())
    print('Dibs.bytes', round(os.path.getsize(os.path.join(OUT, 'Dibs.bytes')) / 1e6, 2), 'MB', sum(m[3] for m in MESHES) // 3, 'triangles')


# --- the game's own numbers

place = open(os.path.join(ROOT, 'Assets/Scripts/Scenarios/Dibs/Sim/Place.cs')).read()
LANE, DEEP, WIDE, GOAL, ROAD0, ROAD1 = 4.3, 5.3, 2.85, 74., 39.8, 47.8; SIDE = LANE + DEEP
for n, v in (('Lane', LANE), ('Deep', DEEP), ('Space', WIDE), ('Goal', GOAL), ('RoadFrom', ROAD0), ('RoadTo', ROAD1)): assert float(re.search(r'\b' + n + r' = ([\d.]+)f', place)[1]) == v, n
row = lambda k: 3.2 + (k + .5) * WIDE
SHINY, MATT, METAL = (.25, 0, 0, 0), (.8, 0, 0, 0), (.35, 1, 0, 0)
lit = lambda k: (.5, 0, k, 0)
code = lambda k: (KIND[k], 0, 0, 0)
R = random.Random(11)

# --- goods, as they lie about; a little larger than life

def upright(p, high, turn=0): p = p.at(rot('z', turn)); lo, hi = p.v.min(0), p.v.max(0); return p.at(size(high / (hi[2] - lo[2])) @ move(-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2]))
def aerial():
    s = '#c9ced6'; o = [B(-.02, .02, -.02, .02, 0, .95, s, METAL), B(-.015, .015, -.42, .42, .86, .89, s, METAL)]
    for i in range(6): y = -.38 + i * .15; w = .34 - i * .035; o.append(B(-w, w, y - .012, y + .012, .885, .91, s, METAL))
    return join(o + [B(-.05, .05, -.05, .05, .5, .62, '#23252e'), B(-.12, .12, -.12, .12, 0, .04, '#e8463c', SHINY)])
GOODS = [upright(thing('fruit_watermelon'), .42), upright(thing('protein_milk_carton'), .55), upright(thing('drink_energy_drink'), .48), upright(thing('asian_umbrella'), .95), upright(thing('sweet_bread'), .3), upright(thing('party_balloon_bunch'), 1.35), upright(fob(), .62), aerial()]
NAMES = ['Melon', 'Milk', 'Drink', 'Umbrella', 'Bread', 'Balloons', 'Key', 'Aerial']


def icons():
    """Drawn right here: every triangle from the front and a little above, the nearest one wins, four times as large and then smaller."""
    out = []; S = 512
    for p, (a, b) in zip(GOODS, ((30, 14), (28, 10), (20, 8), (25, 16), (24, 24), (15, 4), (-24, 6), (34, 24))):
        q = p.at(rot('x', b) @ rot('z', a)); v = q.v.copy(); lo, hi = v.min(0), v.max(0); k = S * .86 / max(hi[0] - lo[0], hi[2] - lo[2]); x = (v[:, 0] - (lo[0] + hi[0]) / 2) * k + S / 2; y = (v[:, 2] - (lo[2] + hi[2]) / 2) * k + S / 2; d = v[:, 1]
        im = np.zeros((S, S, 4)); z = np.full((S, S), 1e9)
        n = np.cross(v[q.f[:, 1]] - v[q.f[:, 0]], v[q.f[:, 2]] - v[q.f[:, 0]]); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-9); n *= np.where(n[:, 1:2] > 0, -1, 1)
        light = .62 + .5 * np.clip(n @ np.array([-.45, -.55, .7]), 0, 1) + .12 * n[:, 2]
        for i, f in enumerate(q.f):
            X, Y, D = x[f], y[f], d[f]; x0, x1, y0, y1 = int(max(X.min(), 0)), int(min(X.max() + 1, S - 1)), int(max(Y.min(), 0)), int(min(Y.max() + 1, S - 1)); e = (X[1] - X[0]) * (Y[2] - Y[0]) - (X[2] - X[0]) * (Y[1] - Y[0])
            if abs(e) < 1e-9 or x1 < x0 or y1 < y0: continue
            gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + .5, np.arange(y0, y1 + 1) + .5); u = ((gx - X[0]) * (Y[2] - Y[0]) - (X[2] - X[0]) * (gy - Y[0])) / e; w = ((X[1] - X[0]) * (gy - Y[0]) - (gx - X[0]) * (Y[1] - Y[0])) / e
            dd = D[0] + u * (D[1] - D[0]) + w * (D[2] - D[0]); hit = (u >= -.001) & (w >= -.001) & (u + w <= 1.001) & (dd < z[y0:y1 + 1, x0:x1 + 1]); z[y0:y1 + 1, x0:x1 + 1][hit] = dd[hit]; im[y0:y1 + 1, x0:x1 + 1][hit] = [*np.clip(q.c[i] * light[i] + .02, 0, 1), 1]
        a_ = im[..., 3:]; c = (im[..., :3] * a_).reshape(128, 4, 128, 4, 3).sum((1, 3)); a4 = a_.reshape(128, 4, 128, 4).sum((1, 3)); out.append(np.dstack([c / np.maximum(a4, 1e-6)[..., None], a4 / 16]))
    all_ = (np.clip(np.concatenate(out), 0, 1) * 255 + .5).astype(np.uint8); open(os.path.join(OUT, 'Icons.bytes'), 'wb').write(all_.tobytes()); return all_


# --- the shop

GAY = ['#e8463c', '#f2b632', '#2f7be8', '#43a047', '#f27a1f', '#f6f1e2', '#8e44ad', '#19b3b3', '#e85a9b', '#7a4526']
def shelf(cx, cy, wide, deep, high):
    o = [B(-wide / 2, wide / 2, -deep / 2, deep / 2, 0, .14, '#3b4048'), B(-.04, .04, -deep / 2, deep / 2, .14, high, '#d9d4c6'), B(-.24, .24, -deep / 2 + .02, deep / 2 - .02, high - .05, high, '#ece7d8')]
    for side in (-1, 1):
        for l, (z, w) in enumerate(((.14, .54), (.55, .46), (.92, .36))):
            if l: x = sorted((0, side * w)); o.append(B(x[0], x[1], -deep / 2, deep / 2, z - .04, z, '#ece7d8')); x = sorted((side * w, side * (w + .015))); o.append(B(x[0], x[1], -deep / 2, deep / 2, z - .08, z + .01, '#e8463c' if cx > 0 else '#2f7be8'))
            y = -deep / 2 + .05; tall = (.33, .3, .27)[l]
            while y < deep / 2 - .3:
                n = R.randint(2, 5); w1 = R.choice((.11, .14, .18, .22)); h = tall * R.uniform(.62, .98); c = rgb(R.choice(GAY)); c2 = rgb(R.choice(GAY)); round_ = R.random() < .35
                for _ in range(n):
                    if y + w1 > deep / 2 - .05: break
                    if R.random() > .07:
                        x = sorted((side * (w - .19), side * (w - .03))); o.append(B(x[0], x[1], y + .012, y + w1 - .012, z, z + h, c, SHINY if round_ else MATT)); x = sorted((side * (w - .03), side * (w - .024))); o.append(B(x[0], x[1], y + .02, y + w1 - .02, z + h * .35, z + h * .72, c2))
                    y += w1
                y += R.choice((0, 0, .03))
    ends = [B(-wide / 2, wide / 2, k * deep / 2 - .03, k * deep / 2 + .03, 0, high, '#d9d4c6') for k in (-1, 1)]
    return join(o + ends).at(move(cx, cy))

def shop():
    o = [Part([(-10, -16, 0), (10, -16, 0), (10, 0.2, 0), (-10, 0.2, 0)], [(0, 1, 2), (0, 2, 3)], rgb('#cfc8b6'), code('floor'))]
    for x in (-6.4, -2.9, 2.9, 6.4): o.append(shelf(x, -9.4, 1.1, 6.4, 1.3))
    desk = thing('shop_checkout_counter')
    for x in (4.6, -4.6, 7.6, -7.6): o.append(desk.at(move(x, -2.9) @ rot('z', 90 if x > 0 else -90)))
    o += [B(-.75, .75, -.75, .75, .78, .9, '#b9793f').at(move(0, -9.4)), B(-.62, .62, -.62, .62, 0, .78, '#7a4526').at(move(0, -9.4)), B(-.77, .77, -.77, .77, .6, .74, '#e8463c').at(move(0, -9.4))]
    for x, y, w, d in ((-4.65, -15.4, 1.1, .9), (0, -15.4, 1.1, .9), (4.65, -15.4, 1.1, .9), (-9.4, -9.4, .9, 1.1), (9.4, -9.4, .9, 1.1)):
        o.append(join([B(-w / 2, w / 2, -d / 2, d / 2, 0, .1, '#5a3a22'), B(-w / 2 + .05, w / 2 - .05, -d / 2 + .05, d / 2 - .05, .1, .58, '#b9793f'), B(-w / 2, w / 2, -d / 2, d / 2, .58, .7, '#d9a25a')]).at(move(x, y)))
    # along the walls
    fr = thing('shop_drinks_fridge'); ch = thing('shop_freezer_chest')
    for s in (-1, 1):
        for y in (-14.6, -13.8, -13.0, -12.2, -11.4): o.append(fr.at(move(s * 9.62, y) @ rot('z', -90 * s) @ size(1.05, .9, 1)))
        for y in (-7.2, -5.5): o.append(ch.at(move(s * 9.55, y) @ rot('z', -90 * s)))
        for x in (1.8, 2.7, 6.4, 7.3, 8.2): o.append(fr.at(move(s * x, -15.62) @ rot('z', 180) @ size(1.15, .9, .62)))
        o.append(thing('shop_sale_sign').at(move(s * 2.9, -5.75) @ size(.8)))
        o.append(thing('shop_shopping_cart').at(move(s * 9.2, -1.2) @ rot('z', 90))); o.append(thing('shop_shopping_cart').at(move(s * 8.9, -1.2) @ rot('z', 90)))
        o += [B(s * 10 - .12, s * 10 + .12, -16.2, .2, 0, 3.6, '#c9bfa6'), B(s * 9.86 - .02, s * 9.86 + .02, -16, 0, 1.0, 1.25, '#e8463c')]
    o.append(thing('service_wet_floor_sign').at(move(1.9, -1.3) @ rot('z', 20)))
    # the front: a low wall, posts, and a beam over it all
    for s in (-1, 1):
        x = sorted((s * 2.3, s * 10)); o.append(B(x[0], x[1], -.12, .12, 0, .5, '#8c2f28'))
        for x in (2.3, 4.2, 6.1, 8.05, 9.95): o.append(B(s * x - .06, s * x + .06, -.09, .09, 0, 3, '#e9e6dd', METAL))
        o.append(B(*sorted((s * 2.36, s * 9.9)), -.05, .05, 1.9, 1.96, '#e9e6dd', METAL))
    o += [B(-10, 10, -.14, .14, 2.75, 3.05, '#d8412c'), B(-.7, .7, -.2, -.12, 2.8, 3.02, '#36d17a', lit(.9)), B(-2.3, 2.3, -.7, -.1, .002, .012, '#3a3d44')]
    bake('Shop', join(o))
    # what is only there once the camera has come inside: the wall behind it, and the ceiling with its lights
    o = [B(-10.12, 10.12, -16.3, -16.08, 0, 3.6, '#c9bfa6'), B(-10.12, 10.12, -16.3, .3, 3.6, 3.8, '#a59c88')]
    for x in (-4.6, 0, 4.6):
        for y in (-13.5, -9.4, -5.4, -1.9): o.append(B(x - .9, x + .9, y - .12, y + .12, 3.5, 3.58, '#fff2d8', lit(1)))
    bake('Roof', join(o))
    door = [B(0, 2.3, -.04, .04, 0, .09, '#e9e6dd', METAL), B(0, 2.3, -.04, .04, 2.62, 2.74, '#e9e6dd', METAL), B(0, .08, -.04, .04, .09, 2.62, '#e9e6dd', METAL), B(2.22, 2.3, -.04, .04, .09, 2.62, '#e9e6dd', METAL), B(0.1, .16, -.07, .07, .9, 1.4, '#23252e')]
    bake('Door', join(door))
    pane = lambda x0, x1, y0, y1, z0, z1: B(x0, x1, y0, y1, z0, z1, '#9fc7d8', code('glass'))
    bake('Door glass', pane(.08, 2.22, -.01, .01, .09, 2.62)); bake('Shop glass', join([pane(*sorted((s * 2.36, s * 9.9)), -.02, .02, .5, 2.75) for s in (-1, 1)]))
    # the outside of it
    o = []
    for s in (-1, 1): o += [B(*sorted((s * 10.1, s * 44)), -.3, .3, 0, 5.4, '#6b3a30'), B(*sorted((s * 10.1, s * 44)), -.4, .45, 5.2, 5.5, '#c9bfa6'), B(*sorted((s * 10.4, s * 44)), .3, 1.6, 0, .14, '#8d8a82')]
    o += [B(-10.1, 10.1, -.1, .35, 3.05, 5.4, '#d8412c'), B(-10.2, 10.2, -.2, .45, 5.35, 5.6, '#f6f1e2'), B(-10, 10, .35, 1.9, 2.95, 3.08, '#f2b632')]
    bake('Front', join(o))
    bake('Till', upright(thing('shop_cash_register'), .42))


# --- outside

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
        for i in range(6): bar(k * 60 if k < 0 else 60 - .1, -60 + .1 if k < 0 else 60, 0, 0) if False else None
    for i in range(-14, 15): bar(i * 4 - 1, i * 4 + 1, 43.7, 43.9)
    for i in range(9): bar(-3.9 + i * .92, -3.4 + i * .92, 1.4, 2.8)  # where one crosses in front of the shop
    # the fire lane before the family car
    c = '#e8b92c'
    for i in range(8): bar(-3.3 + i * .95, -2.75 + i * .95, GOAL - 3.6, GOAL - 3.35)
    return join(o)

def outside():
    g = lambda x0, x1, y0, y1, z, c, k: Part([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], [(0, 1, 2), (0, 2, 3)], rgb(c), code(k))
    bake('Ground', join([g(-90, 90, 0, 150, 0, '#2b2e33', 'asphalt'), g(-90, -10, -40, 0, 0, '#2b2e33', 'asphalt'), g(10, 90, -40, 0, 0, '#2b2e33', 'asphalt'), g(-10, 10, -40, -16, 0, '#2b2e33', 'asphalt')]))
    bake('Lines', lines())
    o = []
    for s in (-1, 1):
        # islands at the ends of the rows, and where the road is
        for a in (LANE, SIDE + .8):
            for y0, y1 in ((ROAD0 - 1.7, ROAD0 - .5), (ROAD1 + .6, ROAD1 + 1.7), (3.2 + 24 * WIDE + .1, 3.2 + 24 * WIDE + 1.5)): x = sorted((s * (a + .2), s * (a + DEEP - .1))); o += [B(*x, y0, y1, 0, .16, '#8d8a82'), B(x[0] + .12, x[1] - .12, y0 + .12, y1 - .12, .1, .2, '#33502c')]
        o += [B(*sorted((s * 16.2, s * 90)), 2, ROAD0 - .6, 0, .16, '#2c4527'), B(*sorted((s * 16.2, s * 90)), ROAD1 + .6, 80, 0, .16, '#2c4527'), B(*sorted((s * 15.9, s * 16.2)), 2, ROAD0 - .6, 0, .2, '#8d8a82'), B(*sorted((s * 15.9, s * 16.2)), ROAD1 + .6, 80, 0, .2, '#8d8a82')]
    o += [B(-90, 90, 80, 82, 0, .16, '#8d8a82'), B(-90, 90, 93, 95, 0, .16, '#8d8a82')]
    bake('Verge', join(o))
    # what is across the street: shops, half of them without lights
    row_, x, o = ['shop_pizza', 'shop_books', 'shop_cafe', 'shop_flowers', 'shop_bakery', 'shop_arcade', 'shop_market'], -46, []
    for i in range(12): n = row_[i * 3 % 7]; w = index()[n]['size'][0]; o.append(thing(n).at(move(x + w / 2, 99, .15))); x += w + .4
    bake('Shops', join(o))
    r = random.Random(4); o = []
    for s in (-1, 1):
        for y in range(6, 80, 7):
            if ROAD0 - 3 < y < ROAD1 + 3: continue
            o.append(thing(('tree_oak_large', 'tree_oak_medium')[y % 2]).at(move(s * (19.5 + r.uniform(0, 3)), y + r.uniform(-1.5, 1.5), .1) @ rot('z', r.uniform(0, 360)) @ size(r.uniform(.9, 1.25)) @ rot('x', 0)))
    p = join(o); p.c = p.c * .7; bake('Trees', p)
    sign = [B(-.2, .2, -.2, .2, 0, 6, '#e9e6dd', METAL), B(-3.3, 3.3, -.35, .35, 6, 9.2, '#d8412c', lit(.55)), B(-2.6, 2.6, -.3, .3, 4.7, 5.8, '#f6f1e2', lit(.7))]
    bake('Sign', join(sign))
    bake('Lamp', join([thing('street_lamp_double'), B(-1.98, -1.42, -.16, .16, 6.02, 6.1, '#ffd49a', lit(1)), B(1.42, 1.98, -.16, .16, 6.02, 6.1, '#ffd49a', lit(1))]))
    pole = thing('street_lamp_double').at(rot('y', 90) @ rot('z', 90)); lo, hi = pole.v.min(0), pole.v.max(0); bake('Lamp down', pole.at(move(-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2 * 0, -lo[2] * 0 + .16)))
    # cars, looking ahead
    lights = lambda y, z: [B(x - .15, x + .15, -y - .03, -y + .03, z, z + .14, '#fff2d0', lit(1)) for x in (-.68, .68)] + [B(x - .15, x + .15, y - .06, y, z, z + .12, '#ff2a1c', lit(.75)) for x in (-.7, .7)]
    paints = [None, None, '#7c8794', '#2f8f83', None, '#b9433a', None, '#e0a93a']
    for l, (n, c) in enumerate(zip(('car_sedan', 'car_hatchback', 'car_suv', 'car_wagon', 'car_sedan_white', 'truck_pickup', 'car_muscle', 'car_coupe_pink'), paints)): bake('Car ' + 'abcdefgh'[l], tinted(thing(n), c) if c else thing(n), True)
    for i, n in enumerate(('car_muscle', 'car_taxi', 'truck_van', 'car_sedan_white')): p = thing(n); bake(f'Fast {i}', join([p] + lights(abs(p.v[:, 1].min()), .6)), True)
    p = thing('car_sedan'); q = p.v; p.c = p.c * .16 + .02; p.m[:, 0] = .9; p.m[:, 1:3] = 0; p.v = q + .05 * np.sin(q[:, [1, 2, 0]] * 7) * np.array([1, .6, 1.2]); bake('Burnt', p, True)
    fam = ride('#f2b632', '#7a4526', '#c9803f'); lamps = lights(2.33, .62); bake('Ride', join([fam] + lamps), True, glass='none'); bake('Ride glass', Part(fam.v, fam.f, fam.c, fam.m, fam.s), True, kind='glass', glass='only')
    bake('Carts', pushed(9).at(rot('z', 0) @ move(1.2, 0, 0))); bake('Cart', thing('shop_shopping_cart'), True)
    bag = thing('grocery_paper_bag'); bake('Mom cart', join([thing('shop_shopping_cart')] + [bag.at(move(x, y, .5) @ rot('z', a) @ size(.95)) for x, y, a in ((-.1, .1, 10), (.1, -.12, 60), (.02, .28, 100))]), True)
    bake('Cone', join([thing('construction_cone').at(move(x, y * .1) @ rot('z', x * 90)) for x, y in ((-1.4, 1), (-.7, -1), (0, 1), (.7, -1), (1.4, 0))]))
    hole = join([puddle(.95, .7, '#6d6a62', 2, .02, MATT), puddle(.8, .56, '#0b0c0f', 3, .03, (1, 0, 0, 0))] + [B(-.12, .12, -.1, .1, 0, .12, '#4a4a4c').at(move(.92 * math.cos(a), .68 * math.sin(a)) @ rot('z', a * 50) @ size(r.uniform(.6, 1.2))) for a in np.arange(0, 6.2, .5)]); bake('Hole', hole)
    box = lambda x, y, z, a, c='#b9793f': join([B(-.26, .26, -.22, .22, 0, .4, c), B(-.27, .27, -.05, .05, .1, .41, '#e6cf9f')]).at(move(x, y, z) @ rot('z', a))
    bake('Crates', join([box(-1.2, 0, 0, 8), box(-.6, .05, 0, -14, '#a56a35'), box(0, -.03, 0, 22), box(.6, .04, 0, 3, '#a56a35'), box(1.2, 0, 0, -9), box(-.35, 0, .4, 30)]))
    # up in the air, and down again
    heli = thing('aircraft_police', 'fly', .1); bake('Heli', heli, True); bake('Tornado', thing('ambient_tornado', 'spin', 0)); bake('Cow', thing('cattle_cow', 'run', .3), True); bake('Dog', thing('dog_golden', 'idle', .2), True)
    for i in range(4): bake(f'Goose {i}', thing('bird_goose', 'flap', i / 4 + .02), True)
    boom = thing('fx_explosion_big'); boom.c = np.clip(boom.c * np.array([1, .55, .2]), 0, 1); boom.m[:, 2] = 1; bake('Boom', boom.at(size(1 / 1.45)))
    fl = thing('ambient_campfire_flame', 'flicker', .3); fl.c = np.clip(fl.c * np.array([1, .72, .4]), 0, 1); fl.m[:, 2] = 1; bake('Flame', fl)
    sm = thing('fx_smoke_dark'); sm.c = sm.c * .5; sm.m[:, 0] = 1; bake('Smoke', sm.at(move(0, 0, -.95)))
    bake('Bit', B(-.5, .5, -.5, .5, -.5, .5, '#ffffff', lit(1))); bake('Chunk', B(-.5, .5, -.5, .5, -.5, .5, '#23252a')); bake('Rind', B(-.5, .5, -.5, .5, -.5, .5, '#e8303a', SHINY))
    zig, o, at = random.Random(5), [], (0., 0.)
    for i in range(14):
        to = (0, 0) if i == 13 else (zig.uniform(-1.3, 1.3), zig.uniform(-.7, .7)); z1, z0 = 40 - i * 40 / 14, 40 - (i + 1) * 40 / 14; w = .11
        v = [(at[0] + sx * w, at[1] + sy * w, z1) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))] + [(to[0] + sx * w, to[1] + sy * w, z0) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        o.append(Part(v, [t for k in range(4) for t in ((k, 4 + k, 4 + (k + 1) % 4), (k, 4 + (k + 1) % 4, (k + 1) % 4))], rgb('#dff3ff'), lit(1))); at = to
    bake('Strike', join(o)); bake('Milk pool', puddle(1.15, 1.0, '#fbfaf5', 5, .02, (.05, 0, 0, 0)))
    n = 48; ring = [(math.cos(i * 2 * math.pi / n) * r_, math.sin(i * 2 * math.pi / n) * r_, 0) for r_ in (.86, 1) for i in range(n)]; f = [t for i in range(n) for t in ((i, n + i, n + (i + 1) % n), (i, n + (i + 1) % n, (i + 1) % n))]
    bake('Ring', Part(ring, f, (1, 1, 1), lit(1))); bake('Disc', Part([(0, 0, 0)] + ring[n:], [(0, i + 1, (i + 1) % n + 1) for i in range(n)], (1, 1, 1), lit(1)))
    m = 24; cone = [(0, 0, 0)] + [(math.cos(i * 2 * math.pi / m), math.sin(i * 2 * math.pi / m), 1) for i in range(m)]; bake('Beam', Part(cone, [(0, (i + 1) % m + 1, i + 1) for i in range(m)], (1, 1, 1), lit(1), True))
    dome = []; faces = []; a_, b_ = 32, 9
    for j in range(b_ + 1):
        e = math.radians(-6 + 96 * j / b_)
        for i in range(a_): t = i * 2 * math.pi / a_; dome.append((math.cos(t) * math.cos(e), math.sin(t) * math.cos(e), math.sin(e)))
    for j in range(b_):
        for i in range(a_): p0, p1, p2, p3 = j * a_ + i, j * a_ + (i + 1) % a_, (j + 1) * a_ + (i + 1) % a_, (j + 1) * a_ + i; faces += [(p0, p2, p1), (p0, p3, p2)]
    bake('Sky', Part(dome, faces, (0, 0, 0), code('glass'), True))


# --- people, with Hush's bodies; the bones come along

def somebody(name, base, coat, legs, hair, skin, extra='#f4f4f0'):
    d = hush(base); tab = np.ones((6, 3))
    for i, k in enumerate((coat, legs, hair, skin, extra)): tab[i + 1] = rgb(k)
    rough = np.array([.45, .8, .85, .5, .5, .7])[d['slot']]; names = list(d['names']); assert len(names) == 17
    v = d['v'].copy(); H = d['H'].copy(); low = v[:, 2].min(); v[:, 2] -= low; H[:, 2] -= low
    bake(name, Part(v, d['f'], d['col'] * tab[d['slot']], np.stack([rough, 0 * rough, 0 * rough, 0 * rough], 1), d['sm']), True, skin=(d['W'], H, d['par']))


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); icons()
    if sys.argv[1:] == ['icons']: sys.exit()
    for n, p in zip(NAMES, GOODS): bake(n, p, True)
    for i, n in enumerate(('grocery_cereal', 'grocery_ketchup', 'fruit_pineapple', 'sweet_baguette')): bake(f'Food {i}', upright(thing(n), (.34, .3, .36, .16)[i]))
    shop(); outside()
    somebody('Red', 'Denim', '#e23b30', '#23252e', '#7a4a24', '#f0c4a0'); somebody('Blue', 'Hoodie', '#2f7be8', '#2a3350', '#2c1d14', '#e2ab84'); somebody('Mom', 'Lady', '#c8504a', '#30343f', '#4a2d1a', '#e2ab84', '#eeeeee'); somebody('Clerk', 'Hoodie', '#3f9e4d', '#2b2d36', '#1b1512', '#8a5a3a')
    write()
