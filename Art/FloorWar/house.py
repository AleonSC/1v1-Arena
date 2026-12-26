"""Who else lives there: python3 house.py Mom|HandOpen|HandShut|Dog|DogSleeps|Vacuum draws one of them. True size."""
from base import *

SKIN, PINK, FLUFF, HAIR = '#e2ab88', '#e58fae', '#f7eef0', '#6b3f26'


def tone(m, part, mat, f):
    """Paints a part by place: f((x, y, z), colour) gives the new colour."""
    b = m.bins[(part, mat)]; i = 0
    for face in b['f']:
        for v in face: b['c'][i] = (*f(b['v'][v], b['c'][i][:3]), b['c'][i][3]); i += 1


# ---------------------------------------------------------------- Mom, who only wants to know why there's a light on

def Mom():
    m = Model('Mom'); robe = PINK
    folds = lambda a, t: 1 + (0.055 * math.sin(a * 9) + 0.02 * math.sin(a * 5 + 1)) * max(0, 1 - t * 1.9)
    m.lathe([(0.285, 0.13), (0.290, 0.16), (0.262, 0.42), (0.225, 0.70), (0.180, 0.94), (0.170, 1.00), (0.186, 1.10), (0.200, 1.22), (0.186, 1.32), (0.125, 1.40), (0.070, 1.44)], 'Cloth', robe, seg=72, size=(1, 0.80, 1), wave=folds, smooth=80)
    m.lathe([(0.300, 0.115), (0.305, 0.135), (0.296, 0.165), (0.280, 0.170)], 'Cloth', FLUFF, seg=72, size=(1, 0.80, 1), wave=folds, smooth=80)
    m.lathe([(0.176, 0.965), (0.186, 0.975), (0.186, 1.015), (0.176, 1.025)], 'Cloth', shade(robe, 0.78), seg=40, size=(1, 0.82, 1), smooth=60)
    for e in (-1, 1): m.tube([(0.03, -0.148, 0.99), (0.03 + e * 0.035, -0.172, 0.90), (0.03 + e * 0.045, -0.176, 0.76)], 0.013, 'Cloth', shade(robe, 0.78), 8, flat=0.5, smooth_path=3); m.tube([(0.03, -0.152, 0.995), (0.03 + e * 0.05, -0.17, 1.02), (0.03 + e * 0.055, -0.165, 0.985), (0.03, -0.152, 0.985)], 0.010, 'Cloth', shade(robe, 0.78), 8, smooth_path=3)
    m.ball((0.03, -0.158, 0.992), 0.018, 'Cloth', shade(robe, 0.74), 12)
    for e in (-1, 1): m.tube([(e * 0.085, 0.045, 1.455), (e * 0.088, -0.045, 1.425), (e * 0.055, -0.128, 1.34), (e * 0.012, -0.166, 1.18), (0.0 + e * 0.004, -0.157, 1.02)], [0.030, 0.032, 0.032, 0.030, 0.022], 'Cloth', FLUFF, 10, smooth_path=4)
    m.box((-0.13, -0.148, 0.80), (0.10, 0.02, 0.12), 'Cloth', shade(robe, 0.9), 0.008, rot=(4, 0, -28))
    # Her head, with curlers.
    m.part = 'Head'; c = Vector((0, -0.015, 1.575))
    m.blob([((0, 0, 1.43), (0, -0.01, 1.52), 0.050, 0.050), (c, (0.080, 0.092, 0.105)), ((0, -0.055, 1.525), (0.055, 0.050, 0.052)), ((0, -0.098, 1.578), (0, -0.118, 1.555), 0.012, 0.018), ((0, -0.072, 1.497), (0.026, 0.028, 0.022)), ((-0.038, -0.066, 1.555), 0.030), ((0.038, -0.066, 1.555), 0.030)] + [((e * 0.082, 0.0, 1.565), (0.014, 0.022, 0.030)) for e in (-1, 1)], 'Skin', SKIN, 0.0065, 6, 3000)
    for e in (-1, 1):
        m.ball((e * 0.032, -0.0885, 1.588), (0.0165, 0.010, 0.0115), 'Gloss', '#f6f1ea', 16); m.ball((e * 0.031, -0.0975, 1.586), (0.0068, 0.004, 0.0068), 'Gloss', '#2a1a12', 12)
        m.ball((e * 0.032, -0.0895, 1.5935), (0.0185, 0.0115, 0.0085), 'Skin', shade(SKIN, 0.86), 14, rot=(0, e * 10, 0)); m.tube([(e * 0.012, -0.103, 1.607), (e * 0.034, -0.101, 1.614), (e * 0.055, -0.086, 1.611)], [0.0045, 0.0048, 0.003], 'Hair', shade(HAIR, 0.7), 8, smooth_path=3)
    m.tube([(-0.024, -0.100, 1.514), (-0.010, -0.1045, 1.5195), (0.010, -0.1045, 1.5195), (0.024, -0.100, 1.514)], [0.003, 0.0055, 0.0055, 0.003], 'Skin', '#b4504e', 8, smooth_path=3)
    m.blob([(c + Vector((0, 0.022, 0.030)), (0.094, 0.092, 0.092)), (c + Vector((0, 0.045, -0.03)), (0.080, 0.068, 0.075))], 'Hair', HAIR, 0.008, 5, 1600)
    k = 0
    for ring, n, up, r in ((0, 1, 0.128, 0.0), (1, 6, 0.105, 0.062), (2, 9, 0.052, 0.098)):
        for i in range(n):
            a = 2 * math.pi * (i + 0.5 * (ring % 2)) / n + 0.35
            if ring == 2 and math.sin(a) < -0.75: continue
            p = c + Vector((math.cos(a) * r, 0.018 + math.sin(a) * r * 1.02, up)); q = (0, 90, math.degrees(a) + 90)
            m.cyl(tuple(p), 0.0195, 0.052, 'Plastic', ['#7fd0c4', '#f3a6c8', '#f4d35e'][k % 3], seg=14, rot=q, bevel=0.003); m.cyl(tuple(p), 0.0215, 0.032, 'Hair', shade(HAIR, 1.15), seg=14, rot=q, bevel=0.004); k += 1
    # Her right arm with the flashlight, and the left one on her hip.
    def arm(part, a, e, h, d):
        m.part = part; a, e, h = Vector(a), Vector(e), Vector(h)
        m.tube([a, a + (e - a) * 0.5, e, e + (h - e) * 0.75], [0.072, 0.068, 0.066, 0.074], 'Cloth', robe, 16, smooth_path=3); m.tube([e + (h - e) * 0.70, e + (h - e) * 0.80], 0.079, 'Cloth', FLUFF, 16)
        s = [(e + (h - e) * 0.7, h, 0.030, 0.026), (h + (h - e).normalized() * 0.035, (0.036, 0.040, 0.030))]
        for i in range(4): s += [(h + (h - e).normalized() * 0.05 + d * (i - 1.5) * 0.018, h + (h - e).normalized() * 0.075 + d * (i - 1.5) * 0.017 + Vector((0, 0, -0.03)), 0.0105, 0.009)]
        m.blob(s, 'Skin', SKIN, 0.005, 4, 1100)
    arm('ArmR', (-0.165, 0, 1.33), (-0.27, -0.10, 1.13), (-0.215, -0.33, 1.13), Vector((1, 0, 0)))
    m.lathe([(0.0, 0.0), (0.021, 0.0), (0.021, 0.15), (0.034, 0.185), (0.036, 0.215), (0.031, 0.215)], 'Gloss', '#e8c22d', (-0.215, -0.28, 1.115), 22, (90, 0, 0)); m.cyl((-0.215, -0.49, 1.115), 0.030, 0.006, 'Glow', '#fff2cf', seg=22, rot=(90, 0, 0), part='Lens')
    arm('ArmL', (0.165, 0, 1.33), (0.345, 0.03, 1.12), (0.215, -0.07, 0.99), Vector((0, 1, 0)))
    # Bunny slippers.
    for part, e in (('FootR', -1), ('FootL', 1)):
        m.part = part; x = e * 0.095
        m.tube([(x, 0.02, 0.34), (x, 0.03, 0.08)], [0.050, 0.036], 'Skin', SKIN, 14); m.blob([((x, 0.05, 0.035), (x, -0.13, 0.045), 0.046, 0.060), ((x, -0.10, 0.07), (0.058, 0.070, 0.048))], 'Cloth', FLUFF, 0.008, 6, 1200)
        for k in (-1, 1): m.tube([(x + k * 0.026, -0.08, 0.105), (x + k * 0.034, -0.05, 0.155), (x + k * 0.050, 0.005, 0.165)], [0.012, 0.018, 0.009], 'Cloth', FLUFF, 10, smooth_path=3); m.ball((x + k * 0.024, -0.158, 0.075), 0.0075, 'Gloss', '#1b1b1e', 10)
        m.ball((x, -0.188, 0.058), (0.012, 0.008, 0.009), 'Plastic', '#e4528f', 10)
    m.part = 'Body'; return m


