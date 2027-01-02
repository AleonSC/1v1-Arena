"""Everything painted: the sides of the machine, its table, the sign, the coin's two faces and the pictures of what you can do.

    python3 pictures.py [panels table sign coin icons]       writes into Assets/Resources/Pushover/
"""
import os, sys
import numpy as np
import skia
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.join(HERE, '..', '..')
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Pushover')
INK = '#1b0a2e'


def colour(h, a=1.0):
    h = h.lstrip('#')
    return skia.Color(int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), int(a * 255))


def smooth(pts, closed=True):
    """A soft line through these spots."""
    p = skia.Path(); n = len(pts)
    get = (lambda i: pts[i % n]) if closed else (lambda i: pts[min(max(i, 0), n - 1)])
    p.moveTo(*pts[0])
    for i in range(n if closed else n - 1):
        a, b, c, d = get(i - 1), get(i), get(i + 1), get(i + 2)
        p.cubicTo(b[0] + (c[0] - a[0]) / 6, b[1] + (c[1] - a[1]) / 6, c[0] - (d[0] - b[0]) / 6, c[1] - (d[1] - b[1]) / 6, c[0], c[1])
    if closed:
        p.close()
    return p


def egg(x, y, rx, ry, turn=0):
    p = skia.Path(); p.addOval(skia.Rect.MakeLTRB(-rx, -ry, rx, ry))
    m = skia.Matrix(); m.setTranslate(x, y); m.preRotate(turn)
    p.transform(m)
    return p


class Brush:
    def __init__(self, w, h, back=None):
        self.w, self.h = w, h
        self.s = skia.Surface(w, h)
        self.c = self.s.getCanvas()
        self.c.clear(colour(back) if back else 0)

    def fill(self, path, col, a=1.0, blur=0, shader=None, mode=None):
        p = skia.Paint(AntiAlias=True, Color=colour(col, a) if col else skia.ColorWHITE)
        if blur: p.setMaskFilter(skia.MaskFilter.MakeBlur(skia.kNormal_BlurStyle, blur))
        if shader: p.setShader(shader)
        if mode: p.setBlendMode(mode)
        self.c.drawPath(path, p)

    def line(self, path, col=INK, width=6, a=1.0, blur=0):
        p = skia.Paint(AntiAlias=True, Color=colour(col, a), Style=skia.Paint.kStroke_Style, StrokeWidth=width, StrokeCap=skia.Paint.kRound_Cap, StrokeJoin=skia.Paint.kRound_Join)
        if blur: p.setMaskFilter(skia.MaskFilter.MakeBlur(skia.kNormal_BlurStyle, blur))
        self.c.drawPath(path, p)

    def part(self, path, col, dark=None, light=None, width=7, ink=INK):
        """Something solid: its colour, a shade along the lower right, a shine at the upper left, and a line round it."""
        self.fill(path, col)
        b = path.computeTightBounds()
        self.c.save(); self.c.clipPath(path, doAntiAlias=True)
        size = max(b.width(), b.height())
        if dark:
            off = skia.Path(path); off.offset(-size * 0.09, -size * 0.10)
            o = skia.Op(path, off, skia.kDifference_PathOp)
            if o: self.fill(o, dark)
        if light:
            off = skia.Path(path); off.offset(size * 0.05, size * 0.06)
            o = skia.Op(path, off, skia.kDifference_PathOp)
            if o: self.fill(o, light, 0.8)
        self.c.restore()
        if width: self.line(path, ink, width)

    def text(self, s, x, y, size, col, font=None, width=0, ink=None, shader=None, spread=1.0):
        f = skia.Font(font, size); f.setScaleX(spread)
        w = f.measureText(s)
        p = skia.Path()
        for g, q in zip(f.textToGlyphs(s), f.getPos(f.textToGlyphs(s))):
            o = f.getPath(g)
            if o: o = skia.Path(o); o.offset(x - w / 2 + q.x(), y); p.addPath(o)
        if width: self.line(p, ink or INK, width)
        self.fill(p, col, shader=shader)
        return p

    def array(self):
        return np.array(self.s.makeImageSnapshot().toarray(colorType=skia.kRGBA_8888_ColorType))

    def save(self, name, quality=None):
        self.s.makeImageSnapshot().save(os.path.join(OUT, name), skia.kPNG)


def down(x0, y0, x1, y1, *cols):
    return skia.GradientShader.MakeLinear([skia.Point(x0, y0), skia.Point(x1, y1)], [colour(c) for c in cols])


def round_(x, y, r, *cols):
    return skia.GradientShader.MakeRadial(skia.Point(x, y), r, [colour(c) for c in cols])


