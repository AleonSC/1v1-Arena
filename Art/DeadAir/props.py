"""What stands about on the ship, and what moves on it. A fixture's size is the one it has in Sim/Ship.cs."""
import random
from base import *


def rows(n, lo, hi): return [lo + (hi - lo) * (i + 0.5) / n for i in range(n)]


def buttons(m, x0, x1, y, z0, z1, nx, nz, seed=1, rot=(0, 0, 0), place=None, feed=0.0):
    """A bank of little keys and lights on a panel facing -y (or placed and turned)."""
    r = random.Random(seed)
    old = m.place
    if place is not None: m.place = old @ place
    sx, sz = (x1 - x0) / nx, (z1 - z0) / nz
    for i in range(nx):
        for j in range(nz):
            x, z = x0 + sx * (i + 0.5), z0 + sz * (j + 0.5)
            k = r.random()
            if k < 0.12: continue
            if k < 0.36: m.box((x, y - 0.004, z), (sx * 0.62, 0.012, sz * 0.55), 'Glow', r.choice((AMBER, AMBER, '#ff5a3c', GREEN, BLUE, WHITE)), alpha=feed)
            elif k < 0.8: m.box((x, y - 0.006, z), (sx * 0.62, 0.016, sz * 0.55), 'Paint', r.choice((BONE, PUTTY, '#77716a', RUST, INK)), 0.002, 1)
            else: m.cyl((x, y - 0.012, z), min(sx, sz) * 0.28, 0.024, 'Steel', STEEL, seg=8, rot=(90, 0, 0))
    m.place = old


def dial(m, p, r, turned=30, col=BONE):
    m.cyl(p, r * 1.15, 0.014, 'Steel', IRON, seg=18, rot=(90, 0, 0))
    m.cyl((p[0], p[1] - 0.006, p[2]), r, 0.006, 'Paint', col, seg=18, rot=(90, 0, 0))
    a = math.radians(turned)
    m.box((p[0] + math.sin(a) * r * 0.35, p[1] - 0.011, p[2] + math.cos(a) * r * 0.35), (0.005, 0.004, r * 1.0), 'Paint', RED, rot=(0, turned, 0))


def screen(m, c, w, h, col=GREEN, lines=5, rot=(0, 0, 0), seed=1):
    """A small picture tube showing a few lines of something."""
    old = m.place; m.place = old @ at(c, rot)
    r = random.Random(seed)
    m.box((0, 0.02, 0), (w * 1.22, 0.07, h * 1.25), 'Paint', PUTTY, 0.012, 2)
    m.box((0, -0.014, 0), (w, 0.012, h), 'Shell', '#06110b', 0.006, 2)
    for i in range(lines):
        z = h * 0.36 - h * 0.72 * i / max(1, lines - 1)
        l = w * (0.25 + 0.55 * r.random())
        m.box((-w * 0.42 + l / 2, -0.021, z), (l, 0.002, h * 0.05), 'Glow', shade(col, 0.7), alpha=0)
    m.place = old


# ---------------------------------------------------------------- the engine room

def Reactor():
    m = Model('Reactor')
    m.cyl((0, 0, 0.12), 1.5, 0.24, 'Steel', IRON, seg=40, bevel=0.03)
    m.lathe([(1.36, 0.24), (1.36, 0.5), (1.2, 0.62), (1.2, 0.78)], 'Panel', PUTTY, seg=40)
    m.lathe([(1.2, 2.06), (1.2, 2.2), (1.4, 2.34), (1.4, 2.8)], 'Panel', PUTTY, seg=40)
    m.lathe([(0.62, 0.7), (0.5, 0.95), (0.44, 1.42), (0.5, 1.9), (0.62, 2.12)], 'Glow', '#6fc8ff', seg=32, alpha=0, caps=False)
    for z in (0.92, 1.18, 1.44, 1.7, 1.96): m.ring((0, 0, z), 0.68, 0.035, 'Steel', '#6d757b', seg=36)
    for i in range(12):
        a = i * 30
        old = m.place; m.place = old @ turn(z=a)
        if i % 2 == 0:
            m.box((0, -1.1, 1.42), (0.13, 0.2, 1.36), 'Panel', ORANGE, 0.02, 1); bolts(m, [(0, -1.21, z) for z in (0.95, 1.42, 1.9)], 0.018)
            m.box((0, -1.42, 2.55), (0.5, 0.09, 0.26), 'Paint', PUTTY, 0.012, 1); vents(m, 0, -1.47, 2.55, 0.4, 0.18, 4)
        else:
            m.box((0, -1.39, 0.37), (0.42, 0.06, 0.18), 'Paint', IRON, 0.01, 1); lamp(m, (-0.12, -1.425, 0.37), 0.016, AMBER); lamp(m, (0, -1.425, 0.37), 0.016, GREEN); lamp(m, (0.12, -1.425, 0.37), 0.016, '#ff5a3c')
            pipe(m, [(0, -1.24, 0.6), (0, -1.24, 2.2)], 0.035, STEEL)
        m.place = old
    for a in range(0, 360, 60): stripes_ring = m.place; m.place = stripes_ring @ turn(z=a + 30); stripes(m, -0.35, 0.35, -1.372, 0.255 + 0.01, 0.03); m.place = stripes_ring
    return m


def Console():
    m = Model('Console')
    m.box((0, 0.1, 0.42), (1.76, 0.56, 0.84), 'Panel', PUTTY, 0.02, 1)
    m.box((0, 0.02, 0.05), (1.7, 0.66, 0.1), 'Rubber', INK)
    m.box((0, -0.12, 0.86), (1.8, 0.56, 0.05), 'Paint', CREAM, 0.015, 2, rot=(10, 0, 0))
    m.box((0, 0.24, 1.08), (1.8, 0.3, 0.44), 'Panel', CREAM, 0.025, 2)
    screen(m, (-0.52, 0.075, 1.09), 0.42, 0.28, GREEN, 6, seed=3); screen(m, (0.02, 0.075, 1.09), 0.42, 0.28, AMBER, 4, seed=5)
    buttons(m, 0.36, 0.84, 0.085, 0.93, 1.24, 6, 5, 7)
    buttons(m, -0.8, 0.1, -0.03, -0.2, 0.12, 14, 5, 9, place=at((0, -0.12, 0.89), (-80, 0, 0)))
    for i in range(4): dial(m, (0.3 + i * 0.14, -0.0, 0.905), 0.0, 0) if False else m.cyl((0.28 + i * 0.15, -0.13, 0.905), 0.028, 0.04, 'Paint', INK, seg=14, rot=(10, 0, 0))
    m.box((0.05, -0.3, 0.845), (1.7, 0.03, 0.03), 'Steel', STEEL, 0.008, 1, rot=(10, 0, 0))
    for x in (-0.45, 0.45): vents(m, x, -0.182, 0.45, 0.62, 0.36, 7)
    m.text('AUX 4', (-0.72, 0.086, 1.285), 0.05, 'Paint', INK, 0.002)
    return m


