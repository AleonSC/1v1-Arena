"""What spells are made of: ice, the barrier, rubble that floats, a hole in the air. And their signs, Icon_<Spell>.png.

WizardMagic.shader gives most of it its look. It reads the vertex colours as numbers:
  Ward    r: a different number for every tile, g: how far it is from the middle, b: 1 at a tile's edge
  Frozen  r: a different number for every crystal, g: how high up in it
"""
import math
import os
import random
import numpy as np
import bpy
from sculpt import V, euler
import sculpt
from hall import Pile, save, turned

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Resources", "WizardDuel")
RADIUS, BEND, HIGH = 1.45, 62.0, 2.5      # the barrier: WardRadius, WardBend and WardHeight in Spells.cs


def crystal(pile, at, way, r, long_, sides=6, tag=0.0, rng=random):
    """A six-sided one with a skewed point. at: where it is rooted, way: where it grows."""
    way = V(*way) / np.linalg.norm(way)
    a = np.cross(way, V(0, 1, 0) if abs(way[1]) < 0.9 else V(1, 0, 0))
    a /= np.linalg.norm(a)
    b = np.cross(way, a)
    start, tip = rng.uniform(0, 1), (rng.uniform(-0.4, 0.4) * r, rng.uniform(-0.4, 0.4) * r)
    rows = [(0.72, 0.0), (1.0, 0.45), (0.92, 0.70 + rng.uniform(-0.06, 0.06))]
    pts, up = [], []
    for k, t in rows:
        for i in range(sides):
            g = 2 * math.pi * (i + start) / sides
            t2 = t + (rng.uniform(-0.07, 0.07) if t > 0.5 else 0)
            pts.append(V(*at) + way * long_ * t2 + (a * math.cos(g) + b * math.sin(g)) * r * k)
            up.append(t)
    pts.append(V(*at) + way * long_ + a * tip[0] + b * tip[1])
    up.append(1.0)
    faces = [(j * sides + i, j * sides + (i + 1) % sides, (j + 1) * sides + (i + 1) % sides, (j + 1) * sides + i) for j in range(2) for i in range(sides)]
    faces += [(2 * sides + i, 2 * sides + (i + 1) % sides, 3 * sides) for i in range(sides)]
    q = np.array([pts[i] for i in faces[0]])
    if np.cross(q[1] - q[0], q[2] - q[0]) @ (q.mean(0) - V(*at) - way * long_ * 0.2) < 0:
        faces = [f[::-1] for f in faces]
    raw(pile, pts, faces, "Glass", [(tag, u, 0.0) for u in up], 0.9)


def raw(pile, pts, faces, skin, numbers, shine=0.5, uvs=None, smooth=False):
    """Colours that are really numbers. The FBX is written in screen colours, which is what these are given in."""
    pile.add(pts, faces, skin, np.asarray(numbers, float), shine, 1.0, smooth, False)
    if uvs is not None:
        k = len(faces)
        pile.uvs[-k:] = [np.array([uvs[i] for i in f])[::-1] for f in faces]


def frozen(rng):
    """Somebody stands in this, up to the hat."""
    pile = Pile()
    k = 0
    for ring, (n, r0, lean, high, wide) in enumerate(((7, 0.17, 5, 1.72, 0.17), (9, 0.33, 11, 1.25, 0.15), (11, 0.46, 24, 0.78, 0.12), (13, 0.52, 46, 0.48, 0.085))):
        for i in range(n):
            a = 360 * (i + rng.uniform(-0.25, 0.25)) / n + ring * 17
            t = euler(0, a)
            way = t @ euler(lean + rng.uniform(-5, 6)) @ V(rng.uniform(-0.1, 0.1), 1, 0)
            crystal(pile, t @ V(0, -0.05, r0 * rng.uniform(0.8, 1.1)), way, wide * rng.uniform(0.75, 1.2), high * rng.uniform(0.72, 1.12), 6, k * 0.618 % 1, rng)
            k += 1
    for i in range(9):                           # and some that stick out higher up
        t = euler(0, i * 137)
        y = rng.uniform(0.5, 1.35)
        crystal(pile, t @ V(0, y, 0.12), t @ V(rng.uniform(-0.3, 0.3), rng.uniform(0.2, 0.9), 1), rng.uniform(0.05, 0.09), rng.uniform(0.32, 0.5), 6, k * 0.618 % 1, rng)
        k += 1
    pile.build("Frozen")


def lance(rng):
    """The freezing spell in flight, point ahead."""
    pile = Pile()
    crystal(pile, (0, 0, -0.30), (0, 0, 1), 0.066, 0.72, 6, 0.1, rng)
    crystal(pile, (0, 0, -0.18), (0, 0, -1), 0.058, 0.34, 6, 0.3, rng)
    for i in range(5):
        t = euler(0, 0, i * 72)
        crystal(pile, t @ V(0, 0.045, -0.24 + 0.05 * (i % 2)), t @ V(0, 0.42, 1), 0.028, rng.uniform(0.24, 0.34), 5, 0.2 + i * 0.15, rng)
    pile.build("Lance")
    pile = Pile()
    crystal(pile, (0, 0, -0.4), (0, 0, 1), 0.2, 1.0, 5, 0.4, rng)
    pile.build("Shard")


