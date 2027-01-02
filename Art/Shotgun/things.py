"""What Shotgun has of its own: what goes into the bag, what stands in the shop, and what lies about outside. They look towards -y."""
import math, random
import numpy as np
from borrow import *

STEEL, SCREEN = '#c9ced6', 101


def noise(p, k=1.0):
    """Something between -1 and 1 that goes up and down smoothly from place to place."""
    x, y, z = (p[..., i] * k for i in range(3)); return (np.sin(x * 1.7 + 1.3 * np.sin(y * 2.3 + .7)) + np.sin(y * 1.9 + 1.7 * np.sin(z * 2.1 + 1.9)) + np.sin(z * 2.2 + 1.1 * np.sin(x * 2.7 + 4.1))) / 3


def bent(q, f, eps=1e-4):
    """Moves every corner by f, and turns its normal along with it."""
    p, n = q.p, q.n; t = np.cross(n, np.where(np.abs(n[..., 2:3]) < .9, (0., 0, 1), (1., 0, 0))); t /= np.linalg.norm(t, axis=-1, keepdims=True); b = np.cross(n, t); P = f(p); m = np.cross(f(p + t * eps) - P, f(p + b * eps) - P)
    m /= np.maximum(np.linalg.norm(m, axis=-1, keepdims=True), 1e-15); r = Fine(P, m, q.c, q.a, q.u, q.t); return r


def stand(q, high=None):
    lo, hi = q.lo, q.hi; k = 1 if high is None else high / (hi[2] - lo[2]); return q.at(size(k) @ move(-(lo[0] + hi[0]) / 2, -(lo[1] + hi[1]) / 2, -lo[2]))


# --- what goes into the bag

def melon():
    q = ball('#2f8f3a', 62, 48, 28); p = q.p; a = np.arctan2(p[..., 1], p[..., 0]); w = np.sin(a * 9 + .9 * np.sin(p[..., 2] * 7 + a * 2) + .5 * np.sin(p[..., 2] * 17 + 3 * a)); d = np.clip(w * 2.2 + .15, 0, 1)[..., None]
    q.c = rgb('#8ed25a') * (1 - d) + rgb('#1c5f28') * d; q.c *= (.92 + .08 * noise(p, 9))[..., None]; pale = np.clip((-p[..., 2] - .82) * 9, 0, 1)[..., None]; q.c = q.c * (1 - pale) + rgb('#e6dc8a') * pale
    q = q.at(size(1, 1, .88)); return put([q, tube([(0, 0, .86), (.03, 0, .95), (.10, .02, 1.0)], [.045, .03, .035], '#7a6a34', 15)]).at(rot('y', 62) @ size(.5))

def carton():
    return goods('ExpressLane/Goods', '08_Goods')

def can():
    body = lathe([(0, .012), (.045, .0), (.060, .012), (.066, .03), (.066, .295), (.056, .325), (.056, .333), (.052, .333), (.050, .322), (0, .322)], '#15171c', 78, 40); z = body.p[..., 2]; rim = (z.max(1) > .296) | (z.max(1) < .031); body.c[rim] = rgb('#d5d9e0'); body.a[rim] = CHROME
    bolt = [(.020, .085), (-.036, -.012), (-.004, -.012), (-.022, -.085), (.038, .018), (.006, .018)]; o = [body]
    for s in (0, math.pi):
        def on(x, y, r=.0668): a = x / .066 + s - math.pi / 2; return (r * math.cos(a), r * math.sin(a), .165 + y)
        tri = [tuple(np.array(bolt[i], float) for i in t) for t in ((0, 1, 2), (0, 2, 5), (2, 3, 4), (2, 4, 5))]
        for _ in range(3): tri = [t for A, B, C in tri for t in ((A, (A + B) / 2, (A + C) / 2), ((A + B) / 2, B, (B + C) / 2), ((A + C) / 2, (B + C) / 2, C), ((A + B) / 2, (B + C) / 2, (A + C) / 2))]
        P = np.array([[on(*v) for v in t] for t in tri]); flip = (np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]) * P.mean(1) * (1, 1, 0)).sum(1) < 0; P[flip] = P[flip][:, ::-1].copy()
        n = P * (1, 1, 0); n /= np.linalg.norm(n, axis=2, keepdims=True); o.append(Fine(P, n, rgb('#4dff66'), np.full(len(P), 60.)))
    for h in (.055, .275): o.append(lathe([(.0664, h - .006), (.0667, h - .006), (.0667, h + .006), (.0664, h + .006)], '#4dff66', 50, 40))
    o.append(box(-.012, .012, -.02, .022, .3225, .327, STEEL, CHROME, .002)); return put(o)

