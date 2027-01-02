"""The islands, from the very numbers the game flies by: they are read from Rocks in Sim/World.cs. Every post there is melted
together with its neighbours, weathered, and overgrown. Farther out stand islands that are only there to be seen.

Vertex colours are the paint, with alpha for how open to the sky a spot is. The first of the two texture coordinates says
what it is (0 rock, 1 leaves, 0.5 anything built), the second how much sun gets there.

It also draws Shore.png, a map of the sea from above, 2200 metres across with the middle of the arena in its middle:
    red    how far the nearest rock is, up to 90 metres        green  how much sun gets there
"""
import re
from base import *
from mathutils import noise
from PIL import Image

SOURCE = os.path.join(kit.ROOT, 'Assets', 'Scripts', 'Scenarios', 'AceHigh', 'Sim', 'World.cs')
SEA = 1100.0  # half the map
ROCK, LEAF, BUILT = 0.0, 1.0, 0.5
STONE = [(0.76, 0.71, 0.62), (0.68, 0.64, 0.58), (0.83, 0.77, 0.66)]
RUST = (0.72, 0.52, 0.36)
GREENS = [(0.24, 0.44, 0.15), (0.33, 0.53, 0.17), (0.17, 0.36, 0.15), (0.45, 0.57, 0.20), (0.22, 0.42, 0.22)]


def clusters():
    """[(name, [(foot, radius, top, radius)])], in Blender's axes."""
    text = open(SOURCE).read()
    body = text[text.index('Rocks =\n'):]
    body = body[:body.index('};')]
    out = []
    for line in body.splitlines():
        line = line.strip()
        if line.startswith('//'):
            out.append((line[2:].strip(), []))
        m = re.match(r'new Rock\(([^)]*)\)', line)
        if m:
            x0, y0, z0, r0, x1, y1, z1, r1 = [float(v) for v in m.group(1).split(',')]
            post = (Vector((-x0, -z0, y0)), r0, Vector((-x1, -z1, y1)), r1)
            if out[-1][0].startswith('Loner'):
                near = [c for c in out if c[0] == 'Loner ' and any((p[0] - post[0]).xy.length < p[1] + post[1] + 30 for p in c[1])]
                (near[0][1] if near else out.append(('Loner ', [])) or out[-1][1]).append(post)
                out.sort(key=lambda c: c[0].startswith('Loner') and c[0] != 'Loner ')  # keep the heading last
            else:
                out[-1][1].append(post)
    return [c for c in out if c[1]]


def melted(posts, voxel):
    bm = bmesh.new()
    for a, ra, b, rb in posts:
        d = b - a
        q = d.to_track_quat('Z', 'Y').to_matrix().to_4x4()
        # the straight sides of the game's own shape: a post whose radius goes evenly from one end to the other
        bmesh.ops.create_cone(bm, cap_ends=True, segments=28, radius1=ra, radius2=rb, depth=d.length, matrix=Matrix.Translation((a + b) / 2) @ q)
        for p, r in ((a, ra), (b, rb)):
            bmesh.ops.create_uvsphere(bm, u_segments=28, v_segments=18, radius=r, matrix=Matrix.Translation(p))
    me = bpy.data.meshes.new('m'); bm.to_mesh(me); bm.free()
    ob = kit.temp(me)
    r = ob.modifiers.new('r', 'REMESH'); r.mode, r.voxel_size, r.adaptivity = 'VOXEL', voxel, 0
    s = ob.modifiers.new('s', 'SMOOTH'); s.factor, s.iterations = 0.5, 4
    return kit.evaluated(ob)


def n3(p, size, seed=0.0, tall=1.0):
    return noise.noise(Vector((p.x / size + seed, p.y / size - seed * 0.7, p.z / (size * tall) + seed * 1.3)))


