"""The flat pictures: the tracks' lines, the printed rug, the chalk on the road, boards and banners."""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import gaussian_filter
from kit import fbm, noise, soft
import finish

RUG = [(-7.2, -3.6), (-5.6, -4.1), (-2, -4.1), (1.6, -4.1), (3.2, -3.2), (3.6, -1.6), (5.0, -.6), (7.0, -.4), (7.8, 1.0), (7.6, 3.2), (6.2, 4.0), (3.0, 3.9), (1.0, 3.7), (.3, 2.2), (-.4, .2), (-2.2, -.7), (-4.0, -.1), (-4.3, 1.8), (-4.7, 3.6), (-6.4, 4.0), (-7.7, 3.0), (-7.9, 0), (-7.9, -2.3)]
DIRT = [(-6.8, -3.7), (-4.0, -4.3), (-1.0, -3.9), (1.6, -4.2), (3.5, -3.5), (4.2, -1.8), (6.2, -1.2), (7.8, .4), (7.2, 2.8), (5.2, 3.9), (3.2, 2.9), (2.2, .9), (.4, -.2), (-1.7, .4), (-2.4, 2.6), (-4.2, 4.0), (-6.4, 4.0), (-7.4, 2.4), (-6.5, .6), (-6.6, -1.0), (-7.8, -2.3)]
JUMP = (.085, .028, .004, .55)
CHALK = [(-7.3, -2.6), (-5.8, -3.9), (-3.4, -3.5), (-1.5, -1.7), (1.0, 1.0), (3.2, 3.2), (5.8, 3.8), (7.8, 2.4), (7.7, .0), (6.0, -1.9), (3.7, -2.7), (1.5, -1.6), (-.2, .2), (-1.8, 2.1), (-3.6, 3.5), (-5.8, 3.7), (-7.7, 2.2), (-8.1, -.2)]
ARCADE = [(-7.2, -4.2), (-4.6, -4.9), (-1, -4.9), (2.6, -4.9), (6.4, -4.7), (7.9, -3.2), (6.9, -1.5), (4.2, -1.2), (2.6, .0), (4.2, 1.3), (7.0, 1.5), (8.0, 2.9), (6.6, 4.1), (3, 4.0), (.2, 3.6), (-1.1, 1.8), (-1.0, -.6), (-2.7, -2.1), (-4.4, -1.2), (-4.5, 1.4), (-5.3, 3.5), (-7.2, 3.5), (-8.1, 1.4), (-8.1, -2)]
HAY = [(-6.1, -2.6), (-5.95, -2.0), (5.6, -3.1), (4.8, -3.1), (4.0, -3.1), (5.4, 2.75), (4.6, 2.75), (9.1, -.2), (9.1, .5)]
TYRES = [(-2.75, -.2), (-2.75, .5), (1.2, -.1), (1.2, .6), (-9.3, -3.9), (9.2, -4.6), (9.25, 4.4)]
TREES = [(-6.4, .3), (-6.2, 1.3), (-2.8, 2.6), (-2.2, 3.6), (-3.4, 1.7), (2.6, 2.3), (1.2, 1.9), (-9.5, .8), (-9.4, 2.2), (9.5, 1.8), (-.2, -2.9), (1.6, -2.8), (.7, -2.2), (9.4, -2.0)]


class Pen:
    """Draws in the world's own measure onto a picture."""
    def __init__(s, X, Y, k, base, mode='RGB'): s.X, s.Y, s.k = X, Y, k; s.im = Image.new(mode, (int((X[1] - X[0]) * k), int((Y[1] - Y[0]) * k)), base); s.d = ImageDraw.Draw(s.im)
    def q(s, p): return [((x - s.X[0]) * s.k, (s.Y[1] - y) * s.k) for x, y in p]
    def poly(s, p, c): s.d.polygon(s.q(p), fill=c)
    def rect(s, x, y, w, h, c): s.poly([(x, y), (x + w, y), (x + w, y + h), (x, y + h)], c)
    def disc(s, x, y, r, c, ry=None): ry = ry or r; s.d.ellipse([*s.q([(x - r, y + ry)])[0], *s.q([(x + r, y - ry)])[0]], fill=c)
    def line(s, p, w, c, closed=False):
        q = s.q(p); q = q + q[:2] if closed else q; w = int(w * s.k); s.d.line(q, fill=c, width=w, joint='curve')
        if w > 5: [s.d.ellipse((x - w / 2, y - w / 2, x + w / 2, y + w / 2), fill=c) for x, y in (q[0], q[-1])]
    def text(s, x, y, t, size, c, font='LilitaOne'): s.d.text(s.q([(x, y)])[0], t, font=finish.font(font, size * s.k), fill=c, anchor='mm')


