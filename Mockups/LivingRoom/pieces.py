"""Furniture that the living room hasn't got yet, made with the room's own tools (Art/Den), and models from AleonSC/Model-Storage."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); DEN = os.path.join(HERE, '..', '..', 'Art', 'Den')
os.environ.setdefault('DEN_WORK', os.path.join(HERE, 'work')); sys.path.insert(0, DEN)
from base import *
import random
from stored import stored

PACKS = os.path.join(os.environ.get('MODEL_STORAGE', os.path.expanduser('~/Model-Storage')), 'packs')


def packed(path, soft=30):
    """A .glb out of Model-Storage's packs. All of them take their colours from one small picture."""
    was = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=os.path.join(PACKS, path + '.glb')); new = [o for o in bpy.data.objects if o not in was]
    m = Model(os.path.basename(path)); shots = {}
    for o in new:
        if o.type != 'MESH': continue
        me = o.data; uv = me.uv_layers.active; groups = {}
        for p in me.polygons:
            mat = me.materials[p.material_index]; tex = next((n.image for n in mat.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image and n.image.name.split('.')[0] == 'palette'), None); col = (0.8, 0.8, 0.8)
            if tex and uv:
                if tex.name not in shots: shots[tex.name] = np.array(tex.pixels[:]).reshape(tex.size[1], tex.size[0], 4)
                a = shots[tex.name]; q = np.mean([uv.data[l].uv[:] for l in p.loop_indices], 0); col = tuple(a[int(np.clip(q[1] % 1, 0, 0.9999) * a.shape[0]), int((q[0] % 1) * a.shape[1])][:3])
            groups.setdefault((tuple(round(float(c), 3) for c in col), 'glass' in mat.name.lower()), []).append([o.matrix_world @ me.vertices[v].co for v in p.vertices])
        for (col, clear), faces in groups.items():
            bm = bmesh.new(); at_ = {}
            for f in faces:
                vs = [at_.setdefault(tuple(round(c, 5) for c in v), None) or at_.__setitem__(tuple(round(c, 5) for c in v), bm.verts.new(v)) or at_[tuple(round(c, 5) for c in v)] for v in f]
                if len(set(vs)) > 2 and not bm.faces.get(vs): bm.faces.new(vs)
            m.add(bm, 'Glass' if clear else 'Paint', col, smooth=soft)
    for o in new: bpy.data.objects.remove(o)
    return m


def puff(m, c, s, mat, col, r=0.05, bulge=(0, 0, 0), rot=(0, 0, 0), n=14):
    """Upholstery: a box with rounded edges whose sides swell. s: its size, bulge: how far each pair of sides does."""
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=2); bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=n, use_grid_fill=True); h = [q / 2 for q in s]; r = min(r, *(q * 0.98 for q in h))
    for v in bm.verts:
        u = v.co.copy(); p = Vector([math.copysign(abs(u[i]) ** 0.8, u[i]) * h[i] for i in range(3)]); core = Vector([max(-h[i] + r, min(h[i] - r, p[i])) for i in range(3)]); d = p - core
        if d.length > 1e-6: p = core + d.normalized() * r
        for i in range(3):
            j, k = (i + 1) % 3, (i + 2) % 3; p[i] += u[i] * bulge[i] * (1 - u[j] ** 2) * (1 - u[k] ** 2)
        v.co = p
    m.add(bm, mat, col, at(c, rot), smooth=80)


