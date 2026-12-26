"""Everything aboard that moves: levers, doors, bridges, shutters, wheels, hatches, the tank, and the ship and the pod from outside.
Each part lies where it does when nothing is held, or round its own middle if it turns.   python3 things.py
"""
from base import *
from ship import hazard, holed, INK, CREAM, YELLOW, ORANGE, STEEL, BONE, AMBER, HATCH_Y, HATCH_R, WHEEL_Y
import ship

TEAM = {0: RED, 1: BLUE}
LEVER = .52  # LoopsShip.cs says so too


def lever(q):
    """Round the pin it turns on, along the wall. The handle points into the room."""
    s = Shape(f'Lever{q}'); w = 1 if q == 0 else -1
    s.tube([(-.05 * w, 0, 0), (LEVER * w, 0, 0)], .032, STEEL, 10); s.tube([(LEVER * w, 0, -.19), (LEVER * w, 0, .19)], .048, TEAM[q], 12, ends=True, w=.7); s.tube([(0, 0, -.13), (0, 0, .13)], .10, INK, 14, ends=True, w=.7); return s


def door(q, half):
    """One of the two halves of the first door."""
    s = Shape(f'Door{q}{"ab"[half]}'); c = (-1 if q == 0 else 1) * LaneX; d = (-1, 1)[half]; w = DoorHalf
    s.box((c + d * w / 2, 1.175, 0), (w, 2.35, .12), mix(TEAM[q], '#6b8a9f', .35), 1.0)
    for z in (-1, 1):
        s.box((c + d * w * .52, 1.72, z * .065), (w * .66, .62, .04), mix(TEAM[q], INK, .15), .7); s.box((c + d * w * .52, .82, z * .065), (w * .66, .74, .04), mix(TEAM[q], INK, .15), .7)
        s.box((c + d * .09, 1.22, z * .08), (.07, .5, .06), CREAM, .8); hazard(s, (c + d * w / 2, .18, z * .07), w * .98, .22, (0, 0, z), n=4)
    return s


def shutter(q):
    s = Shape(f'Shutter{q}'); c = (-1 if q == 0 else 1) * LaneX; w = 2 * DoorHalf - .02
    for i in range(6): s.box((c, .30 + i * .37, 0), (w, .355, .10 + .03 * (i % 2)), mix('#8fa6b4', '#5b6a86', .2 * (i % 2)), .9)
    for z in (-1, 1): hazard(s, (c, .16, z * .085), w, .30, (0, 0, z), n=7)
    s.box((c, .02, 0), (w, .09, .24), INK, .9)
    s.tube([(c - w * .44, .12, -.62), (c + w * .44, .12, -.62)], .045, TEAM[q], 10, ends=True, w=.7)  # what they lift it by
    for x in (-.4, .4): s.tube([(c + x * w, .12, -.62), (c + x * w, .12, -.05)], .035, INK, 8)
    return s


def plate(q):
    s = Shape(f'Plate{q}'); col = TEAM[q]
    s.disc((0, .055, 0), .72, col, (0, 1, 0), (0, 0, 1), 28, 1.0); s.disc((0, .059, 0), .56, mix(col, CREAM, .78), (0, 1, 0), (0, 0, 1), 28, .7); s.tube([(0, 0, 0), (0, .055, 0)], .72, mix(col, INK, .3), 28)
    for x in (-.17, .17): s.on((x, .063, 0)); s.prism([(math.sin(a) * .085, math.cos(a) * .19 + .06) for a in np.arange(12) * math.pi / 6], 0, .002, INK, 0, r=np.stack([V(1, 0, 0), V(0, 0, 1), V(0, 1, 0)], 1)); s.disc((0, .002, -.20), .072, INK, (0, 1, 0), (0, 0, 1), 12)
    return s


