"""What happens to a picture after it is rendered: poster printing, watercolour, and the words on the screen."""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy.ndimage import gaussian_filter, sobel, map_coordinates, zoom, maximum_filter, median_filter
HERE = os.path.dirname(os.path.abspath(__file__))
srgb = lambda x: np.where(x < .0031308, x * 12.92, 1.055 * np.clip(x, 1e-6, None) ** (1 / 2.4) - .055)
C = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)


def passes(path):
    import OpenEXR
    ch = {}
    with OpenEXR.File(path, separate_channels=True) as f:
        for part in f.parts:
            for k, c in part.channels.items(): ch[k if '.' in k else (part.name() or '') + '.' + k] = np.nan_to_num(np.asarray(c.pixels, np.float32))
    def get(*names):
        for n in names:
            hit = [k for k in ch if n in k]
            if hit:
                order = 'RGB' if any(k.endswith('.R') for k in hit) else 'XYZ' if any(k.endswith('.X') for k in hit) else None
                if order: return np.stack([ch[next(k for k in hit if k.endswith('.' + o))] for o in order], -1)
                return ch[hit[0]]
        raise KeyError(names, list(ch))
    alb, light = get('Diffuse Color', 'DiffCol'), get('Diffuse Direct', 'DiffDir') + get('Diffuse Indirect', 'DiffInd')
    return dict(alb=srgb(np.clip(alb, 0, 1)), light=light.mean(-1), n=get('Normal'), z=get('Depth', '.Z'))


