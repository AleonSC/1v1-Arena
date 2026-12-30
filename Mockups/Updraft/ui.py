"""Three looks for Updraft's HUD, each over the same three moments: folding, flying, the scores. Everything sits where the game's own
canvas (1920 x 1080) would have it. Writes one .dc.html per picture into work/project/, which is also a page a browser can show.

    python3 ui.py            then: node shot.js"""
import math, os, random
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, 'work', 'project'); os.makedirs(OUT, exist_ok=True)
RED, BLUE = '#ff5c52', '#479eff'
FONTS = 'https://fonts.googleapis.com/css2?family=Gochi+Hand&family=Outfit:wght@500;600;700&family=Barlow+Condensed:wght@500;600;700&family=Press+Start+2P&family=Jersey+10&display=swap'
# The test glide of the plane that is shown (Notebook, Wings 5, Nose 4, Flaps 3, Tilt 3, Fins 1), as Sim/Trial.cs flies it.
GLIDE = [tuple(map(float, p.split(','))) for p in '0,0 4.7,0.7 10.7,-1.3 14.5,-2.3 20.5,-2.8 25.1,-4.7 30.1,-4.8 35.4,-6.5 39.9,-7.0 49.9,-9.2 60.1,-11.2 80.2,-15.0 100.2,-18.8 120.2,-22.7 150.3,-28.6 180.4,-34.4 210.4,-40.2 240.5,-46.0 270.6,-51.8 312,-60'.split()]
# setting, its value, how many steps it has, the one it is on (Design.cs, FoldHud.Value)
ROWS = [('Paper', 'Notebook', 3, 1), ('Wings', 'Medium', 9, 5), ('Nose', '30%', 9, 4), ('Flaps', '5° up', 9, 3), ('Tilt', '10° up', 9, 3), ('Fins', '8 mm', 5, 1)]
ON = 3
SCORES = [('Distance', 262, 318), ('Air time', 97, 110), ('Landing', 200, 25), ('Tricks', 40, 25)]
TOTAL = [sum(r[i] for r in SCORES) for i in (1, 2)]


def box(x, y, w, h, style='', inner=''): return f'<div style="position:absolute;left:{x:g}px;top:{y:g}px;width:{w:g}px;height:{h:g}px;{style}">{inner}</div>\n'


def text(x, y, t, size, color, font, align='left', w=None, more=''):
    """y: the middle of the line. x: its left end, its middle or its right end."""
    w = w or max(60, len(t) * size); left = x - (0 if align == 'left' else w if align == 'right' else w / 2)
    return f'<div style="position:absolute;left:{left:g}px;top:{y - size * .6:g}px;width:{w:g}px;height:{size * 1.2:g}px;line-height:{size * 1.2:g}px;font-family:{font};font-size:{size:g}px;color:{color};text-align:{align};white-space:nowrap;{more}">{t}</div>\n'


def svg(x, y, w, h, inner, more=''): return f'<svg aria-hidden="true" width="{w:g}" height="{h:g}" viewBox="0 0 {w:g} {h:g}" style="position:absolute;left:{x:g}px;top:{y:g}px;overflow:visible;{more}">{inner}</svg>\n'
def path(d, stroke='none', w=2, fill='none', more=''): return f'<path d="{d}" fill="{fill}" stroke="{stroke}" stroke-width="{w:g}" stroke-linecap="round" stroke-linejoin="round" {more}/>'
def poly(pts, close=True): return 'M' + ' L'.join(f'{x:.1f} {y:.1f}' for x, y in pts) + ('Z' if close else '')


class Plane:
    """The plane from above, nose up, its nose at (0, 0). s: how many pixels its half span is."""
    def __init__(self, s, half=1.0, root=1.72, tip=.36, sweep=1.22): self.s, self.half, self.root, self.tip, self.sweep = s, half, root, tip, sweep
    def at(self, k, j):
        front, back = self.sweep * k, self.sweep * k + self.root + (self.tip - self.root) * k
        return (self.half * k * self.s, (front + (back - front) * j) * self.s)
    def patch(self, side, k0, k1, j0, j1): return [(side * x, y) for x, y in (self.at(k0, j0), self.at(k1, j0), self.at(k1, j1), self.at(k0, j1))]
    def outline(self): a, b, c = self.at(1, 0), self.at(1, 1), self.at(0, 1); return [(0, 0), a, b, c, (-b[0], b[1]), (-a[0], a[1])]


def scoreboard(clock):
    """The match's own, the same in every game (GameManager.DrawScoreboard)."""
    pix, blk = "'Jersey 10'", "'Press Start 2P'"; ring = 'box-shadow:0 0 0 3px #fff,0 0 0 6px #0b0a24;'
    out = box(656, 24, 608, 52, f'background:linear-gradient(#2b3fb8,#141a63);{ring}')
    for x, n, c, s in ((666, 'YOU', '#ff8a80', 1), (1188, 'P2', '#7cc0ff', 2)):
        a = x + 70 if x < 960 else x - 164; out += text(x, 50, n, 37, c, pix, w=60) + text(a + 72, 51, str(s), 32, '#fff', blk, 'right', 60) + text(a + 82, 52, '/ 5', 32, '#b7a6e6', pix)
    out += text(960, 36, 'ROUND', 24, '#b7a6e6', pix, 'center') + text(960, 61, '4', 22, '#ffd84a', blk, 'center')
    if clock: out += box(890, 97, 140, 38, f'background:linear-gradient(#2b3fb8,#141a63);{ring}') + text(960, 117, clock, 22, '#ffd84a', blk, 'center', 160)
    return out


# ---------------------------------------------------------------- 1: a page out of the same notebook as the planes

INK, SOFT, HAND = '#2b3350', '#5a6382', "'Gochi Hand'"
DEEP = {RED: '#cf2f27', BLUE: '#1f63c9'}


