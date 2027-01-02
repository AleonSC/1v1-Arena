"""KILN: a furnace that got up and walked. Fired clay plates over a dark frame, a stoked fire behind the grate of its mask,
fists like anvils. Every part is modelled round its own joint. A number after the part's name says in which forms (0 to 4) it is there."""
from base import *

HIPS, CHEST, NECK, SHOULDER, UPPER, FORE = 0.98, 0.22, 0.47, (0.36, 0.33), 0.32, 0.33
HIP, THIGH, SHIN, ANKLE = 0.15, 0.44, 0.44, 0.10
chest = HIPS + CHEST
REST = {'Hips': (0, 0, HIPS), 'Chest': (0, 0, chest), 'Head': (0, -0.01, chest + NECK)}
for s, x in (('L', 1), ('R', -1)):
    REST.update({'Upper' + s: (x * SHOULDER[0], 0, chest + SHOULDER[1]), 'Fore' + s: (x * SHOULDER[0], 0, chest + SHOULDER[1] - UPPER),
                 'Thigh' + s: (x * HIP, 0, HIPS), 'Shin' + s: (x * HIP, 0, HIPS - THIGH), 'Foot' + s: (x * HIP, 0, ANKLE)})

P, P2, T, U, A = (PLATE, 1, 0.5, 0.34), (PLATE, 0.86, 0.5, 0.3), (TRIM, 1, 0.12, 0.4), (UNDER, 1, 0, 0.25), (ACCENT, 1, 0, 0.72)
FIRE = (ACCENT, 1, LIT, 0.5)


