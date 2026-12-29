"""Who and what is in the pictures: the game's own kids, blades, beasts and hall, each as a mesh with one colour per corner.

Blender's axes: x right, y away, z up. A colour's alpha is how much that spot glows by itself.
"""
import json, math, os, sys
sys.dont_write_bytecode = True
HERE = os.path.dirname(os.path.abspath(__file__)); ART = os.path.join(HERE, '..', '..', 'Art'); RES = os.path.join(HERE, '..', '..', 'Assets', 'Resources')
W = os.environ.get('OUT', os.path.join(HERE, 'work')); os.makedirs(W, exist_ok=True); os.environ.setdefault('RIPCORD_WORK', W)
sys.path += [os.path.join(ART, 'Ripcord'), os.path.join(ART, 'Den')]
import bpy, bmesh
import numpy as np
from mathutils import Matrix, Quaternion, Vector
V = Vector
rgb = lambda h: h if isinstance(h, tuple) else tuple(int(h.lstrip('#')[i:i + 2], 16) / 255 for i in (0, 2, 4))
lin = lambda c: tuple(v / 12.92 if v < .04045 else ((v + .055) / 1.055) ** 2.4 for v in c)
turn = lambda x=0, y=0, z=0: Matrix.Rotation(math.radians(z), 4, 'Z') @ Matrix.Rotation(math.radians(y), 4, 'Y') @ Matrix.Rotation(math.radians(x), 4, 'X')
move = Matrix.Translation
RED, BLUE = '#ff5c52', '#479eff'
count = [0]


def new():
    bpy.ops.wm.read_factory_settings(use_empty=True); count[0] = 0
    return bpy.context.scene


def material(smooth=.4, metal=0.0, glow=3.0, rim=None):
    """Its colour comes from the corners. What scene.py needs to draw it in another style goes out as well (AOVs)."""
    key = f'm{smooth}{metal}{glow}{rim}'; m = bpy.data.materials.get(key)
    if m: return m
    m = bpy.data.materials.new(key); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; b = n['Principled BSDF']
    c = n.new('ShaderNodeVertexColor'); c.layer_name = 'C'; l.new(c.outputs[0], b.inputs['Base Color']); b.inputs['Roughness'].default_value, b.inputs['Metallic'].default_value = 1 - smooth, metal
    k = n.new('ShaderNodeMath'); k.operation = 'MULTIPLY'; k.inputs[1].default_value = glow; l.new(c.outputs['Alpha'], k.inputs[0]); strength = k.outputs[0]; l.new(c.outputs[0], b.inputs['Emission Color'])
    if rim:  # a beast shines round its edge, in its own colour
        w = n.new('ShaderNodeLayerWeight'); w.inputs[0].default_value = .35; p = n.new('ShaderNodeMath'); p.operation = 'POWER'; p.inputs[1].default_value = 2; l.new(w.outputs['Facing'], p.inputs[0])
        x = n.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.inputs['B'].default_value = (*lin(rgb(rim)), 1); l.new(p.outputs[0], x.inputs['Factor']); l.new(c.outputs[0], x.inputs['A']); l.new(x.outputs['Result'], b.inputs['Emission Color'])
        a = n.new('ShaderNodeMath'); a.operation = 'MULTIPLY_ADD'; a.inputs[1].default_value = .9; l.new(p.outputs[0], a.inputs[0]); q = n.new('ShaderNodeMath'); q.operation = 'ADD'; q.inputs[1].default_value = .30; l.new(k.outputs[0], q.inputs[0]); l.new(q.outputs[0], a.inputs[2]); strength = a.outputs[0]
    l.new(strength, b.inputs['Emission Strength'])
    for name, src in (('alb', c.outputs[0]), ('own', c.outputs['Alpha'])):
        o = n.new('ShaderNodeOutputAOV'); o.aov_name = name; l.new(src, o.inputs['Color'])
    return m