def sheet(x, y, w, h, tilt=0, tip=None, side='left', lines=True, fold=True, seed=1, ear=0):
    """Paper with the marks of having been folded, faint blue lines and one end in a player's colour, as on the planes' wings."""
    r = random.Random(seed); e = ear
    edge = f'M0 0 L{w - e} 0 L{w} {e} L{w} {h} L0 {h}Z'; s = f'<defs><clipPath id="c{seed}"><path d="{edge}"/></clipPath></defs><g clip-path="url(#c{seed})"><rect width="{w}" height="{h}" fill="#fbf8f1"/>'
    if lines: s += ''.join(f'<rect x="0" y="{i}" width="{w}" height="2" fill="#5c80db" opacity=".20"/>' for i in range(34, int(h), 34))
    if fold:
        m = w / 2
        for pts, c, a in (([(0, 0), (m, 0), (m, h)], '#3a3f66', .045), ([(m, 0), (w, 0), (m, h)], '#fff', .5), ([(0, h * .55), (m * .5, 0), (0, 0)], '#3a3f66', .06), ([(w, h * .55), (w - m * .5, 0), (w, 0)], '#3a3f66', .07), ([(0, h), (w, h), (w, h * .9), (0, h * .97)], '#3a3f66', .06)): s += f'<path d="{poly(pts)}" fill="{c}" opacity="{a}"/>'
        s += ''.join(f'<path d="{poly(p, False)}" stroke="#3a3f66" stroke-width="1.5" opacity=".16" fill="none"/>' for p in ([(m, 0), (m, h)], [(0, h * .55), (m * .5, 0)], [(w, h * .55), (w - m * .5, 0)]))
    if tip: s += f'<rect x="{0 if side == "left" else w - 22}" width="22" height="{h}" fill="{tip}"/>'
    s += '</g>' + (f'<path d="M{w - e} 0 L{w} {e} L{w - e} {e}Z" fill="#dcd8d0"/>' if e else '')
    return svg(x, y, w, h, s, f'transform:rotate({tilt}deg);filter:drop-shadow(0 3px 2px rgba(30,12,30,.35)) drop-shadow(0 14px 22px rgba(30,12,30,.38));')


def rough(pts, r, amp=1.6, step=14):
    """A line as a hand draws it."""
    out = [pts[0]]
    for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
        n = max(1, int(math.hypot(x1 - x0, y1 - y0) / step)); out += [(x0 + (x1 - x0) * i / n + r.uniform(-amp, amp) * (i < n), y0 + (y1 - y0) * i / n + r.uniform(-amp, amp) * (i < n)) for i in range(1, n + 1)]
    d = f'M{out[0][0]:.1f} {out[0][1]:.1f}'
    for (x0, y0), (x1, y1) in zip(out, out[1:]): d += f' Q{x0:.1f} {y0:.1f} {(x0 + x1) / 2:.1f} {(y0 + y1) / 2:.1f}'
    return d + f' L{out[-1][0]:.1f} {out[-1][1]:.1f}'


def ring(cx, cy, rx, ry, r, turns=1.12): return rough([(cx + (rx + i * .05) * math.cos(-2 + i * .3), cy + (ry + i * .05) * math.sin(-2 + i * .3)) for i in range(int(turns * 21))], r, .5, 99)


def hatch(pts, r, step=7):
    """Shaded in with a pencil: slanted strokes between two sides of a patch (top left, top right, bottom right, bottom left)."""
    (ax, ay), (bx, by), (cx, cy), (dx, dy) = pts; n = max(2, int(max(math.hypot(bx - ax, by - ay), 1) / step)); z = []
    for i in range(n + 1):
        t = i / n; z += [(ax + (bx - ax) * t + r.uniform(-1, 1), ay + (by - ay) * t + r.uniform(-1, 1)), (dx + (cx - dx) * t + r.uniform(-1, 1), dy + (cy - dy) * t + r.uniform(-1, 1))]
    return poly(z, False)


def sketch(p, r, lit=None, ink=INK, c=RED):
    s = ''
    for side in (-1, 1):
        s += path(poly(p.patch(side, .82, 1, 0, 1)), fill=c, more='opacity=".85"') + path(poly(p.patch(side, 0, 1, 0, .17)), fill=c, more='opacity=".28"')
        if lit: a = p.patch(side, .06, .80, .86, 1); s += path(poly(a), fill='#ffd23e', more='opacity=".55"') + path(hatch(a, r, 8), DEEP[c], 2.5)
        a = [p.at(0, .17), p.at(1, .17)]; s += path(rough([(side * x, y) for x, y in a], r, .8), ink, 1.6, more='stroke-dasharray="9 7" opacity=".7"')
        a = [p.at(0, .86), p.at(1, .86)]; s += path(rough([(side * x, y) for x, y in a], r, .8), ink, 1.6, more='stroke-dasharray="9 7" opacity=".7"')
    o = p.outline(); return s + path(rough(o + [o[0]], r, 1.0, 40), ink, 3) + path(rough([o[0], o[3]], r, .8, 40), ink, 2)


def dial(cx, cy, r_, turn, c, ink, back): return svg(cx - r_, cy - r_, 2 * r_, 2 * r_, back + f'<g transform="translate({r_} {r_}) rotate({turn})"><path d="M0 {-r_ * .74:.1f} L{r_ * .46:.1f} {r_ * .56:.1f} L0 {r_ * .30:.1f} L{-r_ * .46:.1f} {r_ * .56:.1f}Z" fill="{c}" stroke="{ink}" stroke-width="2.5" stroke-linejoin="round"/><path d="M0 {-r_ * .74:.1f} L0 {r_ * .30:.1f}" stroke="{ink}" stroke-width="2"/></g>')


