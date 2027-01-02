"""Puts the new gunslingers into real moments of the game and draws them with its own shaders (Art/LastTrain/press.py).

    python3 cast.py make [look[0|1] ...]      sculpts them: work/press/<look><who>.<part>.npz
    python3 cast.py scenes                    plays a match and keeps the moments in work/scenes
    python3 cast.py shots <look> <shot> ...   work/out/<shot>-<look>.png; look 'now' is the game as it is
"""
import glob, json, os, re, shutil, subprocess, sys, tempfile
HERE = os.path.dirname(os.path.abspath(__file__)); TRAIN = os.path.join(HERE, '..', '..', 'Art', 'LastTrain'); WORK = os.path.join(HERE, 'work')
os.environ['TRAIN_WORK'] = WORK; sys.path[:0] = [HERE, TRAIN]
import numpy as np
import press
from PIL import Image
press.WORK = PRESS = os.path.join(WORK, 'press'); press.SHOTS = os.path.join(PRESS, 'shots'); SCENES, OUT = os.path.join(WORK, 'scenes'), os.path.join(WORK, 'out')
for d in (press.SHOTS, SCENES, OUT): os.makedirs(d, exist_ok=True)
LOOKS = ('tailored', 'outlaws', 'heroes'); MOMENTS = ['3', 'shot1+0.05', 'shot2+0.05', 'hurt1+0.12', 'kick1', 'over1+4.5']


def keep(path, ob, rigged):
    """A mesh in the game's axes, as press.models() has them."""
    import bpy
    for mod in list(ob.modifiers):
        if mod.type == 'ARMATURE': ob.modifiers.remove(mod)
    bpy.context.view_layer.update(); me = ob.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh(); me.calc_loop_triangles(); n = len(me.loops)
    def get(a, key, size, count): v = np.zeros(count * size, np.float32); a.foreach_get(key, v); return v.reshape(count, size)
    at = np.zeros(n, np.int32); me.loops.foreach_get('vertex_index', at); v = get(me.vertices, 'co', 3, len(me.vertices)); nor = get(me.corner_normals, 'vector', 3, n); col = get(me.color_attributes[0].data, 'color', 4, n); col[:, 3] = 1
    ids, w = np.zeros((len(v), 4), np.int32), np.zeros((len(v), 4), np.float32); names = {g.index: g.name for g in ob.vertex_groups}
    for i, q in enumerate(me.vertices):
        for k, g in enumerate(sorted(q.groups, key=lambda g: -g.weight)[:4]): ids[i, k], w[i, k] = press.BONES.index(names[g.group]), g.weight
    w /= np.maximum(w.sum(1, keepdims=True), 1e-6); tris = np.zeros(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', tris)
    np.savez(path, v=(v[at] @ press.B).astype('f4'), n=(nor @ press.B).astype('f4'), c=col, ids=ids[at], w=w[at], tris=tris)
    return len(tris) // 3


def make(look, whom=(0, 1)):
    import people2 as p2
    for who in whom:
        for f in glob.glob(os.path.join(PRESS, f'{look}{who}*.npz')): os.remove(f)
        p2.kit.clear(); model, sk = p2.figure(look, who); _, meshes = p2.people.rig(model, sk, 'Gunman'); n = sum(keep(os.path.join(PRESS, f'{look}{who}.{o.name}.npz'), o, True) for o in meshes)
        p2.kit.clear(); _, meshes = p2.hat(look, who).objects(); h = sum(keep(os.path.join(PRESS, f'{look}{who}Hat.{o.name}.npz'), o, False) for o in meshes)
        print(look, who, n, 'triangles, hat', h, flush=True)


def scenes():
    press.resources(); subprocess.run(['dotnet', 'build', press.TOOL, '-v', 'q', '-nologo', '-clp:ErrorsOnly'], check=True)
    subprocess.run(['dotnet', press.DLL, PRESS, os.environ.get('SEED', '3'), '0.7', '1920', '1080', 'solo', *MOMENTS], check=True)
    for f in glob.glob(os.path.join(press.SHOTS, '*.txt')): shutil.move(f, os.path.join(SCENES, os.path.basename(f)))


ROWS = [None] + re.findall(r'\("(\w+)", "\w{6}"', open(os.path.join(press.ROOT, 'Assets', 'Scripts', 'Scenarios', 'LastTrain', 'TrainInk.cs')).read())[1:]


def cloth(v, look):
    """The coat's skirts: the game's own points, made finer and thick, with a wide hem; longer for the ones it suits."""
    from scipy.ndimage import zoom
    g = v.reshape(2, 9, 6, 3); vs, ns, tris = [], [], []
    for s in range(2):
        f = np.stack([zoom(g[s, :, :, i], (4, 5), order=3, mode='nearest', grid_mode=False) for i in range(3)], 2)[:, :]
        R, C = f.shape[:2]; x, y = np.gradient(f, axis=1), np.gradient(f, axis=0); n = np.cross(x, y); n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-9)
        t = np.linspace(0, 1, R)[:, None, None]; c = np.linspace(0, 1, C)[None, :, None]
        f = f + n * 0.016 * np.sin(c * np.pi * 4 + 0.4) * t ** 1.2  # it falls in pleats
        x, y = np.gradient(f, axis=1), np.gradient(f, axis=0); n = np.cross(x, y); n /= np.maximum(np.linalg.norm(n, axis=2, keepdims=True), 1e-9)
        for side in (1, -1):
            b = sum(len(q) for q in vs); vs.append((f + n * 0.006 * side).reshape(-1, 3)); ns.append((n * side).reshape(-1, 3)); i = np.arange(R * C).reshape(R, C) + b
            tris += [np.stack([i[:-1, :-1], i[:-1, 1:], i[1:, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]], 2).reshape(-1)]
        a, b = np.arange(R * C).reshape(R, C) + sum(len(q) for q in vs[:-2]), np.arange(R * C).reshape(R, C) + sum(len(q) for q in vs[:-1])
        for p, q in ((a[-1], b[-1]), (a[:, 0], b[:, 0]), (a[:, -1], b[:, -1])): tris.append(np.stack([p[:-1], p[1:], q[:-1], p[1:], q[1:], q[:-1]], 1).reshape(-1))
    return np.vstack(vs), np.vstack(ns), np.concatenate(tris)


