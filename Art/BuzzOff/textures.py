"""Paints the textures: python3 textures.py [grain weave ... twig]. All tile, except Print, Twig and Fluff.

Everything is seen from a hand's breadth away, so these are finer than usual: a tile is 16 to 60 centimetres (see MATERIALS in base.py).
Colour lies round mid grey (the vertex colour decides), smoothness is in alpha, and each has its Bumps. Wrap0..5 and Print keep their colours.
  Pile.png    alpha: how high the pile of the rug stands
  Print.png   one sheet of labels, book covers, dials and letters: PRINTS says where
  Twig.png    a fir twig, cut out; Fluff.png: dust and wadding, cut out, 2 x 2
"""
import sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy import ndimage
import importlib.util, os

HERE = os.path.dirname(os.path.abspath(__file__))
SHEET = 2048
# name: (x, y, wide, high) on the sheet, from the top left
PRINTS = {
    'dial': (0, 0, 768, 768), 'cereal': (768, 0, 256, 384), 'cereal_side': (1024, 0, 96, 384), 'news': (1120, 0, 384, 512), 'santa': (1504, 0, 288, 384), 'calendar': (1792, 0, 256, 384),
    'soup': (768, 384, 352, 160), 'flour': (768, 544, 224, 224), 'jam': (992, 544, 160, 112), 'honey': (992, 656, 160, 112), 'tea': (1152, 512, 176, 128), 'coffee': (1152, 640, 176, 128),
    'bleach': (1328, 512, 160, 256), 'soap': (1488, 384, 224, 192), 'polish': (1488, 576, 160, 192), 'match': (1712, 384, 192, 128), 'stamp': (1904, 384, 144, 128), 'recipe': (1712, 512, 336, 256),
    'art0': (0, 768, 320, 256), 'art1': (320, 768, 256, 320), 'art2': (576, 768, 256, 256), 'art3': (832, 768, 320, 256),
    'game': (1152, 768, 384, 288), 'puzzle': (1536, 768, 384, 288), 'train_box': (0, 1088, 448, 256),
    **{f'spine{i}': (448 + i * 64, 1088, 64, 384) for i in range(12)}, **{f'cover{i}': (1216 + i * 256, 1088, 256, 384) for i in range(3)},
    **{f'tag{i}': (i * 192, 1472, 192, 128) for i in range(5)}, 'warning': (960, 1472, 256, 128), 'fragile': (1216, 1472, 256, 128), 'airmail': (1472, 1472, 256, 160), 'nest': (1728, 1472, 160, 160), 'nest2': (1888, 1472, 160, 160),
    **{f'paper{i}': (i * 256, 1632, 256, 256) for i in range(4)}, 'gears': (1024, 1632, 256, 256), 'map': (1280, 1632, 384, 256), 'ticket': (1664, 1632, 224, 112), 'cheese': (1664, 1744, 224, 144), 'bandage': (1888, 1632, 160, 80), 'button': (1888, 1712, 160, 160),
}

if __name__ == '__main__':
    from base import *

N = 1024


def noise(freq, octaves=5, keep=0.5, stretch=(1, 1), seed=0, n=N, m=None):
    """Smooth noise that tiles, 0 to 1. n rows, m columns."""
    m = m or n
    Y, X = np.mgrid[0:n, 0:m]; Y = Y / n; X = X / m
    r = np.random.default_rng(seed)
    total, amp, out = 0, 1, np.zeros((n, m))
    for o in range(octaves):
        fy, fx = max(1, int(freq * stretch[0] * 2 ** o)), max(1, int(freq * stretch[1] * 2 ** o))
        if fy > n // 2 or fx > m // 2: break
        g = r.random((fy, fx))
        y, x = Y * fy, X * fx
        yi, xi = y.astype(int), x.astype(int)
        u, v = y - yi, x - xi
        u, v = u * u * u * (u * (u * 6 - 15) + 10), v * v * v * (v * (v * 6 - 15) + 10)
        out += amp * ((g[yi % fy, xi % fx] * (1 - v) + g[yi % fy, (xi + 1) % fx] * v) * (1 - u) + (g[(yi + 1) % fy, xi % fx] * (1 - v) + g[(yi + 1) % fy, (xi + 1) % fx] * v) * u)
        total += amp; amp *= keep
    return out / total


