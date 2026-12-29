"""Everything over the picture: how much spin is left, what can be shouted, and the shout itself. Places are given for 1920 x 1080."""
from cel import *
sys.path.append(os.path.join(HERE, '..', 'Taken'))
from ink import Page
from PIL import ImageFont
RED, BLUE, INK, WHITE = '#ff5c52', '#479eff', '#10121f', '#fffaf0'
SAYS = dict(ATTACK='#ff6a3c', COUNTER='#ffc62e', DEFEND='#5aa8ff', FLEE='#5fdc7a')
rgba = lambda h, a=1.0: (*(int(v * 255) for v in hx(h)), int(a * 255))
BOLD, PLAIN = 'DelaGothicOne-Regular', 'Outfit-SemiBold'


class Hud(Page):
    def poly(self, pts, fill, line=None, wide=0):
        im = Image.new('RGBA', self.size); d = ImageDraw.Draw(im); q = [(x * self.u, y * self.u) for x, y in pts]
        if fill: d.polygon(q, fill=fill)
        if line: d.line(q + q[:2], fill=line, width=max(1, int(wide * self.u)), joint='curve')
        self.im.alpha_composite(im)

    def slab(self, x, y, w, h, k, fill, line=None, wide=0): self.poly([(x + k, y), (x + w + k, y), (x + w, y + h), (x, y + h)], fill, line, wide)
    def say(self, text, size, at, fill, anchor='lm', font=BOLD, slant=0, line=None, wide=0): self.words(text, font, size, at, fill, line, wide, anchor, slant=slant)

    def gauge(self, who, name, spin, was):
        """Spin left. was: how much there was before the last blow."""
        c = (RED, BLUE)[who]; w, h = 560, 30; s = 1 if who == 0 else -1; k = 14 * s; X = lambda a, wide: a if who == 0 else 1920 - a - wide
        self.slab(X(56, w + 150), 34, w + 150, 74, 26 * s, rgba(INK, .80)); self.slab(X(56, 10), 34, 10, 74, 26 * s, rgba(c)); full = w - 20
        self.slab(X(190, full), 72, full, 22, k, rgba('#000000', .55))
        for q, col in ((was, rgba(WHITE, .85)), (spin, rgba(c))): a = full * q; self.slab(X(190, a), 72, a, 22, k, col)
        a = full * spin; self.slab(X(190, a) + 3 * s, 74, a - 6, 6, 4 * s, rgba(WHITE, .45))
        self.say(name.upper(), 25, (204 if who == 0 else 1920 - 204, 54), WHITE, 'lm' if who == 0 else 'rm'); self.say(str(round(spin * 100)), 52, (128 if who == 0 else 1920 - 128, 71), c, 'mm', slant=.16, line=INK, wide=3)

    def wheel(self, who, said, breath):
        """The four shouts, one for each way. Whoever has just shouted has to breathe in first."""
        x, y = (300, 938) if who == 0 else (1620, 938); keys = 'WDAS' if who == 0 else '↑→←↓'
        for (name, c), key, (dx, dy) in zip(SAYS.items(), keys, ((0, -66), (122, 0), (-122, 0), (0, 66))):
            on = name == said; w, h = (236, 56) if on else (222, 50); a, b = x + dx - w / 2, y + dy - h / 2; dim = said is not None and not on
            self.slab(a - 6, b, w, h, 12, rgba(c) if on else rgba(INK, .55 if dim else .82), rgba(WHITE) if on else rgba(c, .35 if dim else 1), 4 if on else 3); self.slab(a + 8, b + 9, 36, h - 18, 6, rgba(INK if on else c, 1 if on else .4 if dim else 1)); ink = c if on else INK
            m = a + 29, b + h / 2
            if key in 'WASD': self.say(key, 22, m, ink, 'mm', PLAIN)
            else: self.arrow(m, key, rgba(ink))
            self.say(name, 25 if on else 23, (x + dx + 24, y + dy), INK if on else rgba(WHITE, .5 if dim else 1), 'mm')
        w = 236; self.slab(x - w / 2 - 6, y + 104, w, 12, 4, rgba(INK, .82)); self.slab(x - w / 2 - 3, y + 106, (w - 6) * breath, 8, 3, rgba(WHITE))

    def arrow(self, m, key, col):
        a = {'↑': -90, '→': 0, '←': 180, '↓': 90}[key]; c, s = np.cos(np.radians(a)), np.sin(np.radians(a)); self.poly([(m[0] + x * c - y * s, m[1] + x * s + y * c) for x, y in ((9, 0), (0, -9), (0, -3.5), (-9, -3.5), (-9, 3.5), (0, 3.5), (0, 9))], col)

    def shouted(self, text, size, at, to, c, seed=1, turn=0):
        """A jagged balloon, its point at whoever shouts."""
        w, h = self.measure(text, BOLD, size); r = np.random.RandomState(seed); n = 22; v = np.array(to, float) - at; a0 = np.arctan2(v[1], v[0]); pts = []
        for i in range(n * 2):
            a = np.pi * i / n; k = (1.0 + .16 * r.rand()) if i % 2 == 0 else .80; pts.append((at[0] + np.cos(a) * (w * .66 + 26) * k, at[1] + np.sin(a) * (h * .92 + 24) * k))
        j = min(range(0, 2 * n, 2), key=lambda i: abs((np.pi * i / n - a0 + np.pi) % (2 * np.pi) - np.pi)); pts[j] = tuple(to)
        self.poly([(x + 9, y + 10) for x, y in pts], rgba(INK, .35)); self.poly(pts, rgba(WHITE), rgba(INK), 6); self.words(text, BOLD, size, at, c, INK, 4, turn=turn, slant=.12)

    def slam(self, text, at, width, c, turn=0, slant=.18, deep=16):
        """The shout across the whole picture."""
        size = 100 * width / self.measure(text, BOLD, 100)[0]; grow = lambda k, fill, line, wide: self.words(text, BOLD, size, (at[0] + k, at[1] + k), fill, line, wide, turn=turn, slant=slant)
        for i in range(deep, 0, -2): grow(i, INK, INK, 15)
        grow(0, INK, INK, 15); grow(0, c, WHITE, 8)
        top = Image.new('RGBA', self.size); keep, self.im = self.im, top; self.words(text, BOLD, size, at, WHITE, turn=turn, slant=slant); top, self.im = self.im, keep; a = np.asarray(top).copy(); yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]] / self.u; f = (yy - at[1] + (xx - at[0]) * np.tan(np.radians(turn))) / size; a[..., 3] = a[..., 3] * np.where(f < -.02, .55, 0); self.im.alpha_composite(Image.fromarray(a))

    def over(self, img): a, k = self.arrays(); return mix(img, a, k)


