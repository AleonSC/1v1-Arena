"""Makes the models the game loads from Resources/YoureWelcome: python3 export.py [ground] [house] [green] [things] [far] [prey] [cat] [owner].
They don't need each other, so run several at once. The pictures of the menu are menu.py's. If the garden's plan changes (Garden.cs),
write garden.json anew first: see README.md."""
import subprocess, sys, os
from bench import *

ALL = ['ground', 'house', 'green', 'things', 'far', 'prey', 'cat', 'owner']
for w in [a for a in sys.argv[1:] if not a.startswith('-')] or ALL:
    if w in ('cat', 'owner'):  # these two are programs of their own: other bones, other benches
        subprocess.run([sys.executable, os.path.join(HERE, w + '.py')], check=True, stdout=subprocess.DEVNULL if '-q' in sys.argv else None)
        continue
    kit.clear()
    import garden as g
    if w == 'ground':
        send('Ground', g.lit(g.ground(), (g.deck(), g.stones()), rays=12), g.lit(g.stones(), rays=12), g.lit(g.soil(), rays=12), g.lit(g.pondlife(), rays=8))
    if w == 'house':
        house = g.house(); deck = g.deck()
        send('House', g.lit(house, rays=16, reach=0.9), g.lit(deck, (house,), rays=16), g.lit(g.fence(), rays=12), g.lit(g.holes(), rays=16, reach=0.2), g.lit(g.shed(), rays=16, reach=0.45))
    if w == 'green':
        frame, panes = g.greenhouse()
        send('Green', g.lit(frame, rays=12), panes, g.lit(g.ivy(), rays=12, reach=0.25), g.lit(g.trees(), rays=12, reach=1.2), g.lit(g.bushes(), rays=12, reach=0.4), g.lit(g.flowers(), rays=8, reach=0.25), g.lit(g.veg(), rays=10, reach=0.35))
    if w == 'things':
        send('Things', g.lit(g.things(), rays=14), g.washing())
    if w == 'far':
        send('Far', g.lit(g.far(), rays=8, reach=1.5))
    if w == 'prey':
        import prey
        send('Prey', prey.prey())
