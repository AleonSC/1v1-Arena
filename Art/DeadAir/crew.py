"""The boarder in their space suit, the operator in their overalls, and the boarder's hands as they see them themselves.

Both stand on the skeleton Heist's people have (../Heist/people.py), so DeadAirPeople.cs can move them the same way.
"""
import importlib.util
from base import *


def _heist():
    """Heist's people.py, which looks for its own props while it loads."""
    folder = os.path.join(HERE, '..', 'Heist'); mine = sys.modules.pop('props', None)
    def load(name):
        spec = importlib.util.spec_from_file_location(name, os.path.join(folder, name + '.py')); mod = importlib.util.module_from_spec(spec)
        sys.modules[name] = mod; spec.loader.exec_module(mod); return mod
    out = kit.OUT; load('props'); people = load('people'); kit.OUT = out
    del sys.modules['props'], sys.modules['people']
    if mine: sys.modules['props'] = mine
    return people


people = _heist()
bones, limb, hand_shapes, rig = people.bones, people.limb, people.hand_shapes, people.rig
angles = lambda d: [math.degrees(q) for q in d.to_track_quat('Z', 'Y').to_euler()]
SUIT, GLOVE, SOLE = '#c9c3b2', '#3a3d42', '#1d1f22'


def Boarder():
    sk = bones(1.8, 0.2, 0.105)
    m = Model('Boarder')
    m.part = 'Soft'
    body = [((0, 0.012, 1.36), (0.2, 0.145, 0.17)), ((0, 0.0, 1.44), (0.19, 0.13, 0.09)), ((0, 0.0, 1.17), (0.165, 0.13, 0.15)), ((0, 0.02, 1.02), (0.175, 0.14, 0.11))]
    for n in 'LR':
        s = 1 if n == 'L' else -1
        body += [limb(sk, 'Arm' + n, 0.084, 0.07), (sk['Arm' + n][0] + Vector((-s * 0.02, 0, 0)), 0.092), limb(sk, 'Fore' + n, 0.071, 0.06, b=0.9), limb(sk, 'Leg' + n, 0.115, 0.09), ((s * 0.1, 0.045, 0.94), (0.1, 0.1, 0.1)), limb(sk, 'Shin' + n, 0.089, 0.078, b=0.85)]
        # Folds at the elbows and knees.
        for bone, r in (('Arm', 0.075), ('Leg', 0.096)):
            a, b = sk[bone + n][:2]; d = (b - a).normalized()
            for k in (-0.045, 0, 0.045): body.append((b + d * k - d * 0.004, b + d * k + d * 0.004, r, r))
    m.blob(body, 'Fabric', SUIT, 0.014, 3, 11000)
    for n in 'LR':
        s = 1 if n == 'L' else -1
        # Heavy boots with a magnet in the sole.
        a = sk['Foot' + n][0]
        m.part = 'Soft'
        m.blob([(a + Vector((0, 0.005, 0.15)), a, 0.082, 0.07), (a + Vector((0, 0.02, -0.03)), a + Vector((s * 0.004, -0.13, -0.035)), 0.06, 0.058), (a + Vector((s * 0.004, -0.15, -0.04)), (0.064, 0.075, 0.05))], 'Fabric', GLOVE, 0.013, 3, 1700)
        m.part = 'Foot' + n
        m.slab([(-0.06, 0.085), (-0.06, -0.02), (-0.072, -0.15), (-0.042, -0.235), (0.042, -0.235), (0.072, -0.15), (0.06, -0.02), (0.06, 0.085)], 0.035, 'Rubber', SOLE, move(a.x + s * 0.004, a.y, 0.0), 0.006)
        m.box((a.x, a.y - 0.05, 0.022), (0.155, 0.12, 0.022), 'Steel', STEEL, 0.004, 1); m.box((a.x + s * 0.078, a.y - 0.05, 0.05), (0.006, 0.05, 0.02), 'Glow', '#7fd0ff')
        # Gloves, and the joints they lock on to.
        w, e = sk['Hand' + n][:2]; d = (w - sk['Fore' + n][0]).normalized()
        m.part = 'Soft'; m.blob(hand_shapes(w, e - w, s, 1.28), 'Fabric', GLOVE, 0.0078, 2, 2600)
        m.part = 'Fore' + n
        m.lathe([(0.05, -0.05), (0.066, -0.045), (0.066, -0.012), (0.056, -0.008), (0.056, 0.012), (0.05, 0.016)], 'Steel', STEEL, tuple(w - d * 0.012), rot=angles(d), seg=26)
        m.tint = 1; m.lathe([(0.067, 0.0), (0.0745, 0.002), (0.0745, 0.03), (0.067, 0.032)], 'Fabric', '#ffffff', tuple(w - d * 0.1), rot=angles(d), seg=26); m.tint = 0
        # Bands in their colour on the shoulders and thighs, and pads on the knees.
        a, b = sk['Arm' + n][:2]; d = (b - a).normalized(); m.part = 'Arm' + n
        m.tint = 1; m.lathe([(0.082, 0.0), (0.0905, 0.003), (0.088, 0.05), (0.08, 0.053)], 'Fabric', '#ffffff', tuple(a + d * 0.08), rot=angles(d), seg=28)
        a, b = sk['Leg' + n][:2]; d = (b - a).normalized(); m.part = 'Leg' + n; m.lathe([(0.108, 0.0), (0.1195, 0.003), (0.1165, 0.05), (0.1, 0.053)], 'Fabric', '#ffffff', tuple(a + d * 0.12), rot=angles(d), seg=28); m.tint = 0
        m.part = 'Shin' + n; k = sk['Shin' + n][0]; m.ball(k + Vector((0, -0.075, -0.02)), (0.06, 0.036, 0.08), 'Paint', PUTTY, seg=16)
    # The hard neck, and the helmet: a ball of glass gold on the inside, in a white shell.
    m.part = 'Chest'
    m.lathe([(0.115, 0), (0.15, 0.01), (0.152, 0.03), (0.135, 0.045), (0.135, 0.07), (0.12, 0.075)], 'Steel', STEEL, (0, 0.005, 1.49), seg=36)
    m.part = 'Head'
    h = 1.7
    m.blob([((0, 0.02, h), (0.158, 0.165, 0.17)), ((0, 0.02, h - 0.1), (0.13, 0.13, 0.06))], 'Paint', '#dcd7c8', 0.013, 5, 2600)
    m.ball((0, -0.035, h + 0.004), (0.141, 0.15, 0.122), 'Shell', '#4a2f0c', seg=34)
    m.ring((0, -0.068, h + 0.004), 0.134, 0.013, 'Paint', PUTTY, seg=44, sides=8, rot=(90, 0, 0))
    m.tint = 1; m.box((0, 0.05, h + 0.168), (0.05, 0.2, 0.012), 'Paint', '#ffffff', 0.004, 1, rot=(-10, 0, 0)); m.tint = 0
    for s in (-1, 1):
        m.cyl((s * 0.155, 0.01, h - 0.01), 0.05, 0.03, 'Paint', PUTTY, seg=22, rot=(0, 90, 0), bevel=0.006); m.cyl((s * 0.17, 0.01, h - 0.01), 0.026, 0.014, 'Steel', IRON, seg=16, rot=(0, 90, 0))
        m.box((s * 0.13, -0.075, h + 0.115), (0.045, 0.07, 0.04), 'Paint', IRON, 0.008, 2); m.part = 'Light'; m.cyl((s * 0.13, -0.113, h + 0.115), 0.0155, 0.006, 'Glow', '#fff4d8', seg=14, rot=(90, 0, 0)); m.part = 'Head'
    # The works on the chest, with hoses round to the pack on the back.
    m.part = 'Chest'
    m.box((0, -0.155, 1.33), (0.2, 0.08, 0.13), 'Paint', PUTTY, 0.012, 2); m.box((-0.045, -0.198, 1.345), (0.07, 0.006, 0.05), 'Glow', shade(GREEN, 0.7)); m.cyl((0.035, -0.2, 1.355), 0.018, 0.012, 'Steel', STEEL, seg=14, rot=(90, 0, 0)); m.cyl((0.075, -0.2, 1.355), 0.012, 0.014, 'Paint', RED, seg=14, rot=(90, 0, 0)); m.box((0.05, -0.198, 1.305), (0.07, 0.006, 0.012), 'Paint', INK)
    for s in (-1, 1):
        pipe(m, [(s * 0.07, -0.15, 1.27), (s * 0.12, -0.17, 1.2), (s * 0.215, -0.03, 1.2), (s * 0.17, 0.17, 1.24)], 0.014, ORANGE if s > 0 else IRON, 'Rubber')
        m.tube([(s * 0.1, 0.14, 1.52), (s * 0.12, 0.05, 1.565), (s * 0.125, -0.08, 1.52), (s * 0.115, -0.15, 1.42), (s * 0.12, -0.15, 1.25), (s * 0.15, -0.09, 1.16)], 0.017, 'Fabric', IRON, seg=8, flat=0.35, smooth_path=4)
    m.box((0, 0.225, 1.33), (0.36, 0.17, 0.44), 'Panel', '#cdc8ba', 0.03, 3); m.box((0, 0.32, 1.36), (0.24, 0.03, 0.26), 'Paint', PUTTY, 0.012, 2); vents(m, 0, 0.312, 1.16, 0.2, 0.06, 3) if False else None
    m.tint = 1; m.box((0, 0.338, 1.43), (0.2, 0.006, 0.05), 'Paint', '#ffffff'); m.tint = 0
    for s in (-1, 1): m.cyl((s * 0.11, 0.25, 1.09), 0.055, 0.16, 'Paint', '#5b6b70', seg=20, bevel=0.012); m.cyl((s * 0.11, 0.25, 1.57), 0.025, 0.05, 'Steel', STEEL, seg=12)
    m.cyl((0.13, 0.27, 1.68), 0.005, 0.24, 'Steel', IRON, seg=6)
    # Belt.
    m.part = 'Hips'
    m.lathe([(0.176, 0), (0.183, 0.004), (0.183, 0.05), (0.176, 0.054)], 'Fabric', IRON, (0, 0.012, 1.03), seg=40, size=(1, 0.8, 1)); m.box((0, -0.14, 1.057), (0.08, 0.02, 0.06), 'Steel', STEEL, 0.006, 2)
    for a, w in ((-55, 0.09), (-110, 0.08), (60, 0.09), (115, 0.08)): q = math.radians(a - 90); m.box((math.cos(q) * 0.2, 0.012 + math.sin(q) * 0.165, 1.02), (w, 0.055, 0.11), 'Fabric', '#8a8573', 0.012, 2, rot=(0, 0, a))
    return m, sk


