"""Where things can be hidden: flat enough, room enough, and to be seen from some sides but not from all of them."""
import math
import numpy as np
import bpy  # noqa: F401  (brings mathutils)
from mathutils import Vector
from mathutils.bvhtree import BVHTree

WIDE, TALL = 0.27, 0.72       # the room a thing needs
SIDES, TILTS = 24, (24, 40, 58)
APART, MOST = 0.62, 190


def whole(meshes, rows):
    t = []
    for m, x, y, z, yaw, k in rows:
        a = math.radians(yaw); c, s = math.cos(a), math.sin(a)
        t.append(meshes[m][1] @ np.array(((c, 0, s), (0, 1, 0), (-s, 0, c))).T * k + (x, y, z))
    v = np.concatenate(t).reshape(-1, 3)
    return BVHTree.FromPolygons(v.tolist(), np.arange(len(v)).reshape(-1, 3).tolist())


def find(meshes, rows):
    tree = whole(meshes, rows); down = Vector((0, -1, 0))
    dice = np.random.default_rng(7)

    def floors(x, z):
        """Every surface under the open sky or a roof there, from above."""
        y, got = 9.0, []
        while len(got) < 8:
            at, n, _, _ = tree.ray_cast(Vector((x, y, z)), down, 12)
            if at is None: break
            if n.y > 0.85 or n.y < -0.85: got.append(at.y)
            y = at.y - 0.004
        return got
    around = [(math.sin(a) * r, math.cos(a) * r) for r, k in ((WIDE * 0.55, 4), (WIDE, 8)) for a in np.arange(k) * 2 * math.pi / k]
    ways = [[Vector((math.sin(a) * math.cos(e), math.sin(e), math.cos(a) * math.cos(e))) for e in np.radians(TILTS)] for a in np.arange(SIDES) * 2 * math.pi / SIDES]
    found = []
    step = 0.17
    for gx in np.arange(-8, 8.01, step):
        for gz in np.arange(-8, 8.01, step):
            x, z = gx + dice.uniform(-0.07, 0.07), gz + dice.uniform(-0.07, 0.07)
            if math.hypot(x, z) > 7.75: continue
            for y in floors(x, z):
                if y < -0.4: continue
                # Level all round
                bad = 0
                for ox, oz in around:
                    at, n, _, _ = tree.ray_cast(Vector((x + ox, y + 0.10, z + oz)), down, 0.2)
                    if at is None or abs(at.y - y) > 0.06: bad += 1
                if bad: continue
                # Nothing in the way of it
                if tree.ray_cast(Vector((x, y + 0.02, z)), Vector((0, 1, 0)), TALL)[0] is not None: continue
                if any(tree.ray_cast(Vector((x, y + h, z)), Vector((ox, 0, oz)).normalized(), WIDE)[0] is not None for ox, oz in around[4:] for h in (0.12, 0.38, 0.6)): continue
                # From how many sides it shows
                sides, share = 0, []
                for i, side in enumerate(ways):
                    best = 0
                    a = 2 * math.pi * i / SIDES; rx, rz = math.cos(a) * 0.2, -math.sin(a) * 0.2
                    for w in side:
                        seen = sum(tree.ray_cast(Vector((x + dx, y + dy, z + dz)) + w * 0.02, w, 30)[0] is None for dx, dy, dz in ((0, 0.12, 0), (0, 0.34, 0), (0, 0.56, 0), (rx, 0.3, rz), (-rx, 0.3, -rz)))
                        best += seen
                    share.append(best / 15)
                    if best >= 7: sides |= 1 << i
                k = bin(sides).count('1')
                if k < 4: continue
                # Best is hidden from half of the sides or more
                found.append((x, y, z, sides, abs(k / SIDES - 0.42) + dice.uniform(0, 0.12)))
    found.sort(key=lambda f: f[4])
    kept = []
    for f in found:
        if all((f[0] - g[0]) ** 2 + (f[2] - g[2]) ** 2 + 0.3 * (f[1] - g[1]) ** 2 > APART ** 2 for g in kept): kept.append(f)
        if len(kept) >= MOST: break
    share = [bin(f[3]).count('1') for f in kept]
    print(len(found), 'places, kept', len(kept), 'seen from', np.percentile(share, (0, 25, 50, 75, 100)), 'of', SIDES, 'sides')
    return np.array([f[:4] for f in kept], float)