def Tank():
    m = Model('Tank')
    m.cyl((0, 0, 0.08), 0.62, 0.16, 'Steel', IRON, seg=28)
    m.lathe([(0.5, 0.14), (0.6, 0.26), (0.62, 0.36), (0.62, 1.9), (0.58, 2.08), (0.4, 2.24), (0.16, 2.3)], 'Panel', '#8a9a96', seg=30)
    for z in (0.5, 1.15, 1.8): m.ring((0, 0, z), 0.625, 0.02, 'Steel', IRON, seg=30, sides=6)
    m.cyl((0, 0, 2.33), 0.1, 0.12, 'Steel', STEEL, seg=12); m.ring((0, 0, 2.38), 0.12, 0.016, 'Paint', RED, seg=18, sides=6)
    m.box((0, -0.62, 1.34), (0.34, 0.03, 0.24), 'Paint', CREAM, 0.006, 1); m.text('O2', (0, -0.64, 1.34), 0.17, 'Paint', RED, 0.003)
    m.cyl((0.0, -0.625, 0.86), 0.075, 0.03, 'Steel', IRON, seg=16, rot=(90, 0, 0)); dial(m, (0, -0.645, 0.86), 0.06, 65)
    pipe(m, [(0.28, -0.6, 0.12), (0.28, -0.6, 0.62), (0.28, -0.42, 0.62)], 0.03, RUST)
    return m


def Barrel():
    m = Model('Barrel')
    m.lathe([(0.3, 0), (0.315, 0.02), (0.31, 0.3), (0.32, 0.32), (0.31, 0.34), (0.31, 0.61), (0.32, 0.63), (0.31, 0.65), (0.315, 0.93), (0.3, 0.95), (0.29, 0.93), (0, 0.93)], 'Panel', '#b5762a', seg=24)
    m.cyl((0.14, 0, 0.94), 0.04, 0.025, 'Steel', STEEL, seg=10); m.box((0, -0.312, 0.47), (0.24, 0.012, 0.18), 'Paint', CREAM, 0.003, 1, rot=(0, 0, 0))
    m.text('FUEL', (0, -0.32, 0.47), 0.09, 'Paint', INK, 0.002)
    return m


# ---------------------------------------------------------------- the bridge

def Helm():
    """The flight deck under the front window: 4.2 m of it."""
    m = Model('Helm')
    m.box((0, 0.18, 0.36), (4.16, 0.76, 0.72), 'Panel', PUTTY, 0.025, 1)
    m.box((0, 0.1, 0.05), (4.1, 1.0, 0.1), 'Rubber', INK)
    m.box((0, -0.2, 0.78), (4.2, 0.78, 0.07), 'Paint', CREAM, 0.02, 2, rot=(12, 0, 0))
    m.box((0, 0.36, 0.98), (4.2, 0.4, 0.3), 'Panel', CREAM, 0.03, 2, rot=(-14, 0, 0))
    for i, x in enumerate((-1.65, -0.95, 0.0, 0.95, 1.65)):
        screen(m, (x, 0.13, 1.0), 0.46 if i != 2 else 0.6, 0.2, (GREEN, AMBER, GREEN, BLUE, AMBER)[i], 5, (-14, 0, 0), i + 11)
    for i, x in enumerate((-1.55, -0.62, 0.62, 1.55)): buttons(m, x - 0.36, x + 0.36, -0.045, -0.24, 0.2, 9, 6, 20 + i, place=at((0, -0.2, 0.78), (-78, 0, 0)))
    for x in (-1.1, 1.1):  # yokes
        m.cyl((x, -0.38, 0.86), 0.035, 0.26, 'Steel', IRON, seg=12, rot=(30, 0, 0)); m.box((x, -0.45, 0.98), (0.05, 0.05, 0.06), 'Paint', INK, 0.01, 1)
        for s in (-1, 1): pipe(m, [(x, -0.45, 0.98), (x + s * 0.13, -0.46, 0.96), (x + s * 0.15, -0.47, 1.06)], 0.018, INK, 'Rubber')
    m.box((0, -0.32, 0.86), (0.26, 0.3, 0.1), 'Paint', IRON, 0.02, 2, rot=(12, 0, 0))
    for i in range(3): pipe(m, [(-0.07 + i * 0.07, -0.33, 0.9), (-0.07 + i * 0.07, -0.27 - i * 0.03, 1.03)], 0.011, STEEL); m.ball((-0.07 + i * 0.07, -0.265 - i * 0.03, 1.04), 0.024, 'Paint', (RED, BONE, YELLOW)[i], seg=10)
    for x in (-1.6, -0.55, 0.55, 1.6): vents(m, x, -0.204, 0.4, 0.7, 0.34, 7)
    return m


def Chair():
    m = Model('Chair')
    m.cyl((0, 0, 0.03), 0.3, 0.06, 'Steel', IRON, seg=20); m.cyl((0, 0, 0.24), 0.05, 0.4, 'Steel', STEEL, seg=14)
    m.box((0, 0, 0.47), (0.52, 0.52, 0.12), 'Quilt', RUST, 0.04, 3)
    m.box((0, 0.27, 0.86), (0.5, 0.12, 0.72), 'Quilt', RUST, 0.045, 3, rot=(-8, 0, 0)); m.box((0, 0.36, 1.23), (0.3, 0.1, 0.17), 'Quilt', shade(RUST, 0.8), 0.04, 3, rot=(-8, 0, 0))
    for s in (-1, 1): m.box((s * 0.3, 0.0, 0.66), (0.07, 0.4, 0.05), 'Paint', INK, 0.015, 2); m.box((s * 0.3, 0.12, 0.56), (0.04, 0.06, 0.18), 'Steel', IRON)
    return m


def Chart():
    """The chart table: a glowing plot of where they are."""
    m = Model('Chart')
    m.cyl((0, 0, 0.05), 0.5, 0.1, 'Steel', IRON, seg=28); m.lathe([(0.34, 0.1), (0.28, 0.4), (0.4, 0.72)], 'Panel', PUTTY, seg=28)
    m.lathe([(0.4, 0.72), (0.75, 0.82), (0.75, 0.92), (0.7, 0.95), (0.62, 0.95), (0.6, 0.93)], 'Paint', CREAM, seg=40)
    m.cyl((0, 0, 0.925), 0.6, 0.01, 'Shell', '#041018', seg=40)
    for r in (0.18, 0.36, 0.52): m.ring((0, 0, 0.932), r, 0.0035, 'Glow', shade(BLUE, 0.7), seg=40, sides=4, alpha=0)
    m.ball((0.05, 0.02, 0.95), 0.05, 'Glow', AMBER, seg=12, alpha=0); m.ball((-0.32, 0.17, 0.94), 0.022, 'Glow', BLUE, seg=10, alpha=0); m.ball((0.2, -0.3, 0.94), 0.016, 'Glow', RED, seg=10, alpha=0)
    m.tube([(-0.32, 0.17, 0.936), (-0.1, 0.3, 0.936), (0.3, 0.28, 0.936), (0.5, 0.05, 0.936)], 0.004, 'Glow', GREEN, seg=4, smooth_path=5, alpha=0)
    for i in range(8):
        a = math.radians(i * 45 + 10); m.box((math.cos(a) * 0.68, math.sin(a) * 0.68, 0.955), (0.05, 0.03, 0.02), 'Paint', (RED, BONE, INK, YELLOW)[i % 4], 0.004, 1, rot=(0, 0, i * 45 + 100))
    return m


