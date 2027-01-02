"""What's done after Blender: python finish.py [card clay contraption thriller], from $PRONE_WORK's renders to <look>_done.png there."""
import sys, os, json, math
HERE = os.path.dirname(os.path.abspath(__file__)); os.environ['SHOTGUN_WORK'] = os.environ.get('PRONE_WORK', '/tmp/prone'); sys.path.insert(0, os.path.join(HERE, '../../Art/Shotgun/source'))
from press import *
def soft(a, lo, hi): t = np.clip((a - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)
def glow(c, over, *k): hot = np.clip(c - over, 0, 1.5); return c + sum(blur(hot, r) * a for r, a in k)
def half(a): return (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4


def parts(name):
    """Who's where, what colour, which way it faces, how far off."""
    e = exr(name); names = {int(k): v for k, v in json.load(open(os.path.join(W, name + '_names.json'))).items()}; raw = e['Object Index'][..., 0]; near = nd.distance_transform_edt(np.abs(raw - np.rint(raw)) > 1e-3, return_distances=False, return_indices=True); e = {k: v[tuple(near)] for k, v in e.items()}
    idx = np.rint(e['Object Index'][..., 0]).astype(int); who = np.array([''] + [names.get(i, '') for i in range(1, idx.max() + 1)], object)[idx]; return e, idx, who


def edges(idx, N, z, col, turn=.55, deep=.10, tint=.10):
    """(outlines, creases): where one thing ends, and where it folds or changes colour."""
    rim = np.zeros(idx.shape); crease = rim.copy()
    for ax in (0, 1): j, n_, z_, c_ = np.roll(idx, 1, ax), np.roll(N, 1, ax), np.roll(z, 1, ax), np.roll(col, 1, ax); rim = np.maximum(rim, j != idx); crease = np.maximum(crease, (j == idx) & (idx > 0) & (((n_ * N).sum(-1) < turn) | (np.abs(z_ - z) > deep) | (np.abs(c_ - col).max(-1) > tint)))
    return rim, crease


def printed(name, line='#22364a'):
    e, idx, who = parts(name); col = srgb(e['Diffuse Color'][..., :3]); N = e['Normal']; z = e['Depth'][..., 0]; hit = idx > 0; L = lum(col)[..., None]; c = L + (col - L) * .62; c = 1 - (1 - c) * .74  # pale, as if the plane had been in the sun
    top, side = np.abs(N[..., 2]) > .7, np.abs(N[..., 0]) > .7; c = c * np.where(top, 1.03, np.where(side, .90, .965))[..., None]
    lo = lambda *n: np.isin(who, n); you = lo('you'); c = np.where(you[..., None], np.where((col[..., 2] > col[..., 0] * 1.5)[..., None], rgb('#2f78d6') * np.where(side, .88, 1)[..., None], 1 - (1 - col) * .9), c); wet = lo('puddle', 'flood', 'drops'); c = np.where(wet[..., None], rgb('#58c1ec'), c); d = lo('death'); c = np.where(d[..., None], np.where((L > .5), rgb('#ffffff'), rgb('#1f2a38')), c); b = lo('ball'); c = np.where(b[..., None], np.where(L > .09, rgb('#39475a'), rgb('#141b26')), c)
    wall = np.char.startswith(who.astype(str), 'wall'); c = np.where((wall & ~side)[..., None], 1 - (1 - c) * .75, c); c = np.where(lo('cut')[..., None], rgb('#ffffff'), c); c = np.where(lo('floor', 'floor2')[..., None], rgb('#f0dfbf'), c)
    rim, cr = edges(idx, N, z, col); strong = nd.binary_dilation(lo('you', 'death', 'ball'), iterations=2); fat = nd.binary_dilation(rim > 0, iterations=1) * 1.; fat = np.where(strong, nd.binary_dilation((rim > 0) & strong, iterations=3) * 1., fat); thin = nd.gaussian_filter(nd.binary_dilation(cr > 0, iterations=1) * .55, .4); ink = np.clip(np.maximum(nd.gaussian_filter(fat, .7), thin), 0, 1)[..., None]
    c = np.where(hit[..., None], c, 1.); c = c * (1 - ink) + rgb(line) * ink; a = np.clip(nd.gaussian_filter(nd.binary_dilation(hit, iterations=3) * 1., .7), 0, 1)[..., None]; return half(c), half(a)


def contraption():
    """A Sunday page from the thirties: black lines by hand, colours as dots, a little beside them."""
    e, idx, who = parts('contraption'); col = srgb(e['Diffuse Color'][..., :3]); N = e['Normal']; z = e['Depth'][..., 0]; h, w = idx.shape; lo = lambda *n: np.isin(who, n); tone = lum(srgb(e['Combined'][..., :3])); y, x = np.mgrid[0:h, 0:w]; hit = idx > 0; k = h / 2160
    rim, cr = edges(idx, N, z, col, .5, .12, .12); hero = nd.binary_dilation(lo('you', 'death', 'ball'), iterations=3); wide = 2.2 + .9 * noise(h, w, 30 * k, 4); far = nd.distance_transform_edt(rim < 1); bold = np.clip(np.where(hero, wide + 1.6, wide) * k + .5 - far, 0, 1); far = nd.distance_transform_edt(cr < 1); ink = np.maximum(bold, np.clip((1.2 + .5 * noise(h, w, 22 * k, 7)) * k + .5 - far, 0, 1) * .9)
    L = lum(col); d = np.clip(1.02 - tone / np.maximum(L, .08) * .92, 0, 1) * .55 + np.clip(.62 - L, 0, 1) * .55; d = nd.gaussian_filter(np.where(hit & ~lo('cut', 'puddle', 'flood', 'drops'), d, 0), 1.2 * k); sh = noise(h, w, 40 * k, 3) * 3 * k
    def hatch(a, q, gap): a = math.radians(a); u = (x * math.cos(a) + y * math.sin(a) + sh) / (gap * k); p = np.abs(u - np.rint(u)) * gap; return np.clip(q * gap / 2 - p + .5, 0, 1) * (q > .06)
    ink = np.maximum(ink, hatch(48, np.clip((d - .10) * 1.05, 0, .55), 11)); ink = np.maximum(ink, hatch(-42, np.clip((d - .34) * 1.2, 0, .6), 11)); black = (lo('death') & (L < .5)) | (lo('ball') & (L < .5)); gleam = hatch(20, np.clip((tone - .10) * 1.5, 0, .22), 13); ink = np.where(black, np.clip(.97 - gleam, 0, 1), ink)
    # Sunday colours
    c = L[..., None] + (col - L[..., None]) * 1.35; c = 1 - (1 - np.clip(c, 0, 1)) * .80; c = np.where(lo('you')[..., None] & (col[..., 2] > col[..., 0] * 1.5)[..., None], rgb('#4a9be8'), c); c = np.where(lo('puddle', 'flood', 'drops')[..., None], rgb('#8fd6f2'), c); c = np.where((lo('cut') | black | ~hit | (lo('death') & (L >= .5)))[..., None], 1., c); paper = rgb('#f3e7cb') * (1 + noise(h, w, 2, 1) * .012 + noise(h, w, 90, 2) * .016)[..., None]; out = paper.copy()
    for v, (ch, ang, off) in zip([1 - c[..., i] for i in range(3)], (('#1f9ed6', 15, (3, 4)), ('#e0357c', 75, (-3, 2)), ('#f7cf1e', 0, (2, -3)))):
        t = math.radians(ang); u, q = (x * math.cos(t) + y * math.sin(t)) / (9.5 * k), (-x * math.sin(t) + y * math.cos(t)) / (9.5 * k); s = (np.cos(2 * np.pi * u) + np.cos(2 * np.pi * q)) / 4 + .5; v = np.roll(np.clip(v, 0, 1), off, (0, 1)); dots = np.where(v > .9, 1, np.where(v < .05, 0, np.clip((v - s) * 3 + .5, 0, 1))); a = (dots * .62 + v * .38)[..., None]; out = out * (1 - a * (1 - rgb(ch)))
    ink = np.clip(ink * (1 + noise(h, w, 1.5, 6) * .05) , 0, 1)[..., None]; out = out * (1 - ink * .94) + rgb('#1b1716') * ink * .94
    dx, dy = noise(h, w, 46 * k, 11) * 2.0 * k, noise(h, w, 46 * k, 12) * 2.0 * k; out = np.stack([nd.map_coordinates(out[..., i], (y + dy, x + dx), order=1, mode='nearest') for i in range(3)], -1); save(half(out), 'contraption_done.png')


def card():
    c, a = printed('card'); i, _ = printed('inset'); save(np.concatenate([np.clip(c, 0, 1), a], -1), 'card_done.png'); save(i, 'inset_done.png')


def clay():
    c = load('clay.png'); h, w = c.shape[:2]; y, x = np.mgrid[0:1:h * 1j, 0:1:w * 1j]; c = glow(c, .8, (8, .3), (50, .4)); g = lum(c)[..., None]; c = g + (c - g) * 1.10; c = np.clip(c, 0, 1); c = c + .10 * c * (1 - c) * (2 * c - 1) * 2; c = c * np.array([1.05, 1.02, .97]) * 1.05; c = c * (1 - .9 * (((x - .5) ** 2 + (y - .5) ** 2) ** 1.5))[..., None]; save(c + noise(h, w, .7, 2)[..., None] * .008, 'clay_done.png')


def thriller():
    c = load('thriller.png'); h, w = c.shape[:2]; y, x = np.mgrid[0:1:h * 1j, 0:1:w * 1j]; c = glow(c, .72, (4, .35), (26, .35), (110, .5)); hot = nd.gaussian_filter(np.clip(c - .95, 0, 1), (1.0, 90, 0)) * np.array([.5, .8, 1.2]); c = c + hot; g = lum(c)[..., None]; dark = np.clip(1 - g * 2.4, 0, 1); c = c + dark * np.array([-.010, .008, .016]); c = g + (c - g) * 1.02; c = np.clip(c, 0, 1); c = c + .22 * c * (1 - c) * (2 * c - 1) * 2; c = c * (1 - 1.5 * (((x - .5) ** 2 + (y - .52) ** 2) ** 1.5))[..., None]; save(c + noise(h, w, .7, 2)[..., None] * .016, 'thriller_done.png')


if __name__ == '__main__':
    for l in sys.argv[1:] or ['card', 'clay', 'contraption', 'thriller']: globals()[l]()
