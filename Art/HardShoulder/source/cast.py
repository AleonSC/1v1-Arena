"""The hero and the villain, each a head and torso with floating hands and feet: distance fields turned into triangles,
tied to bones, posed by where hands and feet should be.
Bodies are built y up and facing +z; pose() hands them over in Blender's axes, facing +y."""
import os, sys, pickle
import numpy as np
from skimage.measure import marching_cubes
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../HangTime/source'))
from make_people import L, norm, cap, ell, box, cyl, un, cut, both, fat, mir, rest, trunk, shoe, sole, weights, band, BONES, bb, leg_box, arm_box
WORK = os.environ.get('WORK', '/tmp/hardshoulder'); os.makedirs(WORK, exist_ok=True)

def grip(j, k, r=1.):
    """A hand closed around something that runs along z."""
    c = j['hand' + k]; s = 1 if k == 'L' else -1; q = lambda x, y, z: c + L(s * x, y, z) * r; f = []
    for i, z in enumerate((.034, .0115, -.0115, -.033)):
        t = (1, 1.05, 1, .88)[i]; w = .0112 if i < 3 else .0098
        f += [cap(q(.082, .006, z), q(.113 * t, -.012, z), w * r, w * r * .97), cap(q(.113 * t, -.012, z), q(.106 * t, -.046, z), w * r * .97, w * r * .9), cap(q(.106 * t, -.046, z), q(.078, -.054, z), w * r * .9, w * r * .8)]
    palm = un(box(q(.046, .0, .0), (.046 * r, .0165 * r, .044 * r), .015 * r), cap(q(-.012, 0, 0), q(.03, 0, 0), .026 * r, .024 * r), ell(q(.035, -.012, .032), (.032 * r, .016 * r, .018 * r)), *[ell(q(.084, .009, z), (.013 * r, .012 * r, .011 * r)) for z in (.034, .0115, -.0115, -.033)], k=.012)
    thumb = un(cap(q(.028, -.01, .042), q(.062, -.034, .052), .0135 * r, .0115 * r), cap(q(.062, -.034, .052), q(.094, -.05, .040), .0115 * r, .0095 * r), k=.004)
    return un(un(palm, thumb, k=.01), un(*f, k=.0025), k=.005)

def skull(c, jaw=1., k=1.):
    f = un(ell(c + L(0, .028, -.014), (.079, .098, .101)), box(c + L(0, -.05, .022), (.056 * jaw, .052, .05), .032), k=.045)
    f = un(f, ell(c + L(0, -.101, .066), (.030 * jaw, .021, .022)), mir(ell(c + L(.047, -.022, .058), (.026, .02, .026))), mir(ell(c + L(.052 * jaw, -.075, .02), (.018, .024, .026))), k=.022)
    f = un(f, cap(c + L(-.043, .033, .077), c + L(.043, .033, .077), .0125), ell(c + L(0, -.066, .078), (.03, .02, .016)), k=.018)
    f = cut(f, mir(ell(c + L(.034, .010, .1), (.021, .013, .017))))
    return un(f, un(cap(c + L(0, .022, .088), c + L(0, -.022, .113), .0075, .0115), mir(ell(c + L(.0125, -.027, .099), (.0085, .008, .011))), k=.007), mir(ell(c + L(.083, .0, -.006), (.0105, .031, .019))), k=.009)

def head_box(j, m=.1): y = j['head'][1]; return (-.15, y - .09, -.17), (.15, y + .22 + m, .17)

class Who:
    def __init__(s, j): s.j = j; s.parts = []
    def add(s, f, mat, lo, hi, step=.012, bone=None): s.parts.append((f, mat, lo, hi, step, bone))
    def bake(s):
        out = []
        for f, mat, lo, hi, h, bone in s.parts:
            lo, hi = L(*lo), L(*hi); n = np.ceil((hi - lo) / h).astype(int) + 1
            g = np.stack(np.meshgrid(*[lo[k] + h * np.arange(n[k]) for k in range(3)], indexing='ij'), -1); d = np.empty(g.shape[:3])
            for k in range(0, n[0], 16): d[k:k + 16] = f(g[k:k + 16])
            if d.min() > 0 or d.max() < 0: print('nothing in', mat); continue
            v, t, _, _ = marching_cubes(d, 0, spacing=(h,) * 3); v = v + lo; e = 1e-3
            for _ in range(2):
                gr = np.stack([f(v + e * np.eye(3)[k]) - f(v - e * np.eye(3)[k]) for k in range(3)], -1) / (2 * e); v = v - (f(v)[:, None] * norm(gr)).clip(-h / 2, h / 2)
            a = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]]); gr = norm(np.stack([f(v + e * np.eye(3)[k]) - f(v - e * np.eye(3)[k]) for k in range(3)], -1))
            if (np.einsum('ij,ij->i', a, gr[t[:, 0]]) < 0).mean() > .5: t = t[:, ::-1]
            wt = weights(v, s.j, bone or 'hips')
            if bone is None:  # the trunk bends evenly from hips to chest
                u = np.clip((v[:, 1] - s.j['hips'][1] - .02) / .30, 0, 1) * 2; wt[:] = 0; wt[:, 0] = np.clip(1 - u, 0, 1); wt[:, 1] = 1 - np.abs(1 - u); wt[:, 2] = np.clip(u - 1, 0, 1)
            out.append((mat, v, t, wt))
        return s.j, out

