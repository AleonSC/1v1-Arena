"""What the picture is made with: the passes (kept on disk, so that it can be redrawn quickly), masks of what is seen and lit, ink lines, and what stands on the screen."""
import house
from kit import *
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
from scipy.ndimage import gaussian_filter, map_coordinates, zoom, maximum_filter, minimum_filter
HERE = os.path.dirname(os.path.abspath(__file__)); FONTS = os.path.join(HERE, 'fonts'); GAME = os.path.join(HERE, '../../../Assets/Resources/Fonts')
Q = float(os.environ.get('SCALE', 1)); W, HH = int(1920 * Q), int(1080 * Q)
RED, BLUE = '#e23a2e', '#2f6fe0'
# Colours by daylight. Nothing in a room is red or blue: those are the thieves'.
PAL = {'lawn': '#4f7d4a', 'stone': '#b9b2a0', 'path': '#cdbb94', 'hedge': '#2f6b3f', 'pot': '#b8643c', 'trim': '#f4ead2', 'walltop': '#fff6df', 'wall:outside': '#e6d8b8',
       'floor:hall': '#f3dfb4', 'wall:hall': '#d9963a', 'floor:living': '#a9b562', 'wall:living': '#76904a', 'floor:billiards': '#c98d54', 'wall:billiards': '#8a5a3a', 'floor:gallery': '#efb79a', 'wall:gallery': '#c97c62',
       'floor:vault': '#9fb8b0', 'wall:vault': '#6f8f8a', 'floor:music': '#e8c07a', 'wall:music': '#b0763c', 'floor:kitchen': '#cfe3c8', 'wall:kitchen': '#8fbfa0', 'floor:dining': '#b98aa0', 'wall:dining': '#8a5472', 'floor:library': '#b88a5a', 'wall:library': '#5f7a50', 'floor:bedroom': '#d8b4c8', 'wall:bedroom': '#a97a9c',
       'rug': '#8a4a5e', 'rugrim': '#f0c878', 'rug2': '#f0e2bc', 'rugrim2': '#c8703a', 'rug3': '#5f7a50', 'rugrim3': '#e8c878', 'runner': '#7c3f58', 'runnerrim': '#f0c878', 'curtain': '#c8703a', 'velvet': '#8a3f5c', 'sofa': '#d98a3a', 'cushion': '#f4ead2', 'wood': '#b0713c', 'wooddark': '#6e4128',
       'gold': '#f2b632', 'marble': '#ece6da', 'steel': '#b4bcc0', 'steeldark': '#6c767c', 'black': '#1c1822', 'white': '#fbf5e6', 'window': '#8fb4d8', 'art1': '#d8a24a', 'art2': '#6f9a88', 'art3': '#e8b8a0', 'art4': '#a8885c', 'plume': '#d98a3a', 'china': '#7fc8b8', 'jewel': '#9ff0f0', 'leaf': '#4e8f4c', 'shade': '#ffe6a0', 'screen': '#a8c8b8', 'ember': '#7a4a2c', 'felt': '#3f8a5c',
       'ballA': '#e08a3a', 'ballB': '#5a3a6a', 'bottleA': '#5f8a4a', 'bottleB': '#c87a3a', 'piano': '#2a2230', 'cabinet': '#f0e6c8', 'fridge': '#a8d8c8', 'copper': '#d8804a', 'fruit': '#e89a3a', 'globe': '#7fb0a0', 'bookA': '#c8703a', 'bookB': '#6f8f5a', 'bookC': '#e8c878', 'bookD': '#8a5472',
       'red': RED, 'reddark': '#a81f22', 'blue': BLUE, 'bluedark': '#1c479c', 'trousers': '#2c2634', 'shoe': '#1c1822', 'glove': '#fff8ea', 'skin': '#f3c49a', 'eye': '#ffffff', 'sack': '#e8d6a8', 'rope': '#a87a44', 'guard': '#5d7350', 'guardlegs': '#3c4638', 'hair': '#5a3420', 'bulb': '#fff2b0', 'carglass': '#cfe4ea', 'headlight': '#fff2c0', 'taillight': '#e08a3a'}
PEOPLE = {'red', 'reddark', 'blue', 'bluedark', 'trousers', 'shoe', 'glove', 'skin', 'eye', 'sack', 'rope', 'guard', 'guardlegs', 'hair', 'bulb'}


def font(name, size, weight=None):
    f = next(p for p in (os.path.join(FONTS, name + '.ttf'), os.path.join(GAME, name + '.ttf')) if os.path.exists(p)); f = ImageFont.truetype(f, max(int(size), 4))
    if weight: f.set_variation_by_axes([weight])
    return f


