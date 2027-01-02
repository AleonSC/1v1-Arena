"""python pack.py: play.py's renders with the film on them, into pictures.js for index.html. What changes in a room is a patch with soft edges, only where it's different."""
import sys, os, json, io, base64, glob
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.path.join(os.environ.get('PRONE_WORK', '/tmp/prone'), 'play')
import numpy as np, OpenEXR
from scipy import ndimage as nd
from PIL import Image
ROOMS = ['bath', 'bed', 'kitchen', 'hall']; GAIN = {'bath': 1.35, 'bed': 2.0, 'kitchen': 1.6, 'hall': 2.1}

def load(n):
    c = OpenEXR.File(os.path.join(WORK, n + '.exr')).parts[0].channels; k = [q for q in c if c[q].pixels.ndim == 3]; return (c[k[0]].pixels if k else np.stack([c[q].pixels for q in 'RGB'], -1))[..., :3].astype(np.float32) * GAIN[n.split('-')[0]]
def blur(a, s):
    f = max(1, int(s / 5)); h, w = a.shape[0] // f * f, a.shape[1] // f * f; b = a[:h, :w].reshape(h // f, f, w // f, f, 3).mean((1, 3)) if f > 1 else a; b = nd.gaussian_filter(b, (s / f, s / f, 0)); return np.stack([np.asarray(Image.fromarray(b[..., i]).resize((a.shape[1], a.shape[0]), Image.BICUBIC)) for i in range(3)], -1) if f > 1 else b
def look(c):
    hot = np.clip(c - .7, 0, 1.6); c = c + sum(blur(hot, r) * a for r, a in ((4, .25), (22, .22), (90, .30))); c = (c / (1 + c * .30)) ** (1 / 2.2); g = (c @ np.array([.3, .59, .11], np.float32))[..., None]; c = c + np.array([-.012, .006, .016], np.float32) * (1 - np.clip(g * 2.4, 0, 1)); c = np.clip(c, 0, 1); return c + .20 * c * (1 - c) * (2 * c - 1) * 2
def webp(c, q, a=None):
    b = io.BytesIO(); d = np.random.RandomState(1).random(c.shape[:2])[..., None]; p = (np.clip(c, 0, 1) * 255 + d).clip(0, 255).astype(np.uint8); p = p if a is None else np.dstack([p, (np.clip(a, 0, 1) * 255).astype(np.uint8)]); Image.fromarray(p).save(b, 'WEBP', quality=q, method=5); return base64.b64encode(b.getvalue()).decode()

base = {}
def patch(n, under):
    x0, y0, x1, y1 = json.load(open(os.path.join(WORK, n + '.json'))); raw, plain = base[under]; p = load(n); assert p.shape[:2] == (y1 - y0, x1 - x0), (n, p.shape); H, W = raw.shape[:2]; m = np.ones(p.shape[:2], np.float32); r, k, t = (n.split('-') + [''])[:3]; f = os.path.join(WORK, f'{r}-{k}-spots.json'); things = json.load(open(f))['things'] if os.path.exists(f) else {}
    # its light reaches further than the thing itself: fade out over all the room there is round it
    b = things.get(t); w = [34] * 4 if not b else [int(np.clip(v * .9, 34, 170)) for v in (min(q[0] for q in b) - x0, x1 - max(q[2] for q in b), min(q[1] for q in b) - y0, y1 - max(q[3] for q in b))]; up = lambda e: (lambda q: q * q * (3 - 2 * q))(np.arange(e) / e)
    if x0 > 0: m[:, :w[0]] *= up(w[0])
    if x1 < W: m[:, -w[1]:] *= up(w[1])[::-1]
    if y0 > 0: m[:w[2]] *= up(w[2])[:, None]
    if y1 < H: m[-w[3]:] *= up(w[3])[::-1][:, None]
    P = 130; X0, Y0, X1, Y1 = max(0, x0 - P), max(0, y0 - P), min(W, x1 + P), min(H, y1 + P); c = raw[Y0:Y1, X0:X1].copy(); s = (slice(y0 - Y0, y1 - Y0), slice(x0 - X0, x1 - X0)); c[s] = c[s] * (1 - m[..., None]) + p * m[..., None]; c = look(c)[s]; d = np.abs(c - plain[y0:y1, x0:x1]).max(-1); d = nd.gaussian_filter(nd.maximum_filter(nd.gaussian_filter(d, 1.2), 7), 3); a = np.clip((d - .018) / .030, 0, 1) * np.clip(m * 1.5, 0, 1)
    ys, xs = np.where(a > .02); b = [int(xs.min()), int(ys.min()), int(xs.max()) + 1, int(ys.max()) + 1]; return {'at': [x0 + b[0], y0 + b[1]], 'data': webp(c[b[1]:b[3], b[0]:b[2]], 86, a[b[1]:b[3], b[0]:b[2]])}

def whole(n): raw = load(n); base[n] = (raw, look(raw)); return {'data': webp(base[n][1], 87)}
def hand(i):
    im = Image.open(os.path.join(WORK, f'hand{i}.png')); a = np.asarray(im, np.float32) / 255; u, v = json.load(open(os.path.join(WORK, f'hand{i}.json'))); y, x = np.mgrid[0:900, 0:900]; d = np.hypot(x - u, y - v); a = a.copy(); a[..., 3] *= np.clip((690 - d) / 260, 0, 1) ** .8; e = np.minimum(899 - x, 899 - y) / 90; a[..., 3] *= np.clip(e, 0, 1); return {'at': [u, v], 'data': webp(a[..., :3] * 1.05, 88, a[..., 3])}

if __name__ == '__main__':
    have = [os.path.basename(f)[:-4] for f in glob.glob(os.path.join(WORK, '*.exr'))]; big = [n for r in ROOMS for n in (r + '-room', r + '-close', r + '-death') if n in have]; small = [(n, '-'.join(n.split('-')[:2])) for n in sorted(have) if n.count('-') >= 2]; out = {}
    with ThreadPoolExecutor(3) as ex:
        for n, d in zip(big, ex.map(whole, big)): out[n] = d
        for (n, _), d in zip(small, ex.map(lambda q: patch(*q), small)): out[n] = d
    for i in (0, 1): out[f'hand{i}'] = hand(i)
    spots = {r: {k: json.load(open(os.path.join(WORK, f'{r}-{k}-spots.json')))['things'] for k in ('room', 'death') if os.path.exists(os.path.join(WORK, f'{r}-{k}-spots.json'))} for r in ROOMS}
    open(os.path.join(HERE, 'pictures.js'), 'w').write('// Made by pack.py.\nwindow.PICTURES=' + json.dumps({'size': [3600, 1728], 'lon': 100, 'lat': [-58, 38], 'flat': [1600, 900], 'spots': spots, 'all': out}, separators=(',', ':')) + ';\n'); print(len(out), 'pictures,', round(sum(len(v['data']) for v in out.values()) / 1e6, 1), 'MB')
    for r in ROOMS:
        for t, (a, b) in spots[r].get('room', {}).items(): f = lambda q: (round((q[0] + q[2]) / 2 / 18 - 100), round(38 - (q[1] + q[3]) / 2 / 18)); print(r, t, f(a), f(b))
