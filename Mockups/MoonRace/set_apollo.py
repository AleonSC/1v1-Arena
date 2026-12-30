"""1969: hard sun, black sky, photographs."""
from looks import *
def earth(loc, r):
    m = Mat('earth'); a = m.noise(1.3 / r * 1.2, 8, .6, dist=.6); b = m.noise(2.1 / r, 9, .68, dist=1.8); c = m.ramp(a, [(.45, (.01, .045, .16)), (.52, (.015, .07, .2)), (.545, (.13, .12, .05)), (.7, (.2, .14, .07))]); c = m.mix(c, (.85, .88, .92), m.ramp(b, [(.47, (0, 0, 0)), (.64, (1, 1, 1))])); m.pbr(c, .7); return ball(loc, r, m.m, sub=6)
def tools(M, hand, tip, orange):
    tube(V(hand) + (V(hand) - V(tip)) * .35, tip, .014, M['steel']); o = lathe([(0, 0), (.05, 0), (.07, .12), (.066, .12), (.045, .01)], M['steel']); o.matrix_world = Matrix.Translation(tip) @ aim((0, 0, 0), (.25, .8, .25))[0]
def bag(M, trim, at, r=.17): lathe([(0, 0), (r, .02), (r * 1.08, .3), (r * .95, .34), (r * .9, .3), (0, .3)], M['pack'], 24, loc=at); lathe([(r * 1.07, .12), (r * 1.1, .12), (r * 1.1, .17), (r * 1.07, .17)], trim, 24, loc=at)
def draw(shot, size, samples, name='apollo', flatmats=None, exr=False, **res):
    M = apollo_mats(); b, r = plain('blue', BLUE, .5), plain('red', RED, .5)
    if flatmats: M, b, r = flatmats(M, b, r)
    amber = glow('amber', (1, .5, .08), 2.6); white = glow('white', (1, 1, 1), 2); world((0, 0, 0), 0); S = 7.5; D = .22 if flatmats else 1
    if shot == 'land':
        g = Ground([(3, 30, 9), (-22, 22, 13), (30, 48, 17), (-14, 62, 20), (16, 9, 3.4), (-9, 7, 3), (-34, 90, 28), (46, 20, 8), (9, 45, 4), (-6, 38, 2.6)], .55, 5, 420, 130, hills=((-190, 330, 130, 60, 30), (60, 420, 170, 70, 40), (290, 360, 130, 70, 34)), keep=((2, 21, 6.5),), center=(2, 24)); g.flat(2, 21, 8); g.build(M['soil'], int(950 * max(size, .5)), 900, .05); rocks(g, M['rock'], 130, 60, 4, ((2, 21, 6),), .25, (2, 24), 1.4)
        u, l = lm(M, b); P = (-1.6, 2, 8.2); R = (.05, .09, .5)
        for q in (u, l): q.put(P, R)
        u, l = lm(M, r); 
        for q in (u, l): q.put((23, 30, 9), (-.05, -.13, -.7))
        for p in ((P[0] - .1, P[1], P[2] + .5), (23.3, 30, 9.5)): plume(p, .75, 7, (.55, .72, 1), 1.0, 1.7)
        for a, w, d in ((1.7, .07, 0), (3.9, .055, 0), (6.2, .05, 3)): ring(g, 2, 21, a, w * 1.5, amber, .25, d)
        dust((-1.4, 3, g.at(-1.4, 3)), 14, 3.0, 3.5 * D, 3); sun((-104, 21), S, .53)
        camera((-10.5, -18.5, 13.8), (3.4, 14, 7.6), 62); earth(seen(.22, .17, 900), 58); marks(f'{name}-{shot}', you=P, rival=(23, 30, 16), pad=(2, 21, g.at(2, 21)), r2=(8.2, 21, g.at(8.2, 21)))
    if shot == 'dig':
        g = Ground([(-2, 5.4, 1.5), (6, 22, 7), (-22, 26, 9), (5.2, 4.5, .8), (17, 12, 4), (-5, 1.5, .55), (20, 60, 16)], .34, 11, 420, 70, hills=((-150, 300, 110, 50, 26), (90, 330, 130, 60, 30), (260, 300, 100, 60, 24)), keep=((-6.6, 19, 6), (0, 1, 1.6), (14, 33, 6)), center=(0, 5))
        for q in ((-3.6, 4.6, .9), (4.6, 4.2, .9), (.4, 1, 1.9)): g.flat(*q)
        g.walk(-6, 14, -.4, .2); g.walk(-1.8, -3.5, -.5, -.9); g.walk(12.5, 27, 5.4, 8.6); g.build(M['soil'], int(1100 * max(size, .55)), 900, .012, (0, 2.4)); rocks(g, M['rock'], 150, 26, 8, ((0, .6, 1.2), (-6.6, 19, 5), (5.4, 8.6, .7)), .05, (0, 8), .8)
        z = g.at(0, 0); a = astronaut(M, b, 'scoop'); a.put((-.5, 0, z), (0, 0, -1.0)); tip = V((1.0, 1.05, g.at(1.0, 1.05) + .1)); w = Matrix.Translation((-.5, 0, 0)) @ Matrix.Rotation(-1.0, 4, 'Z') @ a.J['limbs'][1]['hand'] + V((0, 0, z)); tools(M, w, tip, amber)
        gem = Mat('gem'); gem.pbr((1, .34, .03), .4, 0, gem.bump(gem.noise(5), .5), Emission_Color=(1, .3, .02, 1), Emission_Strength=.55)
        for k, (x, y, q) in enumerate(((1.35, 1.35, .19), (1.68, 1.25, .11), (1.2, 1.65, .1))): rock((x, y, g.at(x, y) + q * .3), q, gem.m, 40 + k)
        ring(g, 1.38, 1.38, .56, .012, amber, .03); bag(M, b, (-1.25, .35, g.at(-1.25, .35)))
        for x, y in ((-3.6, 4.6), (4.6, 4.2)): rock((x, y, g.at(x, y) + .05), .2, gem.m, 60); ring(g, x, y, .5, .014, amber, .05)
        for q in lm(M, b): q.put((-6.6, 19, g.at(-6.6, 19)), (0, 0, .25))
        for q in lm(M, r): q.put((14, 33, g.at(14, 33)), (0, 0, -.5))
        a = astronaut(M, r, 'run'); a.put((5.4, 8.6, g.at(5.4, 8.6) + .12), (0, 0, .75)); bag(M, r, (4.95, 8.45, g.at(5.4, 8.6) + .62), .15)
        F = (-1.9, 13.2); z = g.at(*F); tube((*F, z - .1), (*F, z + 2.6), .025, M['steel']); box((1.3, .02, .85), (F[0] + .67, F[1], z + 2.13), b, (0, 0, .1))
        sun((-98, 19), S, .53); camera((-1.2, -7.0, 2.75), (.95, 4.2, 1.12), 58); earth(seen(.7, .13, 900), 54); marks(f'{name}-{shot}', gem=(1.38, 1.38, g.at(1.38, 1.38) + .1), g2=(-3.6, 4.6, g.at(-3.6, 4.6) + .2), g3=(4.6, 4.2, g.at(4.6, 4.2) + .2), rival=(5.4, 8.6, g.at(5.4, 8.6) + 2.2), you=(0, 0, 1.6), home=(-6.6, 19, 8))
    if shot == 'lift':
        g = Ground([(-8, 12, 4), (20, 40, 12), (6, -4, 1.2), (-26, 34, 12), (9, 6, 1.6)], .32, 21, 380, 70, hills=((-170, 300, 130, 50, 40), (150, 330, 130, 60, 56)), keep=((0, 0, 5.5), (21, 19, 6)), center=(2, 4))
        g.walk(1.5, -7, .3, -4.5); g.walk(5, -8, 10.8, 2.8); g.build(M['soil'], int(1000 * max(size, .55)), 900, .02, (2, -3)); rocks(g, M['rock'], 130, 28, 5, ((0, 0, 5), (21, 19, 5), (10.6, 3.2, .8)), .07, (2, 4), .8)
        u, l = lm(M, b); l.put((0, 0, g.at(0, 0)), (0, 0, .35)); U = (.5, .2, g.at(0, 0) + 3.5); u.put(U, (.05, .1, .35)); plume((U[0] + .3, U[1], U[2] + 2.95), .42, 4.6, (1, .82, .55), 5, 2.4); point((.3, 0, 5.3), 900, (1, .8, .5), .3)
        rnd = random.Random(4)
        for k in range(70):
            a = rnd.uniform(0, 6.28); d = rnd.uniform(1.5, 8); p = V((math.cos(a) * d, math.sin(a) * d, 3.2 + rnd.uniform(-.2, .32) * d)); o = box((rnd.uniform(.05, .3), rnd.uniform(.05, .22), .006), p, M[rnd.choice(('gold', 'orange', 'gold', 'silver'))], [rnd.uniform(0, 6) for _ in 'xyz'])
        dust((0, 0, g.at(0, 0)), 14, 3.4, 3.0 * D * (0 if flatmats else 1), 1, inner=.2)
        for q in lm(M, r): q.put((21, 19, g.at(21, 19)), (0, 0, -.35))
        a = astronaut(M, r, 'run'); a.put((10.6, 3.2, g.at(10.6, 3.2) + .25), (0, 0, -.4)); bag(M, r, (11.0, 2.9, g.at(10.6, 3.2) + .7), .17)
        sun((-112, 20), S, .53); camera((-6.5, -14.6, 1.7), (3.6, 3, 5.9), 66); earth(seen(.78, .2, 900), 66); marks(f'{name}-{shot}', you=(.5, 0, 8.5), rival=(10.6, 3.2, g.at(10.6, 3.2) + 2.3), home=(21, 19, 7.5), low=(0, 0, 1))
    render(f'{name}-{shot}', size, samples, 'AgX', 'AgX - Medium High Contrast', .1, exr=exr, **res)