def clay(which, scale=2):
    """The house in white clay under one sun, twice as large as the picture: its light, and which thing each dot belongs to."""
    s = house.build(which); e = s.eye((W, HH)); s.look = e; key = os.path.join(WORK, f'clay-{which}-{W}.npz'); names = {}
    for n, m in STUFF.items(): names[n] = m.pass_index; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (.8, .8, .8, 1); b.inputs['Roughness'].default_value = 1; b.inputs['Specular IOR Level'].default_value = 0
    s.names = names
    stamp = max(os.path.getmtime(os.path.join(HERE, f)) for f in ('house.py', 'kit.py'))
    if not os.path.exists(key) or os.path.getmtime(key) < stamp:
        sky('#ffffff', .35); lamp('SUN', (0, 0, 9), 2.6, '#ffffff', .02, (5, 4, -5)); r = take(e, 12, scale, bounces=1); np.savez(key, **{k: (v.astype(np.float32) if v.dtype.kind == 'f' else v.astype(np.int16)) for k, v in r.items()})
    s.pass_ = dict(np.load(key)); return s


def palette(s, pal, default='#ff00ff'):
    t = np.zeros((len(s.names) + 1, 3), np.float32)
    for n, i in s.names.items(): t[i] = hexa(pal.get(n) or PAL.get(n, default))
    return t


def is_(s, *names): return np.isin(s.pass_['ma'], [i for n, i in s.names.items() if n in names or n.split(':')[0] + ':' in names])
def inside(x, y, e=.13): return (x > -12 - e) & (x < 12 + e) & (y > -8 - e * .2) & (y < 8 + e)


def pattern(s, pal):
    """The fill of every dot, with the floors' tiles and boards, stripes on the walls, and pictures in the frames."""
    p, ma = s.pass_['pos'], s.pass_['ma']; x, y, z = p[..., 0], p[..., 1], p[..., 2]; c = palette(s, pal)[ma]
    def put(m, h): c[m] = hexa(h) if isinstance(h, str) else h
    dark = lambda m, k: put(m, c[m] * k)
    chk = lambda n: (np.floor(x / n + 100) + np.floor(y / n + 100)) % 2 > 0
    put(is_(s, 'floor:hall') & chk(.8), pal.get('tile', '#d9a552')); f = is_(s, 'floor:kitchen') & chk(.6); put(f, pal.get('tile2', '#fbf5e6'))
    b = is_(s, 'floor:living', 'floor:library', 'floor:billiards', 'floor:music'); k = np.floor(y / .42 + 100); dark(b & (((k * 7) % 5) % 2 > 0), .93); dark(is_(s, 'floor:gallery') & (((np.floor((x + y) / 1.1 + 100) + np.floor((x - y) / 1.1 + 100)) % 2) > 0), .93)
    dark(is_(s, 'floor:vault') & ((np.mod(x + 100, 1) < .05) | (np.mod(y + 100, 1) < .05)), .8); w = is_(s, 'wall:hall', 'wall:living', 'wall:gallery', 'wall:dining', 'wall:bedroom', 'wall:music', 'wall:billiards'); dark(w & (np.mod(x + y + 100, .5) < .22), .88)
    return c


def edges(s, crease=.45, jump=.45):
    """Where ink goes: at the rim of every thing and stuff, where depth jumps, and along sharp corners."""
    P = s.pass_; ob, ma, z, n = P['ob'].astype(int), P['ma'].astype(int), P['z'], P['nor']; out = np.zeros(ob.shape, bool); hard = np.zeros(ob.shape, bool)
    for ax in (0, 1):
        r = lambda a: np.roll(a, 1, ax); d = np.abs(z - r(z)); o = (ob != r(ob)) | (d > jump); hard |= o & (d > .10); out |= o | (ma != r(ma)) | ((n * r(n)).sum(-1) < crease) & (ma > 0)
    out[:2] = out[:, :2] = False; return out, hard


def noise(shape, size, seed=0):
    r = np.random.default_rng(seed); h, w = shape; k = max(size, 1); a = r.normal(size=(int(h / k) + 4, int(w / k) + 4)).astype(np.float32); y, x = np.mgrid[0:h, 0:w].astype(np.float32); a = map_coordinates(a, [y / k + 1, x / k + 1], order=1); return a / a.std()


def warp(a, amp, size, seed=0, order=0, shift=(0, 0)):
    h, w = a.shape[:2]; y, x = np.mgrid[0:h, 0:w].astype(np.float32); c = [y + noise((h, w), size, seed) * amp - shift[1], x + noise((h, w), size, seed + 1) * amp - shift[0]]
    if a.ndim == 2: return map_coordinates(a, c, order=order, mode='nearest')
    if order == 0: return a[np.clip(np.rint(c[0]), 0, h - 1).astype(int), np.clip(np.rint(c[1]), 0, w - 1).astype(int)]
    return np.stack([map_coordinates(a[..., i], c, order=order, mode='nearest') for i in range(a.shape[2])], -1)


def folk(s): return np.isin(s.pass_['ob'], s.folk)