def step(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def warp(a, dx, dy, k):
    n = a.shape[0]; Y, X = np.mgrid[0:n, 0:n]
    return ndimage.map_coordinates(a, [(Y + (dy - 0.5) * k * n) % n, (X + (dx - 0.5) * k * n) % n], order=1, mode='wrap')


def cells(count, seed, n=N):
    """Distances to the nearest and the second nearest of so many points, tiled, and which is the nearest."""
    from scipy.spatial import cKDTree
    p = np.random.default_rng(seed).random((count, 2))
    q = np.concatenate([p + (i, j) for i in (-1, 0, 1) for j in (-1, 0, 1)])
    Y, X = np.mgrid[0:n, 0:n] / n
    d, i = cKDTree(q).query(np.stack([Y.ravel(), X.ravel()], 1), 2)
    return d[:, 0].reshape(n, n), d[:, 1].reshape(n, n), (i[:, 0] % count).reshape(n, n)


def bumps(name, height, strength, size=512):
    n = height.shape[0]
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength * n / 256
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength * n / 256
    v = np.dstack([-gx, gy, np.ones_like(gx)]); v /= np.linalg.norm(v, axis=2, keepdims=True)
    k = n // size
    v = v.reshape(size, k, size, k, 3).mean((1, 3)); v /= np.linalg.norm(v, axis=2, keepdims=True)
    Image.fromarray(((v * 0.5 + 0.5) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name + 'Bumps.png'), optimize=True)


def save(name, col, smooth, height, strength, size=N, own=False, fine=512):
    """Grey round the middle, so that the vertex colour comes out as it was picked; own: as it is."""
    if col.ndim == 2: col = np.dstack([col] * 3)
    n = col.shape[0]
    if not own: col = col / col.mean((0, 1), keepdims=True) * 0.5
    a = (np.clip(np.dstack([col, np.broadcast_to(smooth, (n, n))]), 0, 1) * 255 + 0.5).astype(np.uint8)
    a[..., :3] &= 0xfe; a[..., 3] &= 0xf8  # nobody can tell, and the files get smaller
    Image.fromarray(a).resize((size, size), Image.LANCZOS).save(os.path.join(OUT, name + '.png'), optimize=True)
    if height is not None: bumps(name, height, strength, fine)


def smooth():
    a, b = noise(5, 4, seed=1), noise(60, 3, seed=2)
    save('Smooth', 0.5 + 0.012 * (a - 0.5), 0.92 + 0.08 * a - 0.05 * step(0.6, 0.8, b), a * 0.2 + b * 0.02, 0.4, 256, fine=256)


def grain():
    Y, X = np.mgrid[0:N, 0:N] / N
    wob = noise(2, 4, stretch=(3, 1), seed=3)
    # Rings cut lengthways, with a knot or two, and pores drawn out along the grain (x).
    v = Y * 11 + wob * 1.3 + 0.22 * noise(5, 3, stretch=(4, 0.5), seed=4)
    for x, y, r in ((0.27, 0.35, 0.05), (0.76, 0.8, 0.035)):
        dx, dy = (X - x + 0.5) % 1 - 0.5, (Y - y + 0.5) % 1 - 0.5
        d = np.hypot(dx * 0.55, dy); v += 1.6 * np.exp(-(d / r) ** 1.4) * np.sign(dy + 1e-6) * np.minimum(1, np.abs(dy) / 0.01)
    late = (v % 1) ** 2.2
    fib = noise(4, 4, 0.7, stretch=(40, 1.4), seed=5); pore = step(0.70, 0.78, noise(10, 3, 0.6, stretch=(26, 1.2), seed=6))
    big = noise(2, 3, seed=7)
    c = 0.56 - 0.17 * late + 0.10 * (fib - 0.5) - 0.13 * pore + 0.07 * (big - 0.5)
    col = np.dstack([c * 1.02, c, c * 0.95 - 0.02 * late])
    save('Grain', col, 0.75 - 0.3 * pore - 0.1 * late + 0.1 * fib, fib * 0.30 - pore * 0.35 - late * 0.12, 0.9)


def weave():
    Y, X = np.mgrid[0:N, 0:N] / N; k = 48
    r = np.random.default_rng(8)
    wx, wy = noise(6, 3, seed=9) * 0.5, noise(6, 3, seed=10) * 0.5
    y, x = Y * k + wx, X * k + wy
    over = ((np.floor(x) + np.floor(y)) % 2) == 0
    a = np.sin((y % 1) * np.pi) ** 0.7 * (0.72 + 0.28 * np.sin((x % 1) * np.pi)); b = np.sin((x % 1) * np.pi) ** 0.7 * (0.72 + 0.28 * np.sin((y % 1) * np.pi))
    h = np.where(over, a, b)
    ty, tx = r.normal(0, 0.055, k), r.normal(0, 0.055, k)
    tone = np.where(over, ty[np.floor(y).astype(int) % k], tx[np.floor(x).astype(int) % k])
    twist = noise(90, 2, seed=11); fuzz = noise(14, 5, 0.7, seed=12)
    save('Weave', 0.30 + 0.28 * h + tone + 0.10 * (twist - 0.5) + 0.10 * (fuzz - 0.5), 0.2 + 0.1 * h, h * 0.55 + twist * 0.14, 1.1)


def pile():
    d1, d2, who = cells(1500, 13)
    r = np.random.default_rng(14); tall = r.uniform(0.62, 1.0, 1500)[who]
    round_ = np.clip(1 - (d1 / 0.021) ** 1.7, 0, 1); fuzz = noise(128, 2, seed=15)
    h = np.clip(tall * round_ * (0.72 + 0.56 * fuzz), 0, 1)
    tone = r.normal(0.5, 0.05, 1500)[who] + 0.14 * (fuzz - 0.5)
    save('Pile', tone, h, None, 0)


def paper():
    # Folds: the slopes of a few big cells, and fine fibres.
    d1, d2, _ = cells(26, 16); e1, e2, _ = cells(120, 17)
    fold = np.minimum(1, (d2 - d1) * 9); fine = np.minimum(1, (e2 - e1) * 14)
    f, g = noise(80, 3, seed=18), noise(4, 4, seed=19)
    save('Paper', 0.5 + 0.03 * fold + 0.02 * fine + 0.05 * (f - 0.5) + 0.05 * (g - 0.5), 0.8 + 0.2 * f, fold * 0.35 + fine * 0.10 + f * 0.03 + g * 0.3, 1.0, 512)


def card():
    Y, X = np.mgrid[0:N, 0:N] / N
    ribs = 0.5 + 0.5 * np.sin(Y * 2 * np.pi * 34)
    f = noise(36, 4, 0.7, stretch=(1, 3), seed=20); g = noise(3, 4, seed=21); spots = step(0.76, 0.82, noise(120, 2, seed=22))
    c = 0.5 + 0.035 * (ribs - 0.5) + 0.12 * (f - 0.5) + 0.06 * (g - 0.5) - 0.12 * spots
    save('Card', np.dstack([c * 1.01, c, c * 0.97]), 0.7, ribs * 0.10 + f * 0.05 + g * 0.2, 1.2, 512)


def ginger():
    d1, d2, _ = cells(900, 23); a, b, c = noise(4, 4, seed=24), noise(30, 4, seed=25), noise(150, 2, seed=26)
    hole = step(0.010, 0.004, d1) * step(0.42, 0.6, a); spice = step(0.80, 0.84, c)
    h = a * 0.7 + b * 0.28 - hole * 0.5
    t = 0.5 + 0.20 * (a - 0.5) + 0.16 * (b - 0.5) - 0.22 * hole - 0.18 * spice
    save('Ginger', np.dstack([t * 1.05, t, t * 0.90]), 0.7 + 0.3 * step(0.45, 0.7, a), h, 1.6)


def sheet():
    d1, d2, who = cells(340, 27)
    r = np.random.default_rng(28)
    tone = r.uniform(0.465, 0.535, 340)[who]; way = r.uniform(0, np.pi, 340)[who]
    Y, X = np.mgrid[0:N, 0:N] / N
    feather = 0.5 + 0.5 * np.sin((X * np.cos(way) + Y * np.sin(way)) * 260 + 3 * noise(20, 2, seed=29))
    dirt = noise(3, 5, seed=30); scratch = step(0.72, 0.78, noise(6, 4, 0.8, stretch=(1, 30), seed=31))
    c = tone + 0.02 * (feather - 0.5) - 0.06 * step(0.55, 0.75, dirt) + 0.05 * scratch
    save('Sheet', np.dstack([c * 0.98, c, c * 1.03]), 0.65 + 0.5 * (tone - 0.5) - 0.3 * step(0.55, 0.75, dirt), dirt * 0.12 + tone * 0.02, 0.8)


def brushed():
    f = noise(4, 5, 0.8, stretch=(60, 1), seed=32); g = noise(3, 4, seed=33); worn = step(0.62, 0.8, noise(8, 5, seed=34))
    save('Brushed', 0.5 + 0.09 * (f - 0.5) + 0.05 * (g - 0.5) - 0.06 * worn, 0.95 - 0.25 * worn - 0.1 * f, f * 0.05 + g * 0.05, 0.6, 512, fine=512)


def plaster():
    a, b, c = noise(3, 5, seed=35), noise(26, 4, seed=36), noise(140, 2, seed=37)
    d1, d2, _ = cells(9, 38); crack = step(0.0035, 0.0012, warp(d2 - d1, noise(8, 4, seed=39), noise(8, 4, seed=40), 0.06)) * step(0.45, 0.6, a)
    save('Plaster', 0.5 + 0.06 * (a - 0.5) + 0.05 * (b - 0.5) + 0.04 * (c - 0.5) - 0.18 * crack, 0.6, a * 0.5 + b * 0.18 + c * 0.03 - crack * 0.2, 1.0, 1024)


def brick():
    rows, per = 14, 5
    Y, X = np.mgrid[0:N, 0:N] / N
    row = (Y * rows).astype(int); x = X * per + (row % 2) * 0.5; col = np.floor(x).astype(int) % per
    fy, fx = Y * rows % 1, x % 1
    d = np.minimum(np.minimum(fy, 1 - fy) / rows, np.minimum(fx, 1 - fx) / per) + noise(50, 3, seed=41) * 0.004 - 0.002
    joint = step(0.0085, 0.0045, d); k = row * per + col; r = np.random.default_rng(42)
    tone, warm = r.normal(0.5, 0.075, rows * per)[k], r.normal(0, 0.014, rows * per)[k]
    burnt = (r.random(rows * per) < 0.14)[k]
    g, big, pit = noise(40, 5, 0.65, seed=43), noise(3, 3, seed=44), step(0.72, 0.8, noise(70, 3, seed=45))
    c = np.dstack([tone + warm, tone, tone - warm]) * (1 - 0.35 * burnt[..., None]) + (0.16 * (g - 0.5) + 0.12 * (big - 0.5) - 0.10 * pit)[..., None]
    c = c * (1 - joint[..., None]) + (np.array((0.55, 0.60, 0.66)) + 0.2 * (g[..., None] - 0.5)) * joint[..., None]
    save('Brick', c, 0.5 + 0.3 * g - 0.3 * joint, (1 - joint) * 0.45 + g * 0.22 + tone * 0.2 - pit * 0.1, 1.5)


def granite():
    d1, _, who = cells(2600, 46); e1, _, w2 = cells(700, 47); r = np.random.default_rng(48)
    t = r.choice([0.38, 0.46, 0.54, 0.64], 2600, p=[0.25, 0.3, 0.3, 0.15])[who]; big = noise(3, 4, seed=49)
    t = np.where(e1 < 0.008 + 0.006 * r.random(700)[w2], r.choice([0.12, 0.85], 700)[w2], t) + 0.06 * (noise(90, 2, seed=50) - 0.5) + 0.08 * (big - 0.5)
    t = ndimage.gaussian_filter(t, 0.9, mode='wrap')
    save('Granite', np.dstack([t * 1.02, t, t * 0.99]), 0.97 + 0.03 * big, big * 0.02, 0.3)


def concrete():
    """Cast stone: grit, a few pores, and the weather."""
    a, b, c = noise(3, 5, seed=90), noise(60, 4, 0.7, seed=91), noise(220, 2, seed=92); d, _, who = cells(900, 93); r = np.random.default_rng(94)
    pore = step(0.0042, 0.002, d) * (r.random(900) < 0.55)[who]; grit = r.normal(0, 1, 900)[who] * step(0.010, 0.006, d)
    save('Concrete', 0.5 + 0.10 * (a - 0.5) + 0.12 * (b - 0.5) + 0.08 * (c - 0.5) + 0.035 * grit - 0.16 * pore, 0.5 + 0.2 * a, b * 0.12 + c * 0.05 - pore * 0.5, 1.0, 1024)


def lawn():
    """Grass from above: short strokes this way and that, the ones on top lighter."""
    r = np.random.default_rng(95); k = 2; im = Image.new('L', (N * k, N * k), 70); d = ImageDraw.Draw(im); n = N * k
    for i in range(26000):
        x, y, a, L = r.uniform(0, n), r.uniform(0, n), r.uniform(0, 2 * np.pi), r.uniform(26, 70); t = int(np.clip(70 + 120 * i / 26000 + r.normal(0, 16), 30, 235)); b = r.uniform(-0.5, 0.5)
        q = [(x, y), (x + np.cos(a) * L * 0.55, y + np.sin(a) * L * 0.55), (x + np.cos(a + b) * L, y + np.sin(a + b) * L)]
        for ox in (-n, 0, n):
            for oy in (-n, 0, n):
                if -80 < x + ox < n + 80 and -80 < y + oy < n + 80: d.line([(u + ox, v + oy) for u, v in q], fill=t, width=int(r.integers(3, 7)))
    h = np.asarray(im.resize((N, N), Image.LANCZOS)) / 255.0; g = noise(4, 4, seed=96) - 0.5
    save('Lawn', np.dstack([h * 0.9 + 0.12 + g * 0.10, h * 0.85 + 0.16, h * 0.7 + 0.16 - g * 0.05]), 0.3 + 0.4 * h, h * 0.7, 1.0, 1024)


# ---------------------------------------------------------------- printed things

def fonts():
    f = os.path.join(kit.ROOT, 'Assets', 'Resources', 'Fonts')
    return lambda size, bold=True: ImageFont.truetype(os.path.join(f, 'DelaGothicOne-Regular.ttf' if bold else 'Outfit-SemiBold.ttf'), max(6, int(size)))


def star(p, x, y, r, col, n=5, inner=0.42, turn_=-90):
    p.polygon([(x + math.cos(math.radians(turn_ + i * 180 / n)) * (r if i % 2 == 0 else r * inner), y + math.sin(math.radians(turn_ + i * 180 / n)) * (r if i % 2 == 0 else r * inner)) for i in range(2 * n)], fill=col)


def snowflake(p, x, y, r, col, w=3):
    for i in range(6):
        a = i * math.pi / 3; ex, ey = x + math.cos(a) * r, y + math.sin(a) * r
        p.line((x, y, ex, ey), fill=col, width=w)
        for t in (0.5, 0.75):
            for s in (-1, 1):
                b = a + s * 0.9; q = (x + math.cos(a) * r * t, y + math.sin(a) * r * t)
                p.line((*q, q[0] + math.cos(b) * r * 0.28, q[1] + math.sin(b) * r * 0.28), fill=col, width=max(1, w - 1))


def fir(p, x, y, h, col, trunk='#5a3a20'):
    p.rectangle((x - h * .05, y - h * .12, x + h * .05, y), fill=trunk)
    for i, w in enumerate((0.36, 0.28, 0.19)): p.polygon([(x - h * w, y - h * (.10 + i * .25)), (x + h * w, y - h * (.10 + i * .25)), (x, y - h * (.52 + i * .24))], fill=col)


def wraps():
    S, K = 512, 2
    r = np.random.default_rng(51)
    fold, fine = noise(3, 4, seed=52, n=S), noise(50, 3, seed=53, n=S)
    d1, d2, _ = cells(14, 54, S); h = np.minimum(1, (d2 - d1) * 7) * 0.16 + fold * 0.35
    def sheet_(base, draw):
        im = Image.new('RGB', (S * K, S * K), base); p = ImageDraw.Draw(im)
        class Wrapped:  # whatever crosses an edge comes back in on the other side
            def __getattr__(self, name):
                def f(xy, *a, **k):
                    pts = np.array(xy, float).reshape(-1, 2) * K
                    for i in (-1, 0, 1):
                        for j in (-1, 0, 1): getattr(p, name)([tuple(q) for q in pts + (i * S * K, j * S * K)], *a, **{**k, **({'width': k['width'] * K} if 'width' in k else {})})
                return f
        draw(Wrapped()); return np.asarray(im.resize((S, S), Image.LANCZOS), np.float32) / 255
    def zero(p):
        for i in range(5):
            for j in range(5): star(p, (i + 0.5 * (j % 2)) * S / 5 + 20, j * S / 5 + 50 if j else 50, 26, '#f1c867')
    def one(p):
        for i in range(-8, 16): p.polygon([(i * 64, 0), (i * 64 + 32, 0), (i * 64 + 32 + S, S), (i * 64 + S, S)], fill='#f4efe6')
    def two(p):
        for x, y, q in ((90, 100, 62), (340, 70, 44), (240, 250, 70), (440, 300, 50), (80, 380, 48), (320, 440, 60)): snowflake(p, x, y, q, '#dfeeff', 5)
    def three(p):
        for i in range(4):
            for j in range(4): fir(p, (i + 0.5 * (j % 2)) * 128 + 40, j * 128 + 110, 92, ('#1f6b3c', '#2f8f52')[(i + j) % 2])
        for _ in range(70): x, y = r.random(2) * S; p.ellipse([(x - 3, y - 3), (x + 3, y + 3)], fill='#c23a34')
    def four(p):
        for i in range(8):
            p.line([(i * 64 + 32, 0), (i * 64 + 32, S)], fill='#1c4a86' if i % 2 else '#e9d9b0', width=22 if i % 2 else 5)
            p.line([(0, i * 64 + 32), (S, i * 64 + 32)], fill='#173a6b' if i % 2 else '#e9d9b0', width=14 if i % 2 else 4)
    def five(p):
        for i in range(6):
            for j in range(6): x, y = (i + 0.5 * (j % 2)) * S / 6 + 20, (j + 0.4) * S / 6; q = 24 if (i + j) % 3 else 13; p.ellipse([(x - q, y - q), (x + q, y + q)], fill=('#ffffff', '#f7c6d9', '#ffe08a')[(i * 2 + j) % 3])
    gold = lambda a: ((a[..., 0] > 0.8) & (a[..., 2] < 0.55)).astype(float)
    for i, (base, f) in enumerate((('#a3151c', zero), ('#c41f2a', one), ('#1d4f91', two), ('#efe6d0', three), ('#a92430', four), ('#7a3fa0', five))):
        a = sheet_(base, f)
        save(f'Wrap{i}', np.clip(a * (1 + 0.10 * (fine[..., None] - 0.5)), 0, 1), 0.85 + 0.15 * gold(a), h + fine * 0.01, 1.0, S, own=True)


def prints():
    im = Image.new('RGB', (SHEET, SHEET), '#8a8172'); F = fonts()
    P = lambda name: _Area(im, *PRINTS[name])
    r = np.random.default_rng(60)

    a = P('dial')  # the clock's: a ring, the middle is open to the works
    a.box(0, 0, 1, 1, '#e9dcc0')
    a.disc(.5, .5, .49, '#2b2018'); a.disc(.5, .5, .478, '#f3e7cb'); a.ring(.5, .5, .455, '#2b2018', 3); a.ring(.5, .5, .425, '#2b2018', 3)
    for i in range(60):
        t = math.radians(i * 6 - 90)
        a.line(.5 + math.cos(t) * .425, .5 + math.sin(t) * .425, .5 + math.cos(t) * .455, .5 + math.sin(t) * .455, '#2b2018', 7 if i % 5 == 0 else 2)
    for i, n in enumerate(('XII', 'I', 'II', 'III', 'IIII', 'V', 'VI', 'VII', 'VIII', 'IX', 'X', 'XI')): a.turned(n, .5 + math.sin(math.radians(i * 30)) * .355, .5 - math.cos(math.radians(i * 30)) * .355, .092, '#1c140e', -i * 30, 'DejaVuSerif-Bold')
    a.ring(.5, .5, .283, '#2b2018', 5)

    a = P('cereal'); a.box(0, 0, 1, 1, '#f2b21d'); a.disc(.5, .52, .40, '#e4572e'); a.disc(.5, .52, .36, '#f8d15c')
    for i in range(14): t = i * 2.399; a.ring(.5 + math.cos(t) * .045 * math.sqrt(i) * 1.7, .60 + math.sin(t) * .03 * math.sqrt(i) * 1.7, .045, '#b8661c', 9)
    a.words('HOOPLA', .5, .13, .20, '#ffffff', '#b3261e'); a.words('crunchy oat hoops', .5, .23, .065, '#7a2a12', bold=False); a.words('FREE DRONE INSIDE!', .5, .92, .080, '#1a3f7a')
    a = P('cereal_side'); a.box(0, 0, 1, 1, '#e59f12'); a.words('Per 30 g', .5, .08, .15, '#5a2a10', bold=False)
    for i in range(14): a.box(.1, .14 + i * .055, .1 + r.uniform(.4, .8), .155 + i * .055, '#7a4a18')
    a = P('news'); a.box(0, 0, 1, 1, '#dcd6c6'); a.words('THE EVENING POST', .5, .055, .082, '#201d19'); a.line(.04, .095, .96, .095, '#201d19', 3)
    a.words('CHRISTMAS EVE: SNOW,', .5, .13, .058, '#201d19'); a.words('AND SOMETHING BUZZING', .5, .175, .058, '#201d19')
    a.box(.05, .22, .60, .50, '#8d8878'); a.disc(.33, .36, .07, '#3b3932'); [a.disc(.33 + dx, .33, .045, '#5b574d') for dx in (-.13, .13)]
    for c in range(3):
        for i in range(44):
            y = .22 + i * .0172
            if c < 2 and y < .52 or y > .97: continue
            a.box(.05 + c * .31, y, .05 + c * .31 + r.uniform(.18, .28), y + .006, '#7b766a')
    a = P('santa'); a.box(0, 0, 1, 1, '#f6f1e3')
    for i in range(12): a.line(.06, .16 + i * .07, .94, .16 + i * .07, '#b9cfe6', 1)
    for i, t in enumerate(('Dear Santa,', 'we were good (mostly).', 'Please bring', '2 DRONES', 'one RED and one BLUE.', "We won't race them", 'in the house.', '', 'Promise.')): a.words(t, .08, .125 + i * .07, .062 if i != 3 else .085, ('#2a3f8f', '#b3261e')[i == 3], bold=i == 3, left=True)
    star(a, .84, .80, .09, '#f2b21d')
    a = P('calendar'); a.box(0, 0, 1, 1, '#f7f4ec'); a.box(0, 0, 1, .2, '#a81e22'); a.words('DECEMBER', .5, .1, .115, '#ffffff')
    for i in range(31): x, y = .1 + (i % 7) * .133, .29 + (i // 7) * .14; a.words(str(i + 1), x, y, .065, '#2b2b2b' if i % 7 < 6 else '#b3261e', bold=False); (a.line(x - .05, y - .035, x + .05, y + .035, '#b3261e', 3) if i < 23 else a.ring(x, y, .062, '#b3261e', 4) if i == 23 else None)
    a = P('soup'); a.box(0, 0, 1, 1, '#b3261e'); a.box(0, .52, 1, 1, '#f4efe4'); a.words("Grandma's", .5, .17, .10, '#f4e2b0', bold=False); a.words('TOMATO', .5, .36, .16, '#ffffff'); a.words('SOUP', .5, .70, .17, '#b3261e'); a.disc(.13, .5, .06, '#f2b21d'); a.disc(.87, .5, .06, '#f2b21d')
    a = P('flour'); a.box(0, 0, 1, 1, '#f3ead6'); a.ring(.5, .5, .42, '#1d4f91', 6); a.words('MILL', .5, .30, .13, '#1d4f91'); a.words('FLOUR', .5, .5, .20, '#1d4f91'); a.words('1 kg', .5, .70, .10, '#1d4f91', bold=False)
    a = P('jam'); a.box(0, 0, 1, 1, '#fbf6e8'); a.ring2(.03, .05, .97, .95, '#a81e22', 4); a.words('Strawberry', .5, .36, .17, '#a81e22'); a.words('jam  1987', .5, .68, .13, '#444444', bold=False)
    a = P('honey'); a.box(0, 0, 1, 1, '#f5c542'); a.words('HONEY', .5, .42, .24, '#6b3a0c'); a.words('from real bees', .5, .76, .11, '#6b3a0c', bold=False)
    a = P('tea'); a.box(0, 0, 1, 1, '#1f5a34'); a.ring2(.04, .06, .96, .94, '#e5c777', 3); a.words('TEA', .5, .48, .34, '#e5c777')
    a = P('coffee'); a.box(0, 0, 1, 1, '#5a2f17'); a.ring2(.04, .06, .96, .94, '#e5c777', 3); a.words('COFFEE', .5, .48, .22, '#e5c777')
    a = P('bleach'); a.box(0, 0, 1, 1, '#1769b5'); a.disc(.5, .34, .36, '#ffffff'); a.words('BLITZ', .5, .31, .22, '#d62828'); a.words('GERMS HATE IT', .5, .42, .075, '#1769b5', bold=False); a.words('DANGER', .5, .72, .14, '#ffd23f'); a.words('Do not drink. Do not', .5, .82, .07, '#ffffff', bold=False); a.words('fly through.', .5, .88, .07, '#ffffff', bold=False)
    a = P('soap'); a.box(0, 0, 1, 1, '#f26a8d'); a.box(0, .66, 1, 1, '#ffffff'); a.words('BUBBLY', .5, .32, .21, '#ffffff'); a.words('dish tabs', .5, .82, .13, '#f26a8d')
    a = P('polish'); a.box(0, 0, 1, 1, '#5b2a86'); a.words('SHINE', .5, .30, .22, '#ffe08a'); star(a, .5, .60, .16, '#ffe08a', 8, .5); a.words('for silver', .5, .86, .11, '#ffffff', bold=False)
    a = P('match'); a.box(0, 0, 1, 1, '#c8352c'); a.box(.05, .08, .95, .92, '#f4d35e'); a.words('SWALLOW & CO', .5, .24, .115, '#8a1d18', bold=False); a.words('MATCHES', .5, .55, .17, '#8a1d18'); a.words('48 sticks', .5, .80, .10, '#8a1d18', bold=False)
    a = P('stamp'); a.box(0, 0, 1, 1, '#f3efe2'); a.box(.09, .10, .91, .90, '#2f6f9f'); fir(a, .5, .80, .58, '#dff0e4'); a.words('24', .82, .20, .16, '#ffffff')
    a = P('recipe'); a.box(0, 0, 1, 1, '#fbf3dc'); a.words('Gingerbread', .5, .10, .095, '#a81e22')
    for i, t in enumerate(('250 g honey, 100 g butter', '500 g flour, 2 eggs', 'cinnamon, cloves, ginger', 'Bake it, and stick it together', 'with icing. Two floors if you can.', 'Leave the front door open!')): a.words(t, .07, .24 + i * .125, .058, '#3b2a1c', bold=False, left=True)

    # Pictures for the walls
    a = P('art0'); a.grad('#f1b56b', '#5a6fa8'); a.disc(.68, .46, .09, '#fff1c2'); a.poly([(0, .62), (.25, .42), (.45, .60), (.7, .38), (1, .6), (1, 1), (0, 1)], '#5d6f86'); a.poly([(0, .74), (.4, .62), (1, .78), (1, 1), (0, 1)], '#e9eef5'); [fir(a, x, .92 + .02 * math.sin(x * 9), .22 + .1 * abs(math.sin(x * 7)), '#22463a') for x in (.1, .22, .8, .92)]
    a = P('art1'); a.grad('#3b2c22', '#241a14'); a.disc(.5, .40, .17, '#e6bd97'); a.poly([(.18, 1), (.26, .66), (.42, .56), (.58, .56), (.74, .66), (.82, 1)], '#27364f'); a.poly([(.32, .36), (.34, .20), (.5, .14), (.66, .20), (.68, .36), (.6, .27), (.4, .27)], '#cfcac2'); [a.disc(x, .40, .018, '#22180f') for x in (.43, .57)]; a.line(.42, .485, .58, .485, '#8a4a36', 3); a.poly([(.37, .455), (.5, .435), (.63, .455), (.5, .475)], '#cfcac2')
    a = P('art2'); a.grad('#9fd0ea', '#d8eef5'); a.poly([(0, .7), (1, .64), (1, 1), (0, 1)], '#4f9a59'); a.box(.28, .42, .66, .74, '#d8574a'); a.poly([(.24, .42), (.47, .22), (.70, .42)], '#6b3a2e'); a.box(.42, .56, .52, .74, '#4a2a1c'); a.box(.32, .48, .40, .56, '#fff2a8'); a.box(.55, .48, .63, .56, '#fff2a8'); a.disc(.84, .16, .08, '#ffd23f'); a.words('by Mia, 6', .72, .93, .06, '#23402a', bold=False)
    a = P('art3'); a.grad('#20304f', '#6f86ad'); a.poly([(0, .66), (1, .62), (1, 1), (0, 1)], '#1b2c49'); [a.line(.1 + i * .13, .72 + .05 * (i % 3), .2 + i * .13, .72 + .05 * (i % 3), '#8fa6c9', 2) for i in range(7)]; a.poly([(.32, .66), (.72, .66), (.66, .76), (.38, .76)], '#5a2c1c'); a.poly([(.51, .16), (.51, .62), (.74, .62)], '#f3ead6'); a.poly([(.48, .22), (.48, .62), (.32, .62)], '#e2d6bd')
    a = P('game'); a.box(0, 0, 1, 1, '#0f5e63'); a.disc(.5, .55, .30, '#f2b21d'); a.disc(.5, .55, .25, '#0f5e63'); star(a, .5, .55, .2, '#e4572e', 8, .5); a.words('MOUSE HUNT', .5, .17, .125, '#fff4d6'); a.words('for 2 to 4 players', .5, .92, .06, '#fff4d6', bold=False)
    a = P('puzzle'); a.grad('#f7d9a8', '#e98a6b'); a.poly([(0, .6), (.3, .4), (.6, .62), (1, .42), (1, 1), (0, 1)], '#3f6f8f'); a.words('1000 PIECES', .5, .14, .10, '#5a2418'); a.words('(two are missing)', .5, .90, .06, '#ffffff', bold=False)
    a = P('train_box'); a.box(0, 0, 1, 1, '#14365e'); a.box(0, .70, 1, .74, '#e5c777'); a.words('POLAR LINE', .5, .24, .16, '#e5c777'); a.words('toy railway with real smoke', .5, .42, .06, '#ffffff', bold=False); [a.box(.1 + i * .21, .52, .28 + i * .21, .68, ('#a81e22', '#1f5a34', '#a81e22', '#c98a2a')[i]) for i in range(4)]; [a.disc(.14 + i * .105, .69, .02, '#111111') for i in range(8)]
    spine = [('#6b1f1f', '#e5c777', 'A CHRISTMAS CAROL'), ('#1f3f5a', '#f0e6d0', 'MOBY DICK'), ('#2f5a34', '#e5c777', 'KNOTS FOR SAILORS'), ('#c98a2a', '#3a1c0c', 'CATS: A WARNING'), ('#3a2a5a', '#f0e6d0', 'THE STARS'), ('#8f2f3f', '#ffffff', 'JAM & CO'), ('#22303a', '#9fc0d0', 'CLOCKS REPAIRED'), ('#d8cdb4', '#3a2a1c', 'POEMS'), ('#1f5a5f', '#f4d35e', 'HOW TO FLY'), ('#5a3a20', '#e5c777', 'WOOD & WORM'), ('#a8431f', '#ffffff', '101 CAKES'), ('#33333b', '#d0d0d8', 'ATLAS')]
    for i, (c, t, w) in enumerate(spine):
        a = P(f'spine{i}'); a.box(0, 0, 1, 1, c); [a.box(0, y, 1, y + .012, t) for y in (.06, .09, .88, .91)]; a.turned(w, .5, .48, .5 if len(w) < 12 else .36, t, -90, None)
    for i in range(3): c, t, w = spine[(0, 6, 8)[i]]; a = P(f'cover{i}'); a.box(0, 0, 1, 1, c); a.ring2(.07, .05, .93, .95, t, 4); [a.words(q, .5, .24 + .11 * k, .11, t) for k, q in enumerate(w.split())]; star(a, .5, .72, .15, t, 6 + i, .55)
    for i, (c, w, to) in enumerate((('#f7f1e0', 'For Mia', 'from Santa'), ('#f7f1e0', 'For Ben', 'do not shake'), ('#e8d3a0', 'Granny', 'x x x'), ('#f3c6cc', 'Mum', 'open last'), ('#d5e6d0', 'the cat', 'fish'))):
        a = P(f'tag{i}'); a.box(0, 0, 1, 1, c); a.ring2(.03, .05, .97, .95, '#a81e22', 3); a.disc(.09, .5, .04, '#3a2a1c'); a.words(w, .54, .40, .19, '#1f2f5a'); a.words(to, .54, .72, .12, '#a81e22', bold=False)
    a = P('warning'); a.box(0, 0, 1, 1, '#f4c20d'); [a.poly([(i * .1, 0), (i * .1 + .05, 0), (i * .1 - .02, .14), (i * .1 - .07, .14)], '#1b1b1b') for i in range(12)]; a.words('FAN', .5, .42, .20, '#1b1b1b'); a.words('mind your fingers', .5, .72, .11, '#1b1b1b', bold=False)
    a = P('fragile'); a.box(0, 0, 1, 1, '#d9372c'); a.words('FRAGILE', .5, .40, .19, '#ffffff'); a.words('this side up (probably)', .5, .74, .085, '#ffffff', bold=False)
    a = P('airmail'); a.box(0, 0, 1, 1, '#f3efe4'); [a.poly([(i * .08, 0), (i * .08 + .04, 0), (i * .08 + .01, .07), (i * .08 - .03, .07)], ('#c8352c', '#2f5a9f')[i % 2]) for i in range(14)]; a.words('Santa Claus', .5, .45, .12, '#2a3f8f', bold=False); a.words('North Pole', .5, .64, .12, '#2a3f8f', bold=False)
    a = P('nest'); a.grad('#efe2c6', '#e0cda6'); a.disc(.5, .5, .2, '#8d8a86'); [a.disc(.5 + s * .16, .32, .1, '#a8a29c') for s in (-1, 1)]; [a.disc(.5 + s * .07, .46, .022, '#111111') for s in (-1, 1)]; a.disc(.5, .57, .03, '#d98a9a'); a.words('Grandpa', .5, .86, .14, '#4a3420', bold=False)
    a = P('nest2'); a.grad('#dfe9ef', '#c4d4de'); a.poly([(.2, .7), (.8, .7), (.8, .42)], '#f2b21d'); [a.disc(x, y, .035, '#d99a12') for x, y in ((.5, .64), (.68, .60), (.74, .5))]; a.words('one day', .5, .88, .14, '#2a4a6a', bold=False)
    for i, (c, d, k) in enumerate((('#e8d9b8', '#a8433a', 'rose'), ('#bcd3cf', '#3f7f78', 'stripe'), ('#f0d6d0', '#c97a88', 'dot'), ('#d9dfb8', '#6f8f3f', 'leaf'))):
        a = P(f'paper{i}'); a.box(0, 0, 1, 1, c)
        for x in range(8):
            if k == 'stripe': a.box(x / 8, 0, x / 8 + .05, 1, d); continue
            for y in range(8):
                u, v = (x + .5 * (y % 2) + .25) / 8, (y + .5) / 8
                if k == 'dot': a.disc(u, v, .018, d)
                if k == 'rose': a.disc(u, v, .026, d); a.disc(u, v, .012, '#e2a08f'); a.disc(u + .035, v + .02, .012, '#5f7f4a')
                if k == 'leaf': a.poly([(u, v - .04), (u + .018, v), (u, v + .04), (u - .018, v)], d)
    a = P('gears'); a.box(0, 0, 1, 1, '#2f4a6b'); [(a.ring(x, y, q, '#dfe9f5', 2), a.ring(x, y, q * .4, '#dfe9f5', 2), [a.line(x + math.cos(t * .5236) * q, y + math.sin(t * .5236) * q, x + math.cos(t * .5236) * q * 1.12, y + math.sin(t * .5236) * q * 1.12, '#dfe9f5', 4) for t in range(12)]) for x, y, q in ((.35, .4, .22), (.7, .62, .14), (.68, .24, .1))]; a.words('plan B', .3, .88, .1, '#dfe9f5', bold=False)
    a = P('map'); a.box(0, 0, 1, 1, '#eadfbe'); [a.box(*q, '#cdb98a') for q in ((.05, .1, .45, .9), (.55, .1, .95, .9))]; [a.line(.1 + i * .06, .5 + .3 * math.sin(i * .9), .16 + i * .06, .5 + .3 * math.sin((i + 1) * .9), '#b3261e', 4) for i in range(13)]; a.words('THE HOUSE', .5, .06, .06, '#3a2a1c'); a.words('X', .9, .5, .1, '#b3261e')
    a = P('ticket'); a.box(0, 0, 1, 1, '#e7a93b'); a.ring2(.05, .1, .95, .9, '#5a2a10', 3); a.words('ADMIT ONE', .5, .5, .16, '#5a2a10')
    a = P('cheese'); a.box(0, 0, 1, 1, '#f2c230'); a.box(0, 0, 1, .3, '#c8352c'); a.words('CHEDDAR', .5, .15, .14, '#ffffff'); [a.disc(x, y, q, '#d9a51e') for x, y, q in ((.2, .6, .06), (.6, .5, .04), (.8, .8, .07), (.45, .8, .05))]
    a = P('bandage'); a.box(0, 0, 1, 1, '#dba98a'); a.box(.33, .12, .67, .88, '#eed8c6'); [a.disc(x, y, .012, '#b98566') for x in (.1, .2, .8, .9) for y in (.3, .5, .7)]
    a = P('button'); a.box(0, 0, 1, 1, '#f4f0e6'); a.disc(.5, .5, .42, '#d62828'); a.words('PUSH', .5, .5, .2, '#ffffff')
    n = np.asarray(im, np.float32) / 255
    fib = noise(400, 2, seed=61, n=SHEET)
    n = np.clip(n * (1 + 0.06 * (fib[..., None] - 0.5)), 0, 1)
    Image.fromarray((n * 255 + 0.5).astype(np.uint8)).quantize(256, dither=Image.Dither.FLOYDSTEINBERG).convert('RGB').save(os.path.join(OUT, 'Print.png'), optimize=True)


class _Area:
    """Part of the sheet, told about from 0 to 1 both ways; circles and letters go by its shorter side."""
    def __init__(self, im, x, y, w, h):
        self.im, self.x, self.y, self.w, self.h, self.k = im, x, y, w, h, min(w, h)
        self.S = 3; self.t = Image.new('RGB', (w * 3, h * 3)); self.p = ImageDraw.Draw(self.t)
        _Area.kept = getattr(_Area, 'kept', [])
    def done(self): self.im.paste(self.t.resize((self.w, self.h), Image.LANCZOS), (self.x, self.y))
    def X(self, x): return x * self.w * 3
    def Y(self, y): return y * self.h * 3
    def _(self, f): f(); self.done()
    def box(self, a, b, c, d, col): self._(lambda: self.p.rectangle((self.X(a), self.Y(b), self.X(c), self.Y(d)), fill=col))
    def disc(self, x, y, r, col): q = r * self.k * 3; self._(lambda: self.p.ellipse((self.X(x) - q, self.Y(y) - q, self.X(x) + q, self.Y(y) + q), fill=col))
    def ring(self, x, y, r, col, w): q = r * self.k * 3; self._(lambda: self.p.ellipse((self.X(x) - q, self.Y(y) - q, self.X(x) + q, self.Y(y) + q), outline=col, width=w * 3))
    def ring2(self, a, b, c, d, col, w): self._(lambda: self.p.rectangle((self.X(a), self.Y(b), self.X(c), self.Y(d)), outline=col, width=w * 3))
    def line(self, a, b, c, d, col, w): self._(lambda: self.p.line((self.X(a), self.Y(b), self.X(c), self.Y(d)), fill=col, width=w * 3))
    def poly(self, pts, col): self._(lambda: self.p.polygon([(self.X(x), self.Y(y)) for x, y in pts], fill=col))
    # star() and fir() draw with these, in shares of the area
    def polygon(self, pts, fill): self.poly(pts, fill)
    def rectangle(self, q, fill): self.box(*q, fill)
    def grad(self, top, low):
        k = np.linspace(0, 1, self.h * 3)[:, None, None]; c = np.array(rgb(top)) * (1 - k) + np.array(rgb(low)) * k
        self.t.paste(Image.fromarray((np.broadcast_to(c, (self.h * 3, self.w * 3, 3)) * 255).astype(np.uint8))); self.done()
    def words(self, s, x, y, size, col, edge=None, bold=True, left=False):
        """size: how high the letters are, as a share of its width (or of its height, if that's more than twice as much)."""
        size *= self.k * 3 * (1.0 if self.w <= self.h * 1.3 else 1.25); f = fonts()(size, bold); wide, room = f.getlength(s), self.w * 3 * (0.94 - (x if left else 0))
        if wide > room: size *= room / wide; f = fonts()(size, bold)
        size /= self.k * 3
        self._(lambda: self.p.text((self.X(x), self.Y(y)), s, fill=col, font=f, anchor='lm' if left else 'mm', stroke_width=int(size * self.k * .3) if edge else 0, stroke_fill=edge))
    def turned(self, s, x, y, size, col, deg, face):
        f = ImageFont.truetype(f'/usr/share/fonts/truetype/dejavu/{face}.ttf', int(size * self.k * 3)) if face else fonts()(size * self.k * 3)
        l, t, r_, b = f.getbbox(s); g = Image.new('L', (r_ - l + 8, b - t + 8)); ImageDraw.Draw(g).text((4 - l, 4 - t), s, fill=255, font=f)
        g = g.rotate(deg, expand=True, resample=Image.BICUBIC)
        self.t.paste(Image.new('RGB', g.size, col), (int(self.X(x) - g.width / 2), int(self.Y(y) - g.height / 2)), g); self.done()


# ---------------------------------------------------------------- cut out

def flat(objects, size, path, wide, tall, samples=48):
    """A picture of something straight from above (z), on nothing."""
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.data.type, cam.data.ortho_scale = 'ORTHO', max(wide, tall); cam.location = (0, 0, 10); sc.camera = cam
    sc.world = bpy.data.worlds.new('w'); sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[0].default_value = (1, 1, 1, 1); sc.world.node_tree.nodes['Background'].inputs[1].default_value = 1.0
    sc.render.engine = 'CYCLES'; sc.cycles.samples, sc.cycles.use_denoising = samples, False; sc.render.film_transparent = True
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = size[0], size[1], 100
    sc.view_settings.view_transform = 'Standard'; sc.render.image_settings.file_format, sc.render.image_settings.color_mode = 'PNG', 'RGBA'
    sc.render.filepath = path; bpy.ops.render.render(write_still=True)


def bleed(a):
    """Colour carries on a little into where nothing is, so that no dark rim shows."""
    solid = a[..., 3] > 0.35
    i = ndimage.distance_transform_edt(~solid, return_distances=False, return_indices=True)
    a[..., :3] = np.where(solid[..., None], a[..., :3], a[..., :3][i[0], i[1]]); return a


def cut(name, S, col_only=False):
    a = np.asarray(Image.open(os.path.join(WORK, name + '_raw.png')), np.float32) / 255
    k = np.maximum(a[..., 3:], 1e-3); a = bleed(np.dstack([a[..., :3], a[..., 3]]))
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name + '.png'), optimize=True)


