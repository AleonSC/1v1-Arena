"""TARN: what lives at the bottom of a mountain lake, in the shape of a knight. Smooth helm with gills, fins for blades,
a skirt like a manta's wings, and from the second form on a lantern on a stalk. Built like kiln.py."""
from base import *

HIPS, CHEST, NECK, SHOULDER, UPPER, FORE = 1.02, 0.20, 0.43, (0.245, 0.31), 0.30, 0.29
HIP, THIGH, SHIN, ANKLE = 0.105, 0.47, 0.46, 0.09
chest = HIPS + CHEST
REST = {'Hips': (0, 0, HIPS), 'Chest': (0, 0, chest), 'Head': (0, -0.005, chest + NECK)}
for s, x in (('L', 1), ('R', -1)):
    REST.update({'Upper' + s: (x * SHOULDER[0], 0, chest + SHOULDER[1]), 'Fore' + s: (x * SHOULDER[0], 0, chest + SHOULDER[1] - UPPER),
                 'Thigh' + s: (x * HIP, 0, HIPS), 'Shin' + s: (x * HIP, 0, HIPS - THIGH), 'Foot' + s: (x * HIP, 0, ANKLE)})

P, P2, T, U, A = (PLATE, 1, 0.34, 0.68), (PLATE, 0.84, 0.34, 0.6), (TRIM, 1, 0.1, 0.62), (UNDER, 1, 0.28, 0.5), (ACCENT, 1, 0, 0.6)
FIN = (TRIM, 1, 0.42, 0.7)
LAMP, ICE = (ACCENT, 1, LIT, 0.8), (PLATE, 1.12, 0.3, 0.95)


