"""Models out of Model-Storage and people out of Hush, as plain arrays, dressed up for a convention.

A Part is corners, triangles, and per triangle a colour, how shiny, how metal, how much it glows and how clear it is.
Blender's axes, metres; people stand on z=0 and face -y.
"""
import io, json, math, os, struct, functools, random
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
STORE = os.environ.get('MODEL_STORAGE', os.path.join(HERE, '../../../model-storage'))
HUSH = os.path.join(HERE, '../../Assets/Resources/Hush')
WORK = os.environ.get('CON_WORK', '/tmp/conspy'); os.makedirs(WORK, exist_ok=True)
AX = np.array([[1, 0, 0, 0], [0, 0, -1, 0], [0, 1, 0, 0], [0, 0, 0, 1.]])  # glTF's axes to Blender's


def inflate(p, times=2):
    """Round off a flat-sided model, for things blown up with air or cast in vinyl."""
    key = np.round(p.v, 4); u, inv = np.unique(key, axis=0, return_inverse=True); f = inv.ravel()[p.f]; ok = (f[:, 0] != f[:, 1]) & (f[:, 1] != f[:, 2]) & (f[:, 0] != f[:, 2]); f, c, m = f[ok], p.c[ok], p.m[ok]; v = u
    for _ in range(times):  # Loop's rule, edges with only one side kept
        e = np.sort(np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1); E, ei = np.unique(e, axis=0, return_inverse=True); ei = ei.ravel(); opp = np.concatenate([f[:, 2], f[:, 0], f[:, 1]])
        n = np.bincount(ei, minlength=len(E)); so = np.zeros((len(E), 3)); np.add.at(so, ei, v[opp]); mid = (v[E[:, 0]] + v[E[:, 1]]) / 2
        ev = np.where((n == 2)[:, None], (v[E[:, 0]] + v[E[:, 1]]) * .375 + so * .125, mid)
        deg = np.zeros(len(v)); np.add.at(deg, E.ravel(), 1); sm = np.zeros_like(v); np.add.at(sm, E[:, 0], v[E[:, 1]]); np.add.at(sm, E[:, 1], v[E[:, 0]])
        rim = np.zeros(len(v), bool); rim[E[n != 2].ravel()] = True; b = np.where(deg == 3, 3 / 16, 3 / (8 * np.maximum(deg, 1)))[:, None]; nv = np.where(rim[:, None], v, v * (1 - deg[:, None] * b) + sm * b)
        k = len(f); a, bb, cc = [ei[i * k:(i + 1) * k] + len(v) for i in range(3)]; v = np.concatenate([nv, ev])
        f = np.concatenate([np.stack(x, 1) for x in ((f[:, 0], a, cc), (a, f[:, 1], bb), (cc, bb, f[:, 2]), (a, bb, cc))]); c = np.tile(c, (4, 1)); m = np.tile(m, (4, 1))
    return Part(v, f, c, m, True)


def rgb(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)])
def move(x=0, y=0, z=0): m = np.eye(4); m[:3, 3] = x, y, z; return m
def size(x, y=None, z=None): return np.diag([x, x if y is None else y, x if z is None else z, 1.])
def rot(axis, deg):
    a = math.radians(deg); c, s = math.cos(a), math.sin(a); m = np.eye(4)
    i, j = {'x': (1, 2), 'y': (2, 0), 'z': (0, 1)}[axis]
    m[i, i] = m[j, j] = c; m[i, j] = -s; m[j, i] = s; return m


class Part:
    def __init__(s, v, f, c, m=None, smooth=False):
        s.v = np.asarray(v, float); s.f = np.asarray(f, int); n = len(s.f)
        s.c = np.broadcast_to(np.asarray(c, float), (n, 3)).copy()
        s.m = np.broadcast_to(np.array([.6, 0, 0, 0.]) if m is None else np.asarray(m, float), (n, 4)).copy()  # rough, metal, glow, clear
        s.s = np.broadcast_to(np.asarray(smooth), (n,)).copy()
    def at(s, m):
        p = Part(s.v @ m[:3, :3].T + m[:3, 3], s.f if np.linalg.det(m[:3, :3]) > 0 else s.f[:, ::-1], s.c, s.m, s.s); return p


