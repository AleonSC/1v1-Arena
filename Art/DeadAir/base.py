"""Dead Air's workbench: Heist's (../Heist/kit.py) with the ship's own materials, folder and floor plan.

Same axes: z is up, a model's front looks along -y. A spot (x, z) on the deck plan is at (-x, -z) here: see spot().
"""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('DEADAIR_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))  # its kit; anything else here goes first
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, Model, at, turn, move, scale, rgb, shade

HEIST = kit.OUT
kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'DeadAir')
os.makedirs(OUT, exist_ok=True)

# DeadAirLook.cs has the same table.
kit.MATERIALS.update({
    'Panel': ('Panel', 2.0, 0.42, 0.0), 'Deck': ('Deck', 1.0, 0.45, 0.5), 'Quilt': ('Quilt', 0.9, 0.38, 0.0), 'Steel': ('Metal', 0.8, 0.5, 0.85),
    'Paint': ('Smooth', 1.0, 0.5, 0.0), 'Rubber': ('Leather', 0.3, 0.25, 0.0), 'Leaf': ('Smooth', 1.0, 0.35, 0.0), 'Shell': ('Smooth', 1.0, 0.85, 0.0),
    'Screen': ('Smooth', 1.0, 0.9, 0.0),
})
PLAN = json.load(open(os.path.join(HERE, 'layout.json')))
WALL, TALL, DOORTALL = PLAN['wall'], PLAN['tall'], PLAN['door']
ROOMS, BOOTHS, GAPS = PLAN['rooms'], PLAN['booths'], PLAN['gaps']

BONE, CREAM, PUTTY, STEEL, IRON, INK = '#cfc8b6', '#bdb49d', '#8d8773', '#9aa0a3', '#4a4e52', '#15171a'
ORANGE, YELLOW, RED, TEAL, OLIVE, RUST = '#c4561c', '#d9a21e', '#a3241c', '#2f5f62', '#5a5f3f', '#6e3b22'
AMBER, GREEN, WHITE, BLUE = '#ffb347', '#5dff8a', '#fff1d6', '#7fd0ff'


def spot(x, z, y=0.0):
    return Vector((-x, -z, y))


def standing(x, z, y=0.0, facing=0.0):
    """Where a model goes that stands at (x, z) and faces that many degrees clockwise from port (+z)."""
    return Matrix.Translation(spot(x, z, y)) @ turn(z=-facing)


def image(name, color=True):
    for folder in (OUT, HEIST, WORK):
        path = os.path.join(folder, name + '.png')
        if os.path.exists(path):
            im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
            im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
            im.alpha_mode = 'CHANNEL_PACKED'  # it holds the smoothness
            return im


plain = kit.material
GLOWS = 6.0


def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = plain(name)
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    if name == 'Glow': b.inputs['Emission Strength'].default_value = GLOWS
    if name == 'Screen':  # whatever picture is lying about, for looking at
        for k in list(b.inputs['Base Color'].links): l.remove(k)
        b.inputs['Base Color'].default_value = (0.004, 0.012, 0.007, 1); b.inputs['Roughness'].default_value = 0.12
        im = image('ScreenTest')
        if im:
            t = n.new('ShaderNodeTexImage'); t.image = im
            l.new(t.outputs['Color'], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 2.2
    return m


kit.image, kit.material = image, material


# ---------------------------------------------------------------- things nearly every model has

def bolts(m, spots, r=0.012, col=STEEL, rot=(90, 0, 0)):
    for p in spots: m.cyl(p, r, r * 0.9, 'Steel', col, seg=6, rot=rot)


def stripes(m, x0, x1, y, z, tall, n=None, **k):
    """Yellow and black hazard tape on something facing -y."""
    n = n or max(2, round((x1 - x0) / 0.12)); w = (x1 - x0) / n; s = tall * 0.7
    m.box(((x0 + x1) / 2, y, z), (x1 - x0, 0.004, tall), 'Paint', YELLOW, **k)
    for i in range(n):
        a = x0 + w * i
        q = [(a, z - tall / 2), (a + w * 0.5, z - tall / 2), (a + w * 0.5 + s * 0.6, z + tall / 2), (a + s * 0.6, z + tall / 2)]
        q = [(min(px, x1), pz) for px, pz in q]
        if q[1][0] - q[0][0] < 1e-3: continue
        m.quad([(px, y - 0.0035, pz) for px, pz in q], 'Paint', INK, **k)


def vents(m, x, y, z, w, h, n, col=INK, deep=0.02, mat='Paint'):
    """Slats on something facing -y."""
    m.box((x, y + 0.004, z), (w, 0.01, h), 'Paint', shade(col, 0.4))
    for i in range(n):
        m.box((x, y - 0.004, z - h / 2 + h * (i + 0.5) / n), (w, deep, h / n * 0.45), mat, shade(col, 1.7), rot=(35, 0, 0))


def lamp(m, p, r, col, feed=0.0, rot=(90, 0, 0), rim=True):
    """A round pilot light. feed: 0 always on, 1 the room's lamps, 0.5 the alarm."""
    if rim: m.cyl(p, r * 1.35, r * 0.9, 'Steel', IRON, seg=12, rot=rot)
    q = Vector(p) + turn(*rot) @ Vector((0, 0, r * 0.5))
    m.ball(tuple(q), (r, r, r * 0.6), 'Glow', col, seg=10, rot=rot, alpha=feed)


def pipe(m, pts, r, col=PUTTY, mat='Steel', clips=0.0, seg=10):
    """A pipe with elbows, and a collar every `clips` metres."""
    pts = [Vector(p) for p in pts]
    out = [pts[0]]
    for a, b, c in zip(pts, pts[1:], pts[2:]):  # rounded corners
        d, e = (a - b).normalized(), (c - b).normalized()
        k = min(r * 2.4, (a - b).length / 2, (c - b).length / 2)
        out += [b + d * k, b + (d + e) * k * 0.3, b + e * k]
    out.append(pts[-1])
    m.tube(out, r, mat, col, seg=seg)
    if clips:
        for a, b in zip(pts, pts[1:]):
            d = b - a; n = int(d.length / clips)
            for i in range(n):
                q = a + d * ((i + 0.5) / n)
                m.cyl(tuple(q), r * 1.35, r * 0.9, 'Steel', shade(col, 0.6), seg=seg, rot=[math.degrees(v) for v in d.to_track_quat('Z', 'Y').to_euler()])
