"""The hero, the villain and the henchmen, each on the skeleton of Heist's people (../Heist/people.py) with a jaw that talks,
and the cat and the shark, which are made of a few stiff parts.

Everything the player's colour goes on is white here, with a vertex alpha of 1.
"""
from base import *
import people
from people import bones, limb, hand_shapes, rig

people.THICK.update(Cape=-9, Jaw=-9, BrowL=-9, BrowR=-9)
SKIN, DARK = '#e0a67e', '#15161b'


def rot(d): return [math.degrees(q) for q in d.to_track_quat('Z', 'Y').to_euler()]


def eyes(m, h, y, x, r, iris, lid=None, low=0.35):
    """Two eyes, half shut. h: how high, y: how far out."""
    for s in (-1, 1):
        c = Vector((s * x, y, h))
        m.ball(c, r, 'Shine', '#f6f3ec', seg=20); m.ball(c + Vector((0, -r * 0.62, 0)), (r * 0.52, r * 0.45, r * 0.52), 'Shine', iris, seg=16); m.ball(c + Vector((0, -r * 0.92, 0)), (r * 0.24, r * 0.2, r * 0.24), 'Shine', '#0b0b0d', seg=12)
        m.ball(c + Vector((s * r * 0.2, -r * 1.02, r * 0.24)), r * 0.09, 'Glow', '#ffffff', seg=8)
        if lid:  # the upper lid, over a part of it
            bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=r * 1.09)
            bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, r * low), plane_no=(0, 0.35, -1), clear_outer=True)
            m.add(bm, 'Skin', lid, Matrix.Translation(c), smooth=80)


def shoe(m, sk, n, s, k=1.0):
    a = sk['Foot' + n][0]
    m.part = 'Foot' + n
    m.blob([(a + Vector((0, 0.01, 0.01)), a + Vector((0, 0.02, -0.03)), 0.047 * k, 0.045 * k), (a + Vector((0, 0.02, -0.04)), a + Vector((s * 0.004, -0.12, -0.05)), 0.043 * k, 0.036 * k), (a + Vector((s * 0.004, -0.15, -0.055)), (0.042 * k, 0.07 * k, 0.03 * k))], 'Shine', '#101014', 0.01, 3, 1500)
    m.slab([(-0.042, 0.065), (-0.042, -0.02), (-0.048, -0.14), (-0.026, -0.215), (0.026, -0.215), (0.048, -0.14), (0.042, -0.02), (0.042, 0.065)], 0.018, 'Leather', '#050506', move(a.x + s * 0.004, a.y, 0.0) @ scale(k, k, 1), 0.003)
    m.part = 'Soft'


def head_bones(sk, h, out=0.02):
    sk['Jaw'] = (Vector((0, out, h - 0.045)), Vector((0, -0.07, h - 0.1)), 'Head')


# ---------------------------------------------------------------- the hero

