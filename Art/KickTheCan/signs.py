"""The scoreboard of Kick the Can: every number, word and button of it, out of the mockup's clay (clay() in Art/KickTheCan/source/kids.py) and photographed.

    python3 signs.py [samples]   ->  Assets/Resources/KickTheCan/Signs.png, and SignsList.txt with where on it each one is

A line of that list: name, x, y (from the top), width and height, all in points of a screen with 1080 lines. TinSigns.cs reads it. What's white in here gets a colour in the game.
Needs shapely.
"""
import math, os, random, sys
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(HERE, '..', '..', 'Art', 'KickTheCan', 'source')); SAMPLES = int(sys.argv[1]) if len(sys.argv) > 1 else 64; sys.argv = sys.argv[:1]
import numpy as np
from PIL import Image, ImageFilter
from kids import *
from shapely.geometry import Polygon
from shapely.ops import unary_union
import bpy
MADE = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'KickTheCan'); FINE = 1.5; WIDE = 1024; EDGE = 14
clear(); STYLE[0] = clay; rnd = random.Random(3)
RED, BLUE, GREEN, GREY, CREAM, DARK, WHITE = 'd8291e', '2458cf', '3f9a4c', '8f8d8a', 'e9e2d2', '2a211c', 'f8f4ea'


def wobbly(w, h, r, n=9, by=.012):
    """A rectangle with round corners, cut out by hand."""
    p = []
    for cx, cy, a0 in ((w / 2 - r, h / 2 - r, 0), (-w / 2 + r, h / 2 - r, 90), (-w / 2 + r, -h / 2 + r, 180), (w / 2 - r, -h / 2 + r, 270)): p += [(cx + r * math.cos(math.radians(a0 + 90 * i / n)), cy + r * math.sin(math.radians(a0 + 90 * i / n))) for i in range(n + 1)]
    q = []
    for i, (x, y) in enumerate(p):
        X, Y = p[(i + 1) % len(p)]; m = max(1, round(math.hypot(X - x, Y - y) / .16)); q += [(x + (X - x) * k / m, y + (Y - y) * k / m) for k in range(m)]
    a, b = rnd.uniform(0, 6), rnd.uniform(0, 6); return [(x + by * (math.sin(y * 2.3 + a) + .6 * math.sin(y * 5.1 + b)), y + by * (math.sin(x * 2.1 + b) + .6 * math.sin(x * 4.7 + a))) for x, y in q]


def cut(pts, y, deep, c, bevel=.05, holes=(), rot=0): return poly(pts, deep, M(c), (0, y, 0), (0, rot, 0), bevel=bevel, holes=holes)


def word(t, size, y, c, deep=.12, bevel=.028, rot=0, flat_=False):
    o = bpy.data.curves.new('t', 'FONT'); o.body = t; o.size = size; o.font = bpy.data.fonts.load(F + 'Bangers-Regular.ttf', check_existing=True); o.align_x = o.align_y = 'CENTER'; o.resolution_u = 6; o.space_character = 1.07
    if flat_: return o
    o.extrude = deep / 2; o.bevel_depth = bevel; o.bevel_resolution = 3; o.offset = -bevel * .5
    return add(o, M(c), (0, y, 0), (90, rot, 0))


def frame(c, w, h, inside, thick=.2):
    cut(wobbly(w, h, .10), 0, .26, c, .06, holes=[wobbly(inside[0], inside[1], .05)[::-1]], rot=0); cut(wobbly(inside[0] + .1, inside[1] + .1, .04), .07, .10, CREAM, .02)


def plaque(c):
    with at((0, 0, 0), (0, -3 if c == RED else 3, 0)): frame(c, 2.62, 1.62, (2.02, 1.04))
def clock():
    cut([(x * .86, y * .84) for x, y in wobbly(2, 2, 1, 14, .008)], 0, .26, GREEN, .07, holes=[[(x * .60, y * .60) for x, y in wobbly(2, 2, 1, 14, .008)][::-1]]); cut([(x * .66, y * .66) for x, y in wobbly(2, 2, 1, 14, .005)], .07, .10, CREAM, .02)
def ring(c):
    cut([(x * .57, y * .57) for x, y in wobbly(2, 2, 1, 12, .012)], 0, .22, c, .06, holes=[[(x * .41, y * .41) for x, y in wobbly(2, 2, 1, 12, .01)][::-1]]); cut([(x * .46, y * .46) for x, y in wobbly(2, 2, 1, 12, .01)], .05, .09, CREAM, .02)
def window(c): cut(wobbly(4.02, 3.12, .16, by=.014), 0, .24, c, .07, holes=[wobbly(3.52, 2.62, .07, by=.008)[::-1]])


