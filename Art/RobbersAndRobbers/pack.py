"""Builds the models of Robbers and Robbers: Assets/Resources/RobbersAndRobbers/House.bytes. Needs `pip install bpy numpy`; README.md says more.

    python3 pack.py            all of it (about half a minute)

The workbench and the look of most things come from the mock-up (Art/RobbersAndRobbers/source). Where walls, doors and furniture go is what the
game says: Assets/Scripts/Scenarios/RobbersAndRobbers/Sim/House.cs. Its doors are read from there; the furniture below stands where its blocks are.

House.bytes, little-endian: how many colours; for each a letter count, its name, red, green, blue, and how much of a torch's yellow it takes (all
bytes). Then how many meshes; for each a letter count, its name, points, corners, 6 floats (the box it fits in), then all points (3 ushort in
that box), normals (3 sbyte and a 0), colours (which one, what it belongs to as two bytes, and twice its pattern, or 1 if it shines: see RobbersInk.shader), and corners (ushort, or int from 65536 points on).
"""
import os, re, struct, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '../..'); sys.path.insert(0, os.path.join(ROOT, 'Art/RobbersAndRobbers/source'))
import house, kit
from kit import *
from house import Vector, Matrix
OUT = os.path.join(ROOT, 'Assets/Resources/RobbersAndRobbers/House.bytes')

# --- the game's doors, wider than the mock-up's

lines = open(os.path.join(ROOT, 'Assets/Scripts/Scenarios/RobbersAndRobbers/Sim/House.cs')).read()
plan = lines[lines.index('Doors ='):lines.index('FrontDoor')]
house.DOORS[:] = [('y' if a == 'true' else 'x', float(b), float(c), float(d)) for a, b, c, d in re.findall(r'new Wall\((true|false), (-?[\d.]+)f, (-?[\d.]+)f, (-?[\d.]+)f\)', plan)]
assert len(house.DOORS) == 14
SAFE = ('y', -2.5, -.95, .95); house.DOORS.append(SAFE); house.WALLS[:] = house.wall_lines()

# --- lighter shapes: an edge is a line of ink anyway

_box, _lathe, _mesh = kit.box, kit.lathe, kit.mesh
def box(x, y, z, sx, sy, sz, what, rot=0, bevel=0.02, tilt=0, roll=0): return _box(x, y, z, sx, sy, sz, what, rot, bevel if bevel >= .05 else 0, tilt, roll)
def lathe(profile, what, x=0, y=0, z=0, seg=28, m=None, squash=1, smooth=True):
    r = max(p[0] for p in profile); return _lathe(profile, what, x, y, z, min(seg, 8 if r < .035 else 12 if r < .1 else 18 if r < .3 else 30 if r < .7 else 48) if smooth else seg, m, squash, smooth)
def ball(c, r, what, seg=24, m=None, lo=-1, hi=1): return _ball(c, r, what, min(seg, 10 if np.max(r) < .06 else 14 if np.max(r) < .13 else 20), m, lo, hi)
_ball = kit.ball
def ring(c, R, r, what, m=None, seg=40, sides=10): return _ring(c, R, r, what, m, min(seg, 12 if R < .08 else 20 if R < .3 else 40), min(sides, 5 if r < .03 else 8))
_ring = kit.ring
def slab(points, z, h, what, bevel=0.02): return _slab(points, z, h, what, 0)
_slab = kit.slab
for f in (box, lathe, ball, ring, slab):
    setattr(kit, f.__name__, f); setattr(house, f.__name__, f)
for n in 'rug chair armchair sofa palm lamp_ table_lamp plinth vase clock window helmet frame garden car walls'.split(): globals()[n] = getattr(house, n)

# --- colours: the picture's (caper.py). A second one after ':2' is what a pattern alternates with; the shader knows which has one.

exec(re.search(r"^PAL = .*?\n(?=PEOPLE)", open(os.path.join(ROOT, 'Art/RobbersAndRobbers/source/draw.py')).read().replace("RED, BLUE = ", "RED, BLUE = "), re.S | re.M).group(0), dict(RED='#ec3b2b', BLUE='#2a6bf0'), globals())
exec(re.search(r"^P1 = .*?\}\n", open(os.path.join(ROOT, 'Art/RobbersAndRobbers/source/caper.py')).read(), re.S | re.M).group(0), globals())
PAL.update(P1); PAL.update({'window': '#a8d8e8', 'glove': '#fff8ea', 'paper': '#f7e9c6', 'amber': '#f2b544', 'beam': '#ff3f6e', 'cash': '#a9d08a', 'cashband': '#f7e9c6', 'mark': '#ffe14d', 'floor:vault': '#a8c4bc', 'violin': '#c8642c', 'ruby': '#ff7a9a'})
PAL.pop('tile'); PATTERNS = {'floor:hall': '#f2b544', 'floor:kitchen': '#fbf5e6'}
dark = lambda h, k: '#%02x%02x%02x' % tuple(int(int(h[i:i + 2], 16) * k) for i in (1, 3, 5))
for n, k in [('floor:living', .92), ('floor:library', .92), ('floor:billiards', .92), ('floor:music', .92), ('floor:gallery', .92), ('floor:vault', .8), ('wall:hall', .88), ('wall:living', .88), ('wall:gallery', .88), ('wall:dining', .88), ('wall:bedroom', .88), ('wall:music', .88), ('wall:billiards', .88)]: PATTERNS[n] = dark(PAL[n], k)
ORDER = []
for n in PAL: ORDER.append((n, PAL[n])); ORDER += [(n + ':2', PATTERNS[n])] if n in PATTERNS else []
KIND = {'floor:hall': 1, 'floor:kitchen': 2, 'floor:gallery': 4, 'floor:vault': 5, **{n: 3 for n in ('floor:living', 'floor:library', 'floor:billiards', 'floor:music')}, **{n: 6 for n in PATTERNS if n[0] == 'w'}}; MORE = {n: k * 2 for n, k in KIND.items()}; MORE.update(eye=1, bulb=1, headlight=1)
INDEX = {n: i for i, (n, _) in enumerate(ORDER)}; assert len(ORDER) < 128, len(ORDER)
DULL = {'steel', 'steeldark', 'gold', 'sack', 'jewel', 'plume', 'rope'}

