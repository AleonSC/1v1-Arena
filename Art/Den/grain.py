"""Patterns in space, for painting shapes spot by spot: spots, wrinkles, hair, creases. Everything takes many points at once and says 0 to 1."""
import numpy as np
from scipy.spatial import cKDTree

TABLE = np.random.default_rng(11).random((32, 32, 32))
soft = lambda t: t * t * t * (t * (t * 6 - 15) + 10)


def noise(P, size, seed=0):
    """Clouds: a smooth value that goes up and down over about `size`, which may differ along x, y and z."""
    q = P / np.asarray(size, float) + np.array((seed * 7.31, seed * 3.17, seed * 5.71)); i = np.floor(q).astype(int); f = soft(q - i); i &= 31; j = (i + 1) & 31; out = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1): out = out + TABLE[(j if a else i)[:, 0], (j if b else i)[:, 1], (j if c else i)[:, 2]] * (f[:, 0] if a else 1 - f[:, 0]) * (f[:, 1] if b else 1 - f[:, 1]) * (f[:, 2] if c else 1 - f[:, 2])
    return out


def clouds(P, size, times=4, seed=0):
    """The same with finer and finer clouds in it."""
    size = np.asarray(size, float); k = [0.5 ** i for i in range(times)]; return sum(a * noise(P, size * a, seed + i) for i, a in enumerate(k)) / sum(k)


def folds(P, size, seed=0):
    """Sharp ridges between soft hollows."""
    return 1 - np.abs(2 * noise(P, size, seed) - 1)


def cells(P, size, seed=0, loose=0.9):
    """The space divided round spots about `size` apart: (how far the nearest is, how far the next, a number of its own for each cell), distances in sizes."""
    q = P / size; low, high = np.floor(q.min(0)).astype(int) - 2, np.ceil(q.max(0)).astype(int) + 2; rnd = np.random.default_rng(seed)
    G = np.stack(np.meshgrid(*[np.arange(a, b) for a, b in zip(low, high)], indexing='ij'), -1).reshape(-1, 3)
    h = np.sin(G @ np.array([[127.1, 269.5, 113.5], [311.7, 183.3, 271.9], [74.7, 246.1, 124.6]]) + seed * 13.7) * 43758.5453; at = G + 0.5 + (h - np.floor(h) - 0.5) * loose  # the same whichever points are asked for
    own = np.sin(G @ np.array((12.9898, 78.233, 37.719)) + seed) * 24634.6345; own -= np.floor(own); d, i = cKDTree(at).query(q, k=2); return d[:, 0], d[:, 1], own[i[:, 0]]


def crumpled(P, size, seed=0):
    """Paper that was a ball once: soft facets with sharp creases between them, about -1 to 1."""
    a, b = cells(P, size, seed)[0], cells(P, size * 0.8, seed + 5)[0]; return np.clip((a * a - b * b) * 1.6, -1.5, 1.5)


def combed(P, crown, up, wide, long, seed=0, wave=0.0):
    """Hair that lies from the crown down all round: (how high each hair stands, a shade for each). wide, long: a lock's size. wave: how far it wanders off to the side."""
    q = P - np.asarray(crown, float); up = np.asarray(up, float) / np.linalg.norm(up); side = np.cross(up, (0, 1, 0.01)); side /= np.linalg.norm(side); front = np.cross(up, side)
    x, y, z = q @ side, q @ front, q @ up; r = np.maximum(np.hypot(x, y), 1e-5); turn = np.arctan2(x, y) / (2 * np.pi) % 1; s = np.hypot(r, z); s = s * np.arccos(np.clip(z / s, -1, 1))  # along it, from the crown
    turn = turn + wave * 0.03 * (noise(P, 0.045, seed + 3) - 0.5) / (2 * np.pi * np.maximum(r, 0.02)); rnd = np.random.default_rng(seed); T = rnd.random((4096, 64)); high = shade = 0; level = np.log2(np.maximum(2 * np.pi * r / wide, 8)); low = np.floor(level)
    for l, w in ((low, 1 - (level - low)), (low + 1, level - low)):  # as many hairs as fit, twice as many further out
        n = 2 ** l; u = turn * n; i = np.floor(u); f = u - i; row = (i % n + l * 911).astype(int) % 4096; v = s / long + T[row, 5] * 9; j = np.floor(v).astype(int); g = soft(v - j)
        h = T[row, j % 64] * (1 - g) + T[row, (j + 1) % 64] * g; ridge = np.sqrt(np.maximum(0, 1 - (2 * f - 1) ** 2)); high = high + w * ridge * (0.45 + 0.55 * h); shade = shade + w * h
    return high, shade
