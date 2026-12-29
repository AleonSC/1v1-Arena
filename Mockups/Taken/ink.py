"""Draws what scene.py found, in one of four styles: python3 ink.py fly|foot newsstand|album|twoinks|cover
The styles share all of this file; each is one function in styles.py."""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage as nd

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.environ.get('OUT', os.path.join(HERE, 'work'))
FONTS = os.environ.get('FONTS', os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Fonts'))
hexed = lambda h: np.array([int(h.lstrip('#')[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
step = lambda x, a, b: np.clip((x - a) / (b - a + 1e-9), 0, 1)
smooth = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(step(x, a, b))
mix = lambda a, b, t: a + (b - a) * (t[..., None] if np.ndim(t) == 2 and np.ndim(a + b) != 2 else t)

# What everything is made of, by kind and by the nearest of these colours.
WHAT = ['sky', 'grass', 'soil', 'tree', 'red', 'cream', 'tin', 'rust', 'wood', 'hay', 'dark', 'steel', 'hull', 'hullshade', 'suit', 'hide', 'skin', 'denim', 'shirt', 'cow', 'cowdark', 'truck', 'stone', 'alienglow', 'lamp', 'lens', 'eye', 'seat', 'corn', 'gunwood']
ID = {n: i for i, n in enumerate(WHAT)}
KIND = {0: (('dark', '1b1f22'), ('gunwood', '5d442d')), 1: (('steel', '848a8e'), ('dark', '2e3236'), ('steel', '484c52'), ('gunwood', '7c6a4b'), ('wood', '5f4a35')), 2: (('cream', 'd7d0be'), ('red', '8e342b'), ('red', '743028'), ('truck', '456c70'), ('truck', '2f5f86')),
        3: (('wood', '5c4e40'), ('wood', '988268')), 4: (('hay', 'c29f54'),), 5: (('denim', '566d8b'), ('red', '6f3531'), ('seat', '5b2f50')), 6: (('skin', 'c68c6a'), ('skin', 'b37c5d'), ('hide', '7f9d8c'), ('hide', '56786c')),
        7: (('cow', 'e5dfd1'), ('cowdark', '4b3e37')), 8: (('eye', '0d0e10'), ('steel', '2e3c42'), ('lamp', 'cdcebb')), 9: (('lens', '00ffff'), ('lamp', 'ffefc6'), ('alienglow', 'ff00ff'), ('lamp', 'ff4d69')), 10: (('stone', '818281'),),
        11: (('grass', '556b3d'), ('soil', '6d5f44'), ('soil', '766c49')), 12: (('tree', '3a472e'), ('tree', '505b32')), 13: (('rust', '6a6359'),), 14: (('tin', '7a8186'), ('rust', '6e5a4c')),
        15: (('hull', '8e9aa4'), ('hull', '707b85'), ('hullshade', '4b555f'), ('suit', '343a42'), ('suit', '2e343b')), 16: (('shirt', 'e7e7e7'),), 17: (('shirt', 'dbdbdb'),)}


class Shot:
    def __init__(self, name):
        d = np.load(os.path.join(OUT, name + '.npz')); f = lambda k: d[k].astype(np.float32)
        self.name = name; self.id = d['id'].astype(int); self.H, self.W = self.id.shape; self.u = self.H / 1080  # one pixel of a 1920 x 1080 picture
        self.sky = self.id == 0; self.z = np.where(self.sky, 1e4, np.minimum(f('z'), 1e4)); self.n = f('n'); self.uv = f('uv')
        made = f('made'); self.kind = np.where(self.sky, -1, np.rint(made[..., 0]).astype(int)); self.ao = made[..., 1]
        a = np.clip(f('alb'), 0, 1); self.alb = np.where(a < .0031, a * 12.92, 1.055 * a ** (1 / 2.4) - .055)
        what = np.zeros(self.id.shape, np.uint8)
        for k, cols in KIND.items():
            m = self.kind == k
            if m.any():
                p = self.alb[m]; far = np.stack([((p - hexed(c)) ** 2).sum(-1) for _, c in cols], -1).argmin(-1); what[m] = np.array([ID[n] for n, _ in cols], np.uint8)[far]
        if name == 'foot': what[(what == ID['gunwood']) & (self.z > 1.5)] = ID['wood']
        self.alien = np.isin(what, [ID['hide'], ID['suit'], ID['eye'], ID['alienglow']])
        hide = self.kind == 7; what[hide & (made[..., 2] < .505) & (what == ID['cow'])] = ID['cowdark']
        soft = nd.gaussian_filter(np.where(self.kind == 11, self.alb[..., 0] - self.alb[..., 1], 0), 16 * self.u) / (nd.gaussian_filter((self.kind == 11).astype(np.float32), 16 * self.u) + 1e-3)
        what[(self.kind == 11)] = np.where(soft[self.kind == 11] > -.018, ID['soil'], ID['grass'])
        self.what = what
        check = self.kind == 17; self.check = check & (((self.uv[..., 0] % .052) < .026) ^ ((self.uv[..., 1] % .052) < .026))
        self.light = {k[2:-2]: np.maximum(self.big(f(k)), 0) for k in d.files if k.startswith('l_')}
        self.spots = d['spots'] * [self.W, self.H]; self.cam = d['cam']; self.fov = float(d['fov'][0])
        self.dome = (d['dome_id'] > 0) & (f('dome_z') < self.z); self.dome_n = f('dome_n')
        self.beam = (d['beam_id'] > 0) & (f('beam_z') < self.z) if 'beam_id' in d.files else np.zeros_like(self.sky)
        self.yy, self.xx = np.mgrid[0:self.H, 0:self.W].astype(np.float32)
        c = self.cam[:3, :3]; self.nc = self.n @ c  # normals as the camera has them: right, up, towards it
        self.dome_nc = self.dome_n @ c
        t = np.tan(self.fov / 2); v = np.stack([(self.xx / self.W * 2 - 1) * t * self.W / self.H, (1 - self.yy / self.H * 2) * t, -np.ones_like(self.xx)], -1); v /= np.linalg.norm(v, axis=-1, keepdims=True); self.way = v @ c.T
        self.rs = np.random.RandomState(5)

    def big(self, a, order=1): return np.asarray(Image.fromarray(a.astype(np.float32)).resize((self.W, self.H), Image.BICUBIC if order else Image.NEAREST))
    def mask(self, *names): return np.isin(self.what, [ID[n] for n in names])

    def noise(self, size, seed=0, rough=.55, octaves=4):
        """Smooth noise, about -1 to 1; size in pixels of the finished picture."""
        rs = np.random.RandomState(seed); s = 0
        for o in range(octaves):
            q = size * self.u / 2 ** o
            if q < 1.5: break
            s = s + self.big(rs.randn(int(self.H / q) + 3, int(self.W / q) + 3)) * rough ** o
        return s * .6

    # ------------------------------------------------------------ lines
    def seams(self, crease=.80, depth=.05):
        """Where a line belongs: outlines (between things, or where one thing is well in front), creases, and changes of colour."""
        H, W = self.H, self.W; a, b, c = (np.zeros((H, W), bool) for _ in range(3))
        z = self.z; what = np.where(np.isin(self.what, [ID['grass'], ID['soil']]), 1, self.what)
        for ax in (0, 1):
            lo = [slice(None)] * 2; hi = [slice(None)] * 2; lo[ax], hi[ax] = slice(0, -1), slice(1, None); lo, hi = tuple(lo), tuple(hi)
            zz = np.minimum(z[lo], z[hi]); jump = np.abs(z[lo] - z[hi]) > depth * zz + .02; flat = np.abs((self.n[lo] * self.n[hi]).sum(-1)) > .97
            ends = (self.id[lo] != self.id[hi]) & (np.abs(z[lo] - z[hi]) > .012 * zz) | jump
            ends &= ~(np.isin(what[lo], [1]) & np.isin(what[hi], [1]))
            a[hi] |= ends; b[hi] |= ((self.n[lo] * self.n[hi]).sum(-1) < crease) & ~ends & (zz < 900) & (what[lo] != 1); c[hi] |= (what[lo] != what[hi]) & ~ends & ~jump
        for m in (a, b, c): m &= ~nd.binary_dilation(self.mask('corn'), iterations=1)
        return a, b, c

    def thin(self, m, size=9, most=.22):
        """How much of a line to keep where there are too many of them."""
        return np.clip(most / (nd.uniform_filter(m.astype(np.float32), int(size * self.u)) + 1e-4), 0, 1)

    def stroke(self, m, wide, soft=.6):
        """A line along m, as wide as `wide` says (in pixels of the finished picture)."""
        if not m.any(): return np.zeros(m.shape, np.float32)
        far = nd.distance_transform_edt(~m).astype(np.float32); return np.clip((wide * self.u / 2 - far) / (soft * self.u) + .5, 0, 1)

    def hatch(self, angle, gap, dark, wob=1.2, seed=3):
        """Parallel pen strokes that get wider with `dark` (0 to 1)."""
        a = np.radians(angle); p = (self.xx * np.sin(a) + self.yy * np.cos(a)) / self.u + wob * self.noise(55, seed, octaves=2); t = np.abs((p / gap) % 1 - .5) * 2
        return np.clip((np.clip(dark, 0, 1) - (1 - t)) * gap * self.u * .9 + .5, 0, 1) * (dark > .02)

    def dots(self, angle, gap, tint):
        """A printed screen: round dots that grow with the tint and close up at 1."""
        a = np.radians(angle); u = (self.xx * np.cos(a) + self.yy * np.sin(a)) / (gap * self.u); v = (-self.xx * np.sin(a) + self.yy * np.cos(a)) / (gap * self.u)
        w = .5 + .25 * (np.cos(2 * np.pi * u) + np.cos(2 * np.pi * v)); return np.clip((np.clip(tint, 0, 1) * 1.02 - (1 - w)) * gap * self.u * .75 + .5, 0, 1) * (tint > .02)

    def moon(self, x, y, r):
        d = np.hypot(self.xx - x * self.W, self.yy - y * self.H) / (r * self.H); return np.clip((1 - d) * r * self.H + .5, 0, 1) * self.sky, d

    def stars(self, n, small=.7, large=2.2, seed=4, low=1.0):
        """Round stars: a few large, many small."""
        rs = np.random.RandomState(seed); im = Image.new('L', (self.W, self.H)); d = ImageDraw.Draw(im)
        for _ in range(n):
            x, y = rs.rand() * self.W, rs.rand() * self.H * low; r = (small + (large - small) * rs.rand() ** 5) * self.u; d.ellipse((x - r, y - r, x + r, y + r), fill=255)
        return np.asarray(im, np.float32) / 255 * self.sky

    def wobble(self, img, amount, size=130, seed=8):
        """A hand draws it, not a ruler."""
        dy, dx = self.noise(size, seed, octaves=3) * amount * self.u, self.noise(size, seed + 1, octaves=3) * amount * self.u
        return np.stack([nd.map_coordinates(img[..., c], [self.yy + dy, self.xx + dx], order=1, mode='nearest') for c in range(img.shape[-1])], -1) if img.ndim == 3 else nd.map_coordinates(img, [self.yy + dy, self.xx + dx], order=1, mode='nearest')

    def done(self, img):
        k = self.H // 1080 if self.H >= 2160 else 1
        im = Image.fromarray((np.clip(img, 0, 1) * 255 + .5).astype('uint8'))
        return im if k == 1 else im.resize((self.W // k, self.H // k), Image.BOX)


# ---------------------------------------------------------------- lettering
class Page:
    """Everything on top of the picture, drawn at the picture's own size. Places and sizes are given for 1920 x 1080."""
    def __init__(self, shot): self.u = shot.u; self.im = Image.new('RGBA', (shot.W, shot.H)); self.size = (shot.W, shot.H)

    def font(self, name, size): return ImageFont.truetype(os.path.join(FONTS, name + '.ttf'), max(4, int(size * self.u)))

    def put(self, layer, at, turn=0):
        """layer: an image whose middle goes to `at`."""
        if turn: layer = layer.rotate(turn, Image.BICUBIC, expand=True)
        self.im.alpha_composite(layer, (max(0, int(at[0] * self.u - layer.width / 2)), max(0, int(at[1] * self.u - layer.height / 2)))) if at[0] * self.u >= layer.width / 2 and at[1] * self.u >= layer.height / 2 else self._over(layer, at)

    def _over(self, layer, at):
        full = Image.new('RGBA', self.size); full.paste(layer, (int(at[0] * self.u - layer.width / 2), int(at[1] * self.u - layer.height / 2))); self.im.alpha_composite(full)

    def words(self, text, font, size, at, fill, line=None, wide=0, anchor='mm', turn=0, gap=1.12, slant=0, track=0, drop=None):
        """Plain lettering, one or more lines. drop: (dx, dy, colour) of a hard shadow."""
        f = self.font(font, size); rows = text.split('\n'); w = max(sum(f.getlength(c) + track * self.u for c in r) if track else f.getlength(r) for r in rows); pad = int((wide + size * .6) * self.u + (max(abs(drop[0]), abs(drop[1])) * self.u if drop else 0)); h = size * gap * self.u * len(rows)
        im = Image.new('RGBA', (int(w + 2 * pad), int(h + 2 * pad))); d = ImageDraw.Draw(im)
        def go(dx, dy, col, thick):
            for i, r in enumerate(rows):
                y = pad + size * gap * self.u * (i + .5) + dy; rw = sum(f.getlength(c) + track * self.u for c in r) if track else f.getlength(r); x = pad + dx + ((w - rw) / 2 if anchor[0] == 'm' else w - rw if anchor[0] == 'r' else 0)
                if track:
                    for c in r: d.text((x, y), c, font=f, fill=col, anchor='lm', stroke_width=int(thick * self.u), stroke_fill=col); x += f.getlength(c) + track * self.u
                else: d.text((x, y), r, font=f, fill=col, anchor='lm', stroke_width=int(thick * self.u), stroke_fill=col)
        if drop: go(drop[0] * self.u, drop[1] * self.u, drop[2], wide)
        if wide: go(0, 0, line, wide)
        go(0, 0, fill, 0)
        if slant: im = im.transform(im.size, Image.AFFINE, (1, slant, -slant * im.height / 2, 0, 1, 0), Image.BICUBIC)
        q = im.width / self.u / 2 - pad / self.u; x = at[0] + (q if anchor[0] == 'l' else -q if anchor[0] == 'r' else 0); self.put(im, (x, at[1]), turn); return w / self.u, h / self.u

    def measure(self, text, font, size, gap=1.12):
        f = self.font(font, size); rows = text.split('\n'); return max(f.getlength(r) for r in rows) / self.u, size * gap * len(rows)

    def box(self, text, font, size, at, paper, ink, edge=3, pad=(16, 9), corner='lt', drop=None, gap=1.08, turn=0, line=None, rough=0):
        """A caption: a box as big as its words."""
        w, h = self.measure(text, font, size, gap); w += 2 * pad[0]; h += 2 * pad[1]; x = at[0] + (w / 2 if corner[0] == 'l' else -w / 2 if corner[0] == 'r' else 0); y = at[1] + (h / 2 if corner[1] == 't' else -h / 2 if corner[1] == 'b' else 0)
        self.panel((x, y), (w, h), paper, line or ink, edge, drop, turn, rough); self.words(text, font, size, (x, y), ink, gap=gap, turn=turn); return x, y, w, h

    def panel(self, at, size, paper, line, edge=3, drop=None, turn=0, rough=0, cut=0):
        u = self.u; m = int(30 * u); w, h = size[0] * u, size[1] * u; im = Image.new('RGBA', (int(w + 2 * m), int(h + 2 * m))); d = ImageDraw.Draw(im); rs = np.random.RandomState(int(at[0]) % 97)
        j = lambda: (rs.rand() - .5) * 2 * rough * u; c = cut * u
        pts = [(m + j(), m + c + j()), (m + c + j(), m + j()), (m + w + j(), m + j()), (m + w + j(), m + h - c + j()), (m + w - c + j(), m + h + j()), (m + j(), m + h + j())] if cut else [(m + j(), m + j()), (m + w + j(), m + j()), (m + w + j(), m + h + j()), (m + j(), m + h + j())]
        if drop: d.polygon([(x + drop[0] * u, y + drop[1] * u) for x, y in pts], fill=drop[2])
        if edge: d.polygon(pts, fill=line); d.line(pts + pts[:2], fill=line, width=int(edge * 2 * u), joint='curve')
        if paper: d.polygon(pts, fill=paper)
        self.put(im, at, turn)

    def sound(self, text, font, size, at, fill, line, wide=6, turn=0, grow=0, arc=0, drop=None, second=None, tight=.93, jump=0, squash=1):
        """A sound effect: letters that grow (grow: how much from first to last), bend (arc, in pixels) and jump about."""
        u = self.u; rs = np.random.RandomState(len(text)); n = len(text); xs, x = [], 0; spec = []
        for i, c in enumerate(text):
            s = size * (1 + grow * (i / max(1, n - 1) - .5)); f = self.font(font, s); w = f.getlength(c) * tight; spec.append((c, f, s, x + w / 2)); x += w
        m = int((size * 1.1 + abs(arc)) * u); im = Image.new('RGBA', (int(x + 2 * m), int(size * 1.6 * u + 2 * m))); mid = im.height / 2
        def layer(dx, dy, col, thick):
            for i, (c, f, s, cx) in enumerate(spec):
                t = (i / max(1, n - 1)) * 2 - 1; r = np.random.RandomState(i * 7 + n); y = mid - arc * u * (1 - t * t) + (r.rand() - .5) * jump * u; a = -t * arc * .25 + (r.rand() - .5) * jump * .5
                k = int(s * 1.5 * u); q = Image.new('RGBA', (2 * k, 2 * k)); ImageDraw.Draw(q).text((k, k), c, font=f, fill=col, anchor='mm', stroke_width=int(thick * u), stroke_fill=col); q = q.rotate(a, Image.BICUBIC); im.alpha_composite(q, (max(0, int(m + cx - k + dx * u)), max(0, int(y - k + dy * u))))
        if drop: layer(drop[0], drop[1], drop[2], wide)
        if second: layer(0, 0, second[0], wide + second[1])
        layer(0, 0, line, wide); layer(0, 0, fill, 0)
        if squash != 1: im = im.resize((im.width, int(im.height * squash)), Image.BICUBIC)
        self.put(im, at, turn)

    def burst(self, at, r, points, fill, line, edge=4, deep=.62, turn=0, flat=.7, seed=1):
        u = self.u; m = int((r * 1.35 + 20) * u); rs = np.random.RandomState(seed); im = Image.new('RGBA', (2 * m, 2 * m)); d = ImageDraw.Draw(im); pts = []
        for i in range(points * 2):
            a = np.pi * (i + (rs.rand() - .5) * .35) / points; q = r * u * (1 + .22 * (rs.rand() - .3) if i % 2 == 0 else deep); pts.append((m + q * np.cos(a), m + q * np.sin(a) * flat))
        d.polygon(pts, fill=fill); d.line(pts + pts[:2], fill=line, width=int(edge * u), joint='curve'); self.put(im, at, turn)

    def tail(self, pts, fill, line, edge=3):
        d = ImageDraw.Draw(self.im); q = [(x * self.u, y * self.u) for x, y in pts]; d.polygon(q, fill=fill); d.line(q + q[:2], fill=line, width=int(edge * self.u), joint='curve')

    def balloon(self, text, font, size, at, to, paper, ink, edge=3, pad=(26, 20), root=26):
        """A speech balloon with its tail towards `to`."""
        w, h = self.measure(text, font, size, 1.05); rx, ry = w / 2 + pad[0] + 10, h / 2 + pad[1] + 6; u = self.u; full = Image.new('RGBA', self.size); d = ImageDraw.Draw(full); v = np.array([to[0] - at[0], to[1] - at[1]], float); v /= np.linalg.norm(v); s = np.array([-v[1], v[0]]) * root / 2; c = np.array(at) + v * min(rx, ry) * .6
        tri = [tuple((c + s) * u), tuple(np.array(to) * u), tuple((c - s) * u)]
        for e, col in ((edge, ink), (0, paper)):
            d.line(tri, fill=col, width=int(max(1, 2 * e * u)), joint='curve') if e else None; d.polygon(tri, fill=col); d.ellipse(((at[0] - rx - e) * u, (at[1] - ry - e) * u, (at[0] + rx + e) * u, (at[1] + ry + e) * u), fill=col)
        self.im.alpha_composite(full); self.words(text, font, size, at, ink, gap=1.05)

    def bar(self, at, size, full, paper, ink, fill, edge=3, cells=0):
        """How much is left, as a bar from its left end."""
        u = self.u; d = ImageDraw.Draw(self.im); x, y, w, h = at[0] * u, at[1] * u, size[0] * u, size[1] * u; e = edge * u
        d.rectangle((x - e, y - e, x + w + e, y + h + e), fill=ink); d.rectangle((x, y, x + w, y + h), fill=paper)
        if cells:
            q = w / cells
            for i in range(int(round(cells * full))): d.rectangle((x + i * q + e * .6, y + e * .6, x + (i + 1) * q - e * .6, y + h - e * .6), fill=fill)
        else: d.rectangle((x, y, x + w * full, y + h), fill=fill)

    def arrays(self):
        a = np.asarray(self.im, np.float32) / 255; return a[..., :3], a[..., 3]


if __name__ == '__main__':
    import styles
    shot = Shot(sys.argv[1]); im = getattr(styles, sys.argv[2])(shot); f = os.path.join(OUT, f'{sys.argv[2]}-{sys.argv[1]}.png'); im.save(f); print(f, im.size)
