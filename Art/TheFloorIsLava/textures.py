"""The two wallpapers this house has for itself, and what its lava is made of: python3 textures.py [NAME...]. Everything else is borrowed from ../Heist and ../Den."""
from base import *
from PIL import Image, ImageDraw
import random
_s = importlib.util.spec_from_file_location('den_textures', os.path.join(DEN, 'textures.py'))
paint = importlib.util.module_from_spec(_s); _s.loader.exec_module(paint)
paint.OUT = OUT
hexed, noise = paint.hexed, paint.noise
N, K = 1024, 2  # drawn twice as large


def wrapped(draw, x, y, reach):
    """Calls draw(x, y) wherever a shape that crosses the edge comes in again on the other side."""
    n = N * K
    for dx in (-n, 0, n):
        for dy in (-n, 0, n):
            if -reach < x + dx < n + reach and -reach < y + dy < n + reach: draw(x + dx, y + dy)


def finish(name, im, grain=0.06, bump=0.8):
    im = im.resize((N, N), Image.LANCZOS)
    a = np.asarray(im, np.float32) * (1 - grain / 2 + grain * noise(N, N, 7, 4) + 0.04 * (noise(N, N, 8, 128) - 0.5))[..., None]
    paint.store(name, a, 120 + 30 * noise(N, N, 9, 64)); paint.bumps(name, noise(N, N, 10, 4) * 0.4 + np.asarray(im.convert('L'), np.float32) / 255 * 0.5, bump)


def Stars():
    """The bedroom: a night sky with stars, moons and little rockets."""
    n = N * K; im = Image.new('RGB', (n, n), hexed('#3d5a8c')); d = ImageDraw.Draw(im); r = random.Random(5)
    def star(x, y, s, c, points=5, inner=0.42):
        a0 = r.uniform(0, 6)
        p = [(math.cos(a0 + i * math.pi / points) * s * (1 if i % 2 == 0 else inner), math.sin(a0 + i * math.pi / points) * s * (1 if i % 2 == 0 else inner)) for i in range(points * 2)]
        wrapped(lambda X, Y: d.polygon([(X + u, Y + v) for u, v in p], fill=hexed(c)), x, y, s)
    def moon(x, y, s):
        def one(X, Y):
            d.ellipse((X - s, Y - s, X + s, Y + s), fill=hexed('#f4dc94')); d.ellipse((X - s * 0.45, Y - s * 1.1, X + s * 1.35, Y + s * 0.7), fill=hexed('#3d5a8c'))
        wrapped(one, x, y, s * 1.4)
    def rocket(x, y, s, a):
        c, q = math.cos(a), math.sin(a); t = lambda p, X, Y: [(X + (u * c - v * q) * s, Y + (u * q + v * c) * s) for u, v in p]
        def one(X, Y):
            d.polygon(t([(-0.32, 0.55), (-0.62, 1.0), (-0.2, 0.8)], X, Y), fill=hexed('#d8543c')); d.polygon(t([(0.32, 0.55), (0.62, 1.0), (0.2, 0.8)], X, Y), fill=hexed('#d8543c'))
            d.polygon(t([(-0.17, 0.85), (0, 1.45), (0.17, 0.85)], X, Y), fill=hexed('#f0a43c'))
            d.polygon(t([(math.sin(k / 12 * math.pi) * 0.34 * (1 if k < 13 else -1), -1 + 1.85 * k / 12) for k in range(13)] + [(-math.sin(k / 12 * math.pi) * 0.34, -1 + 1.85 * k / 12) for k in range(12, -1, -1)], X, Y), fill=hexed('#e9e2d0'))
            d.polygon(t([(0, -1), (0.2, -0.6), (-0.2, -0.6)], X, Y), fill=hexed('#d8543c'))
            (w,) = t([(0, -0.15)], X, Y); d.ellipse((w[0] - s * 0.15, w[1] - s * 0.15, w[0] + s * 0.15, w[1] + s * 0.15), fill=hexed('#4a78b8'))
        wrapped(one, x, y, s * 1.6)
    for i in range(4):
        for j in range(4):
            x, y = (i + 0.5 * (j % 2) + 0.25) * n / 4, (j + 0.5) * n / 4
            if (i + 2 * j) % 4 == 0: rocket(x, y, 74, r.uniform(0.2, 0.9))
            elif (i + 2 * j) % 4 == 2: moon(x, y, 58)
            else: star(x, y, 52, '#f0cc62')
    for _ in range(120): star(r.uniform(0, n), r.uniform(0, n), r.uniform(5, 13), r.choice(['#c9d6ec', '#f0dc9c', '#8fa8d0']), 4, 0.3)
    finish('Stars', im)


