"""Last Train as a wanted poster, in four looks:   python3 looks.py engraving|showbill|tintype|cutouts plan|show|end
Each look says how to print a scene (world), how to print a small picture (small) and what its bills are made of (the rest)."""
import sys
from press import *

MOVES = ('Shoot', 'Duck', 'Kick', 'Switch')
BEATS = {'Shoot': 'BEATS KICK', 'Duck': 'BEATS SHOOT', 'Kick': 'BEATS DUCK', 'Switch': 'DODGES BOTH'}
KEYS = {'Shoot': 'SPACE', 'Duck': 'S', 'Kick': 'W', 'Switch': 'A / D'}


class Look:
    paper, ink, red, blue, gold = '#e4cc98', '#21150f', '#a8281c', '#24498a', '#b98524'
    head, block, plain, slim = 'Rye', 'Holtwood', 'FellSC', 'Smokum'
    torn, burnt, folds, nails, shadow, wear = 1.0, .35, 0, True, .45, .5
    cards = None  # another paper for each move
    turn = 1.0    # how crooked things hang

    def __init__(self): self.kept = {}

    def world(self, S): raise NotImplementedError
    def small(self, S): raise NotImplementedError  # rgb, how much of it, and whether it's ink on the bill's own paper
    def screen(self, img, u): return img           # what goes over everything, after the bills

    def small_(self, name, tall, u):
        """A little picture so many pixels high, cut to its own edges."""
        k = (name, tall)
        if k not in self.kept:
            S = Shot(name, tall); face = name in ('red', 'blue'); rgb, a, own = self.small(S); ys, xs = np.where(S.id > 0); p = 0 if face else int(4 * S.H / tall); y0, y1, x0, x1 = max(0, ys.min() - p), min(S.H, ys.max() + 1 + p), max(0, xs.min() - p), min(S.W, xs.max() + 1 + p)  # with room for the line round it
            if face: m = int(.05 * S.H); y0 = max(0, y0 - m); hx = int(S.spots['head'][0]); half = int((y1 - y0) * .60); x0, x1 = max(0, hx - half), min(S.W, hx + half)
            s = tall * u / (S.H if face else max(y1 - y0, (x1 - x0) * .86)) * (S.H / (y1 - y0) if face else 1); q = [rgb[y0:y1, x0:x1, i] for i in range(3)] + [a[y0:y1, x0:x1]]; w, h = max(1, int((x1 - x0) * s)), max(1, int((y1 - y0) * s)); q = [grown(v, w, h, Image.LANCZOS if s < 1 else Image.BICUBIC).clip(0, 1) for v in q]
            self.kept[k] = np.dstack(q[:3]), q[3], own
        return self.kept[k]

    # ------------------------------------------------------------ bills
    def bill(self, w, h, u, rows, seed=1, colour=None, frame=True, margin=9, folds=None, torn=None, face=None):
        """rows, from the top: ('t', words, height, font, colour), ('p', picture, height), ('r',) a rule, ('h', hearts left, loaded, colour), ('g', gap)."""
        s = Sheet.bill(w, h, u, colour or self.paper, seed, self.torn if torn is None else torn, folds=self.folds if folds is None else folds, burnt=self.burnt); W = s.w; wear = worn(s.w, s.h, u, seed, self.wear); s.marks = {}
        layer = lambda m, x, y, c: s.ink(m * wear[int(y):int(y) + m.shape[0], int(x):int(x) + m.shape[1]], x, y, c)
        if frame:
            g = np.zeros((s.h, s.w), np.float32)
            for at, wide in ((margin - 2, 2.2), (margin + 2.4, .8)): a, b = int(at * u), int((at + wide) * u + .5); m = np.zeros_like(g); m[a:s.h - a, a:s.w - a] = 1; m[b:s.h - b, b:s.w - b] = 0; g = np.maximum(g, m)
            layer(g, 0, 0, self.ink)
        inner = w - 2 * (margin + 8 if frame else margin); y = (margin + 8 if frame else margin) * u
        for r in rows:
            if r[0] == 't':
                m = words(r[1], r[3] or self.head, inner * u, r[2] * u, *(r[5:6] or (1.5,))); x = (W - m.shape[1]) / 2; layer(m, x, y, r[4] or self.ink); side = (inner * u - m.shape[1]) / 2 - 7 * u
                if side > 9 * u and len(r) < 7:  # a short line gets a rule on both sides
                    q = np.ones((max(1, int(1.6 * u)), int(side)), np.float32); my = y + r[2] * u / 2
                    for x1 in ((W - inner * u) / 2, (W + inner * u) / 2 - side): layer(q, x1, my - 2.2 * u, r[4] or self.ink); layer(q, x1, my + 1.2 * u, r[4] or self.ink)
                y += r[2] * u
            elif r[0] == 'p':
                rgb, a, own = self.small_(r[1], r[2], u)
                if rgb.shape[1] > inner * u: c = int((rgb.shape[1] - inner * u) / 2); rgb, a = rgb[:, c:c + int(inner * u)], a[:, c:c + int(inner * u)]
                s.picture(rgb, a, (W - rgb.shape[1]) / 2, y + (r[2] * u - rgb.shape[0]) / 2, own); s.marks['p'] = (y / u, r[2]); y += r[2] * u
            elif r[0] == 'r': layer(np.ones((max(1, int(1.5 * u)), int(inner * u)), np.float32), (W - inner * u) / 2, y, self.ink); y += 1.5 * u
            elif r[0] == 'g': y += r[1] * u
            elif r[0] == 'h':
                n, full, c, size = r[1:5]; m = heart(size * u); gap = size * 1.14; x0 = w / 2 - gap * 1.5 - size * .36; s.marks['h'] = [(x0 + (i + .5) * gap, y / u + size / 2) for i in range(3)]
                for i in range(3): layer(m if i < n else np.clip(m - nd.grey_erosion(m, size=(max(3, int(2.4 * u)),) * 2), 0, 1), (x0 + (i + .5) * gap - size / 2) * u, y, c if i < n else self.ink)
                b = cartridge(size * .62 * u, size * 1.30 * u, full); layer(b, (x0 + 3.14 * gap) * u, y - size * .15 * u, self.gold if full else self.ink); y += size * u
        return s

    def hang(self, img, s, x, y, turn=0, nail=True):
        if nail and self.nails: s.nail(s.w / s.u / 2, 9)
        lay(img, s, x, y, turn * self.turn, self.shadow)

    def strip(self, img, u, w, h, x, y, rows, turn=0, colour=None, seed=1, frame=False, margin=8): s = self.bill(w, h, u, rows, seed, colour, frame, margin); lay(img, s, x, y, turn * self.turn, self.shadow)

    def card(self, move, u, w=150, h=196, seed=1):
        c = (self.cards or {}).get(move); return self.bill(w, h, u, [('t', move.upper(), 29, self.head, self.accent(move)), ('g', 5), ('r',), ('g', 3), ('p', move, h - 96), ('g', 3), ('r',), ('g', 5), ('t', BEATS[move], 14, self.block, None)], seed, c, margin=7)

    def accent(self, move): return self.ink

    def plate(self, who, hearts, loaded, u, w=186, h=246):
        c = (self.red, self.blue)[who]; s = self.bill(w, h, u, [('t', 'WANTED', 36, self.head, None), ('g', 5), ('p', ('red', 'blue')[who], h - 137), ('r',), ('g', 5), ('t', f'PLAYER {who + 1}', 15, self.block, c), ('g', 7), ('h', hearts, loaded, c, 30)], 31 + who)
        for i in range(hearts, 3): s.hole(*s.marks['h'][i], 8.5, seed=i + who * 5)
        return s

    def clock(self, img, u, t): self.strip(img, u, 128, 62, 960, 62, [('g', 3), ('t', t, 32, self.block, None, 1.0, 0)], 0, seed=8, frame=True, margin=6)

    # ------------------------------------------------------------ the three moments
    def picture(self, moment):
        S = Shot(moment); u = S.u; img = np.ascontiguousarray(self.world(S)).astype(np.float32); getattr(self, moment)(img, S, u); return self.screen(img, u)

    def plates(self, img, u, red, blue): self.hang(img, self.plate(0, *red, u), 134, 158, 1.6); self.hang(img, self.plate(1, *blue, u), 1920 - 134, 158, -1.4)

    def plan(self, img, S, u):
        self.plates(img, u, (2, True), (3, False)); self.clock(img, u, '1:24'); y = 836; x = lambda k: 960 + (k - 1) * 172
        for k, m in enumerate(('Shoot', 'Duck')): self.hang(img, self.card(m, u, seed=40 + k), x(k), y, (-1.6, 1.2)[k])
        s = self.bill(150, 196, u, [('g', 40), ('t', '3', 84, self.head, self.red, 1.0, 0)], 44, margin=7); s.a *= .93; lay(img, s, x(2), y, 0, self.shadow)  # the next one to pick
        self.strip(img, u, 158, 48, x(2), y - 128, [('g', 4), ('t', 'TUNNEL', 24, self.block, '#f6e7c0')], -2, self.red, 9, margin=9)
        self.strip(img, u, 520, 50, 960, 662, [('g', 6), ('t', 'IN THE TUNNEL: DUCK OR KICK', 22, self.plain, None, 1.2, 0)], .5, seed=12)
        # the time that's left: a fuse
        x0, x1, part = 700, 1220, .58; yy = 952; at = x0 + (x1 - x0) * part; self.fuse(img, u, x0, at, x1, yy)
        # how far the other one is
        self.strip(img, u, 150, 84, 588, 836, [('g', 4), ('t', 'RIVAL', 20, self.block, None)], -2.5, seed=15, frame=True, margin=6)
        for k in range(3): m = star(28 * u); m = m if k < 1 else np.clip(m - nd.grey_erosion(m, size=(int(3.4 * u) | 1,) * 2), 0, 1); self.press(img, m, 588 + (k - 1) * 34, 852, u, self.blue if k < 1 else self.ink)
        for k, m in enumerate(MOVES): self.key(img, u, 960 + (k - 1.5) * 226, 1014, KEYS[m], m.upper(), (self.cards or {}).get(m), 50 + k)

    def key(self, img, u, x, y, key, name, colour, seed):
        s = self.bill(214, 58, u, [], seed, colour, False); kw = max(40, 13 * len(key) + 18); q = np.ones((int(36 * u), int(kw * u)), np.float32); s.ink(q * worn(s.w, s.h, u, seed, .3)[:q.shape[0], :q.shape[1]], 12 * u, 11 * u, self.ink)
        m = words(key, self.block, (kw - 12) * u, 17 * u, 1.0); s.ink(m, (12 + kw / 2) * u - m.shape[1] / 2, 29 * u - m.shape[0] / 2, self.paper); m = words(name, self.head, (214 - kw - 44) * u, 25 * u, 1.1); s.ink(m, (12 + kw + (214 - 12 - kw) / 2) * u - m.shape[1] / 2, 29 * u - m.shape[0] / 2, self.ink); lay(img, s, x, y, 0, self.shadow, 5)

    def press(self, img, m, x, y, u, colour):
        h, w = m.shape; y0, x0 = int(y * u - h / 2), int(x * u - w / 2); q = (slice(y0, y0 + h), slice(x0, x0 + w)); img[q] = mix(img[q], hexed(colour), m)

    def fuse(self, img, u, x0, at, x1, y):
        s = Sheet.bill(x1 - x0 + 40, 26, u, self.paper, 17, self.torn, burnt=self.burnt); lay(img, s, (x0 + x1) / 2, y, 0, self.shadow, 4); w = int((at - x0) * u); yy, xx = np.mgrid[0:int(12 * u), 0:w].astype(np.float32); rope = np.where(((xx + yy * 1.2) / u) % 9 < 6.2, 1, .25).astype(np.float32); self.press(img, rope, (x0 + at) / 2, y, u, self.ink)
        self.press(img, np.ones((int(2 * u), int((x1 - at) * u)), np.float32), (at + x1) / 2, y, u, self.ink); self.press(img, star(46 * u, 9, .42), at, y, u, self.red); self.press(img, star(24 * u, 9, .5), at, y, u, '#f3b53a')

    def show(self, img, S, u):
        self.plates(img, u, (2, False), (3, True)); self.clock(img, u, '1:19'); self.hang(img, self.card('Shoot', u, 172, 224, 40), 134, 918, 2); self.hang(img, self.card('Duck', u, 172, 224, 41), 1920 - 134, 918, -2)
        self.headline(img, u, 'MISSED!', 'DUCK BEATS SHOOT', self.blue); self.beats(img, u)

    def headline(self, img, u, big, small, colour): self.strip(img, u, 660, 176, 960, 196, [('g', 5), ('t', big, 98, self.head, colour, 1.6, 0), ('g', 13), ('t', small, 27, self.block, None, 1.2)], -1.2, seed=21, frame=True, margin=9)

    def beats(self, img, u):
        self.strip(img, u, 236, 58, 960, 1016, [], 0, seed=22)
        for k in range(3):
            if k == 2: self.press(img, arch(44 * u, 27 * u), 960 + 70, 1016, u, self.ink)
            else: m = star((36 if k == 1 else 28) * u); self.press(img, m, 960 + (k - 1) * 70, 1016, u, self.red if k == 1 else self.ink)

    def end(self, img, S, u):
        s = self.bill(452, 640, u, [('t', 'STILL', 54, self.block, None), ('g', 11), ('t', 'WANTED', 96, self.head, self.red), ('g', 11), ('r',), ('g', 4), ('p', 'red', 296), ('r',), ('g', 10), ('t', 'PLAYER 1', 41, self.block, None), ('g', 13), ('h', 1, True, self.red, 52)], 61, margin=14, folds=3)
        for i in (1, 2): s.hole(*s.marks['h'][i], 15, i)
        self.hang(img, s, 1090, 372, 1.8)
        s = self.bill(400, 566, u, [('t', 'NO LONGER', 39, self.block, None), ('g', 10), ('t', 'WANTED', 80, self.head, None), ('g', 10), ('r',), ('g', 4), ('p', 'blue', 258), ('r',), ('g', 10), ('t', 'PLAYER 2', 36, self.block, None), ('g', 11), ('h', 0, False, self.blue, 46)], 62, margin=13, folds=3)
        for i in range(3): s.hole(*s.marks['h'][i], 13.5, i + 7)
        self.hang(img, s, 1590, 400, -4); self.strip(img, u, 408, 74, 1588, 474, [('g', 10), ('t', 'OFF THE TRAIN', 38, self.block, '#f8ead0', 1.2, 0)], 9, self.red, 64, margin=10)
        self.strip(img, u, 1240, 196, 1200, 900, [('g', 7), ('t', 'YOU STAY ON BOARD', 104, self.head, self.red, 1.5, 0), ('g', 15), ('t', 'THREE HITS, AND OFF THEY GO', 29, self.block, None, 1.1)], -.7, seed=63, frame=True, margin=11)