def umbrella(red='#e2352c', pale='#fbf5e6'):
    """Open, with ribs, and one can see it from below."""
    P, N, C, m, r = [], [], [], 10, 8; R, H = .52, .24
    def f(i, j):  # i: round, in quarters of a gore; j: from the middle out
        a = i * 2 * math.pi / (m * 4); t = j / r; sag = math.sin((i % 4) / 4 * math.pi) if i % 4 else 0; rr = R * math.sin(t * 1.25) / math.sin(1.25) * (1 - .055 * sag * t); return np.array([rr * math.cos(a), rr * math.sin(a), H * math.cos(t * 1.25) / 1 - .02 * sag * t + .60])
    def nor(i, j): e = .02; a = i * 2 * math.pi / (m * 4); t = j / r; g = ((i % 4) / 4 - .5) * (1 if i % 4 else 0); n = np.array([math.sin(t * 1.0) * math.cos(a + g * .25), math.sin(t * 1.0) * math.sin(a + g * .25), math.cos(t * 1.0)]); return n / np.linalg.norm(n)
    for i in range(m * 4):
        for j in range(r):
            c = rgb(red if (i // 4) % 2 == 0 else pale)
            for t in (((i, j), (i, j + 1), (i + 1, j + 1)), ((i, j), (i + 1, j + 1), (i + 1, j))):
                p = [f(x % (m * 4), y) for x, y in t]
                if np.linalg.norm(np.cross(p[1] - p[0], p[2] - p[0])) < 1e-9: continue
                n = [nor(x, y) for x, y in t]; P += [p, [q - (0, 0, .004) for q in p[::-1]]]; N += [n, [-q for q in n[::-1]]]; C += [[c] * 3, [c * .72] * 3]
    P, N = np.array(P), np.array(N); g = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); bad = (g * N.mean(1)).sum(1) < 0; P[bad] = P[bad][:, ::-1].copy(); N[bad] = N[bad][:, ::-1].copy(); o = [Fine(P, N, np.array(C), np.full(len(P), 45.))]
    for k in range(m): a = k * 2 * math.pi / m; o.append(tube([f(k * 4, j) - (0, 0, .010) for j in range(0, r + 1, 2)], .004, STEEL, CHROME, 5)); e = f(k * 4, r); o.append(ball(STEEL, CHROME, 8, 6, move(*e) @ size(.009))); o.append(tube([(.012 * math.cos(a), .012 * math.sin(a), .55), f(k * 4, 4) - (0, 0, .012)], .003, STEEL, CHROME, 4))
    hook = [(0, 0, .04), (0, 0, .0)] + [(.045 - .045 * math.cos(t), 0, -.045 * math.sin(t)) for t in np.linspace(.3, math.pi * 1.05, 9)]
    o += [tube([(0, 0, .04), (0, 0, .87)], .008, STEEL, CHROME, 8), lathe([(.018, .835), (.014, .86), (.006, .885), (.004, .925), (0, .93)], '#23252e', 50, 12), tube([(0, 0, .16), (0, 0, .05)] + hook[1:], .016, '#8a4f28', 62, 10)]
    return put(o)

def loaf():
    q = ball('#d99a4e', 26, 40, 30).at(rot('y', 90))
    def f(p):
        x, y, z = p[..., 0], p[..., 1], p[..., 2]; s = np.sqrt(np.maximum(1 - np.abs(x) ** 2.6, 0)) / np.maximum(np.sqrt(np.maximum(1 - x * x, 1e-6)), 1e-3); cuts = sum(np.exp(-((x + .28 * y - k) / .055) ** 2) for k in (-.56, -.28, 0, .28, .56)) * np.clip(z * 2 - .6, 0, 1)
        return np.stack([x * .50, y * s * .155, np.maximum(z * s * .135, -.085) - .022 * cuts + .004 * noise(p, 6)], -1)
    p = q.p; r = bent(q, f); x, y, z = p[..., 0], p[..., 1], p[..., 2]; cuts = np.clip(sum(np.exp(-((x + .28 * y - k) / .06) ** 2) for k in (-.56, -.28, 0, .28, .56)) * np.clip(z * 2 - .6, 0, 1), 0, 1)[..., None]
    up = np.clip(z * .8 + .35 + .3 * noise(p, 5), 0, 1)[..., None]; r.c = (rgb('#e3b06a') * (1 - up) + rgb('#a85f22') * up) * (1 - cuts) + rgb('#f3d9a0') * cuts; return r

BALLOONS = ('#e8362f', '#f6c21e', '#2f7be8', '#35a84a', '#f0741c', '#8e44ad', '#19b3b3', '#e5488c', '#8fce2c')
def balloons():
    """A bunch, on strings that all end in one knot."""
    r = random.Random(3); spots = [(0, 0, 1.12), (.20, .05, 1.02), (-.19, .08, 1.03), (.06, -.20, 1.0), (-.10, .20, .98), (.17, .21, .90), (-.24, -.13, .90), (.25, -.15, .88), (.0, .02, .84)]; o = []
    for (x, y, z), c in zip(spots, BALLOONS):
        q = lathe([(.0, -.150), (.012, -.147), (.017, -.140), (.010, -.132), (.012, -.128)] + [(.118 * math.sin(t) ** .92, -.02 - .108 * math.cos(t) if t < 1.57 else -.02 - .128 * math.cos(t)) for t in np.linspace(.18, math.pi, 15)], c, 92, 26, 60); q.c *= np.clip(.86 + 1.2 * (q.p[..., 2:3] + .06), .8, 1.12)
        lean = rot('y', x * 60) @ rot('x', -y * 60); m = move(x, y, z) @ lean; o.append(q.at(m)); tail = (m @ np.array([0, 0, -.145, 1]))[:3]; o.append(tube([tail, tail * (.55, .55, 1) + (r.uniform(-.02, .02), 0, -.3 * (tail[2] - .1) - .02), (0, 0, .10), (r.uniform(-.02, .02), r.uniform(-.02, .02), 0)], .0028, '#f2efe6', 20, 4))
    o.append(ball('#e8463c', 40, 10, 8, move(0, 0, .10) @ size(.022))); return put(o)

def key():
    """A car key with its buttons, a blade with teeth, and a ring."""
    b = '#1d1f26'; o = [box(-.13, .13, -.042, .042, -.20, .15, b, 45, .035, 4), box(-.105, .105, -.047, .047, -.17, .12, '#2b2e38', 30, .02, 3)]
    for z, c in ((.055, '#e8463c'), (-.025, '#f2f2ee'), (-.105, '#f2f2ee')): o.append(box(-.07, .07, -.060, -.04, z - .03, z + .03, c, 50, .012, 3))
    for x, z, w in ((0, .055, .012), (0, -.025, .012), (0, -.105, .012)): o.append(box(x - w, x + w, -.0635, -.058, z - .012, z + .012, '#23252e', 30, .003))
    o += [box(-.05, .05, -.022, .022, .14, .22, STEEL, CHROME, .008), box(-.028, .028, -.011, .011, .20, .50, '#d5d9e0', CHROME, .005), box(-.006, .006, -.014, .014, .22, .47, '#8b919b', CHROME, .003), lathe([(0, 0), (.028, 0), (.0, .035)], '#d5d9e0', CHROME, 4).at(move(0, 0, .495) @ size(1, .4, 1))]
    for i, w in enumerate((.022, .014, .026, .010, .020, .012)): z = .27 + i * .036; o.append(box(.02, .03 + w, -.010, .010, z, z + .022, '#d5d9e0', CHROME, .004))
    t = np.linspace(0, 2 * math.pi, 25); o.append(tube([(.07 * math.cos(a), .02 * math.sin(a), -.255 + .07 * math.sin(a)) for a in t], .008, STEEL, CHROME, 7)); return put(o)

def aerial():
    """What brings the lightning down: off somebody's roof."""
    s = '#d2d6dd'; o = [tube([(0, 0, .03), (0, 0, .97)], .017, s, CHROME, 12), tube([(0, -.44, .875), (0, .44, .875)], .012, s, CHROME, 8), ball('#e8463c', 60, 14, 10, move(0, 0, .985) @ size(.026))]
    for i in range(7): y = -.40 + i * .13; w = .36 - i * .032; o += [tube([(-w, y, .893), (w, y, .893)], .0085, s, CHROME, 7), box(-.02, .02, y - .018, y + .018, .868, .905, '#23252e', 30, .005)] + [ball('#23252e', 30, 8, 6, move(k * w, y, .893) @ size(.013)) for k in (-1, 1)]
    o += [box(-.05, .05, -.045, .045, .48, .62, '#23252e', 40, .015, 3), tube([(0, -.05, .55), (.05, -.10, .42), (.02, -.09, .22), (.06, -.05, .06)], .006, '#23252e', 40, 6), lathe([(0, 0), (.13, 0), (.135, .012), (.12, .035), (.03, .05), (0, .05)], '#e8463c', 60, 28)]; return put(o)


# --- the shop

def wood(q, a='#c08a4e', b='#8d5a2c', k=5):
    g = np.clip(.5 + .5 * np.sin(q.p[..., 2] * 38 * k / 5 + 3 * noise(q.p, 3)), 0, 1)[..., None]; q.c = rgb(a) * (1 - g * .45) + rgb(b) * g * .45; return q

def shelf(cx, cy, bays, tint):
    """A gondola, 1.1 m wide, 6.4 long and 1.3 high, with three bays of goods to a side."""
    o = [box(-.53, .53, -3.16, 3.16, 0, .13, '#343a42', 40, .01), box(-.025, .025, -3.17, 3.17, .13, 1.27, '#d3d6d2', 40, .005), box(-.55, .55, -3.2, 3.2, 1.262, 1.30, '#efeadb', 55, .016), box(-.56, .56, -3.205, 3.205, 1.225, 1.264, tint, 60, .01)]
    for y in (-3.18, 3.18): o += [box(-.55, .55, y - .03, y + .03, .0, 1.275, '#efeadb', 45, .012), box(-.42, .42, y - .036, y + .036, .55, 1.10, tint, 45, .01)]
    for y in (-1.06, 1.06): o.append(box(-.50, .50, y - .010, y + .010, .13, 1.23, '#cfd3cf', 45, .003))
    for s in (-1, 1):
        for z in (.165, .535, .905): o += [box(*sorted((0, s * .535)), -3.15, 3.15, z - .024, z - .002, '#e6e4da', 45, .004), box(*sorted((s * .532, s * .546)), -3.15, 3.15, z - .046, z + .004, tint, 50, .004)]
        r = random.Random(int(cx * 10 + s))
        for z in (.165, .535, .905):
            for i in range(14): y = -3.0 + i * .44 + r.uniform(-.06, .06); o.append(box(*sorted((s * .546, s * .549)), y - .045, y + .045, z - .040, z - .004, '#fffdf4', 30, .001))
    q = [put(o)]
    for i, b in enumerate(bays):
        s = -1 if i < 3 else 1; g = goods('ExpressLane/Bays', b); g = g.pick(g.p[..., 2].max(1) < 1.335); g = g.at(size(.915, 1, .955)); q.append(g.at(move(s * .52, (i % 3 - 1) * 2.12, .003) @ rot('z', 90 * s)))
    return [p.at(move(cx, cy)) for p in q]

def table(w, d, high, cloth=None):
    """Boards on legs. cloth: what hangs down round it."""
    top = [wood(box(-w / 2 + i * w / 5 + .003, -w / 2 + (i + 1) * w / 5 - .003, -d / 2, d / 2, high - .05, high, '#ffffff', 40, .008)) for i in range(5)]; o = top + [wood(box(*sorted((x * (w / 2 - .03), x * (w / 2 - .12))), *sorted((y * (d / 2 - .03), y * (d / 2 - .12))), 0, high - .05, '#ffffff', 25, .01), '#9c6a38', '#6e431f') for x in (-1, 1) for y in (-1, 1)]
    o.append(wood(box(-w / 2 + .06, w / 2 - .06, -d / 2 + .06, d / 2 - .06, .12, .16, '#ffffff', 25, .008), '#9c6a38', '#6e431f'))
    if cloth:
        n = 60; P, N, C = [], [], []
        def at(i, z):
            t = i / n * 4; k = int(t) % 4; f = t - int(t); c = [(-1, -1), (1, -1), (1, 1), (-1, 1)]; a, b = np.array(c[k]), np.array(c[(k + 1) % 4]); q = a + (b - a) * f; out = np.array([(0, -1), (1, 0), (0, 1), (-1, 0)][k]); wv = .014 * math.sin(i * 2 * math.pi / 5) * (1 - z); return np.array([q[0] * (w / 2 + .008) + out[0] * wv, q[1] * (d / 2 + .008) + out[1] * wv, high - .012 - (1 - z) * .20 - (0.018 * abs(math.sin(i * math.pi / 5)) if z == 0 else 0)]), out
        for i in range(n):
            (a, o0), (b, _), (c_, _), (e, _) = at(i, 0), at(i + .999, 0), at(i + .999, 1), at(i, 1); nn = np.array([*o0, .1]) / math.hypot(1, .1); col = rgb(cloth if (i // 5) % 2 == 0 else '#fbf5e6')
            for t in ((a, b, c_), (a, c_, e)): P.append(t); N.append([nn] * 3); C.append([col] * 3)
        P, N = np.array(P), np.array(N); g = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); bad = (g * N[:, 0]).sum(1) < 0; P[bad] = P[bad][:, ::-1].copy(); o.append(Fine(P, N, np.array(C), np.full(len(P), 18.)))
    return put(o)

def crate(w, d, high, floor='#d9a25a', seed=1):
    """A box of slats with a lid on it, for what stands alone."""
    o = []; r = random.Random(seed)
    for s in (-1, 1):
        for i in range(4): z0 = .04 + i * (high - .1) / 4; q = box(-w / 2, w / 2, *sorted((s * (d / 2 - .025), s * d / 2)), z0, z0 + (high - .1) / 4 - .02, '#ffffff', 22, .006); o.append(wood(q, '#c8955a', '#94602f')); q = box(*sorted((s * (w / 2 - .025), s * w / 2)), -d / 2 + .02, d / 2 - .02, z0, z0 + (high - .1) / 4 - .02, '#ffffff', 22, .006); o.append(wood(q, '#c8955a', '#94602f'))
        for t in (-1, 1): o.append(wood(box(*sorted((s * (w / 2 - .06), s * (w / 2 + .012))), *sorted((t * (d / 2 - .06), t * (d / 2 + .012))), 0, high - .05, '#ffffff', 22, .008), '#a8713a', '#754722'))
    o += [wood(box(-w / 2 - .01, w / 2 + .01, -d / 2 - .01, d / 2 + .01, high - .05, high, '#ffffff', 38, .012), floor, '#a5682e'), box(-w / 2 + .03, w / 2 - .03, -d / 2 + .03, d / 2 - .03, .02, high - .06, '#4a2e18', 10, .003)]; return put(o)

def counter():
    """A register with its belt, 1.1 m wide, 2.4 long and about 0.9 high. Whoever pays stands at -x."""
    o = [box(-.52, .52, -1.18, 1.18, 0, .10, '#2b2e34', 30, .01), box(-.50, .50, -1.16, 1.16, .10, .84, '#ece7d8', 45, .02, 3), box(-.512, -.49, -1.14, 1.14, .30, .56, '#d8412c', 55, .01), box(-.514, -.49, -1.14, 1.14, .585, .605, STEEL, CHROME, .004),
         box(-.55, .55, -1.2, 1.2, .83, .885, STEEL, CHROME, .012), box(-.34, .10, -1.17, .22, .872, .898, '#17181b', 30, .008), box(-.40, -.35, -1.18, .30, .88, .925, STEEL, CHROME, .010), box(.11, .15, -1.18, .30, .88, .925, STEEL, CHROME, .010),
         box(-.34, .10, .26, .60, .878, .893, '#3a3f47', CHROME, .004), box(-.24, .0, .32, .54, .889, .896, '#d5402c', 160, .003), box(-.34, .30, .66, 1.16, .876, .892, '#b8bec7', CHROME, .006)]
    for i in range(16): y = -1.12 + i * .083; o.append(box(-.33, .09, y, y + .008, .8975, .8995, '#2c2e33', 25, .001))
    o += [tube([(.42, 1.0, .86), (.42, 1.0, 1.72)], .02, STEEL, CHROME, 10), box(.29, .55, .95, 1.05, 1.62, 1.86, '#fff4d8', 185, .03, 3)]  # it is open
    o += [box(-.47, -.41, .40, .52, .885, 1.02, '#2a2d33', 40, .012), box(-.482, -.45, .41, .51, .95, 1.07, '#33363e', 40, .008).at(np.eye(4)), box(-.486, -.48, .42, .50, 1.0, 1.05, '#7fe0ff', 150, .002)]
    for y, c in ((-.55, '#f2b632'), (-.15, '#d8412c')): o.append(box(-.32, .08, y - .015, y + .015, .899, .935, c, 45, .012))
    return put(o)

def till():
    """The register itself."""
    b = '#3a3f49'; o = [box(-.20, .20, -.18, .18, 0, .11, b, 45, .015, 3), box(-.185, .185, -.187, -.17, .02, .09, '#22252b', 45, .006), box(-.03, .03, -.195, -.18, .045, .06, STEEL, CHROME, .004), box(-.19, .19, -.10, .17, .10, .20, '#4a505c', 45, .02, 3).at(np.eye(4))]
    for i in range(5):
        for j in range(4): x, y = -.15 + i * .062, -.085 + j * .05; o.append(box(x, x + .048, y, y + .036, .198, .212, '#e8463c' if i == 4 and j == 0 else '#35a84a' if i == 4 and j < 3 else '#f2f0e8', 45, .005))
    o += [tube([(0, .12, .18), (0, .13, .30)], .018, STEEL, CHROME, 8), box(-.16, .16, .10, .14, .27, .47, '#22252b', 50, .012, 3).at(np.eye(4)), box(-.14, .14, .094, .101, .29, .45, '#9ff0c0', 160, .003), box(.10, .17, .02, .10, .20, .235, '#d9dbe0', 40, .006), box(.115, .155, .055, .060, .23, .33, '#fffef6', 15, .001)]; return put(o)

def fridge(bays, wide=.9, deep=.8, high=2.0, glass=None):
    """A tall one with a glass door. It looks towards -y; glass takes what one sees through."""
    w, d = wide / 2, deep / 2; o = [box(-w + .01, w - .01, d - .05, d + .004, .01, high - .01, '#dfe4e8', 40, .012), box(-w, -w + .045, -d, d, 0, high, '#2f6fc4', 60, .014), box(w - .045, w, -d, d, 0, high, '#2f6fc4', 60, .014), box(-w, w, -d, d, 0, .22, '#262a31', 35, .012), box(-w, w, -d, d, high - .30, high, '#2f6fc4', 60, .02, 3), box(-w + .07, w - .07, -d - .012, -d + .01, high - .25, high - .07, '#e9f6ff', 178, .01),
        box(-w + .04, w - .04, d - .07, d - .045, .22, high - .3, '#cfe2ea', 125, .003), box(-w + .05, w - .05, -d + .04, -d + .07, high - .33, high - .31, '#ffffff', 200, .003)]
    for i in range(5): o.append(box(-w + .1, w - .1, -d - .006, -d + .004, .05 + i * .03, .062 + i * .03, '#0f1114', 20, .002))
    for z in (.62, 1.02, 1.40): o.append(box(-w + .04, w - .04, -d + .1, d - .06, z - .014, z, '#dfe5e8', CHROME, .003))
    for x in (-w + .045, w - .045): o.append(box(x - .018, x + .018, -d - .035, -d + .005, .23, high - .31, '#1c2026', 50, .006))
    for z in (.245, high - .325): o.append(box(-w + .03, w - .03, -d - .035, -d + .005, z - .018, z + .018, '#1c2026', 50, .006))
    o.append(tube([(w - .09, -d - .03, .8), (w - .09, -d - .075, .83), (w - .09, -d - .075, 1.27), (w - .09, -d - .03, 1.30)], .012, STEEL, CHROME, 8))
    r = [put(o)]
    for z, (b, k) in zip((.23, .62, 1.02, 1.40), bays):
        g = goods('ExpressLane/Bays', b); lv = (.17, .56, .95)[k]; m = g.mid; g = g.pick((g.p[..., 2].min(1) > lv - .02) & (g.p[..., 2].max(1) < lv + .375) & (g.p[..., 1].max(1) < .30)); part = pieces(g); x = np.abs(g.p[..., 0]).max(1); wide_ = np.zeros(part.max() + 1); np.maximum.at(wide_, part, x); g = g.pick(wide_[part] < w - .05); r.append(g.at(move(0, -d + .13, z - lv + .002) @ size(1, 1, .92 if z > 1.3 else .97)))
    if glass is not None: glass.append(box(-w + .06, w - .06, -d - .018, -d - .010, .26, high - .34, '#9fc7d8', 230, .002))
    return r

def chest():
    """A freezer one looks into from above."""
    o = [box(-.85, .85, -.40, .40, 0, .12, '#262a31', 35, .012), box(-.86, .86, -.42, .42, .10, .78, '#f1f3f4', 60, .05, 4), box(-.865, .865, -.426, .426, .40, .54, '#2f6fc4', 60, .01), box(-.88, .88, -.44, .44, .76, .84, '#c9d3da', 55, .02, 3), box(-.80, .80, -.36, .36, .835, .846, '#9fdcf2', 125, .004)]
    r = random.Random(2)
    for i in range(9):
        for j in range(3): x, y = -.70 + i * .172, -.24 + j * .24; o.append(box(x - .075, x + .075, y - .10, y + .10, .835, .868 + r.uniform(0, .02), r.choice(('#e8463c', '#f6f1e2', '#2f7be8', '#f2b632', '#35a84a', '#e5488c')), 45, .008))
    for x in (-.84, 0, .84): o.append(box(x - .02, x + .02, -.40, .40, .85, .90, STEEL, CHROME, .006))
    for y in (-.40, .40): o.append(box(-.86, .86, y - .02, y + .02, .85, .90, STEEL, CHROME, .006))
    return put(o)

def wet():
    """Careful, somebody has mopped."""
    o = []
    for s in (-1, 1):
        o.append(box(-.15, .15, -.008, .008, 0, .62, '#f6c21e', 45, .006).at(move(0, s * -.155, 0) @ rot('x', -s * 14)))
        o.append(fine(Part([(-.09, 0, .22), (.09, 0, .22), (0, 0, .40)], [(0, 1, 2) if s > 0 else (0, 2, 1)], rgb('#1a1a1a'))).at(move(0, s * -.155 - s * .010, 0) @ rot('x', -s * 14))); o.append(box(-.09, .09, -.0095, .0095, .47, .50, '#1a1a1a', 20, .001).at(move(0, s * -.155, 0) @ rot('x', -s * 14)))
    o.append(box(-.06, .06, -.03, .03, .58, .625, '#f6c21e', 45, .01)); return put(o)


# --- outside

def carts(n, shift=.31):
    """One pushed into the other, towards +x."""
    c = put([goods('ExpressLane/Cart', 'Frame_Goods'), goods('ExpressLane/Cart', 'Tint_Goods')]); c.c[len(goods('ExpressLane/Cart', 'Frame_Goods')):] = rgb('#d8412c'); return c if n == 1 else put([c.at(rot('z', 90)).at(move((n - 1) / 2 * shift - i * shift)) for i in range(n)])

def cone():
    o = lathe([(.16, .03), (.150, .04), (.030, .60), (.022, .62), (0, .62)], '#f0621c', 40, 28); z = o.p[..., 2].mean(1); o = put([box(-.22, .22, -.22, .22, 0, .035, '#23252a', 20, .012, 3), lathe([(.16, .03), (.150, .04), (.118, .19)], '#f0621c', 40, 28), lathe([(.118, .19), (.121, .19), (.092, .33), (.089, .33)], '#fbf7ee', 60, 28), lathe([(.089, .33), (.074, .40)], '#f0621c', 40, 28), lathe([(.074, .40), (.077, .40), (.060, .48), (.057, .48)], '#fbf7ee', 60, 28), lathe([(.057, .48), (.030, .60), (.022, .62), (0, .62)], '#f0621c', 40, 28)]); return o

def cardboard(c='#bd8850', seed=0):
    """A parcel, 0.52 x 0.44 x 0.4, taped, with its flaps a little up."""
    r = random.Random(seed); q = box(-.26, .26, -.22, .22, 0, .385, c, 12, .010); q.c *= (.95 + .06 * noise(q.p, 7))[..., None]; o = [q]
    for s in (-1, 1): o.append(box(-.262, .262, *sorted((s * .004, s * .222)), .383, .390, c, 12, .002).at(move(0, s * .22, .386) @ rot('x', -s * r.uniform(0, 7)) @ move(0, -s * .22, -.386)))
    o += [box(-.264, .264, -.035, .035, .391, .398, '#e2cd98', 60, .001), box(-.2645, -.258, -.035, .035, .27, .395, '#e2cd98', 60, .001), box(.258, .2645, -.035, .035, .27, .395, '#e2cd98', 60, .001), box(.03, .20, -.2225, -.218, .20, .31, '#fbf9f2', 30, .001)]
    for i in range(6): o.append(box(.045 + i * .024, .045 + i * .024 + r.choice((.006, .012)), -.2235, -.221, .215, .26, '#23252a', 20, .0005, 1))
    o.append(box(-.20, -.10, -.2230, -.218, .06, .15, '#8d5a2c', 12, .001)); return put(o)

def hole():
    """The asphalt has gone, 1.8 by 1.3 m, with its rim broken up. One doesn't see how deep it is."""
    r = random.Random(4); n = 44; ph = [r.uniform(0, 6.3) for _ in range(4)]; k = lambda a: 1 + .10 * math.sin(2 * a + ph[0]) + .07 * math.sin(3 * a + ph[1]) + .05 * math.sin(7 * a + ph[2]) + .03 * math.sin(13 * a + ph[3])
    ring = [(1.10, .012, '#3a3b3d'), (1.0, .055, '#56544e'), (.90, .050, '#4a4843'), (.84, .020, '#2a2826'), (.70, .014, '#0a0b0d'), (0, .013, '#050607')]; V = [[(rx * .92 * k(a) * math.cos(a), rx * .68 * k(a) * math.sin(a), z + (.018 * math.sin(a * 11 + i) if 0 < i < 3 else 0)) for a in np.arange(n) * 2 * math.pi / n] for i, (rx, z, c) in enumerate(ring)]; P, C = [], []
    for i in range(len(ring) - 1):
        for j in range(n):
            m = (j + 1) % n; a, b, c, d = V[i][j], V[i][m], V[i + 1][m], V[i + 1][j]; ca, cb = rgb(ring[i][2]), rgb(ring[i + 1][2])
            for t, q in (((a, b, c), (ca, ca, cb)), ((a, c, d), (ca, cb, cb))):
                if np.linalg.norm(np.cross(np.subtract(t[1], t[0]), np.subtract(t[2], t[0]))) > 1e-9: P.append(t); C.append(q)
    P = np.array(P); g = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]); g /= np.linalg.norm(g, axis=1, keepdims=True); o = [Fine(P, np.repeat(g[:, None], 3, 1), np.array(C), np.full(len(P), 12.))]
    for i in range(26):  # what it broke into
        a = r.uniform(0, 6.3); d = r.uniform(.98, 1.16); s = r.uniform(.04, .13); q = box(-s, s, -s * .7, s * .8, -.02, s * .8, r.choice(('#46474a', '#38393c', '#5a5852')), 15, s * .22); q = bent(q, lambda p: p + s * .25 * np.stack([noise(p + i, 9 / s * .3), noise(p + 7 + i, 9 / s * .3), .5 * noise(p + 3 + i, 9 / s * .3)], -1)); o.append(q.at(move(d * .92 * k(a) * math.cos(a), d * .68 * k(a) * math.sin(a), .02) @ rot('z', r.uniform(0, 360)) @ rot('x', r.uniform(-20, 20))))
    return put(o)

