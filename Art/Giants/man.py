"""The man of Loose Ball: a footballer sixteen units tall, as a field of distances that is cut into triangles. He stands at rest, looks ahead (+z), his right is +x.

build() gives every piece as (points, normals, what it is made of, how shut in it is, bones). What shapes him is below, in the order he is dressed.
"""
import numpy as np
from skimage.measure import marching_cubes
import fast_simplification

# GiantsMan.shader knows these
KIND = dict(skin=0, shirt=1, shorts=2, sock=3, boot=4, sole=5, stud=6, lace=7, hair=8, eye=9, teeth=10, trim=11, mouth=12, band=13)
# GiantsBody.cs knows these, and where they are
BONES = ['pelvis', 'chest', 'head', 'armL', 'foreL', 'armR', 'foreR', 'thighL', 'shinL', 'footL', 'thighR', 'shinR', 'footR']
HIP, KNEE, ANKLE = np.array([.95, 6.9, 0]), np.array([1.0, 3.95, .06]), np.array([1.05, 1.05, -.12])
SHOULDER, ELBOW, WRIST = np.array([2.15, 11.9, -.05]), np.array([3.12, 9.72, -.12]), np.array([3.82, 7.72, .22])

# ---- fields
def a3(*v): return np.array(v, np.float32)
def length(v): return np.sqrt((v * v).sum(-1))
def ball(p, c, r): return length(p - a3(*c)) - r
def egg(p, c, r):
    q = (p - a3(*c)) / a3(*r); k = length(q); g = length(q / a3(*r)); return k * (k - 1) / np.maximum(g, 1e-6)
def cone(p, a, b, ra, rb):
    a, b = a3(*a), a3(*b); d = b - a; t = np.clip(((p - a) @ d) / (d @ d), 0, 1); return length(p - a - t[..., None] * d) - (ra + (rb - ra) * t)
def box(p, c, h, r):
    q = np.abs(p - a3(*c)) - (a3(*h) - r); return length(np.maximum(q, 0)) + np.minimum(q.max(-1), 0) - r
def join(k, *all):
    d = all[0]
    for e in all[1:]: h = np.clip(.5 + .5 * (e - d) / k, 0, 1); d = e * (1 - h) + d * h - k * h * (1 - h)
    return d