def focus(s, at, n, seed, inner, col, most=.55, wide=(2, 9)):
    """Lines that all run to one spot."""
    r = np.random.RandomState(seed); im = Image.new('L', (s.W, s.H)); d = ImageDraw.Draw(im); x, y = at[0] * s.u, at[1] * s.u
    for _ in range(n):
        a = r.uniform(0, 2 * np.pi); q = inner * r.uniform(.8, 1.7) * s.u; b = np.radians(r.uniform(*wide)) * .10; f = 2600 * s.u; d.polygon([(x + np.cos(a) * q * 1.3, y + np.sin(a) * q * .9), (x + np.cos(a - b) * f, y + np.sin(a - b) * f), (x + np.cos(a + b) * f, y + np.sin(a + b) * f)], fill=255)
    return np.asarray(im, np.float32) / 255 * most, hx(col)


def impact(s, img, at, size, c, seed=2):
    """Where two blades meet: a star, a ring, and sparks."""
    r = np.random.RandomState(seed); layer = Image.new('RGBA', (s.W, s.H)); d = ImageDraw.Draw(layer); x, y = at[0] * s.u, at[1] * s.u; k = size * s.u
    def star(R, n, deep, col, turn=0):
        d.polygon([(x + np.cos(turn + np.pi * i / n) * R * q, y + np.sin(turn + np.pi * i / n) * R * q * .72) for i in range(2 * n) for q in [(r.uniform(.6, 1.15) if i % 2 == 0 else deep)]], fill=col)
    for _ in range(46): a, q, l = r.uniform(0, 2 * np.pi), k * r.uniform(.8, 1.9), k * r.uniform(.15, .75); w = k * r.uniform(.008, .028); px, py = np.cos(a), np.sin(a) * .72; d.polygon([(x + px * q, y + py * q), (x + px * (q + l * .75) - py * w, y + py * (q + l * .75) + px * w), (x + px * (q + l), y + py * (q + l)), (x + px * (q + l * .75) + py * w, y + py * (q + l * .75) - px * w)], fill=rgba('#ffe98a' if r.rand() < .6 else WHITE))
    star(k, 13, .42, rgba(c), .2); star(k * .74, 11, .42, rgba('#ffe98a'), .5); star(k * .50, 9, .5, rgba(WHITE), .1); a = np.asarray(layer, np.float32) / 255; img = mix(img, a[..., :3], a[..., 3]); return screen(img, s.blur(a[..., :3] * a[..., 3:], 22) * .9)


