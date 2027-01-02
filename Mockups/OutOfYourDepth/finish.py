"""What's done after Blender: python finish.py [look ...], from $DEPTH_WORK's renders to <look>_done.png there."""
import sys, os, json
HERE = os.path.dirname(os.path.abspath(__file__)); os.environ['SHOTGUN_WORK'] = os.environ.get('DEPTH_WORK', '/tmp/depth'); sys.path.insert(0, os.path.join(HERE, '../../Art/Shotgun/source'))
from press import *
Y, X = np.mgrid[0:1:1080j, 0:1:1920j]; EDGE = ((X - .5) ** 2 + ((Y - .5) * .9) ** 2)[..., None]
def soft(a, lo, hi): t = np.clip((a - lo) / (hi - lo), 0, 1); return t * t * (3 - 2 * t)

def deepend():
    c = load('deepend.png') ** 2.2; down = soft(Y, .30, 1.05)[..., None]; c = c * (1 - down * np.array([.93, .72, .62])); c = c * np.array([.86, 1.0, 1.02]); g = lum(c)[..., None]; c = np.clip(c, 0, None); c = c * (c / (c + .09)) ** .75 * 1.55  # darker where it's dark
    hot = np.clip(c - .32, 0, 1); c = c + blur(hot, 5) * .30 + blur(hot, 26) * .30 + blur(hot, 90) * .25; c = np.clip(c * (1 - EDGE * 1.7), 0, None) ** (1 / 2.2); g = lum(c)[..., None]; c = g + (c - g) * 1.16; save(c + np.array([0, .010, .016]) + noise(1080, 1920, .6)[..., None] * .010, 'deepend_done.png')

def lens(R, eye, P, f=960 / np.tan(np.radians(63 / 2))): q = (P - eye) @ R; z = -q[:, 2]; return 960 + q[:, 0] / z * f, 540 - q[:, 1] / z * f, z

def soundings():
    d = np.load(os.path.join(W, 'soundings.npz')); P, far, w, see, src = d['p'], d['far'], d['w'], d['see'], d['src']; x, y, z = lens(d['R'], d['eye'], P); FRONT = 23.9; face = np.abs(((d['eye'] - P) / np.linalg.norm(d['eye'] - P, axis=1, keepdims=True) * d['n']).sum(1)); ahead = (far >= FRONT) & (src == 0); k = (z > .3) & (~ahead | (w == 0)) & (x > -4) & (x < 1924) & (y > -4) & (y < 1084)
    t = np.clip(far / 30, 0, 1)[:, None]; c = rgb('#14c09a') * (1 - t) + rgb('#2350b4') * t; c = c * 1.0; pale = rgb('#ffe6b4')
    for who, col, s in ((1, '#3a8cff', .95), (2, '#ff3d2e', 1.1), (3, '#ff3d2e', 1.0), (4, '#f0a99a', .6)): c[w == who] = rgb(col) * s
    for who, s in ((5, .55), (6, 1.15), (7, 1.5)): c[w == who] = pale * s
    sub_ = np.isin(w, (1, 2, 3)); own = d['c'] ** (1 / 2.2); white = sub_ & (own.min(1) > .55); c[white] = pale * .9; c *= (np.where(src == 1, .20 + 1.5 * (1 - face) ** 1.6, .30 + .45 * face + .9 * (1 - face) ** 2))[:, None] * np.random.RandomState(2).uniform(.45, 1.3, len(c))[:, None]; edge = np.exp(-((FRONT - far) / .55) ** 2)[:, None] * (src == 0)[:, None]; c = c * (1 + 1.4 * edge) + rgb('#9dfff0') * edge * .55; c[ahead] = c[ahead] * .16; c *= np.where(see, 1, .07)[:, None]
    im = np.zeros((1080 * 2, 1920 * 2, 3)); big = np.where(z < 9, 1.25, 1.)  # twice the size, so that they're fine
    def dab(xx, yy, cc): xi, yi = np.rint(xx).astype(int), np.rint(yy).astype(int); ok = (xi >= 0) & (xi < 3840) & (yi >= 0) & (yi < 2160); i = yi[ok] * 3840 + xi[ok]; [np.add(im[..., q].reshape(-1), np.bincount(i, cc[ok, q], 3840 * 2160), out=im[..., q].reshape(-1)) for q in range(3)]
    for dx in (0, 1):
        for dy in (0, 1): dab(x[k] * 2 + dx, y[k] * 2 + dy, c[k] * big[k, None])
    im = np.minimum(im, 2.2).reshape(1080, 2, 1920, 2, 3).mean((1, 3)) * 1.55; im = im + blur(im, 1.1) * .35 + blur(im, 7) * .30 + blur(im, 40) * .38; im = 1 - np.exp(-im * 1.7); save(im * (1 - EDGE * .6) + np.array([.008, .014, .024]), 'soundings_done.png')

