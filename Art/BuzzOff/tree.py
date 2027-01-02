"""The tree: its trunk, boughs of cut-out twigs with a tunnel left through them, and everything that hangs on it."""
from base import *

AT, FOOT, TIP = (36.0, 31.0), 4.0, 22.6


def wide(z):
    w = 0.9 + (TIP - z) * 0.52
    return w / (1 + (w / 9.5) ** 4) ** 0.25


def Tree(m):
    m.part = 'Tree'; r = np.random.default_rng(121); x, y = AT
    m.tube([(x, y, 0.8), (x + 0.1, y, 8), (x, y, 16), (x, y, TIP)], [0.62, 0.48, 0.28, 0.06], 'Rough', '#5a3f28', seg=14, smooth_path=4)
    m.toy('lathe', [(1.5, 0), (1.9, 0.2), (2.0, 1.5), (2.12, 1.6), (2.0, 1.75), (1.75, 1.5), (0, 1.4)], 'Toy', '#8f2320', c=(x, y, 0.1), seg=32, fin=CHINA); m.toy('ring', (x, y, 1.0), 2.0, 0.07, 'Toy', BRASS, seg=36, fin=GOLD)
    def skirt(u, v): a = u * 2 * math.pi; q = 1.6 + v * 4.6 + 0.25 * math.sin(a * 9) * v; return (x + math.cos(a) * q, y + math.sin(a) * q, 0.40 * (1 - v) ** 2 + 0.06 + 0.10 * abs(math.sin(a * 9)) * (1 - v * 0.4))
    m.cloth(skirt, 72, 6, 'Weave', '#a81e22', thick=0.03, closed=True, tint=lambda u, v: '#efe2c6' if v > 0.84 else '#a81e22')
    # Boughs in whorls. What comes too near the course is cut short, so a tunnel is left. Cards are only what is seen.
    n = 0
    for k in range(40):
        z = FOOT + (TIP - 0.8 - FOOT) * (k / 39) ** 0.92; R = wide(z) * 1.02; c = max(5, int(R * 1.9))
        for i in range(c):
            a = 2 * math.pi * (i + 0.5 * (k % 2)) / c + r.uniform(-0.16, 0.16) + k * 0.7; L = R * r.uniform(0.86, 1.08); d = Vector((math.cos(a), math.sin(a), 0)); up = r.uniform(0.02, 0.2)
            bend = lambda t: Vector((x, y, z)) + d * L * t + Vector((0, 0, L * (up * t - 0.28 * t * t)))
            t = 1.0
            for q in np.linspace(0.12, 1, 14):
                if near(bend(q)) < 1.12: t = q - 0.09; break
            if t < 0.22: continue
            m.tube([bend(t * q) for q in (0, 0.35, 0.7, 1)], [0.09 + 0.05 * L / 8, 0.075, 0.05, 0.02], 'Rough', '#5a4028', seg=4, caps=False)
            q = 0.16 if L > 3 else 0.05
            while q < t:
                p = bend(q); w = (bend(min(1, q + 0.05)) - bend(q - 0.05)).normalized()
                for s in (-1, 1, 0):
                    e = (w + w.cross(Vector((0, 0, 1))) * s * r.uniform(0.6, 1.0) + Vector((0, 0, r.uniform(-0.18, 0.22)))).normalized(); size = r.uniform(1.25, 1.75) * (0.62 + 0.38 * min(1, R / 5)); tip = p + e * size
                    if near(tip) < 0.95 or near(p + e * size * 0.5) < 0.95: size *= 0.55
                    if near(p + e * size) < 0.85: continue
                    u = Vector((0, 0, 1)) + Vector(r.normal(0, 0.32, 3)); dark = 0.5 + 0.55 * min(1, (q * L) / max(1.5, R)); m.card(p, e, u, (size, size * 0.52), 'Twig', shade('#ffffff', dark * r.uniform(0.85, 1.1))); n += 1
                q += 0.62 / L
    print(n, 'twigs')
    trim(m, r); star(m, (x, y, TIP + 0.7))


def out(a, z, k=0.92): R = wide(z) * k; return Vector((AT[0] + math.cos(a) * R, AT[1] + math.sin(a) * R, z - R * 0.12))


def bauble(m, c, q, col, fin=None, band=None):
    m.toy('ball', c, q, 'Toy', col, seg=20, fin=fin if fin is not None else finish(0.92, True)); m.toy('cyl', (c[0], c[1], c[2] + q * 1.03), q * 0.2, q * 0.24, 'Toy', BRASS, seg=10, fin=GOLD); m.toy('ring', (c[0], c[1], c[2] + q * 1.25), q * 0.12, q * 0.03, 'Toy', BRASS, seg=8, sides=4, rot=(90, 0, 0), fin=GOLD)
    if band: m.toy('ring', c, q * 0.99, q * 0.05, 'Toy', band, seg=26, sides=6, fin=GOLD)


