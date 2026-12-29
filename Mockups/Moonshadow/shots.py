"""Pictures of one design:  python3 shots.py lake [scale] [view ...]     views: over, one, two, plan

over: the whole of it. one, two: what each of them has in front of them when a round starts, through the game's own camera.
plan: from straight above. It also checks that nothing of the one can be seen by the other. Parts go to work/; sheet.py puts them together."""
import json, sys, time
from parts import *
from villages import ALL
import menu
from bpy_extras.object_utils import world_to_camera_view

THIN = ('Leaf', 'Bars', 'Tiny')  # what can be seen through: as in the game, paper can't
NIGHT = (.012, .016, .05)


def fog(near, far, most=.94, skip=()):
    """What is far off goes into the night, as in Moon.cginc."""
    for mat in bpy.data.materials:
        t = mat.node_tree
        if not t or mat.name.split('.')[0] in ('moon', *skip): continue
        out = next((n for n in t.nodes if n.type == 'OUTPUT_MATERIAL'), None)
        if not out or not out.inputs['Surface'].links: continue
        src = out.inputs['Surface'].links[0].from_socket
        cam, rng, ray, mul, mix_, em = (t.nodes.new('ShaderNode' + n) for n in ('CameraData', 'MapRange', 'LightPath', 'Math', 'MixShader', 'Emission'))
        for i, v in ((1, near), (2, far), (3, 0), (4, most)): rng.inputs[i].default_value = v
        mul.operation = 'MULTIPLY'; em.inputs[0].default_value = (*NIGHT, 1); em.inputs[1].default_value = 1
        l = t.links; l.new(cam.outputs['View Distance'], rng.inputs[0]); l.new(rng.outputs[0], mul.inputs[0]); l.new(ray.outputs['Is Camera Ray'], mul.inputs[1])
        l.new(mul.outputs[0], mix_.inputs[0]); l.new(src, mix_.inputs[1]); l.new(em.outputs[0], mix_.inputs[2]); l.new(mix_.outputs[0], out.inputs['Surface'])


