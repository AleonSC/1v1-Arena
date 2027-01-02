"""What drives in Shotgun: the family's car (Probable Cause's estate, inside and out), and all the others. They face -y."""
import math
import numpy as np
from borrow import *

RIDE = 1.1                      # how much larger than there the family's car is: so three people, their hair and a dog fit into it
HINGE = np.array([-.878, -1.18, 0])  # what its open door turns on, before that
YELLOW, WOOD = '#f2b632', '#8a5d33'


def lit(q, was, now): q.c[(q.k == was)] = rgb(now); return q
def paint(q, c): on = q.a == PAINT; q.c = np.where(on[..., None], np.clip(q.c * rgb(c), 0, 1), q.c); q.a = np.where(on, 88, q.a); return q
def keep(q, on): r = q.pick(on); r.k = q.k[on]; return r


def shell(own=False, lights=False):
    q = built('ProbableCause/Wagon', 'Shell', lights, own)
    if not own:  # another colour, and the dirt on it stays
        on = q.k == PAINT_; q.c[on] = np.clip(q.c[on] * rgb(YELLOW) / rgb('#8f9a5b') * 1.04, 0, 1)
    return q


def wheels(x=.80, r=.33, axles=(1.46, -1.44)):
    w = built('ProbableCause/Wagon', 'WagonWheel'); return put([w.at(move(s * x, -z, r) @ rot('z', 0 if s > 0 else 180)) for s in (-1, 1) for z in axles])


def wide(y, z):
    """Half its width there (Art/ProbableCause/wagon.py)."""
    t = (y - .27) / .77; return .905 - .060 * (1 - min(1, t / .35)) ** 2 - .050 * max(0, (t - .62) / .38) ** 2 - .012 * max(0, z - 1.2)


