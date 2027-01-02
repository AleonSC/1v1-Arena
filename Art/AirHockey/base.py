"""Air hockey's workbench: Heist's (../Heist/kit.py) with the arcade's own materials and folder.

Same axes: z is up, a model's front looks along -y. A spot (x, z) on Unity's table is at (-x, -z) here; the ice is at height 0.
Player 1 (red) has the end at y > 0.
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('HOCKEY_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))  # its kit; anything else here goes first
import kit
from kit import bpy, math, np, Matrix, Vector

HEIST = kit.OUT
kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'AirHockey')
os.makedirs(OUT, exist_ok=True)

# The playing field and the puck, in metres. Rules.cs and Hockey.cginc have the same numbers.
HALF_W, HALF_L, CORNER = 0.78, 1.45, 0.19
PUCK = 0.06
LAMPS = HALF_L * 0.56          # how far from the middle the two lamps over the table hang
GATE = HALF_W - CORNER          # half the straight part of an end, where the goal can be
FLOOR = -0.82

kit.MATERIALS.update({
    'Carpet': ('Carpet', 1.8, 0.06, 0.0), 'Decal': ('Decals', 0.0, 0.5, 0.0), 'Screen': ('Decals', 0.0, 0.5, 0.0),
    'Rubber': ('Smooth', 1.0, 0.35, 0.0), 'Board': ('Smooth', 1.0, 0.5, 0.0), 'Ice': ('Smooth', 1.0, 0.95, 0.0),
})
PICTURES = ('Decal', 'Screen')

# Where things are on Decals.png: x, y, width, height out of 2048, from the top left.
GAMES = 'Zombies Crown Sumo Chess Checkers Snipers Spray Archery Apex Square Sunrise Heist'.split()
CELL = {}
for i, g in enumerate(GAMES):
    CELL[g] = (i % 4 * 512, i // 4 * 384, 512, 384)
    CELL[g + 'Title'] = (i % 4 * 512, 1152 + i // 4 * 96, 512, 96)
CELL.update(Side=(0, 1440, 2048, 256), Panel=(0, 1696, 512, 176), Panel2=(0, 1872, 512, 176), Poster0=(512, 1696, 256, 352), Poster1=(768, 1696, 256, 352),
            Poster2=(1024, 1696, 256, 352), Coin=(1280, 1696, 256, 352), Prize=(1536, 1696, 512, 352))


def cell(name, inset=2, flip=False):
    """The (u0, v0, u1, v1) of a picture on the sheet."""
    x, y, w, h = CELL[name]
    u0, v0, u1, v1 = (x + inset) / 2048, 1 - (y + h - inset) / 2048, (x + w - inset) / 2048, 1 - (y + inset) / 2048
    return (u1, v0, u0, v1) if flip else (u0, v0, u1, v1)


def image(name, color=True):
    for folder in (OUT, HEIST, WORK):
        path = os.path.join(folder, name + '.png')
        if os.path.exists(path):
            im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
            im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
            im.alpha_mode = 'CHANNEL_PACKED'
            return im


plain = kit.material
STRONG = {'Glow': 9.0, 'Screen': 2.2}  # how brightly lamps shine in Blender


def material(name):
    m = bpy.data.materials.get(name)
    if m:
        return m
    if name not in PICTURES and name not in ('Board', 'Ice'):
        m = plain(name)
        if name == 'Glow':
            [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0].inputs['Emission Strength'].default_value = STRONG['Glow']
        return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Roughness'].default_value = 0.06 if name == 'Ice' else 0.45
    im = image({'Board': 'BoardLook', 'Ice': 'IceLook'}.get(name, 'Decals'))
    if im:
        t = n.new('ShaderNodeTexImage'); t.image = im
        if name in ('Screen', 'Board', 'Ice'):
            l.new(t.outputs['Color'], b.inputs['Emission Color'])
            b.inputs['Emission Strength'].default_value = {'Screen': STRONG['Screen'], 'Board': 4.0, 'Ice': 1.2}[name]
            b.inputs['Base Color'].default_value = (0.012, 0.016, 0.03, 1) if name == 'Ice' else (0.01, 0.01, 0.01, 1)
        else:
            l.new(t.outputs['Color'], b.inputs['Base Color'])
    return m


kit.image, kit.material = image, material


def spot(x, z, h=0.0):
    return (-x, -z, h)
