"""Makes the models the game loads from Resources/SmallTown: python export.py [town] [props] [gear] [room].
The pictures of the menu are menu.py's. If the plan changes (Town.cs), write town.json anew first: see README.md."""
from bench import *

for w in [w for w in sys.argv[1:] if not w.startswith('-')] or ['town', 'props', 'gear', 'room']:
    kit.clear()
    if w == 'town':
        import town
        send('Town', *town.build())
    if w == 'props':
        import things
        send('Props', things.props())
    if w == 'gear':
        import gear
        send('Gear', gear.gear())
    if w == 'room':
        import room
        send('Room', room.table(), room.room())
