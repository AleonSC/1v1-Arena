"""How everybody moves: python3 moves.py write -> Moves.txt, python3 moves.py show out.png hero|villain|henchman -> a sheet to look at.

A move is a row of poses. A pose turns each bone away from the way the model stands, about the character's own axes in Unity:
x tips forwards (a hanging arm or leg swings back, so minus is forwards), y twists to the right, z tips to the left (so plus
lifts the right arm, minus the left). LairPerson.cs does the same sums: whatever is lowest touches the floor.

Whoever runs or walks has a gait(): it works out the legs, so that a foot on the floor stays where it is.
"""
import sys
from base import *

BONES = 'Hips Spine Chest Neck Head ArmL ForeL HandL ArmR ForeR HandR LegL ShinL FootL LegR ShinR FootR'.split()
PARENT = [-1, 0, 1, 2, 3, 2, 5, 6, 2, 8, 9, 0, 11, 12, 0, 14, 15]
MOVES = {}


def P(base=None, **k):
    """A pose. arm, fore, hand, leg, shin and foot set both sides, the left as a mirror image of the right."""
    p = {b: (0, 0, 0) for b in BONES}
    p['ArmL'], p['ArmR'] = (0, 0, 12), (0, 0, -12)
    if base: p.update(base)
    for n, v in k.items():
        v = v if isinstance(v, tuple) else (v, 0, 0)
        v = v + (0,) * (3 - len(v))
        N = n[0].upper() + n[1:]
        if N in p: p[N] = v
        else: p[N + 'R'], p[N + 'L'] = v, (v[0], -v[1], -v[2])
    return p


def flip(p):
    q = {}
    for n, (x, y, z) in p.items():
        o = n[:-1] + ('R' if n[-1] == 'L' else 'L') if n[-1] in 'LR' and n[:-1] in ('Arm', 'Fore', 'Hand', 'Leg', 'Shin', 'Foot') else n
        q[o] = (x, -y, -z)
    return q


def move_(name, seconds, *poses, loop=True, times=None):
    """A pose may have a 'Lift': how far whatever is lowest is off the floor then, in centimetres."""
    n = len(poses)
    times = times or [i / n if loop else i / max(1, n - 1) for i in range(n)]
    MOVES[name] = (seconds, loop, list(zip(times, poses)))


# A leg as the skeleton has it (../Heist/people.py), seen from the side: forwards and up, from the hip.
KNEE, ANKLE, HEEL, TOE = (0.015, -0.46), (-0.035, -0.419), (-0.07, -0.09), (0.2, -0.09)


def tip(p, deg):
    """Tips a point forwards about the origin, as x does with a bone."""
    c, s = math.cos(math.radians(deg)), math.sin(math.radians(deg))
    return np.array([p[0] * c + p[1] * s, p[1] * c - p[0] * s])


def leg(hips, foot, pitch):
    """How far to turn thigh, shin and foot so that the ankle is there, seen from the hip, and the foot is tipped by pitch."""
    a, b, far = math.hypot(*KNEE), math.hypot(*ANKLE), min(math.hypot(*foot), 0.8785)
    way = math.degrees(math.atan2(-foot[0], -foot[1]))                                     # from the hip to the ankle: minus is forwards
    up = math.degrees(math.acos((a * a + far * far - b * b) / (2 * a * far)))              # the knee is in front of that line
    thigh = way - up - math.degrees(math.atan2(-KNEE[0], -KNEE[1]))
    knee = tip(KNEE, thigh)
    rest = np.array(foot) * far / math.hypot(*foot) - knee
    shin = math.degrees(math.atan2(-rest[0], -rest[1])) - math.degrees(math.atan2(-ANKLE[0], -ANKLE[1]))
    return thigh - hips, shin - thigh, pitch - shin


