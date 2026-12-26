"""Pictures of the guests in the poses that Stance.cs gives, into work/: python3 people.py line|hats|tops|hair|poses|eating. Tools/KidPoses writes the poses."""
from soft import *
import kid, wear, look, kitchen
from hats import PERCHED, TALL
from props import Console

POSES = json.load(open(os.path.join(WORK, 'poses.json')))
ITEMS = json.load(open(os.path.join(WORK, 'items.json')))
SLOTS = 'Hat Face Hair Dye Top Legs Shoes Back Pad Skin'.split()
COVER = ('Cap', 'Beanie', 'Bucket', 'Propeller', 'ChefHat', 'SpaceHelmet', 'PirateHat', 'WizardHat', 'Viking', 'TopHat', 'Fedora')
UNDER = {'Curtains': 'Bowl', 'Spikes': 'Buzz', 'Afro': 'Buzz', 'HiTop': 'Buzz', 'Buns': 'Long', 'Ponytail': 'Long'}
STRAPS = ('Backpack', 'Board', 'Axe', 'Briefcase', 'Cub', 'Cape')  # these have a part more, which bends


def parts(o):
    """{part: (limb, main colour, second colour)}; DenKid.cs has the same rules."""
    it = {s: ITEMS[s][o.get(s, 0)] for s in SLOTS}; out = {}
    skin_, hair = it['Skin']['paint'], it['Dye']['paint']; flush = tuple(a * b for a, b in zip(rgb(skin_), (1.0, 0.80, 0.76)))
    for p in ('Head', 'Eyes', 'Brows'): out[p] = ('Head', skin_ if p == 'Head' else hair, flush)
    style, hat = it['Hair']['model'], it['Hat']['model']
    if hat in COVER: style = 'Buzz' if hat == 'SpaceHelmet' else UNDER.get(style, style)
    out['Hair' + style] = ('Head', hair, hair)
    for s in ('Hat', 'Face'):
        if it[s]['model']: out[it[s]['model'] + (style if it[s]['model'] in PERCHED and style in TALL else '')] = ('Head', hair if it[s]['model'] == 'Mustache' else it[s]['paint'], it[s]['trim'])
    if hat == 'Propeller': out['Blades'] = ('Head', 'ffffff', 'ffffff')
    back = it['Back']['model']
    if back: out[back] = ('Chest', it['Back']['paint'], it['Back']['trim'])
    if back in STRAPS: out[back + 'Strap'] = out[back]
    top, legs = it['Top'], it['Legs']; long = legs['model'] == 'Long'; out['Chest' + top['model']] = ('Chest', top['paint'], top['trim']); out['Legs' + legs['model']] = ('Hips', legs['paint'], legs['trim'])
    if top['print']: out['Print' + top['model']] = ('Chest', 'ffffff', 'ffffff')
    for side in 'LR':
        out['Arm' + top['model'] + side] = ('Arm' + side, 'f2eee4' if top['cloth'] == 'Varsity' else top['paint'], top['trim'])
        out[('ArmSkin' if top['model'] == 'Tee' else 'Hand') + side] = ('Hand' + side, skin_, skin_); out['Foot' + side] = ('Foot' + side, it['Shoes']['paint'], it['Shoes']['trim'])
        if not long: out['LegSkin' + side] = out['Sock' + side] = ('Shin' + side, skin_, skin_)
        if it['Shoes']['bright']: out['FootLights' + side] = ('Foot' + side, it['Shoes']['trim'], it['Shoes']['trim'])
    return out, it


def placed(v):
    x, y, z, qx, qy, qz, qw = v
    return Matrix.Translation((-x, -z, y)) @ Quaternion((qw, qx, qz, -qy)).to_matrix().to_4x4()


from kit import Quaternion
BODY = GOODS = PADS = None


def guest(o, pose, at_=None, without=()):
    """One guest as a Model in a pose; at_: a spot and turn of their own. without: parts to leave out."""
    global BODY, GOODS, PADS
    if BODY is None: BODY, GOODS, PADS = kid.Kid(), wear.Wear(), kid.Pad()
    P = POSES[pose] if isinstance(pose, str) else pose; want, it = parts(o); out = Skin('Guest'); out.stiff.add('Body'); x, z, a = at_ or P['at']; root = standing(x, z, 0, a); M = matrices(P['limbs'], P.get('long') or (1, 1), P.get('slim', 1))
    want[P['mouth']] = ('Head', 'ffffff', 'ffffff'); want = {part: v for part, v in want.items() if part not in without}
    if P.get('angry'): want['Scowl'] = want.pop('Brows')[:2] + (want['Head'][1],)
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
            cloth = it['Top']['cloth'] if part[:-1] in ('ArmTee', 'ArmHoodie', 'ArmJacket') or part in ('ChestTee', 'ChestHoodie', 'ChestJacket') else it['Legs']['cloth'] if part in ('LegsLong', 'LegsShort') else ''
            made = 'Plaid' if cloth == 'Plaid' and mat == 'Cloth' else mat
            main, trim = (rgb(c) if isinstance(c, str) else c for c in (main, trim))
            col = lambda c: tuple(p * q for p, q in zip(c[:3], main if c[3] > 0.75 else trim if c[3] > 0.25 else (1, 1, 1))) + (1.0,)
            t = Skin('t'); uv = b['uv']; v = b['v']; nor = getattr(src, 'normals', {}).get((part, mat), {})
            if bends:
                V = np.array(v); each = np.zeros((len(V), 3)); each[list(nor)] = list(nor.values()) if nor else each[[]]; V, each = moved(V, weights(V, src.calm.get(part, 0.0)), M, each); v = V.tolist(); nor = {i: each[i].tolist() for i in nor}
            if mat == 'Print': n = it['Top']['print']; uv = [((n % 4 + u) / 4, 1 - (n // 4 + 1 - v) / 2) for u, v in uv]
            if made == 'Plaid': uv = [(u * 0.16 / 0.36, v * 0.16 / 0.36) for u, v in uv]
            t.bins[('Body', made)] = dict(b, v=v, c=[col(c) if made != 'Plaid' or c[3] < 0.75 else rgb(NEUTRAL) + (1.0,) for c in b['c']], uv=uv, e=set(b['e'])); t.normals[('Body', made)] = nor; out.merge(t, root if bends else root @ m)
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
        if what == 'poses': show(what, [guest(LOOKS[i % 5], p, a) for i, (p, a) in enumerate(zip(('sit-floor0.0', 'play-floor1.1', 'sit-beanbag.0', 'unpack-floor2.3', 'play-couch.1', 'cheer.0', 'sulk'), row(7, 0.85)))], (1500, 600), (1.5, 1.6, 5.4), (0, 0.42, 0), 19)