def note_fold():
    r = random.Random(4); X, Y = 56, 606; h = HAND; t = ''
    t += sheet(X, Y, 1330, 442, -.6, RED, fold=True, seed=1, ear=40)
    s = ''; p = Plane(142); s += f'<g transform="translate(228 116)">{sketch(p, r, True)}</g>'
    s += path(rough([(330, 416), (366, 402), (374, 366)], r, .5, 99), DEEP[RED], 3) + path('M365 376 L374 364 L384 375', DEEP[RED], 3)
    x0, w = 590, 236
    for i, (n, v, steps, k) in enumerate(ROWS):
        y = 100 + i * 47; on = i == ON
        if on: s += path(rough([(424, y), (976, y - 2)], r, 1.5, 60), '#ffd23e', 40, more='opacity=".55"')
        for j in range(steps):
            cx = x0 + w * (j + .5) / steps
            s += path(rough([(cx, y - 7), (cx + r.uniform(-1, 1), y + 7)], r, .3, 99), INK, 2.6, more='opacity=".55"') if j != k else path(hatch([(cx - 8, y - 9), (cx + 8, y - 9), (cx + 8, y + 9), (cx - 8, y + 9)], r, 3), DEEP[RED], 3.2) + path(ring(cx, y, 15, 14, r), DEEP[RED], 2.6)
        if on: s += path(f'M{x0 - 14} {y - 9} L{x0 - 25} {y} L{x0 - 14} {y + 9}', DEEP[RED], 3.5) + path(f'M{x0 + w + 12} {y - 9} L{x0 + w + 23} {y} L{x0 + w + 12} {y + 9}', DEEP[RED], 3.5)
    # The test glide.
    gx, gy, gw, gh = 1044, 118, 240, 112; q = [(gx + a / 330 * gw, gy + 14 - b / 60 * gh) for a, b in GLIDE]
    s += path(rough(q, r, .5, 30), DEEP[RED], 3.5, more='stroke-dasharray="1 9"') + path(rough([(gx - 6, gy + gh + 20), (gx + gw, gy + gh + 18)], r, .8), INK, 2.5)
    for j, k in enumerate((5.15 / 6.2, 8.5 / 20, .41)):
        y = 338 + j * 0; bx = gx + j * 90; s += path(rough([(bx, y + 40), (bx + 62, y + 40)], r, .3, 99), INK, 9, more='opacity=".14"') + path(rough([(bx, y + 40), (bx + 62 * k, y + 40)], r, .5, 12), INK, 8)
    s += path(rough([(1014, 40), (1012, 418)], r, .8, 40), INK, 2, more='stroke-dasharray="3 11" opacity=".55"')
    s += path('M-20 -8 L22 0 L-20 10 L-12 1Z', INK, 2.5, '#fbf8f1', f'transform="translate({q[-1][0] + 6:.1f} {q[-1][1] - 3:.1f}) rotate(14)"')
    inner = svg(0, 0, 1330, 442, s) + text(60, 44, 'Notebook arrow', 50, DEEP[RED], h)
    for i, (n, v, steps, k) in enumerate(ROWS): y = 100 + i * 47; inner += text(440, y, n, 34, INK, h) + text(862, y, v, 34, DEEP[RED] if i == ON else INK, h)
    inner += text(440, 396, 'Bent up, they lift the nose.', 31, INK, h) + text(1044, 50, 'Test glide', 34, INK, h) + text(1284, 100, '312 m', 46, DEEP[RED], h, 'right') + text(1044, 294, 'Flies well!', 42, '#1d7a3c', h)
    for j, n in enumerate(('glide', 'speed', 'steady')): inner += text(1044 + j * 90, 348, n, 27, INK, h)
    t += box(X, Y, 1330, 442, 'transform:rotate(-.6deg);', inner)
    # Done, on a slip of its own; what the other one is up to on another.
    t += sheet(1404, 960, 226, 80, 1.2, None, seed=2, fold=False, lines=False) + box(1404, 960, 226, 80, 'transform:rotate(1.2deg);', svg(0, 0, 226, 80, path(rough([(22, 20), (118, 20), (118, 62), (22, 62), (22, 20)], r, .7, 30), INK, 3)) + text(70, 42, 'Space', 30, INK, h, 'center') + text(132, 41, 'Done', 40, INK, h))
    t += sheet(1650, 932, 224, 112, -1.5, BLUE, 'right', seed=3, fold=False) + box(1650, 932, 224, 112, 'transform:rotate(-1.5deg);', text(20, 38, 'Player 2', 36, DEEP[BLUE], h) + text(20, 78, 'still folding...', 30, INK, h))
    return t + note_wind()


def note_wind():
    r = random.Random(9); back = path(ring(38, 38, 34, 34, r), INK, 2.5)
    return sheet(765, 162, 390, 92, .7, None, seed=6, fold=False) + box(765, 162, 390, 92, 'transform:rotate(.7deg);', dial(56, 46, 34, 68, '#ffd23e', INK, path(ring(34, 34, 32, 32, r), INK, 2.5)) + text(108, 32, 'Light breeze', 36, INK, HAND) + text(108, 66, '1.4 m/s, from the left', 28, INK, HAND))


def swirl(r, k, c):
    """A gust: a curl of wind. k: how much of it is back."""
    s = ''
    for y, l, q in ((18, 62, 13), (34, 78, 15), (50, 54, 10)):
        pts = [(4, y), (l - 16, y)] + [(l - 16 + q * math.sin(a * .5), y - q + q * math.cos(a * .5)) for a in range(1, 10)]
        s += path(rough(pts, r, .4, 30), INK, 3, more='opacity=".20"'); L = 60 + l * 2
        if k > 0: s += path(rough(pts, r, .4, 30), c, 5, more=f'pathLength="100" stroke-dasharray="{100 * k:.0f} 200"')
    return s


def note_fly():
    r = random.Random(7); t = ''; h = HAND
    for p, (x, tip, n, what, tilt) in enumerate(((40, RED, '298', 'in the air', -1.4), (1640, BLUE, '181', 'in the air', 1.3))):
        t += sheet(x, 30, 240, 104, tilt, tip, ('left', 'right')[p], seed=20 + p, fold=False) + box(x, 30, 240, 104, f'transform:rotate({tilt}deg);', text(42 if p == 0 else 198, 44, n, 62, DEEP[tip], h, ('left', 'right')[p]) + text(42 if p == 0 else 198, 84, what, 26, INK, h, ('left', 'right')[p]))
    t += sheet(48, 868, 372, 168, -2, RED, seed=23, ear=30) + box(48, 868, 372, 168, 'transform:rotate(-2deg);', text(48, 66, '187 m', 100, INK, h) + text(50, 132, '14.2 s', 34, INK, h) + text(172, 132, '57 m up', 34, INK, h))
    s = ''.join(f'<g transform="translate({28 + i * 98} 18)">{swirl(r, k, DEEP[RED])}</g>' for i, k in enumerate((1, 1, .45)))
    t += sheet(794, 940, 332, 100, .8, None, seed=24, fold=False, lines=False) + svg(794, 940, 332, 100, s, 'transform:rotate(.8deg);')
    t += sheet(1684, 868, 188, 172, 2, None, seed=25, fold=False) + box(1684, 868, 188, 172, 'transform:rotate(2deg);', dial(94, 66, 50, 24, '#ffd23e', INK, path(ring(50, 50, 47, 47, r), INK, 3)) + text(94, 142, '1.9 m/s', 36, INK, h, 'center'))
    t += flags('note') + pop('note')
    return t


