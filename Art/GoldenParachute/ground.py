"""The ground from above: Ground.jpg, 2.4 km of farmland that fits onto itself on every side, and Grass.jpg for close by.

    python3 ground.py        -> Assets/Resources/GoldenParachute/{Ground,Grass}.jpg

The middle of the drop, x = z = 0, is the corner of the picture: a mown meadow. Up is +z, right is +x. The sun is at (-x, -z), as SUN
in Chute.cginc, so shadows go to the upper right.
"""
import os
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, zoom
from scipy.spatial import cKDTree

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'GoldenParachute')
N, TILE = 2048, 2400.0
dice = np.random.default_rng(7)
hexa = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)
ease = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
blur = lambda a, s: gaussian_filter(a, s, mode='wrap')


def noise(cells, octaves=4, seed=0, n=N):
    """Lumps, 0 to 1, that fit onto themselves."""
    d = np.random.default_rng(seed); out = np.zeros((n, n), np.float32); k = 1.0; whole = 0
    for _ in range(octaves):
        g = d.random((cells, cells), np.float32); g = np.pad(g, 3, mode='wrap')
        z = n / cells
        big = zoom(g, z, order=3, mode='nearest', grid_mode=True)[int(3 * z):int(3 * z) + n, int(3 * z):int(3 * z) + n]
        out += big * k; whole += k; k *= 0.5; cells *= 2
        if cells * 3 > n: break
    out /= whole
    return np.clip((out - out.mean()) / (out.std() * 5) + 0.5, 0, 1)


# Row 0 is z = -1200 here; it's turned over at the end.
line = (np.arange(N) + 0.5) / N * TILE
X, Z = np.meshgrid(line, line)
near = lambda x, z: (((X - x + TILE / 2) % TILE) - TILE / 2, ((Z - z + TILE / 2) % TILE) - TILE / 2)