def join(parts):
    parts = [p for p in parts if p is not None and len(p.f)]
    o = np.cumsum([0] + [len(p.v) for p in parts])
    return Part(np.concatenate([p.v for p in parts]), np.concatenate([p.f + k for p, k in zip(parts, o)]), np.concatenate([p.c for p in parts]), np.concatenate([p.m for p in parts]), np.concatenate([p.s for p in parts]))


@functools.lru_cache(None)
def index(): return json.load(open(os.path.join(STORE, 'catalog.json')))['models']


@functools.lru_cache(None)
def pal():
    d = os.path.join(STORE, 'packs')
    return [np.asarray(Image.open(os.path.join(d, n)).convert('RGBA'), float) / 255 for n in ('palette.png', 'palette_mr.png', 'palette_emissive.png')]


@functools.lru_cache(None)
def glb(name):
    b = open(os.path.join(STORE, 'packs', index()[name]['pack'], name + '.glb'), 'rb').read()
    n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); bin_ = b[28 + n:]
    def acc(i):
        a = j['accessors'][i]; w = j['bufferViews'][a['bufferView']]; o = w.get('byteOffset', 0) + a.get('byteOffset', 0)
        t = {5126: np.float32, 5125: np.uint32, 5123: np.uint16, 5121: np.uint8}[a['componentType']]; k = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}[a['type']]
        r = np.frombuffer(bin_, t, a['count'] * k, o); return r.reshape(-1, k) if k > 1 else r
    P, R, E = pal(); hw = P.shape[0]; meshes = []
    for m in j['meshes']:
        out = []
        for p in m['primitives']:
            v = acc(p['attributes']['POSITION']); f = acc(p['indices']).reshape(-1, 3).astype(int); uv = acc(p['attributes']['TEXCOORD_0'])[f].mean(1)
            x, y = np.clip((uv * hw).astype(int), 0, hw - 1).T
            glass = 'Glass' in j['materials'][p['material']]['name']
            mm = np.stack([R[y, x, 1], R[y, x, 2], E[y, x, :3].max(1), np.full(len(f), float(glass))], 1)
            out.append(Part(v, f, P[y, x, :3], mm))
        meshes.append(join(out))
    anims = {a['name']: [(c['target']['node'], c['target']['path'], acc(a['samplers'][c['sampler']]['input']), acc(a['samplers'][c['sampler']]['output'])) for c in a['channels']] for a in j.get('animations', [])}
    return j['nodes'], meshes, anims