def Hero():
    sk = bones(1.84, 0.205, 0.095)
    z = lambda v: v * 1.84 / 1.8
    h = z(1.72)
    head_bones(sk, h)
    m = Model('Hero'); m.part = 'Soft'
    # The dinner jacket, in the player's colour.
    m.tint = 1
    coat = [((0, 0.012, z(1.385)), (0.2, 0.124, 0.15)), ((0, 0.01, z(1.45)), (0.185, 0.108, 0.075)), ((-0.045, 0.008, z(1.4)), (-0.05, 0.012, z(1.03)), 0.112, 0.113), ((0.045, 0.008, z(1.4)), (0.05, 0.012, z(1.03)), 0.112, 0.113), ((0, 0.008, z(1.4)), (0, 0.012, z(1.02)), 0.118, 0.116), ((0, 0.012, z(0.985)), (0.178, 0.134, 0.028))]
    for n, s in (('L', 1), ('R', -1)):
        coat += [limb(sk, 'Arm' + n, 0.071, 0.056), (sk['Arm' + n][0] + Vector((-s * 0.02, 0, 0.004)), 0.079), limb(sk, 'Fore' + n, 0.055, 0.045, b=0.94)]
    m.blob(coat, 'Suit', '#ffffff', 0.0145, 4, 9000)
    m.tint = 0
    m.part = 'Chest'
    # Shirt front, lapels, bow tie, a handkerchief.
    front = lambda x, zz: -0.119 - 0.012 * max(0, 1 - abs(zz - z(1.37)) / 0.16) + 0.9 * x * x * 1.6
    shirt = [(0, 1.17), (0.035, 1.27), (0.062, 1.37), (0.07, 1.46), (0.05, 1.5)]
    bm = bmesh.new(); L = [bm.verts.new((-x, front(x, z(q)) - 0.004, z(q))) for x, q in shirt]; M = [bm.verts.new((0, front(0, z(q)) - 0.008, z(q))) for x, q in shirt[1:]]; R = [bm.verts.new((x, front(x, z(q)) - 0.004, z(q))) for x, q in shirt[1:]]
    bm.faces.new((L[0], M[0], L[1])); bm.faces.new((L[0], R[0], M[0]))
    for i in range(3): bm.faces.new((L[i + 1], M[i], M[i + 1], L[i + 2])); bm.faces.new((M[i], R[i], R[i + 1], M[i + 1]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if sum(f.normal.y for f in bm.faces) > 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
    bmesh.ops.solidify(bm, geom=bm.faces[:] + bm.edges[:] + bm.verts[:], thickness=0.02)
    m.add(bm, 'Satin', '#f7f5ef', smooth=60)
    for s in (-1, 1):
        lap = [(0.004, 1.165), (0.03, 1.2), (0.092, 1.36), (0.112, 1.42), (0.082, 1.435), (0.1, 1.47), (0.066, 1.505), (0.058, 1.49), (0.067, 1.45), (0.058, 1.37), (0.032, 1.27)]
        bm = bmesh.new(); f = bm.faces.new([bm.verts.new((s * x, front(x, z(q)) - 0.012, z(q))) for x, q in (lap if s < 0 else lap[::-1])][::1])
        up = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, 0.02, 0), verts=[v for v in up['geom'] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.triangulate(bm, faces=bm.faces); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); m.add(bm, 'Satin', '#14151a', smooth=30)
        m.slab([(0, -0.012), (0.045, -0.03), (0.05, 0), (0.045, 0.03), (0, 0.012)] if s > 0 else [(0, 0.012), (-0.045, 0.03), (-0.05, 0), (-0.045, -0.03), (0, -0.012)], 0.02, 'Satin', '#101116', at((0, -0.112, z(1.497)), (90, 0, 0)), 0.005)
        m.ball((s * 0.0, -0.127, z(1.3 + 0.05 * s)), 0.006, 'Shine', '#15161b', seg=8)
    m.ball((0, -0.124, z(1.497)), (0.012, 0.012, 0.014), 'Satin', '#101116', seg=10)
    m.slab([(-0.028, -0.008), (0.028, -0.008), (0.022, 0.02), (0.01, 0.012), (0, 0.027), (-0.012, 0.012), (-0.022, 0.02)], 0.008, 'Satin', '#f7f5ef', at((0.115, -0.108, z(1.395)), (84, 0, 14)), 0.002)
    m.ball((0.0, -0.13, z(1.14)), 0.011, 'Shine', '#15161b', seg=12)
    m.part = 'Neck'
    m.lathe([(0.058, 0), (0.063, 0.004), (0.06, 0.045), (0.055, 0.05)], 'Satin', '#f7f5ef', (0, 0.0, z(1.483)), seg=28, size=(1, 1.02, 1), rot=(8, 0, 0))
    m.blob([((0, 0.012, z(1.47)), (0, 0.004, h - 0.07), 0.052, 0.05)], 'Skin', SKIN, 0.012, 3, 500)
    m.part = 'Soft'
    legs = [((0, 0.015, z(0.955)), (0.15, 0.112, 0.075))]
    for n, s in (('L', 1), ('R', -1)): legs += [limb(sk, 'Leg' + n, 0.09, 0.063), ((s * 0.085, 0.035, z(0.94)), (0.085, 0.085, 0.09)), limb(sk, 'Shin' + n, 0.061, 0.05, b=0.94)]
    m.blob(legs, 'Suit', '#17181d', 0.015, 4, 4500)
    for n, s in (('L', 1), ('R', -1)):
        shoe(m, sk, n, s)
        w, e = sk['Hand' + n][:2]; d = (w - sk['Fore' + n][0]).normalized()
        m.blob(hand_shapes(w, e - w, s, 1.05, 0.7), 'Skin', SKIN, 0.0072, 2, 2400)
        m.part = 'Fore' + n; m.lathe([(0.036, -0.03), (0.041, -0.026), (0.041, 0.012), (0.036, 0.014)], 'Satin', '#f7f5ef', tuple(w), rot=rot(d), seg=20); m.part = 'Soft'
    # The head: all chin.
    m.part = 'Head'
    m.blob([((0, 0.012, h + 0.015), (0.088, 0.1, 0.108)), ((0, -0.015, h - 0.028), (0.078, 0.078, 0.05)), ((0, -0.094, h - 0.002), (0, -0.12, h - 0.03), 0.013, 0.0175), ((0, -0.078, h + 0.034), (0.06, 0.024, 0.014)), ((-0.05, -0.062, h - 0.022), (0.028, 0.026, 0.02)), ((0.05, -0.062, h - 0.022), (0.028, 0.026, 0.02)), ((-0.09, 0.015, h - 0.002), (0.012, 0.022, 0.034)), ((0.09, 0.015, h - 0.002), (0.012, 0.022, 0.034)), ((0, -0.075, h - 0.05), (0.036, 0.018, 0.01))], 'Skin', SKIN, 0.0085, 3, 5200)
    m.ball((0, -0.045, h - 0.062), (0.045, 0.045, 0.018), 'Satin', '#4a1416', seg=16)
    m.box((0, -0.066, h - 0.059), (0.044, 0.016, 0.009), 'Shine', '#ffffff', 0.003)
    eyes(m, h + 0.01, -0.076, 0.034, 0.0165, '#3f6f9a', SKIN)
    for s in (-1, 1): m.tube([(s * 0.012, -0.1, h + 0.034), (s * 0.036, -0.103, h + 0.043), (s * 0.06, -0.086, h + 0.033)], [0.0055, 0.0085, 0.004], 'Fur', '#2a1a12', seg=8, smooth_path=3)
    m.blob([((0, 0.045, h + 0.045), (0.097, 0.085, 0.085)), ((-0.012, -0.05, h + 0.098), (0.078, 0.05, 0.032)), ((0.035, -0.075, h + 0.108), (0.044, 0.032, 0.03), (0, 30, 0)), ((-0.05, -0.035, h + 0.088), (0.04, 0.05, 0.03)), ((0, 0.075, h - 0.01), (0.07, 0.035, 0.06)), ((-0.087, -0.008, h + 0.02), (0.01, 0.022, 0.045)), ((0.087, -0.008, h + 0.02), (0.01, 0.022, 0.045))], 'Shine', '#3a2116', 0.0095, 3, 2600)
    m.part = 'Jaw'
    m.blob([((0, -0.022, h - 0.088), (0.062, 0.06, 0.03)), ((0, -0.074, h - 0.102), (0.038, 0.027, 0.028)), ((-0.016, -0.09, h - 0.112), 0.0155), ((0.016, -0.09, h - 0.112), 0.0155), ((-0.055, -0.005, h - 0.075), (0.02, 0.045, 0.026)), ((0.055, -0.005, h - 0.075), (0.02, 0.045, 0.026)), ((0, -0.083, h - 0.072), (0.031, 0.012, 0.0075))], 'Skin', SKIN, 0.0085, 2, 2200)
    return m, sk


def Shades():
    """Sunglasses, for one-liners. The origin is the middle of the head."""
    m = Model('Shades')
    for s in (-1, 1):
        m.slab([(-0.031, -0.014), (-0.02, -0.024), (0.018, -0.024), (0.03, -0.01), (0.032, 0.016), (-0.032, 0.016)], 0.007, 'Shine', '#08090c', at((s * 0.036, -0.103, 0.01), (90, 0, 6 * s)), 0.003)
        m.tube([(s * 0.066, -0.1, 0.02), (s * 0.095, -0.04, 0.02), (s * 0.1, 0.03, 0.01)], 0.004, 'Shine', '#08090c', seg=8)
    m.box((0, -0.113, 0.021), (0.03, 0.007, 0.007), 'Shine', '#08090c', 0.002)
    return m


# ---------------------------------------------------------------- the villain

def Villain():
    sk = bones(1.92, 0.175, 0.085)
    z = lambda v: v * 1.92 / 1.8
    h = z(1.72)
    head_bones(sk, h)
    sk['Cape'] = (Vector((0, 0.1, z(1.5))), Vector((0, 0.2, 0.3)), 'Chest')
    for n, s in (('L', 1), ('R', -1)): sk['Brow' + n] = (Vector((s * 0.014, -0.1, h + 0.036)), Vector((s * 0.075, -0.09, h + 0.05)), 'Head')
    m = Model('Villain'); m.part = 'Soft'
    G, FACE = '#4b4560', '#d9b79c'
    body = [((0, 0.012, z(1.38)), (0.165, 0.105, 0.15)), ((0, 0.01, z(1.45)), (0.155, 0.095, 0.07)), ((-0.035, 0.005, z(1.4)), (-0.045, 0.006, z(0.97)), 0.096, 0.1), ((0.035, 0.005, z(1.4)), (0.045, 0.006, z(0.97)), 0.096, 0.1)]
    for n, s in (('L', 1), ('R', -1)): body += [limb(sk, 'Arm' + n, 0.056, 0.045), (sk['Arm' + n][0] + Vector((-s * 0.02, 0, 0.004)), 0.064), limb(sk, 'Fore' + n, 0.045, 0.04, b=0.96)]
    m.blob(body, 'Suit', G, 0.0135, 4, 7500)
    legs = [((0, 0.012, z(0.95)), (0.13, 0.1, 0.07))]
    for n, s in (('L', 1), ('R', -1)): legs += [limb(sk, 'Leg' + n, 0.077, 0.055), limb(sk, 'Shin' + n, 0.054, 0.045, b=0.94)]
    m.blob(legs, 'Suit', shade(G, 0.7), 0.015, 4, 3200)
    m.part = 'Chest'
    # Buttons down one side, a medal he gave himself, a stand-up collar.
    for i in range(5): m.ball((-0.035, -0.103 - 0.012 * math.sin(i * 0.8), z(1.44 - i * 0.062)), 0.0105, 'Gold', '#e0b040', seg=12)
    m.slab([(-0.022, 0), (-0.02, 0.05), (0.02, 0.05), (0.022, 0)], 0.006, 'Satin', '#a81f2a', at((0.075, -0.1, z(1.36)), (88, 0, 12)), 0.001)

    m.cyl((0.073, -0.108, z(1.35)), 0.024, 0.008, 'Gold', '#e0b040', rot=(88, 0, 12), seg=20, bevel=0.002)
    m.part = 'Neck'
    m.lathe([(0.062, 0), (0.066, 0.004), (0.062, 0.062), (0.057, 0.066)], 'Suit', G, (0, 0.002, z(1.478)), seg=30, rot=(8, 0, 0)); m.blob([((0, 0.012, z(1.47)), (0, 0.004, h - 0.07), 0.046, 0.045)], 'Skin', FACE, 0.012, 3, 400)
    for n, s in (('L', 1), ('R', -1)):
        shoe(m, sk, n, s, 0.96)
        m.part = 'Soft'; w, e = sk['Hand' + n][:2]; d = (w - sk['Fore' + n][0]).normalized()
        m.blob(hand_shapes(w, e - w, s, 1.08, 0.4), 'Shine', '#1b1a22', 0.0066, 2, 2600)
        m.part = 'Fore' + n; m.lathe([(0.04, -0.05), (0.048, -0.045), (0.052, 0.012), (0.045, 0.014)], 'Shine', '#1b1a22', tuple(w), rot=rot(d), seg=24)
        m.lathe([(0.049, -0.004), (0.053, -0.002), (0.053, 0.006), (0.049, 0.008)], 'Gold', '#e0b040', tuple(w), rot=rot(d), seg=24)
    # The cape: black outside, the player's colour inside, and a collar up to his ears.
    m.part = 'Cape'
    def hang(inner):
        off = -0.008 if inner else 0.008
        def f(u, v):
            a = (u - 0.5) * math.radians(180 - 20 * v)  # no further round than his shoulders, or it pokes through them
            wide, deep = 0.2 + 0.2 * v ** 0.8, 0.1 + 0.17 * v ** 0.8
            fold = 0.02 * v * math.sin(u * 46) + 0.012 * v * math.sin(u * 19 + 1)
            return Vector((math.sin(a) * (wide + off + fold), 0.015 + math.cos(a) * (deep + off + fold) + 0.04 * v, z(1.5) - v * (z(1.5) - 0.13) + 0.035 * abs(math.sin(a)) * (1 - v) * -1.4))
        return f
    def sheet(fn, across, down, mat, col, out, alpha=0.0):
        bm = bmesh.new(); g = [[bm.verts.new(fn(i / across, j / down)) for i in range(across + 1)] for j in range(down + 1)]
        for a, b in zip(g, g[1:]):
            for i in range(across): bm.faces.new((a[i], a[i + 1], b[i + 1], b[i]))
        bm.normal_update()
        way = sum(f.normal.dot(Vector((f.calc_center_median().x, f.calc_center_median().y - 0.02, 0))) for f in bm.faces)
        if (way > 0) != out: bmesh.ops.reverse_faces(bm, faces=bm.faces)
        m.add(bm, mat, col, smooth=80, alpha=alpha)
    sheet(hang(False), 60, 14, 'Satin', '#1b1826', True); sheet(hang(True), 60, 14, 'Satin', '#ffffff', False, 1.0)
    m.part = 'Chest'
    def collar(inner):
        off = -0.004 if inner else 0.004
        def f(u, v):
            a = (u - 0.5) * math.radians(236); up = 0.5 + 0.5 * math.cos((u - 0.5) * 2 * math.pi)
            r = 0.105 + 0.075 * v + off
            return Vector((math.sin(a) * r, 0.02 + math.cos(a) * (r * 0.92), z(1.47) + v * (0.2 + 0.07 * (1 - up) - 0.05 * max(0, abs(u - 0.5) * 2 - 0.8) * 5) + 0.012 * (1 - v)))
        return f
    sheet(collar(False), 30, 5, 'Satin', '#1b1826', True); sheet(collar(True), 30, 5, 'Satin', '#ffffff', False, 1.0)
    for s in (-1, 1): m.ball((s * 0.105, -0.055, z(1.478)), 0.022, 'Gold', '#e0b040', seg=16)
    m.tube([(-0.105, -0.06, z(1.478)), (-0.05, -0.1, z(1.452)), (0.05, -0.1, z(1.452)), (0.105, -0.06, z(1.478))], 0.006, 'Gold', '#e0b040', seg=8, smooth_path=4)
    # The head: an egg with opinions.
    m.part = 'Head'
    m.blob([((0, 0.02, h + 0.05), (0.095, 0.108, 0.118)), ((0, -0.012, h - 0.02), (0.075, 0.08, 0.06)), ((0, -0.092, h + 0.006), (0, -0.142, h - 0.03), 0.013, 0.0135), ((0, -0.128, h - 0.038), (0.012, 0.014, 0.012)), ((0, -0.08, h + 0.03), (0.062, 0.022, 0.012)), ((-0.052, -0.062, h - 0.018), (0.024, 0.026, 0.017)), ((0.052, -0.062, h - 0.018), (0.024, 0.026, 0.017)), ((-0.094, 0.015, h + 0.004), (0.013, 0.026, 0.042)), ((0.094, 0.015, h + 0.004), (0.013, 0.026, 0.042)), ((0, -0.074, h - 0.052), (0.034, 0.018, 0.01))], 'Skin', FACE, 0.0082, 3, 6500)
    m.ball((0, -0.045, h - 0.064), (0.042, 0.045, 0.018), 'Satin', '#3d1014', seg=16); m.box((0, -0.068, h - 0.06), (0.04, 0.014, 0.008), 'Shine', '#fffbe8', 0.003)
    eyes(m, h + 0.006, -0.078, 0.034, 0.0165, '#7a9a3a', shade(FACE, 0.86), 0.3)
    for s in (-1, 1): m.tube([(s * 0.004, -0.092, h - 0.047), (s * 0.026, -0.094, h - 0.049), (s * 0.05, -0.08, h - 0.062), (s * 0.068, -0.076, h - 0.052), (s * 0.074, -0.08, h - 0.036)], [0.005, 0.0085, 0.006, 0.004, 0.0015], 'Shine', '#1a1518', seg=8, smooth_path=4)  # a moustache with points
    m.ring((0.035, -0.102, h + 0.007), 0.0235, 0.0032, 'Gold', '#e0b040', rot=(84, 0, 8), seg=32); m.tube([(0.058, -0.097, h + 0.0), (0.082, -0.07, h - 0.06), (0.09, -0.06, h - 0.13), (0.075, -0.09, z(1.44))], 0.0016, 'Gold', '#e0b040', seg=6, smooth_path=5)
    m.tube([(-0.062, -0.09, h + 0.075), (-0.06, -0.092, h + 0.04), (-0.066, -0.081, h - 0.022)], [0.002, 0.0038, 0.002], 'Skin', '#b06a5a', seg=6, smooth_path=3)
    m.part = 'Jaw'
    m.blob([((0, -0.022, h - 0.088), (0.054, 0.058, 0.026)), ((0, -0.074, h - 0.1), (0.028, 0.024, 0.026)), ((-0.05, -0.003, h - 0.074), (0.019, 0.045, 0.024)), ((0.05, -0.003, h - 0.074), (0.019, 0.045, 0.024)), ((0, -0.083, h - 0.073), (0.028, 0.011, 0.0075))], 'Skin', FACE, 0.0082, 2, 2000)
    m.blob([((0, -0.092, h - 0.094), (0.02, 0.012, 0.016)), ((0, -0.1, h - 0.1), (0, -0.112, h - 0.165), 0.016, 0.003)], 'Shine', '#1a1518', 0.006, 2, 500)
    for n, s in (('L', 1), ('R', -1)):
        m.part = 'Brow' + n; m.tube([(s * 0.012, -0.108, h + 0.03), (s * 0.04, -0.108, h + 0.046), (s * 0.066, -0.094, h + 0.062), (s * 0.08, -0.084, h + 0.082)], [0.006, 0.0105, 0.007, 0.0015], 'Shine', '#1a1518', seg=8, smooth_path=4)
    return m, sk


def Cards():
    """His notes. The origin is where he holds them."""
    m = Model('Cards')
    for i in range(3): m.box((0.004 * i, -0.01 + 0.0035 * i, 0.03), (0.13, 0.002, 0.085), 'Paint', '#f5efdc', rot=(0, i * 3 - 3, 0))
    for i in range(4): m.box((0, -0.0125, 0.055 - i * 0.015), (0.09 - 0.02 * (i == 3), 0.0012, 0.004), 'Paint', '#43424a')
    return m


# ---------------------------------------------------------------- the staff

def Henchman():
    sk = bones(1.76, 0.2, 0.1)
    z = lambda v: v * 1.76 / 1.8
    h = z(1.71)
    m = Model('Henchman'); m.part = 'Soft'
    O, L = '#e8871e', '#1a1b20'
    suit = [((0, 0.012, z(1.36)), (0.19, 0.135, 0.17)), ((0, 0.0, z(1.18)), (0.172, 0.15, 0.17)), ((0, 0.0, z(1.03)), (0.172, 0.145, 0.12)), ((0, 0.02, z(1.46)), (0, 0.01, z(1.56)), 0.075, 0.068)]
    for n, s in (('L', 1), ('R', -1)):
        suit += [limb(sk, 'Arm' + n, 0.075, 0.062), (sk['Arm' + n][0] + Vector((-s * 0.02, 0, 0.0)), 0.082), limb(sk, 'Fore' + n, 0.06, 0.05, b=0.95), limb(sk, 'Leg' + n, 0.103, 0.08), ((s * 0.095, 0.04, z(0.94)), (0.095, 0.09, 0.1)), limb(sk, 'Shin' + n, 0.078, 0.066, b=0.85)]
    m.blob(suit, 'Suit', O, 0.0165, 4, 9000)
    for n, s in (('L', 1), ('R', -1)):
        a = sk['Foot' + n][0]
        m.blob([(a + Vector((0, 0.005, 0.13)), a, 0.07, 0.058), (a + Vector((0, 0.02, -0.035)), a + Vector((s * 0.004, -0.13, -0.045)), 0.052, 0.05), (a + Vector((s * 0.004, -0.145, -0.045)), (0.054, 0.068, 0.042))], 'Leather', L, 0.0125, 3, 1300)
        w, e = sk['Hand' + n][:2]; d = (w - sk['Fore' + n][0]).normalized()
        m.blob(hand_shapes(w, e - w, s, 1.15, 0.75), 'Leather', L, 0.0085, 2, 1500)
        m.part = 'Fore' + n; m.lathe([(0.05, -0.06), (0.058, -0.05), (0.056, 0.0), (0.048, 0.01)], 'Leather', L, tuple(w), rot=rot(d), seg=18); m.part = 'Soft'
    m.part = 'Hips'; m.lathe([(0.185, 0), (0.19, 0.004), (0.19, 0.055), (0.185, 0.06)], 'Leather', L, (0, 0.002, z(1.02)), seg=36, size=(1, 0.86, 1)); m.box((0, -0.162, z(1.02) + 0.03), (0.07, 0.018, 0.055), 'Gold', '#d8a93a', 0.006)
    for a in (-70, 75, 115, -120): q = math.radians(a - 90); m.box((math.cos(q) * 0.2, 0.002 + math.sin(q) * 0.175, z(1.02) + 0.015), (0.065, 0.045, 0.09), 'Leather', L, 0.009, rot=(0, 0, a))
    m.part = 'Chest'
    m.box((0, -0.128, z(1.4)), (0.13, 0.02, 0.05), 'Paint', '#f1ead6', 0.004, rot=(-8, 0, 0)); m.text('HI, I\'M STEVE', (0, -0.14, z(1.401)), 0.019, 'Paint', '#1b1c20', 0.001, rot=(82, 0, 0))
    for s in (-1, 1): m.tube([(s * 0.1, -0.135, z(1.13)), (s * 0.105, -0.142, z(1.3)), (s * 0.1, -0.09, z(1.47)), (s * 0.098, 0.03, z(1.53)), (s * 0.095, 0.135, z(1.42)), (s * 0.09, 0.14, z(1.12))], 0.017, 'Leather', L, seg=8, flat=0.35, smooth_path=4)
    m.box((0, 0.17, z(1.33)), (0.2, 0.06, 0.24), 'Paint', L, 0.02); m.cyl((0, 0.205, z(1.36)), 0.05, 0.01, 'Glow', '#ff4a30', rot=(90, 0, 0), seg=20)
    # The helmet: all you ever see of him.
    m.part = 'Head'
    m.ball((0, 0.008, h + 0.012), (0.137, 0.15, 0.15), 'Shine', '#eceef0', seg=36)
    m.lathe([(0.105, -0.13), (0.125, -0.115), (0.132, -0.07), (0.128, -0.05)], 'Shine', '#eceef0', (0, 0.008, h + 0.0), seg=36, size=(1, 1.08, 1), caps=False); m.ring((0, 0.008, h - 0.13), 0.104, 0.012, 'Leather', L, seg=32)
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=40, v_segments=28, radius=1); bmesh.ops.scale(bm, vec=(0.141, 0.156, 0.152), verts=bm.verts)
    for co, no in (((0, 0, 0.052), (0, 0.05, 1)), ((0, 0, -0.042), (0, 0.05, -1)), ((0, -0.028, 0), (0, 1, 0))): bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=co, plane_no=no, clear_outer=True)
    bmesh.ops.solidify(bm, geom=bm.faces[:] + bm.edges[:] + bm.verts[:], thickness=0.012); m.add(bm, 'Shine', '#0c0e14', move(0, 0.008, h + 0.012), smooth=50)
    m.box((0, 0.01, h + 0.16), (0.03, 0.22, 0.02), 'Paint', O, 0.006)
    for s in (-1, 1): m.cyl((s * 0.139, 0.01, h - 0.0), 0.036, 0.024, 'Paint', L, rot=(0, 90, 0), seg=20, bevel=0.004)
    m.tube([(0.142, 0.03, h + 0.0), (0.152, 0.04, h + 0.1), (0.15, 0.045, h + 0.2)], 0.004, 'Paint', L, seg=6)
    return m, sk


