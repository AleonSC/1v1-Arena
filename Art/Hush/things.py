"""What people carry: in front (-y here) is where a barrel or a blade points, and the origin is where the hand holds it. The pistol,
the knife, the phone and the suitcase are Model-Storage's; the silencer isn't."""
from base import *

CSM = 'Custom Story Maker/'


def slots(m, tinted=()):
    """Things wear the people's material: no colour of their owner's, except where they are one of `tinted`."""
    t = [np.array(rgb(c)) for c in tinted]
    for (part, mat), b in list(m.bins.items()):
        n = len(b['c'])
        for i in range(n):
            c = b['c'][i]; own = any(np.abs(np.array(c[:3]) - x).max() < 0.02 for x in t)
            b['uv'][i] = (5.5 if own else 0.5, 0.5)
            if own: b['c'][i] = (1, 1, 1, c[3])
    return m


def dress(look):
    """Their materials by name -> ('Suit', colour) with a finish."""
    return lambda mat: ('Suit', look.get(mat, look.get(mat.split(' ')[0], '#808080')))


def Gun():
    m = Model('Gun')
    def how(mat): return ('Suit', '#' + re.match(r'\w+ ([0-9A-F]{6})', mat)[1])
    m.merge(fetch(CSM + 'Pistol', how=how, alpha=finish(0.55)), at((0, 0, 0), (0, 0, 90)) @ move(-0.012, 0, -0.07))
    m.cyl((0, -0.262, 0.062), 0.0165, 0.17, 'Suit', '#141518', seg=20, rot=(90, 0, 0), bevel=0.003, alpha=finish(0.45)); m.cyl((0, -0.348, 0.062), 0.0075, 0.004, 'Suit', '#050505', seg=12, rot=(90, 0, 0), alpha=0.0)
    return slots(m)


def Knife():
    m = Model('Knife')
    for metal in (False, True):
        m.merge(fetch(CSM + 'Knife', how=lambda mat: ('Suit', '#' + re.match(r'\w+ ([0-9A-F]{6})', mat)[1]) if mat.startswith('Metallic C') == metal else (None, None), alpha=finish(0.8, True) if metal else finish(0.4)), at((0, 0, 0), (0, 0, 90)) @ move(0.0, 0, -0.02))
    return slots(m)


def Phone():
    m = Model('Phone')
    m.merge(fetch('Top-Down Arena/Smartphone', how=lambda mat: ('Suit', '#dff1ff' if 'screen' in mat else '#16171a'), alpha=finish(0.7)), scale(1.0, 1.85, 1.6))
    return slots(m)


def Case():
    m = Model('Case'); look = dict(SuitcaseB='#ff00ff', Steel='#9aa0a5', Rubber='#17181a', PlasticDark='#26272b')
    m.merge(fetch('Hotel Game/Suitcase Red', how=lambda mat: ('Suit', look.get(mat.split('.')[0], '#26272b')), alpha=finish(0.5)), Matrix.Identity(4))
    return slots(m, ('#ff00ff',))


def Paper():
    """A newspaper, held open."""
    m = Model('Paper')
    for s in (-1, 1):
        m.quad([(0, 0.0, -0.18), (s * 0.27, 0.05, -0.18), (s * 0.27, 0.05, 0.2), (0, 0.0, 0.2)][::s], 'Suit', '#e6e1d3', alpha=0.05); m.quad([(0, 0.001, -0.18), (s * 0.27, 0.051, -0.18), (s * 0.27, 0.051, 0.2), (0, 0.001, 0.2)][::-s], 'Suit', '#dcd7c8', alpha=0.05)
        for i in range(9): m.quad([(s * 0.03, 0.0035, 0.1 - i * 0.03), (s * 0.24, 0.0425, 0.1 - i * 0.03), (s * 0.24, 0.0425, 0.112 - i * 0.03), (s * 0.03, 0.0035, 0.112 - i * 0.03)][::s], 'Suit', '#8b867a', alpha=0.05)
        m.quad([(s * 0.03, 0.003, 0.135), (s * 0.24, 0.042, 0.135), (s * 0.24, 0.042, 0.175), (s * 0.03, 0.003, 0.175)][::s], 'Suit', '#2a2826', alpha=0.05)
    return slots(m)


THINGS = (Gun, Knife, Phone, Case, Paper)