def cut_in(s, img, name, who, c, dark):
    q = Shot(name); import places; place = getattr(places, name.split('-')[0].capitalize())(name); kid = draw(q, Bare(place)); solid = nd.binary_dilation(~q.sky, iterations=max(1, int(1.4 * q.u))).astype(np.float32); return panel(s, img, who, c, dark, kid, s.blur(solid, .5))


class Bare:
    """A place with nothing round whoever is in it."""
    def __init__(self, place): self.of = place
    def __getattr__(self, k): return getattr(self.of, k)
    def sky(self, s): return np.zeros((*s.id.shape, 3), np.float32) + hx(INK)
    def finish(self, s, img): return img
    def glows(self, s, img): return 0


def playing(s, img, names, spin, says):
    h = Hud(s); h.gauge(0, names[0], *spin[0]); h.gauge(1, names[1], *spin[1])
    for who, (text, word, size, at, breath) in enumerate(says):
        if text: h.shouted(text, size, at, s.at['red' if who == 0 else 'blue'] + np.array((46, 14) if who == 0 else (-46, 14)), SAYS[word], who + 3)
        h.wheel(who, word, breath)
    return h.over(img)


def canyon_play(s, img): return playing(s, img, ('Wyvern', 'Tortoise'), ((.71, .71), (.64, .69)), (('ATTACK!', 'ATTACK', 54, (560, 215), .22), ('DEFEND!', 'DEFEND', 44, (1400, 210), .55)))
def volcano_play(s, img): return playing(s, img, ('Phoenix', 'Octopus'), ((.58, .63), (.66, .66)), (('COUNTERATTACK!', 'COUNTER', 42, (640, 200), .18), (None, None, 0, 0, 1.0)))


def canyon_shout(s, img):
    a, k = focus(s, s.at['hit'], 150, 5, 430, WHITE, .60); img = mix(img, k, a); img = impact(s, img, s.at['hit'], 250, '#ffb52e'); img = cut_in(s, img, 'canyon-cut', 1, '#3f9bff', '#0c2a78'); h = Hud(s); h.gauge(0, 'Wyvern', .52, .68); h.gauge(1, 'Tortoise', .60, .62); h.slam('COUNTERATTACK!', (960, 950), 1500, SAYS['COUNTER'], 4); return h.over(img)


def volcano_shout(s, img):
    a, k = focus(s, s.at['hit'], 120, 5, 520, '#ffd9a0', .38); img = mix(img, k, a); img = cut_in(s, img, 'volcano-cut', 1, '#3f9bff', '#141a5c'); h = Hud(s); h.gauge(0, 'Phoenix', .55, .55); h.gauge(1, 'Octopus', .21, .24); h.slam('FLEE!', (960, 930), 860, SAYS['FLEE'], 4); return h.over(img)