# --- out of Blender

MESHES = []
def bake(name, turn=0):
    """All that has been built since the last time becomes one mesh. turn: people look along their +x there, and ahead here."""
    dg = bpy.context.evaluated_depsgraph_get(); P, N, C, I = [], [], [], []; n = 0; T_ = np.array(Matrix.Rotation(math.radians(turn), 4, 'Z'))
    for o in list(bpy.context.scene.collection.objects):
        e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles(); m = T_ @ np.array(o.matrix_world); nm = np.linalg.inv(m[:3, :3]).T; k = len(me.loops)
        if k:
            v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3); li = np.empty(k, np.int32); me.loops.foreach_get('vertex_index', li)
            no = np.empty(k * 3, np.float32); me.corner_normals.foreach_get('vector', no); no = no.reshape(-1, 3) @ nm.T; no /= np.maximum(np.linalg.norm(no, axis=1, keepdims=True), 1e-9)
            col = np.zeros((k, 4), np.uint8)
            for p in me.polygons:
                what = me.materials[p.material_index].name.split('.')[0]; h = (o.pass_index * 61 + INDEX[what] * 7) % 997 + 1; col[p.loop_start:p.loop_start + p.loop_total] = (INDEX[what], h & 255, h >> 8, MORE.get(what, 0))
            t = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', t); t = t.reshape(-1, 3)
            if np.linalg.det(m[:3, :3]) < 0: t = t[:, ::-1]
            P.append(v[li] @ m[:3, :3].T + m[:3, 3]); N.append(no); C.append(col); I.append(t + n); n += k
        e.to_mesh_clear(); bpy.data.objects.remove(o)
    P, N, C, I = (np.concatenate(a) for a in (P, N, C, I)); a, b, c = (P[I[:, i]] for i in range(3)); I = I[np.linalg.norm(np.cross(b - a, c - a), axis=1) > 1e-8]
    P, N = P[:, [0, 2, 1]], N[:, [0, 2, 1]]; I = I[:, [0, 2, 1]]    # east, up, north; and what is in front goes round the other way
    lo, hi = P.min(0), P.max(0); q = np.ascontiguousarray(np.rint((P - lo) / np.maximum(hi - lo, 1e-6) * 65535).astype(np.uint16)); nq = np.ascontiguousarray(np.rint(N * 127).astype(np.int8))
    row = np.concatenate([q.view(np.uint8).reshape(-1, 6), nq.view(np.uint8), C], 1); u, inv = np.unique(row[I.reshape(-1)], axis=0, return_inverse=True); I = inv.reshape(-1).astype(np.uint32); u = np.ascontiguousarray(u)
    MESHES.append((name, len(u), len(I), lo, hi, u[:, :6].copy().view(np.uint16), u[:, 6:9].copy(), u[:, 9:13].copy(), I)); del T[1:]; GROUP[0] = 0


def grain():
    """What the page is painted with: two rough numbers to push lines and colours about by, the streaks of a brush, and speckles."""
    from scipy.ndimage import gaussian_filter
    r = np.random.default_rng(2); n = 256; a = np.empty((n, n, 4), np.float32); a[..., 0], a[..., 1] = r.normal(size=(2, n, n)) / 7
    for i, s in ((2, (1.2, 16)), (3, 1.0)): g = gaussian_filter(r.normal(size=(n, n)), s, mode='wrap'); a[..., i] = g / g.std() / 6
    open(os.path.join(os.path.dirname(OUT), 'Grain.bytes'), 'wb').write((np.clip(a + .5, 0, 1) * 255 + .5).astype(np.uint8).tobytes())


