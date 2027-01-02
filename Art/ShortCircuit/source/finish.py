"""What goes on top of the rendered picture: the few words on the screen, and the arcade's pixels."""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
from scipy.ndimage import gaussian_filter, median_filter
HERE = os.path.dirname(os.path.abspath(__file__)); fonts = {}


def font(name, size):
    if name not in fonts: fonts[name] = next(os.path.join(d, x) for d, _, fs in os.walk(os.path.join(HERE, '../../..')) if '.git' not in d for x in fs if x.startswith(name) and x.endswith('.ttf'))
    return ImageFont.truetype(fonts[name], int(size))


def pixels(path):
    import OpenEXR
    ch = {}
    with OpenEXR.File(path, separate_channels=True) as f:
        for part in f.parts:
            for k, c in part.channels.items(): ch[k if '.' in k else (part.name() or '') + '.' + k] = np.nan_to_num(np.asarray(c.pixels, np.float32))
    def get(*names):
        for n in names:
            hit = [k for k in ch if n in k]
            if hit: return np.stack([ch[next(k for k in hit if k.endswith('.' + o))] for o in 'RGB'], -1) if any(k.endswith('.R') for k in hit) else ch[hit[0]]
    a = np.clip(get('Diffuse Color', 'DiffCol'), 0, 1) ** (1 / 2.2); L = (get('Diffuse Direct', 'DiffDir') + get('Diffuse Indirect', 'DiffInd')).mean(-1); z = get('Depth', '.Z'); z = np.where(z > 1e4, 60, z)
    L = median_filter(L, 3) * .5 + L * .5; y, x = np.mgrid[:a.shape[0], :a.shape[1]]; by = np.array([[0, 2], [3, 1]])[y % 2, x % 2] / 4 - .375; l = L / np.percentile(L, 80) + by * .10
    tone = np.where(l < .62, .58, np.where(l < .90, .84, np.where(l < 1.12, 1, 1.14)))[..., None]; im = a * tone; im = np.where(l[..., None] < .62, im * (.86, .88, 1.22), im); im = np.clip(im + (a.sum(-1, keepdims=True) < .06) * .02, 0, 1)
    im = np.round((im + by[..., None] * .015) * 9) / 9; e = np.zeros(z.shape, bool)
    for ax, d in ((0, 1), (0, -1), (1, 1), (1, -1)): e |= np.roll(z, d, ax) - z < -.42
    im = np.where(e[..., None], im * .30, im); return Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8)).resize((1920, 1080), Image.NEAREST)


LOOK = dict(rug=dict(font='LilitaOne', card='#fffaf0', ink='#26324d', blue='#1f6fe0', red='#e2382c', round=24), dirt=dict(font='BarlowCondensed', card='#f3e8cf', ink='#2a231c', blue='#1c5fc4', red='#c8301f', round=5),
            chalk=dict(font='CaveatBrush', card=None, ink='#f4f2ea', blue='#7cc4f6', red='#f79a9a', round=0), arcade=dict(font='PressStart2P', card='#101024', ink='#ffffff', blue='#4aa0ff', red='#ff5a48', round=0), pick=dict(font='LilitaOne', card='#fffaf0', ink='#26324d', blue='#1f6fe0', red='#e2382c', round=24))