# ---------------------------------------------------------------- cargo, shuttle bay, disposal

def Container():
    m = Model('Container')
    c = '#3f6467'
    m.box((0, 0, 1.16), (2.4, 2.2, 2.2), 'Panel', c, 0.02, 1)
    for x in (-1.18, 1.18):
        for y in (-1.08, 1.08): m.box((x, y, 1.15), (0.14, 0.14, 2.3), 'Steel', shade(c, 0.6), 0.015, 1)
    for z in (0.08, 2.22):
        for y in (-1.09, 1.09): m.box((0, y, z), (2.4, 0.12, 0.14), 'Steel', shade(c, 0.6), 0.015, 1)
        for x in (-1.19, 1.19): m.box((x, 0, z), (0.12, 2.1, 0.14), 'Steel', shade(c, 0.6), 0.015, 1)
    for i in range(7): m.box((-1.215, -0.82 + i * 0.27, 1.15), (0.05, 0.12, 1.9), 'Panel', shade(c, 0.85), 0.015, 1); m.box((1.215, -0.82 + i * 0.27, 1.15), (0.05, 0.12, 1.9), 'Panel', shade(c, 0.85), 0.015, 1)
    for x in (-0.78, -0.24, 0.24, 0.78): m.cyl((x, -1.13, 1.15), 0.022, 2.0, 'Steel', STEEL, seg=8); m.box((x, -1.15, 1.0), (0.05, 0.03, 0.3), 'Steel', IRON, 0.005, 1)
    m.box((0, -1.105, 1.15), (0.02, 0.02, 2.0), 'Paint', INK)
    m.box((-0.5, -1.107, 1.82), (0.5, 0.01, 0.2), 'Paint', BONE); m.text('KES-114', (-0.5, -1.116, 1.82), 0.11, 'Paint', INK, 0.002); stripes(m, 0.32, 0.96, -1.107, 1.82, 0.14)
    return m


def crate(m, c, s, col, turned=0, name='', seed=1):
    old = m.place; m.place = old @ at(c, (0, 0, turned))
    w, d, h = s
    m.box((0, 0, h / 2), (w * 0.95, d * 0.95, h * 0.95), 'Panel', col, 0.012, 1)
    e = min(s) * 0.09
    for x in (-1, 1):
        for y in (-1, 1): m.box((x * (w - e) / 2, y * (d - e) / 2, h / 2), (e, e, h), 'Paint', shade(col, 0.55), 0.008, 1)
    for z in (e / 2, h - e / 2):
        for y in (-1, 1): m.box((0, y * (d - e) / 2, z), (w - e, e, e), 'Paint', shade(col, 0.55), 0.008, 1)
        for x in (-1, 1): m.box((x * (w - e) / 2, 0, z), (e, d - e, e), 'Paint', shade(col, 0.55), 0.008, 1)
    for y, r in ((-1, 0), (1, 180)):
        q = m.place; m.place = q @ turn(z=r)
        for x in (-w * 0.22, w * 0.22): m.box((x, -d * 0.49, h * 0.72), (w * 0.09, 0.03, h * 0.12), 'Steel', STEEL, 0.006, 1)
        if name: m.box((0, -d * 0.478, h * 0.4), (w * 0.5, 0.012, h * 0.2), 'Paint', BONE); m.text(name, (0, -d * 0.478 - 0.008, h * 0.4), h * 0.13, 'Paint', INK, 0.002)
        m.place = q
    m.place = old


def Crates():
    m = Model('Crates')
    crate(m, (-0.36, 0.38, 0), (1.0, 1.0, 0.95), OLIVE, 0, 'RATIONS'); crate(m, (0.5, -0.38, 0), (0.78, 0.9, 0.72), '#8a5a2b', 4, 'PARTS'); crate(m, (-0.42, -0.5, 0), (0.7, 0.62, 0.5), PUTTY, -6)
    crate(m, (-0.3, 0.34, 0.95), (0.85, 0.8, 0.78), '#6d7d86', 9, 'MED'); crate(m, (0.5, 0.46, 0), (0.62, 0.74, 1.1), '#7a3a24', 0)
    m.box((0.5, -0.38, 0.76), (0.5, 0.4, 0.07), 'Fabric', '#3c4030', 0.02, 2, rot=(0, 0, 12))
    return m


def Crate():
    m = Model('Crate'); crate(m, (0, 0, 0), (1.16, 1.16, 1.02), '#8a5a2b', 0, 'FRAGILE'); m.box((0.1, 0.12, 1.06), (0.6, 0.4, 0.06), 'Paint', PUTTY, 0.012, 1, rot=(0, 0, 14)); return m


def Pod():
    """A two-seat shuttle, half taken apart, on a cradle."""
    m = Model('Pod')
    hull = [(0.02, -1.5), (0.34, -1.38), (0.62, -1.05), (0.78, -0.55), (0.82, 0.1), (0.8, 0.7), (0.66, 1.15), (0.5, 1.35)]
    m.lathe(hull, 'Panel', BONE, (0, 0, 1.0), seg=36, rot=(-90, 0, 0), size=(1, 0.86, 1))
    m.lathe([(0.5, 0), (0.56, 0.05), (0.42, 0.24), (0.36, 0.22), (0.4, 0.06)], 'Steel', IRON, (0, 1.35, 1.0), seg=28, rot=(-90, 0, 0))
    m.ball((0, -0.72, 1.36), (0.46, 0.62, 0.36), 'Shell', '#0a1a20', seg=24, rot=(14, 0, 0))
    for a in (-0.36, 0, 0.36): m.tube([(a * 0.4, -1.28, 1.36), (a * 1.15, -0.8, 1.72 - abs(a) * 0.3), (a * 1.2, -0.2, 1.7 - abs(a) * 0.3)], 0.022, 'Paint', PUTTY, seg=6, smooth_path=4)
    for s in (-1, 1):
        m.slab([(0, 0), (0.0, 0.9), (0.24 * s, 0.75), (0.24 * s, 0.25)] if s > 0 else [(0, 0), (-0.24, 0.25), (-0.24, 0.75), (0, 0.9)], 0.06, 'Panel', ORANGE, at((s * 0.74, 0.25, 0.92)), 0.01)
        m.cyl((s * 0.8, 0.86, 0.78), 0.14, 0.7, 'Steel', '#6d7276', seg=18, rot=(90, 0, 0), bevel=0.02); m.cyl((s * 0.8, 1.24, 0.78), 0.1, 0.08, 'Paint', INK, seg=18, rot=(90, 0, 0))
        m.box((s * 0.5, -0.5, 0.2), (0.12, 0.12, 0.4), 'Steel', YELLOW, 0.01, 1); m.box((s * 0.5, 0.8, 0.2), (0.12, 0.12, 0.4), 'Steel', YELLOW, 0.01, 1); m.box((s * 0.5, 0.15, 0.05), (0.14, 2.2, 0.1), 'Steel', IRON, 0.01, 1)
    for y in (-0.5, 0.8): m.box((0, y, 0.36), (1.3, 0.14, 0.08), 'Steel', YELLOW, 0.01, 1)
    m.box((0.0, 0.3, 1.71), (0.5, 0.5, 0.02), 'Paint', INK); buttons(m, -0.22, 0.22, -0.0, -0.22, 0.22, 6, 6, 31, place=at((0, 0.3, 1.725), (-90, 0, 0)))
    pipe(m, [(0.2, 0.4, 1.72), (0.3, 0.7, 1.86), (0.75, 0.9, 1.3), (0.9, 1.0, 0.1)], 0.02, ORANGE, 'Rubber'); m.text('07', (-0.62, -0.1, 1.5), 0.3, 'Paint', RED, 0.004, rot=(52, 0, -90))
    return m


