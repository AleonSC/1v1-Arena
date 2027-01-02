"""Everything that moves, each a model of its own. They hang from the place they turn or swing round; forward is y (Unity's z), and up is up.

Where they are is Sim/Things.cs's business, how big they are too: the numbers here must fit those there.
"""
from base import *
from stored import stored


def _new(name): m = Model(name); m.part = 'Body'; return m


def Drone():
    """Four centimetres of racing drone. What is in Shell takes the pilot's colour. It is made for a unit of 0.42 across."""
    m = _new('Drone'); r = 0.072; dark, grey = '#1a1b20', '#4a4d57'
    t = lambda k, *a, f=PLASTIC, **q: m.toy(k, *a, fin=f, **q)
    m.part = 'Shell'
    for sx in (-1, 1):
        for sy in (-1, 1):
            c = (sx * 0.112, sy * 0.108, 0.0)
            t('lathe', [(r + 0.006, -0.026), (r + 0.013, -0.018), (r + 0.011, 0.022), (r + 0.016, 0.03), (r + 0.004, 0.03), (r, 0.018), (r + 0.001, -0.02)], 'Toy', '#ffffff', c=c, seg=30, caps=False)
    m.blob([((0, 0.02, 0.035), (0.052, 0.088, 0.044)), ((0, 0.075, 0.030), (0.040, 0.042, 0.034)), ((0, -0.06, 0.036), (0.034, 0.05, 0.030))], 'Toy', '#ffffff', voxel=0.006, smooth=5, faces=1500, alpha=CHINA)
    for s in (-1, 1): t('box', (s * 0.030, -0.128, 0.058), (0.006, 0.05, 0.046), 'Toy', '#ffffff', rot=(-24, s * 14, 0), bevel=0.002)
    m.part = 'Body'
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * 0.112, sy * 0.108
            for a in (0, 120, 240): q = math.radians(a + 20); t('box', (x + math.cos(q) * r / 2, y + math.sin(q) * r / 2, -0.018), (r, 0.007, 0.006), 'Toy', dark, rot=(0, 0, a + 20))
            t('cyl', (x, y, -0.008), 0.014, 0.03, 'Toy', '#c9862f', seg=14, bevel=0.002, f=GOLD); t('cyl', (x, y, -0.026), 0.016, 0.01, 'Toy', dark, seg=14)
            t('tube', [(sx * 0.035, sy * 0.045, 0.006), (sx * 0.062, sy * 0.066, 0.0)], 0.009, 'Toy', dark, seg=6)
            t('cyl', (x, y, -0.036), 0.012, 0.014, 'Toy', dark, seg=10, f=RUBBER)
    t('box', (0, 0, -0.004), (0.082, 0.15, 0.012), 'Toy', '#1f5f3a', bevel=0.003); t('box', (0, -0.012, -0.024), (0.052, 0.12, 0.026), 'Toy', '#d8d4ca', bevel=0.005); t('box', (0, -0.012, -0.024), (0.054, 0.022, 0.028), 'Toy', '#e8b62a', bevel=0.004)
    for i in range(5): t('box', (-0.028 + i * 0.014, 0.05 - (i % 2) * 0.08, 0.004), (0.009, 0.012, 0.007), 'Toy', dark)
    t('cyl', (0, 0.118, 0.034), 0.026, 0.028, 'Toy', dark, rot=(90, 0, 0), seg=20, bevel=0.003); t('cyl', (0, 0.136, 0.034), 0.019, 0.012, 'Toy', grey, rot=(90, 0, 0), seg=20, bevel=0.002, f=STEEL); t('ball', (0, 0.139, 0.034), (0.015, 0.008, 0.015), 'Toy', '#101a3a', seg=16, f=CHINA)
    for s in (-1, 1):  # it has got a face
        t('ball', (s * 0.031, 0.096, 0.060), 0.0165, 'Toy', '#ffffff', seg=16, f=CHINA); t('ball', (s * 0.032, 0.1095, 0.0635), 0.0078, 'Toy', '#101010', seg=10, f=CHINA)
    t('tube', [(0, -0.10, 0.05), (0, -0.135, 0.095), (0, -0.142, 0.135)], 0.0028, 'Toy', dark, seg=5); t('cyl', (0, -0.142, 0.14), 0.011, 0.02, 'Toy', '#c8352c', seg=12, bevel=0.002)
    # A paper-thin Santa hat, stuck on with tape
    m.blob([((0, -0.005, 0.088), (0.033, -0.020, 0.118), 0.030, 0.020), ((0.0, -0.012, 0.105), (0.03, -0.05, 0.128), 0.021, 0.009)], 'Weave', '#c01820', voxel=0.005, smooth=4, faces=420) if False else m.tube([(0, 0.0, 0.074), (0.004, -0.008, 0.098), (0.016, -0.026, 0.118), (0.030, -0.048, 0.116)], [0.031, 0.024, 0.014, 0.005], 'Weave', '#c01820', seg=14, smooth_path=4)
    t('ring', (0, 0, 0.077), 0.030, 0.0085, 'Toy', '#f6f2ea', seg=20, f=MATT); t('ball', (0.033, -0.053, 0.113), 0.0115, 'Toy', '#f6f2ea', seg=12, f=MATT)
    for s in (-1, 1): m.ball((s * 0.045, 0.118, 0.012), (0.009, 0.006, 0.009), 'Glow', '#fff2d8', seg=10, alpha=0)   # headlights
    m.part = 'Shell'; m.box((0, -0.115, 0.022), (0.05, 0.006, 0.010), 'Glow', '#ffffff', bevel=0.002, alpha=0)          # tail light, in their colour
    for sx in (-1, 1):
        for sy in (-1, 1): m.ring((sx * 0.112, sy * 0.108, -0.024), r + 0.005, 0.0035, 'Glow', '#ffffff', seg=26, sides=5, alpha=0)
    return m


