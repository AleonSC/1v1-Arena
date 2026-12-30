"""What's won online, for the attic (attic.py): one for every so many matches. Each stands on its foot in the middle of the floor and faces -y, as everything here does.

    python3 trophies.py drape N    the dust sheet over trophy N, 0 to 8: dropped on it, and left to fall. A minute  -> work/
    python3 trophies.py            -> Trophies.fbx: 'T0' to 'T8', and 'Sheet0' to 'Sheet8' over them
    python3 trophies.py look 64    a picture of all of them -> work/trophies.png

How many it takes and what they're called is in Trophies.cs. The last one is only a pedestal here: whoever stands on it is made of gold by the game (DenKid.Gild), in what they have on.
"""
import math
from base import *
import kid, props
from stored import stored

WHITE, GOLD_ = '#f2eee4', '#d9a441'
GOLD, SILVER, BRONZE, TIN = '#e8b33a', '#d3d8de', '#b9743c', '#b4b8b6'
# how many matches, what it's called, and what makes it
LIST = []


def won(count, name):
    def keep(f): LIST.append((count, name, f)); return f
    return keep


def foot(m, count, w=0.21, col='#4a2c19', high=0.066):
    """Dark wood in two steps, with a brass plate that says how many it took."""
    m.box((0, 0, 0.018), (w, w, 0.036), 'Wood', shade(col, 0.9), bevel=0.006); m.box((0, 0, 0.036 + (high - 0.036) / 2), (w * 0.84, w * 0.84, high - 0.036), 'Wood', col, bevel=0.007)
    m.box((0, -w / 2 - 0.0005, 0.018), (w * 0.60, 0.003, 0.026), 'Steel', '#d9a441', bevel=0.001, seg=1); m.text('%d WIN%s' % (count, 'S' * (count > 1)), (0, -w / 2 - 0.0022, 0.0175), 0.0185, 'Rubber', '#1c120a', 0.0005, fine=3)
    return high


@won(1, "Beginner's Luck")
def Soup(m):
    """A soup can with two spoons for handles."""
    z = foot(m, 1, 0.18, '#b98650'); r = 0.056; h = 0.150; rows = [(r - 0.004, 0), (r + 0.002, 0.002), (r + 0.002, 0.007), (r - 0.001, 0.010)]
    for k in range(5): rows += [(r - 0.001, 0.016 + k * 0.004), (r - 0.003, 0.018 + k * 0.004)]
    for k in range(5): rows += [(r - 0.003, h - 0.038 + k * 0.004), (r - 0.001, h - 0.036 + k * 0.004)]
    rows += [(r - 0.001, h - 0.010), (r + 0.002, h - 0.007), (r + 0.002, h - 0.001), (r - 0.003, h), (r - 0.005, h - 0.004), (r - 0.005, 0.02), (0, 0.02)]
    m.lathe(rows, 'Steel', TIN, c=(0, 0, z), seg=48); m.lathe([(r - 0.0005, 0.036), (r + 0.0008, 0.037), (r + 0.0008, h - 0.040), (r - 0.0005, h - 0.039)], 'Paint', '#c0392f', c=(0, 0, z), seg=48, caps=False); m.lathe([(r + 0.0012, 0.062), (r + 0.0014, 0.063), (r + 0.0014, 0.108), (r + 0.0012, 0.109)], 'Paint', '#f2eee4', c=(0, 0, z), seg=48, caps=False)
    for i, c in enumerate('No.1'): a = math.radians((i - 1.5) * 22); m.text(c, ((r + 0.0018) * math.sin(a), -(r + 0.0018) * math.cos(a), z + 0.085), 0.044, 'Paint', '#c0392f', 0.0006, rot=(90, 0, math.degrees(a)))
    for s in (-1, 1):
        m.tube([(s * r, 0, z + 0.034), (s * (r + 0.030), 0, z + 0.040), (s * (r + 0.050), 0, z + 0.080), (s * (r + 0.036), 0, z + 0.122), (s * (r + 0.004), 0, z + 0.138)], [0.0045, 0.004, 0.0035, 0.0035, 0.0045], 'Steel', SILVER, seg=10, smooth_path=8, flat=1.7)
        m.ball((s * (r + 0.006), 0, z + 0.150), (0.007, 0.018, 0.026), 'Steel', SILVER, seg=20, rot=(0, s * 18, 0))


