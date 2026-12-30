"""Quick pictures while modelling: python3 look.py out.png <view> [samples] [width]. A view is how far along the canal, or several with commas between them, or: skater, folk, pieces"""
import sys, time
from base import *
from look_sky import evening

t = time.time()
kit.clear()
out, view = sys.argv[1], sys.argv[2]
samples, wide = int(sys.argv[3]) if len(sys.argv) > 3 else 24, int(sys.argv[4]) if len(sys.argv) > 4 else 1200


def shoot(sc, cam, out, wide, samples, tall=9 / 16):
    sc.camera = cam; sc.render.engine = 'CYCLES'
    sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces = samples, True, 4
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = wide, int(wide * tall), 100
    sc.view_settings.view_transform, sc.view_settings.exposure = 'Standard', 0.35
    sc.render.filepath, sc.render.image_settings.file_format = out, 'PNG'
    bpy.ops.render.render(write_still=True)



if __name__ == '__main__' and view in ('skater', 'back', 'face', 'folk', 'pieces'):
    objs = []
    if view == 'folk':
        import skater
        f = skater.Folk(); print(f.faces(), 'triangles')
        for i in range(10):
            one = Model('x'); one.bins = {k: v for k, v in f.bins.items() if k[0] == f'P{i}'}
            root, made = one.objects(); root.matrix_world = at((i * 0.85, 0, 0), (0, 0, 15)); objs += made
        box, size = ((3.8, 0, 0.9), 11), (wide, wide // 4)
    elif view == 'pieces':
        import pieces
        x = 0
        for f, k in ((pieces.Sails, 0.12), (pieces.Lantern, 1.5), (pieces.Floes, 1)):
            p = f(); print(p.name, p.faces()); root, made = p.objects(); root.matrix_world = at((x, 0, 0.8 if x < 1 else 0), (0, 0, 20), k); objs += made; x += 2.2
        box, size = ((2.2, 0, 0.6), 8), (wide, wide // 2)
    else:
        import skater, people
        m, sk = skater.Skater(); print(m.faces(), 'triangles')
        rig, objs = people.rig(m, sk, 'Skater'); [setattr(o, 'hide_render', True) for o in objs if o.name.endswith('Two')]; rig.rotation_euler = (0, 0, math.radians({'skater': 25, 'back': 200, 'face': 15}[view]))
        box, size = (((0, 0, 0.88), 3.4), (wide, wide * 5 // 4)) if view != 'face' else (((0, 0, 1.65), 0.9), (wide, wide))
    bpy.context.view_layer.update()
    kit.picture(out, objs, size, (0, -1, 0.12), samples, *box, 50, 0.6)
    sys.exit()

if __name__ == '__main__':
    import canal
    m = maps.land().Make()
    print('triangles', m.faces(), 'lamps', len(canal.lamps), 'bulbs', len(canal.bulbs), 'folk', len(canal.folk), f'{time.time() - t:.0f}s', flush=True)
    byp = {}
    for (p, mat), b in m.bins.items(): byp[mat] = byp.get(mat, 0) + sum(len(f) - 2 for f in b['f'])
    print(byp)
    _, made = m.objects()
    ice = Model('ice'); ice.part = 'I'
    ice.sweep(lambda q: [(-5, 0), (5, 0)], -24, 1020, 2, 'Jewel', '#1c2a38'); ice.objects()  # the ice, for now
    sc = evening(bpy.context.scene, maps.LIGHT['dim'])
    lights = []
    for p, k in canal.lamps:
        l = bpy.data.lights.new('L', 'POINT'); l.energy, l.shadow_soft_size, l.color = maps.LIGHT['lamp'] * 0.87 * k, 0.12, (1, 0.60, 0.28)
        o = bpy.data.objects.new('L', l); o.location = p; sc.collection.objects.link(o); lights.append(o)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.data.lens = 24; cam.data.clip_end = 2000
    h = float(sys.argv[5]) if len(sys.argv) > 5 else 2.2
    for one in view.split(','):
        s = float(one)
        near = {canal.part(s + d) for d in (-20, 0, 40, 80, 160, 240)}
        for o in made: o.hide_render = o.name.split('_')[0] not in near
        for o in lights: o.hide_render = (o.location - spot(s + 60, 0)).length > 170
        cam.location = spot(s, 0, h)
        cam.rotation_euler = (spot(s + 16, 0, h * 0.62) - cam.location).to_track_quat('-Z', 'Y').to_euler()
        shoot(sc, cam, out.replace('.png', '_' + one + '.png') if ',' in view else out, wide, samples)
    print(f'{time.time() - t:.0f}s')
