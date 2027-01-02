"""The house: walls, windows, stairs, what hangs on the walls, and everything from toys.py and things.py that never moves.

House.cs has the plan (layout.json). Every room is a part of its own, so that the game only draws the ones in view.
"""
from toys import *

U, TALL = PLAN['upper'], PLAN['tall']
ROOMS = {r['name']: r for r in PLAN['rooms']}
DOORS = {k: v for k, v in ROOMS.items() if k.startswith('Door')}
RAIL = 0.95
# Per room: wallpaper, its tint, what's below the rail (material, colour) or None, trim, ceiling.
STYLE = {
    'Bedroom': ('Stars', NEUTRAL, ('Paint', '#e9e2d0'), '#f2ead6', '#cfd6e2'), 'Hall': ('Wallpaper', NEUTRAL, ('Panel', '#7a4a2c'), '#6b4326', '#e6dfce'), 'Stairs': ('Wallpaper', '#7a7466', ('Panel', '#7a4a2c'), '#6b4326', '#e6dfce'),
    'Kitchen': ('Plaster', '#d8c48e', ('Gloss', '#dfe8e2'), '#4a7f78', '#efe9da'), 'Living': ('Leaves', NEUTRAL, ('Panel', '#6b4028'), '#54301c', '#d9cdb4'),
}
# Room, wall, middle along it (game x or z), width, from, to (over the floor).
WINDOWS = [('Bedroom', 'W', 11.4, 2.2, 1.2, 3.4), ('Bedroom', 'E', 13.0, 2.6, 1.3, 3.5), ('Hall', 'N', 1.2, 2.0, 1.2, 3.5), ('Hall', 'N', 10.4, 2.0, 1.3, 3.5), ('Stairs', 'E', 20.4, 2.4, 3.4, 8.0),
           ('Kitchen', 'E', 11.6, 2.4, 1.3, 3.4), ('Kitchen', 'E', 3.6, 2.4, 1.2, 3.4), ('Kitchen', 'S', 16.6, 3.0, 1.2, 3.4), ('Living', 'S', 7.4, 2.4, 1.0, 3.5), ('Living', 'S', -8.6, 3.0, 1.0, 3.5), ('Living', 'N', -6.7, 2.4, 1.3, 3.5)]
SCONCES = [('Bedroom', 'W', 6.9), ('Bedroom', 'W', 18.2), ('Bedroom', 'E', 7.7), ('Bedroom', 'E', 17.5), ('Hall', 'N', -0.6), ('Hall', 'N', 5.6), ('Hall', 'S', 8.6), ('Stairs', 'W', 20.0), ('Stairs', 'E', 26.6), ('Stairs', 'E', 16.0),
           ('Kitchen', 'N', 20.6), ('Kitchen', 'W', 3.2), ('Kitchen', 'E', 8.0), ('Living', 'S', 3.9), ('Living', 'S', -3.6), ('Living', 'N', 5.9), ('Living', 'N', -0.4), ('Living', 'N', -11.4), ('Living', 'W', -4.6), ('Living', 'W', 3.6)]


def frame(room, side):
    """A wall seen from inside its room, from the left: x runs along it, it faces -y. Also its length, and where along it a game x or z is."""
    (x0, y0, z0), (x1, _, z1) = ROOMS[room]['from'], ROOMS[room]['to']
    if side == 'N': return move(-x0, -z1, y0) @ turn(z=180), x1 - x0, lambda v: v - x0
    if side == 'S': return move(-x1, -z0, y0), x1 - x0, lambda v: x1 - v
    if side == 'E': return move(-x1, -z1, y0) @ turn(z=90), z1 - z0, lambda v: z1 - v
    return move(-x0, -z0, y0) @ turn(z=-90), z1 - z0, lambda v: v - z0


def holes(room, side):
    """(x0, x1, z0, z1, is it a door) on the wall."""
    f, long, along = frame(room, side); r = ROOMS[room]; out = []
    axis, at_ = (0, r['to'][2] if side == 'N' else r['from'][2]) if side in 'NS' else (2, r['to'][0] if side == 'E' else r['from'][0])
    for d in DOORS.values():
        lo, hi = d['from'][2 - axis], d['to'][2 - axis]
        if not (lo < at_ < hi) or d['to'][axis] < r['from'][axis] or d['from'][axis] > r['to'][axis]: continue
        if not r['from'][1] - 0.1 <= d['from'][1] < r['to'][1]: continue
        a, b = sorted((along(d['from'][axis]), along(d['to'][axis]))); out.append((a, b, d['from'][1] - r['from'][1], d['to'][1] - r['from'][1], True))
    for n, s, mid, wide, lo, hi in WINDOWS:
        if (n, s) == (room, side): out.append((along(mid) - wide / 2, along(mid) + wide / 2, lo, hi, False))
    return out