MARKS = ((905, 470, 150), (1212, 395, 200), (1452, 345, 250)); WARM = (500, 392)


def flags(look):
    t = ''
    for x, y, n in MARKS:
        k = {150: 1, 200: .86, 250: .74}[n]
        if look == 'note':
            s = path('M2 0 L2 96', INK, 4) + path('M2 2 L96 8 L84 28 L96 50 L2 46Z', INK, 3, '#fbf8f1'); t += box(x, y - 96 * k, 100, 100, f'transform:scale({k});transform-origin:0 100%;', svg(0, 0, 100, 100, s) + text(44, 26, str(n), 34, DEEP[RED], HAND, 'center'))
        elif look == 'pass':
            t += box(x - 40 * k, y - 78 * k, 80, 78, f'transform:scale({k});transform-origin:0 0;', svg(0, 0, 80, 78, path('M4 0 H76 Q80 0 80 4 V44 Q80 48 76 48 H50 L40 62 L30 48 H4 Q0 48 0 44 V4 Q0 0 4 0Z', fill='#ffc62e')) + text(40, 25, str(n), 36, '#15171c', BAR, 'center', more='font-weight:700;'))
        else:
            t += box(x - 40, y - 70 * k, 80, 70, f'transform:scale({k});transform-origin:50% 100%;', svg(0, 0, 80, 70, path('M40 46 L40 70', '#ffe9c9', 3) + '<circle cx="40" cy="70" r="5" fill="#ffe9c9"/>') + text(40, 24, str(n), 38, '#fff4e2', OUT_, 'center', more='font-weight:700;text-shadow:0 2px 10px rgba(50,15,40,.8);'))
    x, y = WARM; c = {'note': '#fbf8f1', 'pass': '#ffc62e', 'gold': '#ffe9c9'}[look]; r = random.Random(3)
    s = ''.join(path(rough([(0, 22 + i * 24), (20, 4 + i * 24), (40, 22 + i * 24)], r, 1 if look == 'note' else 0, 99), c, 6, more=f'opacity="{1 - i * .28:.2f}"') for i in range(3))
    return t + svg(x, y - 90, 40, 80, s, 'filter:drop-shadow(0 2px 5px rgba(50,15,40,.6));')


def pop(look):
    r = random.Random(2)
    if look == 'note':
        s = path(rough([(0, 84), (40, 83)] + [(62 + 34 * math.sin(a * .42), 49 + 34 * math.cos(a * .42)) for a in range(0, 16)] + [(124, 84)], r, .8, 40), DEEP[RED], 5)
        return sheet(714, 226, 492, 122, -1.6, None, seed=40, ear=26) + box(714, 226, 492, 122, 'transform:rotate(-1.6deg);', svg(26, 14, 130, 100, s) + text(172, 62, 'Loop!', 72, INK, HAND) + text(462, 64, '+40', 60, DEEP[RED], HAND, 'right'))
    if look == 'pass': return flaps(806, 236, 'LOOP', 62) + flaps(996, 236, '+40', 62, '#ffc62e')
    return text(960, 262, 'LOOP', 84, '#fff4e2', OUT_, 'center', 600, 'font-weight:700;letter-spacing:14px;text-shadow:0 3px 18px rgba(60,15,40,.75);') + text(960, 334, '+40', 56, '#fff4e2', OUT_, 'center', more='font-weight:700;text-shadow:0 2px 6px rgba(60,15,40,.7),0 3px 18px rgba(60,15,40,.9);')


def note_tally():
    r = random.Random(12); h = HAND; X, Y, W, H = 330, 618, 1260, 432; s = ''; t = sheet(X, Y, W, H, .4, None, seed=31); mid = W / 2; inner = ''
    s += f'<rect width="22" height="{H}" fill="{RED}"/><rect x="{W - 22}" width="22" height="{H}" fill="{BLUE}"/>'
    for i, (n, a, b) in enumerate(SCORES):
        y = 102 + i * 50; inner += text(mid, y, n, 36, INK, h, 'center')
        for side, v, o, c in ((-1, a, b, RED), (1, b, a, BLUE)):
            L = 300 * v / 318; x0 = mid + side * 92; x1 = x0 + side * L; pts = [(min(x0, x1), y - 14), (max(x0, x1), y - 14), (max(x0, x1), y + 14), (min(x0, x1), y + 14)]
            s += path(hatch(pts, r, 8), DEEP[c], 3.4, more=f'opacity="{1 if v > o else .5}"'); inner += text(mid + side * 520, y, str(v), 44, DEEP[c] if v > o else INK, h, 'center')
    s += path(rough([(60, 300), (W - 60, 297)], r, 1), INK, 3) + path(ring(110 + 76, 366, 104, 50, r, 1.2), DEEP[RED], 5)
    s += path(poly([(332 + (26 if i % 2 == 0 else 11) * math.sin(i * math.pi / 5), 366 - (26 if i % 2 == 0 else 11) * math.cos(i * math.pi / 5)) for i in range(10)]), INK, 3, '#ffd23e')
    inner += text(186, 366, str(TOTAL[0]), 92, DEEP[RED], h, 'center') + text(374, 366, 'Winner!', 60, DEEP[RED], h) + text(W - 186, 366, str(TOTAL[1]), 74, INK, h, 'center')
    inner += text(60, 42, 'Player 1', 44, DEEP[RED], h) + text(W - 60, 42, 'Player 2', 44, DEEP[BLUE], h, 'right') + text(290, 44, 'Notebook arrow', 30, INK, h) + text(W - 290, 44, 'Card glider', 30, INK, h, 'right')
    return t + box(X, Y, W, H, 'transform:rotate(.4deg);', svg(0, 0, W, H, s) + inner)


