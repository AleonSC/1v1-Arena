"""Dad's garage on a late afternoon: BUZZ_MAP=Garage. See README.md, and Sim/Garage.cs for the way through it and what moves."""
from base import *
from packs import pack
import garden
from garden import put, clear_, hollow, tuft
from arcade import holed, neon, soft
from mathutils import noise as nz

DAY = True
SUN, SHADE = (-0.83, -0.24, 0.50), (0.42, 0.46, 0.58); garden.SUN = SUN
PAGE = {'Sky': 0, 'Outside': 0, 'Room': 0, 'Roof': 0, 'Bench': 1, 'Tools': 1, 'Shelves': 2, 'Tyres': 2, 'Car': 1, 'Engine': 1, 'Cabin': 2, 'Belly': 2, 'Corner': 2, 'Loft': 2, 'Lawn': 0}
PLACES = ('Bench 10', 'Bench 34', 'Bench 54', 'Tyres 5', 'Front 16', 'Engine 9', 'Cabin 10', 'Boot 10', 'Drive 16', 'Under 12', 'Rafters 24', 'Down 14')
H, OPEN = 30.0, (4.6, 41.4, 18.0)     # the ceiling; the doorway: from, to, how high
TEAL, CREAM_, CHROME = '#2c8a86', '#efe4c8', '#d4d8dc'


def sky(sc, fire):
    if fire: return
    l = bpy.data.lights.new('Sun', 'SUN'); l.energy, l.angle, l.color = 6.5, math.radians(1.4), (1.0, 0.80, 0.54); o = bpy.data.objects.new('Sun', l)
    o.rotation_euler = (AROUND.to_3x3() @ Vector(SUN)).to_track_quat('Z', 'Y').to_euler(); sc.collection.objects.link(o); o.visible_glossy = o.visible_camera = False
    b = sc.world.node_tree.nodes['Background']; b.inputs[0].default_value = (0.50, 0.66, 1.0, 1); b.inputs[1].default_value = 1.0


def lift(a):
    """The sun on the drive stays what it is; the eye gets used to how much darker it is inside."""
    b = np.maximum(a @ np.array((0.30, 0.55, 0.15), np.float32), 1e-6)[..., None]; up = 1.65 * (b + 0.0015) ** 0.72; return (a * 0.84 + b * 0.16) * (up / (1 + 0.35 * np.maximum(up - 0.6, 0)) / b)


def fits(m, name, x, y, z, rot, size, r=1.5, high=2.5, room=0.5, **k):
    """put, if nobody flies there."""
    if min(near((x, y, z + high * q)) for q in (0.15, 0.5, 0.85, 1.0)) < r + room: print(name, 'is in the way', x, y); return
    put(m, name, x, y, z, rot, size, **k)


# ---------------------------------------------------------------- outside, and the building

def Sky(m): garden.Sky(m, 215)


def Outside(m):
    m.part = 'Outside'; r = np.random.default_rng(61)
    m.box((-30, 23, -0.25), (60, 40, 0.5), 'Slab', '#b8b0a0')
    for i in range(6): m.box((-6 - i * 9.0, 23, 0.0), (0.22, 40, 0.06), 'Slab', '#6a6458')
    for y in (2.8, 43.2): m.box((-30, y, 0.1), (60, 0.5, 0.8), 'Slab', '#c8c0b0', bevel=0.1)
    for y0, y1 in ((-60, 2.4), (43.6, 130)): m.box((-60, (y0 + y1) / 2, -0.12), (120.4, y1 - y0, 0.3), 'Lawn', '#54802f')
    m.box((-66, 31, -0.3), (12, 260, 0.4), 'Slab', '#4a4c50'); m.box((-90, 31, -0.2), (36, 260, 0.5), 'Lawn', '#54802f')
    # the front of it: weatherboards, a lamp, a number, and the rails that the door runs in
    for z0, z1, a, b in [(0, 18, -8, OPEN[0]), (0, 18, OPEN[1], 72), (18, 34, -8, 72)]:
        n = int((z1 - z0) / 1.6); [m.box((-0.42 - 0.04 * (i % 2), (a + b) / 2, z0 + 0.8 + i * 1.6), (0.3, b - a, 1.62), 'Toy', shade('#e6e0d0', 0.96 + 0.04 * (i % 2)), rot=(0, -4, 0), alpha=MATT) for i in range(n)]
    m.slab([(-10, 33.4), (74, 33.4), (32, 52)], 1.0, 'Toy', '#d8d0bc', at((-0.2, 0, 0), (90, 0, 90)), alpha=MATT); [m.box((8, 32 + s * 21.6, 42.6), (20, 50, 0.8), 'Toy', '#6a4438', rot=(-s * 24, 0, 0), alpha=MATT) for s in (-1, 1)]
    for y in (OPEN[0] - 0.3, OPEN[1] + 0.3): m.box((-1.0, y, 17), (1.2, 0.5, 34), 'Toy', '#8a8e92', bevel=0.05, alpha=STEEL)
    m.box((-1.0, 45.0, 13.4), (1.2, 1.4, 2.4), 'Toy', '#1d1f22', bevel=0.08, alpha=IRON); m.ball((-1.5, 45.0, 13.1), 0.5, 'Glow', '#ffd48a', seg=12, alpha=0)
    with m.inside(at((-0.75, 47.8, 13.4), (0, 0, -90))): m.toy('box', (0, 0, 0), (2.6, 0.14, 1.8), 'Toy', '#24455e', bevel=0.05, fin=CHINA)
    # hedges, a mailbox, the bins, somebody's scooter
    for i in range(18): x = -4 - i * 3.2; m.toy('ball', (x, 47.5 + r.uniform(-0.4, 0.4), 2.2), (2.4, 2.0, 2.8), 'Toy', shade('#4a7a34', r.uniform(0.85, 1.1)), seg=11, fin=MATT); m.toy('ball', (x, -2.4 + r.uniform(-0.4, 0.4), 1.8), (2.4, 1.8, 2.4), 'Toy', shade('#4a7a34', r.uniform(0.85, 1.1)), seg=11, fin=MATT)
    m.box((-26, 1.2, 4.4), (0.7, 0.7, 8.8), 'Rough', '#e8e4da', bevel=0.05); m.box((-26, 1.2, 9.6), (3.6, 2.0, 2.0), 'Toy', '#3a4a9a', bevel=0.5, alpha=SATIN)
    for x, c in ((-5.4, '#2a6a3a'), (-9.6, '#2a4a8a')): m.lathe([(1.5, 0), (1.8, 8.4), (2.0, 8.5), (1.9, 9.2), (0.4, 9.6), (0, 9.6)], 'Toy', c, c=(x, 45.4, 0.0), seg=22, alpha=PLASTIC)
    fits(m, 'bicycle_kids', -19.0, 36.4, 0, 70, 7, 3, 4); fits(m, 'toy_ball', -8.2, 21.6, 0, 0, 16, 1.6, 2, smooth=80); fits(m, 'toy_bucket_spade', -4.6, 38.8, 0, 20, 9, 1, 2)
    for i in range(3): c = ['#ff8ab0', '#8ad0ff', '#fff0a0'][i]; m.wire([(-20 + math.cos(a) * (1.6 - i * 0.3) + i * 3.4, 12 + math.sin(a) * (1.6 - i * 0.3), 0.012) for a in np.linspace(0, 6.28, 26)], 0.07, 'Weave', c, seg=4)   # chalk
    for i in range(5): m.box((-20.0 + i * 1.5, 16.4 + (0.8 if i in (1, 3) else 0), 0.004), (1.4, 0.08, 0.02), 'Weave', '#f4f4f0')
    for i in range(90): x, y = r.uniform(-34, -1.5), (r.uniform(3.4, 9) if i % 2 else r.uniform(36, 42.4)); m.toy('box', (x, y, 0.05), (r.uniform(0.3, 0.6), r.uniform(0.2, 0.4), 0.02), 'Toy', ['#d88a30', '#c85a28', '#d8b040', '#9a6a30'][i % 4], rot=(r.uniform(-14, 14), r.uniform(-14, 14), r.uniform(0, 180)), fin=MATT)
    for i, (x, y) in enumerate(((-17.4, 26.8), (-19.0, 19.0), (-22.4, 11.2), (-8.6, 7.6))): [m.lathe(p, 'Toy', c, c=(x, y, 0.0), seg=24, alpha=PLASTIC, caps=False) for p, c in (([(1.0, 0), (1.0, 0.16), (0.62, 0.2), (0.45, 1.0)], '#f07020'), ([(0.45, 1.0), (0.33, 1.6)], '#f4f4f0'), ([(0.33, 1.6), (0.12, 2.6), (0, 2.6)], '#f07020'))] if min(near((x, y, q)) for q in (0.5, 1.5, 2.5)) > 1.5 else print('cone', x, y)
    # trees and houses over the road
    for i in range(34):
        a = math.pi / 2 + (i / 33) * math.pi; d = r.uniform(0.95, 1.25); x, y = 6 + math.cos(a) * 118 * d, 31 + math.sin(a) * 100 * d; h = r.uniform(18, 34); g = ['#5c8638', '#6e983f', '#4a7a34', '#8aa040'][int(r.integers(4))]
        for _ in range(7): q = r.normal(0, 1, 3); q /= np.linalg.norm(q); m.toy('ball', (x + q[0] * 4.6, y + q[1] * 4.6, h + q[2] * 4.2), tuple(r.uniform(4.6, 8.2, 3)), 'Toy', shade(g, r.uniform(0.85, 1.12)), seg=9, fin=MATT)
        m.cyl((x, y, h / 2 - 1), 1.2, h, 'Rough', '#6a5240', seg=8)
    for y, c, t in ((-14, '#c86a4a', '#5a5c66'), (34, '#e4d6b4', '#8a4636'), (84, '#9ab0b8', '#5a4a44')):
        m.box((-98, y, 14), (22, 34, 30), 'Plaster', c); m.slab([(-19, 0), (19, 0), (0, 14)], 26, 'Toy', t, at((-111, y, 29), (90, 0, 90)), alpha=MATT)
        for i in range(3): m.box((-86.8, y - 10 + i * 10, 19), (0.4, 5, 7), 'Toy', '#ffd890' if i == 1 else '#3a4c5c', alpha=CHINA)
        m.box((-86.8, y + 3, 5), (0.4, 5, 10), 'Toy', '#5a3a2a', alpha=SATIN)


