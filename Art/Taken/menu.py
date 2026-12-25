"""The menu's picture: the farmer goes up into the ship, over the barn, and so does a cow. Three pictures from the same eye (the farm,
the ship with its beam, the farmer), so that GameArt.cs can move them by themselves.
python menu.py draft for a quick look (work/), python menu.py for the real thing."""
import yard
from yard import *
import farm, people, plants, ship

yard.TEAM_GLOW = BEAM = (0.10, 0.48, 1.0)  # the alien is blue here, the farmer red
SHIRT = (1.15, 0.12, 0.08)
MOON = (0.62, 0.60, 0.50)  # where from, in the game's axes
UNDER, HIGH = Vector((-9.4, 0, -4.4)), 4.3  # the spot under the ship, and how high it hovers
EYE, TO, WIDE = (-7.7, 0.75, -12.2), (-9.0, 4.75, -4.4), 80


def place(model, x, y, z, yaw=0.0, tilt=0.0, roll=0.0, size=1.0):
    """The game's axes: where, and turned the way Unity would."""
    root, made = model.objects(show=True)
    root.matrix_world = Matrix.Translation(G(x, y, z)) @ Matrix.Rotation(math.radians(-yaw), 4, 'Z') @ Matrix.Rotation(math.radians(tilt), 4, 'X') @ Matrix.Rotation(math.radians(roll), 4, 'Y') @ Matrix.Scale(size, 4)
    return made


def before(cam, u, v, far):
    """The spot (the game's axes) that the picture has at u, v, as GameArt.cs counts (165 to each side, down), so many metres off."""
    k = math.tan(math.radians(WIDE / 2)) / 165
    q = cam.matrix_world @ Vector((u * k * far, -v * k * far, -far))
    return -q.x, q.z, -q.y


def node(t, kind, **k):
    n = t.nodes.new(kind)
    for a, b in k.items():
        if hasattr(n, a): setattr(n, a, b)
        else: n.inputs[a].default_value = b
    return n


def night(sc):
    """Dark blue, lighter towards the trees, with stars."""
    w = sc.world = bpy.data.worlds.new('night'); w.use_nodes = True
    t = w.node_tree; l = t.links; t.nodes.clear()
    way, sep, ramp = node(t, 'ShaderNodeTexCoord'), node(t, 'ShaderNodeSeparateXYZ'), node(t, 'ShaderNodeValToRGB')
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0.0, (0.050, 0.100, 0.130, 1); e[1].position, e[1].color = 0.85, (0.006, 0.010, 0.030, 1); x = e.new(0.35); x.color = (0.018, 0.034, 0.080, 1)
    cloud, soft = node(t, 'ShaderNodeTexNoise', Scale=2.2, Detail=7, Roughness=0.6, Distortion=0.6), node(t, 'ShaderNodeMapRange'); soft.inputs['From Min'].default_value, soft.inputs['From Max'].default_value, soft.inputs['To Max'].default_value = 0.48, 0.80, 0.10
    stars = node(t, 'ShaderNodeTexVoronoi', Scale=95.0); dot = node(t, 'ShaderNodeMapRange'); dot.inputs['From Min'].default_value, dot.inputs['From Max'].default_value, dot.inputs['To Min'].default_value, dot.inputs['To Max'].default_value = 0.03, 0.10, 1.0, 0.0
    some = node(t, 'ShaderNodeMath', operation='GREATER_THAN'); some.inputs[1].default_value = 0.62; one = node(t, 'ShaderNodeSeparateColor'); bright = node(t, 'ShaderNodeMath', operation='MULTIPLY')
    add, more, haze = node(t, 'ShaderNodeVectorMath', operation='ADD'), node(t, 'ShaderNodeVectorMath', operation='SCALE'), node(t, 'ShaderNodeVectorMath', operation='SCALE')
    more.inputs[0].default_value, haze.inputs[0].default_value = (2.0, 2.3, 2.8), (0.45, 0.62, 1.0); total = node(t, 'ShaderNodeVectorMath', operation='ADD')
    b, o = node(t, 'ShaderNodeBackground', Strength=1.0), node(t, 'ShaderNodeOutputWorld')
    l.new(way.outputs['Generated'], sep.inputs[0]); l.new(sep.outputs['Z'], ramp.inputs[0])
    l.new(way.outputs['Generated'], stars.inputs['Vector']); l.new(stars.outputs['Distance'], dot.inputs[0]); l.new(stars.outputs['Color'], one.inputs[0]); l.new(one.outputs[0], some.inputs[0]); l.new(dot.outputs[0], bright.inputs[0]); l.new(some.outputs[0], bright.inputs[1])
    l.new(way.outputs['Generated'], cloud.inputs['Vector']); l.new(cloud.outputs[0], soft.inputs[0]); l.new(soft.outputs[0], haze.inputs['Scale']); l.new(bright.outputs[0], more.inputs['Scale'])
    l.new(ramp.outputs[0], add.inputs[0]); l.new(more.outputs[0], add.inputs[1]); l.new(add.outputs[0], total.inputs[0]); l.new(haze.outputs[0], total.inputs[1]); l.new(total.outputs[0], b.inputs[0]); l.new(b.outputs[0], o.inputs[0])


