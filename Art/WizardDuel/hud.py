"""
What lies over the picture in Wizard Duel: a gold frame, the glass in it, and the ring of signs round the crosshair.
  python3 hud.py        (numpy, Pillow) writes Assets/Resources/WizardDuel/Icon_{Frame,Gem,Orb,Reticle}.png
The signs are those of WizardSign.cginc.
"""
import os
import re
import numpy as np
from PIL import Image

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources")
BIG = 3                                          # drawn this much bigger, then made smaller


def grid(size):
    a = (np.arange(size * BIG) + 0.5) / (size * BIG) * 2 - 1
    x, y = np.meshgrid(a, -a)
    return x, y, np.hypot(x, y)


def save(name, size, rgb, a):
    c = np.dstack([np.broadcast_to(np.asarray(v, float), a.shape) for v in rgb] + [a]).clip(0, 1)
    c[..., :3] *= c[..., 3:]                     # or the edges go dark when it's made smaller
    c = c.reshape(size, BIG, size, BIG, 4).mean((1, 3))
    c[..., :3] /= np.maximum(c[..., 3:], 1e-4)
    Image.fromarray((c * 255 + 0.5).astype(np.uint8), "RGBA").save(os.path.join(ROOT, "WizardDuel", "Icon_" + name + ".png"), optimize=True)


def step(a, b, x):
    t = ((x - a) / (b - a)).clip(0, 1)
    return t * t * (3 - 2 * t)


def table():
    text = open(os.path.join(ROOT, "WizardSign.cginc")).read()
    def numbers(name, k): return np.array([[float(v) for v in m.split(",")] for m in re.findall(r"float%d\(([^)]*)\)" % k, text.split(name)[1].split("};")[0])])
    return numbers("SignStrokes[64]", 4).reshape(16, 4, 4), numbers("SignRings[16]", 2)


def sign(x, y, k, strokes, rings):
    """How far each place is from the sign."""
    d = np.full(x.shape, 9.0)
    for ax, ay, bx, by in strokes[k]:
        ex, ey = bx - ax, by - ay
        t = (((x - ax) * ex + (y - ay) * ey) / max(ex * ex + ey * ey, 1e-6)).clip(0, 1)
        d = np.minimum(d, np.hypot(x - ax - ex * t, y - ay - ey * t))
    if rings[k][1] > 0:
        d = np.minimum(d, np.abs(np.hypot(x, y - rings[k][0]) - rings[k][1]))
    return d


def round_(x, y, n, far, turn=0.0):
    a = (np.arctan2(x, y) - turn) / (2 * np.pi) * n
    k = np.floor(a + 0.5)
    b = (a - k) / n * 2 * np.pi
    return np.sin(b) * np.hypot(x, y), np.cos(b) * np.hypot(x, y) - far, k.astype(int) % n


def frame():
    x, y, r = grid(256)
    high = np.zeros_like(r)                      # how far it stands out, for the light on it
    for at, wide, much in ((0.925, 0.035, 1.0), (0.80, 0.028, 0.8)):
        high = np.maximum(high, much * np.sqrt((1 - ((r - at) / wide) ** 2).clip(0, 1)))
    band = (r > 0.80) & (r < 0.925)
    qx, qy, k = round_(x, y, 8, 0.865, np.pi / 8)
    high = np.maximum(high, np.where(band, 0.25, 0))
    high = np.maximum(high, 0.9 * np.sqrt((1 - (np.hypot(qx, qy) / 0.030) ** 2).clip(0, 1)))
    px, py, k = round_(x, y, 4, 0.915)
    point = (1 - (np.abs(px) / 0.085 + np.abs(py) / 0.085)).clip(0, 1)      # a stone on each side
    high = np.maximum(high, (point * 2.2).clip(0, 1.5))
    gy, gx = np.gradient(high, 2 / (256 * BIG))
    gy = -gy
    n = np.dstack([-gx, -gy, np.full_like(gx, 24.0)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    light = np.array([-0.45, 0.72, 0.53])
    lit = (n @ light).clip(0, 1)
    shine = lit ** 14
    tone = 0.22 + 0.72 * lit
    rgb = [tone * 1.0 + shine * 0.5, tone * 0.76 + shine * 0.45, tone * 0.38 + shine * 0.35]
    dark = np.where(band & (high < 0.3), 0.42, 1.0)
    a = step(0.0, 0.16, high)
    save("Frame", 256, [v * dark for v in rgb], a)


def gem():
    x, y, r = grid(256)
    a = step(0.83, 0.80, r)
    deep = step(0.15, 0.82, r)
    gloss = step(0.62, 0.30, np.hypot(x * 0.8, (y - 0.50) * 1.9)) * 0.16 + step(0.05, 0.0, np.abs(r - 0.72)) * step(0.1, -0.7, y / np.maximum(r, 0.01)) * 0.12
    save("Gem", 256, [0.055 + 0.045 * (1 - deep) + gloss, 0.050 + 0.045 * (1 - deep) + gloss, 0.105 + 0.085 * (1 - deep) + gloss * 1.2], a * 0.93)


def orb():
    x, y, r = grid(256)
    swirl = 0.5 + 0.5 * np.sin(np.arctan2(x, y) * 3 + 9 * r + 1.5 * np.sin(5 * x + 3 * y))
    a = step(0.80, 0.77, r) * (0.16 + 0.60 * step(0.25, 0.80, r) ** 2 + 0.22 * swirl * step(0.0, 0.5, r))
    save("Orb", 256, [1.0, 1.0, 1.0], a)


def reticle():
    strokes, rings = table()
    x, y, r = grid(256)
    def line(at, wide): return step(wide + 0.006, wide - 0.003, np.abs(r - at))
    a = line(0.95, 0.011) + line(0.70, 0.008)
    qx, qy, k = round_(x, y, 12, 0.825)
    for i, which in enumerate((0, 6, 9, 3, 1, 12, 4, 10, 2, 7, 5, 14)):
        here = (k == i) & (np.abs(r - 0.825) < 0.11)
        d = sign(qx / 0.085, qy / 0.085, which, strokes, rings)
        a = np.maximum(a, np.where(here, step(0.17, 0.09, d), 0) * 0.95)
    px, py, k = round_(x, y, 4, 0.60)
    a = np.maximum(a, step(0.0, 0.05, 1 - (np.abs(px) / 0.035 + np.abs(py) / 0.10)))
    save("Reticle", 256, [1.0, 1.0, 1.0], a.clip(0, 1))


if __name__ == "__main__":
    frame(); gem(); orb(); reticle()
