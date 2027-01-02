"""What the game's truck has on top of the mockup's (Art/HardShoulder/source/truck.py): a hood that is round, fenders, lamps, tyres with a
tread, a cab somebody lives in, and a trailer with a roof worth climbing over. It drives towards +y, like there. What stands out where
somebody climbs (the trailer's top and sides, the cab's roof) is no thicker than a finger."""
from kit import *
from truck import EYE, WHEEL, TILT, RIM

def replaced(o, lo, hi):
    """Whether this part of the mockup's truck makes room for one of these."""
    m = o['mat']; k = o['kind']; w = hi - lo
    if k == 'truck' and m == 'truck' and lo[1] > 1.6 and hi[1] > 3.3: return True                                              # hood and fenders
    if k == 'truck' and m == 'truck' and lo[1] > 1.5 and hi[1] < 2.2 and lo[2] < 1.1: return True                               # the block beside the hood
    if k == 'truck' and m in ('chrome', 'black', 'glow_white') and lo[1] > 3.3 and hi[1] < 3.7 and lo[2] > .9: return True    # grille and lamps
    if k == 'truck' and m == 'chrome' and lo[1] > 3.3 and hi[1] < 3.45: return True                                            # the figure on the hood
    if k == 'truck' and m == 'steel' and lo[1] > 3.6: return True                                                            # bumper
    if k == 'seat': return True
    if k == 'dash' and m in ('black', 'glow_screen', 'chrome') and w[0] < .4 and hi[2] < 1.97 and lo[1] > .87 and abs(lo[0] + hi[0]) < .55: return True # radio and switches
    return False

def loft(rings, m, name='loft', smooth=.7):
    """Skin over outlines that all have as many points."""
    n = len(rings[0]); v = [p for r in rings for p in r]; f = [(k * n + i, k * n + (i + 1) % n, (k + 1) * n + (i + 1) % n, (k + 1) * n + i) for k in range(len(rings) - 1) for i in range(n)]
    f += [tuple(range(n))[::-1], tuple(range((len(rings) - 1) * n, len(rings) * n))]; o = raw(name, v, f, m, True); bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(o.data); bm.free()
    e = o.modifiers.new('e', 'EDGE_SPLIT'); e.split_angle = smooth; return o

def rounded(w, z0, z1, r, crown=0., k=5):
    """Half as wide as w, from z0 to z1, its upper corners round."""
    a = [(-w + r - r * math.cos(t), z1 - r + r * math.sin(t)) for t in np.linspace(0, math.pi / 2, k)]; top = [(x, z1 + crown * (1 - (x / max(w - r, .01)) ** 2)) for x in np.linspace(-w + r, w - r, 7)[1:-1]]
    return [(-w, z0)] + a + top + [(-x, z) for x, z in a[::-1]] + [(w, z0)]

def small(t, size, loc, rot, m, font='BarlowCondensed-Bold.ttf', align='CENTER', depth=.0006, coarse=.010):
    """Letters: thick ones as they are, those that are only painted on flat and with few corners."""
    o = words(t, size, loc, rot, m, font, depth, align); c = o.data; c.resolution_u = 2
    if depth > .0025: return o
    c.resolution_u = 1 if coarse > .02 else 2; c.extrude = 0; bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); q = link(bpy.data.objects.new('words', me)); q.matrix_world = o.matrix_world @ Matrix.Translation((0, 0, depth)); q['mat'] = m
    bm = bmesh.new(); bm.from_mesh(me); z = max((v.co.z for v in bm.verts), default=0); bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.z < .5 or f.calc_center_median().z < z - 1e-5], context='FACES'); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=size * coarse); bmesh.ops.dissolve_limit(bm, angle_limit=.05, verts=bm.verts, edges=bm.edges); bm.to_mesh(me); bm.free()
    bpy.data.objects.remove(o); return tag(q)
def bolt(p, n, r=.008, m='chrome'): p, n = Vector(p), Vector(n).normalized(); return lathe(p, p + n * r * .8, [(0, r), (.5, r * .9), (1, r * .45)], m, 8)
def coil(path, r, wire, m, turns):
    """A telephone cord along a path."""
    P = [Vector(p) for p in path]; seg = [(b - a).length for a, b in zip(P, P[1:])]; all_ = sum(seg); out = []; n = turns * 7
    for i in range(n + 1):
        d = all_ * i / n; k = 0
        while k < len(seg) - 1 and d > seg[k]: d -= seg[k]; k += 1
        w = (P[k + 1] - P[k]).normalized(); x = w.cross(Vector((0, 1, 0)) if abs(w.y) < .9 else Vector((1, 0, 0))).normalized(); y = w.cross(x); a = i / 7 * math.tau; out.append(P[k] + w * d + (x * math.cos(a) + y * math.sin(a)) * r)
    return pipe(out, wire, m, 1, smooth=False)

# ---------------------------------------------------------------- outside

def dot_matrix(x0, x1, y, z0, z1, nx, nz, r, m): [rod((x, y, z), (x, y + .004, z), r, m, seg=6) for x in np.linspace(x0, x1, nx) for z in np.linspace(z0, z1, nz)]

