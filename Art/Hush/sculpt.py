"""Heads and hair, sculpted as distance fields: every shape is a function saying how far a spot is from it, they are run together
with soft joins, and the surface where that comes to nought is taken off a grid of small cubes (pip install scikit-image).

Everything is made at the man's size, round the skeleton of Base Male (its head bone at 1.565); people.py shrinks it for a woman.
"""
import numpy as np
from skimage import measure

VOXEL = 0.0016
EYE, EYE_R = np.array([0.0318, -0.0705, 1.688]), 0.0118  # the left one; the right is its mirror


def v(*a): return np.array(a, float)


def ellipsoid(p, c, r):
    q = (p - c) / r
    k0 = np.sqrt((q * q).sum(-1)); k1 = np.sqrt(((q / r) ** 2).sum(-1))
    return k0 * (k0 - 1) / np.maximum(k1, 1e-9)


def capsule(p, a, b, ra, rb=None):
    a, b = np.asarray(a, float), np.asarray(b, float)
    rb = ra if rb is None else rb
    ab = b - a; t = np.clip((p - a) @ ab / (ab @ ab), 0, 1)
    d = p - a - t[..., None] * ab
    return np.sqrt((d * d).sum(-1)) - (ra + (rb - ra) * t)


def chain(p, points, radii):
    return np.minimum.reduce([capsule(p, a, b, ra, rb) for a, b, ra, rb in zip(points, points[1:], radii, radii[1:])])


