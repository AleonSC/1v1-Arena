"""The rooftops of one round of Spray Rush (as Scenarios/SprayRush/SprayMap.cs makes them), half painted. Up is z here."""
import math, random
import numpy as np

AIR, CONCRETE, PLASTER, BRICK, WINDOW, WOOD, METAL, TRIM, LEAVES, PAD = range(10)
PLOT, STREET, MARGIN = 11, 4, 1
SIZE, TALL = MARGIN * 2 + PLOT * 3 + STREET * 2, 26
# Faces: which way they look, and what is right and up on them seen from outside.
FACES = [((1, 0, 0), (0, 1, 0), (0, 0, 1)), ((-1, 0, 0), (0, -1, 0), (0, 0, 1)), ((0, 0, 1), (1, 0, 0), (0, 1, 0)), ((0, 0, -1), (-1, 0, 0), (0, 1, 0)), ((0, 1, 0), (-1, 0, 0), (0, 0, 1)), ((0, -1, 0), (1, 0, 0), (0, 0, 1))]


class City:
    def __init__(self, seed):
        self.r = random.Random(seed); self.b = np.zeros((SIZE, SIZE, TALL), np.uint8); self.owner = np.full((SIZE, SIZE, TALL), -1, np.int8); self.house = np.full((SIZE, SIZE, TALL), -1, np.int8)
        roll = self.roll; h = self.roof = {}
        def pick(i, j, v): h[i, j] = h[2 - i, 2 - j] = v
        pick(0, 0, 6); pick(1, 0, roll(5, 9)); pick(2, 0, roll(4, 10)); pick(0, 1, roll(5, 9)); pick(1, 1, roll(8, 10))
        for j in range(3):
            for i in range(3):
                if j * 3 + i <= 4: self.now = j * 3 + i; self.building(i, j)
        self.now = 9; self.streets()
        z, at = h[0, 0], MARGIN + PLOT // 2
        self.box(at - 1, at - 1, z, 3, 3, 4, AIR); self.box(at - 1, at - 1, z - 1, 3, 3, 1, TRIM)

    def roll(self, a, b): return self.r.randint(a, b)
    def chance(self, p): return self.r.random() < p

    def put(self, x, y, z, b):
        for i, (x, y) in enumerate(((x, y), (SIZE - 1 - x, SIZE - 1 - y))):
            if 0 <= x < SIZE and 0 <= y < SIZE and 0 <= z < TALL:
                self.b[x, y, z] = b; self.house[x, y, z] = self.now if self.now == 9 or i == 0 else 8 - self.now

    def box(self, x, y, z, w, d, h, b):
        for k in range(z, z + h):
            for j in range(y, y + d):
                for i in range(x, x + w): self.put(i, j, k, b)

    def building(self, i, j):
        roll, mid = self.roll, i == 1 and j == 1; x0, y0, h = MARGIN + i * (PLOT + STREET), MARGIN + j * (PLOT + STREET), self.roof[i, j]; x1, y1 = x0 + PLOT, y0 + PLOT
        if not mid: x0 += roll(0, 1); y0 += roll(0, 1); x1 -= roll(0, 1); y1 -= roll(0, 1)
        body = (PLASTER, BRICK, PLASTER, METAL)[roll(0, 3)]; pitch, sill = roll(2, 4), roll(0, 2)
        for z in range(h):
            for y in range(y0, y1):
                for x in range(x0, x1):
                    ex, ey = x in (x0, x1 - 1), y in (y0, y1 - 1); along = y - y0 if ex else x - x0
                    win = (ex or ey) and not (ex and ey) and z < h - 1 and z % 3 == sill and along % pitch != 0
                    self.put(x, y, z, (TRIM if ex or ey else CONCRETE) if z == h - 1 else WINDOW if win else body)
        for side in range(4):
            if not self.chance(.5): continue
            n = roll(3, 5); f = roll(1, PLOT - 3 - n)
            if side < 2: self.box(x0 if side == 0 else x1 - 1, y0 + f, h, 1, n, 1, TRIM)
            else: self.box(x0 + f, y0 if side == 2 else y1 - 1, h, n, 1, 1, TRIM)
        if mid: return self.tower(x0, y0, h)
        kinds = list(range(8))
        for q in range(4):
            if self.chance(.12): continue
            self.prop(kinds.pop(roll(0, len(kinds) - 1)), x0 + 1 if q % 2 == 0 else x1 - 5, y0 + 1 if q < 2 else y1 - 5, h)

    def prop(self, kind, x, y, z):
        turn, box, put = self.chance(.5), self.box, self.put
        if kind == 0: box(x, y, z, 3, 3, 3, PLASTER); box(x, y, z + 2, 3, 3, 1, TRIM); put(x + 1, y, z + 1, WINDOW); put(x + 1, y + 2, z + 1, WINDOW); put(x + 3, y + 1, z, WOOD)
        elif kind == 1:
            for a in (0, 2):
                for b in (0, 2): put(x + a, y + b, z, METAL)
            box(x, y, z + 1, 3, 3, 3, WOOD); put(x + 1, y + 1, z + 4, METAL); box(x + 3, y, z, 1, 1, 2, WOOD)
        elif kind == 2: box(x, y, z, 2, 2, 1, METAL); box(x + 2, y + 2, z, 2, 2, 2, METAL)
        elif kind == 3: box(x, y, z, 4, 4, 1, TRIM); box(x + 1, y + 1, z, 2, 2, 1, LEAVES); box(x + 1, y + 1, z + 1, 1, 1, 3, WOOD); box(x, y, z + 4, 3, 3, 2, LEAVES)
        elif kind == 4: box(x, y, z, 2, 2, 2, WOOD); put(x, y, z + 2, WOOD); box(x + 2, y, z, 1, 2, 1, WOOD)
        elif kind == 5:
            for a in range(4):
                for up in range(5):
                    if up > 0 or a in (0, 3): put(x + 1 if turn else x + a, y + a if turn else y + 1, z + up, METAL if up == 0 else PLASTER)
        elif kind == 6: box(x, y, z, 2, 2, 3, BRICK); box(x + 2, y + 2, z, 1, 1, 2, BRICK)
        elif kind == 7: put(x + 1, y + 1, z - 1, PAD); box(x + 3, y + 3, z, 1, 1, 6, METAL)

    def tower(self, x, y, z):
        box, put = self.box, self.put; box(x + 2, y + 2, z, 7, 7, 3, PLASTER)
        for a in (1, 3, 5): put(x + 2 + a, y + 2, z + 1, WINDOW); put(x + 2, y + 2 + a, z + 1, WINDOW)
        box(x + 2, y + 2, z + 2, 7, 7, 1, TRIM); box(x + 4, y + 4, z + 3, 3, 3, 4, BRICK); box(x + 4, y + 4, z + 6, 3, 3, 1, TRIM); box(x + 5, y + 5, z + 7, 1, 1, 3, METAL)
        put(x + 1, y + 4, z, WOOD); put(x + 9, y + 1, z - 1, PAD); box(x + 3, y + 5, z + 3, 1, 1, 2, WOOD)

    def streets(self):
        for j in range(3):
            for i in range(2):
                if j * 2 + i <= 2: self.crossing(i, j, True); self.crossing(j, i, False)

    def crossing(self, i, j, along):
        roll = self.roll; here, there = self.roof[i, j], self.roof[i + 1, j] if along else self.roof[i, j + 1]
        start, side = MARGIN + (i if along else j) * (PLOT + STREET) + PLOT, MARGIN + (j if along else i) * (PLOT + STREET); low, climb = min(here, there), abs(here - there)
        def slab(across, lane, z, w, d, h, b):
            if along: self.box(start + across, side + lane, z, w, d, h, b)
            else: self.box(side + lane, start + across, z, d, w, h, b)
        if climb > 2:
            way = 1 if self.chance(.5) else -1
            for s in range((climb + 1) // 2): slab(1, 5 + way * (s * 3 - 3), low - 1 + s * 2, 2, 2, 1, METAL if s % 2 == 0 else WOOD)
            return
        first = roll(0, 3)
        for k in range(2):
            lane = roll(1, 3) if k == 0 else roll(7, 8); w = (first + k * roll(1, 3)) % 4
            if w == 0: slab(-1, lane, low - 1, STREET + 2, 2, 1, WOOD)
            elif w == 1: slab(1, lane, low - 1 + roll(0, 1), 2, 2, 1, CONCRETE)
            elif w == 2: slab(-1, lane, low + 1, STREET + 2, 1, 3, PLASTER)
            else: slab(-1, lane, low - 1, STREET + 2, 1, 1, METAL)

    # ---------------------------------------------------------------- paint
    def solid(self, x, y, z): return 0 <= x < SIZE and 0 <= y < SIZE and 0 <= z < TALL and self.b[x, y, z] != AIR

    def bare(self, x, y, z): return any(not self.solid(x + n[0], y + n[1], z + n[2]) and z + n[2] >= 0 for n, _, _ in FACES)

    def splash(self, at, r, who, rough=.8, only=None):
        """Somebody has been spraying around here."""
        a = [int(max(0, math.floor(c - r - 1))) for c in at]
        for x in range(a[0], min(SIZE, int(at[0] + r + 2))):
            for y in range(a[1], min(SIZE, int(at[1] + r + 2))):
                for z in range(a[2], min(TALL, int(at[2] + r + 2))):
                    if self.b[x, y, z] in (AIR, PAD) or not self.bare(x, y, z) or only and not only(x, y, z): continue
                    if math.dist((x + .5, y + .5, z + .5), at) < r + (self.r.random() - .5) * rough * 2: self.owner[x, y, z] = who

    def score(self): return [int((self.owner == p).sum()) for p in (0, 1)]

    def surface(self):
        """Every face that can be seen: cell, face."""
        out = []; P = np.pad(self.b != AIR, 1)
        for f, (n, _, _) in enumerate(FACES):
            seen = P[1:-1, 1:-1, 1:-1] & ~P[1 + n[0]:SIZE + 1 + n[0], 1 + n[1]:SIZE + 1 + n[1], 1 + n[2]:TALL + 1 + n[2]]
            if f == 3: seen[:, :, 0] = False
            out += [(int(x), int(y), int(z), f) for x, y, z in np.argwhere(seen)]
        return out