def nose():
    kind('truck'); P = 'truck'
    sec = lambda y, w, z, r, c: [(x, y, h) for x, h in rounded(w, 1.02, z, r, c)]
    loft([sec(1.78, .76, 2.10, .10, .016), sec(2.2, .735, 2.085, .13, .022), sec(2.75, .69, 2.035, .16, .026), sec(3.2, .645, 1.965, .18, .028), sec(3.42, .625, 1.915, .19, .026), sec(3.50, .612, 1.87, .19, .02)], P)
    pipe([(0, 1.82, 2.120), (0, 2.3, 2.108), (0, 2.8, 2.060), (0, 3.25, 1.985), (0, 3.44, 1.935)], .0075, 'chrome', smooth=False)  # the hinge along the middle
    for s in (-1, 1):
        # The cowl beside the hood, which the windshield stands on
        loft([[(s * (.9 + x), y, h) for x, h in rounded(w, 1.02, z, .07, .0)] for y, w, z in ((1.58, .2, 2.10), (1.80, .2, 2.10), (1.98, .185, 2.055), (2.06, .17, 1.96))], P)
        for i in range(7): cube(s * (.728 - .004 * i) - .006, s * (.728 - .004 * i) + .006, 2.16 + i * .058, 2.18 + i * .058, 1.56, 1.86, 'black', .003); cube(s * (.738 - .004 * i) - .004, s * (.738 - .004 * i) + .004, 2.176 + i * .058, 2.188 + i * .058, 1.56, 1.86, 'chrome', 0)
        small('IRON MULE', .088, (s * .674, 2.98, 1.66), (90, 0, 90 * s), 'chrome', 'Anton.ttf', depth=.006); cube(s * .70 - .008, s * .70 + .008, 2.64, 2.70, 1.70, 1.74, 'chrome', .004)
        pipe([(s * .742, 1.84, 1.48), (s * .70, 2.6, 1.48), (s * .636, 3.44, 1.48)], .008, 'chrome', smooth=False)
        # Fenders: a bow over the wheel that is round across, and runs out towards the bumper
        a = np.linspace(-.30, math.pi * .98, 15); R = []
        for t in a:
            lift = 1 + .05 * math.sin(t); c, d = -math.cos(t), math.sin(t); wide = 1.0 - .10 * max(0, c) ** 2
            R.append([(s * (.62 + (x - .62) * wide), 2.77 + c * (r * lift), .54 + d * (r * 1.06) * lift) for x, r in ((.60, .60), (.60, .70), (.70, .745), (.88, .765), (1.06, .75), (1.17, .71), (1.225, .645), (1.23, .60), (1.20, .595), (1.15, .66), (.9, .69))])
        loft(R, P, smooth=.9)
        # Lamps in pods on the fenders, and a small one on top
        loft([[(s * .90 + math.cos(t) * r * 1.12, y, 1.235 + math.sin(t) * r) for t in np.linspace(0, math.tau, 20, endpoint=False)] for y, r in ((3.16, .05), (3.24, .105), (3.36, .135), (3.52, .142), (3.54, .15), (3.57, .15), (3.575, .125), (3.55, .118))], 'chrome'); lathe((s * .90, 3.553, 1.235), (s * .90, 3.60, 1.235), [(0, .118), (.5, .098), (1, .03)], 'glow_head', 28)
        pipe([(s * .90, 3.30, 1.10), (s * .80, 3.30, .98), (s * .62, 3.3, .96)], .028, 'chrome'); loft([[(s * 1.0 + math.cos(t) * r, y, 1.385 + math.sin(t) * r * .8) for t in np.linspace(0, math.tau, 12, endpoint=False)] for y, r in ((2.88, .008), (2.94, .026), (3.03, .034), (3.06, .034))], 'chrome'); lathe((s * 1.0, 3.06, 1.385), (s * 1.0, 3.085, 1.385), [(0, .031), (1, .018)], 'glow_amber', 14)
        cube(s * 1.02 - .2, s * 1.02 + .2, 2.02, 2.05, .30, .86, 'rubber', .01); cube(s * 1.02 - .14, s * 1.02 + .14, 2.012, 2.02, .36, .42, 'chrome', .004)  # a flap behind the front wheel
    # Grille: a frame, bars, the name
    loft([[(x, y, h) for x, h in rounded(w, 1.0, z, r, .012)] for y, w, z, r in ((3.47, .655, 1.915, .20), (3.545, .655, 1.915, .20), (3.565, .638, 1.898, .19), (3.566, .585, 1.845, .15), (3.53, .58, 1.84, .15))], 'chrome'); prism([(x, h) for x, h in rounded(.575, 1.06, 1.835, .15, .01)], 'y', 3.515, 3.528, 'black', 0)
    for x in np.linspace(-.54, .54, 19): cube(x - .0085, x + .0085, 3.524, 3.556, 1.09, 1.815 - (.06 if abs(x) > .5 else 0), 'chrome', .004)
    for z in (1.28, 1.50): cube(-.575, .575, 3.535, 3.563, z - .012, z + .012, 'chrome', .004)
    cube(-.20, .20, 3.55, 3.585, 1.675, 1.775, 'red', .012); cube(-.208, .208, 3.548, 3.578, 1.667, 1.783, 'chrome', .012); small('IRON MULE', .088, (0, 3.5875, 1.724), (90, 0, 180), 'chrome', 'Anton.ttf', depth=.003)
    # A mule's head on the hood
    lathe((0, 3.37, 1.945), (0, 3.37, 1.972), [(0, .045), (.6, .038), (1, .016)], 'chrome', 20); pipe([(0, 3.36, 1.965), (0, 3.38, 2.01), (0, 3.42, 2.045)], .016, 'chrome'); lathe((0, 3.40, 2.05), (0, 3.478, 2.018), [(0, .014), (.25, .021), (.75, .0145), (1, .012)], 'chrome', 14)
    for s in (-1, 1): lathe((s * .010, 3.405, 2.062), (s * .020, 3.365, 2.122), [(0, .006), (.45, .0095), (1, .001)], 'chrome', 10)
    # Bumper: bent at both ends, with lamps, a plate and hooks
    sec = lambda x, y, top: [(x, y + .0, .50), (x, y + .07, .52), (x, y + .095, .60), (x, y + .095, top - .08), (x, y + .07, top - .01), (x, y + .0, top), (x, y - .10, top), (x, y - .10, .50)]
    loft([sec(x, y, .98) for x, y in ((-1.26, 3.56), (-1.18, 3.74), (-.95, 3.83), (-.5, 3.86), (0, 3.865), (.5, 3.86), (.95, 3.83), (1.18, 3.74), (1.26, 3.56))], 'chrome', smooth=.5)
    for s in (-1, 1): lathe((s * .68, 3.935, .76), (s * .68, 3.965, .76), [(0, .088), (.8, .088), (1, .074)], 'chrome', 20); lathe((s * .68, 3.962, .76), (s * .68, 3.982, .76), [(0, .072), (1, .04)], 'glow_fog', 20); pipe([(s * .42, 3.93, .56), (s * .42, 4.0, .56), (s * .42, 4.0, .63), (s * .42, 3.93, .63)], .016, 'red', smooth=False)
    cube(-.17, .17, 3.955, 3.968, .66, .83, 'yellow', .004); small('MULE 417', .115, (0, 3.970, .74), (90, 0, 180), 'carblack', 'BarlowCondensed-Bold.ttf')

