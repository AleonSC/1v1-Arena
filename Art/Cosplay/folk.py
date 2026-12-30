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
WORK = os.path.join(HERE, 'work'); os.makedirs(WORK, exist_ok=True)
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


def held(item, hand, lean=(8, 20), up=1.0):
    return raw(item).at(np.array(move(*hand)) @ rot('x', lean[0]) @ rot('z', lean[1]) @ size(up))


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
        slot = np.array([int(me.uv_layers[0].data[i].uv[0]) for i in lo]); col = np.array([me.color_attributes['Col'].data[i].color_srgb[:3] for i in lo])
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


def human(spec, pose='stand', head=1.06):
    """Somebody with Hush's body in this spec's colours, with things from the wearables pack put on.

    Returns the body and the things as Parts, whose .k says per triangle what may be dyed: 1 the coat, 2 the legs. 5 is hair or a cap, which a head like a pumpkin hides.
    """
    G, J, d = posed(spec['base'], pose, head); at = G
    v = np.einsum('vb,bij,vj->vi', d['W'], np.array(list(G.values())), np.c_[d['v'], np.ones(len(d['v']))])[:, :3]; low = v[:, 2].min(); v[:, 2] -= low
    tab = np.ones((6, 3))
    for i, k in enumerate(('coat', 'legs', 'hair', 'skin', 'extra')): tab[i + 1] = rgb(spec[k])
    rough = np.array([.45, .8, .85, .5, .5, .7])[d['slot']]
    keep = d['slot'] != 3 if spec.get('nohair') else np.ones(len(d['f']), bool)
    body = Part(v, d['f'][keep], (d['col'] * tab[d['slot']])[keep], np.stack([rough, 0 * rough, 0 * rough, 0 * rough], 1)[keep], d['sm'][keep])
    kind = np.where(d['slot'] == 1, 1, np.where(d['slot'] == 2, 2, 0))[keep] if spec.get('dye') else np.zeros(keep.sum(), int)
    out = [body]; tall = J['Head'][2] / 1.56
    where = {'torso': ('Chest', move(0, .01, .975 * tall - J['Chest'][2]) @ size(.80 * tall, .92 * tall, .97 * tall)), 'hips': ('Hips', move(0, 0, -.06) @ size(.98))}
    for w in spec.get('wear', ()):
        p = index()[w]['pivot']; r = worn(w)
        if p == 'head': out.append(r.at(on(spec, pose, head) @ move(0, 0, .012) @ size(1.05)))  # a little loose: hair made of fewer triangles needs the room
        elif p in where: b, m = where[p]; out.append(r.at(at[b] @ move(*J[b]) @ m))
        elif p == 'arm':
            for s, k in (('L', 1), ('R', -1)): b = 'UpperArm' + s; out.append(r.at(at[b] @ move(*J[b]) @ rot('y', -36 * k) @ size(.85 * k, .85, .85)))
        elif p == 'forearm':
            for s, k in (('L', 1), ('R', -1)): b = 'Forearm' + s; out.append(r.at(at[b] @ move(*J[b]) @ rot('y', -45 * k) @ size(.8 * k, .8, .8)))
        elif p == 'shin':
            for s, k in (('L', 1), ('R', -1)): b = 'Calf' + s; out.append(r.at(at[b] @ move(*J[b]) @ size(1.02 * k, 1.02, 1.02)))
    if spec.get('hold'):
        h = at['HandR'] @ np.array([*(J['HandR'] + np.array([-.09, 0, -.09])), 1]); out.append(held(spec['hold'], (h[0], h[2], -h[1]), spec.get('lean', (8, 20)), 1.1).at(AX))
    if pose == 'phone': h = at['HandR'] @ np.array([*(J['HandR'] + np.array([-.08, 0, -.08])), 1]); out.append(phone().at(AX).at(move(h[0], h[1], h[2])))
    for p in out: p.k = np.zeros(len(p.f), int)
    slot = d['slot'][keep]; high = body.v[body.f].mean(1)[:, 2] > (G['Head'] @ np.array([*J['Head'], 1]))[2] - low + .06  # some have a cap of their own
    body.k = np.where((slot == 3) | (slot == 5) & high, 5, kind); return out


