"""python3 lookship.py out.png x z height yaw [room ...]: what the ship looks like from a spot on the deck, with the lamps and the glow."""
import sys
from base import *
import ship

args = sys.argv[2:]
x, z, h, yaw = map(float, args[:4])
only = {int(a) for a in args[4:]} or None
kit.clear()
made = [o for m in ship.Ship(only) for o in m.objects()[1]]
print(sum(len(p.vertices) - 2 for o in made for p in o.data.polygons), 'triangles', flush=True)
COLOR = {'lamp': (1.0, 0.86, 0.66), 'alarm': (1, 0.12, 0.06), 'glow': (0.45, 0.75, 1.0)}
for which, kind, p, d, power, size, cone in ship.LIGHTS:
    if which == 'alarm': continue
    l = bpy.data.lights.new('L', kind); l.energy, l.color = power, COLOR[which]
    if kind == 'AREA': l.shape, l.size, l.size_y = 'RECTANGLE', size, size
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new('L', l); o.location = p; o.rotation_euler = Vector(d).to_track_quat('-Z', 'Y').to_euler(); o.visible_camera = False
    bpy.context.scene.collection.objects.link(o)
cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(cam)
cam.data.lens, cam.data.sensor_width, cam.data.clip_start = 18, 36, 0.05
cam.location = spot(x, z, h); a = math.radians(yaw)
cam.rotation_euler = Vector((-math.sin(a), -math.cos(a), -0.08)).to_track_quat('-Z', 'Y').to_euler()
kit.render(sys.argv[1], cam, (960, 540), 24, (0.002, 0.003, 0.006), 0.3)
