"""The ground of Loose Ball: stand and people, masts, the big sign, goals, and small round things. Giants stand sixteen units tall, and so does everybody in the stand.

build() gives every piece as (points, normals, triangles, colours with what it is made of, how shut in, four more numbers).
"""
import numpy as np
KIND = dict(matt=0, steel=1, lamp=2, board=3, crowd=4, net=5, stone=6, ball=7, eye=8, dark=9, mouth=10, sign=11)
WIDE, DEEP = 42., 23.5

class Pile:
    def __init__(self): self.p, self.n, self.f, self.c, self.s, self.m, self.at = [], [], [], [], [], [], 0
    def add(self, P, N, F, colour, kind, shut=None, more=None):
        P, N, F = np.asarray(P, float), np.asarray(N, float), np.asarray(F, int); k = len(P)
        rgb = [int(colour[i:i + 2], 16) for i in (1, 3, 5)] if isinstance(colour, str) else list(colour)
        self.p.append(P); self.n.append(N); self.f.append(F + self.at); self.c.append(np.tile(rgb + [KIND[kind]], (k, 1))); self.s.append(np.ones(k) if shut is None else np.asarray(shut)); self.m.append(np.zeros((k, 4)) if more is None else np.broadcast_to(np.asarray(more, float), (k, 4))); self.at += k; return self
    def done(self): return [np.concatenate(a) for a in (self.p, self.n, self.f, self.c, self.s, self.m)]
    def box(self, mid, size, colour, kind, turn=0., more=None):
        P, N, F = [], [], []; h = np.array(size) / 2
        for ax in range(3):
            for s in (-1, 1):
                u, v = (ax + 1) % 3, (ax + 2) % 3; n = np.zeros(3); n[ax] = s; k = len(P)
                for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)): q = np.zeros(3); q[ax] = s; q[u], q[v] = a, b; P.append(q * h); N.append(n)
                F += [(k, k + 1, k + 2), (k, k + 2, k + 3)] if s < 0 else [(k, k + 2, k + 1), (k, k + 3, k + 2)]
        R = around(turn); return self.add(np.array(P) @ R.T + mid, np.array(N) @ R.T, outward(np.array(P), np.array(N), F), colour, kind, more=more)
    def tube(self, a, b, r, colour, kind, sides=8, rb=None, more=None, caps=True):
        P, N, F = tube(a, b, r, r if rb is None else rb, sides, caps); return self.add(P, N, F, colour, kind, more=more)
def around(t): c, s = np.cos(t), np.sin(t); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
def outward(P, N, F):
    """Unity takes a triangle's corners clockwise, seen from the front."""
    F = np.asarray(F); a, b, c = (P[F[:, i]] for i in range(3)); w = (np.cross(b - a, c - a) * N[F].mean(1)).sum(1) < 0; F = F.copy(); F[w] = F[w][:, ::-1]; return F
def tube(a, b, ra, rb, sides, caps=True):
    a, b = np.array(a, float), np.array(b, float); d = b - a; d /= np.linalg.norm(d); u = np.cross(d, [0, 0, 1] if abs(d[2]) < .9 else [1, 0, 0]); u /= np.linalg.norm(u); v = np.cross(d, u); P, N, F = [], [], []
    for i in range(sides + 1): t = i / sides * 2 * np.pi; o = u * np.cos(t) + v * np.sin(t); P += [a + o * ra, b + o * rb]; N += [o, o]
    for i in range(sides): k = i * 2; F += [(k, k + 1, k + 3), (k, k + 3, k + 2)]
    for q, r, n in ((a, ra, -d), (b, rb, d)) if caps else ():
        k = len(P); P.append(q); N.append(n)
        for i in range(sides + 1): t = i / sides * 2 * np.pi; P.append(q + (u * np.cos(t) + v * np.sin(t)) * r); N.append(n)
        F += [(k, k + 1 + i, k + 2 + i) for i in range(sides)]
    P, N = np.array(P), np.array(N); return P, N, outward(P, N, F)
def globe(across, up):
    P, F = [], []
    for j in range(up + 1):
        for i in range(across + 1): t, a = j / up * np.pi, i / across * 2 * np.pi; P.append((np.sin(t) * np.cos(a), np.cos(t), np.sin(t) * np.sin(a)))
    for j in range(up):
        for i in range(across): k = j * (across + 1) + i; F += ([(k, k + 1, k + across + 2)] if j else []) + ([(k, k + across + 2, k + across + 1)] if j < up - 1 else [])
        if j == 0: F += [(i, i + across + 2, i + across + 1) for i in range(across)]
    P = np.array(P); return P, P.copy(), outward(P, P, F)

