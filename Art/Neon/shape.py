"""The suit of Ricochet's players as a formula: for any spot in space, how far it is from the surface, what it is made of there, and
how far it is to the nearest strip of light. body.py turns that into a model.

Axes as in the game: x to the right, y up, z to the front, metres. Everything is given for the right half and mirrored.
The joints come from Rest in Assets/Scripts/Scenarios/Ricochet/Sim/Stance.cs."""
import os, re
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
SIM = os.path.join(HERE, '..', '..', 'Assets', 'Scripts', 'Scenarios', 'Ricochet', 'Sim', 'Stance.cs')
NAMES = ['Hips', 'Spine', 'Chest', 'Neck', 'Head', 'ArmL', 'ForeL', 'HandL', 'ArmR', 'ForeR', 'HandR', 'ThighL', 'CalfL', 'FootL', 'ThighR', 'CalfR', 'FootR']


def joints():
    text = open(SIM).read()
    text = text[text.index('Rest ='):]
    text = text[:text.index('};')]
    got = [[float(n) for n in re.findall(r'(-?[\d.]+)f', line.split('//')[0])] for line in text.split('\n') if 'new Vector3' in line]
    assert len(got) == 17
    return {n: np.array(v, dtype=np.float32) for n, v in zip(NAMES, got)}


J = joints()
A, F, H = J['ArmR'], J['ForeR'], J['HandR']
T, C, S = J['ThighR'], J['CalfR'], J['FootR']


def unit(v): v = np.asarray(v, dtype=np.float32); return v / np.linalg.norm(v)


UP_ARM, FORE = unit(F - A), unit(H - F)
OUT_ARM = unit(np.cross(UP_ARM, (0, 0, -1)))        # away from the body, square to the arm
if OUT_ARM[1] < 0: OUT_ARM = -OUT_ARM
PALM = -unit(np.cross(FORE, (0, 0, -1)));  PALM = PALM if PALM[1] < 0 else -PALM  # what the inside of the hand looks at: in and down
SIDE = unit(np.cross(FORE, PALM))                   # across the hand, towards the thumb or away from it
if SIDE[2] < 0: SIDE = -SIDE


# ---------------------------------------------------------------- how far it is to...

def length(v): return np.sqrt((v * v).sum(-1))
def ball(p, c, r): return length(p - np.float32(c)) - r


def egg(p, c, r):
    q = (p - np.float32(c)); r = np.float32(r)
    k0, k1 = length(q / r), length(q / (r * r))
    return k0 * (k0 - 1) / np.maximum(k1, 1e-6)


def cone(p, a, b, ra, rb):
    """A stick with round ends, ra thick at a and rb at b."""
    a, b = np.float32(a), np.float32(b); d = b - a
    t = np.clip(((p - a) @ d) / (d @ d), 0, 1)
    return length(p - a - t[..., None] * d) - (ra + (rb - ra) * t)


def brick(p, c, axes, half, r):
    q = np.stack([np.abs((p - np.float32(c)) @ np.float32(a)) - (h - r) for a, h in zip(axes, half)], -1)
    return length(np.maximum(q, 0)) + np.minimum(q.max(-1), 0) - r