def engraving():
    """Lines that follow the shape, thick where it's dark. Then somebody has coloured it in by hand."""
    e = exr('engraving'); names = {int(k): v for k, v in json.load(open(os.path.join(W, 'engraving_names.json'))).items()}; up = 1920 / e['Combined'].shape[1]
    idx = np.rint(e['Object Index'][..., 0]).astype(int); hit = idx > 0; bad = np.abs(e['Object Index'][..., 0] - idx) > 1e-3; near = nd.distance_transform_edt(bad, return_distances=False, return_indices=True); e = {k: v[tuple(near)] for k, v in e.items()}; idx = idx[tuple(near)]
    if up != 1: e = {k: nd.zoom(v, (up, up, 1), order=0) for k, v in e.items()}; idx = nd.zoom(idx, up, order=0); hit = nd.zoom(hit, up, order=0)
    hit = idx > 0; who = np.array([''] + [names.get(i, '') for i in range(1, idx.max() + 1)], object)[idx]; P, N, z = e['Position'], e['Normal'], e['Depth'][..., 0]; h, w = idx.shape; yy, xx = np.mgrid[0:h, 0:w]; al = lum(e['Diffuse Color']); tone = srgb(e['Combined'][..., :3]); tone = lum(tone); dark = 1 - np.clip(tone, 0, 1)
    sub_ = np.isin(who, ('you', 'rival', 'lure')); beast = np.isin(who, ('body', 'fins', 'flesh')); tooth = np.isin(who, ('teeth', 'eyes')); land = hit & ~sub_ & ~beast & ~tooth; fog = soft(z, 10, 62)
    def bite(m, lo, hi, g=1.0): a, b = np.percentile(tone[m], [3, 96]); t = np.clip((tone - a) / (b - a), 0, 1) ** g; return hi + (lo - hi) * t  # its own darkest and lightest, as the plate has them
    cols = e['Diffuse Color'][..., :3]; gum = (who == 'body') & (cols[..., 0] < .035)
    dark = np.where(land, bite(land, .10, .80, .8) * (1 - fog) + .46 * fog, dark); dark = np.where(beast, bite(beast, .05, .97, .62), dark); dark = np.where(tooth, bite(tooth, .0, .55, .8), dark); dark = np.where(sub_, bite(sub_, .03, .86, .70), dark)
    sea = np.clip(.20 + .34 * soft(Y, -.05, .45) + .30 * np.exp(-((X - .46) ** 2 * 1.6 + (Y - .36) ** 2 * 2.2) / .05), .05, .78); dark = np.where(hit, nd.gaussian_filter(dark, .8), sea)
    def lines(u, d, gap, soft_=1.0):
        """Ink where u passes a whole number: one line every gap pixels or so, as thick as d asks."""
        gy, gx = np.gradient(u); edge = (nd.maximum_filter(idx, 3) != nd.minimum_filter(idx, 3)); g = np.hypot(gx, gy); g = np.where(edge, np.nan, g); q = nd.distance_transform_edt(edge, return_distances=False, return_indices=True); g = np.maximum(nd.gaussian_filter(g[tuple(q)], 1.5), 1e-5)
        L = np.log2(g * gap); l0 = np.floor(L); fr = L - l0; out = 0
        for odd in (0, 1):  # every other line thins out where they crowd
            s = 2.0 ** (l0 + 1); v = u / s + .5 * odd; px = np.abs(v - np.rint(v)) * s / g; wide = d * gap * (1.15 if not odd else 1.15 * np.clip(1.6 * (1 - fr), 0, 1)) * (1 + .0 * fr); out = np.maximum(out, np.clip(wide / 2 - px + .5, 0, 1) * np.clip(wide * 1.6, 0, 1))
        return out
    def dot(a, k): a = np.array(a, float); return (P @ (a / np.linalg.norm(a))) * k
    wav = noise(h, w, 60, 3) * 7 + noise(h, w, 24, 4) * 1.6; duty = np.clip(dark, 0, 1)
    flat = (yy + wav) / 1.0; a = lines(np.where(hit, 0, flat), np.clip(duty * .95, 0, .78), 6.4); b = lines(np.where(hit, 0, (yy * .55 + xx * .84 + wav)), np.clip((duty - .55) * 1.3, 0, .5), 6.4); ink = np.where(hit, 0, 1 - (1 - a) * (1 - b))
    for m, d1, d2, d3, gap in ((beast | tooth, (.20, .95, .42), (.9, -.15, .55), (-.6, .3, .8), 6.2), (sub_, (.12, 1, .10), (.25, .1, 1), (1, 0, .6), 5.0), (land, (.25, .45, 1), (1, .5, .25), (-.8, .6, .7), 6.0)):
        Q = [lines(np.where(m, dot(v, 20), 0), dd, gap) for v, dd in ((d1, np.clip(duty * .80, 0, .76)), (d2, np.clip((duty - .50) * 1.25, 0, .6)), (d3, np.clip((duty - .80) * 2.6, 0, .55)))]; ink = np.where(m, 1 - (1 - Q[0]) * (1 - Q[1]) * (1 - Q[2]), ink)
    ink = np.where(tooth & (dark < .30), ink * soft(dark, .1, .3), ink)
    rim = np.zeros((h, w)); crease = rim.copy()
    for ax in (0, 1): j, n_, z_ = np.roll(idx, 1, ax), np.roll(N, 1, ax), np.roll(z, 1, ax); rim = np.maximum(rim, (j != idx) * 1.); crease = np.maximum(crease, ((j == idx) & hit & (((n_ * N).sum(-1) < .55) | (np.abs(z_ - z) > .05 * np.minimum(z, z_)))) * 1.)
    bold = nd.gaussian_filter(nd.binary_dilation((rim > 0) & (sub_ | beast | tooth), iterations=1) * 1., .6); thin = nd.gaussian_filter(np.maximum(crease, rim), .5) * 1.1; ink = np.maximum(ink, np.maximum(np.clip(bold * 1.3, 0, 1), np.clip(thin, 0, .9)))
    # the ping: rings of bare paper between two fine lines
    sp = json.load(open(os.path.join(W, 'engraving.json'))); cx, cy = sp['you'][0] + 8, sp['you'][1] + 130; r = np.hypot(xx - cx, (yy - cy) * 1.06) + noise(h, w, 30, 9) * .6; over = ~(who == 'you')
    for i, R in enumerate((330, 452, 590, 745, 920, 1115)): q = np.abs(r - R); wd = 4.6 - i * .45; ink = np.where(over, ink * (1 - np.clip(wd - q + .5, 0, 1) * .96), ink); ink = np.where(over, np.maximum(ink, np.clip(1.25 - np.abs(q - wd), 0, 1)), ink)
    ink = np.clip(ink + noise(h, w, .9, 6) * .05 * (ink > .1), 0, 1) * np.clip(.93 + noise(h, w, 40, 7) * .05, .7, 1)
    paper = rgb('#efe3c6') * (1 + noise(h, w, 1.2, 1) * .012 + noise(h, w, 120, 2) * .020)[..., None]; tint = np.ones((h, w, 3)); chroma = cols.max(-1) - cols.min(-1); blot = lambda s: np.clip(.86 + noise(h, w, 26, s) * .10, .5, 1)[..., None]
    def wash(m, c, k, s=11): a_ = (nd.gaussian_filter(np.roll(m * 1., (2, 2), (0, 1)), 1.4)[..., None]) * k * blot(s); tint[:] = tint * (1 - a_ * (1 - rgb(c)))
    wash(~hit, '#7fb0a6', .62); wash(land, '#a9a886', .5, 12); wash(beast, '#8d9a8c', .55, 13); pass
    for q, c_ in (('you', '#3f83d6'), ('rival', '#dd4a38'), ('lure', '#dd4a38')): m = who == q; wash(m & (chroma > .12) & ~((cols[..., 0] > cols[..., 2]) & (cols[..., 1] > cols[..., 2] * 1.6)), c_, .92, 14); wash(m & (cols[..., 0] > cols[..., 2] * 1.5) & (cols[..., 1] > cols[..., 2] * 1.6), '#e0b04a', .85, 15)
    wash(who == 'eyes', '#e9dc8e', .7, 16); c = paper * tint; black = rgb('#1d1a1c'); c = c * (1 - ink[..., None] * .93) + black * ink[..., None] * .93
    # the plate: bare paper round it, two rules, and the press's dent
    x0, y0, x1, y1 = 74, 58, 1920 - 74, 1080 - 118; out = (xx < x0) | (xx >= x1) | (yy < y0) | (yy >= y1); c = np.where(out[..., None], paper, c)
    for o, t in ((0, 1.6), (9, 3.4)): d_ = np.maximum(np.maximum(x0 - o - xx, xx - x1 - o), np.maximum(y0 - o - yy, yy - y1 - o)); l = np.clip(t / 2 + .5 - np.abs(d_), 0, 1)[..., None]; c = c * (1 - l) + black * l
    d_ = np.maximum(np.maximum(30 - xx, xx - 1890), np.maximum(24 - yy, yy - 1058)); c = c * (1 - .09 * np.exp(-(d_ / 2.) ** 2))[..., None]; c = c * (1 - soft(EDGE[..., 0], .2, .5) * .22)[..., None]; fox = np.clip(noise(h, w, 5, 20) - 2.7, 0, 1)[..., None]; save(c * (1 - fox * np.array([.1, .25, .4])), 'engraving_done.png')

def porthole():
    c = load('porthole.png') ** 2.2; hot = np.clip(c - .45, 0, 1); c = c + blur(hot, 4) * .25 + blur(hot, 22) * .40 + blur(hot, 80) * .55; c = np.clip(c * 1.08 * (1 - EDGE * 1.1), 0, None) ** (1 / 2.2); g = lum(c)[..., None]; c = c + np.array([.0, .008, .016]) * (1 - np.clip(g * 2.5, 0, 1)); save(c + noise(1080, 1920, .7)[..., None] * .008, 'porthole_done.png')

if __name__ == '__main__': [globals()[l]() for l in (sys.argv[1:] or ['deepend', 'engraving', 'porthole', 'soundings'])]