def face(name='Bold'):
    """The game's own letters."""
    for path in (os.path.join(ROOT, 'Assets', 'Resources', 'Fonts', n) for n in os.listdir(os.path.join(ROOT, 'Assets', 'Resources', 'Fonts')) if n.endswith('.ttf')) if os.path.isdir(os.path.join(ROOT, 'Assets', 'Resources', 'Fonts')) else ():
        if name in path:
            return skia.Typeface.MakeFromFile(path)
    return None


# ---------------------------------------------------------------- the three on the sides

def eyes(b, x, y, gap, r, look=(0.25, 0.1), lid=None):
    for s in (-1, 1):
        e = egg(x + s * gap, y, r * 0.86, r)
        b.fill(e, '#ffffff'); b.line(e, INK, r * 0.16)
        b.fill(egg(x + s * gap + look[0] * r, y + look[1] * r, r * 0.46, r * 0.54), INK)
        b.fill(egg(x + s * gap + look[0] * r - r * 0.16, y + look[1] * r - r * 0.22, r * 0.17, r * 0.19), '#ffffff')
        if lid:
            b.c.save(); b.c.clipPath(e, doAntiAlias=True)
            b.fill(egg(x + s * gap + s * r * 0.3, y - r * 1.15, r * 1.3, r * 0.75, s * 18), lid); b.line(egg(x + s * gap + s * r * 0.3, y - r * 1.15, r * 1.3, r * 0.75, s * 18), INK, r * 0.13)
            b.c.restore()


def face_of(b, x, y, k, furs=('#a4561f', '#7a3812', '#d07a35', '#ffcf94', '#eba864'), tufted=True):
    P = lambda *q: [(x + a * k, y + c * k) for a, c in q]
    w = 7 * k
    fur, dim, lit, skin, tan = furs
    for s in (-1, 1):
        b.part(egg(x + s * 112 * k, y - 45 * k, 42 * k, 46 * k), fur, dim, lit, w)
        b.fill(egg(x + s * 112 * k, y - 43 * k, 24 * k, 28 * k), tan)
    b.part(smooth(P((0, -150), (75, -128), (108, -60), (92, 15), (0, 62), (-92, 15), (-108, -60), (-75, -128))), fur, dim, lit, w)
    if tufted:
        b.part(smooth(P((-22, -140), (-34, -186), (-6, -160), (4, -200), (16, -160), (40, -182), (24, -140))), fur, dim, None, w)
    b.part(smooth(P((0, -70), (40, -106), (82, -75), (78, -20), (92, 22), (50, 62), (0, 70), (-50, 62), (-92, 22), (-78, -20), (-82, -75), (-40, -106))), skin, tan, None, w * 0.7)
    eyes(b, x, y - 48 * k, 36 * k, 32 * k, (0.3, 0.05))
    for s in (-1, 1):
        b.line(smooth([(x + s * 14 * k, y - 100 * k), (x + s * 40 * k, y - 112 * k), (x + s * 66 * k, y - 98 * k)], False), dim, 11 * k)
        b.fill(egg(x + s * 9 * k, y - 4 * k, 5 * k, 6 * k), INK)
    grin = smooth(P((-58, 12), (-25, 26), (0, 29), (25, 26), (58, 12), (44, 46), (0, 60), (-44, 46)))
    b.fill(grin, '#6b0f1e'); b.c.save(); b.c.clipPath(grin, doAntiAlias=True)
    b.fill(egg(x, y + 8 * k, 70 * k, 27 * k), '#ffffff'); b.fill(egg(x + 5 * k, y + 62 * k, 30 * k, 16 * k), '#ff6d7a'); b.c.restore()
    b.line(grin, INK, w * 0.8)