def Seating(seats, col, trim=None, cushions=(), wide=0.60):
    """An armchair (1) or a loveseat (2), to go with the couch: as deep and as high."""
    m = Model('Seating'); W = seats * wide; A = 0.19; trim = trim or shade(col, 0.8)
    for x in (-1, 1):
        for y in (-0.33, 0.33): m.lathe([(0.018, 0), (0.030, 0.10), (0, 0.10)], 'Wood', '#4e2f1d', c=(x * (W / 2 + 0.08), y, 0), seg=16)
        puff(m, (x * (W / 2 + A / 2), -0.01, 0.35), (A, 0.80, 0.52), 'Cloth', col, 0.075, (0.012, 0.01, 0.012))
        m.ring((x * (W / 2 + A / 2), -0.412, 0.50), 0.055, 0.005, 'Cloth', trim, rot=(90, 0, 0), seg=30, sides=6)
    puff(m, (0, 0, 0.23), (W + 0.06, 0.76, 0.26), 'Cloth', shade(col, 0.92), 0.03)
    puff(m, (0, 0.33, 0.55), (W + 0.10, 0.20, 0.82), 'Cloth', col, 0.08, (0, 0.02, 0.01), (-7, 0, 0))
    for i in range(seats):
        x = (i - (seats - 1) / 2) * wide
        puff(m, (x, -0.075, 0.425), (wide - 0.012, 0.66, 0.165), 'Cloth', shade(col, 1.06), 0.05, (0, 0.012, 0.022)); puff(m, (x, 0.185, 0.70), (wide - 0.02, 0.17, 0.46), 'Cloth', shade(col, 1.04), 0.07, (0, 0.035, 0.01), (-10, 0, 0))
    for x, c, a in cushions: puff(m, (x, 0.06, 0.66), (0.36, 0.11, 0.34), 'Cloth', c, 0.05, (0, 0.03, 0), (-16, a, a * 0.8))
    return m


def Ottoman(col):
    m = Model('Ottoman')
    for x in (-1, 1):
        for y in (-1, 1): m.lathe([(0.016, 0), (0.026, 0.12), (0, 0.12)], 'Wood', '#4e2f1d', c=(x * 0.25, y * 0.17, 0), seg=16)
    puff(m, (0, 0, 0.25), (0.62, 0.45, 0.24), 'Cloth', col, 0.06, (0.008, 0.008, 0.03)); return m


def CoffeeTable(w=1.05, d=0.52, round_=False):
    """Low, with a shelf under it for the magazines."""
    m = Model('CoffeeTable'); wood, top = '#7a4a28', '#8f5a34'
    if round_:
        r = w / 2; m.lathe([(0, 0.365), (r - 0.03, 0.365), (r, 0.38), (r, 0.395), (r - 0.012, 0.405), (0, 0.405)], 'Wood', top, seg=56); m.lathe([(0, 0.13), (r * 0.72, 0.13), (r * 0.72, 0.15), (0, 0.15)], 'Wood', wood, seg=48)
        for k in range(4): a = math.pi / 4 + k * math.pi / 2; m.tube([(r * 0.62 * math.cos(a), r * 0.62 * math.sin(a), 0.37), (r * 0.80 * math.cos(a), r * 0.80 * math.sin(a), 0)], 0.021, 'Wood', wood, seg=14)
        return m
    m.box((0, 0, 0.385), (w, d, 0.036), 'Wood', top, bevel=0.012, seg=3); m.box((0, 0, 0.345), (w - 0.10, d - 0.09, 0.05), 'Wood', wood, bevel=0.004); m.box((0, 0, 0.13), (w - 0.10, d - 0.09, 0.018), 'Wood', wood, bevel=0.004)
    for x in (-1, 1):
        for y in (-1, 1): m.box((x * (w / 2 - 0.055), y * (d / 2 - 0.05), 0.185), (0.048, 0.048, 0.37), 'Wood', wood, bevel=0.008)
    for k in range(3): m.box((-0.2 + 0.01 * k, 0.0, 0.145 + k * 0.012), (0.22, 0.29, 0.010), 'Paint', ('#c0392f', '#28507a', '#e0a93a')[k], bevel=0.002, seg=1, rot=(0, 0, 6 * k - 5))
    return m


