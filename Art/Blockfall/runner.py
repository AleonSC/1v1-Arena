"""A block runner: hard hat, goggles, hi-vis jacket, work trousers and trainers. One mesh for each limb, which FallBody.cs poses.

Every limb runs along +z of its own axes from the joint it hangs on, with +y to the outside of the elbow or the front of the
knee; torso and head stand upright. Lengths are in FallPose.cs too. On the clothes, red is how much of the player's colour a spot
takes (none below a half, all of it above), green how bright it is, and blue whether it is one of the bright strips (above a half).
"""
from stuff import *
import diver
from diver import edge, finger, limb, UPPER, FORE, THIGH, SHIN

GLOVE = '#c9a26b'


def cloth(where, bright=0.5, strip=None):
    """where, strip: (game x, y, z) -> 0..1, for the player's colour and for the bright strips."""
    def paint(v):
        x, y, z = -v.x, v.z, -v.y
        c = lambda f: min(1.0, max(0.0, f(x, y, z))) if f else 0.0
        return (c(where), bright * (1 + 0.10 * rough(v, 0.09, 3)), c(strip))
    return paint


def sleeve(p, shapes, strip, half, where, bright, voxel, faces):
    """A limb with a bright strip round it: cut along the strip's edges, so that those are straight on however few faces."""
    out = [(G(*s[0]), G(*s[1]), s[2], s[3]) if len(s) == 4 else (G(*s[0]), (s[1][0], s[1][2], s[1][1])) for s in shapes]
    me = kit.melt(out, voxel, 5, faces, 0.0)
    bm = bmesh.new(); bm.from_mesh(me); bpy.data.meshes.remove(me)
    for z in (strip - half, strip, strip + half):
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=G(0, 0, z), plane_no=G(0, 0, 1))
    p.add(bm, 'Suit', cloth(where, bright, lambda x, y, z: edge(half - abs(z - strip), 0.05)), None, 80)


