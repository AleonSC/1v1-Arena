"""Broadside's own textures, painted with numpy: python3 textures.py [grain] [canvas] [ripples] [menu]

Colours lie round mid grey (as in ../Heist/textures.py), so that vertex colours come out as they were picked. Bumps are normals.
"""
import sys
from base import *
from PIL import Image
from scipy import ndimage as nd

N = 1024


def noise(seed, *scales, n=N):
    """Seamless noise, 0 to 1. scales: (sigma down, sigma across, weight) in pixels."""
    r = np.random.default_rng(seed)
    s = np.zeros((n, n))
    for a, b, w in scales:
        g = nd.gaussian_filter(r.standard_normal((n, n)), (a, b), mode='wrap')
        s += w * g / g.std()
    s -= s.mean()
    return np.clip(0.5 + s / s.std() * 0.18, 0, 1)


def save(name, rgb, alpha=None):
    a = np.clip(rgb, 0, 1)
    if a.ndim == 2: a = np.stack([a] * 3, -1)
    if name in ('Grain', 'Canvas'): a = np.clip(a / a.mean((0, 1), keepdims=True) * 0.5, 0, 1)
    if alpha is not None: a = np.dstack([a, np.clip(alpha, 0, 1)])
    Image.fromarray((a * 255 + 0.5).astype(np.uint8)).save(os.path.join(OUT, name + '.png'), optimize=True)
    print(name, os.path.getsize(os.path.join(OUT, name + '.png')) >> 10, 'KB')


def normals(h, strong):
    """From heights. Green points up the picture, as Unity wants it."""
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strong
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strong
    n = np.dstack([-dx, dy, np.ones_like(h)])
    return n / np.linalg.norm(n, axis=2, keepdims=True) * 0.5 + 0.5


def grain():
    """Weathered timber, the grain running up the picture: fine lines, cracks, and a few knots they bend round."""
    y, x = np.mgrid[0:N, 0:N].astype(float)
    r = np.random.default_rng(3)
    bend = (noise(1, (150, 40, 1.0)) - 0.5) * 60
    knots = np.zeros((N, N))
    for _ in range(7):
        kx, ky, s = r.uniform(0, N), r.uniform(0, N), r.uniform(9, 17)
        dx, dy = (x - kx + N / 2) % N - N / 2, (y - ky + N / 2) % N - N / 2
        d = np.hypot(dx, dy / 2.6)
        bend += np.sign(dx) * np.exp(-(d / (s * 2.6)) ** 2) * s * 1.7
        knots = np.maximum(knots, np.exp(-(d / s) ** 4))
    raw = noise(2, (90, 1.0, 1.0), (60, 3.2, 1.1), (120, 9.0, 1.2))
    fine = nd.map_coordinates(raw, [y, x + bend], order=1, mode='wrap')
    split = nd.map_coordinates(noise(8, (170, 1.3, 1.0)), [y, x + bend], order=1, mode='wrap')
    cracks = np.clip((0.17 - split) * 14, 0, 1)
    dirt = noise(5, (60, 45, 1.0), (14, 10, 0.5))
    h = fine * 0.8 - cracks * 0.9 - knots * 0.25
    tone = 0.735 + (fine - 0.5) * 0.34 + (dirt - 0.5) * 0.2 - cracks * 0.34 - knots * 0.26
    warm = np.dstack([tone + 0.012, tone, tone - 0.018 + (dirt - 0.5) * 0.03])
    save('Grain', warm, 0.5 + (fine - 0.5) * 0.5 - cracks * 0.4)
    save('GrainBumps', normals(nd.gaussian_filter(h, 0.7, mode='wrap'), 2.6))


def canvas():
    """Sailcloth: four strips sewn together, creased and a little stained. One picture is 1.5 by 1.5 metres."""
    n = 512
    y, x = np.mgrid[0:n, 0:n].astype(float)
    weave = 0.5 + 0.25 * np.sin(x * 2 * np.pi / 4) * np.sign(np.sin(y * 2 * np.pi / 8)) + 0.25 * np.sin(y * 2 * np.pi / 4)
    seam = np.exp(-(((x + n / 4) % (n / 2) - n / 4) / 5.0) ** 2)
    stitch = seam * (np.sin(y * 2 * np.pi / 16) > 0)
    crease = noise(11, (30, 9, 1.0), (9, 30, 0.8), n=n)
    stain = noise(12, (70, 70, 1.0), (20, 20, 0.5), n=n)
    tone = 0.735 + (weave - 0.5) * 0.05 + (crease - 0.5) * 0.1 + (stain - 0.5) * 0.16 - seam * 0.07 - stitch * 0.05
    save('Canvas', np.dstack([tone + 0.01, tone, tone - 0.03 - (0.5 - stain) * 0.05]))
    save('CanvasBumps', normals(nd.gaussian_filter(crease * 5 + seam * 1.2 + weave * 0.25, 0.8, mode='wrap'), 0.7))


def ripples():
    """Wind on water: many small waves at once, mostly one way, sharp at the top. RG: slope, B: height, A: how torn the foam is."""
    n = 512
    r = np.random.default_rng(21)
    f = np.fft.fftfreq(n) * n
    kx, ky = np.meshgrid(f, f)
    k = np.hypot(kx, ky) + 1e-9
    way = np.arctan2(ky, kx)
    power = np.exp(-(3.0 / k) ** 2) * k ** -2.1 * (0.25 + 0.75 * np.cos(way - 1.2) ** 2) * np.exp(-(k / 90) ** 2)
    spec = (r.standard_normal((n, n)) + 1j * r.standard_normal((n, n))) * power
    h = np.fft.ifft2(spec).real; h /= h.std()
    # Drawn together towards the crests.
    gx, gy = np.gradient(h, axis=1), np.gradient(h, axis=0)
    y, x = np.mgrid[0:n, 0:n].astype(float)
    h = nd.map_coordinates(h, [y + gy * 9, x + gx * 9], order=1, mode='wrap')
    h = nd.gaussian_filter(h, 0.8, mode='wrap')
    s = 3.2
    dx, dy = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * s, (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * s
    # Foam: a net of bubbles, torn open.
    pts = r.uniform(0, n, (900, 2))
    from scipy.spatial import cKDTree
    d, _ = cKDTree(pts, boxsize=n).query(np.dstack([y + (noise(31, (6, 6, 1), n=n) - 0.5) * 24, x + (noise(32, (6, 6, 1), n=n) - 0.5) * 24]).reshape(-1, 2) % n, k=2)
    net = np.clip(1 - (d[:, 1] - d[:, 0]).reshape(n, n) / 6.5, 0, 1) ** 1.3
    foam = np.clip(net * 0.75 + (noise(33, (16, 16, 1), (4, 4, 0.5), n=n) - 0.5) * 1.3 + 0.12, 0, 1)
    save('Ripples', np.dstack([0.5 + dx * 0.5, 0.5 - dy * 0.5, 0.5 + h * 0.13]), foam)


if __name__ == '__main__':
    for n in sys.argv[1:] or ['grain', 'canvas', 'ripples']:
        if n == 'menu':
            import menu
            menu.draw()
        else: globals()[n]()
