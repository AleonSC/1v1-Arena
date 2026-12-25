"""Paints the textures: python3 textures.py [snow brick ...]. All tile, except Panes and Sky.

  Snow, Brick, Paving, Pantiles, Thatch   colour round mid grey (the vertex colour decides), smoothness in alpha, and Bumps for each
  Panes.png   sixteen windows, with how brightly they shine in alpha
  Ice.png     red: scratches of skates, green: cracks, blue: blown snow and frost, alpha: bubbles and veins deep down
  Sky.png     the evening sky all round, upper half and a little below, as sqrt(light / 4)
"""
import sys
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage
from base import *

N = 1024


def noise(freq, octaves=5, keep=0.5, stretch=(1, 1), seed=0, n=N, m=None):
    """Smooth noise that tiles, 0 to 1. n rows, m columns."""
    m = m or n
    Y, X = np.mgrid[0:n, 0:m]; Y = Y / n; X = X / m
    r = np.random.default_rng(seed)
    total, amp, out = 0, 1, np.zeros((n, m))
    for o in range(octaves):
        fy, fx = max(1, int(freq * stretch[0] * 2 ** o)), max(1, int(freq * stretch[1] * 2 ** o))
        if fy > n // 2 or fx > m // 2: break
        g = r.random((fy, fx))
        y, x = Y * fy, X * fx
        yi, xi = y.astype(int), x.astype(int)
        u, v = y - yi, x - xi
        u, v = u * u * u * (u * (u * 6 - 15) + 10), v * v * v * (v * (v * 6 - 15) + 10)
        out += amp * ((g[yi % fy, xi % fx] * (1 - v) + g[yi % fy, (xi + 1) % fx] * v) * (1 - u) + (g[(yi + 1) % fy, xi % fx] * (1 - v) + g[(yi + 1) % fy, (xi + 1) % fx] * v) * u)
        total += amp; amp *= keep
    return out / total