# ---------------------------------------------------------------- 2: a boarding pass, and an airport's flap board

BAR, CARD, NAVY, GREY = "'Barlow Condensed'", '#f3f6f8', '#16233f', '#51607c'


def flaps(x, y, word, size, c='#fbf7ec', gap=4):
    """Letters on flaps, as on the board of a station."""
    w = size * .66; t = ''
    for i, ch in enumerate(word):
        if ch == ' ': continue
        t += box(x + i * (w + gap), y, w, size * 1.18, f'background:linear-gradient(#2c3038 0 49%,#0c0d10 49% 51.5%,#1d2026 51.5%);border-radius:{size * .09:.0f}px;box-shadow:0 2px 0 #0a0b0d;', f'<div style="position:absolute;inset:0;line-height:{size * 1.18:g}px;text-align:center;font-family:{BAR};font-weight:600;font-size:{size:g}px;color:{c}">{ch}</div><div style="position:absolute;left:0;right:0;top:49.5%;height:2px;background:rgba(8,9,12,.75)"></div>')
    return t


def ticket(x, y, w, h, c, tear, seed, head=58):
    """A pass with a stub, held together by holes, with a notch at each end of them."""
    n = 13; d = f'M14 0 H{tear - n} A{n} {n} 0 0 0 {tear + n} 0 H{w - 14} Q{w} 0 {w} 14 V{h - 14} Q{w} {h} {w - 14} {h} H{tear + n} A{n} {n} 0 0 0 {tear - n} {h} H14 Q0 {h} 0 {h - 14} V14 Q0 0 14 0Z'
    s = f'<defs><clipPath id="t{seed}"><path d="{d}"/></clipPath></defs><g clip-path="url(#t{seed})"><rect width="{w}" height="{h}" fill="{CARD}"/><rect width="{w}" height="{head}" fill="{c}"/></g>' + path(f'M{tear} {n + 12} V{h - n - 6}', '#9aa7ba', 4, more='stroke-dasharray="0.1 13"')
    return svg(x, y, w, h, s, 'filter:drop-shadow(0 12px 24px rgba(25,10,35,.45));')


def neat(p, c, lit=None, line=NAVY, body='#fff', w=2.5):
    s = ''
    for side in (-1, 1):
        s += path(poly(p.patch(side, 0, 1, 0, 1)), fill=body) + path(poly(p.patch(side, .82, 1, 0, 1)), fill=c) + path(poly(p.patch(side, 0, 1, 0, .17)), fill=c, more='opacity=".35"')
        s += path(poly(p.patch(side, 0, .82, .86, 1)), line, w * .7, lit or 'none')
    o = p.outline(); return s + path(poly(o), line, w) + path(poly([o[0], o[3]], False), line, w * .8)


def pass_fold():
    X, Y, W, H, tear = 56, 606, 1330, 440, 990; c, on = '#d8322c', '#d8322c'; b = 'font-weight:700;'; m = 'font-weight:600;'
    t = ticket(X, Y, W, H, c, tear, 1); s = f'<g transform="translate(186 96)">{neat(Plane(136), "#e2463c", "#ffc62e")}</g>'; x0, w = 566, 240; inner = ''
    inner += text(34, 30, 'NOTEBOOK ARROW', 38, '#fff', BAR, more=b + 'letter-spacing:1.5px;') + text(tear + 32, 30, 'TEST GLIDE', 30, '#fff', BAR, more=b + 'letter-spacing:1.5px;')
    for i, (n, v, steps, k) in enumerate(ROWS):
        y = 96 + i * 50; hot = i == ON
        if hot: s += f'<rect x="376" y="{y - 24}" width="590" height="48" rx="8" fill="{NAVY}"/>' + path(f'M{x0 - 12} {y - 8} L{x0 - 21} {y} L{x0 - 12} {y + 8}', '#ffc62e', 4) + path(f'M{x0 + w + 12} {y - 8} L{x0 + w + 21} {y} L{x0 + w + 12} {y + 8}', '#ffc62e', 4)
        for j in range(steps):
            cw = w / steps; s += f'<rect x="{x0 + j * cw + 2:.1f}" y="{y - (13 if j == k else 5)}" width="{cw - 4:.1f}" height="{26 if j == k else 10}" rx="3" fill="{("#ffc62e" if hot else c) if j == k else ("#5b6a89" if hot else "#c3ccd8")}"/>'
        inner += text(394, y, n.upper(), 30, '#fff' if hot else GREY, BAR, more=m + 'letter-spacing:1px;') + text(848, y, v, 34, '#fff' if hot else NAVY, BAR, more=b)
    inner += text(394, 402, 'Bent up, they lift the nose.', 28, NAVY, BAR, more='font-weight:500;')
    gx, gw, gy, gh = tear + 34, 270, 124, 84; q = [(gx + a / 330 * gw, gy + 6 - y_ / 60 * gh) for a, y_ in GLIDE]
    s += path(poly(q, False), c, 5) + path(f'M{gx} {gy + gh + 18} H{gx + gw}', '#9aa7ba', 3) + f'<circle cx="{q[-1][0]:.1f}" cy="{q[-1][1]:.1f}" r="8" fill="{NAVY}"/>'
    inner += flaps(gx + 146, 76, '312M', 42) + text(gx, 260, 'Flies well', 40, '#17703a', BAR, more=b)
    for j, (n, k, v) in enumerate((('Glide', 5.15 / 6.2, '5.2 : 1'), ('Speed', 8.5 / 20, '9 m/s'), ('Steady', .41, '41%'))):
        y = 308 + j * 42; s += f'<rect x="{gx + 84}" y="{y - 6}" width="110" height="12" rx="6" fill="#d3dae3"/><rect x="{gx + 84}" y="{y - 6}" width="{110 * k:.0f}" height="12" rx="6" fill="{NAVY}"/>'; inner += text(gx, y, n, 28, GREY, BAR, more=m) + text(gx + gw, y, v, 28, NAVY, BAR, 'right', more=b)
    t += box(X, Y, W, H, '', svg(0, 0, W, H, s) + inner)
    t += box(1412, 982, 214, 64, f'background:{NAVY};border-radius:12px;box-shadow:0 8px 18px rgba(25,10,35,.4);', box(12, 12, 92, 40, 'background:#fff;border-radius:7px;', text(46, 20, 'SPACE', 26, NAVY, BAR, 'center', more=b)) + text(120, 32, 'DONE', 34, '#fff', BAR, more=b + 'letter-spacing:1px;'))
    t += svg(1652, 930, 212, 116, f'<rect width="212" height="116" rx="12" fill="{CARD}"/><path d="M12 0 H200 Q212 0 212 12 V46 H0 V12 Q0 0 12 0Z" fill="#1d6be0"/>', 'filter:drop-shadow(0 8px 16px rgba(25,10,35,.4));') + text(1672, 954, 'PLAYER 2', 30, '#fff', BAR, more=b + 'letter-spacing:1px;') + text(1672, 1010, 'Still folding', 32, NAVY, BAR, more=m)
    return t + pass_wind()