@functools.lru_cache(None)
def worn(w): return raw(w, *{'back_wings_butterfly': ('flap', .1)}.get(w, (None, 0))).at(AX)


def posed(base, pose, head):
    d = hush(base); names = list(d['names']); H, par = d['H'], d['par']; P = POSES[pose]; G = []
    for i, n in enumerate(names):
        p = G[par[i]] if par[i] >= 0 else np.eye(4)
        r = np.eye(4); r[:3, :3] = P.get(n, np.eye(3)); G.append(p @ move(*H[i]) @ r @ (size(head) if n == 'Head' else np.eye(4)) @ move(*-H[i]))
    return dict(zip(names, G)), dict(zip(names, H)), d


def on(spec, pose='stand', head=1.06):
    """Where the pack's own head node stands on this body."""
    G, J, _ = posed(spec['base'], pose, head); tall = J['Head'][2] / 1.56
    return G['Head'] @ move(*J['Head']) @ move(0, 0, -.045) @ size(.80 * tall, .86 * tall, .86 * tall)


# ------------------------------------------------------------------ who comes to a convention

SKIN = ['#f0c4a0', '#e2ab84', '#c98d62', '#a56b43', '#7a4a2c', '#5a3520']
HAIR = ['#1a1412', '#2c1d14', '#4a2d1a', '#7a4a24', '#c59a52', '#8c8c8c']

# Everybody on the list is one of these heads on one of these bodies, and that is what they are called: Shark Queen, Robot Turtle.
# They have to be told apart from sixty metres, so each has a shape and a colour of its own.
HEADS = {
    'Shark': ['hat_shark'], 'Pumpkin': ['hat_pumpkin'], 'Mushroom': ['hair_short_black', 'hat_mushroom'], 'Cardboard': ['hat_cardboard_box'], 'Robot': ['hat_robot_head'],
    'Bunny': ['hair_bob_pink', 'hat_bunny_ears'], 'Unicorn': ['hair_long_blue', 'hat_unicorn_horn'], 'Devil': ['hair_short_red', 'hat_devil_horns', 'face_goatee'],
    'Wizard': ['hair_long_gray', 'hat_wizard', 'face_beard_long'], 'Sombrero': ['hair_short_black', 'hat_sombrero', 'face_moustache_curly'],
}
BODIES = {
    'Astronaut': dict(base='Puffer', coat='#ecebe6', legs='#e4e2dc', skin='#c98d62', extra='#d9d9d9', wear=['back_oxygen_tank', 'shoulder_scifi', 'shoe_boot_ski', 'belt_utility'], pose='hips'),
    'Queen': dict(base='Lady', coat='#6a2f9c', legs='#3a1a58', skin='#a56b43', extra='#e8b23a', wear=['back_cape_royal', 'top_collar_ruff'], hold='staff_nature', pose='hold'),
    'Samurai': dict(base='Overcoat', coat='#9c1f28', legs='#26262c', skin='#e2ab84', extra='#e0b040', wear=['top_breastplate_leather', 'shoulder_gold', 'back_katanas', 'belt_ninja', 'hand_gauntlet'], hold='katana_red', pose='hold'),
    'Knight': dict(base='Suit', coat='#8d939c', legs='#5f656e', skin='#e2ab84', extra='#444a52', wear=['top_breastplate_iron', 'shoulder_iron', 'back_cape_red', 'hand_gauntlet', 'shoe_boot_iron'], hold='greatsword_gold', pose='hold'),
    'Viking': dict(base='Puffer', coat='#6b4324', legs='#4a3420', skin='#e9b893', extra='#3a2a1a', wear=['shoulder_fur', 'belt_kilt', 'shoe_boot_fur'], hold='battleaxe_gold', pose='hold'),
    'Butterfly': dict(base='Lady', coat='#f2a23a', legs='#2a1a1a', skin='#c98d62', extra='#2a1a1a', wear=['back_wings_butterfly'], pose='up'),
    'Angel': dict(base='Overcoat', coat='#f4f1e6', legs='#efe9da', skin='#7a4a2c', extra='#e8c23a', wear=['back_wings_angel', 'belt_champion'], pose='hips'),
    'Dragon': dict(base='Hoodie', coat='#2f8f3e', legs='#23702f', skin='#e2ab84', extra='#1f5f2a', wear=['back_wings_dragon', 'hand_claws'], pose='up'),
    'Ballerina': dict(base='Lady', coat='#f07ab8', legs='#f4c4dc', skin='#f0c4a0', extra='#e8609f', wear=['belt_tutu', 'shoe_dress'], pose='wave'),
    'Turtle': dict(base='Hoodie', coat='#8ecf4a', legs='#5f9a34', skin='#5a3520', extra='#3f7a2a', wear=['back_turtle_shell', 'belt_ninja', 'hand_wrist_guard'], pose='hips'),
}
for b in BODIES.values(): b.update(hair='#2c1d14', nohair=True)

