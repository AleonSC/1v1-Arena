"""The menu's picture: the robber comes straight at you through the wet city, and the police car is right behind. Three pictures from
the same eye (the street, the police car, the robber), so that GameArt.cs can move them by themselves.
python3 menu.py draft for a quick look (work/), python3 menu.py for the real thing. It says where the lamps are."""
from bench import *
import cars
from icons import car, plain, solid

EYE, TO, WIDE = Vector((0.55, -7.4, 0.70)), Vector((-0.10, 0.0, 1.22)), 50
ROBBER, POLICE = Matrix.Translation((1.15, -1.7, 0)) @ kit.turn(0, 0, -24), Matrix.Translation((-1.95, 2.4, 0)) @ kit.turn(0, 0, 12)
RED, BLUE = (1.0, 0.03, 0.03), (0.02, 0.12, 1.0)


def node(t, kind, **k):
    n = t.nodes.new(kind)
    for a, b in k.items():
        if hasattr(n, a): setattr(n, a, b)
        else: n.inputs[a].default_value = b
    return n


def street():
    """Wet tar: a mirror where the puddles are."""
    mt = bpy.data.materials.new('street'); mt.use_nodes = True; t = mt.node_tree; b = t.nodes['Principled BSDF']; l = t.links
    at_ = node(t, 'ShaderNodeTexCoord'); big, fine = node(t, 'ShaderNodeTexNoise', Scale=0.55, Detail=5), node(t, 'ShaderNodeTexNoise', Scale=60, Detail=3)
    wet = node(t, 'ShaderNodeMapRange'); wet.inputs['From Min'].default_value, wet.inputs['From Max'].default_value, wet.inputs['To Min'].default_value, wet.inputs['To Max'].default_value = 0.42, 0.60, 0.05, 0.30
    bump = node(t, 'ShaderNodeBump', Strength=0.16, Distance=0.02)
    l.new(at_.outputs['Object'], big.inputs[0]); l.new(at_.outputs['Object'], fine.inputs[0]); l.new(big.outputs[0], wet.inputs[0]); l.new(wet.outputs[0], b.inputs['Roughness']); l.new(fine.outputs[0], bump.inputs['Height']); l.new(bump.outputs[0], b.inputs['Normal'])
    b.inputs['Base Color'].default_value = (0.012, 0.013, 0.018, 1); b.inputs['Specular IOR Level'].default_value = 0.9
    obs = [solid([(-40, -12, 0), (40, -12, 0), (40, 140, 0), (-40, 140, 0)], [(0, 1, 2, 3)], mt)]
    line = plain('line', '#d8a21c', 0, 0.4)
    for y in range(-8, 100, 5): obs.append(solid([(-0.09 + x, y + d, 0.006) for x, d in ((0, 0), (0.18, 0), (0.18, 2.6), (0, 2.6))], [(0, 1, 2, 3)], line))
    kerb = plain('kerb', '#4a4c55', 0, 0.35)
    for s in (-1, 1):
        x0, x1 = sorted((s * 7.6, s * 40))
        obs.append(solid([(x0, -12, 0.16), (x1, -12, 0.16), (x1, 140, 0.16), (x0, 140, 0.16), (x0, -12, 0), (x1, -12, 0), (x1, 140, 0), (x0, 140, 0)], [(0, 1, 2, 3), (4, 5, 1, 0), (7, 4, 0, 3), (5, 6, 2, 1)], kerb))
    return obs


