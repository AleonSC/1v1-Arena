"""python press.py manual|inlay|glass   draws a look from what looks.py data saved"""
import os, sys, json, math
import numpy as np, scipy.ndimage as nd
from PIL import Image
W = os.environ.get('FLOOR_WORK', '/tmp/floormodel')

def exr(name):
    import OpenEXR; o = {}
    for p in OpenEXR.File(os.path.join(W, name + '.exr'), separate_channels=True).parts:
        c = {k.split('.')[-1]: v.pixels for k, v in p.channels.items()}; ks = [k for k in ('R', 'G', 'B', 'A', 'X', 'Y', 'Z', 'V') if k in c]
        if ks: o[p.name().split('.')[-1]] = np.stack([c[k] for k in ks], -1).astype(np.float32)
    return o

rgb = lambda h: np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)
def hash1(a, seed=0):
    a = (np.asarray(a).astype(np.int64) * 374761393 + seed * 668265263) & 0xffffffff; a = ((a ^ (a >> 13)) * 1274126177) & 0xffffffff; return ((a ^ (a >> 16)) & 0xffff).astype(np.float32) / 65536
def noise(h, w, cell, seed, order=3):
    ch, cw = (cell, cell) if np.isscalar(cell) else cell; r = np.random.RandomState(seed).rand(int(h / ch) + 4, int(w / cw) + 4).astype(np.float32)
    y, x = np.mgrid[0:h, 0:w].astype(np.float32); return nd.map_coordinates(r, [y / ch + 1, x / cw + 1], order=order, mode='nearest')
def shrink(a, f):
    if f == 1: return a
    h, w = a.shape[0] // f, a.shape[1] // f; return a[:h * f, :w * f].reshape(h, f, w, f, *a.shape[2:]).mean((1, 3))