HATS = 'antlers bandana bowler cat_ears captain chef cowboy crown_gold crown_silver fedora fez flower_crown halo headband jester party propeller sailor santa spartan straw tiara top_hat tricorn viking witch'.split()
CAPS = 'cap_black cap_blue cap_green cap_red cap_white beanie_blue beanie_gray beanie_red beret'.split()
BACK = 'cape_black cape_blue greatsword jetpack swords wings_bat wings_fairy wings_mech quiver balloon_pack'.split()
FACE = 'eyepatch glasses_heart glasses_star goggles mask_bandit mask_hero mask_masquerade mask_ninja visor_scifi'.split()
SHOULDER = 'fur gold iron scifi spike'.split()
HOLD = 'greatsword_steel greatsword_obsidian battleaxe_iron katana_glow halberd_steel scythe staff_arcane staff_fire staff_ice staff_holy spear_gold trident_gold sword_gold sword_cobalt warhammer_steel mace_gold bow_elven'.split()
WIGS = 'afro bob braids curly long mohawk pony spiky bun short'.split()


def visitor(r, i):
    """One made-up person for the crowd. Their coat and legs are dyed in the game, so the same one isn't seen twice."""
    c = r.choice; dress = i % 5 < 2; wear = []
    s = dict(base=c(['Overcoat', 'Suit', 'Lady', 'Hoodie', 'Puffer', 'Denim'] if dress else ['Hoodie', 'Denim', 'Hoodie', 'Denim', 'Puffer', 'Suit', 'Lady', 'Beret', 'Overcoat']), coat='#ffffff', legs='#ffffff', hair=c(HAIR), skin=c(SKIN), extra=c(['#1c1c22', '#6d6f75', '#e8e4da', '#5c4632']), dye=True)
    pose = c(['stand', 'walk0', 'walk1', 'walk0', 'walk1', 'phone', 'stand', 'hips'])
    if dress:
        s['nohair'] = True; wear.append(f"hair_{c(WIGS[:6] + ['pony', 'short'])}_{c(['black', 'blond', 'blue', 'brown', 'gray', 'pink', 'red'])}")
        if r.random() < .85: wear.append('hat_' + c(HATS))
        if r.random() < .5: wear.append('back_' + c(BACK))
        if r.random() < .3: wear.append('face_' + c(FACE))
        if r.random() < .35: wear.append('shoulder_' + c(SHOULDER))
        if r.random() < .25: wear.append('belt_' + c(['grass_skirt', 'kilt', 'champion', 'utility']))
        if r.random() < .5: s['hold'] = c(HOLD); s['lean'] = (r.uniform(-10, 25), r.uniform(4, 28)); pose = 'hold'
        else: pose = c(['stand', 'walk0', 'walk1', 'hips', 'wave', 'up'])
    else:
        if s['base'] in ('Hoodie', 'Denim', 'Suit', 'Overcoat', 'Lady') and r.random() < .35: wear.append('hat_' + c(CAPS))
        if s['base'] != 'Puffer' and r.random() < .3: wear.append('back_backpack_' + c(['blue', 'red', 'hiking']))
        if s['base'] == 'Puffer': s['nohair'] = True; wear.append(f"hair_{c(WIGS)}_{c(['black', 'blond', 'brown', 'brown', 'black', 'red'])}")
        if r.random() < .5: wear.append('top_medal')
    s['wear'] = [w for w in wear if w in index()]; return s, pose
