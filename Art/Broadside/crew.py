"""The sailor, in pieces that each turn round their own joint (that's their origin), and the hands and tools players see of their own."""
from base import *
import people  # Heist's: for its fists

SKIN, SHIRT, BREECH, BOOT, VEST, HAIR = '#b87a56', '#ece7db', '#34384a', '#2c2019', '#4b3a2c', '#3a2417'
# Where the joints are on somebody who stands: ShipCrew.cs has the same.
SHOULDER, NECK, HIP, UPPER, FORE_ARM, THIGH, SHIN = (0.205, 1.43), 1.485, (0.1, 0.94), 0.29, 0.27, 0.44, 0.46


def Torso():
    """From the hips up; the origin is between them."""
    m = Model('Torso', 21)
    m.part = 'Torso'
    h = HIP[1]
    m.blob([((0, 0.01, 0.0), (0.152, 0.113, 0.108)), (Vector((-0.07, 0.01, -0.05)), Vector((0.07, 0.01, -0.05)), 0.075, 0.075)], 'Cloth', BREECH, 0.016, 4, 700)
    m.blob([((0, 0.01, 0.07), (0.148, 0.108, 0.07)), ((0, 0.005, 0.16), (0.15, 0.108, 0.16)), ((0, 0.0, 0.33), (0.18, 0.12, 0.15)), ((0, 0.01, 0.45), (0.19, 0.1, 0.09)), (Vector((-0.17, 0.01, 0.47)), Vector((0.17, 0.01, 0.47)), 0.075, 0.075), (Vector((0, 0.01, 0.48)), Vector((0, 0.0, 0.57)), 0.07, 0.058)],
           'Striped', SHIRT, 0.014, 5, 3600)
    m.stripe((0, 0, 1))
    # An open waistcoat, a sash and a belt.
    def shell(u, v):
        a = math.radians(-90 + 34 + (360 - 68) * u)
        z = 0.06 + 0.42 * v
        rx, ry = 0.178 + 0.03 * math.sin(min(1, v * 1.2) * 1.6), 0.128 + 0.012 * math.sin(v * 2.4)
        k = 1 - 0.32 * ramp(0.86, 1.0, v)
        return Vector((math.cos(a) * rx * k, math.sin(a) * ry * k + 0.005, z))
    ramp = ballbase.ramp
    m.cloth(shell, 30, 10, 'Hide', VEST, thick=0.012, toward=None)
    m.lathe([(0.158, 0.0), (0.168, 0.02), (0.166, 0.075), (0.156, 0.095)], 'Cloth', '#f2eee6', (0, 0.008, -0.005), size=(1, 0.77, 1), seg=26, alpha=1.0)
    m.lathe([(0.169, 0.0), (0.172, 0.01), (0.172, 0.035), (0.168, 0.045)], 'Hide', '#241a12', (0, 0.008, 0.02), size=(1, 0.77, 1), seg=26)
    m.box((0, -0.127, 0.042), (0.06, 0.016, 0.052), 'Brass', BRASS, 0.006); m.box((0, -0.133, 0.042), (0.032, 0.012, 0.026), 'Hide', '#241a12', 0.002)
    m.tube([(0.13, -0.07, 0.03), (0.15, -0.075, -0.09), (0.14, -0.08, -0.2)], [0.03, 0.028, 0.034], 'Cloth', '#f2eee6', seg=8, flat=0.4, alpha=1.0, smooth_path=3)
    return m


