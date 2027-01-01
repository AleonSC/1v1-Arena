"""What's done after Blender: python press.py summer|storm|flyer|card, from $SHOTGUN_WORK's renders to <look>_done.png there."""
import sys, os, json
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
import folk
from folk import rgb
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
def load(name): return np.asarray(Image.open(os.path.join(W, name)).convert('RGB').resize((1920, 1080), Image.LANCZOS), float) / 255
def blur(a, r): return nd.gaussian_filter(a, (r, r, 0) if a.ndim == 3 else r)
def noise(h, w, r, seed=1): n = nd.gaussian_filter(np.random.RandomState(seed).normal(size=(h, w)), r); return n / n.std()

def summer():
    c = load('summer.png'); h, w = c.shape[:2]; y, x = np.mgrid[0:1:h * 1j, 0:1:w * 1j]; hot = np.clip(c - .74, 0, 1) * np.array([1, .8, .5])
    c = c + blur(hot, 9) * .35 + blur(hot, 60) * .7; sun = np.exp(-(((x - .06) * 1.78) ** 2 + (y + .02) ** 2) / .16)[..., None]; c = 1 - (1 - np.clip(c, 0, 1)) * (1 - sun * np.array([.75, .5, .2]) * .8)
    g = lum(c)[..., None]; c = g + (c - g) * 1.06; c = c * np.array([1.05, 1.0, .9]) + np.array([.022, .012, .02]); c = c - .16 * (((x - .5) ** 2 + (y - .5) ** 2) ** 1.2)[..., None]; save(c + noise(h, w, .6)[..., None] * .012, 'summer_done.png')

def storm():
    c = load('storm.png'); h, w = c.shape[:2]; hot = np.clip(c - .66, 0, 1); c = c + blur(hot, 5) * .3 + blur(hot, 24) * .35 + blur(hot, 90) * .55
    streak = nd.gaussian_filter(np.clip(c - .88, 0, 1), (1.2, 130, 0)) * np.array([.35, .8, 1.3]) * 1.3; c = c + streak  # the lens
    p = json.load(open(os.path.join(W, 'storm.json'))); im = Image.new('L', (w * 2, h * 2)); d = ImageDraw.Draw(im); a, b = p['heli'], p['ride']; d.polygon([(a[0] * 2 - 5, a[1] * 2), (a[0] * 2 + 5, a[1] * 2), (b[0] * 2 + 190, b[1] * 2 + 50), (b[0] * 2 - 190, b[1] * 2 + 50)], fill=255); beam = nd.gaussian_filter(np.asarray(im.resize((w, h)), float) / 255, 5); fade = np.clip(1 - (np.mgrid[0:h, 0:w][0] - a[1]) / max(b[1] - a[1], 1) * .7, .25, 1); c = c + (beam * fade)[..., None] * np.array([.26, .36, .42])
    r = np.random.RandomState(5); im = Image.new('L', (w, h)); d = ImageDraw.Draw(im)
    for _ in range(1500): x, y, l = r.uniform(-100, w + 100), r.uniform(-50, h), r.uniform(18, 95); d.line([(x, y), (x - l * .17, y + l)], fill=int(r.uniform(18, 105)), width=1 if l < 75 else 2)
    rain = nd.gaussian_filter(np.asarray(im, float) / 255, .7); c = c + rain[..., None] * (np.array([.35, .5, .6]) * .6 + blur(np.clip(c, 0, 1), 30) * .9); fog = np.exp(-((np.mgrid[0:1:h * 1j, 0:1:w * 1j][0] - .36) / .09) ** 2)[..., None]; c = c * (1 - fog * .16) + fog * np.array([.03, .085, .105])
    g = lum(c)[..., None]; c = c + np.array([-.012, .006, .018]) * (1 - np.clip(g * 2, 0, 1)); c = g + (c - g) * 1.1; save(np.clip(c, 0, 1) + noise(h, w, .6)[..., None] * .014, 'storm_done.png')

def groups(name, idx):
    names = {int(k): v for k, v in json.load(open(os.path.join(W, name + '_names.json'))).items()}; join = {'driver': 'ride', 'you': 'you', 'rival': 'rival', 'ride': 'ride'}; out = np.zeros(idx.shape, int); ids = {}
    for i in np.unique(idx):
        if i == 0: continue
        n = names.get(int(i), '?'); key = join.get(n, (n, int(i))); g = ids.setdefault(key, len(ids) + 1); out[idx == i] = g
    return out, {v: k if isinstance(k, str) else k[0] for k, v in ids.items()}