@won(5, 'High Five')
def Hand(m):
    z = foot(m, 5); m.lathe([(0.046, 0), (0.047, 0.008), (0.040, 0.014), (0.037, 0.030), (0.041, 0.034), (0.041, 0.040), (0.030, 0.044)], 'Steel', shade(GOLD, 0.8), c=(0, 0, z), seg=40); z += 0.036
    parts = [((0, 0, z), (0, 0, z + 0.06), 0.027, 0.029), ((0, 0, z + 0.115), (0.050, 0.021, 0.052), (0, 0, 0)), ((0.026, -0.004, z + 0.10), (0.022, 0.021, 0.036), (0, 20, 0))]
    for x, a, l, r in ((-0.036, -13, 0.066, 0.0125), (-0.013, -4, 0.084, 0.0135), (0.012, 4, 0.080, 0.0135), (0.035, 13, 0.070, 0.0130)):
        q = math.radians(a); b = Vector((x, 0, z + 0.150)); t = b + Vector((math.sin(q) * l, -0.006, math.cos(q) * l)); parts += [(tuple(b), tuple((b + t) / 2), r, r * 0.98), (tuple((b + t) / 2), tuple(t), r * 0.98, r * 0.86)]
    parts += [((0.036, -0.003, z + 0.085), (0.068, -0.010, z + 0.122), 0.0165, 0.0145), ((0.068, -0.010, z + 0.122), (0.082, -0.014, z + 0.156), 0.0145, 0.0125)]
    m.blob(parts, 'Steel', GOLD, voxel=0.0042, smooth=4, faces=7000)


@won(10, 'Juice Box Hero')
def Juice(m):
    z = foot(m, 10); w, d, h = 0.108, 0.070, 0.158
    m.box((0, 0, z + h / 2), (w, d, h), 'Steel', SILVER, bevel=0.005, seg=3); m.box((0, 0, z + h + 0.0015), (w - 0.012, 0.012, 0.004), 'Steel', shade(SILVER, 0.85), bevel=0.001)
    for s in (-1, 1): m.slab([(0, 0), (s * 0.030, 0.0), (0, -0.040)][::s], 0.002, 'Steel', shade(SILVER, 0.92), m=move(s * (w / 2 + 0.0005), 0.0, z + h - 0.003) @ turn(90, 0, 90) @ move(-0.015 * s, 0, 0), bevel=0.0)
    f = -d / 2 - 0.0012; m.box((0, f, z + h * 0.50), (w - 0.020, 0.003, h - 0.028), 'Steel', GOLD, bevel=0.0014, seg=1)
    m.ball((0, f - 0.001, z + 0.066), (0.027, 0.010, 0.026), 'Gloss', '#c0392f', seg=28); m.tube([(0, f - 0.004, z + 0.088), (0.006, f - 0.005, z + 0.103)], 0.0024, 'Steel', '#6b4326', seg=8); m.ball((0.016, f - 0.004, z + 0.099), (0.012, 0.003, 0.006), 'Gloss', '#3f8a3a', seg=14, rot=(0, -28, 0))
    m.text('JUICE', (0, f - 0.0024, z + 0.126), 0.026, 'Paint', '#8e1f24', 0.001, fine=3)
    m.tube([(0.030, 0.010, z + h - 0.01), (0.030, 0.010, z + h + 0.052), (0.028, 0.006, z + h + 0.064), (0.018, -0.012, z + h + 0.078), (-0.004, -0.040, z + h + 0.096)], 0.0052, 'Steel', GOLD, seg=14, smooth_path=5)
    for k in range(4): m.ring((0.030, 0.010, z + h + 0.036 + k * 0.004), 0.0052, 0.0014, 'Steel', GOLD, seg=16, sides=6)


