"""Makes everything the game loads from Resources/DumpsterDive, except the pictures (textures.py, menu.py): python export.py [junk] [diver]
[furnace] [pit] [gull]. After a new pit the loose heaps have to be tipped out again: see BakeThePiles in Tests/DumpTests.cs."""
from base import *

what = sys.argv[1:] or ['junk', 'diver', 'furnace', 'pit', 'gull']


def send(name, *models):
    root = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(root)
    obs = [root]
    for p in models:
        for o in p.objects(parent=False)[1]:
            o.parent = root
            obs.append(o)
    kit.export(name, obs)
    print(name, sum(p.faces() for p in models), 'triangles,', round(os.path.getsize(os.path.join(OUT, name + '.fbx')) / 1e6, 2), 'MB')


for w in what:
    kit.clear()
    if w == 'junk':
        import junk
        send('Junk', *junk.everything().values())
    if w == 'diver':
        import diver
        send('Diver', diver.light(diver.body()), diver.light(diver.hands()))
    if w == 'furnace':
        import furnace
        send('Furnace', furnace.furnace())
    if w == 'pit':
        import pit
        whole, parts = pit.build()
        pit.measure((parts[0], parts[1]), os.path.join(OUT, 'Ground.bytes'))
        send('Pit', pit.split(whole, 'Ground'), pit.split(pit.rim(parts[0]), 'Rim', 3, 2), pit.skyline())
    if w == 'gull':
        import pit
        send('Gull', pit.gull())