def hud(im, name, spots):
    k = LOOK[name]; pix = name == 'arcade'; q = 1 if pix else 2; W, H = im.size; u = q * W / 1920; lay = Image.new('RGBA', (W * q, H * q)); d = ImageDraw.Draw(lay)
    if pix: d.fontmode = '1'
    size = dict(BarlowCondensed=1.22, CaveatBrush=1.4, PressStart2P=.72).get(k['font'], 1); F = lambda z: font(k['font'], round(z * size / 8) * 8 * u if pix else z * size * u)
    def words(x, y, t, z, c, a='mm'):
        if pix or name == 'chalk': d.text(((x + 4) * u, (y + 4) * u), t, font=F(z), fill='#101024' if pix else (20, 22, 28, 110), anchor=a)
        d.text((x * u, y * u), t, font=F(z), fill=c, anchor=a)
    def card(x, y, w, h, c=None, r=None):
        c = c or k['card']
        if c is None: return
        r = k['round'] if r is None else r; b = [x * u, y * u, (x + w) * u, (y + h) * u]
        if pix: d.rectangle(b, fill='#ffffff'); d.rectangle((b[0] + 4, b[1] + 4, b[2] - 4, b[3] - 4), fill=c); return
        d.rounded_rectangle((b[0], b[1] + 5 * u, b[2], b[3] + 5 * u), r * u, fill=(20, 20, 30, 80)); d.rounded_rectangle(b, r * u, fill=c)
    def tag(x, y, t, c):
        w = d.textlength(t, font=F(26)) / u + 30; a = c if name != 'chalk' else {'#7cc4f6': '#2273c4', '#f79a9a': '#c93a3a'}[c]
        if pix: x, y = round(x / 4) * 4, round(y / 4) * 4; words(x, y - 40, t, 24, c); [d.rectangle((x - 4 * i, y - 8 - 4 * i, x + 4 * i + 3, y - 5 - 4 * i), fill=c) for i in range(4)]; return
        d.polygon([((x - 11) * u, (y - 18) * u), ((x + 11) * u, (y - 18) * u), (x * u, y * u)], fill=a); d.rounded_rectangle(((x - w / 2) * u, (y - 58) * u, (x + w / 2) * u, (y - 16) * u), min(18, max(k['round'], 5)) * u, fill=a); words(x, y - 37, t, 26, '#ffffff')
    if name == 'pick':
        words(960, 72, 'Pick your car', 78, '#ffffff')
        for x, c, n, say, bars in ((365, k['blue'], 'Buggy', 'Lands every jump', (4, 3, 2)), (960, k['red'], 'Monster truck', 'Shoves hardest', (2, 4, 5)), (1555, None, 'Rally car', 'Fastest flat out', (5, 2, 3))):
            card(x - 235, 742, 470, 262); words(x, 786, n, 46, k['ink']); words(x, 832, say, 26, '#6b7488')
            if c: d.rounded_rectangle(((x - 235) * u, 742 * u, (x + 235) * u, 1004 * u), 24 * u, outline=c, width=int(7 * u))
            for i, (s, b) in enumerate(zip(('Speed', 'Grip', 'Weight'), bars)):
                y = 880 + i * 42; words(x - 190, y, s, 27, k['ink'], 'lm'); [d.rounded_rectangle(((x - 60 + 52 * j) * u, (y - 11) * u, (x - 16 + 52 * j) * u, (y + 11) * u), 7 * u, fill=(c or '#e6a81c') if j < b else '#e2dccd') for j in range(5)]
        for (n, (x, y)), c in zip(spots.items(), (k['blue'], k['red'])): tag(x, y, n + (' - ready' if n == 'Rival' else ''), c)
        for x, key, t in ((790, 'A D', 'Choose'), (1010, 'Enter', 'Ready')): w = d.textlength(key, font=F(26)) / u + 28; d.rounded_rectangle((x * u, 1026 * u, (x + w) * u, 1066 * u), 9 * u, fill='#ffd23a'); words(x + w / 2, 1046, key, 26, k['ink']); words(x + w + 12, 1046, t, 28, '#ffffff', 'lm')
    else:
        for x, a, c, n, lap in ((44, 1, k['blue'], 'You', 'Lap 2/3'), (1920 - 44 - 380, 1, k['red'], 'Rival', 'Lap 2/3')):
            card(x, 36, 380, 84); n, lap = (n.upper(), lap.upper()) if pix else (n, lap); lap = lap[4:] if pix else lap; words(x + 26, 79, n, 40, c, 'lm'); words(x + 354, 79, lap, 36 if not pix else 32, k['ink'], 'rm')
            if name == 'dirt': d.rectangle((x * u, 36 * u, (x + 10) * u, 120 * u), fill=c)
            if name == 'chalk': X = np.linspace(x + 20, x + 360, 30); [d.line([(v * u, (112 + 3 * np.sin(v * .05 + j) + 3 * j) * u) for v in X], fill=c, width=int(5 * u)) for j in range(2)]
        card(960 - 105, 30, 210, 96, k['ink'] if k['card'] and not pix else None); words(960, 79, '1st', 62, '#ffffff' if name not in ('chalk',) else '#fbe05e') if not pix else words(960, 79, '1ST', 48, '#ffe14a')
        if name == 'chalk':
            a = np.asarray(lay).copy(); g = gaussian_filter(np.random.default_rng(1).normal(0, 1, a.shape[:2]), 1.5); g /= g.std(); a[..., 3] = (a[..., 3] * np.clip(1.0 + .42 * np.minimum(g, 0) * 1.3, .12, 1)).astype(np.uint8); lay = Image.fromarray(a); d = ImageDraw.Draw(lay)
        for (n, (x, y)), c in zip(spots.items(), (k['blue'], k['red'])): tag(x, y, n.upper() if pix else n, c)
    if q > 1: lay = lay.resize((W, H), Image.LANCZOS)
    im = im.convert('RGBA'); im.alpha_composite(lay); return im.convert('RGB')
