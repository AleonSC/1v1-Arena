"""Makes every model of Skysunder, one FBX each, in Assets/Resources/Sunder, and one .blend to open and look at:

    python3 export.py              all of them
    python3 export.py Kiln Tarn    only these
"""
import sys
from base import *
import base, basin, kiln, tarn

ALL = {'Kiln': kiln.Kiln, 'Tarn': tarn.Tarn, 'Basin': basin.Basin, 'Rubble': basin.Rubble}

if __name__ == '__main__':
    names = [a for a in sys.argv[1:] if a in ALL] or list(ALL)
    for n in names:
        kit.clear()
        if n in base.FORMS:
            base.now[:] = [n, 0]
        model = ALL[n]()
        root, meshes = model.objects()
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(WORK, n + '.blend'), compress=True)
        for o in meshes:  # Unity only needs the one
            o.data.color_attributes.remove(o.data.color_attributes['Raw'])
        kit.export(n, [root] + meshes)
        print(f'{n:8} {model.faces():6} triangles in {len(meshes):3} parts  {os.path.getsize(os.path.join(OUT, n + ".fbx")) >> 10:5} KB', flush=True)