def cab_outside():
    kind('truck')
    for s in (-1, 1):
        x = s * 1.146
        # The doors: a stripe, a seam all round, hinges, a handle with its bowl, a mirror's bracket, a number
        for z, h, m in ((1.685, .010, 'cream'), (1.655, .004, 'cream'), (1.335, .005, 'cream')): cube(x - .0025, x + .0025, .0, 1.29, z - h, z + h, m, 0)
        for y in (-.045, 1.325): cube(x - .002, x + .002, y - .004, y + .004, 1.24, 2.12, 'black', 0)
        cube(x - .002, x + .002, -.045, 1.325, 1.232, 1.240, 'black', 0); [cube(x - .006, x + .014, 1.30, 1.36, z - .045, z + .045, 'truck', .008) for z in (1.42, 1.98)]
        small('UNIT 417', .062, (s * 1.152, 1.12, 1.30), (90, 0, 90 * s), 'cream'); small('GVW 80,000 LB', .046, (s * 1.152, .30, 1.30), (90, 0, 90 * s), 'cream')
        # Behind the door: a stripe goes on, a handle to climb in by, a lamp
        for z, h, m in ((1.685, .010, 'cream'), (1.655, .004, 'cream')): cube(s * 1.136 - .002, s * 1.136 + .002, -.61, -.07, z - h, z + h, m, 0)
        pipe([(s * 1.135, -.16, 1.42), (s * 1.185, -.16, 1.46), (s * 1.185, -.16, 2.32), (s * 1.135, -.16, 2.36)], .013, 'chrome', smooth=False); cube(s * 1.137 - .006, s * 1.137 + .006, -.44, -.36, 1.88, 1.92, 'glow_amber', .004)
        for z in np.arange(1.30, 3.0, .11): bolt((s * 1.135, -.585, z), (s, 0, 0), .0075, 'truck')
        # Steps one can stand on, straps round the tank, a box for the batteries
        for z, c, w in ((.62, 1.05, .15), (.94, 1.02, .13)):
            for i in range(9): cube(s * c - w, s * c + w, .17 + i * .12, .20 + i * .12, z, z + .006, 'gunmetal', 0)
        for y in (-1.12, -.62, -.18): lathe((s * .98, y - .022, .8), (s * .98, y + .022, .8), [(0, .297), (1, .297)], 'black', 40)
        lathe((s * 1.13, -.34, 1.05), (s * 1.16, -.34, 1.09), [(0, .05), (.3, .058), (1, .05)], 'chrome', 16)
        # The stacks: a shield with slots
        for z in np.linspace(1.98, 2.98, 9): [cube(s * 1.02 + math.cos(a) * .111 - .004, s * 1.02 + math.cos(a) * .111 + .004, -.86 + math.sin(a) * .111 - .012, -.86 + math.sin(a) * .111 + .012, z, z + .075, 'black', 0, rot=None) for a in ((0 if s > 0 else math.pi), (.9 if s > 0 else math.pi - .9), (-.9 if s > 0 else math.pi + .9))]
        [lathe((s * 1.02, -.86, z), (s * 1.02, -.86, z + .02), [(0, .117), (1, .117)], 'steel', 32) for z in (1.80, 3.04)]
        cube(s * .92 - .24, s * .92 + .24, -3.93, -3.90, .22, .98, 'rubber', .008); cube(s * .92 - .20, s * .92 + .20, -3.945, -3.93, .28, .36, 'chrome', .006); small('BACK OFF', .13, (s * .92, -3.934, .62), (90, 0, 0), 'cream', 'Anton.ttf', depth=.001)
    # Lamps on the roof in sockets; a seam and rivets round the roof
    for x in (-.8, -.4, 0, .4, .8): loft([[(x + math.cos(t) * r * 1.25, y, 3.262 + math.sin(t) * r * .8) for t in np.linspace(0, math.pi, 9)] for y, r in ((1.08, .01), (1.14, .040), (1.21, .050), (1.235, .050))], 'chrome')
    # Between cab and trailer: a deck, its light, and lines for air and power
    cube(-.80, .80, -1.46, -.68, 1.13, 1.16, 'gunmetal', .006); [cube(-.78, .78, y, y + .012, 1.16, 1.168, 'steel', 0) for y in np.arange(-1.42, -.70, .07)]
    for x, m in ((-.22, 'red'), (0, 'carblue'), (.22, 'black')): coil([(x, -.68, 2.20), (x * 1.1, -.86, 1.86), (x * 1.2, -1.08, 1.74), (x * 1.1, -1.30, 1.86), (x, -1.48, 2.10)], .034, .0085, m, 17); rod((x, -.66, 2.20), (x, -.70, 2.20), .03, 'chrome', seg=12); rod((x, -1.50, 2.10), (x, -1.46, 2.10), .03, 'chrome', seg=12)
    lathe((0, -.66, 2.62), (0, -.72, 2.60), [(0, .05), (.5, .07), (1, .066)], 'chrome', 18)

# ---------------------------------------------------------------- wheels. They turn round x, out is +x

def tyre(r=.52, w=.21):
    lathe((-w, 0, 0), (w, 0, 0), [(0, r * .62), (.03, r * .80), (.045, r * .815), (.055, r * .80), (.09, r * .925), (.17, r * .965), (.83, r * .965), (.91, r * .925), (.945, r * .80), (.955, r * .815), (.97, r * .80), (1, r * .62)], 'tyre', 72)
    for i in range(26):  # blocks: two rows in the middle, two on the shoulders
        a = i / 26 * math.tau
        for x, half, turn_ in ((-.155, .036, 0), (-.052, .042, .5), (.052, .042, 0), (.155, .036, .5)):
            t = a + turn_ / 26 * math.tau; o = cube(-half, half, -.044, .044, -.012, .0, 'tyre', 0); o.matrix_world = Matrix.Rotation(t, 4, 'X') @ Matrix.Translation((x, 0, r + .0005)) @ Matrix.Rotation(.10 * (1 if x > 0 else -1), 4, 'Z')
    lathe((w * .60, 0, 0), (w * 1.02, 0, 0), [(0, r * .28), (.10, r * .53), (.5, r * .585), (.92, r * .615), (1, r * .640), (1, r * .60), (.86, r * .575), (.3, r * .52)], 'chrome', 44, cap=False)  # the rim's bowl
    lathe((w * .66, 0, 0), (w * .90, 0, 0), [(0, r * .50), (.5, r * .42), (1, r * .30), (1, .0)], 'chrome', 40, cap=False)
    for i in range(8): a = (i + .5) / 8 * math.tau; rod((w * .74, math.cos(a) * r * .42, math.sin(a) * r * .42), (w * .825, math.cos(a) * r * .42, math.sin(a) * r * .42), r * .060, 'black', seg=12)
    for i in range(10): a = i / 10 * math.tau; rod((w * .86, math.cos(a) * r * .265, math.sin(a) * r * .265), (w * 1.00, math.cos(a) * r * .265, math.sin(a) * r * .265), .0145, 'steel', .008, seg=6)
    lathe((w * .88, 0, 0), (w * 1.36, 0, 0), [(0, r * .20), (.3, r * .185), (.72, r * .165), (.90, r * .13), (1, r * .045)], 'chrome', 24)

# ---------------------------------------------------------------- inside

