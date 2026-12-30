"""What everything on a person is painted as: skin, eyes, hair and the stuffs of their clothes. Each painter says, for spots on
the body, the colour there (Look) and how high the surface stands (height), which paint.py turns into bumps.

Colours that take the person's own (mask 1) are painted round a light grey, as the game multiplies them by it.
"""
import numpy as np
import sculpt
from paint import Look, noise, smooth, line, near, mix

v = sculpt.v


class Flat:
    """One colour, a little uneven: buttons, metal, soles."""

    def __init__(self, colour, mask=0.0, rough=0.04, freq=220):
        self.c, self.mask, self.rough, self.freq = colour, mask, rough, freq

    def colour(self, p, n):
        L = Look(len(p), self.c, self.mask); L.shade(1 + noise(p, self.freq, 11) * self.rough); return L

    def height(self, p): return noise(p, self.freq * 2, 12) * 0.0001


class Cloth:
    """A stuff and how it's sewn and creased.

    seams: functions of spots giving the distance to a seam. stitches: the same for rows of stitching.
    creases: functions of spots giving a height in metres. weave: 'wool', 'cotton', 'denim', 'knit', 'nylon', 'felt', 'leather'.
    over: (colour, fn(p) -> how much, mask) laid on top."""

    def __init__(self, weave='wool', colour=(0.9, 0.9, 0.9), mask=1.0, seams=(), stitches=(), creases=(), over=(), thread=None):
        self.weave, self.c, self.mask, self.seams, self.stitches, self.creases, self.over, self.thread = weave, colour, mask, seams, stitches, creases, over, thread

    def grain(self, p):
        w = self.weave
        if w == 'wool': return noise(p, 330, 1) * 0.055 + noise(p, 90, 2) * 0.03 + noise(p, 14, 3) * 0.035
        if w == 'cotton': return noise(p, 420, 4) * 0.022 + noise(p, 18, 5) * 0.03
        if w == 'denim':
            twill = np.sin((p[:, 0] + p[:, 1] + p[:, 2] * 1.6) * 1500)
            return twill * 0.045 + noise(p, 260, 6) * 0.07 + noise(p, (60, 60, 9), 7) * 0.05 + noise(p, 9, 8) * 0.09
        if w == 'knit': return np.abs(np.sin((p[:, 0] - p[:, 1]) * 520 + np.sin(p[:, 2] * 600) * 0.6)) * 0.16 - 0.09 + noise(p, 200, 9) * 0.04
        if w == 'nylon': return noise(p, 260, 10) * 0.02 + noise(p, 16, 13) * 0.045
        if w == 'felt': return noise(p, 280, 14) * 0.04 + noise(p, 30, 15) * 0.05
        return noise(p, 190, 16) * 0.07 + noise(p, 45, 17) * 0.07  # leather

    def folds(self, p):
        h = noise(p, (16, 16, 34), 18) * 0.0011 + noise(p, (38, 38, 60), 19) * 0.0004
        for fn in self.creases: h = h + fn(p)
        return h

    def colour(self, p, n):
        L = Look(len(p), self.c, self.mask)
        L.shade(1 + self.grain(p))
        L.shade(np.clip(1 + self.folds(p) * 34, 0.78, 1.12))  # the bottom of a crease lies in its own shade
        for fn in self.seams:
            d = fn(p)
            L.shade(1 - 0.26 * line(d, 0.0012, 0.0018))
        for fn in self.stitches:
            d = fn(p)
            dash = 0.5 + 0.5 * np.sign(np.sin((p[:, 0] * 1.3 + p[:, 1] + p[:, 2]) * 1100) + 0.4)
            if self.thread is None: L.shade(1 - 0.22 * line(d, 0.0009, 0.0009) * dash)
            else: L.put(self.thread, line(d, 0.0009, 0.0008) * dash * 0.85)
        for colour, fn, mask in self.over: L.put(colour, fn(p), mask)
        return L

    def height(self, p):
        h = self.folds(p) + self.grain(p) * dict(wool=0.0016, cotton=0.0012, denim=0.0018, knit=0.006, nylon=0.0007, felt=0.0012).get(self.weave, 0.0022)
        for fn in self.seams:
            d = fn(p)
            h = h - 0.0007 * line(d, 0.0004, 0.0040)
        for fn in self.stitches: h = h - 0.0005 * line(fn(p), 0.0004, 0.0012)
        return h


