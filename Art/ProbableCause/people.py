"""The driver, the officer and the dog. CausePose.cs puts the parts in place.

Nobody has arms: a body, a big head, legs, and two white gloves that float. Legs run along +z of their own axes from the joint they
hang on, with +y to the front of the knee; body and head stand upright; a hand's wrist is at (0, 0, 0), its fingers go along +z and
its back is up. Given in the game's axes. The lengths are in CausePose.cs too. Colours are few and flat: Cause.cginc prints
everything in the nearest of its inks."""
import importlib.util
from layby import *

_spec = importlib.util.spec_from_file_location('diver', os.path.join(HERE, '..', 'DumpsterDive', 'diver.py'))
_diver = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(_diver)
finger, limb = _diver.finger, _diver.limb

#          thigh, shin, hip, hip to neck, from the middle to a leg
MAN = dict(thigh=0.42, shin=0.42, hip=0.93, neck=0.525, hips=0.095)
HEAD = 1.30  # how much bigger than it is made below a head is
CREAM, KHAKI, NAVY, JEANS, BROWN, SKIN, TAN, HAIR, DARK, BRASS = '#fff0cf', '#c8a45c', '#17182c', '#3a2030', '#7a4326', '#f0b27a', '#c9763f', '#7a4326', '#1c1420', '#ffc21a'


def limbs(p, joints):
    for part, (shapes, mat, col, k) in joints.items():
        p.part = part; p.soft(shapes, mat, col, **k)


def shoe(p, col):
    p.part = 'Foot'  # from the ankle: +z ahead, +y up
    p.soft([((0, 0.05, -0.015), (0, -0.02, -0.01), 0.048, 0.050), ((0, -0.035, 0.0), (0, -0.052, 0.12), 0.049, 0.047), ((0, -0.05, 0.135), (0.047, 0.034, 0.045))], 'Leather', col, voxel=0.0115, faces=380)
    p.soft([((0, -0.082, -0.02), (0.048, 0.012, 0.042)), ((0, -0.082, 0.08), (0.050, 0.011, 0.096))], 'Rubber', DARK, voxel=0.010, faces=140)


def bigger(p, part, k=HEAD):
    """That part, as many times bigger."""
    for (a, _), b in p.bins.items():
        if a == part: b['v'] = [tuple(c * k for c in v) for v in b['v']]
    return p


def surface(p):
    """Finds the skin of whatever has been made: on(a, y) stands on it at that height, a radians round from the front (Blender's axes, y up)."""
    from mathutils.bvhtree import BVHTree
    v, f = [], []
    for b in p.bins.values(): n = len(v); v += [Vector(q) for q in b['v']]; f += [[i + n for i in q] for q in b['f']]
    tree = BVHTree.FromPolygons(v, f)
    def on(a, y, out=0.0):
        way = G(math.sin(a), 0, math.cos(a)); at_, n, *_ = tree.ray_cast(G(0, y, 0) + way, -way)
        x = Vector((0, 0, 1)).cross(n).normalized(); return Matrix.Translation(at_ + n * out) @ Matrix((x, n.cross(x), n)).transposed().to_4x4()
    return on


def trunk(p, col, kind):
    """A body like a pawn's: no shoulders to hang anything on. Its hips are at (0, 0, 0)."""
    p.part = 'Torso'
    p.soft([((0, 0.03, 0), (0.165, 0.12, 0.120)), ((0, 0.22, 0.004), (0.180, 0.18, 0.130)), ((-0.13, 0.42, 0), (0.13, 0.42, 0), 0.085, 0.085), ((0, 0.46, 0), (0, 0.60, 0), 0.056, 0.052)], kind, col, voxel=0.010, faces=3600)
    return surface(p)


def flower(p, m, r):
    for i in range(5): a = math.tau * i / 5; p.ball((r * 0.62 * math.cos(a), r * 0.62 * math.sin(a), 0), (r * 0.46, r * 0.46, 0.004), 'Shirt', CREAM, seg=10, m=m)
    p.ball((0, 0, 0.002), (r * 0.30, r * 0.30, 0.004), 'Shirt', CREAM, seg=8, m=m)


