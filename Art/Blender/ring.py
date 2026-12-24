"""The ring they fight in: courses of worn stone round a carved middle, a bronze band, and a low kerb with eight posts.

The floor is at height 0 and flat to within a few millimetres. The fence is at 4.4 (Saber.Sim.Ring), just inside the kerb.
"""
import math
import random
import numpy as np
import bpy
from sculpt import *

STONE, PALE, BRONZE = (0.44, 0.43, 0.44), (0.52, 0.505, 0.50), (0.58, 0.42, 0.24)
GAP = 0.014


def slab(name, r0, r1, a0, a1, top, bottom, skin, color, shine, bevel, tilt=0.0):
    """A piece of a ring. Angles in degrees; the gaps to its neighbours are cut off evenly."""
    mid = (r0 + r1) / 2
    n = max(2, int(math.radians(a1 - a0) * r1 / 0.16))
    m = max(1, int((r1 - r0) / 0.3))
    pts, rows = [], []
    whole = a1 - a0 > 359

    def ring_of(points):
        rows.append(list(range(len(pts), len(pts) + len(points))))
        pts.extend(points)

    def edge(inset, y):
        """Once round the outline, `inset` in from it."""
        out = []
        ra, rb = r0 + inset, r1 - inset
        def at(r, t):
            half = (GAP / 2 + inset) / r
            a = math.radians(a0) + half + (math.radians(a1 - a0) - 2 * half) * t
            return (r * math.sin(a), y, r * math.cos(a))
        out += [at(ra, i / n) for i in range(n + 1)]
        out += [at(ra + (rb - ra) * j / m, 1) for j in range(1, m)]
        out += [at(rb, 1 - i / n) for i in range(n + 1)]
        out += [at(rb + (ra - rb) * j / m, 0) for j in range(1, m)]
        return out

    ring_of(edge(0, bottom))
    ring_of(edge(0, top - bevel))
    ring_of(edge(bevel * 0.3, top - bevel * 0.3))
    ring_of(edge(bevel, top))
    k = len(rows[0])
    faces = [(a[i], a[(i + 1) % k], b[(i + 1) % k], b[i]) for a, b in zip(rows, rows[1:]) for i in range(k)]
    # The top, as a grid so that the wear and the shade have points to sit on.
    grid = []
    last = rows[-1]
    inner = last[:n + 1]
    right = last[n + 1:n + m]
    outer = last[n + m:n + m + n + 1][::-1]
    left = last[n + m + n + 1:][::-1]
    grid.append(inner)
    for j in range(1, m):
        r = r0 + bevel + (r1 - r0 - 2 * bevel) * j / m
        row = [left[j - 1]]
        for i in range(1, n):
            half = (GAP / 2 + bevel) / r
            a = math.radians(a0) + half + (math.radians(a1 - a0) - 2 * half) * i / n
            row.append(len(pts))
            pts.append((r * math.sin(a), top + random.uniform(-0.0012, 0.0012), r * math.cos(a)))
        row.append(right[j - 1])
        grid.append(row)
    grid.append(outer)
    faces += [(a[i], a[i + 1], b[i + 1], b[i]) for a, b in zip(grid, grid[1:]) for i in range(n)]
    p = np.array(pts)
    a = math.radians((a0 + a1) / 2)
    p[:, 1] += tilt * ((p[:, 0] - mid * math.sin(a)) * math.sin(a) + (p[:, 2] - mid * math.cos(a)) * math.cos(a)) * (p[:, 1] > top - 0.02)
    o = make(name, p, faces, skin, color, shine)
    face_out(o)
    crease(o, 50)
    grain(o)
    return o


def grain(o):
    """Every stone is cut from another place."""
    unwrap(o)
    layer = o.data.uv_layers["UVMap"].data
    uv = np.empty(len(layer) * 2)
    layer.foreach_get("uv", uv)
    a = random.uniform(0, 6.28)
    uv = uv.reshape(-1, 2) @ np.array([[math.cos(a), -math.sin(a)], [math.sin(a), math.cos(a)]]) + np.array([random.uniform(0, 9), random.uniform(0, 9)])
    layer.foreach_set("uv", uv.ravel())


def tone(c, much=0.12):
    k, warm = 1 + random.uniform(-much, much), random.uniform(-0.012, 0.012)
    return V(c[0] * k + warm, c[1] * k, c[2] * k - warm)