NOTE = (.235, 1.065, 2.145)
def dial(c, r, marks, m='glow_dial', nums=None, n=Vector((0, -.94, .34)), big=True):
    c = Vector(c); X = Vector((1, 0, 0)); Y = n.cross(X).normalized(); lathe(c - n * .002, c + n * .010, [(0, r * 1.13), (.7, r * 1.13), (1, r * 1.02)], 'chrome', 30); rod(c, c + n * .0118, r, 'black', seg=32); rot = (math.degrees(math.atan2(-n.y, n.z)), 0, 0)
    for k in range(marks):
        t = math.radians(225 - 270 * k / (marks - 1)); u = X * math.cos(t) + Y * math.sin(t); long = k % 2 == 0; pipe([c + n * .0135 + u * r * (.74 if long else .82), c + n * .0135 + u * r * .92], .0014 if big else .0010, m if k < marks - 2 or not big else 'glow_mark', smooth=False)
        if nums and long and k // 2 < len(nums): small(nums[k // 2], r * .23, c + n * .0130 + u * r * .57, rot, m, depth=.0003)

def dash_more():
    kind('dash')
    # A panel of wood with lamps and switches, and a seam along the padding
    cube(-.205, 1.04, 1.046, 1.064, 1.52, 1.845, 'wood', .006); cube(-1.04, -.90, 1.046, 1.064, 1.52, 1.93, 'wood', .006)
    for x in np.arange(-1.02, 1.03, .030): cube(x, x + .016, 1.0865, 1.0885, 2.0345, 2.0375, 'thread', 0, rot=(-32, 0, 0))
    for x in np.arange(-.84, -.26, .026): cube(x, x + .014, .9915, .9935, 2.1735, 2.1765, 'thread', 0)
    dial((-.68, .992, 2.125), .072, 21, nums=('0', '10', '20', '30', '40', '50', '60', '70', '80', '90', '100')); dial((-.42, .992, 2.125), .072, 13, nums=('0', '4', '8', '12', '16', '20', '24')); dial((-.55, .992, 2.17), .034, 5, big=False)
    small('MPH', .013, (-.68, .9745, 2.094), (70, 0, 0), 'glow_dial', depth=.0003); small('RPM x100', .011, (-.42, .9745, 2.094), (70, 0, 0), 'glow_dial', depth=.0003)
    for i, (x, m) in enumerate(((-.598, 'glow_tell_green'), (-.574, 'glow_tell_amber'), (-.526, 'glow_tell_red'), (-.502, 'glow_tell_amber'))): rod((x, .990, 2.098), (x, .976, 2.103), .0062, m, seg=10)
    # Tape deck, four small dials, heater, ashtray
    cube(-.10, .28, .903, .945, 1.85, 1.955, 'black', .008); cube(-.088, .268, .897, .904, 1.862, 1.944, 'gunmetal', .004); cube(-.03, .15, .892, .898, 1.905, 1.938, 'glow_tape', .002); small('98.7 FM', .027, (.06, .8915, 1.9205), (90, 0, 0), 'glow_dial', depth=.0004); cube(-.02, .14, .893, .898, 1.872, 1.892, 'black', .002); [cube(-.018 + i * .032, .008 + i * .032, .889, .894, 1.875, 1.889, 'steel', .002) for i in range(5)]
    for x in (-.060, .215): lathe((x, .898, 1.905), (x, .872, 1.905), [(0, .021), (.7, .019), (1, .017)], 'chrome', 20); cube(x - .0015, x + .0015, .869, .873, 1.908, 1.921, 'black', 0)
    for i, (x, z) in enumerate(((-.07, 1.775), (.045, 1.775), (.16, 1.775), (.275, 1.775))): dial((x, .921 - .0, z), .036, 7, big=False, n=Vector((0, -.998, .05))); t = math.radians((120, 60, 95, 40)[i]); c = Vector((x, .907, z + .001)); pipe([c, c + Vector((math.cos(t) * .026, 0, math.sin(t) * .026))], .0014, 'glow_red', smooth=False)
    for i in range(3): cube(-.09, .24, .912, .918, 1.672 - i * .030, 1.680 - i * .030, 'black', .001); rod((-.04 + (i * 97 % 21) * .01, .916, 1.676 - i * .03), (-.04 + (i * 97 % 21) * .01, .893, 1.676 - i * .03), .0085, 'chrome', seg=10)
    cube(-.06, .22, .903, .925, 1.515, 1.585, 'steel', .006); cube(.05, .11, .897, .905, 1.56, 1.57, 'chrome', .002)
    for i in range(9): x = .42 + i * .066; lathe((x, 1.046, 1.765), (x, 1.038, 1.765), [(0, .016), (1, .014)], 'chrome', 12); lathe((x, 1.042, 1.765), (x, 1.012, 1.765 + (.014 if i * 7 % 3 else -.014)), [(0, .0042), (1, .0062)], 'chrome', 8); cube(x - .018, x + .018, 1.0435, 1.0465, 1.722, 1.733, 'signwhite', 0); rod((x, 1.046, 1.803), (x, 1.040, 1.803), .0065, ('glow_tell_green', 'glow_tell_red', 'glow_tell_amber')[i * 5 % 3] if i % 2 == 0 else 'black', seg=8)
    cube(.46, 1.0, 1.030, 1.050, 1.545, 1.700, 'dash', .012); cube(.69, .77, 1.020, 1.034, 1.672, 1.690, 'chrome', .004)  # glove box
    # The stick's gaiter and knob, pedals
    lathe((-.12, .82, 1.24), (-.122, .795, 1.40), [(0, .085), (.3, .062), (.34, .068), (.62, .044), (.66, .05), (1, .018)], 'rubber', 20)
    for x, w in ((-.72, .045), (-.52, .05), (-.36, .035)): cube(x - w, x + w, 1.005, 1.025, 1.33, 1.47, 'rubber', .006, rot=(-28, 0, 0)); rod((x, 1.03, 1.42), (x, 1.12, 1.55), .012, 'steel', seg=8); [cube(x - w * .8, x + w * .8, 1.0, 1.004, 1.35 + i * .03, 1.358 + i * .03, 'steel', 0, rot=None) for i in range(0)]
    # The EMP's remote: a case with corners, buttons, a lamp, an aerial; held down with tape. And somebody's note
    M = Matrix.Translation((.07, 1.14, 2.235)) @ Euler([math.radians(a) for a in (-14, 0, -8)]).to_matrix().to_4x4()
    def on(o): o.matrix_world = M @ (Matrix.Translation(o.location) @ o.rotation_euler.to_matrix().to_4x4()); return o
    kind('device')
    for sx in (-1, 1):
        for sz in (-1, 1): on(cube(sx * .184 - .016, sx * .184 + .016, -.046, .044, sz * .109 - .016, sz * .109 + .016, 'yellow', .005))
    [on(cube(-.155 + i * .024, -.139 + i * .024, -.0435, -.0395, -.1145, -.1025, 'signwhite' if i != 3 else 'red', .002)) for i in range(7)]; on(cube(.150, .164, -.0445, -.039, -.114, -.103, 'glow_red', .001))
    for i in range(9): u = -.165 + i * .038; on(raw('hazard', [(u, -.0415, .1015), (u + .018, -.0415, .1015), (u + .028, -.0415, .1145), (u + .010, -.0415, .1145)], [(0, 1, 2, 3)], 'yellow'))
    on(rod((.168, .02, .11), (.185, .03, .30), .004, 'black', .0022, seg=8)); on(rod((.185, .03, .30), (.1855, .031, .312), .006, 'black', seg=8))
    for x, a in ((-.145, 6), (.265, -9)): cube(x - .030, x + .030, 1.02, 1.30, 2.122, 2.1265, 'tape', 0, rot=(4, 0, a)); 
    kind('stuff'); n = Matrix.Translation((.395, 1.118, 2.165)) @ Euler((math.radians(66), math.radians(4), math.radians(-7))).to_matrix().to_4x4()
    o = cube(-.062, .062, -.050, .050, -.0006, .0006, 'note', 0); o.matrix_world = n
    for i, t in enumerate(('KEEP IT', 'OVER 30!!')): o = small(t, .036, (0, .017 - i * .036, .0012), (0, 0, 0), 'ink'); o.matrix_world = n @ Matrix.Translation((0, .017 - i * .036, .0012))
    # What is lying about on top: a paper cup, a map, tickets, sunglasses
    lathe((.95, 1.42, 2.125), (.95, 1.42, 2.235), [(0, .030), (.02, .031), (.96, .040), (1, .042)], 'paper', 22); lathe((.95, 1.42, 2.150), (.95, 1.42, 2.205), [(0, .0345), (1, .0395)], 'cardboard', 22); lathe((.95, 1.42, 2.233), (.95, 1.42, 2.245), [(0, .0425), (.6, .043), (1, .034)], 'black', 22)
    for i, (x, y, a) in enumerate(((.66, 1.62, 12), (.60, 1.66, -14), (-.80, 1.58, 24))): cube(x - .13, x + .13, y - .085, y + .085, 2.127 + i * .004, 2.1295 + i * .004, 'paper', 0, rot=(1, 0, a)); [cube(x - .10, x + .10 - (j % 3) * .03, y - .06 + j * .022, y - .053 + j * .022, 2.1298 + i * .004, 2.1302 + i * .004, 'ink' if i != 1 else 'signgreen', 0, rot=(1, 0, a), at=(x - math.sin(math.radians(a)) * (-.056 + j * .022) , y + math.cos(math.radians(a)) * (-.056 + j * .022), 2.1302 + i * .004)) for j in range(6)]
    # The bobblehead's body: it stands by the pillar
    lathe((-.925, 1.38, 2.118), (-.925, 1.38, 2.132), [(0, .030), (1, .027)], 'wood', 20); lathe((-.925, 1.385, 2.13), (-.925, 1.378, 2.188), [(0, .024), (.35, .026), (.8, .016), (1, .010)], 'mule', 16); [lathe((-.925 + s * .014, 1.366, 2.168), (-.925 + s * .016, 1.358, 2.131), [(0, .007), (.8, .006), (1, .008)], 'mule', 8) for s in (-1, 1)]; lathe((-.925, 1.378, 2.180), (-.925, 1.377, 2.190), [(0, .0155), (1, .0150)], 'red', 14)

