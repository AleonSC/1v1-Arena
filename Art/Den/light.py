"""Lights the living room once, in Blender, so that Unity only has to add it up. In this order:

    python3 light.py build      the room with its light-map coordinates  -> work/den.blend, Room.fbx and Props.txt (see decor.py)
    python3 light.py lamps      \\
    python3 light.py night       } one light set each (they can run side by side) -> work/
    python3 light.py extra      /
    python3 light.py lamps1    how much of the lamps' light is whose: the floor lamp, the long table's, the nook's
    python3 light.py lamps2    and the kitchen's, the hallway's, the bedroom's
    python3 light.py lamps3    and the ceiling fan's
    python3 light.py around     what it looks like all round
    python3 light.py pack       -> Lamps.png, Lamps1.png, Lamps2.png, Night.png, Extra.png, Around.png
    python3 light.py air        how strong it is for whoever walks through it -> DenAir.cginc

    python3 light.py sky        after a change to Sky() in room.py and nothing else: puts only that into Room.fbx, so the light can stay as it is

Six pictures come out, all but Lamps1 and Lamps2 as sqrt(8 * light / 6):
  Lamps.png   all the lamps together, in colour, on everything that never moves
  Lamps1.png  whose share of that is how large, as sqrt(share): the floor lamp's in red, the long table's in green, the nook's in blue, the ceiling fan's in its alpha. Each of them has its own switch
  Lamps2.png  the same for the kitchen's, the hallway's and the bedroom's
  Night.png   what's always there: the lights on the games' shelf, the fire, the lava lamp, the yard outside
  Extra.png   the TV's glow in red, what the porch lets in through the open door in green, the small TV's glow in blue
  Around.png  what the room looks like all round, for reflections
"""
import math
import time
from base import *
import bake, hall, kitchen, look, nook, props, room  # bake is Heist's: ../Heist/bake.py

SIZE, HALF = 2048, 1024
PANO, EYE = (1024, 512), (1.9, 1.1, 0.0)  # Around in Den.cginc knows where it was taken from
TOP = 6.0
GAIN = 8.0  # the lamps are as weak as real ones: brightened until the walls come out right, so that no steps show in the dark
BLEND = os.path.join(WORK, 'den.blend')
from room import FIRE, LAVA, ahead_
DARK = ('Glow', 'Screen', 'Shade')  # they shine by themselves, or look as if
LAMPS = {'lamps1': ('floor', 'table', 'nook'), 'lamps2': ('kitchen', 'hall', 'bed'), 'lamps3': ('fan', None, None)}  # which of room.lamps() is told apart by which colour: Lamp in Dimmer.cs has the same order, but for the garage's, which is baked by garage.py
GREY = ('extra', *LAMPS)  # sets that are told apart like that, on grey surfaces


def pieces_(v, f):
    """(which loose piece each corner belongs to, where they begin, where they end)"""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    e = np.concatenate([f[:, :2], f[:, 1:]]); count, which = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(v), len(v))), directed=False)
    lo, hi = np.full((count, 3), 1e9), np.full((count, 3), -1e9); np.minimum.at(lo, which, v); np.maximum.at(hi, which, v); return which, lo, hi


def sizes(v, f):
    """How big each loose piece should be on the light map: floor and walls get their share, small things less."""
    which, lo, hi = pieces_(v, f); count = len(lo)
    d = hi - lo; big, thick = d.max(1), np.sort(d, 1)[:, 1]
    k = np.full(count, 1.0)
    k[big < 0.3] = 0.6; k[big < 0.06] = 0.35; k[lo[:, 2] > TALL - 0.1] = 0.4; k[hi[:, 1] < -DEEP - 0.1] = 0.35; k[lo[:, 1] > DEEP - 0.05] = 0.6; k[lo[:, 1] > DEEP + 0.05] = 0.4
    k[(lo[:, 1] > DEEP + 0.05) & (hi[:, 2] < TALL - 0.1)] = 0.8  # the nook and the kitchen, which you see from close by
    k[(lo[:, 1] > DEEP + 0.05) & (big < 0.3)] = 0.5
    cook = (lo[:, 0] > WIDE + 0.05) & (hi[:, 2] < TALL - 0.1); k[cook] = 0.8; k[cook & (big < 0.3)] = 0.5
    k[(hi[:, 2] < 0.02) & (thick > 1)] = 1.5
    k[(lo[:, 1] > DEEP + 0.05) & (d[:, 1] < 0.01) & (d[:, 1] > 0.004) & (thick > 1) & (hi[:, 0] < 0.2 - nook.LEFT)] = 1.3  # the back of its shelf, where the shadow of every board shows
    mid = (lo + hi) / 2; T = PLAN['things']; near = lambda at_, far: np.linalg.norm(mid[:, :2] - np.array(at_)[:2], axis=1) < far
    k[near(spot(*PLAN['things']['CoffeeTable'][:2]), 0.3) & (big < 0.05)] = 2.0  # popcorn: each piece with its own light and dark
    back = (lo[:, 1] > DEEP + 0.05) & ((lo[:, 0] > -hall.X1 - 0.05) | (lo[:, 1] > -hall.TZ1 - 0.05))  # the hallway and what's off it: large and plain
    k[back] = 0.55; k[back & (big < 0.3)] = 0.4; k[back & (lo[:, 2] > hall.HIGH - 0.05)] = 0.35
    return k[which][:, None].astype(np.float32)


