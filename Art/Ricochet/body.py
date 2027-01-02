"""Turns the formula in shape.py into the model both players of Ricochet wear, and bakes how its surface runs, what it is made of
and where its strips of light are into two pictures. Which bones move a corner stands in its second texture coordinates, how much
the second one does in the third. The vertex colour says which part of the suit goes dark together: red the left leg, green the
right one, blue the left arm, alpha the right one, nothing the rest.

    python3 body.py          the model and its pictures
    python3 body.py quick    the same from a coarser block, to see whether it works"""
import os, sys
os.environ.setdefault('OMP_NUM_THREADS', '1')
sys.dont_write_bytecode = True
from multiprocessing import Pool
import numpy as np
import shape
from shape import J, A, F, H, T, C, S, UP_ARM, FORE, NAMES, PALM, SIDE

HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('NEON_WORK', os.path.join(HERE, 'work'))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'Ricochet')
QUICK = 'quick' in sys.argv
STEP, FACES, SIZE = (.010, 5000, 512) if QUICK else (.0045, 15000, 1024)
LOW, HIGH = np.float32((-.03, -.02, -.24)), np.float32((.79, 1.88, .24))


# ---------------------------------------------------------------- the block it is cut from

def slab(xs):
    ys, zs = np.arange(LOW[1], HIGH[1], STEP, dtype=np.float32), np.arange(LOW[2], HIGH[2], STEP, dtype=np.float32)
    # Roughly first, and only near the surface for real
    big = 6
    X, Y, Z = np.meshgrid(xs[len(xs) // 2:len(xs) // 2 + 1], ys[::big], zs[::big], indexing='ij')
    rough, _ = shape.whole(np.stack([X, Y, Z], -1))
    near = np.abs(rough[0]) < STEP * big * 1.6 + STEP * len(xs)
    near = np.kron(near, np.ones((big, big), bool))[:len(ys), :len(zs)]
    fill = np.kron(rough[0], np.ones((big, big), np.float32))[:len(ys), :len(zs)]
    out = np.repeat(fill[None], len(xs), 0)
    j, k = np.nonzero(near)
    if len(j):
        p = np.stack([np.repeat(xs, len(j)), np.tile(ys[j], len(xs)), np.tile(zs[k], len(xs))], -1)
        out[:, j, k] = shape.whole(p)[0].reshape(len(xs), -1)
    return out


def bones(p):
    """Which two bones move a corner, and how much the second one does."""
    x, y = np.abs(p[:, 0]), p[:, 1]
    q = p.copy(); q[:, 0] = x
    body, arm, leg, head = shape.bare(q)
    R = lambda n: NAMES.index(n)
    ease = lambda a, b, t: (lambda u: u * u * (3 - 2 * u))(np.clip((t - a) / (b - a), 0, 1))
    one, two, w = np.zeros(len(p), int), np.zeros(len(p), int), np.zeros(len(p), np.float32)
    # The trunk, from the hips to the head
    for low, high, at, soft in (('Hips', 'Spine', 1.06, .055), ('Spine', 'Chest', 1.20, .055), ('Chest', 'Neck', 1.50, .025), ('Neck', 'Head', 1.585, .018)):
        t = ease(at - soft, at + soft, y); on = (t > 0)
        one[on], two[on], w[on] = R(low), R(high), t[on]
    disc = p[:, 2] < shape.BACK + .012; disc &= np.hypot(x, y - shape.HUB[1]) < .15
    one[disc], two[disc], w[disc] = R('Chest'), R('Chest'), 0
    top = (head < np.minimum(np.minimum(body, arm), leg)) & (y > 1.60); one[top], two[top], w[top] = R('Head'), R('Head'), 0
    # Arms and legs, for the right and then for the left
    ta, tf = (q - A) @ UP_ARM, (q - F) @ FORE
    is_arm = (arm < body + .02) & (ta > -.03) & (y < 1.56) & (x > .15) & (leg > .08) & ~disc
    la, lf = np.linalg.norm(F - A), np.linalg.norm(H - F)
    is_leg = (leg < body + .004) & (leg < arm) & (y < 1.0)
    for side, name in ((p[:, 0] >= 0, 'R'), (p[:, 0] < 0, 'L')):
        on = is_arm & side; t = ease(-.03, .035, ta); one[on], two[on], w[on] = R('Chest'), R('Arm' + name), t[on]
        bend = (ta - la + tf) * .5; t = ease(-.034, .034, bend); m = on & (bend > -.034); one[m], two[m], w[m] = R('Arm' + name), R('Fore' + name), t[m]
        t = ease(-.018, .016, tf - lf); m = on & (tf > lf - .018); one[m], two[m], w[m] = R('Fore' + name), R('Hand' + name), t[m]
        on = is_leg & side; t = ease(-.055, .065, (T[1] - y) + .45 * (x - T[0])); one[on], two[on], w[on] = R('Hips'), R('Thigh' + name), t[on]
        t = ease(-.045, .045, C[1] - y); m = on & (y < C[1] + .045); one[m], two[m], w[m] = R('Thigh' + name), R('Calf' + name), t[m]
        t = ease(-.03, .02, S[1] + .02 - y); m = on & (y < S[1] + .05); one[m], two[m], w[m] = R('Calf' + name), R('Foot' + name), t[m]
    # Whichever does more comes first
    swap = w > .5; one[swap], two[swap] = two[swap].copy(), one[swap].copy(); w = np.where(swap, 1 - w, w)
    parts = np.zeros((len(p), 4), np.float32)
    limb = {'ThighL': 0, 'CalfL': 0, 'FootL': 0, 'ThighR': 1, 'CalfR': 1, 'FootR': 1, 'ArmL': 2, 'ForeL': 2, 'HandL': 2, 'ArmR': 3, 'ForeR': 3, 'HandR': 3}
    for n, k in limb.items(): parts[(one == R(n)), k] = 1
    return one, two, w, parts


# ---------------------------------------------------------------- the pictures

def surface(p):
    """From near the surface onto it: where that is, which way it looks, what it is made of, the strips, and how open it is."""
    e = np.eye(3, dtype=np.float32)
    def slope(q, h): v = np.stack([shape.whole(q + e[k] * h)[0] - shape.whole(q - e[k] * h)[0] for k in range(3)], -1); return v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-9)
    p = p.copy()
    for _ in range(3): d, _m = shape.whole(p); p -= slope(p, .002) * np.clip(d, -.01, .01)[:, None] * .9
    n = slope(p, .0011)
    _d, made = shape.whole(p - n * .0006)
    line = shape.strips(p, n)
    shut = np.zeros(len(p), np.float32)
    for far, much in ((.006, .9), (.018, .8), (.045, .65), (.10, .4)): shut += much * np.clip((far - shape.whole(p + n * far)[0]) / far, 0, 1)
    return n, made, line, np.exp(-shut * .75)


def bake(v, uv, tri, size):
    """Every dot of the picture from the corner of the model that covers it."""
    where = np.full((size, size, 3), np.nan, np.float32)
    for f in tri:
        a, b, c = uv[f] * size - .5
        lo, hi = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)).astype(int) - 1, 0), np.minimum(np.ceil(np.maximum(np.maximum(a, b), c)).astype(int) + 1, size - 1)
        X, Y = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1))
        det = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(det) < 1e-9: continue
        s = ((X - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (Y - a[1])) / det; t = ((b[0] - a[0]) * (Y - a[1]) - (X - a[0]) * (b[1] - a[1])) / det
        slack = 1.2 / max(1e-3, np.sqrt(abs(det)))
        on = (s > -slack) & (t > -slack) & (s + t < 1 + slack)
        inside = (s >= 0) & (t >= 0) & (s + t <= 1)
        old = where[Y, X]
        take = on & (inside | np.isnan(old[..., 0]))
        s, t = np.clip(s, 0, 1), np.clip(t, 0, 1); over = np.maximum(s + t, 1); s, t = s / over, t / over
        p = v[f[0]] * (1 - s - t)[..., None] + v[f[1]] * s[..., None] + v[f[2]] * t[..., None]
        where[Y[take], X[take]] = p[take]
    return where


def main():
    from skimage.measure import marching_cubes
    os.makedirs(WORK, exist_ok=True); os.makedirs(OUT, exist_ok=True)
    count = int(np.ceil((HIGH[0]) / STEP)); xs = (np.arange(count + 4) - 3).astype(np.float32) * STEP  # 0 is on the grid
    with Pool(4) as pool:
        field = np.concatenate(pool.map(slab, [xs[i:i + 4] for i in range(0, len(xs), 4)]), 0)
        v, f, _n, _q = marching_cubes(field, 0.0, spacing=(STEP,) * 3)
        v = v.astype(np.float32) + np.float32((xs[0], LOW[1], LOW[2]))
        print('cut', len(f), flush=True)
        v, f, uv = thin(v, f)
        print('thinned', len(f), flush=True)
        where = bake(v, uv, f, SIZE)
        on = ~np.isnan(where[..., 0]); p = where[on]
        got = pool.map(surface, np.array_split(p, 64))
        n, made, line, open_ = (np.concatenate([g[k] for g in got]) for k in range(4))
        near = np.concatenate([g[0] for g in pool.map(surface, np.array_split(v, 16))])
    from PIL import Image
    a, b = np.zeros((SIZE, SIZE, 3), np.float32) + (.5, .5, .5), np.zeros((SIZE, SIZE, 3), np.float32) + (1, 0, 1)
    a[on] = n * .5 + .5
    b[on] = np.stack([np.clip(line / .024 * .5 + .5, 0, 1), made, open_], -1)
    a, b = spread(a, on), spread(b, on)
    for name, im in (('SuitWay', a), ('SuitMade', b)): Image.fromarray((np.clip(im[::-1], 0, 1) * 255 + .5).astype(np.uint8)).save(os.path.join(OUT, name + '.png'))
    # The other half
    m = v * (-1, 1, 1); V = np.concatenate([v, m]).astype(np.float32); N = np.concatenate([near, near * (-1, 1, 1)]).astype(np.float32); UV = np.concatenate([uv, uv]); FF = np.concatenate([f, f[:, ::-1] + len(v)])
    side = np.concatenate([np.ones(len(v)), -np.ones(len(v))])
    one, two, w, parts = bones(V + np.stack([side * 1e-4, side * 0, side * 0], -1).astype(np.float32))
    write(V, N, UV, FF, one, two, w, parts)
    np.savez(os.path.join(WORK, 'suit.npz'), v=V, n=N, uv=UV, f=FF, one=one, two=two, w=w, parts=parts)
    print('done', len(FF), 'triangles', len(V), 'corners')


def spread(im, on):
    """The dots around every patch get its colour, so that nothing shows along the seams."""
    from scipy.ndimage import distance_transform_edt
    far, (i, j) = distance_transform_edt(~on, return_indices=True)
    return im[i, j]


def thin(v, f):
    """Fewer faces, only the half with x above 0, and laid out flat."""
    import bpy, bmesh
    bpy.ops.wm.read_factory_settings(use_empty=True)
    me = bpy.data.meshes.new('Half'); me.from_pydata(v.tolist(), [], f.tolist()); ob = bpy.data.objects.new('Half', me); bpy.context.scene.collection.objects.link(ob)
    d = ob.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, FACES / 2 * 1.04 / len(f))
    bpy.context.view_layer.objects.active = ob; ob.select_set(True)
    bpy.ops.object.modifier_apply(modifier='d')
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5, plane_co=(0, 0, 0), plane_no=(1, 0, 0), clear_inner=True)
    for q in bm.verts:
        if abs(q.co.x) < 2e-4: q.co.x = 0
    bmesh.ops.triangulate(bm, faces=bm.faces[:]); bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(me); bm.free()
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=np.radians(62), island_margin=.006, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    me = ob.data; layer = me.uv_layers.active.data
    co = np.array([q.co[:] for q in me.vertices], np.float32)
    seen, V, UV, F = {}, [], [], []
    for p in me.polygons:
        t = []
        for i in p.loop_indices:
            k = me.loops[i].vertex_index; u = layer[i].uv; key = (k, round(u.x, 5), round(u.y, 5))
            if key not in seen: seen[key] = len(V); V.append(co[k]); UV.append((u.x, u.y))
            t.append(seen[key])
        F.append(t)
    V, UV, F = np.array(V, np.float32), np.array(UV, np.float32), np.array(F)
    # All of them the same way round: seen from outside
    n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); mid = V[F].mean(1)
    out = shape.whole(mid + n / (np.linalg.norm(n, axis=1, keepdims=True) + 1e-9) * .003)[0] > shape.whole(mid)[0]
    F[~out] = F[~out][:, ::-1]
    return V, F, UV


