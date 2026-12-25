"""Everything in the lair that moves by itself. The comment under each name says where its origin is."""
from base import *

GREY, DARKER, YELLOW = '#8d929c', '#3a3d45', '#e0a91e'


def Press():
    """The middle of its underside."""
    m = Model('Press')
    m.block(0, 0.3, 0, 2.1, 0.6, 2.2, 'Steel', '#7c818b', 0.03); m.block(0, 0.66, 0, 1.7, 0.16, 1.8, 'Paint', YELLOW, 0.03)
    n = 9
    for i in range(n):  # teeth of warning paint
        x = -1.05 + 2.1 * i / n; w = 2.1 / n
        m.quad([spot(x, 0.06, -1.104), spot(x + w * 0.5, 0.06, -1.104), spot(x + w, 0.5, -1.104), spot(x + w * 0.5, 0.5, -1.104)], 'Paint', YELLOW)
    for s in (-0.5, 0.5): m.block(s, 0.0, 0, 0.12, 0.05, 2.0, 'Steel', '#5b606a', 0.01)
    m.text('OUCH', spot(0, -0.028, 0), 0.5, 'Paint', '#5b606a', 0.01, rot=(180, 0, 0))
    return m


def PressRod():
    """What it hangs from: the foot of it; a metre tall, and stretched in the game."""
    m = Model('PressRod')
    for x in (-0.55, 0.55): m.post(x, 0, 1, 0, 0.13, 'Steel', '#c7ccd4', seg=20)
    m.post(0, 0, 1, 0, 0.24, 'Steel', '#aab0ba', seg=24)
    return m


def Moon():
    """Its middle; it faces whoever is looking."""
    m = Model('Moon'); m.disc(0, 0, 0, 5.2, 0.05, 'Sky', '#fff0c4', seg=64)
    for x, h, size in ((-2.6, 2.4, 0.9), (2.9, -2.2, 1.1), (3.1, 2.3, 0.55), (-3.4, -1.2, 0.6), (-1.0, -3.9, 0.7), (0.9, 3.9, 0.45)): m.disc(x, h, -0.05, size, 0.05, 'Sky', '#f0d9a6', seg=32)
    return m


def Dusk():
    """More of lair.py's evening sky, for the one camera that looks up at the moon."""
    m = Model('Dusk'); far, w = 74, 420
    rows = [(-30, '#3a2346'), (0, '#ff9a5c'), (2.5, '#ff8a5a'), (7, '#e8607a'), (14, '#9a4a92'), (26, '#4a3488'), (45, '#1e1c54'), (100, '#0c0f30'), (260, '#080a22')]
    for (h0, c0), (h1, c1) in zip(rows, rows[1:]): m.fade([spot(-w, h0, far), spot(w, h0, far), spot(w, h1, far), spot(-w, h1, far)], (c0, c0, c1, c1))
    return m


def MoonFace():
    """What the great laser draws on it."""
    import lair
    m = Model('MoonFace'); lair.emblem(m, 0, 0.3, 0, 3.4, '#ffffff')
    for k in m.bins.values(): k['c'] = [(1.0, 1.0, 1.0, 1.0)] * len(k['c'])  # all of it takes a tint
    m.bins = {(p, 'Glow'): b for (p, _), b in m.bins.items()} if len(m.bins) == 1 else merged(m.bins)
    return m


def merged(bins):
    """Several materials as one that glows."""
    out = dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[])
    for b in bins.values():
        n = len(out['v'])
        out['v'] += b['v']; out['f'] += [tuple(i + n for i in f) for f in b['f']]; out['uv'] += b['uv']; out['c'] += b['c']; out['s'] += b['s']; out['g'] += b['g']
        out['e'] |= {(p + n, q + n) for p, q in b['e']}
    return {('Body', 'Glow'): out}


