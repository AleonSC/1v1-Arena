"""Pictures of the guests in the poses that Stance.cs gives, into work/: python3 people.py line|hats|tops|hair|poses|eating. Tools/KidPoses writes the poses."""
from soft import *
import kid, wear, look, kitchen
from hats import PERCHED, TALL
from props import Console

POSES = json.load(open(os.path.join(WORK, 'poses.json')))
ITEMS = json.load(open(os.path.join(WORK, 'items.json'))); MASKS = json.load(open(os.path.join(WORK, 'masks.json')))  # the poses that a mask changes
SLOTS = 'Hat Face Hair Dye Top Legs Shoes Back Pad Skin Neck Wrist'.split()
BOTH = ('Sweatband',)  # on both wrists
COVER = ('Cap', 'Beanie', 'Bucket', 'Propeller', 'ChefHat', 'SpaceHelmet', 'PirateHat', 'WizardHat', 'Viking', 'TopHat', 'Fedora', 'Cowboy')
UNDER = {'Curtains': 'Bowl', 'Spikes': 'Buzz', 'Afro': 'Buzz', 'HiTop': 'Buzz', 'Buns': 'Long', 'Ponytail': 'Long', 'Balding': 'Buzz', 'Mullet': 'Long', 'Curls': 'Buzz', 'Updo': 'Long', 'Knots': 'Long', 'Clips': 'Long', 'Swoop': 'Bowl', 'Gelled': 'Buzz'}
STRAPS = ('Backpack', 'Board', 'Axe', 'Briefcase', 'Cub', 'Cape', 'Rocket')  # these have a part more, which bends


def parts(o):
    """{part: (limb, main colour, second colour)}; DenKid.cs has the same rules."""
    it = {s: ITEMS[s][o.get(s, 0)] for s in SLOTS}; out = {}
    skin_, tips = it['Skin']['paint'], it['Dye']['paint']; hair = tips if it['Dye']['trim'] == 'FFFFFF' else it['Dye']['trim']; flush = tuple(a * b for a, b in zip(rgb(skin_), (1.0, 0.80, 0.76)))
    for p in ('Head', 'Eyes', 'Brows'): out[p] = ('Head', skin_ if p == 'Head' else hair, flush)
    style, hat = it['Hair']['model'], it['Hat']['model']
    if hat in COVER: style = 'Buzz' if hat == 'SpaceHelmet' else UNDER.get(style, style)
    out['Hair' + style] = ('Head', tips, hair)
    for s in ('Hat', 'Face'):
        if it[s]['model']: out[it[s]['model'] + (style if it[s]['model'] in PERCHED and style in TALL else '')] = ('Head', hair if it[s]['model'] == 'Mustache' else it[s]['paint'], it[s]['trim'])
    if hat == 'Propeller': out['Blades'] = ('Head', 'ffffff', 'ffffff')
    if (hat or '').startswith('Mask'): out = {hat + p: ('Head', skin_, skin_) for p in ('', 'Bits')}  # a head of its own, instead of all that
    back = it['Back']['model']
    if back: out[back] = ('Chest', it['Back']['paint'], it['Back']['trim'])
    if back in STRAPS: out[back + 'Strap'] = out[back]
    top, legs = it['Top'], it['Legs']; long = legs['model'] != 'Short'; out['Chest' + top['model']] = ('Chest', top['paint'], top['trim']); out['Legs' + legs['model']] = ('Hips', legs['paint'], legs['trim'])
    if top['print']: out['Print' + top['model']] = ('Chest', 'ffffff', 'ffffff')
    if it['Neck']['model']: out['Neck' + it['Neck']['model'] + top['model']] = ('Chest', it['Neck']['paint'], it['Neck']['trim'])
    if it['Wrist']['model'] and not o.get('Loose'):
        for side in 'LR' if it['Wrist']['model'] in BOTH else 'L': out['Wrist' + it['Wrist']['model'] + ('' if top['model'] == 'Tee' else 'Cuff') + side] = ('Hand' + side, it['Wrist']['paint'], it['Wrist']['trim'])
    for side in 'LR':
        out['Arm' + top['model'] + side] = ('Arm' + side, 'f2eee4' if top['cloth'] == 'Varsity' else top['paint'], top['trim'])
        out[('ArmSkin' if top['model'] == 'Tee' and not o.get('Loose') else 'Hand') + side] = ('Hand' + side, skin_, skin_); out['Foot' + side] = ('Foot' + side, it['Shoes']['paint'], it['Shoes']['trim'])
        if not long: out['LegSkin' + side] = out['Sock' + side] = ('Shin' + side, skin_, skin_)
        if it['Shoes']['bright']: out['FootLights' + side] = ('Foot' + side, it['Shoes']['trim'], it['Shoes']['trim'])
    return out, it