def sunny(S):
    """How light everything is, 0 to 1."""
    return np.clip(.20 + .74 * S.sun + .34 * (S.open - .35), 0, 1.1)


def blast(S, u, out=170, points=11, seed=2, flat=.62):
    """The flash of the shot, as a mask, and the bullet's way as another."""
    x, y = S.spots['muzzle']; rs = np.random.RandomState(seed); im = Image.new('L', (S.W, S.H)); d = ImageDraw.Draw(im); a = np.pi * np.arange(points * 2) / points; r = [(out * (.45 + .6 * max(0, np.cos(v)) + .25 * rs.rand()) if i % 2 == 0 else out * .22) * u for i, v in enumerate(a)]
    d.polygon([(x + q * np.cos(v) + 14 * u, y + q * np.sin(v) * flat) for q, v in zip(r, a)], fill=255); way = Image.new('L', (S.W, S.H)); d = ImageDraw.Draw(way); d.polygon([(x + 150 * u, y - 1.5 * u), (x + 1010 * u, y - 25 * u), (x + 1010 * u, y - 17 * u), (x + 150 * u, y + 1 * u)], fill=255); d.ellipse((x + 1002 * u, y - 27 * u, x + 1036 * u, y - 15 * u), fill=255)
    return np.asarray(im, np.float32) / 255 * ~S.red, np.asarray(way, np.float32) / 255


