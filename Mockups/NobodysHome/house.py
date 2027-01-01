"""The house, cut open, with everything in it. The look decides what it's all made of."""
from kit import *
from moment import *
R = random.Random(4)
Y = 3.5   # how deep the rooms are

def grid(x0, x1, z0, z1, holes, col, finish, y0=Y, y1=Y + .2):
    """A wall with windows in it."""
    xs = sorted({x0, x1, *[h[0] for h in holes], *[h[1] for h in holes]}); zs = sorted({z0, z1, *[h[2] for h in holes], *[h[3] for h in holes]})
    for a, b in zip(xs, xs[1:]):
        for c, d in zip(zs, zs[1:]):
            if not any(h[0] <= a and b <= h[1] and h[2] <= c and d <= h[3] for h in holes): box(a, b, y0, y1, c, d, col, finish, .001)
def window(x0, x1, z0, z1, frame='#f4ecdc', pane='#2a4a86'):
    box(x0 - .1, x1 + .1, Y - .06, Y + .05, z1, z1 + .13, frame); box(x0 - .16, x1 + .16, Y - .2, Y + .05, z0 - .12, z0, frame)
    for x in (x0 - .1, x1): box(x, x + .1, Y - .06, Y + .05, z0, z1, frame)
    m = (x0 + x1) / 2; box(m - .03, m + .03, Y - .01, Y + .04, z0, z1, frame, bevel=.01); box(x0, x1, Y - .01, Y + .04, (z0 + z1) / 2 - .03, (z0 + z1) / 2 + .03, frame, bevel=.01); box(x0, x1, Y + .1, Y + .13, z0, z1, pane, 'pane', .001)
def shell(c):
    """c: what each part is: walls by room, floors, partitions, roof."""
    box(-.25, 20.25, -.1, Y + .2, -.45, 0, c['ground'], c['boards']); W = c['windows']
    for z in (3, 6): box(-.1, 20.1, -.1, Y + .2, z - .2, z, c['floor'], c['boards'])
    for name, (z, a, b) in ROOMS.items():
        if name != 'attic': grid(a + .1, b - .1, z, z + 2.8, W.get(name, []), c[name][0], c[name][1]); box(a + .1, b - .1, Y - .05, Y, z, z + .2, c['trim'], bevel=.02); box(a + .1, b - .1, Y - .05, Y, z + 2.66, z + 2.8, c['trim'], bevel=.02)
        for w in W.get(name, []): window(*w, **({'frame': c['trim'], 'pane': c['pane']}))
    for x, z in DOORS:   # walls you look at from the side, with a doorway at the front
        box(x - .1, x + .1, 1.75, Y, z, z + 2.8, c['part'], c['partly']); box(x - .1, x + .1, -.1, 1.75, z + 2.3, z + 2.8, c['part'], c['partly']); box(x - .14, x + .14, 1.68, 1.82, z, z + 2.36, c['trim'], bevel=.02); box(x - .14, x + .14, -.14, 1.8, z + 2.24, z + 2.36, c['trim'], bevel=.02)
    # the attic, under a barn's roof
    P = [(-.3, 5.95), (20.3, 5.95), (20.35, 6.1), (18.45, 8.0), (10, 9.25), (1.55, 8.0), (-.35, 6.1)]; q = sheet(P, Y, Y + .2, c['attic'][0], c['attic'][1], .001)
    for (x0, z0), (x1, z1) in zip(ROOF, ROOF[1:]):
        L = math.hypot(x1 - x0, z1 - z0); a = math.atan2(z1 - z0, x1 - x0); o = box(-L / 2 - .05, L / 2 + .05, -.35, Y + .5, 0, .24, c['roof'], c['roofed'], .05); o.location = ((x0 + x1) / 2 - .0 - math.sin(a) * .1, (Y + .15) / 2, (z0 + z1) / 2 + math.cos(a) * .1); o.rotation_euler = (0, -a, 0)
    box(13.4, 14.7, 1.4, 2.7, 8.78, 10.2, c['chimney'], c['bricks']); box(13.28, 14.82, 1.28, 2.82, 10.1, 10.33, c['trim'])
