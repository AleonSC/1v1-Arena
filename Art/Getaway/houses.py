"""The houses along the streets: six of RE4R's from Model-Storage, thinned. Each is 1 wide, 1 deep and as tall as it is, with the middle of its floor at 0 and
its front along -y; the game puts them on the lots of City.cs (15 to 18 metres each way), and gives each its own colour of wall.
A pane carries a number of its own in its uv, so that every house has other windows lit."""
from bench import *

# name in the storage, how much of it to keep, the colour of its walls and of its trim, what its walls are, how far to turn it for its front
HOUSES = (
    ('Town building 1', 0.42, '#6e4a3c', '#b8ad98', 'Brick', 0),
    ('Town building 2', 0.42, '#8a6a4e', '#c9bfa8', 'Brick', 0),
    ('Town building 4', 0.42, '#4e4440', '#9b9384', 'Brick', 0),
    ('Town building 3', 0.55, '#94806a', '#cfc6b2', 'Stone', 0),
    ('Town building 9', 0.62, '#7d4438', '#cdbfa6', 'Brick', 0),
    ('Town building 14', 0.65, '#5f6a70', '#c2c6c4', 'Stone', 90),
)
PANES = ('Glass', 'Lit glass')
AWNINGS = ('#8c2f2f', '#2f5a48', '#2d4470', '#8a6a24', '#6b2f58', '#30363c')
SIGNS = ('ROSA BAKERY', 'PIKE HARDWARE', 'LARK BOOKS', 'VALE PHARMACY')


def look(n, wall, trim, kind):
    def f(mt, col):
        w = mt.split()[0]
        if mt.startswith('Shop glass') or mt.startswith('Shop lit'): return 'Shop', '#ffce8a'
        if mt.startswith(('Glass', 'Lit glass')): return 'Pane', '#8fa3b0'
        if w in ('High', 'Mid', 'Low', 'Infill'): return kind, wall
        if w in ('Plinth', 'Stone', 'Voussoir', 'Kerb'): return 'Stone', kit.shade(trim, 0.8)
        if w in ('Frame', 'Frames', 'Trim'): return 'Stone', trim
        if w in ('Pavement', 'Leaves', 'Blooms', 'Washing', 'Foam', 'Copper'): return None
        if w == 'Roof': return 'Tar', '#2e3034'
        if w == 'Flashing': return 'Metal', '#6d7278'
        if w == 'Door': return 'Wood', '#4a2f22'
        if w in ('Ac', 'Galv', 'Steel', 'Grate'): return 'Metal', '#7d838a'
        if w in ('Iron', 'Gutter', 'Pipe', 'Dark'): return 'Metal', '#22252a'
        if w == 'Rust': return 'Metal', '#6a4630'
        if w == 'Clay': return 'Brick', '#8a4a34'
        if w == 'Cloth': return 'Cloth', AWNINGS[n]
        if w == 'Stripes': return 'Cloth', '#c9bfa8'
        if w == 'Signs': return 'Glow', ('#6a5a30', '#3a5a6a', '#7a3a2a')[n % 3]
        if w == 'Adverts': return 'Beacon', '#000000'  # only to see where they were
        if w in ('Timber', 'Crate'): return 'Wood', '#6d4a2c'
        return 'Plain', trim
    return f


def drop(p, gone):
    """Takes out the faces whose middle is somewhere."""
    for b in p.bins.values():
        f, s, c, uv, i = [], [], [], [], 0
        k = [k for k in p.bins if p.bins[k] is b][0]
        g = []
        for q, smooth in zip(b['f'], b['s']):
            if not gone(sum((Vector(b['v'][j]) for j in q), Vector()) / len(q)):
                f.append(q); s.append(smooth); c += b['c'][i:i + len(q)]; uv += b['uv'][i:i + len(q)]; g += p.gloss[k][i:i + len(q)]
            i += len(q)
        b['f'], b['s'], b['c'], b['uv'], p.gloss[k] = f, s, c, uv, g