def twig():
    """A branch of the fir, 512 x 1024: its stalk at the bottom in the middle, side twigs left and right, all with needles."""
    kit.clear(); m = Model('twig', house=False); r = np.random.default_rng(70)
    G = ['#1d4a2a', '#245a32', '#2f6b3a', '#17402a', '#3a7a42']
    def needles(a, b, long, n, first=0.0):
        d = b - a; w = d.normalized(); side = w.cross(Vector((0, 0, 1))).normalized()
        for i in range(n):
            t = first + (1 - first) * (i + r.random()) / n; p = a + d * t; s = 1 if i % 2 else -1; lean = r.uniform(0.45, 0.95)
            q = (w * math.cos(lean) + (side * s * math.sin(lean) + Vector((0, 0, r.uniform(-0.5, 0.6)))) ).normalized(); L = long * r.uniform(0.75, 1.1) * (1.05 - 0.45 * t)
            m.tube([p, p + q * L * 0.6, p + q * L + w * L * 0.12], [0.013, 0.012, 0.003], 'Toy', G[int(r.integers(5))], seg=5, alpha=MATT)
    a, b = Vector((0, -2, 0)), Vector((0.03, 1.72, 0))
    m.tube([a, b], [0.045, 0.014], 'Toy', '#5a4028', alpha=MATT); needles(a, b, 0.34, 150)
    for i in range(9):
        y = -1.55 + i * 0.33; s = 1 if i % 2 else -1; L = 0.80 * (1 - 0.055 * i) * (0.75 if i == 0 else 1)
        p = Vector((0, y, 0)); q = p + Vector((s * L * 0.80, L * 0.72, r.uniform(-0.1, 0.1)))
        m.tube([p, q], [0.024, 0.009], 'Toy', '#5f452c', alpha=MATT); needles(p, q, 0.27, 74, 0.06)
    m.objects(); flat(None, (512, 1024), os.path.join(WORK, 'Twig_raw.png'), 2, 4); cut('Twig', 0)


