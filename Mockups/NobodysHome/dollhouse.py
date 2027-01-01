"""python dollhouse.py [size .5] [samples 24]: painted wood, printed paper and tiny bulbs, on the floor by the real tree."""
import sys, kit
from house import *
from PIL import Image, ImageDraw

def paper(kind, a, b, c=None):
    """Wallpaper, a square metre that repeats."""
    p = os.path.join(WORK, f'{kind}{a}{b}.png'.replace('#', '')); n = 512; im = Image.new('RGB', (n, n), a); d = ImageDraw.Draw(im); c = c or b
    if kind == 'stripe': [d.rectangle((i * 128, 0, i * 128 + 60, n), b) for i in range(4)]; [d.rectangle((i * 128 + 92, 0, i * 128 + 97, n), c) for i in range(4)]
    if kind == 'check': [d.rectangle((i * 128, j * 128, i * 128 + 127, j * 128 + 127), b) for i in range(4) for j in range(4) if (i + j) % 2]
    if kind == 'tile': [(d.line((i * 128, 0, i * 128, n), b, 9), d.line((0, i * 128, n, i * 128), b, 9)) for i in range(5)]
    if kind == 'flower':
        for i in range(4):
            for j in range(4):
                x, y = i * 128 + (64 if j % 2 else 0), j * 128 + 64
                for o in (0, n): [d.ellipse((x - o + math.cos(k * 1.257) * 19 - 15, y + math.sin(k * 1.257) * 19 - 15, x - o + math.cos(k * 1.257) * 19 + 15, y + math.sin(k * 1.257) * 19 + 15), b) for k in range(5)]; d.ellipse((x - o - 11, y - 11, x - o + 11, y + 11), c)
    if kind == 'star':
        for i in range(4):
            for j in range(4): x, y = i * 128 + (96 if j % 2 else 32), j * 128 + 64; r = 26 if (i + j) % 3 else 15; d.polygon([(x + math.sin(k * math.pi / 5) * r * (1 if k % 2 == 0 else .42), y - math.cos(k * math.pi / 5) * r * (1 if k % 2 == 0 else .42)) for k in range(10)], b)
    im.save(p); return p
