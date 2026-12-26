"""Makes the models the game loads from Resources/Cause: python export.py [wagon] [people] [props] [cars] [road].
The menu's pictures are menu.py's. If the car's plan changes (Car.cs), write car.json anew first: see README.md."""
from layby import *

what = [w for w in sys.argv[1:] if not w.startswith('-')] or ['wagon', 'people', 'props', 'cars', 'road']
for w in what:
    kit.clear()
    if w == 'wagon':
        import wagon
        send('Wagon', wagon.wagon(), light(wagon.tyre(), rays=12, reach=0.1, strong=0.6))
    if w == 'people':
        import people
        for name, models in people.people().items(): send(name, *[light(p, rays=16, reach=0.12, strong=0.7) for p in models])
    if w == 'props':
        import props
        send('Props', *props.small())
    if w == 'cars':
        import props
        send('Cars', *props.big())
    if w == 'road':
        import road
        send('Road', *road.road())