def gait(name, seconds, pace, down, front, high, kick, *poses, bob=0.02, heel=48, n=16):
    """Legs that don't skate. down: for which part of a stride a foot stands still on the floor, while he goes on at `pace` metres
    a second; front: how far ahead of the hip it comes down; high: the hip over the floor; kick: how high the ankle comes behind him.
    bob: how far up and down he goes: runners are
    lowest over the standing foot, walkers (less than 0) highest. Everything above the legs is from the poses, a stride of four."""
    far, keys = pace * seconds * down, []

    def ball(k):
        """Where an ankle is, k of the way through its stride, and how the foot is tipped."""
        if k < down:
            u = k / down
            t = heel * ramp(0.45, 1.0, u)
            toe = np.array([front + TOE[0] - far * u, 0.0])                                # it rolls off over the toe
            return toe - tip(TOE, t), t
        u = (k - down) / (1 - down)
        (a, ta), (b, _) = ball(down * 0.9999), ball(0.0)
        x = a[0] + (b[0] - a[0]) * (u * u * (3 - 2 * u)) - 0.10 * math.sin(math.pi * u) * (1 - u)
        return np.array([x, a[1] + (b[1] - a[1]) * u + kick * math.sin(math.pi * u ** 0.8) ** 1.3]), ta * (1 - ramp(0.25, 0.9, u)) - 8 * math.sin(math.pi * u) * u

    for i in range(n):
        k = i / n
        q, u = int(k * 4), k * 4 % 1
        a, b, c, d = (poses[(q + j) % 4] for j in (-1, 0, 1, 2))
        p = {m: tuple(0.5 * (2 * B + (C - A) * u + (2 * A - 5 * B + 4 * C - D) * u * u + (3 * B - A - 3 * C + D) * u ** 3) for A, B, C, D in zip(a[m], b[m], c[m], d[m])) for m in BONES}
        hip = high - bob * math.cos(4 * math.pi * (k - down / 2))
        low = 9.0
        for side, at in (('L', k), ('R', (k + 0.5) % 1)):
            foot, t = ball(at)
            x = leg(p['Hips'][0], (foot[0], foot[1] - hip), t)
            p['Leg' + side], p['Shin' + side], p['Foot' + side] = (x[0], -p['Hips'][1], 0), (x[1], 0, 0), (x[2], 0, 0)
            low = min(low, *((foot + tip(q, t))[1] for q in (HEEL, TOE)))
        p['Lift'] = max(0.0, low) * 100
        keys.append(p)
    move_(name, seconds, *keys)


# ---------------------------------------------------------------- the hero

