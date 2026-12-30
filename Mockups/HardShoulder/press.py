"""python press.py <look>-<moment> ...: what's done after Blender. $WORK/<name>.png becomes <name>_done.png."""
import sys, os, json
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
WORK = os.environ.get('WORK', '/tmp/hardshoulder'); H, W = 1080, 1920
def load(n): return np.asarray(Image.open(os.path.join(WORK, n + '.png')).convert('RGB').resize((W, H), Image.LANCZOS), float) / 255
def save(a, n): Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(WORK, n + '_done.png'))
def blur(a, r): 
    k = max(int(r / 6), 1)
    if k > 1: s = nd.zoom(a, (1 / k, 1 / k) + (1,) * (a.ndim - 2), order=1); s = nd.gaussian_filter(s, (r / k, r / k) + (0,) * (a.ndim - 2)); return nd.zoom(s, (a.shape[0] / s.shape[0], a.shape[1] / s.shape[1]) + (1,) * (a.ndim - 2), order=1)[:a.shape[0], :a.shape[1]]
    return nd.gaussian_filter(a, (r, r) + (0,) * (a.ndim - 2))
lum = lambda a: (a @ np.array([.3, .59, .11]))[..., None]
def noise(r, seed=1): n = nd.gaussian_filter(np.random.RandomState(seed).normal(size=(H, W)), r); return (n / n.std())[..., None]
Y, X = np.mgrid[0:H, 0:W].astype(float)
def vignette(k): return 1 - k * (((X / W - .5) ** 2 + ((Y / H - .5) * .8) ** 2) ** 1.1)[..., None] * 2.4
screen = lambda a, b: 1 - (1 - np.clip(a, 0, 1)) * (1 - np.clip(b, 0, 1))

def streaks(vp, n, seed, l=(30, 170), clear=.24, w=2):
    """Air tearing past, away from where the truck is headed."""
    r = np.random.RandomState(seed); im = Image.new('L', (W, H)); d = ImageDraw.Draw(im)
    for _ in range(n):
        x, y = r.uniform(0, W), r.uniform(0, H); v = np.array([x - vp[0], y - vp[1]]); q = np.hypot(*v)
        if q < clear * W: continue
        u = v / q; k = r.uniform(*l) * min(q / W * 1.6, 1.3); d.line([(x, y), (x + u[0] * k, y + u[1] * k)], fill=int(r.uniform(30, 150)), width=int(r.choice([1, 1, w])))
    return nd.gaussian_filter(np.asarray(im, float) / 255, .8)[..., None]

def summer(n, m, p):
    c = load(n); hot = np.clip(c - .82, 0, 1); c = c + blur(hot, 6) * .5 + blur(hot, 26) * .8 + blur(hot, 90) * .9 * np.array([1.1, .8, .5]); line = nd.gaussian_filter1d(nd.gaussian_filter1d(np.clip(c - 1.02, 0, 1.2), 1.4, 0), 150, 1); c = c + line * np.array([.5, 1.0, 1.7]) * 1.25
    if m == 'climb': c = c + streaks(p['vp'], 340, 3) * .30
    g = lum(c); c = np.where(g < .5, c * (.94 + .06 * g * 2) + np.array([-.012, .012, .022]) * (1 - g * 2), c * np.array([1.03, 1, .94])); c = g + (c - g) * 1.1; c = (c - .5) * 1.02 + .525; save(c * vignette(.4) + noise(.7) * .009, n)