def Tarn():
    m = Piece('Tarn')
    # ---- hips: a low belt of shell, and a skirt of long fins, open in front
    m.part = 'Hips'
    m.blob([((0, 0, 0.05), (0.158, 0.112, 0.12)), ((-0.07, 0, -0.03), (0.07, 0, -0.03), 0.1, 0.1), ((0, 0, 0.08), (0, 0, 0.2), 0.112, 0.11)], None, U, voxel=0.016, faces=1400)
    for s in (-1, 1):
        m.tube([(0, -0.15, 0.03), (s * 0.09, -0.128, 0.075), (s * 0.162, -0.02, 0.115), (s * 0.12, 0.098, 0.1), (0, 0.135, 0.075)], [0.022, 0.02, 0.018, 0.018, 0.02], None, T, seg=8, smooth_path=5)
    m.ball((0, -0.158, 0.035), (0.032, 0.018, 0.042), None, LAMP, seg=16)
    for s in (-1, 1):
        for i, (a, long, wide) in enumerate(((38, 0.42, 0.075), (72, 0.54, 0.09), (108, 0.6, 0.1), (146, 0.66, 0.1))):
            w = at((0, 0, 0.085), (0, 0, s * a)) @ at((0, -0.135, 0), (0, 0, 0))
            n = 9
            spine, edge = [], []
            for k in range(n):
                t = k / (n - 1)
                out = -0.02 - 0.17 * t ** 1.5
                half = wide * math.sin(math.pi * min(1, 0.3 + 0.7 * t)) * (1 - 0.15 * t) + 0.004
                spine.append((-half, out + 0.012 * math.sin(t * 5), -long * t)); edge.append((half, out - 0.012 * math.sin(t * 5), -long * t * 0.97))
            m.fin(spine, edge, (PLATE, 0.9 + 0.08 * (i % 2), 0.42, 0.7), thick=0.009, m=w)
            m.tube([(0, -0.022 - 0.17 * (k / 6) ** 1.5 - 0.006, -long * k / 6) for k in range(7)], [0.011 * (1 - 0.8 * k / 6) for k in range(7)], None, FIN, seg=6, m=w)

    # ---- chest: narrow, with a keel, and gill slits on the ribs
    m.part = 'Chest'
    m.blob([((0, 0, -0.05), (0, 0, 0.1), 0.115, 0.14), ((0, 0.0, 0.215), (0.19, 0.135, 0.165)), ((-0.15, 0, 0.3), (0.15, 0, 0.3), 0.085, 0.085), ((0, 0, 0.32), (0, -0.005, 0.43), 0.07, 0.06)], None, U, voxel=0.017, faces=2400)
    for s in (-1, 1):
        m.plate((s * 0.018, -0.006, 0.21), (0.2, 0.165, 0.175), P, keep=(((s * 0.012, 0, 0), (-s, 0.02, 0)), ((0, 0, -0.075), (s * 0.55, 0, -1)), ((0, 0.005, 0), (0, 1, 0.18)), ((0, 0, 0.135), (s * 0.25, 0, 1))), thick=0.024, seg=36)
        m.plate((s * 0.012, 0, 0.215), (0.2, 0.155, 0.18), P2, keep=(((s * 0.012, 0, 0), (-s, 0, 0)), ((0, 0.025, 0), (0, -1, 0)), ((0, 0, -0.12), (0, 0, -1)), ((0, 0, 0.14), (0, 0, 1))), thick=0.02, seg=32)
        for k in range(3):
            z = 0.095 - k * 0.052
            m.tube([(s * 0.05, -0.148 + k * 0.012, z - 0.012), (s * 0.115, -0.108 + k * 0.012, z + 0.008), (s * 0.15 - s * k * 0.007, -0.02, z + 0.035)], [0.006, 0.0105, 0.004], None, (ACCENT, 1, 0.9, 0.7), seg=6, smooth_path=4)
    m.tube([(0, -0.178, 0.33), (0, -0.196, 0.22), (0, -0.172, 0.1), (0, -0.14, 0.0)], [0.011, 0.019, 0.014, 0.006], None, T, seg=8, smooth_path=5)
    m.ball((0, -0.193, 0.242), (0.03, 0.02, 0.042), None, LAMP, seg=18)
    m.plate((0, 0.0, 0.345), (0.112, 0.105, 0.075), T, keep=(((0, 0, 0.03), (0, -0.1, 1)), ((0, 0, -0.03), (0, 0, -1))), thick=0.016, seg=30)
    n = 11  # a sail down the spine
    m.fin([(0, 0.142 + 0.018 * math.sin(math.pi * k / (n - 1)), 0.34 - 0.36 * k / (n - 1)) for k in range(n)],
          [(0, 0.15 + 0.12 * math.sin(math.pi * min(1, 0.18 + k / (n - 1))) ** 0.8, 0.36 - 0.42 * k / (n - 1)) for k in range(n)], FIN, thick=0.009, ribs=(0.007, 2, T))

    # ---- the helm: a drop of water, a dark pane, gills
    m.part = 'Head'
    m.blob([((0, 0, -0.05), (0, 0, 0.09), 0.056, 0.07), ((0, 0.0, 0.13), (0.095, 0.115, 0.115))], None, U, voxel=0.012, faces=800)
    m.blob([((0, 0.004, 0.142), (0.112, 0.138, 0.138)), ((0, 0.09, 0.2), (0, 0.27, 0.262), 0.09, 0.018), ((0, -0.05, 0.05), (0, -0.092, 0.018), 0.06, 0.032)], None, P, voxel=0.0095, smooth=10, faces=3200)
    m.plate((0, -0.006, 0.128), (0.107, 0.139, 0.112), (UNDER, 0.7, 0, 0.97), keep=(((0, -0.03, 0), (0, 1, 0)), ((0, 0, 0.052), (0, 0.2, 1)), ((0, 0, -0.066), (0, 0, -1))), thick=0.014, seg=34, bevel=0.004)
    for s in (-1, 1):
        m.tube([(s * 0.024, -0.151, 0.118), (s * 0.054, -0.139, 0.131), (s * 0.084, -0.104, 0.152)], [0.0065, 0.0125, 0.003], None, LAMP, seg=8, smooth_path=5)       # eyes
        m.tube([(0, -0.146, 0.186), (s * 0.052, -0.13, 0.192), (s * 0.104, -0.055, 0.208), (s * 0.118, 0.03, 0.19)], [0.011, 0.012, 0.012, 0.006], None, T, seg=8, smooth_path=5)
        for i in range(3):  # gill plumes
            w = at((s * 0.104, 0.03 + 0.012 * i, 0.165 - i * 0.048), (0, 0, 0))
            tip = Vector((s * (0.18 - 0.012 * i), 0.13 - 0.01 * i, 0.09 - 0.085 * i))
            n = 7
            line = [tip * (k / (n - 1)) + Vector((0, 0, 0.03 * math.sin(math.pi * k / (n - 1)))) for k in range(n)]
            m.tube(line, [0.0115 * (1 - 0.75 * k / (n - 1)) for k in range(n)], None, T, seg=6, m=w)
            m.fin(line, [p + Vector((0, 0.012, -0.045 * math.sin(math.pi * (0.12 + 0.88 * k / (n - 1))))) for k, p in enumerate(line)], (ACCENT, 1, 0.45, 0.6), thick=0.006, m=w)
    m.part = 'Head-1234'  # the lantern on its stalk
    m.tube([(0, -0.02, 0.275), (0, -0.05, 0.385), (0, -0.15, 0.45), (0, -0.245, 0.42), (0, -0.272, 0.372)], [0.0125, 0.009, 0.007, 0.006, 0.006], None, T, seg=8, smooth_path=6)
    m.ball((0, -0.276, 0.335), 0.034, None, LAMP, seg=18)
    m.ring((0, -0.274, 0.366), 0.014, 0.006, None, A, seg=16, sides=6)
    m.part = 'Head-23'  # frost: antlers of ice
    for s in (-1, 1):
        a, b, c, d = Vector((s * 0.07, 0.03, 0.255)), Vector((s * 0.17, 0.08, 0.39)), Vector((s * 0.245, 0.14, 0.52)), Vector((s * 0.255, 0.2, 0.68))
        m.tube([a, b, c, d], [0.021, 0.018, 0.013, 0.003], None, ICE, seg=5, smooth=1)
        for p, q, r in ((b, (s * 0.3, 0.05, 0.435), 0.013), (c, (s * 0.375, 0.13, 0.6), 0.012), (b, (s * 0.12, -0.01, 0.5), 0.011), (c, (s * 0.17, 0.12, 0.64), 0.01)):
            m.tube([p, (p + Vector(q)) / 2 + Vector((0, 0, -0.012)), q], [r, r * 0.8, 0.002], None, ICE, seg=5, smooth=1)
    m.part = 'Head-4'  # the deep: a bell of glass over the helm, with a fringe
    n, bell = 40, [(0.03, 0.44), (0.12, 0.425), (0.2, 0.38), (0.25, 0.31), (0.262, 0.25)]
    m.lathe(bell + [(0.252, 0.248), (0.238, 0.305), (0.19, 0.368), (0.115, 0.411), (0.03, 0.426)], None, (PLATE, 1.6, 0.58, 0.98), seg=n, caps=False, c=(0, 0.03, 0), wave=lambda a, t: 1 + 0.045 * math.cos(a * 10) * math.sin(math.pi * t))
    for k in range(20):
        a = k * math.pi / 10 + 0.1
        x, y = math.cos(a) * 0.258, math.sin(a) * 0.258 + 0.03
        if y < -0.13:
            continue  # not in front of the face
        long = 0.2 + 0.16 * ((k * 7) % 5) / 4
        m.tube([(x, y, 0.25), (x * 1.12, y * 1.1 + 0.01, 0.25 - long * 0.5), (x * 1.04, y * 1.05 + 0.03, 0.25 - long)], [0.0075, 0.005, 0.0015], None, (ACCENT, 1, 0.8, 0.8), seg=5, smooth_path=3)
    m.ring((0, 0.03, 0.25), 0.258, 0.007, None, LAMP, seg=44, sides=6)

    def side(s):
        # ---- arms: slim, with a blade of fin along the forearm
        m.part = 'Upper' + s
        m.blob([((0, 0, 0), (0, 0, -0.05), 0.066, 0.064), ((0, 0, -0.03), (0, 0, -UPPER), 0.06, 0.046)], None, U, voxel=0.014, faces=700)
        for i in range(3):  # overlapping scales on the shoulder
            m.plate((0.018 + 0.006 * i, 0, 0.012 - 0.05 * i), (0.112 - 0.007 * i, 0.106 - 0.006 * i, 0.09), (PLATE, 1 - 0.08 * i, 0.34, 0.68), keep=(((0, 0, -0.012), (0.35, 0, -1)), ((-0.035, 0, 0), (-1, 0, 0))), thick=0.017, rot=(0, 18 + 5 * i, 0), seg=26)
        m.part = 'Fore' + s
        m.ball((0, 0, 0), 0.05, None, U, seg=16)
        m.blob([((0, 0, 0), (0, 0, -0.1), 0.046, 0.054), ((0, 0, -0.1), (0, 0, -FORE), 0.054, 0.034)], None, U, voxel=0.013, faces=500)
        m.plate((0.004, 0, -0.14), (0.068, 0.068, 0.15), P, keep=(((-0.012, 0, 0), (-1, 0, 0)), ((0, 0, 0.1), (0, 0, 1)), ((0, 0, -0.115), (0, 0, -1))), thick=0.016, seg=26)
        n = 9
        back = [(0.058, 0.03 + 0.012 * math.sin(math.pi * k / (n - 1)), -0.27 + 0.25 * k / (n - 1)) for k in range(n)]
        m.fin(back, [(0.075 + 0.045 * t, 0.045 + 0.13 * math.sin(math.pi * min(1, 0.1 + t * 0.72)), -0.27 + 0.36 * t) for t in (k / (n - 1) for k in range(n))], FIN, thick=0.009, ribs=(0.006, 2, T))
        # the hand: a flat palm and four fingers held together, a blade
        m.box((0, -0.004, -FORE - 0.045), (0.036, 0.076, 0.088), None, U, bevel=0.014)
        for k in range(4):
            y = -0.031 + k * 0.0185
            long = (0.075, 0.088, 0.084, 0.066)[k]
            m.tube([(0, y, -FORE - 0.082), (-0.006, y, -FORE - 0.085 - long * 0.55), (-0.016, y, -FORE - 0.085 - long)], [0.0105, 0.0095, 0.006], None, (UNDER, 1.2, 0.2, 0.5), seg=7)
        m.tube([(-0.006, -0.036, -FORE - 0.02), (-0.018, -0.062, -FORE - 0.055), (-0.024, -0.062, -FORE - 0.095)], [0.012, 0.011, 0.007], None, (UNDER, 1.2, 0.2, 0.5), seg=7, smooth_path=3)
        m.part = 'Fore' + s + '-1234'  # current: the fin grows to a blade
        m.fin([(0.06, 0.03, -0.3 + 0.34 * k / 8) for k in range(9)], [(0.09 + 0.05 * k / 8, 0.06 + 0.21 * math.sin(math.pi * min(1, 0.06 + 0.68 * k / 8)) ** 0.9, -0.36 + 0.56 * k / 8) for k in range(9)], (TRIM, 1.05, 0.5, 0.75), thick=0.008, ribs=(0.006, 2, T))
        m.part = 'Upper' + s + '-23'  # frost: ice on the shoulders
        for i, (x, y, z, r) in enumerate(((0.2, -0.03, 0.22, 0.036), (0.27, 0.03, 0.13, 0.034), (0.13, 0.05, 0.3, 0.032), (0.25, 0.12, 0.21, 0.028), (0.19, -0.09, 0.12, 0.024))):
            m.shard((0.05, y * 0.4, 0.04), (x, y, z), r, ICE, sides=6, flat=0.8, seed=i)
        m.part = 'Upper' + s + '-34'  # storm: long fins sweep back from the shoulders
        n = 11
        m.fin([(0.07 + 0.05 * t, 0.06 + 0.44 * t, 0.06 + 0.17 * math.sin(t * 2.4)) for t in (k / (n - 1) for k in range(n))],
              [(0.1 + 0.1 * t, 0.05 + 0.5 * t, 0.02 - 0.2 * math.sin(math.pi * min(1, t * 0.9 + 0.08))) for t in (k / (n - 1) for k in range(n))], (TRIM, 1, 0.55, 0.75), thick=0.009, ribs=(0.008, 2, T))
        # ---- legs
        m.part = 'Thigh' + s
        m.blob([((0, 0, 0), (0, 0, -0.16), 0.086, 0.084), ((0, 0, -0.16), (0, 0, -THIGH), 0.084, 0.055)], None, U, voxel=0.015, faces=800)
        m.plate((0.008, -0.008, -0.2), (0.098, 0.1, 0.21), P, keep=(((0, 0.012, 0), (-0.3, 1, 0)), ((0, 0, 0.1), (0.3, 0, 1)), ((0, 0, -0.15), (0, 0, -1))), thick=0.018, seg=28)
        m.part = 'Shin' + s
        m.ball((0, 0, 0), 0.057, None, U, seg=16)
        m.plate((0, -0.016, 0.004), (0.06, 0.066, 0.085), T, keep=(((0, -0.012, 0), (0, 1, 0)),), thick=0.016, seg=24)
        m.blob([((0, 0, 0), (0, 0.016, -0.15), 0.052, 0.063), ((0, 0.016, -0.15), (0, 0, -SHIN), 0.063, 0.036)], None, U, voxel=0.014, faces=700)
        m.plate((0, 0.002, -0.22), (0.074, 0.082, 0.2), P, keep=(((0, 0.0, 0), (0, 1, 0)), ((0, 0, 0.14), (0, 0, 1)), ((0, 0, -0.17), (0, 0, -1))), thick=0.016, seg=28)
        n = 9  # a fin on the calf
        m.fin([(0.02, 0.062 - 0.022 * t, -0.07 - 0.33 * t) for t in (k / (n - 1) for k in range(n))], [(0.04, 0.075 + 0.1 * math.sin(math.pi * min(1, 0.12 + t * 0.85)), -0.03 - 0.36 * t) for t in (k / (n - 1) for k in range(n))], FIN, thick=0.008, ribs=(0.005, 2, T))
        m.part = 'Foot' + s
        m.blob([((0, 0.02, -0.01), (0, 0.03, -0.045), 0.038, 0.04), ((0, 0, -0.03), (0, -0.13, -0.064), 0.042, 0.024)], None, U, voxel=0.012, faces=500)
        m.plate((0, -0.04, -0.09), (0.058, 0.16, 0.078), P, keep=(((0, 0, 0.004), (0, 0, -1)), ((0, 0.05, 0), (0, 1, 0.4))), thick=0.015, seg=26)
        m.fin([(0.036, 0.03 + 0.02 * k, -0.02 - 0.012 * k) for k in range(5)], [(0.075 + 0.012 * k, 0.05 + 0.05 * k, 0.0 - 0.02 * k) for k in range(5)], FIN, thick=0.006)
        for f in (0,):
            m.slab([(-0.05, -0.185), (0, -0.2), (0.05, -0.185), (0.05, 0.06), (-0.05, 0.06)], 0.018, None, T, m=at((0, 0, -0.09)), bevel=0.005)
    m.both(side)
    # the deep: pearls and drops that drift round it
    m.part = 'Orbit-4'
    rnd = np.random.RandomState(3)
    for i in range(16):
        a, r, z = i * 2.399, 0.7 + 0.22 * rnd.rand(), rnd.uniform(-0.55, 0.45)
        size = 0.016 + 0.028 * rnd.rand() ** 2
        m.ball((r * math.cos(a), r * math.sin(a), z), size, None, LAMP if i % 3 else (PLATE, 2, 0.3, 0.98), seg=12)
    m.hollow(REST, strong=0.55, reach=0.45)
    return m