stand = P(spine=2, armR=(4, 0, -8), armL=(4, 0, 8), fore=(-14, 0, 0), leg=(0, 6, 2))
move_('stand', 2.4, stand, P(stand, spine=4, chest=2, fore=(-18, 0, 0)))
r0 = P(hips=(12, 12, 0), spine=(6, -10, 0), chest=(4, -14, 0), neck=(-8, 6, 0), head=(-6, 6, 0), legL=-52, shinL=14, footL=-8, legR=36, shinR=46, footR=28, armL=(48, 0, 4), foreL=(-82, 0, 0), armR=(-52, 0, -10), foreR=(-98, 0, 0))
r1 = P(hips=(14, 0, 0), spine=(6, 0, 0), chest=4, neck=-8, head=-6, legL=-14, shinL=26, footL=-10, legR=-26, shinR=112, footR=20, armL=(6, 0, 6), foreL=(-88, 0, 0), armR=(2, 0, -8), foreR=(-92, 0, 0))
# The figures are for how he is turned on screen, a bit towards us: 20 degrees of that make a stride look shorter.
gait('run', 0.5, 5.53, 0.33, 0.37, 0.835, 0.42, r0, r1, flip(r0), flip(r1))
move_('jump', 0.36, P(hips=8, spine=6, legL=-78, shinL=92, footL=20, legR=22, shinR=44, footR=34, armL=(-150, 0, -18), foreL=-30, armR=(-112, 0, 14), foreR=-40), P(hips=4, spine=0, legL=-66, shinL=70, footL=20, legR=-20, shinR=62, footR=30, armL=(-100, 0, -50), foreL=-40, armR=(-70, 0, 55), foreR=-40), loop=False)
move_('slide', 0.18, P(hips=(-20, 0, 0), spine=6, legL=-70, shinL=40, legR=-50, shinR=95, armR=(20, 0, 20), armL=(-40, 0, -20)), P(hips=(-52, 14, 0), spine=(14, 0, 0), chest=(12, 0, 0), neck=(16, 0, 0), head=(12, -10, 0), legL=-36, shinL=6, footL=-12, legR=-52, shinR=104, footR=30, armR=(62, 0, 34), foreR=(-14, 0, 0), armL=(-52, 0, -40), foreL=(-30, 0, 0)), loop=False)
move_('punch', 0.34, P(hips=(6, 26, 0), spine=(4, 12, 0), chest=(0, 24, 0), head=(0, -40, 0), legL=-30, shinL=24, legR=26, shinR=20, armR=(30, 20, 30), foreR=(-120, 0, 0), armL=(-60, 20, 0), foreL=(-90, 0, 0)), P(hips=(16, -26, 0), spine=(8, -12, 0), chest=(4, -34, 0), neck=(-6, 30, 0), head=(-6, 26, 0), legL=-48, shinL=36, footL=8, legR=40, shinR=10, footR=30, armR=(-92, -8, 10), foreR=(-2, 0, 0), armL=(30, 0, -20), foreL=(-110, 0, 0)), P(hips=(12, -16, 0), spine=(6, -8, 0), chest=(4, -20, 0), neck=(-6, 20, 0), head=(-4, 16, 0), legL=-40, shinL=30, legR=30, shinR=16, footR=20, armR=(-80, -8, 10), foreR=(-30, 0, 0), armL=(20, 0, -10), foreL=(-100, 0, 0)), loop=False, times=[0, 0.3, 1])
f0 = P(hips=(30, 0, 16), spine=-10, chest=-8, neck=-14, head=-12, armL=(-150, 0, -40), foreL=-40, armR=(-60, 0, 80), foreR=-60, legL=-40, shinL=70, legR=30, shinR=40)
move_('flail', 0.42, f0, P(f0, hips=(20, 0, -14), armL=(-60, 0, -80), foreL=-70, armR=(-150, 0, 40), foreR=-30, legL=24, shinL=50, legR=-46, shinR=80))
lie = P(hips=(-84, 0, 0), spine=(-4, 0, 0), chest=4, neck=8, head=6, arm=(10, 0, 74), fore=(-30, 0, 0), leg=(-4, 0, 14), shin=8, foot=20)
sit = P(hips=(-30, 0, 0), spine=(24, 0, 0), chest=(14, 0, 0), neck=(14, 0, 0), head=(12, 0, 8), arm=(34, 0, 22), fore=(-8, 0, 0), leg=(-62, 0, 12), shin=(46, 0, 0))
squat = P(hips=(34, 0, 0), spine=(18, 0, 0), chest=(8, 0, 0), neck=(-20, 0, 0), head=(-16, 0, 0), arm=(-20, 0, 6), fore=(-20, 0, 0), leg=(-104, 0, 10), shin=(112, 0, 0), foot=(-34, 0, 0))
move_('getup', 0.95, lie, P(sit, head=(12, 0, -14)), P(sit, head=(6, 0, 16)), squat, stand, loop=False, times=[0, 0.34, 0.55, 0.78, 1])
reel = P(hips=(-16, 0, 0), spine=(-12, 0, 0), chest=(-14, 0, 0), neck=(-14, 0, 0), head=(-18, 0, 0), arm=(-58, 0, 42), fore=(-36, 0, 0), legL=-34, shinL=16, legR=8, shinR=26)
fall = P(hips=(-52, 0, 0), spine=(-2, 0, 0), chest=(6, 0, 0), neck=(14, 0, 0), head=(12, 0, 0), arm=(-40, 0, 62), fore=(-30, 0, 0), legL=-52, shinL=42, legR=-30, shinR=48)
move_('floored', 1.25, stand, reel, fall, lie, P(lie, head=(2, 0, 0), arm=(6, 0, 66)), sit, P(sit, head=(6, 0, 16)), squat, stand, loop=False, times=[0, 0.09, 0.22, 0.32, 0.44, 0.6, 0.7, 0.85, 1])
move_('lie', 1.0, lie)
h0 = P(hips=(22, 0, 0), spine=(-14, 0, 0), chest=(-12, 0, 0), neck=(-10, 0, 0), head=(-14, 0, 0), arm=(52, 0, -2), fore=(-62, -26, 0), legL=-70, shinL=96, legR=-6, shinR=16)
h1 = P(h0, hips=(18, 0, 0))
gait('hot', 0.4, 5.53, 0.34, 0.33, 0.84, 0.5, h0, h1, flip(h0), flip(h1))
c0 = P(stand, hips=(-3, 0, 0), chest=(-4, 0, 0), legL=(4, 0, -5), legR=(-10, 14, 5), shinR=8, armL=(16, 0, 6), foreL=(-62, 46, 0))
move_('cool', 1.25, P(c0, armR=(-72, -14, 20), foreR=(-128, -20, 0), head=(12, 0, 0)), P(c0, armR=(-66, -10, 24), foreR=(-126, -14, 0), head=(-6, 0, 0)), P(c0, chest=(-6, -14, 0), armR=(-86, 0, 6), foreR=(-14, 0, 0), handR=(-24, 0, 0), head=(-8, 10, 6)), P(c0, chest=(-6, -14, 0), armR=(-82, 0, 6), foreR=(-26, 0, 0), handR=(-34, 0, 0), head=(-8, 10, 8)), loop=False, times=[0, 0.22, 0.42, 1])
move_('up', 0.6, P(spine=-4, neck=-14, head=-16, armR=(-172, 0, -10), foreR=-8, armL=(10, 0, 4), foreL=(-20, 0, 0), legL=-24, shinL=44, footL=40, legR=4, shinR=10, footR=44), P(spine=-2, neck=-14, head=-16, armR=(-170, 0, -6), foreR=-12, armL=(14, 0, 0), foreL=(-24, 0, 0), legL=-18, shinL=36, footL=40, legR=0, shinR=16, footR=44))
move_('slam', 0.5, P(hips=(-8, 0, 0), spine=-10, chest=-8, arm=(-165, 0, 4), fore=(-40, 0, 0), leg=-10, shin=20), P(hips=(18, 0, 0), spine=20, chest=14, neck=-18, head=-14, arm=(-74, -20, -14), fore=(-32, 0, 0), hand=(-40, 0, 0), legL=-52, shinL=40, legR=6, shinR=16), P(hips=(15, 0, 0), spine=17, chest=12, neck=-16, head=-14, arm=(-72, -20, -14), fore=(-36, 0, 0), hand=(-40, 0, 0), legL=-48, shinL=38, legR=6, shinR=14), loop=False, times=[0, 0.4, 1])
w0 = P(hips=(0, 8, 0), spine=(-2, -6, 0), chest=(-3, -8, 0), head=(-4, 4, 0), legL=-26, shinL=4, footL=-12, legR=20, shinR=12, footR=14, armL=(18, 0, 2), foreL=(-14, 0, 0), armR=(-20, 0, -2), foreR=(-20, 0, 0))
w1 = P(hips=(0, 0, 0), chest=-3, head=-4, legL=-4, shinL=6, legR=-14, shinR=48, footR=8, armL=(0, 0, 4), foreL=(-14, 0, 0), armR=(0, 0, -4), foreR=(-14, 0, 0))
gait('strut', 1.04, 1.3, 0.6, 0.36, 0.91, 0.07, w0, w1, flip(w0), flip(w1), bob=-0.015, heel=38)
n0 = P(hips=(-14, 0, 0), spine=(-14, 0, 0), chest=(-14, 0, 0), neck=(-16, 0, 0), head=(-20, 0, 0), arm=(-150, 0, 44), fore=(-52, 0, 0), leg=(-2, 0, 8), shin=(104, 0, 0), foot=(50, 0, 0))
move_('nooo', 0.5, n0, P(n0, spine=(-18, 0, 0), arm=(-156, 0, 38), fore=(-64, 0, 0), head=(-24, 0, 0)))

