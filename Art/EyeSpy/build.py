"""Makes Resources/EyeSpy/World.bytes: the island, all there is to find on it, and where it can be hidden.

python3 build.py          everything
python3 build.py quick    without looking for new hiding places
"""
import os, struct, sys
import numpy as np
import inks, island, models, things

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, '..', '..', 'Assets', 'Resources', 'EyeSpy', 'World.bytes')
WORK = os.path.join(HERE, 'work')


def ink():
    """The amounts of ink for all 256 slots: the models' own colours, and then the ground's."""
    table = np.zeros((256, 4)); p = models.palette()[:island.FIRST]; table[:len(p)] = inks.separate(p)
    for name, v in island.OWN.items(): table[island.SLOT[name]] = v
    return table


def thing(model, size, lean):
    """Upright, on the ground, in the middle, and about as big as all the others whatever its shape."""
    t, s = models.load(model, things.WITHOUT.get(model, ())); v = t.reshape(-1, 3).copy()
    for slot, about, k in things.BIGGER.get(model, ()): part = np.repeat(s == slot, 3); v[part] = (v[part] - about) * k + about
    if lean: a = np.radians(lean); v = v @ np.array(((1, 0, 0), (0, np.cos(a), -np.sin(a)), (0, np.sin(a), np.cos(a)))).T
    lo, hi = v.min(0), v.max(0); d = np.sort(hi - lo)[::-1]
    k = 0.60 * size / (d[0] * 0.55 + d[1] * 0.35 + d[2] * 0.10)
    mid = (lo + hi) / 2; mid[1] = lo[1]
    return ((v - mid) * k).reshape(-1, 3, 3), s


def main(quick):
    ground, props = island.build()
    meshes, index = [], {}

    def mesh(key, t, s):
        if key not in index: index[key] = len(meshes); meshes.append((key, np.asarray(t, float), np.asarray(s)))
        return index[key]
    mesh('ground', [g[0] for g in ground], [g[1] for g in ground])
    rows = [(0, 0, 0, 0, 0, 1)]
    for name, hide, x, y, z, yaw, k in props:
        if y < -0.9: continue
        t, s = models.load(name, hide); rows.append((mesh('.'.join(map(str, (name, *hide))), t, s), x, y, z, yaw, k))
    hidden = [(label, mesh('thing.' + model, *thing(model, size, lean))) for label, model, size, lean in things.THINGS]
    assert len(set(h[0] for h in hidden)) == len(hidden)

    os.makedirs(WORK, exist_ok=True)
    kept = os.path.join(WORK, 'spots.npy')
    if quick and os.path.exists(kept): spots = np.load(kept)
    else:
        import spots as finder
        spots = finder.find(meshes, rows); np.save(kept, spots)

    text = lambda s: bytes([len(s.encode())]) + s.encode()
    out = [b'SPY1', np.round(ink() * 255).astype('u1').tobytes(), struct.pack('<H', len(meshes))]
    for name, t, s in meshes:
        k = max(np.abs(t).max(), 1e-6) / 32767
        out += [struct.pack('<If', len(t), k), np.round(t / k).astype('<i2').tobytes(), s.astype('u1').tobytes()]
    out.append(struct.pack('<H', len(rows))); out += [struct.pack('<H5f', *r) for r in rows]
    out.append(struct.pack('<H', len(hidden))); out += [text(label) + struct.pack('<H', m) for label, m in hidden]
    out.append(struct.pack('<H', len(spots))); out += [struct.pack('<3fI', *r[:3], int(r[3])) for r in spots]
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, 'wb') as f: f.write(b''.join(out))
    seen = sum(len(meshes[r[0]][1]) for r in rows)
    print(f'{len(rows)} props of {seen} triangles, {len(hidden)} things of {sum(len(meshes[m][1]) for _, m in hidden)}, {len(spots)} spots, {os.path.getsize(OUT) / 1e6:.1f} MB')
    big = {}
    for r in rows: big[meshes[r[0]][0]] = big.get(meshes[r[0]][0], 0) + len(meshes[r[0]][1])
    print(sorted(big.items(), key=lambda v: -v[1])[:14])


if __name__ == '__main__': main('quick' in sys.argv)
