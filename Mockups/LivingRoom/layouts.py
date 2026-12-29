"""The living room as it is, and three ways to rearrange it. Numbers are the floor plan's (Floor.cs): x to the right, z to the TV's wall, turns clockwise from facing that wall."""
from pieces import *
import cabinet, copy, four, kitchen, nook, props, room
from stored import plant

HOME = copy.deepcopy(PLAN); TX, TZ = 0.75, 2.17  # where the TV's stand is now


def tv(x=TX, z=TZ, a=180):
    """Everything round the big TV as one, so that it moves as one."""
    m = Model('TV'); put = lambda model, n, y=0.0: m.merge(model, standing(*[(q if i < 2 else q) for i, q in enumerate(HOME['things'][n][:2])], y, HOME['things'][n][2]))
    put(props.TvStand(), 'TvStand'); put(props.Clutter(), 'TvStand', 0.5); sx, sy, sz = HOME['screen'][:3]; m.merge(props.Tv(), standing(sx, sz, sy, 180)); put(props.Console(), 'Console'); c = HOME['things']['Console']
    cable(m, [spot(c[0] + 0.06, c[1] + 0.1, 0.02), spot(c[0] + 0.13, c[1] + 0.24, 0.006), spot(c[0] + 0.02, c[1] + 0.40, 0.006), spot(c[0] + 0.10, c[1] + 0.52, 0.006), spot(c[0] + 0.12, c[1] + 0.8, 0.05)], 0.0042)
    out = Model('TV'); out.merge(m, standing(x, z, 0, a) @ standing(TX, TZ, 0, 180).inverted()); return out


def built_in():
    """What stands in the room whatever the layout is: as Furniture() in room.py has it, without the big TV."""
    m = Model('Furniture'); T = HOME['things']
    def put(model, name, y=0.0): x, z, a = T[name]; m.merge(model, standing(x, z, y, a))
    x, y, z = HOME['cups']; m.merge(props.Trophies(), standing(x + 0.17, z, y, 90)); x, y, z, *_, a, cx, cy, cz = HOME['screen2']; m.merge(props.TinyTv(), standing(x, z, y, a)); m.merge(props.Console2(), standing(cx, cz, cy, a))
    put(four.Table(), 'GameTable'); put(nook.GameShelf(), 'GameShelf'); put(four.Stool(four.CHERRY), 'StoolRed'); put(four.Stool(four.SUN), 'StoolYellow')
    return m


KEEP = ('Fern', 'Radiator', 'Doormat', 'PosterHall', 'PosterBroadside', 'PosterSunrise', 'Calendar')  # stays where it is, in all three


def snug(couch):
    """Its quilt hovers a few centimetres off it, which shows from the side: this lets it lie down."""
    v = couch.bins[('Body', 'Quilt')]['v']; ease = lambda t: max(0.0, min(1.0, t))
    for i, (x, y, z) in enumerate(v): v[i] = (x, y - 0.032 * ease((y - 0.30) / 0.20) + 0.018 * ease((0.30 - y) / 0.10), z - 0.020 * ease((z - 0.80) / 0.20))


class Plan_:
    def __init__(self): self.m = built_in(); self.lights = []; self.own = {n: (model, place, part) for n, _, model, place, part in room.movable()}; snug(self.own['Couch'][0])
    def keep(self, *names):
        for n, (model, place, part) in self.own.items():
            if n in names or n in KEEP or part == 'Near': self.m.merge(model, place, part=part)
    def put(self, model, x, z, a=0.0, y=0.0): self.m.merge(self.own[model][0] if isinstance(model, str) else model, standing(x, z, y, a))
    def far(self, model, x, y): self.m.merge(model, move(0, -DEEP, 0) @ turn(z=180) @ move(x, -0.014, y))        # on the TV's wall; x as on the plan
    def right(self, model, z, y): self.m.merge(model, move(-WIDE, 0, 0) @ turn(z=90) @ move(-z, -0.014, y))          # on the window's
    def lamp(self, x, z, y=0.56, a=0.0, col='#1f7a80'): self.put(TableLamp(col), x, z, a, y); self.light(x, z, y + 0.38, 15)
    def light(self, x, z, y, power, col=(1.0, 0.66, 0.36), size=0.05): self.lights.append((spot(x, z, y), power, col, size))
    def floor_lamp(self, x, z, a=180): m = stored('FloorLamp', alpha=0.25); self.put(m, x, z, a); self.light(x, z, 1.52, 40)
    def arcade(self, x=2.6, z=-2.02, a=270): self.put(cabinet.Cabinet(), x, z, a)
    def rug(self, x, z, w, d): PLAN['rug'][1:] = [w / 2, d / 2]; self.put(room.Rug(), x, z); PLAN['rug'][1:] = HOME['rug'][1:]