def body():
    p = Piece('Runner')
    band = lambda d, half: edge(half - abs(d), 0.05)

    # ---- torso, from the hips up: a jacket, open at the neck, with a harness over it
    p.part = 'Torso'
    p.soft([((0, 0.0, 0.0), (0.150, 0.10, 0.112)), ((0, 0.10, 0.008), (0.158, 0.14, 0.120)), ((0, 0.29, 0.008), (0.180, 0.16, 0.128)), ((0, 0.40, -0.004), (0.162, 0.10, 0.104)),
            ((0.12, 0.42, 0), (0.205, 0.43, 0), 0.086, 0.080), ((-0.12, 0.42, 0), (-0.205, 0.43, 0), 0.086, 0.080), ((0, 0.42, 0), (0, 0.53, 0.004), 0.078, 0.066),
            ((-0.07, 0.475, -0.055), (0.07, 0.475, -0.055), 0.058, 0.058)],
           'Suit', cloth(lambda x, y, z: edge(y - 0.035), 0.5, lambda x, y, z: max(band(y - 0.165, 0.026), min(band(abs(x) - 0.105, 0.021), edge(y - 0.165, 0.05)))),
           voxel=0.0145, faces=2100)
    p.tube([G(0, 0.06, 0.128), G(0, 0.20, 0.137), G(0, 0.34, 0.124), G(0, 0.44, 0.092)], 0.005, 'Metal', STEEL, seg=5, smooth_path=2)
    p.lathe([(0.158, -0.022), (0.166, -0.018), (0.166, 0.018), (0.158, 0.022)], 'Rubber', '#24262b', c=G(0, 0.03, 0.004), seg=26, wave=lambda a, t: 1 - 0.20 * abs(math.sin(a)) ** 2, caps=False)
    p.box(G(0, 0.03, 0.135), (0.062, 0.022, 0.046), 'Metal', STEEL, bevel=0.007, seg=1)
    # what's on the belt: a pouch, a radio, a spanner
    p.box(G(0.135, 0.0, 0.055), (0.05, 0.09, 0.10), 'Rubber', '#7a5a35', bevel=0.014, seg=2)
    p.box(G(-0.150, 0.005, 0.02), (0.035, 0.05, 0.10), 'Plain', '#202227', bevel=0.008, seg=1); p.tube([G(-0.150, 0.05, 0.005), G(-0.153, 0.13, 0.0)], 0.005, 'Plain', '#202227', seg=5)
    p.box(G(0, 0.27, -0.135), (0.20, 0.055, 0.24), 'Rubber', '#2b2e35', bevel=0.022, seg=2)  # a flat pack
    p.box(G(0, 0.27, -0.166), (0.13, 0.012, 0.03), 'Suit', (0.2, 0.5, 1.0), bevel=0.003, seg=1)

    # ---- head: a face with goggles, under a hard hat
    p.part = 'Head'
    face = lambda v: mix('#c98d6c', '#a86a50', 0.3 + 0.7 * rough(v, 0.05, 2))
    p.soft([((0, 0.095, 0.0), (0.088, 0.112, 0.104)), ((0, 0.045, 0.035), (0.060, 0.056, 0.070)), ((0, 0.055, 0.098), (0.016, 0.022, 0.018)), ((0, -0.04, -0.008), (0, 0.05, -0.005), 0.054, 0.056),
            ((0.088, 0.075, 0.0), (0.012, 0.030, 0.020)), ((-0.088, 0.075, 0.0), (0.012, 0.030, 0.020))], 'Skin', face, voxel=0.0095, faces=1300)
    p.soft([((-0.024, 0.018, 0.096), (0.024, 0.018, 0.096), 0.0075, 0.0075)], 'Skin', '#8c4b40', voxel=0.004, faces=120)
    p.soft([((0.034, 0.098, 0.083), (0.040, 0.029, 0.026)), ((-0.034, 0.098, 0.083), (0.040, 0.029, 0.026)), ((0, 0.092, 0.094), (0.020, 0.018, 0.018))], 'Rubber', '#24262b', voxel=0.007, faces=380, gloss=0.6)
    for s in (-1, 1):
        p.lathe([(0.028, -0.004), (0.022, 0.004), (0.0, 0.006)], 'Plain', '#ffb347', c=G(0.036 * s, 0.100, 0.108), rot=(90, 0, -13 * s), seg=14, caps=False, gloss=0.95)
    p.ring(G(0, 0.098, -0.002), 0.097, 0.009, 'Rubber', '#24262b', seg=22, sides=5, rot=(4, 0, 0))
    hat(p)

    # ---- limbs
    p.part = 'UpperArm'
    sleeve(p, [((0, 0, -0.005), (0, 0, UPPER), 0.074, 0.055), ((0, -0.012, 0.12), (0.056, 0.062, 0.085))], 0.175, 0.022, lambda x, y, z: 1.0, 0.5, 0.0115, 700)
    p.part = 'Forearm'
    sleeve(p, [((0, 0, 0), (0, 0, FORE - 0.02), 0.056, 0.040), ((0, 0.004, 0.070), (0.055, 0.055, 0.08))], 0.155, 0.017, lambda x, y, z: 1.0, 0.46, 0.0105, 700)
    p.lathe([(0.043, -0.012), (0.047, 0.0), (0.043, 0.012)], 'Suit', (0.2, 0.45, 0.0), c=G(0, 0, FORE - 0.028), rot=(90, 0, 0), seg=18, caps=False)
    p.part = 'Thigh'
    p.soft([((0, 0, 0), (0, 0, THIGH), 0.092, 0.064), ((0, -0.010, 0.12), (0.088, 0.094, 0.13))], 'Suit', cloth(lambda x, y, z: 0.1, 0.62), voxel=0.0145, faces=620)
    for s in (-1, 1):
        p.box(G(0.079 * s, -0.004, 0.17), (0.028, 0.14, 0.095), 'Suit', (0.1, 0.50, 0.0), bevel=0.010, seg=1)
    p.part = 'Shin'
    sleeve(p, [((0, 0, 0), (0, 0, SHIN - 0.02), 0.066, 0.050), ((0, -0.022, 0.12), (0.056, 0.058, 0.11))], 0.265, 0.020, lambda x, y, z: 0.1, 0.62, 0.0125, 620)
    p.soft([((0, 0.052, 0.005), (0.050, 0.024, 0.068))], 'Rubber', '#24262b', voxel=0.008, faces=200)  # a knee pad

    # A trainer: from the ankle, +z ahead, +y up.
    p.part = 'Foot'
    p.soft([((0, -0.030, -0.040), (0, -0.046, 0.115), 0.043, 0.036), ((0, 0.012, -0.004), 0.047), ((0, -0.030, 0.150), (0.043, 0.026, 0.045))], 'Suit', cloth(lambda x, y, z: edge(0.045 - abs(z - 0.045), 0.05), 0.62), voxel=0.0095, faces=520, gloss=0.35)
    outline = [(0.040 * math.cos(a) * (1 + 0.16 * max(0, math.sin(a))), -(0.050 + 0.142 * math.sin(a))) for a in np.linspace(0, 2 * math.pi, 18, endpoint=False)]
    p.mesh([(x, y, -0.088) for x, y in outline] + [(x * 1.08, y, -0.058) for x, y in outline], [tuple(range(18)), tuple(reversed(range(18, 36)))] + [(i + 18, (i + 1) % 18 + 18, (i + 1) % 18, i) for i in range(18)], 'Rubber', '#e9e9e4', smooth=40)
    for k in range(3):
        p.tube([G(-0.024, 0.004 - 0.014 * k, 0.052 + 0.024 * k), G(0.024, 0.004 - 0.014 * k, 0.052 + 0.024 * k)], 0.0045, 'Plain', '#e9e9e4', seg=5)
    p.part = 'Body'
    return p