def Lawn(m):
    m.part = 'Lawn'; r = np.random.default_rng(62)
    for i in range(520): y = r.uniform(43.8, 46.6) if i % 2 else r.uniform(-1.6, 2.3); tuft(m, r, r.uniform(-34, -1.5), y, 0.05, r.uniform(0.7, 1.5), shade((1.0, 1.0, 0.72), r.uniform(0.7, 1.0)))


def Room(m):
    m.part = 'Room'; r = np.random.default_rng(63); wood = '#b08a60'
    def paint(p):   # stains, where thirty years of cars have stood
        x, y = -p.x, -p.y; n = nz.noise(Vector((x * 0.14, y * 0.14, 0))) * 0.5 + nz.noise(Vector((x * 0.6, y * 0.6, 4))) * 0.3; o = sum(math.exp(-((x - a) ** 2 + (y - b) ** 2) / c) for a, b, c in ((40, 31, 6), (46, 30.6, 9), (66, 31, 16), (22, 20, 5), (74, 12, 7))); return shade('#a49c90', max(0.25, 1 + 0.22 * n - 0.62 * min(1, o)))
    bm = bmesh.new(); g = [[bm.verts.new((-0.6 + i * 1.12, -0.6 + j * 1.14, 0)) for j in range(57)] for i in range(100)]
    for i in range(99):
        for j in range(56): bm.faces.new((g[i][j], g[i + 1][j], g[i + 1][j + 1], g[i][j + 1]))
    m.add(bm, 'Slab', '#ffffff', None, smooth=1, paint=paint); m.box((55, 31, -0.4), (111, 63.4, 0.7), 'Slab', '#8a8478')
    for x in (28.52, 55.4, 83.4): m.box((x, 31, 0.02), (0.16, 63, 0.05), 'Slab', '#4a463e')
    m.panel(-1, 63, 0, 34, -0.1, 0.5, 'Rough', wood, holes=((OPEN[0], OPEN[1], -1, OPEN[2]),), axis='x')
    for y0, y1 in ((OPEN[0], None), (OPEN[1], None)): m.box((0.1, y0, 9), (1.1, 0.7, 18.2), 'Rough', '#e4dcc8', bevel=0.06)
    m.box((0.1, 23, 18.3), (1.1, 37.6, 0.8), 'Rough', '#e4dcc8', bevel=0.06)
    win = (8, 20, 10.5, 19.5)
    for y, holes in ((62.3, ()), (-0.3, (win,))):   # boards between posts
        for i in range(19):
            z = 0.8 + i * 1.62; q = 1 if y > 30 else -1
            spans = [(-1, 111)] if not holes or not win[2] < z < win[3] else [(-1, win[0]), (win[1], 111)]
            for a, b in spans: m.box(((a + b) / 2, y, z), (b - a, 0.4, 1.56), 'Rough', shade(wood, r.uniform(0.80, 1.08)), bevel=0.04, seg=1)
        for i in range(13): x = i * 9.1 + 0.4; (win[0] < x < win[1] and y < 1) or m.box((x, y + (-0.45 if y > 30 else 0.45), 15), (0.9, 0.7, 30), 'Rough', '#8a6844', bevel=0.05, seg=1)
    for i in range(19): m.box((110.5, 31, 0.8 + i * 1.62), (0.4, 64, 1.56), 'Rough', shade(wood, r.uniform(0.80, 1.08)), bevel=0.04, seg=1)
    x0, x1, z0, z1 = win; m.quad([(x1, -0.3, z0), (x0, -0.3, z0), (x0, -0.3, z1), (x1, -0.3, z1)], 'Glass', '#e4eee4')
    for a, s in (((14, z0), (12.6, 0.5)), ((14, z1), (12.6, 0.5)), ((14, 15), (12, 0.35))): m.box((a[0], 0.0, a[1]), (s[0], 0.6, s[1]), 'Toy', '#efe8d8', bevel=0.05, alpha=MATT)
    for x in (x0, 14, x1): m.box((x, 0.0, 15), (0.45, 0.6, 9), 'Toy', '#efe8d8', bevel=0.05, alpha=MATT)
    m.box((55, 62.9, 15), (112, 0.3, 31), 'Rough', '#7a5a3a'); m.box((110.9, 31, 15), (0.3, 64, 31), 'Rough', '#7a5a3a')   # behind the chinks
    m.panel(-1, 111, 0, 31, -0.8, 0.3, 'Rough', '#7a5a3a', holes=(win,), axis='y')
    for x, y, z, w in ((40, 50, 24, 2300), (72, 50, 24, 2300), (92, 34, 24, 2100), (70, 12, 27, 1800), (40, 14, 27, 1500), (54, 34, 25, 1500), (92, 12, 12, 700), (16, 52, 24, 1200)): m.lamp((x, y, z), w, 1.4, '#fff0d4' if y > 40 else '#ffe4bc')


def Roof(m):
    m.part = 'Roof'; r = np.random.default_rng(64); m.box((55, 31, H + 0.5), (112, 64, 0.6), 'Rough', '#8a6a48')
    for i in range(13): m.box((4 + i * 8.6, 31, H - 0.7), (0.9, 63, 1.8), 'Rough', shade('#a07a50', r.uniform(0.85, 1.08)), bevel=0.05, seg=1)
    for x in (26, 44, 62, 80, 98):   # ties, and struts up to the roof
        m.box((x, 31, 16.7), (0.9, 63, 1.1), 'Rough', shade('#a07a50', r.uniform(0.9, 1.05)), bevel=0.06, seg=1)
        for y in (18, 31, 44): m.box((x, y, 23), (0.8, 0.8, 11.8), 'Rough', '#94704a', bevel=0.05, seg=1) if clear_((x, y, 18), 0.6, 0.6) and clear_((x, y, 20), 0.6, 0.6) else None
    for x, y in ((40, 48.5), (72, 48.5), (54, 36)):
        m.box((x, y, 25.6), (13, 1.8, 0.5), 'Toy', '#e8e8e4', bevel=0.08, alpha=SATIN)
        for s in (-1, 1): m.toy('cyl', (x, y + s * 0.5, 25.1), 0.24, 12.4, 'Glow', '#fff4dc', rot=(0, 90, 0), seg=10, fin=0); m.wire([(x + s * 5, y, 25.8), (x + s * 5, y, H)], 0.05, 'Toy', '#888888', seg=4, alpha=STEEL)
    # what drives the door
    m.tube([(1, 23, 27.0), (40, 23, 27.0)], 0.2, 'Toy', '#b8bcc0', seg=8, alpha=STEEL); m.box((41, 23, 27.0), (4.4, 2.8, 1.7), 'Toy', '#d8d4c8', bevel=0.2, alpha=PLASTIC); m.ball((38.7, 23, 26.7), 0.2, 'Glow', '#ff4030', seg=8, alpha=0)
    for y in (3.6, 42.4): m.wire([(1, y, 1), (1, y, 23), (4, y, 26.2), (26, y, 26.6)], 0.16, 'Toy', '#b8bcc0', seg=6, steps=5, alpha=STEEL)


# ---------------------------------------------------------------- the bench

def Bench(m):
    m.part = 'Bench'; r = np.random.default_rng(65); x0, x1, y0, y1, z = 20.0, 92.0, 52.4, 61.9, 9.0
    for i in range(6): m.box(((x0 + x1) / 2, y0 + 0.8 + i * 1.62, z - 0.3), (x1 - x0, 1.58, 0.6), 'Grain', shade('#b07a48', r.uniform(0.82, 1.1)), bevel=0.05, seg=1)
    m.box(((x0 + x1) / 2, y0 + 0.3, z - 1.2), (x1 - x0 - 1, 0.5, 1.4), 'Rough', '#8a6240', bevel=0.05)
    for x in (21.5, 38, 55, 72, 90.5): m.box((x, 53.4, 4.1), (1.1, 1.1, 8.2), 'Rough', '#8a6240', bevel=0.06, seg=1); m.box((x, 60.8, 4.1), (1.1, 1.1, 8.2), 'Rough', '#8a6240', bevel=0.06, seg=1)
    m.box(((x0 + x1) / 2, 57.4, 2.4), (x1 - x0 - 2, 7, 0.4), 'Rough', '#9a7048', bevel=0.04)
    for i in range(12): x = 24 + i * 5.6; q = ('supply_paint_can_blue', 'supply_toolbox_open', 'supply_paint_can_red', 'supply_wire_spool', 'supply_tool_chest', 'shopfloor_shop_vac', 'supply_paint_can_open')[i % 7]; put(m, q, x, 57, 2.6 if q != 'shopfloor_shop_vac' else 0, r.uniform(-20, 20), 5 if 'chest' in q or 'vac' in q else 8)
    # the wall of tools
    m.box((56, 61.95, 17.4), (70, 0.25, 11.6), 'Rough', '#d8b888', bevel=0.03)
    for i in range(46):
        for j in range(8): m.toy('cyl', (22.4 + i * 1.5, 61.81, 12.6 + j * 1.4), 0.09, 0.03, 'Toy', '#3a2a1a', rot=(90, 0, 0), seg=6, fin=MATT)
    names = ['tool_handsaw', 'tool_claw_hammer', 'tool_spanner', 'tool_pipe_wrench', 'tool_screwdriver_flat', 'tool_hacksaw', 'tool_pliers', 'tool_adjustable_wrench', 'tool_rubber_mallet', 'tool_wood_chisel', 'tool_wire_cutters', 'supply_saw_blade', 'tool_socket_wrench', 'tool_clamp', 'tool_file', 'tool_screwdriver_phillips', 'tool_paint_brush', 'supply_spirit_level', 'tool_scraper', 'supply_tape_measure']
    for i in range(26):
        n = names[i % 20]; w = pack(n, 10.0, smooth=50); v = np.array([p for b in w.bins.values() for p in b['v']]); d = v.max(0) - v.min(0); s = min(3.8 / max(d[2], 0.1), 3.0 / max(d[0], 0.1), 1.6); c = (v.max(0) + v.min(0)) / 2
        if d[2] < d[1]: rot, cz, back = (90, 0, 0), c[1], v[:, 2].min()
        else: rot, cz, back = (0, 0, 0), c[2], -v[:, 1].max()
        x = 24 + i * 2.6; zz = 20.0 if i % 2 else 15.0
        with m.inside(at((x, 61.3, zz)) @ at((0, 0, 0), rot, s)): m.join(w, move(-c[0], -c[1], -c[2]))
        m.toy('cyl', (x, 61.5, zz + 1.4), 0.07, 0.9, 'Toy', '#c0c4c8', rot=(90, 0, 0), seg=6, fin=STEEL)
    for i in range(6): x = 26 + i * 11.6; m.box((x, 60.9, 24.6), (9.4, 2.4, 0.4), 'Rough', '#a87c50', bevel=0.04); [put(m, ('supply_paint_can_red', 'supply_wood_glue', 'supply_paint_can_blue', 'toy_plane', 'supply_wire_spool', 'supply_duct_tape')[(i * 3 + k) % 6], x - 3.2 + k * 2.2, 60.9, 24.8, r.uniform(0, 360), 7.5, smooth=60) for k in range(4)]


