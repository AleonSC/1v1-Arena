"""A quick look at something: python look.py <what> [view x y z] [far] -> work/look.png"""
from base import *
import station
what, view = sys.argv[1], [float(a) for a in sys.argv[2:5]] or (0.7, -1, 0.45)
kit.clear()
m = eval('station.' + what)
_, made = m.objects()
print({k: sum(len(f) - 2 for f in b['f']) for k, b in m.bins.items()}, m.faces())
v = np.array([p for b in m.bins.values() for p in b['v']]); print(v.min(0).round(2), v.max(0).round(2))
kit.picture(os.path.join(WORK, 'look.png' if len(sys.argv) < 7 else sys.argv[6]), made, (900, 640), view, 16, far=float(sys.argv[5]) if len(sys.argv) > 5 and float(sys.argv[5]) else None)
