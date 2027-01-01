"""Three treehouses for the backyard, made and lit with the game's own tools (Art/Den). Nothing in there is changed: they only stand in for its tree for as long as this runs.

    python3 treehouse.py fort|ship|cabin [yard close inside game ...] [samples] [--small] [--alone]     pictures, into work/ (alone: without the players)
    python3 treehouse.py now yard game                                                        the yard as it is
    python3 treehouse.py fort|ship|cabin model [samples]                                      the model for the page: models/
"""
import importlib, time
from parts import *
import bake
WHICH = next(a for a in sys.argv[1:] if a in ('now', 'fort', 'ship', 'cabin')); IT = None if WHICH == 'now' else importlib.import_module(WHICH)
TX, TZ, _ = PLAN['outdoors']['Tree']; HOME = IT and standing(TX, TZ, 0, IT.FACING)
# From where to where, and how wide. Those of a treehouse's own are in its own measures: (x, y, z), z up.
VIEWS = {'yard': ((6.15, 1.50, -3.35), (9.75, 2.45, 2.2), 62), 'game': ((8.4, 5.6, -9.4), (8.7, 1.45, 1.0), 44)}  # game: over the fence like the game's camera (yard.py look), but higher, or the roof would be cut off
OWN = {'fort': {'close': ((-2.55, -5.0, 1.0), (0.05, -1.0, 2.50), 62), 'inside': ((1.10, -0.72, 3.45), (-0.55, 0.55, 2.62), 78)},
       'ship': {'close': ((3.35, -4.9, 1.25), (0.05, -0.85, 3.05), 62), 'inside': ((0.34, -0.34, 3.78), (-0.10, -2.3, 2.85), 84)},
       'cabin': {'close': ((-0.75, -5.35, 1.25), (1.0, -0.4, 2.55), 60), 'inside': ((2.42, -0.86, 3.72), (1.0, 0.62, 2.68), 80), 'under': ((3.1, -4.3, 0.95), (0.85, 0.0, 1.55), 66)}}
WHO = {  # looks and pose, where they stand (in the treehouse's measures) and which way they look: 0 is out over the front
    'fort': [(dict(Hat=1, Top=1, Skin=1), 'emote-wave.4', (0.10, -1.50, 2.10), 0), (dict(Hair=3, Dye=4, Top=2, Legs=4, Shoes=1, Skin=3), 'stand', (0.15, -3.2, 0), 170)],
    'ship': [(dict(Hat=10, Top=8, Skin=3, Legs=1), 'emote-flex.5', (0.0, -2.12, 2.595), 0), (dict(Hair=8, Dye=1, Top=11, Legs=0, Shoes=5, Skin=4), 'stand', (2.15, -1.9, 0), 100)],
    'cabin': [(dict(Hair=4, Dye=3, Top=4, Legs=1, Skin=0), 'emote-wave.4', (1.66, -1.62, 2.24), 0), (dict(Hair=5, Dye=1, Top=8, Legs=6, Shoes=4, Skin=5), 'walk.1', (1.50, -0.45, 0), 35)]}


def place(m, extra=None): o = Model(m.name); o.merge(m, HOME @ (extra or Matrix.Identity(4))); return o


def guests():
    """Whoever is in the pictures. Their bodies take minutes to make, so they're kept in work/."""
    import pickle
    path = os.path.join(WORK, WHICH + '-guests.pkl'); looks = repr([q[:2] for q in WHO[WHICH]]); have = pickle.load(open(path, 'rb')) if os.path.exists(path) else {}
    from soft import Skin
    if have.get('looks') != looks:
        import people
        before = set(kit.MATERIALS); made = [people.guest(o, pose, (0, 0, 0)) for o, pose, *_ in WHO[WHICH]]; have = dict(looks=looks, them=[(g.bins, g.normals) for g in made], mats={k: v for k, v in kit.MATERIALS.items() if k not in before}); pickle.dump(have, open(path, 'wb'))
    kit.MATERIALS.update(have['mats']); out = []
    for (bins, normals), (_, _, (x, y, z), a) in zip(have['them'], WHO[WHICH]): g, s = Skin('Guest'), Skin('Guest'); g.bins, g.normals = bins, normals; s.merge(g, HOME @ move(x, y, z) @ turn(z=-a)); out.append(s)
    return out


def seethrough():
    m = bpy.data.materials.get('Print')
    if m: nt = m.node_tree; b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]; t = [n for n in nt.nodes if n.type == 'TEX_IMAGE'][0]; nt.links.new(t.outputs['Alpha'], b.inputs['Alpha'])


