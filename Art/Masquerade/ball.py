"""The ballroom and everything that stands still in it. Written in the game's own floor plan: x to the right, y away from the
camera (Unity's z), z up. Things look towards the camera (-y). `Room.on` puts that where Blender's axes want it.
"""
from base import *

WINDOWS = (-10.6, -3.0, 4.3, 10.7)          # middles, along the back wall
PILASTERS = (-8.9, -4.75, -1.25, 2.45, 6.35)
SCONCES = (-8.9, -1.25, 2.45, 6.35)         # BallView.cs has the flames
CHANDELIERS = ((-7.0, 0.0), (0.0, 0.0), (7.0, 0.0))  # Masked.cginc has them too
WIN_W, SILL, SPRING = 0.85, 0.95, 3.1       # half the width of a window, where it starts, where its arch does
DOOR_W, DOOR_H = 1.1, 1.95
TOP = 8.0
WINE, WALNUT, IVORY, OLD_GOLD, DRAPE = '#6a1f33', '#43261a', '#d9cdb8', '#d8a548', '#8f6d2a'


class Room(Model):
    def __init__(self, name='Ball'):
        super().__init__(name)
        self.home = turn(0, 0, 180)
        self.on()

    def on(self, m=None):
        self.place = self.home @ (m if m is not None else Matrix.Identity(4))

    # ---- shapes

    def tile(self, corners, mat, col, h=0.0, angle=0.0, shift=(0, 0), cuts=0, **k):
        """A flat piece of floor, corners anticlockwise from above, with its texture turned by `angle`."""
        size = kit.MATERIALS[mat][1] or 1.0
        bm = bmesh.new()
        lay = bm.loops.layers.uv.new('uv')
        f = bm.faces.new([bm.verts.new((x, y, h)) for x, y in corners])
        c, s = math.cos(math.radians(angle)), math.sin(math.radians(angle))
        for l in f.loops:
            x, y = l.vert.co.x, l.vert.co.y
            l[lay].uv = ((x * c - y * s) / size + shift[0], (x * s + y * c) / size + shift[1])
        self.add(bm, mat, col, None, smooth=1, uv='own', **k)

    def rect(self, x0, y0, x1, y1, mat, col, h=0.0, **k):
        self.tile([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], mat, col, h, **k)

    def annulus(self, r0, r1, mat, col, h, seg=96):
        for i in range(seg):
            a, b = 2 * math.pi * i / seg, 2 * math.pi * (i + 1) / seg
            p = lambda r, t: (math.cos(t) * r, math.sin(t) * r)
            self.tile([p(r0, a), p(r1, a), p(r1, b), p(r0, b)] if r0 > 0 else [(0, 0), p(r1, a), p(r1, b)], mat, col, h, angle=-math.degrees(a) if mat == 'Wood' else 0)

    # ---- the floor

    def floor(self):
        self.part = 'Floor'
        W, H, r = HALF_W, HALF_D, np.random.default_rng(3)
        dark, light, mid, maple = '#4a2a1a', '#9a6238', '#7c4a29', '#c9935a'
        edge = 0.62
        # A dark border with a brass line on either side of a lighter one.
        for x0, y0, x1, y1, a in ((-W, -H, W, -H + edge, 90), (-W, H - edge, W, H, 90), (-W, -H + edge, -W + edge, H - edge, 0), (W - edge, -H + edge, W, H - edge, 0)):
            self.rect(x0, y0, x1, y1, 'Wood', dark, angle=a)
        for d, wide, mat, col, h in ((0.13, 0.03, 'Gold', OLD_GOLD, 0.002), (0.22, 0.16, 'Wood', maple, 0.002), (0.44, 0.03, 'Gold', OLD_GOLD, 0.002)):
            x, y = W - d, H - d
            for q in ((-x, -y, x, -y + wide), (-x, y - wide, x, y)): self.rect(*q, mat, col, h, angle=90)
            for q in ((-x, -y + wide, -x + wide, y - wide), (x - wide, -y + wide, x, y - wide)): self.rect(*q, mat, col, h)
        # Herringbone in panels, each turned the other way from its neighbours.
        nx, ny = 14, 7
        w, d = 2 * (W - edge) / nx, 2 * (H - edge) / ny
        for i in range(nx):
            for j in range(ny):
                x, y = -W + edge + i * w, -H + edge + j * d
                k = 1 + r.uniform(-0.07, 0.07)
                self.rect(x, y, x + w, y + d, 'Wood', shade(dark, 1.15), angle=0)
                self.rect(x + 0.05, y + 0.05, x + w - 0.05, y + d - 0.05, 'Parquet', shade(light if (i + j) % 2 else mid, k), 0.002, angle=45 if (i + j) % 2 else -45, shift=(r.random(), r.random()))
        for i in range(1, nx):
            for j in range(1, ny):
                x, y, s = -W + edge + i * w, -H + edge + j * d, 0.17
                if math.hypot(x, y) < 3.1: continue
                self.tile([(x, y - s), (x + s, y), (x, y + s), (x - s, y)], 'Wood', maple, 0.004)
                s = 0.075
                self.tile([(x, y - s), (x + s, y), (x, y + s), (x - s, y)], 'Gold', OLD_GOLD, 0.006)
        # The star in the middle.
        self.annulus(0, 2.95, 'Wood', dark, 0.006)
        for a, b, mat, col in ((2.86, 2.92, 'Gold', OLD_GOLD), (2.5, 2.8, 'Wood', maple), (2.4, 2.44, 'Gold', OLD_GOLD)): self.annulus(a, b, mat, col, 0.008)
        for i in range(32):  # little diamonds in the ring
            a = 2 * math.pi * (i + 0.5) / 32
            c, s, q = math.cos(a), math.sin(a), 2.65
            self.tile([(c * (q - 0.11), s * (q - 0.11)), (c * q + s * 0.16, s * q - c * 0.16), (c * (q + 0.11), s * (q + 0.11)), (c * q - s * 0.16, s * q + c * 0.16)], 'Wood', '#5a2f1c' if i % 2 else '#2c1a12', 0.010)
        for n, off, tip, inner, h, a_, b_ in ((8, 22.5, 1.75, 0.8, 0.010, '#8f5a30', '#5e3720'), (8, 0, 2.3, 0.72, 0.012, '#f0c58a', '#a86a35')):
            for i in range(n):
                a = math.radians(off + 360 * i / n)
                p = lambda r, t: (math.cos(t) * r, math.sin(t) * r)
                self.tile([(0, 0), p(inner, a - math.pi / n), p(tip, a)], 'Wood', a_, h, angle=-math.degrees(a))
                self.tile([(0, 0), p(tip, a), p(inner, a + math.pi / n)], 'Wood', b_, h, angle=-math.degrees(a))
        self.annulus(0, 0.3, 'Gold', OLD_GOLD, 0.014, 32)
        self.annulus(0, 0.24, 'Wood', dark, 0.016, 32)

    def steps(self):
        """The dance floor is raised: two steps go down towards the camera, with roses along them."""
        self.part = 'Room'
        W, H = HALF_W, HALF_D
        self.box((0, -H - 0.05, -0.05), (2 * W + 0.9, 0.12, 0.1), 'Gold', OLD_GOLD, 0.025, 2)
        for i in range(2):
            y = -H - 0.02 - 0.62 * i
            self.box((0, y - 0.36, -0.17 - 0.17 * i), (2 * W + 0.9, 0.72, 0.17), 'Marble', '#b9aa96', 0.03, 2)
        self.on(at((0, 0, 0)))
        self.tile([(-24, -20), (24, -20), (24, -7.4), (-24, -7.4)], 'Tiles', '#6e5a52', -0.36, angle=45)
        for s in (-1, 1):  # what's beside the walls, for wide windows
            x0, x1 = (12.4, 24) if s > 0 else (-24, -12.4)
            self.rect(x0, -7.4, x1, 9, 'Stone', '#1d1518', -0.36)
        for s in (-1, 1):  # troughs for the roses
            x = s * 7.55
            self.box((x, -H - 0.35, -0.05), (8.2, 0.36, 0.2), 'Marble', '#e6dccb', 0.02, 2)
            self.box((x, -H - 0.35, 0.05), (8.26, 0.42, 0.03), 'Gold', OLD_GOLD, 0.01, 1)
            for e in (-1, 1): self.box((x + e * 4.1, -H - 0.35, -0.02), (0.2, 0.46, 0.26), 'Marble', '#efe6d6', 0.02, 2)

    # ---- walls

    def band(self, length, h0, h1, mat, col, out=0.0, holes=(), **k):
        """A strip of wall from h0 to h1 along x, `out` in front of the wall, with rectangles left out: (x0, x1)."""
        x = -length / 2
        for a, b in sorted(holes) + [(length / 2, length / 2)]:
            if a > x: self.quad([(x, -out, h0), (a, -out, h0), (a, -out, h1), (x, -out, h1)], mat, col, **k)
            x = max(x, b)

    def rail(self, length, h, tall, out, mat, col, holes=(), bevel=0.012):
        x = -length / 2
        for a, b in sorted(holes) + [(length / 2, length / 2)]:
            if a - x > 0.02: self.box(((x + a) / 2, -out / 2, h), (a - x, out, tall), mat, col, min(bevel, tall / 3), 2)
            x = max(x, b)

    def arch(self, x, half, spring, top, mat, col, out=0.0, seg=18):
        """The wall above an arched opening."""
        pts = [(x - half * math.cos(math.pi * i / seg), spring + half * math.sin(math.pi * i / seg)) for i in range(seg + 1)]
        for (xa, za), (xb, zb) in zip(pts, pts[1:]):
            self.quad([(xa, -out, za), (xb, -out, zb), (xb, -out, top), (xa, -out, top)], mat, col)

    def arch_line(self, x, half, foot, spring, thick, mat, col, out, deep=None, seg=20):
        p = [(x - half, -out, foot)] + [(x - half * math.cos(math.pi * i / seg), -out, spring + half * math.sin(math.pi * i / seg)) for i in range(seg + 1)] + [(x + half, -out, foot)]
        self.tube(p, thick, mat, col, seg=8, flat=1.0, caps=True)

    def wall(self, length, holes, pilasters, sconces=()):
        """holes: (middle, half width, foot, spring) of every arched opening. The wall itself is at y = 0 and looks along -y."""
        self.part = 'Room'
        low = [(x - w, x + w) for x, w, f, s in holes if f < 0.5]
        tall = [(x - w, x + w) for x, w, f, s in holes]
        # Walnut panels up to the hip.
        self.band(length, 0, 1.0, 'Wood', WALNUT, 0.03, low)
        self.rail(length, 0.09, 0.18, 0.09, 'Wood', shade(WALNUT, 0.7), low)
        self.rail(length, 0.19, 0.025, 0.1, 'Gold', OLD_GOLD, low)
        self.rail(length, 0.98, 0.09, 0.11, 'Wood', shade(WALNUT, 1.25), low)
        self.rail(length, 1.035, 0.03, 0.125, 'Gold', OLD_GOLD, low)
        stops = sorted([-length / 2] + list(pilasters) + [x - w for x, w, f, s in holes if f < 0.5] + [x + w for x, w, f, s in holes if f < 0.5] + [length / 2])
        for a, b in zip(stops, stops[1:]):
            if any(abs((a + b) / 2 - x) < w for x, w, f, s in holes if f < 0.5) or b - a < 0.7: continue
            n = max(1, round((b - a - 0.4) / 1.1))
            step = (b - a - 0.4) / n
            for i in range(n):
                x = a + 0.2 + step * (i + 0.5)
                self.box((x, -0.045, 0.58), (step - 0.16, 0.04, 0.6), 'Wood', shade(WALNUT, 1.4), 0.015, 2)
                self.frame(x, 0.58, step - 0.3, 0.46, 0.014, 0.07)
        # Damask, with a brass line under the frieze.
        self.band(length, 1.0, 4.35, 'Damask', WINE, 0.0, tall)
        for x, w, f, s in holes:
            if f > 1.0: self.quad([(x - w, 0, 1.0), (x + w, 0, 1.0), (x + w, 0, f), (x - w, 0, f)], 'Damask', WINE)
            self.arch(x, w, s, 4.35, 'Damask', WINE)
        self.rail(length, 4.38, 0.07, 0.09, 'Gold', OLD_GOLD)
        self.rail(length, 4.62, 0.4, 0.06, 'Plaster', IVORY)
        for i in range(int(length / 0.3)): self.box((-length / 2 + 0.15 + i * 0.3, -0.12, 4.87), (0.13, 0.14, 0.09), 'Gold', shade(OLD_GOLD, 0.95), 0.0)
        self.rail(length, 4.98, 0.13, 0.3, 'Plaster', IVORY, bevel=0.03)
        self.rail(length, 5.08, 0.05, 0.36, 'Gold', OLD_GOLD)
        self.band(length, 5.0, TOP, 'Plaster', '#5a3338', 0.0)
        for x in pilasters: self.pilaster(x)
        for x in sconces: self.sconce(x)

    def frame(self, x, z, w, h, thick, out, mat='Gold', col=OLD_GOLD):
        for s in (-1, 1):
            self.box((x + s * w / 2, -out, z), (thick * 2, thick * 1.6, h + thick * 2), mat, col, thick * 0.6, 1)
            self.box((x, -out, z + s * h / 2), (w - thick * 2, thick * 1.6, thick * 2), mat, col, thick * 0.6, 1)

    def pilaster(self, x):
        M, col = 'Marble', '#cbbca4'
        self.box((x, -0.13, 0.2), (0.66, 0.26, 0.4), M, shade(col, 0.8), 0.02, 2)
        self.box((x, -0.12, 0.44), (0.58, 0.24, 0.08), 'Gold', OLD_GOLD, 0.02, 2)
        self.box((x, -0.075, 2.35), (0.46, 0.15, 3.75), M, col, 0.015, 2)
        for i in range(4): self.cyl((x - 0.165 + 0.11 * i, -0.15, 2.35), 0.036, 3.5, M, shade(col, 1.1), seg=8)
        self.box((x, -0.1, 4.12), (0.5, 0.2, 0.05), 'Gold', OLD_GOLD, 0.015, 2)
        self.lathe([(0.21, 0), (0.22, 0.03), (0.215, 0.12), (0.29, 0.22), (0.33, 0.26)], 'Gold', OLD_GOLD, (x, -0.04, 4.13), seg=16, size=(1, 0.7, 1), wave=lambda a, t: 1 + 0.08 * math.sin(a * 8) * t)
        for s in (-1, 1): self.ring((x + s * 0.24, -0.23, 4.33), 0.055, 0.024, 'Gold', OLD_GOLD, seg=14, sides=6, rot=(90, 0, 0))

    def candle(self, x, y, z, tall=0.2, r=0.02, flame=True):
        self.cyl((x, y, z + 0.012), r * 2.3, 0.024, 'Gold', OLD_GOLD, seg=12)
        self.cyl((x, y, z + 0.024 + tall / 2), r, tall, 'Paint', '#fff3d8', seg=10)
        if flame: self.lathe([(0.0, 0), (r * 0.8, 0.02), (r * 0.95, 0.04), (r * 0.5, 0.085), (0.0, 0.125)], 'Glow', '#ffc46a', (x, y, z + tall + 0.03), seg=8)

    def sconce(self, x):
        self.ball((x, -0.17, 1.95), (0.1, 0.035, 0.2), 'Gold', OLD_GOLD, seg=16)
        for s, o in ((-1, 0.24), (0, 0.34), (1, 0.24)):
            q = x + s * 0.21
            self.tube([(x, -0.18, 1.85), (x + s * 0.1, -0.2 - o * 0.5, 1.78), (q, -0.16 - o, 1.86), (q, -0.16 - o, 1.95)], 0.016, 'Gold', OLD_GOLD, seg=8, smooth_path=4)
            self.candle(q, -0.16 - o, 1.95 + (0.06 if s == 0 else 0), 0.19, 0.021)

    def window(self, x):
        w, g = WIN_W, 'Gold'
        # Splayed sides, so that it looks as thick as a palace wall.
        for s in (-1, 1):
            q = [(x + s * w, 0, SILL), (x + s * w, 0.3, SILL), (x + s * w, 0.3, SPRING), (x + s * w, 0, SPRING)]
            self.quad(q if s < 0 else q[::-1], 'Plaster', IVORY)
        self.quad([(x - w, 0, SILL), (x + w, 0, SILL), (x + w, 0.3, SILL), (x - w, 0.3, SILL)], 'Marble', '#cbbca4')
        n = 16
        for i in range(n):
            a, b = math.pi * i / n, math.pi * (i + 1) / n
            p = lambda t, y: (x - w * math.cos(t), y, SPRING + w * math.sin(t))
            self.quad([p(a, 0), p(a, 0.3), p(b, 0.3), p(b, 0)], 'Plaster', IVORY)
        self.arch_line(x, w, SILL, SPRING, 0.045, g, OLD_GOLD, 0.02)
        self.box((x, -0.1, SILL - 0.04), (2 * w + 0.3, 0.24, 0.08), 'Marble', '#d8cab2', 0.02, 2)
        for i in (-1, 0, 1): self.box((x + i * w * 0.5, 0.27, (SILL + SPRING) / 2 + 0.2), (0.035, 0.03, SPRING - SILL + 0.4 + (0.35 if i == 0 else 0.25)), 'Paint', '#e9dfcd')
        for z in (SILL + 0.55, SILL + 1.1, SILL + 1.65, SPRING): self.box((x, 0.27, z), (2 * w, 0.03, 0.035), 'Paint', '#e9dfcd')
        # The night outside: darker towards the top.
        self.part = 'Night'
        rows = 10
        for j in range(rows):
            a, b = SILL + (SPRING + w - SILL) * j / rows, SILL + (SPRING + w - SILL) * (j + 1) / rows
            k = 1 - j / rows * 0.6
            self.quad([(x - w, 0.31, a), (x + w, 0.31, a), (x + w, 0.31, b), (x - w, 0.31, b)], 'Sky', (0.16 * k, 0.26 * k, 0.56 * k))
        self.part = 'Room'
        self.drapes(x, w + 0.16, SPRING + w + 0.12, 0.06)

    def drapes(self, x, half, top, foot, col=DRAPE, tie=1.45):
        """A curtain on either side, tied back, under a gathered pelmet."""
        for s in (-1, 1):
            def place(u, v, s=s):
                z = top - (top - foot) * v
                k = ramp(0, 1, (top - z) / (top - tie)) if z > tie else 1 - 0.55 * ramp(0, 1, (tie - z) / (tie - foot))
                wide = 0.62 - 0.44 * k
                fold = 0.035 * math.sin(u * 2 * math.pi * 5 + 0.6) * (1 - 0.45 * k)
                return Vector((x + s * (half + 0.12 - wide * u), -0.17 - fold, z))
            self.cloth(place, 34, 26, 'Fabric', col, 0.0, toward=(0, -1, 0))
            self.ring((x + s * (half - 0.0), -0.17, tie), 0.095, 0.022, 'Gold', OLD_GOLD, seg=14, sides=6)
        for i in range(3):  # swags
            x0 = x - half - 0.12 + (2 * half + 0.24) * i / 3
            w = (2 * half + 0.24) / 3

            def swag(u, v):
                sag = math.sin(math.pi * u)
                return Vector((x0 + w * u, -0.25 - 0.05 * sag - 0.02 * math.sin(v * 2 * math.pi * 3), top + 0.05 - v * (0.13 + 0.33 * sag) - 0.05 * sag))
            self.cloth(swag, 12, 14, 'Fabric', shade(col, 1.15), 0.0, toward=(0, -1, 0))
        self.tube([(x - half - 0.25, -0.24, top + 0.07), (x + half + 0.25, -0.24, top + 0.07)], 0.035, 'Gold', OLD_GOLD, seg=10)
        for s in (-1, 1): self.ball((x + s * (half + 0.28), -0.24, top + 0.07), 0.07, 'Gold', OLD_GOLD, seg=12)

    def mirror(self, x):
        self.quad([(x - 0.62, -0.05, 1.35), (x + 0.62, -0.05, 1.35), (x + 0.62, -0.05, 3.55), (x - 0.62, -0.05, 3.55)], 'Silver', '#d6dbe2')
        self.fancy_frame(x, 2.45, 1.24, 2.2, 0.07, 0.07)

    def fancy_frame(self, x, z, w, h, thick, out):
        """A carved gilt frame."""
        for k, (grow, t, o) in enumerate(((0.0, thick * 0.45, out + 0.01), (thick * 1.1, thick * 0.8, out + 0.05), (thick * 2.3, thick * 0.5, out + 0.015))):
            self.frame(x, z, w + 2 * grow, h + 2 * grow, t, o, col=shade(OLD_GOLD, (1.1, 1.0, 0.8)[k]))
        g = thick * 1.1
        n, m = int((w + 2 * g) / 0.12), int((h + 2 * g) / 0.12)
        for i in range(n + 1):
            for s in (-1, 1): self.ball((x - w / 2 - g + (w + 2 * g) * i / n, -out - 0.1, z + s * (h / 2 + g)), 0.026, 'Gold', OLD_GOLD, seg=8)
        for i in range(1, m):
            for s in (-1, 1): self.ball((x + s * (w / 2 + g), -out - 0.1, z - h / 2 - g + (h + 2 * g) * i / m), 0.026, 'Gold', OLD_GOLD, seg=8)
        for sx in (-1, 1):
            for sz in (-1, 1):
                p = (x + sx * (w / 2 + g), -out - 0.09, z + sz * (h / 2 + g))
                self.ball(p, (0.11, 0.05, 0.11), 'Gold', OLD_GOLD, seg=14)
                self.ring(p, 0.12, 0.022, 'Gold', OLD_GOLD, seg=18, sides=6, rot=(90, 0, 0))
        self.lathe([(0.16, 0), (0.17, 0.03), (0.08, 0.12), (0.03, 0.2), (0, 0.22)], 'Gold', OLD_GOLD, (x, -out - 0.06, z + h / 2 + g * 1.6), seg=14, size=(1.4, 0.4, 1))

    def door(self, x):
        """An archway with a lit passage behind it."""
        w, s = DOOR_W, DOOR_H
        deep = 3.2
        for e in (-1, 1):
            q = [(x + e * w, 0, 0), (x + e * w, deep, 0), (x + e * w, deep, s + 1.2), (x + e * w, 0, s + 1.2)]
            self.quad(q if e < 0 else q[::-1], 'Damask', shade(WINE, 0.9))
            self.box((x + e * (w - 0.02), deep / 2, 0.09), (0.06, deep, 0.18), 'Wood', WALNUT, 0.01, 1)
        self.quad([(x - w, 0, 0), (x + w, 0, 0), (x + w, deep, 0), (x - w, deep, 0)], 'Parquet', '#7c4a29')
        self.quad([(x - w, deep, 0), (x + w, deep, 0), (x + w, deep, s + 1.2), (x - w, deep, s + 1.2)], 'Damask', shade(WINE, 0.7))
        self.quad([(x - w, deep, s + 1.2), (x + w, deep, s + 1.2), (x + w, 0, s + 1.2), (x - w, 0, s + 1.2)], 'Plaster', IVORY)
        self.arch_line(x, w + 0.06, 0, s, 0.075, 'Gold', OLD_GOLD, 0.05)
        self.arch_line(x, w + 0.2, 0, s, 0.05, 'Gold', shade(OLD_GOLD, 0.8), 0.03)
        self.ball((x, -0.08, s + w + 0.12), (0.17, 0.08, 0.2), 'Gold', OLD_GOLD, seg=14)
        for e in (-1, 1): self.box((x + e * (w + 0.13), -0.08, 0.14), (0.34, 0.2, 0.28), 'Marble', '#cbbca4', 0.02, 2)

    def walls(self):
        W, H = HALF_W, HALF_D
        self.on(move(0, H, 0))
        self.wall(2 * W, [(x, WIN_W, SILL, SPRING) for x in WINDOWS], PILASTERS, SCONCES)
        for x in WINDOWS: self.window(x)
        for s in (-1, 1):
            # Along a side wall x runs towards the back on the left, and towards the camera on the right.
            self.on(at((s * W, -0.4, 0), (0, 0, -90 * s), (1, 1, 0.997)))  # a touch lower, so that nothing lies in the same plane at the corners
            f = lambda y: -s * (y + 0.4)
            self.wall(2 * H + 0.8, [(f(DOOR), DOOR_W, 0.0, DOOR_H)], [f(y) for y in (-5.6, -1.75, 3.75, 6.2)])
            self.door(f(DOOR))
            for y in (-3.7, 4.97): self.mirror(f(y))
            # A great column where the wall ends.
            self.on(at((s * (W + 0.5), -H - 0.75, -0.36)))
            self.box((0, 0, 0.3), (1.15, 1.15, 0.6), 'Marble', '#b9aa96', 0.04, 2)
            self.lathe([(0.5, 0.6), (0.52, 0.68), (0.46, 0.76), (0.44, 0.84), (0.41, 0.95), (0.36, TOP + 0.4)], 'Marble', '#cbbca4', seg=36, caps=False, wave=lambda a, t: 1 + (0.02 * math.cos(a * 18) if t > 0.7 else 0))
            self.ring((0, 0, 0.8), 0.46, 0.035, 'Gold', OLD_GOLD, seg=36)
        self.on()

    # ---- what the errands are about

    def table(self):
        self.part = 'Props'
        self.on(move(*PUNCH, 0))
        folds = lambda a, t: 1 + 0.045 * math.sin(a * 14) * (1 - t) ** 0.8
        self.lathe([(0.95, 0.01), (0.94, 0.12), (0.92, 0.3), (0.9, 0.5), (0.885, 0.7), (0.87, 0.82), (0.83, 0.852), (0.0, 0.856)], 'Fabric', '#e9dfca', seg=112, wave=folds, caps=False)
        self.lathe([(0.965, 0.0), (0.96, 0.07)], 'Fabric', OLD_GOLD, seg=112, wave=lambda a, t: 1 + 0.045 * math.sin(a * 14), caps=False)

        def swag(u, v):  # a green cloth over it, with points
            a = 2 * math.pi * u
            long = 0.13 + 0.17 * abs(math.cos(a * 4))
            r = 0.0 + 0.885 * min(1, v / 0.55)
            down = max(0, (v - 0.55) / 0.45)
            r += 0.045 * down
            return Vector((math.cos(a) * r, math.sin(a) * r, 0.864 - long * down))
        self.cloth(swag, 96, 14, 'Fabric', '#2c5e55', 0, closed=True)
        self.ring((0, 0, 0.866), 0.7, 0.01, 'Gold', OLD_GOLD, seg=48, sides=5)
        # The bowl: silver, on a foot. What's in it and round it is in Flowers().
        self.lathe([(0.2, 0.866), (0.205, 0.885), (0.09, 0.92), (0.085, 0.95), (0.2, 0.985), (0.31, 1.07), (0.35, 1.17), (0.36, 1.23), (0.385, 1.25), (0.375, 1.262), (0.345, 1.24), (0.335, 1.18)], 'Silver', '#e8ecf2', seg=48, wave=lambda a, t: 1 + 0.02 * math.cos(a * 16) * (0.4 < t < 0.85), caps=False)
        self.lathe([(0.342, 1.2), (0.0, 1.205)], 'Lacquer', '#e2456f', seg=40, caps=False)
        self.on()

    def glasses(self):
        """Orange in the punch, a ladle, and glasses with a little in each."""
        for i in range(5):
            a = i * 2.4
            self.ring((math.cos(a) * 0.05 * (i + 1), math.sin(a) * 0.05 * (i + 1), 1.212), 0.035, 0.012, 'Paint', '#ffb03a', seg=12, sides=5)
        self.tube([(0.1, 0.05, 1.18), (0.25, 0.1, 1.3), (0.4, 0.16, 1.43), (0.45, 0.18, 1.4)], 0.012, 'Silver', '#e8ecf2', seg=7, smooth_path=4)
        for i in range(12):
            a = math.radians(15 + 30 * i)
            q, r = 0.57 + 0.05 * (i % 2), (math.cos(a), math.sin(a))
            c = (r[0] * q, r[1] * q, 0.866)
            self.lathe([(0.04, 0.0), (0.01, 0.012), (0.009, 0.07)], 'Silver', '#e8ecf2', c, seg=12)
            self.lathe([(0.009, 0.07), (0.05, 0.1), (0.06, 0.15)], 'Silver', '#f4f7fb', c, seg=14, caps=False)
            self.lathe([(0.053, 0.128), (0.0, 0.129)], 'Lacquer', '#e2456f' if i % 3 else '#f2b63a', c, seg=12, caps=False)

    def painting(self):
        self.part = 'Props'
        self.on(move(PAINTING[0], HALF_D, 0))
        w, h, z = 2.1, 1.75, 2.2
        self.quad([(-w / 2, -0.06, z - h / 2), (w / 2, -0.06, z - h / 2), (w / 2, -0.06, z + h / 2), (-w / 2, -0.06, z + h / 2)], 'Portrait', '#ffffff', uv=(0.002, 0.002, 0.998, 0.998))
        self.fancy_frame(0, z, w, h, 0.085, 0.08)
        self.box((0, -0.14, z - h / 2 - 0.36), (0.5, 0.03, 0.11), 'Gold', OLD_GOLD, 0.01, 2)  # its name
        self.box((0, -0.42, z + h / 2 + 0.33), (0.9, 0.08, 0.05), 'Gold', OLD_GOLD, 0.02, 2)  # a picture light
        self.tube([(0, -0.1, z + h / 2 + 0.2), (0, -0.28, z + h / 2 + 0.36), (0, -0.42, z + h / 2 + 0.35)], 0.014, 'Gold', OLD_GOLD, seg=7, smooth_path=3)
        self.box((0, -0.42, z + h / 2 + 0.3), (0.84, 0.05, 0.012), 'Glow', '#7d5c2c')
        self.on()

    def clock(self):
        """Longcase. Its hands and its pendulum are apart (ClockHands, Pendulum), because they move."""
        self.part = 'Props'
        self.on(move(*CLOCK, 0))
        W, D_ = '#5a2f1a', '#35190d'
        back = 0.16
        self.box((0, back - 0.32, 0.1), (1.04, 0.68, 0.2), 'Wood', D_, 0.025, 2)
        self.box((0, back - 0.3, 0.42), (0.94, 0.6, 0.48), 'Wood', W, 0.02, 2)
        self.frame(0, 0.42, 0.62, 0.28, 0.014, -back + 0.615)
        self.box((0, back - 0.3, 0.69), (1.0, 0.64, 0.07), 'Gold', OLD_GOLD, 0.02, 2)
        for s in (-1, 1):  # the case, open in front behind its door
            self.box((s * 0.33, back - 0.27, 1.28), (0.12, 0.52, 1.14), 'Wood', W, 0.012, 2)
            self.cyl((s * 0.35, back - 0.545, 1.28), 0.035, 1.12, 'Gold', OLD_GOLD, seg=12)
        self.box((0, back - 0.04, 1.28), (0.6, 0.06, 1.14), 'Wood', shade(D_, 0.7))
        self.frame(0, 1.28, 0.53, 1.09, 0.018, -back + 0.52)
        self.box((0, back - 0.3, 1.88), (1.02, 0.66, 0.09), 'Wood', D_, 0.025, 2)
        # The hood, with an arch over the dial.
        self.box((0, back - 0.3, 2.3), (0.98, 0.62, 0.78), 'Wood', W, 0.02, 2)
        self.cyl((0, back - 0.3, 2.69), 0.49, 0.62, 'Wood', W, seg=40, rot=(90, 0, 0), bevel=0.02)
        self.cyl((0, back - 0.32, 2.69), 0.53, 0.5, 'Gold', OLD_GOLD, seg=40, rot=(90, 0, 0), bevel=0.02)
        for s in (-1, 1):
            self.cyl((s * 0.45, back - 0.63, 2.3), 0.04, 0.74, 'Gold', OLD_GOLD, seg=14)
            for z in (1.96, 2.64): self.box((s * 0.45, back - 0.62, z), (0.12, 0.12, 0.06), 'Gold', OLD_GOLD, 0.012, 1)
            self.lathe([(0.05, 0), (0.06, 0.03), (0.025, 0.06), (0.06, 0.13), (0.035, 0.19), (0, 0.27)], 'Gold', OLD_GOLD, (s * 0.45, back - 0.42, 2.72), seg=14)
        self.lathe([(0.06, 0), (0.07, 0.03), (0.03, 0.07), (0.08, 0.16), (0.04, 0.23), (0, 0.33)], 'Gold', OLD_GOLD, (0, back - 0.34, 3.2), seg=16)
        y = back - 0.615
        self.cyl((0, y - 0.012, 2.36), 0.41, 0.04, 'Gold', OLD_GOLD, seg=48, rot=(90, 0, 0), bevel=0.01)
        self.cyl((0, y - 0.03, 2.36), 0.365, 0.02, 'Paint', '#f8efd9', seg=48, rot=(90, 0, 0))
        for i in range(12):
            a = math.radians(30 * i)
            r, long = 0.295, 0.095 if i % 3 == 0 else 0.055
            self.box((math.sin(a) * r, y - 0.043, 2.36 + math.cos(a) * r), (0.026 if i % 3 == 0 else 0.014, 0.008, long), 'Paint', '#1a1418', rot=(0, math.degrees(a), 0))
        self.ring((0, y - 0.042, 2.36), 0.225, 0.006, 'Gold', shade(OLD_GOLD, 0.8), seg=36, sides=5, rot=(90, 0, 0))
        self.on()

    def piano(self):
        self.part = 'Props'
        self.on(move(*PIANO, 0))
        K, black = 'Lacquer', '#0d0b10'
        outline = [(-0.8, -0.98), (0.8, -0.98), (0.8, -0.3)]
        curve = [Vector((0.8, -0.3)), Vector((0.76, 0.08)), Vector((0.56, 0.36)), Vector((0.36, 0.62)), Vector((0.24, 0.92)), Vector((0.02, 1.2)), Vector((-0.38, 1.3)), Vector((-0.7, 1.16)), Vector((-0.8, 0.82))]
        pts, _ = kit.spline(curve, [1] * len(curve), 4)
        outline += [(p.x, p.y) for p in pts[1:]]
        rear = [p for p in outline if p[1] > -0.42]
        rear = [(-0.8, -0.42), (0.8, -0.42)] + rear
        self.slab([(x * 0.985, y * 0.985) for x, y in outline], 0.06, K, black, move(0, 0, 0.6), 0.01)
        # The rim round the strings.
        n = len(rear)
        rim = rear + [rear[0]]
        for (xa, ya), (xb, yb) in zip(rim, rim[1:]):
            a, b = Vector((xa, ya)), Vector((xb, yb)); d = (b - a)
            if d.length < 0.01: continue
            nrm = Vector((d.y, -d.x)).normalized()
            for off, flip in ((0.0, False), (-0.045, True)):
                q = [(*(a + nrm * off), 0.64), (*(b + nrm * off), 0.64), (*(b + nrm * off), 0.98), (*(a + nrm * off), 0.98)]
                self.quad(q[::-1] if flip else q, K, black)
            self.quad([(*a, 0.98), (*b, 0.98), (*(b - nrm * 0.045), 0.98), (*(a - nrm * 0.045), 0.98)], K, black)
        self.slab([(x * 0.94, y * 0.95 + 0.01) for x, y in rear], 0.02, 'Gold', '#c78f3c', move(0, 0, 0.84), 0.0)
        for i in range(22):  # strings
            x = -0.68 + i * 0.062
            far = max([y for px, y in rear if abs(px - x) < 0.14] or [0.0]) - 0.1
            if far > -0.2: self.box((x, (far - 0.36) / 2, 0.875), (0.006, far + 0.36, 0.006), 'Silver', '#e8ecf2')
        # Keys.
        self.box((0, -0.72, 0.68), (1.6, 0.54, 0.1), K, black, 0.015, 2)
        for s in (-1, 1): self.box((s * 0.74, -0.7, 0.8), (0.12, 0.56, 0.16), K, black, 0.03, 3)
        self.box((0, -0.46, 0.83), (1.4, 0.05, 0.22), K, black, 0.012, 2)
        whites = 26
        for i in range(whites): self.box((-0.655 + (i + 0.5) * 1.31 / whites, -0.79, 0.752), (1.31 / whites - 0.005, 0.32, 0.045), 'Paint', '#fbf6ea', 0.004, 1)
        for i in range(whites):
            if i % 7 in (0, 1, 3, 4, 5): self.box((-0.655 + (i + 1) * 1.31 / whites, -0.725, 0.785), (0.026, 0.19, 0.03), K, black, 0.005, 1)
        # The desk with a page of music, and the lid.
        self.box((0, -0.36, 1.12), (0.86, 0.025, 0.3), K, black, 0.008, 2, rot=(-16, 0, 0))
        for s in (-1, 1): self.box((s * 0.15, -0.385, 1.13), (0.28, 0.006, 0.25), 'Paint', '#f6efdf', rot=(-16, s * 1.5, 0))
        hinge = at((-0.8, 0, 0.99), (0, -34, 0))
        self.slab([(x + 0.8, y) for x, y in rear], 0.03, K, '#121016', hinge, 0.008)
        self.tube([(0.7, 0.05, 0.98), (0.44, 0.05, 1.8)], 0.012, 'Gold', OLD_GOLD, seg=7)
        for x, y in ((-0.6, -0.72), (0.6, -0.72), (-0.22, 0.95)):
            self.lathe([(0.03, 0.05), (0.045, 0.09), (0.045, 0.14), (0.065, 0.3), (0.09, 0.52), (0.1, 0.61)], K, black, (x, y, 0), seg=16)
            self.cyl((x, y, 0.035), 0.04, 0.05, 'Gold', OLD_GOLD, seg=12, rot=(90, 0, 0))
            self.ring((x, y, 0.15), 0.05, 0.012, 'Gold', OLD_GOLD, seg=16, sides=5)
        self.tube([(-0.05, -0.5, 0.6), (-0.05, -0.5, 0.12)], 0.02, K, black, seg=8); self.tube([(0.05, -0.5, 0.6), (0.05, -0.5, 0.12)], 0.02, K, black, seg=8)
        for x in (-0.07, 0, 0.07): self.box((x, -0.58, 0.08), (0.04, 0.2, 0.02), 'Gold', OLD_GOLD, 0.008, 1)
        self.on()

    def urn(self):
        self.part = 'Props'
        self.on(move(*ROSES, 0))
        M, col = 'Marble', '#d9cebb'
        for r, h0, h1 in ((0.72, 0, 0.12), (0.62, 0.12, 0.2)): self.cyl((0, 0, (h0 + h1) / 2), r, h1 - h0, M, shade(col, 0.9), seg=48, bevel=0.02)
        self.ring((0, 0, 0.205), 0.6, 0.016, 'Gold', OLD_GOLD, seg=48, sides=6)
        self.lathe([(0.34, 0.2), (0.35, 0.25), (0.17, 0.34), (0.15, 0.42), (0.22, 0.48), (0.42, 0.62), (0.52, 0.8), (0.53, 0.93), (0.47, 1.02), (0.5, 1.07), (0.58, 1.1), (0.56, 1.13), (0.48, 1.1)], M, col, seg=48, wave=lambda a, t: 1 + 0.022 * math.cos(a * 20) * (0.35 < t < 0.65), caps=False)
        self.ring((0, 0, 0.42), 0.16, 0.022, 'Gold', OLD_GOLD, seg=28)
        self.ring((0, 0, 1.0), 0.485, 0.02, 'Gold', OLD_GOLD, seg=44)
        for s in (-1, 1):
            self.tube([(s * 0.47, 0, 0.98), (s * 0.66, 0, 1.0), (s * 0.7, 0, 0.84), (s * 0.6, 0, 0.72), (s * 0.48, 0, 0.72)], 0.028, 'Gold', OLD_GOLD, seg=10, smooth_path=5)
        self.on()


