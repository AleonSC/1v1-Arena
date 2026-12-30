"""Three aliens on the bones of the one in the game (Art/Taken/people.py): same lengths, same parts, so every move still fits."""
from sculpt import *
U, F, T, S = ALIEN['upper'], ALIEN['fore'], ALIEN['thigh'], ALIEN['shin']
OWN = '#ff00ff'  # what the shader swaps for the player's own colour, on lamps
GOLD, SUIT, HULL = I('gold'), I('suit'), I('hull')


def glow(p, pts, r=0.0045): p.tube([G(*q) for q in pts], r, 'Glow', OWN, seg=5, smooth_path=3, caps=False)


def ray(p, h=0.066):
    """The game's own ray, on the right wrist."""
    p.part = 'Emitter'; f = F
    along_ = lambda pr, kind, col: p.lathe(pr, kind, col, c=G(0, h, 0), rot=(90, 0, 0), seg=20, caps=False)
    along_([(0.0, f - 0.235), (0.020, f - 0.230), (0.028, f - 0.200), (0.028, f - 0.110), (0.018, f - 0.095), (0.018, f - 0.045), (0.036, f - 0.020), (0.038, f - 0.008), (0.020, f - 0.012), (0.0, f - 0.012)], 'Metal', HULL)
    p.soft([((0, 0.040, f - 0.20), (0, 0.040, f - 0.12), 0.016, 0.016)], 'Metal', I('hullshade'), voxel=0.006, faces=120)
    for i in range(3): p.ring(G(0, h, f - 0.085 + i * 0.017), 0.024 + 0.003 * i, 0.0052, 'Glow', OWN, rot=(90, 0, 0), seg=18, sides=6)
    p.ball(G(0, h, f - 0.006), 0.017, 'Glow', OWN, seg=12)
    p.box(G(0, h + 0.040, f - 0.165), (0.008, 0.090, 0.036), 'Metal', GOLD, bevel=0.003)


def collar(p, high, wide, inside, outside, open_=0.11, edge=GOLD, point=0.0):
    """High behind, open in front; point: how far its front corners stick out."""
    n = 30; tall = lambda a: high[0] + (high[1] - high[0]) * (0.5 - 0.5 * math.cos(a)) ** 1.4; rim = [2 * PI * (open_ + (1 - 2 * open_) * i / n) for i in range(n + 1)]; one = []
    for off in (0.0, 0.010):
        for t in (0.0, 0.5, 1.0): one += [G(math.sin(a) * (0.088 + off + wide * t * t + 0.02 * t + point * t * abs(math.sin(a)) ** 3), 0.475 + tall(a) * t, -0.012 + math.cos(a) * (0.080 + off + wide * t * t + 0.02 * t)) for a in rim]
    w = n + 1; fs = [(j * w + i, j * w + i + 1, j * w + w + i + 1, j * w + w + i) for j in (0, 1) for i in range(n)]
    p.mesh(one[:3 * w], fs + [f[::-1] for f in fs], 'Cloth', inside, smooth=80); p.mesh(one[3 * w:], fs + [f[::-1] for f in fs], *outside, smooth=80)
    p.tube([one[2 * w + i].lerp(one[5 * w + i], 0.5) for i in range(w)], 0.0095, 'Metal', edge, seg=6)
    for i in (0, n): p.tube([one[j * w + i].lerp(one[(j + 3) * w + i], 0.5) for j in range(3)], 0.0085, 'Metal', edge, seg=6)


def teeth(p, y, z, wide, n, high, col='cream', curve=0.0, deep=0.05):
    for i in range(n): x = wide * ((i + 0.5) / n * 2 - 1); p.box(G(x, y + curve * (x / wide) ** 2, z - deep * (x / wide) ** 2), (wide * 2 / n * 0.86, 0.008, high), 'Plain', I(col), bevel=0.002)


# ---------------------------------------------------------------- 1