def paper():
    """The cut paper of the HUD, as masks: blobs, stars and the signs of the tricks. Name, width, height, and how solid each dot is, from the bottom up."""
    import draw
    from PIL import Image, ImageDraw
    out = open(os.path.join(os.path.dirname(OUT), 'Paper.bytes'), 'wb'); all_ = {}
    def cut(name, w, h, pts): k = 4; im = Image.new('L', (w * k, h * k)); ImageDraw.Draw(im).polygon([((x * .5 + .5) * w * k, (y * .5 + .5) * h * k) for x, y in pts], fill=255); all_[name] = im.resize((w, h), Image.LANCZOS)
    def blob(name, w, h, seed, amp=.10): t = np.linspace(0, math.tau, 160); k = (1 + amp * np.cos(2 * t + seed) + amp * .5 * np.cos(3 * t + seed * 2)) / (1 + 1.5 * amp); cut(name, w, h, [(a * math.cos(b), a * math.sin(b)) for a, b in zip(k, t)])
    def star(name, w, h, n, inner, seed): r = np.random.default_rng(seed); cut(name, w, h, [((1 if i % 2 == 0 else inner) * r.uniform(.86, 1.12) / 1.12 * math.cos(math.tau * i / n / 2 - 1.5), (1 if i % 2 == 0 else inner) * r.uniform(.9, 1.1) / 1.12 * math.sin(math.tau * i / n / 2 - 1.5)) for i in range(2 * n)])
    blob('money0', 640, 232, 1); blob('money1', 640, 232, 2); star('clock', 440, 352, 14, .76, 7); star('bang0', 440, 352, 11, .61, 4); star('bang1', 440, 352, 13, .66, 6)
    for i in range(4): blob(f'trick{i}', 288, 216, i * 1.7)
    for i, n in enumerate(('vase', 'phone', 'light', 'tip', 'sack')): all_[n] = draw.icon(n, 128)
    blob('tag', 384, 128, 3, .05); cut('arrow', 128, 128, [(-.45, -.9), (.45, -.9), (.40, .05), (.92, .0), (0, .95), (-.92, .05), (-.42, .05)])
    cut('key', 128, 96, [(-.99, -.72), (-.9, -.99), (.91, -.95), (.99, -.68), (.97, .74), (.9, .97), (-.92, .99), (-.98, .7)])
    out.write(struct.pack('<i', len(all_)))
    for n, im in all_.items(): a = np.asarray(im, np.uint8)[::-1]; out.write(bytes([len(n)]) + n.encode() + struct.pack('<ii', a.shape[1], a.shape[0]) + a.tobytes())


def write():
    out = bytearray(struct.pack('<i', len(ORDER)))
    for n, h in ORDER: out += bytes([len(n)]) + n.encode() + bytes([int(h[i:i + 2], 16) for i in (1, 3, 5)] + [56 if n in DULL else 133])
    out += struct.pack('<i', len(MESHES))
    for n, k, t, lo, hi, p, no, c, i in MESHES: out += bytes([len(n)]) + n.encode() + struct.pack('<ii6f', k, t, *lo, *hi) + p.tobytes() + np.concatenate([no, np.zeros((k, 1), np.uint8)], 1).tobytes() + c.tobytes() + i.astype(np.uint16 if k < 65536 else np.int32).tobytes()
    os.makedirs(os.path.dirname(OUT), exist_ok=True); open(OUT, 'wb').write(out); print(f'{len(out) / 1e6:.2f} MB, {len(ORDER)} colours, {len(MESHES)} meshes, house {MESHES[0][1]} points, {MESHES[0][2] // 3} triangles, {sum(m[2] for m in MESHES[1:]) // 3} in the others')

# --- the furniture: where House.cs has its blocks. What can be stolen isn't here.

