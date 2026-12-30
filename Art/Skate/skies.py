"""Paints the sky of the map that SKATE_MAP names (see maps.py): python3 skies.py -> Sky.png, and sky.npy for the light.

It goes all round, from straight up to 10 degrees below the horizon, as sqrt(light / 4). The middle column looks along Unity's +z; u runs to
the right. What stands too far away to be worth a model is painted on it: mountains, woods, the other side of the bay.
"""
from textures import *

h, w, low = 512, 2048, math.radians(-10)
up = np.linspace(math.pi / 2, low, h)[:, None]; a = ((np.arange(w) + 0.5) / w * 2 - 1)[None] * math.pi
bx, by = -np.sin(a) * np.ones_like(up), -np.cos(a) * np.ones_like(up)  # Blender's
air = haze(bx, by)
sun = np.clip(bx * SUN.x + by * SUN.y, -1, 1)
e = np.maximum(up, 0) / (math.pi / 2)
col = lambda *v: np.array(v)
off = (a - maps.SUN + math.pi) % (2 * math.pi) - math.pi          # how far to the right of the sun
round_ = lambda freq, oct, keep, seed: noise(freq, oct, keep, stretch=(0.001, 1), seed=seed, n=4, m=w)[0]  # one row of noise that closes


def mix(c, d, k): return c + (d - c) * np.clip(k, 0, 1)[..., None]


def clouds(freq, seed, long=3.0, octaves=6): return noise(freq, octaves, 0.55, stretch=(long, 1), seed=seed, n=h, m=w)


def stars(c, many, seed, above=0.1, hide=None):
    r = np.random.default_rng(seed)
    for i in range(many):
        y, x = int((r.random() ** 0.8) * h * 0.88), int(r.random() * w)
        k = r.uniform(0.12, 1.0) ** 3 * 1.8 * step(above, above + 0.15, e[y, 0]) * (1 if hide is None else 1 - hide[y, x])
        c[y, x] += col(0.80, 0.90, 1.0) * k if i % 7 else col(1.0, 0.82, 0.62) * k


def ridge(degrees, seed, freq=9, rough=0.55):
    """How high a range of hills stands at every column, in radians."""
    q = round_(freq, 7, rough, seed)
    return np.radians(degrees[0] + (degrees[1] - degrees[0]) * np.clip((q - 0.25) / 0.5, 0, 1))[None]


def canal():
    """Dusk: the sun has just gone down behind the town."""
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
    ma, me, mr = math.radians(-41), math.radians(12), math.radians(1.1)
    da, de = (a - ma) * math.cos(me), up - me
    disk = step(mr * 1.05, mr * 0.9, np.hypot(da, de)); bite = step(mr * 0.98, mr * 1.1, np.hypot(da + mr * 0.55, de - mr * 0.35))
    c += (disk * bite)[..., None] * np.array((3.4, 3.1, 2.6)) + (np.exp(-(np.hypot(da, de) / 0.10) ** 2) * 0.05)[..., None] * np.array((1, 0.95, 0.9)) + disk[..., None] * 0.03
    return c