def eyes():
    """Where somebody could be who looks at it all."""
    all_ = [spot(x, z, y) for x in (-2.4, -1.2, 0, 1.2, 2.4, 3.4, 4.2) for z in (-2.2, -1, 0.2, 1.4) for y in (0.5, 1.2, 2.1)] + [spot(x, -2.9, y) for x in (-0.1, 1.4, -1.4) for y in (0.9, 1.5)] + [spot(x, z, y) for x, z in ((2.7, -2.9), (3.8, -2.9), (-0.2, -4.0), (0.7, -4.2), (2.0, -4.1), (3.0, -3.8), (3.8, -3.8)) for y in (0.5, 1.2, 2.1)] + [spot(x, z, y) for x, z in ((3.85, 2.2), (2.9, 2.2), (-0.6, -2.3), (3.3, -2.3)) for y in (0.9, 1.5)]
    all_ += [spot(x, z, y) for x in (-3.65, -4.3) for z in (-2.3, -1.1, 0, 1.1, 2.0) for y in (0.5, 1.2, 2.1)] + [kitchen.PLACE @ spot(x, z, y) for x, z, y in ((kitchen.FX + 0.15, -3.2, 0.55), (kitchen.FX + 0.15, -3.2, 1.0), (kitchen.FX + 0.15, -3.2, 1.3), (kitchen.MX + 0.085, -3.3, 1.05), (-1.6, -3.2, 2.0))]
    all_ += [spot(x, z, y) for x, z in ((-5.5, -1.9), (-6.6, -1.6), (-6.6, -2.1), (-8.0, -1.4), (-7.9, -4.6)) for y in (0.6, 1.2, 1.8)]  # from the garage, through its door
    all_ += [spot(x, z, y) for x, z in ((-1.4, -3.0), (-1.4, -4.4), (-1.5, -5.2), (-1.4, -6.2), (-2.4, -4.1), (-2.4, -5.9), (-3.4, -5.0), (-4.2, -4.5), (-4.2, -5.5), (-5.0, -4.7), (-5.3, -5.6), (-5.3, -6.9), (-3.8, -6.8), (-2.4, -6.8), (-3.8, -4.0)) for y in (0.6, 1.2, 1.7)]
    return all_


def build():
    import xatlas
    kit.clear(); t = time.time()
    m = room.Everything()
    made = [kit.build(f'{part}_{mat}', b, mat) for (part, mat), b in sorted(m.bins.items())]
    for o in made: tri = o.modifiers.new('tri', 'TRIANGULATE'); tri.keep_custom_normals = True
    dg = bpy.context.evaluated_depsgraph_get()
    for o in made:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.name = o.name; o.modifiers.clear(); o.data = me
    whole = {o: o.data.copy() for o in made if o.name.startswith('Curtain')}  # so many folds behind folds that slits would show
    gone = bake.seen([o for o in made if not o.name.startswith('Sky')], eyes())
    for o, me in whole.items(): o.data = me; me.name = o.name
    print(f'{gone} hidden triangles taken out, {sum(len(o.data.polygons) for o in made)} left in {len(made)} meshes, {time.time() - t:.0f}s', flush=True)
    lit = [o for o in made if o.name.split('_')[-1] not in DARK and not o.name.startswith('Sky')]
    atlas = xatlas.Atlas()
    for o in lit:
        me = o.data
        v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v)
        f = np.empty(len(me.loops), np.uint32); me.loops.foreach_get('vertex_index', f)
        v, f = v.reshape(-1, 3), f.reshape(-1, 3); atlas.add_mesh(v * sizes(v, f), f)
    c, p = xatlas.ChartOptions(), xatlas.PackOptions()
    c.max_iterations, c.normal_deviation_weight, c.max_cost = 1, 1.0, 4.0
    p.resolution, p.padding, p.bilinear, p.rotate_charts = SIZE, 2, True, True
    lo, hi, p.texels_per_unit = 20.0, 400.0, 110.0
    for _ in range(9):
        atlas.generate(c, p)
        print(f'{p.texels_per_unit:.1f} texels a metre: {atlas.atlas_count} page(s), {atlas.chart_count} charts, {atlas.utilization:.0%} full, {time.time() - t:.0f}s', flush=True)
        if atlas.atlas_count == 1:
            lo = p.texels_per_unit
            if hi - lo < 3: break
        else:
            hi = p.texels_per_unit
            if hi - lo < 3: p.texels_per_unit = lo; atlas.generate(c, p); break
        p.texels_per_unit = (lo + hi) / 2 if hi < 400 else lo * 1.3
    for i, o in enumerate(lit):
        _, idx, uv = atlas.get_mesh(i); o.data.uv_layers.new(name='Light').data.foreach_set('uv', uv[idx.ravel()].astype(np.float32).ravel())
    for o in made:
        if 'Light' not in o.data.uv_layers: o.data.uv_layers.new(name='Light')
        o.data.uv_layers['UVMap'].active_render = True
    bpy.ops.wm.save_as_mainfile(filepath=BLEND, compress=True)
    root = bpy.data.objects.new('Room', None); bpy.context.scene.collection.objects.link(root)
    for o in made: o.parent = root
    kit.export('Room', [root] + made); import decor; decor.cut()
    print('Room.fbx', os.path.getsize(os.path.join(OUT, 'Room.fbx')) >> 10, f'KB, {time.time() - t:.0f}s')


