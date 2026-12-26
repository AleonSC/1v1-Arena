"""Furniture from AleonSC/Model-Storage for this house: see ../Den/stored.py, which does the reading.

    MODEL_STORAGE=~/Model-Storage python3 things.py     reads them again -> stored.npz (which is in git)
    python3 things.py tops                              how high each of them is, seen from above
"""
from base import *
import stored as shelf

C, S, H = 'Custom Story Maker/', 'Space Game/', 'Hotel Game/'
plain_ = {'Wood': ('Wood', None), 'Bark': ('Wood', None), 'Planks': ('Wood', None), 'Metallic': ('Steel', None), 'Metal': ('Steel', None), 'Fabric': ('Cloth', None),
          'Marble': ('Gloss', None), 'Glass': ('Gloss', None), 'Glow': ('Glow', None), 'Bricks': ('Cloth', None), '': ('Plastic', None)}
brass_ = {'Brass': ('Steel', '#b98a3c'), 'BlackMetal': ('Steel', '#26262a'), 'Bulb': ('Glow', '#ffd9a0'), 'Shade': ('Shade', None), 'Glass': ('Glow', '#ffe6bf'), 'Walnut': ('Wood', '#6b4023'),
          'Velvet': ('Cloth', None), 'Cushion': ('Cloth', None), 'Leaf': ('Plastic', None), 'Paper': ('Plastic', None), '': ('Plastic', None)}
LIST = {
    'Bed': (C + 'Bed', 0, 1.0, plain_), 'Desk': (C + 'Desk', 0, 1.0, plain_), 'Chair': (C + 'Chair', 0, 1.0, plain_), 'Drawers': (C + 'Drawers', 0, 1.0, plain_),
    'Wardrobe': (C + 'Wardrobe', 0, 1.0, plain_), 'Fridge': (C + 'Fridge', 0, 1.0, plain_), 'Stove': (C + 'Stove', 0, 1.0, plain_), 'Sink': (C + 'Kitchen sink', 0, 1.0, plain_),
    'Table': (C + 'Table', 0, 1.0, plain_), 'RoundTable': (C + 'Round table', 0, 1.0, plain_), 'Washer': (C + 'Washing machine', 0, 1.0, plain_), 'OfficeChair': (C + 'Office chair', 0, 1.0, plain_),
    'Piano': (C + 'Grand piano', 0, 1.0, {**plain_, 'Paint': ('Gloss', None)}), 'Armchair': (C + 'Armchair', 0, 1.0, plain_),
    'Fireplace': (C + 'Fireplace', 0, 1.0, plain_), 'Bookshelf': (C + 'Bookshelf', 0, 1.0, plain_), 'GlassTable': (C + 'Coffee table', 0, 1.0, plain_), 'Crate': (C + 'Crate', 0, 1.0, plain_),
    'Pan': (C + 'Frying pan', 0, 1.0, plain_),
    'Pool': (S + 'Pool table', 0, 1.0, plain_), 'Clock': (S + 'Grandfather clock', 0, 1.0, plain_), 'Dressing': (S + 'Dressing table', 0, 1.0, plain_),
    'OldTv': (S + 'Television', 0, 1.0, plain_), 'SpaceShelf': (S + 'Bookshelf', 0, 1.0, plain_),
    'Chandelier': (H + 'Chandelier', 0, 1.0, brass_), 'TealChair': (H + 'Armchair Teal', 0, 1.0, brass_), 'RedSofa': (H + 'Sofa', 0, 1.0, brass_), 'Lounge': (H + 'Coffee Table', 0, 1.0, brass_),
    'Fan': ('PixelClicker/Fan', 0, 1.0, plain_),
}
shelf.LIST, shelf.FILE = LIST, os.path.join(HERE, 'stored.npz')
kit.MATERIALS.setdefault('Cardboard', ('Smooth', 1.0, 0.12, 0.0))

read_ = shelf.unity


def unity(folder):
    """Custom Story Maker has its colours in the materials' names: 'Wood 5F4029 2'."""
    out = read_(folder)
    for name, (col, pic) in list(out.items()):
        h = re.search(r' ([0-9A-F]{6})( \d+)?$', name)
        if h: out[name] = (rgb(h.group(1)), None)
    return out


shelf.unity = unity


def everything():
    """Both rooms' shelves in one: names here win."""
    class Both(dict): files = property(lambda s: list(s))
    both = Both()
    for path in (os.path.join(DEN, 'stored.npz'), os.path.join(HERE, 'stored.npz')):
        d = np.load(path)
        ours = {k.split('/')[0] for k in d.files}
        for k in [k for k in both if k.split('/')[0] in ours]: del both[k]
        both.update({k: d[k] for k in d.files})
    return both


def stored(name, **k):
    if shelf.kept is None: shelf.kept = everything()
    return shelf.stored(name, **k)


def tops(name, step=0.1):
    """Heights seen from above, front row (-y) last."""
    from mathutils.bvhtree import BVHTree
    if shelf.kept is None: shelf.kept = everything()
    v = np.concatenate([shelf.kept[k] for k in shelf.kept.files if k.startswith(name + '/') and k.endswith('/v')])
    tree = BVHTree.FromPolygons([tuple(map(float, p)) for p in v.reshape(-1, 3)], [(i * 3, i * 3 + 1, i * 3 + 2) for i in range(len(v))])
    lo, hi = v.reshape(-1, 3).min(0), v.reshape(-1, 3).max(0)
    print(name, 'size', np.round(hi - lo, 2), 'triangles', len(v))
    nx, ny = max(1, round((hi[0] - lo[0]) / step)), max(1, round((hi[1] - lo[1]) / step))
    for j in range(ny):
        y = hi[1] - (j + 0.5) * (hi[1] - lo[1]) / ny
        print('  ', ' '.join('%3d' % round(100 * h[0].z) if (h := tree.ray_cast(Vector((lo[0] + (i + 0.5) * (hi[0] - lo[0]) / nx, y, hi[2] + 1)), Vector((0, 0, -1))))[0] else '  .' for i in range(nx)))


if __name__ == '__main__':
    if 'tops' in sys.argv:
        for n in sys.argv[2:] or LIST: tops(n)
    else:
        all_ = {}
        for n in LIST: all_.update(shelf.read(n))
        np.savez_compressed(shelf.FILE, **all_)
        print(os.path.getsize(shelf.FILE) >> 10, 'KB')
