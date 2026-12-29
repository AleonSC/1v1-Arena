"""What maskcheck.py and trinketcheck.py share."""
import pickle
from soft import *


def kept(name, make):
    """A model that takes a while to make: once is enough, until one of these scripts changes."""
    path = os.path.join(WORK, name + '.pickle'); made = [os.path.getmtime(os.path.join(HERE, f)) for f in sorted(os.listdir(HERE)) if f.endswith('.py') and not f.endswith(('check.py', 'checks.py'))]
    try: old, bins, stiff, calm, normals = pickle.load(open(path, 'rb'))
    except (OSError, ValueError): old = None
    if old != made: m = make(); bins, stiff, calm, normals = m.bins, m.stiff, m.calm, m.normals; tmp = f'{path}.{os.getpid()}'; pickle.dump((made, bins, stiff, calm, normals), open(tmp, 'wb')); os.replace(tmp, path)
    m = Skin(name); m.bins, m.stiff, m.calm, m.normals = bins, stiff, calm, normals; return m


WAYS = [Vector(v).normalized() for v in ((1, .1, .2), (-1, .2, -.1), (.1, 1, .1), (.2, -1, .1), (.1, .2, 1), (-.2, .1, -1), (1, 1, 1), (-1, -1, 1), (1, -1, -1), (-1, 1, -1))]
def enclosed(P, tree):
    """How deep the deepest spot is that has some of the thing on every side. Masks and such are several shapes in one another, so their normals say nothing."""
    worst = 0
    for p in P:
        d = tree.find_nearest(p)[3]
        if d > worst and all(tree.ray_cast(p, w, 0.6)[0] is not None for w in WAYS): worst = d
    return worst
