"""One player's station, and the hall around both. python3 station.py [things] writes Models.bytes; with `things`, those are made anew as well.

Where everything is has to match Place in Sim/Rules.cs.
"""
import os, sys, subprocess
import numpy as np
from clay import *

HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Belt', 'Models.bytes')
MOUTH, END, HALF, SIDE, FAR, NEAR, GONE = 2.35, -1.75, 0.48, 1.18, 1.25, -0.55, 2.45
MINT, CREAM, TRIM = paint('#8fb8a4', 0.62), paint('#ecdfc2', 0.6), paint('#ffffff', 0.6, of=1.0)
STEEL, DARK, RUBBER, BLACK = paint('#b9bfc4', 0.7, 1.0), paint('#3a3d45', 0.45), paint('#4a464c', 0.22), paint('#08070a', 0.05)
WOOD, FLOOR, WALL, HAZARD = paint('#9a6238', 0.4), paint('#7a5140', 0.5), paint('#d8c49a', 0.25), paint('#f0b92c', 0.5)
TOP, WIDE = 0.05, 0.42  # how high belts lie, and half as wide as a side one


def belt(m, x0, x1, z0, z1, along):
    """Flat rubber. uv: across, and metres along it."""
    if along == 'z': c = [(x0, TOP, z0), (x1, TOP, z0), (x1, TOP, z1), (x0, TOP, z1)]; uv = [(0, z0), (1, z0), (1, z1), (0, z1)]
    else: s = np.sign(x1); c = [(x0, TOP, z0), (x1, TOP, z0), (x1, TOP, z1), (x0, TOP, z1)]; uv = [(0, -abs(x0)), (0, -abs(x1)), (1, -abs(x1)), (1, -abs(x0))]
    n = 14; m.panel(c, RUBBER, uv, cut=(n, n), looks=(0, 1, 0), open_=0.92)