def family():
    """The car itself, its front passenger's door (round its hinge), and its glass. The passenger's side is -x."""
    q = shell(lights=True); num = pieces(q); lo = np.full((num.max() + 1, 3), 9.); hi = -lo
    np.minimum.at(lo, num, q.p.min(1)); np.maximum.at(hi, num, q.p.max(1)); mid = (lo + hi) / 2
    # what lies about on the back seat has to go: somebody sits there now
    junk = (lo[:, 2] > .575) & (hi[:, 2] < 1.12) & (np.abs(mid[:, 0]) < .70) & (mid[:, 1] > .55) & (mid[:, 1] < 1.02) & (hi[:, 1] < 1.06)
    across = ((hi[:, 0] > -.6) & (lo[:, 0] < -.7))[num]  # the dashboard, the floor: they stay, whatever the door does
    q.k = q.k + 1000 * (across & (q.k != PAINT_)); q = keep(q, ~junk[num])
    c = q.mid; vent = (q.k % 1000 == 3) & (c[:, 1] > -1.25) & (c[:, 1] < -1.13) & (c[:, 2] > 1.03) & (c[:, 2] < 1.08); q.p[vent] += (0, 0, .024)  # the bonnet's end came through it
    for n in range(16):
        if n in (4, 11, 14): continue
        o = built('ProbableCause/Wagon', f'Lid{n}', True); r = put([q, o]); r.k = np.r_[q.k, o.k]; q = r
    for n in ('SteerWheel', 'Dice', 'Hula', 'MirrorGlass', 'SideGlass'): o = built('ProbableCause/Wagon', n, True); r = put([q, o]); r.k = np.r_[q.k, o.k]; q = r
    # no rain gets into it
    c = q.mid; within = (np.abs(c[:, 0]) < .842) & (c[:, 2] > .33) & (c[:, 2] < 1.472) & (c[:, 1] > -1.20) & (c[:, 1] < 2.35) & ~np.isin(q.k % 100, (PAINT_, CHROME_, METAL_, GLOW_, HEAD_, TAIL_, LENS_, DIAL_)); q.a[within] = DRY; q.dry = within
    # the door comes out
    q.k = q.k + 100 * within
    for ax, at in ((1, -1.18), (1, .32), (2, .335), (0, -.77)): q = cut(q, ax, at)
    c = q.mid; out = (c[:, 0] < -.77) & (q.k < 1000) & (c[:, 1] > -1.18) & (c[:, 1] < .32) & (c[:, 2] > .335) & (c[:, 2] < 1.047); out |= (c[:, 0] < -.862) & (c[:, 1] > -1.10) & (c[:, 1] < -.88) & (c[:, 2] > 1.03) & (c[:, 2] < 1.2)
    belt = (c[:, 0] > -.815) & (c[:, 1] > .2); out &= ~belt
    out |= (q.k % 1000 == 25) & (c[:, 0] < -.82) & (c[:, 1] > -1.18) & (c[:, 1] < .32) & (c[:, 2] > 1.02) & (c[:, 2] < 1.065)  # the ledge under its window
    seal = (q.k % 100 == 3) & (c[:, 0] < -.8) & (np.abs(c[:, 2] - 1.047) < .013) & (np.abs(c[:, 1] + .43) < .75)  # the rubber the window stood in
    body, door = keep(q, ~out & ~seal), keep(q, out & ~seal)
    # what one sees where it was, and the edges of it
    def side(z, x0, col, a, to):
        """A wall across the car's side at z, from x0 to the skin. to: it faces ahead (1) or back (-1)."""
        P, ys = [], np.linspace(.335, 1.04, 9)
        for y0, y1 in zip(ys[:-1], ys[1:]):
            v = [(-x0, -z, y0), (-wide(y0, z) + .002, -z, y0), (-wide(y1, z) + .002, -z, y1), (-x0, -z, y1)]
            for t in ((0, 1, 2), (0, 2, 3)): P.append([v[i] for i in (t if to < 0 else t[::-1])])
        P = np.array(P); n = np.cross(P[0, 1] - P[0, 0], P[0, 2] - P[0, 0]); assert n[1] * to < 0; return Fine(P, np.full((len(P), 3, 3), (0., -to, 0.)), rgb(col), np.full(len(P), float(a)))
    dark = '#b98a22'
    jamb = put([side(-.32, .70, dark, 60, 1), side(1.18, .70, dark, 60, -1), box(-.903, -.80, -1.18, .32, .30, .337, '#c9ced6', 70, .004), box(-.848, -.838, -1.18, .32, .337, .356, '#141312', 15, .003)])
    ends = np.array([(-.846, -z, y) for y, z in ((.36, 1.0), (.60, .93), (.66, .845), (.75, .815), (.92, .812), (1.03, .80), (1.075, .806), (1.105, .835), (1.118, .92), (1.115, 1.05), (1.095, 1.17), (.36, 1.17))]); mid_ = np.array([-.846, -1.05, .85])
    cap = np.array([[mid_, ends[i], ends[(i + 1) % 12]] for i in range(12)]); cap = cap[:, ::-1] if np.cross(cap[0, 1] - cap[0, 0], cap[0, 2] - cap[0, 0])[0] > 0 else cap; jamb = put([jamb, Fine(cap, np.full(cap.shape, (-1., 0, 0)), rgb('#4a3527'), np.full(12, float(DRY)))])  # the dashboard's end
    edge = put([box(-.862, -.832, -1.178, .318, 1.030, 1.043, '#1b1917', 15, .003), side(1.178, .838, dark, 60, 1), side(-.318, .838, dark, 60, -1), box(-.895, -.838, -1.178, .318, .335, .345, dark, 60, .003), box(-.90, -.86, .300, .322, .84, .90, '#c9ced6', CHROME, .006)])
    lamp = [box(-.10, .10, .10, .22, 1.452, 1.464, '#fff2cf', 200, .004)]
    car = put([body, wheels(), jamb] + lamp); door = put([door, edge]).at(move(*-HINGE)); big = size(RIDE)
    panes = [built('ProbableCause/Wagon', n) for n in ('Glass', 'Window0', 'Window2', 'Window3')]  # the one beside the passenger is down
    g = put(panes); seen, one = set(), []
    for i, m in enumerate(np.round(g.mid + g.p.min(1) + g.p.max(1), 2)):
        k = tuple(m); one.append(k not in seen); seen.add(k)
    g = g.pick(np.array(one)); g.a[:] = 230
    return car.at(big), door.at(big), g.at(big)


