"""What the fighters hold, their hands, and the dummies."""
from base import *
from kit import Model
import people  # Heist's: ../Heist/people.py

PALM, PALM_UP, SHIELD_PALM = 0.1, 0.022, 0.155  # Pose in Fighter.cs has the same


def Knife():
    """A big combat knife. The origin is the middle of the grip; the blade points forward (-y), its edge down."""
    m = Model('Knife')
    m.part = 'Blade'
    # Along the blade: how far, the back, the edge, where the grind starts, half as thick as.
    tip = 0.3
    rows = [(0.064, 0.0185, -0.0165, 0.003, 0.0033), (0.074, 0.0185, -0.0165, 0.003, 0.0033), (0.08, 0.0185, -0.0195, -0.001, 0.0033), (0.14, 0.0185, -0.0205, -0.001, 0.0032), (0.19, 0.0182, -0.0215, -0.001, 0.0031),
            (0.22, 0.0165, -0.0213, -0.0012, 0.003), (0.245, 0.0105, -0.0188, -0.002, 0.0027), (0.268, 0.0045, -0.0145, -0.003, 0.0021), (0.287, 0.0, -0.0085, -0.0036, 0.0012), (tip, -0.0035, -0.0045, -0.004, 0.0002)]
    bm = kit.bmesh.new()
    rings = []
    for y, back, edge, grind, t in rows:
        top = back - min(0.004, (back - grind) * 0.4)
        rings.append([bm.verts.new(p) for p in ((-t * 0.55, -y, back), (-t, -y, top), (-t, -y, grind), (0, -y, edge), (t, -y, grind), (t, -y, top), (t * 0.55, -y, back))])
    for a, b in zip(rings, rings[1:]):
        for i in range(7):
            bm.faces.new((a[i], a[(i + 1) % 7], b[(i + 1) % 7], b[i]))
    bm.faces.new(rings[0]); bm.faces.new(list(reversed(rings[-1])))
    kit.bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, 'Steel', '#c4c8ce', smooth=12)
    # A groove down each side, and the teeth on the back.
    for s in (-1, 1):
        m.tube([(s * 0.0031, -0.085, 0.0095), (s * 0.0031, -0.2, 0.0088)], 0.0024, 'Steel', '#6b6f75', seg=8, flat=0.3)
    for i in range(9):
        m.box((0, -0.088 - i * 0.0085, 0.0195), (0.0056, 0.0035, 0.006), 'Steel', '#7d8187', rot=(38, 0, 0))
    m.part = 'Grip'
    # The guard.
    m.slab([(-0.0095, -0.029), (0.0095, -0.029), (0.012, -0.02), (0.012, 0.022), (0.0095, 0.03), (-0.0095, 0.03), (-0.012, 0.022), (-0.012, -0.02)], 0.0075, 'Steel', '#4d5157', at((0, -0.0575, 0), (90, 0, 0)), 0.002)
    # The handle: rings of leather, waisted in the middle.
    n = 13
    for i in range(n):
        y = 0.052 - (i + 0.5) * (0.108 / n)
        bulge = 1 + 0.09 * math.cos((i / (n - 1) - 0.5) * 2 * math.pi) * -1 + (0.05 if i in (0, n - 1) else 0)
        m.lathe([(0.0128 * bulge, 0), (0.0148 * bulge, 0.0014), (0.0148 * bulge, 0.108 / n - 0.0014), (0.0128 * bulge, 0.108 / n)], 'Rubber', '#1d1f22' if i % 6 != 3 else '#f2b705', (0, y + 0.108 / n / 2, 0), rot=(90, 0, 0), seg=18, size=(0.82, 1.12, 1), smooth=40)
    m.lathe([(0.012, 0), (0.016, 0.002), (0.0165, 0.011), (0.012, 0.0145), (0.004, 0.0155)], 'Steel', '#4d5157', (0, 0.052, 0), rot=(-90, 0, 0), seg=20, size=(0.85, 1.15, 1))
    return m


