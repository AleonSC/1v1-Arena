"""The briefcase, with everything that can be in it, and the moth.

    python3 case.py         Case.fbx and Moth.fbx
    python3 case.py look    pictures of them, in the work folder

The case hangs from its handle: that's up, and the lid is in front. BridgeView.cs turns the lid round its lower edge.
"""
from base import *

HIDE, EDGE, BRASS, VELVET = '#6e3f22', '#4a2814', '#d8a83c', '#8c1f2c'
SPLIT = -(DEEP - 0.05)  # where the lid meets the bottom: the whole of it is 0.10 deep, with its middle at 0


def rounded(w, h, r, n=5):
    pts = []
    for cx, cy, s in ((w - r, h - r, 0), (-w + r, h - r, 90), (-w + r, -h + r, 180), (w - r, -h + r, 270)):
        pts += [(cx + r * math.cos(math.radians(s + 90 * i / n)), cy + r * math.sin(math.radians(s + 90 * i / n))) for i in range(n + 1)]
    return pts


def shell(m, deep, mat, col, inside, thick=0.008):
    """A tray that is open at the front (-y), with its opening at y = 0."""
    out, inn = rounded(WIDE, HIGH, 0.020), rounded(WIDE - thick, HIGH - thick, 0.014)
    n = len(out)
    rings = [[(x * 0.985, deep, z * 0.98) for x, z in out], [(x, deep - 0.005, z) for x, z in out], [(x, 0, z) for x, z in out]]
    bm = bmesh.new(); vs = [[bm.verts.new(p) for p in r] for r in rings]
    bm.faces.new(vs[0])
    for a, b in zip(vs, vs[1:]):
        for i in range(n): bm.faces.new((a[i], b[i], b[(i + 1) % n], a[(i + 1) % n]))
    rim = [bm.verts.new((x, 0, z)) for x, z in inn]
    for i in range(n): bm.faces.new((vs[-1][i], rim[i], rim[(i + 1) % n], vs[-1][(i + 1) % n]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    m.add(bm, mat, col, smooth=50)
    bm = bmesh.new(); a = [bm.verts.new((x, 0, z)) for x, z in inn]; b = [bm.verts.new((x, deep - thick, z)) for x, z in inn]
    for i in range(n): bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    f = bm.faces.new(b)
    bm.normal_update()
    if f.normal.y > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    m.add(bm, 'Cloth', inside, smooth=30)


def Case():
    m = Model('Case')
    flip = Matrix.Diagonal((1, -1, 1, 1))
    m.part = 'Base'; m.place = move(0, SPLIT, 0)
    shell(m, DEEP, 'Leather', HIDE, VELVET)
    for x in (-1, 1):
        for z in (-1, 1): m.box((x * (WIDE - 0.016), DEEP * 0.5, z * (HIGH - 0.016)), (0.036, DEEP * 0.8, 0.036), 'Steel', BRASS, bevel=0.007)
    # A handle with its two feet, the stitching round it, and the hooks that the latches grip.
    m.tube([(-0.055, 0.020, HIGH), (-0.050, 0.020, HIGH + 0.027), (-0.028, 0.020, HIGH + 0.035), (0.028, 0.020, HIGH + 0.035), (0.050, 0.020, HIGH + 0.027), (0.055, 0.020, HIGH)], 0.0085, 'Leather', EDGE, seg=10, smooth_path=4)
    for x in (-1, 1): m.box((x * 0.055, 0.020, HIGH + 0.002), (0.026, 0.026, 0.010), 'Steel', BRASS, bevel=0.003)
    m.part = 'Lid'
    m.merge(tray(LID), flip, part='Lid')
    for x in (-1, 1):
        for z in (-1, 1): m.box((x * (WIDE - 0.016), -LID * 0.5, z * (HIGH - 0.016)), (0.036, LID * 0.8, 0.036), 'Steel', BRASS, bevel=0.007)
        m.box((x * 0.100, -0.014, HIGH + 0.003), (0.034, 0.024, 0.009), 'Steel', BRASS, bevel=0.003); m.box((x * 0.100, -0.032, HIGH - 0.006), (0.022, 0.010, 0.020), 'Steel', BRASS, bevel=0.003)
    # Two straps on the outside, that go all round.
    for x in (-1, 1): m.box((x * 0.100, -LID - 0.0005, -0.006), (0.024, 0.004, HIGH * 2 - 0.024), 'Leather', EDGE, bevel=0.0015)
    m.part = 'Base'
    for x in (-1, 1): m.box((x * 0.100, DEEP + 0.0005, 0), (0.024, 0.004, HIGH * 2 - 0.014), 'Leather', EDGE, bevel=0.0015)
    # Whose it was: a tag in their colour, on a string from the handle.
    m.part = 'Tag'
    m.tube([(0.050, 0.020, HIGH + 0.022), (0.062, 0.036, HIGH + 0.008), (0.066, DEEP + 0.010, HIGH - 0.018)], 0.0016, 'Cloth', '#d9cfb4', seg=5, smooth_path=4)
    m.box((0.068, DEEP + 0.008, HIGH - 0.052), (0.040, 0.004, 0.066), 'Paint', '#ffffff', bevel=0.0015, rot=(0, 5, 0), alpha=1.0)
    m.box((0.068, DEEP + 0.0105, HIGH - 0.056), (0.026, 0.002, 0.030), 'Paint', '#f4efe2', bevel=0.0005, rot=(0, 5, 0))
    # Full: gold bars on a bed that shines between them.
    m.part = 'Gold'
    m.box((0, DEEP - 0.016, 0), (WIDE * 2 - 0.030, 0.004, HIGH * 2 - 0.030), 'Glow', '#ffb02a')
    dice = np.random.RandomState(4)
    for layer, (cols, rows) in enumerate(((5, 3), (3, 2))):
        for i in range(cols):
            for j in range(rows):
                w, h, d = 0.060, 0.066, 0.022
                x, z = (i - (cols - 1) / 2) * (w + 0.004), (j - (rows - 1) / 2) * (h + 0.005)
                q = move(x + dice.uniform(-1, 1) * 0.001, DEEP - 0.020 - layer * d, z) @ turn(0, dice.uniform(-2.5, 2.5) * (1 + 2 * layer), 0) @ turn(90, 0, 0)
                bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.translate(bm, vec=(0, 0, 0.5), verts=bm.verts); bmesh.ops.scale(bm, vec=(w, h, d), verts=bm.verts)
                for v in bm.verts:
                    if v.co.z > d / 2: v.co.x *= 0.80; v.co.y *= 0.82
                bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.0022, segments=2, affect='EDGES', profile=0.5)
                m.add(bm, 'Steel', '#ffc53d', q, smooth=50)
                m.box(tuple(q @ Vector((0, 0, d + 0.0002))), (0.024, 0.0012, 0.018), 'Steel', '#e09a1c')
    # Empty: a note in the lid, written in a hurry. It's what the camera sees once the lid is up.
    m.part = 'Note'
    m.place = move(0.004, SPLIT - LID + 0.012, 0.004) @ turn(0, 5, 0) @ turn(0, 0, 180)
    m.box((0, 0, 0), (0.262, 0.0016, 0.172), 'Paint', '#cfc4a6')
    m.text('SORRY', (0, -0.0014, 0.034), 0.080, 'Paint', '#8a1620', deep=0.0004)
    for x in (-0.019, 0.019): m.ball((x, -0.0014, -0.020), (0.0055, 0.0010, 0.0075), 'Paint', '#26211c', seg=10)
    m.tube([(0.032 * math.cos(a), -0.0016, -0.062 + 0.018 * math.sin(a)) for a in np.linspace(0.35, math.pi - 0.35, 9)], 0.0024, 'Paint', '#26211c', seg=5, flat=0.4)
    for s in (-1, 1): m.box((s * 0.122, -0.0014, 0.078), (0.040, 0.0010, 0.016), 'Paint', '#b7a262', rot=(0, s * 40, 0))
    m.place = Matrix.Identity(4)
    return m


def tray(deep):
    t = Model('t'); shell(t, deep, 'Leather', HIDE, VELVET); return t


def Moth():
    m = Model('Moth')
    m.part = 'Body'
    m.ball((0, 0, 0), (0.0055, 0.019, 0.0060), 'Cloth', '#b9a27c', seg=12); m.ball((0, -0.019, 0.002), 0.0055, 'Cloth', '#d8c8a4', seg=10)
    for s in (-1, 1):
        m.part = 'Body'; m.tube([(s * 0.002, -0.022, 0.005), (s * 0.009, -0.034, 0.012)], 0.0007, 'Cloth', '#8a7452', seg=5)
        m.part = 'WingL' if s > 0 else 'WingR'  # they turn round the body's axis. Left is at +x: it faces -y
        front = [(0.002, -0.012), (0.020, -0.028), (0.046, -0.030), (0.054, -0.020), (0.036, 0.002), (0.004, 0.006)]
        back = [(0.004, 0.002), (0.034, 0.000), (0.040, 0.014), (0.026, 0.028), (0.008, 0.020)]
        for shape, col, z in ((front, '#e2d2ac', 0.002), (back, '#cdb88c', 0.0)):
            m.slab([(p[0] * s, p[1]) for p in (shape if s > 0 else shape[::-1])], 0.0012, 'Cloth', col, move(0, 0, z))
        for x, y, r in ((0.036, -0.018, 0.0055), (0.024, 0.014, 0.0045)): m.cyl((s * x, y, 0.0036 if y < 0 else 0.0016), r, 0.0008, 'Cloth', '#6b5232', seg=12)
    return m


MODELS = {'Case': Case, 'Moth': Moth}
if __name__ == '__main__':
    for name, make in MODELS.items():
        kit.clear(); m = make(); root, made = m.objects(); kit.export(name, [root] + made)
        print(name, m.faces(), 'triangles', os.path.getsize(os.path.join(OUT, name + '.fbx')) >> 10, 'KB', sorted(o.name for o in made))
        if 'look' not in sys.argv: continue
        if name == 'Moth': kit.picture(os.path.join(WORK, 'moth.png'), made, (500, 400), samples=16); continue
        kit.picture(os.path.join(WORK, 'case.png'), made, (700, 560), samples=16)
        for o in made:  # lying open, as it's held
            if o.name.startswith('Lid'): o.matrix_world = Matrix.Translation((0, SPLIT, -HIGH)) @ turn(104, 0, 0) @ Matrix.Translation((0, -SPLIT, HIGH))
        for full in (True, False):
            for o in made: o.hide_render = o.name.startswith('Note' if full else 'Gold')
            kit.picture(os.path.join(WORK, 'full.png' if full else 'empty.png'), [o for o in made if not o.hide_render], (700, 560), view=(0.25, -1, 0.9), samples=16)