def Gun():
    """What the henchmen hold, with both hands. It points along -y from the right hand, at the origin."""
    m = Model('Gun')
    m.box((0, -0.06, 0.045), (0.05, 0.34, 0.075), 'Paint', '#23252c', 0.01); m.cyl((0, -0.32, 0.055), 0.016, 0.22, 'Steel', '#6d727c', rot=(90, 0, 0), seg=14); m.cyl((0, -0.4, 0.055), 0.024, 0.07, 'Paint', '#23252c', rot=(90, 0, 0), seg=16)
    m.box((0, 0.0, -0.025), (0.036, 0.05, 0.11), 'Paint', '#1a1b20', 0.01, rot=(12, 0, 0)); m.box((0, -0.12, -0.04), (0.034, 0.05, 0.15), 'Steel', '#4d5059', 0.008, rot=(-8, 0, 0)); m.box((0, 0.16, 0.035), (0.034, 0.14, 0.05), 'Paint', '#1a1b20', 0.012)
    m.box((0, -0.04, 0.098), (0.014, 0.1, 0.02), 'Paint', '#e8871e', 0.004)
    return m


# ---------------------------------------------------------------- animals

def Cat():
    """White, fluffy, unimpressed. It sits facing -y; Head and Tail turn by themselves: see LairView.cs."""
    m = Model('Cat'); W = '#f4f1ea'
    m.part = 'Body'
    m.blob([((0, 0.05, 0.11), (0.115, 0.15, 0.11)), ((0, -0.04, 0.17), (0.09, 0.085, 0.12)), ((-0.05, -0.1, 0.03), (0.035, 0.06, 0.03)), ((0.05, -0.1, 0.03), (0.035, 0.06, 0.03)), ((-0.045, -0.085, 0.1), (-0.05, -0.1, 0.03), 0.036, 0.03), ((0.045, -0.085, 0.1), (0.05, -0.1, 0.03), 0.036, 0.03), ((0, -0.075, 0.2), (0.065, 0.045, 0.07))], 'Fur', W, 0.011, 3, 3200, rough=0.014)
    m.ring((0, -0.045, 0.25), 0.062, 0.009, 'Gold', '#e0b040', rot=(-14, 0, 0), seg=28); m.box((0, -0.108, 0.232), (0.022, 0.006, 0.026), 'Jewel', '#c2203a', 0.003)
    m.part = 'Head'
    m.blob([((0, -0.055, 0.325), (0.083, 0.073, 0.07)), ((-0.055, -0.07, 0.305), (0.04, 0.035, 0.035)), ((0.055, -0.07, 0.305), (0.04, 0.035, 0.035)), ((-0.02, -0.118, 0.303), (0.022, 0.018, 0.017)), ((0.02, -0.118, 0.303), (0.022, 0.018, 0.017))], 'Fur', W, 0.008, 3, 2600, rough=0.008)
    for s in (-1, 1):
        m.lathe([(0.032, 0), (0.024, 0.03), (0.0, 0.062)], 'Fur', W, (s * 0.05, -0.05, 0.375), seg=14, rot=(0, s * 18, 0), size=(1, 0.5, 1)); m.lathe([(0.02, 0), (0.014, 0.022), (0.0, 0.045)], 'Fur', '#e9a7a0', (s * 0.05, -0.058, 0.377), seg=12, rot=(0, s * 18, 0), size=(1, 0.5, 1))
        m.ball((s * 0.031, -0.113, 0.333), (0.0155, 0.01, 0.0145), 'Shine', '#e8c93a', seg=16); m.ball((s * 0.031, -0.1215, 0.333), (0.0035, 0.004, 0.0115), 'Shine', '#101010', seg=10)
        m.box((s * 0.031, -0.121, 0.3445), (0.04, 0.012, 0.007), 'Fur', W, 0.003, rot=(0, -s * 16, 0))
        for k in (-1, 0, 1): m.tube([(s * 0.03, -0.13, 0.3), (s * 0.1, -0.13, 0.3 + k * 0.016)], 0.0008, 'Paint', '#ffffff', seg=4)
    m.ball((0, -0.137, 0.312), (0.008, 0.006, 0.006), 'Shine', '#d98080', seg=10)
    m.part = 'Tail'
    m.tube([(0.05, 0.16, 0.06), (0.14, 0.17, 0.05), (0.2, 0.08, 0.05), (0.19, -0.02, 0.05), (0.15, -0.08, 0.05)], [0.036, 0.046, 0.05, 0.044, 0.024], 'Fur', W, seg=14, smooth_path=5)
    return m


