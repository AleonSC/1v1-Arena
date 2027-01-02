"""How high the packed rubbish of the pit is, before anything is stuck into it. Metres in the game's axes: x right, z towards the
incinerator. pit.py makes the model out of it; where the loose heaps go comes from the rules (Sim/Pit.cs)."""
import os, re
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
PIT = os.path.join(HERE, '..', '..', 'Assets', 'Scripts', 'Scenarios', 'DumpsterDive', 'Sim', 'Pit.cs')
HALF_X, HALF_Z, CORNER, WALL = 21.0, 16.0, 6.0, 7.0


def drifts():
    n = r'\s*(-?[\d.]+)f?\s*'
    return [tuple(float(v) for v in m) for m in re.findall(rf'new Drift\({n},{n},{n},{n}\)', open(PIT).read())]


def smooth(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def _hash(i, j, s):
    n = np.sin(i * 127.1 + j * 311.7 + s * 74.7) * 43758.5453
    return n - np.floor(n)


def wavy(x, z, size, s=0):
    """Smooth noise from -1 to 1."""
    x, z = np.asarray(x, float) / size, np.asarray(z, float) / size
    i, j = np.floor(x), np.floor(z)
    u, v = x - i, z - j
    u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v)
    a = _hash(i, j, s) * (1 - u) + _hash(i + 1, j, s) * u
    b = _hash(i, j + 1, s) * (1 - u) + _hash(i + 1, j + 1, s) * u
    return (a * (1 - v) + b * v) * 2 - 1


def inside(x, z):
    """How far inside the walls."""
    qx, qz = np.abs(x) - (HALF_X - CORNER), np.abs(z) - (HALF_Z - CORNER)
    return np.where((qx > 0) & (qz > 0), CORNER - np.hypot(np.maximum(qx, 0), np.maximum(qz, 0)), CORNER - np.maximum(qx, qz))


# Lumps: x (both sides), z, height, radius.
LUMPS = [(7.6, 3.6, 1.7, 2.7), (13.6, -7.0, 2.3, 3.2), (19.3, 3.0, 2.3, 3.0), (11.4, 11.6, 1.3, 2.4), (5.4, -14.6, 1.7, 2.6), (15.2, 5.6, 0.9, 2.0), (19.2, -8.0, 1.9, 2.6), (18.6, 13.0, 2.6, 3.4), (18.2, -13.4, 2.4, 3.2)]


def raw(x, z):
    x, z = np.asarray(x, float), np.asarray(z, float)
    h = 0.32 + 0.16 * wavy(x, z, 3.1, 1) + 0.07 * wavy(x, z, 1.2, 2)
    # The mountain in the middle: a steep top with a hollow in it, and a wide skirt.
    d = np.hypot(x * 0.94, (z + 3.9) * 1.06) * (1 + 0.07 * wavy(x, z, 4.0, 3))
    h = h + 2.7 * (1 - smooth(4.6, 10.4, d)) + 3.5 * (1 - smooth(1.7, 5.4, d))
    for lx, lz, up, r in LUMPS:
        for s in (-1, 1):
            q = np.hypot(x - lx * s, z - lz) * (1 + 0.12 * wavy(x, z, 1.7, 5 + s))
            h = h + up * (1 - smooth(0.15 * r, r, q))
    # It is banked up along the walls.
    h = h + (1.0 + 0.5 * wavy(x, z, 2.6, 9)) * (1 - smooth(0.2, 2.6, inside(x, z)))
    return h + 0.10 * wavy(x, z, 0.62, 11) + 0.05 * wavy(x, z, 0.31, 12)


_sites = None


def height(x, z):
    global _sites
    x, z = np.asarray(x, float), np.asarray(z, float)
    if _sites is None:
        _sites = [(X, Z, R, float(raw(np.array(X), np.array(Z)))) for X, Z, R, _ in drifts()]
    h = raw(x, z)
    # The loose heaps lie in hollows with a level floor.
    for X, Z, R, floor in _sites:
        q = np.hypot(x - X, z - Z)
        k = 1 - smooth(R * 0.85, R * 1.55, q)
        bowl = floor - 0.12 + 0.30 * smooth(0.3 * R, R * 1.25, q) + 0.05 * wavy(x, z, 0.62, 11)
        h = h * (1 - k) + bowl * k
    # Where they come down it is even, and so is the concrete in front of the incinerator.
    for s in (-1, 1):
        k = 1 - smooth(1.4, 3.2, np.hypot(x - 12.4 * s, z - 3.2))
        h = h * (1 - k) + (0.42 + 0.08 * wavy(x, z, 0.9, 13)) * k
    k = (1 - smooth(4.0, 6.2, np.abs(x))) * smooth(9.6, 11.4, z)
    return np.maximum(h * (1 - k), 0.0)


def save(path, up, x0, z0, cell):
    """up[j][i]: metres at (x0 + i cell, z0 + j cell)."""
    nz, nx = up.shape
    with open(path, 'wb') as f:
        f.write(np.array([nx, nz], '<i4').tobytes() + np.array([x0, z0, cell], '<f4').tobytes() + np.round(np.clip(up, -30, 30) * 1000).astype('<i2').tobytes())


if __name__ == '__main__':  # a first Ground.bytes with nothing stuck in it
    import sys
    c = 0.25
    xs, zs = np.arange(-22, 22.01, c), np.arange(-17, 17.01, c)
    X, Z = np.meshgrid(xs, zs)
    h = height(X, Z)
    save(sys.argv[1], h, xs[0], zs[0], c)
    print(h.shape, h.min(), h.max())
    from PIL import Image
    g = np.hypot(*np.gradient(h, c))
    Image.fromarray(np.uint8(np.clip(np.stack([h / 7, g / 2, h * 0], -1), 0, 1)[::-1] * 255)).resize((177 * 5, 137 * 5)).save(sys.argv[2])