def Tools(m):
    m.part = 'Tools'; r = np.random.default_rng(66); z = 9.0
    # the saw's table: what comes down is a model of its own
    m.box((36, 56.6, z + 0.35), (7.4, 6.4, 0.7), 'Sheet', '#a8acb0', bevel=0.12); m.toy('cyl', (36, 56.4, z + 0.75), 2.7, 0.14, 'Toy', '#c8ccd0', seg=48, fin=STEEL); m.box((36, 56.2, z + 0.83), (0.24, 5.2, 0.03), 'Toy', '#101010', alpha=MATT); m.box((33.6, 59.0, z + 1.4), (2.6, 0.4, 1.6), 'Toy', '#d8a020', bevel=0.05); m.box((38.4, 59.0, z + 1.4), (2.6, 0.4, 1.6), 'Toy', '#d8a020', bevel=0.05)
    m.box((36, 60.4, z + 4.4), (1.5, 1.2, 8.8), 'Toy', '#2a2c30', bevel=0.12, alpha=IRON)
    for s in (-1, 1): m.toy('cyl', (36 + s * 0.45, 60.4, z + 5), 0.16, 9, 'Toy', '#d0d4d8', seg=10, fin=STEEL)
    m.box((31.0, 57.9, z + 1.0), (3.4, 1.0, 0.5), 'Grain', '#d8a868', bevel=0.03) if clear_((31, 57.9, 10), 0.8) else None
    # the drill's stand, and the head it goes up into
    m.box((60, 56.8, z + 0.25), (4.6, 6.6, 0.5), 'Toy', '#2a5a8a', bevel=0.12, alpha=SATIN); m.toy('cyl', (60, 56.3, z + 0.6), 1.7, 0.3, 'Toy', '#b8bcc0', seg=36, fin=STEEL); m.toy('cyl', (60, 56.3, z + 0.78), 0.3, 0.02, 'Toy', '#101010', seg=12, fin=MATT); m.toy('cyl', (60, 59.6, z + 5.6), 0.62, 11.2, 'Toy', '#c0c4c8', seg=20, fin=STEEL)
    m.box((60, 57.4, z + 10.0), (2.8, 6.4, 2.8), 'Toy', '#2a5a8a', bevel=0.4, alpha=SATIN); m.box((60, 57.2, z + 12.0), (3.4, 7.0, 1.2), 'Toy', '#1d3f62', bevel=0.3, alpha=SATIN); m.toy('ball', (61.42, 55.0, z + 10.4), 0.22, 'Toy', '#30c050', seg=10); m.toy('ball', (61.42, 55.0, z + 9.7), 0.22, 'Toy', '#d02828', seg=10)
    for i in range(3): a = i * 2.09 + 0.4; m.toy('tube', [(61.5, 57.4, z + 9.6), (62.0, 57.4 + math.cos(a) * 1.7, z + 9.6 + math.sin(a) * 1.7)], 0.09, 'Toy', '#c0c4c8', seg=8, fin=STEEL); m.toy('ball', (62.0, 57.4 + math.cos(a) * 1.7, z + 9.6 + math.sin(a) * 1.7), 0.22, 'Toy', '#181818', seg=10)
    for n, x, y, rot, s, q, h in (('shopfloor_vise', 26.2, 53.6, 0, 9, 1.2, 1.6), ('shopfloor_bench_grinder', 73.4, 59.4, 0, 9, 1.8, 2.4), ('supply_toolbox_open', 46.6, 59.6, 10, 9, 2.2, 3), ('power_circular_saw', 52.4, 53.6, 30, 8, 1.2, 1.6), ('power_drill', 66.8, 53.6, -30, 9, 1.0, 1.4), ('supply_wood_glue', 54.0, 59.4, 0, 9, 0.5, 2), ('supply_paint_can_open', 67.4, 59.8, 0, 9, 1.0, 2), ('supply_paint_can_red', 79.0, 59.8, 0, 9, 1.0, 2), ('supply_paint_can_blue', 81.6, 59.9, 40, 9, 1.0, 2), ('supply_tape_measure', 43.0, 53.4, 20, 9, 0.6, 0.8), ('farm_tool_birdhouse', 84.4, 59.6, 0, 7, 1.0, 3), ('supply_wire_spool', 50.6, 59.8, 0, 8, 0.9, 1.4), ('toy_robot', 76.6, 53.8, 160, 11, 0.8, 2.4), ('supply_padlock_pair', 80.4, 53.5, 0, 9, 0.7, 0.8), ('supply_drill_bits', 64.0, 53.4, 0, 8, 0.8, 0.6), ('power_sander', 88.4, 58.6, 30, 8, 1.0, 1.4), ('supply_duct_tape', 86.6, 53.8, 0, 8, 0.7, 0.8), ('tool_soldering_iron', 70.2, 53.4, 80, 8, 0.7, 0.4), ('supply_blueprint_roll', 22.8, 59.4, 0, 8, 1, 1), ('farm_tool_gnome', 29.6, 60.2, 0, 7, 0.8, 2.6)): fits(m, n, x, y, z, rot, s, q, h, smooth=60)
    m.label((43, 59.0, z + 0.03), (4.4, 2.6), 'map', rot=(-90, 0, 12)); m.toy('lathe', [(0.55, 0), (0.6, 1.2), (0.52, 1.2), (0.48, 0.1), (0, 0.1)], 'Toy', '#e8e4d8', c=(41.0, 60.0, z), seg=22, fin=CHINA); m.toy('ring', (41.66, 60.0, z + 0.62), 0.32, 0.08, 'Toy', '#e8e4d8', rot=(90, 0, 0), seg=16, fin=CHINA); m.toy('cyl', (41.0, 60.0, z + 1.0), 0.5, 0.03, 'Toy', '#2c1608', seg=18, fin=CHINA)
    for i in range(260):   # shavings and dust, most of it round the saw
        x, y = r.normal(36, 3.4) if i % 3 else r.uniform(21, 91), r.uniform(53, 60.6)
        if i % 4: m.toy('ball', (x, y, z + 0.02), (r.uniform(0.08, 0.3), r.uniform(0.08, 0.24), 0.05), 'Grain', shade('#e0b478', r.uniform(0.85, 1.1)), seg=6, fin=1.0)
        else: a = r.uniform(0, 6.3); m.toy('tube', [(x + math.cos(a + t) * 0.18, y + math.sin(a + t) * 0.18, z + 0.1 + t * 0.02) for t in np.linspace(0, 5, 9)], 0.035, 'Grain', '#e8c08a', seg=4, fin=1.0)
    for i in range(22): x, y = r.uniform(22, 90), r.uniform(52.9, 60.6); (m.toy('cyl', (x, y, z + 0.08), 0.06, 0.9, 'Toy', '#c0c4c8', rot=(90, 0, r.uniform(0, 180)), seg=6, fin=STEEL) if i % 2 else m.toy('lathe', [(0.12, 0), (0.24, 0), (0.24, 0.16), (0.12, 0.16), (0.12, 0)], 'Toy', '#d0b060', c=(x, y, z), seg=6, smooth=10, fin=GOLD))