def charm():
    """Hangs from the roof; the top of its string is the origin. Two dice and a little tree."""
    kind('dash'); pipe([(0, 0, 0), (.004, 0, -.07), (.022, 0, -.145)], .0014, 'black', smooth=False); pipe([(0, 0, 0), (-.006, .004, -.06), (-.024, .006, -.105)], .0014, 'black', smooth=False)
    for p, a, b in (((.022, 0, -.168), 24, 12), ((-.026, .006, -.129), -18, 31)):
        M = Matrix.Translation(p) @ Euler((math.radians(a), math.radians(b), math.radians(a * 2))).to_matrix().to_4x4(); h = .024; o = cube(-h, h, -h, h, -h, h, 'dice', .0085); o.matrix_world = M
        for ax, sgn, dots in ((0, 1, 1), (0, -1, 6), (1, 1, 2), (1, -1, 5), (2, 1, 3), (2, -1, 4)):
            for u, v in {1: [(0, 0)], 2: [(-1, -1), (1, 1)], 3: [(-1, -1), (0, 0), (1, 1)], 4: [(-1, -1), (1, 1), (-1, 1), (1, -1)], 5: [(-1, -1), (1, 1), (-1, 1), (1, -1), (0, 0)], 6: [(-1, -1), (1, 1), (-1, 1), (1, -1), (-1, 0), (1, 0)]}[dots]:
                c = [0, 0, 0]; c[ax] = sgn * h; c[(ax + 1) % 3] = u * .0115; c[(ax + 2) % 3] = v * .0115; d = list(c); d[ax] = sgn * (h + .0008); rod(M @ Vector(c), M @ Vector(d), .0038, 'ink', seg=8)
    M = Matrix.Translation((.052, .012, -.120)) @ Matrix.Rotation(.5, 4, 'Z'); o = prism([(0, .040), (.012, .020), (.007, .020), (.019, .0), (.011, .0), (.026, -.024), (.005, -.024), (.005, -.036), (-.005, -.036), (-.005, -.024), (-.026, -.024), (-.011, .0), (-.019, .0), (-.007, .020), (-.012, .020)], 'y', -.0012, .0012, 'green', 0); o.matrix_world = M; pipe([(0, 0, 0), (.030, .006, -.04), (.052, .012, -.082)], .0009, 'gauze', smooth=False)

def nodder():
    """The bobblehead's head: a mule. The spring is at the origin, it looks towards -y, at the driver."""
    kind('dash'); lathe((0, 0, .0), (0, 0, .012), [(0, .004), (1, .004)], 'steel', 8); lathe((0, .018, .032), (0, -.046, .016), [(0, .010), (.18, .020), (.45, .021), (.72, .0165), (.92, .017), (1, .011)], 'mule', 18); lathe((0, -.030, .0205), (0, -.0475, .0155), [(0, .0172), (.7, .0178), (1, .0118)], 'muzzle', 16)
    for s in (-1, 1): lathe((s * .011, .008, .046), (s * .022, .016, .090), [(0, .005), (.45, .0085), (1, .0012)], 'mule', 10); lathe((s * .0165, -.012, .0325), (s * .0192, -.0145, .0338), [(0, .0052), (1, .0038)], 'eyewhite', 12); lathe((s * .0188, -.0143, .0336), (s * .0198, -.0153, .0340), [(0, .0026), (1, .0016)], 'black', 8); lathe((s * .006, -.0465, .020), (s * .0062, -.0482, .020), [(0, .0022), (1, .0016)], 'black', 6)
    [lathe((0, .012 + i * .004, .050 - i * .005), (0, .018 + i * .006, .066 - i * .006), [(0, .005), (1, .001)], 'hair_dark', 6) for i in range(4)]

