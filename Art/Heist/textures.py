"""Paints the tiling textures: colour round mid grey with the smoothness in alpha, and a normal map for each."""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(os.path.dirname(os.path.dirname(HERE)), 'Assets', 'Resources', 'Heist')
N = 1024
rng = np.random.default_rng(7)
Y, X = np.mgrid[0:N, 0:N] / N


def noise(freq, octaves=5, keep=0.5, stretch=(1, 1), seed=0):
    """Smooth noise that tiles, 0 to 1."""
    r = np.random.default_rng(seed)
    total, amp, out = 0, 1, np.zeros((N, N))
    for o in range(octaves):
        fy, fx = max(1, int(freq * stretch[0] * 2 ** o)), max(1, int(freq * stretch[1] * 2 ** o))
        if max(fy, fx) > N // 2:
            break
        g = r.random((fy, fx))
        y, x = Y * fy, X * fx
        yi, xi = y.astype(int), x.astype(int)
        u, v = y - yi, x - xi
        u, v = u * u * u * (u * (u * 6 - 15) + 10), v * v * v * (v * (v * 6 - 15) + 10)
        a, b = g[yi % fy, xi % fx], g[yi % fy, (xi + 1) % fx]
        c, d = g[(yi + 1) % fy, xi % fx], g[(yi + 1) % fy, (xi + 1) % fx]
        out += amp * ((a * (1 - v) + b * v) * (1 - u) + (c * (1 - v) + d * v) * u)
        total += amp
        amp *= keep
    return out / total


def norm(a):
    return (a - a.min()) / (a.max() - a.min())


def warp(a, dx, dy, k):
    yy, xx = np.mgrid[0:N, 0:N]
    return ndimage.map_coordinates(a, [(yy + dy * k) % N, (xx + dx * k) % N], order=1, mode='wrap')


def bumps(name, height, strength):
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength * N / 256
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength * N / 256
    n = np.dstack([-gx, gy, np.ones_like(gx)])  # rows run down, v runs up
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    n = n.reshape(N // 2, 2, N // 2, 2, 3).mean((1, 3))  # half the size is plenty
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * 0.5 + 0.5) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name + 'Bumps.png'), optimize=True)


def save(name, col, smooth, height=None, strength=4.0, size=N):
    if col.ndim == 2:
        col = np.dstack([col] * 3)
    smooth = np.broadcast_to(smooth, (N, N))
    # Round mid grey: the vertex colour decides what colour the thing is.
    col = col / col.mean(axis=(0, 1), keepdims=True) * np.array([0.5, 0.5, 0.5]) if name not in ('Art', 'Signs') else col
    a = (np.clip(np.dstack([col, smooth]), 0, 1) * 255 + 0.5).astype(np.uint8)
    Image.fromarray(a).resize((size, size), Image.LANCZOS).save(os.path.join(OUT, name + '.png'), optimize=True)
    if height is not None:
        bumps(name, height, strength)


def marble():
    w1, w2 = noise(3, 5, seed=1) - 0.5, noise(3, 5, seed=2) - 0.5
    vein = np.zeros((N, N))
    for s, f, thin in ((3, 2, 0.045), (4, 3, 0.028), (5, 5, 0.02)):
        v = np.abs(warp(noise(f, 4, 0.55, seed=s), w1, w2, 420) - 0.5)
        vein = np.maximum(vein, np.exp(-(v / thin) ** 2) * (0.25 + 0.75 * noise(3, 3, seed=s + 20)) * (1 if f < 4 else 0.55))
    cloud = warp(noise(4, 5, seed=9), w1, w2, 200)
    c = 0.52 + 0.08 * (cloud - 0.5)
    col = np.dstack([c, c, c * 1.005]) * (1 - 0.42 * vein[..., None] * np.array([0.92, 0.96, 1.0]))
    return col, vein, cloud


def make_marble():
    col, vein, cloud = marble()
    save('Marble', col, 0.92 - 0.1 * vein, vein * 0.15 + noise(8, 3, seed=33) * 0.1, 0.6)