def recast(lines, look):
    """The same moment with other people in it."""
    if look == 'now': return lines
    out, done, coats = [], set(), {}
    who = lambda l: int(re.search(r'_Who=(\d)', l)[1]) if '_Who=' in l else -1
    looks = lambda row, w: f'_Row={row} _Goes=2 _Slice=0 _Person=1 _Lit={int(ROWS[row] == "Glow")}' + f' _Who={w}'
    def parts(name, w):
        for f in sorted(glob.glob(os.path.join(PRESS, glob.escape(name) + '.*.npz'))):
            part = os.path.basename(f)[:-4]; kind = part.split('_')[-1]; yield part, ROWS.index({0: 'Red', 1: 'Blue'}[w] if kind == 'Dyed' else kind)
    for l in lines:
        q = l.split(' '); w = who(l); lit = ' _Flash=1' if '_Flash=1' in l else ''
        if q[0] == 'mesh' and q[2] == '108': coats[q[1]] = np.array(q[4:4 + 108 * 3], float).reshape(-1, 3); continue
        if q[0] == 'draw' and q[1] in coats:
            v, n, t = cloth(coats[q[1]], look); j = lambda a: ' '.join(f'{x:.5g}' for x in a.ravel()); out.append(f'mesh {q[1]} {len(v)} {len(t)} {j(v)} {j(n)} {j(np.ones((len(v), 4)))} ' + ' '.join(map(str, t))); out.append(l); continue
        if q[0] == 'skin' and q[1].startswith('Gunman'):
            if ('body', w) in done: continue
            done.add(('body', w)); out += [' '.join(['skin', part] + q[2:2 + 204]) + ' ' + looks(row, w) + lit for part, row in parts(f'{look}{w}', w)]; continue
        if q[0] == 'draw' and q[1].startswith('Hat'):
            if ('hat', w) in done: continue
            done.add(('hat', w)); out += [' '.join(['draw', part] + q[2:14]) + ' ' + looks(row, w) for part, row in parts(f'{look}{w}Hat', w)]; continue
        out.append(l)
    return out


