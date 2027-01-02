"""The two of them as the game shows them: the mockup's hero and villain (Art/HardShoulder/source/cast.py) with better hair, hands, boots and
clothes. Built y up and facing +z, like there. paint() colours what one material alone can't: beard, cheeks, dirt and blood."""
import os, pickle
import numpy as np
import cast
from cast import L, norm, cap, ell, box, cyl, un, cut, both, fat, mir, rest, trunk, band, bb, leg_box, arm_box, skull, head_box, limbs, Who, WORK

def step(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def wobble(p, s, k=0.): return (np.sin(p[..., 0] * s + 3.1 * np.sin(p[..., 1] * s * .43 + k) + k) * np.sin(p[..., 1] * s * 1.13 + 2.3 * np.sin(p[..., 2] * s * .57 + k)) + np.sin(p[..., 2] * s * .91 + 2.7 * np.sin(p[..., 0] * s * .37 - k))) * .5
def tube(a, b, ra, rb, wall=.004, deep=.05, r=.002):
    """A sleeve or a cuff, open at a: one looks a little way into it."""
    a, b = L(*a), L(*b); u = (b - a) / np.linalg.norm(b - a); return cut(cyl(a, b, ra, rb, r), cyl(a - u * .02, a + u * deep, ra - wall, ra - wall - (ra - rb) * .5, .001))

# ---------------------------------------------------------------- heads

def ears(c): return mir(un(ell(c + L(.0845, .002, -.008), (.0085, .031, .019)), ell(c + L(.087, -.024, -.002), (.0065, .011, .009)), k=.006))
def ear_holes(c): return mir(un(ell(c + L(.0945, .004, -.004), (.0055, .019, .0105)), ell(c + L(.0925, -.01, .002), (.007, .008, .007)), k=.004))

def face(c, jaw, brow=0.):
    """skull() with cheekbones, a brow, a mouth that is a mouth, and ears."""
    f = un(skull(c, jaw), mir(ell(c + L(.052, -.014, .060), (.022, .013, .022), yaw=.5)), cap(c + L(-.03, .037 + brow, .086), c + L(.03, .037 + brow, .086), .0085), k=.016)
    f = un(f, ell(c + L(0, -.100, .083), (.019, .014, .012)), cap(c + L(-.019, -.0785, .0815), c + L(.019, -.0785, .0815), .0048), cap(c + L(-.018, -.0640, .0840), c + L(.018, -.0640, .0840), .0036), k=.009)
    f = cut(f, mir(ell(c + L(.0065, -.0345, .1125), (.0036, .0032, .006), pitch=.5)))  # nostrils
    f = un(cut(f, un(cap(c + L(-.020, -.0712, .0985), c + L(0, -.0700, .1020), .0021), cap(c + L(0, -.0700, .1020), c + L(.020, -.0712, .0985), .0021))), ears(c), k=.004)
    return cut(f, ear_holes(c), .002)

def eyes(w, j, c, iris, skin, lid=.0, tight=0.):
    b = head_box(j); w.add(mir(ell(c + L(.034, .008, .0705), (.0165, .0165, .0165))), 'eyewhite', *b, .004, 'head')
    w.add(mir(ell(c + L(.0330, .0075, .0838), (.0073, .0073, .0036))), iris, *b, .0025, 'head'); w.add(mir(ell(c + L(.0330, .0075, .0865), (.0034, .0034, .0016))), 'pupil', *b, .0014, 'head')
    up = un(cap(c + L(.0165, .0140 - lid, .0858), c + L(.034, .0188 - lid, .0882), .0046), cap(c + L(.034, .0188 - lid, .0882), c + L(.0535, .0118 - lid, .0765), .0052), k=.004)
    low = un(cap(c + L(.0175, .0030 + tight, .0850), c + L(.034, -.0045 + tight, .0868), .0036), cap(c + L(.034, -.0045 + tight, .0868), c + L(.0525, .0035 + tight, .0765), .0040), k=.004); w.add(mir(un(up, low)), skin, *b, .003, 'head')
    w.add(mir(un(cap(c + L(.0165, .0108 - lid, .0882), c + L(.034, .0152 - lid, .0915), .0013), cap(c + L(.034, .0152 - lid, .0915), c + L(.0540, .0088 - lid, .0790), .0015))), 'pupil', *b, .0018, 'head')  # lashes

def brows(w, j, c, mat, inner, outer, thick=1.):
    hairs = lambda p: .0009 * np.sin((np.abs(p[..., 0]) * 1.2 - p[..., 1]) * 900)
    f = mir(un(cap(c + L(.0135, inner, .0935), c + L(.038, outer, .0915), .0050 * thick, .0058 * thick), cap(c + L(.038, outer, .0915), c + L(.0600, outer - .0085, .0720), .0055 * thick, .0024 * thick), k=.003)); w.add(lambda p: f(p) + hairs(p), mat, *head_box(j), .0032, 'head')

def scalp(S, c, line, thick, strands):
    """Hair that grows out of the head: nothing at the line it starts at, thick where there is a lot of it. line(p) > 0: there is some."""
    def f(p):
        a = line(p); t = thick(p) * step(0, .030, a); return np.maximum(S(p) - t - strands(p) * np.clip(t / .008, 0, 1) - .0004, -a)
    return f

# ---------------------------------------------------------------- hands. q: x along the fingers, y out of the back of the hand, z towards the thumb

def hand(j, k, r):
    c = j['hand' + k]; s = 1 if k == 'L' else -1; q = lambda x, y, z: c + L(s * x, y, z) * r; F = []; J = []
    for i, z in enumerate((.0345, .0118, -.0113, -.0330)):
        t = (1, 1.06, 1.01, .88)[i]; w = (.0112, .0116, .0112, .0098)[i] * r
        a, b, d, e = q(.080, .007, z), q(.1135 * t, -.0105, z), q(.1075 * t, -.0455, z), q(.080, -.0545, z)
        F.append(un(cap(a, b, w * 1.05, w * .97), cap(b, d, w * .96, w * .88), cap(d, e, w * .88, w * .76), ell(b + L(0, .0008, 0), (w * 1.10, w * 1.08, w * 1.05)), ell(d, (w * 1.0, w * 1.0, w * .98)), k=.0035)); J.append(ell(q(.0835, .0125, z), (.0130 * r, .0105 * r, .0098 * r)))
    palm = un(box(q(.046, .001, .0), (.045 * r, .0165 * r, .0435 * r), .015 * r), cap(q(-.012, 0, 0), q(.03, 0, 0), .0255 * r, .0265 * r), ell(q(.034, -.011, .030), (.032 * r, .0165 * r, .019 * r)), ell(q(.045, -.011, -.028), (.034 * r, .014 * r, .015 * r)), *J, k=.011)
    for z in (.024, .0005, -.022): palm = cut(palm, cap(q(.062, .0235, z * .8), q(.088, .0225, z), .0035 * r), 0)
    thumb = un(cap(q(.026, -.008, .038), q(.060, -.032, .0515), .0150 * r, .0122 * r), cap(q(.060, -.032, .0515), q(.0935, -.0495, .0405), .0120 * r, .0096 * r), ell(q(.060, -.031, .0520), (.0135 * r, .0130 * r, .0128 * r)), k=.006)
    return un(un(palm, thumb, k=.010), un(*F), k=.006), q, s

def open_box(j, k): return arm_box(j, k, abs(j['hand' + k][0]) - .15)

def boot(j, k, top=.175, wide=1., toe=1., heel=.026, slim=1.):
    """What is above the sole, the sole, and where the laces go."""
    x = j['foot' + k][0]; q = lambda a, b, c: L(x + a * wide, b, c)
    up = un(ell(q(0, .058, -.034), (.043 * wide, .060, .052)), ell(q(0, .050, .078 * toe), (.047 * wide, .040 * slim, .082 * toe)), cap(q(0, .075, -.012), q(0, top, -.020), .046 * wide, .050 * wide), cap(q(0, .088, .010), q(0, .062, .070 * toe), .037 * wide, .034 * wide), k=.028)
    foot = un(ell(q(0, 0, -.036), (.049 * wide, .3, .058)), ell(q(0, 0, .085 * toe), (.054 * wide, .3, .089 * toe)), cap(q(0, 0, -.03), q(0, 0, .07 * toe), .040 * wide), k=.03)
    def under(p):
        lug = .0035 * (np.sin(p[..., 2] * 330) > 0) * (p[..., 1] < .006); arch = .010 * step(.022, .012, np.abs(p[..., 2] - .012)); return np.maximum(foot(p) + lug * .6, np.maximum(p[..., 1] - heel, -.006 + arch - p[..., 1]))
    return both(up, lambda p: heel - .004 - p[..., 1]), under, q

def laces(q, n=5, r=.0027, top=.160, toe=1.):
    out = []
    for i in range(n):
        t = i / (n - 1); y, z = .088 + (top - .088) * t, .058 * toe - .032 * min(1, t * 1.7) + (.004 if t > .5 else 0); w = .019
        out += [cap(q(-w, y, z), q(w, y + .012, z + .001), r), cap(q(w, y, z), q(-w, y + .012, z + .001), r)]
    return un(*out, cap(q(0, top + .01, .028), q(.030, top - .016, .034), r), cap(q(0, top + .01, .028), q(-.028, top - .018, .036), r))

# ---------------------------------------------------------------- the driver

def hero():
    """A white undershirt that has seen better days, a shoulder holster, jeans, work boots."""
    j = rest(sw=.192, hip=.1, leg=1.0, arm=1.03); w = Who(j); y = j['hips'][1]; T = trunk(j, .178, .112, .118, .136, k=.05); lo, hi = bb(j)
    neck = un(cap((0, y + .44, -.012), j['head'] + L(0, .03, -.005), .060, .055), *[cap(L(0, y + .525, -.022), L(s * .135, y + .470, -.016), .043, .020) for s in (1, -1)], k=.03)
    chest = mir(ell((.074, y + .380, .070), (.080, .052, .036))); deltoid = mir(un(ell(j['armL'] + L(-.022, .000, 0), (.060, .070, .066)), cap(j['armL'] + L(-.02, -.02, 0), j['armL'] + L(.022, -.052, .002), .050, .046), k=.02))
    neckline = un(mir(cap((.014, y + .470, .085), (.120, y + .497, .035), .0085)), mir(cap((.026, y + .58, .030), (.010, y + .475, .078), .0095)), k=.008)
    body = un(un(T, neck, deltoid, chest, k=.026), neckline, k=.012); body = cut(body, mir(cyl(j['armL'] + L(.030, -.075, .002), j['armL'] + L(.060, -.135, .004), .060, .060)), .004)
    w.add(body, 'skin', lo, hi, .0115)
    tank = fat(un(T, neck, chest, ell((0, y + .02, 0), (.146, .1, .122)), k=.028), .0075)
    def shirt(p):
        x, yy, z = np.abs(p[..., 0]), p[..., 1] - y, p[..., 2]; low = np.clip((.30 - yy) * 5, 0, 1)
        fold = (.0050 * np.sin(p[..., 1] * 52 + p[..., 0] * 40 + 4 * np.sin(z * 14 + p[..., 0] * 6)) + .0022 * np.sin(p[..., 1] * 120 - p[..., 0] * 60)) * low + .0008 * np.sin(p[..., 0] * 420) * (1 - low * .5)
        hole = np.where(z > 0, .382 + x * x * 13, .46 + x * x * 9); arm = x - (.140 + np.clip(.36 - yy, 0, 1) * .62)
        hem = -.0032 * (step(.010, .006, np.abs(yy - hole + .009)) * (x < .15) + step(.010, .006, np.abs(arm + .009)) * (yy > .2))
        return np.maximum.reduce([tank(p) + fold * .8 + hem, arm, yy - hole, .032 - yy])
    w.add(shirt, 'shirt', (-.24, y - .06, -.2), (.24, y + .62, .22), .0085)
    strap = fat(un(T, neck, deltoid, chest, k=.028), .0125)
    def rig_(p):  # over both shoulders, crossed at the back
        x, yy, z = np.abs(p[..., 0]), p[..., 1] - y, p[..., 2]; line = np.where(z > -.02, x - (.116 + .03 * np.clip(.42 - yy, 0, .2) * 5 * .4), x - (.114 - np.clip(.47 - yy, 0, .3) * .66)); return np.maximum.reduce([strap(p), np.abs(line) - .0125, np.where(z > -.02, .275, .30) - yy, yy - .60])
    w.add(rig_, 'strap', (-.24, y + .2, -.2), (.24, y + .62, .2), .008); w.add(mir(box((.121, y + .385, .118), (.017, .012, .004), .002, pitch=-.15, yaw=.35)), 'steel', (-.2, y + .3, .06), (.2, y + .47, .16), .0048)
    w.add(both(fat(body, .0034), lambda p: np.maximum.reduce([np.abs(p[..., 1] - y - .378 - np.abs(p[..., 0]) * 1.55) * .54 - .0024 - .0009 * np.sin(p[..., 1] * 1500), .03 - p[..., 2], p[..., 1] - y - .53])), 'steel', (-.12, y + .34, .0), (.12, y + .55, .2), .0034)
    w.add(un(box((.002, y + .366, .130), (.010, .0165, .002), .0018), box((-.007, y + .369, .133), (.010, .0165, .002), .0018, roll=.3)), 'steel', (-.04, y + .33, .1), (.04, y + .40, .16), .0034)
    jeans = un(ell((0, y - .035, -.008), (.145, .112, .124)), ell((0, y + .02, -.008), (.147, .07, .122)), k=.04)
    def denim(p): return np.maximum(jeans(p) + .0024 * np.sin(p[..., 1] * 95 + np.abs(p[..., 0]) * 55) * step(.0, .09, np.abs(p[..., 0])) - .003 * step(.006, .003, np.abs(p[..., 0])) * (p[..., 2] > 0), p[..., 1] - y - .045)
    w.add(denim, 'jeans', (-.28, y - .2, -.22), (.28, y + .08, .22), .0105); w.add(band(jeans, .0055, lambda p: np.maximum(np.abs(np.abs(p[..., 0]) - .085) - .007, np.abs(p[..., 1] - y - .022) - .034)), 'jeans', (-.2, y - .05, -.2), (.2, y + .1, .2), .008)
    w.add(band(jeans, .0135, lambda p: np.abs(p[..., 1] - y - .03) - .0195), 'leather', (-.2, y - .02, -.2), (.2, y + .08, .2), .0085); w.add(cut(box((0, y + .03, .134), (.027, .023, .006), .005), box((0, y + .03, .139), (.017, .013, .006), .003)), 'steel', (-.05, y - .01, .1), (.05, y + .07, .17), .005, 'hips')
    for k in 'LR':
        f, q, s = hand(j, k, 1.12); bx = limbs(j, k); ob = open_box(j, k); lx = lambda p, s=s, h=j['hand' + k][0]: (p[..., 0] - h) * s / 1.12
        # Gloves without fingers. On the left a watch, on the right what is left of a bandage
        w.add(both(f, lambda p, lx=lx: .070 - lx(p)), 'skin', *bx, .0046, 'hand' + k); edge = lambda p, lx=lx, h=j['hand' + k]: lx(p) - .0985 + .016 * step(.010, .030, p[..., 1] * 0 + np.abs(p[..., 1] - h[1]) * (p[..., 1] < h[1])) 
        seam = lambda p, lx=lx: -.0014 * step(.0045, .002, np.abs(lx(p) - .0945)); w.add(lambda p, f=f, e=edge, sm=seam: np.maximum(f(p) - .0026 + .0008 * wobble(p, 210) + sm(p), e(p)), 'glove_tan', *bx, .0046, 'hand' + k)
        w.add(tube(q(-.062, 0, 0), q(-.004, 0, 0), .0430, .0340, .0070, .040), 'glove_tan', *ob, .0046, 'hand' + k); w.add(both(tube(q(-.064, 0, 0), q(-.056, 0, 0), .0448, .0440, .008, .01), lambda p: p[..., 0] * 0 - 1), 'stitch', *ob, .0036, 'hand' + k)
        w.add(ell(q(-.016, 0, 0), (.004, .034, .034)), 'black', *ob, .005, 'hand' + k)  # what one sees in there
        if k == 'L':
            w.add(cyl(q(-.040, 0, 0), q(-.022, 0, 0), .0405, .0390, .003), 'leather', *ob, .0046, 'handL'); w.add(cyl(q(-.031, .034, 0), q(-.031, .0455, 0), .0195, .0180, .002), 'steel', *ob, .0036, 'handL'); w.add(cyl(q(-.031, .0450, 0), q(-.031, .0468, 0), .0155, .0150, .0005), 'black', *ob, .0028, 'handL'); w.add(un(cap(q(-.031, .0474, 0), q(-.023, .0474, .002), .0009), cap(q(-.031, .0474, 0), q(-.033, .0474, .0105), .0008)), 'signwhite', *ob, .0016, 'handL')
        else:
            turn = lambda p, h=j['handR'], lx=lx: lx(p) * 62 + np.arctan2(p[..., 2] - h[2], p[..., 1] - h[1]) * .22
            wrap = lambda p, t=turn: .0036 * np.abs(t(p) - np.floor(t(p)) - .12) + .0007 * np.sin(p[..., 2] * 700)
            cf = cap(q(-.044, 0, 0), q(.012, 0, 0), .0455, .0400); roll = un(lambda p, f=f: f(p) - .0062, cf, k=.012)
            w.add(lambda p, lx=lx: np.maximum(roll(p) + wrap(p), np.maximum(lx(p) - .072, -.046 - lx(p))), 'gauze', *ob, .0044, 'handR')
            w.add(ell(q(-.046, 0, 0), (.0045, .035, .035)), 'black', *ob, .0044, 'handR')
            w.add(un(cap(q(-.030, .040, .010), q(-.050, .056, .020), .0045, .0035), cap(q(-.050, .056, .020), q(-.072, .050, .034), .0035, .0015), k=.004), 'gauze', *ob, .0036, 'handR')
        up, under, fq = boot(j, k, .178, 1.16); lb = leg_box(j, k, .30); w.add(cut(up, cyl(fq(0, .150, -.020), fq(0, .2, -.020), .046, .046)), 'boot', *lb, .0076, 'foot' + k); w.add(under, 'rubber', *leg_box(j, k, .06), .0066, 'foot' + k); w.add(laces(fq, 5), 'gauze', *lb, .0044, 'foot' + k)
        w.add(both(fat(up, .0035), lambda p: np.maximum(.100 - p[..., 2], p[..., 1] - .085)), 'boot_dark', *lb, .0066, 'foot' + k); w.add(tube(fq(0, .262, -.024), fq(0, .158, -.020), .069, .065, .0125, .045), 'jeans', *lb, .0076, 'foot' + k); w.add(tube(fq(0, .150, -.020), fq(0, .186, -.021), .0705, .0700, .009, .02), 'jeans_light', *lb, .0076, 'foot' + k); w.add(ell(fq(0, .212, -.022), (.06, .004, .06)), 'black', *lb, .007, 'foot' + k)
    c = L(0, j['head'][1] + .12, j['head'][2]); S = face(c, 1.10); b = head_box(j); w.add(S, 'skin', *b, .0052, 'head')
    def line(p):  # short, a little further back over the temples
        x, yy, z = np.abs(p[..., 0]), p[..., 1] - c[1], p[..., 2] - c[2]; front = .070 - .9 * np.clip(x - .030, 0, .05) * 0 + .018 * step(.022, .046, x) - .020 * step(.060, .074, x); side = np.where(z > .012, .012 + (z - .012) * 1.5, -.052 - z * .2); edge = np.where(z > .045, front, np.where(x > .05, np.minimum(side, front), side)); return yy - edge - .004 * np.sin(p[..., 0] * 210) * (z > .03)
    def thick(p): yy, z = p[..., 1] - c[1], p[..., 2] - c[2]; return .0035 + .0145 * step(.035, .088, yy) + .006 * step(.055, .100, yy) * step(-.02, .05, z)
    tufts = un(*[cap(c + L(x, .100 - abs(x) * .32, .052 - abs(x) * .2), c + L(x * 1.12 + .006, .121 - abs(x) * .42 + .004 * np.sin(x * 210), .084 - abs(x) * .45), .0125, .0035) for x in np.linspace(-.052, .056, 9)], k=.004)
    strands = lambda p: .0026 * wobble(p, 170, .7) + .0016 * np.sin(p[..., 0] * 420 + 5 * np.sin(p[..., 2] * 60)) + .0014 * np.sin(p[..., 1] * 300 + p[..., 2] * 240); hair = scalp(S, c, line, thick, strands)
    w.add(un(hair, lambda p: tufts(p) + strands(p) * .7, k=.007), 'hair_dark', *b, .0046, 'head'); eyes(w, j, c, 'iris_blue', 'skin', .0012, .0012); brows(w, j, c, 'hair_dark', .0300, .0385); return w

# ---------------------------------------------------------------- the assassin

def villain():
    """A black suit, a blood-red shirt, black gloves, white hair combed straight back, dark glasses."""
    j = rest(sw=.178, hip=.094, leg=1.05, arm=1.05); w = Who(j); y = j['hips'][1]; T = trunk(j, .163, .103, .110, .126, k=.05); lo, hi = bb(j)
    neck = un(cap((0, y + .44, -.01), j['head'] + L(0, .03, -.004), .053, .048), mir(cap((.030, y + .60, .028), (.012, y + .52, .060), .009)), ell(j['head'] + L(0, -.035, .046), (.010, .012, .009)), k=.012); w.add(neck, 'pale', (-.1, y + .4, -.1), (.1, y + .72, .1), .008, 'neck')
    pads = mir(un(ell(j['armL'] + L(-.016, .004, 0), (.070, .074, .074)), cap(j['armL'] + L(-.05, .030, -.004), j['armL'] + L(.012, .018, -.002), .052, .046), cap(j['armL'] + L(-.02, -.02, 0), j['armL'] + L(.030, -.066, .002), .060, .056), k=.02))
    jac = un(fat(T, .019), pads, cap((0, y - .06, 0), (0, y + .1, 0), .136, .114), k=.030); jac = cut(jac, mir(cyl(j['armL'] + L(.033, -.072, .002), j['armL'] + L(.065, -.142, .004), .0485, .0485)), .003)
    fold = lambda p: .0040 * np.sin(p[..., 1] * 74 + np.abs(p[..., 0]) * 62 + 2 * np.sin(p[..., 0] * 19)) * np.exp(-((p[..., 1] - y - .16) / .075) ** 2) + .0030 * np.sin(p[..., 1] * 60 - np.abs(p[..., 0]) * 90) * step(.13, .2, np.abs(p[..., 0])) + .0022 * step(.0035, .001, np.abs(np.abs(p[..., 0]) - .152 + np.clip(p[..., 1] - y - .40, 0, .2) * .25)) * (p[..., 1] > y + .36)
    open_ = lambda p: np.clip(p[..., 1] - y - .185, 0, 1) * .262  # how far apart the two sides are
    vee = lambda p: np.maximum.reduce([np.abs(p[..., 0]) - open_(p), .02 - p[..., 2], p[..., 1] - y - .52])
    w.add(lambda p: np.maximum.reduce([jac(p) + fold(p), (y - .085) - p[..., 1], -vee(p), p[..., 1] - y - .507 - np.clip(np.abs(p[..., 0]) - .08, 0, .1) * 2]), 'suit', lo, hi, .0105)
    def lapel(p):
        x, yy, z = np.abs(p[..., 0]) - open_(p), p[..., 1] - y, p[..., 2]; wide = .010 + .046 * step(.185, .375, yy) - .030 * step(.408, .400, yy) * 0; notch = np.maximum(np.abs(yy - .405 - x * .35) - .0042, .020 - x); wide = np.where(yy > .405 + x * .35, .038, wide + .006 * step(.34, .40, yy)); return np.maximum.reduce([x - wide, -.004 - x, .012 - z, yy - .512, .188 - yy, -notch])
    w.add(lambda p: np.maximum(jac(p) - .0080, lapel(p)), 'lapel', (-.2, y + .15, 0), (.2, y + .55, .2), .0062, None)
    col = both(cut(fat(jac, .010), fat(jac, -.004)), lambda p: np.maximum.reduce([p[..., 2] - .016, y + .462 - p[..., 1], np.abs(p[..., 0]) - .105, p[..., 1] - y - .515])); w.add(col, 'lapel', (-.14, y + .42, -.16), (.14, y + .56, .06), .0065, None)
    sh = fat(T, .0115); w.add(lambda p: np.maximum(sh(p) + .0016 * np.sin(p[..., 1] * 110 + np.abs(p[..., 0]) * 90), np.maximum(np.abs(p[..., 0]) - .1, y + .17 - p[..., 1])), 'redshirt', (-.14, y + .13, -.02), (.14, y + .56, .2), .0078, None)
    w.add(un(*[box(L(s * .0335, y + .530, .062), (.033, .0195, .0042), .004, pitch=-.45, yaw=s * .38, roll=s * .60) for s in (1, -1)], cut(cyl((0, y + .498, -.014), (0, y + .566, -.005), .070, .0625), cyl((0, y + .48, -.014), (0, y + .59, -.004), .0615, .0555))), 'redshirt', (-.12, y + .46, -.12), (.12, y + .6, .13), .0056, 'neck')
    tie = un(box((0, y + .504, .0935), (.0165, .0155, .010), .006), cap(L(0, y + .487, .098), L(0, y + .37, .121), .0115, .018), cap(L(0, y + .37, .121), L(0, y + .18, .125), .018, .025), k=.005); w.add(lambda p: np.maximum(tie(p), np.abs(p[..., 2] - .096 - np.clip(y + .49 - p[..., 1], 0, .12) * .20) - .0105) - .0006 * np.sin((p[..., 0] + p[..., 1]) * 520), 'satin', (-.06, y + .15, .04), (.06, y + .56, .18), .0054, None)
    w.add(box((0, y + .342, .1385), (.0175, .0026, .003), .0015, pitch=-.1), 'gold', (-.04, y + .32, .10), (.04, y + .37, .17), .0032, None)
    w.add(both(fat(jac, .0060), lambda p: np.maximum(np.abs(p[..., 1] - y - .352 - (p[..., 0] - .10) * .10) - .0085, np.abs(p[..., 0] - .104) - .027)), 'suit', (.05, y + .30, .0), (.16, y + .40, .2), .0052, None); w.add(both(fat(jac, .0068), lambda p: np.maximum(y + .356 - p[..., 1], p[..., 1] - y - .372 - .013 * np.sin((p[..., 0] - .083) * 150) * (p[..., 0] > .084) * (p[..., 0] < .125) + .2 * np.clip(np.abs(p[..., 0] - .104) - .020, 0, 1))), 'redshirt', (.05, y + .33, .0), (.16, y + .42, .2), .0044, None)
    w.add(un(*[cyl((0, y + h, jz), (0, y + h, jz + .009), .0085, .0075, .002) for h, jz in ((.150, .128), (.075, .134))]), 'black', (-.03, y + .03, .08), (.03, y + .19, .18), .0036, None)
    legs = ell((0, y - .035, -.008), (.134, .13, .118)); w.add(lambda p: np.maximum(legs(p), p[..., 1] - y - .05), 'suit', (-.26, y - .2, -.2), (.26, y + .08, .2), .0115)
    for k in 'LR':
        f, q, s = hand(j, k, 1.04); bx = limbs(j, k); ob = open_box(j, k); h = j['hand' + k]; lx = lambda p, s=s, h=h[0]: (p[..., 0] - h) * s
        stitch = lambda p, h=h, lx=lx: .0012 * sum(step(.0022, .0006, np.abs(p[..., 2] - h[2] - z)) for z in (.022, 0, -.022)) * (p[..., 1] > h[1] + .006) * step(.02, .03, lx(p)) * step(.08, .07, lx(p)); w.add(lambda p, f=f, st=stitch: f(p) - .0014 + st(p) + .0009 * wobble(p, 190), 'glove', *bx, .0046, 'hand' + k)
        w.add(tube(q(-.030, 0, 0), q(.010, 0, 0), .0350, .0330, .007, .01), 'glove', *ob, .0046, 'hand' + k); w.add(tube(q(-.060, 0, 0), q(-.022, 0, 0), .0405, .0395, .007, .01), 'redshirt', *ob, .0046, 'hand' + k); w.add(tube(q(-.118, 0, 0), q(-.040, 0, 0), .0560, .0490, .0095, .05), 'suit', *ob, .0050, 'hand' + k)
        w.add(un(*[ell(q(-.050 - i * .013, -.008, -.0490), (.0042, .0042, .0030)) for i in range(3)]), 'black', *ob, .0032, 'hand' + k); w.add(ell(q(-.064, 0, 0), (.004, .047, .047)), 'black', *ob, .005, 'hand' + k); w.add(box(q(-.030, .0385, .0), (.0055, .0026, .0055), .0015), 'gold', *ob, .0026, 'hand' + k)
        up, under, fq = boot(j, k, .125, .94, 1.16, .020, .80); lb = leg_box(j, k, .30); cap_ = lambda p, fq=fq: -.0016 * step(.003, .001, np.abs(p[..., 2] - .118)); w.add(lambda p, up=up, cp=cap_: up(p) + cp(p) * -1, 'patent', *lb, .0070, 'foot' + k); w.add(under, 'rubber', *leg_box(j, k, .06), .0066, 'foot' + k); w.add(laces(fq, 3, .0020, .112, 1.05), 'black', *lb, .0036, 'foot' + k)
        w.add(tube(fq(0, .262, -.024), fq(0, .098, -.014), .068, .071, .0125, .045), 'suit', *lb, .0076, 'foot' + k); w.add(ell(fq(0, .215, -.022), (.062, .004, .062)), 'black', *lb, .007, 'foot' + k)
    c = L(0, j['head'][1] + .12, j['head'][2]); S = un(face(c, .90, .002), mir(ell(c + L(.060, -.026, .050), (.014, .011, .018), yaw=.5)), k=.012); S = cut(S, mir(ell(c + L(.071, -.056, .050), (.011, .026, .026), yaw=.5)), .012) if 0 else S; b = head_box(j); w.add(S, 'pale', *b, .0052, 'head')
    def line(p):  # a high forehead, a point in the middle, down to the collar at the back
        x, yy, z = np.abs(p[..., 0]), p[..., 1] - c[1], p[..., 2] - c[2]; front = .074 - .006 * step(.012, .0, x) + .016 * step(.016, .044, x) - .030 * step(.056, .076, x); side = np.where(z > .006, -.018 + (z - .006) * 1.7, np.where(z > -.022, .030 - .0 * z, -.088)); return yy - np.where(z > .047, front, np.where(x > .045, np.minimum(side, front + .01), np.minimum(side, front)))
    def thick(p): yy, z = p[..., 1] - c[1], p[..., 2] - c[2]; return .0045 + .0135 * step(.030, .090, yy) + .0110 * step(.0, -.07, z) + .004 * step(.02, .07, z) * step(.08, .1, yy)
    comb = lambda p: (.0019 * np.sin(p[..., 0] * 330 + 2.0 * np.sin(p[..., 2] * 40)) + .0010 * np.sin(p[..., 0] * 730 + 3 * np.sin(p[..., 2] * 55))) * step(.02, .07, p[..., 1] - c[1]) + .0017 * np.sin((p[..., 1] * .9 + p[..., 2] * .45) * 380 + 2 * np.sin(p[..., 2] * 50)) * step(.07, .03, p[..., 1] - c[1])
    w.add(scalp(S, c, line, thick, comb), 'hair_white', *b, .0044, 'head'); eyes(w, j, c, 'iris_ice', 'pale', .0025, .0025); brows(w, j, c, 'hair_white', .0285, .0400, .82)
    w.add(mir(box(c + L(.0345, .0085, .1020), (.0265, .0160, .0026), .0026, yaw=.17, pitch=-.06)), 'shades', *b, .0034, 'head')
    rim = lambda o, t: box(c + L(.0345, .0085, .1020), (.0265 + o, .0160 + o, .0030 + t), .0026 + o, yaw=.17, pitch=-.06)
    w.add(un(mir(cut(rim(.0020, .0010), rim(-.0008, .01))), cap(c + L(-.0095, .0130, .1075), c + L(.0095, .0130, .1075), .0019), mir(cap(c + L(.0600, .0145, .0975), c + L(.0885, .0125, .0020), .0021)), mir(cap(c + L(.0885, .0125, .0020), c + L(.0885, -.0040, -.0180), .0021))), 'steel', *b, .0029, 'head')
    w.add(cap(c + L(.0555, -.016, .0800), c + L(.0375, -.056, .0850), .0019), 'lips', *b, .0028, 'head'); return w

def load(name):
    f = os.path.join(WORK, name + '-game.pkl')
    if not os.path.exists(f) or os.path.getmtime(f) < max(os.path.getmtime(os.path.abspath(m)) for m in (__file__, cast.__file__)): pickle.dump({'hero': hero, 'villain': villain}[name]().bake(), open(f, 'wb'))
    return pickle.load(open(f, 'rb'))

# ---------------------------------------------------------------- colour. p: seen from the joint, in Blender's axes (x to their right, y ahead, z up)

def blend(l, m, c, k): l[:, :3] = l[:, :3] * (1 - (m * k)[:, None]) + np.array(c, float)[None] * (m * k)[:, None]
def paint(who, part, p, l, skin):
    """skin: which corners are bare skin."""
    n = wobble(p, 46, 1.3) * .5 + .5; fine = wobble(p, 210, .4) * .5 + .5; s = skin.astype(float)
    if part == 'head':
        x, y, z = np.abs(p[:, 0]), p[:, 1], p[:, 2] - .12; red = np.exp(-((x - .050) / .020) ** 2 - ((z + .022) / .020) ** 2) * (y > .03) + .9 * np.exp(-(x / .014) ** 2 - ((z + .022) / .014) ** 2) * (y > .09) + .9 * (x > .080) * (y < .03)
        blend(l, s * np.clip(red, 0, 1), (196, 88, 62) if who == 'hero' else (205, 128, 112), .42 if who == 'hero' else .35)
        blend(l, s * np.exp(-((x - .034) / .022) ** 2 - ((z + .008) / .011) ** 2) * (y > .05), (112, 62, 48) if who == 'hero' else (150, 104, 98), .40)
        lips = step(.026, .018, x) * step(.0095, .0065, np.abs(z + .0715 - x * x * 6)) * (y > .075); blend(l, s * lips, (150, 74, 60) if who == 'hero' else (168, 112, 102), .55)
        if who == 'hero':
            beard = step(-.030, -.052, z + np.clip(.040 - x, 0, .04) * .20) * step(-.030, .012, y) * (1 - lips) * step(-.135, -.112, z); beard = np.maximum(beard, step(.030, .020, x) * step(-.044, -.050, z) * (y > .07) * (1 - lips)); side = (x > .060) * step(-.004, .012, y) * step(.042, .020, y) * (z > -.06) * (z < .035)
            blend(l, s * np.maximum(beard, side * .8) * (.70 + .30 * fine), (44, 32, 28), .80)
            blend(l, s * step(.55, .85, n) * (z > -.1), (92, 62, 44), .35)  # dirt
            cut_ = np.exp(-((p[:, 0] - .050) / .0045) ** 2) * (np.abs(z - .046) < .012) * (y > .05) + np.exp(-((p[:, 0] + .056) / .0035) ** 2) * (np.abs(z + .030) < .011) * (y > .04); blend(l, s * np.clip(cut_, 0, 1), (120, 14, 10), .9)
    elif who == 'hero':
        if part == 'body': blend(l, s * step(.60, .85, n), (96, 62, 42), .30); shirt = (~skin) & (l[:, 0] > 190); blend(l, shirt * step(.48, .80, n) * step(.34, .10, p[:, 2]), (120, 104, 84), .55); blend(l, shirt * np.exp(-((p[:, 0] + .07) / .035) ** 2 - ((p[:, 2] - .19) / .055) ** 2) * step(.2, .6, n) * (p[:, 1] > 0), (122, 18, 12), .82)
        elif part.startswith('hand'): blend(l, s * step(.55, .8, n), (110, 66, 46), .30)