def Hand(shut):
    """It comes from above and picks up whatever is at (0, 0, 0): the palm looks down, the arm goes up and back."""
    m = Model('Hand'); s = []; wrist, palm = Vector((0.0, 0.060, 0.215)), Vector((0.0, 0.020, 0.140)); r = 0.022 if shut else 0.062
    s += [(wrist, palm + Vector((0, 0.01, 0.02)), 0.031, 0.036), (palm + Vector((0, -0.005, 0.010)), (0.050, 0.040, 0.034))]
    nails = []
    for i in range(4):
        x = (i - 1.5) * 0.0235; k = Vector((x, -0.018 + 0.004 * abs(i - 1.3), 0.140)); l = [0.92, 1.0, 0.96, 0.80][i]
        a = k + Vector((x * 0.12, -0.034 - r * 0.25, -0.030)) * l; b = a + Vector((-x * 0.15, 0.002 + (0.012 if shut else -0.004), -0.036)) * l; c = b + Vector((-x * 0.2, 0.014 if shut else 0.004, -0.024)) * l
        s += [(palm + Vector((x * 0.9, 0, 0.005)), k, 0.017, 0.0145), (k, a, 0.0135, 0.0122), (a, b, 0.0122, 0.0110), (b, c, 0.0110, 0.0092)]; nails.append((c, b, -1))
    k = palm + Vector((-0.034, 0.012, -0.002)); a = k + Vector((-0.012, 0.026 + r * 0.2, -0.034)); b = a + Vector((0.012, 0.0 - (0.010 if shut else -0.002), -0.038)); c = b + Vector((0.010, -0.014 if shut else -0.002, -0.022))
    s += [(palm, k, 0.026, 0.020), (k, a, 0.0185, 0.0150), (a, b, 0.0145, 0.0125), (b, c, 0.0125, 0.0100)]; nails.append((c, b, 1))
    m.blob(s, 'Skin', SKIN, 0.0036, 5, 3600)
    for c, b, e in nails:
        d = (c - b).normalized(); out = Vector((0, e, 0)); out = (out - d * out.dot(d)).normalized(); q = Matrix((d.cross(out), out, d)).transposed().to_euler()
        m.ball(tuple(c + out * 0.0072 + d * 0.003), (0.0070, 0.0036, 0.0098), 'Gloss', '#c8203c', 12, rot=tuple(math.degrees(v) for v in q))
    m.ring(tuple(palm + Vector((0.0118, -0.030, -0.008))), 0.0138, 0.0022, 'Mirror', '#e8c25a', 24, 8, rot=(48, 0, 0))
    up = (Vector((0.02, 0.24, 0.62)) - wrist).normalized(); sl = wrist + up * 0.030
    m.tube([sl, sl + up * 0.05, sl + up * 0.20, sl + up * 0.42], [0.062, 0.064, 0.072, 0.082], 'Cloth', PINK, 22); m.tube([sl - up * 0.008, sl + up * 0.004, sl + up * 0.024, sl + up * 0.034], [0.060, 0.071, 0.071, 0.060], 'Cloth', FLUFF, 22, smooth_path=2)
    return m