def make_tiles():
    """Polished squares, half of them darker, with thin joints: four by four to a repeat."""
    col, vein, cloud = marble()
    k = 4
    tx, ty = (X * k).astype(int), (Y * k).astype(int)
    fx, fy = X * k % 1, Y * k % 1
    edge = np.minimum(np.minimum(fx, 1 - fx), np.minimum(fy, 1 - fy))
    joint = np.clip(1 - edge / 0.008, 0, 1)
    dark = (tx + ty) % 2
    shift = np.random.default_rng(3).integers(0, N, (k, k, 2))
    yy, xx = np.mgrid[0:N, 0:N]
    c = col[(yy + shift[ty, tx, 0]) % N, (xx + shift[ty, tx, 1]) % N]
    var = np.random.default_rng(4).random((k, k))[ty, tx] * 0.06
    c = c * np.where(dark, 0.36, 1.06)[..., None] * (1 + var)[..., None]
    c = c * (1 - 0.6 * joint[..., None])
    save('Tiles', c, np.where(joint > 0.2, 0.3, 0.9), -joint * 0.4 + noise(6, 2, seed=5) * 0.12, 1.0)


def make_stone():
    a, b = noise(6, 6, 0.6, seed=11), noise(40, 4, seed=12)
    pits = np.clip((noise(60, 3, seed=13) - 0.66) * 6, 0, 1)
    c = 0.34 + 0.34 * a + 0.14 * (b - 0.5) - 0.2 * pits
    save('Stone', np.dstack([c, c * 0.985, c * 0.96]), 0.25 + 0.2 * (b - 0.5), a * 0.6 + b * 0.3 - pits * 0.5, 2.2)


def make_plaster():
    a, b = noise(4, 5, seed=21), noise(90, 3, 0.6, seed=22)
    c = 0.5 + 0.05 * (a - 0.5) + 0.05 * (b - 0.5)
    save('Plaster', c, 0.2 + 0.12 * (a - 0.5), b * 0.4 + a * 0.4, 0.8, 512)


def grain(seed, lines=26):
    w = noise(4, 3, stretch=(0.5, 2), seed=seed) - 0.5
    fine = noise(3, 5, 0.7, stretch=(1, 40), seed=seed + 1)
    ring = 0.5 + 0.5 * np.sin((X * lines + w * 9) * 2 * np.pi)
    return fine, ring


def make_wood():
    fine, ring = grain(31, 14)
    c = 0.5 + 0.22 * (fine - 0.5) + 0.12 * (ring - 0.5)
    save('Wood', np.dstack([c * 1.05, c * 0.97, c * 0.88]), 0.5 + 0.2 * (fine - 0.5), fine * 0.5 + ring * 0.2, 1.2)


def make_parquet():
    """Herringbone."""
    fine, ring = grain(41, 9)
    n = 12  # blocks are 1/12 wide and 4/12 long
    gx, gy = X * n, Y * n
    ix, iy = np.floor(gx).astype(int), np.floor(gy).astype(int)
    d = (ix - iy) % 8
    across = d < 4  # in a block lying along x
    along = np.where(across, (gx - ix) + d, (gy - iy) + (7 - d))
    side = np.where(across, gy - iy, gx - ix)
    bid = np.where(across, (ix - d) * 31 + iy * 57, ix * 131 + (iy - (7 - d)) * 17 + 5) % 97
    edge = np.minimum(np.minimum(along, 4 - along), np.minimum(side, 1 - side))
    joint = np.clip(1 - edge / 0.05, 0, 1)
    r = np.random.default_rng(8)
    tone, ox = r.random(97) * 0.34 + 0.83, r.integers(0, N, 97)
    yy, xx = (along / 4 * 400).astype(int), (side * 90).astype(int)
    f = fine[(yy + ox[bid]) % N, (xx + ox[bid] * 3) % N]; q = ring[(yy + ox[bid]) % N, (xx + ox[bid] * 3) % N]
    c = (0.5 + 0.24 * (f - 0.5) + 0.12 * (q - 0.5)) * tone[bid] * (1 - 0.6 * joint)
    save('Parquet', np.dstack([c * 1.08, c * 0.96, c * 0.84]), np.clip(0.68 + 0.12 * (f - 0.5) - 0.4 * joint, 0, 1), f * 0.25 - joint * 0.6, 1.2)


