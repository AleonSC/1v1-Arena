"""Does what they wear round their neck and wrists go through anything, or anything through it? In every third of the poses that Tools/KidPoses wrote down.

    python3 trinketcheck.py              all of them
    python3 trinketcheck.py Clock Spy    only these

1. Every face looks outwards: Unity leaves out those that don't. 2. How far the top comes through each necklace that was made for it, while they
bend. 3. Hands and forearms in what hangs in front, and the chin in it. 4. How far what's on a wrist is pulled out of shape, how far the arm comes
through it, and how much deeper it's in their body, head or thighs than their arm is anyway. All in mm.
"""
from soft import *
import kid, people, trinkets
from checks import kept, enclosed
from trinkets import NECKS, WRISTS, FITS
from scipy.spatial import cKDTree
from mathutils.bvhtree import BVHTree

CHOSEN = sys.argv[1:] or [*NECKS, *WRISTS]; names = [n for n in people.POSES if not n.startswith('own-')][::3]
B_, G_ = kept('kid', kid.Kid), Skin('Trinkets'); trinkets.Necks(G_, [n for n in NECKS if n in CHOSEN]); trinkets.Wrists(G_, [n for n in WRISTS if n in CHOSEN])


def spots(src, *parts):
    """Where a part is, its faces, and how it bends."""
    V, F, w = [], [], []
    for (p, mat), b in src.bins.items():
        if p in parts: at_ = sum(map(len, V)); F += [tuple(i + at_ for i in f) for f in b['f']]; V.append(np.array(b['v'])); w.append(weights(V[-1], src.calm.get(p, 0.0)))
    return np.concatenate(V), F, np.concatenate(w)


def outwards(V, F, mid):
    """How many faces look the wrong way. What isn't closed has to look away from `mid`, a function."""
    bad = 0
    for fs, open_, much in trinkets.pieces(V, F):
        if open_: T = V[[(F[i][0], F[i][k], F[i][k + 1]) for i in fs for k in range(1, len(F[i]) - 1)]]; c = T.mean(1); much = np.einsum('ij,ij->i', np.cross(T[:, 1] - T[:, 0], T[:, 2] - T[:, 0]), c - mid(c)).sum()
        bad += len(fs) if much < 0 else 0
    return bad


def close(V, w, src, *parts):
    """For each spot the one of the clothes that's nearest: near ones only, on the outside. A function that says how far through they've come in a pose."""
    U, _, u = spots(src, *parts); nor = np.concatenate([[src.normals.get((p, mat), {}).get(i, (0, 0, 0)) for i in range(len(b['v']))] for (p, mat), b in src.bins.items() if p in parts])
    good = np.linalg.norm(nor, axis=1) > 0.5; U, u, nor = U[good], u[good], nor[good]; d, i = cKDTree(U).query(V); over = np.einsum('ij,ij->i', V - U[i], nor[i]); some = (d < 0.012) & (over > 0.0006)
    V, w, U, u, nor, over = V[some], w[some], U[i][some], u[i][some], nor[i][some], over[some]
    def through(M):
        if not len(V): return 0.0
        q, n_ = moved(U, u, M, nor); return max(0.0, float(-(np.einsum('ij,ij->i', moved(V, w, M) - q, n_)).min()))
    return through


def worst(found, over=3):
    bad = sorted(((round(d * 1000), n) for n, d in found.items() if d * 1000 > over), reverse=True); seen, out = set(), []
    for d, n in bad:
        if n.split('.')[0] not in seen: seen.add(n.split('.')[0]); out.append(f'{n} {d}')
    return f"{len(bad)} over {over}{': ' if out else ''}{', '.join(out[:7])}"


# Every pose once: the bones, and hands and arms as seen from the chest
bones = {n: matrices(P['limbs'], P.get('long') or (1, 1), P.get('slim', 1), P.get('stub', False)) for n, P in ((n, people.POSES[n]) for n in names)}
seen = {n: {l: np.linalg.inv(np.array(people.placed(people.POSES[n]['limbs'][l]))) for l in ('Chest', 'Head', 'ThighL', 'ThighR')} for n in names}
inside = lambda q, m: q @ m[:3, :3].T + m[:3, 3]
HANDS = {}
for fit, parts in (('Tee', ('ArmSkinL', 'ArmSkinR')), ('Hoodie', ('ArmHoodieL', 'ArmHoodieR', 'HandL', 'HandR')), ('Jacket', ('ArmJacketL', 'ArmJacketR', 'HandL', 'HandR'))):
    V, _, w = spots(B_, *parts); s = (right(V) - SHOULDER) @ ALONG; V, w = V[s > ARM][::4], w[s > ARM][::4]; HANDS[fit] = {n: inside(moved(V, w, bones[n]), seen[n]['Chest']) + (0, 0, WAIST) for n in names}
