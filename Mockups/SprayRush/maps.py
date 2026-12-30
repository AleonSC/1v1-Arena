"""Four new maps for Spray Rush, block by block. As large as the rooftops (43 x 43, 26 high) and the same after half a turn, so fair for both.
python3 maps.py: can each be crossed, going by the game's own rules (SprayNav.cs)?"""
import sys
from city import *

RIB, RIB2, RIB3, CAR, RAIL, BULB, CLOTH, CLOTH2, BELT, PIPE, VENT, CLOCKFACE, TUBE = range(10, 23)
C = SIZE // 2


class Map(City):
    """name; new: what only this map has; labels: words on the plan (x, y); start: where red begins."""
    def __init__(self, seed=5):
        self.r = random.Random(seed); shape = (SIZE, SIZE, TALL); self.b = np.zeros(shape, np.uint8); self.owner = np.full(shape, -1, np.int8); self.house = np.full(shape, -1, np.int8)
        self.now, self.live, self.moving = 9, False, np.zeros(shape, bool); self.still(); self.live = True; self.moves(); self.live = False

    def put(self, x, y, z, b):
        super().put(x, y, z, b)
        for x, y in ((x, y), (SIZE - 1 - x, SIZE - 1 - y)):
            if self.live and 0 <= x < SIZE and 0 <= y < SIZE and 0 <= z < TALL: self.moving[x, y, z] = b != AIR

    def moves(self): pass

    def house_(self, x, y, w, d, h, body, z=0, pitch=3, sill=1):
        """A building with windows and a neon edge."""
        for k in range(z, h):
            for j in range(y, y + d):
                for i in range(x, x + w):
                    ex, ey = i in (x, x + w - 1), j in (y, y + d - 1); along = j - y if ex else i - x
                    win = (ex or ey) and not (ex and ey) and k < h - 1 and k % 3 == sill and along % pitch != 0
                    self.put(i, j, k, (TRIM if ex or ey else CONCRETE) if k == h - 1 else WINDOW if win else body)

    def deck(self, x, y, w, d, top, thick=2):
        """A slab you stand on at `top`, neon round the edge."""
        for j in range(y, y + d):
            for i in range(x, x + w): self.box(i, j, top - thick, 1, 1, thick, TRIM if i in (x, x + w - 1) or j in (y, y + d - 1) else CONCRETE)

    def disc(self, cx, cy, r, z, h, b):
        for i in range(int(cx - r - 1), int(cx + r + 2)):
            for j in range(int(cy - r - 1), int(cy + r + 2)):
                d = math.hypot(i - cx, j - cy)
                if d <= r: self.box(i, j, z, 1, 1, h, b(i - cx, j - cy, d) if callable(b) else b)


