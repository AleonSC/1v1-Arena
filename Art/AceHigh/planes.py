"""The two planes. Cardinal, Player 1: short, round and red, a big radial engine and bent wings. Kingfisher, Player 2: long,
slender and blue. They fly the same. The moving parts are named after what they do; where they hinge is in AcesPlane.cs."""
from base import *

RED, DEEP, CREAM, GOLD, DARK, STEEL, LEATHER, SKIN = '#c4161f', '#7d0f18', '#f3e7cb', '#e8a32c', '#231f22', '#8d9299', '#6a3f22', '#d99a72'
BLUE, NAVY, SKY, WHITE, ORANGE = '#1458c0', '#0f2450', '#38a3dc', '#f4f3ea', '#f27a1c'


def seam(p, lines, wide=0.022):
    return any(abs(p[a] - v) < wide for a, v in lines)


def strips(lines, wide=0.022):
    """The cuts for thin dark lines between panels: (axis, where)."""
    out = []
    for a, v in lines:
        for s in (-wide, wide):
            q = [0, 0, 0]; q[a] = v + s
            n = [0, 0, 0]; n[a] = 1
            out.append((q, n))
    return out


def pilot(m, c, cap, scarf, wide=0.3):
    """From the shoulders up, in a leather cap and goggles."""
    x, y, z = c
    m.blob([((x - wide, y + 0.05, z - 0.42), (x + wide, y + 0.05, z - 0.42), wide * 0.63, wide * 0.63), ((x, y + 0.06, z - 0.6), (wide * 1.2, 0.26, 0.34))], 'Skin', (LEATHER, 0.25), voxel=0.05)
    m.ball((x, y, z), (0.2, 0.225, 0.25), 'Skin', (cap, 0.3), seg=18)
    m.ball((x, y - 0.075, z - 0.05), (0.165, 0.17, 0.17), 'Skin', (SKIN, 0.3), seg=14)
    for s in (-1, 1):
        m.cyl((x + s * 0.08, y - 0.21, z + 0.035), 0.075, 0.06, 'Skin', (DARK, 0.9), seg=14, rot=(90, 0, 0), bevel=0.012)
        m.ring((x + s * 0.08, y - 0.235, z + 0.035), 0.073, 0.014, 'Skin', (GOLD, 0.8), seg=14, sides=6, rot=(90, 0, 0))
    m.ring((x, y, z + 0.035), 0.208, 0.02, 'Skin', (DARK, 0.3), seg=20, sides=6)
    m.ring((x, y + 0.02, z - 0.235), 0.16, 0.07, 'Skin', (scarf, 0.2), seg=16, sides=8)


