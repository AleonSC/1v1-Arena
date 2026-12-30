"""The table in the garage that flips over: pool, air hockey, foosball. The lamp over it, and what moves about on it: balls, cues, a puck, the mallets, and the rods with their men.

The game goes by the same numbers: Pool.cs, TableHockey.cs, TableFoosball.cs and Axle.cs. The table stands on z = 0 in the middle of itself, its long side along x. It hangs on an axle between two feet,
and a half of it is a game with the upper half of the frame round it: any two of them fit back to back.

    python3 pooltable.py      Pool.fbx: whatever moves about on it. The table and the lamp are part of the garage: see garage.py.
"""
from base import *

HL, HW, BALL = 0.99, 0.495, 0.0286          # half the cloth between the cushions, a ball
CUT, SIDE = 0.085, 0.066                    # how far from the corner a cushion ends, half the way into a side pocket
CORNER, MIDDLE = (HL + 0.022, HW + 0.022, 0.062), (0.0, HW + 0.043, 0.057)  # where the holes are, and how big
CUSHION, RAIL, HIGH = 0.052, 0.098, 0.74    # how deep, how wide, and how high the cloth is
OUTX, OUTY = HL + CUSHION + RAIL, HW + CUSHION + RAIL
MID = HIGH - 0.15        # the axle: what's above it is a half
AX = OUTX + 0.045        # where the posts are, at either end
INX, INY, GOAL = HL + CUSHION, HW + CUSHION, 0.18  # inside the rails, and half as wide as hockey's goals
PUCK, MALLET = 0.038, 0.049
PITCH, SIDES, FGOAL, FBALL = 0.93, 0.46, 0.115, 0.021   # foosball: half the pitch, half a goal, the ball
LOW, ROD, LEG, APART = HIGH - 0.100, HIGH + 0.014, 0.106, 0.232  # how high the pitch and the rods are, how far a foot is below them, and from one rod to the next
RODS = {1: (-3.5, 0.0, 0.16), 2: (-2.5, 0.42, 0.23), 5: (-0.5, 0.17, 0.10), 3: (1.5, 0.28, 0.16)}  # of whoever has their goal at the left, by how many men are on them: where, how far apart they are, and how far it slides
TEAM = '#2f6fd6', '#d03a30'
WOOD, DARK = '#5a371f', '#3a2417'
HOLES = [(sx * CORNER[0], sy * CORNER[1], CORNER[2]) for sx in (-1, 1) for sy in (-1, 1)] + [(0, sy * MIDDLE[1], MIDDLE[2]) for sy in (-1, 1)]


def cushions():
    """The six of them, as corners anticlockwise."""
    c, s = math.cos, math.sin; a, b = math.radians(52), math.radians(76); d = CUSHION; out = []
    for sy in (-1, 1):
        for sx in (-1, 1):  # from a corner to a side pocket
            q = [(HL - CUT, HW), (HL - CUT + d * c(a) / s(a), HW + d), (SIDE - d * c(b) / s(b), HW + d), (SIDE, HW)]
            out.append([(sx * x, sy * y) for x, y in q])
    for sx in (-1, 1): q = [(HL, HW - CUT), (HL + d, HW - CUT + d * c(a) / s(a)), (HL + d, -HW + CUT - d * c(a) / s(a)), (HL, -HW + CUT)]; out.append([(sx * x, y) for x, y in q])
    return [q if sum(p[0] * r[1] - r[0] * p[1] for p, r in zip(q, q[1:] + q[:1])) > 0 else q[::-1] for q in out]


