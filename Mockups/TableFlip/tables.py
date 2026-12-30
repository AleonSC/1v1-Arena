"""One table for every game: a stand with an axle at both ends, and halves that go back to back between them. A half is a game with the upper half of the frame round it, so any two fit.

Made with ../Garage's garage and its light:

    python3 tables.py around|pool|hockey|tennis|foosball|shuffle|stand [samples] [--small]
"""
import math, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); WHAT = sys.argv[1]; SMALL = '--small' in sys.argv; N = next((int(a) for a in sys.argv[2:] if a.isdigit()), 32)
os.environ.setdefault('DEN_WORK', os.path.join(HERE, 'work')); os.makedirs(os.environ['DEN_WORK'], exist_ok=True); sys.argv = ['garage.py', 'band']; sys.path.insert(0, os.path.join(HERE, '..', 'Garage'))
HOME = HERE; import garage, table
from garage import *  # noqa
from table import HL, HW, CUSHION, RAIL, HIGH, OUTX, OUTY, HOLES, drilled
from props import rounded

PLAIN = table.Table
MID = HIGH - 0.15        # the axle: what's above it is a half
INX, INY = HL + CUSHION, HW + CUSHION   # inside the rails
GOAL = 0.18              # half as wide as hockey's
WOOD, DARK, CLOTH = '#5a371f', '#3a2417', '#164a86'
R = lambda x, y: [(-x, -y), (x, -y), (x, y), (-x, y)]


def ringed(outline, inner, z0, z1, bevel=0.0, holes=()):
    """A flat shape with holes in it."""
    def solid(q, a, b):
        bm = bmesh.new(); f = bm.faces.new([bm.verts.new((x, y, a)) for x, y in q]); up = bmesh.ops.extrude_face_region(bm, geom=[f]); bmesh.ops.translate(bm, vec=(0, 0, b - a), verts=[v for v in up['geom'] if isinstance(v, bmesh.types.BMVert)])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new('s'); bm.to_mesh(me); bm.free(); return kit.temp(me)
    ob = solid(outline, z0, z1); cut = [solid(q, a, b) for q, a, b in [(inner, z0 - 0.1, z1 + 0.1)] * bool(inner) + list(holes)]
    for c in cut: k = ob.modifiers.new('b', 'BOOLEAN'); k.operation, k.object, k.solver = 'DIFFERENCE', c, 'EXACT'
    if bevel: k = ob.modifiers.new('r', 'BEVEL'); k.width, k.segments, k.limit_method, k.angle_limit = bevel, 2, 'ANGLE', math.radians(50)
    me = kit.evaluated(ob); [bpy.data.objects.remove(c) for c in cut]; return me


def frame(m, wood=WOOD, rails=True):
    """The rails and the apron below them, down to the middle."""
    if rails: m.add_mesh(ringed(rounded(2 * OUTX, 2 * OUTY, 0.075, 8), R(INX, INY), HIGH - 0.055, HIGH + 0.045, 0.006), 'Panel', wood, smooth=45)
    m.add_mesh(ringed(rounded(2 * OUTX - 0.05, 2 * OUTY - 0.05, 0.055, 8), R(INX + 0.05, INY + 0.05), MID, HIGH - 0.054, 0.0), 'Panel', shade(wood, 0.86), smooth=45)
    for s in (-1, 1):
        for x, w in ((-0.56, 0.86), (0.56, 0.86)): m.box((x, s * (OUTY - 0.026), HIGH - 0.103), (w, 0.012, 0.062), 'Panel', DARK, bevel=0.005)
        for y, w in ((-0.36, 0.30), (0.36, 0.30)): m.box((s * (OUTX - 0.026), y, HIGH - 0.103), (0.012, w, 0.062), 'Panel', DARK, bevel=0.005)
    m.box((0, 0, MID + 0.012), (2 * INX, 2 * INY, 0.02), 'Panel', BLACK)


def Pool():
    """The garage's own, without its legs and with the frame."""
    m = Model('Pool'); whole = PLAIN(CLOTH, WOOD, DARK); src = whole.objects(False)[1]
    for o in src:  # what's below the rails goes: the frame has that
        bm = bmesh.new(); bm.from_mesh(o.data); bm.verts.ensure_lookup_table(); seen, gone = set(), []
        for v in bm.verts:
            if v in seen: continue
            isle, todo = [], [v]; seen.add(v)
            while todo:
                q = todo.pop(); isle.append(q)
                for e in q.link_edges:
                    w = e.other_vert(q)
                    if w not in seen: seen.add(w); todo.append(w)
            if max(q.co.z for q in isle) < HIGH - 0.022 and not (o.name.split('.')[0].endswith('Rubber')): gone += isle
        bmesh.ops.delete(bm, geom=gone, context='VERTS'); bm.to_mesh(o.data); bm.free()
    frame(m, rails=False); return src + m.objects(False)[1]