def Bench():
    m = Model('Bench')
    m.box((0, 0, 0.86), (1.8, 0.78, 0.06), 'Steel', '#7b8084', 0.01, 1)
    for x in (-0.82, 0.82):
        for y in (-0.3, 0.3): m.box((x, y, 0.42), (0.06, 0.06, 0.84), 'Paint', OLIVE, 0.008, 1)
    m.box((0.45, 0.02, 0.58), (0.7, 0.66, 0.48), 'Panel', OLIVE, 0.012, 1)
    for i in range(3): m.box((0.45, -0.325, 0.42 + i * 0.16), (0.62, 0.02, 0.13), 'Paint', shade(OLIVE, 1.2), 0.006, 1); m.box((0.45, -0.345, 0.45 + i * 0.16), (0.18, 0.02, 0.018), 'Steel', STEEL, 0.004, 1)
    m.box((-0.45, 0, 0.22), (0.8, 0.6, 0.04), 'Steel', IRON); crate(m, (-0.5, 0.05, 0.24), (0.42, 0.36, 0.26), RUST)
    m.box((-0.5, 0.05, 0.96), (0.42, 0.24, 0.14), 'Paint', RED, 0.02, 2); pipe(m, [(-0.62, 0.05, 1.03), (-0.62, 0.05, 1.09), (-0.38, 0.05, 1.09), (-0.38, 0.05, 1.03)], 0.01, INK)
    m.box((0.2, -0.1, 0.92), (0.24, 0.18, 0.05), 'Paint', INK, 0.01, 1); buttons(m, -0.1, 0.1, 0, -0.07, 0.07, 4, 3, 5, place=at((0.2, -0.1, 0.95), (-90, 0, 0)))
    pipe(m, [(0.55, 0.2, 0.9), (0.62, -0.05, 0.9), (0.72, -0.2, 0.9)], 0.014, STEEL); m.cyl((0.75, 0.22, 0.98), 0.05, 0.18, 'Paint', YELLOW, seg=14)
    return m


def Bin():
    m = Model('Bin')
    m.lathe([(0.52, 0.12), (0.62, 0.98)], 'Panel', '#4a5a48', seg=4, rot=(0, 0, 45), smooth=1); m.box((0, 0, 1.03), (0.98, 0.98, 0.08), 'Paint', INK, 0.02, 2); m.box((0, -0.05, 1.1), (0.86, 0.8, 0.08), 'Panel', '#5d6e58', 0.03, 2, rot=(-5, 0, 0))
    for x in (-0.3, 0.3):
        for y in (-0.3, 0.3): m.cyl((x, y, 0.07), 0.07, 0.05, 'Rubber', INK, seg=12, rot=(0, 90, 0))
    m.box((0, -0.41, 0.6), (0.4, 0.02, 0.24), 'Paint', BONE, rot=(-7, 0, 0)); m.text('WASTE', (0, -0.425, 0.6), 0.09, 'Paint', INK, 0.002, rot=(83, 0, 0))
    return m


def Compactor():
    m = Model('Compactor')
    for x in (-0.85, 0.85): m.box((x, 0, 1.05), (0.2, 1.5, 2.1), 'Panel', '#8a6a2a', 0.02, 1)
    m.box((0, 0.6, 1.05), (1.6, 0.3, 2.0), 'Panel', IRON, 0.01, 1); m.box((0, 0, 0.16), (1.6, 1.5, 0.32), 'Steel', IRON, 0.02, 1); m.box((0, 0, 1.95), (1.6, 1.5, 0.3), 'Panel', '#8a6a2a', 0.02, 1)
    m.box((0, -0.08, 1.36), (1.46, 1.2, 0.2), 'Steel', STEEL, 0.02, 1)
    for x in (-0.4, 0.4): m.cyl((x, -0.1, 1.62), 0.09, 0.4, 'Steel', '#c8ccd0', seg=16)
    r = random.Random(4)
    for i in range(16): m.box((r.uniform(-0.6, 0.6), r.uniform(-0.5, 0.3), 0.36 + r.random() * 0.2), (0.14 + r.random() * 0.22, 0.12 + r.random() * 0.2, 0.08 + r.random() * 0.2), 'Paint', r.choice((RUST, PUTTY, TEAL, '#8a8a80', IRON, BONE)), 0.01, 1, rot=(r.random() * 90, r.random() * 60, r.random() * 180))
    stripes(m, -0.8, 0.8, -0.753, 1.95, 0.16); stripes(m, -0.8, 0.8, -0.753, 0.2, 0.12)
    m.box((0.85, -0.77, 1.3), (0.16, 0.05, 0.3), 'Paint', CREAM, 0.01, 1); lamp(m, (0.85, -0.8, 1.38), 0.025, '#ff4030'); lamp(m, (0.85, -0.8, 1.26), 0.025, GREEN)
    return m


# ---------------------------------------------------------------- living quarters, plants, sickbay

def Bunk():
    m = Model('Bunk')
    m.box((0, 0.44, 1.0), (2.1, 0.12, 2.0), 'Panel', CREAM, 0.015, 1)
    for x in (-1.0, 1.0): m.box((x, 0, 1.0), (0.1, 0.96, 2.0), 'Panel', CREAM, 0.02, 1)
    for i, z in enumerate((0.36, 1.32)):
        m.box((0, 0, z), (1.92, 0.94, 0.12), 'Paint', PUTTY, 0.02, 1); m.box((0, 0, z + 0.12), (1.86, 0.82, 0.14), 'Fabric', '#b9b19c', 0.05, 3)
        m.box((-0.25 if i else 0.2, -0.02, z + 0.205), (1.3, 0.86, 0.07), 'Fabric', (TEAL, '#7a3a24')[i], 0.03, 3, rot=(0, 2, 3)); m.box((0.72 if i else -0.7, 0, z + 0.23), (0.34, 0.56, 0.11), 'Fabric', BONE, 0.05, 3, rot=(0, 0, 6))
        m.box((0, -0.46, z + 0.1), (1.9, 0.03, 0.12), 'Steel', STEEL, 0.01, 1); m.box((0.0, 0.36, z + 0.62), (0.5, 0.05, 0.05), 'Glow', WHITE, 0.01, 1, alpha=1)
    for z in (0.75, 1.0, 1.25): m.box((0.8, -0.47, z), (0.26, 0.03, 0.03), 'Steel', STEEL, 0.006, 1)
    m.box((-0.4, 0.375, 1.78), (0.26, 0.01, 0.2), 'Paint', '#4a6b8a', rot=(0, 3, 0)); m.box((-0.05, 0.375, 1.75), (0.16, 0.01, 0.22), 'Paint', '#c9b27a', rot=(0, -5, 0))
    return m


