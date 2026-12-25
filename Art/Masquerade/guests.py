"""The five costumes of the ball. Six guests wear each, and nothing tells those six apart.

A guest is made of stiff parts that the game moves: Skirt, LegL and LegR hang from the waist, Torso bends at it, Head sits on the
neck, Cape hangs from the collar, ArmL and ArmR from the shoulders. Aim is the right arm with a pistol out, in place of ArmR.
The joints are in JOINTS here and in BallGuest.cs: change both.
"""
from base import *

JOINTS = dict(Waist=(0, 0, 0.94), Neck=(0, 0.0, 1.36), Collar=(0, 0.07, 1.33), ShoulderL=(0.19, 0.0, 1.27), ShoulderR=(-0.19, 0.0, 1.27), HipL=(0.09, 0, 0.9), HipR=(-0.09, 0, 0.9))
HEAD = Vector((0, -0.005, 1.545))   # the middle of the head
SIDES = (('L', 1), ('R', -1))       # a model's left hand is at +x
LACE = '#f6f0e4'
D = 'Dress'


def around(a):
    """The direction at `a` degrees: 0 in front, 90 to the model's left, 180 behind."""
    a = math.radians(a)
    return math.sin(a), -math.cos(a)


class Guest(Model):
    def body(self, profile, col, fin, deep=0.72, seg=30, wave=None, paint=None, c=(0, 0, 0), **k):
        """Something round the body: profile = (half width, height) from the bottom up; deep: how deep it is for its width."""
        if paint:  # rows fine enough for the pattern
            step, rows = 0.013 / FINE, [profile[0]]
            for (r0, z0), (r1, z1) in zip(profile, profile[1:]):
                n = max(1, int(math.ceil(abs(z1 - z0) / step)))
                rows += [(r0 + (r1 - r0) * i / n, z0 + (z1 - z0) * i / n) for i in range(1, n + 1)]
            profile = rows
        self.lathe(profile, D, col, c, seg=seg, size=(1, deep, 1), wave=wave, alpha=fin, paint=paint, smooth=70, **k)

    def gem(self, p, r, col=GILT, fin=GOLD, seg=8, **k):
        self.ball(p, r, D, col, seg=seg, alpha=fin, **k)

    # ---- heads

    def skull(self, skin, neck=True):
        self.part = 'Head'
        self.ball(HEAD, (0.118, 0.132, 0.158), D, skin, seg=20, alpha=SKIN)
        self.ball(HEAD + Vector((0, -0.045, -0.09)), (0.075, 0.075, 0.07), D, skin, seg=14, alpha=SKIN)
        if neck:
            self.cyl((0, 0.01, 1.4), 0.056, 0.14, D, skin, r2=0.052, seg=14, alpha=SKIN)

    def mask(self, col, fin, top, bottom, bump, paint=None, wide=84, across=40, down=30, sides=None, puff=1.07):
        """A mask over the face. top, bottom: heights from the middle of the head (numbers, or functions of the angle).
        bump(a, z): how far it stands out from the head there; a in degrees, 0 in the middle."""
        hi = top if callable(top) else lambda a: top
        lo = bottom if callable(bottom) else lambda a: bottom

        def place(u, v):
            a = (u * 2 - 1) * wide
            z = hi(a) + (lo(a) - hi(a)) * v
            q = max(-0.97, min(0.97, z / 0.165))
            r = math.sqrt(1 - q * q)
            x, y = around(a)
            out = puff + bump(a, z) / 0.125
            # Below the cheeks a mask hangs straight down instead of following the chin in.
            r = max(r, 0.72 if z < 0 else 0)
            return HEAD + Vector((x * 0.118 * r * out, y * 0.134 * r * out, z))

        def look(p):
            q = p - HEAD
            a = math.degrees(math.atan2(q.x / 0.118, -q.y / 0.134))
            return paint(a, q.z) if paint else None
        self.part = 'Head'
        self.cloth(place, across, down, D, col, 0, alpha=fin, paint=look, smooth=60, toward=(0, -1, 0))

    def feather(self, foot, way, length, wide, col, tip=None, curl=0.5, fin=None, side=None):
        """A plume from `foot` towards `way`, bending over at the end."""
        way = Vector(way).normalized()
        side = Vector(side).normalized() if side else way.cross(Vector((0, 0, 1))).normalized()
        over = side.cross(way).normalized()
        if over.z > 0: over = -over
        foot = Vector(foot)

        def spine(t):
            return foot + way * length * (t - 0.18 * curl * t ** 3) + over * length * curl * 0.62 * t ** 2.4

        def place(u, v):
            s = u * 2 - 1
            w = wide * (0.18 + 0.95 * math.sin(math.pi * min(1, v * 0.93 + 0.06)) ** 0.7) * (1 + 0.10 * math.sin(v * 46) * abs(s))
            return spine(v) + side * s * w + over * (abs(s) ** 1.6) * wide * 0.55 - way * abs(s) * wide * 0.35
        a, b = rgb(col), rgb(tip or col)

        def paint(p):
            t = min(1, (p - foot).length / length)
            return tuple(x + (y - x) * t for x, y in zip(a, b))
        self.cloth(place, 4, 11, D, col, 0.006, alpha=finish(0.15) if fin is None else fin, paint=paint)

    # ---- limbs

    def hand(self, wrist, way, col, fin, palm=(0, 0, 0), size=1.0):
        """A closed hand in a glove: small, seen from far off."""
        w, d = Vector(wrist), Vector(way).normalized()
        k = size
        self.tube([w - d * 0.01, w + d * 0.045 * k, w + d * 0.085 * k, w + d * 0.12 * k], [0.026 * k, 0.037 * k, 0.034 * k, 0.018 * k], D, col, seg=10, alpha=fin, flat=0.75, smooth_path=2)
        t = d.cross(Vector((0, 0, 1)) if abs(d.z) < 0.8 else Vector((1, 0, 0))).normalized()
        t = t if t.y < 0 else -t
        self.tube([w + d * 0.03 * k + t * 0.018 * k, w + d * 0.075 * k + t * 0.04 * k], [0.014 * k, 0.010 * k], D, col, seg=7, alpha=fin)

    def arm(self, n, s, sleeve, fin, glove, glove_fin, cuff=None, puff=0.0, lace=True, bare=None, bend=(0.055, -0.02, -0.245, 0.0, -0.105, -0.2), gold=True):
        """One hanging arm; bare: the colour of a lower arm without a sleeve."""
        self.part = 'Arm' + n
        sh = Vector(JOINTS['Shoulder' + n])
        el = sh + Vector((s * bend[0], bend[1], bend[2])); wr = el + Vector((s * bend[3], bend[4], bend[5]))
        d = (wr - el).normalized()
        if puff:
            self.ball(sh + Vector((s * 0.02, 0, -0.045)), (puff, puff * 0.95, puff * 1.05), D, sleeve, seg=16, alpha=fin)
            self.tube([sh + Vector((s * 0.02, 0, -0.1)), el], [0.05, 0.043], D, sleeve, seg=12, alpha=fin)
        else:
            self.ball(sh, (0.064, 0.064, 0.064), D, sleeve, seg=14, alpha=fin)
            self.tube([sh, sh.lerp(el, 0.5), el, el + d * 0.05], [0.064, 0.058, 0.052, 0.05], D, sleeve, seg=12, alpha=fin)
        if bare:
            self.tube([el, wr], [0.038, 0.028], D, bare, seg=10, alpha=SKIN)
            for i in range(2):
                self.frill(el + d * (0.0 + 0.035 * i), d, 0.055, 0.105 - 0.015 * i, 0.07, LACE)
        else:
            self.tube([el, wr], [0.052, 0.05], D, sleeve, seg=12, alpha=fin)
            if cuff:
                c0 = el.lerp(wr, 0.58)
                self.tube([c0, c0 + d * 0.012, wr - d * 0.012, wr], [0.05, 0.074, 0.08, 0.05], D, cuff[0], seg=14, alpha=cuff[1])
                if gold:
                    for q, r in ((c0 + d * 0.01, 0.075), (wr - d * 0.01, 0.081)):
                        self.hoop(q, d, r, 0.0055)
        if lace and not bare:
            self.frill(wr - d * 0.01, d, 0.04, 0.068, 0.055, LACE)
        self.hand(wr + d * 0.02, d, glove, glove_fin)
        return el, wr

    def frill(self, p, d, r0, r1, long, col, waves=6, fin=None):
        """A ruffle round something that runs along d."""
        d = Vector(d).normalized()
        x = d.orthogonal().normalized(); y = d.cross(x)

        def place(u, v):
            a = u * 2 * math.pi
            r = r0 + (r1 - r0) * v * (1 + 0.22 * math.sin(a * waves))
            return Vector(p) + d * long * v + (x * math.cos(a) + y * math.sin(a)) * r
        self.cloth(place, waves * 4, 2, D, col, 0.004, closed=True, least=waves * 4, alpha=finish(0.15) if fin is None else fin)

    def hoop(self, p, d, r, thick, col=GILT, fin=GOLD, size=1.0, seg=18):
        q = Vector(d).normalized().to_track_quat('Z', 'Y').to_euler()
        self.ring(tuple(p), r, thick, D, col, seg=seg, sides=5, rot=[math.degrees(v) for v in q], alpha=fin)

    def belt(self, z, r, deep, thick, col=GILT, fin=GOLD, tilt=0.0):
        """Round an oval waist."""
        self.tube([(math.cos(a) * r, math.sin(a) * r * deep, z + tilt * math.sin(a)) for a in (i * math.pi / 14 for i in range(29))], thick, D, col, seg=8, caps=False, alpha=fin)

    def aim(self, sleeve, fin, glove, glove_fin, cuff=None, bare=None, puff=0.0, lace=True):
        """The right arm straight out, with a flintlock at the end of it."""
        self.part = 'Aim'
        sh = Vector(JOINTS['ShoulderR'])
        f = Vector((0.12, -1, 0.0)).normalized()  # a little inwards: the sights are in front of the eyes
        wr = sh + f * 0.5
        self.ball(sh, (max(puff, 0.066),) * 3, D, sleeve, seg=14, alpha=fin)
        self.tube([sh, sh + f * 0.25], [0.062, 0.052], D, sleeve, seg=12, alpha=fin)
        self.tube([sh + f * 0.25, wr], [0.04 if bare else 0.052, 0.03 if bare else 0.05], D, bare or sleeve, seg=12, alpha=SKIN if bare else fin)
        if bare:
            for i in range(2): self.frill(sh + f * (0.22 + 0.04 * i), f, 0.05, 0.1, 0.07, LACE)
        elif cuff:
            self.tube([wr - f * 0.13, wr - f * 0.115, wr - f * 0.01, wr], [0.05, 0.074, 0.08, 0.05], D, cuff[0], seg=14, alpha=cuff[1])
            self.hoop(wr - f * 0.012, f, 0.081, 0.0055)
        if lace and not bare: self.frill(wr - f * 0.01, f, 0.04, 0.072, 0.05, LACE)
        g = wr + f * 0.075
        self.ball(g, (0.045, 0.05, 0.045), D, glove, seg=12, alpha=glove_fin)
        self.tube([wr, g], [0.03, 0.04], D, glove, seg=10, alpha=glove_fin)
        # The pistol, a good deal bigger than a real one: everybody has to see it.
        up = Vector((0, 0, 1))
        wood, steel = '#6b3d1d', '#dfe5ee'
        self.tube([g + up * -0.12 + f * -0.05, g + up * -0.03 - f * 0.01, g + up * 0.04 + f * 0.06, g + up * 0.05 + f * 0.24], [0.034, 0.03, 0.036, 0.026], D, wood, seg=10, alpha=finish(0.6), smooth_path=4)
        self.gem(g + up * -0.13 - f * 0.055, 0.042, GILT, GOLD, 10)
        self.tube([g + up * 0.078 + f * 0.02, g + up * 0.078 + f * 0.44, g + up * 0.078 + f * 0.46, g + up * 0.078 + f * 0.5], [0.028, 0.025, 0.034, 0.036], D, steel, seg=12, alpha=STEEL)
        for t in (0.1, 0.25, 0.4): self.hoop(g + up * 0.075 + f * t, f, 0.029, 0.007)
        self.tube([g + up * 0.09 + f * 0.0, g + up * 0.13 - f * 0.02, g + up * 0.15 + f * 0.015], [0.011, 0.012, 0.007], D, steel, seg=7, alpha=STEEL, smooth_path=3)
        self.ring(tuple(g + up * -0.005 + f * 0.085), 0.03, 0.005, D, GILT, seg=14, sides=5, rot=(0, 90, 0), alpha=GOLD)

    # ---- clothes

    def legs(self, breeches, fin, stocking, shoe, bow=GILT):
        for n, s in SIDES:
            self.part = 'Leg' + n
            x = s * 0.09
            self.tube([(x * 0.9, 0, 0.92), (x, -0.012, 0.7), (x, -0.012, 0.52), (x, -0.01, 0.485)], [0.088, 0.078, 0.06, 0.055], D, breeches, seg=12, alpha=fin)
            self.hoop((x, -0.01, 0.5), (0, 0, 1), 0.057, 0.008)
            self.tube([(x, -0.01, 0.5), (x, 0.016, 0.36), (x, 0.008, 0.22), (x, 0.0, 0.1), (x, 0.0, 0.05)], [0.05, 0.057, 0.043, 0.035, 0.036], D, stocking, seg=12, alpha=finish(0.35), smooth_path=2)
            self.ball((x * 1.04, -0.05, 0.05), (0.045, 0.108, 0.043), D, shoe, seg=14, alpha=finish(0.75))
            self.box((x * 1.02, 0.03, 0.022), (0.06, 0.055, 0.044), D, shoe, 0.006, alpha=finish(0.75))
            self.box((x * 1.03, -0.088, 0.088), (0.05, 0.02, 0.036), D, bow, 0.006, rot=(-32, 0, 0), alpha=GOLD)

    def coat(self, col, fin, trim, vest, vest_fin, hem=0.46, flare=0.31, paint=None, buttons=True):
        """A long coat that is open in front over a waistcoat."""
        self.part = 'Torso'

        def open_front(p):  # by the angle, so that every edge runs along the mesh
            a = abs(math.degrees(math.atan2(p.x, -p.y / 0.66)))
            return (vest, vest_fin) if a < 24 else (trim, GOLD) if a < 33 else None
        self.body([(0.148, 0.9), (0.146, 0.97), (0.165, 1.08), (0.196, 1.2), (0.2, 1.27), (0.165, 1.33), (0.075, 1.375), (0.06, 1.38)], col, fin, 0.66, 72, paint=open_front)
        if buttons:
            for z in (0.98, 1.05, 1.12, 1.19):
                self.gem((0, -0.105 - 0.028 * ramp(0.95, 1.2, z), z), 0.0105)
        self.part = 'Skirt'
        gap = 13

        def place(u, v):
            a = gap + (360 - 2 * gap) * u
            r = 0.15 + (flare - 0.15) * v ** 0.75
            r *= 1 + 0.075 * v * math.sin(math.radians(a) * 9 + 1.2)
            x, y = around(a)
            return Vector((x * r, y * r * (0.72 + 0.16 * v), 0.97 - (0.97 - hem) * v - 0.03 * v * abs(math.sin(math.radians(a)))))
        self.cloth(place, 72, 14, D, col, 0.012, alpha=fin, least=45, sides=0.02, hem=0.065, tint=lambda u, v: (trim, GOLD) if u < 0.02 or u > 0.98 or v > 0.935 else (col, fin))

    def cape(self, col, fin, lining, hem=0.2, spread=112, wide=0.36, trim=None, folds=8, short=False):
        """Hangs from the collar down the back and round the sides."""
        self.part = 'Cape'
        top = 1.345

        def place(u, v):
            a = 180 + (u * 2 - 1) * (spread - 22 * v)
            x, y = around(a)
            r = 0.095 + 0.155 * ramp(0, 0.16, v) + (wide - 0.25) * v
            r *= 1 + 0.085 * ramp(0.12, 0.8, v) * math.sin(math.radians(a) * folds)
            z = top - 0.065 * ramp(0, 0.16, v) - (top - 0.065 - hem) * v ** 1.05
            return Vector((x * r * 0.98, 0.012 + y * r * (0.78 + 0.1 * v) + 0.045 * v, z))
        mid = Vector((0, 0.012, 0))

        self.cloth(place, 56, 15, D, col, 0, alpha=fin, least=40, sides=0.02, hem=0.05, toward=(0, 1, 0), tint=lambda u, v: (trim, GOLD) if trim and (u < 0.02 or u > 0.98 or v > 0.95) else (col, fin))
        # A second, thinner sheet just inside it in the colour of the lining.
        self.cloth(lambda u, v: (lambda q: Vector((q.x * 0.945, 0.012 + (q.y - 0.012) * 0.945, q.z + 0.004)))(place(1 - u, v)), 56, 15, D, lining, 0, alpha=SATIN, least=40, sides=0.02, hem=0.05, toward=(0, -1, 0))

    def collar(self, col=LACE):
        """Lace at the throat, and a jabot down the front."""
        self.part = 'Torso'
        self.frill((0, 0.0, 1.345), (0, 0, 1), 0.06, 0.1, 0.045, col, 8)
        for i in range(3):
            z = 1.32 - 0.055 * i
            self.frill((0, -0.075 - 0.022 * i, z), (0, -0.55, -1), 0.012, 0.052 - 0.006 * i, 0.075, col, 5)

    def gown(self, col, fin, under, under_fin, trim, hem_wide=0.5, waist=0.135, pattern=None, folds=13, swags=True):
        """A ball gown: an underskirt that shows in front, and an overskirt gathered up over it."""
        self.part = 'Skirt'
        prof = lambda v: waist + (hem_wide - waist) * (1 - (1 - v) ** 2.1)

        def under_at(u, v):
            a = 360 * u
            x, y = around(a)
            r = prof(v) * 0.965 * (1 + 0.045 * ramp(0.1, 1, v) * math.sin(math.radians(a) * folds))
            return Vector((x * r, y * r * 0.94, 0.96 - 0.935 * v))

        self.cloth(under_at, 91, 16, D, under, 0, least=65, closed=True, hem=0.05, alpha=under_fin, tint=lambda u, v: (trim, GOLD) if v > 0.95 else (under, under_fin))
        gap = lambda v: 7 + 34 * v

        def over_at(u, v):
            g = gap(v)
            a = g + (360 - 2 * g) * u
            x, y = around(a)
            t = v * 0.9
            puff = 0.03 * math.sin(math.pi * v) + (0.03 * abs(math.sin(math.radians(a) * 4)) * ramp(0.35, 0.95, v) if swags else 0)
            r = (prof(t) + 0.02 + puff) * (1 + 0.05 * ramp(0.05, 0.9, v) * math.sin(math.radians(a) * folds * 0.75 + 0.7))
            z = 0.965 - 0.935 * t + (0.075 * abs(math.sin(math.radians(a) * 4)) ** 0.7 * ramp(0.4, 1, v) if swags else 0)
            return Vector((x * r, y * r * 0.94, z))

        n = 26

        def tint(u, v):
            if u < 0.014 or u > 0.986 or v > 0.955: return trim, GOLD
            return pattern if pattern and int(u * n * 2) % 4 == 1 else (col, fin)
        self.cloth(over_at, 104, 18, D, col, 0, alpha=fin, least=104, sides=0.014, hem=0.045, tint=tint)
        if swags:  # a bow at every point where it's gathered up
            for k in range(-3, 4):
                a = 180 + k * 45
                x, y = around(a)
                r = prof(0.86) + 0.075
                p = Vector((x * r, y * r * 0.94, 0.215))
                self.gem(p, 0.02)
                side = Vector((-y, x, 0)).normalized()
                for s in (-1, 1): self.ball(p + side * s * 0.032 + Vector((0, 0, 0.004)), (0.03, 0.03, 0.02), D, trim, seg=8, alpha=GOLD)

    def bodice(self, col, fin, skin, trim, panel, panel_fin, pattern=None):
        self.part = 'Torso'

        def look(p):
            if p.z > 1.247: return skin, SKIN
            if p.z > 1.226: return LACE, finish(0.15)
            a = abs(math.degrees(math.atan2(p.x, -p.y / 0.72)))
            return (panel, panel_fin) if a < 28 else (trim, GOLD) if a < 37 else pattern if pattern and int(a / 10) % 3 == 1 else None

        def bust(a, t):  # a starts at the model's left, 270 degrees is in front
            return 1 + 0.2 * near((math.degrees(a) - 270) / 48, 0, 1) * near(t, 0.6, 0.12)
        self.body([(0.14, 0.92), (0.118, 0.975), (0.128, 1.05), (0.158, 1.14), (0.168, 1.2), (0.17, 1.235), (0.17, 1.27), (0.145, 1.315), (0.07, 1.36), (0.052, 1.38), (0.05, 1.42)], col, fin, 0.72, 72, paint=look, wave=bust)
        for i, z in enumerate((1.0, 1.05, 1.1)):  # bows down the front, smaller towards the waist
            for s in (-1, 1): self.ball((s * (0.012 + 0.004 * i), -0.094 - 0.017 * i, z), (0.013 + 0.004 * i, 0.012, 0.011), D, trim, seg=8, alpha=GOLD)
        self.belt(0.967, 0.128, 0.74, 0.0095)

    def pearls(self, z, r, deep, size, n=18, drop=0.02, col='#fbf6ee'):
        for i in range(n):
            a = 360 * i / n
            x, y = around(a)
            self.gem((x * r, y * r * deep - 0.0, z - drop * math.cos(math.radians(a))), size, col, CHINA, 6)