def Shelves(m):
    m.part = 'Shelves'; r = np.random.default_rng(67); x0, x1 = 104.8, 110.0
    for y0, y1 in ((8, 28), (30, 50), (51.6, 61.6)):
        for y in (y0, y1):
            for x in (x0 + 0.2, x1 - 0.2): m.box((x, y, 12), (0.4, 0.4, 24), 'Toy', '#5a6068', bevel=0.04, alpha=STEEL)
        for z in (3, 9, 15, 21):
            m.box(((x0 + x1) / 2, (y0 + y1) / 2, z), (x1 - x0, y1 - y0, 0.35), 'Rough', '#a87c50', bevel=0.04); y = y0 + 1.2
            while y < y1 - 1.6:
                w = r.uniform(1.8, 4.2); h = r.uniform(1.6, 4.4); q = r.random()
                if q < 0.45: m.box((x0 + 2.6, y + w / 2, z + 0.18 + h / 2), (4.2, w, h), 'Card', shade('#c89a66', r.uniform(0.8, 1.1)), bevel=0.06, seg=1); m.box((x0 + 0.48, y + w / 2, z + 0.18 + h / 2), (0.03, w * 0.5, h * 0.35), 'Toy', ['#ffffff', '#f0d060', '#e06050'][int(r.integers(3))], alpha=MATT)
                elif q < 0.6: m.box((x0 + 2.6, y + w / 2, z + 0.18 + h / 2), (4.0, w, h), 'Toy', ['#2a5ab0', '#b03030', '#308050', '#8a8e94'][int(r.integers(4))], bevel=0.2, alpha=PLASTIC)
                else: n, s, w = (('supply_paint_can_red', 9, 2.0), ('supply_paint_can_blue', 9, 2.0), ('raceway_helmet', 9, 2.8), ('supply_rope_coil', 8, 3.0), ('supply_chain_coil', 8, 2.6), ('supply_battery_pack', 8, 1.8), ('tool_paint_roller', 8, 2.4), ('toy_rocket', 9, 1.8), ('raceway_trophy_race', 7, 2.4), ('supply_paint_tray', 8, 2.8), ('supply_tool_chest', 4, 3.4), ('toy_dinosaur', 10, 2.6))[int(r.integers(12))]; put(m, n, x0 + 1.8, y + w / 2, z + 0.18, -90 + r.uniform(-25, 25), s, smooth=60)
                y += w + r.uniform(0.2, 0.7)
    for n, x, y, rot, s, q, h in (('shopfloor_step_ladder', 98.6, 59.0, 160, 7, 3, 11), ('shopfloor_air_compressor', 101.0, 17.6, -90, 8, 3, 6), ('raceway_tool_trolley', 92.0, 40.6, 200, 8, 3, 8), ('shopfloor_hand_truck', 96.4, 24.0, 40, 7, 2.4, 9), ('raceway_fuel_rig', 98.0, 9.0, -60, 5, 3, 7), ('shopfloor_extension_reel', 88.6, 44.4, 30, 8, 1.8, 3), ): fits(m, n, x, y, 0, rot, s, q, h, smooth=60)


def tyre(m, place, r=2.65, h=0.65, w=1.15, rubber='#3a3b3f', rim=None):
    with m.inside(place):   # its axle is z
        m.toy('lathe', [(r - h, -w * 0.72), (r - h * 0.3, -w), (r + h * 0.5, -w * 0.98), (r + h, -w * 0.72), (r + h + 0.03, 0), (r + h, w * 0.72), (r + h * 0.5, w * 0.98), (r - h * 0.3, w), (r - h, w * 0.72), (r - h + 0.18, w * 0.5), (r - h + 0.24, 0), (r - h + 0.18, -w * 0.5), (r - h, -w * 0.72)], 'Toy', rubber, seg=52, smooth=32, caps=False, fin=RUBBER)
        for i in range(40): a = i * 2 * math.pi / 40; m.toy('box', (math.cos(a) * (r + h + 0.02), math.sin(a) * (r + h + 0.02), w * 0.42 * (1 if i % 2 else -1)), (0.12, 0.26, w * 0.72), 'Toy', '#2b2c2f', rot=(0, 0, math.degrees(a)), fin=RUBBER)
        if rim:
            m.toy('lathe', [(r - h, -w * 0.7), (r - h - 0.18, -w * 0.5), (r - h - 0.18, w * 0.5), (r - h, w * 0.7)], 'Toy', rim, seg=40, caps=False, fin=STEEL); m.toy('lathe', [(0, w * 0.62), (0.7, w * 0.6), (1.1, w * 0.34), (r - h - 0.1, w * 0.44)], 'Toy', rim, seg=40, fin=STEEL, caps=False); m.toy('lathe', [(0, w * 0.86), (0.4, w * 0.82), (0.62, w * 0.58)], 'Toy', CHROME, seg=26, fin=STEEL); m.toy('lathe', [(0, -w * 0.4), (r - h - 0.1, -w * 0.4)], 'Toy', '#3a3c40', seg=30, fin=IRON, caps=False)
            for i in range(5): a = i * 1.2566; m.toy('cyl', (math.cos(a) * 0.8, math.sin(a) * 0.8, w * 0.64), 0.12, 0.14, 'Toy', CHROME, seg=6, fin=STEEL)


def Tyres(m):
    m.part = 'Tyres'; s0 = start('Tyres') - 1.0
    for i in range(5):
        c, w = spot(s0 + i * 2.7); q = Vector((w.x, w.y, 0)).to_track_quat('Z', 'Y').to_euler(); c = Vector((c.x, c.y, 3.36)); tyre(m, at(c, tuple(math.degrees(v) for v in q)))
        n = Vector((-w.y, w.x, 0)).normalized(); [m.toy('box', tuple(c + n * s_ * 2.2 + Vector((0, 0, -3.1))), (0.9, 0.9, 0.5), 'Rough', '#a87c50', rot=(0, 0, math.degrees(math.atan2(n.y, n.x))), fin=1.0) for s_ in (-1, 1)]
    for i in range(4):   # somebody put lights round them, between one and the next
        c, w = spot(s0 + 1.35 + i * 2.7); q = Vector((-w.y, w.x, 0)).normalized()
        for k in range(9): a = k * math.pi / 8; p = Vector((c.x, c.y, 3.36)) + q * math.cos(a) * 2.35 + Vector((0, 0, math.sin(a) * 2.35)); m.bulb(tuple(p), FAIRY[(i + k) % len(FAIRY)], 0.13)
        m.lamp((c.x, c.y, 5.2), 60, 0.3, '#ffd8a0')
    for i in range(3): tyre(m, at((93.0, 47.4, 1.2 + i * 2.3), (0, 0, i * 20)), rim=None) if clear_((93.0, 47.4, 4), 3.4, 0.3) else None


# ---------------------------------------------------------------- the car: a wagon, tail at x = 31, nose at 76

CX0, CX1, CY0, CY1, CY = 31.0, 76.0, 22.2, 39.8, 31.0


def arch(x0, x1, z0, tops, wheels, r=3.7, zc=3.1):
    """The side of the car: bottom at z0 with an arch over each wheel; tops: the upper edge from right to left."""
    p = [(x0, z0)]
    for c in wheels:
        a0 = math.asin(max(-1, (z0 - zc) / r)); p += [(c - math.cos(a0 + (math.pi - 2 * a0) * i / 14) * r, zc + math.sin(a0 + (math.pi - 2 * a0) * i / 14) * r) for i in range(15)]
    return p + [(x1, z0)] + tops