def cut(k, d, e): h = np.clip(.5 - .5 * (d + e) / k, 0, 1); return d * (1 - h) - e * h + k * h * (1 - h)
def both(k, d, e): return -join(k, -d, -e)
def plane(p, at, n): n = a3(*n); n = n / np.sqrt(n @ n); return (p - a3(*at)) @ n
def mirror(p): q = p.copy(); q[..., 0] = np.abs(q[..., 0]); return q
def wave(p, f, s=0.): x, y, z = p[..., 0], p[..., 1], p[..., 2]; return np.sin(x * f + s + 1.7 * np.sin(y * f * .61 + s)) * np.sin(y * f * .83 + 2.1 * np.sin(z * f * .7 + s * 2)) * np.sin(z * f * 1.1 + s * 3 + x * f * .4)
def soft(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def limbs(p):
    q = mirror(p); up = ELBOW - SHOULDER; fore = WRIST - ELBOW
    arm = cone(q, SHOULDER, ELBOW, .68, .47); arm = join(.25, arm, egg(q, SHOULDER + up * .52 + [0, 0, .16], (.5, .82, .46)), egg(q, SHOULDER + up * .55 + [.05, 0, -.18], (.46, .85, .42)))
    fo = cone(q, ELBOW, WRIST, .46, .29); fo = join(.25, fo, egg(q, ELBOW + fore * .27 + [.05, 0, .02], (.5, .82, .47)), ball(q, ELBOW + [0, 0, -.12], .4))
    return join(.18, arm, fo, hand(q))
def hand(q):
    # half shut: he runs
    o = WRIST; d = join(.16, cone(q, o + [0, .1, 0], o + [.06, -.35, .03], .27, .34), box(q, o + [.08, -.58, .06], (.21, .4, .42), .19))
    for i, z in enumerate((-.24, -.02, .2, .4)):
        l = (.36, .42, .4, .32)[i]; a = o + [.16, -.92, .02 + z]; b = a + [.0, -l, .03]; c = b + [-.32, -.14, .02]; d = join(.05, d, cone(q, a, b, .14, .13), cone(q, b, c, .13, .115))
    return join(.09, d, cone(q, o + [.02, -.4, .42], o + [-.12, -.82, .68], .17, .15), cone(q, o + [-.12, -.82, .68], o + [-.26, -1.1, .6], .15, .13))
def legs(p):
    q = mirror(p); t = cone(q, HIP, KNEE, 1.05, .6); t = join(.35, t, egg(q, (1.02, 5.3, .28), (.72, 1.3, .66)), egg(q, (.92, 5.5, -.3), (.7, 1.35, .62)))
    s = cone(q, KNEE, ANKLE, .54, .34); s = join(.3, s, egg(q, (1.05, 3.02, -.26), (.56, .98, .54)), egg(q, (1.18, 2.9, .02), (.4, .9, .42)))
    knee = join(.18, egg(q, (1.0, 3.98, .42), (.42, .5, .3)), egg(q, (1.0, 3.4, .36), (.26, .3, .2)))
    return join(.3, t, s, knee)
def neck(p):
    q = mirror(p); return join(.35, cone(p, (0, 12.0, -.18), (0, 13.6, .0), .92, .78), cone(q, (.3, 13.0, -.35), (1.5, 12.1, -.25), .4, .42), cone(q, (.62, 13.5, -.1), (.16, 12.35, .62), .2, .2))
def skull(p):
    q = mirror(p)
    d = join(.3, egg(p, (0, 14.72, -.12), (.98, 1.1, 1.16)), egg(p, (0, 14.05, .28), (.8, .98, .86)))
    d = join(.22, d, cone(q, (.76, 13.78, .0), (.3, 13.38, .74), .3, .3), egg(p, (0, 13.3, .84), (.38, .28, .27)))          # jaw, chin
    d = join(.13, d, egg(q, (.56, 14.2, .8), (.3, .22, .24)))                                                                   # cheekbones
    d = cut(.16, d, egg(q, (.4, 14.45, 1.2), (.26, .14, .24)))                                                                   # sockets
    d = join(.12, d, cone(q, (.7, 14.93, .74), (.13, 14.66, 1.09), .13, .17))                                                   # he frowns
    d = join(.1, d, cone(p, (0, 14.62, 1.02), (0, 14.2, 1.36), .12, .17), egg(q, (.15, 14.12, 1.2), (.13, .11, .16)))         # nose
    d = join(.12, d, cone(q, (.33, 14.1, 1.1), (.52, 13.62, .98), .07, .07))                                                    # and the lines beside it
    d = join(.1, d, egg(p, (0, 13.93, 1.13), (.42, .09, .14)), egg(p, (0, 13.55, 1.1), (.38, .1, .14)))                         # lips
    d = cut(.05, d, box(p, (0, 13.74, 1.2), (.4, .135, .34), .1))                                                                # teeth bared
    ear = cut(.06, join(.1, egg(q, (1.0, 14.35, -.06), (.13, .36, .24)), ball(q, (.98, 14.08, .02), .13)), egg(q, (1.13, 14.38, .0), (.1, .22, .13)))
    return join(.08, d, ear)
def eyes(p): return egg(mirror(p), (.4, 14.45, .94), (.25, .13, .19))
def teeth(p): d = box(p, (0, 13.74, 1.02), (.42, .16, .12), .05); return d + .022 * (np.abs(((p[..., 0] / .135 + .5) % 1) - .5) < .07) + .025 * (np.abs(p[..., 1] - 13.74) < .016)
def torso(p):
    q = mirror(p); return join(.6, egg(p, (0, 10.95, .02), (2.2, 1.95, 1.36)), egg(p, (0, 8.9, .04), (1.72, 2.1, 1.2)), egg(q, (.86, 11.2, .72), (.95, .72, .62)), egg(q, (1.15, 11.4, -.62), (.95, 1.0, .6)))
def shirt(p):
    q = mirror(p); up = ELBOW - SHOULDER; sleeve = both(.05, cone(q, SHOULDER + [-.12, .02, 0], SHOULDER + up, .9, .86), plane(q, SHOULDER + up * .66, up)); d = join(.35, torso(p) - .1, sleeve, cone(q, (.5, 12.55, -.2), SHOULDER, .7, .74))
    # it hangs loose, and pulls where he moves
    y = p[..., 1]; hang = soft(9.6, 7.6, y); x, z = p[..., 0], p[..., 2]; turn = np.arctan2(z * 1.3, x)
    d = d - hang * (.27 + .055 * np.sin(turn * 9 + 1.3 * np.sin(y * 1.1)) ) - .05 * wave(p, 1.9, .4) * soft(12.6, 11.4, y) - .025 * np.sin((y + np.abs(x) * .9) * 5.2 + 1.5 * np.sin(x * 1.4)) * soft(1.0, 2.1, np.abs(x)) * soft(9.3, 10.4, y)
    d = both(.05, d, -plane(p, (0, 7.35, 0), (0, 1, .04)))
    inside = join(.3, torso(p) + .02 - hang * .16, cone(q, SHOULDER, SHOULDER + up, .74, .74)); lip = np.minimum(plane(p, (0, 7.95, 0), (0, 1, 0)), 9 + 0 * y); sl = -plane(q, SHOULDER + up * .5, up)
    d = cut(.03, d, np.maximum(inside, np.minimum(lip, sl)))
    return cut(.06, d, cone(p, (0, 12.4, .1), (0, 13.6, .3), .86, 1.0))
def collar(p): c = p - a3(0, 12.78, .06); a = np.array([1, 0, 0]); s = -.36; y = c[..., 1] * np.cos(s) - c[..., 2] * np.sin(s); z = c[..., 1] * np.sin(s) + c[..., 2] * np.cos(s); r = np.sqrt((c[..., 0] / 1.02) ** 2 + (z / .98) ** 2); return np.sqrt(((r - .92) / .13) ** 2 + (y / .2) ** 2) * .13 - .13
def shorts(p):
    q = mirror(p); y = p[..., 1]; leg = both(.1, cone(q, HIP + [-.02, -.1, 0], (1.2, 4.6, .02), 1.0, 1.25), .05 - q[..., 0]); a = np.arctan2(q[..., 2], q[..., 0] - 1.05)
    d = join(.2, egg(p, (0, 7.2, 0), (1.62, 1.2, 1.16)), leg) - soft(6.6, 4.8, y) * .06 * np.sin(a * 7 + 1.2 * np.sin(y * 1.7)) - .035 * wave(p, 2.3, 1.1)
    d = both(.04, d, -plane(q, (1.1, 4.86, 0), (-.12, 1, 0))); d = both(.04, d, plane(p, (0, 8.1, 0), (0, 1, 0)))
    return cut(.03, d, np.maximum(cone(q, HIP, (1.2, 4.3, .02), .9, 1.14), np.maximum(plane(p, (0, 5.5, 0), (0, 1, 0)), .16 - q[..., 0])))
def sock(p):
    q = mirror(p); y = p[..., 1]; s = join(.3, cone(q, KNEE, ANKLE, .54, .36), egg(q, (1.05, 3.02, -.26), (.56, .98, .54)), egg(q, (1.18, 2.9, .02), (.4, .9, .42)), box(q, (1.03, 2.35, .3), (.36, .82, .2), .18)) - .085
    d = both(.05, s, plane(p, (0, 3.42, 0), (0, 1, 0))); d = np.minimum(d, both(.07, s - .075, np.abs(y - 3.18) - .25)); return both(.02, d, 1.35 - y + .25 * soft(0, .6, -p[..., 2]))
def boot_(q, more=0.):
    c = q - a3(1.05, 0, -.12); y = c[..., 1]
    d = join(.28, egg(c, (0, .66, -.42), (.56, .62, .6)), cone(c, (0, .74, 0), (.04, .56, 1.25), .55, .5), egg(c, (.05, .48, 1.55), (.6, .42, .68)), cone(c, (0, .8, 0), (0, 1.42, -.06), .5, .5)) - more
    return d, y
def boot(p):
    q = mirror(p); d, y = boot_(q); c = q - a3(1.05, 0, -.12); d = both(.06, d, y - 1.62); d = cut(.05, d, cone(c, (0, 1.4, -.04), (0, 2.2, -.04), .42, .5)); d = d - .012 * np.sin(c[..., 2] * 9) * soft(.7, 1.6, c[..., 2])
    return both(.03, d, .24 - y)
def sole(p): q = mirror(p); d, y = boot_(q, .045); return both(.035, d, np.abs(y - .215) - .085)
STUDS = [(-.36, 1.62), (.42, 1.62), (-.44, .98), (.48, .98), (-.34, -.42), (.34, -.42)]
def stud(p):
    q = mirror(p); c = q - a3(1.05, 0, -.12); d = None
    for x, z in STUDS: r = np.sqrt((c[..., 0] - x) ** 2 + (c[..., 2] - z) ** 2); e = np.maximum(r - .1 - .28 * c[..., 1], np.abs(c[..., 1] - .08) - .08) - .012; d = e if d is None else np.minimum(d, e)
    return d
def lace(p):
    q = mirror(p); c = q - a3(1.05, 0, -.12); d = None
    for i in range(5):
        z = .42 + i * .2; y = 1.27 - i * .125 - (.02 if i else 0)
        for s in (-1, 1): e = cone(c, (-.24 * s, y - .05, z - .05), (.24 * s, y - .05, z + .09), .05, .05); d = e if d is None else np.minimum(d, e)
    for s in (-1, 1): d = np.minimum(d, np.minimum(cone(c, (0, 1.33, .38), (.34 * s, 1.36, .56), .05, .05), cone(c, (.34 * s, 1.36, .56), (.12 * s, 1.24, .5), .05, .04)))
    return d

# ---- five heads of hair, and what goes with them
def scalp(p, thick): return egg(p, (0, 14.72, -.12), (.98 + thick, 1.1 + thick, 1.16 + thick))
def line(p): x, y, z = np.abs(p[..., 0]), p[..., 1], p[..., 2]; return 15.32 - y - np.maximum(0, .42 - z) * 1.05 + np.maximum(0, .1 - z) * -.15          # above it there is hair
def hair0(p):   # a comb down the middle
    x, y, z = p[..., 0], p[..., 1], p[..., 2]; w = .1 * np.sin(z * 9) * soft(15.6, 16.8, y); d = both(.1, egg(p, (0, 14.95, -.25), (.24, 1.75, 1.6)), -egg(p, (0, 14.72, -.12), (.9, 1.0, 1.1))) + w; d = both(.05, d, 13.9 - y + 0 * x); return np.minimum(both(.05, d, z - 1.02), both(.04, scalp(p, .035), line(p) + .25))
def beard(p, long):
    q = mirror(p); d = join(.2, cone(q, (.84, 13.95, .0), (.32, 13.3, .78), .27, .3), egg(p, (0, 13.12 - long * .4, .86), (.45, .36 + long * .55, .34)), cone(q, (.05, 13.99, 1.24), (.46, 13.85, 1.06), .1, .1), cone(q, (.5, 13.85, 1.02), (.46, 13.45, .98), .13, .16)) + .035 * wave(p, 13, .3)
    return cut(.05, d, box(p, (0, 13.74, 1.3), (.42, .15, .5), .1))
def hair1(p): return beard(p, 1.)                    # none on top
def hair2(p): return np.minimum(both(.05, scalp(p, .1) + .02 * wave(p, 16, .2), line(p)), beard(p, 0.) + .09)  # short, all over
def hair3(p):   # tied up behind
    d = both(.08, scalp(p, .17) + .03 * np.sin(p[..., 0] * 14 + np.sin(p[..., 1] * 3)), line(p) - .05); return join(.12, d, egg(p, (0, 15.55, -1.25), (.44, .42, .44)) + .03 * wave(p, 9, .1), cone(p, (0, 15.5, -1.4), (0, 14.6, -1.75), .3, .12))
def hair4(p): return cut(.12, both(.12, egg(p, (0, 15.05, -.3), (1.5, 1.42, 1.5)) + .07 * wave(p, 7.5, .5) + .05 * wave(p, 13, .9), line(p) + .02), ball(p, (0, 14.1, 1.25), 1.05))  # a big one
def band(p): y = p[..., 1] - 15.22 - (p[..., 2] + .12) * .1; return both(.03, scalp(p, .075), np.abs(y) - .13)
def brows(p): return cone(mirror(p), (.74, 15.03, .84), (.16, 14.77, 1.23), .085, .13) + .02 * wave(p, 17, .3)

# ---- which bones move what
def weights(p, kind):
    x, y, z = p.T; q = np.stack([np.abs(x), y, z], 1); n = len(p); w = np.zeros((n, len(BONES))); side = np.zeros(n); fore = np.zeros(n)
    if kind in ('skin', 'shirt'):
        def near(a, b): d = b - a; t = np.clip((q - a) @ d / (d @ d), 0, 1); return np.sqrt(((q - a - t[:, None] * d) ** 2).sum(1)), t
        arm, t = near(SHOULDER, ELBOW); low, _ = near(ELBOW, WRIST + (WRIST - ELBOW) * .6); body, _ = near(np.array([.75, 12.2, 0]), np.array([1.05, 7.6, 0]))
        # what is nearer to the arm goes with it, and all of it from the elbow on
        side = np.where(y > 6.2, soft(-.45, .75, body - np.minimum(arm, low) + .55 * (t - .35)), 0) * soft(1.2, 2.0, q[:, 0]); side = np.where(kind == 'skin', np.where((y < 13) & (q[:, 0] > 2.5) & (y > 5), 1, side), side)
        if kind == 'skin': side = np.where((y > 12.6) | (y < 5.5), 0, side)
        fo = WRIST - ELBOW; fore = soft(-.42, .42, (q - ELBOW) @ (fo / np.sqrt(fo @ fo))) * side * (kind == 'skin')
    rest = 1 - side; head = soft(12.75, 13.45, y) * rest * (kind not in ('shirt', 'trim')); rest = rest - head; chest = (soft(7.6, 10.0, y) if kind == 'shirt' else soft(8.0, 10.0, y)) * rest; rest = rest - chest
    leg = soft(7.45, 6.0, y) * rest * (kind != 'shirt'); rest = rest - leg; right = soft(-.3, .3, x); shin = soft(4.4, 3.5, y) * (kind != 'shorts'); foot = soft(1.55, 1.0, y)
    if kind in ('boot', 'sole', 'stud', 'lace'): foot = soft(1.75, 1.25, y); shin = np.ones(n)
    w[:, 0], w[:, 1], w[:, 2] = rest, chest, head
    for k, m in ((0, x < 0), (1, x >= 0)): w[:, 3 + k * 2] = (side - fore) * m; w[:, 4 + k * 2] = fore * m
    for k, m in ((0, 1 - right), (1, right)): m = np.where(y < 4.7, (x < 0) if k == 0 else (x >= 0), m); w[:, 7 + k * 3] = leg * (1 - shin) * m; w[:, 8 + k * 3] = leg * shin * (1 - foot) * m; w[:, 9 + k * 3] = leg * shin * foot * m
    top = np.argsort(-w, 1)[:, :4]; v = np.take_along_axis(w, top, 1); v /= v.sum(1, keepdims=True); return top + np.clip(v, 0, .999)

# ---- out of the field
def march(f, low, high, step, want):
    low, high = np.array(low, float), np.array(high, float); n = np.ceil((high - low) / step).astype(int) + 1; ax = [low[i] + np.arange(n[i]) * step for i in range(3)]
    v = np.empty(n, np.float32)
    for i in range(0, n[0], 24): g = np.stack(np.meshgrid(ax[0][i:i + 24], ax[1], ax[2], indexing='ij'), -1).astype(np.float32); v[i:i + 24] = f(g)
    P, F, _, _ = marching_cubes(v, 0, spacing=(step,) * 3); P = (P + low).astype(np.float32)
    if len(F) > want: P, F = fast_simplification.simplify(P, F.astype(np.int32), target_count=want)
    P = P.astype(np.float32)
    def slope(q, e=.012): return np.stack([f(q + a3(*[e if k == i else 0 for k in range(3)])) - f(q - a3(*[e if k == i else 0 for k in range(3)])) for i in range(3)], -1) / (2 * e)
    for _ in range(2): g = slope(P); P = P - g * np.clip(f(P) / np.maximum((g * g).sum(-1), .2), -step, step)[:, None]
    N = slope(P, .03); N /= np.maximum(length(N), 1e-6)[:, None]
    a, b, c = (P[F[:, i]] for i in range(3)); face = np.cross(b - a, c - a); turned = (face * N[F].mean(1)).sum(-1) < 0; F[turned] = F[turned][:, ::-1]
    keep = length(np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]])) > 1e-9; return P, N, F[keep]