def limbs(j, k): return arm_box(j, k, abs(j['hand' + k][0]) - .04)

def hero():
    """White undershirt, jeans, a long day."""
    j = rest(sw=.198, hip=.1, leg=1.0, arm=1.03); w = Who(j); y = j['hips'][1]; T = trunk(j, .185, .118, .122, .138, k=.05); lo, hi = bb(j)
    neck = un(cap((0, y + .44, -.012), j['head'] + L(0, .03, -.005), .062, .056), cap(L(0, y + .5, -.02), L(.13, y + .465, -.015), .045, .02), cap(L(0, y + .5, -.02), L(-.13, y + .465, -.015), .045, .02), k=.03)
    body = un(T, neck, mir(ell(j['armL'] + L(-.022, -.004, 0), (.066, .078, .074))), mir(ell((.082, y + .378, .078), (.088, .06, .042))), k=.028); w.add(body, 'skin', lo, hi, .0125)
    tank = fat(un(T, neck, mir(ell((.082, y + .378, .078), (.088, .06, .042))), ell((0, y + .02, 0), (.146, .1, .122)), k=.028), .010)
    def shirt(p):
        x, yy, z = np.abs(p[..., 0]), p[..., 1] - y, p[..., 2]; fold = .0035 * np.sin(p[..., 1] * 60 + p[..., 0] * 38 + 5 * np.sin(z * 14)) * np.clip((.3 - yy) * 5, 0, 1)
        hole = np.where(z > 0, .395 + x * x * 13, .46 + x * x * 9)
        return np.maximum.reduce([tank(p) + fold, x - (.150 + np.clip(.34 - yy, 0, 1) * .6), np.minimum(yy - hole, 0 * x + 1), .032 - yy])
    w.add(shirt, 'shirt', (-.24, y - .06, -.2), (.24, y + .62, .22), .0095)
    jeans = un(ell((0, y - .035, -.008), (.147, .115, .126)), ell((0, y + .02, -.008), (.15, .07, .124)), k=.04)
    w.add(lambda p: np.maximum(jeans(p), p[..., 1] - y - .045), 'jeans', (-.28, y - .2, -.22), (.28, y + .08, .22), .0115)
    w.add(band(jeans, .017, lambda p: np.abs(p[..., 1] - y - .03) - .021), 'leather', (-.2, y - .02, -.2), (.2, y + .08, .2), .0095); w.add(box((0, y + .03, .136), (.028, .024, .008), .004), 'steel', (-.05, y - .01, .1), (.05, y + .07, .17), .006, 'hips')
    for k in 'LR':
        s = 1 if k == 'L' else -1; h, f = j['hand' + k], j['fore' + k]; w.add(grip(j, k, 1.12), 'skin', *limbs(j, k), .005, 'hand' + k); w.add(shoe(j, k, 1.2, .16, .062), 'boot', *leg_box(j, k, .26), .009, 'foot' + k); w.add(sole(j, k, 1.18), 'rubber', *leg_box(j, k, .06), .009, 'foot' + k)
    hl, hr = j['handL'], j['handR']; box_ = lambda k: arm_box(j, k, abs(j['hand' + k][0]) - .13)
    w.add(un(cap(hl - L(.05, 0, 0), hl, .033, .031), ell(hl - L(.052, 0, 0), (.018, .036, .036)), k=.01), 'skin', *box_('L'), .005, 'handL'); w.add(cyl(hl - L(.05, 0, 0), hl - L(.022, 0, 0), .039, .038, .004), 'leather', *box_('L'), .005, 'handL'); w.add(cyl(hl + L(-.036, .031, 0), hl + L(-.036, .048, 0), .024, .022, .003), 'steel', *box_('L'), .005, 'handL')
    w.add(lambda p: cap(hr + L(.075, 0, 0), hr + L(-.006, 0, 0), .04, .036)(p) - .003 * np.abs(np.sin(p[..., 0] * 95 + p[..., 1] * 26)), 'gauze', *box_('R'), .005, 'handR')
    c = L(0, j['head'][1] + .12, j['head'][2]); S = skull(c, 1.12); w.add(S, 'skin', *head_box(j), .0058, 'head')
    w.add(band(S, .0022, lambda p: np.maximum.reduce([p[..., 1] - c[1] + .034 + np.clip(.055 - np.abs(p[..., 0]), 0, 1) * .3, c[2] - .005 - p[..., 2], c[1] - .125 - p[..., 1]])), 'stubble', *head_box(j), .0058, 'head')
    tuft = [cap(c + L(x, .105 - abs(x) * .3, .062), c + L(x * 1.15 + .008, .128 - abs(x) * .35, .094 - abs(x) * .3), .02, .006) for x in (-.062, -.04, -.018, .004, .026, .048, .066)]
    mess = lambda p: .0035 * np.sin(p[..., 0] * 150 + 9 * np.sin(p[..., 1] * 45)) * np.sin(p[..., 1] * 120 + p[..., 2] * 60) + .002 * np.sin(p[..., 0] * 260 + p[..., 2] * 190)
    hair = (un(band(S, .0125, lambda p: np.maximum(c[1] + .066 - np.clip(-(p[..., 2] - c[2] - .05), 0, .5) * 1.05 - p[..., 1], c[1] - .075 - p[..., 1])), *tuft, k=.012)); w.add(lambda p: hair(p) + mess(p), 'hair_dark', *head_box(j), .0052, 'head')
    eyes(w, j, c, 'iris_blue', 'hair_dark'); return w

