"""The house's workbench: the living room's (../Den/base.py, itself on top of ../Heist/kit.py) with this game's folders.

Same axes: z is up, a model's front looks along -y. A spot (x, z) on the floor plan is at (-x, -z) here: see spot().
"""
import importlib.util, json, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('LAVA_WORK', os.path.join(HERE, 'work'))
os.environ['DEN_WORK'] = WORK
DEN = os.path.join(HERE, '..', 'Den')
sys.path.append(DEN)  # its models; what has the same name here goes first
_s = importlib.util.spec_from_file_location('den_base', os.path.join(DEN, 'base.py'))
den = importlib.util.module_from_spec(_s); sys.modules['den_base'] = den; _s.loader.exec_module(den)
globals().update({k: v for k, v in vars(den).items() if not k.startswith('__') and k not in ('HERE', 'WORK', 'PLAN', 'WIDE', 'DEEP', 'TALL')})

DENS = den.OUT
kit.OUT = OUT = os.path.join(os.path.dirname(kit.OUT), 'TheFloorIsLava')
os.makedirs(OUT, exist_ok=True)


def image(name, color=True):
    """This house's own pictures first, then the living room's and the museum's."""
    path = os.path.join(OUT, name + '.png')
    if not os.path.exists(path): return dens_image(name, color)
    im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
    im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'; im.alpha_mode = 'CHANNEL_PACKED'
    return im


dens_image, den.image, kit.image = den.image, image, image
