"""Everything that comes along on the belts: 26 good things, 6 that are plainly trash, and what is wrong underneath 14 of them.

x is to the right, z away from whoever looks, y up. They look from above and in front, so what lies flat shows its face to y.
When it's turned over it rolls round z: what is wrong with it sits on the underside, at (x, z) from the thing's own middle.
"""
import numpy as np
from clay import *

CREAM, WHITE, INK = paint('#f3e6cc', 0.55), paint('#e9e2d2', 0.55), paint('#2a2430', 0.5)
RED, BLUE, YELLOW, GREEN = paint('#d8402f', 0.62), paint('#2f6fb4', 0.6), paint('#f5bd2b', 0.62), paint('#4f9a52', 0.5)
TEAL, ORANGE, PINK, BROWN = paint('#2b9c96', 0.65), paint('#e87a2c', 0.6), paint('#f08fa0', 0.5), paint('#8a5532', 0.45)
STEEL, DARK, WOOD, RUBBER = paint('#c3c9cf', 0.72, 1.0), paint('#4a4d57', 0.55, 0.6), paint('#c98d52', 0.45), paint('#33303a', 0.3)
CLOTH = lambda c: paint(c, 0.12)

arc = lambda c, r, a, b, n=9, y=None: [(c[0] + r * np.cos(np.radians(t)), c[1] if y is None else y, c[2] + r * np.sin(np.radians(t))) for t in np.linspace(a, b, n)]
wheel = lambda x, y, z, r, w=0.035: [(can((x, y, z), r, w, 2), RUBBER, 500), (can((x, y, z), r * 0.5, w + 0.008, 2, 0.006), CREAM, 300)]


def mug():
    handle = both(ring((0.19, 0.17, 0), 0.085, 0.024, 2), lambda p: 0.13 - p[..., 0])
    return [(but(melt(0.02, can((0, 0.17, 0), 0.165, 0.17), handle), can((0, 0.21, 0), 0.138, 0.18)), TEAL, 2200), (can((0, 0.245, 0), 0.139, 0.012, 1, 0.004), paint('#5a3220', 0.85), 200),
            (both(can((0, 0.12, 0), 0.168, 0.028, 1, 0.004)), CREAM, 500)]


def pan():
    return [(but(can((-0.12, 0.05, 0), 0.19, 0.05, 1, 0.015, 0.225), can((-0.12, 0.085, 0), 0.175, 0.055, 1, 0.01, 0.205)), DARK, 1800), (stick((0.10, 0.075, 0), (0.20, 0.095, 0), 0.022), STEEL, 200), (stick((0.20, 0.095, 0), (0.42, 0.12, 0), 0.026, 0.034), RED, 500)]


def teapot():
    spout = path([(-0.13, 0.12, 0), (-0.22, 0.16, 0), (-0.27, 0.26, 0)], 0.042, 0.022)
    return [(melt(0.03, egg((0, 0.16, 0), (0.185, 0.16, 0.185)), spout, can((0, 0.02, 0), 0.10, 0.02)), ORANGE, 2200), (path([(0.15, 0.24, 0), (0.25, 0.25, 0), (0.27, 0.16, 0), (0.17, 0.09, 0)], 0.021), BROWN, 700), (egg((0, 0.295, 0), (0.115, 0.035, 0.115)), CREAM, 500), (ball((0, 0.345, 0), 0.028), BROWN, 200)]


def duck():
    body = melt(0.09, egg((0.02, 0.12, 0), (0.21, 0.125, 0.155)), stick((0.18, 0.17, 0), (0.24, 0.22, 0), 0.05, 0.02)); wing = lambda s: egg((0.04, 0.15, s * 0.145), (0.10, 0.06, 0.03))
    return [(melt(0.05, body, ball((-0.12, 0.29, 0), 0.115), wing(1), wing(-1)), YELLOW, 2600), (melt(0.02, egg((-0.24, 0.27, 0), (0.06, 0.018, 0.05)), egg((-0.23, 0.295, 0), (0.05, 0.02, 0.045))), ORANGE, 500)] + [(ball((-0.185, 0.335, s * 0.075), 0.019), INK, 120) for s in (1, -1)]