def Car(m):
    m.part = 'Car'; f = lambda *a, **k: m.toy(*a, **{'fin': CHINA, **k})
    for y, s in ((CY0 + 0.2, -1), (CY1 - 0.2, 1)):
        m.slab(arch(CX0, 75.6, 3.1, [(75.6, 9.4), (74.6, 10.2), (61.4, 10.4), (31.0, 10.0)], (39.0, 67.0)), 0.45, 'Toy', TEAL, at((0, y + 0.225 if s > 0 else y + 0.225, 0), (90, 0, 0)), alpha=CHINA)
        o = y + s * 0.26   # wood on its sides, framed: that sort of wagon
        for a, b, z0, z1 in ((43.2, 51.0, 4.6, 9.0), (51.6, 60.4, 4.6, 9.0)): m.box(((a + b) / 2, o, (z0 + z1) / 2), (b - a, 0.10, z1 - z0), 'Grain', '#8a5028', bevel=0.02); [m.box(((a + b) / 2, o + s * 0.06, z), (b - a + 0.4, 0.14, 0.34), 'Grain', '#d8a868', bevel=0.04, seg=1) for z in (z0, z1)]; [m.box((x, o + s * 0.06, (z0 + z1) / 2), (0.34, 0.14, z1 - z0), 'Grain', '#d8a868', bevel=0.04, seg=1) for x in (a, b)]; f('box', (a + 1.6, o + s * 0.22, 9.35), (1.6, 0.2, 0.3), 'Toy', CHROME, bevel=0.08, fin=STEEL)
        f('tube', [(31.2, y + s * 0.3, 9.7), (75.0, y + s * 0.3, 9.85)], 0.10, 'Toy', CHROME, seg=6, fin=STEEL)
        for c in (39.0, 67.0): f('tube', [(c - math.cos(a) * 3.72, y + s * 0.25, 3.1 + math.sin(a) * 3.72) for a in np.linspace(0.02, math.pi - 0.02, 21)], 0.14, 'Toy', CHROME, seg=6, fin=STEEL)
        for c in (39.0, 67.0): tyre(m, at((c, y - s * 1.25, 3.12), (-90 * s, 0, 0)), 2.5, 0.62, 1.05, rim='#c8ccd0')
        # the wings' tops, and the inner side of the arches
        m.box((68.3, y - s * 1.35, 10.2), (14.4, 2.9, 0.35), 'Toy', TEAL, bevel=0.14, alpha=CHINA); m.box((68.6, y - s * 2.75, 7.0), (13.6, 0.2, 6.2), 'Toy', shade(TEAL, 0.6), alpha=SATIN)
        m.cloth(lambda u, v, c=39.0: (c - math.cos(u * math.pi) * 3.6, y - s * v * 2.9, 3.1 + math.sin(u * math.pi) * 3.6), 14, 1, 'Toy', '#1c1e20', thick=0.06, alpha=MATT); m.box((39, y - s * 2.95, 6.0), (7.6, 0.2, 4.4), 'Toy', '#1c1e20', alpha=MATT)
        # pillars, roof rail, glass
        y2 = y - s * 0.7
        for a, b, w in (((61.4, y, 10.3), (57.4, y2, 15.4), 0.36), ((49.4, y, 10.2), (49.2, y2, 15.5), 0.42), ((41.4, y, 10.1), (41.2, y2, 15.5), 0.42), ((31.4, y, 10.0), (33.0, y2, 15.4), 0.5)): m.tube([a, b], w, 'Toy', TEAL, seg=8, alpha=CHINA)
        for a, b, c, d in ((61.0, 49.6, 49.4, 57.2), (49.0, 41.8, 41.6, 49.0), (41.0, 31.9, 33.3, 40.9)): q = [(a, y, 10.3), (b, y, 10.2), (c, y2, 15.3), (d, y2, 15.3)]; m.quad(q if s > 0 else q[::-1], 'Glass', '#d4ece4')
        f('tube', [(34, y2, 16.6), (55, y2, 16.6)], 0.16, 'Toy', CHROME, seg=8, fin=STEEL); [f('cyl', (x, y2, 16.1), 0.12, 1.0, 'Toy', CHROME, seg=8, fin=STEEL) for x in (35, 45, 54)]
    m.box((45.2, CY, 15.75), (25.0, 16.6, 0.5), 'Toy', CREAM_, bevel=0.22, alpha=CHINA)
    # nose: a hole where grille and radiator were
    with m.inside(at((75.8, CY, 0), (0, 0, 90))): holed(m, 17.6, 3.6, 10.2, (0, 7.0), 3.02, 'Toy', TEAL, None, alpha=CHINA)
    m.toy('lathe', [(3.02, -1.6), (3.02, 0.0), (3.22, 0.1), (3.22, -0.1)], 'Toy', CHROME, c=(75.8, CY, 7.0), rot=(0, 90, 0), seg=44, caps=False, fin=STEEL)
    for s in (-1, 1):
        f('lathe', [(1.35, 0), (1.45, 0.3), (1.25, 0.45), (1.15, 0.2)], 'Toy', CHROME, c=(75.8, CY + s * 6.4, 7.4), rot=(0, 90, 0), seg=30, fin=STEEL, caps=False); f('lathe', [(1.2, 0.15), (0.9, 0.5), (0, 0.62)], 'Toy', '#f4f4e8', c=(75.8, CY + s * 6.4, 7.4), rot=(0, 90, 0), seg=28); f('box', (75.95, CY + s * 6.4, 5.0), (0.3, 1.8, 0.7), 'Toy', '#f09020', bevel=0.12)
        f('box', (31.0, CY + s * 7.6, 7.6), (0.4, 1.4, 3.0), 'Toy', '#c02020', bevel=0.14)
    m.box((77.0, CY, 3.55), (0.9, 18.6, 0.95), 'Toy', CHROME, bevel=0.3, alpha=STEEL)
    m.box((30.2, CY, 4.2), (0.9, 18.4, 1.1), 'Toy', CHROME, bevel=0.3, alpha=STEEL); m.box((30.9, CY, 5.8), (0.4, 17.4, 2.2), 'Toy', TEAL, bevel=0.06, alpha=CHINA); f('box', (30.62, CY, 5.7), (0.12, 4.4, 1.5), 'Toy', '#f4f0e0', bevel=0.1, fin=SATIN)
    # the bonnet, hinged at the nose, and the tailgate, hinged at the roof
    with m.inside(at((75.2, CY, 10.5), (0, 62 - 180, 0))): m.box((6.6, 0, 0), (13.4, 12.6, 0.35), 'Toy', TEAL, bevel=0.14, alpha=CHINA); m.box((6.6, 0, 0.26), (11.4, 10.4, 0.1), 'Toy', '#25282a', bevel=0.02, alpha=MATT); [m.box((6.6, s * 3.4, 0.32), (11, 0.5, 0.2), 'Toy', shade(TEAL, 0.7), bevel=0.05, alpha=SATIN) for s in (-1, 0, 1)]
    m.toy('tube', [(72.6, 25.9, 10.4), (79.4, 26.2, 18.2)], 0.09, 'Toy', '#c0c4c8', seg=6, fin=STEEL)
    with m.inside(at((32.8, CY, 15.8), (0, 30, 0))): m.box((-3.8, 0, 0), (7.6, 15.6, 0.4), 'Toy', TEAL, bevel=0.14, alpha=CHINA); m.box((-3.8, 0, 0.0), (5.2, 13.2, 0.46), 'Toy', '#20282a', bevel=0.02, alpha=CHINA)
    m.lamp((70, 31, 13.5), 420, 0.6, '#fff0d8')


def Engine(m):
    m.part = 'Engine'; r = np.random.default_rng(68); f = lambda *a, **k: m.toy(*a, **{'fin': SATIN, **k})
    m.box((61.3, CY, 6.8), (0.4, 17.0, 7.2), 'Toy', shade(TEAL, 0.62), bevel=0.05, alpha=SATIN); m.box((61.6, CY, 10.3), (2.2, 17.0, 0.4), 'Toy', TEAL, bevel=0.1, alpha=CHINA)
    f('box', (67.4, CY, 4.6), (8.0, 4.6, 2.4), 'Toy', '#c8602a', bevel=0.2)
    for s in (-1, 1):
        with m.inside(at((67.2, CY + s * 2.5, 5.7), (s * -32, 0, 0))):
            f('box', (0, 0, 0), (7.6, 2.2, 1.7), 'Toy', '#c8602a', bevel=0.16); f('box', (0, 0, 1.15), (7.2, 1.7, 0.7), 'Toy', CHROME, bevel=0.26, fin=STEEL)
            for i in range(4): x = -2.7 + i * 1.8; f('cyl', (x, s * 1.25, 0.2), 0.24, 0.5, 'Toy', '#f0ece0', rot=(90, 0, 0), seg=10, fin=CHINA)
            for i in range(4): x = -2.7 + i * 1.8; f('tube', [(x, s * 1.1, -0.4), (x, s * 2.0, -0.6), (x - 0.4, s * 2.3, -1.6), (-3.0, s * 2.4, -2.4)], 0.26, 'Toy', '#9a8a78', seg=10, smooth_path=3, fin=IRON)
    f('lathe', [(1.7, 0), (1.9, 0.1), (1.9, 0.9), (1.7, 1.05), (0.4, 1.1), (0.3, 1.3), (0, 1.32)], 'Toy', '#2a2c30', c=(65.2, CY, 7.3), seg=40, fin=PLASTIC); f('ring', (65.2, CY, 7.85), 1.92, 0.10, 'Toy', '#d8a020', seg=40); f('cyl', (65.2, CY, 6.6), 0.8, 1.6, 'Toy', '#a8acb0', seg=22, fin=IRON)
    # in front: pulleys and a belt, behind the fan
    for y, z, q in ((CY, 4.6, 1.0), (CY - 2.6, 4.9, 0.6), (CY + 2.6, 5.0, 0.7)): f('cyl', (71.7, y, z), q, 0.4, 'Toy', '#2a2c30', rot=(0, 90, 0), seg=26, fin=IRON); f('cyl', (71.95, y, z), q * 0.4, 0.2, 'Toy', CHROME, rot=(0, 90, 0), seg=14, fin=STEEL)
    m.box((71.7, CY, 5.62), (0.3, 5.0, 0.09), 'Toy', '#121212', rot=(1, 0, 0), alpha=RUBBER); m.box((71.7, CY, 3.7), (0.3, 4.6, 0.09), 'Toy', '#121212', alpha=RUBBER)
    # battery, bottles, hoses, and the wires nobody dares to touch
    f('box', (72.6, 36.4, 6.4), (2.6, 1.9, 2.2), 'Toy', '#1c1d20', bevel=0.1); [f('cyl', (72.6 + s * 0.8, 36.4, 7.6), 0.18, 0.3, 'Toy', c, seg=10) for s, c in ((-1, '#d02828'), (1, '#303030'))]
    f('box', (72.4, 26.0, 6.2), (2.6, 2.0, 2.6), 'Toy', '#e8ece4', bevel=0.4, fin=CHINA); f('cyl', (72.4, 26.0, 7.8), 0.42, 0.5, 'Toy', '#2a5ab0', seg=16); f('box', (63.2, 36.6, 7.6), (2.0, 1.8, 2.0), 'Toy', '#d8d4b8', bevel=0.3, fin=CHINA); f('cyl', (63.2, 36.6, 8.8), 0.36, 0.4, 'Toy', '#f0c030', seg=16)
    f('lathe', [(1.3, 0), (1.5, 0.3), (1.5, 0.9), (0.6, 1.2)], 'Toy', '#1c1d20', c=(61.7, 35.0, 7.4), rot=(0, 90, 0), seg=28, fin=SATIN)
    for a, b, c, q, col in (((72.0, 28.4, 8.0), (70.0, 27.0, 8.2), (67.0, 27.6, 6.6), 0.34, '#1a1b1e'), ((73.0, 34.6, 4.4), (71.6, 35.6, 5.4), (69.0, 35.0, 5.2), 0.34, '#1a1b1e'), ((72.4, 36.4, 7.8), (68.0, 37.0, 8.2), (62.0, 36.0, 8.6), 0.10, '#d02828'), ((72.4, 26.0, 8.0), (66.0, 25.4, 8.6), (61.8, 26.4, 8.2), 0.13, '#303236'), ((66.6, 29.6, 7.4), (64.0, 27.8, 8.2), (61.8, 28.4, 8.0), 0.09, '#2a5ab0'), ((64.6, 33.0, 7.6), (63.4, 34.2, 8.6), (61.8, 33.6, 8.2), 0.12, '#202224')): m.wire([a, b, c], q, 'Toy', col, seg=9, steps=8, alpha=RUBBER)
    m.box((68.6, CY, 3.0), (13.6, 12, 0.2), 'Toy', '#26282a', alpha=MATT); m.box((63.6, 26.0, 7.0), (2.6, 1.8, 0.1), 'Toy', '#26282a', alpha=MATT)
    m.toy('lathe', [(2.96, -0.5), (2.96, 0.5), (3.12, 0.5), (3.12, -0.5), (2.96, -0.5)], 'Toy', '#1a1b1e', c=(74.0, CY, 7.0), rot=(0, 90, 0), seg=44, caps=False, fin=SATIN)


