"""python finish.py apollo|film|card|bit land|dig|lift   work/<look>-<shot> and its HUD become pictures/<look>-<shot>.jpg"""
import sys, os
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as blur, zoom, map_coordinates
HERE = os.path.dirname(os.path.abspath(__file__)); W = os.path.join(HERE, 'work'); OUT = os.path.join(HERE, 'pictures')
def load(p): return np.asarray(Image.open(p).convert('RGB').resize((1920, 1080), Image.LANCZOS)).astype(float) / 255
def lum(a): return a @ (.3, .59, .11)
def over(a, h): k = h[..., 3:] / 255; return a * (1 - k) + h[..., :3] / 255 * k
def soft(a, s): return np.stack([blur(a[..., i], s) for i in range(3)], -1)
def vignette(k, p=2.4): y, x = np.mgrid[-1:1:1080j, -1:1:1920j]; return (1 - k * np.clip((np.abs(x) ** p + np.abs(y) ** p) / 2, 0, 1))[..., None]
def grain(rnd, s, k): return blur(rnd.normal(size=(1080, 1920)), s) * k / (.28 / max(s, .3) if s > .3 else 1)

def apollo(a, h, rnd):
    g = soft(np.clip(a - .75, 0, 1), 16) * (.9, .55, .3); a = a + g * .5                                     # glow round the brightest
    a = a ** .93; t = lum(a)[..., None]; a = a + (1 - t) ** 3 * np.array((.006, .018, .034)) + t * t * np.array((.03, .012, -.03)); a = np.clip(a, 0, 1); a = a * a * (3 - 2 * a) * .35 + a * .65
    a = a * vignette(.3) + np.stack([grain(rnd, .8, .018) + grain(rnd, .6, .008) for _ in 'rgb'], -1) * (.6 + .4 * (1 - t))
    for x in range(192, 1920, 384):                                                                          # the crosses on the camera's glass plate
        for y in range(156, 1080, 384): a[y - 11:y + 12, x:x + 2] = a[y - 11:y + 12, x:x + 2] * .35 + .02; a[y:y + 2, x - 11:x + 12] = a[y:y + 2, x - 11:x + 12] * .35 + .02
    return over(a, h)