def fjord():
    """Night, no moon: mountains on both sides, and curtains of northern lights over them."""
    c = mix(air * 1.0, np.ones_like(air) * col(0.016, 0.036, 0.080), step(0, 0.30, e))
    c = mix(c, np.ones_like(c) * col(0.006, 0.011, 0.034), step(0.25, 0.9, e))
    # The Milky Way, just.
    band = np.exp(-((e - 0.62 - 0.22 * np.sin(a * 1.0 + 0.8)) / 0.11) ** 2) * (0.35 + 0.9 * clouds(14, 71, 1.0))
    c += band[..., None] * col(0.016, 0.020, 0.036)
    stars(c, 2600, 72, 0.06)
    # Every curtain is a ribbon that goes along the sky in folds and here and there doubles back on itself, where it looks thickest. It is
    # bright and green at its hem and fades upwards into violet.
    glow = np.zeros((h, w, 3)); rows = up[:, 0]
    r = np.random.default_rng(73)
    for mid, wide, hem, tall, bright, seed in ((-4, 150, 15, 20, 1.0, 1), (34, 120, 31, 26, 0.70, 2), (-78, 120, 26, 24, 0.75, 3), (118, 110, 18, 20, 0.62, 4), (-150, 120, 20, 22, 0.62, 5), (165, 90, 36, 24, 0.45, 6)):
        n = 9000
        t = np.linspace(0, 1, n); q = np.random.default_rng(80 + seed).uniform(0, 6.28, 9)
        fold = lambda f, i: np.sin(t * f * 6.283 + q[i])
        some = lambda many, power=1.0: np.interp(t * many, np.arange(many + 1), r.random(many + 1)) ** power
        az = np.radians(mid + wide * (t - 0.5) + 7.5 * fold(2.3, 0) + 2.6 * fold(6.1, 1) + 0.8 * fold(17, 2))
        el = np.radians(hem + 6.5 * fold(1.1, 3) + 2.6 * fold(2.9, 4) + 0.8 * fold(7.7, 5))
        size = np.radians(tall) * (0.45 + 0.5 * some(26) + 0.25 * some(170))
        # What a ribbon seen at a slant piles up in one place counts for less than it would.
        power = bright * (0.45 + 0.35 * some(150) + 0.30 * some(420)) * (0.35 + 0.65 * some(9)) * np.clip(np.minimum(t, 1 - t) * 6, 0, 1) * np.abs(np.gradient(az)) ** 0.45 * n ** -0.55
        which = ((az / (2 * math.pi) + 0.5) * w).astype(int) % w
        d = rows[:, None] - el[None]                               # above the hem
        shape = np.where(d > 0, np.exp(-d / size[None]) * (1 + 1.2 * np.exp(-d / np.radians(1.3))), 2.2 * np.exp(-(d / np.radians(0.5)) ** 2)) * power[None]
        high = np.clip(d / np.maximum(size[None], 1e-6), 0, 3)
        for ch, (g0, g1) in enumerate(((0.10, 0.62), (1.0, 0.22), (0.46, 0.85))):  # green, then violet
            one = np.zeros((w, h)); np.add.at(one, which, (shape * (g0 + (g1 - g0) * step(0.5, 2.2, high))).T); glow[..., ch] += one.T
    fine = ndimage.gaussian_filter(glow, (0.8, 1.6, 0), mode=('nearest', 'wrap', 'nearest')); soft = ndimage.gaussian_filter(glow, (14, 24, 0), mode=('nearest', 'wrap', 'nearest'))
    lights = (fine * 0.85 + soft * 0.25) / np.percentile(fine[..., 1], 99.3) * 0.72
    c += lights / (1 + lights.max(-1, keepdims=True) * 0.42)
    # Three ranges of mountains, each darker than the one behind it. Every peak has a side in the light and one in the dark.
    for i, (many, tall, seed, dark) in enumerate(((17, 13.5, 74, 1.0), (23, 9.0, 75, 0.72), (34, 4.8, 76, 0.5))):
        r = np.random.default_rng(seed); x = np.arange(w) / w * many; top = np.zeros(w)
        for j in range(many):
            p, k, s = j + r.uniform(0.2, 0.8), tall * r.uniform(0.45, 1.0), r.uniform(0.75, 1.3)
            d = np.abs((x - p + many / 2) % many - many / 2); top = np.maximum(top, k * (1 - d / s * 0.62))
        top = np.radians(top + tall * 0.26 * (round_(40, 6, 0.62, seed) - 0.5) * 2)
        slope = ndimage.gaussian_filter(np.gradient(top), 1.6, mode='wrap')
        under = np.clip(top[None] - up, 0, 1); col_ = np.arange(w)[None]
        jag = (clouds(30, seed + 5, 0.7, 5) - 0.5)
        face = slope[(col_ + ((under * 0.55 + jag * 0.030) * w / 6.283)).astype(int) % w] * 700 + jag * 2.2 + 0.1
        light = step(-0.35, 0.35, face)
        rock = step(0.10, 0.30, clouds(34, seed + 6, 1.6, 5) - 0.34 - 0.9 * under)  # bare where it's steep
        m = mix(np.ones_like(c) * col(0.020, 0.036, 0.070), np.ones_like(c) * col(0.070, 0.185, 0.185), light) * (0.42 + 0.58 * rock)[..., None] * dark
        m = mix(m, air, (0.44 - 0.14 * i + 0.40 * step(0.05, 0.0, up)) * np.ones_like(a))
        c = mix(c, m, step(-0.0030, 0.0012, top[None] - up) * np.ones_like(a))
    return c


