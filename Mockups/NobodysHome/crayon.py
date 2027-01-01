"""python crayon.py: wax on paper. Every stroke only sticks where the paper's grain is high enough."""
import os, math, random, numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy.ndimage import gaussian_filter
from drawing import *
HERE = os.path.dirname(os.path.abspath(__file__)); WORK = os.environ.get('NOBODY_WORK', '/tmp/nobody'); os.makedirs(WORK, exist_ok=True)
S = 1.5; WD, HT = int(1920 * S), int(1080 * S); PX = WD / 26.6; rng = np.random.default_rng(3); R = random.Random(5)
def blur(a, r): return gaussian_filter(a.astype('f4'), r)
def noise(r): n = blur(rng.random((HT, WD)), r); return (n - n.mean()) / n.std()
grain = noise(1.5) * .6 + noise(3.2) * .5 + noise(.8) * .25; fib = noise(9) * .5 + noise(40) * .6
wob = [noise(70) * 5 * S, noise(70) * 5 * S]
paper = np.array([0xf3, 0xe7, 0xcb], 'f4') / 255 * (1 + (grain * .012 + fib * .014)[..., None]); img = paper.copy(); wax = np.zeros((HT, WD), 'f4')
def P(x, z): x, y = (x + 3.3) * PX, HT - (z + 2.75) * PX; i, j = min(HT - 1, max(0, int(y))), min(WD - 1, max(0, int(x))); return x + wob[0][i, j], y + wob[1][i, j]
def col(c): c = K.get(c, c); return np.array([int(c[i:i + 2], 16) for i in (1, 3, 5)], 'f4') / 255
def stick(mask, box, c, press):
    """Wax: it covers the bumps, misses the dips, and mixes a little with what's there."""
    global img; x0, y0, x1, y1 = box; g = grain[y0:y1, x0:x1]; old = img[y0:y1, x0:x1]; a = np.clip((mask * (press + .9) + g * .62 - 1.0) * 2.2 + .5, 0, 1) * np.clip(mask * 1.6, 0, 1) * .93; a = a[..., None]; c = c * (1 + g[..., None] * .05)
    img[y0:y1, x0:x1] = old * (1 - a) + (c * .8 + c * old * .2) * a
def stroke(pts, c, w, press=1.1, shake=1.0):
    q = []
    for (a, b), (e, f) in zip(pts, pts[1:]):
        m = max(1, int(math.hypot(e - a, f - b) / .22)); q += [(a + (e - a) * t / m, b + (f - b) * t / m) for t in range(m)]
    q.append(pts[-1]); ph = [R.uniform(0, 9) for _ in range(4)]; k = .022 * shake; q = [P(x + k * math.sin(i * .9 + ph[0]) + k * .7 * math.sin(i * .37 + ph[1]), z + k * math.sin(i * .8 + ph[2]) + k * .7 * math.sin(i * .41 + ph[3])) for i, (x, z) in enumerate(q)]
    wd = max(2, w * PX); m = int(wd + 6); x0, x1 = max(0, int(min(p[0] for p in q)) - m), min(WD, int(max(p[0] for p in q)) + m); y0, y1 = max(0, int(min(p[1] for p in q)) - m), min(HT, int(max(p[1] for p in q)) + m)
    if x1 <= x0 or y1 <= y0: return
    im = Image.new('L', (x1 - x0, y1 - y0)); d = ImageDraw.Draw(im); q = [(x - x0, y - y0) for x, y in q]
    for a, b in zip(q, q[1:]): v = wd * R.uniform(.82, 1.12); d.line([a, b], 255, max(1, round(v))); d.ellipse((b[0] - v / 2, b[1] - v / 2, b[0] + v / 2, b[1] + v / 2), 255)
    stick(np.asarray(im.filter(ImageFilter.GaussianBlur(wd * .13)), 'f4') / 255, (x0, y0, x1, y1), col(c), press)
