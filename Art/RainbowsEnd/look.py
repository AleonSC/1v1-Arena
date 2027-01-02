"""Pictures of the models, to see what one is doing:  python3 look.py Course 0 3.5 -14  0 1.5 10  out.png"""
import sys
from base import *
import land, things, folk


def sky():
    sc = bpy.context.scene
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN'))
    sun.data.energy, sun.data.color, sun.data.angle = 4.2, (1, 0.92, 0.78), 0.03
    sun.rotation_euler = SUN.to_track_quat('Z', 'Y').to_euler()
    sc.collection.objects.link(sun)


def shoot(path, eye, to, size=(960, 540), lens=26, samples=20):
    """eye, to: in the game's axes."""
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    cam.data.lens = lens; cam.data.clip_end = 900
    cam.location = G(*eye)
    cam.rotation_euler = (G(*to) - G(*eye)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(cam)
    sc = bpy.context.scene
    kit.render(path, cam, size, samples, (0.42, 0.62, 0.92))
    bpy.data.objects.remove(cam)


if __name__ == '__main__':
    name, *n, out = sys.argv[1:]
    n = [float(v) for v in n]
    kit.clear()
    model = {**things.ALL, **folk.ALL, 'Course': land.Course}[name]()
    model.objects()
    sky()
    for i in range(0, len(n), 6):
        shoot(out.replace('.png', f'{i // 6}.png') if len(n) > 6 else out, n[i:i + 3], n[i + 3:i + 6])
