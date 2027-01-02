"""Where the way is too tight, and what is in it: python3 gaps.py [0.5]. Quicker than solid.py and the tests; what moves isn't looked at."""
import sys
from base import *
from mathutils.bvhtree import BVHTree
import house

room = float(sys.argv[1]) if len(sys.argv) > 1 else 0.5
m = house.build(); v, f, who = [], [], []
for (part, mat), b in m.bins.items():
    if mat in AIRY + ('Glow',): continue
    n = len(v); v.extend(b['v']); f.extend([[i + n for i in q] for q in b['f']]); who += [(part, mat)] * len(b['f'])
bvh = BVHTree.FromPolygons([tuple(q) for q in v], f); found = {}
for s in np.arange(0, len(LINE) / 4 - 0.1, 0.1):
    c = spot(s)[0]; hit = bvh.find_nearest(AROUND @ c, room)
    if hit[2] is not None: found.setdefault(who[hit[2]], []).append((s, hit[3], tuple(round(q, 1) for q in AROUND @ hit[0])))
for k, q in sorted(found.items(), key=lambda i: i[1][0][0]): d = min(q, key=lambda i: i[1]); print(f'{k[0]:11}{k[1]:8} from {q[0][0]:.1f} to {q[-1][0]:.1f}, closest {d[1]:.2f} at {d[0]:.1f}: {d[2]}')