# What clothes are made of: picture, how often it repeats, smoothness, metalness, sort (0 painted round grey, 1 a picture, 2 how much of the second colour). DenLook.cs has the same.
CLOTHS = {
    'Stripes': ('Stripes', 1.0, 0.06, 0.0, 2), 'Plaid': ('Plaid', 0.444, 0.06, 0.0, 1), 'Denim': ('Denim', 1.6, 0.08, 0.0, 0), 'Jazz': ('Jazz', 0.3, 0.35, 0.0, 1), 'Shiny': ('Metal', 0.4, 0.75, 0.9, 0),
    'TieDye': ('TieDye', 0.36, 0.08, 0.0, 1), 'Camo': ('Camo', 0.42, 0.06, 0.0, 1), 'Leopard': ('Leopard', 0.45, 0.12, 0.0, 1), 'Knit': ('Knit', 0.5, 0.05, 0.0, 1),
    'Checker': ('Checker', 1.45, 0.20, 0.0, 2), 'Slips': ('Checker', 2.9, 0.20, 0.0, 2), 'Tartan': ('Tartan', 0.8, 0.05, 0.0, 2), 'Cow': ('Cow', 9.0, 0.55, 0.0, 2),
}


def some(b, test):
    """The faces of a bin whose first corner's alpha passes, and whether there are any."""
    out, i = dict(b, f=[], uv=[], c=[], s=[]), 0
    for f, flat in zip(b['f'], b['s']):
        n = len(f)
        if test(b['c'][i][3]): out['f'].append(f); out['uv'] += b['uv'][i:i + n]; out['c'] += b['c'][i:i + n]; out['s'].append(flat)
        i += n
    return out


def cut_from(cloth, main, trim):
    """The material for a piece of clothing. One that takes two colours gets a picture of its own, in work/."""
    tex, _, smooth, metal, sort = CLOTHS[cloth]; name = cloth + 'Cloth'
    if sort == 2:
        name = '%s%02x%02x%02x%02x%02x%02x' % (tex, *(round(v * 255) for v in (*main, *trim))); path = os.path.join(WORK, name + '.png')
        if not os.path.exists(path):
            from PIL import Image
            lin = lambda c: np.where(np.array(c) <= 0.04045, np.array(c) / 12.92, ((np.array(c) + 0.055) / 1.055) ** 2.4); k = lin(np.asarray(Image.open(os.path.join(OUT, tex + '.png')).convert('L'), float) / 255)[..., None]
            v = lin(main) * (1 - k) + lin(trim) * k; v = np.where(v <= 0.0031308, v * 12.92, 1.055 * v ** (1 / 2.4) - 0.055); Image.fromarray((v * 255).round().astype(np.uint8)).save(path)
        tex = name
    kit.MATERIALS[name] = (tex, 0.16, smooth, metal); return name


def placed(v):
    x, y, z, qx, qy, qz, qw = v
    return Matrix.Translation((-x, -z, y)) @ Quaternion((qw, qx, qz, -qy)).to_matrix().to_4x4()


from kit import Quaternion
BODY = GOODS = PADS = None