def monkey(b, x, y, k):
    P = lambda *q: [(x + a * k, y + c * k) for a, c in q]
    w = 7 * k
    fur, dim, lit, skin, tan = '#a4561f', '#7a3812', '#d07a35', '#ffcf94', '#eba864'
    # Hanging by one arm from the bamboo, a coin in the other hand
    tail = smooth(P((60, 175), (140, 200), (190, 150), (175, 85), (130, 90), (135, 125)), False)
    b.line(tail, INK, 38 * k); b.line(tail, fur, 25 * k)
    arm = smooth(P((-62, 70), (-120, 0), (-128, -100), (-105, -190)), False)
    b.line(arm, INK, 54 * k); b.line(arm, fur, 40 * k)
    for s in range(4):
        b.part(egg(x + (-128 + s * 17) * k, y - 206 * k, 11 * k, 25 * k), skin, tan, None, w * 0.7)
    leg = smooth(P((-35, 175), (-70, 235), (-38, 262)), False)
    b.line(leg, INK, 52 * k); b.line(leg, fur, 38 * k)
    leg = smooth(P((35, 175), (82, 215), (70, 262)), False)
    b.line(leg, INK, 52 * k); b.line(leg, fur, 38 * k)
    b.part(egg(x - 22 * k, y + 268 * k, 42 * k, 20 * k, 8), skin, tan, None, w)
    b.part(egg(x + 88 * k, y + 266 * k, 42 * k, 20 * k, -14), skin, tan, None, w)
    b.part(smooth(P((0, 35), (70, 70), (85, 140), (55, 200), (0, 212), (-55, 200), (-85, 140), (-70, 70))), fur, dim, lit, w)
    b.part(egg(x, y + 142 * k, 52 * k, 62 * k), skin, tan, None, w * 0.7)
    arm = smooth(P((62, 78), (130, 95), (158, 40)), False)
    b.line(arm, INK, 50 * k); b.line(arm, fur, 36 * k)
    face_of(b, x, y, k)
    coin(b, x + 172 * k, y - 8 * k, 58 * k)
    for s in range(3):
        b.part(egg(x + (140 + s * 15) * k, y + (32 + s * 7) * k, 10 * k, 21 * k, 25), skin, tan, None, w * 0.7)


def coin(b, x, y, r):
    b.part(egg(x + r * 0.10, y + r * 0.05, r, r), '#b9760c', None, None, r * 0.11)
    b.part(egg(x, y, r * 0.98, r * 0.98), '#ffc42e', '#e89a10', '#fff2a8', r * 0.11)
    b.line(egg(x, y, r * 0.74, r * 0.74), '#c98210', r * 0.09)
    star(b, x, y, r * 0.52, '#fff0a0', '#c98210', r * 0.07)


def star(b, x, y, r, col, ink=None, width=0, n=5, deep=0.45, turn=0):
    p = skia.Path()
    for i in range(n * 2):
        a = np.pi * i / n - np.pi / 2 + turn; q = r if i % 2 == 0 else r * deep
        (p.moveTo if i == 0 else p.lineTo)(x + np.cos(a) * q, y + np.sin(a) * q)
    p.close()
    b.fill(p, col)
    if ink: b.line(p, ink, width)


def parrot(b, x, y, k):
    P = lambda *q: [(x + a * k, y + c * k) for a, c in q]
    w = 7 * k
    red, dim, lit = '#ef2b2d', '#b01228', '#ff7a5c'
    perch = smooth(P((-190, 178), (0, 186), (200, 172)), False)
    # Tail behind the perch
    for dx, c, d in ((-32, '#1f6fe0', '#134a9e'), (4, '#ffc21f', '#d98f0a'), (34, '#1fb45a', '#0f7d3a')):
        b.part(smooth(P((dx - 20, 120), (dx + 20, 120), (dx * 1.7 + 22, 275), (dx * 1.8, 300), (dx * 1.7 - 20, 275))), c, d, None, w)
    # The far wing, spread
    for i, (c, d) in enumerate((('#1f6fe0', '#134a9e'), ('#1fb45a', '#0f7d3a'), ('#ffc21f', '#d98f0a'))):
        o = i * 22
        b.part(smooth(P((-50, 0 + o), (-120, -70 + o * 1.3), (-205 + o * 1.2, -100 + o * 1.5), (-190 + o * 1.2, -30 + o * 1.4), (-120, 60 + o * 0.8), (-60, 88))), c, d, None, w)
    b.part(smooth(P((-58, -30), (-112, -70), (-140, -62), (-118, 10), (-70, 62))), red, dim, lit, w)
    b.part(smooth(P((0, -120), (68, -60), (84, 40), (62, 132), (0, 168), (-58, 130), (-76, 40), (-62, -60))), red, dim, lit, w)
    b.part(smooth(P((8, 0), (48, 40), (44, 110), (4, 146), (-32, 112), (-34, 44))), '#ffd23e', '#eda51a', None, w * 0.7)
    # Near wing on its hip
    for i, (c, d) in enumerate((('#1f6fe0', '#134a9e'), ('#ffc21f', '#d98f0a'), (red, dim))):
        o = i * 26
        b.part(smooth(P((52, -40), (112 - o * 0.4, 0), (142 - o, 80 - o * 0.4), (118 - o, 150 - o * 1.1), (74 - o * 0.3, 100 - o * 0.6), (56, 30))), c, d, None, w)
    b.line(perch, INK, 40 * k); b.line(perch, '#d9a441', 27 * k); b.line(smooth(P((-190, 171), (0, 179), (200, 165)), False), '#f4cf7c', 7 * k)
    for s in (-1, 1):
        for t in range(3):
            b.part(egg(x + (s * 34 + (t - 1) * 13) * k, y + 176 * k, 8 * k, 19 * k), '#7f8798', '#565d6d', None, w * 0.6)
    # Head
    for i, (c, q) in enumerate((('#ffc21f', (-30, -250)), ('#1fb45a', (2, -266)), ('#1f6fe0', (36, -250)))):
        b.part(smooth(P((-22 + i * 14, -190), (q[0] - 13, q[1] + 25), q, (q[0] + 13, q[1] + 28), (0 + i * 14, -185))), c, None, None, w)
    b.part(egg(x + 6 * k, y - 122 * k, 88 * k, 82 * k), red, dim, lit, w)
    b.part(smooth(P((-10, -170), (36, -176), (62, -140), (52, -92), (10, -78), (-26, -98), (-32, -140))), '#ffffff', '#d9dcec', None, w * 0.7)
    eyes(b, x + 14 * k, y - 132 * k, 24 * k, 27 * k, (0.3, 0.05), red)
    b.part(smooth(P((44, -82), (92, -72), (98, -42), (66, -40))), '#3a3146', '#221b2b', None, w)
    b.part(smooth(P((30, -128), (80, -142), (138, -112), (146, -58), (124, -22), (118, -62), (84, -80), (40, -86))), '#ffb71f', '#e2850a', '#ffe48a', w)
    b.fill(egg(x + 74 * k, y - 118 * k, 6 * k, 5 * k), INK)
    b.part(smooth(P((-72, -72), (0, -44), (76, -58), (70, -30), (0, -14), (-68, -44))), '#7a2fd0', '#551b9c', '#a96bf0', w)


