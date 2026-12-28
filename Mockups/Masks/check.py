"""Does anything still poke through? python3 check.py

1. With a mask on, no part of their own head, hair, face or hat is left (the rule in pictures.py), and the mask's neck is their own neck, spot for spot, inside the collar.
2. Each mask against each kind of top.
3. Hands and arms against each mask. Both in every pose, and with their own head too, to compare.
"""
from pictures import *
from mathutils.bvhtree import BVHTree

ready(sys.argv[1:]); B_, G_ = people.BODY, people.GOODS
for n in sys.argv[1:] or NAMES:
    for hat in range(20):
        left = {p for p, v in people.parts(dict(Mask=n, Hat=hat, Hair=hat % 9, Face=hat % 10))[0].items() if v[0] == 'Head'}; assert left == {'Mask' + n, 'Mask' + n + 'Bits'}, left
print('1. nothing but the mask is on the head, under any hat, hair or face')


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

masks = {'their own head': spots(B_, {'Head'}), **{n: spots(G_, {'Mask' + n, 'Mask' + n + 'Bits'}) for n in sys.argv[1:] or NAMES}}; names = list(people.POSES)
frames = {n: [np.array(people.placed(P['limbs'][l])) for l in ('Head', 'Chest')] for n, P in people.POSES.items()}
rest = {n: np.linalg.inv(c) @ h for n, (h, c) in frames.items()}; arm_ = {s: (lambda V, F, w: (V[::10], w[::10]))(*spots(B_, {'ArmSkin' + s, 'Hand' + s})) for s in 'LR'}; near = {}
for n, P in people.POSES.items():  # hands and bare arms, as seen from the head
    M = matrices(P['limbs'], P.get('long') or (1, 1), P.get('slim', 1), P.get('stub', False)); inv = np.linalg.inv(frames[n][0])
    q = np.concatenate([moved(v, w, M) for v, w in arm_.values()]) @ inv[:3, :3].T + inv[:3, 3]; q = q[np.linalg.norm(q - (0, 0, 0.19), axis=1) < 0.30]
    if len(q): near[n] = q
print('Deepest, in mm, over all', len(names), 'poses. 2: into a tee, hoodie, jacket. 3: hands or arms into the mask, and in how many poses by over 12.')
for m, (V, F, w) in masks.items():
    H = V - UP; more = []  # big flat faces have spots only at their corners
    for f in F:
        q = H[list(f)]
        if len(f) == 4 and np.linalg.norm(q - np.roll(q, 1, 0), axis=1).max() > 0.02: u, v = (g.ravel()[:, None] for g in np.meshgrid(*[np.linspace(0, 1, 12)] * 2)); more.append((q[0] * (1 - u) + q[1] * u) * (1 - v) + (q[3] * (1 - u) + q[2] * u) * v)
    L = np.concatenate([H[::4]] + more); low = L[(L[:, 2] < 0.15) & (np.hypot(L[:, 0], L[:, 1]) > 0.062)]; worst = {t: (0, '-') for t in TOPS}
    for n in names:
        q = low @ rest[n][:3, :3].T + rest[n][:3, 3] + (0, 0, WAIST); q = q[q[:, 2] < 0.46]
        for t, f in TOPS.items():
            if len(q): d = -f(q).min(); worst[t] = max(worst[t], (round(d * 1000), n))
    tree = BVHTree.FromPolygons([Vector(p) for p in H], F); far = np.linalg.norm(H - (0, 0, 0.19), axis=1).max(); bad = sorted(((round(enclosed(q[np.linalg.norm(q - (0, 0, 0.19), axis=1) < far], tree) * 1000), n) for n, q in near.items()), reverse=True); bad = [b for b in bad if b[0] > 12]
    print(f'{m:15}', *(f'{t} {d} {n},' for t, (d, n) in worst.items()), f'| {len(bad)}:', ', '.join(f'{n} {d}' for d, n in bad if n.split(".")[0] not in {o.split(".")[0] for e, o in bad[:bad.index((d, n))]}), flush=True)
