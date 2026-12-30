"""The farmer and the alien as the game had them before one of these was picked."""
from sculpt import *
from clothes import limbs

DENIM, BOOT = I('denim'), I('leather')
HIDE_ALIEN, HIDE_DARK, SUIT, CHROME = I('hide'), I('hidedark'), I('suit'), I('hull')


def farmer():
    """Wiry, with a belly, and a face that has seen some weather. Everything a comic would draw a line round is a piece of its own."""
    p = Piece('Farmer')
    denim, shirt, straw, grey, skin, nose = DENIM, '#ffffff', I('hay'), I('stone'), I('skin'), I('blush')

    # ---- torso
    p.part = 'Torso'
    trunk = [((0, 0.0, 0.0), (0.172, 0.12, 0.134)), ((0, 0.11, 0.050), (0.188, 0.15, 0.172)), ((0, 0.30, 0.012), (0.186, 0.16, 0.134)), ((0, 0.40, 0.0), (0.165, 0.10, 0.10)), ((0.12, 0.42, 0), (0.210, 0.43, 0), 0.088, 0.082), ((-0.12, 0.42, 0), (-0.210, 0.43, 0), 0.088, 0.082), ((0, 0.42, 0), (0, 0.54, 0.005), 0.070, 0.055)]
    p.soft(trunk, 'Check', shirt, voxel=0.0145, faces=1500)
    p.soft([((0, -0.01, 0.0), (0.184, 0.13, 0.146)), ((0, 0.10, 0.052), (0.195, 0.13, 0.180))], 'Cloth', denim, voxel=0.016, faces=800)
    def bib(x, y, out=0.012):
        t = 1 - ((x / 0.190) ** 2)
        return Vector((x, y, 0.012 + (0.138 + 0.036 * max(0, 1 - abs(y - 0.17) / 0.14)) * math.sqrt(max(0.05, t)) + out))
    def patch(x0, x1, y0, y1, col, out, nx=8, ny=6, thick=0.010):
        front = [G(*bib(x0 + (x1 - x0) * i / nx, y0 + (y1 - y0) * j / ny, out)) for j in range(ny + 1) for i in range(nx + 1)]; back = [G(*bib(x0 + (x1 - x0) * i / nx, y0 + (y1 - y0) * j / ny, out - thick)) for j in range(ny + 1) for i in range(nx + 1)]
        n, w = len(front), nx + 1; faces = [(j * w + i + w, j * w + i + w + 1, j * w + i + 1, j * w + i) for j in range(ny) for i in range(nx)]
        ring = [i for i in range(w)] + [j * w + nx for j in range(1, ny + 1)] + [ny * w + i for i in range(nx - 1, -1, -1)] + [j * w for j in range(ny - 1, 0, -1)]
        p.mesh(front + back, faces + [(ring[k], ring[(k + 1) % len(ring)], ring[(k + 1) % len(ring)] + n, ring[k] + n) for k in range(len(ring))], 'Cloth', col, smooth=60)
    patch(-0.118, 0.118, 0.17, 0.385, denim, 0.016); patch(-0.062, 0.062, 0.235, 0.335, I('blue'), 0.026, 4, 3); patch(-0.066, 0.066, 0.318, 0.345, denim, 0.034, 4, 1)
    p.tube([G(0.030, 0.33, 0.175), G(0.034, 0.385, 0.182)], 0.010, 'Paint', I('gold'), seg=6)  # a pencil
    for s in (-1, 1):
        p.tube([G(0.092 * s, 0.355, 0.150), G(0.098 * s, 0.445, 0.112), G(0.102 * s, 0.516, 0.02), G(0.092 * s, 0.478, -0.092), G(0.05 * s, 0.32, -0.143), G(0.02 * s, 0.15, -0.142)], 0.027, 'Cloth', denim, seg=8, flat=0.38, smooth_path=4)
        p.ball(G(0.092 * s, 0.362, 0.166), (0.021, 0.012, 0.021), 'Metal', I('gold'), seg=12)
    p.soft([((0, 0.508, 0.012), (0.088, 0.034, 0.082)), ((0, 0.480, 0.070), (0.055, 0.040, 0.030)), ((0, 0.440, 0.105), (0.030, 0.038, 0.018))], 'Cloth', I('red'), voxel=0.010, faces=420)  # neckerchief
    p.soft([((0.02, 0.520, -0.080), (0.085, 0.500, -0.115), 0.020, 0.010), ((-0.02, 0.520, -0.080), (-0.080, 0.485, -0.120), 0.020, 0.010), ((0, 0.518, -0.080), 0.024)], 'Cloth', I('red'), voxel=0.008, faces=180)  # and its knot

    # ---- head
    p.part = 'Head'
    p.soft([((0, 0.118, -0.005), (0.090, 0.112, 0.104)), ((0, 0.055, 0.030), (0.070, 0.066, 0.076)), ((0, 0.006, 0.058), (0.044, 0.032, 0.040)), ((0, -0.05, -0.012), (0, 0.05, -0.008), 0.056, 0.060),
            ((0.054, 0.072, 0.070), (0.027, 0.024, 0.026)), ((-0.054, 0.072, 0.070), (0.027, 0.024, 0.026)), ((0.045, 0.136, 0.082), (0.030, 0.014, 0.022)), ((-0.045, 0.136, 0.082), (0.030, 0.014, 0.022))], 'Skin', skin, voxel=0.0075, faces=1500)
    p.soft([((0, 0.105, 0.098), (0, 0.082, 0.128), 0.015, 0.025), ((0.018, 0.070, 0.114), 0.014), ((-0.018, 0.070, 0.114), 0.014)], 'Skin', nose, voxel=0.006, faces=320)
    for s in (-1, 1):
        p.soft([((0.094 * s, 0.092, -0.006), (0.012, 0.038, 0.024)), ((0.096 * s, 0.062, 0.000), (0.010, 0.014, 0.012))], 'Skin', nose, voxel=0.006, faces=160)
        p.ball(G(0.036 * s, 0.110, 0.084), (0.0205, 0.0165, 0.0185), 'Plain', I('white'), seg=14, gloss=0.1); p.ball(G(0.030 * s, 0.109, 0.1010), (0.0078, 0.005, 0.0088), 'Plain', I('eye'), seg=10, gloss=0.1)
        p.soft([((0.010 * s, 0.138, 0.106), (0.040 * s, 0.149, 0.100), 0.013, 0.015), ((0.040 * s, 0.149, 0.100), (0.070 * s, 0.136, 0.074), 0.014, 0.007)], 'Hay', grey, voxel=0.005, faces=170)
        p.soft([((0.006 * s, 0.050, 0.114), (0.036 * s, 0.040, 0.104), 0.0165, 0.0165), ((0.036 * s, 0.040, 0.104), (0.062 * s, 0.006, 0.082), 0.016, 0.008), ((0.062 * s, 0.006, 0.082), (0.066 * s, -0.018, 0.072), 0.008, 0.003)], 'Hay', grey, voxel=0.005, faces=300)  # moustache
        p.soft([((0.082 * s, 0.125, 0.014), (0.080 * s, 0.040, 0.030), 0.016, 0.011), ((0.080 * s, 0.150, -0.02), (0.018, 0.035, 0.036))], 'Hay', grey, voxel=0.007, faces=200)
    p.soft([((0, 0.085, -0.062), (0.084, 0.070, 0.054)), ((0.03, 0.022, -0.080), (0.030, 0.026, 0.022)), ((-0.03, 0.018, -0.078), (0.028, 0.026, 0.022))], 'Hay', grey, voxel=0.010, faces=300)
    p.tube([G(0.030, 0.020, 0.100), G(0.058, 0.010, 0.128), G(0.086, 0.004, 0.158)], [0.0035, 0.0035, 0.0030], 'Hay', I('straw'), seg=5)  # a straw between his teeth
    # the hat: straw, with a brim that has been sat on
    bent = lambda a, t: 1 + (0.060 * math.sin(a * 2 + 1.2) + 0.022 * math.sin(a * 5 + 0.4) + 0.012 * math.sin(a * 13)) * (t < 0.4)
    p.lathe([(0.226, -0.022), (0.230, -0.012), (0.220, -0.004), (0.170, 0.014), (0.120, 0.022), (0.106, 0.036), (0.101, 0.082), (0.088, 0.116), (0.066, 0.132), (0.045, 0.122), (0.0, 0.116)], 'Hay', straw, c=G(0, 0.168, -0.012), rot=(-9, 0, 0), seg=40, caps=False, wave=bent)
    p.lathe([(0.100, 0.014), (0.165, 0.004), (0.226, -0.022)], 'Hay', I('wood'), c=G(0, 0.168, -0.012), rot=(-9, 0, 0), seg=40, caps=False, wave=lambda a, t: bent(a, 0.4 if t < 0.3 else 0.0))
    p.lathe([(0.1160, 0.021), (0.1120, 0.044), (0.1075, 0.056)], 'Team', '#ffffff', c=G(0, 0.168, -0.012), rot=(-9, 0, 0), seg=40, caps=False)

    limbs(p, {
        'UpperArm': ([((0, 0, -0.005), (0, 0, FARMER['upper']), 0.077, 0.062), ((0, -0.010, 0.13), (0.062, 0.070, 0.085))], 'Check', shirt, dict(voxel=0.0115, faces=420)),
        'Forearm': ([((0, 0, 0.09), (0, 0, FARMER['fore']), 0.044, 0.032), ((0, 0.003, 0.12), (0.048, 0.049, 0.07))], 'Skin', skin, dict(voxel=0.010, faces=360)),
        'Thigh': ([((0, 0, 0), (0, 0, FARMER['thigh']), 0.108, 0.080), ((0, -0.012, 0.12), (0.100, 0.104, 0.13))], 'Cloth', denim, dict(voxel=0.015, faces=420)),
        'Shin': ([((0, 0, 0), (0, 0, FARMER['shin'] - 0.06), 0.080, 0.078), ((0, -0.016, 0.13), (0.066, 0.068, 0.11))], 'Cloth', denim, dict(voxel=0.013, faces=420)),
    })
    p.part = 'Forearm'
    p.soft([((0, 0, 0), (0, 0, 0.075), 0.062, 0.060)], 'Check', shirt, voxel=0.011, faces=240); p.ring(G(0, 0, 0.086), 0.052, 0.014, 'Cloth', I('white'), seg=20, sides=8, rot=(90, 0, 0))
    p.ring(G(0, 0, FARMER['fore'] - 0.028), 0.0325, 0.0075, 'Cloth', I('leather'), seg=16, sides=6, rot=(90, 0, 0)); p.ball(G(0, 0.0385, FARMER['fore'] - 0.028), (0.015, 0.015, 0.007), 'Metal', I('gold'), seg=12)  # a watch
    p.part = 'Thigh'
    p.soft([((0.055, -0.080, 0.05), (0.045, 0.030, 0.055))], 'Cloth', I('blue'), voxel=0.012, faces=140)  # a back pocket
    p.part = 'Shin'
    p.ring(G(0, 0, FARMER['shin'] - 0.062), 0.080, 0.018, 'Cloth', I('stone'), seg=20, sides=8, rot=(90, 0, 0))
    p.soft([((0, 0.066, 0.02), (0.046, 0.022, 0.055))], 'Cloth', I('red'), voxel=0.010, faces=160)  # a patch on the knee
    p.part = 'Foot'  # from the ankle: +z ahead, +y up
    p.soft([((0, 0.05, -0.015), (0, -0.02, -0.01), 0.055, 0.058), ((0, -0.035, 0.0), (0, -0.050, 0.12), 0.054, 0.054), ((0, -0.048, 0.140), (0.057, 0.042, 0.050))], 'Cloth', BOOT, voxel=0.0115, faces=460, gloss=0.35)
    p.soft([((0, -0.084, -0.02), (0.056, 0.016, 0.046)), ((0, -0.084, 0.08), (0.060, 0.015, 0.106))], 'Plain', I('eye'), voxel=0.010, faces=180)
    for i in range(3): p.tube([G(-0.022, 0.012 - 0.016 * i, 0.050 + 0.018 * i), G(0.022, 0.012 - 0.016 * i, 0.050 + 0.018 * i)], 0.005, 'Cloth', I('cream'), seg=5)  # laces
    # where on the cloth a spot is, in metres, which the shader's checks go by; the same on both sides, so that there's no seam
    for (part, mat), b in p.bins.items():
        if mat == 'Check':
            for k, i in enumerate(i for f in b['f'] for i in f):
                x, y, z = -b['v'][i][0], b['v'][i][2], -b['v'][i][1]
                b['uv'][k] = (abs(math.atan2(x, z)) * 0.17, y) if part == 'Torso' else (abs(math.atan2(x, y)) * 0.06, z)
    p.part = 'Body'
    return p