def checks(p, track, u, m, rows, a, b, step):
    for i in range(rows):
        for j in range(m):
            c = lambda e, f: tuple((lambda q: q[0] + np.array((math.cos(math.radians(q[1])), math.sin(math.radians(q[1])))) * (i + e) * step)(track.at(u, (j + f - m / 2) * step)))
            col = a if (i + j) % 2 else b
            if col is not None: p.poly([c(0, 0), c(1, 0), c(1, 1), c(0, 1)], col)


def arrow(track, u, off, l, w):
    (x, y), a = track.at(u, off); c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
    return [(x + c * i * l - s * j * w, y + s * i * l + c * j * w) for i, j in ((.5, 0), (0, .5), (0, .18), (-.5, .18), (-.5, -.18), (0, -.18), (0, -.5))]


def rug(t):
    p = Pen((-9.3, 9.3), (-5.9, 5.9), 170, '#5fae57'); W = '#f6f2e4'; road, side = '#5a6070', '#7d8494'
    for x, y, w, h, c in ((-9.3, -5.9, 3, 1.1, '#4c9a4f'), (-3.4, .7, 3, 3, '#7cc466'), (4.4, .6, 2.5, 2.3, '#7cc466'), (-6.8, -3, 5, 2, '#74bd62'), (8.7, -5.9, .6, 11.8, '#4c9a4f')): p.rect(x, y, w, h, c)
    for a in ([(-9.3, -.9), (-3.0, -2.4), (-2.6, -4.1)], [(-6.2, 5.9), (-6.2, 4)], [(1.9, 5.9), (1.9, 3.9)], [(9.3, 1.2), (7.8, 1.2)], [(3.5, -2.2), (6.2, -3.4), (9.3, -3.2)], [(-1.2, -5.9), (-1.2, -4.1)], [(-4.2, 1.5), (-1.9, 1.7), (-.2, 1.3)]): p.line(a, 1.06, W); p.line(a, .94, side); p.line(a, .05, W)
    [p.disc(*q, w / 2, c) for w, c in ((t.wide + .16, W), (t.wide, road)) for q in t.p[::3]]
    n = 62
    for i in range(n): p.line([t.at((i + f) / n)[0] for f in (0, .25, .5)], .085, '#ffd84a')
    for u in (.20, .33, .455, .62, .79, .92): p.poly(arrow(t, u, .47, .8, .55), W)
    checks(p, t, .012, 9, 3, W, '#20242e', .205)
    for u in (.29, .70):  # a crossing
        for j in range(5): (a, b) = (t.at(u, -.76 + j * .38)[0], t.at(u + .014, -.76 + j * .38)[0]); p.line([a, b], .19, W)
    def house(x, y, w, h, c, r, door='#8a4b2c'):
        p.rect(x + .06, y - .06, w, h, '#3f7f45'); p.rect(x, y, w, h, c); p.poly([(x - .14, y + h), (x + w + .14, y + h), (x + w * .5, y + h + w * .45)], r); p.rect(x + w * .4, y, w * .2, h * .5, door)
        for e in (.10, .68): p.rect(x + w * e, y + h * .45, w * .22, h * .32, '#bfe6f7'); p.rect(x + w * (e + .10), y + h * .45, w * .02, h * .32, W)
    def tree(x, y, r=.30): p.disc(x + .06, y - .06, r, '#3f7f45'); p.disc(x, y, r, '#2f8b45'); p.disc(x - r * .25, y + r * .25, r * .55, '#58b45c')
    for a in ((-6.6, -2.95, 1.0, .75, '#f4c95d', '#c8432f'), (-5.2, -3.0, 1.1, .75, '#f2efe4', '#3b6fb6'), (-3.2, 2.3, 1.1, .85, '#ef8f6b', '#7a3f8f'), (-1.8, 2.5, 1.0, .75, '#f2efe4', '#c8432f'), (5.3, 1.75, 1.0, .7, '#f4c95d', '#3b6fb6'), (5.0, -2.45, 1.0, .7, '#ef8f6b', '#c8432f'), (-9.0, -2.6, .7, .6, '#f2efe4', '#7a3f8f'), (-8.9, 4.6, .8, .6, '#f4c95d', '#3b6fb6'), (3.4, 4.95, .9, .5, '#ef8f6b', '#3b6fb6')): house(*a)
    p.disc(-6.05, 1.3, 1.05, '#e7d9a4', 1.35); p.disc(-6.05, 1.3, .93, '#4aa8dc', 1.22); p.disc(-6.25, 1.55, .5, '#7cc6ec', .55); p.disc(-5.75, .85, .17, W, .12); p.disc(-5.58, .98, .09, W); p.poly([(-5.52, .98), (-5.38, .94), (-5.52, .92)], '#f39a2b')
    p.rect(-.6, -2.85, 3.1, 1.95 - .2, '#3f9b52'); [p.line(q, .05, W, True) for q in ([(-.45, -2.7), (2.35, -2.7), (2.35, -1.25), (-.45, -1.25)],)]; p.line([(.95, -2.7), (.95, -1.25)], .05, W); p.disc(.95, -1.97, .33, W); p.disc(.95, -1.97, .28, '#3f9b52')
    p.disc(8.55, -4.7, .55, '#7d8494'); p.text(8.55, -4.7, 'H', .7, W); p.rect(-3.2, -2.05, 1.3, .7, '#c8432f'); p.text(-2.55, -1.7, 'SHOP', .36, W)
    for x, y in ((-3.6, .95), (-1.0, 2.95), (-2.2, 4.6), (-3.1, 4.4), (-.6, 4.9), (1.6, 1.0), (2.2, .4), (1.8, 2.3), (6.4, 2.6), (6.0, .9), (-7.6, -4.95), (-5.2, -5.35), (-3.4, -5.3), (.6, -5.3), (3.0, -4.9), (4.6, -4.4), (6.9, -1.9), (8.6, -1.5), (-8.9, 1.5), (-6.9, -.2), (6.0, 5.2), (8.7, 5.0), (8.8, 3.1), (1.3, 5.2), (-4.3, 5.1), (-7.9, 5.3)): tree(x, y)
    a = np.asarray(p.im, np.float32) / 255; h, w = a.shape[:2]; return np.clip(a * (.95 + .12 * (fbm((h, w), 300, 3) - .47))[..., None], 0, 1)