def wheel_more():
    kind('wheel'); X = Vector((1, 0, 0)); Y = TILT.cross(X)
    for a in (28, 152, 270): ring(WHEEL, TILT, RIM, .0192, 'strap', a0=math.radians(a - 27) if a != 270 else math.radians(243), a1=math.radians(a + 27) if a != 270 else math.radians(297), k=14)
    for a in (200, 340, 90):
        t = math.radians(a - 4); u = X * math.cos(t) + Y * math.sin(t); side = TILT.cross(u).normalized()
        for s in (-1, 1): pipe([WHEEL - TILT * .030 + side * s * .020, WHEEL - TILT * .016 + u * RIM * .5 + side * s * .013, WHEEL + u * RIM * .97 + side * s * .009], .0048, 'chrome', smooth=False)
        [rod(WHEEL - TILT * .020 + u * RIM * f - TILT * .008, WHEEL - TILT * .020 + u * RIM * f + TILT * .010, .0075, 'chrome', seg=10) for f in (.42, .58, .74)]
    lathe(WHEEL + TILT * .010, WHEEL + TILT * .020, [(0, .047), (.5, .046), (1, .040)], 'chrome', 32); lathe(WHEEL + TILT * .018, WHEEL + TILT * .0245, [(0, .036), (1, .031)], 'red', 28)

def seat(x, inside=True):
    """Ribbed, with bolsters. Its back is a piece of its own for the driver's, as they'd look through it."""
    cube(x - .25, x + .25, -.34, .31, 1.34, 1.50, 'black', .03)
    for i in range(6): cube(x - .175 + i * .0583, x - .121 + i * .0583, -.28, .28, 1.535, 1.685, 'vinyl', .020)
    for s in (-1, 1): prism([(-.33, 1.50), (.30, 1.50), (.325, 1.56), (.30, 1.66), (.1, 1.705), (-.33, 1.72)], 'x', x + s * .225 - .048, x + s * .225 + .048, 'vinyl_dark', .03)
    cube(x - .20, x + .20, .27, .325, 1.50, 1.665, 'vinyl_dark', .03)
def seat_back(x):
    M = Matrix.Translation((x, -.40, 1.66)) @ Matrix.Rotation(math.radians(8), 4, 'X'); all_ = []
    with new() as n:
        for i in range(6): cube(-.175 + i * .0583, -.121 + i * .0583, -.05, .070, .02, .70, 'vinyl', .020)
        for s in (-1, 1): prism([(-.09, .0), (.085, .0), (.115, .12), (.105, .48), (.07, .70), (-.03, .76), (-.09, .74)], 'x', s * .222 - .046, s * .222 + .046, 'vinyl_dark', .03)
        cube(-.20, .20, -.09, -.02, .0, .76, 'black', .03); cube(-.20, .20, -.07, .065, .695, .765, 'vinyl_dark', .03); cube(-.135, .135, -.065, .045, .81, 1.0, 'vinyl_dark', .045); [cube(-.10 + i * .07, -.04 + i * .07, .030, .058, .835, .975, 'vinyl', .018) for i in range(3)]; [rod((s * .07, -.02, .74), (s * .07, -.02, .84), .008, 'chrome', seg=8) for s in (-1, 1)]
    for o in n.objs: o.matrix_world = M @ (Matrix.Translation(o.location) @ o.rotation_euler.to_matrix().to_4x4())

def inside():
    kind('dash')
    # The back wall and the corners are padded; a curtain rail, a cap on a hook, a fire extinguisher
    for i in range(7):
        for k in range(4): x = -1.0 + i * .2865; cube(x, x + .281, -.560, -.528, 1.46 + k * .375, 1.829 + k * .375, 'vinyl', .016); bolt((x + .1405, -.528, 1.644 + k * .375), (0, 1, 0), .010, 'chrome') if k else None
    for s in (-1, 1): cube(s * 1.045 - .006, s * 1.045 + .006, -.55, -.07, 1.28, 2.98, 'vinyl', .004); cube(s * 1.04 - .012, s * 1.04 + .012, -.53, -.10, 2.10, 2.14, 'chrome', .004)
    cube(-1.04, 1.04, -.55, 1.6, 1.241, 1.262, 'mat', .004); [cube(x - .2, x + .2, .42, .98, 1.262, 1.272, 'rubber', .01) for x in (-.55, .6)]; [cube(x - .18, x + .18, .46 + i * .07, .48 + i * .07, 1.272, 1.280, 'rubber', 0) for x in (-.55, .6) for i in range(7)]
    lathe((.93, -.44, 1.27), (.93, -.44, 1.62), [(0, .058), (.03, .062), (.85, .062), (.95, .035), (1, .024)], 'red', 24); lathe((.93, -.44, 1.40), (.93, -.44, 1.50), [(0, .0632), (1, .0632)], 'signwhite', 24); pipe([(.93, -.44, 1.62), (.95, -.40, 1.68), (.985, -.37, 1.60), (.99, -.37, 1.44)], .009, 'black')
    lathe((-.16, -.50, 2.44), (-.16, -.47, 2.55), [(0, .078), (.5, .074), (.85, .05), (1, .01)], 'carblue', 20); prism([(-.235, 2.44), (-.085, 2.44), (-.10, 2.40), (-.16, 2.385), (-.22, 2.40)], 'y', -.44, -.428, 'carblue', .004); cube(-.20, -.12, -.431, -.425, 2.455, 2.495, 'signwhite', .002) if 0 else None
    seat(.6); seat_back(.6); seat(-.55)
    kind('truck')  # on the doors, so that it goes with them
    for s in (-1, 1):
        x = s * 1.030
        cube(x - .010, x + .010, .06, 1.24, 1.33, 1.84, 'vinyl', .008); [cube(s * 1.018 - .004, s * 1.018 + .004, .09 + i * .125, .185 + i * .125, 1.60, 1.82, 'vinyl_dark', .004) for i in range(9)]
        cube(s * .99 - .038, s * .99 + .038, .14, .90, 1.845, 1.905, 'vinyl_dark', .024); cube(s * .985 - .028, s * .985 + .028, .20, 1.10, 1.335, 1.50, 'vinyl_dark', .012); cube(s * .985 - .022, s * .985 + .022, .22, 1.08, 1.49, 1.515, 'black', .004)
        cube(s * .995 - .010, s * .995 + .010, .50, .74, 1.44, 1.58, 'paper', 0, rot=(6, 4 * s, 0)); cube(s * .972 - .006, s * .972 + .006, .76, .90, 1.44, 1.555, 'signgreen', 0, rot=(-9, 0, 0))
        lathe((s * 1.018, .98, 1.70), (s * 1.000, .98, 1.70), [(0, .018), (1, .016)], 'chrome', 14); pipe([(s * .998, .98, 1.70), (s * .990, .93, 1.64), (s * .985, .895, 1.605)], .0075, 'chrome', smooth=False); lathe((s * .990, .895, 1.605), (s * .955, .895, 1.605), [(0, .011), (1, .013)], 'black', 12)
        lathe((s * 1.018, 1.13, 1.64), (s * 1.005, 1.13, 1.64), [(0, .072), (.7, .070), (1, .060)], 'black', 24); [cube(s * 1.004 - .002, s * 1.004 + .002, 1.075, 1.185, 1.60 + i * .014, 1.605 + i * .014, 'steel', 0) for i in range(6)]
        cube(s * 1.045 - .030, s * 1.045 + .030, -.03, 1.31, 2.140, 2.172, 'vinyl_dark', .014)

