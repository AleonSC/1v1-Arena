"""The bridge: two lanes over a river in the middle of nowhere, and the banks on both sides of it.

The cars stand on its shoulder round (0, 0, 0) and look along z; the lanes are to their left (x < -2.1), the railing and a long way down
to their right. Bridge is what stands, Banks the land, and River its water, which CauseRoad.cs moves about a little."""
from layby import *

EDGE, MIDDLE, OVER = -2.1, -5.85, -9.6  # where the tar begins, its middle, and where it ends
START, STOP = -45.0, 69.0               # of the bridge, along z
LOW = CAR['river'][1]                   # the water: Car.RiverLow
BAY, TOP = 9.0, 6.9                     # from one upright to the next, and how high the steel goes
SIDES = (-11.15, 3.40)                  # where the steel stands


def middle(x):
    """The river comes round one bend and goes round another."""
    return 12 + math.copysign(0.012 * max(0.0, abs(x) - 40) ** 2, x)


def high(x, z):
    """How high the ground is."""
    n = rough((x, z, 0), 11.0, 3) * 0.7
    wide = 46 - 0.16 * max(0.0, abs(x) - 40)
    out = abs(z - middle(x)) - wide - 1.5 * rough((x, z, 0), 17.0, 5)
    t = max(0.0, min(1.0, out / 14)); t = t * t * (3 - 2 * t)
    land = 0.5 + 0.03 * max(0.0, out - 14) + n
    # further away than anybody can see round the bend it's land again
    far = max(0.0, min(1.0, (math.hypot(x, z) - 118) / 20)); t = max(t, far)
    # level with the road where that comes ashore
    by = max(0.0, min(1.0, (abs(x + 3.4) - 7.4) / 5.0))
    land = land * by - 0.07 * (1 - by)
    return (LOW - 1.2) * (1 - t) + land * t


def strips(p):
    """Tar and paint, from one end of the world to the other."""
    zs = [-152, -120, -95, -75, -60, -52, START] + steps(START, STOP, 38)[1:] + [76, 86, 100, 124, 152]
    def strip(a, b, n, kind, col, y=0.0, z=zs): p.sheet3(lambda x, q: (x, y, q), steps(a, b, n), z, kind, col, smooth=70)
    strip(OVER, EDGE, 6, 'Tar', '#3b3c40')
    # the shoulder: poured in slabs on the bridge, gravel ashore
    on = [z for z in zs if START <= z <= STOP]
    strip(EDGE, 2.62, 5, 'Tar', '#5d5c5b', z=on); strip(-10.42, OVER, 1, 'Tar', '#5d5c5b', z=on)
    for end in ([z for z in zs if z <= START], [z for z in zs if z >= STOP]):
        strip(EDGE, 4.2, 6, 'Gravel', worn('#7d7464', 0.12, 1.5, 4), -0.02, end); strip(-11.2, OVER, 1, 'Gravel', worn('#7d7464', 0.12, 1.5, 4), -0.02, end)
    white, yellow = '#c9c6ba', '#c79a2c'
    for x in (EDGE - 0.22, OVER + 0.22): strip(x - 0.06, x + 0.06, 1, 'Plain', white, 0.004)
    for x in (MIDDLE - 0.11, MIDDLE + 0.11): strip(x - 0.05, x + 0.05, 1, 'Plain', yellow, 0.004)
    # where the slabs meet; you hear these go by
    for k in range(9):
        z = START + 1.5 + k * 13.9
        p.bx((-3.9, 0.003, z), (13.0, 0.012, 0.10), 'Metal', '#4a4d50'); p.bx((-3.9, 0.010, z), (13.0, 0.004, 0.03), 'Rubber', '#0c0c0e')


