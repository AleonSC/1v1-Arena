"""The arena that the game had until January 2027, for the first two mockups: bundles of basalt columns standing in shallow water, and a wall of them all round, far off.
Here the vertex colours are real colours. Alpha is how wet and shiny it is."""
from base import *

# x, z, radius, height.
COLUMNS = [(24, 10, 3.2, 19), (-22, 14, 3.6, 24), (6, 31, 2.8, 14), (-10, -29, 3.4, 21), (30, -21, 3.0, 27), (-34, -14, 3.2, 16), (45, 22, 4.0, 31),
           (-30, 41, 3.8, 28), (16, -47, 3.6, 18), (-51, 20, 3.4, 22), (53, -10, 3.0, 15), (-43, -41, 4.2, 33), (23, 55, 3.4, 23), (41, -46, 3.2, 20)]
BASALT, WARM, MOSS, PALE = (0.215, 0.205, 0.255), (0.30, 0.235, 0.245), (0.20, 0.33, 0.29), (0.42, 0.38, 0.40)


def mix(a, b, t):
    return tuple(x + (y - x) * t for x, y in zip(a, b))


class Rock(kit.Model):
    def prism(self, x, y, low, high, r, turn, col, wet, rnd, top=None, dark=1.0):
        """One six-sided stone, a little crooked, darker at the foot."""
        bm = bmesh.new()
        ring = lambda z, k, dx, dy: [bm.verts.new((x + dx + math.cos(turn + i * math.pi / 3) * r * k, y + dy + math.sin(turn + i * math.pi / 3) * r * k, z)) for i in range(6)]
        dx, dy = rnd.uniform(-0.025, 0.025, 2)
        a, b, c = ring(low, 0.975, dx, dy), ring(high - 0.05, 0.98, dx, dy), ring(high, 0.93, dx, dy)
        for p, q in ((a, b), (b, c)):
            for i in range(6):
                bm.faces.new((p[i], p[(i + 1) % 6], q[(i + 1) % 6], q[i]))
        f = bm.faces.new(c)
        if top:
            rest = [g for g in bm.faces if g is not f]
            other = bm.copy()
            bmesh.ops.delete(other, geom=[g for g in other.faces if len(g.verts) == 6], context='FACES')
            self.add(other, 'Rock', tuple(v * dark for v in col), smooth=1, alpha=wet)
            bmesh.ops.delete(bm, geom=rest, context='FACES')
            self.add(bm, 'Rock', top, smooth=1, alpha=wet)
        else:
            self.add(bm, 'Rock', tuple(v * dark for v in col), smooth=1, alpha=wet)


def bundle(m, x, y, radius, high, rnd, size=0.62, joints=5.0, crown=0.16, tone=0.0):
    """Stones packed like a honeycomb, tallest near the middle, each in a few lengths."""
    wide = size * math.sqrt(3)
    n = int(radius / wide) + 2
    turn = rnd.uniform(0, math.pi / 3)
    for i in range(-n, n + 1):
        for j in range(-n, n + 1):
            px, py = wide * (i + j / 2), wide * j * math.sqrt(3) / 2
            d = math.hypot(px, py)
            if d > radius - size * 0.55:
                continue
            qx, qy = x + px * math.cos(turn) - py * math.sin(turn), y + px * math.sin(turn) + py * math.cos(turn)
            top = high * (1 - crown * (d / radius) ** 2 - rnd.uniform(0, crown * 0.8))
            outer = d > radius - size * 2.3
            z = -0.6
            while z < top - 0.01:
                up = min(top, z + rnd.uniform(0.7, 1.3) * joints) if outer else top
                if top - up < 0.8:
                    up = top
                c = mix(mix(BASALT, WARM, min(1, max(0, rnd.normal(0.35 + tone, 0.3)))), PALE, max(0, rnd.normal(0, 0.09)))
                c = tuple(v * rnd.uniform(0.82, 1.14) * (0.62 + 0.38 * min(1, max(0, z + 1) / 7)) for v in c)
                m.prism(qx, qy, z, up, size, turn + math.pi / 6, c, 0.55 if z < 0.4 else 0.24, rnd, top=mix(MOSS, PALE, rnd.uniform(0, 0.5)) if up == top else None)
                z = up


def Basin():
    m = Rock('Basin')
    for i, (x, z, r, h) in enumerate(COLUMNS):
        rnd = np.random.RandomState(100 + i)
        m.part = f'Column{i}'
        bundle(m, -x, -z, r, h, rnd)
        m.part = f'Stump{i}'  # what is left when it has gone
        bundle(m, -x, -z, r * 0.97, 1.5, rnd, crown=0.85, joints=9)
    # Stepping stones that barely clear the water.
    m.part = 'Flats'
    rnd = np.random.RandomState(7)
    for k in range(46):
        a, d = rnd.uniform(0, 2 * math.pi), 76 * math.sqrt(rnd.uniform(0.02, 1))
        x, y = d * math.cos(a), d * math.sin(a)
        if min(math.hypot(x + c[0], y + c[1]) - c[2] for c in COLUMNS) < 2:
            continue
        bundle(m, x, y, rnd.uniform(1.1, 3.0), rnd.uniform(0.12, 0.42), rnd, size=0.7, crown=0.9, joints=9)
    # The rim: a broken wall of cliffs, in three rows that get taller.
    m.part = 'Rim'
    for row, (far, count, size, low, up) in enumerate(((92, 34, 1.9, 5, 20), (122, 30, 3.2, 16, 46), (175, 26, 6.0, 34, 88))):
        for k in range(count):
            a = 2 * math.pi * (k + rnd.uniform(-0.3, 0.3)) / count
            gap = 0.5 + 0.5 * math.sin(a * 3 + row * 1.7) * math.cos(a * 2 - row)
            h = low + (up - low) * gap * rnd.uniform(0.6, 1.1)
            if abs((a - 1.3 + math.pi) % (2 * math.pi) - math.pi) < 0.3 and row > 0:
                h *= 0.35  # a gap for the sun
            bundle(m, far * math.cos(a), far * math.sin(a), rnd.uniform(1.6, 3.0) * size * 1.3, h, rnd, size=size, crown=0.3, joints=h * 0.6 + 4, tone=0.1)
    return m


def Rubble():
    """Broken stones, thrown about when a column goes. Each has its middle at nought."""
    m = Rock('Rubble')
    for i in range(6):
        rnd = np.random.RandomState(300 + i)
        m.part = f'Rock{i}'
        r, h = rnd.uniform(0.5, 0.72), rnd.uniform(0.7, 2.0)
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=True, segments=6, radius1=r, radius2=r * 0.95, depth=h)
        for p, n in (((0, 0, h * 0.32), (rnd.uniform(-1, 1), rnd.uniform(-1, 1), 1.2)), ((0, 0, -h * 0.34), (rnd.uniform(-1, 1), rnd.uniform(-1, 1), -1.2))):
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=p, plane_no=n, clear_outer=True)
            bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        m.add(bm, 'Rock', mix(BASALT, PALE, rnd.uniform(0, 0.4)), smooth=1, alpha=0.24)
    return m