PAPERS = {}
def make(c, f):
    n = Nodes(c + f); p = n.pos()
    if f in ('glow', 'bulb', 'shade', 'pane'):
        n.colour(c); n.set(Emission_Color=(*lin(c), 1), Emission_Strength={'glow': 5, 'bulb': 9, 'shade': 2.2, 'pane': .55}[f], Roughness=.5); return n.m
    if f == 'paper':
        g = n.pos((1.25,) * 3, True, False); n.colour(n.mix(n.image(PAPERS[c], g), '#5b3a20', n.ramp(n.noise(g, .9), (.5, 0.), (.85, .28)))); n.set(Roughness=.75); n.bump(n.noise(g, 160, 2), .12, .004); return n.m
    if f in ('wood', 'boards'):
        g = n.noise(n.pos((1.1, 9, 9) if f == 'wood' else (.7, 7, 16)), 3, 6, .62); n.colour(n.mix(c, '#3a1d0c', n.ramp(g, (.38, 0.), (.66, .5)))); n.set(Roughness=.42, Coat_Weight=.25, Coat_Roughness=.2); n.bump(g, .18, .01); return n.m
    if f == 'ply': w = n.add('TexWave', bands_direction='Z'); w.inputs['Scale'].default_value = 7; w.inputs['Distortion'].default_value = 1.2; n.L.new(p, w.inputs[0]); n.colour(n.mix('#d8ab6e', '#8a5a2c', w.outputs[1])); n.set(Roughness=.6); return n.m
    if f == 'shingle':
        g = n.pos((1, 1, 1)); b = n.add('TexBrick'); n.L.new(g, b.inputs[0]); b.inputs['Scale'].default_value = 1; b.inputs['Brick Width'].default_value = .42; b.inputs['Row Height'].default_value = .3; b.inputs['Mortar Size'].default_value = .018
        for i, k in ((1, c), (2, '#8f2f22'), (3, '#35100c')): b.inputs[i].default_value = (*lin(k), 1)
        n.colour(b.outputs[0]); n.set(Roughness=.6); return n.m
    if f == 'bricks':
        b = n.add('TexBrick'); n.L.new(n.pos((1, 1, 1), True), b.inputs[0]); b.inputs['Scale'].default_value = 1; b.inputs['Brick Width'].default_value = .36; b.inputs['Row Height'].default_value = .15; b.inputs['Mortar Size'].default_value = .014
        for i, k in ((1, c), (2, '#8c3a28'), (3, '#e0cdb0')): b.inputs[i].default_value = (*lin(k), 1)
        n.colour(b.outputs[0]); n.set(Roughness=.6, Coat_Weight=.15); return n.m
    if f == 'tree': g = n.noise(p, 26, 4, .7); n.colour(n.ramp(g, (.3, '#0c2a17'), (.7, c))); n.set(Roughness=.9); n.bump(g, 1, .09); return n.m
    if f == 'cloth': g = n.noise(p, 90, 2); n.colour(n.mix(c, '#000000', n.ramp(g, (.4, .22), (.7, 0.)))); n.set(Roughness=.95, Sheen_Weight=.4); n.bump(g, .5, .012); return n.m
    if f == 'snow': g = n.noise(p, 3.2, 8, .65); n.colour(c); n.set(Roughness=.9, Subsurface_Weight=.25, Subsurface_Scale=.2); n.bump(g, .7, .25); return n.m
    if f == 'dark': n.colour(c); n.set(Roughness=.9); return n.m
    if f == 'metal': n.colour(c); n.set(Metallic=1, Roughness=.28); return n.m
    if f == 'mirror': n.colour(c); n.set(Metallic=1, Roughness=.08); return n.m
    if f == 'stripes':   # a knitted jersey, painted on
        a, b = c.split('/'); s = n.add('SeparateXYZ'); n.L.new(p, s.inputs[0]); w = n.add('Math', operation='FRACT'); k = n.add('Math', operation='MULTIPLY'); k.inputs[1].default_value = 4.4; n.L.new(s.outputs[2], k.inputs[0]); n.L.new(k.outputs[0], w.inputs[0]); n.colour(n.mix(a, b, n.ramp(w.outputs[0], (.49, 0.), (.51, 1.)))); n.set(Roughness=.4, Coat_Weight=.35, Coat_Roughness=.18); return n.m
    g = n.noise(p, 1.6, 3); n.colour(n.mix(c, '#2a1a10', n.ramp(g, (.5, 0.), (.8, .16)))); n.set(Roughness=.22 if f == 'shiny' else .42, Coat_Weight=.6 if f == 'shiny' else .3, Coat_Roughness=.12 if f == 'shiny' else .25); n.bump(n.noise(p, 40, 2), .05, .006); return n.m
kit.make = make

P = dict(wood='#b87a3e', white='#f1e6d0', red='#c8321f', blue='#2c5fa8', green='#3d7f45', yellow='#eeb42e', pink='#e58a98', mint='#8fc9ae', aqua='#7fc4cf', pine='#2f6b3c', brick='#b4523a', rug='#9c2f2a', brown='#8a5430', card='#c69a63', tape='#e6d3a6')
def wall(kind, *c): k = kind + ''.join(c); PAPERS[k] = paper(kind, *c); return k, 'paper'

