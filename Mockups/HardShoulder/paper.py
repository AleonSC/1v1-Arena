"""The title-sequence look: everything is one of a few sheets of paper, lit or in shade. Three quick renders are put together."""
from kit import *
import numpy as np
from PIL import Image
RED, DARK, INK, CREAM, SAND, GOLD, RUST = '#d9281c', '#9c1712', '#15110f', '#f3e8d0', '#cdb88f', '#f4ab1f', '#a24a24'
TWO = {'skin': (CREAM, GOLD), 'pale': (CREAM, SAND), 'stubble': (SAND, RUST), 'gauze': ('#ffffff', SAND), 'shirt': ('#ffffff', SAND), 'jeans': ('#2a6f97', '#12384f'), 'redshirt': (RED, DARK), 'hair_white': ('#ffffff', SAND), 'suit': (INK, '#060505'), 'eyewhite': ('#ffffff', '#ffffff'), 'lips': (RED, DARK), 'truck': (GOLD, '#b36a12'), 'trailer': (CREAM, SAND), 'trailer_rail': (SAND, INK), 'chrome': (CREAM, INK), 'steel': (CREAM, SAND), 'white': (CREAM, SAND), 'signwhite': ('#ffffff', CREAM), 'yellow': (GOLD, RUST), 'orange': (GOLD, RUST), 'concrete': (SAND, RUST), 'signgreen': (INK, INK), 'red': (RED, DARK), 'vinyl': (DARK, INK), 'dash': ('#2c2320', INK), 'wood': (RUST, INK), 'batwood': (GOLD, RUST), 'gunmetal': ('#3a312d', INK), 'paper': ('#ffffff', CREAM), 'fire': (GOLD, RED), 'tyre': (INK, INK), 'taxi': (GOLD, RUST), 'carwhite': (CREAM, SAND), 'carblue': ('#2a6f97', '#12384f'), 'carred': (DARK, INK), 'cargold': (SAND, RUST)}

def flat(c, k=1):
    n = 'flat' + c
    if n in bpy.data.materials: return bpy.data.materials[n]
    m = bpy.data.materials.new(n); N, L = nodes(m); e = node(N, L, 'ShaderNodeEmission', {0: (*lin(c), 1), 1: k}); L.new(e.outputs[0], N['Material Output'].inputs[0]); return m

def pair(o, name):
    k = o.get('kind', ''); 
    if name.startswith('glow_'): return {'glow_red': (RED, RED), 'glow_screen': (INK, INK), 'glow_blue': (CREAM, CREAM)}.get(name, ('#fff3c4', '#fff3c4'))
    if name.startswith('fire'): return (GOLD, RED) if name.split('_')[1] in '01' else (RED, DARK) if name.split('_')[1] == '2' else (INK, INK)
    if k == 'city': return {0: (DARK, DARK), 1: ('#b81f17', '#b81f17')}[int(abs(o.location.y) > 170 or (o.location.y > 90))]
    if k == 'road': return ('#2a211e', INK)
    if k in ('barrier', 'lamps'): return (SAND, RUST) if name == 'concrete' else (INK, INK)
    if name.startswith('paint_'): name = name[6:]
    return TWO.get(name, (INK, INK))

def passes(name, k):
    TWO['boot'] = (GOLD, RUST)
    if 'stop' in name: TWO.update(glove=('#ffffff', SAND), patent=(CREAM, SAND), rubber=(SAND, SAND))
    s = bpy.context.scene; s.view_settings.view_transform = 'Standard'; keep = {}; objs = [o for o in s.objects if o.type in ('MESH', 'CURVE', 'FONT')]; skip = ('mirror', 'screen', 'crack')
    for o in objs: keep[o.name] = [m.name if m else '' for m in o.data.materials]; o.hide_render = any(m == 'glass' for m in keep[o.name])
    N, L = s.world.node_tree.nodes, s.world.node_tree.links; b = N['Background']; d = Vector((.38, .86, .34)).normalized() if 'stop' not in name else Vector((-.62, .60, .5)).normalized()
    if 'climb' in name: d = Vector((-.55, .62, .55)).normalized()
    disc_dir = Vector((.36, .92, .17)).normalized() if 'attack' not in name else Vector((-.93, .30, .42)).normalized(); g = node(N, L, 'ShaderNodeTexCoord').outputs['Generated']; dot = node(N, L, 'ShaderNodeVectorMath', {0: g, 1: disc_dir}, operation='DOT_PRODUCT').outputs['Value']; r = node(N, L, 'ShaderNodeMath', {0: dot, 1: math.cos(math.radians(13 if 'attack' not in name else 17))}, operation='GREATER_THAN').outputs[0]; c = node(N, L, 'ShaderNodeMix', {0: r, 6: (*lin(RED), 1), 7: (*lin(CREAM), 1)}, data_type='RGBA').outputs[2]; L.new(c, b.inputs[0]); f = lambda t: os.path.join(WORK, f'{name}-{t}.png')
    def swap(which):
        for o in objs:
            for i, m in enumerate(keep[o.name]):
                if m.split('.')[0] in skip: o.data.materials[i] = bpy.data.materials[m]; continue
                o.data.materials[i] = flat(pair(o, m.split('.')[0])[which]) if which < 2 else white
    cy = s.cycles
    for t in (0, 1): swap(t); draw(f('ab'[t]), 1920, 1080, 12, k, 5); 
    white = bpy.data.materials.new('white!'); NN, LL = nodes(white); di = node(NN, LL, 'ShaderNodeBsdfDiffuse', {0: (1, 1, 1, 1)}); LL.new(di.outputs[0], NN['Material Output'].inputs[0]); swap(2); [L.remove(l) for l in list(b.inputs[0].links)]; b.inputs[0].default_value = (0, 0, 0, 1)
    for o in s.objects:
        if o.type == 'LIGHT': o.hide_render = True
        if o.get('kind') in ('city', 'glass'): o.hide_render = True
    lamp('SUN', (0, 0, 0), 4, '#ffffff', -d, angle=.0); draw(f('c'), 1920, 1080, 12, k, 1)
    a, b_, c_ = [np.asarray(Image.open(f(t)).convert('RGB'), float) / 255 for t in 'abc']; m = np.clip((c_.mean(-1) - .38) / .12, 0, 1)[..., None]; Image.fromarray(((a * m + b_ * (1 - m)) * 255 + .5).astype(np.uint8)).save(os.path.join(WORK, name + '.png'))
