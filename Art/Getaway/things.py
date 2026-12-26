"""What stands about in the city, one part each with its middle on the floor at 0, and the police helicopter. Most of it is from Model-Storage. A lamp's
arm reaches along -y, out over the street; so do a bench's front, a signal's lights and so on."""
from bench import *

STEEL, DARK = '#8d949c', '#23262b'


def named(p, name):
    p.part = name
    return p


def by_word(table, rest=('Plain', '#30333a')):
    """What RE4R's things are made of, by the start of the name."""
    def f(mt, col):
        for start, made in table.items():
            if mt.startswith(start): return made
        return rest[0], col if rest[1] is None else rest[1]
    return f


def props():
    p = Piece('Props')
    R = 'RE4R/'; C = 'Custom Story Maker/'
    dim = lambda mt, col: by_name(mt, col)

    # The lamp over the street: where it glows is where GetawaySolid's light comes from.
    named(p, 'Lamp')
    p.lathe([(0.0, 0), (0.17, 0), (0.17, 0.10), (0.11, 0.55), (0.085, 0.62), (0.075, 3.2), (0.055, 6.2), (0, 6.2)], 'Metal', '#2c3138', seg=12)
    p.tube([(0, 0, 6.05), (0, -0.5, 6.55), (0, -1.5, 6.78), (0, -2.5, 6.80)], 0.045, 'Metal', '#2c3138', seg=8)
    p.box((0, -2.75, 6.80), (0.30, 0.86, 0.12), 'Metal', '#363c45', bevel=0.04)
    p.box((0, -2.78, 6.735), (0.22, 0.66, 0.03), 'Lamp', '#ffd9a0')

    stored(named(p, 'Signal'), C + 'Traffic light', dim, thin=0.45, size=1.15)
    stored(named(p, 'Hydrant'), C + 'Fire hydrant', dim, thin=0.35, size=1.1)
    stored(named(p, 'Bin'), C + 'Trash can', dim, thin=0.35)
    stored(named(p, 'Bench'), C + 'Park bench', dim, thin=0.4, size=1.15)
    stored(named(p, 'Mailbox'), C + 'Mailbox', dim, size=1.15)
    stored(named(p, 'Cone'), C + 'Traffic cone', dim, thin=0.25, size=1.15)
    stored(named(p, 'Dumpster'), R + 'Dumpster', by_word({'Lit base': ('Metal', '#2f5a48')}, ('Plain', '#1c1e22')))
    stored(named(p, 'Kiosk'), R + 'Newspaper kiosk', by_word({'Kiosk': ('Plain', '#1f5a4e'), 'Paper': ('Glow', '#c9a86a'), 'Poster 2': ('Plain', '#c84a3a'), 'Poster': ('Plain', '#d8b13e'), 'Frame': ('Wood', '#6d4a2c'), 'Galv': ('Metal', '#8d949c')}), size=0.9)
    stored(named(p, 'BusStop'), R + 'Bus shelter', by_word({'Auto glass': ('Glass', '#20313d'), 'Plank': ('Wood', '#7a5a3a'), 'Steel': ('Metal', '#4c535c'), 'Galv': ('Metal', '#8d949c')}), size=0.92)
    p.box((1.75, 0, 1.15), (0.08, 1.1, 1.7), 'Glow', '#58c8e8', bevel=0.02)  # its poster, lit from behind
    for s in (-1, 1): words(p, 'BUS', 0.42, Matrix.Translation((1.75 + s * 0.05, 0, 1.3)) @ kit.turn(0, 0, 90 * s), 'Plain', '#0d2630', deep=0.01)
    stored(named(p, 'Fruit'), C + 'Fruit stand', dim, thin=0.16, size=1.3)
    q = Piece('awning')  # and something over it
    for i in range(6):
        q.box((-1.40 + 0.56 * i, -0.35, 2.32), (0.28 * 2, 1.7, 0.03), 'Cloth', ('#c8323a', '#ece6d6')[i % 2], rot=(-14, 0, 0))
    for x in (-1.6, 1.6): q.tube([(x, 0.5, 0), (x, 0.5, 2.52)], 0.03, 'Metal', STEEL, seg=6); q.tube([(x, -1.1, 0), (x, -1.1, 2.12)], 0.03, 'Metal', STEEL, seg=6)
    for x in (-1.0, 0, 1.0): q.ball((x, -0.5, 2.02), 0.09, 'Lamp', '#ffcf8a', seg=8)
    p.merge(q, Matrix.Identity(4), part='Fruit')

    named(p, 'Barrier')  # the striped sort
    for x in (-0.7, 0.7):
        for s in (-1, 1): p.tube([(x, s * 0.28, 0), (x, 0, 1.0)], 0.03, 'Metal', STEEL, seg=6)
    for z in (0.55, 0.90):
        for i in range(8): p.box((-0.875 + 0.25 * i, -0.06, z), (0.25, 0.04, 0.20), 'Plain', ('#e2582a', '#e9e6dc')[i % 2])
    for x in (-0.8, 0.8): p.ball((x, -0.02, 1.09), 0.075, 'Beacon', '#ffab2e', seg=10)

    named(p, 'Table')
    p.cyl((0, 0, 0.74), 0.42, 0.04, 'Metal', '#b9bec6', seg=18); p.cyl((0, 0, 0.37), 0.03, 0.72, 'Metal', STEEL, seg=8); p.cyl((0, 0, 0.015), 0.24, 0.03, 'Metal', DARK, seg=14)
    for a in (20, 200):
        m = kit.turn(0, 0, a) @ Matrix.Translation((0, -0.72, 0))
        p.box((0, 0, 0.45), (0.38, 0.38, 0.03), 'Plain', '#a83a2c', m=m); p.box((0, -0.18, 0.72), (0.38, 0.03, 0.30), 'Plain', '#a83a2c', m=m)
        for x in (-0.16, 0.16):
            for y in (-0.16, 0.16): p.box((x, y, 0.22), (0.025, 0.025, 0.44), 'Metal', STEEL, m=m)
    named(p, 'Crates')
    for x, y, z, a, c in ((-0.45, 0, 0, 5, '#a57d4d'), (0.45, 0.1, 0, -8, '#8c6539'), (-0.05, 0.02, 0.72, 18, '#b58a57')):
        m = Matrix.Translation((x, y, z)) @ kit.turn(0, 0, a)
        p.box((0, 0, 0.35), (0.72, 0.66, 0.66), 'Wood', c, m=m)
        for s in (-1, 1):
            for h in (0.07, 0.63): p.box((0, s * 0.345, h), (0.78, 0.03, 0.12), 'Wood', kit.shade(c, 1.2) if hasattr(kit, 'shade') else c, m=m)
            for w in (-0.33, 0.33): p.box((w, s * 0.35, 0.35), (0.09, 0.03, 0.66), 'Wood', kit.shade(c, 1.15), m=m)
    named(p, 'Meter')
    p.cyl((0, 0, 0.55), 0.03, 1.1, 'Metal', STEEL, seg=8); p.box((0, 0, 1.22), (0.17, 0.12, 0.26), 'Metal', '#5b6570', bevel=0.05); p.box((0, -0.062, 1.27), (0.10, 0.01, 0.08), 'Glow', '#3fae6a')
    named(p, 'Phone')
    p.box((0, 0, 1.1), (0.86, 0.86, 2.2), 'Glass', '#1b2c38'); p.box((0, 0, 2.28), (0.94, 0.94, 0.20), 'Plain', '#9c2b26', bevel=0.02); p.box((0, 0, 0.05), (0.94, 0.94, 0.10), 'Plain', '#9c2b26')
    for x in (-0.43, 0.43):
        for y in (-0.43, 0.43): p.box((x, y, 1.1), (0.07, 0.07, 2.2), 'Plain', '#9c2b26')
    p.box((0, -0.475, 2.28), (0.66, 0.01, 0.12), 'Glow', '#ffe2b0'); words(p, 'TELEPHONE', 0.10, Matrix.Translation((0, -0.482, 2.28)), 'Plain', '#241010', deep=0.005)
    p.box((0, 0.30, 1.35), (0.30, 0.18, 0.5), 'Plain', '#15161a')

    # ---- what doesn't fall over
    named(p, 'Tree')
    stored(p, C + 'Tree', lambda mt, col: ('Leaf', kit.shade(by_name(mt, col)[1], 0.7)) if mt.startswith('Leaves') else ('Wood', '#4a3a2c'), size=1.75)
    p.cyl((0, 0, 0.03), 0.95, 0.06, 'Metal', '#2c3138', seg=20)
    stored(named(p, 'Fountain'), C + 'Fountain', lambda mt, col: ('Glow', '#2aa6c8') if mt.startswith('Water') else by_name(mt, col), thin=0.7, size=2.62)
    stored(named(p, 'Statue'), C + 'Statue', dim, thin=0.25, size=1.7)
    named(p, 'Pillar'); p.box((0, 0, 2.4), (0.7, 0.7, 4.8), 'Concrete', '#7c7d80', bevel=0.04)
    named(p, 'Pump'); p.box((0, 0, 0.95), (1.1, 0.55, 1.7), 'Plain', '#b8302a', bevel=0.05); p.box((0, 0, 0.06), (2.6, 0.9, 0.12), 'Concrete', '#8a8b8e', bevel=0.03)
    for s in (-1, 1): p.box((0, s * 0.28, 1.25), (0.74, 0.02, 0.42), 'Glow', '#7fd6ff'); p.box((0.35, s * 0.29, 0.75), (0.12, 0.06, 0.24), 'Rubber', '#15161a')

    # ---- the gadgets
    named(p, 'Spikes')
    p.box((0, 0, 0.02), (9.2, 0.62, 0.04), 'Rubber', '#121316')
    for i in range(34):
        for j in range(3):
            x, y = -4.45 + 0.27 * i + (0.09 if j == 1 else 0), (j - 1) * 0.21
            p.cyl((x, y, 0.095), 0.026, 0.13, 'Chrome', '#d8dde4', r2=0.0, seg=5)
    for i in range(12): p.box((-4.4 + 0.8 * i, 0, 0.045), (0.10, 0.62, 0.02), 'Beacon', '#ffab2e')
    named(p, 'Plank')  # the middle of a roadblock: what the robber goes through
    for z in (0.45, 0.85):
        for i in range(10): p.box((-2.25 + 0.5 * i, 0, z), (0.5, 0.06, 0.26), 'Plain', ('#d8323a', '#eceae2')[i % 2])
    for x in (-2.0, 0, 2.0):
        for s in (-1, 1): p.tube([(x, s * 0.34, 0), (x, 0, 1.02)], 0.035, 'Metal', STEEL, seg=6)
        p.ball((x, 0, 1.12), 0.10, 'Beacon', '#ff3a22', seg=10)
    words(p, 'POLICE', 0.24, Matrix.Translation((0, -0.036, 0.85)), 'Plain', '#15161a', deep=0.012); words(p, 'POLICE', 0.24, Matrix.Translation((0, 0.036, 0.85)) @ kit.turn(0, 0, 180), 'Plain', '#15161a', deep=0.012)
    named(p, 'Gate')  # what shuts a way out
    for x in (-8.6, 8.6): p.box((x, 0, 1.3), (0.7, 0.9, 2.6), 'Concrete', '#8a8b8e', bevel=0.05); p.box((x, 0, 2.72), (0.5, 0.5, 0.26), 'Beacon', '#ff3a22', bevel=0.04)
    named(p, 'Bar')  # and what goes up when it opens. It turns round its end
    for i in range(17): p.box((0.5 + 1.0 * i, 0, 0), (1.0, 0.16, 0.30), 'Plain', ('#d8323a', '#eceae2')[i % 2])
    for i in range(5): p.box((1.5 + 3.4 * i, -0.09, 0), (0.18, 0.05, 0.18), 'Beacon', '#ff3a22')
    p.box((8.5, -0.10, -0.55), (3.6, 0.05, 0.75), 'Plain', '#d8dadd', bevel=0.02, seg=1); words(p, 'ROAD CLOSED', 0.40, Matrix.Translation((8.5, -0.13, -0.55)), 'Plain', '#a81f1f', deep=0.012)
    p.bake(rays=12, reach=0.6, strong=0.75, floor=0.25)
    return p