def door(x, z, col, open_=True, knob='#e8b93a', hot=False):
    if open_: box(x + .12, x + 1.5, 1.66, 1.74, z + .02, z + 2.2, col); [box(x + .32, x + 1.3, 1.63, 1.68, z + a, z + b, col, bevel=.02) for a, b in ((.25, 1.0), (1.2, 1.95))]; ball((x + 1.35, 1.58, z + 1.05), .07, knob, 'metal')
    else:
        box(x - .05, x + .05, .05, 1.68, z + .02, z + 2.22, col); s = -1 if x > 10 else 1
        rod((x, .3, z + 1.05), (x + s * .2, .3, z + 1.05), .035, knob, 'metal'); ball((x + s * .26, .3, z + 1.05), .12, '#ff4a1c' if hot else knob, 'glow' if hot else 'metal')

def stairs(x0, x1, c, rail):
    n = 11
    for i in range(n): a = x0 + (x1 - x0) * i / n; box(a, x1 if i > n - 3 else a + (x1 - x0) / n * 1.9, 2.05, Y - .06, 3 * i / n + .02, 3 * (i + 1) / n - (.2 if i == n - 1 else 0), c, 'wood', .03)
    for i in range(0, n - 1): a = x0 + (x1 - x0) * (i + .5) / n; rod((a, 2.12, 3 * (i + 1) / n), (a, 2.12, 3 * (i + 1) / n + .62), .035, rail)
    rod((x0 + .05, 2.12, .9), (x1 - .75, 2.12, .9 + 3 * (x1 - x0 - .8) / (x1 - x0)), .06, rail); rod((x0 + .02, 2.12, 0), (x0 + .02, 2.12, 1.15), .08, rail); ball((x0 + .02, 2.12, 1.22), .12, rail)
def ladder(x, z, c, y=2.6):
    for s in (-.28, .28): rod((x + s, y, z), (x + s, y, z + 3.25), .05, c, 'wood')
    for i in range(8): rod((x - .28, y, z + .3 + i * .38), (x + .28, y, z + .3 + i * .38), .035, c, 'wood')
    box(x - .5, x + .5, y - .35, y + .35, z + 2.78, z + 3.03, '#1a1016', 'dark', .001)
def tree(x, y, z, h, green, trunk='#6b4226', dots=(), star='#ffd24a'):
    rod((x, y, z), (x, y, z + .4), .12, trunk, 'wood')
    for i in range(4): r = .98 - i * .22; a = z + .3 + i * h * .2; lathe((x, y, a), (x, y, a + h * .36), [(0, r * .55), (.02, r), (.07, r * 1.0), (.95, .05), (1, .01)], green, 'tree')
    for i in range(34):
        t = i / 34; lvl = int(t * 4); f = t * 4 % 1; r = (.98 - lvl * .22); a = i * 2.4; p = (x + math.cos(a) * r * (1 - .06), y + math.sin(a) * r * .94, z + .36 + lvl * h * .2)
        if math.sin(a) < .35 and dots: ball(p, .075, dots[i % len(dots)], 'bulb')
    sheet([(x + math.sin(k * math.pi / 5) * (.24 if k % 2 == 0 else .1), z + .3 + h * .99 + math.cos(k * math.pi / 5) * (.24 if k % 2 == 0 else .1)) for k in range(10)], y - .05, y + .05, star, 'glow', .01)
def present(x, y, w, h, c, r, z=0): box(x - w / 2, x + w / 2, y - w / 2, y + w / 2, z, z + h, c); box(x - .05, x + .05, y - w / 2 - .012, y + w / 2 + .01, z, z + h + .012, r, bevel=.01); box(x - w / 2 - .012, x + w / 2 + .012, y - .05, y + .05, z, z + h + .012, r, bevel=.01); [ball((x + s * .1, y, z + h + .06), .09, r, scale=(1.2, .5, .7), rot=(0, s * .5, 0)) for s in (-1, 1)]

