"""What scene.py found, ready to draw with: masks, light, lines, lettering. film.py puts them on film."""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get('OUT', os.path.join(HERE, 'work'))
FONTS = os.environ.get('FONTS', os.path.join(OUT, 'fonts'))
step = lambda x, a, b: np.clip((x - a) / (b - a + 1e-9), 0, 1)
smooth = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(step(x, a, b))
grey = lambda c: c @ np.array([.3, .59, .11], np.float32)


def mix(a, b, t):
    """From a to b. A mask works on colours too."""
    t = np.asarray(t, np.float32); a, b = np.asarray(a, np.float32), np.asarray(b, np.float32)
    return a + (b - a) * (t[..., None] if t.ndim == 2 and (a.ndim == 3 or b.ndim == 3 or a.ndim == 1 and a.size == 3 or b.ndim == 1 and b.size == 3) else t)


SKY, YARD, WOODS, BAT = 0, 1, 3, 4
STONE, BLOCKS, EARTH, WOOD, HEDGE, IRON, PLANT = 7, 8, 9, 10, 11, 12, 13


class Shot:
    def __init__(self, name):
        d = np.load(os.path.join(OUT, name + '.npz')); f = lambda k: d[k].astype(np.float32)
        self.name = name; self.id = np.rint(d['id']).astype(np.int32); self.H, self.W = self.id.shape; self.u = self.H / 1080  # one pixel of a 1920 x 1080 picture
        self.sky = self.id == SKY; self.z = np.where(self.sky, 1e4, np.minimum(f('z'), 1e4)); self.n = f('n'); m = f('made')
        self.kind = np.where(self.sky, -1, np.rint(m[..., 0]).astype(np.int32)); self.part = np.where(self.sky, -1, np.rint(m[..., 1]).astype(np.int32)); self.fade = m[..., 2]
        p = f('pos'); self.pos = np.stack([-p[..., 0], p[..., 2], -p[..., 1]], -1)  # the game's axes: y is up
        self.up = self.n[..., 2]; a = np.clip(f('alb'), 0, 1); self.alb = np.where(a < .0031, a * 12.92, 1.055 * a ** (1 / 2.4) - .055)
        self.light = {k[2:-2]: np.maximum(self.big(f(k)), 0) for k in d.files if k.startswith('l_')}
        self.spot = {k[2:]: d[k] * [self.W, self.H, 1] for k in d.files if k.startswith('s_')}
        c = d['cam'][:3, :3]; self.nc = self.n @ c; self.fov = float(d['fov'][0])  # normals as the camera has them: right, up, towards it
        on = lambda *r: np.isin(self.id, r)
        self.monster = (self.id >= 29) & (self.id < 49); self.claws = (self.id >= 94) & (self.id < 100); self.beast = self.monster | self.claws
        self.man = (self.id >= 49) & (self.id < 60); self.torch = on(90); self.sleeve = on(91); self.held = on(92); self.trap = on(60); self.woods = on(WOODS); self.bat = on(BAT)
        y = self.id == YARD; k = self.kind; self.stone = y & np.isin(k, (STONE, BLOCKS)); self.earth = y & (k == EARTH); self.wood = y & (k == WOOD); self.iron = y & (k == IRON); self.leaf = y & np.isin(k, (PLANT, HEDGE))
        L = grey(self.alb); self.bone = self.beast & (L > .60); self.void = self.beast & (L < .16); self.flesh = self.beast & (self.alb[..., 0] - self.alb[..., 2] > .13) & ~self.bone
        self.red = (self.man | self.sleeve) & (self.alb[..., 0] - self.alb[..., 1] > .22) & (self.alb[..., 0] - self.alb[..., 2] > .24) & (np.abs(self.alb[..., 1] - self.alb[..., 2]) < .09) & on(53, 55, 56, 91)
        self.ground = self.earth | (self.stone & (self.pos[..., 1] < .06)); self.near = self.id >= 90
        if 'marks_id' in d.files:
            seen = (d['marks_id'] > 0) & (d['marks_z'] < self.z + .05); self.mark = np.where(seen, d['marks_made'][..., 2], 0).astype(np.float32)
        else: self.mark = np.zeros((self.H, self.W), np.float32)
        self.yy, self.xx = np.mgrid[0:self.H, 0:self.W].astype(np.float32)

    # ------------------------------------------------------------ texture
    def big(self, a, order=1): return np.asarray(Image.fromarray(a.astype(np.float32)).resize((self.W, self.H), Image.BICUBIC if order else Image.NEAREST))

    def noise(self, size, seed=0, rough=.55, octaves=4, tall=1):
        """Smooth noise, about -1 to 1; size in pixels of the finished picture, `tall` times as high as it's wide."""
        rs = np.random.RandomState(seed); s = 0
        for o in range(octaves):
            q = size * self.u / 2 ** o
            if q < 1.2: break
            s = s + self.big(rs.randn(int(self.H / q / tall) + 3, int(self.W / q) + 3)) * rough ** o
        return s * .6

    def blur(self, a, r):
        """r in pixels of the finished picture. Wide ones are done small."""
        r = r * self.u; k = max(1, int(r / 3)); a = np.asarray(a, np.float32)
        if a.ndim == 3: return np.stack([self.blur(a[..., i], r / self.u) for i in range(a.shape[-1])], -1)
        if k == 1: return nd.gaussian_filter(a, r)
        s = np.asarray(Image.fromarray(a).resize((self.W // k + 1, self.H // k + 1), Image.BOX)); return self.big(nd.gaussian_filter(s, r / k))

    def flat(self):
        """Every surface laid flat: metres across and along it."""
        n = np.abs(self.n); y = n[..., 2]; x, z = n[..., 0], n[..., 1]; p = self.pos
        level = (y > x) & (y > z); side = x > z
        return np.where(level, p[..., 0], np.where(side, p[..., 2], p[..., 0])), np.where(level, p[..., 2], p[..., 1])

    def masonry(self, course=.42):
        """Which stone of a wall this is, and how many metres to its edge."""
        u, v = self.flat(); r = np.floor(v / course); h = (r.astype(np.int64) * 7919 + 13) % 97 / 97; q = u / .84 + h; c = np.floor(q)
        e = np.minimum(np.minimum(v / course - r, r + 1 - v / course) * course, np.minimum(q - c, c + 1 - q) * .84); return ((r * 131 + c * 17).astype(np.int64) & 0xffff).astype(np.int32), e.astype(np.float32)

    # ------------------------------------------------------------ light
    def beam(self, a, b, spread, soft=.25):
        """The torch's light in the air, seen from the side: from a to b on the picture, `spread` wide for its length."""
        a, b = np.array(a, float), np.array(b, float); d = b - a; l = np.hypot(*d); d /= l; x, y = self.xx - a[0], self.yy - a[1]; s = x * d[0] + y * d[1]; t = np.abs(-x * d[1] + y * d[0])
        return (np.clip((s * spread + 4 * self.u - t) / (np.maximum(s, 1) * spread * soft + 2), 0, 1) * (s > 0)).astype(np.float32), (s / l).astype(np.float32)

    def seen(self, p, slack=.4):
        """Is this spot in the picture, with nothing in front of it?"""
        x, y, z = p; return bool(z > 0 and 0 <= x < self.W and 0 <= y < self.H and self.z[int(y), int(x)] > z - slack)

    def canvas(self): return Page(self)


class Page:
    """Something to letter and draw on, in pixels of a 1920 x 1080 picture; over() lays it on."""
    def __init__(self, shot): self.s, self.u = shot, shot.u; self.im = Image.new('L', (shot.W, shot.H)); self.d = ImageDraw.Draw(self.im)
    def font(self, name, size): return ImageFont.truetype(os.path.join(FONTS, name + '.ttf'), max(4, int(size * self.u)))
    def text(self, text, font, size, x, y, anchor='mm', turn=0, wide=0, track=0, squash=1, jump=0, fill=255, seed=1):
        """`jump`: how far letters hop and lean. `wide`: how much fatter."""
        f = self.font(font, size); rs = np.random.RandomState(seed); w = f.getlength(text) + track * self.u * (len(text) - 1); pad = int(size * self.u); q = Image.new('L', (int(w) + 2 * pad, 3 * pad)); d = ImageDraw.Draw(q); cx = pad
        for c in text:
            if jump:
                l = Image.new('L', (3 * pad, 3 * pad)); ImageDraw.Draw(l).text((1.5 * pad, 1.5 * pad), c, font=f, fill=fill, anchor='mm', stroke_width=int(wide * self.u)); g = f.getlength(c); l = l.rotate(jump * 60 * (rs.rand() - .5), Image.BICUBIC)
                q.paste(255, (int(cx + g / 2 - 1.5 * pad), int(jump * size * self.u * (rs.rand() - .5))), l); cx += g + track * self.u
            else: d.text((cx, 1.5 * pad), c, font=f, fill=fill, anchor='lm', stroke_width=int(wide * self.u)); cx += f.getlength(c) + track * self.u
        if squash != 1: q = q.resize((q.width, int(q.height * squash)), Image.BICUBIC)
        ox = {'l': pad, 'm': q.width / 2, 'r': q.width - pad}[anchor[0]] - q.width / 2
        if turn: q = q.rotate(turn, Image.BICUBIC, expand=True); r = np.radians(turn); ox, oy = ox * np.cos(r), -ox * np.sin(r)
        else: oy = 0
        self.im.paste(255, (int(x * self.u - q.width / 2 - ox), int(y * self.u - q.height / 2 - oy)), q); return self

    def poly(self, pts, fill=255): self.d.polygon([(x * self.u, y * self.u) for x, y in pts], fill=fill); return self
    def line(self, pts, w, fill=255): self.d.line([(x * self.u, y * self.u) for x, y in pts], fill=fill, width=max(1, int(w * self.u)), joint='curve'); return self
    def dot(self, x, y, r, fill=255): self.d.ellipse([(x - r) * self.u, (y - r) * self.u, (x + r) * self.u, (y + r) * self.u], fill=fill); return self
    def ring(self, x, y, r, w, a=0, b=360, fill=255): self.d.arc([(x - r) * self.u, (y - r) * self.u, (x + r) * self.u, (y + r) * self.u], a, b, fill=fill, width=max(1, int(w * self.u))); return self
    def box(self, x, y, w, h, fill=255, r=0): self.d.rounded_rectangle([x * self.u, y * self.u, (x + w) * self.u, (y + h) * self.u], r * self.u, fill=fill); return self
    def a(self): return np.asarray(self.im, np.float32) / 255


# ---------------------------------------------------------------- small shapes, as outlines round (0, 0)
def heart(x, y, r, turn=0):
    t = np.linspace(0, 2 * np.pi, 60); p = np.stack([16 * np.sin(t) ** 3, -(13 * np.cos(t) - 5 * np.cos(2 * t) - 2 * np.cos(3 * t) - np.cos(4 * t)) - 2], -1) / 16 * r; return placed(p, x, y, turn)


def placed(p, x, y, turn=0, size=1):
    a = np.radians(turn); c, s = np.cos(a), np.sin(a); p = np.asarray(p, float) * size; return [(x + q[0] * c - q[1] * s, y + q[0] * s + q[1] * c) for q in p]


def claw(x, y, h, turn=0):
    """One gash: pointed at both ends, bent a little."""
    t = np.linspace(-1, 1, 17); w = .15 * h * (1 - t ** 2) ** .8; bend = .10 * h * (1 - t ** 2); return placed(np.r_[np.stack([bend - w * .5, t * h / 2], -1), np.stack([bend + w * .5, t * h / 2], -1)[::-1]], x, y, turn)


def jaws(page, x, y, r):
    """A bear trap from above: two rows of teeth and a plate."""
    page.ring(x, y, r, r * .13)
    for i in range(14):
        a = 2 * np.pi * (i + .5) / 14; c, s = np.cos(a), np.sin(a); page.poly([(x + c * r * .95 - s * r * .13, y + s * r * .95 + c * r * .13), (x + c * r * .52, y + s * r * .52), (x + c * r * .95 + s * r * .13, y + s * r * .95 - c * r * .13)])
    page.dot(x, y, r * .2); page.box(x - r * 1.28, y - r * .06, r * 2.56, r * .12); return page


def drop(x, y, r):
    t = np.linspace(0, 2 * np.pi, 40); return placed(np.stack([r * .82 * np.sin(t) * np.sin(t / 2) ** 1.1, -r * np.cos(t)], -1), x, y, 0)


def splinters(x, y, r0, r1, n, seed=1, turn=0):
    """A jagged star."""
    rs = np.random.RandomState(seed); p = []
    for i in range(n * 2): a = np.pi * i / n + .25 * (rs.rand() - .5) / n * 6 + np.radians(turn); r = r0 * (.85 + .3 * rs.rand()) if i % 2 else r1 * (.7 + .6 * rs.rand()); p.append((x + r * np.cos(a), y + r * np.sin(a)))
    return p