def SofaTable(w=1.9):
    """Long and narrow, for behind the couch: its back is all that you'd see of that from the hallway."""
    m = Model('SofaTable'); d, h = 0.30, 0.76; wood, top = '#6b4326', '#8f5a34'
    m.box((0, 0, h - 0.016), (w, d, 0.032), 'Wood', top, bevel=0.008, seg=3); m.box((0, 0, h - 0.085), (w - 0.07, d - 0.05, 0.11), 'Wood', wood, bevel=0.004); m.box((0, 0, 0.16), (w - 0.07, d - 0.04, 0.022), 'Wood', wood, bevel=0.004)
    for x in (-1, 1):
        for y in (-1, 1): m.box((x * (w / 2 - 0.045), y * (d / 2 - 0.035), h / 2 - 0.015), (0.045, 0.045, h - 0.03), 'Wood', wood, bevel=0.007)
    for x in (-w / 3 + 0.01, 0, w / 3 - 0.01): m.box((x, -d / 2 + 0.022, h - 0.085), (w / 3 - 0.06, 0.012, 0.082), 'Wood', shade(top, 0.95), bevel=0.004); m.ball((x, -d / 2 + 0.008, h - 0.085), 0.012, 'Steel', BRASS, seg=14)
    r = random.Random(4); x = -w / 2 + 0.12
    while x < -0.12:
        t = r.uniform(0.022, 0.05); q = r.uniform(0.21, 0.30); m.box((x + t / 2, -0.01, 0.172 + q / 2), (t - 0.002, 0.18, q), 'Leather', r.choice(['#7a2f2a', '#28507a', '#3d6b43', '#c99a3a', '#5a3f7a', '#d9d0b8', '#a8552e']), bevel=0.003, seg=1); x += t
    for x, c in ((0.24, '#b98650'), (0.66, '#a87440')):  # baskets
        m.box((x, 0, 0.29), (0.36, 0.23, 0.23), 'Cloth', c, bevel=0.03, seg=3); m.box((x, 0, 0.402), (0.375, 0.245, 0.022), 'Cloth', shade(c, 0.8), bevel=0.009); m.box((x, -0.12, 0.33), (0.09, 0.012, 0.03), 'Cloth', INK, bevel=0.01)
    return m


def TableLamp(col='#1f7a80'):
    """The one from the side table, without the table."""
    m = Model('Lamp'); m.lathe([(0.075, 0), (0.078, 0.012), (0.03, 0.03), (0.05, 0.07), (0.072, 0.13), (0.055, 0.20), (0.022, 0.245), (0.018, 0.27), (0, 0.27)], 'Gloss', col, seg=36); m.cyl((0, 0, 0.30), 0.008, 0.08, 'Steel', BRASS)
    shape = [(0.165, 0.29), (0.115, 0.50)]; m.lathe(shape, 'Shade', '#efdcb8', seg=40, caps=False); m.lathe([(r - 0.002, z) for r, z in shape][::-1], 'Shade', '#efdcb8', seg=40, caps=False); m.ball((0, 0, 0.37), 0.03, 'Glow', '#ffd9a0', seg=14); return m


def SideTable():
    m = Model('Side'); m.lathe([(0, 0.53), (0.23, 0.53), (0.24, 0.54), (0.24, 0.553), (0.23, 0.56), (0, 0.56)], 'Wood', '#8f5a34', seg=44)
    for k in range(3): a = k * math.tau / 3 + 0.5; m.tube([(0.10 * math.cos(a), 0.10 * math.sin(a), 0.535), (0.20 * math.cos(a), 0.20 * math.sin(a), 0)], 0.014, 'Wood', '#6b4326', seg=12)
    return m


def Framed(name, w, h, col='#3a2417', mount='#f2ecdc'):
    m = Model('Framed'); m.box((0, 0.006, 0), (w + 0.10, 0.024, h + 0.10), 'Wood', col, bevel=0.007); m.box((0, -0.0055, 0), (w + 0.045, 0.004, h + 0.045), 'Paint', mount, bevel=0.001, seg=1); picture(m, name, (0, -0.0085, 0), w, h); return m