class Yard(Map):
    name, new, start = 'train yard', 'a train runs through each way', (4, 2, 8)
    labels = (('train', 12, 9), ('train', 30, 33), ('station', 21, 26.5), ('footbridge', 9.5, 21), ('engine shed', 4.5, 7), ('sidings', 4.5, 34), ('clock tower', 21, 16))

    def carriage(self, x, y, z, long=8, body=RIB):
        self.box(x, y + 1, z, 3, long - 2, 1, METAL); self.box(x, y, z + 1, 3, long, 3, body); self.box(x, y + 1, z + 2, 3, long - 2, 1, CAR); self.box(x, y, z + 3, 3, long, 1, TRIM); self.box(x + 1, y, z + 3, 1, long, 1, body)

    def still(self):
        b = self.box
        b(10, 0, 4, 5, 43, 2, TRIM); b(11, 0, 5, 3, 43, 1, WOOD); b(11, 0, 5, 1, 43, 1, RAIL); b(13, 0, 5, 1, 43, 1, RAIL)  # the viaduct
        for y in range(2, 43, 6): b(11, y, 0, 3, 2, 4, BRICK)
        self.deck(17, 6, 9, 31, 7)
        for y in (8, 15): b(18, y, 0, 7, 3, 5, BRICK)
        b(18, 21, 0, 7, 1, 5, BRICK)
        for y in (8, 12, 16): b(21, y, 7, 1, 1, 3, METAL)
        self.deck(18, 7, 7, 10, 11, 1); b(19, 5, 8, 2, 1, 1, WOOD); b(18, 14, 7, 1, 2, 2, WOOD); b(24, 9, 7, 1, 3, 1, WOOD)
        self.house_(18, 18, 7, 7, 12, BRICK, 7, 2, 2); b(20, 20, 12, 3, 3, 6, BRICK); b(20, 20, 17, 3, 3, 1, TRIM); b(21, 20, 15, 1, 1, 1, CLOCKFACE); b(20, 21, 15, 1, 1, 1, CLOCKFACE); b(21, 21, 18, 1, 1, 2, METAL)
        self.deck(6, 20, 12, 3, 13, 1); b(9, 20, 13, 1, 1, 1, METAL); b(15, 22, 13, 1, 1, 1, METAL)
        self.house_(1, 18, 6, 6, 12, PLASTER, 0, 2, 1); self.prop(0, 1, 19, 12)  # the signal box
        self.house_(1, 1, 7, 13, 8, BRICK); b(3, 5, 8, 3, 6, 1, WINDOW); b(3, 5, 9, 3, 6, 1, TRIM); self.prop(1, 4, 11, 8); b(6, 3, 7, 1, 1, 1, PAD)  # the shed
        self.deck(1, 25, 7, 18, 6); b(2, 27, 0, 5, 3, 4, BRICK); b(2, 37, 0, 5, 3, 4, BRICK)
        self.carriage(1, 26, 6, 8, RIB2); self.carriage(5, 26, 6, 6, RIB3); self.carriage(5, 34, 6, 8, RIB); self.carriage(1, 36, 6, 7, RIB3); b(2, 34, 5, 1, 1, 1, PAD)
        for y in (15,): b(10, y, 6, 1, 1, 7, METAL); b(14, y, 6, 1, 1, 7, METAL); b(10, y, 13, 5, 1, 1, TRIM); b(11, y, 12, 1, 1, 1, BULB); b(13, y, 12, 1, 1, 1, BULB)

    def moves(self):
        for y, c in ((2, RIB2), (11, RIB), (24, RIB2)): self.carriage(11, y, 6, 8, c)
        self.box(11, 31, 8, 3, 1, 1, CAR); self.box(11, 31, 7, 1, 1, 1, BULB); self.box(13, 31, 7, 1, 1, 1, BULB)


class Docks(Map):
    name, new, start = 'docks', 'cranes swing containers across', (4, 2, 8)
    labels = (('crane', 31, 5), ('crane', 11, 37), ('on the hook', 31, 13), ('on the hook', 11, 29), ('ship', 13, 20.4), ('bridge', 21, 21), ('stacks', 5, 8), ('stacks', 37, 34))

    def crate(self, x, y, z, n=1, along=True, first=0):
        for k in range(n): self.box(x, y, z + k * 3, 8 if along else 3, 3 if along else 8, 3, (RIB, RIB2, RIB3)[(k + first) % 3])
        w, d = (8, 3) if along else (3, 8); z += n * 3 - 1
        for i in range(w):
            for j in range(d):
                if i in (0, w - 1) or j in (0, d - 1): self.put(x + i, y + j, z, TRIM)

    def still(self):
        b = self.box
        self.deck(0, 0, 19, 11, 5, 5); self.deck(24, 0, 19, 11, 5, 5)
        self.crate(1, 1, 5); self.crate(1, 6, 5, 2, True, 1); self.crate(11, 1, 5, 2, True, 2); self.crate(11, 6, 5, 1); self.crate(14, 0, 11, 1, False, 1)
        self.crate(24, 1, 5, 2, False, 2); self.crate(36, 1, 5, 1, False, 1); self.crate(40, 1, 5, 2, False); b(33, 6, 4, 1, 1, 1, PAD); b(9, 4, 4, 1, 1, 1, PAD); self.prop(4, 33, 3, 5)
        # the crane
        for x in (28, 34):
            for y in (1, 9): b(x, y, 5, 1, 1, 13, METAL)
            b(x, 0, 18, 1, 28, 1, TRIM); b(x, 1, 11, 1, 9, 1, TRIM)
        b(29, 0, 18, 5, 2, 1, METAL); b(29, 26, 18, 5, 2, 1, METAL)
        for y in range(5, 26, 5): b(29, y, 18, 5, 1, 1, METAL)
        b(29, 9, 11, 5, 1, 1, TRIM); b(29, 1, 14, 2, 1, 1, WOOD); b(32, 1, 16, 2, 1, 1, WOOD); b(29, 3, 12, 1, 1, 1, WOOD); b(29, 2, 13, 1, 1, 1, WOOD); b(35, 4, 8, 1, 2, 1, WOOD); b(30, 7, 19, 3, 3, 3, PLASTER); b(31, 9, 20, 1, 1, 1, WINDOW)
        # the ship
        for x in range(3, 22):
            dx = C - x; half = 6 if dx < 11 else 6 - (dx - 10) * .62
            for y in range(SIZE):
                off = abs(y - C)
                if off <= half: edge = off > half - 1 or x == 3; b(x, y, 0, 1, 1, 7, METAL if edge else CONCRETE); self.put(x, y, 6, TRIM if edge else WOOD)
        self.crate(9, 16, 7); self.crate(9, 20, 7, 2, True, 1); self.crate(9, 24, 7, 1, True, 2); b(5, 20, 7, 2, 2, 1, METAL); self.put(4, 21, 7, METAL); b(7, 23, 6, 1, 1, 1, PAD)
        self.house_(18, 17, 7, 9, 13, PLASTER, 7, 2, 2); b(20, 19, 13, 3, 5, 3, METAL); b(20, 19, 15, 3, 5, 1, TRIM); b(21, 21, 16, 1, 1, 4, METAL); b(20, 21, 18, 3, 1, 1, METAL); b(18, 21, 13, 1, 1, 1, WOOD)

    def moves(self):
        for x in (29, 33): self.box(x, 13, 13, 1, 1, 5, METAL)
        self.box(29, 13, 17, 5, 1, 1, METAL); self.crate(27, 12, 10, 1, True, 1)