def face(p, skin, eyes=0.0155, brow=HAIR, worry=0.0):
    """A head without hair. worry: how far the inner ends of the eyebrows go up."""
    p.soft([((0, 0.115, -0.005), (0.083, 0.108, 0.098)), ((0, 0.055, 0.030), (0.064, 0.062, 0.070)), ((0, 0.012, 0.052), (0.040, 0.030, 0.040)), ((0, -0.05, -0.012), (0, 0.05, -0.008), 0.056, 0.058), ((0, 0.085, 0.100), (0.017, 0.026, 0.024)), ((0, 0.072, 0.112), (0.020, 0.017, 0.018)),
            ((0.050, 0.075, 0.068), (0.022, 0.020, 0.022)), ((-0.050, 0.075, 0.068), (0.022, 0.020, 0.022)), ((0.086, 0.09, -0.005), (0.012, 0.032, 0.020)), ((-0.086, 0.09, -0.005), (0.012, 0.032, 0.020))], 'Skin', skin, voxel=0.0065, faces=2200)
    for s in (-1, 1):
        if eyes: p.ball(G(0.033 * s, 0.108, 0.080), (eyes, eyes * 0.94, 0.0125), 'Glove', CREAM, seg=16); p.ball(G(0.033 * s, 0.107, 0.077 + eyes * 0.94), (0.0068, 0.0052, 0.0068), 'Cloth', DARK, seg=10)
        p.soft([((0.016 * s, 0.131 + worry, 0.096), (0.052 * s, 0.133 - worry * 0.7, 0.082), 0.0080, 0.0064)], 'Hair', brow, voxel=0.005, faces=90)


def driver():
    """Someone who should have stayed at home: a loud shirt, a moustache with nobody behind it, and hair that is short only in front."""
    p = Piece('Driver')
    on = trunk(p, '#ffffff', 'Team')
    for a, y, r in ((-0.55, 0.38, 0.036), (0.45, 0.30, 0.042), (-0.35, 0.18, 0.042), (0.9, 0.44, 0.032), (-1.15, 0.26, 0.042), (1.0, 0.15, 0.042), (0.2, 0.05, 0.036), (-1.0, 0.07, 0.036), (1.5, 0.30, 0.042), (-1.75, 0.38, 0.036), (2.3, 0.40, 0.042), (-2.6, 0.27, 0.042), (2.8, 0.14, 0.042), (-2.0, 0.12, 0.036)): flower(p, on(a, y, 0.001), r)
    for s in (-1, 1):  # collar
        c = [G(0.010 * s, 0.49, 0.100), G(0.115 * s, 0.525, 0.030), G(0.080 * s, 0.40, 0.128)]; p.mesh(c, [(0, 1, 2), (2, 1, 0)], 'Shirt', CREAM, smooth=0)

    p.part = 'Head'
    face(p, SKIN, eyes=0.0195, worry=0.010)
    p.soft([((0, 0.185, -0.020), (0.088, 0.050, 0.092)), ((0, 0.150, -0.055), (0.090, 0.075, 0.065)), ((0, 0.205, 0.045), (0.066, 0.028, 0.040)), ((0, 0.05, -0.080), (0.078, 0.08, 0.034)), ((0, -0.03, -0.095), (0.080, 0.060, 0.026)), ((0.082, 0.120, 0.000), (0.012, 0.045, 0.018)), ((-0.082, 0.120, 0.000), (0.012, 0.045, 0.018))], 'Hair', HAIR, voxel=0.0085, faces=1200, rough_=0.004)
    for s in (-1, 1): p.soft([((0.004 * s, 0.047, 0.108), (0.026 * s, 0.043, 0.100), 0.0070, 0.0040)], 'Hair', HAIR, voxel=0.004, faces=90)
    p.soft([((0, 0.028, 0.090), (0.020, 0.004, 0.008))], 'Cloth', '#a02a24', voxel=0.004, faces=60)
    p.lathe([(0.0800, -0.017), (0.0905, -0.016), (0.0935, 0.0), (0.0905, 0.016)], 'Team', '#ffffff', c=G(0, 0.160, -0.006), seg=36, caps=False, rot=(-6, 0, 0), wave=lambda a, t: 1.0 + 0.055 * abs(math.sin(a)))  # a sweatband
    bigger(p, 'Head')

    legs(p, JEANS, JEANS)
    shoe(p, BROWN)
    p.part = 'Body'
    return p