# ================================================================ 1. one engraving, black on tan, with the coats in a second ink
class Engraving(Look):
    paper, ink, red, blue = '#e6cf9d', '#22160f', '#b02a1b', '#25508f'
    head, block, plain = 'Rye', 'Holtwood', 'FellSC'

    def lines(self, S, gap=6.2):
        u = S.u; T = sunny(S); x, y, z = (S.where[..., i] for i in range(3)); full = S.name in WHOLE; base = S.lum.copy()
        base[S.is_('Rock', 'Sand')] = .80; base[S.is_('Rock') & S.ids(30, 60)] = .60; base[S.is_('Wood')] = .30 + .9 * S.lum[S.is_('Wood')]; base[S.is_('Leaf')] = .52; base[S.is_('Iron') & S.people] = .70; base[S.is_('Dyed')] = .72; base[S.is_('Skin')] = .80; base[S.is_('Smoke')] = .95; base[S.is_('Paint')] = np.clip(.25 + S.lum[S.is_('Paint')], 0, .8)
        dark = 1 - np.clip(base, .04, 1) * (.25 + .85 * T); dark = np.clip((dark - .16) * 1.28, 0, 1)
        rock = S.ids(10, 30); beds = .5 + .5 * np.sin(z * .42 + 1.3 * S.noise(240, 6, 2)); dark = np.where(rock, np.clip(.30 + .95 * (1 - T) + .22 * (beds > .62), 0, .86), dark)
        if full: dark = np.where(S.people | rock, dark, dark * (1 - .55 * S.far))
        K = np.zeros((S.H, S.W), np.float32)
        def cut(m, c, d, g=gap):
            if m.any(): K[m] = np.maximum(K, engrave(c.astype(np.float32), d, g, u))[m]
        face = S.is_('Skin'); dark = np.where(face, np.clip(dark * (.80 if full else .62), .10, .62), dark)
        soft = S.noise(150, 3, 3); people = S.people; ground = np.isin(S.id, (1, 2)); mesa = S.ids(10, 30); roof = S.ids(60, 80); smoke = S.id == 80; rest = ~(people | ground | mesa | roof | smoke | S.sky)
        dk = 1.0 if full else .95
        cut(people, z + .32 * x + .25 * y, dark * dk, gap * (.72 if full else .8)); cut(people & (dark > .56), z * .5 - .7 * x - .55 * y, (dark - .50) * 1.35, gap * .8)
        cut(ground, np.hypot(x - 2, y * .9) + .35 * soft + .5 * z, dark * .62, gap * 1.15); cut(ground & (dark > .55), x + .6 * y, (dark - .5) * .8, gap * 1.4)
        cut(mesa, z + 1.2 * soft, dark * .62, gap * .8); cut(mesa & (dark > .55), x * .7 + y * .7 + z * .12, (dark - .42) * 1.0, gap * .9)
        up = np.abs(S.n[..., 2]) > .5; cut(roof & up, x + .004 * soft, dark * .92, gap * .85); cut(roof & ~up, z + .02 * y, dark * .95, gap * .85); cut(roof & (dark > .55), y + .25 * x, (dark - .5) * 1.0, gap * 1.1)
        cut(smoke, z + .45 * x - .3 * y, dark * 1.05, gap * .9); cut(rest, z * .35 + x * .8 + y * .5, dark, gap * .8); cut(rest & (dark > .5), z - .3 * x, (dark - .45) * 1.1, gap)
        solid = step(dark + .04 * soft, .90, .95) * ~S.sky; K = np.maximum(K, solid)
        K = np.maximum(K, S.outline(.82 if full else .9))
        if full:  # a clear edge round the two of them, so they stand out from what's behind
            away = nd.distance_transform_edt(~people).astype(np.float32) / u; K = K * (1 - step(away, 1.4, 2.0) * step(6.4 - away, 0, .8))
        return K, dark

    def world(self, S):
        u = S.u; K, dark = self.lines(S); cloud = grown(noise(S.W // 5, S.H, 95 * u, 5, 5), S.W, S.H); h = S.yy / S.H
        band = step(cloud, .12, .5); d = np.clip(.46 - .62 * h, .10, 1) * (1 - band) ; rim = np.exp(-((cloud - .16) / .05) ** 2) * .25; sky = engrave((S.yy / u + 7 * S.noise(420, 4, 2) + 5 * smooth(cloud, 0, .7)).astype(np.float32), np.clip(d + rim, 0, .7), 6.2, u); K = np.where(S.sky, sky, K)
        if S.name == 'show':
            f, way = blast(S, u); r = np.hypot(S.xx - S.spots['muzzle'][0] - 20 * u, (S.yy - S.spots['muzzle'][1]) * 1.25) / u; an = np.arctan2(S.yy - S.spots['muzzle'][1], S.xx - S.spots['muzzle'][0]); ray = step(np.abs(((an * 46 / np.pi) % 1) - .5) * 2, .72, .8) * step(210 - r + 60 * np.sin(an * 23) ** 2, 0, 6) * step(r, 96, 100) * ~S.people
            glow = step(190 - r, 0, 60) * ~S.people; K = K * (1 - glow); K = np.maximum(K, ray); e = S.stroke(nd.binary_dilation(f > .5) ^ (f > .5), 3.4); K = np.maximum(K * (1 - f), e); w = way > .5; K = np.maximum(K * (1 - S.stroke(w, 11)), way)
        P = paper(S.W, S.H, self.paper, u, 4, .7, 3); wear = worn(S.W, S.H, u, 6, .55); img = P.copy(); coat = S.is_('Dyed') & S.people; off = (int(2.5 * u), int(-2 * u))
        for who, c in ((S.red, self.red), (S.blue, self.blue)): m = nd.gaussian_filter((np.roll(who & coat, off, (0, 1))).astype(np.float32), .6 * u); img = mix(img, img * hexed(c) * 1.12, m * (.86 + .1 * wear))
        img = mix(img, hexed(self.ink) * .9 + .1 * img, np.clip(K, 0, 1) * wear * .96); return self.edge(img, S)

    def edge(self, img, S):
        """The whole screen is a bill: a border, and torn edges on the boards it hangs on."""
        u = S.u; W, H = S.W, S.H; d = ragged(W, H, u, 77, 1.5) - 3; y, x = np.mgrid[0:H, 0:W].astype(np.float32); r = np.minimum(np.minimum(x, W - 1 - x), np.minimum(y, H - 1 - y)) / u; ink = hexed(self.ink); P = paper(W, H, self.paper, u, 4, 1.1, 0)
        img = mix(P, img, step(r, 25.5, 26)); line = np.maximum(step(3.2 - np.abs(r - 24), 0, .6), step(1 - np.abs(r - 17.5), 0, .6)); img = mix(img, ink, line * worn(W, H, u, 78, .6)); img = mix(img, img * np.array((.55, .36, .20), np.float32), .85 * np.exp(-np.clip(d, 0, None) / 7))
        plank = np.array((.16, .10, .07), np.float32) * (1 + .3 * noise(W, H // 40 + 2, 300, 3, 4)[:1, :, None]); return mix(plank, img, np.clip(d * u + .5, 0, 1))

    def small(self, S):
        K, dark = self.lines(S, 3.4 if S.name in MOVES else 4.0); u = S.u; rgb = np.ones((S.H, S.W, 3), np.float32); coat = S.is_('Dyed')
        if S.name in ('red', 'blue'):
            rgb = mix(rgb, hexed(self.red if S.name == 'red' else self.blue) * 1.12, coat * .88); r = np.hypot((S.xx - S.spots['head'][0]) / S.W, (S.yy - S.H * .5) / S.H); K = np.where(S.sky, engrave(S.yy / u, np.clip(.62 - 1.05 * r, .06, .5), 4.0, u), K)
        return rgb * (1 - K[..., None] * (1 - hexed(self.ink))), np.ones((S.H, S.W), np.float32), True



# ================================================================ 2. a printed show bill: five flat inks and crayon shade
class Showbill(Look):
    paper, ink, red, blue, gold = '#f6e6bd', '#1f1b3a', '#d8321f', '#1f62b8', '#eea824'
    head, block, plain = 'Sancreek', 'Ultra', 'Bevan'
    burnt, wear, torn, shadow = .10, .32, .5, .5
    cards = {'Shoot': '#f0b13c', 'Duck': '#8fc1ab', 'Kick': '#ee8a5c', 'Switch': '#b9b2d8'}
    TONES = dict(Rock='f7b552 de5a34 6b2a50', Sand='f9d58b f0a94c c9603c', Leaf='6fb08f 2c7d74 1f3154', Wood='edbd78 c07a45 5a2d48', Paint='df6a42 a93a34 451f45', Iron='93b0aa 456a72 1f1b3a', Brass='fbd268 dc9128 6b2a50', Cloth='fbecc6 d8b07c 8c5560', Leather='cc8242 85452c 3c1d3a', Skin='f8c795 d98c56 85403f', Hair='4b2b45 2b1b38 1f1b3a', Glow='ffe9a0 ffe9a0 ffe9a0', Smoke='fff6dd f6d7a4 dd9a74')
    COATS = {101: 'ee3e26 b81f22 5c1236', 102: '3f8ae0 1f55aa 152a62'}

    def flat(self, S, coat=None):
        u = S.u; T = sunny(S); grain = noise(S.W, S.H, 2.4 * u, 14, 2) * .11 + S.noise(60, 15, 3) * .03; full = S.name in WHOLE; lit, mid = step(T + grain, .66, .69), step(T + grain, .335, .365); tab = np.zeros((16, 3, 3), np.float32)
        for k, v in self.TONES.items(): tab[KIND[k]] = [hexed(c) for c in v.split()]
        tab[KIND['Dyed']] = [hexed(c) for c in ('fbecc6', 'd8b07c', '8c5560')]; q = tab[np.clip(S.kind, 0, 15)]
        murk = S.is_('Cloth', 'Leather') & (S.lum < .30); q[murk] = np.array([hexed(v) for v in '6a4468 38244a 1f1b3a'.split()])
        for who, c in self.COATS.items():
            m = (S.id == who) & S.is_('Dyed') & (S.name not in MOVES)
            if m.any(): q[m] = np.array([hexed(v) for v in c.split()])
        car = S.is_('Paint') & (S.alb[..., 0] < S.alb[..., 1] * 1.25)
        if car.any(): q[car] = np.array([hexed(v) for v in '6fa39a 2f6a70 1f1b3a'.split()])
        img = mix(mix(q[..., 2, :], q[..., 1, :], mid), q[..., 0, :], lit)
        if full: img = mix(img, hexed('f3a45c'), np.where(S.people, 0, step(S.far, .32, .9) * .38))
        return img, step(.12 - T - grain * .5, 0, .03) * ~S.sky

    def world(self, S):
        u = S.u; img, black = self.flat(S); h = S.yy / S.H; low = .36 if S.name == 'plan' else .44; grain = noise(S.W, S.H, 2.6 * u, 24, 2) * .035; t = h / low + grain
        sky = mix(np.broadcast_to(hexed('1f8a92'), img.shape), hexed('f6c65c'), smooth(t, .15, .74)); sky = mix(sky, hexed('f07a3a'), smooth(t, .74, 1.15)); cx, cy = dict(plan=(.405 * S.W, .37 * S.H), show=(.5 * S.W, .47 * S.H), end=(.285 * S.W, .40 * S.H))[S.name]
        an = np.arctan2(S.yy - cy, S.xx - cx); ray = step(np.cos(an * 26), -.12, .12); r = np.hypot(S.xx - cx, S.yy - cy) / S.H; sky = mix(sky, mix(sky, hexed('fff0c4'), .62), ray * step(r, .16, .165)); sun = step(.165 - r, 0, .002); sky = mix(sky, hexed('fff0c4'), step(.20 - r, 0, .002)); sky = mix(sky, hexed('e2391f'), sun)
        cloud = grown(noise(S.W // 6, S.H, 90 * u, 31, 4), S.W, S.H); c = step(cloud, .42, .43) * step(low * .86 - h, 0, .02); clear = step(r, .21, .213) if S.name == 'end' else 1; sky = mix(sky, hexed('fbe9bd'), c * .95 * clear); sky = mix(sky, hexed('e9a05a'), clear * step(np.roll(cloud, int(-9 * u), 0), .42, .43) * step(.43 - cloud, 0, .01) * step(low * .86 - h, 0, .02) * .9)
        img = np.where(S.sky[..., None], sky, img); K = np.maximum(black, S.outline(.78)); shift = lambda a, dy, dx: np.roll(a, (int(dy * u), int(dx * u)), (0, 1)); img = np.dstack([shift(img[..., 0], -1.2, 1.4), img[..., 1], shift(img[..., 2], 1.2, -1.0)])
        if S.name == 'show':
            f, way = blast(S, u, 230, 13); f2, _ = blast(S, u, 130, 11, 5); img = mix(img, hexed('ffcf3a'), f); img = mix(img, hexed('fff6dd'), f2); K = np.maximum(K * (1 - f), S.stroke(nd.binary_dilation(f > .5) ^ (f > .5), 4)); w = way > .5; img = mix(img, hexed('fff6dd'), S.stroke(w, 7)); K = np.maximum(K * (1 - S.stroke(w, 7)), S.stroke(nd.binary_dilation(S.stroke(w, 7) > .5) ^ (S.stroke(w, 7) > .5), 2))
        P = paper(S.W, S.H, self.paper, u, 14, .8, 3); wear = worn(S.W, S.H, u, 16, .42); q = mix(P, img * (.80 + .20 * P / hexed(self.paper)), .97 * wear + .02); q = mix(q, hexed(self.ink), K * worn(S.W, S.H, u, 17, .4) * .97)
        y, x = S.yy, S.xx; r = np.minimum(np.minimum(x, S.W - 1 - x), np.minimum(y, S.H - 1 - y)) / u; q = mix(P, q, step(r, 21, 21.6)); return mix(q, hexed(self.red), np.maximum(step(4.2 - np.abs(r - 18), 0, .6), step(1.1 - np.abs(r - 10), 0, .6)) * wear)

    def small(self, S):
        img, black = self.flat(S); K = np.maximum(black, S.outline(.85)); img = mix(img, hexed(self.ink), K); a = (~S.sky).astype(np.float32); u = S.u
        if S.name in ('red', 'blue'):
            an = np.arctan2(S.yy - S.H * .52, S.xx - S.spots['head'][0]); back = mix(np.broadcast_to(hexed('f7c65a' if S.name == 'red' else 'f0843e'), img.shape), hexed('fff0c4'), step(np.cos(an * 16), -.1, .1) * .8); img = np.where(S.sky[..., None], back, img); a[:] = 1
        else: a = np.clip(nd.gaussian_filter(np.maximum(a, K), .5 * u), 0, 1)
        return img, a, False

    def accent(self, move): return self.ink


# ================================================================ 3. a photograph on a metal plate, tinted by hand
class Tintype(Look):
    paper, ink, red, blue, gold = '#d9c49c', '#2a1b12', '#94261b', '#2c4d7c', '#8d6424'
    head, block, plain = 'Playfair', 'Bevan', 'Elite'
    burnt, wear, shadow, folds, torn = .5, .7, .6, 0, .8

    def tone(self, g):
        """Grey to brown silver."""
        at = np.array((0, .25, .5, .75, 1)); c = np.array([hexed(v) for v in ('140c08', '46301f', '8d6b4a', 'cfb48a', 'f3e6c8')]); return np.stack([np.interp(g, at, c[:, i]) for i in range(3)], -1).astype(np.float32)

    def plate_(self, S, gain=1.0):
        im = np.asarray(Image.open(os.path.join(OUT, S.name + '.png')).convert('RGBA'), np.float32) / 255; b = np.dstack([grown(im[..., i], S.W, S.H) for i in range(3)]); g = b @ np.array((.10, .38, .52), np.float32); wide = nd.gaussian_filter(g, 70 * S.u); g = g + (g - wide) * .35 + (g - nd.gaussian_filter(g, 3 * S.u)) * .5; return b, g

    def world(self, S):
        u = S.u; b, g = self.plate_(S); g = np.where(S.sky, g * .72 + .30 + .05 * S.noise(500, 3, 3), g); lo, hi = np.percentile(g, 1.5), np.percentile(g, 98.5); g = smooth(g, lo - .05, hi + .06) * .92 + .03
        g = np.where(S.sky, g, g + S.far * .10); r = np.hypot((S.xx / S.W - .5) * 1.12, (S.yy / S.H - .5) * .95); keep = nd.gaussian_filter(S.people.astype(np.float32), 26 * u).clip(0, .5) * 2
        for sig, a, e in ((2.2, .30, .42), (5.5, .42, .62)): g = g + (nd.gaussian_filter(g, sig * u) - g) * smooth(r, a, e) * (1 - keep)
        img = self.tone(np.clip(g, 0, 1)); coat = S.is_('Dyed') & S.people; lum = np.clip(g, 0, 1)
        for who, c, k in ((S.red, 'c23a26', 1.75), (S.blue, '3b69a8', 1.35)): m = nd.gaussian_filter((who & coat).astype(np.float32), 1.6 * u); cl = np.clip(S.sun * .55 + S.open * .45, .12, 1); img = mix(img, np.clip(hexed(c) * (.30 + .95 * cl)[..., None], 0, 1), m * .80)
        skin = nd.gaussian_filter((S.is_('Skin') & S.people).astype(np.float32), 1.5 * u); img = mix(img, img * np.array((1.14, .94, .82), np.float32), skin * .6)
        if S.name == 'show':
            f, way = blast(S, u, 190, 9); x, y = S.spots['muzzle']; rr = np.hypot(S.xx - x - 30 * u, (S.yy - y) * 1.3) / u; puff = np.clip(np.exp(-(rr / 105) ** 2) * (1.05 + .65 * S.noise(60, 41, 4)), 0, 1); img = mix(img, hexed('f3e6c8'), puff * .85); img = mix(img, hexed('fffaf0'), nd.gaussian_filter(f, 3.5 * u)); img = mix(img, hexed('f3e6c8'), nd.gaussian_filter(way, 1.4 * u) * .85)
        return self.damage(img, S.W, S.H, u, r, 5)

    def damage(self, img, W, H, u, r, seed, much=1.0):
        rs = np.random.RandomState(seed); img = img * (1 - .72 * smooth(r, .38, .74))[..., None]; y, x = np.mgrid[0:H, 0:W].astype(np.float32); n = noise(W, H, 300 * u, seed, 5); edge = np.minimum(np.minimum(x, W - 1 - x), np.minimum(y, H - 1 - y)) / u + 16 * n
        img = mix(img, hexed('1a100a') * (1 + .3 * n[..., None]), step(17 - edge, 0, 3)); img = mix(img, hexed('a98a62'), np.exp(-((edge - 20) / 2.4) ** 2) * .55); im = Image.new('L', (W, H)); d = ImageDraw.Draw(im)
        for _ in range(int(70 * much)): a, b, l, t = rs.rand() * W, rs.rand() * H, rs.rand() ** 3 * 260 * u, rs.randn() * .35 + 1.5; d.line((a, b, a + l * np.cos(t), b + l * np.sin(t)), fill=int(60 + 150 * rs.rand()), width=max(1, int(rs.rand() * 1.6 * u)))
        for _ in range(int(420 * much)): a, b, q = rs.rand() * W, rs.rand() * H, (.5 + 2.4 * rs.rand() ** 6) * u; d.ellipse((a - q, b - q, a + q, b + q), fill=int(90 + 150 * rs.rand()))
        img = mix(img, hexed('e9d6b0'), np.asarray(im, np.float32) / 255 * .55); flow = np.exp(-((y / H - .10 - .06 * np.sin(x / W * 5 + seed)) / .012) ** 2) * .10 + np.exp(-((x / W - .93 - .02 * np.sin(y / H * 7)) / .010) ** 2) * .16; img = mix(img, hexed('e9d6b0'), flow)
        return np.clip(img + rs.randn(H, W, 1).astype(np.float32) * .016 + .012 * noise(W, H, 3 * u, seed + 4, 2)[..., None], 0, 1)

    def small(self, S):
        u = S.u
        if S.name in MOVES: T = sunny(S); base = np.where(S.is_('Dyed'), .92, np.clip(S.lum * 1.2 + .06, 0, 1)); g = np.clip(base * (.22 + .95 * T), 0, 1); img = self.tone(g); return mix(img, hexed('1a100a'), S.outline(.45) * .8), (~S.sky).astype(np.float32), False
        b, g = self.plate_(S); r = np.hypot((S.xx - S.spots['head'][0]) / S.W, (S.yy - S.H * .56) / S.H); back = .62 - .75 * r + .05 * S.noise(200, 6, 3); g = np.where(S.sky, back, smooth(g, .0, 1.15 * np.percentile(g[~S.sky], 96)) * .90 + .02); img = self.tone(np.clip(g, 0, 1)); cl = np.clip(S.sun * .5 + S.open * .5, .1, 1)
        m = nd.gaussian_filter(S.is_('Dyed').astype(np.float32), 1.0 * u); img = mix(img, np.clip(hexed('c23a26' if S.name == 'red' else '3b69a8') * (.25 + .9 * cl)[..., None], 0, 1), m * .78); y0 = max(0, np.where(~S.sky)[0].min() - .05 * S.H); return self.damage(img, S.W, S.H, u, r * 1.05, 9 + (S.name == 'red'), .12), np.ones((S.H, S.W), np.float32), False



# ================================================================ 4. cut out of old bills and pasted over one another
class Cutouts(Engraving):
    paper, ink, red, blue, gold = '#efe0ba', '#1e1613', '#c5301d', '#1f58a6', '#d99a26'
    head, block, plain = 'Slab', 'Holtwood', 'Bevan'
    burnt, wear, torn, shadow, turn = .12, .5, 1.5, .55, 1.9
    cards = {'Shoot': '#eebd55', 'Duck': '#a9c4a4', 'Kick': '#e6977a', 'Switch': '#c9bfd6'}
    LINES = ('WANTED', '$5,000 REWARD', 'DEAD OR ALIVE', 'TRAIN ROBBERY', 'LAST TRAIN', 'STAGE & MAIL', 'NOTICE', 'ARMED & DANGEROUS', 'THE EXPRESS', 'HOLD-UP', 'BY ORDER OF THE SHERIFF', 'GOLD', '1884')

    def print_(self, W, H, u, seed, size=120, turn=0, faces=('Rye', 'Slab', 'Holtwood', 'Sancreek', 'Ultra', 'Smokum')):
        """A wall's worth of type."""
        rs = np.random.RandomState(seed); D = int(np.hypot(W, H)) if turn else max(W, H); m = np.zeros((D if turn else H, D if turn else W), np.float32); y = -rs.rand() * size * u
        while y < m.shape[0]:
            h = size * u * (.35 + .9 * rs.rand() ** 1.5); x = -rs.rand() * 500 * u
            while x < m.shape[1]:
                t = self.type_(self.LINES[rs.randint(len(self.LINES))], faces[rs.randint(len(faces))], h); y0, x0 = max(0, int(-y)), max(0, int(-x)); q = t[y0:, x0:]; a, b = max(0, int(y)), max(0, int(x)); q = q[:m.shape[0] - a, :m.shape[1] - b]
                if q.size: m[a:a + q.shape[0], b:b + q.shape[1]] = q
                x += t.shape[1] + h * .7
            y += h * 1.28
        if turn: q = Image.fromarray(m).rotate(turn, Image.BICUBIC); a, b = (D - H) // 2, (D - W) // 2; m = np.asarray(q)[a:a + H, b:b + W]
        return m

    def type_(self, text, face, h):
        k = ('type', text, face, int(h))
        if k not in self.kept: f = font(face, max(8, int(h * 1.35))); b = f.getbbox(text, anchor='ls'); im = Image.new('L', (max(1, b[2] - b[0]), max(1, -b[1]))); ImageDraw.Draw(im).text((-b[0], im.height), text, font=f, fill=255, anchor='ls'); self.kept[k] = np.asarray(im, np.float32) / 255
        return self.kept[k]

    def world(self, S):
        u = S.u; W, H = S.W, S.H; T = sunny(S); shade = mix(np.ones((H, W, 3), np.float32) * np.array((.50, .40, .46), np.float32), np.ones(3, np.float32), step(T + .03 * S.noise(30, 3, 3), .33, .37)) * (1 - .14 * step(.62 - T, 0, .03))[..., None]; K, dark = self.lines(S, 6.0)
        def stuff(colour, seed, ink, strength, size, turn=0): p = paper(W, H, colour, u, seed, .45, 0); return mix(p, p * hexed(ink), self.print_(W, H, u, seed, size, turn) * strength * worn(W, H, u, seed, .8))
        img = stuff('#ecd9ac', 3, '#b9824e', .36, 250, 0); img = mix(img, img * np.array((.62, .80, .82), np.float32), smooth(1 - S.yy / (H * .5), 0, 1) * .75); fibre = np.array((.97, .94, .86), np.float32)
        def paste(m, look, rim=5.0, torn=1.0, lift=8, dark_=.55, core=1.6):
            """m: what shows of it. Its paper reaches a little further, and it throws a shadow on what is there already."""
            nonlocal img
            if not m.any(): return
            ys, xs = np.where(m); k = int(44 * u); q = (slice(max(0, ys.min() - k), ys.max() + k), slice(max(0, xs.min() - k), xs.max() + k)); m, look = m[q], look[q]; h, w = m.shape; seed = len(ys) % 97  # only as much of the picture as it takes up
            thick = nd.binary_opening(m, iterations=max(1, int(core * u))); far = nd.distance_transform_edt(~thick).astype(np.float32) / u; n = (noise(w, h, 16 * u, seed) * 1.6 + noise(w, h, 60 * u, seed + 100, 3) * 2.4) * torn; a = np.clip((rim + n - far) * u * .8 + .5, 0, 1) * (rim > 0); a = np.maximum(a, thick); thin = m & ~thick
            sh = nd.shift(nd.gaussian_filter(np.maximum(a, thin * .8), lift * .6 * u), (lift * u, lift * .7 * u), order=0, mode='nearest') * dark_; under = img[q] * (1 - sh * (1 - a))[..., None]; under = mix(under, fibre * (.93 + .05 * noise(w, h, 5 * u, 8, 2))[..., None], a); img[q] = mix(under, look, np.maximum(np.clip((.3 - far) * u + .5, 0, 1), thin))
        ids = [i for i in np.unique(S.id) if 10 <= i < 30]; order = sorted(ids, key=lambda i: -np.median(S.z[S.id == i])); tints = ('#d98a52', '#c96a44', '#e0a35c', '#b9563f')
        strata = 1 - .16 * step(np.sin(S.where[..., 2] * .32 + .8 * S.noise(200, 5, 2)), .1, .3)
        for k, i in enumerate(order): c = tints[k % 4]; paste(S.id == i, stuff(c, 60 + k, '#7a2f22', .42, 150, 90 if k % 2 else 0) * shade * strata[..., None], 6, 1.3, 9)
        ground = np.isin(S.id, (1, 2)); near = step(S.noise(260, 12, 3) * .10 + (S.yy / H), .0, 1)
        base = stuff('#e9b878', 71, '#a8643a', .20, 190, 0); paste(ground, base * mix(shade, np.ones(3, np.float32), .74), 7, 1.6, 9)
        for q, c, sd in ((.60, '#dfa062', 72), (.80, '#d08a50', 73)):  # the sand comes in torn strips
            m = ground & (S.yy / H + .030 * S.noise(420, sd, 3) > q)
            if m.any() and S.name == 'plan': paste(m, stuff(c, sd, '#9a5230', .20, 230, 0) * mix(shade, np.ones(3, np.float32), .74), 6, 1.5, 7, .4)
        things = [i for i in np.unique(S.id) if 30 <= i < 60]
        for i in sorted(things, key=lambda i: -np.median(S.z[S.id == i])):
            m = S.id == i; pole = i >= 50; leaf = np.median(S.kind[m]) == KIND['Leaf']; c = '#6b4632' if pole else '#7fa07a' if leaf else '#cf7d4e'; look = paper(W, H, c, u, 80 + i, 1, 0) * shade; paste(m, mix(look, hexed(self.ink), K * .8), 3.2 if np.median(S.z[m]) < 60 else 1.8, .6, 6, core=3.4 if pole and np.median(S.z[m]) < 30 else 1.6)
        if (S.id == 80).any(): look = paper(W, H, '#f3ead2', u, 91, .5, 0); paste(S.id == 80, mix(look, hexed(self.ink), K * .75), 5, 1.4, 9)
        cars = S.ids(60, 80); up = np.abs(S.n[..., 2]) > .5; wood = cars & S.is_('Wood') & (S.where[..., 2] > -.6); rest = cars & ~wood; board = np.floor(S.where[..., 0] / .305 + 50) + 9 * np.floor(S.where[..., 1] / 2.9 + 40)
        body = np.where((S.alb[..., 0] > S.alb[..., 1] * 1.5)[..., None], paper(W, H, '#b9452f', u, 93, 1, 0), paper(W, H, '#4c5a58', u, 94, 1, 0)); t = self.print_(W, H, u, 95, 130, 0); paste(cars, mix(mix(body, body * .55, t * .5) * shade, hexed(self.ink), K * .55), 5, .7, 11, .6)
        planks = np.array([hexed(c) for c in ('#e9d3a0', '#dcb877', '#e6c48c', '#cfa468', '#f0e0b6')])[(board.astype(int) * 7919 % 5)]; t = self.print_(W, H, u, 97, 84, 0); grain = paper(W, H, '#ffffff', u, 98, 1.4, 0); look = mix(planks * grain, planks * grain * hexed('#8a4a30'), t * .42) * mix(shade, np.ones(3, np.float32), .15); paste(wood, mix(look, hexed(self.ink), np.maximum(S.outline(.6) * .85, K * .28)), 2.5, .4, 5, .4)
        if S.name == 'show':
            f, way = blast(S, u, 250, 13); f2, _ = blast(S, u, 140, 11, 5); paste(f > .5, paper(W, H, '#f0b52e', u, 101, .6, 0), 4, .8, 9); paste(f2 > .5, paper(W, H, '#f6ead0', u, 102, .6, 0), 0, 0, 4)
            w = S.stroke(way > .5, 5) > .5; paste(w, paper(W, H, '#c5301d', u, 103, .6, 0), 2.4, .4, 6)
        for who, c in ((S.blue, self.blue), (S.red, self.red)) if S.name == 'plan' else ((S.red, self.red), (S.blue, self.blue)):
            look = paper(W, H, '#f1e4c4', u, 104, .8, 0); coat = nd.gaussian_filter((np.roll(who & S.is_('Dyed'), (int(2 * u), int(-2 * u)), (0, 1))).astype(np.float32), .6 * u); look = mix(look, look * hexed(c) * 1.15, coat * .92); look = mix(look, look * np.array((.80, .56, .36), np.float32), (S.is_('Leather', 'Wood') & who) * .8); paste(who, mix(look, hexed(self.ink), K * .95), 8.5 if S.name == 'show' else 7.5, .35, 13, .62)
        return img



LOOKS = dict(engraving=Engraving, showbill=Showbill, tintype=Tintype, cutouts=Cutouts)

if __name__ == '__main__':
    name, moment = sys.argv[1:3]; im = done(LOOKS[name]().picture(moment)); f = os.path.join(OUT, f'{name}-{moment}.png'); im.save(f); print(f, im.size)