def HandOpen(): return Hand(False)
def HandShut(): return Hand(True)


# ---------------------------------------------------------------- the dog

COAT, PATCH, DARK = '#f3ece0', '#a9622e', '#33241c'


def coat(p, c):
    """White, with brown over the back and the head."""
    x, y, z = p; n = 0.018 * math.sin(x * 60 + 1) + 0.016 * math.sin(y * 47) + 0.010 * math.sin(z * 70 + 2)
    if z + n > 0.262 and -0.09 + n < y < 0.150 + n: return rgb(DARK) if z + n > 0.290 else rgb(PATCH)
    return c


def dog_head(m, place, asleep=False):
    m.place = place
    m.blob([((0, 0, 0.0), (0, -0.045, 0.045), 0.050, 0.052), ((0, -0.050, 0.052), (0.058, 0.060, 0.052)), ((0, -0.075, 0.035), (0, -0.140, 0.020), 0.042, 0.029), ((0, -0.085, 0.016), (0, -0.130, 0.004), 0.030, 0.021), ((-0.032, -0.080, 0.028), 0.026), ((0.032, -0.080, 0.028), 0.026)], 'Hair', COAT, 0.0055, 5, 2200)
    inv = place.inverted()
    def face(p, c):
        q = inv @ Vector(p); return rgb(PATCH) if (q.z > 0.052 or abs(q.x) > 0.036 and q.y > -0.085) and abs(q.x) > 0.010 + max(0, -q.y - 0.05) * 0.25 and q.y > -0.115 else c
    tone(m, m.part, 'Hair', face)
    m.ball((0, -0.170, 0.030), (0.0155, 0.012, 0.0115), 'Gloss', '#17130f', 14)
    for e in (-1, 1):
        if asleep: m.tube([(e * 0.020, -0.1055, 0.0655), (e * 0.030, -0.1055, 0.0620), (e * 0.039, -0.0985, 0.0650)], 0.0020, 'Paint', DARK, 6, smooth_path=3)
        else: m.ball((e * 0.030, -0.0985, 0.0665), (0.0095, 0.0075, 0.0100), 'Gloss', '#21140c', 14); m.ball((e * 0.0275, -0.1055, 0.0705), 0.0024, 'Paint', '#ffffff', 8)
        m.blob([((e * 0.040, -0.030, 0.085), (0.020, 0.020, 0.012)), ((e * 0.050, -0.034, 0.082), (e * 0.072, -0.044, 0.035), 0.014, 0.020), ((e * 0.072, -0.044, 0.035), (e * 0.074, -0.052, 0.000), 0.020, 0.013)], 'Hair', shade(PATCH, 0.72), 0.005, 4, 500, m=None)
    m.tube([(-0.022, -0.128, 0.002), (0, -0.150, 0.004), (0.022, -0.128, 0.002)], 0.0022, 'Paint', DARK, 6, smooth_path=3); m.place = Matrix.Identity(4)