def bridge(q, i, n=5):
    """One of the pieces it slides out of itself. The first is the widest."""
    s = Shape(f'Bridge{q}{i}'); l = (GapTo - GapFrom) / n + .16; w = 2 * BridgeHalf - .06 * i; y = -.05 - .012 * i
    s.box((0, y - .03, l / 2 - .08), (w, .07, l), mix(TEAM[q], CREAM, .12 + .05 * (i % 2)), 1.0)
    for x in (-1, 1): s.box((x * (w / 2 - .05), y + .02, l / 2 - .08), (.08, .07, l), mix(TEAM[q], INK, .4), .7)
    for k in range(5): s.box((0, y + .012, .04 + k * .2), (w - .34, .02, .09), mix(TEAM[q], INK, .18), .4)
    if i == n - 1: s.box((0, y, l - .10), (w, .12, .08), YELLOW, .9)
    return s


def wheel(q):
    """Flat against the wall, seen from -z, round its middle."""
    s = Shape(f'Wheel{q}'); r = .46; c = TEAM[q]
    ring = [V(math.cos(a) * r, math.sin(a) * r, 0) for a in np.arange(33) * 2 * math.pi / 32]; s.tube(ring, .052, c, 10)
    for i in range(3): a = i * 2 * math.pi / 3 + .5; s.tube([(0, 0, 0), (math.cos(a) * r, math.sin(a) * r, 0)], .034, STEEL, 8)
    s.tube([(0, 0, -.07), (0, 0, .07)], .11, INK, 14, ends=True, w=.8); s.tube([(r * .98, 0, 0), (r * .98, 0, -.13)], .04, CREAM, 10, ends=True, w=.7)
    return s


def hatch(q):
    """A round door that rolls aside, seen from both sides."""
    s = Shape(f'Hatch{q}'); r = HATCH_R; c = TEAM[q]
    ring = lambda k: [V(math.cos(a) * k, math.sin(a) * k) for a in np.arange(28) * 2 * math.pi / 28]
    s.frame(ring(r), ring(.34), -.07, .07, mix(c, CREAM, .18), .9, inside=INK)
    for z in (-1, 1):
        s.disc((0, 0, z * .03), .36, rgb('#ffe9ae', a=SHINES), (0, 0, z), sides=20); s.frame(ring(.42), ring(.33), z * .10 - .03, z * .10 + .03, INK, .8)
        for i in range(8): a = i * math.pi / 4; s.box((math.cos(a) * .62, math.sin(a) * .62, z * .08), (.09, .30, .05), mix(c, INK, .35), .7, turn((0, 0, 1), math.degrees(a)))
    return s


def tank():
    """Round its own middle, along z."""
    s = Shape('Tank'); r, l = TankThick, 2 * TankLong; prof = [(.0, -l / 2), (r * .62, -l / 2), (r * .93, -l / 2 + .10), (r, -l / 2 + .24), (r, l / 2 - .24), (r * .93, l / 2 - .10), (r * .62, l / 2), (0, l / 2)]; n = 24
    pt = lambda k, a: V(math.cos(a) * k[0], math.sin(a) * k[0], k[1]); nr = [(0, -1), (.35, -.94), (.8, -.6), (1, -.1), (1, .1), (.8, .6), (.35, .94), (0, 1)]; no = lambda k, a: V(math.cos(a) * nr[k][0], math.sin(a) * nr[k][0], nr[k][1])
    for j in range(7):
        for i in range(n):
            a, b = i * 2 * math.pi / n, (i + 1) * 2 * math.pi / n; col = YELLOW if j == 3 and i // 4 % 2 == 0 else CREAM if j == 3 else '#c05a2c'
            s.face([pt(prof[j], a), pt(prof[j], b), pt(prof[j + 1], b), pt(prof[j + 1], a)], rgb(col, a=ROUND), normals=[no(j, a), no(j, b), no(j + 1, b), no(j + 1, a)])
    for z in (-l / 2 + .28, 0, l / 2 - .28): s.tube([(0, 0, z - .045), (0, 0, z + .045)], r * 1.035, INK, n, ends=True, w=.7)
    s.tube([(0, 0, -l / 2 - .08), (0, 0, -l / 2)], .12, STEEL, 12, ends=True, w=.7); s.tube([(.0, .2, -l / 2 - .03), (0, .2, -l / 2 + .02)], .05, RED, 8, ends=True, w=.6)
    return s


