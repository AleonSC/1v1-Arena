"""The hall they fight in: a dark gothic nave with aisles, to the measures in Assets/Scripts/Scenarios/WizardDuel/Spells.cs.

All in Unity's axes: x across, y up, z along. Player 1's end is at -z. Everything still is one mesh, "Hall", with the light
that never changes baked into HallLight.png: moonlight in red, candles in green, how open a spot is in blue, the first two as
sqrt(light / 4). HallAir.png has the same light at chest height all over the floor, for whoever stands in it.
Candles that float are the parts "Float_n"; an empty called "Flame_n" marks every wick.

Needs xatlas in Blender's Python (pip install xatlas) to lay out the light map.
"""
import math
import os
import random
import numpy as np
import bpy
from mathutils import Vector
from sculpt import V, euler, make, crease, length, to_blender, points_of, picture  # noqa: F401
import sculpt

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "Assets", "Resources", "WizardDuel")

WALL_X, WALL_Z, NAVE = 7.2, 11.6, 3.7
PILLARS = [(x, z) for x in (-NAVE, NAVE) for z in (-6, -2, 2, 6)]
BAYS = [(-10.9, -6.0), (-6.0, -2.0), (-2.0, 2.0), (2.0, 6.0), (6.0, 10.9)]
SPRING, CROWN = 5.05, 9.15            # where the arches begin, and the top of the vault
MOON = np.array([-0.80, 0.62, 0.30])  # where it stands. As in SpellLight.cs
MOON = MOON / np.linalg.norm(MOON)
TOP = 4.0

STONE, PALE, DARK = (0.47, 0.45, 0.44), (0.56, 0.54, 0.52), (0.30, 0.29, 0.30)
BRASS, IRON, OAK = (0.72, 0.52, 0.26), (0.20, 0.20, 0.22), (0.30, 0.185, 0.11)
WAX, FLAME = (0.90, 0.84, 0.70), (1.0, 0.62, 0.25)

OWN, NOTHING, CANDLE = -1, -2, -3    # where something takes its light from: see Pile

rng = random.Random(11)


# ---------------------------------------------------------------- collecting

class Pile:
    """Points and faces by skin, until they become one mesh.

    Small things in great numbers would fill the light map with scraps. What is added while `share` is set takes its light from
    a board instead: a flat piece in front of all of it (see `board`), or one spot by a candle ("candle")."""

    def __init__(self):
        self.points, self.faces, self.colors, self.uvs, self.skins, self.sizes, self.smooth, self.shares = [], [], [], [], [], [], [], []
        self.count = 0
        self.share = None
        self.boards = []

    def board(self, corner, across, up):
        """Until `share` is changed, everything is lit as this rectangle is where it lies."""
        self.share = len(self.boards)
        self.boards.append((V(*corner), V(*across), V(*up)))

    def add(self, points, faces, skin, color, shine=0.36, map_=1.0, smooth=False, grain=True, turn=None, at=(0, 0, 0)):
        """map_: how much room it gets on the light map, 1 being plenty."""
        p = np.asarray(points, float).reshape(-1, 3)
        if turn is not None:
            p = p @ turn.T
        p = p + V(*at)
        self.points.append(p)
        self.sizes.append(np.full(len(p), map_))
        self.shares.append(np.full(len(p), NOTHING if skin == "Lamp" else CANDLE if self.share == "candle" else OWN if self.share is None else self.share))
        c = np.empty((len(p), 4))
        c[:, :3] = sculpt.linear(np.broadcast_to(np.asarray(color, float), (len(p), 3)))
        c[:, 3] = shine
        self.colors.append(c)
        a, off = (rng.uniform(0, 6.28), (rng.uniform(0, 9), rng.uniform(0, 9))) if grain and skin in ("Plaster", "Marble", "Rock") else (0.0, (rng.uniform(0, 9), rng.uniform(0, 9)))
        ca, sa = math.cos(a), math.sin(a)
        for f in faces:
            q = p[list(f)]
            n = np.cross(q[1] - q[0], q[2] - q[0])
            if len(f) == 4:
                n = n + np.cross(q[2] - q[0], q[3] - q[0])
            k = int(np.abs(n).argmax())
            uv = q[:, [2, 1]] if k == 0 else q[:, [0, 2]] if k == 1 else q[:, [0, 1]]
            self.uvs.append(np.stack([uv[:, 0] * ca - uv[:, 1] * sa + off[0], uv[:, 0] * sa + uv[:, 1] * ca + off[1]], 1)[::-1])
            self.faces.append(tuple(int(i) + self.count for i in f)[::-1])   # Blender sees Unity in a mirror
            self.skins.append(skin)
            self.smooth.append(smooth)
        self.count += len(p)

    def build(self, name):
        p = np.concatenate(self.points)
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata([tuple(q) for q in to_blender(p)], [], self.faces)
        o = bpy.data.objects.new(name, mesh)
        bpy.context.collection.objects.link(o)
        names = sorted(set(self.skins))
        for n in names:
            mesh.materials.append(sculpt.material(n))
        mesh.polygons.foreach_set("material_index", [names.index(s) for s in self.skins])
        mesh.polygons.foreach_set("use_smooth", self.smooth)
        layer = mesh.color_attributes.new("Col", "FLOAT_COLOR", "POINT")
        layer.data.foreach_set("color", np.concatenate(self.colors).astype(np.float32).ravel())
        uv = mesh.uv_layers.new(name="UVMap")
        uv.data.foreach_set("uv", np.concatenate(self.uvs).astype(np.float32).ravel())
        crease(o, 40)
        return o


def tone(c, much=0.12):
    k, warm = 1 + rng.uniform(-much, much), rng.uniform(-0.014, 0.014)
    return V(c[0] * k + warm, c[1] * k, c[2] * k - warm)


def block(pile, at, half, skin, color, shine=0.5, bevel=0.01, turn=None, map_=1.0, sides="xXyYzZ"):
    """A box with its edges taken off. sides: which faces to make; upper case is the + side."""
    h, b = np.asarray(half, float), min(bevel, min(half) * 0.45)
    pts, index = [], {}
    for sx in (-1, 1):
        for sy in (-1, 1):
            for sz in (-1, 1):
                for k in range(3):
                    q = V(sx * h[0], sy * h[1], sz * h[2]) - V(sx, sy, sz) * b
                    q[k] += (sx, sy, sz)[k] * b
                    index[(sx, sy, sz, k)] = len(pts)
                    pts.append(q)
    faces = []

    def face(ids):
        q = np.array([pts[i] for i in ids])
        n = np.cross(q[1] - q[0], q[2] - q[0])
        faces.append(ids if n @ q.mean(0) > 0 else ids[::-1])
    for k, (lo, hi) in enumerate(("xX", "yY", "zZ")):
        for s, name in ((-1, lo), (1, hi)):
            if name not in sides:
                continue
            u, v = (k + 1) % 3, (k + 2) % 3
            ids = []
            for a, c in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                key = [0, 0, 0]
                key[k], key[u], key[v] = s, a, c
                ids.append(index[(*key, k)])
            face(ids)
    if bevel > 0:
        for k in range(3):                      # the twelve edges
            u, v = (k + 1) % 3, (k + 2) % 3
            for a in (-1, 1):
                for c in (-1, 1):
                    if ("xX", "yY", "zZ")[u][a > 0] not in sides or ("xX", "yY", "zZ")[v][c > 0] not in sides:
                        continue
                    ids = []
                    for s, w in ((-1, u), (1, u), (1, v), (-1, v)):
                        key = [0, 0, 0]
                        key[k], key[u], key[v] = s, a, c
                        ids.append(index[(*key, w)])
                    face(ids)
        if len(sides) == 6:
            for sx in (-1, 1):
                for sy in (-1, 1):
                    for sz in (-1, 1):
                        face([index[(sx, sy, sz, k)] for k in range(3)])
    used = sorted({i for f in faces for i in f})
    new = {i: n for n, i in enumerate(used)}
    pile.add([pts[i] for i in used], [[new[i] for i in f] for f in faces], skin, color, shine, map_, False, True, turn, at)


