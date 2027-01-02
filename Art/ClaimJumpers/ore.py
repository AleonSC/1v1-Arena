"""Ore: the pieces that are towed, and the veins they are cut out of. A vein lies on the ground at 0, up is out of the rock; each of
its lumps is a part of its own, which the game hides once it has been cut out. The stones are Epacenur's mithril and Space Game's
meteorite, out of Model-Storage, in other colours."""
from base import *

ROCK, RUST, GOLD, ICE = ('#5d5550', MATT), ('#d2622c', finish(.5, True)), ('#ffc23a', finish(.74, True)), ('#7fe9ff', finish(.9))
METAL = [RUST, GOLD]


def stone(metal, faces=None, much=.62, seed=0):
    """Mithril ore, 1.2 metres through and round 0, with patches of metal: `much` of it."""
    m = fetch('Epacenur/Mithril ore', lambda mat, c, a: ROCK, m=at((0, 0, -.39), size=5.2), faces=faces, smooth=24)
    if metal is ROCK: return m
    ph = np.random.RandomState(seed).uniform(0, 6.28, 6); b = m.bins[('Body', 'Skin')]; i = 0
    for f in b['f']:
        p = sum((Vector(b['v'][j]) for j in f), Vector()) / len(f)
        n = math.sin(p.x * 5.2 + ph[0]) * math.sin(p.y * 4.6 + ph[1]) + .8 * math.sin(p.z * 6.1 + ph[2]) * math.sin(p.x * 3.1 + ph[3]) + .5 * math.sin(p.y * 9 + p.z * 7 + ph[4])
        for _ in f:
            if n < (much - .5) * 2: b['c'][i] = (*rgb(metal[0]), metal[1]); b['uv'][i] = ((SLOTS['ore'] + .5) / 16, 1.0)
            i += 1
    return m


def crystal(m, base, way, r, long, twist=0.0):
    """One six-sided crystal with a point."""
    q = Vector(way).normalized().to_track_quat('Z', 'Y').to_matrix().to_4x4() @ turn(0, 0, twist)
    bm = bmesh.new(); rings = []
    for k, (rr, z) in enumerate(((r * .8, 0), (r, long * .3), (r * .92, long * .74))): rings.append([bm.verts.new((math.cos(a) * rr, math.sin(a) * rr, z)) for a in (i * math.pi / 3 for i in range(6))])
    tip = bm.verts.new((r * .18, 0, long))
    for a, b in zip(rings, rings[1:]):
        for i in range(6): bm.faces.new((a[i], a[(i + 1) % 6], b[(i + 1) % 6], b[i]))
    for i in range(6): bm.faces.new((rings[-1][i], rings[-1][(i + 1) % 6], tip))
    bm.faces.new(list(reversed(rings[0])))
    m.add(bm, 'Skin', ICE, Matrix.Translation(base) @ q, smooth=5, slot='crystal')


def cluster(m, size, seed, up=False):
    rnd = np.random.RandomState(seed)
    n = 11
    for i in range(n):
        h = 1 - 2 * (i + .5) / n; a = i * 2.39996
        w = Vector((math.cos(a) * math.sqrt(1 - h * h), math.sin(a) * math.sqrt(1 - h * h), abs(h) * 1.3 + .15 if up else h))
        crystal(m, w * size * .1, w, size * rnd.uniform(.15, .25), size * rnd.uniform(.62, 1.06), rnd.uniform(0, 60))