def Hatch():
    """Half of a trapdoor: its hinge, on the left. The other half is the same, turned round."""
    m = Model('Hatch'); w = HATCH / 2
    m.span(0.02, w - 0.012, -0.12, -0.004, -1.23, 1.23, 'Steel', '#7c818b', 0.01)
    for i in range(4):
        for k in range(8): m.block(0.2 + i * 0.27, 0.0, -1.05 + k * 0.3, 0.16, 0.012, 0.035, 'Steel', '#a0a5ae', rot=(0, 0, 45 if (i + k) % 2 else -45))
    m.span(w - 0.1, w - 0.014, -0.004, 0.004, -1.23, 1.23, 'Paint', YELLOW)
    m.cyl(spot(0.02, -0.06, 0), 0.06, 2.46, 'Steel', '#5b606a', rot=(90, 0, 0), seg=14)
    for z in (-0.8, 0.8): m.block(w / 2, -0.17, z, w - 0.1, 0.1, 0.09, 'Steel', '#5b606a', 0.01)
    return m


def SharkLid():
    """Half of the lid over the tank: the edge in the middle. It reaches to the left; the other half is the same, turned round."""
    m = Model('SharkLid'); w = SHARKS / 2
    m.span(-w + 0.01, -0.01, -0.14, -0.006, -1.5, 1.5, 'Steel', '#6f7d86', 0.01)
    for i in range(3): m.span(-w + 0.25 + i * 0.68, -w + 0.75 + i * 0.68, -0.006, 0.004, -1.25, 1.25, 'Pane', '#ffffff')
    m.span(-0.2, -0.012, -0.004, 0.006, -1.5, 1.5, 'Paint', YELLOW)
    return m


def LaserHead():
    """Where the beam comes out; it points to the right."""
    m = Model('LaserHead')
    m.block(-0.08, 0, 0, 0.34, 0.24, 0.24, 'Paint', '#2a2c33', 0.03); m.cyl(spot(0.12, 0, 0), 0.075, 0.12, 'Steel', '#c7ccd4', rot=(0, 90, 0), seg=20); m.cyl(spot(0.185, 0, 0), 0.05, 0.02, 'Glow', '#ff3a30', rot=(0, 90, 0), seg=18)
    m.block(-0.08, 0.15, 0, 0.14, 0.08, 0.14, 'Steel', '#5b606a', 0.01); m.block(-0.08, 0, -0.125, 0.18, 0.05, 0.02, 'Paint', YELLOW)
    for k in range(3): m.block(-0.2 + k * 0.06, 0.0, 0, 0.02, 0.28, 0.28, 'Steel', '#8d929c', 0.006)
    return m


def LaserPole():
    """Its foot; a metre tall, and stretched in the game."""
    m = Model('LaserPole'); m.post(0, 0, 1, 0, 0.045, 'Steel', '#aab0ba', seg=14, bevel=0)
    return m


def Door():
    """The middle of its foot. The henchmen's door; it slides up."""
    m = Model('Door')
    m.span(-0.86, 0.86, 0, 2.56, -0.03, 0.03, 'Paint', '#7d8590', 0.01)
    for h in (0.45, 1.05, 1.65, 2.2): m.span(-0.78, 0.78, h - 0.22, h + 0.22, -0.045, -0.02, 'Paint', '#959da8', 0.012)
    m.span(-0.86, 0.86, 0, 0.2, -0.05, -0.02, 'Paint', YELLOW)
    m.block(0, 1.65, -0.05, 0.62, 0.2, 0.02, 'Shine', '#15171c', 0.02)
    return m


def Button():
    """The middle of its foot. The big red button's stand."""
    m = Model('Button')
    m.lathe([(0.42, 0), (0.42, 0.08), (0.3, 0.14), (0.24, 0.3), (0.24, 0.72), (0.36, 0.86), (0.4, 0.9), (0.4, 0.98), (0.33, 1.0), (0.33, 0.96), (0.0, 0.96)], 'Steel', '#c7ccd4', spot(0, 0, 0), seg=40)
    for k in range(12):
        a = k * math.pi / 6; m.block(0.37 * math.cos(a), 0.94, 0.37 * math.sin(a), 0.1, 0.09, 0.03, 'Paint', YELLOW if k % 2 else '#1d1d20', rot=(0, 0, math.degrees(a) + 90))
    m.block(0, 0.52, -0.25, 0.4, 0.24, 0.02, 'Paint', '#f3ead2', 0.008); m.sign('DO NOT', 0, 0.575, -0.262, 0.085, 'Paint', '#b3271c', 0.003); m.sign('PRESS', 0, 0.475, -0.262, 0.085, 'Paint', '#b3271c', 0.003)
    return m