SKIN = ['#b98260', '#6d432c', '#a87350', '#c08c6a', '#573422', '#d9a582']
def person(pile, at, turn, dice, side):
    """One of the crowd. More: when they jump, how high, and how much an arm waves."""
    R = around(turn); beat, high = dice.random() * 15, .5 + dice.random(); tall = .92 + dice.random() * .16; skin = SKIN[dice.integers(6)]
    ours = ['#c8921c', '#17171a', '#d9a62a', '#2b2b30'] if side < 0 else ['#d9d5c8', '#54204c', '#8c4a80', '#c9c4b6']; coat = ours[dice.integers(4)] if dice.random() < .72 else ['#31404a', '#4a3a34', '#26323c', '#5b5148'][dice.integers(4)]
    def put(P, N, F, c, wave=0.): P = np.array(P) * tall; pile.add(P @ R.T + at, N @ R.T, F, c, 'crowd', np.clip(.35 + (P[:, 1] - 5) / 9, .25, 1), np.column_stack([np.full(len(P), beat), np.full(len(P), high), wave * np.clip((P[:, 1] - 11) / 5, 0, 1), np.zeros(len(P))]))
    P, N, F = tube((0, 3.0, 0), (0, 11.6, 0), 1.7, 2.0, 10); P[:, 2] *= .66; put(P, N, F, coat); P, N, F = globe(10, 4); put(P * (2.02, .95, 1.3) + (0, 11.6, 0), N, F, coat)
    P, N, F = globe(8, 6); put(P * (1.02, 1.25, 1.1) + (0, 14.1, .05), N, F, skin)
    if dice.random() < .75: up = N[:, 1] > .1; P2, N2, F2 = globe(8, 6); P2 = P2 * (1.1, 1.3, 1.18) + (0, 14.25, -.1); keep = [t for t in F2 if P2[t][:, 1].mean() > 14.35 or P2[t][:, 2].mean() < -.45]; put(P2, N2, np.array(keep), ['#17110e', '#2b1d14', '#7b4a22', '#3a3a3e', ours[0]][dice.integers(5)])
    how = dice.random()
    for s in (-1, 1):
        if how < .24: hand = (s * 2.9, 16.4, .5)            # both up
        elif how < .34 and s > 0: hand = (2.7, 17.0, .4)     # one fist
        else: hand = (s * 2.5, 8.2, 1.0)
        elbow = (s * 2.9, 13.2 if hand[1] > 12 else 9.4, .3); w = 1. if hand[1] > 12 else 0.
        for a, b, r, q in (((s * 1.85, 11.7, 0), elbow, .55, .46), (elbow, hand, .45, .34)): put(*tube(a, b, r, q, 6), coat if r > .5 else skin, w)
    if how < .05: # a scarf held up between two hands
        for k in range(6): x = -2.9 + 5.8 * k / 6; P, N, F = tube((x, 16.4 - .25 * np.sin((k) / 6 * np.pi), .5), (x + 5.8 / 6, 16.4 - .25 * np.sin((k + 1) / 6 * np.pi), .5), .62, .62, 6, True); P[:, 2] = .5 + (P[:, 2] - .5) * .25; put(P, N, F, ours[k % 2], 0.)