def shot(lines, eye, look, fov, w, h, low=None, sun=None, only=None, line=1.0):
    """One picture of its own. only: this person on the bare sky."""
    eye, look = np.array(eye, float), np.array(look, float); f = look - eye; f /= np.linalg.norm(f); r = np.cross([0, 1, 0], f); r /= np.linalg.norm(r); u = np.cross(f, r); t = np.tan(np.radians(fov / 2)); a = w / h
    j = lambda v, c=' ': c.join(f'{x:.6g}' for x in v); low = np.array(low if low is not None else (f[0], 0, f[2]), float); low /= np.linalg.norm(low); ss = 2; one = ss * h / 1080 * line
    out = [l for l in lines if not l.startswith('shot')]
    if only is not None: out = [l for l in out if l.startswith(('global', 'mesh')) or f'_Who={only}' in l]
    if sun is not None: out = [l for l in out if not l.startswith('global _TrainSun ')] + [f'global _TrainSun {j(sun)} 3']
    return out + [f'shot 0 0 1 1 {j(eye)} {j(r)} {j(u)} {j(f)} {fov} {a} {w * ss} {h * ss} 0.12 2300 _Page={one:.6g},{ss},3,0 _Ahead={j(f, ",")},0 _Aside={j(r * t * a, ",")},0 _Above={j(u * t, ",")},0 _Low={j(low, ",")},{2 * t:.6g}']


def scene(name): return open(os.path.join(SCENES, name + '.txt')).read().split('\n')[:-1]


def where(lines, who):
    """Where somebody stands and which way their hips look."""
    q = next(l for l in lines if l.startswith('skin Gunman') and f'_Who={who}' in l).split(' '); b = np.array(q[2:206], float).reshape(17, 3, 4); return b[0, :, 3], (b[11, :, 3] + b[14, :, 3]) / 2


def the_press():
    press.WORK = tempfile.mkdtemp()  # several may be at it at once, each with shaders of its own
    p = press.Press(); shutil.rmtree(press.WORK); press.WORK = PRESS; p.rest = np.array([[float(x) for x in l.split()[2:]] for l in open(os.path.join(PRESS, 'Gunman.txt')) if l.startswith('bone')]); return p


def turned(p, look, who, a, w=520, h=760, fov=24, up=0.90, far=5.25, name='3', over=0.30):
    """Standing about, seen from the angle a, 0 being the front. The light comes along, so that it is always as good."""
    lines = scene(name); hips, _ = where(lines, who); ahead = 1 if who == 0 else -1; a = np.radians(a); d = np.array([np.sin(a) * ahead, 0, np.cos(a) * ahead]); side = np.array([d[2], 0, -d[0]]); at = np.array([hips[0], up, hips[2]])
    sun = -side * 0.62 + np.array([0, 0.42, 0]) + d * 0.66; sun /= np.linalg.norm(sun)
    return p.picture(shot(recast(lines, look), at + d * far + np.array([0, over, 0]), at, fov, w, h, only=who, sun=sun, line=1.3), w, h)


def draw(p, look, name):
    kind, *more = name.split(':')
    if kind == 'game':
        lines = scene(more[0]); k = lines.index('hud'); im = p.picture(recast(lines[:k], look), 1920, 1080); return press.written(im, lines) if len(more) < 2 else im
    if kind == 'turn': return turned(p, look, int(more[0]), float(more[1]))
    if kind == 'face': return turned(p, look, int(more[0]), float(more[1]), 700, 700, 19, 1.64, 2.6, over=0.02)
    raise SystemExit(name)


if __name__ == '__main__':
    what, *rest = sys.argv[1:]
    if what == 'make':
        for l in rest or LOOKS: make(l.rstrip('01'), (int(l[-1]),) if l[-1] in '01' else (0, 1))
    elif what == 'scenes': scenes()
    else:
        p = the_press()
        for n in rest[1:]: draw(p, rest[0], n).save(os.path.join(OUT, n.replace(':', '_') + '-' + rest[0] + '.png'))