def zebra(b, x, y, k):
    P = lambda *q: [(x + a * k, y + c * k) for a, c in q]
    w = 7 * k
    white, dim, black = '#fbfaff', '#c9c6e2', '#241833'
    neck = smooth(P((-130, 260), (-112, 120), (-70, 10), (0, -40), (50, 40), (84, 150), (128, 260)))
    b.part(neck, white, dim, None, w)
    b.c.save(); b.c.clipPath(neck, doAntiAlias=True)
    for i in range(6):
        t = i * 44
        b.fill(smooth(P((-150, 60 + t), (-60, 44 + t), (-14, 70 + t), (-62, 66 + t), (-150, 92 + t))), black)
        b.fill(smooth(P((150, 70 + t), (72, 52 + t), (26, 74 + t), (76, 76 + t), (150, 98 + t))), black)
    b.c.restore(); b.line(neck, INK, w)
    for i in range(6):
        t = i / 5
        b.part(smooth(P((-40 - 62 * t, -40 + 205 * t), (-92 - 50 * t, -84 + 205 * t), (-104 - 50 * t, -44 + 210 * t), (-58 - 56 * t, 4 + 200 * t))), black if i % 2 == 0 else white, None, None, w)
    # Ears
    for s in (-1, 1):
        ear = smooth(P((s * 34, -150), (s * 58, -236), (s * 98, -254), (s * 104, -196), (s * 76, -138)))
        b.part(ear, white, dim, None, w)
        b.fill(smooth(P((s * 54, -162), (s * 70, -218), (s * 90, -232), (s * 90, -192), (s * 74, -156))), '#ff9fb0')
    for s, c in ((-20, black), (4, white), (26, black)):
        b.part(smooth(P((s - 14, -160), (s - 24, -224), (s + 2, -250), (s + 16, -206), (s + 14, -156))), c, None, None, w)
    head = smooth(P((0, -176), (72, -150), (86, -80), (66, 0), (74, 60), (40, 104), (0, 112), (-40, 104), (-74, 60), (-66, 0), (-86, -80), (-72, -150)))
    b.part(head, white, dim, None, w)
    b.c.save(); b.c.clipPath(head, doAntiAlias=True)
    for s in (-1, 1):
        for a, c, l in ((-128, -146, 34), (-96, -108, 40), (-26, -30, 38), (4, 6, 34)):
            b.fill(smooth(P((s * 96, a - 12), (s * (96 - l), c - 2), (s * (96 - l * 1.45), c + 6), (s * (96 - l), c + 10), (s * 96, a + 16))), black)
    b.fill(smooth(P((-11, -176), (11, -176), (15, -128), (0, -84), (-15, -128))), black)
    b.fill(egg(x, y + 86 * k, 84 * k, 46 * k), '#4a3d63'); b.fill(egg(x - 6 * k, y + 76 * k, 70 * k, 32 * k), '#655783')
    b.c.restore(); b.line(head, INK, w)
    eyes(b, x, y - 64 * k, 38 * k, 33 * k, (-0.25, 0.1), white)
    for s in (-1, 1):
        b.fill(egg(x + s * 27 * k, y + 60 * k, 9 * k, 12 * k, s * 20), INK)
    grin = smooth(P((-46, 80), (0, 92), (46, 80), (34, 106), (0, 114), (-34, 106)))
    b.fill(grin, '#ffffff'); b.line(grin, INK, w * 0.7)
    for t in (-22, -7, 8, 23):
        b.line(smooth(P((t, 88), (t, 108)), False), INK, 4 * k)
    coin(b, x + 128 * k, y + 178 * k, 52 * k)