def lamp():
    """A street lamp with two arms, 6.2 m high. Its light comes from (+-1.7, 0, 6)."""
    c = '#4a5058'; o = [lathe([(0, 0), (.24, 0), (.24, .05), (.19, .10), (.16, .55), (.12, .62), (.085, .66), (.06, 5.9), (0, 5.95)], c, 55, 20), lathe([(.19, .10), (.20, .10), (.20, .14), (.19, .14)], '#2f343a', 40, 20), ball(c, 55, 14, 10, move(0, 0, 5.98) @ size(.10))]
    for s in (-1, 1):
        o.append(tube([(s * .04, 0, 5.75), (s * .45, 0, 6.12), (s * 1.0, 0, 6.24), (s * 1.42, 0, 6.22)], [.045, .042, .038, .036], c, 55, 12)); h = ball('#3d434a', 60, 22, 14).at(move(s * 1.70, 0, 6.16) @ size(.40, .17, .11)); h = h.pick(h.mid[:, 2] > 6.10); o += [h, box(s * 1.70 - .37, s * 1.70 + .37, -.155, .155, 6.085, 6.112, '#2f343a', 50, .012, 3), box(s * 1.70 - .28, s * 1.70 + .28, -.11, .11, 6.062, 6.09, '#ffd49a', 200, .012, 3)]
    return put(o)

