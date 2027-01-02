"""Makes the models the game loads from Resources/ProbableCause: python export.py [wagon] [people] [props] [cars] [bridge] [road].
Driver, officer or dog instead of people makes only that one.
The menu's pictures are menu.py's, from the game itself. If the car's plan changes (Car.cs), write car.json anew first: see README.md."""
from layby import *

what = [w for w in sys.argv[1:] if not w.startswith('-') and w not in ('driver', 'officer', 'dog')] or (['people'] if len(sys.argv) > 1 else []) or ['wagon', 'people', 'props', 'cars', 'bridge', 'road']
for w in what:
    kit.clear()
    if w == 'wagon':
        import wagon
        send('Wagon', wagon.wagon(), light(wagon.tyre(), rays=12, reach=0.1, strong=0.6))
    if w == 'people':
        import people
        for name, models in people.people([w.title() for w in sys.argv[1:] if w in ('driver', 'officer', 'dog')]).items(): send(name, *[light(p, rays=16, reach=0.12, strong=0.7) for p in models])
    if w == 'props':
        import props
        send('Props', *props.small())
    if w == 'cars':
        import props
        send('Cars', *props.big())
    if w == 'bridge':
        import bridge
        send('Bridge', *bridge.bridge())
    if w == 'road':
        import road
        send('Road', *road.road())