def heli():
    """Looks along -y, with its middle at 0. The lamp hangs under its nose and is turned by the game."""
    p = Piece('Heli'); p.part = 'Heli'
    navy, white = '#10224a', '#e4e8ee'
    shell = [((0, 0.05, 0.55), (0, 0.02, -0.9), 1.02, 0.86), ((0, 0.0, 1.5), (0, -0.15, 2.1), 0.80, 0.42), ((0, 0.25, -1.0), (0, 0.45, -2.3), 0.72, 0.34)]
    p.soft(shell, 'Paint', lambda v: kit.rgb(white) if v.z > 0.02 + 0.10 * math.sin(v.y * 0.8) else kit.rgb(navy), voxel=0.09, faces=900)
    p.soft([((0, 0.20, 1.00), (0, 0.12, 1.66), 0.90, 0.67)], 'Glass', '#0a1016', voxel=0.08, faces=420)
    p.tube([(0, 1.9, 0.42), (0, 3.4, 0.58), (0, 5.3, 0.72)], 0.17, 'Paint', white, seg=10); p.tube([(0, 1.4, 0.35), (0, 2.2, 0.45)], 0.34, 'Paint', white, seg=12)
    p.box((0, 5.45, 1.15), (0.07, 0.62, 1.25), 'Paint', navy, bevel=0.03, rot=(-18, 0, 0)); p.box((0, 5.25, 0.42), (0.06, 0.34, 0.55), 'Paint', navy, bevel=0.03, rot=(24, 0, 0)); p.box((0, 4.5, 0.70), (1.7, 0.32, 0.05), 'Paint', white, bevel=0.02)
    p.soft([((0, 0.92, 0.15), (0, 0.98, -0.95), 0.36, 0.24)], 'Paint', navy, voxel=0.07, faces=260)
    p.cyl((0, 0.12, 1.355), 0.06, 0.70, 'Metal', STEEL, seg=8)
    for s in (-1, 1):
        p.tube([(s * 0.95, -1.75, -1.12), (s * 0.95, -1.45, -1.32), (s * 0.95, 1.35, -1.32)], 0.045, 'Metal', DARK, seg=7)
        for y in (-0.75, 0.75): p.tube([(s * 0.55, y, -0.72), (s * 0.95, y, -1.32)], 0.035, 'Metal', DARK, seg=6)
        words(p, 'POLICE', 0.40, Matrix.Translation((s * 0.985, 0.25, -0.02)) @ kit.turn(0, 0, 90 * s), 'Plain', white, deep=0.10)
    p.ball((-0.96, 0.2, -0.55), 0.06, 'Red', '#ffffff', seg=8); p.ball((0.96, 0.2, -0.55), 0.06, 'Blue', '#ffffff', seg=8)
    p.ball((0, 0.0, -1.02), 0.09, 'Beacon', '#ff2a1c', seg=10); p.ball((0, 5.75, 1.72), 0.06, 'Beacon', '#ffffff', seg=8)
    p.part = 'Rotor'
    p.cyl((0, 0, 0), 0.16, 0.16, 'Metal', DARK, seg=12)
    for a in range(4): p.box((0, 0, 0.03), (9.0, 0.24, 0.025), 'Plain', '#1b1d22', rot=(4, 0, a * 45), bevel=0.008, seg=1) if a % 2 == 0 else None
    p.part = 'TailRotor'
    p.cyl((0, 0, 0), 0.07, 0.10, 'Metal', DARK, seg=8, rot=(0, 90, 0))
    for a in (0, 90): p.box((0, 0, 0), (0.02, 0.11, 1.3), 'Plain', '#1b1d22', rot=(a, 0, 0))
    p.part = 'Searchlight'
    p.ball((0, 0, 0), 0.22, 'Metal', DARK, seg=14); p.cyl((0, -0.18, 0), 0.19, 0.26, 'Metal', DARK, seg=16, rot=(90, 0, 0)); p.cyl((0, -0.315, 0), 0.165, 0.015, 'Glow', '#f4f8ff', seg=16, rot=(90, 0, 0))
    p.bake(rays=14, reach=0.8, strong=0.6, floor=0.3, only=('Heli', 'Searchlight'))
    return p