def posters(p, middle, y, names, gap=0.68, w=0.46):
    for i, n in enumerate(names): p.far(Framed(n, w, w * 1.5), middle + (i - (len(names) - 1) / 2) * gap, y)


def now():
    p = Plan_(); p.m.merge(tv(), Matrix.Identity(4)); p.arcade()
    for n, (model, place, part) in p.own.items(): p.m.merge(model, place, part=part)
    T = HOME['things']; p.light(*T['FloorLamp'][:2], 1.52, 46); p.light(*T['SideTable'][:2], 0.90, 24); return p


def media():
    """1. The TV gets a wall of its own: shelves on both sides, everything lined up on one middle."""
    p = Plan_(); c = 0.62; p.keep('Shelf_'); p.m.merge(tv(c), Matrix.Identity(4)); p.arcade()
    p.put('Shelf', c - 1.36, 2.32, 180); p.put(Twin(), c + 1.36, 2.32, 180)
    posters(p, c, 1.93, ('PosterDeadAir', 'PosterApex', 'PosterZombies'), 0.56, 0.42); p.floor_lamp(2.86, 2.22)
    p.rug(c, 0.30, 3.1, 2.1); p.put('Couch', c, -1.02); p.put(SofaTable(), c, -1.70, 180)
    p.lamp(c - 0.78, -1.70, 0.76); p.lamp(c + 0.78, -1.70, 0.76); p.put(small(plant(), 0.42), c + 0.36, -1.70, 0, 0.76); p.put(props.Phone(), c - 0.40, -1.70, 180, 0.76)
    p.put(Seating(1, '#c98f2c', cushions=((0, '#1f7f7a', 6),)), c - 1.78, 0.42, 62); p.put(Seating(1, '#c98f2c', cushions=((0, '#a8432f', -6),)), c + 1.72, 0.30, -62)
    p.put('Popcorn', c - 0.34, 0.02, 11, 0.015); p.put('Cola', c + 0.22, 0.55, 60, 0.015); p.put('Tapes', c - 0.62, 1.10, 0, 0.015); p.put('CartGrey', c + 0.45, 1.12, 30, 0.015); p.put('CartBlack', c + 0.53, 1.20, -42, 0.015)
    p.right(Framed('PosterTightrope', 0.46, 0.69), -0.42, 1.78); p.right(Framed('PosterMasquerade', 0.46, 0.69), -1.04, 1.78); p.put('Guitar', 2.80, -0.95, 250); p.put('Plant', -2.84, -2.22); p.put('Sneakers', -2.84, 1.55, -78); return p