@won(25, 'Sore Thumbs')
def Thumbs(m):
    z = foot(m, 25); p = kid.Pad(); g = Model('g'); keep = {}
    for (part, mat), b in p.bins.items():
        if part != 'Pad': continue
        t = Model('t'); old = [rgb(GOLD) + (1,) if c[3] > 0.8 else rgb('#9b6a1c') + (1,) if c[3] > 0.25 else c for c in b['c']]; t.bins[('Body', 'Steel' if any(c[3] > 0.25 for c in b['c']) else mat)] = dict(b, c=old); g.merge(t, Matrix.Identity(4))
    m.lathe([(0.030, 0), (0.030, 0.006), (0.010, 0.016), (0.0075, 0.050), (0.009, 0.074), (0, 0.078)], 'Steel', shade(GOLD, 0.85), c=(0, 0.004, z), seg=28)
    m.merge(g, move(0, -0.004, z + 0.128) @ turn(72, 0, 0) @ turn(z=180) @ scale(1.72))
    for s in (-1, 1): m.tube([(s * 0.016, 0.012, z + 0.045), (s * 0.034, 0.020, z + 0.075), (s * 0.046, 0.022, z + 0.110)], 0.006, 'Steel', shade(GOLD, 0.85), seg=10, smooth_path=4)


@won(50, 'Winged Kick')
def Kick(m):
    """A high-top with wings."""
    z = foot(m, 50); k = Model('k')
    k.slab(props.rounded(0.066, 0.196, 0.032, 7), 0.017, 'Steel', SILVER, bevel=0.004); k.slab(props.rounded(0.0665, 0.1965, 0.032, 7), 0.004, 'Steel', '#c0392f', m=move(0, 0, 0.0085), bevel=0.0005)
    k.blob([((0, -0.056, 0.026), (0.030, 0.040, 0.021)), ((0, -0.018, 0.036), (0.031, 0.048, 0.029)), ((0, 0.046, 0.048), (0.031, 0.044, 0.040)), ((0, 0.040, 0.05), (0, 0.054, 0.112), 0.032, 0.029), ((0, -0.03, 0.045), (0, 0.022, 0.092), 0.022, 0.024)], 'Steel', GOLD, voxel=0.004, smooth=4, faces=5000)
    k.ring((0, 0.054, 0.119), 0.0235, 0.0068, 'Steel', shade(GOLD, 0.86), seg=28, sides=10, rot=(8, 0, 0)); k.cyl((0, 0.054, 0.1165), 0.022, 0.004, 'Rubber', '#2a1a08', seg=24, rot=(8, 0, 0))
    for i in range(6): t = i / 5; y, h = -0.026 + 0.034 * t, 0.0655 + 0.047 * t; k.tube([(-0.017, y + 0.004, h - 0.004), (0, y - 0.005, h + 0.003), (0.017, y + 0.004, h - 0.004)], 0.0024, 'Steel', '#f2eee4', seg=8, smooth_path=4)
    for s in (-1, 1): k.lathe([(0.012, 0), (0.012, 0.002), (0, 0.003)], 'Steel', SILVER, c=(s * 0.031, 0.050, 0.082), rot=(0, s * 90, 0), seg=20)
    for s in (-1, 1):   # five feathers a side
        for i in range(6):
            l = 0.102 - i * 0.0125; a = 62 - i * 17; w = 0.0125; q = [(0, -w * 0.45), (l * 0.6, -w), (l * 0.93, -w * 0.55), (l, 0.001), (l * 0.86, w * 0.62), (l * 0.4, w * 0.72), (0, w * 0.5)]
            t = move(s * (0.034 + 0.0016 * i), 0.044 + 0.002 * i, 0.076 - i * 0.004) @ turn(z=-s * 16) @ Matrix(((0, 0, s, 0), (math.cos(math.radians(a)), -math.sin(math.radians(a)), 0, 0), (math.sin(math.radians(a)), math.cos(math.radians(a)), 0, 0), (0, 0, 0, 1))); k.slab(q, 0.0034, 'Steel', shade('#f4f1e6', 1 - 0.02 * i), m=t, bevel=0.001)
    m.lathe([(0.026, 0), (0.026, 0.005), (0.009, 0.014), (0.008, 0.052), (0.012, 0.060)], 'Steel', shade(GOLD, 0.8), c=(0, 0, z), seg=28); m.merge(k, move(0, 0, z + 0.056) @ turn(-13, 0, 0) @ turn(z=-62) @ scale(1.18))