def Oval(W, D, tones):
    """A braided rug, in rings."""
    m = Model('Rug'); n = len(tones); keep, m.place = m.place, scale(W / 2, D / 2, 1); z = 0.0145
    m.lathe([(1.0, 0), (1.0, z - 0.003), (0.985, z)], 'Cloth', tones[-1], seg=90, caps=False)
    for i, c in enumerate(tones): m.lathe([((i + 1) / n - (0.015 if i == n - 1 else 0), z), ((i + 0.5) / n, z + 0.003), (max(i / n, 1e-4), z)], 'Cloth', c, seg=90, caps=False)
    m.place = keep; return m


def Runner(w, d, col='#7a2f2a'):
    m = Model('Runner'); m.box((0, 0, 0.005), (w, d, 0.010), 'Cloth', col, bevel=0.003)
    for s in (-1, 1):
        for q, c, t in ((0.06, '#e0a93a', 0.022), (0.105, '#1f4d4a', 0.03)): m.box((s * (w / 2 - q), 0, 0.0106), (t, d - 0.12, 0.002), 'Cloth', c); m.box((0, s * (d / 2 - q), 0.0107), (w - 0.12, t, 0.002), 'Cloth', c)
        for i in range(int(w / 0.022)): m.box((-w / 2 + 0.011 + i * 0.022, s * (d / 2 + 0.022), 0.003), (0.008, 0.045, 0.004), 'Cloth', '#e8dfc8')
    k = int(d / 0.42)
    for i in range(k): y = (i - (k - 1) / 2) * 0.42; m.box((0, y, 0.0108), (0.17, 0.17, 0.002), 'Cloth', '#e0a93a', rot=(0, 0, 45)); m.box((0, y, 0.0116), (0.10, 0.10, 0.002), 'Cloth', '#1f4d4a', rot=(0, 0, 45))
    return m


