"""The menu's picture: a package goes the other way while the officer leans in for a look. Three pictures from the same eye (the road with
the cruiser, the car with its driver, the officer), so that GameArt.cs can move them by themselves.
python menu.py draft for a quick look (work/), python menu.py for the real thing; a number draws only that picture."""
from layby import *
import people, props, road, wagon

RED, BLUE = (0.80, 0.035, 0.03), (0.05, 0.22, 0.85)  # the driver's shirt, the band on the officer's hat
EYE, TO, WIDE = (-0.40, 1.56, 3.55), (-0.76, 1.36, 0.0), 32.5
UP = Vector((0, 1, 0))
MAN = people.MAN


def node(t, kind, **k):
    n = t.nodes.new(kind)
    for a, b in k.items():
        if hasattr(n, a): setattr(n, a, b)
        else: n.inputs[a].default_value = b
    return n


def night(sc):
    """Dark blue, with stars, and the glow of a town far off."""
    w = sc.world = bpy.data.worlds.new('night'); w.use_nodes = True
    t = w.node_tree; l = t.links; t.nodes.clear()
    way, sep, ramp = node(t, 'ShaderNodeTexCoord'), node(t, 'ShaderNodeSeparateXYZ'), node(t, 'ShaderNodeValToRGB')
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0.0, (0.060, 0.058, 0.090, 1); e[1].position, e[1].color = 0.8, (0.007, 0.012, 0.036, 1); x = e.new(0.25); x.color = (0.022, 0.036, 0.085, 1)
    stars = node(t, 'ShaderNodeTexVoronoi', Scale=85.0); dot = node(t, 'ShaderNodeMapRange')
    for a, b in (('From Min', 0.03), ('From Max', 0.11), ('To Min', 1.0), ('To Max', 0.0)): dot.inputs[a].default_value = b
    some, one, bright = node(t, 'ShaderNodeMath', operation='GREATER_THAN'), node(t, 'ShaderNodeSeparateColor'), node(t, 'ShaderNodeMath', operation='MULTIPLY'); some.inputs[1].default_value = 0.55
    add, more = node(t, 'ShaderNodeVectorMath', operation='ADD'), node(t, 'ShaderNodeVectorMath', operation='SCALE'); more.inputs[0].default_value = (2.4, 2.6, 3.0)
    b, o = node(t, 'ShaderNodeBackground', Strength=1.0), node(t, 'ShaderNodeOutputWorld')
    l.new(way.outputs['Generated'], sep.inputs[0]); l.new(sep.outputs['Z'], ramp.inputs[0])
    l.new(way.outputs['Generated'], stars.inputs['Vector']); l.new(stars.outputs['Distance'], dot.inputs[0]); l.new(stars.outputs['Color'], one.inputs[0]); l.new(one.outputs[0], some.inputs[0]); l.new(dot.outputs[0], bright.inputs[0]); l.new(some.outputs[0], bright.inputs[1]); l.new(bright.outputs[0], more.inputs['Scale'])
    l.new(ramp.outputs[0], add.inputs[0]); l.new(more.outputs[0], add.inputs[1]); l.new(add.outputs[0], b.inputs[0]); l.new(b.outputs[0], o.inputs[0])


def dyed():
    """What CauseSolid.shader works out by itself: the flowers on the shirt, and the players' colours."""
    m = material('Shirt'); t = m.node_tree; l = t.links; b = next(n for n in t.nodes if n.type == 'BSDF_PRINCIPLED')
    uv, spots, ramp = node(t, 'ShaderNodeTexCoord'), node(t, 'ShaderNodeTexVoronoi', Scale=9.5, Randomness=0.55), node(t, 'ShaderNodeValToRGB')
    e = ramp.color_ramp.elements; ramp.color_ramp.interpolation = 'CONSTANT'
    e[0].color = (0.85, 0.42, 0.05, 1); e[1].position, e[1].color = 0.10, (0.92, 0.86, 0.80, 1); x = e.new(0.36); x.color = (*RED, 1)
    l.new(uv.outputs['UV'], spots.inputs['Vector']); l.new(spots.outputs['Distance'], ramp.inputs[0]); l.new(ramp.outputs[0], b.inputs['Base Color'])