def ward(rng):
    """Six-sided tiles on a piece of a barrel, in front of whoever stands at 0."""
    pile = Pile()
    size = 0.19
    dx, dy = size * math.sqrt(3), size * 1.5
    half = math.radians(BEND) * RADIUS
    def bent(u, y, out=0.0):
        a = u / RADIUS
        r = RADIUS + out - 0.55 * max(0.0, y - 1.75) ** 2          # it leans in at the top
        return V(r * math.sin(a), y, r * math.cos(a))
    for j in range(0, 10):
        for i in range(-6, 7):
            u, y = (i + 0.5 * (j % 2)) * dx, 0.14 + j * dy
            far = math.hypot(u / half, (y - 1.2) / 1.45)
            if far > 1.02 or y > HIGH:
                continue
            tag = rng.random()
            pts, num, uv = [], [], []
            for k, out, edge in ((0.0, 0.012, 0.0), (0.80, 0.012, 0.35), (0.955, 0.0, 1.0)):
                for g in range(6):
                    a = math.radians(60 * g)
                    pts.append(bent(u + math.sin(a) * size * k, y + math.cos(a) * size * k, out))
                    num.append((tag, min(1.0, far), edge))
                    uv.append((u, y))
            faces = [(g, 6 + g, 6 + (g + 1) % 6) for g in range(6)]
            faces += [(6 + g, 12 + g, 12 + (g + 1) % 6, 6 + (g + 1) % 6) for g in range(6)]
            raw(pile, pts, [f[::-1] for f in faces], "Glass", num, 0.9, uv)
    pile.build("Ward")


def rubble(rng):
    import bmesh
    for k in range(3):
        bm = bmesh.new()
        for _ in range(16):
            v = V(rng.gauss(0, 1), rng.gauss(0, 1), rng.gauss(0, 1))
            v = v / np.linalg.norm(v) * V(1.0, 0.62, 0.8) * rng.uniform(0.85, 1.1)
            bm.verts.new(v)
        hull = bmesh.ops.convex_hull(bm, input=bm.verts)
        bmesh.ops.delete(bm, geom=[g for g in set(hull["geom_interior"] + hull["geom_unused"]) if isinstance(g, bmesh.types.BMVert)], context="VERTS")
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.06, segments=1, affect="EDGES", profile=0.7)
        bmesh.ops.triangulate(bm, faces=bm.faces)
        bm.verts.index_update()
        pts = np.array([v.co[:] for v in bm.verts])
        faces = []
        for f in bm.faces:
            i = [v.index for v in f.verts]
            q = pts[i]
            faces.append(i if np.cross(q[1] - q[0], q[2] - q[0]) @ q.mean(0) > 0 else i[::-1])
        bm.free()
        pile = Pile()
        pile.add(pts, faces, "Plaster", (0.45, 0.43, 0.42), 0.5)
        pile.build("Rock_%d" % k)


def hole():
    pile = Pile()
    turned(pile, [(math.cos(b), math.sin(b)) for b in np.linspace(-math.pi / 2, math.pi / 2, 17)], "Glass", (1, 1, 1), 0.5, 32)
    pile.build("Ball")
    pile = Pile()
    n, rows = 64, 6
    pts, uv = [], []
    for j in range(rows + 1):
        for i in range(n + 1):
            a, r = 2 * math.pi * i / n, 0.32 + 0.68 * j / rows
            pts.append((r * math.sin(a), 0.0, r * math.cos(a)))
            uv.append((i / n, j / rows))
    raw(pile, pts, [(j * (n + 1) + i, (j + 1) * (n + 1) + i, (j + 1) * (n + 1) + i + 1, j * (n + 1) + i + 1) for j in range(rows) for i in range(n)], "Glass", np.ones((len(pts), 3)), 0.5, uv)
    pile.build("Disc")


# ---------------------------------------------------------------- signs