def flame():
    """A tongue of fire, 1 wide and about 2 high."""
    q = ball('#ffb347', 200, 28, 26)
    def f(p):
        t = (p[..., 2] + 1) / 2; r = (np.sin(np.minimum(t * 1.25 + .10, 1.0) * math.pi) ** .8 * (1 - t) ** .35 + .02); w = .16 * t * t; x, y = p[..., 0], p[..., 1]; h = np.maximum(np.sqrt(np.maximum(1 - p[..., 2] ** 2, 1e-9)), 1e-4)
        tongue = 1 + .28 * np.sin(3 * np.arctan2(y, x) + t * 7) * t + .14 * np.sin(5 * np.arctan2(y, x) - t * 9); return np.stack([x / h * r * .5 * tongue + w * np.sin(t * 6), y / h * r * .5 * tongue + w * np.cos(t * 5 + 1), t * 1.15 + .16 * t * np.sin(3 * np.arctan2(y, x) + 1)], -1)
    r = bent(q, f); t = np.clip(q.p[..., 2] * .5 + .5, 0, 1)[..., None]; r.c = rgb('#fff0b0') * (1 - t) ** 1.5 + rgb('#ff7a1c') * (1 - (1 - t) ** 1.5); r.c[..., 1] *= (1 - .75 * t[..., 0] ** 1.6); return r

