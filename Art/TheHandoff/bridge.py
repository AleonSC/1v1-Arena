"""The bridge: its paving, the railing, three lamps and the girders behind them.

    python3 bridge.py         Bridge.fbx
    python3 bridge.py look    a picture of it, too, in the work folder

It has no light map. The lamp's light is worked out in Bridge.cginc, with everyone's shadows. What the model brings along is how
much of the sky each corner sees: that's its vertex alpha.
"""
from base import *
from mathutils.bvhtree import BVHTree

LONG, FRONT, KERB, RAIL, TRUSS = 8.4, -1.9, 1.30, 1.42, 1.95  # half its length, and what is how far back
IRON, DARK = '#46544f', '#333d3b'
LAMPS = (0.0, -4.6, 4.6)  # as in Bridge.cginc
LAMP = 2.25               # how high their light is


def box(m, c, s, mat, col, bevel=0.0, turned=0.0):
    """c: a spot in the game. s: along the bridge, up, across. turned: in the plane of the railing."""
    p = spot(*c); m.box((p.x, p.y, p.z), (s[0], s[2], s[1]), mat, col, bevel=bevel, seg=1, rot=(0, turned, 0))


def bar(m, a, b, wide, deep, col, flange=True):
    """A girder from one spot to another, both as far back."""
    a, b = spot(*a), spot(*b); d = b - a; mid = (a + b) / 2; lean = math.degrees(math.atan2(d.x, d.z))
    m.box(tuple(mid), (wide, deep * 0.35, d.length), 'Iron', col, rot=(0, lean, 0))
    if flange:
        side = Vector((d.z, 0, -d.x)).normalized() * wide / 2
        for s in (-1, 1): m.box(tuple(mid + side * s), (wide * 0.12, deep, d.length), 'Iron', col, bevel=0.004, seg=1, rot=(0, lean, 0))


def paving(m):
    dice = np.random.RandomState(8)
    z, row = FRONT, 0
    while z < KERB - 0.02:
        deep = min(0.25, KERB - z); x = -LONG - dice.uniform(0, 0.4)
        while x < LONG:
            wide = dice.uniform(0.30, 0.46); k = dice.uniform(0.74, 1.08); warm = dice.uniform(-0.025, 0.025)
            col = tuple(min(1, c * k) for c in (0.45 + warm, 0.455, 0.47 - warm))
            c = spot(x + wide / 2, -0.05 + dice.uniform(-0.003, 0.003), z + deep / 2)
            m.box(tuple(c), (wide - 0.010, deep - 0.010, 0.10), 'Stone', col, bevel=0.011, seg=1, rot=(dice.uniform(-0.5, 0.5), dice.uniform(-0.4, 0.4), 0))
            x += wide
        z += deep; row += 1
    box(m, (0, -0.075, (FRONT + KERB) / 2), (LONG * 2, 0.05, KERB - FRONT), 'Stone', '#24262a')  # what's between them
    for i in range(int(LONG * 2 / 1.2)):  # the kerb under the railing
        k = dice.uniform(0.85, 1.05); box(m, (-LONG + 0.6 + i * 1.2, 0.035, KERB + 0.16), (1.19, 0.21, 0.32), 'Stone', tuple(c * k for c in (0.50, 0.50, 0.51)), bevel=0.014)


def railing(m):
    top, low, base = 0.98, 0.26, 0.14
    for y, h, d in ((top, 0.050, 0.085), (top - 0.12, 0.026, 0.034), (low, 0.030, 0.040)):
        box(m, (0, y, RAIL), (LONG * 2, h, d), 'Iron', IRON, bevel=0.010)
    n = int(LONG * 2 / 0.14)
    for i in range(n):
        x = -LONG + (i + 0.5) * 0.14
        if abs(x) % 1.4 < 0.05: continue
        p, q = spot(x, low, RAIL), spot(x, top - 0.12, RAIL); m.tube([p, q], 0.0085, 'Iron', IRON, seg=6, caps=False)
        m.ball(tuple(spot(x, (low + top - 0.12) / 2, RAIL)), (0.017, 0.017, 0.024), 'Iron', IRON, seg=8)
        m.ring(tuple(spot(x + 0.07, top - 0.058, RAIL)), 0.026, 0.005, 'Iron', IRON, seg=12, sides=5, rot=(90, 0, 0))
    for i in range(-6, 7):
        x = i * 1.4
        if x == 0 or abs(abs(x) - 4.6) < 0.5: continue
        box(m, (x, (base + top) / 2, RAIL), (0.075, top - base + 0.05, 0.075), 'Iron', IRON, bevel=0.010)
        m.ball(tuple(spot(x, top + 0.055, RAIL)), 0.042, 'Iron', IRON, seg=14); box(m, (x, base + 0.02, RAIL), (0.13, 0.04, 0.13), 'Iron', DARK, bevel=0.008)


