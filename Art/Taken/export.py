"""Makes the models the game loads from Resources/Taken: python export.py [farm] [props] [ship] [alien] [farmer] [cow] [plants].
The pictures of the menu are menu.py's. If the farm's plan changes (Farm.cs), write farm.json anew first: see README.md."""
from yard import *
import inks

what = [w for w in sys.argv[1:] if not w.startswith('-')] or ['farm', 'props', 'ship', 'alien', 'farmer', 'cow', 'plants']


def send(name, *models):
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    obs = [root]
    for p in models:
        for o in p.objects(parent=False)[1]:
            inks.ink(o.data)
            o.parent = root
            obs.append(o)
    kit.export(name, obs)
    print(name, sum(p.faces() for p in models), 'triangles,', round(os.path.getsize(os.path.join(OUT, name + '.fbx')) / 1e6, 2), 'MB', flush=True)


for w in what:
    kit.clear()
    if w == 'farm':
        import farm, things
        send('Farm', farm.ground(), farm.barn(), farm.home(), farm.shed(), farm.roofs(), farm.far(), things.yard_())
    if w == 'props':
        import things
        send('Props', things.props())
    if w == 'ship':
        import ship
        send('Ship', ship.ship())
    if w in ('alien', 'farmer'):
        import people
        send(w.capitalize(), people.light(getattr(people, w)()), people.light(getattr(people, w + '_hands')()))
    if w == 'cow':
        import people
        p = people.cow(); p.bake(rays=16, reach=0.35, strong=0.7, floor=0.2)
        send('Cow', p)
    if w == 'plants':
        import plants
        send('Plants', plants.plants())