def propeller(m, y, z, r, blades, spinner, tip, col):
    """Its own part, turning about its own middle."""
    m.part = 'Prop'
    m.lathe(spinner, 'Skin', (tip, 0.75), c=(0, y, z), rot=(90, 0, 0), seg=28)
    for b in range(blades):
        a = 2 * math.pi * b / blades
        turn = Matrix.Translation((0, y, z)) @ Matrix.Rotation(a, 4, 'Y')
        ribs = []
        for t, wide, twist in ((0.1, 0.07, 58), (0.24, 0.13, 48), (0.45, 0.165, 34), (0.7, 0.15, 24), (0.9, 0.11, 18), (1.0, 0.03, 16)):
            ribs.append((t * r, wide, math.radians(twist)))
        bm = bmesh.new()
        rings = []
        for h, w, t in ribs:
            d = Vector((math.cos(t), math.sin(t), 0))
            n = Vector((-math.sin(t), math.cos(t), 0))
            rings.append([bm.verts.new(Vector((0, 0, h)) + d * (w * u) + n * (0.028 * v * (1.3 - h / r))) for u, v in ((-1, 0), (-0.4, 1), (0.5, 0.8), (1, 0), (0.4, -0.8), (-0.5, -0.8))])
        for p, q in zip(rings, rings[1:]):
            for i in range(6):
                bm.faces.new((p[i], p[(i + 1) % 6], q[(i + 1) % 6], q[i]))
        bm.faces.new(rings[0]); bm.faces.new(rings[-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        m.skin(bm, lambda p, n: ((GOLD, 0.5) if p.z > r * 0.86 else (col, 0.45)), cuts=[((0, 0, r * 0.86), (0, 0, 1))], m=turn, smooth=50, part='Prop')
    m.part = 'Body'


def rocket(m, y, z, x, body, nose, size=1.0, part=None):
    """Seen from behind most of the time, so the tail is what counts."""
    k = dict(part=part) if part else {}
    P = [(0.001, -1.25), (0.07, -1.16), (0.125, -0.98), (0.155, -0.72)]
    m.lathe([(r * size, h * size) for r, h in P], 'Skin', (nose, 0.6), c=(x, y, z), rot=(-90, 0, 0), seg=16, caps=False, **k)
    m.lathe([(r * size, h * size) for r, h in ((0.155, -0.72), (0.16, -0.7), (0.16, 0.7), (0.125, 0.95), (0.125, 1.0), (0.09, 1.0), (0.07, 0.8))], 'Skin', (body, 0.55), c=(x, y, z), rot=(-90, 0, 0), seg=16, caps=True, **k)
    m.lathe([(0.165 * size, 0.42 * size), (0.165 * size, 0.54 * size)], 'Skin', (nose, 0.55), c=(x, y, z), rot=(-90, 0, 0), seg=16, caps=False, **k)
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        t = Matrix.Translation((x, y, z)) @ Matrix.Rotation(a, 4, 'Y')
        bm = bmesh.new()
        pts = [(0.13, 0.42), (0.42, 0.78), (0.42, 1.02), (0.12, 0.95)]
        f = bm.faces.new([bm.verts.new((u * size, v * size, -0.015 * size)) for u, v in pts])
        up = bmesh.ops.extrude_face_region(bm, geom=[f])
        bmesh.ops.translate(bm, vec=(0, 0, 0.03 * size), verts=[v for v in up['geom'] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        m.add(bm, 'Skin', (nose, 0.5), t, smooth=1, **k)


def surface(m, bm, box, name, paint, cuts, side):
    """Splits a flap off the back of a wing: `box` is the planes round it."""
    flap = bm.copy()
    carve(flap, box, True)
    m.skin(flap, paint, cuts, part=name + side)
    # the hole it leaves is a step in the wing's back edge
    carve(bm, box, False)


# ================================================================ Cardinal

def Cardinal():
    m = Craft('Cardinal')

    # The body: the back end of a barrel, cream underneath, with a gold line between
    body = smoothed([(-3.35, 0, 0.0, 1.2, 1.2, 1.2), (-2.6, 0, 0.0, 1.2, 1.22, 1.22), (-1.4, 0, 0.0, 1.08, 1.2, 1.18), (0, 0, 0.02, 0.96, 1.08, 1.05),
                     (1.4, 0, 0.1, 0.76, 0.86, 0.82), (2.8, 0, 0.2, 0.52, 0.62, 0.58), (4.2, 0, 0.3, 0.28, 0.42, 0.36), (5.25, 0, 0.36, 0.07, 0.22, 0.2)], 4)
    lines = [(1, -2.45), (1, -1.05), (1, 1.55), (1, 3.1)]
    slope = Vector((0, -0.16, 1)).normalized()  # the edge between red and cream climbs towards the tail
    foot = Vector((0, 0, -0.32))

    def bodypaint(p, n):
        d = (p - foot).dot(slope)
        if seam(p, lines, 0.02): return (DEEP if d > 0 else '#c9b892'), 0.4
        if d > 0.07: return RED, 0.72
        if d > -0.02: return GOLD, 0.7
        return CREAM, 0.65
    m.skin(loft(body, 40), bodypaint, [(foot + slope * 0.07, slope), (foot - slope * 0.02, slope)] + strips(lines, 0.02))

    # The cowling, chequered round the back, and the engine in it
    def cowl(p, n):
        if p.y > -3.75 and p.y < -3.35 and math.hypot(p.x, p.z) > 1.2:
            k = int(math.floor((math.atan2(p.z, p.x) / (2 * math.pi)) * 24 + 1000))
            j = 0 if p.y > -3.55 else 1
            return (CREAM if (k + j) % 2 else DARK), 0.65
        if math.hypot(p.x, p.z) < 1.02: return DARK, 0.2
        return (GOLD if p.y < -4.78 else RED), 0.75
    bm = bmesh.new()
    prof = [(0.98, -3.6), (0.98, -4.6), (1.02, -4.82), (1.1, -4.92), (1.19, -4.88), (1.27, -4.72), (1.32, -4.4), (1.34, -4.0), (1.34, -3.75), (1.33, -3.55), (1.31, -3.35), (1.28, -3.28), (1.2, -3.28)]
    rings = [[bm.verts.new((math.cos(a) * r, y, math.sin(a) * r)) for a in (2 * math.pi * i / 48 for i in range(48))] for r, y in prof]
    for a, b in zip(rings, rings[1:]):
        for i in range(48):
            bm.faces.new((a[i], a[(i + 1) % 48], b[(i + 1) % 48], b[i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if sum(1 if (f.calc_center_median().x * f.normal.x + f.calc_center_median().z * f.normal.z) > 0 else -1 for f in bm.faces if math.hypot(f.calc_center_median().x, f.calc_center_median().z) > 1.3) < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    m.skin(bm, cowl)
    m.cyl((0, -3.85, 0), 0.99, 0.1, 'Skin', ('#17161a', 0.2), seg=32, rot=(90, 0, 0))
    m.lathe([(0.42, 0), (0.42, 0.45), (0.34, 0.62), (0.16, 0.7)], 'Skin', (STEEL, 0.7), c=(0, -3.9, 0), rot=(90, 0, 0), seg=24)
    for i in range(9):
        t = Matrix.Rotation(2 * math.pi * i / 9 + 0.17, 4, 'Y')
        for k in range(6):
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=0.175, radius2=0.175, depth=0.05)
            m.add(bm, 'Skin', ('#5a5d63' if k % 2 else '#83878e', 0.6), t @ Matrix.Translation((0, -4.15, 0.46 + k * 0.085)), smooth=40)
        m.tube([(0.1, -4.3, 0.4), (0.1, -4.33, 0.7), (0.08, -4.3, 0.92)], 0.022, 'Skin', ('#b9bdc4', 0.8), seg=6, m=t)

    # Exhausts and intake
    m.both(lambda s: m.tube([(0.86, -3.3, -0.72), (1.02, -3.0, -0.86), (1.06, -2.5, -0.9)], [0.15, 0.13, 0.12], 'Skin', ('#4a3a34', 0.4), seg=12))
    m.skin(loft(smoothed([(-3.6, 0, 1.28, 0.26, 0.17, 0.2), (-3.3, 0, 1.28, 0.29, 0.2, 0.2), (-2.6, 0, 1.22, 0.24, 0.16, 0.2), (-1.9, 0, 1.12, 0.05, 0.04, 0.1)], 3), 16), lambda p, n: ((DARK, 0.1) if n.y < -0.9 else (RED, 0.72)))

    # Bent wings, with the sun coming up over them
    ribs = [(0.6, -1.95, 1.0, -0.42, 1.25), (1.5, -1.9, 1.0, -0.72, 1.15), (2.45, -1.82, 1.0, -1.0, 1.05), (2.9, -1.76, 1.0, -1.02), (3.6, -1.64, 0.96, -0.9), (4.6, -1.42, 0.88, -0.66),
            (5.6, -1.13, 0.74, -0.42), (6.3, -0.86, 0.58, -0.25), (6.75, -0.58, 0.4, -0.15), (6.98, -0.28, 0.16, -0.095)]
    heart = Vector((1.9, 1.15, 0))
    rays = [math.radians(a) for a in range(0, 181, 12)]
    raycuts = [(heart, Vector((-math.sin(a), math.cos(a), 0))) for a in rays[1:-1]]
    tip = [((6.05, 0, 0), (1, 0, 0)), ((6.2, 0, 0), (1, 0, 0))]
    wl = [(0, 2.66)]

    def wingpaint(p, n):
        if seam(p, wl): return DEEP, 0.4
        if p.x > 6.2: return RED, 0.72
        if p.x > 6.05: return GOLD, 0.7
        if n.z < 0: return CREAM, 0.6
        a = math.degrees(math.atan2(-(p.y - heart.y), p.x - heart.x))
        if p.x < 1.2 or a < 0: return RED, 0.72
        return (CREAM if int(a // 12) % 2 else RED), 0.72

    def make(side):
        bm = wing(ribs, 1.0)
        surface(m, bm, [((3.7, 0, 0), (-1, 0, 0)), ((6.1, 0, 0), (1, 0, 0)), ((0, 0.883, 0), (-0.0917, -1, 0))], 'Aileron', wingpaint, tip + raycuts, side)
        m.skin(bm, wingpaint, tip + raycuts + strips(wl))
        # guns
        for x, y, z in ((1.95, -1.86, -0.87), (2.3, -1.83, -0.96)):
            m.cyl((x, y - 0.28, z), 0.075, 0.6, 'Skin', (STEEL, 0.75), seg=12, rot=(90, 0, 0))
            m.cyl((x, y - 0.58, z), 0.05, 0.34, 'Skin', (DARK, 0.6), seg=10, rot=(90, 0, 0))
        # a wheel in a slipper
        m.skin(loft(smoothed([(-1.62, 2.62, -1.72, 0.05, 0.1, 0.1), (-1.4, 2.62, -1.7, 0.25, 0.3, 0.32), (-0.9, 2.62, -1.66, 0.31, 0.4, 0.42), (-0.2, 2.62, -1.62, 0.24, 0.36, 0.36), (0.7, 2.62, -1.5, 0.05, 0.08, 0.08)], 3), 20),
               lambda p, n: ((CREAM, 0.65) if p.y > -0.42 else (GOLD, 0.7) if p.y > -0.52 else (RED, 0.72)), [((0, -0.42, 0), (0, 1, 0)), ((0, -0.52, 0), (0, 1, 0))])
        m.skin(loft([(-1.25, 2.62, -1.25, 0.04, 0.42, 0.4), (-0.95, 2.62, -1.25, 0.12, 0.42, 0.4), (-0.4, 2.62, -1.25, 0.1, 0.42, 0.4), (0.1, 2.62, -1.25, 0.03, 0.42, 0.4)], 12), lambda p, n: (RED, 0.7))
        m.ring((2.62, -0.92, -1.98), 0.2, 0.13, 'Skin', ('#1c1b1d', 0.2), seg=18, sides=10, rot=(0, 90, 0))
        # rocket on its rail
        m.box((4.35, -0.55, -0.93), (0.1, 1.0, 0.26), 'Skin', (STEEL, 0.5), bevel=0.02)
        rocket(m, -0.7, -1.22, 4.35, CREAM, RED, 1.0, part='Rocket' + side)
    m.both(make)

    # The tail
    def tailpaint(p, n):
        if p.x > 1.95: return RED, 0.72
        return ((CREAM if int((p.x + 10) // 0.3) % 2 else RED), 0.7) if n.z > -0.2 and p.x > 0.75 else ((RED if n.z > 0 else CREAM), 0.7)

    def back(side):
        bm = wing([(0.02, 3.4, 5.1, 0.42), (0.7, 3.5, 5.12, 0.44), (1.5, 3.72, 5.08, 0.48), (2.1, 3.98, 4.95, 0.51), (2.4, 4.25, 4.75, 0.53)], 0.8)
        cuts = [((x, 0, 0), (1, 0, 0)) for x in (0.8, 1.1, 1.4, 1.7, 1.95)]
        surface(m, bm, [((0.22, 0, 0), (-1, 0, 0)), ((2.6, 0, 0), (1, 0, 0)), ((0, 4.5, 0), (0, -1, 0))], 'Elevator', tailpaint, cuts, side)
        m.skin(bm, tailpaint, cuts)
    m.both(back)

    def finpaint(p, n):
        if p.z > 1.98: return GOLD, 0.7
        if p.y > 4.52: return (CREAM if int(p.z / 0.27) % 2 else RED), 0.7
        return RED, 0.72
    bm = wing([(0.3, 3.0, 5.2, 0), (0.8, 3.35, 5.45, 0), (1.4, 3.75, 5.55, 0), (1.9, 4.1, 5.5, 0), (2.2, 4.45, 5.35, 0), (2.33, 4.75, 5.15, 0)], 0.75, upright=True)
    cuts = [((0, 0, 1.98), (0, 0, 1))] + [((0, 0, 0.27 * k), (0, 0, 1)) for k in range(2, 8)]
    surface(m, bm, [((0, 0, 0.62), (0, 0, -1)), ((0, 0, 3), (0, 0, 1)), ((0, 4.62, 0), (0, -1, 0))], 'Rudder', finpaint, cuts, '')
    m.skin(bm, finpaint, cuts)
    for s in (-1, 1):
        m.text('1', (s * 0.105, 4.3, 1.35), 0.95, 'Skin', (CREAM, 0.6), deep=0.02, rot=(90, 0, 90 * s))

    # Where the pilot sits, in the open
    m.skin(loft(smoothed([(-0.75, 0, 1.0, 0.42, 0.24, 0.2), (-0.2, 0, 1.0, 0.47, 0.27, 0.2), (0.75, 0, 0.98, 0.45, 0.27, 0.2), (1.5, 0, 0.88, 0.34, 0.27, 0.2), (2.6, 0, 0.66, 0.1, 0.12, 0.2)], 3), 24),
           lambda p, n: ((DARK, 0.15) if n.z > 0.75 and 0.0 < p.y < 0.78 and abs(p.x) < 0.36 else (RED, 0.72)), [((0, y, 0), (0, 1, 0)) for y in (0.0, 0.78)] + [((x, 0, 0), (1, 0, 0)) for x in (-0.36, 0.36)])
    m.ring((0, 0.39, 1.27), 0.38, 0.05, 'Skin', (LEATHER, 0.35), seg=28, sides=8)
    pilot(m, (0, 0.44, 1.56), LEATHER, CREAM)
    m.box((0, 0.86, 1.42), (0.42, 0.12, 0.42), 'Skin', (RED, 0.7), bevel=0.05)
    # windscreen
    for x0, y0, x1, y1 in ((-0.4, -0.02, -0.17, -0.27), (-0.17, -0.27, 0.17, -0.27), (0.17, -0.27, 0.4, -0.02)):
        m.quad([(x0, y0, 1.24), (x1, y1, 1.24), (x1 * 0.8, y1 + 0.2, 1.66), (x0 * 0.8, y0 + 0.16, 1.62)], 'Glass', ('#cfe6ee', 0.95), part='Screen')
    m.tube([(-0.4, -0.02, 1.24), (-0.32, 0.14, 1.62), (-0.136, -0.07, 1.66), (0.136, -0.07, 1.66), (0.32, 0.14, 1.62), (0.4, -0.02, 1.24)], 0.02, 'Skin', (GOLD, 0.7), seg=6)
    for x in (-0.17, 0.17):
        m.tube([(x, -0.27, 1.24), (x * 0.8, -0.07, 1.66)], 0.016, 'Skin', (GOLD, 0.7), seg=6)

    propeller(m, -4.95, 0, 2.05, 3, [(0.36, 0.0), (0.36, 0.1), (0.33, 0.3), (0.24, 0.5), (0.11, 0.64), (0.001, 0.68)], CREAM, '#2a2527')
    return m


# ================================================================ Kingfisher

def Kingfisher():
    m = Craft('Kingfisher')
    body = smoothed([(-5.0, 0, 0.0, 0.4, 0.4, 0.4), (-4.5, 0, -0.01, 0.52, 0.52, 0.56, 2.2), (-3.4, 0, -0.03, 0.62, 0.64, 0.8, 2.3), (-2.0, 0, -0.03, 0.68, 0.76, 0.92, 2.3), (-0.5, 0, 0.0, 0.7, 0.86, 0.94, 2.15),
                     (1.0, 0, 0.08, 0.62, 0.8, 0.86), (2.6, 0, 0.18, 0.44, 0.58, 0.64), (4.2, 0, 0.28, 0.25, 0.38, 0.4), (5.7, 0, 0.36, 0.05, 0.16, 0.14)], 4)
    lines = [(1, -4.2), (1, -2.3), (1, -0.75), (1, 2.4)]
    slope = Vector((0, -0.13, 1)).normalized()
    foot = Vector((0, 0, -0.3))
    cheek = Vector((0, 1, 0.55)).normalized()  # the white flash behind the engine

    def bodypaint(p, n):
        d, w = (p - foot).dot(slope), p.dot(cheek)
        if seam(p, lines, 0.02): return (NAVY if d > 0 else '#a8540f'), 0.4
        if d < 0: return ORANGE, 0.7
        if d < 0.07: return WHITE, 0.7
        if 2.2 < w < 2.75: return WHITE, 0.7
        if 2.9 < w < 3.02: return WHITE, 0.7
        if p.y < -2.3 and p.z > 0.42: return NAVY, 0.2  # dull, not to dazzle the pilot
        return BLUE, 0.75
    m.skin(loft(body, 36), bodypaint, [(foot, slope), (foot + slope * 0.07, slope)] + [(cheek * w, cheek) for w in (2.2, 2.75, 2.9, 3.02)] + [((0, 0, 0.42), (0, 0, 1))] + strips(lines, 0.02))

    # The engine's pipes, along both sides
    def pipes(side):
        for k in range(6):
            y = -4.0 + k * 0.29
            m.tube([(0.56, y, 0.16), (0.72, y + 0.04, 0.17), (0.78, y + 0.17, 0.16)], [0.065, 0.06, 0.055], 'Skin', ('#5b4a42', 0.45), seg=8, flat=1.3)
        m.box((0.61, -3.25, 0.16), (0.04, 1.85, 0.2), 'Skin', ('#3b3a40', 0.5), bevel=0.015)
    m.both(pipes)
    # The radiator, under its chin
    m.skin(loft(smoothed([(-2.75, 0, -1.02, 0.34, 0.2, 0.26, 3), (-2.4, 0, -1.03, 0.4, 0.2, 0.32, 3), (-1.2, 0, -0.98, 0.36, 0.2, 0.28, 2.6), (0.5, 0, -0.82, 0.1, 0.1, 0.1)], 3), 20), lambda p, n: ((DARK, 0.1) if n.y < -0.85 else (ORANGE, 0.7)))

    # Long, pointed wings
    ribs = [(0.4, -1.55, 1.15, -0.44, 1.2), (0.9, -1.5, 1.1, -0.42, 1.05), (1.8, -1.42, 1.02, -0.32), (3.0, -1.27, 0.93, -0.17), (4.2, -1.05, 0.8, -0.02), (5.2, -0.8, 0.65, 0.11), (6.0, -0.54, 0.5, 0.21), (6.5, -0.3, 0.36, 0.28), (6.8, -0.04, 0.2, 0.32)]
    lean = math.radians(28)
    chev = Vector((math.cos(lean), math.sin(lean), 0))
    marks = (4.3, 4.6, 4.8, 5.1, 5.3, 5.6)
    cuts = [(chev * w, chev) for w in marks] + [((6.1, 0, 0), (1, 0, 0))]
    wl = [(0, 1.75)]

    def wingpaint(p, n):
        if seam(p, wl): return NAVY, 0.4
        if p.x > 6.1: return ORANGE, 0.7
        w = p.dot(chev)
        if any(a < w < b for a, b in zip(marks[::2], marks[1::2])): return WHITE, 0.7
        if n.z < 0: return SKY, 0.65
        return BLUE, 0.75

    def make(side):
        bm = wing(ribs, 1.0)
        surface(m, bm, [((3.5, 0, 0), (-1, 0, 0)), ((5.9, 0, 0), (1, 0, 0)), ((0, 0.87, 0), (-0.1, -1, 0))], 'Aileron', wingpaint, cuts, side)
        m.skin(bm, wingpaint, cuts + strips(wl))
        for x, y, z in ((1.95, -1.4, -0.31), (2.3, -1.36, -0.26)):
            m.cyl((x, y - 0.3, z), 0.07, 0.6, 'Skin', (STEEL, 0.75), seg=12, rot=(90, 0, 0))
            m.cyl((x, y - 0.62, z), 0.045, 0.36, 'Skin', (DARK, 0.6), seg=10, rot=(90, 0, 0))
        m.box((3.7, -0.4, -0.3), (0.1, 1.0, 0.26), 'Skin', (STEEL, 0.5), bevel=0.02)
        rocket(m, -0.55, -0.59, 3.7, WHITE, ORANGE, 1.0, part='Rocket' + side)
    m.both(make)

    def tailpaint(p, n):
        return ((ORANGE if p.x > 1.75 else BLUE if n.z > 0 else SKY), 0.7)

    def back(side):
        bm = wing([(0.02, 4.0, 5.55, 0.42), (0.7, 4.15, 5.55, 0.43), (1.4, 4.38, 5.45, 0.45), (2.0, 4.65, 5.28, 0.47), (2.25, 4.88, 5.12, 0.48)], 0.75)
        cuts = [((1.75, 0, 0), (1, 0, 0))]
        surface(m, bm, [((0.2, 0, 0), (-1, 0, 0)), ((2.6, 0, 0), (1, 0, 0)), ((0, 5.0, 0), (0, -1, 0))], 'Elevator', tailpaint, cuts, side)
        m.skin(bm, tailpaint, cuts)
    m.both(back)

    def finpaint(p, n):
        d = p.z - 0.45 * (p.y - 4.8)
        if p.z > 2.12: return ORANGE, 0.7
        return (WHITE if 1.62 < p.z < 1.8 or 1.9 < p.z < 1.98 else BLUE), 0.72
    bm = wing([(0.3, 3.5, 5.75, 0), (0.7, 4.0, 5.95, 0), (1.3, 4.4, 6.05, 0), (1.9, 4.75, 6.0, 0), (2.3, 5.08, 5.85, 0), (2.5, 5.38, 5.68, 0)], 0.7, upright=True)
    cuts = [((0, 0, z), (0, 0, 1)) for z in (1.62, 1.8, 1.9, 1.98, 2.12)]
    surface(m, bm, [((0, 0, 0.62), (0, 0, -1)), ((0, 0, 3), (0, 0, 1)), ((0, 5.3, 0), (0, -1, 0))], 'Rudder', finpaint, cuts, '')
    m.skin(bm, finpaint, cuts)
    for s in (-1, 1):
        m.text('2', (s * 0.1, 4.92, 1.15), 0.8, 'Skin', (WHITE, 0.6), deep=0.02, rot=(90, 0, 90 * s))

    # The cockpit, under glass
    m.skin(loft(smoothed([(-0.55, 0, 0.72, 0.3, 0.12, 0.1), (0.2, 0, 0.78, 0.4, 0.12, 0.1), (1.2, 0, 0.76, 0.36, 0.12, 0.1), (1.9, 0, 0.7, 0.26, 0.12, 0.1)], 3), 20), lambda p, n: (DARK, 0.15))
    pilot(m, (0, 0.42, 1.12), '#3c2a20', ORANGE, 0.19)
    m.box((0, 0.86, 1.0), (0.4, 0.12, 0.5), 'Skin', (NAVY, 0.4), bevel=0.05)
    hood = smoothed([(-0.72, 0, 0.78, 0.2, 0.05, 0.08), (-0.3, 0, 0.8, 0.36, 0.4, 0.08), (0.35, 0, 0.8, 0.42, 0.66, 0.08), (1.1, 0, 0.78, 0.38, 0.56, 0.08), (1.9, 0, 0.7, 0.24, 0.3, 0.08), (2.6, 0, 0.62, 0.05, 0.08, 0.08)], 4)
    m.skin(loft(hood, 24), lambda p, n: ('#cfe6ee', 0.95), part='Hood', mat='Glass', smooth=80)
    for y, w, h, z in ((-0.3, 0.365, 0.4, 0.8), (0.05, 0.4, 0.575, 0.8), (0.95, 0.4, 0.605, 0.785)):
        m.tube([(math.cos(a) * w * 1.01, y, z + math.sin(a) * h * 1.01) for a in (math.pi * i / 14 for i in range(15))], 0.02, 'Skin', (NAVY, 0.6), seg=6)

    propeller(m, -5.0, 0, 1.95, 4, [(0.4, 0.0), (0.39, 0.15), (0.34, 0.5), (0.24, 0.85), (0.12, 1.1), (0.001, 1.22)], ORANGE, '#20242e')
    return m


def Rocket():
    """One in flight; its middle at nought."""
    m = Craft('Rocket')
    m.part = 'Rocket'
    rocket(m, 0, 0, 0, '#f1ece0', '#d8321e', 1.25)
    return m


STILL = {'Body'}


def finished(make):
    m = make()
    m.shadow(STILL if any(k[0] == 'Body' for k in m.bins) else {'Rocket'}, skip=('Prop',))
    return m


if __name__ == '__main__':
    for n in sys.argv[1:] or ('Cardinal', 'Kingfisher'):
        kit.clear()
        m = finished(globals()[n])
        root, made = m.objects()
        print(n, m.faces(), {k: len(b['f']) for k, b in m.bins.items()}, flush=True)
        studio()
        if n == 'Rocket':
            shoot(f'{n}.png', eye((2, 3, 1.5), (0, 0, 0), 40), samples=16); continue
        shoot(f'{n}0.png', eye((7.5, 12.5, 7.0), (0, 0, 0), 44), samples=20)
        shoot(f'{n}1.png', eye((-8, -11.5, 2.2), (0, -0.5, 0), 44), samples=20)