def flyer():
    """Every object cut out with scissors, stuck on coloured paper, and printed badly."""
    e = exr('flyer'); up = 1920 / e['Combined'].shape[1]; big = lambda a, o: nd.zoom(a, (up, up, 1)[:a.ndim], order=o) if up != 1 else a
    a = big(e['Combined'][..., 3], 0) > .5; al = big(srgb(e['Diffuse Color'][..., :3]), 0); li = big(srgb(e['Combined'][..., :3]), 0); idx = np.rint(big(e['Object Index'][..., 0], 0)).astype(int); z = big(e['Depth'][..., 0], 0); h, w = a.shape; g, who = groups('flyer', np.where(a, idx, 0))
    yel, red = rgb('#ffd21a'), rgb('#e2231a'); y, x = np.mgrid[0:h, 0:w]; page = np.tile(yel, (h, w, 1)); back = np.full((h, w), 0.0)
    ray = (np.floor(np.arctan2(y - 175, x - 960) / np.pi * 34) % 2 == 0); page = np.where((ray & (np.hypot(x - 960, (y - 175)) < 5000))[..., None], page, rgb('#ffc400')); c = page
    lines = [k for k, v in who.items() if v == 'lines']; L = np.isin(g, lines); c = np.where(nd.binary_dilation(L, iterations=1)[..., None], 1., c); order = sorted([k for k in who if k not in lines and (g == k).sum() > 60], key=lambda k: -np.median(z[g == k]))
    shade = np.clip(lum(li) / np.maximum(lum(al), .05), .45, 1.25)[..., None]; pic = np.clip(np.where(shade < .8, li * .82 + al * .12, li * 1.05), 0, 1) * .95; pic = np.clip((pic - .5) * 1.12 + .52, 0, 1); lu = lum(pic)[..., None]; pic = np.clip(lu + (pic - lu) * 1.2, 0, 1)
    halo = {'you': 7, 'rival': 7, 'ride': 8, 'melon': 6, 'carts': 6, 'backing': 6}
    for k in order:
        m = g == k; ys, xs = np.where(m); p = 40; s = (slice(max(ys.min() - p, 0), ys.max() + p), slice(max(xs.min() - p, 0), xs.max() + p)); q = m[s]; hw = halo.get(who[k], 4); dist = nd.distance_transform_edt(~nd.binary_closing(q, iterations=3)); H = np.clip(hw + .5 - dist, 0, 1)
        b = np.zeros(q.shape); b[9:, 7:] = (dist < hw)[:-9, :-7]; sh = nd.gaussian_filter(b, 3.5) * .42; c[s] = c[s] * (1 - sh[..., None]) + rgb('#7a3a00') * .5 * sh[..., None]; c[s] = c[s] * (1 - H[..., None]) + H[..., None]; c[s] = np.where(q[..., None], pic[s], c[s])
    # four inks, each a little off, as dots
    k = 1 - c.max(-1); cmy = [(1 - c[..., i] - k * .7) for i in range(3)]; out = np.ones((h, w, 3)) * rgb('#fbf6e6'); inks = [('#00a3dd', 15, (1, -1)), ('#e5127d', 75, (-1, 1)), ('#ffe100', 0, (0, 0)), ('#1c1a1c', 45, (0, 1))]
    for v, (col, ang, off) in zip(cmy + [k * .95], inks):
        t = np.radians(ang); u = (x * np.cos(t) + y * np.sin(t)) / 3.7; q = (-x * np.sin(t) + y * np.cos(t)) / 3.7; d = (np.cos(2 * np.pi * u) + np.cos(2 * np.pi * q)) / 4 + .5; v = np.clip(np.roll(v, off, (0, 1)), 0, 1); dots = np.clip((v - d) * 3.2 + .5, 0, 1); dots = np.where(v > .96, 1, np.where(v < .04, 0, dots)); a_ = (dots * .55 + v * .45)[..., None]; out = out * (1 - a_ * (1 - rgb(col)))
    paper = noise(h, w, 1.1, 3)[..., None] * .012 + noise(h, w, 90, 4)[..., None] * .012; save(out + paper, 'flyer_done.png')

