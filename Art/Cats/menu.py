"""The menu's picture, from as high as a cat's eyes: one sits by what it caught, the other one won't have it, and the owner is on her way.
Three pictures from the same eye (the garden, the cat that jumps, the one that sits), so that GameArt.cs can move them by themselves.
python menu.py draft for a quick look (work/), python menu.py for the real thing. A number after it makes only that picture.

poses.json has the two poses, as CatsCat.cs puts the bones in the game: where each is, then how it's turned (a quaternion)."""
import cat, garden, prey
from bench import *
from mathutils import Quaternion

SPOT = Vector((-1.2, 0, 2.6))  # the middle of it all, on the lawn. The picture looks towards -z, so its right is at -x
EYE, TO, WIDE = SPOT + Vector((0.0, 0.25, 1.36)), SPOT + Vector((0, 0.245, 0)), 47
SUN = Vector((0.75, 0.55, 0.50))  # where from
cat.COATS.update({'ginger': ('#ee9a45', '#96400f', '#fbf1e2'), 'smoke': ('#a6b0bd', '#414b5b', '#f0f2f5')})  # hair mixes them, so more apart
POSES = json.load(open(os.path.join(HERE, 'poses.json')))
FLIP = Matrix(((-1, 0, 0), (0, 0, -1), (0, 1, 0)))  # G() as a matrix


def turned(q):
    return FLIP @ Quaternion((q[3], q[0], q[1], q[2])).to_matrix() @ FLIP.transposed()


def placed(at, yaw, tilt=0.0):
    """The game's axes, turned the way Unity would."""
    return Matrix.Translation(G(*(SPOT + Vector(at)))) @ Matrix.Rotation(math.radians(-yaw), 4, 'Z') @ Matrix.Rotation(math.radians(tilt), 4, 'X')