def sky():
    kit.clear(); old = os.path.join(OUT, 'Room.fbx'); bpy.ops.import_scene.fbx(filepath=old); root = bpy.data.objects['Room']; made = [o for o in root.children if not o.name.startswith('Sky')]
    for o in [o for o in root.children if o.name.startswith('Sky')]: bpy.data.objects.remove(o)
    _, new = room.Sky().objects(False)
    for o in new:
        o.data.uv_layers.new(name='Light'); o.data.uv_layers['UVMap'].active_render = True; o.parent = root
    kit.export('Room', [root] + sorted(made + new, key=lambda o: o.name)); print('Room.fbx', os.path.getsize(old) >> 10, 'KB')


def among(nt, socket, lo, hi):
    """1 where a value is between two others."""
    a, b, k = (nt.nodes.new('ShaderNodeMath') for _ in range(3))
    a.operation, b.operation, k.operation = 'GREATER_THAN', 'LESS_THAN', 'MULTIPLY'; a.inputs[1].default_value, b.inputs[1].default_value = lo, hi
    nt.links.new(socket, a.inputs[0]); nt.links.new(socket, b.inputs[0]); nt.links.new(a.outputs[0], k.inputs[0]); nt.links.new(b.outputs[0], k.inputs[1])
    return k.outputs[0]


def lamp(kind, at_, power, size, col, to=None, spread=None):
    l = bpy.data.lights.new('L', kind); l.energy, l.color = power, col
    if kind == 'AREA':
        l.size = size
        if spread: l.spread = math.radians(spread)
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new('L', l); o.location = at_; bpy.context.scene.collection.objects.link(o)
    if to is not None: o.rotation_euler = (to - o.location).to_track_quat('-Z', 'Y').to_euler()
    return o


def small_tv():
    """Right in front of its glass, and which way it looks."""
    (x, y, z), turn = PLAN['screen2'][:3], math.radians(PLAN['screen2'][5]); u, v = math.sin(turn), math.cos(turn)
    return (x + 0.03 * u, y, z + 0.03 * v), (u, 0, v)