def Fireplace(tall=TALL):
    """Red brick up to the ceiling, a mantel, and a fire. Its back is at y = 0."""
    m = Model('Fireplace'); r = random.Random(6); mortar = '#8d7f70'; W, H, D = 1.56, 1.16, 0.34; ow, oh = 0.74, 0.70; bh, bw, g = 0.066, 0.205, 0.009
    m.box((0, -0.27, 0.035), (W + 0.16, 0.60, 0.07), 'Stone', '#8f8a84', bevel=0.012)
    def bricks(x0, x1, z0, z1, y, deep, hole=None, side=False):
        z, row = z0, 0
        while z + bh < z1 + 0.02:
            x = x0 - (bw / 2 if row % 2 else 0)
            while x < x1 - 0.01:
                a, b = max(x, x0), min(x + bw - g, x1)
                if b - a > 0.03:
                    spans = [(a, b)]
                    if hole and z < hole[1]: spans = [s for s in ((a, min(b, -hole[0] / 2)), (max(a, hole[0] / 2), b)) if s[1] - s[0] > 0.025]
                    for p, q in spans: m.box(((p + q) / 2, y - r.uniform(0, 0.005), z + bh / 2), (q - p, deep, bh - g), 'Stone', shade(r.choice(['#a8482f', '#9a3f2a', '#b4553a', '#8a3a28', '#a34a34']), r.uniform(0.9, 1.1)), bevel=0.005, seg=1)
                x += bw
            z += bh; row += 1
    for s in (-1, 1): m.box((s * (ow / 2 + (W - ow) / 4), -D / 2, 0.07 + H / 2), ((W - ow) / 2 - 0.012, D - 0.02, H), 'Stone', mortar)
    m.box((0, -D / 2, 0.07 + oh + (H - oh) / 2), (ow, D - 0.02, H - oh), 'Stone', mortar); bricks(-W / 2, W / 2, 0.07, 0.07 + H, -D + 0.012, 0.03, (ow, 0.07 + oh))
    for s in (-1, 1):  # its sides
        keep, m.place = m.place, m.place @ move(s * (W / 2 - 0.012), -D / 2, 0) @ turn(z=90 * s); bricks(-D / 2 + 0.01, D / 2, 0.07, 0.07 + H, 0.0, 0.03); m.place = keep
    m.box((0, -0.02, 0.07 + oh / 2), (ow, 0.03, oh), 'Stone', '#1c1714'); [m.box((s * (ow / 2 + 0.002), -D / 2, 0.07 + oh / 2), (0.02, D - 0.05, oh), 'Stone', '#2a201b') for s in (-1, 1)]
    top = 0.07 + H; m.box((0, -D / 2 - 0.035, top + 0.045), (W + 0.18, D + 0.09, 0.085), 'Wood', '#6b4326', bevel=0.012, seg=3); m.box((0, -D / 2 - 0.01, top - 0.012), (W + 0.06, D + 0.04, 0.04), 'Wood', '#5a371f', bevel=0.008)
    m.box((0, -0.11, (top + 0.08 + tall) / 2), (1.18, 0.20, tall - top - 0.08), 'Stone', mortar); bricks(-0.60, 0.60, top + 0.09, tall - 0.01, -0.215, 0.03)
    for s in (-1, 1): keep, m.place = m.place, m.place @ move(s * 0.59, -0.115, 0) @ turn(z=90 * s); bricks(-0.10, 0.11, top + 0.09, tall - 0.01, 0.0, 0.03); m.place = keep
    # Grate, logs and flames.
    for x in (-0.2, 0, 0.2): m.box((x, -0.18, 0.115), (0.016, 0.22, 0.016), 'Plastic', INK); m.box((x, -0.29, 0.15), (0.016, 0.016, 0.09), 'Plastic', INK)
    for p, a, c in (((0, -0.22, 0.155), 4, '#4a2d1b'), ((0.02, -0.13, 0.155), -5, '#5a3822'), ((-0.02, -0.17, 0.225), 11, '#3a2417')): m.cyl(p, 0.043, 0.46, 'Wood', c, rot=(0, 90, a), seg=14, bevel=0.006)
    for x, y, h, w, c in ((-0.14, -0.15, 0.27, 0.060, '#a82a04'), (0.0, -0.14, 0.38, 0.080, '#b03205'), (0.13, -0.15, 0.29, 0.060, '#a82a04'), (-0.07, -0.19, 0.21, 0.042, '#c25a08'), (0.05, -0.20, 0.25, 0.046, '#c86209'), (0.20, -0.15, 0.17, 0.040, '#a02603'), (-0.21, -0.15, 0.16, 0.040, '#a02603'), (0.01, -0.23, 0.13, 0.030, '#d08a18')):
        way = [Vector((x + 0.022 * math.sin(k * 0.8 + x * 30) * k / 10, y, 0.19 + h * k / 10)) for k in range(11)]; fat = [w * (0.55, 0.85, 1.0, 0.98, 0.86, 0.70, 0.52, 0.36, 0.22, 0.10, 0.02)[k] for k in range(11)]
        for k in range(10): m.cyl((way[k] + way[k + 1]) / 2, fat[k], (way[k + 1] - way[k]).length * 1.01, 'Glow', c, r2=fat[k + 1], seg=14)
    for x in (0.60, 0.65): m.tube([(x, -0.40, 0.09), (x, -0.40, 0.72)], 0.006, 'Steel', BRASS, seg=8)
    return m


def Bench():
    """For the front door: to sit on while you take your shoes off, with those under it."""
    m = Model('Bench'); m.box((0, 0, 0.43), (0.86, 0.34, 0.035), 'Wood', '#8f5a34', bevel=0.008); puff(m, (0, 0, 0.475), (0.82, 0.32, 0.075), 'Cloth', '#1f6f6a', 0.03, (0, 0, 0.012)); m.box((0, 0, 0.14), (0.80, 0.30, 0.02), 'Wood', '#6b4326', bevel=0.004)
    for x in (-1, 1): m.box((x * 0.405, 0, 0.21), (0.04, 0.32, 0.42), 'Wood', '#6b4326', bevel=0.008)
    return m
