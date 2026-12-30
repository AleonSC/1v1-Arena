"""The living room's workbench: Heist's (../Heist/kit.py) with the room's own materials, folder and floor plan.

Same axes: z is up, a model's front looks along -y. A spot (x, z) on the floor plan is at (-x, -z) here: see spot().
"""
import json, os, re, sys
HERE = os.path.dirname(os.path.abspath(__file__))
WORK = os.environ.get('DEN_WORK', os.path.join(HERE, 'work'))
os.environ['HEIST_WORK'] = WORK
sys.path.append(os.path.join(HERE, '..', 'Heist'))  # its kit; anything else here goes first
import kit
from kit import bpy, bmesh, math, np, Matrix, Vector, Model, at, turn, move, scale, rgb, shade

HEIST = kit.OUT
kit.OUT = OUT = os.path.join(os.path.dirname(HEIST), 'Den')
os.makedirs(OUT, exist_ok=True)

# A checkout of AleonSC/Model-Storage. Only needed to bring its models in again: stored.py keeps what it read in stored.npz.
STORAGE = os.environ.get('MODEL_STORAGE', os.path.expanduser('~/Model-Storage'))

PLAN = json.load(open(os.path.join(HERE, 'layout.json')))
WIDE, RIGHT, DEEP, TALL = PLAN['wide'], PLAN['right'], PLAN['deep'], PLAN['tall']  # how far to the left and to the right, half, full

# DenLook.cs has the same table: (texture, metres per tile, smoothness, metalness).
kit.MATERIALS.update({
    'Carpet': ('Carpet', 1.2, 0.04, 0.0), 'Wallpaper': ('Wallpaper', 1.0, 0.16, 0.0), 'Rug': ('Rug', 0.0, 0.05, 0.0), 'Plaid': ('Plaid', 0.55, 0.06, 0.0),
    'Quilt': ('Quilt', 0.0, 0.06, 0.0), 'Decal': ('Decals', 0.0, 0.45, 0.0), 'Paper': ('Posters', 0.0, 0.3, 0.0), 'Film': ('Films', 0.0, 0.3, 0.0), 'Print': ('Prints', 0.0, 0.1, 0.0), 'Card': ('Cards', 0.0, 0.35, 0.0),
    'Page': ('Shop', 0.0, 0.5, 0.0), 'Stock': ('Furniture', 0.0, 0.35, 0.0), 'Ad': ('ArcadeAd', 0.0, 0.35, 0.0), 'Ware': ('Ware', 0.0, 0.5, 0.0), 'Panel': ('Wood', 0.9, 0.42, 0.0), 'Steel': ('Metal', 0.8, 0.6, 0.85), 'Plastic': ('Smooth', 1.0, 0.55, 0.0), 'Gloss': ('Smooth', 1.0, 0.9, 0.0),
    'Rubber': ('Smooth', 1.0, 0.3, 0.0), 'Cloth': ('Fabric', 0.16, 0.06, 0.0), 'Denim': ('Fabric', 0.1, 0.08, 0.0), 'Hair': ('Hair', 0.25, 0.42, 0.0),
    'Floor': ('Concrete', 3.0, 0.42, 0.0), 'Felt': ('Fabric', 0.055, 0.04, 0.0), 'Screen': ('Smooth', 1.0, 0.9, 0.0), 'Pane': ('Outside', 0.0, 0.9, 0.0), 'Glass': ('Smooth', 1.0, 1.0, 0.0), 'Stone': ('Stone', 1.6, 0.12, 0.0), 'Mirror': ('Smooth', 1.0, 1.0, 1.0), 'Shade': ('Fabric', 0.2, 0.05, 0.0), 'Masks': ('Masks', 0.0, 1.0, 0.0),
})
PICTURES = ('Stock', 'Ad', 'Page', 'Ware', 'Decal', 'Paper', 'Film', 'Print', 'Card', 'Rug', 'Quilt', 'Masks')

