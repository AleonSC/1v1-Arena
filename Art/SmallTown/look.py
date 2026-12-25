"""Pictures of the town for whoever is modelling it, into work/: python look.py [view ...] (all of VIEWS without)."""
from bench import *

VIEWS = {  # from where, towards where, how wide, whether the roofs are off
    'giant': ((0, -46, 43), (0, -4, 0), 62, False),
    'rooms': ((0, -40, 52), (0, -2, 0), 62, True),
    'street': ((-8.5, 0.6, 1.3), (-16, 4.6, 1.9), 72, False),
    'square': ((3.5, -17.5, 1.2), (-4, -8, 2.2), 72, False),
    'bakery': ((-24.5, 5.4, 1.2), (-24.2, 11, 1.5), 85, False),
    'crack': ((-9, 4.6, -0.3), (-8.6, 1.5, 0.2), 80, False),
    'north': ((-2.5, 24.6, 1.3), (4, 16, 2.0), 75, False),
}


def draw(name, samples=16, size=(1100, 700), extra=()):
    import town
    eye, to, wide, bare = VIEWS[name]
    a = town.build()
    try:
        import things
        a += things.placed()
    except ImportError:
        pass
    look(a, name, eye, to, wide, size, samples, hide=[h['name'] + 'Roof' for h in TOWN['houses']] if bare else ())


if __name__ == '__main__':
    for v in sys.argv[1:] or VIEWS:
        kit.clear()
        draw(v)
