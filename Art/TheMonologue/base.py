"""The Monologue's workbench: Heist's (../Heist/kit.py) with the lair's own materials, folder and measurements.

Same axes: z is up, a model's front looks along -y. A spot (x, height, z) in Unity's lair is at (-x, -z, height) here: see
spot(). The game looks along Unity's +z, so its camera looks along -y here, and Unity's right is on its right.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('LAIR_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))  # its kit; anything else here goes first
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, at, turn, move, rgb, shade, scale

HEIST = kit.OUT
kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'TheMonologue')
os.makedirs(OUT, exist_ok=True)

# The lair, in metres. Sim/Plan.cs has the same numbers: change both.
FLOORS, PITCH, HIGH = 5, 5.0, 4.3       # how many, from one to the next, and how high a room is inside
HALF, FRONT, BACK = 15.4, -1.5, 4.2     # half its length; where it is cut open, and its back wall
TUBE = 13.7                             # how far out the tubes stand
HATCH, SHARKS = 2.4, 4.4                # how wide a trapdoor and the shark tank's lid are
STAGE, BUTTON, VILLAIN = 8.6, 10.3, 12.6  # where the stage begins, the button and the villain on it
STEP = 0.0
TOP = 30.0                              # the rim of the crater
SEA = -0.9
# What stands where on each floor, from the left: H henchmen, S sharks, L laser, T trapdoor, P press.
PLAN = ['HSL', 'PHT', 'LTP', 'TLP', 'HLT']
SLOTS = (-7.0, 0.0, 7.0)
LAST = 5.6                              # the trapdoor in front of the stage


def slots():
    for f, row in enumerate(PLAN):
        for x, kind in zip(SLOTS, row):
            yield f, kind, LAST if f == 4 and x > 0 else x


kit.MATERIALS.update({
    'Rock': ('Stone', 3.4, 0.12, 0.0), 'Wall': ('Concrete', 4.0, 0.22, 0.0), 'Deck': ('Concrete', 3.0, 0.62, 0.0), 'Steel': ('Metal', 0.9, 0.55, 0.85), 'Check': ('Tiles', 2.0, 0.8, 0.0),
    'Skin': ('Smooth', 1.0, 0.42, 0.0), 'Suit': ('Fabric', 0.12, 0.2, 0.0), 'Satin': ('Smooth', 1.0, 0.62, 0.0), 'Shine': ('Smooth', 1.0, 0.92, 0.0), 'Fur': ('Plaster', 0.3, 0.05, 0.0),
    'Screen': ('Smooth', 1.0, 0.8, 0.0), 'Water': ('Smooth', 1.0, 0.95, 0.0), 'Sky': ('Smooth', 1.0, 0.0, 0.0), 'Pane': ('Smooth', 1.0, 0.95, 0.0),
})


def spot(x, h=0.0, z=0.0):
    return Vector((-x, -z, h))


def ramp(a, b, v):
    t = min(1.0, max(0.0, (v - a) / (b - a)))
    return t * t * (3 - 2 * t)


def mix(a, b, t):
    a, b = (rgb(c) if isinstance(c, str) else c for c in (a, b))
    return tuple(p + (q - p) * t for p, q in zip(a, b))


class Model(kit.Model):
    """As in the kit, with shapes placed the way Unity has it: (x, height, z) and sizes (wide, high, deep)."""

    def block(self, x, h, z, w, t, d, mat, col, bevel=0.0, **k):
        """x, h, z: the middle."""
        self.box(spot(x, h, z), (w, d, t), mat, col, bevel, **k)

    def span(self, x0, x1, h0, h1, z0, z1, mat, col, bevel=0.0, **k):
        self.block((x0 + x1) / 2, (h0 + h1) / 2, (z0 + z1) / 2, abs(x1 - x0), abs(h1 - h0), abs(z1 - z0), mat, col, bevel, **k)

    def pipe(self, points, r, mat, col, **k):
        self.tube([spot(*p) for p in points], r, mat, col, **k)

    def post(self, x, h0, h1, z, r, mat, col, **k):
        self.cyl(spot(x, (h0 + h1) / 2, z), r, abs(h1 - h0), mat, col, **k)

    def disc(self, x, h, z, r, deep, mat, col, **k):
        """A wheel or a lamp that faces whoever is looking."""
        self.cyl(spot(x, h, z), r, deep, mat, col, rot=(90, 0, 0), **k)

    def sign(self, words, x, h, z, size, mat, col, deep=0.008, **k):
        """Letters on the back wall, read from the front of the lair."""
        self.text(words, spot(x, h, z), size, mat, col, deep, rot=(90, 0, 180), **k)

    def picture(self, x0, x1, h0, h1, z, mat, col, uv=(0, 0, 1, 1), **k):
        """A flat panel that faces the front, with its own texture coordinates."""
        self.quad([spot(x0, h0, z), spot(x1, h0, z), spot(x1, h1, z), spot(x0, h1, z)], mat, col, uv=uv, **k)

    def fade(self, corners, colors, mat='Sky'):
        """Four corners, anticlockwise from the front, each with its own colour."""
        self.quad(corners, mat, '#ffffff')
        c = self.bins[(self.part, mat)]['c']
        for i, col in enumerate(colors): c[len(c) - 4 + i] = (*(rgb(col) if isinstance(col, str) else col), 0.0)

    def stripes(self, x0, x1, h, z0, z1, one='#e8b020', other='#1d1d20', wide=0.22, thick=0.012, mat='Paint'):
        """Slanted warning stripes lying on a floor."""
        n = max(2, int(round((x1 - x0) / wide)))
        d = z1 - z0
        for i in range(n):
            a, b = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n
            s = min(d, (x1 - x0) / n)
            q = [spot(a, h + thick, z0), spot(b, h + thick, z0), spot(min(x1, b + s), h + thick, z1), spot(min(x1, a + s), h + thick, z1)]
            self.quad(q, mat, one if i % 2 == 0 else other)


# ---------------------------------------------------------------- materials, as Blender shows them

def image(name, color=True):
    for folder in (OUT, HEIST, WORK):
        path = os.path.join(folder, name + '.png')
        if os.path.exists(path):
            im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
            im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
            im.alpha_mode = 'CHANNEL_PACKED'
            return im


plain = kit.material
GLOW = 5.0
TEAM = {'color': (0.85, 0.16, 0.12)}  # what takes a player's colour, in previews


def material(name):
    m = bpy.data.materials.get(name)
    if m:
        return m
    m = plain(name)
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    col = [x for x in n if x.type == 'VERTEX_COLOR'][0]
    if name in ('Glow', 'Sky', 'Screen'):
        l.new(col.outputs['Color'], b.inputs['Emission Color'])
        b.inputs['Emission Strength'].default_value = {'Glow': GLOW, 'Sky': 1.0, 'Screen': 1.2}[name]
        if name == 'Sky':
            for k in list(b.inputs['Base Color'].links): l.remove(k)
            b.inputs['Base Color'].default_value = (0, 0, 0, 1)
            b.inputs['Specular IOR Level'].default_value = 0
    if name == 'Screen' and image('Screens'):
        t = n.new('ShaderNodeTexImage'); t.image = image('Screens')
        for s in ('Base Color', 'Emission Color'):
            for k in list(b.inputs[s].links): l.remove(k)
            l.new(t.outputs['Color'], b.inputs[s])
    if name == 'Pane':
        b.inputs['Transmission Weight'].default_value = 1; b.inputs['Roughness'].default_value = 0.0; b.inputs['IOR'].default_value = 1.05
    if name in ('Suit', 'Satin', 'Paint', 'Shine', 'Fabric'):
        # vertex alpha: how much of the player's colour it takes
        src = b.inputs['Base Color'].links[0].from_socket
        t = n.new('ShaderNodeMix'); t.data_type, t.blend_type = 'RGBA', 'MULTIPLY'
        l.new(col.outputs['Alpha'], t.inputs['Factor']); l.new(src, t.inputs['A']); t.inputs['B'].default_value = (*(v ** 2.2 for v in TEAM['color']), 1)
        t.name = 'team'
        l.new(t.outputs['Result'], b.inputs['Base Color'])
    return m


kit.image, kit.material = image, material
