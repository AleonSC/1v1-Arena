"""Moonshadow's textures, as small as on the first PlayStation: 64 by 64 dots of 16 colours each, painted with numpy.

    python3 textures.py [Timber] [Kawara] ...

Colours lie round mid grey, so that vertex colours come out as they were picked. Alpha is what can be seen through: only Leaf and
Lattice have holes. Nothing here has bumps or gloss: the grain is painted on.
"""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Resources', 'Moonshadow')
N = 64
Y, X = np.mgrid[0:N, 0:N]


def noise(seed, *scales):
    """Seamless noise, 0 to 1. scales: (sigma down, sigma across, weight) in dots."""
    r = np.random.default_rng(seed)
    s = np.zeros((N, N))
    for a, b, w in scales:
        g = nd.gaussian_filter(r.standard_normal((N, N)), (a, b), mode='wrap')
        s += w * g / g.std()
    return np.clip(0.5 + (s - s.mean()) / s.std() * 0.2, 0, 1)


def save(name, tone, alpha=None, even=True, colors=16):
    """tone: grey, or colours. even: brought to mid grey on the whole."""
    a = np.stack([tone] * 3, -1) if tone.ndim == 2 else tone
    seen = np.ones((N, N), bool) if alpha is None else alpha > 0.5
    if even: a = a / a[seen].mean() * 0.5
    a = (np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)
    few = np.asarray(Image.fromarray(a).quantize(colors, dither=Image.Dither.NONE).convert('RGB'))
    path = os.path.join(OUT, name + '.png')
    Image.fromarray(np.dstack([few, np.where(seen, 255, 0).astype(np.uint8)]) if alpha is not None else few).save(path, optimize=True)
    print(f'{name:8} {os.path.getsize(path):5} bytes')


def warm(tone, much=.06):
    """Darker parts a little redder, lighter ones a little yellower."""
    k = (tone - tone.mean()) * much * 4
    return np.dstack([tone * (1.03 - k * .3), tone, tone * (.97 - k)])


def timber():
    """Grain that runs up the picture. One picture is a metre."""
    grain = noise(1, (14, .7, 1), (9, 1.6, .7))
    knot = np.zeros((N, N))
    for x, y in ((14, 20), (45, 47)): knot += np.exp(-((X - x) ** 2 / 9 + (Y - y) ** 2 / 40))
    save('Timber', warm(.62 + (grain - .5) * .55 - knot * .25))


def boards(name, seed, ends):
    """Eight boards side by side, 1.6 m in all, running up the picture. ends: where one stops the next begins."""
    r = np.random.default_rng(seed)
    grain = noise(seed, (12, .8, 1), (6, 1.4, .5))
    t = .64 + (grain - .5) * .4
    for i in range(8):
        b = slice(i * 8, i * 8 + 8)
        t[:, b] *= r.uniform(.84, 1.14)
        t[:, i * 8] *= .42; t[:, i * 8 + 1] *= 1.12
        if ends:
            for y in (int(r.integers(0, 30)), int(r.integers(34, 64))): t[y, b] *= .5; t[(y + 1) % N, b] *= 1.1
        else:
            for y in (6, 58): t[y, i * 8 + 4] *= .45  # nails
    save(name, warm(t))


def plaster():
    """Limewash with hairline cracks and rain down it. A picture is 2 m."""
    t = .7 + (noise(3, (9, 9, 1), (3, 3, .5)) - .5) * .26 + (noise(4, (12, 1, 1)) - .5) * .1 + (noise(5, (.6, .6, 1)) - .5) * .07
    r = np.random.default_rng(6)
    for x, y in ((9, 5), (40, 30), (54, 50)):
        for _ in range(17):
            t[y % N, x % N] *= .72; y += 1; x += int(r.integers(-1, 2))
    save('Plaster', warm(t, .04))


