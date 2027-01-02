"""The menu's picture: somebody jumping for it at the bottom of the shaft, a piece the size of a lorry coming down, and whoever would
like them to stay right there. Four pictures from the same eye (the shaft, the one behind, the piece, the one in front), so that
GameArt.cs can move them by themselves.
python menu.py draft for a quick look (work/), python menu.py for the real thing."""
import importlib.util
from stuff import *
import blocks, diver, runner, shaft

# The figures, lamps and the camera are done the way Dumpster Dive's are.
spec = importlib.util.spec_from_file_location('dump_menu', os.path.join(HERE, '..', 'DumpsterDive', 'menu.py'))
stage = importlib.util.module_from_spec(spec); spec.loader.exec_module(stage)
from bpy_extras.object_utils import world_to_camera_view

RED, BLUE = (0.80, 0.045, 0.03), (0.03, 0.19, 0.72)  # Make.PlayerColors, as paint
RUST = (0.030, 0.012, 0.007, 1)


def painted(objs, color, wear=0.0):
    """The same things in a colour: what the game does with _Tint, and its rust where the paint has gone."""
    done = {}
    for o in objs:
        for s in o.material_slots:
            m = s.material
            if m is None or m.name.split('.')[0] not in ('Paint', 'Stone'):
                continue
            if m.name not in done:
                done[m.name] = c = m.copy(); t = c.node_tree
                b = [n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'][0]; src = b.inputs['Base Color'].links[0].from_socket
                x = stage.node(t, 'ShaderNodeMix', data_type='RGBA', blend_type='MULTIPLY'); x.inputs['Factor'].default_value = 1; x.inputs['B'].default_value = (*color, 1)
                t.links.new(src, x.inputs['A']); out = x.outputs['Result']
                if wear:
                    at_, noise, cut, mix = stage.node(t, 'ShaderNodeNewGeometry'), stage.node(t, 'ShaderNodeTexNoise', Scale=2.6, Detail=9, Roughness=0.62), stage.node(t, 'ShaderNodeMapRange'), stage.node(t, 'ShaderNodeMix', data_type='RGBA')
                    edge = 0.665 - wear * 0.1; cut.inputs['From Min'].default_value, cut.inputs['From Max'].default_value = edge, edge + 0.012; mix.inputs['B'].default_value = RUST
                    t.links.new(at_.outputs['Position'], noise.inputs['Vector']); t.links.new(noise.outputs[0], cut.inputs[0]); t.links.new(cut.outputs[0], mix.inputs['Factor']); t.links.new(out, mix.inputs['A']); out = mix.outputs['Result']
                t.links.new(out, b.inputs['Base Color'])
            s.material = done[m.name]
    return objs


def stripes(objs):
    """The bright strips of the suits: blue in the vertex colours."""
    for m in {s.material for o in objs for s in o.material_slots if s.material and s.material.name.startswith('Suit')}:
        t = m.node_tree; b = [n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'][0]; sep = [n for n in t.nodes if n.type == 'SEPARATE_COLOR'][0]
        cut, mix = stage.node(t, 'ShaderNodeMapRange'), stage.node(t, 'ShaderNodeMix', data_type='RGBA'); cut.inputs['From Min'].default_value, cut.inputs['From Max'].default_value = 0.45, 0.55; mix.inputs['B'].default_value = (0.80, 0.82, 0.85, 1)
        t.links.new(b.inputs['Base Color'].links[0].from_socket, mix.inputs['A']); t.links.new(sep.outputs[2], cut.inputs[0]); t.links.new(cut.outputs[0], mix.inputs['Factor']); t.links.new(mix.outputs['Result'], b.inputs['Base Color'])


def lit(objs, color, bright):
    for o in objs:
        for s in o.material_slots:
            if s.material and s.material.name.startswith('Glow'):
                s.material = stage.bulb(color, bright)
    return objs


def linear(h):
    return tuple(((int(h[i:i + 2], 16) / 255) + 0.055) ** 2.4 / 1.055 ** 2.4 for i in (1, 3, 5))


def piece(kit_, cells, x, y, z, color, look, seed=0):
    """Blocks of a piece: cells counted from its corner, and that corner's place in the pit's metres."""
    made = []
    for i, (a, b, c) in enumerate(cells):
        made += stage.put(kit_[look], x + a * CELL + 1, y + b * CELL + 1, z + c * CELL + 1, 90 * ((seed + i) % 4))
    return painted(made, linear(COLORS[color]), 0.55 if color < 7 else 0)


def draw(size=900, samples=80, out=OUT):
    kit.clear()
    sc = bpy.context.scene
    w = sc.world = bpy.data.worlds.new('day'); w.use_nodes = True
    w.node_tree.nodes['Background'].inputs[0].default_value = (0.50, 0.68, 0.95, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.75
    kit_ = blocks.everything(); parts = shaft.everything()

    back = []
    for side, yaw in ((-8, 0), (8, 180)):
        for i in range(4):
            back += stage.put(parts[(i + (side > 0)) % 3], 0, i * 8, side, yaw)
    for side, yaw in ((-8, 90), (8, -90)):
        for i in range(4):
            back += stage.put(parts[(i + 1 + (side > 0)) % 3], side, i * 8, 0, yaw)
    back += stage.put(parts[3], 0, 0, 0)
    lit(back, (0.30, 0.78, 1.0), 5.0)
    # What lies there already, and what is still a long way up.
    back += piece(kit_, [(0, 0, 0), (1, 0, 0), (2, 0, 0), (2, 1, 0)], 0, 0, 6, 2, 'Cell2') + piece(kit_, [(0, 0, 0), (0, 1, 0), (0, 2, 0), (1, 0, 0)], -8, 0, 6, 0, 'Cell0', 1) + piece(kit_, [(0, 0, 0), (1, 0, 0), (0, 0, 1), (1, 0, 1)], 4, 0, 2, 4, 'Cell1', 2)
    back += piece(kit_, [(0, 0, 0), (1, 0, 0), (1, 0, 1), (2, 0, 1)], -7.5, 15.5, 3, 3, 'Cell0') + piece(kit_, [(0, 0, 0), (0, 1, 0), (0, 2, 0), (0, 3, 0)], 5.0, 17, 5.5, 0, 'Cell0') + piece(kit_, [(0, 0, 0), (1, 0, 0), (0, 1, 0), (1, 1, 0)], -2, 22, 5, 1, 'Cell2')

    p, h = diver.light(runner.body()), diver.light(runner.hands())
    # Behind: on top of a block, with both hands out.
    foe = stage.figure(p, h, hands=((-0.27, 1.42, 0.66), (0.27, 1.36, 0.70)), feet=((-0.20, 0.09, 0.30), (0.22, 0.09, -0.42)), up=(0, 1, 0.24), look=(0, -0.10, 1), hip=0.86, grasp=('HandOpen', 'HandOpen'),
                       elbows=((-1, -0.7, 0), (1, -0.7, 0)), fingers=(((0, 1, 0.35), (-0.2, 0.1, -1)), ((0, 1, 0.35), (0.2, 0.1, -1))))
    behind = painted(stage.put(foe, 1.72, 1.12, -2.85, 222), BLUE) + piece(kit_, [(0, 0, 0), (0, 0, 1), (1, 0, 0)], 0.95, -0.88, -3.5, 5, 'Cell1', 3)
    # The piece itself.
    falling = piece(kit_, [(0, 0, 0), (1, 0, 0), (2, 0, 0), (1, 1, 0)], -3.3, 4.55, -2.9, 6, 'Cell2')
    # In front: jumping for it, at whoever is looking.
    me = stage.figure(p, h, hands=((-0.62, 1.62, 0.42), (0.66, 1.12, -0.30)), feet=((-0.17, 0.62, 0.56), (0.18, 0.12, -0.66)), up=(0.03, 1, 0.30), look=(0.02, -0.30, 1), hip=0.88, grasp=('HandOpen', 'HandFist'),
                      elbows=((-1, -0.3, 0.1), (1, 0.1, -0.7)), knees=(0, 0.25, 1), fingers=(((-0.15, 1, 0.45), (-0.3, 0.2, -1)), ((0.3, -0.4, -0.7), (0.8, 0.6, 0))))
    X, Y, Z = -0.50, 0.92, -4.35
    front = stage.put(me, X, Y, Z, 172, 0, 9)
    for name, x, y, z, a in (('Chunk0', -0.78, 0.55, 0.5, 40), ('Chunk1', 0.62, 0.10, 0.3, 130), ('Chunk2', 0.62, 1.80, 0.9, 220), ('Chunk1', -0.95, 1.55, 1.2, 10)):
        front += painted(stage.put(kit_[name], X + x, Y + y, Z + z, a, a * 1.7, a * 0.6, 0.36), (0.42, 0.43, 0.45))
    for o, c in ((behind, BLUE), (front, RED)):
        stage.painted(o, c)
        stripes(o)

    stage.lamp('SUN', (0, 0, 0), 5.0, (1.0, 0.93, 0.80), (0.30, -1, 0.42), 0.03)
    stage.lamp('AREA', (-3.5, 2.2, -7.4), 260, (1.0, 0.72, 0.45), (0, 2.8, -1.5), 2.2)
    stage.lamp('AREA', (6.5, 6.0, -3.0), 420, (0.45, 0.75, 1.0), (0, 3.0, -1.5), 3.0)
    cam = stage.camera((0.10, 1.00, -6.6), (-0.12, 3.85, 0.0), 66)
    bpy.context.view_layer.update()
    for name, at_ in (('strip', (-4, 12, 7.4)), ('strip', (4, 12, 7.4)), ('under the piece', (-0.5, 4.35, -1.9)), ('the hands behind', (1.7, 2.8, -2.8))):
        q = world_to_camera_view(sc, cam, G(*at_)); print(f'{name}: {(q.x - 0.5) * 330:.0f}, {(0.5 - q.y) * 330:.0f}', flush=True)
    sc.view_settings.look = 'AgX - Medium High Contrast'
    layers = [back, behind, falling, front]
    for i in range(len(layers)):
        for j, k in enumerate(layers):
            for o in k: o.visible_camera = j == i
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples, (0.50, 0.68, 0.95), 0.85)


if __name__ == '__main__':
    quick = 'draft' in sys.argv
    draw(**(dict(size=420, samples=10, out=WORK) if quick else {}))
    if quick:
        from PIL import Image
        whole = Image.open(os.path.join(WORK, 'Menu0.png')).convert('RGBA')
        for i in range(1, 4): whole.alpha_composite(Image.open(os.path.join(WORK, f'Menu{i}.png')).convert('RGBA'))
        whole.save(os.path.join(WORK, 'menu.png'))