def Rotor():
    m = _new('Rotor')
    for i in range(3):
        a = i * 120; q = math.radians(a)
        m.toy('box', (math.cos(q) * 0.036, math.sin(q) * 0.036, 0.0), (0.062, 0.017, 0.002), 'Toy', '#d8dbe2', rot=(18, 0, a), fin=SATIN)
    m.toy('cyl', (0, 0, 0.0), 0.011, 0.014, 'Toy', '#d8dbe2', seg=14, bevel=0.002); m.toy('cyl', (0, 0, 0.009), 0.005, 0.008, 'Toy', BRASS, seg=8, fin=GOLD)
    return m


def Engine():
    """The toy train: 1.5 long, its box half (0.44, 0.50, 0.72) round a height of 0.75."""
    m = _new('Engine'); red, black, gold = '#b3161c', '#1c1c20', BRASS; t = lambda k, *a, f=PLASTIC, **q: m.toy(k, *a, fin=f, **q)
    t('box', (0, 0, 0.36), (0.72, 1.42, 0.12), 'Toy', black, bevel=0.03); t('cyl', (0, 0.18, 0.74), 0.30, 0.94, 'Toy', '#1f5a34', rot=(90, 0, 0), seg=26, bevel=0.04); t('cyl', (0, 0.67, 0.74), 0.27, 0.05, 'Toy', gold, rot=(90, 0, 0), seg=24, f=GOLD)
    for y in (-0.1, 0.2, 0.48): t('ring', (0, y, 0.74), 0.30, 0.018, 'Toy', gold, rot=(90, 0, 0), seg=26, f=GOLD)
    t('box', (0, -0.46, 0.78), (0.76, 0.50, 0.74), 'Toy', red, bevel=0.04); t('box', (0, -0.46, 1.20), (0.88, 0.62, 0.09), 'Toy', black, bevel=0.04)
    for s in (-1, 1): m.box((s * 0.382, -0.46, 0.90), (0.01, 0.26, 0.26), 'Glow', '#ffc25a', alpha=0)
    t('lathe', [(0.10, 0), (0.09, 0.22), (0.15, 0.34), (0.15, 0.40), (0.10, 0.40)], 'Toy', black, c=(0, 0.42, 1.0), seg=18); t('ball', (0, 0.05, 1.05), (0.10, 0.10, 0.12), 'Toy', gold, seg=14, f=GOLD); m.ball((0, 0.72, 0.98), 0.085, 'Glow', '#fff0c0', seg=12, alpha=0); t('cyl', (0, 0.68, 0.98), 0.10, 0.08, 'Toy', gold, rot=(90, 0, 0), seg=16, f=GOLD)
    t('slab', [(-0.40, 0), (0.40, 0), (0.26, 0.26), (-0.26, 0.26)], 0.08, 'Toy', red, at((0, 0.80, 0.08), (74, 0, 0))); wheels(m, (-0.42, 0.02, 0.44), 0.19, 0.30, red)
    for s in (-1, 1): t('box', (s * 0.40, 0.22, 0.24), (0.03, 0.62, 0.05), 'Toy', SILVER, f=STEEL)
    return m