def shut(P, N, all):
    o = np.zeros(len(P))
    for d, w in ((.12, .28), (.3, .26), (.65, .26), (1.2, .2)): o += w * np.clip((d - all(P + N * d)) / d, 0, 1.4)
    return np.clip(1 - o, 0, 1)

def everything(p): d = np.minimum(limbs(p), legs(p)); return np.minimum(np.minimum(np.minimum(d, neck(p)), np.minimum(skull(p), shirt(p))), np.minimum(np.minimum(shorts(p), sock(p)), boot(p)))
BODY = [('skin', lambda p: np.maximum(limbs(p), p[..., 1] - 11.4), (-4.8, 5.6, -1.3), (4.8, 11.6, 1.5), .06, 5200), ('skin', lambda p: np.maximum(legs(p), np.maximum(p[..., 1] - 5.9, 3.0 - p[..., 1])), (-2.3, 2.9, -1.4), (2.3, 6.0, 1.5), .06, 1800),
        ('skin', lambda p: join(.12, neck(p), skull(p)), (-1.9, 11.9, -1.6), (1.9, 16.1, 1.8), .04, 6200), ('eye', eyes, (-.9, 14.1, .5), (.9, 14.8, 1.4), .025, 260), ('teeth', teeth, (-.6, 13.4, .8), (.6, 14.0, 1.3), .02, 500), ('hair', brows, (-1.1, 14.4, .5), (1.1, 15.3, 1.5), .03, 400),
        ('shirt', shirt, (-3.6, 7.0, -2.1), (3.6, 13.6, 2.2), .055, 6200), ('trim', collar, (-1.3, 12.0, -1.3), (1.3, 13.6, 1.5), .04, 600), ('shorts', shorts, (-2.9, 4.5, -1.9), (2.9, 8.3, 1.9), .055, 3200),
        ('sock', sock, (-2.1, .6, -1.2), (2.1, 3.7, 1.2), .04, 2400), ('boot', boot, (-2.0, .1, -1.4), (2.0, 1.8, 2.4), .035, 3200), ('sole', sole, (-2.0, .05, -1.4), (2.0, .45, 2.4), .03, 1500), ('stud', stud, (-1.9, -.05, -1.0), (1.9, .25, 1.9), .025, 900), ('lace', lace, (-1.8, .5, .0), (1.8, 1.6, 1.4), .025, 1500)]