def line_art(e, keep, down, plain, ink='#17395c', z_step=.35):
    """Flat colours in two tones with one weight of line."""
    i, v = e['Object Index'][..., 0], e['Combined'][..., 3]; bad = (np.abs(i - np.rint(i)) > 1e-3) | ((v > .01) & (v < .99)); near = nd.distance_transform_edt(bad, return_distances=False, return_indices=True); e = {k: x[tuple(near)] for k, x in e.items()}  # pixels that two things share go to one of them
    al = srgb(e['Diffuse Color'][..., :3]); li = srgb(e['Combined'][..., :3]); z = np.minimum(e['Depth'][..., 0], 999); n = e['Normal']; idx = e['Object Index'][..., 0]; a = e['Combined'][..., 3] > .5; outer = np.zeros(z.shape, bool); inner = outer.copy()
    for ax in (0, 1):
        for s in (1, -1): j, q, m, b, k = [np.roll(v, s, ax) for v in (idx, z, n, a, al)]; outer |= ((j != idx) & (q > z - 1e-3)) | (a & ~b); inner |= (j == idx) & (((m * n).sum(-1) < .4) | (np.abs(k - al).max(-1) > .16) | (q > z + z_step))
    return al, li, a, outer, inner & a, idx

def card():
    e = exr('card'); al, li, a, outer, inner, idx = line_art(e, None, 1, None); g, who = groups('card', np.where(a, np.rint(idx).astype(int), 0)); up = e['Combined'].shape[1] / 1920; sh = lum(li) / np.maximum(lum(al), .05); dark = sh < .62; h, w = a.shape
    pal = {'you': '#2f86e0', 'rival': '#e5473c', 'ride': '#ffc93c', 'melon': '#4cae5b', 'lines': '#ffffff', 'store': None}; ground = rgb('#a9c9dc'); c = np.tile(ground, (h, w, 1)); hue = {'cone': '#f28c28', 'peel': '#f7d23e', 'milk': '#ffffff', 'hole': '#17395c', 'fries': '#f28c28', 'tree': '#8cc3a4', 'bush': '#8cc3a4', 'island': '#d3e4ea', 'spill': '#f28c28', 'carton': '#ffffff'}
    for k, v in who.items():
        m = g == k; L = lum(al)
        if v in ('you', 'rival', 'ride'): t = np.where((L[m] > .58)[:, None], 1, np.where((L[m] < .2)[:, None], rgb('#17395c'), rgb(pal[v]))) if v != 'ride' else np.where((L[m] < .35)[:, None], rgb('#c4dce8'), rgb('#ffc93c'))
        elif v in hue: t = np.tile(rgb(hue[v]), (m.sum(), 1)); t = np.where((L[m] > .82)[:, None], 1, t) if v == 'cone' else t
        elif v in ('lines',): t = np.ones((m.sum(), 3))
        elif v == 'melon': t = np.where((L[m] > .5)[:, None], rgb('#8bd06a'), rgb('#3f9e4d'))
        elif v == 'backing': t = np.where((L[m] < .3)[:, None], rgb('#c4dce8') * .9, rgb('#f7a55a'))
        elif v in ('carts', 'worker', 'granny', 'grannycart', 'goose'): t = np.where((L[m] < .22)[:, None], rgb('#5d86a3'), 1.)
        else: t = np.where((L[m] < .22)[:, None], rgb('#7fa6bf'), np.where((L[m] < .5)[:, None], rgb('#c4dce8'), rgb('#f3f8fa')))
        c[m] = t * np.where(dark[m][:, None], np.array([.80, .87, .93]) if v != 'lines' else 1, 1)
    skip = np.isin(g, [k for k, v in who.items() if v in ('lines',)]); far = np.isin(g, [k for k, v in who.items() if v in ('car', 'tree', 'bush', 'lamp', 'island', 'store', 'fries', 'spill')]); wire = np.isin(g, [k for k, v in who.items() if v in ('carts', 'grannycart')]); o = outer & ~skip & ~wire; i = inner & ~skip & ~wire; c[nd.binary_dilation(np.isin(g, [k for k, v in who.items() if v in ('carts', 'grannycart')]), iterations=1)] = rgb('#2c5678')
    thick = nd.binary_dilation(o & ~far, iterations=max(int(round(1.5 * up)), 1)) ; mid = nd.binary_dilation(o & far, iterations=max(int(round(.6 * up)), 1)); thin = i & ~np.isin(g, [k for k, v in who.items() if v in ('goose', 'tree', 'bush')])
    ink = rgb('#17395c'); c[thin] = c[thin] * .55 + ink * .45; c[mid] = c[mid] * .25 + ink * .75; c[thick] = ink
    im = Image.fromarray((np.clip(c, 0, 1) * 255).astype(np.uint8)).resize((1920, 1080), Image.LANCZOS); im.save(os.path.join(W, 'card_done.png'))

if __name__ == '__main__':
    for l in sys.argv[1:]: globals()[l]()