def drilled(outline, z0, z1, more=0.0, inner=None, bevel=0.0):
    """A flat shape with the pockets cut out of it, and a hole in the middle if there's one."""
    def solid(q, a, b):
        bm = bmesh.new(); f = bm.faces.new([bm.verts.new((x, y, a)) for x, y in q]); up = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, 0, b - a), verts=[v for v in up['geom'] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('s'); bm.to_mesh(me); bm.free(); return kit.temp(me)
    ob = solid(outline, z0, z1); cut = [solid([(x + (r + more) * math.cos(k * math.tau / 40), y + (r + more) * math.sin(k * math.tau / 40)) for k in range(40)], z0 - 0.1, z1 + 0.1) for x, y, r in HOLES]
    if inner: cut.append(solid(inner, z0 - 0.1, z1 + 0.1))
    for c in cut: k = ob.modifiers.new('b', 'BOOLEAN'); k.operation, k.object, k.solver = 'DIFFERENCE', c, 'EXACT'
    if bevel: k = ob.modifiers.new('r', 'BEVEL'); k.width, k.segments, k.limit_method, k.angle_limit = bevel, 2, 'ANGLE', math.radians(50)
    me = kit.evaluated(ob); [bpy.data.objects.remove(c) for c in cut]; return me


R = lambda x, y: [(-x, -y), (x, -y), (x, y), (-x, y)]


def frame(m, rails=True):
    """The rails and the apron below them, down to the middle."""
    from props import rounded
    if rails: m.add_mesh(ringed(rounded(2 * OUTX, 2 * OUTY, 0.075, 8), R(INX, INY), HIGH - 0.055, HIGH + 0.045, 0.006), 'Panel', WOOD, smooth=45)
    m.add_mesh(ringed(rounded(2 * OUTX - 0.05, 2 * OUTY - 0.05, 0.055, 8), R(INX + 0.05, INY + 0.05), MID, HIGH - 0.054), 'Panel', shade(WOOD, 0.86), smooth=45)
    for s in (-1, 1):
        for x in (-0.56, 0.56): m.box((x, s * (OUTY - 0.026), HIGH - 0.103), (0.86, 0.012, 0.062), 'Panel', DARK, bevel=0.005)
        for y in (-0.36, 0.36): m.box((s * (OUTX - 0.026), y, HIGH - 0.103), (0.012, 0.30, 0.062), 'Panel', DARK, bevel=0.005)
    m.box((0, 0, MID + 0.012), (2 * INX, 2 * INY, 0.02), 'Panel', BLACK)


def ringed(outline, inner, z0, z1, bevel=0.0, holes=()):
    """A flat shape with a hole in the middle, and others: each its corners, and from where to where up."""
    def solid(q, a, b):
        bm = bmesh.new(); f = bm.faces.new([bm.verts.new((x, y, a)) for x, y in q]); up = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, 0, b - a), verts=[v for v in up['geom'] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('s'); bm.to_mesh(me); bm.free(); return kit.temp(me)
    ob = solid(outline, z0, z1); cut = [solid(inner, z0 - 0.1, z1 + 0.1)] + [solid(*h) for h in holes]
    for c in cut: k = ob.modifiers.new('b', 'BOOLEAN'); k.operation, k.object, k.solver = 'DIFFERENCE', c, 'EXACT'
    if bevel: k = ob.modifiers.new('r', 'BEVEL'); k.width, k.segments, k.limit_method, k.angle_limit = bevel, 2, 'ANGLE', math.radians(50)
    me = kit.evaluated(ob); [bpy.data.objects.remove(c) for c in cut]; return me


def PoolTop(cloth='#164a86', wood=WOOD):
    from props import rounded
    m = Model('PoolTop')
    m.add_mesh(drilled(R(HL + 0.058, HW + 0.058), HIGH - 0.03, HIGH), 'Felt', cloth, smooth=20)
    for q in cushions(): m.slab(q, 0.041, 'Felt', shade(cloth, 1.08), m=move(0, 0, HIGH - 0.002), bevel=0.006)
    m.add_mesh(drilled(rounded(2 * OUTX, 2 * OUTY, 0.075, 8), HIGH - 0.055, HIGH + 0.045, 0.004, R(HL + CUSHION - 0.002, HW + CUSHION - 0.002), 0.006), 'Panel', wood, smooth=45)
    for x, y, r in HOLES:  # leather round them, and a bucket below
        a0 = math.atan2(y, x) if x else math.copysign(math.pi / 2, y); span = math.radians(134 if x else 88); n = 22; bm = bmesh.new(); rows = []
        for k in range(n + 1):
            a = a0 - span + 2 * span * k / n; rows.append([bm.verts.new((x + q * math.cos(a), y + q * math.sin(a), HIGH + h)) for q, h in ((r + 0.004, -0.11), (r - 0.002, -0.02), (r, 0.040), (r + 0.006, 0.0495), (r + 0.017, 0.0495), (r + 0.021, 0.0445))])
        for p, q in zip(rows, rows[1:]):
            for i in range(5): bm.faces.new((p[i], q[i], q[i + 1], p[i + 1]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Rubber', '#241a16', smooth=70)
        m.lathe([(r + 0.006, -0.02), (r + 0.006, -0.10), (r * 0.7, -0.125), (0, -0.13)], 'Rubber', '#0b0908', c=(x, y, HIGH), seg=32, caps=False); m.lathe([(0, -0.14), (r * 0.75, -0.135), (r + 0.010, -0.10), (r + 0.010, -0.02)], 'Rubber', '#241a16', c=(x, y, HIGH), seg=32, caps=False)
    for k in (-3, -2, -1, 1, 2, 3):  # diamonds
        for s in (-1, 1): m.cyl((k * HL / 4, s * (HW + CUSHION + 0.055), HIGH + 0.0455), 0.0065, 0.002, 'Paint', WHITE, seg=4)
    for k in (-1, 0, 1):
        for s in (-1, 1): m.cyl((s * (HL + CUSHION + 0.055), k * HW / 2, HIGH + 0.0455), 0.0065, 0.002, 'Paint', WHITE, seg=4)
    m.cyl((HL / 2, 0, HIGH + 0.0006), 0.007, 0.001, 'Paint', WHITE, seg=16); m.box((-HL / 2, 0, HIGH + 0.0004), (0.003, 2 * HW, 0.0006), 'Paint', shade(cloth, 1.9), smooth=1)
    frame(m, False)
    for x, y, a in ((0.42, HW + CUSHION + 0.055, 12), (-0.62, -HW - CUSHION - 0.052, -20)): m.box((x, y, HIGH + 0.057), (0.024, 0.024, 0.022), 'Paint', '#2f6fc0', bevel=0.002, rot=(0, 0, a)); m.cyl((x, y, HIGH + 0.0685), 0.0085, 0.001, 'Paint', '#8fb8e8', seg=16)
    return m


def HockeyTop(ice='#6b8191', red='#a81c17', blue='#12307c'):
    from props import rounded
    m = Model('HockeyTop'); z = HIGH + 0.0006
    m.add_mesh(ringed(rounded(2 * OUTX, 2 * OUTY, 0.075, 8), R(INX, INY), HIGH - 0.055, HIGH + 0.045, 0.006, [(R(INX + 0.07, GOAL), HIGH - 0.2, HIGH + 0.030)]), 'Panel', WOOD, smooth=45); frame(m, False)
    m.box((0, 0, HIGH - 0.015), (2 * INX, 2 * INY, 0.03), 'Gloss', ice)
    def ring(x, y, r, w, col, a0=0.0, a1=360.0, n=72):
        q = [math.radians(a0 + (a1 - a0) * i / n) for i in range(n + 1)]; bm = bmesh.new(); A, B = [[bm.verts.new((x + k * math.cos(a), y + k * math.sin(a), z)) for a in q] for k in (r - w / 2, r + w / 2)]
        for i in range(n): bm.faces.new((A[i], B[i], B[i + 1], A[i + 1]))
        bm.normal_update(); m.add(bm, 'Gloss', col, smooth=0)
    line = lambda x, w, col: m.quad([(x - w / 2, -INY + 0.006, z), (x + w / 2, -INY + 0.006, z), (x + w / 2, INY - 0.006, z), (x - w / 2, INY - 0.006, z)], 'Gloss', col)
    line(0, 0.016, red); [line(s * 0.36, 0.022, blue) for s in (-1, 1)]; ring(0, 0, 0.17, 0.010, blue); m.cyl((0, 0, z), 0.020, 0.0012, 'Gloss', blue, seg=32)
    for s in (-1, 1):
        ring(s * INX, 0, 0.27, 0.010, red, 90 if s > 0 else -90, 270 if s > 0 else 90, 48)
        for t in (-1, 1): ring(s * 0.70, t * 0.29, 0.095, 0.008, red); m.cyl((s * 0.70, t * 0.29, z), 0.016, 0.0012, 'Gloss', red, seg=24)
        # The goal: black inside, with a steel lip.
        m.box((s * (INX + 0.034), 0, HIGH - 0.03), (0.07, 2 * GOAL, 0.004), 'Paint', '#08080a'); m.box((s * (INX + 0.069), 0, HIGH), (0.004, 2 * GOAL, 0.062), 'Paint', '#08080a'); m.box((s * (INX - 0.001), 0, HIGH + 0.0385), (0.005, 2 * GOAL + 0.03, 0.013), 'Steel', '#c9ced2', bevel=0.001)
        m.box((0, s * (INY - 0.003), HIGH + 0.018), (2 * INX, 0.006, 0.036), 'Steel', '#c9ced2', bevel=0.0015); [m.box((s * (INX - 0.003), t * (GOAL + (INY - GOAL) / 2), HIGH + 0.018), (0.006, INY - GOAL, 0.036), 'Steel', '#c9ced2', bevel=0.0015) for t in (-1, 1)]
    k = 0.052; bm = bmesh.new()  # where the air comes out
    for i in range(-int(INX / k), int(INX / k) + 1):
        for j in range(-int(INY / k), int(INY / k) + 1): bm.faces.new([bm.verts.new((i * k + 0.0022 * math.cos(a), j * k + 0.0022 * math.sin(a), z + 0.0004)) for a in (q * math.tau / 6 for q in range(6))])
    m.add(bm, 'Paint', '#46545e', smooth=0); return m



def FoosballTop(felt='#2c7440', chalk='#cfdccb', wall='#958f7c'):
    from props import rounded
    m = Model('FoosballTop'); z, top = LOW + 0.0006, HIGH + 0.034; frame(m)
    m.box((0, 0, LOW - 0.010), (2 * INX, 2 * INY, 0.020), 'Felt', felt)
    for s in (-1, 1):
        m.box((0, s * (SIDES + INY) / 2, (LOW + top) / 2), (2 * INX, INY - SIDES, top - LOW), 'Paint', wall, bevel=0.003)
        for t in (-1, 1): m.box((s * (PITCH + INX) / 2, t * (FGOAL + SIDES) / 2, (LOW + top) / 2), (INX - PITCH, SIDES - FGOAL, top - LOW), 'Paint', wall, bevel=0.003)
        m.box((s * (PITCH + INX) / 2, 0, (LOW + 0.066 + top) / 2), (INX - PITCH, 2 * FGOAL + 0.004, top - LOW - 0.066), 'Paint', wall, bevel=0.003)
        # The goal: black inside, with a frame round it in the colour of whoever has to keep it.
        m.box((s * (PITCH + 0.050), 0, LOW + 0.001), (0.098, 2 * FGOAL, 0.003), 'Paint', '#08080a'); m.box((s * (PITCH + 0.100), 0, LOW + 0.034), (0.004, 2 * FGOAL, 0.066), 'Paint', '#08080a'); col = TEAM[s > 0]
        m.box((s * (PITCH - 0.001), 0, LOW + 0.071), (0.006, 2 * FGOAL + 0.024, 0.011), 'Gloss', col, bevel=0.0015); [m.box((s * (PITCH - 0.001), t * (FGOAL + 0.006), LOW + 0.033), (0.006, 0.012, 0.066), 'Gloss', col, bevel=0.0015) for t in (-1, 1)]
    def line(x0, x1, y0, y1): m.quad([(x0, y0, z), (x1, y0, z), (x1, y1, z), (x0, y1, z)], 'Felt', chalk)
    def ring(x, r, w, a0=0.0, a1=360.0, n=72):
        q = [math.radians(a0 + (a1 - a0) * i / n) for i in range(n + 1)]; bm = bmesh.new(); A, B = [[bm.verts.new((x + k * math.cos(a), k * math.sin(a), z)) for a in q] for k in (r - w / 2, r + w / 2)]
        for i in range(n): bm.faces.new((A[i], B[i], B[i + 1], A[i + 1]))
        bm.normal_update(); m.add(bm, 'Felt', chalk, smooth=0)
    line(-0.003, 0.003, -SIDES, SIDES); ring(0, 0.15, 0.006); m.cyl((0, 0, z), 0.010, 0.0012, 'Felt', chalk, seg=24)
    for s in (-1, 1):
        a, b = sorted((s * (PITCH - 0.215), s * (PITCH - 0.221))); line(a, b, -0.25, 0.25); [line(min(s * PITCH, s * (PITCH - 0.215)), max(s * PITCH, s * (PITCH - 0.215)), t * 0.247 - 0.003, t * 0.247 + 0.003) for t in (-1, 1)]; ring(s * (PITCH - 0.215), 0.075, 0.006, 90 if s > 0 else -90, 270 if s > 0 else 90, 36)
    for n, (at, _, _) in RODS.items():  # what stays where it is: the men and the handles go to and fro on it
        for s in (-1, 1):
            x = s * -at * APART; m.cyl((x, 0, ROD), 0.0062, 2 * OUTY + 0.012, 'Steel', '#c9ced2', rot=(90, 0, 0), seg=14)
            for t in (-1, 1): m.cyl((x, t * (OUTY + 0.002), ROD), 0.0165, 0.010, 'Rubber', '#241f1c', rot=(90, 0, 0), seg=20, bevel=0.002); m.cyl((x, t * (SIDES - 0.001), ROD), 0.0150, 0.006, 'Rubber', '#241f1c', rot=(90, 0, 0), seg=20)
    for s in (-1, 1):  # what the beads are on that count the goals
        m.cyl((s * (OUTX - 0.047), 0, HIGH + 0.070), 0.0030, 0.33, 'Steel', '#c9ced2', rot=(90, 0, 0), seg=10); [m.cyl((s * (OUTX - 0.047), t * 0.165, HIGH + 0.058), 0.0060, 0.032, 'Steel', '#c9ced2', seg=12, bevel=0.0015) for t in (-1, 1)]
    return m


def Rod(n, col):
    """One of whoever stands at y below 0, in the middle of itself: its men look along x."""
    m = Model('Rod'); _, apart, slides = RODS[n]; q = OUTY + 0.016 + slides; dark = shade(col, 0.72)
    m.cyl((0, (apart * (n - 1) / 2 + 0.022 - q) / 2, 0), 0.0076, q + apart * (n - 1) / 2 + 0.022, 'Steel', '#c9ced2', rot=(90, 0, 0), seg=16)
    m.lathe([(0, 0), (0.0120, 0), (0.0150, 0.004), (0.0138, 0.022), (0.0150, 0.044), (0.0142, 0.066), (0.0165, 0.080), (0.0130, 0.086), (0, 0.086)], 'Rubber', '#1c1b1d', c=(0, -q, 0), rot=(90, 0, 0), seg=22)
    m.cyl((0, -q - 0.083, 0), 0.0168, 0.007, 'Gloss', col, rot=(90, 0, 0), seg=22, bevel=0.002)
    for k in range(n):
        y = (k - (n - 1) / 2) * apart; keep, m.place = m.place, m.place @ move(0, y, 0)
        m.box((0, 0, 0.004), (0.030, 0.044, 0.050), 'Gloss', col, bevel=0.009); m.box((0, 0, -0.026), (0.026, 0.038, 0.018), 'Gloss', '#efe9da', bevel=0.006)
        for t in (-1, 1): m.box((0.001, t * 0.0245, 0.004), (0.016, 0.009, 0.036), 'Gloss', dark, bevel=0.004)
        m.ball((0.001, 0, 0.046), 0.0165, 'Gloss', '#e2ab7f', seg=18); m.ball((-0.0035, 0, 0.0505), 0.0160, 'Gloss', '#3a2417', seg=16)
        m.box((0, 0, -0.060), (0.017, 0.028, 0.056), 'Gloss', '#e2ab7f', bevel=0.005); m.box((0, 0, -0.077), (0.019, 0.030, 0.018), 'Gloss', col, bevel=0.004); m.box((0.001, 0, -LEG + 0.010), (0.026, 0.038, 0.020), 'Gloss', '#17171a', bevel=0.004); m.place = keep
    return m


def Kicked():
    """The ball they play with: cork, with a few dark patches that show how it rolls."""
    m = Model('Kicked'); m.ball((0, 0, 0), FBALL, 'Gloss', '#f1ead6', seg=28)
    for q in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)): dot(m, Vector(q), 0.0058, '#26262b', FBALL)
    return m


def Bead(col): m = Model('Bead'); m.lathe([(0.0032, -0.0085), (0.0105, -0.0065), (0.0125, 0), (0.0105, 0.0065), (0.0032, 0.0085)], 'Gloss', col, rot=(90, 0, 0), seg=20, caps=False); return m


def Feet():
    """What the axle hangs between. They stay where they are."""
    m = Model('Feet')
    for s in (-1, 1):
        m.box((s * AX, 0, 0.050), (0.075, 0.92, 0.075), 'Panel', WOOD, bevel=0.012); m.box((s * AX, 0, 0.24), (0.030, 0.52, 0.11), 'Panel', DARK, bevel=0.006)
        for t in (-1, 1): m.box((s * AX, t * 0.40, 0.012), (0.090, 0.11, 0.024), 'Rubber', '#17171a', bevel=0.004); m.box((s * AX, t * 0.26, 0.270), (0.055, 0.090, 0.38), 'Panel', WOOD, bevel=0.009); m.box((s * AX, t * 0.26, 0.455), (0.063, 0.100, 0.022), 'Steel', BRASS, bevel=0.004)
    return m


def Yoke():
    """What goes up with the table: the beams with the axle in them, on their rods."""
    m = Model('Yoke')
    for s in (-1, 1):
        m.box((s * AX, 0, MID), (0.050, 0.66, 0.125), 'Panel', WOOD, bevel=0.011); [m.cyl((s * AX, t * 0.26, MID - 0.21), 0.020, 0.32, 'Steel', '#c9ced2', seg=20) for t in (-1, 1)]
        m.cyl((s * (AX + 0.029), 0, MID), 0.055, 0.012, 'Steel', BRASS, rot=(0, 90, 0), seg=36, bevel=0.003); m.cyl((s * (OUTX + 0.005), 0, MID), 0.040, 0.05, 'Steel', BRASS, rot=(0, 90, 0), seg=28)
        for k in range(6): a = k * math.tau / 6; m.cyl((s * (AX + 0.036), 0.038 * math.cos(a), MID + 0.038 * math.sin(a)), 0.006, 0.005, 'Steel', '#6d5224', rot=(0, 90, 0), seg=6)
    return m


def Lamp(shades, low=1.60, tall=TALL, metal=BRASS):
    """Three shades on a bar, along x. Its bulbs are at low + 0.05."""
    m = Model('PoolLamp'); y = low + 0.215; m.tube([(-0.80, 0, y), (0.80, 0, y)], 0.013, 'Steel', metal, seg=14)
    for s in (-1, 1): m.ball((s * 0.815, 0, y), 0.024, 'Steel', metal, seg=16); m.tube([(s * 0.46, 0, y), (s * 0.46, 0, tall - 0.01)], 0.006, 'Steel', metal, seg=8); m.cyl((s * 0.46, 0, tall - 0.012), 0.045, 0.024, 'Steel', metal, seg=24, bevel=0.005)
    for k in (-1, 0, 1):
        x = k * 0.62; m.lathe([(0.165, 0), (0.160, 0.012), (0.120, 0.095), (0.052, 0.148), (0.030, 0.155), (0.030, 0.185)], 'Gloss', shades[(k + 1) % len(shades)], c=(x, 0, low), seg=44, caps=False)
        m.lathe([(0.030, 0.150), (0.050, 0.143), (0.117, 0.091), (0.156, 0.010), (0.165, 0)], 'Paint', '#fff0cf', c=(x, 0, low), seg=44, caps=False); m.cyl((x, 0, low + 0.200), 0.020, 0.045, 'Steel', metal, seg=18)
        m.ring((x, 0, low + 0.001), 0.1635, 0.0045, 'Steel', metal, seg=44, sides=6); m.ball((x, 0, low + 0.062), 0.042, 'Glow', '#ffe6b4', seg=20, alpha=0.25)
    return m


COLOURS = ['#f3efe4', '#f0b429', '#2456b0', '#c8322c', '#5b2f8f', '#e0701f', '#1f7a48', '#7a2030', '#17171a']  # the cue ball, and 1 to 8. 9 to 15 are striped in those of 1 to 7
LONG = 1.31  # a cue: PoolTable.CueLong


def Ball(n):
    """Number n, 0 is the one you hit. Its stripe runs round its z axis, its numbers are at both ends of x."""
    m = Model(f'Ball{n}'); m.part = f'Ball{n}'; ivory = COLOURS[0]
    if n == 0:  # a few red dots: that way you see it spin
        m.ball((0, 0, 0), BALL, 'Gloss', ivory, seg=32)
        for q in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1)): dot(m, Vector(q), 0.0040, '#c8322c')
        return m
    col = COLOURS[n if n < 9 else n - 8]
    if n < 9: m.ball((0, 0, 0), BALL, 'Gloss', col, seg=32)
    else:
        a = math.radians(33); ring_ = lambda lo, hi, k: [(BALL * math.cos(lo + (hi - lo) * i / k), BALL * math.sin(lo + (hi - lo) * i / k)) for i in range(k + 1)]
        m.lathe(ring_(-a, a, 8), 'Gloss', col, seg=32, caps=False); m.lathe(ring_(a, math.pi / 2, 7)[:-1] + [(0, BALL)], 'Gloss', ivory, seg=32, caps=False); m.lathe([(0, -BALL)] + ring_(-math.pi / 2, -a, 7)[1:], 'Gloss', ivory, seg=32, caps=False)
    for s in (-1, 1): dot(m, Vector((s, 0, 0)), 0.0125, ivory); m.text(str(n), (s * (BALL + 0.0002), 0, -0.0001), 0.0150 if n < 10 else 0.0125, 'Paint', INK, 0.0002, rot=(90, 0, 90 * s), fine=3)
    return m