def hat(p, y=0.128, m=None):
    """The hard hat, round the top of a head that is `y` up from the neck."""
    team = lambda v: (1.0, 0.66, 0.0)
    at_ = G(0, y, -0.004)
    p.lathe([(0.123, -0.006), (0.126, 0.004), (0.118, 0.012), (0.114, 0.045), (0.098, 0.082), (0.066, 0.108), (0.0, 0.118)], 'Suit', team, c=at_, seg=26, size=1, wave=lambda a, t: 1 + 0.045 * abs(math.sin(a)), caps=False, gloss=0.75, smooth=60)
    p.lathe([(0.0, 0.100), (0.108, 0.030), (0.112, -0.004), (0.123, -0.006)], 'Rubber', '#24262b', c=at_, seg=26, wave=lambda a, t: 1 + 0.045 * abs(math.sin(a)), caps=False)
    p.soft([((0, y - 0.003, 0.098), (0.090, 0.0105, 0.062)), ((-0.05, y - 0.003, 0.100), (0.05, y - 0.003, 0.100), 0.011, 0.011)], 'Suit', team, voxel=0.0062, faces=300, gloss=0.75)  # the peak
    for x in (-0.030, 0.0, 0.030):  # the ribs along the top
        p.tube([G(x, y + 0.058 + 0.0, 0.096), G(x, y + 0.108 - abs(x) * 0.12, 0.040), G(x, y + 0.119 - abs(x) * 0.12, -0.004), G(x, y + 0.108 - abs(x) * 0.12, -0.048), G(x, y + 0.058, -0.104)], 0.0062, 'Suit', team, seg=6, smooth_path=3, gloss=0.75)
    p.box(G(0, y + 0.036, 0.121), (0.045, 0.02, 0.028), 'Plain', '#f4f4ee', bevel=0.006, seg=1)
    p.box(G(0, y + 0.036, 0.133), (0.030, 0.008, 0.016), 'Glow', '#fff3c8', bevel=0.003, seg=1)


def loose_hat():
    """All that is to be seen of somebody who got it wrong."""
    p = Piece('Hat')
    p.part = 'Hat'
    hat(p, 0.0)
    return p


def hands():
    """The right hand in a work glove without finger tips: wrist at (0, 0, 0), fingers along +z, palm down, thumb to the left. And
    the left hand, mirrored: a mesh can't be turned inside out while it's drawn with many others."""
    p = Piece('Hands')
    shapes = {
        'Open': (10.0, (12, 16, 12), (-0.80, -0.32, 0.62), (8, 14, 10)),
        'Grip': (4.0, (34, 46, 34), (-0.62, -0.74, 0.50), (6, 26, 26)),
        'Fist': (0.5, (76, 92, 62), (-0.42, -0.55, 0.62), (4, 58, 40)),
    }
    glove = lambda v: mix(GLOVE, '#7a5a35', 0.3 + 0.7 * rough(v, 0.05, 6))
    face = lambda v: mix('#c98d6c', '#a86a50', 0.3 + 0.7 * rough(v, 0.05, 2))
    for name, (spread, curl, thumb, bent) in shapes.items():
        p.part = 'Hand' + name + 'R'
        s = [((0, 0, -0.02), (0, 0, 0.03), 0.033, 0.035), ((0.004, 0.002, 0.058), (0.044, 0.0225, 0.048)), ((-0.022, -0.008, 0.045), (0.022, 0.019, 0.034)), ((0.0, 0.002, 0.088), (0.044, 0.018, 0.02))]
        tips = []
        for i, (x, l) in enumerate(((-0.031, 0.90), (-0.0105, 1.0), (0.0105, 0.95), (0.031, 0.76))):
            a = math.radians(spread * (i - 1.5))
            f = finger((x, 0.003 - 0.002 * abs(i - 1.5), 0.096), (math.sin(a), 0, math.cos(a)), (0, -1, 0), (0.044 * l, 0.030 * l, 0.024 * l), curl, 0.0125)
            s += f[:1]; tips += [f[1], f[2]]
            p.ring(G(*f[0][1]), 0.0135, 0.0028, 'Rubber', '#5b4226', seg=10, sides=4, rot=tuple(math.degrees(v) for v in (G(*f[0][1]) - G(*f[0][0])).to_track_quat('Z', 'Y').to_euler()))
        f = finger((-0.030, -0.006, 0.030), thumb, (0.55, -0.55, 0.45), (0.040, 0.034, 0.028), bent, 0.0145)
        s += f[:2]; tips += f[2:]
        p.soft(s, 'Rubber', glove, voxel=0.0055, smooth=4, faces=1100, gloss=0.3)
        for q in [tips[:2], tips[2:4], tips[4:6], tips[6:8], tips[8:]]:
            p.soft(q, 'Skin', face, voxel=0.0045, smooth=3, faces=130)
        p.box(G(0.004, 0.020, 0.060), (0.058, 0.040, 0.010), 'Rubber', '#24262b', bevel=0.004, seg=1)  # a pad on the back
        p.lathe([(0.036, -0.004), (0.041, 0.004), (0.043, 0.030), (0.038, 0.034)], 'Suit', (1.0, 0.5, 0.0), c=G(0, 0, 0.004), rot=(90, 0, 0), seg=18, caps=False)
    for key in list(p.bins):
        part, mat = key
        b = p.bins[key]
        n = len(b['v'])
        order, k = [], 0
        for f in b['f']:  # corners go round the other way
            order += [k + len(f) - 1 - i for i in range(len(f))]
            k += len(f)
        to = (part[:-1] + 'L', mat)
        p.bins[to] = dict(b, v=[Vector((-v[0], v[1], v[2])) for v in b['v']], f=[tuple(reversed(f)) for f in b['f']], uv=[b['uv'][i] for i in order], c=[b['c'][i] for i in order], s=list(b['s']), e=set(b['e']))
        p.gloss[to] = [p.gloss[key][i] for i in order]
    p.part = 'Body'
    return p