def seen(s, pos):
    """1 where you can see, 0 where you can't, .5 out of doors."""
    x, y = pos[..., 0], pos[..., 1]; v = s.see(x, y, s.pass_['nor']); v = np.maximum(v, folk(s)); o = ~inside(x, y); return np.where(o, .5, v), o


def shine(s, pos): return s.shine(pos[..., 0], pos[..., 1], s.pass_['nor']) * (np.hypot(pos[..., 0] - s.shine.p[0], pos[..., 1] - s.shine.p[1]) < s.beam[2])


def ripples(s, size, at_, R, n=3, w=.05):
    x, y = s.look.floor(size, .9); d = np.hypot(x - at_[0], y - at_[1]); return [np.abs(d - R * (i + 1) / n) < w * (1 - .15 * i) for i in range(n)]


ICONS = {}
def icon(name, size):
    """A trick's sign, as a mask."""
    k = 8; n = 100 * k; im = Image.new('L', (n, n)); d = ImageDraw.Draw(im); P = lambda pts, f=255: d.polygon([(x * k, y * k) for x, y in pts], fill=f); E = lambda a, b, c, e, f=255: d.ellipse([a * k, b * k, c * k, e * k], fill=f); R = lambda a, b, c, e, f=255, r=4: d.rounded_rectangle([a * k, b * k, c * k, e * k], r * k, fill=f)
    if name == 'vase': E(24, 32, 76, 84); R(36, 78, 64, 92); P([(42, 14), (58, 14), (60, 40), (40, 40)]); R(34, 9, 66, 18); R(22, 53, 78, 57, 0, 1); R(22, 63, 78, 67, 0, 1)
    if name == 'phone': P([(26, 48), (74, 48), (88, 88), (12, 88)]); d.arc([10 * k, 14 * k, 90 * k, 78 * k], 180, 360, fill=255, width=15 * k); R(8, 38, 30, 54); R(70, 38, 92, 54); E(36, 54, 64, 82, 0); E(44, 62, 56, 74)
    if name == 'light': E(24, 8, 76, 60); P([(34, 50), (66, 50), (60, 72), (40, 72)]); R(39, 75, 61, 81, 255, 2); R(41, 84, 59, 92, 255, 3); R(46, 34, 54, 66, 0, 2)
    if name == 'tip': E(18, 20, 82, 64); P([(30, 56), (50, 60), (26, 86)]); [E(32 + i * 14, 37, 41 + i * 14, 46, 0) for i in range(3)]
    if name == 'sack': E(18, 34, 82, 94); P([(40, 40), (60, 40), (70, 12), (30, 12)]); R(34, 30, 66, 37, 0, 2)
    return im.resize((int(size), int(size)), Image.LANCZOS)


TRICKS = [('vase', 'Throw', 'Click', 3), ('phone', 'Phone', '1', 1), ('light', 'Lights', '2', 2), ('tip', 'Tip-off', '3', 1)]


def text(im, xy, t, f, fill, anchor='mm', turn=0, edge=None, ew=0, shade=None, sh=(0, 0), blur=0, spacing=0):
    """Writes on a picture; turned, edged, with a shadow."""
    x0, y0, x1, y1 = f.getbbox(t, anchor='ls', stroke_width=int(ew)); p = int(max(abs(sh[0]), abs(sh[1])) + blur * 3 + 6); w, h = int(x1 - x0) + 2 * p, int(y1 - y0) + 2 * p; lay = Image.new('L', (w, h)); ImageDraw.Draw(lay).text((p - x0, p - y0), t, font=f, fill=255, anchor='ls'); out = Image.new('L', (w, h))
    if ew: ImageDraw.Draw(out).text((p - x0, p - y0), t, font=f, fill=255, anchor='ls', stroke_width=int(ew))
    ax = {'l': 0, 'm': .5, 'r': 1}[anchor[0]]; cx, cy = xy[0] + (.5 - ax) * (w - 2 * p), xy[1]
    if turn: lay, out = (q.rotate(turn, Image.BICUBIC, expand=True) for q in (lay, out)); w, h = lay.size
    o = (int(cx - w / 2), int(cy - h / 2))
    if shade: g = ImageChops.lighter(lay, out); g = g.filter(ImageFilter.GaussianBlur(blur)) if blur else g; im.paste(shade, (o[0] + int(sh[0]), o[1] + int(sh[1])), g)
    if ew: im.paste(edge, o, out)
    im.paste(fill, o, lay); return im


def pic(a): return Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8))
def arr(im): return np.asarray(im.convert('RGB'), np.float32) / 255
def half(a): h, w = a.shape[0] // 2 * 2, a.shape[1] // 2 * 2; a = a[:h, :w]; return (a[::2, ::2] + a[1::2, ::2] + a[::2, 1::2] + a[1::2, 1::2]) / 4
def spot(s, x, y, z=0): a, b = s.look.to(np.array([x]), np.array([y]), z); return float(a[0]), float(b[0])


def save(im, name, which): im.save(os.path.join(WORK, f'{name}-{which}.png')); print('saved', name, which, im.size)