def Dog():
    """Standing. Joints: see DogView.cs."""
    m = Model('Dog')
    m.blob([((0, -0.095, 0.232), (0.074, 0.090, 0.086)), ((0, -0.08, 0.240), (0, 0.10, 0.250), 0.070, 0.062), ((0, 0.115, 0.246), (0.066, 0.072, 0.072)), ((0, -0.115, 0.262), (0, -0.170, 0.325), 0.060, 0.049)], 'Hair', COAT, 0.006, 6, 3000); tone(m, 'Body', 'Hair', coat)
    m.ring((0, -0.153, 0.306), 0.0535, 0.0075, 'Plastic', '#c8203c', 28, 8, rot=(48, 0, 0)); m.cyl((0, -0.205, 0.262), 0.012, 0.0025, 'Mirror', '#e8c25a', seg=16, rot=(70, 0, 0))
    m.part = 'Head'; dog_head(m, move(0, -0.170, 0.330))
    for part, x, y in (('FrontR', -0.046, -0.115), ('FrontL', 0.046, -0.115)):
        m.part = part; m.blob([((x, y, 0.200), (x, y + 0.012, 0.105), 0.037, 0.025), ((x, y + 0.012, 0.105), (x, y, 0.028), 0.0235, 0.0215), ((x, y - 0.012, 0.018), (0.026, 0.036, 0.019))], 'Hair', COAT, 0.005, 4, 700)
    for part, x, y in (('BackR', -0.046, 0.125), ('BackL', 0.046, 0.125)):
        m.part = part; m.blob([((x, y, 0.215), (0.038, 0.056, 0.060)), ((x, y - 0.010, 0.190), (x, y - 0.020, 0.135), 0.044, 0.028), ((x, y - 0.020, 0.130), (x, y + 0.040, 0.085), 0.026, 0.019), ((x, y + 0.040, 0.085), (x, y + 0.022, 0.024), 0.0185, 0.019), ((x, y + 0.008, 0.018), (0.025, 0.035, 0.018))], 'Hair', COAT, 0.005, 4, 900); tone(m, part, 'Hair', coat)
    m.part = 'Tail'; m.tube([(0, 0.165, 0.275), (0, 0.205, 0.300), (0, 0.235, 0.350), (0, 0.232, 0.405)], [0.020, 0.018, 0.015, 0.007], 'Hair', shade(PATCH, 0.9), 10, smooth_path=4); m.ball((0, 0.231, 0.402), (0.010, 0.010, 0.015), 'Hair', COAT, 10)
    m.part = 'Body'; return m