if __name__ == '__main__':
    kit.clear()
    which = sys.argv[1:]
    if not which or 'heli' in which:
        p = heli(); print('heli', p.faces())
        show(p, 'heli', view=(0.8, -1, 0.35), size=(800, 560))
    if not which or 'props' in which:
        p = props(); print('props', p.faces())
        for (part, mat), b in sorted(p.bins.items()): pass
        # All in rows, to look at.
        q = Piece('rows')
        order = ['Lamp', 'Signal', 'Hydrant', 'Bin', 'Bench', 'Mailbox', 'Cone', 'Dumpster', 'Kiosk', 'BusStop', 'Fruit', 'Barrier', 'Table', 'Crates', 'Meter', 'Phone', 'Tree', 'Fountain', 'Statue', 'Pillar', 'Pump', 'Plank', 'Spikes', 'Gate']
        for n, name in enumerate(order):
            one = Piece('one'); one.bins = {k: b for k, b in p.bins.items() if k[0] == name}; one.gloss = {k: g for k, g in p.gloss.items() if k[0] == name}
            faces = one.faces(); print(name, faces, end='  ')
            q.merge(one, Matrix.Translation(((n % 6) * -6 if n < 23 else -36, (n // 6) * 9, 0)), part=name)
        show(q, 'props', view=(-0.35, -1, 0.75), size=(1500, 900), samples=8)
