"""Blockfall's workbench: Dumpster Dive's (../DumpsterDive/base.py), with this game's materials and folders.

A spot (x, y, z) of the game is at (-x, -z, y) here: G() turns one into the other. A model's front looks along -y, its right hand
is at -x. One material does for everything (FallSolid.shader); a vertex carries
    colour  as picked by eye                         alpha  how much light gets there (0 dark corner, 1 open)
    uv2     what it is made of (KINDS), and how much it shines
"""
import os, sys
HERE = os.path.dirname(os.path.abspath(__file__))
os.environ['DUMP_WORK'] = WORK = os.environ.get('FALL_WORK', os.path.join(HERE, 'work'))
sys.path.append(os.path.join(HERE, '..', 'DumpsterDive'))
sys.dont_write_bytecode = True
import base
from base import *

os.makedirs(WORK, exist_ok=True)
kit.OUT = OUT = base.OUT = os.path.join(os.path.dirname(base.OUT), 'Blockfall')
os.makedirs(OUT, exist_ok=True)

# What FallSolid.shader calls each material, and how much it shines unless told otherwise.
KINDS.clear()
KINDS.update({'Paint': (0, 0.42), 'Stone': (1, 0.12), 'Metal': (2, 0.60), 'Rubber': (3, 0.25), 'Suit': (4, 0.12), 'Skin': (5, 0.38), 'Glow': (6, 0.0), 'Gold': (7, 0.80), 'Plain': (8, 0.45)})
kit.MATERIALS.clear()
kit.MATERIALS.update({k: ('', 0.0, 0.3, 0.0) for k in KINDS})

CELL, HALF = 2.0, 8.0  # Rules.Cell, Rules.Half
CONCRETE, CONCRETE_DARK, STEEL, IRON, BLACK, WHITE, YELLOW = '#8f9196', '#55585e', '#9aa3a8', '#3d4248', '#1d1f24', '#e4e6e6', '#f2b61d'
# The seven pieces, as FallScene.cs has them: I O T S Z J L, then old concrete.
COLORS = ['#19b8d6', '#f2c21a', '#9a45d8', '#35b54a', '#e03a35', '#2f62dd', '#f07d1c', '#8b8d90']


def shown(kind):
    """What the preview should make of a material that only this game has."""
    m = bpy.data.materials.get(kind)
    if m:
        return m
    m = base.material(kind)
    b = [x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Metallic'].default_value = {'Metal': 0.8, 'Gold': 1.0}.get(kind, 0.0)
    return m


kit.material = shown