def Still():
    m = Room()
    m.floor(); m.steps(); m.walls()
    m.table(); m.painting(); m.clock(); m.piano(); m.urn()
    m.on()
    return m


def Lid():
    """Ceiling, front wall and chandeliers: only there for the light, and for what the floor mirrors."""
    m = Room('Lid')
    m.part = 'Lid'
    W, H = HALF_W, HALF_D
    m.quad([(-W - 5, H + 4, TOP), (W + 5, H + 4, TOP), (W + 5, -14, TOP), (-W - 5, -14, TOP)], 'Plaster', '#b7a58c')
    m.quad([(W + 5, -14, -0.4), (-W - 5, -14, -0.4), (-W - 5, -14, TOP), (W + 5, -14, TOP)], 'Plaster', '#54303a')
    for s in (-1, 1):
        q = [(s * (W + 0.45), -14, -0.4), (s * (W + 0.45), -H - 0.8, -0.4), (s * (W + 0.45), -H - 0.8, TOP), (s * (W + 0.45), -14, TOP)]
        m.quad(q if s < 0 else q[::-1], 'Plaster', '#54303a')
    for x, y in CHANDELIERS:
        m.on(move(x, y, 0))
        m.tube([(0, 0, 5.9), (0, 0, TOP)], 0.03, 'Gold', OLD_GOLD, seg=8)
        m.lathe([(0.0, 4.6), (0.09, 4.66), (0.05, 4.8), (0.16, 4.95), (0.08, 5.2), (0.12, 5.6), (0.03, 5.9)], 'Gold', OLD_GOLD, seg=20)
        for n, r, h in ((14, 1.25, 4.95), (8, 0.7, 5.45)):
            m.ring((0, 0, h - 0.05), r, 0.028, 'Gold', OLD_GOLD, seg=48)
            for i in range(n):
                a = 2 * math.pi * i / n
                c, s = math.cos(a), math.sin(a)
                m.tube([(c * 0.1, s * 0.1, h + 0.1), (c * r * 0.55, s * r * 0.55, h - 0.22), (c * r, s * r, h - 0.03)], 0.018, 'Gold', OLD_GOLD, seg=6, smooth_path=3)
                m.candle(c * r, s * r, h, 0.2, 0.026)
    m.on()
    return m


