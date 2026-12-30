"""A look at the people as built, from the files the game gets: python show.py [names]. Renders work/people.png (everybody from
the front and the back) and work/faces.png, coloured as people.py's SHOWN says."""
import os, sys
from base import *
import people as P


def bring(name, x, turn_=0.0):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, name + '.fbx'), colors_type='SRGB')
    got = [o for o in bpy.data.objects if o not in before]
    for o in got:
        if o.type == 'MESH': P.colour_in(o, name)
    for o in [o for o in got if o.parent is None]:
        o.matrix_world = Matrix.Translation((x, 0, 0)) @ Matrix.Rotation(turn_, 4, 'Z') @ o.matrix_world
    return got


def studio():
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.samples = int(os.environ.get('SAMPLES', 32))
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.42, 0.44, 0.48, 1)
    for name, e, rx, rz in (('key', 2.6, 48, -30), ('rim', 1.6, 60, 150)):
        s = bpy.data.lights.new(name, 'SUN'); s.energy = e; s.angle = 0.25; o = bpy.data.objects.new(name, s); sc.collection.objects.link(o); o.rotation_euler = (math.radians(rx), 0, math.radians(rz))
    cam = bpy.data.cameras.new('c'); c = bpy.data.objects.new('c', cam); sc.collection.objects.link(c); sc.camera = c; cam.type = 'ORTHO'
    return sc, c, cam


def shot(sc, c, cam, path, at, to, wide, res):
    c.location = at; c.rotation_euler = (Vector(to) - Vector(at)).to_track_quat('-Z', 'Y').to_euler(); cam.ortho_scale = wide
    sc.render.resolution_x, sc.render.resolution_y = res; sc.render.filepath = path; bpy.ops.render.render(write_still=True)


def people(names):
    kit.clear()
    sc, c, cam = studio()
    step_ = 0.92
    for i, n in enumerate(names): bring(n, i * step_)
    mid = (len(names) - 1) * step_ / 2; wide = max(len(names) * step_, 1.25)
    px = int(min(2400, 520 * len(names))); res = (px, int(px * 2.0 / wide)); wide = max(wide, 2.0)
    shot(sc, c, cam, os.path.join(WORK, 'people.png'), (mid, -6, 1.25), (mid, 0, 0.93), wide, res)
    shot(sc, c, cam, os.path.join(WORK, 'peopleBack.png'), (mid - 2.0, 6, 1.6), (mid, 0, 0.93), wide, res)
    # faces
    kit.clear()
    sc, c, cam = studio()
    for i, n in enumerate(names): bring(n, i * 0.34, math.radians(18))
    mid = (len(names) - 1) * 0.34 / 2; wide = len(names) * 0.34
    res = (int(min(2400, 420 * len(names))), int(min(2400, 420 * len(names)) * 0.46 / wide))
    shot(sc, c, cam, os.path.join(WORK, 'faces.png'), (mid, -4, 1.62), (mid, 0, 1.62), wide, res)


if __name__ == '__main__':
    people(sys.argv[1:] or [f.__name__ for f in P.LOOKS])