def wears(things, color):
    """What takes the player's colour in the game takes this one."""
    for o in things:
        for s in o.material_slots:
            if s.material.name.split('.')[0] not in ('Team', 'Mine'): continue
            s.material = s.material.copy(); b = next(n for n in s.material.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
            for l in list(b.inputs['Base Color'].links): s.material.node_tree.links.remove(l)
            b.inputs['Base Color'].default_value = (*color, 1); b.inputs['Emission Strength'].default_value = 0.0


def lamp(kind, where, power, color, to=None, size=0.03, spread=None):
    l = bpy.data.lights.new('light', kind); l.energy, l.color = power, color
    if kind == 'SUN': l.angle = size
    else: l.shadow_soft_size = size
    if spread: l.spot_size, l.spot_blend = math.radians(spread), 0.4
    o = bpy.data.objects.new('light', l); o.location = G(*where)
    if to is not None: o.rotation_euler = (G(*to) - G(*where)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)


def bend(a, c, first, second, way):
    """Where the elbow or the knee goes."""
    to = c - a; far = min(max(to.length, 0.12), (first + second) * 0.995); to = to.normalized(); side = (way - to * way.dot(to)).normalized()
    along = (first ** 2 - second ** 2 + far ** 2) / (2 * far)
    return a + to * along + side * math.sqrt(max(0, first ** 2 - along ** 2)), a + to * far, side


def posed(p, h, hips, spine, chest, face, arms, legs, extra=()):
    """Somebody, put together. spine: from hip to neck; chest, face: the way those look; arms: hand, elbow's side, fingers, back of the hand, grasp; legs: foot, knee's side."""
    whole = Piece('Somebody'); whole.part = 'All'
    put = lambda *a: people.limb(whole, *a)
    hips, spine, chest, face = Vector(hips), Vector(spine).normalized(), Vector(chest).normalized(), Vector(face).normalized()
    chest = (chest - spine * chest.dot(spine)).normalized(); right = spine.cross(chest)
    put(p, 'Torso', hips, chest, spine)
    neck = hips + spine * MAN['neck']; top = (UP + spine * 0.25).normalized()
    for q, part in ((p, 'Head'), *extra): put(q, part, neck, face, top)
    for s, (hand, side, fingers, back, grasp) in zip((-1, 1), arms):
        a = hips + spine * MAN['shoulder'] + right * (MAN['wide'] * s)
        elbow, wrist, out = bend(a, Vector(hand), MAN['upper'], MAN['fore'], Vector(side))
        put(p, 'UpperArm', a, elbow - a, out, s < 0); put(p, 'Forearm', elbow, wrist - elbow, out, s < 0)
        put(h, 'Hand' + grasp, wrist, (wrist - elbow).normalized() + Vector(fingers), back, s < 0)
    for s, (foot, side) in zip((-1, 1), legs):
        a = hips + right * (MAN['hips'] * s); knee, end, out = bend(a, Vector(foot), MAN['thigh'], MAN['shin'], Vector(side))
        put(p, 'Thigh', a, knee - a, out, s < 0); put(p, 'Shin', knee, end - knee, out, s < 0); put(p, 'Foot', end, chest * Vector((1, 0, 1)), (0, 1, 0), s < 0)
    return whole


def shown(p, m=None, part='All'):
    """On the picture, as one thing."""
    whole = Piece('Shown'); whole.merge(p, m or Matrix.Identity(4), part=part)
    return whole.objects(show=True)[1]


def draw(size=900, samples=90, out=OUT, only=None):
    kit.clear()
    sc = bpy.context.scene
    for k in KINDS: material(k)  # before a file brings along one of the same name
    night(sc); dyed()

    # Behind it all: the road back, its trees, and whose lights those are.
    back = shown(road.ground())
    trees, tuft = [road.tree(k) for k in range(2)], road.tuft(0)
    for k in range(34):
        side = 1 if k % 2 else -1
        x, z = (12 + 16 * chance(k, 1)) if side > 0 else -(15 + 16 * chance(k, 1)), -4 - 46 * chance(k, 2)
        back += shown(trees[k % 2], M(x, road.high(x, z), z, 0, 360 * chance(k, 3), 0, 0.8 + 0.5 * chance(k, 4)))
    for k in range(110):
        x, z = 3.7 + 5 * chance(k, 5), 1 - 20 * chance(k, 6); back += shown(tuft, M(x, road.high(x, z), z, 0, 360 * chance(k, 7), 0))
    at_ = (1.55, 0, -8.6)
    back += shown(props.big()[0], M(*at_, 0, -9, 0))

    # The car, and what's going on in it.
    car = wagon.Piece('Car')
    wagon.shell(car); wagon.dashboard(car); wagon.console(car); wagon.seat(car, -0.38); wagon.seat(car, 0.38); wagon.backseat(car); wagon.doors(car); wagon.lids(car); wagon.loose(car)
    car.bins = {k: b for k, b in car.bins.items() if k[0] not in ('Dice', 'Lid15', 'MirrorGlass')}  # they'd hang right in front of it
    whole = Piece('Whole'); whole.merge(car, Matrix.Identity(4), part='All')
    w = wagon.tyre()
    for s in (-1, 1):
        for z in (wagon.FRONT, wagon.BACK): whole.merge(w, M(s * 0.80, 0.33, z, 0, 0 if s < 0 else 180, 0), part='All')
    d, dh = people.driver(), people.hands('H', '#d9a583', '#b97c5c')
    goods = (-0.045, 1.275, 0.42)
    whole.merge(posed(d, dh, (-0.38, 0.62, 0.0), (0.10, 1, -0.10), (-0.10, 0, 1), (-0.52, 0.10, 0.85),
                      [((-0.60, 1.20, 0.34), (-1, -0.9, 0), (-0.25, 1.4, 0.2), (0.3, 0, -1), 'Open'), ((-0.085, 1.185, 0.33), (0.9, -1, -0.2), (0.6, 0.55, 0.6), (0.4, 0.3, -0.9), 'Grip')],
                      [((-0.53, 0.435, 0.72), (-0.3, 1, 0)), ((-0.28, 0.435, 0.72), (0.3, 1, 0))]), Matrix.Identity(4), part='All')
    whole.merge(props.package(), M(*goods, -62, 6, 12, 1.5), part='All')
    mid = shown(whole); wears(mid, RED)

    # The officer, who only wants to see some papers.
    o, oh = people.officer(), people.hands('O', '#b98464', '#96634a')
    cop = posed(o, oh, (-1.50, 0.86, 0.06), (0.42, 1, 0.12), (1, -0.15, 0.50), (0.80, -0.22, 0.62),
                [((-1.10, 1.185, 0.50), (-0.4, -1, 0.5), (1.2, 0.1, 0.1), (0, 1, 0.3), 'Fist'), ((-1.05, 1.09, -0.10), (-0.5, -1, -0.6), (1, 0.2, 0.2), (0, 1, 0), 'Open')],
                [((-1.60, 0.09, 0.40), (0.8, 0, 1)), ((-1.66, 0.09, -0.18), (0.8, 0, 0.5))], [(people.hat(), 'Hat')])
    beam_from, beam_to = Vector((-0.99, 1.235, 0.50)), Vector((-0.40, 1.26, 0.16))
    turn_ = (G(*beam_to) - G(*beam_from)).to_track_quat('-Y', 'Z').to_matrix().to_4x4()
    cop.merge(props.torch(), Matrix.Translation(G(*(beam_from - (beam_to - beam_from).normalized() * 0.06))) @ turn_, part='All')
    front = shown(cop); wears(front, BLUE)

    lamp('SUN', (0, 0, 0), 0.9, (0.55, 0.68, 1.0), (-0.5, -0.62, -0.55), 0.03)
    lamp('SPOT', beam_from, 24, (1.0, 0.92, 0.76), beam_to, 0.02, 58)
    lamp('POINT', (0.10, 1.40, -0.40), 7.0, (1.0, 0.76, 0.48), size=0.10)
    lamp('SPOT', (at_[0] + 0.1, 0.8, at_[2] + 2.9), 170, (1.0, 0.90, 0.74), (0, 0.8, 0), 0.12, 62)
    for dx, color in ((-0.4, (1.0, 0.06, 0.03)), (0.4, (0.05, 0.16, 1.0))): lamp('POINT', (at_[0] + dx, 1.85, at_[2] + 0.3), 260, color, size=0.10)
    lamp('SPOT', (0.6, 2.7, 4.6), 125, (0.78, 0.86, 1.0), (-0.6, 1.1, 0.3), 0.8, 50)  # so that there's something to see
    lamp('SPOT', (0.35, 1.9, 2.2), 16, (1.0, 0.85, 0.62), goods, 0.2, 14)
    lamp('SPOT', (-3.4, 1.9, -1.6), 130, (1.0, 0.16, 0.10), (-1.45, 1.4, 0.2), 0.3, 40); lamp('SPOT', (2.6, 2.2, -2.2), 120, (0.10, 0.24, 1.0), (0.2, 1.4, 0), 0.3, 50)

    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.location, cam.data.angle, cam.data.clip_end = G(*EYE), math.radians(WIDE), 400
    cam.rotation_euler = (G(*TO) - G(*EYE)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.view_layer.update()
    sc.render.resolution_x = sc.render.resolution_y = size
    from bpy_extras.object_utils import world_to_camera_view
    for name, spot in (('red light', (at_[0] - 0.38, 1.6, at_[2] + 0.1)), ('blue light', (at_[0] + 0.38, 1.6, at_[2] + 0.1)), ('torch', beam_from), ('goods', goods), ('hat', (-1.2, 1.75, 0.2))):
        q = world_to_camera_view(sc, cam, G(*spot)); print(f'{name} at {(q.x - 0.5) * 330:.0f}, {(0.5 - q.y) * 330:.0f}', flush=True)
    sc.view_settings.look = 'AgX - Medium High Contrast'
    layers = [back, mid, front]
    for i in range(3) if only is None else [only]:
        for j, k in enumerate(layers):
            for q in k: q.visible_camera = j == i
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples, (0, 0, 0), 1.0)


if __name__ == '__main__':
    one = [int(a) for a in sys.argv[1:] if a.isdigit()]
    draw(**(dict(size=420, samples=12, out=WORK) if 'draft' in sys.argv else {}), only=one[0] if one else None)