def near(v, c, w):
    return math.exp(-((v - c) / w) ** 2)


def eyes(a, z, at=24, wide=12, tall=0.018, up=0.022, slant=0.0):
    """Whether (a, z) on a mask is in one of the holes to look through."""
    s = (abs(a) - at) / wide
    return s * s + ((z - up - slant * (abs(a) - at) / wide) / tall) ** 2 < 1


# ---------------------------------------------------------------- who's who

def Bauta():
    """Violet: tricorne, white mask with the big square jaw, long cape."""
    g = Guest('Bauta')
    V, DEEP = '#7d3f9e', '#4a2168'
    g.legs(DEEP, VELVET, '#f1ebe0', BLACK)
    g.coat(V, finish(0.3), GILT, '#e9ddc4', SATIN)
    g.collar()
    g.cape('#3a1d55', VELVET, '#b06ad0', hem=0.24, trim=GILT)
    for n, s in SIDES: g.arm(n, s, V, finish(0.3), '#f1ebe0', SATIN, cuff=('#e9ddc4', SATIN))
    g.aim(V, finish(0.3), '#f1ebe0', SATIN, cuff=('#e9ddc4', SATIN))
    g.skull('#c98f6b')

    def bump(a, z):
        jaw = 0.062 * ramp(-0.03, -0.15, z) * (1 - 0.35 * ramp(18, 60, abs(a)))
        return jaw + 0.034 * near(a, 0, 9) * ramp(0.05, -0.02, z) * ramp(-0.05, -0.03, z) + 0.011 * near(z, 0.05, 0.012) - 0.012 * near(abs(a), 24, 10) * near(z, 0.022, 0.02)
    g.mask('#fbf7ee', CHINA, 0.11, lambda a: -0.165 + 0.05 * ramp(30, 80, abs(a)), bump,
           lambda a, z: ('#0b0910', finish(0.7)) if eyes(a, z) else (GILT, GOLD) if z > 0.097 or abs(a) > 78 else ('#cdbfae', CHINA) if near(z, -0.07, 0.006) > 0.6 and abs(a) < 20 else None)
    # A dark hood under the hat.
    g.ball(HEAD + Vector((0, 0.022, 0.012)), (0.135, 0.135, 0.165), D, '#2a1440', seg=22, alpha=VELVET, paint=None)
    tricorne(g, '#1b1424', finish(0.25), GILT)
    g.feather(HEAD + Vector((0.13, 0.05, 0.16)), (0.35, 0.75, 0.55), 0.3, 0.045, '#fff8ea', '#e8d8f4', 0.6)
    return g