def fur(coat):
    """Hair takes the colour of the skin it grows on."""
    m = bpy.data.materials.new('hair of ' + coat); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]; c = n.new('ShaderNodeVertexColor'); c.layer_name = 'Col'
    l.new(c.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = 0.55; b.inputs['Sheen Weight'].default_value = 0.25
    return m


def eye(a, b):
    """What CatsSolid.shader draws on an eye: a slit, and the iris round it."""
    m = bpy.data.materials.new('eye'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links
    shine = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]; uv, sep = n.new('ShaderNodeUVMap'), n.new('ShaderNodeSeparateXYZ'); uv.uv_map = 'UVMap'; l.new(uv.outputs[0], sep.inputs[0])
    def math_(op, x, y):
        q = n.new('ShaderNodeMath'); q.operation = op
        for i, v in enumerate((x, y)):
            if isinstance(v, (int, float)): q.inputs[i].default_value = v
            else: l.new(v, q.inputs[i])
        return q.outputs[0]
    def oval(rx, ry): return math_('SQRT', math_('ADD', math_('POWER', math_('ABSOLUTE', math_('DIVIDE', sep.outputs[0], rx), 0), 2), math_('POWER', math_('ABSOLUTE', math_('DIVIDE', sep.outputs[1], ry), 0), 2)), 0)
    def ramp(v, *stops):
        q = n.new('ShaderNodeValToRGB'); e = q.color_ramp.elements; e[0].position, e[0].color = stops[0][0], (*stops[0][1], 1); e[1].position, e[1].color = stops[-1][0], (*stops[-1][1], 1)
        for at, c in stops[1:-1]: x = e.new(at); x.color = (*c, 1)
        l.new(v, q.inputs[0]); return q.outputs[0]
    iris = ramp(oval(1.0, 1.0), (0.10, b), (0.62, a), (0.86, [v * 0.35 for v in a]), (0.95, (0.01, 0.01, 0.01)))
    slit = ramp(oval(0.30, 0.86), (0.90, (0, 0, 0)), (1.0, (1, 1, 1)))
    mix_ = n.new('ShaderNodeVectorMath'); mix_.operation = 'MULTIPLY'; l.new(iris, mix_.inputs[0]); l.new(slit, mix_.inputs[1]); l.new(mix_.outputs[0], shine.inputs['Base Color'])
    glow = shine.inputs['Emission Color']; l.new(mix_.outputs[0], glow); shine.inputs['Emission Strength'].default_value = 0.35
    shine.inputs['Roughness'].default_value = 0.04; shine.inputs['Coat Weight'].default_value = 1.0
    return m


def animal(pose, coat, team, eyes, where, hairs, seed):
    """A cat in a pose, with real hair."""
    bones = [(b, turned(POSES[pose][b][3:]), G(*POSES[pose][b][:3]), G(*cat.BONES[b][0])) for b in cat.NAMES]
    def moved(v, b): _, r, at, rest = bones[b]; return at + r @ (v - rest)
    me, pts, w, look = cat.skin(); light = cat.shade(me)
    cat.layers(me, lambda i: ((look[i][0], look[i][1], 0.5, light[i]), (look[i][2], look[i][3]), (pts[i][0], pts[i][1]), (pts[i][2], 0.0)))
    for i, v in enumerate(me.vertices):
        was = v.co.copy(); v.co = sum((moved(was, int(b)) * float(w[i, b]) for b in np.nonzero(w[i] > 0)[0]), Vector())
    me.polygons.foreach_set('use_smooth', [True] * len(me.polygons)); me.materials.append(fur(coat))
    body = bpy.data.objects.new('Fur of ' + coat, me); bpy.context.scene.collection.objects.link(body); body.matrix_world = where
    cat.dressed(body, coat)
    # How long, and where none at all: what the skin says of it.
    g = body.vertex_groups.new(name='long')
    for i in range(len(me.vertices)): g.add([i], min(1.0, float(look[i][2])), 'REPLACE')
    bpy.context.view_layer.objects.active = body
    body.modifiers.new('hair', 'PARTICLE_SYSTEM'); ps = body.particle_systems[0]; ps.seed = seed; s = ps.settings
    s.type, s.count, s.hair_step, s.render_step, s.display_step = 'HAIR', hairs, 4, 4, 3
    s.normal_factor, s.object_align_factor, s.factor_random = 0.0042, (0, 0.0058, -0.0016), 0.0012
    s.child_type, s.rendered_child_count, s.child_length, s.child_radius = 'INTERPOLATED', 18, 1.0, 0.003
    s.roughness_1, s.roughness_1_size, s.roughness_2, s.clump_factor = 0.0016, 0.02, 0.002, 0.3
    s.root_radius, s.tip_radius, s.radius_scale = 0.040, 0.008, 0.01
    ps.vertex_group_length = 'long'; ps.vertex_group_density = 'long'
    # Everything that isn't fur, each bit with the bone it hangs on.
    p, on = cat.rest(); p.bake(rays=8, reach=0.05, strong=0.5, floor=0.5); made = [body]
    TEAM_NOW[0] = team
    for (key, b), ob in zip(sorted(p.bins.items()), split(p)):
        for v, bone in zip(ob.data.vertices, on[key]): v.co = moved(v.co.copy(), cat.NAMES.index(bone))
        ob.matrix_world = where; made.append(ob)
        if key[1] == 'Eye': ob.data.materials.clear(); ob.data.materials.append(eye(*eyes))
        if key[1] == 'Team': ob.data.materials.clear(); ob.data.materials.append(plain(team, 0.5))
    return made


def split(p):
    """One object for each material, vertices in the order they were made."""
    out = []
    for (part, mat), b in sorted(p.bins.items()):
        ob = kit.build(f'{part} {mat}', b, mat); ob.data.materials.clear(); ob.data.materials.append(material(mat)); ob.modifiers.clear(); out.append(ob)
        if ob.name not in bpy.context.scene.collection.objects: bpy.context.scene.collection.objects.link(ob)
    return out


def plain(col, rough):
    m = bpy.data.materials.new('plain'); m.use_nodes = True; b = [x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Roughness'].default_value = rough
    return m


def lawn(near, far, n, seed, long=0.055):
    """Blades between two distances from the camera."""
    rnd = np.random.RandomState(seed); vs, fs, cs = [], [], []
    k = math.tan(math.radians(WIDE / 2)) * 1.15
    for i in range(n):
        d = math.sqrt(rnd.uniform(near * near, far * far)); x = EYE.x + rnd.uniform(-1, 1) * k * d; z = EYE.z - d
        if garden.pool(x, z) < 1.12: continue
        a, h, wide, lean = rnd.uniform(0, 6.283), long * rnd.uniform(0.6, 1.4), 0.0032 * (1 + d * 0.18), rnd.uniform(0.1, 0.6)
        s, w = Vector((math.cos(a), 0, math.sin(a))), Vector((-math.sin(a), 0, math.cos(a))); at = Vector((x, 0, z)); base = len(vs)
        for t, q in ((0, 1.0), (0.5, 0.8), (1, 0.0)):
            m = at + w * h * lean * t * t + Vector((0, h * t * (1 - 0.3 * lean * t), 0)); c = kit.rgb('#4c6a22') if t == 0 else kit.rgb('#8fae3e') if t < 1 else kit.rgb('#c2cf62')
            c = [v * rnd.uniform(0.85, 1.12) for v in c]
            for e in (-1, 1) if q else (0,): vs.append(G(*(m + s * wide * q * e))); cs.append((*c, 1))
        fs += [(base, base + 1, base + 3, base + 2), (base + 2, base + 3, base + 4)]
    me = bpy.data.meshes.new('lawn'); me.from_pydata(vs, [], fs); ca = me.color_attributes.new('Col', 'BYTE_COLOR', 'CORNER')
    ca.data.foreach_set('color_srgb', np.clip(np.array(cs, 'f4')[[l.vertex_index for l in me.loops]], 0, 1).ravel()); me.materials.append(material('Leaf'))
    o = bpy.data.objects.new('lawn', me); bpy.context.scene.collection.objects.link(o); return [o]


def light(kind, where, power, color, to=None, size=0.03):
    l = bpy.data.lights.new('light', kind); l.energy, l.color = power, color
    if kind == 'SUN': l.angle = size
    else: l.size = size
    o = bpy.data.objects.new('light', l); o.location = G(*where)
    if to is not None: o.rotation_euler = (G(*to) - G(*where)).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o)


def sky(sc):
    """Warm low down, blue above, a few clouds."""
    w = sc.world = bpy.data.worlds.new('sky'); w.use_nodes = True; t = w.node_tree; l = t.links; t.nodes.clear()
    way, sep, ramp, back, out = (t.nodes.new('ShaderNode' + k) for k in ('TexCoord', 'SeparateXYZ', 'ValToRGB', 'Background', 'OutputWorld'))
    e = ramp.color_ramp.elements; e[0].position, e[0].color = 0.0, (1.0, 0.72, 0.42, 1); e[1].position, e[1].color = 0.75, (0.16, 0.34, 0.68, 1); x = e.new(0.22); x.color = (0.52, 0.62, 0.78, 1)
    noise = t.nodes.new('ShaderNodeTexNoise'); noise.inputs['Scale'].default_value, noise.inputs['Detail'].default_value = 2.6, 6
    cut = t.nodes.new('ShaderNodeMapRange'); cut.inputs['From Min'].default_value, cut.inputs['From Max'].default_value = 0.50, 0.72
    mix_ = t.nodes.new('ShaderNodeMix'); mix_.data_type = 'RGBA'; mix_.inputs['B'].default_value = (1.0, 0.90, 0.78, 1)
    l.new(way.outputs['Generated'], sep.inputs[0]); l.new(sep.outputs['Z'], ramp.inputs[0]); l.new(way.outputs['Generated'], noise.inputs['Vector']); l.new(noise.outputs[0], cut.inputs[0])
    l.new(cut.outputs[0], mix_.inputs['Factor']); l.new(ramp.outputs[0], mix_.inputs['A']); l.new(mix_.outputs['Result'], back.inputs[0]); back.inputs[1].default_value = 0.85; l.new(back.outputs[0], out.inputs[0])


def draw(size=900, samples=64, hairs=9000, out=OUT, only=None):
    kit.clear(); sc = bpy.context.scene; sky(sc)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    cam.location, cam.data.angle, cam.data.clip_end, cam.data.clip_start = G(*EYE), math.radians(WIDE), 400, 0.02
    cam.rotation_euler = (G(*TO) - G(*EYE)).to_track_quat('-Z', 'Y').to_euler()
    cam.data.dof.use_dof, cam.data.dof.focus_distance, cam.data.dof.aperture_fstop = True, 1.30, 7.0
    back = [o for m in (garden.ground(), garden.fence(), garden.trees(), garden.bushes(), garden.flowers(), garden.stones(), garden.far(), garden.pondlife()) for o in m.objects(show=True)[1]]
    for o in back:  # the leaves' borrowed normals are for the game's shader; here they'd come out black
        a = o.data.attributes.get('custom_normal')
        if a: o.data.attributes.remove(a)
    back += lawn(1.0, 7.0, 60000 if size > 500 else 25000, 1)
    # She can't believe her luck: both arms up.
    before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, 'Owner.fbx')); bpy.context.view_layer.update()
    for o in [o for o in bpy.data.objects if o not in before]:
        if o.parent is None: o.matrix_world = placed((0.02, 0, -3.3), 4) @ o.matrix_world
        if o.type == 'ARMATURE':
            for s in ('L', 'R'):
                b = [b for b in o.pose.bones if b.name.lower().startswith('upperarm') and b.name.endswith(s)][0]; k = 1 if b.head.x < 0 else -1
                b.matrix = Matrix.Translation(b.head) @ Matrix.Rotation(math.radians(k * 95), 4, 'Y') @ Matrix.Translation(-b.head) @ b.matrix
        if o.type == 'MESH': o.data.materials.clear(); o.data.materials.append(material('Cloth')); back.append(o)

    ginger = animal('sit', 'ginger', (0.75, 0.05, 0.04), ((0.22, 0.42, 0.05), (0.62, 0.62, 0.10)), placed((0.20, 0, 0.18), -14), hairs, 3)
    TEAM_NOW[0] = (0.85, 0.06, 0.05)
    root, made = prey.prey().objects(show=True); root.matrix_world = placed((0.02, 0.028, 0.50), 118) @ Matrix.Scale(1.25, 4)
    for o in made:
        if o.name.split('.')[0].split('_')[0] in ('Mouse', 'Bow'): ginger.append(o)
        else: bpy.data.objects.remove(o)
    ginger += lawn(0.62, 1.02, 5200 if size > 500 else 2500, 5, 0.040)
    smoke = animal('leap', 'smoke', (0.05, 0.25, 0.85), ((0.60, 0.34, 0.03), (0.90, 0.66, 0.12)), placed((-0.30, 0.10, -0.12), 48, 14), hairs, 8)

    light('SUN', (0, 0, 0), 5.5, (1.0, 0.80, 0.56), -SUN, 0.02)
    light('AREA', SPOT + Vector((-1.2, 0.9, -1.0)), 22, (1.0, 0.86, 0.66), SPOT + Vector((0, 0.25, 0)), 0.6)  # an edge of light on the hair
    bpy.context.view_layer.update()
    sc.render.hair_type = 'STRAND'; sc.view_settings.look = 'AgX - Medium High Contrast'
    from bpy_extras.object_utils import world_to_camera_view
    for name, at in (('gift', (0.02, 0.05, 0.50)), ('ginger', (0.20, 0.35, 0.25)), ('smoke', (-0.30, 0.3, 0.0))):
        q = world_to_camera_view(sc, cam, G(*(SPOT + Vector(at)))); print(f'{name} at {(q.x - 0.5) * 330:.0f}, {(0.5 - q.y) * 330:.0f}', flush=True)
    layers = [back, smoke, ginger]
    for i in range(3) if only is None else [only]:
        for j, k in enumerate(layers):
            for o in k: o.visible_camera = j == i
        sc.render.film_transparent = i > 0; sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples, (0, 0, 0), 0.0)


if __name__ == '__main__':
    one = [int(a) for a in sys.argv[1:] if a.isdigit()]
    draw(**(dict(size=420, samples=12, hairs=5000, out=WORK) if 'draft' in sys.argv else {}), only=one[0] if one else None)
