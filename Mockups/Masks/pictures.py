"""The pictures: ./run.sh, or python3 pictures.py heads [NAME...], sheet, room, moves or behind. Into pictures/, or OUT."""
from masks import *
import pickle, time, people, wear, look
from people import guest, row, LOOKS
from PIL import Image, ImageDraw, ImageFont

HERE_ = os.path.dirname(os.path.abspath(__file__)); TO = os.environ.get('OUT', os.path.join(HERE_, 'pictures')); FACE = ('Eyes', 'Brows', 'Scowl', 'Smile', 'Grin', 'Oh', 'Grit')


def ready(names=None):
    """The kids' own models, and the masks among the things to wear."""
    path = os.path.join(WORK, 'kids.pickle'); made = [os.path.getmtime(os.path.join(DEN, f)) for f in sorted(os.listdir(DEN)) if f.endswith('.py')]; kept = None
    if os.path.exists(path): kept = pickle.load(open(path, 'rb'))
    if not kept or kept[0] != made:  # they take a while, so they're kept
        kept = (made, [(type(m).__name__, m.name, m.bins, getattr(m, 'normals', {}), getattr(m, 'stiff', set()), getattr(m, 'calm', {})) for m in (kid.Kid(), wear.Wear(), kid.Pad())]); tmp = f'{path}.{os.getpid()}'; pickle.dump(kept, open(tmp, 'wb')); os.replace(tmp, path)
    got = []
    for kind, name, *rest in kept[1]:
        m = Skin(name) if kind == 'Skin' else Model(name); got.append(m)
        for k, v in zip(('bins', 'normals', 'stiff', 'calm'), rest): setattr(m, k, v)
    people.BODY, people.GOODS, people.PADS = got; people.GOODS.merge(Masks(names), Matrix.Identity(4))


plain_parts = people.parts
def parts(o):
    """The rule for the game: with a mask on, whatever else is on the head is left out."""
    want, it = plain_parts(o)
    if o.get('Mask'):
        want = {p: v for p, v in want.items() if v[0] != 'Head'}; skin_ = it['Skin']['paint']
        for p in ('', 'Bits'): want['Mask' + o['Mask'] + p] = ('Head', skin_, skin_)
    return want, it
people.parts = parts


def wearing(name, o, pose, at_=None):
    P = dict(people.POSES[pose]); P['angry'] = P.get('angry') and not name
    return guest(dict(o, Mask=name), P, at_, FACE if name else ())


CLOTHES = [dict(Top=3, Legs=1, Skin=1), dict(Top=4, Legs=0, Shoes=1, Skin=3), dict(Top=2, Legs=2, Skin=4), dict(Top=1, Legs=4, Shoes=1, Skin=0), dict(Top=8, Legs=6, Shoes=3, Skin=5), dict(Top=7, Legs=1, Skin=2), dict(Top=9, Legs=2, Shoes=2, Skin=0), dict(Top=0, Legs=3, Skin=1), dict(Top=11, Legs=0, Skin=3), dict(Top=14, Legs=7, Shoes=5, Skin=2), dict(Top=10, Legs=1, Shoes=4, Skin=4), dict(Top=13, Legs=2, Shoes=1, Skin=1)]


def shot(name, them, size, at_, to, fov, samples=48):
    """One render, as an image."""
    people.show('mask-' + name, them, size, at_, to, fov, samples); path = os.path.join(people.WORK, 'mask-' + name + '.png'); im = Image.open(path).convert('RGB'); im.load(); os.remove(path); return im


def letters(px): return ImageFont.truetype(next(p for p in ('/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', '/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf') if os.path.exists(p)), px)


def heads(size=(520, 560), names=None, turned=-24, samples=48):
    """A bust of each: {name: image}."""
    out = {}
    for i, n in enumerate(NAMES):
        if names and n not in names: continue
        out[n] = shot(n, [wearing(n, CLOTHES[i], 'stand', (0, 0, turned))], size, (0, 1.32, 2.6), (0, 1.085, 0), 15.5, samples)
    return out


def sheet(got, size=(520, 560)):
    """All of them with their names, four in a row."""
    w, h = size; im = Image.new('RGB', (w * 4, (h + 64) * 3), '#17181d'); d = ImageDraw.Draw(im)
    for i, n in enumerate(NAMES):
        x, y = i % 4 * w, i // 4 * (h + 64); im.paste(got[n], (x, y)); d.text((x + w / 2, y + h + 31), NAMES[n][0], font=letters(28), fill='#f2eee4', anchor='mm')
    return im


MOVES = [('Shark', 'cheer.0', 20), ('Telly', 'emote-dance.4', -15), ('Duck', 'walk.2', 40), ('Gorilla', 'emote-flex.6', 0), ('Alien', 'wave.2', -20), ('Horse', 'run.2', -60), ('Luchador', 'folded.4', 10)]
def moves(samples=48): return shot('moves', [wearing(n, CLOTHES[list(NAMES).index(n)], p, (x, 0, a)) for (n, p, a), (x, _, _) in zip(MOVES, row(7, 0.80))], (1900, 640), (0, 1.35, 5.4), (0, 0.80, 0), 20.5, samples)


def behind(samples=48): return shot('behind', [wearing(n, CLOTHES[list(NAMES).index(n)], p, (x, 0, a)) for n, p, a, (x, _, _) in zip(('Horse', 'Luchador', 'Bag', 'Frog', 'Burger', 'Pumpkin', 'Disco'), ('stand',) * 7, (125, 180, 150, 180, 160, 200, 180), row(7, 0.56))], (1900, 640), (0, 1.35, 4.6), (0, 1.02, 0), 15.5, samples)


def room_(samples=64):
    """At home, as the game shows them."""
    look.scene(True); look.light()
    for n, p, seat in (('Shark', 'play-couch.1', 4), ('Pumpkin', 'play-couch.0', 5), ('Gorilla', 'play-couch.2', 6), ('Telly', 'play-floor0.1', 0), ('Frog', 'play-floor2.0', 2)): wearing(n, CLOTHES[list(NAMES).index(n)], p, tuple(PLAN['seats'][seat][1:])).objects(parent=False)
    nt = bpy.data.materials['Print'].node_tree; find = lambda kind: next(n for n in nt.nodes if n.type == kind); nt.links.new(find('TEX_IMAGE').outputs['Alpha'], find('BSDF_PRINCIPLED').inputs['Alpha'])  # a print's holes are see-through
    path = os.path.join(WORK, 'mask-room.png'); size = (1600, 900); kit.render(path, look.camera((0.45, 1.30, 2.12), (0.55, 0.66, -1.0), 52, size), size, samples, (0.012, 0.013, 0.02), exposure=0.9); im = Image.open(path).convert('RGB'); im.load(); os.remove(path); return im


if __name__ == '__main__':
    what, more = sys.argv[1], sys.argv[2:]; os.makedirs(TO, exist_ok=True)
    if what == 'heads':  # some of them, or all; once every one is there, the sheet
        ready(more)
        for n, im in heads(names=more).items(): im.save(os.path.join(WORK, f'head-{n}.png'))
    if what == 'sheet': sheet({n: Image.open(os.path.join(WORK, f'head-{n}.png')) for n in NAMES}).save(os.path.join(TO, '1-masks.jpg'), quality=90)
    if what in ('room', 'moves', 'behind'):
        ready(); {'room': room_, 'moves': moves, 'behind': behind}[what](*map(int, more)).save(os.path.join(TO, {'room': '2-room', 'moves': '3-moves', 'behind': '4-behind'}[what] + '.jpg'), quality=90)
