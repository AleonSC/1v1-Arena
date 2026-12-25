"""What isn't a ship: rocks, the island with its lighthouse, gulls, and the bits that fly about. Rocks have the sizes Sea.cs gives them."""
from base import *

STONE, WET, WEED, GRASS, LIME = '#8d857a', '#4a463f', '#3d4a2c', '#66793a', '#c9c6bb'


def crag(m, radius, high, seed, turns=5, cone=0.5, seg=64, rows=30, flat=0.0, lean=0.0, tall_top=True):
    """A rock as Sea.cs sees it: `radius` wide in the water, half that at the top. It goes on down out of sight."""
    from mathutils import noise as mn
    off = Vector((seed * 7.1, seed * 3.7, seed * 1.3))
    bm = bmesh.new()
    lo = -3.5
    grid = []

    def out_at(a, z):
        t = min(1.0, max(0.0, z / high))
        r = radius * (1 - cone * t) if z > 0 else radius * (1 + 0.05 * -z)
        d = Vector((math.cos(a), math.sin(a), 0))
        p = d * r + Vector((0, 0, z))
        big = mn.noise(p * (1.6 / radius) + off) * 0.20
        # Upright cracks and level ledges.
        crack = abs(mn.noise(Vector((d.x * turns * 0.7, d.y * turns * 0.7, z * 0.08)) + off)) * 0.34 - 0.1
        ledge = (z * 0.9 + mn.noise(p * 0.35 + off) * 1.6) % 1.0
        ledge = (ledge ** 3) * 0.055
        fine = mn.noise(p * 1.1 + off) * 0.045 + mn.noise(p * 2.7 + off) * 0.02
        k = 1 + big - crack - ledge + fine
        return d * (r * max(0.45, min(1.12, k))) + Vector((lean * max(z, 0), 0, z))
    for j in range(rows + 1):
        z = lo + (high * 0.93 - lo) * (j / rows) ** 0.92
        grid.append([bm.verts.new(out_at(i * 2 * math.pi / seg, z)) for i in range(seg)])
    # The top: rings closing in, humped.
    last = grid[-1]
    for k in (0.82, 0.62, 0.42, 0.22):
        ring = []
        for i, v in enumerate(last):
            p = Vector((v.co.x - lean * high, v.co.y, 0)) * k
            hump = high * 0.93 + (1 - k ** 2) * high * 0.07 * (0.2 if flat else 1.0) + mn.noise(p * 0.8 + off) * (0.12 if flat else 0.45) + (0 if flat else mn.noise(p * 0.35 + off) * high * 0.09)
            ring.append(bm.verts.new((p.x + lean * high, p.y, hump)))
        grid.append(ring)
    for a, b in zip(grid, grid[1:]):
        for i in range(seg): bm.faces.new((a[i], a[(i + 1) % seg], b[(i + 1) % seg], b[i]))
    mid = bm.verts.new(sum((v.co for v in grid[-1]), Vector()) / seg + Vector((0, 0, 0.05)))
    for i in range(seg): bm.faces.new((grid[-1][i], grid[-1][(i + 1) % seg], mid))
    bmesh.ops.triangulate(bm, faces=bm.faces)
    bm.normal_update()
    tints = []
    for f in bm.faces:
        c, n = f.calc_center_median(), f.normal
        v = mn.noise(c * 0.5 + off) * 0.5 + mn.noise(c * 2.2 + off) * 0.35
        col = Vector(rgb(STONE)) * (1 + v * 0.35)
        band = math.sin(c.z * 2.1 + mn.noise(c * 0.3 + off) * 2.5) * 0.06
        col *= 1 + band
        if n.z > 0.55 and c.z > high * 0.5: col = col.lerp(Vector(rgb(GRASS)) * (1 + v * 0.4), min(1, (n.z - 0.55) * 4) * (1.0 if flat else 0.75))
        elif n.z > 0.35 and c.z > high * 0.35 and v > 0.05: col = col.lerp(Vector(rgb(LIME)), 0.5)
        wet = 1 - min(1, max(0, (c.z - 0.5 - v * 0.8) / 1.1))
        col = col.lerp(Vector(rgb(WET)), wet * 0.85)
        weed = max(0, 1 - abs(c.z - 0.2 - v * 0.6) / 0.75)
        col = col.lerp(Vector(rgb(WEED)), weed * 0.7)
        tints.append((tuple(min(1, max(0, x)) for x in col), 0.0))
    m.add(bm, 'Rock', STONE, None, 38, tints=tints, part='Rock')


def Rock1():
    m = Model('Rock1', 41)
    crag(m, 5.0, 11.0, 3, turns=4, lean=0.02)
    return m


def Rock2():
    m = Model('Rock2', 42)
    crag(m, 6.0, 9.0, 8, turns=5, cone=0.5)
    return m