def Hockey():
    m = Model('Hockey'); RED, BLUE, ICE = '#c8322c', '#1d4fae', '#e9edf0'; z = HIGH + 0.0006
    m.add_mesh(ringed(rounded(2 * OUTX, 2 * OUTY, 0.075, 8), R(INX, INY), HIGH - 0.055, HIGH + 0.045, 0.006, [(R(INX + 0.07, GOAL), HIGH - 0.2, HIGH + 0.030)]), 'Panel', WOOD, smooth=45); frame(m, rails=False)
    m.box((0, 0, HIGH - 0.015), (2 * INX, 2 * INY, 0.03), 'Gloss', ICE)
    def ring(x, y, r, w, col, a0=0.0, a1=360.0, n=72):
        q = [math.radians(a0 + (a1 - a0) * i / n) for i in range(n + 1)]; bm = bmesh.new(); A, B = [[bm.verts.new((x + k * math.cos(a), y + k * math.sin(a), z)) for a in q] for k in (r - w / 2, r + w / 2)]
        for i in range(n): bm.faces.new((A[i], B[i], B[i + 1], A[i + 1]))
        bm.normal_update(); m.add(bm, 'Gloss', col, smooth=0)
    line = lambda x, w, col: m.box((x, 0, z - 0.0005), (w, 2 * INY, 0.001), 'Gloss', col)
    line(0, 0.016, RED); [line(s * 0.36, 0.022, BLUE) for s in (-1, 1)]; ring(0, 0, 0.17, 0.010, BLUE); m.cyl((0, 0, z), 0.020, 0.0012, 'Gloss', BLUE, seg=32)
    for s in (-1, 1):
        ring(s * INX, 0, 0.27, 0.010, RED, 90 if s > 0 else -90, 270 if s > 0 else 90, 48)
        for t in (-1, 1): ring(s * 0.70, t * 0.29, 0.095, 0.008, RED); m.cyl((s * 0.70, t * 0.29, z), 0.016, 0.0012, 'Gloss', RED, seg=24)
        # The goal: black inside, with a steel lip.
        m.box((s * (INX + 0.034), 0, HIGH - 0.03), (0.07, 2 * GOAL, 0.004), 'Paint', '#08080a'); m.box((s * (INX + 0.069), 0, HIGH), (0.004, 2 * GOAL, 0.062), 'Paint', '#08080a'); m.box((s * (INX - 0.001), 0, HIGH + 0.0385), (0.005, 2 * GOAL + 0.03, 0.013), 'Steel', '#c9ced2', bevel=0.001)
        m.box((0, s * (INY - 0.003), HIGH + 0.018), (2 * INX, 0.006, 0.036), 'Steel', '#c9ced2', bevel=0.0015); [m.box((s * (INX - 0.003), t * (GOAL + (INY - GOAL) / 2), HIGH + 0.018), (0.006, INY - GOAL, 0.036), 'Steel', '#c9ced2', bevel=0.0015) for t in (-1, 1)]
    k = 0.052; nx, ny = int(INX / k), int(INY / k)  # where the air comes out
    for i in range(-nx, nx + 1):
        for j in range(-ny, ny + 1): m.cyl((i * k, j * k, z + 0.0004), 0.0022, 0.0004, 'Paint', '#8b949b', seg=6)
    return m.objects(False)[1]