def light(kind, where, power, color, to=None, size=0.03, spread=None):
    l = bpy.data.lights.new('light', kind); l.energy, l.color = power, color
    if kind == 'SUN': l.angle = size
    else: l.shadow_soft_size = size
    if spread: l.spot_size, l.spot_blend = math.radians(spread), 0.35
    o = bpy.data.objects.new('light', l); o.location = G(*where)
    if to is not None: o.rotation_euler = (G(*to) - G(*where)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)


def shine(top, wide0, wide1):
    """The beam itself: a cone of light, strongest down its middle."""
    me = bpy.data.meshes.new('beam'); n = 64
    v = [G(UNDER.x + r * math.cos(2 * math.pi * i / n), y, UNDER.z + r * math.sin(2 * math.pi * i / n)) for y, r in ((top, wide0), (0.03, wide1)) for i in range(n)]
    me.from_pydata(v, [], [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)]); me.polygons.foreach_set('use_smooth', [True] * n)
    o = bpy.data.objects.new('beam', me); bpy.context.scene.collection.objects.link(o)
    m = bpy.data.materials.new('beam'); m.use_nodes = True; t = m.node_tree; l = t.links; t.nodes.clear()
    face, power = node(t, 'ShaderNodeLayerWeight', Blend=0.5), node(t, 'ShaderNodeMath', operation='POWER'); power.inputs[1].default_value = 1.6
    less = node(t, 'ShaderNodeMath', operation='SUBTRACT'); less.inputs[0].default_value = 1.0
    at_, sep = node(t, 'ShaderNodeTexCoord'), node(t, 'ShaderNodeSeparateXYZ'); wave = node(t, 'ShaderNodeMath', operation='SINE'); times = node(t, 'ShaderNodeMath', operation='MULTIPLY'); times.inputs[1].default_value = 5.2
    ring = node(t, 'ShaderNodeMapRange'); ring.inputs['From Min'].default_value, ring.inputs['To Min'].default_value, ring.inputs['To Max'].default_value = -1, 0.30, 0.46
    much = node(t, 'ShaderNodeMath', operation='MULTIPLY'); glow = node(t, 'ShaderNodeEmission', Strength=1.3); glow.inputs[0].default_value = (0.012, 0.20, 1.0, 1)
    mix_, out, clear = node(t, 'ShaderNodeMixShader'), node(t, 'ShaderNodeOutputMaterial'), node(t, 'ShaderNodeBsdfTransparent')
    l.new(face.outputs['Facing'], less.inputs[1]); l.new(less.outputs[0], power.inputs[0]); l.new(at_.outputs['Object'], sep.inputs[0]); l.new(sep.outputs['Z'], times.inputs[0]); l.new(times.outputs[0], wave.inputs[0]); l.new(wave.outputs[0], ring.inputs[0])
    l.new(power.outputs[0], much.inputs[0]); l.new(ring.outputs[0], much.inputs[1]); l.new(much.outputs[0], mix_.inputs[0]); l.new(clear.outputs[0], mix_.inputs[1]); l.new(glow.outputs[0], mix_.inputs[2]); l.new(mix_.outputs[0], out.inputs[0])
    me.materials.append(m); o.visible_shadow = o.visible_diffuse = o.visible_glossy = False
    return [o]


def caught():
    """The farmer, on the way up: back first, everything flying."""
    return people.pose(people.light(people.farmer()), people.light(people.farmer_hands()), people.FARMER,
                       [((-0.85, 0.62, 0.35), (-0.45, 0.95, 0.35), 'Open'), ((0.95, 0.15, 0.45), (0.75, 0.75, 0.35), 'Open')],
                       [((-0.35, -0.65, 0.70), (-0.10, -0.95, -0.55)), ((0.35, -0.95, 0.10), (0.15, -0.75, -0.75))])


