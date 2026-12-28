"""Does anything go through a mask? In every pose that Tools/KidPoses wrote down.

    python3 maskcheck.py             all of them
    python3 maskcheck.py Horse Duck  only these

1. With a mask on, no part of their own head, hair, face or hat is left (parts() in people.py; DenKid.cs has the same rule).
2. Each mask against each kind of top. 3. Hands and bare arms against each mask, in the pose they'd have with their own head and in the one
that Stance.Mask.cs makes of it. Where a camera looks out of the mask nobody sees it, so those poses are left out. 4. What Mask.cs takes a mask for, against the mask.
"""
import pickle
from soft import *
import kid, masks, people, wear
from masks import NAMES, UP
from mathutils.bvhtree import BVHTree


def kept(name, make):
    """A model that takes a while to make: once is enough, until one of these scripts changes."""
    path = os.path.join(WORK, name + '.pickle'); made = [os.path.getmtime(os.path.join(HERE, f)) for f in sorted(os.listdir(HERE)) if f.endswith('.py') and f != os.path.basename(__file__)]
    try: old, bins, stiff, calm = pickle.load(open(path, 'rb'))
    except OSError: old = None
    if old != made: m = make(); bins, stiff, calm = m.bins, m.stiff, m.calm; tmp = f'{path}.{os.getpid()}'; pickle.dump((made, bins, stiff, calm), open(tmp, 'wb')); os.replace(tmp, path)
    m = Skin(name); m.bins, m.stiff, m.calm = bins, stiff, calm; return m


CHOSEN = sys.argv[1:] or list(NAMES); HATS = {i['model']: n for n, i in enumerate(people.ITEMS['Hat'])}
B_, G_ = kept('kid', kid.Kid), masks.Masks(Skin('Masks'), CHOSEN)
for n in CHOSEN:
    for other in range(20):
        left = {p for p, v in people.parts(dict(Hat=HATS['Mask' + n], Hair=other % len(people.ITEMS['Hair']), Face=other % len(people.ITEMS['Face'])))[0].items() if v[0] == 'Head'}; assert left == {'Mask' + n, 'Mask' + n + 'Bits'}, left
print('1. nothing but the mask is on the head, whatever hair or face')


def spots(src, want):
    V, F, w = [], [], []
    for (part, mat), b in src.bins.items():
        if part in want:
            v = np.array(b['v']); at_ = sum(map(len, V)); stiff = part in src.stiff
            if stiff: v = v + UP
            V.append(v); w.append(weights(v, src.calm.get(part, 0.0)) if not stiff else weights(v, only='Head')); F += [tuple(i + at_ for i in f) for f in b['f']]
    return np.concatenate(V), F, np.concatenate(w)


WAYS = [Vector(v).normalized() for v in ((1, .1, .2), (-1, .2, -.1), (.1, 1, .1), (.2, -1, .1), (.1, .2, 1), (-.2, .1, -1), (1, 1, 1), (-1, -1, 1), (1, -1, -1), (-1, 1, -1))]
def enclosed(P, tree):
    """How deep the deepest spot is that has some of the mask on every side. A mask is several shapes in one another, so their normals say nothing."""
    worst = 0
    for p in P:
        d = tree.find_nearest(p)[3]
        if d > worst and all(tree.ray_cast(p, w, 0.6)[0] is not None for w in WAYS): worst = d
    return worst


def hood(P):  # as in Tops() in kid.py
    q = P - np.array((0, 0, WAIST)); Q_ = right(q)
    d = join(egg(q, (0, 0.084, 0.284), (0.102, 0.054, 0.052)), egg(q, (0, 0.110, 0.235), (0.076, 0.036, 0.072)), egg(Q_, (0.066, 0.030, 0.290), (0.046, 0.066, 0.034), (0, 14, 0)), chain(Q_, [(0.074, 0.02, 0.296), (0.056, -0.040, 0.286), (0.0, -0.074, 0.270)], [0.026, 0.022, 0.017]), k=0.032)
    return cut(d, -cone(q, (0, -0.004, 0.20), (0, -0.012, 0.50), 0.053, 0.074), k=0.012)
tilt = lambda a: np.array((0, -math.sin(math.radians(a)), math.cos(math.radians(a))))
TOPS = {'Tee': lambda P: np.maximum(kid.tee(P), (P - (0, 0.004, 0.373)) @ tilt(16)), 'Hoodie': lambda P: np.minimum(np.maximum(kid.hoodie(P), P[:, 2] - 0.392), hood(P)), 'Jacket': lambda P: np.maximum(kid.jacket(P), (P - (0, 0.006, 0.378)) @ tilt(12) - 0.032)}

