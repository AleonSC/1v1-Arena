"""The racer: Model-Storage's wedge of a supercar (Racing Game/Supercar), rounded off and made ready for the strip. Its wheels turn by
themselves, and so does the parachute that stops it.

u of its texture coordinates says what a face is (SLOTS in base.py): the paint takes the player's colour, the lights come on.
"""
from base import *
from mathutils.bvhtree import BVHTree

STORED = 'Racing Game/Supercar (red)'
INK, DARK, GREY, WHITE, GOLD = '#0b0c0f', '#16181d', '#3a3d45', '#e9e6df', '#c79a45'
AXLES = {'front': (0.86, -1.38, 0.345, 0.26), 'rear': (0.90, 1.38, 0.38, 0.42)}  # across, along, radius, width. StripLook.cs has the same.


def Racer():
    m = Model('Racer'); m.part = 'Body'
    body, mats = loose(STORED)['Body']
    which = {n: i for i, n in enumerate(mats)}

    def pick(name, keep=lambda lo, hi: True):
        bm = single(body, which[name]); bm.verts.ensure_lookup_table(); seen, drop = set(), []
        for v in bm.verts:
            if v.index in seen: continue
            stack, piece = [v], []; seen.add(v.index)
            while stack:
                x = stack.pop(); piece.append(x)
                for y in (e.other_vert(x) for e in x.link_edges):
                    if y.index not in seen: seen.add(y.index); stack.append(y)
            if not piece[0].link_faces: continue
            lo = Vector([min(p.co[i] for p in piece) for i in range(3)]); hi = Vector([max(p.co[i] for p in piece) for i in range(3)])
            if not keep(lo, hi): drop += piece
        bmesh.ops.delete(bm, geom=drop, context='VERTS'); return bm

    shell = lambda lo, hi: hi.y - lo.y > 3
    with m.put('paint'):
        bm = pick('Paint', shell); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4)
        m.add_mesh(bevelled(as_mesh(bm), 0.028, 18, 3), 'Suit', '#ffffff', smooth=50, alpha=GLOSS)
        bm = pick('Paint', lambda lo, hi: not shell(lo, hi) and lo.z > 1.0); m.add_mesh(bevelled(as_mesh(bm), 0.008), 'Suit', '#ffffff', smooth=30, alpha=GLOSS)  # the wing
        for s in (-1, 1):  # mirrors, wheel arches
            m.box((s * 0.98, -0.62, 0.86), (0.19, 0.13, 0.10), 'Suit', '#ffffff', bevel=0.025, alpha=GLOSS); m.box((s * 0.87, -0.60, 0.80), (0.14, 0.05, 0.03), 'Suit', '#ffffff', alpha=GLOSS)
            for x, y, r, wide in AXLES.values():
                bm = bmesh.new(); rows = []
                for i in range(19):
                    a = math.radians(-8 + 196 * i / 18); rows.append([bm.verts.new((s * (x + dx), y + math.cos(a) * (r + dr), r + math.sin(a) * (r + dr))) for dx, dr in ((-0.12, 0.13), (wide * 0.38, 0.115), (wide * 0.5 + 0.02, 0.085), (wide * 0.5 + 0.022, 0.05), (wide * 0.3, 0.04))])
                for a, b in zip(rows, rows[1:]):
                    for i in range(4): bm.faces.new([a[i], b[i], b[i + 1], a[i + 1]] if s > 0 else [a[i + 1], b[i + 1], b[i], a[i]])
                m.add(bm, 'Suit', '#ffffff', None, 60, alpha=GLOSS)
    with m.put('glass'):
        bm = pick('Glass'); roof = BVHTree.FromBMesh(bm); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); m.add_mesh(bevelled(as_mesh(bm), 0.02, 18, 2), 'Suit', '#07080c', smooth=50, alpha=GLASS)
    # Black bits: the splitter, the sills, what holds up the wing, and what the store's car doesn't have.
    bm = pick('Trim'); m.add_mesh(bevelled(as_mesh(bm), 0.008), 'Suit', INK, smooth=30, alpha=SATIN)
    with m.put('plain'):
        m.box((0, 2.262, 0.575), (1.72, 0.03, 0.25), 'Suit', INK, bevel=0.012, alpha=SATIN)                 # the panel with the lights
        m.box((0, 2.20, 0.27), (1.62, 0.22, 0.15), 'Suit', INK, bevel=0.02, alpha=SATIN)                   # diffuser
        for x in (-0.6, -0.36, -0.12, 0.12, 0.36, 0.6): m.box((x, 2.30, 0.225), (0.018, 0.26, 0.15), 'Suit', DARK, alpha=SATIN)
        for i in range(7):  # louvres on the glass over the engine
            y = 0.80 + i * 0.155; z = [roof.ray_cast(Vector((0, y + d, 3)), Vector((0, 0, -1)))[0].z for d in (-0.05, 0.05)]
            half = next(x for x in np.arange(0.8, 0.1, -0.02) if (h := roof.ray_cast(Vector((x, y, 3)), Vector((0, 0, -1)))[0]) and h.z > sum(z) / 2 - 0.03)
            m.box((0, y, sum(z) / 2 + 0.035), (half * 2 - 0.02, 0.125, 0.016), 'Suit', INK, rot=(math.degrees(math.atan2(z[1] - z[0], 0.1)) + 14, 0, 0), bevel=0.005, alpha=SATIN)
        for s in (-1, 1):
            m.box((s * 0.985, 0.62, 0.55), (0.05, 0.46, 0.20), 'Suit', INK, rot=(0, 0, s * -4), bevel=0.02, alpha=SATIN)  # air for the engine
            for i in range(3): m.box((s * 1.005, 0.62, 0.50 + i * 0.05), (0.03, 0.44, 0.012), 'Suit', GREY, rot=(0, 0, s * -4), alpha=SATIN)
            m.lathe([(0.055, 0), (0.062, 0.02), (0.062, 0.17), (0.05, 0.17), (0.046, 0.05), (0.0, 0.05)], 'Suit', '#c9ccd4', (s * 0.20, 2.27, 0.40), seg=14, rot=(-90, 0, 0), alpha=CHROME)
            m.lathe([(0.055, 0), (0.062, 0.02), (0.062, 0.17), (0.05, 0.17), (0.046, 0.05), (0.0, 0.05)], 'Suit', '#c9ccd4', (s * 0.335, 2.27, 0.40), seg=14, rot=(-90, 0, 0), alpha=CHROME)
        m.box((0, 2.30, 0.575), (0.40, 0.012, 0.115), 'Suit', '#f1ede2', bevel=0.006, alpha=SATIN)  # the plate
        # The parachute, still in its pack.
        m.box((0, 2.33, 0.80), (0.30, 0.20, 0.17), 'Suit', '#23262d', bevel=0.035, alpha=CLOTH); m.box((0, 2.436, 0.80), (0.16, 0.008, 0.02), 'Suit', '#c0392b', alpha=CLOTH)
        for s in (-1, 1): m.tube([(s * 0.1, 2.20, 0.74), (s * 0.1, 2.36, 0.72)], 0.012, 'Suit', '#c9ccd4', seg=6, alpha=CHROME)
        m.box((0, -2.08, 0.35), (1.1, 0.05, 0.09), 'Suit', INK, bevel=0.01, alpha=SATIN)  # nose
    with m.put('tail'):
        for s in (-1, 1):
            for i in range(3): m.box((s * (0.33 + 0.185 * i + 0.085), 2.282, 0.585), (0.150, 0.02, 0.155), 'Suit', '#ff1a10', bevel=0.012, alpha=GLOSS)
        m.box((0, 2.02, 1.226), (0.5, 0.015, 0.012), 'Suit', '#ff1a10', alpha=GLOSS)
    with m.put('head'):
        for s in (-1, 1): m.box((s * 0.60, -2.10, 0.455), (0.36, 0.20, 0.05), 'Suit', '#fff3d6', rot=(-13, 0, 0), bevel=0.012, alpha=GLOSS)
    with m.put('neon'):
        for s in (-1, 1): m.box((s * 0.985, 0, 0.215), (0.03, 1.62, 0.022), 'Suit', '#ffffff', alpha=GLOSS)
    return m