def seat(m, x, y, w, back, col, head=True):
    m.box((x, y, 6.3), (4.4, w, 1.5), 'Weave', col, bevel=0.45, seg=3); m.box((x - 2.5, y, 6.3 + back / 2), (1.3, w, back), 'Weave', col, rot=(0, -9, 0), bevel=0.45, seg=3)
    for i in range(int(w / 0.9)): m.box((x - 1.72 - 0.0, y - w / 2 + 0.7 + i * 0.9, 6.3 + back / 2), (0.12, 0.07, back - 1.2), 'Weave', shade(col, 0.6), rot=(0, -9, 0))
    if head: m.box((x - 3.15, y, 7.1 + back), (0.9, 2.2, 1.3), 'Weave', col, rot=(0, -9, 0), bevel=0.35, seg=3); [m.toy('cyl', (x - 3.0, y + s * 0.5, 6.3 + back), 0.09, 1.2, 'Toy', CHROME, seg=8, fin=STEEL) for s in (-1, 1)]


def Cabin(m):
    m.part = 'Cabin'; r = np.random.default_rng(69); f = lambda *a, **k: m.toy(*a, **{'fin': SATIN, **k}); tan = '#c8925a'
    m.box((46.2, CY, 3.3), (29.8, 16.8, 0.3), 'Toy', '#2a2c2e', alpha=MATT); m.box((52, CY, 3.56), (17.6, 16.4, 0.2), 'Weave', '#5a3a2a'); m.box((37, CY, 6.5), (12.6, 11.0, 0.3), 'Weave', '#5a3a2a'); m.box((43.2, CY, 5.0), (0.3, 16.4, 3.2), 'Weave', '#5a3a2a')
    for s in (-1, 1): m.box((46, CY + s * 8.42, 7.0), (28.6, 0.2, 6.2), 'Toy', '#d8b48a', bevel=0.02, alpha=SKIN); f('box', (54.6, CY + s * 8.15, 8.2), (4.4, 0.5, 0.6), 'Toy', '#a87a48', bevel=0.2); f('box', (45.8, CY + s * 8.15, 8.2), (3.4, 0.5, 0.6), 'Toy', '#a87a48', bevel=0.2)
    m.box((45.4, CY, 15.42), (23.6, 15.6, 0.16), 'Weave', '#e8dcc4')
    seat(m, 53.2, 35.2, 4.6, 5.6, tan); seat(m, 53.2, 26.4, 4.6, 5.6, tan); seat(m, 45.0, CY, 14.6, 3.4, tan, False)
    # the dashboard
    m.box((60.0, CY, 9.0), (1.9, 16.4, 2.4), 'Toy', '#7a4a2a', bevel=0.4, seg=3, alpha=SKIN); m.box((59.1, 35.2, 9.4), (0.5, 4.6, 1.7), 'Toy', '#1a1a1c', bevel=0.2, alpha=PLASTIC)
    for y in (33.9, 35.4, 36.7): f('cyl', (58.82, y, 9.4), 0.58, 0.08, 'Toy', '#f4f0e0', rot=(0, 90, 0), seg=24, fin=CHINA); f('ring', (58.8, y, 9.4), 0.6, 0.06, 'Toy', CHROME, rot=(0, 90, 0), seg=26, fin=STEEL); f('box', (58.76, y + 0.12, 9.5), (0.04, 0.08, 0.5), 'Toy', '#d02020', rot=(30, 0, 0)); m.box((58.77, y, 9.05), (0.02, 0.4, 0.08), 'Glow', '#7dffb0', alpha=0)
    f('box', (58.95, 30.6, 9.2), (0.3, 2.8, 1.2), 'Toy', '#c8ccd0', bevel=0.08, fin=STEEL); m.box((58.78, 30.6, 9.35), (0.04, 1.6, 0.4), 'Glow', '#ffc060', alpha=0); [f('cyl', (58.74, 30.6 + s * 1.05, 9.0), 0.2, 0.2, 'Toy', '#202020', rot=(0, 90, 0), seg=14) for s in (-1, 1)]; f('box', (58.95, 26.4, 9.0), (0.2, 4.0, 1.3), 'Toy', '#8a5430', bevel=0.1)
    with m.inside(at((57.2, 35.2, 10.0), (0, -62, 0))): f('ring', (0, 0, 0), 1.9, 0.17, 'Toy', '#efe4c8', seg=44, fin=CHINA); [f('tube', [(math.cos(a) * 0.3, math.sin(a) * 0.3, -0.2), (math.cos(a) * 1.85, math.sin(a) * 1.85, 0)], 0.11, 'Toy', CHROME, seg=8, fin=STEEL) for a in (0.2, 2.94, 4.71)]; f('cyl', (0, 0, -0.15), 0.5, 0.3, 'Toy', '#a02020', seg=24, bevel=0.08); f('cyl', (0, 0, -1.8), 0.22, 3.2, 'Toy', '#202224', seg=12)
    f('tube', [(55.0, 31.4, 3.6), (54.6, 31.4, 6.2)], 0.1, 'Toy', CHROME, seg=8, fin=STEEL); f('ball', (54.6, 31.4, 6.4), 0.34, 'Toy', '#181818', seg=16, fin=CHINA)
    f('box', (57.6, 30.8, 14.9), (0.35, 2.8, 0.9), 'Toy', '#1a1a1c', bevel=0.14)
    # what a family leaves in a car
    for n, x, y, z, rot, s, q, h in (('toy_duck', 60.2, 27.6, 10.2, 90, 12, 0.7, 1.2), ('toy_dinosaur', 45.6, 27.0, 7.1, 60, 8, 1.2, 1.6), ('toy_ball', 36.4, 36.0, 6.7, 0, 9, 1.0, 1.8), ('supply_toolbox_open', 37.6, 27.4, 6.7, 90, 8, 1.8, 2.4), ): fits(m, n, x, y, z, rot, s, q, h, smooth=60)
    w = soft(pack('fair_claw_prize_bear', 5.0, bevel=0, smooth=75)); m.join(w, at((45.6, 36.0, 7.0), (0, 0, 90)))
    m.lamp((46, 31, 14.6), 320, 0.5, '#ffe0b0'); m.ball((45.4, CY, 15.2), 0.5, 'Glow', '#ffe8c0', seg=14, alpha=0)


def Belly(m):
    m.part = 'Belly'; f = lambda *a, **k: m.toy(*a, **{'fin': IRON, **k}); r = np.random.default_rng(70)
    for y in (26.0, 36.0): m.box((52, y, 3.05), (40, 0.9, 0.35), 'Sheet', '#6a5a4c', bevel=0.05)
    for x in (34, 43, 50, 58): m.box((x, CY, 3.08), (0.8, 10, 0.28), 'Sheet', '#6a5a4c', bevel=0.05)
    f('tube', [(39, 24.6, 3.12), (39, 37.4, 3.12)], 0.32, 'Toy', '#4a4640', seg=12); f('ball', (39, CY, 3.2), (0.9, 0.9, 0.55), 'Toy', '#4a4640', seg=18); f('tube', [(39.6, CY, 3.15), (58, CY, 3.15)], 0.22, 'Toy', '#5a564e', seg=12)
    f('tube', [(64, 34.4, 3.0), (52, 34.4, 2.86), (44, 34.6, 2.86), (42, 34.8, 2.8)], 0.30, 'Toy', '#8a7460', seg=12, smooth_path=3); f('cyl', (37.4, 35.4, 2.75), 0.62, 5.4, 'Toy', '#9a846c', rot=(0, 90, 0), seg=22, bevel=0.15); f('tube', [(34.8, 35.4, 2.75), (32.0, 35.6, 2.7), (29.4, 35.8, 2.6)], 0.27, 'Toy', '#a89078', seg=12, smooth_path=3)
    f('box', (62.4, CY, 2.95), (6.0, 3.4, 0.8), 'Toy', '#35332f', bevel=0.2); f('box', (45.8, 26.2, 3.1), (5.4, 0.7, 0.4), 'Toy', '#3a342c')
    for x, y in ((39.4, 30.8), (45.6, 30.9), (50.6, 29.3)): f('ball', (x, y, 2.86), (0.24, 0.24, 0.12), 'Toy', '#120c08', seg=12, fin=CHINA); f('cyl', (x, y, 0.012), 1.0, 0.015, 'Toy', '#0e0a08', seg=26, fin=CHINA)
    fits(m, 'supply_paint_tray', 50.0, 34.6, 0, 20, 7, 1.4, 0.8); fits(m, 'tool_socket_wrench', 44.4, 27.6, 0.05, 30, 8, 0.8, 0.3)
    [m.lamp((x, y, 1.4), w, 0.4, '#ffd8a0') for x, y, w in ((44, 35.6, 260), (54, 34.6, 190), (35, 26.4, 170))]; m.box((44, 37.0, 0.6), (1.6, 0.8, 1.2), 'Toy', '#e0a020', bevel=0.1, alpha=PLASTIC); m.box((44, 36.56, 0.7), (1.2, 0.06, 0.7), 'Glow', '#fff0d0', alpha=0)


# ---------------------------------------------------------------- the rest of it