def Head():
    """The origin is where the neck ends."""
    m = Model('Head', 22)
    m.part = 'Head'
    m.blob([(Vector((0, 0.01, -0.03)), Vector((0, 0.0, 0.06)), 0.055, 0.052), ((0, 0.0, 0.15), (0.077, 0.095, 0.105)), ((0, -0.028, 0.085), (0.056, 0.06, 0.055)), ((0, -0.088, 0.062), (0.024, 0.02, 0.018)), (Vector((0, -0.092, 0.155)), Vector((0, -0.112, 0.118)), 0.012, 0.019), ((-0.081, 0.012, 0.128), (0.013, 0.024, 0.033)), ((0.081, 0.012, 0.128), (0.013, 0.024, 0.033)), ((0.034, -0.077, 0.176), (0.028, 0.016, 0.011)), ((-0.034, -0.077, 0.176), (0.028, 0.016, 0.011))],
           'Flesh', SKIN, 0.0075, 3, 4200)
    for s in (-1, 1):
        m.ball((s * 0.033, -0.082, 0.151), (0.0135, 0.0095, 0.0085), 'Paint', '#f4f1ea', seg=12); m.ball((s * 0.033, -0.0905, 0.151), (0.006, 0.004, 0.0065), 'Paint', '#2a1a10', seg=10)
        m.box((s * 0.034, -0.0935, 0.172), (0.036, 0.012, 0.0095), 'Cloth', HAIR, 0.003, rot=(0, s * 6, 0))
        m.tube([(s * 0.008, -0.103, 0.088), (s * 0.03, -0.092, 0.082), (s * 0.05, -0.07, 0.078)], [0.008, 0.009, 0.003], 'Cloth', HAIR, seg=8, smooth_path=3)
        m.blob([((s * 0.058, 0.02, 0.1), (0.022, 0.05, 0.05))], 'Cloth', HAIR, 0.012, 3, 200)
    m.tube([(-0.02, -0.099, 0.071), (0.0, -0.103, 0.069), (0.02, -0.099, 0.071)], 0.0045, 'Flesh', '#8a4a3c', seg=6)
    m.blob([((0, 0.055, 0.1), (0.06, 0.04, 0.06))], 'Cloth', HAIR, 0.014, 3, 300)
    # The headscarf, in the player's colour, knotted behind.
    prof = [(0.0835, 0.0), (0.0885, 0.006), (0.0885, 0.028), (0.083, 0.06), (0.062, 0.09), (0.03, 0.106), (0, 0.109)]
    m.lathe(prof, 'Cloth', '#f4f0ea', (0, 0.002, 0.182), rot=(-9, 0, 0), size=(0.94, 1.15, 1), seg=26, alpha=1.0, wave=lambda a, t: 1 + 0.018 * math.sin(a * 5) * t)
    m.ball((0.0, 0.112, 0.17), (0.022, 0.018, 0.018), 'Cloth', '#f4f0ea', seg=12, alpha=1.0)
    for s in (-1, 1): m.tube([(0, 0.115, 0.168), (s * 0.02, 0.135, 0.12), (s * 0.035, 0.13, 0.06)], [0.012, 0.02, 0.014], 'Cloth', '#f4f0ea', seg=8, flat=0.35, alpha=1.0, smooth_path=3)
    m.ring((0.085, 0.01, 0.09), 0.011, 0.0025, 'Brass', BRASS, rot=(90, 0, 60), seg=14, sides=6)
    for b in m.bins.values(): b['v'] = [(x * 1.1, y * 1.1, z * 1.08) for x, y, z in b['v']]
    return m


def UpperArm():
    """Hangs down (-z) from the shoulder."""
    m = Model('UpperArm', 23)
    m.part = 'UpperArm'
    m.blob([((0, 0, -0.005), (0.068, 0.07, 0.072)), (Vector((0, 0, 0)), Vector((0, 0, -UPPER)), 0.062, 0.05), ((0, 0, -UPPER), 0.052)], 'Striped', SHIRT, 0.011, 3, 1500)
    m.stripe((0, 0, 1))
    return m


