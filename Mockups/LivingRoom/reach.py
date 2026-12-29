"""Can everybody still get everywhere? Rasters what stands below head height, widens it by a guest's half width (Floor.Body), and walks from the front door."""
from layouts import *
from collections import deque
CELL_, BODY = 0.04, 0.20
GOALS = {'hallway': (-1.40, -2.62), 'nook': (0.67, -2.35), 'kitchen': (-3.17, 0.99), 'arcade': (1.86, -2.02), 'bar': (-2.11, -1.25), 'TV': None}
for name in ALL:
    kit.clear(); p = build(name); nx, nz = int(6.6 / CELL_), int(5.4 / CELL_); full = np.zeros((nx, nz), bool)
    for (part, mat), b in p.m.bins.items():
        v = np.array(b['v'])
        for f in b['f']:
            q = v[list(f)]
            if q[:, 2].max() < 0.10 or q[:, 2].min() > 1.5: continue
            x0, x1, z0, z1 = -q[:, 0].max(), -q[:, 0].min(), -q[:, 1].max(), -q[:, 1].min(); full[max(0, int((x0 + 3.3) / CELL_)):max(0, int((x1 + 3.3) / CELL_) + 1), max(0, int((z0 + 2.7) / CELL_)):max(0, int((z1 + 2.7) / CELL_) + 1)] = True
    xs, zs = np.arange(nx) * CELL_ - 3.3, np.arange(nz) * CELL_ - 2.7; X, Z = np.meshgrid(xs, zs, indexing='ij')
    full |= (X < -3.1) & ~((Z > 0.56) & (Z < 1.42)) | (X > 3.1) | (Z > 2.5) | (Z < -2.5) & ~((X > -1.9) & (X < -0.9) | (X > -0.5) & (X < 1.84)); full |= (X < -2.8) & (Z > -2.1) & (Z < 0.32)
    k = int(BODY / CELL_); wide = full.copy()
    for i in range(-k, k + 1):
        for j in range(-k, k + 1):
            if i * i + j * j <= k * k: wide |= np.roll(np.roll(full, i, 0), j, 1)
    at_ = lambda q: (int((q[0] + 3.3) / CELL_), int((q[1] + 2.7) / CELL_)); seen = np.zeros_like(wide); todo = deque([at_((-2.3, 1.38))]); seen[todo[0]] = True
    while todo:
        a, b = todo.popleft()
        for c, d in ((a + 1, b), (a - 1, b), (a, b + 1), (a, b - 1)):
            if 0 <= c < nx and 0 <= d < nz and not wide[c, d] and not seen[c, d]: seen[c, d] = True; todo.append((c, d))
    goals = dict(GOALS, TV={'hearth': (1.45, 1.0)}.get(name, (0.75, 1.0))); near = lambda q: bool(seen[max(0, at_(q)[0] - 4):at_(q)[0] + 5, max(0, at_(q)[1] - 4):at_(q)[1] + 5].any())
    print(name, {g: near(q) for g, q in goals.items()}, flush=True)
