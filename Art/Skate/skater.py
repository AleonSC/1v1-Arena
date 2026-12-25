"""The skater, on Heist's skeleton of 17 bones, and the people on the banks. SkaterPose.cs and SkateFolk.cs move them.

Everything they wear is one material, Suit. Its texture coordinates carry something else than a texture:
  the skater   u: 1 where the suit takes the player's colour
  onlookers    u: how far an arm waves; v: 1 where the coat takes a colour of its own
Paint anything in a TINT (or a shade() of it) and it goes in there by itself.
"""
from base import *
import people  # Heist's
from people import limb

TINT = (1.0, 0.0, 1.0)  # nobody wears magenta
WHITE, NAVY, BLACK, FACE, HAIR = '#eef0ee', '#141a26', '#0e1013', '#d9a184', '#4a2e1c'


def tint(k): return (k, 0.0, k)


def sort_tints(m, v=0.0, waves=()):
    """TINT to grey, with the mark in the texture coordinates."""
    for (part, mat), b in m.bins.items():
        if mat not in ('Suit', 'One', 'Two'): continue
        for i, c in enumerate(b['c']):
            t = c[1] == 0.0 and c[0] == c[2] and c[0] > 0.01
            b['c'][i] = (c[0], c[0], c[0], c[3]) if t else c
            b['uv'][i] = ((1.0 if part in waves else 0.0), 1.0 if t else 0.0) if v else ((1.0 if t else 0.0), 0.0)


def body(m, shapes, voxel, faces, cuts, paint, part):
    """Melted shapes, cut cleanly along some planes so that stripes come out straight. cuts: (point, normal, how near)."""
    me = kit.melt(shapes, voxel, 4, faces)
    bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    for p, n, near in cuts:
        p, n = Vector(p), Vector(n).normalized()
        fs = [f for f in bm.faces if (f.calc_center_median() - p).length < near]
        geom = list({v for f in fs for v in f.verts}) + list({e for f in fs for e in f.edges}) + fs
        bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-5, plane_co=p, plane_no=n)
    kept, m.part = m.part, part
    m.add(bm, 'Suit', '#ffffff', None, 85, paint=paint)
    m.part = kept


TALL = 1.78
K = TALL / 1.8


