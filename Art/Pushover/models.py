"""Everything Pushover is made of but the pictures: the machine, what moves on it, the coin and the statue.

    python3 models.py           writes Assets/Resources/Pushover/Models.bytes
    python3 models.py statue    works the statue out anew as well (half a minute); otherwise it is taken from work/
"""
import os, sys
import numpy as np
from mesh import *

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Pushover')
WORK = os.environ.get('PUSH_WORK', os.path.join(HERE, 'work'))
os.makedirs(WORK, exist_ok=True)

# From Rules.cs: the table, the drop behind either edge, the ram and the gate
WIDE, LONG, GAP = 4.0, 8.5, 2.9
RAM_HALF, RAM_HIGH = 1.9, 0.62
GATE_HIGH, GATE_THICK = 0.8, 0.26
CHUTE_HIGH = 1.7
END = LONG + GAP

RED = paint('#c8141c', 0.80)
DEEP = paint('#4a0a20', 0.65)
PURPLE = paint('#4b1f86', 0.70)
DARK = paint('#1c0d33', 0.55)
YELLOW = paint('#ffb400', 0.70)
RUBBER = paint('#140f18', 0.25)
CANE = paint('#d9a441', 0.45)


def lamp(colour, of, glow=1.0):
    return paint(colour, 0.5, 0.0, glow, of)


def cane(m, a, b, r=0.17, every=1.35):
    """A stick of bamboo, thicker where it has grown on."""
    a, b = np.array(a, float), np.array(b, float)
    far = np.linalg.norm(b - a); n = max(1, round(far / every))
    path, wide = [], []
    for k in range(n):
        for t, w in ((0.0, 1.16), (0.035, 1.13), (0.07, 0.93), (0.5, 0.96), (0.93, 0.93), (0.965, 1.13)):
            path.append(a + (b - a) * (k + t) / n); wide.append(r * w)
    path.append(b); wide.append(r * 1.16)
    m.tube(path, wide, CANE, 14)


def machine():
    m = Mesh()
    for s in (-1, 1):
        # Rails along the table
        m.box((min(s * WIDE, s * 4.42), -0.35, -END), (max(s * WIDE, s * 4.42), 0.66, END), CHROME, 0.10, 3)
        m.box((min(s * 3.995, s * 4.06), 0.14, -LONG - 0.02), (max(s * 3.995, s * 4.06), 0.32, LONG + 0.02), RUBBER, 0.03)
        # The frame of what is painted on the sides: see Panels
        for y, x in ((0.92, 4.44), (5.72, 5.12)):
            cane(m, (s * x, y, -END), (s * x, y, END), 0.16)
        for z in (-END + 0.15, -3.85, 3.85, END - 0.15):
            cane(m, (s * 4.42, 0.7, z), (s * 5.12, 5.95, z), 0.17)
            for y, x in ((0.92, 4.44), (5.72, 5.12)):
                for q in (-0.07, 0.0, 0.07):
                    m.tube([(s * (x - 0.02) + 0.19 * np.cos(t), y + q + 0.19 * np.sin(t) * 0.55, z + 0.19 * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 13)], 0.035, paint('#7a4a1c', 0.3), 6, caps=False)
        # Above that a red beam with a chain of lamps
        m.box((min(s * 4.95, s * 5.75), 5.98, -END - 1.2), (max(s * 4.95, s * 5.75), 6.62, END + 1.2), RED, 0.10, 3)
        m.box((min(s * 4.90, s * 5.0), 6.04, -END - 1.2), (max(s * 4.90, s * 5.0), 6.10, END + 1.2), CHROME, 0.02)
        m.box((min(s * 4.90, s * 5.0), 6.50, -END - 1.2), (max(s * 4.90, s * 5.0), 6.56, END + 1.2), CHROME, 0.02)
        n = 46
        for k in range(n):
            z = -END + (k + 0.5) * 2 * END / n
            m.ball((s * 4.93, 6.30, z), 0.105, lamp('#fff0c0', (k % 4) / 4), 10)
    for e in (-1, 1):
        z = e * LONG
        # The edge that decides it all
        m.box((-WIDE, -0.30, min(z, z - e * 0.10)), (WIDE, 0.0, max(z, z - e * 0.10)), CHROME, 0.045, 3)
        m.panel([(-WIDE, -0.28, z - e * 0.02), (WIDE, -0.28, z - e * 0.02), (WIDE, -1.9, z - e * 0.02), (-WIDE, -1.9, z - e * 0.02)], PURPLE, open_=(0.75, 0.75, 0.1, 0.1), looks=(0, 0, e), cut=(8, 4))
        for k in range(9):
            m.ball(((k - 4) * 0.9, -0.62, z), 0.10, lamp('#ff5a3c' if e < 0 else '#3c9bff', 0.9), 10)
        # The drop: a black mouth with a chrome lip
        m.panel([(-WIDE, -1.62, z), (WIDE, -1.62, z), (WIDE, -1.62, e * END), (-WIDE, -1.62, e * END)], BLACK, looks=(0, 1, 0), open_=0)
        for s in (-1, 1):
            m.panel([(s * WIDE, -0.3, z), (s * WIDE, -0.3, e * END), (s * WIDE, -1.7, e * END), (s * WIDE, -1.7, z)], PURPLE, looks=(-s, 0, 0), open_=(0.6, 0.6, 0.05, 0.05))
    return m