def Island():
    """Its middle is the rock's; the lighthouse stands 1.5 m behind that in Unity's z (here: -y)."""
    m = Model('Island', 43)
    high = 10.0
    crag(m, 12.0, high, 5, turns=6, seg=110, rows=34, flat=1.0)
    top = high * 0.93
    m.part = 'House'
    tower = Vector((0, -1.5, top - 0.3))
    # The tower: whitewashed, with dark bands, so that it takes nobody's side.
    prof = [(1.75, 0), (1.72, 0.35), (1.5, 0.4)] + [(1.5 - 0.5 * t, 0.4 + 7.6 * t) for t in np.linspace(0.05, 1, 12)]
    m.lathe(prof, 'Plaster', '#ddd8cb', tower, seg=28, paint=lambda p: '#3c4148' if 2.6 < p.z - tower.z < 3.9 or 5.6 < p.z - tower.z < 6.8 else '#e2ddd0' if p.z - tower.z > 0.4 else '#8d857a')
    m.lathe([(1.0, 0), (1.42, 0.14), (1.42, 0.26), (0.3, 0.27)], 'Plaster', '#4a4e55', tower + Vector((0, 0, 8.0)), seg=28)
    for i in range(14):
        a = i * 2 * math.pi / 14
        m.beam(tower + Vector((1.34 * math.cos(a), 1.34 * math.sin(a), 8.25)), tower + Vector((1.34 * math.cos(a), 1.34 * math.sin(a), 8.95)), 0.035, 0.035, IRON, mat='Iron', bevel=0)
    for z in (8.6, 8.95): m.ring(tower + Vector((0, 0, z)), 1.34, 0.025, 'Iron', IRON, seg=28, sides=5)
    m.lathe([(0.8, 8.27), (0.8, 8.6), (0.74, 8.62)], 'Plaster', '#ddd8cb', tower, seg=16)
    for i in range(8):
        a = i * math.pi / 4
        m.beam(tower + Vector((0.76 * math.cos(a), 0.76 * math.sin(a), 8.6)), tower + Vector((0.76 * math.cos(a), 0.76 * math.sin(a), 9.8)), 0.06, 0.06, IRON, mat='Iron', bevel=0)
    m.lathe([(0.2, 8.62), (0.34, 8.8), (0.38, 9.15), (0.34, 9.5), (0.2, 9.68)], 'Lamp', '#fff0c0', tower, seg=16)
    m.lathe([(0.98, 9.78), (0.95, 9.85), (0.55, 10.3), (0.12, 10.62), (0.12, 10.75), (0, 10.8)], 'Paint', '#3f6b5c', tower, seg=20)
    m.ball(tower + Vector((0, 0, 10.9)), 0.14, 'Brass', BRASS, seg=12)
    m.box(tower + Vector((0, -1.52, 1.1)), (0.8, 0.2, 1.7), 'Oak', '#4c5a46', 0.03)
    for z, a in ((3.2, -90), (5.0, 20), (6.4, 200)):
        d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0)); r = 1.5 - 0.5 * (z - 0.4) / 7.6
        m.box(tower + d * r + Vector((0, 0, z)), (0.12, 0.42, 0.62), 'Paint', '#20262c', 0.02, rot=(0, 0, a))
    # The keeper's house, with a light on.
    c = Vector((2.9, 0.9, top - 0.25))
    w, d, h = 2.6, 1.9, 1.5
    m.box(c + Vector((0, 0, h / 2)), (w, d, h), 'Plaster', '#d9d2c2', 0.02)
    for s in (-1, 1):
        a0, a1 = c + Vector((-w / 2 - 0.15, s * (d / 2 + 0.2), h - 0.1)), c + Vector((w / 2 + 0.15, s * (d / 2 + 0.2), h - 0.1))
        r0, r1 = c + Vector((-w / 2 - 0.15, 0, h + 0.85)), c + Vector((w / 2 + 0.15, 0, h + 0.85))
        q = [a0, a1, r1, r0] if s < 0 else [a1, a0, r0, r1]
        bm = bmesh.new(); f = bm.faces.new([bm.verts.new(p) for p in q]); bm.normal_update()
        bmesh.ops.solidify(bm, geom=[f], thickness=0.09)
        m.add(bm, 'Oak', '#4d4a48', None, 20)
    for s in (-1, 1): m.slab([(-d / 2, 0), (d / 2, 0), (0, 0.8)], 0.06, 'Plaster', '#d9d2c2', at(c + Vector((s * (w / 2 - 0.03), 0, h)), (90, 0, 90)))
    m.box(c + Vector((0.8, 0.25, h + 0.95)), (0.36, 0.36, 0.9), 'Rock', '#7d7468', 0.03)
    for x in (-0.75, 0.75): m.box(c + Vector((x, -d / 2 - 0.01, 0.85)), (0.42, 0.04, 0.5), 'Lamp', '#ffb45c'); m.box(c + Vector((x, -d / 2 - 0.02, 0.57)), (0.56, 0.1, 0.06), 'Oak', '#6b4a2d')
    m.box(c + Vector((0, -d / 2 - 0.01, 0.55)), (0.55, 0.05, 1.1), 'Oak', '#4c5a46', 0.01)
    # Bushes flattened by the wind.
    r = m.dice
    for _ in range(26):
        a, q = r.uniform(0, 2 * math.pi), r.uniform(1.5, 5.4)
        p = Vector((q * math.cos(a), q * math.sin(a), top + 0.05))
        if (p - tower).xy.length < 2.3 or (abs(p.x - c.x) < 1.9 and abs(p.y - c.y) < 1.6): continue
        s = r.uniform(0.2, 0.55)
        m.blob([((0, 0, s * 0.3), (s, s * 0.8, s * 0.55)), ((s * 0.6, 0.1, s * 0.25), (s * 0.6, s * 0.6, s * 0.4))], 'Cloth', m.jitter('#5a6b34', 0.25), 0.12, 2, 120, rough=0.15, m=Matrix.Translation(p), part='Rock')
    return m


