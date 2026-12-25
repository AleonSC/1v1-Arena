"""The fighters: test drivers in padded suits, on a skeleton of 17 bones. Pose in Fighter.cs has the same lengths."""
from base import *
from kit import Model
import people  # Heist's: ../Heist/people.py
from people import limb
from pieces import GLOVE, PAD, wristband

SUIT, SEAM, TRIM = '#d6d9dc', '#9aa0a6', '#ffffff'  # TRIM takes the player's colour


def Tester():
    sk = people.bones(1.8, 0.185, 0.1)
    m = Model('Tester')
    m.part = 'Soft'
    # The suit: thick and pale, so that everything that happens to it shows.
    body = [((0, 0.012, 1.37), (0.182, 0.122, 0.165)), ((0, 0.0, 1.43), (0.172, 0.112, 0.095)), ((0, 0.005, 1.2), (0.146, 0.108, 0.15)), ((0, 0.018, 1.04), (0.162, 0.124, 0.11)), ((0, 0.02, 1.46), (0, 0.01, 1.58), 0.074, 0.062)]
    for n in 'LR':
        s = 1 if n == 'L' else -1
        body += [limb(sk, 'Arm' + n, 0.066, 0.05), (sk['Arm' + n][0] + Vector((-s * 0.02, 0, 0.0)), 0.072), limb(sk, 'Fore' + n, 0.045, 0.03), limb(sk, 'Leg' + n, 0.096, 0.066), ((s * 0.098, 0.045, 0.96), (0.09, 0.09, 0.095)), limb(sk, 'Shin' + n, 0.064, 0.047),
                 ((sk['Shin' + n][0] + sk['Shin' + n][1]) / 2 + Vector((0, 0.022, 0.06)), (0.05, 0.05, 0.1))]
    m.blob(body, 'Fabric', SUIT, 0.0135, 4, 9500)
    for n in 'LR':
        s = 1 if n == 'L' else -1
        # Boots.
        a = sk['Foot' + n][0]
        m.blob([(a + Vector((0, 0.005, 0.12)), a, 0.058, 0.052), (a + Vector((0, 0.018, -0.032)), a + Vector((s * 0.004, -0.12, -0.036)), 0.049, 0.047), (a + Vector((s * 0.004, -0.135, -0.042)), (0.05, 0.064, 0.039))], 'Leather', '#191b1e', 0.011, 3, 1900)
        m.part = 'Foot' + n
        m.slab([(-0.044, 0.062), (-0.043, -0.02), (-0.05, -0.12), (-0.044, -0.168), (-0.024, -0.192), (0.024, -0.192), (0.044, -0.168), (0.05, -0.12), (0.043, -0.02), (0.044, 0.062)], 0.024, 'Rubber', '#0b0c0d', move(a.x + s * 0.004, a.y, 0.0), 0.004)
        for i in range(4):
            m.tube([(a.x - 0.032, a.y - 0.05 - i * 0.02, 0.105 - i * 0.009), (a.x, a.y - 0.062 - i * 0.02, 0.115 - i * 0.009), (a.x + 0.032, a.y - 0.05 - i * 0.02, 0.105 - i * 0.009)], 0.0035, 'Fabric', TRIM, seg=6, smooth_path=2, alpha=1)
        # Shin guards and knee caps.
        kn, an = sk['Shin' + n][0], sk['Shin' + n][1]
        d = (an - kn).normalized()
        m.part = 'Shin' + n
        m.blob([(kn + d * 0.1 + Vector((0, -0.036, 0)), kn + d * 0.3 + Vector((0, -0.03, 0)), 0.043, 0.032)], 'Vinyl', TRIM, 0.009, 3, 700, alpha=1)
        m.tube([kn + d * 0.105 + Vector((0, -0.0795, 0)), kn + d * 0.2 + Vector((0, -0.074, 0)), kn + d * 0.3 + Vector((0, -0.063, 0))], 0.008, 'Vinyl', PAD, seg=8, smooth_path=3)
        for q in (0.13, 0.27):
            c = kn + d * q
            m.lathe([(0.0675 - q * 0.045, -0.011), (0.0695 - q * 0.045, -0.009), (0.0695 - q * 0.045, 0.009), (0.0675 - q * 0.045, 0.011)], 'Fabric', PAD, tuple(c + Vector((0, 0.004, 0))), rot=[math.degrees(v) for v in d.to_track_quat('Z', 'Y').to_euler()], seg=24)
        m.blob([(kn + Vector((0, -0.042, -0.006)), (0.054, 0.034, 0.07)), (kn + Vector((0, -0.052, -0.004)), (0.036, 0.034, 0.042))], 'Vinyl', PAD, 0.0085, 4, 800)
        m.part = 'Leg' + n
        # A holster strap round one thigh, and a mark on both.
        hp = sk['Leg' + n][0]; d = (kn - hp).normalized()
        c = hp + d * 0.2
        rot = [math.degrees(v) for v in d.to_track_quat('Z', 'Y').to_euler()]
        m.lathe([(0.0885, -0.017), (0.091, -0.014), (0.089, 0.014), (0.0865, 0.017)], 'Fabric', TRIM, tuple(c), rot=rot, seg=30, alpha=1)
        marker(m, tuple(c + Vector((s * 0.0935, 0, 0.0))), 0.027, rot=(0, s * 88, 0), h=0.004, seg=24)
        # Shoulder pads, elbow pads.
        sh, el, wr = sk['Arm' + n][0], sk['Fore' + n][0], sk['Hand' + n][0]
        d, e = (el - sh).normalized(), (wr - el).normalized()
        m.part = 'Arm' + n
        m.blob([(sh + d * 0.018 + Vector((s * 0.02, 0, 0.014)), (0.066, 0.078, 0.086), (0, -s * 24, 0))], 'Vinyl', TRIM, 0.0095, 3, 1000, alpha=1)
        stuck(m, ('Arm' + n, 'Vinyl'), sh + d * 0.02 + Vector((s * 0.2, -0.05, 0.06)), (-s, 0.25, -0.3), 0.034)
        m.part = 'Fore' + n
        m.blob([(el + Vector((s * 0.02, 0.03, 0.0)), (0.042, 0.028, 0.06))], 'Vinyl', PAD, 0.0085, 3, 500)
        rot = [math.degrees(v) for v in e.to_track_quat('Z', 'Y').to_euler()]
        m.lathe([(0.044, 0.078), (0.0545, 0.084), (0.0555, 0.1), (0.0485, 0.215), (0.043, 0.24)], 'Vinyl', PAD, tuple(el), rot=rot, seg=26)
        m.lathe([(0.0535, 0.118), (0.0572, 0.12), (0.0555, 0.142), (0.052, 0.144)], 'Fabric', TRIM, tuple(el), rot=rot, seg=26, alpha=1)
        m.part = 'Soft'
    # A padded vest with a crash mark on it, and a harness.
    m.part = 'Chest'
    m.lathe([(0.163, 0), (0.18, 0.035), (0.197, 0.13), (0.193, 0.21), (0.152, 0.285), (0.112, 0.312)], 'Vinyl', TRIM, (0, 0.004, 1.185), seg=44, size=(1, 0.78, 1), alpha=1, wave=lambda a, t: 1.0 if t < 0.6 else 1 - 0.2 * abs(math.cos(a)) ** 4 * (t - 0.6) / 0.4)
    stuck(m, ('Chest', 'Vinyl'), (0, -0.4, 1.35), (0, 1, 0), 0.06, seg=40)
    m.box((0, 0.152, 1.37), (0.2, 0.014, 0.075), 'Vinyl', '#f1f2f3', 0.004, rot=(-3, 0, 0)); letters(m, 'TEST', (0, 0.1605, 1.37), 0.062, 'Vinyl', BLACK, 0.0015, rot=(90 + 3, 0, 180))
    for s in (-1, 1):
        m.tube([(s * 0.105, -0.137, 1.22), (s * 0.112, -0.148, 1.32), (s * 0.108, -0.13, 1.44), (s * 0.1, -0.06, 1.515), (s * 0.1, 0.05, 1.52), (s * 0.108, 0.13, 1.42), (s * 0.105, 0.145, 1.3), (s * 0.1, 0.135, 1.21)], 0.017, 'Fabric', '#24272b', seg=8, flat=0.32, smooth_path=5)
        m.box((s * 0.1115, -0.152, 1.3), (0.045, 0.012, 0.032), 'Steel', STEEL, 0.004)
    m.part = 'Hips'
    m.lathe([(0.17, 0), (0.175, 0.004), (0.175, 0.046), (0.17, 0.05)], 'Leather', '#1b1d20', (0, 0.012, 1.035), seg=40, size=(1, 0.79, 1))
    m.box((0, -0.128, 1.06), (0.062, 0.016, 0.05), 'Steel', STEEL, 0.005)
    for a, w in ((-125, 0.06), (125, 0.06), (165, 0.06), (-165, 0.06)):
        q = math.radians(a - 90)
        m.box((math.cos(q) * 0.186, 0.012 + math.sin(q) * 0.15, 1.05), (w, 0.04, 0.08), 'Fabric', '#24272b', 0.009, rot=(0, 0, a))
    # The helmet.
    m.part = 'Head'
    h = 1.7
    m.blob([((0, 0.012, h + 0.02), (0.113, 0.131, 0.123)), ((0, 0.004, h - 0.02), (0.108, 0.126, 0.1)), ((0, -0.004, h - 0.062), (0.092, 0.112, 0.058)), ((0, 0.03, h - 0.05), (0.094, 0.1, 0.07))], 'Vinyl', TRIM, 0.0095, 7, 6500, alpha=1)
    # The visor sits a little proud of it, in a black frame.
    def shell(r, mat, col, top, low, wide, grow=1.0):
        bm = kit.bmesh.new()
        rows, cols = 7, 22
        grid = []
        for i in range(rows):
            v = low + (top - low) * i / (rows - 1)
            row = []
            for j in range(cols):
                a = wide * (2 * j / (cols - 1) - 1)
                row.append(bm.verts.new((math.sin(a) * math.cos(v) * 0.112 * r, 0.012 - math.cos(a) * math.cos(v) * 0.13 * r, h + 0.02 + math.sin(v) * 0.122 * r)))
            grid.append(row)
        for p, q in zip(grid, grid[1:]):
            for j in range(cols - 1):
                bm.faces.new((p[j], p[j + 1], q[j + 1], q[j]))
        kit.bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        if sum(f.normal.dot(f.calc_center_median() - Vector((0, 0, h))) for f in bm.faces) < 0:
            for f in bm.faces: f.normal_flip()
        edge = kit.bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.006)
        m.add(bm, mat, col, smooth=50)
    shell(1.035, 'Rubber', '#141518', 0.5, -0.5, 1.28)
    shell(1.055, 'Visor', '#12161c', 0.4, -0.4, 1.18)
    for s in (-1, 1):
        m.cyl((s * 0.112, -0.005, h + 0.02), 0.026, 0.014, 'Steel', '#5b6066', rot=(0, 90, 0), seg=24, bevel=0.003)
        stuck(m, ('Head', 'Vinyl'), (s * 0.3, 0.07, h + 0.09), (-s, -0.08, -0.12), 0.027)
    m.tube([(-0.05, -0.086, h - 0.088), (0, -0.102, h - 0.09), (0.05, -0.086, h - 0.088)], 0.012, 'Rubber', '#141518', seg=8, flat=0.7, smooth_path=4)
    for i in range(3):
        m.box((0, -0.112 + i * 0.003, h - 0.081 - i * 0.009), (0.045, 0.006, 0.004), 'Rubber', '#3a3e44')
    m.lathe([(0.064, 0), (0.074, 0.004), (0.074, 0.03), (0.066, 0.036)], 'Rubber', '#1b1d20', (0, 0.012, 1.548), seg=30)
    # A stripe over the top.
    m.tube([(0, -0.09, h + 0.108), (0, -0.045, h + 0.134), (0, 0.012, h + 0.144), (0, 0.07, h + 0.13), (0, 0.118, h + 0.085), (0, 0.142, h + 0.02)], 0.017, 'Vinyl', '#f1f2f3', seg=10, flat=0.28, smooth_path=5)
    return m, sk
