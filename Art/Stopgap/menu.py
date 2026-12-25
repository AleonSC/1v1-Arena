"""The menu's picture: two tourists on their way over the canyon, one with a surfboard and one about to be without a ladder. Three
pictures from the same eye (the canyon, the one behind, the one in front), so that GameArt.cs can move them by themselves.
python menu.py draft for a quick look (work/), python menu.py for the real thing."""
from bench import *
from mathutils import noise
import junk, people, outhouse, scenery

SUN = (-0.62, 0.62, -0.48)
RED, PALE, SAND = '#b5451c', '#e39a55', '#dca867'
TEAM = ((0.02, 0.20, 0.85), (0.90, 0.05, 0.02))  # Make.PlayerColors, as paint


def bend(a, b, one, two, way):
    """Two bones from a towards b: the joint between them, and where b ends up."""
    to = b - a; far = min(to.length, (one + two) * 0.985); to.normalize(); b = a + to * far
    along = (one * one - two * two + far * far) / (2 * far)
    way = Vector(way); way = (way - to * way.dot(to)).normalized()
    return a + to * along + way * math.sqrt(max(0, one * one - along * along)), b


def figure(p, h, hands, feet, up=(0, 1, 0), look=(0, 0, 1), hip=0.86, grasp=('Grip', 'Grip'), elbows=((-1, -0.4, -0.3), (1, -0.4, -0.3)), knees=((0, 0.1, 1), (0, 0.1, 1)), fingers=None):
    """Somebody who faces +z (the game's axes), with their hands and ankles where they are told to be, left first."""
    who = Piece('Posed'); up = Vector(up).normalized(); hip = Vector((0, hip, 0)); right = up.cross(Vector((0, 0, 1))).normalized(); ahead = right.cross(up)
    at_ = lambda x, y, z: hip + right * x + up * y + ahead * z
    limb = people.diver.limb
    limb(who, p, 'Torso', hip, ahead, up); limb(who, p, 'Head', at_(0, 0.530, 0.008), look, up)
    for i, s in enumerate((-1, 1)):
        a = at_(0.215 * s, 0.43, 0); b, c = bend(a, Vector(hands[i]), people.UPPER, people.FORE, elbows[i]); out = b - (a + c) / 2
        limb(who, p, 'UpperArm', a, b - a, out, s < 0); limb(who, p, 'Forearm', b, c - b, out, s < 0)
        way, palm = fingers[i] if fingers else (c - b, (0.4 * s, 1, 0.2))
        limb(who, h, 'Hand' + grasp[i], c, way, palm, s < 0)
        q = at_(0.095 * s, -0.02, 0); k, f = bend(q, Vector(feet[i]), people.THIGH, people.SHIN, knees[i]); front = k - (q + f) / 2
        limb(who, p, 'Thigh', q, k - q, front, s < 0); limb(who, p, 'Shin', k, f - k, front, s < 0)
        flat = abs(f.y - 0.08) < 0.1
        limb(who, p, 'Foot', f, (0.12 * s, 0, 1) if flat else (0, -0.45, 0.9), (0, 1, 0.1) if flat else (0, 0.9, 0.45), s < 0)
    return who


def put(model, x, y, z, yaw=0.0, tilt=0.0, roll=0.0, size=1.0, color=None):
    """The game's axes: where, and turned the way Unity would."""
    root, made = model.objects(show=True)
    root.matrix_world = Matrix.Translation(G(x, y, z)) @ Matrix.Rotation(math.radians(-yaw), 4, 'Z') @ Matrix.Rotation(math.radians(tilt), 4, 'X') @ Matrix.Rotation(math.radians(roll), 4, 'Y') @ Matrix.Scale(size, 4)
    for o in made:
        if color: o.color = (*color, 1)
    return made


def rugged(v, size=1.0):
    """How far a rock face sticks out: layers that lie flat, cut by gullies."""
    q = Vector(v) / size
    return 0.55 * noise.noise((q.x * 0.55, q.y * 0.55, q.z * 0.16)) + 0.35 * noise.noise((q.x * 0.2, q.y * 0.2, q.z * 1.5)) + 0.2 * noise.noise(q * 1.7)


def rock(p, col=RED):
    k = 0.5 + 0.5 * noise.noise((p[0] * 0.15, p[1] * 0.15, p[2] * 0.9))
    return mix(col, PALE, min(1, max(0, k)))