def icon_string():
    """A ball of it."""
    ball((0, 0, 0), .235, M('e08a2a'), (1, .8, 1))
    for tilt, own in ((-35, 'f7bd5e'), (50, 'f2ac45')):
        for k in (-1, 0, 1):
            z = k * .095; q = math.sqrt(.25 ** 2 - z * z); a = math.radians(tilt); p = [(q * math.sin(u), -q * .85 * math.cos(u) - (.012 if tilt < 0 else .03), z + .03 * math.cos(u)) for u in (math.radians(v) for v in range(-80, 81, 20))]
            if tilt > 0: p = p[4 + k:]
            tube([(x * math.cos(a) - z_ * math.sin(a), y, x * math.sin(a) + z_ * math.cos(a)) for x, y, z_ in p], .036, M(own))
    tube([(.02, -.16, -.24), (.18, -.16, -.31), (.30, -.14, -.25), (.37, -.14, -.31)], .032, M('f7bd5e'))
def icon_bump():
    with at((0, 0, .0), (0, 24, 0)):
        box((-.05, 0, -.03), (.40, .2, .28), M('45474f'), .06); cyl((.14, 0, -.03), (.29, 0, -.03), .10, M('24252b'), bevel=.03); torus((.30, 0, -.03), .085, .03, M('b9bcc0'), (0, 90, 0), n=28, k=8); cyl((-.20, 0, .155), (.06, 0, .155), .055, M('24252b'), bevel=.02); ball((-.12, -.11, -.02), .035, M(RED))
    for x0, z0, x1, z1 in ((-.36, .20, -.28, .33), (-.24, .34, -.21, .41), (.32, -.30, .22, -.36)): tube([(x0, 0, z0), ((x0 + x1) / 2, 0, (z0 + z1) / 2), (x1, 0, z1)], .024, M('ee7434'))
def icon_thumb():
    with at((0, 0, -.02), (0, 16, 0)): tube([(0, 0, -.36), (0, -.01, -.12), (.01, -.02, .08), (0, -.01, .20)], .15, M('eeb492'), radii=[.92, .88, 1.10, .92]); ball((.005, -.125, .17), .088, M('f9d9c4'), (1, .45, 1.3)); [tube([(-.075, -.135, z), (0, -.150, z - .012), (.075, -.135, z)], .010, M('d18f6c')) for z in (-.045, -.085)]
def icon_rewind():
    for x in (-.17, .13): cut([(x + .17, .22), (x + .12, .24), (x - .17, .025), (x - .17, -.025), (x + .12, -.24), (x + .17, -.22)][::-1], 0, .14, '2f8f87', .05)


def shout(t, size):
    """Lies on a dark piece that goes all the way round it."""
    def f():
        word(t, size, 0, WHITE, .10, .03, rot=-2); o = bpy.data.objects.new('t', word(t, size, 0, WHITE, flat_=True)); bpy.context.scene.collection.objects.link(o); d = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o)
        u = unary_union([Polygon([d.vertices[i].co[:2] for i in p.vertices]).buffer(1e-4) for p in d.polygons]).buffer(.105 * size).simplify(.006)
        for g in getattr(u, 'geoms', [u]): cut(list(g.exterior.coords)[:-1], .10, .12, DARK, .035, rot=-2)
    return f
def arrow(q):
    p = [(-.10, .22), (.02, .24), (.24, .0), (.02, -.24), (-.10, -.22), (.03, 0)]; fat = [(-.20, .28), (.04, .32), (.33, .0), (.04, -.32), (-.20, -.28), (-.07, 0)]
    def f(): [cut([(q * x, z) for x, z in (k if q < 0 else k[::-1])], y, .1, c, .035) for k, y, c in ((p, 0, WHITE), (fat, .09, DARK))]
    return f


def digit(t): return lambda: word(t, 1.55, 0, DARK, .10, .035, rot=rnd.uniform(-3, 3))


