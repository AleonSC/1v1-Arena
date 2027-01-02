"""Sumo Ring's workbench: the soft shapes of Post Haste (../PostHaste/sdf.py) on a sumo wrestler's bones, plain shapes for everything
that stands about, and the file both are written to. SumoShapes.cs reads it.

Wrestlers are made facing +z with x to their left, and turned round for Unity when they are written. Everything else is in Unity's
own axes from the start: x to the right, y up, z away from the camera.
"""
import os, struct, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.append(os.path.join(HERE, '..', 'PostHaste'))
import sdf
from sdf import *

OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'SumoRing')
os.makedirs(OUT, exist_ok=True)

# What something is made of: the same numbers as in SumoSolid.shader
SKIN, CLOTH, HAIR, OWN, WHITE, BLACK, CHEEK = 0, 1, 2, 3, 5, 7, 8
WOOD, LACQUER, ROOF, LANTERN, PAPER, ROCK, LEAF, FOLK, STRAW, RICE, FRINGE = 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20

# Three more bones than Post Haste has, in the same order as in SumoFigure.cs: the strings in front, the topknot, the belly
B.clear(); B.update({n: i for i, n in enumerate('hips spine chest neck head armL foreL handL armR foreR handR thighL calfL footL thighR calfR footR strings knot belly'.split())})


class Wrestler(Rig):
    """The joints, the same as Rest in SumoFigure.cs."""
    def __init__(s):
        super().__init__(hip=.60, knee=.33, ankle=.085, spine=.74, chest=.95, neck=1.21, head=1.27, sh=(.36, 1.09), up=.26, fore=.24, hw=.20, sash=(0, .60, .37), beard=(0, 1.66, -.10))
        s.J['strings'], s.J['knot'], s.J['belly'] = s.J.pop('sash'), s.J.pop('beard'), V(0, .80, .17)
    def seg(s, n):
        a = s.J[n]
        if n == 'strings': return a, a + V(0, -.22, 0)
        if n == 'knot': return a, a + V(0, .07, .14)
        if n == 'belly': return a, a + V(0, -.02, .20)
        return super().seg(n)


DTYPE = [('at', '<i2', 3), ('kind', 'u1'), ('face', 'u1'), ('way', 'i1', 3), ('open', 'u1'), ('color', 'u1', 3), ('_', 'u1'), ('bone', 'u1', 4), ('much', 'u1', 4), ('more', '<i2', 2)]

def write(name, at, way, color, kind, face, opened, bone, much, more, tris, scale):
    """scale: how many steps there are to a metre."""
    n = len(at); assert n < 65536, name + ' has too many corners'; assert np.abs(at).max() * scale < 32767, name + ' is too large'
    d = np.zeros(n, dtype=DTYPE)
    d['at'] = np.round(at * scale); d['kind'] = kind; d['face'] = face; d['way'] = np.round(way * 127); d['open'] = np.round(np.clip(opened, 0, 1) * 255)
    d['color'] = color; d['bone'] = bone; d['much'] = much; d['more'] = np.round(more * 1000)
    with open(os.path.join(OUT, name + '.bytes'), 'wb') as f: f.write(struct.pack('<4siif', b'SUMO', n, len(tris), scale) + d.tobytes() + tris.astype('<u2').tobytes())
    print(f'{name}: {n} corners, {len(tris)} triangles')


class Figure(Body):
    def write(s, name):
        cols = [np.concatenate([p[i] for p in s.out]) for i in range(6)]; F = []; o = 0
        for p in s.out: F.append(p[6] + o); o += len(p[0])
        v, n, c, m, bi, bw = cols; F = np.concatenate(F)
        w = np.round(bw * 255).astype(int); w[:, 0] += 255 - w.sum(1); flip = np.array([-1, 1, 1])
        write(name, v * flip, n * flip, c, m[:, 0], m[:, 1], s.open(v, n), bi, w, np.zeros((len(v), 2)), F[:, [0, 2, 1]], 10000)


def rgb(h): return np.array([int(h[i:i + 2], 16) for i in (1, 3, 5)], float)

