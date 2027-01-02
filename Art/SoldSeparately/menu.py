"""The picture on the menu, in three layers seen from one eye: the yard (Menu0), whoever has the blaster (Menu1) and whoever bends out of
the way (Menu2). Core/GameArt.cs lays them over each other, lets them drift and shoots darts through between them.

    dotnet run --project ../../Tools/FoamPoses     how they stand, first
    python3 menu.py          Menu0-2.png
    python3 menu.py quick    small ones, in the work folder
    python3 menu.py look     the yard as both players see it, in the work folder
"""
import random, time
from base import *
import models
from kit import Quaternion
sys.path.append(os.path.join(HERE, '..', 'GoldenParachute'))
from kids import kid, poses, fetch, show, placed

MENU = 1024  # a square, 330 x 330 on the canvas of Core/GameArt.cs, with (0, 0) in its middle; 300 x 240 of it is always seen
SUN = (.76, .60, -.25)  # the way to the sun, in the game's axes: FoamLook.cs has the same
RED_, BLUE_ = '#e8433a', '#2f7bff'


def link(o): bpy.context.scene.collection.objects.link(o); return o


def world():
    """Blue, paler towards the horizon, with a few fat clouds."""
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True; nt = w.node_tree; n, l = nt.nodes, nt.links; bg = next(x for x in n if x.type == 'BACKGROUND')
    co = n.new('ShaderNodeTexCoord'); se = n.new('ShaderNodeSeparateXYZ'); ra = n.new('ShaderNodeValToRGB'); no = n.new('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = 3.0; no.inputs['Detail'].default_value = 7
    mp = n.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1, 1, 3.4); cr = n.new('ShaderNodeValToRGB'); cr.color_ramp.elements[0].position, cr.color_ramp.elements[1].position = .52, .66
    mi = n.new('ShaderNodeMix'); mi.data_type = 'RGBA'; mi.inputs[7].default_value = (1.5, 1.45, 1.38, 1); r = ra.color_ramp.elements
    r[0].color, r[0].position, r[1].color, r[1].position = (.62, .82, 1.0, 1), .0, (.09, .34, .86, 1), .50
    for a, b in ((co.outputs['Generated'], se.inputs[0]), (se.outputs[2], ra.inputs[0]), (co.outputs['Generated'], mp.inputs[0]), (mp.outputs[0], no.inputs['Vector']), (no.outputs[0], cr.inputs[0]), (cr.outputs[0], mi.inputs['Factor']), (ra.outputs[0], mi.inputs[6]), (mi.outputs[2], bg.inputs[0])): l.new(a, b)
    bg.inputs[1].default_value = .85


def sun(power=4.6):
    l = bpy.data.lights.new('sun', 'SUN'); l.energy, l.color, l.angle = power, (1, .84, .62), math.radians(1.2); o = link(bpy.data.objects.new('sun', l)); o.rotation_euler = spot(*SUN).to_track_quat('Z', 'Y').to_euler()


