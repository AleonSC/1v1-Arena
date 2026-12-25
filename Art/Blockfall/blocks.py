"""The blocks: one cell of a piece in three looks, the plates that hold neighbours together, old concrete, and the bits that fly off.
Everything painted is near white here; which of the seven it belongs to is the tint."""
from stuff import *

SIZE = 1.965  # a hair less than the grid, so that two that don't belong together have a gap between them


def turned(face):
    """Six ways to look at a cube: a face drawn in x, z at y = -1 (its front), as a matrix."""
    return [Matrix.Identity(4), Matrix.Rotation(math.pi / 2, 4, 'Z'), Matrix.Rotation(math.pi, 4, 'Z'), Matrix.Rotation(-math.pi / 2, 4, 'Z'),
            Matrix.Rotation(math.pi / 2, 4, 'X'), Matrix.Rotation(-math.pi / 2, 4, 'X')][face]


def on(p, m, what, *a, **k):
    """A box or a lathe, turned with the side of the cube that it's on."""
    one = Piece('one')
    getattr(one, what)(*a, **k)
    p.merge(one, m, part=p.part)


def shell(p, frame, deep, tone):
    """The frame of a cell with a sunken panel in each side."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=SIZE)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.055, segments=2, affect='EDGES', profile=0.6)
    big = lambda: sorted(bm.faces, key=lambda f: -f.calc_area())[:6]
    bmesh.ops.inset_individual(bm, faces=big(), thickness=frame, depth=0)
    bmesh.ops.inset_individual(bm, faces=big(), thickness=0.05, depth=-deep)
    edge = SIZE / 2 - deep * 0.6
    p.add(bm, 'Paint', lambda v: (0.97, 0.97, 0.97) if max(map(abs, v)) > edge else (tone, tone, tone), smooth=32)


def bolt(p, x, z, y, m, r=0.045):
    on(p, m @ at((x, y, z), (90, 0, 0)), 'lathe', [(r, 0.0), (r * 0.8, 0.026), (0.0, 0.028)], 'Metal', STEEL, seg=6, caps=False)


def cell(look):
    """0: ribs, 1: a cross, 2: a round boss. One bevelled cube, 2 m across, its middle at (0, 0, 0)."""
    p = Piece(f'Cell{look}')
    p.part = f'Cell{look}'
    deep = 0.085
    shell(p, 0.20, deep, 0.74)
    front, half = -SIZE / 2, SIZE / 2
    inner = half - 0.055 - 0.20 - 0.05  # where the panel begins
    for f in range(6):
        m = turned(f)
        y = front + deep
        if look == 0:
            for x in (-0.42, 0.0, 0.42):
                on(p, m, 'box', (x, y - 0.026, 0), (0.17, 0.06, inner * 2), 'Paint', (0.93, 0.93, 0.93), bevel=0.02, seg=1)
        elif look == 1:
            for a in (45, -45):
                on(p, m, 'box', (0, y - 0.026 - 0.004 * (a > 0), 0), (inner * 2.55, 0.055, 0.17), 'Paint', (0.93, 0.93, 0.93), bevel=0.018, seg=1, rot=(0, a, 0))
            on(p, m @ at((0, y, 0), (90, 0, 0)), 'lathe', [(0.20, 0.0), (0.20, 0.05), (0.17, 0.075), (0.0, 0.075)], 'Paint', (0.97, 0.97, 0.97), seg=12, caps=False)
        else:
            on(p, m @ at((0, y, 0), (90, 0, 0)), 'lathe', [(0.47, 0.0), (0.46, 0.05), (0.42, 0.072), (0.29, 0.072), (0.27, 0.05), (0.0, 0.05)], 'Paint', lambda v: (0.95, 0.95, 0.95), seg=20, caps=False)
        for x in (-1, 1):
            for z in (-1, 1):
                bolt(p, x * (half - 0.155), z * (half - 0.155), front, m)
    return p


def far():
    """Any of the three from far away: only the frame."""
    p = Piece('CellFar')
    p.part = 'CellFar'
    shell(p, 0.20, 0.085, 0.80)
    return p


def link():
    """A band round the seam between two cells of one piece. It runs along x; the seam is at (0, 0, 0)."""
    p = Piece('Link')
    p.part = 'Link'
    s = SIZE + 0.012
    for i in range(4):
        m = Matrix.Rotation(i * math.pi / 2, 4, 'X')
        on(p, m, 'box', (0, -s / 2 + 0.045, 0), (0.44, 0.09, s - 0.10), 'Paint', (0.86, 0.86, 0.86), bevel=0.022, seg=1)
        for z in (-0.72, -0.24, 0.24, 0.72):
            for x in (-0.12, 0.12):
                bolt(p, x, z, -s / 2, m, 0.036)
    return p


def rubble():
    """A block that has lost its paint: cast concrete with broken corners and a bit of steel in it."""
    p = Piece('Cell3')
    p.part = 'Cell3'
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=SIZE)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.05, segments=1, affect='EDGES')
    bmesh.ops.subdivide_edges(bm, edges=[e for e in bm.edges if e.calc_length() > 1], cuts=5, use_grid_fill=True)
    for v in bm.verts:
        c = v.co
        far = sorted(map(abs, c))
        near_edge = max(0.0, (far[1] - 0.62) / 0.36)
        chip = max(0.0, rough(c, 0.55, 3) + 0.02) * near_edge
        v.co = c * (1 - 0.16 * chip) - c.normalized() * 0.012 * max(0, rough(c, 0.2, 5))
    p.add(bm, 'Stone', lambda v: mix('#9a9a98', '#6f7072', 0.5 + 0.5 * rough(v, 0.7, 2)), smooth=28)
    for x, z, a in ((-0.5, 0.86, 12), (0.42, -0.88, -8), (0.1, 0.9, 0)):
        p.tube([(x, -0.80, z), (x + 0.03, -0.95, z + 0.03)], 0.022, 'Metal', '#7c4a30', seg=6)
    return p


def chunk(i):
    p = Piece(f'Chunk{i}')
    p.part = f'Chunk{i}'
    r = np.random.default_rng(i + 3)
    bm = bmesh.new()
    pts = r.normal(size=(11, 3)); pts /= np.linalg.norm(pts, axis=1)[:, None]
    for q in pts * np.array([0.5, 0.5 * (0.6 + 0.2 * i), 0.5]):
        bm.verts.new(q)
    out = bmesh.ops.convex_hull(bm, input=bm.verts)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    p.add(bm, 'Stone', lambda v: (0.72, 0.72, 0.72), smooth=20)
    return p


def gold():
    """What a piece is called with: a small block of gold with an arrow down on each side. Its middle is at (0, 0, 0)."""
    p = Piece('Gold')
    p.part = 'Gold'
    s = 0.62
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=s)
    bmesh.ops.bevel(bm, geom=bm.edges[:], offset=0.05, segments=2, affect='EDGES', profile=0.6)
    faces = sorted(bm.faces, key=lambda f: -f.calc_area())[:6]
    bmesh.ops.inset_individual(bm, faces=faces, thickness=0.055, depth=0)
    bmesh.ops.inset_individual(bm, faces=faces, thickness=0.015, depth=-0.035)
    p.add(bm, 'Gold', '#ffc62e', smooth=35)
    for f in range(4):
        m = turned(f)
        y = -s / 2 + 0.030
        w = 0.055
        shape = [(-w, 0.15), (-w, -0.01), (-0.13, -0.01), (0, -0.15), (0.13, -0.01), (w, -0.01), (w, 0.15)]
        v = [(x, y - 0.012, z) for x, z in shape] + [(x, y, z) for x, z in shape]
        n = len(shape)
        p.mesh(v, [tuple(range(n))] + [(i, i + n, (i + 1) % n + n, (i + 1) % n) for i in range(n)], 'Glow', '#fff2b0', m=m)
    for f in (4, 5):
        on(p, turned(f), 'box', (0, -s / 2 + 0.028, 0), (0.2, 0.02, 0.2), 'Glow', '#fff2b0', bevel=0.004, seg=1)
    return p


def everything():
    made = [cell(i) for i in range(3)] + [far(), link(), rubble()] + [chunk(i) for i in range(3)] + [gold()]
    for m in made:
        m.bake(rays=30, reach=0.22, strong=0.8)
    return {m.name: m for m in made}


def look(*_):
    all_, obs, i = everything(), [], 0
    for n, m in all_.items():
        print(n, m.faces(), 'triangles')
    def show(m, where, rot=(0, 0, 0), size=1.0):
        root, made = m.objects(show=True)
        root.location, root.rotation_euler, root.scale = where, [math.radians(a) for a in rot], (size,) * 3
        obs.extend(made)
    for i in range(3):
        show(all_[f'Cell{i}'], (i * 2 - 2, 0, 0))
    show(all_['Link'], (-1, 0, 0)); show(all_['Cell3'], (4.6, 0, 0), (0, 0, 20)); show(all_['Gold'], (0, -1.3, 1.6), (0, 0, 30))
    for i in range(3):
        show(all_[f'Chunk{i}'], (2.6 + i * 0.7, -1.4, -0.7))
    bpy.context.view_layer.update()
    kit.picture(os.path.join(WORK, 'blocks.png'), obs, size=(1500, 800), view=(-0.45, -1, 0.45), samples=12, far=8, lens=50, world=0.9)


if __name__ == '__main__':
    kit.clear()
    look()