def icons():
    n, over = 128, 4
    g = (np.arange(n * over) + 0.5) / (n * over) * 2 - 1
    x, y = np.meshgrid(g, g)
    P = np.stack([x, y], -1)
    inside = lambda d, w=0.012: np.clip(0.5 - d / w, 0, 1)

    def line(a, b, r, r2=None):
        a, b = np.array(a, float), np.array(b, float)
        t = np.clip(((P - a) @ (b - a)) / ((b - a) @ (b - a)), 0, 1)
        return np.linalg.norm(P - a - t[..., None] * (b - a), axis=-1) - (r + ((r if r2 is None else r2) - r) * t)

    def poly(q):
        q = np.array(q, float)
        d, s = np.full(x.shape, 9.0), np.zeros(x.shape, bool)
        for a, b in zip(q, np.roll(q, -1, 0)):
            d = np.minimum(d, line(a, b, 0))
            cross = (a[1] > y) != (b[1] > y)
            s ^= cross & (x < (b[0] - a[0]) * (y - a[1]) / (b[1] - a[1] + 1e-12) + a[0])
        return np.where(s, -d, d)

    def star(cx, cy, r, pinch=0.5):
        u, v = np.abs(x - cx) / r, np.abs(y - cy) / r
        return (u ** pinch + v ** pinch) ** (1 / pinch) * r - r

    polar = lambda cx=0, cy=0: (np.hypot(x - cx, y - cy), np.arctan2(x - cx, y - cy))
    out = {}
    out["Spark"] = np.minimum.reduce([star(-0.08, -0.05, 0.78), star(0.55, 0.52, 0.32), star(-0.62, 0.6, 0.22)])
    # A flame, with another inside it.
    def flame(cx, cy, k):
        u, v = (x - cx) / k, (y - cy) / k
        u = u + 0.16 * np.sin(v * 3.2 + 0.4) * np.clip(v + 0.3, 0, 2)
        wide = np.where(v < 0, np.sqrt(np.clip(0.3 - v * v, 0, 1)) * 1.0, 0.548 * np.clip(1 - v / 1.15, 0, 1) ** 0.85)
        return np.where((v > -0.548) & (v < 1.15), (np.abs(u) - wide) * k * 0.7, 0.3)
    side = np.minimum(flame(-0.4, -0.22, 0.52), flame(0.44, -0.16, 0.5))
    out["Fireball"] = np.maximum(np.minimum(flame(0, -0.30, 0.95), side), -flame(0.02, -0.46, 0.42))
    r, a = polar()
    d = np.full(x.shape, 9.0)
    for k in range(6):
        w = lambda t, s: (t * math.sin(k * math.pi / 3) + s * math.cos(k * math.pi / 3), t * math.cos(k * math.pi / 3) - s * math.sin(k * math.pi / 3))
        d = np.minimum(d, line((0, 0), w(0.84, 0), 0.052))
        for t, s in ((0.36, 0.22), (0.6, 0.18)):
            d = np.minimum(d, np.minimum(line(w(t, 0), w(t + s * 0.8, s), 0.042), line(w(t, 0), w(t + s * 0.8, -s), 0.042)))
    out["Freeze"] = d
    edge = [(-0.66, 0.58), (-0.3, 0.64), (0, 0.8), (0.3, 0.64), (0.66, 0.58), (0.66, 0.05), (0.52, -0.36), (0.26, -0.64), (0, -0.82), (-0.26, -0.64), (-0.52, -0.36), (-0.66, 0.05)]
    shield = poly(edge)
    hexes = np.minimum.reduce([np.abs(poly([(cx + 0.24 * math.sin(t * math.pi / 3), cy + 0.24 * math.cos(t * math.pi / 3)) for t in range(6)])) - 0.03 for cx, cy in ((0, 0.02),)])
    out["Barrier"] = np.minimum(np.maximum(shield, -(shield + 0.11)), hexes)
    out["Lightning"] = poly([(0.18, 0.88), (-0.5, -0.06), (-0.08, -0.06), (-0.3, -0.88), (0.5, 0.16), (0.08, 0.16), (0.44, 0.88)])
    chevron = lambda cy, k: np.minimum(line((-0.36 * k, cy - 0.3 * k), (0, cy), 0.075), line((0.36 * k, cy - 0.3 * k), (0, cy), 0.075))
    oval = np.abs(np.hypot(x / 0.74, (y + 0.62) / 0.24) - 1) * 0.3 - 0.03
    out["Levitation"] = np.minimum.reduce([oval, chevron(0.82, 1.0), chevron(0.44, 1.0), chevron(0.06, 1.0)])
    d = np.full(x.shape, 9.0)
    for k in range(3):
        t = np.linspace(0, 1, 26)
        q = [((0.16 + 0.68 * s) * math.sin(k * 2.094 + 3.3 * s), (0.16 + 0.68 * s) * math.cos(k * 2.094 + 3.3 * s)) for s in t]
        for i in range(25):
            d = np.minimum(d, line(q[i], q[i + 1], 0.10 * (1 - t[i]) + 0.012, 0.10 * (1 - t[i + 1]) + 0.012))
    out["Vortex"] = np.minimum(d, r - 0.13)
    arrow = np.minimum(poly([(0.02, 0.5), (0.86, 0), (0.02, -0.5), (0.26, 0)]), 9)
    out["Blink"] = np.minimum.reduce([arrow] + [line((-0.86 + k * 0.1, h), (-0.16 + k * 0.06, h), 0.05) for k, h in ((1, 0.3), (0, 0.0), (1, -0.3))] )
    for name, d in out.items():
        a = inside(d, 0.02).reshape(n, over, n, over).mean((1, 3))
        save(os.path.join(OUT, "Icon_%s.png" % name), np.concatenate([np.ones((n, n, 3)), a[..., None]], -1))


def build():
    rng = random.Random(3)
    frozen(rng)
    lance(rng)
    ward(rng)
    rubble(rng)
    hole()
    icons()