def surfaces():
    """The materials the game has shaders for."""
    def fresh(name, rough, color=(0, 0, 0), **k):
        m = bpy.data.materials.get(name)
        if not m: return None, None, None
        t = m.node_tree; t.nodes.clear(); b, o = t.nodes.new('ShaderNodeBsdfPrincipled'), t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(b.outputs[0], o.inputs[0])
        b.inputs['Base Color'].default_value = (*color, 1); b.inputs['Roughness'].default_value = rough
        return m, t, b

    def tiles(t, size, stretch, much):
        """Waves in small flat tiles: which way each of them faces."""
        geo, snap, mapp, no, sub, norm = (t.nodes.new('ShaderNode' + n) for n in ('NewGeometry', 'VectorMath', 'Mapping', 'TexNoise', 'VectorMath', 'VectorMath'))
        snap.operation = 'SNAP'; snap.inputs[1].default_value = (size,) * 3; mapp.inputs['Scale'].default_value = stretch; no.inputs['Scale'].default_value = 1.0; no.inputs['Detail'].default_value = 3
        sub.operation = 'MULTIPLY_ADD'; sub.inputs[1].default_value = (much, much, 0); sub.inputs[2].default_value = (-much / 2, -much / 2, 1); norm.operation = 'NORMALIZE'
        l = t.links; l.new(geo.outputs['Position'], snap.inputs[0]); l.new(snap.outputs[0], mapp.inputs[0]); l.new(mapp.outputs[0], no.inputs['Vector']); l.new(no.outputs['Color'], sub.inputs[0]); l.new(sub.outputs[0], norm.inputs[0])
        return norm.outputs[0], no
    m, t, b = fresh('Water', .1, (.008, .02, .032))
    if m: n, _ = tiles(t, .16, (1.1, 1.7, 1), .3); t.links.new(n, b.inputs['Normal'])
    m, t, b = fresh('Ice', .22, (.12, .2, .3))
    if m: n, _ = tiles(t, .3, (.6, .6, 1), .07); t.links.new(n, b.inputs['Normal'])
    m, t, b = fresh('Falls', .6, (.5, .62, .78))
    if m:
        _, no = tiles(t, .12, (3.2, 3.2, .35), .1); r = t.nodes.new('ShaderNodeValToRGB'); e = r.color_ramp.elements
        e[0].position, e[0].color = .38, (.03, .06, .12, 1); e[1].position, e[1].color = .66, (.75, .85, 1, 1)
        t.links.new(no.outputs[0], r.inputs[0]); t.links.new(r.outputs[0], b.inputs['Base Color']); t.links.new(r.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = .05
    m, t, b = fresh('Tiny', 1, (.8, .85, 1))
    if m: b.inputs['Emission Color'].default_value = (.6, .7, 1, 1); b.inputs['Emission Strength'].default_value = .12
    # Paper with a lamp behind it: the laths are painted on it, dark
    m, t, b = fresh('PaperLit', .9)
    if m:
        im, wood, geo, no, rng = (t.nodes.new('ShaderNode' + n) for n in ('TexImage', 'Mix', 'NewGeometry', 'TexNoise', 'MapRange'))
        im.image = bpy.data.images.load(os.path.join(base.OUT, 'Shoji.png'), check_existing=True); im.image.alpha_mode = 'CHANNEL_PACKED'; im.interpolation = 'Closest'
        wood.data_type = 'RGBA'; wood.inputs['A'].default_value = (.08, .025, .006, 1); wood.inputs['B'].default_value = (1.0, .43, .12, 1); no.inputs['Scale'].default_value = .35
        for i, v in ((1, .3), (2, .7), (3, .35), (4, 1.35)): rng.inputs[i].default_value = v
        l = t.links; l.new(im.outputs['Alpha'], wood.inputs['Factor']); l.new(wood.outputs['Result'], b.inputs['Emission Color']); l.new(geo.outputs['Position'], no.inputs['Vector']); l.new(no.outputs[0], rng.inputs[0]); l.new(rng.outputs[0], b.inputs['Emission Strength'])
    m = bpy.data.materials.get('Lamp')
    if m: next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Emission Strength'].default_value = 3.5


def lanterns(p):
    made, off = {}, None
    for kind, model in (('Hanging', things.LampHanging), ('Stone', things.LampStone)):
        _, obs = model().objects(False); made[kind] = [(o.data, o.name) for o in obs]
        for o in obs: bpy.data.objects.remove(o)
    made['Small'] = made['Hanging']
    for kind, spot, lit, power in p.lamps:
        for me, _ in made.get(kind, ()):
            if not lit:
                name = me.name + ' out'; me = bpy.data.meshes.get(name) or me.copy(); me.name = name
                if me.materials[0].name == 'Lamp': me.materials[0] = off = off or menu.paint('out', (.05, .045, .04))
            o = bpy.data.objects.new('lamp', me); o.location = U(*spot); o.scale = [.62 if kind == 'Small' else 1] * 3; o.visible_shadow = False; bpy.context.scene.collection.objects.link(o)
        if lit and power: menu.lamp('POINT', spot, (1, .52, .19), {'Inside': 70, 'Stone': 34, 'Bare': 40, 'Small': 40}.get(kind, 42) * power, .12)


def ninjas(p):
    out = []
    for who, ((x, y, z), yaw) in enumerate(p.spawns): out.append(menu.ninja('stand', (menu.RED, menu.BLUE)[who], Matrix.Translation(U(x, y, z)) @ Matrix.Rotation(math.radians(-yaw), 4, 'Z')))
    return out


# ---------------------------------------------------------------- who can see whom

def clear(a, b, deps):
    """Nothing in between that a look stops at."""
    a, b = U(*a), U(*b); way = (b - a).normalized(); far = (b - a).length; at_ = a
    for _ in range(60):
        hit, spot, _, i, ob, _ = bpy.context.scene.ray_cast(deps, at_, way, distance=max(0, far - (at_ - a).length))
        if not hit: return True, None
        me = ob.data
        if me.materials and me.materials[me.polygons[i].material_index].name.split('.')[0] not in THIN: return False, ((spot - a).length, ob.name)
        at_ = spot + way * .01
    return True, None


def eye_of(spawn, far=3.15, beside=.58):
    """The game's camera: over the right shoulder (MoonView.Follow)."""
    (x, y, z), yaw = spawn; a = math.radians(yaw); f, r = (math.sin(a), math.cos(a)), (math.cos(a), -math.sin(a))
    return (x + r[0] * beside - f[0] * far, y + 1.6, z + r[1] * beside - f[1] * far), (x + r[0] * beside + f[0], y + 1.6, z + r[1] * beside + f[1])


def framed(spawn, deps):
    """That camera, no further back than there is room for."""
    e, to = eye_of(spawn); a = eye_of(spawn, 0)[0]; ok, at_ = clear(a, e, deps)
    return (e, to) if ok else (eye_of(spawn, max(.4, at_[0] - .14))[0], to)


def check(p):
    """At the start, and for everything up to some steps from it, on the same floor."""
    deps = bpy.context.evaluated_depsgraph_get(); s = p.spawns; r = np.random.default_rng(1)
    body = [(0, h, 0) for h in (.2, .6, 1.15, 1.55)] + [(dx, h, 0) for dx in (-.25, .25) for h in (.7, 1.3)]
    add = lambda a, b: tuple(a[k] + b[k] for k in range(3))
    start = {}
    for who in (0, 1):
        o = s[1 - who][0]
        for name, e in (('eyes', add(s[who][0], (0, 1.55, 0))), ('camera', framed(s[who], deps)[0])): start[f'{who + 1} {name}'] = sum(clear(e, add(o, q), deps)[0] for q in body)
    # How far both can go, any way they like, before the one could see the other
    first = None
    for reach in range(1, 13):
        seen = 0
        for _ in range(500):
            at_ = []
            for (x, y, z), _ in s:
                for _ in range(20):
                    a, d = r.uniform(0, 6.283), r.uniform(reach - 1, reach); q = (x + math.cos(a) * d, y, z + math.sin(a) * d)
                    if abs(q[0]) < 27.5 and abs(q[2]) < 21.5 and clear(add((x, y, z), (0, 1.0, 0)), add(q, (0, 1.0, 0)), deps)[0]: break
                at_.append(q)
            seen += clear(add(at_[0], (0, 1.55, 0)), add(at_[1], (0, 1.3, 0)), deps)[0]
        if seen: first = (reach, seen / 500); break
    stops = clear(add(s[0][0], (0, 1.55, 0)), add(s[1][0], (0, 1.3, 0)), deps)[1]
    back = clear(add(s[1][0], (0, 1.55, 0)), add(s[0][0], (0, 1.3, 0)), deps)[1]
    return dict(apart=round(math.dist(s[0][0], s[1][0]), 1), seen_at_start=start, first_seen_after=first, stops=[stops, back])


# ---------------------------------------------------------------- the pictures

OVER = {'lake': ((45, 19, -21), (0, 7.4, 5), 66), 'gorge': ((41, 18, -21), (0, 7, 0), 64), 'temple': ((44, 23, -24), (0, 9.4, 0), 63), 'town': ((40, 20, -21), (0, 8.4, 0), 64)}


def main(name, scale, views):
    t = time.time(); models(); kit.clear(); sc = bpy.context.scene
    p = ALL[name]()
    p.m.objects(False); surfaces()
    tris = p.m.faces(); found = check(p); said = dict(name=name, triangles=tris, rooms=p.rooms, lamps=sum(1 for l in p.lamps if l[2] and l[3]), **found)
    deps = bpy.context.evaluated_depsgraph_get(); eyes = [framed(q, deps) for q in p.spawns]
    lanterns(p); ninjas(p); far = menu.fetch('Far')
    for o in far:  # without its dark fields: every design has ground of its own
        bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if all(abs(v.co.z + .05) < 1e-3 for v in f.verts)], context='FACES'); bm.to_mesh(o.data); bm.free()
    ring = bpy.data.meshes.new('beyond'); bm = bmesh.new(); vs = [[bm.verts.new((math.cos(i * math.pi / 24) * r, math.sin(i * math.pi / 24) * r, -.3)) for i in range(48)] for r in (57, 900)]
    for i in range(48): bm.faces.new((vs[0][i], vs[1][i], vs[1][(i + 1) % 48], vs[0][(i + 1) % 48]))
    bm.to_mesh(ring); bm.free(); ring.materials.append(menu.paint('beyond', (0, 0, 0), 1)); ring.materials[0].node_tree.nodes[0].inputs['Emission Color'].default_value = (.006, .010, .024, 1); ring.materials[0].node_tree.nodes[0].inputs['Emission Strength'].default_value = 1
    sc.collection.objects.link(bpy.data.objects.new('beyond', ring))
    menu.night(sc)
    way = Vector(p.moon).normalized()
    disc = bpy.data.meshes.new('moon'); bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=True, radius=30, segments=48); bm.to_mesh(disc); bm.free()
    moon = bpy.data.objects.new('moon', disc); sc.collection.objects.link(moon); disc.materials.append(menu.paint('moon', (1, .95, .8), glow=1.6)); moon.visible_shadow = False
    sun = menu.lamp('SUN', (0, 0, 0), (.5, .68, 1), 1.15, .02); sun.rotation_euler = U(*way).to_track_quat('Z', 'Y').to_euler()
    fill = menu.lamp('SUN', (0, 0, 0), (.45, .6, 1), .0, .5); fill.rotation_euler = U(.7, .6, -.5).to_track_quat('Z', 'Y').to_euler()
    sc.view_settings.look = 'AgX - Medium High Contrast'; sc.cycles.filter_width = .7; sc.cycles.use_adaptive_sampling, sc.cycles.adaptive_threshold = True, .05
    sc.render.threads_mode, sc.render.threads = 'FIXED', int(os.environ.get('THREADS', '4'))
    print(f'{name}: built in {time.time() - t:.0f} s', json.dumps(said), flush=True)
    kept = os.path.join(WORK, name + '.json')
    if os.path.exists(kept): said = {**json.load(open(kept)), **said}  # from pictures made earlier
    said.update(labels=p.labels, spawns=p.spawns); json.dump(said, open(kept, 'w'))
    for v in views:
        t = time.time(); own = None
        if v == 'over':
            (e, to, wide) = OVER[name]; cam = menu.eye(e, to, wide); size, n, fill.data.energy, light = (768, 432), 32, .5, .95 if name != 'temple' else .75
        elif v == 'plan':
            cam = menu.eye((0, 60, 0), (0, 0, .01), 40); cam.rotation_euler = (0, 0, math.pi); cam.data.type = 'ORTHO'; cam.data.ortho_scale = 60; size, n, fill.data.energy, light = (512, 402), 24, 2.4, .9
        else:
            who = v == 'two'; e, to = eyes[who]; cam = menu.eye(e, to, 60); cam.data.sensor_fit = 'VERTICAL'; cam.data.angle = math.radians(60); size, n, fill.data.energy, light = (384, 216), 72, .2, 1.05
        cam.data.clip_start = .08
        for x in [m for m in bpy.data.materials if m.name != 'moon']:  # last picture's fog
            for g in [n_ for n_ in (x.node_tree.nodes if x.node_tree else []) if n_.type == 'MIX_SHADER' and n_.inputs[2].links and n_.inputs[2].links[0].from_node.type == 'EMISSION']:
                out = next(n_ for n_ in x.node_tree.nodes if n_.type == 'OUTPUT_MATERIAL'); x.node_tree.links.new(g.inputs[1].links[0].from_socket, out.inputs['Surface']); x.node_tree.nodes.remove(g)
        fog(*((11, 52) if v in ('one', 'two') else (50, 135, .9, ('Far',)) if v == 'over' else (500, 900)))
        d = Vector((-.965, .075, .24)).normalized() if v == 'over' else way  # low enough to be in the picture
        moon.location = cam.location + U(*(d * 500)); moon.rotation_euler = (cam.location - moon.location).to_track_quat('Z', 'Y').to_euler()
        for o in far: o.matrix_world = Matrix.Rotation(math.radians(34 if v == 'over' else 0), 4, 'Z') @ Matrix.Diagonal((1, 1, .58 if v == 'over' else 1, 1))
        for o in far + [moon]: o.hide_render = v == 'plan'
        if v == 'over':
            bpy.context.view_layer.update(); sc.render.resolution_x, sc.render.resolution_y = size
            said['marks'] = [[c.x, 1 - c.y] for c in (world_to_camera_view(sc, cam, U(x, y + 2.4, z)) for (x, y, z), _ in p.spawns)]
            json.dump(said, open(kept, 'w'))
        kit.render(os.path.join(WORK, f'{name}-{v}.png'), cam, [round(q * scale) for q in size], max(8, round(n * scale * scale)), (0, 0, 0), light)
        print(f'{name} {v}: {time.time() - t:.0f} s', flush=True)


if __name__ == '__main__':
    a = sys.argv[1:]; nums = [x for x in a if x.replace('.', '').isdigit()]
    main(a[0], float(nums[0]) if nums else 1.0, [x for x in a[1:] if x not in nums] or ['over', 'one', 'two', 'plan'])
