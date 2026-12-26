"""The buildings with a name. Each is made round the middle of its lot with its front to the north, and turned into place by city.py.
Every sign and window that throws light on the street is also written down in p.lights (x, y, z, colour, how strong), for light.py."""
from bench import *

GOLD, NIGHT = '#e8b24a', '#191b20'


class Place(Piece):
    def __init__(self, name):
        super().__init__(name)
        self.lights = []

    def light(self, x, y, z, col, strong=1.0): self.lights.append((x, y, z, kit.rgb(col), strong))

    def sign(self, text, x, y, z, size, col, kind='Neon', deep=0.12, back=None, wide=None, turn=0, light=1.0, seed=0.0, fine=2):
        """Letters on the front (or turned). back: the colour of a board behind them."""
        m = put(x, z, turn, y)
        words(self, text, size, m, kind, col, deep=deep, seed=seed, fine=fine)
        if back:
            w = wide or len(text) * size * 0.72
            self.box((0, 0.13, 0), (w, 0.16, size * 1.35), 'Metal', back, bevel=0.03, seg=1, m=m)
        if light:
            a = math.radians(turn)
            self.light(x + 2 * math.sin(a), y, z + 2 * math.cos(a), col, light)

    def neon(self, pts, col, r=0.05, seed=0.0, light=0.0):
        """A tube of light through these spots of the city."""
        key = (self.part, 'Neon')
        n = len(self.bins.get(key, {'uv': []})['uv'])
        self.tube([G(*q) for q in pts], r, 'Neon', col, seg=5)
        uv = self.bins[key]['uv']
        for i in range(n, len(uv)): uv[i] = (seed, 1.0)
        if light:
            q = pts[len(pts) // 2]; self.light(*q, col, light)

    def hoop(self, x, y, z, r, col, thick=0.05, seg=24, seed=0.0, start=0.0, end=360.0):
        self.neon([(x + r * math.cos(math.radians(start + (end - start) * i / seg)), y + r * math.sin(math.radians(start + (end - start) * i / seg)), z) for i in range(seg + 1)], col, thick, seed)

    def column(self, x, z, h, r, col, y=0.0):
        self.lathe([(0, 0), (r * 1.35, 0), (r * 1.35, r * 0.5), (r * 1.05, r * 0.8), (r, r), (r * 0.97, h * 0.4), (r * 0.84, h - r * 1.2), (r * 1.15, h - r * 0.7), (r * 1.3, h - r * 0.5), (r * 1.3, h), (0, h)], 'Stone', col, c=G(x, y, z), seg=14)

    def cornice(self, x0, z0, x1, z1, y, out, tall, col, kind='Stone'):
        self.block((x0 + x1) / 2, y, (z0 + z1) / 2, x1 - x0 + 2 * out, tall, z1 - z0 + 2 * out, kind, col, bevel=0.06)

    def roof(self, x0, z0, x1, z1, y, col='#2a2c30', wall='#8a857a', tall=0.9, n=3, seed=1):
        """What's on a flat roof: a wall round it, machines, a tank."""
        self.flat(x0, z0, x1, z1, y, 'Tar', col)
        for a, b, c, d in ((x0, z0, x1, z0 + 0.35), (x0, z1 - 0.35, x1, z1), (x0, z0 + 0.35, x0 + 0.35, z1 - 0.35), (x1 - 0.35, z0 + 0.35, x1, z1 - 0.35)):
            self.block((a + c) / 2, y, (b + d) / 2, c - a, tall, d - b, 'Stone', wall)
        for i in range(n):
            x, z = x0 + 3 + (x1 - x0 - 6) * chance(seed, i), z0 + 3 + (z1 - z0 - 6) * chance(seed, i, 7)
            if chance(seed, i, 3) < 0.7:
                w = 1.6 + 1.6 * chance(seed, i, 4)
                self.block(x, y + 0.2, z, w, 1.3, 1.5, 'Metal', '#7d838a', bevel=0.05)
                self.cyl(G(x, y + 1.52, z), 0.5, 0.06, 'Metal', '#3a3e44', seg=14)
                self.block(x, y + 0.45, z + 0.78, w * 0.8, 0.8, 0.03, 'Metal', '#30343a')
            else:
                for dx in (-0.8, 0.8):
                    for dz in (-0.8, 0.8): self.block(x + dx, y, z + dz, 0.12, 1.6, 0.12, 'Metal', '#4c5157')
                self.cyl(G(x, y + 2.9, z), 1.3, 2.6, 'Wood', '#6b4a30', seg=16); self.cyl(G(x, y + 4.55, z), 1.42, 0.8, 'Metal', '#4c5157', r2=0.1, seg=16)

    def dish(self, x, y, z, r, col, seg=24):
        self.lathe([(0, 0), (r, 0), (r * 0.98, 0.10), (0, 0.10)], 'Glow', col, c=G(x, y, z), seg=seg)


def bank():
    """46 by 29, 16 high: columns, a gable, and CITY BANK in gold."""
    p = Place('Bank'); W, D, H, S = 23, 14.5, 16, '#b9ae98'
    p.walls(-W, -D, W, D - 12, 0, H, 'Flats', S, cell=3.4); p.walls(-W, D - 12, W, D - 3.4, 0, 11.2, 'Flats', S, cell=3.4)
    p.block(0, 0, D - 1.7, 2 * W, 0.7, 3.4, 'Stone', kit.shade(S, 0.75))
    for i in range(10):
        if i in (4, 5): continue
        p.column(-W + 1.7 + i * (2 * W - 3.4) / 9, D - 1.1, 10.4, 0.62, kit.shade(S, 1.08), y=0.7)
    for x in (-2.7, 2.7): p.column(x, D - 1.1, 10.4, 0.62, kit.shade(S, 1.08), y=0.7)
    p.block(0, 11.1, D - 6, 2 * W, 1.9, 12, 'Stone', S, bevel=0.05); p.cornice(-W, -D, W, D, 13.0, 0.0, 0.5, kit.shade(S, 1.1))
    g = [G(-13, 13.5, D), G(13, 13.5, D), G(0, 18.6, D)]; h = [G(-13, 13.5, D - 9), G(13, 13.5, D - 9), G(0, 18.6, D - 9)]
    p.mesh(g + h, [(0, 1, 2), (1, 4, 5, 2), (0, 2, 5, 3), (4, 3, 5)], 'Stone', kit.shade(S, 1.05), smooth=0)
    for a, b in (((-13.3, 13.6), (0, 18.9)), ((0, 18.9), (13.3, 13.6))): p.tube([G(a[0], a[1], D + 0.05), G(b[0], b[1], D + 0.05)], 0.26, 'Stone', kit.shade(S, 1.2), seg=6)
    p.cyl(G(0, 15.6, D + 0.05), 1.35, 0.2, 'Metal', GOLD, seg=28, rot=(90, 0, 0)); p.sign('$', 0, 15.6, D + 0.2, 1.9, '#2a2114', kind='Plain', light=0)
    p.sign('CITY BANK', 0, 12.05, D + 0.1, 1.5, '#ffd27a', kind='Glow', light=1.3, fine=3); p.light(-12, 9, D + 2, '#ffcf8a', 0.9); p.light(12, 9, D + 2, '#ffcf8a', 0.9)
    # The hall behind the columns, all lit, and its doors.
    p.face((W - 1, D - 3.35), (-W + 1, D - 3.35), 0.7, 10.9, 'Shop', '#ffd9a0', gloss=0.6)
    p.block(0, 0.7, D - 3.2, 5.0, 6.2, 0.5, 'Stone', kit.shade(S, 0.9), bevel=0.05); p.block(0, 0.7, D - 3.0, 3.4, 5.2, 0.4, 'Metal', '#a8803a', bevel=0.05)
    for x in (-0.8, 0.8):
        for y in (1.2, 2.8, 4.4): p.block(x, y, D - 2.78, 1.2, 1.2, 0.06, 'Metal', '#7d5c26', bevel=0.03)
    for x in (-3.6, 3.6): p.ball(G(x, 4.4, D - 2.6), 0.3, 'Lamp', '#ffd9a0', seg=12)
    p.block(W - 3, 9.0, D + 0.12, 0.9, 0.9, 0.35, 'Metal', '#8d949c', bevel=0.05); p.ball(G(W - 3, 9.45, D + 0.38), 0.24, 'Red', '#ffffff', seg=10)  # the alarm
    p.roof(-W, -D, W, D - 12, H, wall=kit.shade(S, 0.9), n=4, seed=10); p.flat(-W, D - 12, W, D, 13.5, 'Tar', '#2a2c30')
    return p


def jeweller():
    """12 high: black stone, bright windows and a diamond of light on the roof."""
    p = Place('Jeweller'); W, D, H, S = 23, 14.5, 12, '#24262e'
    p.walls(-W, -D, W, D, 0, H, 'Tile', S)
    for i in range(7):
        x = -19.2 + 6.4 * i
        if i == 3: continue
        p.face((x + 2.3, D + 0.02), (x - 2.3, D + 0.02), 0.7, 5.0, 'Shop', '#cfe6ff')
        for a in (-2.4, 2.4): p.block(x + a, 0.4, D + 0.10, 0.2, 4.9, 0.3, 'Metal', GOLD)
        p.block(x, 5.0, D + 0.10, 5.0, 0.25, 0.34, 'Metal', GOLD); p.block(x, 0.4, D + 0.10, 5.0, 0.3, 0.34, 'Metal', GOLD)
        p.light(x, 2.5, D + 1.5, '#cfe6ff', 0.55)
    p.block(0, 0, D + 0.05, 5.4, 6.4, 0.5, 'Metal', GOLD, bevel=0.06); p.face((2.0, D + 0.32), (-2.0, D + 0.32), 0.1, 5.4, 'Shop', '#ffe6b8')
    p.sign('DIAMOND ROW', 0, 8.0, D + 0.25, 2.1, '#9fe8ff', light=1.6, back='#101218', wide=22, fine=3)
    p.neon([(-W + 0.4, 6.4, D + 0.1), (W - 0.4, 6.4, D + 0.1)], '#ff7ad9', 0.06); p.neon([(-W + 0.4, 10.6, D + 0.1), (W - 0.4, 10.6, D + 0.1)], '#9fe8ff', 0.06)
    p.roof(-W, -D, W, D, H, wall='#30323a', n=3, seed=11)
    y, z = H + 5.4, D - 2.0  # the diamond
    top, mid_, low = [(-1.9, 2.3), (0, 2.3), (1.9, 2.3)], [(-3.6, 0.7), (-1.5, 0.7), (1.5, 0.7), (3.6, 0.7)], (0, -3.6)
    lines = [(top[0], top[2]), (mid_[0], mid_[3]), (top[0], mid_[0]), (top[2], mid_[3]), (mid_[0], low), (mid_[3], low), (mid_[1], low), (mid_[2], low), (top[0], mid_[1]), (top[1], mid_[1]), (top[1], mid_[2]), (top[2], mid_[2])]
    for dz in (0.15, -0.15):
        for a, b in lines: p.neon([(a[0], y + a[1], z + dz), (b[0], y + b[1], z + dz)], '#bff2ff', 0.09, seed=0.31)
    p.block(0, H, z, 0.4, 2.0, 0.4, 'Metal', '#3a3e44'); p.light(0, 8, D + 5, '#9fe8ff', 1.2)
    for x in (-3, 3): p.tube([G(x, H, z - 1.5), G(x * 0.5, y, z - 0.2)], 0.08, 'Metal', '#3a3e44', seg=6)
    return p


def casino():
    """19 high: as many lights as fit."""
    p = Place('Casino'); W, D, H = 23, 14.5, 19
    p.walls(-W, -D, W, D - 2, 0, H, 'Flats', '#5a2433', cell=3.6)
    p.block(0, 6.6, D - 3, 2 * W, 1.6, 6, 'Metal', '#8a6428', bevel=0.1)
    p.face((W, D - 1.95), (-W, D - 1.95), 0, 6.6, 'Shop', '#ffc26a')
    for i in range(8): p.column(-W + 1.2 + i * (2 * W - 2.4) / 7, D - 0.7, 6.6, 0.45, '#c79a4a')
    for i in range(46):  # bulbs round the edge of the roof over the door
        for y in (6.75, 8.05): p.ball(G(-22.5 + i, y, D + 0.05), 0.11, 'Neon', ('#ffd67a', '#ff9a4a')[i % 2], seg=6)
    p.sign('LUCKY EIGHT', 0, 10.6, D - 1.6, 3.4, '#ff3d6e', light=2.4, seed=0.11, fine=3)
    p.sign('CASINO', 0, 7.4, D + 0.1, 1.15, '#ffe08a', light=1.4, fine=2)
    # Rays of light up the front, and a fan of cards on the roof.
    for i in range(13):
        a = math.radians(-66 + 11 * i); c = ('#ff3d6e', '#ffb52e', '#38d6ff')[i % 3]
        p.neon([(4.5 * math.sin(a) * 1.9, 13, D - 1.85), (22 * math.sin(a), min(H - 0.3, 13 + 7.5 * math.cos(a)), D - 1.85)], c, 0.07, seed=0.02 * i + 0.4)
    p.roof(-W, -D, W, D - 2, H, wall='#7a5a2a', n=3, seed=12)
    for i, a in enumerate((-32, -11, 11, 32)):
        m = put(0, D - 4.5, 0, H + 0.2) @ kit.turn(0, a, 0) @ Matrix.Translation((0, 0.1 * i, 5.2))
        p.box((0, 0, 0), (3.2, 0.14, 4.6), 'Glow', '#8f8a80', bevel=0.05, seg=1, m=m)
        words(p, 'A8K8'[i], 1.9, m @ Matrix.Translation((0, -0.1, 0.2)), 'Neon', ('#e01f3d', '#20222a')[i % 2], deep=0.06, fine=2)
        for s in (-1, 1): p.tube([m @ Vector((s * 1.65, -0.05, -2.35)), m @ Vector((s * 1.65, -0.05, 2.35))], 0.05, 'Neon', '#ffd67a', seg=5)
    p.light(0, 12, D + 5, '#ff5a7a', 2.2); p.light(-15, 6, D + 2, '#ffc26a', 1.3); p.light(15, 6, D + 2, '#ffc26a', 1.3)
    for s in (-1, 1):  # two towers of rings
        p.cyl(G(s * (W - 2.2), H / 2 + 1.5, D - 1.8), 1.5, H + 3, 'Metal', '#8a6428', seg=16)
        for j in range(9): p.ring(G(s * (W - 2.2), 9.5 + 1.35 * j, D - 1.8), 1.56, 0.06, 'Neon', ('#ff3d6e', '#38d6ff')[j % 2], seg=16, sides=5)
    return p


def museum():
    p = Place('Museum'); W, D, H, S = 23, 14.5, 14, '#a9a294'
    p.walls(-W, -D, W, D - 2.6, 0, H, 'Stone', S)
    p.block(0, 0, D - 1.3, 2 * W, 0.6, 2.6, 'Stone', kit.shade(S, 0.8))
    for i in range(8): p.column(-10.5 + 3.0 * i, D - 1.0, 9.6, 0.55, kit.shade(S, 1.1), y=0.6)
    p.block(0, 10.2, D - 2.5, 26, 2.4, 5, 'Stone', kit.shade(S, 1.05), bevel=0.06); p.block(0, 12.6, D - 2.5, 27, 0.5, 5.6, 'Stone', kit.shade(S, 1.15), bevel=0.05)
    p.face((11.5, D - 2.55), (-11.5, D - 2.55), 0.6, 10.2, 'Shop', '#ffe0b0')
    p.sign('CITY MUSEUM', 0, 11.35, D + 0.12, 1.3, '#ffe9c2', kind='Glow', light=1.0, fine=2)
    for s in (-1, 1):
        for i in range(3): p.block(s * (14.0 + 3.2 * i), 2.0, D - 2.6, 1.6, 7.5, 0.24, 'Pane', '#8fa3b0'); p.block(s * (14.0 + 3.2 * i), 1.6, D - 2.5, 2.2, 0.4, 0.6, 'Stone', kit.shade(S, 1.1))
        p.block(s * 12.6, 3.4, D - 0.35, 1.7, 6.0, 0.06, 'Cloth', '#7a1f2c' if s < 0 else '#1f3f6a'); p.sign('MUMMY' if s < 0 else 'GOLD', s * 12.6, 6.4, D - 0.28, 0.42, '#f0d890', kind='Plain', deep=0.03, light=0)
        p.light(s * 12, 5, D + 2, '#ffe0b0', 0.8)
    p.roof(-W, -D, W, D - 2.6, H, wall=S, n=2, seed=13)
    p.lathe([(7.0, 0), (7.0, 3.2), (6.6, 3.4), (6.4, 4.0), (5.6, 6.4), (3.8, 8.4), (1.5, 9.4), (0.9, 9.6), (0.9, 11.0), (0, 12.0)], 'Metal', '#4f7a6c', c=G(0, H, -1), seg=28)
    for i in range(14):
        a = math.tau * i / 14; p.column(7.05 * math.cos(a), -1 + 7.05 * math.sin(a), 3.0, 0.24, S, y=H)
    return p


def depot():
    p = Place('Depot'); W, D, H = 23, 14.5, 9
    p.walls(-W, -D, W, D, 0, H, 'Concrete', '#747a80')
    for i in range(5):  # doors for lorries
        x = -17.6 + 8.8 * i
        p.block(x, 0, D - 0.1, 6.0, 5.6, 0.4, 'Metal', '#4c535c', bevel=0.03)
        for j in range(9): p.block(x, 0.15 + 0.6 * j, D + 0.12, 5.4, 0.5, 0.1, 'Metal', ('#6b747e', '#8b939b')[i == 2])
        for j in range(8): p.block(x - 2.8 + 0.8 * j, 5.6, D + 0.02, 0.8, 0.5, 0.5, 'Plain', ('#e0a91c', '#17181b')[j % 2])
        p.block(x, 6.5, D + 0.25, 0.7, 0.18, 0.7, 'Metal', '#23262b'); p.block(x, 6.42, D + 0.3, 0.5, 0.08, 0.5, 'Lamp', '#ffe2b0'); p.light(x, 6, D + 1.5, '#ffd9a0', 0.7)
        p.sign(str(i + 1), x + 3.75, 3.2, D + 0.05, 1.3, '#e0a91c', kind='Plain', light=0, deep=0.04)
    p.sign('ARMOURED DEPOT', 0, 7.75, D + 0.25, 1.25, '#ffb52e', light=1.3, back='#1a1c20', wide=17, fine=2)
    p.roof(-W, -D, W, D, H, wall='#5d636a', n=6, seed=14)
    return p


def auction():
    """15 high: glass from side to side, and what's for sale behind it."""
    p = Place('Auction'); W, D, H = 23, 14.5, 15
    p.walls(-W, -D, W, D, 0, H, 'Stone', '#c7bca6')
    p.face((W - 4, D + 0.04), (-W + 4, D + 0.04), 0.3, 10.8, 'Shop', '#ffdca6')
    for i in range(9): p.block(-W + 4 + i * (2 * W - 8) / 8, 0, D + 0.1, 0.28, 11, 0.4, 'Metal', '#2a2520')
    for y in (3.8, 7.4, 10.8): p.block(0, y, D + 0.1, 2 * W - 8, 0.22, 0.36, 'Metal', '#2a2520')
    for s in (-1, 1): p.block(s * (W - 2), 0, D - 0.3, 4, H + 1.4, 1.0, 'Stone', '#d8cdb6', bevel=0.08); p.sign('HG', s * (W - 2), 8.0, D + 0.24, 1.6, GOLD, kind='Metal', light=0); p.light(s * 12, 4, D + 2, '#ffdca6', 1.2)
    p.block(0, 3.9, D + 0.5, 7.5, 0.3, 1.4, 'Metal', '#7a1f2c', bevel=0.05)
    p.sign('HAMMER & SONS', 0, 12.9, D + 0.15, 1.75, '#ffcf7a', light=1.5, fine=3); p.sign('AUCTION HOUSE', 0, 11.45, D + 0.15, 0.62, '#fff0d0', kind='Glow', light=0)
    p.roof(-W, -D, W, D, H, wall='#c7bca6', n=4, seed=15)
    m = put(0, D - 4, 0, H + 4.6) @ kit.turn(0, 28, 0)  # a hammer that nods, in light
    p.cyl((0, 0, 0), 1.15, 4.2, 'Wood', '#7a4a28', seg=18, rot=(0, 90, 0), m=m)
    for x in (-1.5, 1.5): p.ring((x, 0, 0), 1.18, 0.09, 'Neon', '#ffcf7a', seg=20, sides=5, rot=(0, 90, 0), m=m)
    p.cyl((0, 0, -3.0), 0.28, 5.0, 'Wood', '#8a5a34', seg=10, m=m)
    return p


def police():
    """40 by 24, 11 high."""
    p = Place('PoliceHouse'); W, D, H, S = 20, 12, 11, '#7f8894'
    p.walls(-W, -D, W, D, 0, H, 'Flats', S, cell=3.3)
    p.block(0, 0, D, 2 * W + 0.1, 0.9, 0.4, 'Stone', '#565d66'); p.block(0, 4.1, D, 2 * W + 0.1, 0.35, 0.4, 'Stone', '#9aa2ac')
    p.block(0, 0, D + 0.1, 8.4, 5.2, 0.7, 'Stone', '#9aa2ac', bevel=0.06); p.face((2.2, D + 0.47), (-2.2, D + 0.47), 0, 3.6, 'Shop', '#cfe0ff')
    p.sign('POLICE', 0, 4.45, D + 0.55, 0.95, '#eaf2ff', kind='Glow', light=0, fine=2)
    for s in (-1, 1): p.ball(G(s * 3.4, 3.2, D + 0.8), 0.42, 'Glow', '#2a62ff', seg=14); p.light(s * 3.4, 3.2, D + 1.5, '#3a6cff', 1.0)
    p.sign('CITY POLICE', 0, 8.9, D + 0.15, 1.9, '#4a86ff', light=1.8, fine=3)
    for s in (-1, 1):
        for i in range(2): x = s * (8.2 + 6.4 * i); p.block(x, 0, D + 0.05, 5.2, 3.6, 0.3, 'Metal', '#39424e', bevel=0.03); [p.block(x, 0.1 + 0.5 * j, D + 0.22, 4.8, 0.42, 0.06, 'Metal', '#5a6572') for j in range(7)]
    p.roof(-W, -D, W, D, H, wall='#6a727c', n=0, seed=21)
    p.cyl(G(8, H + 0.6, -1), 6.0, 0.4, 'Concrete', '#4c5157', seg=28); p.ring(G(8, H + 0.82, -1), 5.0, 0.05, 'Neon', '#ffd23a', seg=28, sides=4)
    words(p, 'H', 5.0, put(8, -1, 0, H + 0.84) @ kit.turn(-90, 0, 0), 'Glow', '#c9cdd4', deep=0.03)
    p.tube([G(-14, H, -4), G(-14, H + 9, -4)], 0.09, 'Metal', '#8d949c', seg=6); p.ball(G(-14, H + 9.1, -4), 0.2, 'Beacon', '#ff2a1c', seg=8)
    for y in (3, 5, 7): p.tube([G(-14 - 1.2 + 0.1 * y, H + y, -4), G(-14 + 1.2 - 0.1 * y, H + y, -4)], 0.04, 'Metal', '#8d949c', seg=5)
    return p


def gas():
    """The shop, 24 by 14 by 4.6. The roof over the pumps is a part of the block: see city.py."""
    p = Place('Gas'); W, D, H = 12, 7, 4.6
    p.walls(-W, -D, W, D, 0, H, 'Tile', '#c9cdd2')
    p.face((W - 1, D + 0.02), (-W + 5, D + 0.02), 0.5, 3.0, 'Shop', '#d6ecff'); p.block(-W + 2.6, 0, D, 3.0, 2.9, 0.2, 'Metal', '#39424e')
    p.block(0, 3.3, D + 0.15, 2 * W, 1.0, 0.4, 'Plain', '#b3262e'); p.neon([(-W, 3.2, D + 0.38), (W, 3.2, D + 0.38)], '#38d6ff', 0.05); p.neon([(-W, 4.4, D + 0.38), (W, 4.4, D + 0.38)], '#ff3d4e', 0.05)
    p.sign('OCTANE 24H', 1.5, 3.8, D + 0.42, 0.75, '#ffffff', kind='Glow', light=0); p.light(0, 2.5, D + 2, '#bfe4ff', 1.3)
    p.roof(-W, -D, W, D, H, wall='#8a8f96', tall=0.5, n=3, seed=20)
    return p


def diner():
    p = Place('Diner'); W, D, H = 12, 7, 5
    p.walls(-W, -D, W, D, 0, H - 0.5, 'Chrome', '#c3c9d0')
    for a, b in (((W - 0.6, D + 0.02), (-W + 0.6, D + 0.02)), ((-W - 0.02, D - 0.6), (-W - 0.02, -D + 3)), ((W + 0.02, -D + 3), (W + 0.02, D - 0.6))): p.face(a, b, 1.1, 3.2, 'Shop', '#ffc98a')
    p.block(0, 0.3, 0, 2 * W + 0.14, 0.4, 2 * D + 0.14, 'Plain', '#b3262e'); p.block(0, 3.35, 0, 2 * W + 0.5, 0.5, 2 * D + 0.5, 'Chrome', '#d8dde4', bevel=0.12); p.block(0, 4.1, 0, 2 * W + 0.2, 0.9, 2 * D + 0.2, 'Chrome', '#c3c9d0', bevel=0.3)
    for y, c in ((3.95, '#ff3d6e'), (4.15, '#38d6ff')): p.neon([(W + 0.2, y, -D + 1), (W + 0.2, y, D + 0.2), (-W - 0.2, y, D + 0.2), (-W - 0.2, y, -D + 1)], c, 0.05)
    p.block(0, 0, D + 0.1, 3.0, 3.3, 0.5, 'Chrome', '#d8dde4', bevel=0.05); p.face((1.1, D + 0.37), (-1.1, D + 0.37), 0.1, 2.8, 'Shop', '#ffe0b0')
    p.sign('NIGHT OWL', 0, 6.7, D - 1.5, 2.0, '#ff4d7e', light=1.6, fine=3, seed=0.21); p.sign('DINER', 0, 5.45, D - 1.45, 0.9, '#7fe6ff', light=0.8)
    for s in (-1, 1): p.block(s * 5, 5.0, D - 1.7, 0.16, 2.6, 0.16, 'Metal', '#4c5157')
    p.light(-7, 2.5, D + 2, '#ffc98a', 1.0); p.light(7, 2.5, D + 2, '#ffc98a', 1.0)
    return p


def tower(n, tall):
    """An office tower with a base that fills its lot, 46 each way. Four sorts."""
    p = Place('Tower%d' % n); W, base_ = 23, 9.0
    stone, glass, glow = (('#8d8578', '#5f8fae', '#ffb060'), ('#4c5560', '#4f7f9a', '#58c8ff'), ('#6a5a4c', '#8a7a5a', '#ff7a4a'), ('#59606a', '#5a8a86', '#8affc0'))[n]
    p.walls(-W, -W, W, W, 5.0, base_, 'Flats', stone, cell=3.4)
    p.walls(-W + 0.5, -W + 0.5, W - 0.5, W - 0.5, 0, 5.0, 'Shop', glow)
    for i in range(10):
        u = -W + 0.6 + i * (2 * W - 1.2) / 9
        for x, z in ((u, -W + 0.5), (u, W - 0.5), (-W + 0.5, u), (W - 0.5, u)): p.block(x, 0, z, 1.1, 5.0, 1.1, 'Stone', kit.shade(stone, 1.1))
    p.cornice(-W, -W, W, W, 4.8, 0.0, 0.7, kit.shade(stone, 1.2)); p.cornice(-W, -W, W, W, base_, 0.0, 0.6, kit.shade(stone, 1.2)); p.flat(-W, -W, W, W, base_ + 0.62, 'Tar', '#2a2c30')
    names = ('ORION TRUST', 'MERIDIAN', 'KESSLER & CO', 'HALCYON')[n]
    for t in (0, 90, 180, 270): a = math.radians(t); p.sign(names, 23.1 * math.sin(a), 7.2, 23.1 * math.cos(a), 1.2, glow, light=0.8, turn=t, seed=0.0); [p.light(23 * math.sin(a) + k * 12 * math.cos(a) + 2 * math.sin(a), 3, 23 * math.cos(a) - k * 12 * math.sin(a) + 2 * math.cos(a), glow, 0.8) for k in (-1, 1)]
    if n == 0:  # steps
        steps = ((17, base_, tall * 0.62), (13, tall * 0.62, tall * 0.86), (8.5, tall * 0.86, tall * 1.08))
    elif n == 1: steps = ((16, base_, tall),)
    elif n == 2: steps = ((18, base_, tall * 0.75), (11, tall * 0.75, tall))
    else: steps = ((14.5, base_, tall * 1.05),)
    for w, y0, y1 in steps:
        p.walls(-w, -w, w, w, y0, y1, 'Office', glass, cell=1.7)
        k = max(4, int(w / 2.3))
        for i in range(k + 1):
            u = -w + 2 * w * i / k
            for x, z in ((u, -w - 0.1), (u, w + 0.1), (-w - 0.1, u), (w + 0.1, u)): p.block(x, y0, z, 0.35, y1 - y0 + (0.8 if n != 1 else 2.2), 0.35, 'Stone', stone)
        p.block(0, y1, 0, 2 * w + 0.5, 0.8, 2 * w + 0.5, 'Stone', kit.shade(stone, 1.15)); p.flat(-w, -w, w, w, y1 + 0.82, 'Tar', '#2a2c30')
        for s in ((-w, -w), (w, -w), (w, w), (-w, w)):
            if n in (1, 3): p.neon([(s[0] * 1.012, y0 + 0.6, s[1] * 1.012), (s[0] * 1.012, y1 + 1.0, s[1] * 1.012)], glow, 0.10)
        p.neon([(-w - 0.3, y1 + 0.9, -w - 0.3), (w + 0.3, y1 + 0.9, -w - 0.3), (w + 0.3, y1 + 0.9, w + 0.3), (-w - 0.3, y1 + 0.9, w + 0.3), (-w - 0.3, y1 + 0.9, -w - 0.3)], glow, 0.10)
    top = steps[-1][2]
    if n == 0: p.lathe([(3.2, 0), (2.6, 3), (1.2, 5), (0.25, 9), (0.05, 16)], 'Metal', '#8d949c', c=G(0, top + 0.8, 0), seg=10); p.ball(G(0, top + 17, 0), 0.4, 'Beacon', '#ff2a1c', seg=8)
    if n == 1: p.sign('24', 0, top + 5, 6, 7.0, '#58c8ff', light=0, deep=0.6); p.block(0, top + 0.8, 3, 9, 4, 5, 'Metal', '#4c5157')
    if n == 2: p.cyl(G(0, top + 2.4, 0), 5.0, 3.2, 'Metal', '#6d5a44', seg=20); p.ball(G(0, top + 4.6, 0), 0.4, 'Beacon', '#ff2a1c', seg=8)
    if n == 3:
        for i in range(4): p.block(-6 + 4 * i, top + 0.8, 0, 0.8, 5 + 2 * i, 18, 'Metal', '#4c535c')
        p.ball(G(6, top + 12.2, 0), 0.4, 'Beacon', '#ff2a1c', seg=8)
    return p


def container(n):
    """12.2 by 2.5 by 2.6, along x."""
    col = ('#8c3a2a', '#2a5a7a', '#3f6a3a', '#b08a2a', '#6a6f76', '#7a2f4a')[n % 6]
    p = Place('Container'); L, W, H = 6.1, 1.25, 2.6
    p.block(0, 0.06, 0, 2 * L - 0.1, H - 0.12, 2 * W - 0.12, 'Metal', col)
    for s in (-1, 1):
        for i in range(30): p.block(-L + 0.4 + i * 0.393, 0.2, s * (W - 0.05), 0.17, H - 0.4, 0.09, 'Metal', kit.shade(col, 1.12))
        for y in (0, H - 0.14): p.block(0, y, s * (W - 0.06), 2 * L, 0.14, 0.12, 'Metal', kit.shade(col, 0.8))
        for z in (-1, 1): p.block(s * (L - 0.07), 0, z * (W - 0.07), 0.14, H, 0.14, 'Metal', kit.shade(col, 0.8))
    for z in (-0.6, -0.25, 0.25, 0.6): p.block(L + 0.01, 0.15, z, 0.05, H - 0.3, 0.05, 'Metal', '#8d949c')
    return p


if __name__ == '__main__':
    kit.clear()
    todo = {'bank': bank, 'jeweller': jeweller, 'casino': casino, 'museum': museum, 'depot': depot, 'auction': auction, 'police': police, 'gas': gas, 'diner': diner,
            'tower0': lambda: tower(0, 50), 'tower1': lambda: tower(1, 45), 'tower2': lambda: tower(2, 42), 'tower3': lambda: tower(3, 48), 'container': lambda: container(1)}
    for n in sys.argv[1:] or todo:
        p = todo[n](); print(n, p.faces(), len(p.lights), 'lights', flush=True)
        show(p, n, view=(0.45, -1, 0.28), size=(760, 480), samples=6, world=0.5)
