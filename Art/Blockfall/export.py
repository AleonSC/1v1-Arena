"""Makes the models the game loads from Resources/Blockfall: python export.py [blocks] [shaft] [runner]. The menu's picture: menu.py."""
from stuff import *

what = sys.argv[1:] or ['blocks', 'shaft', 'runner']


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
    if w == 'blocks':
        import blocks
        send('Blocks', *blocks.everything().values())
    if w == 'shaft':
        import shaft
        send('Shaft', *shaft.everything())
    if w == 'runner':
        import runner
        send('Runner', *runner.everything())
