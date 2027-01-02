"""
Builds the models of Wizard Duel and saves them twice: as .blend next to this file, to open and change by hand, and as FBX
in Assets/Resources/WizardDuel, which is what the game loads.

    blender -b -P Art/WizardDuel/build.py -- Ember Frost Props Hall

The hall also gets its light baked, into HallLight.png and HallAir.png. That takes a quarter of an hour, and a Blender newer
than 4.0 (which bakes it black) with the xatlas module. Blender's own Python module will do:

    pip install bpy xatlas numpy scipy
    python3 Art/WizardDuel/build.py -- Hall

Only want to change something by hand? Edit the .blend and run
export.py on it instead: build.py starts from nothing.
"""
import os
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, "..", "Blender")]
sys.dont_write_bytecode = True

import bpy
import sculpt
import duelist
from export import export  # noqa: E402  (the one next to this file)

ALL = ("Ember", "Frost", "Props", "Hall")


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    pictures = next((a[9:] for a in args if a.startswith("pictures=")), None)
    draft = "draft" in args
    for kind in [a for a in args if a in ALL] or ALL:
        began = time.time()
        bpy.ops.wm.read_factory_settings(use_empty=True)
        sculpt.materials.clear()
        duelist.DRAFT = 1.6 if draft else 1.0
        if kind == "Hall":
            import hall
            hall.build(draft)
        elif kind == "Props":
            import props
            props.build()
        else:
            import wizards
            wizards.build(kind)
        print(kind, "built in %.0f s," % (time.time() - began), sum(len(p.vertices) - 2 for o in bpy.data.objects if o.type == "MESH" for p in o.data.polygons), "triangles")
        if pictures and kind in ("Ember", "Frost"):
            portrait(kind, pictures)
        if not draft:
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, kind.lower() + ".blend"), compress=True)
            export(kind)


def portrait(kind, folder):
    sculpt.picture(folder + "/%s_front.png" % kind, (0, 1.05, 0), (1.2, 1.4, 4.4), 31, (620, 860))
    sculpt.picture(folder + "/%s_back.png" % kind, (0, 1.05, 0), (-1.8, 1.6, -4.2), 31, (620, 860))
    sculpt.picture(folder + "/%s_head.png" % kind, (0, 1.68, 0), (0.55, 1.7, 1.4), 32, (620, 620))
    sculpt.picture(folder + "/%s_wand.png" % kind, (0.62, 1.12, 0.25), (0.8, 1.2, 1.3), 30, (420, 620))


if __name__ == "__main__":
    main()