def tricorne(g, col, fin, trim, tilt=-9):
    g.part = 'Head'
    top = HEAD + Vector((0, 0.012, 0.105))
    turned = at(top, (tilt, 0, 0))

    def brim(u, v):
        a = 360 * u
        corner = 0.5 + 0.5 * math.cos(math.radians(a * 3))   # 1 at the front and at both back corners
        r0, r1 = 0.118, 0.185 + 0.115 * corner ** 1.5
        r = r0 + (r1 - r0) * v
        lift = 0.125 * (1 - corner) ** 0.9 * v ** 1.3 + 0.012 * v
        x, y = around(a)
        r -= 0.035 * (1 - corner) * v
        return turned @ Vector((x * r, y * r * 1.06, lift))
    g.cloth(brim, 72, 7, D, col, 0.011, closed=True, alpha=fin)
    edge = [brim(i / 72, 1.0) for i in range(73)]
    g.tube(edge, 0.0085, D, trim, seg=6, caps=False, alpha=GOLD)
    g.lathe([(0.122, -0.01), (0.122, 0.05), (0.112, 0.095), (0.08, 0.122), (0.0, 0.13)], D, col, m_at(turned), seg=26, rot=(tilt, 0, 0), alpha=fin)
    return turned


def m_at(m):
    return tuple(m.to_translation())


