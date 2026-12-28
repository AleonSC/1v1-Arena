"""Models from AleonSC/Model-Storage, in this room's materials.

    MODEL_STORAGE=~/Model-Storage python3 stored.py     reads them again -> stored.npz (which is in git); NAME...: only those

Every triangle keeps its colour as a vertex colour, taken from its Unity material and, where that has one, from its texture.
stored(name) hands one out as a Model that stands on its foot in the middle of the floor and faces -y.
"""
from base import *

FILE = os.path.join(HERE, 'stored.npz')
# name here: (folder there, turned by, how large, {part of a material's name: (what it is here, colour or None to keep it)})
LIST = {
    'BeanBag': ('Space Game/Bean bag', 0, 1.0, {'Fabric': ('Cloth', '#3a62b4'), 'Accent': ('Cloth', '#e8792a')}),
    'Boombox': ('Space Game/Boombox', 0, 0.8, {'Glass': ('Gloss', None), 'Fabric': ('Cloth', None), '': ('Plastic', None)}),
    'LavaLamp': ('Space Game/Lava lamp', 0, 1.0, {'Lava': ('Glow', '#ff4a9a'), 'Glass': ('Glow', '#8a2be2'), '': ('Steel', None)}),
    'PizzaPie': ('Space Game/Pizza', 0, 0.86, {'': ('Plastic', None)}),
    'Popcorn': ('Space Game/Popcorn', 0, 1.0, {'': ('Plastic', None)}),  # only the soda that came with it stands in the room
    'Books': ('Space Game/Books', 0, 1.0, {'Brass': ('Steel', None), '': ('Leather', None)}),
    'RecordPlayer': ('Space Game/Record player', 0, 1.0, {'Wood': ('Wood', '#7a4a28'), 'Brass': ('Steel', None), 'Trim': ('Steel', None), 'Glow': ('Glow', None), '': ('Plastic', None)}),
    'Guitar': ('Space Game/Guitar', 0, 1.0, {'Wood': ('Wood', '#c07a35'), 'Brass': ('Steel', None), 'Trim': ('Steel', None), '': ('Gloss', None)}),
    'Telephone': ('Space Game/Telephone', 0, 0.9, {'': ('Gloss', None)}),
    'Arcade': ('Space Game/Arcade cabinet', 0, 1.0, {'Screen': ('Screen', None), 'Glow': ('Glow', None), 'Neon': ('Glow', None), 'Reactor': ('Glow', None), 'Brass': ('Steel', None), '': ('Plastic', None)}),
    'ToyRobot': ('Space Game/Toy robot', 0, 0.9, {'Glow': ('Glow', None), 'Neon': ('Glow', None), 'Brass': ('Steel', None), '': ('Gloss', None)}),
    'Teddy': ('Space Game/Teddy bear', 0, 1.0, {'': ('Cloth', None)}),
    'Sofa': ('Custom Story Maker/Sofa', 0, 1.0, {'Wood': ('Wood', '#5f4029'), '': ('Plaid', '#808080')}),
    'FloorLamp': ('Hotel Game/Floor Lamp', 0, 1.0, {'Shade': ('Shade', None), 'Bulb': ('Glow', '#ffd9a0'), '': ('Steel', '#b98a3c')}),
    'TableLamp': ('Hotel Game/Side Table', 0, 1.0, {'Shade': ('Shade', None), 'Bulb': ('Glow', '#ffd9a0'), 'Walnut': ('Wood', '#6b4023'), 'Velvet': ('Gloss', '#1f7a80'), '': ('Steel', '#b98a3c')}),
    'Plant': ('Hotel Game/Potted Plant', 0, 1.0, {'Leaf': ('Plastic', None), 'Soil': ('Cloth', None), 'Terracotta': ('Cloth', None)}),
    'Bat': ('Custom Story Maker/Baseball bat', 0, 1.0, {'Fabric': ('Rubber', None), '': ('Wood', '#c99b62')}),
    'Telescope': ('Space Game/Telescope', 0, 1.0, {'Wood': ('Wood', '#7a4a28'), 'Brass': ('Steel', None), 'Trim': ('Steel', None), 'Accent': ('Gloss', None), 'Lens': ('Gloss', None), '': ('Plastic', None)}),
    # Things to wear. They were made for a head one unit wide.
    'TopHat': ('PixelClicker/Top Hat', 0, 1.0, {'': ('Cloth', None)}),
    'ChefHat': ('PixelClicker/Chef Hat', 0, 1.0, {'': ('Cloth', None)}),
    'PartyHat': ('PixelClicker/Party Hat', 0, 1.0, {'': ('Gloss', None)}),
    'SantaHat': ('PixelClicker/Santa Hat', 0, 1.0, {'': ('Cloth', None)}),
    'PirateHat': ('PixelClicker/Pirate Hat', 0, 1.0, {'': ('Cloth', None)}),
    'Crown': ('PixelClicker/Crown', 0, 1.0, {'': ('Steel', None)}),
    'Viking': ('PixelClicker/Viking Helmet', 0, 1.0, {'': ('Plastic', None)}),
    'Halo': ('PixelClicker/Halo', 0, 1.0, {'': ('Glow', '#ffe9a0')}),
    'BunnyEars': ('PixelClicker/Bunny Ears', 0, 1.0, {'': ('Cloth', None)}),
    'CatEars': ('PixelClicker/Cat Ears', 0, 1.0, {'': ('Cloth', None)}),
    'Headphones': ('PixelClicker/Headphones', 0, 1.0, {'': ('Plastic', None)}),
    'Shades': ('PixelClicker/Sunglasses', 0, 1.0, {'': ('Gloss', None)}),
    'Wings': ('PixelClicker/Wings', 0, 1.0, {'': ('Cloth', None)}),
    'Backpack': ('PixelClicker/Backpack', 0, 1.0, {'': ('Cloth', None)}),
    'Cape': ('PixelClicker/Cape', 0, 1.0, {'': ('Cloth', None)}),
    'SpaceHelmet': ('Space Game/Space helmet', 0, 1.0, {'Glass': ('Gloss', None), 'Glow': ('Glow', None), '': ('Plastic', None)}),
    'Monocle': ('PixelClicker/Monocle', 0, 1.0, {'': ('Steel', None)}),
    'Mustache': ('PixelClicker/Mustache', 0, 1.0, {'': ('Hair', None)}),
    'BowTie': ('PixelClicker/Bow Tie', 0, 1.0, {'': ('Cloth', None)}),
}