def steel(p):
    green, rust = worn('#4f6259', 0.16, 0.9, 6), worn('#6a4a36', 0.2, 0.5, 2)
    ups = [START + 4.5 + BAY * k for k in range(13)]  # nobody wants one of these in front of the window: they stand at 4.5, 13.5 and so on
    def beam(a, b, wide, deep, col=green):
        """An H of steel from one spot to another, its web along x."""
        a, b = Vector(a), Vector(b); to = b - a; far = to.length; to.normalize()
        side = Vector((1, 0, 0)); up = to.cross(side)
        if up.length < 0.1: side = Vector((0, 0, 1)); up = to.cross(side)
        up.normalize(); mid = (a + b) / 2
        m = Matrix.Translation(G(*mid)) @ Matrix((G(*side), G(*to), G(*up))).transposed().to_4x4()
        for s in (-1, 1): p.box((0, 0, s * (deep / 2 - 0.012)), (wide, far, 0.024), 'Plain', col, m=m)
        p.box((0, 0, 0), (0.022, far, deep - 0.04), 'Plain', col, m=m)
    for x in SIDES:
        n = len(ups)
        beam((x, 0.05, ups[0] - 4.5), (x, 0.05, ups[-1] + 1.5), 0.34, 0.42)
        beam((x, TOP, ups[1] - 0.2), (x, TOP, ups[-2] + 0.2), 0.36, 0.36)
        beam((x, 0.1, ups[0]), (x, TOP, ups[1]), 0.36, 0.34); beam((x, 0.1, ups[-1]), (x, TOP, ups[-2]), 0.36, 0.34)
        for k in range(1, n - 1): beam((x, 0.1, ups[k]), (x, TOP, ups[k]), 0.26, 0.24)
        for k in range(1, n - 2):
            up = k % 2 == 1
            beam((x, 0.15 if up else TOP - 0.1, ups[k]), (x, TOP - 0.1 if up else 0.15, ups[k + 1]), 0.20, 0.22)
        # plates, and what holds them
        for k in range(n):
            for y in ((0.18, TOP - 0.05) if 0 < k < n - 1 else (0.18,)):
                for s in (-1, 1):
                    q = x + s * 0.145
                    p.bx((q, y, ups[k]), (0.016, 0.62, 0.92), 'Plain', green, bevel=0.004)
                    if (s > 0) == (x < 0):
                        for a in (-0.34, -0.17, 0.17, 0.34):
                            for b in (-0.22, 0.22): p.ball(G(q + s * 0.008, y + b, ups[k] + a), 0.016, 'Rust', rust, seg=5)
    for k in range(1, len(ups) - 1):
        z = ups[k]
        for y in (TOP + 0.05, TOP - 0.75): beam((SIDES[0], y, z), (SIDES[1], y, z), 0.16, 0.16)
        for i in range(8):
            a, b = SIDES[0] + (SIDES[1] - SIDES[0]) * i / 8, SIDES[0] + (SIDES[1] - SIDES[0]) * (i + 1) / 8
            p.pipe([(a, TOP - (0.70 if i % 2 else 0.0), z), (b, TOP - (0.0 if i % 2 else 0.70), z)], 0.028, 'Plain', green, seg=5, caps=False)
        for s, t in ((-1, 0), (1, 0)):  # knees in the corners
            x = SIDES[0] if s < 0 else SIDES[1]
            p.pipe([(x, TOP - 1.7, z), (x - s * 1.0, TOP - 0.78, z)], 0.045, 'Plain', green, seg=5, caps=False)
        if k < len(ups) - 2:
            for a, b in (SIDES, SIDES[::-1]): p.pipe([(a, TOP + 0.10, z), (b, TOP + 0.10, ups[k + 1])], 0.032, 'Plain', green, seg=5, caps=False)


def deck(p):
    grey = worn('#8d897f', 0.12, 1.4, 5)
    long, mid = STOP - START, (START + STOP) / 2
    p.bx((-3.9, -0.21, mid), (15.1, 0.36, long), 'Plain', grey, seg=1)
    for x, w in ((2.86, 0.50), (-10.66, 0.50)):  # the kerb
        for k in range(19):
            z = START + 3 + k * 6; p.bx((x, 0.12, z), (w, 0.30, 5.97), 'Plain', grey, bevel=0.02)
    steelgrey = worn('#8e9498', 0.14, 0.7, 3)
    for x in (2.86, -10.66):
        k = 0; z = START + 0.9
        while z < STOP:
            p.bx((x, 0.66, z), (0.07, 0.80, 0.055), 'Metal', steelgrey, bevel=0.006); p.bx((x, 0.275, z), (0.18, 0.014, 0.16), 'Metal', steelgrey)
            z += 1.8
        for y, r in ((1.07, 0.040), (0.80, 0.022), (0.54, 0.022)):
            for a in range(int(START), int(STOP), 19): p.pipe([(x, y, a), (x, y, a + 18.98)], r, 'Metal', steelgrey, seg=8, caps=False)
    # and what carries it
    dark = worn('#46534c', 0.15, 1.2, 7)
    for x in (-10.4, -6.1, -1.7, 2.6): p.bx((x, -1.05, mid), (0.05, 1.35, long), 'Plain', dark); p.bx((x, -1.72, mid), (0.42, 0.05, long), 'Plain', dark)
    for k in range(13): p.bx((-3.9, -0.80, START + 4.5 + BAY * k), (14.6, 0.55, 0.22), 'Plain', dark)
    for z in (-17.0, 41.0):
        p.bx((-3.9, -2.05, z), (15.4, 0.65, 2.5), 'Plain', grey, bevel=0.06)
        for x in (-9.2, 1.4): p.lathe([(1.15, LOW - 1.5), (1.0, LOW + 1.0), (0.85, -2.3)], 'Plain', grey, c=G(x, 0, z), seg=20, caps=False, smooth=40)
        p.bx((-3.9, LOW - 0.2, z), (15.6, 1.9, 4.2), 'Plain', worn('#5f625a', 0.2, 1.0, 9), bevel=0.25)
    for z, s in ((START - 0.6, -1), (STOP + 0.6, 1)): p.bx((-3.9, -3.7, z), (15.6, 7.2, 1.2), 'Plain', grey, bevel=0.03)