def gauge(cx, cy, r_, turn): return dial(cx, cy, r_, turn, '#ffc62e', '#15171c', f'<circle cx="{r_}" cy="{r_}" r="{r_ - 2}" fill="#1d2026" stroke="#f3f6f8" stroke-width="4"/>' + ''.join(f'<path d="M{r_ + (r_ - 7) * math.sin(a):.1f} {r_ - (r_ - 7) * math.cos(a):.1f} L{r_ + (r_ - 14) * math.sin(a):.1f} {r_ - (r_ - 14) * math.cos(a):.1f}" stroke="#aeb8c6" stroke-width="3"/>' for a in (i * math.pi / 4 for i in range(8))))
def pass_wind(): return box(770, 160, 380, 88, 'background:#15171c;border-radius:12px;box-shadow:0 8px 20px rgba(25,10,35,.4);') + gauge(818, 204, 36, 68) + text(868, 188, 'LIGHT BREEZE', 32, '#ffc62e', BAR, more='font-weight:700;letter-spacing:1px;') + text(868, 222, '1.4 m/s, from the left', 27, '#f3f6f8', BAR, more='font-weight:500;')


def pass_fly():
    t = ''; dark = 'background:#15171c;border-radius:12px;box-shadow:0 8px 20px rgba(25,10,35,.45);'
    for p, (x, c, n) in enumerate(((40, '#d8322c', '298'), (1688, '#1d6be0', '181'))):
        t += box(x, 30, 192, 88, dark) + box(x if p == 0 else x + 180, 30, 12, 88, f'background:{c};border-radius:{"12px 0 0 12px" if p == 0 else "0 12px 12px 0"};') + flaps(x + (42 if p == 0 else 30), 41, n, 56)
    t += box(48, 890, 254, 150, dark) + flaps(66, 906, '187', 76) + text(236, 958, 'm', 50, '#fbf7ec', BAR, more='font-weight:600;') + text(68, 1020, '14.2 s', 30, '#ffc62e', BAR, more='font-weight:600;') + text(168, 1020, '57 m up', 30, '#fbf7ec', BAR, more='font-weight:600;')
    # The gusts: three windsocks, limp until they are back.
    s = ''
    for i, k in enumerate((1, 1, .45)):
        c = ('#d8322c', '#fbf7ec'); a = 0 if k >= 1 else 66; o = 1 if k >= 1 else .75; s += f'<g transform="translate({34 + i * 104} 22)">' + path('M0 -4 V62', '#aeb8c6', 5) + f'<g transform="translate(0 {0 if k >= 1 else -4}) rotate({a} 2 6) scale({1 if k >= 1 else .72})" opacity="{o}">'
        for j in range(5): h0, h1 = 15 - j * 1.7, 15 - (j + 1) * 1.7; s += path(poly([(3 + j * 15, 13 - h0), (3 + (j + 1) * 15, 13 - h1), (3 + (j + 1) * 15, 13 + h1), (3 + j * 15, 13 + h0)]), fill=c[j % 2])
        s += '</g>' + (f'<rect x="34" y="54" width="48" height="7" rx="3.5" fill="#3b414c"/><rect x="34" y="54" width="{48 * k:.0f}" height="7" rx="3.5" fill="#ffc62e"/>' if k < 1 else '') + '</g>'
    t += box(792, 942, 336, 98, dark, svg(0, 0, 336, 98, s))
    t += box(1690, 872, 182, 168, dark) + gauge(1781, 940, 54, 24) + text(1781, 1018, '1.9 m/s', 32, '#fbf7ec', BAR, 'center', more='font-weight:600;')
    return t + flags('pass') + pop('pass')


def pass_tally():
    X, Y, W, H = 350, 600, 1220, 450; t = box(X, Y, W, H, 'background:#0f1013;border-radius:16px;box-shadow:0 0 0 5px #343943,0 18px 36px rgba(25,10,35,.55);'); b = 'font-weight:700;letter-spacing:2px;'
    t += box(X, Y, W, 58, 'background:#1b1e24;border-radius:16px 16px 0 0;') + box(X + 24, Y + 17, 26, 26, 'background:#e2463c;border-radius:5px;') + box(X + W - 50, Y + 17, 26, 26, 'background:#2f7ff0;border-radius:5px;')
    t += text(X + 64, Y + 31, 'PLAYER 1', 32, '#fbf7ec', BAR, more=b) + text(X + W - 64, Y + 31, 'PLAYER 2', 32, '#fbf7ec', BAR, 'right', more=b) + text(X + W / 2, Y + 31, 'ARRIVALS', 32, '#ffc62e', BAR, 'center', more='font-weight:700;letter-spacing:6px;')
    for i, (n, a, b_) in enumerate(SCORES):
        y = Y + 76 + i * 61; w = 44 * .66 + 4; word = n.upper(); t += flaps(X + W / 2 - len(word) * w / 2 + 2, y, word, 44)
        for v, o, right in ((a, b_, False), (b_, a, True)):
            z = str(v).rjust(3); x = X + W - 30 - 3 * w + 4 if right else X + 30; t += flaps(x, y, z, 44, '#ffc62e' if v > o else '#fbf7ec')
            L = 262 * v / 318; bx = X + 144 if not right else X + W - 144 - L; t += box(bx, y + 21, L, 10, f'background:{"#2f7ff0" if right else "#e2463c"};border-radius:5px;opacity:{1 if v > o else .55};')
    y = Y + 334; t += box(X + 24, y - 6, W - 48, 3, 'background:#343943;') + flaps(X + 30, y + 14, str(TOTAL[0]), 66, '#ffc62e') + flaps(X + 206, y + 14, 'WINNER', 66, '#ffc62e') + flaps(X + W - 30 - 3 * (66 * .66 + 4) + 4, y + 14, str(TOTAL[1]), 66)
    return t


