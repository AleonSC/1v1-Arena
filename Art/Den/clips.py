"""Looks for limbs that go through the body, the head, each other or the floor, in every pose that Tools/KidPoses wrote down.

    python3 clips.py              the worst of them, in millimetres
    python3 clips.py folded walk  every pose whose name starts like that

Skin and clothes can't go through each other, they're bent alike. So this is only about where Stance*.cs puts hands and feet. A few
millimetres are a touch: arms rest against the body, and hands lie on what they hold.
"""
from soft import *
from mathutils.bvhtree import BVHTree
import kid

TOUCH = 0.012
POSES = json.load(open(os.path.join(WORK, 'poses.json')))


def body():
    """{part: (spots, faces, weights)}: a tee and long trousers, as closed shapes, so that inside is inside."""
    out = {}; sleeve = lambda P: np.max([(p - P) @ (n_ / np.linalg.norm(n_)) for p, n_ in kid.HOLE], axis=0)  # below 0 where kid.py has the sleeve
    def take(name, shape, low, high, voxel, w=None):
        V, F = net(shape, low, high, voxel); F = [tuple(f) for f in F]; out[name] = (V, F, w or weights(V))
    take('Trunk', lambda P: cut(cut(kid.tee(P), np.abs(P[:, 2] - 0.18) - 0.198), -sleeve(right(P))), (-0.2, -0.16, -0.05), (0.2, 0.16, 0.42), 0.0125)
    for s, way in (('L', 1), ('R', -1)):
        at_ = lambda P: P * (way, 1, 1); box = lambda low, high: (np.minimum(np.array(low) * (way, 1, 1), np.array(high) * (way, 1, 1)), np.maximum(np.array(low) * (way, 1, 1), np.array(high) * (way, 1, 1)))
        take('Leg' + s, lambda P: cut(cut(kid.trousers(P), 0.002 - at_(P)[:, 0]), -0.522 - P[:, 2]), *box((-0.02, -0.16, -0.60), (0.24, 0.16, 0.12)), 0.0125)
        take('Sleeve' + s, lambda P: cut(cut(kid.tee(P), sleeve(at_(P))), (at_(P) - SHOULDER) @ ALONG - 0.112), *box((0.08, -0.12, 0.08), (0.34, 0.12, 0.42)), 0.0125)
        take('Arm' + s, lambda P: kid.arm(at_(P)), *box((0.06, -0.10, -0.12), (0.52, 0.10, 0.36)), 0.009)
        take('Foot' + s, lambda P: join(kid.sole(at_(P)), kid.upper(at_(P)), k=0.002), *box((-0.06, -0.14, -0.08), (0.06, 0.08, 0.06)), 0.008, 'Foot' + s)
    take('Head', kid.face, (-0.2, -0.2, -0.1), (0.2, 0.2, 0.38), 0.0125, 'Head'); return out


def deepest(P, tree, most=0.09):
    """How far the deepest of the spots is inside."""
    worst, where = 0, None
    for p in P:
        at_, n_, _, d = tree.find_nearest(p, most)
        if at_ is not None and d > worst and (Vector(p) - at_).dot(n_) < 0: worst, where = d, p
    return worst, where


def check(name, B_):
    P = POSES[name]; M = matrices(P['limbs'], P['long']); X = {}; row = lambda v: Matrix.Translation((-v[0], -v[2], v[1])) @ kit.Quaternion((v[6], v[3], v[5], -v[4])).to_matrix().to_4x4()
    for k, (V, F, W) in B_.items():
        if isinstance(W, str): m = np.array(row(P['limbs'][W])); X[k] = V @ m[:3, :3].T + m[:3, 3]
        else: X[k] = moved(V, W, M)
    trees = {}; tree = lambda k: trees.setdefault(k, None) or trees.__setitem__(k, BVHTree.FromPolygons([Vector(v) for v in X[k]], B_[k][1])) or trees[k]; found = []
    def test(a, b, some=slice(None)):
        Q_ = X[a][some]; low, high = X[b].min(0), X[b].max(0); Q_ = Q_[((Q_ > low) & (Q_ < high)).all(1)][::2]
        if len(Q_):
            d, at_ = deepest(Q_, tree(b))
            if d > TOUCH: found.append((round(d * 1000), a, 'in', b))
    far = {s: ((B_['Arm' + s][0] * ((1 if s == 'L' else -1), 1, 1) - SHOULDER) @ ALONG) > 0.20 for s in 'LR'}  # an elbow may touch what's next to it
    for s, o in ('LR', 'RL'):
        for b in ('Trunk', 'Leg' + s, 'Leg' + o, 'Head', 'Arm' + o, 'Sleeve' + o): test('Arm' + s, b, far[s])
        test('Foot' + s, 'Foot' + o); test('Foot' + s, 'Leg' + o); test('Foot' + s, 'Trunk')
    test('LegL', 'LegR', (B_['LegL'][0][:, 2] < -0.16)); 
    if P['ground'] is not None:
        for k in X:
            d = P['ground'] - X[k][:, 2].min()
            if d > TOUCH: found.append((round(d * 1000), k, 'in', 'the floor'))
    return sorted(found, reverse=True)


if __name__ == '__main__':
    B_ = body(); want = sys.argv[1:]; all_ = []
    for n in POSES:
        if want and not any(n.startswith(w) for w in want): continue
        for f in check(n, B_): all_.append((f[0], n) + f[1:])
    all_.sort(key=lambda f: -f[0]); print(len(all_), 'in all')
    by = {}
    for d, n, *what in all_: by.setdefault(n, []).append(f'{" ".join(what)} {d}')
    for n, w in by.items(): print(f'{n:18}', ', '.join(w))
