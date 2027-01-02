"""The showroom at night: furniture, the guard, and the armchair that is a player."""
import os, sys, math, random
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'MoonRace', 'source'))
import bpy
from mathutils import Vector as V, Matrix
from kit import *

ROLES = {}          # what a thing is made of -> material; looks.py fills this in
def R(role):
    if role not in ROLES:
        m = bpy.data.materials.new(role); m.use_nodes = True; m.pass_index = len(ROLES) + 1; ROLES[role] = m
    return ROLES[role]

def sbox(size, loc, role, rot=(0, 0, 0), bev=.012, seg=3):
    o = box(size, loc, R(role), rot); b = bevel(o, bev, seg); o.data.shade_smooth(); w = o.modifiers.new('w', 'WEIGHTED_NORMAL'); w.keep_sharp = False; return o

def cushion(size, loc, role, rot=(0, 0, 0), puff=.35, piping=True):
    """A stuffed block: flat faces swollen in the middle."""
    x, y, z = size; bm = bmesh.new(); bmesh.ops.create_cube(bm, size=2); bmesh.ops.subdivide_edges(bm, edges=bm.edges, cuts=11, use_grid_fill=True)
    for v in bm.verts:
        c = v.co; m = max(abs(c.x), abs(c.y), abs(c.z)); q = [abs(c.x), abs(c.y), abs(c.z)]
        k = [(1 - q[i] ** 4) for i in range(3)]; p = c.copy(); r = .12
        n = V((c.x ** 9, c.y ** 9, c.z ** 9)); l = n.length; n = n / l if l else n
        big = [abs(n.x), abs(n.y), abs(n.z)]; axis = big.index(max(big)); others = [i for i in range(3) if i != axis]
        swell = puff * k[others[0]] * k[others[1]]
        s = [x / 2, y / 2, z / 2]; co = [p.x * s[0], p.y * s[1], p.z * s[2]]
        co[axis] += math.copysign(swell * min(s) * .8, co[axis])
        ln = (sum(abs(c[i]) ** 8 for i in range(3))) ** (1 / 8); co = [a / (1 + (ln - 1) * .5) for a in co]; v.co = co
    me = bpy.data.meshes.new('cushion'); bm.to_mesh(me); bm.free(); o = add('cushion', me, R(role), True); o.location = loc; o.rotation_euler = rot
    o.modifiers.new('s', 'SUBSURF').levels = 1; o.modifiers['s'].render_levels = 1; return o

def leg(x, y, h, role='wood', r=.028, splay=.03):
    return tube((x + splay * (1 if x > 0 else -1), y + splay * (1 if y > 0 else -1), 0), (x, y, h), r * .6, R(role), r)

def tag(loc, rot=0, s=1):
    """A price tag on a string."""
    with group() as g:
        flat([(-.06, -.2), (.06, -.2), (.06, -.05), (.03, -.01), (-.03, -.01), (-.06, -.05)], .006, R('tag')); wire([(0, 0, -.03), (.02, 0, .03), (0, 0, .09)], .003, R('string'))
        for z, w in ((-.10, .07), (-.13, .05), (-.16, .07)): sbox((w, .002, .012), (0, -.0045, z), 'print', bev=.0005, seg=1); sbox((w, .002, .012), (0, .0045, z), 'print', bev=.0005, seg=1)
    return g.put(loc, (0, 0, rot), s)

def curve2(points, n=10):
    """Round a list of points off into a smooth closed shape (Catmull-Rom)."""
    out = []; m = len(points)
    for i in range(m):
        p = [V(points[(i + k - 1) % m]) for k in range(4)]
        for j in range(n):
            t = j / n; out.append(tuple(.5 * ((2 * p[1]) + (p[2] - p[0]) * t + (2 * p[0] - 5 * p[1] + 4 * p[2] - p[3]) * t * t + (3 * p[1] - p[0] - 3 * p[2] + p[3]) * t ** 3)))
    return out