class Photo(Shot):
    """What hall.py made, with the glow and the contrast the game puts over it."""
    def __init__(self, name):
        d = np.load(os.path.join(OUT, name + '.npz')); a = d['light']; self.name = name; self.H, self.W = a.shape[:2]; self.u = self.H / 1080; self.yy, self.xx = np.mgrid[0:self.H, 0:self.W].astype(np.float32); self.at = {k[3:]: d[k] for k in d.files if k.startswith('at_')}; self.cover = np.clip(a[..., 3], 0, 1); c = np.clip(a[..., :3], 0, 40)
        b = np.minimum(c, 5); b = b * np.clip((b.max(2, keepdims=True) - .85) / .3, 0, 1); c = c + self.blur(b, 4) * .20 + self.blur(b, 14) * .22 + self.blur(b, 46) * .22; c = c * 1.15; c = np.where(c < .7, c, .7 + .3 * (1 - np.exp(-(c - .7) / .3))); c = np.where(c < .0031, c * 12.92, 1.055 * np.maximum(c, 1e-6) ** (1 / 2.4) - .055); g = (c @ np.array([.3, .59, .11], np.float32))[..., None]; c = g + (c - g) * 1.14; q = np.clip(c, 0, 1); self.img = np.clip(c + (q * q * (3 - 2 * q) - c) * .25, 0, 1)


def panel(s, img, who, c, dark, kid, solid, seed=3):
    """The slanted panel, and whoever is in it, an arm out of it."""
    page = Hud(s); right = who == 1; F = (lambda x: x) if right else (lambda x: 1920 - x); edge = [(F(1220), -20), (F(1960), -20), (F(1960), 1100), (F(960), 1100)]; m = Image.new('L', (s.W, s.H)); ImageDraw.Draw(m).polygon([(x * s.u, y * s.u) for x, y in edge], fill=255); m = np.asarray(m, np.float32) / 255
    back = mix(hx(dark), hx(c), smooth(s.yy / s.H + .25 * (s.xx / s.W if right else 1 - s.xx / s.W), .0, 1.1)); face = (F(1440), 330)
    for n, inner, col, most, sd in ((90, 330, WHITE, .75, seed), (60, 420, dark, .8, seed + 1)): a, k = focus(s, face, n, sd, inner, col, most, (3, 17)); back = mix(back, k, a)
    img = mix(img, img * .55, smooth(s.blur(m, 40), .02, .9) * .5); img = mix(img, back, m)
    for w, col in ((22, INK), (11, WHITE)): page.poly([(edge[0][0], -30), (edge[-1][0], 1110)], None, rgba(col), w)
    img = page.over(img); shadow = np.roll(np.roll(s.blur(solid, 3), int(14 * s.u), 0), int((12 if right else -12) * s.u), 1); return mix(mix(img, img * .45, shadow * .8), kid, solid)


def stadium_cut(s, img=None):
    """For the big screens."""
    back = mix(hx('#6a0f1c'), hx('#ff7a3c'), smooth(s.yy / s.H, 0, 1.1)); a, k = focus(s, (520, 330), 110, 3, 330, '#ffe0b0', .8, (3, 17)); img = mix(mix(back, k, a), s.img, s.cover); u = s.u; return img[int(20 * u):int(650 * u), int(20 * u):int(1140 * u)]


def stadium_play(s, img): return playing(s, img, ('Stag', 'Mammoth'), ((.62, .70), (.77, .77)), (('ATTACK!', 'ATTACK', 50, (590, 215), .30), (None, None, 0, 0, 1.0)))


def stadium_shout(s, img):
    a, k = focus(s, s.at['hit'], 150, 5, 430, '#fff2d8', .45); img = mix(img, k, a); img = impact(s, img, s.at['hit'], 230, '#ff8a2e'); q = Photo('stadium-cut'); img = panel(s, img, 0, '#ff6a3c', '#6a0f1c', q.img, q.cover); h = Hud(s); h.gauge(0, 'Stag', .57, .62); h.gauge(1, 'Mammoth', .48, .66); h.slam('ATTACK!', (960, 930), 1120, SAYS['ATTACK'], 4); return h.over(img)


if __name__ == '__main__':
    name = sys.argv[1]; s = Photo(name); out = globals()[name.replace('-', '_')](s, s.img); save(out, os.path.join(OUT, 'screen.png' if name.endswith('cut') else name + '.png'), (1120, 630) if name.endswith('cut') else (1920, 1080))