def Corner(m):
    m.part = 'Corner'; r = np.random.default_rng(71)
    for n, x, y, z, rot, s, q, h in (('bicycle_road', 31.0, 2.6, 7.2, 90, 9, 2.0, 9), ('supply_tool_chest', 44.0, 3.4, 0, 180, 11, 3, 9), ('shopfloor_band_saw', 53.4, 3.6, 0, 180, 9, 3, 16), ('shopfloor_table_saw', 70.0, 7.6, 0, 160, 9, 4, 9), ('shopfloor_welder', 60.6, 3.8, 0, 180, 9, 3, 5.4), ('farm_tool_lawnmower', 22.0, 5.4, 0, 200, 7, 3, 6), ('raceway_tire_rack', 84.0, 3.4, 0, 180, 5, 3, 9), ('supply_lumber_stack', 93.4, 4.0, 0, 180, 7, 4, 4), ('shopfloor_sawhorse', 79.4, 9.6, 0, 100, 7, 2.6, 5), ('farm_tool_rake', 38.0, 1.0, 0, 180, 9, 1, 9), ('farm_tool_spade', 36.0, 1.0, 0, 180, 9, 1, 9), ('shopfloor_generator', 100.6, 3.8, 0, 180, 7, 3, 5), ('raceway_pit_crew_jack', 54.6, 45.0, 0, 70, 7, 2.6, 3), ('supply_toolbox_open', 66.4, 44.4, 0, 160, 10, 2.4, 3), ('shopfloor_work_light', 80.4, 40.4, 0, 230, 7, 2.2, 9), ('supply_paint_can_open', 46.0, 44.4, 0, 0, 9, 1, 2), ('dog_golden', 58.0, 47.6, 0, 200, 6.5, 3, 4), ('toy_car', 33.4, 45.6, 0, 60, 9, 1.4, 1.2), ('farm_tool_rubber_boots', 9.6, 46.6, 0, 60, 7, 1.2, 3)): fits(m, n, x, y, z, rot, s, q, h, smooth=60)
    # the fridge with the good drinks, a dartboard, a calendar, and the box that the glove lives in
    m.box((9.4, 58.2, 8.0), (7.6, 6.4, 16), 'Toy', '#d8dcd4', bevel=0.5, seg=3, alpha=CHINA); m.box((9.4, 54.94, 11.0), (7.2, 0.3, 9.4), 'Toy', '#e4e8e0', bevel=0.14, alpha=CHINA); m.toy('tube', [(6.6, 54.6, 8.6), (6.6, 54.3, 9.0), (6.6, 54.3, 12.0), (6.6, 54.6, 12.4)], 0.16, 'Toy', CHROME, seg=8, fin=STEEL)
    for i, (x, z, w) in enumerate(((9.6, 13.4, 'art1'), (11.4, 10.6, 'art2'), (8.9, 9.6, 'recipe'))): m.label((x, 54.76, z), (1.8, 1.8), w, rot=(0, r.uniform(-8, 8), 0)); m.toy('ball', (x, 54.72, z + 0.7), 0.16, 'Toy', FAIRY[i], seg=8)
    with m.inside(at((76.0, 0.35, 12.5), (0, 0, 180))):
        m.toy('cyl', (0, 0, 0), 3.0, 0.4, 'Toy', '#141414', rot=(90, 0, 0), seg=44, fin=MATT)
        for i in range(20):
            a, b = (i - 0.5) * math.pi / 10, (i + 0.5) * math.pi / 10
            for q0, q1, c in ((0.35, 1.5, ('#e8dcc0', '#181818')), (1.5, 1.68, ('#c02828', '#2a8a40')), (1.68, 2.4, ('#e8dcc0', '#181818')), (2.4, 2.58, ('#c02828', '#2a8a40'))): m.quad([(math.cos(a) * q0, -0.22, math.sin(a) * q0), (math.cos(a) * q1, -0.22, math.sin(a) * q1), (math.cos(b) * q1, -0.22, math.sin(b) * q1), (math.cos(b) * q0, -0.22, math.sin(b) * q0)], 'Toy', c[i % 2], alpha=MATT)
        m.toy('cyl', (0, -0.21, 0), 0.34, 0.05, 'Toy', '#c02828', rot=(90, 0, 0), seg=16, fin=MATT)
        for x, z, c in ((0.6, 1.4, '#e8b020'), (-1.2, 0.4, '#2a6ad0'), (4.0, -1.6, '#2a6ad0')): m.toy('tube', [(x, -0.2, z), (x + 0.1, -1.4, z - 0.1)], 0.05, 'Toy', '#c8ccd0', seg=6, fin=STEEL); [m.box((x + 0.1, -1.6, z - 0.1), (0.5, 0.6, 0.02), 'Toy', c, rot=(0, q, 0)) for q in (0, 90)]
    m.box((56.0, 0.75, 20.0), (3.4, 1.5, 3.4), 'Rough', '#b88a50', bevel=0.08); m.toy('ring', (56.0, 1.55, 20.0), 1.2, 0.16, 'Toy', '#d02828', rot=(90, 0, 0), seg=30); m.toy('cyl', (56.0, 1.51, 20.0), 1.15, 0.06, 'Toy', '#140c08', rot=(90, 0, 0), seg=30, fin=MATT)


def Loft(m):
    m.part = 'Loft'; r = np.random.default_rng(72); z = 17.25
    for y in (1.6, 2.9, 11.4, 12.7, 14.0): [m.box(((a + b) / 2, y, z + 0.1), (b - a, 1.22, 0.24), 'Rough', shade('#b88c5c', r.uniform(0.85, 1.08)), bevel=0.04, seg=1) for a, b in ((25.6, 52.6), (59.4, 80.4))]
    z += 0.24
    def boxy(x, y, w, d, h, c='#c89a66', rot=0.0, label=None):
        if min(near((x + a * w / 2, y + b * d / 2, z + h * q)) for a in (-1, 0, 1) for b in (-1, 0, 1) for q in (0.2, 0.6, 1)) < 0.9: return
        m.box((x, y, z + h / 2), (w, d, h), 'Card', shade(c, r.uniform(0.85, 1.08)), rot=(0, 0, rot), bevel=0.07, seg=1); m.box((x, y, z + h + 0.01), (w * 0.98, 0.5, 0.02), 'Toy', '#c8a878', rot=(0, 0, rot), alpha=PLASTIC); label and m.label((x, y + d / 2 + 0.02, z + h / 2), (w * 0.6, h * 0.4), label, rot=(0, 0, 180 + rot))
    for i in range(9): boxy(27.5 + i * 2.95 + r.uniform(-0.2, 0.2), 2.2, r.uniform(2.0, 2.7), 2.4, r.uniform(1.6, 3.8), label=('fragile' if i % 3 == 0 else None)); boxy(60.8 + i * 2.2, 2.2, 2.0, 2.3, r.uniform(1.4, 3.4)); boxy(27.4 + i * 2.95, 12.8, r.uniform(2.0, 2.7), 2.6, r.uniform(1.6, 4.0)); boxy(61.0 + i * 2.2, 12.8, 2.0, 2.4, r.uniform(1.4, 3.8))
    # skis, a rolled-up rug, a sledge, and Christmas, which has its own box
    for y in (15.4, 15.8): m.box((40, y, z + 0.3), (17, 0.32, 0.12), 'Toy', '#d02a3a', bevel=0.03, alpha=CHINA)
    m.tube([(62, 15.6, z + 0.7), (78, 15.6, z + 0.7)], 0.7, 'Weave', '#8a3a30', seg=20); string(m, [(27, 4.0, z + 0.4), (39, 4.0, z + 0.5), (51.5, 4.0, z + 0.3)], 1.0, 0.09, sag=0.9)
    for n, x, y, rot, s, q, h in (('toy_drum', 51.0, 12.6, 0, 9, 1, 1.4), ('bird_robin', 47.0, 15.8, 0, 8, 0.5, 1)): fits(m, n, x, y, z, rot, s, q, h, smooth=60)
    for x, y in ((44, 9.2), (80, 10), (98, 6)): # cobwebs
        for i in range(5): m.toy('tube', [(x, y, 22 + i * 0.5), (x + 0.4 + i * 0.5, y + 0.2, 23.6)], 0.012, 'Toy', '#d8d8d8', seg=3, fin=MATT) if clear_((x, y, 22), 0.6, 0.6) else None


PARTS = {f.__name__: f for f in (Room, Roof, Outside, Lawn, Sky, Bench, Tools, Shelves, Tyres, Car, Engine, Cabin, Belly, Corner, Loft)}


# ---------------------------------------------------------------- what moves: forward is y, up is z

def _new(name): m = Model(name); m.part = 'Body'; return m


def Saw():
    """The part of the saw that comes down: 0 is the middle of the blade, which turns round x."""
    m = _new('Saw'); f = lambda *a, **k: m.toy(*a, **{'fin': PLASTIC, **k})
    teeth = [(math.cos(a) * q, math.sin(a) * q) for i in range(40) for a, q in ((i * 0.15708, 2.1), (i * 0.15708 + 0.10, 1.92))]; m.slab(teeth, 0.07, 'Toy', '#d4d8dc', at((-0.035, 0, 0), (0, 90, 0)), smooth=10, alpha=STEEL); f('cyl', (0, 0, 0), 0.6, 0.3, 'Toy', '#2a2c30', rot=(0, 90, 0), seg=24, fin=IRON); f('ring', (0.05, 0, 0), 1.3, 0.03, 'Toy', '#d02828', rot=(0, 90, 0), seg=40)
    for s in (-1, 1): m.slab([(math.cos(a) * 2.4, math.sin(a) * 2.4) for a in np.linspace(0.12, math.pi - 0.12, 19)], 0.10, 'Toy', '#d8a020', at((s * 0.42 - 0.05, 0, 0.1), (90, 0, 90)), alpha=PLASTIC)
    m.cloth(lambda u, v: ((v - 0.5) * 0.9, math.cos(0.12 + u * (math.pi - 0.24)) * 2.42, 0.1 + math.sin(0.12 + u * (math.pi - 0.24)) * 2.42), 18, 1, 'Toy', '#d8a020', thick=0.08, alpha=PLASTIC)
    f('cyl', (1.4, 0.2, 0.9), 0.8, 2.0, 'Toy', '#2a2c30', rot=(0, 90, 0), seg=26, bevel=0.12); f('box', (0, 2.9, 1.7), (1.3, 3.4, 1.0), 'Toy', '#2a2c30', bevel=0.2); f('box', (0, 4.1, 1.7), (1.9, 1.4, 1.8), 'Toy', '#d8a020', bevel=0.2); f('tube', [(0, 0.6, 2.4), (0, 0.4, 3.4), (0, -1.0, 3.7), (0, -2.0, 2.9), (0, -2.0, 1.4)], 0.24, 'Toy', '#1a1b1e', seg=12, smooth_path=4, fin=RUBBER)
    return m


