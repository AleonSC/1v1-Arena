"""A miner's home: a silo with a mouth at one end and a hatch at the other. ahead: metres towards the mouth, as in Sim/Miner.cs (Ship)."""
from base import *

R = 4.05  # of the silo. What is solid in the game is a rod with a radius of 4.6
GAUGE = 10


def round_at(angle, r, ahead):
    """angle: degrees from straight up, towards its right hand (-x)."""
    a = math.radians(angle); return Vector((-math.sin(a) * r, -ahead, math.cos(a) * r))


def along(m, profile, col, **k): m.lathe(profile, 'Skin', col, rot=(90, 0, 0), **k)  # (radius, ahead)


def Ship():
    m = Model('Ship')
    hull, rib, foil = (WHITE, finish(0.42)), (DARK, STEEL), (FOIL, finish(0.62, True))
    # The silo
    along(m, [(2.45, -11.2), (2.9, -11.1), (3.25, -10.6), (3.8, -9.7), (R, -8.9), (R, -8.4), (R, -6.7), (R, -6.2)], hull, seg=48, caps=False)
    along(m, [(R, -6.2), (R, -4.6)], (WHITE, finish(0.42)), seg=48, caps=False, slot='team')
    # Cut near the ribs, so that only what is right next to them gets their shade
    along(m, [(R, z) for z in (-4.6, -4.1, -2.9, -1.7, -1.2, -.7, .6, 1.9, 2.4)], hull, seg=48, caps=False)
    along(m, [(R, 2.4), (R, 3.4)], (WHITE, finish(0.42)), seg=48, caps=False, slot='team')
    along(m, [(R, 3.4), (R, 4.2), (3.7, 5.0), (3.2, 5.5)], hull, seg=48, caps=False)
    for z in (-8.9, -6.2, -4.6, -1.2, 2.4, 3.4): along(m, [(R - .1, z - .16), (R + .16, z - .12), (R + .16, z + .12), (R - .1, z + .16)], rib, seg=48, caps=False)
    # Gauges: ten lamps one after the other, on four sides
    for side in (52, 128, -52, -128):
        a = turn(0, side, 0)
        m.place = a; m.box((0, 1.3, R + .04), (.95, 8.1, .22), 'Skin', rib, .06)
        for k in range(GAUGE):
            z = -4.0 + .55 + k * .62 - 1.2
            m.box((0, -z, R + .16), (.66, .46, .1), 'Skin', ('#ffffff', (k + 1) / GAUGE), .03, slot='gauge')
        m.place = Matrix.Identity(4)
    # Pipes along it, and boxes nobody can say what they are for
    for side, r in ((20, .13), (26, .09), (-24, .13), (160, .16), (-152, .11), (-160, .11)):
        m.tube([round_at(side, R - .1, -8.4), round_at(side, R + .28, -8.0), round_at(side, R + .28, 1.6), round_at(side, R - .1, 2.0)], r, 'Skin', (GREY, ALLOY), seg=8)
    rnd = np.random.RandomState(4)
    for k in range(26):
        side, z = rnd.uniform(-180, 180), rnd.uniform(-8.2, 1.8)
        if min(abs(side - s) for s in (52, 128, -52, -128)) < 16 or abs(side) < 32: continue
        w, d, h = rnd.uniform(.5, 1.5), rnd.uniform(.5, 1.9), rnd.uniform(.12, .4)
        m.place = turn(0, side, 0); m.box((0, -z, R + h * .3), (w, d, h), 'Skin', (GREY, STEEL) if k % 3 else hull, .05); m.place = Matrix.Identity(4)
    # Engines: four pods round the stern
    for side in (45, 135, -45, -135):
        c = round_at(side, 4.35, 0)
        def pod(profile, col, **k): m.lathe(profile, 'Skin', col, c=(c.x, 0, c.z), rot=(90, 0, 0), seg=24, caps=False, **k)
        pod([(0, -4.4), (.5, -4.6), (1.0, -5.2), (1.15, -6.0), (1.15, -8.4)], hull); pod([(1.15, -8.4), (1.2, -8.45), (1.2, -8.9), (.8, -9.2)], (WHITE, SATIN), slot='team')
        pod([(.8, -9.1), (.72, -9.5), (.95, -10.3), (1.2, -10.9)], rib); pod([(1.13, -10.9), (.86, -10.2), (.6, -9.6), (0, -9.5)], ('#ffd9a0', MATT), slot='mouth')
        m.tube([round_at(side, R - .2, -7), c + Vector((0, 7, 0))], .3, 'Skin', rib, seg=8)
    # The mouth
    along(m, [(5.15, 8.5), (5.35, 9.1), (5.75, 9.35), (6.15, 9.1), (6.2, 8.3), (5.75, 7.9), (5.15, 8.1), (5.15, 8.5)], hull, seg=48, caps=False)
    along(m, [(5.16, 8.3), (4.4, 7.0), (3.1, 5.9), (3.0, 5.2)], (GREY, ALLOY), seg=48, caps=False)
    along(m, [(3.2, 5.3), (3.45, 5.75), (4.75, 6.85), (5.75, 7.95)], (GREY, STEEL), seg=48, caps=False)
    along(m, [(3.0, 5.4), (2.9, 3.0), (0, 2.6)], ('#ffffff', MATT), seg=32, caps=False, slot='mouth')
    for k in range(12):
        a = k * 30 + 15
        m.place = turn(0, a, 0)
        m.box((0, -9.33, 5.75), (1.35, .12, .34), 'Skin', ('#ffffff', MATT), .05, slot='teamglow')
        # Arrows that point in
        for j, (r, z) in enumerate(((4.72, 7.6), (4.02, 6.78))): m.box((0, -z - .08, r), (.9 - .22 * j, .1, .2), 'Skin', ('#ffffff', MATT), .02, rot=(-41, 0, 0), slot='teamglow')
        m.place = Matrix.Identity(4)
    for side in range(0, 360, 60):
        m.tube([round_at(side + 30, R - .1, 2.9), round_at(side + 30, 5.5, 5.6), round_at(side + 30, 6.05, 8.3)], .24, 'Skin', (WHITE, SATIN), seg=10, smooth_path=4)
        m.box(round_at(side + 30, 6.05, 8.6), (.7, .9, .5), 'Skin', rib, .08, rot=(0, side + 30, 0))
    # Floodlights on the rim
    for side in (30, 150, -30, -150):
        c = round_at(side, 6.55, 8.5); m.box(c, (.62, .5, .42), 'Skin', rib, .08, rot=(0, side, 0)); m.box(c + Vector((0, -.26, 0)), (.48, .06, .3), 'Skin', ('#fff3d8', MATT), .02, rot=(0, side, 0), slot='glow')
    # The bridge: Model-Storage's Cargo Lander without its legs and jets
    def look(mat, c, a):
        if a > .5: return ('#fff0cf', MATT, 'glow')
        if near(c, (.86, .62, .26), .16) or near(c, (.93, .81, .55), .1): return foil
        return (tuple(round(x, 2) for x in c), SATIN)
    top = fetch('Space Force/Cargo Lander', look, only=lambda lo, hi: lo.z > -.06, keep=('CargoLander_LOD0',))
    m.merge(top, at((0, 1.0, 3.75), size=5.4))
    m.box((0, 1.0, 3.9), (3.6, 3.9, .7), 'Skin', rib, .1)
    # And its Fuel tanks, underneath
    def tank(mat, c, a):
        if near(c, '#8a939c', .02) or near(c, '#2e3236', .02): return None
        if near(c, '#e8803a', .05) or near(c, '#3f6fb0', .05): return ('#ffffff', SATIN, 'team')
        return (WHITE, finish(.55)) if mat.startswith('Paint') else (GREY, ALLOY)
    tanks = fetch('Custom Story Maker/Fuel tanks', tank, faces=2200)
    m.merge(tanks, move(0, 3.1, -5.3) @ turn(90, 0, 0) @ scale(1.7))
    for z in (-2.2, .2): m.box((0, -z, -4.7), (4.2, .3, 1.1), 'Skin', rib, .05)
    # The hatch: a hole with a striped rim, and a lid on a hinge
    along(m, [(2.45, -11.2), (2.45, -11.5), (2.15, -11.5), (2.15, -10.8)], rib, seg=40, caps=False)
    m.lathe([(2.15, 0), (0, .02)], 'Skin', ('#0b0b0d', MATT), c=(0, 10.4, 0), rot=(-90, 0, 0), seg=32, caps=False)
    along(m, [(2.12, -10.4), (2.12, -11.4)], ('#1a1b1f', MATT), seg=40, caps=False, smooth=60)
    for k in range(20):
        m.place = turn(0, k * 18, 0); m.box((0, 11.42, 2.72), (.86, .24, .52), 'Skin', (YELLOW if k % 2 else INK, SATIN), .03, slot='hot'); m.place = Matrix.Identity(4)
    m.part = 'Lid'
    m.cyl((0, 11.45, 0), 2.1, .3, 'Skin', (GREY, ALLOY), rot=(90, 0, 0), seg=40, bevel=.07, slot='hot')
    for a in (0, 60, 120): m.box((0, 11.66, 0), (3.7, .16, .3), 'Skin', rib, .04, rot=(0, a, 0), slot='hot')
    m.ring((0, 11.8, 0), .62, .09, 'Skin', (YELLOW, SATIN), rot=(90, 0, 0), seg=24, slot='hot')
    m.box((2.35, 11.5, 0), (.5, .4, 1.1), 'Skin', rib, .08)
    m.part = 'Body'
    m.shade_corners(2.6, .9, rays=28)
    return m


if __name__ == '__main__':
    kit.clear()
    root, made = save(Ship())
    kit.picture(os.path.join(WORK, 'ship0.png'), made, (900, 620), (.8, -1, .5), 24, far=38, lens=45)
    kit.picture(os.path.join(WORK, 'ship1.png'), made, (900, 620), (-.7, 1, .4), 24, far=38, lens=45)