def draw(size=900, samples=80, out=OUT, only=None):
    kit.clear()
    sc = bpy.context.scene
    night(sc)
    farm.HOUSES[:] = [farm.BARN]
    back = [o for m in (farm.ground(), farm.barn(), farm.roofs(), farm.far()) for o in m.objects(show=True)[1]]
    for o in [o for o in back if o.name.startswith(('Roof2', 'Roof3'))]:  # it has been at the roof
        back.remove(o); bpy.data.objects.remove(o)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.location, cam.data.angle, cam.data.clip_end = G(*EYE), math.radians(WIDE), 400
    cam.rotation_euler = (G(*TO) - G(*EYE)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.view_layer.update()
    corn = [plants.corn(i) for i in range(3)]
    for i in range(170):  # some corn on the left, up close
        x, z = -16.5 + 4.6 * chance(i, 1) - 0.25 * i / 10, -6.6 + 5.0 * chance(i, 2)
        back += place(corn[i % 3], x, 0, z, 360 * chance(i, 3), 0, 0, 0.9 + 0.3 * chance(i, 4))
    p = ship.ship()
    folded = Piece('Up'); folded.merge(ship.shown(p, folded=True), Matrix.Identity(4))
    over = place(folded, UNDER.x, HIGH - 0.75, UNDER.z, 20, 7, -7, 1.3) + shine(HIGH + ship.BELLY, 0.85, 1.75)
    cow = Piece('Up there'); cow.merge(people.cow(), Matrix.Translation((0, 0, -0.9)), part='All')
    over += place(cow, *before(cam, 66, 8, 6.4), 118, 12, 28, 0.95)
    who = Piece('Caught'); who.merge(caught(), Matrix.Translation((0, 0, -1.1)), part='All')
    spot = before(cam, -18, 40, 4.3)
    me = place(who, *spot, 160, 16, -14, 1.35)
    for o in me:
        for s in o.material_slots:
            if s.material.name == 'Check':
                s.material = s.material.copy(); [n for n in s.material.node_tree.nodes if n.type == 'VECT_MATH' and n.operation == 'MULTIPLY'][0].inputs[1].default_value = SHIRT

    light('SUN', (0, 0, 0), 1.5, (0.62, 0.76, 1.0), [-v for v in MOON], 0.02)
    light('SPOT', (UNDER.x, HIGH + ship.BELLY - 0.1, UNDER.z), 2600, (0.36, 0.70, 1.0), (UNDER.x, 0, UNDER.z), 0.5, 42)
    light('POINT', (-13, 2.4, 9.5), 420, (1.0, 0.55, 0.20), size=0.15)
    light('SPOT', (-4.6, 1.6, -11.6), 170, (1.0, 0.80, 0.62), spot, 0.6, 40)  # their front, or they'd be black against the beam
    light('SPOT', (-4.0, 1.0, -11.0), 120, (0.75, 0.88, 1.0), before(cam, 66, 8, 6.4), 0.5, 26)
    light('POINT', (UNDER.x - 2.5, 1.5, UNDER.z - 2.5), 420, (0.30, 0.62, 1.0), size=1.0)  # what the ground throws back at the ship
    bpy.context.view_layer.update()
    sc.render.resolution_x = sc.render.resolution_y = size
    from bpy_extras.object_utils import world_to_camera_view
    for name, at_ in (('hatch', (UNDER.x, HIGH + ship.BELLY, UNDER.z)), ('ground', (UNDER.x, 0, UNDER.z)), ('barn door', (-13, 1.5, 4))):
        q = world_to_camera_view(sc, cam, G(*at_)); print(f'{name} at {(q.x - 0.5) * 330:.0f}, {(0.5 - q.y) * 330:.0f}', flush=True)
    sc.view_settings.look = 'AgX - Medium High Contrast'
    layers = [back, over, me]
    for i in range(3) if only is None else [only]:
        for j, k in enumerate(layers):
            for o in k: o.visible_camera = j == i
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples, (0, 0, 0), 1.0)


if __name__ == '__main__':
    one = [int(a) for a in sys.argv[1:] if a.isdigit()]
    draw(**(dict(size=420, samples=12, out=WORK) if 'draft' in sys.argv else {}), only=one[0] if one else None)