def Medico():
    """Green: the plague doctor, with a beak and a broad flat hat."""
    g = Guest('Medico')
    G, DEEP = '#1f9a66', '#0c4a35'
    g.legs(DEEP, WOOL, '#d9cfb8', '#2a1a10')
    g.coat(G, finish(0.22), GILT, '#0c4a35', SATIN, hem=0.34, flare=0.33)
    g.cape('#0f5a40', finish(0.18), '#46c890', hem=0.74, spread=150, wide=0.32, trim=GILT, folds=9)
    g.part = 'Torso'
    g.frill((0, 0.0, 1.35), (0, 0, 1), 0.065, 0.105, 0.03, '#0c4a35', 8, finish(0.2))
    for n, s in SIDES: g.arm(n, s, G, finish(0.22), '#3a2415', LEATHER, cuff=(DEEP, VELVET), lace=False)
    g.aim(G, finish(0.22), '#3a2415', LEATHER, cuff=(DEEP, VELVET), lace=False)
    # A cane with a gold knob, in the left hand.
    g.part = 'ArmL'
    w = Vector(JOINTS['ShoulderL']) + Vector((0.055, -0.21, -0.5))
    g.tube([w + Vector((0, 0.03, 0.14)), w + Vector((0.01, -0.05, -0.72))], 0.013, D, '#3a2010', seg=8, alpha=finish(0.7))
    g.gem(w + Vector((0, 0.032, 0.155)), 0.034, seg=12)
    g.skull('#8d5a3b')
    BONE = '#efe2c4'
    g.ball(HEAD + Vector((0, 0.02, 0.0)), (0.134, 0.136, 0.172), D, '#0c3a2a', seg=22, alpha=finish(0.2))
    g.mask(BONE, finish(0.6), 0.1, lambda a: -0.13 + 0.09 * ramp(15, 80, abs(a)), lambda a, z: 0.045 * near(a, 0, 26) * near(z, -0.02, 0.06) - 0.006 * near(abs(a), 27, 11) * near(z, 0.03, 0.024),
           lambda a, z: ('#5b3a1e', LEATHER) if z > 0.088 or abs(a) > 78 or near(a, 0, 1.6) > 0.6 and z > 0.03 else None)
    b = HEAD + Vector((0, -0.12, -0.015))
    g.tube([b + Vector((0, 0.05, 0.0)), b + Vector((0, -0.05, 0.0)), b + Vector((0, -0.16, -0.035)), b + Vector((0, -0.265, -0.105)), b + Vector((0, -0.325, -0.175))], [0.074, 0.062, 0.043, 0.024, 0.006], D, BONE, seg=16, alpha=finish(0.6), smooth_path=4,
           paint=lambda p: ('#5b3a1e', LEATHER) if p.z > b.z + 0.03 - 0.62 * max(0, b.y - 0.02 - p.y) ** 1.35 and abs(p.x) < 0.011 else None)
    for t, r in ((0.045, 0.0655), (0.165, 0.0445)): g.hoop(b + Vector((0, -t, -0.25 * max(0, t - 0.05))), (0, -1, -0.35 * t / 0.16), r, 0.006, '#c99a3e')
    for s in (-1, 1):  # round glasses
        x, y = around(s * 27)
        p = HEAD + Vector((x * 0.13, y * 0.146, 0.034)); d = Vector((x, y, 0.05))
        g.hoop(p, d, 0.034, 0.0085)
        g.ball(p - d * 0.006, (0.031, 0.031, 0.031), D, '#0c1512', seg=12, alpha=finish(0.95))
    # The hat.
    g.part = 'Head'
    q = HEAD + Vector((0, 0.03, 0.098))
    g.lathe([(0.12, -0.012), (0.24, -0.004), (0.295, 0.012), (0.3, 0.022), (0.24, 0.008), (0.135, 0.012), (0.128, 0.09), (0.12, 0.13), (0.1, 0.142), (0.0, 0.144)], D, '#152019', tuple(q), seg=40, rot=(-12, 0, 0), alpha=finish(0.3), smooth=50)
    g.lathe([(0.134, 0.012), (0.137, 0.014), (0.135, 0.048), (0.13, 0.05)], D, GILT, tuple(q), seg=32, rot=(-12, 0, 0), alpha=GOLD, caps=False)
    g.feather(q + Vector((-0.12, 0.02, 0.05)), (-0.35, 0.8, 0.5), 0.3, 0.042, '#8fe0b4', '#2aa574', 0.55)
    return g