ROWS, RISE, STEP = 6, 2.6, 4.9
def build():
    dice = np.random.default_rng(6); o = {}
    stand, crowd, boards = Pile(), Pile(), Pile()
    for mid, turn, wide in (((0, 0, DEEP + 19), np.pi, 232.), ((-(WIDE + 26), 0, 2), np.pi / 2, 122.), ((WIDE + 26, 0, 2), -np.pi / 2, 122.)):
        R = around(turn); mid = np.array(mid, float); put = lambda p: R @ np.array(p, float) + mid
        stand.box(put((0, 2.3, -.6)), (wide, 5.4, 1.2), '#27343a', 'stone', turn); stand.box(put((0, 5.15, -.6)), (wide, .35, 1.7), '#5c6b70', 'steel', turn)
        for r in range(ROWS): stand.box(put((0, r * RISE * .5 - .5, -1.2 - STEP * (r + .5))), (wide, max(.2, r * RISE + 1), STEP), '#2a363c', 'stone', turn)
        stand.box(put((0, 9., -1.2 - STEP * ROWS - 1)), (wide, 30, 1), '#1b262c', 'stone', turn); stand.box(put((0, 24.2, -1.2 - STEP * ROWS - 1)), (wide, .5, 1.6), '#4a585e', 'steel', turn)
        for x in np.arange(-wide / 2 + 6, wide / 2, 24): stand.box(put((x, 6.6, -.6)), (.4, 3, .4), '#6a7a80', 'steel', turn)
        stand.box(put((0, 8., -.6)), (wide, .3, .3), '#6a7a80', 'steel', turn)
        k = int(wide / 5.5)
        for r in range(ROWS):
            for i in range(k):
                x = (i + .5 + (r % 2) * .5 - k / 2) * 5.5 + dice.uniform(-.7, .7)
                if abs(x) > wide / 2 - 2 or dice.random() < .05: continue
                where = put((x, r * RISE, -1.2 - STEP * (r + .45) + dice.uniform(-.5, .5))); person(crowd, where, turn + dice.uniform(-.25, .25), dice, where[0] + dice.uniform(-26, 26))
        # what lights up along the side. More: how far along it is, how high
        w = wide if turn == np.pi else wide - 10; P = [put((x, y, .25)) for x in (-w / 2, w / 2) for y in (.5, 4.3)]; n = R @ np.array([0, 0, 1.]); N = [n] * 4
        boards.add(P, N, outward(np.array(P), np.array(N), [(0, 1, 2), (1, 3, 2)]), '#ffffff', 'board', more=[(0, 0, 0, 0), (0, 1, 0, 0), (w / 16, 0, 0, 0), (w / 16, 1, 0, 0)])
        boards.box(put((0, 2.4, -.02)), (w + .8, 4.6, .4), '#11181c', 'steel', turn)
    o['Stand'], o['Crowd'], o['Boards'] = stand.done(), crowd.done(), boards.done()
    m = Pile(); z = DEEP + 62
    for x in (-104, -62, -21, 21, 62, 104):
        for s in (-1.3, 1.3): m.tube((x + s, -2, z), (x + s * .7, 40, z), .5, '#2c3c44', 'steel', 6)
        for y in range(2, 38, 6): m.tube((x - 1.2, y, z), (x + 1.2, y + 6, z), .2, '#2c3c44', 'steel', 5)
        m.box((x, 39, z - .4), (20, 12.4, .8), '#1d2a31', 'steel')
        for i in range(5):
            for j in range(3): q = np.array((x - 7.6 + i * 3.8, 35.2 + j * 3.8, z - 1)); m.tube(q + (0, 0, .4), q + (0, 0, -.5), 1.5, '#39474e', 'steel', 14, 1.72); P, N, F = tube(q + (0, 0, -.3), q + (0, 0, -.55), 1.45, 1.45, 14); m.add(P, N, F, '#fffaf0', 'lamp')
    o['Masts'] = m.done()
    g = Pile(); W, H = 11., 17.5
    for s in (-1, 1):
        X = s * (WIDE + .6)
        for e in (-1, 1): g.tube((X, 0, e * W), (X, H, e * W), .45, '#eef0ea', 'steel', 12); g.tube((X, H - .4, e * W), (X + s * 3, H - .6, e * W), .22, '#aab4b6', 'steel', 8); g.tube((X + s * 3, H - .6, e * W), (X + s * 7, 0, e * W), .22, '#aab4b6', 'steel', 8)
        g.tube((X, H, -W), (X, H, W), .45, '#eef0ea', 'steel', 12); g.tube((X + s * 7, .2, -W), (X + s * 7, .2, W), .22, '#aab4b6', 'steel', 8)
        def sheet(a, b, c, d, u, v): P = np.array([a, b, c, d], float); n = np.cross(P[1] - P[0], P[2] - P[0]); n /= np.linalg.norm(n); g.add(P, [n] * 4, [(0, 1, 2), (0, 2, 3), (0, 2, 1), (0, 3, 2)], '#e8efef', 'net', more=[(0, 0, 0, 0), (u, 0, 0, 0), (u, v, 0, 0), (0, v, 0, 0)])
        T = X + s * 3; B = X + s * 7
        sheet((T, H - .6, -W), (T, H - .6, W), (B, .2, W), (B, .2, -W), 11, 8.6); sheet((X, H - .3, -W), (X, H - .3, W), (T, H - .6, W), (T, H - .6, -W), 11, 1.5)
        for e in (-1, 1): sheet((X, 0, e * W), (B, 0, e * W), (T, H - .6, e * W), (X, H - .4, e * W), 3.5, 8.5)
    o['Goals'] = g.done()
    # the big sign, round 0, 0: its face looks at us, and is as wide as 128 lamps and as high as 26
    b = Pile(); w, h = 26., 5.28; b.box((0, 0, .75), (w * 2 + 2.2, h * 2 + 2.2, 1.3), '#141d22', 'steel'); 
    for s in (-1, 1): b.box((0, s * (h + .85), 0), (w * 2 + 2.8, .6, 1.4), '#3a4a52', 'steel'); b.box((s * (w + 1.15), 0, 0), (.6, h * 2 + 2.2, 1.4), '#3a4a52', 'steel')
    P = [(x * w, y * h, 0) for x in (-1, 1) for y in (-1, 1)]; N = [(0, 0, -1)] * 4; b.add(P, N, outward(np.array(P, float), np.array(N, float), [(0, 1, 2), (1, 3, 2)]), '#000000', 'sign', more=[(0, 0, 0, 0), (0, 1, 0, 0), (1, 0, 0, 0), (1, 1, 0, 0)]); o['Sign'] = b.done()
    P, N, F = globe(64, 40); o['Ball'] = Pile().add(P, N, F, '#f6f3ea', 'ball').done(); P, N, F = globe(28, 18); o['Eye'] = Pile().add(P, N, F, '#ffffff', 'eye').done(); o['Pupil'] = Pile().add(P, N, F, '#111318', 'dark').done(); o['Mouth'] = Pile().add(P, N, F, '#3a0d14', 'mouth').done()
    P, N, F = globe(6, 4); P = P * (1 + .25 * np.sin(P @ np.array([[7.], [5.], [9.]]))); o['Clod'] = Pile().add(P, N, F, '#3a2616', 'dark').done()
    P, N, F = globe(20, 12); e = np.abs(P) ** .45 * np.sign(P); o['Brow'] = Pile().add(e * (1, .5, .6), N, F, '#111318', 'dark').done()
    return o
