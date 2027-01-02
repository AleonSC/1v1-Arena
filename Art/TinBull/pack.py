"""Builds the models of Tin Bull: Assets/Resources/TinBull/Bull.bytes and Grain.bytes. Needs `pip install bpy==5.3.1 numpy scipy`; README.md says more.

    python3 pack.py            all of it (about a minute)

The workbench, the paint and most shapes come from the mock-up (Art/TinBull/source). Whatever moves in the game is a model of its own here, at 0 where it
turns; how the pieces go together is in Assets/Scripts/Scenarios/TinBull/BullBeast.cs, BullRider.cs and BullView.cs.

Bull.bytes, little-endian: how many meshes; for each a letter count, its name, points, corners, 6 floats (the box it fits in), then all points (3 ushort
in that box), normals (3 sbyte) with how much light gets there (a byte), colours (red, green, blue, and what it is: see KIND), and corners (ushort, or int
from 65536 points on). Grain.bytes: 256 x 256 dots, four rough numbers each.
"""
import math, os, random, struct, sys, time
import bpy, numpy as np
from mathutils import Matrix, Vector as V
from mathutils.bvhtree import BVHTree
from scipy.ndimage import gaussian_filter
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '../..'); sys.path.insert(0, os.path.join(ROOT, 'Art/TinBull/source'))
import scene as S
from kit import *
OUT = os.path.join(ROOT, 'Assets/Resources/TinBull')

# What a thing is made of. The numbers are in BullStage.shader too
PAINT, BRASS, TIN, LAMP, TRIM, GLOSS, SOFT, GROUND, SKY = range(9)
KIND = dict(brass=BRASS, tin=TIN, lamp=LAMP, trim=TRIM, eye=GLOSS, hat=GLOSS, black=GLOSS, iron=TIN, skin=SOFT, shirt=SOFT, felt=SOFT, cotton=SOFT, rope=SOFT, cloth=SOFT, ground=GROUND)
BASE = dict(crag2=(.52, .48, .4), far=(.24, .27, .3), star=S.hexc('#e8bf52'), globe=S.hexc('#6f9f96'), cheek=S.hexc('#cf9a78'), eye=(.85, .82, .74), brow=S.hexc('#5d3b22'), lip=S.hexc('#a5402f'), cotton=(.8, .78, .74), straw=(.62, .55, .4), hide=(.34, .2, .11), felt=(.55, .47, .36), rope=(.6, .52, .38), paper=(.7, .66, .56),
            iron=(.07, .065, .06), brass=(.75, .47, .15), tin=(.42, .40, .36), lamp=(1, .72, .3), wood=(.3, .17, .08), skin=(.72, .47, .34), shirt=(.85, .83, .78), cloth=(.09, .085, .085), black=(.025, .023, .023), ground=(.46, .42, .34), crag=(.42, .4, .36), plank=(.2, .12, .07), trim=(.5, .5, .5))
reset(); M = {}
for n in BASE: M[n] = bpy.data.materials.new(n)
T, B, I = M['tin'], M['brass'], M['iron']