class Skin:
    """A face, neck and hands. brows, lash: lines of spots. stubble, age, paint_lips: how much."""

    def __init__(self, k=1.0, lift=np.zeros(3), face=None, stubble=0.0, age=0.0, rouge=0.0):
        self.k, self.lift, self.face, self.stubble, self.age, self.rouge = k, lift, {**sculpt.FACE, **(face or {})}, stubble, age, rouge

    def home(self, p):
        """A spot on this head, as it would be on the man's."""
        return (p - self.lift) / self.k + v(0, 0, 1.565)

    def colour(self, p, n):
        h = self.home(p); q = sculpt.mirrored(h); f = self.face
        L = Look(len(p), (0.93, 0.93, 0.93), 1.0)
        a = noise(p, 70, 21); b = noise(p, 160, 22)
        L.rgb *= 1 + np.stack([a * 0.028 + b * 0.012, a * -0.004 + b * 0.014, a * -0.018 + b * 0.012], 1)
        head = h[:, 2] > 1.53
        flush = lambda c, r: smooth(1 - np.linalg.norm((q - c) / r, axis=1)) * head
        red = np.clip(flush(v(0.038, -0.070, 1.650), v(0.032, 0.05, 0.026)) * 0.75 + flush(v(0, -0.108, 1.648), v(0.020, 0.028, 0.020)) + flush(v(0.078, 0.008, 1.675), v(0.022, 0.028, 0.036)), 0, 1)
        L.rgb *= 1 - red[:, None] * v(0.0, 0.085, 0.085) * (1 + self.rouge)
        L.shade(1 - 0.08 * flush(v(0.031, -0.088, 1.6885), v(0.024, 0.028, 0.016)))  # round the eyes
        L.shade(1 - 0.10 * flush(v(0.030, -0.086, 1.6755), v(0.016, 0.016, 0.005)))  # under them
        crease = near(q, [v(0.015, -0.090, 1.6975), v(0.031, -0.090, 1.7005), v(0.047, -0.079, 1.6955)])
        L.shade(1 - 0.20 * line(crease, 0.0006, 0.0022) * head)
        # nostrils and the mouth
        L.shade(1 - 0.62 * flush(v(0.0064, -0.100, 1.6385), v(0.0052, 0.008, 0.0036)))
        m = sculpt.lips(f)
        up = near(q, m['upper'][0]); lo = near(q, m['lower'][0])
        lip = np.maximum(line(up, 0.0038 * f['lips'], 0.0018), line(lo, 0.0045 * f['lips'], 0.0018)) * head * smooth((0.0245 - q[:, 0]) / 0.004) * (q[:, 1] < -0.074)
        tone = (0.80, 0.50, 0.50) if not f['female'] else (0.80 - 0.10 * self.rouge, 0.40, 0.43)
        k = lip * (0.62 if not f['female'] else 0.88)
        L.rgb = L.rgb * (1 - k[:, None]) + L.rgb * np.array(tone) * k[:, None]
        slit = near(q, m['line'])
        L.shade(1 - 0.55 * line(slit, 0.0006, 0.0016) * head * (q[:, 1] < -0.074))
        if self.stubble:
            zone = np.maximum(flush(v(0, -0.070, 1.596), v(0.064, 0.064, 0.038)), flush(v(0, -0.098, 1.630), v(0.033, 0.026, 0.012)))
            zone = np.maximum(zone, flush(v(0.052, -0.028, 1.628), v(0.030, 0.055, 0.040)))
            dots = smooth((noise(p, 900, 23) - 0.1) * 2.5)
            L.rgb *= 1 - (zone * (1 - lip) * self.stubble * (0.22 + 0.2 * dots))[:, None] * v(1.0, 0.9, 0.72)
        # brows: hairs laid along a curve
        brow = [v(0.0105, -0.0905, 1.7020), v(0.024, -0.0915, 1.7065), v(0.038, -0.087, 1.7080), v(0.0495, -0.076, 1.7040)]
        flat = q * v(1, 0, 1)  # as seen from the front, however far the brow stands out
        lift = v(0, 0, 0.0018 if f['female'] else 0.0)
        d = near(flat, [x * v(1, 0, 1) + lift * (0.4 + x[0] * 18) for x in brow])
        thick = (0.0033 if not f['female'] else 0.0025) * (1 - 0.45 * smooth((q[:, 0] - 0.030) / 0.02))
        hairs = smooth((noise(np.stack([q[:, 0] + q[:, 2] * 0.5, q[:, 1], q[:, 2] - q[:, 0] * 0.35], 1), (900, 100, 420), 24) + 0.45) * 1.3)
        cover = (1 - smooth((d - thick * 0.6) / thick)) * (0.66 + 0.34 * hairs) * head * (q[:, 1] < -0.06)
        L.rgb *= 1 - (cover * 0.9)[:, None] * v(0.68, 0.76, 0.82)  # darkening keeps the skin's own warmth
        if self.age:
            fold = near(q, [v(0.016, -0.096, 1.646), v(0.027, -0.088, 1.625), v(0.029, -0.083, 1.608)])
            L.shade(1 - 0.16 * self.age * line(fold, 0.0008, 0.003) * head)
        return L

    def height(self, p):
        h = self.home(p); q = sculpt.mirrored(h)
        out = noise(p, 650, 25) * 0.00012 + noise(p, 220, 26) * 0.0001
        m = sculpt.lips(self.face)
        onlip = np.maximum(line(near(q, m['upper'][0]), 0.0035, 0.0015), line(near(q, m['lower'][0]), 0.0042, 0.0015))
        out = out + onlip * np.sin(q[:, 0] * 2600) * 0.00012
        if self.age:
            fold = near(q, [v(0.016, -0.096, 1.646), v(0.027, -0.088, 1.625), v(0.029, -0.083, 1.608)])
            out = out - 0.0012 * self.age * line(fold, 0.0006, 0.003)
            brow = ((np.abs(h[:, 0]) < 0.038) & (h[:, 1] < -0.05) & (h[:, 2] > 1.72) & (h[:, 2] < 1.758))
            out = out - 0.0005 * self.age * brow * line(np.sin((h[:, 2] + noise(p, 30, 27) * 0.003) * 560), 0.05, 0.3)
        return out