@won(75, 'Loudest Winner')
def Loud(m):
    z = foot(m, 75, 0.23); b = stored('Boombox'); vs = [v for q in b.bins.values() for v in q['v']]; lo, hi = [min(v[i] for v in vs) for i in range(3)], [max(v[i] for v in vs) for i in range(3)]; s = 0.27 / max(h - l for l, h in zip(lo, hi)); g = Model('g')
    for (part, mat), q in b.bins.items():
        def paint(c):
            k = max(c[:3]); base = rgb(GOLD) if k < 0.22 else rgb('#8e1f24') if k < 0.3 else rgb(SILVER); return tuple(base) + (1,)
        t = Model('t'); t.bins[('Body', 'Rubber' if mat == 'Cloth' else 'Steel' if mat == 'Plastic' else mat)] = dict(q, c=[paint(c) if mat != 'Cloth' else rgb('#1b1814') + (1,) for c in q['c']]); g.merge(t, Matrix.Identity(4))
    m.merge(g, move(0, 0, z) @ scale(s) @ move(-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2]))


@won(100, 'The Big One')
def Big(m):
    z = foot(m, 100, 0.25, high=0.085); P = [(0.066, 0), (0.068, 0.008), (0.056, 0.016), (0.026, 0.030), (0.016, 0.052), (0.021, 0.066), (0.027, 0.074), (0.021, 0.082), (0.017, 0.092), (0.034, 0.104), (0.066, 0.122), (0.086, 0.152), (0.094, 0.196), (0.095, 0.236), (0.101, 0.252), (0.104, 0.262), (0.099, 0.265), (0.092, 0.258), (0.086, 0.236), (0, 0.232)]
    m.lathe(P, 'Steel', GOLD, c=(0, 0, z), seg=64); m.lathe([(0.0868, 0.156), (0.0915, 0.172), (0.0955, 0.196), (0.0962, 0.214)], 'Steel', SILVER, c=(0, 0, z), seg=64, caps=False)
    for i, c in enumerate('1V1'): a = math.radians((i - 1) * 24); m.text(c, (0.0958 * math.sin(a), -0.0958 * math.cos(a), z + 0.191), 0.040, 'Paint', '#8e1f24', 0.0016, rot=(90 - 4, 0, math.degrees(a)), fine=3)
    for k in range(24): a = k * math.tau / 24; m.tube([((0.030 + q * 0.044) * math.cos(a), (0.030 + q * 0.044) * math.sin(a), z + 0.102 + q * 0.030 - 0.006 * math.sin(q * 3)) for q in (0, 0.35, 0.7, 1.0)], [0.003, 0.0044, 0.005, 0.002], 'Steel', shade(GOLD, 0.92), seg=6)
    for s in (-1, 1): m.tube([(s * 0.094, 0, z + 0.238), (s * 0.128, 0, z + 0.262), (s * 0.158, 0, z + 0.236), (s * 0.152, 0, z + 0.186), (s * 0.116, 0, z + 0.160), (s * 0.104, 0, z + 0.142), (s * 0.088, 0, z + 0.146)], [0.007, 0.0085, 0.009, 0.0085, 0.0075, 0.007, 0.006], 'Steel', GOLD, seg=14, smooth_path=7); m.ball((s * 0.117, 0, z + 0.136), 0.010, 'Steel', GOLD, seg=16)
    m.lathe([(0.100, 0.264), (0.101, 0.270), (0.080, 0.286), (0.042, 0.300), (0.014, 0.308), (0.012, 0.320), (0, 0.322)], 'Steel', GOLD, c=(0, 0, z), seg=64)
    pts = [((0.044 if i % 2 == 0 else 0.019) * math.sin(i * math.pi / 5), (0.044 if i % 2 == 0 else 0.019) * math.cos(i * math.pi / 5)) for i in range(10)][::-1]; m.slab(pts, 0.014, 'Steel', SILVER, m=Matrix(((1, 0, 0, 0), (0, 0, -1, 0.007), (0, 1, 0, z + 0.356), (0, 0, 0, 1))), bevel=0.003)
    for s, c in ((-1, '#c0392f'), (1, '#2f6fd6')):   # red against blue, as ever
        path = [(s * 0.150, -0.004, z + 0.176), (s * 0.154, -0.012, z + 0.120), (s * 0.140, -0.016, z + 0.060), (s * 0.152, -0.018, z + 0.004)]; m.tube(path, 0.0125, 'Cloth', c, seg=10, flat=0.12, smooth_path=6); m.ball((s * 0.151, -0.006, z + 0.180), (0.016, 0.014, 0.013), 'Cloth', c, seg=16)