def car():
    out = [(melt(0.03, box((0, 0.115, 0), (0.27, 0.06, 0.13), 0.05), box((0.02, 0.19, 0), (0.15, 0.07, 0.11), 0.05)), RED, 1800), (box((0.02, 0.20, 0), (0.115, 0.038, 0.114), 0.015), paint('#a9dbe6', 0.9), 300), (box((0.02, 0.20, 0), (0.154, 0.035, 0.08), 0.015), paint('#a9dbe6', 0.9), 300), (box((0, 0.10, 0), (0.275, 0.012, 0.133), 0.01), CREAM, 300)]
    for x in (-0.165, 0.165):
        for s in (-1, 1): out += wheel(x, 0.065, s * 0.12, 0.065)
    return out + [(ball((-0.265, 0.13, s * 0.08), 0.022), YELLOW, 120) for s in (-1, 1)]


def board():
    deck = both(cutout([(0.30 * np.sign(np.cos(a)) * abs(np.cos(a)) ** 0.5 * 1.15, 0.12 * np.sign(np.sin(a)) * abs(np.sin(a)) ** 0.6) for a in np.linspace(0, 2 * np.pi, 28, False)], 0.0, 0.016, 0.01))
    bent = lambda p: deck(p - np.stack([0 * p[..., 0], 0.13 + np.clip(np.abs(p[..., 0]) - 0.22, 0, 1) * 0.5, 0 * p[..., 0]], -1))
    out = [(bent, TEAL, 1400), (lambda p: np.maximum(fat(bent, 0.004)(p), np.maximum(0.13 - p[..., 1], np.abs(np.abs(p[..., 2]) - 0.04) - 0.014)), YELLOW, 700)]
    for x in (-0.2, 0.2):
        out.append((box((x, 0.09, 0), (0.03, 0.025, 0.07), 0.01), STEEL, 200))
        for s in (-1, 1): out += [(can((x, 0.05, s * 0.10), 0.05, 0.03, 2), ORANGE, 400)]
    return out


def skate():
    boot = melt(0.05, stick((0.09, 0.17, 0), (0.09, 0.36, 0), 0.085, 0.095), stick((0.08, 0.17, 0), (-0.13, 0.155, 0), 0.085, 0.07))
    out = [(but(boot, can((0.09, 0.45, 0), 0.075, 0.12), lambda p: p[..., 1] - 0.10), WHITE, 2000), (box((-0.02, 0.095, 0), (0.20, 0.018, 0.085), 0.012), RED, 400), (but(can((0.09, 0.355, 0), 0.102, 0.022), can((0.09, 0.40, 0), 0.078, 0.10)), RED, 500)]
    for k in range(3): out.append((stick((-0.06 + k * 0.045, 0.235 + k * 0.03, -0.06), (-0.06 + k * 0.045, 0.235 + k * 0.03, 0.06), 0.012), RED, 150))
    for x in (-0.14, 0.12):
        for s in (-1, 1): out += wheel(x, 0.05, s * 0.075, 0.052, 0.026)
    return out


def ball_():
    r = 0.2; o = ball((0, r, 0), r)
    wedge = lambda k: lambda p: np.cos(3 * np.arctan2(p[..., 2], p[..., 0]) + 0.6) * (1 if k else -1) * 0.08 * np.hypot(p[..., 0], p[..., 2]) / 0.2 + 0.0
    return [(both(o, wedge(1)), RED, 1800), (both(o, wedge(0)), CREAM, 1800), (both(ball((0, r, 0), r + 0.004), lambda p: np.hypot(p[..., 0], p[..., 2]) - 0.055), BLUE, 400)]


def banana():
    line = [(x, 0.06, 0.17 - 1.9 * x * x) for x in np.linspace(-0.27, 0.27, 11)]
    n = len(line) - 1; thick = lambda t: 0.024 + 0.048 * np.sin(np.pi * np.clip(t * 0.9 + 0.05, 0, 1)) ** 0.7
    return [(melt(0.012, *[stick(line[i], line[i + 1], thick(i / n), thick((i + 1) / n)) for i in range(n)]), YELLOW, 1600), (stick(line[0], (-0.315, 0.06, -0.035), 0.024, 0.018), BROWN, 200), (stick(line[-1], (0.285, 0.06, 0.012), 0.024, 0.016), INK, 160)]


def apple():
    def f(p):
        q = p - A(0, 0.17, 0); far = np.hypot(q[..., 0], q[..., 2]); return np.hypot(far - 0.075, q[..., 1] * (0.92 + 0.25 * (q[..., 1] < 0) * 0)) - 0.125 - 0.0 * far
    return [(melt(0.06, f, ball((0, 0.15, 0), 0.15)), RED, 1600), (stick((0, 0.25, 0), (0.03, 0.36, 0), 0.012, 0.015), BROWN, 160), (turned(egg((0.10, 0.33, 0), (0.075, 0.012, 0.035)), 2, 14, (0.03, 0.33, 0)), GREEN, 300)]


