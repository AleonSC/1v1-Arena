"""The whole house, or another map (BUZZ_MAP), put together. python3 house.py: builds every part, four at a time, and keeps them in work/ for the other scripts.

Whatever hasn't changed since is taken from there. LAMPS, BULBS and FLAMES (in base.py) come along with it.
"""
import pickle, subprocess, sys, time
from base import *
import base

WHERE_FROM = {'Room': 'living', 'Presents': 'living', 'Tunnel': 'living', 'Rug': 'living', 'Couch': 'living', 'Clock': 'clock', 'Mantel': 'mantel', 'Dollhouse': 'dollhouse',
              'Wall': 'wall', 'Cupboard': 'kitchen', 'Kitchen': 'kitchen', 'Ginger': 'kitchen', 'Duct': 'duct', 'Tree': 'tree'}
HEAVY = ['Kitchen', 'Tree', 'Room', 'Presents', 'Couch', 'Rug', 'Mantel', 'Wall', 'Ginger', 'Clock', 'Duct', 'Tunnel', 'Dollhouse', 'Cupboard']  # takes the longest first
FILES = {'base', 'living', 'clock', 'mantel', 'dollhouse', 'wall', 'kitchen', 'duct', 'tree', 'textures', 'stored'}
if MAP:  # each of the others is one file, with a list of its PARTS
    WHERE_FROM = {n: MAP.lower() for n in importlib.import_module(MAP.lower()).PARTS}; HEAVY = list(WHERE_FROM); FILES = {'base', 'textures', 'stored', 'packs', 'outside', MAP.lower()}


def _file(n): return os.path.join(WORK, 'part_' + n + '.pkl')


def _age():
    f = [os.path.join(HERE, n) for n in os.listdir(HERE) if n.endswith('.py') and n[:-3] in FILES]
    return max(os.path.getmtime(p) for p in f + [COURSE] + [os.path.join(SIM, 'Things.cs')] * (not MAP))


def make(n):
    base.LAMPS.clear(); base.BULBS.clear(); base.FLAMES.clear(); mod = importlib.import_module(WHERE_FROM[n])
    m = Model('House'); getattr(mod, n)(m)
    with open(_file(n), 'wb') as f: pickle.dump((m.bins, list(base.LAMPS), list(base.BULBS), list(base.FLAMES)), f, 4)
    return m


def ready(names):
    old = [n for n in names if not os.path.exists(_file(n)) or os.path.getmtime(_file(n)) < _age()]
    if not old: return
    old.sort(key=HEAVY.index)
    heaps = [old[i::4] for i in range(4)]
    runs = [subprocess.Popen([sys.executable, os.path.join(HERE, 'house.py'), '-only', *h], cwd=HERE) for h in heaps if h]
    for p in runs:
        if p.wait(): sys.exit('a part of the house went wrong')


def build(names=None, part=None):
    """All of it, or some of its parts, as one Model."""
    names = list(names or WHERE_FROM); ready(names); m = Model('House'); base.LAMPS.clear(); base.BULBS.clear(); base.FLAMES.clear()
    for n in names:
        with open(_file(n), 'rb') as f: bins, lamps, bulbs, flames = pickle.load(f)
        base.LAMPS.extend(lamps); base.BULBS.extend(bulbs); base.FLAMES.extend(flames)
        for k, src in bins.items():
            out = m.bins.setdefault(k, dict(v=[], f=[], uv=[], c=[], s=[], e=set(), g=[])); at_ = len(out['v'])
            out['v'].extend(src['v']); out['f'].extend([[i + at_ for i in f] for f in src['f']] if at_ else src['f']); out['uv'].extend(src['uv']); out['c'].extend(src['c']); out['s'].extend(src['s']); out['e'].update((a + at_, b + at_) for a, b in src['e'])
    return m


if __name__ == '__main__':
    if sys.argv[1:2] == ['-only']:
        for n in sys.argv[2:]: make(n)
    else:
        t = time.time(); m = build(sys.argv[1:]); print(m.faces(), 'triangles', f'{time.time() - t:.0f}s')
        for n in WHERE_FROM: print(f'{n:10}', sum(sum(len(f) - 2 for f in b['f']) for b in pickle.load(open(_file(n), 'rb'))[0].values()) if os.path.exists(_file(n)) else '-')