def weathered(posts, voxel, triangles, seed, rough=1.0):
    """Flutes down the sides, ledges round them, and a notch where the sea gnaws."""
    me = melted(posts, voxel)
    bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, -9), plane_no=(0, 0, 1), clear_inner=True)
    bm.normal_update()
    moved = []
    for v in bm.verts:
        p, n = v.co, v.normal
        side = max(0.0, 1 - abs(n.z) * 1.25)
        d = n3(p, 34, seed) * 4.2
        d += (abs(n3(p, 15, seed + 3, 5.0)) - 0.22) * 9.0 * side      # flutes
        ledge = (p.z / 17 + n3(p, 45, seed + 7) * 1.3) % 1.0
        d += (0.5 - ledge) * 3.4 * side * (0.4 + 0.6 * (n3(p, 60, seed + 9) + 0.5))
        d += n3(p, 7, seed + 5) * 1.6
        d *= rough
        if p.z < 12: d -= 4.2 * math.exp(-((p.z - 2.2) / 3.6) ** 2) * side
        w = n + Vector((0, 0, -0.25 * side))
        moved.append(p + w * max(-6.0, min(3.2, d - 0.7)))
    for v, p in zip(bm.verts, moved): v.co = p
    me = bpy.data.meshes.new('w'); bm.to_mesh(me); bm.free()
    ob = kit.temp(me)
    count = len(kit.evaluated_faces(ob))
    if count > triangles:
        dec = ob.modifiers.new('d', 'DECIMATE'); dec.ratio = triangles / count
    return kit.evaluated(ob)


def rockpaint(p, n, rnd):
    t = n3(p, 26, 4.0) + 0.5
    c = mix(STONE[0], STONE[1], min(1, max(0, t * 1.6 - 0.3)))
    c = mix(c, STONE[2], max(0, n3(p, 12, 8.0, 0.5)))
    c = mix(c, RUST, max(0, n3(p, 20, 12.0, 3.0) - 0.12) * 1.5 * max(0, 1 - abs(n.z)))
    return c  # the shader lets grass grow wherever it is flat enough


class Land(Craft):
    """Every corner also knows what it is; `lit` fills in the sky and the sun at the end."""

    def put(self, bm, kind, colour, m=None, smooth=80):
        """colour(p, n) or a colour."""
        paint = (lambda p, n: (colour(p, n), 1.0)) if callable(colour) else (lambda p, n: (colour, 1.0))
        self.skin(bm, paint, m=m, smooth=smooth, mat='Land')
        b = self.bins[(self.part, 'Land')]
        while len(b['uv']) and len(b['uv']) < len(b['c']): b['uv'].append((kind, 1.0))
        have = b.setdefault('kinds', 0)
        for i in range(have, len(b['uv'])): b['uv'][i] = (kind, 1.0)
        b['kinds'] = len(b['uv'])

    def blend(self):
        """Lets the colours of neighbouring faces run into each other."""
        b = self.bins[(self.part, 'Land')]
        total, many, i = {}, {}, 0
        for f in b['f']:
            for j in f:
                c = b['c'][i]; t = total.setdefault(j, [0, 0, 0])
                for k in range(3): t[k] += c[k]
                many[j] = many.get(j, 0) + 1; i += 1
        i = 0
        for f in b['f']:
            for j in f:
                b['c'][i] = tuple(v / many[j] for v in total[j]) + (b['c'][i][3],); i += 1

    def lit(self, tree, reach=55.0, rays=22):
        dirs = []
        for i in range(rays):
            r, t = math.sqrt((i + 0.5) / rays), i * 2.39996
            dirs.append(Vector((r * math.cos(t), r * math.sin(t), math.sqrt(max(0, 1 - r * r)))))
        suns = [(SUN + Vector(o) * 0.035).normalized() for o in ((0, 0, 0), (1, 0, 0), (-0.5, 0.8, 0.2), (-0.5, -0.8, -0.2), (0.2, 0.3, 1))]
        for (part, mat), b in self.bins.items():
            pts = [Vector(v) for v in b['v']]
            total, sums = [0] * len(pts), [Vector() for _ in pts]
            for f in b['f']:
                n = kit_normal([pts[j] for j in f])
                for j in f: sums[j] += n
            sky, sun = [0.0] * len(pts), [0.0] * len(pts)
            for j, p in enumerate(pts):
                n = sums[j].normalized() if sums[j].length > 1e-6 else Vector((0, 0, 1))
                q, o, hit = n.to_track_quat('Z', 'Y'), p + n * 1.2, 0.0
                for d in dirs:
                    w = q @ d
                    if w.z < -0.35: hit += 0.45; continue
                    h = tree.ray_cast(o, w, reach)
                    if h[0] is not None: hit += 1 - 0.6 * h[3] / reach
                sky[j] = max(0.0, 1 - hit / rays)
                o = p + n * 1.6 + SUN * 0.8
                sun[j] = sum(1 for s in suns if tree.ray_cast(o, s, 700)[0] is None) / len(suns)
            i = 0
            for f in b['f']:
                for j in f:
                    c = b['c'][i]
                    b['c'][i] = (c[0], c[1], c[2], sky[j])
                    b['uv'][i] = (b['uv'][i][0], sun[j])
                    i += 1


