"""The giant's right hand, lying flat: the middle of a slap is at (0, 0, 0) and the fingers point ahead. One skin for all of it.
TownHand.cs bends it: a vertex's first uv says which finger it is part of (0 palm, 1 thumb to 5 little finger) and how far along (0 at the
knuckle, 1 and 2 at the joints, 3 at the tip). JOINTS is there too: change both."""
from bench import *

# Where every finger starts, bends and ends, in the game's axes: x to the right, y up, z ahead. The thumb of a right hand is on the left.
JOINTS = {
    1: [(-1.75, 0.80, -2.35), (-2.45, 0.78, -1.35), (-2.80, 0.74, -0.40), (-2.90, 0.70, 0.45)],
    2: [(-1.55, 0.92, 0.30), (-1.72, 0.86, 1.62), (-1.82, 0.76, 2.56), (-1.88, 0.68, 3.34)],
    3: [(-0.50, 0.96, 0.52), (-0.54, 0.90, 1.95), (-0.56, 0.80, 2.98), (-0.57, 0.70, 3.80)],
    4: [(0.58, 0.92, 0.36), (0.66, 0.86, 1.68), (0.72, 0.76, 2.62), (0.75, 0.68, 3.40)],
    5: [(1.58, 0.84, -0.12), (1.78, 0.78, 0.92), (1.90, 0.70, 1.68), (1.98, 0.62, 2.36)],
}
THICK = {1: (0.82, 0.72, 0.64, 0.50), 2: (0.70, 0.62, 0.55, 0.45), 3: (0.72, 0.65, 0.57, 0.46), 4: (0.69, 0.60, 0.53, 0.44), 5: (0.60, 0.52, 0.46, 0.38)}


def bend_of(v):
    """Which finger a spot belongs to, and how far along it is."""
    best, out = 1e9, (0.0, 0.0)
    for k, js in JOINTS.items():
        p = [G(*j) for j in js]
        for i in range(3):
            d = p[i + 1] - p[i]
            t = (v - p[i]).dot(d) / d.dot(d)
            if i == 0: t = max(-0.6, t)
            else: t = max(0.0, t)
            if i < 2: t = min(1.0, t)
            q = p[i] + d * min(1.0, t)
            far = (v - q).length - THICK[k][i] * (1.0 if t > 0 else 1.0 + t)
            if far < best:
                best, out = far, (float(k), i + min(t, 1.2))
    return out if out[1] > -0.45 else (0.0, 0.0)


def hand():
    p = Piece('Hand')
    p.part = 'Skin'
    s = [(G(0, 0.95, -1.5), (2.15, 2.2, 0.78)), (G(-1.0, 0.85, -2.1), (1.25, 1.5, 0.80)), (G(1.05, 0.85, -2.0), (1.2, 1.7, 0.78)), (G(0, 1.0, 0.0), (2.1, 0.9, 0.72)),
         (G(0, 1.1, -3.2), G(0, 1.35, -6.4), 1.12, 1.28), (G(0.35, 1.1, -3.2), G(0.2, 1.35, -6.4), 1.05, 1.2), (G(-0.35, 1.1, -3.2), G(-0.2, 1.35, -6.4), 1.05, 1.2)]
    for k, js in JOINTS.items():
        r = THICK[k]
        for i in range(3): s.append((G(*js[i]), G(*js[i + 1]), r[i], r[i + 1]))
        if k > 1: s.append((G(js[0][0] * 0.82, 0.95, -1.6), G(*js[0]), 0.62, r[0] * 1.02))
    me = kit.melt(s, 0.13, 7, 3600)

    def paint(v):
        k, a = bend_of(v)
        c = (0.93, 0.93, 0.93)
        red = 0.0
        if k > 0:
            red = 0.45 * max(0.0, 1 - abs(a - round(a)) * 5) * (1.0 if 0.5 < a < 2.5 else 0.6) + (0.4 if a > 2.6 else 0)
        if v.z < 0.5: red = max(red, 0.35)
        return mix(c, (0.96, 0.74, 0.70), red * 0.6 + 0.08 * rough(v, 0.7, 2))
    bm = bmesh.new(); bm.from_mesh(me)
    lay = bm.loops.layers.uv.new('uv')
    for f in bm.faces:
        for l in f.loops: l[lay].uv = bend_of(l.vert.co)
    p.add(bm, 'Skin', paint, smooth=80, uv='own')
    # Nails.
    for k, js in JOINTS.items():
        a, b = G(*js[2]), G(*js[3])
        d = (b - a).normalized()
        c = b - d * 0.02 + Vector((0, 0, THICK[k][3] * 0.86))
        q = Matrix.Translation(c) @ d.to_track_quat('-Y', 'Z').to_matrix().to_4x4() @ kit.turn(16, 0, 0)
        w = THICK[k][3]
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=12, v_segments=8, radius=1)
        bmesh.ops.scale(bm, vec=(w * 0.66, w * 0.82, 0.12), verts=bm.verts)
        lay = bm.loops.layers.uv.new('uv')
        for f in bm.faces:
            for l in f.loops: l[lay].uv = (float(k), 2.8)
        p.add(bm, 'Skin', (1.0, 0.93, 0.90), q, smooth=80, uv='own', gloss=0.7)
    # The sleeve: a cuff at the wrist, and an arm one unit long that the game stretches as far as it has to go.
    p.part = 'Cuff'
    p.pivots['Cuff'] = tuple(G(0, 1.3, -5.6))
    p.lathe([(1.45, -0.05), (1.62, -0.1), (1.72, 0.1), (1.74, 1.0), (1.66, 1.12), (1.75, 1.3), (1.9, 1.9), (1.95, 2.6)], 'Cloth', '#ff00ff', c=G(0, 1.3, -5.6), rot=(-90, 0, 0), seg=30, caps=False, wave=lambda a, t: 1 + 0.03 * math.sin(a * 5) * (t > 0.4), smooth=50)
    p.part = 'Sleeve'
    p.lathe([(1.95, 0.0), (2.06, 0.12), (1.98, 0.2), (2.16, 0.33), (2.1, 0.42), (2.3, 0.55), (2.24, 0.66), (2.5, 0.8), (2.6, 1.0)], 'Cloth', '#ff00ff', rot=(-90, 0, 0), seg=30, caps=False, wave=lambda a, t: 1 + 0.03 * math.sin(a * 4 + t * 9), smooth=60)
    for part in ('Skin', 'Cuff'): p.bake(rays=20, reach=1.2, strong=0.6, floor=0.35, only=(part,))
    return p


if __name__ == '__main__':
    kit.clear()
    p = hand()
    print(p.faces())
    from things import painted
    out = Piece('Row')
    q = Piece('x'); painted(p, 'Skin', '#ffffff', '#ffffff', q, Matrix.Identity(4), 'Skin')
    for (_, mat), b in q.bins.items(): b['c'] = [(c[0] * 0.93, c[1] * 0.72, c[2] * 0.56, c[3]) for c in b['c']]
    out.merge(q, Matrix.Identity(4), part='Row')
    for part in ('Cuff',): painted(p, part, '#3b76c4', '#ffffff', out, Matrix.Identity(4), 'Row')
    two = Piece('two')
    two.merge(out, Matrix.Translation((-5, 0, 0)), part='Row'); two.merge(out, Matrix.Translation((5, 0, 3)) @ kit.turn(180, 0, 0), part='Row')
    two.box((0, 0, -0.1), (60, 40, 0.2), 'Plaster', '#cfc7b8')
    look([two], 'hand', (0, 13, 12), (0, -1, 0.5), 50, (800, 500), 8)