def painted(p, n):
    """An advert of our own where RE4R had one."""
    b = p.bins.pop((p.part, 'Beacon'), None); p.gloss.pop((p.part, 'Beacon'), None)
    if not b: return
    v = [Vector(q) for q in b['v']]
    lo, hi = Vector(map(min, zip(*v))), Vector(map(max, zip(*v)))
    c, s = (lo + hi) / 2, hi - lo
    out = 90 if s.x < s.y and c.x > 0 else -90 if s.x < s.y else 180 if c.y > 0 else 0  # which way it looks
    w, h = max(s.x, s.y), s.z
    m = Matrix.Translation(c) @ kit.turn(0, 0, out) @ Matrix.Translation((0, -0.06, 0))
    ground, sun, ink, text, small = (('#12324a', '#ff8a2e', '#ffe9c2', 'SUNNY COLA', 'ICE COLD'), ('#4a1230', '#ffb52e', '#ffe9c2', 'RADIO 88', 'ALL NIGHT LONG'), ('#123f36', '#ff5a4e', '#fff0d0', 'FAST FRED', 'GETAWAY CARS'))[n % 3]
    p.box((0, 0, 0), (w, 0.10, h), 'Glow', kit.shade(ground, 0.8), m=m); p.box((0, 0.02, 0), (w + 0.3, 0.10, h + 0.3), 'Metal', '#22252a', m=m)
    p.cyl((w * 0.27, -0.055, 0), h * 0.36, 0.02, 'Glow', sun, seg=28, rot=(90, 0, 0), m=m)
    for i in range(4): p.box((w * 0.27, -0.07, -h * 0.05 - i * h * 0.085), (h * 0.74, 0.02, h * 0.018 * (i + 1)), 'Glow', kit.shade(ground, 0.8), m=m)
    words(p, text, h * 0.26, m @ Matrix.Translation((-w * 0.18, -0.08, h * 0.10)), 'Glow', ink, deep=0.03, fine=2)
    words(p, small, h * 0.13, m @ Matrix.Translation((-w * 0.18, -0.08, -h * 0.20)), 'Glow', sun, deep=0.03)


def house(n):
    name, thin, wall, trim, kind, turned = HOUSES[n]
    p = Piece('House%d' % n); p.part = p.name
    count = {}
    lk = look(n, wall, trim, kind)

    def f(mt, col):
        got = lk(mt, col)
        count[mt] = count.get(mt, 0) + 1
        return got
    stored(p, 'RE4R/' + name, f, m=kit.turn(0, 0, turned), thin=thin, ids='Pane')
    walls = [v for (part, mat), b in p.bins.items() if mat == kind for v in b['v']]
    lo, hi = Vector(map(min, zip(*walls))), Vector(map(max, zip(*walls)))
    tall = max(v[2] for (part, mat), b in p.bins.items() if mat == 'Tar' for v in b['v'])
    drop(p, lambda c: c.z < 0.4 and (c.x < lo.x - 0.3 or c.x > hi.x + 0.3 or c.y < lo.y - 0.3 or c.y > hi.y + 0.3))  # the pavement it stood on
    m = kit.scale(1 / (hi.x - lo.x), 1 / (hi.y - lo.y), 1) @ Matrix.Translation((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, 0))
    p.wide, p.deep, p.tall = hi.x - lo.x, hi.y - lo.y, tall
    painted(p, n)
    p.bake(rays=12, reach=1.2, strong=0.8, floor=0.25)
    if __name__ == '__main__': print(name, 'walls %.1f x %.1f, roof at %.1f,' % (p.wide, p.deep, tall), p.faces(), 'faces', dict(sorted(count.items(), key=lambda q: -q[1])[:9]), flush=True)
    for b in p.bins.values(): b['v'] = [tuple(m @ Vector(v)) for v in b['v']]
    return p


if __name__ == '__main__':
    kit.clear()
    for n in [int(a) for a in sys.argv[1:]] or range(len(HOUSES)):
        p = house(n)
        q = Piece('q'); q.merge(p, kit.scale(15.3, 18.5, 1), part='q')
        show(q, 'house%d' % n, view=(-0.55, -1, 0.35), size=(600, 560), samples=8)