def Colombina():
    """Gold: a lady in a marigold gown, a small gilt mask and three plumes in dark hair."""
    g = Guest('Colombina')
    A, PALE, SK = '#f0a51e', '#fff0cc', '#9a6244'
    star = ('#ffd772', SATIN)
    g.gown(A, SATIN, PALE, SATIN, GILT, pattern=star)
    g.bodice(A, SATIN, SK, GILT, PALE, SATIN, pattern=star)
    for n, s in SIDES: g.arm(n, s, A, SATIN, '#fff6e2', SATIN, puff=0.092, bare=SK, bend=(0.075, -0.03, -0.22, -0.035, -0.17, -0.12))
    g.aim(A, SATIN, '#fff6e2', SATIN, bare=SK, puff=0.092)
    g.part = 'ArmL'  # a fan
    w = Vector(JOINTS['ShoulderL']) + Vector((0.035, -0.3, -0.385))
    for i in range(9):
        a = math.radians(-64 + 16 * i)
        up = Vector((math.sin(a), -0.35 * math.cos(a), math.cos(a)))
        side = Vector((math.cos(a), 0, -math.sin(a)))
        z = 0.008 * (i % 2)
        g.cloth(lambda u, v, up=up, side=side, z=z: w + up * (0.03 + 0.205 * v) + side * (u - 0.5) * (0.012 + 0.062 * v) + Vector((0, -z, 0)), 2, 5, D, '#fff0cc' if i % 2 else A, 0.005, alpha=SATIN,
                paint=lambda p: (GILT, GOLD) if (p - w).length > 0.215 else None)
    g.part = 'Torso'
    g.pearls(1.35, 0.085, 0.95, 0.0125, 20, 0.028)
    g.skull(SK)
    lady(g, SK, '#a3303c')
    g.mask('#f3c75a', GOLD, lambda a: 0.066 + 0.03 * ramp(15, 70, abs(a)) + 0.014 * near(a, 0, 8), lambda a: -0.022 - 0.022 * near(abs(a), 26, 16) + 0.03 * ramp(48, 84, abs(a)),
           lambda a, z: 0.012 + 0.022 * near(a, 0, 8) * ramp(0.04, -0.02, z), lambda a, z: ('#0b0910', finish(0.7)) if eyes(a, z, 25, 12.5, 0.017, 0.02, 0.008) else (PALE, CHINA) if eyes(a, z, 25, 17, 0.027, 0.02, 0.008) else None, across=44, down=16)
    hair(g, '#2a1712', finish(0.55))
    for x, col, tip, L in ((-0.02, '#fff6e2', '#ffe0a0', 0.36), (0.05, '#ffc64a', '#f09a12', 0.33), (-0.09, '#ffc64a', '#f09a12', 0.31)):
        g.feather(HEAD + Vector((x - 0.02, 0.06, 0.17)), (x * 3.2, 0.42, 1.0), L, 0.055, col, tip, 0.62, side=(1, 0, -x * 2))
    g.gem(HEAD + Vector((-0.02, -0.045, 0.205)), 0.027, seg=12)
    for s in (-1, 1): g.gem(HEAD + Vector((s * 0.122, -0.02, -0.07)), 0.016)
    return g