def sharper():
    """The same visitor, meaner: brows, cheekbones and a sneer; wide shoulders over no waist at all; a short cape in the player's colour."""
    p = Piece('Alien'); skin, dark = I('hide'), I('hidedark')
    p.part = 'Torso'
    p.soft([((0, 0.0, -0.004), (0.124, 0.095, 0.098)), ((0, 0.135, 0.0), (0.078, 0.13, 0.068)), ((0, 0.325, 0.002), (0.150, 0.13, 0.108)), ((0.062, 0.355, 0.052), (0.080, 0.062, 0.062)), ((-0.062, 0.355, 0.052), (0.080, 0.062, 0.062)), ((0, 0.42, -0.014), (0.128, 0.075, 0.086)), ((0.09, 0.455, -0.008), (0.18, 0.465, -0.005), 0.060, 0.058), ((-0.09, 0.455, -0.008), (-0.18, 0.465, -0.005), 0.060, 0.058)], 'Cloth', SUIT, voxel=0.012, faces=1500, gloss=0.45)
    b = Skin(p, 'Torso', ['Cloth'])
    p.soft([((0, 0.46, -0.014), (0, 0.63, 0.012), 0.040, 0.034)], 'Skin', skin, voxel=0.009, faces=220)
    for s in (-1, 1): p.tube([G(0.018 * s, 0.500, 0.026), G(0.026 * s, 0.56, 0.030), G(0.034 * s, 0.61, 0.020)], [0.004, 0.008, 0.005], 'Skin', dark, seg=6, smooth_path=3)
    # a V in gold from the shoulders to the belt, filled in the player's colour, with a lamp where it starts
    side = lambda h: 0.16 + 0.95 * max(0.0, (h - 0.10) / 0.33) ** 1.15
    vs, fs, rows, cols = [], [], 12, 10
    for j in range(rows + 1):
        h = 0.085 + 0.335 * j / rows
        for i in range(cols + 1): vs.append(G(*b.at(side(h) * (i / cols * 2 - 1), h, 0.008)))
    for j in range(rows):
        for i in range(cols): q = j * (cols + 1) + i; fs.append((q, q + 1, q + cols + 2, q + cols + 1))
    p.mesh(vs, fs + [f[::-1] for f in fs], 'Cloth', I('hullshade'), smooth=70)
    for s in (-1, 1): b.strap([(side(h) * s, h) for h in (0.085, 0.15, 0.23, 0.32, 0.42)], 0.018, 0.014, 'Metal', GOLD, thick=0.012, n=5)
    for h in (0.140, 0.185, 0.230): b.crease([(-side(h) * 0.72, h + 0.012), (0, h), (side(h) * 0.72, h + 0.012)], 0.0035, 0.010)
    b.button(0, 0.345, 0.044, 0.002, 'Metal', GOLD, 0.35, 20); b.button(0, 0.345, 0.031, 0.014, 'Glow', OWN, 0.45, 18)
    collar(p, (0.070, 0.265), 0.078, I('gold'), ('Cloth', SUIT), 0.125, point=0.045)
    for s in (-1, 1):
        sh = dict(c=G(0.200 * s, 0.482, -0.006), rot=(0, 20 * s, 0), seg=28, caps=False); horn = lambda a, t, s=s: 1 + 0.42 * max(0.0, -math.cos(a) * s) ** 6 * (1 - t)  # drawn out to a point at the side
        p.lathe([(0.100, -0.014), (0.110, 0.000), (0.100, 0.022), (0.072, 0.046), (0.036, 0.058), (0.0, 0.062)], 'Team', '#ffffff', wave=horn, **sh); p.lathe([(0.0, -0.010), (0.102, -0.014)], 'Cloth', SUIT, wave=lambda a, t, h=horn: h(a, 0) if t > 0.5 else 1, **sh)
        m = at(sh['c'], sh['rot']); p.tube([m @ Vector((math.cos(a) * 0.108 * horn(a, 0.08), math.sin(a) * 0.108 * horn(a, 0.08), -0.006)) for a in np.linspace(0, 2 * PI, 41)], 0.0075, 'Metal', GOLD, seg=6)
    # the cape: behind, to the back of the knee's upper half, in folds
    n, m = 30, 10; cape = []
    for off in (0.0, 0.008):
        for j in range(m + 1):
            t = j / m
            for i in range(n + 1):
                x = i / n * 2 - 1; fold = 0.030 * math.sin(x * 11.0) * t ** 0.7; cape.append(G(x * (0.150 + 0.100 * t), 0.470 - 0.66 * t - 0.03 * t * abs(x), -0.100 - 0.030 * math.sin(PI * min(1, t * 1.4)) - 0.095 * t + 0.045 * x * x * (1 - 0.3 * t) - off + fold))
    w = n + 1; k = (m + 1) * w; fs = [(j * w + i, j * w + i + 1, j * w + w + i + 1, j * w + w + i) for j in range(m) for i in range(n)]
    p.mesh(cape[:k], fs + [f[::-1] for f in fs], 'Cloth', I('seat'), smooth=80); p.mesh(cape[k:], fs + [f[::-1] for f in fs], 'Team', '#ffffff', smooth=80)
    p.tube([cape[m * w + i] for i in range(w)], 0.0075, 'Metal', GOLD, seg=6)
    for s in (-1, 1): p.ball(G(0.118 * s, 0.476, 0.062), (0.024, 0.012, 0.024), 'Metal', GOLD, seg=14, rot=(20, 0, 30 * s))
    p.lathe([(0.112, -0.030), (0.130, -0.022), (0.130, 0.022), (0.112, 0.030)], 'Team', '#ffffff', c=G(0, 0.03, 0.0), seg=28, caps=False, wave=lambda a, t: 1 - 0.18 * abs(math.sin(a)) ** 2)
    p.lathe([(0.0, 0.018), (0.034, 0.015), (0.046, 0.0)], 'Metal', GOLD, c=G(0, 0.03, 0.104), rot=(90, 0, 0), seg=5, caps=False); p.ball(G(0, 0.03, 0.122), (0.014, 0.007, 0.014), 'Glow', OWN, seg=10)
    for s in (-1, 1): p.box(G(0.088 * s, 0.018, 0.086), (0.044, 0.028, 0.064), 'Metal', GOLD, bevel=0.008, rot=(0, 0, -32 * s))

    p.part = 'Head'
    p.soft([((0, 0.262, -0.035), (0.176, 0.145, 0.195)), ((0.072, 0.350, -0.045), (0.120, 0.105, 0.165)), ((-0.072, 0.350, -0.045), (0.120, 0.105, 0.165)), ((0, 0.185, 0.026), (0.136, 0.115, 0.122)), ((0, 0.080, 0.056), (0.056, 0.080, 0.066)), ((0, 0.000, 0.088), (0.026, 0.030, 0.028)), ((0, -0.02, 0.0), (0, 0.10, 0.0), 0.036, 0.046),
            ((0.088, 0.122, 0.084), (0.036, 0.022, 0.034)), ((-0.088, 0.122, 0.084), (0.036, 0.022, 0.034)), ((0, 0.046, 0.094), (0.044, 0.030, 0.034))], 'Skin', skin, voxel=0.009, faces=2400)
    h = Skin(p, 'Head', ['Skin'], mid=(0, -0.035))
    for s in (-1, 1):
        turn = (14, 30 * s, -34 * s); mid = Vector((0.077 * s, 0.182, 0.116))
        p.ball(G(*mid), (0.096, 0.036, 0.063), 'Skin', dark, seg=26, rot=turn); p.ball(G(*(mid + Vector((0.006 * s, 0, 0.012)))), (0.086, 0.037, 0.054), 'Glass', I('eye'), seg=28, rot=turn, gloss=0.1)
        p.ball(G(*(mid + Vector((0.010 * s - 0.004, 0.012, 0.049)))), (0.022, 0.006, 0.009), 'Plain', I('white'), seg=12, rot=turn, gloss=0.1); p.ball(G(*(mid + Vector((0.034 * s, 0.004, 0.038)))), (0.008, 0.004, 0.006), 'Plain', I('white'), seg=8, rot=turn, gloss=0.1)
        p.soft([((0.012 * s, 0.196, 0.168), (0.066 * s, 0.234, 0.158), 0.017, 0.022), ((0.066 * s, 0.234, 0.158), (0.150 * s, 0.290, 0.072), 0.022, 0.009)], 'Skin', skin, voxel=0.0065, faces=340)  # brows, down in the middle
        p.ball(G(0.011 * s, 0.086, 0.121), (0.0045, 0.005, 0.0095), 'Plain', I('eye'), seg=8)
        p.soft([((0.150 * s, 0.180, -0.02), (0.195 * s, 0.215, -0.060), 0.020, 0.012), ((0.195 * s, 0.215, -0.060), (0.232 * s, 0.275, -0.105), 0.012, 0.003)], 'Skin', skin, voxel=0.006, faces=170)  # small pointed ears
        for q in ([(1.05, 0.300), (1.30, 0.345), (1.22, 0.390), (1.55, 0.420)], [(1.30, 0.345), (1.60, 0.352), (1.85, 0.385)]):  # a vein at the temple
            path = spline([(a * s, y) for a, y in q], 5); p.tube([G(*h.at(a, y, -0.001)) for a, y in path], [0.0085 * (1 - 0.7 * i / len(path)) for i in range(len(path))], 'Skin', dark, seg=6)
        h.crease([(0.42 * s, 0.108), (0.50 * s, 0.085), (0.42 * s, 0.058)], 0.0035, 0.001)
    for a, y, r in ((2.3, 0.36, 0.026), (2.7, 0.30, 0.018), (2.05, 0.30, 0.015), (-2.4, 0.34, 0.026), (-2.0, 0.39, 0.016), (3.0, 0.40, 0.022), (-2.8, 0.27, 0.018)): h.button(a, y, r, -0.001, 'Skin', dark, 0.22, 14)
    p.ball(G(0.004, 0.041, 0.121), (0.034, 0.012, 0.0125), 'Plain', I('maroon'), seg=16, rot=(0, -7, 0)); teeth(p, 0.0455, 0.1325, 0.026, 6, 0.0085, curve=0.002, deep=0.012)
    p.tube([G(-0.040, 0.050, 0.108), G(-0.02, 0.054, 0.128), G(0.004, 0.055, 0.133), G(0.026, 0.060, 0.126), G(0.044, 0.070, 0.108)], [0.003, 0.0045, 0.0045, 0.0045, 0.002], 'Skin', dark, seg=6, smooth_path=3)

    people.limbs(p, {
        'UpperArm': ([((0, 0, -0.005), (0, 0, U), 0.050, 0.034), ((0, -0.012, 0.13), (0.046, 0.052, 0.085))], 'Cloth', SUIT, dict(voxel=0.0095, faces=420, gloss=0.45)),
        'Forearm': ([((0, 0, 0), (0, 0, F - 0.10), 0.037, 0.030), ((0, 0.010, 0.0), (0.036, 0.034, 0.036))], 'Cloth', SUIT, dict(voxel=0.0085, faces=260, gloss=0.45)),
        'Thigh': ([((0, 0, 0), (0, 0, T), 0.078, 0.044), ((0.022, 0.0, 0.17), (0.082, 0.086, 0.15))], 'Cloth', SUIT, dict(voxel=0.0115, faces=480, gloss=0.45)),
        'Shin': ([((0, 0, 0), (0, 0, 0.24), 0.045, 0.042), ((0, -0.014, 0.13), (0.046, 0.052, 0.09))], 'Cloth', SUIT, dict(voxel=0.010, faces=260, gloss=0.45)),
    })
    p.part = 'UpperArm'
    for z in (0.175, 0.205): hoop(p, z, 0.0480 - 0.03 * (z - 0.17), 0.007, 'Metal', GOLD)
    p.part = 'Forearm'; f = F  # gauntlets drawn out to a point at the elbow
    horn = lambda a, t: 1 + 0.55 * max(0.0, math.sin(a)) ** 5 * (1 - t) ** 3; q = [(0.078, 0.100), (0.080, 0.108), (0.062, 0.17), (0.046, 0.25), (0.036, f - 0.045), (0.039, f - 0.012), (0.030, f - 0.004)]
    along(p, q, 'Team', '#ffffff', 28, wave=horn); along(p, [(0.034, 0.150), (0.078, 0.100)], 'Plain', I('eye'), 28, wave=lambda a, t: horn(a, 0) if t > 0.5 else 1); m = at(G(0, 0, 0), (90, 0, 0)); p.tube([m @ Vector((math.cos(a) * 0.080 * horn(a, 0), math.sin(a) * 0.080 * horn(a, 0), 0.104)) for a in np.linspace(0, 2 * PI, 33)], 0.0075, 'Metal', GOLD, seg=6); hoop(p, f - 0.030, 0.037, 0.0080, 'Metal', GOLD)
    p.part = 'Thigh'; t = Skin(p, 'Thigh', ['Cloth'], True); t.strap([(PI / 2, z) for z in (0.03, 0.15, 0.28, 0.40, T - 0.03)], 0.026, 0.006, 'Metal', GOLD, thick=0.010, n=4); t.crease([(-0.9, T - 0.06), (0, T - 0.09), (0.9, T - 0.06)]); t.crease([(2.2, 0.36), (2.9, 0.33), (3.6, 0.36)])
    p.part = 'Shin'; k = S; horn = lambda a, t: 1 + 0.42 * max(0.0, -math.sin(a)) ** 5 * (1 - t) ** 3; q = [(0.072, 0.130), (0.076, 0.138), (0.064, 0.21), (0.056, 0.30), (0.040, 0.46), (0.044, k + 0.01)]
    along(p, q, 'Team', '#ffffff', 28, wave=lambda a, t: 1 + 0.42 * max(0.0, math.sin(a)) ** 5 * (1 - t) ** 3); along(p, [(0.040, 0.17), (0.072, 0.130)], 'Plain', I('eye'), 28)
    p.tube([m @ Vector((math.cos(a) * 0.076 * (1 + 0.42 * max(0.0, math.sin(a)) ** 5), math.sin(a) * 0.076 * (1 + 0.42 * max(0.0, math.sin(a)) ** 5), 0.134)) for a in np.linspace(0, 2 * PI, 33)], 0.0075, 'Metal', GOLD, seg=6); hoop(p, k - 0.055, 0.045, 0.0075, 'Metal', GOLD)
    p.soft([((0, 0.030, 0.0), (0.042, 0.034, 0.050))], 'Metal', GOLD, voxel=0.009, faces=140)
    p.part = 'Foot'
    p.soft([((0, 0.03, -0.01), (0, -0.02, 0.0), 0.042, 0.044), ((0, -0.03, -0.02), (0, -0.056, 0.12), 0.044, 0.040), ((0, -0.056, 0.12), (0, -0.050, 0.235), 0.040, 0.018), ((0, -0.050, 0.235), (0, -0.010, 0.270), 0.017, 0.007)], 'Team', '#ffffff', voxel=0.0085, faces=520, gloss=0.45)
    p.soft([((0, -0.088, -0.03), (0.038, 0.014, 0.034)), ((0, -0.090, 0.10), (0.042, 0.010, 0.09))], 'Plain', I('eye'), voxel=0.009, faces=160)
    ray(p); p.part = 'Body'; return p