# ------------------------------------------------------------------ out of Blender
srgb = lambda c: np.where(c <= .0031308, c * 12.92, 1.055 * np.maximum(c, 0) ** (1 / 2.4) - .055)
MESHES = []; RAYS = 28
_r = np.random.RandomState(1); _u, _v = (np.arange(RAYS) + .5) / RAYS, (np.arange(RAYS) * .618034) % 1
DOME = np.stack([np.sqrt(_u) * np.cos(_v * 6.2832), np.sqrt(_u) * np.sin(_v * 6.2832), np.sqrt(1 - _u)], 1)
def bake(name, far=.8, thin=.3, move=None, floor=None):
    """All that has been built since the last time becomes one mesh. far: what is nearer than this keeps light off. thin: what is left of the skins."""
    bpy.context.view_layer.update()
    for o in bpy.context.scene.collection.objects:
        if o.type == 'MESH' and o.data.name.startswith('skin') and thin < 1: d = o.modifiers.new('d', 'DECIMATE'); d.ratio = thin
    dg = bpy.context.evaluated_depsgraph_get(); P, N, C, F = [], [], [], []; n = 0; mv = np.array(move or Matrix())
    for o in list(bpy.context.scene.collection.objects):
        if o.type not in ('MESH', 'CURVE'): bpy.data.objects.remove(o); continue
        e = o.evaluated_get(dg); me = e.to_mesh(); me.calc_loop_triangles(); m = mv @ np.array(o.matrix_world); nm = np.linalg.inv(m[:3, :3]).T; k = len(me.loops)
        if k:
            v = np.empty(len(me.vertices) * 3, np.float32); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3); li = np.empty(k, np.int32); me.loops.foreach_get('vertex_index', li)
            no = np.empty(k * 3, np.float32); me.corner_normals.foreach_get('vector', no); no = no.reshape(-1, 3) @ nm.T; no /= np.maximum(np.linalg.norm(no, axis=1, keepdims=True), 1e-9)
            mat = o.data.materials[0].name; col = np.empty((k, 4)); col[:, :3] = srgb(np.array(BASE[mat])) * 255 + .5; col[:, 3] = o.get('kind', KIND.get(mat, PAINT))
            t = np.empty(len(me.loop_triangles) * 3, np.int32); me.loop_triangles.foreach_get('loops', t); t = t.reshape(-1, 3)
            if np.linalg.det(m[:3, :3]) < 0: t = t[:, ::-1]
            P.append(v[li] @ m[:3, :3].T + m[:3, 3]); N.append(no); C.append(col.astype(np.uint8)); F.append(t + n); n += k
        e.to_mesh_clear(); bpy.data.objects.remove(o)
    P, N, C, F = (np.concatenate(a) for a in (P, N, C, F)); a, b, c = (P[F[:, i]] for i in range(3)); F = F[np.linalg.norm(np.cross(b - a, c - a), axis=1) > 1e-9]
    lo, hi = P.min(0), P.max(0); q = np.ascontiguousarray(np.rint((P - lo) / np.maximum(hi - lo, 1e-6) * 65535).astype(np.uint16)); nq = np.ascontiguousarray(np.rint(N * 60).astype(np.int8))
    row = np.concatenate([q.view(np.uint8).reshape(-1, 6), nq.view(np.uint8), C], 1); u, first, inv = np.unique(row[F.reshape(-1)], axis=0, return_index=True, return_inverse=True); F = inv.reshape(-1).astype(np.uint32)
    u = np.ascontiguousarray(u); p = lo + u[:, :6].copy().view(np.uint16).reshape(-1, 3) / 65535 * (hi - lo); no = u[:, 6:9].copy().view(np.int8).astype(float); no /= np.maximum(np.linalg.norm(no, axis=1, keepdims=True), 1e-9)
    # How much light gets to every point
    tree = BVHTree.FromPolygons(p.tolist(), F.reshape(-1, 3).tolist()); hit = tree.ray_cast; light = np.ones(len(p))
    s = np.where(np.abs(no[:, 2:]) < .9, [[0, 0, 1.0]], [[1.0, 0, 0]]); x = np.cross(s, no); x /= np.linalg.norm(x, axis=1, keepdims=True); y = np.cross(no, x)
    if far > 0:
        for i in range(len(p)):
            o = V(p[i] + no[i] * .006); got = 0.0
            for d in DOME @ np.stack([x[i], y[i], no[i]]):
                r = hit(o, V(d), far)[3]
                if r is not None: got += 1 - (r / far) ** 1.5
                elif floor is not None and d[2] < 0 and (o.z - floor) / -d[2] < far: got += .6
            light[i] = 1 - got / RAYS
    p, no, lo, hi = p[:, [0, 2, 1]], no[:, [0, 2, 1]], lo[[0, 2, 1]], hi[[0, 2, 1]]; F = F.reshape(-1, 3)[:, [0, 2, 1]].reshape(-1)      # east, up, into the picture; and what is in front goes round the other way
    MESHES.append((name, len(p), len(F), lo, hi, u[:, :6].copy().view(np.uint16).reshape(-1, 3)[:, [0, 2, 1]], np.rint(no * 127).astype(np.int8), (light * 255).astype(np.uint8), u[:, 9:13].copy(), F)); print(f'{name}: {len(p)} points, {len(F) // 3} faces, {np.round(hi - lo, 2)}', flush=True)
