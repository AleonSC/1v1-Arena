"""The playable one's pictures. python play.py <bath|bed|kitchen|hall> <room|close|death> [samples] [size], and python play.py hand: renders into $PRONE_WORK/play, pack.py makes them into pictures.js.
Your head only ever turns and things only move while you aren't looking, so everything is a picture: every room all round you, the chore you're doing in it, and what Death sees of it from up by the ceiling.
In a room you stand in the middle, a bit back, and look along +y. Three things in each can be nudged: one to your left, one ahead, one to your right."""
import time
import looks
from looks import *
DIR = os.path.join(OUT, 'play'); os.makedirs(DIR, exist_ok=True)
EYE, LON, LAT = V3(0, -.35, 1.60), 100, (-58, 38); W, H = 3600, 1728  # 18 dots a degree
X0, X1, Y0, BK, TOP_ = -1.95, 1.95, -2.35, 1.70, 2.60
wd, flat, gl, ch = (.5, 0, 0, 0), (.85, 0, 0, 0), (.18, 0, 0, 0), (.07, 1, 0, 0)
turn = lambda a, x='z': rot(x, a)


class Set(Room):
    """A room, and what can be nudged in it: each thing as it was, and as it is after."""
    def __init__(s): super().__init__([material('all', bevel=.004), material('glass')]); s.things = {}
    def two(s, name, a, b, more=.0): s.things[name] = (a, b, more); [setattr(o, 'hide_render', True) for o in b]
    def nudge(s, name, on=True): a, b, _ = s.things[name]; [setattr(o, 'hide_render', on) for o in a]; [setattr(o, 'hide_render', not on) for o in b]
    def thing(s, name, M, shade=.85, n=None): p = globals()['thing'](name); return s.add(Part(p.v, p.f, p.c * shade, p.m, p.s), np.array(M), n or name)


def wallpaper(name, a, b, kind='stripe', rough=.8):
    def paint(n, x, y, z):
        u = n.math('ADD', x, y); g = n('NewGeometry').outputs['Position']; old = n.ramp(n('TexNoise', g, None, 1.7, 4.).outputs[0], .35, .75, 1., .66); dirt = n.math('MULTIPLY', old, n.ramp(z, 2.7, 1.9, .55, 1.))
        if kind == 'plain': c = n.mix(n.ramp(n('TexNoise', g, None, 5., 5.).outputs[0], .3, .7), C(a), C(b))
        elif kind == 'stripe': w = n.math('PINGPONG', u, .09); c = n.mix(n.ramp(w, .040, .044), C(a), C(b))
        else:  # a small flower, every other row moved over
            k = .17; v = n.math('DIVIDE', z, k); row = n.math('FLOOR', v); q = n.math('SUBTRACT', n.math('FRACT', n.math('ADD', n.math('DIVIDE', u, k), n.math('MULTIPLY', row, .5))), .5); r = n.math('SUBTRACT', n.math('FRACT', v), .5); d = n.math('SQRT', n.math('ADD', n.math('MULTIPLY', q, q), n.math('MULTIPLY', r, r))); t = n.math('ARCTAN2', r, q); p = n.math('ADD', .17, n.math('MULTIPLY', n.math('COSINE', n.math('MULTIPLY', t, 5.)), .075)); c = n.mix(n.ramp(n.math('SUBTRACT', d, p), .02, -.01), C(a), C(b)); c = n.mix(n.ramp(d, .055, .04), c, C(a))
        return n.mix(1., c, n('CombineColor', dirt, dirt, dirt).outputs[0], 'MULTIPLY')
    return surface_(name, paint, rough)


def boards(c, seed=1, wide=.15):
    """A floor of planks."""
    r = random.Random(seed); o = []; x = X0 - .1
    while x < X1 + .1:
        y = Y0 - r.uniform(0, 1.2)
        while y < BK + .1: l = r.uniform(.8, 1.7); o.append(B(x + .002, x + wide - .002, y + .002, y + l - .002, -.03, 0, '#%02x%02x%02x' % tuple(int(q * 255) for q in np.clip(rgb(c) * r.uniform(.72, 1.08), 0, 1)), (r.uniform(.28, .45), 0, 0, 0))); y += l
        x += wide
    return join(o)
def lino(a, b, s=.325, m=(.22, 0, 0, 0)): n = int(4.4 / s) + 1; return join([B(-2.1 + i * s + .0015, -2.1 + (i + 1) * s - .0015, Y0 - .1 + j * s + .0015, Y0 - .1 + (j + 1) * s - .0015, -.03, 0, a if (i + j) % 2 else b, m) for i in range(n) for j in range(n)])
def tiles(z0, rows, c, grout, w=.152, h=.076, off=True, sides=True):
    o = []; g = .003
    for j in range(rows):
        z = z0 + j * h; s = w / 2 * (j % 2 if off else 0)
        o += [B(x + g, x + w - g, BK - .012, BK - .002, z + g, z + h - g, c, gl) for x in np.arange(X0 - s, X1, w)]
        if sides: o += [B(x, x + .010, y + g, y + w - g, z + g, z + h - g, c, gl) for x in (X0 + .002, X1 - .012) for y in np.arange(Y0 - s, BK, w)]
    return join(o + [B(X0, X1, BK - .004, BK, z0, z0 + rows * h, grout, flat)] + ([B(X0, X0 + .004, Y0, BK, z0, z0 + rows * h, grout, flat), B(X1 - .004, X1, Y0, BK, z0, z0 + rows * h, grout, flat)] if sides else []))


def shell(R, wall, floor, ceiling='#8d928a', trim='#c9cdc4', low=None):
    """Floor, walls and ceiling. low: wooden panels up to the hip, in this colour."""
    w = [wall]; R.add(join([B(X0, X1, BK, BK + .05, 0, TOP_, '#ffffff'), B(X0 - .05, X0, Y0, BK, 0, TOP_, '#ffffff'), B(X1, X1 + .05, Y0, BK, 0, TOP_, '#ffffff'), B(X0, X1, Y0 - .05, Y0, 0, TOP_, '#ffffff')]), None, 'wall', w); R.add(B(X0, X1, Y0, BK, TOP_, TOP_ + .05, ceiling, flat), None, 'ceiling'); R.add(floor, None, 'floor')
    o = []
    for a, b in ((0, .11), (TOP_ - .07, TOP_)): o += [B(X0, X1, BK - .018, BK, a, b, trim, wd), B(X0, X0 + .018, Y0, BK, a, b, trim, wd), B(X1 - .018, X1, Y0, BK, a, b, trim, wd)]
    if low:
        o += [B(X0, X1, BK - .03, BK, .94, .98, low, wd), B(X0, X0 + .03, Y0, BK, .94, .98, low, wd), B(X1 - .03, X1, Y0, BK, .94, .98, low, wd), B(X0, X1, BK - .012, BK, .11, .94, low, wd), B(X0, X0 + .012, Y0, BK, .11, .94, low, wd), B(X1 - .012, X1, Y0, BK, .11, .94, low, wd)]
        o += [B(x - .03, x + .03, BK - .022, BK, .11, .94, low, wd) for x in np.arange(X0 + .2, X1, .5)] + [B(a, b, y - .03, y + .03, .11, .94, low, wd) for a, b in ((X0, X0 + .022), (X1 - .022, X1)) for y in np.arange(BK - .3, Y0, -.5)]
    R.add(join(o), None, 'trim')


