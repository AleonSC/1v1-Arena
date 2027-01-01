"""The giant Easter egg that hides behind the bathroom's door, and peeks round it at whoever stares in there for too long: see Den/Sim/Peeker.cs, which has its size too.

Its lowest point is at the origin. It has no face: it's just an egg.
"""
from base import *

HIGH, WIDE_, MID = 1.35, 0.43, 0.43  # how high, half as wide, and how far up that is, in parts of its height
SIDES, ZIGS = 120, 12
SHELL, ROSE, SUN, MINT, GRAPE = '#f4ecd8', '#ef7f9a', '#f2b632', '#5fbfae', '#7d55b4'


def round_(z):
    """How far its shell is from the middle at that height."""
    t = (z / HIGH - MID) / (MID if z < MID * HIGH else 1 - MID); return WIDE_ * math.sqrt(max(0, 1 - t * t))


def on(z, a):
    """A spot on the shell, a radians round from the front, and the way out of it there."""
    slope = (round_(z + 1e-3) - round_(z - 1e-3)) / 2e-3; out = Vector((math.sin(a), -math.cos(a), -slope)).normalized()
    return Vector((math.sin(a) * round_(z), -math.cos(a) * round_(z), z)), out


def Shell(m):
    # Every line that's painted on it runs along the edges of its mesh, so that it's sharp: (how high, how far that goes up and down in a zigzag), and the colour from there on.
    bands = [(0.0, 0, GRAPE), (0.17, 0, SHELL), (0.20, 0, SUN), (0.27, 0.030, ROSE), (0.39, 0.030, SHELL), (0.47, 0, MINT), (0.50, 0, SHELL), (0.74, 0, MINT), (0.77, 0, SHELL), (1.00, 0.030, SUN), (1.09, 0.030, ROSE), (1.20, 0, SHELL), (1.23, 0, GRAPE), (HIGH, 0, None)]
    rows = []
    for (a, s, col), (b, t, _) in zip(bands, bands[1:]):
        n = max(1, round((b - a) / 0.022))
        rows += [(a + (b - a) * i / n, s + (t - s) * i / n, col) for i in range(n)]
    # Towards its ends the rings get closer, or it would have corners there.
    low = [(0.0025 * k * k, 0, GRAPE) for k in range(1, 5)]; rows = low + [r for r in rows if r[0] > 0.042 and r[0] < HIGH - 0.042] + [(HIGH - z, 0, GRAPE) for z, *_ in low[::-1]]
    bm = bmesh.new(); rings = []; step = SIDES // ZIGS
    for z, zig, _ in rows: rings.append([bm.verts.new(on(z + zig * (abs(2 * (k % step) / step - 1) * 2 - 1), 2 * math.pi * k / SIDES)[0]) for k in range(SIDES)])
    ends = bm.verts.new((0, 0, 0)), bm.verts.new((0, 0, HIGH)); cols = []
    for k in range(SIDES): j = (k + 1) % SIDES; bm.faces.new((ends[0], rings[0][j], rings[0][k])); cols += [GRAPE] * 3
    for (p, q), (_, _, col) in zip(zip(rings, rings[1:]), rows):
        for k in range(SIDES): j = (k + 1) % SIDES; bm.faces.new((p[k], p[j], q[j], q[k])); cols += [col] * 4
    for k in range(SIDES): j = (k + 1) % SIDES; bm.faces.new((rings[-1][k], rings[-1][j], ends[1])); cols += [GRAPE] * 3
    m.add(bm, 'Paint', SHELL, smooth=80); m.bins[(m.part, 'Paint')]['c'][-len(cols):] = [(*rgb(c), 0.0) for c in cols]


def spot_(m, z, a, r, col, deep=0.004, seg=16):
    """Something round that lies on the shell."""
    p, out = on(z, a); q = (-out).to_track_quat('Y', 'Z').to_matrix().to_4x4(); bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=seg * 2 // 3, radius=1)
    m.add(bm, 'Paint', col, Matrix.Translation(p) @ q @ scale(r, deep, r), smooth=80)


def Egg():
    m = Model('Egg'); m.part = 'Shell'; Shell(m)
    for k in range(18): spot_(m, 0.62, 2 * math.pi * (k + 0.5) / 18, 0.045, (ROSE, SUN, GRAPE)[k % 3]); spot_(m, 0.885, 2 * math.pi * k / 18, 0.036, (GRAPE, MINT, ROSE)[k % 3])
    for k in range(ZIGS): spot_(m, 0.335, 2 * math.pi * (k + 0.5) / ZIGS, 0.022, SHELL); spot_(m, 1.145, 2 * math.pi * (k + 0.5) / ZIGS, 0.016, SHELL)
    return m
