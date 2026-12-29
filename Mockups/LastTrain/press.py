"""The printer's shop: what scene.py found, engraved lines, old paper, wood type, and bills made up of them. looks.py puts these together.
Sizes are in pixels of a 1920 x 1080 screen; `u` is how many real ones go into one of those."""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.abspath(os.environ.get('OUT', os.path.join(HERE, 'work')))
FONTS = os.environ.get('FONTS', os.path.join(OUT, 'fonts'))
KIND = {n: i + 1 for i, n in enumerate(('Rock', 'Sand', 'Leaf', 'Wood', 'Paint', 'Iron', 'Brass', 'Cloth', 'Dyed', 'Leather', 'Skin', 'Hair', 'Glow', 'Smoke'))}
WHOLE = ('plan', 'show', 'end')  # the pictures that fill the screen
hexed = lambda h: np.array([int(h.lstrip('#')[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
step = lambda x, a, b: np.clip((x - a) / (b - a + 1e-9), 0, 1)
smooth = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(step(x, a, b))


def mix(a, b, t):
    """From a to b; t may be one number for each pixel."""
    return a + (b - a) * (np.asarray(t)[..., None] if np.ndim(t) == 2 else t)


def grown(a, w, h, how=Image.BICUBIC): return np.asarray(Image.fromarray(np.ascontiguousarray(a, np.float32)).resize((w, h), how))


def noise(w, h, size, seed=0, parts=4, rough=.55):
    """Smooth noise, about -1 to 1. size: how large its largest spots are, in real pixels."""
    rs = np.random.RandomState(seed); s = np.zeros((h, w), np.float32)
    for o in range(parts):
        q = size / 2 ** o
        if q < 1.3: break
        s += grown(rs.randn(int(h / q) + 3, int(w / q) + 3), w, h) * rough ** o
    return s * .6


# ---------------------------------------------------------------- what scene.py found
class Shot:
    def __init__(self, name, tall=1080):
        """tall: how high this picture is going to be on the screen."""
        d = np.load(os.path.join(OUT, name + '.npz')); f = lambda k: d[k].astype(np.float32)
        self.name = name; self.id = d['id'].astype(int); self.H, self.W = self.id.shape; self.u = self.H / tall
        self.sky = self.id == 0; self.z = np.where(self.sky, 1e4, np.minimum(f('z'), 1e4)); self.n = f('n'); self.where = f('where'); self.kind = np.rint(f('made')).astype(int)
        a = np.clip(f('alb'), 0, 1); self.alb = np.where(a < .0031, a * 12.92, 1.055 * a ** (1 / 2.4) - .055); self.lum = self.alb @ np.array((.30, .59, .11), np.float32)
        s = f('sun'); self.sun = np.clip(grown(s / np.percentile(s[s > 0], 97), self.W, self.H), 0, 1.2); s = f('sky'); self.open = np.clip(grown(s, self.W, self.H), 0, 1)
        self.spots = {str(n): tuple(p * (self.W, self.H)) for n, p in zip(d['names'], d['spots'])}; self.yy, self.xx = np.mgrid[0:self.H, 0:self.W].astype(np.float32)
        self.red, self.blue = self.id == 101, self.id == 102; self.people = self.id > 100; self.nc = self.n @ d['cam'][:3, :3]
        self.far = np.where(self.sky, 1, 1 - np.exp(-np.minimum(self.z, 2000) / 420))
        if name in WHOLE:
            fov = float(d['fov'][0]); t = np.tan(fov / 2); v = np.stack([(self.xx / self.W * 2 - 1) * t * self.W / self.H, (1 - self.yy / self.H * 2) * t, -np.ones_like(self.xx)], -1); self.way = (v / np.linalg.norm(v, axis=-1, keepdims=True)) @ d['cam'][:3, :3].T

    def is_(self, *names): return np.isin(self.kind, [KIND[n] for n in names])
    def ids(self, a, b): return (self.id >= a) & (self.id < b)
    def noise(self, size, seed=0, parts=4): return noise(self.W, self.H, size * self.u, seed, parts)

    def edges(self, crease=.72, depth=.035):
        """Where a line belongs: round things, along folds, and where one stuff meets another."""
        a, b, c = (np.zeros(self.id.shape, bool) for _ in range(3)); z = self.z; ground = np.isin(self.id, (1, 2))
        for ax in (0, 1):
            lo = [slice(None)] * 2; hi = [slice(None)] * 2; lo[ax], hi[ax] = slice(0, -1), slice(1, None); lo, hi = tuple(lo), tuple(hi)
            zz = np.minimum(z[lo], z[hi]); jump = (np.abs(z[lo] - z[hi]) > depth * zz + .03) & ~(ground[lo] & ground[hi]); other = (self.id[lo] != self.id[hi]) & ~(ground[lo] & ground[hi])
            a[hi] |= other | jump; dot = (self.n[lo] * self.n[hi]).sum(-1); b[hi] |= (dot < crease) & ~other & ~jump & (zz < 200) & ~ground[lo]; c[hi] |= (self.kind[lo] != self.kind[hi]) & ~other & ~jump
        return a, b, c

    def stroke(self, m, wide, soft=.6):
        """A line along m, so many pixels wide."""
        if not m.any(): return np.zeros(m.shape, np.float32)
        return np.clip((wide * self.u / 2 - nd.distance_transform_edt(~m).astype(np.float32)) / (soft * self.u) + .5, 0, 1)

    def outline(self, k=1.0):
        """All of those lines, thicker close by."""
        a, b, c = self.edges(); near = np.where(self.people, 3.4, np.clip(4.2 * (3.2 / np.maximum(self.z, .5)) ** .42, 1.7, 3.8)) if self.name in WHOLE else np.full(self.id.shape, 2.4)
        near = nd.maximum_filter(np.where(self.sky, 0, near), int(3 * self.u) | 1) * k * (1 + .25 * self.noise(40, 9, 2)); busy = nd.uniform_filter((a | b).astype(np.float32), int(12 * self.u))
        thin = np.clip(.16 / (busy + 1e-4), .25, 1); return np.maximum.reduce([self.stroke(a, near), self.stroke(b, near * .55 * thin), self.stroke(c, near * .55 * thin)])


def engrave(c, dark, gap, u):
    """Lines where c, a height on the surface itself, is a round number: they follow the shape. Always about `gap` apart: further off, every
    second one fades out. dark, 0 to 1, makes them swell."""
    g = np.zeros_like(c)
    for ax in (0, 1):
        d = np.abs(np.diff(c, axis=ax)); pad = [(0, 0), (0, 0)]; pad[ax] = (1, 0); lo = np.pad(d, pad, mode='edge'); pad[ax] = (0, 1); hi = np.pad(d, pad, mode='edge'); g += np.minimum(lo, hi) ** 2
    g = np.clip(nd.median_filter(np.sqrt(g), 3), 1e-7, None); level = np.log2(1 / (gap * u * g)); k = np.floor(level); t = smooth(level - k, .15, .95); f = 2 ** k; per = 1 / (f * g)
    p = c * f; far1 = np.abs(p - np.round(p)) * per; far2 = np.abs(p - .5 - np.round(p - .5)) * per; w = np.clip(dark, 0, 1) * per / (1 + t); soft = .55 * u ** .5
    return np.maximum(np.clip((w / 2 - far1) / soft + .5, 0, 1), np.clip((w * t / 2 - far2) / soft + .5, 0, 1) * (t > .02)) * (dark > .05)


# ---------------------------------------------------------------- paper
def paper(w, h, colour, u, seed=0, age=1.0, folds=0):
    """Old paper: cloudy, with fibres, brown spots, and creases where it was folded."""
    rs = np.random.RandomState(seed); c = hexed(colour) if isinstance(colour, str) else np.asarray(colour, np.float32)
    v = 1 + age * (.035 * noise(w, h, 260 * u, seed, 4) + .022 * noise(w, h, 3 * u, seed + 1, 2)) + .012 * rs.randn(h, w); brown = np.clip(noise(w, h, 420 * u, seed + 2, 5) - .45, 0, 1) * .5 * age
    img = c * v[..., None].astype(np.float32); img = mix(img, img * np.array((.80, .62, .40), np.float32), np.clip(brown, 0, .5))
    for i in range(folds):
        across = i % 2; at = (i // 2 + 1) / (folds // 2 + 1 + (folds % 2 and not across)); L = np.arange(h if across else w) - (h if across else w) * at; wob = noise(w if across else h, 3, 90 * u, seed + 9 + i, 2)[1] * 1.6 * u
        d = (L[:, None] - wob[None, :]) if across else (L[None, :] - wob[:, None]); img *= (1 - .16 * np.exp(-(d / (1.6 * u)) ** 2) + .07 * np.exp(-((d - 4 * u) / (4 * u)) ** 2) - .05 * np.exp(-((d + 7 * u) / (7 * u)) ** 2))[..., None]
    return np.clip(img, 0, 1).astype(np.float32)


def ragged(w, h, u, seed=0, much=1.0):
    """How far inside a torn sheet each pixel is, in pixels of the screen: below nought is off it."""
    y, x = np.mgrid[0:h, 0:w].astype(np.float32); d = np.minimum(np.minimum(x, w - 1 - x), np.minimum(y, h - 1 - y)) / u
    return d - much * (2.2 + 1.3 * noise(w, h, 26 * u, seed + 5, 4) + 2.6 * np.clip(noise(w, h, 70 * u, seed + 6, 3) - .35, 0, 1) * 3)


def worn(w, h, u, seed=0, much=.5):
    """Where the ink didn't take: 1 where it did."""
    return 1 - np.clip(step(noise(w, h, 2.6 * u, seed + 20, 2) + .55 * noise(w, h, 90 * u, seed + 21, 3), 1.05 - .55 * much, 1.45 - .55 * much), 0, 1) * .85


class Sheet:
    """Something to print and stick on: colour and how much is there of it."""
    def __init__(self, w, h, u): self.u = u; self.w, self.h = int(w * u), int(h * u); self.rgb = np.ones((self.h, self.w, 3), np.float32); self.a = np.ones((self.h, self.w), np.float32)

    @classmethod
    def bill(cls, w, h, u, colour, seed=0, torn=1.0, age=1.0, folds=0, burnt=.35, rim=None):
        s = cls(w, h, u); s.rgb = paper(s.w, s.h, colour, u, seed, age, folds); d = ragged(s.w, s.h, u, seed, torn); s.a = np.clip(d * u + .5, 0, 1)
        s.rgb = mix(s.rgb, s.rgb * np.array((.62, .42, .24), np.float32), burnt * np.exp(-np.clip(d, 0, None) / 9) * (1 + .5 * noise(s.w, s.h, 40 * u, seed + 3, 3)).clip(0, 1.6))
        if rim: s.rgb = mix(s.rgb, hexed(rim), np.clip(1.6 - d / 1.6, 0, 1))
        return s

    def ink(self, m, x, y, colour, how=1.0):
        """Prints a mask with its top left corner at x, y (real pixels). The paper shows through."""
        x, y = int(x), int(y); y0, x0 = max(0, -y), max(0, -x); m = m[y0:max(y0, self.h - y), x0:max(x0, self.w - x)]
        if not m.size: return
        q = (slice(max(0, y), max(0, y) + m.shape[0]), slice(max(0, x), max(0, x) + m.shape[1])); c = hexed(colour) if isinstance(colour, str) else colour
        self.rgb[q] = mix(self.rgb[q], c * (.75 + .25 * self.rgb[q] / self.rgb[q].max(-1, keepdims=True).clip(.3)), m * how)

    def picture(self, rgb, a, x, y, multiply=False):
        x, y = int(x), int(y); h, w = min(a.shape[0], self.h - y), min(a.shape[1], self.w - x); q = (slice(y, y + h), slice(x, x + w)); rgb, a = rgb[:h, :w], a[:h, :w]
        self.rgb[q] = mix(self.rgb[q], self.rgb[q] * rgb if multiply else rgb, a)

    def hole(self, x, y, r=9, seed=0):
        """Shot through: x, y and r in pixels of the screen."""
        u = self.u; yy, xx = np.mgrid[0:self.h, 0:self.w].astype(np.float32); dx, dy = xx / u - x, yy / u - y; d = np.hypot(dx, dy); an = np.arctan2(dy, dx); rs = np.random.RandomState(seed)
        edge = r * (1 + sum(.13 * np.sin(an * k + rs.rand() * 6.3) for k in (3, 5, 8))); crack = sum(np.exp(-((((an - q + np.pi) % (2 * np.pi)) - np.pi) * d / 1.1) ** 2) * step(r * (2.0 + rs.rand()) - d, 0, r) for q in rs.rand(5) * 6.3)
        self.rgb = mix(self.rgb, self.rgb * .45, np.clip(crack, 0, 1) * (d > edge) * .8); self.rgb = mix(self.rgb, self.rgb * np.array((.45, .32, .22), np.float32), np.exp(-np.clip(d - edge, 0, None) / (r * .55)) * .75)
        self.rgb = mix(self.rgb, np.array((.95, .89, .76), np.float32), step(edge + 2.6 - d, 0, 1.2) * (.6 + .4 * (dx + dy < 0))); self.rgb = mix(self.rgb, np.array((.07, .045, .035), np.float32), step(edge - d, -.3, .6))

    def nail(self, x, y, r=4.5):
        u = self.u; yy, xx = np.mgrid[0:self.h, 0:self.w].astype(np.float32); dx, dy = xx / u - x, yy / u - y
        self.rgb *= (1 - .55 * np.exp(-(np.hypot(dx - 2.5, dy - 4) / (r * 1.1)) ** 2))[..., None]; d = np.hypot(dx, dy); self.rgb = mix(self.rgb, np.array((.20, .17, .16), np.float32) + .42 * np.exp(-(np.hypot(dx + r * .3, dy + r * .35) / (r * .42)) ** 2)[..., None], step(r - d, -.3, .5))


def lay(img, s, x, y, turn=0, shadow=.45, lift=7, u=None):
    """Puts a sheet on the picture with its middle at x, y (screen pixels)."""
    u = s.u; im = Image.fromarray((np.dstack([np.clip(s.rgb, 0, 1), s.a]) * 255 + .5).astype('uint8'), 'RGBA'); m = int(34 * u); big = Image.new('RGBA', (im.width + 2 * m, im.height + 2 * m), tuple(int(v * 255) for v in s.rgb[s.h // 2, s.w // 2]) + (0,)); big.paste(im, (m, m))
    if turn: big = big.rotate(turn, Image.BICUBIC, expand=True)
    q = np.asarray(big, np.float32) / 255; H, W = img.shape[:2]; x0, y0 = int(x * u - big.width / 2), int(y * u - big.height / 2); a = q[..., 3]
    ax, ay = max(0, x0), max(0, y0); bx, by = min(W, x0 + big.width), min(H, y0 + big.height); cut = (slice(ay - y0, by - y0), slice(ax - x0, bx - x0)); to = (slice(ay, by), slice(ax, bx))
    if shadow:
        sh = nd.shift(nd.gaussian_filter(a, lift * .7 * u), (lift * u, lift * .55 * u), order=0) * shadow; img[to] *= (1 - sh[cut])[..., None]
    img[to] = mix(img[to], q[..., :3][cut], a[cut])


# ---------------------------------------------------------------- type
_fonts = {}
def font(name, size): return _fonts.setdefault((name, size), ImageFont.truetype(os.path.join(FONTS, name + '.ttf'), size))


def words(text, name, w, h, stretch=1.5, squeeze=.42, track=0):
    """One line of wood type, set to be exactly h high and, if that can be done, w wide (real pixels). Gives a mask."""
    f = font(name, max(8, int(h * 1.5))); ink = Image.new('L', (int(sum(f.getlength(c) for c in text) + len(text) * track * h + 4 * h), int(h * 4))); d = ImageDraw.Draw(ink); x = h
    for c in text: d.text((x, h * 2), c, font=f, fill=255, anchor='ls'); x += f.getlength(c) + track * h
    ref = font(name, max(8, int(h * 1.5))).getbbox('H', anchor='ls'); box = ink.getbbox(); top, low = int(h * 2 + ref[1]), int(h * 2 + ref[3]); extra = 0
    if box is None: return np.zeros((1, 1), np.float32)
    top, low = min(top, box[1] if box[1] > top - h * .25 else top), max(low, min(box[3], int(low + h * .22))); ink = ink.crop((box[0], top, box[2], low)); k = h / ink.height; nat = ink.width * k; want = np.clip(w / nat, squeeze, stretch) * nat
    return np.asarray(ink.resize((max(1, int(min(want, w))), max(1, int(h))), Image.LANCZOS), np.float32) / 255


def heart(size):
    """A mask, size x size real pixels."""
    n = int(size) * 3; y, x = np.mgrid[0:n, 0:n] / n * 2.5 - 1.25; y = -y + .12; return grown(((x * x + y * y - .86) ** 3 - x * x * y ** 3 * 1.25 < 0).astype(np.float32), int(size), int(size), Image.BOX)


def cartridge(w, h, full=True):
    n = 4; im = Image.new('L', (int(w) * n, int(h) * n)); d = ImageDraw.Draw(im); W, H = im.size; e = 255
    d.rounded_rectangle((W * .16, H * .36, W * .84, H * .92), W * .05, fill=e); d.rectangle((0, H * .92, W, H), fill=e); d.pieslice((W * .2, 0, W * .8, H * .70), 180, 360, fill=e); d.rectangle((W * .2, H * .345, W * .8, H * .36), fill=0)
    m = np.asarray(im.resize((int(w), int(h)), Image.BOX), np.float32) / 255
    return m if full else np.clip(m - nd.grey_erosion(m, size=(max(3, int(w * .16)),) * 2), 0, 1)


def star(size, points=5, deep=.42, turn=-90):
    n = 4; im = Image.new('L', (int(size) * n,) * 2); r = im.width / 2; a = np.radians(turn) + np.pi * np.arange(points * 2) / points; q = np.where(np.arange(points * 2) % 2 == 0, 1, deep) * r
    ImageDraw.Draw(im).polygon([(r + v * np.cos(b), r + v * np.sin(b)) for v, b in zip(q, a)], fill=255); return np.asarray(im.resize((int(size),) * 2, Image.BOX), np.float32) / 255


def arch(w, h):
    """The mouth of a tunnel."""
    n = 4; im = Image.new('L', (int(w) * n, int(h) * n)); d = ImageDraw.Draw(im); W, H = im.size
    for k, c in ((0, 255), (.20, 0), (.27, 255)): d.pieslice((W * k, H * k, W * (1 - k), H * (2 - k)), 180, 360, fill=c)
    return np.asarray(im.resize((int(w), int(h)), Image.BOX), np.float32) / 255


def done(img, k=2):
    im = Image.fromarray((np.clip(img, 0, 1) * 255 + .5).astype('uint8')); return im.resize((im.width // k, im.height // k), Image.BOX) if k > 1 else im
