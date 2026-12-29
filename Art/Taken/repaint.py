"""Gives a model the game already has its ink (inks.py) again, without building it anew: python repaint.py Farm. For after INKS or NEAR
changed, and for whoever doesn't have the Model-Storage repository that parts of the farm come from."""
from yard import *
import inks

for name in sys.argv[1:]:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'))
    bpy.context.view_layer.update()
    for o in bpy.data.objects:
        if o.type == 'MESH':
            o.name = o.name.split('.')[0]
            inks.ink(o.data)
    kit.export(name, sorted(bpy.data.objects, key=lambda o: o.type != 'EMPTY'))
    print(name, round(os.path.getsize(os.path.join(OUT, name + '.fbx')) / 1e6, 2), 'MB', flush=True)