def cloud(seed=1, seg=30, rings=20, deep=.30):
    """A round thing with bumps: smoke, and what an explosion is made of. About 1 across from its middle."""
    r = np.random.default_rng(seed); q = ball('#ffffff', 0, seg, rings); d = r.normal(size=(15, 3)); d /= np.linalg.norm(d, axis=1, keepdims=True); s = r.uniform(.35, .75, 15)
    def f(p):
        n = p / np.maximum(np.linalg.norm(p, axis=-1, keepdims=True), 1e-9); b = np.max(np.stack([np.exp(-((1 - n @ v) / (.16 * k)) ** 1) * k for v, k in zip(d, s)]), 0); return n * (.72 + deep * b / .75 + .02 * noise(n, 6))[..., None]
    o = bent(q, f); o.rad = np.linalg.norm(o.p, axis=2); return o


def billow(seed, seg=34, rings=22, many=34):
    """A round thing like a cauliflower: full lumps with sharp creases between them. About 1 across from its middle; rad: 0 in a crease, 1 on a lump."""
    r = np.random.default_rng(seed); q = ball('#ffffff', 0, seg, rings); d = r.normal(size=(many, 3)); d /= np.linalg.norm(d, axis=1, keepdims=True); s = r.uniform(.8, 1.15, many)
    def up(p): n = p / np.maximum(np.linalg.norm(p, axis=-1, keepdims=True), 1e-9); w = np.max(np.stack([k - np.arccos(np.clip(n @ v, -1, 1)) ** 2 * 3.2 for v, k in zip(d, s)]), 0); return n, np.clip(w, 0, 1.15) / 1.15
    def f(p): n, w = up(p); return n * (.70 + .32 * np.sqrt(w))[..., None]
    w = up(q.p)[1]; o = bent(q, f); o.rad = w; return o