def doll(j, body, trousers, skin, y, hat=None, hair=None, mask=False, face=1, shoe='#3a2a24', look=.0):
    """Turned wood: a peg for a body, beads for hands, and a painted face."""
    v = lambda p, dy=0: Vector((p[0], y + dy, p[1])); hip, ch, hd = v(j['hip']), v(j['chest']), v(j['head']); up = (ch - hip).normalized()
    lathe(hip - up * .26, ch + up * .2, [(0, .2), (.03, .28), (.1, .33), (.55, .33), (.85, .27), (.97, .17), (1, .1)], *body)
    lathe(hip - up * .28, hip + up * .02, [(0, .22), (.1, .3), (.3, .338), (1, .34)], trousers, 'paint')
    for i, (e, h) in enumerate(zip(j['elbows'], j['hands'])):
        s = -.24 if i else .24; q, a, b = ch + Vector((0, s, .0)), v(e, s * 1.5), v(h, s * 1.3); rod(q, a, .1, *body); ball(a, .105, *body); rod(a, b, .1, *body, r2=.085); ball(b, .135, skin, 'paint')
    for i, (e, h) in enumerate(zip(j['knees'], j['feet'])):
        s = -.17 if i else .17; q, a, b = hip + Vector((0, s, -.05)), v(e, s * 1.2), v(h, s * 1.3); rod(q, a, .125, trousers); ball(a, .125, trousers); rod(a, b, .12, trousers, r2=.1); d = (b - a).normalized(); t = Vector((-d.z, 0, d.x)) * face * -1; t = t if (t.x * face > 0 or i) else -t; t = Vector((abs(d.z), 0, -d.x * (1 if d.z < 0 else -1))) * face if abs(d.z) > .2 else Vector((0, 0, 1)); ball(b + t * .1, .15, shoe, 'shiny', (1.45, .9, .8), (0, -math.atan2(t.z, t.x), 0))
    r = .46; ball(hd, r, skin, 'paint'); tl = math.radians(j['tilt']); f = lambda a, b, k=1.0: hd + Vector((math.cos(tl) * math.sin(a) * math.cos(b) + math.sin(tl) * math.sin(b), -math.cos(a) * math.cos(b), -math.sin(tl) * math.sin(a) * math.cos(b) + math.cos(tl) * math.sin(b))) * r * k
    o = look
    if mask:
        pts = [f(o + a, .12, 1.0) for a in [i * .12 - 1.5 for i in range(26)]]; rope(pts, .135, '#1c1a1e', 'paint', True)
    for s in (-.36, .36):
        ball(f(o + s, .13, 1.16 if mask else .97), .1 if mask else .085, '#fffdf4' if mask else '#241a18', 'shiny', (1, .55, 1.15))
        if mask: ball(f(o + s + .03, .12, 1.27), .04, '#1c1416', 'shiny', (1, .6, 1))
    ball(f(o + .05, -.13, 1.04), .075, '#e08a6a' if not mask else '#d9805f', 'paint')
    for s in (-.72, .72): ball(f(o + s, -.25, .965), .09, '#ec8a78', 'paint', (1, .35, .8))
    if mask: ball(f(o + .03, -.52, .97), .11, '#4a1512', 'shiny', (.9, .4, 1.1))
    else: rope([f(o + a, -.38 - .17 * math.cos(a * 3.2), 1.0) for a in (-.45, -.3, -.15, 0, .15, .3, .45)], .022, '#7a2418', 'paint', True)
    top = f(0, math.pi / 2, 1) - hd; top.normalize()
    if hair:
        for i in range(70):
            a, b = R.uniform(-math.pi, math.pi), R.uniform(.35, 1.5)
            if abs(a) < 1.0 and b < .75: continue
            ball(f(a, b, 1.0), R.uniform(.11, .16), hair, 'paint')
    if hat: lathe(hd + top * .17, hd + top * .62, [(0, r * .99), (.18, r * 1.0), (.5, r * .86), (.8, r * .5), (.97, r * .18), (1, .02)], hat[0], 'cloth', 36); lathe(hd + top * .12, hd + top * .28, [(0, r * 1.0), (.1, r * 1.09), (.9, r * 1.09), (1, r * 1.0)], hat[1], 'cloth', 36); ball(hd + top * .66, .13, hat[1], 'cloth')