def lady(g, skin, lips):
    g.part = 'Head'
    g.ball(HEAD + Vector((0, -0.118, -0.082)), (0.03, 0.014, 0.0125), D, lips, seg=10, alpha=finish(0.7))
    g.ball(HEAD + Vector((0, -0.136, -0.035)), (0.017, 0.02, 0.022), D, skin, seg=8, alpha=SKIN)


def hair(g, col, fin):
    """Put up high, with a roll on either side and two locks over the shoulders."""
    g.part = 'Head'
    c = lambda x, y, z: HEAD + Vector((x, y, z))
    g.blob([(c(0, 0.035, 0.03), (0.137, 0.128, 0.155)), (c(0, 0.055, 0.15), (0.112, 0.1, 0.085)), (c(0, 0.07, 0.215), (0.075, 0.07, 0.05)), (c(0, -0.045, 0.125), (0.112, 0.1, 0.06)), (c(0, 0.0, 0.1), (0.132, 0.134, 0.07))], D, col, 0.016, 3, 900, alpha=fin)
    for s in (-1, 1):
        g.tube([c(s * 0.115, -0.06, 0.055), c(s * 0.142, 0.01, 0.06), c(s * 0.128, 0.08, 0.055)], [0.026, 0.034, 0.028], D, col, seg=10, alpha=fin, smooth_path=3)
        lock = [c(s * (0.12 + 0.018 * math.cos(t * 1.9)), 0.05 + 0.018 * math.sin(t * 1.9), -0.03 - 0.028 * t) for t in range(8)]
        g.tube(lock, [0.02 - 0.0012 * t for t in range(8)], D, col, seg=7, alpha=fin, smooth_path=2)