FACE, _, _ = spots(B_, 'Head'); FACE = FACE[::4]
spine = lambda P: np.stack([0 * P[:, 0], 0 * P[:, 1] + 0.004, P[:, 2] - 0.06], 1)
def pith(P): Q_ = right(P); q = SHOULDER + ((Q_ - SHOULDER) @ ALONG)[:, None] * ALONG; q[:, 0] *= np.sign(P[:, 0]); return q

print(len(names), 'poses')
for name in CHOSEN:
    if name in NECKS:
        for fit in FITS:
            V, F, w = spots(G_, 'Neck' + name + fit); print(f'{name} on a {fit.lower()}: {sum(len(f) - 2 for f in F)} triangles\n  1. looking inwards', outwards(V, F, spine)); go = close(V, w, B_, 'Chest' + fit); print('  2. the top through it', worst({n: go(bones[n]) for n in names}))
            low = V[:, 2] < 0.30; tree = BVHTree.FromPolygons([Vector(p) for p in V], [f for f in F if low[list(f)].all()]) if low.any() else None; hit, had, chin = {}, {}, {}; lo, hi = V[low].min(0) if low.any() else 0, V[low].max(0) if low.any() else 0; whole = BVHTree.FromPolygons([Vector(p) for p in V], F); c = V[V[:, 1] < 0]; clo, chi = c.min(0), c.max(0)
            for n in names:
                q = HANDS[fit][n]
                if tree: near = q[((q > lo) & (q < hi)).all(1)]; hit[n] = enclosed(near, tree) if len(near) else 0; had[n] = max(0, -FITS[fit][0](near).min()) if len(near) else 0
                head = inside(inside(FACE, np.array(people.placed(people.POSES[n]['limbs']['Head']))), seen[n]['Chest']) + (0, 0, WAIST); head = head[((head > clo) & (head < chi)).all(1)]; chin[n] = enclosed(head, whole) if len(head) else 0
            print('  3. hands in it', worst(hit), '| where they were clear of the top', worst({n: d for n, d in hit.items() if had[n] < 0.004}), '| chin', worst(chin), flush=True)
    else:
        for fit, arm, top in (('', ('ArmSkinL',), 'Tee'), ('Cuff', ('ArmHoodieL', 'HandL'), 'Hoodie')):
            V, F, w = spots(G_, 'Wrist' + name + fit + 'L'); print(f"{name} {'over a cuff' if fit else 'on a bare arm'}: {sum(len(f) - 2 for f in F)} triangles\n  1. looking inwards", outwards(V, F, pith)); go = close(V, w, B_, *arm); print('  2. the arm through it', worst({n: go(bones[n]) for n in names}))
            pull, deep = {}, {}; A, _, a = spots(B_, *arm); s = (right(A) - SHOULDER) @ ALONG; A, a = A[np.abs(s - ARM - FORE + 0.033) < 0.030][::2], a[np.abs(s - ARM - FORE + 0.033) < 0.030][::2]; v0 = V - V.mean(0)
            def into(q, n):
                out = [-stack(inside(q, seen[n]['Chest']) + (0, 0, WAIST), kid.TEE if top == 'Tee' else kid.HOOD).min(), -kid.smooth_face(inside(q, seen[n]['Head'])).min()]
                for t in 'LR': out.append(-chain(inside(q, seen[n]['Thigh' + t]), [(0, 0, -0.02), (0, 0, -THIGH)], [0.060, 0.052]).min())
                return max(out)
            for n in names:
                q = moved(V, w, bones[n]); v = q - q.mean(0); u_, _, vt = np.linalg.svd(v0.T @ v); r = u_ @ np.diag([1, 1, np.sign(np.linalg.det(u_ @ vt))]) @ vt; pull[n] = float(np.linalg.norm(v0 @ r - v, axis=1).max()); mine = into(q, n); theirs = into(moved(A, a, bones[n]), n); deep[n] = max(0, mine - max(0, theirs)) if mine > 0 else 0
            print('  4. pulled', worst(pull, 5), '| into them, more than the arm', worst(deep, 5), flush=True)