def cheese():
    w = cutout([(-0.26, -0.13), (0.24, -0.17), (0.24, 0.17)], 0.11, 0.11, 0.015)
    holes = [ball(c, r) for c, r in (((-0.05, 0.13, -0.17), 0.045), ((0.12, 0.08, -0.18), 0.055), ((0.13, 0.225, 0.0), 0.05), ((0.0, 0.225, -0.04), 0.035), ((0.18, 0.19, -0.165), 0.03), ((0.25, 0.10, 0.05), 0.05))]
    return [(but(w, *holes), YELLOW, 2200), (both(fat(w, 0.004), lambda p: 0.232 - p[..., 0]), ORANGE, 400)]


SOCK = [(-0.02, 0.28), (0.14, 0.28), (0.14, 0.02), (0.12, -0.10), (0.02, -0.19), (-0.16, -0.21), (-0.24, -0.15), (-0.23, -0.07), (-0.14, -0.05), (-0.04, 0.0), (-0.02, 0.06)]
def sock():
    f = cutout(SOCK, 0.045, 0.03, 0.028, 0.016); stripe = lambda a, b: both(fat(f, 0.004), lambda p: np.maximum(a - p[..., 2], p[..., 2] - b))
    return [(f, CLOTH('#f08a3a'), 1500), (stripe(0.215, 0.30), CLOTH('#f6ead2'), 400), (stripe(0.13, 0.17), CLOTH('#2f7f8a'), 300), (stripe(0.06, 0.10), CLOTH('#2f7f8a'), 300), (both(fat(f, 0.004), lambda p: p[..., 0] + 0.15 + 0.4 * (p[..., 2] + 0.12)), CLOTH('#f6ead2'), 400)]


def shirt():
    half = [(0.075, 0.23), (0.14, 0.21), (0.29, 0.10), (0.22, 0.0), (0.155, 0.05), (0.155, -0.24)]
    f = but(cutout([(-x, z) for x, z in half[::-1]] + half, 0.04, 0.024, 0.022, 0.012), can((0, 0.04, 0.25), 0.075, 0.2))
    return [(f, CLOTH('#3f86c4'), 1800), (both(ring((0, 0.045, 0.25), 0.083, 0.014), lambda p: p[..., 2] - 0.24), CLOTH('#f6ead2'), 400), (both(fat(f, 0.005), lambda p: 0.045 - p[..., 1], lambda p: flat2([(0.10 * r * np.cos(a), 0.10 * r * np.sin(a) - 0.05) for a, r in zip(np.linspace(np.pi / 2, 2.5 * np.pi, 10, False), [1, 0.45] * 5)], p[..., 0], p[..., 2])), CLOTH('#f5c33a'), 500)]


def hat():
    return [(can((0, 0.02, 0), 0.27, 0.018, 1, 0.014), paint('#6a4a8c', 0.2), 700), (melt(0.03, can((0, 0.13, 0), 0.15, 0.12, 1, 0.05, 0.135)), paint('#6a4a8c', 0.2), 1000), (can((0, 0.065, 0), 0.157, 0.03, 1, 0.006), YELLOW, 500)]


def boot():
    f = cutout([(-0.03, 0.28), (0.15, 0.28), (0.15, -0.20), (0.05, -0.21), (-0.24, -0.21), (-0.27, -0.13), (-0.2, -0.06), (-0.07, -0.03), (-0.03, 0.06)], 0.09, 0.07, 0.06, 0.02)
    return [(f, YELLOW, 1500), (both(fat(f, 0.010), lambda p: p[..., 2] + 0.165), paint('#7a4a2a', 0.3), 500), (both(fat(f, 0.012), lambda p: 0.225 - p[..., 2]), RED, 400)]


def hammer():
    return [(stick((0.28, 0.05, 0), (-0.16, 0.05, 0), 0.034, 0.026), WOOD, 500), (melt(0.02, box((-0.18, 0.05, -0.06), (0.05, 0.05, 0.09), 0.02), can((-0.18, 0.05, -0.15), 0.055, 0.03, 2)), STEEL, 700), (cutout([(-0.225, 0.02), (-0.135, 0.02), (-0.15, 0.11), (-0.22, 0.19), (-0.235, 0.17), (-0.2, 0.09)], 0.05, 0.035, 0.015), STEEL, 400), (stick((0.28, 0.05, 0), (0.12, 0.05, 0), 0.040, 0.037), RED, 400)]


