"""The Handoff's workbench: Heist's (../Heist/kit.py) with this game's own materials and folder.

Same axes: z is up, a model's front looks along -y. A spot (x, y, z) in the game is at (-x, -z, y) here: see spot().
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('HANDOFF_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, Model, at, turn, move, scale, rgb, shade

kit.OUT = OUT = os.path.join(os.path.dirname(kit.OUT), 'TheHandoff')
os.makedirs(OUT, exist_ok=True)

# (texture, metres per tile, smoothness, metalness), as in the kit. The case and the moth have the living room's materials (DenLook.cs);
# the bridge has its own (BridgeLook.cs): Stone and Iron with light from Light.png, and Lamp, Far, which shine by themselves.
kit.MATERIALS.update({
    'Leather': ('Leather', 0.16, 0.45, 0.0), 'Steel': ('Metal', 0.8, 0.6, 0.85), 'Gloss': ('Smooth', 1.0, 0.9, 0.0), 'Paint': ('Smooth', 1.0, 0.6, 0.0), 'Cloth': ('Fabric', 0.16, 0.06, 0.0), 'Glow': ('Smooth', 1.0, 0.5, 0.0),
    'Stone': ('', 0.0, 0.3, 0.0), 'Iron': ('', 0.0, 0.5, 0.0), 'Lamp': ('', 0.0, 0.5, 0.0), 'Far': ('', 0.0, 0.0, 0.0),
})

# A briefcase, as in Stance.CaseHalf: half as wide, half as high, and how deep its bottom and its lid are.
WIDE, HIGH, DEEP, LID = 0.18, 0.125, 0.062, 0.038


def spot(x, y, z):
    return Vector((-x, -z, y))