def eyes(w, j, c, iris, brow, down=.004, skin='skin'):
    w.add(mir(ell(c + L(.034, .008, .0705), (.0165, .0165, .0165))), 'eyewhite', *head_box(j), .0042, 'head'); w.add(mir(ell(c + L(.033, .0075, .0842), (.0068, .0068, .0034))), iris, *head_box(j), .0028, 'head')
    w.add(mir(un(cap(c + L(.017, .0155, .0855), c + L(.034, .0195, .0875), .0042), cap(c + L(.034, .0175, .0878), c + L(.053, .0125, .076), .0052), k=.003)), skin, *head_box(j), .0035, 'head')
    w.add(mir(un(cap(c + L(.014, .031 - down, .0905), c + L(.036, .0405, .0885), .0052, .0055), cap(c + L(.036, .0405, .0885), c + L(.058, .034, .071), .0055, .003), k=.003)), brow, *head_box(j), .0042, 'head')
    w.add(un(cap(c + L(-.021, -.0655, .0885), c + L(0, -.0635, .094), .004), cap(c + L(0, -.0635, .094), c + L(.021, -.0655, .0885), .004), cap(c + L(-.015, -.074, .089), c + L(.015, -.074, .089), .0052), k=.003), 'lips', *head_box(j), .0038, 'head')