def ButtonCap():
    """The middle of its foot, on top of the stand."""
    m = Model('ButtonCap'); m.lathe([(0.29, -0.06), (0.29, 0.08), (0.26, 0.13), (0.16, 0.17), (0, 0.185)], 'Glow', '#c81410', (0, 0, 0), seg=40)
    return m


def Podium():
    """The middle of its foot. The villain stands behind it."""
    m = Model('Podium')
    m.span(-0.36, 0.36, 0, 0.09, -0.2, 0.2, 'Wood', '#3a1d16', 0.015); m.span(-0.29, 0.29, 0.09, 0.98, -0.14, 0.16, 'Wood', '#5a2c1f', 0.02); m.block(0, 1.02, 0, 0.72, 0.07, 0.42, 'Wood', '#3a1d16', 0.015, rot=(-14, 0, 0))
    for s in (-1, 1): m.span(s * 0.28 - 0.03, s * 0.28 + 0.03, 0.09, 0.98, -0.165, -0.12, 'Gold', '#d8a93a', 0.008)
    m.disc(0, 0.6, -0.15, 0.2, 0.02, 'Paint', '#f3ead2', seg=32)
    import lair; lair.emblem(m, 0, 0.6, -0.165, 0.15)
    m.pipe([(0.2, 1.0, -0.05), (0.21, 1.2, -0.03), (0.15, 1.33, 0.06)], 0.009, 'Paint', '#15161b', seg=8, smooth_path=4); m.ball(spot(0.145, 1.35, 0.075), (0.03, 0.03, 0.04), 'Paint', '#23252c', seg=14)
    m.block(-0.2, 1.06, 0.02, 0.12, 0.05, 0.1, 'Paint', '#2a2c33', 0.01, rot=(-14, 0, 0)); m.cyl(spot(-0.2, 1.1, 0.01), 0.03, 0.03, 'Glow', '#ffb020', seg=16)
    return m


def Monitor():
    """The middle of its screen. It hangs from the ceiling."""
    m = Model('Monitor')
    m.block(0, 0, 0.1, 1.72, 1.18, 0.16, 'Paint', '#23252c', 0.03); m.block(0, 0.7, 0.12, 0.5, 0.2, 0.12, 'Paint', '#23252c', 0.02); m.post(0, 0.7, 1.25, 0.12, 0.035, 'Steel', '#8d929c', seg=10)
    for s in (-1, 1): m.cyl(spot(s * 0.76, -0.53, 0.016), 0.018, 0.01, 'Glow', '#ff3a30' if s > 0 else '#7dff8a', rot=(90, 0, 0), seg=10)
    m.part = 'Face'; m.picture(-0.78, 0.78, -0.48, 0.52, 0.012, 'Screen', '#ffffff')
    return m


def Siren():
    """Where it hangs from the ceiling."""
    m = Model('Siren'); m.block(0, -0.04, 0, 0.26, 0.08, 0.26, 'Steel', '#5b606a', 0.01); m.lathe([(0.0, -0.3), (0.07, -0.29), (0.1, -0.24), (0.11, -0.08)], 'Glow', '#ff3020', (0, 0, 0), seg=24)
    return m


def Clear():
    import lair
    return lair.Clear()


THINGS = {f.__name__: f for f in (Press, PressRod, Dusk, Moon, MoonFace, Hatch, SharkLid, LaserHead, LaserPole, Door, Button, ButtonCap, Podium, Monitor, Siren, Clear)}