def Ore():
    m = Model('Ore')
    for k, name in enumerate(('Iron', 'Gold')):
        m.part = name
        m.merge(stone(METAL[k], None, .62 + .12 * k, k), at((0, 0, 0), (0, 0, 30 * k), (1.05, 1.0, 1.1) if k == 0 else (.95, 1.0, 1.02)), part=name)
        rnd = np.random.RandomState(k)
        for i in range(5):  # little ones stuck to it
            w = Vector(rnd.uniform(-1, 1, 3)).normalized()
            m.merge(stone(METAL[k], 90, .9, i), Matrix.Translation(w * .43) @ turn(*rnd.uniform(0, 360, 3)) @ scale(rnd.uniform(.3, .46)), part=name)
    m.part = 'Crystal'
    m.merge(stone(ROCK, 120), at((0, 0, 0), (40, 0, 0), .55), part='Crystal'); cluster(m, .8, 3)
    m.part = 'Nugget'
    lump = fetch('Space Game/Meteorite', lambda mat, c, a: GOLD if mat == 'Meteorite' else None, faces=4200, smooth=80)
    v = np.concatenate([b['v'] for b in lump.bins.values()]); lo, hi = v.min(0), v.max(0); s = 3.6 / (hi - lo).max()
    m.merge(lump, scale(s) @ Matrix.Translation(-Vector((lo + hi) / 2)), part='Nugget')
    for i in range(7):
        w = Vector(np.random.RandomState(40 + i).normal(size=3)).normalized(); m.merge(stone(ROCK, 120), Matrix.Translation(w * 1.42) @ turn(i * 50, i * 70, 0) @ scale(.8), part='Nugget')
    m.shade_corners(.5, .8)
    return m


def Vein():
    m = Model('Vein')
    for k, name in enumerate(('Iron', 'Gold')):
        rnd = np.random.RandomState(20 + k)
        base = name + 'Bed'
        for i in range(7):
            a = i * 0.9 + rnd.uniform(-.2, .2); r = rnd.uniform(.75, 1.5)
            m.merge(stone(METAL[k] if i % 2 == 0 else ROCK, 160, .4, i), Matrix.Translation((math.cos(a) * r, math.sin(a) * r, -.16)) @ turn(*rnd.uniform(0, 360, 3)) @ scale(rnd.uniform(.7, 1.05)), part=base)
        # Threads of it in the ground
        for i in range(5):
            a = i * 1.257 + .3; m.tube([(math.cos(a) * .3, math.sin(a) * .3, .0), (math.cos(a + .2) * 1.3, math.sin(a + .2) * 1.3, .1), (math.cos(a - .1) * 2.2, math.sin(a - .1) * 2.2, -.2)], [.3, .22, .05], 'Skin', METAL[k], seg=6, smooth_path=3, part=base, slot='ore', smooth=20)
        spots = [(.42, .36, .5), (-.5, .3, .42), (.1, -.55, .46), (-.1, .1, 1.02)] if k == 0 else [(.38, .2, .5), (-.45, -.22, .62)]
        for i, p in enumerate(spots): m.merge(stone(METAL[k], None, .72, 9 + i), Matrix.Translation(p) @ turn(*rnd.uniform(0, 360, 3)) @ scale(.98 if k == 0 else 1.2), part=f'{name}{i}')
    rnd = np.random.RandomState(9)
    for i in range(9):
        a = i * .7; r = rnd.uniform(.7, 1.4); m.merge(stone(ROCK, 160), Matrix.Translation((math.cos(a) * r, math.sin(a) * r, -.12)) @ turn(*rnd.uniform(0, 360, 3)) @ scale(rnd.uniform(.8, 1.3)), part='CrystalBed')
    m.part = 'CrystalBed'
    for i in range(6): a = i * 1.05 + .4; crystal(m, (math.cos(a) * 1.05, math.sin(a) * 1.05, 0), (math.cos(a) * .7, math.sin(a) * .7, 1), .13, .5 + .2 * (i % 2))
    m.part = 'Crystal0'
    cluster(m, 1.75, 5, up=True)
    m.shade_corners(.8, .8)
    return m


if __name__ == '__main__':
    kit.clear()
    for what in (Ore(), Vein()):
        root, made = save(what)
        order = {'Iron': 0, 'Gold': 3.4, 'Crys': 7.0, 'Nugg': 9}  # the lumps of a vein in their bed
        for o in made: o.location.x += order[o.name[:4]] * (1.4 if what.name == 'Vein' else .75) - (4.6 if what.name == 'Vein' else 3)
        kit.picture(os.path.join(WORK, what.name + '.png'), made, (1400, 520), (.1, -1, .6), 20, lens=60, far=26 if what.name == 'Vein' else 19)
        for o in made: bpy.data.objects.remove(o)