def rain(n, m, p):
    c = load(n); hot = np.clip(c - .6, 0, 1); hal = blur(hot, 30); c = c + blur(hot, 7) * .5 + hal * .8 + blur(hot, 110) * .8 + hal * np.array([.35, .05, .02])
    r = np.random.RandomState(4); layers = []
    for cnt, ln, wd, br in ((1500, (14, 40), 1, 70), (420, (60, 170), 2, 95), (46, (260, 520), 4, 60)):
        im = Image.new('L', (W, H)); d = ImageDraw.Draw(im); s = -.10 if m in ('drive', 'stop') else .55
        if m == 'climb': s = .75
        for _ in range(cnt): x, y, l = r.uniform(-300, W + 300), r.uniform(-200, H), r.uniform(*ln); d.line([(x, y), (x + l * s, y + l)], fill=int(r.uniform(.3, 1) * br), width=wd)
        layers.append(nd.gaussian_filter(np.asarray(im, float) / 255, .6 * wd))
    rn = sum(layers)[..., None]; inside = m in ('drive', 'attack'); 
    if inside: rn = rn * np.clip(1 - np.maximum(Y / H - .55, 0) * 8, 0, 1)[..., None] * .7
    c = c + rn * (np.array([.35, .5, .55]) * .5 + blur(np.clip(c, 0, 1), 26) * 1.3)
    if inside:  # drops on the glass, each a little lens
        gx, gy = np.zeros((H, W)), np.zeros((H, W)); lit = np.zeros((H, W))
        for _ in range(420):
            x, y, q = r.uniform(0, W), r.uniform(0, H * .56), r.uniform(2, 9) ** 1.0; x0, x1, y0, y1 = int(max(x - q, 0)), int(min(x + q + 1, W)), int(max(y - q, 0)), int(min(y + q + 1, H)); u, v = (X[y0:y1, x0:x1] - x) / q, (Y[y0:y1, x0:x1] - y) / q; ins = u * u + v * v < 1; gx[y0:y1, x0:x1][ins] = (-u * 46)[ins]; gy[y0:y1, x0:x1][ins] = (-v * 60)[ins]; lit[y0:y1, x0:x1][ins] = np.clip(v * .28 - .05, -.1, .3)[ins]
        c = np.stack([nd.map_coordinates(c[..., i], [Y + gy, X + gx], order=1, mode='nearest') for i in range(3)], -1) + lit[..., None] * .5
    if m == 'climb': c = c + streaks(p['vp'], 260, 3) * .28
    g = lum(c); c = c + np.array([-.015, .016, .02]) * np.clip(1 - g * 2.4, 0, 1); c = g + (c - g) * 1.16; ghost = np.roll(c, (0, 7), (0, 1)) * .5 + np.roll(c, (0, -7), (0, 1)) * .5; edge = np.clip(np.hypot(X / W - .5, (Y / H - .5) * .7) * 2.4 - .55, 0, .5)[..., None]; c = c * (1 - edge) + ghost * edge; save(c * vignette(.7) + noise(.8, 2) * .024, n)

def kuwahara(c, r, structure=None):
    """Each point takes the calmest of eight wedges around it, which reads as flat brushwork."""
    l = lum(c)[..., 0]; yy, xx = np.mgrid[-r:r + 1, -r:r + 1]; ang = np.arctan2(yy, xx); rad = np.hypot(xx, yy); best = np.zeros_like(c); tot = np.zeros(l.shape)
    from scipy.signal import fftconvolve as fc
    for k in range(8):
        a = np.abs((ang - k * np.pi / 4 + np.pi) % (2 * np.pi) - np.pi); w = np.exp(-(a / .42) ** 2) * np.exp(-(rad / (r * .62)) ** 2) * (rad <= r); w /= w.sum(); pad = lambda q: np.pad(q, r, mode='edge'); mu = np.stack([fc(pad(c[..., i]), w, mode='valid') for i in range(3)], -1); v = np.maximum(fc(pad(l * l), w, mode='valid') - fc(pad(l), w, mode='valid') ** 2, 0); q = 1 / (1 + (255 * np.sqrt(v)) ** 4 * .02 + 1e-6); best += mu * q[..., None]; tot += q
    return best / tot[..., None]