def Operator():
    sk = bones(1.78, 0.185, 0.1)
    m = Model('Operator')
    F, HAIR = '#b87f5c', '#4a3a30'
    z = lambda v: v * 1.78 / 1.8
    m.part = 'Soft'
    m.tint = 0.8  # overalls in their colour
    body = [((0, 0.012, z(1.37)), (0.18, 0.12, 0.165)), ((0, 0, z(1.43)), (0.17, 0.11, 0.09)), ((0, -0.012, z(1.17)), (0.15, 0.12, 0.15)), ((0, 0.02, z(1.02)), (0.165, 0.128, 0.11)), ((0, 0.02, z(1.47)), (0, 0.01, z(1.54)), 0.075, 0.07)]
    for n in 'LR':
        s = 1 if n == 'L' else -1
        body += [limb(sk, 'Arm' + n, 0.07, 0.058), (sk['Arm' + n][0] + Vector((-s * 0.02, 0, 0)), 0.077), limb(sk, 'Fore' + n, 0.056, 0.05, b=0.35), limb(sk, 'Leg' + n, 0.103, 0.073), ((s * 0.095, 0.045, z(0.94)), (0.094, 0.092, 0.1)), limb(sk, 'Shin' + n, 0.071, 0.058, b=0.92)]
    m.blob(body, 'Fabric', '#d8d3c6', 0.015, 4, 9000)
    m.tint = 0
    for n in 'LR':
        s = 1 if n == 'L' else -1
        a = sk['Foot' + n][0]
        m.blob([(a + Vector((0, 0.005, 0.06)), a, 0.058, 0.053), (a + Vector((0, 0.02, -0.035)), a + Vector((s * 0.004, -0.12, -0.04)), 0.049, 0.047), (a + Vector((s * 0.004, -0.135, -0.045)), (0.051, 0.064, 0.04))], 'Leather', '#2a1d14', 0.012, 3, 1300)
        m.part = 'Foot' + n; m.slab([(-0.05, 0.07), (-0.05, -0.02), (-0.058, -0.13), (-0.034, -0.2), (0.034, -0.2), (0.058, -0.13), (0.05, -0.02), (0.05, 0.07)], 0.022, 'Rubber', '#0c0c0d', move(a.x + s * 0.004, a.y, 0.0), 0.004)
        w, e = sk['Hand' + n][:2]; f = sk['Fore' + n][0]; d = (w - f).normalized()
        m.part = 'Soft'; m.blob(hand_shapes(w, e - w, s, 1.08) + [(f.lerp(w, 0.3), w, 0.046, 0.031)], 'Skin', F, 0.0075, 2, 3000)
        m.part = 'Fore' + n; m.lathe([(0.052, 0.0), (0.0605, 0.004), (0.0605, 0.04), (0.052, 0.044)], 'Fabric', '#d8d3c6', tuple(f.lerp(w, 0.28)), rot=angles(d), seg=24, alpha=0.8)  # sleeves rolled up
        if s > 0: m.ring(tuple(w - d * 0.02), 0.033, 0.006, 'Leather', '#2a1d14', rot=angles(d), seg=22, sides=6); m.cyl(tuple(w - d * 0.02 + Vector((0.034, 0.006, 0))), 0.018, 0.012, 'Steel', STEEL, rot=(0, 90, 0), seg=18)
        k = sk['Shin' + n][0]; m.part = 'Leg' + n; m.box((k.x + s * 0.08, k.y + 0.004, k.z + 0.2), (0.02, 0.11, 0.13), 'Fabric', '#bdb8aa', 0.008, 2, alpha=0.7)
    m.part = 'Chest'
    m.tube([(0, -0.128, z(1.46)), (0, -0.142, z(1.36)), (0, -0.138, z(1.2)), (0, -0.132, z(1.1))], 0.006, 'Steel', STEEL, seg=6, smooth_path=4)
    m.box((0.09, -0.122, z(1.38)), (0.075, 0.02, 0.05), 'Paint', TEAL, 0.004, 1, rot=(0, 0, 14)); m.text('KESTREL', (0.092, -0.134, z(1.38)), 0.017, 'Paint', BONE, 0.0008, rot=(90, 0, 14)); m.box((-0.09, -0.125, z(1.38)), (0.08, 0.02, 0.09), 'Fabric', '#bdb8aa', 0.006, 2, rot=(0, 0, -14), alpha=0.7)
    for k in range(2): m.cyl((-0.105 + k * 0.022, -0.137, z(1.425)), 0.005, 0.06, 'Paint', (RED, INK)[k], seg=8)
    m.lathe([(0.082, 0), (0.1, 0.004), (0.094, 0.04), (0.078, 0.046)], 'Fabric', '#d8d3c6', (0, 0.012, z(1.475)), seg=30, size=(1, 0.95, 1), rot=(8, 0, 0), alpha=0.8)
    m.part = 'Hips'
    m.lathe([(0.17, 0), (0.175, 0.004), (0.175, 0.04), (0.17, 0.044)], 'Leather', '#2a1d14', (0, 0.012, z(1.04)), seg=36, size=(1, 0.8, 1)); m.box((0, -0.132, z(1.04) + 0.022), (0.06, 0.018, 0.045), 'Steel', STEEL, 0.005, 2)
    # Head: tired, unshaven, a headset over a worn cap.
    m.part = 'Head'
    h = z(1.7)
    m.blob([((0, 0.01, h), (0.085, 0.1, 0.118)), ((0, -0.03, h - 0.07), (0.066, 0.066, 0.05)), ((0, 0.015, h - 0.09), (0, 0.02, h - 0.17), 0.063, 0.07), ((0, -0.096, h - 0.002), (0, -0.117, h - 0.032), 0.0125, 0.0185), ((-0.013, -0.104, h - 0.036), 0.0115), ((0.013, -0.104, h - 0.036), 0.0115), ((0, -0.082, h - 0.088), (0.032, 0.024, 0.016)), ((-0.039, -0.077, h + 0.031), (0.033, 0.023, 0.013)), ((0.039, -0.077, h + 0.031), (0.033, 0.023, 0.013)), ((-0.048, -0.07, h - 0.028), (0.025, 0.025, 0.021)), ((0.048, -0.07, h - 0.028), (0.025, 0.025, 0.021))], 'Skin', F, 0.0092, 3, 5500)
    m.blob([((0, -0.05, h - 0.085), (0.062, 0.052, 0.032)), ((-0.062, -0.012, h - 0.05), (0.02, 0.03, 0.03)), ((0.062, -0.012, h - 0.05), (0.02, 0.03, 0.03))], 'Fabric', shade(HAIR, 0.95), 0.0095, 3, 900)  # a beard
    for s in (-1, 1):
        m.ball((s * 0.035, -0.082, h + 0.007), (0.016, 0.012, 0.0105), 'Shell', '#efece4', seg=14); m.ball((s * 0.034, -0.0925, h + 0.007), (0.0066, 0.004, 0.0066), 'Shell', '#20140c', seg=10)
        m.tube([(s * 0.013, -0.103, h + 0.026), (s * 0.039, -0.103, h + 0.034), (s * 0.062, -0.083, h + 0.026)], [0.005, 0.0075, 0.004], 'Fabric', HAIR, seg=7, smooth_path=3)
        m.tube([(s * 0.0, -0.119, h - 0.055), (s * 0.024, -0.113, h - 0.058), (s * 0.044, -0.094, h - 0.075)], [0.009, 0.0105, 0.004], 'Fabric', HAIR, seg=8, smooth_path=4)
        m.cyl((s * 0.098, 0.012, h + 0.0), 0.044, 0.034, 'Rubber', INK, seg=24, rot=(0, 90, 0), bevel=0.009); m.cyl((s * 0.118, 0.012, h + 0.0), 0.03, 0.01, 'Paint', ORANGE, seg=20, rot=(0, 90, 0))
    m.blob([((0, 0.055, h - 0.005), (0.088, 0.06, 0.085)), ((0, 0.072, h - 0.07), (0.066, 0.036, 0.045))], 'Fabric', HAIR, 0.012, 2, 700)
    m.tube([(-0.018, -0.104, h - 0.079), (0, -0.108, h - 0.077), (0.018, -0.104, h - 0.079)], 0.004, 'Skin', '#7a4236', seg=6)
    m.lathe([(0.096, 0), (0.1, 0.05), (0.086, 0.088), (0.05, 0.11), (0, 0.117)], 'Fabric', '#2f3a34', (0, 0.012, h + 0.035), seg=36, size=(1, 1.1, 1), rot=(4, 0, 0))
    m.slab([(math.sin(a) * 0.092, -math.cos(a) * 0.105 - 0.075 * math.cos(a)) for a in (i * 0.13 for i in range(-10, 11))] + [(math.sin(a) * 0.088, -math.cos(a) * 0.096) for a in (i * 0.13 for i in range(10, -11, -1))], 0.007, 'Fabric', '#27302b', at((0, 0.006, h + 0.043), (10, 0, 0)), 0.002)
    m.box((0, -0.098, h + 0.085), (0.075, 0.008, 0.036), 'Paint', ORANGE, 0.003, 1, rot=(-18, 0, 0))
    m.tube([(-0.1, 0.012, h + 0.03), (-0.095, 0.014, h + 0.1), (-0.05, 0.016, h + 0.165), (0.05, 0.016, h + 0.165), (0.095, 0.014, h + 0.1), (0.1, 0.012, h + 0.03)], 0.0085, 'Steel', IRON, seg=8, smooth_path=5)
    m.tube([(0.112, 0.0, h - 0.02), (0.105, -0.06, h - 0.06), (0.06, -0.125, h - 0.082)], 0.004, 'Steel', IRON, seg=6, smooth_path=5); m.ball((0.052, -0.13, h - 0.083), (0.014, 0.011, 0.011), 'Rubber', INK, seg=10)
    return m, sk