def wrench():
    f = melt(0.03, box((0, 0.03, 0), (0.22, 0.026, 0.035), 0.012), can((-0.23, 0.03, 0), 0.095, 0.028), can((0.23, 0.03, 0), 0.075, 0.028))
    return [(but(f, turned(box((-0.30, 0.03, 0), (0.085, 0.1, 0.042), 0.005), 1, 0), can((0.23, 0.03, 0), 0.040, 0.1), box((0, 0.065, 0), (0.14, 0.014, 0.016), 0.01)), STEEL, 1800)]


def bucket():
    return [(but(can((0, 0.17, 0), 0.145, 0.17, 1, 0.01, 0.2), can((0, 0.20, 0), 0.13, 0.18, 1, 0.01, 0.185)), BLUE, 1800), (ring((0, 0.335, 0), 0.197, 0.014), CREAM, 700), (path([(0.2 * np.cos(a), 0.33 - 0.02 * np.sin(a), -0.19 * np.sin(a)) for a in np.linspace(0, np.pi, 11)], 0.009), STEEL, 500), (can((0, 0.12, 0), 0.171, 0.022, 1, 0.004), CREAM, 400)]


def brush():
    out = [(melt(0.03, stick((0.30, 0.03, 0), (-0.10, 0.03, 0), 0.03, 0.02), box((-0.20, 0.03, 0), (0.10, 0.018, 0.038), 0.016)), TEAL, 900)]
    return out + [(box((-0.27 + k * 0.037, 0.082, 0), (0.017, 0.042, 0.034), 0.008), WHITE if k % 2 else paint('#7fc7e6', 0.4), 160) for k in range(5)]


def soap():
    f = box((0, 0.075, 0), (0.20, 0.075, 0.13), 0.065)
    return [(but(f, box((0, 0.155, 0), (0.12, 0.018, 0.06), 0.015)), PINK, 1400)] + [(ball(c, r), paint('#eaf6fb', 0.95), 200) for c, r in (((-0.14, 0.15, 0.06), 0.035), ((-0.10, 0.165, 0.09), 0.022), ((0.15, 0.145, -0.06), 0.028))]


def roll():
    o = can((0, 0.15, 0), 0.15, 0.13, 0, 0.012); return [(but(o, can((0, 0.15, 0), 0.05, 0.2, 0)), CLOTH('#ebe5d8'), 1500), (but(can((0, 0.15, 0), 0.056, 0.128, 0), can((0, 0.15, 0), 0.042, 0.2, 0)), BROWN, 500), (cutout([(-0.13, -0.33), (0.13, -0.33), (0.13, -0.02), (-0.13, -0.02)], 0.012, 0.012, 0.006), CLOTH('#ebe5d8'), 200)]


def drum():
    out = [(can((0, 0.14, 0), 0.20, 0.13), RED, 700), (can((0, 0.14, 0), 0.185, 0.145), WHITE, 500), (ring((0, 0.255, 0), 0.2, 0.02), YELLOW, 700), (ring((0, 0.025, 0), 0.2, 0.02), YELLOW, 700)]
    z = [(0.206 * np.cos(a), 0.24 if k % 2 else 0.04, 0.206 * np.sin(a)) for k, a in enumerate(np.linspace(0, 2 * np.pi, 17))]
    out.append((path(z, 0.008), CREAM, 900))
    return out + [(either(stick((-0.17, 0.30, s * 0.03 - 0.04), (0.14, 0.30, s * 0.11 - 0.02), 0.012), ball((-0.17, 0.305, s * 0.03 - 0.04), 0.024)), WOOD, 260) for s in (-1, 1)]


def ukulele():
    body = melt(0.05, can((0.17, 0.05, 0), 0.145, 0.045, 1, 0.02), can((0.0, 0.05, 0), 0.105, 0.045, 1, 0.02))
    out = [(body, WOOD, 1200), (can((0.04, 0.094, 0), 0.045, 0.004, 1, 0.002), INK, 200), (box((-0.20, 0.09, 0), (0.17, 0.014, 0.024), 0.008), BROWN, 300), (box((-0.39, 0.09, 0), (0.05, 0.014, 0.04), 0.01), BROWN, 200), (box((0.21, 0.10, 0), (0.012, 0.012, 0.05), 0.005), BROWN, 120)]
    out += [(stick((0.21, 0.114, s * 0.012), (-0.38, 0.108, s * 0.010), 0.003), CREAM, 60) for s in (-1.4, -0.45, 0.45, 1.4)]
    return out + [(ball((-0.39 + a, 0.09, s * 0.05), 0.014), CREAM, 80) for a in (-0.022, 0.022) for s in (-1, 1)]