def smin(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b + (a - b) * h - k * h * (1 - h)


def smax(a, b, k): return -smin(-a, -b, k)


def mirrored(p):
    """Folds the right side onto the left, so that what's sculpted on one is on both."""
    q = p.copy(); q[..., 0] = np.abs(q[..., 0]); return q


# ---------------------------------------------------------------- a head

FACE = dict(jaw=1.0, chin=0.94, nose=1.0, nostril=1.0, lips=1.0, brow=1.0, cheek=1.0, wide=1.0, female=False)


def lips(face):
    """The line the mouth makes and the ridges of the two lips, left half."""
    k = face['lips']
    return dict(line=[v(0.0, -0.0950, 1.6150), v(0.0110, -0.0920, 1.6158), v(0.0240 * (0.9 + 0.1 * k), -0.0810, 1.6161)],
                upper=([v(0.0, -0.0930, 1.6195), v(0.0065, -0.0932, 1.6208), v(0.0225 * (0.9 + 0.1 * k), -0.0810, 1.6166)], [0.0047 * k, 0.0049 * k, 0.0030]),
                lower=([v(0.0, -0.0918, 1.6090), v(0.0080, -0.0908, 1.6093), v(0.0200, -0.0815, 1.6136)], [0.0054 * k, 0.0052 * k, 0.0030]))


def head_field(p, face):
    f = {**FACE, **face}; fem = f['female']
    q = mirrored(p)
    wide = f['wide']
    d = ellipsoid(p, v(0, 0.010, 1.722), v(0.076 * wide, 0.096, 0.088))
    d = smin(d, ellipsoid(p, v(0, -0.026, 1.668), v(0.063 * wide, 0.062, 0.074)), 0.020)
    d = smin(d, ellipsoid(p, v(0, -0.028, 1.740), v(0.060 * wide, 0.058, 0.050)), 0.020)  # forehead
    # the jaw: from under the ear round to the chin
    j = f['jaw']
    angle = v(0.048 * j * wide, -0.006, 1.625 if not fem else 1.628)
    d = smin(d, chain(q, [v(0.056 * wide, 0.008, 1.668), angle, v(0.020 * j, -0.062, 1.594), v(0.0, -0.072, 1.591)], [0.014, 0.019 * j, 0.0175 * f['chin'], 0.0175 * f['chin']]), 0.018)
    d = smin(d, ellipsoid(p, v(0, -0.040, 1.622), v(0.040 * j, 0.044, 0.034)), 0.020)
    c = f['chin']
    d = smin(d, ellipsoid(p, v(0, -0.0745, 1.5915), v(0.021 * c, 0.0175 * c, 0.0165 * c)), 0.011)
    d = smin(d, ellipsoid(p, v(0, -0.064, 1.619), v(0.033, 0.029, 0.029)), 0.014)  # round the mouth
    k = f['cheek']
    d = smin(d, ellipsoid(q, v(0.038 * wide, -0.052, 1.662), v(0.025 * k, 0.029 * k, 0.021)), 0.022)
    d = smin(d, ellipsoid(q, v(0.026 * wide, -0.056, 1.636), v(0.020, 0.028, 0.024)), 0.024)  # the soft of the cheek
    b = f['brow']
    d = smin(d, chain(q, [v(0.0, -0.0815, 1.7040), v(0.024, -0.0808, 1.7090), v(0.048 * wide, -0.0685, 1.7080)], [0.0092 * b, 0.0094 * b, 0.0065 * b]), 0.016)
    # the neck
    r = 0.046 if fem else 0.056
    d = smin(d, capsule(p, v(0, 0.016, 1.470), v(0, 0.006, 1.645), r * 1.04, r * 0.97), 0.016)
    # the eyes' hollows
    d = smax(d, -ellipsoid(q, v(EYE[0], -0.092, 1.6875), v(0.0165, 0.0190, 0.0105)), 0.007)
    # the nose
    n, ns = f['nose'], f['nostril']
    tip = v(0, -0.0945 - 0.0105 * n, 1.6500 - 0.002 * (n - 1) * 5)
    d = smin(d, capsule(p, v(0, -0.0870, 1.6980), tip + v(0, 0.0015, 0.004), 0.0052, 0.0072 * (0.8 + 0.2 * n)), 0.0075)
    d = smin(d, ellipsoid(p, tip, v(0.0090 * ns, 0.0090, 0.0080)), 0.0055)
    d = smin(d, ellipsoid(q, v(0.0112 * ns, -0.0935, 1.6462), v(0.0076 * ns, 0.0085, 0.0068)), 0.0045)
    d = smax(d, -ellipsoid(q, v(0.0064 * ns, -0.1000, 1.6398), v(0.0038 * ns, 0.0050, 0.0026)), 0.0022)
    # the mouth
    d = smax(d, -capsule(p, v(0, -0.101, 1.6365), v(0, -0.101, 1.6255), 0.0022), 0.0035)  # the groove above it
    m = lips(f)
    for points, radii in (m['upper'], m['lower']): d = smin(d, chain(q, points, radii), 0.0032)
    d = smax(d, -chain(q, [x + v(0, -0.0032, 0) for x in m['line']], [0.0026, 0.0022, 0.0012]), 0.0016)
    d = smax(d, -ellipsoid(p, v(0, -0.0975, 1.5995), v(0.017, 0.0085, 0.0040)), 0.006)  # the dip under the lip
    # the ears
    e = q - v(0.0755 * wide, 0.010, 1.6755)
    a = -0.24  # tipped back
    y, z = e[..., 1] * np.cos(a) - e[..., 2] * np.sin(a), e[..., 1] * np.sin(a) + e[..., 2] * np.cos(a)
    e = np.stack([e[..., 0] - y * 0.22, y, z], -1)
    ear = ellipsoid(e, v(0.0025, 0.0030, 0.0), v(0.0062, 0.0185, 0.0300))
    ear = smax(ear, -ellipsoid(e, v(0.0095, -0.0010, -0.002), v(0.0060, 0.0105, 0.0175)), 0.0025)
    ear = smin(ear, ellipsoid(e, v(0.0006, -0.0010, -0.0245), v(0.0050, 0.0085, 0.0085)), 0.004)
    ear = smin(ear, ellipsoid(e, v(0.0060, -0.0135, -0.004), v(0.0035, 0.0040, 0.0060)), 0.002)
    d = smin(d, ear + 0.0004, 0.0035)
    return d


def surface(field, lo, hi, voxel=VOXEL):
    """The surface of a field within a box: corners and triangles, facing out."""
    lo, hi = np.asarray(lo, float), np.asarray(hi, float)
    n = np.ceil((hi - lo) / voxel).astype(int) + 1
    axes = [lo[i] + np.arange(n[i]) * voxel for i in range(3)]
    grid = np.empty(n, np.float32)
    for i in range(n[0]):  # a slice at a time, to spare the memory
        p = np.stack(np.meshgrid(axes[0][i:i + 1], axes[1], axes[2], indexing='ij'), -1)[0]
        grid[i] = field(p)
    grid[[0, -1]] = np.maximum(grid[[0, -1]], voxel); grid[:, [0, -1]] = np.maximum(grid[:, [0, -1]], voxel); grid[:, :, [0, -1]] = np.maximum(grid[:, :, [0, -1]], voxel)  # shut at the box
    verts, faces, _, _ = measure.marching_cubes(grid, 0.0, spacing=(voxel,) * 3)
    verts = verts + lo
    a, b, c = (verts[faces[:, i]] for i in range(3))
    if (np.cross(b - a, c - a) * (a + b + c - 3 * verts.mean(0))).sum() < 0: faces = faces[:, ::-1]
    return verts, faces


def head(face):
    return surface(lambda p: head_field(p, face), (-0.098, -0.125, 1.485), (0.098, 0.118, 1.820))


# ---------------------------------------------------------------- what lies on the face: built, not sculpted

def sphere(centre, r, seg=14, rings=9):
    vs = [centre + v(0, -r, 0)]
    for j in range(1, rings):
        a = j / rings * np.pi
        for i in range(seg):
            b = i / seg * 2 * np.pi
            vs.append(centre + r * v(np.sin(a) * np.cos(b), -np.cos(a), np.sin(a) * np.sin(b)))
    vs.append(centre + v(0, r, 0))
    fs = [[0, 1 + i, 1 + (i + 1) % seg] for i in range(seg)]
    for j in range(rings - 2):
        for i in range(seg):
            a, b = 1 + j * seg + i, 1 + j * seg + (i + 1) % seg
            fs.append([a, a + seg, b + seg, b])
    last = len(vs) - 1
    fs += [[1 + (rings - 2) * seg + (i + 1) % seg, 1 + (rings - 2) * seg + i, last] for i in range(seg)]
    return np.array(vs), [f[::-1] for f in fs]


def lid(side, upper, open_=1.14, seg=10):
    """A band of skin over the eyeball, from the lash line to where it goes under the brow. Returns corners, faces, the lash line."""
    c = EYE * v(side, 1, 1); r = EYE_R + 0.0009
    rows = []
    azim = np.linspace(-1.12, 1.12, seg + 1)  # round the eye, the inner corner first for the left one
    for k, (grow, rise) in enumerate(((0.0004, 0.0), (0.0013, 0.10), (0.0012, 0.45), (-0.0002, 0.85))):
        row = []
        for a in azim:
            u = a / 1.12
            edge = (0.36 - 0.05 * u * u) * (1 - u ** 4) * open_ + 0.04 * u * side if upper else -(0.27 * (1 - u ** 4)) * open_ + 0.04 * u * side
            top = 0.95 if upper else -0.75
            el = edge + (top - edge) * rise
            rr = r + grow
            row.append(c + rr * v(np.sin(a) * np.cos(el), -np.cos(a) * np.cos(el), np.sin(el)))
        rows.append(row)
    vs = np.array([p for row in rows for p in row]); n = seg + 1
    fs = []
    for j in range(len(rows) - 1):
        for i in range(seg):
            q = [j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i]
            fs.append(q if upper else q[::-1])
    return vs, fs, vs[:n]


# ---------------------------------------------------------------- hair

def hairline(p, style):
    """The height below which there is no hair, at this way round the head."""
    round_ = np.abs(np.arctan2(p[..., 0], -(p[..., 1] - 0.012)))  # 0: straight ahead
    at = [0.0, 0.45, 0.80, 1.05, 1.30, 1.55, 1.85, 2.30, 3.15]
    high = dict(short=[1.770, 1.772, 1.752, 1.720, 1.672, 1.706, 1.690, 1.640, 1.625],
                receding=[1.778, 1.792, 1.772, 1.730, 1.680, 1.706, 1.690, 1.645, 1.630],
                swept=[1.772, 1.768, 1.745, 1.712, 1.668, 1.700, 1.672, 1.625, 1.610],
                bob=[1.750, 1.748, 1.735, 1.640, 1.590, 1.585, 1.590, 1.592, 1.595],
                tied=[1.768, 1.766, 1.742, 1.708, 1.690, 1.705, 1.672, 1.635, 1.622],
                long=[1.766, 1.758, 1.730, 1.660, 1.540, 1.470, 1.440, 1.430, 1.420],
                crop=[1.768, 1.770, 1.752, 1.724, 1.690, 1.712, 1.694, 1.655, 1.640])[style]
    return np.interp(round_, at, high)


def hair_field(p, style, face):
    wide = {**FACE, **face}['wide']
    thick = dict(short=0.0070, receding=0.0048, swept=0.0100, bob=0.0130, tied=0.0075, long=0.0120, crop=0.0036)[style]
    skull = ellipsoid(p, v(0, 0.010, 1.722), v(0.076 * wide + thick, 0.096 + thick, 0.088 + thick))
    back = ellipsoid(p, v(0, 0.020, 1.690), v(0.070 * wide + thick, 0.082 + thick, 0.085))
    d = smin(skull, back, 0.02)
    if style == 'swept': d = smin(d, ellipsoid(p, v(0.012, -0.050, 1.797), v(0.050, 0.046, 0.026)), 0.02)
    if style == 'short': d = smin(d, ellipsoid(p, v(-0.006, -0.045, 1.792), v(0.052, 0.046, 0.022)), 0.015)
    if style in ('bob', 'long'):
        hang = ellipsoid(p, v(0, 0.022, 1.662), v(0.090 * wide, 0.093, 0.130))
        d = smin(d, hang, 0.02)
    if style == 'long':
        d = smin(d, chain(p, [v(0, 0.075, 1.66), v(0, 0.100, 1.53), v(0, 0.116, 1.40), v(0, 0.130, 1.30)], [0.062, 0.058, 0.044, 0.018]), 0.03)
        for s in (-1, 1): d = smin(d, chain(p, [v(s * 0.070, 0.0, 1.66), v(s * 0.082, -0.004, 1.55), v(s * 0.092, -0.045, 1.40)], [0.026, 0.028, 0.010]), 0.018)
    if style == 'tied':
        d = smin(d, ellipsoid(p, v(0, 0.112, 1.700), v(0.040, 0.036, 0.040)), 0.008)
    # nothing below the hairline, and nothing over the face
    d = smax(d, hairline(p, style) - p[..., 2], 0.006)
    if style in ('bob', 'long'):
        face_hole = ellipsoid(p, v(0, -0.105, 1.650), v(0.060 * wide, 0.070, 0.112))
        d = smax(d, -face_hole, 0.008)
    # off the ears
    q = mirrored(p)
    if style not in ('bob', 'long'): d = smax(d, -ellipsoid(q, v(0.088 * wide, 0.012, 1.672), v(0.026, 0.026, 0.040)), 0.004)
    # strands that stand a little proud of one another
    a = np.arctan2(p[..., 0], -(p[..., 1] - 0.012))
    ripple = 0.0009 * np.sin(a * 37 + p[..., 2] * 160) + 0.0007 * np.sin(a * 61 - p[..., 2] * 90 + 1.7)
    ripple *= np.clip((p[..., 2] - hairline(p, style)) / 0.02, 0, 1)  # none along the edge
    # hollow inside, where the head is
    inside = head_field(p, face)
    return smax(d + ripple, -(inside + 0.0028), 0.002)


def hair(style, face):
    lo, hi = (-0.112, -0.125, 1.28 if style == 'long' else 1.57), (0.112, 0.155, 1.845)
    return surface(lambda p: hair_field(p, style, face), lo, hi, 0.0019)