def Table():
    m = Model('Table')
    m.cyl((0, 0, 0.03), 0.3, 0.06, 'Steel', IRON, seg=20); m.cyl((0, 0, 0.36), 0.06, 0.66, 'Steel', STEEL, seg=14); m.cyl((0, 0, 0.72), 0.6, 0.05, 'Paint', CREAM, seg=36, bevel=0.012)
    m.lathe([(0.035, 0), (0.042, 0.09), (0.036, 0.088), (0.03, 0.01)], 'Paint', RED, (0.2, -0.12, 0.745), seg=16); m.box((-0.18, 0.1, 0.752), (0.3, 0.2, 0.014), 'Paint', PUTTY, 0.004, 1, rot=(0, 0, 25)); m.box((-0.2, 0.1, 0.77), (0.1, 0.07, 0.025), 'Paint', '#b5762a', 0.006, 1, rot=(0, 0, 40))
    for i in range(5): m.box((0.1 + i * 0.012, 0.24 - i * 0.02, 0.747 + i * 0.002), (0.063, 0.09, 0.0015), 'Paint', BONE, rot=(0, 0, 15 + i * 24))
    return m


def Cabinet():
    m = Model('Cabinet')
    m.box((0, 0.02, 0.96), (1.4, 0.6, 1.88), 'Panel', '#7d8a86', 0.015, 1)
    for x in (-0.46, 0, 0.46):
        m.box((x, -0.29, 0.98), (0.43, 0.03, 1.76), 'Panel', '#8d9a95', 0.01, 1); vents(m, x, -0.31, 1.62, 0.26, 0.14, 4); m.box((x + 0.15, -0.32, 1.0), (0.025, 0.03, 0.16), 'Steel', STEEL, 0.006, 1); m.box((x, -0.308, 1.4), (0.18, 0.006, 0.06), 'Paint', BONE)
    m.box((0.46, -0.312, 0.7), (0.2, 0.004, 0.26), 'Paint', '#b84a30', rot=(0, 4, 0))
    return m


def Planter():
    """A hydroponic bed: tomatoes of a sort, under a violet lamp."""
    m = Model('Planter')
    m.box((0, 0, 0.3), (2.96, 0.92, 0.6), 'Panel', BONE, 0.025, 2); m.box((0, 0, 0.6), (2.84, 0.8, 0.04), 'Rubber', '#241a12'); m.box((0, 0, 0.61), (3.0, 0.98, 0.05), 'Paint', TEAL, 0.015, 1) if False else None
    for y in (-0.47, 0.47): m.box((0, y, 0.6), (3.0, 0.05, 0.08), 'Paint', TEAL, 0.012, 1)
    for x in (-1.48, 1.48): m.box((x, 0, 0.6), (0.05, 0.92, 0.08), 'Paint', TEAL, 0.012, 1); m.box((x, 0.0, 1.24), (0.05, 0.1, 1.3), 'Steel', IRON, 0.008, 1)
    m.box((0, 0, 1.86), (3.0, 0.3, 0.07), 'Paint', BONE, 0.015, 1); m.box((0, 0, 1.815), (2.8, 0.16, 0.03), 'Glow', '#d9a0ff', alpha=0)
    pipe(m, [(-1.3, -0.28, 0.66), (1.3, -0.28, 0.66)], 0.018, INK, 'Rubber')
    r = random.Random(12)
    leaf = [(0, 0), (0.05, 0.06), (0.055, 0.13), (0.025, 0.2), (0, 0.24), (-0.025, 0.2), (-0.055, 0.13), (-0.05, 0.06)]
    for i in range(9):
        x, y = -1.25 + i * 0.31 + r.uniform(-0.04, 0.04), r.uniform(-0.14, 0.16); top = r.uniform(0.5, 0.95)
        pts = [(x, y, 0.6), (x + r.uniform(-0.05, 0.05), y + r.uniform(-0.05, 0.05), 0.6 + top * 0.5), (x + r.uniform(-0.1, 0.1), y + r.uniform(-0.1, 0.1), 0.6 + top)]
        m.tube(pts, 0.009, 'Leaf', '#4a6b2a', seg=5, smooth_path=3)
        for j in range(13):
            t = 0.2 + 0.8 * j / 12; h = 0.6 + top * t; a = j * 137.5; s = 1.25 - 0.6 * t
            green = shade('#5c8a34', r.uniform(0.6, 1.25))
            m.slab(leaf, 0.004, 'Leaf', green, at((x + (pts[2][0] - x) * t, y + (pts[2][1] - y) * t, h), (r.uniform(-15, 35), 0, a), s), smooth=80)
        for j in range(r.randint(0, 3)): a = r.random() * 6.3; m.ball((x + math.cos(a) * 0.08, y + math.sin(a) * 0.08, 0.62 + top * r.uniform(0.35, 0.8)), 0.028, 'Shell', r.choice((RED, '#d0501c', '#7a9a30')), seg=10)
    m.box((-1.0, -0.475, 0.32), (0.4, 0.02, 0.16), 'Paint', CREAM, 0.004, 1); lamp(m, (-1.1, -0.49, 0.32), 0.016, GREEN); lamp(m, (-1.0, -0.49, 0.32), 0.016, AMBER); dial(m, (-0.88, -0.487, 0.32), 0.04)
    return m


def Scrubber():
    m = Model('Scrubber')
    m.box((0, 0.06, 1.0), (2.4, 1.04, 2.0), 'Panel', '#9aa39a', 0.025, 1); m.box((0, 0.04, 2.05), (2.2, 0.9, 0.1), 'Steel', IRON, 0.02, 1)
    for x in (-0.6, 0.6):
        m.cyl((x, -0.46, 1.15), 0.48, 0.1, 'Steel', IRON, seg=32, rot=(90, 0, 0)); m.cyl((x, -0.512, 1.15), 0.42, 0.01, 'Paint', INK, seg=32, rot=(90, 0, 0))
        for i in range(5): m.box((x, -0.505, 1.15), (0.1, 0.02, 0.78), 'Steel', '#5d6468', 0.004, 1, rot=(0, i * 36, 18))
        for r in (0.14, 0.28, 0.4): m.ring((x, -0.53, 1.15), r, 0.007, 'Steel', STEEL, seg=28, sides=5, rot=(90, 0, 0))
        m.cyl((x, -0.53, 1.15), 0.06, 0.05, 'Paint', ORANGE, seg=16, rot=(90, 0, 0))
    m.box((0, -0.47, 0.34), (2.2, 0.04, 0.4), 'Paint', CREAM, 0.01, 1); buttons(m, -0.95, -0.1, -0.49, 0.22, 0.46, 9, 3, 41); screen(m, (0.45, -0.5, 0.34), 0.4, 0.2, GREEN, 4, seed=8)
    for x in (-0.9, 0.9): pipe(m, [(x, 0.3, 2.0), (x, 0.3, 2.75)], 0.1, '#8a9a96', 'Panel', seg=16)
    m.text('CO2 SCRUBBER', (0, -0.466, 1.82), 0.13, 'Paint', INK, 0.003)
    return m