NEUTRAL = '#808080'  # what the pictures that repeat are painted for
BLACK, INK, GREY, PUTTY, CREAM, WHITE = '#1b1b1e', '#0e0e10', '#6d6e73', '#b9b1a0', '#e8dfc8', '#f2eee4'
OAK, WALNUT, PINE, BRASS, STEEL = '#8a5a34', '#4e2f1d', '#b98650', '#b98a3c', '#a9adb1'
TIMBER = '#5a371f'  # the house's trim: door and window frames, skirting, mouldings, and the nook's posts and beams. Shell.cs has it too, and Dyed in Den.cginc goes by it
RED, TEAL, PURPLE, YELLOW, PINK = '#c0392f', '#1f8a86', '#6a3fa0', '#f0b429', '#e4528f'

# Where things are on the picture sheets, from the top left, in pixels of a 2048 sheet. textures.py paints them there.
SHEET = 2048
CELL = {}


def cells(kind, names, x, y, w, h, columns):
    for i, n in enumerate(names):
        assert n not in CELL, 'two pictures are called ' + n
        CELL[n] = (kind, x + i % columns * w, y + i // columns * h, w, h)


GAMES = 'Zombies Crown Sumo Chess Checkers Snipers Spray Archery Apex Square Sunrise Heist Aces Broadside DeadAir Dump Masquerade Rainbow Skate Tightrope'.split()
POSTERS = 'DeadAir Broadside Sunrise Aces Apex Zombies Tightrope Masquerade'.split()
cells('Paper', ['Poster' + p for p in POSTERS], 0, 0, 512, 768, 4)
FILMS = 'Taken Train Hang Dress Fair Posts Monologue Shoulder'.split()  # the newer games' posters: another sheet, Films.png
cells('Film', ['Poster' + p for p in FILMS], 0, 0, 512, 768, 4)
cells('Paper', ['Mag0', 'Mag1', 'Mag2', 'Mag3'], 0, 1536, 384, 512, 4)
cells('Paper', ['Calendar'], 1536, 1536, 384, 512, 1)
cells('Decal', ['Spine%d' % i for i in range(40)], 0, 0, 512, 64, 4)       # tapes, as they stand on the shelf
cells('Decal', ['Box%d' % i for i in range(8)], 0, 640, 256, 384, 8)       # game boxes and tape covers
cells('Decal', ['Pizza'], 0, 1024, 512, 512, 1)
cells('Decal', ['Chips0', 'Chips1'], 512, 1024, 384, 512, 2)
cells('Decal', ['Cola', 'Lime'], 1280, 1024, 512, 256, 1)
cells('Decal', ['Cart', 'Label', 'Buttons', 'Dial'], 1792, 1024, 256, 128, 1)
cells('Decal', ['Mat'], 0, 1536, 768, 384, 1)
cells('Decal', ['Popcorn'], 0, 1920, 256, 128, 1)
cells('Decal', ['Marquee'], 768, 1536, 768, 192, 1)
cells('Decal', ['Arcade'], 768, 1728, 384, 320, 1)
cells('Decal', ['Clock'], 1536, 1536, 192, 192, 1)
cells('Decal', ['Switch'], 1728, 1536, 96, 192, 1)
cells('Decal', ['Tag'], 1824, 1536, 224, 192, 1)
cells('Card', ['Card%d' % i for i in range(52)] + ['CardBack'], 0, 0, 227, 317, 9)  # rank * 4 + suit, the odd ones black, as in Cards.cs


# Ware.png: what's printed on things for the bedroom. Painted by wares.py, at half this size.
cells('Ware', ['Hamster'], 0, 0, 968, 1374, 1)
cells('Ware', ['Start'], 968, 0, 1080, 216, 1)
cells('Ware', ['Check', 'Grid'], 968, 216, 256, 256, 2)
cells('Ware', ['Board0', 'Board1', 'Board2'], 1480, 216, 189, 256, 3)
cells('Ware', ['CarA', 'CarB'], 968, 472, 540, 902, 2)
cells('Ware', ['PetA', 'PetB'], 0, 1374, 512, 674, 2)

# Shop.png, which DenShop.cs and GameManager.DenShop.cs know by heart: a photo of everything in the catalogue, in its order, then the money and the paper.
cells('Page', ['Photo%d' % i for i in range(24)], 0, 0, 340, 340, 6)
cells('Page', ['Bill20', 'Bill10', 'Bill5', 'Bill1'], 0, 1360, 512, 218, 4)
cells('Page', ['Coin25', 'Coin10', 'Coin5', 'Coin1'], 0, 1578, 128, 128, 4)
cells('Page', ['Spread'], 512, 1578, 640, 440, 1)
cells('Page', ['Savings'], 1152, 1578, 512, 192, 1)
cells('Page', ['Address'], 1664, 1578, 384, 240, 1)
cells('Page', ['Envelope'], 1152, 1770, 448, 256, 1)
cells('Page', ['Cover'], 0, 1706, 250, 340, 1)
cells('Page', ['Stamp'], 250, 1706, 256, 256, 1)
cells('Page', ['Mark'], 1664, 1818, 384, 230, 1)


def cell(name, inset=2, flip=False):
    """The (u0, v0, u1, v1) of a picture on its sheet."""
    _, x, y, w, h = CELL[name]
    u0, v0, u1, v1 = (x + inset) / SHEET, 1 - (y + h - inset) / SHEET, (x + w - inset) / SHEET, 1 - (y + inset) / SHEET
    return (u1, v0, u0, v1) if flip else (u0, v0, u1, v1)


def spot(x, z, y=0.0):
    return Vector((-x, -z, y))


def standing(x, z, y=0.0, facing=0.0):
    """Where a model goes that stands at (x, z) and faces that many degrees clockwise from the far wall (+z)."""
    return Matrix.Translation(spot(x, z, y)) @ turn(z=-facing)


def ground(x, z):
    """How high the floor is there: Floor.Ground in Floor.cs."""
    (X, Z, _), (top, wide, deep) = PLAN['things']['Rug'], PLAN['rug']
    return top if ((x - X) / wide) ** 2 + ((z - Z) / deep) ** 2 < 1 else 0.0


def image(name, color=True):
    for folder in (OUT, HEIST, WORK):
        path = os.path.join(folder, name + '.png')
        if os.path.exists(path):
            im = bpy.data.images.get(name + '.png') or bpy.data.images.load(path)
            im.colorspace_settings.name = 'sRGB' if color else 'Non-Color'
            im.alpha_mode = 'CHANNEL_PACKED'  # it holds the smoothness
            return im


plain = kit.material
GLOWS = 5.0


STREET = (-180.0, 180.0), (-10.0, 62.0)  # what Outside.png covers: degrees clockwise from z, and up. Street.cginc has the same


def pane():
    """What's outside, to whoever is at 'Eye' (look.py sets that): only the picture behind the street. What stands in the street itself is in ingame.py's pictures."""
    m = bpy.data.materials.new('Pane'); (A0, A1), (E0, E1) = STREET; m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    def node(kind, *inputs, **k):
        x = nt.nodes.new('ShaderNode' + kind)
        for a, v in k.items(): setattr(x, a, v)
        for i, v in enumerate(inputs):
            if isinstance(v, bpy.types.NodeSocket): nt.links.new(v, x.inputs[i])
            else: x.inputs[i].default_value = v
        return x
    def op(kind, a, b=0.0, c=0.0): return node('Math', a, b, c, operation=kind).outputs[0]
    eye = node('CombineXYZ', 0.0, 0.0, 0.0); eye.name = 'Eye'; e = node('SeparateXYZ', eye.outputs[0]); q = node('SeparateXYZ', node('NewGeometry').outputs['Position'])
    p, e = [op('MULTIPLY', q.outputs[0], -1.0), q.outputs[2], op('MULTIPLY', q.outputs[1], -1.0)], [e.outputs[i] for i in range(3)]
    gap = (-2.3, 1.15, 2.5); t = op('DIVIDE', op('SUBTRACT', gap[2], e[2]), op('MAXIMUM', op('SUBTRACT', p[2], e[2]), 1e-3))
    way = [op('SUBTRACT', op('MULTIPLY_ADD', op('SUBTRACT', p[i], e[i]), t, e[i]), op('MULTIPLY', op('ADD', gap[i], e[i]), 0.5) if i != 1 else op('MULTIPLY_ADD', op('SUBTRACT', e[1], 2.05), 0.3, gap[1])) for i in range(3)]
    flat = op('SQRT', op('ADD', op('MULTIPLY', way[0], way[0]), op('MULTIPLY', way[2], way[2]))); deg = 180 / math.pi
    u = op('DIVIDE', op('ADD', op('MULTIPLY', op('ARCTAN2', way[0], way[2]), deg), -A0), A1 - A0); v = op('DIVIDE', op('ADD', op('MULTIPLY', op('ARCTAN2', way[1], flat), deg), -E0), E1 - E0)
    tex = node('TexImage', node('CombineXYZ', u, v, 0.0).outputs[0], extension='EXTEND'); tex.image = image('Outside')
    nt.links.new(node('Emission', tex.outputs[0], 0.6).outputs[0], node('OutputMaterial').inputs[0]); return m


def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    if name == 'Pane': return pane()
    if name in PICTURES:
        m = bpy.data.materials.new(name); m.use_nodes = True
        n, l = m.node_tree.nodes, m.node_tree.links
        b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
        b.inputs['Roughness'].default_value = 1 - kit.MATERIALS[name][2]
        im = image(kit.MATERIALS[name][0])
        if im:
            t = n.new('ShaderNodeTexImage'); t.image = im; l.new(t.outputs['Color'], b.inputs['Base Color'])
        if name == 'Masks' and im:  # this one says how smooth it is, and has its own bumps
            flat = n.new('ShaderNodeMath'); flat.operation, flat.inputs[0].default_value = 'SUBTRACT', 1.0; l.new(t.outputs['Alpha'], flat.inputs[1]); l.new(flat.outputs[0], b.inputs['Roughness'])
            u, k = n.new('ShaderNodeTexImage'), n.new('ShaderNodeNormalMap'); u.image = image('MasksBumps'); u.image.colorspace_settings.name = 'Non-Color'; l.new(u.outputs['Color'], k.inputs['Color']); l.new(k.outputs[0], b.inputs['Normal'])
        return m
    m = plain(name)
    n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]
    if name == 'Glow': b.inputs['Emission Strength'].default_value = GLOWS
    if name == 'Shade':  # light comes through it
        s = n.new('ShaderNodeBsdfTranslucent'); mix = n.new('ShaderNodeMixShader'); mix.inputs[0].default_value = 0.65
        out = [x for x in n if x.type == 'OUTPUT_MATERIAL'][0]
        for a in b.inputs['Base Color'].links: l.new(a.from_socket, s.inputs['Color'])
        l.new(b.outputs[0], mix.inputs[1]); l.new(s.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], out.inputs[0])
    if name == 'Screen':
        for k in list(b.inputs['Base Color'].links): l.remove(k)
        b.inputs['Base Color'].default_value = (0.01, 0.012, 0.012, 1); b.inputs['Roughness'].default_value = 0.1
    return m