def Kiln():
    m = Piece('Kiln')
    # ---- hips: a heavy belt with a hanging apron of tiles
    m.part = 'Hips'
    m.blob([((0, 0, 0.05), (0.2, 0.145, 0.13)), ((-0.1, 0, -0.03), (0.1, 0, -0.03), 0.12, 0.12), ((0, 0, 0.08), (0, 0, 0.2), 0.15, 0.15)], None, U, voxel=0.018, faces=1500)
    m.ring((0, 0, 0.1), 0.2, 0.034, None, T, seg=40, sides=10)
    m.plate((0, -0.02, 0.1), (0.13, 0.225, 0.085), A, keep=(((0, -0.12, 0), (0, 1, 0)),), thick=0.03)
    m.ball((0, -0.235, 0.1), (0.045, 0.022, 0.045), None, FIRE, seg=18)
    for i, a in enumerate((-64, -32, 0, 32, 64)):  # tiles in front
        long = (0.2, 0.27, 0.31, 0.27, 0.2)[i]
        m.slab([(-0.062, 0), (0.062, 0), (0.055, -long * 0.8), (0, -long), (-0.055, -long * 0.8)][::-1], 0.024, None, P if i % 2 == 0 else P2,
               m=at((0, 0, 0.09), (0, 0, a)) @ at((0, -0.215, 0), (90 - 9, 0, 0)), bevel=0.007)
    for a in (118, 150, 180, 210, 242):  # and behind
        m.slab([(-0.062, 0), (0.062, 0), (0.05, -0.23), (-0.05, -0.23)][::-1], 0.024, None, P2, m=at((0, 0, 0.09), (0, 0, a)) @ at((0, -0.205, 0), (90 - 10, 0, 0)), bevel=0.007)

    # ---- chest: a barrel with a fire door in the middle
    m.part = 'Chest'
    m.blob([((0, 0, -0.06), (0, 0, 0.12), 0.165, 0.2), ((0, 0.005, 0.24), (0.27, 0.185, 0.2)), ((-0.2, 0, 0.33), (0.2, 0, 0.33), 0.125, 0.125), ((0, 0, 0.36), (0, -0.01, 0.46), 0.1, 0.085)], None, U, voxel=0.02, faces=2600)
    for s in (-1, 1):
        m.plate((s * 0.03, -0.005, 0.235), (0.285, 0.225, 0.2), P, keep=(((s * 0.028, 0, 0), (-s, 0.12, 0)), ((0, 0, -0.1), (0, 0.15, -1)), ((0, -0.0, 0), (0, 1, 0.12)), ((0, 0, 0.165), (s * 0.35, 0, 1))), thick=0.034)
        m.plate((s * 0.02, 0.0, 0.24), (0.285, 0.215, 0.215), P2, keep=(((s * 0.02, 0, 0), (-s, 0, 0)), ((0, 0.03, 0), (0, -1, 0)), ((0, 0, -0.14), (0, 0, -1))), thick=0.03)
        for k, z in enumerate((0.075, -0.005, -0.08)):  # ribs down the sides
            m.plate((0, 0, z), (0.215 - k * 0.012, 0.2 - k * 0.012, 0.05), T, keep=(((s * 0.055, 0, 0), (-s, 0, 0)), ((0, 0.04, 0), (0, 1, 0))), thick=0.022, seg=24)
    m.lathe([(0.078, 0), (0.088, 0.012), (0.085, 0.03), (0.062, 0.038), (0.056, 0.02)], None, A, c=(0, -0.196, 0.165), rot=(90, 0, 0), seg=28, caps=False)
    m.ball((0, -0.19, 0.165), (0.066, 0.03, 0.066), None, FIRE, seg=20)
    for x in (-0.034, 0, 0.034):
        m.tube([(x, -0.232, 0.165 - 0.062 * math.cos(x * 22)), (x, -0.24, 0.165), (x, -0.232, 0.165 + 0.062 * math.cos(x * 22))], 0.007, None, T, seg=6)
    m.ring((0, 0.0, 0.42), 0.135, 0.032, None, T, seg=32, sides=8, rot=(8, 0, 0))
    for s in (-1, 1):  # flues on the back
        m.tube([(s * 0.1, 0.15, 0.05), (s * 0.11, 0.235, 0.16), (s * 0.115, 0.24, 0.34)], 0.04, None, T, seg=12, smooth_path=4)
        m.ring((s * 0.115, 0.24, 0.34), 0.038, 0.012, None, A, seg=18, sides=6)
        m.cyl((s * 0.115, 0.24, 0.338), 0.032, 0.01, None, FIRE, seg=16)

    # ---- the mask
    m.part = 'Head'
    m.blob([((0, 0, -0.04), (0, 0, 0.1), 0.085, 0.1), ((0, 0.0, 0.14), (0.125, 0.14, 0.14))], None, U, voxel=0.013, faces=900)
    m.plate((0, 0, 0.13), (0.158, 0.176, 0.19), P, keep=(((0, 0, 0.03), (0, 0.1, -1)),), thick=0.022, seg=34)                                # the dome
    m.plate((0, 0, 0.13), (0.158, 0.18, 0.19), P2, keep=(((0, 0, -0.012), (0, -0.16, 1)), ((0, 0, -0.16), (0, -0.3, -1)), ((0, 0.05, 0), (0, 1, 0))), thick=0.022, seg=34)   # the jaw
    m.plate((0, 0.012, 0.13), (0.166, 0.176, 0.19), T, keep=(((0, 0.045, 0), (0, -1, 0)), ((0, 0, -0.13), (0, 0, -1)), ((0, 0, 0.05), (0, 0, 1))), thick=0.02, seg=30)
    m.plate((0, 0, 0.13), (0.142, 0.158, 0.17), FIRE, keep=(((0, 0, 0.045), (0, 0, 1)), ((0, 0, -0.03), (0, 0, -1)), ((0, 0.0, 0), (0, 1, 0))), thick=0.01, seg=30, bevel=0)   # what looks out
    m.box((0, -0.176, 0.142), (0.03, 0.03, 0.075), None, P, bevel=0.008)                                                                        # between the eyes
    for x in (-0.062, -0.031, 0, 0.031, 0.062):  # the grate
        y = -0.176 * math.sqrt(max(0.0, 1 - (x / 0.158) ** 2))
        m.tube([(x, y * 0.985, 0.075), (x * 0.98, y * 0.93 + 0.0, 0.0)], 0.0085, None, A, seg=8)
    m.tube([(-0.15, -0.03, 0.182), (-0.115, -0.128, 0.19), (0, -0.182, 0.192), (0.115, -0.128, 0.19), (0.15, -0.03, 0.182)], 0.014, None, T, seg=8, smooth_path=5)  # a heavy brow
    # the chimney, one for a start and then a row of them
    def stack(x, y, z, lean, side, high, wide, glow=True):
        w = at((x, y, z), (-lean, side, 0))
        me = Piece('stack')
        me.part = m.part
        me.lathe([(wide * 1.15, -0.03), (wide * 0.86, 0.015), (wide * 0.8, high * 0.72), (wide * 1.15, high * 0.86), (wide * 1.12, high), (wide * 0.8, high), (wide * 0.74, high * 0.8), (0, high * 0.8)], None, T, seg=20, caps=False)
        me.ring((0, 0, 0.03), wide * 0.95, wide * 0.16, None, A, seg=20, sides=6)
        me.cyl((0, 0, high * 0.86), wide * 0.72, 0.008, None, FIRE, seg=16)
        m.merge(me, w, part=m.part)
    stack(0, 0.035, 0.3, -24, 0, 0.15, 0.052)
    m.part = 'Head-234'
    for s in (-1, 1):
        stack(s * 0.085, 0.06, 0.265, -34, s * 26, 0.12, 0.036)
    m.part = 'Head-3'  # obsidian: a crest of splinters
    for i in range(7):
        t = i / 6
        m.shard((0, -0.1 + 0.24 * t, 0.285 - 0.09 * t * t), (0, 0.02 + 0.42 * t, 0.5 - 0.2 * t), 0.038, (PLATE, 1, 0.55, 0.92), sides=5, flat=0.42, seed=i)
    for s in (-1, 1):
        for i in range(3):
            m.shard((s * 0.12, 0.02 + i * 0.04, 0.2 - i * 0.05), (s * (0.26 - i * 0.02), 0.2 + i * 0.05, 0.36 - i * 0.12), 0.026, (PLATE, 1, 0.55, 0.92), sides=5, flat=0.5, seed=20 + i)
    m.part = 'Head-4'  # white heat: a broken ring of gold behind the head
    for a in range(0, 360, 30):
        if a % 90 == 0:
            m.shard((0.29 * math.cos(math.radians(a + 90)), 0.13, 0.15 + 0.29 * math.sin(math.radians(a + 90))), (0.43 * math.cos(math.radians(a + 90)), 0.15, 0.15 + 0.43 * math.sin(math.radians(a + 90))), 0.024, FIRE, sides=4, flat=0.5, seed=a)
    for a in (18, 108, 198, 288):
        m.ring((0, 0.13, 0.15), 0.31, 0.014, None, (ACCENT, 1.05, 0.62, 0.9), seg=60, sides=6, rot=(90, a, 0), arc=66)

    def side(s):
        # ---- arms
        m.part = 'Upper' + s
        m.blob([((0, 0, 0), (0.0, 0, -0.06), 0.095, 0.092), ((0, 0, -0.04), (0, 0, -UPPER), 0.09, 0.068)], None, U, voxel=0.017, faces=700)
        m.plate((0.035, 0, 0.02), (0.175, 0.165, 0.15), P, keep=(((0, 0, -0.035), (0.18, 0, -1)), ((-0.07, 0, 0), (-1, 0, 0))), thick=0.032, rot=(0, 14, 0))
        m.plate((0.045, 0, -0.045), (0.155, 0.148, 0.12), P2, keep=(((0, 0, -0.05), (0.15, 0, -1)), ((0, 0, 0.03), (0, 0, 1)), ((-0.02, 0, 0), (-1, 0, 0))), thick=0.024, rot=(0, 12, 0))
        m.ring((0, 0, -0.21), 0.083, 0.017, None, T, seg=26, sides=8)
        m.part = 'Fore' + s
        m.ball((0, 0, 0), 0.075, None, U, seg=18)
        m.blob([((0, 0, 0), (0, 0, -FORE * 0.8), 0.066, 0.08)], None, U, voxel=0.017, faces=400)
        m.lathe([(0.082, -0.06), (0.098, -0.075), (0.122, -0.24), (0.128, -0.265), (0.108, -0.27), (0.08, -0.255)], None, P, seg=30, caps=False)
        m.ring((0, 0, -0.075), 0.093, 0.014, None, A, seg=28, sides=8)
        m.ring((0, 0, -0.258), 0.122, 0.017, None, T, seg=30, sides=8)
        for a in (20, 90, 160):  # vents
            m.box((0.112 * math.cos(math.radians(a - 90)), 0.112 * math.sin(math.radians(a - 90)), -0.165), (0.012, 0.016, 0.1), None, FIRE, rot=(0, 0, a - 90))
        # the fist: a block, four thick fingers and a thumb
        m.box((0, 0, -0.335), (0.115, 0.15, 0.12), None, U, bevel=0.03)
        for k in range(4):
            y = -0.063 + k * 0.042
            m.box((0.012, y, -0.402), (0.13, 0.039, 0.062), None, (UNDER, 1.25, 0, 0.3), bevel=0.014)
            m.box((-0.055, y, -0.36), (0.04, 0.038, 0.075), None, (UNDER, 1.1, 0, 0.3), bevel=0.014)
        m.tube([(-0.03, -0.082, -0.3), (-0.06, -0.098, -0.345), (-0.062, -0.07, -0.39)], 0.022, None, (UNDER, 1.2, 0, 0.3), seg=8, smooth_path=3)
        m.slab([(-0.055, -0.075), (0.055, -0.085), (0.062, 0.085), (-0.055, 0.075)], 0.026, None, P, m=at((0.06, 0, -0.33), (0, 90, 0)), bevel=0.008)  # over the back of the hand
        m.part = 'Fore' + s + '-234'  # forge: the gauntlets become hammers
        m.lathe([(0.12, -0.2), (0.15, -0.215), (0.158, -0.28), (0.15, -0.345), (0.12, -0.352)], None, P2, seg=8, caps=False, smooth=12)
        m.ring((0, 0, -0.28), 0.156, 0.013, None, A, seg=8, sides=6)
        m.part = 'Upper' + s + '-234'  # and anvils grow on the shoulders
        m.slab([(-0.09, -0.12), (0.1, -0.15), (0.2, -0.05), (0.2, 0.05), (0.1, 0.15), (-0.09, 0.12)], 0.055, None, T, m=at((0.06, 0, 0.125), (0, 16, 0)), bevel=0.014)
        m.slab([(-0.06, -0.085), (0.08, -0.1), (0.14, -0.035), (0.14, 0.035), (0.08, 0.1), (-0.06, 0.085)], 0.04, None, P, m=at((0.055, 0, 0.178), (0, 16, 0)), bevel=0.01)
        m.part = 'Upper' + s + '-3'
        for i in range(5):
            m.shard((0.06 + 0.03 * i, 0.09 - 0.045 * i, 0.17 - 0.02 * i), (0.19 + 0.075 * i, 0.3 - 0.11 * i, 0.46 - 0.075 * i), 0.042, (PLATE, 1, 0.55, 0.92), sides=5, flat=0.55, seed=40 + i)
        m.part = 'Fore' + s + '-3'
        for i in range(4):
            m.shard((0.09, 0.02 * i - 0.03, -0.1 - 0.05 * i), (0.19, 0.12 + 0.01 * i, 0.06 - 0.05 * i), 0.026, (PLATE, 1, 0.55, 0.92), sides=5, flat=0.5, seed=60 + i)
        # ---- legs
        m.part = 'Thigh' + s
        m.blob([((0, 0, 0), (0, 0, -THIGH), 0.122, 0.082)], None, U, voxel=0.018, faces=700)
        m.plate((0.012, -0.012, -0.17), (0.142, 0.148, 0.2), P, keep=(((0, 0.03, 0), (-0.25, 1, 0)), ((0, 0, 0.12), (0, 0, 1)), ((0, 0, -0.15), (0, 0, -1))), thick=0.026)
        m.ring((0, 0, -0.33), 0.1, 0.016, None, T, seg=26, sides=8)
        m.part = 'Shin' + s
        m.ball((0, 0, 0), 0.084, None, U, seg=18)
        m.plate((0, -0.02, 0), (0.092, 0.105, 0.105), A, keep=(((0, -0.02, 0), (0, 1, 0)),), thick=0.022)   # the knee
        m.blob([((0, 0, 0), (0, 0.012, -0.18), 0.075, 0.088), ((0, 0.012, -0.18), (0, 0, -SHIN), 0.088, 0.062)], None, U, voxel=0.018, faces=600)
        m.lathe([(0.09, -0.4), (0.128, -0.385), (0.132, -0.36), (0.108, -0.2), (0.1, -0.1), (0.085, -0.085)], None, P, seg=30, caps=False)
        m.ring((0, 0, -0.375), 0.128, 0.015, None, T, seg=28, sides=8)
        m.slab([(-0.035, 0.12), (0.035, 0.12), (0.028, -0.12), (-0.028, -0.12)][::-1], 0.02, None, T, m=at((0, -0.118, -0.24), (90, 0, 0)) , bevel=0.006)
        m.part = 'Foot' + s
        m.blob([((0, 0.01, 0), (0, 0.02, -0.03), 0.06, 0.07), ((0, 0, -0.045), (0, -0.14, -0.06), 0.055, 0.04)], None, U, voxel=0.015, faces=500)
        m.plate((0, -0.05, -0.1), (0.1, 0.185, 0.115), P, keep=(((0, 0, 0.004), (0, 0, -1)), ((0, 0.075, 0), (0, 1, 0.2))), thick=0.022)
        m.slab([(-0.09, -0.2), (0.09, -0.2), (0.098, 0.1), (-0.098, 0.1)], 0.03, None, T, m=at((0, 0, -0.1)), bevel=0.008)
    m.both(side)
    # obsidian: a mane of splinters down the back
    m.part = 'Chest-3'
    for i in range(9):
        t = i / 8 * 2 - 1
        m.shard((t * 0.2, 0.17, 0.3 - abs(t) * 0.06), (t * 0.52, 0.5, 0.74 - abs(t) * 0.36), 0.05, (PLATE, 1, 0.55, 0.92), sides=5, flat=0.5, seed=80 + i)
    # white heat: broken pieces of its own shell that circle it
    m.part = 'Orbit-4'
    rnd = np.random.RandomState(9)
    for i in range(11):
        a = i / 11 * 2 * math.pi
        r, z = 0.82 + 0.16 * rnd.rand(), rnd.uniform(-0.28, 0.3)
        m.plate((0, 0, 0), (0.24, 0.2, 0.24), (PLATE, 1, 0.5, 0.75) if i % 3 else (ACCENT, 1, 0.3, 0.9), thick=0.024, facets=2,
                keep=(((0, 0.12, 0), (0, -1, 0)), ((0.05, 0, 0), (1, 0.2, rnd.uniform(-0.6, 0.6))), ((-0.06, 0, 0), (-1, 0.1, rnd.uniform(-0.6, 0.6))), ((0, 0, 0.06), (rnd.uniform(-0.5, 0.5), 0, 1)), ((0, 0, -0.07), (rnd.uniform(-0.5, 0.5), 0, -1))),
                bevel=0.004, m=at((r * math.cos(a), r * math.sin(a), z), (0, 0, math.degrees(a) - 90)) @ at((0, -0.2, 0)))
    m.hollow(REST)
    return m