# ---------------------------------------------------------------- 2

def brain():
    """All mind, no manners: a bare brain in a gold band, round yellow eyes and far too many teeth, on a ribbed space suit."""
    p = Piece('Alien'); skin, dark, suit = I('hide'), I('hidedark'), I('hullshade')
    p.part = 'Torso'
    p.soft([((0, 0.0, 0.0), (0.126, 0.10, 0.108)), ((0, 0.11, 0.022), (0.132, 0.12, 0.122)), ((0, 0.30, 0.004), (0.136, 0.15, 0.108)), ((0, 0.42, -0.01), (0.122, 0.07, 0.086)), ((0.08, 0.450, -0.005), (0.18, 0.462, -0.005), 0.062, 0.058), ((-0.08, 0.450, -0.005), (-0.18, 0.462, -0.005), 0.062, 0.058)], 'Cloth', suit, voxel=0.012, faces=1400, gloss=0.45)
    b = Skin(p, 'Torso', ['Cloth'])
    for i in range(6): r = 0.050 - 0.0015 * i; p.ring(G(0, 0.490 + 0.022 * i, -0.010 + 0.004 * i), r, 0.0125, 'Metal', I('steel') if i % 2 else HULL, seg=22, sides=8)
    p.lathe([(0.118, -0.020), (0.124, -0.008), (0.104, 0.016), (0.070, 0.022)], 'Team', '#ffffff', c=G(0, 0.478, -0.008), seg=30, caps=False); p.ring(G(0, 0.470, -0.008), 0.120, 0.009, 'Metal', GOLD, seg=30, sides=6)
    b.cloth(lambda a: 0.045, lambda a: 0.415, 0.008, 'Team', '#ffffff', seg=16, rows=12, arc=(-0.78, 0.78), rim=0.007, rimcol=GOLD, rimkind='Metal'); b.cloth(0.045, 0.415, 0.008, 'Team', '#ffffff', seg=16, rows=12, arc=(PI - 0.78, PI + 0.78), rim=0.007, rimcol=GOLD, rimkind='Metal')
    # a box of knobs on the chest, and what it feeds
    q = b.at(0, 0.27, 0.030); p.box(G(*q), (0.150, 0.056, 0.120), 'Metal', HULL, bevel=0.012); z = q.z + 0.030
    p.ball(G(-0.038, 0.292, z), (0.024, 0.008, 0.024), 'Glow', OWN, seg=16); p.ring(G(-0.038, 0.292, z), 0.026, 0.005, 'Metal', GOLD, rot=(90, 0, 0), seg=18, sides=6)
    for i, c in enumerate(('red', 'gold', 'green')): p.ball(G(0.010 + 0.022 * i, 0.304, z), (0.0085, 0.006, 0.0085), 'Paint', I(c), seg=10)
    for i in range(4): p.box(G(0.032, 0.276 - 0.012 * i, z), (0.062, 0.006, 0.005), 'Plain', I('eye'))
    p.box(G(-0.038, 0.238, z), (0.046, 0.010, 0.014), 'Paint', GOLD, bevel=0.003)
    for s in (-1, 1): p.tube([G(0.070 * s, 0.250, q.z), G(0.128 * s, 0.215, q.z - 0.02), G(0.150 * s, 0.270, -0.02), G(0.110 * s, 0.380, -0.110)], 0.014, 'Cloth', I('eye'), seg=8, smooth_path=5)
    for s in (-1, 1):  # tanks
        p.lathe([(0.0, -0.13), (0.036, -0.115), (0.048, -0.09), (0.048, 0.09), (0.036, 0.115), (0.0, 0.13)], 'Metal', HULL, c=G(0.056 * s, 0.29, -0.150), seg=20, caps=False); p.ring(G(0.056 * s, 0.33, -0.150), 0.049, 0.006, 'Metal', GOLD, seg=20, sides=6); p.ring(G(0.056 * s, 0.24, -0.150), 0.049, 0.006, 'Metal', GOLD, seg=20, sides=6); p.ball(G(0.056 * s, 0.428, -0.150), 0.014, 'Glow', OWN, seg=10)
    p.lathe([(0.124, -0.028), (0.142, -0.020), (0.142, 0.020), (0.124, 0.028)], 'Cloth', I('eye'), c=G(0, 0.02, 0.006), seg=28, caps=False, wave=lambda a, t: 1 - 0.13 * abs(math.sin(a)) ** 2); p.box(G(0, 0.02, 0.132), (0.062, 0.018, 0.050), 'Metal', GOLD, bevel=0.007)
    b.cloth(-0.115, 0.0, 0.016, 'Team', '#ffffff', seg=8, rows=5, arc=(-0.40, 0.40), rim=0.006, rimcol=GOLD, rimkind='Metal', both=True, smooth=8)

    p.part = 'Head'
    p.soft([((0, 0.165, -0.005), (0.128, 0.110, 0.130)), ((0, 0.085, 0.035), (0.094, 0.080, 0.090)), ((0, 0.040, 0.060), (0.070, 0.052, 0.066)), ((0, -0.02, 0.0), (0, 0.08, 0.0), 0.040, 0.050), ((0.074, 0.098, 0.080), (0.034, 0.026, 0.034)), ((-0.074, 0.098, 0.080), (0.034, 0.026, 0.034))], 'Skin', skin, voxel=0.0085, faces=1700)
    for s in (-1, 1):
        mid = (0.058 * s, 0.158, 0.098); p.ball(G(*mid), (0.052, 0.034, 0.052), 'Skin', dark, seg=20, rot=(0, 0, 18 * s)); p.ball(G(mid[0], mid[1], mid[2] + 0.004), 0.043, 'Plain', I('straw'), seg=22, gloss=0.1)
        p.ball(G(mid[0] - 0.004 * s, mid[1], mid[2] + 0.044), (0.017, 0.006, 0.017), 'Plain', I('red'), seg=16, gloss=0.1); p.ball(G(mid[0] - 0.004 * s, mid[1], mid[2] + 0.047), (0.005, 0.006, 0.015), 'Plain', I('eye'), seg=10, gloss=0.1); p.ball(G(mid[0] - 0.012, mid[1] + 0.014, mid[2] + 0.046), (0.006, 0.004, 0.006), 'Plain', I('white'), seg=8)
        p.soft([((0.010 * s, 0.180, 0.142), (0.058 * s, 0.205, 0.136), 0.013, 0.016), ((0.058 * s, 0.205, 0.136), (0.115 * s, 0.205, 0.075), 0.016, 0.008)], 'Skin', skin, voxel=0.006, faces=240)
        p.ball(G(0.010 * s, 0.098, 0.1275), (0.0045, 0.005, 0.0085), 'Plain', I('eye'), seg=8)
        p.lathe([(0.0, 0.030), (0.020, 0.028), (0.030, 0.012), (0.034, 0.0)], 'Metal', GOLD, c=G(0.128 * s, 0.170, -0.010), rot=(0, 90 * s, 0), seg=18, caps=False); p.tube([G(0.150 * s, 0.170, -0.010), G(0.200 * s, 0.200, -0.020), G(0.215 * s, 0.290, -0.030), G(0.215 * s, 0.360, -0.030)], [0.006, 0.006, 0.005, 0.004], 'Metal', HULL, seg=6, smooth_path=4)
        p.ball(G(0.215 * s, 0.372, -0.030), 0.020, 'Glow', OWN, seg=12)
        for y in (0.300, 0.325): p.ring(G(0.215 * s, y, -0.030), 0.014, 0.004, 'Metal', GOLD, seg=14, sides=5)
    # the grin
    p.ball(G(0, 0.054, 0.098), (0.066, 0.034, 0.026), 'Plain', I('maroon'), seg=24); teeth(p, 0.063, 0.131, 0.052, 9, 0.017, curve=0.008, deep=0.018); teeth(p, 0.043, 0.129, 0.044, 8, 0.015, curve=0.012, deep=0.016)
    lip = [(-0.072, 0.080, 0.088), (-0.040, 0.030, 0.121), (0, 0.021, 0.128), (0.040, 0.030, 0.121), (0.072, 0.080, 0.088)]; p.tube([G(*q) for q in lip], [0.004, 0.009, 0.010, 0.009, 0.004], 'Skin', skin, seg=7, smooth_path=4); p.tube([G(x, 0.0785 + 0.10 * abs(x) ** 1.5, z + 0.006) for x, _, z in lip], [0.004, 0.007, 0.007, 0.007, 0.004], 'Skin', skin, seg=7, smooth_path=4)
    # the band, and what it holds in
    p.lathe([(0.138, -0.026), (0.160, -0.018), (0.170, 0.018), (0.150, 0.030)], 'Metal', GOLD, c=G(0, 0.236, -0.018), rot=(-7, 0, 0), seg=36, caps=False)
    for i in range(10): a = 2 * PI * (i + 0.5) / 10; p.ball(G(math.sin(a) * 0.166, 0.236 + 0.020 * math.cos(a), -0.018 + math.cos(a) * 0.166), 0.0095, 'Metal', HULL, seg=8)
    c, r = Vector((0, 0.300, -0.022)), Vector((0.158, 0.128, 0.176)); on = lambda s, th, ph, o: c + Vector((math.sin(ph) * math.sin(th) * (r.x + o) * (1 - 0.0) + 0.012 * s, math.cos(th) * (r.y + o), math.cos(ph) * math.sin(th) * (r.z + o)))
    p.soft([((0.052 * s, 0.300, -0.022), (0.108, 0.125, 0.170)) for s in (-1, 1)], 'Skin', I('maroon'), voxel=0.010, faces=700)
    rnd = np.random.RandomState(11); inner = Skin(p, 'Head', ['Skin'], mid=(0, -0.022)); tree = BVHTree.FromPolygons(p.bins[('Head', 'Skin')]['v'], p.bins[('Head', 'Skin')]['f'])
    # folds: worms that turn wherever there's room left
    def fall(d, o): d = d.normalized(); hit = tree.ray_cast(G(*(c + d * 0.6)), -G(*d)); return c + d * (0.6 - hit[3] + o)
    for s in (-1, 1):
        taken = []; grid = [Vector((math.sin(ph) * math.sin(th) * s, math.cos(th), math.cos(ph) * math.sin(th))) for th in np.linspace(0.12, 1.50, 16) for ph in np.linspace(0.10, PI - 0.10, max(3, int(22 * math.sin(th)) + 2))]; rnd.shuffle(grid)
        for d in grid:
            q = fall(Vector(d), 0.004)
            if q.x * s < 0.016 or q.y < 0.262 or any((q - o).length < 0.0290 for o in taken): continue
            path = [q]; way = Vector(rnd.normal(size=3)); turn = rnd.choice((-1, 1)); taken.append(q)
            for step in range(10):
                n = (path[-1] - c).normalized(); way = way - n * way.dot(n); way.normalize(); ok = None
                for k in (0.55, 0.0, -0.6, 1.2, -1.2):
                    w = (Matrix.Rotation(k * turn, 3, n) @ way); e = fall(path[-1] + w * 0.026 - c, 0.004)
                    if e.x * s > 0.015 and e.y > 0.262 and all((e - o).length > 0.0285 for o in taken[:-1]): ok = (e, w); break
                if not ok: break
                path.append(ok[0]); taken.append(ok[0]); way = ok[1]; turn = -turn if step % 3 == 2 else turn
            if len(path) == 1: p.ball(G(*path[0]), 0.0165, 'Skin', I('blush'), seg=10); continue
            n = len(path); p.tube([G(*q) for q in path], [0.0165] * n, 'Skin', I('blush'), seg=6, smooth_path=2); p.ball(G(*path[0]), 0.0165, 'Skin', I('blush'), seg=7); p.ball(G(*path[-1]), 0.0165, 'Skin', I('blush'), seg=7)
    bigger(p, 'Head', 1.06)

    people.limbs(p, {
        'UpperArm': ([((0, 0, -0.005), (0, 0, U), 0.046, 0.038)], 'Cloth', suit, dict(voxel=0.0095, faces=260, gloss=0.45)), 'Forearm': ([((0, 0, 0), (0, 0, F - 0.10), 0.040, 0.034)], 'Cloth', suit, dict(voxel=0.0085, faces=220, gloss=0.45)),
        'Thigh': ([((0, 0, 0), (0, 0, T), 0.076, 0.050)], 'Cloth', suit, dict(voxel=0.012, faces=300, gloss=0.45)), 'Shin': ([((0, 0, 0), (0, 0, 0.26), 0.050, 0.046)], 'Cloth', suit, dict(voxel=0.010, faces=220, gloss=0.45)),
    })
    for part, z0, z1, r0, r1, n in (('UpperArm', 0.055, U - 0.045, 0.055, 0.045, 8), ('Thigh', 0.075, T - 0.06, 0.086, 0.060, 10)):  # ribs, like a hose
        p.part = part
        for i in range(n): t = i / (n - 1); hoop(p, z0 + (z1 - z0) * t, r0 + (r1 - r0) * t - 0.010, 0.0165, 'Cloth', suit)
    p.part = 'UpperArm'; p.soft([((0, 0, 0.0), (0.072, 0.072, 0.062))], 'Team', '#ffffff', voxel=0.010, faces=200); p.soft([((0, 0.004, U), (0.046, 0.046, 0.040))], 'Metal', HULL, voxel=0.009, faces=140)
    p.part = 'Forearm'; f = F; along(p, [(0.056, 0.100), (0.066, 0.104), (0.066, 0.120), (0.052, 0.130), (0.050, 0.25), (0.044, f - 0.05), (0.052, f - 0.045), (0.052, f - 0.020), (0.036, f - 0.010)], 'Team', '#ffffff'); hoop(p, 0.112, 0.064, 0.0085, 'Metal', GOLD); hoop(p, f - 0.032, 0.050, 0.0080, 'Metal', GOLD)
    p.part = 'Shin'; k = S; p.soft([((0, 0.014, 0.0), (0.056, 0.054, 0.052))], 'Metal', HULL, voxel=0.009, faces=180); along(p, [(0.052, 0.180), (0.076, 0.184), (0.078, 0.215), (0.062, 0.226), (0.058, 0.36), (0.052, k - 0.05), (0.056, k + 0.01)], 'Team', '#ffffff'); hoop(p, 0.200, 0.076, 0.0085, 'Metal', GOLD, 26); hoop(p, 0.36, 0.057, 0.0075, 'Metal', GOLD)
    p.part = 'Foot'; p.soft([((0, 0.03, -0.01), (0, -0.02, 0.0), 0.054, 0.054), ((0, -0.03, -0.01), (0, -0.045, 0.11), 0.052, 0.054), ((0, -0.040, 0.150), (0.066, 0.052, 0.066))], 'Team', '#ffffff', voxel=0.0095, faces=520, gloss=0.45); p.soft([((0, -0.084, -0.02), (0.056, 0.018, 0.050)), ((0, -0.084, 0.10), (0.068, 0.016, 0.116))], 'Metal', HULL, voxel=0.009, faces=200)
    ray(p, 0.076); p.part = 'Body'; return p