def number(which):
    """Whose car it is, on the plate."""
    m = Model(f'Number{which}'); m.part = f'Number{which}'
    with m.put('plain'): m.text(('RED LN', 'BLU LN')[which], (0, 2.309, 0.572), 0.105, 'Suit', '#1b1d22', deep=0.002, rot=(90, 0, 180), alpha=SATIN)
    return m


def Wheel(which):
    """Round the x axis, its outside at +x. The other side's is the same one turned round."""
    x, y, r, wide = AXLES[which]
    m = Model(f'Wheel{which}'); m.part = 'Front' if which == 'front' else 'Rear'
    h, rim = wide / 2, 0.215 if which == 'front' else 0.225
    with m.put('tyre'):
        m.lathe([(rim - 0.01, -h * 0.9), (rim + 0.02, -h), (r - 0.035, -h), (r - 0.008, -h * 0.86), (r, -h * 0.6), (r, h * 0.6), (r - 0.008, h * 0.86), (r - 0.035, h), (rim + 0.02, h), (rim - 0.01, h * 0.9)], 'Suit', '#141416', seg=36, rot=(0, 90, 0), caps=False, alpha=RUBBER)
        for a, b, c in ((r - 0.075, r - 0.055, '#e8e2d2'),): m.lathe([(a, h + 0.001), (b, h + 0.0012)], 'Suit', c, seg=36, rot=(0, 90, 0), caps=False, alpha=SATIN)
    with m.put('rim'):
        m.lathe([(rim, -h * 0.9), (rim - 0.02, -h * 0.5), (rim - 0.02, h * 0.55), (rim - 0.006, h * 0.86), (rim, h * 0.95), (rim + 0.012, h * 0.9)], 'Suit', GOLD, seg=32, rot=(0, 90, 0), caps=False, alpha=ALLOY)
        m.lathe([(rim - 0.02, h * 0.1), (0.0, h * 0.08)], 'Suit', '#0c0c0e', seg=24, rot=(0, 90, 0), caps=False, alpha=SATIN)
        for i in range(5):
            a = i * 72; m.place = turn(a, 0, 0)
            m.tube([(h * 0.52, 0, 0.03), (h * 0.66, 0, rim * 0.6), (h * 0.60, 0, rim - 0.012)], [0.034, 0.026, 0.03], 'Suit', GOLD, seg=6, flat=0.55, alpha=ALLOY)
        m.place = Matrix.Identity(4)
        m.lathe([(0.055, h * 0.3), (0.055, h * 0.72), (0.035, h * 0.8), (0, h * 0.82)], 'Suit', '#d8d9dd', seg=16, rot=(0, 90, 0), alpha=CHROME)
    return m


