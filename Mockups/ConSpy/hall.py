"""The convention hall: what stands where, and four or five thousand people. looks.py draws it.

(u, v) are metres along the hall's own walls; it's turned 28 degrees to whoever looks down from the balcony at the origin.
"""
import math, os, random
import numpy as np, bpy
from PIL import Image, ImageDraw, ImageFont
import folk, stage
from folk import *
from stage import put, mesh, lin

TURN = 28.0; EYE = 8.3; PITCH = 9.6; W0, F0 = 1280, 1065  # the reference photo's lens
HALL = rot('z', TURN); FONTS = os.path.join(folk.HERE, '../../Assets/Resources/Fonts')
RED, YEL, WHI = '#c8202c', '#f2b01e', '#f1ece0'


def font(n, s): return ImageFont.truetype(os.path.join(FONTS, n + '.ttf'), int(s))
def ground(x, y):
    """The spot on the floor under a pixel of the reference photo, in (u, v)."""
    a = math.radians(PITCH); d = np.array([(x - 640) / F0, 1, (360 - y) / F0]); d = np.array([d[0], d[1] * math.cos(a) + d[2] * math.sin(a), -d[1] * math.sin(a) + d[2] * math.cos(a)])
    p = d * (EYE / -d[2]); q = np.linalg.inv(HALL) @ np.array([p[0], p[1], 0, 1]); return q[0], q[1]