def DogSleeps():
    """Curled up in the basket."""
    m = Model('DogSleeps'); s = []; pts = [Vector((math.cos(a) * 0.092, math.sin(a) * 0.092, 0.105)) for a in (math.radians(d) for d in range(-60, 171, 33))]; rad = [0.050, 0.066, 0.074, 0.076, 0.075, 0.072, 0.066, 0.058]
    for a, b, ra, rb in zip(pts, pts[1:], rad, rad[1:]): s.append((a, b, ra, rb))
    s += [((0.075, -0.03, 0.075), (0.065, 0.060, 0.050)), ((-0.02, -0.075, 0.070), (0.05, -0.105, 0.062), 0.024, 0.020), ((0.02, -0.045, 0.068), (0.09, -0.085, 0.060), 0.024, 0.020)]
    m.blob(s, 'Hair', COAT, 0.0065, 6, 3200); n = lambda p: 0.018 * math.sin(p[0] * 50) + 0.015 * math.sin(p[1] * 43 + 1)
    tone(m, 'Body', 'Hair', lambda p, c: (rgb(DARK) if p[2] + n(p) > 0.155 else rgb(PATCH)) if p[2] + n(p) > 0.128 and p[1] > -0.03 else c)
    m.tube([(0.055, -0.065, 0.085), (0.0, -0.135, 0.075), (-0.075, -0.135, 0.075), (-0.115, -0.09, 0.08)], [0.018, 0.017, 0.014, 0.007], 'Hair', shade(PATCH, 0.9), 10, smooth_path=4)
    m.part = 'Head'; dog_head(m, at((-0.105, 0.005, 0.115), (18, 0, 48)), True); m.part = 'Body'; return m


# ---------------------------------------------------------------- the vacuum cleaner

