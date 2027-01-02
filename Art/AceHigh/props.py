"""What else is in the sky: the airship that goes round and round, and the balloons with supplies."""
from base import *

CREAM, GOLD, RED, BLUE, WOOD, ROPE, DARK, INK = '#f0e4c6', '#d99a2b', '#b8232a', '#1f4f96', '#7b4a28', '#c9a46a', '#2a2428', '#33251f'


def Airship():
    """84 metres long and 26 thick, as World.ShipHalf and ShipThick have it."""
    m = Craft('Airship')
    L, R = 42.0, 12.6
    n = 26
    body = []
    for i in range(n + 1):
        t = -1 + 2 * i / n
        r = max(0.02, (1 - abs(t) ** (2.3 if t < 0 else 1.9)) ** (0.55 if t < 0 else 0.8)) * R
        body.append((t * L, 0, 0, r, r, r))
    seg = 32
    bands = [(-33.5, -31.5), (-30.8, -30.2), (27, 29)]

    def hull(p, n):
        a = math.degrees(math.atan2(p.z, p.x)) % 360
        if p.y < -35.5: return GOLD, 0.6
        if any(u < p.y < v for u, v in bands): return GOLD, 0.6
        if abs((a + 180) % 360 - 180) < 11.5 or abs(a - 180) < 11.5: return RED, 0.45      # a stripe down either side
        return mix(rgb(CREAM), rgb('#dccda6'), 0.5 if int(round(a / 11.25)) // 2 % 2 else 0.0), 0.45
    cuts = [((0, v, 0), (0, 1, 0)) for v in (-35.5, -33.5, -31.5, -30.8, -30.2, 27, 29)]
    m.skin(loft(body, seg), hull, cuts, smooth=60)
    for i in range(3, n - 2, 3):  # hoops under the cloth
        y, r = body[i][0], body[i][3]
        m.ring((0, y, 0), r + 0.02, 0.09, 'Skin', (ROPE, 0.4), seg=32, sides=5, rot=(90, 0, 0))
    # An ace of spades and the name on each side, laid onto the cloth
    def round_it(side, draw):
        flat = Craft('flat'); draw(flat)
        for b in flat.bins.values():
            out = []
            for u, v, w in b['v']:  # u along the ship, v up it, w off it
                y, z = side * u, v
                t = abs(y / L)
                r = (1 - t ** (2.3 if y < 0 else 1.9)) ** (0.55 if y < 0 else 0.8) * R
                out.append((side * (math.sqrt(max(1, r * r - z * z)) + 0.04 + w), y, z))
            b['v'] = out
        m.merge(flat, Matrix.Identity(4))
    def name(side):
        def draw(f):
            bm = bmesh.new()
            pts = []
            for k in range(40):
                a = 2 * math.pi * k / 40
                pts.append((16 * math.sin(a) ** 3 * 0.2, -(13 * math.cos(a) - 5 * math.cos(2 * a) - 2 * math.cos(3 * a) - math.cos(4 * a)) * 0.2))
            f.slab(pts[::-1], 0.25, 'Skin', (INK, 0.5), Matrix.Translation((-14.5 * side, 6.4, 0)))
            f.slab([(-1.5, -4.2), (1.5, -4.2), (0.35, -1.0), (-0.35, -1.0)], 0.25, 'Skin', (INK, 0.5), Matrix.Translation((-14.5 * side, 6.0, 0)))
            f.text('ACE HIGH', (2.5 * side, 5.7, 0.1), 5.4, 'Skin', (INK, 0.4), deep=0.14, rot=(0, 0, 0), fine=3)
        round_it(side, draw)
    name(1); name(-1)
    # Fins
    for a in (0, 90, 180, 270):
        t = Matrix.Rotation(math.radians(a), 4, 'Y')
        bm = wing([(3.0, 26, 40.5, 0), (7.5, 29, 42.5, 0), (12.2, 33, 43.5, 0), (13.6, 36, 43, 0)], 0.5)
        m.skin(bm, lambda p, n: ((GOLD if p.x > 12.2 else CREAM if p.y > 39 else RED), 0.5), [((12.2, 0, 0), (1, 0, 0)), ((0, 39, 0), (0, 1, 0))], m=t)
    # The gondola
    m.skin(loft(smoothed([(-13, 0, -14.4, 0.8, 0.9, 0.7, 3), (-11, 0, -14.5, 1.9, 1.2, 1.5, 3), (-2, 0, -14.5, 2.1, 1.3, 1.7, 3), (6, 0, -14.4, 1.8, 1.2, 1.4, 3), (9, 0, -14.2, 0.5, 0.8, 0.5, 3)], 3), 20),
           lambda p, n: ((GOLD, 0.6) if p.z > -13.55 else ('#26343f', 0.95) if -14.9 < p.z < -13.9 and -11.6 < p.y < 6 and abs(p.y % 1.8 - 0.9) < 0.66 and abs(n.x) > 0.5 else (WOOD, 0.5)),
           [((0, 0, z), (0, 0, 1)) for z in (-13.55, -13.9, -14.9)] + [((0, y + d, 0), (0, 1, 0)) for y in np.arange(-11.7, 6, 1.8) for d in (0.24, 1.56)])
    for y in (-9, -3, 3):
        for x in (-1, 1): m.tube([(x * 1.7, y, -13.4), (x * 3.2, y, -11.3)], 0.12, 'Skin', (DARK, 0.4), seg=6)
    # Engines on outriggers, a propeller on each
    for x in (-1, 1):
        m.tube([(x * 1.9, 1, -14.2), (x * 5.4, 1, -13.0)], 0.24, 'Skin', (DARK, 0.4), seg=8)
        m.tube([(x * 7.0, 1, -10.2), (x * 5.4, 1, -13.0)], 0.18, 'Skin', (DARK, 0.4), seg=8)
        m.skin(loft(smoothed([(-1.7, x * 5.5, -13, 0.25, 0.25, 0.25), (-1.0, x * 5.5, -13, 0.75, 0.75, 0.75), (1.2, x * 5.5, -13, 0.7, 0.7, 0.7), (2.6, x * 5.5, -13, 0.2, 0.2, 0.2)], 3), 16), lambda p, n: (RED, 0.6))
    for i, x in enumerate((-1, 1)):
        for b in range(4):
            t = Matrix.Translation((x * 5.5, 2.75, -13)) @ Matrix.Rotation(b * math.pi / 2, 4, 'Y')
            m.part_box(t, (0, 0, 1.15), (0.34, 0.08, 2.1), (WOOD, 0.5), f'Fan{i}')
    # Little flags on a line from nose to tail
    for k in range(18):
        t = k / 17
        p = Vector((0, -11 + 24 * t, -16.2 - 1.2 * math.sin(math.pi * t)))
        bm = bmesh.new()
        f = bm.faces.new([bm.verts.new(q) for q in ((0, -0.45, 0), (0, 0.45, 0), (0, 0, -1.25))])
        bmesh.ops.solidify(bm, geom=[f], thickness=0.06); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        m.add(bm, 'Skin', ((RED, BLUE, GOLD)[k % 3], 0.3), Matrix.Translation(p), smooth=1, part='Flags')
    m.tube([(0, -11 + 24 * t / 8, -16.2 - 1.2 * math.sin(math.pi * t / 8)) for t in range(9)], 0.05, 'Skin', (ROPE, 0.3), seg=5)
    return m


def part_box(self, t, c, s, col, part):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=s, verts=bm.verts)
    self.add(bm, 'Skin', col, t @ Matrix.Translation(c), smooth=1, part=part)