def leaf(b, x, y, size, turn, col, dark, cuts=5):
    c = b.c; c.save(); c.translate(x, y); c.rotate(turn)
    L = size
    p = smooth([(0, 0), (L * 0.35, -L * 0.24), (L * 0.75, -L * 0.18), (L, 0), (L * 0.75, L * 0.18), (L * 0.35, L * 0.24)])
    b.fill(p, col); c.save(); c.clipPath(p, doAntiAlias=True)
    under = skia.Path(); under.addRect(skia.Rect.MakeLTRB(0, 0, L, L)); b.fill(under, dark); c.restore()
    c.save(); c.clipPath(p, doAntiAlias=True)
    for i in range(cuts):
        t = 0.22 + i * 0.14
        for s in (-1, 1):
            b.line(smooth([(L * t, 0), (L * (t + 0.10), s * L * 0.10), (L * (t + 0.16), s * L * 0.2)], False), INK, L * 0.008, 0.35)
    c.restore()
    b.line(smooth([(0, 0), (L * 0.5, -L * 0.01), (L * 0.97, 0)], False), INK, L * 0.014, 0.6)
    b.line(p, INK, max(3.0, L * 0.02))
    c.restore()


def panels():
    W, H = 3072, 768
    b = Brush(W, H, '#5a1fa8')
    rng = np.random.default_rng(4)
    who = (monkey, parrot, zebra)
    n = 3; each = W / n
    for i in range(n):
        x0, mid = i * each, (i + 0.5) * each
        b.c.save(); b.c.clipRect(skia.Rect.MakeLTRB(x0, 0, x0 + each, H))
        a, c = (('#ffcf1f', '#ff9d0a'), ('#8f3df0', '#5f18bd'), ('#ffcf1f', '#ff9d0a'))[i]
        r = skia.Path(); r.addRect(skia.Rect.MakeLTRB(x0, 0, x0 + each, H)); b.fill(r, a)
        for k in range(16):  # rays
            t = k * np.pi / 8 + 0.1
            p = skia.Path(); p.moveTo(mid, H * 0.5); p.lineTo(mid + np.cos(t) * 900, H * 0.5 + np.sin(t) * 900); p.lineTo(mid + np.cos(t + np.pi / 16) * 900, H * 0.5 + np.sin(t + np.pi / 16) * 900); p.close()
            b.fill(p, c)
        glow = egg(mid, H * 0.5, 330, 330); b.fill(glow, '#fff6c0' if i != 1 else '#d9a8ff', 0.55, 60)
        # Leaves round the edge
        for k in range(26):
            t = k / 26 * 2 * np.pi + rng.uniform(-0.08, 0.08)
            ex, ey = mid + np.cos(t) * each * 0.54, H * 0.5 + np.sin(t) * H * 0.60
            g = [('#1f9d4d', '#137237'), ('#2fc163', '#1c8f45'), ('#0f7a5a', '#0a5741')][rng.integers(3)]
            leaf(b, ex, ey, rng.uniform(200, 290), np.degrees(t) + 180 + rng.uniform(-30, 30), *g)
        shade = egg(mid + 16, H * 0.56 + 22, 190, 250); b.fill(shade, INK, 0.28, 30)
        who[i](b, mid + (-14, 0, 0)[i], H * (0.44, 0.50, 0.50)[i], (1.14, 1.13, 1.13)[i])
        for k in range(7):
            sx, sy = mid + rng.uniform(-0.42, 0.42) * each, H * rng.uniform(0.10, 0.9)
            if abs(sx - mid) > 240: star(b, sx, sy, rng.uniform(16, 30), '#fff6c8', INK, 5)
        b.c.restore()
    b.save('Panels.png')