def kind(o, k): o['kind'] = k; return o

# ------------------------------------------------------------------ the bull: x is ahead, 0 the middle of its body
def limb(L, ra, rb, mat): blend([((0, 0, 0), (0, 0, L), ra, rb)], mat, .025, 6)
def bull():
    w = S.width; R = (0, math.pi / 2, 0); C = (1.08, .95, 1)
    lathe(S.PROF, T, 48, rot=R, sharp=9).scale = C
    for t in (-1.08, -.62, .5, .98):
        r = w(t); lathe([(r - .02, -.05), (r + .035, -.05), (r + .035, .05), (r - .02, .05)], B, loc=(t, 0, 0), rot=R).scale = C
        for k in range(18): a = k * math.pi / 9; ball((t, math.sin(a) * (r + .035) * .95, math.cos(a) * (r + .035) * 1.08), .026, I, sub=1)
    ball((.78, 0, .52), .46, T, (1.05, .75, .75))
    for q in (-1, 1):
        for (hx, hz), th in (((.72, -.25), .23), ((-.95, -.15), .27)): lathe([(0, -.03), (.2, -.03), (.2, .03), (.1, .06), (0, .06)], B, 32, loc=(hx, q * (.46 + th * .98), hz), rot=(-q * math.pi / 2, 0, 0))
    tube((-.84, -.5, .12), (-.84, -.72, .12), .07, I)
    v = []; nx, na = 12, 33                                                                  # the blanket
    for i in range(nx):
        t = -.5 + .82 * i / (nx - 1)
        for j in range(na): a = -1.45 + 2.9 * j / (na - 1); r = w(t) + .035; v.append((t, math.sin(a) * r * .97, math.cos(a) * r * 1.09))
    o = mesh(v, [(i * na + j, i * na + j + 1, i * na + na + j + 1, i * na + na + j) for i in range(nx - 1) for j in range(na - 1)], M['trim'], True); m = o.modifiers.new('s', 'SOLIDIFY'); m.thickness = .035
    for i in range(12): t = -.48 + .78 * i / 11; [box((.035, .02, .13), (t, q * .64, .0), M['star']) for q in (-1, 1)]
    H = M['hide']; blend([((-.32, 0, .73), (.12, 0, .71), .15, .15), ((-.38, -.17, .84), (-.38, .17, .84), .085, .085), ((-.38, -.17, .84), (-.3, -.2, .72), .085, .08), ((-.38, .17, .84), (-.3, .2, .72), .085, .08), ((.12, -.14, .74), (.12, .14, .74), .1, .1)], H, .02, 6)
    tube((.2, 0, .74), (.27, 0, 1.0), .045, H); ball((.275, 0, 1.02), .075, B, (1, 1, .7), 3); tube((0, 0, -.55), (0, 0, -.95), .13, I)
    bake('Bull', 1.0)
    n = 13; lathe([(0, 0)] + [((.47 - .13 * k / 12) * (1 if k % 2 else .84), k / 12) for k in range(n)] + [(0, 1)], I, 40, sharp=9); bake('Neck', .3)
    blend([((-.02, -.12, .08), (-.02, .12, .08), .3, .3), ((.1, 0, .04), (.62, 0, -.2), .29, .22), ((.1, 0, -.1), (.55, 0, -.32), .2, .15)], T, .025, 8)
    ball((.72, 0, -.24), .25, M['cheek'], (.72, 1.12, .88)); torus(.13, .028, B, (.9, 0, -.42), (0, math.pi / 2 - .3, .9)); wire([(.72, -.2, -.38), (.84, -.1, -.41), (.84, .1, -.41), (.72, .2, -.38)], .022, M['lip'])
    lathe([(.3, -.035), (.345, -.035), (.345, .035), (.3, .035)], B, loc=(.3, 0, -.05), rot=(0, math.pi / 2 + .42, 0))
    for q in (-1, 1):
        ball((.86, q * .11, -.18), .05, M['black'], (.7, 1, 1), 2); ball((.12, q * .3, -.14), .13, M['lip'], (1, .55, 1), 3)
        hp = [V((-.08, q * .26, .3)), V((-.1, q * .52, .36)), V((-.02, q * .76, .56)), V((.12, q * .78, .84)), V((.2, q * .7, 1.02))]; blend([(a, b, .115 - .024 * i, .091 - .024 * i) for i, (a, b) in enumerate(zip(hp, hp[1:]))], B, .014, 4)
        ball((-.16, q * .5, .1), .2, T, (.45, 1, .5), 3).rotation_euler = (q * -.35, 0, 0)
    blend([((-.05, 0, .42), (.2, .05, .32), .12, .05), ((-.05, 0, .4), (.18, -.1, .28), .1, .04)], M['cloth'], .015, 3, .02, 14)
    bake('Head', .5, .35)
    for q in (-1, 1): ball((.16, q * .32, .15), .115, M['eye'], (1, .6, 1), 3); ball((.21, q * .385, .14), .052, M['black'], (1, .5, 1), 2); wire([(-.02, q * .4, .33), (.16, q * .41, .33), (.33, q * .34, .27)], .04, M['brow'])
    bake('Eyes', .15)
    for q in (-1, 1): ball((.16, q * .32, .16), .13, M['lamp'], (1, .6, 1), 3); torus(.13, .035, B, (.17, q * .38, .16), (math.pi / 2, 0, 0), 40, 8); wire([(-.02, q * .4, .33), (.16, q * .41, .30), (.33, q * .34, .19)], .04, M['brow'])
    bake('Eyes lit', .15)
    # Legs like a carousel's: they point up from their joint, 1 long
    limb(1, .23, .13, T); bake('Leg front', .0); limb(1, .27, .13, T); bake('Leg back', .0)
    limb(1, .125, .085, T); bake('Shank', .0); ball((0, 0, 0), .15, B, (.9, 1.05, .9), 3); bake('Knee', .0)
    lathe([(0, .2), (.1, .2), (.12, .16), (.17, -.04), (0, -.04)][::-1], I, 24); bake('Hoof', .0)
    p = [V((0, 0, 0)), V((-.3, 0, .27)), V((-.55, -.1, .12)), V((-.75, -.12, .57))]; wire(p, .045, M['rope']); e = p[3]; blend([(e + V((.03, 0, -.08)), e + V((-.1, -.02, .3)), .06, .13), (e + V((-.1, -.02, .3)), e + V((-.12, 0, .5)), .13, .02)], M['cloth'], .015, 3, .02, 14); bake('Tail', .2, .35)
    tube((0, 0, 0), (0, -.36, 0), .045, B); [torus(.17, .05, B, (q * .2, -.36, 0), (math.pi / 2, 0, 0), 40) for q in (-1, 1)]; bake('Key', .2)