def whistle():
    f = melt(0.02, can((0.10, 0.08, 0), 0.115, 0.075, 1, 0.02), box((-0.10, 0.08, 0.066), (0.17, 0.05, 0.045), 0.015))
    return [(but(f, box((-0.045, 0.16, 0.066), (0.022, 0.05, 0.034), 0.004)), YELLOW, 1500), (can((0.10, 0.155, 0), 0.05, 0.006, 1, 0.003), RED, 200), (ring((0.225, 0.08, -0.05), 0.035, 0.009), STEEL, 300), (path([(0.25, 0.05, -0.07), (0.30, 0.02, -0.13), (0.22, 0.015, -0.19), (0.05, 0.015, -0.18), (-0.10, 0.015, -0.14)], 0.013), RED, 500)]


def pin():
    prof = [(-0.30, 0.055), (-0.25, 0.062), (-0.16, 0.045), (-0.08, 0.052), (0.04, 0.095), (0.14, 0.10), (0.24, 0.075), (0.30, 0.055)]
    f = melt(0.02, *[stick((a, 0.1, 0), (b, 0.1, 0), r, s) for (a, r), (b, s) in zip(prof, prof[1:])])
    band = lambda a, b: both(fat(f, 0.004), lambda p: np.maximum(a - p[..., 0], p[..., 0] - b)); return [(f, WHITE, 1400), (band(-0.19, -0.165), RED, 260), (band(-0.145, -0.12), RED, 260)]


def barrow():
    tub = lambda g, y: lambda p: np.maximum(box((0.02, 0.21 + y, 0), (0.17 - g, 0.085, 0.13 - g), 0.02)(p - np.stack([0 * p[..., 1], 0 * p[..., 1], 0 * p[..., 1]], -1)), -1)
    out = [(but(tub(0, 0), tub(0.018, 0.03)), GREEN, 1200), (can((0.02, 0.225, 0), 0.10, 0.05, 1, 0.045, 0.12), paint('#6b4429', 0.15), 400)]
    out += [(path([(-0.25, 0.07, s * 0.035), (-0.10, 0.12, s * 0.09), (0.18, 0.16, s * 0.12), (0.33, 0.22, s * 0.12)], 0.014), WOOD, 400) for s in (-1, 1)] + [(stick((0.13, 0.14, s * 0.11), (0.15, 0.0, s * 0.11), 0.014), WOOD, 160) for s in (-1, 1)]
    return out + [(stick((0.27, 0.196, s * 0.12), (0.33, 0.22, s * 0.12), 0.02), RED, 160) for s in (-1, 1)] + wheel(-0.25, 0.075, 0, 0.075, 0.022)


# ---------------------------------------------------------------- plainly trash

def peel():
    out = []
    for k, (a, l) in enumerate(((20, 0.27), (110, 0.24), (200, 0.27), (300, 0.25))):
        c, s = np.cos(np.radians(a)), np.sin(np.radians(a)); pts = [(0.03 * c, 0.15, 0.03 * s), (0.12 * c, 0.12, 0.12 * s), (0.20 * c, 0.05, 0.20 * s), (l * c, 0.02, l * s)]
        out.append((lambda p, pts=pts: path(pts, 0.036, 0.022)(p * A(1, 1.0, 1)), paint('#d9a52a', 0.4), 500)); out.append((path([(x * 1.02, y + 0.018, z * 1.02) for x, y, z in pts], 0.028, 0.012), paint('#f5e8b8', 0.3), 400))
    return out + [(stick((0, 0.13, 0), (0.015, 0.25, 0.01), 0.036, 0.018), paint('#d9a52a', 0.4), 300), (ball((0.016, 0.262, 0.01), 0.022), BROWN, 100), (either(ball((0.11, 0.142, 0.05), 0.016), ball((-0.13, 0.122, -0.05), 0.014)), BROWN, 160)]