def shine(sets):
    """What gives light in these sets, and only that. In those of GREY the three are told apart by colour, on grey surfaces."""
    for o in bpy.data.objects:
        if o.name.endswith('_Glow'): o.visible_shadow = False  # the lamps are inside
    if 'pano' not in sets:
        shades = bpy.data.materials['Shade']; b = [n for n in shades.node_tree.nodes if n.type == 'BSDF_DIFFUSE'] or [shades.node_tree.nodes.new('ShaderNodeBsdfDiffuse')]
        b[0].inputs['Color'].default_value = (0, 0, 0, 1); shades.node_tree.links.new(b[0].outputs[0], [n for n in shades.node_tree.nodes if n.type == 'OUTPUT_MATERIAL'][0].inputs[0])
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        nt = m.node_tree; b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED']
        if not b: continue
        b = b[0]; strength = b.inputs['Emission Strength']
        if m.name == 'Glow':
            col = [n for n in nt.nodes if n.type == 'VERTEX_COLOR'][0]; k = nt.nodes.new('ShaderNodeMath'); k.operation = 'MULTIPLY'; k.inputs[1].default_value = 9.0
            nt.links.new(among(nt, col.outputs['Alpha'], -0.1 if 'pano' in sets else 5, 0.1), k.inputs[0]); nt.links.new(k.outputs[0], strength)
        elif sets[0] in GREY:
            strength.default_value = 0
            if b.inputs['Base Color'].links:
                g = nt.nodes.new('ShaderNodeRGBToBW'); nt.links.new(b.inputs['Base Color'].links[0].from_socket, g.inputs[0]); nt.links.new(g.outputs[0], b.inputs['Base Color'])
    T = PLAN['things']
    if 'lamps' in sets or sets[0] in LAMPS:
        mine = LAMPS.get(sets[0]); tone = lambda which, c: c if mine is None else tuple(float(which == m) for m in mine)
        for which, kind, p, e, s, c in room.lamps():
            if mine is None or which in mine: lamp(kind, p, e, s, tone(which, c))
        # What comes through the shades. As light that bounced around inside them first, it would be all specks.
        reach = bpy.data.collections.new('AllButShades')
        for o in bpy.data.objects:
            if o.type == 'MESH' and not o.name.endswith('_Shade'): reach.objects.link(o)
        for which, at_, power, size in (('floor', spot(*T['FloorLamp'][:2], 1.44), 10, 0.13), ('table', spot(*room.table_lamp()) - Vector((0, 0, 0.04)), 5, 0.10), ('nook', spot(nook.TX, nook.TZ, nook.BULB[1] + 0.03), 2, 0.10)):
            if mine is None or which in mine: lamp('POINT', at_, power, size, tone(which, (1.0, 0.60, 0.28))).light_linking.blocker_collection = reach
    if 'night' in sets:
        for p, tone in nook.lights()[1]: lamp('POINT', p, 0.035, 0.012, rgb(tone))  # they glow more than they light: near the wall, and any stronger, all you'd see is specks
        # The fridge's, behind a door that's shut, and the one over the stove.
        _, inside, hood = kitchen.lights(); lamp('POINT', inside, 1.3, 0.04, (1.0, 0.93, 0.78)); lamp('AREA', hood, 1.1, 0.14, (1.0, 0.74, 0.44))
        for p, power, size, tone in nook.neon(): lamp('AREA', p, power, size, tone)  # the nook's sign
        for p, power, size, tone in room.lounge.neon(room.sign_()): lamp('POINT', p, power, size, tone)  # the game's name, over the fireplace
        lamp('POINT', hall.lights()[1], 9, 0.06, (1.0, 0.86, 0.62))  # and in the bathroom somebody has left it on
        (x, front, wide), z = PLAN['fridge'][:3], 0; shut = bpy.data.meshes.new('Shut'); shut.from_pydata([kitchen.PLACE @ spot(x + s * wide / 2, front - 0.050, y) for s, y in ((1, z), (-1, z), (-1, 1.62), (1, 1.62))], [], [(0, 1, 2, 3)]); shut.materials.append(bpy.data.materials['Screen'])
        bpy.context.scene.collection.objects.link(bpy.data.objects.new('Shut_Screen', shut))
        wz, ww, w0, w1 = room.WINDOW
        lamp('AREA', spot(RIGHT + 0.7, wz, 2.0), 26, 1.1, (0.30, 0.42, 1.0), spot(2.0, wz - 0.4, 0.0))  # the moon
        lamp('POINT', spot(*LAVA), 2.2, 0.06, (0.85, 0.22, 1.0)); lamp('POINT', spot(*FIRE), 15, 0.10, (1.0, 0.45, 0.16))
        for q in (-0.70, -0.60, 0.68): lamp('POINT', spot(FIRE[0] - q, DEEP - 0.22, 1.56), 0.10, 0.012, (1.0, 0.62, 0.28))  # the candles on the mantel
    if 'extra' in sets:
        lamp('AREA', spot(*ahead_(0.04)), 20, 0.48, (1, 0, 0), spot(*ahead_(1))); lamp('POINT', spot(room.DOOR_X, DEEP + 0.75, 2.2), 60, 0.07, (0, 1, 0))
        (a, b, c), (u, _, v) = small_tv(); lamp('AREA', spot(a, c, b), 5, 0.13, (0, 0, 1), spot(a + u, c + v, b))
    if 'pano' in sets: lamp('AREA', spot(*ahead_(0.04)), 6, 0.48, (0.5, 0.7, 1), spot(*ahead_(1)))


