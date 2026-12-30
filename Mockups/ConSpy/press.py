"""What's drawn after Blender: python press.py real|toys|manga|pixel, from folk.WORK's renders to <look>_*_done.png there."""
import sys, os
import numpy as np
from PIL import Image
from scipy import ndimage as nd
import folk
W = folk.WORK

def exr(name):
    import OpenEXR
    o = {}
    for p in OpenEXR.File(os.path.join(W, name + '.exr'), separate_channels=True).parts:
        c = {k.split('.')[-1]: v.pixels for k, v in p.channels.items()}; ks = [k for k in ('R', 'G', 'B', 'A', 'X', 'Y', 'Z') if k in c]; o[p.name().split('.')[-1]] = np.stack([c[k] for k in ks], -1).astype(np.float32)
    return o

def srgb(c): c = np.clip(c, 0, 1); return np.where(c < .0031308, c * 12.92, 1.055 * c ** (1 / 2.4) - .055)
def lum(a): return a[..., :3] @ np.array([.3, .59, .11])
def save(a, name): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(W, name))
def load(name): return np.asarray(Image.open(os.path.join(W, name)).convert('RGBA'), float) / 255

def photo(a, phone=False):
    c = a[..., :3]; s = a.shape[1] / 1920; hot = np.clip(c - .82, 0, 1)
    c = c + sum(nd.gaussian_filter(hot, (r * s, r * s, 0)) * k for r, k in ((6, .6), (26, .7), (90, .6)))
    g = lum(c)[..., None]; c = g + (c - g) * .9; c = c * np.array([1.0, .985, .95]) ; c = np.where(c < .5, 2 * c * c * .55 + c * .45, c)
    h, w = g.shape[:2]; y, x = np.mgrid[-1:1:h * 1j, -1:1:w * 1j]; c = c * (1 - .28 * np.clip(x * x * .6 + y * y * .5, 0, 1)[..., None] ** 1.3)
    n = nd.gaussian_filter(np.random.RandomState(1).normal(size=(h, w)), .6); return c + n[..., None] * (.008 if phone else .013)

def toy(a):
    c = a[..., :3]; g = lum(c)[..., None]; c = g + (c - g) * 1.14; hot = np.clip(c - .85, 0, 1); return c + nd.gaussian_filter(hot, (14, 14, 0)) * .5

PAL = np.array([folk.rgb(h) for h in '#0b0a12 #1b1830 #2c2a4a #454a6b #6b7391 #98a3b8 #c9d2dc #fbf7ee #3a1420 #6e1a2c #a8232f #dd3a3a #f56a4f #ff9d6b #ffc99a #ffe6c4 #4a2614 #74401f #a3622c #c98a42 #e6b566 #f7de8c #ffd23c #f7a81f #d97516 #173a2c #1f6b3a #37a046 #7bcf4a #c5ec6a #0e3a56 #15648c #1f94c9 #4cc4ee #a6ecf5 #1d2c78 #2f51c4 #5a83f0 #3b1a66 #6c2fa6 #a05ae0 #d49bf5 #7a1a5c #c23a8c #f26cb0 #ffb0d2 #5a3a34 #8a5e50 #bb8a72 #20222a #373a44 #565a66 #7f838c #b0a893 #d9cdb0'.split()])
def pixels(name, up, dark=(.10, .09, .2)):
    e = exr(name); al = srgb(e['Diffuse Color'][..., :3]); li = srgb(e['Combined'][..., :3]); z = e['Depth'][..., 0]; i = e['Object Index'][..., 0]; a = e['Combined'][..., 3] > .5
    sh = lum(li) / np.maximum(lum(al), .04); em = lum(e['Emission']) > .05; t = np.select([sh < .62, sh < .88], [0, 1], 2)
    c = np.select([(t == 0)[..., None], (t == 1)[..., None]], [al * np.array([.52, .5, .68]), al * np.array([.86, .84, .9])], al * 1.1 + .03); c = np.where(em[..., None], np.maximum(li, al), c)
    edge = np.zeros(z.shape, bool)
    for d in ((0, 1), (1, 1), (0, -1), (1, -1)):
        j, q, b = np.roll(i, d[1], d[0]), np.roll(z, d[1], d[0]), np.roll(a, d[1], d[0]); edge |= (j != i) & (q > z + .45) | (a & ~b)
    c = np.where((edge & a)[..., None], c * .32 + np.array(dark) * .55, c)
    lab = lambda x: np.stack([lum(x) * 1.2, (x[..., 0] - x[..., 1]) * 1.25, (x[..., 2] - (x[..., 0] + x[..., 1]) / 2) * 1.1], -1)
    k = ((lab(c)[..., None, :] - lab(PAL)[None, None]) ** 2).sum(-1).argmin(-1); out = np.dstack([PAL[k], a.astype(float)]); return out.repeat(up, 0).repeat(up, 1)