def dot(m, way, r, col, size=BALL):
    """A round spot on a ball, as bent as it is."""
    a = math.asin(r / size); q = Vector((0, 0, 1)).rotation_difference(way).to_matrix().to_4x4(); up = size + 0.00012; bm = bmesh.new(); top = bm.verts.new((0, 0, up)); rows = [[bm.verts.new((up * math.sin(a * j / 3) * math.cos(i * math.tau / 24), up * math.sin(a * j / 3) * math.sin(i * math.tau / 24), up * math.cos(a * j / 3))) for i in range(24)] for j in (1, 2, 3)]
    for i in range(24):
        bm.faces.new((top, rows[0][i], rows[0][(i + 1) % 24]))
        for a_, b in zip(rows, rows[1:]): bm.faces.new((a_[i], b[i], b[(i + 1) % 24], a_[(i + 1) % 24]))
    m.add(bm, 'Gloss', col, m=q, smooth=80)


def cue(m, a, b, col='#4e2f1d'):
    """From its butt a to its tip b."""
    a, b = Vector(a), Vector(b); at_ = lambda t: a.lerp(b, t)
    m.tube([at_(0), at_(0.02)], 0.0145, 'Rubber', INK, seg=12); m.tube([at_(0.02), at_(0.24)], [0.0142, 0.0128], 'Panel', col, seg=12); m.tube([at_(0.24), at_(0.40)], [0.0129, 0.0118], 'Cloth', '#2b2b33', seg=12); m.tube([at_(0.40), at_(0.50)], [0.0118, 0.0108], 'Panel', col, seg=12); m.tube([at_(0.50), at_(0.985)], [0.0106, 0.0064], 'Panel', '#d9b27a', seg=12); m.tube([at_(0.985), at_(0.997)], 0.0064, 'Paint', WHITE, seg=12); m.tube([at_(0.997), at_(1)], 0.0060, 'Paint', '#2f6fc0', seg=12)