def core():
    f = melt(0.03, can((-0.10, 0.12, 0), 0.10, 0.04, 0, 0.03), can((0.10, 0.12, 0), 0.11, 0.04, 0, 0.03))
    return [(f, RED, 900), (melt(0.03, stick((-0.10, 0.12, 0), (0.10, 0.12, 0), 0.055), can((-0.085, 0.12, 0), 0.085, 0.03, 0), can((0.085, 0.12, 0), 0.09, 0.03, 0)), paint('#f2e2ae', 0.3), 900), (stick((-0.14, 0.12, 0), (-0.23, 0.14, 0.02), 0.012), BROWN, 120), (either(egg((0.0, 0.17, -0.012), (0.026, 0.012, 0.012)), egg((0.02, 0.155, 0.03), (0.022, 0.012, 0.012))), INK, 160)]


def fish():
    bone = paint('#f2ead6', 0.4)
    out = [(stick((-0.14, 0.04, 0), (0.22, 0.03, 0), 0.016, 0.012), bone, 260), (cutout([(0.20, 0.0), (0.31, 0.11), (0.28, 0.0), (0.31, -0.11)], 0.03, 0.014, 0.008), bone, 260), (cutout([(-0.32, 0.0), (-0.22, 0.10), (-0.12, 0.075), (-0.12, -0.075), (-0.22, -0.10)], 0.05, 0.04, 0.03), bone, 500)]
    out += [(stick((x, 0.036, 0), (x + 0.04, 0.02, s * (0.12 - 0.22 * (x + 0.08))), 0.011, 0.007), bone, 120) for x in (-0.07, -0.01, 0.05, 0.11, 0.16) for s in (-1, 1)]
    return out + [(either(turned(box((-0.21, 0.092, 0.03), (0.032, 0.006, 0.007), 0.004), 1, 45, (-0.21, 0, 0.03)), turned(box((-0.21, 0.092, 0.03), (0.032, 0.006, 0.007), 0.004), 1, -45, (-0.21, 0, 0.03))), INK, 200)]


def paper():
    rng = np.random.default_rng(7); k = np.arange(34) + 0.5; a = k * 2.39996; y = 1 - 2 * k / 34; w = np.stack([np.sqrt(1 - y * y) * np.cos(a), y, np.sqrt(1 - y * y) * np.sin(a)], 1) + 0.12 * rng.normal(size=(34, 3)); w /= size(w)[:, None]; d = 0.15 + 0.045 * rng.random(34)
    return [(lambda p: np.max([(p - A(0, 0.18, 0)) @ n - e for n, e in zip(w, d)], 0), CLOTH('#ece7da'), 1200), (lambda p: np.maximum(np.max([(p - A(0, 0.18, 0)) @ n - e - 0.002 for n, e in zip(w, d)], 0), np.abs((p @ A(0.3, 0.9, 0.35)) - 0.24 + 0.02 * np.sin(p[..., 0] * 40)) - 0.004), paint('#7f94b8', 0.1), 500)]


def can_():
    f = lambda p: can((0, 0.11, 0), 0.11, 0.19, 0, 0.012)(np.stack([p[..., 0], p[..., 1] + 0.03 * np.sin(p[..., 0] * 22), p[..., 2] - 0.035 * np.sin(p[..., 0] * 17 + 1)], -1) * A(1, 1.25, 1)) * 0.7
    return [(f, STEEL, 1500), (both(fat(f, 0.003), lambda p: np.abs(p[..., 0]) - 0.12), GREEN, 1200), (both(fat(f, 0.006), lambda p: np.abs(p[..., 0] + 0.02) - 0.035), CREAM, 500)]


def bulb():
    glass = paint('#e8eef0', 0.95); f = melt(0.05, ball((-0.09, 0.13, 0), 0.13), stick((0.0, 0.13, 0), (0.09, 0.13, 0), 0.065))
    bite = lambda p: 0.13 + 0.10 * flat2([(np.cos(a) * r, np.sin(a) * r) for a, r in zip(np.linspace(0, 2 * np.pi, 14, False), [1.0, 0.6] * 7)], (p[..., 0] + 0.10) / 0.1, p[..., 2] / 0.1) - 0.13 + 0 * p[..., 1]
    return [(but(f, fat(f, -0.012), lambda p: np.maximum(bite(p), 0.13 - p[..., 1])), glass, 2200), (can((0.16, 0.13, 0), 0.062, 0.06, 0, 0.01), STEEL, 400), (either(*[ring((x, 0.13, 0), 0.062, 0.008, 0) for x in (0.13, 0.155, 0.18)]), DARK, 500), (path([(0.10, 0.13, -0.03), (-0.03, 0.14, -0.045), (-0.05, 0.17, -0.01), (-0.07, 0.13, 0.02), (-0.03, 0.14, 0.04), (0.10, 0.13, 0.03)], 0.006), ORANGE, 300), (either(turned(box((-0.24, 0.012, -0.13), (0.035, 0.006, 0.02), 0.003), 1, 25, (-0.24, 0, -0.13)), box((-0.05, 0.012, -0.19), (0.025, 0.006, 0.02), 0.003)), glass, 200)]


