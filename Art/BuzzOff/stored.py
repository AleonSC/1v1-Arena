"""Models from AleonSC/Model-Storage, in this house's materials and at its size.

    MODEL_STORAGE=~/Model-Storage python3 stored.py     reads them again -> stored.npz (which is in git)

Every triangle keeps its colour as a vertex colour, taken from its Unity material and, where that has one, from its texture.
stored(name) hands one out as a Model that stands on its foot in the middle of the floor and faces south (-y).
"""
import re, sys
from base import *

FILE = os.path.join(HERE, 'stored.npz')
STORAGE = os.environ.get('MODEL_STORAGE', os.path.expanduser('~/Model-Storage'))
# What a material of theirs is here, by a part of its name: (material, how shiny)
HERE_IT_IS = [('Glass', 'Glass', 0.5), ('Lens', 'Toy', CHINA), ('Glow', 'Glow', 0.0), ('Neon', 'Glow', 0.0), ('Bulb', 'Glow', 0.0), ('Headlight', 'Glow', 0.0), ('Taillight', 'Glow', 0.0), ('Unlit', 'Glow', 0.0),
    ('Brass', 'Toy', GOLD), ('Trim', 'Toy', STEEL), ('Metallic', 'Toy', STEEL), ('Metal', 'Toy', IRON), ('Steel', 'Toy', STEEL), ('Rim', 'Toy', STEEL),
    ('Wood', 'Grain', 1.0), ('Oak', 'Grain', 1.0), ('Walnut', 'Grain', 1.0), ('Fabric', 'Weave', 1.0), ('Velvet', 'Weave', 1.0), ('Ceramic', 'Toy', CHINA), ('Accent', 'Toy', PLASTIC), ('Red', 'Toy', PLASTIC),
    ('Pine', 'Toy', MATT), ('Leaf', 'Toy', SATIN), ('Soil', 'Toy', MATT), ('Tyre', 'Toy', RUBBER), ('Terracotta', 'Toy', MATT), ('Bristle', 'Toy', MATT), ('Paint', 'Toy', PLASTIC), ('', 'Toy', SATIN)]