class Eye:
    def __init__(self, centres, r, iris):
        self.centres, self.r, self.iris = centres, r, np.array(iris, float)

    def colour(self, p, n):
        c = self.centres[0] if p[:, 0].mean() > 0 else self.centres[1]
        c = np.where((p[:, :1] > 0), self.centres[0], self.centres[1])
        d = (p - c) / np.maximum(np.linalg.norm(p - c, axis=1, keepdims=True), 1e-9)
        a = np.arccos(np.clip(-d[:, 1], -1, 1))  # from straight ahead
        L = Look(len(p), (0.88, 0.86, 0.84), 0.0)
        L.put((0.66, 0.50, 0.47), smooth((a - 0.75) / 0.7))
        L.put(self.iris * 0.45, 1 - smooth((a - 0.50) / 0.05))
        spokes = 1 + noise(np.stack([np.arctan2(d[:, 2], d[:, 0]) * 3, a * 2, a * 0], 1), 6, 31) * 0.35
        L.put(np.clip(self.iris, 0, 1), (1 - smooth((a - 0.42) / 0.06)) * np.clip(spokes, 0, 1))
        L.put((0.03, 0.025, 0.02), 1 - smooth((a - 0.17) / 0.04))
        spot = d - v(0.16, -0.97, 0.19) / np.linalg.norm(v(0.16, -0.97, 0.19))
        L.put((1, 1, 1), 1 - smooth((np.linalg.norm(spot, axis=1) - 0.06) / 0.05))
        return L

    def height(self, p): return np.zeros(len(p))


class Lid(Skin):
    """An eyelid: skin with lashes along its edge."""

    def __init__(self, lines, **k):
        super().__init__(**k); self.lines = lines

    def colour(self, p, n):
        L = super().colour(p, n)
        d = np.minimum.reduce([near(p, ln) for ln in self.lines])
        upper = self.home(p)[:, 2] > 1.688
        L.put((0.09, 0.06, 0.05), np.where(upper, line(d, 0.0007 if not self.face['female'] else 0.0012, 0.001), line(d, 0.0002, 0.0007) * 0.5))
        return L


class Hair:
    def __init__(self, grey=0.0, lift=np.zeros(3), k=1.0):
        self.grey, self.lift, self.k = grey, lift, k

    def strands(self, p):
        h = (p - self.lift) / self.k
        a = np.arctan2(h[:, 0], -(h[:, 1] - 0.012))
        swirl = noise(p, 22, 41) * 0.35
        return noise(np.stack([(a + swirl) * 0.075, h[:, 2] * 0.16, np.zeros(len(p))], 1), 900, 42) * 0.7 + noise(np.stack([(a - swirl) * 0.075, h[:, 2] * 0.3, np.ones(len(p))], 1), 420, 43) * 0.45

    def colour(self, p, n):
        L = Look(len(p), (0.82, 0.82, 0.82), 1.0)
        L.shade(1 + self.strands(p) * 0.34 + noise(p, 30, 44) * 0.08)
        L.shade(1 + 0.16 * line((p[:, 2] - self.lift[2]) / self.k - 1.755, 0.004, 0.03))  # where the light runs round it
        if self.grey:
            L.put((0.75, 0.74, 0.72), self.grey * smooth((noise(p, 600, 45) + self.strands(p)) * 1.2) * 0.8)
        return L

    def height(self, p): return self.strands(p) * 0.0016