def armchair(role='chair', legs=True, eyes=False, price=True):
    """A wingback, facing -y, standing on z = 0."""
    s = role
    with group() as g:
        z0 = .17
        sbox((.74, .70, .2), (0, 0, z0 + .1), s, bev=.03)
        cushion((.58, .62, .17), (0, -.05, z0 + .285), s, puff=.45)
        # back: a shield with a curved top, leaning
        half = [(.33, 0), (.335, .3), (.35, .62), (.31, .80), (.16, .885), (0, .90)]; pts = half + [(-x, z) for x, z in half[-2::-1]]
        o = flat(pts, .15, R(s), (0, .33, z0 + .12), (-.14, 0, 0)); bevel(o, .045, 5, .6); o.data.shade_smooth()
        bp = lambda x, z, d: V((0, .33, z0 + .12)) + Matrix.Rotation(-.14, 3, 'X') @ V((x, d, z))
        # piping round the back panel
        inner = [(x * .86, .06 + z * .9) for x, z in half]; inner = inner + [(-x, z) for x, z in inner[-2::-1]]
        wire([bp(x, z, .078) for x, z in inner], .008, R(s + '_trim'), cyclic=False)
        for x, z in [(0, .68), (-.16, .56), (.16, .56), (0, .44), (-.16, .32), (.16, .32), (0, .2)]: ball(bp(x, z, -.077), .017, R(s + '_trim'), (1, .6, 1), 2)
        for k in (-1, 1):
            # wings and arms
            w = curve2([(.39, .42), (.455, .93), (.38, 1.03), (.20, 1.0), (.05, .87), (.02, .72), (-.10, .60), (-.28, .56), (-.33, .48), (-.335, .25), (-.33, .02), (.30, .02)], 12)
            o = flat([(y, z) for y, z in w], .10, R(s), (k * .385, 0, z0 - .0), (0, 0, math.pi / 2)); bevel(o, .035, 4, .6); o.data.shade_smooth()
            tube((k * .40, .16, z0 + .50), (k * .40, -.36, z0 + .47), .072, R(s), .078, 24)
            torus(.055, .007, R(s + '_trim'), (k * .40, -.362, z0 + .47), (math.pi / 2, 0, 0), 32, 8)
        if legs:
            for x in (-.3, .3):
                for y in (-.28, .28): leg(x, y, z0 + .02, splay=.02)
        if eyes:
            sbox((.40, .05, .10), (0, .195, z0 + .43), 'gap', (-.14, 0, 0), bev=.02)
            for x in (-.075, .075): ball((x, .165, z0 + .43), .042, R('eye'), sub=3); ball((x + .012, .13, z0 + .43), .019, R('pupil'), sub=3)
        if price: tag((-.30, .44, z0 + .80), 0, 1.25)
    return g

def sneaker(at, pitch, yaw, role):
    with group() as g:
        blend([((0, .02, .055), (0, -.13, .045), .052, .046), ((0, .02, .055), (0, .04, .11), .05, .046)], R(role), .008, 5); sole = flat(curve2([(-.045, .08), (.045, .08), (.05, -.05), (.055, -.14), (0, -.19), (-.055, -.14), (-.05, -.05)], 5), .028, R('sole'), (0, 0, .012), (math.pi / 2, 0, 0)); sole.rotation_euler = (-math.pi / 2, 0, 0); sole.scale = (1, 1, 1)
        for y in (-.045, -.075, -.105): tube((-.03, y, .098 + (y + .045) * .25), (.03, y, .098 + (y + .045) * .25), .006, R('sole'), seg=8)
    return g.put(at, (pitch, 0, yaw))

def player(frozen=False):
    """The chair with somebody in it. Walking it stands on their legs, frozen on its own."""
    with group() as g:
        if frozen: armchair('you', True, True)
        else:
            c = armchair('you', False, False); c.put((0, 0, .27), (.10, -.05, 0))
            for k, hip, knee, ankle, pitch in ((-1, (-.14, .02, .52), (-.16, -.20, .33), (-.16, -.24, .10), -.10), (1, (.14, .02, .52), (.17, .10, .36), (.17, .30, .20), .75)):
                blend([(hip, knee, .085, .07), (knee, ankle, .068, .058)], R('trousers'), .012, 5); a = V(ankle); d = (a - V(knee)).normalized()
                tube(a - d * .03, a + d * .055, .046, R('sock'), .042); sneaker(tuple(a + V((0, 0, -.115)) + V((0, .0, .02 if k < 0 else .03))), pitch, 0, 'shoe')
            for k in (-1, 1):     # fingers holding on under the arms
                for j in range(4): ball((k * .452, -.08 + j * .034, .27 + .50 + .075), .02, R('skin'), (1, .85, 1.7), 2)
    return g

