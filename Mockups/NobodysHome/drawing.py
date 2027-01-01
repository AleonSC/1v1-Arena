"""The same moment in lines and patches of colour, the way a kid would draw it. Crayons and light bulbs both start from this."""
import math, random
from moment import *
K = dict(red='#d8342b', orange='#f08a24', yellow='#f4c11f', green='#3a9a4b', lime='#8fc04a', blue='#2f62b8', sky='#6fb0e0', purple='#7a4aa8', pink='#ee86a6', brown='#8a5230', black='#2a2628', grey='#8d8d95', skin='#f0b98c', tan='#a86c42', white='#fbf7ec')

class Drawing:
    def __init__(s): s.items = []; s.R = random.Random(7)
    def line(s, pts, col='black', w=.07, tag='', close=False): s.items.append(('line', [tuple(p) for p in pts] + ([tuple(pts[0])] if close else []), col, w, tag))
    def area(s, pts, col, a=45, tag='', gap=.11, w=.1): s.items.append(('area', [tuple(p) for p in pts], col, (a, gap, w), tag))
    def rect(s, x0, z0, x1, z1, col='black', fill=None, a=45, w=.07, tag='', **k):
        p = [(x0, z0), (x1, z0), (x1, z1), (x0, z1)]
        if fill: s.area(p, fill, a, tag, **k)
        s.line(p, col, w, tag, True)
    def round(s, x, z, r, col='black', fill=None, rz=None, w=.07, tag='', a=45, t0=0, t1=math.tau, n=22, **k):
        p = [(x + math.cos(t0 + (t1 - t0) * i / n) * r, z + math.sin(t0 + (t1 - t0) * i / n) * (rz or r)) for i in range(n + 1)]
        if fill: s.area(p, fill, a, tag, **k)
        s.line(p, col, w, tag)
    def text(s, t, x, z, size, col, a=0, tag='text', bold=0): s.items.append(('text', t, (x, z), size, col, a, bold, tag))

def person(d, j, shirt, legs, skin, kind):
    hip, ch, hd = j['hip'], j['chest'], j['head']; f = 'who'
    for e, h in zip(j['knees'], j['feet']): d.line([hip, e, h], legs, .2, f); d.round(h[0] + .08, h[1], .15, 'black', 'brown', .11, tag=f, gap=.06)
    for e, h in zip(j['elbows'], j['hands']): d.line([ch, e, h], shirt, .17, f); d.round(*h, .11, 'black', skin, tag=f, gap=.05)
    L = math.hypot(ch[0] - hip[0], ch[1] - hip[1]); u = ((ch[0] - hip[0]) / L, (ch[1] - hip[1]) / L); n = (u[1], -u[0]); at = lambda a, b: (hip[0] + u[0] * a + n[0] * b, hip[1] + u[1] * a + n[1] * b)
    b = [at(-.18, -.3), at(-.18, .3), at(L + .12, .24), at(L + .12, -.24)]; d.area(b, 'white' if kind == 'burglar' else shirt, 20, f, gap=.06)
    if kind == 'burglar': [d.line([at(-.08 + i * .19, -.28), at(-.08 + i * .19, .28)], shirt, .1, f) for i in range(5)]
    d.line(b, 'black', .06, f, True)
    t = math.radians(j['tilt']); q = lambda a, b: (hd[0] + math.cos(t) * a + math.sin(t) * b, hd[1] - math.sin(t) * a + math.cos(t) * b); d.round(*hd, .48, 'black', skin, tag=f, gap=.06, w=.06)
    if kind == 'burglar':
        d.area([q(-.46, -.06), q(.46, -.06), q(.46, .22), q(-.46, .22)], 'black', 10, f, gap=.05, w=.08); [d.round(*q(s + .05, .08), .1, 'black', 'white', tag=f + 'eye', gap=.03, w=.03) for s in (-.18, .2)]; [d.round(*q(s + .09, .08), .03, 'black', tag='fine', w=.05) for s in (-.18, .2)]
        c = [q(-.47, .2), q(-.36, .5), q(0, .62), q(.36, .5), q(.47, .2)]; d.area(c, 'red', 70, f, gap=.06); d.line(c, 'black', .06, f, True); d.round(*q(0, .7), .12, 'red', 'red', tag=f, gap=.05); d.round(*q(.05, -.25), .11, 'black', 'red', .13, tag=f, gap=.05, w=.05)
    else:
        [d.round(*q(s - .07, .06), .035, 'black', tag='fine', w=.07) for s in (-.16, .16)]; d.line([q(-.24, -.14), q(-.12, -.25), q(.06, -.26), q(.2, -.14)], 'red', .06, 'fine')
        [d.line([q(-.44 + i * .1, .18 + .24 * math.sin(i / 9 * math.pi)), q(-.5 + i * .112, .4 + .26 * math.sin(i / 9 * math.pi))], 'brown', .11, f) for i in range(10)]