def lounge():
    """2. An L of couches, and the bookshelf turned round to make a hall of its own by the front door."""
    p = Plan_(); p.keep(); c = 0.78; p.m.merge(tv(c), Matrix.Identity(4)); p.arcade(); p.put('Records', -0.42, 2.28, 180); p.floor_lamp(2.72, 2.12)
    # The hall: a shelf with its back to it, a bench, coats.
    p.put('Shelf', -1.02, 1.80, 90); p.put(Panelled(), -1.21, 1.80, 270); p.put(Runner(0.78, 2.9, '#274b47'), -1.86, -0.62)
    p.put(packed('interior/storage_coat_rack'), -1.47, 2.20, 200); p.put('Sneakers', -2.84, 1.62, -78)
    posters(p, c, 1.92, ('PosterDeadAir', 'PosterApex', 'PosterZombies'), 0.60); p.m.merge(room.Clock(), move(0.72, -DEEP, 1.9) @ turn(z=180))
    # The L, round a table.
    p.rug(0.62, 0.22, 3.0, 2.2); p.put('Couch', 0.30, -1.02); p.put(SofaTable(), 0.30, -1.70, 180); p.put(small(plant(), 0.42), -0.38, -1.70, 0, 0.76); p.put(stored('LavaLamp'), 0.98, -1.70, 0, 0.76); p.put(stored('Books'), 0.42, -1.70, 0, 0.76); p.put(Seating(2, '#1f6f6a', cushions=((-0.42, '#e0a93a', -8), (0.42, '#a8432f', 8)), wide=0.62), 2.36, 0.22, -90); p.put(SideTable(), 1.86, -1.18); p.lamp(1.86, -1.18)
    pass; p.put(props.Phone(), 1.80, -1.04, 20, 0.56)
    p.put(CoffeeTable(), 0.42, -0.06); p.put('Pizza', 0.16, -0.06, 84, 0.403); p.put('Popcorn', 0.62, 0.00, 11, 0.403); p.put('Lime', 0.84, -0.18, 200, 0.403); p.put('Cola', 0.52, -0.23, 60, 0.403)
    p.put('Beanbag2', -0.92, 0.66, 58); p.put('Tapes', 1.20, 1.10, 0, 0.015); p.put('CartGrey', 0.36, 1.13, 30, 0.015)
    p.put('Plant', 2.72, -1.08)
    p.right(Framed('PosterTightrope', 0.46, 0.69), -0.42, 1.78); p.right(Framed('PosterMasquerade', 0.46, 0.69), -1.04, 1.78); p.put('Guitar', -2.80, -2.24, 40); return p


def hearth():
    """3. A fireplace in the middle of the wall, the TV in the corner, and couches that see both."""
    p = Plan_(); p.keep('Shelf'); p.arcade(); c = 0.50
    p.m.merge(Fireplace(), move(-c, -DEEP, 0) @ turn(z=180)); p.light(c, 1.98, 0.42, 13, (1.0, 0.45, 0.16), 0.10)
    m = Framed('PosterApex', 0.44, 0.66); p.m.merge(m, move(-c, -DEEP + 0.235, 1.93) @ turn(z=180) @ move(0, -0.014, 0)); on = 1.32
    p.put(stored('LavaLamp'), c + 0.62, 2.24, 180, on); p.put(room.Clock(), c - 0.60, 2.14, 180, on + 0.135)
    p.put(small(packed('interior/decor_globe'), 0.62), c - 0.32, 2.16, 160, on)
    p.m.merge(tv(2.30, 1.70, 225), Matrix.Identity(4))
    p.put(Oval(3.0, 2.5, ['#d9a441', '#a8432f', '#e8dfc8', '#1f4d4a', '#c98f2c', '#7a2f2a', '#e8dfc8', '#1f4d4a']), 0.72, 0.10)
    p.put('Couch', -0.86, 0.02, 90); p.put(SofaTable(1.6), -1.52, 0.02, 270); p.lamp(-1.52, 0.62, 0.76); p.put(small(plant(), 0.42), -1.52, -0.60, 0, 0.76); p.put(props.Phone(), -1.52, 0.10, 270, 0.76)
    p.put(Seating(2, '#1f6f6a', cushions=((-0.42, '#e0a93a', -8), (0.42, '#a8432f', 8)), wide=0.62), 0.86, -1.28, 8); p.floor_lamp(2.76, -0.22); p.put('Beanbag', 2.10, -0.72, 6)
    p.put(CoffeeTable(0.86, round_=True), 0.52, 0.02); p.put('Popcorn', 0.44, 0.16, 11, 0.405); p.put('Lime', 0.70, 0.02, 200, 0.405); p.put('Cola', 0.42, -0.14, 60, 0.405); p.put('Mag', 0.64, -0.16, 30, 0.406)
    p.right(Framed('PosterTightrope', 0.46, 0.69), -0.42, 1.78); p.right(Framed('PosterMasquerade', 0.46, 0.69), -1.04, 1.78); p.put('Plant', -2.84, -2.22); p.put('Guitar', 2.84, -1.22, 250); p.put('Sneakers', -2.84, 1.55, -78); return p