def table():
    """Its top: x across, player 1's end at the bottom."""
    W, H = 1024, 2112
    b = Brush(W, H)
    full = skia.Path(); full.addRect(skia.Rect.MakeWH(W, H))
    b.fill(full, None, shader=down(0, 0, 0, H, '#1d2f9e', '#4a1fa0', '#5b22a6', '#5c1f9c', '#9a1846'))
    mid = H / 2
    for k in range(28):
        t = k * 2 * np.pi / 28
        p = skia.Path(); p.moveTo(W / 2, mid)
        for q in (t, t + np.pi / 28): p.lineTo(W / 2 + np.cos(q) * 1500, mid + np.sin(q) * 1500)
        p.close(); b.fill(p, '#ffffff', 0.05)
    for s in (-1, 1):
        for k in range(4):  # arrows towards either edge
            y = mid + s * (330 + k * 150)
            q = skia.Path(); u = s * 60
            q.moveTo(W / 2, y + u); q.lineTo(W / 2 + 210, y - u * 0.3); q.lineTo(W / 2 + 210, y - u * 1.1); q.lineTo(W / 2, y + u * 0.2); q.lineTo(W / 2 - 210, y - u * 1.1); q.lineTo(W / 2 - 210, y - u * 0.3); q.close()
            b.fill(q, '#ff5a4a' if s > 0 else '#4aa4ff', 0.30 + 0.12 * k)
        y0 = H if s > 0 else 0
        band = skia.Path(); band.addRect(skia.Rect.MakeLTRB(0, min(y0, y0 - s * 112), W, max(y0, y0 - s * 112))); b.fill(band, '#ffc21f')
        b.c.save(); b.c.clipPath(band)
        for k in range(-2, 18):
            p = skia.Path(); x = k * 72
            p.moveTo(x, y0); p.lineTo(x + 36, y0); p.lineTo(x + 36 + 60, y0 - s * 112); p.lineTo(x + 60, y0 - s * 112); p.close(); b.fill(p, '#1a0e24')
        b.c.restore()
        e = skia.Path(); e.addRect(skia.Rect.MakeLTRB(0, min(y0 - s * 112, y0 - s * 126), W, max(y0 - s * 112, y0 - s * 126))); b.fill(e, '#ffe9a0')
    for r, w, c in ((250, 16, '#ffd24a'), (222, 5, '#ffd24a'), (188, 5, '#fff2b0')):
        b.line(egg(W / 2, mid, r, r), c, w)
    star(b, W / 2, mid, 184, '#ffd24a', None, 0, 8, 0.55); star(b, W / 2, mid, 120, '#7a35d0', None, 0, 8, 0.55); star(b, W / 2, mid, 66, '#fff2b0', None, 0, 8, 0.55)
    rng = np.random.default_rng(8)
    for k in range(90):
        x, y = rng.uniform(30, W - 30), rng.uniform(140, H - 140)
        if abs(x - W / 2) > 250 or abs(y - mid) < 260 and abs(x - W / 2) > 270: star(b, x, y, rng.uniform(8, 22), '#ffe48a', None, 0, 4 if k % 2 else 5, 0.3, rng.uniform(0, 1))
    line = skia.Path(); line.moveTo(0, mid); line.lineTo(W / 2 - 250, mid); line.moveTo(W / 2 + 250, mid); line.lineTo(W, mid); b.line(line, '#ffffff', 10, 0.55)
    b.save('Table.png')


def sign():
    W, H = 1536, 1024
    b = Brush(W, H, '#1c0d33')
    edge = smooth([(70, H - 50), (W / 2, H - 42), (W - 70, H - 50), (W - 58, H * 0.42), (W * 0.80, 108), (W / 2, 44), (W * 0.20, 108), (58, H * 0.42)])
    b.fill(edge, None, shader=round_(W / 2, H * 0.52, 900, '#a548ff', '#5a1cc0', '#2b0b66'))
    b.c.save(); b.c.clipPath(edge, doAntiAlias=True)
    for k in range(20):
        t = k * np.pi / 10
        p = skia.Path(); p.moveTo(W / 2, H * 0.52); p.lineTo(W / 2 + np.cos(t) * 1300, H * 0.52 + np.sin(t) * 1300); p.lineTo(W / 2 + np.cos(t + 0.16) * 1300, H * 0.52 + np.sin(t + 0.16) * 1300); p.close(); b.fill(p, '#ffffff', 0.10)
    rng = np.random.default_rng(2)
    for k in range(18): coin(b, rng.uniform(60, W - 60), H - rng.uniform(20, 170) - 40 * abs(np.sin(k)), rng.uniform(46, 74))
    b.c.restore()
    b.line(edge, '#ffcf3a', 16)
    # The head from the panels looks over the letters
    b.c.save(); b.c.clipRect(skia.Rect.MakeLTRB(0, 0, W, H * 0.60)); monkey(b, W / 2, H * 0.40, 1.35); b.c.restore()
    font = face('Bold') or face('')
    b.c.save(); b.c.translate(W / 2, H * 0.735); 
    b.text('PUSHOVER', 0, 0 + 10, 265, INK, font, 58, INK); b.text('PUSHOVER', 0, 0, 265, '#ffcf1f', font, 34, '#c01022')
    b.text('PUSHOVER', 0, 0, 265, None, font, 0, shader=down(0, -200, 0, 0, '#fff6b8', '#ffcf1f', '#ff8a0a'))
    b.c.restore()
    b.save('Sign.png')


