"""Finds the arms that hang down, so that they can swing: whatever is part of one gets 8 added to its kind in World.bytes. build.py does this
at the end; by itself, python3 arms.py does it to the file as it is.
"""
import gzip, os, struct
import numpy as np

FILE = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/Resources/SayCheese/World.bytes')
ARM = 8


def pieces(f, keep):
    """A number for every corner: the same for those that hang together by triangles with nothing but corners to keep."""
    of = np.arange(len(keep)); e = f[keep[f].all(1)]; e = np.concatenate([e[:, :2], e[:, 1:]])
    while len(e):
        low = np.minimum(of[e[:, 0]], of[e[:, 1]]); new = of.copy(); np.minimum.at(new, e[:, 0], low); np.minimum.at(new, e[:, 1], low); new = new[new]
        if (new == of).all(): break
        of = new
    return of


def hanging(v, f):
    """Which corners of somebody are part of an arm that hangs down, or of what's in its hand. Hands, sleeves and coats are shapes of their own."""
    _, first, same = np.unique(np.round(v * 500).astype(int), axis=0, return_index=True, return_inverse=True); same = same.ravel(); p = v[first]; g = same[f]; out = np.zeros(len(p), bool)
    for side in (-1, 1):
        x = p[:, 0] * side; y = p[:, 1]; keep = (x > .1) & (y < 1.2) & (y > .55) | (x > .165) & (y >= 1.2) & (y < 1.36); of = pieces(g, keep); all = [keep & (of == k) for k in np.unique(of[keep])]
        near = lambda a, b: np.linalg.norm(p[a][:, None] - p[b][None], axis=-1).min()
        low = lambda m: m & (y < y[m].min() + .06)
        sleeves = [m for m in all if m.sum() > 5 and y[m].min() < 1.02 and y[m].max() > 1.14 and x[m].max() > .19 and x[low(m)].min() > .13]
        for m in all:
            if m.sum() < 5 or y[m].max() > 1.04 or not .6 < y[m].min() < .87 or x[m].min() < .15 or not .18 < x[m].mean() < .29 or abs(p[m, 2].mean()) > .33: continue  # no hand, or it holds something up
            for s in sleeves:
                if near(low(s), m) < .07: out |= m | s
        for m in all:  # a bag
            if (out & (x > 0)).any() and not out[m].any() and x[m].min() > .165 and y[m].max() < 1.2 and near(m, out & (x > 0) & (y < 1.0)) < .05: out |= m
    return out[same]


def mark(file=FILE):
    d = bytearray(gzip.decompress(open(file, 'rb').read())); o = 4 + 768; count = []
    def person():
        nonlocal o; got = []
        for _ in range(4):
            n, c, k = struct.unpack_from('<iif', d, o); o += 12; v = np.frombuffer(d, '<i2', n * 3, o).reshape(-1, 3) * k; o += n * 9; kind = np.frombuffer(d, 'u1', n, o + n) & (ARM - 1); w = 2 if n < 65536 else 4
            a = hanging(v, np.frombuffer(d, '<u2' if w == 2 else '<i4', c, o + n * 3).reshape(-1, 3).astype(int)); d[o + n:o + 2 * n] = (kind + a * ARM).astype('u1').tobytes(); o += n * 3 + c * w; got.append((bool((a & (v[:, 0] < 0)).any()), bool((a & (v[:, 0] > 0)).any())))
        count.append(got)
    def skip():
        nonlocal o; o += 1 + d[o]
    n = d[o]; o += 1
    for _ in range(n):  # heads have none
        skip(); o += 1
        for _ in range(4): a, c, _ = struct.unpack_from('<iif', d, o); o += 12 + a * 12 + c * (2 if a < 65536 else 4)
    n = d[o]; o += 1
    for _ in range(n): skip(); person(); o += 48
    n = struct.unpack_from('<H', d, o)[0]; o += 2
    for _ in range(n): person()
    open(file, 'wb').write(gzip.compress(bytes(d), 9, mtime=0)); print('arms that hang down, at each distance', [sum(sum(g[l]) for g in count) for l in range(4)], 'of', 2 * len(count)); return count


if __name__ == '__main__': mark()