def villain():
    """Black suit, blood-red shirt, black gloves, slicked white hair, dark glasses."""
    j = rest(sw=.178, hip=.094, leg=1.05, arm=1.05); w = Who(j); y = j['hips'][1]; T = trunk(j, .165, .105, .112, .128, k=.05); lo, hi = bb(j)
    neck = cap((0, y + .44, -.01), j['head'] + L(0, .03, -.004), .054, .049); w.add(neck, 'pale', (-.1, y + .4, -.1), (.1, y + .72, .1), .009, 'neck')
    jac = un(fat(T, .02), mir(ell(j['armL'] + L(-.012, -.002, 0), (.074, .08, .078))), cap((0, y - .06, 0), (0, y + .1, 0), .137, .118), k=.035)
    fold = lambda p: .0045 * np.sin(p[..., 0] * 95 + 4 * np.sin(p[..., 1] * 30 + p[..., 2] * 22)) * (np.exp(-((np.abs(p[..., 0]) - j['foreL'][0]) / .07) ** 2) + .8 * np.exp(-((np.abs(p[..., 0]) - j['handL'][0] + .05) / .05) ** 2)) + .004 * np.sin(p[..., 1] * 70 + p[..., 0] * 45) * np.exp(-((p[..., 1] - y - .15) / .09) ** 2) * (np.abs(p[..., 0]) < .2)
    vee = lambda p: np.maximum.reduce([np.abs(p[..., 0]) - np.clip(p[..., 1] - y - .19, 0, 1) * .27, .02 - p[..., 2], p[..., 1] - y - .52])
    w.add(lambda p: np.maximum.reduce([jac(p) + fold(p), (y - .085) - p[..., 1], np.abs(p[..., 0]) - j['handL'][0] + .012, -vee(p), p[..., 1] - y - .505 - np.clip(np.abs(p[..., 0]) - .08, 0, .1) * 2]), 'suit', lo, hi, .0115)
    w.add(band(jac, .011, lambda p: np.maximum.reduce([np.abs(np.abs(p[..., 0]) - np.clip(p[..., 1] - y - .19, 0, 1) * .27 - .026) - .024 - np.clip(p[..., 1] - y - .33, -.1, .12) * .12, .02 - p[..., 2], p[..., 1] - y - .49, y + .2 - p[..., 1]])), 'satin', (-.2, y + .15, 0), (.2, y + .55, .2), .0075, None)
    sh = fat(T, .012); w.add(lambda p: np.maximum(sh(p), np.maximum(np.abs(p[..., 0]) - .1, y + .17 - p[..., 1])), 'redshirt', (-.14, y + .13, -.02), (.14, y + .56, .2), .0085, None)
    w.add(un(*[box(L(s * .036, y + .528, .062), (.034, .019, .006), .005, pitch=-.5, yaw=s * .35, roll=s * .55) for s in (1, -1)], both(cyl((0, y + .5, -.012), (0, y + .565, -.004), .068, .063), lambda p: .035 - (p[..., 2] + .02) if 0 else p[..., 2] - .04)), 'redshirt', (-.12, y + .46, -.12), (.12, y + .6, .13), .0065, 'neck')
    w.add(un(ell((0, y + .505, .094), (.018, .016, .014)), cap(L(0, y + .49, .1), L(0, y + .38, .122), .011, .017), cap(L(0, y + .38, .122), L(0, y + .2, .128), .017, .025), k=.006), 'satin', (-.06, y + .15, .04), (.06, y + .56, .18), .0065, None)
    legs = ell((0, y - .035, -.008), (.134, .13, .118))
    w.add(lambda p: np.maximum(legs(p), p[..., 1] - y - .05), 'suit', (-.26, y - .2, -.2), (.26, y + .08, .2), .0115)
    for k in 'LR':
        w.add(grip(j, k, 1.04), 'glove', *limbs(j, k), .005, 'hand' + k); h, q = j['hand' + k], L(1 if k == 'L' else -1, 0, 0); b = arm_box(j, k, abs(h[0]) - .13); w.add(cyl(h - q * .035, h + q * .008, .037, .036, .004), 'redshirt', *b, .005, 'hand' + k); w.add(cyl(h - q * .085, h - q * .022, .047, .045, .008), 'suit', *b, .005, 'hand' + k)
        w.add(shoe(j, k, 1.06, .11, .046, 1.1), 'patent', *leg_box(j, k, .24), .0085, 'foot' + k); w.add(sole(j, k, 1.03, 1.1), 'rubber', *leg_box(j, k, .06), .009, 'foot' + k)
    c = L(0, j['head'][1] + .12, j['head'][2]); S = skull(c, .94); w.add(S, 'pale', *head_box(j), .0056, 'head'); eyes(w, j, c, 'iris_ice', 'hair_white', .008, 'pale')
    rid = lambda p: .0013 * np.sin(np.arctan2(p[..., 0], p[..., 1] - c[1] + .05) * 46 + 6 * np.sin(p[..., 2] * 9))
    w.add(un(band(S, .016, lambda p: np.maximum(c[1] + .073 - np.clip(-(p[..., 2] - c[2] - .06), 0, .5) * 1.0 - p[..., 1], c[1] - .08 - p[..., 1])), ell(c + L(0, .095, .03), (.06, .03, .055)), ell(c + L(0, -.03, -.1), (.062, .07, .03)), k=.02), 'hair_white', *head_box(j), .0058, 'head'); f0 = w.parts[-1][0]; w.parts[-1] = (lambda p: f0(p) + rid(p),) + w.parts[-1][1:]
    w.add(mir(box(c + L(.034, .009, .101), (.026, .0165, .0035), .003, yaw=.16)), 'shades', *head_box(j), .0038, 'head'); w.add(un(cap(c + L(-.012, .017, .107), c + L(.012, .017, .107), .003), mir(cap(c + L(.06, .017, .096), c + L(.088, .014, -.005), .003))), 'steel', *head_box(j), .0035, 'head')
    w.add(cap(c + L(.052, -.02, .0835), c + L(.034, -.062, .0855), .0022), 'lips', *head_box(j), .003, 'head'); return w

