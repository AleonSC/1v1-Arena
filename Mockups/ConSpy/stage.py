"""Puts Parts into Blender, and a line-up to look at people: python stage.py lineup out.png"""
import sys, random, math
import numpy as np, bpy
import folk
from folk import *

def lin(c): c = np.clip(np.asarray(c, float), 0, 1); return np.where(c < .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)

def new():
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.world = bpy.data.worlds.new('w'); s.world.use_nodes = True; s.render.engine = 'CYCLES'; s.view_settings.view_transform = 'Standard'; return s

def material(name='all', coat=0.0, rough=None, glow=2.0, clear=False, bevel=0, nometal=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; N = t.nodes; L = t.links; p = N['Principled BSDF']
    c = N.new('ShaderNodeVertexColor'); c.layer_name = 'Col'; k = N.new('ShaderNodeVertexColor'); k.layer_name = 'Mat'; sp = N.new('ShaderNodeSeparateColor'); L.new(k.outputs[0], sp.inputs[0])
    L.new(c.outputs[0], p.inputs['Base Color'])
    if rough is None: L.new(sp.outputs[0], p.inputs['Roughness'])
    else: p.inputs['Roughness'].default_value = rough
    if not nometal: L.new(sp.outputs[1], p.inputs['Metallic'])
    L.new(c.outputs[0], p.inputs['Emission Color']); q = N.new('ShaderNodeMath'); q.operation = 'MULTIPLY'; q.inputs[1].default_value = glow; L.new(sp.outputs[2], q.inputs[0]); L.new(q.outputs[0], p.inputs['Emission Strength'])
    p.inputs['Coat Weight'].default_value = coat; p.inputs['Coat Roughness'].default_value = .08
    if clear: p.inputs['Alpha'].default_value = .3
    if bevel: b = N.new('ShaderNodeBevel'); b.inputs[0].default_value = bevel; b.samples = 4; L.new(b.outputs[0], p.inputs['Normal'])
    m.cycles.emission_sampling = 'NONE'
    return m

def mesh(part, mats, name='m'):
    me = bpy.data.meshes.new(name); n = len(part.f); me.vertices.add(len(part.v)); me.vertices.foreach_set('co', part.v.astype(np.float32).ravel())
    me.loops.add(n * 3); me.loops.foreach_set('vertex_index', part.f.astype(np.int32).ravel()); me.polygons.add(n); me.polygons.foreach_set('loop_start', np.arange(0, n * 3, 3, dtype=np.int32))
    me.update(calc_edges=True); me.polygons.foreach_set('use_smooth', part.s.astype(bool))
    for nm, a in (('Col', lin(part.c)), ('Mat', part.m[:, :3])):
        at = me.color_attributes.new(nm, 'FLOAT_COLOR', 'CORNER'); at.data.foreach_set('color', np.repeat(np.c_[a, np.ones(n)], 3, 0).astype(np.float32).ravel())
    for m in mats: me.materials.append(m)
    me.polygons.foreach_set('material_index', (part.m[:, 3] > .5).astype(np.int32)); me.update(); return me

def put(me, m=None, name='o'):
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    if m is not None: from mathutils import Matrix; o.matrix_world = Matrix(np.asarray(m).tolist())
    return o

if __name__ == '__main__':
    s = new(); mats = [material(), material('clear', clear=True)]; r = random.Random(4); rows = []
    T = list(TARGETS.values())
    def full(t): return {**t['human'], 'wear': t['human']['wear']}
    rows.append([human(t['human'], 'hold' if t['human'].get('hold') else 'hips') for t in T] + [human(*visitor(r)) for _ in range(7)])
    rows.append([human(*visitor(r)) for _ in range(12)])
    rows.append([blocky(t) for t in T] + [blocky(*toy(r)) for _ in range(7)])
    rows.append([blocky(t, big=1.9) for t in T] + [blocky(*toy(r), big=1.9) for _ in range(7)])
    for j, row in enumerate(rows):
        for i, p in enumerate(row): put(mesh(p, mats), move(i * 1.5, 0, -j * 2.75) @ rot('z', 25))
    l = bpy.data.lights.new('s', 'SUN'); l.energy = 3; l.angle = .3; lo = bpy.data.objects.new('s', l); lo.rotation_euler = (.8, .3, 0); s.collection.objects.link(lo)
    s.world.node_tree.nodes['Background'].inputs[0].default_value = (.5, .5, .55, 1)
    cd = bpy.data.cameras.new('c'); cd.type = 'ORTHO'; cd.ortho_scale = 18.5; co = bpy.data.objects.new('c', cd); s.collection.objects.link(co); s.camera = co; co.location = (8.2, -30, -3); co.rotation_euler = (math.pi / 2, 0, 0)
    s.cycles.samples = 12; s.cycles.use_denoising = True; s.render.resolution_x = 1900; s.render.resolution_y = 1180; s.render.filepath = sys.argv[2]; bpy.ops.render.render(write_still=True)
