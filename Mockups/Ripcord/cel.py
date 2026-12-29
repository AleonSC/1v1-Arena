"""Draws what scene.py found like a frame of an anime: flat colours in two tones, coloured lines, a painted sky.
python3 cel.py canyon-play   reads OUT/canyon-play.npz, writes OUT/canyon-play.png. How a place is painted is in places.py, what is written over it in hud.py."""
import os, sys
sys.dont_write_bytecode = True
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.environ.get('OUT', os.path.join(HERE, 'work'))
hx = lambda h: np.array([int(h.lstrip('#')[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32)
step = lambda x, a, b: np.clip((x - a) / (b - a + 1e-9), 0, 1)
smooth = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(step(x, a, b))
def mix(a, b, t): t = np.asarray(t, np.float32); t = t[..., None] if t.ndim == 2 else t; return a + (b - a) * t
screen = lambda a, b: 1 - (1 - a) * (1 - np.clip(b, 0, 1))
SHINE = dict(Phoenix='#ff9a2e', Wyvern='#35ffd0', Tortoise='#a8ff5a', Stag='#b8ffe0', Mammoth='#8fd8ff', Octopus='#d07bff')
GROUND, ROCK, FAR, LAVA, FX, DUST = 900, 901, 950, 960, 2000, 2100


class Shot:
    def __init__(self, name):
        d = np.load(os.path.join(OUT, name + '.npz')); self.name = name; self.id = np.rint(d['id']).astype(int); self.H, self.W = self.id.shape; self.u = self.H / 1080; self.sky = self.id == 0
        self.z = np.where(self.sky, 1e4, np.minimum(d['z'], 1e4)).astype(np.float32); self.n = d['n']; self.p = d['p']; a = np.clip(d['alb'], 0, 1); self.alb = np.where(a < .0031, a * 12.92, 1.055 * a ** (1 / 2.4) - .055).astype(np.float32); self.own = np.clip(d['own'], 0, 1)
        self.light = {k[2:]: d[k] if d[k].shape == self.id.shape else self.big(d[k]) for k in d.files if k.startswith('l_')}; self.at = {k[3:]: d[k] for k in d.files if k.startswith('at_')}
        self.yy, self.xx = np.mgrid[0:self.H, 0:self.W].astype(np.float32); self.cam = d['cam']; c = self.cam[:3, :3]; t = np.tan(float(d['fov']) / 2)
        v = np.stack([(self.xx / self.W * 2 - 1) * t, (1 - self.yy / self.H * 2) * t * self.H / self.W, -np.ones_like(self.xx)], -1); self.way = (v / np.linalg.norm(v, axis=-1, keepdims=True)) @ c.T.astype(np.float32); self.face = -(self.n * self.way).sum(-1); self.sun = d['sun'] / np.linalg.norm(d['sun'])
        self.beasts, self.kids = d['beasts'] if 'beasts' in d.files else [], d['kids'] if 'kids' in d.files else []

    def big(self, a): return np.asarray(Image.fromarray(a.astype(np.float32)).resize((self.W, self.H), Image.BICUBIC))
    def blur(self, a, r): return nd.gaussian_filter(a, r * self.u) if a.ndim == 2 else np.stack([nd.gaussian_filter(a[..., i], r * self.u) for i in range(a.shape[-1])], -1)

    def noise(self, size, seed=0, rough=.5, octaves=4, tall=1):
        """Smooth noise over the picture, about -1 to 1. size: in pixels of 1920 x 1080."""
        r = np.random.RandomState(seed); s = 0
        for o in range(octaves):
            q = size * self.u / 2 ** o
            if q < 2: break
            s = s + self.big(r.randn(int(self.H / q / tall) + 3, int(self.W / q) + 3)) * rough ** o
        return s * .6

    def seams(self, crease=.75, depth=.045):
        """Where one thing is in front of another, and where a surface folds."""
        a, b = np.zeros(self.id.shape, bool), np.zeros(self.id.shape, bool)
        for ax in (0, 1):
            lo = tuple(slice(0, -1) if i == ax else slice(None) for i in (0, 1)); hi = tuple(slice(1, None) if i == ax else slice(None) for i in (0, 1)); zz = np.minimum(self.z[lo], self.z[hi]); ends = (self.id[lo] != self.id[hi]) | (np.abs(self.z[lo] - self.z[hi]) > depth * zz + .03) & (np.abs((self.n[lo] * self.n[hi]).sum(-1)) < .995) | (np.abs(self.z[lo] - self.z[hi]) > .12 * zz + .1)
            a[hi] |= ends; b[hi] |= ((self.n[lo] * self.n[hi]).sum(-1) < crease) & ~ends & (zz < 900)
        return a, b

    def line(self, m, wide, soft=.7):
        if not m.any(): return np.zeros(m.shape, np.float32)
        return np.clip((np.asarray(wide) * self.u / 2 - nd.distance_transform_edt(~m).astype(np.float32)) / (soft * self.u) + .5, 0, 1)


def world(p, size, seed=0):
    """Smooth noise in the world itself, -1 to 1, wherever p is."""
    q = p / size + 1000.0; i = np.floor(q).astype(np.int64); f = q - i; f = f * f * (3 - 2 * f); out = 0
    for k in range(2 ** p.shape[-1]):
        h, w = np.full(p.shape[:-1], seed * 7919 + 13, np.int64), 1.0
        for ax in range(p.shape[-1]): b = k >> ax & 1; h = (h * 1103515245 + (i[..., ax] + b) * (374761393 + ax * 668265263)) & 0x7fffffff; w = w * (f[..., ax] if b else 1 - f[..., ax])
        h = (h ^ (h >> 13)) * 1274126177 & 0x7fffffff; out = out + w * ((h & 0xffff) / 32767.5 - 1)
    return out.astype(np.float32)


def cracks(p, size, seed=0):
    """How far it is to the nearest crack of a floor broken into pieces (0: on it)."""
    q = p / size; i = np.floor(q).astype(np.int64); d1, d2 = np.full(p.shape[:-1], 9., np.float32), np.full(p.shape[:-1], 9., np.float32)
    for x in (-1, 0, 1):
        for y in (-1, 0, 1):
            c = i + [x, y]; h = (c[..., 0] * 374761393 + c[..., 1] * 668265263 + seed * 7919) & 0x7fffffff; h = (h ^ (h >> 13)) * 1274126177 & 0x7fffffff; d = np.hypot(c[..., 0] + (h & 0x3ff) / 1023 - q[..., 0], c[..., 1] + (h >> 12 & 0x3ff) / 1023 - q[..., 1]); d2 = np.where(d < d1, d1, np.minimum(d2, d)); d1 = np.minimum(d1, d)
    return (d2 - d1) * size


def draw(shot, place):
    """place: see places.py."""
    s, u = shot, shot.u; base = s.alb.copy(); fx, dust, land = (s.id >= FX) & (s.id < DUST), s.id >= DUST, (s.id >= GROUND) & (s.id < FX); beast, kid = np.isin(s.id, s.beasts), (s.id > 0) & (s.id < GROUND)
    place.paint(s, base); sun = s.light.get('sun', np.zeros_like(s.z)); lit = smooth(sun, place.edge, place.edge + .05)
    for i in s.beasts:  # their fur and scales are too fine for every one of them to have its own shadow
        m = s.id == i; w = s.blur(m.astype(np.float32), 5) + 1e-4; q = s.blur(np.where(m, sun, 0), 5) / w; lit = np.where(m, smooth(q, place.edge, place.edge + .06), lit); c = s.blur(np.where(m[..., None], base, 0), 1.0) / (s.blur(m.astype(np.float32), 1.0)[..., None] + 1e-4); base = np.where(m[..., None], mix(base, c, .75), base)
    deep = smooth(s.light['sky'], .30, .42)[..., None]; dark = base * (place.shade * (.80 + .20 * deep)); img = mix(dark, base * place.bright, lit)
    hero = beast | kid & ~beast
    img = np.where(beast[..., None], base * mix(np.array(place.beastly[0], np.float32), np.array(place.beastly[1], np.float32), lit), img)  # they shine by themselves
    for i, (k, c, power) in enumerate(place.lamps):  # what else shines, in bands
        if k not in s.light: continue
        q = s.light[k] * power; q = .45 * smooth(q, .10, .13) + .55 * smooth(q, .42, .46) + .5 * smooth(q, 1.4, 1.5); img = screen(img, q[..., None] * hx(c) * place.lampon * (.35 + base * .9))
    rim = smooth(1 - s.face, .62, .70) * smooth((s.n * place.back).sum(-1), .1, .25) * hero; img = mix(img, screen(img, np.array(place.rim, np.float32)), rim * .75)
    img = mix(img, base * 1.25 + .1, (s.own * ~fx * ~land)); img = place.air(s, img)
    a, b = s.seams(); fine = np.isin(s.id, s.beasts); b &= ~fine; b &= ~fx & ~dust; much = nd.uniform_filter(a.astype(np.float32), int(11 * u)); thin = np.where(fine, np.clip(.16 / (much + 1e-3), .3, 1), 1); far = np.clip(16 / s.z, .35, 1.25)
    edge_of = nd.minimum_filter(s.z, 3); near = np.clip(16 / edge_of, .35, 1.3); solid = ~s.sky; ends = a & (nd.maximum_filter((~fx).astype(np.uint8), 3) > 0)
    ink = np.maximum(s.line(ends & ~(fx & a), place.wide * 1.35 * near * thin), s.line(b, place.wide * .7 * near) * .8); under = nd.minimum_filter(np.where(s.sky[..., None], 1, img), (3, 3, 1)); img = np.where(s.sky[..., None], place.sky(s), img); img = mix(img, under * place.ink, ink * np.clip(place.inked(s), 0, 1))
    glow = np.zeros_like(img)
    for i, name in zip(s.beasts, place.names):  # what burns round a beast
        m = s.id == i; own = hx(SHINE[name]); full = nd.binary_dilation(m, iterations=1).astype(np.float32); y = int(7 * u); up = np.maximum(full, np.roll(full, -y, 0)); up[-y:] = full[-y:]; f = s.blur(up, 11) * 1.9 + s.blur(up, 26) * .9; n = s.noise(34, i, tall=2.1, octaves=3) * .34 * np.clip(f * 2.2, 0, 1); behind = ~m & (s.z > np.median(s.z[m]) - 4 if m.any() else ~m) & ~kid
        for lim, k in ((.36, .30), (.78, .42)): img = np.where((behind & (f + n > lim))[..., None], screen(mix(img, own * .9, k * .6), own * k * place.aura), img)
        glow += m[..., None] * own * .16 * place.aura
    if fx.any():
        c = s.alb; deepin = nd.distance_transform_edt(fx) / u; hot = mix(c, np.ones(3), .85 * smooth(deepin, 3.5, 5)); img = np.where(fx[..., None], hot, img); glow += fx[..., None] * c * .9
    glow += (s.own * ~fx * ~land)[..., None] * s.alb * .9; glow += place.glows(s, img); img = screen(img, s.blur(glow, 6) * .55 + s.blur(glow, 24) * .8)
    return np.clip(place.finish(s, np.clip(img, 0, 1)), 0, 1)


def save(img, path, size=(1920, 1080)):
    im = Image.fromarray((np.clip(img, 0, 1) * 255 + .5).astype('u1')); im = im.resize(size if im.width >= size[0] else (im.width, im.height), Image.LANCZOS); im.save(path); return im


if __name__ == '__main__':
    import places, hud, time
    t = time.time(); name = sys.argv[1]; shot = Shot(name); place = getattr(places, name.split('-')[0].capitalize())(name); img = draw(shot, place); print('drawn %.0f s' % (time.time() - t), flush=True)
    if hasattr(hud, name.replace('-', '_')): img = getattr(hud, name.replace('-', '_'))(shot, img)
    save(img, os.path.join(OUT, name + '.png')); print('done %.0f s' % (time.time() - t))
