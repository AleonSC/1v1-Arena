"""Connect Four: the table against the near wall with its two stools (baked with the room), and the rack and its discs, which move."""
from base import *
from props import rounded, loft

STOOL, TOP, FOOT, STEP, ROUND, THICK = PLAN['four']  # Floor.cs: how high the stool and the table are, and how big everything on it is
COLUMNS, ROWS = 7, 6
BLUE, SUN, CHERRY = '#2156c9', '#f2b51d', '#d5302a'


def Stool(col):
    """A round wooden seat on four legs. The seat and a band round each foot are painted."""
    m = Model('Stool'); m.part = 'Four'; H = STOOL
    m.lathe([(0.0, H - 0.030), (0.128, H - 0.030), (0.140, H - 0.022), (0.142, H - 0.010), (0.134, H - 0.002), (0.10, H - 0.003), (0.0, H - 0.008)], 'Paint', col, seg=32, caps=False)
    for k in range(4):
        a = math.radians(45 + 90 * k); d = Vector((math.cos(a), math.sin(a), 0)); up, down = d * 0.088 + Vector((0, 0, H - 0.028)), d * 0.128
        on = lambda t: down + (up - down) * t
        m.tube([on(0.16), on(1.0)], [0.0125, 0.0155], 'Panel', PINE, seg=10, caps=False); m.tube([on(0), on(0.16)], [0.0105, 0.0127], 'Paint', col, seg=10)
    for k in range(4):  # rungs, two and two
        a, b = (math.radians(45 + 90 * (k + i)) for i in (0, 1)); t = 0.36 if k % 2 else 0.46; r = 0.128 - 0.040 * t; z = (H - 0.028) * t
        m.tube([(math.cos(a) * r, math.sin(a) * r, z), (math.cos(b) * r, math.sin(b) * r, z)], 0.0075, 'Panel', PINE, seg=8, caps=False)
    return m


def disc(m, c, col, rot=(0, 0, 0), size=1.0, alpha=None, seg=36):
    """Flat on the table, with a raised rim and a ring in the middle."""
    r, h = ROUND, THICK / 2
    half = [(0.0, h - 0.0022), (r * 0.40, h - 0.0022), (r * 0.44, h - 0.0008), (r * 0.52, h - 0.0008), (r * 0.56, h - 0.0022), (r * 0.76, h - 0.0022), (r * 0.80, h - 0.0002), (r * 0.94, h), (r, h - 0.0012)]
    m.lathe([(a, -b) for a, b in half] + half[::-1], 'Plastic', col, c=c, seg=seg, rot=rot, size=size, caps=False, alpha=alpha)


def Lid():
    """The box it came in, on its long side against the wall: the front looks along -y. It's hidden with that wall, or the rack would be behind it."""
    m = Model('Lid'); m.part = 'Near'; W, D, H = 0.40, 0.050, 0.27
    m.box((0, 0, H / 2), (W, D, H), 'Paint', '#1d3f9e', bevel=0.003); m.box((0, 0.0, H / 2), (W + 0.004, D * 0.55, H + 0.004), 'Paint', '#f2ecdc', bevel=0.002, seg=1)
    m.box((0, -D / 2 - 0.0006, H * 0.79), (W - 0.02, 0.002, 0.075), 'Paint', '#f6d23a', bevel=0.0006, seg=1)
    m.text('4 IN A ROW', (0, -D / 2 - 0.0022, H * 0.785), 0.066, 'Paint', '#c92a24', deep=0.0012, fine=5)
    # Nearly won: on a rack that reaches over the edge of the picture.
    want = ['.r..y..', '.yrryr.', 'ryyrryy']
    for r, row in enumerate(want):
        for k, c in enumerate(row):
            m.cyl(((k - 3) * 0.0525, -D / 2 - 0.0008, 0.135 - r * 0.0525), 0.0215, 0.003, 'Paint', {'.': '#122a6b', 'r': CHERRY, 'y': SUN}[c], rot=(90, 0, 0), seg=20)
    return m


def Table():
    """Square and low, for children, with the room's side along -y. The rack isn't here: see Rack."""
    m = Model('Table'); m.part = 'Four'; W, D = (2 * v for v in HALF)
    m.slab(rounded(W, D, 0.045, 7), 0.026, 'Panel', OAK, m=move(0, 0, TOP - 0.026), bevel=0.006)
    for x, y, w, d in ((0, -D / 2 + 0.052, W - 0.15, 0.018), (0, D / 2 - 0.052, W - 0.15, 0.018), (-W / 2 + 0.052, 0, 0.018, D - 0.15), (W / 2 - 0.052, 0, 0.018, D - 0.15)): m.box((x, y, TOP - 0.048), (w, d, 0.046), 'Panel', shade(OAK, 0.86), bevel=0.003, seg=1)
    for x in (-1, 1):
        for y in (-1, 1):
            a, b = x * (W / 2 - 0.052), y * (D / 2 - 0.052)
            m.lathe([(0.0125, 0), (0.0145, 0.004), (0.0205, TOP - 0.09)], 'Panel', shade(OAK, 0.92), c=(a, b, 0), seg=14); m.box((a, b, TOP - 0.058), (0.046, 0.046, 0.066), 'Panel', shade(OAK, 0.92), bevel=0.004, seg=1)
    m.merge(Lid(), move(0.0, D / 2 - 0.034, TOP) @ turn(x=-4))
    return m


HALF = (0.34, 0.28)  # FourTable's in Floor.cs


# ---------------------------------------------------------------- what moves