def scribble(pts, c, a, gap, w, press=.55):
    """Back and forth, never quite up to the line, sometimes over it."""
    from shapely.geometry import Polygon, LineString; s = Polygon(pts).buffer(0); a = math.radians(a + R.uniform(-6, 6)); u, n = (math.cos(a), math.sin(a)), (-math.sin(a), math.cos(a)); cx, cz = s.centroid.coords[0]; r = max(math.hypot(x - cx, z - cz) for x, z in pts) + .2; t, run, flip = -r, [], False
    while t < r:
        k = R.uniform(-.06, .06); l = LineString([(cx + n[0] * t - u[0] * r, cz + n[1] * t - u[1] * r), (cx + n[0] * (t + k) + u[0] * r, cz + n[1] * (t + k) + u[1] * r)]).intersection(s); t += gap * R.uniform(.75, 1.25)
        for g in (getattr(l, 'geoms', [l]) if not l.is_empty else []):
            if g.length < .03 or g.geom_type != 'LineString': continue
            p = list(g.coords); p = p[::-1] if flip else p; e = R.uniform(-.05, .05); flip = not flip
            if run and math.hypot(run[-1][0] - p[0][0], run[-1][1] - p[0][1]) > gap * 5: stroke(run, c, w, press); run = []
            run += [(p[0][0] - u[0] * e, p[0][1] - u[1] * e), p[1]]
            if len(run) > 14: stroke(run, c, w, press * R.uniform(.85, 1.2)); run = run[-1:]
    if len(run) > 1: stroke(run, c, w, press)
def write(t, x, z, size, c, a=0, bold=0, press=1.25):
    f = ImageFont.truetype(os.path.join(HERE, 'fonts/GochiHand.ttf'), int(size * PX)); w, h = int(f.getlength(t) + 80), int(size * PX * 1.7); im = Image.new('L', (w, h)); ImageDraw.Draw(im).text((w / 2, h / 2), t, 255, f, 'mm', stroke_width=int(bold * PX)); im = im.rotate(a, Image.BICUBIC, True).filter(ImageFilter.GaussianBlur(1.4)); px, py = P(x, z); x0, y0 = int(px - im.width / 2), int(py - im.height / 2)
    X0, Y0, X1, Y1 = max(0, x0), max(0, y0), min(WD, x0 + im.width), min(HT, y0 + im.height); stick(np.asarray(im, 'f4')[Y0 - y0:Y1 - y0, X0 - x0:X1 - x0] / 255, (X0, Y0, X1, Y1), col(c), press)
def arrow(pts, c, w=.07): stroke(pts, c, w); (a, b), (e, f) = pts[-2:]; t = math.atan2(f - b, e - a); [stroke([(e, f), (e - .3 * math.cos(t + s), f - .3 * math.sin(t + s))], c, w) for s in (-.5, .5)]

# the night round the house, with bare paper for snow
from shapely.geometry import Polygon
house = Polygon([(-.2, -.1), (20.2, -.1), (20.3, 5.6), (21.0, 5.6), (18.6, 8.5), (10, 9.75), (1.4, 8.5), (-1.0, 5.6), (-.2, 5.6)]); sky = Polygon([(-3.4, .5), (23.4, .6), (23.4, 12), (-3.4, 12)]).difference(house.buffer(.18)).difference(Polygon([(13.2, 9), (14.8, 9), (14.8, 10.5), (16, 12), (13.6, 12)]))
for c, a, g, p in (('blue', 24, .3, .5), ('blue', 38, .34, .45), ('purple', 15, .6, .3)): [scribble(list(q.exterior.coords), c, a, g, .15, p) for q in sky.geoms]
d = draw()
for it in d.items:
    if it[0] == 'area': scribble(it[1], it[2], it[3][0], it[3][1], it[3][2], {'wall': .36}.get(it[4], .95 if it[4][:3] in ('who', 'tra', 'can', 'pig', 'bul') else .7))
    elif it[0] == 'line': stroke(it[1], it[2], it[3], 1.2, .6 if it[4] in ('fine', 'who', 'whoeye', 'trap') else 1)
for i in range(70):
    x, z = R.uniform(-3, 23), R.uniform(1, 11.6)
    if not house.buffer(.4).contains(Polygon([(x, z), (x + .01, z), (x, z + .01)])): s = R.uniform(.05, .1); stroke([(x - s, z), (x + s, z + .02)], 'white', .12, 1.6)
stroke([(-3.3, .1), (-2, .35), (-.9, -.05)], 'sky', .1); stroke([(20.2, -.1), (21.4, .35), (23.3, .1)], 'sky', .1)
x, z = -2.0, 10.3; scribble([(x + math.cos(i) * .7, z + math.sin(i) * .7) for i in [k * .4 for k in range(16)]], 'yellow', 40, .07, .12, 1.3); stroke([(x + math.cos(k * .4) * .72, z + math.sin(k * .4) * .72) for k in range(17)], 'yellow', .12, 1.5)
# what the kid wrote on it
def note(t, x, z, size=.55, c='black', a=0, to=None):
    write(t, x, z, size, c, a, .012)
    if to: arrow(to, c, .055)