def bush(rnd, r, fine=2):
    """The crown of a tree, or of three."""
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=fine, radius=1)
    s = rnd.uniform(0, 100)
    for v in bm.verts:
        k = 1 + 0.42 * noise.noise(v.co * 1.3 + Vector((s, 0, 0)))
        v.co = Vector((v.co.x * r * k, v.co.y * r * k, v.co.z * r * 0.78 * k))
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.co.z < -0.45 * r], context='VERTS')  # nobody sees those
    return bm


def tree_of(models):
    verts, faces = [], []
    for m in models:
        for b in m.bins.values():
            base = len(verts)
            verts.extend(b['v']); faces.extend([i + base for i in f] for f in b['f'])
    return BVHTree.FromPolygons(verts, faces)


def overgrow(m, me, rnd, apart, limit):
    """Trees wherever it is flat enough to stand."""
    spots, taken = [], {}
    polys = list(me.polygons)
    weights = np.array([p.area * max(0.0, p.normal.z - 0.45) * (p.center.z > 9) for p in polys])
    if weights.sum() <= 0: return
    for k in rnd.choice(len(polys), size=limit * 6, p=weights / weights.sum()):
        p = polys[k]
        c = p.center + Vector((rnd.uniform(-1.5, 1.5), rnd.uniform(-1.5, 1.5), 0))
        r = apart * rnd.uniform(0.75, 1.35) * (0.75 + 0.35 * min(1, p.normal.z))
        cell = (int(c.x // 12), int(c.y // 12), int(c.z // 12))
        if any((c - q).length < (r + s) * 0.55 for a in (-1, 0, 1) for b in (-1, 0, 1) for d in (-1, 0, 1) for q, s in taken.get((cell[0] + a, cell[1] + b, cell[2] + d), ())): continue
        taken.setdefault(cell, []).append((c, r)); spots.append((c, r))
        if len(spots) >= limit: break
    for c, r in spots:
        g = GREENS[rnd.randint(len(GREENS))]
        g = tuple(v * rnd.uniform(0.82, 1.18) for v in g)
        z = c.z
        m.put(bush(rnd, r), LEAF, lambda p, n: tuple(v * (0.72 + 0.4 * max(0, n.z)) for v in g), Matrix.Translation(c + Vector((0, 0, r * 0.28))) @ Matrix.Rotation(rnd.uniform(0, 6.28), 4, 'Z'))


def lighthouse(m, p):
    t = Matrix.Translation(p)
    bm = bmesh.new()
    prof = [(4.6, 0), (4.4, 1), (3.6, 7), (3.0, 14), (2.7, 21), (3.6, 21.6), (3.6, 22.2), (0.02, 22.2)]
    rings = [[bm.verts.new((math.cos(a) * r, math.sin(a) * r, z)) for a in (2 * math.pi * i / 20 for i in range(20))] for r, z in prof]
    for a, b in zip(rings, rings[1:]):
        for i in range(20): bm.faces.new((a[i], a[(i + 1) % 20], b[(i + 1) % 20], b[i]))
    for k in (1, 2, 3, 4): bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, 4.3 * k), plane_no=(0, 0, 1))
    m.put(bm, BUILT, lambda q, n: (0.80, 0.16, 0.12) if int(q.z // 4.3) % 2 and q.z < 21 else (0.95, 0.93, 0.87), t, smooth=40)
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=1.7, radius2=1.7, depth=3.2)
    m.put(bm, BUILT, (1.0, 0.86, 0.5), t @ Matrix.Translation((0, 0, 23.8)), smooth=30)
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=12, radius1=2.6, radius2=0.1, depth=2.4)
    m.put(bm, BUILT, (0.72, 0.14, 0.11), t @ Matrix.Translation((0, 0, 26.5)), smooth=30)