def window(R, x0, x1, z0, z1, c='#c9cdc4', power=1.5, glow=26, frost=False):
    """Rain, before it's light."""
    n = Nodes('rain'); g = n('NewGeometry').outputs['Position']; q = n('SeparateXYZ', g); d = n('TexNoise', n('CombineXYZ', n.math('MULTIPLY', q.outputs[0], 34.), 0., n.math('MULTIPLY', q.outputs[2], 9.)).outputs[0], None, 1., 3.).outputs[0]; n.put(n.p.inputs['Emission Color'], n.mix(n.ramp(d, .30, .75), C('#4f7391' if frost else '#2f4c63'), C('#86a9c4'))); n.p.inputs['Emission Strength'].default_value = power; n.p.inputs['Base Color'].default_value = (0, 0, 0, 1); n.p.inputs['Roughness'].default_value = .6; R.add(B(x0, x1, BK - .006, BK + .01, z0, z1, '#ffffff'), None, 'pane', [n.m]); m = (x0 + x1) / 2
    R.add(join([B(x0 - .05, x0, BK - .05, BK, z0 - .05, z1 + .05, c, wd), B(x1, x1 + .05, BK - .05, BK, z0 - .05, z1 + .05, c, wd), B(x0, x1, BK - .05, BK, z1, z1 + .05, c, wd), B(x0 - .08, x1 + .08, BK - .11, BK, z0 - .05, z0, c, wd), B(m - .015, m + .015, BK - .035, BK, z0, z1, c, wd), B(x0, x1, BK - .035, BK, (z0 + z1) / 2 - .015, (z0 + z1) / 2 + .015, c, wd)]), None, 'frame')
    o = light('AREA', (m, BK - .13, (z0 + z1) / 2), glow, '#8fb8dc', (m * .3, -.4, .9), size=.8); o.visible_glossy = False


def lamp_(R, x, y, z, c='#ffc07a', p=26, shade='#b0452e'):
    R.add(join([lathe([(-.02, .17), (.01, .165), (.10, .11), (.17, .05), (.22, .03), (.22, 0)], shade, 44, (.4, 0, 0, 0)), lathe([(-.018, .160), (.01, .155), (.10, .10), (.16, .04)], '#ffe9c4', 44, (.5, 0, .35, 0)), ball((0, 0, .0), .045, '#fff0d0', (.4, 0, 1., 0), 20), tube([(0, 0, .2), (0, 0, TOP_ - z)], [.006, .006], '#151515', 8, 2, flat)]), move(x, y, z), 'pendant'); o = light('POINT', (x, y, z - .09), p, c, shadow_soft_size=.06); return o


def reflect(P, T, eye): P, T, eye = V3(*P), V3(*T), V3(*eye); n = (eye - P) / np.linalg.norm(eye - P) + (T - P) / np.linalg.norm(T - P); return n / np.linalg.norm(n)
def facing(P, n, up=(0, 0, 1)):
    """Puts something that looks along -y at P, so that it looks along n."""
    y = -V3(*n); x = np.cross(y, V3(*up)); x /= np.linalg.norm(x); z = np.cross(x, y); M = np.eye(4); M[:3, :3] = np.stack([x, y, z], 1); M[:3, 3] = P; return M


