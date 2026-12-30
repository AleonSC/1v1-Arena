from looks import *
def trims(kind):
    f = {'apollo': lambda n, c: plain(n, c, .5), 'film': lambda n, c: paint(n, c, .3), 'card': lambda n, c: plain(n, c, .6, scale=12, bump=.4)}[kind]
    c = dict(film=(hexc('#2f6fae'), hexc('#c23a2a')), card=(hexc('#2b7de0'), hexc('#e0382c'))).get(kind, (BLUE, RED)); return f('blue', c[0]), f('red', c[1])
def sheet(which, size, samples):
    M = {'apollo': apollo_mats, 'film': film_mats, 'card': card_mats}[which](); b, r = trims(which); L = {'apollo': lm, 'film': shell, 'card': carton}[which]; P = {'apollo': astronaut, 'film': professor, 'card': kid}[which]
    u, l = L(M, b); u.put((-5, 0, 0), (0, 0, .4)); l.put((-5, 0, 0), (0, 0, .4))
    for k, (p, t, a) in enumerate((('stand', b, math.pi - .4), ('scoop', b, -1.2), ('run', r, -.5), ('wave', r, 2.6))): P(M, t, p).put((1.2 + k * 1.75, -4, 0), (0, 0, a))
    mesh([(-200, -200, 0), (200, -200, 0), (200, 200, 0), (-200, 200, 0)], [(0, 1, 2, 3)], plain('floor', (.25, .25, .25), .9, bump=0)); world((.5, .55, .6), .5); sun((-130, 35), 4, 2); camera((0, -17, 4.2), (0, 0, 2.6), 48); render('sheet-' + which, size, samples)
def draw(look, shot, size, samples):
    if look == 'sheet': return sheet(shot, size, samples)
    import importlib; m = importlib.import_module('set_' + look); m.draw(shot, size, samples)