# name here: (folder there, turned by, how much bigger than there in metres, {part of a material's name: (what it is here, how shiny, colour or None)})
LIST = {
    'SnowGlobe': ('Space Game/Snow globe', 0, 21, {}), 'Teddy': ('Space Game/Teddy bear', 0, 10.5, {'': ('Weave', 1.0, None)}), 'Robot': ('Space Game/Toy robot', 0, 11, {}),
    'Candelabra': ('Space Game/Candelabra', 0, 9.5, {'': ('Toy', GOLD, None)}), 'Books': ('Space Game/Books', 0, 12, {}), 'OpenBook': ('Space Game/Open book', 0, 9, {'': ('Paper', 1.0, None)}),
    'TeaSet': ('Space Game/Tea set', 0, 12, {}), 'FruitBowl': ('Space Game/Fruit bowl', 0, 11, {}), 'Bread': ('Space Game/Bread and cheese', 0, 10, {}), 'Coffee': ('Space Game/Coffee', 0, 11, {'': ('Toy', CHINA, None)}),
    'Doughnuts': ('Space Game/Doughnuts', 0, 9, {}), 'Telescope': ('Space Game/Telescope', 0, 11, {}), 'Orrery': ('Space Game/Orrery', 0, 8, {}), 'RockingChair': ('Space Game/Rocking chair', 0, 10, {}),
    'Chess': ('Space Game/Chess board', 0, 11, {}), 'Guitar': ('Space Game/Guitar', 0, 10.5, {}), 'Radio': ('Space Game/Radio', 0, 8, {}), 'RecordPlayer': ('Space Game/Record player', 0, 10, {}),
    'Rover': ('Space Game/Moon rover', 0, 1.4, {}), 'Rocket': ('Space Game/Model rocket', 0, 11, {}), 'Drums': ('Space Game/Drums', 0, 2.6, {}), 'Lantern': ('Space Game/Lantern', 0, 10, {}),
    'Nightstand': ('Space Game/Nightstand', 0, 10, {}), 'Telephone': ('Space Game/Telephone', 0, 10, {}), 'Wine': ('Space Game/Wine', 0, 10, {}), 'Wreath': ('Space Game/Wreath', 0, 10, {}), 'Snowman': ('Space Game/Snowman', 0, 9, {}),
    'Flowers': ('Space Game/Vase of flowers', 0, 10.5, {}), 'Cactus': ('Space Game/Cactus', 0, 11, {}), 'Bonsai': ('Space Game/Bonsai', 0, 10, {}), 'Toolbox': ('Space Game/Toolbox', 0, 5, {}), 'FirstAid': ('Space Game/First aid kit', 0, 7, {}),
    'Piano': ('Space Game/Grand piano', 0, 1.15, {}), 'Roast': ('Space Game/Roast dinner', 0, 10, {}),
    'RaceCar': ('Racing Game/Supercar (red)', 180, 0.36, {}), 'BlueCar': ('Racing Game/Supercar (blue)', 180, 0.36, {}), 'GreenCar': ('Racing Game/Supercar (green)', 180, 0.36, {}), 'YellowCar': ('Racing Game/Supercar (yellow)', 180, 0.36, {}),
    'Taxi': ('Custom Story Maker/Taxi', 0, 0.42, {}), 'Police': ('Custom Story Maker/Police car', 0, 0.42, {}), 'Saucer': ('Custom Story Maker/Flying saucer', 0, 0.36, {}), 'BigRocket': ('Custom Story Maker/Rocket', 0, 0.42, {}),
    'Fridge': ('Custom Story Maker/Fridge', 0, 11, {}), 'Armchair': ('Custom Story Maker/Armchair', 0, 10.5, {}), 'Pan': ('Custom Story Maker/Frying pan', 0, 8, {}), 'Plant': ('Hotel Game/Potted Plant', 0, 10, {}), 'Lamp': ('Hotel Game/Pendant Lamp', 0, 10, {}),
    'Broom': ('Hotel Game/Broom', 0, 10, {}), 'Bell': ('Hotel Game/Desk Bell', 0, 11, {}), 'Chair': ('Horror Game/Kitchen chair', 0, 10, {'': ('Grain', 1.0, '#7a4e2c')}), 'Tricycle': ('Horror Game/Tricycle', 0, 9, {}),
    'Battery': ('Horror Game/Battery', 0, 11, {}), 'Beetle': ('Horror Game/Beetle', 0, 5, {'': ('Toy', CHINA, '#2a1c12')}), 'OldDrone': ('Horror Game/Quadcopter drone', 0, 5, {}), 'Camera': ('Horror Game/Film camera', 0, 9, {}), 'SantaHat': ('PixelClicker/Santa Hat', 0, 1, {'': ('Weave', 1.0, None)}),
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
        me.transform(turn(z=yaw) @ kit.scale(size) @ o.matrix_world)
        if o.matrix_world.determinant() < 0: me.flip_normals()
        bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.triangulate(bm, faces=bm.faces)
        uv = bm.loops.layers.uv.active
        for f in bm.faces:
            slot = o.material_slots[f.material_index].material.name if o.material_slots else ''
            base = re.sub(r'\.\d{3}$', '', slot)
            col, pic = mats.get(base) or next((v for k, v in mats.items() if base.startswith(k)), ((1, 1, 1), None))
            made, shine, fixed = next((v for k, v in table.items() if k in slot), None) or next((m, s, None) for k, m, s in HERE_IT_IS if k in slot)
            if fixed: col = rgb(fixed)
            elif pic and uv:
                if pic not in pics:
                    a = np.asarray(Image.open(pic).convert('RGB'), np.float32) / 255
                    pics[pic] = (a, 'alette' in pic, a.mean((0, 1)))
                a, exact, mean = pics[pic]; mid = sum((l[uv].uv for l in f.loops), Vector((0, 0))) / 3
                p = a[min(a.shape[0] - 1, int((1 - mid.y % 1) * a.shape[0])), min(a.shape[1] - 1, int(mid.x % 1 * a.shape[1]))] if exact else mean
                col = tuple(float(c * v) for c, v in zip(col, p))
            # Theirs are a storybook's colours; this house is lived in.
            grey = 0.3 * col[0] + 0.55 * col[1] + 0.15 * col[2]
            if made != 'Glow': col = tuple(round(min(0.93, max(0.03, grey + (c - grey) * 0.9)), 3) for c in col)
            g = got.setdefault((made, round(shine, 3)), ([], [], []))
            g[0].append([tuple(v.co) for v in f.verts]); g[1].append(col); g[2].append(f.smooth)
        bm.free()
    every = np.concatenate([np.array(g[0], np.float32).reshape(-1, 3) for g in got.values()])
    lo, hi = every.min(0), every.max(0)
    off = np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]], np.float32)
    print(f'{name:12} {sum(len(g[0]) for g in got.values()):6} triangles, {np.round(hi - lo, 2)}  ' + ' '.join(f'{k[0]}:{len(set(g[1]))}' for k, g in got.items()), flush=True)
    return {f'{name}/{k[0]}/{k[1]}/{w}': a for k, g in got.items() for w, a in (('v', np.array(g[0], np.float32) - off), ('c', np.array(g[1], np.float32)))}


kept, ready = None, {}


def stored(name, look=None, smooth=45, tint=None):
    """look: {material: (material, colour or None)} to dress it differently."""
    global kept
    key_ = (name, str(look), smooth)
    if key_ in ready: return ready[key_]
    if kept is None: kept = np.load(FILE); kept = {k: kept[k] for k in kept.files}
    m = Model(name, house=False)
    for key in [k for k in kept if k.startswith(name + '/') and k.endswith('/v')]:
        _, mat, shine, _ = key.split('/'); v, c = kept[key], kept[key[:-1] + 'c']
        to, fixed = (look or {}).get(mat, (mat, None))
        for col in {tuple(x) for x in c.tolist()}:
            bm = bmesh.new(); at_ = {}
            for tri in v[(c == np.array(col, np.float32)).all(1)]:
                q = []
                for p in tri:
                    k = tuple(np.round(p, 4).tolist())
                    if k not in at_: at_[k] = bm.verts.new(k)
                    q.append(at_[k])
                if len(set(q)) == 3 and not bm.faces.get(q):
                    try: bm.faces.new(q)
                    except ValueError: pass
            m.add(bm, to, fixed or col, smooth=smooth, alpha=float(shine))
    ready[key_] = m
    return m


if __name__ == '__main__':
    k, n = (int(a) for a in sys.argv[1:3]) if len(sys.argv) > 2 else (0, 1)
    all_ = {}
    for name in list(LIST)[k::n]: all_.update(read(name))
    np.savez_compressed(FILE if n == 1 else os.path.join(WORK, f'stored{k}.npz'), **all_)