def furnish():
    rnd = np.random.default_rng(4)
    # Grand hall: a gate of steel round the vault's door
    rug(-.8, -5.4, 1.75, 0, round_=True); rug(-.8, -7.2, 1.5, 1.4, 'runner', 'runnerrim')
    for x in (-2.2, 2.0): group(); box(x, -3.05, 0, .62, .62, .16, 'wooddark')
    palm(2.8, -7.4, .9, 1); palm(-4.3, -7.3, .9, 2)
    group(); box(-3.35, -6.95, .0, .5, 1.5, .72, 'wood'); box(-3.35, -6.95, .72, .6, 1.62, .06, 'marble')
    chair(2.75, -6.7, 180); chair(2.55, -4.55, 215)
    # Living room
    rug(-8.7, -5.3, 3.8, 2.6, 'rug2', 'rugrim2'); sofa(-8.6, -7.35, 90, 'sofa'); armchair(-11.2, -5.2, 0, 'sofa'); palm(-5.7, -7.3, .85, 3); lamp_(-10.6, -7.5)
    group(); slab([(-9.7 + .75 * math.cos(a) * (1 + .25 * math.cos(2 * a + .6)), -5.85 + .42 * math.sin(a)) for a in np.linspace(0, math.tau, 24, False)], .34, .06, 'wood'); [rod((-9.7 + i * .4, -5.85 + j * .2, .35), (-9.7 + i * .5, -5.85 + j * .27, 0), .022, 'gold') for i in (-1, 1) for j in (-1, 1)]
    group(); box(-6.6, -2.85, 0, 1.7, .46, 1.15, 'marble'); box(-6.6, -3.07, 0, .95, .12, .72, 'black'); box(-6.6, -2.9, 1.15, 1.95, .62, .08, 'marble'); [limb((-6.6 + d - .2, -3.12, .1), (-6.6 + d + .2, -3.08, .16), .05, .05, 'ember') for d in (-.12, .1)]
    group(); box(-11.55, -3.3, 0, .5, 1.0, .5, 'wood')
    # Billiards
    rug(8, -5.5, 4.2, 3.2, 'rug3', 'rugrim3'); group(); box(8, -5.5, .45, 2.9, 1.65, .28, 'wooddark', bevel=.06); box(8, -5.5, .66, 2.55, 1.3, .085, 'felt'); [cyl(8 + i * 1.2, -5.5 + j * .6, 0, .07, .46, 'wood', .1) for i in (-1, 1) for j in (-1, 1)]
    for i, j in ((1.3, .7), (-1.3, .7), (1.3, -.7), (-1.3, -.7), (0, .72), (0, -.72)): cyl(8 + i, -5.5 + j, .70, .075, .045, 'black')
    for i in range(9): group(); ball((8.3 + rnd.uniform(-.8, .8), -5.6 + rnd.uniform(-.4, .4), .80), .055, ('white', 'ballA', 'ballB', 'gold')[i % 4], 12)
    group(); rod((7.7, -5.0, .82), (9.0, -4.9, .82), .02, 'wood'); group(); box(11.3, -5.4, 0, .6, 2.6, .95, 'wood'); box(11.25, -5.4, .95, .8, 2.75, .07, 'marble')
    for y in (-6.3, -5.4, -4.5): group(); cyl(10.5, y, .62, .18, .08, 'velvet'); rod((10.5, y, 0), (10.5, y, .62), .03, 'gold'); cyl(10.5, y, 0, .15, .03, 'gold')
    group(); [lathe([(.05, 0), (.05, .2), (.018, .26), (.018, .34)], ('bottleA', 'bottleB')[i % 2], 11.45, -6.3 + i * .22, 1.02) for i in range(3)]; palm(4.2, -7.3, .85, 4)
    # Gallery
    rug(-7.5, .1, 6.6, 1.3, 'runner', 'runnerrim')
    for x, y in ((-10.9, 1.95), (-7.0, 1.95), (-5.6, -1.8), (-11.2, -1.7)): plinth(x, y, '')
    plinth(-7.7, -1.8, 'bust'); group(); box(-8.7, .1, .3, 1.5, .5, .12, 'velvet', bevel=.05); [rod((-8.7 + i * .6, .1 + j * .15, 0), (-8.7 + i * .6, .1 + j * .15, .3), .03, 'gold') for i in (-1, 1) for j in (-1, 1)]
    for y in (.9, -1.3): group(); box(-3.6, y, 0, .62, .62, .16, 'wooddark')
    # Vault
    group(); cyl(0, .6, 0, .475, .10, 'steeldark', seg=48); cyl(0, .6, .10, .34, .72, 'steel', seg=48); cyl(0, .6, .82, .42, .07, 'gold', seg=48); box(0, .6, .89, .42, .42, .09, 'velvet')
    for s in (-1, 1):
        group(); box(s * 2.55, .3, 0, .6, 4.6, 1.2, 'steel'); [box(s * 2.24, -1.7 + i * .5, .08 + k * .28, .04, .44, .24, 'steeldark') for i in range(9) for k in range(4)]
        group(); box(s * 1.5, 2.5, 0, .8, .55, .38, 'steeldark')
    for y in house_beams():     # where the beams come from
        for s in (-1, 1): group(); box(s * 2.27, y, .38, .1, .12, .3, 'black')
    # Music room
    rug(7.6, .3, 4.4, 3.4, 'rug2', 'rugrim2'); group(); p = [(0, -.7), (0, .7), (.9, .72), (1.5, .45), (2.0, .4), (2.25, 0), (2.1, -.45), (1.6, -.7)]
    with at(6.6, .4): slab(p, .62, .28, 'piano'); box(-.16, 0, .56, .4, 1.36, .2, 'piano'); box(-.2, 0, .745, .26, 1.16, .04, 'white'); [box(-.14, -.53 + i * .0775, .78, .14, .04, .025, 'black') for i in range(14) if i % 7 not in (2, 6)]; [cyl(*q, 0, .06, .62, 'piano') for q in ((.1, -.5), (.1, .5), (1.8, 0))]
    group(); box(5.85, .4, .36, .4, .8, .12, 'velvet', bevel=.05); [rod((5.85 + i * .14, .4 + j * .3, 0), (5.85 + i * .14, .4 + j * .3, .36), .025, 'piano') for i in (-1, 1) for j in (-1, 1)]
    [chair(x, y, r) for x, y, r in ((9.9, -.75, 150), (10.8, -.75, 130), (10.1, -1.6, 150), (11.0, -1.6, 130))]; palm(3.6, -2.0, 1, 5)
    group(); cyl(3.45, 2.2, 0, .2, .7, 'wood', .15); cyl(3.45, 2.2, .68, .22, .04, 'marble')
    # Kitchen
    group(); box(-9, 7.6, 0, 5.6, .6, .86, 'cabinet'); box(-9, 7.57, .86, 5.7, .68, .07, 'marble'); box(-11.65, 5.6, 0, .6, 3.2, .86, 'cabinet'); box(-11.62, 5.6, .86, .68, 3.3, .07, 'marble'); [box(-11.5 + i * .62, 7.29, .1, .5, .03, .62, 'trim') for i in range(9) if i != 4]
    group(); box(-6.55, 7.4, 0, .85, .8, 1.75, 'fridge', bevel=.1); box(-6.85, 6.98, .7, .04, .05, .5, 'steel'); group(); box(-9.0, 7.45, .1, .9, .72, .85, 'steel'); [cyl(-9.0 + i * .2, 7.5 + j * .15, .95, .12, .02, 'black') for i in (-1, 1) for j in (-1, 1)]; cyl(-8.8, 7.35, .97, .15, .2, 'copper'); group(); box(-8.8, 5.4, 0, 2.2, 1.0, .82, 'cabinet'); box(-8.8, 5.4, .82, 2.4, 1.2, .07, 'wood'); group(); cyl(-8.75, 5.7, .89, .2, .1, 'copper', .26); [ball((-8.75 + .1 * math.cos(a), 5.7 + .1 * math.sin(a), 1.0), .075, 'fruit', 12) for a in (0, 2, 4)]; window(-10.6, 7.87)
    # Dining room
    rug(-3, 5.7, 4.6, 2.9, 'rug3', 'rugrim3'); group(); box(-3, 5.7, .68, 3.3, 1.2, .08, 'wooddark'); [rod((-3 + i * 1.4, 5.7 + j * .4, 0), (-3 + i * 1.4, 5.7 + j * .4, .7), .06, 'wooddark') for i in (-1, 1) for j in (-1, 1)]; box(-3, 5.7, .757, 2.2, .42, .015, 'white')
    for i in range(4): x = -4.2 + i * .8; chair(x, 6.55, -90); chair(x, 4.85, 90); group(); cyl(x, 6.1, .76, .13, .015, 'white'); cyl(x, 5.3, .76, .13, .015, 'white')
    window(-4.8, 7.87); window(-1.2, 7.87); group(); box(-.45, 6.9, 0, .44, .44, .72, 'wood')
    # Library
    books = ('bookA', 'bookB', 'bookC', 'bookD')
    for x in (1.15, 3.0, 4.85):
        group(); box(x, 7.68, 0, 1.7, .4, 1.62, 'wooddark')
        for k in range(3):
            u = x - .74; box(x, 7.47, .1 + k * .5, 1.52, .03, .42, 'black')
            while u < x + .68: w = rnd.uniform(.08, .15); box(u + w / 2, 7.44, .1 + k * .5, w * .92, .1, rnd.uniform(.28, .4), books[rnd.integers(4)]); u += w
    group(); [rod((2.2 + s * .16, 6.95, 0), (2.2 + s * .16, 7.4, 1.8), .025, 'wood') for s in (-1, 1)]; [rod((2.04, 6.95 + .45 * k / 6, 1.8 * k / 6), (2.36, 6.95 + .45 * k / 6, 1.8 * k / 6), .018, 'wood') for k in range(1, 6)]
    rug(3, 5.2, 3.4, 2.2, 'rug', 'rugrim'); group(); box(3.1, 5.4, 0, 1.7, .85, .72, 'wood'); box(3.1, 5.4, .72, 1.85, 1.0, .06, 'felt'); chair(3.0, 6.2, -90); armchair(1.0, 6.5, -30)
    # Bedroom
    rug(9.2, 5.2, 3.6, 2.2, 'rug', 'rugrim'); group(); box(9.4, 6.6, .12, 2.0, 2.2, .36, 'wooddark', bevel=.05); box(9.4, 6.6, .44, 1.85, 2.05, .2, 'white', bevel=.08); box(9.4, 6.3, .50, 1.95, 1.55, .19, 'velvet', bevel=.08); [box(9.4 + s * .45, 7.35, .6, .75, .42, .16, 'white', bevel=.07) for s in (-1, 1)]; box(9.4, 7.72, .1, 2.1, .1, 1.35, 'wooddark'); [(rod((9.4 + i * .95, 6.6 + j * 1.05, 0), (9.4 + i * .95, 6.6 + j * 1.05, 1.9), .045, 'wooddark'), ball((9.4 + i * .95, 6.6 + j * 1.05, 1.95), .08, 'gold')) for i in (-1, 1) for j in (-1, 1)]
    group(); box(11.6, 4.9, 0, .55, 1.6, .85, 'wood'); [box(11.31, 4.5 + i * .8, .1 + k * .25, .03, .7, .2, 'wooddark') for i in range(2) for k in range(3)]; ball((11.70, 5.0, 1.30), (.06, .40, .40), 'gold'); ball((11.65, 5.0, 1.30), (.06, .34, .34), 'window'); window(7.4, 7.87, 1.0); armchair(7.0, 3.9, 60)