def grass(n, near, far=9.0):
    """Blade by blade, most of them where the eye is, in stripes as the mower left them."""
    m = bpy.data.materials.new('grass'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = lambda k: nt.nodes.new('ShaderNode' + k)
    c, a, t, x, o = N('VertexColor'), N('BsdfDiffuse'), N('BsdfTranslucent'), N('MixShader'), N('OutputMaterial'); c.layer_name = 'Now'; x.inputs[0].default_value = .42
    for p, q in ((c.outputs[0], a.inputs[0]), (c.outputs[0], t.inputs[0]), (a.outputs[0], x.inputs[1]), (t.outputs[0], x.inputs[2]), (x.outputs[0], o.inputs[0])): nt.links.new(p, q)
    d = np.random.default_rng(3); x, z = d.uniform(-FENCE_X, FENCE_X, n * 4), d.uniform(-FENCE_Z + .9, FENCE_Z, n * 4); r = np.hypot(x - near[0], z - near[1]); keep = d.uniform(size=n * 4) < np.clip(1.6 / (r + .3), 0, 1) ** 1.4
    keep &= np.hypot(x + 3.05, z - .55) > .84; keep &= ~((np.abs(x) < 1.30) & (np.abs(np.abs(z) - MARK) < 1.05)); x, z = x[keep][:n], z[keep][:n]; n = len(x)
    h, w, yaw, lean, la = d.uniform(.045, .085, n), d.uniform(.004, .007, n), d.uniform(0, math.tau, n), d.uniform(0, .035, n), d.uniform(0, math.tau, n); X, Y, dx, dy = -x, -z, np.cos(yaw), np.sin(yaw); L = np.full(n, LAWN)
    v = np.stack([np.stack([X - dx * w, Y - dy * w, L], 1), np.stack([X + dx * w, Y + dy * w, L], 1), np.stack([X + np.cos(la) * lean, Y + np.sin(la) * lean, L + h], 1)], 1).reshape(-1, 3)
    band = (np.floor((x + 9) / .62) % 2)[:, None]; base = (np.array((.10, .27, .025)) * (1 - band) + np.array((.17, .36, .045)) * band) * d.uniform(.7, 1.3, (n, 1)); cols = np.repeat(np.concatenate([base, np.ones((n, 1))], 1), 3, 0); cols[2::3, :3] *= 1.35
    def mesh(name, v, f, cols): me = bpy.data.meshes.new(name); me.from_pydata(v, [], f); me.materials.append(m); a = me.color_attributes.new('Now', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.asarray(cols, np.float32).ravel()); link(bpy.data.objects.new(name, me))
    mesh('grass', v.tolist(), np.arange(n * 3).reshape(-1, 3).tolist(), cols); mesh('soil', [(-40, -40, LAWN), (40, -40, LAWN), (40, 40, LAWN), (-40, 40, LAWN)], [(0, 1, 2, 3)], [(.09, .20, .025, 1)] * 4)


def leafy():
    m = bpy.data.materials.new('leafy'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = lambda k: nt.nodes.new('ShaderNode' + k); c, a, t, x, o = N('VertexColor'), N('BsdfDiffuse'), N('BsdfTranslucent'), N('MixShader'), N('OutputMaterial'); c.layer_name = 'Now'; x.inputs[0].default_value = .4
    for p, q in ((c.outputs[0], a.inputs[0]), (c.outputs[0], t.inputs[0]), (a.outputs[0], x.inputs[1]), (t.outputs[0], x.inputs[2]), (x.outputs[0], o.inputs[0])): nt.links.new(p, q)
    return m


def bring(name, where, team=None, drum=0):
    """A model out of the game's own files. drum: how many darts are gone from it."""
    made = []
    for whole, me, own in fetch(os.path.join(OUT, name + '.fbx'), name):
        part, stuff = whole.rsplit('_', 1)
        if part.startswith('Dart') and int(part[4:]) < drum: continue
        o = show(name, me, where @ own, [(-1, 2, team if part == 'Team' else '#ffffff')], {'Cloth': .1, 'Wood': .2, 'Flat': .25, 'Rubber': .3}.get(stuff, .8 if stuff in ('Gloss', 'Water', 'Pane') else .6))
        if stuff == 'Leaf': o.data.materials[0] = LEAF
        made.append(o)
    return made


def player(who, pose, x, z, yaw, gun=False, drum=0):
    """yaw: which way they face in the game, 0 being along +z."""
    root = Matrix.Translation(spot(x, 0, z)) @ turn(z=-yaw); made, _ = kid(who, pose, root); made = list(made)
    if gun: made += bring('Blaster', root @ placed(pose['gun']) @ scale(pose['size']), drum=drum)
    return made


def eye(p, to, fov, size):
    c = link(bpy.data.objects.new('eye', bpy.data.cameras.new('eye'))); c.location = spot(*p); c.rotation_euler = (spot(*to) - c.location).to_track_quat('-Z', 'Y').to_euler(); c.data.angle = math.radians(fov)
    sc = bpy.context.scene; sc.camera = c; sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = *size, 100


def shoot(path, samples, clear):
    sc = bpy.context.scene; sc.render.engine, sc.cycles.samples, sc.cycles.use_denoising, sc.cycles.max_bounces = 'CYCLES', samples, True, 5
    sc.view_settings.view_transform, sc.view_settings.look, sc.view_settings.exposure = 'Standard', 'None', -.12
    sc.render.threads_mode, sc.render.threads = 'FIXED', int(os.environ.get('CORES', os.cpu_count())); sc.render.film_transparent = clear
    sc.render.filepath, sc.render.image_settings.file_format, sc.render.image_settings.color_mode = path, 'PNG', 'RGBA' if clear else 'RGB'; bpy.ops.render.render(write_still=True)


def scene(blades, near):
    global LEAF
    kit.clear(); LEAF = leafy(); world(); sun(); grass(blades, near); return bring('Yard', Matrix())


def look(which=('shooter', 'dodger')):
    """What both of them see: the same places as FoamCamera.cs."""
    P = poses('SoldSeparately'); scene(150000, (0, 0))
    for z, c in ((-MARK, RED_), (MARK, BLUE_)): bring('Mat', Matrix.Translation(spot(0, 0, z)), c)
    player(0, P['shoot'], 0, -MARK, 0, True); player(1, P['bend'], 0, MARK, 180)
    for name, e, to, fov in (('shooter', (.42, 1.30, -MARK - 1.25), (.1, .84, MARK), 58), ('dodger', (-.75, 1.62, MARK + 2.35), (0, .80, -MARK), 58)):
        if name in which: eye(e, to, fov, (960, 540)); shoot(os.path.join(WORK, f'look-{name}.png'), 14, False)


def everything(size, samples):
    P = poses('SoldSeparately'); at_ = lambda i: os.path.join(OUT if size == MENU else WORK, f'Menu{i}.png'); back = scene(420000 if size == MENU else 160000, (.6, -.6))
    one = player(0, P['shoot'], -.30, 1.02, 178, True, drum=5); two = player(1, P['bend'], .06, -.62, 4)
    eye((3.10, .78, -.42), (-.6, .72, -.06), 44, (size, size)); every = one + two
    for i, k in enumerate((None, one, two)):
        for o in bpy.context.scene.objects:
            if o.type == 'MESH': o.visible_camera = (o not in every) if k is None else o in k
        for o in every: o.hide_render = k is not None and o not in k  # nobody's shadow is on somebody who drifts away from it
        shoot(at_(i), samples, k is not None)


if __name__ == '__main__':
    if 'look' in sys.argv: look([a for a in sys.argv[1:] if a in ('shooter', 'dodger')] or ('shooter', 'dodger'))
    else: everything(*((400, 12) if 'quick' in sys.argv else (MENU, 72)))