# ------------------------------------------------------------------ the kitchen: toast
TOAST = np.array(move(0, 1.32, .938)) @ rot('z', -5)
def kitchen():
    R = Set(); CT = .92; shell(R, wallpaper('wall', '#64766e', '#56665f', 'plain'), lino('#8f958a', '#3b4644')); R.add(tiles(CT, 6, '#b7c8bc', '#5b665f'), None, 'tiles'); window(R, -1.25, -.38, 1.42, 2.18)
    top = surface_('top', lambda n_, x, y, z: n_.mix(n_.ramp(n_('TexNoise', n_('NewGeometry').outputs['Position'], None, 60., 5.).outputs[0], .45, .62), C('#23282a'), C('#4c5453')), .16)
    R.add(join([B(X0, X1, 1.02, BK, CT - .04, CT, '#333333'), B(1.30, X1, -.75, 1.02, CT - .04, CT, '#333333')]), None, 'top', [top]); c = '#4d6a63'; o = [B(X0, X1, 1.06, BK, .08, CT - .04, c, wd), B(1.34, X1, -.72, 1.06, .08, CT - .04, c, wd), B(X0, X1, 1.10, BK, 0, .08, '#1c2422', flat), B(1.38, X1, -.70, 1.06, 0, .08, '#1c2422', flat)]
    for x in np.arange(-1.2, 1.2, .5): o += [B(x - .22, x + .22, 1.04, 1.07, .13, .64, '#5a7a72', wd), B(x - .22, x + .22, 1.04, 1.07, .67, .84, '#5a7a72', wd), tube([(x - .07, 1.022, .755), (x + .07, 1.022, .755)], [.007, .007], '#c9ced2', 8, 2, ch), tube([(x + .16, 1.022, .45), (x + .16, 1.022, .58)], [.007, .007], '#c9ced2', 8, 2, ch)]
    for y in (-.48, .04, .56): o += [B(1.32, 1.35, y - .23, y + .23, .13, .84, '#5a7a72', wd), tube([(1.302, y + .17, .55), (1.302, y + .17, .70)], [.007, .007], '#c9ced2', 8, 2, ch)]
    R.add(join(o), None, 'units')
    # the toaster, as in the picture
    R.add(slab(.345, .215, .205, .34, .035, 96, .05), TOAST, 'toaster', [chrome(.50)]); blk = (.35, 0, 0, 0)
    R.add(join([slab(.362, .232, .030, .34, .008).at(move(0, 0, -.016)), B(-.118, .118, -.062, -.026, .203, .2062, '#070605', flat), B(-.118, .118, .026, .062, .203, .2062, '#070605', flat), B(-.112, .112, -.058, -.030, .2062, .2066, '#ff5a1c', (.5, 0, .9, 0)), B(-.112, .112, .030, .058, .2062, .2066, '#ff5a1c', (.5, 0, .9, 0)), B(.168, .205, -.016, .016, .115, .137, '#0b0b0c', blk), lathe([(0, .0), (0, .021), (.014, .018), (.016, 0)], '#0b0b0c', 30, blk).at(move(.168, 0, .055) @ rot('y', 90))]), TOAST, 'trim')
    to = slab(.118, .030, .118, .3, .012); to.c[:] = rgb('#8a4f22'); to.m[:] = (.9, 0, 0, 0); R.add(to, TOAST @ move(-.03, -.044, .135) @ rot('y', 11), 'toast', [surface_('crumb', lambda n_, x, y, z: n_.mix(n_.ramp(n_('TexNoise', n_('NewGeometry').outputs['Position'], None, 70., 4.).outputs[0], .35, .65), C('#5d3214'), C('#c48a4a')), .9)])
    R.add(join([tube([(.17, 1.39, CT + .03), (.26, 1.42, CT + .008), (.34, 1.34, CT + .007), (.47, 1.36, CT + .007), (.55, 1.52, CT + .007), (.50, 1.66, CT + .05), (.50, 1.685, CT + .16)], [.0052] * 7, '#0c0c0e', 10, 8, blk), B(.455, .545, BK - .022, BK - .010, CT + .13, CT + .27, '#e6e2d4', gl), B(.478, .522, BK - .055, BK - .02, CT + .145, CT + .185, '#0c0c0e', blk)]), None, 'cord')
    R.thing('kitchen_mug', move(.47, 1.50, CT) @ turn(-30)); R.thing('sweet_bread', move(-.62, 1.40, CT) @ turn(20)); R.thing('kitchen_coffee_machine', move(1.10, 1.42, CT) @ turn(-18)); R.thing('decor_plant_pot', move(-1.02, 1.62, 1.42) @ size(.42)); R.thing('kitchen_fridge_retro', move(-1.52, -.95, 0) @ turn(90) @ size(1.05), .8); R.thing('kitchen_cabinet_wall', move(-1.75, 1.0, 1.62) @ turn(90)); R.thing('kitchen_bowl', move(1.60, 1.30, CT))
    # left: the stove
    R.thing('kitchen_stove', move(-1.60, .36, 0) @ turn(90), .9); R.thing('kitchen_hood', move(-1.68, .36, 1.72) @ turn(90), .8); pot = R.thing('kitchen_pan', move(-1.46, .50, .955) @ turn(40), .8)
    fl = [lathe([(0, .010), (.02, .013), (.055, .007), (.085, 0)], '#3f8cff', 10, (.5, 0, .9, 0)).at(move(.075 * math.cos(a), .075 * math.sin(a), 0) @ rot('z', math.degrees(a)) @ rot('y', 16)) for a in np.linspace(0, 6.28, 15)[:-1]] + [lathe([(0, .006), (.03, .009), (.10 + .05 * (i % 3), 0)], '#ffae4a', 10, (.5, 0, .9, 0)).at(move(.055 * math.cos(a), .055 * math.sin(a), .03)) for i, a in enumerate(np.linspace(.3, 6.58, 8)[:-1])]
    cloth = Clay((-.16, -.10, -.34), (.16, .10, .05), .006); cloth.cone((-.10, 0, -.02), (.10, 0, -.02), .022, .022, 0); cloth.cone((-.09, 0, -.05), (-.07, .0, -.27), .035, .030, .05); cloth.cone((.09, 0, -.05), (.06, 0, -.24), .035, .030, .05); cloth.cone((0, 0, -.05), (0, .01, -.29), .035, .026, .05); towel = lambda: cloth.skin(lambda p: np.where((np.abs(np.mod(p[:, 2], .07) - .035) < .010)[:, None], rgb('#b8342a'), rgb('#e9e2cf')), (.95, 0, 0, 0), lambda p: .006 * np.sin(p[:, 0] * 90 + p[:, 2] * 8))
    R.add(tube([(-1.44, .10, 1.735), (-1.44, .62, 1.735)], [.006, .006], '#c9ced2', 8, 2, ch), None, 'rail'); burn = V3(-1.46, .24, .965); f = light('POINT', tuple(burn + V3(.03, 0, .16)), 9, '#ff9a4a', shadow_soft_size=.05); f.hide_render = True
    R.two('stove', [R.add(towel(), move(-1.44, .22, 1.74) @ turn(90) @ size(1, .7, 1), 'towel')], [R.add(towel(), move(-1.425, .215, 1.335) @ turn(78) @ rot('y', 14) @ size(1, .7, 1), 'towel'), R.add(join(fl), move(*burn), 'flames'), f], .35)
    # ahead: the shelf and the ball on it
    sz = 1.64; R.add(join([B(.04, 1.62, BK - .26, BK, sz - .028, sz, '#6d4a2e', wd), B(.24, .265, BK - .22, BK, sz - .15, sz - .028, '#4b3220', wd), B(1.40, 1.425, BK - .22, BK, sz - .15, sz - .028, '#4b3220', wd)]), None, 'shelf')
    for i, x in enumerate((.66, .80, .94)): R.add(lathe([(0, .0), (0, .032), (.07, .055), (.13, .05), (.20, .022), (.25, .028), (.29, .02), (.30, 0)], ['#e9e4d6'] * 4 + ['#a8221c'] + ['#e9e4d6'] * 2, 40, gl), move(x, BK - .12 + .02 * (i % 2), sz), 'pin')
    R.thing('grocery_cereal', move(1.16, BK - .12, sz) @ turn(8) @ size(.9)); bb = join([ball((0, 0, 0), .108, '#1a2a52', (.06, 0, 0, 0), 60)] + [ball((-.012 + .026 * math.cos(a), -.1035, .036 + .024 * math.sin(a)), (.0115, .007, .0115), '#020203', flat, 16) for a in (.5, 2.6, 4.7)])
    R.two('ball', [R.add(bb, move(.46, BK - .14, sz + .108), 'ball')], [R.add(bb, move(.045, BK - .165, sz + .104) @ rot('y', -50), 'ball')])
    # right: the knives
    kb = lambda M: [R.thing('kitchen_knife_block', np.array(M) @ size(1.15), 1.2, 'block')]; knife = lambda: join([Part([(0, -.018, 0), (0, .018, 0), (.19, .016, 0), (.235, -.018, 0), (0, -.018, .003), (0, .018, .0015), (.19, .016, .0015), (.235, -.018, .003)], [(0, 1, 2), (0, 2, 3), (4, 6, 5), (4, 7, 6), (0, 4, 5), (0, 5, 1), (1, 5, 6), (1, 6, 2), (2, 6, 7), (2, 7, 3), (3, 7, 4), (3, 4, 0)], rgb('#dfe6ea'), (.10, 1, 0, 0), False), B(-.12, 0, -.016, .016, -.007, .010, '#121214', blk)])
    a = kb(move(1.62, .36, CT) @ turn(-70)); b = kb(move(1.66, .36, CT + .055) @ turn(-90) @ rot('x', 94)); b += [R.add(knife(), np.array(move(x, y, CT + .012 + .012 * i)) @ rot('z', 180 + t) @ rot('y', d) @ size(1.15), 'knife') for i, (x, y, t, d) in enumerate(((1.43, .20, 12, 4), (1.40, .33, -6, 7), (1.44, .47, -20, 3), (1.47, .28, 25, 0)))]; R.two('knives', a, b)
    lamp_(R, 1.0, .25, 2.14, p=44); light('POINT', (.0, 1.31, CT + .30), .55, '#ff6a22', shadow_soft_size=.05); return R