def quat(q):
    x, y, z, w = q / np.linalg.norm(q); m = np.eye(4)
    m[:3, :3] = [[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]
    return m


def frames(name, anim=None, t=0.0, extra=None):
    """Where each node stands, in glTF's axes."""
    nodes, _, anims = glb(name); T = {}
    pose = {i: [np.array(n.get('translation', (0, 0, 0)), float), np.array(n.get('rotation', (0, 0, 0, 1)), float), np.array(n.get('scale', (1, 1, 1)), float)] for i, n in enumerate(nodes)}
    if anim in anims:
        for n, path, ti, val in anims[anim]:
            u = t * ti[-1]; k = min(max(np.searchsorted(ti, u) - 1, 0), len(ti) - 2) if len(ti) > 1 else 0
            if len(ti) == 1: x = val[0].astype(float)
            else:
                a, b = val[k].astype(float), val[k + 1].astype(float); w = (u - ti[k]) / max(ti[k + 1] - ti[k], 1e-6)
                if path == 'rotation' and a @ b < 0: b = -b
                x = a + (b - a) * np.clip(w, 0, 1)
            pose[n][{'translation': 0, 'rotation': 1, 'scale': 2}[path]] = x
    kids = {c for n in nodes for c in n.get('children') or []}
    def go(i, m):
        t_, q, s = pose[i]; e = (extra or {}).get(nodes[i].get('name')); w = m @ move(*t_) @ quat(q)
        if e is not None: w = m @ move(*t_) @ e
        T[i] = w @ size(*s)
        for c in nodes[i].get('children') or []: go(c, T[i])
    for i in range(len(nodes)):
        if i not in kids: go(i, np.eye(4))
    return T


def thing(name, anim=None, t=0.0):
    """A whole model, standing in Blender's axes."""
    T = frames(name, anim, t); nodes, meshes, _ = glb(name)
    return join([meshes[n['mesh']].at(AX @ T[i]) for i, n in enumerate(nodes) if n.get('mesh') is not None])


def raw(name, anim=None, t=0):
    """The same, in glTF's axes, to hang on somebody."""
    return thing(name, anim, t).at(np.linalg.inv(AX))


FACE_OFF = ('hat_cardboard_box', 'hat_robot_head', 'hat_pumpkin', 'hat_shark', 'hat_astronaut', 'hat_motorbike')


def held(item, hand, lean=(8, 20), up=1.0):
    return raw(item).at(np.array(move(*hand)) @ rot('x', lean[0]) @ rot('z', lean[1]) @ size(up))


def blocky(spec, pose=('idle', 0), big=1.0):
    """Somebody from the characters pack, with things put on. big makes the head bigger, for toys."""
    name = spec['pack']; nodes, meshes, _ = glb(name); extra = {}
    if spec.get('hold'): extra['arm_r'] = rot('x', -38) @ rot('z', -8); extra['forearm_r'] = rot('x', -62)
    if spec.get('hold2'): extra['arm_l'] = rot('x', -38) @ rot('z', 8); extra['forearm_l'] = rot('x', -62)
    if spec.get('phone'): extra['arm_r'] = rot('x', -70); extra['forearm_r'] = rot('x', -62)
    if spec.get('arms') == 'up': extra['arm_r'] = rot('z', -140); extra['arm_l'] = rot('z', 140)
    if spec.get('arms') == 'hips': extra['arm_r'] = rot('z', -42); extra['forearm_r'] = rot('z', 85); extra['arm_l'] = rot('z', 42); extra['forearm_l'] = rot('z', -85)
    T = frames(name, *pose, extra); at = {n['name']: T[i] for i, n in enumerate(nodes)}
    k = size(big); out = []
    skip = spec.get('skip', ())
    for i, n in enumerate(nodes):
        if n.get('mesh') is None or n['name'] in skip: continue
        m = meshes[n['mesh']]
        if n['name'] == 'head' and spec.get('bald'):  # keep only the head's own box: hats of the model go
            keep = (m.v[m.f][:, :, 1].max(1) < .335); m = Part(m.v, m.f[keep], m.c[keep], m.m[keep], m.s[keep])
        if spec.get('tint') and n['name'] in spec['tint']: m = Part(m.v, m.f, m.c, m.m, m.s); m.c = m.c.mean(1, keepdims=True) * .4 + rgb(spec['tint'][n['name']]) * .75
        out.append(m.at(T[i] @ (k if n['name'] == 'head' else np.eye(4))))
    for w in spec.get('wear', ()):
        p = index()[w]['pivot']; a = {'back_wings_butterfly': ('flap', .1)}.get(w, (None, 0)); r = raw(w, *a)
        if p in at: out.append(r.at(at[p] @ (k if p == 'head' else size(1.25) if 'wings' in w and big > 1 else np.eye(4))))
        else:
            for s in 'lr':
                if p + '_' + s in at: out.append(r.at(at[p + '_' + s] @ size(1 if s == 'l' else -1, 1, 1)))
    for side, key in (('forearm_r', 'hold'), ('forearm_l', 'hold2')):
        if spec.get(key): h = at[side] @ np.array([0, -.31, .02, 1]); out.append(held(spec[key], h[:3], spec.get('lean', (8, 20)), 1.25 if big > 1 else 1.1))
    if spec.get('phone'): h = at['forearm_r'] @ np.array([0, -.31, .02, 1]); out.append(phone().at(move(*h[:3]) @ rot('x', -10)))
    p = join(out).at(AX)
    if big > 1.4: z = p.v[:, 2]; p.v[:, 2] = np.where(z < .92, z * .62, z - .92 * .38); p.v[:, :2] *= 1.08
    return p


def box(w, h, d, c, m=None):
    v = np.array([(x, y, z) for x in (-w / 2, w / 2) for y in (0, h) for z in (-d / 2, d / 2)]); q = [(0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)]
    return Part(v, [t for a in q for t in ((a[0], a[1], a[2]), (a[0], a[2], a[3]))], rgb(c) if isinstance(c, str) else c, m)


def phone():
    return join([box(.085, .17, .012, '#15151a'), box(.075, .155, .004, '#8fd0ff', (.2, 0, .9, 0)).at(move(0, .007, -.008))])


# ------------------------------------------------------------------ people with human proportions, from Hush

@functools.lru_cache(None)
def hush(name):
    f = os.path.join(WORK, name + '.npz')
    if not os.path.exists(f):
        import bpy
        old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(HUSH, name + '.fbx')); new = [o for o in bpy.data.objects if o not in old]
        o = [x for x in new if x.type == 'MESH'][0]; a = [x for x in new if x.type == 'ARMATURE'][0]; me = o.data; w = np.array(o.matrix_world)
        v = np.array([x.co for x in me.vertices]) @ w[:3, :3].T + w[:3, 3]; me.calc_loop_triangles()
        tri = np.array([t.vertices for t in me.loop_triangles]); lo = np.array([t.loops[0] for t in me.loop_triangles])
        slot = np.array([int(me.uv_layers[-1].data[i].uv[0]) for i in lo]); col = np.array([me.color_attributes['Col'].data[i].color_srgb[:3] for i in lo])
        sm = np.array([me.polygons[t.polygon_index].use_smooth for t in me.loop_triangles])
        names = [b.name for b in a.data.bones]; W = np.zeros((len(v), len(names))); gi = {g.index: names.index(g.name) for g in o.vertex_groups if g.name in names}
        for x in me.vertices:
            for g in x.groups:
                if g.group in gi: W[x.index, gi[g.group]] += g.weight
        W /= np.maximum(W.sum(1, keepdims=True), 1e-6)
        mw = np.array(a.matrix_world); H = np.array([(mw @ np.array([*b.head_local, 1]))[:3] for b in a.data.bones]); par = np.array([names.index(b.parent.name) if b.parent else -1 for b in a.data.bones])
        np.savez(f, v=v, f=tri, slot=slot, col=col, sm=sm, W=W, H=H, par=par, names=np.array(names))
        for x in new: bpy.data.objects.remove(x)
    return dict(np.load(f))