SIGNS = [('window0', 4.2, 3.3, lambda: window(RED)), ('window1', 4.2, 3.3, lambda: window(BLUE)), ('plaque0', 2.84, 1.86, lambda: plaque(RED)), ('plaque1', 2.84, 1.86, lambda: plaque(BLUE)), ('clock', 1.86, 1.82, clock),
    *[(f'ring{n}', 1.26, 1.26, (lambda c: lambda: ring(c))(c)) for n, c in ((0, RED), (1, BLUE), (2, GREY))],
    ('string', .86, .86, icon_string), ('bump', .86, .86, icon_bump), ('thumb', .86, .90, icon_thumb), ('rewind', .86, .72, icon_rewind),
    ('key', .66, .52, lambda: cut([(x * .56 / 2, z * .42 / 2) for x, z in wobbly(2, 2, .8, 8, .02)], 0, .10, WHITE, .035)), ('ball', .34, .34, lambda: ball((0, 0, 0), .13, M(WHITE))), ('right', .74, .78, arrow(1)), ('left', .74, .78, arrow(-1)),
    *[('d' + t, w, 1.12, digit(t)) for t, w in zip('0123456789', (.70, .54, .70, .70, .76, .72, .70, .66, .72, .70))], ('colon', .38, 1.12, digit(':')), ('plus', .60, 1.12, digit('+')),
    ('plus1', 1.0, .96, shout('+1', 1.1)), ('yoink', 2.64, 1.26, shout('YOINK!', 1.4)), ('oof', 1.84, 1.26, shout('OOF!', 1.4)), ('watchit', 5.14, 1.34, shout('HEY, WATCH IT!', 1.4)), ('thumbs', 6.2, 1.34, shout('THUMB ON THE LENS!', 1.25)), ('back', 3.0, 1.26, shout('REWIND!', 1.4)), ('next', 5.66, 1.34, shout('NEXT KICK WINS!', 1.4))]
FLAT = [n for n, *_ in SIGNS if n[0] == 'd' and n[1:].isdigit() or n in ('colon', 'plus', 'string', 'bump', 'thumb', 'rewind', 'ball')]   # these lie on another one

# All of them on one table, from the largest to the smallest
place, x, y, row = {}, 0, 0, 0
for name, w, h, make in sorted(SIGNS, key=lambda s: (-s[2], -s[1])):
    more = 0 if name in FLAT else EDGE; w, h = round(w * 100) + more, round(h * 100) + more
    if x + w > WIDE: x, y, row = 0, y + row, 0
    place[name] = (x, y, w, h); x += w; row = max(row, h)
HIGH = math.ceil((y + row) / 4) * 4
for name, w, h, make in SIGNS:
    X, Y, w, h = place[name]
    with at(((X + w / 2) / 100, 0, -(Y + h / 2) / 100)): make()

S = bpy.context.scene; world('fff1de', .55); cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.ortho_scale = max(WIDE, HIGH) / 100; o = bpy.data.objects.new('c', cam); o.location = (WIDE / 200, -20, -HIGH / 200); o.rotation_euler = (math.pi / 2, 0, 0); S.collection.objects.link(o); S.camera = o
for d, e, a, c in (((-.55, -1.0, .85), 3.0, 14, (1, .93, .84)), ((.8, -.8, .1), .7, 40, (.80, .88, 1))):
    l = bpy.data.lights.new('l', 'SUN'); l.energy = e; l.angle = math.radians(a); l.color = c; q = bpy.data.objects.new('l', l); q.rotation_euler = Vector(d).to_track_quat('Z', 'Y').to_euler(); S.collection.objects.link(q)
S.render.engine = 'CYCLES'; S.cycles.samples = SAMPLES; S.cycles.use_denoising = True; S.cycles.max_bounces = 4; S.render.film_transparent = True; S.render.resolution_x, S.render.resolution_y, S.render.resolution_percentage = round(WIDE * FINE), round(HIGH * FINE), 100; S.view_settings.view_transform = 'Standard'; S.render.image_settings.file_format = 'PNG'; S.render.image_settings.color_mode = 'RGBA'
work = os.path.join(HERE, 'work'); os.makedirs(work, exist_ok=True); S.render.filepath = raw = os.path.join(work, 'signs.png'); bpy.ops.render.render(write_still=True)

# Each throws a shadow onto the picture behind it, except for what lies on another one
im = Image.open(raw).convert('RGBA'); full = Image.new('RGBA', im.size)
for name, (X, Y, w, h) in place.items():
    q = tuple(round(v * FINE) for v in (X, Y, X + w, Y + h)); one = im.crop(q); a = one.getchannel('A')
    off, soft, much = (2, 1.6, .40) if name in FLAT else (5, 4.5, .50); s = Image.new('L', one.size); s.paste(a, (round(off * .6 * FINE), round(off * FINE))); s = s.filter(ImageFilter.GaussianBlur(soft * FINE)).point(lambda v: int(v * much)); under = Image.merge('RGBA', [Image.new('L', one.size, v) for v in (34, 20, 14)] + [s]); full.paste(Image.alpha_composite(under, one), q[:2])
full.save(os.path.join(MADE, 'Signs.png'), optimize=True); open(os.path.join(MADE, 'SignsList.txt'), 'w').write(f'sheet 0 0 {WIDE} {HIGH}\n' + ''.join(f'{n} {" ".join(map(str, place[n]))}\n' for n, *_ in SIGNS)); print(full.size, os.path.getsize(os.path.join(MADE, 'Signs.png')))
