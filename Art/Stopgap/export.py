"""Makes everything the game loads from Resources/Stopgap, except the pictures (menu.py): python export.py [junk] [people]
[outhouse] [scenery]."""
from bench import *

what = sys.argv[1:] or ['junk', 'people', 'outhouse', 'scenery']


def send(name, *models):
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    obs = [root]
    for p in models:
        for o in grain(p).objects(parent=False)[1]:
            o.parent = root
            obs.append(o)
    kit.export(name, obs)
    print(name, sum(p.faces() for p in models), 'triangles,', round(os.path.getsize(os.path.join(OUT, name + '.fbx')) / 1e6, 2), 'MB')


for w in what:
    kit.clear()
    if w == 'junk':
        import junk
        send('Junk', *junk.everything().values())
    if w == 'people':
        import people
        send('Tourist', people.light(people.body()), people.light(people.hands()))
    if w == 'outhouse':
        import outhouse
        send('Outhouse', outhouse.outhouse())
    if w == 'scenery':
        import scenery
        send('Scenery', *scenery.everything().values())