Craft.part_box = part_box


def Balloon():
    """Its middle is where the crate hangs and the cloth begins. Alpha below a tenth marks cloth that takes the colour of the gift."""
    m = Craft('Balloon')
    prof = [(1.5, 1.2), (2.4, 2.6), (3.8, 4.4), (5.0, 6.4), (5.7, 8.6), (5.75, 10.6), (5.1, 12.6), (3.9, 14.1), (2.2, 15.1), (0.02, 15.5)]
    pts, rad = kit.spline([Vector((0, 0, z)) for r, z in prof], [r for r, z in prof], 3)
    seg = 32
    bm = bmesh.new()
    rings = []
    for p, r in zip(pts, rad):
        rings.append([bm.verts.new((math.cos(a) * r * (1 + 0.035 * abs(math.sin(a * 8))), math.sin(a) * r * (1 + 0.035 * abs(math.sin(a * 8))), p.z)) for a in (2 * math.pi * i / 64 for i in range(64))])
    for a, b in zip(rings, rings[1:]):
        for i in range(64): bm.faces.new((a[i], a[(i + 1) % 64], b[(i + 1) % 64], b[i]))
    bm.faces.new(rings[0]); bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    def cloth(p, n):
        k = int((math.degrees(math.atan2(p.y, p.x)) % 360) // 22.5)
        return ((1, 1, 1), 0.05) if k % 2 else (CREAM, 0.35)
    m.skin(bm, cloth, smooth=50)
    m.ring((0, 0, 1.2), 1.5, 0.12, 'Skin', (GOLD, 0.6), seg=24, sides=6)
    for x in (-1, 1):
        for y in (-1, 1): m.tube([(x * 1.05, y * 1.05, 1.2), (x * 0.95, y * 0.95, -0.9)], 0.05, 'Skin', (ROPE, 0.3), seg=5)
    # The crate
    m.box((0, 0, -1.9), (2.3, 2.3, 2.0), 'Skin', ('#a9713d', 0.35), bevel=0.06)
    for z in (-2.75, -1.05): m.box((0, 0, z), (2.46, 2.46, 0.3), 'Skin', (WOOD, 0.35), bevel=0.04)
    for x in (-1, 1):
        for y in (-1, 1): m.box((x * 1.08, y * 1.08, -1.9), (0.3, 0.3, 2.0), 'Skin', (WOOD, 0.35), bevel=0.04)
    # What is in it, on all four sides and big on the cloth: a cross, a rocket, two bullets
    def cross(t, part, k):
        for s in ((0.5, 1.5), (1.5, 0.5)): m.slab([(-s[0] * k / 2, -s[1] * k / 2), (s[0] * k / 2, -s[1] * k / 2), (s[0] * k / 2, s[1] * k / 2), (-s[0] * k / 2, s[1] * k / 2)], 0.08, 'Skin', ('#ffffff', 0.5), t, part=part)
    def dart(t, part, k):
        m.slab([(x * k, y * k) for x, y in ((-0.2, -0.5), (-0.5, -0.8), (-0.5, -0.35), (-0.2, 0.0), (-0.2, 0.35), (0, 0.85), (0.2, 0.35), (0.2, 0.0), (0.5, -0.35), (0.5, -0.8), (0.2, -0.5))][::-1], 0.08, 'Skin', ('#ffffff', 0.5), t, part=part)
    def bullets(t, part, k):
        for x in (-0.34, 0.34): m.slab([((x + u) * k, v * k) for u, v in ((-0.22, -0.7), (0.22, -0.7), (0.22, 0.2), (0.16, 0.5), (0, 0.8), (-0.16, 0.5), (-0.22, 0.2))], 0.08, 'Skin', ('#ffffff', 0.5), t, part=part)
    for part, draw in (('Sign0', cross), ('Sign1', dart), ('Sign2', bullets)):
        for a in range(4):
            draw(Matrix.Rotation(a * math.pi / 2, 4, 'Z') @ Matrix.Translation((0, -1.14, -1.9)) @ kit.turn(90, 0, 0), part, 0.86)
    return m


def finished(make):
    m = make()
    m.shadow({'Body'}, reach=14 if m.name == 'Airship' else 5, strong=0.6, rays=24, skip=('Sign0', 'Sign1', 'Sign2', 'Flags'))
    return m


if __name__ == '__main__':
    for n in sys.argv[1:] or ('Airship', 'Balloon'):
        kit.clear()
        m = finished(globals()[n]); print(n, m.faces(), flush=True)
        m.objects(); studio()
        if n == 'Airship': shoot('Airship.png', eye((62, -52, -8), (0, 2, -1), 46), samples=12)
        else: shoot('Balloon.png', eye((14, -22, 9), (0, 0, 6), 46), samples=12)
