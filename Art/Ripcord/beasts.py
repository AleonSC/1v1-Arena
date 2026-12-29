"""The six beasts, sculpted here (see flesh.py for how). Each looks along -y and stands in the middle, its lowest spot at 0.

Their movement is one round of a wave that the shader (RipBeast) plays:  spot + s * one + s * s * two + k * three,  with
s = sin(time - phase) and k = cos(time - phase). It finds them in the texture coordinates: uv0 = phase, how far up the body;
uv1 = one.xy; uv2 = one.z, two.x; uv3 = two.yz; uv4 = three.xy; uv5 = three.z, how much of a flame that spot is (0 flesh, 1 it
burns away; 2 more where nothing burns round it). A vertex colour's alpha says how much it glows by itself.
"""
from flesh import *

FROM = {}
SIZE = {'Phoenix': 0.84, 'Wyvern': 0.92, 'Tortoise': 0.92, 'Stag': 0.97, 'Mammoth': 0.86, 'Octopus': 0.95}  # how much smaller each one gets than it was sculpted


def beast(f):
    FROM[f.__name__] = f
    return f


def plume(b, pts, n, long, wide, base, tip, up=(0, 0, 1), wisp=0.6, lag=0.0, spread=32, steps=3, start=0.12, fan=0.5):
    """A long tail feather: barbs along both sides of a bent quill, longest near its end."""
    way = curve(pts, n + 1); run = unit(np.gradient(way, axis=0)); t = np.linspace(0, 1, n + 1); on = t >= start; up = V(*up); k = np.sin(np.pi * np.clip(t * 0.8 + 0.05, 0, 1)) ** fan
    for s in (1, -1):
        side = unit(np.cross(run, up)) * s; a = np.radians(spread)
        b.blades(way[on], (run * math.cos(a) + side * math.sin(a))[on], (up + side * 0.25)[None].repeat(1, 0) if side.ndim == 1 else (up + side * 0.25)[on], (long * k)[on], wide, mix(paint(base), paint(tip), t[on, None] * 0.5), tip, 'flame', bend=0.10, steps=steps, both=True, wisp=wisp * (0.35 + 0.65 * t[on]), lag=lag * 0.4)
    b.horn(pts, [0.016] * (len(pts) - 1) + [0.004], base, tip, hold=np.asarray(pts, float), seg=5, fine=4)
    b.blades(way[-2:-1], run[-1], up, long * 1.5, wide * 2.4, tip, '#ffce5a', 'flame', bend=0.1, steps=5, both=True, wisp=wisp, lag=lag)


@beast
def Phoenix():
    b = Beast(0.013); deep, red, gold, pale = '#8f0f0c', '#e2411f', '#ff9a26', '#ffd35c'
    b.bones['root']['move'] = np.array([(0, 0, -0.055), (0, 0, 0), (0, -0.02, 0)])
    S, E, W, T = V(0.13, -0.12, 0.80), V(0.56, 0.05, 1.04), V(0.98, -0.18, 1.22), V(1.27, -0.10, 1.36)
    b.pair('arm', 'root', S, (0, 1, 0), (-30, -4, 0), 0.0); b.pair('fore', 'arm', E, (0, 1, 0), (-15, 7, 0), 0.45); b.pair('hand', 'fore', W, (0, 1, 0), (-17, 9, 0), 0.95)
    b.bone('neck', None, (0, -0.25, 0.86), (1, 0, 0), (5, 0, 0), 0.4); b.bone('head', 'neck', (0, -0.44, 1.08), (1, 0, 0), (-7, 0, 3), 0.7)
    tail = [(0, 0.42, 0.60), (0, 0.75, 0.52), (0, 1.05, 0.50), (0, 1.35, 0.56), (0, 1.7, 0.70)]
    b.chain('tail', tail, (1, 0, 0), [(4, 0, 0), (7, 0, 0), (9, 0, 0), (11, 0, 0)], 0.8, 0.5); b.pair('leg', 'root', (0.09, 0.12, 0.60), (1, 0, 0), (7, 0, 5), 0.6)
    b.guide(tail, [f'tail{i}' for i in range(4)])

    b.ball((0, -0.13, 0.76), (0.165, 0.24, 0.20), gold, 'root', turn=(28, 0, 0)); b.ball((0, 0.12, 0.665), (0.135, 0.30, 0.145), red, 'root', 0.08, turn=(14, 0, 0)); b.ball((0, 0.40, 0.60), (0.085, 0.17, 0.07), red, 'root', 0.06)
    b.limb([(0, -0.22, 0.86), (0, -0.36, 0.97), (0, -0.44, 1.07), (0, -0.50, 1.13)], [0.145, 0.115, 0.095, 0.085], gold, ['neck', 'neck', 'head'], 0.06, fine=3)
    C = V(0, -0.53, 1.155); h = lambda x, y, z: C + 1.28 * V(x, y + 0.475, z - 1.245)  # its head
    b.ball(C, (0.100, 0.142, 0.098), pale, 'head', 0.05, turn=(-6, 0, 0)); b.ball(h(0.045, -0.535, 1.288), (0.034, 0.082, 0.021), '#f26a1c', 'head', 0.02, turn=(-20, 20, -22), both=True)
    b.limb([S, E, W, T], [0.080, 0.058, 0.042, 0.016], red, ['arm', 'fore', 'hand'], 0.05, True, fine=4)
    b.limb([(0.09, 0.10, 0.60), (0.115, 0.20, 0.45)], [0.075, 0.035], red, 'leg', 0.04, True)
    b.skin(4200, keep=lambda p: ease(-p[:, 1], 0.36, 0.44))

    # beak, eyes, crest, talons
    b.horn([h(0, -0.54, 1.262), h(0, -0.625, 1.268), h(0, -0.69, 1.232), h(0, -0.700, 1.150)], [0.062, 0.048, 0.029, 0.003], '#ffc02e', '#5a1e0a', 'head', 10, flat=0.9)
    b.horn([h(0, -0.53, 1.212), h(0, -0.605, 1.188), h(0, -0.640, 1.170)], [0.042, 0.028, 0.003], '#e88a1e', '#5a1e0a', 'head', 8)
    b.bead(h(0.064, -0.545, 1.262), (0.013, 0.025, 0.013), '#fff0a0', 'head', 1.0, True, (10, 0, -14)); b.bead(h(0.058, -0.542, 1.262), (0.018, 0.050, 0.030), '#2a0503', 'head', 0, True, (10, 0, -14))
    n = 11; a = np.linspace(-1, 1, n)
    b.blades(np.stack([a * 0.07, C[1] + 0.04 + 0.08 * np.abs(a), C[2] + 0.085 - 0.05 * a * a], 1), np.stack([a * 0.5, 0.95 + 0 * a, 0.80 - 0.6 * np.abs(a)], 1), (0, -0.4, 1), 0.60 - 0.28 * np.abs(a), 0.10, red, '#ffc545', 'flame', bend=0.30, both=True, steps=6, wisp=0.8, lag=0.7, hold='head')
    for j, (x, y) in enumerate(((0.045, -0.13), (0.0, -0.15), (-0.045, -0.13), (0.0, 0.07))):
        f = V(0.115, 0.13, 0.29); e = f + V(x, y * 0.75, -0.055)
        b.horn([f, mix(f, e, 0.55) + V(0, 0, 0.028), e], [0.018, 0.016, 0.012], '#e8a02c', hold='leg', seg=6, both=True); b.horn([e, e + V(x * 0.25, y * 0.28, -0.012), e + V(x * 0.3, y * 0.36, -0.065)], [0.014, 0.010, 0.001], '#5a2412', '#1c0a08', 'leg', 6, both=True)
    b.horn([(0.115, 0.20, 0.46), (0.12, 0.185, 0.37), (0.115, 0.13, 0.285)], [0.026, 0.017, 0.018], '#e8a02c', hold='leg', seg=7, both=True)

    # its body, feather over feather
    p, n = b.spread(lambda p: 0.046 + 0.018 * ease(p[:, 1], -0.35, 0.2), lambda p, n: (np.abs(p[:, 0]) < 0.24) * (p[:, 1] > -0.55) * 1.0)
    neck = ease(-p[:, 1], 0.12, 0.34); flow = np.stack([0.25 * np.sign(p[:, 0]) * (np.abs(p[:, 0]) > 0.03), 1 - 0.55 * neck, -0.28 - 1.0 * neck], 1); flow -= n * (flow * n).sum(1, keepdims=True)
    back = ease(n[:, 2], -0.3, 0.6)[:, None]; c = mix(mix(paint('#ffb43a'), paint('#f0561a'), ease(p[:, 1], -0.35, 0.2)[:, None]), paint(deep), back * ease(p[:, 1], -0.45, -0.05)[:, None])
    b.blades(p - n * 0.006, unit(flow) + n * 0.20, n, 0.115 + 0.05 * ease(p[:, 1], -0.3, 0.3), 0.066, c * V(0.85, 0.6, 0.45), np.clip(c * V(1.1, 1.12, 1.1) + V(0.05, 0.06, 0.02), 0, 1), 'feather', bend=-0.10, steps=3)

    # wings: long feathers, and two rows that cover their roots
    for s in (1, -1):
        m = V(s, 1, 1); arm = curve([S, E, W, T], 40)
        spot = lambda u: np.stack([np.interp(u * 39, range(40), arm[:, i]) for i in range(3)], 1)
        out, over = unit(V(1, 0, 0.30)), V(-0.30, 0, 1)
        for row, (cnt, u0, u1, long, wide, lift, ca, cb, wisp) in enumerate(((22, 0.10, 1.0, 1.0, 0.115, 0.0, '#b01a10', '#ffb02a', 0.85), (20, 0.10, 0.96, 0.52, 0.095, 0.022, '#8f0f0c', '#ff6a1c', 0.25), (24, 0.06, 0.95, 0.28, 0.075, 0.040, '#d23a16', '#ffc545', 0.0))):
            u = np.linspace(u0, u1, cnt); th = np.radians(np.interp(u, [0, 0.33, 0.66, 0.85, 1.0], [100, 92, 72, 42, 6])); size = np.interp(u, [0, 0.33, 0.62, 0.86, 1.0], [0.32, 0.46, 0.58, 0.72, 0.66]) * long
            way = np.cos(th)[:, None] * out + np.sin(th)[:, None] * V(0, 1, -0.10); r = spot(u) + V(0, 0, lift - 0.01) + way * 0.01
            b.blades(r * m, way * m, over * m, size, wide * (0.8 + 0.4 * u), ca, cb, 'feather' if row else 'flame', bend=0.10 if row == 0 else 0.02, steps=6 - row, both=True, thick=0.07, wisp=wisp, lag=0.55 if row == 0 else 0.2)
        p, n = b.spread(0.05, lambda p, n: (p[:, 0] * s > 0.15) * (p[:, 2] > 0.7) * 1.0, 12000)
        way = np.stack([0.75 * np.sign(p[:, 0]), 0.6 + 0 * p[:, 0], 0.1 + 0 * p[:, 0]], 1); way -= n * (way * n).sum(1, keepdims=True); b.blades(p - n * 0.005, unit(way) + n * 0.16, n, 0.11, 0.062, '#e05a1c', '#ffd35c', 'feather', bend=-0.1, steps=3)

    # its tail: five plumes that burn at their ends
    for x, long, h in ((0, 1.25, 0.10), (0.20, 1.12, 0.02), (-0.20, 1.12, 0.02), (0.40, 0.92, -0.06), (-0.40, 0.92, -0.06)):
        u = np.linspace(0, 1, 5)
        plume(b, np.stack([x * u ** 1.3 * 1.5 + 0.02 * np.sign(x), 0.42 + long * u, 0.60 - 0.30 * u + (0.42 + h) * u ** 2.2], 1), 13, 0.24, 0.065, '#c4200f', '#ffb52e', wisp=0.9, lag=0.5)
    return b