def lamp(m, x):
    p = spot(x, 0.14, RAIL - 0.02); c = (p.x, p.y, p.z)
    m.lathe([(0.135, 0), (0.135, 0.05), (0.115, 0.075), (0.105, 0.30), (0.085, 0.34), (0.060, 0.40), (0.052, 0.48)], 'Iron', IRON, c, seg=20)
    m.lathe([(0.044, 0.46), (0.038, 1.45), (0.034, 1.72)], 'Iron', IRON, c, seg=20, wave=lambda a, t: 1 + 0.07 * math.cos(a * 10), smooth=50)
    for y in (0.80, 1.62): m.lathe([(0.040, y - 0.03), (0.058, y - 0.012), (0.058, y + 0.012), (0.040, y + 0.03)], 'Iron', IRON, c, seg=20)
    m.tube([(c[0] - 0.24, c[1], c[2] + 1.62), (c[0] + 0.24, c[1], c[2] + 1.62)], 0.011, 'Iron', IRON, seg=8)  # what the ladder leans on
    for s in (-1, 1): m.ball((c[0] + s * 0.24, c[1], c[2] + 1.62), 0.022, 'Iron', IRON, seg=10)
    # The lantern: four panes that lean out, a roof and a knob.
    lo, hi, a, b = LAMP - 0.20, LAMP + 0.17, 0.098, 0.165
    m.lathe([(0.034, 1.70), (0.072, 1.80), (0.115, lo - c[2] - 0.005), (0.115, lo - c[2] + 0.012)], 'Iron', IRON, c, seg=20)
    q = lambda r, z: [(c[0] + r * sx, c[1] + r * sy, z) for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    bottom, top = q(a, lo + 0.01), q(b, hi)
    for i in range(4):
        j = (i + 1) % 4
        m.quad([bottom[i], bottom[j], top[j], top[i]], 'Lamp', '#ffd9a0', cuts=5, part='Lantern')
        m.tube([bottom[i], top[i]], 0.0095, 'Iron', IRON, seg=6); m.tube([top[i], top[j]], 0.012, 'Iron', IRON, seg=6); m.tube([bottom[i], bottom[j]], 0.010, 'Iron', IRON, seg=6)
        m.tube([(Vector(bottom[i]) + Vector(bottom[j])) / 2, (Vector(top[i]) + Vector(top[j])) / 2], 0.0045, 'Iron', IRON, seg=5)
    r = math.sqrt(2)
    m.lathe([(b * r * 1.16, hi), (b * r * 1.12, hi + 0.018), (b * 0.75, hi + 0.10), (0.060, hi + 0.135), (0.060, hi + 0.165), (0.020, hi + 0.18), (0.026, hi + 0.21), (0.0, hi + 0.245)], 'Iron', DARK, (c[0], c[1], 0), seg=4, rot=(0, 0, 45), smooth=20)


def truss(m):
    z, top, low, step = TRUSS, 4.9, 0.30, 2.8
    bar(m, (-LONG, low, z), (LONG, low, z), 0.30, 0.22, IRON); bar(m, (-LONG, top, z), (LONG, top, z), 0.34, 0.24, IRON)
    for i in range(-3, 4):
        x = (i + 0.5) * step
        bar(m, (x, low, z), (x, top, z), 0.20, 0.20, IRON)
        if i < 3:
            up = i % 2 == 0  # they meet over the lamp in the middle
            bar(m, (x, top if up else low, z + 0.01), (x + step, low if up else top, z + 0.01), 0.15, 0.13, DARK)
        for y in (low, top):
            pts = [(-0.34, 0.05), (-0.22, -0.20), (0.22, -0.20), (0.34, 0.05), (0.20, 0.34), (-0.20, 0.34)] if y == low else [(-0.34, -0.05), (-0.20, -0.34), (0.20, -0.34), (0.34, -0.05), (0.22, 0.20), (-0.22, 0.20)]
            m.slab(pts, 0.016, 'Iron', IRON, Matrix.Translation(spot(x, y, z - 0.115)) @ turn(90, 0, 0), bevel=0.003)
            for a, b in ((-0.22, 0.02), (0.22, 0.02), (-0.12, -0.12), (0.12, -0.12), (0.0, 0.02), (-0.12, 0.20), (0.12, 0.20), (0.0, 0.20)):
                m.ball(tuple(spot(x + a, y + (b if y == low else -b), z - 0.133)), (0.018, 0.012, 0.018), 'Iron', IRON, seg=8)
        for k in range(12):
            for s in (-1, 1): m.ball(tuple(spot(x + s * 0.062, 0.72 + k * 0.32, z - 0.037)), (0.013, 0.010, 0.013), 'Iron', IRON, seg=6)


def buoy(m):
    c = spot(-2.12, 0.62, RAIL - 0.085)
    for i in range(8): m.ring(tuple(c), 0.175, 0.045, 'Iron', '#c8402f' if i % 2 == 0 else '#e4ddcc', seg=48, sides=10, arc=45.5, rot=(90, i * 45, 0))
    m.ring(tuple(c + Vector((0, -0.004, 0))), 0.232, 0.007, 'Iron', '#cdbf98', seg=28, sides=5, rot=(90, 0, 0))


def shelter(made, rays=48, far=1.6):
    """How much of the sky each corner sees, into the colour's alpha."""
    bm = bmesh.new()
    for o in made: bm.from_mesh(o.data)
    tree = BVHTree.FromBMesh(bm); bm.free()
    k = np.arange(rays) + 0.5; f, a = np.arccos(np.sqrt(1 - k / rays)), k * math.pi * (3 - math.sqrt(5))
    ways = [Vector(v) for v in np.stack([np.sin(f) * np.cos(a), np.sin(f) * np.sin(a), np.cos(f)], 1)]
    seen = {}
    for o in made:
        me = o.data; col = me.color_attributes[0]; done = np.empty(len(col.data) * 4, np.float32); col.data.foreach_get('color_srgb', done); done = done.reshape(-1, 4)
        for i, l in enumerate(me.loops):
            p, n = me.vertices[l.vertex_index].co, l.normal
            key = (round(p.x, 3), round(p.y, 3), round(p.z, 3), round(n.x, 1), round(n.y, 1), round(n.z, 1))
            if key not in seen:
                q = Vector((0, 0, 1)).rotation_difference(n); lost = 0.0
                for w in ways:
                    hit = tree.ray_cast(p + n * 0.004, q @ w, far)
                    if hit[0] is not None: lost += (1 - hit[3] / far) ** 0.5
                seen[key] = 1 - lost / rays
            done[i, 3] = seen[key]
        col.data.foreach_set('color_srgb', done.ravel())


def Bridge():
    m = Model('Bridge')
    m.part = 'Deck'; paving(m)
    m.part = 'Rail'; railing(m); buoy(m)
    m.part = 'Posts'
    for x in LAMPS: lamp(m, x)
    m.part = 'Truss'; truss(m)
    return m


if __name__ == '__main__':
    kit.clear(); m = Bridge(); root, made = m.objects(); bpy.context.view_layer.update()
    shelter(made); kit.export('Bridge', [root] + made)
    print(m.faces(), 'triangles', os.path.getsize(os.path.join(OUT, 'Bridge.fbx')) >> 10, 'KB', sorted(o.name for o in made))
    if 'look' in sys.argv:
        kit.picture(os.path.join(WORK, 'bridge.png'), made, (1100, 620), view=(0, -1, 0.06), samples=12, target=spot(0, 1.4, 1), far=6, lens=36)