def sofa(role='sofa', w=2.1):
    with group() as g:
        sbox((w, .86, .24), (0, 0, .26), role, bev=.04)
        for k in range(3): cushion((w / 3 - .09, .66, .19), ((k - 1) * (w / 3 - .07), -.06, .46), role, puff=.4); cushion((w / 3 - .09, .22, .5), ((k - 1) * (w / 3 - .07), .28, .72), role, (-.2, 0, 0), puff=.5)
        sbox((w, .16, .62), (0, .42, .58), role, (-.08, 0, 0), .05)
        for k in (-1, 1): sbox((.2, .9, .46), (k * (w / 2 + .02), 0, .42), role, bev=.09, seg=5)
        for x in (-w / 2 + .1, w / 2 - .1):
            for y in (-.34, .34): leg(x, y, .15)
        cushion((.4, .14, .4), (-w / 2 + .32, .02, .76), 'pillow_a', (-.3, .15, .3), .8); cushion((.38, .14, .38), (w / 2 - .34, .02, .75), 'pillow_b', (-.3, -.2, -.35), .8)
    return g

def floorlamp(role='shade_a', h=1.6, on=False):
    with group() as g:
        lathe([(0, 0), (.16, 0), (.16, .02), (.03, .045), (.014, .08), (.012, h)], R('brass'), 40); lathe([(.25, h - .22), (.14, h + .12), (.137, h + .12), (.247, h - .22)], R(role), 48); ball((0, 0, h - .1), .05, R('bulb'), sub=3)
    return g

def tablelamp(role='shade_b'):
    with group() as g:
        lathe([(0, 0), (.08, 0), (.085, .02), (.05, .05), (.10, .14), (.09, .23), (.03, .29), (.012, .36), (.012, .42)], R('ceramic'), 40); lathe([(.19, .32), (.11, .56), (.107, .56), (.187, .32)], R(role), 48)
    return g

def table(w=1.1, d=.6, h=.4, role='wood'):
    with group() as g:
        sbox((w, d, .045), (0, 0, h), role, bev=.015)
        for x in (-w / 2 + .1, w / 2 - .1):
            for y in (-d / 2 + .08, d / 2 - .08): leg(x, y, h - .01, role, .03, .05)
    return g

def roundtable(r=.62, h=.74, role='wood'):
    with group() as g: lathe([(0, h - .035), (r, h - .035), (r + .01, h - .015), (r, h), (0, h)], R(role), 64); lathe([(0, 0), (.34, 0), (.32, .03), (.09, .08), (.05, .2), (.045, .5), (.12, h - .035), (0, h - .035)], R(role), 48)
    return g

def diner(role='wood', seat='seat'):
    """A dining chair with a bent back, facing -y."""
    with group() as g:
        cushion((.44, .42, .07), (0, 0, .47), seat, puff=.4); sbox((.44, .42, .04), (0, 0, .425), role, bev=.012)
        for x in (-.18, .18): leg(x, -.17, .42, role, .022); tube((x * 1.1, .24, 0), (x, .19, .45), .013, R(role), .02); tube((x, .19, .45), (x * 1.05, .27, .92), .019, R(role), .015)
        for z, y in ((.88, .262), (.74, .238), (.60, .214)): sbox((.38, .022, .075), (0, y, z), role, (-.17, 0, 0), .01)
    return g