# ---------------------------------------------------------------- the villain

cards = dict(armL=(-34, 14, -4), foreL=(-84, 26, 0), handL=(-10, 0, 0))
v = P(spine=-2, chest=-3, neck=2, head=4, leg=(0, 8, 2), armR=(8, 0, -6), foreR=(-20, 0, 0), **cards)
move_('wait', 3.0, v, P(v, chest=-5, head=(6, 10, 0), foreR=(-26, 0, 0)), P(v, chest=-3, head=(4, -10, 0)))
move_('read', 2.2, P(v, head=(14, 12, 0), armR=(-38, 0, 24), foreR=(-84, 10, 0), handR=(10, 0, 0)), P(v, head=(-4, -4, 0), armR=(-52, 0, 44), foreR=(-60, 20, 0), handR=(-20, 0, 0), chest=(-6, -8, 0)), P(v, head=(-6, -10, 4), armR=(-30, 0, 52), foreR=(-70, 30, 0), handR=(20, 0, 0), chest=(-4, 6, 0)), P(v, head=(2, 4, -3), armR=(-20, 0, 36), foreR=(-96, 10, 0)))
move_('grand', 2.4, P(v, armR=(-30, 0, 30), foreR=(-70, 0, 0)), P(v, chest=-12, spine=-6, neck=-8, head=(-14, 0, 0), armR=(-40, 0, 92), foreR=(-34, 0, 20), handR=(0, 0, 20), armL=(-40, 0, -92), foreL=(-34, 0, -20)), P(v, chest=(-14, 8, 0), spine=-6, neck=-8, head=(-16, -10, 0), armR=(-48, 0, 104), foreR=(-28, 0, 24), handR=(0, 0, 20), armL=(-48, 0, -104), foreL=(-28, 0, -24)))
move_('fist', 1.8, P(v, hips=6, chest=6, head=(4, 0, 0), armR=(-62, -10, 20), foreR=(-112, 0, 0)), P(v, hips=8, chest=8, spine=4, head=(-2, 0, 6), armR=(-74, -14, 16), foreR=(-98, 0, 0), handR=(24, 0, 0)), P(v, hips=6, chest=6, head=(2, 0, -5), armR=(-66, -8, 24), foreR=(-120, 0, 0), handR=(-10, 0, 0)))
move_('point', 2.0, P(v, chest=-6, head=(-8, 6, 0), armR=(-150, 0, 14), foreR=(-20, 0, 0)), P(v, chest=-8, head=(-12, 0, 4), armR=(-166, 0, 10), foreR=(-6, 0, 0)), P(v, chest=(2, -10, 0), head=(4, 8, 0), armR=(-92, 0, 4), foreR=(-8, 0, 0)), P(v, chest=(4, -14, 0), head=(2, 10, -4), armR=(-88, 6, 4), foreR=(-14, 0, 0), handR=(-14, 0, 0)))
move_('scheme', 1.6, P(spine=12, chest=14, neck=6, head=(2, 14, 8), arm=(-40, -30, -8), fore=(-104, -20, 0), hand=(-10, 0, 0), leg=(-6, 6, 2), shin=10), P(spine=14, chest=16, neck=4, head=(-2, -14, -8), arm=(-46, -30, -10), fore=(-96, -24, 0), hand=(14, 0, 0), leg=(-6, 6, 2), shin=10))
k0 = P(hips=-4, spine=-12, chest=-14, neck=-16, head=(-24, 0, 0), arm=(-30, 0, 58), fore=(-100, 0, 0), leg=(0, 8, 2))
move_('cackle', 0.36, k0, P(k0, spine=-7, chest=-8, head=(-18, 0, 0), arm=(-34, 0, 64)))
move_('spring', 0.4, P(v, armR=(-110, 0, 10), foreR=(-60, 0, 0), chest=-6), P(v, hips=10, spine=8, chest=(8, -10, 0), head=(6, 0, 0), armR=(-52, 0, -4), foreR=(-26, 0, 0), handR=(-40, 0, 0)), P(v, hips=6, spine=6, chest=(6, -8, 0), head=(2, 0, 0), armR=(-50, 0, -4), foreR=(-32, 0, 0), handR=(-30, 0, 0)), loop=False, times=[0, 0.45, 1])
s0 = P(spine=10, chest=12, neck=14, head=(16, 10, 0), arm=(-36, -24, -4), fore=(-92, -14, 0), leg=(0, 8, 2))
move_('lost', 0.44, P(s0, armR=(-50, -24, -4), foreR=(-100, -10, 0), handR=(-20, 0, 0)), P(s0, head=(16, -12, 0), armL=(-50, 24, 4), foreL=(-100, 10, 0), handL=(-20, 0, 0)))
move_('look', 2.6, P(v, hips=8, spine=6, chest=(4, -10, 0), head=(4, -22, 0)), P(v, hips=8, spine=6, chest=(4, 10, 0), head=(4, 20, 0)))
move_('triumph', 1.4, P(hips=-6, spine=-12, chest=-16, neck=-14, head=-22, arm=(-40, 0, 118), fore=(-30, 0, 14), hand=(0, 0, 20), leg=(0, 8, 5)), P(hips=-6, spine=-14, chest=-20, neck=-14, head=-26, arm=(-36, 0, 132), fore=(-22, 0, 10), hand=(0, 0, 10), leg=(0, 8, 5)))
d0 = P(spine=10, chest=8, neck=8, head=(6, 16, 6), arm=(-14, 0, 126), fore=(-24, 0, 118), legL=(-10, 0, -4), shinL=14, legR=(-10, 0, 4), shinR=14)
move_('doom', 0.5, d0, P(d0, head=(6, -16, -6), spine=6))