def boom():
    """An explosion, 2 across and 2 high: white-hot below and in every crease, orange on its lumps, soot on top, and tongues that shoot out of it."""
    r = np.random.default_rng(12); o = []; hot, orange, red, soot = (rgb(c) for c in ('#ffd9a0', '#ff8a2c', '#b8300a', '#1c0c08'))
    balls = [((0, 0, .72), .66), ((-.42, .1, .55), .42), ((.44, -.08, .52), .44), ((.05, .42, .6), .46), ((-.05, -.42, .58), .44), ((-.34, -.2, 1.15), .42), ((.32, .2, 1.22), .44), ((.05, -.12, 1.55), .40), ((-.62, .28, .95), .27), ((.66, .2, .98), .28), ((.4, -.44, 1.0), .30), ((-.3, .46, 1.12), .30), ((-.2, .1, 1.80), .24), ((.36, -.1, 1.70), .22)]
    for i, (at, big) in enumerate(balls):
        q = billow(40 + i, 38 if big > .4 else 26, 26 if big > .4 else 18, 40 if big > .4 else 22); w = np.asarray(q.rad); a = r.uniform(0, 360)
        q = q.at(move(*at) @ rot('z', a) @ size(big, big, big)); z = q.p[..., 2]; t = np.clip(w * 1.22 - .14 + (z - .8) * .38, 0, 1)[..., None]; dark = (np.clip((z - .85) * 1.5 + r.uniform(-.25, .45), 0, 1) * np.clip(w * 2.2 - .7, 0, 1))[..., None]
        c = np.where(t < .45, hot + (orange - hot) * t / .45, orange + (red - orange) * (t - .45) / .55); q.c = c + (soot - c) * dark; q.a[:] = 200; o.append(q)
    for i in range(11):
        a, up = i * 2.4 + r.uniform(-.3, .3), r.uniform(.15, .85); long, thick = r.uniform(.45, .8), r.uniform(.035, .075); way = np.array((math.cos(a) * math.cos(up), math.sin(a) * math.cos(up), math.sin(up)))
        side = np.cross(way, (0, 0, 1)); side /= np.linalg.norm(side); m = np.eye(4); m[:3, 0] = side; m[:3, 1] = np.cross(way, side); m[:3, 2] = way; m[:3, 3] = way * .55 + (0, 0, .55)
        q = lathe([(thick, 0), (thick * 1.1, long * .25), (thick * .6, long * .65), (.001, long)], '#ffc070', 0, 9, 80); q.a[:] = 200; o.append(q.at(m))
    q = put(o); q.p[..., 2] = np.maximum(q.p[..., 2], 0); return q