def ends():
    """What stands behind either edge. Whoever sits there looks through it: Push.shader leaves it out for them."""
    m = Mesh()
    for e in (-1, 1):
        z = e * END
        def wall(y0, y1, mat, o0=1.0, o1=1.0, out=0.0):
            m.panel([(-4.45, y0, z - e * out), (4.45, y0, z - e * out), (4.45, y1, z - e * out), (-4.45, y1, z - e * out)], mat, looks=(0, 0, -e), open_=(o0, o0, o1, o1), cut=(6, 2))
        wall(-1.7, -0.02, PURPLE, 0.05, 0.6)
        wall(-0.02, 0.70, BLACK, 0, 0)
        wall(0.70, 1.62, RED, 0.8, 1.0)
        m.box((-4.45, 0.66, z - 0.06), (4.45, 0.78, z + 0.06), CHROME, 0.05, 3)
        m.box((-4.45, 1.56, z - 0.06), (4.45, 1.70, z + 0.06), CHROME, 0.05, 3)
        for k in range(15):
            m.ball(((k - 7) * 0.58, 1.17, z - e * 0.03), 0.13, lamp('#ff4a30' if e < 0 else '#3f9dff', (k % 3) / 3), 12)
        # Up to the sign
        m.panel([(-5.3, 1.6, z + e * 0.10), (5.3, 1.6, z + e * 0.10), (5.3, 6.5, z + e * 0.9), (-5.3, 6.5, z + e * 0.9)], DARK, looks=(0, 0, -e), open_=(0.5, 0.5, 0.8, 0.8))
        for s in (-1, 1):
            m.box((s * 5.05 - 0.42, -1.5, z + e * 0.35 - 0.4), (s * 5.05 + 0.42, 7.4, z + e * 0.35 + 0.4), RED, 0.14, 3)
            m.lathe([(0.0, 0), (0.55, 0), (0.55, 0.14), (0.42, 0.22), (0.2, 0.30), (0.2, 0.36)], CHROME, (s * 5.05, 7.4, z + e * 0.35), n=24)
            m.ball((s * 5.05, 8.02, z + e * 0.35), 0.40, lamp('#ff3a24' if e < 0 else '#3a96ff', 0.95), 20)
        # Lamps round it
        for k in range(26):
            t = k / 25; a = np.pi * t
            m.ball((-4.55 * np.cos(a), 2.15 + 5.65 * np.sin(a) ** 0.45, z + e * (0.18 + 0.12 * np.sin(a) ** 0.45 * 5.65) - e * 0.06), 0.15, lamp('#ffe9a8', (k % 4) / 4), 12)
    return m


def flat():
    """The top of the table."""
    m = Mesh()
    m.panel([(-WIDE, 0, -LONG + 0.05), (WIDE, 0, -LONG + 0.05), (WIDE, 0, LONG - 0.05), (-WIDE, 0, LONG - 0.05)], paint('#ffffff', 0.82), looks=(0, 1, 0), cut=(4, 8))
    return m


def panels():
    """The painted sides, leaning out a little."""
    m = Mesh()
    white = paint('#ffffff', 0.72)
    for s in (-1, 1):
        # Both read from left to right
        a, b = (END, -END) if s > 0 else (-END, END)
        o = 0.55, 0.55, 1.0, 1.0
        m.panel([(s * 4.42, 0.62, a), (s * 4.42, 0.62, b), (s * 5.14, 6.0, b), (s * 5.14, 6.0, a)], white, looks=(-s, 0, 0), open_=o, cut=(12, 4))
    return m


def signs():
    m = Mesh()
    white = paint('#ffffff', 0.6)
    for e in (-1, 1):
        z = e * (END + 0.10)
        q = [(-4.35, 1.95, z + e * 0.02), (4.35, 1.95, z + e * 0.02), (4.35, 7.75, z + e * 0.92), (-4.35, 7.75, z + e * 0.92)]
        uv = ((1, 0), (0, 0), (0, 1), (1, 1)) if e < 0 else ((0, 0), (1, 0), (1, 1), (0, 1))
        m.panel(q, white, uv=uv, looks=(0, 0, -e))
    return m


