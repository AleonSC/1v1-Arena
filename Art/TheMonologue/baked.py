"""The lair as the game draws it, from the pictures light.py made: python3 baked.py out.png floor[,x] | stage | all"""
import sys
from base import *
from light import BLEND, MOST


def shaded():
    """Swaps every material for baked light x paint + what it mirrors, as Lair.shader does."""
    pic = {}
    for n in ('Light', 'Gloss'):
        pic[n] = bpy.data.images.load(os.path.join(OUT, n + '.png')); pic[n].colorspace_settings.name = 'Non-Color'
    for m in bpy.data.materials:
        if not m.use_nodes or m.name in ('Glow', 'Sky', 'Screen', 'Pane', 'Water'): continue
        n, l = m.node_tree.nodes, m.node_tree.links
        b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]; out = [x for x in n if x.type == 'OUTPUT_MATERIAL'][0]
        uv = n.new('ShaderNodeUVMap'); uv.uv_map = 'Light'
        def lit(name):
            t = n.new('ShaderNodeTexImage'); t.image = pic[name]; l.new(uv.outputs[0], t.inputs[0])
            sq = n.new('ShaderNodeVectorMath'); sq.operation = 'MULTIPLY'; l.new(t.outputs[0], sq.inputs[0]); l.new(t.outputs[0], sq.inputs[1])
            k = n.new('ShaderNodeVectorMath'); k.operation = 'SCALE'; k.inputs['Scale'].default_value = MOST; l.new(sq.outputs[0], k.inputs[0])
            return k.outputs[0]
        def mul(a, c):
            k = n.new('ShaderNodeVectorMath'); k.operation = 'MULTIPLY'
            for s, v in zip(k.inputs, (a, c)):
                if hasattr(v, 'links'): l.new(v, s)
                else: s.default_value = v
            return k.outputs[0]
        base = b.inputs['Base Color'].links[0].from_socket if b.inputs['Base Color'].links else None
        base = base if base is not None else tuple(b.inputs['Base Color'].default_value)[:3]
        metal = kit.MATERIALS.get(m.name, (0, 0, 0, 0))[3]; smooth = kit.MATERIALS.get(m.name, (0, 0, 0.3, 0))[2]
        k = (1 - metal,) * 3
        d = mul(mul(base, lit('Light')), k)
        g = mul(mul(base, lit('Gloss')), (metal,) * 3) if metal else mul(lit('Gloss'), (0.05 + 0.12 * smooth ** 2,) * 3)
        a = n.new('ShaderNodeVectorMath'); a.operation = 'ADD'; l.new(d, a.inputs[0]); l.new(g, a.inputs[1])
        e = n.new('ShaderNodeEmission'); l.new(a.outputs[0], e.inputs[0]); l.new(e.outputs[0], out.inputs[0])


if __name__ == '__main__':
    import look, traps
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    for o in list(bpy.data.objects):
        if o.name.startswith('Lid'): bpy.data.objects.remove(o)
    shaded()
    f = sys.argv[2]
    if f == 'all': cam = look.eye(-1, 12.5, -52, -1, 12.5, 0, 40)
    elif f == 'stage': cam = look.eye(10.2, 22.2, -6.5, 12.2, 22.4, 1, 48)
    else:
        f, x = float(f.split(',')[0]), float(f.split(',')[1]) if ',' in f else 0
        cam = look.eye(x, f * PITCH + 2.9, -11.5, x, f * PITCH + 1.9, 0, 40)
    kit.render(sys.argv[1], cam, (1280, 720), 4, (0.0, 0.0, 0.0), 0.3)