def unity(folder):
    """{material: (colour, the picture its colour comes from or None)}, read from the Unity project's own files."""
    guids = {}
    for top in (os.path.join(folder, 'Textures'), os.path.join(os.path.dirname(folder), 'Shared Textures')):
        for d, _, files in os.walk(top):
            for f in files:
                if f.endswith('.png.meta') or f.endswith('.jpg.meta'):
                    guids[re.search(r'guid: (\w+)', open(os.path.join(d, f)).read()).group(1)] = os.path.join(d, f[:-5])
    out = {}
    where = os.path.join(folder, 'Materials')
    for f in os.listdir(where) if os.path.isdir(where) else ():
        if not f.endswith('.mat'): continue
        s = open(os.path.join(where, f)).read()
        c = re.search(r'- _BaseColor: \{r: ([\d.e-]+), g: ([\d.e-]+), b: ([\d.e-]+)', s)
        t = re.search(r'- _BaseMap:\s+m_Texture: \{fileID: \d+, guid: (\w+)', s)
        out[f[:-4]] = (tuple(float(v) for v in c.groups()) if c else (1, 1, 1), guids.get(t.group(1)) if t else None)
    return out


def read(name):
    from PIL import Image
    folder, yaw, size, table = LIST[name]
    folder = os.path.join(STORAGE, 'Assets', 'Models', folder)
    mats = unity(folder)
    kit.clear()
    bpy.ops.import_scene.fbx(filepath=os.path.join(folder, [f for f in os.listdir(folder) if f.lower().endswith('.fbx')][0]))
    bpy.context.view_layer.update()
    objs = [o for o in bpy.data.objects if o.type == 'MESH' and o.data.polygons]
    dg = bpy.context.evaluated_depsgraph_get()
    pics, got = {}, {}
    for o in objs:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
        me.transform(turn(z=yaw) @ scale(size) @ o.matrix_world)
        if o.matrix_world.determinant() < 0: me.flip_normals()
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces)
        uv = bm.loops.layers.uv.active
        for f in bm.faces:
            slot = o.material_slots[f.material_index].material.name if o.material_slots else ''
            base = re.sub(r'\.\d{3}$', '', slot)
            col, pic = mats.get(base) or next((v for k, v in mats.items() if base.startswith(k)), ((1, 1, 1), None))
            made, fixed = next(v for k, v in table.items() if k in slot)
            if fixed: col = rgb(fixed)
            elif pic and 'alette' in pic and uv:
                if pic not in pics: pics[pic] = np.asarray(Image.open(pic).convert('RGB'), np.float32) / 255
                a = pics[pic]; mid = sum((l[uv].uv for l in f.loops), Vector((0, 0))) / 3
                p = a[min(a.shape[0] - 1, int((1 - mid.y % 1) * a.shape[0])), min(a.shape[1] - 1, int(mid.x % 1 * a.shape[1]))]
                col = tuple(float(c * v) for c, v in zip(col, p))
            g = got.setdefault(made, ([], [], []))
            g[0].append([tuple(v.co) for v in f.verts]); g[1].append(col); g[2].append(f.smooth)
        bm.free()
    every = np.concatenate([np.array(g[0], np.float32).reshape(-1, 3) for g in got.values()])
    lo, hi = every.min(0), every.max(0)
    off = np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]], np.float32)
    print(f'{name:12} {sum(len(g[0]) for g in got.values()):6} triangles, {np.round(hi - lo, 2)}  ' + ' '.join(f'{k}:{len(set(g[1]))}' for k, g in got.items()), flush=True)
    return {f'{name}/{k}/{w}': a for k, g in got.items() for w, a in (('v', np.array(g[0], np.float32) - off), ('c', np.array(g[1], np.float32)), ('s', np.array(g[2])))}