def ram():
    """Its front is at z = 0, it pushes towards +z. of = 1: the player's colour."""
    m = Mesh()
    own = paint('#ffffff', 0.80, 0.0, 0.0, 1.0)
    m.box((-RAM_HALF, 0.02, -13.0), (RAM_HALF, RAM_HIGH - 0.03, -0.20), own, 0.07, 3, sides='xXyYz')
    m.box((-RAM_HALF, 0.015, -0.34), (RAM_HALF, RAM_HIGH, 0.0), CHROME, 0.06, 3)
    for s in (-1, 1):
        m.box((s * 1.62 - 0.09, RAM_HIGH - 0.06, -13.0), (s * 1.62 + 0.09, RAM_HIGH, -0.34), CHROME, 0.03)
    # Arrows on its back, and bolts along the front
    for k in range(9):
        z = -1.0 - k * 1.25
        for s in (-1, 1):
            q = [(0, RAM_HIGH - 0.026, z + 0.55), (s * 1.15, RAM_HIGH - 0.026, z - 0.15), (s * 1.15, RAM_HIGH - 0.026, z - 0.55), (0, RAM_HIGH - 0.026, z + 0.15)]
            m.panel(q, paint('#ffd23c', 0.7), looks=(0, 1, 0))
    for k in range(6):
        m.lathe([(0.075, 0), (0.075, 0.03), (0.045, 0.055), (0, 0.06)], GOLD, ((k - 2.5) * 0.62, 0.34, -0.005), 'z', 12)
    return m


def gate():
    """From the table up to GATE_HIGH; it comes up out of a slot."""
    m = Mesh()
    t = GATE_THICK / 2
    m.box((-WIDE, -0.3, -t), (WIDE, GATE_HIGH, t), paint('#a9afba', 0.75, 1.0), 0.05, 3, sides='xXyYzZ')
    # Stripes on either side, the player's colour along the top
    for s in (-1, 1):
        for k in range(16):
            x = -WIDE + 0.12 + k * 0.5
            q = [(x, 0.10, s * (t + 0.004)), (x + 0.25, 0.10, s * (t + 0.004)), (x + 0.52, 0.58, s * (t + 0.004)), (x + 0.27, 0.58, s * (t + 0.004))]
            m.panel([(min(p[0], WIDE), p[1], p[2]) for p in q], paint('#ffb700', 0.6), looks=(0, 0, s))
    m.box((-WIDE, GATE_HIGH - 0.15, -t - 0.03), (WIDE, GATE_HIGH + 0.015, t + 0.03), paint('#ffffff', 0.5, 0.0, 0.8, 1.0), 0.05, 2)
    return m


def chute():
    """Where your coins come from: rides on a rail, points to +z. The mouth is at CHUTE_HIGH over the edge, which is z = 0."""
    m = Mesh()
    own = paint('#ffffff', 0.85, 0.0, 0.0, 1.0)
    y = CHUTE_HIGH
    m.box((-0.62, y - 0.36, -1.75), (0.62, y + 0.42, -0.45), own, 0.17, 4)
    m.box((-0.66, y - 0.05, -1.80), (0.66, y + 0.07, -0.40), CHROME, 0.05, 3)
    # The barrel: a flat one, for something flat
    for lo, hi, mat in (((-0.56, y - 0.13, -0.5), (0.56, y - 0.05, 0.05), CHROME), ((-0.56, y + 0.13, -0.5), (0.56, y + 0.21, 0.05), CHROME), ((-0.62, y - 0.13, -0.5), (-0.52, y + 0.21, 0.05), CHROME), ((0.52, y - 0.13, -0.5), (0.62, y + 0.21, 0.05), CHROME)):
        m.box(lo, hi, mat, 0.03)
    m.panel([(-0.52, y - 0.05, -0.42), (0.52, y - 0.05, -0.42), (0.52, y + 0.13, -0.42), (-0.52, y + 0.13, -0.42)], BLACK, looks=(0, 0, 1), open_=0)
    # What is loaded
    for k in range(7):
        m.lathe([(0, 0), (0.33, 0), (0.36, 0.015), (0.36, 0.055), (0.33, 0.07), (0, 0.07)], GOLD, (0.0, y + 0.40 + k * 0.075, -1.10), n=28)
    m.tube([(0.42 * np.cos(t), y + 0.44, -1.10 + 0.42 * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 29)], 0.035, CHROME, 8, caps=False)
    for a in np.linspace(0, 2 * np.pi, 5)[:-1] + np.pi / 4:
        m.tube([(0.42 * np.cos(a), y + 0.40, -1.10 + 0.42 * np.sin(a)), (0.42 * np.cos(a), y + 1.02, -1.10 + 0.42 * np.sin(a))], 0.028, CHROME, 8)
    m.tube([(0.42 * np.cos(t), y + 1.02, -1.10 + 0.42 * np.sin(t)) for t in np.linspace(0, 2 * np.pi, 29)], 0.04, CHROME, 8, caps=False)
    for s in (-1, 1):
        m.ball((s * 0.42, y + 0.20, -0.46), 0.085, lamp('#ffe9a8', 0.0), 12)
    return m