def house(m, p, turn, w, d, h, wall, roof):
    t = Matrix.Translation(p) @ Matrix.Rotation(turn, 4, 'Z')
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(w, d, h + 6), verts=bm.verts)
    m.put(bm, BUILT, wall, t @ Matrix.Translation((0, 0, h / 2 - 3)), smooth=1)
    bm = bmesh.new()
    a, b, z = w / 2 + 0.6, d / 2 + 0.7, h * 0.62
    v = [bm.verts.new(q) for q in ((-a, -b, 0), (a, -b, 0), (a, b, 0), (-a, b, 0), (0, -b, z), (0, b, z))]
    for f in ((0, 1, 4), (2, 3, 5), (1, 2, 5, 4), (3, 0, 4, 5), (3, 2, 1, 0)): bm.faces.new([v[i] for i in f])
    m.put(bm, BUILT, lambda q, n: roof if n.z > 0.2 else tuple(c * 0.92 for c in wall), t @ Matrix.Translation((0, 0, h)), smooth=1)
    for x in (-0.24, 0.24):  # windows, as dark spots
        for s in (-1, 1):
            bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); bmesh.ops.scale(bm, vec=(w * 0.17, 0.12, h * 0.34), verts=bm.verts)
            m.put(bm, BUILT, (0.16, 0.22, 0.28), t @ Matrix.Translation((x * w, s * d / 2, h * 0.55)), smooth=1)


def boat(m, x, y, turn, sail, size=1.0):
    t = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(turn, 4, 'Z') @ Matrix.Rotation(math.radians(9), 4, 'Y') @ kit.scale(size)
    hull = loft(smoothed([(-6, 0, 1.4, 0.05, 0.5, 0.8), (-4, 0, 1.1, 1.0, 0.5, 1.2), (0, 0, 0.9, 1.6, 0.4, 1.3), (4, 0, 1.0, 1.4, 0.4, 1.2), (5.2, 0, 1.1, 1.1, 0.4, 0.9)], 2), 14)
    m.put(hull, BUILT, lambda p, n: (0.55, 0.36, 0.22) if n.z > 0.7 else (0.95, 0.94, 0.9), t, smooth=40)
    def cloth(pts, col):
        bm = bmesh.new()
        v = [bm.verts.new(p) for p in pts]
        f = bm.faces.new(v); bmesh.ops.triangulate(bm, faces=[f])
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=0.12); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        m.put(bm, BUILT, col, t, smooth=1)
    cloth([(0, -0.3, 2.2), (0.7, 5.0, 2.4), (0.35, 2.2, 8.0), (0, -0.2, 14.5)], sail)
    cloth([(0, -5.6, 2.0), (0.7, -1.2, 2.2), (0, -0.5, 12.0)], (0.96, 0.95, 0.9))
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=0.14, radius2=0.08, depth=14)
    m.put(bm, BUILT, (0.4, 0.27, 0.17), t @ Matrix.Translation((0, -0.35, 8)))