def Tennis():
    m = Model('Tennis'); frame(m); z = HIGH + 0.0455; X, Y = OUTX + 0.02, OUTY + 0.02
    for s in (-1, 1): m.box((s * (X / 2 + 0.001), 0, z + 0.009), (X - 0.003, 2 * Y, 0.018), 'Paint', '#1b6b4f', bevel=0.003)
    z += 0.018
    for s in (-1, 1): m.box((0, s * (Y - 0.009), z), (2 * X, 0.018, 0.001), 'Paint', WHITE); m.box((s * (X - 0.009), 0, z), (0.018, 2 * Y, 0.001), 'Paint', WHITE)
    m.box((0, 0, z), (2 * X, 0.005, 0.0011), 'Paint', WHITE); h = 0.125; W = Y + 0.05  # the net
    for s in (-1, 1): m.box((0, s * (Y + 0.012), z - 0.015), (0.05, 0.03, 0.055), 'Steel', '#3a3d42', bevel=0.004); m.cyl((0, s * W, z + h / 2 - 0.01), 0.006, h + 0.03, 'Steel', '#3a3d42', seg=12); m.box((0, s * (Y + 0.03), z - 0.01), (0.012, 0.05, 0.012), 'Steel', '#3a3d42')
    m.box((0, 0, z + h - 0.006), (0.005, 2 * W, 0.014), 'Paint', WHITE)
    for i in range(int(2 * W / 0.016)): m.box((0, -W + 0.016 * (i + 0.5), z + h / 2), (0.0012, 0.0016, h - 0.01), 'Paint', '#16302a')
    for j in range(7): m.box((0, 0, z + 0.006 + j * 0.016), (0.0012, 2 * W, 0.0016), 'Paint', '#16302a')
    for x, y, a, c in ((-0.55, 0.22, 35, '#b3282d'), (0.62, -0.18, 205, '#17171a')):  # bats and a ball
        q = Matrix.Translation((x, y, z + 0.006)) @ turn(z=a); keep, m.place = m.place, m.place @ q
        m.cyl((0, 0, 0), 0.078, 0.009, 'Panel', '#c79a62', seg=40); m.cyl((0, 0, 0.005), 0.077, 0.004, 'Rubber', c, seg=40); m.box((0.115, 0, 0.004), (0.10, 0.026, 0.020), 'Panel', '#b98650', bevel=0.007); m.place = keep
    m.ball((-0.36, 0.05, z + 0.020), 0.020, 'Gloss', '#f0932b', seg=24); return m.objects(False)[1]


def Foosball():
    m = Model('Foosball'); frame(m); low = HIGH - 0.075; FELT, LINE = '#2f8a3f', '#e8f2e4'
    m.box((0, 0, low - 0.01), (2 * INX, 2 * INY, 0.02), 'Paint', FELT); z = low + 0.0008
    for s in (-1, 1): m.box((0, s * (INY - 0.004), low + 0.05), (2 * INX, 0.008, 0.115), 'Paint', '#d9dccf'); m.box((s * (INX - 0.004), 0, low + 0.05), (0.008, 2 * INY, 0.115), 'Paint', '#d9dccf'); m.box((s * (INX - 0.0085), 0, low + 0.036), (0.004, 0.22, 0.07), 'Paint', '#0b0b0d'); m.box((s * (INX - 0.17), 0, z), (0.006, 0.52, 0.001), 'Paint', LINE); [m.box((s * (INX - 0.09), t * 0.26, z), (0.17, 0.006, 0.001), 'Paint', LINE) for t in (-1, 1)]
    m.box((0, 0, z), (0.006, 2 * INY, 0.001), 'Paint', LINE); m.ring((0, 0, z), 0.15, 0.003, 'Paint', LINE, seg=48, sides=4); m.ball((0.06, 0.05, low + 0.017), 0.017, 'Gloss', '#f3efe4', seg=20)
    rods = [(1, 0), (2, 0), (3, 1), (5, 0), (5, 1), (3, 0), (2, 1), (1, 1)]; top = HIGH + 0.012
    for i, (n, side) in enumerate(rods):
        x = (i - 3.5) * 0.258; col = ('#c8322c', '#1d4fae')[side]; s = -1 if side else 1; tilt = (8, -14, 5, 18, -9, 12, -6, 4)[i]
        m.cyl((x, 0, top), 0.0065, 2 * OUTY + 0.10, 'Steel', '#c9ced2', rot=(90, 0, 0), seg=12); m.cyl((x, s * (OUTY + 0.045), top), 0.0155, 0.085, 'Rubber', '#17171a', rot=(90, 0, 0), seg=16, bevel=0.004)
        for t in (-1, 1): m.cyl((x, t * (OUTY + 0.002), top), 0.014, 0.008, 'Steel', '#6d7176', rot=(90, 0, 0), seg=16)
        for k in range(n):
            y = (k - (n - 1) / 2) * (0.92 / n if n > 1 else 0) + (0.02, -0.03, 0.015, -0.01, 0.02, 0.03, -0.02, 0.01)[i]; keep, m.place = m.place, m.place @ Matrix.Translation((x, y, top)) @ turn(y=tilt)
            m.box((0, 0, 0.004), (0.026, 0.036, 0.050), 'Gloss', col, bevel=0.007); m.ball((0, 0, 0.044), 0.0145, 'Gloss', '#e6b48c', seg=16); m.box((0, 0, -0.038), (0.018, 0.026, 0.045), 'Gloss', '#f1ecdf', bevel=0.005); m.box((0.004, 0, -0.067), (0.028, 0.026, 0.018), 'Gloss', '#17171a', bevel=0.004); m.place = keep
    for s in (-1, 1):  # beads to keep score
        m.cyl((s * (OUTX - 0.05), 0, HIGH + 0.062), 0.003, 0.34, 'Steel', '#c9ced2', rot=(90, 0, 0), seg=8)
        for k in range(10): m.ball((s * (OUTX - 0.05), -0.15 + 0.022 * k + (0.07 if k > 6 else 0), HIGH + 0.062), 0.0105, 'Gloss', ('#1d4fae', '#c8322c')[s > 0], seg=12)
    return m.objects(False)[1]