def arms(l, r): return {'UpperArmL': l[0], 'ForearmL': l[1], 'UpperArmR': r[0], 'ForearmR': r[1]}
def R3(*a):
    m = np.eye(3)
    for ax, d in a: m = m @ rot(ax, d)[:3, :3]
    return m
DOWN_L, DOWN_R = R3(('y', 36)), R3(('y', -36))
POSES = {
    'stand': arms((DOWN_L, R3(('x', -8))), (DOWN_R, R3(('x', -12)))),
    'walk0': {**arms((R3(('x', -22), ('y', 37)), R3(('x', -20))), (R3(('x', 22), ('y', -37)), R3(('x', -8)))), 'ThighL': R3(('x', 22)), 'CalfL': R3(('x', 12)), 'ThighR': R3(('x', -24)), 'CalfR': R3(('x', 6))},
    'walk1': {**arms((R3(('x', 22), ('y', 37)), R3(('x', -8))), (R3(('x', -22), ('y', -37)), R3(('x', -20)))), 'ThighR': R3(('x', 22)), 'CalfR': R3(('x', 12)), 'ThighL': R3(('x', -24)), 'CalfL': R3(('x', 6))},
    'phone': {**arms((DOWN_L, R3(('x', -10))), (R3(('x', -62), ('y', -40)), R3(('x', -52), ('z', 14)))), 'Head': R3(('x', 6))},
    'hold': arms((DOWN_L, R3(('x', -14))), (R3(('x', -18), ('y', -33)), R3(('x', -72)))),
    'both': arms((R3(('x', -18), ('y', 33)), R3(('x', -72))), (R3(('x', -18), ('y', -33)), R3(('x', -72)))),
    'up': arms((R3(('y', -88)), R3(('y', -20))), (R3(('y', 88)), R3(('y', 20)))),
    'hips': arms((R3(('y', 12)), R3(('y', 95))), (R3(('y', -12)), R3(('y', -95)))),
    'wave': arms((DOWN_L, R3(('x', -8))), (R3(('y', 50)), R3(('y', 40)))),
}