def Islands():
    models, everything = [], []
    for i, (name, posts) in enumerate(clusters()):
        rnd = np.random.RandomState(40 + i)
        m = Land('Islands'); m.part = f'Island{i}'
        area = sum(2 * math.pi * (ra + rb) / 2 * ((b - a).length + 40) for a, ra, b, rb in posts)
        me = weathered(posts, 2.7, int(min(11000, 1200 + area / 9.5)), i * 13.7)
        bm = bmesh.new(); bm.from_mesh(me)
        m.put(bm, ROCK, lambda p, n: rockpaint(p, n, rnd), smooth=65)
        overgrow(m, me, rnd, 5.0, int(min(170, 14 + area / 560)))
        m.blend()
        models.append((name, posts, m, me))
        print(name, 'rock', len(me.polygons), 'all', m.faces(), flush=True)
    everything = [m for _, _, m, _ in models]

    # Somebody lives here
    ground = tree_of(everything)
    def down(x, y):
        h = ground.ray_cast(Vector((x, y, 400)), Vector((0, 0, -1)), 420)
        return h[0], h[1]
    rnd = np.random.RandomState(5)
    town = next(m for n, _, m, _ in models if n.startswith('The Table'))
    made = 0
    for k in range(400):
        a, r = rnd.uniform(0, 6.28), rnd.uniform(5, 62)
        p, n = down(300 + math.cos(a) * r, -212 + math.sin(a) * r)
        if p is None or p.z < 20: continue
        w = rnd.uniform(6, 9)
        house(town, p + Vector((0, 0, -0.5)), rnd.uniform(0, 3.14), w, w * rnd.uniform(1.0, 1.4), w * rnd.uniform(0.65, 0.95), mix((0.95, 0.92, 0.84), (0.93, 0.78, 0.62), rnd.uniform(0, 1)), mix((0.78, 0.33, 0.20), (0.66, 0.26, 0.18), rnd.uniform(0, 1)))
        made += 1
        if made >= 26: break
    tower = min(models, key=lambda q: min((p[2].xy - Vector((-424, -424))).length for p in q[1]))[2]
    p, _ = down(-424, -424); lighthouse(tower, p - Vector((0, 0, 1.5)))
    fleet = Land('Islands'); fleet.part = 'Boats'
    for x, z, a, s in ((-180, 60, 0.4, 1.3), (-150, 100, 0.7, 1.0), (180, 260, 2.2, 1.2), (60, -330, 1.0, 1.4), (-380, -80, 2.8, 1.0), (420, 60, 5.0, 1.3), (330, -120, 4.0, 1.0), (-100, 300, 3.3, 1.2), (560, 300, 1.7, 1.5), (-560, 180, 0.2, 1.4), (120, 520, 2.6, 1.3)):
        boat(fleet, -x, -z, a, [(0.92, 0.35, 0.22), (0.97, 0.95, 0.9), (0.98, 0.72, 0.25), (0.25, 0.55, 0.72)][rnd.randint(4)], s)
    everything.append(fleet)

    whole = tree_of(everything)
    out = Land('Islands')
    for m in everything:
        m.lit(whole)
        out.bins.update(m.bins)
    print('lit', flush=True)
    shore(whole)
    return out


