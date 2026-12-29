"""Until Sunrise as an old black and white horror film, through a projector.
python3 film.py prey|hunter|dawn|title|leader [frame]   one frame, to OUT/film-<name>.png
python3 film.py reel <name> <first frame> <how many> <of how many> <shot number>   a run of them, to OUT/reel/"""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd
from pen import *

LEFT = dict(prey='1:08', hunter='0:41'); NIGHT = dict(prey=52 / 120, hunter=79 / 120); HEARTS = 2; FPS = 18


# ---------------------------------------------------------------- what the camera saw
class Take:
    """One shot. What doesn't move is worked out once."""
    def __init__(self, name):
        s = self.s = Shot(name); self.name = name; u = s.u; day, hunt = name == 'dawn', name == 'hunter'; b = s.noise
        # Old film hardly sees red: a red coat is black, and so is flesh.
        lin = np.maximum(s.alb, 0) ** 2.2; tone = lin @ np.array([.10, .50, .40], np.float32); a, v = s.flat(); ppm = s.H / (2 * np.tan(s.fov / 2)) / np.clip(s.z, .3, 80) / u
        def rough(size, seed, n=4):
            """Dirt that lies on things: no finer than can be seen from here."""
            q = 0
            for o in range(n):
                f = 2 ** o / size; t = nd.gaussian_filter(np.random.RandomState(seed + o).randn(256, 256), .8, mode='wrap').astype(np.float32) * 1.9
                q = q + nd.map_coordinates(t, [(v * f) % 256, (a * f) % 256], order=1, mode='grid-wrap') * .6 ** o * smooth(ppm / f, 1.5, 5)
            return q
        dirt = rough(.9, 1) * .5; pits = rough(.10, 11, 3); who, e = s.masonry(); blocks = (s.kind == BLOCKS) & ~s.ground; joint = smooth(e, .006, np.clip(.004 * s.z, .02, .05)); each = 1 + .30 * ((who * 7919 % 97) / 97 - .5)
        tex = np.where(s.stone, 1 + .26 * dirt + .22 * pits, np.where(s.earth, 1 + .45 * dirt + .4 * pits, np.where(s.wood, 1 + .2 * dirt + .2 * pits, np.where(s.beast, 1 + .15 * pits, 1)))); tex = np.where(blocks, tex * each * (.35 + .65 * joint), tex); tone = tone * np.clip(tex, .15, 2)
        tone = np.where(s.ground & ~s.stone, tone * .75, tone); tone = np.where(s.beast & ~s.bone, tone * .6, tone); tone = np.where(s.bone, np.maximum(tone, .75), tone); tone = np.where(s.flesh, tone * .8, tone)
        if hunt: tone = np.where(s.man & ~s.red, np.maximum(tone * 2, .22), tone); tone = np.where(s.red, .85, tone)
        L = lambda k: s.light.get(k, 0 * s.z); open_ = np.clip(L('open'), 0, 1); self.still = tone * (open_ ** 1.5 * (.045 if not day else .10) + L('moon') * (.30 if not hunt else .36) + L('sun') * .95 + L('aura') * .42); self.torch = tone * L('torch') * np.where(s.monster, np.where(np.isin(s.id, (34, 35)), .20, .34), 1.15 if not hunt else 1.0); self.lamps = tone * L('lamps') * (.42 if not day else .2); self.fire = tone * L('fire') * .30
        # A light behind every villain.
        edge = np.clip(1 - np.abs(s.nc[..., 2]), 0, 1) ** 3 * np.clip(s.nc[..., 1] * .8 + .35, 0, 1); self.still = self.still + edge * s.monster * (.20 if not day else .55) + s.man * (.10 + .20 * s.red + .8 * edge) + edge * s.claws * .16 + edge * (s.torch | s.sleeve | s.held) * .10
        # The sky: a painted cloth with a lamp behind it.
        mx, my = s.spot['sun' if day else 'moon'][0][:2]; self.orb = mx, my; r = self.r = np.hypot(s.xx - mx, s.yy - my) / u; cl = b(520, 3, octaves=6, tall=.42); cl2 = b(260, 9, octaves=5, tall=.35)
        if day: sky = .13 + .34 * np.exp(-r / 330) + .22 * smooth(cl, -.2, .9) * (.4 + np.exp(-r / 600)) - .07 * smooth(cl2, 0, .8); disc = smooth(r, 80, 74) * 1.9
        else: wisps = smooth(cl, -.1, .75) * .8 + smooth(cl2, .1, .9) * .4; sky = .018 + wisps * (.05 + .30 * np.exp(-r / 330)) + .16 * np.exp(-r / 150); disc = smooth(r, 97, 92) * (1.25 - .35 * smooth(b(70, 12, octaves=4), -.05, .5) - .35 * smooth(cl2, .25, .8))
        self.still = np.where(s.sky, np.maximum(sky, disc), self.still); wood = (.020 + .030 * (s.alb[..., 0] > .7)) if not day else .07 + .05 * (s.alb[..., 0] > .7); self.still = np.where(s.woods, wood * (1 + .4 * b(40, 5, tall=2)), self.still); self.still = np.where(s.bat, .004, self.still)
        self.still = np.where(s.void, self.still * .35, self.still)
        # Fog, by the bucket: it lies along the ground, and thickens with distance.
        y = np.where(s.sky | s.woods, 4, s.pos[..., 1]); z = np.where(s.sky | s.woods, 60, s.z); self.deep = (1 - np.exp(-np.maximum(z - (3 if not hunt else 7), 0) / (34 if not day else 40))) * np.where(s.sky, 0, np.exp(-np.maximum(y, 0) / 9)) * np.where(s.woods, .7 if not hunt else .38, 1); low = np.exp(-np.maximum(y, 0) / .75) * smooth(z, 2.6, 9); self.low = np.where(s.near | s.sky | s.woods, 0, low); self.low = self.low * np.where(s.monster | s.man, .7, 1); self.mist = self.pad(190, 31), self.pad(90, 37)
        self.glow = .12 + .28 * np.exp(-r / 420) if not day else .22 + .50 * np.exp(-r / 420)
        if name == 'prey': (tx, ty, _), (hx, hy, _) = s.spot['torch'][0], s.spot['head'][0]; q, l = s.beam((tx, ty), (hx - 10 * u, hy + 70 * u), .42, .28); self.beam = q ** 1.1 / (.35 + 1.6 * l) * (s.z > 1.2) * np.where(s.monster, .35, 1) * .20
        elif hunt: x, y_, _ = s.spot['torch'][0]; self.beam = np.exp(-np.hypot(s.xx - x, s.yy - y_) / u / 90) * .20 * ~s.claws * (s.z > 4)
        else: self.beam = 0 * s.z
        k = np.zeros_like(s.z)
        for p in s.spot['lantern']:
            if s.seen(p, .8): d = np.hypot(s.xx - p[0], s.yy - p[1]) / u; k = k + .9 * np.exp(-(d * p[2] / 90) ** 2) + .24 * np.exp(-d * p[2] / 700)
        for p in s.spot['flame']:
            if s.seen(p): d = np.hypot(s.xx - p[0], (s.yy - p[1]) * .55) / u; k = k + 1.2 * np.exp(-(d * p[2] / 20) ** 2) + .10 * np.exp(-d * p[2] / 160)
        self.candles = k * ~(s.near | s.beast | s.man)
        m = s.mark; self.mark = m * (1.15 if hunt else .85) + s.blur(m, 10) * .5 + s.blur(m, 34) * .35
        self.eyes = np.zeros_like(s.z)
        for x, y_, _ in s.spot.get('eyes', []): d = np.hypot(s.xx - x, s.yy - y_) / u; d = np.hypot(s.xx - x, (s.yy - y_) * 1.5) / u; self.eyes += 2.4 * np.exp(-(d / 7.5) ** 2) + .14 * np.exp(-d / 15) + .45 * np.exp(-np.abs(s.yy - y_) / u / 1.3) * np.exp(-np.abs(s.xx - x) / u / 24)
        if day:
            cx, cy = s.spot['chest'][0][:2]; self.c = cx / u, cy / u; self.rays = self.spokes(mx, my) * np.exp(-r / 700)
        self.titles()

    def pad(self, size, seed): return self.s.noise(size, seed, octaves=5, tall=.45)

    def spokes(self, x, y):
        a = np.arctan2(self.s.yy - y, self.s.xx - x) / (2 * np.pi) + .5; q = np.random.RandomState(8).rand(90); q = nd.gaussian_filter1d(q, .7, mode='wrap'); return smooth(np.interp(a * 90 % 90, np.arange(91), np.r_[q, q[:1]]), .35, .75)

    # ------------------------------------------------------------ what the game says, scratched and painted on the film
    def titles(self):
        s = self.s; n = lambda: s.canvas(); ink, soft = np.zeros_like(s.z), np.zeros_like(s.z)
        def lay(m, k=1.0, shade=9):
            nonlocal ink, soft; m = np.asarray(m, np.float32); soft = np.maximum(soft, np.clip(s.blur(m, shade) * 3 + s.blur(m, 4) * 1.5, 0, 1)); ink = np.maximum(ink * (1 - m), m * k)
        def cut(m): nonlocal ink; ink = ink * (1 - np.asarray(m, np.float32))
        if self.name == 'dawn':
            lay(n().text('The End', 'Rocker', 250, 520, 470, turn=3, jump=.03).a(), 1.1, 14); lay(n().text('YOU LIVED UNTIL SUNRISE', 'Federant', 50, 520, 640, track=5).a(), 1.05, 10); self.soft = soft * .72
        else:
            hunt = self.name == 'hunter'; now = NIGHT[self.name]; X, Y = 960, 132; p = lambda t: arc(X, Y, 205, 62, t)
            for i in range(25): x, y = p(i / 24); lay(n().dot(x, y, 3.6 if i / 24 <= now else 2.0).a(), .95 if i / 24 <= now else .6)
            x, y = p(1); lay(n().poly(splinters(x, y, 12, 27, 12, 2)).a(), .95); x, y = p(now); hole = n().dot(x, y, 34).a(); cut(hole); lay(n().dot(x, y, 22).a() * (1 - n().dot(x + 11, y - 6, 18).a())); lay(n().text(LEFT[self.name], 'Federant', 58, X, 134, track=2).a())
            for i in range(3):
                x, y = 122 + i * 88, 958; h = n().poly(heart(x, y, 36, (-6, 4, -5)[i])).a()
                if i < HEARTS: lay(h)
                else: lay(np.clip(h - n().poly(heart(x, y, 31, -5)).a() + n().line([(x + 2, y - 26), (x - 9, y - 10), (x + 8, y + 3), (x - 5, y + 16), (x + 1, y + 36)], 4).a(), 0, 1), .7)
            for i in range(3):
                x, y = 1622 + i * 88, 958
                if hunt: lay(n().poly(claw(x, y, 84, 12)).a())
                else: k = 1 if i == 0 else .62; lay((jaws(n(), x, y, 33 if i == 0 else 25) if i != 1 else n().poly(drop(x, y, 27))).a(), k)
            lay(n().text('Pounce ready' if hunt else 'Bear trap', 'Federant', 36, 1710 if hunt else 1622, 1018 if hunt else 1016, wide=.6).a(), 1, 14)
            if hunt: lay(n().text('You hear a heartbeat', 'Rocker', 66, 960, 262, jump=.05).a(), 1.0, 12)
            else: self.shout = n().text('RUN!', 'Rocker', 270, 1435, 325, turn=6, squash=1.1, jump=.10, seed=2).a()
            self.soft = soft * .80
        self.ink = ink

    def flames(self, t):
        """Fire, climbing."""
        s, u = self.s, self.s.u; cx, cy = self.c; low, core = s.canvas(), s.canvas(); rs = np.random.RandomState(12)
        for i in range(30):  # every tongue grows, leans and lets go in its own time
            q, big, off, pace, side = rs.rand() * 2 - 1, .7 + .6 * rs.rand(), rs.rand(), 1.3 + 1.1 * rs.rand(), rs.rand() * 2 - 1; life = (t * pace + off) % 1; tall = (400 - 250 * abs(q)) * big * np.sin(np.pi * life ** .7) ** .6 + 30; x, y = cx + q * 128, cy + 304 - 90 * life * rs.rand(); k = np.linspace(0, 1, 22)
            mid = x + (side * 26 + 20 * np.sin(k * 5 - t * 11 + i)) * k ** 1.3; wide = tall * .080 * (1 - k) ** .85 * (.55 + 1.0 * np.sin(np.clip(k * 2.3, 0, np.pi)))
            for page, w, h in ((low, 1, 1), (core, .42, .70)): page.poly([(m - d * w, y - tall * h * j) for m, d, j in zip(mid, wide, k)] + [(m + d * w, y - tall * h * j) for m, d, j in zip(mid[::-1], wide[::-1], k[::-1])])
        up = int(t * 520 * u); wob = np.roll(self.lick[0], -up, 0) * 13 * u; m = nd.gaussian_filter(low.a(), (5 * u, 1.8 * u)) * .34 + nd.gaussian_filter(core.a(), (7 * u, 2.2 * u)) * .85
        m = m * (.30 + .95 * smooth(np.roll(self.lick[1], -int(up * 1.5), 0), -.25, .55))
        return nd.map_coordinates(m, [s.yy, s.xx + wob], order=1, mode='nearest') * ~s.near * (s.z > 3.5)

    def picture(self, t):
        """The light that reaches the film at second t; 1 is white."""
        s = self.s; u = s.u; day = self.name == 'dawn'; rs = np.random.RandomState(int(t * FPS) + 7); shake = 1 + .05 * np.sin(t * 23) + .06 * (rs.rand() - .5); R = self.still + self.torch * shake + self.lamps * (1 + .10 * np.sin(t * 9 + 1)) + self.fire * (1 + .3 * (rs.rand() - .5)) * day
        m = .5 + .5 * np.clip(np.roll(self.mist[0], int(t * 26 * u), 1) + .6 * np.roll(self.mist[1], int(-t * 40 * u), 1), -1, 1); fog = np.clip(self.deep * (.55 + .6 * m) + self.low * (.25 + .75 * m) * .8, 0, .93 if not day else .8); air = self.glow * (.75 + .5 * m) + .25 * np.clip(self.lamps / (self.lamps + .4), 0, 1); R = R * (1 - fog) + air * fog
        R = R + self.beam * (.7 + .6 * m) * shake + self.candles * (.9 + .2 * rs.rand()) + self.mark * (1 + .12 * np.sin(t * 5)) + (0 if day else self.eyes)
        if day:
            if not hasattr(self, 'lick'): self.lick = s.noise(70, 41, octaves=3, tall=1.4), s.noise(62, 43, octaves=3, tall=2.4)
            f = self.flames(t); front = np.where(s.monster, .05 + .8 * smooth(np.roll(self.lick[1], -int(t * 700 * u), 0), .30, .75), 1); R = R * np.where(s.monster, .22, 1); R = R * (1 - .5 * f * front) + 1.0 * f * front; R = R + self.rays * .26 * (.8 + .4 * m) * np.where(s.near, .1, np.where(s.monster, .35, 1)) + .16 * np.exp(-self.r / 200)
        k = 1 + .016 * t; return nd.affine_transform(R, (1 / k, 1 / k), offset=(s.H * .5 * (1 - 1 / k), s.W * .5 * (1 - 1 / k)), order=1, mode='nearest') if t > .3 else R  # the camera creeps closer