class Hall:
    def __init__(s, mats, toys=False, seed=7, roof=True, spread=(-45, 88, 6, 178), people=3900, picture=None, sign=None, soft=False, wedge=True):
        s.mats, s.toys, s.r, s.roof, s.sign = mats, toys, random.Random(seed), roof, sign or s.plain
        s.kept = {}; s.soft = soft; s.wedge = wedge; s.U0, s.U1, s.V0, s.V1 = spread; s.cell = .4; s.full = np.zeros((int((s.U1 - s.U0) / s.cell) + 1, int((s.V1 - s.V0) / s.cell) + 1), bool)
        s.where = {}; s.n = people; s.build(); s.crowd()

    # -- putting things down
    def model(s, name, tint=None, anim=None, t=0):
        k = (name, tint, anim, t)
        if k not in s.kept:
            p = thing(name, anim, t)
            if s.soft and name.startswith(('ghost', 'dragon', 'slime', 'beast_mush', 'dino', 'beast_kraken')): p = inflate(p)
            if tint: g = p.c.mean(1, keepdims=True); p.c = np.clip(g * 1.25 * rgb(tint), 0, 1)
            s.kept[k] = p, mesh(p, s.mats, name)
        return s.kept[k]
    def add(s, name, u, v, yaw=0, k=1.0, z=0.0, tint=None, solid=True, anim=None, t=0, tilt=0):
        p, me = s.model(name, tint, anim, t); m = HALL @ move(u, v, z) @ rot('z', yaw) @ rot('x', tilt) @ size(k); o = put(me, m, name)
        if solid and z < 2: s.block(p, move(u, v) @ rot('z', yaw) @ size(k))
        return o
    def block(s, p, m, pad=.25):
        lo, hi = p.v[:, :2].min(0) , p.v[:, :2].max(0); k = np.linalg.norm(m[:3, 0]); q = pad / k
        xs = np.arange(lo[0] - q, hi[0] + q + 1e-6, s.cell / 2 / k); ys = np.arange(lo[1] - q, hi[1] + q + 1e-6, s.cell / 2 / k); g = np.stack(np.meshgrid(xs, ys), -1).reshape(-1, 2)
        w = g @ m[:2, :2].T + m[:2, 3]; i = ((w - [s.U0, s.V0]) / s.cell).astype(int); ok = (i >= 0).all(1) & (i < s.full.shape).all(1); s.full[i[ok, 0], i[ok, 1]] = True
    def shape(s, part, u=0, v=0, z=0, yaw=0, solid=True, name='shape'):
        o = put(mesh(part, s.mats, name), HALL @ move(u, v, z) @ rot('z', yaw), name)
        if solid: s.block(part, move(u, v) @ rot('z', yaw), .1)
        return o
    def cube(s, u0, v0, u1, v1, z0, z1, c, m=None, solid=True):
        return s.shape(box(u1 - u0, z1 - z0, v1 - v0, c, m).at(AX), (u0 + u1) / 2, (v0 + v1) / 2, z0, solid=solid)
    def drape(s, u0, v0, u1, v1, h=2.5, cols=(RED, YEL, WHI, YEL), band=1.5, z=0, solid=True):
        """Cloth hung from a pipe, in folds."""
        n = int(math.hypot(u1 - u0, v1 - v0) / .15); d = np.array([u1 - u0, v1 - v0]) / n; q = np.array([-d[1], d[0]]) / np.linalg.norm(d); v = []; c = []
        for i in range(n + 1):
            w = .06 * math.sin(i * 2.1) + .03 * math.sin(i * 1.3); a = np.array([u0, v0]) + d * i
            v += [(*(a + q * w * .5), z + h), (*(a + q * w * 1.6), z + .02)]; c.append(rgb(cols[int(i * .15 / band) % len(cols)]))
        f = [t for i in range(n) for t in ((2 * i, 2 * i + 1, 2 * i + 3), (2 * i, 2 * i + 3, 2 * i + 2))]
        s.shape(Part(v, f, np.repeat(np.array(c)[:-1], 2, 0), (.85, 0, 0, 0), True), solid=False, name='drape')
        if solid:
            for i in range(n + 1): a = np.array([u0, v0]) + d * i; k = ((a - [s.U0, s.V0]) / s.cell).astype(int); s.full[max(k[0] - 1, 0):k[0] + 2, max(k[1] - 1, 0):k[1] + 2] = True

    def plain(s, text, w, h, back, fore, f='Bangers-Regular', border=None, art=None):
        H = 256; W = int(H * w / h); im = Image.new('RGB', (W, H), back); d = ImageDraw.Draw(im)
        if border: d.rectangle([6, 6, W - 7, H - 7], outline=border, width=12)
        lines = text.split('\n'); fs = H / len(lines) * .8
        while max(d.textlength(l, font=font(f, fs)) for l in lines) > W * .86: fs *= .95
        for i, l in enumerate(lines): d.text((W / 2, H * (i + .5) / len(lines)), l, font=font(f, fs), fill=fore, anchor='mm')
        return im
    def board(s, im, u, v, z, w, h, yaw=0, glow=0.0, name='board', tilt=0, solid=False):
        """A picture standing up; its foot is at z."""
        nm = f'board{len(bpy.data.images)}'; W, H = im.size; i = bpy.data.images.new(nm, W, H); a = np.ones((H, W, 4), np.float32); a[..., :3] = np.asarray(im.convert('RGB'), np.float32)[::-1] / 255; i.pixels.foreach_set(a.ravel()); i.pack()
        m = bpy.data.materials.new(nm); m.use_nodes = True; t = m.node_tree; x = t.nodes.new('ShaderNodeTexImage'); x.image = i; p = t.nodes['Principled BSDF']; ge = t.nodes.new('ShaderNodeNewGeometry'); mx = t.nodes.new('ShaderNodeMix'); mx.data_type = 'RGBA'; t.links.new(ge.outputs['Backfacing'], mx.inputs[0]); t.links.new(x.outputs[0], mx.inputs[6]); mx.inputs[7].default_value = (.02, .02, .025, 1); t.links.new(mx.outputs[2], p.inputs['Base Color']); p.inputs['Roughness'].default_value = .6
        t.links.new(x.outputs[0], p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value = glow; m.cycles.emission_sampling = 'NONE'
        me = bpy.data.meshes.new(nm); me.from_pydata([(-w / 2, 0, 0), (w / 2, 0, 0), (w / 2, 0, h), (-w / 2, 0, h)], [], [(0, 1, 2, 3)]); uv = me.uv_layers.new(name='uv'); uv.data.foreach_set('uv', [0, 0, 1, 0, 1, 1, 0, 1]); me.materials.append(m)
        o = put(me, HALL @ move(u, v, z) @ rot('z', yaw) @ rot('x', tilt), 'board')
        if solid: s.block(Part([(-w / 2, 0, 0), (w / 2, 0, 0), (0, 0, h)], [(0, 1, 2)], (0, 0, 0)), move(u, v) @ rot('z', yaw))
        return o
    def hang(s, text, u, v, z, w, h, back, fore, yaw=0):
        im = s.sign(text, w, h, back, fore)
        s.board(im, u, v, z, w, h, yaw); s.board(im, u, v + .05, z, w, h, yaw + 180)
        if s.roof:
            for k in (-.45, .45): s.shape(box(.03, 12 - z - h, .03, '#222222').at(AX), u + k * w * math.cos(math.radians(yaw)), v + k * w * math.sin(math.radians(yaw)), z + h, solid=False)

    # -- the hall
    def build(s):
        r = s.r; U0, U1, V0, V1 = s.U0, s.U1, s.V0, s.V1
        s.cube(U0, V0 - 6, U1, V1, -.05, 0, '#6d6a68', (.38, 0, 0, 0), solid=False)
        s.carpet = [(5.8, V0 - 6, 11.6, 74), (U0, 45.6, U1, 50.4), (30.5, V0 - 6, 35.5, 120)]
        for a in s.carpet: s.cube(a[0], a[1], a[2], a[3], 0, .012 + .002 * s.carpet.index(a), '#b3141f', (.95, 0, 0, 0), solid=False)
        if s.roof: s.shell()
        for u in (-32, 0, 32, 64):  # columns
            for v in (62, 94, 126, 158):
                if s.roof: s.cube(u - 1.2, v - 1.2, u + 1.2, v + 1.2, 0, 12.4, '#d9c39a', (.8, 0, 0, 0)); s.cube(u - 1.28, v - 1.28, u + 1.28, v + 1.28, 0, 1.2, '#7d6a4c', (.6, 0, 0, 0), solid=False)
        s.front()
        # everything further back: blocks of booths between aisles
        rows = [(-41, -34), (-28.5, -21.5), (-16, -4.2), (13.2, 29), (37, 45.5), (51, 59), (64.5, 72.5), (78, 86.5)]; blocks = [(53, 66), (71, 84), (89, 102), (107, 120), (125, 138), (143, 156), (160, 172)]
        for a, b in rows:
            for c, d in blocks:
                if (a, b) == (13.2, 29) and c < 70: continue
                if a > 60 and c < 60: pass
                if s.r.random() < .16 and c < 110: s.big(a, c, b, d)
                else: s.booths(a, c, b, d)
        for a, b in rows[4:]:
            for c, d in ((8, 21), (26, 42)): s.booths(a, c, b, d)

    def shell(s):
        U0, U1, V0, V1 = s.U0, s.U1, s.V0, s.V1; w = '#dcc79c'
        s.cube(U1, V0 - 20, U1 + 1, V1, 0, 12.6, w, (.85, 0, 0, 0)); s.cube(U0, V1, U1, V1 + 1, 0, 12.6, w, (.85, 0, 0, 0))
        for a in np.arange(V0, V1, 8): s.cube(U1 - .25, a, U1, a + .5, 0, 12.6, '#cdb78a', (.85, 0, 0, 0), solid=False)
        for a in np.arange(U0, U1, 8): s.cube(a, V1 - .25, a + .5, V1, 0, 12.6, '#cdb78a', (.85, 0, 0, 0), solid=False)
        for k in range(7): s.cube(U1 - .3, 20 + k * 22, U1 - .05, 33 + k * 22, 5.6, 8.2, '#51483c', (.2, 0, 0, 0), solid=False); s.cube(U1 - .34, 20 + k * 22, U1 - .3, 33 + k * 22, 8.3, 8.8, '#f3d58a', (.5, 0, .7, 0), solid=False)
        for k in range(5): s.cube(-36 + k * 22, V1 - .3, -23 + k * 22, V1 - .05, 5.6, 8.2, '#51483c', (.2, 0, 0, 0), solid=False)
        s.cube(U0 - 30, V0 - 40, U1 + 1, V1 + 1, 12.6, 12.9, '#09090a', (1, 0, 0, 0), solid=False)
        for a in np.arange(V0 - 20, V1, 8): s.cube(U0 - 20, a, U1, a + .25, 11.6, 12.6, '#131315', (.8, 0, 0, 0), solid=False)
        for a in np.arange(U0, U1, 16): s.cube(a, V0 - 20, a + .2, V1, 11.8, 12.6, '#131315', (.8, 0, 0, 0), solid=False)
        lamp = join([box(.62, .06, .62, '#fff1cf', (.5, 0, 1, 0)).at(AX), box(.8, .3, .8, '#1b1b1e').at(move(0, .07, 0)).at(AX)]); me = mesh(lamp, [s.mats[2]], 'lamp')
        for a in np.arange(V0 - 18, V1, 6.0):
            for b in np.arange(U0 - 16, U1, 5.4):
                if s.r.random() < .93: put(me, HALL @ move(b + s.r.uniform(-.4, .4), a + s.r.uniform(-.4, .4), 11.3), 'lamp')

    def front(s):
        """What the photo has in front: truck, giant balloon, stage, drapes, cars, fort."""
        r = s.r; g = ground
        # the monster ambulance and its ghost
        u, v = g(392, 655); s.add('truck_ambulance', u, v, 62, 1.12)
        c_, s_ = math.cos(math.radians(62)), math.sin(math.radians(62)); [s.board(s.sign('MONSTER AMBULANCE', 3.4, .5, '#f4f2ea', '#c8202c'), u - q * 1.165 * c_ + .35 * s_, v - q * 1.165 * s_ - .35 * c_, 2.02, 2.9, .44, 62 - 90 if q > 0 else 152) for q in (1, -1)]
        u, v = g(150, 640); s.add('ghost_white', u, v + 1, 14, 3.5, anim='wave', t=.45)
        a, b = g(4, 668), g(300, 610); s.drape(*g(-60, 625), *g(296, 560), 2.5)
        u, v = g(225, 716); s.board(s.sign('GHOSTS\nWELCOME', 1.3, 2, '#17171c', '#f2b01e'), u, v, 0, 1.5, 2.2, 20, solid=True)
        u, v = g(118, 500); s.add('racer_hotrod', u, v, 30, 1.35)
        s.drape(*g(20, 545), *g(66, 470), 2.5); s.drape(*g(-20, 408), *g(158, 392), 2.8, ('#141416',))
        u, v = g(336, 352); s.add('tank_jeep', u, v, 50, 1.5); u, v = g(470, 338); s.add('racer_buggy', u, v, 30, 1.6); u, v = g(560, 392); s.add('spaceship_racer', u, v, 25, 1.0, z=1.0); s.add('motorcycle_cruiser', *g(598, 440), 40, 1.35)
        s.drape(*g(376, 300), *g(655, 392), 3.0); s.drape(*g(330, 398), *g(490, 402), 1.0, (YEL,)); s.drape(*g(490, 412), *g(640, 380), 1.0, (YEL,))
        for x, y in ((330, 372), (385, 372), (430, 388)): u, v = g(x, y); s.add('table_cloth', u, v, 0, 1.5)
        # the stage: a castle gate, two dragons, a painted sky
        (u, v) = g(820, 470); cu, cv = u + .6, v + 3.6; w = 15.5; sky = s.sky(1400, 420)
        s.board(sky, cu, cv + 5.2, 0, w, 5.6, 0); s.board(Image.new('RGB', (8, 8), '#121214'), cu, cv + 5.3, 0, w, 5.6, 180)
        s.cube(cu + w / 2, cv - 3, cu + w / 2 + .12, cv + 5.2, 0, 4.6, '#121214', (.95, 0, 0, 0)); s.cube(cu - w / 2, cv - 4.6, cu + w / 2, cv + 5.2, 0, .35, '#17161a', (.7, 0, 0, 0))
        s.add('castle_wall_gate', cu - 1.6, cv + 3.2, 0, .82, .35); s.add('gadget_portal_orange', cu - 1.6, cv + 2.2, 0, 1.5, .5); s.add('dungeon_stairs_stone', cu - 1.6, cv + .4, 0, 1.3, .3)
        s.add('dragon_green', cu - 4.6, cv - 1.0, 22, .95, .35, anim='idle', t=.3, tint=None); s.add('dragon_black', cu + 4.2, cv - .8, -24, .95, .35, anim='idle', t=.5)
        for k in (-6.9, 6.9): s.add('brazier_stone', cu + k, cv - 3.8, 0, 1.2, .35)
        for k in np.arange(-7.2, 7.3, 1.8): s.add('casino_rope_barrier', cu + k, cv - 5.6, 0, 1.05)
        u, v = g(772, 578); s.board(s.sign('DO YOU\nHAVE A\nDRAGON?', 1, 1.6, '#5b2a86', '#c7f03a'), u, v, 0, 1.35, 2.3, -16, solid=True)
        u, v = g(526, 470); s.board(s.sign('THIS WAY\nTO THE\nGATE', 1, 1.6, '#4c7a2c', '#f5e9c8'), u, v, 0, 1.35, 2.3, 8, solid=True)
        u, v = g(832, 600); s.cube(u - .05, v - .05, u + .05, v + .05, 0, 1.5, '#1a1a1c'); s.cube(u - .8, v, u + .8, v + .1, 1.35, 2.35, '#101012'); s.board(s.screen(), u, v - .02, 1.4, 1.5, .88, 0, 1.6)
        u, v = g(1035, 420); s.drape(u, v - 6, u + 1, v + 2, 2.6)
        # a wooden fort, a grey ship's wall, more
        u, v = g(940, 330); s.cube(u - 6, v - 3, u + 6, v - 2.8, 0, 2.6, '#b98a45', (.8, 0, 0, 0)); s.cube(u - 6, v + 3, u + 6, v + 3.2, 0, 3.4, '#c79a55', (.8, 0, 0, 0)); s.cube(u - 6, v - 3, u - 5.8, v + 3, 0, 3, '#a87b3c', (.8, 0, 0, 0)); s.cube(u + 5.8, v - 3, u + 6, v + 3, 0, 3, '#a87b3c', (.8, 0, 0, 0))
        s.add('boat_pirate', u, v, 80, .6)
        u, v = g(1200, 330); s.cube(u - 4, v, u + 4, v + .4, 0, 5, '#8d949c', (.4, .2, 0, 0)); [s.cube(u - 3.6 + k * 1.2, v - .04, u - 3.2 + k * 1.2, v, .6, 4.4, '#e8edf0', (.4, 0, .4, 0), solid=False) for k in range(7)]; s.add('spaceship_fighter', u - 1, v - 5, 40, 1.1, 1.6)
        u, v = g(1130, 262); s.add('beast_mushroom', u, v, 10, 4.2); s.add('beast_mushroom', u + 6, v - 1, -20, 3.1); u, v = g(905, 236); s.add('ghost_cute', u, v, 0, 4.4, 1.5, anim='wave', t=.3)
        u, v = g(1190, 470); s.add('dino_trex', u, v, -50, .8); u, v = g(1290, 640); s.add('mech_blue', u + 1.5, v, -28, .8)
        u, v = g(210, 330); s.add('stage_stage_big', u - 5, v + 3, 10, .8)
        if s.roof:
            for t, x, y, z, w, h, a, b in (('COSPLAY\nZONE', 520, 292, 5.6, 5.6, 5.0, '#12747f', '#f5efe0'), ("MAKERS'\nALLEY", 276, 250, 5.8, 6.4, 4.6, '#f2b01e', '#4a2508'), ('GAMES\nHALL', 1050, 258, 5.8, 5.6, 4.0, '#b3261f', '#f5efe0')):
                u, v = g(x, y); s.hang(t, u, v, z, w, h, a, b, -8)

    def sky(s, W, H):
        a = np.linspace(0, 1, H)[:, None, None]; x = np.linspace(-1, 1, W)[None, :, None]; c = rgb('#3a2358') * (1 - a) + rgb('#e8742a') * a; c = c + (rgb('#ffb347') - c) * np.exp(-(x * 1.4 + .15) ** 2 * 4 - (a - .75) ** 2 * 6) * .8
        im = Image.fromarray((np.clip(np.broadcast_to(c, (H, W, 3)), 0, 1) * 255).astype(np.uint8)); d = ImageDraw.Draw(im); r = random.Random(3)
        for k, col in ((.55, '#7a3040'), (.72, '#4a2140'), (.86, '#2a1630')):
            p = [(0, H)]; x = 0
            while x < W + 60: p.append((x, H * k + r.uniform(-50, 40))); x += r.uniform(30, 90)
            d.polygon(p + [(W, H)], fill=col)
        return im
    def screen(s):
        im = Image.new('RGB', (320, 180), '#0f3a4c'); d = ImageDraw.Draw(im)
        d.rectangle([0, 120, 320, 180], fill='#1d7a8a'); d.polygon([(90, 120), (160, 40), (230, 120)], fill='#7fd6de'); d.ellipse([225, 20, 275, 70], fill='#f4e8b0'); return im

    NAMES = 'DICE DEN|COMIC PIT|WIG WORLD|FOAM & GLORY|TINY SWORDS|INK CLUB|RETRO ROOM|BIG ROBOT|POTIONS|CARD CAVE|PIN PARTY|MASK SHOP|SPACE STUFF|OLD GAMES|DRAGON CO.|SLIME INC.|PLUSH PLANET|ZINE SCENE'.split('|')
    def booths(s, a, c, b, d):
        """A block of small booths, back to back, each open to its aisle."""
        r = s.r; far = c > 100; mid = (a + b) / 2; hue = r.choice([(RED, YEL, WHI, YEL)] * 3 + [('#141416',), ('#2a4f9c', WHI), ('#1f7a72', YEL), ('#5b2a86', WHI)])
        s.drape(mid, c, mid, d, 2.5, hue); s.full[int((a + .2 - s.U0) / s.cell):int((b - .2 - s.U0) / s.cell), int((c - s.V0) / s.cell):int((d - s.V0) / s.cell)] |= True
        s.drape(a + .4, c, b - .4, c, r.choice([1.0, 2.5, 2.5]), hue, solid=False)
        for v in np.arange(c + 1.6, d - .5, 3.2):
            for side, u, yaw in ((-1, a, -90), (1, b, 90)):
                if side == 1 and u > 12 and far: continue
                if r.random() < .5: s.drape(mid, v + 1.6, u - side * 1.1, v + 1.6, 1.0 if r.random() < .5 else 2.4, hue, solid=False)
                col = r.choice(CLOTH + [RED, YEL, WHI] * 3); x = u - side * .7
                s.cube(x - .38, v - 1.2, x + .38, v + 1.2, 0, .78, col, (.85, 0, 0, 0), solid=False)
                for _ in range(2 if far else 6):
                    q = r.uniform(.12, .34); s.cube(x + r.uniform(-.28, .1), v + r.uniform(-1.1, .8), x + r.uniform(.12, .3), v + r.uniform(.8, 1.1) if r.random() < .1 else v + r.uniform(-.3, .3) + .1, .78, .78 + q, r.choice(CLOTH + ['#e8e4da', '#3aa6e0', '#f07ab8', '#f2c230']), solid=False) if False else s.box_on(x, v, col)
                i = mid + side * (abs(u - mid) * .45)
                if not far or r.random() < .4: s.add(r.choice(['shop_gondola_food', 'shop_clothes_rack', 'shop_gondola_drinks', 'market_stall_cloth', 'cabinet_red', 'cabinet_blue', 'cabinet_purple', 'office_bookcase_school', 'fair_prize_shelf', 'market_stall_weapons', 'armor_stand' if 'armor_stand' in index() else 'shop_mannequin', 'weapon_rack_full']), i, v + r.uniform(-.4, .4), yaw, 1.0, solid=False)
                if r.random() < (.35 if far else .55):
                    p, q = r.choice([('#12747f', '#f5efe0'), ('#b3261f', '#ffe9a8'), ('#17171c', '#f2b01e'), ('#f2b01e', '#2a1608'), ('#5b2a86', '#f5efe0'), ('#e8e4da', '#b3261f')]); s.board(s.sign(r.choice(s.NAMES), 2.4, .7, p, q), mid + side * .12, v, 2.55, 2.6, .75, yaw)
                    if r.random() < .5: s.board(s.sign(r.choice(s.NAMES).replace(' ', '\n'), 1, .6, p, q), u - side * .3, v - 1.35, 0, .8, 2.0, r.choice([0, yaw]))
    def box_on(s, x, v, col):
        r = s.r; q = r.uniform(.1, .42); w = r.uniform(.14, .4); s.shape(box(w, q, r.uniform(.12, .3), r.choice(CLOTH + ['#e8e4da', '#3aa6e0', '#f07ab8', '#f2c230', '#35b56a'])).at(AX), x + r.uniform(-.2, .2), v + r.uniform(-1.0, 1.0), .78, r.uniform(0, 90), solid=False)
    def big(s, a, c, b, d):
        r = s.r; u, v = (a + b) / 2, (c + d) / 2; k = r.choice(['ride_bouncy_castle', 'space_rocket', 'mech_heavy', 'beast_kraken', 'dragon_gold', 'aircraft_ufo', 'dino_triceratops', 'boat_viking', 'slime_king', 'aircraft_balloon_rainbow', 'dragon_blue'])
        w = index()[k]['size']; z = min((b - a) * .82 / max(w[0], .1), 11 * .8 / max(w[2], .1), 8.5 / w[1]); s.add(k, u, v, r.uniform(-60, 60), z, 0 if index()[k]['pivot'] == 'base' else w[1] * z / 2)
        s.full[int((a + .2 - s.U0) / s.cell):int((b - .2 - s.U0) / s.cell), int((c - s.V0) / s.cell):int((d - s.V0) / s.cell)] |= True
        for p in ((a, c, b, c), (a, d, b, d), (a, c, a, d), (b, c, b, d)): s.drape(*p, 1.0, r.choice([(YEL,), (RED, YEL)]))

    # -- the people
    def crowd(s):
        r = s.r; rn = np.random.RandomState(5); kinds = []; N = 240 if not s.toys else 200
        for i in range(N):
            if s.toys: q, pose = toy(r); p = blocky(q, pose, s.toys if s.toys is not True else 1.0)
            else: q, pose = visitor(r); p = human(q, pose, 1.06)
            kinds.append((mesh(p, s.mats, 'person'), str(pose)))
        s.targets = {}
        spots = dict(moth=(905, 634), shark=(560, 585), box=(1088, 556), pumpkin=(352, 470), mushroom=(690, 700))
        for k, t in TARGETS.items():
            p = blocky(t, big=s.toys if s.toys is not True else 1.0) if s.toys else human(t['human'], 'hold' if t['human'].get('hold') else 'hips', 1.06)
            u, v = ground(*spots[k]); w = HALL @ np.array([u, v, 0, 1]); s.targets[k] = (w[:3], p); face = math.degrees(math.atan2(w[0], w[1]))
            put(mesh(p, s.mats, k), move(*w[:3]) @ rot('z', (-face if s.wedge else -17) + {'moth': 12, 'shark': -15, 'box': 18, 'pumpkin': 20, 'mushroom': -10}[k]), k)
        taken = {}; T = np.array([w[:2] for w, _ in s.targets.values()]); done = 0; tries = 0; gap = .62 if not s.toys or s.toys is True else .74
        # near people first, then thinner with distance, only where the camera looks
        while done < s.n and tries < 400000:
            tries += 1; Y = 9 + 150 * rn.rand() ** 1.35; X = (rn.rand() * 2 - 1) * (Y * .66 + 2)
            if not s.wedge: X, Y = -30 + 66 * rn.rand(), 6 + 62 * rn.rand()
            q = np.linalg.inv(HALL) @ np.array([X, Y, 0, 1]); u, v = q[:2]
            i, j = int((u - s.U0) / s.cell), int((v - s.V0) / s.cell)
            if not (0 <= i < s.full.shape[0] and 0 <= j < s.full.shape[1]) or s.full[i, j]: continue
            on = any(a <= u <= c and b <= v <= d for a, b, c, d in s.carpet)
            if not on and rn.rand() < .22: continue
            near = (T - [X, Y]); L = np.hypot(X, Y); d = np.array([X, Y]) / L; along = near @ d; side = np.abs(near @ np.array([-d[1], d[0]]))
            if ((np.hypot(*near.T) < .95) | ((along > 0) & (along < 5.6 * L / 20) & (side < .68))).any(): continue
            k = (int(X / gap), int(Y / gap)); g = gap * (1 if Y < 60 else 1.15)
            if any((X - a) ** 2 + (Y - b) ** 2 < g * g for x in (-1, 0, 1) for y in (-1, 0, 1) for a, b in taken.get((k[0] + x, k[1] + y), ())): continue
            taken.setdefault(k, []).append((X, Y)); me, pose = kinds[rn.randint(len(kinds))]
            yaw = (TURN + rn.choice([0, 180, 0, 180, 90, -90]) + rn.normal() * 25) if 'walk' in pose else rn.rand() * 360
            put(me, move(X, Y, 0) @ rot('z', yaw) @ size(.93 + .12 * rn.rand()), 'person'); done += 1
        print('people', done, 'tries', tries, 'things', len(bpy.data.objects))