def Skater():
    sk = people.bones(TALL, 0.172, 0.095)
    m = Model('Skater')
    z = lambda v: v * K
    shapes = [((0, 0.012, z(1.37)), (0.168, 0.112, 0.16)), ((0, 0.0, z(1.43)), (0.16, 0.105, 0.09)), ((0, 0.008, z(1.20)), (0.142, 0.102, 0.16)), ((0, 0.018, z(1.04)), (0.148, 0.112, 0.12)), ((0, 0.02, z(1.46)), (0, 0.01, z(1.58)), 0.066, 0.056)]
    cuts = []
    for n in 'LR':
        s = 1 if n == 'L' else -1
        A, F, L, S = 'Arm' + n, 'Fore' + n, 'Leg' + n, 'Shin' + n
        shapes += [limb(sk, A, 0.06, 0.044), (sk[A][0] + Vector((-s * 0.02, 0, 0.0)), 0.067), limb(sk, F, 0.044, 0.031), limb(sk, L, 0.098, 0.064), ((s * 0.088, 0.042, z(0.96)), (0.086, 0.088, 0.1)), limb(sk, S, 0.061, 0.043),
                   (sk[L][0].lerp(sk[L][1], 0.35) + Vector((s * 0.012, -0.025, 0)), (0.082, 0.082, 0.15)), ((sk[S][0] + sk[S][1]) / 2 + Vector((0, 0.026, 0.07)), (0.05, 0.052, 0.1))]
        for b, qs, near in ((A, (0.52, 0.70), 0.12), (L, (0.50, 0.60), 0.17)):
            p, q = sk[b][0], sk[b][1]
            cuts += [(p.lerp(q, t), q - p, near) for t in qs]
        cuts.append((sk[F][0].lerp(sk[F][1], 0.82), sk[F][1] - sk[F][0], 0.1))
    cuts += [((0, 0, z(1.19)), (0, 0, 1), 0.2), ((0, 0, z(1.33)), (0, 0, 1), 0.23), ((0, 0, z(1.52)), (0, 0, 1), 0.12)]

    def paint(p):
        side = 'L' if p.x > 0 else 'R'
        near = lambda b: people.seg_distance(np.array(p)[None], np.array(sk[b][0]), np.array(sk[b][1]))[0]
        along = lambda b: (p - sk[b][0]).dot(sk[b][1] - sk[b][0]) / (sk[b][1] - sk[b][0]).length_squared
        if p.z < z(0.9) or near('Leg' + side) < 0.05:
            if p.z < z(0.55): return (NAVY, LYCRA)
            t = along('Leg' + side)
            return (WHITE, LYCRA) if 0.50 < t < 0.60 else (NAVY, LYCRA) if t >= 0.60 else (TINT, LYCRA)
        if near('Fore' + side) < 0.055 and abs(p.x) > 0.2: return (WHITE, LYCRA) if along('Fore' + side) > 0.82 else (TINT, LYCRA)
        if near('Arm' + side) < 0.075 and abs(p.x) > 0.19: return (WHITE, LYCRA) if 0.52 < along('Arm' + side) < 0.70 else (TINT, LYCRA)
        if z(1.19) < p.z < z(1.33): return (WHITE, LYCRA)
        return (NAVY, LYCRA) if p.z > z(1.52) else (TINT, LYCRA)
    body(m, shapes, 0.0135, 9000, cuts, paint, 'Soft')
    # A zip, and a number on the back.
    m.part = 'Chest'
    for n in '12':  # SkaterModel.cs shows the right one
        cu = bpy.data.curves.new('n', 'FONT'); cu.body, cu.size, cu.extrude, cu.offset, cu.align_x, cu.align_y, cu.resolution_u = n, 0.17, 0.004, 0.006, 'CENTER', 'CENTER', 3
        m.add_mesh(kit.evaluated(kit.temp(cu)), ('One', 'Two')[int(n) - 1], NAVY, at((0, 0.124, z(1.262)), (92, 0, 180)), smooth=30, alpha=LYCRA)
    m.part = 'Neck'
    m.lathe([(0.066, 0.0), (0.086, 0.012), (0.094, 0.05), (0.086, 0.086), (0.066, 0.096)], 'Suit', TINT, (0, 0.014, z(1.482)), seg=26, rot=(-6, 0, 0), alpha=WOOL)  # the scarf; its ends fly behind (SkateScarf.cs)
    m.lathe([(0.07, 0.0), (0.088, 0.01), (0.088, 0.036), (0.066, 0.048)], 'Suit', WHITE, (0, 0.008, z(1.548)), seg=26, rot=(-6, 0, 0), alpha=WOOL)
    # Head: a face, clear glasses, a knitted hat.
    m.part = 'Head'
    h = z(1.7)
    face = [((0, 0.012, h + 0.012), (0.082, 0.098, 0.108)), ((0, -0.028, h - 0.066), (0.055, 0.058, 0.044)), ((0, -0.087, h - 0.018), (0.012, 0.016, 0.022)), ((0, 0.018, h - 0.09), (0, 0.016, h - 0.16), 0.052, 0.056), ((0.045, -0.05, h - 0.035), (0.024, 0.024, 0.022)), ((-0.045, -0.05, h - 0.035), (0.024, 0.024, 0.022))]
    def skin(p):
        if p.y > 0.03 and p.z > h - 0.09: return (HAIR, WOOL)
        return (rgb('#dd9a80'), SKIN) if math.hypot(abs(p.x) - 0.047, p.z - h + 0.036) < 0.016 and p.y < -0.05 else (FACE, SKIN)
    m.add_mesh(kit.melt(face, 0.0095, 5, 2600), 'Suit', FACE, None, smooth=80, paint=skin, alpha=SKIN)
    m.tube([(-0.024, -0.073, h - 0.060), (-0.012, -0.0815, h - 0.0665), (0.0, -0.084, h - 0.068), (0.012, -0.0815, h - 0.0665), (0.024, -0.073, h - 0.060)], [0.0012, 0.0036, 0.0042, 0.0036, 0.0012], 'Suit', '#8a3b34', seg=6, alpha=SKIN)
    # Skating glasses, all round.
    def lens(u, v, k=1.0):
        q = math.radians(78) * (2 * u - 1); dip = 0.012 * math.exp(-(q / 0.16) ** 2)
        return Vector((math.sin(q) * 0.0885 * k, 0.012 - math.cos(q) * 0.1115 * k, h + 0.036 - v * (0.046 - 0.016 * abs(2 * u - 1) ** 2) + dip * v))
    m.cloth(lens, 18, 3, 'Suit', '#20140c', 0.004, alpha=SHELL, smooth=70)
    m.tube([lens(i / 14, 0.0, 1.015) for i in range(15)], 0.0042, 'Suit', WHITE, seg=5, alpha=SHELL)
    c = (0, 0.014, h + 0.036)
    knit = lambda a, t: 1 + 0.022 * (1 if math.cos(a * 22) > 0 else -1)
    m.lathe([(0.099, 0.030), (0.102, 0.05), (0.099, 0.08), (0.086, 0.108), (0.06, 0.129), (0.028, 0.139), (0.0, 0.141)], 'Suit', TINT, c, seg=44, size=(0.9, 1.04, 1), rot=(8, 0, 0), alpha=WOOL)
    m.lathe([(0.098, 0.0), (0.111, 0.006), (0.114, 0.026), (0.111, 0.046), (0.099, 0.052)], 'Suit', WHITE, c, seg=66, size=(0.9, 1.04, 1), rot=(8, 0, 0), alpha=WOOL, wave=knit, smooth=50)
    m.ball((0, 0.036, h + 0.196), 0.04, 'Suit', WHITE, seg=14, alpha=WOOL)
    for n in 'LR':
        s = 1 if n == 'L' else -1
        # Mittens.
        w, e = sk['Hand' + n][:2]
        m.part = 'Hand' + n
        d = (e - w).normalized(); out = Vector((s, 0.35, 0)).normalized(); fwd = d.cross(out).normalized() * -s
        if fwd.y > 0: fwd = -fwd
        m.blob([(w + d * 0.01, w + d * 0.07, 0.034, 0.042), (w + d * 0.07, w + d * 0.118, 0.042, 0.030), (w + d * 0.045 + fwd * 0.024, w + d * 0.095 + fwd * 0.05, 0.018, 0.015)], 'Suit', NAVY, 0.009, 3, 620, alpha=WOOL)
        q = [math.degrees(v) for v in d.to_track_quat('Z', 'Y').to_euler()]
        m.lathe([(0.034, -0.03), (0.041, -0.026), (0.042, 0.012), (0.036, 0.018)], 'Suit', TINT, tuple(w), rot=q, seg=18, alpha=WOOL)
        # The skates: a low boot on a blade longer than itself.
        a = sk['Foot' + n][0]
        m.part = 'Soft'
        m.blob([(a + Vector((0, 0.006, 0.10)), a, 0.05, 0.047), (a + Vector((0, 0.012, -0.034)), a + Vector((s * 0.004, -0.115, -0.04)), 0.043, 0.041), (a + Vector((s * 0.004, -0.135, -0.045)), (0.041, 0.062, 0.034))], 'Suit', BLACK, 0.0105, 3, 1700, alpha=LEATHER, paint=lambda p, a=a: (WHITE, LEATHER) if p.z > a.z + 0.115 else (BLACK, LEATHER))
        m.part = 'Foot' + n
        x, y = a.x + s * 0.004, a.y - 0.055
        m.tube([(x - 0.03, y - 0.055, 0.108), (x + 0.03, y - 0.055, 0.108)], 0.005, 'Suit', WHITE, seg=5, alpha=WOOL)
        for i in range(3): m.tube([(x - 0.028, y - 0.03 - i * 0.03, 0.108 - i * 0.013), (x, y - 0.034 - i * 0.03, 0.117 - i * 0.013), (x + 0.028, y - 0.03 - i * 0.03, 0.108 - i * 0.013)], 0.004, 'Suit', WHITE, seg=5, alpha=WOOL)
        m.box((x, y + 0.075, 0.004), (0.062, 0.07, 0.022), 'Suit', '#2a2d32', 0.004, alpha=LEATHER); m.box((x, y - 0.075, 0.004), (0.07, 0.10, 0.018), 'Suit', '#2a2d32', 0.004, alpha=LEATHER)
        for dy in (0.075, -0.075): m.cyl((x, y + dy, -0.022), 0.012, 0.04, 'Suit', '#c9ced4', seg=10, alpha=STEEL)
        m.cyl((x, y - 0.005, -0.043), 0.0095, 0.40, 'Suit', '#c9ced4', rot=(90, 0, 0), seg=10, alpha=STEEL)
        m.slab([(0.215, 0.0), (0.185, -0.028), (-0.20, -0.028), (-0.245, -0.012), (-0.25, 0.006), (-0.235, 0.006)], 0.0028, 'Suit', '#e8edf2', at((x - 0.0014, y - 0.01, -0.047), (90, 0, 90)), alpha=STEEL)
    m.shade_corners(0.35, 0.5, rays=14)
    sort_tints(m)
    return m, sk