def bed():
    """Head towards +y."""
    with group() as g:
        sbox((1.7, 2.05, .28), (0, 0, .24), 'wood', bev=.03); cushion((1.62, 1.95, .28), (0, 0, .48), 'sheet', puff=.2); cushion((1.72, 1.35, .2), (0, -.36, .57), 'quilt', puff=.3)
        half = [(.92, 0), (.92, .75), (.80, .98), (.5, 1.08), (0, 1.2)]; o = flat(half + [(-x, z) for x, z in half[-2::-1]], .09, R('headboard'), (0, 1.06, .1)); bevel(o, .025, 3, .6); o.data.shade_smooth()
        for x in (-.4, .4): cushion((.68, .42, .2), (x, .68, .69), 'sheet', (.35, 0, 0), .7)
        cushion((.42, .16, .36), (0, .42, .78), 'pillow_a', (-.5, 0, 0), .8)
        for x in (-.75, .75):
            for y in (-.92, .92): leg(x, y, .12)
    return g

def wardrobe(role='wood', w=1.2, h=2.05):
    with group() as g:
        sbox((w, .58, h - .12), (0, 0, h / 2 + .06), role, bev=.015); sbox((w + .1, .66, .07), (0, 0, h + .02), role, bev=.02)
        for k in (-1, 1): sbox((w / 2 - .05, .03, h - .28), (k * w / 4, -.295, h / 2 + .06), 'wood_b', bev=.012); sbox((w / 2 - .22, .02, h - .5), (k * w / 4, -.312, h / 2 + .06), role, bev=.01); ball((k * .05, -.33, h / 2), .022, R('brass'), sub=3)
        for x in (-w / 2 + .1, w / 2 - .1):
            for y in (-.2, .2): leg(x, y, .13, role, .04)
    return g

def bookcase(w=1.5, h=2.0, seed=1):
    r = random.Random(seed)
    with group() as g:
        for x in (-w / 2, w / 2): sbox((.045, .34, h), (x, 0, h / 2), 'wood', bev=.008)
        sbox((w, .02, h), (0, .16, h / 2), 'wood_b', bev=.004)
        for k in range(6):
            z = .06 + k * (h - .08) / 5; sbox((w, .34, .04), (0, 0, z), 'wood', bev=.008)
            if k == 5: break
            x = -w / 2 + .06
            while x < w / 2 - .12:
                if r.random() < .16: x += r.uniform(.08, .25); continue
                t = r.uniform(.03, .06); q = r.uniform(.2, .31); sbox((t, .22, q), (x + t / 2, 0, z + .02 + q / 2), 'book_%s' % r.choice('abcd'), bev=.004, seg=1); x += t + .004
    return g

def plant(h=1.3, seed=1):
    r = random.Random(seed)
    with group() as g:
        lathe([(0, 0), (.15, 0), (.20, .34), (.21, .36), (.18, .36), (.17, .31), (0, .31)], R('pot'), 40)
        for k in range(15):
            a = k * 2.4 + r.uniform(-.2, .2); L = r.uniform(.5, .8) * h; lean = r.uniform(.25, .6); w = r.uniform(.07, .1); n = 9; vs = []
            for i in range(n):
                t = i / (n - 1); rad = lean * t * t * L + .02 * t; z = .32 + L * (t - .32 * t ** 3 * lean * 1.6); q = w * math.sin(math.pi * (t * .92 + .04)) ** .8 * (.35 + t * .8); c = V((math.cos(a) * rad, math.sin(a) * rad, z)); s = V((-math.sin(a), math.cos(a), 0)); vs += [c - s * q + V((0, 0, .02)), c, c + s * q + V((0, 0, .02))]
            mesh(vs, [(i * 3 + j, i * 3 + j + 1, i * 3 + j + 4, i * 3 + j + 3) for i in range(n - 1) for j in (0, 1)], R('leaf'), True)
    return g