def save(c, name): Image.fromarray((np.clip(c, 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(W, name + '.png')); print(name, flush=True)

class Scene:
    def __init__(s, view):
        e = exr(view + '_who'); s.z = e['Depth'][..., 0]; s.n = e['Normal']; s.p = e['Position']; s.id = np.rint(e['Object Index'][..., 0]).astype(int); m = np.rint(e['Material Index'][..., 0]).astype(int)
        j = json.load(open(os.path.join(W, view + '.json'))); s.role = {int(k): v for k, v in j['mat'].items()}; s.mat = m; t = np.zeros(max(map(int, j['top'])) + 1, int)
        for k, v in j['top'].items(): t[int(k)] = v
        s.top = t[s.id]; s.sky = s.id == 0; s.h, s.w = s.id.shape; s.names = np.array([s.role.get(i, '') for i in range(max(s.role) + 1)])
        t = exr(view + '_torch')['Combined'][..., 0]; s.torch = nd.gaussian_filter(t, 1.2); d = np.maximum(.05, s.z); c = exr(view + '_cone'); s.cone = (c['Object Index'][..., 0] > 0) & (c['Depth'][..., 0] < s.z) if 'Object Index' in c else np.zeros_like(s.sky)
        a = s.n[..., 0] * 0 + 1; s.lit = s.torch > .012
        s.lit = nd.binary_opening(nd.binary_closing(s.lit, iterations=2), iterations=2) & ~s.sky
    def is_(s, *roles): return np.isin(s.mat, [k for k, v in s.role.items() if v in roles])
    def of(s, role): return np.isin(s.top, np.unique(s.top[s.is_(role)]))

def edge(a, r=1):
    """True on both sides of a border in a."""
    e = np.zeros(a.shape, bool); d = a[:, 1:] != a[:, :-1]; e[:, 1:] |= d; e[:, :-1] |= d; d = a[1:] != a[:-1]; e[1:] |= d; e[:-1] |= d; return e
def fat(m, r):
    """A line r pixels wide with a soft rim."""
    return np.clip(r + .5 - nd.distance_transform_edt(~m), 0, 1).astype(np.float32)
def creases(s, turn=.55, jump=.12):
    n = s.n; e = np.zeros(s.id.shape, bool); a = (n[:, 1:] * n[:, :-1]).sum(-1) < 1 - turn; e[:, 1:] |= a; a = (n[1:] * n[:-1]).sum(-1) < 1 - turn; e[1:] |= a
    z = np.minimum(s.z, 99); lap = np.abs(nd.laplace(z)); e |= lap > jump; return e

# ------------------------------------------------------------------ 1 assembly instructions
def manual(view='iso', name='1-manual'):
    s = Scene(view); f = max(1, round(s.w / (1920 if view == 'iso' else 900))); k = f
    you = s.of('you'); guard = s.of('uniform'); flat = s.is_('floor'); wall = s.is_('wall')
    white, grey, ink = rgb('#ffffff'), rgb('#e4e7e8'), rgb('#111111'); yel, blue = rgb('#ffd800'), rgb('#0b5cc4')
    c = np.empty((s.h, s.w, 3), np.float32); c[:] = white; c[flat] = grey if view == 'iso' else white; c[wall] = rgb('#f1f3f3') if view == 'iso' else white
    c[s.is_('rug', 'rug_b', 'plinth')] = rgb('#f6f7f7'); c[s.is_('rug_c')] = white; c[s.is_('gap', 'frame')] = white; c[s.is_('arrow')] = white; c[s.is_('dent')] = rgb('#9aa0a2')
    c[s.is_('uniform', 'boot', 'hair')] = rgb('#3a3d40'); c[s.is_('uniform_b')] = rgb('#8b9093'); c[s.is_('exit')] = ink; c[s.is_('exit_text')] = white; c[s.is_('glass')] = white
    c[you] = blue; c[you & s.is_('skin', 'sock', 'sole', 'tag', 'eye')] = white; c[you & s.is_('trousers')] = rgb('#7fb0ec'); c[you & s.is_('pupil', 'gap', 'print')] = ink; c[you & s.is_('you_trim')] = white
    lit = s.lit & ~guard; dark = c.mean(-1) < .5; m = lit & ~(dark & ~you); c[m & ~you] = (c * yel)[m & ~you]
    air = s.cone & ~s.lit & ~you & ~guard; c[air] = (c * (1 - .55 * (1 - yel)))[air]
    # shadow on the floor under things, as slanted lines
    sign = s.is_('exit', 'exit_text'); out = edge(np.where(s.sky, -1, np.where(sign, -2, s.top))) & ~s.sky; same = edge(s.id) | edge(s.mat); inner = (creases(s, .5, .1) | same); hero = nd.binary_dilation(you | guard, iterations=k)
    big = edge(np.where(you, 1, np.where(guard, 2, 0))); col = np.where((you & ~nd.binary_dilation(~you, iterations=2 * k))[..., None], white, ink)
    small = s.is_('book_a', 'book_b', 'book_c', 'book_d'); a = fat(inner & ~s.sky & ~nd.binary_dilation(s.is_('exit_text'), iterations=2 * k), .42 * k) * .85; a = np.where(small, a * .7, a); g = c * (1 - a[..., None]) + col * a[..., None]
    b = np.maximum(fat(out, .85 * k), fat(big, 1.7 * k)); g = g * (1 - b[..., None]) + ink * b[..., None]
    e = edge(np.where((s.cone | s.lit) & ~you & ~guard, 1, 0)); b = fat(e, .5 * k)[..., None] * .8; g = g * (1 - b) + ink * b
    if view != 'iso':
        g = np.dstack([g, np.ones(g.shape[:2])]); 
    save(shrink(g, f), name)

# ------------------------------------------------------------------ 2 wood inlay
WOODS = dict(ebony='#2a1c16', wenge='#432a1c', rosewood='#5c2e1f', walnut='#6d4427', fume='#80573a', mahogany='#8d4524', teak='#a86c33', cherry='#b9703d', oak='#c2955a', ash='#d8b987', maple='#ecd3a0', holly='#fbeccb', padauk='#d1501c', padauk_l='#ee7a34', padauk_d='#8d2f12', green='#33503f', green_d='#20372d', green_l='#6f9070', blue='#2f4c5f', blue_d='#1d323f', blue_l='#6f94a0', satin='#f3cf7c')
def veneer(kind, seed, N=1400):
    """A sheet of wood, grain running along x."""
    r = np.random.RandomState(seed); base = rgb(WOODS[kind]); wob = noise(N, N, (170, 520), seed + 1) * 90 + noise(N, N, (60, 260), seed + 2) * 14; y = np.mgrid[0:N, 0:N][0].astype(np.float32) + wob
    line = r.rand(4 * N).astype(np.float32); one = lambda c, q: nd.gaussian_filter1d(line, c)[np.clip((y * q).astype(int), 0, 4 * N - 1)]
    z = lambda q: (q - q.mean()) / q.std(); a = z(one(1.0, 1)) * .30 + z(one(3.5, 1)) * .45 + z(one(16, 1)) * .55; fibre = z(nd.gaussian_filter(r.rand(N, N).astype(np.float32), (.45, 16))); pore = nd.gaussian_filter((r.rand(N, N) > .9975).astype(np.float32), (.4, 7)); pore = np.clip(pore / pore.max() * 1.6, 0, 1)
    curl = np.sin((np.mgrid[0:N, 0:N][1] + noise(N, N, 90, seed + 5) * 120) / 21.) * noise(N, N, 260, seed + 6) * (.09 if kind in ('maple', 'holly', 'satin', 'ash', 'cherry') else .03)
    soft = .7 if kind in ('maple', 'holly', 'satin', 'ash') else 1.15; L = np.exp(soft * (.13 * a + .085 * fibre)) * (1 - .45 * pore * soft) + curl + .18 * (noise(N, N, (240, 500), seed + 7) - .5); c = base ** (1 + .0 * L[..., None]) * L[..., None]; c[..., 2] *= np.clip(1 + .12 * (L - 1), .8, 1.2); return np.clip(c, 0, 1.1)

def tones(s, key, cuts):
    d = (s.n * (np.array(key) / np.linalg.norm(key))).sum(-1); d = nd.gaussian_filter(d, 1.5 * s.w / 1920); return np.digitize(d, cuts)

# role -> dark, middle, light, in the torch
IN = {'floor': 'wenge rosewood rosewood oak', 'wall': 'ebony ebony wenge oak', 'paper': 'green_d green_d green ash', 'skirting': 'ebony wenge walnut maple', 'frame': 'walnut fume teak maple', 'glass': 'blue_d blue blue blue_l', 'brass': 'oak ash satin holly', 'exit': 'green_l green_l green_l green_l', 'exit_text': 'holly holly holly holly', 'arrow': 'oak oak ash holly',
      'plinth': 'wenge walnut fume ash', 'chair': 'padauk_d padauk_d mahogany cherry', 'chair_trim': 'oak oak oak ash', 'you': 'padauk_d padauk padauk_l padauk_l', 'you_trim': 'satin satin satin holly', 'dent': 'ebony ebony ebony ebony', 'gap': 'ebony ebony ebony ebony', 'eye': 'holly holly holly holly', 'pupil': 'ebony ebony ebony ebony', 'tag': 'maple holly holly holly', 'print': 'wenge wenge wenge walnut', 'string': 'fume fume oak oak',
      'wood': 'wenge walnut fume satin', 'wood_b': 'ebony wenge walnut oak', 'sheet': 'fume oak ash holly', 'quilt': 'blue_d blue blue blue_l', 'headboard': 'walnut mahogany mahogany cherry', 'pillow_a': 'green_d green green green_l', 'pillow_b': 'mahogany cherry cherry padauk_l', 'ceramic': 'fume oak ash holly', 'shade_a': 'fume teak oak holly', 'shade_b': 'mahogany mahogany cherry satin', 'bulb': 'ash ash maple holly',
      'rug': 'blue_d blue_d blue blue_l', 'rug_b': 'wenge mahogany mahogany cherry', 'rug_c': 'walnut fume fume holly', 'sofa': 'green_d green green_l green_l', 'seat': 'green_d green green ash', 'pot': 'mahogany mahogany cherry satin', 'leaf': 'green_d green green_l green_l', 'dial': 'maple maple holly holly', 'mount': 'oak oak ash holly',
      'uniform': 'blue_d blue blue_l blue_l', 'uniform_b': 'ebony blue_d blue blue_l', 'boot': 'ebony ebony wenge walnut', 'skin': 'cherry oak ash maple', 'hair': 'ebony ebony wenge walnut', 'torch': 'fume oak ash maple', 'lens': 'holly holly holly holly', 'trousers': 'wenge walnut fume oak', 'sock': 'oak ash maple holly', 'shoe': 'ebony wenge walnut oak', 'sole': 'ash maple holly holly', 'book_a': 'mahogany mahogany mahogany cherry', 'book_b': 'green_d green green green_l', 'book_c': 'oak oak oak maple', 'book_d': 'blue blue blue blue_l'}

def tidy(lab, least, keep=None):
    """Give away scraps too small to cut: they join the nearest piece."""
    _, lab = np.unique(lab, return_inverse=True); lab = lab.reshape(_shape); out = np.zeros(_shape, np.int64); n0 = 0
    e = np.zeros(_shape, bool)
    # connected pieces of the same label
    from skimage.measure import label
    p = label(lab, background=-1, connectivity=1); size = np.bincount(p.ravel()); bad = size[p] < least; bad = bad & ~keep if keep is not None else bad; i = nd.distance_transform_edt(bad, return_distances=False, return_indices=True); return p[tuple(i)]

def inlay():
    global _shape
    s = Scene('view'); _shape = s.id.shape; f = s.w // 1920; k = s.w / 1920; order = 'dark mid light'.split(); names = list(WOODS); wn = {n: i for i, n in enumerate(names)}
    t = tones(s, (-.55, -.5, .75), (.18, .70)); up = s.n[..., 2] > .8; t = np.where(up & ~s.is_('floor'), 2, t)
    table = np.zeros((max(s.role) + 1, 4), int)
    for i, r in s.role.items(): table[i] = [wn[x] for x in IN[r].split()]
    lv = np.where(s.lit, 3, t); wood = table[np.where(s.sky, 0, s.mat), lv]; wood[s.sky] = wn['ebony']
    lab = s.id * 64 + s.mat * 0 + lv * 4; ang = hash1(s.id * 7 + lv, 3) * .9 - .45 + np.where(hash1(s.id, 8) > .5, 0, math.pi / 2)
    # parquet: blocks laid herringbone, seen from where you stand
    fl = s.is_('floor'); X, Y = s.p[..., 0], s.p[..., 1]; u, v = (X + Y) * .7071, (Y - X) * .7071; L, B = 1.02, .255; q = 4
    i, j = np.floor(u / B).astype(int), np.floor(v / B).astype(int); r = (i - j) % (2 * q); horiz = r < q; bi, bj = np.where(horiz, i - r, i), np.where(horiz, j, j - (2 * q - 1 - r)); block = (bi * 7919 + bj * 104729 + horiz * 13) % 1000003
    h = hash1(block, 5); dk = np.array([wn['wenge'], wn['rosewood'], wn['walnut'], wn['rosewood']]); lt = np.array([wn['oak'], wn['ash'], wn['maple'], wn['ash']]); pick = (h * 4).astype(int) % 4
    wood = np.where(fl, np.where(s.lit, lt[pick], dk[pick]), wood); lab = np.where(fl, 10 ** 7 + block * 4 + lv, lab)
    # which way the block runs in the picture
    def screen(du, dv):
        gx = np.gradient(nd.gaussian_filter(X, 2)); gy = np.gradient(nd.gaussian_filter(Y, 2)); J = np.array([[gx[1], gx[0]], [gy[1], gy[0]]]); det = J[0, 0] * J[1, 1] - J[0, 1] * J[1, 0]; det = np.where(np.abs(det) < 1e-9, 1e-9, det); return np.arctan2((-J[1, 0] * du + J[0, 0] * dv) / det, (J[1, 1] * du - J[0, 1] * dv) / det)
    a1, a2 = screen(.7071, .7071), screen(-.7071, .7071)
    for a, m in ((a1, horiz), (a2, ~horiz)):
        ids = lab[fl & m]; 
        if ids.size: un, inv = np.unique(ids, return_inverse=True); cs = np.bincount(inv, np.cos(2 * a[fl & m])); sn = np.bincount(inv, np.sin(2 * a[fl & m])); ang[fl & m] = (np.arctan2(sn, cs) / 2)[inv]
    # walls: tall sheets, every second one turned over
    wl = s.is_('wall', 'paper'); along = np.where(np.abs(s.n[..., 1]) > .5, X, Y); sheet = np.floor(along / np.where(s.is_('paper'), .52, 1.1)).astype(int); row = (s.p[..., 2] > 1.0).astype(int); low = wl & (row == 0); lab = np.where(wl, 2 * 10 ** 7 + (sheet + 50) * 64 + row * 32 + lv * 4 + s.is_('paper') + 9000 * (np.abs(s.n[..., 1]) > .5), lab); ang = np.where(wl, math.pi / 2 + .06 * np.where(sheet % 2, 1, -1), ang)
    wall = s.is_('wall'); wood = np.where(wall & ~s.lit, np.array([wn['wenge'], wn['ebony']])[sheet % 2], wood); pp = s.is_('paper'); wood = np.where(pp & ~s.lit, np.array([wn['green_d'], wn['green']])[sheet % 2], wood); wood = np.where(pp & s.lit, np.array([wn['ash'], wn['maple']])[sheet % 2], wood)
    # light in the air: one step paler, cut as rays from the lens
    wh = json.load(open(os.path.join(W, 'view_where.json'))); tx, ty = [q * k for q in wh['tip']]; yy, xx = np.mgrid[0:s.h, 0:s.w].astype(np.float32); th = np.arctan2(yy - ty, xx - tx); near = s.of('uniform') | s.of('you'); air = s.cone & ~s.lit & ~near; ray = np.floor(th / math.radians(5.5)).astype(int)
    pal = {'ebony': 'walnut', 'wenge': 'fume', 'rosewood': 'cherry', 'walnut': 'cherry', 'fume': 'oak', 'mahogany': 'cherry', 'teak': 'oak', 'cherry': 'oak', 'oak': 'ash', 'ash': 'maple', 'maple': 'holly', 'padauk_d': 'padauk', 'padauk': 'padauk_l', 'green_d': 'green', 'green': 'green_l', 'blue_d': 'blue', 'blue': 'blue_l'}; step = np.array([wn[pal.get(n, n)] for n in names]); wood = np.where(air, step[wood], wood)
    lab = np.where(air, lab + 5 * 10 ** 7 * 1, lab)
    p = tidy(lab * 1, int(26 * k * k)); size = np.bincount(p.ravel()); first = np.zeros(p.max() + 1, int); order = np.arange(p.size)[::-1]
    # every piece takes the wood and grain most of it wants
    flatp = p.ravel(); ok = np.argsort(flatp, kind='stable'); starts = np.searchsorted(flatp[ok], np.arange(p.max() + 1)); mid = ok[np.minimum(starts + size // 2, p.size - 1)]; pw = wood.ravel()[mid]; pa = ang.ravel()[mid]
    c = np.zeros((s.h, s.w, 3), np.float32); N = 1400; pid = np.arange(p.max() + 1); ox, oy = hash1(pid, 11) * N, hash1(pid, 12) * N; a = pa[p]; gx = (np.cos(a) * xx + np.sin(a) * yy) / k * .9 + ox[p]; gy = (-np.sin(a) * xx + np.cos(a) * yy) / k * .9 + oy[p]
    refl = lambda q: np.abs((q % (2 * N)) - N).clip(0, N - 1.01); wp = pw[p]
    for n, i in wn.items():
        m = wp == i
        if m.any(): sh = veneer(n, 100 + i); g = np.stack([nd.map_coordinates(sh[..., q], [refl(gy[m]), refl(gx[m])], order=1) for q in range(3)], -1); c[m] = g
    c *= (.90 + .2 * hash1(pid, 21))[p][..., None]
    # sand-shaded edges, as inlayers scorch pieces in hot sand to make them look round
    e = edge(p); d = nd.distance_transform_edt(~e) / k; big = np.minimum(1, size / (4000 * k * k))[p]; c *= (1 - .34 * np.exp(-d / 9) * big * np.where(fl | wl, .35, 1))[..., None]
    joint = fat(e, .28 * k); c = c * (1 - .72 * joint[..., None]) + rgb('#160c07') * .72 * joint[..., None]
    hero = edge(np.where(s.of('you'), 1, np.where(s.of('uniform'), 2, 0))); b = fat(hero, .45 * k)[..., None] * .85; c = c * (1 - b) + rgb('#140a06') * b
    # polish
    gl = nd.gaussian_filter(np.maximum(0, s.torch), 60 * k); c *= (1 + .12 * gl / gl.max())[..., None]; sheen = np.exp(-((xx / s.w - .30 - .35 * (yy / s.h)) / .13) ** 2) * .055 + np.exp(-((xx / s.w - .72 - .35 * (yy / s.h)) / .05) ** 2) * .03; sheen *= 1 + .5 * (noise(s.h, s.w, 60 * k, 4) - .5); c = c + sheen[..., None] * np.array([1, .95, .85])
    vig = 1 - .28 * (((xx / s.w - .5) * 1.7) ** 2 + ((yy / s.h - .5) * 1.5) ** 2); c *= vig[..., None]; save(shrink(c, f), '2-inlay')

# ------------------------------------------------------------------ 4 stained glass
GL = {'floor': '#4a2f86', 'wall': '#132a66', 'paper': '#0f5c63', 'skirting': '#7a5a1c', 'frame': '#8a5a16', 'glass': '#2a7fc0', 'brass': '#d99a1e', 'exit': '#0fa04d', 'exit_text': '#f3ffe0', 'arrow': '#c58be0', 'plinth': '#6a4a9e', 'chair': '#9c2333', 'chair_trim': '#d99a1e', 'you': '#e2272c', 'you_trim': '#ffb52a', 'dent': '#20123c', 'gap': '#100818', 'eye': '#ffffff', 'pupil': '#101010', 'tag': '#f7eec8', 'print': '#6b5a3a', 'string': '#30241a', 'wood': '#a65a1c', 'wood_b': '#6f3a16', 'sheet': '#a9c4e8', 'quilt': '#2f6fc0', 'headboard': '#8a3f18', 'pillow_a': '#e58a1c', 'pillow_b': '#d8417e', 'ceramic': '#39b5b0', 'shade_a': '#e8a01e', 'shade_b': '#2aa06c', 'bulb': '#fff0b0', 'rug': '#a5324f', 'rug_b': '#7c2a72', 'rug_c': '#e0902e', 'sofa': '#2f9a63', 'seat': '#2f9a63', 'pot': '#c9582a', 'leaf': '#3fa63c', 'dial': '#f7eec8', 'mount': '#e8d9b0', 'uniform': '#2d62c4', 'uniform_b': '#1d3a86', 'boot': '#15182c', 'skin': '#f0b48a', 'hair': '#4a3a34', 'torch': '#b9bec8', 'lens': '#ffffff', 'trousers': '#3c7fd0', 'sock': '#fff0d0', 'shoe': '#f2c21e', 'sole': '#ffffff', 'book_a': '#b03030', 'book_b': '#2f8a55', 'book_c': '#d99a1e', 'book_d': '#2d62c4'}
def cells(u, v, size, seed, jit=.8):
    """Crooked patches: which random point is nearest."""
    u, v = u / size, v / size; iu, iv = np.floor(u).astype(int), np.floor(v).astype(int); best = np.full(u.shape, 9e9, np.float32); who = np.zeros(u.shape, np.int64)
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            q = (iu + a) * 7919 + (iv + b) * 104729; d = (iu + a + .5 + jit * (hash1(q, seed) - .5) - u) ** 2 + (iv + b + .5 + jit * (hash1(q, seed + 1) - .5) - v) ** 2; m = d < best; best = np.where(m, d, best); who = np.where(m, q, who)
    return who % 1000003

def glass():
    global _shape
    s = Scene('view'); _shape = s.id.shape; f = s.w // 1920; k = s.w / 1920; yy, xx = np.mgrid[0:s.h, 0:s.w].astype(np.float32); X, Y, Z = s.p[..., 0], s.p[..., 1], s.p[..., 2]
    wh = json.load(open(os.path.join(W, 'view_where.json'))); tx, ty = [q * k for q in wh['tip']]; th = np.arctan2(yy - ty, xx - tx); rad = np.hypot(yy - ty, xx - tx) / k
    fl, wl = s.is_('floor'), s.is_('wall'); near = s.of('uniform') | s.of('you'); air = s.cone & ~s.lit & ~near
    mat = s.mat.copy(); rn = {v: i for i, v in s.role.items()}
    for a, b in (('you_trim', 'you'), ('chair_trim', 'chair'), ('string', 'wood'), ('print', 'tag'), ('dent', 'plinth')):
        if a in rn and b in rn: mat[mat == rn[a]] = rn[b]
    s2 = np.where(s.is_('string', 'book_a', 'book_b', 'book_c', 'book_d'), s.top * 0 + 1, 0); t = tones(s, (-.55, -.6, .6), (.35,)); solid = s.of('you') | s.of('chair') | s.of('uniform') | s.of('sofa')
    nrm = np.abs(s.n).argmax(-1); lab = s.id * 32 + mat * 0 + np.where(solid, t, 0) + 4 * s.lit
    you = s.is_('you'); 
    ch = s.of('you') & s.is_('you'); lab = np.where(ch, 8 * 10 ** 7 + s.id * 10 ** 4 * 0 + (s.id * 131 + cells(X + .6 * Y, Z, .36, 9, .7) % 997) * 4 + t * 2, lab); lab = np.where(s.is_('exit_text'), 9 * 10 ** 7, lab)
    # books in bundles
    bk = s.is_('book_a', 'book_b', 'book_c', 'book_d'); lab = np.where(bk, 3 * 10 ** 6 + np.floor(X / .27).astype(int) * 40 + np.floor(Z / .39).astype(int) + 500 * s.lit, lab)
    lab = np.where(fl, 10 ** 7 + cells(X, Y + .15 * X, .95, 5) * 2 + s.lit, lab); wz = np.where(np.abs(s.n[..., 1]) > .5, X, Y + 40)
    dia = np.floor(wz / 1.15 + Z / 1.15).astype(int) * 977 + np.floor(wz / 1.15 - Z / 1.15).astype(int); lab = np.where(wl, 4 * 10 ** 7 + (dia + 9000) * 2 + s.lit, lab); pp = s.is_('paper'); lab = np.where(pp, 5 * 10 ** 7 + (np.floor(X / .75).astype(int) * 5 + 50) * 2 + s.lit, lab)
    ray = np.floor(th / math.radians(8.5)).astype(int); band = np.digitize(rad + 25 * np.sin(ray * 2.1), (130, 270, 430, 620)); lab = np.where(air, 6 * 10 ** 7 + (ray + 60) * 16 + band, lab); litbig = s.lit & (fl | wl | pp); lab = np.where(litbig, 7 * 10 ** 7 + (ray + 60) * 16 + band + 5000 * (fl + 2 * wl + 3 * pp), lab)
    p = tidy(lab, int(150 * k * k), s.is_('exit_text'))
    # smooth the cuts: glass can't be cut into sharp little corners
    from skimage.filters.rank import modal
    q = (p % 251).astype(np.uint8); 
    pid = np.arange(p.max() + 1); size = np.bincount(p.ravel()); ok = np.argsort(p.ravel(), kind='stable'); starts = np.searchsorted(p.ravel()[ok], pid); mid = ok[np.minimum(starts + size // 2, p.size - 1)]
    col = np.zeros((max(s.role) + 1, 3), np.float32)
    for i, r in s.role.items(): col[i] = rgb(GL[r])
    piece = col[mat.ravel()[mid]] ** 2.2; lit = s.lit.ravel()[mid]; ina = air.ravel()[mid]; dark = (solid & (t == 0)).ravel()[mid]; h1, h2 = hash1(pid, 31), hash1(pid, 32); F = fl.ravel()[mid]; WL = wl.ravel()[mid]
    alt = np.array([rgb(x) ** 2.2 for x in ('#4a2f86', '#5b2f92', '#3a3596', '#6a3390', '#33429e')]); piece = np.where(F[:, None], alt[(h1 * 5).astype(int)], piece); alt = np.array([rgb(x) ** 2.2 for x in ('#132a66', '#17387c', '#0f2358', '#1b3f86', '#14306e')]); piece = np.where(WL[:, None], alt[(h1 * 5).astype(int)], piece)
    warm = np.array([rgb(x) ** 2.2 for x in ('#ffd24a', '#ffe07a', '#ffc02e', '#fff0a8')])[(h2 * 4).astype(int)]; power = np.where(lit, 1.9, np.where(ina, 1.0, .40)) * (.6 + .8 * h1); power = np.where(dark, power * .55, power)
    piece = np.where((lit & (F | WL | pp.ravel()[mid]))[:, None], warm, np.where(lit[:, None], piece * .75 + warm * .25, piece)); piece = np.where(ina[:, None], warm * np.array([1, .8, .5]), piece); hero = s.of('you').ravel()[mid]; reds = np.array([rgb(x) ** 2.2 for x in ('#e2272c', '#ef4a22', '#c81f3a', '#f2641e')]); piece = np.where((you.ravel()[mid])[:, None], reds[(h2 * 4).astype(int)], piece); power = np.where(hero, power * 2.0, power); power = np.where(s.of('uniform').ravel()[mid] & ~hero, power * 1.5, power); power = np.where(s.is_('exit', 'exit_text', 'lens', 'glass').ravel()[mid], 1.7, power)
    c = (piece * power[:, None])[p]
    # streaks, seeds and ripples in the glass, another way in every piece
    a = (h2 * math.pi)[p]; gx = (np.cos(a) * xx + np.sin(a) * yy) / k; gy = (-np.sin(a) * xx + np.cos(a) * yy) / k; T = 1024; st = nd.gaussian_filter(np.random.RandomState(2).rand(T, T), (5, 60), mode='wrap'); st = (st - st.mean()) / st.std(); st2 = nd.gaussian_filter(np.random.RandomState(3).rand(T, T), (2.2, 2.2), mode='wrap'); st2 = (st2 - st2.mean()) / st2.std(); get = lambda q, u, v: nd.map_coordinates(q, [v % T, u % T], order=1, mode='wrap')
    S = get(st, gx + 500 * h1[p], gy + 300 * h2[p]); R = get(st2, gx, gy); c *= np.exp(.30 * S + .10 * R)[..., None]; c = c * (1 + .06 * np.stack([S, 0 * S, -S], -1))
    e = edge(p); d = nd.distance_transform_edt(~e).astype(np.float32) / k; c *= (.62 + .38 * np.clip(d / 9, 0, 1))[..., None]
    main = edge(np.where(s.of('you'), 1, np.where(s.of('uniform'), 2, 0))); wide = np.where(nd.distance_transform_edt(~main) < 14 * k, 1, 0); r1 = 2.1; dm = nd.distance_transform_edt(~main).astype(np.float32) / k; lead = np.maximum(np.clip(r1 + .5 - d, 0, 1), np.clip(4.2 + .5 - dm, 0, 1))
    prof = np.where(dm < 4.6, dm / 4.6, d / 2.6); height = np.sqrt(np.clip(1 - prof ** 2, 0, 1)); height = nd.gaussian_filter(height, .8 * k); gyy, gxx = np.gradient(height); spec = np.clip((-gyy - gxx) * 3.2 * k, 0, 1); lm = (.010 + .075 * spec ** 1.8 + .012 * noise(s.h, s.w, 5 * k, 8))[..., None] * np.array([.85, .92, 1.0])
    glow = c.copy(); c = c * (1 - lead[..., None]) + lm * lead[..., None]
    g = np.minimum(glow, 3) * (lead < .5)[..., None]; bloom = sum(w * np.stack([nd.gaussian_filter(g[..., i], r * k) for i in range(3)], -1) for r, w in ((6, .10), (26, .10), (90, .13))); c = c + bloom
    c = 1 - np.exp(-c * 1.55); c = np.clip(c, 0, 1) ** (1 / 2.2); save(shrink(c.astype(np.float32), f), '4-glass')

# ------------------------------------------------------------------ 3 catalogue: the photograph, the light in the air, the printing
def page():
    s = np.asarray(Image.open(os.path.join(W, 'photo.png')).convert('RGB').resize((1920, 1080), Image.LANCZOS)).astype(np.float32) / 255; h, w = 1080, 1920; v = Scene('view'); f = v.w // w; cone = shrink((v.cone & ~v.of('uniform') & ~v.of('you')).astype(np.float32), f)
    wh = json.load(open(os.path.join(W, 'view_where.json'))); (tx, ty), (lx, ly) = wh['tip'], wh['look']; y, x = np.mgrid[0:h, 0:w].astype(np.float32); r = np.hypot(x - tx, y - ty); th = np.arctan2(y - ty, x - tx) - math.atan2(ly - ty, lx - tx)
    air = nd.gaussian_filter(cone, 2.5) * (1 / (1 + r / 70)) * .85 + .06 * nd.gaussian_filter(cone, 5); c = s ** 2.2; c += air[..., None] * np.array([1, .74, .40]); c += (np.exp(-r / 9) * 1.6 + np.exp(-r / 45) * .25)[..., None] * np.array([1, .85, .55])
    hi = np.maximum(0, c - .45); c += sum(a * np.stack([nd.gaussian_filter(hi[..., i], q) for i in range(3)], -1) for q, a in ((8, .35), (40, .35))) * np.array([1.25, .8, .5])      # film glows red round bright things
    c = np.clip(c, 0, 1) ** (1 / 2.2); c = .055 + c * .945; c = c ** np.array([.90, .98, 1.06]); c = c * np.array([1.03, .985, .90]) + np.array([.02, .008, 0]); g = np.random.RandomState(1).normal(0, 1, (h, w, 3)).astype(np.float32); c += nd.gaussian_filter(g, (.7, .7, 0)) * .028
    # four inks, each a screen of dots at its own angle, not quite in register
    c = np.clip(c, 0, 1); k = (1 - c.max(-1)) * .85; cmy = (1 - c - k[..., None]) / np.maximum(.05, 1 - k[..., None]); out = np.ones((h, w, 3), np.float32); paper = rgb('#f6ecd4')
    for ink, a, q, (ox, oy) in ((np.array([0, .62, .90]), 15, cmy[..., 0], (.6, 0)), (np.array([.90, .05, .50]), 75, cmy[..., 1], (-.5, .4)), (np.array([1, .88, .02]), 0, cmy[..., 2], (0, 0)), (np.array([.08, .06, .07]), 45, k, (0, 0))):
        a = math.radians(a); u, z = (x * math.cos(a) + y * math.sin(a)) / 3.1, (-x * math.sin(a) + y * math.cos(a)) / 3.1; dot = .5 + .25 * (np.cos(2 * math.pi * u) + np.cos(2 * math.pi * z)); q = nd.shift(q, (oy, ox), order=1, mode='nearest'); t = np.clip((q - (1 - dot)) * 2.2 + .5, 0, 1) * .30 + q * .70; out *= 1 - t[..., None] * (1 - ink)
    out = .45 * out + .55 * c; out *= paper ** .5; save(out, '3-catalogue')

if __name__ == '__main__':
    for w in sys.argv[1:]:
        if w == 'manual': manual()
        elif w == 'panels': manual('walk', 'panel-walk'); manual('still', 'panel-still')
        else: globals()[w]()