def film(a, h, rnd):
    a = over(a, h); y, x = np.mgrid[:1080, :1920].astype(float); wob = lambda s: blur(rnd.normal(size=(1080 // 40 + 2, 1920 // 40 + 2)), 1.0)
    g = soft(a, 1.0); t = lum(g); t = np.clip((t - .05) * 1.3, 0, 1) ** .98; t = t + blur(np.clip(t - .55, 0, 1), 14) * .5
    base = np.stack([t ** .92 * 1.0, t ** 1.02 * .95, t ** 1.18 * .82], -1) * .97 + np.array((.045, .038, .032))
    mx, mn = a.max(-1), a.min(-1); sat = (mx - mn) / (mx + .02); hue = a / (mx[..., None] + .02); m = np.clip((sat - .24) * 3.4, 0, 1)                      # only strong colours were tinted
    n = np.kron(rnd.normal(size=(27, 48)), np.ones((40, 40))); n = blur(n, 30) * 9; dx, dy = 5 + n, 3 + np.roll(n, 400, 1)
    hue = np.stack([blur(hue[..., i] * m, 5) for i in range(3)], -1); m = blur(m, 5); hue = np.stack([map_coordinates(hue[..., i], (y + dy, x + dx), order=1, mode='nearest') for i in range(3)], -1); m = np.clip(map_coordinates(m, (y + dy, x + dx), order=1, mode='nearest'), 0, 1)[..., None]
    wash = np.clip(1 + blur(rnd.normal(size=(1080, 1920)), 22) * 6, .6, 1.25)[..., None]; col = hue / np.maximum(m, .05); k = m * .85 * wash; out = base * (1 - k) + base ** .8 * (col * 1.18) * k
    out = out * vignette(.6, 2.2) * (1 + blur(rnd.normal(size=1920), 60) * .5)[None, :, None]; out += (grain(rnd, .9, .02) + grain(rnd, 2.2, .008))[..., None]
    for _ in range(5): c = rnd.randint(1920); s = np.cumsum(rnd.normal(size=1080)) * .05; p = (c + s).astype(int) % 1920; o = rnd.uniform(.05, .16); b0, b1 = sorted(rnd.randint(0, 1080, 2)); out[np.arange(b0, b1), p[b0:b1]] += o
    for _ in range(26):
        cx, cy, r, q = rnd.randint(1920), rnd.randint(1080), rnd.uniform(1.5, 5), rnd.uniform(0, 3); ys, xs = slice(max(cy - 12, 0), cy + 12), slice(max(cx - 12, 0), cx + 12); u, v = x[ys, xs] - cx, y[ys, xs] - cy; d = np.hypot(u * np.cos(q) + v * np.sin(q), (v * np.cos(q) - u * np.sin(q)) * rnd.uniform(1, 2.5)); out[ys, xs] += (rnd.choice((-.5, .4)) * np.clip(r - d, 0, 1))[..., None]
    e = np.maximum(np.abs(x - 960) / 960, 0); d = np.minimum(np.minimum(x, 1919 - x), np.minimum(y, 1079 - y)); cx, cy = np.maximum(46 - np.minimum(x, 1919 - x), 0), np.maximum(46 - np.minimum(y, 1079 - y), 0); edge = np.clip((46 - np.hypot(cx, cy)) / 2.5 - 2 + blur(rnd.normal(size=(1080, 1920)), 6) * 6, 0, 1); return out * edge[..., None]

def card(a, h, rnd):
    a = a + soft(np.clip(a - .7, 0, 1), 18) * .55; t = lum(a)[..., None]; a = a * (1.04, 1.0, .95); a = a * vignette(.35); return over(a + grain(rnd, .8, .006)[..., None], h)

BAYER = np.array([[0]])
for _ in range(3): BAYER = np.block([[4 * BAYER, 4 * BAYER + 2], [4 * BAYER + 3, 4 * BAYER + 1]])
def bit(name, h, rnd):
    import OpenEXR
    ch = {}
    for part in OpenEXR.File(os.path.join(W, name + '.exr'), separate_channels=True).parts:
        for k, c in part.channels.items(): ch[k.split('.', 1)[-1] if k.count('.') > 1 else k] = np.asarray(c.pixels)
    get = lambda *e: next(v for k, v in ch.items() if any(k.endswith(x) for x in e))
    c = np.stack([next(v for k, v in ch.items() if k.endswith('Combined.' + q)) for q in 'RGB'], -1); n = np.stack([next(v for k, v in ch.items() if k.endswith('Normal.' + q)) for q in 'XYZ'], -1); z = np.minimum(get('Depth.Z', 'Depth.V'), 2000); ob = np.round(get('Object Index.X', 'Object Index.V', 'IndexOB.X')); ma = np.round(get('Material Index.X', 'Material Index.V', 'IndexMA.X'))
    l = np.clip(lum(c), 0, None); l = l / (l + .42) * 1.32; l = np.clip(l, 0, 1) ** .95; H, WW = l.shape; sky = z > 1500
    l = np.clip(l + .9 * (l - blur(l, 5)), 0, 1)
    l = np.where(ob == 1, np.where(z > 90, l * .8, l ** 1.55 * .95), l); l = np.where(ob == 2, l * 1.25, l)
    b = (np.tile(BAYER, (H // 8 + 1, WW // 8 + 1))[:H, :WW] + .5) / 64; on = l > b * .92 + .05
    def step(f): return np.maximum(np.abs(f - np.roll(f, 1, 0)), np.abs(f - np.roll(f, 1, 1)))
    dz = step(np.log(z + .1)); cr = np.maximum((1 - (n * np.roll(n, 1, 0)).sum(-1)), (1 - (n * np.roll(n, 1, 1)).sum(-1))); thing = (ob != 1) & (ob != 2) & ~sky
    line = (dz > .09) | (cr > .32) & thing | (step(ma) > 0) & thing; line[0] = line[:, 0] = False; dark = blur(l, 2.0) < .36
    on = np.where(line, dark, on); stars = (rnd.random((H, WW)) > .9985) & sky & (l < .1); on |= stars
    ink, paper = np.array((17, 17, 22)), np.array((236, 232, 218)); acc = {1: (74, 144, 255), 2: (255, 84, 66), 3: (255, 200, 56)}; out = np.where(on[..., None], paper, ink)
    for i, col in acc.items():
        m = ma == i; fill = m & ((l > b * .5) | (i == 3)); out[m] = ink; out[fill] = col
    if h.shape[0] != 360: h = np.asarray(Image.fromarray(h.astype('uint8')).resize((640, 360), Image.NEAREST)).astype(float)
    k = h[..., 3] > 127; pal = np.array(((17, 17, 22), (236, 232, 218), *acc.values())); q = h[k][:, :3]; d = ((q[:, None] - pal[None]) ** 2).sum(-1) ** .5; d[:, 2:] += np.where(d[:, 2:] < 70, 0, 999); out[k] = pal[d.argmin(1)]; return np.kron(out, np.ones((3, 3, 1))) / 255

if __name__ == '__main__':
    look, shot = sys.argv[1:3]; name = f'{look}-{shot}'; os.makedirs(OUT, exist_ok=True); rnd = np.random.RandomState(len(shot) * 7 + 1); f = os.path.join(W, name + '-hud.png'); h = np.asarray(Image.open(f).convert('RGBA')).astype(float) if os.path.exists(f) else np.zeros((1080, 1920, 4))
    a = bit(name, h, rnd) if look == 'bit' else globals()[look](load(os.path.join(W, name + '.png')), h, rnd)
    Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('uint8')).save(os.path.join(OUT, name + '.jpg'), quality=90, subsampling=0)