def pillar(x, z, r, top, deep, seed=0, sides=7, seg=56, rows=46, size=1.0):
    """A rock to build on."""
    p = Piece('Pillar'); rnd = np.random.default_rng(seed); turn_ = rnd.uniform(0, 6); wide = rnd.uniform(0.9, 1.1, sides)
    v, f = [], []
    for j in range(rows + 1):
        t = j / rows; y = top - deep * t * t if j > 1 else top - 0.05 * size * j
        for i in range(seg):
            a = 2 * math.pi * i / seg; s = a / (2 * math.pi) * sides; k = int(s) % sides; m = s - int(s)
            c0, c1 = (Vector((math.cos(2 * math.pi * q / sides + turn_), math.sin(2 * math.pi * q / sides + turn_), 0)) * wide[q % sides] for q in (k, k + 1))
            d = c0.lerp(c1, m) * r
            at_ = Vector((-x, -z, y)) + d
            out = rugged(at_ + Vector((seed * 7.0, 0, 0)), size) * 0.45 * size * min(1, t * 9)
            at_ += d.normalized() * (out + 0.5 * size * t * t * 2 - 0.10 * size * min(1, t * 6))
            v.append(tuple(at_))
    for j in range(rows):
        for i in range(seg):
            a, b = j * seg + i, j * seg + (i + 1) % seg
            f.append((a, a + seg, b + seg, b))
    p.mesh(v, f, 'Rock', rock, smooth=40)
    v = [(-x, -z, top)] + v[:seg]
    p.mesh(v, [(0, 1 + i, 1 + (i + 1) % seg) for i in range(seg)], 'Sand', SAND, smooth=40)
    return p


def cliff(path, top, foot, big, seed, rows=40, size=2.0, col=RED):
    """A wall along a path of (x, z) with the air on its right-hand side, seen the way the path goes."""
    p = Piece('Cliff'); v, f, n = [], [], len(path)
    for j in range(rows + 1):
        t = j / rows
        for i, (x, z) in enumerate(path):
            a, b = path[max(0, i - 1)], path[min(n - 1, i + 1)]; d = Vector((b[0] - a[0], b[1] - a[1])).normalized(); out = Vector((d.y, -d.x))
            y = top(x, z) + (foot - top(x, z)) * t
            k = (rugged((-x + seed, -z, y), size) + 0.15) * big * min(1, t * 12) + t * t * big * 1.2
            v.append((-(x + out.x * k), -(z + out.y * k), y))
    for j in range(rows):
        for i in range(n - 1):
            a = j * n + i
            f.append((a, a + n, a + n + 1, a + 1))
    p.mesh(v, f, 'Rock', lambda q: rock(q, col), smooth=50)
    return p


def ground(corners, y=0.0):
    p = Piece('Ground')
    p.mesh([(-x, -z, y) for x, z in corners], [tuple(range(len(corners)))], 'Sand', SAND, smooth=10)
    return p


def mesa(x, z, r, high, seed):
    p = pillar(x, z, r, high, high + 6, seed, 9, 80, 40, r * 0.45)
    for b in p.bins.values(): b['c'] = [(*mix((c[0], c[1], c[2]), (0.80, 0.45, 0.33), 0.35)[:3], c[3]) for c in b['c']]
    return p


def node(t, kind, **k):
    n = t.nodes.new(kind)
    for a, b in k.items():
        if hasattr(n, a): setattr(n, a, b)
        else: n.inputs[a].default_value = b
    return n


def sky(sc):
    w = sc.world = bpy.data.worlds.new('noon'); w.use_nodes = True
    t = w.node_tree; l = t.links; t.nodes.clear()
    at_, sep, ramp = node(t, 'ShaderNodeTexCoord'), node(t, 'ShaderNodeSeparateXYZ'), node(t, 'ShaderNodeValToRGB')
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0.0, (0.92, 0.74, 0.56, 1); e[1].position, e[1].color = 0.70, (0.03, 0.20, 0.55, 1); x = e.new(0.20); x.color = (0.22, 0.52, 0.80, 1)
    m, n = node(t, 'ShaderNodeMapping'), node(t, 'ShaderNodeTexNoise', Scale=2.4, Detail=8, Roughness=0.55, Distortion=0.3); m.inputs['Scale'].default_value = (1, 1, 3.6)
    c, over = node(t, 'ShaderNodeValToRGB'), node(t, 'ShaderNodeMix', data_type='RGBA'); c.color_ramp.elements[0].position, c.color_ramp.elements[1].position = 0.54, 0.70; over.inputs['B'].default_value = (1.05, 1.0, 0.94, 1)
    b, o = node(t, 'ShaderNodeBackground', Strength=0.95), node(t, 'ShaderNodeOutputWorld')
    l.new(at_.outputs['Generated'], sep.inputs[0]); l.new(sep.outputs['Z'], ramp.inputs[0]); l.new(at_.outputs['Generated'], m.inputs[0]); l.new(m.outputs[0], n.inputs['Vector']); l.new(n.outputs[0], c.inputs[0])
    l.new(c.outputs[0], over.inputs['Factor']); l.new(ramp.outputs[0], over.inputs['A']); l.new(over.outputs['Result'], b.inputs[0]); l.new(b.outputs[0], o.inputs[0])


