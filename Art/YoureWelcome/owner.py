"""The owner: Model-Storage's Base Female in gardening clothes, dressed with Hush's tools (../Hush/dress.py). It keeps that model's
own bones; OwnerPose.cs moves them. What its vertices carry is the same as everywhere here, see bench.py."""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('CATS_WORK', os.path.join(HERE, 'work'))
os.environ['HUSH_WORK'] = WORK
sys.dont_write_bytecode = True
sys.path.insert(0, os.path.join(HERE, '..', 'Hush'))
import dress
from dress import *

kit.OUT = OUT = os.path.join(kit.ROOT, 'Assets', 'Resources', 'YoureWelcome')
os.makedirs(OUT, exist_ok=True)

# What each of its colours is, and what CatsSolid.shader takes it for (bench.KINDS).
PLAIN, CLOTH_KIND, SKIN_KIND, FUR_KIND, WOOD_KIND = 0, 5, 6, 7, 3
COLOURS = {0: ('#ffffff', PLAIN), 1: ('#7d9a7a', CLOTH_KIND), 2: ('#4a5a78', CLOTH_KIND), 3: ('#cfc9c0', FUR_KIND), 4: ('#eab798', SKIN_KIND), 5: ('#e6c47e', WOOD_KIND)}
dress.FINE['owner'] = dict(Head=2800, Hair=1700, Hands=1500, Shoes=520, Bottoms=900, eye=260, Coat=3000, Body=240)


def owner():
    f = Figure('Owner', 'F', 'owner')
    f.body(hat=1.70, curl=0.35)
    f.coat(0.86, 0.013, (0.060, 0.052, 0.046), 0.9, voxel=0.013); f.collar(0.045, out=0.022)
    f.line(1.44, 0.98, wide=0.008, colour='#5a5a5a')
    # An apron: bib, skirt, strings, a pocket with things in it.
    cream, red = '#f0e6d2', '#c65a4c'
    f.patch(lambda u, v: ((u - 0.5) * (0.17 + 0.03 * v) * f.k, (1.36 - 0.30 * v) * f.k), 7, 9, 'none', WOOL, cream, 0.008)
    f.patch(lambda u, v: ((u - 0.5) * (0.235 + 0.04 * v) * f.k, (1.07 - 0.20 * v) * f.k), 9, 7, 'none', WOOL, cream, 0.010)
    f.patch(lambda u, v: ((u - 0.5) * 0.265 * f.k, (0.885 - 0.018 * v) * f.k), 9, 1, 'none', WOOL, red, 0.012)
    f.patch(lambda u, v: ((u - 0.5) * 0.12 * f.k, (1.02 - 0.085 * v) * f.k), 4, 3, 'none', WOOL, red, 0.015)
    f.band(1.068, 0.030, red, 'none', WOOL)
    for s in (-1, 1): f.patch(lambda u, v: ((s * (0.062 - 0.018 * v) + (u - 0.5) * 0.022) * f.k, (1.355 + 0.115 * v) * f.k)[0:2], 1, 5, 'none', WOOL, red, 0.009)
    hat(f)
    bun(f)
    f.glasses()
    return f


def hat(f):
    """A straw hat with a wide brim."""
    k = f.k; m = Model('h'); z = f.src.parts['Head']['v'][:, 2].max(); y = 0.016 * k
    m.lathe([(0.108, -0.052), (0.180, -0.070), (0.245, -0.084), (0.248, -0.078), (0.182, -0.060), (0.116, -0.040), (0.112, 0.000), (0.104, 0.036), (0.080, 0.056), (0.0, 0.062)], 'Suit', '#ffffff', seg=34, wave=lambda a, t: 1 + (0.035 * math.sin(a * 3 + 1) if 0.1 < t < 0.5 else 0), rot=(5, 0, 0))
    for b in m.bins.values(): b['v'] = [tuple(Vector(v) * k + Vector((0, y, z - 0.020 * k))) for v in b['v']]
    f.take(m, 'extra', WOOL, '#ffffff', 'Head')
    m = Model('r'); m.lathe([(0.1180, -0.043), (0.1165, -0.012), (0.1100, -0.012), (0.1100, -0.043)], 'Suit', '#c65a4c', seg=34, rot=(5, 0, 0), caps=False)
    for b in m.bins.values(): b['v'] = [tuple(Vector(v) * k + Vector((0, y, z - 0.020 * k))) for v in b['v']]
    f.take(m, 'none', CLOTH, '#c65a4c', 'Head')


def bun(f):
    k = f.k; m = Model('b'); m.blob([((0, 0.120, 1.585), (0.050, 0.042, 0.046)), ((0, 0.095, 1.60), (0.045, 0.04, 0.045))], 'Suit', '#ffffff', voxel=0.010, faces=300)
    for b in m.bins.values(): b['v'] = [tuple(Vector(v) * k) for v in b['v']]
    f.take(m, 'hair', finish(0.3), '#f2f2f2', 'Head')


def ours(ob):
    """From Hush's way of saying what a corner is to this garden's."""
    me = ob.data; ca = me.color_attributes['Col'].data; uv = me.uv_layers['UVMap'].data; kind = me.uv_layers.new(name='Kind').data
    uv = me.uv_layers['UVMap'].data
    for i in range(len(me.loops)):
        c = ca[i].color_srgb; slot = int(uv[i].uv[0]); t, k = COLOURS[slot]; t = rgb(t)
        ca[i].color_srgb = (c[0] * t[0], c[1] * t[1], c[2] * t[2], 1.0)
        kind[i].uv = (k, {PLAIN: 0.3, CLOTH_KIND: 0.05, SKIN_KIND: 0.35, FUR_KIND: 0.2, WOOD_KIND: 0.1}[k]); uv[i].uv = (0.0, 0.0)


if __name__ == '__main__':
    kit.clear()
    rig, ob = owner().finished(); ours(ob); ob.name = 'Owner_Body'
    kit.export('Owner', [rig, ob])
    print(sum(len(p.vertices) - 2 for p in ob.data.polygons), 'triangles,', os.path.getsize(os.path.join(OUT, 'Owner.fbx')) >> 10, 'KB; bones', [b.name for b in rig.data.bones])
    if 'see' in sys.argv:
        m = bpy.data.materials.new('plain'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; c = n.new('ShaderNodeVertexColor'); c.layer_name = 'Col'; b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]; l.new(c.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value = 0.8
        ob.data.materials.clear(); ob.data.materials.append(m)
        kit.picture(os.path.join(WORK, 'owner1.png'), [ob], (480, 720), (0.45, -1, 0.05), 12, far=4.2, lens=70); kit.picture(os.path.join(WORK, 'owner2.png'), [ob], (480, 720), (-0.8, 1, 0.12), 8, far=4.2, lens=70); kit.picture(os.path.join(WORK, 'owner3.png'), [ob], (480, 720), (0.25, -1, -0.45), 10, far=1.3, lens=60, target=(0, 0, 1.45))
