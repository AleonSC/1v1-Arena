"""Moonshadow's own textures, painted with numpy: python3 textures.py [Kawara] [Tatami] [Thatch] [Earth]

Colours lie round mid grey (as in ../Heist/textures.py), so that vertex colours come out as they were picked. Alpha is how
smooth it is, Bumps are normals. Timber, stone, plaster, cloth and metal are Heist's and Broadside's.
"""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Resources', 'Moonshadow')


def noise(seed, n, *scales):
    """Seamless noise, 0 to 1. scales: (sigma down, sigma across, weight) in pixels."""
    r = np.random.default_rng(seed)
    s = np.zeros((n, n))
    for a, b, w in scales:
        g = nd.gaussian_filter(r.standard_normal((n, n)), (a, b), mode='wrap')
        s += w * g / g.std()
    s -= s.mean()
    return np.clip(0.5 + s / s.std() * 0.18, 0, 1)


def save(name, tone, alpha, height, strong):
    a = np.stack([tone] * 3, -1) if tone.ndim == 2 else tone
    a = np.clip(a / a.mean((0, 1), keepdims=True) * 0.5, 0, 1)
    write(name, np.dstack([a, np.clip(alpha, 0, 1)]))
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strong
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strong
    n = np.dstack([-dx, dy, np.ones_like(height)])
    write(name + 'Bumps', n / np.linalg.norm(n, axis=2, keepdims=True) * 0.5 + 0.5)


def write(name, a):
    path = os.path.join(OUT, name + '.png')
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(path, optimize=True)
    print(name, os.path.getsize(path) >> 10, 'KB')


def kawara():
    """Roof tiles from above, four across and four up: each laps over the one below it. A picture is 1.2 m wide and 1.2 m of slope."""
    n = 512
    y, x = np.mgrid[0:n, 0:n] / n
    u, v = x * 4 % 1, (1 - y) * 4 % 1  # v runs up the slope
    pan = np.cos((u - 0.5) * 2 * np.pi) * 0.5  # the hollow between two ribs
    lap = 1 - v  # thickest at its lower edge
    edge = np.exp(-(np.minimum(v, 1 - v) / 0.035) ** 2)
    i, j = np.floor(x * 4).astype(int), np.floor((1 - y) * 4).astype(int) % 4
    own = np.random.default_rng(5).uniform(0, 1, (4, 4))[j, i]
    dirt, fine = noise(1, n, (40, 40, 1), (10, 10, .6)), noise(2, n, (1.2, 1.2, 1), (4, 4, 1))
    tone = 0.7 + (own - .5) * .16 + (dirt - .5) * .3 + (fine - .5) * .14 - edge * .25
    save('Kawara', tone, .5 + (own - .5) * .2 + (fine - .5) * .3 - edge * .3, nd.gaussian_filter(lap * 9 - pan * 5 + fine * .8, 1, mode='wrap'), .35)


def tatami():
    """Woven rush: fine ribs across the mat. A picture is 0.5 m, the ribs run across it."""
    n = 512
    y, x = np.mgrid[0:n, 0:n] / n
    rib = np.abs(np.sin(y * np.pi * 40)) ** .6
    warp = np.sin(x * 2 * np.pi * 20) * .5 + .5
    straw = noise(3, n, (1.2, 45, 1), (.8, 16, .6))
    worn = noise(4, n, (60, 60, 1))
    tone = .7 + (straw - .5) * .3 + (rib - .7) * .2 + (worn - .5) * .1
    save('Tatami', tone, .25 + rib * .25, nd.gaussian_filter(rib * 2.2 + straw * 1.2 + warp * rib * .5, .8, mode='wrap'), .8)


def thatch():
    """Straw laid downhill: stalks run up the picture. One picture is a metre."""
    n = 512
    raw = noise(6, n, (26, 1, 1), (40, 2, 1), (18, 5, .6))
    y, x = np.mgrid[0:n, 0:n].astype(float)
    bend = (noise(7, n, (40, 14, 1)) - .5) * 9
    stalk = nd.map_coordinates(raw, [y, x + bend], order=1, mode='wrap')
    clump = noise(8, n, (18, 12, 1), (50, 40, .7))
    save('Thatch', .62 + (stalk - .5) * .75 + (clump - .5) * .35, .1 + stalk * .15, nd.gaussian_filter(stalk * 7 + clump * 3, .7, mode='wrap'), 1.0)


def earth():
    """Trodden earth with grit and small stones in it. One picture is two metres."""
    n = 1024
    big, mid, fine = noise(9, n, (60, 60, 1), (24, 24, .8)), noise(10, n, (9, 9, 1), (4, 4, .8)), noise(11, n, (1.1, 1.1, 1), (2, 2, .6))
    r = np.random.default_rng(12)
    y, x = np.mgrid[0:n, 0:n].astype(float)
    pebble = np.zeros((n, n)); tint = np.zeros((n, n))
    for _ in range(420):
        px, py, s, k, t = r.uniform(0, n), r.uniform(0, n), r.uniform(3, 9) ** 1.0, r.uniform(.6, 1), r.uniform(0, np.pi)
        m = int(s * 2.4)
        ys, xs = (np.arange(int(py) - m, int(py) + m) % n)[:, None], (np.arange(int(px) - m, int(px) + m) % n)[None, :]
        dy, dx = np.arange(-m, m)[:, None], np.arange(-m, m)[None, :]
        a, b = dx * np.cos(t) + dy * np.sin(t), (-dx * np.sin(t) + dy * np.cos(t)) / k
        h = np.sqrt(np.clip(1 - (a * a + b * b) / (s * s), 0, 1))
        old = pebble[ys, xs]
        pebble[ys, xs] = np.maximum(old, h * s / 9)
        tint[ys, xs] = np.where(h > .15, r.uniform(-.1, .22), tint[ys, xs])
    tone = .66 + (big - .5) * .35 + (mid - .5) * .25 + (fine - .5) * .28 + tint
    save('Earth', tone, .12 + pebble * .3 + (big - .5) * .2, nd.gaussian_filter(pebble * 7 + mid * 7 + big * 9 + fine * 1.4, .8, mode='wrap'), .55)


ALL = {'Kawara': kawara, 'Tatami': tatami, 'Thatch': thatch, 'Earth': earth}
if __name__ == '__main__':
    for n in sys.argv[1:] or ALL: ALL[n]()
