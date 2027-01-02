"""Models out of Model-Storage and people out of Hush, as plain arrays, to put into the parking lot.

A Part is corners, triangles, and per triangle a colour, how shiny, how metal, how much it glows and how clear it is.
Blender's axes, metres; people stand on z=0 and face -y.
"""
import io, json, math, os, struct, functools, random
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
STORE = os.environ.get('MODEL_STORAGE', os.path.join(HERE, '../../../../model-storage'))
HUSH = os.path.join(HERE, '../../../Assets/Resources/Hush')
WORK = os.environ.get('SHOTGUN_WORK', '/tmp/shotgun'); os.makedirs(WORK, exist_ok=True)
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
    if spec.get('throw'): extra['arm_r'] = rot('x', -152); extra['forearm_r'] = rot('x', -20)
    if spec.get('reach'): extra['arm_r'] = extra['arm_l'] = rot('x', -62); extra['forearm_r'] = extra['forearm_l'] = rot('x', -22)
    if spec.get('look'): extra['head'] = rot('y', 62)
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
    'run0': {**arms((R3(('x', 42), ('y', 36)), R3(('x', -70))), (R3(('x', -152), ('y', -30)), R3(('x', -22)))), 'Hips': R3(('x', 9)), 'Chest': R3(('x', 6), ('z', -14)), 'Head': R3(('x', -12)), 'ThighL': R3(('x', -74)), 'CalfL': R3(('x', 78)), 'ThighR': R3(('x', 30)), 'CalfR': R3(('x', 48)), 'FootR': R3(('x', 30))},
    'run1': {**arms((R3(('x', -46), ('y', 42)), R3(('x', -84))), (R3(('x', 48), ('y', -40)), R3(('x', -80)))), 'Hips': R3(('x', 10)), 'Chest': R3(('x', 6), ('z', 16)), 'Head': R3(('z', 62), ('x', -4)), 'ThighR': R3(('x', -70)), 'CalfR': R3(('x', 74)), 'ThighL': R3(('x', 34)), 'CalfL': R3(('x', 62)), 'FootL': R3(('x', 30))},
    'push': arms((R3(('x', -62), ('y', 38)), R3(('x', -18))), (R3(('x', -62), ('y', -38)), R3(('x', -18)))),
    'sit': {**arms((R3(('x', -50), ('y', 38)), R3(('x', -40))), (R3(('x', -50), ('y', -38)), R3(('x', -40)))), 'ThighL': R3(('x', -85)), 'ThighR': R3(('x', -85)), 'CalfL': R3(('x', 80)), 'CalfR': R3(('x', 80))},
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