def stand():
    lathe([(0, 0), (1.95, 0), (1.98, .06), (1.9, .12), (1.86, .62), (1.98, .68), (1.98, .78), (1.8, .84), (0, .84)], T, 72, sharp=.7)
    for z in (.1, .66): torus(1.93, .045, B, (0, 0, z), seg=72, n=8)
    lathe([(1.885, .3), (1.9, .3), (1.895, .47), (1.88, .47)], M['trim'], 72)
    for k in range(24): a = k * math.pi / 12; ball((1.98 * math.cos(a), 1.98 * math.sin(a), .73), .04, B, sub=2)
    lathe([(.75, .83), (.75, .9), (.5, .98), (.3, 1.05), (.26, 1.75), (0, 1.75)], I); bake('Stand', .8, floor=0)
    ball((0, 0, 0), .27, B); bake('Pivot', 0)
    n = 90; wire([(.44 * math.cos(k * .42), .44 * math.sin(k * .42), k / n) for k in range(n)], .045, B); bake('Spring', .2)
    for name, r, n in (('Gear 0', .42, 12), ('Gear 1', .33, 10), ('Gear 2', .27, 8)): S.gear(M, 0, 0, r, 0, 0, n); bake(name, .15)

# ------------------------------------------------------------------ a rider: x is ahead, 0 their hips
THIGH, SHIN, ARM, FORE = .44, .43, .31, .30
def rider():
    Tr = M['trim']; blend([((0, 0, 0), (0, 0, .26), .155, .175), ((0, 0, .26), (.02, 0, .46), .185, .16)] + [((0, 0, .46), (0, q * .2, .5), .13, .1) for q in (-1, 1)], Tr, .015, 5, .01, 8)
    lathe([(.165, -.03), (.178, -.03), (.178, .03), (.165, .03)], M['black'], loc=(0, 0, .04)); box((.03, .1, .075), (.175, 0, .04), B, bev=.008); ball((0, 0, -.05), .16, M['hide'], (1, 1.1, .8), 3)
    torus(.115, .045, M['star'], (.01, 0, .57), seg=32, n=8); hull([(.12, -.09, .56), (.12, .09, .56), (.2, 0, .4), (.14, 0, .42), (.1, 0, .56)], M['star'], .01)
    for z in (.18, .3): ball((.18, 0, z), .014, B, sub=1)
    bake('Trunk', .3, .35)
    ball((0, 0, 0), .13, M['skin'], (1, .95, 1.12)); lathe([(.1, -.09), (.126, -.05), (.132, .05), (.1, .1)], M['cloth']).location = (-.018, 0, .03); blend([((.12, 0, .02), (.155, 0, -.015), .022, .03)], M['skin'], .008, 3)
    tube((-.02, 0, -.1), (-.04, 0, -.2), .06, M['skin'])
    for q in (-1, 1): ball((.108, q * .045, .035), .024, M['eye'], (.6, 1, 1.1), 2); ball((.122, q * .045, .033), .012, M['black'], sub=2); wire([(.115, q * .075, .07), (.13, q * .045, .083), (.13, q * .018, .072)], .009, M['cloth']); blend([((.135, q * .01, -.04), (.115, q * .06, -.055), .02, .014), ((.115, q * .06, -.055), (.085, q * .11, -.03), .014, .005)], M['cloth'], .006, 2)
    bake('Face', .15, .5); ball((.115, 0, -.09), .032, M['black'], (.6, 1, 1.2), 2); bake('Mouth', 0)
    S.hat(M, Tr); bake('Hat', .3)
    blend([((0, 0, 0), (0, 0, ARM), .1, .08)], Tr, .015, 4, .008, 9); bake('Arm', 0, .35)
    blend([((0, 0, 0), (0, 0, FORE * .82), .08, .07)], Tr, .015, 4, .006, 9); lathe([(.075, .2), (.083, .2), (.083, .27), (.075, .27)], M['shirt'], 24); blend([((0, 0, FORE), (0, 0, FORE + .07), .055, .045), ((0, 0, FORE), (.05, 0, FORE + .03), .03, .024)], M['skin'], .012); bake('Fore', .1, .35)
    for name, q in (('right', -1), ('left', 1)):                                             # the chaps have a fringe, outside and at the back
        def fringe(L, r):
            for i in range(5): z = L * (.12 + .19 * i); w = V((-.55, q, 0)).normalized(); tube(w * r + V((0, 0, z)), w * (r + .11) + V((0, 0, z + .03)), .012, M['rope'], .004, 6)
        blend([((0, 0, 0), (0, 0, THIGH), .13, .1)], M['hide'], .015, 4, .008, 9); fringe(THIGH, .1); bake('Thigh ' + name, .1, .35)
        blend([((0, 0, 0), (0, 0, SHIN), .1, .095)], M['hide'], .015, 4, .008, 9); fringe(SHIN, .085); bake('Shin ' + name, .1, .35)
    blend([((0, 0, .02), (0, 0, -.08), .085, .075), ((-.04, 0, -.09), (.2, 0, -.1), .07, .05)], M['black'], .013); torus(.045, .012, B, (-.13, 0, -.07), (math.pi / 2, 0, 0), 20, 6); bake('Boot', .1, .4)