def scene(who=True):
    """The yard with this treehouse where its tree was, saved for yard.shot()."""
    kit.clear()
    if IT:
        yard.Tree = lambda m: None
        def lights():  # the bulbs over the yard end at the treehouse
            (bx, bz), top = yard.POST, yard.PEAK; ends = [up_(HOME @ Vector(h)) for h in IT.HOOKS]; w = yard.WALL + 0.44; ways = [((w, -2.3, 2.70), top), ((w, -0.6, 2.70), ends[1]), ((w, 3.1, 2.70), (bx, bz, 2.62)), ((bx, bz, 2.62), ends[0]), (top, ends[1])]; wires, out = [], []
            for a, b in ways:
                a, b = np.array(a), np.array(b); far = np.linalg.norm(a - b); n = max(3, round(far / 0.62)); sag = 0.045 * far; p = lambda t: a + (b - a) * t - np.array([0, 0, sag * 4 * t * (1 - t)]); wires.append([spot(*p(i / 24)) for i in range(25)]); out += [spot(*p((i + 0.5) / n)) for i in range(n)]
            return wires, out
        yard.lights = lights
    yard.Yard().objects(); p = yard.Plants()
    if IT:  # without the old tree's leaves: everything higher than the flowers
        p = low(p); p.objects(); place(getattr(IT, WHICH.capitalize())()).objects(); place(Leaves(IT.CLUMPS)).objects()
        if who: [g.objects() for g in guests()]
    else: p.objects()
    seethrough(); bpy.ops.wm.save_as_mainfile(filepath=yard.BLEND)


def up_(p): return (-p.x, -p.y, p.z)


def low(m):
    """The part of a model that's below 1.5 m."""
    for b in m.bins.values():
        v = b['v']; f, uv, c, s, i = [], [], [], [], 0
        for q, flat in zip(b['f'], b['s']):
            n = len(q)
            if v[q[0]][2] < 1.5: f.append(q); uv += b['uv'][i:i + n]; c += b['c'][i:i + n]; s.append(flat)
            i += n
        b['f'], b['uv'], b['c'], b['s'], b['e'] = f, uv, c, s, set()
    m.bins = {k: b for k, b in m.bins.items() if b['f']}; return m


def shine(strong=1.0, plain=yard.shine):
    plain(strong)
    if not IT: return
    from light import lamp
    for p, power, size, col in IT.LAMPS: lamp('POINT', HOME @ Vector(p), power * strong / 4.5 * 1.6, size, col)


yard.shine = shine


def behind(way, real=yard.behind):
    """The neighbourhood as it was last painted whole. Since then the game builds its houses in 3D, and Outside.png has only the sky and what's far off."""
    import subprocess
    there = os.path.join(yard.WORK, 'Outside.png')
    if not os.path.exists(there): open(there, 'wb').write(subprocess.run(['git', 'show', 'ae509409:Assets/Resources/Den/Outside.png'], cwd=HERE, check=True, capture_output=True).stdout)
    keep, yard.OUT = yard.OUT, yard.WORK; out = real(way); yard.OUT = keep; return out


yard.behind = behind

if __name__ == '__main__':
    a = [x for x in sys.argv[1:] if x[0] != '-' and x != WHICH]; small = '--small' in sys.argv; samples = int(a.pop()) if a and a[-1].isdigit() else 48; t = time.time(); yard.WORK = os.path.join(WORK, WHICH + ('-alone' if '--alone' in sys.argv else '')); os.makedirs(yard.WORK, exist_ok=True); yard.BLEND = os.path.join(yard.WORK, 'yard.blend')  # so that all three can run side by side
    if 'model' in a: import model; model.make(sys.modules[__name__], samples); a.remove('model')
    if a:
        scene('--alone' not in sys.argv); print(f'{WHICH}: built, {time.time() - t:.0f}s', flush=True)
        for v in a:
            if v in VIEWS: eye, to, fov = VIEWS[v]
            else: e, q, fov = OWN[WHICH][v]; eye, to = [(-p.x, p.z, -p.y) for p in (HOME @ Vector(e), HOME @ Vector(q))]
            yard.save(yard.shot(samples, (800, 450) if small else (1600, 900), None, eye, to, fov, near=v != 'game'), os.path.join(WORK, f'{WHICH}-{v}.png')); print(f'{v}, {time.time() - t:.0f}s', flush=True)