def Shield():
    """The little round shield. The origin is the middle of its front, which looks forward (-y); the hand is behind the dome."""
    m = Model('Shield')
    R = 0.165
    m.part = 'Face'
    # A slightly dished plate, painted in quarters like everything in the lab.
    n = 48
    for q in range(4):
        bm = kit.bmesh.new()
        rows = []
        for r, y in ((0.062, 0.004), (0.1, 0.006), (0.135, 0.011), (0.149, 0.0145)):
            rows.append([bm.verts.new((math.cos(a) * r, y, math.sin(a) * r)) for a in (math.pi / 2 * (q + i / (n // 4)) for i in range(n // 4 + 1))])
        for a, b in zip(rows, rows[1:]):
            for i in range(len(a) - 1):
                bm.faces.new((a[i], b[i], b[i + 1], a[i + 1]))
        for f in bm.faces:
            f.normal_update()
            if f.normal.y > 0: f.normal_flip()
        m.add(bm, 'Paint', YELLOW if q % 2 else BLACK)
    # Back plate and rim.
    m.lathe([(0.056, 0.012), (0.1, 0.0135), (0.135, 0.0185), (0.15, 0.022)], 'Paint', '#3a3e44', rot=(-90, 0, 0), seg=n, caps=False)
    m.ring((0, 0.0175, 0), 0.155, 0.0095, 'Rubber', '#ffffff', seg=56, sides=10, rot=(90, 0, 0), alpha=1)
    for i in range(12):
        a = (i + 0.5) * math.pi / 6
        m.ball((math.cos(a) * 0.141, 0.011, math.sin(a) * 0.141), (0.0042, 0.0032, 0.0042), 'Steel', STEEL, seg=10)
    # The dome the knuckles sit in.
    m.lathe([(0.07, 0), (0.0705, 0.004), (0.064, 0.007), (0.06, 0.014), (0.05, 0.026), (0.034, 0.034), (0.015, 0.0375), (0, 0.038)], 'Steel', '#9ea3a9', (0, 0.0065, 0), rot=(90, 0, 0), seg=40)
    m.lathe([(0.053, 0.0), (0.046, 0.014), (0.03, 0.023), (0, 0.027)], 'Paint', '#1c1e21', (0, 0.008, 0), rot=(90, 0, 0), seg=32, caps=False)
    m.ring((0, 0.0005, 0), 0.068, 0.0035, 'Steel', '#6b6f75', seg=40, sides=6, rot=(90, 0, 0))
    # The bar to hold it by, across the hollow behind the dome.
    m.part = 'Bar'
    m.tube([(0, 0.02, -0.075), (0, 0.045, -0.062), (0, 0.055, -0.045), (0, 0.055, 0.045), (0, 0.045, 0.062), (0, 0.02, 0.075)], 0.0105, 'Rubber', '#26282c', seg=10, smooth_path=4)
    # Scratches it came with: it has been used before.
    for x, z, a, l in ((0.09, 0.03, 30, 0.05), (0.075, 0.055, 12, 0.03), (-0.1, -0.04, -40, 0.045), (-0.05, 0.1, 70, 0.04), (0.03, -0.11, -15, 0.05), (-0.115, 0.03, 80, 0.03)):
        m.box((x, 0.0062 + (math.hypot(x, z) - 0.1) * 0.1, z), (l, 0.0014, 0.0016), 'Steel', '#c9ccd0', rot=(0, a, 0))
    return m


GLOVE, PAD = '#1b1d20', '#2c2f34'


def fist(s, shield=False):
    """A gloved hand closed round a bar: the knife's grip runs through it from back to front, the shield's from top to bottom.
    The origin is what Pose calls Grip and Boss. s: 1 for the left hand."""
    m = Model('Hand')
    shapes, k = [], 1.1
    if not shield:
        r = 0.0165
        wrist = Vector((0, PALM, -PALM_UP))
        shapes += [(wrist + Vector((0, 0.012, 0)), Vector((s * 0.022, 0.05, -0.008)), 0.031 * k, 0.031 * k), (Vector((s * 0.03, 0.05, 0.003)), Vector((s * 0.031, -0.036, 0.003)), 0.0195 * k, 0.018 * k), (Vector((s * 0.026, 0.045, -0.02)), Vector((s * 0.026, -0.03, -0.019)), 0.0175 * k, 0.016 * k)]
        for i in range(4):
            y = 0.035 - i * 0.0235
            pts = [Vector((math.cos(a) * (r + 0.0115) * s, y, math.sin(a) * (r + 0.0125))) for a in (0.2, -0.9, -2.0, -3.1, -4.0)]
            shapes += [(p, q, 0.0115 * k, 0.0108 * k) for p, q in zip(pts, pts[1:])]
        shapes += [(Vector((s * 0.026, 0.055, 0.014)), Vector((s * 0.012, 0.018, 0.031)), 0.0165 * k, 0.013 * k), (Vector((s * 0.012, 0.018, 0.031)), Vector((s * 0.0, -0.034, 0.0315)), 0.0128 * k, 0.0098 * k)]
        back = [(Vector((s * 0.05, 0.03 - i * 0.0235, 0.004)), 0.0115) for i in range(4)]
    else:
        bar, r = 0.055, 0.0115
        wrist = Vector((0, SHIELD_PALM, 0))
        shapes += [(wrist + Vector((0, 0.012, 0)), Vector((s * 0.016, bar + 0.052, 0.0)), 0.031 * k, 0.031 * k), (Vector((s * 0.022, bar + 0.035, 0.032)), Vector((s * 0.022, bar + 0.035, -0.036)), 0.0195 * k, 0.018 * k)]
        for i in range(4):
            z = 0.036 - i * 0.0235
            pts = [Vector((s * 0.026, bar + 0.03, z)), Vector((s * 0.029, bar - 0.004, z)), Vector((s * 0.008, bar - 0.024, z)), Vector((-s * 0.016, bar - 0.014, z)), Vector((-s * 0.02, bar + 0.01, z))]
            shapes += [(p, q, 0.0113 * k, 0.0104 * k) for p, q in zip(pts, pts[1:])]
        shapes += [(Vector((s * 0.008, bar + 0.055, 0.026)), Vector((-s * 0.016, bar + 0.028, 0.044)), 0.0158 * k, 0.0128 * k), (Vector((-s * 0.016, bar + 0.028, 0.044)), Vector((-s * 0.012, bar - 0.012, 0.05)), 0.0124 * k, 0.0098 * k)]
        back = [(Vector((s * 0.045, bar + 0.012, 0.036 - i * 0.0235)), 0.0115) for i in range(4)]
    m.blob(shapes, 'Glove', GLOVE, 0.0042, 3, 4200)
    for c, r in back:  # hard knuckles
        m.ball(c, (r * 0.75, r, r), 'Vinyl', PAD, seg=12)
    wristband(m, wrist, Vector((0, 1, 0)))
    return m


def wristband(m, w, d):
    rot = [math.degrees(q) for q in d.to_track_quat('Z', 'Y').to_euler()]
    m.lathe([(0.034, -0.03), (0.0385, -0.026), (0.041, 0.006), (0.0405, 0.018), (0.035, 0.032), (0.024, 0.042), (0.01, 0.047), (0, 0.048)], 'Glove', PAD, tuple(w), rot=rot, seg=24)  # round at the end: it bends there
    m.ring(tuple(w - d * 0.012), 0.0385, 0.0042, 'Fabric', '#ffffff', rot=rot, seg=24, sides=6, alpha=1)


def limp(s):
    """A hand that has let go: from the wrist (the origin less PALM) it hangs forward (-y), its back up."""
    m = Model('Hand')
    w = Vector((0, PALM, 0))
    turned = kit.turn(0, 0, 0)
    shapes = people.hand_shapes(w, Vector((0, -1, 0.001)), s, 1.08, 0.38)
    m.blob(shapes, 'Glove', GLOVE, 0.0045, 2, 3600)
    wristband(m, w, Vector((0, 1, 0)))
    return m


def FistKnifeR(): return fist(-1)
def FistKnifeL(): return fist(1)
def FistShield(): return fist(1, True)
def LimpR(): return limp(-1)
def LimpL(): return limp(1)


# ---------------------------------------------------------------- the dummies

def Dummy():
    """A crash dummy hung on a post: it hangs straight, facing -y, its feet just off the ground. Everything sways about the spring at the bottom."""
    m = Model('Dummy')
    J = '#1e2023'  # joints
    m.part = 'Skin'
    m.tint = 1
    S = '#ffffff'
    # Head: hardly a face. A seam runs round it.
    h = 1.64
    m.blob([((0, 0.005, h + 0.015), (0.079, 0.096, 0.1)), ((0, -0.03, h - 0.05), (0.062, 0.062, 0.05)), ((0, -0.092, h - 0.008), (0.012, 0.016, 0.026)), ((0, -0.078, h + 0.032), (0.055, 0.02, 0.012)), ((0, -0.082, h - 0.058), (0.026, 0.014, 0.01)), ((-0.08, 0.012, h), (0.01, 0.018, 0.026)), ((0.08, 0.012, h), (0.01, 0.018, 0.026))], 'Vinyl', S, 0.0085, 3, 4200)
    m.tint = 0
    m.part = 'Hard'
    for i in range(5):  # the rubber neck, in slices
        m.cyl((0, 0.012, 1.475 + i * 0.022), 0.049 - 0.002 * (i % 2), 0.014, 'Rubber', J, seg=24, bevel=0.003); m.cyl((0, 0.012, 1.486 + i * 0.022), 0.043, 0.01, 'Steel', STEEL, seg=20)
    for s in (-1, 1):
        stuck(m, ('Skin', 'Vinyl'), (s * 0.3, -0.02, h + 0.055), (-s, 0, -0.08), 0.026, alpha=0)
    stuck(m, ('Skin', 'Vinyl'), (0, 0.3, h + 0.03), (0, -1, 0), 0.032, alpha=0)
    # Trunk.
    m.part, m.tint = 'Skin', 1
    m.blob([((0, 0.01, 1.36), (0.17, 0.112, 0.12)), ((0, 0.0, 1.27), (0.158, 0.112, 0.1)), ((-0.12, 0.01, 1.42), (0.055, 0.06, 0.05)), ((0.12, 0.01, 1.42), (0.055, 0.06, 0.05))], 'Vinyl', S, 0.013, 5, 3600)
    m.blob([((0, 0.01, 0.98), (0.155, 0.115, 0.085)), ((-0.085, 0.01, 0.93), (0.08, 0.09, 0.07)), ((0.085, 0.01, 0.93), (0.08, 0.09, 0.07))], 'Vinyl', S, 0.013, 5, 2600)
    m.tint = 0
    m.part = 'Hard'
    m.blob([((0, 0.01, 1.12), (0.128, 0.095, 0.1))], 'Rubber', J, 0.016, 4, 900)
    for z in (1.075, 1.115, 1.155):
        m.lathe([(0.12, -0.007), (0.128, -0.005), (0.131, 0), (0.128, 0.005), (0.12, 0.007)], 'Rubber', '#33363b', (0, 0.01, z), seg=36, size=(1, 0.76, 1), caps=False)
    stuck(m, ('Skin', 'Vinyl'), (0, -0.4, 1.365), (0, 1, 0), 0.055, seg=40, alpha=0)
    m.box((0, -0.1, 0.99), (0.11, 0.02, 0.035), 'Steel', STEEL, 0.004)
    for s in (-1, 1):
        # Arms: a hinge at every joint, bent a little, as they were last left.
        sh, el, wr = Vector((s * 0.2, 0.0, 1.42)), Vector((s * 0.3, 0.0, 1.17)), Vector((s * 0.33, -0.07, 0.92))
        m.ball(tuple(sh), 0.05, 'Rubber', J, seg=20); m.cyl(tuple(sh + Vector((s * 0.03, 0, 0))), 0.022, 0.05, 'Steel', STEEL, rot=(0, 90, 0), seg=18, bevel=0.003)
        d = (el - sh).normalized()
        m.part, m.tint = 'Skin', 1
        m.blob([(sh + d * 0.045, el - d * 0.04, 0.05, 0.042)], 'Vinyl', S, 0.009, 4, 900)
        e = (wr - el).normalized()
        m.blob([(el + e * 0.04, wr - e * 0.02, 0.041, 0.031)], 'Vinyl', S, 0.008, 4, 900)
        m.blob(people.hand_shapes(wr, e, s, 0.92, 0.3), 'Vinyl', S, 0.006, 2, 1700)
        m.part, m.tint = 'Hard', 0
        m.cyl(tuple(el), 0.03, 0.085, 'Rubber', J, rot=(0, 90, 0), seg=20, bevel=0.004); m.cyl(tuple(el), 0.014, 0.098, 'Steel', STEEL, rot=(0, 90, 0), seg=14)
        m.ball(tuple(wr), 0.028, 'Rubber', J, seg=14)
        stuck(m, ('Skin', 'Vinyl'), sh + d * 0.12 + Vector((s * 0.2, 0, 0.02)), (-s, 0, -0.1), 0.024, seg=24, alpha=0)
        # Legs.
        hp, kn, an = Vector((s * 0.1, 0, 0.9)), Vector((s * 0.13, -0.02, 0.52)), Vector((s * 0.14, 0, 0.13))
        m.ball(tuple(hp), 0.066, 'Rubber', J, seg=20)
        d, e = (kn - hp).normalized(), (an - kn).normalized()
        m.part, m.tint = 'Skin', 1
        m.blob([(hp + d * 0.05, kn - d * 0.045, 0.08, 0.058)], 'Vinyl', S, 0.011, 4, 1100)
        m.blob([(kn + e * 0.045, an - e * 0.02, 0.055, 0.038), (kn + e * 0.13 + Vector((0, 0.012, 0)), (0.05, 0.052, 0.08))], 'Vinyl', S, 0.01, 4, 1100)
        a = an + Vector((0, 0, -0.045))
        m.blob([(a + Vector((0, 0.02, 0)), a + Vector((s * 0.008, -0.1, -0.012)), 0.036, 0.034), (a + Vector((s * 0.01, -0.125, -0.017)), (0.038, 0.045, 0.024))], 'Vinyl', S, 0.009, 3, 1000)
        m.part, m.tint = 'Hard', 0
        m.cyl(tuple(kn), 0.042, 0.1, 'Rubber', J, rot=(0, 90, 0), seg=22, bevel=0.005); m.cyl(tuple(kn), 0.017, 0.115, 'Steel', STEEL, rot=(0, 90, 0), seg=14)
        m.ball(tuple(an), 0.034, 'Rubber', J, seg=14)
        marker(m, tuple(kn + Vector((s * 0.0585, 0, 0))), 0.026, rot=(0, s * 90, 0), h=0.003, seg=20)
    # The post behind it, on a spring.
    m.part = 'Post'
    m.tube([(0, 0.24, 0.13), (0, 0.24, 0.9), (0, 0.24, 1.28)], 0.024, 'Steel', '#6d7278', seg=16)
    for z in (0.99, 1.3):
        m.box((0, 0.175, z), (0.07, 0.15, 0.05), 'Steel', '#565a60', 0.006); m.box((0, 0.24, z), (0.075, 0.065, 0.065), 'Steel', '#43474c', 0.008)
    turns = 5
    m.tube([(math.cos(a) * 0.042, 0.24 + math.sin(a) * 0.042, 0.035 + a / (2 * math.pi * turns) * 0.1) for a in (i * 0.35 for i in range(int(2 * math.pi * turns / 0.35) + 1))], 0.0085, 'Steel', '#3f4348', seg=8)
    # Cables from the sensors, taped down.
    m.tube([(0.03, 0.09, 1.5), (0.05, 0.14, 1.42), (0.03, 0.2, 1.36), (0.03, 0.262, 1.2), (0.028, 0.264, 0.8), (0.03, 0.262, 0.4), (0.05, 0.255, 0.16)], 0.0065, 'Rubber', '#a11d1d', seg=7, smooth_path=5)
    m.tube([(-0.02, 0.09, 1.5), (-0.05, 0.15, 1.4), (-0.02, 0.205, 1.33), (-0.018, 0.265, 1.15), (-0.018, 0.266, 0.8), (-0.02, 0.262, 0.4), (-0.04, 0.26, 0.16)], 0.006, 'Rubber', '#1b4fa0', seg=7, smooth_path=5)
    return m


def Stand():
    """What a dummy's post stands on. It doesn't sway."""
    m = Model('Stand')
    m.cyl((0, 0.13, 0.012), 0.33, 0.024, 'Paint', '#3b3f45', seg=40, bevel=0.006)
    m.cyl((0, 0.24, 0.032), 0.062, 0.02, 'Steel', '#5b6066', seg=28, bevel=0.004)
    n = 20
    for i in range(n):
        a, b = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
        c = YELLOW if i % 2 else BLACK
        m.slab([(math.cos(a) * 0.285, math.sin(a) * 0.285), (math.cos(a) * 0.321, math.sin(a) * 0.321), (math.cos(b) * 0.321, math.sin(b) * 0.321), (math.cos(b) * 0.285, math.sin(b) * 0.285)], 0.0015, 'Paint', c, move(0, 0.13, 0.0238))
    for i in range(4):
        a = math.pi / 4 + i * math.pi / 2
        m.cyl((math.cos(a) * 0.24, 0.13 + math.sin(a) * 0.24, 0.027), 0.014, 0.01, 'Steel', STEEL, seg=6)
    return m


def Carriage():
    """The same for the ones on a rail: a sled that runs along x."""
    m = Model('Carriage')
    m.box((0, 0.13, 0.075), (0.52, 0.42, 0.05), 'Paint', YELLOW, 0.01)
    for s in (-1, 1):
        for i in range(5):
            m.slab([(-0.05, 0), (-0.025, 0), (0.01, 0.05), (-0.015, 0.05)], 0.002, 'Paint', BLACK, at((s * (0.03 + i * 0.05) - 0.02 * s + 0.01, 0.13 - 0.2105, 0.05), (90, 0, 0)))
            m.slab([(-0.05, 0), (-0.025, 0), (0.01, 0.05), (-0.015, 0.05)], 0.002, 'Paint', BLACK, at((s * (0.03 + i * 0.05) - 0.02 * s - 0.01, 0.13 + 0.2105, 0.05), (90, 0, 180)))
        m.box((s * 0.3, 0.13, 0.075), (0.09, 0.3, 0.045), 'Rubber', BLACK, 0.015)
        for y in (0.03, 0.23):
            m.cyl((s * 0.19, y, 0.045), 0.03, 0.03, 'Steel', '#5b6066', rot=(90, 0, 0), seg=20, bevel=0.003)
    m.cyl((0, 0.24, 0.103), 0.062, 0.02, 'Steel', '#5b6066', seg=28, bevel=0.004)
    m.ball((0.2, -0.0, 0.108), 0.016, 'Glow', '#ff7a1a', seg=12)
    return m


def Sled():
    """The front half of a test car on its sled, with somebody in it. It drives towards -y, 1.6 m long, and back the same way."""
    m = Model('Sled')
    m.part = 'Sled'
    L, B = SLED_LONG, SLED_WIDE
    w = m.place
    m.place = w @ at((0, 0, 0), (0, 0, -90))  # built with its front along +x
    for s in (-1, 1):
        m.box((0, s * RAIL, 0.055), (L * 2 - 0.1, 0.07, 0.09), 'Steel', '#5b6066', 0.01)
        for x in (-0.55, 0.55): m.cyl((x, s * RAIL, 0.05), 0.05, 0.09, 'Steel', '#8b9096', rot=(90, 0, 0), seg=20, bevel=0.004)
    m.box((0, 0, 0.17), (L * 2 - 0.16, B * 2 - 0.06, 0.14), 'Paint', YELLOW, 0.02)
    for s in (-1, 1):
        for i in range(7): m.box((-0.6 + i * 0.2, s * (B - 0.028), 0.17), (0.075, 0.006, 0.137), 'Paint', BLACK, rot=(0, 28 * s, 0))
    # A blunt ram at either end, with the mark in the middle: it goes both ways.
    for s in (-1, 1):
        m.box((s * (L - 0.05), 0, 0.42), (0.1, B * 2, 0.36), 'Rubber', '#1d1f22', 0.03, 3)
        for k in range(8): m.box((s * (L - 0.003), -B + 0.09 + k * (B * 2 - 0.18) / 7, 0.42), (0.008, 0.055, 0.3), 'Paint', YELLOW if k % 2 else WHITE, rot=(24, 0, 0))
        m.box((s * (L - 0.12), 0, 0.32), (0.08, B * 1.7, 0.3), 'Steel', '#6d7278', 0.01)
        for y in (-0.36, 0.36):
            m.cyl((s * (L - 0.06), y, 0.68), 0.055, 0.07, 'Steel', '#33373d', rot=(0, 90, 0), seg=24, bevel=0.006); m.cyl((s * (L - 0.022), y, 0.68), 0.045, 0.008, 'Glow', '#fff0d0', rot=(0, 90, 0), seg=24)
    # The seat, the wheel, and a roll bar.
    m.blob([((0.05, 0, 0.36), (0.27, 0.25, 0.09)), ((-0.24, 0, 0.72), (0.1, 0.24, 0.4), (0, -14, 0)), ((-0.36, 0, 1.2), (0.065, 0.12, 0.1), (0, -14, 0))], 'Leather', '#2b2e33', 0.02, 4, 1500)
    m.box((-0.5, 0, 0.66), (0.06, 0.72, 0.9), 'Steel', '#6d7278', 0.01, rot=(0, -14, 0))
    m.tube([(-0.5, -0.44, 0.24), (-0.52, -0.44, 1.35), (-0.52, -0.3, 1.5), (-0.52, 0.3, 1.5), (-0.52, 0.44, 1.35), (-0.5, 0.44, 0.24)], 0.028, 'Paint', '#b43a30', seg=12, smooth_path=3)
    m.ring((0.5, 0, 0.88), 0.16, 0.015, 'Rubber', '#131416', rot=(0, 62, 0), seg=28); m.tube([(0.5, 0, 0.88), (0.66, 0, 0.66), (0.66, 0, 0.24)], 0.028, 'Steel', '#5b6066', seg=10)
    # Whoever has to sit in it.
    V = lambda *p: Vector(p)
    m.blob([((-0.14, 0, 0.54), (0.13, 0.16, 0.1)), ((-0.24, 0, 0.88), (0.115, 0.17, 0.16), (0, -14, 0))], 'Vinyl', SKIN, 0.014, 4, 1400); m.blob([((-0.18, 0, 0.69), (0.1, 0.13, 0.1))], 'Rubber', '#1e2023', 0.016, 3, 400)
    m.blob([((-0.26, 0, 1.23), (0.095, 0.08, 0.105)), ((-0.2, 0, 1.17), (0.06, 0.06, 0.05))], 'Vinyl', SKIN, 0.01, 3, 1300); m.cyl((-0.27, 0, 1.08), 0.045, 0.1, 'Rubber', '#1e2023', seg=18)
    for s in (-1, 1):
        marker(m, (-0.26, s * 0.079, 1.26), 0.024, rot=(90, 0, 0) if s < 0 else (-90, 0, 0), h=0.004, seg=20)
        m.blob([(V(-0.06, s * 0.1, 0.54), V(0.3, s * 0.12, 0.6), 0.08, 0.058), (V(0.3, s * 0.12, 0.6), V(0.5, s * 0.12, 0.32), 0.055, 0.038), (V(0.5, s * 0.12, 0.29), V(0.6, s * 0.12, 0.32), 0.035, 0.03)], 'Vinyl', SKIN, 0.012, 4, 1000)
        m.blob([(V(-0.24, s * 0.2, 0.98), V(-0.04, s * 0.25, 0.77), 0.05, 0.042), (V(-0.04, s * 0.25, 0.77), V(0.4, s * 0.13, 0.91), 0.04, 0.03), (V(0.4, s * 0.13, 0.91), (0.05, 0.035, 0.04))], 'Vinyl', SKIN, 0.011, 4, 800)
        m.ball((-0.25, s * 0.2, 0.99), 0.052, 'Rubber', '#1e2023', seg=16)
    m.tube([(-0.36, 0.17, 1.05), (-0.18, 0.1, 1.01), (-0.12, -0.02, 0.84), (-0.08, -0.16, 0.6)], 0.022, 'Fabric', '#24272b', seg=8, flat=0.25, smooth_path=4)
    m.place = w
    return m


def Gate():
    """The block of the barrier that lets the sled through: it sinks into the floor. Its padded side looks along -y, like its neighbours'."""
    m = Model('Gate')
    long = GATE - 0.03
    m.part = 'Block'
    m.box((0, 0.13, 0.33), (long, 0.24, 0.54), 'Vinyl', '#b43a30', 0.045, 3)
    m.box((0, 0.13, 0.055), (long, 0.26, 0.11), 'Rubber', '#1d1f22', 0.012)
    for s in (-1, 1): m.box((0, 0.13 + s * 0.121, 0.42), (long - 0.2, 0.006, 0.12), 'Vinyl', WHITE, 0.002)
    letters(m, 'SLED', (0, 0.0055, 0.42), 0.11, 'Paint', '#24272b', 0.001, font='DelaGothicOne-Regular')
    return m


def Beacon():
    """The lamp on either side of a gate: a post with a red light all round, dark until the alarm goes."""
    m = Model('Beacon')
    m.part = 'Post'
    m.cyl((0, 0, 0.4), 0.055, 0.8, 'Paint', YELLOW, seg=24, bevel=0.006)
    for z in (0.16, 0.4, 0.64): m.cyl((0, 0, z), 0.0565, 0.1, 'Paint', BLACK, seg=24)
    m.cyl((0, 0, 0.815), 0.07, 0.03, 'Rubber', '#1d1f22', seg=28, bevel=0.005)
    m.part = 'Lamp'
    m.lathe([(0.058, 0), (0.058, 0.09), (0.045, 0.125), (0.02, 0.14), (0, 0.142)], 'Glow', '#ff2a14', (0, 0, 0.83), seg=28)
    return m


def Numbers():
    """The plates on the dummies' chests, 1 to 6: the game shows one of them."""
    m = Model('Numbers')
    for i in range(6):
        m.part = f'N{i + 1}'
        m.box((0, 0, 0), (0.085, 0.004, 0.05), 'Paint', WHITE, 0.0015)
        letters(m, f'0{i + 1}', (0, -0.0022, 0.0), 0.05, 'Paint', BLACK, 0.0008)
    return m


def Plug():
    """What falls out of a stabbed dummy: a bit of foam."""
    m = Model('Plug')
    m.blob([((0, 0, 0), (0.012, 0.01, 0.009)), ((0.008, 0.004, 0.003), (0.008, 0.007, 0.007))], 'Foam', '#e8d9a0', 0.004, 1, 120)
    return m


MOVING = [Knife, Shield, FistKnifeR, FistKnifeL, FistShield, LimpR, LimpL, Dummy, Stand, Carriage, Sled, Gate, Beacon, Numbers, Plug]
WOUNDED = ('Dummy', 'Tester', 'FistKnifeR', 'FistKnifeL', 'FistShield', 'LimpR', 'LimpL')