def Arlecchino():
    """Silver and black diamonds, and a cap with three bells."""
    g = Guest('Arlecchino')
    A, B = '#c3cad8', '#2b2e3b'

    body = [(0.15, 0.89), (0.142, 0.97), (0.162, 1.08), (0.19, 1.2), (0.194, 1.27), (0.16, 1.33), (0.075, 1.375), (0.055, 1.38)]

    def torso(u, v):
        z = 0.89 + (1.345 - 0.89) * v
        r = float(np.interp(z, [p[1] for p in body], [p[0] for p in body]))
        x, y = around(360 * u)
        return Vector((x * r, y * r * 0.68, z))
    g.legs(A, SATIN, B, '#1a1a22')
    g.part = 'Torso'
    g.harlequin(torso, 20, 6, D, (A, SATIN), (B, finish(0.4)))
    g.part = 'Skirt'
    # A short tunic that ends in points, each with a bell.
    pts = 10

    def tunic(u, v):
        a = 360 * u
        x, y = around(a)
        r = 0.148 + 0.125 * v ** 0.8
        long = 0.25 + 0.13 * abs(math.cos(math.radians(a) * pts / 2))
        return Vector((x * r, y * r * 0.84, 0.97 - long * v))
    g.cloth(tunic, 60, 7, D, A, 0.012, closed=True, alpha=SATIN, least=60, tint=lambda u, v: (B, finish(0.4)) if int((u * 360 + 18) / 36) % 2 else (A, SATIN))
    for i in range(pts):
        x, y = around(360 * i / pts)
        g.gem((x * 0.278, y * 0.278 * 0.84, 0.575), 0.02)
    g.part = 'Torso'
    g.belt(0.965, 0.148, 0.7, 0.015)
    for k in range(2):  # a big ruff, half of it black
        g.frill((0, 0.0, 1.335 + 0.022 * k), (0, 0, 1), 0.07, 0.2 - 0.035 * k, 0.03, '#f4f1ea' if k else B, 10)
    for n, s in SIDES: g.arm(n, s, A if s > 0 else B, SATIN, '#f4f1ea', SATIN, cuff=(B if s > 0 else A, SATIN))
    g.aim(B, SATIN, '#f4f1ea', SATIN, cuff=(A, SATIN))
    SK = '#e3b190'
    g.skull(SK)
    lady(g, SK, '#8e2f3a')
    g.mask('#16151d', finish(0.75), 0.098, lambda a: -0.03 - 0.02 * near(abs(a), 30, 18) - 0.02 * near(a, 0, 12), lambda a, z: 0.012 + 0.03 * near(a, 0, 10) * ramp(0.05, -0.02, z) + 0.016 * near(z, 0.058 + 0.012 * near(abs(a), 40, 16), 0.013),
           lambda a, z: ('#f4f1ea', CHINA) if eyes(a, z, 25, 12, 0.018, 0.018) and not eyes(a, z, 24, 5, 0.012, 0.016) else ('#050508', finish(0.9)) if eyes(a, z, 24, 5, 0.012, 0.016) else (GILT, GOLD) if near(z, 0.075, 0.004) > 0.5 else None, across=44, down=18)
    g.part = 'Head'
    g.ball(HEAD + Vector((0, 0.012, 0.062)), (0.137, 0.147, 0.125), D, A, seg=28, alpha=SATIN, paint=lambda p: (B, finish(0.4)) if p.x > 0 else None)
    g.ball(HEAD + Vector((0, 0.026, 0.0)), (0.13, 0.126, 0.16), D, A, seg=22, alpha=SATIN, paint=lambda p: (B, finish(0.4)) if p.x > 0 else None)
    for s, col in ((1, B), (-1, A)):
        p = [HEAD + Vector(v) for v in ((s * 0.03, 0.03, 0.12), (s * 0.13, 0.03, 0.215), (s * 0.245, 0.025, 0.2), (s * 0.29, 0.015, 0.1))]
        g.tube(p, [0.098, 0.068, 0.042, 0.014], D, col, seg=14, alpha=SATIN, smooth_path=5)
        g.gem(p[-1] + Vector((s * 0.004, -0.002, -0.022)), 0.031, seg=12)
    p = [HEAD + Vector(v) for v in ((0, 0.06, 0.12), (0, 0.13, 0.225), (0, 0.24, 0.215), (0, 0.29, 0.12))]
    g.tube(p, [0.095, 0.068, 0.042, 0.014], D, '#f4f1ea', seg=14, alpha=SATIN, smooth_path=5)
    g.gem(p[-1] + Vector((0, 0.004, -0.022)), 0.031, seg=12)
    g.hoop(HEAD + Vector((0, 0.008, 0.092)), (0, -0.1, 1), 0.143, 0.011)
    return g