def grille(m, y, face, thick, hole, side):
    """One wall of the rack, with its holes. It stands across y at `y`, and face says which way its good side looks (-1 or 1)."""
    bm = bmesh.new(); N = 24; ways = [2 * math.pi * (i + 0.5) / N for i in range(N)]; half = STEP / 2
    verts = {}
    def v(x, d, z):
        k = (round(x, 5), round(d, 5), round(z, 5))
        if k not in verts: verts[k] = bm.verts.new((x, y + face * d, z))
        return verts[k]
    def quad(*q):
        if len(set(q)) == 4: bm.faces.new(q if face < 0 else q[::-1])
    def edge(a):  # where a ray from the middle of a hole leaves its square
        c, s = math.cos(a), math.sin(a); k = half / max(abs(c), abs(s)); return c * k, s * k
    for i in range(COLUMNS):
        for j in range(ROWS):
            cx, cz = (i - (COLUMNS - 1) / 2) * STEP, FOOT + (j + 0.5) * STEP
            rings = [[(cx + edge(a)[0], thick, cz + edge(a)[1]) for a in ways]] + [[(cx + math.cos(a) * r, d, cz + math.sin(a) * r) for a in ways] for r, d in ((hole + 0.0016, thick), (hole + 0.0004, thick - 0.0005), (hole, thick - 0.0016), (hole, 0))] + [[(cx + edge(a)[0], 0, cz + edge(a)[1]) for a in ways]]
            for a, b in zip(rings, rings[1:]):
                for n in range(N):
                    k = (n + 1) % N; quad(v(*a[n]), v(*a[k]), v(*b[k]), v(*b[n]))
            for d, back in ((thick, False), (0, True)):  # the corners, which no ray hits
                for n in range(N):
                    p, q = edge(ways[n]), edge(ways[(n + 1) % N])
                    if abs(abs(p[0]) - abs(q[0])) > 1e-6 and abs(abs(p[1]) - abs(q[1])) > 1e-6:
                        c = (math.copysign(half, p[0] + q[0]), math.copysign(half, p[1] + q[1])); t = [v(cx + p[0], d, cz + p[1]), v(cx + c[0], d, cz + c[1]), v(cx + q[0], d, cz + q[1])]
                        bm.faces.new(t if (face < 0) != back else t[::-1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, 'Plastic', BLUE, smooth=50)
    # What's round the holes: the two ends and a rim along the top.
    W, z1 = COLUMNS * STEP / 2, FOOT + ROWS * STEP
    for s in (-1, 1): m.box((s * (W + side / 2), y + face * thick / 2, (FOOT + z1) / 2), (side, thick, z1 - FOOT), 'Plastic', BLUE)
    m.box((0, y + face * thick / 2, z1 + 0.002), (2 * (W + side), thick + 0.0012, 0.005), 'Plastic', shade(BLUE, 1.12), bevel=0.0015)
    m.box((0, y + face * (thick + 0.0004), FOOT - 0.003), (2 * (W + side), 0.004, 0.007), 'Plastic', shade(BLUE, 1.12), bevel=0.0015)


def Rack():
    """It stands with its columns from left to right, seen from -y, and its foot at z = 0. Turned across the table by the game."""
    gap, thick, side = THICK / 2 + 0.0016, 0.0034, 0.008; W = COLUMNS * STEP / 2; z1 = FOOT + ROWS * STEP; deep = 2 * (gap + thick)
    m = Model('Rack'); m.part = 'Rack'
    for s in (-1, 1):
        grille(m, s * gap, s, thick, ROUND - 0.0030, side)
        x = s * (W + side + 0.006)
        m.box((x, 0, (z1 + 0.012) / 2 + 0.004), (0.014, deep + 0.006, z1 + 0.004), 'Plastic', shade(BLUE, 1.05), bevel=0.003); m.box((x, 0, 0.0085), (0.022, 0.150, 0.017), 'Plastic', shade(BLUE, 1.05), bevel=0.005)
        for b in (-1, 1): m.slab([(0, 0), (0.052, 0), (0, 0.075)], 0.007, 'Plastic', BLUE, m=Matrix.Translation((x - 0.0035, b * deep / 2, 0.012)) @ Matrix(((0, 0, 1, 0), (b, 0, 0, 0), (0, 1, 0, 0), (0, 0, 0, 1))), bevel=0.001)
    for i in range(1, COLUMNS): m.box(((i - COLUMNS / 2) * STEP, 0, (FOOT + z1) / 2), (0.0016, 2 * gap, z1 - FOOT), 'Plastic', shade(BLUE, 0.8), smooth=1)
    # The bar the discs stand on. It's pulled out sideways to let them go.
    m.part = 'Bar'
    m.box((0, 0, FOOT - 0.0035), (2 * W + 0.010, 2 * gap - 0.001, 0.005), 'Plastic', SUN, bevel=0.0012, seg=1)
    for s in (-1, 1): m.box((s * (W + side + 0.024), 0, FOOT - 0.0035), (0.034, 0.012, 0.008), 'Plastic', SUN, bevel=0.0025); m.box((s * (W + side + 0.038), 0, FOOT - 0.0035), (0.010, 0.030, 0.016), 'Plastic', SUN, bevel=0.004)
    return m


def Four():
    """All that moves, for the game: the rack, its bar, and a disc to make 42 of."""
    m = Rack(); m.name = 'Four'; m.part = 'Disc'
    disc(m, (0, 0, 0), '#ffffff', alpha=1.0)
    return m