def ForeArm():
    """From the elbow down, with a hand closed as if round a bar that runs from side to side."""
    m = Model('ForeArm', 24)
    m.part = 'ForeArm'
    m.lathe([(0.046, 0.045), (0.058, 0.03), (0.061, -0.03), (0.054, -0.06), (0.044, -0.062)], 'Cloth', SHIRT, seg=18, alpha=0.0)
    w = Vector((0, 0, -FORE_ARM + 0.03))
    shapes = [(Vector((0, 0, 0)), Vector((0, 0, -0.1)), 0.045, 0.046), (Vector((0, 0, -0.1)), w, 0.044, 0.03), (w, w + Vector((0, 0.0, -0.05)), 0.031, 0.037)]
    for i in range(4):
        x = (i - 1.5) * 0.021
        b = w + Vector((x, 0.012, -0.06))
        shapes += [(b, b + Vector((0, -0.012, -0.036)), 0.0145, 0.0135), (b + Vector((0, -0.012, -0.036)), b + Vector((0, -0.046, -0.034)), 0.0135, 0.0125), (b + Vector((0, -0.046, -0.034)), b + Vector((0, -0.05, -0.006)), 0.0125, 0.011)]
    shapes += [(w + Vector((0.03, -0.012, -0.022)), w + Vector((0.012, -0.056, -0.05)), 0.016, 0.0125)]
    m.blob(shapes, 'Flesh', SKIN, 0.007, 2, 2200)
    return m


def Thigh():
    m = Model('Thigh', 25)
    m.part = 'Thigh'
    m.blob([((0, 0.005, -0.01), (0.092, 0.1, 0.09)), (Vector((0, 0, 0)), Vector((0, 0, -THIGH)), 0.088, 0.064), ((0, 0, -THIGH), 0.066)], 'Cloth', BREECH, 0.014, 4, 1400)
    return m


def Shin():
    """With its boot; the sole is SHIN + 0.04 below the knee."""
    m = Model('Shin', 26)
    m.part = 'Shin'
    m.blob([(Vector((0, 0, 0.0)), Vector((0, 0.004, -0.2)), 0.064, 0.062)], 'Cloth', BREECH, 0.014, 3, 500)
    m.lathe([(0.076, -0.12), (0.08, -0.13), (0.079, -0.18), (0.066, -0.19)], 'Hide', '#4a3626', seg=20)
    s = -SHIN
    m.blob([(Vector((0, 0.004, -0.16)), Vector((0, 0.008, s + 0.05)), 0.07, 0.052), (Vector((0, 0.02, s + 0.02)), Vector((0, -0.11, s)), 0.05, 0.042), ((0, -0.13, s + 0.0), (0.045, 0.06, 0.038))], 'Hide', BOOT, 0.011, 3, 1500)
    m.slab([(-0.045, 0.07), (-0.05, 0.0), (-0.043, -0.06), (-0.051, -0.13), (-0.03, -0.19), (0.0, -0.198), (0.03, -0.19), (0.051, -0.13), (0.043, -0.06), (0.05, 0.0), (0.045, 0.07)], 0.02, 'Hide', '#17100b', at((0, 0, s - 0.042)), 0.003)
    return m


def standing():
    """All of it put together, for a picture: (where, model)."""
    out = [(move(0, 0, HIP[1]), Torso()), (move(0, 0, NECK), Head())]
    for s in (-1, 1):
        a = move(s * SHOULDER[0], 0, SHOULDER[1]) @ turn(8, s * -10, 0)
        out += [(a, UpperArm()), (a @ move(0, 0, -UPPER) @ turn(-28, 0, 0) @ kit.scale(-s, 1, 1), ForeArm())]
        g = move(s * HIP[0], 0, HIP[1])
        out += [(g, Thigh()), (g @ move(0, 0, -THIGH), Shin())]
    return out


def own(kind, s, gx):
    """A fist as the player sees it, from ../Heist/people.py: bare, with a sleeve in the player's colour."""
    m = people.fist('guard', s, gx)
    out = Model('Hand', 30)
    for (part, mat), b in m.bins.items():
        if mat == 'Paint': continue
        new = {'Skin': 'Flesh', 'Fabric': 'Striped'}[mat]
        c = rgb(SKIN) if mat == 'Skin' else rgb('#f0ece2')
        b['c'] = [(*c, 0.0) for _ in b['c']]
        out.bins[(part, new)] = b
    out.stripe((s * 0.09, 0.95, -0.3))
    return out