kit.image, kit.material = image, material


# ---------------------------------------------------------------- things nearly every model has

def picture(m, name, c, w, h, rot=(0, 0, 0), flip=False, uv=None, **k):
    """A flat picture, w by h, facing -y before it's turned."""
    x, y = w / 2, h / 2
    t = at(c, rot)
    q = [t @ Vector(p) for p in ((-x, 0, -y), (x, 0, -y), (x, 0, y), (-x, 0, y))]
    m.quad([tuple(p) for p in q], CELL[name][0], (1, 1, 1), uv=uv or cell(name, flip=flip), **k)


def wrap(m, name, c, r, h, seg=20, turns=1.0, rot=(0, 0, 0), **k):
    """A picture all round a can."""
    bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv')
    u0, v0, u1, v1 = cell(name)
    ring = [[bm.verts.new((math.cos(a) * r, math.sin(a) * r, z)) for a in (i * 2 * math.pi / seg for i in range(seg))] for z in (-h / 2, h / 2)]
    for i in range(seg):
        j = (i + 1) % seg
        f = bm.faces.new((ring[0][i], ring[0][j], ring[1][j], ring[1][i]))
        a, b = u0 + (u1 - u0) * i / seg * turns, u0 + (u1 - u0) * (i + 1) / seg * turns
        for l, q in zip(f.loops, ((a, v0), (b, v0), (b, v1), (a, v1))): l[lay].uv = q
    m.add(bm, CELL[name][0], (1, 1, 1), at(c, rot), smooth=60, uv='own', **k)


def cable(m, pts, r=0.004, col=INK, fine=5, seg=6, **k):
    m.tube(pts, r, 'Plastic', col, seg=seg, smooth_path=fine, **k)