def make_concrete():
    a, b, d = noise(3, 6, 0.6, seed=51), noise(70, 3, seed=52), noise(5, 5, seed=53)
    stain = np.clip((d - 0.52) * 5, 0, 1)
    c = 0.5 + 0.25 * (a - 0.5) + 0.12 * (b - 0.5) - 0.12 * stain
    crack = np.exp(-(np.abs(warp(noise(3, 4, seed=54), a - 0.5, d - 0.5, 300) - 0.5) / 0.004) ** 2) * (noise(3, 2, seed=55) > 0.55)
    save('Concrete', np.dstack([c, c, c * 0.98]) * (1 - 0.5 * crack[..., None]), np.clip(0.28 + 0.35 * stain + 0.1 * (b - 0.5), 0, 1), b * 0.3 + a * 0.3 - crack * 0.6, 1.4)


def make_fabric():
    k = 64
    weave = 0.5 + 0.25 * np.sin(X * k * 2 * np.pi) * np.where(((Y * k).astype(int)) % 2, 1, -1) + 0.25 * np.sin(Y * k * 2 * np.pi)
    a = noise(5, 5, seed=61)
    c = 0.42 + 0.16 * weave + 0.12 * (a - 0.5)
    save('Fabric', c, 0.08 + 0.06 * weave, weave * 0.5 + a * 0.3, 1.6, 512)


def make_leather():
    pts = np.random.default_rng(9).random((900, 2)) * N
    from scipy.spatial import cKDTree
    tiled = np.concatenate([pts + np.array([dx, dy]) * N for dx in (-1, 0, 1) for dy in (-1, 0, 1)])
    dist, _ = cKDTree(tiled).query(np.stack(np.mgrid[0:N, 0:N], -1).reshape(-1, 2), k=2)
    cell = np.clip((dist[:, 1] - dist[:, 0]) / 9, 0, 1).reshape(N, N)
    a = noise(5, 5, seed=71)
    c = 0.42 + 0.1 * cell + 0.1 * (a - 0.5)
    save('Leather', c, 0.4 + 0.15 * cell, np.sqrt(cell) * 0.5 + a * 0.2, 1.0, 512)


def make_metal():
    s = noise(2, 6, 0.75, stretch=(150, 1), seed=81)
    a, b = noise(4, 5, seed=82), noise(16, 5, seed=83)
    scratch = np.clip((s - 0.62) * 5, 0, 1)
    c = 0.5 + 0.12 * (s - 0.5) + 0.08 * (a - 0.5)
    save('Metal', c, np.clip(0.78 + 0.18 * (b - 0.5) - 0.12 * scratch, 0, 1), s * 0.12 + a * 0.12, 0.5)


def make_smooth():
    a, b = noise(5, 5, seed=91), noise(60, 2, seed=92)
    save('Smooth', 0.5 + 0.03 * (a - 0.5), 0.75 + 0.1 * (a - 0.5), b * 0.1 + a * 0.1, 0.3, 256)


# ---------------------------------------------------------------- pictures and signs

def sky(w, h, top, low):
    t = np.linspace(0, 1, h)[:, None, None]
    return np.array(top) * (1 - t) + np.array(low) * t + np.zeros((h, w, 3))