# ---------------------------------------------------------------- the staff

gun = dict(armR=(26, -16, 4), foreR=(-92, -26, 0), armL=(-52, 34, 6), foreL=(-52, 26, 0))
a0 = P(hips=(4, 28, 0), spine=(6, -8, 0), chest=(6, 4, 0), neck=(0, -10, 0), head=(4, -14, 0), legL=(-26, -10, -4), shinL=24, legR=(18, 14, 4), shinR=14, footR=6, **gun)
move_('aim', 1.6, a0, P(a0, chest=(8, 5, 0), head=(6, -14, 0)))
move_('shoot', 0.16, P(a0, chest=(-2, 6, 0), head=(0, -14, 0)), P(a0, chest=(6, 4, 0)))
g0 = P(hips=(12, 10, 0), spine=(8, -6, 0), chest=(6, 0, 0), neck=-6, head=-4, legL=-48, shinL=16, legR=32, shinR=50, footR=24, **gun)
g1 = P(hips=(12, 6, 0), spine=(8, -4, 0), chest=(6, 0, 0), neck=-6, head=-4, legL=-12, shinL=26, legR=-24, shinR=104, footR=16, **gun)
def swap(p):  # the legs only: the gun stays where it is
    q = flip(p); return {**p, **{n: q[n] for n in BONES if n[:-1] in ('Leg', 'Shin', 'Foot')}}