def wing_skin(b, a, c, cols, sag=0.05, notch=0.2, rows=7, wide=7, lag=0.4, wisp=0.0, glow=0.0):
    """The skin between two fingers of a wing, each a way of spots: hollow along its free edge, and moving with both."""
    u, k = np.meshgrid(np.linspace(0, 1, rows), np.linspace(0, 1, wide), indexing='ij'); dip = np.sin(np.pi * k) ** 0.8; r = u * (1 - notch * dip)
    at_ = lambda pts: np.stack([np.interp(r * (rows * 4 - 1), range(rows * 4), curve(pts, rows * 4)[:, i]) for i in range(3)], -1)
    A, C = at_(a), at_(c); g = mix(A, C, k[..., None]); g[..., 2] -= sag * dip * r; vein = 1 - 0.45 * np.sin(np.pi * k) ** 0.5
    each = lambda f: mix(f(A.reshape(-1, 3)).reshape(rows, wide, -1), f(C.reshape(-1, 3)).reshape(rows, wide, -1), k[..., None])
    b.sheet(g, mix(paint(cols[0]), paint(cols[1]), (r ** 1.6)[..., None]) * vein[..., None], each(b.weights), each(b.when), glow * r ** 3, wisp * r ** 4, lag * r * dip)


@beast
def Wyvern():
    b = Beast(0.013); dark, teal, light, gold = '#062a36', '#0f6f68', '#27cfb0', '#e8b23a'
    b.bones['root']['move'] = np.array([(0, 0, -0.06), (0, 0, 0), (0, -0.02, 0)])
    S, E, W = V(0.12, -0.14, 0.93), V(0.48, 0.12, 1.24), V(0.86, -0.20, 1.46)
    b.pair('arm', 'root', S, (0, 1, 0), (-30, -3, 0), 0.0); b.pair('fore', 'arm', E, (0, 1, 0), (-13, 6, 0), 0.4); b.pair('hand', 'fore', W, (0, 1, 0), (-16, 8, 0), 0.85)
    neck = [(0, -0.26, 0.88), (0, -0.46, 1.00), (0, -0.60, 1.17), (0, -0.74, 1.27)]; b.chain('neck', neck, (1, 0, 0), [(4, 0, 0), (-7, 0, 3), (7, 0, -3)], 0.4, 0.35)
    b.bone('jaw', 'neck2', (0, -0.80, 1.235), (1, 0, 0), (5, 0, 0), 0.6)
    tail = [(0, 0.55, 0.74), (0, 0.88, 0.66), (0, 1.20, 0.60), (0, 1.52, 0.62), (0, 1.86, 0.78)]; b.chain('tail', tail, (0.8, 0, 0.6), [(5, 0, 0), (8, 0, 0), (10, 0, 0), (13, 0, 0)], 0.6, 0.5)
    b.pair('leg', 'root', (0.11, 0.38, 0.72), (1, 0, 0), (8, 0, 6), 0.7); b.pair('shin', 'leg', (0.17, 0.26, 0.48), (1, 0, 0), (-10, 0, 0), 1.0)

    b.ball((0, -0.08, 0.81), (0.17, 0.27, 0.19), teal, 'root', turn=(14, 0, 0)); b.ball((0, 0.22, 0.76), (0.125, 0.30, 0.135), teal, 'root', 0.08); b.ball((0, 0.48, 0.74), (0.105, 0.17, 0.105), teal, 'root', 0.06)
    b.limb(neck, [0.13, 0.092, 0.074, 0.066], teal, ['neck0', 'neck1', 'neck2'], 0.06, fine=4); b.limb(tail, [0.092, 0.066, 0.046, 0.030, 0.012], teal, [f'tail{i}' for i in range(4)], 0.05, fine=4, tint=dark)
    b.ball((0, -0.82, 1.30), (0.080, 0.125, 0.068), teal, 'neck2', 0.03, turn=(-10, 0, 0)); b.limb([(0, -0.86, 1.297), (0, -1.00, 1.268), (0, -1.10, 1.236)], [0.058, 0.046, 0.032], teal, 'neck2', 0.03, flat=((0, 0, 1), 0.8))
    b.limb([(0, -0.81, 1.235), (0, -0.94, 1.165), (0, -1.05, 1.125)], [0.042, 0.034, 0.018], teal, 'jaw', 0.012, flat=((0, 0, 1), 0.7))
    b.ball((0.045, -0.885, 1.343), (0.020, 0.075, 0.018), dark, 'neck2', 0.02, turn=(-14, 12, -10), both=True); b.ball((0.022, -1.085, 1.262), (0.013, 0.02, 0.012), teal, 'neck2', 0.012, both=True)
    b.limb([S, E, W], [0.082, 0.056, 0.040], teal, ['arm', 'fore'], 0.05, True, fine=4)
    b.limb([(0.10, 0.40, 0.72), (0.17, 0.26, 0.48)], [0.095, 0.056], teal, 'leg', 0.04, True); b.limb([(0.17, 0.26, 0.48), (0.165, 0.42, 0.29), (0.165, 0.34, 0.13)], [0.052, 0.032, 0.034], teal, 'shin', 0.03, True)
    b.skin(6500, keep=lambda p: ease(-p[:, 1], 0.70, 0.78))
    b.paints.append(lambda v, n, c, g, w: (np.where((np.arange(len(v)) < len(b.body['v']))[:, None], mix(c, mix(paint(dark), c, 0.35), ease(n[:, 2], 0.1, 0.9)[:, None]), c), g, w))

    # head: horns, teeth, eyes, and a mouth with fire in it
    b.horn([(0.045, -0.76, 1.345), (0.085, -0.62, 1.435), (0.125, -0.44, 1.46), (0.115, -0.27, 1.40)], [0.030, 0.026, 0.017, 0.002], '#a8761e', '#ffe39a', 'neck2', 8, both=True, rings=0.10, fine=5)
    b.horn([(0.068, -0.76, 1.29), (0.125, -0.66, 1.31), (0.150, -0.55, 1.29)], [0.020, 0.014, 0.001], '#a8761e', '#ffe39a', 'neck2', 6, both=True); b.horn([(0.058, -0.79, 1.24), (0.10, -0.70, 1.21), (0.115, -0.62, 1.17)], [0.016, 0.011, 0.001], '#a8761e', '#ffe39a', 'neck2', 6, both=True)
    b.horn([(0, -1.075, 1.262), (0, -1.10, 1.30), (0, -1.09, 1.345)], [0.015, 0.010, 0.001], '#a8761e', '#ffe39a', 'neck2', 6)
    for y, x, l in ((-1.095, 0.020, 0.040), (-1.05, 0.032, 0.028), (-1.005, 0.036, 0.032), (-0.96, 0.040, 0.024), (-0.915, 0.044, 0.022)):
        z = 1.232 + (-1.10 - y) * -0.20; b.horn([(x, y, z), (x, y + 0.004, z - l * 0.6), (x, y + 0.010, z - l)], [0.0075, 0.005, 0.0005], '#fff4d8', hold='neck2', seg=5, both=True, fine=1)
        z = 1.128 + (-1.05 - y) * -0.36; b.horn([(x * 0.8, y + 0.045, z), (x * 0.8, y + 0.045, z + l * 0.8)], [0.006, 0.0005], '#fff4d8', hold='jaw', seg=5, both=True, fine=1)
    b.bead((0, -0.92, 1.215), (0.030, 0.10, 0.030), '#8affe6', 'neck2', 0.9, turn=(-14, 0, 0))
    b.bead((0.060, -0.895, 1.318), (0.012, 0.027, 0.012), '#d8ffe8', 'neck2', 1.0, True, (-10, 0, -12)); b.bead((0.056, -0.893, 1.318), (0.013, 0.040, 0.021), '#021a1c', 'neck2', 0, True, (-10, 0, -12))

    # armour: scales on its back, wide plates down its throat and belly, spines all along
    p, n = b.spread(lambda p: 0.040 + 0.014 * (np.abs(p[:, 1] - 0.1) < 0.5) - 0.010 * (p[:, 1] > 1.2), lambda p, n: (np.abs(p[:, 0]) < 0.21) * (p[:, 1] > -0.76) * (p[:, 1] < 1.7) * (n[:, 2] > -0.45) * (np.abs(p[:, 2] - 0.62) < 0.9) * 1.0)
    way = np.stack([0 * p[:, 0], 1 + 0 * p[:, 0], np.where(p[:, 1] < -0.24, -0.9, -0.1)], 1); way -= n * (way * n).sum(1, keepdims=True); up = ease(n[:, 2], -0.4, 0.8)[:, None]; c = mix(paint('#138a78'), paint('#0a3a48'), up)
    b.blades(p - n * 0.006, unit(way) + n * 0.16, n, 0.095, 0.060, c * 0.55, np.clip(c * 1.5 + 0.06, 0, 1), 'feather', bend=-0.05, steps=3, thick=0.2)
    line = curve([(0, -0.93, 1.19)] + [(0, y, z) for y, z in ((-0.72, 1.20), (-0.545, 1.10), (-0.42, 0.93), (-0.34, 0.76), (-0.14, 0.625), (0.18, 0.625), (0.50, 0.635), (0.88, 0.595), (1.2, 0.553))], 34)[3:]
    run = unit(np.gradient(line, axis=0)); down = np.cross(run, V(1, 0, 0)); down *= -np.sign((down * V(0, 0.55, 1)).sum(1, keepdims=True)); size = np.interp(np.linspace(0, 1, len(line)), [0, 0.3, 0.45, 0.7, 1], [0.10, 0.15, 0.22, 0.17, 0.06])
    b.blades(line - down * 0.012, run + down * 0.10, down, 0.085, size * 1.25, '#9a6216', '#ffd873', 'scale', steps=3, thick=0.10)
    back = curve([(0, -0.74, 1.345), (0, -0.55, 1.215), (0, -0.40, 1.07), (0, -0.20, 1.01), (0, 0.10, 0.93), (0, 0.45, 0.85), (0, 0.88, 0.725), (0, 1.2, 0.645), (0, 1.52, 0.648), (0, 1.75, 0.735)], 30); run = unit(np.gradient(back, axis=0)); up = np.cross(V(1, 0, 0), run); t = np.linspace(0, 1, 30)
    b.blades(back - up * 0.02, up + run * 0.75, -run + up * 0.4, 0.06 + 0.13 * np.sin(np.pi * np.clip(t * 1.05 + 0.12, 0, 1)), 0.055, '#a8761e', '#ffe39a', 'spine', bend=-0.25, both=True, steps=3, thick=0.25)
    end = V(0, 1.86, 0.78)
    for s in (1, -1): b.blades(end[None], V(s * 0.75, 0.55, 0.30), V(0, -0.5, 1), 0.27, 0.13, gold, '#ffe9a8', 'flame', bend=0.0, both=True, steps=4, wisp=0.3, hold='tail3')
    b.blades(end[None], V(0, 1, 0.55), V(0, -0.5, 1), 0.34, 0.13, gold, '#ffe9a8', 'flame', both=True, steps=5, wisp=0.3, hold='tail3')

    # wings
    tips = [V(1.52, -0.12, 1.50), V(1.42, 0.50, 1.24), V(1.02, 0.84, 1.04), V(0.52, 0.86, 0.90)]
    for s in (1, -1):
        m, side = V(s, 1, 1), 'l' if s > 0 else 'r'
        ways = [np.array([W, mix(W, tips[0], 0.5) + V(0, -0.05, 0.09), tips[0]]), np.array([W, mix(W, tips[1], 0.5) + V(0.08, 0, 0.10), tips[1]]), np.array([W, mix(W, tips[2], 0.5) + V(0.05, 0, 0.12), tips[2]]), np.array([E, mix(E, tips[3], 0.5) + V(0.02, 0, 0.09), tips[3]]), np.array([S + V(-0.02, 0.05, -0.02), (0.09, 0.20, 0.87), (0.07, 0.56, 0.80)])]
        for i in range(4): b.guide(ways[i] * m, ('hand' if i < 3 else 'fore') + side)
        for i in range(4): wing_skin(b, ways[i] * m, ways[i + 1] * m, ('#06333c', '#1fb59c'), notch=0.16 if i < 3 else 0.24, wisp=0.55, glow=0.12)
        for i in range(4): b.horn(ways[i] * m, [0.032, 0.020, 0.005], '#0f6f68', '#ffe39a', curve(ways[i], 13) * m, 7, fine=4)
        b.horn(np.array([W + V(0, -0.01, 0.01), W + V(0.02, -0.10, 0.09), W + V(0.0, -0.20, 0.10)]) * m, [0.028, 0.017, 0.001], '#a8761e', '#ffe39a', 'hand' + side, 7)
    for x, y in ((0.05, -0.12), (0, -0.14), (-0.05, -0.12), (0, 0.09)):
        f = V(0.165, 0.34, 0.12); e = f + V(x, y, -0.05); b.horn([f, mix(f, e, 0.5) + V(0, 0, 0.03), e], [0.026, 0.021, 0.015], teal, hold='shin', seg=6, both=True); b.horn([e, e + V(x * 0.3, y * 0.35, 0.0), e + V(x * 0.4, y * 0.5, -0.06)], [0.016, 0.011, 0.001], '#a8761e', '#ffe39a', 'shin', 6, both=True)
    return b