# ---------------------------------------------------------------- what's wrong underneath

def star(x, z, r, n=9, seed=1, deep=0.55):
    g = np.random.default_rng(seed); return [(x + r * k * np.cos(a), z + r * k * np.sin(a)) for a, k in zip(np.linspace(0, 2 * np.pi, 2 * n, False) + 0.1 * g.normal(size=2 * n), [1 + 0.2 * g.random() if i % 2 else deep + 0.15 * g.random() for i in range(2 * n)])]


def under(parts, x, z, how, r=0.09, thin=False):
    """A patch that lies on the underside, whatever its shape."""
    lo, hi = zip(*[(v[0].min(0), v[0].max(0)) for v in [triangles(f, 0.02, 9999) for f, *_ in parts]]); lo, hi = np.min(lo, 0), np.max(hi, 0); mid = (lo + hi) / 2; x, z = x + mid[0], z + mid[2]
    skin = either(*[f for f, *_ in parts]); low = lambda p: p[..., 1] - (lo[1] + 0.014 if thin else mid[1])
    patch = lambda points, by: both(fat(skin, by), lambda p: flat2(points, p[..., 0], p[..., 2]), low)
    if how == 'hole':
        g = np.random.default_rng(3); cracks = [[(x + np.cos(a) * r * 0.8, z + np.sin(a) * r * 0.8), (x + np.cos(a + 0.25) * r * 1.35, z + np.sin(a + 0.25) * r * 1.35), (x + np.cos(a) * r * 1.8, z + np.sin(a) * r * 1.8), (x + np.cos(a + 0.17) * r * 1.35, z + np.sin(a + 0.17) * r * 1.35)] for a in g.random(4) * 6.28]
        return [(patch(star(x, z, r * 1.12, seed=5), 0.005), paint('#f0e2c4', 0.15), 400), (patch(star(x, z, r * 0.86, seed=5), 0.009), paint('#0c0a10', 0.05), 400), (either(*[patch(c, 0.006) for c in cracks]), paint('#1a1518', 0.1), 400)]
    if how == 'mold':
        g = np.random.default_rng(4); spots = [(x + g.normal() * r * 0.75, z + g.normal() * r * 0.6, r * (0.28 + 0.35 * g.random())) for _ in range(9)]
        deep = lambda a, b: min((y for y in np.linspace(lo[1] - 0.01, mid[1], 80) if skin(A(a, y, b)[None])[0] < 0), default=None)
        blobs = [(a, deep(a, b), b, q) for a, b, q in spots]; blobs = [q for q in blobs if q[1] is not None]
        return [(melt(0.02, *[egg((a, y, b), (q, 0.022, q)) for a, y, b, q in blobs]), paint('#5d8f5a', 0.05), 900), (either(*[egg((a, y - 0.012, b), (q * 0.5, 0.02, q * 0.5)) for a, y, b, q in blobs[::2]]), paint('#c9d8b0', 0.05), 400)]
    if how == 'worm':
        y = lo[1]; return [(patch(star(x, z, r * 0.6, deep=0.9), 0.006), paint('#3a1c14', 0.1), 300), (path([(x, y + 0.05, z), (x + 0.01, y - 0.03, z - 0.01), (x + 0.05, y - 0.06, z - 0.03), (x + 0.10, y - 0.045, z - 0.03)], 0.024, 0.026), PINK, 500), (either(*[ball((x + 0.112, y - 0.05, z - 0.03 + s * 0.013), 0.008) for s in (-1, 1)]), INK, 80)]
    if how == 'hair':
        g = np.random.default_rng(6); out = []
        for k in range(8):
            a = g.random() * 6.28; c = [(x + (t - 0.5) * 0.26 * np.cos(a) + 0.03 * np.sin(t * 7 + k), z + (t - 0.5) * 0.20 * np.sin(a) + 0.03 * np.cos(t * 6 + k)) for t in np.linspace(0, 1, 9)]; out.append(path([(u, lo[1] + 0.002, v) for u, v in c], 0.007))
        return [(either(*out), INK, 1500)]


