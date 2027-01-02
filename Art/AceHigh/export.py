"""Makes every model of Ace High, one FBX each, in Assets/Resources/AceHigh, and one .blend to open and look at:

    python3 export.py                     all of them
    python3 export.py Cardinal Balloon    only these
"""
from base import *
import islands, planes, props

ALL = {'Cardinal': planes, 'Kingfisher': planes, 'Rocket': planes, 'Airship': props, 'Balloon': props, 'Islands': islands, 'Far': islands}

if __name__ == '__main__':
    for n in [a for a in sys.argv[1:] if a in ALL] or list(ALL):
        kit.clear()
        make = getattr(ALL[n], n)
        model = ALL[n].finished(make) if hasattr(ALL[n], 'finished') else make()
        root, meshes = model.objects()
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, n + '.blend'), compress=True)
        kit.export(n, [root] + meshes)
        print(f'{n:10} {model.faces():6} triangles in {len(meshes):3} parts  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB', flush=True)