def Drill():
    m = _new('Drill'); f = lambda *a, **k: m.toy(*a, **{'fin': STEEL, **k})
    f('lathe', [(0, 0), (0.15, 0.22), (0.15, 1.6)], 'Toy', '#c8b070', seg=14, caps=False)
    for q in (0, math.pi): f('tube', [(math.cos(q + t * 1.6) * 0.14, math.sin(q + t * 1.6) * 0.14, 0.2 + t * 0.12) for t in np.linspace(0, 11, 45)], 0.045, 'Toy', '#e0c880', seg=5)
    f('lathe', [(0.2, 1.5), (0.45, 1.9), (0.55, 2.2), (0.55, 2.9), (0.42, 3.1), (0.42, 5.2), (0, 5.2)], 'Toy', '#9a9ea4', seg=26); [f('box', (math.cos(i * 1.047) * 0.55, math.sin(i * 1.047) * 0.55, 2.55), (0.05, 0.16, 0.5), 'Toy', '#5a5e64', rot=(0, 0, math.degrees(i * 1.047))) for i in range(6)]
    return m


def CarFan():
    m = _new('CarFan'); f = lambda *a, **k: m.toy(*a, **{'fin': SATIN, **k}); f('cyl', (0, 0, 0), 0.52, 0.6, 'Toy', '#c8ccd0', rot=(90, 0, 0), seg=26, bevel=0.06, fin=STEEL); [f('cyl', (math.cos(a) * 0.3, 0.32, math.sin(a) * 0.3), 0.08, 0.1, 'Toy', '#4a4e54', rot=(90, 0, 0), seg=6, fin=IRON) for a in np.arange(4) * 1.571 + 0.4]
    for i in range(4):
        with m.inside(turn(y=i * 90)): m.cloth(lambda u, v: ((v - 0.5) * (0.72 + 0.26 * math.sin(u * 2.2)), (0.5 - v) * 0.26 * (1.2 - 0.5 * u), 0.42 + u * 2.28), 14, 6, 'Toy', '#e0b020', thick=0.06, alpha=SATIN)
    return m


def Dice():
    m = _new('Dice'); w = '#f4f0e8'
    for y, z, c in ((0.55, -2.9, 1), (-0.45, -3.5, 0)):
        m.box((0, y, z), (0.84, 0.84, 0.84), 'Weave', '#e83a6a' if c else w, bevel=0.14, seg=3); m.wire([(0, 0, 0), (0, y * 0.6, z * 0.5), (0, y, z + 0.4)], 0.035, 'Toy', '#f4f4f4', seg=5, alpha=MATT); dot = '#ffffff' if c else '#202020'; q = 0.42
        for n, spots in (((1, 0, 0), ((0, 0), (0.2, 0.2), (-0.2, -0.2))), ((-1, 0, 0), ((0.2, 0.2), (-0.2, -0.2), (0.2, -0.2), (-0.2, 0.2))), ((0, 1, 0), ((0.18, 0.18), (-0.18, -0.18))), ((0, -1, 0), ((0, 0), (0.2, 0.2), (-0.2, -0.2), (0.2, -0.2), (-0.2, 0.2))), ((0, 0, 1), ((0, 0),)), ((0, 0, -1), ((0.2, 0.2), (-0.2, 0.2), (0.2, 0), (-0.2, 0), (0.2, -0.2), (-0.2, -0.2)))):
            n = Vector(n); a = n.orthogonal().normalized(); b = n.cross(a)
            for u, v in spots: m.toy('ball', Vector((0, y, z)) + n * q + a * u + b * v, 0.075, 'Toy', dot, seg=8, fin=MATT)
    return m


def Door():
    """Four boards high, with windows in one of them; x is thin, z = 0 its lower edge."""
    m = _new('Door'); c = '#e8e2d2'
    for i in range(4):
        z = i * 4.5; m.box((0, 0, z + 2.25), (0.5, 36.8, 4.4), 'Toy', c, bevel=0.08, alpha=SATIN)
        for k in range(6):
            y = -15.3 + k * 6.12
            for s in (-1, 1):
                if i == 2: m.box((s * 0.27, y, z + 2.25), (0.06, 4.6, 2.6), 'Toy', '#6a8a9a', bevel=0.02, alpha=CHINA); m.box((s * 0.31, y, z + 2.25), (0.08, 0.2, 2.6), 'Toy', c, alpha=SATIN)
                else: m.box((s * 0.27, y, z + 2.25), (0.12, 4.8, 2.9), 'Toy', shade(c, 0.90), bevel=0.05, seg=1, alpha=SATIN)
    m.box((0, 0, 0.1), (0.62, 36.8, 0.24), 'Toy', '#1a1a1c', bevel=0.06, alpha=RUBBER)
    for i in range(30): m.box((0, -17.8 + i * 1.23, 0.42), (0.56, 0.62, 0.34), 'Toy', '#e8b820' if i % 2 else '#1a1a1c', alpha=SATIN)
    return m


def Creeper():
    m = _new('Creeper'); f = lambda *a, **k: m.toy(*a, **k); f('box', (0, 0, 0.72), (3.8, 3.0, 0.3), 'Toy', '#c82a2a', bevel=0.12); m.box((0, 0, 0.98), (3.2, 2.4, 0.36), 'Weave', '#26282c', bevel=0.15)
    for x in (-1.5, 1.5):
        for y in (-1.1, 1.1): f('cyl', (x, y, 0.3), 0.3, 0.24, 'Toy', '#1a1a1c', rot=(90, 0, 0), seg=16, fin=RUBBER)
    f('lathe', [(0.72, 0), (0.74, 0.06), (0.70, 0.1), (0.70, 1.2), (0.74, 1.24), (0.72, 1.3), (0.6, 1.26), (0, 1.26)], 'Toy', '#d8b030', c=(0, 0, 1.15), seg=30, fin=SATIN); f('cyl', (0, 0, 1.75), 0.715, 0.5, 'Toy', '#f4f0e4', seg=30, fin=SATIN); return m


def Hook():
    m = _new('Hook'); f = lambda *a, **k: m.toy(*a, **{'fin': IRON, **k})
    for i in range(19): f('ring', (0, 0, -0.2 - i * 0.39), 0.16, 0.05, 'Toy', '#8a8e94', rot=(90, 0, 90 * (i % 2)), seg=12, sides=6, fin=STEEL)
    f('box', (0, 0, -8.1), (0.9, 1.0, 1.5), 'Toy', '#e0a820', bevel=0.2, fin=SATIN); f('cyl', (0, 0, -8.1), 0.5, 1.0, 'Toy', '#2a2c30', rot=(0, 90, 0), seg=22)
    f('tube', [(0, 0, -8.8), (0, 0, -9.2), (0, 0.42, -9.6), (0, 0.38, -10.2), (0, -0.05, -10.45), (0, -0.45, -10.1), (0, -0.5, -9.75)], [0.18, 0.18, 0.2, 0.24, 0.22, 0.17, 0.08], 'Toy', '#a8acb2', seg=12, smooth_path=5, fin=STEEL); return m


def Lamp():
    m = _new('Lamp'); f = lambda *a, **k: m.toy(*a, **{'fin': SATIN, **k}); m.wire([(0, 0, 0), (0.05, 0, -4), (0, 0, -8.2)], 0.07, 'Toy', '#1a1a1c', seg=6, alpha=RUBBER)
    f('lathe', [(0.2, -8.1), (0.34, -8.4), (0.4, -8.7), (1.5, -9.4), (1.52, -9.5), (1.42, -9.46), (0.36, -8.8)], 'Toy', '#2a7a5a', seg=40, fin=CHINA, caps=False); f('ball', (0, 0, -9.1), 0.36, 'Glow', '#ffe4b0', seg=18, fin=0); return m


def Glove():
    m = _new('Glove'); red, white = '#d02430', '#f4efe2'
    m.blob([((0, 0.16, 0.08), (0.62, 0.60, 0.60)), ((0, 0.42, -0.02), (0.66, 0.40, 0.50)), ((0, -0.42, 0), (0.42, 0.42, 0.40))], 'Toy', red, voxel=0.055, smooth=5, faces=2200, alpha=CHINA)
    m.toy('tube', [(0.42, -0.42, 0.20), (0.66, -0.10, 0.34), (0.66, 0.26, 0.42), (0.50, 0.56, 0.42)], [0.16, 0.25, 0.27, 0.17], 'Toy', shade(red, 0.86), seg=18, smooth_path=4, fin=CHINA)
    m.toy('tube', [(math.cos(a) * 0.60, 0.56 + math.sin(a) * 0.12, -0.02 + math.sin(a) * 0.40) for a in np.linspace(2.9, 6.5, 15)], 0.02, 'Toy', '#7a1018', seg=6, fin=MATT)
    m.toy('cyl', (0, -0.90, 0), 0.47, 0.62, 'Toy', white, rot=(90, 0, 0), seg=28, bevel=0.1, fin=SATIN); m.toy('ring', (0, -0.64, 0), 0.46, 0.05, 'Toy', red, rot=(90, 0, 0), seg=28)
    for i in range(3): m.toy('tube', [(-0.16, -0.74 - i * 0.16, 0.46), (0.16, -0.82 - i * 0.16, 0.46)], 0.03, 'Toy', '#2a2c30', seg=6, fin=MATT); m.toy('tube', [(0.16, -0.74 - i * 0.16, 0.46), (-0.16, -0.82 - i * 0.16, 0.46)], 0.03, 'Toy', '#2a2c30', seg=6, fin=MATT)
    return m


def GloveArm():
    m = _new('GloveArm'); m.toy('tube', [(math.cos(t * 2 * math.pi * 9) * 0.34, t, math.sin(t * 2 * math.pi * 9) * 0.34) for t in np.linspace(0, 1, 9 * 14 + 1)], 0.035, 'Toy', '#d0d4d8', seg=6, fin=STEEL); return m


MOVING = {f.__name__: f for f in (Saw, Drill, CarFan, Dice, Door, Creeper, Hook, Lamp, Glove, GloveArm)}