[stroke([(CAN[0] + .5 + i * .27, CAN[1] + .05 + i * .1), (CAN[0] + .62 + i * .27, CAN[1] - .55 + i * .12)], 'red', .05) for i in range(3)]
note('HOT!!', 14.95, 2.55, .5, 'red', 6, [(14.5, 2.4), (14.1, 2.0), (13.85, 1.4)]); note('glue', 8.9, 6.75, .6, 'black', 4, [(8.7, 6.55), (8.75, 6.3)]); note('just a hole', 10.4, 3.62, .5, 'black', 3); note('me', 11.5, 5.5, .6, 'blue', 8, [(11.75, 5.4), (12.0, 5.25)]); note('MY PIG', 6.6, 7.5, .62, 'pink', -5, [(6.2, 7.3), (5.75, 7.0)]); note('bonk', 18.6, 5.3, .55, 'black', -6, [(18.25, 5.3), (18.05, 5.25)]); note('AAH!', 6.62, 2.5, .46, 'red', 12)
# underneath: the clock, the name, and the band-aids
for dx, dz, c in ((.05, -.05, 'blue'), (0, 0, 'red')): write("NOBODY'S HOME", 9.1 + dx, -1.45 + dz, 1.95, c, 1, .06, 1.4)
stroke([(4.0, -2.35), (9, -2.25), (14.4, -2.38)], 'yellow', .16); x, z = -1.6, -1.35; stroke([(x + math.cos(k * .3) * 1.12, z + math.sin(k * .3) * .98) for k in range(23)], 'black', .1); [stroke([(x + s * .45, z + .93), (x + s * .8, z + 1.2)], 'black', .2) for s in (-1, 1)]; write('0:38', x, z, .92, 'black', 3, .03)
for i in range(5):
    x, z, a = 17.6 + i * 1.12, -1.35 + (i % 2) * .12, .9; u, n = (math.cos(a), math.sin(a)), (-math.sin(a), math.cos(a)); q = lambda p, r: (x + u[0] * p + n[0] * r, z + u[1] * p + n[1] * r)
    b = [q(-.62, -.2), q(.62, -.2), q(.75, 0), q(.62, .2), q(-.62, .2), q(-.75, 0)]; scribble(b, 'skin', 30, .06, .09, 1.0); stroke(b + b[:1], 'brown', .06); c = [q(-.2, -.2), q(.2, -.2), q(.2, .2), q(-.2, .2)]; stroke(c + c[:1], 'brown', .05)
    if i > 2: stroke([(x - .55, z + .5), (x + .5, z - .5)], 'black', .13, 1.5); stroke([(x + .55, z + .45), (x - .5, z - .55)], 'black', .13, 1.5)
# light across the paper, a fold down the middle, tape in the corners
yy, xx = np.mgrid[0:HT, 0:WD].astype('f4'); f = 1 - .10 * (xx / WD) - .05 * (yy / HT); m = (xx - WD * .502) / (5 * S); f += .07 * np.exp(-(m - 1.4) ** 2) - .11 * np.exp(-(m + .6) ** 2); m = (yy - HT * .497) / (5 * S); f += .05 * np.exp(-(m - 1.4) ** 2) - .08 * np.exp(-(m + .6) ** 2); f += .03 * np.where(xx < WD * .502, xx / (WD * .5) - 1, 1 - (xx - WD * .5) / (WD * .5)); img *= f[..., None]
out = Image.fromarray((np.clip(img, 0, 1) * 255).astype('u1'))
for x, y, a in ((60, 40, 42), (1860, 44, -40), (56, 1040, -44), (1866, 1042, 40)):
    t = Image.new('RGBA', (int(300 * S), int(74 * S)), (252, 246, 214, 120)); dd = ImageDraw.Draw(t); [dd.line((i, 0, i, t.height), (255, 255, 255, R.randrange(10, 60))) for i in range(0, t.width, 3)]; t = t.rotate(a, Image.BICUBIC, True); sh = Image.new('RGBA', t.size, (70, 50, 20, 0)); sh.putalpha(t.getchannel('A').point(lambda v: int(v * .35)).filter(ImageFilter.GaussianBlur(5))); p = (int(x * S - t.width / 2), int(y * S - t.height / 2)); out.paste(sh, (p[0] + 4, p[1] + 6), sh); out.paste(t, p, t)
out.resize((1920, 1080), Image.LANCZOS).save(os.path.join(WORK, '3-crayon.png')); print('3-crayon done')
