"""What each place is painted with."""
from cel import *


def cumulus(s, spots, light, mid, dark, seed=1, tufts=()):
    """Heaped clouds: round tufts lit from one side. spots: (x, y, width, height) in pixels of 1920 x 1080; tufts: (x, y, radius) of one with a shape of its own. Gives colour and cover."""
    r = np.random.RandomState(seed); im = Image.new('RGBA', (s.W // 2, s.H // 2)); d = ImageDraw.Draw(im); k = s.u / 2; c = lambda h: tuple(int(v * 255) for v in hx(h)) + (255,); all_ = [list(tufts)]
    for x, y, w, h in spots:
        one = []
        for i in range(int(26 * (w / 400) ** .5) + 8): t = r.uniform(-1, 1); one.append((x + t * w / 2, y - (1 - abs(t) ** 1.7) * h * r.uniform(.25, 1), r.uniform(.17, .30) * h * (1.15 - .35 * abs(t))))
        all_.append(sorted(one, key=lambda t: t[1]) + [(x + (i / 9 * 2 - 1) * w * .52, y - .04 * h, .17 * h * (1.2 - .7 * abs(i / 9 * 2 - 1))) for i in range(10)])
    for one in all_:
        for a, b, q in one:
            for dx, dy, f, col in ((0, 0, 1, dark), (.10, -.12, .90, mid), (.20, -.24, .72, light)): d.ellipse([v * k for v in (a + dx * q - q * f, b + dy * q - q * f, a + dx * q + q * f, b + dy * q + q * f)], fill=c(col))
    a = np.asarray(im.resize((s.W, s.H), Image.BICUBIC), np.float32) / 255; return a[..., :3], a[..., 3]


class Place:
    edge, wide, ink, bright, shade, rim, back, lamps, lampon, aura, names, beastly = .30, 2.0, (.34, .24, .30), 1.0, (.6, .5, .66), (.4, .4, .4), (0, 0, 1), (), .6, 1.0, (), ((.74, .70, .80), (1.12, 1.12, 1.08))
    def __init__(self, name): self.name = name; self.set()
    def set(self): pass
    def air(self, s, img): return img
    def inked(self, s): return np.ones(s.id.shape, np.float32)
    def glows(self, s, img): return 0
    def finish(self, s, img): return img


class Canyon(Place):
    shade = np.array((.60, .47, .64), np.float32); bright = np.array((1.04, 1.02, .97), np.float32); ink = np.array((.42, .27, .32), np.float32); rim = (.50, .42, .22); back = np.array((-.6, .7, .4), np.float32)
    def set(self): self.names = ('Wyvern', 'Tortoise'); self.lamps = (('g0', SHINE[self.names[0]], .10), ('g1', SHINE[self.names[1]], .10)); self.lampon = .30

    def paint(self, s, base):
        land = (s.id >= GROUND) & (s.id < LAVA); p = s.p[land]; n = s.n[land]; xy = p[:, :2]; far = (s.id >= FAR)[land]; k = np.where(far, 5.0, 1.0)
        z = p[:, 2] / k * .95 + .35 * world(p / k[:, None], 2.6, 3) + .10 * world(p / k[:, None], .6, 4); i = np.floor(z * 1.15).astype(int); bands = np.stack([hx(c) for c in ('#c8683c', '#d98350', '#b4512f', '#e09a62', '#c25f38', '#a84a30')]); side = bands[i % 6]; f = z * 1.15 - i; side = np.where((f < .10)[:, None], side * .80, side); side = np.where(((f > .55) & (f < .62) & (i % 3 == 0))[:, None], hx('#f0c08a'), side)
        a, b = world(xy, 2.3, 5) + .4 * world(xy, .7, 6), world(xy, 1.2, 7) + .5 * world(xy, .35, 8); top = np.tile(hx('#eab473'), (len(p), 1)); top = np.where((a > .28)[:, None], hx('#f4c98a'), top); top = np.where((b > .62)[:, None], hx('#dc9c5c'), top)
        r = np.hypot(p[:, 0], p[:, 1]); arena = (s.id[land] == GROUND) & (r < 10.7); worn = world(xy, .9, 9) + .5 * world(xy, .28, 10)
        c = cracks(xy + .25 * np.stack([world(xy, .8, 11), world(xy, .8, 12)], -1), 2.6, 3); top = np.where((arena & (c < .035 + .03 * worn))[:, None], hx('#b57445'), top)
        ang = np.degrees(np.arctan2(p[:, 1], p[:, 0])); mark = (np.abs(r - 4.2) < .09) | (np.abs(r - 8.3) < .13) | (np.abs(r - 8.75) < .04) | ((r > 4.2) & (r < 8.3) & (np.abs((ang + 15) % 60 - 30) * r / 57.3 < .06)) | ((r < 1.25) & (r > 1.05)); top = np.where((arena & mark & (worn > -.42))[:, None], hx('#fbe6bd'), top)
        flat = smooth(n[:, 2], .52, .60)[:, None]; base[land] = side + (top - side) * flat
        d = s.id >= DUST; base[d] = hx('#f7dfb4')

    def air(self, s, img):
        far = (s.id >= FAR) & (s.id < LAVA); t = np.clip(1 - np.exp(-(s.z - 30) / 150), 0, .80) * far; return mix(img, hx('#b9d6ea'), t)

    def inked(self, s): return np.where((s.id >= FAR) & (s.id < LAVA) | s.sky, np.clip(40 / nd.minimum_filter(s.z, 3), .12, .9), 1).astype(np.float32)

    def sky(self, s):
        e = s.way[..., 2]; c = mix(hx('#fbeccb'), hx('#a9dcf2'), smooth(e, -.03, .10)); c = mix(c, hx('#4aa8e8'), smooth(e, .06, .30)); c = mix(c, hx('#1f6fd0'), smooth(e, .25, .62))
        col, a = cumulus(s, self.clouds, '#ffffff', '#e4effa', '#b9cfe8', 5); return mix(c, col, a * smooth(-s.yy, -(self.low + 40) * s.u, -(self.low - 60) * s.u))
    clouds, low = ((330, 300, 560, 250), (1430, 290, 640, 270), (900, 300, 520, 110)), 300

    def glows(self, s, img): return s.sky[..., None] * 0

    def finish(self, s, img):
        d = np.hypot((s.xx / s.W - .5) * 1.1, s.yy / s.H - .5); img = img * (1 - .30 * smooth(d, .42, .80))[..., None]; g = (img @ [.3, .59, .11])[..., None]; return g + (img - g) * 1.06


class Volcano(Place):
    beastly = ((.92, .72, .84), (1.36, 1.24, 1.12)); edge = .34; shade = np.array((.46, .36, .66), np.float32); bright = np.array((.98, .96, 1.10), np.float32); ink = np.array((.30, .18, .34), np.float32); rim = (.75, .30, .10); back = np.array((-.2, .9, .1), np.float32)
    def set(self): self.names = ('Phoenix', 'Octopus'); self.lamps = (('g0', SHINE['Phoenix'], .16), ('g1', SHINE['Octopus'], .16)); self.lampon = .55

    def paint(self, s, base):
        land = (s.id >= GROUND) & (s.id < LAVA); p, n = s.p[land], s.n[land]; far = (s.id >= FAR)[land]; k = np.where(far, 4.0, 1.0); a = world(p / k[:, None], 1.1, 3) + .5 * world(p / k[:, None], .4, 4)
        side = np.where((a > .25)[:, None], hx('#4a4058'), hx('#3a3147')); top = np.where((a > .30)[:, None], hx('#7d7396'), hx('#6a6083')); top = np.where((a < -.62)[:, None], hx('#584e70'), top)
        r = np.hypot(p[:, 0], p[:, 1]); worn = world(p[:, :2], .9, 9) + .5 * world(p[:, :2], .28, 10); ang = np.degrees(np.arctan2(p[:, 1], p[:, 0])); self.mark = np.zeros(s.id.shape, bool); m = ((np.abs(r - 4.2) < .09) | (np.abs(r - 8.3) < .13) | (np.abs(r - 8.75) < .04) | ((r > 4.2) & (r < 8.3) & (np.abs((ang + 15) % 60 - 30) * r / 57.3 < .06)) | ((r < 1.25) & (r > 1.05))) & (worn > -.42) & ~far & (n[:, 2] > .9); self.mark[land] = m
        top = np.where(m[:, None], hx('#ff8a3a'), top); base[land] = side + (top - side) * smooth(n[:, 2], .5, .6)[:, None]; base[s.id >= DUST] = hx('#8f86ac')
        self.lava = s.id == LAVA; q = s.p[self.lava]; xy = q[:, :2]; big = np.clip(s.z[self.lava] / 30, 1, 14); lev = 2.0 ** np.floor(np.log2(big)); c = cracks((xy + .7 * np.stack([world(xy, 2.1, 11), world(xy, 2.1, 12)], -1)) / lev[:, None], 2.9, 6); w = .5 * world(xy / lev[:, None], 1.4, 13)
        hot = np.tile(hx('#ff5a14'), (len(q), 1)); hot = np.where((c < .34 + .22 * w)[:, None], hx('#ffa726'), hot); hot = np.where((c < .13 + .10 * w)[:, None], hx('#fff0a0'), hot); hot = np.where((c > .86 + .5 * w)[:, None], hx('#c22a10'), hot); hot = np.where((c > 1.12 + .5 * w)[:, None], hx('#6a1518'), hot); base[self.lava] = hot; self.raw = base.copy()

    def air(self, s, img):
        img = np.where(self.lava[..., None], self.raw, img); low = np.clip((s.p[..., 2] + 1.7) / 2.6, 0, 1); side = (1 - np.clip(np.abs(s.n[..., 2]), 0, 1)) * ((s.id >= GROUND) & (s.id < LAVA)); t = np.exp(-low * 2.4) * side
        t = .55 * smooth(t, .16, .19) + .45 * smooth(t, .46, .5); img = screen(img, t[..., None] * np.array((.95, .30, .05))); far = (s.id >= FAR) & (s.id < LAVA); q = np.clip(1 - np.exp(-(s.z - 24) / 190), 0, .72) * far; img = mix(img, mix(hx('#e0522e'), hx('#5a2a6a'), smooth(s.way[..., 2], -.02, .16)), q)
        cone = s.id == FAR + 9; ang = np.arctan2(s.p[..., 1] - 420, s.p[..., 0] - 14); run = np.abs(((ang * 5.2 + .25 * np.sin(s.p[..., 2] * .13) + .12 * np.sin(s.p[..., 2] * .4)) % 1) - .5); m = cone & (run < .015 + .055 * np.clip(s.p[..., 2] / 39, 0, 1)); img = np.where(m[..., None], hx('#ffb03a'), img); m = cone & (s.p[..., 2] > 36.5); return np.where(m[..., None], hx('#ffd070'), img)

    def inked(self, s): return np.where((s.id >= FAR) | s.sky, np.clip(30 / nd.minimum_filter(s.z, 3), 0, .9), 1).astype(np.float32) * np.where(s.id >= FX, 3, 1)

    def sky(self, s):
        e = s.way[..., 2]; c = mix(hx('#ff8a3c'), hx('#d8403c'), smooth(e, -.01, .07)); c = mix(c, hx('#7a2560'), smooth(e, .05, .17)); c = mix(c, hx('#2c1a4e'), smooth(e, .14, .33)); c = mix(c, hx('#120d2c'), smooth(e, .30, .60))
        r = np.random.RandomState(3); im = Image.new('L', (s.W, s.H)); d = ImageDraw.Draw(im)
        for _ in range(230): x, y, q = r.rand() * s.W, r.rand() ** 1.4 * s.H * .30, (.6 + 1.3 * r.rand() ** 4) * s.u; d.ellipse((x - q, y - q, x + q, y + q), fill=int(120 + 135 * r.rand()))
        c = screen(c, (np.asarray(im, np.float32) / 255)[..., None] * np.array((.8, .75, 1.)))
        col, q = cumulus(s, self.smoke, '#6a2f5e', '#4a2350', '#331a40', 4); c = mix(c, col, q); x, y = s.at.get('summit', (900, -900)); t = np.sort(r.rand(70))[::-1]; t = np.concatenate([t, np.linspace(.12, 0, 8)])  # what comes out of the mountain
        col, q = cumulus(s, (), '#ff9a55', '#c04a4c', '#5e2850', 9, [(x + 330 * a ** 1.4 + r.uniform(-1, 1) * (8 + 80 * a), y + 6 - 270 * a + r.uniform(-1, 1) * 40 * a, 16 + 62 * a * r.uniform(.6, 1.1)) for a in t]); c = mix(c, col, q)
        return c
    smoke = (150, 170, 620, 150), (1720, 190, 700, 170)

    def glows(self, s, img): return (self.lava * np.clip(8 / s.z, .15, .5))[..., None] * self.raw * .55 + self.mark[..., None] * np.array((1, .4, .1)) * .5

    def finish(self, s, img):
        r = np.random.RandomState(8); im = Image.new('RGB', (s.W, s.H)); d = ImageDraw.Draw(im)
        for _ in range(170):
            x, y, q = r.rand() * s.W, r.rand() * s.H, (1.1 + 3.4 * r.rand() ** 5) * s.u; l = r.uniform(1, 3.2); d.line((x, y, x + q * l * .5, y - q * l), fill=(255, int(120 + 100 * r.rand()), 50), width=max(1, int(q * 1.2)))
        e = np.asarray(im, np.float32) / 255; img = screen(img, e + s.blur(e, 5) * 1.2); d = np.hypot((s.xx / s.W - .5) * 1.1, s.yy / s.H - .5); img = img * (1 - .38 * smooth(d, .40, .80))[..., None]; g = (img @ [.3, .59, .11])[..., None]; return g + (img - g) * 1.08
