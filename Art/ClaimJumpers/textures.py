"""The pictures: python3 textures.py (numpy, Pillow). Rock, plates and the gas giant with its rings come from the Space Game repository;
the nebula is made up here. Rock and Hull are packed for the shaders: red and green are the slopes, blue is how bright it is.
"""
import os, sys
import numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
FROM = os.environ.get('SPACE_GAME', os.path.join(HERE, '..', '..', '..', 'space-game')) + '/Assets/SpaceGame/Textures/'
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'ClaimJumpers')


def load(name, mode, size): return np.asarray(Image.open(FROM + name + '.png').convert(mode).resize(size, Image.LANCZOS)).astype(np.float32) / 255


def pack(name, size=(1024, 1024)):
    grey, slope = load(name, 'L', size), load(name + '_Normal', 'RGB', size)
    low, high = np.percentile(grey, (0.5, 99.5))
    grey = np.clip((grey - low) / (high - low), 0, 1)
    save(np.dstack([slope[..., 0], slope[..., 1], grey]), name)


def save(a, name): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, name + '.png'), optimize=True)


def value(p, seed):
    """Smooth noise at points in space."""
    i = np.floor(p).astype(np.int64); f = p - i; f = f * f * (3 - 2 * f)
    def h(d):
        n = (i[..., 0] + d[0]) * 73856093 ^ (i[..., 1] + d[1]) * 19349663 ^ (i[..., 2] + d[2]) * 83492791 ^ seed * 2654435
        n = (n ^ n >> 13) * 1274126177 & 0x7fffffff
        return ((n ^ n >> 16) & 0xffff) / 65535.0
    def mix(a, b, t): return a + (b - a) * t
    x = [[mix(h((0, y, z)), h((1, y, z)), f[..., 0]) for y in (0, 1)] for z in (0, 1)]
    return mix(mix(x[0][0], x[0][1], f[..., 1]), mix(x[1][0], x[1][1], f[..., 1]), f[..., 2])


def heaps(p, seed, n=6):
    total, much, out = 0, .5, 0
    for k in range(n): out = out + value(p * 2 ** k + 13.7 * k, seed + k) * much; total += much; much *= .55
    return out / total


def nebula(w=2048, h=1024):
    """Seen from the middle of a ball, laid out flat: straight ahead (+z) is in the middle, up is up."""
    a, e = np.meshgrid((np.arange(w) + .5) / w * 2 * np.pi - np.pi, np.pi / 2 - (np.arange(h) + .5) / h * np.pi)
    d = np.stack([np.sin(a) * np.cos(e), np.sin(e), np.cos(a) * np.cos(e)], -1)
    bend = np.stack([heaps(d * 1.6 + s, 40 + s, 4) for s in (0, 7, 19)], -1) - .5
    q = d + bend * .9
    axis = np.array([.38, .82, -.42]); axis /= np.linalg.norm(axis)
    band = np.exp(-(q @ axis) ** 2 * 7.5)
    cloud, fine, lanes = heaps(q * 2.2 + 3, 1), heaps(q * 5.5 + 9, 11), heaps(q * 3.4 + 21, 23)
    body = np.clip((cloud - .40) * 2.6, 0, 1) * (.25 + .75 * band) * (.55 + .9 * fine)
    dark = np.clip((lanes - .50) * 5.0, 0, 1) * band
    hue = np.clip((heaps(d * 1.25 + 31, 57, 4) - .5) * 3.4 + .5, 0, 1)[..., None]
    c = np.array([.05, .22, .34]) * (1 - hue) + np.array([.42, .13, .30]) * hue       # sea blue to wine red
    warm = np.clip((cloud - .56) * 5, 0, 1)[..., None]
    c = c * (1 - warm * .6) + np.array([.78, .50, .32]) * warm * .6                    # the thick of it glows like embers
    out = np.array([.010, .014, .030]) + c * body[..., None] * (1 - .8 * dark[..., None])
    grain = np.random.RandomState(1).uniform(-.5, .5, out.shape) / 255                 # or you'd see the steps between two shades
    return np.clip(out, 0, 1) ** (1 / 2.2) + grain


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    pack('Rock'); pack('Hull')
    save(load('Goliath', 'RGB', (2048, 1024)), 'Planet')
    Image.open(FROM + 'Rings.png').convert('RGBA').save(os.path.join(OUT, 'Rings.png'))
    save(nebula(), 'Nebula')