# ---------------------------------------------------------------- hands, seen from behind the visor

def cuff(m, w, e, s):
    """The sleeve of the suit from the wrist w to the elbow e, with its lock ring and a band in the player's colour."""
    d = (e - w).normalized()
    m.blob([(w + d * 0.07, e, 0.054, 0.068)] + [(w + d * (0.1 + k * 0.05), w + d * (0.108 + k * 0.05), 0.0585 + k * 0.002, 0.0585 + k * 0.002) for k in range(5)], 'Fabric', SUIT, 0.0095, 3, 1800)
    m.lathe([(0.036, 0.0), (0.05, 0.004), (0.05, 0.03), (0.058, 0.034), (0.058, 0.06), (0.05, 0.064)], 'Steel', STEEL, tuple(w + d * 0.02), rot=angles(d), seg=32)
    m.lathe([(0.058, 0.0), (0.063, 0.003), (0.0645, 0.034), (0.06, 0.037)], 'Fabric', '#ffffff', tuple(w + d * 0.15), rot=angles(d), seg=32, alpha=1)


def HandLeft():
    """Open, with a wrist set that shows how the suit is doing."""
    m = Model('HandLeft')
    w, e = Vector((0, 0.1, 0)), Vector((0.1, 0.46, -0.16))
    m.blob(hand_shapes(w, Vector((-0.12, -1, 0.12)), 1, 1.2, 0.5), 'Fabric', GLOVE, 0.005, 2, 4500); cuff(m, w, e, 1)
    d = (e - w).normalized()
    old = m.place; m.place = at(tuple(w + d * 0.125 + Vector((0.004, 0.0, 0.062))), (18, 0, 14))
    m.box((0, 0, 0.004), (0.085, 0.066, 0.022), 'Paint', PUTTY, 0.005, 2); m.part = 'Set'; m.box((-0.008, 0.004, 0.0165), (0.052, 0.04, 0.003), 'Glow', '#ffffff', alpha=1); m.part = 'Body'; [m.cyl((0.032, -0.018 + k * 0.018, 0.017), 0.0055, 0.006, 'Paint', (RED, YELLOW, BONE)[k], seg=12) for k in range(3)]
    m.place = old
    return m


