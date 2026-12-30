"""The alien, but for the hands (people.py)."""
from clothes import *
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


def alien():
    """Something from the cover of a very old magazine: all skull, eyes and sneer, wide shoulders over no waist at all, a high collar and a short cape in the player's colour."""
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

    limbs(p, {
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