def Splinters():
    """A ring of torn wood round a hole one metre wide, looking out along -y. The hole's edge is a half metre from the middle."""
    m = Model('Splinters', 44)
    m.part = 'Ring'
    r = m.dice
    for i in range(46):
        a = i * 2 * math.pi / 46 + r.uniform(-0.05, 0.05)
        d = Vector((math.cos(a), 0, math.sin(a)))
        inwards = i % 2
        # Planks run across, so they tear longer that way.
        long = r.uniform(0.16, 0.42) * (0.65 + 0.6 * abs(math.cos(a)))
        base = d * r.uniform(0.47, 0.6)
        way = (-d * r.uniform(0.35, 1.0) + Vector((0, 1 if inwards else -1, 0)) * r.uniform(0.25, 0.9) + Vector((r.uniform(-0.3, 0.3), 0, r.uniform(-0.2, 0.2)))).normalized()
        m.beam(base, base + way * long, r.uniform(0.05, 0.13), r.uniform(0.025, 0.05), (PALE, '#d9b584', '#a67a48')[i % 3], up=(0, 1, 0), bevel=0, taper=0.12, much=0.15)
    return m


def Scraps():
    """Four bits of wreck: A to D."""
    m = Model('Scraps', 45)
    r = m.dice
    for i, (part, long, w) in enumerate((('A', 0.55, 0.12), ('B', 0.34, 0.1), ('C', 0.8, 0.16), ('D', 0.22, 0.07))):
        m.part = part
        m.beam((-long / 2, 0, 0), (long * 0.18, 0, 0), w, 0.035, (OAK, PALE, '#7c5734', PALE)[i], up=(0, 0, 1), bevel=0.004)
        for k in range(3): m.beam((long * 0.17, (k - 1) * w * 0.3, 0), (long * r.uniform(0.3, 0.52), (k - 1) * w * 0.34, r.uniform(-0.01, 0.02)), w * 0.3, 0.03, PALE, up=(0, 0, 1), bevel=0, taper=0.15)
    return m


def Shot():
    m = Model('Shot', 46)
    m.part = 'Shot'
    m.ball((0, 0, 0), 0.1, 'Iron', '#2c2e33', seg=18)
    return m


def Gull():
    """Wings turn round where they join: that's their origin, and the game puts them at (0.05, 0, 0.02) either side."""
    m = Model('Gull', 47)
    m.part = 'Body'
    m.blob([(Vector((0, -0.13, 0.02)), Vector((0, 0.14, 0)), 0.06, 0.035), ((0, 0, 0), (0.07, 0.17, 0.062)), ((0, -0.2, 0.045), (0.042, 0.05, 0.04))], 'Cloth', '#eeeeea', 0.018, 3, 700)
    m.lathe([(0.016, 0), (0.011, 0.04), (0, 0.055)], 'Paint', '#e0a030', (0, -0.24, 0.04), rot=(95, 0, 0), seg=8)
    m.slab([(-0.03, 0), (0.03, 0), (0.07, 0.14), (0, 0.12), (-0.07, 0.14)], 0.01, 'Cloth', '#e6e6e2', at((0, 0.15, 0)))
    for s, part in ((1, 'WingL'), (-1, 'WingR')):
        m.part = part
        m.cloth(lambda u, v, s=s: Vector((s * u * 0.62, -0.1 + 0.02 * math.sin(u * 3) + 0.16 * u * u + v * (0.17 - 0.13 * u * u), 0.05 * math.sin(u * 2.4))), 10, 3, 'Cloth', '#9aa3ad', thick=0.008, toward=(0, 0, 1), tint=lambda u, v: ('#26292e' if u > 0.84 else '#9aa3ad', 0.0))
    return m


MOVING = [Rock1, Rock2, Island, Splinters, Scraps, Shot, Gull]