kept = None


def stored(name, look=None, part=None, smooth=45, alpha=None, only=None):
    """look: {material: (material, colour)} to dress it differently. only: which triangles, by their middle."""
    global kept
    if kept is None: kept = np.load(FILE)
    m = Model(name)
    for key in [k for k in kept.files if k.startswith(name + '/') and k.endswith('/v')]:
        mat = key.split('/')[1]; v, c = kept[key], kept[key[:-1] + 'c']
        if only: some = [only(p) for p in v.mean(1)]; v, c = v[some], c[some]
        to, fixed = (look or {}).get(mat, (mat, None))
        for col in {tuple(x) for x in c.tolist()}:
            bm = bmesh.new(); at_ = {}
            for tri in v[(c == np.array(col, np.float32)).all(1)]:
                q = []
                for p in tri:
                    k = tuple(np.round(p, 5).tolist())
                    if k not in at_: at_[k] = bm.verts.new(k)
                    q.append(at_[k])
                if len(set(q)) == 3 and not bm.faces.get(q):
                    try: bm.faces.new(q)
                    except ValueError: pass
            m.add(bm, to, fixed or col, smooth=smooth, part=part, alpha=alpha)
    return m


def plant():
    """Its leaves are as thin as paper and lie either way up: this turns them all the same way, and gives them another side."""
    m = stored('Plant'); b = m.bins[('Body', 'Plastic')]; n = len(b['v'])
    bm = bmesh.new(); vs = [bm.verts.new(v) for v in b['v']]; fs = [bm.faces.new([vs[i] for i in f]) for f in b['f']]; bm.normal_update()
    was = [f.normal.copy() for f in fs]; bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.normal_update()
    i = 0
    for f, face, old in zip(b['f'], fs, was):
        k = len(f)
        if face.normal.dot(old) < 0:
            f.reverse()
            for key in ('uv', 'c'): b[key][i:i + k] = b[key][i:i + k][::-1]
        i += k
    back = [tuple(v.co - v.normal * 0.0015) for v in vs]; i = 0
    for f in b['f'][:]:
        k = len(f); b['f'].append([v + n for v in reversed(f)])
        for key in ('uv', 'c'): b[key].extend(b[key][i:i + k][::-1])
        i += k
    b['v'].extend(back); b['e'].update([(p + n, q + n) for p, q in b['e']]); b['s'].extend(b['s'][:]); bm.free()
    return m


if __name__ == '__main__':
    all_ = {k: v for k, v in np.load(FILE).items()} if sys.argv[1:] else {}  # names after it: only those
    for n in sys.argv[1:] or LIST: all_.update(read(n))
    np.savez_compressed(FILE, **all_)
    print(os.path.getsize(FILE) >> 10, 'KB')
