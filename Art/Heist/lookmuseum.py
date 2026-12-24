"""python3 lookmuseum.py out.png x height z lookx lookheight lookz [set ...]: stand somewhere in the museum. No sets: work light."""
import sys, time, math, bpy
from mathutils import Vector
import kit, museum
t = time.time(); kit.clear()
ms = museum.Museum(); made = []
for m in ms: made += m.objects()[1]
print('triangles', {m.name: m.faces() for m in ms}, sum(m.faces() for m in ms), f'{time.time() - t:.0f}s', flush=True)
a = [float(v) for v in sys.argv[2:8]]; sets = sys.argv[8:]
cam = bpy.data.objects.new('c', bpy.data.cameras.new('c')); cam.data.lens = 18; bpy.context.scene.collection.objects.link(cam)
cam.location = museum.spot(a[0], a[2], a[1]); cam.rotation_euler = (museum.spot(a[3], a[5], a[4]) - cam.location).to_track_quat('-Z', 'Y').to_euler()
if sets:
    import bake
    bake.lights(sets)
else:
    l = bpy.data.lights.new('w', 'POINT'); l.energy = 900; l.shadow_soft_size = 0.6; o = bpy.data.objects.new('w', l); o.location = cam.location + Vector((0, 0, 1.2)); bpy.context.scene.collection.objects.link(o)
kit.render(sys.argv[1], cam, (960, 540), 12, (0.05, 0.05, 0.06))