def wheels(m, ys, r, w, col):
    for y in ys:
        for s in (-1, 1): m.toy('cyl', (s * w, y, r + 0.03), r, 0.08, 'Toy', '#26262b', rot=(0, 90, 0), seg=20, bevel=0.015, fin=IRON); m.toy('cyl', (s * (w + 0.045), y, r + 0.03), r * 0.72, 0.02, 'Toy', col, rot=(0, 90, 0), seg=18); m.toy('cyl', (s * (w + 0.06), y, r + 0.03), r * 0.2, 0.03, 'Toy', BRASS, rot=(0, 90, 0), seg=10, fin=GOLD)


def _car(name, col, load):
    m = _new(name); t = lambda k, *a, f=PLASTIC, **q: m.toy(k, *a, fin=f, **q)
    t('box', (0, 0, 0.36), (0.74, 1.40, 0.12), 'Toy', '#1c1c20', bevel=0.03); wheels(m, (-0.42, 0.42), 0.17, 0.30, col)
    for s in (-1, 1): t('box', (s * 0.38, 0, 0.62), (0.06, 1.36, 0.44), 'Toy', col, bevel=0.02); t('box', (0, s * 0.66, 0.62), (0.74, 0.06, 0.44), 'Toy', col, bevel=0.02); t('box', (s * 0.415, 0, 0.62), (0.012, 1.1, 0.07), 'Toy', BRASS, f=GOLD); t('cyl', (0, s * 0.76, 0.36), 0.05, 0.14, 'Toy', SILVER, rot=(90, 0, 0), seg=10, f=STEEL)
    load(m, t); return m


def Coal(): 
    r = np.random.default_rng(5)
    return _car('Coal', '#1f4f8a', lambda m, t: [t('ball', (r.uniform(-0.28, 0.28), r.uniform(-0.56, 0.56), 0.80 + r.uniform(-0.05, 0.16)), tuple(r.uniform(0.09, 0.15, 3)), 'Toy', '#17171a', seg=7, f=SATIN) for _ in range(34)])


def Gifts():
    from living import parcel
    return _car('Gifts', '#1f5a34', lambda m, t: (parcel(m, (-0.02, 0.32, 0.46), (0.56, 0.52, 0.62), 0, 0, 8, withbow=True, bev=0.02), parcel(m, (0.04, -0.28, 0.46), (0.58, 0.56, 0.46), 4, 4, -6, withbow=True, bev=0.02)))


def Bears():
    return _car('Bears', '#c98a2a', lambda m, t: (m.join(stored('Teddy'), at((-0.02, -0.30, 0.44), (0, 0, 180), 0.115)), m.join(stored('Robot'), at((0.04, 0.32, 0.44), (0, 0, 170), 0.10)) if False else m.join(stored('Teddy'), at((0.03, 0.32, 0.44), (0, 0, 200), 0.105))))


def Pendulum():
    m = _new('Pendulum'); L = 8.5
    for s in (-1, 1): m.toy('cyl', (s * 0.05, 0, -L / 2 + 0.3), 0.03, L - 1.0, 'Toy', SILVER, seg=8, fin=STEEL)
    m.toy('box', (0, 0, -0.05), (0.26, 0.10, 0.3), 'Toy', BRASS, bevel=0.03, fin=GOLD); m.toy('box', (0, 0, -L + 1.0), (0.24, 0.10, 0.12), 'Toy', BRASS, bevel=0.03, fin=GOLD)
    with m.inside(at((0, 0, -L), (90, 0, 0))): m.toy('lathe', [(0, -0.13), (0.3, -0.13), (0.62, -0.10), (0.76, -0.04), (0.78, 0), (0.76, 0.04), (0.62, 0.10), (0.3, 0.13), (0, 0.13)], 'Toy', BRASS, seg=44, fin=GOLD); m.toy('ring', (0, 0, 0), 0.72, 0.075, 'Toy', shade(BRASS, 0.75), seg=44, fin=GOLD)
    for s in (-1, 1):  # a sun with a face on both sides
        for i in range(12): a = i * math.pi / 6; m.toy('box', (math.cos(a) * 0.46, s * 0.118, -L + math.sin(a) * 0.46), (0.18, 0.03, 0.05), 'Toy', shade(BRASS, 1.15), rot=(0, -math.degrees(a), 0), bevel=0.012, seg=1, fin=GOLD)
        for q in (-1, 1): m.toy('ball', (q * 0.11, s * 0.135, -L + 0.09), (0.04, 0.02, 0.055), 'Toy', '#3a2410', seg=10, fin=CHINA)
        m.toy('tube', [(-0.15, s * 0.135, -L - 0.08), (0, s * 0.14, -L - 0.15), (0.15, s * 0.135, -L - 0.08)], 0.018, 'Toy', '#3a2410', seg=6, smooth_path=4, fin=CHINA)
    m.toy('cyl', (0, 0, -L - 0.88), 0.05, 0.22, 'Toy', BRASS, seg=10, fin=GOLD)
    return m