def human(spec, pose='stand', head=1.0):
    """Somebody with Hush's body in this spec's colours, with things from the wearables pack put on."""
    d = hush(spec['base']); names = list(d['names']); H, par = d['H'], d['par']; P = POSES[pose]
    G = []
    for i, n in enumerate(names):
        p = G[par[i]] if par[i] >= 0 else np.eye(4)
        r = np.eye(4); r[:3, :3] = P.get(n, np.eye(3)); G.append(p @ move(*H[i]) @ r @ (size(head) if n == 'Head' else np.eye(4)) @ move(*-H[i]))
    G = np.array(G); at = dict(zip(names, G)); J = dict(zip(names, H))
    v = np.einsum('vb,bij,vj->vi', d['W'], G, np.c_[d['v'], np.ones(len(d['v']))])[:, :3]; v[:, 2] -= v[:, 2].min()
    tab = np.ones((6, 3))
    for i, k in enumerate(('coat', 'legs', 'hair', 'skin', 'extra')): tab[i + 1] = rgb(spec[k])
    rough = np.array([.45, .8, .85, .5, .5, .7])[d['slot']]
    keep = np.ones(len(d['f']), bool)
    if spec.get('nohair'): keep = d['slot'] != 3
    f = d['f'][keep]; body = Part(v, f, (d['col'] * tab[d['slot']])[keep], np.stack([rough, 0 * rough, 0 * rough, 0 * rough], 1)[keep], d['sm'][keep])
    out = [body]; tall = J['Head'][2] / 1.56
    where = {  # the pack's own nodes stand here on this body: joint, bone, scale
        'head': ('Head', move(0, 0, -.045) @ size(.80 * tall, .86 * tall, .86 * tall)), 'torso': ('Chest', move(0, .01, .975 * tall - J['Chest'][2]) @ size(.80 * tall, .92 * tall, .97 * tall)), 'hips': ('Hips', move(0, 0, -.06) @ size(.98))}
    dz = 0 if True else 0
    for w in spec.get('wear', ()):
        p = index()[w]['pivot']; r = raw(w, *{'back_wings_butterfly': ('flap', .1)}.get(w, (None, 0))).at(AX)
        if p in where:
            b, m = where[p]; s = spec.get('fit', {}).get(w, 1.0); out.append(r.at(at[b] @ move(*J[b]) @ m @ size(s)))
        elif p == 'arm':
            for s, k in (('L', 1), ('R', -1)): b = 'UpperArm' + s; out.append(r.at(at[b] @ move(*J[b]) @ rot('y', -36 * k) @ size(.85 * k, .85, .85)))
        elif p == 'forearm':
            for s, k in (('L', 1), ('R', -1)): b = 'Forearm' + s; out.append(r.at(at[b] @ move(*J[b]) @ rot('y', -45 * k) @ size(.8 * k, .8, .8)))
        elif p == 'shin':
            for s, k in (('L', 1), ('R', -1)): b = 'Calf' + s; out.append(r.at(at[b] @ move(*J[b]) @ size(1.02 * k, 1.02, 1.02)))
    for b, key in (('HandR', 'hold'), ('HandL', 'hold2')):
        if spec.get(key):
            h = at[b] @ np.array([*(J[b] + np.array([.09 * (1 if b[-1] == 'L' else -1), 0, -.09])), 1]); out.append(held(spec[key], (h[0], h[2], -h[1]), spec.get('lean', (8, 20)), 1.1).at(AX))
    if pose == 'phone': h = at['HandR'] @ np.array([*(J['HandR'] + np.array([-.08, 0, -.08])), 1]); out.append(phone().at(AX).at(move(0, 0, 0)).at(move(h[0], h[1], h[2])))
    p = join(out); lo = p.v[:, 2].min(); return p


# ------------------------------------------------------------------ who comes to a convention

SKIN = ['#f0c4a0', '#e2ab84', '#c98d62', '#a56b43', '#7a4a2c', '#5a3520']
HAIR = ['#1a1412', '#2c1d14', '#4a2d1a', '#7a4a24', '#c59a52', '#8c8c8c', '#ff5fa8', '#3f7be0', '#7b3fd0', '#28b48a', '#d8412c']
CLOTH = ['#1c1c22', '#1a1a1e', '#33343c', '#26262b', '#3d4654', '#6d6f75', '#2b2f3a', '#24324f', '#8c1f2a', '#c23a2e', '#d77f2a', '#e0b83c', '#3b7a4a', '#2d7f8a', '#3b62b8', '#6b3f9a', '#c85a94', '#e8e4da', '#9a9a9a', '#5c4632', '#2c2c2c', '#111114', '#17171c']
LEGS = ['#1b1d26', '#24304a', '#34466b', '#4c4c52', '#6a5a44', '#17171b', '#8a8272']