def lamp(kind, where, power, color, to, size=0.03):
    l = bpy.data.lights.new('lamp', kind); l.energy, l.color = power, color
    if kind == 'SUN': l.angle = size
    else: l.size = size
    o = bpy.data.objects.new('lamp', l); o.location = G(*where)
    o.rotation_euler = (G(*to) - G(*where)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)


def camera(eye, to, angle):
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(cam)
    cam.location, cam.data.angle, cam.data.clip_end = G(*eye), math.radians(angle), 900
    cam.rotation_euler = (G(*to) - G(*eye)).to_track_quat('-Z', 'Y').to_euler()
    return cam


def draw(size=900, samples=72, out=OUT):
    kit.clear()
    sc = bpy.context.scene
    sky(sc)
    things, stands = junk.everything(), scenery.everything()
    house = outhouse.outhouse()

    # The canyon goes off into the distance; the only outhouse for fifty miles stands on the right.
    left = [(-5.2 - 0.5 * math.sin(z * 0.23), z) for z in np.arange(-6, 70, 0.55)]
    right = [(5.0 + 0.7 * math.sin(z * 0.19 + 1) + max(0, z - 20) * 0.10, z) for z in np.arange(70, -6, -0.55)]
    back = put(cliff(left, lambda x, z: 0.02, -26, 1.7, 3), 0, 0, 0) + put(cliff(right, lambda x, z: 0.02, -26, 1.7, 9), 0, 0, 0)
    back += put(ground([(-60, -6), (-60, 70), *reversed(left)]), 0, 0, 0) + put(ground([*reversed(right), (60, 70), (60, -6)]), 0, 0, 0)
    end = [(x, 70) for x in np.arange(-24, 26, 0.6)]
    back += put(cliff(end, lambda x, z: 0.02, -26, 2.0, 5), 0, 0, 0) + put(ground([(-400, 69.5), (-400, 900), (400, 900), (400, 69.5)]), 0, 0, 0) + put(ground([(-60, 70), (-60, -40), (60, -40), (60, 70)], -26), 0, 0, 0)
    for x, z, r, high, seed in ((-34, 92, 15, 21, 1), (4, 128, 12, 27, 2), (44, 104, 18, 18, 3), (-78, 120, 22, 26, 4), (92, 120, 22, 30, 5)): back += put(mesa(x, z, r, high, seed), 0, 0, 0)
    back += put(house, 6.1, 0, 14.0, 203, size=1.75)
    for o in back:
        if o.name.startswith('Occupied'): o.hide_render = True  # not yet
    for name, x, z, yaw, s in (('Cactus', 10.4, 14.5, 30, 1.5), ('Cactus', -7.4, 9.0, 100, 1.1), ('Boulder', 7.6, 7.6, 20, 0.7), ('Boulder', -6.4, 5.4, 70, 0.8), ('Rocks', 6.4, 9.5, 0, 1.0), ('Signpost', -6.9, 6.4, 200, 1.0), ('Cactus', 12.8, 17.0, 160, 1.4)):
        back += put(stands[name], x, 0, z, yaw, size=s)
    for name, x, z, yaw in (('Tyre', -6.2, 3.4, 20), ('Vending', -8.0, 11.2, 130)):
        lo, hi = bounds(things[name]); back += put(things[name], x, -lo.z, z, yaw)

    p, h = people.light(people.body()), people.light(people.hands())
    # Behind: the ladder has had enough of them.
    X, Y, Z = 1.55, 0.40, 3.3
    foe = figure(p, h, hands=((-0.74, 1.62, 0.12), (0.70, 1.78, -0.10)), feet=((-0.12, 0.08, -0.16), (0.30, 0.52, 0.42)), up=(-0.24, 1, -0.10), look=(-0.35, -0.10, 1), hip=0.84, grasp=('Open', 'Open'),
                 elbows=((-0.3, -1, -0.2), (0.3, -1, -0.2)), fingers=(((-1, 0.35, 0), (0.2, 1, 0.2)), ((0.8, 0.9, 0), (-0.4, 0.8, 0.2))))
    behind = put(foe, X, Y, Z, 118, color=TEAM[0]) + put(things['Ladder'], X + 0.10, Y - 0.06, Z, 90, 5)
    behind += put(pillar(X - 2.30, Z, 0.85, Y + 0.08, 17, 5), 0, 0, 0) + put(pillar(X + 2.35, Z, 0.80, Y - 0.24, 17, 8), 0, 0, 0)
    # In front: nothing in the rules says that a surfboard isn't a bridge.
    X, Y, Z = -0.85, -0.10, 0.0
    me = figure(p, h, hands=((-0.30, 1.79, 0.26), (0.30, 1.79, -0.10)), feet=((-0.09, 0.08, 0.40), (0.10, 0.30, -0.52)), up=(0.03, 1, 0.12), look=(0.55, -0.02, 1), hip=0.80, grasp=('Open', 'Open'),
                elbows=((-1, 0, 0.5), (1, 0, 0.5)), fingers=(((0.2, 0.5, 1), (0, 1, -0.3)), ((-0.2, 0.5, 1), (0, 1, -0.3))))
    front = put(me, X, Y, Z, 102, color=TEAM[1]) + put(things['Surfboard'], X + 0.12, Y + 1.90, Z, 84, -7, -148) + put(things['Plank'], X + 0.25, Y - 0.035, Z, 90, 1.5)
    front += put(pillar(X - 2.0, Z, 0.95, Y - 0.06, 17, 21), 0, 0, 0) + put(pillar(X + 2.75, Z + 0.1, 0.80, Y - 0.14, 17, 34), 0, 0, 0)

    lamp('SUN', (0, 0, 0), 6.5, (1.0, 0.88, 0.70), [-v for v in SUN], 0.02)
    lamp('AREA', (3.0, 2.6, -5.0), 70, (0.70, 0.84, 1.0), (0, 0.8, 0), 3.0)
    lamp('AREA', (0.0, -5.0, -1.0), 60, (1.0, 0.55, 0.30), (0, 0, 1), 5.0)  # the canyon lights them from below
    cam = camera((0.55, 1.62, -5.6), (0.32, 0.78, 0), 50)
    haze(sc)
    bpy.context.view_layer.update()
    sc.render.resolution_x = sc.render.resolution_y = size
    from bpy_extras.object_utils import world_to_camera_view
    q = world_to_camera_view(sc, cam, G(6.1, 1.6, 14.0)); print(f'the outhouse at {(q.x - 0.5) * 330:.0f}, {(0.5 - q.y) * 330:.0f}', flush=True)
    sc.view_settings.look = 'AgX - Punchy'
    layers = [back, behind, front]
    for i, l in enumerate(layers):
        for j, k in enumerate(layers):
            for o in k: o.visible_camera = j == i
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples, (0, 0, 0), 0.30)


def haze(sc):
    """Far things go pale: mixed into every material by how far off it is."""
    for m in bpy.data.materials:
        if not m.use_nodes or not m.node_tree: continue
        t = m.node_tree; o = next((n for n in t.nodes if n.type == 'OUTPUT_MATERIAL'), None)
        if o is None or not o.inputs[0].links: continue
        was = o.inputs[0].links[0].from_socket
        d, k, e, x = node(t, 'ShaderNodeCameraData'), node(t, 'ShaderNodeMapRange'), node(t, 'ShaderNodeEmission', Strength=0.62), node(t, 'ShaderNodeMixShader')
        k.inputs['From Min'].default_value, k.inputs['From Max'].default_value, k.inputs['To Max'].default_value = 12, 170, 0.62
        e.inputs['Color'].default_value = (0.66, 0.56, 0.66, 1)
        t.links.new(d.outputs['View Distance'], k.inputs[0]); t.links.new(k.outputs[0], x.inputs[0]); t.links.new(was, x.inputs[1]); t.links.new(e.outputs[0], x.inputs[2]); t.links.new(x.outputs[0], o.inputs[0])


if __name__ == '__main__':
    draw(**(dict(size=420, samples=10, out=WORK) if 'draft' in sys.argv else {}))