@beast
def Tortoise():
    b = Beast(0.015); moss, skin, light, bronze = '#26452c', '#4d7a4a', '#9cc46a', '#c08a34'
    b.bones['root']['move'] = np.array([(0, 0, -0.018), (0, 0, 0), (0.012, 0, 0)])
    neck = [(0, -0.72, 0.52), (0, -1.00, 0.60), (0, -1.20, 0.72)]; b.chain('neck', neck, (1, 0, 0), [(5, 0, 2), (-7, 0, 3)], 0.5, 0.4); b.bone('jaw', 'neck1', (0, -1.24, 0.70), (1, 0, 0), (6, 0, 0), 1.0)
    for n, y, against in (('fore', -0.56, False), ('hind', 0.62, True)):
        b.pair(n, 'root', (0.60, y, 0.42), (1, 0, 0), (-17 if against else 17, 0, 0), 0.0, apart=True, move=((0, 0, 0), (0, 0, 0), (0, 0, -0.045 if against else 0.045)))
    tail = [(0, 0.98, 0.40), (0, 1.22, 0.30), (0, 1.48, 0.30)]; b.chain('tail', tail, (0, 0, 1), [(9, 0, 0), (14, 0, 0)], 0.3, 0.6)

    b.ball((0, 0.06, 0.52), (0.80, 0.98, 0.52), moss, 'root', 0.03); b.cut((0, 0.06, -0.62), (3, 3, 1.0), k=0.05)
    ring = [(0.86 * math.cos(a), 0.06 + 1.04 * math.sin(a), 0.44 + 0.035 * math.cos(2 * a)) for a in np.linspace(0, math.tau, 25)]; b.limb(ring, 0.070, bronze, 'root', 0.02, flat=((0, 0, 1), 0.8))
    b.ball((0, 0.05, 0.42), (0.74, 0.92, 0.16), '#8f8248', 'root', 0.04)
    C = V(0, -1.32, 0.80); h = lambda x, y, z: C + 1.36 * V(x, y + 1.32, z - 0.775)  # its head
    b.limb(neck + [(0, -1.25, 0.77)], [0.205, 0.180, 0.165, 0.155], skin, ['neck0', 'neck1', 'neck1'], 0.06, fine=3); b.ball(C, (0.185, 0.235, 0.158), skin, 'neck1', 0.04, turn=(-6, 0, 0)); b.ball(h(0.075, -1.375, 0.850), (0.052, 0.145, 0.040), skin, 'neck1', 0.03, turn=(-14, 14, -16), both=True)
    b.limb([h(0, -1.26, 0.70), h(0, -1.42, 0.665)], [0.130, 0.084], skin, 'jaw', 0.02, flat=((0, 0, 1), 0.55))
    for n, y, d in (('fore', -0.56, -1), ('hind', 0.62, 1)): b.limb([(0.52, y, 0.44), (0.76, y + 0.14 * d, 0.27), (0.82, y + 0.20 * d, 0.07)], [0.19, 0.165, 0.150], skin, n, 0.05, True, fine=3)
    b.limb(tail, [0.10, 0.065, 0.022], skin, ['tail0', 'tail1'], 0.05, fine=3)
    wrinkle = lambda p: 0.007 * np.sin(p[:, 1] * 62 + 5 * noise(p * 6)) * ease(-p[:, 1], 0.86, 0.98) * ease(p[:, 1], -1.24, -1.16) + 0.006 * np.sin(p[:, 2] * 60 + 4 * noise(p * 5, 2)) * (np.abs(p[:, 0]) > 0.62) * (p[:, 2] < 0.34)
    b.grooves.append(wrinkle)
    b.skin(6500, keep=lambda p: ease(-p[:, 1], 1.1, 1.2))

    # head: a beak that snaps, a crown of thorns
    b.horn([h(0, -1.39, 0.795), h(0, -1.475, 0.788), h(0, -1.530, 0.745), h(0, -1.535, 0.655)], [0.125, 0.100, 0.056, 0.004], '#a87c34', '#3a2410', 'neck1', 10, flat=0.85); b.horn([h(0, -1.36, 0.668), h(0, -1.44, 0.656), h(0, -1.49, 0.690)], [0.088, 0.060, 0.004], '#8f6a2c', '#3a2410', 'jaw', 9, flat=0.6)
    b.bead(h(0.105, -1.395, 0.808), (0.021, 0.044, 0.021), '#e6ff9a', 'neck1', 1.0, True, (-8, 0, -18)); b.bead(h(0.096, -1.390, 0.808), (0.027, 0.074, 0.044), '#0c1a08', 'neck1', 0, True, (-8, 0, -18))
    for x, y, z, l, w in ((0.055, -1.27, 0.885, 0.22, 0.044), (0.110, -1.22, 0.840, 0.26, 0.048), (0.135, -1.19, 0.770, 0.21, 0.040), (0.120, -1.20, 0.700, 0.16, 0.034)):
        d = unit(V(x * 3.0, 0.62, (z - 0.74) * 2.6)); f = h(x, y, z); b.horn([f, f + d * l * 0.55, f + d * l + V(0, 0, 0.04)], [w, w * 0.65, 0.001], '#8a6326', '#f0d489', 'neck1', 7, both=True)
    b.horn([h(0, -1.41, 0.862), h(0, -1.43, 0.93), h(0, -1.40, 0.99)], [0.044, 0.028, 0.001], '#8a6326', '#f0d489', 'neck1', 7)

    # shell: scutes with light in the seams, and a ridge of crystal along the top
    def dome(a, r):  # a: round, r: 0 on top .. 1 at the rim
        th = r * math.pi / 2 * 0.90; d = V(math.sin(th) * math.cos(a), math.sin(th) * math.sin(a), math.cos(th)); p = V(0, 0.06, 0.52) + d * [0.80, 0.98, 0.52]; return p, unit(d / [0.80, 0.98, 0.52])
    for r, count, size, high, off in ((0.0, 1, 0.27, 0.11, 0), (0.42, 6, 0.300, 0.14, 0.5), (0.775, 11, 0.245, 0.12, 0.0)):
        for i in range(count):
            a = (i + off) * math.tau / count + math.pi / 2; p, n = dome(a, r); j = b.rnd.rand() * 0.10
            b.plate(p, n, size, high, mix(paint('#2f5a2c'), paint('#4a6a2c'), j * 8), mix(paint(light), paint('#c9d67a'), j * 5), 'root', 6, up=V(0, 1, 0) if r == 0 else None, inner=0.66, glow_edge=0.9)
            if 0 < r < 0.5 or r == 0: b.horn([p + n * high * 0.8, p + n * (high + 0.10) + V(0, 0.03, 0.02), p + n * (high + 0.20) + V(0, 0.08, 0.05)], [0.060, 0.038, 0.002], '#6a8a3a', '#e8d68a', 'root', 6, fine=2)
    for i in range(22):
        a = (i + 0.5) * math.tau / 22; c = V(0.93 * math.cos(a), 0.06 + 1.11 * math.sin(a), 0.445); d = unit(V(math.cos(a) / 0.90, math.sin(a) / 1.08, 0.28))
        b.horn([c - d * 0.04, c + d * 0.05, c + d * 0.135 + V(0, 0, 0.03)], [0.092, 0.070, 0.004], '#8a6326', '#efcf7a', 'root', 5, fine=2, flat=0.55)
    for y, h, w, x in ((-0.46, 0.27, 0.062, 0.02), (-0.24, 0.42, 0.085, -0.03), (0.02, 0.58, 0.105, 0.0), (0.27, 0.46, 0.090, 0.03), (0.50, 0.31, 0.066, -0.02), (-0.10, 0.27, 0.052, 0.13), (0.14, 0.30, 0.055, -0.14), (0.36, 0.22, 0.045, 0.13), (-0.34, 0.20, 0.044, -0.12)):
        z = 0.52 + 0.52 * math.sqrt(max(0, 1 - ((y - 0.06) / 0.98) ** 2 - (x / 0.8) ** 2)); foot = V(x, y, z + 0.02); lean = V(x * 1.2, 0.16 * (y + 0.1), 1)
        b.horn([foot, foot + lean * h * 0.72, foot + lean * h], [w, w * 0.86, 0.004], '#3f8a2a', '#dcff9a', 'root', 6, fine=1, glow=0.42, facet=True)

    # legs and tail: plates and claws
    p, n = b.spread(0.074, lambda p, n: ((np.abs(p[:, 0]) > 0.55) * (p[:, 2] < 0.42) * (p[:, 2] > 0.06) * (n[:, 2] > -0.6) + (p[:, 1] > 1.0) * (p[:, 2] < 0.42) * (np.abs(p[:, 0]) < 0.2)) * 1.0)
    way = np.stack([0.4 * np.sign(p[:, 0]) * (p[:, 1] < 1), 0.9 * (p[:, 1] > 1) + 0 * p[:, 0], -1 + 0 * p[:, 0]], 1); way -= n * (way * n).sum(1, keepdims=True); b.blades(p - n * 0.008, unit(way) + n * 0.15, n, 0.125, 0.095, '#2c4a26', '#a9c878', 'scale', steps=3, thick=0.2)
    for n, y, d in (('fore', -0.56, -1), ('hind', 0.62, 1)):
        for k in (-1, 0, 1, 2):
            a = math.radians((-90 if d < 0 else 60) + (k - 0.5) * 34 * (1 if d < 0 else -1)); c = V(0.82 + 0.13 * math.cos(a), y + 0.20 * d + 0.13 * math.sin(a), 0.045); w = V(math.cos(a), math.sin(a), 0)
            b.horn([c - w * 0.03 + V(0, 0, 0.02), c + w * 0.07 + V(0, 0, 0.015), c + w * 0.15 - V(0, 0, 0.045)], [0.042, 0.031, 0.002], '#8a6326', '#fff0c0', n, 7, both=True)
    for y, z, l in ((1.08, 0.455, 0.12), (1.20, 0.385, 0.11), (1.32, 0.345, 0.09), (1.43, 0.330, 0.08)): b.horn([(0, y, z - 0.03), (0, y + 0.03, z + l * 0.6), (0, y + 0.07, z + l)], [0.034, 0.020, 0.001], '#8a6326', '#f0d489', b.weights(V(0, y, z)[None]), 6)
    return b