def draw():
    d = Drawing(); R = d.R
    for (z, a, b), c, an in ((ROOMS['hall'], 'lime', 50), (ROOMS['living'], 'yellow', 35), (ROOMS['kitchen'], 'orange', 120), (ROOMS['bath'], 'sky', 60), (ROOMS['parents'], 'pink', 130), (ROOMS['bedroom'], 'purple', 40)): d.area([(a, z), (b, z), (b, z + 3), (a, z + 3)], c, an, 'wall', gap=.2, w=.11)
    d.area([(0, 6), (20, 6), (18.4, 7.95), (10, 9.2), (1.6, 7.95)], 'brown', 25, 'wall', gap=.3, w=.1)
    for z in (0, 3, 6): d.line([(-.15, z), (20.2, z)], 'black', .12, 'house')
    for x, z in DOORS: d.line([(x, z + 3), (x, z + (2.2 if (x, z) != (20, 0) else 0))] if x not in (14, 13) else [(x, z), (x, z + 3)], 'black', .11, 'house')
    d.line([(0, 2.2), (0, 6)], 'black', .11, 'house'); d.line([(20, 0), (20, 6)], 'black', .11, 'house'); d.line(ROOF, 'red', .3, 'roof'); d.line([(x, z + .24) for x, z in ROOF], 'red', .2, 'roof2'); d.rect(13.4, 9.05, 14.6, 10.3, 'black', 'red', 90, tag='roof2')
    for i in range(4): x = 14.0 + i * .32; d.round(x + .1, 10.65 + i * .33, .2 + i * .08, 'grey', tag='fine', w=.07)
    cols = ['red', 'yellow', 'green', 'blue', 'pink']; i = 0
    for (x0, z0), (x1, z1) in zip(ROOF, ROOF[1:]):
        m = round(math.hypot(x1 - x0, z1 - z0) / .62)
        for t in range(m): f = (t + .5) / m; x, z = x0 + (x1 - x0) * f, z0 + (z1 - z0) * f - .32; d.round(x, z, .1, cols[i % 5], cols[i % 5], .14, tag='bulb', gap=.05, w=.05); i += 1
    # windows
    for a, b, c, e in ((9.6, 1.2, 11.2, 2.45), (1.0, 4.5, 2.0, 5.4), (9.7, 4.2, 10.8, 5.3), (15.0, 4.2, 16.2, 5.4)): d.rect(a, b, c, e, 'black', 'blue', 20, tag='window', gap=.09); d.line([((a + c) / 2, b), ((a + c) / 2, e)], 'black', .05, 'fine'); d.line([(a, (b + e) / 2), (c, (b + e) / 2)], 'black', .05, 'fine')
    # hall
    st = [(1.2, 0)]
    for k in range(10): st += [(1.2 + k * .37, (k + 1) * .3), (1.2 + (k + 1) * .37, (k + 1) * .3)]
    d.area(st + [(4.9, 0)], 'brown', 90, 'stuff', gap=.13); d.line(st, 'brown', .1, 'stairs'); d.rect(-.95, .02, -.1, 2.15, 'black', 'red', 80, tag='door'); d.round(-.3, 1.0, .06, 'yellow', 'yellow', tag='fine')
    for k, c in enumerate(('red', 'yellow', 'blue', 'green', 'pink')): d.round(5.1 + (k % 3) * .3 - (.15 if k > 2 else 0), .14 + (.22 if k > 2 else 0), .12, c, c, tag='trap', gap=.05, w=.05)
    # living room
    d.rect(6.4, 0, 7.05, 1.3, 'black', 'red', 90, tag='stuff'); d.rect(6.25, 1.3, 7.2, 1.5, 'black', 'brown', 5, tag='stuff')
    d.rect(10.6, .45, 12.0, 1.15, 'black', 'blue', 60, tag='stuff'); d.rect(10.45, .12, 12.15, .62, 'black', 'blue', 20, tag='stuff')
    T = [(12.4, .4), (13.0, 1.15), (12.65, 1.12), (13.1, 1.75), (12.85, 1.72), (13.2, 2.45), (13.5, 1.72), (13.25, 1.75), (13.72, 1.12), (13.4, 1.15), (13.92, .4)]; d.area(T, 'green', 80, 'tree', gap=.08); d.line(T, 'green', .1, 'tree', True); d.line([(13.15, .4), (13.15, .05)], 'brown', .16, 'tree')
    for x, z, c in ((12.75, .6, 'red'), (13.3, .7, 'yellow'), (13.1, 1.3, 'red'), (13.3, 1.9, 'yellow'), (13.6, .55, 'blue'), (12.95, .95, 'blue')): d.round(x, z, .07, c, c, tag='bulb', gap=.04, w=.05)
    star = [(13.2 + math.sin(k * math.pi / 5) * (.22 if k % 2 == 0 else .09), 2.6 + math.cos(k * math.pi / 5) * (.22 if k % 2 == 0 else .09)) for k in range(10)]; d.line(star, 'yellow', .08, 'star', True)
    for x, z, i in CARS:
        c = ('red', 'green', 'blue', 'orange', 'purple')[i]; b = [(x - .26, z + .08), (x - .26, z + .2), (x - .12, z + .22), (x - .07, z + .34), (x + .1, z + .34), (x + .15, z + .22), (x + .27, z + .18), (x + .27, z + .08)]; d.area(b, c, 30, 'trap', gap=.05); d.line(b, c, .06, 'trap', True); [d.round(x + s, z + .07, .055, 'black', tag='fine', w=.07) for s in (-.15, .15)]
    # kitchen
    d.rect(14.5, .05, 15.4, 2.1, 'black', 'sky', 85, tag='stuff'); d.line([(14.5, 1.4), (15.4, 1.4)], 'black', .06, 'stuff'); d.rect(15.75, .02, 17.2, .98, 'black', 'white', tag='stuff'); d.rect(16.0, .2, 16.9, .7, 'black', 'grey', 45, tag='fine'); d.round(16.2, 1.2, .2, 'black', 'red', .16, tag='stuff', gap=.05); d.rect(17.9, .75, 19.2, 2.2, 'brown', 'brown', 0, tag='stuff', gap=.2); d.rect(18.1, .9, 19.0, 1.9, 'black', 'black', 60, tag='fine', gap=.07)
    d.round(13.72, 1.08, .09, 'red', 'red', tag='hot', gap=.04); [d.line([(13.72 + math.cos(a) * .17, 1.08 + math.sin(a) * .17), (13.72 + math.cos(a) * .33, 1.08 + math.sin(a) * .33)], 'orange', .06, 'fine') for a in (1.6, 2.4, 3.2, 4.0, 4.8)]
    # bathroom
    d.line([(.4, 3.95), (.5, 3.3), (.75, 3.15), (2.1, 3.15), (2.35, 3.3), (2.5, 3.95)], 'black', .08, 'stuff', True); d.area([(.55, 3.9), (.65, 3.3), (2.2, 3.3), (2.3, 3.9)], 'blue', 5, 'stuff', gap=.12); d.round(1.6, 4.08, .15, 'yellow', 'yellow', .12, tag='duck', gap=.05); d.round(1.75, 4.25, .09, 'yellow', 'yellow', tag='duck', gap=.05); d.line([(2.8, 3.02), (2.9, 3.4), (3.25, 3.4), (3.25, 4.0), (3.45, 4.0), (3.42, 3.3), (3.2, 3.02)], 'black', .07, 'stuff', True)
    for x, z in ((4.15, 3), (14.25, 3)):
        for s in (-.27, .27): d.line([(x + s, z + .03), (x + s, z + 3.1)], 'brown', .09, 'ladder')
        for k in range(8): d.line([(x - .27, z + .3 + k * .36), (x + .27, z + .3 + k * .36)], 'brown', .07, 'ladder')
    # their parents' room, the rug with nothing under it, the bedroom
    d.rect(5.5, 3.3, 8.3, 3.8, 'black', 'pink', 20, tag='stuff', gap=.08); d.rect(6.5, 3.25, 8.35, 3.95, 'black', 'red', 110, tag='stuff', gap=.09); d.line([(5.4, 3.02), (5.4, 4.5)], 'brown', .14, 'stuff'); d.rect(8.7, 3.02, 9.2, 3.55, 'black', 'brown', 90, tag='stuff'); d.area([(8.62, 3.9), (9.28, 3.9), (9.1, 4.3), (8.8, 4.3)], 'yellow', 30, 'stuff', gap=.06); d.line([(8.62, 3.9), (9.28, 3.9), (9.1, 4.3), (8.8, 4.3)], 'black', .06, 'stuff', True); d.line([(8.95, 3.55), (8.95, 3.9)], 'black', .06, 'stuff')
    d.line([(9.6, 3.1), (11.1, 3.1)], 'red', .16, 'trap'); [d.line([(x, 3.05), (x + s, 3.2)], 'red', .05, 'fine') for x, s in ((9.55, -.1), (11.15, .1))]; d.area([(9.85, 2.98), (10.85, 2.98), (10.85, 2.78), (9.85, 2.78)], 'black', 60, 'fine', gap=.05)
    d.rect(16.6, 3.3, 19.4, 3.75, 'black', 'blue', 15, tag='stuff', gap=.08); d.line([(16.5, 3.02), (16.5, 4.4)], 'red', .14, 'stuff'); d.line([(19.5, 3.02), (19.5, 4.1)], 'red', .14, 'stuff'); d.rect(16.65, 3.75, 17.25, 4.0, 'black', 'white', tag='stuff')
    d.area([(17.3, 5.25), (17.9, 5.25), (17.95, 5.1), (17.2, 5.1)], 'grey', 10, 'trap', gap=.04); I = [(17.2, 5.08), (17.98, 5.08), (17.85, 5.3), (17.35, 5.3)]; d.line(I, 'black', .06, 'trap', True); d.line([(17.4, 5.3), (17.45, 5.48), (17.78, 5.48), (17.82, 5.3)], 'black', .07, 'trap'); d.line([(17.6, 5.48), (17.6, 5.95)], 'grey', .05, 'string')
    # attic
    for x, z, w, h in ((1.7, 6, 1.0, .8), (17.4, 6, 1.1, .8), (17.5, 6.8, .8, .5), (12.6, 6, 1.5, .75)): d.rect(x, z + .03, x + w, z + h, 'black', 'orange' if w < 1.4 else 'brown', 60, tag='stuff', gap=.1); d.line([(x + w / 2, z), (x + w / 2, z + h)], 'black', .05, 'fine')
    g = [(7.9, 6.06), (8.1, 6.2), (8.6, 6.14), (9.0, 6.24), (9.6, 6.18), (9.9, 6.06)]; d.area(g, 'grey', 5, 'trap', gap=.05); d.line(g, 'black', .06, 'trap', True)
    x, z = PIG; z -= .22; d.round(x, z, .46, 'pink', 'pink', .36, tag='pig', gap=.05, w=.09); d.round(x - .47, z + .03, .11, 'red', 'pink', tag='pig', gap=.04, w=.05); d.line([(x - .3, z + .3), (x - .28, z + .5), (x - .1, z + .36)], 'pink', .09, 'pig'); [d.line([(x + s, z - .3), (x + s, z - .5)], 'pink', .12, 'pig') for s in (-.25, .25)]; d.line([(x - .1, z + .38), (x + .12, z + .38)], 'black', .07, 'fine'); d.round(x - .27, z + .12, .03, 'black', tag='fine', w=.06); d.line([(x + .46, z), (x + .56, z + .1), (x + .5, z + .16), (x + .62, z + .24)], 'pink', .06, 'pig')
    # the string, and the can on the end of it
    (px, pz), (cx, cz) = PIVOT, CAN; h1, h2 = KID['hands']; d.line([(cx, cz), (px, pz), h2, h1, (h1[0] - .3, h1[1] - .5), (h1[0] - .2, 3.2), (h1[0] - .6, 3.1)], 'grey', .06, 'string')
    L = math.hypot(cx - px, cz - pz); u = ((cx - px) / L, (cz - pz) / L); n = (-u[1], u[0]); at = lambda a, b: (cx + u[0] * a + n[0] * b, cz + u[1] * a + n[1] * b); c = [at(.1, -.3), at(.1, .3), at(.72, .28), at(.72, -.28)]; d.area(c, 'grey', 30, 'can', gap=.05); d.area([at(.22, -.28), at(.22, .28), at(.55, .28), at(.55, -.28)], 'green', 30, 'can', gap=.05); d.line(c, 'black', .07, 'can', True); d.line([at(.1, -.28), at(-.06, 0), at(.1, .28)], 'black', .05, 'can')
    person(d, KID, 'blue', 'blue', 'tan', 'kid'); person(d, BURGLAR, 'red', 'black', 'skin', 'burglar')
    x, z = TORCH; d.line([(x - .3, z + .15), (x, z)], 'yellow', .16, 'torch'); d.line([(x - .02, z + .1), (x + .07, z - .1)], 'black', .07, 'fine')
    return d
