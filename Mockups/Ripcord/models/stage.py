"""The stadium Ripcord had before the canyon and the volcano, and the hall round it: Hall.fbx, Dish.fbx and Crowd.fbx here, which hall.py uses.
Made with the tools in Art/Ripcord."""
import os, sys
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..', 'Art', 'Ripcord'))
from base import *

WALL, WALL_HIGH, BOWL, STEEP, STEEPER = 4.3, 0.5, 0.055, 3.15, 0.34
GAPS, GAP_HALF = (90, 210, 330), 16
DECK = -0.75  # RipView.cs has it too: what falls out of the dish lands there
DARK, STEEL, GOLD, WHITE = '#1b1f2a', '#8a94a3', '#e6b54a', '#ffffff'


def height(r):
    return BOWL * r * r + STEEPER * max(0.0, r - STEEP) ** 2


def there(a):
    """The game's angles to Blender's: the hall is turned half round (Unity shows (x, y) as (-x, -y))."""
    return a + 180


def sweep(m, profile, a0, a1, mat, col, seg=None, ends=True, **k):
    """A profile of (radius, z), run round from a0 to a1 degrees."""
    n = seg or max(2, int(abs(a1 - a0) / 3))
    bm = bmesh.new()
    rows = [[bm.verts.new(way(a0 + (a1 - a0) * i / n, r, z)) for r, z in profile] for i in range(n + 1)]
    for p, q in zip(rows, rows[1:]):
        for j in range(len(profile) - 1):
            bm.faces.new((p[j], q[j], q[j + 1], p[j + 1]))
    if ends:
        for row, back in ((rows[0], True), (rows[-1], False)):
            try:
                bm.faces.new(row[::-1] if back else row)
            except ValueError:
                pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, mat, col, smooth=k.pop('smooth', 32), **k)


def Dish():
    m = Piece('Dish')
    edge = height(WALL)
    # The floor. RipBowl.shader paints it.
    bm = bmesh.new()
    seg, rad = 120, [0, 0.12, 0.3, 0.6, 0.9, 1.2, 1.5, 1.8, 2.1, 2.4, 2.7, 2.95, 3.15, 3.35, 3.55, 3.75, 3.95, 4.15, 4.32]
    mid = bm.verts.new((0, 0, 0))
    rows = [[bm.verts.new(way(360 * i / seg, r, height(r))) for i in range(seg)] for r in rad[1:]]
    for i in range(seg):
        bm.faces.new((mid, rows[0][i], rows[0][(i + 1) % seg]))
        for p, q in zip(rows, rows[1:]):
            bm.faces.new((p[i], q[i], q[(i + 1) % seg], p[(i + 1) % seg]))
    m.add(bm, 'Floor', WHITE, smooth=80, part='Bowl')

    top = edge + WALL_HIGH
    for i, g in enumerate(GAPS):
        a, b = there(g) + GAP_HALF, there(GAPS[(i + 1) % 3] + (360 if i == 2 else 0)) - GAP_HALF
        # The wall: a padded lip, a strip of light along it, and the shell that carries it all.
        sweep(m, [(4.30, edge - 0.06), (4.31, top - 0.12), (4.35, top - 0.03), (4.44, top + 0.01), (4.62, top + 0.01), (4.72, top - 0.05), (4.74, top - 0.14), (4.74, edge - 0.3), (4.4, edge - 0.3)], a, b, 'Plastic', '#7e8ba3')
        sweep(m, [(4.296, edge + 0.16), (4.285, edge + 0.18), (4.285, edge + 0.225), (4.296, edge + 0.245)], a + 0.8, b - 0.8, 'Glow', WHITE, ends=False, part='Strip')
        sweep(m, [(4.47, top + 0.005), (4.48, top + 0.03), (4.58, top + 0.03), (4.59, top + 0.005)], a + 1.5, b - 1.5, 'Rubber', '#2a2f3c')
        sweep(m, [(4.72, edge + 0.22), (5.05, edge + 0.05), (5.35, edge - 0.45), (5.62, DECK + 0.35), (5.72, DECK), (4.5, DECK)], a - 2, b + 2, 'Deck', '#2c3448')
        sweep(m, [(5.375, edge - 0.455), (5.40, edge - 0.44), (5.455, edge - 0.62), (5.43, edge - 0.64)], a + 3, b - 3, 'Metal', GOLD)
        n = 6
        for j in range(n):  # ribs down the shell
            t = a + 4 + (b - a - 8) * j / (n - 1)
            m.tube([way(t, 4.73, edge + 0.27), way(t, 5.08, edge + 0.09), way(t, 5.39, edge - 0.42), way(t, 5.68, DECK + 0.3), way(t, 5.76, DECK)], 0.045, 'Metal', '#5b6577', seg=8, smooth_path=4)
        for t in (a - 1.2, b + 1.2):  # posts at the gaps
            m.lathe([(0.16, edge - 0.5), (0.16, top - 0.05), (0.13, top + 0.05), (0.09, top + 0.09), (0, top + 0.10)], 'Metal', '#707b8d', c=tuple(way(t, 4.52)), seg=16, smooth=30)
            m.lathe([(0.10, top + 0.085), (0.075, top + 0.14), (0, top + 0.16)], 'Glow', '#ff7a2a', c=tuple(way(t, 4.52)), seg=16, part='Beacon', smooth=30)

        # The way out: over the lip and down a chute.
        a, b = there(g) - GAP_HALF, there(g) + GAP_HALF
        sweep(m, [(4.30, edge), (4.42, edge - 0.02), (4.62, edge - 0.16), (4.95, edge - 0.75), (5.30, DECK + 0.38), (5.72, DECK + 0.05), (5.74, DECK)], a - 0.5, b + 0.5, 'Deck', '#171b26', ends=False)
        for r0, r1 in ((4.40, 4.46), (4.56, 4.62)):
            z = lambda r: (edge - 0.015 if r < 4.42 else edge - 0.02 - (r - 4.42) * 0.7) + 0.012
            sweep(m, [(r0, z(r0)), (r1, z(r1))], a + 2, b - 2, 'Glow', '#ff5a2a', ends=False, part='Beacon')
    return m