def GripL(): return own('guard', 1, 'z')
def GripR(): return own('guard', -1, 'z')
def PoleL(): return own('guard', 1, 'y')
def PoleR(): return own('guard', -1, 'y')


def Linstock():
    """The stick with the slow match: it runs ahead from the hand at the origin."""
    m = Model('Linstock', 31)
    m.part = 'Stick'
    m.tube([(0, 0.2, 0), (0, -0.42, 0)], [0.014, 0.011], 'Oak', '#94693e', seg=8)
    m.lathe([(0.013, 0), (0.017, 0.01), (0.015, 0.05)], 'Brass', BRASS, (0, -0.38, 0), rot=(90, 0, 0), seg=12)
    for s in (-1, 1): m.tube([(0, -0.42, 0), (s * 0.026, -0.46, 0.004), (s * 0.02, -0.5, 0.012)], [0.006, 0.006, 0.003], 'Brass', BRASS, seg=6, smooth_path=3)
    m.tube([(0.015, -0.2, 0), (-0.015, -0.27, 0.004), (0.015, -0.34, 0), (-0.008, -0.42, 0.012), (0.0, -0.5, 0.02)], 0.006, 'Rope', ROPE, seg=6, smooth_path=4)
    m.ball((0.0, -0.51, 0.022), 0.009, 'Lamp', '#ff6a1e', seg=10, part='Ember')
    return m


def Rammer():
    """Pushes the next shot home. The head is ahead (-y)."""
    m = Model('Rammer', 32)
    m.part = 'Stick'
    m.tube([(0, 0.35, 0), (0, -1.0, 0)], 0.014, 'Oak', '#a47a4c', seg=8)
    m.lathe([(0.02, 0), (0.05, 0.02), (0.05, 0.13), (0.03, 0.15), (0, 0.152)], 'Oak', '#7c5734', (0, -0.96, 0), rot=(90, 0, 0), seg=16)
    m.ring((0, -1.04, 0), 0.05, 0.007, 'Rope', ROPE, rot=(90, 0, 0), seg=18, sides=5)
    return m


def Bucket():
    """The origin is the middle of its rim. Water: a disc at the rim, which the game lowers and hides."""
    m = Model('Bucket', 33)
    m.part = 'Bucket'
    n, h, r0, r1 = 14, 0.25, 0.115, 0.145
    for i in range(n):
        a = i * 2 * math.pi / n
        d = Vector((math.cos(a), math.sin(a), 0))
        m.beam(d * r0 + Vector((0, 0, -h)), d * r1 + Vector((0, 0, 0.0)), 2 * math.pi * r1 / n * 0.97, 0.016, '#94693e', up=d, bevel=0.004, taper=1.0, much=0.13)
    m.cyl((0, 0, -h + 0.02), r0, 0.016, 'Oak', '#6b4a2d', seg=n)
    for z in (-0.2, -0.05):
        r = (r1 + (r0 - r1) * -z / h + 0.0095) / math.cos(math.pi / n)
        m.lathe([(r - 0.004, -0.014), (r + 0.001, -0.013), (r + 0.004, 0.013), (r, 0.014)], 'Iron', IRON, (0, 0, z), rot=(0, 0, 180 / n), seg=n, caps=False)
    for s in (-1, 1): m.box((s * 0.153, 0, -0.03), (0.012, 0.045, 0.08), 'Iron', IRON, 0.004)
    m.tube([(0.155 * math.cos(a), 0, 0.17 * math.sin(a) - 0.01) for a in np.linspace(0, math.pi, 13)], 0.0085, 'Rope', ROPE, seg=8)
    m.cyl((0, 0, -0.03), r1 - 0.012, 0.004, 'Paint', '#2f6a72', seg=24, part='Water')
    return m


MOVING = [Torso, Head, UpperArm, ForeArm, Thigh, Shin, GripL, GripR, PoleL, PoleR, Linstock, Rammer, Bucket]
HANDS = [GripL, GripR, PoleR, Bucket, Linstock, Rammer]
