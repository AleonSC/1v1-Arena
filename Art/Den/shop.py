"""The mail-order catalogue: what lies on the kitchen table, what goes in the mail, and the pictures on its pages.

    python3 export.py Shop Mail     the models
    python3 shop.py photos [0 7 23] everything to wear that's for sale, as Tools/KidPoses wrote it down, into work/photos/
    python3 shop.py sheet           those, the money and the paper, into Shop.png
    python3 shop.py bling           the six there was no room for on that one, into Bling.png
    python3 shop.py snacks          the food from kitchen.py, photographed, into Snacks.png
"""
from base import *

W = (1, 1, 1)
KRAFT, TAPE = '#b98d5c', '#d9c08a'
BOX = (0.34, 0.25, 0.20)  # a parcel: across, deep, high. Stance.Mail.cs has the same.
PAGE = (0.205, 0.285)


def leaf(m, side, high=0.013, mat='Page', name='Spread', lift=0.0, back=False, n=12):
    """Half of the open catalogue, from the fold at x = 0 outwards. It bulges next to the fold, as paper does. The reader is at +y."""
    u0, v0, u1, v1 = cell(name, 3); mid = (u0 + u1) / 2; bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); rows = []
    z = lambda t: lift + high * (0.35 + 1.25 * math.sin(math.pi * min(1, t * 1.15 + 0.06)) ** 0.9 * (1 - t) ** 0.8 + 0.25 * (1 - t))
    for i in range(n + 1):
        t = i / n; x = side * PAGE[0] * t; u = mid + (x / PAGE[0]) * (u1 - u0) / 2 * -1  # its left is at +x here
        rows.append([(bm.verts.new((x, y, z(t))), (u, v0 if y > 0 else v1)) for y in (PAGE[1] / 2, -PAGE[1] / 2)])
    for a, b in zip(rows, rows[1:]):
        q = [a[0], b[0], b[1], a[1]] if side * (-1 if back else 1) > 0 else [a[1], b[1], b[0], a[0]]
        f = bm.faces.new([v for v, _ in q][::-1])
        for l, (_, uv) in zip(f.loops, q[::-1]): l[lay].uv = uv
    m.add(bm, mat, W, smooth=80, uv='own', alpha=0.0, free=False)
    return z


