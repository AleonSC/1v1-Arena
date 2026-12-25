"""The cube in pieces: a corner, an edge, and the core with the six middles that never come off. Sizes are the game's: Rules.Unit.

A piece's stickers look along the game's +x, +y and +z (an edge has no third), in that order: Puzzle.cs counts them that way. What a
vertex takes its colour from is in its alpha: 0 its own, 0.25, 0.5 and 0.75 the first, second and third sticker's.
"""
from base import *

BIG = UNIT * 0.985
AXES = [Vector((-1, 0, 0)), Vector((0, 0, 1)), Vector((0, -1, 0))]  # the game's +x, +y, +z
MARK = (0.25, 0.5, 0.75)


def body(m, bevel=0.0052, size=(BIG, BIG, BIG), c=(0, 0, 0), col=BLACK):
    m.box(c, size, 'Cube', col, bevel=bevel, seg=3, smooth=80, alpha=0.0)


def sticker(m, way, col, alpha, out=BIG / 2, wide=0.0405, r=0.0065, c=Vector((0, 0, 0))):
    """A rounded square, a hair above the plastic."""
    h = wide / 2; pts = []
    for cx, cy, s in ((h - r, h - r, 0), (-h + r, h - r, 90), (-h + r, -h + r, 180), (h - r, -h + r, 270)):
        pts += [(cx + r * math.cos(math.radians(s + 18 * i)), cy + r * math.sin(math.radians(s + 18 * i))) for i in range(6)]
    q = way.to_track_quat('Z', 'Y').to_matrix().to_4x4()
    m.slab(pts, 0.0016, 'Cube', col, Matrix.Translation(c + way * (out - 0.0007)) @ q, bevel=0.0006, alpha=alpha, smooth=60)


def Corner():
    m = Model('Corner'); body(m)
    for i in range(3): sticker(m, AXES[i], '#ffffff', MARK[i])
    # The foot that holds it in the cube, seen when it lies there on its own.
    foot(m, -(AXES[0] + AXES[1] + AXES[2]).normalized())
    return m


def Edge():
    m = Model('Edge'); body(m)
    for i in range(2): sticker(m, AXES[i], '#ffffff', MARK[i])
    foot(m, -(AXES[0] + AXES[1]).normalized())
    return m


def foot(m, way):
    """Sunk into the corner that never shows a sticker: a lighter grey, so that broken off looks broken off."""
    m.ball(tuple(way * BIG * 0.52), 0.0125, 'Cube', '#3a3d45', seg=14, alpha=0.0)


def Core():
    m = Model('Core')
    m.part = 'Axle'
    m.ball((0, 0, 0), 0.021, 'Cube', '#50545e', seg=20, alpha=0.0)
    for f in range(6):
        way = AXES[f // 2] * (1 if f % 2 == 0 else -1)
        q = way.to_track_quat('Z', 'Y').to_matrix().to_4x4()
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.0085, radius2=0.0085, depth=UNIT)
        m.add(bm, 'Cube', '#50545e', Matrix.Translation(way * UNIT * 0.5) @ q, alpha=0.0)
        deep = 0.019
        m.part = f'Cap{f}'  # each can turn with its layer
        m.add(boxed((BIG, BIG, deep), 0.0045), 'Cube', BLACK, Matrix.Translation(way * (UNIT + BIG / 2 - deep / 2)) @ q, smooth=80, alpha=0.0)
        sticker(m, way, STICKERS[f], 0.0, out=UNIT + BIG / 2)
        m.part = 'Axle'
    return m


def boxed(size, bevel):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=3, affect='EDGES', profile=0.5)
    return bm


MODELS = {'Corner': Corner, 'Edge': Edge, 'Core': Core}
if __name__ == '__main__':
    for name, make in MODELS.items():
        kit.clear(); m = make(); root, made = m.objects(); kit.export(name, [root] + made)
        print(name, m.faces(), 'triangles', os.path.getsize(os.path.join(OUT, name + '.fbx')) >> 10, 'KB')