def turned(pile, profile, skin, color, shine=0.5, sides=24, at=(0, 0, 0), map_=1.0, flat=False, around_=360.0, start=0.0, turn=None):
    """profile: (radius, height) from the bottom up. flat: with as many flat sides as given."""
    full = around_ >= 360
    n = sides if full else sides + 1
    pts, faces = [], []
    for r, y in profile:
        for i in range(n):
            a = math.radians(start + around_ * i / sides)
            pts.append((r * math.sin(a), y, r * math.cos(a)))
    for j in range(len(profile) - 1):
        for i in range(sides):
            k = (i + 1) % n if full else i + 1
            f = [j * n + i, j * n + k, (j + 1) * n + k, (j + 1) * n + i]
            if profile[j][0] < 1e-6:
                f = f[1:] if False else [f[0], f[2], f[3]]
            elif profile[j + 1][0] < 1e-6:
                f = [f[0], f[1], f[2]]
            faces.append(f)
    pile.add(pts, faces, skin, color, shine, map_, not flat, True, turn, at)


def tube(pile, path, radius, skin, color, shine=0.5, sides=8, map_=0.6, closed=False, squash=(1.0, 1.0), up=(0, 1, 0)):
    """A bar along a path. squash: across and along `up`."""
    path = np.asarray(path, float)
    n = len(path)
    pts, faces = [], []
    for i in range(n):
        a, b = path[(i - 1) % n if closed else max(0, i - 1)], path[(i + 1) % n if closed else min(n - 1, i + 1)]
        d = b - a
        d /= max(np.linalg.norm(d), 1e-9)
        u = V(*up) - d * (V(*up) @ d)
        if np.linalg.norm(u) < 1e-3:
            u = V(1, 0, 0) - d * d[0]
        u /= np.linalg.norm(u)
        s = np.cross(u, d)
        for k in range(sides):
            g = 2 * math.pi * (k + 0.5) / sides
            pts.append(path[i] + s * math.cos(g) * radius * squash[0] + u * math.sin(g) * radius * squash[1])
    for i in range(n if closed else n - 1):
        j = (i + 1) % n
        faces += [(i * sides + k, i * sides + (k + 1) % sides, j * sides + (k + 1) % sides, j * sides + k) for k in range(sides)]
    pts = np.array(pts)
    q = pts[list(faces[0])]                      # which way round?
    if np.cross(q[1] - q[0], q[2] - q[0]) @ (q.mean(0) - path[:2].mean(0)) < 0:
        faces = [f[::-1] for f in faces]
    pile.add(pts, faces, skin, color, shine, map_, True)


def pointed(half, rise, n=9):
    """A pointed arch over 2 * half metres: (across, up) from the left foot to the right one."""
    r = (half * half + rise * rise) / (2 * half)
    left = [(-half + r - r * math.cos(a), r * math.sin(a)) for a in np.linspace(0, math.asin(min(1.0, rise / r)) if rise <= r else math.pi / 2, n)]
    return left + [(-x, y) for x, y in left[:-1][::-1]]


# ---------------------------------------------------------------- the building

def floor(pile):
    size = 1.2
    rows = int(math.ceil(WALL_Z * 2 / size))
    for j in range(rows):
        z = -WALL_Z + (j + 0.5) * WALL_Z * 2 / rows
        shift = (j % 2) * 0.5
        for i in range(-1, 13):
            x0, x1 = -WALL_X + (i + shift) * size, -WALL_X + (i + 1 + shift) * size
            x0, x1 = max(x0, -WALL_X), min(x1, WALL_X)
            if x1 - x0 < 0.1:
                continue
            if max(abs(x0), abs(x1)) < 1.75 and abs(z) + 0.6 < 1.75:
                continue
            wide, deep = (x1 - x0) / 2 - 0.007, WALL_Z / rows - 0.007
            top = rng.uniform(-0.004, 0.0)
            block(pile, ((x0 + x1) / 2, top - 0.03, z), (wide, 0.03, deep), "Plaster", tone(STONE if (i + j) % 2 else DARK, 0.13), 0.80 + rng.uniform(-0.1, 0.08), 0.009, euler(rng.uniform(-0.12, 0.12), 0, rng.uniform(-0.12, 0.12)), 1.25, "xXYzZ")
    pile.add([(-WALL_X, -0.03, -WALL_Z), (WALL_X, -0.03, -WALL_Z), (WALL_X, -0.03, WALL_Z), (-WALL_X, -0.03, WALL_Z)], [(3, 2, 1, 0)], "Plain", (0.08, 0.08, 0.085), 0.2, 0.05)
    # The circle in the middle.
    turned(pile, [(2.62, -0.02), (2.62, 0.001), (2.61, 0.004), (0, 0.004)], "Marble", (0.20, 0.20, 0.235), 0.92, 72, map_=1.25)
    pile.board((-2.6, 0.012, 2.6), (5.2, 0, 0), (0, 0, -5.2))
    for r, w in ((2.52, 0.028), (2.14, 0.018), (2.08, 0.008), (0.62, 0.016)):
        turned(pile, [(r + w, 0.0055), (r - w, 0.0055)], "Metal", BRASS, 0.62, 96, map_=0.8)
    for k in range(8):                           # a star in one stroke
        a, b = math.radians(k * 45), math.radians(k * 45 + 135)
        p, q = V(math.sin(a), 0, math.cos(a)) * 2.07, V(math.sin(b), 0, math.cos(b)) * 2.07
        d = q - p
        block(pile, (p + q) / 2 + V(0, 0.0035, 0), (0.011, 0.002, np.linalg.norm(d) / 2), "Metal", BRASS, 0.62, 0.0, euler(0, math.degrees(math.atan2(d[0], d[2]))), 0.6, "Y")
    for k in range(24):                          # signs between the rings
        turn, at = euler(0, k * 15), euler(0, k * 15) @ V(0, 0.0035, 2.33)
        for _ in range(3):
            g, x, z = rng.choice((0, 90, 45, -45, 0)), rng.uniform(-0.06, 0.06), rng.uniform(-0.07, 0.07)
            block(pile, at + turn @ V(x, 0, z), (0.0075, 0.002, rng.uniform(0.04, 0.085)), "Metal", BRASS, 0.62, 0.0, turn @ euler(0, g), 0.5, "Y")
    pile.share = None


def pillar(pile, x, z, half=False):
    k = 0.72 if half else 1.0
    c = tone(PALE, 0.05)
    turned(pile, [(0.60 * k, 0), (0.60 * k, 0.16), (0.565 * k, 0.20), (0.565 * k, 0.30), (0.50 * k, 0.345)], "Plaster", c, 0.66, 8, (x, 0, z), 1.0, True, start=22.5)
    turned(pile, [(0.50 * k, 0.345), (0.535 * k, 0.37), (0.545 * k, 0.40), (0.53 * k, 0.43), (0.49 * k, 0.445), (0.485 * k, 0.47), (0.50 * k, 0.50), (0.49 * k, 0.53), (0.45 * k, 0.55)], "Plaster", c, 0.7, 32, (x, 0, z), 0.8)
    lots = 5                                     # drums of stone, one on the other
    for i in range(lots):
        lo, hi = 0.55 + (4.25 - 0.55) * i / lots, 0.55 + (4.25 - 0.55) * (i + 1) / lots
        turned(pile, [(0.385 * k, lo), (0.385 * k, hi)], "Plaster", tone(STONE, 0.09), 0.62, 24, (x, 0, z), 0.9)
    for i in range(8):
        a = math.radians(i * 45)
        sx, sz = x + math.sin(a) * 0.405 * k, z + math.cos(a) * 0.405 * k
        turned(pile, [(0.082 * k, 0.55), (0.082 * k, 2.38), (0.10 * k, 2.41), (0.10 * k, 2.47), (0.082 * k, 2.50), (0.082 * k, 4.25)], "Plaster", tone(PALE, 0.07), 0.72, 12, (sx, 0, sz), 0.7)
    turned(pile, [(0.47 * k, 4.23), (0.50 * k, 4.26), (0.50 * k, 4.31), (0.455 * k, 4.34), (0.45 * k, 4.42), (0.48 * k, 4.55), (0.555 * k, 4.70), (0.64 * k, 4.80)], "Plaster", c, 0.66, 32, (x, 0, z), 0.8)
    for i in range(16):                          # leaves round the capital
        a = i * 22.5
        t = euler(0, a)
        tube(pile, [t @ V(0, y, r * k) + V(x, 0, z) for y, r in ((4.36, 0.455), (4.50, 0.50), (4.64, 0.575), (4.72, 0.655), (4.69, 0.70), (4.645, 0.69))], 0.034 * k, "Plaster", tone(PALE, 0.08), 0.6, 6, 0.4, squash=(1.5, 0.7))
    turned(pile, [(0.60 * k, 4.79), (0.70 * k, 4.83), (0.70 * k, 4.96), (0.66 * k, 5.0), (0.66 * k, SPRING)], "Plaster", c, 0.6, 8, (x, 0, z), 0.8, True, start=22.5)