def trim(m, r):
    cols = ['#b3161c', '#d9a441', '#1f4f8a', '#c9ccd2', '#1f7a4a', '#a8327a']
    made = 0
    for i in range(400):  # baubles, on boughs' ends and deeper in, never in the tunnel
        if made >= 74: break
        z = FOOT + 0.6 + (TIP - 2.4 - FOOT) * r.random() ** 1.25; a = r.uniform(0, 6.28); k = r.uniform(0.55, 0.98); p = out(a, z, k); q = r.uniform(0.28, 0.52)
        if near(p, q) < 0.55: continue
        bauble(m, tuple(p), q, cols[made % 6], band=BRASS if made % 3 == 0 else None); made += 1
    # Lights, wound round it and all along the tunnel.
    turns, N = 8.5, 250; pts = []
    for i in range(N):
        t = i / (N - 1); z = FOOT + 0.8 + (TIP - 1.6 - FOOT) * t; a = t * turns * 2 * math.pi; p = out(a, z, 0.94); d = near(p)
        if d < 1.05:  # lead the wire round the way through
            j = np.argmin(((LINE - np.asarray(tuple(p))) ** 2).sum(1)); w = p - Vector(LINE[j]); w = w.normalized() if w.length > 0.05 else Vector((0, 0, 1)); p = Vector(LINE[j]) + w * 1.12
        pts.append(p)
    m.toy('tube', _round(pts), 0.022, 'Toy', '#173a22', seg=4, fin=RUBBER, caps=False)
    for i in range(1, N, 2): m.bulb(pts[i] + Vector((0, 0, 0.12)), FAIRY[i // 2 % 5], 0.075, 1 + (i // 2) % 3, way=(math.cos(i), math.sin(i), 0.6))
    s0 = start('Tree')
    for i, s in enumerate(np.arange(s0 + 3, LENGTH - 6, 1.15)):  # a spiral of lights along the way down
        p, w = spot(s); u = w.cross(Vector((0, 0, 1))).normalized(); v = u.cross(w); a = i * 1.35; q = p + (u * math.cos(a) + v * math.sin(a)) * 1.22
        if math.hypot(q.x - AT[0], q.y - AT[1]) < wide(q.z) * 1.05 and near(q) > 0.95: m.bulb(q, FAIRY[i % 5], 0.075, 1 + i % 3, way=tuple(p - q))
    for i in range(9):  # light for the light maps, inside it and at its foot
        a = i * 2.4; z = 3.5 + i * 2.0; p = out(a, z, 0.6); m.lamp(tuple(p), 26, 0.5, ['#ffb070', '#ff9a80', '#ffd0a0'][i % 3])
    # Things that hang on it: canes, gingerbread people, little bells, tinsel.
    from living import candy
    from kitchen import person
    done = 0
    for i in range(80):
        if done >= 16: break
        a, z = r.uniform(0, 6.28), r.uniform(4, 17); p = out(a, z, 0.97)
        if min(near((p.x, p.y, p.z - h), 0.45) for h in (0, 0.5, 1.0)) < 0.6: continue
        if done % 3 == 2: person(m, (p.x, p.y, p.z - 1.0), math.degrees(a) + 90)
        elif done % 3 == 1: bell(m, tuple(p))
        else: candy(m, (p.x, p.y, p.z - 1.0), 1.5, 0.26, math.degrees(a), 0.075)
        done += 1
    m.toy('tube', _round([_tinsel(t) for t in np.linspace(0, 1, 170)]), 0.05, 'Toy', '#d9b45a', seg=5, fin=FOIL, caps=False)


def _round(pts):
    """The same line, but where it would cut across the way through it goes round it."""
    done = [pts[0]]
    for a, b in zip(pts, pts[1:]):
        mid = min(((a.lerp(b, t)) for t in (0.2, 0.35, 0.5, 0.65, 0.8)), key=lambda q: near(q))
        if near(mid) < 0.95:
            j = np.argmin(((LINE - np.asarray(tuple(mid))) ** 2).sum(1)); c = Vector(LINE[j]); u, v = (a - c), (b - c); R = (u.length + v.length) / 2; way = Vector(LINE[(j + 1) % len(LINE)]) - Vector(LINE[j - 1])
            side = (mid - c) if (mid - c).length > 0.2 else way.cross(b - a); side = (side - way * (side.dot(way) / way.length_squared)).normalized() * max(R, 1.15)
            for k in (0.5, 1.0): done.append(c + (u.normalized() * (1 - k) + side.normalized() * k).normalized() * max(R, 1.15))
            done.append(c + (v.normalized() * 0.5 + side.normalized() * 0.5).normalized() * max(R, 1.15))
        done.append(b)
    return done


def _tinsel(t):
    z = FOOT + 1.2 + (TIP - 3.0 - FOOT) * t; a = -t * 5.5 * 2 * math.pi; p = out(a, z, 1.0) + Vector((0, 0, -0.35 * abs(math.sin(a * 2.5)))); j = np.argmin(((LINE - np.asarray(tuple(p))) ** 2).sum(1)); w = p - Vector(LINE[j])
    return p if w.length > 1.1 else Vector(LINE[j]) + (w.normalized() if w.length > 0.05 else Vector((0, 0, -1))) * 1.15


def bell(m, c): m.toy('lathe', [(0.42, 0), (0.40, 0.05), (0.28, 0.3), (0.22, 0.6), (0.1, 0.74), (0, 0.76)], 'Toy', BRASS, c=(c[0], c[1], c[2] - 0.8), seg=18, fin=GOLD); m.toy('ball', (c[0], c[1], c[2] - 0.82), 0.09, 'Toy', BRASS, seg=8, fin=GOLD)


def star(m, c):
    bm = bmesh.new(); R = 1.25; f, b = bm.verts.new((0, -0.3, 0)), bm.verts.new((0, 0.3, 0)); ring = [bm.verts.new((math.cos(math.pi * i / 5 + math.pi / 2) * (R if i % 2 == 0 else R * 0.42), 0, math.sin(math.pi * i / 5 + math.pi / 2) * (R if i % 2 == 0 else R * 0.42))) for i in range(10)]
    for i in range(10): bm.faces.new((f, ring[i - 1], ring[i])); bm.faces.new((b, ring[i], ring[i - 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Toy', '#f2c45a', at(c, (0, 0, 20)), smooth=1, alpha=GOLD); m.lamp((c[0], c[1] - 1.2, c[2]), 40, 0.4, '#ffd890'); m.toy('cyl', (c[0], c[1], c[2] - 1.0), 0.16, 0.8, 'Toy', BRASS, seg=12, fin=GOLD)