def Far():
    """Only there to be seen: a ring of islands out where nobody gets to."""
    out = Land('Far')
    rnd = np.random.RandomState(12)
    for i in range(17):
        a = (i + rnd.uniform(-0.3, 0.3)) / 17 * 2 * math.pi
        far = rnd.uniform(1050, 2300)
        x, y = math.cos(a) * far, math.sin(a) * far
        k = far / 1100
        posts = []
        for j in range(rnd.randint(2, 6)):
            r = rnd.uniform(40, 85) * k; h = rnd.uniform(50, 250) * k * (0.75 if j else 1)
            dx, dy = rnd.uniform(-110, 110, 2) * k
            posts.append((Vector((x + dx, y + dy, -30)), r, Vector((x + dx + rnd.uniform(-9, 9), y + dy, h)), r * rnd.uniform(0.35, 0.65)))
        out.part = f'Far{i}'
        me = weathered(posts, 9 * k, 1500, 50 + i * 3.1, rough=2.0)
        bm = bmesh.new(); bm.from_mesh(me)
        out.put(bm, ROCK, lambda p, n: rockpaint(p, n, rnd), smooth=65)
        out.blend()
    out.lit(tree_of([out]), reach=120, rays=14)
    return out


def shore(tree, size=1024):
    """The sea from above."""
    red, green = np.ones((size, size), np.float32), np.ones((size, size), np.float32)
    posts = [p for _, c in clusters() for p in c]
    step = 2 * SEA / size
    # Near enough to matter? By the game's own shapes first, which is quick.
    gx = -SEA + (np.arange(size) + 0.5) * step
    X, Y = np.meshgrid(gx, gx)  # Unity's x and z
    close = np.full((size, size), 1e9)
    for a, ra, b, rb in posts:
        if a.z > 0 and b.z > 0 and min(a.z - ra, b.z - rb) > 0: continue
        t = np.clip((0 - a.z) / (b.z - a.z), 0, 1) if a.z < 0 else 0
        c = a + (b - a) * t
        close = np.minimum(close, np.hypot(-X - c.x, -Y - c.y) - (ra + (rb - ra) * t))
    todo = np.argwhere(close < 110)
    for j, i in todo:
        p = Vector((-X[j, i], -Y[j, i], 0.4))
        h = tree.find_nearest(p, 95)
        if h[0] is not None:
            d = h[3]
            if (p - h[0]).dot(h[1]) < 0: d = 0
            red[j, i] = min(1.0, d / 90)
    for j in range(0, size, 2):
        for i in range(0, size, 2):
            p = Vector((-X[j, i], -Y[j, i], 0.6))
            green[j:j + 2, i:i + 2] = tree.ray_cast(p, SUN, 700)[0] is None
    from PIL import ImageFilter
    g = Image.fromarray((green * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.6))
    im = Image.merge('RGB', (Image.fromarray((np.sqrt(red) * 255).astype(np.uint8)), g, Image.new('L', (size, size), 0)))
    im.transpose(Image.FLIP_TOP_BOTTOM).save(os.path.join(OUT, 'Shore.png'), optimize=True)  # Unity's v goes up
    print('shore', flush=True)


if __name__ == '__main__':
    import time
    t0 = time.time()
    kit.clear()
    m = Islands() if 'Far' not in sys.argv else Far()
    print(m.name, m.faces(), 'triangles', round(time.time() - t0), 's', flush=True)
    m.objects()
    studio(3.6, (0.45, 0.65, 0.95), 0.75)
    sea = bpy.data.meshes.new('sea'); sea.from_pydata([(-6000, -6000, 0), (6000, -6000, 0), (6000, 6000, 0), (-6000, 6000, 0)], [], [(0, 1, 2, 3)])
    mat = bpy.data.materials.new('sea'); mat.use_nodes = True; mat.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.02, 0.22, 0.28, 1); mat.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 0.25
    sea.materials.append(mat); kit.temp(sea)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, m.name + '.blend'), compress=True)
    if m.name == 'Far':
        shoot('far.png', eye((0, 0, 200), (0, -900, 120), 75), samples=8)
    else:
        shoot('isles0.png', eye((60, 420, 120), (-20, 0, 90), 65), samples=10)
        shoot('isles1.png', eye((0, 0, 900), (0, -1, 0), 100), (800, 800), samples=8)
    print(round(time.time() - t0), 's', flush=True)