@won(150, 'Heavy Is the Head')
def Crowned(m):
    """A crown on a cushion, under glass."""
    z = foot(m, 150, 0.25); n = 40
    m.lathe([(0.112, 0), (0.112, 0.010), (0.106, 0.014), (0, 0.014)], 'Steel', shade(GOLD, 0.85), c=(0, 0, z), seg=56); keep, m.place = m.place, m.place @ move(0, 0, z + 0.014) @ scale(0.44); props.cushion(m, (0, 0, 0.055), (90, 0, 45), '#8e1f24', GOLD_, 0.34); m.place = keep
    y0 = z + 0.050; bm = bmesh.new(); P, N = 8, 96; tip = np.array([abs(((i * P / N + 0.5) % 1) - 0.5) * 2 for i in range(N)]); top = 0.030 + 0.046 * (1 - tip) ** 1.1; R = 0.056
    rows = [(R - 0.004, 0 * top), (R + 0.003, 0 * top), (R + 0.004, 0.004 + 0 * top), (R, 0.007 + 0 * top), (R, 0.019 + 0 * top), (R + 0.003, 0.021 + 0 * top), (R + 0.001, 0.025 + 0 * top), (R + 0.22 * top, top + 0.006), (R - 0.003 + 0.22 * top, top + 0.006), (R - 0.004, 0 * top)]
    rows = [[bm.verts.new((float(np.broadcast_to(q, (N,))[i]) * math.cos(i * math.tau / N), float(np.broadcast_to(q, (N,))[i]) * math.sin(i * math.tau / N), y0 + float(u[i]))) for i in range(N)] for q, u in rows]
    for a, b in zip(rows, rows[1:]): [bm.faces.new((a[i], a[(i + 1) % N], b[(i + 1) % N], b[i])) for i in range(N)]
    m.add(bm, 'Steel', GOLD, smooth=40); m.ball((0, 0, y0 + 0.018), (0.050, 0.050, 0.034), 'Cloth', '#8e1f24', seg=24)
    for k in range(P): a = k * math.tau / P; q = R + 0.22 * 0.076; m.ball((q * math.cos(a), q * math.sin(a), y0 + 0.088), 0.0068, 'Steel', '#f4f1e6', seg=14); a += math.pi / P; m.ball(((R + 0.001) * math.cos(a), (R + 0.001) * math.sin(a), y0 + 0.013), (0.005, 0.0058, 0.0058), 'Gloss', ('#d8232e', '#2f6fd6', '#2fae5a')[k % 3], seg=14, rot=(0, 0, math.degrees(a)))
    m.part = 'Dome'; m.lathe([(0.104, 0.014), (0.104, 0.110), (0.099, 0.142), (0.084, 0.172), (0.058, 0.194), (0.030, 0.204), (0, 0.207)], 'Glass', '#ffffff', c=(0, 0, z), seg=56, caps=False); m.part = 'Body'; m.ball((0, 0, z + 0.214), 0.011, 'Steel', GOLD, seg=18)