def small(m, k): out = Model('small'); out.merge(m, scale(k)); return out


def Twin():
    """A second bookshelf, filled the other way round: books on top, the record player where the boombox is in the first."""
    m = Model('Twin'); r = random.Random(12); W, D, H = 1.1, 0.32, 1.92; wood = '#7d4f2c'
    for x in (-1, 1): m.box((x * (W / 2 - 0.012), 0, H / 2), (0.024, D, H), 'Wood', wood, bevel=0.003, seg=1)
    m.box((0, D / 2 - 0.004, H / 2), (W - 0.03, 0.008, H - 0.02), 'Wood', '#5d3a20'); levels = [0.08, 0.44, 0.82, 1.24, 1.57]
    for z in levels: m.box((0, 0, z), (W - 0.048, D - 0.006, 0.022), 'Wood', wood, bevel=0.003, seg=1)
    m.box((0, -D / 2 + 0.03, 0.035), (W - 0.05, 0.02, 0.07), 'Wood', '#5d3a20'); m.box((0, 0, H + 0.012), (W + 0.04, D + 0.03, 0.024), 'Wood', wood, bevel=0.005)
    def books(z, x, end, top):
        while x < end:
            w, h = r.uniform(0.02, 0.05), r.uniform(top - 0.09, top); m.box((x + w / 2, -0.03 + r.uniform(0, .012), z + 0.011 + h / 2), (w - 0.0015, 0.17, h), 'Leather', r.choice(['#7a2f2a', '#28507a', '#3d6b43', '#c99a3a', '#5a3f7a', '#d9d0b8', '#2b2b33', '#a8552e', '#4a8a8a']), bevel=0.003, seg=1); x += w
    books(levels[4], -0.10, 0.48, 0.29); books(levels[3], -0.51, 0.02, 0.28); books(levels[1], 0.02, 0.48, 0.31); m.merge(stored('RecordPlayer'), move(0.0, -0.01, levels[2] + 0.011) @ scale(0.92))
    m.merge(small(plant(), 0.24), move(-0.33, 0, levels[4] + 0.011)); m.merge(stored('Books'), move(0.30, 0, levels[3] + 0.011) @ scale(0.95))
    for k in range(20): m.box((-0.49 + k * 0.0225, 0, levels[1] + 0.165), (0.009, 0.27, 0.29), 'Cloth', r.choice(['#7a2f2a', '#28507a', '#d9d0b8', '#2b2b33', '#c99a3a', '#5a3f7a', '#1f8a86']), rot=(0, r.uniform(-1, 2), 0))
    for x, c in ((-0.27, '#b98650'), (0.27, '#a87440')): m.box((x, -0.01, levels[0] + 0.15), (0.46, 0.26, 0.26), 'Cloth', c, bevel=0.03, seg=3); m.box((x, -0.145, levels[0] + 0.19), (0.10, 0.012, 0.03), 'Cloth', INK, bevel=0.01)
    m.merge(small(plant(), 0.34), move(0.28, 0, H + 0.024)); m.merge(small(packed('interior/decor_globe'), 0.85), move(-0.30, 0, H + 0.024)); return m


def Panelled():
    """The back of the bookshelf, now that you see it from the front door: boarded, with hooks and a mirror."""
    m = Model('Panelled')
    for k in range(9): m.box((-0.488 + k * 0.122, 0.0, 0.96), (0.119, 0.022, 1.90), 'Panel', shade('#8f5f38', 0.9 + 0.05 * (k * 3 % 5)), bevel=0.004, seg=1)
    m.box((0, -0.018, 1.62), (0.9, 0.02, 0.08), 'Wood', '#6b4326', bevel=0.005)
    for k in range(4): m.tube([(-0.33 + k * 0.22, -0.028, 1.63), (-0.33 + k * 0.22, -0.075, 1.61), (-0.33 + k * 0.22, -0.085, 1.645)], 0.006, 'Steel', BRASS, seg=8, smooth_path=4)
    return m


ALL = dict(now=now, media=media, lounge=lounge, hearth=hearth)


def build(name): PLAN.update(copy.deepcopy(HOME)); return ALL[name]()