def Bed():
    m = Model('Bed')
    m.box((0, 0.05, 0.3), (0.5, 1.2, 0.6), 'Panel', BONE, 0.03, 2); m.box((0, 0, 0.62), (0.92, 2.04, 0.08), 'Steel', STEEL, 0.015, 1); m.box((0, 0, 0.71), (0.86, 1.96, 0.12), 'Quilt', '#8fa8a4', 0.045, 3)
    m.box((0, 0.74, 0.81), (0.5, 0.34, 0.1), 'Fabric', BONE, 0.045, 3)
    for s in (-1, 1): pipe(m, [(s * 0.47, -0.55, 0.62), (s * 0.47, -0.55, 0.9), (s * 0.47, 0.35, 0.9), (s * 0.47, 0.35, 0.62)], 0.014, STEEL)
    m.box((0, 1.0, 0.86), (0.7, 0.06, 0.3), 'Paint', CREAM, 0.012, 1)
    return m


def Scanner():
    """A body scanner: a glass drum on a turntable."""
    m = Model('Scanner')
    m.cyl((0, 0, 0.1), 0.85, 0.2, 'Panel', BONE, seg=36, bevel=0.03); m.cyl((0, 0, 0.21), 0.62, 0.02, 'Glow', '#9fe8ff', seg=32, alpha=0); m.cyl((0, 0, 0.222), 0.55, 0.02, 'Steel', IRON, seg=32)
    m.lathe([(0.82, 1.95), (0.85, 2.0), (0.85, 2.24), (0.7, 2.3), (0, 2.3)], 'Panel', BONE, seg=36)
    m.lathe([(0.7, 0.2), (0.7, 1.96)], 'Shell', '#2b4a4c', seg=36, caps=False) if False else None
    for a in (35, 90, 145, 215, 270, 325): q = math.radians(a); m.box((math.cos(q) * 0.76, math.sin(q) * 0.76, 1.08), (0.1, 0.12, 1.8), 'Paint', CREAM, 0.02, 2, rot=(0, 0, a))
    m.ring((0, 0, 1.25), 0.7, 0.04, 'Steel', STEEL, seg=36); m.ring((0, 0, 1.25), 0.655, 0.014, 'Glow', '#9fe8ff', seg=36, sides=6, alpha=0)
    m.box((0.0, 0.78, 1.3), (0.5, 0.12, 0.7), 'Paint', PUTTY, 0.02, 2)
    return m


def suit(m, x, col, turned=0):
    """An empty space suit on its hook."""
    old = m.place; m.place = old @ at((x, 0.02, 0), (0, 0, turned))
    m.blob([((0, 0, 1.28), (0.22, 0.15, 0.26)), ((0, 0, 1.0), (0.19, 0.14, 0.2)), ((-0.2, 0, 1.42), (-0.33, -0.02, 0.98), 0.08, 0.06), ((0.2, 0, 1.42), (0.33, -0.02, 0.98), 0.08, 0.06), ((-0.33, -0.02, 0.98), (-0.32, -0.05, 0.72), 0.062, 0.05), ((0.33, -0.02, 0.98), (0.32, -0.05, 0.72), 0.062, 0.05), ((-0.1, 0, 0.92), (-0.12, 0, 0.3), 0.1, 0.075), ((0.1, 0, 0.92), (0.12, 0, 0.3), 0.1, 0.075)], 'Fabric', col, 0.03, 4, 1600)
    for s in (-1, 1): m.box((s * 0.12, -0.05, 0.2), (0.15, 0.3, 0.16), 'Rubber', IRON, 0.04, 3); m.ball((s * 0.315, -0.055, 0.66), (0.05, 0.045, 0.08), 'Rubber', IRON, seg=10); m.ring((s * 0.33, -0.02, 0.98), 0.066, 0.012, 'Paint', ORANGE, seg=16, sides=6)
    m.box((0, -0.15, 1.3), (0.22, 0.07, 0.18), 'Paint', PUTTY, 0.02, 2); lamp(m, (-0.05, -0.19, 1.33), 0.012, GREEN); m.box((0.04, -0.19, 1.28), (0.08, 0.01, 0.05), 'Paint', RED)
    m.ring((0, 0, 1.53), 0.12, 0.022, 'Steel', STEEL, seg=22); m.ball((0, 0, 1.68), (0.155, 0.165, 0.17), 'Paint', BONE, seg=20); m.ball((0, -0.045, 1.68), (0.13, 0.135, 0.12), 'Shell', '#2a1c08', seg=20)
    m.place = old


def SuitRack():
    m = Model('SuitRack')
    m.box((0, 0.34, 1.05), (2.2, 0.1, 2.1), 'Panel', PUTTY, 0.012, 1); m.box((0, 0.06, 2.05), (2.2, 0.66, 0.08), 'Steel', IRON, 0.012, 1)
    for x in (-1.07, 1.07): m.box((x, 0.06, 1.05), (0.06, 0.62, 2.1), 'Panel', PUTTY, 0.012, 1)
    pipe(m, [(-1.05, 0.05, 1.93), (1.05, 0.05, 1.93)], 0.018, STEEL)
    suit(m, -0.68, '#c9c2ae', 4); suit(m, 0.02, '#b8622a', -5); suit(m, 0.7, '#c9c2ae', 2)
    for x in (-0.68, 0.02, 0.7): m.box((x, 0.03, 1.87), (0.03, 0.03, 0.12), 'Steel', STEEL)
    m.box((0, 0.0, 0.03), (2.1, 0.6, 0.06), 'Rubber', INK)
    return m


def Locker():
    """An emergency locker, open, with a cross on it. What's inside is Kit()."""
    m = Model('Locker')
    m.box((0, 0.2, 1.1), (0.9, 0.05, 1.6), 'Paint', RED, 0.01, 1)
    for x in (-0.43, 0.43): m.box((x, 0.02, 1.1), (0.05, 0.4, 1.6), 'Paint', RED, 0.012, 1)
    for z in (0.32, 1.02, 1.88): m.box((0, 0.02, z), (0.9, 0.4, 0.05), 'Paint', RED, 0.012, 1)
    m.box((0, -0.2, 0.67), (0.86, 0.04, 0.66), 'Paint', shade(RED, 1.15), 0.012, 1); m.box((0, -0.224, 0.67), (0.36, 0.008, 0.12), 'Paint', BONE); m.box((0, -0.224, 0.67), (0.12, 0.009, 0.36), 'Paint', BONE)
    m.box((0, -0.12, 1.83), (0.7, 0.12, 0.03), 'Glow', GREEN, alpha=0); m.box((0, 0.02, 0.15), (0.7, 0.3, 0.3), 'Steel', IRON, 0.01, 1)
    m.text('EMERGENCY', (0, -0.19, 1.885), 0.0, 'Paint', BONE, 0.0) if False else None
    return m