names = [n for n in people.POSES if not n.startswith('own-')]; arm_ = {s: (lambda V, F, w: (V[::10], w[::10]))(*spots(B_, {'ArmSkin' + s, 'Hand' + s})) for s in 'LR'}
frames = {n: [np.array(people.placed(people.POSES[n]['limbs'][l])) for l in ('Head', 'Chest')] for n in names}; rest = {n: np.linalg.inv(c) @ h for n, (h, c) in frames.items()}
def near(poses, names):
    """Hands and bare arms, as seen from the head, where they're near it."""
    out = {}
    for n in names:
        P = poses[n]; M = matrices(P['limbs'], P.get('long') or (1, 1), P.get('slim', 1), P.get('stub', False)); inv = np.linalg.inv(np.array(people.placed(P['limbs']['Head'])))
        q = np.concatenate([moved(v, w, M) for v, w in arm_.values()]) @ inv[:3, :3].T + inv[:3, 3]; q = q[np.linalg.norm(q - MID, axis=1) < 0.42]
        if len(q): out[n] = q
    return out


def worst_of(found):
    """The deepest of every kind of pose."""
    bad = sorted(((round(d * 1000), n) for n, d in found.items() if d > 0.005), reverse=True); seen, out = set(), []
    for d, n in bad:
        if n.split('.')[0] not in seen: seen.add(n.split('.')[0]); out.append(f'{n} {d}')
    return f"{sum(d > 12 for d, n in bad)} over 12, {len(bad)} over 5: {', '.join(out[:9])}"


MID = np.array((0, 0, 0.19)); before = near(people.POSES, names); SHAPES = json.load(open(os.path.join(WORK, 'shapes.json')))
print('All in mm, over', len(names), 'poses.')
for m in CHOSEN:
    V, F, w = spots(G_, {'Mask' + m, 'Mask' + m + 'Bits'}); H = V - UP; more = []  # big flat faces have spots only at their corners
    for f in F:
        q = H[list(f)]
        if len(f) == 4 and np.linalg.norm(q - np.roll(q, 1, 0), axis=1).max() > 0.02: u, v = (g.ravel()[:, None] for g in np.meshgrid(*[np.linspace(0, 1, 12)] * 2)); more.append((q[0] * (1 - u) + q[1] * u) * (1 - v) + (q[3] * (1 - u) + q[2] * u) * v)
    L = np.concatenate([H[::4]] + more); low = L[(L[:, 2] < 0.15) & (np.hypot(L[:, 0], L[:, 1]) > 0.062)]; worst = {t: (0, '-') for t in TOPS}
    for n in names:
        q = low @ rest[n][:3, :3].T + rest[n][:3, 3] + (0, 0, WAIST); q = q[q[:, 2] < 0.46]
        for t, f in TOPS.items():
            if len(q): d = -f(q).min(); worst[t] = max(worst[t], (round(d * 1000), n))
    tree = BVHTree.FromPolygons([Vector(p) for p in H], F); far = np.linalg.norm(H - MID, axis=1).max(); inside = lambda q: enclosed(q[np.linalg.norm(q - MID, axis=1) < far], tree)
    changed = people.MASKS['Mask' + m]; same = {n: inside(q) for n, q in before.items() if n not in changed}; had = {n: inside(before[n]) for n in changed if n in before}
    now = near(changed, [n for n in changed if n in frames]); now = {**same, **{n: inside(q) for n, q in now.items()}}
    print(f'{m}\n  2. into', *(f'a {t.lower()} {d} ({n}),' for t, (d, n) in worst.items())); print('  3. hands, were:', worst_of({**same, **had})); print('     hands, now: ', worst_of(now))
    off = []
    for x, y, z, d in SHAPES['Mask' + m]:
        way = Vector((-x, -z, y)); hit = tree.ray_cast(Vector(MID) + way * 0.8, -way, 0.8)[3]
        if hit is not None and y > -0.75: off.append((round((0.8 - hit - d) * 1000), (round(-way.x, 2), round(way.z, 2), round(-way.y, 2))))
    off.sort(); print('  4. bigger than Mask.cs has it by', *(f'{d} at {w},' for d, w in off[:-4:-1]), 'smaller by', *(f'{-d} at {w},' for d, w in off[:3]), f'{sum(abs(d) > 12 for d, w in off)} of {len(off)} over 12', flush=True)  # holes in it count too