# ---------------------------------------------------------------- the coin

def bump(height, strength):
    gy, gx = np.gradient(height)
    n = np.stack([-gx * strength, gy * strength, np.ones_like(gx)], -1)
    return n / np.linalg.norm(n, axis=-1, keepdims=True)


def coins():
    """Two faces next to each other: which way the surface looks (red, green), how deep it is (blue), how worn (alpha)."""
    N = 512
    yy, xx = np.mgrid[0:N, 0:N]; X, Y = (xx + 0.5) / N * 2 - 1, 1 - (yy + 0.5) / N * 2
    R = np.hypot(X, Y)
    rim = np.clip((R - 0.80) / 0.035, 0, 1) * np.clip((0.985 - R) / 0.02, 0, 1)
    a = np.arctan2(Y, X); n = 56
    q = (a / (2 * np.pi) * n) % 1 - 0.5
    beads = np.sqrt(np.clip(1 - (np.hypot((R - 0.735), q * 2 * np.pi * 0.735 / n) / 0.028) ** 2, 0, 1))
    # Heads: the statue itself, seen from the front and pressed flat
    sys.path.insert(0, HERE)
    import statue
    lo, hi = np.array([-0.96, 1.70, 0.0]), np.array([0.96, 3.08, 0.86]); step = 0.0072
    ax = [np.arange(lo[k], hi[k], step, dtype=np.float32) for k in range(3)]
    d = statue.monkey(np.meshgrid(*ax, indexing='ij')).d < 0
    deep = np.where(d.any(2), (d.shape[2] - np.argmax(d[:, :, ::-1], 2)) * step, 0)  # how far it comes out, by x and y
    s = 0.56 / 0.70
    gx, gy = X / s, (Y + 0.02) / s + 2.38
    head = ndimage.map_coordinates(deep, [(gx - lo[0]) / step, (gy - lo[1]) / step], order=1, cval=0)
    head = np.where(head > 0, 0.35 + 0.65 * head / 0.75, 0) * (R < 0.70)
    # Tails: a one with a wreath of bananas
    b = Brush(N, N)
    b.text('1', N / 2, N * 0.695, 300, '#ffffff', face('Bold') or face(''))
    for k in range(7):
        for sgn in (-1, 1):
            t = np.radians(90 + sgn * (28 + k * 21)); x, y = N / 2 + np.cos(t) * N * 0.285, N / 2 + np.sin(t) * N * 0.285
            c = b.c; c.save(); c.translate(x, y); c.rotate(np.degrees(t) + (100 if sgn > 0 else 80)); 
            b.fill(smooth([(-38, 0), (0, -13), (38, 0), (0, 5)]), '#ffffff', 0.8); c.restore()
    star(b, N / 2, N * 0.165, 26, '#ffffff')
    tail = b.array()[..., 3] / 255 * (R < 0.70)
    inside = ndimage.distance_transform_edt(tail > 0.5); tail = np.clip(inside / 9, 0, 1) ** 0.6 * 0.8
    out = []
    for face_ in (head, tail):
        h = np.maximum(ndimage.gaussian_filter(face_, 1.0) * 1.0, 0) + rim * 1.0 + beads * 0.7
        rng = np.random.default_rng(3); scratch = ndimage.gaussian_filter(rng.normal(size=(N, N)), 0.7) * 0.05
        nm = bump(ndimage.gaussian_filter(h, 0.6) + scratch * 0.25, 9.0)
        low = ndimage.gaussian_filter(h, 7) - h
        ao = np.clip(1 - np.maximum(low, 0) * 1.3, 0.25, 1)
        worn = np.clip(0.55 + 0.35 * (h - ndimage.gaussian_filter(h, 10)) + ndimage.gaussian_filter(rng.normal(size=(N, N)), 14) * 3.0, 0, 1)
        out.append(np.stack([nm[..., 0] * 0.5 + 0.5, nm[..., 1] * 0.5 + 0.5, ao, worn], -1))
    img = (np.concatenate(out, 1) * 255 + 0.5).astype(np.uint8)
    from PIL import Image
    Image.fromarray(img, 'RGBA').save(os.path.join(OUT, 'Coin.png'))


# ---------------------------------------------------------------- what you can do

