"""What a blade is thrown with: the launcher sits on top of it (same spot as the blade, whose top is at z 0.46), the cord runs
through it along y, and what the player tied to the cord hangs from its handle, which is Cord's own spot plus HANDLE."""
from base import *

STEEL, DARK, GUN, GOLD, WHITE = '#c9d2dc', '#23272f', '#6d7683', '#e6b54a', '#ffffff'
HANDLE = (0, -0.74, 0.70)


def Launcher():
    m = Piece('Launcher')
    m.lathe([(0.10, 0.44), (0.13, 0.47), (0.13, 0.56)], 'Metal', STEEL, seg=24, smooth=30)
    m.round(3, lambda i: m.box((0.15, 0, 0.485), (0.05, 0.05, 0.12), 'Metal', GUN, bevel=0.01))
    m.lathe([(0.20, 0.55), (0.30, 0.575), (0.325, 0.61), (0.325, 0.79), (0.30, 0.83), (0.18, 0.86), (0, 0.865)], 'Plastic', WHITE, seg=48, smooth=28, alpha=1)
    m.lathe([(0.329, 0.665), (0.338, 0.675), (0.338, 0.725), (0.329, 0.735)], 'Metal', STEEL, seg=48, smooth=28, caps=False)
    m.lathe([(0.115, 0.85), (0.115, 0.885), (0.095, 0.90), (0, 0.90)], 'Metal', GOLD, seg=6, smooth=1)
    m.round(6, lambda i: m.cyl((0.245, 0, 0.848), 0.02, 0.02, 'Metal', DARK, seg=6))
    # Where the cord goes in and comes out.
    for s in (-1, 1):
        m.box((0, 0.33 * s, 0.70), (0.17, 0.08, 0.13), 'Plastic', DARK, bevel=0.02)
        m.box((0, 0.375 * s, 0.70), (0.13, 0.02, 0.06), 'Metal', GUN, bevel=0.006)
    # The grip, out to the side and down.
    m.tube([(0.28, 0, 0.72), (0.46, 0, 0.73), (0.60, 0, 0.68), (0.70, 0, 0.50), (0.76, 0, 0.24)], [0.085, 0.075, 0.078, 0.085, 0.078], 'Plastic', DARK, seg=16, smooth_path=6)
    for i in range(6):
        t = i / 5
        m.ring((0.675 + 0.078 * t, 0, 0.56 - 0.28 * t), 0.083, 0.012, 'Rubber', '#3a3f4a', seg=20, sides=6, rot=(0, 18 - 2 * t, 0))
    m.tube([(0.36, 0, 0.60), (0.44, 0, 0.52), (0.56, 0, 0.50)], [0.02, 0.018, 0.016], 'Metal', STEEL, seg=8, smooth_path=4)
    m.ring((0.33, 0, 0.70), 0.03, 0.008, 'Glow', WHITE, seg=16, sides=6, rot=(0, 90, 0), alpha=1)
    return m


def strip(m, long, col, x=0.0, z=0.70, start=-0.60):
    m.box((x, start + long / 2, z), (0.05, long, 0.018), 'Plastic', col, bevel=0.005)
    n = int(long / 0.045)
    for i in range(n):
        m.box((x, start + 0.03 + i * 0.045, z + 0.014), (0.046, 0.018, 0.018), 'Plastic', shade(col, 0.8), bevel=0.003, seg=1)


def handle(m):
    m.tube([(-0.17, -0.74, 0.70), (-0.10, -0.755, 0.70), (0, -0.76, 0.70), (0.10, -0.755, 0.70), (0.17, -0.74, 0.70)], [0.035, 0.042, 0.04, 0.042, 0.035], 'Plastic', WHITE, seg=14, smooth_path=4, alpha=1)
    m.box((0, -0.67, 0.70), (0.075, 0.15, 0.05), 'Plastic', DARK, bevel=0.015)
    for s in (-1, 1):
        m.ring((0.135 * s, -0.746, 0.70), 0.037, 0.007, 'Metal', GOLD, seg=16, sides=6, rot=(0, 90, 5 * s))


def Cord():
    m = Piece('Cord')
    strip(m, 1.9, '#e9edf2')
    handle(m)
    return m


# ---------------------------------------------------------------- what is tied to it. Each hangs from its own spot.

def loop(m):
    m.ring((0, 0, -0.02), 0.022, 0.005, 'Metal', GOLD, seg=16, sides=6, rot=(90, 0, 0))


