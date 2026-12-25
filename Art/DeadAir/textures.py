"""Paints the ship's own tiling textures, with Heist's brushes: colour round mid grey, smoothness in alpha, and a normal map for each."""
import importlib.util, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
_ = importlib.util.spec_from_file_location('brushes', os.path.join(HERE, '..', 'Heist', 'textures.py'))
b = importlib.util.module_from_spec(_); _.loader.exec_module(b)
b.OUT = os.path.join(os.path.dirname(b.OUT), 'DeadAir')
os.makedirs(b.OUT, exist_ok=True)
np, N, X, Y, noise, ndimage = b.np, b.N, b.X, b.Y, b.noise, b.ndimage


def line(d, w): return np.clip(1 - np.abs(d) / w, 0, 1)
def wrap(d): return (d + 0.5) % 1 - 0.5


def scratches(count, seed, longest=140):
    from PIL import Image, ImageDraw
    r = np.random.default_rng(seed)
    im = Image.new('L', (N, N)); d = ImageDraw.Draw(im)
    for _ in range(count):
        x, y = r.random(2) * N; a = r.normal(0, 0.5) if r.random() < 0.6 else r.random() * 6.3; l = r.random() ** 2 * longest
        for ox in (-N, 0, N):
            for oy in (-N, 0, N): d.line([x + ox, y + oy, x + ox + np.cos(a) * l, y + oy + np.sin(a) * l], fill=int(80 + 175 * r.random()), width=1 if r.random() < 0.85 else 2)
    return np.asarray(im) / 255.0


def panel():
    """Painted metal that has seen forty years of service: two plates each way, chipped along the seams, streaked below the rivets."""
    seams = np.maximum(line(wrap(X * 2) / 2, 0.0022), line(wrap(Y * 2) / 2, 0.0022))
    near = np.minimum(np.abs(wrap(X * 2)), np.abs(wrap(Y * 2))) / 2
    grime, fine, big = noise(4, 6, 0.6, seed=61), noise(60, 4, seed=62), noise(2, 4, seed=63)
    chips = np.clip((noise(24, 5, 0.65, seed=64) - 0.60 - near * 2.2) * 14, 0, 1)
    marks = ndimage.gaussian_filter(scratches(420, 65), 0.7)
    run = np.clip((noise(3, 5, 0.6, stretch=(0.7, 26), seed=66) - 0.55) * 4, 0, 1) * (1 - (Y * 2 % 1)) ** 1.5
    c = 0.56 + 0.08 * (big - 0.5) + 0.10 * (grime - 0.5) + 0.03 * (fine - 0.5) - 0.16 * run - 0.30 * seams - 0.10 * np.exp(-near / 0.012) + 0.07 * marks
    col = np.dstack([c, c * 0.985, c * 0.95])
    col = col * (1 - chips[..., None]) + np.dstack([0.19 + 0.1 * fine, 0.15 + 0.07 * fine, 0.12 + 0.05 * fine]) * chips[..., None]
    b.save('Panel', col, np.clip(0.46 + 0.14 * (grime - 0.5) - 0.24 * run - 0.15 * chips + 0.18 * marks, 0, 1), -seams * 0.9 - chips * 0.12 + grime * 0.12 + fine * 0.03, 1.6)


def deck():
    """Floor plates with raised lozenges, worn bright on top."""
    k = 16
    u, v = X * k, Y * k
    i, j = np.floor(u).astype(int), np.floor(v).astype(int)
    fx, fy = u - i - 0.5, v - j - 0.5
    way = np.where((i + j) % 2 == 0, 1.0, -1.0)
    a, c = (fx + fy * way) * 0.7071, (fx * way - fy) * 0.7071
    lump = np.clip(1.15 - np.sqrt((a / 0.52) ** 2 + (c / 0.15) ** 2), 0, 0.35) / 0.35
    seam = np.maximum(line(wrap(X), 0.004), line(wrap(Y), 0.004))
    dirt, fine = noise(5, 6, 0.6, seed=71), noise(70, 3, seed=72)
    marks = ndimage.gaussian_filter(scratches(300, 73, 90), 0.6)
    wear = np.clip((noise(3, 5, seed=74) - 0.42) * 3, 0, 1)
    tone = 0.46 + 0.16 * (dirt - 0.5) + 0.05 * (fine - 0.5) + lump * (0.05 + 0.17 * wear) - 0.35 * seam + 0.08 * marks
    b.save('Deck', np.dstack([tone, tone * 0.99, tone * 0.96]), np.clip(0.34 + 0.26 * lump * wear + 0.2 * (0.5 - dirt) - 0.2 * seam + 0.1 * marks, 0, 1), lump * 0.9 - seam * 0.8 + fine * 0.05, 1.5)


def quilt():
    """Quilted padding, buttoned in diamonds, gone grey along the folds."""
    k = 3
    p, q = (X + Y) * k, (X - Y) * k
    fp, fq = np.abs(wrap(p)), np.abs(wrap(q))
    puff = (np.cos(wrap(p) * np.pi) * np.cos(wrap(q) * np.pi)) ** 0.5
    fold = np.maximum(line(0.5 - fp, 0.05), line(0.5 - fq, 0.05))
    button = np.clip(1 - np.hypot(0.5 - fp, 0.5 - fq) / 0.07, 0, 1)
    crease, fine, dirt = noise(9, 5, 0.62, seed=81), noise(90, 3, seed=82), noise(3, 5, seed=83)
    c = 0.40 + 0.2 * puff + 0.06 * (crease - 0.5) + 0.03 * (fine - 0.5) + 0.12 * (dirt - 0.5) - 0.12 * fold - 0.15 * button
    b.save('Quilt', np.dstack([c, c * 0.985, c * 0.94]), np.clip(0.34 + 0.12 * (crease - 0.5), 0, 1), puff * 1.6 + crease * 0.28 - button * 0.5 + fine * 0.03, 2.6)


if __name__ == '__main__':
    for f in [globals()[n] for n in sys.argv[1:]] or (panel, deck, quilt): f(); print(f.__name__)
    print({f: os.path.getsize(os.path.join(b.OUT, f)) >> 10 for f in sorted(os.listdir(b.OUT)) if f.endswith('.png')}, 'KB')