def wall(m, room, side):
    f, long, _ = frame(room, side); paper, tint, below, trim, _ = STYLE[room]; tall = ROOMS[room]['to'][1] - ROOMS[room]['from'][1]
    keep, m.place = m.place, f; gaps = holes(room, side); doors = [g for g in gaps if g[4]]
    ground = room != 'Stairs'  # the stairwell has its boards along the landing only
    xs = sorted({0, long} | {h[0] for h in gaps} | {h[1] for h in gaps}); cut = 2.0
    for a, b in zip(xs, xs[1:]):
        here = sorted((h[2], h[3]) for h in gaps if h[0] < (a + b) / 2 < h[1]); z = RAIL if ground else 0.0
        if here and here[0][0] < 0.05: z = 0.0
        for lo, hi in here + [(tall, tall)]:
            if lo > z + 0.001:
                nx, nz = max(1, round((b - a) / cut)), max(1, round((lo - z) / cut))
                for i in range(nx):
                    for j in range(nz):
                        u0, u1, v0, v1 = a + (b - a) * i / nx, a + (b - a) * (i + 1) / nx, z + (lo - z) * j / nz, z + (lo - z) * (j + 1) / nz
                        m.quad([(u0, 0, v0), (u1, 0, v0), (u1, 0, v1), (u0, 0, v1)], paper, tint)
            z = max(z, hi)
    solid = []; x = 0
    for a, b, *_ in sorted(doors) + [(long, long)]:
        if a > x + 0.02: solid.append((x, a))
        x = b
    for a, b in solid if ground else ():
        if room == 'Kitchen':  # tiles
            n = max(1, round((b - a) / 0.42)); w = (b - a) / n; m.quad([(a, -0.001, 0), (b, -0.001, 0), (b, -0.001, RAIL), (a, -0.001, RAIL)], 'Paint', '#8f9a94')
            for i in range(n):
                for j in range(2): m.box((a + (i + 0.5) * w, -0.006, (j + 0.5) * RAIL / 2), (w - 0.012, 0.016, RAIL / 2 - 0.012), below[0], shade(below[1], 0.94 + 0.03 * ((i * 5 + j * 3) % 3)), bevel=0.005, seg=1)
        elif below[0] == 'Paint':
            m.quad([(a, 0, 0), (b, 0, 0), (b, 0, RAIL), (a, 0, RAIL)], *below); n = max(1, round((b - a) / 0.9)); w = (b - a) / n
            for i in range(n): m.box((a + (i + 0.5) * w, -0.008, 0.53), (w - 0.16, 0.018, 0.58), below[0], shade(below[1], 0.95), bevel=0.008, seg=1)
        else:
            n = max(1, round((b - a) / 0.24)); w = (b - a) / n
            for i in range(n): m.box((a + (i + 0.5) * w, -0.004, RAIL / 2), (w - 0.004, 0.024, RAIL), below[0], shade(below[1], 0.9 + 0.05 * ((i * 7 + int(a * 3)) % 5)), bevel=0.005, seg=1)
        m.box(((a + b) / 2, -0.022, 0.075), (b - a, 0.044, 0.15), 'Paint' if below[0] != 'Panel' else 'Panel', trim, bevel=0.01, seg=1); m.box(((a + b) / 2, -0.024, RAIL), (b - a, 0.056, 0.06), 'Paint' if below[0] != 'Panel' else 'Panel', trim, bevel=0.012)
    m.box((long / 2, -0.05, tall - 0.06), (long, 0.10, 0.12), 'Paint', shade(STYLE[room][4], 1.05), bevel=0.035, seg=3)
    for a, b, lo, hi, door in gaps:
        if door:
            for x in (a - 0.07, b + 0.07): m.box((x, -0.022, (lo + hi) / 2 + 0.07), (0.14, 0.056, hi - lo + 0.14), 'Paint' if below[0] != 'Panel' else 'Panel', trim, bevel=0.014)
            m.box(((a + b) / 2, -0.026, hi + 0.09), (b - a + 0.36, 0.066, 0.18), 'Paint' if below[0] != 'Panel' else 'Panel', trim, bevel=0.016)
        else: window(m, room, a, b, lo, hi)
    m.place = keep