ME = dict(Hat=0, Face=0, Hair=1, Dye=1, Top=2, Legs=1, Shoes=1, Skin=1)


def guest_(pose, **k):
    """Whoever plays, in one of the game's poses. Always the same corners in the same order, whatever the pose."""
    import people
    P = dict(people.POSES[pose]); P.update(mouth=people.POSES['stand']['mouth'], angry=False, pad=False, at=[0, 0, 0], eyes=1.0); return people.guest(ME, P, **k)


@won(250, 'You, in Gold')
def You(m):
    """As large as life, in whatever you have on."""
    z = 0.10; m.cyl((0, 0, 0.02), 0.27, 0.04, 'Wood', '#4a2c19', seg=48, bevel=0.006); m.cyl((0, 0, 0.07), 0.235, 0.06, 'Wood', '#5a371f', seg=48, bevel=0.008)
    for i, c in enumerate('250 WINS'): a = math.radians((i - 3.5) * 5.6); m.text(c, (0.2352 * math.sin(a), -0.2352 * math.cos(a), 0.07), 0.034, 'Steel', '#e8b33a', 0.0015, rot=(90, 0, math.degrees(a)), fine=3)


def golden(m):
    """The one on the pedestal, as far as it matters for its sheet."""
    out = Model('g')
    for (part, mat), b in guest_('emote-flex.5').bins.items():
        if mat != 'Print': t = Model('t'); t.bins[('Body', 'Steel')] = dict(b, c=[tuple(rgb(GOLD)) + (1,)] * len(b['c'])); out.merge(t, Matrix.Identity(4))
    m.merge(out, move(0, 0, 0.10))


def made(i, whole=False):
    m = Model('T%d' % i); LIST[i][2](m)
    if whole and i == 8: golden(m)
    return m


def solid(m):
    """Its objects in triangles, with the corners' own directions kept."""
    made_ = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(m.bins.items())]
    for o in made_: t = o.modifiers.new('tri', 'TRIANGULATE'); t.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get(); dg.update()
    for o in made_: me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
    return made_


def drape(i):
    """A dust sheet over what hasn't been won yet: dropped on it, and left to fall."""
    kit.clear(); m = made(i, True); big = i == 8; objs = solid(m); bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    ob = objs[0]; bpy.context.view_layer.objects.active = ob; bpy.ops.object.join(); r = ob.modifiers.new('r', 'REMESH'); r.mode, r.voxel_size = 'VOXEL', 0.020 if big else 0.0065; t = ob.modifiers.new('d', 'DECIMATE'); t.ratio = 0.35; kit_ = bpy.context.evaluated_depsgraph_get(); kit_.update(); body = bpy.data.meshes.new_from_object(ob.evaluated_get(kit_)); bpy.data.objects.remove(ob); body = kit.temp(body, 'body')
    top = max(v.co.z for v in body.data.vertices); stand = Model('stand'); stand.cyl((0, 0, -0.2), 0.60, 0.4, 'Paint', WHITE, seg=48) if big else stand.box((0, 0, -0.2), (0.53, 0.41, 0.4), 'Paint', WHITE, bevel=0.01); _, st = stand.objects(parent=False)
    for o in [body] + st: c = o.modifiers.new('c', 'COLLISION'); o.collision.thickness_outer = 0.006 if big else 0.004; o.collision.cloth_friction = 18
    n, side = (96, 2.35) if big else (76, 0.66); bpy.ops.mesh.primitive_grid_add(x_subdivisions=n, y_subdivisions=n, size=side, location=(0, 0, top + 0.012), rotation=(0, 0, math.radians(8 + 17 * i % 30))); s = bpy.context.object
    c = s.modifiers.new('cloth', 'CLOTH'); q = c.settings; q.quality = 7; q.mass = 0.22; q.tension_stiffness = q.compression_stiffness = 18; q.shear_stiffness = 6; q.bending_stiffness = 0.06 if not big else 0.4; q.air_damping = 2.0; c.collision_settings.collision_quality = 3; c.collision_settings.distance_min = 0.004; c.collision_settings.use_self_collision = False
    sc = bpy.context.scene; sc.frame_start, sc.frame_end = 1, 70; c.point_cache.frame_end = 70
    for f in range(1, 71): sc.frame_set(f)
    x = s.modifiers.new('s', 'SMOOTH'); x.factor, x.iterations = 0.4, 2; dg = bpy.context.evaluated_depsgraph_get(); dg.update(); me = bpy.data.meshes.new_from_object(s.evaluated_get(dg)); me.transform(s.matrix_world); [p.__setattr__('use_smooth', True) for p in me.polygons]
    v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3); np.savez_compressed(os.path.join(WORK, f'drape{i}.npz'), v=v, n=n, side=side); print('sheet', i, 'from', v[:, 2].min().round(3), 'to', v[:, 2].max().round(3), 'over', round(top, 3), flush=True)