def legs(p, col, low):
    limbs(p, {
        'Thigh': ([((0, 0, 0), (0, 0, MAN['thigh']), 0.092, 0.070), ((0, -0.012, 0.12), (0.088, 0.092, 0.13))], 'Cloth', col, dict(voxel=0.013, faces=600)),
        'Shin': ([((0, 0, 0), (0, 0, MAN['shin'] - 0.04), 0.068, 0.060), ((0, -0.016, 0.13), (0.058, 0.062, 0.11))], 'Cloth', low, dict(voxel=0.012, faces=560)),
    })


def officer():
    """All khaki, all creases, sunglasses after dark."""
    p = Piece('Officer')
    on = trunk(p, KHAKI, 'Shirt')
    for y, w in ((0.46, 0.016), (0.40, 0.020), (0.33, 0.025), (0.26, 0.030), (0.19, 0.028)): p.ball((0, 0, 0), (w, 0.046, 0.007), 'Team', '#ffffff', seg=14, m=on(0, y))
    star = [((0.040 if i % 2 == 0 else 0.018) * math.sin(math.pi * i / 5), (0.040 if i % 2 == 0 else 0.018) * math.cos(math.pi * i / 5), 0.006) for i in range(10)]
    m = on(-0.6, 0.38, 0.003); p.mesh([m @ Vector(q) for q in star], [tuple(range(9, -1, -1)), tuple(range(10))], 'Shirt', CREAM, smooth=0)
    p.lathe([(0.172, 0.0), (0.180, 0.006), (0.180, 0.046), (0.172, 0.052)], 'Leather', NAVY, c=G(0, 0.035, 0), seg=36, caps=False, wave=lambda a, t: 1 - 0.24 * abs(math.sin(a)))
    p.bx((0, 0.061, 0.137), (0.060, 0.044, 0.014), 'Glove', CREAM, bevel=0.005)
    p.bx((0.172, -0.02, 0.02), (0.05, 0.16, 0.08), 'Leather', NAVY, bevel=0.012); p.bx((-0.172, 0.0, 0.02), (0.04, 0.09, 0.07), 'Leather', NAVY, bevel=0.012)
    p.bx((0.112, 0.455, 0.080), (0.046, 0.070, 0.030), 'Leather', NAVY, bevel=0.008, turn=(-28, 18, 0)); p.pipe([(0.112, 0.420, 0.092), (0.135, 0.34, 0.128), (0.165, 0.22, 0.110), (0.172, 0.08, 0.06)], 0.0055, 'Rubber', NAVY, seg=6, smooth_path=3)  # the radio

    p.part = 'Head'
    face(p, TAN, eyes=0, brow=DARK, worry=-0.005)
    p.soft([((0, 0.018, 0.060), (0.046, 0.026, 0.036))], 'Skin', TAN, voxel=0.008, faces=200)  # a chin like a doorstep
    p.soft([((0, 0.175, -0.020), (0.088, 0.050, 0.092)), ((0, 0.125, -0.060), (0.086, 0.080, 0.050)), ((0.084, 0.118, -0.010), (0.010, 0.038, 0.026)), ((-0.084, 0.118, -0.010), (0.010, 0.038, 0.026))], 'Hair', DARK, voxel=0.0085, faces=600)
    for s in (-1, 1):
        p.soft([((0.006 * s, 0.050, 0.110), (0.036 * s, 0.045, 0.096), 0.0125, 0.010), ((0.036 * s, 0.045, 0.096), (0.048 * s, 0.018, 0.080), 0.010, 0.007)], 'Hair', DARK, voxel=0.005, faces=180)
        # aviators
        p.lathe([(0.0, 0.006), (0.020, 0.004), (0.028, 0.0)][::-1], 'Leather', NAVY, m=M(0.034 * s, 0.102, 0.094, 6, s * 14, 0) @ kit.turn(90, 0, 0), seg=22, caps=False, wave=lambda a, t: 1 + 0.10 * math.cos(2 * a) - 0.08 * math.sin(a))
        p.ring((0, 0, 0), 0.0285, 0.0024, 'Shirt', KHAKI, m=M(0.034 * s, 0.102, 0.093, 6, s * 14, 0) @ kit.turn(90, 0, 0), seg=24, sides=5); p.pipe([(0.062 * s, 0.112, 0.085), (0.088 * s, 0.108, 0.0)], 0.0022, 'Shirt', KHAKI, seg=5)
    p.pipe([(-0.010, 0.112, 0.099), (0.010, 0.112, 0.099)], 0.0024, 'Shirt', KHAKI, seg=5)
    p.pipe([(-0.018, 0.024, 0.092), (0, 0.027, 0.098), (0.018, 0.024, 0.092)], 0.0034, 'Cloth', '#a02a24', seg=5)
    bigger(p, 'Head')

    legs(p, BROWN, BROWN)
    for part, y0, y1 in (('Thigh', 0.03, 0.42), ('Shin', 0.0, 0.38)): p.part = part; p.pipe([(0.092 if part == 'Thigh' else 0.071, 0, y0), (0.074 if part == 'Thigh' else 0.062, 0, y1)], 0.008, 'Shirt', KHAKI, seg=5, flat=1.0)
    shoe(p, DARK)
    p.part = 'Body'
    return p