@beast
def Stag():
    b = Beast(0.012); dark, coat, light, bone, mint = '#08382e', '#1a7a5c', '#8fe6c0', '#f3ead2', '#d8fff0'
    b.bone('hull', None, (0, 0.05, 1.12), (1, 0, 0), (5, 0, 2.5), 0.0, move=((0, 0, 0), (0, 0, 0), (0, 0, 0.045)))
    neck = [(0, -0.44, 1.26), (0, -0.62, 1.50), (0, -0.72, 1.72)]; b.chain('neck', neck, (1, 0, 0), [(-6, 0, 0), (-4, 0, 3)], 0.3, 0.35, under='hull')
    front = [V(0.115, -0.42, 1.06), V(0.120, -0.35, 0.84), V(0.120, -0.42, 0.50), V(0.120, -0.40, 0.15)]; back = [V(0.110, 0.48, 1.10), V(0.140, 0.34, 0.82), V(0.130, 0.60, 0.52), V(0.130, 0.53, 0.15)]
    for n, w, sw, ph in (('f', front, (22, -26, 12), 0.0), ('h', back, (-24, 24, -14), 2.5)):
        b.pair(n + 'a', 'hull', w[0], (1, 0, 0), (sw[0], 0, 0), ph, apart=True); b.pair(n + 'b', n + 'a', w[2] if n == 'f' else w[1], (1, 0, 0), (0, 0, sw[1]), ph, apart=True); b.pair(n + 'c', n + 'b', w[3] if n == 'f' else w[2], (1, 0, 0), (0, 0, sw[2] * 2), ph, apart=True)
    tail = [(0, 0.66, 1.26), (0, 0.80, 1.34), (0, 0.98, 1.30)]; b.chain('tail', tail, (0.7, 0, 0.7), [(8, 0, 0), (12, 0, 0)], 0.6, 0.5, under='hull')

    b.ball((0, -0.34, 1.17), (0.175, 0.30, 0.255), coat, 'hull', turn=(18, 0, 0)); b.ball((0, 0.06, 1.17), (0.155, 0.42, 0.18), coat, 'hull', 0.08, turn=(-4, 0, 0)); b.ball((0, 0.44, 1.17), (0.165, 0.25, 0.205), coat, 'hull', 0.07)
    b.limb(neck + [(0, -0.77, 1.79)], [0.175, 0.112, 0.082, 0.072], coat, ['neck0', 'neck1', 'neck1'], 0.07, fine=3); b.ball((0, -0.80, 1.80), (0.074, 0.115, 0.080), coat, 'neck1', 0.03, turn=(24, 0, 0))
    b.limb([(0, -0.84, 1.795), (0, -0.98, 1.715), (0, -1.07, 1.665)], [0.064, 0.044, 0.036], coat, 'neck1', 0.04, tint=light); b.ball((0.040, -0.875, 1.838), (0.017, 0.055, 0.016), dark, 'neck1', 0.02, turn=(28, 10, -12), both=True)
    b.limb([(0.10, -0.36, 1.16), front[0], front[1]], [0.135, 0.100, 0.062], coat, ['hull', 'fa'], 0.06, True, fine=2); b.limb(front[1:3], [0.060, 0.043], coat, 'fa', 0.03, True, tint=dark); b.ball(front[2], 0.047, dark, 'fb', 0.02, both=True); b.limb(front[2:], [0.036, 0.031], dark, 'fb', 0.02, True)
    b.limb([(0.09, 0.46, 1.16), V(0.12, 0.42, 0.98), back[1]], [0.155, 0.135, 0.085], coat, ['hull', 'ha'], 0.06, True, fine=2); b.limb([back[1], mix(back[1], back[2], 0.6), back[2]], [0.080, 0.050, 0.040], coat, 'hb', 0.03, True, tint=dark); b.limb(back[2:], [0.040, 0.032], dark, 'hc', 0.02, True)
    b.limb([front[3], (0.120, -0.445, 0.075)], [0.034, 0.030], dark, 'fc', 0.02, True); b.limb([back[3], (0.130, 0.480, 0.075)], [0.034, 0.030], dark, 'hc', 0.02, True)
    b.limb(tail[:2], [0.045, 0.030], coat, 'tail0', 0.03)
    b.skin(8500, keep=lambda p: np.maximum(ease(p[:, 2], 1.6, 1.7) * (p[:, 1] < -0.6), 0.75 * ease(0.86 - p[:, 2], 0, 0.1)))
    def coat_(v, n, c, g, w):
        flesh = np.arange(len(v)) < len(b.body['v']); belly = ease(-n[:, 2], 0.1, 0.8) * (v[:, 2] > 0.8); back_ = ease(n[:, 2], 0.45, 0.95) * (v[:, 2] > 1.1) * (np.abs(v[:, 1] - 0.1) < 0.7)
        c = np.where(flesh[:, None], mix(mix(c, paint(light), belly[:, None] * 0.8), paint(dark), back_[:, None] * 0.7), c); return c, g, w
    b.paints.append(coat_)

    # head
    b.bead((0, -1.095, 1.668), (0.024, 0.018, 0.018), '#0a2a22', 'neck1'); b.bead((0.066, -0.872, 1.812), (0.010, 0.024, 0.012), '#f0fff4', 'neck1', 1.0, True, (24, 0, -10)); b.bead((0.062, -0.868, 1.812), (0.012, 0.038, 0.021), '#04201a', 'neck1', 0, True, (24, 0, -10))
    for s in (1, -1): b.blades(V(0.062 * s, -0.755, 1.840), V(1.0 * s, 0.35, 0.12), V(0.1 * s, -0.8, 0.6), 0.21, 0.085, coat, light, 'feather', bend=0.10, both=True, steps=5, hold='neck1')
    beam = [V(0.045, -0.775, 1.865), V(0.130, -0.680, 2.02), V(0.285, -0.600, 2.20), V(0.420, -0.620, 2.42), V(0.440, -0.740, 2.64)]; b.horn(beam, [0.038, 0.034, 0.029, 0.022, 0.003], '#a8842e', '#fff2c4', 'neck1', 8, both=True, fine=4, glow=0.8, shine_from=0.5, bare=True)
    for at_, to, l in ((0.35, (0.05, -1.0, 0.50), 0.30), (0.95, (0.35, -0.95, 0.65), 0.26), (1.75, (0.10, -0.75, 1.0), 0.34), (2.35, (0.95, 0.30, 0.55), 0.27), (2.80, (-0.25, -0.65, 1.0), 0.30), (3.30, (0.75, 0.25, 0.85), 0.24)):
        i = int(at_); f = mix(beam[i], beam[i + 1], at_ - i); d = unit(V(*to)); g = 0.35 + 0.15 * at_
        b.horn([f, f + d * l * 0.55 + V(0, 0, -0.01), f + d * l + V(0, 0, 0.045)], [0.025, 0.018, 0.002], mix(paint('#b08c36'), paint(bone), at_ / 3.5), '#fff2c4', 'neck1', 6, both=True, glow=min(0.9, g + 0.1), shine_from=0.1, bare=True)

    # a mane that burns, short fur on the rest, light in its markings
    p, n = b.spread(0.050, lambda p, n: ease(p[:, 2] + 0.45 * -p[:, 1], 1.34, 1.42) * (p[:, 1] < -0.24) * (p[:, 2] < 1.72) * (p[:, 1] > -0.80) * 1.0)
    way = np.stack([0.3 * np.sign(p[:, 0]), np.where(n[:, 1] < -0.2, 0.05, 0.75), -0.75 + 0 * p[:, 0]], 1); way -= n * (way * n).sum(1, keepdims=True); front_ = ease(-n[:, 1], -0.3, 0.6); l = 0.17 + 0.15 * front_ * ease(1.72 - p[:, 2], 0, 0.4)
    b.blades(p - n * 0.006, unit(way) + n * 0.28, n, l, 0.072, mix(paint('#9cc8a0'), paint(coat), 0.25), '#fff6dc', 'lock', bend=0.06, both=False, steps=4, wisp=0.55 * front_ + 0.15, lag=0.5, thick=0.2)
    top = curve([(0, -0.74, 1.885), (0, -0.60, 1.68), (0, -0.44, 1.48), (0, -0.20, 1.41), (0, 0.04, 1.355)], 22); t = np.linspace(0, 1, 22); run = unit(np.gradient(top, axis=0)); up = np.cross(V(1, 0, 0), run)
    for x in (0.02, -0.02, 0): b.blades(top + V(x, 0, -0.015), run + up * (0.75 - 0.3 * t[:, None]) + V(x * 12, 0, 0), up, 0.15 + 0.15 * np.sin(np.pi * np.clip(t + 0.1, 0, 1)), 0.055, '#a8dcb4', '#fff6dc', 'flame', bend=0.12, both=True, steps=4, wisp=0.85, lag=0.8)
    p, n = b.spread(0.044, lambda p, n: (p[:, 1] > -0.36) * (p[:, 1] < 0.72) * (p[:, 2] > 0.90) * (np.abs(n[:, 2]) < 0.93) * 0.9); way = np.stack([0 * p[:, 0], 1 + 0 * p[:, 0], -0.45 + 0 * p[:, 0]], 1); way -= n * (way * n).sum(1, keepdims=True)
    c = mix(mix(paint(coat), paint(dark), ease(n[:, 2], 0.3, 0.9)[:, None]), paint(light), ease(-n[:, 2], 0.0, 0.8)[:, None]); b.blades(p - n * 0.004, unit(way) + n * 0.03, n, 0.115, 0.050, c * 0.9, np.clip(c * 1.3, 0, 1), 'lock', steps=2, thick=0.08)
    b_ = cKDTree(b.body['v'])
    for y, z, r in ((0.02, 1.27, 0.017), (0.14, 1.245, 0.020), (0.27, 1.275, 0.018), (0.08, 1.185, 0.014), (0.22, 1.165, 0.015), (0.40, 1.25, 0.022), (0.36, 1.155, 0.015), (0.51, 1.18, 0.018), (-0.12, 1.235, 0.018), (-0.03, 1.115, 0.013), (0.47, 1.07, 0.014)):
        for s in (1, -1):
            i = b_.query(V(0.17 * s, y, z))[1]; q, m = b.body['v'][i], b.body['n'][i]; b.bead(q + m * 0.016, (r, r * 1.25, r), mint, q[None].repeat(60, 0), 0.9)
    u = np.linspace(0, 1, 5)
    for x, l in ((0, 0.34), (0.08, 0.29), (-0.08, 0.29)): plume(b, np.stack([x * u * 1.6, 0.66 + l * u, 1.27 + 0.30 * u - 0.22 * u ** 2.4], 1), 8, 0.15, 0.050, '#a8dcb4', '#fff6dc', wisp=0.9, lag=0.6)
    # hooves, and light that trails off them
    for w, n, d in ((front[3], 'fc', V(0, -0.045, 0)), (back[3], 'hc', V(0, -0.050, 0))):
        f = V(w[0], w[1], 0) + d; b.horn([f + V(0, 0.012, 0.090), f + V(0, 0, 0.045), f + V(0, -0.012, 0.0)], [0.031, 0.040, 0.047], '#d8c890', '#8a7a4a', n, 8, both=True, fine=2); a = np.linspace(-1.1, 1.1, 6) + math.pi / 2
        for s in (1, -1): b.blades(np.stack([f[0] * s + np.cos(a) * 0.028, f[1] + 0.012 + np.sin(a) * 0.028, 0.135 + 0 * a], 1), np.stack([np.cos(a) * 0.5, 0.55 + 0.35 * np.sin(a), -0.25 + 0 * a], 1), (0, 0.3, 1), 0.19, 0.055, light, '#f2fff4', 'flame', bend=0.35, both=True, steps=4, wisp=0.9, lag=0.5, hold=n + ('l' if s > 0 else 'r'))
    return b