def screen(shape, cell, ang=45):
    y, x = np.mgrid[0:shape[0], 0:shape[1]]; a = np.radians(ang); u = (x * np.cos(a) + y * np.sin(a)) / cell; v = (-x * np.sin(a) + y * np.cos(a)) / cell; return (np.cos(2 * np.pi * u) + np.cos(2 * np.pi * v)) / 4 + .5

def manga(name, down=2, cell=5.2, far=60.0, colour=False):
    """Ink from where shapes, depths and colours part; greys as printed dots."""
    e = exr(name); al = srgb(e['Diffuse Color'][..., :3]); li = srgb(e['Combined'][..., :3]); z = np.minimum(e['Depth'][..., 0], 400); n = e['Normal']; i = e['Object Index'][..., 0]; a = e['Combined'][..., 3] > .5
    outer = np.zeros(z.shape, bool); inner = outer.copy(); f = np.clip(z / far, 0, 1)
    for ax in (0, 1):
        for s in (1, -1):
            j, q, m, b, k = np.roll(i, s, ax), np.roll(z, s, ax), np.roll(n, s, ax), np.roll(a, s, ax), np.roll(al, s, ax)
            outer |= (j != i) & (q > z + .25 + z * .004) | (a & ~b); inner |= (j == i) & (((m * n).sum(-1) < .55) & (z < far * .8) | (np.abs(lum(k) - lum(al)) > .13) & (z < far) | (q > z + .12) & (z < far * .7))
    w = nd.maximum_filter(outer & (z < far * .55), 3) | (outer & (z < far * 2.2)); w |= nd.maximum_filter(outer & (z < far * .35), 5); line = (w | inner).astype(float)
    sh = lum(li) / np.maximum(lum(al), .04); shade = sh < .6; g = lum(al); em = lum(e['Emission']) > .05
    fade = np.clip((z - far * .6) / (far * 1.6), 0, 1)
    tone = np.clip(g ** .55 * 1.12, 0, 1); tone = np.where(g < .17, np.where((z > 24) & (z < 90) & (g > .1) & ~shade, .4, .0), tone); tone = np.where(shade, tone * .74, tone); tone = np.where(tone > .7, 1, tone); tone = np.where(em, 1, tone); tone = tone + (1 - tone) * fade * .42; tone = np.where(a, tone, 1)
    h, wd = tone.shape[0] // down, tone.shape[1] // down; sm = lambda x: x[:h * down, :wd * down].reshape(h, down, wd, down, *x.shape[2:]).mean((1, 3))
    T, L, A = sm(tone), sm(line * (1 - fade * .75)), sm(a.astype(float))
    if colour:
        c = al * np.where(shade, .68, 1.0)[..., None]; c = np.where(em[..., None], np.maximum(c, li), c); q = np.round(sm(c) * 7) / 7; out = np.clip(sm(c) * .55 + q * .45, 0, 1) * 1.06; out = out * (1 - np.clip(L * 1.25, 0, 1))[..., None] + np.array([.07, .05, .12]) * np.clip(L * 1.25, 0, 1)[..., None]
    else:
        s = screen(T.shape, cell); ink = np.clip((1 - T - s * .98) * cell * 1.1 + .5, 0, 1); ink = np.where(T > .97, 0, np.where(T < .06, 1, ink)); k = np.maximum(ink * .93, np.clip(L * 1.3, 0, 1)); out = np.array([.975, .965, .94]) * (1 - k)[..., None] + np.array([.06, .055, .075]) * k[..., None]
    return np.dstack([out, A])

if __name__ == '__main__':
    for look in sys.argv[1:]:
        for part in ('wide', 'phone', 'five'):
            if look in ('real', 'toys'):
                a = load(f'{look}_{part}.png'); f = photo if look == 'real' else toy; c = np.dstack([np.clip(f(a) if part != 'five' else a[..., :3], 0, 1), a[..., 3]])
            elif look == 'pixel': c = pixels(f'pixel_{part}', {'wide': 3, 'phone': 5, 'five': 4}[part])
            else: c = manga(f'manga_{part}', colour=part != 'wide', far={'wide': 60., 'phone': 200., 'five': 200.}[part])
            save(c, f'{look}_{part}_done.png'); print(look, part, c.shape)
        five = Image.open(os.path.join(W, f'{look}_five_done.png')); w = five.width / 5
        for i, k in enumerate(folk.TARGETS):
            c = five.crop((int(i * w), 0, int(i * w + w), five.height)); c.crop(c.getchannel('A').point(lambda v: 255 * (v > 40)).getbbox()).save(os.path.join(W, f'{look}_{k}.png'))