def everything():
    return [diver.light(body()), diver.light(hands()), diver.light(loose_hat())]


def pose(p, h, run=True):
    """Put together, for a picture. Returns one model."""
    whole = Piece('Posed')
    put = lambda *a: limb(whole, *a)
    hip = 0.93
    lean = Vector((0, 1, 0.16)).normalized(); ahead = Vector((0, -0.16, 1)).normalized()
    put(p, 'Torso', (0, hip, 0), ahead, lean); put(p, 'Head', Vector((0, hip, 0)) + lean * 0.555 + ahead * 0.005, (0, 0, 1), (0, 1, 0))
    for s in (-1, 1):
        a = Vector((0.215 * s, hip, 0)) + lean * 0.43
        up = Vector((0.25 * s, -0.8, 0.75 if s > 0 else -0.75)).normalized(); fo = Vector((-0.1 * s, 0.7 if s > 0 else -0.1, 0.8 if s > 0 else 0.7)).normalized()
        put(p, 'UpperArm', a, up, (0.4 * s, 0, -1)); b = a + up * UPPER
        put(p, 'Forearm', b, fo, (0.4 * s, -0.3, -1)); c = b + fo * FORE
        put(h, 'HandFistR' if s > 0 else 'HandOpenL', c, fo, (s, 0.3, 0.0))
        q = Vector((0.095 * s, hip - 0.02, 0)); t = Vector((0.03 * s, -0.75, 0.75 if s < 0 else -0.30)).normalized(); k = q + t * THIGH; u = Vector((0.0, -1, -0.35 if s < 0 else -0.75)).normalized()
        put(p, 'Thigh', q, t, (0, 0.4, 1)); put(p, 'Shin', k, u, (0, 0.2, 1)); put(p, 'Foot', k + u * SHIN, (0.1 * s, 0 if s < 0 else -0.8, 1), (0, 1, 0.2))
    return whole


def look(*_):
    p, h, t = everything()
    for part in sorted({k[0] for q in (p, h, t) for k in q.bins}):
        print(part, sum(len(f) - 2 for q in (p, h, t) for k, b in q.bins.items() if k[0] == part for f in b['f']))
    root, obs = pose(p, h).objects(show=True)
    kit.picture(os.path.join(WORK, 'runner.png'), obs, size=(700, 950), view=(0.65, -1, 0.12), samples=12, far=3.4, lens=60, world=0.9)
    for o in obs:
        bpy.data.objects.remove(o)
    all_ = []
    for i, part in enumerate(('HandOpenR', 'HandGripR', 'HandFistL')):
        one = Piece(part); one.bins = {k: b for k, b in h.bins.items() if k[0] == part}; one.gloss = {k: g for k, g in h.gloss.items() if k[0] == part}
        for turned in (0, 180):
            root, made = one.objects(show=True)
            root.location = (i * 0.2, 0, 0.16 if turned == 0 else 0)
            root.rotation_euler = (math.radians(60), math.radians(turned), 0)
            all_ += made
    root, made = t.objects(show=True); root.location = (0.62, 0, 0.05); root.rotation_euler = (0.3, 0, 0.6); all_ += made
    bpy.context.view_layer.update()
    kit.picture(os.path.join(WORK, 'hands.png'), all_, size=(1000, 640), view=(0.1, -1, 0.3), samples=12, far=1.0, lens=45, world=0.9)


if __name__ == '__main__':
    kit.clear()
    look()