def Sheet(m, i):
    """From both sides, since it's pulled off."""
    d = np.load(os.path.join(WORK, f'drape{i}.npz')); n = int(d['n']); v = d['v']; at_ = lambda a, b: a * (n + 1) + b; q = range(0, n + 1, 2); bm = bmesh.new(); vs = {(a, b): bm.verts.new(v[at_(a, b)]) for a in q for b in q}
    for a in q[:-1]:
        for b in q[:-1]: bm.faces.new((vs[a, b], vs[a, b + 2], vs[a + 2, b + 2], vs[a + 2, b]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); top = max(bm.faces, key=lambda f: f.calc_center_median().z); bm.normal_update()
    if top.normal.z < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces[:])
    back = bm.copy(); bmesh.ops.reverse_faces(back, faces=back.faces[:]); m.part = f'Sheet{i}'; m.add(bm, 'Cloth', '#e6e1d6', smooth=180); m.add(back, 'Cloth', '#cfc9bd', smooth=180)


if __name__ == '__main__':
    what, n = (sys.argv + ['build', '32'])[1:3] if len(sys.argv) > 2 else ((sys.argv + ['build'])[1], '32'); n = int(n)
    if what == 'drape': drape(n)
    elif what == 'build':
        kit.clear(); m = Model('Trophies')
        for i in range(9): m.merge(made(i), Matrix.Identity(4), part=f'T{i}'); Sheet(m, i)
        root, all_ = m.objects(); kit.export('Trophies', [root] + all_); print('Trophies.fbx', os.path.getsize(os.path.join(OUT, 'Trophies.fbx')) >> 10, 'KB', sum(len(o.data.polygons) for o in all_), 'faces')
    else:
        import look; from light import lamp; kit.clear(); m = Model('line')
        for k in range(8): m.merge(made(k), move(-(k % 4 - 1.5) * -0.36, (k // 4) * 0.42, (k // 4) * 0.12))
        p = m; p.quad([(-9, -9, 0), (9, -9, 0), (9, 9, 0), (-9, 9, 0)], 'Paint', '#6a4a34'); p.merge(made(8, True), move(1.15, 0.5, 0)); p.objects(parent=False); from light import lamp
        lamp('AREA', Vector((-1.2, -1.6, 1.8)), 30, 0.8, (1, 0.85, 0.65), Vector((0, 0, 0.1))); lamp('AREA', Vector((1.8, -0.8, 1.2)), 14, 0.6, (0.7, 0.8, 1), Vector((0, 0, 0.1)))
        c = look.camera((0, 0.72, -1.75), (-0.22, 0.27, 0), 32, (1500, 860)); c.location = (0.2, -2.3, 0.85); c.rotation_euler = (Vector((0.24, 0.2, 0.34)) - c.location).to_track_quat('-Z', 'Y').to_euler(); kit.render(os.path.join(WORK, 'trophies.png'), c, (1500, 860), n, (0.30, 0.26, 0.24), exposure=1.0)