def clock():
    with group() as g:
        sbox((.46, .32, .36), (0, 0, .18), 'wood', bev=.02); sbox((.34, .26, 1.1), (0, 0, .9), 'wood', bev=.015); sbox((.24, .02, .85), (0, -.135, .9), 'wood_b', bev=.01); sbox((.48, .33, .46), (0, 0, 1.66), 'wood', bev=.02)
        o = flat(curve2([(-.24, 0), (.24, 0), (.2, .12), (0, .22), (-.2, .12)], 6), .3, R('wood'), (0, 0, 1.9)); lathe([(0, 0), (.17, 0), (.17, .012), (0, .012)], R('dial'), 48, loc=(0, -.165, 1.66), rot=(math.pi / 2, 0, 0)); torus(.175, .014, R('brass'), (0, -.175, 1.66), (math.pi / 2, 0, 0))
        for a, l in ((.42, .09), (-1.05, .14)): tube((0, -.185, 1.66), (l * math.sin(a), -.185, 1.66 + l * math.cos(a)), .008, R('print'), .004)
        tube((0, -.15, 1.25), (.03, -.15, .8), .006, R('brass')); lathe([(0, 0), (.06, 0), (.06, .012), (0, .012)], R('brass'), 32, loc=(.03, -.148, .76), rot=(math.pi / 2, 0, 0))
    return g

def pendant(x, y, z=2.6, role='shade_a', s=1):
    lathe([(.30 * s, 0), (.27 * s, .09 * s), (.15 * s, .2 * s), (.05 * s, .25 * s), (.02, .3 * s)], R(role), 48, loc=(x, y, z)); tube((x, y, z + .28 * s), (x, y, 6), .007, R('string'), seg=8); ball((x, y, z + .06), .07 * s, R('bulb'), sub=3)

def picture(w, h, role):
    with group() as g: sbox((w, .04, h), (0, 0, 0), 'wood_b', bev=.01); sbox((w - .1, .02, h - .1), (0, -.018, 0), 'mount', bev=.002); ball((-.05 * w, -.03, .02), .22 * min(w, h), R(role), (1, .06, 1), 3); sbox((w * .5, .012, h * .14), (.06 * w, -.03, -h * .22), 'pillow_b', bev=.001)
    return g

def guard(aimz=0.0):
    """Facing -y. Returns the group and where the torch is (local)."""
    U, L = 'uniform', 'uniform_b'
    with group() as g:
        blend([((0, 0, 1.0), (0, -.045, 1.12), .175, .215), ((0, -.045, 1.12), (0, .01, 1.36), .215, .165), ((-.15, .015, 1.42), (.15, .015, 1.42), .085, .085)], R(U), .014, 6)
        for k, knee, foot in ((-1, (-.13, -.13, .53), (-.13, -.12, .10)), (1, (.13, .02, .52), (.13, .26, .14))):
            blend([((k * .095, 0, .93), knee, .12, .085), (knee, foot, .083, .068)], R(L), .013, 5); b = blend([((k * .13, foot[1] + .02, foot[2] - .04), (k * .13, foot[1] - .16, foot[2] - .055), .06, .052)], R('boot'), .01, 5)
        torus(.205, .024, R('boot'), (0, -.012, .985), (0, 0, 0)); sbox((.07, .02, .05), (0, -.232, .985), 'brass', bev=.006)
        ball((0, -.01, 1.66), .135, R('skin'), (.95, 1, 1.08)); tube((0, 0, 1.44), (0, 0, 1.58), .06, R('skin')); ball((0, -.15, 1.645), .03, R('skin'), (1, 1.1, 1), 3)
        for k in (-1, 1): ball((k * .13, .01, 1.655), .032, R('skin'), (.5, 1, 1.2), 3); blend([((0, -.142, 1.605), (k * .075, -.118, 1.592), .024, .012)], R('hair'), .006, 3); ball((k * .047, -.128, 1.69), .013, R('pupil'), sub=2)
        blend([((-.09, .07, 1.63), (.09, .07, 1.63), .072, .072), ((0, .06, 1.66), (0, .05, 1.70), .105, .11)], R('hair'), .012, 3)
        lathe([(.137, 0), (.14, .05), (.20, .10), (.195, .125), (.1, .15), (0, .155)], R(U), 48, loc=(0, -.012, 1.725), rot=(.06, 0, 0)); torus(.140, .016, R('boot'), (0, -.012, 1.745), (.06, 0, 0)); ball((0, -.155, 1.785), .03, R('brass'), (1, .4, 1.2), 3)
        o = flat(curve2([(-.12, 0), (.12, 0), (.11, -.09), (0, -.135), (-.11, -.09)], 6), .014, R('boot')); o.location = (0, -.10, 1.74); o.rotation_euler = (math.pi / 2 + .28, 0, 0); o.rotation_euler = (-math.pi / 2 + .28 + math.pi, 0, 0)
        # torch arm out in front, the other hand at the belt
        blend([((-.235, .0, 1.40), (-.26, -.20, 1.20), .082, .064), ((-.26, -.20, 1.20), (-.17, -.44, 1.24), .062, .048)], R(U), .012, 5); ball((-.155, -.49, 1.25), .056, R('skin'), sub=3)
        blend([((.235, .015, 1.40), (.34, .09, 1.17), .082, .064), ((.34, .09, 1.17), (.235, -.06, 1.02), .062, .05)], R(U), .012, 5); ball((.215, -.095, 1.0), .054, R('skin'), sub=3)
        a, b = V((-.15, -.40, 1.262)), V((-.135, -.66, 1.25 - aimz)); tube(a, b, .03, R('torch')); d = (b - a).normalized(); tube(b, b + d * .07, .032, R('torch'), .055); tube(b + d * .066, b + d * .073, .05, R('lens'))
        ball((.12, -.20, 1.33), .034, R('brass'), (1, .5, 1.15), 3); torus(.05, .006, R('brass'), (-.2, -.1, .92), (.3, 1.2, 0), 24, 8)
        for k in (0, .5, -.4): sbox((.014, .006, .09), (-.215 - .01 * k, -.10 + k * .05, .84), 'brass', (.3 * k, 0, 0), .002, 1)
    return g, b + d * .08, d