def estate():
    """The same make in any colour, without what is in it, on it and behind its glass."""
    q = shell(True); c = q.mid; x, y, z = np.abs(c[:, 0]), c[:, 1], c[:, 2]
    into = (x < .845) & (z > .30) & (z < 1.468) & (y > -1.17) & (y < 2.36) & (q.k != PAINT_)
    text = (y > 2.40) & (z < .55) & (z > .43) & np.isin(q.k, (28,))
    q = keep(q, ~into & (z < 1.555) & ~text); n = q.n.mean(1); c = q.mid
    q = keep(q, ~((np.abs(c[:, 0]) < .845) & (c[:, 2] > 1.0) & (c[:, 2] < 1.45) & (q.k == PAINT_) & (n[:, 0] * c[:, 0] < 0) & (np.abs(n[:, 0]) > .5)))
    top = (q.k == PAINT_) & (q.mid[:, 2] > 1.44); q.c[top] = .96  # nor the shade of what was on it
    wood = q.k == WOOD_; q.c[wood] = .82; q.a[wood] = PAINT
    q = keep(q, ~((np.abs(q.mid[:, 1]) < .3) & (np.abs(q.mid[:, 0]) < .8) & (q.mid[:, 2] < .4) & (q.mid[:, 2] > .3)))
    g = put([built('ProbableCause/Wagon', n) for n in ('Glass', 'Window0', 'Window1', 'Window2', 'Window3')]); g.c[:] = rgb('#0d1216'); g.a[:] = 97
    return put([q, g, wheels()])


def other(name, lights=False, own=True): return built('ProbableCause/Cars', name, lights, own)


def taxi(lights=False):
    q = paint(other('Saloon', lights), '#f0a81e'); t = built('Getaway/Cars', 'Taxi', lights); c = t.mid
    mark = (c[:, 2] > 1.40) | (np.abs(c[:, 0]) > .5) & (c[:, 2] > .35) & (t.c.mean((1, 2)) < .2) & (np.abs(c[:, 1]) < 1.0) & (c[:, 2] < .95)
    r = t.pick(mark); r.a[r.p[..., 2] > 1.44] = 150; return put([q, r])


def burnt():
    """Nothing but a black shell, bent by the heat."""
    q = other('Saloon'); glass = q.a > 95; q = keep(q, ~((q.k == GLASS_) & (q.mid[:, 2] > .9))); p = q.p
    b = p + .05 * np.sin(p[..., [1, 2, 0]] * 7) * np.array([1, .6, 1.2]); b[..., 2] -= .05 * (p[..., 2] > .9) * (1 + np.sin(p[..., 1] * 3)); rust = .5 + .5 * np.sin(p[..., 0] * 5 + 3 * np.sin(p[..., 1] * 4)) * np.sin(p[..., 2] * 9)
    c = q.c * 0 + rgb('#141210') + rust[..., None] ** 4 * rgb('#3a1c0c'); r = Fine(b, q.n, c, np.full(b.shape[:2], 10.)); return r


def sport():
    """Low, wide, and not made for a parking lot like this one."""
    q = built('Getaway/Cars', 'Robber', False, True); w = built('Getaway/Cars', 'RobberWheel')
    return put([q] + [w.at(move(x, y, .36) @ rot('z', 0 if x > 0 else 180)) for x in (-.89, .89) for y in (-1.36, 1.40)])


def heli():
    """A police helicopter, looking at us."""
    n = 'Getaway/Heli'; o = [built(n, 'Heli', True), built(n, 'Searchlight', True).at(move(0, -1.5, -1.05))]; r = built(n, 'Rotor'); o += [r.at(move(0, .12, 1.75) @ rot('z', 25)), built(n, 'TailRotor').at(move(.12, 5.5, 1.2) @ rot('x', 20))]; q = put(o); return q.at(move(0, 0, -q.lo[2]) @ size(.82))


def cow():
    n = 'Taken/Cow'; q = put([plain(n, 'Body'), plain(n, 'Head'), plain(n, 'Tail')] + [plain(n, l).at(move(x)) for l in ('LegF', 'LegB') for x in (-.2, .2)]); return q


def dog(): return plain('ProbableCause/Dog', 'Dog', 15)


def goose(k):
    """In the air, with its wings somewhere between up and down."""
    n = 'GoldenParachute/Goose'; a = 48 * math.sin(k * 2 * math.pi) + 8; o = [plain(n, 'Body_Flat'), plain(n, 'Body_Shiny', 70)]
    for s, w in ((1, 'WingL_Flat'), (-1, 'WingR_Flat')): o.append(plain(n, w).at(move(s * .1, 0, .07) @ rot('y', -s * a) @ move(-s * .1, 0, -.07)))
    return put(o).at(move(0, 0, .28) @ size(.52))