def tornado():
    """A funnel, 6.4 high and 4 across at the top, with a lean and dust round its foot."""
    zs = np.linspace(0, 1, 40); q = lathe([(.30 + .16 * math.exp(-z * 14) + 1.75 * z ** 2.1 + .035 * math.sin(z * 55), z * 6.4) for z in zs], '#59636b', 0, 44, 180)
    def f(p): x, y, z = p[..., 0], p[..., 1], p[..., 2]; t = z / 6.4; a = np.arctan2(y, x); k = 1 + .07 * np.sin(3 * a + z * 5) + .04 * np.sin(5 * a - z * 8); return np.stack([x * k + .35 * np.sin(t * 3.4), y * k + .2 * np.sin(t * 4.5 + 1), z], -1)
    r = bent(q, f); a = np.arctan2(q.p[..., 1], q.p[..., 0]); r.c *= (.82 + .24 * np.sin(3 * a + q.p[..., 2] * 5))[..., None]; return put([r] + [cloud(k, 18, 12).at(move(.55 * math.cos(k * 1.3), .55 * math.sin(k * 1.3), .12) @ size(.42, .42, .26)) for k in range(5)])

def pool():
    """Spilt milk."""
    n = 56; k = lambda a: 1 + .10 * math.sin(3 * a + 1) + .06 * math.sin(5 * a + 2) + .04 * math.sin(9 * a); ring = [(1.17, .002, .55), (1.15, .014, .8), (1.06, .022, 1), (.5, .022, 1), (0, .022, 1)]; P, N = [], []
    V = [[np.array((r * k(a) * math.cos(a), r * k(a) * math.sin(a) * .92, z)) for a in np.arange(n) * 2 * math.pi / n] for r, z, _ in ring]; up = [np.array([(math.cos(a) * (1 - w), math.sin(a) * (1 - w), w + .01) for a in np.arange(n) * 2 * math.pi / n]) for _, _, w in ring]; up = [u / np.linalg.norm(u, axis=1, keepdims=True) for u in up]
    for i in range(4):
        for j in range(n):
            m = (j + 1) % n
            for t in (((i, j), (i, m), (i + 1, m)), ((i, j), (i + 1, m), (i + 1, j))): P.append([V[a][b] for a, b in t]); N.append([up[a][b] for a, b in t])
    return Fine(P, N, rgb('#fbfaf5'), np.full(len(P), 95.))

def sack(seed=0):
    """A paper bag from the shop, with something looking out of it."""
    r = random.Random(seed); q = box(-.11, .11, -.075, .075, 0, .34, '#c49a62', 8, .006); q = bent(q, lambda p: p + .006 * np.stack([noise(p + seed, 22), noise(p + 3 + seed, 22), 0 * p[..., 0]], -1) * (p[..., 2:3] > .02)); o = [q, box(-.098, .098, -.063, .063, .335, .343, '#3a2a18', 5, .001)]
    names = (('02', .30), ('32', .34), ('16', .26), ('08', .26), ('29', .24)); a, b = names[seed % 5], names[(seed + 2) % 5]
    for (n, h), x in ((a, -.045), (b, .05)): g = stand(goods('ExpressLane/Goods', n + '_Goods'), h); w = max(g.hi[0] - g.lo[0], g.hi[1] - g.lo[1]); g = g.at(size(min(1, .10 / w), min(1, .10 / w), 1)) if w > .10 else g; o.append(g.at(move(x, r.uniform(-.015, .015), .20) @ rot('y', r.uniform(-7, 7)) @ rot('z', r.uniform(0, 90))))
    return put(o)