FIXTURES = [Reactor, Console, Tank, Container, Crates, Crate, Barrel, Planter, Pod, Bench, Bunk, Table, Cabinet, Scrubber, Compactor, Bin, Bed, Scanner, SuitRack, Helm, Chair, Chart, Locker]


# ---------------------------------------------------------------- what moves

def leaf(name, wide):
    """Half a door, as it stands when shut: from x = 0 (where the halves meet) to x = wide. Both faces look the same."""
    m = Model(name)
    h = DOORTALL
    m.box((wide / 2, 0, h / 2), (wide, 0.09, h), 'Panel', '#8f8a78', 0.008, 1)
    for s in (0, 180):
        old = m.place
        if s: m.place = old @ at((wide, 0, 0), (0, 0, 180))
        inner = 0.0 if not s else wide  # the edge that meets the other half, seen from this side
        m.box((wide / 2, -0.055, h * 0.72), (wide - 0.16, 0.03, h * 0.38), 'Panel', '#a59f8a', 0.012, 1); m.box((wide / 2, -0.055, h * 0.27), (wide - 0.16, 0.03, h * 0.36), 'Panel', '#a59f8a', 0.012, 1)
        x0, x1 = (0.0, 0.1) if not s else (wide - 0.1, wide)
        q = m.place; m.place = q @ at(((x0 + x1) / 2, -0.047, h / 2), (0, 90, 0)); stripes(m, -h / 2 + 0.02, h / 2 - 0.02, 0, 0, 0.09, 16); m.place = q
        bolts(m, [(x, -0.075, z) for x in (0.13, wide - 0.13) for z in (0.16, 0.92, 1.24, 1.94)], 0.012)
        m.box((wide * 0.62 if not s else wide * 0.38, -0.08, h * 0.48), (0.2, 0.05, 0.05), 'Steel', IRON, 0.012, 1)
        m.place = old
    return m


def Leaf(): return leaf('Leaf', 0.8)
def LeafWide(): return leaf('LeafWide', 1.0)


def Flap():
    """A vent's shutter, standing on the origin. It slides up."""
    m = Model('Flap')
    m.box((0, 0, 0.525), (1.0, 0.05, 1.05), 'Panel', '#77736a', 0.006, 1)
    for s in (0, 180):
        old = m.place; m.place = old @ turn(z=s)
        for i in range(8): m.box((0, -0.035, 0.12 + i * 0.115), (0.9, 0.03, 0.07), 'Steel', '#7f8588', 0.006, 1, rot=(28, 0, 0))
        stripes(m, -0.48, 0.48, -0.03, 0.03, 0.05); m.place = old
    return m


def Outer():
    """Half of an airlock's outer door, from x = 0 to 1.2."""
    m = Model('Outer')
    w, h = PLAN['airlock']
    m.box((w / 2, 0, h / 2), (w, 0.12, h), 'Panel', '#8a4a2a', 0.01, 1)
    for z in (0.3, 0.86, 1.43, 1.99): m.box((w / 2 + 0.02, -0.08, z), (w - 0.14, 0.07, 0.2), 'Panel', '#a05a34', 0.025, 2)
    m.box((w - 0.09, -0.075, h / 2), (0.1, 0.06, h - 0.08), 'Steel', IRON, 0.015, 1)
    q = m.place; m.place = q @ at((0.05, -0.064, h / 2), (0, 90, 0)); stripes(m, -h / 2 + 0.02, h / 2 - 0.02, 0, 0, 0.09, 16); m.place = q
    return m


def Hatch():
    """The door of a control room: heavy, with a wheel to crank. Its hinge is at the origin, on the left as you come up to it; it opens away from you."""
    m = Model('Hatch')
    w, h = PLAN['hatch'][0] * 2, PLAN['hatch'][1]
    m.box((w / 2, 0, h / 2), (w - 0.02, 0.1, h - 0.02), 'Panel', '#5f6c6a', 0.03, 2)
    m.box((w / 2, -0.06, h / 2), (w - 0.18, 0.04, h - 0.2), 'Panel', '#74827f', 0.03, 2); m.box((w / 2, 0.06, h / 2), (w - 0.18, 0.04, h - 0.2), 'Panel', '#74827f', 0.03, 2)
    for z in (0.3, h - 0.3): m.cyl((0.0, -0.06, z), 0.035, 0.24, 'Steel', IRON, seg=12); m.box((0.12, -0.085, z), (0.24, 0.03, 0.1), 'Steel', IRON, 0.01, 1)
    for z in (0.5, 1.0, 1.5): m.box((w - 0.05, -0.08, z), (0.12, 0.04, 0.07), 'Steel', STEEL, 0.01, 1)
    m.box((w / 2, -0.085, 1.58), (0.62, 0.012, 0.17), 'Paint', YELLOW, 0.004, 1); m.text('CONTROL', (w / 2, -0.093, 1.58), 0.115, 'Paint', INK, 0.002)
    m.cyl((w / 2, -0.1, 1.04), 0.09, 0.06, 'Steel', IRON, seg=18, rot=(90, 0, 0)); bolts(m, [(w / 2 + math.cos(a) * 0.28, -0.085, 1.04 + math.sin(a) * 0.28) for a in (i * math.pi / 4 for i in range(8))], 0.014)
    m.part = 'Wheel'  # turns about y through (0.55, 1.04)
    c = (w / 2, -0.17, 1.04)
    m.ring(c, 0.2, 0.02, 'Paint', RED, seg=30, rot=(90, 0, 0)); m.cyl((w / 2, -0.15, 1.04), 0.035, 0.09, 'Steel', STEEL, seg=14, rot=(90, 0, 0))
    for i in range(4): a = math.radians(45 + i * 90); m.tube([(c[0], c[1], c[2]), (c[0] + math.cos(a) * 0.2, c[1], c[2] + math.sin(a) * 0.2)], 0.012, 'Paint', RED, seg=8)
    m.part = 'Body'
    return m


def Kit():
    """What is in an emergency locker: suit patches and air. It stands on the shelf at the origin."""
    m = Model('Kit')
    m.box((0, 0, 0.17), (0.42, 0.24, 0.32), 'Paint', BONE, 0.035, 3); m.box((0, -0.122, 0.17), (0.2, 0.01, 0.06), 'Glow', '#ff4a3a', alpha=0); m.box((0, -0.122, 0.17), (0.06, 0.011, 0.2), 'Glow', '#ff4a3a', alpha=0)
    pipe(m, [(-0.1, 0, 0.32), (-0.1, 0, 0.39), (0.1, 0, 0.39), (0.1, 0, 0.32)], 0.014, INK, 'Rubber')
    for s in (-1, 1): m.box((s * 0.13, -0.122, 0.3), (0.05, 0.02, 0.05), 'Steel', STEEL, 0.005, 1)
    m.cyl((0.29, 0, 0.17), 0.055, 0.32, 'Paint', GREEN if False else '#3f8a4a', seg=14, bevel=0.015); m.cyl((0.29, 0, 0.35), 0.02, 0.05, 'Steel', STEEL, seg=10)
    return m