def build():
    random.seed(5)
    out = []
    # The middle: a disc with two rings and eight rays let into it.
    disc = lathe("Middle", [(0.94, -0.06), (0.94, -0.012), (0.93, -0.002), (0.918, 0), (0.80, 0), (0.795, -0.008), (0.765, -0.008), (0.76, 0), (0.42, 0), (0.415, -0.008), (0.385, -0.008), (0.38, 0), (0.2, 0), (0, 0)], "Plaster", PALE, 0.84, 72)
    unwrap(disc)
    out.append(disc)
    for r in (0.40, 0.78):
        o = lathe("Inlay", [(r + 0.0125, -0.0035), (r - 0.0125, -0.0035)], "Metal", BRONZE, 0.62, 72)
        unwrap(o)
        out.append(o)
    for i in range(8):
        a = i * 45
        t = euler(0, a)
        o = block("Ray", t @ V(0, -0.0012, 0.585), (0.012, 0.002, 0.155), "Metal", BRONZE, 0.62, 0.0008, t, 1)
        unwrap(o)
        out.append(o)
    # Courses of slabs, joints never in line.
    for r0, r1, n, shift in ((0.955, 1.92, 8, 11.0), (1.935, 3.05, 14, 3.0), (3.065, 4.18, 20, 7.5)):
        a = shift
        cuts = [shift + 360 * i / n + (random.uniform(-0.1, 0.1) * 360 / n if i else 0) for i in range(n)]
        cuts.append(cuts[0] + 360)
        for a0, a1 in zip(cuts, cuts[1:]):
            out.append(slab("Slab", r0, r1, a0, a1, random.uniform(-0.002, 0.0015), -0.06, "Plaster", tone(STONE), 0.84 + random.uniform(-0.09, 0.07), random.uniform(0.007, 0.013), random.uniform(-0.0015, 0.0015)))
    # Bronze band, then the kerb.
    band = lathe("Band", [(4.195, -0.03), (4.195, -0.003), (4.2, 0.0015), (4.225, 0.0015), (4.23, -0.002), (4.275, -0.002), (4.28, 0.0015), (4.305, 0.0015), (4.31, -0.003), (4.31, -0.03)][::-1], "Metal", BRONZE, 0.58, 144)
    unwrap(band)
    out.append(band)
    for i in range(48):  # studs in it
        a = math.radians(i * 7.5)
        o = lathe("Stud", [(0.011, -0.002), (0.010, 0.001), (0.006, 0.0035), (0, 0.0042)], "Metal", V(*BRONZE) * 1.15, 0.7, 10, (4.2525 * math.sin(a), 0, 4.2525 * math.cos(a)))
        unwrap(o)
        out.append(o)
    for i in range(24):
        out.append(slab("Border", 4.325, 4.6, i * 15 + 4, i * 15 + 19, random.uniform(-0.002, 0.001), -0.06, "Plaster", tone(PALE, 0.08), 0.8, 0.01))
    for i in range(32):
        out.append(slab("Kerb", 4.61, 4.98, i * 11.25, (i + 1) * 11.25, 0.10 + random.uniform(-0.004, 0.004), -0.5, "Plaster", tone(STONE, 0.1), 0.68, 0.022))
    for i in range(8):
        a = i * 45 + 22.5
        t = euler(0, a)
        at = t @ V(0, 0, 4.795)
        for name, y, half, bevel, color, skin in (("Foot", 0.13, (0.15, 0.035, 0.15), 0.012, STONE, "Plaster"), ("Post", 0.30, (0.105, 0.15, 0.105), 0.02, PALE, "Plaster"), ("Cap", 0.468, (0.13, 0.022, 0.13), 0.01, STONE, "Plaster")):
            o = block(name, at + V(0, y, 0), half, skin, tone(color, 0.06), 0.66, bevel, t, 3)
            grain(o)
            out.append(o)
        o = block("Collar", at + V(0, 0.437, 0), (0.112, 0.008, 0.112), "Metal", BRONZE, 0.62, 0.003, t)
        unwrap(o)
        out.append(o)
        o = lathe("Top", [(0.085, 0), (0.08, 0.012), (0.055, 0.03), (0.02, 0.041), (0, 0.043)], "Plaster", PALE, 0.7, 24, at + V(0, 0.489, 0))
        unwrap(o)
        out.append(o)
    # What shows between the stones, and the side going down into the dark.
    bed = lathe("Bed", [(4.99, -0.9), (4.96, -0.5), (4.96, -0.055), (0, -0.055)], "Plain", (0.09, 0.09, 0.095), 0.2, 72)
    unwrap(bed)
    out.append(bed)
    shade(out, 0.9, 0.12, 24)
    ring = merge("Ring", out)
    return ring
