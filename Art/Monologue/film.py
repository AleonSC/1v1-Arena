"""Puts the cast in the baked lair and takes their picture, as the game would show it.

    python3 film.py shots.json folder [size]

shots.json is a list of {name, eye: [x, h, z], look: [x, h, z], fov, roll, cast: [[who, move, 0..1, x, h, z, yaw, ...]]}
in the game's own coordinates. menu.py uses the same pieces.
"""
import json, sys
from base import *
import baked, cast, look, moves, people, traps

SKIN, THERE = {}, {}  # bodies made so far; what put() has put where
RED, BLUE = (0.93, 0.26, 0.24), (0.26, 0.51, 0.96)  # Make.PlayerColors


def stage():
    """The lair in its own light. What is put in afterwards is lit by it."""
    from light import BLEND
    bpy.ops.wm.open_mainfile(filepath=BLEND)
    for o in list(bpy.data.objects):
        if o.name.startswith('Lid'): bpy.data.objects.remove(o)
    baked.shaded()
    for m in bpy.data.materials: m.name = 'Lair ' + m.name
    SKIN.clear(); THERE.clear()


def painted(me, tint):
    """What Lair.shader does with _Tint: the paint's alpha says how much of it there is."""
    lay = me.color_attributes['Col']; c = np.empty(len(lay.data) * 4, np.float32); lay.data.foreach_get('color', c); c = c.reshape(-1, 4)
    t = np.array(tint) ** 2.2
    c[:, :3] *= 1 + (t - 1) * c[:, 3:4]
    lay.data.foreach_set('color', c.ravel())


def body(who):
    if who in SKIN: return SKIN[who]
    m, sk = cast.CAST[who]()
    rig, obs = people.rig(m, sk, who)
    data = []
    for o in obs:
        o.modifiers.clear(); me = o.data
        v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); v = (moves.TO @ v.reshape(-1, 3).T).T
        w = np.zeros((len(v), len(sk)), np.float32); idx = [list(sk).index(g.name) for g in o.vertex_groups]
        for i, q in enumerate(me.vertices):
            for g in q.groups: w[i, idx[g.group]] = g.weight
        n = np.empty(len(me.loops) * 3, np.float32); me.corner_normals.foreach_get('vector', n); l = np.empty(len(me.loops), np.int32); me.loops.foreach_get('vertex_index', l)
        data.append((me.copy(), v, w, (moves.TO @ n.reshape(-1, 3).T).T, l))
        bpy.data.objects.remove(o)
    bpy.data.objects.remove(rig)
    SKIN[who] = sk, data
    return SKIN[who]


def between(name, t):
    """The pose t of the way through a move, as straight as can be."""
    _, loop, keys = moves.MOVES[name]
    last = keys + ([(1.0, keys[0][1])] if loop else [])
    for (a, p), (b, q) in zip(last, last[1:]):
        if a <= t <= b:
            k = (t - a) / max(1e-6, b - a)
            return {n: p[n] * (1 - k) + q[n] * k if n == 'Lift' else tuple(np.array(p[n]) * (1 - k) + np.array(q[n]) * k) for n in p}
    return last[-1][1]


def person(who, move, t, x, h, z, yaw, tint=(1, 1, 1), mouth=0.0, frown=0.0, hold=()):
    """who in a move; hold: things to hang on them, as (name, bone, where on the body as it was made, turned)."""
    sk, data = body(who)
    pose = dict(between(move, t))
    if 'Jaw' in sk: pose['Jaw'] = (21 * mouth, 0, 0)
    if 'BrowL' in sk: pose['BrowL'], pose['BrowR'] = (0, 0, 20 * frown), (0, 0, -20 * frown)
    at0, R, X = moves.frames(sk, pose)
    Y = moves.euler(0, yaw, 0); out_ = []
    for me0, v, w, n, l in data:
        p, nn = np.zeros_like(v), np.zeros_like(n)
        for j, b in enumerate(sk):
            k = w[:, j:j + 1]
            if not k.any(): continue
            p += k * ((R[b] @ (v - at0[b]).T).T + X[b]); nn += k[l] * (R[b] @ n.T).T
        p = (Y @ p.T).T + np.array([x, h, z]); nn = (Y @ nn.T).T; nn /= np.maximum(1e-6, np.linalg.norm(nn, axis=1, keepdims=True))
        me = me0.copy(); me.vertices.foreach_set('co', (moves.TO.T @ p.T).T.astype(np.float32).ravel()); me.update()
        me.normals_split_custom_set((moves.TO.T @ nn.T).T)
        painted(me, tint)
        o = bpy.data.objects.new(who, me); bpy.context.scene.collection.objects.link(o); out_.append(o)
    for name, bone, at, turned in hold:
        T = np.eye(4); T[:3, :3] = Y @ R[bone] @ moves.euler(*turned); T[:3, 3] = Y @ (R[bone] @ (np.array(at) - at0[bone]) + X[bone]) + np.array([x, h, z])
        out_ += thing(name, T)
    head = Y @ (R['Head'] @ np.array([0, 0.12, 0]) + X['Head']) + np.array([x, h, z])
    return out_, head