WRONG = dict(mug=(0, 0, 'hole', 0.085), pan=(-0.17, 0, 'hole', 0.09), teapot=(0.03, 0, 'hole', 0.075), duck=(0.05, 0, 'hole', 0.08), ball=(0, 0, 'hole', 0.075), apple=(0, 0, 'worm', 0.09), cheese=(0.04, -0.01, 'mold', 0.10), sock=(0.09, -0.02, 'hole', 0.055), hat=(0, 0, 'hole', 0.10), boot=(0.10, 0.06, 'hole', 0.06), bucket=(0, 0, 'hole', 0.10), soap=(0, 0, 'hair', 0.1), drum=(0, 0, 'hole', 0.11))
GOOD = dict(mug=mug, pan=pan, teapot=teapot, duck=duck, car=car, board=board, skate=skate, ball=ball_, banana=banana, apple=apple, cheese=cheese, sock=sock, shirt=shirt, hat=hat, boot=boot, hammer=hammer, wrench=wrench, bucket=bucket, brush=brush, soap=soap, roll=roll, drum=drum, ukulele=ukulele, whistle=whistle, pin=pin, barrow=barrow)
TRASH = dict(peel=peel, core=core, fish=fish, paper=paper, can=can_, bulb=bulb)


def parcel():
    P = paint('#c79a63', 0.2); R = paint('#e84a3a', 0.5); b = box((0, 0.15, 0), (0.2, 0.15, 0.17), 0.02)
    return [(b, P, 500), (both(fat(b, 0.005), lambda p: np.minimum(np.abs(p[..., 0]) - 0.026, np.abs(p[..., 2]) - 0.026)), R, 700), (either(turned(ring((0.075, 0.335, 0), 0.05, 0.015, 2), 2, 0), ring((-0.075, 0.335, 0), 0.05, 0.015, 2), ball((0, 0.315, 0), 0.03)), R, 900)]


def glove(grip):
    """A work glove, fingers away from whoever wears it, palm down. It takes the player's colour."""
    G = paint('#ffffff', 0.35, of=1.0); W = paint('#f6ead2', 0.2); out = []
    if grip:
        f = [path([(x, 0.10, 0.06), (x * 1.04, 0.10, 0.15), (x * 1.04, 0.03, 0.19), (x, -0.035, 0.15)], 0.042, 0.036) for x in (-0.105, -0.035, 0.035, 0.105)]; thumb = path([(-0.12, 0.06, -0.04), (-0.17, 0.01, 0.03), (-0.12, -0.04, 0.09)], 0.046, 0.040)
    else:
        f = [path([(x, 0.085, 0.05), (x * 1.25, 0.09, 0.17), (x * 1.4, 0.06, l)], 0.042, 0.034) for x, l in ((-0.105, 0.245), (-0.035, 0.285), (0.035, 0.28), (0.105, 0.235))]; thumb = path([(-0.11, 0.06, -0.05), (-0.20, 0.05, 0.01), (-0.24, 0.035, 0.08)], 0.047, 0.038)
    palm = box((0, 0.085, -0.02), (0.145, 0.05, 0.115), 0.048)
    return [(melt(0.03, palm, *f, thumb), G, 2600), (can((0, 0.085, -0.175), 0.112, 0.045, 2, 0.03), W, 600)] + [(box((x, 0.137, 0.0), (0.008, 0.008, 0.05), 0.006), W, 80) for x in (-0.05, 0.0, 0.05)]


def one(name):
    """By its name in Sim/Things.cs."""
    if name == 'wrapped': return model(parcel())
    if name in ('open', 'grip'): return model(glove(name == 'grip'), floor=False)
    base = name[:-4] if name.endswith('_bad') else name; parts = (GOOD.get(base) or TRASH[base])()
    if name.endswith('_bad'):
        x, z, how, r = WRONG[base]; parts = parts + under(parts, x, z, how, r, base in ('pan', 'bucket', 'mug'))
    return model(parts)


NAMES = [*GOOD, *TRASH, *(k + '_bad' for k in GOOD if k in WRONG), 'wrapped', 'open', 'grip']

if __name__ == '__main__':
    import multiprocessing, os, time
    t = time.time(); here = os.path.dirname(os.path.abspath(__file__)); os.makedirs(os.path.join(here, 'work'), exist_ok=True)
    with multiprocessing.Pool() as pool: all_ = dict(zip(NAMES, pool.map(one, NAMES, 1)))
    print(save(os.path.join(here, 'work', 'things.bytes'), all_), 'bytes,', sum(len(m[5]) for m in all_.values()), 'triangles,', round(time.time() - t), 's')
