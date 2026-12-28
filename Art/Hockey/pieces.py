"""Everything that moves on the table."""
from base import *
from kit import Model, at, bmesh
from table import Gate, Post, DARK, CHROME


def Mallet():
    """A striker. Alpha 1 takes the player's colour."""
    m = Model('Mallet')
    m.lathe([(0.0, 0.0015), (0.066, 0.0015), (0.0725, 0.004), (0.075, 0.010), (0.075, 0.026), (0.0735, 0.031), (0.070, 0.034)], 'Paint', '#f2f2f2', seg=48, alpha=1, caps=False, smooth=40)
    m.lathe([(0.070, 0.034), (0.066, 0.0335), (0.058, 0.026), (0.048, 0.0215), (0.036, 0.0205), (0.027, 0.0235), (0.0215, 0.031), (0.0195, 0.043), (0.0205, 0.056), (0.0245, 0.066), (0.0275, 0.0745), (0.0275, 0.0815),
             (0.0245, 0.0865), (0.018, 0.0895), (0.0135, 0.0895)], 'Paint', '#f2f2f2', seg=48, alpha=1, caps=False, smooth=50)
    m.lathe([(0.0135, 0.0895), (0.0125, 0.0885), (0.0, 0.0885)], 'Glow', '#ffffff', seg=32, alpha=1, caps=False)
    m.ring((0, 0, 0.0345), 0.0635, 0.0028, 'Glow', '#ffffff', seg=48, sides=8, alpha=1)
    m.ring((0, 0, 0.0145), 0.0752, 0.0022, 'Metal', '#dfe5ee', seg=48, sides=8)
    return m


def Puck():
    m = Model('Puck')
    k = PUCK / 0.05  # drawn 0.05 wide
    def lathe(pts, *a, **o): m.lathe([(r * k, h * k) for r, h in pts], *a, seg=48, caps=False, **o)
    lathe([(0.0, 0.002), (0.044, 0.002), (0.0485, 0.0045), (0.050, 0.008), (0.050, 0.0125), (0.048, 0.0165), (0.0445, 0.0175)], 'Paint', '#fbfbff', smooth=40)
    lathe([(0.0445, 0.0175), (0.0425, 0.0165), (0.036, 0.0165)], 'Paint', '#23242e')
    lathe([(0.036, 0.0165), (0.0345, 0.0182), (0.029, 0.0182), (0.0275, 0.0165)], 'Glow', '#ffffff', alpha=1)
    lathe([(0.0275, 0.0165), (0.0, 0.0165)], 'Paint', '#23242e')
    star = [(0.02 * k * (1 if i % 2 == 0 else 0.42) * math.sin(i * math.pi / 5), 0.02 * k * (1 if i % 2 == 0 else 0.42) * math.cos(i * math.pi / 5)) for i in range(10)][::-1]
    m.slab(star, 0.0016, 'Glow', '#ffffff', at((0, 0, 0.0163 * k)), alpha=1)
    return m


def Bumper():
    """A pinball bumper: comes up out of the ice."""
    m = Model('Bumper')
    m.lathe([(0.066, -0.05), (0.066, 0.004), (0.062, 0.010), (0.050, 0.014), (0.046, 0.020), (0.046, 0.036)], 'Metal', '#e8edf5', seg=40, caps=False)
    m.ring((0, 0, 0.026), 0.052, 0.0065, 'Glow', '#ffffff', seg=40, sides=10, alpha=1)
    m.part = 'Cap'
    m.lathe([(0.046, 0.034), (0.060, 0.038), (0.068, 0.044), (0.070, 0.050), (0.066, 0.057), (0.052, 0.065), (0.030, 0.070), (0.0, 0.0715)], 'Paint', '#ffc81a', seg=48, caps=False, smooth=60)
    for i in range(6):
        a = i * math.pi / 3
        m.slab([(-0.006, 0.030), (0.006, 0.030), (0.011, 0.056), (-0.011, 0.056)], 0.0022, 'Paint', '#e0202a', at((0, 0, 0.0655), (0, 0, math.degrees(a))) @ kit.turn(-14) @ kit.move(0, 0, 0.0), smooth=1)
    m.lathe([(0.020, 0.068), (0.019, 0.0745), (0.012, 0.0775), (0.0, 0.0785)], 'Glow', '#ffffff', seg=24, caps=False, alpha=1)
    return m


def Portal():
    m = Model('Portal')
    m.ring((0, 0, 0.002), 0.086, 0.0085, 'Metal', '#dfe5ee', seg=56, sides=10)
    m.ring((0, 0, 0.0065), 0.080, 0.0045, 'Glow', '#ffffff', seg=56, sides=8, alpha=1)
    for i in range(8):
        a = i * math.pi / 4
        m.box((math.cos(a) * 0.092, math.sin(a) * 0.092, 0.006), (0.012, 0.009, 0.010), 'Paint', '#23242e', bevel=0.002, rot=(0, 0, math.degrees(a)))
    disc(m, 0.078)
    return m