def mesh(v, faces, col, m=Matrix(), mat=None, smooth=False, ident=None, glow=0.0, corner=None, name='x'):
    """col: one colour (linear) for all, or one for each face. corner: colour and glow of every corner instead."""
    me = bpy.data.meshes.new(name); me.from_pydata([tuple(p) for p in v], [], [tuple(int(i) for i in f) for f in faces]) if not isinstance(faces, np.ndarray) else fast(me, np.asarray(v), faces)
    a = me.color_attributes.new('C', 'FLOAT_COLOR', 'CORNER'); n = len(me.loops)
    if corner is None:
        c = np.asarray(col, np.float32)
        if c.ndim == 1: corner = np.tile([*c, glow], (n, 1))
        else:
            size = np.empty(len(me.polygons), int); me.polygons.foreach_get('loop_total', size); corner = np.repeat(np.concatenate([c, np.full((len(c), 1), glow)], 1), size, 0)
    a.data.foreach_set('color', np.asarray(corner, np.float32).ravel())
    me.polygons.foreach_set('use_smooth', np.full(len(me.polygons), smooth))
    return obj(me, m, mat, ident, name)


def fast(me, v, f):
    k = f.shape[1]; me.vertices.add(len(v)); me.vertices.foreach_set('co', v.astype(np.float32).ravel()); me.loops.add(f.size); me.loops.foreach_set('vertex_index', f.ravel().astype(np.int32)); me.polygons.add(len(f)); me.polygons.foreach_set('loop_start', np.arange(0, f.size, k, dtype=np.int32)); me.update(calc_edges=True)


def obj(me, m=Matrix(), mat=None, ident=None, name='x'):
    """ident: things with the same number get no line between them."""
    if ident is None: count[0] += 1; ident = count[0]
    me.materials.clear(); me.materials.append(mat or material()); o = bpy.data.objects.new(name, me); o.matrix_world = m; o.pass_index = ident; bpy.context.scene.collection.objects.link(o)
    return o


stock = {}
def fbx(path):
    """[(name, mesh, where it lies)]"""
    if path not in stock:
        old = set(bpy.data.objects); own = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'models', os.path.basename(path) + '.fbx'); bpy.ops.import_scene.fbx(filepath=own if os.path.exists(own) else os.path.join(RES, path + '.fbx')); made = [o for o in bpy.data.objects if o not in old]; bpy.context.view_layer.update()
        stock[path] = [(o.name.split('.')[0], o.data, o.matrix_world.copy()) for o in made if o.type == 'MESH']
        for o in made: bpy.data.objects.remove(o)
    return stock[path]


def corners(me):
    c = me.color_attributes[0]; a = np.empty(len(c.data) * 4, np.float32); c.data.foreach_get('color_srgb', a); a = a.reshape(-1, 4)
    if c.domain == 'POINT': i = np.empty(len(me.loops), int); me.loops.foreach_get('vertex_index', i); a = a[i]
    return a


def coloured(me, a, glow):
    me = me.copy(); c = me.color_attributes.new('C', 'FLOAT_COLOR', 'CORNER'); a = np.clip(a, 0, None); rgb_ = np.where(a < .04045, a / 12.92, ((a + .055) / 1.055) ** 2.4); c.data.foreach_set('color', np.concatenate([rgb_, np.broadcast_to(np.reshape(glow, (-1, 1)), (len(a), 1))], 1).astype(np.float32).ravel())
    return me


LOOKS = {'Metal': (.78, 1.0, 0), 'Plastic': (.72, 0, 0), 'Rubber': (.3, 0, 0), 'Glow': (.5, 0, 1), 'Deck': (.55, .3, 0), 'Floor': (.7, .2, 0), 'Crowd': (.2, 0, 0)}
def model(path, m, tint='#ffffff', skip=(), ident=None, glow=3.0):
    """One of Ripcord's files. tint: the player's colour, on whatever takes it."""
    out = []
    for name, me, own in fbx('Ripcord/' + path):
        part, s = name.rsplit('_', 1)
        if s in skip or part in skip or s not in LOOKS: continue
        a = corners(me); t = np.array(rgb(tint)); c = a[:, :3] * (1 + a[:, 3:] * (t - 1)) if s != 'Crowd' else a[:, :3]
        smooth, metal, shines = LOOKS[s]; o = obj(coloured(me, c, shines), m @ own, material(smooth, metal, glow), ident, name); out.append(o)
    return out


def blade(at, who, layer, ring='Iron', tip='Flat', lean=(0, 0), spin=20, size=1.0):
    m = move(V(at)) @ turn(lean[0], lean[1]) @ turn(0, 0, spin) @ Matrix.Scale(size, 4); count[0] += 1; i = count[0]
    return [o for p in (layer, ring, tip) for o in model(p, m, (RED, BLUE)[who], ('Blur',), i)]