# ------------------------------------------------------------------ the bathroom: teeth
MIRROR = V3(.20, 1.36, 1.165)
def bath():
    R = Set(); CT = .90; shell(R, wallpaper('wall', '#7f9a98', '#6f8a8a', 'plain'), lino('#c4cbc4', '#2c3a40', .20), '#9aa09a'); R.add(tiles(0, 17, '#c2d2cc', '#5f6d69', .152, .076), None, 'tiles'); R.add(join([B(X0, X1, BK - .02, BK, 1.29, 1.315, '#31484c', gl), B(X0, X0 + .02, Y0, BK, 1.29, 1.315, '#31484c', gl), B(X1 - .02, X1, Y0, BK, 1.29, 1.315, '#31484c', gl)]), None, 'line'); window(R, -.42, .28, 1.62, 2.20, power=1.9, glow=20, frost=True)
    # the basin, full to the brim
    R.add(B(-.72, .62, 1.10, BK, CT - .035, CT, '#d9d6cc', (.12, 0, 0, 0)), None, 'top'); o = [B(-.68, .58, 1.15, BK, .10, CT - .035, '#41332a', wd)] + [B(x - .29, x + .29, 1.13, 1.16, .14, .82, '#54433a', wd) for x in (-.36, .26)] + [ball((x, 1.115, .60), .014, '#c9ced2', ch, 16) for x in (-.11, .01)]; R.add(join(o), None, 'cabinet')
    R.add(lathe([(.0, 0), (.0, .10), (.02, .15), (.10, .205), (.125, .215), (.128, .208), (.10, .195), (.03, .13), (.02, 0)], '#e9ebe6', 90, (.08, 0, 0, 0)), move(-.16, 1.38, CT), 'basin'); wet = Nodes('wet'); wet.p.inputs['Base Color'].default_value = (.20, .30, .31, 1); wet.p.inputs['Roughness'].default_value = .02; b_ = wet('Bump'); b_.inputs['Strength'].default_value = .25; b_.inputs['Distance'].default_value = .004; wet.put(b_.inputs['Height'], wet('TexNoise', wet('NewGeometry').outputs['Position'], None, 22., 2.).outputs[0]); wet.L.new(b_.outputs[0], wet.p.inputs['Normal']); R.add(lathe([(.100, 0), (.100, .196), (.098, .196), (.098, 0)], '#ffffff', 80), move(-.16, 1.38, CT), 'water', [wet.m])
    R.add(join([tube([(-.16, 1.64, CT), (-.16, 1.64, CT + .22), (-.16, 1.60, CT + .27), (-.16, 1.52, CT + .275), (-.16, 1.49, CT + .245)], [.019, .017, .016, .015, .014], '#dfe4e6', 24, 8, ch), lathe([(0, .030), (.012, .028), (.016, 0)], '#dfe4e6', 30, ch).at(move(-.16, 1.64, CT))] + [join([lathe([(0, .024), (.04, .016), (.05, .030), (.07, .026), (.075, 0)], '#dfe4e6', 24, ch)]).at(move(-.16 + k * .11, 1.64, CT)) for k in (-1, 1)]), None, 'tap')
    # a shaving mirror: it looks over your shoulder
    n = reflect(MIRROR, (.30, -.55, 1.69), (.0, .58, 1.50)); M = facing(MIRROR, n); R.add(lathe([(0, 0), (.0, .125), (.004, .125), (.004, 0)], '#f2f5f6', 90, (.01, 1, 0, 0), False).at(rot('x', 90)), M, 'mirror'); R.add(join([tube([(.131 * math.cos(a), -.002, .131 * math.sin(a)) for a in np.linspace(0, 2 * np.pi, 60)], [.008] * 60, '#dfe4e6', 12, 2, ch)]), M, 'rim'); f = V3(MIRROR[0] + .01, MIRROR[1] + .04, CT); R.add(join([lathe([(0, .07), (.010, .066), (.016, .012), (.02, 0)], '#dfe4e6', 50, ch).at(move(*f)), tube([f, (f[0], f[1], 1.03), tuple(MIRROR - n * .010 - V3(0, 0, .13))], [.007, .007, .007], '#dfe4e6', 12, 4, ch)]), None, 'foot')
    R.add(join([lathe([(0, .034), (.09, .038), (.092, .034), (.01, .03), (.01, 0)], '#7fa39a', 40, gl)] + [tube([(0, 0, .02), (.02 * k, .01, .17)], [.0045, .0045], c_, 8, 2, (.3, 0, 0, 0)) for k, c_ in ((1, '#d8352c'), (-1.2, '#f2f2ed'))]), move(-.52, 1.50, CT), 'cup'); R.thing('bath_soap', move(.50, 1.52, CT))
    # left: the tub, and the soap
    R.thing('bath_bathtub_claw', move(-1.42, .42, 0) @ turn(90) @ size(1.05), .95); R.add(join([B(-1.9, -1.05, .62, .78, .945, .965, '#8a5f3a', wd), B(-1.16, -1.05, .64, .76, .965, .972, '#8a5f3a', wd)]), None, 'board')
    R.add(tube([(X0, -.55, 2.08), (-1.0, -.55, 2.08), (-.92, -.45, 2.08), (-.92, 1.3, 2.08), (-.92, BK, 2.08)], [.012] * 5, '#c9ced2', 12, 6, ch), None, 'rod'); cu = []
    for y0, y1, k in ((1.30, 1.66, 9), (-.62, -.36, 7)): V = [(-.92 + .035 * math.sin(u * k * 6.28) * (.5 + .5 * t), y0 + (y1 - y0) * u, 2.06 - 1.62 * t) for t in (0, .3, .7, 1) for u in np.linspace(0, 1, 80)]; cu.append(Part(V, [f_ for i in range(3) for j in range(79) for f_ in ((i * 80 + j, i * 80 + j + 1, (i + 1) * 80 + j + 1), (i * 80 + j, (i + 1) * 80 + j + 1, (i + 1) * 80 + j))], rgb('#a9b9a6'), (.6, 0, 0, 0), True))
    R.add(join(cu), None, 'curtain');
    soap = slab(.105, .068, .034, .55, .012, 50); soap.c[:] = rgb('#f07f9c'); soap.m[:] = (.22, 0, 0, 0); p = V3(-.80, .86, .003); streak = Clay((-.40, -.16, -.02), (.40, .16, .02), .005); [streak.egg((x, y, 0), (q, q * .55, .006), .03) for x, y, q in ((0, 0, .11), (-.12, .01, .09), (-.24, -.01, .06), (.08, -.03, .05), (-.32, .01, .03))]
    R.two('soap', [R.add(soap, move(-1.10, .70, .972) @ turn(20) @ size(1.25), 'soap')], [R.add(soap, np.array(move(*p)) @ turn(35) @ size(1.5), 'soap'), R.add(streak.skin('#dfe9ea', (.03, 0, 0, 0)), np.array(move(*p)) @ turn(-10), 'streak', [wet.m])], .02)
    # ahead: the hair dryer
    dry = join([lathe([(-.10, .030), (-.098, .036), (-.03, .044), (.05, .040), (.105, .030), (.15, .028), (.15, .022), (.10, .02), (.10, 0)], ['#c9452f'] * 4 + ['#1c1c1f'] * 4, 40, gl).at(rot('y', -90)), lathe([(-.10, 0), (-.101, .030), (-.104, .012), (-.104, 0)], '#1c1c1f', 30, gl).at(rot('y', -90)), tube([(.02, 0, -.02), (.035, 0, -.09), (.045, 0, -.16)], [.020, .019, .017], '#c9452f', 20, 5, gl), B(.018, .030, -.010, .010, -.09, -.05, '#f2e2bd', gl)]); K = 1.25; hold = lambda M: (np.array(M) @ np.array([.045 * K, 0, -.16 * K, 1]))[:3]; cord = lambda a, q: tube([tuple(hold(a))] + q, [.0045] * (len(q) + 1), '#1c1c1f', 8, 8, gl)
    R.add(join([B(.42, 1.02, BK - .17, BK, 1.50, 1.522, '#54433a', wd), B(.50, .52, BK - .14, BK, 1.42, 1.50, '#3a2d26', wd), B(.92, .94, BK - .14, BK, 1.42, 1.50, '#3a2d26', wd), B(.70, .79, BK - .022, BK - .010, 1.10, 1.24, '#e6e2d4', gl), B(.723, .767, BK - .055, BK - .02, 1.14, 1.18, '#1c1c1f', gl)]), None, 'shelf'); A = np.array(move(.66, BK - .09, 1.566)) @ rot('x', -84) @ size(K); Z = np.array(move(-.10, 1.40, 1.33)) @ rot('z', 12) @ rot('y', 168) @ size(K);
    R.two('dryer', [R.add(dry, A, 'dryer'), R.add(cord(A, [(.86, BK - .03, 1.535), (1.05, BK - .05, 1.50), (1.04, BK - .05, 1.28), (.88, BK - .06, 1.13), (.746, BK - .065, 1.16)]), None, 'cord')], [R.add(dry, Z, 'dryer'), R.add(cord(Z, [(-.06, 1.44, 1.62), (.16, BK - .12, 1.72), (.44, BK - .17, 1.55), (.50, BK - .17, 1.45), (.64, BK - .10, 1.25), (.746, BK - .065, 1.16)]), None, 'cord')], .03)
    # right: the cabinet on the wall
    cab = Part(*[getattr(thing('bath_medicine_cabinet'), q) for q in 'vfcms']); R.thing('bath_toilet', move(1.58, .42, 0) @ turn(-90) @ size(1.05), .95); R.thing('bath_towel_rack', move(1.93, -.55, 1.15) @ turn(-90), .8); jar = lambda x, y, z, c_, h=.10, r=.026: lathe([(0, 0), (0, r), (h * .75, r), (h * .8, r * .6), (h, r * .6), (h, 0)], [c_] * 4 + ['#f2f2ed'] * 2, 24, gl).at(move(x, y, z))
    cabs = lambda M: R.add(cab, np.array(M) @ size(1.25), 'cabinet'); R.add(join([ball((1.935, .25, 2.26), .010, '#c9ced2', ch, 12)]), None, 'screw')
    R.two('cabinet', [cabs(move(1.86, .42, 1.50) @ turn(-90))], [cabs(move(1.82, .28, 2.26) @ rot('y', -7) @ rot('x', 33) @ move(0, .14, -.76) @ turn(-90)), R.add(join([jar(1.66, .33, .84, '#b06a22'), jar(1.60, .52, .84, '#3f8a8a', .08, .03), jar(0, 0, 0, '#b06a22', .11).at(move(1.30, .30, .03) @ turn(40) @ rot('x', 90))]), None, 'jars')], .03)
    lamp_(R, .75, .35, 2.14, '#ffe0b0', 34, '#dfe4da'); return R