def overhead():
    """Under the roof: the radio with its microphone, visors with what is stuck behind them, a lamp."""
    kind('dash')
    with new() as n:
        cube(-.02, .30, 1.06, 1.27, 2.905, 2.985, 'black', .010); cube(-.008, .288, 1.052, 1.062, 2.915, 2.975, 'gunmetal', .004); cube(.03, .10, 1.046, 1.053, 2.928, 2.963, 'glow_tape', .001); small('19', .036, (.065, 1.0455, 2.945), (90, 0, 0), 'glow_red', 'BarlowCondensed-Bold.ttf', depth=.0004)
        for x, r_ in ((.145, .013), (.185, .013), (.245, .019)): lathe((x, 1.053, 2.945), (x, 1.030, 2.945), [(0, r_), (.8, r_ * .9), (1, r_ * .75)], 'chrome', 16)
        cube(.262, .276, 1.047, 1.053, 2.95, 2.958, 'glow_tell_green', 0); cube(.315, .350, 1.10, 1.145, 2.86, 2.965, 'black', .012); [cube(.3485, .3515, 1.108 + i * .008, 1.111 + i * .008, 2.89, 2.94, 'steel', 0) for i in range(4)]; coil([(.332, 1.12, 2.86), (.318, 1.11, 2.74), (.285, 1.10, 2.69), (.262, 1.10, 2.74), (.262, 1.12, 2.90)], .0105, .0028, 'black', 20)
    bpy.context.view_layer.update(); M = Matrix.Translation((.30, 1.215, 2.99)) @ Matrix.Scale(.62, 4) @ Matrix.Translation((-.14, -1.06, -2.985))  # small, and far up: one has to see who climbs about out there
    for o in n.objs: o.matrix_world = M @ o.matrix_world
    # Behind the driver's visor: a photo, a pen, a toll ticket; behind the other a map
    for x0, w, h, m, a in ((-.74, .075, .055, 'paper', 5), (-.585, .05, .07, 'cardboard', -7), (.47, .11, .05, 'paper', 3)): cube(x0 - w / 2, x0 + w / 2, 1.196, 1.198, 2.905 - h, 2.935, m, 0, rot=(16, a, 0))
    cube(-.770, -.712, 1.1915, 1.1935, 2.862, 2.898, 'sky', 0, rot=(16, 5, 0)); rod((-.49, 1.205, 2.952), (-.475, 1.190, 2.845), .0042, 'red', seg=8); [pipe([(x - .24, 1.305, 2.965), (x + .24, 1.305, 2.965)], .006, 'chrome', smooth=False) for x in (-.55, .55)]
    cube(-.70, -.40, -.05, .02, 2.965, 2.986, 'chrome', .006); cube(-.69, -.41, -.045, .015, 2.960, 2.967, 'glow_lamp', .003)
    for s in (-1, 1): pipe([(s * 1.02, .18, 2.965), (s * 1.0, .22, 2.915), (s * 1.0, .62, 2.915), (s * 1.02, .66, 2.965)], .012, 'vinyl_dark', smooth=False)

# ---------------------------------------------------------------- the trailer

X, Y0, Y1, Z0, Z1 = 1.3, -13.6, -1.5, 1.18, 4.0
def band_(z0, z1, m, y0=Y0 + .02, y1=Y1 - .02, slope=0.):
    """A painted stripe along both sides, over the ribs and between them."""
    ys = [y0]
    for y in np.arange(Y0 + .3, Y1, .42): ys += [e for e in (y - .035, y + .035) if y0 < e < y1]
    ys.append(y1); v, f = [], []
    for a, b in zip(ys, ys[1:]):
        mid = (a + b) / 2; rib = min(abs(mid - y) for y in np.arange(Y0 + .3, Y1, .42)) < .03; x = X + (.0192 if rib else .0012)
        for s in (-1, 1): n = len(v); za, zb = (a - y0) * slope, (b - y0) * slope; q = [(s * x, a, z0 + za), (s * x, b, z0 + zb), (s * x, b, z1 + zb), (s * x, a, z1 + za)]; v += q if s > 0 else q[::-1]; f.append((n, n + 1, n + 2, n + 3))
    return raw('band', v, f, m)

