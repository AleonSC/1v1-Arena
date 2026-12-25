"""The ship. y = 0 is the ground once it has landed; people walk about under it. Leg is one of three: TakenLook.cs puts the others round it
and folds them away in flight. The pilot at the top is only there while it flies."""
from people import *
from farm import plank, beam, face

RIM, BELLY = 3.35, 2.42


def ship():
    p = Piece('Ship'); p.part = 'Hull'
    steel = lambda v: mix('#9aa6b0', '#66717c', 0.35 + 0.8 * rough(v, 0.8, 3))
    dark = '#3a424b'
    n = 72
    p.lathe([(0.62, BELLY), (0.95, BELLY - 0.02), (1.05, BELLY + 0.02), (1.7, BELLY + 0.14), (2.3, BELLY + 0.30)], 'Hull', dark, seg=n, caps=False)
    p.lathe([(2.3, BELLY + 0.30), (2.36, BELLY + 0.36), (2.50, BELLY + 0.38), (2.56, BELLY + 0.34), (3.15, BELLY + 0.52), (3.30, BELLY + 0.60), (RIM, BELLY + 0.68)], 'Hull', steel, seg=n, caps=False)
    p.lathe([(RIM, BELLY + 0.80), (3.30, BELLY + 0.88), (3.1, BELLY + 0.95), (2.4, BELLY + 1.17), (2.34, BELLY + 1.17), (2.30, BELLY + 1.21), (1.75, BELLY + 1.42), (1.42, BELLY + 1.52)], 'Hull', steel, seg=n, caps=False)
    p.lathe([(1.42, BELLY + 1.52), (1.42, BELLY + 1.60), (1.33, BELLY + 1.63), (1.24, BELLY + 1.60), (1.2, BELLY + 1.40), (0.0, BELLY + 1.40)], 'Hull', dark, seg=n, caps=False)
    p.lathe([(RIM, BELLY + 0.68), (3.22, BELLY + 0.70), (3.22, BELLY + 0.78), (RIM, BELLY + 0.80)], 'Plain', '#101316', seg=n, caps=False)
    # plates: seams and rivets, darker panels, vents
    for i in range(24):
        a = 2 * math.pi * i / 24
        c, s = math.cos(a), math.sin(a)
        for r0, z0, r1, z1 in ((3.1, 0.957, 2.42, 1.172), (2.28, 1.222, 1.46, 1.512), (2.6, 0.352, 3.14, 0.516)):
            q = Vector((-s, c, 0)) * 0.006
            up = Vector((0, 0, 0.004 if z0 > 0.6 else -0.004))
            u, w = Vector((c * r0, s * r0, BELLY + z0)) + up, Vector((c * r1, s * r1, BELLY + z1)) + up
            f = [u - q, u + q, w + q, w - q]
            p.mesh(f, [(0, 1, 2, 3), (3, 2, 1, 0)], 'Plain', '#20262b', smooth=1)
        if i % 3 == 0:
            p.box(Vector((c * 2.75, s * 2.75, BELLY + 1.075)), (0.34, 0.30, 0.03), 'Hull', '#7b8792', bevel=0.012, seg=1, rot=(0, 17.4, math.degrees(a)))
        if i % 3 == 1:
            for k in range(4):
                p.box(Vector((c * (1.65 + k * 0.10), s * (1.65 + k * 0.10), BELLY + 1.455 - k * 0.037)), (0.045, 0.34, 0.02), 'Plain', '#14181c', rot=(0, 20.5, math.degrees(a)))
        if i % 2 == 0:
            p.ball(Vector((c * 3.0, s * 3.0, BELLY + 0.985)), 0.018, 'Hull', '#cfd8df', seg=6)
    # its belly: a ring of ribs, and what a leg folds into
    for i in range(36):
        a = 2 * math.pi * i / 36
        p.box(Vector((math.cos(a) * 1.45, math.sin(a) * 1.45, BELLY + 0.075)), (0.62, 0.035, 0.05), 'Hull', '#59636e', rot=(0, -11.5, math.degrees(a)))
    for i in range(3):
        a = math.pi / 2 + math.radians(60 + 120 * i) * -1 - math.pi  # game yaw 60, 180, 300 as seen here
        d = G(math.sin(math.radians(60 + 120 * i)), 0, math.cos(math.radians(60 + 120 * i)))
        p.box(d * 2.02 + Vector((0, 0, BELLY + 0.235)), (0.75, 0.30, 0.05), 'Plain', '#15191d', rot=(0, -14, math.degrees(math.atan2(d.y, d.x))))
    # around the dome's foot: glowing slots
    for i in range(18):
        a = 2 * math.pi * i / 18
        p.box(Vector((math.cos(a) * 1.425, math.sin(a) * 1.425, BELLY + 1.56)), (0.02, 0.20, 0.028), 'Glow', '#ff00ff', rot=(0, 0, math.degrees(a)))
    # the wiring behind its open hatch, for whoever knows an engine
    p.part = 'Pod'
    c = G(0, BELLY - 0.02, 0.98)
    p.box(c + Vector((0, 0, -0.02)), (0.62, 0.42, 0.06), 'Plain', '#101316', bevel=0.01)
    p.box(c + Vector((0, -0.23, -0.24)), (0.60, 0.025, 0.46), 'Hull', '#8b97a2', bevel=0.01, rot=(-24, 0, 0))
    p.box(c + Vector((0, 0.02, -0.20)), (0.40, 0.26, 0.32), 'Hull', '#4b555f', bevel=0.03)
    for i in range(6):
        p.box(c + Vector((-0.13 + 0.13 * (i % 3), -0.115, -0.12 - 0.10 * (i // 3))), (0.08, 0.01, 0.05), 'Glow', ('#ff5a3c', '#ffd23c', '#4cff8a')[i % 3])
    for i in range(7):
        x, col = -0.17 + i * 0.057, ('#b8332a', '#2f6fb0', '#c9a22e', '#3f8f4f', '#d8d8d0', '#7a3f9a', '#b8332a')[i]
        l = 0.30 + 0.22 * chance(i, 3)
        p.tube([c + Vector((x, -0.02 + 0.05 * chance(i, 1), -0.34)), c + Vector((x * 1.2, -0.08, -0.34 - l * 0.5)), c + Vector((x * 0.9 + 0.05 * (chance(i, 2) - 0.5), -0.02, -0.34 - l))], 0.009, 'Plain', col, seg=5, smooth_path=3); p.box(c + Vector((x * 0.9 + 0.05 * (chance(i, 2) - 0.5), -0.02, -0.35 - l)), (0.02, 0.02, 0.03), 'Metal', '#c9a45a')
    # what turns: lights round the rim
    p.part = 'Ring'
    p.lathe([(3.225, BELLY + 0.70), (3.36, BELLY + 0.695), (3.40, BELLY + 0.74), (3.36, BELLY + 0.785), (3.225, BELLY + 0.78)], 'Hull', '#4b555f', seg=n, caps=False)
    for i in range(24):
        a = 2 * math.pi * i / 24
        p.ball(Vector((math.cos(a) * 3.39, math.sin(a) * 3.39, BELLY + 0.74)), (0.055, 0.075, 0.042), 'Glow', '#ff00ff' if i % 2 else '#fff0c8', seg=10, rot=(0, 0, math.degrees(a)))
    # the beam's lens
    p.part = 'Emitter'
    p.lathe([(0.0, BELLY - 0.10), (0.25, BELLY - 0.085), (0.46, BELLY - 0.03), (0.56, BELLY + 0.03)], 'Glow', '#00ffff', seg=36, caps=False)  # this blue is what the shader brightens with the beam
    p.lathe([(0.56, BELLY - 0.02), (0.62, BELLY - 0.05), (0.68, BELLY - 0.02), (0.66, BELLY + 0.03)], 'Hull', '#aab5be', seg=36, caps=False)
    for i in range(6):
        a = 2 * math.pi * i / 6
        p.tube([(math.cos(a) * 0.64, math.sin(a) * 0.64, BELLY - 0.03), (math.cos(a) * 0.78, math.sin(a) * 0.78, BELLY - 0.12), (math.cos(a) * 0.60, math.sin(a) * 0.60, BELLY - 0.22)], [0.035, 0.028, 0.012], 'Hull', '#6b7682', seg=7, smooth_path=3)
    # a leg, for a turn of 0: hinge at LegsOut from the middle, straight ahead
    p.part = 'Leg'; z = 2.02; p.pivots['Leg'] = G(0, BELLY + 0.28, z)
    beam(p, (0, BELLY + 0.28, z), (0, 0.72, 2.46), 0.15, 0.13, '#8b97a2', 'Hull', up=(1, 0, 0), cuts=1); beam(p, (0, 1.02, 2.38), (0, 0.10, 2.55), 0.09, 0.08, '#c5ced6', 'Hull', up=(1, 0, 0), cuts=1)
    rod_ = lambda a, b, r, col: p.tube([G(*a), G(*b)], r, 'Hull', col, seg=8)
    rod_((0.0, BELLY + 0.10, z - 0.55), (0, 1.3, 2.28), 0.035, '#c5ced6'); p.ball(G(0, 1.02, 2.38), 0.085, 'Hull', '#59636e', seg=10)
    p.lathe([(0.34, 0.0), (0.33, 0.045), (0.20, 0.08), (0.10, 0.14), (0.0, 0.15)], 'Hull', '#6b7682', c=G(0, 0, 2.55), seg=20); p.ring(G(0, 0.055, 2.55), 0.27, 0.012, 'Glow', '#ff00ff', seg=22, sides=5)
    # the seat and its panel
    p.part = 'Hull'
    p.soft([((0, BELLY + 1.62, -0.10), (0.30, 0.10, 0.28)), ((0, BELLY + 1.95, -0.36), (0.26, 0.36, 0.08))], 'Cloth', '#5b2c50', voxel=0.035, faces=420)
    p.box(G(0, BELLY + 1.66, 0.62), (0.95, 0.30, 0.42), 'Hull', '#4b555f', bevel=0.05, rot=(-18, 0, 0))
    for i in range(10):
        p.box(G(-0.36 + 0.18 * (i % 5), BELLY + 1.86 - 0.05 * (i // 5), 0.56 - 0.14 * (i // 5)), (0.11, 0.07, 0.03), 'Glow', ('#4cffb0', '#ffb03c', '#ff4c6a', '#4cc8ff')[(i * 7) % 4], rot=(-18, 0, 0))
    rod_((0, BELLY + 1.75, 0.42), (0, BELLY + 2.02, 0.36), 0.018, '#20262b'); p.ball(G(0, BELLY + 2.04, 0.36), 0.04, 'Glow', '#ff4c6a', seg=10)
    p.bake(rays=16, reach=0.5, strong=0.75, floor=0.2)
    # the dome
    p.part = 'Dome'
    p.lathe([(1.31, BELLY + 1.61)] + [(1.31 * math.cos(a), BELLY + 1.61 + 1.12 * math.sin(a)) for a in np.linspace(0.12, math.pi / 2, 12)], 'Glass', '#8fd8c8', seg=48, caps=False)
    p.lathe([(1.31, BELLY + 1.58), (1.36, BELLY + 1.61), (1.31, BELLY + 1.66)], 'Glass', '#cfd8df', seg=48, caps=False)
    # its pilot, sitting
    q = pose(light(alien()), light(alien_hands()), dict(ALIEN, hip=0.0), [((-0.45, -0.8, 0.35), (0.15, 0.0, 1), 'Grip'), ((0.45, -0.75, 0.45), (-0.30, 0.10, 1), 'Fist')], [((-0.25, 0.05, 1), (-0.1, -1, 0.25)), ((0.25, 0.05, 1), (0.1, -1, 0.25))])
    p.merge(q, Matrix.Translation(G(0, BELLY + 1.80, -0.14)) @ kit.scale(0.86), part='Pilot')
    return p


def shown(p, folded=False):
    """All three legs, for a picture."""
    q = Piece('Shown')
    for part in ('Hull', 'Ring', 'Emitter', 'Dome', 'Pilot', 'Pod'):
        q.merge(_only(p, part), Matrix.Identity(4))
    if not folded:
        for i in range(3):
            q.merge(_only(p, 'Leg'), spun(60 + 120 * i))
    return q


def _only(p, part):
    o = Piece(part)
    o.bins = {k: b for k, b in p.bins.items() if k[0] == part}; o.gloss = {k: g for k, g in p.gloss.items() if k[0] == part}
    return o