def house_beams(): return [float(v) for v in re.search(r'Beams = \{ (.*?) \}', lines).group(1).replace('f', '').split(',')]

# --- what can be stolen: stands on 0, 0, 0 and looks north. The names are those of Kind.

def loot():
    X = Matrix.Rotation(math.pi / 2, 4, 'X')
    def pack(n): bake('Loot ' + n)
    for i, (x, y, r) in enumerate(((-.09, .02, 8), (.09, -.03, -12), (0, .03, 40))): group(); box(x, y, .075 * (i // 2), .28, .14, .07, 'cash', r); box(x, y, .075 * (i // 2) + .002, .07, .145, .072, 'cashband', r)
    pack('Cash')
    lathe([(.10, 0), (.03, .04), (.025, .16), (.05, .2)], 'gold'); cyl(0, 0, .2, .025, .2, 'white'); pack('Candle')
    box(0, 0, 0, .18, .18, .06, 'black'); lathe([(.05, .06), (.02, .10), (.02, .16), (.10, .24), (.12, .38), (.11, .38)], 'gold'); [ring((s * .13, 0, .3), .05, .014, 'gold', X) for s in (-1, 1)]; pack('Trophy')
    cyl(0, 0, 0, .24, .03, 'steel'); lathe([(.05, .03), (.02, .08), (.09, .16), (.08, .22)], 'steel', -.09, .02); lathe([(.05, .03), (.02, .08), (.09, .16), (.08, .22)], 'steel', .10, -.05); pack('Silver')
    box(0, 0, 0, .26, .34, .08, 'bookA', 12); box(.01, 0, .012, .25, .30, .056, 'white', 12); box(0, 0, .081, .12, .16, .004, 'gold', 12); pack('Book')
    box(0, 0, 0, .30, .22, .12, 'velvet'); box(0, .02, .12, .30, .05, .16, 'velvet', tilt=0); [ball((-.09 + .06 * i, -.02 - .05 * (i % 2), .15), .035, ('jewel', 'ruby', 'gold', 'jewel')[i], 10) for i in range(4)]; ring((0, -.03, .13), .09, .012, 'gold'); pack('Jewels')
    lathe([(.055, 0), (.06, .02), (.06, .22), (.022, .30), (.022, .38)], 'bottleB'); cyl(0, 0, .08, .062, .09, 'paper'); pack('Bottle')
    mesh([(-.10, -.10, 0), (.10, -.10, 0), (.10, .10, 0), (-.10, .10, 0), (-.045, -.045, .32), (.045, -.045, .32), (.045, .045, .32), (-.045, .045, .32)], [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], 'wood', False); rod((.0, -.10, .05), (.07, -.09, .34), .010, 'gold'); pack('Metronome')
    lathe([(.07, 0), (.03, .05), (.05, .08)], 'gold'); ball((0, 0, .23), (.12, .12, .17), 'jewel'); ring((0, 0, .23), .12, .014, 'gold'); ring((0, 0, .23), .145, .012, 'gold', X); pack('Egg')
    ball((0, 0, .11), (.15, .15, .11), 'china'); cyl(0, 0, .19, .06, .03, 'china'); ball((0, 0, .24), .025, 'gold', 8); limb((.12, 0, .10), (.24, 0, .20), .03, .018, 'china', 8); ring((-.16, 0, .12), .06, .015, 'china', X); pack('Teapot')
    lathe([(.09, 0), (.03, .03), (.025, .3)], 'gold'); ring((0, 0, .30), .13, .015, 'gold'); [cyl(.13 * math.cos(a), .13 * math.sin(a), .31, .02, .16, 'white') for a in np.linspace(0, math.tau, 5, False)]; pack('Candelabra')
    vase(0, 0, 0, 1.15); pack('Vase')
    ball((0, -.06, .05), (.12, .11, .045), 'violin'); ball((0, .11, .05), (.10, .09, .045), 'violin'); rod((0, .15, .075), (0, .42, .09), .018, 'black'); rod((.17, -.2, .03), (.13, .38, .03), .010, 'white'); pack('Violin')
    box(0, -.02, 0, .8, .08, .62, 'gold'); box(0, .025, .07, .66, .03, .48, 'art2'); ball((-.08, .04, .26), (.14, .02, .14), 'art1', 14); pack('Picture')
    for i, (x, z) in enumerate(((-.27, 0), (0, 0), (.27, 0), (-.13, .13), (.14, .13), (0, .26))): group(); box(x, 0, z, .25, .34, .12, 'gold')
    pack('Gold')
    box(0, 0, 0, .8, .5, .56, 'wooddark', bevel=.06); box(0, .25, .07, .56, .03, .42, 'screen'); [rod((0, 0, .54), (s * .3, 0, 1.0), .012, 'gold') for s in (-1, 1)]; pack('Television')
    limb((0, 0, .08), (0, 0, .25), .14, .07, 'marble'); ball((0, 0, .43), (.11, .12, .16), 'marble'); ball((0, .12, .41), (.03, .04, .04), 'marble'); ball((0, -.02, .50), (.125, .125, .12), 'marble'); pack('Bust')
    lathe([(.2, 0), (.04, .06), (.04, .5)], 'wood'); ball((0, 0, .78), .28, 'globe'); ring((0, 0, .78), .31, .02, 'gold', Matrix.Rotation(1.2, 4, 'X')); ball((.02, .12, .84), (.17, .18, .13), 'leaf', 14); pack('Globe')
    with at(rot=90): clock(0, 0, 0)
    pack('Clock')
    limb((-.35, 0, .1), (-.35, 0, 1.7), .06, .05, 'gold'); limb((-.35, 0, 1.7), (.25, 0, 1.45), .05, .04, 'gold'); limb((.25, 0, 1.45), (.40, 0, .5), .045, .07, 'gold'); limb((-.35, 0, .12), (.40, 0, .5), .09, .09, 'gold'); [rod((-.27 + i * .075, 0, .2 + i * .04), (-.27 + i * .075, 0, 1.62 - i * .03), .008, 'white', 6) for i in range(8)]; pack('Harp')
    box(0, -.02, 0, 1.45, .09, .86, 'gold'); box(0, .03, .08, 1.28, .03, .70, 'art1'); ball((.1, .045, .40), (.17, .02, .22), 'art3', 16); box(.1, .04, .08, .5, .03, .2, 'velvet'); pack('Painting')
    lathe([(.001, 0), (.27, .27), (.19, .39)], 'jewel', 0, 0, 0, seg=8, smooth=False); pack('Diamond')

# --- people, in rigid pieces: each hangs from its joint, along its own +x (limbs) or upright (trunk, head). RobbersBody.cs puts them together.

def bone(L, ra, rb, what, extra=None):
    limb((0, 0, 0), (L, 0, 0), ra, rb, what)
    if extra: extra()


def folk():
    X = Matrix.Rotation(math.pi / 2, 4, 'Y')
    for who, legs, g, c in (('red', 'trousers', 1, 1), ('blue', 'trousers', 1, 1), ('guard', 'guardlegs', 1.15, 1.25)):
        N = who.capitalize() + ' '
        def hand(): group(); limb((.285, 0, 0), (.325, 0, 0), .068, .068, 'glove'); ball((.39, 0, 0), (.082, .07, .082), 'glove'); limb((.36, 0, .02), (.41, 0, .09), .03, .026, 'glove')
        group(); bone(.36, .115 * g, .085, legs); bake(N + 'thigh', 90); bone(.36, .085, .06, legs); bake(N + 'shin', 90)
        bone(.30, .088 * c, .068, who); bake(N + 'arm', 90); bone(.30, .068, .058, who, hand); bake(N + 'fore', 90)
        ball((.07, 0, -.03), (.16, .08, .065), 'shoe'); bake(N + 'shoe', 90)
        group()
        if who != 'guard':
            L = .44; limb((0, 0, 0), (0, 0, L * .92), .185, .20, who); limb((0, 0, -.05), (0, 0, .02), .180, .185, 'trousers'); ring((0, 0, .10), .186, .02, 'black'); limb((0, 0, L), (0, 0, L + .15), .12, .105, who)
        else:
            L = .48; limb((0, 0, 0), (0, 0, L), .235, .27, 'guard'); ring((0, 0, .10), .245, .03, 'black'); box(.24, 0, .06, .05, .1, .08, 'gold'); ball((.24, .12, L - .05), (.03, .055, .06), 'gold', 10); [ball((.268 - i * .008, -.02, L - .02 - i * .12), .02, 'gold', 8) for i in range(3)]
        bake(N + 'trunk', 90)
        for face in ('head', 'gasp' if who != 'guard' else 'doze'):
            group(); r = .235 * 1.12 if who != 'guard' else .22 * 1.05
            if who != 'guard':
                ball((0, 0, 0), (r, r * .93, r * 1.05), 'skin'); ball((0, 0, .015), (r * 1.045, r * .98, r * 1.09), 'black', lo=-.20, hi=.32); ball((r * 1.10, 0, -.055), (.062, .055, .05), 'skin')
                for e in (-1, 1): ball((r * .90, e * .09, .03), (.06, .068, .078), 'eye'); ball((r * .90 + .046, e * .09, .025), (.02, .028, .036), 'black', 12); ball((0, e * r * .95, -.03), (.05, .03, .06), 'skin', 12)
                if face == 'gasp': ball((r * .93, 0, -.16), (.04, .06, .06), 'black', 12)
                else: limb((r * .92, -.06, -.150), (r * .92, .05, -.135), .012, .012, 'black', 8)
                if who == 'red': ball((-.02, 0, .05), (r * 1.10, r * 1.05, r * 1.22), 'red', lo=.22); ring((-.02, 0, .125), r * 1.02, .042, 'reddark', Matrix.Rotation(-.10, 4, 'Y')); ball((-.05, 0, .37), .06, 'reddark', 12)
                else: ball((-.02, 0, .10), (r * 1.22, r * 1.16, r * .72), 'blue', lo=.0); ball((.19, 0, .125), (.20, .18, .035), 'bluedark'); ball((-.02, 0, .29), .035, 'bluedark', 12); cyl(-.02, 0, .075, r * 1.06, .05, 'bluedark')
            else:
                ball((0, 0, 0), (r, r * .95, r * 1.02), 'skin'); ball((r * 1.06, 0, -.02), (.07, .062, .058), 'skin'); [limb((r * .98, 0, -.085), (r * .80, e * .16, -.12), .045, .018, 'hair') for e in (-1, 1)]
                for e in (-1, 1): ball((0, e * r * .95, -.02), (.05, .03, .06), 'skin', 12); (limb((r * .95, e * .045, .05), (r * .88, e * .12, .05), .010, .010, 'black', 8) if face == 'doze' else (ball((r * .88, e * .08, .05), (.045, .05, .055), 'eye'), ball((r * .88 + .035, e * .08, .05), (.018, .022, .026), 'black', 10)))
                lathe([(r * 1.02, .09), (r * 1.05, .17), (r * 1.42, .28), (r * 1.30, .325), (r * .4, .345)], 'guard'); cyl(0, 0, .085, r * 1.07, .075, 'black'); ball((r * .92, 0, .10), (.15, .19, .025), 'black', m=Matrix.Rotation(.25, 4, 'Y')); ball((r * 1.18, 0, .20), (.02, .05, .05), 'gold', 10)
            bake(N + face, 90)
    group(); ball((0, 0, 0), (.25, .27, .29), 'sack'); limb((.10, -.05, .22), (.30, -.12, .20), .07, .04, 'sack'); ring((.12, -.05, .23), .065, .018, 'rope', Matrix.Rotation(.9, 4, 'Y')); bake('Sack', 90)
    group(); rod((-.16, 0, 0), (.20, 0, 0), .045, 'black'); lathe([(.045, 0), (.085, .09), (.085, .13)], 'steel', m=Matrix.Translation((.20, 0, 0)) @ X); lathe([(.075, 0), (.075, .01)], 'bulb', m=Matrix.Translation((.33, 0, 0)) @ X); bake('Torch', 90)


def things():
    X = Matrix.Rotation(math.pi / 2, 4, 'X')
    # The vault's door hangs on the left, and its wheel turns
    group(); cyl(.95, .02, .92, 1.0, .16, 'steeldark', m=X, seg=48); cyl(.95, -.10, .92, .84, .14, 'steel', m=X, seg=48); ring((.95, -.26, .92), .84, .04, 'steeldark', X)
    for i in range(12): a = math.tau * (i + .5) / 12; ball((.95 + .68 * math.cos(a), -.25, .92 + .68 * math.sin(a)), .05, 'gold', 12)
    bake('Safe door')
    group(); ring((0, -.14, 0), .30, .035, 'gold', X); cyl(0, 0, 0, .11, .2, 'gold', m=X); [rod((0, -.14, 0), (.42 * math.cos(a), -.14, .42 * math.sin(a)), .022, 'gold') for a in np.arange(6) * math.tau / 6]; bake('Safe wheel')
    # A suit of armour, looking north, and what it falls into
    group(); house.helmet((0, 0, 0), Matrix.Rotation(math.pi / 2, 4, 'Z')); bake('Armour helmet')
    with at(rot=90): group(); lathe([(.17, 0), (.19, .14), (.15, .22), (.24, .47), (.2, .60), (.08, .64)], 'steel', squash=1.05)
    bake('Armour chest')
    group(); limb((0, 0, .06), (0, 0, .58), .075, .09, 'steel'); ball((0, .05, 0), (.07, .14, .06), 'steel'); bake('Armour leg')
    group(); ball((0, 0, .04), (.12, .13, .11), 'steel'); limb((0, 0, 0), (.0, .05, -.30), .08, .065, 'steel'); ball((0, .12, -.38), .07, 'steel'); bake('Armour arm')
    group(); rod((0, 0, 0), (0, 0, 1.79), .02, 'wood'); lathe([(.001, 0), (.09, .1), (.001, .38)], 'steel', 0, 0, 1.76, squash=.3); bake('Armour spear')
    group(); box(0, 0, 0, .24, .18, .08, 'black'); cyl(0, -.02, .08, .07, .04, 'white', .05); bake('Phone')
    group(); limb((-.12, 0, 0), (.12, 0, 0), .022, .022, 'black', 8); [cyl(s * .12, 0, -.045, .04, .05, 'black') for s in (-1, 1)]; bake('Receiver')
    group(); mesh([(1, 0, 0), (-.6, .8, 0), (-.7, -.6, 0), (1, 0, .15), (-.6, .8, .15), (-.7, -.6, .15)], [(2, 1, 0), (3, 4, 5), (0, 1, 4, 3), (1, 2, 5, 4), (2, 0, 3, 5)], 'china', False); bake('Shard')
    group(); cyl(0, 0, -.01, .065, .02, 'gold'); bake('Coin')
    for n in ('red', 'blue'): car(0, 0, 90, n); bake(f'Car {n}')


if __name__ == '__main__':
    clear(); walls(); furnish(); bake('House'); garden(); bake('Garden'); loot(); folk(); things(); write(); grain(); paper()