# ------------------------------------------------------------------ the bedroom: clothes
SCREEN = V3(.13, 1.30, 1.17)
def bed():
    R = Set(); shell(R, wallpaper('wall', '#77586a', '#6a4d60', 'stripe'), boards('#7d5a3c', 2), '#8d8a8a', '#cfc8ba'); window(R, .72, 1.55, 1.10, 2.10, glow=30); R.thing('decor_rug', move(-.1, .2, .001) @ size(1.05), .7)
    for k, x in ((-1, .50), (1, 1.72)): V = [(x + (u - .5) * .30 + .01 * math.sin(t * 5), BK - .10 + .030 * math.sin(u * 5 * 6.28), 2.32 - 1.9 * t) for t in (0, .3, .7, 1) for u in np.linspace(0, 1, 70)]; R.add(Part(V, [f_ for i in range(3) for j in range(69) for f_ in ((i * 70 + j, (i + 1) * 70 + j + 1, i * 70 + j + 1), (i * 70 + j, (i + 1) * 70 + j, (i + 1) * 70 + j + 1))], rgb('#4a5f6b'), (.9, 0, 0, 0), True), None, 'curtain')
    R.add(tube([(.28, BK - .10, 2.34), (1.9, BK - .10, 2.34)], [.014, .014], '#5a3a22', 12, 2, wd), None, 'rod')
    # the set on the chest of drawers, switched off
    R.thing('storage_dresser', move(-.12, 1.40, 0) @ size(1.1, 1, 1), .8); ct = .88; eye = (.0, .50, 1.50); n = reflect(SCREEN, (.33, -.62, 1.69), eye); M = facing(SCREEN, n); R.add(join([B(-.30, .30, .012, .30, -.235, .235, '#5b3a24', (.35, 0, 0, 0)), B(-.275, .275, .004, .02, -.215, .215, '#1a1512', gl), B(.165, .262, -.004, .01, -.20, .20, '#a79f8c', (.3, 0, 0, 0))] + [lathe([(0, .028), (.014, .024), (.016, 0)], '#2a2622', 30, gl).at(move(.213, -.004, z) @ rot('x', 90)) for z in (.13, .05)] + [B(.18, .246, -.006, 0, -.17 + i * .022, -.158 + i * .022, '#3a342c', flat) for i in range(6)] + [tube([(0, .15, .235), (k * .28, .22, .60)], [.004, .003], '#c9ced2', 8, 2, ch) for k in (-1, 1)]), M, 'set')
    nn = 26; V = []; 
    for j in range(nn):
        for i in range(nn): a, b = i / (nn - 1) * 2 - 1, j / (nn - 1) * 2 - 1; q = (1 - .05 * b * b, 1 - .05 * a * a); V.append((-.055 + a * .205 * q[0], -.004 - .016 * (1 - a * a) * (1 - b * b), b * .185 * q[1]))
    R.add(Part(V, [f_ for j in range(nn - 1) for i in range(nn - 1) for f_ in ((j * nn + i, j * nn + i + 1, (j + 1) * nn + i + 1), (j * nn + i, (j + 1) * nn + i + 1, (j + 1) * nn + i))], rgb('#5d6a68'), (.035, 1, 0, 0), True), M, 'screen'); R.add(B(SCREEN[0] - .29, SCREEN[0] + .33, 1.34, 1.60, ct, SCREEN[2] - .225, '#2a2018', wd), None, 'foot'); R.thing('decor_photo_frame', move(-.52, 1.46, ct) @ turn(14), .9); R.thing('device_clock_alarm', move(-.34, 1.28, ct) @ turn(10) @ size(.9), .9)
    # left: the case on the wardrobe
    R.thing('storage_wardrobe', move(-1.60, .36, 0) @ turn(90), 1.0); cs = thing('storage_suitcase'); cs = Part(cs.v, cs.f, cs.c, cs.m, cs.s).at(move(0, 0, -.5)); lie = rot('x', 90)
    R.two('case', [R.add(cs, np.array(move(-1.66, .36, 2.19)) @ turn(0) @ rot('x', 90) @ size(.95, .95, .95), 'case')], [R.add(cs, np.array(move(-1.24, .33, 2.15)) @ rot('y', 21) @ rot('z', 76) @ rot('x', 90) @ size(.95), 'case')], .03)
    # ahead and up: the fan
    fan = thing('decor_ceiling_fan'); fan = Part(fan.v, fan.f, fan.c, fan.m, fan.s).at(move(0, 0, -.43)); F = V3(-.15, .95, TOP_); wires = [tube([(-.15, .95, TOP_), (-.15 + .03 * k, .95, 2.52), (-.19 + .03 * k, .93 + .01 * k, 2.46), (-.17 + .015 * k, .93, 2.415)], [.005] * 4, c_, 8, 6, gl) for k, c_ in ((-1, '#c9302a'), (0, '#e9e2cf'), (1, '#20242a'))]
    R.two('fan', [R.add(fan, move(*F) @ turn(12) @ size(.85, .85, 1), 'fan')], [R.add(fan, np.array(move(-.17, .93, 2.43)) @ rot('y', 24) @ rot('x', -14) @ turn(20) @ size(.85, .85, 1), 'fan'), R.add(join(wires + [lathe([(0, .05), (-.02, .052), (-.02, 0)], '#3a2d26', 24, flat).at(move(-.15, .95, TOP_))]), None, 'wires')], .05)
    # right: the lamp by the bed
    R.thing('bed_single', move(1.36, -.55, 0), .8); R.thing('storage_nightstand', move(1.62, .78, 0) @ turn(-90), .8); lp = thing('lamp_table'); on = Part(lp.v, lp.f, lp.c, lp.m.copy(), lp.s); a = np.array(move(1.60, .78, .64)); b = np.array(move(1.30, .36, .66)) @ turn(-25) @ rot('x', 84) @ move(0, 0, -.35); la = light('POINT', (1.60, .78, 1.00), 7, '#ffc07a', shadow_soft_size=.10); lb = light('POINT', (1.27, .30, .86), 8, '#ff8a3a', shadow_soft_size=.08)
    R.two('lamp', [R.add(on, a, 'lamp'), la], [R.add(on, b, 'lamp'), lb, R.add(spill(1.30, .24, .622, .26, .20, 4, '#2a150c', flat), None, 'scorch')], .45)
    light('AREA', (.3, -1.2, 2.45), 28, '#ffc48a', (0, .9, .9), size=.5).visible_glossy = False; return R


