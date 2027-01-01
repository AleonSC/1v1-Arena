"""python pack.py: everything the playable mockup is built of -> models.js. Millimetres, y up, facing +z; people in several poses, which the game blends.
Needs `pip install bpy==5.3.1 numpy scipy pillow`, and a copy of Model-Storage: MODEL_STORAGE=/path/to/it"""
import base64, json
from looks import *

def b64(a): return base64.b64encode(a.tobytes()).decode()
def turn(v): return np.stack([v[:, 0], v[:, 2], -v[:, 1]], 1)
def grey(c): g = c @ np.array([.3, .59, .11]); return g
def still(p):
    """Flat sides: every triangle has its own corners."""
    v = turn(p.v)[p.f].reshape(-1, 3); return dict(v=b64(np.rint(v * 1000).astype('<i2')), c=b64(np.repeat(np.rint(grey(p.c) * 255), 3).astype(np.uint8)))
def alive(parts):
    """The same corners in every pose, rounded off."""
    p = parts[0]; n = len(p.v); key = np.rint(grey(p.c) * 15).astype(int); q, inv = np.unique(np.c_[p.f.ravel(), np.repeat(key, 3)], axis=0, return_inverse=True); f = inv.reshape(-1, 3); out, N = [], []
    for s in parts:
        assert len(s.v) == n; V = turn(s.v); a, b, c = (V[s.f[:, i]] for i in range(3)); fn = np.cross(b - a, c - a); _, w = np.unique(np.round(parts[0].v, 4), axis=0, return_inverse=True); w = w.ravel(); vn = np.zeros((w.max() + 1, 3)); [np.add.at(vn, w[s.f[:, i]], fn) for i in range(3)]; vn /= np.linalg.norm(vn, axis=1, keepdims=True) + 1e-9
        out.append(V[q[:, 0]]); N.append(vn[w][q[:, 0]])
    return dict(v=b64(np.rint(np.array(out) * 1000).astype('<i2')), n=b64(np.rint(np.array(N) * 127).astype(np.int8)), f=b64(f.astype('<u2')), c=b64((q[:, 1] * 17).astype(np.uint8)), poses=len(parts))

def step(t, kind):
    """One moment of a stride, t from 0 to 1."""
    s, c = math.sin(t * 2 * math.pi), math.cos(t * 2 * math.pi); low, sw, kn, lean, arm = {'walk': (0, 26, 34, 3, 24), 'run': (0, 50, 74, 14, 50), 'sneak': (1, 24, 26, 30, 12)}[kind]
    def leg(s, c): return -sw * s - low * 62 - (12 if kind == 'run' else 0), low * 92 + 8 + kn * max(c, 0)
    (a, b), (d, e) = leg(s, c), leg(-s, -c); bent = {'walk': -18, 'run': -82, 'sneak': -66}[kind]
    return {**arms((R3(('x', arm * s - low * 34), ('y', 37 - low * 4)), R3(('x', bent))), (R3(('x', -arm * s - low * 34), ('y', -37 + low * 4)), R3(('x', bent)))), 'Hips': R3(('x', lean)), 'Chest': R3(('x', low * 8), ('z', 7 * s)), 'Head': R3(('x', -lean * 1.0)), 'ThighL': R3(('x', a)), 'CalfL': R3(('x', b)), 'ThighR': R3(('x', d)), 'CalfR': R3(('x', e)), 'FootL': R3(('x', low * -4)), 'FootR': R3(('x', low * -4))}