def paint():
    warp = [(noise(8, 3, 100 + i) - 0.5) * 90 for i in range(2)]
    x, z = X + warp[0], Z + warp[1]
    # Farms: each has its own direction and its own long fields. Between them, lanes.
    farms = dice.random((26, 2)) * TILE
    tree = cKDTree(farms, boxsize=TILE)
    far, which = tree.query(np.stack([x % TILE, z % TILE], -1), k=2)
    apart = (farms[which[..., 1]] - farms[which[..., 0]] + TILE / 2) % TILE - TILE / 2
    lane = (far[..., 1] ** 2 - far[..., 0] ** 2) / np.hypot(apart[..., 0], apart[..., 1]) # twice as far as the line between the two
    which = which[..., 0]
    turn = dice.random(len(farms)) * np.pi; wide = dice.uniform(55, 105, len(farms)); long_ = dice.uniform(130, 250, len(farms))
    dx, dz = (x - farms[which, 0] + TILE / 2) % TILE - TILE / 2, (z - farms[which, 1] + TILE / 2) % TILE - TILE / 2
    c, s = np.cos(turn)[which], np.sin(turn)[which]
    u, v = dx * c + dz * s, -dx * s + dz * c
    col = np.floor(u / wide[which]); v2 = v + (col % 2) * long_[which] * 0.5 + 37 * np.sin(col * 5.1 + which)
    row = np.floor(v2 / long_[which])
    fu, fv = u / wide[which] - col, v2 / long_[which] - row
    edge = np.minimum(np.minimum(fu, 1 - fu) * wide[which], np.minimum(fv, 1 - fv) * long_[which])
    key = (col.astype(np.int64) * 73856093) ^ (row.astype(np.int64) * 19349663) ^ (which.astype(np.int64) * 83492791)
    any_ = ((key % 9973 + 9973) % 9973 / 9973.0).astype(np.float32); other = ((key // 7 % 7919 + 7919) % 7919 / 7919.0).astype(np.float32)

    #        meadow     wheat      barley     young corn  rape       ploughed   clover     stubble
    crops = np.stack([hexa(h) for h in ('#7da94a', '#d8b65a', '#c9bf6a', '#5d9440', '#e6cf3a', '#9a6f48', '#5f8f43', '#cfae72', '#8fb653', '#739f45')])
    what = (any_ * len(crops)).astype(int)
    out = crops[what] * (0.92 + 0.16 * other[..., None])
    # Lines, the way it was ploughed; every so often the tracks of the tractor.
    lines = np.sin(u * 2 * np.pi / 7.5) * 0.5 + 0.5
    strong = np.array([0.05, 0.10, 0.10, 0.20, 0.06, 0.20, 0.05, 0.16, 0.10, 0.12])[what]
    out *= (1 - strong * lines)[..., None]
    tracks = np.abs((u / 24.0) % 1 - 0.5) * 24.0
    out *= (1 - 0.16 * ease(2.2, 1.0, tracks) * (strong > 0.07))[..., None]
    lumps = noise(24, 5, 1); fine = noise(160, 3, 2)
    out *= (0.86 + 0.28 * lumps)[..., None] * (0.90 + 0.20 * fine)[..., None]

    # The meadow in the middle: mown, in swaths.
    mx, mz = near(0, 0); r = np.hypot(mx * 0.92, mz) + (lumps - 0.5) * 34
    mown = ease(158, 150, r)
    swath = np.sin((mx * 0.8 + mz * 0.6) * 2 * np.pi / 11) * 0.5 + 0.5
    meadow = (hexa('#a9c257') * (1 - swath[..., None]) + hexa('#8fb04a') * swath[..., None]) * (0.86 + 0.28 * fine[..., None])
    out = out * (1 - mown[..., None]) + meadow * mown[..., None]
    edge = np.where(r < 156, 99, edge); lane = np.where(r < 150, 99, lane)
    ring = ease(4.5, 2, np.abs(r - 157))

    # Hedges and trees along the fields: how high something is, for its shadow.
    high = np.zeros((N, N), np.float32); green = np.zeros((N, N), np.float32)
    hedge = ease(3.4, 1.8, edge) * (noise(60, 3, 3) > 0.40) + ring * (noise(40, 2, 9) > 0.42)
    high = np.maximum(high, np.clip(hedge, 0, 1) * 3)
    # Woods.
    wood = noise(7, 4, 5)
    wood = ease(0.635, 0.65, wood + (fine - 0.5) * 0.05) * ease(150, 190, r)
    spots = dice.random((26000, 2)) * TILE
    d, _ = cKDTree(spots, boxsize=TILE).query(np.stack([X % TILE, Z % TILE], -1))
    crown = np.sqrt(np.clip(1 - (d / 8.2) ** 2, 0, 1))
    high = np.maximum(high, wood * (5 + 7 * crown))
    # Lone trees, most of them near a hedge.
    alone = dice.random((9000, 2)) * TILE; ix = (alone / TILE * N).astype(int) % N
    good = (edge[ix[:, 1], ix[:, 0]] < 5) & (np.hypot(*[a[ix[:, 1], ix[:, 0]] for a in near(0, 0)]) > 120); alone = alone[good][:1500]
    d, _ = cKDTree(alone, boxsize=TILE).query(np.stack([X % TILE, Z % TILE], -1))
    high = np.maximum(high, np.sqrt(np.clip(1 - (d / 6.0) ** 2, 0, 1)) * 10)

    # A river: down the picture, and out where it came in.
    way = 620 + 210 * np.sin(Z * 2 * np.pi / TILE + 0.6) + 85 * np.sin(Z * 4 * np.pi / TILE + 2) + 30 * np.sin(Z * 10 * np.pi / TILE)
    slope = np.gradient(way[:, 0], TILE / N)[:, None]
    off = np.abs((X - way + TILE / 2) % TILE - TILE / 2) / np.sqrt(1 + slope ** 2)
    size = 17 + 7 * np.sin(Z * 6 * np.pi / TILE)
    # Lanes between the farms, and a road straight across with a bridge.
    road = np.abs((Z - (1510 + 90 * np.sin(X * 2 * np.pi / TILE)) + TILE / 2) % TILE - TILE / 2)
    lanes = ease(3.2, 2.2, lane * 0.5); high *= 1 - ease(7, 4, lane * 0.5); high *= 1 - ease(9, 6, road); high *= 1 - ease(size + 3, size, off)

    shade = np.zeros((N, N), np.float32)
    px = TILE / N
    for k in range(1, 9): # what stands k steps toward the sun, and is high enough to reach here
        shade = np.maximum(shade, np.clip((np.roll(high, (k, k), (0, 1)) - high - k * px * 1.0) / 2.0, 0, 1))
    leaf = np.stack([hexa('#3f6f30'), hexa('#5c8a38'), hexa('#2f5d2c')])
    tint = noise(300, 2, 6)[..., None]
    green = leaf[0] * (1 - tint) + leaf[1] * tint
    up = ease(0.6, 2.0, high)[..., None]
    light = np.clip((high - np.roll(high, (1, 1), (0, 1))) / 6, -0.3, 0.45)[..., None]
    out = out * (1 - up) + green * (0.95 + light) * up

    out = out * (1 - lanes[..., None]) + hexa('#d9c7a0') * (0.9 + 0.2 * fine[..., None]) * lanes[..., None]
    bank = ease(size + 5, size + 1, off)[..., None]; out = out * (1 - bank) + hexa('#cdb98a') * bank
    wet = ease(size + 1.5, size, off)[..., None]; deep = ease(size, size - 12, off)[..., None]
    out = out * (1 - wet) + (hexa('#5fa9b4') * (1 - deep) + hexa('#2f7f9c') * deep) * (0.94 + 0.12 * lumps[..., None]) * wet
    # A pond or two.
    for px_, pz, pr in ((1500, 420, 46), (1980, 2050, 60), (240, 1330, 38)):
        a, b = near(px_, pz); q = np.hypot(a, b * 1.35) + (lumps - 0.5) * 50
        out = out * (1 - ease(pr + 5, pr, q)[..., None]) + hexa('#cdb98a') * ease(pr + 5, pr, q)[..., None]
        out = out * (1 - ease(pr, pr - 3, q)[..., None]) + hexa('#3c8aa3') * ease(pr, pr - 3, q)[..., None]; high *= 1 - ease(pr + 6, pr, q); shade *= 1 - ease(pr + 4, pr, q)
    paved = ease(5.2, 4.2, road)[..., None]; out = out * (1 - paved) + hexa('#8b8a88') * paved
    dash = (ease(0.9, 0.5, road) * ((X / 9) % 1 < 0.5))[..., None]; out = out * (1 - dash) + hexa('#f2efe2') * dash
    out *= (1 - shade * (1 - 0.6 * wet[..., 0]) * 0.52)[..., None]

    # Villages: roofs with a bright and a dark side, their shadows and a church.
    roofs = [hexa(h) for h in ('#b5523c', '#c4664a', '#a8483a', '#7d6f68', '#8d5a48', '#c9785a')]
    houses = []
    for vx, vz, count, spread in ((1220, 1560, 70, 105), (330, 1640, 40, 70), (1830, 1120, 46, 80), (980, 620, 26, 55), (2040, 420, 34, 65), (1420, 2140, 20, 50), (330, 700, 12, 40), (1750, 1700, 10, 40)):
        n = 0
        while n < count:
            a = dice.uniform(0, 2 * np.pi); q = spread * np.sqrt(dice.random()); hx, hz = (vx + np.cos(a) * q * 1.4) % TILE, (vz + np.sin(a) * q) % TILE
            i, j = int(hz / TILE * N) % N, int(hx / TILE * N) % N
            n += 0.25
            if road[i, j] < 13 or off[i, j] < size[i, j] + 12 or any(np.hypot(hx - o[0], hz - o[1]) < 17 for o in houses): continue
            houses.append((hx, hz, dice.choice([0.1, 0.1 + np.pi / 2, 0.4, -0.3]), dice.uniform(4.5, 7), dice.uniform(6, 11), roofs[dice.integers(len(roofs))])); n += 0.75
    def patch(hx, hz, reach):
        j, i = int(hx / TILE * N), int(hz / TILE * N); k = int(reach / TILE * N) + 2
        return np.ix_(np.arange(i - k, i + k + 1) % N, np.arange(j - k, j + k + 1) % N)
    for shadow in (True, False):
        for hx, hz, t, a, b, roof in houses:
            at = patch(hx, hz, 22); lx, lz = near(hx + (5 if shadow else 0), hz + (5 if shadow else 0))
            lx, lz = lx[at], lz[at]; p, q = lx * np.cos(t) + lz * np.sin(t), -lx * np.sin(t) + lz * np.cos(t)
            m = (ease(a + 0.7, a - 0.4, np.abs(p)) * ease(b + 0.7, b - 0.4, np.abs(q)))[..., None]
            if shadow: out[at] *= 1 - 0.5 * m; continue
            sunny = np.where(p * np.sign(np.cos(t) + np.sin(t)) < 0, 1.16, 0.74)[..., None]
            out[at] = out[at] * (1 - m) + roof * sunny * m
    grey = blur(out.mean(-1), 60)[..., None]
    out *= (0.52 / np.maximum(grey, 0.2)) ** 0.25 # no dark corner that gives the pattern away
    return np.clip(out, 0, 1)


def grass():
    """Blades and tufts from above, round mid grey."""
    n = 512
    a = noise(40, 4, 21, n); b = noise(12, 3, 22, n); h = a * 0.7 + b * 0.3
    light = np.clip(h - np.roll(h, (2, 2), (0, 1)), -0.2, 0.2) * 1.6
    v = 0.5 + (a - 0.5) * 0.35 + (b - 0.5) * 0.3 + light
    c = np.stack([v * 1.0, v * 1.02, v * 0.94], -1)
    return np.clip(c / c.mean() * 0.5, 0, 1)


def save(name, a, q):
    Image.fromarray((a[::-1] * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name + '.jpg'), quality=q, subsampling=0)


save('Ground', paint(), 88)
save('Grass', grass(), 90)
