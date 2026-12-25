"""Cube Rage's workbench: Heist's (../Heist/kit.py) with this game's own materials and folder.

Same axes: z is up, a model's front looks along -y. A spot (x, y, z) in the game is at (-x, -z, y) here: see spot().
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('CUBERAGE_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))
sys.dont_write_bytecode = True
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, Model, at, turn, move, scale, rgb, shade

kit.OUT = OUT = os.path.join(os.path.dirname(kit.OUT), 'CubeRage')
os.makedirs(OUT, exist_ok=True)

# A checkout of AleonSC/Model-Storage. Only room.py needs it.
STORAGE = os.environ.get('MODEL_STORAGE', os.path.expanduser('~/Model-Storage'))

# The same numbers as in Sim/Rules.cs.
UNIT, MIDDLE, HIGH, EDGE, WIDE = 0.05, 0.58, 0.70, 0.13, 0.46  # EDGE: from a player to their edge of the table. WIDE: half of it

# (texture, metres per tile, smoothness, metalness), as in the kit. CubeLook.cs goes by the names.
kit.MATERIALS.update({'Planks': ('Planks', 0.0, 0.3, 0.0), 'Plaster': ('Plaster', 0.0, 0.1, 0.0), 'Wood': ('Wood', 0.0, 0.3, 0.0), 'Flat': ('', 0.0, 0.25, 0.0), 'Glow': ('', 0.0, 0.5, 0.0), 'Chalk': ('', 0.0, 0.0, 0.0),
                      'Cube': ('', 0.0, 0.7, 0.0)})

# Sides of the cube, in the order of Puzzle.Ways: +x, -x, +y, -y, +z, -z in the game. CubeLook.cs has the same colours.
STICKERS = ['#d42a24', '#ff7a12', '#f4f4ee', '#ffd21f', '#1f5fd6', '#18a34a']
BLACK = '#17181b'


def spot(x, y, z):
    return Vector((-x, -z, y))