def build(cut=False):
    """cut: without the near wall and the ceiling's lamps, to look in from the corner."""
    H = 3.3 if cut else 6
    sbox((15, 12.4, .1), (.2, 2.8, -.05), 'floor', bev=.001); sbox((15, .15, H), (.2, 9.0, H / 2), 'wall', bev=.001); sbox((.15, 12.4, H), (7.3, 2.8, H / 2), 'wall', bev=.001)
    if not cut: sbox((.15, 12.4, H), (-6.6, 2.8, H / 2), 'wall', bev=.001)
    sbox((15, .05, .16), (.2, 8.91, .08), 'skirting', bev=.01)
    if not cut: sbox((.05, 12.4, .16), (-6.51, 2.8, .08), 'skirting', bev=.01)
    # the way out
    X = -2.35
    sbox((2.05, .1, 2.35), (X, 8.93, 1.17), 'frame', bev=.02)
    for k in (-1, 1): sbox((.92, .06, 2.16), (X + k * .48, 8.88, 1.1), 'glass', bev=.01); sbox((.05, .05, .7), (X + k * .1, 8.82, 1.1), 'brass', bev=.015); sbox((.92, .07, .12), (X + k * .48, 8.87, .1), 'frame', bev=.01)
    sbox((1.15, .12, .36), (X, 8.8, 2.72), 'exit', bev=.03)
    from_text('EXIT', (X, 8.73, 2.72), .3, 'exit_text')
    # the arrows on the floor that lead there
    for (x, y, a) in ((-.55, -.2, .12), (-.85, 1.9, .16), (-1.3, 4.0, .2), (-1.75, 6.1, .2)):
        o = flat([(-.07, -.42), (.07, -.42), (.07, .06), (.21, .06), (0, .38), (-.21, .06), (-.07, .06)], .006, R('arrow'), (x, y, .004), (-math.pi / 2, 0, 0)); o.rotation_euler = (math.pi / 2, 0, a)
        o.rotation_euler = Matrix.Rotation(a, 3, 'Z').to_euler() if False else (Matrix.Rotation(a, 3, 'Z') @ Matrix.Rotation(-math.pi / 2, 3, 'X')).to_euler()
    # the row you came from, one missing
    sbox((1.5, 4.3, .1), (-3.35, 1.15, .05), 'plinth', bev=.015)
    for y in (-.25, 2.55): armchair().put((-3.3, y, .1), (0, 0, math.pi / 2 + .0))
    for x in (-.3, .3):
        for y in (-.28, .28): lathe([(0, 0), (.035, 0), (.035, .004), (0, .004)], R('dent'), 24, loc=(-3.3 + y, 1.15 + x, .1))
    # bedroom
    sbox((3.4, 3.3, .02), (-4.75, 5.2, .01), 'rug_b', bev=.008); bed().put((-5.2, 5.1, .02), (0, 0, math.pi / 2)); table(.45, .4, .5).put((-6.15, 3.75, .02)); tablelamp().put((-6.15, 3.75, .545)); wardrobe().put((-5.0, 8.45, 0)); tag((-4.18, 5.5, .62), .3, 1.6)
    # living room, where the torch is
    sbox((5.2, .14, 2.5), (4.75, 5.6, 1.25), 'paper', bev=.01); sbox((5.2, .18, .14), (4.75, 5.6, .07), 'skirting', bev=.01); sbox((5.26, .2, .07), (4.75, 5.6, 2.52), 'skirting', bev=.01)
    lathe([(0, 0), (1.65, 0), (1.65, .015), (0, .015)], R('rug'), 96, loc=(4.3, 3.7, 0)); lathe([(1.25, .018), (1.4, .018)], R('rug_c'), 96, loc=(4.3, 3.7, 0)); lathe([(.0, .018), (.7, .018)], R('rug_c'), 96, loc=(4.3, 3.7, 0))
    sofa().put((4.35, 4.75, .01)); table(1.0, .55, .38).put((4.2, 3.35, .015), (0, 0, .1)); lathe([(0, 0), (.05, 0), (.09, .06), (.05, .16), (.03, .2), (.04, .23)], R('ceramic'), 32, loc=(4.0, 3.38, .41)); sbox((.26, .19, .03), (4.45, 3.3, .42), 'book_a', (0, 0, .4), .004); sbox((.22, .17, .025), (4.45, 3.3, .448), 'book_c', (0, 0, .15), .004)
    floorlamp('shade_a').put((5.95, 4.85, 0)); plant(1.35, 4).put((2.62, 5.05, 0)); picture(.9, .7, 'pillow_a').put((3.85, 5.5, 1.75)); picture(.55, .7, 'leaf').put((4.95, 5.5, 1.75)); tag((5.4, 4.32, .74), 0, 1.7)
    # dining
    sbox((3.0, 2.7, .02), (4.3, .35, .01), 'rug_b', bev=.008); roundtable().put((4.3, .45, .02)); plant(.75, 9).put((4.3, .45, .76), scale=.55)
    for a in (.2, 1.75, 3.3, 4.8): diner().put((4.3 + .92 * math.sin(a), .45 - .92 * math.cos(a), .02), (0, 0, a + math.pi))
    if not cut: pendant(4.3, .45, 1.95, 'shade_b', 1.3)
    # back wall
    bookcase(1.6, 2.05, 5).put((1.15, 8.7, 0)); clock().put((-.35, 8.7, 0)); wardrobe('wood_b', 1.1, 1.9).put((3.2, 8.55, 0)); plant(1.5, 7).put((-3.75, 8.45, 0))
    for x, y, z, r, s in ((-3.9, 3.0, 2.75, 'shade_a', 1), (-.1, 6.2, 2.7, 'shade_b', 1.1), (1.0, 6.9, 2.95, 'shade_a', 1), (.35, 5.5, 3.05, 'shade_b', .8)): 
        if not cut: pendant(x, y, z, r, s)

def from_text(t, loc, size, role):
    c = bpy.data.curves.new('text', 'FONT'); c.body = t; c.size = size; c.align_x = 'CENTER'; c.align_y = 'CENTER'; c.extrude = .006; c.space_character = 1.1
    p = os.environ.get('SIGN_FONT');
    if p: c.font = bpy.data.fonts.load(p)
    o = bpy.data.objects.new('text', c); bpy.context.scene.collection.objects.link(o); o.location = loc; o.rotation_euler = (math.pi / 2, 0, 0); c.materials.append(R(role)); return o