def disc(m, r, z=0.0012, rings=5, seg=48):
    """What a swirl is drawn on; its picture coordinates are the spot on it, from -1 to 1."""
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv')
    mid = bm.verts.new((0, 0, z)); rows = [[bm.verts.new((math.cos(a) * r * k / rings, math.sin(a) * r * k / rings, z)) for a in (j * 2 * math.pi / seg for j in range(seg))] for k in range(1, rings + 1)]
    for j in range(seg):
        bm.faces.new((mid, rows[0][j], rows[0][(j + 1) % seg]))
        for a, b in zip(rows, rows[1:]):
            bm.faces.new((a[j], b[j], b[(j + 1) % seg], a[(j + 1) % seg]))
    for f in bm.faces:
        for l in f.loops:
            l[lay].uv = (l.vert.co.x / r * 0.5 + 0.5, l.vert.co.y / r * 0.5 + 0.5)
    m.add(bm, 'Ice', '#ffffff', uv='own', part='Swirl', smooth=80)


def Hole():
    """A black hole, for the middle of the table."""
    m = Model('Hole')
    m.ring((0, 0, 0.0015), 0.205, 0.0045, 'Metal', '#5a5f74', seg=72, sides=8)
    m.ring((0, 0, 0.0045), 0.200, 0.0028, 'Glow', '#ffffff', seg=72, sides=6, alpha=1)
    disc(m, 0.2, rings=8, seg=64)
    return m


def Mill():
    """Two arms that sweep the middle of the table."""
    m = Model('Mill')
    m.lathe([(0.052, 0.0), (0.052, 0.006), (0.040, 0.012), (0.036, 0.040), (0.032, 0.052), (0.018, 0.058), (0.0, 0.059)], 'Metal', '#dfe5ee', seg=36, caps=False)
    m.lathe([(0.016, 0.057), (0.015, 0.063), (0.0, 0.065)], 'Glow', '#ffffff', seg=20, caps=False, alpha=1)
    for s in (1, -1):
        m.box((s * 0.17, 0, 0.021), (0.27, 0.030, 0.030), 'Paint', '#f4f4fa', bevel=0.010, seg=3)
        for i in range(4):
            m.box((s * (0.085 + i * 0.058), 0, 0.0365), (0.026, 0.031, 0.003), 'Paint', '#ff9a1a', bevel=0.0012, rot=(0, 0, 0))
        m.cyl((s * 0.300, 0, 0.021), 0.020, 0.034, 'Rubber', '#1a1b24', seg=24, bevel=0.004)
        for e in (1, -1):
            m.box((s * 0.17, e * 0.0152, 0.021), (0.24, 0.003, 0.006), 'Glow', '#ffffff', alpha=1)
    return m


def Shield():
    """Bars of light across a goal, one metre long along x, with the feet they come from."""
    m = Model('Shield')
    m.box((0, 0, 0.024), (1, 0.010, 0.046), 'Glow', '#ffffff', alpha=1, bevel=0.003)
    return m


def Frost():
    """Ice round a frozen mallet."""
    import random
    r = random.Random(4); m = Model('Frost')
    for i in range(15):
        a, far, high = i * 2.4, 0.03 + 0.055 * (i / 15) ** 0.5, r.uniform(0.045, 0.105) * (1.15 - 0.5 * i / 15)
        w = r.uniform(0.018, 0.030)
        m.lathe([(w, 0.0), (w * 1.12, high * 0.55), (0.0, high)], 'Glass', '#bfeaff', c=(math.cos(a) * far, math.sin(a) * far, 0), seg=6, rot=(math.sin(a) * -22 * far / 0.08, math.cos(a) * 22 * far / 0.08, r.uniform(0, 60)), smooth=0)
    m.lathe([(0.098, 0.0), (0.092, 0.012), (0.078, 0.022), (0.05, 0.026), (0.0, 0.027)], 'Glass', '#d8f4ff', seg=14, wave=lambda a, t: 1 + 0.09 * math.sin(a * 5 + 1), smooth=0, caps=False)
    return m


# ---------------------------------------------------------------- power-ups: a coin with a sign on it, facing up

def coin(name, col, sign):
    m = Model(name)
    m.lathe([(0.0, -0.007), (0.050, -0.007), (0.056, -0.004), (0.057, 0.0), (0.056, 0.004), (0.052, 0.007), (0.047, 0.007), (0.044, 0.004), (0.0, 0.004)], 'Paint', col, seg=6 * 8, caps=False, smooth=35)
    m.ring((0, 0, 0.0065), 0.0495, 0.0028, 'Glow', '#ffffff', seg=48, sides=6, alpha=1)
    sign(m)
    return m