# ------------------------------------------------------------------ the hall: keys, and out
TRAY = V3(.17, 1.52, 1.06)
def hall():
    R = Set(); shell(R, wallpaper('wall', '#54695a', '#62786a', 'flower'), boards('#5d4230', 5, .11), '#8d928a', '#3f2c20', '#4a3426'); R.thing('decor_rug', move(.0, .35, .001) @ turn(90) @ size(1.05, .85, 1), .75)
    # a table, a bowl with the keys, a tray that shines
    T = .84; R.add(join([B(-.62, .62, 1.28, BK - .02, T - .035, T, '#5a3520', (.22, 0, 0, 0)), B(-.56, .56, 1.32, BK - .04, T - .14, T - .035, '#4c2c1a', wd)] + [tube([(x, y, 0), (x, y, .25), (x, y, T - .14)], [.016, .020, .028], '#4c2c1a', 16, 6, wd) for x in (-.54, .54) for y in (1.34, BK - .07)] + [ball((0, 1.31, T - .09), .012, '#c9a24a', ch, 14)]), None, 'table'); bowl = V3(-.10, 1.44, T)
    R.add(lathe([(0, 0), (0, .05), (.012, .05), (.02, .06), (.06, .125), (.075, .135), (.077, .130), (.06, .118), (.025, .06), (.022, 0)], '#3f6f86', 70, (.10, 0, 0, 0)), move(*bowl), 'bowl'); R.add(join([ball((-.03, .02, .045), (.045, .04, .02), '#e9e2cf', gl, 20), ball((.04, .03, .05), .020, '#c98a2a', gl, 16), lathe([(0, 0), (0, .012), (.003, .012), (.003, 0)], '#c9a24a', 20, ch).at(move(.06, -.02, .055) @ rot('x', 30)), lathe([(0, 0), (0, .012), (.003, .012), (.003, 0)], '#b9bec2', 20, ch).at(move(-.06, -.03, .055) @ rot('x', -20))]), move(*bowl), 'stuff')
    eye = (.0, .55, 1.50); n = reflect(TRAY, (.30, -.60, 1.68), eye); M = facing(TRAY, n); R.add(lathe([(0, 0), (.0, .185), (.004, .190), (.004, 0)], '#dfe2e2', 100, (.02, 1, 0, 0), False).at(rot('x', 90) @ size(1, 1, 1)), M, 'tray'); R.add(join([tube([(.198 * math.cos(a), -.006, .198 * math.sin(a)) for a in np.linspace(0, 2 * np.pi, 72)], [.011] * 72, '#d6d2c2', 12, 2, (.16, 1, 0, 0))] + [ball((.198 * math.cos(a), -.010, .198 * math.sin(a)), .013, '#d6d2c2', (.16, 1, 0, 0), 12) for a in np.linspace(0, 2 * np.pi, 25)[:-1]]), M, 'rim'); R.thing('book_stack', move(-.42, 1.50, T) @ turn(12) @ size(.8), .8)
    # right ahead: the way out
    R.add(thing('room_door').at(move(-.48, 0, 0)), move(1.28, BK - .03, 0), 'door'); R.add(B(.88, 1.68, BK - .03, BK, 2.10, 2.36, '#86a9c4', (.3, 0, .8, 0)), None, 'light'); R.add(join([B(.84, 1.72, BK - .05, BK, 2.06, 2.10, '#3f2c20', wd), B(.84, 1.72, BK - .05, BK, 2.36, 2.40, '#3f2c20', wd), B(1.26, 1.30, BK - .05, BK, 2.10, 2.36, '#3f2c20', wd)]), None, 'frame'); light('AREA', (1.28, BK - .15, 2.2), 24, '#8fb8dc', (.4, -.4, .6), size=.7).visible_glossy = False; R.thing('decor_door_mat', move(1.28, 1.05, .002), .7)
    # left: stairs, a shoe rack and a skate
    for i in range(9): R.add(B(-1.93, -1.06, -2.33, .32 - .25 * i, .185 * i, .185 * (i + 1) - .025, '#cfc8ba', wd), None, 'riser'); R.add(B(-1.93, -1.04, -2.33, .35 - .25 * i, .185 * (i + 1) - .025, .185 * (i + 1), '#5d4230', (.3, 0, 0, 0)), None, 'step')
    R.add(join([tube([(-1.05, .26, .18), (-1.05, .26, 1.10)], [.030, .026], '#4a2c1a', 16, 3, wd), ball((-1.05, .26, 1.14), .045, '#4a2c1a', wd, 24), tube([(-1.05, .26, 1.06), (-1.05, -1.95, 2.72)], [.024, .024], '#4a2c1a', 14, 2, wd)] + [tube([(-1.05, .14 - i * .125, .185 * (1 + i // 2)), (-1.05, .14 - i * .125, 1.06 + (.12 + i * .125) * .751)], [.011, .011], '#cfc8ba', 10, 2, wd) for i in range(15)]), None, 'rail')
    R.thing('storage_shoe_rack', move(-1.45, 1.50, 0), .8); sk = Part(*[getattr(thing('shoe_roller_skate'), q) for q in 'vfcms']).at(move(0, 0, .55)); sk.c = sk.c * .95
    R.two('skate', [R.add(sk, move(-1.62, 1.44, .765) @ turn(70) @ size(1.5), 'skate'), R.add(sk, move(-1.32, 1.44, .765) @ turn(80) @ size(1.5), 'skate')], [R.add(sk, move(-1.62, 1.44, .765) @ turn(70) @ size(1.5), 'skate'), R.add(sk, move(-.72, .86, .01) @ turn(62) @ size(1.6), 'skate')], .03)
    # ahead: two swords on the wall
    sh = V3(-.02, BK - .05, 1.86); sw = Part(*[getattr(thing('greatsword_steel'), q) for q in 'vfcms']).at(move(0, 0, -.55)); sd = Part(*[getattr(thing('shield_round_bronze'), q) for q in 'vfcms']); c0 = (sd.v.min(0) + sd.v.max(0)) / 2; sd = sd.at(move(*-c0)); R.add(sd, np.array(move(*(sh + V3(0, -.05, 0)))) @ size(.42 / np.ptp(sd.v[:, 0])), 'shield'); cross = lambda a, d=0: R.add(sw, np.array(move(sh[0], sh[1] + d, sh[2])) @ rot('y', a) @ size(.66), 'sword'); R.add(ball((sh[0] - .33, sh[1] + .02, sh[2] + .30), .014, '#c9a24a', ch, 14), None, 'nail')
    R.two('sword', [cross(133), cross(-133, .02)], [cross(-133, .02), R.add(sw, np.array(move(sh[0] - .33, sh[1] - .035, sh[2] - .045)) @ rot('y', 174) @ size(.66), 'sword')], .03)
    # right: the clock
    R.two('clock', [R.thing('decor_clock_grandfather', move(1.74, .38, 0) @ turn(-90) @ size(1.05), .85)], [R.thing('decor_clock_grandfather', move(1.58, .38, 0) @ rot('y', -17) @ move(.16, 0, 0) @ turn(-90) @ size(1.05), .85)], .05)
    lamp_(R, .30, .10, 2.16, '#ffb76a', 46, '#a98a4a'); return R


ROOMS = {'kitchen': kitchen, 'bath': bath, 'bed': bed, 'hall': hall}
# ------------------------------------------------------------------ taking the pictures
def eyes():
    sc = bpy.context.scene; cd = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', cd); sc.collection.objects.link(o); sc.camera = o; o.location = EYE; o.rotation_euler = (math.pi / 2, 0, 0); cd.type = 'PANO'; p = cd if hasattr(cd, 'panorama_type') else cd.cycles
    p.panorama_type = 'EQUIRECTANGULAR'; p.longitude_min, p.longitude_max = [math.radians(q) for q in (-LON, LON)]; p.latitude_min, p.latitude_max = [math.radians(q) for q in LAT]; sc.render.resolution_x, sc.render.resolution_y = W, H


def shoot(name, n, k=1, box=None):
    s = S.setup(k, n); s.render.use_persistent_data = True; r = s.render; w, h = r.resolution_x, r.resolution_y; r.use_border = r.use_crop_to_border = box is not None
    if box: r.border_min_x, r.border_max_x = (box[0] + .25) / w, (box[2] + .25) / w; r.border_min_y, r.border_max_y = (h - box[3] + .25) / h, (h - box[1] + .25) / h; json.dump(box, open(os.path.join(DIR, name + '.json'), 'w'))
    r.image_settings.file_format = 'OPEN_EXR'; r.image_settings.color_depth = '16'; r.filepath = os.path.join(DIR, name + '.exr'); t = time.time(); bpy.ops.render.render(write_still=True); print(name, round(time.time() - t), 's', box or '', flush=True)


def world(o): return np.array([o.matrix_world @ v.co for v in o.data.vertices]) if o.type == 'MESH' else None
def pano(P): d = P - EYE; lon, lat = np.degrees(np.arctan2(d[:, 0], d[:, 1])), np.degrees(np.arctan2(d[:, 2], np.hypot(d[:, 0], d[:, 1]))); return (lon + LON) / (2 * LON) * W, (LAT[1] - lat) / (LAT[1] - LAT[0]) * H
def flatly(P):
    sc = bpy.context.scene; M = np.array(sc.camera.matrix_world.inverted()); q = P @ M[:3, :3].T + M[:3, 3]; f = .5 / math.tan(sc.camera.data.angle / 2) * sc.render.resolution_x; z = np.maximum(-q[:, 2], .05); return sc.render.resolution_x / 2 + q[:, 0] / z * f, sc.render.resolution_y / 2 - q[:, 1] / z * f
def around(objs, to, more=0., size_=None):
    """The part of the picture that these are in, and where each of them is."""
    w, h = size_; bpy.context.view_layer.update(); o = [to(p) for p in map(world, objs) if p is not None]; u, v = np.concatenate([q[0] for q in o]), np.concatenate([q[1] for q in o]); m = 40 + more * w * .12; return [int(max(0, u.min() - m)) // 2 * 2, int(max(0, v.min() - m)) // 2 * 2, int(min(w, u.max() + m)) // 2 * 2, int(min(h, v.max() + m * 1.3)) // 2 * 2]


def spots(R, to, name, size_):
    """For index.html: where each thing is, before and after."""
    o = {}
    for t, (a, b, _) in R.things.items():
        o[t] = [[round(float(q)) for q in (u.min(), v.min(), u.max(), v.max())] for u, v in (to(world(s)) for s in (a[-1] if a[-1].type == 'MESH' else a[0], next(x for x in (b if t != 'skate' else b[1:]) if x.type == 'MESH')))]
    json.dump({'size': size_, 'things': o}, open(os.path.join(DIR, name + '-spots.json'), 'w'))


def room_(name, n, k):
    R = ROOMS[name](); eyes(); bpy.context.view_layer.update(); spots(R, pano, name + '-room', [W, H]); shoot(f'{name}-room', n, k)
    for t, (a, b, more) in R.things.items(): R.nudge(t); shoot(f'{name}-room-{t}', n, k, around(a + b, pano, more, (W, H))); R.nudge(t, False)


LOOKS = {-1: 52, 0: 4, 1: -52}  # which way you face, as seen by Death
def death(name, n, k):
    R = ROOMS[name](); [setattr(o, 'hide_render', True) for o in bpy.context.scene.objects if 'fridge' in o.name]; camera((.0, -2.26, 2.46), (0, .75, .98), 86, res=(1600, 900)); bpy.context.scene.camera.data.clip_start = .05; bpy.context.view_layer.update(); spots(R, flatly, name + '-death', [1600, 900]); shoot(f'{name}-death', n, k)
    for t, (a, b, more) in R.things.items(): R.nudge(t); shoot(f'{name}-death-{t}', n, k, around(a + b, flatly, more, (1600, 900))); R.nudge(t, False)
    for q, a in {**LOOKS, 'work': 0}.items(): o = R.add(human(YOU_, 'toast' if q == 'work' else 'look'), np.array(move(0, EYE[1] + (1.0 if q == 'work' else 0), 0)) @ turn(180 + a), 'you'); shoot(f'{name}-death-you{q}', n, k, around([o], flatly, .1, (1600, 900))); bpy.data.objects.remove(o)


def cuffs(*pairs):
    o = []
    for w_, d_ in pairs: d_ = V3(*d_) / np.linalg.norm(d_); c_ = lathe([(.006, .0300), (.009, .0340), (.005, .0385), (-.045, .0420), (-.110, .0480), (-.118, .0460), (-.118, .040), (-.05, .034), (-.05, 0)], ['#2561b4'] * 2 + ['#2f78d6'] * 2 + ['#2561b4'] + ['#122a4e'] * 3, 120, (.85, 0, 0, 0)); a = np.arctan2(c_.v[:, 1], c_.v[:, 0]); c_.v = c_.v * (1 + .010 * np.sin(a * 30))[:, None] ** V3(1, 1, 0); M_ = np.eye(4); M_[:3, :3] = np.stack([*frame((0, 0, 0), np.cross(d_, V3(0, 0, 1)), d_)[0].T], 1); o.append(c_.at(np.array(move(*w_)) @ M_))
    return join(o)


SK = dict(big=.98, paint='#d9a27e', m=(.46, 0, 0, 0), step=.0015, nails='#ecc3a6')
def close(name, n, k):
    """What you're doing, and the same with somebody behind you."""
    R = ROOMS[name](); add = R.add; fist = ((.62, .8, .5), (.58, .8, .5), (.50, .72, .45), (.34, .55, .35)); loose = ((.30, .45, .3), (.26, .42, .3), (.22, .40, .3), (.20, .34, .25))
    def held(w, d, back, left, curl, thumb, spread, at=None):
        h = hand(w, d, back, left, curl, thumb, spread, **SK); g = V3(0, 0, 0) if at is None else V3(*at) - hand.grip; return h.at(move(*g)), V3(*w) + g
    if name == 'kitchen':
        cam = ((0, .54, 1.42), (.0, 1.36, 1.125), 64, -1.5); who, face = (.13, -.10, .02), (.75, .37, 1.9); ld = V3(.62, .62, .05); L_, lw = held(V3(-.235, 1.105, 1.025), ld, (-.35, .30, .90), True, loose, (.45, .35, .2), .10)
        tip = (TOAST @ np.array([.055, -.044, .212, 1]))[:3]; u = V3(.42, -.50, .62); u /= np.linalg.norm(u); rd = V3(-.62, .62, -.18); rh, rw = held(V3(0, 0, 0), rd, (.30, .05, .95), False, fist, (.30, .55, .25), .04, tip + u * .215); rw = rw
        add(join([tube([tip - V3(0, 0, .012), tip + u * .02, tip + u * .08, tip + u * .135, tip + u * .15], [(.002, .006), (.0022, .0095), (.0022, .0100), (.0024, .0085), (.004, .005)], '#dfe4e6', 16, 6, (.10, 1, 0, 0)), tube([tip + u * .15, tip + u * .17, tip + u * .22, tip + u * .275, tip + u * .285], [.0055, .0085, .0095, .0090, .005], '#e6dcc0', 18, 5, (.25, 0, 0, 0))]), None, 'knife')
    if name == 'bath':
        cam = ((0, .58, 1.50), (.03, 1.36, 1.09), 62, 1); who, face = (.30, -.55, .02), (.9, -.05, 1.95); ld = V3(.50, .70, .25); tb = V3(-.155, 1.02, 1.215); tp = V3(.25, 1.10, 1.045); u = V3(.95, .18, .20); u /= np.linalg.norm(u); L_, lw = held(V3(0, 0, 0), ld, (-.55, .05, .85), True, fist, (.30, .5, .25), .04, tb - u * .04); rd = V3(-.62, .55, .10); rh, rw = held(V3(0, 0, 0), rd, (.35, .25, .90), False, fist, (.25, .5, .3), .04, tp + V3(.05, 0, .01))
        add(join([tube([tb - u * .10, tb - u * .03, tb + u * .05, tb + u * .085, tb + u * .115], [.0050, .0062, .0040, .0055, .0050], '#d8352c', 14, 7, gl)] + [tube([tb + u * (.083 + .0055 * i) + V3(0, k_ * .003, .004), tb + u * (.083 + .0055 * i) + V3(0, k_ * .003, .017)], [.0017, .0019], '#f4f6f6' if i % 2 else '#8fc0e6', 6, 2, (.7, 0, 0, 0)) for i in range(6) for k_ in (-1, 0, 1)] + [ball(tuple(tb + u * .098 + V3(0, 0, .021)), (.013, .006, .006), '#e9f6f2', gl, 16)]), None, 'brush'); v = V3(-.72, -.12, -.20); v /= np.linalg.norm(v); add(join([tube([tp - v * .09, tp - v * .085, tp - v * .02, tp + v * .035, tp + v * .045], [(.003, .024), (.004, .024), (.015, .021), (.016, .016), (.008, .008)], '#2f9a8a', 24, 7, (.25, 0, 0, 0)), tube([tp + v * .045, tp + v * .058], [.0065, .006], '#f2f2ed', 16, 2, gl)]), None, 'paste')
    if name == 'bed':
        cam = ((0, .50, 1.50), (.03, 1.25, 1.12), 62, -1); who, face = (.33, -.62, .02), (1.0, -.1, 1.9); ld = V3(.45, .80, .10); L_, lw = held(V3(-.190, .905, 1.170), ld, (-.35, -.10, .93), True, ((.10, .18, .12), (.08, .16, .12), (.10, .18, .14), (.14, .22, .16)), (.35, .25, .15), .09); wr = lw + ld / np.linalg.norm(ld) * .012; rd = V3(-.80, .36, .02); rh, rw = held(V3(0, 0, 0), rd, (.30, .30, .90), False, ((.50, .7, .4), (.46, .66, .4), (.36, .55, .3), (.24, .42, .25)), (.25, .45, .3), .05, wr + V3(.065, .0, .018))
        add(join([tube([tuple(wr + V3(.040 * math.cos(a), 0, .034 * math.sin(a)) @ frame((0, 0, 0), ld, (0, 0, 1))[0].T * 1.0) for a in np.linspace(0, 2 * np.pi, 40)], [(.011, .0025)] * 40, '#3a2418', 10, 2, (.5, 0, 0, 0)), lathe([(0, 0), (0, .021), (.008, .021), (.009, .018), (.009, 0)], ['#c9a24a'] * 3 + ['#f4efe2'] * 2, 40, (.15, .6, 0, 0)).at(move(*(wr + V3(-.012, 0, .036))) @ rot('y', -20))]), None, 'watch')
    if name == 'hall':
        cam = ((0, .55, 1.50), (.02, 1.45, 1.02), 62, 1); who, face = (.30, -.60, .02), (.95, -.1, 1.95); ld = V3(.58, .58, -.42); g = V3(-.09, 1.36, 1.045); L_, lw = held(V3(0, 0, 0), ld, (-.25, .45, .85), True, ((.60, .7, .4), (.55, .7, .4), (.42, .62, .35), (.28, .5, .3)), (.25, .5, .25), .04, g); rd = V3(-.45, .75, -.20); rh, rw = held(V3(.37, 1.10, .965), rd, (.30, .28, .92), False, loose, (.45, .35, .2), .12)
        ky = lambda M, c_='#d6b45a': join([tube([(.017 * math.cos(a), 0, .017 * math.sin(a) - .017) for a in np.linspace(0, 2 * np.pi, 24)], [.0042] * 24, c_, 10, 2, (.3, .4, 0, 0)), B(-.0045, .0045, -.0015, .0015, -.088, -.034, c_, (.3, .4, 0, 0)), B(.0045, .016, -.0015, .0015, -.086, -.078, c_, (.3, .4, 0, 0)), B(.0045, .013, -.0015, .0015, -.072, -.064, c_, (.3, .4, 0, 0))]).at(size(1.25)).at(M); add(join([tube([tuple(g + V3(.016 * math.cos(a), .002, .016 * math.sin(a) - .014)) for a in np.linspace(0, 2 * np.pi, 30)], [.0016] * 30, '#dfe4e6', 8, 2, ch), ky(move(*(g + V3(0, 0, -.027))) @ rot('y', 12)), ky(move(*(g + V3(.004, .004, -.027))) @ rot('y', -24) @ turn(30), '#c9ced2'), ky(move(*(g + V3(-.004, -.003, -.026))) @ rot('y', 38) @ turn(-40), '#a8763a')]), None, 'keys')
    add(join([L_, rh]), None, 'you', [skinny()]); add(cuffs((lw, ld), (rw, rd)), None, 'cuffs'); camera(*cam); c = bpy.context.scene.camera; c.data.clip_start = .02; c.data.dof.use_dof = True; c.data.dof.focus_distance = float(np.linalg.norm(V3(*cam[1]) - V3(*cam[0]))); c.data.dof.aperture_fstop = 7.
    shoot(f'{name}-close', n, k)
    d = add(reaper(), np.array(move(*who)) @ turn(180 + math.degrees(math.atan2(-(0 - who[0]), 1.3 - who[1])) * .6), 'death'); d.visible_diffuse = d.visible_shadow = False; l = light('AREA', face, {'bed': 30, 'hall': 9}.get(name, 11), '#ffcf9c', (who[0], who[1] + .05, 1.68), size=.25); l.visible_glossy = False
    P = {'kitchen': (0, 1.21, 1.04, .22), 'bath': (*MIRROR, .15), 'bed': (*SCREEN, .28), 'hall': (*TRAY, .22)}[name]; bpy.context.view_layer.update(); u, v = flatly(np.array([[P[0] + a * P[3], P[1], P[2] + b * P[3]] for a in (-1, 1) for b in (-1, 1)])); b = [int(max(0, u.min())) // 2 * 2, int(max(0, v.min())) // 2 * 2, int(min(1920, u.max())) // 2 * 2, int(min(1080, v.max())) // 2 * 2]; shoot(f'{name}-close-death', n, k, b)


def paw(n, k):
    """Death's own hand, to point with: still, and giving something a push."""
    for i, (rx, d) in enumerate(((0, 0), (14, .0))):
        new(); sky('#8fa6c0', .25); R = Room([material('all')]); bpy.context.scene.render.film_transparent = True; c_ = ((.62 - .05 * i, .5, .3), (.55, .5, .3), (.42, .45, .3), (.02 + .06 * i, .06 + .10 * i, .04 + .08 * i)); R.add(deaths((0, 0, 0), (-.52, .30, .62), (.55, -.45, .70), 1.0, '#d8cfb4', '#15141a', 1.1, curl=c_), None, 'hand'); camera((0, -1.2, 0), (.085, 0, -.125), 20, res=(900, 900)); light('AREA', (-.7, -.7, .5), 9, '#9cc4ea', (.05, 0, -.1), size=.3); light('AREA', (.6, -.5, .4), 7, '#ffc48a', (.05, 0, -.1), size=.3); bpy.context.view_layer.update(); u, v = flatly(np.zeros((1, 3))); s = S.setup(k, n); s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_mode = 'RGBA'; s.render.filepath = os.path.join(DIR, f'hand{i}.png'); bpy.ops.render.render(write_still=True); json.dump([float(u[0]), float(v[0])], open(os.path.join(DIR, f'hand{i}.json'), 'w')); print('hand', i, u, v, flush=True)


POSES['look'] = {**arms((R3(('x', -4), ('y', 8)), R3(('x', -14))), (R3(('x', -4), ('y', -8)), R3(('x', -14))))}
if __name__ == '__main__':
    a = sys.argv[1:]; n = int(a[2]) if len(a) > 2 else 24; k = float(a[3]) if len(a) > 3 else 1
    if a[0] == 'hand': paw(48, 1)
    else:
        new(); sky('#1b2c3c', .30)
        for q in a[1].split(','): {'room': room_, 'close': close, 'death': death}[q](a[0], n, k); len(a[1].split(',')) > 1 and (new(), sky('#1b2c3c', .30))
