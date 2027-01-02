"""How far everything is from everywhere near the course: Assets/Resources/BuzzOff/Solid.bytes, or the map's own,, which Sim/Solid.cs reads.

python3 solid.py: all of it, in four processes. What can be flown through (twigs, dust) and what glows isn't in it.
"""
import struct, subprocess, sys, time, zlib
from base import *
from mathutils.bvhtree import BVHTree

CELL, BLOCK, FAR, REACH = 0.125, 8, 0.8, 4.6
LOW = np.array([-3.0, -1.0, -1.0]); COUNT = np.array([95, 43, 31])   # in Unity's axes: x, z, y below
if MAP: LOW = np.floor(LINE.min(0) - REACH - 0.5); COUNT = np.ceil(LINE.max(0) + REACH + 0.5 - LOW).astype(int)


def main():
    t = time.time()
    if len(sys.argv) > 1: return piece(int(sys.argv[1]))
    import house; m = house.build(); v, f = [], []
    for (part, mat), b in m.bins.items():
        if mat in AIRY + ('Glow',): continue
        at_ = len(v); v.extend(b['v']); f.extend([[i + at_ for i in q] for q in b['f']])
    from mathutils.geometry import tessellate_polygon
    tri = []
    for q in f:  # shapes with a bay in them have to be cut up with care: a doorway is one
        if len(q) == 3: tri.append(tuple(q))
        elif len(q) == 4: tri += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
        else: tri += [(q[i], q[j], q[k]) for i, j, k in tessellate_polygon([[Vector(v[n]) for n in q]])]
    p = np.array(v, np.float32); p = np.stack([-p[:, 0], p[:, 2], -p[:, 1]], 1)   # out of Blender's axes, into Unity's (x, up, north)
    # Only triangles near the way: cheaper to look through.
    way = LINE[:, [0, 2, 1]]; from scipy.spatial import cKDTree; tree = cKDTree(way); tri = np.array(tri, np.int64)
    a, b, c = p[tri[:, 0]], p[tri[:, 1]], p[tri[:, 2]]; mid = (a + b + c) / 3; r = np.sqrt(np.maximum(np.maximum(((a - mid) ** 2).sum(1), ((b - mid) ** 2).sum(1)), ((c - mid) ** 2).sum(1)))
    keep = tree.query(mid)[0] < REACH + r + 2; tri = tri[keep]; print(len(tri), 'of', len(keep), 'triangles near the way')
    # Blocks in reach of the course.
    g = np.stack(np.meshgrid(*[np.arange(n) for n in (COUNT[0], COUNT[2], COUNT[1])], indexing='ij'), -1).reshape(-1, 3); centre = LOW[[0, 2, 1]] + (g + 0.5) * CELL * BLOCK
    g = g[tree.query(centre)[0] < REACH]
    np.savez(os.path.join(WORK, 'solid_in.npz'), p=p, tri=tri, g=g)
    runs = [subprocess.Popen([sys.executable, __file__, str(i)], cwd=HERE) for i in range(4)]
    if any([q.wait() for q in runs]): sys.exit('went wrong')
    n = (int(COUNT[0]), int(COUNT[2]), int(COUNT[1])); index = np.zeros(n[0] * n[1] * n[2], np.uint16); data = []; k = 0
    for i in range(4):
        z = np.load(os.path.join(WORK, f'solid_{i}.npz'))
        for q, d in zip(z['g'], z['d']): k += 1; index[(q[2] * n[1] + q[1]) * n[0] + q[0]] = k; data.append(d.tobytes())
    raw = struct.pack('<4f4i', *LOW[[0, 2, 1]], CELL, *n, k) + index.tobytes() + b''.join(data); z = zlib.compressobj(9, zlib.DEFLATED, -15); out = z.compress(raw) + z.flush()
    open(os.path.join(OWN, 'Solid.bytes'), 'wb').write(out); print(k, 'blocks,', len(out) // 1024, 'KB', f'{time.time() - t:.0f}s')


def piece(i):
    z = np.load(os.path.join(WORK, 'solid_in.npz')); p, tri, g = z['p'], z['tri'], z['g'][i::4]; used, back = np.unique(tri, return_inverse=True)
    bvh = BVHTree.FromPolygons([tuple(q) for q in p[used].tolist()], back.reshape(-1, 3).tolist(), all_triangles=True); find = bvh.find_nearest
    s = CELL * BLOCK; low = LOW[[0, 2, 1]]; half = s * math.sqrt(3) / 2; G, D = [], []; o = np.arange(BLOCK) * CELL
    for q in g:
        c = low + (q + 0.5) * s; hit = find(Vector(c), FAR + half + 0.01)
        if hit[0] is None: continue
        a = low + q * s; d = np.empty(512); k = 0
        for z_ in o:
            for y_ in o:
                for x_ in o: h = find((a[0] + x_, a[1] + y_, a[2] + z_), FAR); d[k] = FAR if h[3] is None else h[3]; k += 1
        if d.min() >= FAR: continue
        G.append(q); D.append(np.round(np.clip(d / FAR, 0, 1) * 255).astype(np.uint8))
    np.savez(os.path.join(WORK, f'solid_{i}.npz'), g=np.array(G), d=np.array(D))


main()