def one(which, samples, only=None):
    """only: True for just what's behind the near wall, False for just the rest."""
    t = time.time(); bpy.ops.wm.open_mainfile(filepath=BLEND)
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    shine((which,)); sc = bake.cycles(samples); sc.cycles.use_light_tree = True
    sc.world.node_tree.nodes['Background'].inputs[0].default_value = (0.006, 0.007, 0.012, 1) if which == 'night' else (0, 0, 0, 1)
    for o in bpy.data.objects:
        if o.name.startswith('Sky'): o.hide_render = True
    for m in bpy.data.materials:  # every surface as dull paint: what counts is how much light arrives
        if m.use_nodes:
            for b in [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED']: b.inputs['Metallic'].default_value = 0; b.inputs['Specular IOR Level'].default_value = 0
    size = HALF if which in GREY else SIZE
    im = bpy.data.images.new('bake', size, size, float_buffer=True, alpha=True); im.colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials:
        if m.use_nodes: n = m.node_tree.nodes.new('ShaderNodeTexImage'); n.image = im; m.node_tree.nodes.active = n
    lit = [o for o in bpy.data.objects if o.type == 'MESH' and o.name.split('_')[-1] not in DARK and not o.name.startswith('Sky')]
    for o in lit: o.data.uv_layers.active = o.data.uv_layers['Light']
    first = True
    for behind in (False, True):  # plain walls close to a weak lamp show every speck, so those get four times the care
        if only not in (None, behind): continue
        bpy.ops.object.select_all(action='DESELECT'); these = [o for o in lit if o.name.startswith(('Near', 'Bed', 'Hall')) == behind]
        for o in these: o.select_set(True)
        bpy.context.view_layer.objects.active = these[0]; sc.cycles.samples = samples * (4 if behind and which != 'extra' else 1)
        bpy.ops.object.bake(type='DIFFUSE', pass_filter={'DIRECT', 'INDIRECT'}, margin=0, use_clear=first, uv_layer='Light'); first = False
    np.savez_compressed(os.path.join(WORK, which + '.npz'), light=bake.pixels(im).astype(np.float16)); print(which, f'baked {time.time() - t:.0f}s', flush=True)


def around(samples):
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    for im in bpy.data.images: im.alpha_mode = 'CHANNEL_PACKED'
    shine(('lamps', 'night', 'pano')); sc = bake.cycles(samples)
    for i in range(3): bpy.data.materials['Pane'].node_tree.nodes['Eye'].inputs[i].default_value = EYE[i]
    cam = bpy.data.objects.new('eye', bpy.data.cameras.new('eye')); sc.collection.objects.link(cam)
    cam.data.type, cam.data.panorama_type = 'PANO', 'EQUIRECTANGULAR'; cam.location, cam.rotation_euler = spot(EYE[0], EYE[2], EYE[1]), (math.radians(90), 0, 0)
    sc.camera = cam; sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = *PANO, 100
    sc.view_settings.view_transform = 'Raw'; sc.render.image_settings.file_format, sc.render.image_settings.color_depth = 'OPEN_EXR', '16'; sc.cycles.use_denoising = True
    for m in bpy.data.materials:
        if m.name == 'Screen': b = [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0]; b.inputs['Emission Color'].default_value = (0.5, 0.7, 1, 1); b.inputs['Emission Strength'].default_value = 0.8
    sc.render.filepath = os.path.join(WORK, 'around.exr'); bpy.ops.render.render(write_still=True)


def quiet(img, cover):
    """Heist's, but for dark specks as well, and a piece only a few texels large isn't taken for one."""
    for reach in (1, 2, 1):
        near = [np.where(np.roll(cover, (dy, dx), (0, 1)), np.roll(img, (dy, dx), (0, 1)), img) for dy in range(-reach, reach + 1) for dx in range(-reach, reach + 1) if max(abs(dx), abs(dy)) == reach]
        near = np.sort(np.stack(near), 0); k = 2 if reach == 1 else 3
        img = np.clip(img, near[k] / 1.12 - 0.002, near[-k - 1] * 1.12 + 0.002)  # dark specks show too, once the lamps are dimmed
    return img


def around_it(a, reach):
    """Every texel's neighbours up to so far away, one picture each."""
    return (np.roll(a, (dy, dx), (0, 1)) for dy in range(-reach, reach + 1) for dx in range(-reach, reach + 1) if dx or dy)


def calm(lit, cover):
    """Light changes its colour slowly: what's left of the specks is mostly in there."""
    grey = lit.mean(-1, keepdims=True); c = cover[..., None].astype(np.float32); s, w = lit * c, grey * c
    for a, b in zip(around_it(lit * c, 2), around_it(grey * c, 2)): s += a; w += b
    return np.where(cover[..., None], s / np.maximum(w, 1e-9) * grey, lit)


def pack():
    from PIL import Image
    code = lambda a: np.sqrt(np.clip(a * GAIN / TOP, 0, 1))
    def save(name, a): Image.fromarray((np.clip(a[::-1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA' if a.shape[2] == 4 else 'RGB').save(os.path.join(OUT, name + '.png'), optimize=True)
    light = {which: np.load(os.path.join(WORK, which + '.npz'))['light'] for which in ('lamps', 'night', 'extra')}
    under = np.maximum(light['lamps'][..., :3].max(-1), light['night'][..., :3].max(-1)) < 1e-5  # what something lies flat on: no light gets there, and that would seep out round its edges
    all_light = light['lamps'][..., :3].mean(-1) + light['night'][..., :3].mean(-1); beside = np.max(list(around_it(under, 1)), 0); most = np.max(list(around_it(all_light, 1)), 0)
    under |= beside & (all_light < 0.4 * most)  # half under it
    for which, d in light.items():
        raw, cover = d[..., :3].astype(np.float32) * GAIN, d[..., 3] > 0.5
        if which != 'extra': cover &= ~under
        near = bake.spread(raw, cover, 3); all_ = np.ones_like(cover)  # so that what's along an edge is among others too, and specks there show as such
        lit = np.stack([bake.denoise(quiet(near[..., i], all_), cover) for i in range(3)], -1)
        if which != 'extra': lit = calm(lit, cover)
        print(which, 'cover', cover.mean().round(2), 'mean light', raw[cover].mean(0) / GAIN, '99%', np.percentile(raw[cover], 99, 0) / GAIN); save(which.title(), bake.spread(code(lit / GAIN), cover))
    # Whose light it is. Where hardly any gets to, that says nothing, so there it's as it is round it.
    parts = [np.load(os.path.join(WORK, which + '.npz'))['light'].astype(np.float32) for which in LAMPS]; cover = parts[0][..., 3] > 0.5; raw = np.concatenate([d[..., :3] for d in parts], -1) * GAIN
    all_light = raw.sum(-1); most = np.max(list(around_it(all_light, 1)), 0); cover &= (all_light > 1e-4) & (all_light > 0.4 * most * (np.min(list(around_it(all_light, 1)), 0) < 1e-4))
    near = bake.spread(raw, cover, 3); lit = np.stack([bake.denoise(quiet(near[..., i], np.ones_like(cover)), cover) for i in range(7)], -1); share = np.sqrt(np.clip(lit / np.maximum(lit.sum(-1, keepdims=True), 1e-6), 0, 1))
    print('share', (share[cover] ** 2).mean(0).round(3))
    for name, those in (('Lamps1', (0, 1, 2, 6)), ('Lamps2', (3, 4, 5))): save(name, bake.spread(share[..., those], cover))
    im = bpy.data.images.load(os.path.join(WORK, 'around.exr')); im.colorspace_settings.name = 'Non-Color'; a = bake.pixels(im)[:, :, :3].copy()
    save('Around', code(np.roll(a, PANO[0] // 2, 1)))  # turned so that its middle looks along +z, and u runs clockwise from above
    print({n: os.path.getsize(os.path.join(OUT, n + '.png')) >> 10 for n in ('Lamps', 'Lamps1', 'Lamps2', 'Night', 'Extra', 'Around')}, 'KB')


def air():
    """What reaches things that move. The shader knows where the lamps are; how strong each of them is follows from the light on the walls, floor and furniture."""
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    P, N, U, dice = [], [], [], np.random.default_rng(4)
    for o in bpy.data.objects:  # 150 places on every square metre
        if o.type != 'MESH' or o.name.split('_')[-1] in DARK or o.name.startswith(('Sky', 'Porch')): continue
        near = o.name.startswith('Near')  # of that wall only what's in the hallway counts
        me = o.data; me.calc_loop_triangles(); uv = me.uv_layers['Light'].data
        for t in me.loop_triangles:
            for _ in range(dice.poisson(t.area * 150)):
                a, b = dice.random(2); a, b = (1 - a, 1 - b) if a + b > 1 else (a, b); k = (1 - a - b, a, b)
                c = o.matrix_world @ sum((me.vertices[v].co * w for v, w in zip(t.vertices, k)), Vector()); n = t.normal
                if near and not (hall.X0 - 0.03 < -c.x < hall.X1 + 0.03 and hall.END < -c.y < -DEEP - 0.05): continue
                P.append((-c.x, c.z, -c.y)); N.append((-n.x, n.z, -n.y)); U.append([sum(uv[l].uv[i] * w for l, w in zip(t.loops, k)) for i in (0, 1)])
    P, N, U = map(np.array, (P, N, U)); T = PLAN['things']; print(len(P), 'places')
    def seen(name):
        from PIL import Image
        a = np.asarray(Image.open(os.path.join(OUT, name + '.png')), np.float32)[::-1] / 255; h, w = a.shape[:2]
        return a[np.clip((U[:, 1] * h).astype(int), 0, h - 1), np.clip((U[:, 0] * w).astype(int), 0, w - 1)] ** 2 * TOP
    step = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
    between, beside = -(WIDE - kitchen.RIGHT) / 2, ((hall.X0 + hall.BX1) / 2, (hall.X1 + nook.LEFT) / 2)
    def term(at_, size):  # From() in Den.cginc, and Nook() for what the walls in between keep out
        d = np.array(at_) - P; far = (d * d).sum(1); open_ = np.ones(len(P))
        for axis, at_z, there, holes in ((2, -DEEP, None, ((nook.LEFT, nook.RIGHT, -1, nook.TOP), (hall.X0, hall.X1, -1, hall.TOP))), (0, between, 1, ((kitchen.HATCH0, kitchen.HATCH1, kitchen.BAR, kitchen.OPEN), (kitchen.WAY0, kitchen.WAY1, -1, kitchen.OPEN))),
                                         (0, beside[0], -1, ((hall.WAY0, hall.WAY1, -1, hall.WAYTOP),)), (0, beside[1], -1, ())):  # there: only in front of the near wall, or only behind it
            other = (P[:, axis] < at_z) != (at_[axis] < at_z); gap = P + d * ((at_z - P[:, axis]) / np.where(np.abs(d[:, axis]) < 1e-6, 1e-6, d[:, axis]))[:, None]; u, v = gap[:, 2 - axis], gap[:, 1]
            if there: other &= (u > -DEEP) == (there > 0)
            open_ *= np.where(other, np.max([step(a - 0.05, a + 0.1, u) * step(b + 0.05, b - 0.1, u) * step(c - 0.05, c + 0.1, v) * step(e + 0.05, e - 0.1, v) for a, b, c, e in holes] or [np.zeros(len(P))], 0), 1)
        return np.clip((N * d).sum(1) / np.sqrt(far) * 0.8 + 0.2, 0, 1) / (far + size) * open_
    def under(at_): d = np.array(at_) - P; return step(0.12, 0.38, d[:, 1] / np.hypot(d[:, 0], d[:, 2]))  # its shade only lets light out below
    up = N[:, 1] * 0.5 + 0.5
    from scipy.optimize import nnls
    def fit(light, basis):
        # Whatever is darker than it should be has something in front of it: that says little about the lamps.
        A = np.stack(basis, 1); w = np.ones(len(A))
        for _ in range(12):
            out = np.stack([nnls(A * w[:, None], light[:, c] * w)[0] for c in range(light.shape[1])], 1); off = (light - A @ out).mean(1); w = np.where(off < 0, 0.6, 1) / np.sqrt((np.abs(off) + 0.03) * (0.3 + (A @ out).mean(1)))
        print('  off by', np.abs(A @ out - light).mean().round(3), 'of', light.mean().round(3)); return out
    up_ = lambda p: (p[0], p[2], p[1]); lampz = [(T['FloorLamp'][0], 1.52, T['FloorLamp'][1]), up_(room.table_lamp())]
    pendant = nook.BULB; fire, lava, screen, porch = up_(FIRE), up_(LAVA), up_(ahead_(0.04)), (room.DOOR_X, 2.2, DEEP + 0.75)
    f3 = lambda v: 'float3(' + ', '.join('%.3f' % q for q in v) + ')'
    out = ['// Written by Art/Den/light.py: where the room\'s lamps are, and how strong they are on something in the middle of it.']
    add = lambda n, v: out.append(f'#define {n} {f3(v)}')
    fan = (room.FAN[0], room.FAN[2] - 0.20, room.FAN[1]); globe, hood, inside, dome, bulb = kitchen.BULB, kitchen.HOOD, kitchen.INSIDE, hall.DOME, hall.BULB
    a = fit(seen('Lamps'), [1 - up, up, term(lampz[0], 0.12), term(lampz[1], 0.12), term(pendant, 0.12) * under(pendant), term(globe, 0.12), term(dome, 0.12), term(bulb, 0.12), term(fan, 0.12)])
    for n, v in zip(('LAMPS_LOW', 'LAMPS_HIGH', 'FLOOR_LAMP', 'TABLE_LAMP', 'NOOK_LAMP', 'KITCHEN_LAMP', 'HALL_LAMP', 'BED_LAMP', 'FAN_LAMP'), a): add(n, v)
    shut = (np.abs(P[:, 2] - inside[2]) < 0.29) & (P[:, 0] < kitchen.room((0, 0, PLAN['fridge'][1]))[0]) & (P[:, 1] < 1.6); keep = ~(shut | (P[:, 2] < -DEEP) & (P[:, 0] < beside[1]))  # what's in the fridge has a light of its own, and what's in the hallway gets some from the bathroom
    a = fit(seen('Night')[keep], [t[keep] for t in (1 - up, up, term(fire, 0.1), term(lava, 0.1), term(hood, 0.1) * under(hood))])
    for n, v in zip(('NIGHT_LOW', 'NIGHT_HIGH', 'FIRE', 'LAVA', 'HOOD'), a): add(n, v)
    e = seen('Extra'); d = P - np.array(screen); looks = np.array(up_(ahead_(1))) - np.array(up_(ahead_(0))); cos = np.clip(d @ looks / np.linalg.norm(d, axis=1) + 0.1, 0, 1)
    a = fit(e[:, :1], [term(screen, 0.15) * cos, np.ones(len(P))])[:, 0]; out += [f'#define SCREEN {a[0]:.3f}', f'#define SCREEN_AIR {a[1]:.3f}']
    small, ahead = small_tv(); d = P - np.array(small); cos = np.clip(d @ np.array(ahead) / np.linalg.norm(d, axis=1) + 0.1, 0, 1)
    out.append(f'#define SMALL {fit(e[:, 2:], [term(small, 0.05) * cos])[0, 0]:.3f}')
    way = np.array(porch) - P; gap = P + way * ((DEEP - P[:, 2]) / way[:, 2])[:, None]; through = (np.abs(gap[:, 0] - room.DOOR_X) < 0.45) & (gap[:, 1] < 2.0)
    a = fit(e[through][:, 1:2], [term(porch, 0.1)[through]])[:, 0]; out.append(f'#define PORCH_LAMP {a[0]:.3f}')
    for n, v in (('FLOOR_LAMP_AT', lampz[0]), ('TABLE_LAMP_AT', lampz[1]), ('NOOK_LAMP_AT', pendant), ('KITCHEN_LAMP_AT', globe), ('HALL_LAMP_AT', dome), ('BED_LAMP_AT', bulb), ('FAN_LAMP_AT', fan), ('BATH_LAMP_AT', hall.GLOBE), ('HOOD_AT', hood), ('FRIDGE_AT', inside), ('MICRO_AT', kitchen.room((PLAN['micro'][6], PLAN['micro'][7] + 0.12, PLAN['micro'][8]))), ('FIRE_AT', fire), ('SCREEN_WAY', looks), ('LAVA_AT', lava), ('SCREEN_AT', screen), ('SMALL_AT', small), ('SMALL_WAY', ahead), ('PORCH_AT', porch), ('DOOR', (room.DOOR_X, 0, DEEP))): add(n, v)
    out.append('#define TALL %.3f // how high the living room and the kitchen are' % TALL); out.append('#define PORCH half3(1.0, 0.72, 0.42)'); out.append('#define NOOK float4(%.3f, %.3f, %.3f, %.3f) // the way into the nook: from where to where, how high, and at which z' % (nook.LEFT, nook.RIGHT, nook.TOP, -DEEP))
    out.append('#define BETWEEN %.3f // the wall to the kitchen: what has a smaller x is in there' % between)
    out.append('#define HATCH float4(%.3f, %.3f, %.3f, %.3f) // its two openings, over the bar and the doorway: from which z to which, and from how low to how high' % (kitchen.HATCH0, kitchen.HATCH1, kitchen.BAR, kitchen.OPEN)); out.append('#define WAY float4(%.3f, %.3f, -1.000, %.3f)' % (kitchen.WAY0, kitchen.WAY1, kitchen.OPEN))
    out.append('#define HALL float4(%.3f, %.3f, -1.000, %.3f) // the way into the hallway, next to the nook\'s' % (hall.X0, hall.X1, hall.TOP))
    out.append('#define BESIDE float2(%.3f, %.3f) // the walls on both sides of it, to the bedroom and to the nook and the bathroom: at which x' % beside)
    out.append('#define BED_WAY float4(%.3f, %.3f, -1.000, %.3f) // the bedroom\'s doorway: from which z to which, and how high' % (hall.WAY0, hall.WAY1, hall.WAYTOP))
    out.append('#define BATH_WALL %.3f // what has a smaller z, and is on the nook\'s side of the hallway, is in the bathroom' % ((hall.TZ1 - DEEP - nook.BACK) / 2))
    x, front, wide, low, tall = PLAN['fridge'][:5]; gx, _, gz = kitchen.room((x, 0, front - 0.05)); out.append('#define FRIDGE_HOLE float4(%.3f, %.3f, %.3f, %.3f) // what the open fridge shines out of: its middle along z, half as wide, how high, and at which x' % (gz, wide / 2 - 0.04, tall, gx))
    mx, mfront, _, high, leaf, top = PLAN['micro'][:6]; gx, _, gz = kitchen.room((PLAN['micro'][6], 0, mfront - 0.03)); out.append('#define MICRO_HOLE float4(%.3f, %.3f, %.3f, %.3f)' % (gz, leaf / 2 - 0.02, top + high - 0.02, gx))
    open(os.path.join(OUT, 'DenAir.cginc'), 'w').write('\n'.join(out) + '\n'); print('\n'.join(out)); import decor; decor.light()


if __name__ == '__main__':
    what = sys.argv[1]; n = int(sys.argv[2]) if len(sys.argv) > 2 else 64
    build() if what == 'build' else sky() if what == 'sky' else pack() if what == 'pack' else air() if what == 'air' else around(n) if what == 'around' else one(what, n)