def hat():
    """A campaign hat, as state troopers wear: its brim is what the wind gets hold of. Sits on the head's own joint."""
    p = Piece('Hat'); p.part = 'Hat'
    m = M(0, 0.150, -0.002, 5, 0, 0)
    brim = lambda a, t: 1 + 0.03 * math.cos(2 * a)
    p.lathe([(0.0, 0.030), (0.100, 0.018), (0.150, 0.006), (0.190, 0.000), (0.196, 0.004), (0.190, 0.008), (0.150, 0.014), (0.104, 0.026), (0.100, 0.050), (0.096, 0.090), (0.080, 0.128), (0.040, 0.150), (0.0, 0.152)], 'Shirt', KHAKI, m=m, seg=48, caps=False, smooth=60, wave=lambda a, t: brim(a, t) * (1 - 0.16 * max(0, math.cos(4 * a + math.pi)) * max(0, (t - 0.62) / 0.38)))
    p.lathe([(0.1062, 0.022), (0.1035, 0.052)], 'Team', '#ffffff', m=m, seg=40, caps=False); p.pipe([(0.085, 0.176, 0.075), (0.0, 0.180, 0.117), (-0.085, 0.176, 0.075)], 0.004, 'Shirt', CREAM, seg=6, smooth_path=3)
    p.disc((0, 0.198, 0.103), 0.018, 0.010, 'Shirt', CREAM, turn=(-12, 0, 0), seg=16)
    return bigger(p, 'Hat')


# How far the fingers spread; for the pointing finger, the middle one and the last one how far each bone bends; where the thumb goes, and how it
# bends. In the order of Grasp in CausePose.cs.
POSES = {
    'Open': (13, ((6, 10, 8), (4, 8, 8), (8, 12, 10)), (-0.85, -0.20, 0.50), (4, 8, 8)),
    'Grip': (5, ((36, 48, 30), (38, 50, 30), (42, 50, 30)), (-0.55, -0.75, 0.50), (4, 24, 22)),
    'Fist': (1, ((76, 88, 60), (78, 90, 60), (80, 90, 60)), (-0.40, -0.62, 0.60), (4, 50, 36)),
    'Point': (3, ((2, 4, 4), (76, 90, 60), (80, 90, 60)), (-0.42, -0.62, 0.58), (4, 46, 30)),
    'Wave': (19, ((-4, 2, 2), (-6, 2, 2), (-2, 4, 4)), (-0.95, 0.05, 0.42), (0, 4, 4)),
    'Pinch': (6, ((44, 38, 20), (18, 26, 18), (10, 18, 14)), (-0.35, -0.80, 0.62), (6, 14, 10)),
}


def hands(name, size=1.3, fat=0.0158):
    """The right hand, one for each grasp: a white glove with three fingers and a thumb to the left, and a cuff in the player's colour."""
    p = Piece(name)
    for pose, (spread, curls, thumb, bent) in POSES.items():
        p.part = 'Hand' + pose
        s = [((0, 0, -0.012), (0, 0, 0.022), 0.030, 0.034), ((0.002, 0.0, 0.050), (0.047, 0.026, 0.044)), ((-0.022, -0.008, 0.040), (0.024, 0.021, 0.032))]
        for i, (x, l) in enumerate(((-0.0305, 0.93), (0.0, 1.0), (0.0305, 0.84))):
            a = math.radians(spread * (i - 1))
            s += finger((x, 0.002, 0.080), (math.sin(a), 0, math.cos(a)), (0, -1, 0), (0.034 * l, 0.027 * l, 0.020 * l), curls[i], fat)
        s += finger((-0.030, -0.004, 0.026), thumb, (0.55, -0.55, 0.45), (0.034, 0.028, 0.020), bent, fat * 1.12)
        big = lambda v: tuple(size * c for c in v)
        p.soft([(big(v[0]), big(v[1]), *(size * r for r in v[2:])) for v in s], 'Glove', CREAM, voxel=0.0050, smooth=5, faces=2200)
        p.lathe([(0.0405, -0.066), (0.051, -0.066), (0.047, -0.006), (0.038, -0.004)], 'Team', '#ffffff', m=kit.turn(90, 0, 0), seg=26, caps=False, smooth=30)
        p.lathe([(0.0, -0.060), (0.040, -0.060), (0.0405, -0.066)], 'Plain', '#15162a', m=kit.turn(90, 0, 0), seg=26, caps=False, smooth=30)  # empty, for all anyone can see
    return p