def furnish(p):
    """p: the colours, by name."""
    # hall
    stairs(1.2, 4.9, p['wood'], p['white']); box(5.15, 5.75, 3.2, Y, 0, .8, p['wood'], 'wood'); ball((5.45, 3.25, 1.05), .22, p['green']); box(.35, .95, 3.35, Y, 1.75, 1.85, p['wood'], 'wood')
    for i, c in enumerate(('red', 'blue')): rod((.5 + i * .32, 3.2, 1.0), (.5 + i * .32, 3.3, 1.74), .13, p[c], 'cloth', r2=.07)
    for i, c in enumerate(('red', 'yellow', 'blue', 'green', 'pink', 'yellow', 'red')): ball((3.55 + (i % 4) * .34 + R.random() * .08, .45 + (i * 7 % 3) * .33, .13), .13, p[c], 'shiny')
    door(0, 0, p['red']); door(6, 0, p['wood']); door(14, 0, p['wood'], False, hot=True); door(20, 0, p['green'], False); door(5, 3, p['white']); door(13, 3, p['white'], False)
    # living room
    box(6.5, 8.5, 3.0, Y, 0, 1.45, p['brick'], 'bricks'); box(6.95, 8.05, 2.96, 3.1, 0, .95, '#1a0f0c', 'dark', .01); box(6.35, 8.65, 2.85, Y, 1.45, 1.6, p['wood'], 'wood'); box(6.8, 8.2, 3.2, Y, 1.6, 2.8, p['brick'], 'bricks')
    for i in range(3): ball((7.25 + i * .25, 3.02, .2 + (i % 2) * .1), .15, '#ff7a1e', 'glow', (.7, .5, 1.5))
    for i, c in enumerate(('red', 'green')): box(6.75 + i * 1.1, 6.95 + i * 1.1, 2.78, 2.86, .95, 1.42, p[c], 'cloth', .05); box(6.75 + i * 1.1, 7.1 + i * 1.1, 2.78, 2.86, .88, 1.06, p[c], 'cloth', .05); box(6.72 + i * 1.1, 6.98 + i * 1.1, 2.76, 2.88, 1.34, 1.46, p['white'], 'cloth', .04)
    box(9.7, 12.0, 2.2, 3.1, .12, .62, p['blue'], 'cloth', .1); box(9.7, 12.0, 2.85, 3.25, .5, 1.25, p['blue'], 'cloth', .12); [box(a, a + .32, 2.15, 3.15, .12, .9, p['blue'], 'cloth', .1) for a in (9.5, 11.9)]; box(10.3, 10.75, 2.5, 2.75, .62, 1.0, p['yellow'], 'cloth', .1, (.3, .2, 0))
    tree(13.0, 2.5, 0, 2.05, p['pine'], dots=(p['red'], p['yellow'], p['blue'], p['pink'])); present(12.3, 1.75, .42, .4, p['red'], p['white']); present(12.85, 1.45, .36, .28, p['yellow'], p['red']); present(13.4, 1.6, .4, .52, p['blue'], p['white'])
    box(7.1, 11.3, .15, 1.5, 0, .03, p['rug'], 'cloth', .01)
    # kitchen
    box(14.5, 15.5, 2.55, Y, .05, 2.15, p['mint'], 'shiny', .12); box(14.48, 15.52, 2.52, 2.56, 1.42, 1.45, p['white'], bevel=.005); [rod((15.35, 2.45, a), (15.35, 2.45, b), .03, '#d8d8d8', 'metal') for a, b in ((.8, 1.3), (1.55, 1.9))]
    box(15.7, 17.4, 2.6, Y, 0, .95, p['white']); box(15.65, 17.45, 2.52, Y, .95, 1.05, p['wood'], 'wood'); box(15.85, 16.7, 2.56, 2.62, .15, .72, '#2a2226', 'shiny', .03)
    for x in (16.0, 16.3, 16.6): ball((x, 2.53, .84), .05, p['red'])
    rod((16.1, 3, 1.05), (16.1, 3, 1.35), .2, p['red'], 'shiny'); rod((16.7, 2.9, 1.05), (16.7, 2.9, 1.3), .15, '#cfd2d6', 'metal'); box(15.8, 17.3, 3.1, Y, 1.95, 2.6, p['white'])
    box(17.95, 19.35, 3.2, Y, .7, 2.3, p['wood'], 'wood'); box(18.1, 19.2, 3.16, 3.3, .85, 2.15, '#1a1016', 'dark', .01); box(18.1, 19.2, 3.1, 3.22, 1.5, 2.15, p['white']); rope([(18.65, 3.1, .85), (18.65, 3.1, 1.5)], .025, p['yellow'])
    # bathroom
    box(.4, 2.4, 2.35, 3.3, 3.15, 3.85, p['white'], 'shiny', .25); box(.5, 2.3, 2.5, 3.15, 3.8, 3.87, p['aqua'], 'shiny', .1); rod((.6, 3.3, 3.85), (.6, 3.3, 4.25), .04, '#d8d8d8', 'metal'); ball((1.7, 2.7, 3.97), .14, p['yellow'], 'shiny', (1.2, .8, .8)); ball((1.84, 2.7, 4.12), .09, p['yellow'], 'shiny')
    rod((2.95, 2.75, 3), (2.95, 2.75, 3.42), .2, p['white'], 'shiny', r2=.3); box(2.7, 3.2, 3.05, Y, 3.4, 4.05, p['white'], 'shiny', .08); ladder(4.1, 3, p['wood'])
    # their parents' room
    box(5.9, 6.05, 2.2, Y, 3, 4.5, p['wood'], 'wood', .06); box(6.0, 8.6, 2.2, 3.4, 3.2, 3.65, p['pink'], 'cloth', .14); box(6.15, 6.85, 2.3, 3.3, 3.6, 3.85, p['white'], 'cloth', .12); box(7.2, 8.66, 2.14, 3.44, 3.25, 3.74, p['rug'], 'cloth', .14)
    box(8.95, 9.55, 2.9, Y, 3, 3.65, p['wood'], 'wood'); rod((9.25, 3.2, 3.65), (9.25, 3.2, 3.95), .07, p['yellow']); rod((9.25, 3.2, 3.9), (9.25, 3.2, 4.3), .3, '#ffe2a0', 'shade', r2=.17)
    box(11.4, 12.7, 3.0, Y, 3, 4.1, p['wood'], 'wood'); [box(11.5, 12.6, 2.97, 3.02, 3.12 + i * .32, 3.38 + i * .32, p['wood'], 'wood', .02) for i in range(3)]; box(11.55, 12.5, 3.42, Y + .02, 4.25, 5.35, p['yellow'], 'metal'); box(11.65, 12.4, 3.4, 3.43, 4.35, 5.25, '#9fb8cc', 'mirror', .01)
    box(8.5, 10.9, .1, 1.6, 3.0, 3.04, p['rug'], 'cloth', .01); box(9.1, 10.3, .35, 1.35, 3.03, 3.05, p['yellow'], 'cloth', .01)
    # the bedroom
    ladder(14.3, 3, p['wood']); box(16.6, 19.4, 2.3, 3.3, 3.25, 3.6, p['white'], 'cloth', .1); box(17.3, 19.45, 2.26, 3.34, 3.3, 3.68, p['blue'], 'cloth', .1); box(16.45, 16.6, 2.2, 3.4, 3, 4.25, p['red']); box(19.4, 19.55, 2.2, 3.4, 3, 3.95, p['red']); box(16.7, 17.2, 2.4, 3.2, 3.58, 3.78, p['white'], 'cloth', .1)
    box(17.2, 19.2, 3.2, Y, 4.75, 4.83, p['wood'], 'wood')
    for i, c in enumerate(('red', 'yellow', 'green', 'blue', 'pink')): box(17.35 + i * .2, 17.51 + i * .2, 3.25, Y, 4.83, 5.2 + (i % 2) * .1, p[c], bevel=.02)
    ball((18.85, 3.3, 5.02), .2, p['brown'], 'cloth'); ball((18.85, 3.25, 5.3), .15, p['brown'], 'cloth'); [ball((18.85 + s * .12, 3.25, 5.42), .06, p['brown'], 'cloth') for s in (-1, 1)]
    # the attic
    for x, y, w, h, z in ((1.9, 2.6, 1.0, .8, 6), (2.0, 2.6, .7, .5, 6.8), (7.4, 2.9, .9, .7, 6), (17.6, 2.7, 1.1, .8, 6), (17.4, 2.7, .7, .6, 6.8), (16.4, 2.9, .8, .6, 6)): box(x - w / 2, x + w / 2, y - .4, y + .4, z, z + h, p['card'], 'card', .03); box(x - .06, x + .06, y - .412, y + .41, z + .02, z + h + .008, p['tape'], bevel=.003)
    box(12.3, 14.0, 2.4, 3.2, 6, 6.55, p['brown'], 'wood', .05); box(12.28, 14.02, 2.38, 3.22, 6.5, 6.85, p['brown'], 'wood', .15); box(13.0, 13.3, 2.34, 2.42, 6.35, 6.65, p['yellow'], 'metal')
    box(4.6, 5.8, .5, 1.5, 6, 6.35, p['brown'], 'wood', .05)

