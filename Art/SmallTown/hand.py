"""The giant's right hand, lying flat, and the arm it's on, straight out behind it: the middle of a slap is at (0, 0, 0) and the fingers
point ahead. One skin for all of it, and two sleeves to go over it: Long, and Short for a T-shirt.
TownHand.cs bends it: a vertex's first uv says which finger it is part of (0 palm, 1 thumb to 5 little finger) and how far along (0 at the
knuckle, 1 and 2 at the joints, 3 at the tip). On the arm it says 6 and a bit (how far round it), and how far from the hand.
JOINTS and the arm's own numbers are there too: change both."""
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

# The arm: where it leaves the palm, how high its middle is, and how far from there wrist, elbow and shoulder are.
ARM, HIGH, WRIST, ELBOW, SHOULDER = -3.6, 1.25, 2.2, 18.4, 36.9
CUT = 0.6  # up to here it is one with the hand, from here on it's made of rings
FLESH = [(2.4, 1.44, 1.16), (4.0, 1.46, 1.24), (7.0, 1.68, 1.54), (10.0, 1.93, 1.82), (13.0, 2.03, 1.95), (16.0, 1.97, 1.92), (18.4, 1.98, 2.0), (20.5, 2.05, 2.05), (24.0, 2.33, 2.33),
         (28.0, 2.6, 2.6), (32.0, 2.8, 2.8), (36.9, 3.0, 3.0), (38.9, 2.4, 2.4)]  # how far along, half as wide, half as high


def rings_at(*spans):
    """Where rings go: (from, to, how far apart), one after the other."""
    out = []
    for a, b, gap in spans:
        n = max(1, round((b - a) / gap))
        out += [a + (b - a) * i / n for i in range(n)]
    return out + [spans[-1][1]]


def round_arm(a, d, wide, high):
    """A spot on something round the arm: at angle a, d from the hand."""
    return G(wide * math.cos(a), HIGH + high * math.sin(a), ARM - d)


def grow(bm, last, rows, spot):
    """Rings on, one after another, from an open edge: `last`, its vertices all the way round. spot(row, i): where they go. Returns the last ring."""
    n = len(last)
    for row in rows:
        ring = [bm.verts.new(spot(row, i)) for i in range(n)]
        for i in range(n): bm.faces.new((last[i], last[(i + 1) % n], ring[(i + 1) % n], ring[i]))
        last = ring
    return last


def bend_of(v):
    """Which finger a spot belongs to, and how far along it is."""
    if -v.y < ARM: return 6.0, ARM + v.y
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


def flesh(me):
    """The rest of the arm, onto the hand: its wrist is cut open and goes on as rings."""
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=0.15, plane_co=G(0, 0, ARM - CUT), plane_no=G(0, 0, -1), use_snap_center=True, clear_outer=True)
    bmesh.ops.remove_doubles(bm, verts=[v for v in bm.verts if v.is_boundary], dist=0.12)
    mid = G(0, HIGH, ARM - CUT)
    turned = lambda v: math.atan2(v.co.z - mid.z, mid.x - v.co.x)
    edge = sorted((v for v in bm.verts if v.is_boundary), key=turned)
    angle, own = [turned(v) for v in edge], [(v.co - mid).length for v in edge]
    ds = rings_at((CUT + 0.45, 6.0, 0.45), (6.0, 13.0, 1.2), (13.0, 24.0, 0.8), (24.0, 38.9, 1.8))
    at_, wide, high = zip(*FLESH)

    def spot(row, i):
        d = ds[row]
        t = min(1.0, (d - CUT) / 4.0); t = t * t * (3 - 2 * t)  # from the hand's own shape to the arm's, its corners evenly spread
        a = angle[i] * (1 - t) + (angle[0] + 2 * math.pi * i / len(edge)) * t
        v = round_arm(a, d, float(np.interp(d, at_, wide)), float(np.interp(d, at_, high)))
        out = Vector((v.x - mid.x, 0, v.z - mid.z))
        out *= (own[i] * (1 - t) + out.length * t) / out.length
        return Vector((mid.x + out.x, v.y, mid.z + out.z))
    bm.faces.new(grow(bm, edge, range(len(ds)), spot))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bm.normal_update()
    return bm