def Shuffle():
    m = Model('Shuffle'); frame(m); low = HIGH - 0.03; W = INY - 0.10; m.box((0, 0, low - 0.02), (2 * INX, 2 * INY, 0.02), 'Cloth', '#17171a'); m.box((0, 0, HIGH - 0.02), (2 * INX - 0.05, 2 * W, 0.05), 'Wood', '#d9a866', bevel=0.004); z = HIGH + 0.0065
    for s in (-1, 1):
        for x in (0.42, 0.62, 0.84): m.box((s * x, 0, z), (0.008, 2 * W, 0.002), 'Paint', '#2a1710')
        for x, n in ((0.52, '1'), (0.73, '2'), (0.93, '3')): m.text(n, (s * x, 0, z), 0.12, 'Paint', '#7a2a1c', deep=0.002, rot=(0, 0, -90 * s))
        for t in (-1, 1): m.box((s * 0.20, t * W * 0.5, z), (0.05, 0.05, 0.002), 'Paint', '#7a2a1c', rot=(0, 0, 45))
    m.box((0, 0, z), (0.010, 2 * W, 0.002), 'Paint', '#7a2a1c')
    for x, y, c in ((0.90, 0.12, 0), (0.70, -0.16, 1), (0.60, 0.24, 1), (0.50, -0.02, 0), (0.98, -0.30, 1), (-0.86, 0.20, 0), (-0.86, -0.10, 1), (-0.80, 0.02, 0)): m.cyl((x, y, HIGH + 0.013), 0.030, 0.016, 'Steel', '#c9ced2', seg=32, bevel=0.003); m.cyl((x, y, HIGH + 0.023), 0.023, 0.006, 'Gloss', ('#c8322c', '#1d4fae')[c], seg=28, bevel=0.002)
    return m.objects(False)[1]


POST = 0.26; AX = OUTX + 0.075   # where the posts are along the end, and how far out
def Stand():
    """Its feet, and what goes up with the table."""
    out = []; m = Model('Feet')
    for s in (-1, 1):
        m.box((s * AX, 0, 0.050), (0.10, 1.06, 0.075), 'Panel', WOOD, bevel=0.014)
        for t in (-1, 1): m.box((s * AX, t * 0.47, 0.012), (0.12, 0.11, 0.024), 'Rubber', '#17171a', bevel=0.004); m.box((s * AX, t * POST, 0.270), (0.080, 0.090, 0.38), 'Panel', WOOD, bevel=0.010); m.box((s * AX, t * POST, 0.455), (0.090, 0.100, 0.022), 'Steel', BRASS, bevel=0.004)
        m.box((s * AX, 0, 0.24), (0.035, 2 * POST, 0.11), 'Panel', DARK, bevel=0.006)
    out.append(m); m = Model('Yoke')
    for s in (-1, 1):
        m.box((s * AX, 0, MID), (0.070, 2 * POST + 0.14, 0.125), 'Panel', WOOD, bevel=0.012); [m.cyl((s * AX, t * POST, MID - 0.21), 0.024, 0.32, 'Steel', '#c9ced2', seg=20) for t in (-1, 1)]
        m.cyl((s * (AX + 0.040), 0, MID), 0.055, 0.016, 'Steel', BRASS, rot=(0, 90, 0), seg=36, bevel=0.004); m.cyl((s * (OUTX + 0.020), 0, MID), 0.040, 0.07, 'Steel', BRASS, rot=(0, 90, 0), seg=28)
        for k in range(6): a = k * math.tau / 6; m.cyl((s * (AX + 0.049), 0.038 * math.cos(a), MID + 0.038 * math.sin(a)), 0.006, 0.006, 'Steel', '#6d5224', rot=(0, 90, 0), seg=6)
    out.append(m); return [o.objects(False)[1] for o in out]


