"""The four floors: where the shoeboxes, the spots and everything to hide behind are. Only numbers, so that play.py can fight on them and rooms.py can draw them.

As in Sim/Field.cs: metres, x to the right, z towards the far end, a turn is clockwise. In here x counts from the middle of the floor.
A thing: (what it does, model, x, z, turn, half x, half z, round). What it does: 'breaks' and 'low' can be shot over and protect whoever is right behind them,
bazookas take the first apart; nobody sees through 'tall'.
"""
MID = -0.1
LEFT, RIGHT, NEAR, FAR = -1.8, 1.8, -1.95, 0.85


class Map:
    def __init__(self, name, spots, names, gates=((-1.34, -0.6), (1.34, -0.6)), centre=None):
        self.name, self.spots, self.names, self.gates, self.centre = name, spots, names, gates, centre
        self.boxes = [(-1.65, gates[0][1]), (1.65, gates[1][1])]
        self.things, self.land, self.labels = [], [], []
        for (x, z) in self.boxes: self.one('tall', 'Shoebox', x, z, 0, .170, .185)

    def one(self, does, model, x, z, turn=0, hx=.05, hz=.05, round_=False): self.things.append((does, model, x, z, turn, hx, hz, round_))

    def two(self, does, model, x, z, turn=0, hx=.05, hz=.05, round_=False):
        """The same for both: mirrored, or turned half round the centre if the map has one."""
        self.one(does, model, x, z, turn, hx, hz, round_)
        if self.centre is None: self.one(does, model, -x, z, -turn, hx, hz, round_)
        else: self.one(does, model, -x, 2 * self.centre - z, turn, hx, hz, round_)

    def wet(self, cell=.04):
        """What's under water while the tub runs over: everything that isn't land, as a few rectangles (x0, z0, x1, z1)."""
        if not self.land: return []
        w, d = round((RIGHT - LEFT) / cell), round((FAR - NEAR) / cell); at = lambda i, j: (LEFT + (i + .5) * cell, NEAR + (j + .5) * cell)
        g = [[not any(a <= at(i, j)[0] <= c and b <= at(i, j)[1] <= e for a, b, c, e in self.land) for i in range(w)] for j in range(d)]; out = []
        for j in range(d):
            for i in range(w):
                if not g[j][i]: continue
                n = 1
                while i + n < w and g[j][i + n]: n += 1
                m = 1
                while j + m < d and all(g[j + m][i:i + n]): m += 1
                for a in range(j, j + m): g[a][i:i + n] = [False] * n
                out.append((LEFT + i * cell, NEAR + j * cell, LEFT + (i + n) * cell, NEAR + (j + m) * cell))
        return out


def kitchen():
    m = Map('kitchen', [(-.80, .30), (0, -.70), (.80, .30)], ['cookies', 'cereal', 'cheese'])
    # Streets between the groceries: round the cereal in the middle, and between one side's food and the other's.
    m.two('tall', 'Cereal', -.34, -.22, 10, .160, .042)
    m.two('tall', 'Pancakes', -.36, -1.22, -12, .135, .037)
    m.one('tall', 'Detergent', 0, .34, 90, .155, .050)
    m.two('breaks', 'Eggs', -.50, -.70, 90, .135, .058)
    m.two('breaks', 'Eggs', -.47, .34, 90, .135, .058)
    m.two('tall', 'Soup', -.80, -.10, 0, .040, .040, True)
    m.two('tall', 'Beans', -.90, -.14, 0, .040, .040, True)
    m.two('low', 'Tuna', -1.14, .40, 0, .050, .050, True)
    m.two('low', 'Milk', -.62, -1.60, 14, .140, .050)
    m.two('low', 'Bread', -.92, -1.10, -58, .120, .060)
    m.one('tall', 'Soup', 0, -1.52, 0, .040, .040, True)
    m.labels = [('fridge', 1.18, 1.16), ('stove', -.35, 1.16), ('soup cans', -.98, -.27), ('egg box', .66, -.88), ('milk', .66, -1.76), ('cereal boxes', .10, .06)]
    return m