def Hall():
    """The floor round the dish, the two players' stands, and rows of seats going up into the dark."""
    m = Piece('Hall')
    sweep(m, [(4.4, DECK), (9.2, DECK), (9.2, DECK - 0.25), (9.6, DECK - 0.25), (9.6, DECK - 0.5), (26, DECK - 0.5)], 0, 360, 'Deck', '#262d3e', seg=96, ends=False)
    for r, w, col in ((6.35, 0.03, '#5fd0ff'), (9.05, 0.045, '#5fd0ff')):
        sweep(m, [(r - w, DECK + 0.006), (r + w, DECK + 0.006)], 0, 360, 'Glow', col, seg=96, ends=False, part='Strip')
    for i in range(24):  # joints between the plates
        a = 15 * i
        m.box(tuple(way(a, 7.72, DECK + 0.003)), (2.6, 0.022, 0.006), 'Deck', '#10141d', rot=(0, 0, a))
    for side, part in ((180, 'One'), (0, 'Two')):  # the game has player 1 on the left, where Blender has +x
        a = side + 180
        c = way(a, 7.75, DECK)
        m.lathe([(1.0, 0), (1.0, 0.14), (0.95, 0.18), (0.8, 0.18), (0.8, 0.20), (0, 0.20)], 'Deck', '#343d52', c=tuple(c), seg=40, smooth=25)
        m.ring(tuple(c + Vector((0, 0, 0.18))), 0.875, 0.022, 'Glow', WHITE, seg=48, sides=6, part=part, alpha=1)
        for j in range(3):  # an arrow of lights towards the dish
            r = 6.72 - 0.2 * j
            for s in (-1, 1):
                m.box(tuple(way(a + s * 1.35, r, DECK + 0.008)), (0.26, 0.05, 0.008), 'Glow', WHITE, rot=(0, 0, a + s * 38), part=part, alpha=1)
    # A rail, and the steps with the seats. Open towards the camera, which stands at -90 in Unity's own terms, +90 here.
    lo, hi = there(-90) + 62, there(-90) + 298
    sweep(m, [(9.75, DECK - 0.5), (9.75, DECK + 0.32), (9.9, DECK + 0.32), (9.9, DECK - 0.5)], lo, hi, 'Plastic', '#39435a', seg=60)
    sweep(m, [(9.735, DECK + 0.12), (9.735, DECK + 0.2)], lo + 1, hi - 1, 'Glow', '#ffffff', seg=60, ends=False, part='Banner')
    prof = []
    for i in range(7):
        prof += [(10.6 + i * 1.25, DECK - 0.5 + i * 0.72), (10.6 + i * 1.25, DECK + 0.22 + i * 0.72)]
    prof += [(20.4, DECK + 0.22 + 6 * 0.72), (20.4, DECK - 0.5)]
    sweep(m, prof, lo, hi, 'Deck', '#1a2030', seg=60, smooth=20)
    for i in range(7):
        r = 10.6 + i * 1.25
        sweep(m, [(r - 0.004, DECK + 0.17 + i * 0.72), (r - 0.004, DECK + 0.205 + i * 0.72)], lo + 1, hi - 1, 'Glow', '#24324e', seg=60, ends=False, part='Rows')
    # Lamps on a ring of girders over the seats.
    for r in (12.4, 13.0):
        for z in (8.6, 9.2):
            sweep(m, [(r - 0.05, z - 0.05), (r + 0.05, z - 0.05), (r + 0.05, z + 0.05), (r - 0.05, z + 0.05), (r - 0.05, z - 0.05)], lo, hi, 'Metal', '#3b4354', seg=60, ends=False)
    n = 13
    for i in range(n):
        a = lo + (hi - lo) * (i + 0.5) / n
        c = way(a, 12.2, 8.45)
        q = Matrix.Translation(c) @ (Vector((0, 0, 0.5)) - c).to_track_quat('-Z', 'Y').to_matrix().to_4x4()
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.42, radius2=0.26, depth=0.7)
        m.add(bm, 'Metal', '#2b303c', q)
        bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=True, segments=16, radius=0.36)
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
        m.add(bm, 'Glow', '#cfe6ff', q @ Matrix.Translation((0, 0, -0.36)), part='Lamps')
    return m