def sleeve(p, part, rows, trim, seg=30, folds=0.0):
    """Cloth round the arm. rows: (how far along, half as wide, half as high), from the hem inwards. trim: from which row to which it has the other colour."""
    bm = bmesh.new()
    lay = bm.loops.layers.uv.new('uv')

    def spot(row, i):
        a, (d, w, h) = 2 * math.pi * i / seg, rows[row]
        f = 1 + folds * (0.6 * math.sin(a * 3 + d * 1.1) + 0.4 * math.sin(a * 5 - d * 1.9)) * (row > 5) * (0.35 + 0.65 * math.exp(-((d - ELBOW) / 5) ** 2))
        return round_arm(a, d, w * f, h * f)
    last = grow(bm, [bm.verts.new(spot(0, i)) for i in range(seg)], range(1, len(rows)), spot)
    bm.faces.new(last)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    for f in bm.faces:
        a = [math.atan2(l.vert.co.z - HIGH, -l.vert.co.x) % (2 * math.pi) for l in f.loops]
        if max(a) - min(a) > math.pi: a = [q + 2 * math.pi if q < math.pi else q for q in a]  # across the seam
        for l, q in zip(f.loops, a): l[lay].uv = (6.0 + min(q / (2 * math.pi), 1.0), ARM + l.vert.co.y)
    low, top = rows[trim[0]][0] - 0.01, rows[trim[1]][0] + 0.01
    trimmed = lambda f: all(low <= ARM + v.co.y <= top for v in f.verts)
    for col, other in (('#ff00ff', False), ('#00ffff', True)):  # two pieces: a colour that ran into the next would be neither
        half = bm.copy()
        bmesh.ops.delete(half, geom=[f for f in half.faces if trimmed(f) != other], context='FACES')
        p.add(half, 'Cloth', col, smooth=70, uv='own', part=part)
    bm.free()


def hand(arm=True):
    """arm: with all of the arm and its sleeves, and without only a wrist."""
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
        if k == 6: red = 0.3 * math.exp(-((a - ELBOW) / 2.2) ** 2)
        elif k > 0:
            red = 0.45 * max(0.0, 1 - abs(a - round(a)) * 5) * (1.0 if 0.5 < a < 2.5 else 0.6) + (0.4 if a > 2.6 else 0)
        if v.z < 0.5: red = max(red, 0.35 * min(1.0, max(0.0, 1 - (v.y - 3.0) / 2)))
        return mix(c, (0.96, 0.74, 0.70), red * 0.6 + 0.08 * rough(v, 0.7, 2))
    if arm: bm = flesh(me)
    else: bm = bmesh.new(); bm.from_mesh(me)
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
    p.bake(rays=20, reach=1.2, strong=0.6, floor=0.35)
    if not arm: return p
    # Hems are turned in, so that nobody looks up a sleeve.
    long, short = Piece('Long'), Piece('Short')
    sleeve(long, 'Long', [(5.6, 1.62, 1.46), (4.3, 1.62, 1.44), (3.75, 1.72, 1.54), (3.7, 1.86, 1.68), (3.9, 1.97, 1.78), (5.9, 2.02, 1.86), (6.15, 1.96, 1.82), (6.5, 2.12, 2.0)]
           + [(d, *(float(np.interp(d, (6.5, 9.0, 13.0, 18.4, 24.0, 30.0, 36.9), q)) for q in ((2.12, 2.5, 2.75, 2.8, 3.1, 3.6, 4.7), (2.0, 2.4, 2.7, 2.8, 3.1, 3.6, 4.7)))) for d in rings_at((7.2, 13.0, 1.0), (13.0, 24.0, 0.8), (24.0, 36.9, 1.8))]
           + [(38.6, 4.5, 4.5), (40.2, 3.6, 3.6), (41.2, 1.8, 1.8)], trim=(3, 6), folds=0.05)
    sleeve(short, 'Short', [(27.4, 2.75, 2.75), (25.9, 2.95, 2.95), (25.1, 3.3, 3.3), (24.9, 3.62, 3.62), (25.1, 3.78, 3.78), (26.5, 3.86, 3.86), (26.8, 3.78, 3.78), (28.6, 3.95, 3.95), (30.6, 4.12, 4.12), (32.8, 4.35, 4.35),
                             (35.0, 4.58, 4.58), (36.9, 4.7, 4.7), (38.6, 4.5, 4.5), (40.2, 3.6, 3.6), (41.2, 1.8, 1.8)], trim=(3, 6), folds=0.03)
    for q in (long, short):
        q.bake(rays=20, reach=1.2, strong=0.6, floor=0.35)
        p.merge(q, Matrix.Identity(4))
    return p


if __name__ == '__main__':
    kit.clear()
    p = hand()
    print(p.faces())
    from things import painted
    out = Piece('Row')
    for i, sleeve_ in enumerate(('Long', 'Short')):
        q = Piece('x'); painted(p, 'Skin', '#ffffff', '#ffffff', q, Matrix.Identity(4), 'Skin')
        for (_, mat), b in q.bins.items(): b['c'] = [(c[0] * 0.93, c[1] * 0.72, c[2] * 0.56, c[3]) for c in b['c']]
        painted(p, sleeve_, '#3b76c4', '#ffffff', q, Matrix.Identity(4), 'Skin')
        out.merge(q, Matrix.Translation((i * 11 - 5.5, 0, 0)), part='Row')
    two = Piece('two')
    two.merge(out, Matrix.Translation((0, -14, 0.5)), part='Row')
    two.box((0, 0, -0.1), (90, 90, 0.2), 'Plaster', '#cfc7b8')
    look([two], 'hand', (0, -30, 38), (0, -5, 0.5), 50, (900, 800), 8)