HAIR = [[('hair', hair0)], [('hair', hair1)], [('hair', hair2)], [('hair', hair3), ('band', band)], [('hair', hair4)]]

def one(job):
    kind, f, low, high, step, want = job if isinstance(job, tuple) else HAIRS[job]
    P, N, F = march(f, low, high, step, want); return P, N, F, np.full(len(P), KIND[kind]), shut(P, N, everything), weights(P, kind)
HAIRS = {}
for k, parts in enumerate(HAIR):
    for kind, f in parts: HAIRS[(k, kind)] = (kind, f, (-1.9, 12.0, -2.2), (1.9, 17.1, 1.9), .045, 2600 if kind == 'hair' else 700)

def work(i): return one(BODY[i]) if isinstance(i, int) else one(HAIRS[i])
def merge(all):
    at = 0; F = []
    for a in all: F.append(a[2] + at); at += len(a[0])
    return [np.concatenate([a[i] for a in all]) if i != 2 else np.concatenate(F) for i in range(6)]
def build():
    from multiprocessing import Pool
    jobs = list(range(len(BODY))) + list(HAIRS)
    with Pool(4) as pool: out = dict(zip([str(j) for j in jobs], pool.map(work, jobs, 1)))
    return {'Body': merge([out[str(i)] for i in range(len(BODY))]), **{'Hair ' + str(k): merge([out[str((k, kind))] for kind, _ in parts]) for k, parts in enumerate(HAIR)}}
if __name__ == '__main__':
    for n, m in build().items(): print(n, len(m[0]), 'points', len(m[2]), 'triangles')
