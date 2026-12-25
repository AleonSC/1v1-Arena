"""A quick look, by moonlight or by day: python3 look.py Dojo+Earth 2 1.7 8  9 1.5 11  out.png [day]
From where, towards where (Unity's metres). Needs the .blend files export.py leaves in work/."""
import sys
from base import *


def load(names):
    kit.clear()
    for n in names.split('+'):
        with bpy.data.libraries.load(os.path.join(WORK, n + '.blend')) as (src, dst): dst.objects = src.objects
        for o in dst.objects:
            if o: bpy.context.scene.collection.objects.link(o)


def shot(path, eye, to, size=(960, 540), samples=16, day=False, lens=24, threads=0):
    sc = bpy.context.scene
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); cam.data.lens = lens
    cam.location = U(*eye); cam.rotation_euler = (U(*to) - U(*eye)).to_track_quat('-Z', 'Y').to_euler()
    sun = bpy.data.objects.new('sun', bpy.data.lights.new('sun', 'SUN')); sun.data.energy = 3.4 if day else .5; sun.data.angle = .02
    sun.data.color = (1, .95, .85) if day else (.62, .75, 1)
    sun.rotation_euler = U(-.52, .72, -.46).to_track_quat('Z', 'Y').to_euler()
    for o in (cam, sun): sc.collection.objects.link(o)
    if threads: sc.render.threads_mode, sc.render.threads = 'FIXED', threads
    kit.render(path, cam, size, samples, (.35, .42, .55) if day else (.012, .018, .035), 0 if day else 1.5)


if __name__ == '__main__':
    a = sys.argv
    load(a[1])
    shot(os.path.abspath(a[8]), [float(x) for x in a[2:5]], [float(x) for x in a[5:8]], day='day' in a[9:], threads=int(a[a.index('threads') + 1]) if 'threads' in a else 0)