# ---------------------------------------------------------------- 3

def bug():
    """Not a little green man at all: a mantis with an officer's sash. Red eyes, feelers, jaws, plates, wings folded on its back."""
    p = Piece('Alien'); shell, dark, belly, red = I('teal'), I('hullshade'), I('straw'), I('red')
    p.part = 'Torso'
    p.soft([((0, 0.33, 0.0), (0.140, 0.13, 0.110)), ((0, 0.43, -0.012), (0.118, 0.070, 0.084)), ((0.08, 0.452, -0.006), (0.18, 0.464, -0.005), 0.052, 0.046), ((-0.08, 0.452, -0.006), (-0.18, 0.464, -0.005), 0.052, 0.046), ((0, 0.10, -0.004), (0, 0.25, 0.0), 0.058, 0.070), ((0, 0.0, 0.0), (0.108, 0.085, 0.092))], 'Skin', shell, voxel=0.0115, faces=1300, gloss=0.6)
    for i in range(6):  # rings of the belly, each under the last
        y = 0.215 - 0.044 * i; r = (0.092, 0.084, 0.082, 0.090, 0.102, 0.108)[i]; p.lathe([(r * 0.86, -0.026), (r * 1.04, -0.018), (r * 1.02, 0.006), (r * 0.84, 0.026)], 'Skin', belly, c=G(0, y, 0.004), seg=26, caps=False, wave=lambda a, t: 1 - 0.12 * abs(math.sin(a)) ** 2, gloss=0.5)
    b = Skin(p, 'Torso', ['Skin'])
    b.cloth(lambda a: 0.262 + 0.05 * abs(a), lambda a: 0.430 - 0.02 * abs(a), 0.012, 'Skin', belly, seg=18, rows=8, arc=(-0.72, 0.72), rim=0.006, rimcol=dark); b.crease([(0, 0.27), (0.02, 0.34), (0, 0.42)], 0.004, 0.014)
    p.soft([((0, 0.46, -0.012), (0, 0.62, 0.006), 0.032, 0.028)], 'Skin', dark, voxel=0.008, faces=160)
    for i in range(4): p.ring(G(0, 0.505 + 0.030 * i, -0.008 + 0.004 * i), 0.034 - 0.001 * i, 0.011, 'Skin', shell, seg=18, sides=7)
    # sash and medals
    b.strap([(-1.15, 0.455), (-0.62, 0.38), (-0.05, 0.27), (0.62, 0.16), (1.35, 0.075), (2.2, 0.10), (2.9, 0.22), (3.7, 0.36), (4.6, 0.44), (5.13, 0.455)], 0.078, 0.022, 'Team', '#ffffff', thick=0.012, n=7)
    for i, col in enumerate(('gold', 'red', 'hull')): a, y = 0.45 + 0.20 * i, 0.375 + 0.004 * i; b.button(a, y - 0.030, 0.0155, 0.022, 'Metal', GOLD if i != 2 else HULL, 0.4, 14); q = b.at(a, y, 0.020); p.box(G(*q), (0.020, 0.008, 0.032), 'Cloth', I(('red', 'gold', 'blue')[i]), rot=(0, 0, math.degrees(a)))
    for s in (-1, 1):
        for k_, (r, y, tip) in enumerate(((0.108, 0.470, 22), (0.088, 0.498, 18))):  # shoulder plates, two deep, with a spike
            p.lathe([(r * 0.95, -0.012), (r, 0.000), (r * 0.90, 0.022), (r * 0.62, 0.042), (0.0, 0.054)], 'Team' if k_ == 0 else 'Skin', '#ffffff' if k_ == 0 else shell, c=G((0.194 - 0.012 * k_) * s, y, -0.006), rot=(0, tip * s, 0), seg=26, caps=False, gloss=0.5)
            if k_ == 0: p.lathe([(0.0, -0.010), (r * 0.95, -0.012)], 'Plain', dark, c=G(0.194 * s, y, -0.006), rot=(0, tip * s, 0), seg=26, caps=False); m = at(G(0.194 * s, y, -0.006), (0, tip * s, 0)); p.tube([m @ Vector((math.cos(a) * r, math.sin(a) * r, -0.004)) for a in np.linspace(0, 2 * PI, 33)], 0.007, 'Metal', GOLD, seg=6)
        p.soft([((0.205 * s, 0.525, -0.010), (0.262 * s, 0.590, -0.030), 0.018, 0.003)], 'Skin', belly, voxel=0.005, faces=120)
        # wings, folded
        n = 14; out = [(0.02, 0.430), (0.080, 0.420), (0.125, 0.330), (0.150, 0.160), (0.140, -0.040), (0.105, -0.210), (0.060, -0.290), (0.022, -0.200), (0.012, 0.050)]
        edge = [G(x * s, y, -0.118 - 0.035 * math.sin(PI * min(1, (0.43 - y) / 0.5)) - 0.05 * max(0, 0.10 - y) + 0.24 * x * x * 4 * 0.3) for x, y in [tuple(q) for q in spline(out + out[:1], 4)][:-1]]; mid = sum(edge, Vector()) / len(edge); mid = mid + Vector((0, 0.018, 0)); e = len(edge); fs = [(i, (i + 1) % e, e) for i in range(e)]
        p.mesh(edge + [mid], fs + [f[::-1] for f in fs], 'Skin', I('tin'), smooth=80, gloss=0.8); p.tube(edge + edge[:1], 0.006, 'Skin', dark, seg=6)
        root = G(0.045 * s, 0.415, -0.122)
        for x, y in ((0.135, 0.18), (0.120, -0.08), (0.075, -0.24)): g = G(x * s, y, -0.128 - 0.05 * max(0, 0.10 - y)); h = root.lerp(g, 0.5) + Vector((0, 0.030, 0)); p.tube([root, h, g + Vector((0, 0.004, 0))], [0.006, 0.005, 0.003], 'Skin', dark, seg=5, smooth_path=4)
    p.lathe([(0.098, -0.024), (0.120, -0.018), (0.120, 0.018), (0.098, 0.024)], 'Team', '#ffffff', c=G(0, 0.015, 0.0), seg=28, caps=False, wave=lambda a, t: 1 - 0.14 * abs(math.sin(a)) ** 2); p.lathe([(0.0, 0.014), (0.030, 0.012), (0.040, 0.0)], 'Metal', GOLD, c=G(0, 0.015, 0.103), rot=(90, 0, 0), seg=6, caps=False); p.ball(G(0, 0.015, 0.118), (0.013, 0.007, 0.013), 'Glow', OWN, seg=10)

    p.part = 'Head'
    p.soft([((0, 0.205, -0.010), (0.112, 0.085, 0.098)), ((0.080, 0.232, 0.006), (0.066, 0.064, 0.074)), ((-0.080, 0.232, 0.006), (0.066, 0.064, 0.074)), ((0, 0.120, 0.034), (0.074, 0.085, 0.070)), ((0, 0.045, 0.068), (0.046, 0.050, 0.048)), ((0, -0.02, 0.0), (0, 0.10, 0.0), 0.030, 0.044), ((0, 0.270, -0.030), (0.058, 0.052, 0.080))], 'Skin', shell, voxel=0.0085, faces=1700, gloss=0.6)
    h = Skin(p, 'Head', ['Skin'], mid=(0, -0.01))
    h.cloth(lambda a: 0.070, lambda a: 0.118 - 0.05 * abs(a), 0.006, 'Skin', belly, seg=10, rows=4, arc=(-0.50, 0.50), rim=0.0045, rimcol=dark)
    for y in (0.140, 0.158, 0.176): h.crease([(-0.34, y + 0.010), (0, y), (0.34, y + 0.010)], 0.0032, 0.001)
    for s in (-1, 1):
        mid = Vector((0.118 * s, 0.232, 0.030)); turn = Matrix.Rotation(math.radians(-28 * s), 3, 'Y')  # eyes with many faces
        p.ball(G(*mid), (0.074, 0.076, 0.098), 'Skin', dark, seg=22, rot=(0, 24 * s, 0)); c = mid + Vector((0.010 * s, 0.004, 0.014)); p.ball(G(*c), (0.071, 0.074, 0.093), 'Glass', red, seg=26, rot=(0, 24 * s, 0), gloss=0.1)
        rot = Matrix.Rotation(math.radians(24 * s), 3, 'Y')
        for i in range(46):
            y = 1 - 2 * (i + 0.5) / 46; w = i * 2.39996; d = Vector((math.cos(w) * math.sqrt(1 - y * y), math.sin(w) * math.sqrt(1 - y * y), y))
            if d.y > 0.45: continue
            q = G(*c) + rot @ Vector((d.x * 0.0715, d.y * 0.0745, d.z * 0.0935)); p.ball(q, 0.0072, 'Plain', I('lampred') if i % 3 else I('maroon'), seg=6)
        p.ball(G(*(c + Vector((-0.016, 0.046, 0.056)))), (0.018, 0.008, 0.013), 'Plain', I('white'), seg=12, rot=(-30, 0, 0), gloss=0.1)
        # feelers, jaws
        path = spline([(0.030 * s, 0.290, 0.050), (0.060 * s, 0.390, 0.070), (0.140 * s, 0.480, 0.010), (0.215 * s, 0.500, -0.110), (0.260 * s, 0.450, -0.200)], 5); n = len(path); p.tube([G(*q) for q in path], [0.0125 * (1 - 0.72 * i / n) for i in range(n)], 'Skin', dark, seg=7)
        for i in range(2, n - 1, 3): p.ball(G(*path[i]), 0.0165 * (1 - 0.6 * i / n), 'Skin', shell, seg=8)
        p.ball(G(*path[0]), (0.020, 0.020, 0.016), 'Skin', belly, seg=12)
        p.soft([((0.036 * s, 0.062, 0.080), (0.066 * s, 0.022, 0.112), 0.020, 0.017), ((0.066 * s, 0.022, 0.112), (0.030 * s, -0.030, 0.138), 0.016, 0.004)], 'Skin', dark, voxel=0.0055, faces=240, gloss=0.7)
        p.soft([((0.018 * s, 0.030, 0.108), (0.026 * s, -0.030, 0.118), 0.008, 0.004)], 'Skin', belly, voxel=0.0035, faces=80)
        h.crease([(0.62 * s, 0.150), (0.80 * s, 0.120), (0.74 * s, 0.085)], 0.0035, 0.002)
    for x, y in ((-0.016, 0.205), (0.016, 0.205), (0, 0.228)): p.ball(G(x, y, 0.096), 0.0095, 'Plain', I('eye'), seg=10)
    p.soft([((0, 0.040, 0.112), (0.020, 0.018, 0.012))], 'Plain', I('maroon'), voxel=0.005, faces=100)

    joint = lambda z, r: ((0, 0.004, z), (r, r, r * 1.05))
    people.limbs(p, {
        'UpperArm': ([((0, 0, -0.005), (0, 0, U - 0.02), 0.040, 0.021), ((0, -0.004, 0.13), (0.040, 0.046, 0.095))], 'Skin', shell, dict(voxel=0.0085, faces=340, gloss=0.6)), 'Forearm': ([((0, 0, 0), (0, 0, F), 0.024, 0.026), ((0, 0.010, 0.13), (0.032, 0.044, 0.10))], 'Skin', shell, dict(voxel=0.0085, faces=320, gloss=0.6)),
        'Thigh': ([((0, 0, 0), (0, 0, T), 0.066, 0.026), ((0, 0.006, 0.17), (0.062, 0.076, 0.15))], 'Skin', shell, dict(voxel=0.011, faces=440, gloss=0.6)), 'Shin': ([((0, 0, 0), (0, 0, S), 0.028, 0.026), ((0, -0.012, 0.15), (0.040, 0.050, 0.12))], 'Skin', shell, dict(voxel=0.010, faces=360, gloss=0.6)),
    })
    p.part = 'UpperArm'; p.soft([joint(U, 0.031)], 'Skin', dark, voxel=0.008, faces=100)
    p.part = 'Forearm'; f = F
    for i in range(4): z = 0.045 + 0.050 * i; p.soft([((0, 0.040, z), (0, 0.082 - 0.006 * i, z - 0.030), 0.012, 0.002)], 'Skin', belly, voxel=0.005, faces=70)
    along(p, [(0.050, 0.205), (0.054, 0.212), (0.046, 0.27), (0.038, f - 0.05), (0.040, f - 0.014), (0.030, f - 0.006)], 'Team', '#ffffff'); along(p, [(0.030, 0.225), (0.050, 0.205)], 'Plain', I('eye')); hoop(p, 0.209, 0.052, 0.007, 'Metal', GOLD); hoop(p, f - 0.030, 0.039, 0.0075, 'Metal', GOLD)
    p.part = 'Thigh'; p.soft([joint(T, 0.040)], 'Skin', dark, voxel=0.009, faces=120); t = Skin(p, 'Thigh', ['Skin'], True)
    for i in range(3): z = 0.16 + 0.09 * i; q = t.at(0.45, z, -0.004); p.soft([(tuple(q), tuple(q + Vector((0.012, 0.040, 0.028))), 0.013, 0.002)], 'Skin', belly, voxel=0.005, faces=70)
    t.crease([(1.6, 0.05), (1.75, 0.17), (1.6, 0.32)], 0.004, 0.001)
    p.part = 'Shin'; k = S; along(p, [(0.052, 0.215), (0.058, 0.222), (0.050, 0.30), (0.036, 0.46), (0.040, k + 0.005)], 'Team', '#ffffff'); along(p, [(0.030, 0.24), (0.052, 0.215)], 'Plain', I('eye')); hoop(p, 0.219, 0.056, 0.007, 'Metal', GOLD)
    for i in range(2): z = 0.075 + 0.065 * i; p.soft([((0, -0.052, z), (0, -0.092, z + 0.035), 0.012, 0.002)], 'Skin', belly, voxel=0.005, faces=70)
    p.part = 'Foot'
    p.soft([((0, 0.03, -0.01), (0, -0.030, 0.0), 0.034, 0.036), ((0, -0.03, 0.0), (0, -0.058, 0.09), 0.036, 0.034)] + [((0.018 * i, -0.055, 0.08), (0.055 * i, -0.066, 0.190), 0.028, 0.022) for i in (-1, 1)] + [((0, -0.045, -0.02), (0, -0.072, -0.080), 0.026, 0.016)], 'Skin', shell, voxel=0.0085, faces=560, gloss=0.6)
    for i in (-1, 1): p.soft([((0.055 * i, -0.064, 0.190), (0.070 * i, -0.090, 0.262), 0.019, 0.003)], 'Skin', dark, voxel=0.005, faces=100)
    p.soft([((0, -0.072, -0.080), (0, -0.092, -0.125), 0.014, 0.003)], 'Skin', dark, voxel=0.005, faces=70)
    ray(p); p.part = 'Body'; return p


def hands(who):
    old = people.HIDE_ALIEN, people.HIDE_DARK
    if who == 'bug': people.HIDE_ALIEN, people.HIDE_DARK = I('teal'), I('hullshade')
    try: return people.alien_hands()
    finally: people.HIDE_ALIEN, people.HIDE_DARK = old