def arc(x, y, wide, high, t): return x + (t * 2 - 1) * wide, y - np.sin(t * np.pi) * high


# ---------------------------------------------------------------- the lens and the film
def small(s, a): return a if s.H == 1080 else np.asarray(Image.fromarray(a.astype(np.float32)).resize((1920, 1080), Image.BOX))


def soften(a, r):
    k = max(1, int(r / 3))
    if k == 1: return nd.gaussian_filter(a, r)
    q = np.asarray(Image.fromarray(a.astype(np.float32)).resize((a.shape[1] // k + 1, a.shape[0] // k + 1), Image.BOX)); return np.asarray(Image.fromarray(nd.gaussian_filter(q, r / k)).resize((a.shape[1], a.shape[0]), Image.BICUBIC))


YY, XX = np.mgrid[0:1080, 0:1920].astype(np.float32); PX, PY = XX / 960 - 1, YY / 540 - 1


def expose(R, gain=1.0):
    """An old lens: sharp in the middle, soft at the sides, and bright things glow. Then the film's curve."""
    R = np.maximum(R, 0) * gain; side = smooth(np.hypot(PX, PY * .8), .45, 1.25); R = soften(R, .9) * (1 - side) + soften(R, 2.6) * side; hot = np.clip(R - .55, 0, 1.2); R = R * .93 + soften(R, 9) * .07 + soften(hot, 16) * .38 + soften(hot, 70) * .34
    x = np.log2(R + .004); return smooth(x, -5.3, .75) ** 1.18


def speck(x, y, r, rs):
    a = np.linspace(0, 2 * np.pi, 18, endpoint=False); q = 1 + .30 * np.sin(a * 2 + rs.rand() * 6) + .22 * np.sin(a * 3 + rs.rand() * 6) + .10 * np.sin(a * 5 + rs.rand() * 6); return placed(np.stack([np.cos(a) * q * r, np.sin(a) * q * r * (.5 + .5 * rs.rand())], -1), x, y, rs.rand() * 180)


def printed(g, ink, soft): return mix(g * (1 - soft), np.clip(.94 * ink, 0, 1), np.clip(ink * 1.05, 0, 1))


def projector(g, frame, damage=1.0):
    """What a hundred years in a tin, and a lamp, do to a frame."""
    rs = np.random.RandomState(1000 + frame); old = np.random.RandomState(40 + frame // 9)
    # The film never sits quite still in the gate.
    dx, dy = 1.6 * np.sin(frame * .9) + rs.randn() * .8, rs.randn() * 1.5 + (7 if rs.rand() < .05 * damage else 0); g = nd.shift(g, (dy, dx), order=1, mode='nearest')
    # Silver: clumps, coarser than pixels, strongest in the greys.
    grain = np.asarray(Image.fromarray(rs.randn(772, 1372).astype(np.float32)).resize((1920, 1080), Image.BICUBIC)) * .75 + rs.randn(1080, 1920).astype(np.float32) * .35 + .5 * soften(rs.randn(1080, 1920).astype(np.float32), 2.2) * 5
    g = g + grain * (.020 + .075 * np.sqrt(np.clip(g * (1 - g), 0, 1)))
    blot = soften(rs.randn(1080, 1920).astype(np.float32), 90); g = g * (1 + .05 * blot / (blot.std() + 1e-6) * .6) * (1 + .055 * rs.randn())
    # Scratches run for a while, dirt lasts one frame.
    white, black = Page(Flat), Page(Flat)
    for i in range(int(4 * damage) + 1):
        x = old.rand() * 1920 + rs.randn() * 1.5; y0, y1 = (0, 1080) if old.rand() < .6 else sorted(old.rand(2) * 1080); (white if old.rand() < .7 else black).line([(x + 2.5 * np.sin(y / 210 + frame * .4 + i), y) for y in np.linspace(y0, y1, 24)], .8 + 1.1 * old.rand(), int(70 + 130 * old.rand()))
    for i in range(int(34 * damage)):
        x, y = rs.rand(2) * [1920, 1080]; r = .9 + 4.2 * rs.rand() ** 4; (white if rs.rand() < .62 else black).poly(speck(x, y, r, rs))
    for i in range(1 + (rs.rand() < .4)):
        x, y = rs.rand(2) * [1920, 1080]; q = np.linspace(0, 2 + 3 * rs.rand(), 20); black.line([(x + 30 * np.cos(p + i) + 9 * p, y + 24 * np.sin(p * 1.4)) for p in q], 1.4)
    if rs.rand() < .22 * damage:
        x, y = rs.rand(2) * [1920, 1080]; r = 14 + 26 * rs.rand(); (white if rs.rand() < .5 else black).poly(speck(x, y, r, rs), 140)
    g = mix(g, .97, soften(white.a(), .6) * .85); g = mix(g, .02, soften(black.a(), .6) * .9)
    # A hair has been stuck in the gate since the first reel.
    hair = Page(Flat).line([(1392 + 60 * np.sin(q * 2.2) + 46 * q, 1072 - 74 * np.sin(q * 1.5) + 2 * np.sin(frame + q)) for q in np.linspace(0, 2, 30)], 2.6).a(); g = g * (1 - .92 * soften(hair, .8))
    # The lamp: brightest in the middle. Black is only ever as dark as the room.
    lamp = 1.05 - .30 * smooth(np.hypot((PX - .02) * .86, (PY + .03) * .92), .30, 1.38); g = (.022 + .978 * np.clip(g, 0, 1.05)) * lamp
    # The gate's edge, out of focus, a little askew, and the glow it leaves on the wall.
    w, h = .976 + .004 * PY, .966; q = np.maximum((np.abs(PX + .002 * PY) - w + .035) / .035, 0); p = np.maximum((np.abs(PY - .003 * PX) - h + .062) / .062, 0); d = np.hypot(q, p); bump = np.interp(XX[0], np.linspace(0, 1920, 90), np.random.RandomState(5).rand(90)) * .10; gate = smooth(-(d + bump), -1.10, -.93)
    spill = soften(g * gate, 46) * .10; g = g * gate + spill * (1 - gate) + .008
    g = np.clip(g, 0, 1); return np.stack([g * 1.0, g * .992, g * .968], -1)  # white, as an old lamp has it


class Flat:
    """A plain 1920 x 1080 page."""
    H, W, u = 1080, 1920, 1.0


# ---------------------------------------------------------------- cards
def title(t):
    """What a round opens with."""
    f = Page(Flat); f.box(150, 96, 1620, 888); q = Page(Flat).box(158, 104, 1604, 872).a(); rim = f.a() - q; inner = Page(Flat).box(178, 124, 1564, 832).a() - Page(Flat).box(181, 127, 1558, 826).a(); k = Page(Flat)
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = 960 + sx * 782, 540 + sy * 416; k.poly([(x, y), (x - sx * 150, y), (x - sx * 96, y - sy * 22), (x - sx * 40, y - sy * 40), (x - sx * 22, y - sy * 96), (x, y - sy * 150)])
            for i in range(5): a = np.radians(12 + i * 16.5); k.poly([(x - sx * 26 * np.cos(a + .10), y - sy * 26 * np.sin(a + .10)), (x - sx * (215 - 22 * abs(i - 2)) * np.cos(a), y - sy * (215 - 22 * abs(i - 2)) * np.sin(a)), (x - sx * 26 * np.cos(a - .10), y - sy * 26 * np.sin(a - .10))])
    w = Page(Flat).text('Until Sunrise', 'Rocker', 212, 960, 400, squash=1.12, jump=.03); w.text('ONE OF YOU HUNTS. ONE OF YOU HIDES.', 'Federant', 47, 960, 598, track=4); w.text('You are  The Survivor', 'Rocker', 78, 960, 752); w.text('Stay alive until sunrise', 'Federant', 42, 960, 838, track=2)
    moon = Page(Flat).dot(960, 214, 44).a() * (1 - Page(Flat).dot(982, 202, 37).a()); m = np.maximum.reduce([rim, inner, k.a(), w.a(), moon]); g = .035 + .02 * soften(np.random.RandomState(2).randn(1080, 1920).astype(np.float32), 60) * 60; return expose(np.clip(g, .01, .08) + m * .85)


def leader(t):
    """The countdown, on the strip that comes before the film."""
    t *= 1.5; n = 3 - int(t); turn = t % 1; a = (np.arctan2(PX * 960, -PY * 540) / (2 * np.pi)) % 1; g = np.where(a < turn, .20, .42); r = np.hypot(PX * 960, PY * 540); f = Page(Flat); f.ring(960, 540, 400, 9).ring(960, 540, 352, 9); f.box(0, 537, 1920, 5).box(957, 0, 5, 1080); g = mix(g, .92, f.a()); h = np.abs((a - turn + .5) % 1 - .5) * 2 * np.pi * r < 3; g = np.where(h, .02, g)
    g = mix(g, .025, Page(Flat).text(str(max(n, 1)), 'Federant', 620, 960, 545).a()); return expose(g)


def frame_of(take, name, t, frame):
    if name == 'title': return projector(title(t), frame, 1.0)
    if name == 'leader': return projector(leader(t), frame, 2.0)
    s = take.s; g = expose(small(s, take.picture(t)), dict(prey=1.3, hunter=1.35, dawn=1.0)[name] * (2.6 if t == 0 else 1)); g = printed(g, small(s, take.ink), small(s, take.soft))
    if hasattr(take, 'shout'):  # letters that somebody drew on every frame by hand, so they never hold still
        k = frame // 2; rs = np.random.RandomState(k); m = small(s, take.shout); m = nd.shift(m, rs.randn(2) * 4, order=1); wob = soften(rs.randn(1080, 1920).astype(np.float32), 20) * 300; m = nd.map_coordinates(m, [YY + np.clip(wob, -5, 5), XX - np.clip(wob, -5, 5)], order=1, mode='nearest'); g = printed(g, m, np.clip(soften(m, 15) * 1.6, 0, .7))
    return projector(g, frame)


if __name__ == '__main__':
    save = lambda a, f, **k: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('uint8')).save(f, **k)
    if sys.argv[1] == 'reel':
        name = sys.argv[2]; first, count, shot = map(int, sys.argv[3:6]); take = Take(name) if name in ('prey', 'hunter', 'dawn') else None; os.makedirs(os.path.join(OUT, 'reel'), exist_ok=True)
        for i in range(first, first + count): save(frame_of(take, name, i / FPS, shot * 1000 + i), os.path.join(OUT, 'reel', f'{shot}-{i:04d}.png'))
    else:
        name = sys.argv[1]; i = int(sys.argv[2]) if len(sys.argv) > 2 else 4; save(frame_of(Take(name) if name in ('prey', 'hunter', 'dawn') else None, name, i / FPS, i), os.path.join(OUT, f'film-{name}.png'))