def step(a, b, v):
    t = np.clip((v - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def save(name, col, smooth, height, strength, size=512):
    """Grey round the middle, so that the vertex colour comes out as it was picked."""
    if col.ndim == 2: col = np.dstack([col] * 3)
    n = col.shape[0]
    col = col / col.mean((0, 1), keepdims=True) * 0.5
    a = (np.clip(np.dstack([col, np.broadcast_to(smooth, (n, n))]), 0, 1) * 255 + 0.5).astype(np.uint8)
    Image.fromarray(a).resize((size, size), Image.LANCZOS).save(os.path.join(OUT, name + '.png'), optimize=True)
    gx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength * n / 256
    gy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength * n / 256
    v = np.dstack([-gx, gy, np.ones_like(gx)]); v /= np.linalg.norm(v, axis=2, keepdims=True)
    k = n // 512
    v = v.reshape(512, k, 512, k, 3).mean((1, 3)); v /= np.linalg.norm(v, axis=2, keepdims=True)
    Image.fromarray(((v * 0.5 + 0.5) * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name + 'Bumps.png'), optimize=True)


def snow():
    a, b, c = noise(3, 4, seed=1), noise(24, 4, seed=2), noise(170, 2, seed=3)
    wind = noise(5, 4, stretch=(3, 0.6), seed=4)
    h = a * 1.2 + wind * 0.5 + b * 0.22 + c * 0.05
    save('Snow', 0.5 + 0.05 * (a - 0.5) + 0.05 * (wind - 0.5) + 0.03 * (c - 0.5), 0.25 + 0.6 * step(0.78, 0.9, c), h, 1.6)


def bricks(rows, per, joint, seed, bond=0.5):
    """(brick number, how far from its edge in texture heights, row, col)."""
    Y, X = np.mgrid[0:N, 0:N]; Y = Y / N; X = X / N
    row = (Y * rows).astype(int); x = X * per + (row % 2) * bond; col = np.floor(x).astype(int) % per
    fy, fx = Y * rows % 1, x % 1
    d = np.minimum(np.minimum(fy, 1 - fy) / rows, np.minimum(fx, 1 - fx) / per)
    return row * per + col, d, row, col


def brick():
    n, d, row, col = bricks(28, 9, 0, 0)
    wob = noise(60, 2, seed=5) * 0.0016
    joint = step(0.0052, 0.0028, d + wob - 0.0008)
    r = np.random.default_rng(6)
    tone = r.normal(0.5, 0.075, 28 * 9)[n]; warm = r.normal(0, 0.011, 28 * 9)[n]
    burnt = (r.random(28 * 9) < 0.1)[n]
    g = noise(40, 4, seed=7); big = noise(3, 3, seed=8)
    c = np.dstack([tone + warm, tone, tone - warm]) * (1 - 0.35 * burnt[..., None]) + 0.10 * (g[..., None] - 0.5) + 0.14 * (big[..., None] - 0.5)
    c = c * (1 - joint[..., None]) + np.array((0.50, 0.53, 0.56)) * joint[..., None]
    save('Brick', c, 0.16 + 0.1 * g, (1 - joint) * 0.5 + g * 0.12 + tone * 0.2, 1.5)


def paving():
    n, d, row, col = bricks(20, 10, 0, 0)
    joint = step(0.005, 0.002, d)
    r = np.random.default_rng(9)
    tone = r.normal(0.42, 0.06, 200)[n]
    g = noise(30, 4, seed=10)
    drift = step(0.42, 0.66, noise(3, 5, seed=11) + joint * 0.10)
    c = np.dstack([tone * 1.02, tone, tone * 0.98]) + 0.08 * (g[..., None] - 0.5) - 0.16 * joint[..., None]
    c = c * (1 - drift[..., None]) + np.array((0.92, 0.95, 1.0)) * drift[..., None]
    save('Paving', c, 0.35 - 0.15 * drift, (1 - joint) * 0.4 * (1 - drift) + drift * 0.6 + g * 0.1, 1.5)


def pantiles():
    Y, X = np.mgrid[0:N, 0:N]; Y = Y / N; X = X / N
    k = 6
    wave = 0.5 + 0.5 * np.sin(X * k * 2 * np.pi)
    lip = (Y * k) % 1
    r = np.random.default_rng(12).normal(0.5, 0.06, (k, k))[(Y * k).astype(int), ((X * k + 0.25) % k).astype(int)]
    drift = step(0.5, 0.62, noise(4, 5, seed=13) + 0.16 * (1 - lip) - 0.1 * wave)
    c = np.repeat((r * (0.6 + 0.4 * wave) * (0.75 + 0.25 * step(0, 0.12, lip)))[..., None], 3, 2)
    c = c * (1 - drift[..., None]) + np.array((0.95, 0.98, 1.0)) * 1.15 * drift[..., None]
    save('Pantiles', c, 0.4 - 0.2 * drift, wave * 0.7 + lip * 0.35 + drift * 0.3, 1.6)


def thatch():
    f = noise(6, 5, 0.75, stretch=(1, 24), seed=14); b = noise(4, 4, seed=15)
    Y = np.mgrid[0:N, 0:N][0] / N
    layer = step(0.0, 0.2, (Y * 3 + 0.08 * f) % 1)
    save('Thatch', np.dstack([0.42 + 0.35 * (f - 0.5) + 0.15 * (b - 0.5)] * 3) * (0.72 + 0.28 * layer[..., None]) * np.array((1.03, 1.0, 0.95)), 0.08, f * 0.8 + layer * 0.4, 1.8)


def panes():
    """Four by four windows of 256 pixels. Rows from the top: tall sashes; the same, darker or with curtains; small panes; shops and doors."""
    K, S = 4, 256
    out = Image.new('RGBA', (K * S, K * S))
    r = np.random.default_rng(21)
    Y, X = np.mgrid[0:S, 0:S] / S
    for i in range(16):
        row, col = divmod(i, 4)
        glow = (1.0, 0.62, 0.26) if col != 1 else (1.0, 0.72, 0.42)
        # The room behind: a lamp somewhere, darker towards the corners, and what stands in it.
        lx, ly = r.uniform(0.25, 0.75), r.uniform(0.25, 0.45)
        d = np.hypot((X - lx), (Y - ly) * 1.1)
        k = 0.30 + 0.85 * np.exp(-(d / 0.32) ** 2) + 0.12 * (noise(4, 3, seed=30 + i, n=S) - 0.5)
        k *= 1 - 0.35 * step(0.62, 1.0, Y)
        art = Image.new('L', (S, S), 255); p = ImageDraw.Draw(art)
        what = (row * 5 + col * 3) % 7
        if row < 3:
            if what in (0, 3):  # curtains, drawn aside
                for s in (0, 1):
                    pts = [(s * S, 0), (S * (0.5 - 0.12 + 0.24 * s), 0), (S * (0.18 + 0.64 * s), S * 0.55), (S * (0.10 + 0.8 * s), S), (s * S, S)]
                    p.polygon(pts, fill=105)
            if what in (1, 3): p.rectangle((S * .3, S * .74, S * .7, S), fill=60); p.ellipse((S * .42, S * .5, S * .58, S * .78), fill=70)  # a plant on the sill
            if what == 2: p.ellipse((S * .55, S * .36, S * .72, S * .56), fill=45); p.rounded_rectangle((S * .47, S * .56, S * .8, S * 1.1), 30, fill=45)  # somebody looking out
            if what == 4: p.rectangle((0, 0, S, S * .42), fill=150)  # a blind
            if what == 5:
                for x in range(3): p.rectangle((S * (.1 + x * .3), S * .5, S * (.3 + x * .3), S), fill=(80, 60, 95)[x])  # the backs of books and chairs
        elif col < 2:  # a shop: shelves with things on them
            for y in (0.36, 0.62, 0.88):
                p.rectangle((0, S * y, S, S * y + 6), fill=60)
                x = 0.04
                while x < 0.94:
                    w, h = r.uniform(0.04, 0.10), r.uniform(0.08, 0.19)
                    p.rounded_rectangle((S * x, S * (y - h), S * (x + w), S * y), 6, fill=int(r.uniform(50, 200))); x += w + r.uniform(0.02, 0.05)
        art = np.asarray(art.filter(ImageFilter.GaussianBlur(2.2)), np.float32) / 255
        k = k * (0.12 + 0.88 * art)
        c = k[..., None] * np.array(glow) ** (1 + 0.5 * (1 - np.clip(k, 0, 1)))[..., None]
        lit = np.ones((S, S))
        if row == 1 and col in (1, 3) or row == 2 and col == 3:  # dark: only the sky in the glass
            c = np.dstack([0.10 + 0.10 * (1 - Y), 0.14 + 0.12 * (1 - Y), 0.24 + 0.18 * (1 - Y)]) * (0.8 + 0.4 * noise(3, 3, seed=60 + i, n=S)[..., None]); lit[:] = 0.12
        # Bars and frame.
        bars = np.zeros((S, S))
        nx, ny = ((2, 3), (2, 3), (3, 4), (3, 3))[row] if not (row == 3 and col < 2) else (4, 2)
        if row == 3 and col >= 2: nx, ny = 2, 5
        for q in range(1, nx): bars = np.maximum(bars, np.abs(X - q / nx) < 0.013)
        for q in range(1, ny): bars = np.maximum(bars, np.abs(Y - q / ny) < (0.02 if q == 1 and row < 2 else 0.012))
        if row == 3 and col >= 2: solid = Y > 0.42; bars = np.where(solid, 1, bars); c = np.where((Y > 0.42)[..., None], 0, c)
        bars = np.maximum(bars, (np.minimum(np.minimum(X, 1 - X), np.minimum(Y, 1 - Y)) < 0.028))
        wood = np.array((0.82, 0.83, 0.80)) if not (row == 3 and col >= 2) else np.array(((0.05, 0.16, 0.10), (0.32, 0.05, 0.05))[col - 2])
        relief = 1 - 0.25 * (noise(6, 3, seed=80 + i, n=S)[..., None]) - 0.35 * ((np.abs((X * 2) % 1 - 0.5) > 0.40) & (Y > 0.5))[..., None] * (row == 3 and col >= 2)
        c = c * (1 - bars[..., None]) + wood * relief * bars[..., None]; lit = lit * (1 - bars)
        a = (np.clip(np.dstack([c, lit]), 0, 1) * 255 + 0.5).astype(np.uint8)
        out.paste(Image.fromarray(a, 'RGBA'), (col * S, row * S))
    out.save(os.path.join(OUT, 'Panes.png'), optimize=True)


def ice():
    n = 2048
    r = np.random.default_rng(31)
    # Long shallow curves, as skates leave them: mostly along the canal, which is up and down here.
    im = Image.new('L', (n, n), 0); d = ImageDraw.Draw(im)
    for i in range(420):
        x, y, a = r.uniform(0, n), r.uniform(0, n), r.normal(0, 0.16) + (0.25 if i % 2 else -0.25) * r.random()
        k, long, dark = r.normal(0, 0.0009), int(r.uniform(150, 900)), int(r.uniform(40, 190))
        pts = []
        for j in range(0, long, 12):
            pts.append((x, y)); x += math.sin(a) * 12; y += math.cos(a) * 12; a += k * 12
        for ox in (-n, 0, n):
            for oy in (-n, 0, n): d.line([(p + ox, q + oy) for p, q in pts], fill=dark, width=1 if i % 5 else 2)
    marks = np.asarray(im, np.float32) / 255
    marks = np.clip(marks + 0.35 * ndimage.gaussian_filter(marks, 2.2, mode='wrap'), 0, 1)
    # Cracks: the borders between the cells round scattered spots, bent a little; few of them show.
    spots = r.random((26, 2)) * n
    Y, X = np.mgrid[0:n, 0:n].astype(np.float32)
    wx, wy = (noise(5, 5, seed=32, n=n) - 0.5) * 260, (noise(5, 5, seed=33, n=n) - 0.5) * 260
    best, near = np.full((n, n), 1e9, np.float32), np.full((n, n), 1e9, np.float32)
    for sx, sy in spots:
        dx, dy = np.abs((X + wx - sx) % n), np.abs((Y + wy - sy) % n)
        q = np.hypot(np.minimum(dx, n - dx), np.minimum(dy, n - dy))
        near = np.where(q < best, best, np.minimum(near, q)); best = np.minimum(best, q)
    gap = near - best
    show = step(0.40, 0.62, noise(3, 3, seed=34, n=n))
    crack = np.exp(-(gap / 2.6) ** 2) * show + 0.22 * np.exp(-(gap / 26) ** 2) * show * noise(40, 3, seed=35, n=n)
    frost = noise(4, 6, 0.58, seed=36, n=n); frost = step(0.45, 0.8, frost) * (0.6 + 0.4 * noise(60, 3, seed=37, n=n)) + 0.25 * step(0.62, 0.8, noise(120, 2, seed=38, n=n))
    veins = np.abs(noise(6, 5, seed=39, n=n) - 0.5); veins = np.exp(-(veins / 0.02) ** 2) * 0.5 * noise(5, 3, seed=40, n=n)
    bub = np.zeros((n, n), np.float32)
    for i in range(700):
        x, y, q = r.uniform(0, n), r.uniform(0, n), r.uniform(1.5, 7) * (2 if i % 23 == 0 else 1)
        a, b = int(x), int(y); w = int(q * 2 + 3)
        yy, xx = np.mgrid[-w:w + 1, -w:w + 1]
        blob = np.exp(-((np.hypot(xx, yy) - q) / 1.3) ** 2) * 0.7 + 0.25 * (np.hypot(xx, yy) < q)
        iy, ix = (yy + b) % n, (xx + a) % n
        bub[iy, ix] = np.maximum(bub[iy, ix], blob)
    out = np.clip(np.dstack([marks, crack, frost, np.maximum(veins, bub * 0.8)]), 0, 1)
    out = out.reshape(n // 2, 2, n // 2, 2, 4).mean((1, 3))
    Image.fromarray((out * 255 + 0.5).astype(np.uint8), 'RGBA').save(os.path.join(OUT, 'Ice.png'), optimize=True)


def sky():
    """Rows from the top: straight up to 10 degrees below the horizon. The middle column looks along Unity's +z; u runs to the right."""
    h, w, low = 512, 2048, math.radians(-10)
    up = np.linspace(math.pi / 2, low, h)[:, None]; a = ((np.arange(w) + 0.5) / w * 2 - 1)[None] * math.pi
    ux, uz = np.sin(a) * np.ones_like(up), np.cos(a) * np.ones_like(up)
    bx, by = -ux, -uz  # Blender's
    air = haze(bx, by)
    sun = np.clip(bx * SUN.x + by * SUN.y, -1, 1)
    e = np.maximum(up, 0) / (math.pi / 2)
    top, mid = np.array((0.020, 0.040, 0.125)), np.array((0.075, 0.135, 0.31))
    near = np.array((0.62, 0.40, 0.33)) * step(-0.2, 1, sun)[..., None] + np.array((0.20, 0.21, 0.38)) * (1 - step(-0.2, 1, sun))[..., None]
    k1, k2, k3 = step(0, 0.13, e)[..., None], step(0.05, 0.36, e)[..., None], step(0.25, 0.95, e)[..., None]
    c = air * (1 - k1) + near * k1; c = c * (1 - k2) + mid * k2; c = c * (1 - k3) + top * k3
    band = np.exp(-((e - 0.035) / 0.05) ** 2) * step(0.55, 1, sun)
    c += band[..., None] * np.array((0.75, 0.34, 0.08))
    # Long thin clouds, lit from below where the sun went.
    q = noise(7, 6, 0.55, stretch=(3.2, 1), seed=51, n=h, m=w); q2 = noise(18, 5, 0.6, stretch=(2.4, 1), seed=52, n=h, m=w)
    veil = step(0.50, 0.74, q * 0.75 + q2 * 0.25) * step(0.02, 0.09, e) * (1 - step(0.32, 0.62, e))
    lit = np.array((1.25, 0.46, 0.24)) * (step(0.1, 1, sun) ** 1.5)[..., None] + np.array((0.17, 0.16, 0.28)) * (1 - 0.6 * step(0.1, 1, sun))[..., None]
    c = c * (1 - 0.72 * veil[..., None]) + lit * (0.72 * veil * (0.65 + 0.7 * q2))[..., None]
    # Stars and a young moon.
    r = np.random.default_rng(53)
    for i in range(420):
        y, x = int((r.random() ** 0.8) * h * 0.62), int(r.random() * w)
        c[y, x] += np.array((0.8, 0.88, 1.0)) * r.uniform(0.15, 0.9) ** 2 * (1 - veil[y, x]) * step(0.18, 0.5, e[y, 0])
    ma, me, mr = math.radians(-24), math.radians(21), math.radians(1.25)
    da, de = (a - ma) * math.cos(me), up - me
    disk = step(mr * 1.05, mr * 0.9, np.hypot(da, de)); bite = step(mr * 0.98, mr * 1.1, np.hypot(da + mr * 0.55, de - mr * 0.35))
    c += (disk * bite)[..., None] * np.array((3.4, 3.1, 2.6)) + (np.exp(-(np.hypot(da, de) / 0.10) ** 2) * 0.05)[..., None] * np.array((1, 0.95, 0.9)) + disk[..., None] * 0.03
    np.save(os.path.join(WORK, 'sky.npy'), c.astype(np.float32))
    code = np.sqrt(np.clip(c / TOP, 0, 1)) * 255 + np.random.default_rng(1).random((h, w, 1)) - 0.0
    Image.fromarray(np.clip(code, 0, 255).astype(np.uint8), 'RGB').save(os.path.join(OUT, 'Sky.png'), optimize=True)


ALL = [snow, brick, paving, pantiles, thatch, panes, ice, sky]
if __name__ == '__main__':
    for f in ALL:
        if len(sys.argv) < 2 or f.__name__ in sys.argv[1:]: f(); print(f.__name__, flush=True)