# The five on the list. Each is two costumes in one; the crowd has plenty of people in only one of them.
TARGETS = {
    'moth': dict(name='Butterfly Viking', pack='hero_viking', wear=['back_wings_butterfly', 'belt_tutu'], hold='battleaxe_gold',
                 human=dict(base='Puffer', coat='#6b4324', legs='#4a3420', hair='#c98a34', skin='#e9b893', extra='#3a2a1a', nohair=True, wear=['hair_braids_blond', 'hat_viking', 'face_beard_full', 'shoulder_fur', 'back_wings_butterfly', 'belt_tutu', 'shoe_boot_fur'], hold='battleaxe_gold')),
    'shark': dict(name='Shark Astronaut', pack='worker_astronaut', skip=('head',), head='npc_man_casual', wear=['hat_shark', 'back_oxygen_tank', 'belt_swim_ring'], arms='hips',
                  human=dict(base='Puffer', coat='#ecebe6', legs='#e4e2dc', hair='#2c1d14', skin='#c98d62', extra='#d9d9d9', nohair=True, wear=['hat_shark', 'back_oxygen_tank', 'belt_swim_ring', 'shoulder_scifi', 'shoe_boot_ski'])),
    'box': dict(name='Cardboard Knight', pack='hero_knight', bald=True, wear=['hat_cardboard_box', 'back_cape_red'], hold='greatsword_gold',
                human=dict(base='Suit', coat='#8d939c', legs='#5f656e', hair='#2c1d14', skin='#e2ab84', extra='#444a52', nohair=True, wear=['hat_cardboard_box', 'top_breastplate_iron', 'shoulder_iron', 'back_cape_red', 'hand_gauntlet', 'shoe_boot_iron'], hold='greatsword_gold')),
    'pumpkin': dict(name='Pumpkin Queen', pack='hero_queen', bald=True, wear=['hat_pumpkin'], hold='staff_nature',
                    human=dict(base='Lady', coat='#6a2f9c', legs='#3a1a58', hair='#1a1412', skin='#a56b43', extra='#e8b23a', nohair=True, wear=['hat_pumpkin', 'back_cape_royal', 'top_collar_ruff'], hold='staff_nature')),
    'mushroom': dict(name='Mushroom Samurai', pack='hero_samurai', bald=True, wear=['hat_mushroom', 'back_katanas'], hold='katana_red',
                     human=dict(base='Overcoat', coat='#9c1f28', legs='#26262c', hair='#1a1412', skin='#e2ab84', extra='#e0b040', nohair=True, wear=['hair_short_black', 'hat_mushroom', 'top_breastplate_leather', 'shoulder_gold', 'back_katanas', 'belt_ninja', 'hand_gauntlet'], hold='katana_red')),
}
HATS = 'antlers bandana bowler bunny_ears captain cat_ears chef cowboy crown_gold crown_silver devil_horns fedora fez flower_crown halo headband jester motorbike party pumpkin propeller robot_head sailor shark sombrero spartan straw tiara top_hat tricorn unicorn_horn viking witch wizard mushroom astronaut'.split()
CAPS = 'cap_black cap_blue cap_green cap_red cap_white beanie_blue beanie_gray beanie_red beret'.split()
BACK = 'cape_black cape_blue cape_red cape_royal greatsword jetpack katanas shield turtle_shell wings_angel wings_bat wings_butterfly wings_dragon wings_fairy wings_mech oxygen_tank'.split()
FACE = 'eyepatch glasses_heart glasses_star goggles mask_bandit mask_hero mask_masquerade mask_ninja mask_skull visor_scifi mask_gas beard_long moustache_curly'.split()
SHOULDER = 'fur gold iron scifi spike'.split()
HOLD = 'greatsword_steel greatsword_obsidian battleaxe_iron katana_glow halberd_steel scythe staff_arcane staff_fire staff_ice staff_holy spear_gold trident_gold sword_gold sword_cobalt warhammer_steel mace_gold bow_elven'.split()
BELT = 'grass_skirt kilt tutu ninja champion utility'.split()
HERO = [n for n in 'hero_angel hero_archer hero_cowboy hero_demon hero_dwarf hero_elf hero_king hero_knight hero_knight_dark hero_knight_gold hero_monk hero_ninja hero_pirate hero_pirate_mate hero_princess hero_queen hero_rogue hero_samurai hero_sheriff hero_superhero hero_viking hero_villain hero_witch hero_wizard monster_alien monster_alien_soldier monster_goblin monster_mummy monster_orc monster_scarecrow monster_vampire monster_werewolf monster_zombie skeleton_plain worker_astronaut worker_clown worker_racer worker_santa worker_scientist worker_firefighter'.split()]
NPC = 'npc_kid_boy npc_kid_girl npc_man_big npc_man_casual npc_man_hoodie npc_man_old npc_man_punk npc_student npc_student_boy npc_woman_casual npc_woman_dress npc_woman_old npc_woman_sporty npc_woman_winter npc_man_beach worker_doctor'.split()
WIGS = 'afro bob braids curly long mohawk pony spiky bun short'.split()