class Still:
    """Plain shapes with sharp edges. Everything hangs on one bone each (part), which is what makes boats rock."""
    def __init__(s): s.v, s.n, s.c, s.k, s.o, s.b, s.m, s.f, s.count = [], [], [], [], [], [], [], [], 0
    def add(s, v, n, tris, col, kind, part=0, opened=1., more=None):
        v = np.asarray(v, float); n = np.asarray(n, float); n = n / np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None]; k = len(v)
        c = np.repeat([rgb(col)], k, 0) if isinstance(col, str) else np.asarray(col, float)
        s.v.append(v); s.n.append(n); s.c.append(c); s.k.append(np.full(k, kind)); s.o.append(np.broadcast_to(opened, k)); s.b.append(np.full(k, part)); s.m.append(np.zeros((k, 2)) if more is None else np.broadcast_to(np.asarray(more, float), (k, 2)))
        s.f.append(np.asarray(tris, int).reshape(-1, 3) + s.count); s.count += k
        return s
    def quad(s, a, b, c, d, col, kind, **k):
        a, b, c, d = (np.asarray(p, float) for p in (a, b, c, d)); n = np.cross(b - a, d - a)
        return s.add([a, b, c, d], [n] * 4, [0, 1, 2, 0, 2, 3], col, kind, **k)
    def box(s, c, h, col, kind, R=None, taper=1., **k):
        """h: half of each side. taper: how much of it is left at the top."""
        R = np.eye(3) if R is None else np.asarray(R, float); c = np.asarray(c, float)
        p = {(x, y, z): c + R @ (np.array([x * (taper if y > 0 else 1), y, z * (taper if y > 0 else 1)]) * h) for x in (-1, 1) for y in (-1, 1) for z in (-1, 1)}
        for ax in range(3):
            for sg in (-1, 1):
                u, w = [i for i in range(3) if i != ax]; q = []
                for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                    t = [0, 0, 0]; t[ax] = sg; t[u] = a; t[w] = b; q.append(p[tuple(t)])
                n = np.cross(q[1] - q[0], q[3] - q[0]); n = n if n @ (R[:, ax] * sg) > 0 else -n
                s.add(q, [n] * 4, [0, 1, 2, 0, 2, 3], col, kind, **k)
        return s
    def lathe(s, c, prof, col, kind, seg=16, R=None, squash=(1, 1), **k):
        """prof: (radius, height) from the bottom up."""
        R = np.eye(3) if R is None else np.asarray(R, float); c = np.asarray(c, float); prof = np.asarray(prof, float); a = np.linspace(0, 2 * np.pi, seg + 1)
        for (r0, y0), (r1, y1) in zip(prof, prof[1:]):
            nr, ny = y1 - y0, r0 - r1; v, n = [], []
            for r, y in ((r0, y0), (r1, y1)):
                v += [R @ np.array([np.sin(t) * r * squash[0], y, np.cos(t) * r * squash[1]]) + c for t in a]; n += [R @ np.array([np.sin(t) * nr, ny, np.cos(t) * nr]) for t in a]
            i = np.arange(seg); m = seg + 1
            s.add(v, n, np.stack([np.stack([i, i + m, i + m + 1], 1), np.stack([i, i + m + 1, i + 1], 1)], 1).reshape(-1, 3), col, kind, **k)
        return s
    def ball(s, c, r, col, kind, seg=14, rows=8, **k):
        r = np.broadcast_to(np.asarray(r, float), 3); c = np.asarray(c, float); t = np.linspace(0, np.pi, rows + 1); a = np.linspace(0, 2 * np.pi, seg + 1)
        d = np.array([[np.sin(p) * np.sin(q), np.cos(p), np.sin(p) * np.cos(q)] for p in t for q in a]); f = []
        for j in range(rows):
            for i in range(seg): o = j * (seg + 1) + i; f += [[o, o + 1, o + seg + 2], [o, o + seg + 2, o + seg + 1]]
        return s.add(c + d * r, d / r, f, col, kind, **k)
    def tube(s, pts, rad, col, kind, seg=8, **k):
        pts = np.asarray(pts, float); rad = np.broadcast_to(np.asarray(rad, float), len(pts)); v, n, f = [], [], []; up = np.array([0, 1, 0.13])
        for i, p in enumerate(pts):
            t = pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]; t = t / np.linalg.norm(t); x = np.cross(up, t); x /= max(np.linalg.norm(x), 1e-6); y = np.cross(t, x)
            for q in np.linspace(0, 2 * np.pi, seg + 1): d = x * np.cos(q) + y * np.sin(q); v.append(p + d * rad[i]); n.append(d)
        for i in range(len(pts) - 1):
            for j in range(seg): o = i * (seg + 1) + j; f += [[o, o + 1, o + seg + 2], [o, o + seg + 2, o + seg + 1]]
        return s.add(v, n, f, col, kind, **k)
    def write(s, name, scale):
        n = s.count; b = np.zeros((n, 4)); b[:, 0] = np.concatenate(s.b); w = np.zeros((n, 4)); w[:, 0] = 255
        write(name, np.concatenate(s.v), np.concatenate(s.n), np.concatenate(s.c), np.concatenate(s.k), 0, np.concatenate(s.o), b, w, np.concatenate(s.m), np.concatenate(s.f), scale)

def turned(yaw=0, x=0, z=0):
    return rot(0, yaw, 0) @ rot(x, 0, 0) @ rot(0, 0, z)