def fluff():
    """Dust, hair and wadding: four different, each a quarter of 512 x 512."""
    kit.clear(); m = Model('fluff', house=False); r = np.random.default_rng(71)
    for k in range(4):
        cx, cy = (k % 2) * 2 - 1, (k // 2) * 2 - 1
        for i in range((210, 260, 150, 320)[k]):
            a = r.uniform(0, 2 * math.pi); d = abs(r.normal(0, 0.27)); p = Vector((cx + math.cos(a) * d, cy + math.sin(a) * d, r.uniform(-0.1, 0.1))); pts = [p]; w = r.uniform(0, 2 * math.pi)
            for _ in range(r.integers(5, 12)):
                w += r.normal(0, 0.8); p = p + Vector((math.cos(w), math.sin(w), 0)) * r.uniform(0.05, 0.11)
                p.x = cx + max(-0.93, min(0.93, p.x - cx)); p.y = cy + max(-0.93, min(0.93, p.y - cy)); pts.append(p)
            m.tube(pts, r.uniform(0.006, 0.013), 'Toy', '#%02x%02x%02x' % tuple(int(v) for v in (np.array((168, 160, 150)) * r.uniform(0.75, 1.3)).clip(0, 255)), seg=4, alpha=MATT, smooth_path=2)
    m.objects(); flat(None, (512, 512), os.path.join(WORK, 'Fluff_raw.png'), 4, 4); cut('Fluff', 0)


def rug():
    """The rug's pattern: borders, a field of diamonds, a medallion. Real colours, thread by thread."""
    from PIL import Image
    w, h = 1024, 614; r = np.random.default_rng(77); a = np.zeros((h, w, 3)); step_ = 4
    for y in range(0, h, step_):
        for x in range(0, w, step_): a[y:y + step_, x:x + step_] = np.array(kit.rgb(weft((x + 2) / w, 1 - (y + 2) / h))[:3]) * r.uniform(0.86, 1.1)
    Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, 'Rug.png'), optimize=True)