def rail():
    m = Mesh()
    for e in (-1, 1):
        for y in (-0.24, 0.06):
            m.tube([(-4.4, CHUTE_HIGH + y, e * (LONG + 1.35)), (4.4, CHUTE_HIGH + y, e * (LONG + 1.35))], 0.085, CHROME, 14)
        for s in (-1, 1):
            m.box((s * 4.25 - 0.2, 0.6, e * (LONG + 1.35) - 0.25), (s * 4.25 + 0.2, CHUTE_HIGH + 0.3, e * (LONG + 1.35) + 0.25), RED, 0.08, 3)
    return m


def coin():
    """Of radius 1 and half as thick as 1. Its two faces have the two halves of Coin.png."""
    m = Mesh()
    n = 36
    white = paint('#ffffff', 0.8, 1.0)
    ang = np.linspace(0, 2 * np.pi, n + 1); c, s = np.cos(ang), np.sin(ang)
    for up in (1, -1):
        rs = [0.0, 0.5, 0.93, 0.968, 0.99]; ys = [0.94, 0.94, 0.94, 0.90, 0.72]; w = [(0, 1), (0, 1), (0.12, 1), (0.5, 0.86), (0.86, 0.5)]
        at, way, uv = [], [], []
        for r, y, (o, u) in zip(rs, ys, w):
            at.append(np.stack([c * r, np.full(n + 1, y * up), s * r], 1)); way.append(np.stack([c * o, np.full(n + 1, u * up), s * o], 1))
            uv.append(np.stack([(c * r * 0.5 * up + 0.5) * 0.5 + (0 if up > 0 else 0.5), s * r * 0.5 + 0.5], 1))
        way = np.concatenate(way); way /= np.linalg.norm(way, axis=1, keepdims=True)
        m.add(np.concatenate(at), way, grid(5, n + 1), white, np.concatenate(uv))
    # The rim: x < 0 in the texture says so
    at = np.concatenate([np.stack([c * r, np.full(n + 1, y), s * r], 1) for r, y in ((0.99, -0.72), (1.0, -0.5), (1.0, 0.5), (0.99, 0.72))])
    way = np.concatenate([np.stack([c * o, np.full(n + 1, u), s * o], 1) for o, u in ((0.86, -0.5), (1, 0), (1, 0), (0.86, 0.5))])
    m.add(at, way, grid(4, n + 1), white, np.stack([np.full(len(at), -1.0), np.tile(ang / (2 * np.pi), 4)], 1))
    return m


def statue(anew):
    path = os.path.join(WORK, 'statue.npz')
    if anew or not os.path.exists(path):
        import statue as formula
        at, way, open_, kind, tris = formula.make()
        np.savez(path, at=at, way=way, open=open_, kind=kind, tris=tris)
    z = np.load(path)
    kinds = [paint('#ffd860', 0.84, 1.0), paint('#f6eeda', 0.9, 0.0, 0.12), paint('#e00f2c', 0.96, 0.15), paint('#120806', 0.85), paint('#fff6e2', 0.9)]
    col = np.array([k['colour'] for k in kinds])[z['kind']]; look = np.array([k['look'] for k in kinds])[z['kind']]
    m = Mesh()
    m.add(z['at'], z['way'], z['tris'].copy(), uv=None, open_=z['open'], col=col, look=look)
    return m


if __name__ == '__main__':
    all_ = dict(Machine=machine(), Ends=ends(), Flat=flat(), Panels=panels(), Signs=signs(), Ram=ram(), Gate=gate(), Chute=chute(), Rail=rail(), Coin=coin(), Statue=statue('statue' in sys.argv))
    done = {k: v.done() for k, v in all_.items()}
    for k, v in done.items():
        print(f'{k:8} {len(v[0]):6} corners {len(v[5]):6} triangles')
    os.makedirs(OUT, exist_ok=True)
    print(save(os.path.join(OUT, 'Models.bytes'), done) // 1024, 'KB')