def outside():
    """The ship as somebody sees it who has got away: the corridor's hull, engines at the back, and a round berth in front."""
    s = Shape('Hull'); k = .36; HULL, DARK, RIB = '#e8dcc0', '#3b3560', '#8f86b8'; r = lambda m: [(x * m, (y - 1.8) * m) for x, y in HEX]
    zs = [(BACK_ * k, 0, 1.0), (0, DoorZ * k, 1.0), (DoorZ * k, GapFrom * k, 1.0), (GapTo * k, ShutterZ * k, 1.0), (ShutterZ * k, EndZ * k, 1.0)]
    for i, (a, b, m) in enumerate(zs):
        s.prism(r(k * 1.12), a, b, (HULL, '#d8c8a8')[i % 2], 1.0)
        for z in np.arange(a + .3, b - .1, 1.1): s.frame(r(k * 1.2), r(k * 1.08), z - .08, z + .08, RIB, .7)
        for side in SIDES:
            for z in np.arange(a + .62, b - .5, 1.1):
                at, out, up = ship.on_wall(side, False, .5, 0); s.wall(V(at[0] * k * 1.125, (at[1] - 1.8) * k * 1.125, z + .23), out, up); s.box((0, 0, 0), (.62, .5, .02), rgb('#ffd36a', a=SHINES), .8); s.on()
    for i in range(5): a = i * 1.26; s.box((math.cos(a) * .55, math.sin(a) * .42, (GapFrom + GapTo) / 2 * k), (.09, .09, (GapTo - GapFrom) * k + .3), DARK, .7)
    z0 = BACK_ * k; s.prism(r(k * 1.5), z0 - 1.0, z0, DARK, 1.0)
    for x, y in ((-.55, .35), (.55, .35), (0, -.5)): s.tube([(x, y, z0 - 1.0), (x, y, z0 - 1.35), (x * 1.05, y * 1.05, z0 - 1.9)], .34, ORANGE, 18, ends=True, w=.8); s.disc((x * 1.05, y * 1.05, z0 - 1.92), .27, rgb('#9fd8ff', a=SHINES), (0, 0, -1), sides=18)
    for q in SIDES: s.box((q * 2.7, 0, 6.5), (2.4, .06, 1.7), '#4a63c0', 1.0); [s.line((q * (1.6 + .55 * i), .035, 5.65), (q * (1.6 + .55 * i), .035, 7.35), .7) for i in range(5)]; s.box((q * 1.6, 0, 6.5), (.5, .1, .16), DARK, .6)
    s.tube([(0, 1.0, 11.5), (0, 1.9, 11.5)], .04, DARK, 6); s.disc((0, 2.0, 11.5), .55, HULL, (0, .5, 1), (0, 1, 0), 20, 1.0); s.disc((0, 2.0, 11.5), .55, '#c9b98f', (0, -.5, -1), (0, 1, 0), 20)
    z1 = EndZ * k; s.tube([(0, -.1, z1), (0, -.1, z1 + .35)], 1.12, ORANGE, 26, ends=True, w=1.0); s.disc((0, -.1, z1 + .36), .92, INK, sides=26)
    return s


BACK_ = -4.6