def dog():
    """The storage repository's dog in a uniform, cut at the neck: it looks out of the cruiser and barks."""
    p = Piece('Dog')
    kinds = {'Black': ('Plain', '#15120f'), 'Dark brown': ('Fur', '#4a2f1c'), 'Dog brown': ('Fur', '#8a5a34'), 'Glossy black': ('Plain', '#100d0c', 0.95), 'Glossy red': ('Leather', '#23457a'), 'Gold': ('Metal', BRASS), 'White': ('Plain', '#f0ede2')}
    p.part = 'Dog'
    stored(p, 'General/Dog (brown)', lambda mt, col: kinds.get(mt, ('Fur', '#8a5a34')), size=1.25)
    return p


def standing(p, h, extra=(), hands_=(((-0.34, 0.82, 0.10), (0.05, -1, 0.35), (-1, 0, 0), 'Open'), ((0.36, 1.12, 0.26), (-0.1, 0.9, 0.3), (0.2, 0.2, -1), 'Point'))):
    """Put together, for a picture. hands_: where the left and the right one are, where their fingers go and their backs, and the grasp."""
    whole, d = Piece('Posed'), MAN
    put_ = lambda *a: limb(whole, *a)
    hip = d['hip']; whole.part = 'All'
    put_(p, 'Torso', (0, hip, 0), (0, 0, 1), (0, 1, 0)); put_(p, 'Head', (0, hip + d['neck'], 0.005), (0, 0, 1), (0, 1, 0))
    for q, part in extra: put_(q, part, (0, hip + d['neck'], 0.005), (0, 0, 1), (0, 1, 0))
    for s, (at_, to, back, grasp) in zip((-1, 1), hands_): put_(h, 'Hand' + grasp, at_, to, back, s < 0)
    for s, (t, u) in zip((-1, 1), [((-0.08, -1, 0.02), (-0.02, -1, -0.05)), ((0.10, -1, 0.05), (0.02, -1, -0.1))]):
        q = Vector((d['hips'] * s, hip - 0.02, 0)); t, u = Vector(t).normalized(), Vector(u).normalized(); k = q + t * d['thigh']
        put_(p, 'Thigh', q, t, (0, 0, 1), s < 0); put_(p, 'Shin', k, u, (0, 0, 1), s < 0); put_(p, 'Foot', k + u * d['shin'], (0.2 * s, 0, 1), (0, 1, 0), s < 0)
    return whole


def people(only=()):
    """Everything that goes into the people's files, one by one: only the dog needs Model-Storage."""
    all_ = {'Driver': lambda: [driver(), hands('DriverHands')], 'Officer': lambda: [officer(), hands('OfficerHands'), hat()], 'Dog': lambda: [dog()]}
    return {k: v() for k, v in all_.items() if not only or k in only}


if __name__ == '__main__':
    kit.clear()
    h = hands('H')
    who = sys.argv[1:] or ['driver', 'officer', 'hands', 'dog']
    if 'driver' in who: show(standing(driver(), h), 'driver', view=(-0.35, -1, 0.12), size=(420, 820), samples=10)
    if 'officer' in who: show(standing(officer(), h, [(hat(), 'Hat')]), 'officer', view=(-0.35, -1, 0.12), size=(420, 820), samples=10)
    if 'hands' in who:
        row = Piece('Row'); row.part = 'All'
        for i, k in enumerate(POSES): limb(row, h, 'Hand' + k, (0.24 * i, 0, 0), (0, 1, 0), (0, 0, 1))
        show(row, 'hands', view=(-0.35, -1, 0.12), size=(1200, 320), samples=10)
    if 'dog' in who: show(dog(), 'dog', view=(-0.6, -1, 0.3), size=(420, 420), samples=10)