def Leaves():
    """The living room: big leaves on dark green, as grandmothers like it."""
    n = N * K; im = Image.new('RGB', (n, n), hexed('#1f4640')); d = ImageDraw.Draw(im); r = random.Random(11)
    def leaf(x, y, long, wide, a, c, vein):
        cs, sn = math.cos(a), math.sin(a); t = lambda u, v, X, Y: (X + u * cs - v * sn, Y + u * sn + v * cs)
        side = [(long * k / 14, wide * math.sin(math.pi * (k / 14) ** 0.8)) for k in range(15)]
        def one(X, Y):
            d.polygon([t(u, v, X, Y) for u, v in side] + [t(u, -v, X, Y) for u, v in reversed(side)], fill=hexed(c))
            d.line([t(0, 0, X, Y), t(long * 0.96, 0, X, Y)], fill=hexed(vein), width=5)
            for k in range(2, 12):
                u, v = side[k]
                for s in (1, -1): d.line([t(u * 0.86, 0, X, Y), t(u + long * 0.03, s * v * 0.82, X, Y)], fill=hexed(vein), width=3)
        wrapped(one, x, y, long + wide)
    tones = [('#356b57', '#21504a'), ('#4b8362', '#2f6451'), ('#2a5a55', '#1c4542'), ('#6d9a63', '#4a7a55')]
    for layer in range(2):
        for i in range(5):
            for j in range(5):
                x, y = (i + 0.5 * (j % 2) + 0.23 * layer) * n / 5, (j + 0.4 * layer + 0.2) * n / 5; a = (i * 2 + j * 3 + layer) % 8 / 8 * 2 * math.pi + r.uniform(-0.3, 0.3)
                for k in range(3 if layer else 4): c, v = tones[(i + j + k + layer) % 4]; leaf(x, y, r.uniform(230, 330) * (1 - 0.2 * layer), r.uniform(48, 70), a + k * 0.62, c, v)
    for i in range(4):
        for j in range(4):
            x, y = (i + 0.5 * (j % 2) + 0.3) * n / 4, (j + 0.42) * n / 4
            def one(X, Y):
                for k in range(6): q = k * math.pi / 3; d.ellipse((X + math.cos(q) * 34 - 27, Y + math.sin(q) * 34 - 27, X + math.cos(q) * 34 + 27, Y + math.sin(q) * 34 + 27), fill=hexed('#d9805c'))
                d.ellipse((X - 19, Y - 19, X + 19, Y + 19), fill=hexed('#f0c86a'))
            wrapped(one, x, y, 80)
    finish('Leaves', im)


def Flow():
    """What the lava is made of, for the shader: red: clouds, green: how far from the nearest crack between two plates of crust, blue: finer clouds."""
    from scipy.spatial import cKDTree
    n = 512; r = np.random.default_rng(3); cells = 9; y, x = np.mgrid[0:n, 0:n] / n
    def clouds(seed, rough):  # noise that repeats, out of random waves
        g = np.random.default_rng(seed); f = np.fft.fftfreq(n) * n; k = np.hypot(*np.meshgrid(f, f)); k[0, 0] = 1; s = np.fft.fft2(g.normal(size=(n, n))) * np.where((k > 1.5) & (k < 90), k ** -rough, 0)
        a = np.real(np.fft.ifft2(s)); a = (a - a.mean()) / a.std(); return np.clip(0.5 + a * 0.2, 0, 1)
    a, b = clouds(1, 1.9), clouds(2, 1.5)
    p = (np.stack(np.meshgrid(np.arange(cells), np.arange(cells)), -1).reshape(-1, 2) + r.uniform(0.05, 0.95, (cells * cells, 2))) / cells
    all_ = np.concatenate([p + (i, j) for i in (-1, 0, 1) for j in (-1, 0, 1)]); q = np.stack([x + (a - 0.5) * 0.09, y + (b - 0.5) * 0.09], -1).reshape(-1, 2)
    d, _ = cKDTree(all_).query(q, 2); edge = np.clip((d[:, 1] - d[:, 0]).reshape(n, n) * cells / 0.9, 0, 1)
    Image.fromarray((np.stack([a, edge, b], -1) * 255 + 0.5).astype(np.uint8), 'RGB').save(os.path.join(OUT, 'Flow.png'), optimize=True)


if __name__ == '__main__':
    for what in sys.argv[1:] or ('Stars', 'Leaves', 'Flow'): globals()[what]()