def Vacuum():
    """Its mouth is at (0, 0), and it drives towards the front."""
    m = Model('Vacuum'); teal, dark, yellow = '#17897f', '#24262c', '#f2b632'
    out = [(-0.150, 0.095), (-0.150, -0.055), (-0.128, -0.092), (-0.060, -0.108), (0.060, -0.108), (0.128, -0.092), (0.150, -0.055), (0.150, 0.095), (0.100, 0.118), (-0.100, 0.118)]
    m.slab(out, 0.058, 'Gloss', teal, move(z=0.016), 0.014); m.slab([(x * 1.02, y * 1.03) for x, y in out], 0.018, 'Rubber', dark, move(z=0.008), 0.004)
    m.slab([(x * 0.72, y * 0.62 + 0.012) for x, y in out], 0.040, 'Gloss', teal, move(z=0.064), 0.016)
    # A mouth with teeth.
    m.box((0, -0.1055, 0.0245), (0.205, 0.012, 0.027), 'Rubber', '#0b0b0d', 0.004)
    for i in range(9): x = (i - 4) * 0.0225; m.slab([(x - 0.0095, 0.0), (x + 0.0095, 0.0), (x, 0.0165)], 0.004, 'Gloss', '#f6f2e6', at((0, -0.1110, 0.0375), (-90, 0, 0)), 0.0008)
    # Headlights, and it isn't happy.
    for e in (-1, 1):
        m.lathe([(0.0, 0.0), (0.026, 0.0), (0.0275, 0.018), (0.0235, 0.026)], 'Gloss', dark, (e * 0.056, -0.066, 0.096), 24, (90, 0, 0)); m.ball((e * 0.056, -0.0885, 0.096), (0.0225, 0.0075, 0.0225), 'Glow', '#fff0b8', 18, part='Eyes'); m.ball((e * 0.050, -0.0958, 0.092), (0.0062, 0.0028, 0.0085), 'Paint', '#17130f', 12)
        m.box((e * 0.056, -0.088, 0.1175), (0.058, 0.026, 0.012), 'Gloss', teal, 0.004, rot=(0, e * -20, 0))
    m.box((0, -0.010, 0.1085), (0.090, 0.060, 0.012), 'Gloss', yellow, 0.004)
    for e in (-1, 1): m.cyl((e * 0.140, 0.085, 0.030), 0.030, 0.022, 'Rubber', dark, seg=24, rot=(0, 90, 0), bevel=0.004)
    # Its neck, the motor and the bag, leaning back.
    m.part = 'Neck'; m.place = at((0, 0.065, 0.075), (-28, 0, 0))
    for e in (-1, 1): m.box((e * 0.060, 0, 0.060), (0.016, 0.040, 0.15), 'Gloss', dark, 0.005)
    m.cyl((0, 0, 0.155), 0.074, 0.115, 'Gloss', teal, seg=32, bevel=0.012); m.cyl((0, 0, 0.215), 0.078, 0.014, 'Gloss', yellow, seg=32, bevel=0.003); m.cyl((0, 0, 0.100), 0.078, 0.014, 'Gloss', dark, seg=32, bevel=0.003)
    for i in range(7): m.box((0, -0.0745, 0.125 + i * 0.0105), (0.060, 0.006, 0.0045), 'Rubber', dark)
    m.box((0, 0.045, 0.60), (0.046, 0.026, 0.76), 'Gloss', dark, 0.008); m.tube([(0, 0.045, 0.96), (0, 0.045, 1.06), (0, 0.000, 1.125), (0, -0.055, 1.130), (0, -0.085, 1.075), (0, -0.060, 1.015), (0, 0.030, 0.985)], 0.0135, 'Rubber', dark, 12, smooth_path=4)
    m.box((0, 0.018, 0.93), (0.040, 0.030, 0.052), 'Gloss', yellow, 0.006)
    m.part = 'Bag'; m.lathe([(0.030, 0.225), (0.062, 0.245), (0.086, 0.32), (0.092, 0.46), (0.082, 0.64), (0.050, 0.78), (0.022, 0.815)], 'Cloth', '#3a4a78', (0, -0.030, 0), 40, size=(1, 0.86, 1), wave=lambda a, t: 1 + 0.018 * math.sin(a * 6 + t * 7), smooth=80); m.text('GULP', (0, -0.1135, 0.50), 0.058, 'Paint', '#f2eee4', 0.0012, (90, 0, 0), fine=2)
    m.cyl((0, -0.030, 0.822), 0.018, 0.022, 'Gloss', yellow, seg=18, bevel=0.003); m.place = Matrix.Identity(4); m.part = 'Body'; return m


ALL = {f.__name__: f for f in (Mom, HandOpen, HandShut, Dog, DogSleeps, Vacuum)}

if __name__ == '__main__':
    for n in sys.argv[1:]:
        kit.clear(); m = ALL[n](); _, made = m.objects(); bpy.context.view_layer.update(); print(n, m.faces())
        kit.picture(os.path.join(WORK, n + '.png'), made, (700, 800), (-0.55, -1, 0.55) if n != 'Mom' else (-0.4, -1, 0.12), 14, lens=50)