gait('charge', 0.56, 3.06, 0.42, 0.33, 0.87, 0.3, g0, g1, swap(g0), swap(g1))
move_('bash', 0.7, a0, P(a0, hips=(-4, 40, 0), chest=(-4, 30, 0), head=(0, -44, 0), armR=(-30, 0, 60), foreR=(-110, 0, 0), armL=(-90, 40, 0), foreL=(-90, 0, 0)), P(a0, hips=(20, -20, 0), spine=(14, -14, 0), chest=(10, -24, 0), head=(0, 20, 0), armR=(-84, -20, 0), foreR=(-40, 0, 0), armL=(-60, 10, 0), foreL=(-60, 0, 0), legL=-46, shinL=40, legR=34, shinR=12), loop=False, times=[0, 0.62, 1])
out = P(hips=(-52, 0, 0), spine=(-12, 0, 0), chest=(-10, 0, 0), neck=(-20, 0, 0), head=(-10, 0, 0), arm=(-70, 0, 50), fore=(-20, 0, 0), legL=-60, shinL=30, legR=-34, shinR=20)
move_('ko', 0.6, P(hips=(-14, 0, 0), chest=(-20, 0, 0), head=(-26, 0, 0), arm=(-40, 0, 40), legL=-30, shinL=10), out, P(lie, legL=(-50, 0, -10), shinL=30), lie, loop=False, times=[0, 0.4, 0.75, 1])
move_('bored', 2.0, P(a0, head=(10, 20, 0)), P(a0, head=(6, -40, 0)))
gait('panic', 0.44, 3.4, 0.38, 0.3, 0.87, 0.34, P(r0, arm=(-165, 0, 20), fore=(-60, 0, 0)), P(r1, arm=(-150, 0, 40), fore=(-40, 0, 0)), P(flip(r0), arm=(-165, 0, 20), fore=(-60, 0, 0)), P(flip(r1), arm=(-150, 0, 40), fore=(-40, 0, 0)))