def main(k, n):
    new()
    c = dict(ground=('#a3672f'), boards='boards', floor='#b3763a', part='#f1e6d0', partly='ply', trim=P['white'], roof='#a63a2a', roofed='shingle', chimney=P['brick'], bricks='bricks', attic=('#9a6a3c', 'boards'), pane='#2e56a0',
        hall=wall('stripe', '#3f7a5c', '#4f8c6a', '#e3cf94'), living=wall('flower', '#a8433a', '#c05a48', '#f0c56a'), kitchen=wall('check', '#f3dc92', '#f8ecc4'), bath=wall('tile', '#9fd6d8', '#f4f6ee'), parents=wall('flower', '#f0c9bc', '#e39a9a', '#f6e6a8'), bedroom=wall('star', '#2f4a7e', '#f2cf6a'),
        windows=dict(hall=[(2.2, 3.5, 1.9, 2.6)], living=[(9.6, 11.2, 1.2, 2.45)], bath=[(1.0, 2.0, 4.5, 5.4)], parents=[(9.9, 11.0, 4.3, 5.4)], bedroom=[(15.0, 16.2, 4.2, 5.4)], kitchen=[]))
    shell(c); furnish(P); g = pig('#f0919c'); ball((5.2, 1, 6), .001, '#ffffff')
    for x, z, i in [(a, b, i) for a, b, i in CARS]: car(x, z, i, [P['red'], P['yellow'], P['blue'], P['green']], .55 + (i % 2) * .22)
    doll(BURGLAR, ('#ece2cf/#c8321f', 'stripes'), '#2b2d36', '#e9b88e', .75, hat=('#26262c', '#c8321f'), mask=True, look=.3, shoe='#3b2c26'); doll(KID, ('#2c5fa8', 'paint'), '#3d74c4', '#b9794f', .8, hair='#3a2116', look=-.35, shoe='#f0e6d2')
    can('#c9ccd0', P['green']); (px, pz), (h1, h2) = PIVOT, KID['hands']; rope([(px, .75, pz - .2), (px, .75, pz + .1), (h2[0], .7, h2[1]), (h1[0], .9, h1[1]), (h1[0] - .25, .6, h1[1] - .5), (h1[0] - .35, .5, 3.06), (h1[0] - .7, .4, 3.05)], .025, '#f0e6d0', 'cloth')
    lathe((px, .75, 2.74), (px, .75, 2.84), [(0, .12), (1, .12)], '#e8b93a', 'metal')
    t, e = Vector((TORCH[0], .5, TORCH[1])), Vector((-.35, 0, .2)); rod(t, t + e, .07, P['yellow'], 'shiny'); lathe(t, t - e * .5, [(0, .07), (1, .13)], P['yellow'], 'shiny'); ball(t - e * .5, .1, '#fff2c0', 'bulb', (1, 1, 1)); light('SPOT', t - e * .6, 90, '#ffe9b0', t - e * 4, spot_size=.7, spot_blend=.6, shadow_soft_size=.05)
    # an iron over the bedroom, glue upstairs with a pair of shoes in it
    for dy in (0,): box(15.5, 16.2, .8, 1.15, 5.15, 5.3, '#c4c8ce', 'metal', .05); box(15.55, 16.1, .84, 1.11, 5.28, 5.42, P['red'], 'shiny', .05); rope([(15.62, .97, 5.4), (15.66, .97, 5.62), (16.0, .97, 5.62), (16.06, .97, 5.4)], .04, '#2a2226', 'paint', True); rope([(15.84, .97, 5.62), (15.84, .97, 5.98)], .025, '#f0e6d0', 'cloth')
    ball((9.4, .9, 6.0), .6, '#f3ecd2', 'shiny', (1.1, .7, .06)); ball((9.75, .75, 6.0), .4, '#f3ecd2', 'shiny', (1.1, .7, .07)); rod((10.35, 1.5, 6.1), (10.35, 1.5, 6.62), .17, '#f4f0e0', 'shiny'); lathe((10.35, 1.5, 6.62), (10.35, 1.5, 6.9), [(0, .15), (.5, .06), (1, .02)], P['red'], 'shiny')
    # bulbs along the roof, snow, and a fence
    cols = ['#ff3a24', '#ffc23a', '#3ad06a', '#3a8aff', '#ff6ab0']; i = 0
    for (x0, z0), (x1, z1) in zip(ROOF, ROOF[1:]):
        m = round(math.hypot(x1 - x0, z1 - z0) / .52); pts = [(x0 + (x1 - x0) * t / (m * 4), -.44, z0 + (z1 - z0) * t / (m * 4) - .05 - .07 * (1 - abs((t % 4) / 2 - 1))) for t in range(m * 4 + 1)]; rope(pts, .018, '#1f3a24')
        for t in range(m): a = pts[t * 4 + 2]; ball((a[0], a[1], a[2] - .08), .085, cols[i % 5], 'bulb', (.8, .8, 1.25)); i += 1
    box(-60, 80, -30, 40, -1.3, -1.1, '#7a4a28', 'boards', .001); q = [(-7, -.42)]
    for a in range(0, 101): x = -4.2 + 28.4 * a / 100; q.append((x, -.25 + .12 * math.sin(a * .5) + .07 * math.sin(a * 1.3) + (.1 if x < -.4 or x > 20.4 else -.12)))
    for x, y, r, s in [(-2.2, 1.5, 2.1, .2), (22.2, 1.4, 2.2, .2), (-3.5, .4, 1.5, .18), (23.5, .2, 1.5, .2), (3, -1.5, 3.4, .1), (9, -1.7, 3.9, .1), (16, -1.5, 3.8, .1), (20, -.9, 2.6, .12), (0, -.8, 2.6, .12), (24.6, 2.4, 1.7, .25), (-4.4, 2.6, 1.7, .25), (10, 0, 30, .024)]: ball((x, y, -1.3 if r == 30 else -.66), r, '#f4f6fb', 'snow', (1, .62, s))
    for (x0, z0), (x1, z1) in zip(ROOF, ROOF[1:]):   # cotton wool on the roof
        for t in range(16): f = (t + .5) / 16; ball((x0 + (x1 - x0) * f, R.uniform(.2, 3.0), z0 + (z1 - z0) * f + .3), R.uniform(.34, .62), '#f4f6fb', 'snow', (1.5, 1.6, .32), (0, -math.atan2(z1 - z0, x1 - x0), 0))
    ball((14.05, 2.05, 10.34), .7, '#f4f6fb', 'snow', (1, 1, .28))
    for s, x in ((1, -2.0), (1, 22.1)): tree(x, 2.6, -.3, 3.6 if x < 0 else 3.0, '#39784a', dots=('#ffd24a',))
    # the sign in front, and what's left: the clock and the band-aids
    words("NOBODY'S HOME", (10, -3.0, .0), 1.4, P['red'], 'shiny', 'LilitaOne.ttf', .16, .035)
    o = -4.0; box(.1, 2.9, -2.9, -2.6, -.9, .6, P['wood'], 'wood', .1); words('0:38', (1.5, -2.95, .0), 1.1, P['white'], 'shiny', 'LilitaOne.ttf', .03, .01)
    for i in range(5): x = 17.0 + i * .68; (rod((x, -2.8, -.9), (x, -2.8, .56), .25, '#f0c79a' if i < 3 else '#8a5a3a', 'paint' if i < 3 else 'wood', .2), i < 3 and box(x - .17, x + .17, -3.1, -2.95, -.16, .18, '#fbeedd', 'paint', .04))
    # lamps in the rooms, the moon through a window behind you, and a real tree a long way back
    for x, y, z, p, h in ((3.2, 1.2, 2.5, 26, '#ffb45e'), (8.6, .5, 2.6, 150, '#ffc98a'), (12.4, 1.0, 2.5, 30, '#ffb45e'), (7.5, 2.6, .5, 34, '#ff6a1e'), (16.9, 1.1, 2.55, 46, '#ffcf86'), (2.5, 1.1, 5.5, 34, '#dff0ff'), (9.25, 2.4, 4.3, 46, '#ffb45e'), (11.6, .6, 5.6, 44, '#ffc98a'), (16.8, 1.0, 5.4, 26, '#9fc0ff'), (5.2, .8, 8.2, 60, '#ffd28a'), (12.6, 1.2, 8.6, 30, '#ffb060')): light('POINT', (x, y, z), p * 1.5, h, shadow_soft_size=.16)
    light('AREA', (-16, -18, 24), 9000, '#7ea2ff', (10, 0, 4), size=5); light('AREA', (30, -16, 14), 2600, '#ffb070', (12, 0, 3), size=9); sky('#0c1222', .35)
    box(-60, 80, 34, 35, -2, 40, '#3a2230', 'cloth', .001)
    for i in range(230): a, b = R.uniform(-18, 38), R.uniform(-2, 17); w = 1 - abs(a - 25) / 10; ball((a, 29 + R.uniform(-2, 3), b), .17, cols[i % 5] if i % 3 else '#ffcf7a', 'bulb') if b < 20 * w + 2 or i % 6 == 0 else None
    camera((10, -33, 9.0), (10, 0, 4.25), 46.5, .16, 33.6); render('1-dollhouse', k, n, .7)
if __name__ == '__main__': main(float(sys.argv[1]) if len(sys.argv) > 1 else 1, int(sys.argv[2]) if len(sys.argv) > 2 else 96)