def HandRight():
    """Closed round a pry bar, which runs from below the fist to in front of it."""
    m = Model('HandRight')
    k, s, r = 1.22, -1, 0.017
    w = Vector((s * 0.02, 0.115, -0.025))
    sh = [(w, Vector((s * 0.034, 0.05, -0.012)), 0.031 * k, 0.032 * k), (Vector((s * 0.034, 0.05, 0.0)), Vector((s * 0.034, -0.03, 0.0)), 0.02 * k, 0.018 * k), (Vector((s * 0.03, 0.045, -0.022)), Vector((s * 0.03, -0.025, -0.02)), 0.018 * k, 0.016 * k)]
    for i in range(4):
        y = 0.048 - i * 0.0255
        pts = [Vector((math.cos(a) * (r + 0.013) * s, y, math.sin(a) * (r + 0.013))) for a in (0.2, -0.9, -2.0, -3.1, -4.0)]
        sh += [(p, q, 0.0112 * k, 0.0105 * k) for p, q in zip(pts, pts[1:])]
    sh += [(Vector((s * 0.03, 0.055, 0.012)), Vector((s * 0.014, 0.02, 0.034)), 0.016 * k, 0.0125 * k), (Vector((s * 0.014, 0.02, 0.034)), Vector((0, -0.026, 0.035)), 0.0125 * k, 0.0095 * k)]
    m.blob(sh, 'Fabric', GLOVE, 0.0046, 3, 4800); cuff(m, w, Vector((s * 0.06, 0.46, -0.17)), s)
    m.part = 'Bar'
    m.tube([(0, 0.2, 0.004), (0, 0.0, 0), (0, -0.4, 0), (0, -0.47, 0.012), (0, -0.52, 0.05), (0, -0.535, 0.1)], 0.0135, 'Steel', '#7f8386', seg=8, smooth_path=4); m.box((0, -0.538, 0.118), (0.036, 0.012, 0.05), 'Steel', '#a9adb0', 0.003, 1, rot=(-10, 0, 0)); m.box((0, 0.215, 0.004), (0.036, 0.05, 0.012), 'Steel', '#a9adb0', 0.003, 1)
    m.cyl((0, -0.16, 0), 0.0155, 0.1, 'Paint', RED, seg=8, rot=(90, 0, 0))
    m.part = 'Body'
    return m


HANDS = [HandLeft, HandRight]