def Chute():
    """Open, straight behind: the lines meet at the origin, and it grows along +y."""
    m = Model('Chute'); m.part = 'Chute'
    gores, far, wide = 12, 3.6, 1.35
    bm = bmesh.new(); rings = []
    prof = [(0.10, far + 0.80), (0.42, far + 0.74), (0.78, far + 0.58), (1.08, far + 0.33), (1.26, far + 0.06), (wide, far - 0.22)]
    for r, y in prof:
        row = []
        for i in range(gores * 4):
            a = i / (gores * 4) * 2 * math.pi; puff = 1 + 0.055 * abs(math.sin(i / 4 * math.pi)) * (r / wide)
            row.append(bm.verts.new((math.cos(a) * r * puff, y - (0.05 * (1 - abs(math.sin(i / 4 * math.pi))) if r == wide else 0), math.sin(a) * r * puff)))
        rings.append(row)
    tints = []
    for a, b in zip(rings, rings[1:]):
        for i in range(gores * 4):
            j = (i + 1) % (gores * 4); bm.faces.new((a[i], a[j], b[j], b[i])); tints.append('#ffffff')
    with m.put('cloth'): m.add(bm, 'Suit', '#ffffff', None, 70, alpha=CLOTH)
    b = m.bins[('Chute', 'Suit')]; i = 0
    for f in b['f']:  # every other gore white
        c = Vector(np.mean([b['v'][v] for v in f], 0)); g = int((math.atan2(c.z, c.x) / (2 * math.pi) % 1) * gores)
        for k in range(i, i + len(f)): b['uv'][k] = ((SLOTS['stripe'] if g % 2 else SLOTS['cloth']) + 0.5, 0.5)
        i += len(f)
    with m.put('plain'):
        for i in range(gores):
            a = i / gores * 2 * math.pi; m.tube([(0, 0, 0), (math.cos(a) * wide, far - 0.22, math.sin(a) * wide)], 0.007, 'Suit', '#d8d4c8', seg=3, caps=False, alpha=CLOTH)
    return m