@beast
def Mammoth():
    b = Beast(0.016); dark, coat, light = '#4a2410', '#9a5626', '#efa858'
    b.bone('hull', None, (0, 0, 1.0), (0, 1, 0), (2.2, 0, 0), 0.5, move=((0, 0, 0), (0, 0, 0.02), (0, 0, 0)))
    b.bone('head', 'hull', (0, -0.62, 1.42), (1, 0, 0), (5, 0, 2), 0.4)
    trunk = [(0, -1.02, 1.36), (0, -1.21, 1.10), (0, -1.28, 0.84), (0, -1.43, 0.64), (0, -1.66, 0.68), (0, -1.76, 0.92)]; b.chain('trunk', trunk, (0.85, 0.1, 0.5), [(4, 0, 0), (6, 0, 0), (8, 0, 0), (9, 0, 3), (12, 0, 6)], 0.5, 0.4, under='head')
    front = [V(0.27, -0.40, 0.92), V(0.28, -0.44, 0.52), V(0.28, -0.44, 0.12)]; back = [V(0.25, 0.62, 0.88), V(0.26, 0.55, 0.50), V(0.26, 0.62, 0.12)]
    for n, w, k in (('f', front, 1), ('h', back, -1)): b.pair(n + 'a', 'root', w[0], (1, 0, 0), (15 * k, 0, 0), 0.0, apart=True, move=((0, 0, 0), (0, 0, 0), (0, 0, 0.035 * k))); b.pair(n + 'b', n + 'a', w[1], (1, 0, 0), (0, 0, (-13 if n == 'f' else 13) * k), 0.0, apart=True)
    b.pair('ear', 'head', (0.27, -0.76, 1.50), (0.2, 0, 1), (10, 0, 0), 0.9)

    b.ball((0, -0.28, 1.30), (0.40, 0.46, 0.46), coat, 'hull', turn=(16, 0, 0)); b.ball((0, -0.22, 1.60), (0.24, 0.34, 0.22), coat, 'hull', 0.14); b.ball((0, 0.22, 1.14), (0.40, 0.62, 0.42), coat, 'hull', 0.12, turn=(-10, 0, 0)); b.ball((0, 0.66, 1.00), (0.34, 0.36, 0.37), coat, 'hull', 0.10)
    b.ball((0, -0.84, 1.50), (0.27, 0.27, 0.31), coat, 'head', 0.10); b.ball((0, -0.80, 1.78), (0.19, 0.20, 0.17), coat, 'head', 0.10); b.ball((0.13, -1.02, 1.60), (0.075, 0.09, 0.045), coat, 'head', 0.04, turn=(20, 0, -24), both=True)
    b.limb([(0.12, -0.94, 1.34), (0.17, -1.09, 1.20)], [0.13, 0.098], coat, 'head', 0.05, True); b.limb(trunk, [0.165, 0.128, 0.102, 0.082, 0.066, 0.046], coat, [f'trunk{i}' for i in range(5)], 0.06, fine=4, tint='#a06a40')
    b.limb([(0.20, -0.36, 1.10)] + front, [0.24, 0.20, 0.145, 0.150], coat, ['hull', 'fa', 'fb'], 0.07, True, fine=2, tint=dark); b.limb([(0.18, 0.60, 1.02)] + back, [0.26, 0.20, 0.135, 0.145], coat, ['hull', 'ha', 'hb'], 0.07, True, fine=2, tint=dark)
    b.limb([(0.24, -0.74, 1.52), (0.38, -0.66, 1.47)], [0.10, 0.13], '#8a5430', 'ear', 0.03, True, flat=((0.25, 1, 0), 0.22))
    b.grooves.append(lambda p: 0.007 * np.sin((p[:, 2] - 0.8 * np.minimum(0, p[:, 1] + 1.3)) * 66) * ease(-p[:, 1], 1.10, 1.2) * (p[:, 2] < 1.15) * (np.abs(p[:, 0]) < 0.13))
    b.skin(7500, keep=lambda p: np.maximum(ease(-p[:, 1], 0.95, 1.05) * 0.8, 0.8 * (np.abs(p[:, 0]) > 0.29) * (p[:, 1] < -0.55) * (p[:, 2] > 1.3)))

    # tusks banded with frost, small burning eyes, nails
    tusk = [V(0.165, -1.06, 1.20), V(0.26, -1.26, 0.92), V(0.40, -1.56, 0.74), V(0.47, -1.88, 0.82), V(0.40, -2.08, 1.08), V(0.24, -2.10, 1.34)]; b.horn(tusk, [0.078, 0.076, 0.068, 0.054, 0.034, 0.003], '#b89a6a', '#fffaf0', 'head', 10, both=True, fine=5, glow=0.35, shine_from=0.55)
    way = curve(tusk, 51); run = unit(np.gradient(way, axis=0))
    for i, r in ((9, 0.090), (12, 0.088), (22, 0.079)): b.horn([way[i] - run[i] * 0.020, way[i], way[i] + run[i] * 0.020], [r * 0.93, r, r * 0.93], '#8a9aa8', '#cfe6f4', 'head', 12, both=True, fine=1, glow=0.35 if i == 12 else 0.0)
    b.bead((0.190, -1.055, 1.520), (0.021, 0.040, 0.021), '#e0f8ff', 'head', 1.0, True, (0, 0, -34)); b.bead((0.176, -1.043, 1.520), (0.028, 0.068, 0.046), '#120a08', 'head', 0, True, (0, 0, -34))
    for w, n in ((front[2], 'fb'), (back[2], 'hb')):
        for a in (-150, -118, -90, -62, -30): d = V(math.cos(math.radians(a)), math.sin(math.radians(a)), 0); b.bead(V(w[0], w[1], 0.045) + d * 0.128, (0.036, 0.036, 0.042), '#cdbd98', n, 0, True, seg=8)

    # wool: long locks that hang in rows, longest under the belly; a fringe over the eyes
    skip = lambda p: 1 - ease(-p[:, 1], 1.0, 1.08) * (p[:, 2] < 1.52) * 1.0
    p, n = b.spread(lambda p: 0.082 - 0.014 * (p[:, 1] < -0.6), lambda p, n: skip(p) * (p[:, 2] > 0.20) * (np.abs(p[:, 0]) < 0.50) * ~((np.abs(p[:, 0]) > 0.29) * (np.abs(p[:, 1] + 0.70) < 0.10) * (p[:, 2] > 1.3)) * 1.0)
    way = np.stack([0.15 * np.sign(p[:, 0]), 0.55 - 0.25 * (p[:, 2] < 1), -1.0 + 0 * p[:, 0]], 1); way[:, 1] = np.where((p[:, 1] < -0.75) & (n[:, 1] < -0.2), -0.05, way[:, 1]); way -= n * (way * n).sum(1, keepdims=True); mid = ease(p[:, 2], 0.55, 0.85) * ease(1.35 - p[:, 2], 0, 0.4)
    l = 0.20 + 0.15 * mid - 0.05 * (p[:, 2] < 0.6); k = 0.5 + 0.5 * noise(p * 5, 3); hue = mix(mix(paint(coat), paint(dark), ease(0.9 - p[:, 2], 0, 0.6)[:, None]), paint('#c87434'), k[:, None] * 0.6)
    b.blades(p - n * 0.012, unit(way) + n * 0.17, n, l, 0.105, hue * 0.55, np.clip(hue * 1.5 + V(0.10, 0.06, 0.03), 0, 1), 'lock', bend=-0.10, steps=4, thick=0.22, lag=0.35)
    a = np.linspace(0, math.tau, 60, endpoint=False); q = np.stack([0.40 * np.cos(a), 0.18 + 0.74 * np.sin(a), 0.86 + 0.06 * np.cos(2 * a)], 1); d = np.stack([np.cos(a) * 0.35, np.sin(a) * 0.35, -1 + 0 * a], 1)
    b.blades(q, d, np.stack([np.cos(a), np.sin(a), 0 * a + 0.2], 1), 0.36 + 0.07 * np.sin(a * 9), 0.13, dark, light, 'lock', bend=-0.12, both=True, steps=5, thick=0.2, lag=0.6)
    a = np.linspace(-1.9, 1.9, 17) - math.pi / 2; q = np.stack([0.13 * np.cos(a), -0.82 + 0.15 * np.sin(a), 1.90 - 0.02 * np.abs(a + math.pi / 2)], 1)
    b.blades(q, np.stack([np.cos(a) * 0.9, np.sin(a) * 0.75, -0.55 + 0 * a], 1), (0, -0.3, 1), 0.19, 0.10, coat, '#e09a58', 'lock', bend=-0.40, steps=5, thick=0.25, lag=0.4, hold='head'); b.blades(np.stack([a * 0 + 0.05 * np.cos(a), -0.80 + 0.05 * np.sin(a), 0 * a + 1.93], 1), np.stack([np.cos(a), np.sin(a) * 0.6 + 0.5, 0.9 + 0 * a], 1), (0, 0, 1), 0.20, 0.07, coat, '#e09a58', 'lock', bend=-0.5, steps=4, hold='head', lag=0.5)
    b.horn([(0, 0.98, 1.10), (0, 1.07, 0.92), (0, 1.09, 0.70)], [0.045, 0.028, 0.014], coat, dark, 'hull', 6); b.blades(V(0, 1.09, 0.72) + b.rnd.normal(size=(7, 3)) * 0.012, V(0, 0.1, -1) + b.rnd.normal(size=(7, 3)) * 0.18, V(0, 1, 0), 0.24, 0.06, dark, light, 'lock', both=True, steps=4, lag=0.8, hold='hull')

    # ice breaking out of its back
    for x, y, z, h, w in ((0.0, -0.40, 1.78, 0.42, 0.070), (0.13, -0.28, 1.74, 0.31, 0.056), (-0.12, -0.22, 1.76, 0.35, 0.060), (0.03, -0.10, 1.73, 0.45, 0.074), (0.17, -0.02, 1.62, 0.25, 0.048), (-0.16, 0.05, 1.62, 0.29, 0.052), (0.02, 0.16, 1.58, 0.33, 0.060), (-0.05, 0.36, 1.50, 0.24, 0.048), (0.11, 0.32, 1.50, 0.20, 0.042)):
        f = V(x, y, z - 0.05); d = unit(V(x * 2.4, 0.34, 1)); b.horn([f, f + d * h * 0.74, f + d * h], [w, w * 0.88, 0.003], '#4a9ad8', '#f0fcff', 'hull', 6, fine=1, glow=0.40, facet=True)
    return b


