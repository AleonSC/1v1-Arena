"""python pack.py: play.py's renders with the look on them (the same as finish.py's tailor()), into pictures.js for index.html."""
import sys, os, json, math, io, base64, glob
from concurrent.futures import ThreadPoolExecutor
HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.path.join(os.environ.get('WATCH_WORK', '/tmp/watch'), 'play')
import numpy as np, OpenEXR
from scipy import ndimage as nd
from PIL import Image
PATH = [(.16, 1.24), (.37, 1.95), (.55, 2.75), (.25, 3.45), (-.55, 3.86), (-.92, 3.98)]; RIVALBOX = (820, 560, 1290, 1020); LON, LAT = 60, (-47, 28)  # as in play.py

def load(n):
    c = OpenEXR.File(os.path.join(WORK, n + '.exr')).parts[0].channels; k = [q for q in c if c[q].pixels.ndim == 3]; return (c[k[0]].pixels if k else np.stack([c[q].pixels for q in 'RGB'], -1))[..., :3].astype(np.float32)

def blur(a, s):
    """Wide ones on a small copy."""
    f = max(1, int(s / 5)); h, w = a.shape[0] // f * f, a.shape[1] // f * f; b = a[:h, :w].reshape(h // f, f, w // f, f, 3).mean((1, 3)) if f > 1 else a; b = nd.gaussian_filter(b, (s / f, s / f, 0)); return np.stack([np.asarray(Image.fromarray(b[..., i]).resize((a.shape[1], a.shape[0]), Image.BICUBIC)) for i in range(3)], -1) if f > 1 else b

def look(c, k=1.0):
    hot = np.clip(c - .4, 0, 1.5); c = c + sum(blur(hot, r) * a * k for r, a in ((4, .25), (24, .35), (90, .5))); c = (c / (1 + c * .25)) ** (1 / 2.2); g = (c @ np.array([.3, .59, .11], np.float32))[..., None]; return c + np.array([-.004, .006, .020], np.float32) * (1 - np.clip(g * 3, 0, 1))

def webp(c, q): b = io.BytesIO(); d = np.random.RandomState(1).random(c.shape[:2])[..., None]; Image.fromarray((np.clip(c, 0, 1) * 255 + d).clip(0, 255).astype(np.uint8)).save(b, 'WEBP', quality=q, method=5); return b.getvalue()

room = load('room'); H, W = room.shape[:2]; plain = look(room)
def patch(n, box):
    """A piece of the room with something else in it, its edges running into the picture without."""
    x0, y0, x1, y1 = box; p = load(n); assert p.shape[:2] == (y1 - y0, x1 - x0), (n, p.shape, box); m = np.ones(p.shape[:2], np.float32); e = 36; r = np.arange(e) / e; r = r * r * (3 - 2 * r)
    if x0 > 0: m[:, :e] *= r
    if x1 < W: m[:, -e:] *= r[::-1]
    if y0 > 0: m[:e] *= r[:, None]
    if y1 < H: m[-e:] *= r[::-1][:, None]
    c = room.copy(); c[y0:y1, x0:x1] = c[y0:y1, x0:x1] * (1 - m[..., None]) + p * m[..., None]; return webp(look(c)[y0:y1, x0:x1], 86)

def one(n):
    if n == 'room': return n, None, webp(plain, 88)
    if n[:4] in ('down', 'grab'): c = look(load(n), .3); s = (1280, 720) if n[5] == 'n' or n[:4] == 'grab' else None; c = np.stack([np.asarray(Image.fromarray(c[..., i]).resize(s, Image.LANCZOS)) for i in range(3)], -1) if s else c; return n, None, webp(c, 84)
    b = json.load(open(os.path.join(WORK, n + '.json'))) if os.path.exists(os.path.join(WORK, n + '.json')) else list(RIVALBOX); return n, b, patch(n, b)

if __name__ == '__main__':
    names = sorted(os.path.basename(f)[:-4] for f in glob.glob(os.path.join(WORK, '*.exr'))); out = {}
    with ThreadPoolExecutor(3) as ex:
        for n, b, d in ex.map(one, names): out[n] = {**({'box': b} if b else {}), 'data': base64.b64encode(d).decode()}
    p = np.array(PATH); s = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; way = [[round(float(np.interp(i / 20 * s[-1], s, p[:, k])), 3) for k in (0, 1)] for i in range(21)]
    open(os.path.join(HERE, 'pictures.js'), 'w').write('// Made by pack.py.\nwindow.PICTURES=' + json.dumps({'size': [W, H], 'lon': LON, 'lat': LAT, 'way': way, 'all': out}, separators=(',', ':')) + ';\n'); print(len(out), 'pictures,', round(sum(len(v['data']) for v in out.values()) / 1e6, 1), 'MB')