SHINE = {'Phoenix': '#ff9a2e', 'Wyvern': '#35ffd0', 'Tortoise': '#a8ff5a', 'Stag': '#b8ffe0', 'Mammoth': '#8fd8ff', 'Octopus': '#d07bff'}
def bake(name, t):
    """Sculpts a beast at one moment of its movement (a minute), and keeps it."""
    f = os.path.join(W, f'{name}-{t:g}.npz')
    if os.path.exists(f): return f
    import base, beasts
    base.kit.clear(); ob = beasts.make(name); beasts.posed(ob, t); me = ob.data; me.calc_loop_triangles(); v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); q = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', q); i = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', i)
    np.savez_compressed(f, v=v.reshape(-1, 3), f=i[q].reshape(-1, 3), c=corners(me)[q]); return f


def beast(name, t, m, ident=None):
    """It looks along -y, its lowest spot at 0."""
    d = np.load(os.path.join(W, f'{name}-{t:g}.npz')); a = d['c']; c = np.where(a[:, :3] < .04045, a[:, :3] / 12.92, ((a[:, :3] + .055) / 1.055) ** 2.4)
    return mesh(d['v'], d['f'], None, m, material(.5, 0, 2.2, SHINE[name]), True, ident, corner=np.concatenate([c, a[:, 3:]], 1), name=name)


# ---------------------------------------------------------------- the kids
import bend
B = bend.B
KIDS = (dict(skin='#e3ab7d', hair='#2a1c16', style='Spikes', top='#e0392f', trim='#f7efe0', legs='#3a4663', shoe='#f2eee4', kind='Hoodie'),
        dict(skin='#f2c9a4', hair='#e8b54a', style='Curtains', top='#2f6fd6', trim='#ffd34d', legs='#2c2f3a', shoe='#f2eee4', kind='Jacket'))


def pose(hips=(0, .52, 0), lean=0, yaw=0, tilt=0, head=(0, 0, 0), arms=((-.3, -1, 0), (-.1, -1, .2)) * 2, legs=((-.1, -1, .2), (-.1, -1, -.2)) * 2, mouth='Oh', angry=True, grip=(0, 0), loud=1.7):
    """The game's axes: x right, y up, z ahead. arms, legs: which way each bone points, left upper and lower, then right, seen from the chest and the hips."""
    e = lambda y=0, x=0, z=0: Quaternion((0, 1, 0), math.radians(y)) @ Quaternion((1, 0, 0), math.radians(x)) @ Quaternion((0, 0, 1), math.radians(z))
    down = V((0, -1, 0)); out = {}; row = lambda p, q: [*p, q.x, q.y, q.z, q.w]
    h, qh, qc = V(hips), e(yaw * .4, lean * .4, tilt * .4), e(yaw, lean, tilt); out['Hips'] = row(h, qh); c = h + qh @ V((0, B['waist'], 0)); out['Chest'] = row(c, qc); out['Head'] = row(c + qc @ V((0, B['neck'], 0)), e(*head))
    def bone(d, about, roll=0):
        y = -d.normalized(); z = about - y * about.dot(y); z.normalize(); x = y.cross(z); return Matrix((x, y, z)).transposed().to_quaternion() @ Quaternion((0, 1, 0), math.radians(roll))
    for i, s in enumerate('LR'):
        w = -1 if s == 'L' else 1; a = c + qc @ V((w * B['shoulderout'], B['shoulder'], 0)); u, f = (qc @ V(d).normalized() for d in arms[i * 2:i * 2 + 2]); hint = (f - u * f.dot(u)) if abs(f.dot(u)) < .98 else qc @ V((0, 0, 1))
        el = a + u * B['arm']; wr = el + f * B['fore']; out['Arm' + s] = row(a, bone(u, hint)); out['Fore' + s] = row(el, bone(f, hint)); out['Hand' + s] = row(wr, bone(f, hint, grip[i]))
        a = h + qh @ V((w * B['hipout'], -B['hipdown'], 0)); u, f = (V(d).normalized() for d in legs[i * 2:i * 2 + 2]); k = a + u * B['thigh']; an = k + f * B['shin']
        toe = V((w * .25, 0, 1)); out['Thigh' + s] = row(a, bone(u, toe)); out['Shin' + s] = row(k, bone(f, toe)); flat = max(0, min(1, (an.y - .10) * 6)); out['Foot' + s] = row(an, e(w * 14, flat * 35))
    out['Pad'] = [0, 0, 0, 0, 0, 0, 1]
    return dict(limbs=out, loud=loud if mouth == 'Oh' else 1, mouth=mouth, angry=angry, eyes=1.0)