def boards(tone=(.62, .42, .25), n=16, shape=(1500, 2000), seed=0):
    h, w = shape; r = np.random.default_rng(seed); y, x = np.mgrid[:h, :w]; b = h // n; row = y // b; off = r.integers(0, w, n + 1)[row]; L = w // 4; plank = row * 7 + (x + off) // L
    tint = r.uniform(.78, 1.14, 1000)[plank % 1000]; g = np.stack([noise((h, w // 24 + 8), 6, s) for s in (1, 2)]).mean(0); from scipy.ndimage import zoom; g = zoom(g, (1, w / g.shape[1]), order=1)[:h, :w]
    gap = np.minimum(np.minimum(y % b, b - y % b), np.minimum((x + off) % L, L - (x + off) % L)); return np.clip(np.array(tone) * (tint * (.72 + .56 * g) * (.45 + .55 * soft(gap, 0, 3)))[..., None], 0, 1)
bench = lambda: boards((.50, .33, .20), 7, (1000, 1900), 4)


def peg():
    h, w = 1100, 2800; y, x = np.mgrid[:h, :w]; a = np.ones((h, w, 3)) * (.20, .27, .36) * (1 + .15 * (fbm((h, w), 300, 3) - .47))[..., None]; d = np.hypot(x % 50 - 25, y % 50 - 25); return a * (.35 + .65 * soft(d, 5, 7))[..., None]


def banner():
    im = Image.new('RGB', (1280, 224), '#f4ead2'); d = ImageDraw.Draw(im)
    for i in range(46):
        for j in range(8):
            if (i + j) % 2 and (i < 8 or i > 37): d.rectangle((i * 28, j * 28, i * 28 + 27, j * 28 + 27), fill='#22201d')
    d.text((644, 112), 'START', font=finish.font('Bungee', 170), fill='#c2321f', anchor='mm'); return np.asarray(im, np.float32) / 255


def chalk(t, X, Y, cars):
    k = 150; h, w = int((Y[1] - Y[0]) * k), int((X[1] - X[0]) * k); r = np.random.default_rng(7); layers = {}
    WH, PI, BL, YE, GR, OR = '#f4f2ea', '#f590b0', '#6fbdf2', '#fbe05e', '#8fd97f', '#f9a452'
    def layer(c):
        if c not in layers: layers[c] = Pen(X, Y, k, 0, 'L')
        return layers[c]
    def stroke(p, c, wide=.10, closed=False, wob=.02):
        p = np.array(list(p) + ([p[0]] if closed else []), float); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]; n = max(6, int(s[-1] / .07)); q = np.stack([np.interp(np.linspace(0, s[-1], n), s, p[:, i]) for i in (0, 1)], -1)
        for j in range(3): layer(c).line([tuple(v) for v in q + gaussian_filter(r.normal(0, 1, q.shape), (4, 0)) * wob * 3 + r.normal(0, .012, 2)], wide * (1 - .25 * j), 150 + 50 * j)
    def fill(p, c, gap=.11, a=35, wide=.07, tone=170):
        m = Pen(X, Y, k, 0, 'L'); m.poly(p, 255); l = Pen(X, Y, k, 0, 'L'); p = np.array(p, float); o = p.mean(0); s = np.abs(p - o).max() * 1.5; u = np.array((math.cos(math.radians(a)), math.sin(math.radians(a)))); v = np.array((-u[1], u[0]))
        for e in np.arange(-s, s, gap): b = o + v * (e + r.normal(0, .02)); l.line([tuple(b - u * s), tuple(b + u * s + v * r.normal(0, .06))], wide, int(tone * r.uniform(.8, 1.1)))
        q = layer(c); q.im.paste(Image.fromarray(np.maximum(np.asarray(q.im), np.minimum(np.asarray(m.im), np.asarray(l.im))))); q.d = ImageDraw.Draw(q.im)
    ring = lambda x, y, a, b=None, n=40, f=0, g=360: [(x + a * math.cos(math.radians(f + (g - f) * i / n)), y + (b or a) * math.sin(math.radians(f + (g - f) * i / n))) for i in range(n + 1)]
    # the track: two edges, left open where it crosses itself
    n = len(t.p); cross = lambda q, i: (lambda j: any(min((v - i) % n, (i - v) % n) > 400 for v in j))(t.tree.query_ball_point(q, t.wide / 2 * .97))
    for s in (1, -1):
        run = []
        for i in range(0, n + 12, 12):
            i %= n; q = t.p[i] + t.side[i] * s * t.wide / 2
            if cross(q, i): (stroke(run, WH, .13) if len(run) > 3 else None); run = []
            else: run.append(q)
        stroke(run, WH, .13)
        for a, b in ((.43, .555), (.865, .985)):  # striped corners
            m = int((b - a) * t.long / .42)
            for j in range(m): q = [t.at(a + (b - a) * (j + f) / m, s * (t.wide / 2 + g))[0] for f, g in ((0, .06), (.8, .06), (.8, .30), (0, .30))]; layer(PI if j % 2 else WH).poly(q, 215)
    for i in range(46):
        u = (i + .2) / 46; q = t.at(u)[0]
        if not cross(q, int(u * n)): stroke([t.at(u)[0], t.at(u + .009)[0]], YE, .07)
    checks(layer(WH), t, .075, 7, 3, 235, None, .235)
    for u in (.40, .615): fill(arrow(t, u, 0, 1.1, .9), YE, .06, 10, .07, 235); stroke(arrow(t, u, 0, 1.1, .9), OR, .06, True)
    # a lake with a shark
    lake = [(-5.5 + (1.35 + .15 * math.sin(a * 3)) * math.cos(a), .0 + (1.55 + .16 * math.cos(a * 4)) * math.sin(a)) for a in np.linspace(0, math.tau, 50)]; fill(lake, BL, .12, 5, .10, 190); stroke(lake, BL, .12, True)
    fin = [(-6.45, -.35), (-6.2, .0), (-5.75, .22), (-5.55, .75), (-5.25, .22), (-4.85, .02), (-4.6, .42), (-4.45, -.05), (-4.6, -.42), (-4.9, -.22), (-5.6, -.45)]; layer(BL).d.polygon(layer(BL).q(fin), fill=0); fill(fin, WH, .05, 60, .07, 235); stroke(fin, WH, .08, True); stroke(ring(-6.08, -.10, .035, n=8), PI, .07, True)
    for x, y in ((-5.7, -.95), (-4.9, -.85), (-5.5, 1.15)): stroke([(x - .4, y), (x - .2, y + .14), (x, y), (x + .2, y + .14), (x + .4, y)], WH, .07)
    # a volcano
    v = [(3.5, -.6), (4.55, 1.15), (5.35, 1.15), (6.2, -.65)]; fill(v, OR, .11, 70, .09, 190); stroke(v, OR, .12, True); fill([(4.5, 1.15), (4.4, .55), (4.7, .75), (4.9, .1), (5.1, .7), (5.4, .5), (5.35, 1.15)], PI, .06, 80, .08, 240)
    for a in (55, 75, 95, 118): b = math.radians(a); stroke([(4.95 + .25 * math.cos(b), 1.35 + .1), (4.95 + .8 * math.cos(b), 1.35 + .85 * math.sin(b)), (4.95 + 1.35 * math.cos(b), 1.3 + .75 * math.sin(b))], PI if a % 2 else YE, .09)
    # rocket, star, flowers, sun, dinosaur
    x, y = .15, 3.35; body = ring(x, y, .36, .95); fill(body, WH, .08, 60, .07, 190); stroke(body, WH, .09, True); stroke(ring(x, y + .25, .17), BL, .10, True); fill([(x - .3, y - .5), (x - .75, y - 1.0), (x - .15, y - .85)], PI, .06); fill([(x + .3, y - .5), (x + .75, y - 1.0), (x + .15, y - .85)], PI, .06); [stroke([(x + e, y - 1.0), (x + e * 1.6, y - 1.0 - l)], YE if e else OR, .11) for e, l in ((-.15, .4), (0, .65), (.15, .4))]
    star = lambda x, y, s, c: stroke([(x + s * (1 if i % 2 == 0 else .42) * math.sin(i * math.pi / 5), y + s * (1 if i % 2 == 0 else .42) * math.cos(i * math.pi / 5)) for i in range(10)], c, .08, True)
    for q in ((-1.5, 4.5, .36, YE), (1.75, 4.7, .30, BL), (2.0, -.2 + .1, .0, YE), (-3.0, .1, .40, PI), (2.7, .1, .34, GR), (9.4, 3.6, .4, YE), (-9.6, 1.6, .4, BL)): star(*q) if q[2] else None
    for x, y, c in ((-9.6, -.6, PI), (9.5, -.9, OR), (-3.2, -5.05, YE), (8.9, -2.4, PI)):
        for a in range(0, 360, 60): stroke(ring(x + .26 * math.cos(math.radians(a)), y + .26 * math.sin(math.radians(a)), .15, n=14), c, .07, True)
        stroke(ring(x, y, .09, n=10), WH, .09, True); stroke([(x, y - .35), (x + .08, y - .95)], GR, .08)
    d = [(-1.95, -4.35), (-1.1, -4.05), (-.3, -3.72), (.45, -3.85), (.9, -3.5), (1.1, -3.0), (1.45, -2.82), (1.85, -2.98), (1.82, -3.2), (1.45, -3.32), (1.35, -3.85), (1.05, -4.4), (.9, -5.0), (.52, -5.0), (.45, -4.5), (-.3, -4.5), (-.36, -5.0), (-.72, -5.0), (-.78, -4.45), (-1.3, -4.35)]
    d = [tuple(v) for v in np.stack([gaussian_filter(np.repeat(np.array(d)[:, i], 6), 3.2, mode='wrap') for i in (0, 1)], -1)]; fill(d, GR, .10, 25, .09, 200); stroke(d, GR, .11, True); stroke(ring(1.45, -3.02, .05, n=8), WH, .09, True)
    for x, y in ((-1.2, -3.98), (-.75, -3.78), (-.3, -3.62), (.15, -3.68)): stroke([(x - .15, y), (x, y + .28), (x + .15, y)], OR, .08)
    # smears where the cars went over the lines
    for (u, o, c) in ((cars[0], -.15, BL), (cars[1], .30, PI)) if cars else ():
        for e in (-.24, .24): l = Pen(X, Y, k, 0, 'L'); l.line([t.at(u - .0016 * i, o + e)[0] for i in range(5, 62)], .13, 118); q = layer(c); q.im = Image.fromarray(np.maximum(np.asarray(q.im), np.asarray(l.im)))
    H = .5 * noise((h, w), 5, 1) + .32 * noise((h, w), 3, 2) + .18 * np.random.default_rng(3).random((h, w)); H = np.clip((H - .5) * 1.5 + .5, 0, 1); big = fbm((h, w), 500, 9)
    a = np.array((.27, .275, .29)) * (.62 + .62 * H + .45 * (big - .47))[..., None]; speck = noise((h, w), 4, 11); a += (.20 * (speck > .84))[..., None]
    crack = np.abs(fbm((h, w), 900, 31) - .5); a *= (1 - .55 * (1 - soft(crack, 0, .0022)) * (fbm((h, w), 700, 40) > .52))[..., None]
    for c, p in layers.items():
        m = np.asarray(p.im, np.float32) / 255; m = gaussian_filter(m, 1.2); q = soft(m * 1.15 + (H - .5) * 1.15 * (m > .02), .42, .82) * .93; q = np.maximum(q, m * .20); a += (np.array([int(c[i:i + 2], 16) / 255 for i in (1, 3, 5)]) - a) * q[..., None]
    return np.clip(a, 0, 1), H