def noise(shape, cell, seed=0):
    r = np.random.default_rng(seed); h, w = shape; cell = max(2, int(cell))
    return np.clip(zoom(r.random((h // cell + 3, w // cell + 3)), cell, order=3)[:h, :w], 0, 1)
def fbm(shape, cell, seed=0): return sum(noise(shape, cell / 2 ** i, seed + i) / 2 ** (i + 1) for i in range(4))
def soft(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def sky_of(p): return p['z'] > 1e5
def edges(p, k):
    """Where one thing ends and another begins."""
    z = np.log(np.clip(p['z'], .1, 1e4)); e = np.zeros(z.shape, np.float32)
    lap = np.abs(np.roll(z, k, 0) + np.roll(z, -k, 0) - 2 * z) + np.abs(np.roll(z, k, 1) + np.roll(z, -k, 1) - 2 * z)
    e = soft(lap, .02, .05)
    n = sum(np.abs(np.roll(p['n'], k, a) - p['n']).sum(-1) for a in (0, 1)); a = sum(np.abs(np.roll(p['alb'], k, a) - p['alb']).sum(-1) for a in (0, 1))
    return e, soft(n, .7, 1.3), soft(a, .28, .55)


def poster(p, s):
    """A 1950s travel poster: flat inks, three tones of light, late sun."""
    alb, L = p['alb'], p['light']; h, w = L.shape
    L = median_filter(L, max(3, int(3 * s) | 1)); lit = soft(L, .44, .54); hot = soft(L, 1.36, 1.44)
    sat = alb.mean(-1, keepdims=True); a = np.clip(sat + (alb - sat) * 1.18, 0, 1)
    a = np.round(a * 9) / 9 * .55 + a * .45
    shade = a * C('#6a5a9e') * 1.02 + C('#1c1f55') * .17
    sun = np.clip(a * C('#ffe9bd') * 1.06 + .015, 0, 1)
    im = shade + (sun - shade) * lit[..., None]; im += (np.clip(sun * 1.10 + C('#ffd890') * .06, 0, 1) - im) * hot[..., None] * .7
    y, x = np.mgrid[:h, :w] / h
    k = sky_of(p)
    top = C('#f2a65a') + (C('#fbd891') - C('#f2a65a')) * soft(y, 0, .16)[..., None]
    if k.any():
        hz = np.where(k)[0].max() / h; r = np.hypot(x - 1.21, (y - hz) * 1.0)
        for i, q in enumerate((.42, .30, .20)): top = np.where((r < q)[..., None], C(('#f6b566', '#f9c679', '#fde3a4')[i]), top)
        top = np.where((r < .105)[..., None], C('#fff6d8'), top)
        ang = (np.arctan2(y - hz, x - 1.21) * 14 / np.pi) % 1; top = np.where(((ang < .5) & (r > .42))[..., None], top * .955, top)
        im = np.where(k[..., None], top, im)
    far = soft(p['z'], 45, 140)[..., None] * ~k[..., None]; im = im * (1 - .45 * far) + C('#e9a673') * .45 * far
    g = np.random.default_rng(1).normal(0, 1, (h, w)); g = gaussian_filter(g, .8); g /= g.std()
    im *= 1 + .022 * g[..., None]; im = im * (1 - .06 * (fbm((h, w), 160 * s, 4)[..., None] > .55))
    return np.clip(im, 0, 1)


def paint(p, s):
    """A picture book: watercolour on rough paper, a loose brown pen line."""
    alb, L = p['alb'], p['light']; h, w = L.shape
    wx, wy = (fbm((h, w), 34 * s, 2) - .47) * 11 * s, (fbm((h, w), 34 * s, 9) - .47) * 11 * s
    yy, xx = np.mgrid[:h, :w].astype(np.float32)
    warp = lambda a, k=1: np.stack([map_coordinates(a[..., i], [yy + wy * k, xx + wx * k], order=1, mode='nearest') for i in range(a.shape[-1])], -1) if a.ndim == 3 else map_coordinates(a, [yy + wy * k, xx + wx * k], order=1, mode='nearest')
    k = sky_of(p); y = yy / h
    cloud = fbm((h, w), 210 * s, 21); blue = C('#8fcbe4') + (C('#dff0ee') - C('#8fcbe4')) * soft(y, 0, .30)[..., None]
    skyc = blue + (1 - blue) * soft(cloud, .50, .62)[..., None]
    a = np.where(k[..., None], skyc, alb); L = np.where(k, 1.2, L)
    a = warp(gaussian_filter(a, (1.1 * s, 1.1 * s, 0))); l = warp(gaussian_filter(L, 1.3 * s))
    far = soft(p['z'], 35, 130)[..., None] * ~k[..., None]; a = a * (1 - .4 * far) + C('#cfe6ea') * .4 * far
    lit = soft(l, .52, .72); glow = soft(l, 1.15, 1.32)
    wash = 1 - (1 - a) * .86
    im = wash * (1 - (1 - C('#8f93c8')) * (1 - lit)[..., None] * .78); im = im + (1 - im) * glow[..., None] * .22
    # pigment pools at the edge of a wash, and settles in the paper
    q = im.mean(-1); pool = np.clip(gaussian_filter(q, 5 * s) - q, -.2, .2); im -= np.clip(pool, 0, 1)[..., None] * .55
    bloom = fbm((h, w), 120 * s, 5) - .47; im = 1 - (1 - im) * (1 + .62 * bloom[..., None])
    paper = gaussian_filter(np.random.default_rng(3).normal(0, 1, (h, w)), 1.1 * s); paper /= paper.std(); im = 1 - (1 - im) * (1 + .075 * paper[..., None])
    d, n, c = edges(p, max(1, round(1.2 * s))); near = p['z'] < 14; ink = np.clip(d + .6 * n * near + .4 * c * near, 0, 1) * (p['z'] < 24)
    ink = warp(gaussian_filter(ink, .75 * s), .35); ink = np.clip(ink * 1.25, 0, 1) * (.55 + .55 * soft(fbm((h, w), 50 * s, 31), .32, .6))
    im = im * (1 - .84 * np.clip(ink, 0, 1)[..., None]) + C('#4a2f2a') * .84 * np.clip(ink, 0, 1)[..., None]
    m = 26 * s; e = np.minimum(np.minimum(xx, w - xx), np.minimum(yy, h - yy)) + (fbm((h, w), 70 * s, 12) - .47) * 34 * s
    f = soft(e, m * .75, m)[..., None]; return np.clip(im * f + C('#fbf7ec') * (1 + .012 * paper[..., None]) * (1 - f), 0, 1)


STYLES = dict(poster=poster, paint=paint)

LOOK = dict(toy=dict(font='LilitaOne-Regular', ink='#17324d', card='#ffffff', blue='#1b78e0', red='#e8372f', pick='#ffd23a', bar='#d5dde4', round=26, up=0),
            poster=dict(font='Limelight-Regular', ink='#2a2350', card='#fdeec6', blue='#1f5fa8', red='#d13a26', pick='#f3b13c', bar='#dcc8a6', round=0, up=0),
            paint=dict(font='CaveatBrush-Regular', ink='#4a2f2a', card='#fdf9ee', blue='#2f7fb8', red='#cf4b3a', pick='#f0b93e', bar='#e2dac8', round=16, up=0))


def hud(im, name, shot, spot, s):
    if shot != 'game': return im
    k = LOOK[name]; q = 2; W, H = im.size; lay = Image.new('RGBA', (W * q, H * q)); d = ImageDraw.Draw(lay); u = s * q
    F = lambda z: ImageFont.truetype(f"{HERE}/fonts/{k['font']}.ttf", int(z * u))
    def card(x, y, w, h, fill, line=None, r=None):
        r = k['round'] if r is None else r; box = (x * u, y * u, (x + w) * u, (y + h) * u)
        if name == 'toy': d.rounded_rectangle((box[0], box[1] + 5 * u, box[2], box[3] + 5 * u), r * u, fill=(10, 40, 70, 70))
        d.rounded_rectangle(box, r * u, fill=fill, outline=line, width=int((4 if name != 'paint' else 3) * u))
    def words(x, y, t, z, col, a='mm'): d.text((x * u, y * u), t, font=F(z), fill=col, anchor=a)
    edge = None if name == 'toy' else k['ink']
    for side, col, who, full, x in ((0, k['blue'], 'You', 62, 48), (1, k['red'], 'Rival', 44, 1920 - 48 - 470)):
        card(x, 42, 470, 92, k['card'], edge)
        bx = x + 128; words(x + 66, 88, who, 36, col)
        d.rounded_rectangle((bx * u, 64 * u, (bx + 210) * u, 112 * u), min(k['round'], 24) * u, fill=k['bar']); d.rounded_rectangle((bx * u, 64 * u, (bx + 210 * full / 100) * u, 112 * u), min(k['round'], 24) * u, fill=col)
        words(x + 402, 88, f'{full} L', 42, k['ink'])
    card(960 - 98, 34, 196, 108, k['ink'] if name != 'paint' else k['card'], None if name != 'paint' else k['ink']); words(960, 89, '1:24', 68, k['card'] if name != 'paint' else k['ink'])
    # what you carry, and how much is still in it
    card(960 - 310, 962, 620, 84, k['card'], edge); words(960 - 284, 1004, 'Goldfish bowl', 36, k['ink'], 'lm')
    d.rounded_rectangle(((960 + 3) * u, 984 * u, (960 + 153) * u, 1024 * u), min(k['round'], 20) * u, fill=k['bar']); d.rounded_rectangle(((960 + 3) * u, 984 * u, (960 + 3 + 150 * .7) * u, 1024 * u), min(k['round'], 20) * u, fill=k['blue']); words(960 + 290, 1004, '7 / 10 L', 32, k['ink'], 'rm')
    t = 'Wellies 12 L'; wide = d.textlength(t, font=F(28)) / u + 86; x, y = (v / s for v in spot(.55, -2.5, .98)); x -= wide / 2
    card(x, y - 66, wide, 60, k['card'], edge, min(k['round'], 18))
    d.rounded_rectangle(((x + 12) * u, (y - 57) * u, (x + 54) * u, (y - 15) * u), 9 * u, fill=k['pick'], outline=k['ink'], width=int(3 * u)); words(x + 33, y - 36, 'E', 30, k['ink']); words(x + 66, y - 36, t, 28, k['ink'], 'lm')
    lay = lay.resize((W, H), Image.LANCZOS); im = im.convert('RGBA'); im.alpha_composite(lay); return im.convert('RGB')