def cover(n, m, p):
    c = load(n); hot = np.clip(c - .75, 0, 1); c = c + blur(hot, 14) * .7 + blur(hot, 70) * .8 * np.array([1.2, .6, .5]); c = np.clip((c - .5) * 1.12 + .53, 0, 1)
    rs = np.random.RandomState(8); wob = [nd.gaussian_filter(rs.normal(size=(H, W)), 7) for _ in range(2)]; wob = [w / w.std() * 1.1 for w in wob]; c = np.stack([nd.map_coordinates(c[..., i], [Y + wob[0], X + wob[1]], order=1, mode='nearest') for i in range(3)], -1)
    big = kuwahara(c, 11); small = kuwahara(c, 5); det = np.clip(nd.gaussian_filter(np.abs(nd.gaussian_laplace(lum(c)[..., 0], 2.4)), 5) * 60, 0, 1)[..., None]; c = big * (1 - det) + small * det
    # bristles run along the forms
    l = nd.gaussian_filter(lum(c)[..., 0], 3); gx, gy = nd.sobel(l, 1), nd.sobel(l, 0); jxx, jyy, jxy = [nd.gaussian_filter(q, 9) for q in (gx * gx, gy * gy, gx * gy)]; th = .5 * np.arctan2(2 * jxy, jxx - jyy) + np.pi / 2; th = np.where(jxx + jyy < 1e-6, .5, th); src = nd.gaussian_filter(rs.normal(size=(H, W)), 1.0); acc = np.zeros((H, W)); dx, dy = np.cos(th), np.sin(th)
    for t in range(-14, 15, 2): acc += nd.map_coordinates(src, [Y + dy * t, X + dx * t], order=1, mode='reflect')
    acc /= acc.std(); relief = np.roll(acc, 1, 0) - acc; c = c * (1 + acc[..., None] * .035) + relief[..., None] * .022
    if m == 'climb': c = screen(c, streaks(p['vp'], 240, 3, (60, 260), .26, 4) * np.array([1, .75, .7]) * .5)
    g = lum(c); c = g + (c - g) * 1.32; c = c * np.array([1.02, .98, 1.03]) + np.array([.02, .008, .03])
    # it has been rented a lot: worn edges, a crease, print grain
    wear = np.minimum.reduce([X, W - X, Y, H - Y]); nn = noise(3, 5)[..., 0] * 5 + noise(14, 6)[..., 0] * 5; worn = np.clip((4 + nn * .45 - wear) / 3, 0, 1); worn = np.maximum(worn, np.clip(1.6 - np.abs(X - W * .965 - Y * .035 + noise(5, 9)[..., 0] * 1.2), 0, 1) * (noise(2, 7)[..., 0] > -.2) * .8); c = c * (1 - worn[..., None]) + np.array([.93, .9, .86]) * worn[..., None]
    save(np.clip(c, 0, 1) * vignette(.4) + noise(.6, 3) * .016, n)

def titles(n, m, p):
    c = load(n); rs = np.random.RandomState(3); wob = [nd.gaussian_filter(rs.normal(size=(H, W)), 4) for _ in range(2)]; wob = [w / w.std() * .9 for w in wob]; c = np.stack([nd.map_coordinates(c[..., i], [Y + wob[0], X + wob[1]], order=1, mode='nearest') for i in range(3)], -1)
    if m == 'climb': s = streaks(p['vp'], 90, 3, (150, 420), .3, 5); c = c * (1 - np.clip(s * 1.6, 0, 1)) + np.array([.95, .91, .81]) * np.clip(s * 1.6, 0, 1)
    fib = noise(.9, 1) * .5 + noise(2.6, 2) * .35 + noise(40, 4) * .4; c = c * (1 + fib * .028); speck = np.clip(noise(1.1, 11) - 3.1, 0, 1); c = c * (1 - speck) + np.array([.95, .91, .82]) * speck; save(c, n)

if __name__ == '__main__':
    for n in sys.argv[1:]: look, m = n.split('-'); globals()[look](n, m, json.load(open(os.path.join(WORK, n + '.json')))); print(n, flush=True)