# ---------------------------------------------------------------- 3: no panels at all, only the evening light

OUT_, WARMW = "'Outfit'", '#fff4e2'
SH = 'text-shadow:0 2px 12px rgba(45,12,40,.75);'
B6, B7 = 'font-weight:600;' + SH, 'font-weight:700;' + SH


def dusk(h, a=.86): return box(0, 1080 - h, 1920, h, f'background:linear-gradient(rgba(52,20,52,0),rgba(44,16,46,{a * .72:.2f}) 45%,rgba(34,12,38,{a}));')


def gold_fold():
    t = dusk(620, .94); cx, top = 640, 640; p = Plane(214); s = ''
    s += f'<g transform="translate({cx} {top})">' + neat(p, RED, '#ffd06a', '#5a2440', '#fff4e6', 2.5) + '</g>'
    # Each setting beside the part it changes, and a thin line to it.
    on = lambda k, j, side: (cx + side * p.at(k, j)[0], top + p.at(k, j)[1])
    spots = [('Nose', 2, -1, 690, (cx - 4, top + 16)), ('Wings', 1, -1, 814, on(.62, .4, -1)), ('Paper', 0, -1, 938, on(.36, .74, -1)), ('Tilt', 4, 1, 690, on(.40, .12, 1)), ('Fins', 5, 1, 814, on(.94, .4, 1)), ('Flaps', 3, 1, 938, on(.42, .94, 1))]
    for n, i, side, y, (ax, ay) in spots:
        _, v, steps, k = ROWS[i]; hot = i == ON; x = cx + side * 292; col = '#ffd06a' if hot else 'rgba(255,244,226,.62)'
        s += path(f'M{x} {y} L{x - side * 26} {y} L{ax:.0f} {ay:.0f}', 'rgba(60,20,50,.55)', 5) + path(f'M{x} {y} L{x - side * 26} {y} L{ax:.0f} {ay:.0f}', col, 3 if hot else 2) + f'<circle cx="{ax:.0f}" cy="{ay:.0f}" r="{7 if hot else 5}" fill="{"#ffd06a" if hot else WARMW}" stroke="#5a2440" stroke-width="3"/>'
        al = 'right' if side < 0 else 'left'; e = x + side * 14
        t += text(e, y - 17, n, 28, '#ffd06a' if hot else '#f4d9c6', OUT_, al, more=B6) + text(e + side * 0, y + 19, v, 42, WARMW, OUT_, al, more=B7)
        w = 180; x0 = e if side > 0 else e - w
        for j in range(steps):
            cw = w / steps; s += f'<rect x="{x0 + j * cw + 2:.1f}" y="{y + 48 - (3 if j == k else 0)}" width="{cw - 4:.1f}" height="{12 if j == k else 6}" rx="3" fill="{("#ffd06a" if hot else WARMW) if j == k else "rgba(255,244,226,.30)"}"/>'
        if hot: s += path(f'M{x0 - 12} {y + 42} L{x0 - 22} {y + 51} L{x0 - 12} {y + 60}', '#ffd06a', 4) + path(f'M{x0 + w + 14} {y + 42} L{x0 + w + 24} {y + 51} L{x0 + w + 14} {y + 60}', '#ffd06a', 4)
    t += text(966 + 60 - 80 + 12, 1036, 'Bent up, they lift the nose.', 26, WARMW, OUT_, more='font-weight:500;' + SH)
    gx, gy, gw, gh = 1290, 726, 360, 130; q = [(gx + a / 330 * gw, gy - y_ / 60 * gh) for a, y_ in GLIDE]
    s += path(poly(q, False), RED, 5) + path(f'M{gx} {gy + gh + 12} H{gx + gw}', 'rgba(255,244,226,.45)', 2) + f'<circle cx="{q[-1][0]:.1f}" cy="{q[-1][1]:.1f}" r="9" fill="{WARMW}"/>'
    t = t.replace('</div>\n', '</div>\n', 1) + svg(0, 0, 1920, 1080, s) + text(gx, 694, 'Test glide', 28, '#f4d9c6', OUT_, more=B6) + text(gx + gw, 706, '312 m', 56, WARMW, OUT_, 'right', more=B7) + text(gx, 908, 'Flies well', 40, '#a8f0a6', OUT_, more=B7)
    for j, (n, v) in enumerate((('Glide', '5.2 : 1'), ('Speed', '9 m/s'), ('Steady', '41%'))): t += text(gx + j * 128, 956, n, 24, '#f4d9c6', OUT_, more=B6) + text(gx + j * 128, 988, v, 30, WARMW, OUT_, more=B6)
    t += box(1690, 976, 190, 58, f'border-radius:29px;background:{WARMW};', text(95, 29, 'Space: done', 27, '#5a2440', OUT_, 'center', 190, 'font-weight:700;'))
    t += text(1880, 700, 'Player 2', 32, '#a9d1ff', OUT_, 'right', more=B7) + text(1880, 738, 'still folding', 28, WARMW, OUT_, 'right', more=B6)
    return t + gold_wind(960, 196)