def Long():
    m = Piece('Long')
    loop(m)
    pts = [(math.cos(a) * (0.085 + 0.0065 * a), 0.01 * math.sin(a * 0.5), -0.19 + math.sin(a) * (0.085 + 0.0065 * a)) for a in (i * 0.35 for i in range(48))]
    m.tube(pts, 0.013, 'Plastic', '#ffd23e', seg=8, flat=1.6)
    m.ball(pts[-1], 0.022, 'Metal', GOLD, seg=12)
    return m


def Left():
    m = Piece('Left')
    loop(m)
    c = Vector((0, 0, -0.17))
    m.lathe([(0.125, -0.014), (0.13, 0), (0.125, 0.014)], 'Metal', '#4b5564', c=tuple(c), seg=36, rot=(90, 0, 0), smooth=30)
    arc = [c + Vector((math.cos(a) * 0.08, -0.02, math.sin(a) * 0.08)) for a in (math.radians(-60 + i * 12) for i in range(20))]
    m.tube(arc, 0.014, 'Glow', '#7dffb0', seg=8)
    e, d = arc[-1], (arc[-1] - arc[-2]).normalized()
    q = d.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.036, radius2=0.001, depth=0.06)
    m.add(bm, 'Glow', '#7dffb0', Matrix.Translation(e + d * 0.02) @ q)
    return m


def Double():
    m = Piece('Double')
    loop(m)
    for s, col in ((-1, '#ff7a3a'), (1, '#ffd23e')):
        m.box((0.035 * s, 0.0, -0.17), (0.042, 0.016, 0.25), 'Plastic', col, bevel=0.005, rot=(0, -7 * s, 0))
        for i in range(8):
            m.box((0.035 * s + 0.0035 * s * (i - 3.5) * -0.9 * -1, -0.012, -0.075 - i * 0.027), (0.036, 0.014, 0.012), 'Plastic', shade(col, 0.75), bevel=0.003, seg=1, rot=(0, -7 * s, 0))
    m.box((0, 0, -0.055), (0.12, 0.04, 0.035), 'Metal', STEEL, bevel=0.01)
    return m


def Bell():
    m = Piece('Bell')
    loop(m)
    m.lathe([(0.105, -0.235), (0.11, -0.225), (0.095, -0.20), (0.075, -0.14), (0.06, -0.085), (0.035, -0.055), (0, -0.045)], 'Metal', GOLD, seg=36, smooth=40)
    m.ring((0, 0, -0.215), 0.1, 0.006, 'Metal', '#a87424', seg=32, sides=6)
    m.ball((0, 0, -0.245), 0.028, 'Metal', '#8a5a1c', seg=14)
    return m


def Horn():
    m = Piece('Horn')
    loop(m)
    c = [(-0.12, 0, -0.10), (-0.07, 0, -0.18), (0.01, 0, -0.205), (0.085, 0, -0.165), (0.12, 0, -0.085)]
    m.tube(c, [0.014, 0.024, 0.036, 0.05, 0.062], 'Plastic', '#efe2c4', seg=18, smooth_path=6)
    m.ring((0.122, 0, -0.08), 0.062, 0.009, 'Metal', GOLD, seg=24, sides=8, rot=(0, 24, 0))
    m.ring((0.035, 0, -0.195), 0.041, 0.007, 'Metal', GOLD, seg=20, sides=6, rot=(0, 72, 0))
    m.cyl((-0.125, 0, -0.09), 0.017, 0.03, 'Metal', GOLD, seg=12, rot=(0, -30, 0))
    m.tube([(-0.09, 0, -0.14), (-0.04, 0, -0.06), (0, 0, -0.035), (0.05, 0, -0.06), (0.09, 0, -0.12)], 0.005, 'Rubber', '#8a3b2a', seg=6, smooth_path=4)
    return m


def Net():
    m = Piece('Net')
    loop(m)
    c = Vector((0, 0, -0.185))
    m.ring(tuple(c), 0.125, 0.013, 'Plastic', '#4ab8ff', seg=36, sides=8, rot=(90, 0, 0))
    for i in range(-3, 4):
        x = i * 0.034
        h = math.sqrt(max(0, 0.12 ** 2 - x * x))
        m.tube([c + Vector((x, 0, -h)), c + Vector((x * 1.05, 0.03, 0)), c + Vector((x, 0, h))], 0.0045, 'Plastic', WHITE, seg=5, smooth_path=4)
        m.tube([c + Vector((-h, 0, x)), c + Vector((0, 0.03, x * 1.05)), c + Vector((h, 0, x))], 0.0045, 'Plastic', WHITE, seg=5, smooth_path=4)
    return m


CORDS = {'Long': Long, 'Left': Left, 'Double': Double, 'Bell': Bell, 'Horn': Horn, 'Net': Net}