def visitor(r):
    """One made-up person for the crowd: about a third in costume."""
    c = r.choice; dress = r.random() < .34; wear = []
    s = dict(base=c(['Hoodie', 'Denim', 'Hoodie', 'Denim', 'Puffer', 'Suit', 'Lady', 'Beret', 'Overcoat'] if not dress else ['Overcoat', 'Suit', 'Lady', 'Hoodie', 'Puffer', 'Denim']), coat=c(CLOTH), legs=c(LEGS), hair=c(HAIR[:6]), skin=c(SKIN), extra=c(CLOTH))
    pose = c(['stand', 'walk0', 'walk1', 'walk0', 'walk1', 'phone', 'stand', 'hips'])
    if dress:
        s['coat'] = c(CLOTH + ['#f2c230', '#e23a3a', '#35b56a', '#3aa6e0', '#f07ab8', '#8a4fe0', '#f0f0ea'] * 2); s['legs'] = c(LEGS + [s['coat']] * 4)
        h = c(HATS); s['nohair'] = True
        if 'hat_' + h not in FACE_OFF: wear.append(f"hair_{c(WIGS[:6] + ['pony', 'short'])}_{c(['black', 'blond', 'blue', 'brown', 'gray', 'pink', 'red'])}")
        if r.random() < .75: wear.append('hat_' + h)
        if r.random() < .55: wear.append('back_' + c(BACK))
        if r.random() < .3 and 'hat_' + h not in FACE_OFF: wear.append('face_' + c(FACE))
        if r.random() < .35: wear.append('shoulder_' + c(SHOULDER))
        if r.random() < .25: wear.append('belt_' + c(BELT))
        if r.random() < .3: wear.append('top_breastplate_' + c(['gold', 'iron', 'leather']))
        if r.random() < .5: s['hold'] = c(HOLD); s['lean'] = (r.uniform(-10, 25), r.uniform(4, 28)); pose = 'hold'
        else: pose = c(['stand', 'walk0', 'walk1', 'hips', 'wave', 'up'])
    else:
        if s['base'] in ('Hoodie', 'Denim', 'Suit', 'Overcoat', 'Lady') and r.random() < .35: wear.append('hat_' + c(CAPS))
        if s['base'] != 'Puffer' and r.random() < .3: wear.append('back_backpack_' + c(['blue', 'red', 'hiking']))
        if s['base'] == 'Puffer': s['nohair'] = True; wear.append(f"hair_{c(WIGS)}_{c(['black', 'blond', 'brown', 'brown', 'black', 'red'])}")
        if r.random() < .5: wear.append('top_medal')
    s['wear'] = wear; return s, pose


def toy(r):
    """The same for the blocky people: heroes with something swapped, and ordinary visitors."""
    c = r.choice
    if r.random() < .55:
        s = dict(pack=c(HERO), wear=[])
        if r.random() < .5: s['hold'] = c(HOLD); s['lean'] = (r.uniform(-10, 25), r.uniform(4, 28))
        elif r.random() < .4: s['arms'] = c(['hips', 'up'])
        if r.random() < .3: s['wear'].append('back_' + c(BACK))
    else:
        s = dict(pack=c(NPC), wear=[])
        if r.random() < .3: s['wear'].append('hat_' + c(HATS + CAPS))
        if r.random() < .3: s['wear'].append('back_' + c(['backpack_blue', 'backpack_red', 'backpack_kitty', 'backpack_hiking']))
        if r.random() < .3: s['phone'] = 1
        if s['pack'] not in ('npc_woman_dress', 'npc_kid_girl') and r.random() < .7: t = c(CLOTH); s['tint'] = {k: t for k in ('torso', 'arm_l', 'arm_r')}
    return s, c([('idle', .3), ('walk', .1), ('walk', .35), ('walk', .6), ('walk', .85)])