def pod():
    """Round its middle, its window along +z, from outside."""
    s = Shape('Pod'); r = 1.0; n, m = 24, 14; pt = lambda i, j: V(math.sin(j / m * math.pi) * math.cos(i / n * 2 * math.pi), math.sin(j / m * math.pi) * math.sin(i / n * 2 * math.pi), -math.cos(j / m * math.pi)) * (r, r, r * 1.08)
    for j in range(m):
        for i in range(n):
            col = ORANGE if j < 3 else CREAM if j < 8 else YELLOW if j == 8 else CREAM
            if j >= 10: continue
            q = [pt(i, j), pt(i + 1, j), pt(i + 1, j + 1), pt(i, j + 1)]; s.face(q, rgb(col, a=ROUND), normals=[p / (1, 1, 1.17) for p in q])
    rr = math.sin(10 / m * math.pi); zz = -math.cos(10 / m * math.pi) * 1.08; s.tube([(0, 0, zz - .05), (0, 0, zz + .06)], rr * 1.04, INK, 26, ends=False); s.disc((0, 0, zz + .06), rr * 1.04, INK, sides=26, r0=rr * .88); s.disc((0, 0, zz + .02), rr * .90, rgb('#ffefc0', a=SHINES), sides=26)
    for a in (.5, 2.64, 4.71): p = V(math.cos(a), math.sin(a), 0); s.tube([p * .92 + V(0, 0, -.35), p * 1.0 + V(0, 0, -1.25)], .17, INK, 12, ends=True, w=.8); s.disc(p * 1.0 + V(0, 0, -1.26), .13, rgb('#9fd8ff', a=SHINES), (0, 0, -1), sides=14); s.box(p * 1.12 + V(0, 0, -.55), (.42, .07, .7), RED if a < 1 else BLUE if a < 3 else YELLOW, .9, turn((0, 0, 1), math.degrees(a)))
    return s


def loose():
    """What lies about and comes off the floor now and then. Each stands on its own origin."""
    mug = Shape('Mug'); mug.on((0, 0, 0), np.stack([V(1, 0, 0), V(0, 0, 1), V(0, 1, 0)], 1)); mug.tube([(0, 0, 0), (0, 0, .13)], .06, CREAM, 14); mug.disc((0, 0, .10), .055, '#5a2f1e', (0, 0, 1), sides=14); mug.disc((0, 0, .13), .062, CREAM, (0, 0, 1), sides=14, r0=.050, w=.6); mug.tube([(.055, 0, .105), (.105, 0, .095), (.105, 0, .04), (.055, 0, .03)], .013, CREAM, 6)
    book = Shape('Book'); book.box((0, .03, 0), (.24, .06, .32), RED, .8); book.box((.012, .03, 0), (.225, .04, .325), CREAM, .5); book.box((0, .062, .04), (.14, .004, .05), YELLOW, .4)
    box = Shape('Box'); box.box((0, .16, 0), (.36, .32, .30), '#c98a4a', .9); box.box((0, .322, 0), (.09, .008, .302), CREAM, .5); box.sign('again', (0, .16, -.152), .30, .10, (0, 0, -1), line=.5)
    ball = Shape('Ball'); r = .13; n, m = 14, 8; at = lambda i, j: V(math.sin(j / m * math.pi) * math.cos(i / n * 2 * math.pi), -math.cos(j / m * math.pi), math.sin(j / m * math.pi) * math.sin(i / n * 2 * math.pi))
    for j in range(m):
        for i in range(n): q = [at(i, j), at(i, j + 1), at(i + 1, j + 1), at(i + 1, j)]; ball.face([p * r + (0, r, 0) for p in q], rgb((YELLOW, '#2f8f8a')[i // 7], a=ROUND), normals=q)
    wrench = Shape('Wrench'); wrench.box((0, .02, 0), (.05, .035, .34), STEEL, .8)
    for z in (-1, 1): wrench.box((.03, .02, z * .19), (.035, .04, .09), STEEL, .7); wrench.box((-.03, .02, z * .19), (.035, .04, .09), STEEL, .7); wrench.box((0, .02, z * .16), (.09, .04, .05), STEEL, .7)
    return [mug, book, box, ball, wrench]


def all_():
    out = []
    for q in (0, 1): out += [lever(q), door(q, 0), door(q, 1), shutter(q), plate(q), wheel(q), hatch(q)] + [bridge(q, i) for i in range(5)]
    return out + [tank(), outside(), pod()] + loose()


if __name__ == '__main__':
    begin()
    for s in all_():
        put(s.name, s.p, s.n, s.uv, s.c, [(0, 0)] * len(s.p))
        if s.ink: inked(s.name, s.ink)
    export('Things')