def signs(p):
    def post(x, z, tall, foot=0.0, r=0.035): p.pipe([(x, foot - 0.1, z), (x, foot + tall, z)], r, 'Metal', '#8b9097', seg=8)
    # advice for whoever sits in the car
    x, z = 3.02, 8.7
    post(x, z, 2.35, 0.27)
    p.bx((x, 2.18, z - 0.045), (0.92, 0.86, 0.02), 'Plain', '#e9e7df', bevel=0.006); p.bx((x, 2.18, z - 0.040), (0.98, 0.92, 0.014), 'Plain', '#17181a', bevel=0.006)
    for h, t, s in ((2.44, 'NO', 0.20), (2.24, 'LITTERING', 0.155), (2.04, 'FINE $500', 0.145), (1.86, 'A PIECE', 0.12)): say(p, t, s, (x, h, z - 0.058), 'Plain', '#a02a24' if h == 2.24 else '#17181a')
    # the speed that they weren't doing
    x, z = 3.02, 31.0
    post(x, z, 2.45, 0.27); p.bx((x, 2.30, z - 0.045), (0.66, 0.82, 0.02), 'Plain', '#e9e7df', bevel=0.004)
    for h, t, s in ((2.57, 'SPEED', 0.15), (2.42, 'LIMIT', 0.15), (2.13, '35', 0.40)): say(p, t, s, (x, h, z - 0.058), 'Plain', '#17181a')
    # what it's called, over the way in
    z = START + 4.5 + BAY
    for turn, back in ((0, -1), (180, 1)):
        at = z + back * 0.20 if back < 0 else z + 0.20
        p.bx((-3.9, TOP - 1.35, at), (5.2, 0.86, 0.03), 'Plain', '#1f5a3c', bevel=0.01)
        say(p, 'LAST CHANCE BRIDGE', 0.34, (-3.9, TOP - 1.25, at + back * 0.02), 'Plain', '#eceadf', turn=(0, turn, 0)); say(p, 'NO STOPPING', 0.18, (-3.9, TOP - 1.60, at + back * 0.02), 'Plain', '#eceadf', turn=(0, turn, 0))
    # a town that is far away and says so
    y = high(6.6, 82.0); post(5.6, 82.0, 2.2, y); post(7.0, 82.0, 2.2, y); p.bx((6.3, y + 1.75, 81.95), (2.0, 0.95, 0.03), 'Plain', '#1f5a3c', bevel=0.01)
    for h, t in ((2.02, 'NOWHERE   6'), (1.75, 'TOLEDO   410'), (1.48, 'THE SEASIDE   ?')): say(p, t, 0.19, (6.3, y + h, 81.932), 'Plain', '#eceadf')
    # a board by the road, and somebody parked beside it
    x, z, a = 9.6, -46.5, 16
    q = M(x, high(x, z), z, 0, a, 0)
    for s in (-1, 0, 1): p.bx((s * 2.7, 1.3, 0.25), (0.20, 5.4, 0.20), 'Bark', '#5b4c3b', m=q)
    p.bx((0, 4.6, 0), (7.4, 3.3, 0.14), 'Plain', '#e7dcbc', m=q); p.bx((0, 2.90, -0.05), (7.6, 0.10, 0.5), 'Metal', '#5c6067', m=q)
    for h, t, s, c in ((5.45, 'NOTHING TO HIDE?', 0.78, '#a02a24'), (4.55, 'BIG LOU\'S BURGERS', 0.58, '#22242a'), (3.70, 'ACROSS THE BRIDGE   OPEN LATE   NO QUESTIONS', 0.27, '#22406a')): words(p, t, s, q @ M(0, h, -0.08) @ E(yaw=180), 'Plain', c, deep=0.02)
    for s in (-1, 1): p.pipe([(s * 1.9, 2.95, -0.2), (s * 1.9, 3.00, -1.0)], 0.03, 'Metal', '#5c6067', m=q); p.bx((s * 1.9, 3.03, -1.05), (0.5, 0.10, 0.16), 'Head', '#ffd9a0', turn=(-35, 0, 0), m=q)
    # what others have thrown out of their windows, and missed
    for k in range(34):
        x, z = 1.5 + 1.05 * chance(k, 3), -20 + 40 * chance(k, 4)
        r = 0.02 + 0.04 * chance(k, 5) ** 2
        p.ball(G(x, r * 0.5, z), (r * 1.3, r, r * 0.8), 'Plain', kit.shade('#6f685c', 0.7 + 0.6 * chance(k, 6)), seg=6, rot=(0, 0, 360 * chance(k, 7)), gloss=0.1)
    for k, (x, z, c) in enumerate(((2.3, 3.6, '#c33b2e'), (2.45, -5.2, '#3d7fb0'), (1.9, -12.0, '#d8d2c0'), (2.2, 7.1, '#c9a13a'))): p.lathe([(0.0, -0.055), (0.030, -0.055), (0.033, 0.045), (0.0, 0.055)], 'Metal', c, m=M(x, 0.034, z, 90, 70 * k, 0) @ kit.turn(90, 0, 0), seg=10, caps=False)