def house(x, y, w, d, h, wall, warm, seed):
    """A box with windows, some of them lit."""
    mt = bpy.data.materials.new('house'); mt.use_nodes = True; t = mt.node_tree; b = t.nodes['Principled BSDF']; l = t.links
    at_, br = node(t, 'ShaderNodeTexCoord'), node(t, 'ShaderNodeUVMap')
    cell = node(t, 'ShaderNodeVectorMath', operation='FLOOR'); frac = node(t, 'ShaderNodeVectorMath', operation='FRACTION'); l.new(br.outputs[0], cell.inputs[0]); l.new(br.outputs[0], frac.inputs[0])
    white = node(t, 'ShaderNodeTexWhiteNoise', noise_dimensions='4D'); white.inputs['W'].default_value = seed; l.new(cell.outputs[0], white.inputs[0])
    sep = node(t, 'ShaderNodeSeparateXYZ'); l.new(frac.outputs[0], sep.inputs[0])
    def inside(o, a, c):
        g, s = node(t, 'ShaderNodeMath', operation='GREATER_THAN'), node(t, 'ShaderNodeMath', operation='LESS_THAN'); g.inputs[1].default_value, s.inputs[1].default_value = a, c
        m = node(t, 'ShaderNodeMath', operation='MULTIPLY'); l.new(o, g.inputs[0]); l.new(o, s.inputs[0]); l.new(g.outputs[0], m.inputs[0]); l.new(s.outputs[0], m.inputs[1]); return m
    a, c = inside(sep.outputs[0], 0.24, 0.76), inside(sep.outputs[1], 0.22, 0.80); pane = node(t, 'ShaderNodeMath', operation='MULTIPLY'); l.new(a.outputs[0], pane.inputs[0]); l.new(c.outputs[0], pane.inputs[1])
    lit = node(t, 'ShaderNodeMath', operation='GREATER_THAN'); lit.inputs[1].default_value = 0.64; l.new(white.outputs['Value'], lit.inputs[0]); on = node(t, 'ShaderNodeMath', operation='MULTIPLY'); l.new(pane.outputs[0], on.inputs[0]); l.new(lit.outputs[0], on.inputs[1])
    much = node(t, 'ShaderNodeMath', operation='MULTIPLY'); much.inputs[1].default_value = 0.8; l.new(on.outputs[0], much.inputs[0]); l.new(much.outputs[0], b.inputs['Emission Strength']); b.inputs['Emission Color'].default_value = (*warm, 1)
    mix_ = node(t, 'ShaderNodeMix', data_type='RGBA'); mix_.inputs['A'].default_value = (*kit.rgb(wall), 1); mix_.inputs['B'].default_value = (0.01, 0.012, 0.02, 1); l.new(pane.outputs[0], mix_.inputs['Factor']); l.new(mix_.outputs['Result'], b.inputs['Base Color'])
    v = [(x, y, 0), (x + w, y, 0), (x + w, y + d, 0), (x, y + d, 0)]; v += [(p, q, h) for p, q, _ in v]
    o = solid(v, [(0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7), (4, 5, 6, 7)], mt)
    uv = o.data.uv_layers.new(name='UVMap').data
    for f in o.data.polygons:
        n = f.normal
        for i in f.loop_indices:
            c_ = o.data.vertices[o.data.loops[i].vertex_index].co
            uv[i].uv = ((c_.x if abs(n.y) > 0.5 else c_.y) / 2.5 + 50, c_.z / 3.2 + 0.02) if abs(n.z) < 0.5 else (0, 0)
    return o


def neon(text, size, m, col, power):
    p = Piece(text); words(p, text, size, m, 'Plain', '#ffffff', deep=0.06, fine=4)
    obs = p.objects(show=True)[1]; mt = plain(text, '#000000'); b = mt.node_tree.nodes['Principled BSDF']; b.inputs['Emission Color'].default_value = (*col, 1); b.inputs['Emission Strength'].default_value = power
    for o in obs: o.parent = None; o.data.materials.clear(); o.data.materials.append(mt)
    return obs


def light(kind, where, power, col, to=None, size=0.1, spread=None):
    d = bpy.data.lights.new('light', kind); d.energy, d.color = power, col
    if kind == 'AREA': d.size = size
    else: d.shadow_soft_size = size
    if spread: d.spot_size, d.spot_blend = math.radians(spread), 0.4
    o = bpy.data.objects.new('light', d); o.location = where; bpy.context.scene.collection.objects.link(o)
    if to is not None: o.rotation_euler = (Vector(to) - Vector(where)).to_track_quat('-Z', 'Y').to_euler()
    return o


def head(obs, m, side):
    """The middle of a car's headlight."""
    v = [m.inverted() @ (o.matrix_world @ o.data.vertices[i].co) for o in obs for f in o.data.polygons if o.data.materials and o.data.materials[f.material_index].name == 'Head' for i in f.vertices]
    v = [p for p in v if p.x * side > 0 and p.y < 0]
    return m @ (sum(v, Vector()) / len(v))