def Puck():
    m = Model('Puck'); m.lathe([(0, 0.0005), (PUCK - 0.001, 0.0005), (PUCK, 0.002), (PUCK, 0.008), (PUCK - 0.002, 0.0095), (PUCK * 0.72, 0.0095), (PUCK * 0.68, 0.0085), (0, 0.0085)], 'Gloss', '#d8302a', seg=48)
    for k in range(3): m.box((PUCK * 0.42 * math.cos(k * math.tau / 3), PUCK * 0.42 * math.sin(k * math.tau / 3), 0.0086), (0.010, 0.0035, 0.0006), 'Paint', '#f2c9c2', rot=(0, 0, k * 120))  # that way you see it spin
    return m


def Mallet(col):
    m = Model('Mallet'); q = MALLET; m.lathe([(0, 0.001), (q - 0.002, 0.001), (q, 0.004), (q, 0.020), (q - 0.004, 0.026), (q * 0.80, 0.027), (q * 0.68, 0.020), (q * 0.42, 0.018), (q * 0.36, 0.026), (q * 0.33, 0.048), (q * 0.40, 0.058), (q * 0.34, 0.068), (q * 0.16, 0.073), (0, 0.074)], 'Gloss', col, seg=48); return m


def Pool():
    """Each in a part of its own, in the middle of itself: the puck and the mallets on the ice, a rod where its men hang. A cue's tip is at the middle, and it points where a model looks."""
    m = Model('Pool'); m.merge(Puck(), Matrix.Identity(4), part='Puck')
    for k, col in enumerate(('#2f6fd6', '#f0b429')): m.merge(Mallet(col), Matrix.Identity(4), part=f'Mallet{k}')
    for k, col in enumerate(TEAM): [m.merge(Rod(n, col), Matrix.Identity(4), part=f'Rod{k}{n}') for n in RODS]; [m.merge(Bead(col), Matrix.Identity(4), part=f'Bead{k}{i}') for i in range(5)]
    m.merge(Kicked(), Matrix.Identity(4), part='Kicked')
    for n in range(16): m.merge(Ball(n), Matrix.Identity(4), part=f'Ball{n}')
    for k, col in enumerate(('#7a2f2a', '#24508a')): c = Model('Cue'); cue(c, (0, LONG, 0), (0, 0, 0), col); m.merge(c, Matrix.Identity(4), part=f'Cue{k}')
    return m


if __name__ == '__main__':
    kit.clear(); root, made = Pool().objects(); kit.export('Pool', [root] + made); print('Pool.fbx', os.path.getsize(os.path.join(OUT, 'Pool.fbx')) >> 10, 'KB', sum(len(o.data.polygons) for o in made), 'faces', sorted(o.name for o in made)[:6])