def Shark():
    """Swims along -y, with a laser on its head. Jaw and Tail turn about joints: see LairView.cs."""
    m = Model('Shark'); B, U = '#5d7486', '#d9e2e4'
    prof = [(0.0, -1.05), (0.12, -0.98), (0.24, -0.8), (0.33, -0.5), (0.37, -0.1), (0.33, 0.35), (0.22, 0.75), (0.12, 1.02)]
    def skin(bm_part, lo, hi, part):
        bm = bmesh.new(); n = 28; rings = []
        pts = [(r, y) for r, y in prof]
        fine = []
        for (r0, y0), (r1, y1) in zip(pts, pts[1:]):
            for k in range(4): t = k / 4; fine.append((r0 + (r1 - r0) * t, y0 + (y1 - y0) * t))
        fine.append(pts[-1])
        fine = [(r, y) for r, y in fine if lo - 1e-6 <= y <= hi + 1e-6]
        for r, y in fine: rings.append([bm.verts.new((math.cos(a) * max(r, 0.004) * 0.86, y, math.sin(a) * max(r, 0.004) * (1.0 if math.sin(a) > 0 else 0.86))) for a in (j * 2 * math.pi / n for j in range(n))])
        for a, b in zip(rings, rings[1:]):
            for j in range(n): bm.faces.new((a[j], a[(j + 1) % n], b[(j + 1) % n], b[j]))
        for r in (rings[0], rings[-1]): bm.faces.new(r)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        m.part = part; first = len(m.bins.get((part, 'Shine'), {'c': []})['c']); m.add(bm, 'Shine', B, smooth=70)
        b = m.bins[(part, 'Shine')]; i = 0
        for f in b['f']:
            c = sum((Vector(b['v'][v]) for v in f), Vector()) / len(f)
            for _ in f:
                if i >= first and c.z < -0.02 - 0.05 * (c.y > 0.3): b['c'][i] = (*rgb(U), 0.0)
                i += 1
    skin(None, -1.05, 0.75, 'Body'); skin(None, 0.75, 1.02, 'Tail')
    def fin(part, pts, thick, col, mat4): m.part = part; m.slab(pts, thick, 'Shine', col, mat4, thick * 0.4)
    side = lambda x, y, z: Matrix.Translation((x, y, z)) @ turn(90, 0, 90)
    fin('Body', [(-0.22, 0), (0.24, 0), (0.3, 0.12), (0.26, 0.4), (0.12, 0.3)], 0.04, B, side(-0.02, 0.05, 0.3)); fin('Tail', [(-0.1, -0.04), (0.02, -0.06), (0.24, -0.34), (0.26, -0.3), (0.14, 0.02), (0.38, 0.52), (0.3, 0.52), (-0.02, 0.1)], 0.035, B, side(-0.0175, 1.0, 0))
    for s in (-1, 1):
        m.part = 'Body'; m.slab([(0, -0.18), (0.42, 0.14), (0.44, 0.24), (0, 0.16)] if s > 0 else [(0, 0.16), (-0.44, 0.24), (-0.42, 0.14), (0, -0.18)], 0.03, 'Shine', B, at((s * 0.24, -0.25, -0.12), (0, s * 24, 0)), 0.01)
        m.ball((s * 0.19, -0.74, 0.1), 0.036, 'Shine', '#0b0b0d', seg=14); m.ball((s * 0.212, -0.76, 0.115), 0.009, 'Glow', '#ffffff', seg=8)
        m.box((s * 0.2, -0.73, 0.145), (0.03, 0.1, 0.02), 'Shine', shade(B, 0.8), 0.006, rot=(-18, 0, 0))
        for k in range(4): m.box((s * 0.295, -0.42 + k * 0.05, 0.02), (0.012, 0.012, 0.16), 'Paint', '#33424e', rot=(14, s * 6, 0))
    # A mouth that hangs open under the snout.
    m.part = 'Jaw'
    m.blob([((0, -0.62, -0.23), (0.2, 0.26, 0.05)), ((0, -0.45, -0.2), (0.22, 0.16, 0.07))], 'Shine', U, 0.022, 3, 900); m.ball((0, -0.62, -0.185), (0.165, 0.22, 0.02), 'Satin', '#8a2a35', seg=16)
    for k in range(11): a = math.pi * k / 10; m.cyl((math.cos(a) * 0.175, -0.62 - math.sin(a) * 0.235, -0.155), 0.021, 0.06, 'Shine', '#fffdf2', r2=0.001, seg=6)
    m.part = 'Body'
    m.ball((0, -0.62, -0.16), (0.18, 0.24, 0.03), 'Satin', '#5a1820', seg=16)
    for k in range(11): a = math.pi * k / 10; m.cyl((math.cos(a) * 0.17, -0.62 - math.sin(a) * 0.23, -0.185), 0.001, 0.055, 'Shine', '#fffdf2', r2=0.02, seg=6)
    m.ring((0, -0.5, 0.0), 0.325, 0.018, 'Leather', '#23252c', rot=(90, 0, 0), seg=32, sides=6); m.cyl((0, -0.6, 0.37), 0.05, 0.3, 'Steel', '#c8ccd6', rot=(90, 0, 0), seg=20, bevel=0.008); m.cyl((0, -0.755, 0.37), 0.034, 0.02, 'Glow', '#ff3a30', rot=(90, 0, 0), seg=18); m.box((0, -0.55, 0.325), (0.07, 0.12, 0.05), 'Paint', '#23252c', 0.01)
    return m


CAST = dict(Hero=Hero, Villain=Villain, Henchman=Henchman)
THINGS = dict(Shades=Shades, Cards=Cards, Gun=Gun, Cat=Cat, Shark=Shark)