# ------------------------------------------------------------------ the moon, the crowd and the rest of the stage
def moon():
    C = M['cheek']; ball((0, 0, 0), 1, M['globe'], (1, .55, 1), 5)
    blend([((-.03, -.52, .22), (0, -.68, -.1), .07, .13), ((0, -.62, -.14), (.09, -.58, -.15), .08, .06), ((0, -.62, -.14), (-.09, -.58, -.15), .08, .06), ((-.5, -.36, -.2), (-.42, -.4, -.24), .2, .2), ((.5, -.36, -.2), (.42, -.4, -.24), .2, .2)], C, .02, 8); bake('Moon', .3)
    for k in range(30): a = k * math.tau / 30; r = 1.28 if k % 2 else 1.16; flat([(math.cos(a - .07) * .99, math.sin(a - .07) * .99), (math.cos(a) * r, math.sin(a) * r), (math.cos(a + .07) * .99, math.sin(a + .07) * .99)], .04, M['star'], (0, .12, 0))
    bake('Rays', 0)
    for mood in ('smile', 'gasp', 'wince'):
        for q in (-1, 1):
            up = {'smile': 0, 'gasp': .12, 'wince': -.06}[mood]
            if mood == 'wince': wire([(q * .5, -.48, .24), (q * .2, -.6, .14), (q * .5, -.5, .06)], .035, M['brow'], False)
            else: s = 1.25 if mood == 'gasp' else 1; ball((q * .32, -.46, .16), .135 * s, M['eye'], (1.1, .7, .85 * s), 4); ball((q * .32 - .04 * (mood == 'smile') + .02, -.57 - .03 * (s - 1), .11), .055, M['black'], (1, .5, 1), 3)
            wire([(q * .54, -.46, .34 + up * .7), (q * .35, -.53, .46 + up), (q * .14, -.55, .38 + up * (1.2 if mood == 'gasp' else 3))], .045, M['brow'])
        if mood == 'smile': wire([(-.27, -.5, -.36), (-.1, -.57, -.43), (.1, -.57, -.43), (.3, -.49, -.32)], .03, M['lip']); wire([(-.16, -.53, -.47), (0, -.57, -.51), (.16, -.53, -.46)], .035, M['lip'])
        elif mood == 'gasp': ball((0, -.5, -.5), .13, M['black'], (1, .5, 1.25)); torus(.14, .035, M['lip'], (0, -.55, -.5), (math.pi / 2, 0, 0)).scale = (1, 1.25, 1)
        else: wire([(-.25, -.5, -.47), (-.12, -.56, -.4), (0, -.57, -.47), (.12, -.56, -.4), (.25, -.5, -.47)], .035, M['lip'])
        bake('Moon ' + mood, 0)
    p = [((1 if k % 2 == 0 else .46) * math.sin(k * math.pi / 5), (1 if k % 2 == 0 else .46) * math.cos(k * math.pi / 5)) for k in range(10)]; flat(p, .2, M['star'], bev=.06); bake('Star', 0)