CURTAINS = {'Bedroom': '#d9543c', 'Hall': '#2f6f6a', 'Stairs': '#8a3a4a', 'Kitchen': '#e0a93a', 'Living': '#b5533a'}


def window(m, room, a, b, lo, hi):
    white = '#f0e9d6'; mid, w, h = (a + b) / 2, b - a, hi - lo
    for x in (a, b): m.box((x, 0.05, (lo + hi) / 2), (0.07, 0.16, h + 0.07), 'Paint', white, bevel=0.01, seg=1)
    for z in (lo, hi): m.box((mid, 0.05, z), (w + 0.07, 0.16, 0.07), 'Paint', white, bevel=0.01, seg=1)
    for i in range(1, 3): m.box((a + w * i / 3, 0.07, (lo + hi) / 2), (0.04, 0.05, h), 'Paint', white, bevel=0.006, seg=1)
    k = max(2, round(h / 1.0))
    for i in range(1, k): m.box((mid, 0.07, lo + h * i / k), (w, 0.05, 0.04), 'Paint', white, bevel=0.006, seg=1)
    m.box((mid, -0.06, lo - 0.05), (w + 0.3, 0.22, 0.05), 'Paint', white, bevel=0.012)
    for x in (a - 0.045, b + 0.045): m.box((x, -0.012, (lo + hi) / 2), (0.09, 0.03, h + 0.1), 'Paint', white, bevel=0.008, seg=1)
    m.box((mid, -0.014, hi + 0.05), (w + 0.18, 0.034, 0.1), 'Paint', white, bevel=0.008, seg=1)
    m.quad([(a - 0.6, 0.42, lo - 0.4), (b + 0.6, 0.42, lo - 0.4), (b + 0.6, 0.42, hi + 0.4), (a - 0.6, 0.42, hi + 0.4)], 'Sky', (1, 1, 1), uv=(0, 0, 1, 1), part='Sky')
    # Curtains to both sides, held back.
    top = hi + 0.28; col = CURTAINS[room]
    m.tube([(a - 0.42, -0.10, top), (b + 0.42, -0.10, top)], 0.016, 'Steel', BRASS, seg=10); [m.ball((x, -0.10, top), 0.034, 'Steel', BRASS, seg=12) for x in (a - 0.43, b + 0.43)]
    for s in (-1, 1):
        out = a - 0.36 if s < 0 else b + 0.36; n, rows = 26, 9; bm = bmesh.new(); g = []; low = max(0.35, lo - 0.55)
        for j in range(rows + 1):
            t = j / rows; pinch = 1 - 0.6 * math.exp(-((t - 0.66) / 0.17) ** 2); row = []
            for i in range(n + 1): u = i / n; x = out - s * 0.62 * u * pinch; row.append(bm.verts.new((x, -0.10 - 0.034 * math.sin(u * 26 + s) * (0.6 + 0.4 * t), top + (low - top) * t)))
            g.append(row)
        for p, q in zip(g, g[1:]):
            for i in range(n): bm.faces.new((p[i], q[i], q[i + 1], p[i + 1]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        two = bm.copy(); bmesh.ops.reverse_faces(two, faces=two.faces); m.add(bm, 'Cloth', col, smooth=80); m.add(two, 'Cloth', col, smooth=80)
        m.ring((out - s * 0.12, -0.10, top + (low - top) * 0.66), 0.13, 0.014, 'Cloth', '#e0b85a', seg=20, sides=6)


def ceiling(m, room):
    r = ROOMS[room]; (x0, _, z0), (x1, y, z1) = r['from'], r['to']; c = STYLE[room][4]; nx, nz = round((x1 - x0) / 3), round((z1 - z0) / 3)
    for i in range(nx):
        for j in range(nz):
            a, b, p, q = x0 + (x1 - x0) * i / nx, x0 + (x1 - x0) * (i + 1) / nx, z0 + (z1 - z0) * j / nz, z0 + (z1 - z0) * (j + 1) / nz
            m.quad([tuple(spot(a, p, y)), tuple(spot(a, q, y)), tuple(spot(b, q, y)), tuple(spot(b, p, y))], 'Plaster', c)
    if room in ('Living', 'Kitchen'):  # beams
        along = x1 - x0 > z1 - z0; n = round((x1 - x0 if along else z1 - z0) / 2.6)
        for i in range(1, n):
            if along: x = x0 + (x1 - x0) * i / n; m.box(tuple(spot(x, (z0 + z1) / 2, y - 0.09)), (0.2, z1 - z0, 0.2), 'Panel', '#54301c', bevel=0.02)
            else: z = z0 + (z1 - z0) * i / n; m.box(tuple(spot((x0 + x1) / 2, z, y - 0.09)), (x1 - x0, 0.2, 0.2), 'Panel', '#54301c', bevel=0.02)
    if room == 'Bedroom':  # stars that glow in the dark
        r_ = random.Random(2)
        for _ in range(46):
            s = r_.uniform(0.05, 0.11); a = r_.uniform(0, 72); p = [(math.cos(math.radians(a + k * 36)) * s * (1 if k % 2 == 0 else 0.42), math.sin(math.radians(a + k * 36)) * s * (1 if k % 2 == 0 else 0.42)) for k in range(10)]
            m.slab(p, 0.008, 'Glow', '#8fd6a0', move(*spot(r_.uniform(x0 + 0.5, x1 - 0.5), r_.uniform(z0 + 0.5, z1 - 0.5), y - 0.009)), alpha=0.5)


def lining(m, d):
    """The inside of a doorway."""
    (x0, y0, z0), (x1, y1, z1) = d['from'], d['to']; name = d['name']; along = x1 - x0 > z1 - z0
    mat, col = ('Panel', '#6b4326') if name != 'Door1' else ('Paint', '#efe7d2')
    def bx(a0, a1, b0, b1, c0, c1): m.box(tuple(spot((a0 + a1) / 2, (c0 + c1) / 2, (b0 + b1) / 2)), (a1 - a0, c1 - c0, b1 - b0), mat, col, bevel=0.006, seg=1)
    if along: bx(x0 - 0.03, x0 + 0.012, y0, y1, z0 + 0.1, z1 - 0.1); bx(x1 - 0.012, x1 + 0.03, y0, y1, z0 + 0.1, z1 - 0.1); bx(x0, x1, y1 - 0.012, y1 + 0.03, z0 + 0.1, z1 - 0.1)
    else: bx(x0 + 0.1, x1 - 0.1, y0, y1, z0 - 0.03, z0 + 0.012); bx(x0 + 0.1, x1 - 0.1, y0, y1, z1 - 0.012, z1 + 0.03); bx(x0 + 0.1, x1 - 0.1, y1 - 0.012, y1 + 0.03, z0, z1)


def staircase(m):
    """The flight that the lava comes down, its banisters, and the landing's edge."""
    s = PLAN['stairs']; z0, z1, L, R = s['from'], s['to'], s['left'], s['right']; n = 26; (sx0, _, _), (sx1, _, _) = ROOMS['Stairs']['from'], ROOMS['Stairs']['to']
    slope = lambda z: U * (z - z1) / (z0 - z1)
    for x in (L, R):
        k = 1 if x == R else -1
        # A closed side under the steps, with a board along the top.
        for i in range(n):
            a, b = z0 + (z1 - z0) * i / n, z0 + (z1 - z0) * (i + 1) / n; q = [spot(x + k * 0.03, a, 0), spot(x + k * 0.03, b, 0), spot(x + k * 0.03, b, slope(b)), spot(x + k * 0.03, a, slope(a))]
            m.quad([tuple(p) for p in (q if k < 0 else q[::-1])], 'Panel', shade('#7a4a2c', 0.9 + 0.05 * (i * 3 % 4)))
        a, b = spot(x, z0 + 0.1, slope(z0) + 0.12), spot(x, z1 - 0.05, 0.10); d = b - a; m.box(tuple((a + b) / 2), (0.12, d.length, 0.36), 'Panel', '#54301c', rot=(math.degrees(math.atan2(d.z, d.y)), 0, 0), bevel=0.014)
        rail = next(r for r in PLAN['rails'] if abs(r['a'][0] - x) < 0.01); p, q = (spot(v[0], v[2], v[1] - 0.045) for v in (rail['a'], rail['b']))
        m.tube([tuple(p + (p - q).normalized() * 0.25), tuple(p), tuple(q), tuple(q + (q - p).normalized() * 0.12)], 0.052, 'Gloss', '#6a3a1e', seg=14, flat=0.85)
        for i in range(27):
            t = (i + 0.5) / 27; c = p.lerp(q, t); lo = max(0.0, slope(-c.y)) if -c.y < z0 else U; mid = c.z - lo
            m.lathe([(0.017, 0), (0.017, mid * 0.12), (0.030, mid * 0.17), (0.014, mid * 0.24), (0.028, mid * 0.5), (0.014, mid * 0.8), (0.022, mid * 0.88), (0.017, mid)], 'Paint', '#f0e9d6', c=(c.x, c.y, lo), seg=10, caps=False)
        for v, foot in ((q, 0.0), (p + (p - q).normalized() * 0.28, U)):
            m.box((v.x, v.y - 0.0, foot + 0.55), (0.17, 0.17, 1.1), 'Panel', '#6b4326', bevel=0.018); m.box((v.x, v.y, foot + 1.12), (0.22, 0.22, 0.05), 'Panel', '#54301c', bevel=0.014); m.ball((v.x, v.y, foot + 1.24), 0.105, 'Gloss', '#6a3a1e', seg=20)
    # Under the landing.
    for a, b in ((sx0, L), (L, R), (R, sx1)): m.quad([tuple(spot(b, z0 + 0.02, 0)), tuple(spot(a, z0 + 0.02, 0)), tuple(spot(a, z0 + 0.02, U)), tuple(spot(b, z0 + 0.02, U))][::-1], 'Stone', '#6a5a50')


def sconce(m, room, side, v):
    f, _, along = frame(room, side); keep, m.place = m.place, f @ move(along(v), 0, HIGH[room])
    m.lathe([(0.085, 0), (0.09, 0.014), (0.07, 0.03), (0.02, 0.04)], 'Steel', BRASS, rot=(90, 0, 0), seg=22); m.tube([(0, -0.02, -0.02), (0, -0.13, -0.05), (0, -0.17, 0.02)], 0.013, 'Steel', BRASS, seg=8, smooth_path=4)
    m.lathe([(0.03, 0.02), (0.055, 0.04), (0.10, 0.17), (0.125, 0.25)], 'Shade', '#f2d9a0', c=(0, -0.17, 0), seg=24, caps=False); m.lathe([(0.118, 0.25), (0.094, 0.17), (0.05, 0.05), (0.0, 0.04)], 'Shade', '#f2d9a0', c=(0, -0.17, 0), seg=24, caps=False)
    m.ball((0, -0.17, 0.12), (0.035, 0.035, 0.05), 'Glow', '#ffdca0', seg=12, alpha=0.0); m.place = keep


HIGH = {'Bedroom': 2.55, 'Hall': 2.45, 'Stairs': 7.2, 'Kitchen': 2.6, 'Living': 2.6}


def framed(m, room, side, v, y, name, w, h, col='#3a2417', tilt=0.0):
    f, _, along = frame(room, side); keep, m.place = m.place, f @ at((along(v), 0, y), (0, tilt, 0))
    m.box((0, -0.018, 0), (w + 0.14, 0.036, h + 0.14), 'Panel', col, bevel=0.012); m.box((0, -0.034, 0), (w + 0.05, 0.01, h + 0.05), 'Paint', '#f2ecdc', bevel=0.003); picture(m, name, (0, -0.0405, 0), w, h); m.place = keep


def letters(m, words, c, size, tones, rot=(90, 0, 0), alpha=0.0):
    """Big ones that shine, each in a colour of its own, bobbing up and down a little."""
    x = -size * 0.42 * (len(words) - 1)
    for i, ch in enumerate(words):
        if ch != ' ': m.text(ch, (c[0] + x, c[1], c[2] + 0.05 * math.sin(i * 1.9)), size, 'Glow', tones[i % len(tones)], deep=0.02, rot=(rot[0], rot[1] + 5 * math.sin(i * 2.3), rot[2]), alpha=alpha)
        x += size * 0.84


def on_walls(m):
    for room, side, v in SCONCES: m.part = room; sconce(m, room, side, v)
    # Up in the bedroom: posters. In the hall and by the couch: things in frames.
    m.part = 'Bedroom'
    for side, v, y, n, w in (('W', 2.0, 2.0, 'PosterApex', 0.95), ('W', 16.5, 2.4, 'PosterZombies', 0.95), ('E', 3.0, 2.3, 'PosterSunrise', 0.95), ('E', 9.6, 2.3, 'PosterAces', 0.9), ('E', 19.6, 2.45, 'PosterDeadAir', 0.9), ('S', -2.4, 2.1, 'PosterTightrope', 0.95), ('S', 3.0, 2.2, 'PosterBroadside', 0.95)):
        f, _, along = frame('Bedroom', side); keep, m.place = m.place, f @ at((along(v), -0.006, y), (0, (v * 7 % 5) - 2, 0)); picture(m, n, (0, 0, 0), w, w * 1.5)
        for sx, sy in ((-1, 1), (1, 1), (-1, -1), (1, -1)): m.box((sx * (w / 2 - 0.02), -0.002, sy * (w * 0.75 - 0.02)), (0.09, 0.001, 0.035), 'Plastic', '#e9e2c0', rot=(0, 45 * sx * sy, 0))
        m.place = keep
    m.part = 'Hall'
    for v, y, n, w, h, c in ((3.9, 2.35, 'Mag0', 0.75, 1.0, '#3a2417'), (7.3, 2.4, 'Mag1', 0.8, 1.06, '#7a4a28'), (8.6, 2.1, 'Calendar', 0.5, 0.67, '#26262a'), (-3.8, 2.6, 'Mag3', 0.6, 0.8, '#3a2417')): framed(m, 'Hall', 'N', v, y, n, w, h, c)
    for v, y, n in ((3.4, 2.3, 'PosterMasquerade'), (11.0, 2.35, 'Mag2'), (5.9, 2.4, 'PosterApex')): framed(m, 'Hall', 'S', v, y, n, 0.8, 1.2 if n[0] == 'P' else 1.07)
    m.part = 'Stairs'
    for v, y, n in ((23.0, 6.9, 'Mag1'), (17.2, 4.0, 'PosterSunrise'), (22.6, 2.4, 'Mag3')): framed(m, 'Stairs', 'W', v, y, n, 0.95, 1.42 if n[0] == 'P' else 1.26)
    m.part = 'Kitchen'
    f, _, along = frame('Kitchen', 'W'); keep, m.place = m.place, f @ move(along(8.0), 0, 2.55); m.box((0, -0.03, 0.12), (2.6, 0.03, 0.06), 'Panel', '#54301c', bevel=0.01)
    for i, k in enumerate((1.15, 0.9, 0.72, 0.95)): m.merge(stored('Pan'), at((-0.95 + 0.64 * i, -0.02, -0.18), (90, 0, 0), k), part='Kitchen')
    m.place = keep
    for v, y, n, w in ((12.6, 2.3, 'Mag1', 0.8), (1.6, 2.4, 'Mag3', 0.7)): framed(m, 'Kitchen', 'W', v, y, n, w, w * 1.333, '#4a7f78')
    framed(m, 'Kitchen', 'E', 6.4, 2.5, 'Calendar', 0.7, 0.93, '#4a7f78')
    m.part = 'Living'
    for side, v, y, n, w, c in (('S', 1.2, 2.75, 'PosterAces', 0.95, '#3a2417'), ('S', -1.2, 2.5, 'Mag0', 0.8, '#7a4a28'), ('S', -12.6, 2.4, 'Mag2', 0.9, '#3a2417'), ('S', 10.2, 2.4, 'Mag1', 0.8, '#3a2417'), ('N', 3.6, 2.5, 'PosterMasquerade', 1.0, '#7a4a28'), ('N', 8.3, 3.0, 'Mag3', 0.9, '#3a2417'), ('N', -13.6, 2.4, 'PosterZombies', 0.9, '#3a2417'), ('W', -4.0, 3.6, 'Mag0', 0.0, '')):
        if w: framed(m, 'Living', side, v, y, n, w, w * (1.5 if n[0] == 'P' else 1.333), c)
    # Over the couch: where it all ends.
    f, _, along = frame('Living', 'W'); keep, m.place = m.place, f @ move(along(-0.6), -0.05, 2.75); letters(m, 'SAFE', (0, 0, 0), 0.95, ['#5affa0', '#ffd24a', '#5ad0ff', '#ff7ac0'])
    pts = [(-2.3 + 4.6 * i / 30, -0.02, 0.85 - 0.34 * (1 - (i / 15 - 1) ** 2)) for i in range(31)]; m.tube(pts, 0.006, 'Plastic', INK, seg=5)
    for i in range(2, 30, 3): m.lathe([(0.0, -0.10), (0.022, -0.085), (0.03, -0.05), (0.014, -0.01), (0.014, 0.0)], 'Glow', ['#ffd24a', '#ff6a4a', '#5ad0ff', '#7aff9a'][i % 4], c=pts[i], seg=10, alpha=0.0)
    m.place = keep


def furniture(m):
    # Which room something is in.
    def where(x, y, z): return next((n for n, r in ROOMS.items() if n not in DOORS and all(r['from'][i] - 0.5 <= (x, y + 0.5, z)[i] <= r['to'][i] + 0.5 for i in range(3))), 'Hall')
    special = {'Shelves': lambda: stored('SpaceShelf')}
    for t in PLAN['things']:
        if t['moves']: continue
        make = globals().get(t['name']) if t['name'] in ('Block1', 'Block2', 'Block3', 'Ottoman', 'Pouf2') else None
        model = (make or special.get(t['model']) or globals().get(t['model']) or (lambda: stored(t['model'])))()
        x, y, z = t['at']; room = where(x, y, z); w = standing(x, z, y, t['turn']) @ scale(t['size'])
        if t['model'] == 'Stove':  # the game turns the rings on and off
            for k in [k for k in model.bins if k[1] == 'Glow']: model.bins[('Burner' + t['name'][-1], 'Glow')] = model.bins.pop(k)
        for (part, mat), b in model.bins.items():
            one = Model('x'); one.bins = {(part, mat): b}; m.merge(one, w, part=part if part.startswith('Burner') else room)
    m.part = 'Bedroom'; m.merge(Track(), Matrix.Translation(spot(PLAN['track']['at'][0], PLAN['track']['at'][2], U)), part='Bedroom')
    for n in ('Sill1', 'Sill2', 'Sill3'):
        t = next(t for t in PLAN['things'] if t['name'] == n); m.merge(Mat(), standing(t['at'][0], t['at'][2], t['at'][1] + 0.12 * t['size'] + 0.004, t['turn'] + (180 if n == 'Sill3' else 0)), part=where(*t['at']))


def Everything():
    m = Model('House')
    for room in STYLE:
        m.part = room; ceiling(m, room); [wall(m, room, s) for s in 'NSEW']
    for d in DOORS.values(): m.part = {'Door1': 'Hall', 'Door2': 'Hall', 'Door3': 'Kitchen', 'Door4': 'Living'}[d['name']]; lining(m, d)
    m.part = 'Stairs'; staircase(m); on_walls(m); furniture(m)
    return m


def Lava():
    """What isn't furniture. The game's shader paints it: uv is metres across and along the way it runs, red how steeply it falls, green where there's carpet first."""
    m = Model('Lava')
    def sheet(rows, col):
        """rows: from up the stream down, each from left to right."""
        bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); g = []; v = 0.0
        for j, row in enumerate(rows):
            if j: v += (row[0] - rows[j - 1][0]).length
            u = 0.0; line = []
            for i, p in enumerate(row):
                if i: u += (p - row[i - 1]).length
                line.append((bm.verts.new(p), (u, v)))
            g.append(line)
        for a, b in zip(g, g[1:]):
            for i in range(len(a) - 1):
                q = [a[i], b[i], b[i + 1], a[i + 1]]; f = bm.faces.new([x for x, _ in q])
                for l, (_, uv) in zip(f.loops, q): l[lay].uv = uv
        bm.normal_update()
        if sum(f.normal.z * f.calc_area() for f in bm.faces) + sum(f.normal.y * f.calc_area() for f in bm.faces) * 0.01 < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        m.add(bm, 'Glow', col, smooth=80, uv='own', part='Lava')
    grid = lambda x0, x1, z0, z1, y, s=1.0: [[spot(x0 + (x1 - x0) * i / max(1, round((x1 - x0) / s)), z1 + (z0 - z1) * j / max(1, round((z1 - z0) / s)), y) for i in range(max(1, round((x1 - x0) / s)) + 1)] for j in range(max(1, round((z1 - z0) / s)) + 1)]
    S = PLAN['stairs']; b, h, k, l, s = (ROOMS[n] for n in ('Bedroom', 'Hall', 'Kitchen', 'Living', 'Stairs')); lip = S['from'] + 0.12
    sheet(grid(-5, 5, 0, 22.02, U), (0, 1, 0)); sheet(grid(-1.2, 1.2, 22.02, 22.3, U), (0, 0, 0)); sheet(grid(-5, 13, 22.3, 28.3, U), (0, 0, 0)); sheet(grid(13, 13.3, 24.2, 27.6, U), (0, 0, 0)); sheet(grid(13.3, 21, lip, 28.3, U), (0, 0, 0))
    sheet(grid(13.3, 21, 15, S['from'], 0), (0, 0, 0)); sheet(grid(14.3, 19.5, 14.7, 15, 0), (0, 0, 0)); sheet(grid(11.5, 22.3, -4, 14.7, 0), (0, 0, 0)); sheet(grid(11.2, 11.5, -2.3, 0.3, 0), (0, 0, 0)); sheet(grid(-15, 11.2, -6.5, 6, 0), (0, 0, 0))
    # Over the landing's edge on both sides, and down the steps.
    L, R = S['left'], S['right']
    for a, b_ in ((13.3, L - 0.05), (R + 0.05, 21)):
        fall = [(lip, U), (lip - 0.10, U - 0.012), (lip - 0.18, U - 0.07), (lip - 0.23, U - 0.20)] + [(lip - 0.25 - 0.10 * (i / 9), U - 0.20 - (U - 0.2) * i / 9) for i in range(1, 10)]
        sheet([[spot(a + (b_ - a) * i / 5, z, y) for i in range(6)] for z, y in fall], (1, 0, 0))
    n = 26; flow = [(lip, U)]
    for i in range(n):
        z, y = S['from'] + (S['to'] - S['from']) * i / n, U * (1 - i / n); w, d = (S['from'] - S['to']) / n, U / n
        flow += [(z - w * 0.05, y - d * 0.12), (z - w * 0.18, y - d * 0.75), (z - w * 0.55, y - d * 0.97)]
    flow.append((S['to'] - 0.05, 0.0)); sheet([[spot(L + 0.05 + (R - L - 0.1) * i / 5, z, y + 0.10 * min(1, y * 3)) for i in range(6)] for z, y in flow], (0.7, 0, 0))
    return m


def lights():
    """[(which set, kind, where, power, size, colour, towards)]"""
    out = []; warm = (1.0, 0.66, 0.36); moon = (0.38, 0.52, 1.0)
    for room, side, mid, wide, lo, hi in WINDOWS:
        f, _, along = frame(room, side); c = f @ Vector((along(mid), 0.16, (lo + hi) / 2)); to = f @ Vector((along(mid) + 0.6, -3.0, -0.5 if room != 'Stairs' else 1.0)); out.append(('room', 'AREA', c, 85 * wide * (hi - lo) / 5, (wide * 0.9, (hi - lo) * 0.9), moon, to))
    for room, side, v in SCONCES:
        f, _, along = frame(room, side); out.append(('room', 'POINT', f @ Vector((along(v), -0.24, HIGH[room] + 0.16)), 34, 0.09, warm, None))
    for g in PLAN['grips']:
        if g['name'] == 'Plane': continue
        x, y, z = g['anchor']; out.append(('room', 'POINT', spot(x, z, y - g['length'] - (0.12 if g['name'] != 'Chandelier' else -0.35)), 75 if g['name'] != 'Chandelier' else 120, 0.12 if g['name'] != 'Chandelier' else 0.45, warm, None))
    x, y, z = PLAN['fan']['at']; out.append(('room', 'POINT', spot(x, z, y - 0.3), 80, 0.12, warm, None))
    for t in PLAN['things']:
        if t['model'] == 'FloorLamp': out.append(('room', 'POINT', spot(t['at'][0], t['at'][2], t['at'][1] + 1.52), 40, 0.12, warm, None))
    # The glow of the letters over the couch, and a little of everything from everywhere, as if the ceilings were clouds.
    out.append(('room', 'AREA', spot(-14.7, -0.6, 2.75), 60, (3.4, 0.9), (0.62, 1.0, 0.82), spot(-10, -0.6, 0.6)))
    for name in STYLE:
        (x0, _, z0), (x1, y, z1) = ROOMS[name]['from'], ROOMS[name]['to']; out.append(('room', 'AREA', spot((x0 + x1) / 2, (z0 + z1) / 2, y - 0.3), 1.25 * (x1 - x0) * (z1 - z0), (x1 - x0 - 0.6, z1 - z0 - 0.6), (0.80, 0.84, 1.0), spot((x0 + x1) / 2, (z0 + z1) / 2, 0)))
    return out


if __name__ == '__main__':
    kit.clear(); t = Everything(); print(t.faces(), 'triangles'); count = {}
    for (p, mat), b in t.bins.items(): count[p] = count.get(p, 0) + sum(len(f) - 2 for f in b['f'])
    print(count)