BLADE = 0.075  # from the sole down to the ice

# ---------------------------------------------------------------- onlookers

COATS = ['#2c3e5a', '#5a2a26', '#3d4a36', '#6b5236', '#2a2c33', '#7a6a58', '#53304a', '#23504e']


def Folk():
    """Ten people wrapped up warm, a few hundred triangles each: parts P0 to P9, all standing at the origin."""
    m = Model('Folk')
    r = np.random.default_rng(5)
    for i in range(10):
        kid = i in (3, 7)
        t = 0.68 if kid else (0.95, 1.05, 1.0, 0, 0.93, 1.08, 0.97, 0, 1.02, 0.9)[i]
        body_, wave = f'P{i}', f'W{i}'
        hat, scarf, legs = ('#b3322c', '#e8e2d2', '#2b3a55', '#d9882c', '#5a2f52', '#2f2a26', '#c9c2b4', '#1f6a5a', '#7a2c2c', '#38506a')[i], ('#e8e2d2', '#b3322c', '#d9882c', '#2f6fb0', '#e8d9b0', '#7a2c2c', '#d0573a', '#e8e2d2', '#3d7a4a', '#c9a24a')[i], ('#1b1e26', '#2a2622', '#20242c')[i % 3]
        wide = 1.0 + (0.12 if i in (1, 5, 8) else 0)
        m.part = body_
        m.place = kit.scale(t)
        F = dict(alpha=WOOL)
        skirt = i in (0, 4, 6, 9)
        for s in (-1, 1):
            m.tube([(s * 0.085, 0, 0.72), (s * 0.095, 0.0, 0.08)], [0.085, 0.062], 'Suit', legs, seg=6, caps=False, **F)
            m.tube([(s * 0.095, 0.05, 0.05), (s * 0.10, -0.13, 0.04)], [0.06, 0.05], 'Suit', '#15130f', seg=6, **F)
        low = 0.42 if skirt else 0.66
        m.lathe([(0.225 * wide, low), (0.20 * wide, 0.86), (0.175 * wide, 1.08), (0.20 * wide, 1.30), (0.165 * wide, 1.43), (0.07, 1.50)], 'Suit', TINT, seg=12, size=(1, 0.72, 1), caps=False, **F)
        m.lathe([(0.0, low + 0.05), (0.22 * wide, low + 0.0)], 'Suit', tint(0.35), seg=12, size=(1, 0.72, 1), caps=False, **F)
        if i % 3 == 0: m.lathe([(0.185 * wide, 1.02), (0.187 * wide, 1.07)], 'Suit', '#1b1712', seg=12, size=(1.02, 0.74, 1), caps=False, **F)
        m.lathe([(0.075, 1.42), (0.125, 1.45), (0.13, 1.52), (0.09, 1.57)], 'Suit', scarf, seg=10, size=(1, 0.92, 1), caps=False, **F)
        m.tube([(0.05, -0.13, 1.47), (0.06, -0.165, 1.32), (0.055, -0.16, 1.12)], [0.035, 0.042, 0.045], 'Suit', scarf, seg=5, flat=0.5, **F)
        h = 1.66
        m.ball((0, 0, h), (0.092, 0.103, 0.122), 'Suit', ('#dba488', '#c98e72', '#e3b79e', '#a56f52')[i % 4], seg=10, alpha=SKIN)
        m.ball((0, -0.105, h - 0.01), 0.018, 'Suit', '#d98d78', seg=5, alpha=SKIN)
        for s in (-1, 1): m.box((s * 0.036, -0.094, h + 0.018), (0.016, 0.012, 0.016), 'Suit', '#1a1512', alpha=SHELL)
        if i in (1, 5): m.lathe([(0.15, 0.03), (0.155, 0.045), (0.11, 0.06), (0.105, 0.17), (0.0, 0.18)], 'Suit', hat, (0, 0, h), seg=12, **F)  # a brim
        elif i == 8: m.ball((0, -0.015, h + 0.07), (0.122, 0.145, 0.055), 'Suit', hat, seg=10, **F)  # a flat cap
        elif i == 4: m.lathe([(0.125, -0.13), (0.122, 0.0), (0.112, 0.08), (0.06, 0.13), (0, 0.142)], 'Suit', hat, (0, 0.018, h), seg=12, rot=(-10, 0, 0), **F)
        else:
            m.lathe([(0.108, 0.02), (0.114, 0.03), (0.114, 0.065), (0.104, 0.075), (0.088, 0.12), (0.045, 0.15), (0, 0.155)], 'Suit', hat, (0, 0.012, h), seg=12, **F)
            if i != 6: m.ball((0, 0.015, h + 0.175), 0.036, 'Suit', '#eeeae0', seg=6, **F)
        # Arms: some wave, some have their hands in their pockets, one holds a cup, one a flag.
        for s in (-1, 1):
            sh = Vector((s * 0.185 * wide, 0, 1.38))
            up = i in (3, 7, 5) or (i in (2, 9) and s > 0)
            m.part = wave if up else body_
            if up: el, wr = sh + Vector((s * 0.13, -0.05, 0.20)), sh + Vector((s * 0.12, -0.10, 0.47))
            elif i in (0, 6): el, wr = sh + Vector((s * 0.07, 0.02, -0.27)), sh + Vector((s * -0.05, -0.24, -0.22))
            else: el, wr = sh + Vector((s * 0.10, 0.04, -0.27)), sh + Vector((s * 0.0, -0.10, -0.46))
            m.tube([sh, el, wr], [0.068, 0.058, 0.048], 'Suit', TINT, seg=6, **F)
            m.ball(tuple(wr + (wr - el).normalized() * 0.04), 0.046, 'Suit', scarf, seg=6, **F)
            if i == 9 and s > 0:
                p = wr + Vector((0, -0.02, 0.02)); m.tube([p - Vector((0, 0, 0.05)), p + Vector((0, 0, 0.62))], 0.009, 'Suit', '#8a7a5a', seg=4, **F)
                for k, c in enumerate(('#2a4f94', '#eceae2', '#b3262a')): m.quad([(p.x, p.y, p.z + 0.30 + k * 0.1), (p.x + 0.42, p.y + 0.03, p.z + 0.27 + k * 0.1), (p.x + 0.42, p.y + 0.03, p.z + 0.37 + k * 0.1), (p.x, p.y, p.z + 0.40 + k * 0.1)], 'Suit', c, cuts=1, alpha=WOOL)
            if i in (0, 6) and s > 0: m.part = body_; m.cyl((0, -0.27, 1.19), 0.036, 0.09, 'Suit', '#eceae2', seg=8, alpha=SHELL)
        m.place = Matrix.Identity(4)
    # Corners dark, one at a time.
    out = Model('Folk')
    for i in range(10):
        one = Model('x'); one.bins = {k: v for k, v in m.bins.items() if k[0] in (f'P{i}', f'W{i}')}
        one.shade_corners(0.35, 0.45, rays=10); sort_tints(one, 1.0, (f'W{i}',))
        for (p, mat), b in one.bins.items():
            t = Model('y'); t.bins = {(f'P{i}', mat): b}; out.merge(t, Matrix.Identity(4))
    return out