def folk():
    """People of plywood. A calm and a wild one of each, their feet 1.6 below 0."""
    r = random.Random(4)
    for i in range(6):
        s, t, m, f = r.uniform(.88, 1.05), i % 3, M[('crag', 'far', 'crag2')[(i + i // 3) % 3]], M['paper']; reach = [r.uniform(.42, .6) for _ in range(2)]; high = [r.uniform(.4, .7) for _ in range(2)]
        for wild in (False, True):
            flat([(-.42 * s, -1.6), (.42 * s, -1.6), (.36 * s, -.3), (.2 * s, -.18), (-.2 * s, -.18), (-.36 * s, -.3)], .06, m); a = .23 * s; flat([(a * math.cos(q) * .85, .06 + a * math.sin(q)) for q in np.linspace(0, 6.0, 20)], .06, f, (0, -.06, 0))
            H = [[(-.45, .5), (.45, .5), (.42, .62), (.2, .6), (.17, .95), (0, .88), (-.17, .95), (-.2, .6), (-.42, .62)], [(-.3, .5), (.3, .5), (.3, .56), (.19, .56), (.19, 1.05), (-.19, 1.05), (-.19, .56), (-.3, .56)], [(-.26, .42), (.26, .42), (.22, .7), (0, .84), (-.22, .7)]][t]; flat([(u * s, (b - .28) * s) for u, b in H], .06, M['black' if t == 1 else 'crag'], (0, -.1, 0))
            for e in (-.08, .08): ball((e * s, -.1, .08), .024, M['black'], sub=1)
            if wild:
                ball((0, -.1, -.06), .062, M['black'], (1, .4, 1), 2)
                for k, e in enumerate((-1, 1)): tube((e * .33 * s, -.02, -.35), (e * reach[k], -.02, high[k]), .075, m, .06, 8)
            else: wire([(-.07, -.1, -.04), (0, -.1, -.07), (.07, -.1, -.04)], .012, M['black'])
            bake(f'Folk {i}' + (' wild' if wild else ''), .3)

def stage():
    for x, w, h, k in ((-9.5, 6, 5.2, 1), (-2.8, 4, 3.2, 2), (3.5, 5.5, 3.9, 3), (11, 7, 5.8, 4)): S.mesa(M, x, 17.5, w, h, k, 'far')
    for x, w, h, k in ((-13, 6, 6.4, 5), (14, 6, 5.6, 6)): S.mesa(M, x, 13, w, h, k, 'crag')
    for x, y, h in ((-9.4, 9.4, 3.9), (9.3, 9.6, 4.3), (6.9, 11, 3.0), (-6.6, 11, 2.8)): S.cactus(M, x, y, h)
    for k in range(17): x = -16 + 2 * k; box((.22, .16, 1.75), (x, 5.9, .75), M['wood'], (0, .03 * (-1) ** k, 0), .03)
    for z in (.55, 1.05, 1.48): box((34, .1, .2), (0, 5.8, z), M['plank'], (0, .004, 0), .02)
    for k in range(23): x = -15.4 + 1.4 * k; flat([(-.42, 0), (.42, 0), (0, -.62)], .03, M[('star', 'paper')[k % 2]], (x, 5.68, 1.55))
    G = Ground([(-5.6, -1.6, .8), (5.4, -2.2, 1.0)], .1, 8, 20, 14, detail=.6, center=(0, 2)); G.flat(0, 1, 4.5); lumps(M, ((-7.4, -3.4, 1.4), (7.4, -3.3, 1.5)), 5); G.build(M['ground'], 110, 40, .16, (0, 2))
    mesh([(-60, 20, -4), (60, 20, -4), (60, 20, 30), (-60, 20, 30)], [(0, 1, 2, 3)], M['far'])['kind'] = SKY
    bake('Stage', 2.0)
    with_bale = lambda: S.bale(M, 0, 0); with_bale(); bake('Bale', .6, floor=0)
    tube((0, 0, -.5), (0, 0, .5), .055, M['straw'], .04, 5); bake('Straw', 0)
    ball((0, 0, 0), 1, M['cotton'], (1, 1, .85), 4); o = bpy.context.scene.collection.objects[-1]; t = bpy.data.textures.new('c', 'CLOUDS'); t.noise_scale = .55; t.noise_depth = 3; d = o.modifiers.new('d', 'DISPLACE'); d.texture = t; d.strength = .65; bake('Puff', .5)
from film import lumps

def grain():
    """red: every dot another; green: blots; blue: large and small together, as brushed on; alpha: strokes, longer than wide."""
    r = np.random.RandomState(7); n = 256; g = lambda s: (lambda a: a / a.std())(gaussian_filter(r.normal(size=(n, n)), s, mode='wrap'))
    a = np.stack([g(.6) * .2, g(5) * .2, (g(2) + g(5) * 1.4 + g(12) * 2 + g(28) * 2.6) * .055, (g((14, 1.0)) + g((30, 2.5)) * 1.5 + g((6, .7)) * .7) * .1], -1); open(f'{OUT}/Grain.bytes', 'wb').write((np.clip(a + .5, 0, 1) * 255 + .5).astype(np.uint8).tobytes())
def write():
    out = bytearray(struct.pack('<i', len(MESHES)))
    for n, k, t, lo, hi, p, no, li, c, i in MESHES: out += bytes([len(n)]) + n.encode() + struct.pack('<ii6f', k, t, *lo, *hi) + p.tobytes() + np.concatenate([no.view(np.uint8), li[:, None]], 1).tobytes() + c.tobytes() + i.astype(np.uint16 if k < 65536 else np.int32).tobytes()
    open(f'{OUT}/Bull.bytes', 'wb').write(out); print(f'{len(out) / 1e6:.2f} MB, {len(MESHES)} meshes, {sum(m[2] for m in MESHES) // 3} faces')
if __name__ == '__main__':
    os.makedirs(OUT, exist_ok=True); t = time.time()
    for f in (bull, stand, rider, moon, folk, stage, grain, write): f(); print(f.__name__, round(time.time() - t), 's', flush=True)