def Flowers():
    """The roses, in the urn and along the steps, and what's on the punch table: small things, lit the way the guests are, so that they need
    no place on the light map."""
    m = Room('Flowers')
    m.part = 'Body'
    r = np.random.default_rng(11)
    D, soft = 'Dress', finish(0.3)
    reds = ('#d8365e', '#c92850', '#f0718e', '#f6b3c0', '#fbe3e2')

    # In one go: over the outer petals, down between them and the next, and so on to the bud.
    PETALS = [(0.2, 0.0), (0.72, 0.18), (1.02, 0.56), (0.88, 0.66), (0.7, 0.44), (0.68, 0.8), (0.5, 0.88), (0.4, 0.62), (0.35, 0.95), (0.14, 1.0), (0.0, 0.9)]

    def rose(p, size, col, up=(0, 0, 1)):
        q = Vector(up).normalized().to_track_quat('Z', 'Y').to_euler()
        spin = r.uniform(0, 6)
        m.lathe(PETALS, D, col, tuple(p), seg=10, size=size, rot=[math.degrees(v) for v in q], wave=lambda a, t: 1 + 0.13 * math.sin(a * 5 + spin + t * 9) * (1 - t), alpha=soft, smooth=75,
                paint=None)

    def leaf(p, way, size):
        way = Vector(way).normalized(); side = way.cross(Vector((0, 0, 1))).normalized(); up = side.cross(way)
        g = ('#2f7a3d', '#256632', '#3d8c48')[r.integers(3)]
        m.cloth(lambda u, v: Vector(p) + (way * v + side * (u - 0.5) * 0.62 * math.sin(math.pi * min(1, v * 0.9 + 0.08)) + up * (abs(u - 0.5) * 0.25 - 0.35 * v * v)) * size, 2, 3, D, g, 0, alpha=finish(0.45), least=2, toward=(0, 0, 1))

    m.on(move(*ROSES, 0))
    m.ball((0, 0, 1.2), (0.5, 0.5, 0.26), D, '#1f4f28', seg=22, alpha=soft)
    n = 34
    for i in range(n):  # evenly over the top of a ball
        z = 1 - (i + 0.5) / n * 0.98
        a = i * 2.39996
        q = math.sqrt(1 - z * z)
        d = Vector((math.cos(a) * q, math.sin(a) * q, z))
        rose(Vector((0, 0, 1.12)) + Vector((d.x * 0.6, d.y * 0.6, d.z * 0.42)), r.uniform(0.085, 0.115), reds[r.integers(5)], d + Vector((0, 0, 0.3)))
        for _ in range(2):
            b = a + r.uniform(-0.8, 0.8)
            leaf(Vector((0, 0, 1.1)) + Vector((d.x * 0.52, d.y * 0.52, d.z * 0.36)), (math.cos(b) * (q + 0.2), math.sin(b) * (q + 0.2), z * 0.8 + 0.1), r.uniform(0.15, 0.24))
    m.on(move(*PUNCH, 0))
    m.glasses()
    m.on()
    for s in (-1, 1):
        x0, x1 = 7.55 - 3.95, 7.55 + 3.95
        k = 26
        for i in range(k):
            x = s * (x0 + (x1 - x0) * (i + 0.5) / k)
            y = -HALF_D - 0.35
            m.ball((x, y, 0.07), (0.2, 0.17, 0.1), D, '#1f4f28', seg=9, alpha=soft)
            for _ in range(4): leaf((x + r.uniform(-0.12, 0.12), y + r.uniform(-0.08, 0.08), 0.1), (r.uniform(-1, 1), r.uniform(-1, 1), r.uniform(0.3, 0.9)), r.uniform(0.13, 0.2))
            for _ in range(2): rose((x + r.uniform(-0.13, 0.13), y + r.uniform(-0.12, 0.12), r.uniform(0.13, 0.2)), r.uniform(0.055, 0.08), reds[r.integers(5)], (r.uniform(-0.6, 0.6), r.uniform(-0.8, 0.3), 1))
    m.shade_corners(reach=0.3, rays=24)
    return m


def ClockHands():
    """Points straight up, at twelve; turns round the origin."""
    m = Model('ClockHands')
    m.part = 'Hand'
    m.slab([(-0.02, -0.07), (0.02, -0.07), (0.011, 0.2), (0.032, 0.235), (0, 0.325), (-0.032, 0.235), (-0.011, 0.2)], 0.012, 'Paint', '#14101a', turn(90, 0, 0), 0.002)
    m.cyl((0, -0.014, 0), 0.032, 0.02, 'Gold', OLD_GOLD, seg=16, rot=(90, 0, 0))
    return m


def Pendulum():
    """Hangs down from the origin."""
    m = Model('Pendulum')
    m.part = 'Bob'
    m.tube([(0, 0, 0), (0, 0, -0.75)], 0.011, 'Gold', OLD_GOLD, seg=8)
    m.lathe([(0.0, -0.03), (0.08, -0.024), (0.125, 0.0), (0.08, 0.024), (0.0, 0.03)], 'Gold', OLD_GOLD, (0, 0, -0.78), seg=28, rot=(90, 0, 0))
    return m


MOVING = [Flowers, ClockHands, Pendulum]
