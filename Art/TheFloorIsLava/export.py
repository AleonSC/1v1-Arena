"""Makes the lava and every model that moves, one FBX each, in Assets/Resources/TheFloorIsLava:

    python3 export.py            all of them
    python3 export.py Fan Plane  only these

The house itself, with its lighting, is made by light.py.
"""
import toys
from toys import *
import house


def Spout():
    """What a geyser throws up: 2.7 m, and wider at the foot, with a round head. uv is metres round it and up."""
    m = Model('Spout'); bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); n, rows, g = 28, 40, []
    for j in range(rows + 1):
        t = j / rows; r = (0.19 + 0.26 * (1 - t) ** 3 + 0.14 * t ** 2) * math.sqrt(max(0.0, 1 - max(0.0, (t - 0.86) / 0.14) ** 2))
        g.append([bm.verts.new((r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), 2.7 * t)) for i in range(n)])
    for j in range(rows):
        for i in range(n):
            f = bm.faces.new((g[j][i], g[j][(i + 1) % n], g[j + 1][(i + 1) % n], g[j + 1][i]))
            for l, uv in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))): l[lay].uv = (uv[0] / n * 2.38, uv[1] / rows * 2.7)
    m.add(bm, 'Glow', (1, 0, 0), smooth=80, uv='own', part='Spout'); return m


ALL = {f.__name__: f for f in toys.MOVING + [house.Lava, Spout]}


def one(name):
    kit.clear(); root, meshes = ALL[name]().objects(); root.name = name
    kit.export(name, [root] + meshes)
    print(f'{name:12} {sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons):6} triangles  {os.path.getsize(os.path.join(OUT, name + ".fbx")) >> 10:5} KB  {len(meshes)} meshes: {", ".join(sorted(o.name for o in meshes))}', flush=True)


if __name__ == '__main__':
    for n in sys.argv[1:] or ALL: one(n)