def kid():
    names = ['stand']; n = 6
    for k in ('walk', 'run', 'sneak'):
        for i in range(n): POSES[f'{k}{i}'] = step(i / n, k); names.append(f'{k}{i}')
    POSES['hush'] = {**step(.0, 'sneak'), **arms((R3(('x', -58), ('y', 34)), R3(('x', -112), ('y', -30))), (R3(('x', -58), ('y', -34)), R3(('x', -112), ('y', 30)))), 'Head': R3(('x', -14))}  # both hands over the mouth
    POSES['aim'] = {**arms((R3(('x', -70), ('y', 30)), R3(('x', -10))), (R3(('x', -150), ('y', -26)), R3(('x', -48)))), 'Chest': R3(('z', -18)), 'ThighL': R3(('x', -16)), 'CalfL': R3(('x', 14)), 'ThighR': R3(('x', 16)), 'CalfR': R3(('x', 10))}
    POSES['take'] = {**arms((R3(('x', -86), ('y', 36)), R3(('x', -18))), (R3(('x', -86), ('y', -36)), R3(('x', -18)))), 'Hips': R3(('x', 6))}
    names += ['hush', 'aim', 'take']; spec = dict(base='Hoodie', coat='#b8b8b8', legs='#6a6a6a', hair='#3c3c3c', skin='#f2f2f2', extra='#dadada'); return dict(alive([human(spec, k) for k in names]), names=names)

def flat(p, k): q = Part(p.v, p.f, np.clip(p.c * k, 0, 1), p.m, p.s); return q

if __name__ == '__main__':
    l = Library.__new__(Library); got = {}; l.add = lambda p, m=None, name='o': got.setdefault(name, []).append(p if m is None else p.at(np.asarray(m))); l.mats = None; l.__init__(None, walls=False, floor=None, rings=None, big=1.0, her=ball((0, 0, 0), 1, '#ffffff'))
    lamp = []; l.add = lambda p, m=None, name='o': lamp.append(p.at(np.asarray(m))); l.lamp(0, 0)
    table = join([thing('table_dining').at(rot('z', 90) @ size(1.05)), lamp[0], thing('decor_books_stack').at(move(.1, -.6, .8) @ size(1.2))])
    things = {'case': thing('bookcase_full'), 'messy': thing('bookcase_messy'), 'table': table, 'chair': thing('chair_wood').at(size(1.05)), 'ladder': thing('decor_ladder').at(size(1.45)), 'globe': thing('decor_globe').at(size(2.7)), 'clock': thing('decor_clock_grandfather').at(size(1.5)), 'bust': thing('statue_bust').at(size(1.15)),
              'cart': join([p.at(move(1.25, -1.2, 0)) for p in got['cart'] + got['cartbooks']]), 'desk': thing('office_reception_desk'), 'book': thing('book_blue').at(size(1.7)), 'window': window(1.7, 3.2), 'bell': thing('perc_hand_bell').at(size(1.6)), 'alarm': thing('device_clock_alarm').at(size(1.7)), 'stapler': thing('desk_item_stapler').at(size(1.7)), 'plane': thing('desk_item_paper_plane').at(size(1.7))}
    out = {k: still(p) for k, p in things.items()}; out['kid'] = kid(); hold = ['walk', 'shush', 'grab']; out['her'] = dict(alive([librarian(pose=k) for k in hold]), names=hold)
    for k, v in out.items(): print(k, {a: (len(b) if isinstance(b, str) else b) for a, b in v.items() if a != 'names'})
    js = 'window.MODELS=' + json.dumps(out, separators=(',', ':')) + ';\n'; open(os.path.join(HERE, 'models.js'), 'w').write(js); print(len(js) // 1024, 'KB')
    s = new(); mats = [material(), material('c')]; sky('#8a93a8', 1); light('SUN', (0, 0, 9), 2.5, '#ffffff', (3, 5, 0)); x = 0  # a look at them
    for k in ('stand', 'walk1', 'run1', 'run4', 'sneak1', 'sneak4', 'hush', 'aim', 'take'): put(mesh(human(dict(base='Hoodie', coat='#4f8fe0', legs='#4a4a5a', hair='#3c3c3c', skin='#f2d2b2', extra='#dadada'), k), mats), move(x, 0, 0) @ rot('z', 50)); x += 1.1
    for k in hold: put(mesh(librarian(pose=k), mats), move(x + .4, 0, 0) @ rot('z', 50)); x += 1.9
    camera((x / 2 - .5, -14, 2.2), (x / 2 - .5, 0, 1.4), ortho=x + 1, res=(1800, 480)); S.render('poses', 1, 8)
