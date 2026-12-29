"""Taken is printed in four inks, as an old comic is: cyan, magenta and yellow in quarters (0 to 4 each), and black for the lines.

What the models are painted with (yard.py) is picked by eye, as things look by day. ink() turns that into what they're printed in: every
separate piece gets one flat colour out of INKS, whichever comes nearest for what it is made of. Its shade is the shader's (Taken.cginc)."""
import numpy as np

INKS = dict(tree='413', red='044', maroon='143', cream='001', tin='210', rust='024', wood='123', plank='113', hay='014', straw='003', dark='321', steel='210', iron='321', hull='100', hullshade='310', suit='230', hide='203', hidedark='304',
            skin='022', blush='032', denim='310', cow='000', cowdark='332', truck='301', teal='302', stone='110', gunwood='024', corn='104', eye='444', seat='240', white='000', lampred='043', green='303', blue='420', gold='013', leather='233', pink='021')

# By kind (KINDS in yard.py): what there is to choose from, and the colour each one stands for.
NEAR = {0: (('eye', '#1b1f22'), ('gunwood', '#5d442d'), ('white', '#e6e2d8'), ('skin', '#c98f6c'), ('cream', '#c9bfa6'), ('red', '#8e2f26'), ('leather', '#4a3524'), ('steel', '#8f959a'), ('truck', '#456c70'), ('green', '#3f6b45')),
        1: (('steel', '#9aa0a4'), ('iron', '#3a3e42'), ('gunwood', '#7c6a4b'), ('gold', '#b08a3a'), ('red', '#8e342b')),
        2: (('cream', '#d7d0be'), ('red', '#8e342b'), ('maroon', '#5f211c'), ('truck', '#456c70'), ('blue', '#2f5f86'), ('green', '#3f6b45'), ('gold', '#c08a2e'), ('iron', '#33373b')),
        3: (('wood', '#5c4e40'), ('plank', '#988268'), ('gunwood', '#6d4327')), 4: (('hay', '#c29f54'), ('hay', '#8a6d35'), ('stone', '#a59c8c'), ('leather', '#4a3c34')),
        5: (('denim', '#566d8b'), ('red', '#8c352c'), ('seat', '#5b2f50'), ('cream', '#cfc6b2'), ('leather', '#4a3524'), ('green', '#46604a'), ('gold', '#c4a873'), ('blue', '#34435f')),
        6: (('skin', '#c68c6a'), ('blush', '#d49a90'), ('hide', '#7f9d8c'), ('hidedark', '#56786c')), 7: (('cow', '#e5dfd1'), ('cowdark', '#4a3c34')),
        8: (('eye', '#0d0e10'), ('steel', '#2e3c42'), ('straw', '#cdcebb')), 10: (('stone', '#818281'), ('rust', '#8a5a42')), 12: (('tree', '#3a472e'), ('tree', '#505b32'), ('corn', '#8c9a45')), 13: (('rust', '#6a6359'),),
        14: (('tin', '#7a8186'), ('rust', '#6e5a4c')), 15: (('hull', '#8e9aa4'), ('hullshade', '#59636e'), ('suit', '#2a3038'))}


def paper(digits):
    """What some ink looks like on white paper, 0 to 1."""
    return tuple(1 - int(d) / 4 for d in digits)


def I(name):
    """One of INKS by its name, for painting a model with."""
    return '#' + ''.join(f'{round(255 * v):02x}' for v in paper(INKS[name]))


def hexed(h):
    return tuple(int(h.lstrip('#')[i:i + 2], 16) / 255 for i in (0, 2, 4))


def nearest(kind, colour):
    """A colour that's already in quarters was meant to be what it is."""
    q = np.asarray(colour[:3], float)
    if np.abs(q * 4 - np.round(q * 4)).max() < 0.012 and tuple(np.round((1 - q) * 4).astype(int)) in KNOWN:
        return tuple(np.round(q * 4) / 4)
    near = NEAR.get(kind)
    if not near:
        return tuple(q)
    # Shade counts for less than hue does: it's painted darker in some places than in others.
    def far(h):
        a, b = q, np.asarray(hexed(h)); la, lb = a.mean(), b.mean()
        return 0.5 * (la - lb) ** 2 * 3 + ((a - la) - (b - lb)) @ ((a - la) - (b - lb)) * 4
    return paper(INKS[min(near, key=lambda n: far(n[1]))[0]])


KNOWN = {tuple(int(d) for d in v) for v in INKS.values()}


def ink(me):
    """One of Blender's meshes, on its way out."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    n, m = len(me.vertices), len(me.loops)
    if not m:
        return me
    corner = np.empty(m, 'i4'); me.loops.foreach_get('vertex_index', corner)
    edges = np.empty(len(me.edges) * 2, 'i4'); me.edges.foreach_get('vertices', edges); edges = edges.reshape(-1, 2)
    _, island = connected_components(coo_matrix((np.ones(len(edges)), (edges[:, 0], edges[:, 1])), (n, n)), directed=False)
    col = np.empty(m * 4, 'f4'); me.color_attributes['Col'].data.foreach_get('color_srgb', col); col = col.reshape(-1, 4)
    made = np.empty(m * 2, 'f4'); me.uv_layers['Kind'].data.foreach_get('uv', made); kind = np.rint(made.reshape(-1, 2)[:, 0]).astype(int)
    piece = island[corner].astype('i8') * 64 + kind
    names, which = np.unique(piece, return_inverse=True); which = which.reshape(-1); count = np.bincount(which)
    mean = np.stack([np.bincount(which, col[:, i]) / count for i in range(3)], 1)
    for i, name in enumerate(names):
        k = int(name % 64); here = which == i if len(names) < 400 else None
        if k in (9, 11, 16, 17):
            continue
        mean[i] = nearest(k, mean[i])
    own = np.isin(kind, (9, 11, 16, 17))
    col[~own, :3] = mean[which[~own]]
    # The ground says how green it is, and the shader decides where the grass ends; cloth in a player's colour is white before it's theirs.
    earth = kind == 11
    if earth.any():
        g = np.clip((col[earth, 1] / np.maximum(col[earth, 0], 1e-3) - 0.86) * 2.2, 0, 1) if not np.allclose(col[earth, 2], 0, atol=0.004) else col[earth, 0]
        col[earth, 0] = g; col[earth, 1] = g; col[earth, 2] = 0
    col[np.isin(kind, (16, 17)), :3] = 1
    me.color_attributes['Col'].data.foreach_set('color_srgb', col.reshape(-1))
    return me