def guest(o, pose, at_=None, without=()):
    """One guest as a Model in a pose; at_: a spot and turn of their own. without: parts to leave out."""
    global BODY, GOODS, PADS
    if BODY is None: BODY, GOODS, PADS = kid.Kid(), wear.Wear(), kid.Pad()
    P = POSES[pose] if isinstance(pose, str) else pose; want, it = parts(o); out = Skin('Guest'); out.stiff.add('Body'); x, z, a = at_ or P['at']; root = standing(x, z, 0, a); M = matrices(P['limbs'], P.get('long') or (1, 1), P.get('slim', 1), P.get('stub', False))
    masked = 'Head' not in want
    if masked: P = MASKS[it['Hat']['model']].get(pose, P) if isinstance(pose, str) else P  # their hands stay out of it
    else: want[P['mouth']] = ('Head', 'ffffff', 'ffffff')
    want = {part: v for part, v in want.items() if part not in without}
    if P.get('angry') and 'Brows' in want: want['Scowl'] = want.pop('Brows')[:2] + (want['Head'][1],)
    for src in (BODY, GOODS, PADS):
        for (part, mat), b in src.bins.items():
            if src is PADS:
                if not P['pad'] or part != 'Pad': continue
                limb, main, trim = 'Pad', it['Pad']['paint'], it['Pad']['trim']
            elif part in want: limb, main, trim = want[part]
            else: continue
            m = placed(P['limbs'][limb]); bends = src is not PADS and part not in src.stiff
            if part == 'Eyes': m = m @ move(0, 0, kid.EYES) @ scale(1, 1, P['eyes'])
            if part == 'Blades': m = m @ move(0, 0.006, 0.408)
            cloth = it['Pad' if src is PADS else 'Top' if part.startswith(('Arm', 'Chest')) else 'Legs' if part.startswith('Legs') else 'Shoes' if part.startswith('Foot') else 'Skin']['cloth'] if mat == ('Plastic' if src is PADS else 'Cloth') else None
            main, trim = (rgb(c) if isinstance(c, str) else c for c in (main, trim))
            col = lambda c: tuple(p * q for p, q in zip(c[:3], [t + (k - t) * max(0, c[3] * 2 - 1) for t, k in zip(trim, main)] if c[3] > 0.25 else (1, 1, 1))) + (1.0,)
            uv = b['uv']; v = b['v']; nor = getattr(src, 'normals', {}).get((part, mat), {})
            if bends:
                V = np.array(v); each = np.zeros((len(V), 3)); each[list(nor)] = list(nor.values()) if nor else each[[]]; V, each = moved(V, weights(V, src.calm.get(part, 0.0)), M, each); v = V.tolist(); nor = {i: each[i].tolist() for i in nor}
            if mat == 'Print': n = it['Top']['print']; uv = [((n % 4 + u) / 4, 1 - (n // 4 + 1 - v) / 2) for u, v in uv]
            b = dict(b, v=v, uv=uv, e=set(b['e'])); lots = [(mat, b, 1.0)]
            if cloth in CLOTHS:
                times, sort = CLOTHS[cloth][1], CLOTHS[cloth][4]; made = cut_from(cloth, main, trim); b['uv'] = [(u * times, v * times) for u, v in uv]; grey = rgb(NEUTRAL)[0]
                if sort == 2: lots = [(made, dict(some(b, lambda a: a > 0.75), plain=True), grey), (mat, some(b, lambda a: a <= 0.75), 1.0)]
                else: lots = [(made, b, 1.0 if sort == 0 else grey)]
            for made, b, k in lots:
                if not b['f']: continue
                c = [(k * p[0], k * p[1], k * p[2], 1.0) if b.get('plain') else tuple(k * q for q in col(p)[:3]) + (1.0,) for p in b['c']]
                t = Skin('t'); t.bins[('Body', made)] = {**{q: w for q, w in b.items() if q != 'plain'}, 'c': c}; t.normals[('Body', made)] = nor; out.merge(t, root if bends else root @ m)
    return out


def show(name, them, size, at_, to, fov, samples=20):
    kit.clear()
    for g in them: g.objects(parent=False)
    p = Model('floor'); p.quad([(-9, -9, 0), (9, -9, 0), (9, 9, 0), (-9, 9, 0)], 'Paint', '#8a8478'); p.objects(parent=False)
    m = bpy.data.materials.get('Print')
    if m:  # its holes are see-through
        nt = m.node_tree; b = [n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'][0]; t = [n for n in nt.nodes if n.type == 'TEX_IMAGE'][0]; nt.links.new(t.outputs['Alpha'], b.inputs['Alpha'])
    sc = bpy.context.scene
    for p_, e, s, c in (((-2.5, 3.5, 4.0), 260, 2.0, (1, 0.9, 0.78)), ((3.5, 2.0, 1.5), 90, 2.0, (0.6, 0.75, 1)), ((0.5, 3.0, -4), 120, 1.5, (1, 0.95, 0.9))):
        l = bpy.data.lights.new('L', 'AREA'); l.energy, l.size, l.color = e, s, c; ob = bpy.data.objects.new('L', l); ob.location = spot(p_[0], p_[2], p_[1]); sc.collection.objects.link(ob); ob.rotation_euler = (Vector((0, 0, 0.7)) - ob.location).to_track_quat('-Z', 'Y').to_euler()
    kit.render(os.path.join(WORK, name + '.png'), look.camera(at_, to, fov, size), size, samples, (0.16, 0.17, 0.2))


def row(n, gap): return [((i - (n - 1) / 2) * gap, 0, 0) for i in range(n)]


BUYS = [dict(Legs=8, Top=2, Hat=18, Skin=1), dict(Top=17, Legs=13, Face=9, Hair=8, Skin=3), dict(Top=18, Legs=9, Hat=19, Skin=0, Dye=1), dict(Top=19, Legs=10, Shoes=7, Hair=5, Dye=1, Skin=5), dict(Top=20, Legs=11, Face=8, Hair=3, Dye=9, Skin=2), dict(Top=21, Legs=12, Hair=4, Dye=10, Skin=4), dict(Top=22, Legs=1, Hat=19, Hair=5, Dye=2, Shoes=6, Skin=3), dict(Legs=8, Top=0, Hat=18, Hair=4, Face=9, Skin=0)]
LOOKS = [dict(Hat=1, Top=1, Skin=1), dict(Hair=3, Dye=4, Top=2, Legs=4, Shoes=1, Skin=3), dict(Hair=5, Dye=1, Top=8, Legs=6, Shoes=4, Skin=5, Face=2), dict(Hair=4, Dye=3, Top=4, Legs=1, Skin=0, Face=1), dict(Hair=8, Dye=1, Top=11, Legs=0, Shoes=5, Skin=4, Face=4)]
if __name__ == '__main__':
    for what in sys.argv[1:]:
        if what == 'line': show(what, [guest(o, p, a) for o, p, a in zip(LOOKS, ('wave.2', 'stand', 'dress', 'walk.1', 'stand'), row(5, 0.75))], (1400, 700), (0, 1.15, 4.6), (0, 0.72, 0), 21)
        if what == 'back': show(what, [guest(dict(o, Back=i + 2), p, a) for i, (o, p, a) in enumerate(zip(LOOKS, ('stand', 'stand', 'walk.2', 'walk.0', 'stand'), row(5, 0.75)))], (1400, 700), (0.6, 1.25, -4.6), (0, 0.72, 0), 21)
        if what == 'hats': show(what, [guest(dict(Hat=i, Hair=[0, 3, 4, 1][i % 4], Dye=i % 5, Skin=i % 6, Top=i % 5), 'stand', ((i % 6 - 2.5) * 0.62, 0 - (i // 6) * 1.5, 0)) for i in range(1, 17)], (1400, 900), (0, 3.4, 5.2), (0, 0.75, -1.2), 27)
        if what == 'hair': show(what, [guest(dict(Hair=i % 9, Dye=i % 9, Skin=i % 6, Top=i % 5, Face=i % 7), 'stand', ((i % 9 - 4) * 0.5, 0, 0 if i < 9 else 180)) for i in range(9)], (1500, 520), (0, 1.35, 5.0), (0, 1.08, 0), 11.5)
        if what == 'eating':  # what's in their hand is whole here
            them = []
            for i, (p, a) in enumerate((('eat-pizza-slice.3', 200), ('eat-pizza-slice.6', 200), ('eat-pizza-slice.13', 20), ('eat-hot-wings.13', -20), ('eat-fortune-cookie.12', 0), ('eat-grape-soda.12', 20), ('eat-mac-cheese.13', -20), ('eat-garlic-bread.13', 0))):
                x = (i - 3.5) * 0.62; them.append(guest(LOOKS[i % 5], p, (x, 0, a))); held = Model('held')
                for f in 'Pizza Wings Cookie Soda Mac Garlic Spoon'.split():
                    if f in POSES[p]: held.merge(kitchen.only(kitchen.Kitchen(), f if f == 'Spoon' else f + '0'), standing(x, 0, 0, a) @ placed(POSES[p][f]))
                them.append(held)
            show(what, them, (1700, 560), (0, 1.35, 5.4), (0, 0.72, 0), 19)
        if what == 'film':  # with the instant camera, and what it looks like from behind
            import polaroid
            them = []
            for i, (p, a) in enumerate((('film', 20), ('film-up', 40), ('film-down', -30), ('film-round', 160), ('selfie', 25), ('selfie-up', -25), ('selfie-down', 50), ('selfie-round', 170))):
                x = (i - 3.5) * 0.66; them.append(guest(LOOKS[i % 5], p, (x, 0, a))); held = Model('held'); keep = held.place; polaroid.Camera(held); cam = Model('cam'); cam.merge(held, standing(x, 0, 0, a) @ placed(POSES[p]['Cam'])); them.append(cam)
            show(what, them, (1800, 640), (0, 1.35, 5.4), (0, 0.75, 0), 20.5)
        if what == 'shop': show(what, [guest(o, p, a) for i, (o, p, a) in enumerate(zip(BUYS, ('stand', 'wave.2', 'stand', 'walk.1', 'stand', 'dress', 'stand', 'walk.3'), row(8, 0.62)))], (1900, 760), (0.6, 1.25, 5.6), (0, 0.72, 0), 17)
        if what == 'shopback': show(what, [guest(dict(o, Back=b), 'stand', a) for o, b, a in zip(BUYS, (8, 9, 10, 8), row(4, 0.7))], (1300, 760), (0.9, 1.35, -4.6), (0, 0.72, 0), 17)
        if what == 'mail': show(what, [guest(LOOKS[i % 5], p, a) for i, (p, a) in enumerate(zip(('read.1', 'read.2', 'read.4', 'mail.1', 'mail.3', 'fetch.2', 'fetch.4', 'unbox.1', 'unbox.4', 'unbox.6'), row(10, 0.72)))], (2000, 560), (3.0, 1.9, 7.4), (0, 0.42, 0), 15)
        if what == 'read':  # at the kitchen table: on their way onto the stool, or off it, and once they're reading
            import shop
            them, (x, z, a), (wide, deep, high) = [], PLAN['things']['KitchenTable'], PLAN['table']; sx, sz, turned = PLAN['things']['ReadStool']
            for i, (p, k) in enumerate((('read.0', 0.0), ('shut.2', 0.26), ('read.1', 1.0), ('read.4', 1.0))):
                off = (i - 1.5) * 1.5; dx, dz = 0.20 * (1 - k) ** 2 + 0.92 * k * (1 - k), -0.32 * (1 - k) ** 2 - 0.04 * k * (1 - k)  # Floor.OntoStool
                them.append(guest(LOOKS[i], p, (sx + off + dx, sz + dz, turned))); t = Model('t'); t.merge(kitchen.Table(), standing(x + off, z, 0, a)); t.merge(kitchen.Stool(), standing(sx + off, sz, 0, turned))
                for some_, name in ((('Book', 'Pencil'), 'Catalogue'), (('Stash', 'Cash0', 'Cash1'), 'Stash')): bx, bz, b = PLAN['things'][name]; t.merge(kitchen.only(shop.Shop(), *some_), standing(bx + off, bz, high, b))
                them.append(t)
            show(what, them, (1800, 560), (x + 4.2, 1.9, z - 5.2), (x, 0.55, z - 0.3), 15)
        if what == 'poses': show(what, [guest(LOOKS[i % 5], p, a) for i, (p, a) in enumerate(zip(('sit-floor0.0', 'play-floor1.1', 'sit-beanbag.0', 'unpack-floor2.3', 'play-couch.1', 'cheer.0', 'sulk'), row(7, 0.85)))], (1500, 600), (1.5, 1.6, 5.4), (0, 0.42, 0), 19)