def station():
    m = Mesh()
    # The desk, in pieces round the belts and the hole
    H = 0.0; hole = (SIDE - 0.42, SIDE + 0.42, NEAR - 0.40, NEAR + 0.40)
    for x0, x1, z0, z1 in ((-2.75, 2.75, NEAR + 0.40, 2.75), (-2.75, hole[0], -2.05, NEAR + 0.40), (hole[1], 2.75, -2.05, NEAR + 0.40), (hole[0], hole[1], -2.05, NEAR - 0.40)): m.panel([(x0, H, z0), (x1, H, z0), (x1, H, z1), (x0, H, z1)], MINT, cut=(12, 12), looks=(0, 1, 0))
    m.box((-2.80, -0.55, -2.12), (2.80, 0.03, -2.03), CREAM, 0.03); m.box((-2.80, -0.17, -2.145), (2.80, -0.07, -2.10), TRIM, 0.02)
    for s in (-1, 1): m.box((min(s * 2.75, s * 2.83), -0.55, -2.12), (max(s * 2.75, s * 2.83), 0.03, 2.8), CREAM, 0.03)
    # Rails along the belts
    r = lambda x0, x1, z0, z1, mat=STEEL, h=0.085: m.box((x0, 0, z0), (x1, h, z1), mat, 0.018)
    for s in (-1, 1):
        lo, hi = sorted((s * HALF, s * (HALF + 0.055))); gaps = [FAR, NEAR] if s < 0 else [FAR]; z = END - 0.1
        for g in sorted(gaps): r(lo, hi, z, g - WIDE); z = g + WIDE
        r(lo, hi, z, MOUTH)
    for s, z in ((-1, FAR), (-1, NEAR), (1, FAR)):
        for e in (-1, 1): a, b = sorted((z + e * WIDE, z + e * (WIDE + 0.055))); r(*sorted((s * HALF, s * 2.40)), a, b)
        # The hatch it all goes into
        x0, x1 = sorted((s * 2.22, s * 2.72)); m.box((x0, 0, z - 0.60), (x1, 0.60, z - 0.44), CREAM, 0.03); m.box((x0, 0, z + 0.44), (x1, 0.60, z + 0.60), CREAM, 0.03); m.box((x0, 0.50, z - 0.60), (x1, 0.66, z + 0.60), CREAM, 0.04)
        m.box((min(s * 2.60, s * 2.72), 0, z - 0.5), (max(s * 2.60, s * 2.72), 0.6, z + 0.5), BLACK, 0.01); m.box((x0 + 0.05, 0.655, z - 0.5), (x1 - 0.05, 0.69, z + 0.5), TRIM, 0.02)
        for k in range(7): c = z - 0.38 + k * 0.127; m.box((min(s * 2.235, s * 2.25), 0.20, c - 0.055), (max(s * 2.235, s * 2.25), 0.5, c + 0.055), DARK, 0.005, 1)
    # The trash: a hole with a striped edge
    x0, x1, z0, z1 = hole; w = 0.085
    for a0, a1, b0, b1, ax in ((x0 - w, x1 + w, z0 - w, z0, 0), (x0 - w, x1 + w, z1, z1 + w, 0), (x0 - w, x0, z0, z1, 2), (x1, x1 + w, z0, z1, 2)):
        n = 9 if ax == 0 else 7; e = np.linspace((a0, b0)[ax // 2], (a1, b1)[ax // 2], n + 1)
        for k in range(n):
            lo, hi = [a0, 0, b0], [a1, 0.075, b1]; lo[ax], hi[ax] = e[k], e[k + 1]; m.box(lo, hi, HAZARD if k % 2 == 0 else DARK, 0.012, 1)
    for a, b, look in (((x0, z0), (x1, z0), (0, 0, 1)), ((x0, z1), (x1, z1), (0, 0, -1)), ((x0, z0), (x0, z1), (1, 0, 0)), ((x1, z0), (x1, z1), (-1, 0, 0))):
        m.panel([(a[0], -0.8, a[1]), (b[0], -0.8, b[1]), (b[0], 0.02, b[1]), (a[0], 0.02, a[1])], paint('#57504a', 0.3), open_=(0.02, 0.02, 0.8, 0.8), looks=look)
    m.panel([(x0, -0.8, z0), (x1, -0.8, z0), (x1, -0.8, z1), (x0, -0.8, z1)], BLACK, looks=(0, 1, 0), open_=0.05)
    # Where it all comes from, and the box for what nobody took
    m.box((-0.95, 0, MOUTH), (-0.50, 0.95, 3.1), CREAM, 0.05); m.box((0.50, 0, MOUTH), (0.95, 0.95, 3.1), CREAM, 0.05); m.box((-0.95, 0.70, MOUTH), (0.95, 1.12, 3.1), CREAM, 0.06); m.box((-0.72, 0.80, MOUTH - 0.02), (0.72, 1.02, MOUTH + 0.05), TRIM, 0.03)
    m.panel([(-0.52, 0, MOUTH + 0.45), (0.52, 0, MOUTH + 0.45), (0.52, 0.75, MOUTH + 0.45), (-0.52, 0.75, MOUTH + 0.45)], BLACK, looks=(0, 0, -1), open_=0.1)
    for k in range(7): c = -0.44 + k * 0.147; m.box((c - 0.066, 0.42, MOUTH + 0.04), (c + 0.066, 0.75, MOUTH + 0.055), DARK, 0.005, 1)
    m.tube([(-HALF, -0.01, END - 0.02), (HALF, -0.01, END - 0.02)], 0.058, STEEL)
    m.panel([(-HALF, 0.012, END - 0.28), (HALF, 0.012, END - 0.28), (HALF, 0.012, END - 0.06), (-HALF, 0.012, END - 0.06)], BLACK, looks=(0, 1, 0), open_=0.1)
    # Posts the signs stand on
    for x, z in ((-1.45, FAR), (-1.45, NEAR), (1.45, FAR), (1.45, NEAR)):
        for s in (-1, 1): m.tube([(x + s * 0.5, 0, z + 0.60), (x + s * 0.5, 0.42, z + 0.66)], 0.028, STEEL)
    # Small things that make it a workplace
    m.lathe([(0.0, 0.05), (0.10, 0.05), (0.115, 0.03), (0.115, 0.0)][::-1], TRIM, (-2.3, 0, -1.5)); m.lathe([(0.0, 0.10), (0.05, 0.095), (0.065, 0.05)][::-1], paint('#d23c2c', 0.8), (-2.3, 0, -1.5))
    for k, c in enumerate(('#e9b53a', '#d8553a', '#4d8fa8')): m.ball((-1.98 + k * 0.16, 0.012, -1.55), 0.045, paint(c, 0.8, glow=0.25))
    m.box((1.75, 0, -1.72), (2.35, 0.03, -1.30), WOOD, 0.012); m.box((1.79, 0.03, -1.70), (2.31, 0.036, -1.36), paint('#efe8d6', 0.1), 0.002, 1); m.box((1.95, 0.03, -1.36), (2.15, 0.06, -1.29), STEEL, 0.012)
    for k in range(5): m.box((1.86, 0.036, -1.47 - k * 0.045), (2.24 - 0.05 * (k % 3), 0.0375, -1.46 - k * 0.045), DARK, 0.0004, 1)
    return m.done()


def belts():
    a = Mesh(); belt(a, -HALF, HALF, END - 0.02, MOUTH + 0.45, 'z')
    b = Mesh()
    for s, z in ((-1, FAR), (-1, NEAR), (1, FAR)): belt(b, s * (HALF - 0.0), s * 2.62, z - WIDE, z + WIDE, 'x')
    return a.done(), b.done()


def sign():
    """The case of one, standing on its lower edge's middle; and its two plates, hinged at y = 0."""
    m = Mesh(); w, h = 0.62, 0.235
    m.box((-w - 0.06, -h - 0.055, 0.02), (w + 0.06, h + 0.055, 0.10), CREAM, 0.03); m.box((-w - 0.06, h + 0.015, -0.05), (w + 0.06, h + 0.06, 0.05), CREAM, 0.02); m.box((-w - 0.06, -h - 0.06, -0.05), (w + 0.06, -h - 0.015, 0.05), CREAM, 0.02)
    for s in (-1, 1): m.box((min(s * w, s * (w + 0.06)), -h - 0.05, -0.05), (max(s * w, s * (w + 0.06)), h + 0.05, 0.05), CREAM, 0.02); m.tube([(s * (w - 0.0), 0, -0.01), (s * (w + 0.075), 0, -0.01)], 0.028, STEEL)
    out = [m.done()]
    for up in (1, -1):
        f = Mesh(); g = 0.004
        for front in (True, False):
            z = 0.0 if front else 0.006; q = [(-w, g if up > 0 else -h, z), (w, g if up > 0 else -h, z), (w, h if up > 0 else -g, z), (-w, h if up > 0 else -g, z)]
            uv = [(0, 0.5 if up > 0 else 0), (1, 0.5 if up > 0 else 0), (1, 1 if up > 0 else 0.5), (0, 1 if up > 0 else 0.5)]
            if front: f.panel(q, paint('#ffffff', 0.45), uv, looks=(0, 0, -1))
        out.append(f.done())
    return out


def lid():
    m = Mesh(); m.box((-0.43, 0, -0.41), (0.43, 0.05, 0.41), DARK, 0.02); m.box((-0.12, 0.05, -0.30), (0.12, 0.08, -0.24), HAZARD, 0.012); return m.done()


def hall():
    m = Mesh(); m.panel([(-16, -0.95, -8), (16, -0.95, -8), (16, -0.95, 5.2), (-16, -0.95, 5.2)], FLOOR, cut=(20, 10), looks=(0, 1, 0))
    m.panel([(-16, -0.95, 5.2), (16, -0.95, 5.2), (16, 6, 5.2), (-16, 6, 5.2)], WALL, cut=(20, 6), looks=(0, 0, -1)); m.box((-16, 0.95, 5.10), (16, 1.10, 5.2), WOOD, 0.03); m.box((-16, -0.95, 5.12), (16, 0.95, 5.2), paint('#4f7f78', 0.4), 0.02)
    # What feeds the two mouths: a duct along the wall
    for s in (-1, 1): m.box((s * 3.15 - 0.62, 0.15, 2.95), (s * 3.15 + 0.62, 0.92, 5.15), paint('#7f9f92', 0.5), 0.06)
    # A rail between the two, low enough to throw over
    m.box((-0.05, -0.95, -2.1), (0.05, 0.16, 2.8), WOOD, 0.03); m.tube([(0, 0.30, -2.05), (0, 0.30, 2.75)], 0.03, STEEL)
    for z in (-1.95, -0.4, 1.15, 2.65): m.tube([(0, 0.1, z), (0, 0.30, z)], 0.022, STEEL)
    # The loudspeaker on its pole
    horn = [(0.05, 0.16), (0.08, 0.10), (0.12, -0.05), (0.21, -0.20), (0.36, -0.36), (0.38, -0.37), (0.36, -0.34), (0.19, -0.17), (0.07, -0.02)][::-1]
    m.tube([(0, 0.1, 3.0), (0, 0.95, 3.0)], 0.045, DARK); m.lathe(horn, CREAM, (0, 1.0, 2.95), 'z', 36); m.ball((0, 1.0, 2.86), 0.07, paint('#d23c2c', 0.7))
    return m.done()


def main():
    if 'things' in sys.argv or not os.path.exists(os.path.join(HERE, 'work', 'things.bytes')): subprocess.run([sys.executable, 'things.py'], cwd=HERE, check=True)
    all_ = load(os.path.join(HERE, 'work', 'things.bytes'))
    s = list(station()); s[2] = s[2].copy(); s[2][:, 3] = np.minimum(s[2][:, 3], openness(s[0], s[1], s[5], 48, 0.6)); all_['station'] = tuple(s)
    all_['belt'], all_['sides'] = belts(); all_['sign'], all_['upper'], all_['lower'] = sign(); all_['lid'] = lid()
    h = hall(); all_['hall'] = h
    print(save(OUT, all_), 'bytes')


if __name__ == '__main__': main()
