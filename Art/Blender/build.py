"""
Builds the models of Saber Duel and saves them twice: as saber_*.blend next to this file, to open and change by hand, and
as FBX in Assets/Resources/SaberDuel, which is what the game loads.

    blender -b -P Art/Blender/build.py -- Dark Light Ring

Only want to change something by hand? Edit the .blend and run export.py on it instead: build.py starts from nothing.
"""
import os
import sys
import time

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
sys.dont_write_bytecode = True

import bpy
import sculpt
import duelist
from export import export


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    pictures = next((a[9:] for a in args if a.startswith("pictures=")), None)
    draft = "draft" in args
    for kind in [a for a in args if a in ("Dark", "Light", "Ring")] or ["Dark", "Light", "Ring"]:
        began = time.time()
        bpy.ops.wm.read_factory_settings(use_empty=True)
        sculpt.materials.clear()
        duelist.DRAFT = 1.6 if draft else 1.0
        if kind == "Ring":
            import ring
            ring.build()
        else:
            duelist.build(kind)
        print(kind, "built in %.0f s," % (time.time() - began), sum(len(p.vertices) - 2 for o in bpy.data.objects if o.type == "MESH" for p in o.data.polygons), "triangles")
        if pictures:
            show(kind, pictures)
        if not draft:
            path = os.path.join(HERE, "saber_%s.blend" % kind.lower())
            bpy.ops.wm.save_as_mainfile(filepath=path, compress=True)
            export(kind)


def show(kind, folder):
    for o in bpy.data.objects:
        if o.name.startswith("Open"):
            o.hide_render = True
    if kind == "Ring":
        sculpt.picture(folder + "/ring.png", (0, 0, 0), (0, 3.2, -8), 45, (1000, 560))
        return
    sculpt.picture(folder + "/%s_front.png" % kind, (0, 0.95, 0), (1.2, 1.4, 4.2), 30, (620, 860))
    sculpt.picture(folder + "/%s_back.png" % kind, (0, 0.95, 0), (-1.8, 1.6, -4.0), 30, (620, 860))
    sculpt.picture(folder + "/%s_head.png" % kind, (0, 1.62, 0), (0.45, 1.68, 1.1), 28, (620, 620))


if __name__ == "__main__":
    main()