def write():
    out = []
    for n, (s, loop, keys) in MOVES.items():
        out.append(f'move {n} {s:g} {"loop" if loop else "once"}')
        for t, p in keys: out.append(f'{t:.3f} ' + ' '.join(f'{round(v, 1) + 0.0:g}' for b in BONES for v in p[b]) + (f' {p["Lift"]:.1f}' if 'Lift' in p else ''))
    open(os.path.join(OUT, 'Moves.txt'), 'w').write('\n'.join(out) + '\n')
    print(len(MOVES), 'moves')


# ---------------------------------------------------------------- a sheet to look at

def euler(x, y, z):
    x, y, z = (math.radians(v) for v in (x, y, z))
    X = np.array([[1, 0, 0], [0, math.cos(x), -math.sin(x)], [0, math.sin(x), math.cos(x)]])
    Y = np.array([[math.cos(y), 0, math.sin(y)], [0, 1, 0], [-math.sin(y), 0, math.cos(y)]])
    Z = np.array([[math.cos(z), -math.sin(z), 0], [math.sin(z), math.cos(z), 0], [0, 0, 1]])
    return Y @ X @ Z


TO = np.array([[-1, 0, 0], [0, 0, 1], [0, -1, 0]], float)  # from Blender's axes to Unity's


def frames(sk, pose):
    """Where every bone is and how it is turned, in Unity's axes, with the lowest point on the floor."""
    if 'Cape' in sk: pose = {**pose, 'Cape': (-0.85 * sum(pose[b][0] for b in ('Hips', 'Spine', 'Chest')) + 3, 0, 0)}  # it hangs
    at0 = {n: TO @ np.array(sk[n][0]) for n in sk}
    R, X = {}, {}
    order = [b for b in BONES if b in sk] + [n for n in sk if n not in BONES]
    for n in order:
        up = sk[n][2]
        r = euler(*pose[n]) if n in pose else np.eye(3)
        R[n] = r if up is None else R[up] @ r
        X[n] = at0[n] if up is None else X[up] + R[up] @ (at0[n] - at0[up])
    low = []
    for n, p, r in [('FootL', (0, -0.09, -0.07), 0), ('FootR', (0, -0.09, -0.07), 0), ('FootL', (0, -0.09, 0.2), 0), ('FootR', (0, -0.09, 0.2), 0), ('ShinL', (0, 0, 0), 0.07), ('ShinR', (0, 0, 0), 0.07), ('Hips', (0, 0, 0), 0.13), ('Chest', (0, 0.1, 0), 0.13), ('Head', (0, 0.12, 0), 0.12), ('HandL', (0, 0, 0), 0.03), ('HandR', (0, 0, 0), 0.03)]:
        low.append((X[n] + R[n] @ np.array(p))[1] - r)
    d = np.array([0, min(low) - pose.get('Lift', 0) / 100, 0])
    return at0, R, {n: x - d for n, x in X.items()}