def brushed(a, seed, k=6):
    """Dabs of paint: moves each spot's colour along strokes that follow the shapes in the picture."""
    h, w = a.shape[:2]
    r = np.random.default_rng(seed)
    img = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2))
    src = np.asarray(img) / 255
    grey = ndimage.gaussian_filter(src.mean(2), 5)
    gy, gx = np.gradient(grey)
    out = img.copy()
    d = ImageDraw.Draw(out)
    for size, count in ((k * 2.2, w * h // 160), (k, w * h // 45)):
        ys, xs = r.integers(0, h, count), r.integers(0, w, count)
        for x, y in zip(xs, ys):
            ang = np.arctan2(gx[y, x], -gy[y, x]) + r.normal(0, 0.35)
            L = size * r.uniform(0.8, 2.4)
            c = src[y, x] * r.uniform(0.86, 1.16) + r.normal(0, 0.018, 3)
            dx, dy = np.cos(ang) * L, np.sin(ang) * L
            d.line((x - dx, y - dy, x + dx, y + dy), fill=tuple((np.clip(c, 0, 1) * 255).astype(int)), width=max(2, int(size * 0.7)))
    return np.asarray(out.filter(ImageFilter.GaussianBlur(0.6))) / 255


def ridge(w, seed, base, high, rough=1.0):
    r = np.random.default_rng(seed)
    x = np.linspace(0, 1, w)
    y = np.zeros(w)
    for o in range(1, 7):
        y += np.sin(x * 2 * np.pi * r.uniform(0.6, 1.4) * 2 ** o * 0.5 + r.uniform(0, 6.3)) * 0.5 ** o * rough
    return base - high * (y * 0.5 + 0.5)


def painting(kind, S=512):
    a = np.zeros((S, S, 3))
    yy, xx = np.mgrid[0:S, 0:S] / S
    if kind == 0:  # harbour at sunset
        a = sky(S, S, (0.13, 0.2, 0.42), (0.98, 0.6, 0.25))
        sun = np.exp(-((xx - 0.6) ** 2 + (yy - 0.52) ** 2) / 0.012)
        a += sun[..., None] * np.array([0.7, 0.5, 0.2])
        sea = yy > 0.6
        a[sea] = (np.array([0.1, 0.2, 0.32]) + (np.exp(-((xx - 0.6) ** 2) / (0.004 + (yy - 0.6) * 0.06)) * (0.5 + 0.5 * np.sin(yy * 160 + np.sin(xx * 40) * 2)))[..., None] * np.array([0.95, 0.5, 0.2]))[sea]
        for cx, s in ((0.28, 1.0), (0.44, 0.55), (0.8, 0.4)):
            hull = (np.abs(xx - cx) < 0.13 * s * (1 - (yy - 0.6) * 4)) & (yy > 0.6) & (yy < 0.6 + 0.045 * s)
            sail = (yy < 0.6) & (yy > 0.6 - 0.34 * s) & (xx > cx - 0.09 * s * (yy - 0.6 + 0.34 * s) / (0.34 * s)) & (xx < cx + 0.02 * s)
            a[hull] = (0.12, 0.07, 0.07); a[sail] = (0.75, 0.45, 0.32)
    elif kind == 1:  # mountains
        a = sky(S, S, (0.35, 0.55, 0.75), (0.95, 0.85, 0.7))
        for i, (b, h, c) in enumerate(((0.62, 0.42, (0.55, 0.62, 0.74)), (0.74, 0.3, (0.32, 0.44, 0.5)), (0.88, 0.22, (0.16, 0.3, 0.22)))):
            line = ridge(S, 5 + i, b, h, 1.2)[None, :]
            m = yy > line
            snow = m & (yy < line + 0.06) & (i == 0)
            a[m] = np.array(c) * (1 + 0.2 * np.sin(xx[m] * 60 + yy[m] * 40))[:, None]
            a[snow] = (0.96, 0.97, 1.0)
        a[yy > 0.9] = (0.24, 0.4, 0.42)
    elif kind == 2:  # portrait, gone dark with age
        a = np.array([0.16, 0.1, 0.06]) * (1.6 - 1.4 * np.hypot(xx - 0.42, yy - 0.4))[..., None]
        body = ((xx - 0.5) / 0.4) ** 2 + ((yy - 1.05) / 0.42) ** 2 < 1
        a[body] = (0.28, 0.05, 0.06)
        for cx in (0.42, 0.58):
            a[((xx - cx) / 0.09) ** 2 + ((yy - 0.69) / 0.06) ** 2 < 1] = (0.9, 0.88, 0.8)
        hair = ((xx - 0.5) / 0.19) ** 2 + ((yy - 0.42) / 0.25) ** 2 < 1
        a[hair] = (0.2, 0.1, 0.05)
        face = ((xx - 0.5) / 0.13) ** 2 + ((yy - 0.44) / 0.18) ** 2 < 1
        a[face] = (np.array([0.86, 0.62, 0.45]) * (1.15 - 1.5 * np.clip(xx - 0.45, 0, 1))[..., None])[face]
        for cx in (0.45, 0.55):
            a[((xx - cx) / 0.022) ** 2 + ((yy - 0.42) / 0.01) ** 2 < 1] = (0.08, 0.05, 0.05)
        a[(np.abs(xx - 0.5) < 0.035) & (np.abs(yy - 0.545) < 0.006)] = (0.55, 0.2, 0.18)
        a[(np.abs(xx - 0.505) < 0.008) & (yy > 0.43) & (yy < 0.5)] = (0.95, 0.75, 0.6)
    elif kind == 3:  # squares, very modern
        a[:] = (0.93, 0.9, 0.82)
        for x0, y0, x1, y1, c in ((0, 0, 0.3, 0.36, (0.85, 0.16, 0.12)), (0.62, 0.55, 1, 1, (0.1, 0.24, 0.6)), (0.3, 0.8, 0.62, 1, (0.96, 0.77, 0.15)), (0.85, 0, 1, 0.22, (0.1, 0.1, 0.12))):
            a[(xx >= x0) & (xx < x1) & (yy >= y0) & (yy < y1)] = c
        for v in (0.3, 0.62, 0.85):
            a[np.abs(xx - v) < 0.012] = 0.06
        for v in (0.22, 0.36, 0.55, 0.8):
            a[np.abs(yy - v) < 0.012] = 0.06
        return a
    elif kind == 4:  # night over fields
        a = sky(S, S, (0.05, 0.09, 0.28), (0.18, 0.35, 0.55))
        r = np.random.default_rng(12)
        for i in range(11):
            cx, cy, s = r.uniform(0.05, 0.95), r.uniform(0.05, 0.45), r.uniform(0.018, 0.045)
            d = np.hypot(xx - cx, yy - cy)
            a += (np.exp(-(d / s) ** 2) + 0.35 * (0.5 + 0.5 * np.cos(d / s * 5)) * np.exp(-(d / s / 2.4) ** 2))[..., None] * np.array([0.95, 0.8, 0.3])
        line = ridge(S, 9, 0.72, 0.16)[None, :]
        a[yy > line] = (0.07, 0.16, 0.2)
        a[(yy > 0.78) & (np.sin(xx * 50 + yy * 90) > 0)] = (0.16, 0.22, 0.12)
        a[(np.abs(xx - 0.2) < 0.05 * np.clip((yy - 0.2) / 0.5, 0, 1)) & (yy > 0.2)] = (0.03, 0.07, 0.06)
    elif kind == 5:  # flowers
        a = np.array([0.2, 0.24, 0.2]) * (1.4 - np.hypot(xx - 0.4, yy - 0.4))[..., None]
        a[yy > 0.8] = (0.4, 0.26, 0.15)
        vase = (np.abs(xx - 0.5) < 0.1 + 0.05 * np.sin((yy - 0.6) * 12)) & (yy > 0.6) & (yy < 0.88)
        a[vase] = (np.array([0.25, 0.42, 0.62]) * (1.3 - 3 * np.abs(xx - 0.46))[..., None])[vase]
        r = np.random.default_rng(4)
        for i in range(26):
            an, d = r.uniform(0, 6.28), r.uniform(0, 0.27) ; cx, cy = 0.5 + np.cos(an) * d * 1.1, 0.38 + np.sin(an) * d
            s, col = r.uniform(0.035, 0.07), ((0.93, 0.75, 0.2), (0.88, 0.32, 0.25), (0.95, 0.93, 0.88), (0.75, 0.35, 0.6))[i % 4]
            d2 = np.hypot(xx - cx, yy - cy); th = np.arctan2(yy - cy, xx - cx)
            m = d2 < s * (0.75 + 0.25 * np.cos(th * 6))
            a[m] = (np.array(col) * (0.7 + 0.5 * d2 / s)[..., None])[m]
            a[d2 < s * 0.25] = (0.3, 0.17, 0.08)
    elif kind == 6:  # the lost masterpiece: a woman in blue by a window
        a = np.array([0.3, 0.26, 0.2]) * (1.7 - 1.3 * xx)[..., None]
        win = (xx < 0.2) & (yy > 0.12) & (yy < 0.6)
        a[win] = (0.93, 0.9, 0.72); a[win & ((np.abs(xx - 0.1) < 0.008) | (np.abs(yy - 0.36) < 0.008))] = (0.3, 0.2, 0.1)
        body = ((xx - 0.55) / (0.12 + 0.24 * np.clip(yy - 0.42, 0, 1) * 1.6)) ** 2 < 1
        a[body & (yy > 0.45)] = (np.array([0.13, 0.3, 0.62]) * (1.5 - 1.3 * xx + 0.12 * np.sin(xx * 60 + yy * 20))[..., None])[body & (yy > 0.45)]
        a[((xx - 0.53) / 0.115) ** 2 + ((yy - 0.33) / 0.145) ** 2 < 1] = (0.88, 0.8, 0.55)
        f = ((xx - 0.505) / 0.08) ** 2 + ((yy - 0.345) / 0.11) ** 2 < 1
        a[f] = (np.array([0.96, 0.8, 0.66]) * (1.45 - 1.0 * xx)[..., None])[f]
        a[((xx - 0.47) / 0.014) ** 2 + ((yy - 0.335) / 0.007) ** 2 < 1] = (0.1, 0.08, 0.08); a[((xx - 0.53) / 0.014) ** 2 + ((yy - 0.335) / 0.007) ** 2 < 1] = (0.1, 0.08, 0.08)
        a[(np.abs(xx - 0.498) < 0.02) & (np.abs(yy - 0.405) < 0.005)] = (0.7, 0.25, 0.22)
        a[np.hypot(xx - 0.6, yy - 0.42) < 0.012] = (1, 1, 0.95)
    else:  # a great wave
        a = sky(S, S, (0.88, 0.82, 0.66), (0.93, 0.88, 0.76))
        crest = 0.62 - 0.36 * np.exp(-((xx - 0.28) / 0.2) ** 2) + 0.04 * np.sin(xx * 14) + 0.14 * np.clip(xx - 0.6, 0, 1)
        curl = np.hypot(xx - 0.5, yy - 0.42) < 0.17
        m = (yy > crest) & ~curl
        a[m] = (0.13, 0.27, 0.45)
        band = m & (np.sin((yy - crest) * 85 + xx * 6) > 0.35); a[band] = (0.35, 0.55, 0.68)
        foam = m & (yy < crest + 0.035 + 0.02 * np.sin(xx * 90)); a[foam] = (0.96, 0.95, 0.9)
        peak = (yy > 0.6 - 0.16 * np.clip(1 - np.abs(xx - 0.72) / 0.16, 0, 1)) & (yy < 0.66) & (np.abs(xx - 0.72) < 0.16) & ~m
        a[peak] = (0.3, 0.38, 0.48); a[peak & (yy < 0.52)] = (0.97, 0.97, 0.97)
    return brushed(a, kind)


def make_art():
    """Eight pictures, four by two."""
    S = 512
    sheet = np.zeros((S * 2, S * 4, 3))
    for i in range(8):
        sheet[(i // 4) * S:(i // 4 + 1) * S, (i % 4) * S:(i % 4 + 1) * S] = painting(i, S)
    a = np.dstack([np.clip(sheet, 0, 1), np.full(sheet.shape[:2], 0.45)])
    Image.fromarray((a * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, 'Art.png'), optimize=True)


ALL = dict(marble=make_marble, tiles=make_tiles, stone=make_stone, plaster=make_plaster, wood=make_wood, parquet=make_parquet, concrete=make_concrete,
           fabric=make_fabric, leather=make_leather, metal=make_metal, smooth=make_smooth, art=make_art)

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for k in sys.argv[1:] or ALL:
        ALL[k]()