def Beacon():
    """The decoy: a homing beacon on three legs, a hand high."""
    m = Model('Beacon')
    for i in range(3): a = math.radians(90 + i * 120); m.tube([(math.cos(a) * 0.03, math.sin(a) * 0.03, 0.1), (math.cos(a) * 0.12, math.sin(a) * 0.12, 0.008)], 0.009, 'Steel', STEEL, seg=6); m.cyl((math.cos(a) * 0.12, math.sin(a) * 0.12, 0.006), 0.02, 0.012, 'Rubber', INK, seg=10)
    m.lathe([(0.05, 0.08), (0.062, 0.095), (0.062, 0.17), (0.045, 0.19)], 'Paint', ORANGE, seg=20); m.lathe([(0.04, 0.19), (0.04, 0.215), (0.0, 0.245)], 'Glow', '#ffffff', seg=16, alpha=0, part='Lamp')
    m.cyl((0.045, 0.03, 0.25), 0.004, 0.16, 'Steel', STEEL, seg=6); m.box((0, -0.062, 0.13), (0.05, 0.006, 0.03), 'Paint', INK)
    return m


def tube_glass(m, w, h, bulge, part, mat, col, depth=0.0, cuts=14):
    """The curved face of a picture tube, facing -y, its uv running 0 to 1."""
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv')
    g = [[bm.verts.new(((i / cuts - 0.5) * w, depth - bulge * (1 - (2 * i / cuts - 1) ** 2 * 0.5 - (2 * j / cuts - 1) ** 2 * 0.5), (j / cuts - 0.5) * h)) for i in range(cuts + 1)] for j in range(cuts + 1)]
    for j in range(cuts):
        for i in range(cuts):
            f = bm.faces.new((g[j][i], g[j][i + 1], g[j + 1][i + 1], g[j + 1][i]))
            for l, (a, b) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[lay].uv = (a / cuts, b / cuts)
    m.add(bm, mat, col, None, smooth=80, uv='own', part=part)


def Crt():
    """The operator's monitor, its glass's middle at the origin, looking along -y: a fat old tube in a beige box."""
    m = Model('Crt')
    w, h = 0.44, 0.33  # the picture, 4 : 3
    # The front: a frame round the glass, sloping in.
    def frame(a, b, col, mat='Paint'):
        """a, b: (half width, half height, y) of the outer and the inner edge."""
        P = lambda q: [(-q[0], q[2], -q[1]), (q[0], q[2], -q[1]), (q[0], q[2], q[1]), (-q[0], q[2], q[1])]
        o, i = P(a), P(b)
        for k in range(4): m.quad([o[k], o[(k + 1) % 4], i[(k + 1) % 4], i[k]], mat, col)
    frame((0.31, 0.24, -0.075), (0.255, 0.195, -0.085), CREAM); frame((0.255, 0.195, -0.085), (w / 2 + 0.008, h / 2 + 0.008, -0.012), shade(INK, 1.6)); frame((w / 2 + 0.008, h / 2 + 0.008, -0.012), (w / 2 - 0.004, h / 2 - 0.004, 0.012), '#050505')
    for x in (-0.31, 0.31): m.box((x * 0.975, 0.06, 0.0), (0.018, 0.27, 0.48), 'Paint', CREAM, 0.006, 2)
    for z in (-0.24, 0.24): m.box((0, 0.06, z * 0.97), (0.61, 0.27, 0.018), 'Paint', CREAM, 0.006, 2)
    m.box((0, 0.28, 0.0), (0.52, 0.2, 0.4), 'Paint', PUTTY, 0.03, 3); m.box((0, 0.42, -0.01), (0.3, 0.12, 0.26), 'Paint', PUTTY, 0.03, 3)
    for i in range(9): m.box((0, 0.2 + i * 0.018, 0.201), (0.4, 0.007, 0.006), 'Paint', INK)
    # The strip of knobs below.
    m.box((0, -0.03, -0.285), (0.62, 0.14, 0.085), 'Paint', PUTTY, 0.012, 2); m.box((0, -0.101, -0.285), (0.58, 0.004, 0.06), 'Paint', INK)
    for i, x in enumerate((-0.24, -0.18, -0.12)): m.cyl((x, -0.115, -0.285), 0.017, 0.03, 'Paint', CREAM, seg=18, rot=(90, 0, 0), bevel=0.003); m.box((x + 0.004, -0.132, -0.278), (0.003, 0.002, 0.014), 'Paint', RED, rot=(0, i * 35 - 20, 0))
    m.box((0.05, -0.104, -0.285), (0.16, 0.003, 0.028), 'Steel', STEEL); m.text('KESTREL 2000', (0.05, -0.107, -0.285), 0.018, 'Paint', INK, 0.0006); lamp(m, (0.2, -0.104, -0.285), 0.006, GREEN)
    m.box((0.25, -0.108, -0.285), (0.026, 0.012, 0.018), 'Paint', RED, 0.003, 1)
    m.box((0.17, -0.088, 0.216), (0.075, 0.002, 0.05), 'Paint', '#e8d26a', rot=(0, 0, 0)) ; m.text('NO FOOD', (0.17, -0.0905, 0.224), 0.013, 'Paint', INK, 0.0004); m.text('NEAR UNIT', (0.17, -0.0905, 0.207), 0.012, 'Paint', INK, 0.0004)
    m.box((0, 0.1, -0.36), (0.3, 0.26, 0.07), 'Paint', PUTTY, 0.015, 2)
    tube_glass(m, w, h, 0.022, 'Picture', 'Screen', '#ffffff')
    return m


def Keyboard():
    """A keyboard and a trackball. The ball is a part of its own."""
    m = Model('Keyboard')
    m.slab([(-0.24, -0.09), (0.32, -0.09), (0.32, 0.1), (-0.24, 0.1)], 0.022, 'Paint', CREAM, at((0, 0, 0.008), (5, 0, 0)), 0.006)
    old = m.place; m.place = old @ at((0, 0, 0.032), (5, 0, 0))
    r = random.Random(3)
    for j in range(5):
        for i in range(15):
            if j == 0 and 3 < i < 11: continue
            m.box((-0.222 + i * 0.0245 + (j % 2) * 0.004, -0.068 + j * 0.0305, 0.006), (0.0205, 0.0245, 0.013), 'Paint', ORANGE if (i, j) in ((14, 4), (0, 4)) else PUTTY if i in (0, 13, 14) else BONE, 0.0035, 1)
    m.box((-0.05, -0.068, 0.006), (0.16, 0.0245, 0.013), 'Paint', BONE, 0.0035, 1)
    m.cyl((0.24, 0.0, 0.004), 0.052, 0.014, 'Paint', INK, seg=28); m.box((0.24, -0.072, 0.005), (0.09, 0.022, 0.012), 'Paint', RED, 0.004, 1)
    m.part = 'Ball'; m.ball((0.24, 0.0, 0.012), 0.036, 'Shell', '#7a1c14', seg=24)
    m.part = 'Body'; m.place = old
    return m


MOVING = [Leaf, LeafWide, Flap, Outer, Hatch, Kit, Beacon, Crt, Keyboard]