def Wheel():
    """The great wheel: 2.15 to the middle of its rim, three spokes, the first along x."""
    from clock import gear
    m = _new('Wheel'); gear(m, (0, 0, 0), 2.26, 72, 0.22, spokes=3, rim=0.24, hub=0.36, bite=0.10, rot=(90, 0, 0))
    for i in range(3): a = math.radians(i * 120 + 60); m.toy('cyl', (math.cos(a) * 0.24, 0, math.sin(a) * 0.24), 0.04, 0.4, 'Toy', '#3a5fae', rot=(90, 0, 0), seg=10, fin=CHINA)
    m.toy('ring', (0, 0, 0), 2.02, 0.05, 'Toy', shade(BRASS, 1.1), rot=(90, 0, 0), seg=60, fin=GOLD)
    return m


FUR, BELLY = '#c07a3a', '#efe0c8'


def Paw():
    """The paw, soles to -z, claws towards y."""
    m = _new('Paw')
    m.blob([((0, 0, 0.02), (0.40, 0.42, 0.32))] + [((x, 0.32 - abs(x) * 0.22, -0.02), (0.15, 0.20, 0.19)) for x in (-0.26, -0.09, 0.09, 0.26)] + [((0, -0.1, 0.06), (0, -0.7, 0.14), 0.36, 0.30)], 'Weave', BELLY, voxel=0.035, smooth=5, faces=1700, paint=lambda p: BELLY if -p.y > -0.22 else FUR)
    for x in (-0.26, -0.09, 0.09, 0.26): m.toy('ball', (x, 0.36 - abs(x) * 0.22, -0.13), (0.08, 0.10, 0.06), 'Toy', '#d98a86', seg=10, fin=SATIN); m.toy('cyl', (x, 0.53 - abs(x) * 0.22, -0.05), 0.028, 0.20, 'Toy', '#f4efe6', r2=0.002, seg=8, rot=(-105, 0, 0), fin=CHINA)
    m.toy('ball', (0, 0.0, -0.24), (0.18, 0.15, 0.09), 'Toy', '#d98a86', seg=14, fin=SATIN)
    return m


def Arm():
    """The cat's arm, one long along y: the game stretches it from the shoulder to the paw."""
    m = _new('Arm'); m.tube([(0, y, 0) for y in np.linspace(0, 1, 15)], [0.42, 0.42, 0.41, 0.40, 0.38, 0.37, 0.36, 0.35, 0.34, 0.33, 0.33, 0.32, 0.32, 0.31, 0.31], 'Weave', FUR, seg=18, caps=True)
    b = m.bins[('Body', 'Weave')]; i = 0
    for f in b['f']:  # stripes
        y = sum(b['v'][k][1] for k in f) / len(f)
        for _ in f:
            if int(abs(y) * 14) % 3 == 0: b['c'][i] = (*rgb('#8a4a1e'), b['c'][i][3])
            i += 1
    return m