def icons():
    """256 across each: shoot, ram, gate, magnet, tilt, big coin, and the statue's head."""
    S = 256
    b = Brush(S * 7, S)
    b.c.save(); b.c.translate(S / 2, S / 2)
    for i, (x, y, r) in enumerate(((-58, 46, 40), (-6, 4, 47), (50, -44, 56))): coin(b, x, y, r)
    for i in range(3): b.line(smooth([(-104 + i * 34, 96 - i * 8), (-84 + i * 34, 78 - i * 8)], False), '#ffffff', 9)
    b.c.restore(); b.c.save(); b.c.translate(S * 1.5, S / 2)
    b.part(box(-104, -36, 22, 36, 10), '#e23b3b', '#a01525', '#ff8b7a', 9)
    b.part(box(14, -62, 48, 62, 10), '#dfe5f0', '#9aa3b8', '#ffffff', 9)
    for i, y in enumerate((-40, 0, 40)): b.line(smooth([(68, y), (100 - abs(i - 1) * 12, y)], False), '#ffd23c', 14)
    b.c.restore(); b.c.save(); b.c.translate(S * 2.5, S / 2)
    b.part(box(-100, -26, 100, 58, 12), '#a9b4c8', '#707c94', '#e6ecf8', 9)
    b.c.save(); b.c.clipPath(box(-94, 2, 94, 52, 8), doAntiAlias=True)
    for i in range(-3, 6):
        p = skia.Path(); x = i * 44; p.moveTo(x, 54); p.lineTo(x + 22, 54); p.lineTo(x + 54, 0); p.lineTo(x + 32, 0); p.close(); b.fill(p, '#ffb700')
    b.c.restore()
    for x in (-54, 0, 54):
        b.line(smooth([(x, -44), (x, -88)], False), '#7dff9a', 14); b.line(poly([(x - 20, -70), (x, -92), (x + 20, -70)]), '#7dff9a', 14)
    b.line(smooth([(-112, 74), (112, 74)], False), INK, 12)
    b.c.restore(); b.c.save(); b.c.translate(S * 3.5, S / 2)
    shoe = skia.Path(); shoe.moveTo(-70, -84); shoe.lineTo(-70, 4); shoe.arcTo(70, 70, 0, skia.Path.kSmall_ArcSize, skia.PathDirection.kCCW, 70, 4); shoe.lineTo(70, -84); shoe.lineTo(28, -84); shoe.lineTo(28, 4); shoe.arcTo(28, 28, 0, skia.Path.kSmall_ArcSize, skia.PathDirection.kCW, -28, 4); shoe.lineTo(-28, -84); shoe.close()
    b.c.rotate(180)
    b.part(shoe, '#d63bff', '#9417c4', None, 10)
    for x in (-70, 28): b.part(box(x, -90, x + 42, -52, 4), '#eef2fa', '#aeb8cc', None, 9)
    b.c.rotate(180)
    for x in (-49, 49): b.line(poly([(x - 14, 96), (x, 112), (x + 14, 96)]), '#ffffff', 9)
    b.c.restore(); b.c.save(); b.c.translate(S * 4.5, S / 2)
    b.c.save(); b.c.rotate(-20); b.part(box(-104, -4, 104, 26, 12), '#7a3df0', '#5220b8', '#b48bff', 9); coin(b, -56, -36, 30); coin(b, 22, -38, 32); b.c.restore()
    b.line(smooth([(84, 60), (30, 92), (-40, 86)], False), '#ffd23c', 13); b.line(poly([(-22, 66), (-48, 87), (-20, 106)]), '#ffd23c', 13)
    b.c.restore(); b.c.save(); b.c.translate(S * 5.5, S / 2)
    coin(b, 8, 4, 88)
    for i, y in enumerate((-46, 4, 54)): b.line(smooth([(-116, y), (-98 + abs(i - 1) * 14, y)], False), '#ffffff', 10)
    b.c.restore(); b.c.save(); b.c.translate(S * 6.5, S / 2 + 38)
    face_of(b, 0, 0, 0.74, ('#ffc42e', '#c98210', '#fff2a8', '#ffe08a', '#f0a81c'), False)
    crown = poly([(-62, -76), (-78, -148), (-40, -112), (0, -160), (40, -112), (78, -148), (62, -76)]); crown.close()
    b.part(crown, '#ffc42e', '#e89a10', '#fff2a8', 7)
    for cx, cy in ((-78, -148), (0, -158), (78, -148)): b.part(egg(cx, cy, 10, 10), '#e23b3b', None, None, 5)
    b.c.restore()
    b.save('Icons.png')


def box(x0, y0, x1, y1, r):
    p = skia.Path(); p.addRoundRect(skia.Rect.MakeLTRB(x0, y0, x1, y1), r, r); return p


def poly(pts):
    p = skia.Path(); p.moveTo(*pts[0])
    for q in pts[1:]: p.lineTo(*q)
    return p


if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True)
    every = dict(panels=panels, table=table, sign=sign, coin=coins, icons=icons)
    for k in sys.argv[1:] or every:
        every[k]()
        print(k)