class Fair(Map):
    name, new, start = 'funfair', 'the big wheels turn: ride them', (3, 3, 7)
    labels = (('big wheel', 34, 5), ('big wheel', 8, 37), ('big top', 21, 21), ('roller coaster', 21, 8), ('slide', 9, 9), ('stalls', 4, 9.5), ('stalls', 38, 32.5))
    hub, reach = (33, 5, 16), 8.5

    def still(self):
        b = self.box
        self.disc(C, C, 10.3, 4, 2, lambda x, y, d: TRIM if d > 9.3 else CONCRETE); self.disc(C, C, 6.5, 0, 4, BRICK)
        stripe = lambda x, y, d: CLOTH if int((math.atan2(y, x) + math.pi) / (math.pi / 6) + .5) % 2 == 0 else CLOTH2
        self.disc(C, C, 7.4, 6, 2, stripe)
        for k in range(7): self.disc(C, C, 7.4 - k, 8 + k, 1, stripe)
        b(21, 21, 15, 1, 1, 4, METAL); b(20, 21, 18, 3, 1, 1, BULB)
        for a in range(8): self.put(round(C + 7.4 * math.cos(a * math.pi / 4)), round(C + 7.4 * math.sin(a * math.pi / 4)), 8, BULB)
        for x in (13, 29): self.put(x, 21, 5, PAD)
        # stalls, and the slide
        self.house_(0, 0, 13, 12, 7, PLASTER)
        for x, y in ((0, 8), (7, 0)):
            b(x, y, 7, 4, 1, 2, WOOD); b(x, y + 1, 7, 4, 2, 1, WOOD)
            for i in range(5): b(x + i, y, 9, 1, 4, 1, CLOTH if i % 2 else CLOTH2)
            b(x + 4, y + 3, 7, 1, 1, 2, BULB); b(x, y + 3, 7, 1, 1, 2, BULB)
        self.disc(9, 8, 1.5, 7, 9, CLOTH); self.disc(9, 8, 1.5, 15, 1, TRIM); self.disc(9, 8, 1.0, 16, 1, CLOTH2); self.put(9, 8, 17, BULB)
        for k in range(32):
            a = k * math.pi / 8 - 2.2
            for r in (2.3, 3.0): self.put(round(9 + r * math.cos(a)), round(8 + r * math.sin(a)), 7 + k // 4, TRIM)
        # the coaster
        for k in range(720):
            a = k * math.pi / 360; z = round(9.5 + 2.5 * math.cos(2 * a + .9))
            for r in (12.3, 13.0, 13.7): x, y = round(C + r * math.cos(a)), round(C + r * math.sin(a)); self.put(x, y, z, TUBE if r != 13.0 else METAL)
            if k % 45 == 20: x, y = round(C + 13 * math.cos(a)), round(C + 13 * math.sin(a)); b(x, y, 0, 1, 1, z, METAL)
        # what the wheel stands on
        self.house_(25, 0, 18, 11, 6, PLASTER); X, Y, Z = self.hub
        for y in (Y - 3, Y + 3):
            for k in range(Z - 5): s = round(k * .45); self.put(X - 5 + s, y, 6 + k, METAL); self.put(X + 5 - s, y, 6 + k, METAL)
            b(X, y, Z, 1, 1, 1, BULB)
        b(X, Y - 3, Z, 1, 7, 1, METAL); b(40, 8, 6, 3, 3, 3, WOOD); b(40, 8, 8, 3, 3, 1, TRIM); self.put(27, 9, 5, PAD)

    def moves(self):
        X, Y, Z = self.hub; R = self.reach
        for y in (Y - 2, Y + 2):
            for k in range(360): a = k * math.pi / 180; self.put(round(X + R * math.cos(a)), y, round(Z + R * math.sin(a)), TUBE)
            for k in range(8):
                a = k * math.pi / 4 + .2
                for q in range(1, 8): self.put(round(X + q * math.cos(a)), y, round(Z + q * math.sin(a)), METAL)
                self.put(round(X + R * math.cos(a)), y, round(Z + R * math.sin(a)), BULB)
        for k in range(8):
            a = k * math.pi / 4 + .2; x, z = round(X + R * math.cos(a)), round(Z + R * math.sin(a))
            self.box(x - 1, Y - 1, z - 1, 3, 3, 1, WOOD); self.box(x + 1, Y - 1, z, 1, 3, 1, CLOTH)


class Works(Map):
    name, new, start = 'factory', 'chimneys puff: get blown to the top', (3, 2, 7)
    labels = (('saw-tooth roof', 9, 8), ('boiler house', 35, 8.6), ('chimney', 39, 3), ('flue', 31, 4), ('silos', 21, 16), ('conveyor', 3, 21), ('conveyor', 39, 21), ('pipes', 14, 14))

    def still(self):
        b = self.box
        self.house_(1, 1, 16, 12, 7, BRICK, 0, 4, 1); b(1, 1, 3, 16, 12, 1, BRICK)
        for t in range(4):
            for k in range(3): b(1 + t * 4 + k, 5, 7, 1, 8, 3 - k, WINDOW if k == 0 else METAL); b(1 + t * 4 + k, 5, 9 - k, 1, 8, 1, TRIM if k == 0 else METAL)
        self.prop(2, 12, 1, 7)
        self.house_(28, 1, 14, 11, 8, BRICK, 0, 3, 1)
        self.disc(38, 4, 1.5, 8, 16, BRICK); self.disc(38, 4, 1.5, 23, 1, TRIM); self.put(38, 4, 23, VENT)
        for z in (13, 18): self.disc(38, 4, 2.9, z, 1, TRIM); self.disc(38, 4, 1.5, z, 1, BRICK)
        b(33, 3, 13, 3, 3, 1, TRIM); b(34, 4, 13, 1, 1, 1, PAD); b(40, 2, 20, 1, 1, 1, WOOD); b(40, 3, 21, 1, 1, 1, WOOD)
        for x, y in ((30, 3), (32, 8)): b(x, y, 8, 3, 3, 2, METAL); b(x, y, 9, 3, 3, 1, TRIM); self.put(x + 1, y + 1, 9, VENT)
        # silos
        top = lambda r: lambda x, y, d: TRIM if d > r - 1 else CONCRETE
        self.disc(C, C, 4.3, 0, 11, PLASTER); self.disc(C, C, 4.3, 11, 1, top(4.3)); self.disc(C, C, 2.5, 12, 1, METAL); self.disc(C, C, 1.5, 13, 1, TRIM); b(21, 21, 14, 1, 1, 5, METAL)
        self.disc(12, 21, 3.5, 0, 8, METAL); self.disc(12, 21, 3.5, 8, 1, top(3.5)); self.disc(20, 12, 2.9, 0, 9, METAL); self.disc(20, 12, 2.9, 9, 1, top(2.9)); self.put(12, 21, 8, PAD); b(19, 11, 10, 2, 2, 1, WOOD)
        # conveyors
        for y in range(13, 31):
            z = round(7 + 4 * math.sin((y - 12) / 19 * math.pi)); b(2, y, z, 1, 1, 1, TRIM); b(3, y, z, 2, 1, 1, BELT); b(5, y, z, 1, 1, 1, TRIM)
            if y % 6 == 3: b(3, y, 0, 2, 1, z, METAL)
        for x in range(17, 28): z = 8 if x > 22 else 7; b(x, 3, z, 1, 1, 1, TRIM); b(x, 4, z, 1, 1, 1, BELT); b(x, 5, z, 1, 1, 1, TRIM)
        b(22, 4, 0, 1, 1, 7, METAL)
        # pipes
        b(8, 13, 5, 2, 9, 2, PIPE); b(12, 13, 9, 1, 5, 1, PIPE); b(15, 13, 6, 1, 3, 1, PIPE); b(15, 15, 6, 4, 1, 1, PIPE); b(16, 21, 8, 1, 1, 1, PIPE); b(24, 12, 7, 4, 2, 1, PIPE); b(20, 15, 8, 2, 2, 1, PIPE); b(27, 11, 7, 1, 3, 1, PIPE)


ALL = dict(yard=Yard, docks=Docks, funfair=Fair, factory=Works)


# ---------------------------------------------------------------- can it be crossed?
def nav(m):
    """SprayNav.cs over again, with nothing moving. Returns: spots, edges."""
    b = np.where(m.moving, 0, m.b); solid = lambda x, y, z: 0 <= x < SIZE and 0 <= y < SIZE and 0 <= z < TALL and b[x, y, z] > 0
    free = lambda x, y, lo, hi: not any(solid(x, y, z) for z in range(lo, hi + 1)); ways = ((1, 0), (-1, 0), (0, 1), (0, -1))
    spots = {(x, y, z) for z in range(2, TALL) for x in range(SIZE) for y in range(SIZE) if solid(x, y, z - 1) and free(x, y, z, z + 1)}; out = {}
    def arc(x0, y0, x1, y1, lo, hi):
        n = max(abs(x1 - x0), abs(y1 - y0)) * 2; return all(free(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n), lo, hi) for i in range(1, n))
    for x, y, z in spots:
        e = out[x, y, z] = []
        if b[x, y, z - 1] in (PAD, VENT):
            if free(x, y, z, z + 7): e += [q for q in ((x + i, y + j, z + k) for i in range(-5, 6) for j in range(-5, 6) for k in range(-2, 6) if i or j) if q in spots and free(q[0], q[1], q[2], z + 7) and arc(x, y, q[0], q[1], z + max(q[2] - z, 0) + 1, z + 7)]
            continue
        for i, j in ways:
            n = (x + i, y + j)
            if (*n, z) in spots: e.append((*n, z))
            elif free(*n, z, z + 1):
                k = z - 1
                while k > 1 and not solid(*n, k):
                    if (*n, k) in spots: e.append((*n, k)); break
                    k -= 1
            if not free(x, y, z, z + 3): continue
            for far in range(1, 7):
                t = (x + i * far, y + j * far)
                for up in range(3 if far <= 3 else 2, -6, -1):
                    if up == 0 and far == 1 or up < 0 and far < 3 or far > (5 if up > 0 else 6): continue
                    if (*t, z + up) in spots and free(*t, z + up, z + 3) and (up < 2 or free(t[0] - i, t[1] - j, z + 4, z + up + 1)): e.append((*t, z + up))
                if not free(*t, z, z + 3): break
    return spots, out


def reach(start, edges):
    seen, todo = {start}, [start]
    while todo:
        for q in edges.get(todo.pop(), ()):
            if q not in seen: seen.add(q); todo.append(q)
    return seen


def check(m):
    spots, edges = nav(m); a = tuple(m.start); z = (SIZE - 1 - a[0], SIZE - 1 - a[1], a[2]); back = {}
    for p, e in edges.items():
        for q in e: back.setdefault(q, []).append(p)
    both = reach(a, edges) & reach(z, back) & reach(a, back); lost = sorted(spots - both); paint = sum(m.bare(*map(int, c)) for c in np.argwhere((m.b > 0) & (m.b != PAD) & (m.b != VENT)) if c[2] > 0)
    return dict(start=a in spots, across=z in both, reachable=round(len(both) / len(spots), 3), places=len(spots), paintable=paint, even=bool((m.b == m.b[::-1, ::-1]).all())), lost


if __name__ == '__main__':
    for n in sys.argv[1:] or ALL: r, lost = check(ALL[n]()); print(n, r, 'not reached:', lost[:: max(1, len(lost) // 12)], flush=True)