def Toast():
    """A slice, its top at z = 0.56 over its middle; flat across y."""
    m = _new('Toast'); s = 0.56; out = [(-s * 0.86, -s), (s * 0.86, -s), (s * 0.88, s * 0.35)] + [(s * 0.55 + math.cos(a) * s * 0.42, s * 0.58 + math.sin(a) * s * 0.42) for a in np.linspace(-0.4, math.pi * 0.62, 7)] + [(-s * 0.55 - math.cos(a) * s * 0.42, s * 0.58 + math.sin(a) * s * 0.42) for a in np.linspace(math.pi * 0.62, -0.4, 7)] + [(-s * 0.88, s * 0.35)]
    m.slab(out, 0.18, 'Ginger', '#8a5a2c', at((0, 0.09, 0), (90, 0, 0)), bevel=0.03); inn = [(x * 0.86, y * 0.86) for x, y in out]
    for k in (-1, 1): m.slab(inn, 0.02, 'Ginger', '#dca860', at((0, 0.10 if k > 0 else -0.08, 0), (90, 0, 0)))
    return m


def Fan():
    """The duct's fan: it turns round x. The first blade stands along z (Unity's y)... as in Things.Near."""
    m = _new('Fan'); m.toy('lathe', [(0.30, -0.22), (0.30, 0.16), (0.22, 0.27), (0, 0.31)], 'Toy', '#d8a030', rot=(0, 90, 0), seg=28, fin=PLASTIC); m.toy('cyl', (-0.23, 0, 0), 0.30, 0.03, 'Toy', '#2a2a2e', rot=(0, 90, 0), seg=28)
    for i in range(3):
        a = math.radians(i * 120); along, across = Vector((0, math.sin(a), math.cos(a))), Vector((0, math.cos(a), -math.sin(a)))
        def f(u, v, along=along, across=across): L = 0.18 + v * 1.22; w = 0.30 * (0.62 + 0.55 * math.sin(math.pi * min(1, 0.25 + v * 0.7))); tw = 0.5 * (1.3 - 0.6 * v); d = (across + Vector((1, 0, 0)) * tw).normalized(); return tuple(along * L + d * (u - 0.5) * 2 * w * (1 if v < 0.97 else 0.8) + Vector((0.03 * math.sin(math.pi * u), 0, 0)))
        m.cloth(f, 6, 12, 'Toy', '#9fb0b8', thick=0.035, tint=lambda u, v: '#e8d24a' if v > 0.88 else '#1c1c1f' if v > 0.8 else '#aab8bf', alpha=SATIN)
    return m


def _bauble(name, col, band):
    m = _new(name); q = 0.46
    m.toy('ball', (0, 0, 0), q, 'Toy', col, seg=36, fin=finish(0.94, True)); m.toy('cyl', (0, 0, q * 1.04), q * 0.2, q * 0.22, 'Toy', BRASS, seg=16, fin=GOLD); m.toy('ring', (0, 0, q * 1.28), q * 0.12, q * 0.03, 'Toy', BRASS, seg=12, rot=(90, 0, 0), fin=GOLD); m.toy('cyl', (0, 0, q + 0.93), 0.012, 1.75, 'Toy', BRASS, seg=5, fin=GOLD)
    for z in (-0.14, 0.14): m.toy('ring', (0, 0, z), math.sqrt(q * q - z * z), 0.018, 'Toy', band, seg=36, sides=6, fin=GOLD)
    for i in range(10): a = i * math.pi / 5; m.toy('ball', (math.cos(a) * q, math.sin(a) * q, 0), 0.045, 'Toy', band, seg=8, fin=GOLD)
    return m


def BaubleRed(): return _bauble('BaubleRed', '#b3161c', '#f2d27a')
def BaubleBlue(): return _bauble('BaubleBlue', '#1f4f9a', '#dfe6f0')
def BaubleGold(): return _bauble('BaubleGold', '#d9a441', '#b3161c')


def Hoop():
    """A ring of light to fly through, 1 in radius: the game makes it as big as it should be. It faces y."""
    m = _new('Hoop'); m.ring((0, 0, 0), 1.0, 0.055, 'Glow', '#ffffff', seg=56, sides=8, rot=(90, 0, 0), alpha=0)
    for i in range(6): a = i * math.pi / 3; m.box((math.cos(a) * 1.13, 0, math.sin(a) * 1.13), (0.14, 0.05, 0.05), 'Glow', '#ffffff', rot=(0, -math.degrees(a), 0), alpha=0)
    return m


MOVING = {f.__name__: f for f in (Drone, Rotor, Engine, Coal, Gifts, Bears, Pendulum, Wheel, Paw, Arm, Toast, Fan, BaubleRed, BaubleBlue, BaubleGold, Hoop)}