def harbour():
    """A clear forenoon with some frost in the air, the open sea on one side and the town's far shore on the other."""
    top, mid = col(0.095, 0.235, 0.60), col(0.26, 0.47, 0.84)
    c = mix(air, np.ones_like(air) * mid, step(0.0, 0.34, e)); c = mix(c, np.ones_like(c) * top, step(0.22, 0.95, e))
    high = math.atan(maps.HIGH); far = np.arccos(np.clip(np.cos(off) * np.cos(up) * math.cos(high) + np.sin(up) * math.sin(high), -1, 1))
    c += (np.exp(-(far / 0.55) ** 2) * 0.16 + np.exp(-(far / 0.20) ** 2) * 0.55 + np.exp(-(far / 0.06) ** 2) * 1.2)[..., None] * col(1.0, 0.90, 0.72)
    # Feathers high up, and a row of small clouds far out over the water.
    q, q2 = clouds(6, 61, 4.5), clouds(20, 62, 2.2)
    veil = step(0.50, 0.80, q * 0.72 + q2 * 0.28) * step(0.10, 0.26, e) * (1 - step(0.60, 0.85, e))
    c = mix(c, np.ones_like(c) * col(1.05, 1.08, 1.14) + (np.exp(-(far / 0.7) ** 2) * 0.5)[..., None], veil * 0.62)
    for base, tall, seed, thick in ((0.050, 0.10, 63, 0.9), (0.105, 0.13, 64, 0.8)):
        puff = clouds(11, seed, 1.6, 7); heap = round_(8, 4, 0.5, seed + 5)[None]
        lid = base + tall * np.clip((heap - 0.42) * 2.6, 0, 1)
        k = step(0.0, 0.035, lid - e + (puff - 0.5) * 0.12) * step(base - 0.012, base + 0.012, e + (puff - 0.5) * 0.02) * (heap > 0.40)
        lit = np.clip((e - base) / tall * 1.1 + (puff - 0.45) * 1.5, 0, 1)
        c = mix(c, np.ones_like(c) * col(0.62, 0.70, 0.84) * (1 - lit[..., None]) + col(1.16, 1.10, 1.02) * lit[..., None], k * thick)
    disk = step(math.radians(1.5), math.radians(1.0), far); c += disk[..., None] * col(4.0, 3.8, 3.3)
    # The far shore: low hills in the haze, roofs, chimneys and a few cranes in front of them.
    hills = ridge((0.8, 3.4), 65, 7, 0.5); c = mix(c, mix(np.ones_like(c) * col(0.42, 0.54, 0.74), air, 0.45 * np.ones_like(up * a)), step(-0.001, 0.001, hills - up) * np.ones_like(a))
    r = np.random.default_rng(66); roofs = np.zeros(w)
    x = 0
    while x < w:
        wide = int(r.integers(4, 16)); town = 0.5 + 0.5 * math.sin(x / w * 12.566 + 1.0)
        roofs[x:x + wide] = math.radians(0.25 + town * r.uniform(0.2, 1.5)); x += wide
    for x in r.integers(0, w, 26): roofs[x:x + 2] = math.radians(r.uniform(1.8, 3.6))
    skyline = up < roofs[None]
    for x in r.integers(40, w - 60, 11):                             # cranes, with their arms out
        y0, tall, arm = int((math.pi / 2) / (math.pi / 2 - low) * h), int(r.integers(14, 24)), int(r.integers(12, 26)) * (1 if r.random() < 0.5 else -1)
        skyline[y0 - tall:y0, x:x + 2] = True; skyline[y0 - tall:y0 - tall + 1, min(x - arm // 3, x + arm):max(x - arm // 3, x + arm)] = True
    c = mix(c, mix(np.ones_like(c) * col(0.27, 0.33, 0.45), air, 0.42 * np.ones_like(up * a)), skyline * (up > 0))
    return c


def palace():
    """First light: the sun just clear of the trees, mist on the lawns, clouds pink from below."""
    top, mid = col(0.085, 0.120, 0.330), col(0.34, 0.33, 0.56)
    warm = step(-0.3, 1, sun)
    near = np.ones_like(air) * col(0.95, 0.58, 0.50) * warm[..., None] + col(0.40, 0.36, 0.58) * (1 - warm)[..., None]
    c = mix(air, near, step(0, 0.12, e)); c = mix(c, np.ones_like(c) * mid, step(0.06, 0.42, e)); c = mix(c, np.ones_like(c) * top, step(0.30, 0.95, e))
    high = math.atan(maps.HIGH); far = np.arccos(np.clip(np.cos(off) * np.cos(up) * math.cos(high) + np.sin(up) * math.sin(high), -1, 1))
    c += (np.exp(-(far / 0.50) ** 2) * 0.30 + np.exp(-(far / 0.17) ** 2) * 0.75)[..., None] * col(1.0, 0.58, 0.30)
    # Rows of clouds that run away towards the sun.
    q, q2, q3 = clouds(8, 41, 3.4), clouds(22, 42, 2.0), clouds(5, 43, 1.6)
    veil = step(0.47, 0.70, q * 0.62 + q2 * 0.38) * step(0.05, 0.14, e) * (1 - step(0.55, 0.9, e)) * step(0.30, 0.55, q3)
    under = np.clip(0.35 + (np.roll(q2, -7, 0) - q2) * 4.0, 0, 1)      # the underside faces the sun
    lit = col(1.75, 0.70, 0.52) * (step(-0.35, 1, sun) ** 1.3)[..., None] + col(0.44, 0.30, 0.46) * (1 - 0.7 * step(-0.35, 1, sun))[..., None]
    c = mix(c, lit * (0.55 + 0.75 * under)[..., None] + np.exp(-(far / 0.35) ** 2)[..., None] * col(0.6, 0.35, 0.15), veil * 0.80)
    stars(c, 90, 44, 0.62, veil)
    disk = step(math.radians(1.7), math.radians(1.2), far); c += disk[..., None] * col(3.6, 2.5, 1.5)
    # Woods in the mist, one behind the other.
    for i, (deg, seed, freq) in enumerate((((1.6, 3.6), 45, 60), ((0.7, 2.4), 46, 90))):
        t = ridge(deg, seed, freq, 0.72); inside = step(-0.004, 0.002, t - up) * np.ones_like(a)
        m = mix(np.ones_like(c) * col(0.13, 0.115, 0.19), air, (0.62 - 0.22 * i + 0.35 * step(0.035, 0.0, up)) * np.ones_like(a))
        c = mix(c, m, inside * (0.80 + 0.15 * i))
    return c


if __name__ == '__main__':
    c = np.maximum(globals()[maps.NOW](), 0)
    np.save(os.path.join(WORK, 'sky.npy'), c.astype(np.float32))
    code = np.sqrt(np.clip(c / TOP, 0, 1)) * 255 + np.random.default_rng(1).random((h, w, 1))
    Image.fromarray(np.clip(code, 0, 255).astype(np.uint8), 'RGB').save(os.path.join(OWN, 'Sky.png'), optimize=True)
    # And as the game would show it, to look at.
    calm = c / (1 + c.max(-1, keepdims=True) * 0.30) * 1.12; show = np.where(calm < 0.0031, calm * 12.92, 1.055 * np.clip(calm, 0, 1) ** (1 / 2.4) - 0.055)
    Image.fromarray((np.clip(show, 0, 1) * 255).astype(np.uint8), 'RGB').save(os.path.join(WORK, 'sky.png'))
