"""python looks.py real|toys|manga|pixel [size .5] [samples 16]: the hall as that look, into pictures/work"""
import sys, math, os, time
import numpy as np, bpy
from mathutils import Matrix, Vector
import folk, stage, hall
from folk import *
from stage import *
from hall import Hall, HALL, EYE, PITCH, F0, W0

OUT = folk.WORK

def camera(loc, look=None, pitch=PITCH, yaw=0, fov=None, res=(1920, 1080)):
    s = bpy.context.scene; cd = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', cd); s.collection.objects.link(o); s.camera = o; o.location = loc; cd.clip_end = 600
    if look is not None: o.rotation_euler = (Vector(look) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    else: o.rotation_euler = (math.radians(90 - pitch), 0, math.radians(yaw))
    cd.sensor_fit = 'HORIZONTAL'; cd.angle = fov or 2 * math.atan(W0 / 2 / F0); s.render.resolution_x, s.render.resolution_y = res; return o

def area(loc, w, h, power, col, rotx=0, roty=0, rotz=0):
    l = bpy.data.lights.new('a', 'AREA'); l.shape = 'RECTANGLE'; l.size = w; l.size_y = h; l.energy = power; l.color = lin(rgb(col)); o = bpy.data.objects.new('a', l); o.matrix_world = Matrix((move(*loc) @ rot('z', rotz) @ rot('x', rotx) @ rot('y', roty)).tolist()); bpy.context.scene.collection.objects.link(o); o.visible_camera = False; return o

def render(name, k, n, exr=False):
    s = bpy.context.scene; s.render.resolution_percentage = int(k * 100); s.cycles.samples = n; s.cycles.use_denoising = True; s.cycles.use_adaptive_sampling = True; s.cycles.adaptive_threshold = .03; s.cycles.max_bounces = 4; s.cycles.diffuse_bounces = 2; s.cycles.transparent_max_bounces = 8
    s.render.threads_mode = 'AUTO'; s.render.filepath = os.path.join(OUT, name); s.render.image_settings.file_format = 'PNG'; t = time.time(); bpy.ops.render.render(write_still=True); print(name, round(time.time() - t), 's')

def passes(name, k, n):
    """Colour, shape, distance and who's who, for the looks that are drawn afterwards."""
    s = bpy.context.scene; v = s.view_layers[0]; v.use_pass_z = v.use_pass_normal = v.use_pass_object_index = v.use_pass_diffuse_color = v.use_pass_emit = True
    for i, o in enumerate(s.objects): o.pass_index = i % 32000 + 1
    s.render.image_settings.media_type = 'MULTI_LAYER_IMAGE'; s.render.image_settings.file_format = 'OPEN_EXR_MULTILAYER'; s.render.image_settings.color_depth = '32'; s.cycles.pixel_filter_type = 'BOX'; s.cycles.filter_width = .01
    s.render.resolution_percentage = int(k * 100); s.cycles.samples = n; s.cycles.use_denoising = True; s.cycles.max_bounces = 2; s.cycles.diffuse_bounces = 1; s.render.filepath = os.path.join(OUT, name + '.exr'); t = time.time(); bpy.ops.render.render(write_still=True); print(name, round(time.time() - t), 's')

def shots(h, look, k, n, only, how, dof=None, pitch=PITCH):
    w, p = h.targets['moth']; tall = p.v[:, 2].max(); d = math.hypot(w[0], w[1], EYE)
    def blur(o, dist, f):
        if dof: o.data.dof.use_dof = True; o.data.dof.focus_distance = dist; o.data.dof.aperture_fstop = f; o.data.lens = o.data.lens
    if not only or 'wide' in only: o = camera((0, 0, EYE), pitch=pitch); blur(o, d + 3, dof); how(look + '_wide', k, n)
    if not only or 'phone' in only: o = camera((0, 0, EYE), look=(w[0], w[1], tall * .5), fov=2 * math.atan(tall * .62 / d * .6), res=(900, 1500)); blur(o, d, (dof or 1) * 14); how(look + '_phone', k, n)
    if not only or 'five' in only:
        for o in list(bpy.data.objects):
            if o.type == 'MESH': o.hide_render = True
        for i, (key, (w, p)) in enumerate(h.targets.items()): put(mesh(p, h.mats, key), move(300 + i * 3, 0, 0) @ rot('z', -16))
        tall = max(p.v[:, 2].max() for _, p in h.targets.values()); hi = tall * .98
        o = camera((306, -40, tall * .5 + 6), look=(306, 0, hi * .48), fov=2 * math.atan(7.5 / 40.4), res=(2500, 500)); s = bpy.context.scene; s.render.film_transparent = True; how(look + '_five', k, n); s.render.film_transparent = False

if __name__ == '__main__':
    look = sys.argv[1]; k = float(sys.argv[2]) if len(sys.argv) > 2 else .5; n = int(sys.argv[3]) if len(sys.argv) > 3 else 16; only = sys.argv[4].split(',') if len(sys.argv) > 4 else None
    s = new(); bg = s.world.node_tree.nodes['Background']; plain = lambda a, b, c: render(a + '.png', b, c)
    c = HALL @ np.array([20, 85, 0, 1])
    def five_light(e, col='#ffffff'): area((300, -12, 14), 9, 9, e, col, rotx=42)
    if look == 'real':
        h = Hall([material(glow=2.2), material('clear', clear=True), material('lamp', glow=30)], soft=True)
        bg.inputs[0].default_value = (1, .86, .68, 1); bg.inputs[1].default_value = .05
        for a in range(-20, 90, 22):
            for b in range(12, 180, 24): q = HALL @ np.array([a, b, 0, 1]); area((q[0], q[1], 11.1), 5, 5, 3600, '#ffe2bd', rotz=28)
        q = HALL @ np.array([13, 14, 0, 1]); area((-2, 9, 11.3), 7, 4, 2200, '#fff0dc', rotx=20); five_light(2600)
        s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = -.1
        shots(h, look, k, n, only, plain)
    if look == 'toys':
        m = [material(glow=1.2, coat=1, rough=.32, bevel=.03, nometal=True), material('clear', clear=True, coat=1), material('lamp', glow=8)]
        h = Hall(m, toys=1.85, roof=False, soft=True, people=2100, spread=(-45, 88, 6, 150))
        floor = [o for o in bpy.data.objects if o.name.startswith('shape')][0]; bg.inputs[0].default_value = (.55, .82, .93, 1); bg.inputs[1].default_value = .75
        l = bpy.data.lights.new('sun', 'SUN'); l.energy = 3.4; l.angle = .25; l.color = lin(rgb('#fff0d8')); o = bpy.data.objects.new('sun', l); s.collection.objects.link(o); o.rotation_euler = (math.radians(38), math.radians(28), 0)
        s.view_settings.view_transform = 'Standard'; shots(h, look, k, n, only, plain, dof=.15, pitch=17)
    if look == 'manga':
        h = Hall([material(glow=1, rough=.9, nometal=True), material('clear', rough=.9), material('lamp', glow=8)], people=3300)
        bg.inputs[0].default_value = (1, 1, 1, 1); bg.inputs[1].default_value = .55
        l = bpy.data.lights.new('sun', 'SUN'); l.energy = 2.4; l.angle = .02; o = bpy.data.objects.new('sun', l); s.collection.objects.link(o); o.rotation_euler = (math.radians(40), math.radians(38), 0)
        for o in bpy.data.objects:  # the roof lets the light in
            if o.type == 'MESH' and o.name.startswith(('shape', 'lamp')) and min((o.matrix_world @ Vector(b)).z for b in o.bound_box) > 10.5: o.visible_shadow = False
        shots(h, look, k, n, only, passes)
    if look == 'pixel':
        h = Hall([material(glow=1, rough=.9, nometal=True), material('clear', rough=.9), material('lamp', glow=8)], toys=1.45, roof=False, people=2150, spread=(-45, 88, 6, 120), wedge=False)
        bg.inputs[0].default_value = (.8, .86, 1, 1); bg.inputs[1].default_value = .7
        l = bpy.data.lights.new('sun', 'SUN'); l.energy = 2.6; l.angle = .01; o = bpy.data.objects.new('sun', l); s.collection.objects.link(o); o.rotation_euler = (math.radians(35), math.radians(30), math.radians(28))
        def iso(at, wide, res, name):
            q = np.array(at, float); d = np.array(HALL[:3, :3] @ np.array([-math.sin(math.radians(45)), -math.cos(math.radians(45)), 0])); e = math.radians(33); o = camera(tuple(q - 0 + (d * math.cos(e) + np.array([0, 0, math.sin(e)])) * 150), look=tuple(q), res=res); o.data.type = 'ORTHO'; o.data.ortho_scale = wide; passes(name, 1, n)
        if not only or 'wide' in only: iso((3, 32, 0), 43, (640, 360), 'pixel_wide')
        w, p = h.targets['moth']
        if not only or 'phone' in only: iso((w[0], w[1], .95), 2.7, (90, 150), 'pixel_phone')
        if not only or 'five' in only:
            for o in list(bpy.data.objects):
                if o.type == 'MESH': o.hide_render = True
            d = HALL[:3, :3] @ np.array([math.cos(math.radians(45)), -math.sin(math.radians(45)), 0])
            for i, (key, (w, p)) in enumerate(h.targets.items()): a = np.array([500, 0, 0]) + d * (i - 2) * 3; put(mesh(p, h.mats, key), move(*a) @ rot('z', -17))
            s.render.film_transparent = True; iso((500, 0, 1.0), 15, (320, 64), 'pixel_five')