@beast
def Octopus():
    b = Beast(0.0135); dark, skin, light, pink = '#2c0f66', '#6a2fc4', '#a765f2', '#ff9ad5'
    b.bone('head', None, (0, 0, 0.75), (1, 0, 0), (3, 0, 2), 0.3, move=((0, 0, 0.03), (0, 0, 0), (0, 0, 0))); sack = [(0, 0.02, 1.02), (0, 0.17, 1.40), (0, 0.38, 1.78), (0, 0.50, 2.02)]; b.chain('sack', sack, (1, 0, 0), [(-3, 0, 2), (-5, 0, 3), (-6, 0, 4)], 0.7, 0.45, under='head')
    b.limb([(0, -0.04, 0.80)] + sack, [0.34, 0.35, 0.45, 0.33, 0.13], skin, ['head', 'sack0', 'sack1', 'sack2'], 0.12, fine=3, flat=((1, 0, 0), 0.94)); b.ball((0, -0.10, 0.86), (0.35, 0.32, 0.24), skin, 'head', 0.10)
    b.limb([(0.075, -0.415, 1.015), (0.20, -0.375, 1.085), (0.36, -0.20, 1.190)], [0.055, 0.080, 0.060], dark, 'head', 0.09, True, fine=2); b.ball((0.235, -0.315, 0.955), (0.115, 0.10, 0.095), light, 'head', 0.05, both=True)
    arms = []
    for i in range(8):
        a = math.radians(-90 + 22.5 + 45 * i); k = (1.0, 1.12, 0.96, 1.08, 1.08, 0.96, 1.12, 1.0)[i]; way_ = (1, 1, -1, -1, 1, 1, -1, -1)[i]; d, e = V(math.cos(a), math.sin(a), 0), V(-math.sin(a), math.cos(a), 0) * way_; high = (0.10, 0.0, 0.05, 0.0, 0.0, 0.05, 0.0, 0.10)[i]
        pts = np.array([d * r * k + e * t + V(0, 0, z + high * r) for r, t, z in ((0.20, 0, 0.66), (0.50, 0.00, 0.40), (0.80, 0.05, 0.15), (1.08, 0.16, 0.11), (1.24, 0.33, 0.30), (1.12, 0.47, 0.53), (0.93, 0.42, 0.56), (0.92, 0.32, 0.44))])
        b.chain(f'arm{i}_', pts[[0, 1, 2, 3, 4, 7]], np.cross(d, V(0, 0, 1)), [(7, 0, 0), (8, 3, 0), (10, 3, 2), (13, 0, 3), (15, 0, 5)], i * math.pi / 2 * 1.0, 0.5, under='root')
        n = [f'arm{i}_{j}' for j in (0, 1, 2, 3, 4, 4, 4)]; b.limb(pts, [0.165, 0.128, 0.100, 0.078, 0.060, 0.047, 0.036, 0.026], '#4a1c9c', n, 0.13, fine=4, tint='#f08af0'); arms.append((pts, d, e))
    b.skin(12000)
    def hide(v, n, c, g, w):
        flesh = np.arange(len(v)) < len(b.body['v']); r = np.hypot(v[:, 0], v[:, 1]); under = ease(-n[:, 2], 0.25, 0.75) * (v[:, 2] < 0.7); blot = ease(noise(v * 7) * 0.6 + noise(v * 15, 4) * 0.4, 0.05, 0.35) * (1 - under)
        c2 = mix(mix(c, paint(dark), (0.85 * blot * ease(n[:, 2], -0.5, 0.5))[:, None]), paint(pink), under[:, None] * 0.75); return np.where(flesh[:, None], c2, c), g, w
    b.paints.append(hide)

    # eyes under a heavy brow: slits of light
    for s in (1, -1):
        c, o = V(0.255 * s, -0.375, 0.965), unit(V(0.52 * s, -0.86, 0.05)); x = unit(np.cross(V(0, 0, 1), o)); m = np.stack([x, o, np.cross(x, o) * -1], 1); turn_ = [math.degrees(q) for q in Matrix(m.tolist()).to_euler()] if np.linalg.det(m) > 0 else [math.degrees(q) for q in Matrix((m * [-1, 1, 1]).tolist()).to_euler()]
        for c_, r, col, g, seg in ((c, (0.083, 0.052, 0.066), '#ff9ae6', 0.9, 14), (c + o * 0.030, (0.058, 0.030, 0.019), '#1c0433', 0, 12)): b.bead(c_, r, col, b.weights(c[None]), g, turn=turn_, seg=seg, ph=b.when(c[None]))
    # a crown, fins, rings that shine
    for a, l, y in ((0, 0.40, 0.0), (32, 0.36, 0.03), (-32, 0.36, 0.03), (62, 0.28, 0.08), (-62, 0.28, 0.08)):
        r = math.radians(a); f = V(0.38 * math.sin(r), -0.10 + y * 2 + 0.10 * (1 - math.cos(r)) , 1.47 + 0.20 * math.cos(r)); d = unit(V(math.sin(r) * 0.8, 0.35, 0.9 * math.cos(r) + 0.2)); b.horn([f - d * 0.06, f + d * l * 0.5 + V(0, -0.05, 0), f + d * l + V(0, 0.03, 0.05)], [0.066, 0.042, 0.003], dark, pink, b.weights(f[None]), 8, glow=0.7, shine_from=0.45)
    for s in (1, -1):
        u = np.linspace(0, 1, 25); root = curve([(0.40 * s, 0.10, 1.22), (0.43 * s, 0.22, 1.50), (0.30 * s, 0.38, 1.80), (0.10 * s, 0.50, 2.02)], 25); out = np.stack([0.95 * s - 0.5 * s * u, 0.25 + 0.4 * u, 0.15 + 0.75 * u], 1); wide = 0.27 * np.sin(np.pi * np.clip(u * 0.9 + 0.08, 0, 1)) * (1 + 0.13 * np.cos(u * 31)); g = root[:, None] + (unit(out) * wide[:, None])[:, None] * np.linspace(-0.12, 1, 5)[None, :, None]; k = np.linspace(0, 1, 5)
        w = b.weights(root)[:, None].repeat(5, 1); b.sheet(g, mix(paint(skin), paint(pink), (k ** 1.5 * (0.75 + 0.25 * np.cos(u * 31))[:, None])[..., None]), w, b.when(root)[:, None].repeat(5, 1), glow=0.35 * k[None] ** 3, wisp=0.45 * k[None] ** 3, lag=1.2 * k[None] ** 1.5)
    tree = cKDTree(b.body['v'])
    def spot(q, r, glow=0.9):
        i = tree.query(q)[1]; v, n = b.body['v'][i], b.body['n'][i]; x = unit(np.cross(n, V(0.3, 0.2, 1))); y = np.cross(n, x); a = np.arange(12) * math.tau / 12; ring = np.cos(a)[:, None] * x + np.sin(a)[:, None] * y
        p = np.concatenate([v + n * 0.004 + ring * r, v + n * 0.013 + ring * r * 0.80, v + n * 0.004 + ring * r * 0.56]); tr = [t for k in (0, 1) for j in range(12) for t in ((k * 12 + j, k * 12 + (j + 1) % 12, k * 12 + 12 + (j + 1) % 12), (k * 12 + j, k * 12 + 12 + (j + 1) % 12, k * 12 + 12 + j))]
        b.lay(p, np.concatenate([n + ring * 0.6, np.tile(n, (12, 1)), n - ring * 0.6]), paint('#ff8ae0'), np.array(tr), p, glow, bare=True)
    for q, r in (((0.36, 0.02, 1.30), 0.060), ((0.44, 0.20, 1.52), 0.070), ((0.30, -0.12, 1.46), 0.045), ((0.34, 0.12, 1.75), 0.055), ((0.16, -0.10, 1.66), 0.050), ((0.24, 0.45, 1.80), 0.050), ((0.33, 0.52, 1.50), 0.070), ((0.40, 0.36, 1.32), 0.055), ((0.20, 0.55, 1.25), 0.050), ((0.10, 0.62, 1.62), 0.060), ((0.38, 0.18, 1.02), 0.045)):
        for s in (1, -1): spot(V(q[0] * s, q[1], q[2]), r)
    # suckers in two rows, and rings along the back of each arm
    for i, (pts, d, e) in enumerate(arms):
        way = curve(pts, 60); run = unit(np.gradient(way, axis=0)); rad = np.interp(np.linspace(0, 7, 60), range(8), [0.165, 0.128, 0.100, 0.078, 0.060, 0.047, 0.036, 0.026]); inn = unit(np.gradient(run, axis=0) * 40 + V(0, 0, -0.15) * ease(0.4 - np.linspace(0, 1, 60), 0, 0.3)[:, None] * 20); inn = unit(inn - run * (inn * run).sum(1, keepdims=True)); inn = unit(np.where((np.linspace(0, 1, 60) < 0.42)[:, None], np.cross(run, np.cross(V(0, 0, -1), run)), inn)); side = np.cross(run, inn)
        for j in range(11, 54, 4):
            for s in (1, -1):
                o = unit(inn[j] + side[j] * 0.62 * s); r = rad[j] * 0.36 + 0.004; b.horn([way[j] + o * rad[j] * 0.86, way[j] + o * (rad[j] + r * 0.45)], [r, r * 0.86], '#ff7ac8', '#ffc8ec', way[j][None], 7, fine=1, glow=0.25, bare=True)
        for j in (14, 24, 33): spot(way[j] - inn[j] * rad[j], 0.46 * rad[j] + 0.006, 0.75)
    return b