def pig(c, x=PIG[0], y=1.0, z=PIG[1]):
    ball((x, y, z), .36, c, 'shiny', (1.25, 1, 1)); rod((x - .38, y, z + .04), (x - .55, y, z + .04), .14, c, 'shiny'); [ball((x + a, y + b, z - .32), .09, c, 'shiny', (1, 1, 1.3)) for a in (-.22, .22) for b in (-.16, .16)]; [ball((x - .3, y + b, z + .33), .1, c, 'shiny', (.5, .8, 1.1)) for b in (-.17, .17)]
    box(x - .1, x + .14, y - .03, y + .03, z + .34, z + .375, '#3a1a20', 'dark', .005); [ball((x - .37, y + b, z + .15), .035, '#22161a', 'shiny') for b in (-.2, .2)]; [ball((x - .555, y + b, z + .05), .025, '#8a3a4a', 'dark') for b in (-.05, .05)]
    return x, y, z
def car(x, z, i, cols, y=.55, tip=0):
    c = cols[i % len(cols)]; o = [box(x - .24, x + .24, y - .13, y + .13, z + .07, z + .19, c, 'shiny', .05), box(x - .12, x + .13, y - .1, y + .1, z + .18, z + .29, c, 'shiny', .05)] + [rod((x + a, y + b - .03, z + .07), (x + a, y + b + .03, z + .07), .07, '#22201f') for a in (-.14, .14) for b in (-.13, .13)]
    return o
def can(c, band, y=.75, string='#f0e6d0', finish='metal'):
    (a, h), (px, pz) = CAN, PIVOT; d = Vector((a - px, 0, h - pz)).normalized(); top = Vector((a, y, h)); end = top + d * .55
    lathe(top, end, [(0, .25), (.03, .28), (.06, .27), (.94, .27), (.97, .28), (1, .25)], c, finish); lathe(top + d * .14, top + d * .42, [(0, .274), (.02, .278), (.98, .278), (1, .274)], band, 'paint'); s = Vector((-d.z, 0, d.x))
    rope([top + s * .27 - d * -.03, top - d * .24 + s * .14, top - d * .28, top - d * .24 - s * .14, top - s * .27 + d * .03], .018, '#dadada', 'metal', True); rope([top - d * .28, (px, y, pz)], .025, string, 'string'); return y