def alien():
    """Something from the cover of a very old magazine: all skull and eyes, in a purple suit with a high collar. Gauntlets, boots and belt are in the player's colour."""
    p = Piece('Alien')
    skin, dark, suit, chrome, deep = HIDE_ALIEN, HIDE_DARK, SUIT, CHROME, I('hullshade')
    glow = lambda p, pts, r=0.0045: p.tube([G(*q) for q in pts], r, 'Glow', '#ff00ff', seg=5, smooth_path=3, caps=False)  # this pink is what the shader swaps for the player's own colour
    own = lambda shapes, **k: p.soft(shapes, 'Team', '#ffffff', **k)

    p.part = 'Torso'
    p.soft([((0, 0.0, 0.0), (0.122, 0.10, 0.096)), ((0, 0.14, 0.0), (0.090, 0.14, 0.076)), ((0, 0.33, 0.004), (0.152, 0.15, 0.112)), ((0, 0.42, -0.01), (0.124, 0.08, 0.088)), ((0.09, 0.455, -0.005), (0.18, 0.465, -0.005), 0.062, 0.058), ((-0.09, 0.455, -0.005), (-0.18, 0.465, -0.005), 0.062, 0.058)], 'Cloth', suit, voxel=0.0125, faces=1500, gloss=0.45)
    p.soft([((0, 0.46, -0.012), (0, 0.63, 0.012), 0.044, 0.039)], 'Skin', skin, voxel=0.010, faces=220)
    # the collar: high behind, open in front
    n = 28; tall = lambda a: 0.075 + 0.135 * (0.5 - 0.5 * math.cos(a)) ** 1.5
    rim = [2 * math.pi * (0.11 + 0.78 * i / n) for i in range(n + 1)]; one = []
    for off in (0.0, 0.010):
        for t in (0.0, 0.5, 1.0): one += [G(math.sin(a) * (0.088 + off + 0.058 * t * t + 0.02 * t), 0.475 + tall(a) * t, -0.012 + math.cos(a) * (0.080 + off + 0.066 * t * t + 0.02 * t)) for a in rim]
    w = n + 1; faces = [(j * w + i, j * w + i + 1, j * w + w + i + 1, j * w + w + i) for j in (0, 1) for i in range(n)]
    p.mesh(one[:3 * w], faces + [f[::-1] for f in faces], 'Cloth', I('gold'), smooth=80)
    p.mesh(one[3 * w:], faces + [f[::-1] for f in faces], 'Cloth', suit, smooth=80)
    p.tube([one[2 * w + i].lerp(one[5 * w + i], 0.5) for i in range(w)], 0.0085, 'Metal', I('gold'), seg=6)
    # breastplate, with a lamp in it
    def front(x, y, out=0.0): return G(x, y, 0.004 + 0.112 * math.sqrt(max(0.04, 1 - (x / 0.165) ** 2 - ((y - 0.33) / 0.185) ** 2)) + out)
    for col, k, out, kind in ((I('gold'), 1.0, 0.010, 'Cloth'), (suit, 0.80, 0.017, 'Cloth')):
        shape = [(-0.118, 0.425), (0.0, 0.400), (0.118, 0.425), (0.085, 0.310), (0.0, 0.205), (-0.085, 0.310)]; cy = 0.335; pts, m = [], 6
        edge = [((a[0] + (b[0] - a[0]) * i / m) * k, cy + (a[1] + (b[1] - a[1]) * i / m - cy) * k) for a, b in zip(shape, shape[1:] + shape[:1]) for i in range(m)]
        rows = [[front(x * r, cy + (y - cy) * r, out if r < 1 else out - 0.012) for x, y in edge] for r in (0.35, 0.70, 0.985, 1.0)]; e = len(edge); vs = [front(0, cy, out)] + [v for row in rows for v in row]
        fs = [(0, 1 + i, 1 + (i + 1) % e) for i in range(e)] + [(1 + j * e + i, 1 + j * e + e + i, 1 + j * e + e + (i + 1) % e, 1 + j * e + (i + 1) % e) for j in range(3) for i in range(e)]
        p.mesh(vs, fs + [f[::-1] for f in fs], kind, col, smooth=50)
    p.lathe([(0.0, 0.014), (0.022, 0.011), (0.032, 0.0)], 'Glow', '#ff00ff', c=G(0, 0.345, 0.128), rot=(90, 0, 0), seg=20, caps=False); p.ring(G(0, 0.345, 0.128), 0.036, 0.009, 'Metal', I('gold'), rot=(90, 0, 0), seg=22, sides=8)
    for s in (-1, 1):
        # shoulders that stick out, in the player's colour, and hoses from the back
        p.lathe([(0.100, -0.012), (0.106, 0.000), (0.098, 0.020), (0.070, 0.044), (0.035, 0.056), (0.0, 0.060)], 'Team', '#ffffff', c=G(0.190 * s, 0.478, -0.005), rot=(0, 24 * s, 0), seg=26, caps=False)
        p.lathe([(0.0, -0.010), (0.100, -0.012)], 'Cloth', suit, c=G(0.190 * s, 0.478, -0.005), rot=(0, 24 * s, 0), seg=26, caps=False)
        p.tube([G(0.055 * s, 0.215, 0.080), G(0.120 * s, 0.200, 0.060), G(0.140 * s, 0.240, -0.030), G(0.085 * s, 0.320, -0.110)], 0.014, 'Metal', I('steel'), seg=8, smooth_path=4)
        p.ring(G(0.128 * s, 0.205, 0.040), 0.016, 0.006, 'Metal', I('gold'), seg=12, sides=5, rot=(0, 0, 60 * s))
    p.soft([((0, 0.32, -0.115), (0.075, 0.095, 0.040))], 'Metal', deep, voxel=0.012, faces=260); glow(p, [(-0.035, 0.36, -0.156), (0.035, 0.36, -0.156)], 0.007); glow(p, [(-0.035, 0.33, -0.156), (0.035, 0.33, -0.156)], 0.007)
    p.lathe([(0.112, -0.026), (0.128, -0.020), (0.128, 0.020), (0.112, 0.026)], 'Team', '#ffffff', c=G(0, 0.02, 0.0), seg=28, caps=False, wave=lambda a, t: 1 - 0.16 * abs(math.sin(a)) ** 2)
    p.lathe([(0.0, 0.014), (0.030, 0.012), (0.038, 0.0)], 'Metal', I('gold'), c=G(0, 0.02, 0.108), rot=(90, 0, 0), seg=6, caps=False)
    for s in (-1, 1): p.box(G(0.085 * s, 0.012, 0.088), (0.042, 0.026, 0.055), 'Metal', I('gold'), bevel=0.008, rot=(0, 0, -32 * s))

    p.part = 'Head'
    p.soft([((0, 0.270, -0.035), (0.186, 0.170, 0.205)), ((0.070, 0.330, -0.020), (0.110, 0.095, 0.150)), ((-0.070, 0.330, -0.020), (0.110, 0.095, 0.150)), ((0, 0.185, 0.030), (0.142, 0.125, 0.128)), ((0, 0.078, 0.058), (0.070, 0.082, 0.074)), ((0, 0.014, 0.082), (0.034, 0.030, 0.034)), ((0, -0.02, 0.0), (0, 0.10, 0.0), 0.040, 0.050),
            ((0.066, 0.104, 0.092), (0.034, 0.022, 0.032)), ((-0.066, 0.104, 0.092), (0.034, 0.022, 0.032)), ((0.030, 0.246, 0.140), (0.105, 0.272, 0.112), 0.022, 0.018), ((-0.030, 0.246, 0.140), (-0.105, 0.272, 0.112), 0.022, 0.018)], 'Skin', skin, voxel=0.0095, faces=2400)
    for s in (-1, 1):
        turn = (14, 30 * s, -34 * s); mid = Vector((0.074 * s, 0.178, 0.118))
        p.ball(G(*mid), (0.087, 0.036, 0.060), 'Skin', dark, seg=26, rot=turn); p.ball(G(*(mid + Vector((0.006 * s, 0, 0.012)))), (0.078, 0.036, 0.052), 'Glass', I('eye'), seg=26, rot=turn, gloss=0.1)
        p.ball(G(*(mid + Vector((-0.004 + 0.018 * s, 0.024, 0.046)))), (0.020, 0.006, 0.011), 'Plain', I('white'), seg=12, rot=turn, gloss=0.1)
        p.ball(G(0.011 * s, 0.079, 0.1325), (0.0045, 0.005, 0.0085), 'Plain', I('eye'), seg=8)
    skull = p.bins[('Head', 'Skin')]; tree = BVHTree.FromPolygons(skull['v'], skull['f']); mid = G(0, 0.27, -0.035)
    for s in (-1, 1):  # spots, where the skull happens to be
        for x, y, z, r in ((0.120, 0.375, 0.070, 0.024), (0.150, 0.330, 0.050, 0.014), (0.085, 0.420, 0.040, 0.013), (0.165, 0.290, -0.03, 0.019), (0.120, 0.400, -0.06, 0.026), (0.070, 0.430, -0.09, 0.015), (0.10, 0.36, -0.18, 0.022), (0.15, 0.30, -0.13, 0.013)):
            way = (G(x * s, y, z) - mid).normalized(); q, n, _, _ = tree.ray_cast(mid + way * 0.6, -way)
            if q: p.ball(q, (r, r * 0.8, 0.0045), 'Skin', dark, seg=14, rot=tuple(math.degrees(a) for a in n.to_track_quat('Z', 'Y').to_euler()))
    p.tube([G(-0.036, 0.034, 0.108), G(-0.016, 0.036, 0.117), G(0, 0.034, 0.119), G(0.016, 0.036, 0.117), G(0.036, 0.034, 0.108)], [0.002, 0.0045, 0.0045, 0.0045, 0.002], 'Plain', I('eye'), seg=6, smooth_path=2)

    limbs(p, {
        'UpperArm': ([((0, 0, -0.005), (0, 0, ALIEN['upper']), 0.050, 0.036), ((0, -0.006, 0.13), (0.045, 0.048, 0.09))], 'Cloth', suit, dict(voxel=0.0095, faces=420, gloss=0.45)),
        'Forearm': ([((0, 0, 0), (0, 0, ALIEN['fore'] - 0.10), 0.038, 0.030)], 'Cloth', suit, dict(voxel=0.0085, faces=260, gloss=0.45)),
        'Thigh': ([((0, 0, 0), (0, 0, ALIEN['thigh']), 0.078, 0.048), ((0, -0.006, 0.15), (0.072, 0.078, 0.15))], 'Cloth', suit, dict(voxel=0.012, faces=460, gloss=0.45)),
        'Shin': ([((0, 0, 0), (0, 0, 0.24), 0.049, 0.044)], 'Cloth', suit, dict(voxel=0.010, faces=260, gloss=0.45)),
    })
    p.part = 'UpperArm'
    for z in (0.17, 0.205): p.ring(G(0, 0, z), 0.047 - 0.03 * (z - 0.17), 0.007, 'Metal', I('gold'), seg=18, sides=6, rot=(90, 0, 0))
    p.part = 'Forearm'  # a gauntlet that opens towards the elbow
    f = ALIEN['fore']; p.lathe([(0.074, 0.115), (0.078, 0.122), (0.062, 0.17), (0.046, 0.25), (0.036, f - 0.045), (0.038, f - 0.012), (0.030, f - 0.004)], 'Team', '#ffffff', c=G(0, 0, 0), rot=(90, 0, 0), seg=24, caps=False)
    p.lathe([(0.034, 0.150), (0.074, 0.115)], 'Plain', I('eye'), c=G(0, 0, 0), rot=(90, 0, 0), seg=24, caps=False); p.ring(G(0, 0, 0.120), 0.076, 0.0075, 'Metal', I('gold'), seg=26, sides=6, rot=(90, 0, 0)); p.ring(G(0, 0, f - 0.030), 0.037, 0.0075, 'Metal', I('gold'), seg=20, sides=6, rot=(90, 0, 0))
    p.part = 'Thigh'; glow(p, [(0.073, 0.0, 0.05), (0.079, 0.0, 0.2), (0.053, 0.0, 0.48)], 0.006)
    p.part = 'Shin'  # boots to the knee
    k = ALIEN['shin']; p.lathe([(0.070, 0.165), (0.074, 0.173), (0.060, 0.23), (0.050, 0.34), (0.040, 0.47), (0.044, k + 0.01)], 'Team', '#ffffff', c=G(0, 0, 0), rot=(90, 0, 0), seg=24, caps=False)
    p.lathe([(0.040, 0.19), (0.070, 0.165)], 'Plain', I('eye'), c=G(0, 0, 0), rot=(90, 0, 0), seg=24, caps=False); p.ring(G(0, 0, 0.171), 0.072, 0.0075, 'Metal', I('gold'), seg=26, sides=6, rot=(90, 0, 0)); p.soft([((0, 0.026, 0.0), (0.042, 0.036, 0.058))], 'Metal', I('gold'), voxel=0.009, faces=140)
    p.part = 'Foot'
    own([((0, 0.03, -0.01), (0, -0.02, 0.0), 0.040, 0.042), ((0, -0.03, -0.02), (0, -0.056, 0.13), 0.042, 0.038)] + [((0.020 * i, -0.056, 0.12), (0.058 * i, -0.070, 0.250 - 0.02 * abs(i)), 0.030, 0.024) for i in (-1, 0, 1)], voxel=0.0085, faces=620, gloss=0.45)
    p.soft([((0, -0.088, -0.02), (0.040, 0.012, 0.040)), ((0, -0.088, 0.09), (0.052, 0.011, 0.10))], 'Plain', I('eye'), voxel=0.009, faces=160)
    # the ray, on the right wrist: its own part
    p.part = 'Emitter'; h = 0.066
    p.lathe([(0.0, f - 0.235), (0.020, f - 0.230), (0.026, f - 0.200), (0.026, f - 0.110), (0.018, f - 0.095), (0.018, f - 0.045), (0.034, f - 0.020), (0.036, f - 0.008), (0.020, f - 0.012), (0.0, f - 0.012)], 'Metal', chrome, c=G(0, h, 0), rot=(90, 0, 0), seg=20, caps=False)
    p.soft([((0, 0.040, f - 0.20), (0, 0.040, f - 0.12), 0.016, 0.016)], 'Metal', deep, voxel=0.006, faces=120)
    for i in range(3):
        p.ring(G(0, h, f - 0.085 + i * 0.017), 0.024 + 0.003 * i, 0.0052, 'Glow', '#ff00ff', rot=(90, 0, 0), seg=18, sides=6)
    p.ball(G(0, h, f - 0.006), 0.017, 'Glow', '#ff00ff', seg=12)
    p.tube([G(0, h + 0.026, f - 0.17), G(0, h + 0.060, f - 0.18)], [0.006, 0.003], 'Metal', I('gold'), seg=6); p.ball(G(0, h + 0.062, f - 0.18), 0.010, 'Glow', '#ff5a3c', seg=10)
    p.part = 'Body'
    return p
