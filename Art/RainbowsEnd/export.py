"""Makes every model of Rainbow's End, one FBX each, in Assets/Resources/RainbowsEnd, and one .blend to open and look at:

    python3 export.py                all of them
    python3 export.py Course Sack    only these
"""
import sys
from base import *
import folk, land, things

ALL = {'Course': land.Course, **things.ALL, **folk.ALL}

if __name__ == '__main__':
    for name in [a for a in sys.argv[1:] if a in ALL] or list(ALL):
        kit.clear()
        model = ALL[name]()
        root, meshes = model.objects()
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, name + '.blend'), compress=True)
        kit.export(name, [root] + meshes)
        print(f'{name:10} {model.faces():6} triangles in {len(meshes):3} parts  {os.path.getsize(os.path.join(OUT, name + ".fbx")) >> 10:5} KB', flush=True)