def flat(m, pts, h=0.006, mat='Glow', col='#ffffff', z=0.0035, **k):
    area = sum(a[0] * b[1] - b[0] * a[1] for a, b in zip(pts, pts[1:] + pts[:1]))
    m.slab(pts if area > 0 else pts[::-1], h, mat, col, at((0, 0, z)), alpha=k.pop('alpha', 0), smooth=30, **k)


def curve(pts, steps=5):
    """A closed smooth line through points."""
    n, out = len(pts), []
    for i in range(n):
        a, b, c, d = pts[i - 1], pts[i], pts[(i + 1) % n], pts[(i + 2) % n]
        for s in range(steps):
            t = s / steps
            out.append(tuple(0.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t ** 3) for j in (0, 1)))
    return out


def TokenFire():
    def sign(m):
        flat(m, curve([(0, -0.034), (0.022, -0.026), (0.028, -0.006), (0.018, 0.012), (0.013, 0.004), (0.004, 0.036), (-0.010, 0.016), (-0.016, 0.022), (-0.027, -0.004), (-0.020, -0.026)]), col='#fff0c0')
        flat(m, curve([(0, -0.028), (0.011, -0.020), (0.010, -0.006), (0.000, 0.010), (-0.010, -0.006), (-0.011, -0.020)]), h=0.0085, col='#ff5a14')
    return coin('TokenFire', '#d8240c', sign)


def TokenGhost():
    def sign(m):
        top = [(0.026 * math.cos(a), 0.006 + 0.028 * math.sin(a)) for a in np.linspace(0, math.pi, 13)]
        flat(m, top + [(-0.026, -0.028), (-0.0175, -0.020), (-0.0088, -0.030), (0, -0.020), (0.0088, -0.030), (0.0175, -0.020), (0.026, -0.028)], col='#ffffff')
        for s in (1, -1):
            m.cyl((s * 0.010, 0.008, 0.0098), 0.0062, 0.003, 'Paint', '#1a1030', seg=16)
    return coin('TokenGhost', '#6a2cd8', sign)


def TokenShield():
    def sign(m):
        flat(m, curve([(0, 0.034), (0.014, 0.028), (0.028, 0.024), (0.027, 0.000), (0.016, -0.022), (0, -0.034), (-0.016, -0.022), (-0.027, 0.000), (-0.028, 0.024), (-0.014, 0.028)], 4), col='#d8fff0')
        flat(m, [(-0.005, 0.018), (0.005, 0.018), (0.005, 0.005), (0.016, 0.005), (0.016, -0.005), (0.005, -0.005), (0.005, -0.019), (-0.005, -0.019), (-0.005, -0.005), (-0.016, -0.005), (-0.016, 0.005), (-0.005, 0.005)], h=0.0085, mat='Paint', col='#0a8a4a')
    return coin('TokenShield', '#0fae5c', sign)


def TokenGiant():
    def sign(m):
        for a in range(4):
            t = math.radians(45 + a * 90)
            rot = lambda x, y: (x * math.cos(t) - y * math.sin(t), x * math.sin(t) + y * math.cos(t))
            flat(m, [rot(*p) for p in ((0.006, -0.004), (0.020, -0.004), (0.020, -0.012), (0.036, 0.0), (0.020, 0.012), (0.020, 0.004), (0.006, 0.004))], col='#fff6d0')
    return coin('TokenGiant', '#f0a010', sign)


def TokenFreeze():
    def sign(m):
        for i in range(6):
            t = i * math.pi / 3
            rot = lambda x, y: (x * math.cos(t) - y * math.sin(t), x * math.sin(t) + y * math.cos(t))
            flat(m, [rot(*p) for p in ((0, -0.0028), (0.036, -0.0028), (0.036, 0.0028), (0, 0.0028))], col='#e8fbff')
            for s in (1, -1):
                flat(m, [rot(*p) for p in ((0.019, 0), (0.0225, 0), (0.0325, s * 0.011), (0.0285, s * 0.0125))], col='#e8fbff')
    return coin('TokenFreeze', '#1590e0', sign)


def TokenSplit():
    def sign(m):
        for i in range(3):
            a = math.radians(90 + i * 120)
            m.lathe([(0.0135, 0.0), (0.0135, 0.006), (0.0115, 0.0075), (0.0, 0.0075)], 'Glow', '#ffffff', c=(math.cos(a) * 0.018, math.sin(a) * 0.018, 0.0035), seg=24, caps=False, alpha=0)
            m.cyl((math.cos(a) * 0.018, math.sin(a) * 0.018, 0.0115), 0.006, 0.002, 'Paint', '#d0189a', seg=16)
    return coin('TokenSplit', '#e0209a', sign)


TOKENS = [TokenFire, TokenGhost, TokenShield, TokenGiant, TokenFreeze, TokenSplit]
MOVING = [Mallet, Puck, Gate, Post, Bumper, Portal, Hole, Mill, Shield, Frost] + TOKENS