def make(name):
    """The mesh as an object, ready for export."""
    return FROM[name]().finish(name, SIZE.get(name, 1.0))


def posed(ob, t, reach=1.0):
    """Bends it the way the shader does, for a picture."""
    me = ob.data; n = len(me.vertices); one, two, three = np.array(ob['moves']).reshape(3, n, 3); v = np.empty(n * 3); me.vertices.foreach_get('co', v)
    uv = np.empty(len(me.loops) * 2, dtype=np.float32); me.uv_layers['UV0'].uv.foreach_get('vector', uv); vi = np.empty(len(me.loops), dtype=np.int64); me.loops.foreach_get('vertex_index', vi)
    phase = np.zeros(n); phase[vi] = uv.reshape(-1, 2)[:, 0]; s, k = np.sin(t - phase)[:, None] * reach, np.cos(t - phase)[:, None] * reach
    me.vertices.foreach_set('co', (v.reshape(-1, 3) + s * one + s * s * two + k * three).astype(np.float32).ravel()); me.update()


def lit(ob, name, own=1.0):
    """What it is made of in a picture: coloured, bright round its edge and where it burns, as RipBeast.shader has it. own: how much it shines by itself."""
    from base import BEASTS, rgb
    s = bpy.data.materials.new(name); s.use_nodes = True; nt = s.node_tree; n, l = nt.nodes, nt.links; b = n['Principled BSDF']
    def do(x, y, op='MULTIPLY'):
        m = n.new('ShaderNodeMath'); m.operation = op
        for i, v in enumerate((x, y)):
            if isinstance(v, (int, float)): m.inputs[i].default_value = v
            else: l.new(v, m.inputs[i])
        return m.outputs[0]
    col, rim, tint = n.new('ShaderNodeVertexColor'), n.new('ShaderNodeLayerWeight'), n.new('ShaderNodeMix'); col.layer_name = 'Col'; rim.inputs['Blend'].default_value = 0.35
    edge = do(rim.outputs['Facing'], 2.0, 'POWER'); tint.data_type = 'RGBA'; tint.inputs['B'].default_value = (*(v ** 2.2 for v in rgb(BEASTS[name][3])), 1)
    l.new(col.outputs['Color'], tint.inputs['A']); l.new(edge, tint.inputs['Factor']); l.new(col.outputs['Color'], b.inputs['Base Color']); b.inputs['Roughness'].default_value = 0.45
    l.new(tint.outputs['Result'], b.inputs['Emission Color']); l.new(do(do(do(do(edge, 1.6), do(col.outputs['Alpha'], 2.2), 'ADD'), 1.0, 'ADD'), own), b.inputs['Emission Strength'])
    ob.data.materials.clear(); ob.data.materials.append(s)