def Shop():
    """The catalogue, open, and the shoebox with somebody's life savings. The reader sits at +y (in front of the table)."""
    m = Model('Shop'); m.part = 'Book'
    for s in (-1, 1):
        z = leaf(m, s)
        for k, c in enumerate(('#e8e0cc', '#d8cfb8', '#e4dbc6')):  # the pages under it
            pts = [(s * PAGE[0] * t, z(t) * (1 - (k + 0.4) / 3.2)) for t in np.linspace(0, 1, 9)]
            for y in (-1, 1): m.tube([(x, y * (PAGE[1] / 2 - 0.0012), h) for x, h in pts], 0.0016, 'Paint', c, seg=4, alpha=0.0)
        m.box((s * (PAGE[0] - 0.0015), 0, 0.0036), (0.003, PAGE[1] - 0.004, 0.0045), 'Paint', '#e0d7c2', alpha=0.0)
    m.box((0, 0, 0.0022), (2 * PAGE[0] + 0.010, PAGE[1] + 0.006, 0.003), 'Gloss', '#c0392f', alpha=0.0)
    m.part = 'Leaf'  # one page on its own, that turns over about the fold
    leaf(m, -1, 0.012, lift=0.0014); leaf(m, -1, 0.012, lift=0.0010, back=True)
    m.part = 'Pencil'; m.cyl((-0.262, -0.02, 0.0048), 0.0042, 0.15, 'Paint', '#f0b429', rot=(90, 0, 14), seg=6, alpha=0.0); keep = m.place; m.place = move(-0.262, -0.02, 0.0048) @ turn(z=14) @ turn(x=90)
    m.lathe([(0.0042, 0.075), (0.0012, 0.090), (0, 0.092)], 'Wood', '#e0b884', seg=6, alpha=0.0); m.cyl((0, 0, -0.080), 0.0043, 0.012, 'Rubber', PINK, seg=8, alpha=0.0); m.place = keep
    # The shoebox, its lid leaning against it.
    m.part = 'Stash'; w, d, h, t = 0.30, 0.18, 0.105, 0.004; card, inside = '#2f6f9f', '#cdbb98'
    for s in (-1, 1): m.box((s * (w - t) / 2, 0, h / 2), (t, d - 2 * t, h), 'Paint', card, alpha=0.0); m.box((0, s * (d - t) / 2, h / 2), (w, t, h), 'Paint', card, alpha=0.0); m.box((s * (w / 2 - t - 0.0006), 0, h / 2), (0.001, d - 2 * t, h - 0.004), 'Paint', inside, alpha=0.0); m.box((0, s * (d / 2 - t - 0.0006), h / 2), (w - 2 * t, 0.001, h - 0.004), 'Paint', inside, alpha=0.0)
    m.box((0, 0, t / 2), (w - 2 * t, d - 2 * t, t), 'Paint', inside, alpha=0.0); picture(m, 'Savings', (0, d / 2 + 0.0008, h * 0.52), 0.232, 0.087, rot=(0, 0, 180), alpha=0.0); picture(m, 'Savings', (0, -d / 2 - 0.0008, h * 0.52), 0.232, 0.087, alpha=0.0)
    keep = m.place; m.place = move(0.045, -d / 2 - 0.040, 0.092) @ turn(x=-68)
    m.box((0, 0, 0), (w + 0.012, d + 0.012, t), 'Paint', shade(card, 0.86), alpha=0.0)
    for s in (-1, 1): m.box((s * (w + 0.010) / 2, 0, -0.0155), (t, d + 0.005, 0.029), 'Paint', shade(card, 0.86), alpha=0.0); m.box((0, s * (d + 0.010) / 2, -0.0155), (w + 0.014, t, 0.029), 'Paint', shade(card, 0.86), alpha=0.0)
    m.place = keep
    # What's in it: more shows the more there is. A handful of coins, singles, a wad, and a heap that comes out of the top.
    r = np.random.default_rng(7)
    def bill(name, x, y, z, a, bend=0.006, tilt=(0, 0)):
        u0, v0, u1, v1 = cell(name, 2); bm = bmesh.new(); lay = bm.loops.layers.uv.new('uv'); n = 6; L, H = 0.124, 0.053; T = move(x, y, z) @ turn(z=a) @ turn(x=tilt[0], y=tilt[1]); g = [[(bm.verts.new(T @ Vector((L * (i / n - 0.5), H * s, bend * math.sin(i / n * math.pi * 1.6 + a)))), (u0 + (u1 - u0) * i / n, v0 if s < 0 else v1)) for s in (-0.5, 0.5)] for i in range(n + 1)]
        for up in (1, 0):
            for p, q in zip(g, g[1:]):
                c = [p[0], q[0], q[1], p[1]]; c = c if up else c[::-1]
                if not up: c = [(bm.verts.new(v.co - Vector((0, 0, 0.0008))), uv) for v, uv in c]
                f = bm.faces.new([v for v, _ in c])
                for l, (_, uv) in zip(f.loops, c): l[lay].uv = uv
        m.add(bm, 'Page', W, smooth=60, uv='own', alpha=0.0, free=False)
    def coin(c, x, y, z, tilt=(0, 0)):
        size, col = {25: (0.0155, '#c9ccd2'), 10: (0.0115, '#c9ccd2'), 5: (0.0135, '#b9bcc2'), 1: (0.0122, '#c07a48')}[c]; m.cyl((x, y, z), size, 0.0022, 'Steel', col, rot=(*tilt, 0), seg=18, bevel=0.0005, alpha=0.0)
    m.part = 'Cash0'
    for i in range(26): coin((25, 10, 5, 1)[i % 4], r.uniform(-0.125, -0.03), r.uniform(-0.065, 0.065), 0.006 + 0.0022 * (i // 7) + r.uniform(0, 0.002), (r.uniform(-14, 14), r.uniform(-14, 14)))
    m.part = 'Cash1'
    for i in range(5): bill('Bill1', 0.055 + r.uniform(-0.02, 0.02), r.uniform(-0.035, 0.035), 0.010 + i * 0.007, r.uniform(-30, 30), 0.005)
    m.part = 'Cash2'
    for i in range(7): bill(('Bill5', 'Bill10', 'Bill20', 'Bill1')[i % 4], r.uniform(-0.05, 0.06), r.uniform(-0.03, 0.03), 0.048 + i * 0.006, r.uniform(-60, 60), 0.008, (r.uniform(-9, 9), r.uniform(-9, 9)))
    m.part = 'Cash3'
    for i in range(10): bill(('Bill20', 'Bill10', 'Bill5')[i % 3], r.uniform(-0.07, 0.07), r.uniform(-0.03, 0.03), 0.092 + i * 0.0055, r.uniform(-80, 80), 0.010, (r.uniform(-20, 20), r.uniform(-16, 16)))
    for x, y, a in ((-0.06, 0.150, 25), (0.10, 0.165, -40)): bill('Bill1', x, y, 0.006, a, 0.004)
    return m


def Mail():
    """What goes through the slot and what comes back. The envelope hangs from a hand; the parcel stands on its underside, its label looks along -y."""
    m = Model('Mail'); m.part = 'Envelope'; w, h = 0.165, 0.094
    m.box((0, 0, 0), (w, 0.0045, h), 'Paint', '#f1e9d6', bevel=0.0018, seg=1, alpha=0.0); picture(m, 'Envelope', (0, -0.0027, 0), w - 0.002, h - 0.002, alpha=0.0)
    for s in (-1, 1): m.tube([(s * w / 2 * 0.98, 0.0026, h / 2 * 0.96), (0, 0.0034, -0.006)], 0.0009, 'Paint', '#cbbf9f', seg=4, alpha=0.0)
    m.ball((0, 0.0030, -0.004), (0.010, 0.0022, 0.010), 'Gloss', RED, seg=14, alpha=0.0)  # licked, taped and sealed
    m.part = 'Parcel'; w, d, h = BOX; t = 0.005
    for s in (-1, 1):
        m.box((s * (w - t) / 2, 0, h / 2), (t, d - 2 * t, h), 'Paint', KRAFT, alpha=0.0); m.box((0, s * (d - t) / 2, h / 2), (w, t, h), 'Paint', shade(KRAFT, 0.96), alpha=0.0)
        m.box((s * (w / 2 - t - 0.0006), 0, h / 2), (0.001, d - 2 * t, h - 0.002), 'Paint', shade(KRAFT, 0.62), alpha=0.0); m.box((0, s * (d / 2 - t - 0.0006), h / 2), (w - 2 * t, 0.001, h - 0.002), 'Paint', shade(KRAFT, 0.62), alpha=0.0)
        m.box((s * (w / 2 + 0.0006), 0, h - 0.028), (0.0012, 0.046, 0.056), 'Gloss', TAPE, alpha=0.0)
    m.box((0, 0, t / 2), (w - 2 * t, d - 2 * t, t), 'Paint', shade(KRAFT, 0.7), alpha=0.0)
    picture(m, 'Address', (0.035, -d / 2 - 0.0008, h * 0.48), 0.200, 0.125, alpha=0.0); picture(m, 'Address', (-0.02, d / 2 + 0.0008, h * 0.50), 0.200, 0.125, rot=(0, 0, 180), alpha=0.0)
    r = np.random.default_rng(3)
    for i in range(46):  # what it's packed in
        x, y = r.uniform(-w / 2 + 0.025, w / 2 - 0.025), r.uniform(-d / 2 + 0.025, d / 2 - 0.025); m.ball((x, y, h * 0.70 + r.uniform(-0.012, 0.014)), (0.016, 0.0095, 0.0095), 'Rubber', ('#f4f0e4', '#e8ead8', '#f6d8e2')[i % 3], seg=8, rot=tuple(r.uniform(0, 180, 3)), alpha=0.0)
    for s, side in ((1, 'L'), (-1, 'R')):  # each turns about its own edge; L is at +x here
        m.part = 'Flap' + side; m.box((-s * w / 4, 0, 0.0025), (w / 2 - 0.001, d - 0.002, 0.004), 'Paint', shade(KRAFT, 1.04), alpha=0.0); m.box((-s * (w / 4 + 0.0), 0, 0.0052), (w / 2 - 0.0005, 0.046, 0.0012), 'Gloss', TAPE, alpha=0.0)
    for s, side in ((1, 'F'), (-1, 'B')):  # the short ones under them; F is at -y
        m.part = 'Flap' + side; m.box((0, s * d / 5, -0.0018), (w - 0.012, d * 2 / 5, 0.003), 'Paint', shade(KRAFT, 0.94), alpha=0.0)
    for i in range(10): m.part = 'Nut%d' % i; m.ball((0, 0, 0), (0.017, 0.010, 0.010), 'Rubber', ('#f4f0e4', '#e8ead8', '#f6d8e2')[i % 3], seg=10, alpha=0.0)
    return m


# ---------------------------------------------------------------- the photos

PLACES = json.load(open(os.path.join(WORK, 'shop.json'))) if os.path.exists(os.path.join(WORK, 'shop.json')) else []  # [slot, number, name], in the catalogue's order
# How each is shown: the pose, what else they wear, where the camera looks (x, height), how much of it (degrees), which way they're turned.
SHOTS = {
    'Legs': dict(pose='dress', to=(0, 0.42), fov=11.5, face=-14), 'Top': dict(pose='dress', to=(0, 0.80), fov=9.0, face=12), 'Hat': dict(pose='stand', to=(0, 1.20), fov=8.6, face=-20), 'Face': dict(pose='stand', to=(0, 1.12), fov=6.6, face=-24),
    'Dye': dict(pose='stand', to=(0, 1.13), fov=7.4, face=22), 'Shoes': dict(pose='walk.1', to=(0.0, 0.13), fov=5.4, face=-52, high=0.62), 'Back': dict(pose='stand', to=(0, 0.72), fov=9.6, face=152), 'Pad': dict(pose=None, to=(0, 0.0), fov=2.1, face=0, high=0.0),
    'Neck': dict(pose='stand', to=(0, 0.87), fov=4.6, face=-16, high=0.20), 'Wrist': dict(pose='folded.1', fov=2.9, face=24, high=0.30),  # that one looks at their left hand
}
PRINTED = 24  # that's how many photos Shop.png has room for; the rest goes into Bling.png
ALSO = {
    'Wide-Leg Jeans': dict(Top=2, Hair=3, Dye=4, Shoes=1, Skin=3), 'Pajama Pants': dict(Top=3, Hair=0, Skin=1), 'Parachute Pants': dict(Top=1, Hair=8, Dye=1, Skin=5, pose='wave.2'), 'Camo Pants': dict(Top=0, Hair=6, Dye=0, Skin=2), 'Leopard Pants': dict(Top=1, Hair=5, Dye=1, Skin=4, Shoes=1), 'Tie-Dye Shorts': dict(Top=2, Hair=1, Dye=2, Skin=0),
    'Tie-Dye Tee': dict(Legs=0, Hair=5, Dye=0, Skin=3), 'Ugly Sweater': dict(Legs=1, Hair=0, Dye=3, Skin=0, Face=1), 'Pit Crew Jacket': dict(Legs=1, Hair=6, Dye=1, Skin=4), 'Camo Hoodie': dict(Legs=0, Hair=1, Dye=2, Skin=1), 'Satin Jacket': dict(Legs=1, Hair=4, Dye=1, Skin=2), 'Fake Fur Coat': dict(Legs=1, Hair=7, Dye=0, Skin=5),
    'X-Ray Specs': dict(Top=1, Hair=0, Dye=3, Skin=1), 'Googly Glasses': dict(Top=2, Hair=8, Dye=1, Skin=4), 'Arrow Through the Head': dict(Top=0, Hair=0, Dye=1, Skin=2, fov=10.5, face=-8), 'Cowboy Hat': dict(Top=4, Hair=3, Dye=0, Skin=3), 'Checkerboard Slip-Ons': dict(Legs=0), 'Pink Light-Ups': dict(Legs=1),
    'Rocket Pack': dict(Top=3, Legs=0, Hair=6, Skin=2), 'Vampire Cape': dict(Top=1, Legs=1, Hair=1, Dye=1, Skin=0, to=(0, 0.62), fov=12.5), 'Neon Backpack': dict(Top=2, Legs=0, Hair=3, Dye=3, Skin=1), 'Grape Hair Goo': dict(Hair=2, Top=3, Skin=3, to=(0, 1.16)), 'Cherry Hair Goo': dict(Hair=4, Top=2, Skin=0),
    'Candy Necklace': dict(Top=0, Hair=3, Dye=2, Skin=2), 'Giant Clock': dict(Top=8, Hair=8, Dye=1, Skin=4), 'Flower Lei': dict(Top=2, Hair=4, Dye=0, Skin=3), 'Calculator Watch': dict(Top=1, Hair=0, Skin=1), 'Jelly Bracelets': dict(Top=2, Hair=4, Dye=1, Skin=3), 'Spy Watch': dict(Top=0, Hair=6, Dye=1, Skin=0),
}


def photos(which):
    import people, look
    os.makedirs(os.path.join(WORK, 'photos'), exist_ok=True)
    for i in which or range(len(PLACES)):
        slot, number, name = PLACES[i]; how = {**SHOTS[slot], **{k: v for k, v in ALSO.get(name, {}).items() if k[0].islower()}}; worn = {**{k: v for k, v in ALSO.get(name, {}).items() if k[0].isupper()}, slot: number}
        kit.clear()
        if 'to' not in how: p = (standing(0, 0, 0, how['face']) @ people.placed(people.POSES[how['pose']]['limbs']['HandL'])).translation; how['to'] = (-p.x, p.z + 0.02)
        if slot == 'Pad':
            it = people.ITEMS['Pad'][number]; made = people.cut_from(it['cloth'], rgb(it['paint']), rgb(it['trim'])); t = people.Skin('Pad'); times = people.CLOTHS[it['cloth']][1]; main, trim = rgb(it['paint']), rgb(it['trim'])
            for (part, mat), b in people.kid.Pad().bins.items():
                if part != 'Pad': continue
                col = lambda c: tuple(p * q for p, q in zip(c[:3], main if c[3] > 0.75 else trim if c[3] > 0.25 else (1, 1, 1))) + (1.0,)
                lots = [(made, people.some(b, lambda a: a > 0.75), True), (mat, people.some(b, lambda a: a <= 0.75), False)] if mat == 'Plastic' else [(mat, b, False)]
                for made_, q, plain_ in lots:
                    if q['f']: x = people.Skin('x'); x.bins[('Body', made_)] = dict(q, uv=[(u * times, v * times) for u, v in q['uv']] if plain_ else q['uv'], c=[rgb(NEUTRAL) + (1.0,) if plain_ else col(c) for c in q['c']]); t.merge(x, turn(z=-14) @ turn(x=58) @ turn(z=180))
            t.objects(parent=False)
        else: people.guest(worn, how['pose'], (0, 0, how['face'])).objects(parent=False)
        sc = bpy.context.scene; sc.render.film_transparent = True
        for p_, e, s, c in (((-2.2, 2.6, 3.4), 300, 1.6, (1, 0.96, 0.9)), ((3.2, 1.6, 2.0), 110, 2.0, (0.85, 0.92, 1)), ((0.8, 2.8, -3), 240, 1.2, (1, 1, 1))):
            l = bpy.data.lights.new('L', 'AREA'); l.energy, l.size, l.color = e, s, c; ob = bpy.data.objects.new('L', l); ob.location = spot(p_[0], p_[2], p_[1]); sc.collection.objects.link(ob); ob.rotation_euler = (Vector((0, 0, how['to'][1])) - ob.location).to_track_quat('-Z', 'Y').to_euler()
        x, y = how['to']; path = os.path.join(WORK, 'photos', '%d.png' % i)
        kit.render(path, look.camera((x, y + how.get('high', 0.35), 5.6), (x, y, 0), how['fov'], (510, 510)), (510, 510), 24, (0.55, 0.56, 0.6), -0.05); print(i, name, flush=True)
    bpy.context.scene.render.film_transparent = False


def bling():
    """What there was no room for in Shop.png, into Bling.png: three in a row, in the catalogue's order."""
    from PIL import Image
    im = Image.new('RGB', (1020, 680))
    for i in range(PRINTED, len(PLACES)): k = i - PRINTED; im.paste(before(i, os.path.join(WORK, 'photos', '%d.png' % i)).convert('RGB'), (k % 3 * 340, k // 3 * 340))
    im.save(os.path.join(OUT, 'Bling.png'), optimize=True)


def snacks():
    """The food, into Snacks.png: three in a row, in the order of the menu (Den/Sim/Kitchen.cs)."""
    from PIL import Image
    import kitchen, look
    os.makedirs(os.path.join(WORK, 'photos'), exist_ok=True); im = Image.new('RGB', (1020, 680))
    # What's on it: the parts, and where each lies on a table (across, towards you, up) and how it's turned; then how far the middle is up, and how much of it (degrees).
    on = lambda part, x, y, up, *r: (part, move(x, y, up) @ turn(*r))
    dishes = (
        ('Pizza', [on('Plate', 0, 0, 0), on('Pizza0', 0.0, 0.050, 0.022, 0, 0, 196)], 0.015, 8.4),
        ('Wings', [on('Plate', 0, 0, 0), on('Wings0', -0.034, 0.010, 0.030, 0, 0, 40), on('Wings0', 0.034, 0.014, 0.030, 0, 0, -50), on('Wings0', 0.004, -0.020, 0.052, 0, 10, 100)], 0.028, 8.4),
        ('Cookie', [on('Plate', 0, 0, 0), on('Cookie0', -0.024, 0.026, 0.030, 35, 0, -24), on('Cookie0', 0.024, -0.020, 0.030, 35, 0, 16)], 0.018, 7.0),
        ('Soda', [on('Soda0', 0, 0, 0.052, 0, 0, 12)], 0.050, 6.6),
        ('Mac', [on('Mac0', 0, 0, 0.036, 0, 0, 0)], 0.040, 6.6),
        ('Garlic', [on('Plate', 0, 0, 0), on('Garlic0', -0.018, 0.016, 0.022, 0, 0, 150), on('Garlic0', 0.024, -0.020, 0.036, 0, -8, 120)], 0.020, 8.4))
    for i, (name, parts, up, fov) in enumerate(dishes):
        kit.clear(); m = Model(name)
        for part, where in parts: m.merge(kitchen.only(kitchen.Kitchen(), part), where)
        m.objects(parent=False); sc = bpy.context.scene; sc.render.film_transparent = True
        for p_, e, s, c in (((-0.7, 0.9, 0.8), 7.5, 0.5, (1, 0.96, 0.9)), ((0.9, 0.5, 0.6), 3, 0.6, (0.85, 0.92, 1)), ((0.2, 0.8, -0.9), 5, 0.4, (1, 1, 1))):
            l = bpy.data.lights.new('L', 'AREA'); l.energy, l.size, l.color = e, s, c; ob = bpy.data.objects.new('L', l); ob.location = spot(p_[0], p_[2], p_[1]); sc.collection.objects.link(ob); ob.rotation_euler = (Vector((0, 0, up)) - ob.location).to_track_quat('-Z', 'Y').to_euler()
        path = os.path.join(WORK, 'photos', name + '.png'); high = 0.48 if name in ('Soda', 'Mac') else 0.86
        kit.render(path, look.camera((0, up + 1.3 * math.sin(high), 1.3 * math.cos(high)), (0, up, 0), fov, (510, 510)), (510, 510), 32, (0.55, 0.56, 0.6), -0.05)
        im.paste(before(24 + (i + 3) % 6, path).convert('RGB'), (i % 3 * 340, i // 3 * 340))
    bpy.context.scene.render.film_transparent = False
    im.save(os.path.join(OUT, 'Snacks.png'), optimize=True)


# ---------------------------------------------------------------- what's printed

def before(i, path):
    """A photo in front of a colour of its own, with a burst or a gradient as they had them."""
    from PIL import Image, ImageFilter
    from textures import hexed
    backs = ['#f2c53a', '#3fb8c4', '#ef6a8e', '#9ccf4e', '#f39a4a', '#8f7be0']
    n = 680; c = np.array(hexed(backs[(i * 5 + i // 6) % 6]), float); x, y = np.meshgrid(np.linspace(-1, 1, n), np.linspace(-1, 1, n)); far, a = np.hypot(x, y - 0.25), np.arctan2(y - 0.25, x); burst = (np.sin(a * 14) > 0) * 0.10 if i % 3 == 0 else ((np.hypot((x * 17) % 1 - 0.5, (y * 17) % 1 - 0.5) < 0.42 * np.clip(0.2 + y * 0.6, 0, 0.9)) * 0.13 if i % 3 == 1 else 0 * x)
    k = np.clip(1.22 - 0.36 * far + burst, 0, 1.5)[..., None]; bg = Image.fromarray(np.clip(c * k + 34 * (k - 0.6), 0, 255).astype(np.uint8)).convert('RGBA')
    if os.path.exists(path):
        p = Image.open(path).convert('RGBA').resize((n, n), Image.LANCZOS); shadow = Image.new('RGBA', (n, n)); shadow.putalpha(p.getchannel('A').filter(ImageFilter.GaussianBlur(14)).point(lambda v: int(v * 0.35))); bg.alpha_composite(shadow, (14, 16)); bg.alpha_composite(p)
    return bg.resize((340, 340), Image.LANCZOS)


def sheet():
    from PIL import Image, ImageDraw, ImageFilter
    from textures import BIG, PLAIN, FONT, fit, hexed, noise
    import random
    r = random.Random(5); im = Image.new('RGBA', (SHEET, SHEET), hexed('#efe6d0') + (255,)); photo = {}
    ink, green, pale = (34, 46, 38), (46, 92, 62), (222, 232, 208)
    def put(name, made): _, x, y, w, h = CELL[name]; im.paste(made.resize((w, h), Image.LANCZOS) if made.size != (w, h) else made, (x, y))
    for i in range(min(PRINTED, len(PLACES))): photo[i] = before(i, os.path.join(WORK, 'photos', '%d.png' % i)); put('Photo%d' % i, photo[i])
    # Bills: a kid's idea of them, but a good one.
    def engraved(w, h, seed):
        """Fine wavy lines, as on real ones."""
        x, y = np.meshgrid(np.arange(w), np.arange(h)); return 0.5 + 0.25 * np.sin((y + 9 * np.sin(x / 23 + seed)) * 1.15) + 0.25 * np.sin((x + 8 * np.sin(y / 17 + seed)) * 0.95)
    def bust(d, x, y, k, who, c, light):
        s = lambda *q: tuple(v * k + (x if i % 2 == 0 else y) for i, v in enumerate(q)); shade_ = tuple(int(a * 0.55 + b * 0.45) for a, b in zip(c, light))
        d.pieslice(s(-58, 34, 58, 170), 180, 360, fill=c); d.polygon(s(-18, 36, 18, 36, 8, 66, -8, 66), fill=light)  # a coat, and a shirt
        d.ellipse(s(-46, -62, 46, 44), fill=shade_ if who != 1 else c)  # the wig
        if who in (0, 3): [d.ellipse(s(sx * 40 - 13, y0, sx * 40 + 13, y0 + 26), fill=shade_, outline=c, width=max(1, int(2 * k))) for sx in (-1, 1) for y0 in (-22, 0, 20)]
        if who == 2: d.rounded_rectangle(s(-34, -104, 34, -44), 6 * k, fill=c); d.rectangle(s(-54, -52, 54, -42), fill=c)
        d.ellipse(s(-31, -44, 31, 42), fill=light, outline=c, width=max(1, int(2 * k)))
        for sx in (-1, 1): d.ellipse(s(sx * 12 - 4, -10, sx * 12 + 4, -1), fill=c); d.line(s(sx * 5, -17, sx * 20, -20), fill=c, width=max(1, int(3 * k)))
        d.line(s(0, -4, -4, 12, 3, 13), fill=c, width=max(1, int(2.5 * k))); d.arc(s(-13, 10, 13, 28), 20, 160, fill=c, width=max(1, int(3 * k)))
        if who == 2: d.chord(s(-31, 0, 31, 56), 10, 170, fill=c); d.arc(s(-12, 14, 12, 28), 10, 170, fill=light, width=max(1, int(2 * k)))
        if who == 1: d.ellipse(s(-23, -17, -2, 5), outline=c, width=max(1, int(3 * k))); d.ellipse(s(2, -17, 23, 5), outline=c, width=max(1, int(3 * k)))
    for i, (worth, word) in enumerate(((20, 'TWENTY'), (10, 'TEN'), (5, 'FIVE'), (1, 'ONE'))):
        w, h = 1024, 436; base_ = np.array(pale, float) * (0.93 + 0.10 * noise(w, h, 5 + i, 4, False))[..., None]; lines = engraved(w, h, i)[..., None]
        x, y = np.meshgrid(np.linspace(-1, 1, w), np.linspace(-1, 1, h)); field = np.clip(1.4 - np.maximum(np.abs(x) * 1.32, np.abs(y) * 1.5) , 0, 0.55)[..., None]
        note = Image.fromarray(np.clip(base_ - lines * field * 58 * np.array((1.0, 0.62, 0.9)), 0, 255).astype(np.uint8)).convert('RGBA'); d = ImageDraw.Draw(note)
        d.rectangle((16, 16, w - 17, h - 17), outline=ink, width=3); d.rounded_rectangle((28, 28, w - 29, h - 29), 26, outline=green, width=13); d.rounded_rectangle((44, 44, w - 45, h - 45), 18, outline=ink, width=3)
        d.ellipse((w / 2 - 142, 42, w / 2 + 142, h - 42), fill=pale, outline=ink, width=7); d.ellipse((w / 2 - 130, 54, w / 2 + 130, h - 54), outline=green, width=3)
        mask = Image.new('L', (w, h)); ImageDraw.Draw(mask).ellipse((w / 2 - 128, 56, w / 2 + 128, h - 56), fill=255); face = Image.new('RGBA', (w, h), pale + (255,)); bust(ImageDraw.Draw(face), w / 2, h / 2 + 24, 1.42, i, ink, (214, 222, 200)); face = Image.fromarray((np.asarray(face.convert('RGB'), float) * (0.90 + 0.13 * engraved(w, h, 9)[..., None])).clip(0, 255).astype(np.uint8)); note.paste(face, (0, 0), mask)
        d.text((w / 2, 40), 'FEDERAL ALLOWANCE NOTE', font=PLAIN(27), fill=ink, anchor='mt', stroke_width=7, stroke_fill=pale)
        for x_, y_, a_ in ((62, 58, 'lt'), (w - 62, 58, 'rt'), (62, h - 58, 'lb'), (w - 62, h - 58, 'rb')): d.text((x_, y_), str(worth), font=BIG(84), fill=ink, anchor=a_, stroke_width=5, stroke_fill=pale)
        d.text((w / 2, h - 46), word + (' DOLLARS' if worth > 1 else ' DOLLAR'), font=fit(BIG, word + ' DOLLARS', 400, 42), fill=ink, anchor='mb', stroke_width=7, stroke_fill=pale)
        for x_, c in ((226, (38, 96, 62)), (w - 226, (28, 40, 34))):  # the seals
            for k in range(28): a = k * math.tau / 28; d.ellipse((x_ + 56 * math.cos(a) - 8, h / 2 + 56 * math.sin(a) - 8, x_ + 56 * math.cos(a) + 8, h / 2 + 56 * math.sin(a) + 8), fill=c)
            d.ellipse((x_ - 54, h / 2 - 54, x_ + 54, h / 2 + 54), fill=c, outline=pale, width=4); d.text((x_, h / 2), '1v1' if x_ < w / 2 else '$', font=BIG(38 if x_ < w / 2 else 66), fill=pale, anchor='mm')
        for x_, y_ in ((262, h - 74), (w - 268, 92)): d.text((x_, y_), 'A 1996%04d K' % r.randrange(9999), font=PLAIN(25), fill=(38, 96, 62), anchor='mm')
        put('Bill%d' % worth, note.convert('RGBA'))
    # Coins: holes round them, as the game draws them flat.
    for i, (worth, c, name) in enumerate(((25, '#c2c6cc', 'QUARTER'), (10, '#ccd0d6', 'DIME'), (5, '#b4b7bd', 'NICKEL'), (1, '#c27a45', 'ONE CENT'))):
        n = 512; tone = np.array(hexed(c), float); x, y = np.meshgrid(np.linspace(-1, 1, n), np.linspace(-1, 1, n)); far = np.hypot(x, y); lit = 0.92 + 0.24 * (-x - y) * 0.7 + (np.abs(far - 0.90) < 0.05) * 0.16 * np.sign(-x - y) - (far > 0.955) * 0.25
        coin = Image.fromarray(np.clip(tone * lit[..., None] + 40 * np.exp(-((x + y + 0.55) / 0.16) ** 2)[..., None], 0, 255).astype(np.uint8)).convert('RGBA'); d = ImageDraw.Draw(coin); dark, light = tuple(int(v * 0.50) for v in tone), tuple(int(min(255, v * 1.10)) for v in tone)
        bust(d, n / 2 + (0 if i % 2 else 6), n / 2 - 10, 1.75, i, dark, light); d.text((n / 2, n - 66), str(worth) + '\u00a2', font=BIG(88), fill=dark, anchor='mb', stroke_width=8, stroke_fill=light)
        coin.putalpha(Image.fromarray(((far < 0.985) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1))); _, x0, y0, w, h = CELL['Coin%d' % worth]; im.paste(coin.resize((w, h), Image.LANCZOS), (x0, y0))
    # The open pages, as they lie on the table: small, so all of it large.
    red, blue = hexed('#c8322a'), hexed('#24508c')
    page = Image.new('RGBA', (1280, 880), (246, 239, 222, 255)); d = ImageDraw.Draw(page)
    for side, (title, first) in enumerate((('PANTS!', 0), ('WOW!', 12))):
        x0 = side * 640; d.rectangle((x0 + 28, 26, x0 + 612, 142), fill=red if side == 0 else blue); d.text((x0 + 320, 84), title, font=BIG(92), fill=(255, 240, 200), anchor='mm')
        for k in range(6 if side else 4):
            i = first + k; big = 268 if side == 0 else 178; per = 2 if side == 0 else 3; x, y = x0 + 34 + (k % per) * (big + (38 if side == 0 else 22)), 170 + (k // per) * (big + 74)
            if i in photo: page.paste(photo[i].resize((big, big), Image.LANCZOS), (x, y))
            d.rectangle((x, y, x + big, y + big), outline=(40, 34, 30), width=3); d.text((x + 4, y + big + 10), PLACES[i][2][:18] if PLACES else '', font=fit(PLAIN, PLACES[i][2][:18] if PLACES else '', big - 8, 27), fill=(40, 34, 30)); d.text((x + 4, y + big + 36), '$' + '%.2f' % (PRICES[i] / 100), font=BIG(27), fill=red)
    d.ellipse((30, 158, 318, 520), outline=(220, 40, 40), width=9); d.arc((22, 150, 330, 530), 200, 520, fill=(220, 40, 40), width=6)  # somebody has made up their mind
    d.text((950, 760), 'CALL NOW!  OR MAIL THE FORM', font=PLAIN(34), fill=blue, anchor='mm'); d.text((950, 812), 'allow 2 to 5 weeks for delivery', font=PLAIN(28), fill=(80, 70, 60), anchor='mm')
    g = np.asarray(page.convert('RGB'), float); x = np.abs(np.linspace(-1, 1, 1280)); g = g * (1 - 0.42 * np.exp(-(x / 0.045) ** 1.3))[None, :, None]; put('Spread', Image.fromarray(g.astype(np.uint8)).convert('RGBA'))
    # The shoebox: marker on tape.
    s = Image.new('RGBA', (1024, 384), hexed('#efe4c4') + (255,)); d = ImageDraw.Draw(s); d.text((512, 128), 'LIFE SAVINGS', font=fit(BIG, 'LIFE SAVINGS', 930, 130), fill=(28, 28, 34), anchor='mm'); d.text((512, 262), 'KEEP OUT!!  (this means you)', font=fit(PLAIN, 'KEEP OUT!!  (this means you)', 860, 70), fill=red, anchor='mm')
    d.line([(60, 318), (330, 326), (640, 316), (964, 324)], fill=(28, 28, 34), width=9); s = s.rotate(0); put('Savings', s)
    # The parcel's label.
    s = Image.new('RGBA', (768, 480), (250, 247, 238, 255)); d = ImageDraw.Draw(s); d.rectangle((0, 0, 768, 104), fill=red); d.text((384, 52), 'MAIL-O-RAMA', font=BIG(74), fill=(255, 240, 200), anchor='mm')
    d.text((40, 134), 'TO:', font=PLAIN(40), fill=(60, 60, 66)); d.text((128, 126), 'THE KID ON', font=BIG(52), fill=(28, 28, 34)); d.text((128, 192), 'THE CARPET', font=BIG(52), fill=(28, 28, 34)); x = 44
    while x < 440: w = r.choice((3, 5, 8, 11)); d.rectangle((x, 300, x + w, 412), fill=(24, 24, 28)); x += w + r.choice((4, 6, 9))
    d.text((44, 424), '1996  0451  2000', font=PLAIN(32), fill=(24, 24, 28)); st = Image.new('RGBA', (300, 130)); q = ImageDraw.Draw(st); q.rounded_rectangle((6, 6, 294, 124), 14, outline=red + (255,), width=9); q.text((150, 64), 'WOW\nINSIDE', font=BIG(42), fill=red + (255,), anchor='mm', align='center', spacing=2); st = st.rotate(12, expand=True, resample=Image.BICUBIC); s.alpha_composite(st, (446, 280)); put('Address', s)
    # The envelope, addressed by hand.
    s = Image.new('RGBA', (896, 512), hexed('#f6efdc') + (255,)); d = ImageDraw.Draw(s)
    for k in range(-2, 30):  # airmail, for no reason
        for y0, y1 in ((0, 26), (486, 512)): d.polygon([(k * 44 + 20, y0), (k * 44 + 42, y0), (k * 44 + 22, y1), (k * 44, y1)], fill=red if k % 2 else blue)
    d.text((250, 206), 'MAIL-O-RAMA', font=BIG(66), fill=(30, 34, 90)); d.text((250, 290), 'Dept. of Pants', font=PLAIN(56), fill=(30, 34, 90)); d.text((250, 360), 'P.O. Box 1996', font=PLAIN(56), fill=(30, 34, 90)); d.text((40, 52), 'from: me', font=PLAIN(42), fill=(30, 34, 90))
    d.rectangle((716, 46, 852, 204), fill=(255, 255, 255)); d.rectangle((728, 58, 840, 192), fill=hexed('#2a9aa8')); d.ellipse((744, 78, 824, 158), fill=hexed('#f2c53a')); d.text((784, 118), '1', font=BIG(60), fill=(255, 255, 255), anchor='mm'); d.text((784, 178), '32\u00a2', font=PLAIN(26), fill=(255, 255, 255), anchor='mm')
    for k in range(8): d.ellipse((716 + k * 19.4 - 5, 41, 716 + k * 19.4 + 5, 51), fill=hexed('#f6efdc')); d.ellipse((716 + k * 19.4 - 5, 199, 716 + k * 19.4 + 5, 209), fill=hexed('#f6efdc'))
    put('Envelope', s)
    # The cover, for the README and whoever closes it.
    s = Image.new('RGBA', (750, 1020), hexed('#f2c53a') + (255,)); d = ImageDraw.Draw(s); [d.pieslice((-600, -320, 1350, 1630), k * 20, k * 20 + 10, fill=hexed('#f5d262')) for k in range(18)]; d.text((375, 104), 'MAIL-O-', font=fit(BIG, 'MAIL-O-', 650, 148), fill=red, anchor='mm', stroke_width=8, stroke_fill=(255, 250, 235)); d.text((375, 246), 'RAMA', font=BIG(168), fill=red, anchor='mm', stroke_width=8, stroke_fill=(255, 250, 235))
    p = Image.open(os.path.join(WORK, 'photos', '0.png')).convert('RGBA').resize((680, 680), Image.LANCZOS) if os.path.exists(os.path.join(WORK, 'photos', '0.png')) else Image.new('RGBA', (2, 2)); s.alpha_composite(p, (35, 330)); d.rectangle((0, 918, 750, 1020), fill=blue); d.text((375, 968), 'EVERYTHING YOU NEED. ALLEGEDLY.', font=fit(PLAIN, 'EVERYTHING YOU NEED. ALLEGEDLY.', 690, 60), fill=(255, 240, 200), anchor='mm'); put('Cover', s)
    # A rubber stamp for what's theirs already: only ink, the rest is a hole.
    s = Image.new('RGBA', (512, 512), red + (0,)); d = ImageDraw.Draw(s); d.ellipse((16, 16, 496, 496), outline=red + (255,), width=22); d.ellipse((52, 52, 460, 460), outline=red + (255,), width=8); d.rectangle((0, 190, 512, 322), fill=red + (0,)); d.rectangle((6, 196, 506, 208), fill=red + (255,)); d.rectangle((6, 304, 506, 316), fill=red + (255,)); d.text((256, 256), 'YOURS', font=fit(BIG, 'YOURS', 440, 110), fill=red + (255,), anchor='mm')
    a = np.asarray(s).copy(); worn = noise(512, 512, 44, 4); a[..., 3] = np.where(worn > 0.86, a[..., 3] * 0.35, a[..., 3]); _, x0, y0, w, h = CELL['Stamp']; im.paste(Image.fromarray(a).resize((w, h), Image.LANCZOS), (x0, y0))
    # And a ring in red marker, for what's on the order: nearly twice round, by hand.
    s = Image.new('RGBA', (768, 460), red + (0,)); d = ImageDraw.Draw(s); w_ = lambda t: 13 + 6 * math.sin(t * 2.1 + 1)
    for k in range(900): t = k / 900 * math.tau * 1.12 - 2.4; q = 0.90 + 0.05 * math.sin(t * 0.7) + 0.02 * k / 900; x, y, g = 384 + 340 * q * math.cos(t), 230 + 192 * q * math.sin(t + 0.12), w_(t); d.ellipse((x - g, y - g, x + g, y + g), fill=red + (255,))
    _, x0, y0, w, h = CELL['Mark']; im.paste(s.resize((w, h), Image.LANCZOS), (x0, y0))
    im.save(os.path.join(OUT, 'Shop.png'), optimize=True); print('Shop.png', os.path.getsize(os.path.join(OUT, 'Shop.png')) >> 10, 'KB')


PRICES = [p[3] for p in PLACES] if PLACES and len(PLACES[0]) > 3 else [0] * 24
PLACES = [p[:3] for p in PLACES]
if __name__ == '__main__':
    if sys.argv[1:2] == ['photos']: photos([int(a) for a in sys.argv[2:]])
    if sys.argv[1:2] == ['sheet']: sheet()
    if sys.argv[1:2] == ['bling']: bling()
    if sys.argv[1:2] == ['snacks']: snacks()