def kid(who, p, m):
    k = KIDS[who]; flush = tuple(a * b for a, b in zip(rgb(k['skin']), (1, .8, .76))); count[0] += 1; i = count[0]; count[0] += 8
    want = {'Head': ('Head', k['skin'], flush, 0), 'Eyes': ('Head', k['skin'], flush, 0), 'Scowl' if p['angry'] else 'Brows': ('Head', k['hair'], k['skin'] if p['angry'] else k['hair'], 0), 'Hair' + k['style']: ('Head', k['hair'], k['hair'], 1), 'Chest' + k['kind']: ('Chest', k['top'], k['trim'], 2), 'LegsLong': ('Hips', k['legs'], k['legs'], 3), p['mouth']: ('Head', '#ffffff', '#ffffff', 0)}
    for s in 'LR': want.update({'Arm' + k['kind'] + s: ('Arm' + s, k['top'], k['trim'], 2), 'Hand' + s: ('Hand' + s, k['skin'], k['skin'], 5), 'Foot' + s: ('Foot' + s, k['shoe'], k['top'], 6)})
    M = bend.matrices(p['limbs']); out = []
    for file in ('Den/Kid', 'Den/Wear'):
        for name, me, own in fbx(file):
            part = name[:name.rindex('_')]
            if part not in want: continue
            limb, main, second, n = want[part]; x, y, z, qx, qy, qz, qw = p['limbs'][limb]; w = m @ move((-x, -z, y)) @ Quaternion((qw, qx, qz, -qy)).to_matrix().to_4x4()
            if part == 'Eyes': w = w @ move((0, 0, .178))
            if part == p['mouth'] and p.get('loud', 1) != 1: q = sum((own @ v.co for v in me.vertices), V()) / len(me.vertices); w = w @ move(q) @ Matrix.Diagonal((p['loud'], 1, p['loud'] * 1.15, 1)) @ move(-q)
            if bend.bends(me): me, w, own = bend.bent(me, own, M), m, Matrix()
            a = corners(me); f = np.ones((len(a), 3)); f[(a[:, 3] > .25) & (a[:, 3] <= .75)] = rgb(second); f[a[:, 3] > .75] = rgb(main); out.append(obj(coloured(me, a[:, :3] * f, 0), w @ own, material(.3), i + n, 'kid-' + part))
    return out


# ---------------------------------------------------------------- how they stand: the game's axes, x to their right, y up, z ahead
SHOUT = dict(  # what goes with each shout
    attack=dict(hips=(0, .50, .05), lean=22, yaw=-30, head=(4, 2, 0), arms=((-.55, -.75, -.5), (.1, .35, .9), (.55, .28, .85), (.42, .20, .95)), legs=((-.30, -.80, .62), (-.05, -1, -.12), (.30, -.86, -.42), (.12, -.72, -.70))),
    counter=dict(hips=(0, .49, 0), lean=8, yaw=38, tilt=-6, head=(8, 4, -4), arms=((-1, .06, .30), (-.55, .10, .85), (.5, -.55, .10), (-.45, .15, .85)), legs=((-.42, -.80, .42), (-.12, -1, -.10), (.45, -.84, -.24), (.18, -.90, -.36))),
    defend=dict(hips=(0, .46, -.02), lean=4, yaw=0, head=(0, 6, 0), arms=((-.35, -.12, .93), (.72, .62, .32), (.35, -.12, .93), (-.72, .62, .32)), legs=((-.45, -.80, .42), (-.1, -1, -.15), (.45, -.80, .42), (.1, -1, -.15))),
    flee=dict(hips=(0, .51, -.04), lean=-8, yaw=24, head=(-10, 0, 6), arms=((-.8, .35, .35), (-.75, .6, .25), (.72, -.62, .25), (.30, .10, .9)), legs=((-.38, -.84, .38), (-.08, -1, -.1), (.35, -.90, -.22), (.10, -.86, -.46))),
    ready=dict(hips=(0, .52, 0), lean=8, yaw=-14, head=(0, 4, 0), arms=((-.42, -.88, .1), (.1, -.55, .8), (.42, -.88, .1), (-.1, -.40, .9)), legs=((-.28, -.90, .30), (-.05, -1, -.1), (.28, -.92, -.18), (.08, -.90, -.36)), mouth='Grit'))

if __name__ == '__main__':
    print(bake(sys.argv[1], float(sys.argv[2])))
