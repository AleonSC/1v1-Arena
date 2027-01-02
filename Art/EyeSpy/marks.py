"""Resources/EyeSpy/Marks.png: what is printed over the picture, white so that the game can colour it. 4 x 3 of them, 256 each.
card, its line, stamp, blot / ring, white behind it, dashes, dot / its line, tick"""
import os
import numpy as np
from PIL import Image

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'Resources', 'EyeSpy', 'Marks.png')
S, MORE = 256, 3
dice = np.random.default_rng(11)
axis = (np.arange(S * MORE) + 0.5) / (S * MORE) * 2 - 1
X, Y = np.meshgrid(axis, -axis)  # y is up
R, A = np.hypot(X, Y), np.arctan2(Y, X)


def noise(cells, seed):
    """Smooth, -1 to 1."""
    g = np.random.default_rng(seed).uniform(-1, 1, (cells + 2, cells + 2)); p = (axis + 1) / 2 * cells; i = p.astype(int); f = p - i; f = f * f * (3 - 2 * f)
    a = g[np.ix_(i, i)] * (1 - f) + g[np.ix_(i, i + 1)] * f; b = g[np.ix_(i + 1, i)] * (1 - f) + g[np.ix_(i + 1, i + 1)] * f
    return a * (1 - f[:, None]) + b * f[:, None]


ROUGH = noise(40, 1) * 0.010 + noise(14, 2) * 0.012  # an edge from a cheap press
WORN = np.clip(1.25 - np.clip(noise(70, 3) * noise(9, 4) * 3.2 - 0.35, 0, 1) * 1.6, 0, 1)


def ink(d, worn=False, rough=1.0):
    """Inside where d is below zero."""
    a = np.clip(0.5 - (d + ROUGH * rough) * S * MORE / 2, 0, 1)
    return a * WORN if worn else a


def box(w, h, r): q, k = np.abs(X) - w + r, np.abs(Y) - h + r; return np.hypot(np.maximum(q, 0), np.maximum(k, 0)) + np.minimum(np.maximum(q, k), 0) - r
def line(a, b, r): p, q = np.array(a), np.array(b); d = q - p; t = np.clip(((X - p[0]) * d[0] + (Y - p[1]) * d[1]) / (d @ d), 0, 1); return np.hypot(X - p[0] - d[0] * t, Y - p[1] - d[1] * t) - r


def blot():
    a = A * 1.0; edge = 0.52 + 0.05 * np.sin(3 * a + 1) + 0.05 * np.sin(5 * a + 2.2)
    d = R - edge
    for i in range(15):  # drops that flew off, on a thread
        w, far, r = dice.uniform(0, 2 * np.pi), dice.uniform(0.62, 0.9), dice.uniform(0.02, 0.075)
        at = np.cos(w) * far, np.sin(w) * far
        d = np.minimum(d, np.hypot(X - at[0], Y - at[1]) - r)
        if i % 2 == 0: d = np.minimum(d, line((np.cos(w) * 0.4, np.sin(w) * 0.4), (np.cos(w) * far * 0.93, np.sin(w) * far * 0.93), 0.05 * (1.25 - (R / far))))
    return d


card, tick = box(0.94, 0.94, 0.13), np.minimum(line((-0.36, 0.02), (-0.10, -0.28), 0.115), line((-0.10, -0.28), (0.42, 0.34), 0.115))
handle = line((0.54, -0.54), (0.79, -0.79), 0.10)
ring = np.minimum(np.abs(R - 0.66) - 0.085, handle)
dashes = np.maximum(np.abs(R - 0.93) - 0.022, np.abs(((A / (2 * np.pi) * 36) % 1) - 0.5) - 0.30)
stamp = np.minimum(np.abs(R - 0.80) - 0.085, tick)
cells = [ink(card), ink(np.abs(card + 0.02) - 0.020), ink(stamp, True, 1.8), ink(blot()),
         ink(ring, rough=0.5), ink(np.minimum(np.abs(R - 0.66) - 0.15, handle - 0.065), rough=0.5), ink(dashes), ink(R - 0.74),
         ink(np.abs(R - 0.74) - 0.09), ink(tick)]
out = np.zeros((3 * S, 4 * S, 4), 'u1'); out[..., :3] = 255
for i, c in enumerate(cells):
    c = c.reshape(S, MORE, S, MORE).mean((1, 3)); y, x = i // 4 * S, i % 4 * S
    c[[0, -1]] = 0; c[:, [0, -1]] = 0
    out[y:y + S, x:x + S, 3] = np.round(c * 255)
Image.fromarray(out).save(OUT, optimize=True); print('Marks.png', os.path.getsize(OUT) // 1024, 'KB')