def at_time(name, t):
    s, loop, keys = MOVES[name]
    return min(keys, key=lambda k: abs(k[0] - t))[1]


def show(path, who, only=None):
    import cast, people
    kit.clear()
    m, sk = cast.CAST[who]()
    rigob, obs = people.rig(m, sk, who)
    data = []
    for o in obs:
        o.modifiers.clear(); me = o.data
        v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); v = (TO @ v.reshape(-1, 3).T).T
        w = np.zeros((len(v), len(sk)), np.float32); names = [g.name for g in o.vertex_groups]; idx = [list(sk).index(n) for n in names]
        for i, q in enumerate(me.vertices):
            for g in q.groups: w[i, idx[g.group]] = g.weight
        data.append((o, v, w))
    sets = {'Hero': ['stand', 'run', 'jump', 'slide', 'punch', 'flail', 'getup', 'floored', 'hot', 'cool', 'up', 'slam', 'strut', 'nooo'], 'Villain': ['wait', 'read', 'grand', 'fist', 'point', 'scheme', 'cackle', 'spring', 'lost', 'look', 'triumph', 'doom'], 'Henchman': ['aim', 'shoot', 'charge', 'bash', 'ko', 'bored', 'panic']}
    shots = [(n, p) for n in (only or sets[who]) for _, p in MOVES[n][2]]
    across = 9
    yaw = euler(0, {'Hero': 122, 'Villain': 200, 'Henchman': -122}[who], 0)
    for i, (n, p) in enumerate(shots):
        at0, R, X = frames(sk, p)
        for o, v, w in data:
            out = np.zeros_like(v)
            for j, b in enumerate(sk):
                k = w[:, j:j + 1]
                if k.any(): out += k * ((R[b] @ (v - at0[b]).T).T + X[b])
            out = (yaw @ out.T).T + np.array([(i % across) * 1.5, -(i // across) * 2.35, 0])
            me = o.data.copy(); me.vertices.foreach_set('co', (TO.T @ out.T).T.astype(np.float32).ravel()); me.update()
            q = bpy.data.objects.new(n, me); bpy.context.scene.collection.objects.link(q)
    for o, _, _ in data: bpy.data.objects.remove(o)
    rows = (len(shots) + across - 1) // across
    sun = bpy.data.objects.new('s', bpy.data.lights.new('s', 'SUN')); sun.data.energy = 2.5; sun.rotation_euler = Vector(spot(0.5, -1, 0.8)).to_track_quat('-Z', 'Y').to_euler(); bpy.context.scene.collection.objects.link(sun)
    cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); cam.data.type = 'ORTHO'; cam.data.ortho_scale = max(across * 1.5, rows * 2.35) ; bpy.context.scene.collection.objects.link(cam)
    cam.location = spot((across - 1) * 0.75, 1.05 - (rows - 1) * 1.175, -20); cam.rotation_euler = Vector(spot(0, 0, 1)).to_track_quat('-Z', 'Y').to_euler()
    kit.render(path, cam, (1350, int(1350 * rows * 2.35 / (across * 1.5))), 6, (0.4, 0.42, 0.46), 0)
    print(who, len(shots), [n for n, _ in shots])


if __name__ == '__main__':
    if sys.argv[1] == 'write': write()
    else: show(sys.argv[2], sys.argv[3].capitalize(), sys.argv[4:] or None)