def banks():
    p = Piece('Banks'); p.part = 'Banks'
    side = [4.2, 5.6, 7.4, 9.6, 12.4, 15.5] + steps(19, 61, 12) + [66, 72, 79, 87, 97, 109, 123, 140, 160]
    xs = [-7.0 - q for q in reversed(side)] + [-8, -4.4, -1, 2.0] + side
    zs = [-160, -138, -118, -100, -86, -75, -67, -61, -56.5, -53, -50.5, -48.5, -46.5, -44.5, -42.5, -40.5, -38.5, -36.5, -34.5, -32, -28, -20, -8, 12, 32, 44, 50, 54, 56.5, 58.5, 60.5, 62.5, 64.5, 66.5, 68.5, 70.5, 72.5, 75, 78, 82, 88, 96, 107, 121, 140, 160]
    def paint(v):
        x, z, y = -v.x, -v.y, v.z
        wet = max(0.0, min(1.0, (LOW + 2.2 - y) / 2.0)); bare = max(0.0, min(1.0, 0.5 + 0.9 * rough(v, 5.0, 4) + (0.3 if -11 < y < -2 else -0.25)))
        return mix(mix(mix('#4d5c33', '#7a7345', 0.4 + 0.8 * rough(v, 6.0, 9)), '#6d6047', bare), '#332d24', wet)
    p.sheet3(lambda x, z: (x, high(x, z), z), xs, zs, 'Grass', paint, smooth=60)
    # stones at the water's edge
    for k in range(130):
        x = -70 + 140 * chance(k, 1); s = 1 if k % 2 else -1
        z = middle(x) + s * (46 - 0.16 * max(0.0, abs(x) - 40) + 1.5 + 3.5 * chance(k, 2)); r = 0.25 + 0.8 * chance(k, 3) ** 2
        p.ball(G(x, high(x, z) + r * 0.2, z), (r * (0.8 + 0.6 * chance(k, 4)), r * 0.9, r * 0.6), 'Earth', kit.shade('#7b776c', 0.6 + 0.6 * chance(k, 5)), seg=7, rot=(0, 0, 360 * chance(k, 6)))
    return p


def river():
    """Flat, but not quite: what lies on it are the moon and two colours of police."""
    p = Piece('River'); p.part = 'River'
    def level(x, z): return LOW + 0.085 * rough((x, z, 0), 2.6, 21) + 0.05 * rough((x * 0.5, z, 0), 1.2, 22)
    def patch(xs, zs): p.sheet3(lambda x, z: (x, level(x, z), z), xs, zs, 'Glass', '#0b1820', smooth=180)
    patch(steps(-16, 44, 48), steps(-36, 60, 77))
    patch(steps(44, 140, 34), steps(-36, 140, 62)); patch(steps(-120, -16, 36), steps(-110, 60, 60))
    return p


def bridge():
    p = Piece('Bridge'); p.part = 'Bridge'
    deck(p); strips(p); steel(p); signs(p)
    return [light(p, rays=8, reach=0.8, strong=0.5, floor=0.35), light(banks(), rays=8, reach=2.5, strong=0.4, floor=0.5), river()]


VIEWS = {'driver': ((-0.38, 1.26, 0.02), (0.2, 1.3, 6), 80), 'over': ((-0.38, 1.40, 0.02), (13, -8, 4), 80), 'officer': ((-1.6, 1.66, -1.2), (3, 1.2, 6), 70), 'parked': ((2.9, 1.32, -58), (0, 2.0, -20), 62), 'air': ((38, 14, -48), (-3, -3, 14), 58)}

if __name__ == '__main__':  # python3 bridge.py [names of VIEWS]
    import wagon
    kit.clear()
    light = lambda p, **k: p
    parts = bridge(); print([(q.part, q.faces()) for q in parts])
    p = Piece('All'); p.part = 'All'
    for q in parts: p.merge(q, Matrix.Identity(4), part='All')
    for n in [a for a in sys.argv[1:] if a in VIEWS] or VIEWS:
        at_, to, fov = VIEWS[n]; wagon.looks('bridge-' + n, p, at_, to, fov, samples=12)