def draw(size=900, samples=56, out=OUT, only=None):
    kit.clear()
    sc = bpy.context.scene
    back = street(); walls = ('#6d3a30', '#50525e', '#7a6048', '#3f4a5c', '#6a4440', '#59606a')
    amber, cool = (1.0, 0.52, 0.18), (0.55, 0.75, 1.0)
    for n, (s, y, d, h) in enumerate(((-1, -4, 15, 17), (-1, 13, 14, 24), (-1, 30, 18, 14), (-1, 50, 20, 30), (-1, 72, 30, 20), (1, -3, 14, 21), (1, 13, 16, 13), (1, 31, 14, 26), (1, 47, 24, 18), (1, 73, 30, 34))):
        back.append(house(-24 if s < 0 else 11.5, y, 12.5, d, h, walls[n % 6], cool if n % 3 == 2 else amber, n * 3.7))
    for n in range(7): back.append(house(-34 + n * 10, 118 + 5 * (n % 3), 8.6, 9, 24 + 13 * chance(n, 4), walls[n % 6], amber if n % 2 else cool, n + 0.4))
    side = lambda s, y, z: Matrix.Translation((s * 11.35, y, z)) @ kit.turn(0, 0, s * -78)
    back += neon('BANK', 2.5, side(-1, 15.5, 5.6), (1.0, 0.33, 0.04), 2.2) + neon('CASINO', 2.2, side(1, 17.0, 6.0), (1.0, 0.02, 0.25), 2.6) + neon('HOTEL', 2.4, side(-1, 33, 9.0), (0.02, 0.6, 1.0), 2.4) + neon('BAR', 2.4, side(1, 35, 7.0), (0.05, 1.0, 0.15), 2.0)
    lamp = plain('lamp', '#ffb867', 0, 0.5, 14)
    pole = plain('pole', '#17191e', 0.5, 0.4)
    for s in (-1, 1):
        for y in (4, 22, 40, 58, 76):
            bpy.ops.mesh.primitive_cylinder_add(radius=0.08, depth=7, location=(s * 8.4, y, 3.5)); o = bpy.context.object; o.data.materials.append(pole); back.append(o)
            bpy.ops.mesh.primitive_cube_add(size=1, location=(s * 7.3, y, 7.0)); o = bpy.context.object; o.scale = (2.0, 0.24, 0.12); o.data.materials.append(pole); back.append(o)
            bpy.ops.mesh.primitive_cube_add(size=1, location=(s * 6.6, y, 6.9)); o = bpy.context.object; o.scale = (0.7, 0.26, 0.10); o.data.materials.append(lamp); back.append(o)
            light('POINT', (s * 6.6, y, 6.5), 300, (1.0, 0.56, 0.24), size=0.3)
    # A low warm haze at the end of the street, and dark above.
    w = sc.world = bpy.data.worlds.new('night'); w.use_nodes = True; t = w.node_tree; way, sep, ramp = node(t, 'ShaderNodeTexCoord'), node(t, 'ShaderNodeSeparateXYZ'), node(t, 'ShaderNodeValToRGB')
    e = ramp.color_ramp.elements; e[0].position, e[0].color = 0.0, (0.30, 0.11, 0.16, 1); e[1].position, e[1].color = 0.75, (0.012, 0.014, 0.045, 1); x = e.new(0.28); x.color = (0.075, 0.035, 0.110, 1)
    bg = t.nodes['Background']; bg.name = 'Sky'; t.links.new(way.outputs['Generated'], sep.inputs[0]); t.links.new(sep.outputs['Z'], ramp.inputs[0]); t.links.new(ramp.outputs[0], bg.inputs[0])

    them = car(cars.police(), lambda: cars.wheel('Wheel', cars.SALOON, cars.SALOON_WHEELS, 0.34), POLICE)
    for x, col in ((-0.42, '#ff1408'), (0.42, '#1240ff')):  # the siren
        bpy.ops.mesh.primitive_cube_add(size=1); o = bpy.context.object; o.matrix_world = POLICE @ Matrix.Translation((x, 0.10, 1.60)) @ Matrix.Diagonal((0.60, 0.34, 0.15, 1)); o.data.materials.append(plain(col, col, 0, 0.3, 1.0)); them.append(o)
    me = car(cars.robber(), cars.racing_wheel, ROBBER, 'Robber')
    bpy.data.materials['Team'].node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 2.2
    bpy.data.materials['Head'].node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = 7
    on = lambda m, x, y, z: m @ Vector((x, y, z))
    light('POINT', on(POLICE, -0.5, 0.1, 2.0), 900, RED, size=0.15); light('POINT', on(POLICE, 0.5, 0.1, 2.0), 1100, BLUE, size=0.15)
    for m in (ROBBER, POLICE):
        for s in (-1, 1): light('SPOT', on(m, s * 0.72, -2.45, 0.6), 260, (1.0, 0.92, 0.78), on(m, s * 0.8, -12, -0.4), 0.05, 60)
    light('AREA', (4.5, -8.5, 4.5), 340, (0.45, 0.60, 1.0), (1.0, -1.5, 0.6), 3.0); light('AREA', (-6.5, -5.0, 3.0), 260, (1.0, 0.45, 0.25), (0.2, -1.0, 0.6), 2.0)

    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam)
    bpy.context.view_layer.update()
    cam.location, cam.data.angle, cam.data.clip_end = EYE, math.radians(WIDE), 400; cam.rotation_euler = ((TO - EYE).to_track_quat('-Z', 'Y').to_matrix() @ kit.turn(0, 0, 5).to_3x3()).to_euler()
    bpy.context.view_layer.update(); sc.render.resolution_x = sc.render.resolution_y = size
    from bpy_extras.object_utils import world_to_camera_view
    for name, at_ in (('robber left', head(me, ROBBER, 1)), ('robber right', head(me, ROBBER, -1)), ('police left', head(them, POLICE, 1)), ('police right', head(them, POLICE, -1)), ('red', on(POLICE, -0.42, 0.1, 1.6)), ('blue', on(POLICE, 0.42, 0.1, 1.6)), ('pipe', on(ROBBER, 0, 2.4, 0.4)), ('end', Vector((0, 110, 2)))):
        q = world_to_camera_view(sc, cam, at_); print(f'{name} at {(q.x - 0.5) * 330:.0f}, {(0.5 - q.y) * 330:.0f}', flush=True)
    sc.view_settings.look = 'AgX - Medium High Contrast'
    layers = [back, them, me]
    for i in range(3) if only is None else [only]:
        for j, k in enumerate(layers):
            for o in k: o.visible_camera = j == i
        sc.render.film_transparent = i > 0; sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples, exposure=0.5)


if __name__ == '__main__':
    one = [int(a) for a in sys.argv[1:] if a.isdigit()]
    draw(**(dict(size=420, samples=12, out=WORK) if 'draft' in sys.argv else {}), only=one[0] if one else None)