def load(name):
    f = os.path.join(WORK, name + '.pkl')
    if not os.path.exists(f) or os.path.getmtime(f) < os.path.getmtime(os.path.abspath(__file__)): pickle.dump({'hero': hero, 'villain': villain}[name]().bake(), open(f, 'wb'))
    return pickle.load(open(f, 'rb'))

# ------------------------------------------------------------ posing, in Blender's axes with the body facing +y
AX = np.array([[-1, 0, 0], [0, 0, 1], [0, 1, 0.]])   # x to the body's left is -x here; z forward is +y; y up is z
unit = lambda v: np.asarray(v, float) / max(np.linalg.norm(v), 1e-9)
def frame(d, p):
    d = unit(d); p = np.asarray(p, float); p = unit(p - d * (p @ d)); return np.stack([d, p, np.cross(d, p)], 1)
def turn(axis, deg):
    a = np.radians(deg); u = unit(axis); K = np.array([[0, -u[2], u[1]], [u[2], 0, -u[0]], [-u[1], u[0], 0]]); return np.eye(3) + np.sin(a) * K + (1 - np.cos(a)) * K @ K

def pose(name, hips, facing=(0, 1, 0), up=(0, 0, 1), spine=(0, 0, 0), chest=(0, 0, 0), head=None, look=None, hands={}, feet={}):
    """hands['L'] = (wrist, thumb direction, finger direction); feet['L'] = (ankle, toe direction, up from the sole). spine/chest: pitch, roll, yaw in degrees."""
    j, parts = load(name); J = {k: AX @ v for k, v in j.items()}; base = frame((0, 1, 0), (0, 0, 1)); R0 = frame(facing, up) @ base.T; G = {}
    def bone(b, R, at): G[b] = (R, np.asarray(at, float) - R @ J[b])
    def to(b, x): R, t = G[b]; return R @ x + t
    e = lambda a: turn((0, 0, 1), a[2]) @ turn((0, 1, 0), a[1]) @ turn((1, 0, 0), -a[0])
    bone('hips', R0, hips); R1 = R0 @ e(spine); bone('spine', R1, to('hips', J['spine'])); R2 = R1 @ e(chest); bone('chest', R2, to('spine', J['chest'])); at = to('chest', J['neck'])
    Rn = R2 @ e([-.35 * (spine[0] + chest[0]), 0, 0]); bone('neck', Rn, at); at = to('neck', J['head'])
    if look is not None: Rh = frame(np.asarray(look) - at, up if head is None else head) @ base.T
    else: Rh = Rn @ e(head or (0, 0, 0))
    bone('head', Rh, at)
    for k in 'LR':
        s = -1 if k == 'L' else 1
        for a in ('arm', 'fore'): bone(a + k, R2, to('chest', J[a + k]))
        for a in ('thigh', 'shin'): bone(a + k, R0, to('hips', J[a + k]))
        if k in hands: wrist, thumb, fing = hands[k][:3]; bone('hand' + k, frame(fing, thumb) @ frame((s, 0, 0), (0, 1, 0)).T, wrist)
        else: bone('hand' + k, R2, to('chest', J['hand' + k]))
        if k in feet: ank, toe = feet[k][:2]; bone('foot' + k, frame(toe, feet[k][2] if len(feet[k]) > 2 else (0, 0, 1)) @ base.T, ank)
        else: bone('foot' + k, R0, to('hips', J['foot' + k]))
    Rs = np.array([G[b][0] for b in BONES]); ts = np.array([G[b][1] for b in BONES]); out = []
    for mat, v, t, w in parts:
        p = v @ AX.T; q = np.einsum('bij,vj->vbi', Rs, p) + ts; out.append((mat, np.einsum('vb,vbi->vi', w, q), t[:, ::-1] if np.linalg.det(AX) < 0 else t))
    return {'parts': out, 'at': lambda b, x: G[b][0] @ x + G[b][1], 'J': J, 'G': G}

def held(P, k, r=1.0):
    """Where the thing in a hand is: its middle, the fingers' way and the thumb's way."""
    s = -1 if k == 'L' else 1; R, t = P['G']['hand' + k]; c = R @ (P['J']['hand' + k] + np.array([s * .086, 0, -.024]) * r) + t; return c, R @ np.array([s, 0, 0.]), R @ np.array([0, 1., 0])

if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(2) as x:
        for n, r in zip(('hero', 'villain'), x.map(load, ('hero', 'villain'))): print(n, sum(len(p[1]) for p in r[1]))