def Tree():
    """The start lights: a pole between the lanes, a row of lamps for each. Every lamp is a mesh of its own: B, whose it is, and which."""
    m = Model('Tree'); m.part = 'Pole'
    m.lathe([(0.26, 0), (0.26, 0.10), (0.16, 0.16), (0.055, 0.18), (0.055, 3.02), (0, 3.05)], 'Suit', '#22252b', seg=14, alpha=STEEL)
    m.box((0, 0, 1.93), (0.30, 0.16, 2.02), 'Suit', '#15171c', bevel=0.03, alpha=SATIN); m.box((0, 0, 2.99), (0.92, 0.10, 0.20), 'Suit', '#c0392b', bevel=0.02, alpha=GLOSS)
    m.text('REDLINE', (0, 0.054, 2.985), 0.15, 'Suit', '#f4e7c5', deep=0.003, rot=(90, 0, 180), alpha=SATIN)
    rows = [(2.76, 0.038, '#ffe0a8'), (2.61, 0.038, '#ffe0a8'), (2.36, 0.10, '#ff9a14'), (2.06, 0.10, '#ff9a14'), (1.76, 0.10, '#ff9a14'), (1.44, 0.10, '#20ff52'), (1.12, 0.10, '#ff2010')]
    for side, s in enumerate((1, -1)):  # the left lane's lamps are on the left as its driver sees them
        for i, (h, r, c) in enumerate(rows):
            m.part = 'Pole'; x = s * 0.30
            m.lathe([(r + 0.012, -0.10), (r + 0.028, 0.0), (r + 0.028, 0.10), (r + 0.016, 0.10), (r + 0.012, 0.0)], 'Suit', '#101216', (x, 0, h), seg=16, rot=(-90, 0, 0), alpha=SATIN)  # with a hood
            m.box((x * 0.53, 0, h), (0.07, 0.05, 0.05), 'Suit', '#15171c', alpha=SATIN)
            m.part = f'B{side}{i}'
            m.lathe([(r + 0.012, 0), (r * 0.82, 0.03), (r * 0.45, 0.052), (0, 0.06)], 'Bulb', c, (x, 0, h), seg=16, rot=(-90, 0, 0), smooth=60, alpha=0.42)
    return m


def whole(team='#d92b22', who=0):
    """All of it put together, for a look at it here."""
    m = Model('Car')
    b = Racer(); m.join(b, Matrix.Identity(4))
    for w, (x, y, r, wide) in AXLES.items():
        for s in (-1, 1): m.join(Wheel(w), at((s * x, y, r), (0, 0, 0 if s > 0 else 180)))
    m.join(number(who), Matrix.Identity(4))
    for b in m.bins.values():
        for i, (u, v) in enumerate(b['uv']):
            if int(u) in (SLOTS['paint'], SLOTS['cloth']): b['c'][i] = (*rgb(team), b['c'][i][3])
    return m


if __name__ == '__main__':
    kit.clear()
    m = eval(sys.argv[1]) if len(sys.argv) > 1 else whole()
    _, made = m.objects()
    print(m.faces(), 'triangles')
    v = [float(x) for x in sys.argv[2].split(',')] if len(sys.argv) > 2 else (0.45, 1, 0.42)
    kit.picture(sys.argv[3] if len(sys.argv) > 3 else os.path.join(WORK, 'car.png'), made, (900, 600), v, 24, world=0.6)