def trailer_more():
    kind('trailer')
    band_(1.62, 1.80, 'stripe_red'); band_(1.84, 1.89, 'stripe_red'); band_(3.62, 3.68, 'stripe_red')
    for s in (-1, 1):  # red and white, for lamps to find, and bolts along the lower rail; placards
        for i, y in enumerate(np.arange(Y0 + .1, Y1 - .25, .29)): cube(s * 1.3515 - .0008, s * 1.3515 + .0008, y, y + .27, Z0 + .070, Z0 + .108, 'stripe_red' if i % 2 else 'signwhite', 0)
        for y, t in ((-2.55, '3'), (-12.75, '3')):
            c = Vector((s * 1.325, y, 2.45)); o = cube(-.14, .14, -.0025, .0025, -.14, .14, 'red', .0); o.matrix_world = Matrix.Translation(c) @ Matrix.Rotation(math.radians(90 * s), 4, 'Z') @ Matrix.Rotation(math.radians(45), 4, 'Y'); o = cube(-.125, .125, -.0032, .0032, -.125, .125, 'signwhite', 0); o.matrix_world = Matrix.Translation(c) @ Matrix.Rotation(math.radians(90 * s), 4, 'Z') @ Matrix.Rotation(math.radians(45), 4, 'Y'); small('Rx', .15, (s * 1.3295, y, 2.45), (90, 0, 90 * s), 'red', 'Anton.ttf')
        # Legs it stands on without its truck, tanks for air
        for z0, z1, w in ((.45, 1.18, .055), (.36, .5, .045)): cube(s * .80 - w, s * .80 + w, -4.35 - w, -4.35 + w, z0, z1, 'gunmetal', .008)
        cube(s * .80 - .13, s * .80 + .13, -4.48, -4.22, .33, .36, 'gunmetal', .006); lathe((s * .55, -9.9, .95), (s * .55, -9.0, .95), [(0, .08), (.04, .13), (.96, .13), (1, .08)], 'gunmetal', 24); cube(s * .98 - .27, s * .98 + .27, -13.33, -13.30, .20, 1.05, 'rubber', .008); cube(s * .98 - .22, s * .98 + .22, -13.345, -13.33, .26, .33, 'chrome', .006)
    # The roof: sheets with a seam each, riveted to bows; a walkway down the middle that is rough; the number for helicopters
    for y in np.arange(Y0 + .6, Y1 - .2, 1.21): cube(-1.27, 1.27, y - .028, y + .028, Z1, Z1 + .0075, 'trailer_rail', .003); [bolt((x, y + d, Z1 + .0075), (0, 0, 1), .0095, 'steel') for x in np.linspace(-1.18, 1.18, 9) for d in (-.016,)]
    for s in (-1, 1): cube(s * .47 - .010, s * .47 + .010, Y0 + .25, -5.95, Z1, Z1 + .0095, 'yellow', 0); cube(s * .47 - .010, s * .47 + .010, -4.15, Y1 - .25, Z1, Z1 + .0095, 'yellow', 0)
    for a, b in ((Y0 + .25, -5.95), (-4.15, Y1 - .25)): cube(-.45, .45, a, b, Z1, Z1 + .0045, 'grit', 0)
    for t, y, z in (('417', -8.3, 1.55), ('HALCYON', -11.6, .62)): small(t, z, (0, y, Z1 + .0062), (0, 0, 0), 'cream', 'Anton.ttf', depth=.0015)
    # Round the EMP: stripes that warn, bolts, a cable to the cab
    for y0, y1, x0, x1 in ((-5.84, -5.66, -.72, .72), (-4.44, -4.26, -.72, .72), (-5.66, -4.44, -.72, -.57), (-5.66, -4.44, .57, .72)):
        cube(x0, x1, y0, y1, Z1, Z1 + .010, 'yellow', 0); wide = x1 - x0 > .5; L_ = (x1 - x0) if wide else (y1 - y0); w = (y1 - y0) if wide else (x1 - x0)
        for i in range(int(L_ / .16)): u = i * .16 + .02; q = [(u, 0), (u + .075, 0), (min(u + .075 + w * .55, L_), w), (min(u + w * .55, L_), w)]; raw('hazard', [(x0 + a, y0 + b, Z1 + .0112) if wide else (x1 - b, y0 + a, Z1 + .0112) for a, b in q], [(0, 1, 2, 3)], 'carblack')
    [bolt((x, y, Z1 + .05), (0, 0, 1), .014, 'steel') for x in (-.5, .5) for y in np.linspace(-5.53, -4.57, 5)]; small('DANGER  HIGH VOLTAGE', .105, (0, -4.60, Z1 + .0505), (0, 0, 0), 'yellow', 'Anton.ttf', depth=.001)
    for x, m in ((.16, 'black'), (.215, 'red')): pipe([(x, -4.5, Z1 + .02), (x, -4.2, Z1 + .012), (x + .36, -3.9, Z1 + .012), (x + .36, -1.75, Z1 + .012), (x + .36, -1.53, Z1 + .008)], .010, m)
    [cube(.50, .60, y - .012, y + .012, Z1, Z1 + .026, 'steel', .003) for y in (-3.4, -2.6, -1.9)]
    # Its front face, which one sees when climbing down to the cab
    for xx in np.linspace(-1.05, 1.05, 8): cube(xx - .022, xx + .022, Y1, Y1 + .016, Z0 + .1, Z1 - .15, 'trailer_rail', .005)
    for s in (-1, 1): cube(s * 1.2 - .04, s * 1.2 + .04, Y1, Y1 + .02, Z1 - .12, Z1 - .07, 'glow_amber', .004)

def back_more():
    kind('trailer')
    for s in (-1, 1):
        for xx in (.35, .90): [cube(s * xx - .05, s * xx + .05, -13.73, -13.66, z - .03, z + .03, 'steel', .008) for z in (1.42, 2.2, 3.0, 3.78)]; cube(s * xx - .015, s * xx + .015, -13.76, -13.73, 1.95, 2.2, 'steel', .006); 
        [cube(s * 1.29 - .035, s * 1.29 + .035, -13.69, -13.62, z - .06, z + .06, 'trailer_rail', .01) for z in (1.5, 2.3, 3.1, 3.7)]; [cube(s * 1.16 - .035, s * 1.16 + .035, -13.69, -13.66, z, z + .18, 'stripe_red' if i % 2 else 'signwhite', 0) for i, z in enumerate(np.arange(1.5, 3.6, .20))]
        [lathe((s * (.78 - i * .17), -13.72, 1.06), (s * (.78 - i * .17), -13.745, 1.06), [(0, .06), (1, .048)], ('glow_red', 'glow_amber')[i], 16) for i in range(2)]; cube(s * .62 - .04, s * .62 + .04, -13.58, -13.50, .48, 1.1, 'gunmetal', .01)
    cube(-1.2, 1.2, -13.66, -13.56, .44, .56, 'gunmetal', .012); [cube(-1.18 + i * .295, -1.18 + i * .295 + .145, -13.664, -13.66, .455, .545, 'stripe_red' if i % 2 else 'signwhite', 0) for i in range(8)]
    for x in (-.25, 0, .25): cube(x - .035, x + .035, -13.68, -13.62, 3.93, 3.97, 'glow_red', .006)
    cube(-.16, .16, -13.735, -13.725, 1.0, 1.13, 'signwhite', .003); small('EMP 0417', .082, (0, -13.738, 1.064), (90, 0, 0), 'carblue'); small("HOW'S MY DRIVING?", .15, (-.64, -13.663, 2.62), (90, 0, 0), 'carblack', 'Anton.ttf', depth=.002); small('555-0142', .22, (-.64, -13.663, 2.40), (90, 0, 0), 'stripe_red', 'Anton.ttf', depth=.002); small('STAY BACK', .20, (.64, -13.663, 2.62), (90, 0, 0), 'carblack', 'Anton.ttf', depth=.002); small('200 FEET', .20, (.64, -13.663, 2.38), (90, 0, 0), 'carblack', 'Anton.ttf', depth=.002)
