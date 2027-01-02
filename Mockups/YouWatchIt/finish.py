"""What's done after Blender: python finish.py [look ...], from $WATCH_WORK's renders to <look>_done.png there."""
import sys, os, json, math
HERE = os.path.dirname(os.path.abspath(__file__)); os.environ['SHOTGUN_WORK'] = os.environ.get('WATCH_WORK', '/tmp/watch'); sys.path.insert(0, os.path.join(HERE, '../../Art/Shotgun/source'))
from press import *
Y, X = np.mgrid[0:1:1080j, 0:1:1920j]; EDGE = ((X - .5) ** 2 + ((Y - .5) * .9) ** 2)[..., None]
def soft(a, lo, hi): t = np.clip((a - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)
def glow(c, over, *k): hot = np.clip(c - over, 0, 1.5); return c + sum(blur(hot, r) * a for r, a in k)

def doomtown():  # a slide from 1955: warm, a little faded
    c = load('doomtown.png') ** 2.2; c = glow(c, .7, (6, .2), (40, .25)); c = np.clip(c * (1 - EDGE * .75), 0, 1) ** (1 / 2.2); g = lum(c)[..., None]; c = g + (c - g) * 1.10; c = c * np.array([1.03, 1.0, .93]) + (1 - c) ** 3 * np.array([.050, .022, .030]); save(c + noise(1080, 1920, .8)[..., None] * .013, 'doomtown_done.png')

def tailor():
    c = load('tailor.png') ** 2.2; c = glow(c, .4, (4, .25), (24, .35), (90, .5)); c = np.clip(c * (1 - EDGE * 1.25), 0, None); c = (c / (1 + c * .25)) ** (1 / 2.2); g = lum(c)[..., None]; c = c + np.array([-.004, .006, .020]) * (1 - np.clip(g * 3, 0, 1)); save(c + noise(1080, 1920, .8)[..., None] * .012, 'tailor_done.png')

def mall():
    c = load('mall.png') ** 2.2; c = glow(c, .45, (4, .22), (20, .32), (80, .42)); c = np.clip(c * (1 - EDGE * .7), 0, None); c = (c / (1 + c * .18)) ** (1 / 2.2); d = 1.6; c = np.stack([nd.shift(c[..., 0], (0, d), order=1, mode='nearest'), c[..., 1], nd.shift(c[..., 2], (0, -d), order=1, mode='nearest')], -1); save(c + noise(1080, 1920, .8)[..., None] * .010, 'mall_done.png')

def ink():
    """Black lines on cream paper that follow the shapes, closer together where it's dark. Only the two of you have a colour."""
    e = exr('ink'); names = {int(k): v for k, v in json.load(open(os.path.join(W, 'ink_names.json'))).items()}; up = 1920 / e['Combined'].shape[1]; raw = e['Object Index'][..., 0]; near = nd.distance_transform_edt(np.abs(raw - np.rint(raw)) > 1e-3, return_distances=False, return_indices=True); e = {k: v[tuple(near)] for k, v in e.items()}
    if up != 1: e = {k: nd.zoom(v, (up, up, 1), order=0) for k, v in e.items()}
    idx = np.rint(e['Object Index'][..., 0]).astype(int); hit = idx > 0; who = np.array([''] + [names.get(i, '') for i in range(1, idx.max() + 1)], object)[idx]; P, N, z = e['Position'], e['Normal'], e['Depth'][..., 0]; h, w = idx.shape; yy, xx = np.mgrid[0:h, 0:w]; cols = e['Diffuse Color'][..., :3]
    tone = lum(srgb(e['Combined'][..., :3])); it, you, rival = who == 'it', who == 'you', who == 'rival'; folk_ = you | rival; chroma = cols.max(-1) - cols.min(-1); paint = folk_ & (chroma > .16); skin_ = folk_ & (cols[..., 0] > cols[..., 1]) & (cols[..., 1] > cols[..., 2]) & (chroma > .05)
    dark = 1 - np.clip(tone, 0, 1); room = ~it & ~folk_; far = soft(z, 3, 9); gloom = soft(np.hypot((X - .58) * 1.1, Y - .36), .10, .66); dark = np.where(room, np.clip(dark * .82 + .30 * gloom - .06, .02, .93), dark); dark = np.where(it & (tone > .55), dark * .45, np.where(it, np.clip(dark * 1.06, 0, .97), dark)); dark = np.where(folk_, np.clip(dark * .80 - .10, 0, .8), dark); dark = np.where(np.isin(who, ('moon',)), 0, dark); dark = nd.gaussian_filter(dark, .8)
    def lines(u, d, gap):
        """Ink where u passes a whole number: one line every gap pixels or so, as thick as d asks."""
        gy, gx = np.gradient(u); edge = nd.maximum_filter(idx, 3) != nd.minimum_filter(idx, 3); g = np.hypot(gx, gy); q = nd.distance_transform_edt(edge, return_distances=False, return_indices=True); g = np.maximum(nd.gaussian_filter(g[tuple(q)], 1.5), 1e-5); L = np.log2(g * gap); l0 = np.floor(L); fr = L - l0; out = 0
        for odd in (0, 1): s = 2.0 ** (l0 + 1); v = u / s + .5 * odd; px = np.abs(v - np.rint(v)) * s / g; wide = d * gap * (1.15 if not odd else 1.15 * np.clip(1.6 * (1 - fr), 0, 1)); out = np.maximum(out, np.clip(wide / 2 - px + .5, 0, 1) * np.clip(wide * 1.6, 0, 1))
        return out
    shake = noise(h, w, 34, 3) * 2.6 + noise(h, w, 9, 4) * .55; d = np.clip(dark, 0, 1)
    def hatch(a, dd, gap, k): a = math.radians(a); return lines(xx * math.cos(a) + yy * math.sin(a) + shake * k, dd, gap)
    A = [hatch(52, np.clip(d * .86, 0, .62), 5.2, 1), hatch(-38, np.clip((d - .36) * 1.15, 0, .58), 5.4, 1.1), hatch(8, np.clip((d - .62) * 1.7, 0, .6), 5.0, .9), hatch(84, np.clip((d - .80) * 3.2, 0, .6), 5.0, 1.)]; flat = 1 - np.prod([1 - a for a in A], 0)
    dot = lambda a, k: (P @ (np.array(a, float) / np.linalg.norm(a))) * k
    B_ = [lines(np.where(it | folk_, dot(a, 20), 0) + shake * .004, q, g) for a, q, g in (((.15, .25, 1), np.clip(d * .84, 0, .70), 5.2), ((.9, .1, .5), np.clip((d - .45) * 1.25, 0, .62), 5.4), ((-.8, .3, .6), np.clip((d - .72) * 2.4, 0, .6), 5.0))]; form = 1 - np.prod([1 - b for b in B_], 0)
    ink_ = np.where(it | folk_, form, flat); rim = np.zeros((h, w)); crease = rim.copy()
    for ax in (0, 1): j, n_, z_, t_ = np.roll(idx, 1, ax), np.roll(N, 1, ax), np.roll(z, 1, ax), np.roll(lum(cols), 1, ax); rim = np.maximum(rim, (j != idx) * 1.); crease = np.maximum(crease, ((j == idx) & hit & (((n_ * N).sum(-1) < .62) | (np.abs(z_ - z) > .045 * np.minimum(z, z_)) | (np.abs(t_ - lum(cols)) > .14))) * 1.)
    bold = nd.gaussian_filter(nd.binary_dilation((rim > 0) & nd.binary_dilation(it | folk_, iterations=2), iterations=1) * 1., .6); thin = nd.gaussian_filter(np.maximum(crease, rim), .55) * 1.15; ink_ = np.maximum(ink_, np.maximum(np.clip(bold * 1.35, 0, 1), np.clip(thin, 0, .95))); halo = nd.binary_dilation(it, iterations=5) & ~it & ~you; ink_ = np.where(halo & (bold < .2), ink_ * .12, ink_)
    ink_ = np.clip(ink_ + noise(h, w, .9, 6) * .06 * (ink_ > .1), 0, 1); paper = rgb('#f1e9d6') * (1 + noise(h, w, 1.2, 1) * .010 + noise(h, w, 120, 2) * .014)[..., None]; c = paper.copy(); blot = np.clip(.90 + noise(h, w, 22, 11) * .07, .6, 1)[..., None]
    def wash(m, col, k): a = nd.gaussian_filter(np.roll(m * 1., (1, 2), (0, 1)), 1.1)[..., None] * k * blot; c[:] = c * (1 - a * (1 - rgb(col)))
    wash(you & (cols[..., 2] > cols[..., 0] * 1.5), '#2f74d0', .95); wash(rival & (cols[..., 0] > cols[..., 1] * 3) , '#d23428', .95); black = rgb('#17151a'); c = c * (1 - ink_[..., None] * .95) + black * ink_[..., None] * .95
    # the page: a ragged edge to the drawing, and room for two lines of verse
    x0, y0, x1, y1 = 96, 54, 1920 - 96, 1080 - 150; r = np.minimum(np.minimum(xx - x0, x1 - xx), np.minimum(yy - y0, y1 - yy)) + noise(h, w, 5, 9) * 1.2; out = np.clip(r + .5, 0, 1)[..., None]; c = paper * (1 - out) + c * out; l = np.clip(1.5 - np.abs(r), 0, 1)[..., None]; c = c * (1 - l) + black * l; save(c * (1 - soft(EDGE[..., 0], .22, .5) * .10)[..., None], 'ink_done.png')

if __name__ == '__main__':
    [globals()[l]() for l in (sys.argv[1:] or ['doomtown', 'tailor', 'ink', 'mall'])]