def arcade(pile):
    """The two rows of arches, the wall over them, and the shafts that carry the vault."""
    for side in (-1, 1):
        x = side * NAVE
        for z0, z1 in BAYS:
            a, b = z0 + (0.42 if z0 > -10 else 0.3), z1 - (0.42 if z1 < 10 else 0.3)
            mid, half = (a + b) / 2, (b - a) / 2
            arch = pointed(half, 1.95, 11)
            top = 7.35
            for face in (-1, 1):
                fx = x + face * 0.27
                pts = [(fx, SPRING + y, mid + u) for u, y in arch] + [(fx, top, mid + u) for u, y in arch]
                n = len(arch)
                faces = [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)]
                if face < 0:
                    faces = [f[::-1] for f in faces]
                pile.add(pts, [f[::-1] for f in faces], "Stone", tone(STONE, 0.05), 0.5, 0.8)
            pts = [(x - 0.27, SPRING + y, mid + u) for u, y in arch] + [(x + 0.27, SPRING + y, mid + u) for u, y in arch]
            pile.add(pts, [(n + i, n + i + 1, i + 1, i) for i in range(n - 1)], "Plaster", tone(PALE, 0.05), 0.55, 0.7)
            for off, r in ((-0.27, 0.075), (0.27, 0.075), (0.0, 0.06)):
                tube(pile, [(x + off, SPRING + y - (0.01 if off else 0.03), mid + u) for u, y in arch], r, "Plaster", tone(PALE, 0.06), 0.62, 8, 0.5, up=(1, 0, 0))
        for z in [-10.9, -6, -2, 2, 6, 10.9]:
            wide = 0.42 if abs(z) < 10 else 0.72
            zz = z if abs(z) < 10 else math.copysign(11.2, z)
            for face in (-1, 1):
                pile.add([(x + face * 0.27, SPRING, zz - wide), (x + face * 0.27, SPRING, zz + wide), (x + face * 0.27, 7.35, zz + wide), (x + face * 0.27, 7.35, zz - wide)], [(0, 1, 2, 3)] if face < 0 else [(3, 2, 1, 0)], "Stone", tone(STONE, 0.05), 0.5, 0.8)
            turned(pile, [(0.115, SPRING), (0.115, 6.55), (0.15, 6.6), (0.19, 6.72), (0.19, 6.8), (0.12, 6.84)], "Plaster", tone(PALE, 0.05), 0.66, 12, (x - side * 0.34, 0, z), 0.5)
        for y, r in ((7.33, 0.07), (7.2, 0.03)):  # a string of stone along the foot of the vault
            tube(pile, [(x - side * 0.30, y, -WALL_Z), (x - side * 0.30, y, WALL_Z)], r, "Plaster", PALE, 0.6, 8, 0.4)