def bathroom():
    m = Map('bathroom', [(0, .42), (0, -.55), (0, -1.54)], ['towel', 'bath mat', 'washcloth'])
    m.land = [(-1.8, -1.95, -.92, .85), (.92, -1.95, 1.8, .85), (-.36, .14, .36, .72), (-.42, -.85, .42, -.25), (-.34, -1.81, .34, -1.27),
              (-.94, .34, .94, .50), (-.94, -.64, .94, -.46), (-.94, -1.62, .94, -1.46), (-.07, -.27, .07, .16), (-.07, -1.29, .07, -.83)]
    m.two('breaks', 'Rolls', -.33, -.37, 0, .052, .100)
    m.two('breaks', 'Rolls', -.33, -.73, 0, .052, .100)
    m.two('low', 'Soap', -.25, .60, 24, .048, .030)
    m.two('low', 'Soap', -.26, .24, -20, .048, .030)
    m.two('low', 'Soap', -.24, -1.72, 16, .048, .030)
    m.two('low', 'Soap', -.24, -1.36, -16, .048, .030)
    m.two('tall', 'Shampoo', -1.03, -.24, 0, .034, .034, True)
    m.two('low', 'Toothpaste', -1.03, -.86, 82, .105, .026)
    m.two('tall', 'Duck', -1.10, .12, 0, .075, .075, True)
    m.two('tall', 'Duck', -1.10, -1.24, 0, .075, .075, True)
    m.two('low', 'Toothpaste', -1.02, .62, 86, .105, .026)
    m.two('low', 'Toothpaste', -1.02, -1.78, 94, .105, .026)
    m.labels = [('bathtub', .55, 1.18), ('sponges', -.66, .58), ('comb', .20, -.05), ('toothbrushes', .66, -1.38), ('toilet rolls', .60, -.28)]
    return m


def bedroom():
    m = Map('bedroom', [(-.80, .36), (0, -.55), (.80, -1.46)], ['puzzle', 'platform', 'comic'], ((-1.34, -1.28), (1.34, .18)), centre=-.55)
    m.two('tall', 'Tunnel', 0, -.03, 0, .145, .100)
    m.two('breaks', 'Blocks', -.30, -.55, 0, .024, .110)
    m.two('breaks', 'Blocks', -.44, .40, 0, .024, .110)
    m.two('low', 'Crayons', -.86, .02, 8, .110, .032)
    m.two('tall', 'Books', -.98, -.58, 62, .105, .036)
    m.two('low', 'Car', -.76, -1.02, 32, .120, .050)
    m.two('tall', 'Ball', -.36, -1.56, 0, .085, .085, True)
    m.two('tall', 'Teddy', -1.42, .36, 0, .085, .085, True)
    m.two('low', 'Crayons', -.14, -1.72, 80, .110, .032)
    m.two('low', 'Pencils', -.80, -1.66, -14, .100, .030)
    m.labels = [('bed', .3, 1.18), ('tunnel', .02, .14), ('train', -.66, -.40), ('teddy', -1.42, .56), ('race car', -.76, -1.18), ('ball', -.36, -1.78)]
    return m


def sandbox():
    m = Map('sandbox', [(0, 0), (0, -.55), (0, -1.10)], ['north yard', 'keep', 'south yard'])
    for z in (.30, -1.40): m.two('tall', 'Tower', -.62, z, 0, .100, .100, True); m.two('tall', 'Wall', -.31, z, 0, .205, .040)
    for z in (.05, -1.15): m.two('tall', 'Wall', -.62, z, 90, .150, .040)
    for z in (-.26, -.84): m.two('breaks', 'Weak', -.62, z, 90, .160, .040)
    for z in (-.275, -.825): m.two('low', 'Shell', -.24, z, 0, .045, .035)
    m.two('tall', 'Bucket', -1.12, .30, 0, .105, .105, True)
    m.two('tall', 'Truck', -1.08, -1.46, 24, .150, .075)
    m.two('low', 'Spade', -.96, -.14, 62, .130, .030)
    m.two('low', 'Rake', -.96, -1.02, -62, .130, .030)
    m.labels = [('sand bucket', -1.12, .52), ('dump truck', 1.08, -1.68), ('weak wall', -.88, -.42), ('gate', .74, -.56), ('gap', .0, .44)]
    return m


ALL = {f.__name__: f for f in (kitchen, bathroom, bedroom, sandbox)}