def Cigna():
    """Ivory: a lady as a swan, in white and rose with a powdered wig."""
    g = Guest('Cigna')
    I, ROSE, SK = '#f4ecdc', '#e8b7ae', '#f0c8ab'
    ROSEGOLD = '#e0a27a'
    dots = ('#e8cbb4', SATIN)
    g.gown(I, SATIN, ROSE, SATIN, ROSEGOLD, pattern=dots)
    g.bodice(I, SATIN, SK, ROSEGOLD, ROSE, SATIN, pattern=dots)
    for n, s in SIDES: g.arm(n, s, I, SATIN, '#fffaf0', SATIN, puff=0.088, bare=SK, bend=(0.075, -0.03, -0.22, -0.05, -0.17, -0.11))
    g.aim(I, SATIN, '#fffaf0', SATIN, bare=SK, puff=0.088)
    # A feathered wrap over the shoulders.
    g.part = 'Torso'
    for i in range(15):
        a = 62 + 236 * i / 14
        x, y = around(a)
        k = math.sin(math.radians((a - 62) / 236 * 180))
        g.feather((x * 0.13, y * 0.1 + 0.01, 1.305), (x * 1.0, y * 1.0, -0.42 - 0.1 * (i % 2)), 0.17 + 0.05 * k, 0.045, '#ffffff', '#ecd9d0', 0.3)
    g.pearls(1.345, 0.088, 0.95, 0.011, 20, 0.03)
    g.skull(SK)
    lady(g, SK, '#c0525c')
    g.mask('#fffaf1', CHINA, lambda a: 0.07 + 0.05 * ramp(20, 75, abs(a)), lambda a: -0.015 - 0.02 * near(abs(a), 26, 14) + 0.04 * ramp(45, 84, abs(a)), lambda a, z: 0.012 + 0.012 * near(a, 0, 9),
           lambda a, z: ('#0b0910', finish(0.7)) if eyes(a, z, 25, 12.5, 0.016, 0.022, 0.012) else (ROSEGOLD, GOLD) if eyes(a, z, 25, 16, 0.023, 0.022, 0.012) or z > 0.06 + 0.05 * ramp(20, 75, abs(a)) else None, across=44, down=16)
    b = HEAD + Vector((0, -0.14, 0.005))
    g.tube([b + Vector((0, 0.03, 0.012)), b + Vector((0, -0.03, 0.0)), b + Vector((0, -0.075, -0.03))], [0.027, 0.021, 0.006], D, '#f09a3a', seg=10, alpha=finish(0.8), smooth_path=3)
    # The wig: tall, with rolls up both sides.
    W, FW = '#f3ece6', finish(0.3)
    g.part = 'Head'
    c = lambda x, y, z: HEAD + Vector((x, y, z))
    g.blob([(c(0, 0.035, 0.04), (0.14, 0.13, 0.16)), (c(0, 0.045, 0.18), (0.128, 0.115, 0.11)), (c(0, 0.05, 0.27), (0.105, 0.1, 0.075)), (c(0, -0.045, 0.135), (0.118, 0.1, 0.075)), (c(0, 0.0, 0.1), (0.135, 0.135, 0.08))], D, W, 0.018, 3, 900, alpha=FW)
    for s in (-1, 1):
        for i in range(3):
            z, x = 0.025 + 0.066 * i, 0.142 - 0.006 * i
            g.tube([c(s * x, -0.055, z), c(s * (x + 0.012), 0.02, z + 0.006), c(s * x, 0.095, z)], [0.024, 0.031, 0.026], D, W, seg=9, alpha=FW, smooth_path=3)
        lock = [c(s * (0.125 + 0.02 * math.cos(t * 1.9)), 0.06 + 0.02 * math.sin(t * 1.9), -0.03 - 0.03 * t) for t in range(9)]
        g.tube(lock, [0.021 - 0.0012 * t for t in range(9)], D, W, seg=7, alpha=FW, smooth_path=2)
    for i in range(9):  # a little crown
        a = -72 + 18 * i
        x, y = around(a)
        p = c(x * 0.122, 0.03 + y * 0.122, 0.205)
        g.tube([p, p + Vector((x * 0.015, y * 0.015, 0.055 + 0.022 * math.cos(math.radians(a))))], [0.011, 0.004], D, ROSEGOLD, seg=6, alpha=GOLD)
        g.gem(p + Vector((x * 0.017, y * 0.017, 0.062 + 0.022 * math.cos(math.radians(a)))), 0.0105, '#fff6f0', CHINA)
    g.ring(tuple(c(0, 0.03, 0.203)), 0.122, 0.009, D, ROSEGOLD, seg=26, sides=6, alpha=GOLD)
    for x, y, z, r in ((0.09, -0.02, 0.265, 0.03), (0.055, -0.055, 0.29, 0.026), (0.1, 0.045, 0.285, 0.026)):
        g.ball(c(x, y, z), (r, r, r), D, '#eeb4ae', seg=10, alpha=finish(0.3))
    return g


LOOKS = [Bauta, Medico, Colombina, Arlecchino, Cigna]  # guest i wears number i % 5; BallGuest.cs has the same list


def finished(f, fine=1.0):
    """One guest, complete. fine: how closely it will be looked at."""
    import base
    global FINE
    base.FINE = FINE = fine
    g = f()
    base.FINE = FINE = 1.0
    for (part, _), b in g.bins.items():  # big heads: from up there, the mask is what matters
        if part == 'Head':
            n = Vector(JOINTS['Neck'])
            b['v'] = [tuple(n + (Vector(v) - n) * 1.17) for v in b['v']]
    g.shade_corners(skip=('Aim',), rays=48 if fine > 1 else 32)
    return g