def gold_wind(x, y):
    s = f'<g transform="translate(40 40) rotate(68)">' + path('M0 -32 L22 26 L0 14 L-22 26Z', fill=WARMW) + '</g>'
    return svg(x - 196, y - 40, 80, 80, s, 'filter:drop-shadow(0 2px 8px rgba(45,12,40,.7));') + text(x - 100, y - 16, 'Light breeze', 36, WARMW, OUT_, more=B7) + text(x - 100, y + 22, '1.4 m/s from the left', 27, WARMW, OUT_, more=B6)


def gold_fly():
    t = dusk(330, .82); s = ''; x0, x1, y = 120, 1800, 1000; far = 400; at = lambda m: x0 + (x1 - x0) * m / far
    for p, (x, c, n, al) in enumerate(((44, RED, '298', 'left'), (1876, BLUE, '181', 'right'))): t += text(x, 72, n, 80, WARMW, OUT_, al, more=B7) + box(x if p == 0 else x - 132, 120, 132, 8, f'background:{c};border-radius:4px;')
    # How far both are, on the way there is: the marked roofs stand on it too.
    s += path(f'M{x0} {y} H{x1}', 'rgba(255,244,226,.35)', 4) + path(f'M{x0} {y} H{at(187):.0f}', RED, 8)
    for m, n in ((221, 150), (276, 200), (338, 250)): s += path(f'M{at(m):.0f} {y - 12} V{y + 12}', '#ffd06a', 5); t += text(at(m), y + 36, f'+{n}', 28, '#ffd06a', OUT_, 'center', more=B7)
    for m, c, w in ((110, BLUE, 1), (187, RED, 1.35)): s += f'<g transform="translate({at(m):.0f} {y}) rotate(90) scale({w})">' + path('M0 -24 L17 18 L0 9 L-17 18Z', '#fff4e2', 2.5, c) + '</g>'
    t += text(at(187) - 2, y - 66, '187 m', 66, WARMW, OUT_, 'center', more=B7) + text(at(187) + 130, y - 58, '14.2 s', 30, WARMW, OUT_, more=B6) + text(at(110), y - 42, '110 m', 28, '#a9d1ff', OUT_, 'center', more=B6)
    # The gusts, right under the plane that they move.
    for i, k in enumerate((1, 1, .45)):
        gx = 960 + (i - 1) * 86 - 30; d = 'M0 18 H46 a13 13 0 1 0 -13 -13'; s += f'<g transform="translate({gx} 812)">' + path(d, 'rgba(44,16,46,.45)', 17) + path(d, 'rgba(255,244,226,.35)', 11) + path(d, WARMW if k >= 1 else '#ffd06a', 11, more=f'pathLength="100" stroke-dasharray="{100 * k:.0f} 200"') + '</g>'
    s += f'<g transform="translate(1800 836) rotate(24)">' + path('M0 -40 L27 32 L0 17 L-27 32Z', fill=WARMW, more='style="filter:drop-shadow(0 2px 8px rgba(45,12,40,.7))"') + '</g>'
    return t + svg(0, 0, 1920, 1080, s) + text(1800, 902, '1.9 m/s', 32, WARMW, OUT_, 'center', more=B6) + flags('gold') + pop('gold')


def gold_tally():
    t = dusk(660, .95); mid = 960; s = ''
    for i, (n, a, b) in enumerate(SCORES):
        y = 700 + i * 58; t += text(mid, y, n, 32, WARMW, OUT_, 'center', more=B6)
        for side, v, o, c in ((-1, a, b, RED), (1, b, a, BLUE)):
            L = 380 * v / 318; xa = mid + side * 104; s += path(f'M{xa} {y} H{xa + side * (L - 8):.0f}', c, 14, more=f'opacity="{1 if v > o else .5}"'); t += text(xa + side * (L + 26), y, str(v), 38, WARMW, OUT_, 'right' if side < 0 else 'left', more=B7 if v > o else B6 + 'opacity:.85;')
    t += svg(0, 0, 1920, 1080, s) + text(mid - 104, 986, str(TOTAL[0]), 128, '#ffd06a', OUT_, 'right', more=B7) + text(mid + 104, 996, str(TOTAL[1]), 84, WARMW, OUT_, 'left', more=B7)
    return t + text(mid, 986, 'to', 32, WARMW, OUT_, 'center', more=B6) + text(mid - 380, 966, 'Player 1', 40, '#ffb3ac', OUT_, 'right', more=B7) + text(mid - 380, 1012, 'wins the round', 32, WARMW, OUT_, 'right', more=B6) + text(mid + 290, 966, 'Player 2', 32, '#a9d1ff', OUT_, more=B7)


# ---------------------------------------------------------------- the pages

LOOKS = [('Notebook', (note_fold, note_fly, note_tally)), ('BoardingPass', (pass_fold, pass_fly, pass_tally)), ('GoldenHour', (gold_fold, gold_fly, gold_tally))]
MOMENTS = [('Fold', 'fold', '0:34'), ('Fly', 'fly', '0:52'), ('Scores', 'tally', None)]
PICTURE = {k: os.environ.get('URL_' + k.upper(), f'../{k}.jpg') for k in ('fold', 'fly', 'tally')}


def page(title, back, clock, inner):
    return f'''<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<title>{title}</title>
<script src="./support.js"></script>
</head>
<body>
<x-dc>
<helmet>
<link rel="stylesheet" href="{FONTS}">
<style>
body{{margin:0}}
</style>
</helmet>
<div style="position:relative;width:1920px;height:1080px;overflow:hidden;background:#3a2036">
<img src="{back}" alt="The town in the evening, as Updraft shows it" style="position:absolute;left:0;top:0;width:1920px;height:1080px;object-fit:cover">
{inner}</div>
</x-dc>
<script type="text/x-dc" data-dc-script data-props='{{"$preview":{{"width":1920,"height":1080}}}}'>
class Component extends DCLogic {{
renderVals() {{ return {{}}; }}
}}
</script>
</body>
</html>
'''


if __name__ == '__main__':
    for i, (look, draws) in enumerate(LOOKS):
        for (moment, back, clock), draw in zip(MOMENTS, draws):
            name = 'Main' if (look, moment) == ('Notebook', 'Fold') else look + moment
            open(os.path.join(OUT, name + '.dc.html'), 'w').write(page(f'{look}: {moment}', PICTURE[back], clock, scoreboard(clock) + draw()))