KINDS = dict(pool=Pool, hockey=Hockey, tennis=Tennis, foosball=Foosball, shuffle=Shuffle); STAND = []


class Whole:
    """What garage.py puts under its lamp in place of its own table."""
    def __init__(self, *_): pass
    def objects(self, *_):
        kind = WHAT if WHAT in KINDS else 'pool'; self.top = KINDS[kind](); STAND[:] = Stand(); return None, self.top + STAND[0] + STAND[1]


def joined(objs, down=True):
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs: o.select_set(True)
    ob = objs[0]; bpy.context.view_layer.objects.active = ob
    if len(objs) > 1: bpy.ops.object.join()
    bm = bmesh.new(); bm.from_mesh(ob.data); bmesh.ops.triangulate(bm, faces=bm.faces[:]); bm.normal_update()
    if down: bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.normal.z < -0.9 and f.calc_center_median().z < MID + 0.03], context='FACES')
    top = [[tuple(v.co) for v in f.verts] for f in bm.faces if f.normal.z > 0.3 and table.HIGH - 0.02 < f.calc_center_median().z] if WHAT in ('pool', 'hockey') else []
    bm.to_mesh(ob.data); bm.free(); return ob, top


def write(name, tris):
    import json; seen, P, U, F = {}, [], [], []
    for c in tris:
        k = tuple(round(q * 10000) for q in c[:3]) + tuple(round(q * 20000) for q in c[3:])
        if k not in seen: seen[k] = len(seen); P += k[:3]; U += k[3:]
        F.append(seen[k])
    os.makedirs(os.path.join(HOME, 'play'), exist_ok=True); open(os.path.join(HOME, 'play', f'{name}.json'), 'w').write(json.dumps(dict(p=P, u=U, f=F), separators=(',', ':'))); print(name, len(P) // 3, 'corners', len(F) // 3, 'triangles', flush=True)


if __name__ == '__main__':
    table.Table = Whole; kit.clear(); made, t, l = garage.build(False); sc = bpy.context.scene; dark = (0.012, 0.013, 0.02); garage.WHICH = 'flip'; garage.write = write
    for o in t + l: o.visible_camera = o.visible_glossy = False
    def bake(ob, name, size, samples, top=()):
        garage.WHICH = 'work'; garage.bake(ob, name, size, samples, top)
    def camera(p, kind): c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(c); c.location = p; c.data.type = kind; return c
    if WHAT == 'around':
        c = camera(spot(garage.EYE[0], garage.EYE[2], garage.EYE[1]), 'PANO'); c.rotation_euler = (math.radians(90), 0, 0)
        try: c.data.panorama_type = 'EQUIRECTANGULAR'
        except Exception: c.data.cycles.panorama_type = 'EQUIRECTANGULAR'
        kit.render(os.path.join(WORK, 'around.png'), c, (1024, 512) if SMALL else (3072, 1536), max(4, N // 2), dark, exposure=garage.EXPOSURE)
    elif WHAT == 'stand':
        for objs, name in zip(STAND, ('feet', 'yoke')): bake(joined(objs, False)[0], name, 256 if SMALL else 512, N * 2)
    else:
        top_objs = [o for o in t if o not in STAND[0] + STAND[1]]; ob, top = joined(top_objs); w, h = 2 * OUTX + 0.02, 2 * OUTY + 0.02
        if top:
            ob.visible_camera = True; c = camera(spot(PX, PZ, 1.5), 'ORTHO'); c.data.sensor_fit = 'HORIZONTAL'; c.data.ortho_scale = w; wide = 512 if SMALL else 2048
            kit.render(os.path.join(WORK, f'{WHAT}-top.png'), c, (wide, round(wide * h / w)), N, dark, exposure=garage.EXPOSURE); write(WHAT + '-top', [(x, y, z, x / w + 0.5, y / h + 0.5) for f in top for x, y, z in f])
        bake(ob, WHAT, (256 if SMALL else 1024) if top else (512 if SMALL else 2048), N * 2 if top else N, top)