def thing(name, T, scale=(1, 1, 1)):
    """Something from traps.py or cast.py at a 4x4 in the game's axes."""
    m = {**cast.THINGS, **traps.THINGS}[name](); objs = m.objects(parent=False)[1]
    A = np.eye(4); A[:3, :3] = moves.TO
    S = np.diag([*scale, 1.0]); W = Matrix(np.linalg.inv(A) @ T @ S @ A)
    for o in objs: o.matrix_world = W @ o.matrix_world
    return objs


def put(name, x, h, z, yaw=0, scale=(1, 1, 1)):
    T = np.eye(4); T[:3, :3] = moves.euler(0, yaw, 0); T[:3, 3] = (x, h, z)
    objs = thing(name, T, scale); THERE.setdefault(name, []).extend(objs)
    return objs


def furniture():
    """The things that move, where they are when nothing goes on."""
    from base import PITCH
    for f, kind, x in __import__('lair').slots():
        y = f * PITCH
        if kind == 'P': put('Press', x, y + 3.55, 0); put('PressRod', x, y + 4.25, 0, 0, (1, 0.15, 1))
        elif kind == 'T': put('Hatch', x - HATCH / 2, y, 0); put('Hatch', x + HATCH / 2, y, 0, 180)
        elif kind == 'S': put('SharkLid', x, y, 0); put('SharkLid', x, y, 0, 180)
        elif kind == 'H': put('Door', x, y, 4.26)
        elif kind == 'L':
            for s, yaw in ((-1, 0), (1, 180)): put('LaserHead', x + s * 3.5, y + 4.05, 0.42, yaw); put('LaserPole', x + s * 3.5, y + 4.05, 0.42, 0, (1, 0.3, 1))
    for f in range(5):
        for x in (-3.5, 3.5): put('Siren', x, f * PITCH + 4.3, 1.2)
    put('Button', 10.3, 20, 0); put('ButtonCap', 10.3, 20.96, 0); put('Podium', 12.6, 20.6, 1.24, 4); put('Cat', 12.33, 21.655, 1.2, 168)
    for f, x in enumerate((4.6, 2.6, 3.6, -5.5)): put('Monitor', x, f * PITCH + 3.05, 2.9, -6 if x > 0 else 6)
    put('Moon', 52, 46, 68)


def key(eye, head, k=1.0):
    """The light a star brings along (_Key in Lair.shader): from over the camera's shoulder, and only on what moves."""
    e, h = np.array(eye, float), np.array(head, float); way = h - e; far = np.linalg.norm(way); side = np.cross((0, 1, 0), way / far)
    at = h - way / far * 3 - side * 1.6 + np.array([0, 1.9, 0])
    d = bpy.data.lights.new('Key', 'AREA'); d.energy, d.size, d.color = 95 * k, 1.2, (1, 0.93, 0.86)
    o = bpy.data.objects.new('Key', d); o.visible_glossy = False; o.location = spot(*at); o.rotation_euler = (spot(*head) - o.location).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.scene.collection.objects.link(o); return o


def camera(eye, at, fov, roll=0.0):
    c = look.eye(*eye, *at, fov); c.data.clip_start, c.data.clip_end = 0.05, 500
    c.rotation_euler = (c.rotation_euler.to_matrix() @ Matrix.Rotation(math.radians(roll), 3, 'Z')).to_euler()
    return c


SHADES = ('Shades', 'Head', (0, 1.72 * 1.84 / 1.8, 0), (0, 0, 0))
CARDS = ('Cards', 'HandL', None, (78, 0, 0))


def hold(who, move):
    """What the game hangs on them."""
    sk, _ = body(who)
    if who == 'Villain':
        h = moves.TO @ np.array(sk['HandL'][0]); return [('Cards', 'HandL', tuple(h + np.array([-0.02, -0.10, 0.05])), (78, 0, 0))]
    return [SHADES] if move in ('cool', 'strut') else []


if __name__ == '__main__':
    shots, folder = json.load(open(sys.argv[1])), sys.argv[2]
    size = tuple(int(v) for v in sys.argv[3].split('x')) if len(sys.argv) > 3 else (960, 540)
    only = sys.argv[4:]
    stage(); furniture()
    dusk, face = put('Dusk', 0, 0, 0), put('MoonFace', 52, 46, 67.7)
    for s in shots:
        for o in dusk + face: o.hide_render = not s['name'].startswith('boom3' if o in dusk else 'boom4')
        if only and s['name'] not in only: continue
        made = []
        for who, move, t, x, h, z, yaw, *more in s['cast']:
            tint = RED if who == 'Hero' else BLUE if who == 'Villain' else (1, 1, 1)
            objs, head = person(who, move, t, x, h, z, yaw, tint, *(more or (0.0, 0.0)), hold=hold(who, move)); made += objs
            if who != 'Villain' or abs(s['eye'][0] - x) < 6: made.append(key(s['eye'], head))
        kit.render(os.path.join(folder, s['name'] + '.png'), camera(s['eye'], s['look'], s['fov'], s.get('roll', 0)), s.get('size', size), 24, (0, 0, 0), 0.3)
        for o in made: bpy.data.objects.remove(o)
