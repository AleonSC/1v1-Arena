"""What Kick the Can's models are made with: the shapes of Pop 'Em's fair (Art/PopEm/kit.py), but in every colour there is.

A colour is a number of the list PAINT and what it is made of, see Resources/KickTheCan/Tin.cginc: C('d8261c'), C('cfcfcf', METAL).
"""
import importlib.util, os, struct, sys
import numpy as np
HERE = os.path.dirname(os.path.abspath(__file__)); MADE = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'KickTheCan')
_s = importlib.util.spec_from_file_location('fair_kit', os.path.join(HERE, '..', 'PopEm', 'kit.py')); kit = importlib.util.module_from_spec(_s); sys.modules['fair_kit'] = kit; _s.loader.exec_module(kit)
from fair_kit import *
MATTE, METAL, ROAD, GRASS, GLOW, SHINY = range(6)
PAINT = []


def C(hex_, kind=MATTE):
    if hex_ not in PAINT: PAINT.append(hex_)
    return PAINT.index(hex_), kind


def write(path, meshes):
    """How many; and for each its name, how many points and corners, whether it bends, and then all of them. TinStage.cs reads it.
    meshes: name -> (points, normals, colours 0 to 255 with the kind last, which bone / how far along / which part, corners), already with y up."""
    with open(path, 'wb') as f:
        f.write(struct.pack('<i', len(meshes)))
        for name, (v, n, c, u, t) in meshes.items():
            rig = u is not None and bool(np.any(u)); f.write(struct.pack('<B', len(name)) + name.encode()); f.write(struct.pack('<iiB', len(v), t.size, rig))
            f.write(np.asarray(v).astype('<f4').tobytes()); f.write(np.clip(np.round(np.asarray(n) * 127), -127, 127).astype('i1').tobytes()); f.write(np.asarray(c).astype('u1').tobytes())
            if rig: f.write(np.stack([u[:, 0], u[:, 2]], 1).astype('u1').tobytes()); f.write(u[:, 1].astype('<f4').tobytes())
            f.write(np.asarray(t).astype('<u2' if len(v) < 65536 else '<u4').tobytes())


def coloured(name):
    v, n, c, u, t = kit.merged(kit.LIBRARY[name]); rgb = np.array([[int(h[i:i + 2], 16) for i in (0, 2, 4)] for h in PAINT])[c[:, 0].astype(int)]
    return v, n, np.concatenate([rgb, c[:, 1:2] * 20], 1), u, t
