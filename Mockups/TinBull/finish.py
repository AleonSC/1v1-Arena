"""python finish.py shot ...   work/<shot>.png and its HUD become pictures/<shot>.jpg, as an old film coloured by hand (from Moon Race)"""
import sys, os
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter as blur, map_coordinates
HERE = os.path.dirname(os.path.abspath(__file__)); W = os.path.join(HERE, 'work'); OUT = os.path.join(HERE, 'pictures')
def load(p): return np.asarray(Image.open(p).convert('RGB').resize((1920, 1080), Image.LANCZOS)).astype(float) / 255
def lum(a): return a @ (.3, .59, .11)
def over(a, h): k = h[..., 3:] / 255; return a * (1 - k) + h[..., :3] / 255 * k
def soft(a, s): return np.stack([blur(a[..., i], s) for i in range(3)], -1)
def vignette(k, p=2.4): y, x = np.mgrid[-1:1:1080j, -1:1:1920j]; return (1 - k * np.clip((np.abs(x) ** p + np.abs(y) ** p) / 2, 0, 1))[..., None]
def grain(rnd, s, k): return blur(rnd.normal(size=(1080, 1920)), s) * k / (.28 / max(s, .3) if s > .3 else 1)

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

if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    for name in sys.argv[1:]:
        rnd = np.random.RandomState(sum(map(ord, name))); f = os.path.join(W, name + '.png'); a = load(f) if os.path.exists(f) else np.zeros((1080, 1920, 3)) + .012
        h = np.asarray(Image.open(os.path.join(W, name + '-hud.png')).convert('RGBA')).astype(float)
        Image.fromarray((np.clip(film(a, h, rnd), 0, 1) * 255 + .5).astype('uint8')).save(os.path.join(OUT, name + '.jpg'), quality=90, subsampling=0)