def melt(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def cut(a, b, k=0.004): return -melt(-a, -b, k)


def polygon(x, y, pts):
    """Less than 0 inside."""
    pts = np.float32(pts); d = np.full(x.shape, 1e9, np.float32); inside = np.zeros(x.shape, bool)
    for i in range(len(pts)):
        (ax, ay), (bx, by) = pts[i], pts[(i + 1) % len(pts)]
        ex, ey = bx - ax, by - ay
        t = np.clip(((x - ax) * ex + (y - ay) * ey) / (ex * ex + ey * ey), 0, 1)
        d = np.minimum(d, np.hypot(x - ax - t * ex, y - ay - t * ey))
        cross = (ay > y) != (by > y)
        with np.errstate(divide='ignore', invalid='ignore'): inside ^= cross & (x < (bx - ax) * (y - ay) / (by - ay if by != ay else 1e-9) + ax)
    return np.where(inside, -d, d)


def path(x, y, pts):
    d = np.full(x.shape, 1e9, np.float32); pts = np.float32(pts)
    for (ax, ay), (bx, by) in zip(pts[:-1], pts[1:]):
        ex, ey = bx - ax, by - ay
        t = np.clip(((x - ax) * ex + (y - ay) * ey) / (ex * ex + ey * ey), 0, 1)
        d = np.minimum(d, np.hypot(x - ax - t * ex, y - ay - t * ey))
    return d


# ---------------------------------------------------------------- the body under it

def bare(p):
    """Torso, arm, leg and head, each by itself."""
    k = 0.045
    body = egg(p, (0, .945, -.005), (.150, .105, .100))
    body = melt(body, egg(p, (0, 1.085, 0), (.122, .135, .086)), .06)
    body = melt(body, egg(p, (0, 1.29, -.008), (.152, .185, .108)), .06)
    body = melt(body, cone(p, (0, 1.425, -.015), (.150, 1.425, -.012), .066, .058), k)
    body = melt(body, cone(p, (.01, 1.515, -.022), (.140, 1.455, -.016), .044, .040), .03)
    body = melt(body, egg(p, (.072, 1.352, .070), (.082, .062, .042)), .022)       # chest
    body = melt(body, egg(p, (.112, 1.285, -.045), (.055, .130, .055)), .03)       # back
    body = melt(body, egg(p, (.072, .925, -.066), (.080, .085, .062)), .03)        # seat
    body = melt(body, cone(p, (0, 1.45, -.017), (0, 1.60, -.006), .055, .052), .03)
    spine = np.hypot(p[..., 0], np.minimum(p[..., 2] + .118, 0) * 0)               # a groove down the back
    body = body + .010 * np.exp(-(spine / .014) ** 2) * (p[..., 2] < -.03) * np.clip((1.45 - p[..., 1]) / .1, 0, 1)

    arm = ball(p, A + (.012, -.004, 0), .064)
    arm = melt(arm, cone(p, A + UP_ARM * .02, F, .051, .040), .03)
    arm = melt(arm, egg(p, A + UP_ARM * .15 + (0, 0, .016), (.045, .055, .036)), .03)
    arm = melt(arm, egg(p, A + UP_ARM * .14 + (0, 0, -.018), (.045, .060, .034)), .03)
    arm = melt(arm, cone(p, F, H - FORE * .01, .041, .0275), .025)
    arm = melt(arm, cone(p, F + FORE * .055, F + FORE * .10, .043, .038), .03)
    arm = np.minimum(arm, hand(p))

    leg = cone(p, T + (.002, -.02, 0), C, .086, .054)
    leg = melt(leg, egg(p, (.108, .74, .030), (.066, .165, .060)), .03)
    leg = melt(leg, egg(p, (.092, .74, -.030), (.062, .160, .054)), .03)
    leg = melt(leg, ball(p, C + (0, .004, .004), .054), .025)
    leg = melt(leg, cone(p, C, S + (0, .03, 0), .050, .036), .025)
    leg = melt(leg, egg(p, (.106, .365, -.024), (.048, .105, .046)), .03)
    boot = cone(p, S + (0, .02, .002), (.110, .050, .085), .044, .034)
    boot = melt(boot, cone(p, (.107, .040, -.052), (.114, .034, .120), .041, .036), .03)
    boot = melt(boot, egg(p, (.116, .036, .112), (.043, .034, .062)), .02)
    boot = cut(boot, .003 - p[..., 1], .006)
    leg = melt(leg, boot, .02)

    head = egg(p, (0, 1.705, -.008), (.104, .126, .126))
    head = melt(head, egg(p, (0, 1.640, .030), (.076, .072, .086)), .035)          # chin
    head = melt(head, cone(p, (0, 1.60, -.02), (0, 1.63, -.02), .066, .080), .025)
    return body, arm, leg, head


def hand(p):
    """A glove, fingers a little bent, as if round a ball."""
    wrist = H
    palm = brick(p, wrist + FORE * .050 + PALM * .002, (FORE, PALM, SIDE), (.046, .017, .043), .015)
    d = melt(palm, cone(p, wrist - FORE * .02, wrist + FORE * .02, .029, .027), .02)
    for i in range(4):
        s = (-.031 + .0205 * i); long = (.034, .040, .043, .037)[i]
        a = wrist + FORE * .092 + SIDE * s; b = a + FORE * long * .92 + PALM * long * .40 + SIDE * s * .25; c = b + FORE * long * .58 + PALM * long * .72 + SIDE * s * .15
        d = melt(d, np.minimum(cone(p, a, b, .0115, .0105), cone(p, b, c, .0105, .0085)), .008)
    a = wrist + FORE * .020 + SIDE * .036; b = a + FORE * .036 + SIDE * .030 + PALM * .018; c = b + FORE * .030 + SIDE * .006 + PALM * .022
    return melt(d, np.minimum(cone(p, a, b, .0155, .0125), cone(p, b, c, .0125, .0095)), .012)


# ---------------------------------------------------------------- what is worn on it

CLOTH, PLATE, GLASS = 0.0, 0.5, 1.0
HUB = np.float32((0, 1.330, 0))
BACK = -.1285                                           # where the disc hangs

CHEST = [(-.01, 1.205), (.048, 1.212), (.128, 1.272), (.160, 1.365), (.148, 1.432), (.066, 1.474), (.040, 1.448), (-.01, 1.432)]
REAR = [(-.01, 1.150), (.050, 1.162), (.120, 1.250), (.150, 1.360), (.140, 1.446), (.060, 1.500), (-.01, 1.496)]
VISOR = [(-.01, 1.752), (.052, 1.750), (.088, 1.735), (.104, 1.700), (.094, 1.672), (.060, 1.650), (.026, 1.632), (-.01, 1.628)]


def whole(p):
    """How far it is, and what it is made of."""
    p = np.asarray(p, dtype=np.float32).copy(); p[..., 0] = np.abs(p[..., 0])
    x, y, z = p[..., 0], p[..., 1], p[..., 2]
    body, arm, leg, head = bare(p)
    trunk = melt(body, arm, .028)
    trunk = melt(trunk, leg, .022)
    d = np.minimum(trunk, head); made = np.zeros(x.shape, np.float32)

    def wear(d, made, on, region, thick, how=PLATE, k=.004):
        w = cut(on - thick, region, k)
        return np.minimum(d, w), np.where(w < d, how, made)
    ta, tf = (p - A) @ UP_ARM, (p - F) @ FORE
    out = (p - A) @ OUT_ARM                                               # to the outside of the arm
    away = (p - (A + (.012, -.004, 0)))
    d, made = wear(d, made, body, np.maximum(polygon(x, y, CHEST), -z), .012)
    d, made = wear(d, made, body, np.maximum(polygon(x, y, REAR), z), .011)
    for low, high in ((1.128, 1.186), (1.062, 1.120), (.998, 1.054)):
        d, made = wear(d, made, body, np.maximum(polygon(x, y, [(.004, low), (.050, low), (.066, (low + high) / 2 + .01), (.060, high), (.004, high)]), -z), .006)
    d, made = wear(d, made, body, np.maximum(polygon(z, y, [(-.075, 1.06), (.030, 1.03), (.050, 1.16), (-.010, 1.225), (-.080, 1.19)]), .07 - x), .006)
    d, made = wear(d, made, trunk, np.maximum(np.abs(y - .968 - .10 * np.abs(z) * 0) - .018, x - .22), .011)
    d, made = wear(d, made, trunk, np.maximum(polygon(z, y, [(-.062, .932), (.062, .932), (.052, .830), (.012, .775), (-.048, .845)]), .118 - x), .013)
    d, made = wear(d, made, melt(body, arm, .028), np.maximum(length(away) - .092, np.maximum(ta - .062, -.030 - out - .30 * ta)), .015)
    d, made = wear(d, made, arm, np.maximum(np.abs(ta - .150) - .016, .10 - x), .007)
    d, made = wear(d, made, arm, np.maximum(np.abs(tf - .118) - .078, -.012 - (p - F) @ OUT_ARM - .10 * (tf - .04)), .012)
    d, made = wear(d, made, arm, np.maximum(np.abs(tf - .222) - .012, 0 * x), .007)
    d, made = wear(d, made, arm, np.maximum(brick(p, H + FORE * .052 - PALM * .018, (FORE, PALM, SIDE), (.034, .020, .034), .008), 0 * x), .005)
    front = z + (x - .1) * .8
    d, made = wear(d, made, leg, np.maximum(polygon(front, y, [(-.012, .842), (.13, .842), (.13, .640), (.062, .580), (.020, .625)]), .02 - x), .009)
    d, made = wear(d, made, leg, cut(egg(p, (C[0], .502, .052), (.056, .066, .052)), -z, .004), .015)
    d, made = wear(d, made, leg, np.maximum(polygon(z, y, [(-.004, .425), (.10, .425), (.10, .170), (.010, .170), (-.012, .30)]), .02 - x), .012)
    d, made = wear(d, made, leg, np.maximum(np.abs(y - .150) - .012, 0 * x), .011)
    d, made = wear(d, made, leg, np.maximum(y - .022, 0 * x), .005)
    d, made = wear(d, made, leg, np.maximum(polygon(z, y, [(.062, .10), (.20, .10), (.20, .0), (.085, .0)]), 0 * x), .005)
    # The helmet: glass set into it, a brow over that, ears and a crest
    skull = head
    seen = np.maximum(polygon(x, y, VISOR), .018 - z)
    d = np.where(head < trunk + .002, np.maximum(d, -cut(-(skull + .0055), seen, .002)), d)
    made = np.where((head < trunk + .004) & (made == 0) & (y > 1.585), PLATE, made)
    made = np.where((seen < .0005) & (head < .004) & (d > -.02), GLASS, made)
    d, made = wear(d, made, skull, np.maximum(np.maximum(-seen - .0, seen - .0095), np.maximum(-.005 - z, 1.66 - y)), .0055)
    d, made = wear(d, made, skull, np.maximum(np.maximum(x - .013, z - .062), 1.70 - y), .009)
    ear = np.maximum(np.hypot(y - 1.690, z + .010) - .034, np.abs(x - .100) - .013)
    made = np.where(ear < d, PLATE, made); d = np.minimum(d, ear)
    jaw = cut(skull - .006, polygon(z, y, [(-.05, 1.60), (.13, 1.575), (.13, 1.618), (.045, 1.640), (.0, 1.658), (-.045, 1.655)]), .003)
    made = np.where(jaw < d, PLATE, made); d = np.minimum(d, jaw)
    # The disc on the back
    r, deep = np.hypot(x, y - HUB[1]), z - BACK + .010
    for low, high, thick in ((.078, .136, .010), (.0, .040, .012)):
        ring = np.maximum(np.maximum(low - r, r - high), np.abs(deep) - thick) if high > .05 else np.maximum(r - high, np.abs(deep - .006) - thick - .006)
        q = np.stack([np.maximum(low - r, r - high) + .004, np.abs(deep) - thick + .004], -1)
        ring = length(np.maximum(q, 0)) + np.minimum(q.max(-1), 0) - .004 if high > .05 else ring
        made = np.where(ring < d, PLATE, made); d = np.minimum(d, ring)
    for k in range(3):
        a = np.pi / 2 + k * 2.0944; way = np.float32((np.cos(a), np.sin(a)))
        t = np.clip(x * way[0] + (y - HUB[1]) * way[1], .03, .09); arm_ = np.maximum(np.hypot(x - t * way[0], y - HUB[1] - t * way[1]) - .010, np.abs(deep) - .006)
        t2 = np.clip(-x * way[0] + (y - HUB[1]) * way[1], .03, .09); arm2 = np.maximum(np.hypot(-x - t2 * way[0], y - HUB[1] - t2 * way[1]) - .010, np.abs(deep) - .006)
        both = np.minimum(arm_, arm2); made = np.where(both < d, PLATE, made); d = np.minimum(d, both)
    return d, made


def strips(p, n):
    """How far it is to the nearest strip of light, along the surface. Less than 0: on it. n: which way the surface looks."""
    p = np.asarray(p, dtype=np.float32).copy(); left = p[..., 0] < 0
    n = n.copy(); n[..., 0] = np.where(left, -n[..., 0], n[..., 0]); p[..., 0] = np.abs(p[..., 0])
    x, y, z = p[..., 0], p[..., 1], p[..., 2]
    body, arm, leg, head = bare(p)
    least = np.minimum(np.minimum(body, arm), np.minimum(leg, head))
    d = np.full(x.shape, 1.0, np.float32)
    far = np.float32(1.0)

    def on(where, line, half): nonlocal d; d = np.where(where, np.minimum(d, line - half), d)
    is_body, is_arm, is_leg, is_head = body <= least + .012, (arm <= least + .003) & (x > .15), leg <= least + .003, (head <= least + .002) & (y > 1.57)
    front, back = z > .0, z < -.02
    r = np.hypot(x, y - HUB[1]); disc = back & (r < .142) & (z < BACK + .012)
    # The front: from the collar over the chest, down the sides and into the legs
    on(is_body & front & ~is_head & (z > .02), path(x, y, [(.022, 1.418), (.060, 1.395), (.118, 1.395), (.130, 1.330), (.092, 1.262), (.084, 1.190), (.092, 1.080), (.088, .995)]), .0042)
    on(is_body & front & ~is_head, np.abs(np.hypot(x, y - 1.345) - .024), .0036)
    on(is_body & front & ~is_head & (z > .02), path(x, y, [(0, 1.318), (0, 1.215)]), .0030)
    # The back: round the disc and down
    on(is_body & back & ~disc & ~is_head, path(x, y, [(.028, 1.182), (.030, 1.120), (.062, 1.060), (.066, .992)]), .0040)
    on(is_body & back & ~disc & ~is_head, path(x, y, [(.030, 1.488), (.092, 1.462), (.150, 1.440)]), .0036)
    on(disc, np.abs(r - .107), .0110)
    on(disc, np.abs(r - .024), .0040)
    # The belt
    on((np.abs(y - .968) < .03) & ~is_arm, np.abs(y - .968), .0032)
    # Arms: down the outside, and two bands
    ta, tf = (p - A) @ UP_ARM, (p - F) @ FORE
    side_a, side_f = (p - A) @ np.float32((0, 0, 1)), (p - F) @ np.float32((0, 0, 1))
    outer = n @ OUT_ARM > .2
    on(is_arm & outer & (ta > .012) & (ta < .130), np.abs(side_a), .0040)
    on(is_arm & (ta > .05) & (tf < .10), np.abs(ta - .150), .0045)
    on(is_arm & outer & (tf > .055) & (tf < .185), np.abs(side_f) , .0045)
    on(is_arm & outer & (tf > .035) & (tf < .062), np.abs(tf - .055), .0036)
    on(is_arm & (tf > .20) & (tf < .245), np.abs(tf - .222), .0040)
    knuckle = (p - H) @ -PALM > .012
    on(is_arm & knuckle & (tf > .28), np.abs(np.hypot((p - H) @ FORE - .052, (p - H) @ SIDE) - .017), .0030)
    # Legs: down the outside of the thigh, round over the knee, down the shin, and the edge of the sole
    outside = n[..., 0] > .25
    on(is_leg & (n[..., 0] > .1) & (y > .55) & (y < .90), path(z, y, [(.000, .900), (.004, .770), (.030, .640), (.034, .575)]), .0045)
    on(is_leg & (z > .01) & (y > .40) & (y < .60), np.abs(length(p - (C[0], .502, .070)) - .040), .0034)
    on(is_leg & (n[..., 2] > .1) & (y > .165) & (y < .415), path(x, y, [(C[0] + .012, .410), (C[0] + .014, .300), (C[0] + .010, .172)]), .0042)
    on(is_leg & (n[..., 2] < -.1) & (y > .165) & (y < .47), path(x, y, [(C[0], .455), (C[0] + .002, .300), (C[0] + .004, .172)]), .0032)
    on(is_leg & (y < .19) & (y > .11), np.abs(y - .150), .0036)
    on(is_leg & (y < .06), np.abs(y - .024), .0038)
    # The helmet: along the glass, over the crest, round the ears
    seen = np.maximum(polygon(x, y, VISOR), .018 - z)
    on(is_head & (z > -.02) & (y > 1.655), np.abs(seen - .0045), .0026)
    on(is_head & (y > 1.72) & (z < .060), x, .0034)
    on(is_head & (y > 1.60) & (z < -.05), x, .0030)
    ear = np.hypot(y - 1.690, z + .010)
    on(is_head & (n[..., 0] > .6), np.abs(ear - .022), .0036)
    return d