def section(n=25):
    """The nave's vault, seen from the end."""
    return [(u, 6.85 + y) for u, y in pointed(NAVE - 0.27, CROWN - 6.85, (n + 1) // 2)]


def vault(pile):
    s = section()
    rows = np.linspace(-WALL_Z, WALL_Z, 30)
    for i in range(len(s) - 1):                  # course by course
        for j in range(len(rows) - 1):
            p = [(s[i][0], s[i][1], rows[j]), (s[i + 1][0], s[i + 1][1], rows[j]), (s[i + 1][0], s[i + 1][1], rows[j + 1]), (s[i][0], s[i][1], rows[j + 1])]
            pile.add(p, [(0, 1, 2, 3)], "Stone", tone(DARK, 0.08), 0.35, 0.5)

    def at(t, z, lower=0.05):
        u, y = np.interp(t, np.linspace(0, 1, len(s)), [q[0] for q in s]), np.interp(t, np.linspace(0, 1, len(s)), [q[1] for q in s])
        return (u * 0.99, y - lower, z)
    ends = [-10.9, -6, -2, 2, 6, 10.9]
    for z in ends:
        tube(pile, [at(t, z) for t in np.linspace(0, 1, 27)], 0.115, "Plaster", tone(PALE, 0.05), 0.6, 8, 0.5, up=(0, 0, 1))
    for z0, z1 in BAYS:
        for a, b in ((z0, z1), (z1, z0)):
            tube(pile, [at(t, a + (b - a) * t) for t in np.linspace(0, 1, 31)], 0.075, "Plaster", tone(PALE, 0.05), 0.6, 8, 0.4)
        mid = (z0 + z1) / 2
        turned(pile, [(0.02, CROWN - 0.26), (0.12, CROWN - 0.25), (0.20, CROWN - 0.19), (0.22, CROWN - 0.1), (0.2, CROWN - 0.03)], "Metal", BRASS, 0.55, 16, (0, 0, mid), 0.4)
    tube(pile, [(0, CROWN - 0.05, -WALL_Z), (0, CROWN - 0.05, WALL_Z)], 0.07, "Plaster", PALE, 0.6, 8, 0.4)


def aisles(pile):
    for side in (-1, 1):
        x0, x1 = side * (NAVE + 0.27), side * WALL_X
        a, b = min(x0, x1), max(x0, x1)
        pile.add([(a, 7.385, -WALL_Z), (b, 7.385, -WALL_Z), (b, 7.385, WALL_Z), (a, 7.385, WALL_Z)], [(0, 1, 2, 3)], "Wood", V(*OAK) * 0.4, 0.3, 0.05)
        z = -WALL_Z
        while z < WALL_Z - 0.01:                 # boards
            w = min(0.29, WALL_Z - z)
            block(pile, ((x0 + x1) / 2, 7.36, z + w / 2), (abs(x1 - x0) / 2, 0.02, w / 2 - 0.004), "Wood", tone(OAK, 0.2), 0.4, 0.004, None, 0.4, "y")
            z += 0.29
        for z in np.arange(-10, 10.1, 2.0):
            block(pile, ((x0 + x1) / 2, 7.2, z), (abs(x1 - x0) / 2, 0.14, 0.10), "Wood", tone(OAK, 0.12), 0.42, 0.015, None, 0.6, "yzZ")
            for x, s in ((x0, side), (x1, -side)):   # and what holds them up
                tube(pile, [(x + s * 0.03, 6.35, z), (x + s * 0.16, 6.75, z), (x + s * 0.5, 7.1, z)], 0.075, "Wood", tone(OAK, 0.1), 0.42, 6, 0.4, up=(0, 0, 1))


WIN_HALF, WIN_LOW, WIN_SPRING, WIN_RISE = 0.86, 2.75, 4.95, 1.42


def panes(pile, inside, mid, spin, colors, size=0.17):
    """Leaded glass: little diamonds. inside(u, y): how far a point is from the edge."""
    lattice = []
    for i in range(-14, 15):
        for j in range(-20, 21):
            u, y = (i + 0.5 * (j % 2)) * size * 1.0, j * size * 0.72
            q = [(u - size * 0.47, y), (u, y - size * 0.68), (u + size * 0.47, y), (u, y + size * 0.68)]
            if min(inside(a, b) for a, b in q) < 0.0:
                if inside(u, y) < 0.015:
                    continue
                q = [(u + (a - u) * k, y + (b - y) * k) for (a, b) in q for k in [min(1.0, max(0.05, inside(u, y) / max(1e-6, inside(u, y) - inside(a, b))))]]
            lattice.append((u, y, q))
    for u, y, q in lattice:
        c = V(*rng.choice(colors)) * rng.uniform(0.6, 1.25)
        pile.add([mid + spin @ V(a, b, 0) for a, b in q], [(3, 2, 1, 0)], "Lamp", c, 0.5, 0.05)


def window(pile, side, z):
    """A tall one with two lights and a rose over them, in the side wall."""
    x, turn = side * WALL_X, euler(0, 90 * side)   # its own z looks out
    arch = pointed(WIN_HALF, WIN_RISE, 9)
    spot = lambda u, y, d=0.0: V(x, 0, z) + turn @ V(u, y, d)
    outline = [(-WIN_HALF, WIN_LOW)] + [(u, WIN_SPRING + y) for u, y in arch] + [(WIN_HALF, WIN_LOW)]
    # The wall is thick: a splayed frame.
    n = len(outline)
    pts = [spot(u * 1.22, y + (0.12 if y > WIN_LOW + 0.1 else -0.14), 0.0) for u, y in outline] + [spot(u, y, 0.36) for u, y in outline]
    pile.add(pts, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], "Plaster", tone(PALE, 0.05), 0.55, 0.9)
    tube(pile, [spot(u * 1.24, y + (0.12 if y > WIN_LOW + 0.1 else -0.14), -0.01) for u, y in outline], 0.065, "Plaster", PALE, 0.62, 8, 0.5, up=turn @ V(0, 0, 1))
    block(pile, spot(0, WIN_LOW - 0.2, 0.0), (0.16, 0.07, WIN_HALF * 1.3), "Plaster", PALE, 0.6, 0.02, None, 0.8)
    bar = lambda path, r=0.035: tube(pile, [spot(u, y, 0.28) for u, y in path], r, "Plaster", PALE, 0.6, 6, 0.3, up=turn @ V(0, 0, 1))
    bar([(0, WIN_LOW), (0, WIN_SPRING + 0.1)], 0.05)
    small = pointed(WIN_HALF / 2, 0.66, 7)
    for k in (-1, 1):
        bar([(k * WIN_HALF / 2 + u, WIN_SPRING - 0.1 + y) for u, y in small])
    ring = [(0.26 * math.sin(a), WIN_SPRING + 0.83 + 0.26 * math.cos(a)) for a in np.linspace(0, 2 * math.pi, 17)]
    bar(ring)

    def inside(u, y):
        y += 4.4
        if y < WIN_LOW:
            return y - WIN_LOW
        if y < WIN_SPRING:
            return min(WIN_HALF - abs(u), y - WIN_LOW)
        r = (WIN_HALF ** 2 + WIN_RISE ** 2) / (2 * WIN_HALF)
        return r - math.hypot(abs(u) + r - WIN_HALF, y - WIN_SPRING)
    night = [(0.09, 0.15, 0.34), (0.11, 0.19, 0.40), (0.07, 0.12, 0.28), (0.14, 0.20, 0.36), (0.20, 0.10, 0.30), (0.10, 0.24, 0.32)]
    panes(pile, inside, spot(0, 4.4, 0.32), turn, night)


def rose(pile, end):
    """A round one high in the end wall."""
    z, turn = end * WALL_Z, np.eye(3) if end > 0 else euler(0, 180)
    mid = V(0, 6.75, z)
    spot = lambda r, a, d: mid + turn @ V(r * math.sin(a), r * math.cos(a), d)
    n = 48
    ang = np.linspace(0, 2 * math.pi, n + 1)[:-1]
    pts = [spot(1.72, a, 0.0) for a in ang] + [spot(1.5, a, 0.32) for a in ang]
    pile.add(pts, [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], "Plaster", PALE, 0.55, 0.8)
    for r, w, d in ((1.75, 0.08, 0.0), (1.52, 0.05, 0.24), (0.42, 0.05, 0.24), (0.98, 0.028, 0.24)):
        tube(pile, [spot(r, a, d) for a in ang], w, "Plaster", PALE, 0.6, 6, 0.4, True, up=turn @ V(0, 0, 1))
    for i in range(12):
        a = i * math.pi / 6
        tube(pile, [spot(0.42, a, 0.24), spot(1.5, a, 0.24)], 0.034, "Plaster", PALE, 0.6, 6, 0.3, up=turn @ V(0, 0, 1))
        b = a + math.pi / 12
        tube(pile, [spot(1.23, b, 0.24) + (turn @ V(math.sin(g), math.cos(g), 0)) * 0.21 for g in np.linspace(0, 2 * math.pi, 13)], 0.022, "Plaster", PALE, 0.6, 5, 0.2, up=turn @ V(0, 0, 1))
    tint = [(0.36, 0.09, 0.10), (0.42, 0.15, 0.08), (0.30, 0.06, 0.14), (0.16, 0.12, 0.30)] if end < 0 else [(0.08, 0.17, 0.42), (0.10, 0.25, 0.42), (0.16, 0.12, 0.40), (0.07, 0.13, 0.30)]
    panes(pile, lambda u, y: 1.5 - math.hypot(u, y), spot(0, 0, 0.28), turn, tint, 0.2)


def walls(pile):
    """Side walls with a hole for every window, end walls with one for the rose."""
    for side in (-1, 1):
        x = side * WALL_X
        cuts = [(z0 + z1) / 2 for z0, z1 in BAYS]
        edge = -WALL_Z
        for z in cuts + [None]:
            a, b = edge, WALL_Z if z is None else z - WIN_HALF * 1.22
            wall(pile, (x, 0, 0), side, a, b, 0, 7.4)
            if z is None:
                break
            edge = z + WIN_HALF * 1.22
            wall(pile, (x, 0, 0), side, b, edge, 0, WIN_LOW - 0.14)
            arch = [(u * 1.22, WIN_SPRING + y + 0.12) for u, y in pointed(WIN_HALF, WIN_RISE, 9)]
            n = len(arch)
            pts = [(x, y, z + u) for u, y in arch] + [(x, 7.4, z + u) for u, y in arch]
            f = [(i, i + 1, n + i + 1, n + i) for i in range(n - 1)]
            pile.add(pts, f if side > 0 else [q[::-1] for q in f], "Stone", tone(STONE, 0.04), 0.5, 0.8)
            window(pile, side, z)
        # A course of paler stone at the foot of it.
        block(pile, (x - side * 0.05, 0.14, 0), (0.05, 0.14, WALL_Z), "Plaster", PALE, 0.6, 0.02, None, 0.6, "xXY")
    for end in (-1, 1):
        z = end * WALL_Z
        s = section(41)
        n = 64
        ring = [(1.72 * math.sin(a), 6.75 + 1.72 * math.cos(a)) for a in np.linspace(0, 2 * math.pi, n + 1)]
        # From the rose out to a box round it, then the rest in plain pieces.
        def out(a):
            u, v = math.sin(a), math.cos(a)
            k = min(2.0 / max(abs(u), 1e-6), (2.6 if v > 0 else 2.0) / max(abs(v), 1e-6))
            return (u * k, 6.75 + v * k)
        box = [out(a) for a in np.linspace(0, 2 * math.pi, n + 1)]
        pts = [(u, y, z) for u, y in ring] + [(u, y, z) for u, y in box]
        f = [(i, i + 1, n + 2 + i, n + 1 + i) for i in range(n)]
        pile.add(pts, f if end < 0 else [q[::-1] for q in f], "Stone", STONE, 0.5, 0.8)
        for u0, u1, y0, y1 in ((-4.2, -2.0, 0, 9.3), (2.0, 4.2, 0, 9.3), (-2.0, -1.5, 0, 4.75), (1.5, 2.0, 0, 4.75), (-WALL_X, -4.2, 0, 7.4), (4.2, WALL_X, 0, 7.4)):
            p = [(u0, y0, z), (u1, y0, z), (u1, y1, z), (u0, y1, z)]
            pile.add(p, [(0, 1, 2, 3)] if end < 0 else [(3, 2, 1, 0)], "Stone", tone(STONE, 0.04), 0.5, 0.8)
        rose(pile, end)
        door(pile, end)


def wall(pile, at, side, a, b, low, high):
    x = at[0]
    p = [(x, low, a), (x, low, b), (x, high, b), (x, high, a)]
    pile.add(p, [(0, 1, 2, 3)] if side > 0 else [(3, 2, 1, 0)], "Stone", tone(STONE, 0.04), 0.5, 0.8)


def door(pile, end):
    z, turn = end * WALL_Z, np.eye(3) if end > 0 else euler(0, 180)
    spot = lambda u, y, d=0.0: V(0, 0, z) + turn @ V(u, y, d)
    half, spring, rise = 1.5, 2.6, 1.6
    arch = [(-half, 0.0)] + [(u, spring + y) for u, y in pointed(half, rise, 11)] + [(half, 0.0)]
    # What is left of the wall over it.
    n = len(arch) - 2
    pts = [spot(u, y) for u, y in arch[1:-1]] + [spot(u, 4.75) for u, y in arch[1:-1]]
    pile.add(pts, [(n + i, n + i + 1, i + 1, i) for i in range(n - 1)], "Stone", STONE, 0.5, 0.8)
    for step, (grow, depth, r) in enumerate(((0.10, -0.02, 0.09), (-0.02, 0.12, 0.075), (-0.12, 0.24, 0.06))):
        k = 1 + grow / half
        tube(pile, [spot(u * k, y * (1 + grow * 0.35 / spring) if y > 0.01 else 0.0, depth) for u, y in arch], r, "Plaster", tone(PALE, 0.05), 0.62, 8, 0.6, up=turn @ V(0, 0, 1))
    m = len(arch)
    pts = [spot(u, y) for u, y in arch] + [spot(u * 0.9, y * 0.97 if y > 0.01 else 0.0, 0.32) for u, y in arch]
    pile.add(pts, [(m + i, m + i + 1, i + 1, i) for i in range(m - 1)], "Plaster", PALE, 0.55, 0.7)
    pile.board(spot(-half * end, 0, 0.225), turn @ V(2 * half * end, 0, 0), (0, spring + rise, 0))
    for i in range(12):                          # planks
        u0, u1 = -half * 0.9 + i * half * 0.15, -half * 0.9 + (i + 1) * half * 0.15
        mid = (u0 + u1) / 2
        r = (half ** 2 + rise ** 2) / (2 * half)
        high = min(spring + math.sqrt(max(0.0, r * r - (abs(q) + r - half) ** 2)) for q in (u0, u1))
        block(pile, spot(mid, high / 2, 0.30), ((u1 - u0) / 2 - 0.004, high / 2, 0.03), "Wood", tone(OAK, 0.14), 0.42, 0.006, turn, 0.8, "xXYz")
    pile.add([spot(-half, 0, 0.318), spot(half, 0, 0.318), spot(half, spring + rise, 0.318), spot(-half, spring + rise, 0.318)], [(0, 3, 2, 1)], "Wood", V(*OAK) * 0.35, 0.3)
    for y in (0.5, 1.6, 2.7):                    # straps, with nails in them
        for k in (-1, 1):
            block(pile, spot(k * 0.72, y, 0.262), (0.60, 0.045, 0.008), "Metal", IRON, 0.45, 0.004, turn, 0.6)
            for i in range(6):
                turned(pile, [(0.020, 0), (0.016, 0.008), (0, 0.012)], "Metal", V(*IRON) * 1.3, 0.55, 8, spot(k * (0.17 + i * 0.22), y, 0.253), 0.2, turn=turn @ euler(-90))
    for k in (-1, 1):
        tube(pile, [spot(k * 0.16 + 0.075 * math.sin(a), 1.32 + 0.075 * math.cos(a), 0.235) for a in np.linspace(0, 2 * math.pi, 15)], 0.012, "Metal", IRON, 0.6, 6, 0.2, up=turn @ V(0, 0, 1))
    pile.share = None
    block(pile, spot(0, 0.05, -0.18), (1.75, 0.05, 0.5), "Plaster", PALE, 0.6, 0.02, turn, 0.9, "xXYzZ")
    # Banners on both sides, in the colours of whoever starts here.
    main, trim = ((0.46, 0.055, 0.05), (0.78, 0.55, 0.22)) if end < 0 else ((0.06, 0.13, 0.42), (0.66, 0.74, 0.86))
    for u in (-2.75, 2.75):
        banner(pile, lambda a, y, d=0.0, u=u: spot(u + a, y, d), main, trim)


def banner(pile, spot, main, trim):
    rows, cols, half, high, long_ = 26, 14, 0.52, 6.1, 3.7
    pts, col = [], []
    for j in range(rows + 1):
        t = j / rows
        for i in range(cols + 1):
            u = i / cols * 2 - 1
            low = high - long_ * t - 0.35 * (1 - abs(u)) * t   # it ends in a point
            wave = 0.045 * math.sin(u * 5.2 + 1.2 * math.sin(t * 3)) * (0.25 + t) + 0.02 * math.sin(u * 11 + t * 4) * t
            pts.append(spot(u * half * (1 - 0.06 * t), low, -0.12 + wave))
            edge = abs(u) > 0.86 or t > 0.955
            c = V(*trim) if edge else V(*main)
            # A star with eight points.
            a, b = u * half, (high - low) - 1.45
            r, g = math.hypot(a, b), math.atan2(a, b)
            if r < 0.30 * (0.42 + 0.58 * abs(math.cos(4 * g / 2)) ** 3) or 0.36 < r < 0.40:
                c = V(*trim)
            col.append(c * (1 + rng.uniform(-0.03, 0.03)))
    n = cols + 1
    pile.add(pts, [(j * n + i, j * n + i + 1, (j + 1) * n + i + 1, (j + 1) * n + i) for j in range(rows) for i in range(cols)], "Cloth", np.array(col), 0.34, 0.8, True)
    tube(pile, [spot(-half - 0.12, high + 0.02, -0.12), spot(half + 0.12, high + 0.02, -0.12)], 0.024, "Metal", BRASS, 0.7, 8, 0.4)


# ---------------------------------------------------------------- what stands in it

BOOKS = [(0.36, 0.08, 0.07), (0.10, 0.17, 0.32), (0.12, 0.25, 0.14), (0.34, 0.21, 0.09), (0.25, 0.10, 0.25), (0.42, 0.33, 0.20), (0.16, 0.14, 0.13), (0.50, 0.38, 0.14)]


def shelf(pile, side, z, half=1.25):
    x = side * (WALL_X - 0.1)
    turn = euler(0, 90 * side)                   # its own z goes into the wall
    spot = lambda u, y, d: V(x, 0, z) + turn @ V(u, y, d)
    wood = tone(OAK, 0.1)
    for k in (-1, 0, 1):
        block(pile, spot(k * half, 1.12, -0.2), (0.035, 1.12, 0.2), "Wood", wood, 0.46, 0.006, turn, 0.6)
    block(pile, spot(0, 2.27, -0.21), (half + 0.1, 0.035, 0.24), "Wood", wood, 0.46, 0.012, turn, 0.6)
    block(pile, spot(0, 0.07, -0.2), (half + 0.05, 0.07, 0.215), "Wood", wood, 0.46, 0.012, turn, 0.6)
    block(pile, spot(0, 1.12, -0.012), (half, 1.1, 0.008), "Wood", V(*wood) * 0.6, 0.3, 0, turn, 0.4, "z")
    pile.board(spot(-half * side, 0, -0.40), turn @ V(2 * half * side, 0, 0), (0, 2.3, 0))
    y = 0.14
    for high in (0.42, 0.40, 0.42, 0.38, 0.36):
        for k in (-1, 1):
            lo, hi = (-half + 0.04, -0.04) if k < 0 else (0.04, half - 0.04)
            u = lo
            while u < hi - 0.03:
                if rng.random() < 0.07:          # a gap, or one that leans
                    u += rng.uniform(0.05, 0.16)
                    continue
                w, h, d = rng.uniform(0.022, 0.06), high * rng.uniform(0.62, 0.88), rng.uniform(0.11, 0.155)
                w = min(w, hi - u)
                c = tone(rng.choice(BOOKS), 0.2)
                lean = rng.uniform(4, 11) if rng.random() < 0.06 else 0
                block(pile, spot(u + w / 2, y + h / 2, -0.38 + d + 0.02), (w / 2 - 0.0008, h / 2, d), "Leather", c, 0.5, 0.004, turn @ euler(0, 0, lean), 0.16, "xXYz")
                if w > 0.035 and rng.random() < 0.6:
                    for t in (0.2, 0.8):
                        block(pile, spot(u + w / 2, y + h * t, -0.361), (w / 2, 0.006, 0.0015), "Metal", BRASS, 0.6, 0, turn, 0.05, "z")
                u += w
        y += high
        if y < 2.1:
            block(pile, spot(0, y - 0.013, -0.2), (half, 0.013, 0.18), "Wood", wood, 0.46, 0.004, turn, 0.5, "yYz")
    pile.share = None


flames = []      # (group, x, y, z)


def candle(pile, at, high, r=0.022, group=-1):
    at, before, pile.share = V(*at), pile.share, "candle"
    turned(pile, [(r, 0), (r * 1.02, high * 0.5), (r * 0.98, high - 0.012), (r * 0.86, high), (r * 0.45, high - 0.006), (0, high - 0.008)], "Plain", tone(WAX, 0.05), 0.55, 10, at, 0.22)
    for _ in range(3):                           # wax that ran down
        a, l = rng.uniform(0, 6.28), rng.uniform(0.25, 0.8) * high
        p = at + V(math.sin(a) * r, 0, math.cos(a) * r)
        tube(pile, [p + V(0, high - 0.004, 0), p + V(0, high - l, 0)], r * 0.2, "Plain", tone(WAX, 0.04), 0.55, 5, 0.1)
    turned(pile, [(0.002, high - 0.008), (0.0016, high + 0.012), (0, high + 0.013)], "Plain", (0.05, 0.04, 0.035), 0.2, 5, at, 0.05)
    flames.append((group, *(at + V(0, high + 0.012, 0))))
    pile.share = before


def stand(pile, x, z):
    """An iron one with five arms."""
    pile.share = "candle"
    turned(pile, [(0.17, 0), (0.17, 0.02), (0.10, 0.045), (0.03, 0.07), (0.022, 0.16), (0.036, 0.2), (0.022, 0.24), (0.018, 0.9), (0.034, 0.93), (0.018, 0.97), (0.016, 1.45), (0.03, 1.49), (0.012, 1.52)], "Metal", IRON, 0.5, 16, (x, 0, z), 0.4)
    for i in range(4):
        t = euler(0, i * 90 + 45)
        tube(pile, [V(x, 0, z) + t @ V(0, y, d) for y, d in ((1.18, 0.0), (1.10, 0.09), (1.13, 0.19), (1.24, 0.23), (1.33, 0.23))], 0.0095, "Metal", IRON, 0.5, 6, 0.2)
        p = V(x, 1.33, z) + t @ V(0, 0, 0.23)
        turned(pile, [(0.012, 0), (0.05, 0.012), (0.054, 0.02), (0.02, 0.016)], "Metal", IRON, 0.55, 12, p, 0.2)
        candle(pile, p + V(0, 0.016, 0), rng.uniform(0.10, 0.2))
    turned(pile, [(0.012, 1.52), (0.055, 1.535), (0.06, 1.545), (0.02, 1.54)], "Metal", IRON, 0.55, 12, (x, 0, z), 0.2)
    candle(pile, (x, 1.54, z), 0.22, 0.026)
    pile.share = None


def ring_light(pile, z, y=5.35):
    """A wheel of candles on chains."""
    pile.share = "candle"
    a = np.linspace(0, 2 * math.pi, 33)[:-1]
    for r, w in ((0.95, 0.026), (0.42, 0.018)):
        tube(pile, [(r * math.sin(g), y, z + r * math.cos(g)) for g in a], w, "Metal", IRON, 0.5, 6, 0.4, True, (0.7, 1.6))
    for i in range(4):
        g = i * math.pi / 4
        u = V(math.sin(g), 0, math.cos(g))
        tube(pile, [V(0, y, z) - u * 0.95, V(0, y, z) + u * 0.95], 0.014, "Metal", IRON, 0.5, 6, 0.2)
    for i in range(4):
        g = i * math.pi / 2 + math.pi / 4
        tube(pile, [(0.95 * math.sin(g), y, z + 0.95 * math.cos(g)), (0, y + 1.3, z)], 0.010, "Metal", IRON, 0.5, 5, 0.1)
    tube(pile, [(0, y + 1.3, z), (0, CROWN - 0.2, z)], 0.014, "Metal", IRON, 0.5, 5, 0.1)
    for i in range(10):
        g = i * math.pi / 5
        p = V(0.95 * math.sin(g), y + 0.03, z + 0.95 * math.cos(g))
        turned(pile, [(0.012, 0), (0.048, 0.01), (0.05, 0.018), (0.02, 0.014)], "Metal", IRON, 0.55, 10, p, 0.1)
        candle(pile, p + V(0, 0.014, 0), rng.uniform(0.09, 0.16), 0.02)
    pile.share = None


def cauldron(pile, x, z):
    turned(pile, [(0.05, 0.12), (0.26, 0.17), (0.36, 0.30), (0.385, 0.44), (0.35, 0.58), (0.315, 0.64), (0.35, 0.68), (0.36, 0.70), (0.33, 0.705), (0.30, 0.66), (0.30, 0.6)], "Metal", V(*IRON) * 0.8, 0.45, 32, (x, 0, z), 0.8)
    turned(pile, [(0.33, 0.615), (0.18, 0.622), (0, 0.618)], "Lamp", (0.13, 0.42, 0.10), 0.6, 24, (x, 0, z), 0.1)
    for i in range(3):
        t = euler(0, i * 120)
        tube(pile, [V(x, 0, z) + t @ V(0, 0.28, 0.24), V(x, 0, z) + t @ V(0, 0.12, 0.33), V(x, 0, z) + t @ V(0, 0.0, 0.36)], 0.03, "Metal", IRON, 0.45, 8, 0.3)
    for i in range(7):
        t = euler(0, i * 51 + 10)
        tube(pile, [V(x, 0.03, z) + t @ V(0, 0, 0.05), V(x, 0.06, z) + t @ V(0, 0, 0.42)], 0.035, "Bark", tone(OAK, 0.2), 0.3, 7, 0.2)


def globe(pile, x, z):
    """Rings within rings, and a small sun."""
    turned(pile, [(0.24, 0), (0.24, 0.05), (0.14, 0.09), (0.05, 0.16), (0.045, 0.42), (0.075, 0.46), (0.045, 0.5), (0.04, 0.68), (0.07, 0.72), (0.02, 0.75)], "Wood", OAK, 0.55, 20, (x, 0, z), 0.5)
    mid = V(x, 1.22, z)
    a = np.linspace(0, 2 * math.pi, 41)[:-1]
    for r, t, w in ((0.47, euler(90), 0.016), (0.44, euler(90, 90), 0.014), (0.41, euler(23, 30), 0.022), (0.36, euler(60, 70, 20), 0.012), (0.30, euler(-40, 20, 60), 0.012)):
        tube(pile, [mid + t @ V(r * math.sin(g), 0, r * math.cos(g)) for g in a], w, "Metal", BRASS, 0.72, 6, 0.2, True, (0.5, 1.5), t @ V(0, 1, 0))
    p = [(0.085 * math.cos(b), 0.085 * math.sin(b)) for b in np.linspace(-math.pi / 2, math.pi / 2, 9)]
    turned(pile, p, "Lamp", (0.55, 0.36, 0.12), 0.6, 16, mid, 0.1)


def crystals(pile, x, z, color):
    for i in range(9):
        t = euler(0, i * 137) @ euler(rng.uniform(4, 34))
        r, h = rng.uniform(0.045, 0.10), rng.uniform(0.35, 0.95) * (1.3 if i == 0 else 1)
        at = V(x, -0.03, z) + euler(0, i * 137) @ V(0, 0, 0.0 if i == 0 else rng.uniform(0.08, 0.22))
        turned(pile, [(r * 0.8, 0), (r, h * 0.72), (0, h)], "Lamp", V(*color) * rng.uniform(0.35, 0.9), 0.9, 6, at, 0.1, True, turn=t if i else euler(4))
    for i in range(10):
        a, d = rng.uniform(0, 6.28), rng.uniform(0.2, 0.42)
        block(pile, (x + d * math.sin(a), 0.04, z + d * math.cos(a)), (rng.uniform(0.05, 0.12), rng.uniform(0.04, 0.1), rng.uniform(0.05, 0.1)), "Plaster", tone(DARK, 0.2), 0.4, 0.03, euler(rng.uniform(-20, 20), rng.uniform(0, 90), rng.uniform(-20, 20)), 0.3)


def lectern(pile, x, z, face):
    turn = euler(0, face)
    spot = lambda u, y, d: V(x, 0, z) + turn @ V(u, y, d)
    turned(pile, [(0.25, 0), (0.25, 0.05), (0.19, 0.08), (0.07, 0.14), (0.055, 0.8), (0.10, 0.9), (0.12, 0.93)], "Wood", OAK, 0.5, 8, (x, 0, z), 0.5, True, start=22.5)
    tilt = turn @ euler(24)
    block(pile, spot(0, 1.02, 0), (0.34, 0.02, 0.25), "Wood", OAK, 0.5, 0.008, tilt, 0.5)
    for k in (-1, 1):                            # an open book
        rows = [(k * 0.004, 0.028), (k * 0.07, 0.050), (k * 0.16, 0.052), (k * 0.27, 0.034), (k * 0.27, 0.022)]
        pts = [spot(0, 1.02, 0) + tilt @ V(u, y, d) for u, y in rows for d in (-0.19, 0.19)]
        f = [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(len(rows) - 1)]
        pile.add(pts, f if k > 0 else [q[::-1] for q in f], "Plain", (0.78, 0.72, 0.58), 0.3, 0.4, True)
        for i in range(11):
            block(pile, spot(0, 1.02, 0) + tilt @ V(k * 0.145, 0.0545, 0.15 - i * 0.03), (0.09, 0.0006, 0.004), "Plain", (0.16, 0.12, 0.10), 0.2, 0, tilt @ euler(0, 0, 0), 0.02, "Y")
    for i in range(4):                           # more on the floor
        w = rng.uniform(0.11, 0.16)
        block(pile, spot(0.48, 0.035 + i * 0.06, 0.05), (w, 0.028, w * 1.3), "Leather", tone(rng.choice(BOOKS), 0.2), 0.5, 0.006, euler(0, rng.uniform(-25, 25) + face), 0.3)


GROUPS = 6


def build(draft=False):
    rng.seed(11)
    flames.clear()
    hall = Pile()
    floor(hall)
    for x, z in PILLARS:
        pillar(hall, x, z)
    for x in (-NAVE, NAVE):
        for z in (-11.15, 11.15):
            pillar(hall, x, z, True)
    arcade(hall)
    vault(hall)
    aisles(hall)
    walls(hall)
    for side in (-1, 1):
        for z0, z1 in BAYS:
            shelf(hall, side, (z0 + z1) / 2, 1.25)
        for z in (-6.2, -2, 2, 6.2):
            stand(hall, side * 6.72, z)
    for end in (-1, 1):
        for x in (-2.05, 2.05):
            stand(hall, x, end * 11.0)
    for z in (-4.0, 4.0):
        ring_light(hall, z)
    cauldron(hall, -5.7, -10.75)
    globe(hall, 5.6, -10.75)
    crystals(hall, -5.6, 10.8, (0.45, 0.25, 0.95))
    lectern(hall, 5.6, 10.7, 180)
    static = hall.build("Hall")

    floats = []
    for g in range(GROUPS):
        pile = Pile()
        for i in range(7):
            a, r = rng.uniform(0, 6.28), rng.uniform(0.6, 2.7)
            candle(pile, (r * math.sin(a), rng.uniform(3.7, 5.0) if abs(g - 2.5) > 0 else 4, (g - 2.5) * 3.5 + rng.uniform(-1.6, 1.6)), rng.uniform(0.13, 0.26), rng.uniform(0.02, 0.028), g)
        floats.append(pile.build("Float_%d" % g))
    parents = [static] + floats
    for i, (g, x, y, z) in enumerate(flames):
        e = bpy.data.objects.new("Flame_%d" % i, None)
        e.empty_display_size = 0.05
        e.location = Vector(to_blender((x, y, z)))
        bpy.context.collection.objects.link(e)
        e.parent = parents[g + 1]
    print(len(flames), "candles,", sum(len(p.vertices) - 2 for p in static.data.polygons), "triangles")
    size = 1024 if draft else 2048
    boards, own, spot = layout(hall, static, size)
    for o in floats:                             # wax by a flame, all of it
        layer = o.data.uv_layers.new(name="Light")
        layer.data.foreach_set("uv", np.tile(spot.mean(0), (len(o.data.loops), 1)).astype(np.float32).ravel())
        o.data.uv_layers["UVMap"].active_render = True
    bake(static, floats, boards, own, spot, size, 24 if draft else 150)


# ---------------------------------------------------------------- light

def layout(pile, o, size):
    """Finds every surface its own place on the light map. Gives back the boards, as something to bake."""
    import xatlas
    mesh = o.data
    sculpt.apply(o, "TRIANGULATE", keep_custom_normals=True)
    v = points_of(o)
    f = np.empty(len(mesh.loops), np.int64)
    mesh.loops.foreach_get("vertex_index", f)
    f = f.reshape(-1, 3)
    share, sizes = np.concatenate(pile.shares), np.concatenate(pile.sizes)
    own = share[f[:, 0]] == OWN
    # Boards, and one small one for "candle", stand next to the rest.
    corners = [[a, a + u, a + u + w, a + w] for a, u, w in pile.boards] + [[V(50, 0, 0), V(50.4, 0, 0), V(50.4, 0.4, 0), V(50, 0.4, 0)]]
    points, squares = np.concatenate([v * sizes[:, None]] + [np.array(q) for q in corners]), []
    for k in range(len(corners)):
        n = len(v) + k * 4
        squares += [(n, n + 1, n + 2), (n, n + 2, n + 3)]
    faces = np.concatenate([f[own], np.array(squares)])
    atlas = xatlas.Atlas()
    atlas.add_mesh(points.astype(np.float32), faces.astype(np.uint32))
    c, p = xatlas.ChartOptions(), xatlas.PackOptions()
    c.max_iterations, c.max_cost, c.normal_deviation_weight = 1, 6.0, 1.0
    p.resolution, p.padding, p.bilinear, p.rotate_charts = size, 1, True, True
    lo, hi, p.texels_per_unit = 1.0, 80.0, 18.0 * size / 2048
    for _ in range(9):
        atlas.generate(c, p)
        print("%.1f texels a metre: %d page(s), %d patches, %.0f%% full" % (p.texels_per_unit, atlas.atlas_count, atlas.chart_count, atlas.utilization * 100), flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
        else:
            hi = p.texels_per_unit
        if hi - lo < 0.6:
            break
        p.texels_per_unit = (lo + hi) / 2 if hi < 80 else lo * 1.3
    if atlas.atlas_count > 1:
        p.texels_per_unit = lo
        atlas.generate(c, p)
    _, index, uv = atlas.get_mesh(0)
    got = uv[index]                                         # a corner each
    n = int(own.sum())
    out = np.zeros((len(f), 3, 2))
    out[own] = got[:n]
    boards = got[n:].reshape(-1, 6, 2)                       # corners 0 1 2, 0 2 3
    for k, (a, u, w) in enumerate(pile.boards):
        mine = share[f[:, 0]] == k
        q = v[f[mine]] - a
        s, t = np.clip(q @ u / (u @ u), 0.01, 0.99)[..., None], np.clip(q @ w / (w @ w), 0.01, 0.99)[..., None]
        zero, one, three = boards[k][0], boards[k][1], boards[k][5]
        out[mine] = zero + s * (one - zero) + t * (three - zero)
    out[share[f[:, 0]] == CANDLE] = boards[-1].mean(0)
    out[share[f[:, 0]] == NOTHING] = boards[-1].mean(0)
    layer = mesh.uv_layers.new(name="Light")
    layer.data.foreach_set("uv", out.astype(np.float32).ravel())
    mesh.uv_layers["UVMap"].active_render = True

    flat = bpy.data.meshes.new("Boards")
    flat.from_pydata([tuple(q) for q in to_blender(np.concatenate(corners[:-1]))], [], [(k * 4, k * 4 + 1, k * 4 + 2, k * 4 + 3) for k in range(len(pile.boards))])
    flat.uv_layers.new(name="Light").data.foreach_set("uv", boards[:-1][:, [0, 1, 2, 5]].astype(np.float32).ravel())
    other = bpy.data.objects.new("Boards", flat)
    bpy.context.collection.objects.link(other)
    return other, own, boards[-1]


def bake(static, floats, boards, own, spot, size, samples):
    """Moonlight and candles at once: one is all red, the other all green, and everything they fall on is grey."""
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples, scene.cycles.use_adaptive_sampling = samples, False
    scene.cycles.max_bounces = scene.cycles.diffuse_bounces = 4
    scene.cycles.sample_clamp_indirect = 3.0
    grey = bpy.data.materials.new("Grey")
    grey.use_nodes = True
    grey.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.42, 0.42, 0.42, 1)
    grey.node_tree.nodes["Principled BSDF"].inputs["Specular IOR Level"].default_value = 0
    clear = bpy.data.materials.new("Clear")
    clear.use_nodes = True
    clear.node_tree.nodes.clear()
    out = clear.node_tree.nodes.new("ShaderNodeOutputMaterial")
    clear.node_tree.links.new(clear.node_tree.nodes.new("ShaderNodeBsdfTransparent").outputs[0], out.inputs[0])
    kept = {o: [m for m in o.data.materials] for o in [static] + floats}
    for o, mats in kept.items():
        for i, m in enumerate(mats):
            o.data.materials[i] = clear if m.name == "Lamp" else grey

    lamps = []

    def lamp(kind, at, power, color, size_=0.1, way=None):
        l = bpy.data.lights.new("L", kind)
        l.energy, l.color = power, color
        if kind == "SUN":
            l.angle = size_
        elif kind == "AREA":
            l.shape, l.size, l.size_y = "RECTANGLE", size_[0], size_[1]
        else:
            l.shadow_soft_size = size_
        o = bpy.data.objects.new("L", l)
        o.location = Vector(to_blender(at))
        if way is not None:
            o.rotation_euler = Vector(to_blender(way)).to_track_quat("-Z", "Y").to_euler()
        scene.collection.objects.link(o)
        lamps.append(o)
    lamp("SUN", (0, 20, 0), 5.0, (1, 0, 0), math.radians(1.6), -MOON)
    for side in (-1, 1):                         # the sky itself
        for z0, z1 in BAYS:
            lamp("AREA", (side * (WALL_X + 0.5), 4.4, (z0 + z1) / 2), 26.0, (1, 0, 0), (1.7, 3.2), (-side, -0.25, 0))
    for end in (-1, 1):
        lamp("AREA", (0, 6.75, end * (WALL_Z + 0.5)), 34.0, (1, 0, 0), (2.8, 2.8), (0, -0.25, -end))
    near = {}                                    # candles that stand together count as one, or it takes for ever
    for g, x, y, z in flames:
        near.setdefault((g, round(x / 0.9), round(y / 0.8), round(z / 0.9)), []).append((x, y, z))
    for spots in near.values():
        lamp("POINT", np.mean(spots, 0) + V(0, 0.07, 0), 3.3 * len(spots), (0, 1, 0), 0.05 + 0.03 * len(spots))

    image = bpy.data.images.new("Light", size, size, float_buffer=True, alpha=True)
    image.colorspace_settings.name = "Non-Color"
    air = bpy.data.images.new("Air", 72, 116, float_buffer=True, alpha=True)
    air.colorspace_settings.name = "Non-Color"
    for m, im in ((grey, image), (clear, image)):
        n = m.node_tree.nodes.new("ShaderNodeTexImage")
        n.image = im
        m.node_tree.nodes.active = n
    mesh = bpy.data.meshes.new("Air")
    mesh.from_pydata([tuple(to_blender(V(x, 1.2, z))) for x, z in ((-WALL_X, -WALL_Z), (WALL_X, -WALL_Z), (WALL_X, WALL_Z), (-WALL_X, WALL_Z))], [], [(3, 2, 1, 0)])
    mesh.uv_layers.new(name="Light").data.foreach_set("uv", [0, 1, 1, 1, 1, 0, 0, 0])
    sheet = bpy.data.objects.new("Air", mesh)
    scene.collection.objects.link(sheet)
    am = grey.copy()
    [n for n in am.node_tree.nodes if n.type == "TEX_IMAGE"][0].image = air
    mesh.materials.append(am)
    boards.data.materials.append(grey)
    for o in (sheet, boards):                    # nothing but the bake sees these
        for k in ("visible_diffuse", "visible_glossy", "visible_transmission", "visible_shadow", "visible_volume_scatter"):
            setattr(o, k, False)
    # While baking, what borrows its light stays off the map.
    layer = static.data.uv_layers["Light"].data
    uv = np.empty(len(layer) * 2, np.float32)
    layer.foreach_get("uv", uv)
    away = uv.reshape(-1, 3, 2).copy()
    away[~own] = -5
    layer.foreach_set("uv", away.ravel())

    def go(o, kind, clear=True, **more):
        sculpt.only(o)
        o.data.uv_layers.active = o.data.uv_layers["Light"]
        bpy.ops.object.bake(type=kind, margin=0, use_clear=clear, uv_layer="Light", **more)

    def pixels(im):
        a = np.empty(im.size[0] * im.size[1] * 4, np.float32)
        im.pixels.foreach_get(a)
        return a.reshape(im.size[1], im.size[0], 4)
    sheet.hide_render = True
    go(static, "DIFFUSE", pass_filter={"DIRECT", "INDIRECT"})
    solid = pixels(image)[:, :, 3] > 0.5
    go(boards, "DIFFUSE", False, pass_filter={"DIRECT", "INDIRECT"})
    light = pixels(image)
    cover = light[:, :, 3] > 0.5
    scene.cycles.samples = 256
    sheet.hide_render = False
    go(sheet, "DIFFUSE", pass_filter={"DIRECT", "INDIRECT"})
    sheet.hide_render = True
    around = pixels(air)
    if scene.world is None:
        scene.world = bpy.data.worlds.new("World")
    scene.world.light_settings.distance = 1.6
    scene.cycles.samples = max(16, samples // 3)
    for o in floats:
        o.hide_render = True
    go(static, "AO")
    open_ = np.where(solid, pixels(image)[:, :, 0], 0.8)
    for o in floats:
        o.hide_render = False

    rgb = np.stack([light[:, :, 0], light[:, :, 1], open_], 2)
    rgb[:, :, :2] = np.stack([calm(rgb[:, :, k], cover) for k in range(2)], 2)
    rgb[:, :, 2] = calm(rgb[:, :, 2], cover)
    x0, y0, x1, y1 = *np.floor(spot.min(0) * size).astype(int), *np.ceil(spot.max(0) * size).astype(int)
    rgb[max(0, y0 - 1):y1 + 1, max(0, x0 - 1):x1 + 1] = (0.03, 0.75, 0.9)   # right by a candle
    cover[max(0, y0 - 1):y1 + 1, max(0, x0 - 1):x1 + 1] = True
    rgb = spread(rgb, cover)
    print("light: moon %.2f, candles %.2f, open %.2f on average" % tuple(rgb[cover].mean(0)))
    rgb[:, :, :2] = np.sqrt(np.clip(rgb[:, :, :2] / TOP, 0, 1))
    save(os.path.join(OUT, "HallLight.png"), rgb)
    around = around[:, :, :3].copy()
    around[:, :, :2] = np.sqrt(np.clip(around[:, :, :2] / TOP, 0, 1))
    save(os.path.join(OUT, "HallAir.png"), around)

    for o, mats in kept.items():
        for i, m in enumerate(mats):
            o.data.materials[i] = m
        o.data.uv_layers.active = o.data.uv_layers["UVMap"]
    layer.foreach_set("uv", uv)
    for o in lamps + [sheet, boards]:
        data = o.data
        bpy.data.objects.remove(o)
        (bpy.data.lights if isinstance(data, bpy.types.Light) else bpy.data.meshes).remove(data)
    for im in (image, air):
        bpy.data.images.remove(im)


def calm(img, cover):
    """Takes the grain out, but leaves the edges of shadows; only texels in use count."""
    v = np.log1p(np.where(cover, img, 0) * 8)
    for step in (1, 2, 1):
        s, w = v * 1.0, np.ones_like(v)
        for dy in (-1, 0, 1):
            for dx in (-1, 0, 1):
                if dx or dy:
                    q, c = np.roll(v, (dy * step, dx * step), (0, 1)), np.roll(cover, (dy * step, dx * step), (0, 1))
                    g = np.exp(-((q - v) / 0.25) ** 2) * c * (0.7 if dx and dy else 1)
                    s += q * g
                    w += g
        v = s / w
    return np.expm1(v) / 8


def spread(img, cover, steps=8):
    """Lets the colour run out over the empty texels round every patch."""
    img, c = img * cover[..., None], cover.copy()
    for _ in range(steps):
        s, w = np.zeros_like(img), np.zeros(c.shape, np.float32)
        for d in ((0, 1), (0, -1), (1, 0), (-1, 0), (1, 1), (-1, -1), (1, -1), (-1, 1)):
            r = np.roll(c, d, (0, 1))
            s += np.roll(img, d, (0, 1)) * r[..., None]
            w += r
        new = ~c & (w > 0)
        img[new] = s[new] / w[new][:, None]
        c |= new
    return img


def save(path, rgb):
    """8 bits a channel, first row at the bottom as Blender and Unity both have it."""
    import struct
    import zlib
    os.makedirs(os.path.dirname(path), exist_ok=True)
    a = (np.clip(rgb, 0, 1) * 255 + 0.5).astype(np.uint8)[::-1]
    h, w = a.shape[:2]
    left = np.concatenate([np.zeros((h, 1, a.shape[2]), np.uint8), a[:, :-1]], 1)
    raw = np.concatenate([np.full((h, 1), 1, np.uint8), (a - left).reshape(h, -1)], 1).tobytes()
    chunk = lambda kind, data: struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6 if a.shape[2] == 4 else 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b""))
