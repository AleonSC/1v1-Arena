"""What a look has to say, with the game as it is now as the starting point."""
import functools
from scene import *
from PIL import ImageDraw, ImageFont, ImageFilter

RED, BLUE = '#ff5c52', '#479eff'
rgb = lambda c: np.array([int(c[i:i + 2], 16) for i in (1, 3, 5)], np.float32)
FONTS = os.environ.get('FONTS', 'work/fonts')
font = functools.lru_cache(None)(lambda name, size: ImageFont.truetype(f'{FONTS}/{name}.ttf', size))
YY, XX = np.mgrid[0:T, 0:T].astype(np.float32) / T + .5 / T; UP = 1 - YY  # 0 to 1: across, and up


@functools.lru_cache(None)
def cloud(seed, n, size=T, octaves=1):
    """Smooth noise, -1 to 1, that meets itself at the edges."""
    r = np.random.default_rng(seed); out = np.zeros((size, size), np.float32); total = 0
    for o in range(octaves):
        m = min(n * 2 ** o, size); g = r.uniform(-1, 1, (m, m)).astype(np.float32); g = np.pad(g, 2, mode='wrap'); im = Image.fromarray(g).resize(((m + 4) * size // m,) * 2, Image.BICUBIC); c = 2 * size // m; out += np.asarray(im)[c:c + size, c:c + size] * .5 ** o; total += .5 ** o
    return out / total


def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def edges(mask):
    """How far in from the nearest side that isn't joined on, 0 to .5. mask: left, right, down, up."""
    d = np.full((T, T), .5, np.float32)
    for i, q in enumerate((XX, 1 - XX, UP, 1 - UP)):
        if not mask >> i & 1: d = np.minimum(d, q)
    for a, b, p, q in ((0, 2, XX, UP), (1, 2, 1 - XX, UP), (0, 3, XX, 1 - UP), (1, 3, 1 - XX, 1 - UP)):  # round corners
        if not mask >> a & 1 and not mask >> b & 1: s = (p < .22) & (q < .22); d = np.where(s, .22 - np.hypot(.22 - p, .22 - q), d)
    return d


def drips(seed, n=3, low=.25, high=.9, wide=.028, top=True):
    """How much inside a drip, running down from the top of a block. Above 0 is paint."""
    r = np.random.default_rng(seed); out = np.full((T, T), -1.0, np.float32)
    for _ in range(n):
        x, l, w = r.uniform(.1, .9), r.uniform(low, high), wide * r.uniform(.7, 1.3); y = 1 - UP; e = np.where(y < l, np.abs(XX - x) - w * (1 + .25 * smooth(l - .2, l, y)) + .0, np.hypot(XX - x, (y - l)) - w * 1.25); out = np.maximum(out, -e)
    return out


def drawn(fn, size=(T, T), over=3, mode='L', bg=0):
    im = Image.new(mode, (size[0] * over, size[1] * over), bg); fn(ImageDraw.Draw(im), im, over); return im.resize(size, Image.LANCZOS)


class Look:
    name, hands, bevel, inset, pieces = 'now', 'soft', 0, 0, False
    paint, eye = (RED, BLUE), None

    def key(self, f): return (f['block'], f['kind'], f['who'], f['mask'] if f['who'] >= 0 else 0, f['over'] if f['kind'] == 'side' else -1, f['var'] % 3, f['piece'])
    def ident(self, f): return 1 + f['house'] * 20 + f['block']

    def tile(self, q):
        block, kind, who, mask, over, var, piece = q; c = np.ones((T, T, 3), np.float32); s = 16; x, y = (XX * s).astype(int), (UP * s).astype(int); g = np.kron(np.random.default_rng(var).uniform(-.5, .5, (s, s)), np.ones((T // s, T // s))).astype(np.float32)
        base = {CONCRETE: (.75, .74, .71), PLASTER: (.86, .84, .79), BRICK: (.68, .58, .46), WINDOW: (.86, .84, .79), WOOD: (.74, .58, .38), METAL: (.68, .71, .71), TRIM: (.4, .41, .42), LEAVES: (.44, .6, .3), PAD: (1, .86, .2)}[block]; c *= base; f = 1 + g * .07
        if block == BRICK and kind == 'side': c[(y % 4 == 0) | ((x + (y // 4 % 2) * 4) % 8 == 0)] = (.78, .74, .67)
        if block == WINDOW and kind == 'side': c[(x > 1) & (y > 1) & (x < 14) & (y < 14)] = (.5, .5, .48); c[(x > 2) & (y > 2) & (x < 13) & (y < 13)] = (.3, .36, .37); a = x + y; c[(((a > 15) & (a < 19)) | (a == 21)) & (x > 2) & (y > 2) & (x < 13) & (y < 13)] = (.6, .68, .68)
        if block == WOOD: f = np.where(y % 5 == 0, .76, f)
        if block == METAL and kind == 'side': f = np.where(x % 4 == 0, .82, np.where(x % 4 == 2, 1.05, .97))
        if block == LEAVES: f = 1 + g * .45
        if block == PAD: c[(np.abs(x - 7.5) + (y + 2) % 8 > 6) & (np.abs(x - 7.5) + (y + 2) % 8 < 9.5)] = (.25, .25, .2)
        c *= f[..., None]
        if who >= 0: on = g + .5 >= (np.hypot(x - 7.5, y - 7.5) - 7.6) * .24; c[on] = (rgb(self.paint[who]) / 255 * (1 + g[..., None] * .1))[on]
        return (np.clip(c, 0, 1) * 255).astype(np.uint8), np.zeros((T, T, 3), np.uint8)

    def surface(self, ims):
        m, t, b = material('city'); n = t.nodes.new('ShaderNodeTexImage'); n.image = ims[0]; t.links.new(n.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .85; return m

    @functools.lru_cache(None)
    def kit(self, who):
        p = self.paint[who]; d = lambda f: tuple(v * f / 255 for v in rgb(p))
        return dict(skin=simple('skin', (.87, .7, .56)), can=simple('steel', (.82, .83, .84), .3, .8), label=simple('label', p, .35), cap=simple('cap', p, .4), dark=simple('dark', (.05, .05, .06)), sleeve=simple('sleeve', d(.7)), trim=simple('trim', d(.55)), top=simple('top', p), jeans=simple('jeans', (.24, .25, .29)), shoe=simple('shoe', (.95, .8, .8)), pack=simple('pack', d(.55)), eye=simple('eye', (.1, .1, .12)))

    def torso(self, k, m, L): cube((.42, .26, .56), k['top'], m @ L(0, 0, .28), .03); cube((.32, .14, .40), k['pack'], m @ L(0, -.2, .30), .03)
    def head(self, k, m, L):
        cube((.34, .34, .34), k['skin'], m @ L(0, 0, .18), .03); cube((.36, .36, .15), k['pack'], m @ L(0, .01, .10), .03); cube((.38, .38, .12), k['top'], m @ L(0, 0, .36), .03); cube((.34, .18, .04), k['top'], m @ L(0, .25, .32), .01)
        for x in (-.08, .08): cube((.05, .02, .06), k['eye'], m @ L(x, .175, .23), .005)
    def arm(self, k, m, a, b, c, s): limb(a, b, .075, .065, k['top'], m); limb(b, c, .065, .055, k['top'], m); ball(.065, k['skin'], m @ Matrix.Translation(c))
    def leg(self, k, m, a, b, c, s): limb(a, b, .095, .08, k['jeans'], m); limb(b, c, .08, .07, k['jeans'], m); f = (c - b).normalized(); cube((.13, .29, .12), k['shoe'], m @ Matrix.Translation(c) @ Matrix.Rotation(-math.atan2(-f.y, -f.z), 4, 'X') @ Matrix.Translation((0, .06, -.02)), .03)

    def world(self, city, m): sky([(-1, '#dfe6f0'), (-.02, '#dfe9f4'), (.15, '#a9ccf4'), (1, '#4c97f5')], .9); sun((.5, .45, -.75), 3.2, (1, .95, .85))
    def finish(self, ch, m, info): return None
