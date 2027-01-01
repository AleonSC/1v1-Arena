"""python pack.py: everything outside the window of the playable mockup -> models.js. Millimetres, y up, facing +z."""
import base64, json
from deep import *

def b64(a): return base64.b64encode(a.tobytes()).decode()
def turn(v): return np.stack([v[..., 0], v[..., 2], -v[..., 1]], -1)  # Blender's -y is the game's +z
def pack(p, k=1.0, sharp=.55, blend=False):
    """One list of corners. Round parts are rounded off, except where they really have an edge."""
    V, F = turn(p.v) * k, p.f; a, b, c = (V[F[:, i]] for i in range(3)); fn = np.cross(b - a, c - a); ok = np.linalg.norm(fn, axis=1) > 1e-10; F, fn = F[ok], fn[ok]; col, m, s = p.c[ok], p.m[ok], p.s[ok].astype(bool); un = fn / np.linalg.norm(fn, axis=1, keepdims=True)
    _, w = np.unique(np.round(V, 4), axis=0, return_inverse=True); w = w.ravel(); vn = np.zeros((w.max() + 1, 3)); [np.add.at(vn, w[F[s, i]], fn[s]) for i in range(3)]; vn /= np.linalg.norm(vn, axis=1, keepdims=True) + 1e-12; N = np.repeat(un[:, None], 3, 1); S = vn[w[F]]; use = s[:, None] & ((S * N).sum(-1) > sharp); N = np.where(use[..., None], S, N)
    look = np.c_[np.rint(np.clip(col, 0, 1) * 255), np.rint(np.clip(m[:, 0], 0, 1) * 15) * 17, np.rint(np.clip(m[:, 1], 0, 1) * 15) * 17, np.rint(np.clip(m[:, 2] / 2.5, 0, 1) * 255)].astype(int); look = np.repeat(look, 3, 0)
    if blend: i = w[F].reshape(-1); n = np.bincount(i); look = np.stack([np.rint(np.bincount(i, look[:, j]) / np.maximum(n, 1))[i] for j in range(6)], 1).astype(int)  # colours run into each other
    R = np.c_[np.rint(V[F].reshape(-1, 3) * 1000).astype(int), np.rint(N.reshape(-1, 3) * 127).astype(int), look]; q, inv = np.unique(R, axis=0, return_inverse=True); f = inv.reshape(-1); big = len(q) > 65535
    return dict(v=b64(q[:, :3].astype('<i2')), n=b64(q[:, 3:6].astype(np.int8)), c=b64(q[:, 6:12].astype(np.uint8)), f=b64(f.astype('<u4' if big else '<u2')), big=int(big))
def split(p): g = p.m[:, 3] > .5; cut = lambda k: Part(p.v, p.f[k], p.c[k], p.m[k], p.s[k]); return cut(~g), cut(g)
def sized(name, long, **k): p = thing(name); q = p.v.max(0) - p.v.min(0); o = p.v.mean(0) * 0 + [(p.v[:, 0].max() + p.v[:, 0].min()) / 2, (p.v[:, 1].max() + p.v[:, 1].min()) / 2, p.v[:, 2].min()]; return p.at(size(long / max(q)) @ move(*(-o)))

def rock(seed, lumps=.18, n=40, m=26):
    """A spire 1 high and 1 across the foot (the game stretches it)."""
    r = np.random.RandomState(seed); t = np.linspace(0, 1, m); a = np.arange(n) / n * 2 * np.pi; T, A = np.meshgrid(t, a, indexing='ij'); rad = .42 + .58 * (1 - T); rad = rad * np.where(T > .93, np.sqrt(np.clip(1 - ((T - .93) / .07) ** 2, 0, 1)), 1); P = np.stack([np.cos(A), np.sin(A), T * 5], -1); k = 1 + lumps * wob(P, 1.6, seed, 4) + .10 * np.sin(T * 34 + 2 * wob(P, 1, seed + 3, 2)); V = np.stack([np.cos(A) * rad * k, np.sin(A) * rad * k, T], -1).reshape(-1, 3)
    F = [q for i in range(m - 1) for j in range(n) for q in ((i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n), (i * n + j, (i + 1) * n + (j + 1) % n, (i + 1) * n + j))]; F = np.array(F); c = rgb('#5b6a66') * np.clip(1 + .35 * wob(P, 2.4, seed + 9, 3), .5, 1.5).reshape(-1, 1); moss = np.clip(wob(P, 1.2, seed + 5, 3), 0, 1).reshape(-1, 1); c = c * (1 - moss * .5) + rgb('#8a4a52') * moss * .5; return Part(V, F, np.clip(c[F].mean(1), 0, 1), (.9, 0, 0, 0), False)
def torpedo(): return join([lathe(round_([(-.95, 0), (-.90, .13), (-.70, .17), (.55, .17), (.95, .07), (1.0, .0)], 5), ['#e0b23a'] * 6 + ['#3a4048'] * 40, 20, (.35, .3, 0, 0)) if False else lathe(round_([(-.95, 0), (-.90, .13), (-.70, .17), (.55, .17), (.95, .07), (1.0, .0)], 5), '#d8a62e', 20, (.35, .3, 0, 0))] + [B(-.012, .012, .62, 1.0, .05, .30, '#33383f', (.5, .3, 0, 0)).at(rot('y', 90 * i + 45)) for i in range(4)] + [ball((0, 1.02, 0), .07, '#ffb060', (.3, 0, 2.5, 0), 8)])

if __name__ == '__main__':
    import bpy, stage; stage.new(); out = {}
    rest, glassy = split(sub(RED, who=RIVAL_, number=2)); out['sub'] = pack(rest); out['dome'] = pack(glassy)
    K = 1.32; at = (0, -12.8 / K, 1.0 / K); body, teeth, eyes, fins, st = leviathan('#26333a', '#6b5650', '#efe4c2', '#7c1f26', '#eef0c0', fine=.125); out['fish'] = pack(join([body, teeth, fins]), K, .1, True); out['eyes'] = pack(eyes, K)
    a, b = lure((0, 0, 0), (0, 1, 1), '#26333a', turn=0, big=1 / K); rest, glassy = split(a); out['bait'] = pack(rest, K); out['baitdome'] = pack(glassy, K); _, b = lure(at, st, '#26333a', turn=0, big=1 / K); out['stalk'] = pack(b, K)
    out['torpedo'] = pack(torpedo()); out['duck'] = pack(thing('bird_rubber_duck').at(move(0, 0, -.6) @ size(1.75))); out['chest'] = pack(sized('treasure_chest_closed', 1.7).at(move(0, 0, -.7))); out['crate'] = pack(sized('crate_metal', 1.1)); out['wreck'] = pack(sized('pirate_town_shipwreck', 11)); out['ribs'] = pack(sized('bones_ribcage', 5)); out['anchor'] = pack(sized('pirate_anchor', 2.6))
    for k, l in (('coral_brain', 1.5), ('coral_branch', 1.9), ('coral_fan', 2.0), ('coral_tube', 1.6), ('seaweed', 3.4)): out[k] = pack(sized(k, l))
    for i in range(3): out[f'rock{i}'] = pack(rock(i * 7 + 3))
    for k, v in out.items(): print(k, len(base64.b64decode(v['v'])) // 6, 'corners', len(base64.b64decode(v['f'])) // (12 if v['big'] else 6), 'triangles')
    js = 'window.MODELS=' + json.dumps(out, separators=(',', ':')) + ';\n'; open(os.path.join(HERE, 'models.js'), 'w').write(js); print(len(js) // 1024, 'KB')