def weft(u, v):
    """Its pattern: borders, a field of diamonds, a medallion."""
    x, y = (u - 0.5) * 30, (v - 0.5) * 18; e = min(15 - abs(x), 9 - abs(y))
    red, blue, sand, dark = '#8c2320', '#1f3450', '#d8c39a', '#3a1512'
    if e < 0.35: return sand
    if e < 0.7: return dark
    if e < 2.2: q = ((x + y) if abs(x) / 15 > abs(y) / 9 else (x - y)); k = abs(((x if abs(y) / 9 > abs(x) / 15 else y) * 0.8) % 2 - 1); return sand if abs(e - 1.45) < 0.65 * k - 0.05 else blue
    if e < 2.55: return dark
    if e < 2.85: return sand
    d = abs(x) / 1.55 + abs(y)
    if d < 1.0: return sand
    if d < 2.3: return blue
    if d < 2.8: return sand
    if d < 5.0: return dark if (int(d * 2.5) % 2) else red
    if d < 5.4: return sand
    a, b = abs((x * 0.5 + y * 0.8) % 2 - 1), abs((x * 0.5 - y * 0.8) % 2 - 1)
    return sand if a + b < 0.42 else blue if a + b < 0.8 else red


ALL = [smooth, grain, weave, pile, paper, card, ginger, sheet, brushed, plaster, brick, granite, concrete, lawn, wraps, prints, twig, fluff, rug]
if __name__ == '__main__':
    for f in ALL:
        if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]: f(); print(f.__name__, flush=True)