def write(v, n, uv, f, one, two, w, parts):
    """Into an FBX that Unity reads with no turning left over. In Blender z is up and the front looks along -y."""
    sys.path.append(os.path.join(HERE, '..', 'Heist'))
    import kit
    from kit import bpy
    kit.OUT = OUT; kit.clear()
    co = np.stack([-v[:, 0], -v[:, 2], v[:, 1]], -1); no = np.stack([-n[:, 0], -n[:, 2], n[:, 1]], -1)
    me = bpy.data.meshes.new('Suit_Body'); me.from_pydata(co.tolist(), [], f[:, ::-1].tolist())  # the other way round, as one axis has changed sides
    a, b, c = me.uv_layers.new(name='UVMap'), me.uv_layers.new(name='Bones'), me.uv_layers.new(name='Weights')
    col = me.color_attributes.new(name='Col', type='FLOAT_COLOR', domain='CORNER')
    for l in me.loops:
        i = l.vertex_index
        a.data[l.index].uv = uv[i]; b.data[l.index].uv = ((one[i] + .5) / 32, (two[i] + .5) / 32); c.data[l.index].uv = (w[i], 0); col.data[l.index].color_srgb = parts[i]
    for p in me.polygons: p.use_smooth = True
    me.normals_split_custom_set_from_vertices([tuple(x) for x in no])
    root = bpy.data.objects.new('Suit', None); ob = bpy.data.objects.new('Suit_Body', me); ob.parent = root
    for o in (root, ob): bpy.context.scene.collection.objects.link(o)
    kit.export('Suit', [root, ob])


if __name__ == '__main__': main()