def Crowd():
    """People, as simple as can be: they are small, far and in the dark. Alpha: which one it is, for the shader to make them jump."""
    m = Piece('Crowd')
    rnd = np.random.RandomState(8)
    lo, hi = there(-90) + 64, there(-90) + 296
    coats = ['#3a5a8c', '#8c3a4a', '#4a4f63', '#6b5a3a', '#3f7a6a', '#7a4f8c', '#8a8f9c', '#2f3a55', '#a8683a', '#a83a3a', '#3a6fb8']
    skins = ['#f0c8a0', '#d9a273', '#a86f48', '#70452c', '#f5d6b8']
    for row in range(6):
        r = 11.15 + row * 1.25
        n = int((hi - lo) / 360 * 2 * math.pi * r / 0.74)
        for i in range(n):
            if rnd.rand() < 0.1:
                continue
            a = lo + (hi - lo) * (i + 0.5 + rnd.uniform(-0.12, 0.12)) / n
            p = way(a, r + rnd.uniform(-0.12, 0.12), DECK + 0.22 + row * 0.72)
            s, who = rnd.uniform(0.88, 1.12), rnd.rand()
            q = Matrix.Translation(p) @ kit.turn(0, 0, a + 180) @ kit.scale(s)  # looks along +x, to the middle
            coat = shade(coats[rnd.randint(len(coats))], rnd.uniform(0.8, 1.2))
            m.add_raw([(0.13, 0.17, 0.0), (0.12, 0.19, 0.35), (0.09, 0.2, 0.62), (0.05, 0.08, 0.72)], q, coat, who)
            bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.135)
            m.add(bm, 'Crowd', skins[rnd.randint(5)], q @ Matrix.Translation((0.02, 0, 0.85)), alpha=who, smooth=80)
            if rnd.rand() < 0.7:
                bm = bmesh.new(); bmesh.ops.create_icosphere(bm, subdivisions=1, radius=0.142)
                m.add(bm, 'Crowd', ['#1c1613', '#3a2618', '#6b4a24', '#15151a', coats[rnd.randint(11)]][rnd.randint(5)], q @ Matrix.Translation((-0.025, 0, 0.90)) @ kit.scale(1, 1, 0.85), alpha=who, smooth=80)
            up = rnd.rand() < 0.35
            for side in (-1, 1):  # arms, some of them up
                b = Vector((0.12, 0.34 * side, 0.98)) if up else Vector((0.22, 0.16 * side, 0.30))
                m.tube([(0, 0.2 * side, 0.60), tuple((Vector((0, 0.2 * side, 0.60)) + b) / 2 + Vector((0, 0.05 * side, 0))), tuple(b)], [0.055, 0.05, 0.04], 'Crowd', coat, seg=4, m=q, alpha=who)
    return m


def add_raw(self, rings, q, col, who):
    """A body: (deep, wide, height) from the bottom up, six sides."""
    bm = bmesh.new()
    rows = [[bm.verts.new((x * math.cos(a), y * math.sin(a), z)) for a in (i * math.pi / 3 for i in range(6))] for x, y, z in rings]
    for a, b in zip(rows, rows[1:]):
        for i in range(6):
            bm.faces.new((a[i], a[(i + 1) % 6], b[(i + 1) % 6], b[i]))
    bm.faces.new(rows[-1])
    self.add(bm, 'Crowd', col, q, alpha=who, smooth=80)


Piece.add_raw = add_raw
STAGE = {'Dish': Dish, 'Hall': Hall, 'Crowd': Crowd}