def kawara():
    """Roof tiles, four across and four up: a round one between every two hollow ones. A picture is 1.2 m wide and 1.2 m of slope."""
    u, v = X % 16, 15 - Y % 16  # v runs up the slope
    rib = u < 6
    t = np.where(rib, np.array([.52, .86, 1.0, .84, .6, .38])[np.minimum(u, 5)], np.array([.5, .56, .6, .62, .6, .58, .56, .54, .52, .46])[np.clip(u - 6, 0, 9)])
    t = t * np.where(v == 0, .4, np.where(v == 1, 1.22, 1.0 - .012 * v))
    own = np.random.default_rng(7).uniform(.86, 1.14, (4, 4))
    t = t * own[Y // 16, X // 16] * (.88 + .24 * noise(8, (5, 5, 1), (1, 1, .5)))
    save('Kawara', np.dstack([t * .97, t, t * 1.05]))


def tatami():
    """Mats of two metres by one, laid like bricks, in cloth edges. A picture is 2 m each way."""
    t = .66 + (np.sin(Y * np.pi) * 0 + (Y % 2) * .06) + (noise(9, (.8, 9, 1)) - .5) * .22 + (noise(10, (8, 8, 1)) - .5) * .1
    c = np.dstack([t * 1.02, t * 1.02, t * .92])
    for row in (0, 1):
        a = row * 32
        c[a:a + 32] *= (.94, 1.05)[row]
        c[[a, a + 31]] = (.17, .21, .19); c[[a + 1]] *= .8
        x = (0, 32)[row]; c[a + 1:a + 31, x] *= .55
    save('Tatami', c)


def thatch():
    """Straw laid downhill: stalks run up the picture. One picture is a metre."""
    stalk = noise(11, (7, .7, 1), (4, 1, .6))
    layer = np.where((Y + (noise(12, (1, 3, 1)) * 5).astype(int)) % 21 < 2, .62, 1.0)
    save('Thatch', warm((.62 + (stalk - .5) * .8) * layer, .08))


def earth():
    """Trodden earth with grit and small stones. One picture is two metres."""
    t = .6 + (noise(13, (7, 7, 1), (2.4, 2.4, .8)) - .5) * .42 + (noise(14, (.7, .7, 1)) - .5) * .3
    r = np.random.default_rng(15)
    for _ in range(26):
        x, y, k = int(r.integers(N)), int(r.integers(N)), r.uniform(.82, 1.0)
        t[y, x] = k; t[y, (x + 1) % N] = k * .86; t[(y + 1) % N, x] = k * .7; t[(y + 1) % N, (x + 1) % N] *= .6
    save('Earth', warm(t))


def stone():
    """Rough blocks, two rows of them. A picture is 1.2 m."""
    t = .64 + (noise(16, (2.5, 2.5, 1), (1, 1, .6)) - .5) * .4
    for row in range(3):
        a, b = (0, 21, 42, 64)[row:row + 2]
        cuts = [(4, 27, 46), (15, 38, 57), (0, 21, 50)][row]
        r = np.random.default_rng(17 + row)
        for i, x in enumerate(cuts):
            wide = (cuts[(i + 1) % 3] - x) % N
            xs = (x + np.arange(wide)) % N
            t[a:b, xs] *= r.uniform(.84, 1.12)
            t[a:b, x] = .3
        t[a] = .3; t[a + 1] *= 1.18
    save('Stone', np.dstack([t, t, t * 1.03]))


def slate():
    """Slates set on their points with thick white joints between them. A picture is 0.92 m."""
    d = np.minimum((X + Y) % 32, (X - Y) % 32); d = np.minimum(d, 32 - np.maximum((X + Y) % 32, (X - Y) % 32))
    t = np.where(d < 4, .98 - d * .05, .27 + (noise(20, (2, 2, 1)) - .5) * .12)
    save('Slate', np.dstack([t, t, t * 1.06]), even=False)


def metal():
    """Streaks along it, and one bright one."""
    t = .62 + (noise(21, (20, .8, 1), (3, 3, .4)) - .5) * .5
    t[:, 20:23] *= 1.35; t[:, 52:54] *= 1.25
    save('Metal', np.dstack([t * .97, t, t * 1.05]))


def cloth():
    """A coarse weave with folds. A picture is 0.4 m."""
    save('Cloth', .62 + ((X + Y) % 4 < 2) * .1 + (noise(22, (6, 3, 1)) - .5) * .4)


def dirt():
    """Paint and lacquer: hardly anything."""
    save('Dirt', .66 + (noise(23, (4, 4, 1), (1, 1, .5)) - .5) * .16)


def lattice():
    """Eight bars to the metre with two rails behind them; the rest is holes."""
    u = X % 8
    bar = (u >= 2) & (u <= 5)
    rail = np.isin(Y, (14, 15, 40, 41))
    t = np.where(bar, np.array([0, 0, .8, .66, .6, .42, 0, 0])[u], .34) * (.85 + .3 * noise(24, (8, 1, 1)))
    save('Lattice', warm(t), (bar | rail) * 1.0)


def leaf():
    """Four sorts in one picture: pine (top left), cherry (top right), bamboo (bottom left), grass (bottom right)."""
    a, t = np.zeros((N, N)), np.ones((N, N)) * .5
    r = np.random.default_rng(25)

    def dab(x0, y0, x, y, k):
        if 0 <= x < 32 and 0 <= y < 32: a[y0 + int(y), x0 + int(x)] = 1; t[y0 + int(y), x0 + int(x)] = k

    def stroke(x0, y0, x, y, way, l, k0, k1):
        for i in range(int(l * 1.5) + 1): dab(x0, y0, x + np.cos(way) * i / 1.5, y - np.sin(way) * i / 1.5, k0 + (k1 - k0) * i / (l * 1.5))
    for _ in range(105):  # needles, up and outwards from twigs in a flat clump
        x = r.uniform(2, 30); y = 27 - np.sqrt(max(0, 1 - ((x - 16) / 15) ** 2)) * r.uniform(0, 17)
        for k in (-.7, 0, .7): stroke(0, 0, x, y, np.pi / 2 + k + r.uniform(-.3, .3), r.uniform(2.5, 5), .34, r.uniform(.55, .85))
    for _ in range(150):  # blossom, in a ball
        w, l = r.uniform(0, 6.28), np.sqrt(r.uniform(0, 1)) * 13.5
        x, y = 16 + np.cos(w) * l * 1.05, 16 + np.sin(w) * l * .95
        k = r.uniform(.5, .8) + .2 * (1 - y / 32)
        for dx, dy, q in ((0, 0, 1.1), (1, 0, 1), (0, 1, .8), (1, 1, .72)): dab(32, 0, x + dx, y + dy, k * q)
    for _ in range(26):  # long leaves that hang
        x, y = r.uniform(3, 29), r.uniform(2, 20)
        for s in (0, 1): stroke(0, 32, x, y + s, -np.pi / 2 + r.uniform(-1.0, 1.0), r.uniform(6, 11), r.uniform(.4, .55), r.uniform(.6, .9))
    for i in range(17):  # blades, from the foot up
        x = 2 + i * 1.75 + r.uniform(-.5, .5)
        l, lean = r.uniform(12, 29), r.uniform(-.35, .35)
        for s in range(int(l)):
            k = .38 + .5 * s / 29
            dab(32, 32, x + lean * s * s / 29, 31 - s, k)
            if s < l * .55: dab(32, 32, x + 1 + lean * s * s / 29, 31 - s, k * .8)
    save('Leaf', t, a)


def shoji():
    """A paper door from the front, a metre by two: half of it is 32 dots across. Laths over paper with a patch here and there."""
    c = np.ones((N, N)) * .86 + (noise(26, (3, 3, 1), (1, 1, .4)) - .5) * .16
    lath = np.zeros((N, N))
    for x0 in (0, 32):
        for x in (8, 16, 24): lath[:, x0 + x - 1:x0 + x + (x == 16)] = 1
        for y in range(0, 54, 9): lath[y, x0:x0 + 32] = 1
    c[19:27, 41:48] = .97; c[37:45, 9:15] = .76  # patches
    save('Shoji', np.where(lath > 0, .3, c), 1 - lath, even=False)


ALL = {'Timber': timber, 'Boards': lambda: boards('Boards', 2, False), 'Planks': lambda: boards('Planks', 27, True), 'Plaster': plaster, 'Kawara': kawara, 'Tatami': tatami, 'Thatch': thatch,
       'Earth': earth, 'Stone': stone, 'Slate': slate, 'Metal': metal, 'Cloth': cloth, 'Dirt': dirt, 'Lattice': lattice, 'Leaf': leaf, 'Shoji': shoji}
if __name__ == '__main__':
    for n in sys.argv[1:] or ALL: ALL[n]()
