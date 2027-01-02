"""What's behind the bridge, and what drifts across it.

    python3 pictures.py      Far.png: the river and the town on its other side. Fog.png: clouds that repeat, thin in one channel and thick in the other.
"""
import os
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, gaussian_filter1d

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'TheHandoff')
W, H, BANK = 2048, 1024, 560  # BANK: the row where the water begins
dice = np.random.RandomState(21)


def lin(h):
    c = np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]); return np.where(c < 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


def save(name, a, mode='RGB'):
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8), mode).save(os.path.join(OUT, name + '.png'), optimize=True)
    print(name, os.path.getsize(os.path.join(OUT, name + '.png')) >> 10, 'KB')


def far():
    """All in linear light, and turned into the usual kind at the end."""
    y = np.arange(BANK)[:, None] / BANK
    sky = lin('#0b1420') * (1 - y ** 1.6)[..., None] + lin('#4d6470') * (y ** 1.6)[..., None]
    sky = np.repeat(sky, W, 1)
    # The moon, somewhere behind the clouds.
    yy, xx = np.mgrid[0:BANK, 0:W]
    d = np.hypot(xx - 560, yy - 150); sky += (np.exp(-(d / 34) ** 4) * 0.42 + np.exp(-d / 95) * 0.13 + np.exp(-d / 330) * 0.055)[..., None] * lin('#dbe6ea')
    haze = lin('#4a606b')
    lights = np.zeros((BANK, W, 3))
    for layer, (near, low, high, wide) in enumerate(((0.16, 120, 250, 90), (0.34, 70, 170, 120), (0.62, 40, 105, 150))):
        mask, x = np.zeros((BANK, W)), 0
        while x < W:
            w = int(dice.uniform(0.35, 1) * wide); h = int(dice.uniform(low, high)); kind = dice.randint(5)
            mask[BANK - h:, x:x + w] = 1
            if kind == 0:  # a spire
                for i in range(70):
                    k = int((1 - i / 70) * w * 0.32); c = x + w // 2; mask[max(0, BANK - h - i), max(0, c - k):c + k + 1] = 1
            elif kind == 1:  # a gable
                for i in range(w // 3):
                    k = int((1 - i / (w / 3)) * w / 2); c = x + w // 2; mask[max(0, BANK - h - i), max(0, c - k):c + k + 1] = 1
            elif kind == 2: mask[BANK - h - 26:BANK - h, x + w // 3:x + w // 3 + max(6, w // 7)] = 1  # a chimney
            for _ in range(int(w * h / 1900 * (0.7 + layer * 0.5))):
                wx, wy = x + dice.randint(4, max(5, w - 4)), BANK - dice.randint(12, max(13, h - 6))
                if wx >= W: continue
                c = lin(('#ffb95e', '#ffd08a', '#ff9a44', '#cfe4ff')[dice.randint(4)]) * dice.uniform(0.4, 1.4) * (0.35 + 0.45 * layer)
                lights[wy - 2:wy + 3, wx - 1:wx + 2] += c * 5
            x += w + dice.randint(0, 10)
        mask = gaussian_filter(mask, 2.2 - layer * 0.3)[..., None]
        shade = haze * (1 - near) + lin('#0a1117') * near
        fade = (1 - 0.55 * (np.arange(BANK)[:, None, None] / BANK) ** 6)  # they stand in the fog
        sky = sky * (1 - mask) + shade * mask * fade + haze * mask * (1 - fade)
    for _ in range(30):  # and lamps along the bank
        x = dice.randint(10, W - 10); c = lin('#ffb44e') * dice.uniform(0.7, 1.6); lights[BANK - 16:BANK - 9, x - 3:x + 4] += c * 5
    # Out of focus: each light is a disc.
    r = 7; dy, dx = np.mgrid[-r - 1:r + 2, -r - 1:r + 2]; disc = np.clip(r + 0.5 - np.hypot(dx, dy), 0, 1); disc /= disc.sum()
    from scipy.signal import fftconvolve
    blurred = np.stack([fftconvolve(np.pad(lights[..., i], ((20, 20), (40, 40)), 'wrap'), disc, 'same')[20:-20, 40:-40] for i in range(3)], -1)
    glow = np.stack([gaussian_filter(lights[..., i], 34, mode=('nearest', 'wrap')) for i in range(3)], -1)
    top = sky + np.maximum(blurred, 0) * 1.0 + glow * 2.4
    # The water: all of it again, upside down and dragged out.
    n = H - BANK; src = top[::-1][np.minimum((np.arange(n) * 1.15).astype(int), BANK - 1)]
    src = gaussian_filter1d(src, 24, axis=0, mode='nearest'); src = gaussian_filter1d(src, 5, axis=1, mode='wrap')
    t = np.arange(n)[:, None, None] / n
    water = src * (0.80 - 0.45 * t) + lin('#0d1b22') * t * 0.5
    wave = gaussian_filter(dice.normal(size=(n, W)), (1.6, 26), mode='wrap'); wave /= wave.std(); water *= (1 + 0.16 * wave * (0.3 + t[..., 0]))[..., None]
    whole = np.concatenate([top, water]); rows = np.exp(-((np.arange(H) - BANK) / 46.0) ** 2)[:, None, None]
    whole = whole * (1 - 0.65 * rows) + haze * 1.15 * 0.65 * rows
    whole = np.clip(whole, 0, None); whole = whole / (1 + whole.max(-1, keepdims=True) * 0.25)
    out = np.where(whole < 0.0031308, whole * 12.92, 1.055 * np.maximum(whole, 1e-9) ** (1 / 2.4) - 0.055)
    save('Far', out + dice.uniform(-0.5, 0.5, out.shape) / 255)


def fog(n=512):
    def clouds(slope, stretch, seed):
        r = np.random.RandomState(seed); fy, fx = np.fft.fftfreq(n)[:, None] * n, np.fft.fftfreq(n)[None] * n
        f = np.hypot(fy, fx * stretch); f[0, 0] = 1e9; a = np.fft.ifft2(np.fft.fft2(r.normal(size=(n, n))) / f ** slope).real
        return a.argsort(axis=None).argsort().reshape(n, n) / (n * n)  # every shade as often as any other
    a, b = clouds(1.9, 1.7, 3), clouds(1.7, 1.4, 5)
    save('Fog', np.stack([a, b, a * 0], -1))


far(); fog()
