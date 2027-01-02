"""Takes every picture of You Watch It. python3 render.py 0|1 room|it|down|grab [which, with commas] [samples] [size]
0 is how player 1 sees it (their own hands red, their rival blue), 1 how player 2 does. Into $WATCH_WORK/0 and /1; pack.py makes Resources/YouWatchIt of them.
Your head only ever turns, and the dummy only ever stands still while you look. So everything you can see is a picture already: one of the whole
room all round you, and a piece of it for each place it can stand, and for whatever your rival is doing. Needs: pip install bpy numpy scipy pillow
OpenEXR scikit-image, and MODEL_STORAGE, where the Model-Storage repository is."""
import sys, os, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), 'source'))
import looks
from looks import *
SEAT = int(sys.argv[1]) if len(sys.argv) > 1 else 0; DIR = os.path.join(OUT, str(SEAT)); os.makedirs(DIR, exist_ok=True)
W, H, LON, LAT = 4096, 2560, 60, (-47, 28)  # the picture of the room: 34 dots a degree
MINE = (dict(sleeve='#d8392f', cuff='#ab2a22', inside='#6a1a15', grip='#2b62c4'), dict(sleeve='#2f78d6', cuff='#2561b4', inside='#173f78', grip='#b3282c'))[SEAT]
THEM = dict(RIVAL_, coat=('#2f6fd6', '#d83a34')[SEAT]); HERS = (-1.70, 5.2, 0)  # your rival, and where they stand
swap = lambda c: np.stack([c[:, 2], .45 * c[:, 0] + .55 * c[:, 1], c[:, 0]], 1) if SEAT == 0 else c  # what's red at your rival's table is blue if they are
S0 = dict(hip=(0, .02, .98), waist=(0, .0, 1.14), chest=(0, -.02, 1.36), neck=(0, -.03, 1.54), sr=(-.185, -.03, 1.46), sl=(.180, -.03, 1.46))
hang = dict(er=(-.235, -.01, 1.20), wr=(-.235, -.10, .965), rout=(.05, -.25, -1), rback=(-1, -.2, 0), el=(.235, -.01, 1.20), wl=(.235, -.10, .965), lout=(-.05, -.25, -1), lback=(1, -.2, 0), curl=(LOOSE, LOOSE))
R_ = dict(er=LUNGE['er'], wr=LUNGE['wr'], rout=LUNGE['rout'], rback=LUNGE['rback']); L_ = dict(el=LUNGE['el'], wl=LUNGE['wl'], lout=LUNGE['lout'], lback=LUNGE['lback'])
up = lambda x, z: (x, -.075, z)
POSE = {
    'still': {**S0, **hang, 'head': (up(0, 1.72), 2, 0, 0)},
    'tilt': {**S0, **hang, 'head': (up(.01, 1.715), 0, -24, 4)},
    'point': {**S0, **hang, **{k: R_[k] for k in R_}, 'er': (-.23, -.28, 1.43), 'wr': (-.16, -.52, 1.47), 'rout': (.12, -1, .05), 'rback': (0, .1, 1), 'head': (up(0, 1.715), 6, 8, 0), 'curl': (((.8, .9, .6), (.8, .9, .6), (.8, .9, .6), (.03, .04, .03)), LOOSE)},
    'wave': {**S0, **hang, 'el': (.345, -.06, 1.34), 'wl': (.365, -.17, 1.575), 'lout': (.10, -.25, 1), 'lback': (.15, 1, .2), 'head': (up(.0, 1.715), 0, -14, 0), 'curl': (LOOSE, OPEN)},
    'hush': {**S0, **hang, 'er': (-.27, -.20, 1.30), 'wr': (-.085, -.275, 1.52), 'rout': (.42, -.05, 1), 'rback': (-.6, -.6, .2), 'head': (up(.0, 1.715), 8, 6, 0), 'curl': (((.8, .9, .6), (.8, .9, .6), (.75, .9, .6), (.04, .06, .04)), LOOSE)},
    'reach': {**S0, **hang, **R_, 'chest': (-.01, -.05, 1.36), 'neck': (-.01, -.08, 1.53), 'sr': LUNGE['sr'], 'head': ((-.01, -.13, 1.70), 10, 12, 4), 'curl': (OPEN, LOOSE)},
    'lunge': {},
    'over': {**LUNGE, 'head': ((-.02, -.24, 1.67), 26, 10, 0), 'neck': (-.01, -.15, 1.52), 'er': (-.30, -.36, 1.33), 'wr': (-.235, -.60, 1.300), 'rout': (.10, -.95, -.10), 'rback': (-.1, .1, 1), 'el': (.33, -.30, 1.33), 'wl': (.265, -.58, 1.310), 'lout': (-.10, -.95, -.12), 'lback': (.1, .1, 1)},
    'grab': {**LUNGE, 'head': ((-.02, -.19, 1.69), 20, -12, 0), 'er': (-.27, -.34, 1.40), 'wr': (-.16, -.60, 1.40), 'rout': (.12, -.95, .10), 'el': (.28, -.32, 1.40), 'wl': (.17, -.59, 1.42), 'lout': (-.12, -.95, .12), 'lback': (.1, .3, .9)},
}
# the way it goes, from your table to your rival's; steps of 20 cm
PATH = [(.16, 1.24), (.37, 1.95), (.55, 2.75), (.25, 3.45), (-.55, 3.86), (-.92, 3.98)]; FAR = 20
def way(i):
    p = np.array(PATH); s = np.r_[0, np.cumsum(np.hypot(*np.diff(p, axis=0).T))]; u = i / FAR * s[-1]; return np.interp(u, s, p[:, 0]), np.interp(u, s, p[:, 1])
SHOW = {0: ['over', 'grab', 'lunge', 'reach', 'lunge', 'hush', 'reach', 'wave', 'tilt', 'point', 'still', 'wave', 'tilt', 'still', 'tilt', 'still', 'hush', 'still', 'tilt'],
        1: ['tilt', 'still', 'hush', 'still', 'tilt', 'wave', 'still', 'tilt', 'still', 'tilt', 'still', 'point', 'tilt', 'reach', 'reach', 'lunge', 'reach', 'lunge', 'grab']}  # for places 1 to 19, after you and after your rival


def scene(you=True, rival='pick0'):
    """looks.tailor(), but without it, and without taking a picture."""
    keep = (looks.camera, S.render, Room.spots, Room.__init__, Room.get, looks.dummy, looks.kept, looks.chest); made = []; init, get, old, box = Room.__init__, Room.get, looks.kept, looks.chest
    def quiet(s, it, hands, **k): init(s, None, hands if you else None, rival=None, **k); made.append(s)
    looks.camera = S.render = Room.spots = lambda *a, **k: None; Room.__init__ = quiet; looks.dummy = lambda: None
    Room.get = lambda s, name, *a, **k: get(s, name, *a, **({**k, 'paint': swap} if name == 'lamp_desk' else k)); looks.chest = lambda c, *a, **k: box({'#6d2a24': ('#274a80', c)[SEAT]}.get(c, c), *a, **k)
    looks.kept = lambda f, *a, **k: None if f is looks.dummy else old(f, *a, **({**k, **MINE} if f is looks.yours else k))
    try: looks.tailor(0, 0)
    finally: looks.camera, S.render, Room.spots, Room.__init__, Room.get, looks.dummy, looks.kept, looks.chest = keep
    R = made[0]
    for o in list(bpy.context.scene.objects):
        if o.name.split('.')[0] == 'scratch': bpy.data.objects.remove(o)
    if rival == 'gone': ghost(R)
    elif rival and rival != 'out': R.add(human(THEM, rival), move(*HERS) @ rot('z', 16) @ size(1.03), 'rival')
    return R


def ghost(R):
    """What's left of your rival: one more dummy under a sheet, with headphones on."""
    c = Clay((-.34, -.34, 0), (.34, .34, 1.78), .012); c.cone((-.14, 0, 1.36), (.14, 0, 1.36), .10, .10, 0); c.egg((0, -.02, 1.60), (.085, .10, .12), .10); c.cone((0, 0, 1.2), (0, 0, .05), .17, .25, .15); M = move(*HERS) @ rot('z', 16)
    R.add(c.skin('#d9d4c4', (.95, 0, 0, 0), lambda p: (.018 * np.sin(np.arctan2(p[:, 1], p[:, 0]) * 9 + 3 + p[:, 2] * 2) + .010 * np.sin(np.arctan2(p[:, 1], p[:, 0]) * 21 + 9)) * np.clip((1.36 - p[:, 2]) * 2.2, .10, 1)), M, 'ghost')
    R.add(join([tube([(.125 * math.cos(a), -.02, 1.60 + .155 * math.sin(a)) for a in np.linspace(-.05, math.pi + .05, 15)], [.011] * 15, '#f4f4f4', 8, 2, (.4, 0, 0, 0))] + [ball((k * .122, -.02, 1.585), (.026, .046, .052), '#f4f4f4', (.4, 0, 0, 0), 16) for k in (-1, 1)]), M, 'ghost')


def eye():
    """All round, from where your head is."""
    sc = bpy.context.scene; cd = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', cd); sc.collection.objects.link(o); sc.camera = o; o.location = EYE; o.rotation_euler = (math.pi / 2, 0, 0); cd.type = 'PANO'; p = cd if hasattr(cd, 'panorama_type') else cd.cycles
    p.panorama_type = 'EQUIRECTANGULAR'; p.longitude_min, p.longitude_max = [math.radians(q) for q in (-LON, LON)]; p.latitude_min, p.latitude_max = [math.radians(q) for q in LAT]; sc.render.resolution_x, sc.render.resolution_y = W, H


def shoot(name, n, box=None, k=1):
    """box: left, top, right and bottom on the picture of the room. It has who's who in it too: 1 is the dummy."""
    s = setup(k, n); r = s.render; r.use_persistent_data = True; r.use_border = r.use_crop_to_border = box is not None; s.view_layers[0].use_pass_object_index = True
    for o in s.objects: o.pass_index = o.name.split('.')[0] == 'it'
    if box: r.border_min_x, r.border_max_x = (box[0] + .25) / W, (box[2] + .25) / W; r.border_min_y, r.border_max_y = (H - box[3] + .25) / H, (H - box[1] + .25) / H; json.dump(box, open(os.path.join(DIR, name + '.json'), 'w'))
    f = r.image_settings; f.media_type = 'MULTI_LAYER_IMAGE'; f.file_format = 'OPEN_EXR_MULTILAYER'; f.color_depth = '16'; r.filepath = os.path.join(DIR, name + '.exr'); t = time.time(); bpy.ops.render.render(write_still=True); print(SEAT, name, round(time.time() - t), 's', flush=True)


def seen(P):
    """Where points are on the picture of the room."""
    d = np.asarray(P, float) - np.array(EYE); lon = np.degrees(np.arctan2(d[:, 0], d[:, 1])); lat = np.degrees(np.arctan2(d[:, 2], np.hypot(d[:, 0], d[:, 1]))); return (lon + LON) / (2 * LON) * W, (LAT[1] - lat) / (LAT[1] - LAT[0]) * H


# the pick, going round the keyhole: twelve pictures of it
KEYS = np.array([(0, 0, 0), (1.5, 0, -1), (2.6, 2, -1.3), (2, 4.4, 0), (0, 3.2, 1.3), (-1.3, .8, 1)], float); TURNS = 12
def work(i): u = i / TURNS * 6; a = int(u); t = u - a; p = [KEYS[(a + d) % 6] for d in (-1, 0, 1, 2)]; return tuple(round(float(q), 3) for q in .5 * (2 * p[1] + (p[2] - p[0]) * t + (2 * p[0] - 5 * p[1] + 4 * p[2] - p[3]) * t * t + (3 * p[1] - p[0] - 3 * p[2] + p[3]) * t ** 3))
facing = lambda x, y, g: move(x, y, 0) @ rot('z', math.degrees(math.atan2(g[0] - x, -(g[1] - y))))
def down(which, n, k=1):
    """Your head down at the lock: the hand at work (w), the lock opening (o), and somebody standing over you, so many steps away (n)."""
    for q in which:
        c, i = q[0], int(q[1:]); R = scene(you=False); R.add(kept(yours, turn=work(i) if c == 'w' else (0, 0, 0) if c == 'n' else tuple(round(v * i / 2, 3) for v in (-14, -12, 6)), opened=(.5, .75, 1.)[i] if c == 'o' else 0., **MINE), None, 'you')
        if c == 'n': x, y = way(i); R.add(kept(dummy, pose=POSE[SHOW[0][i - 1]]), facing(x, y, (0, .15)), 'it')
        S.camera((.0, .10, 1.655), (.004, .5, 1.352), 54); shoot('down-' + q, n, None, k)


def grab(which, n, k=1):
    """What you see last."""
    for q in which: t = int(q) / 7; R = scene(); R.add(kept(dummy, pose=POSE['grab']), move(.10 - .08 * t, 1.16 - .55 * t ** 1.3, -.02 - .07 * t) @ rot('z', -4 + 7 * t) @ move(0, 0, .9) @ rot('x', 4 + 6 * t) @ move(0, 0, -.9), 'it'); S.camera(EYE, (.03, 3, 1.50), 72, 2 - 5 * t); shoot('grab-' + q, n, None, k)


def stand(R, i, after, pose, name, n, k=1):
    """It, in its place, facing whoever it's after, and the part of the picture it changes."""
    x, y = way(i); M = np.array(facing(x, y, {0: (0, .15), 1: HERS, None: (.55, 6.35)}[after])); p = kept(dummy, pose=POSE[pose]); o = R.add(p, M, 'it'); P = (np.c_[p.v, np.ones(len(p.v))] @ M.T)[:, :3]; u, v = seen(P[P[:, 1] > .2])
    b = [max(0, int(u.min()) - 64) // 4 * 4, max(0, int(v.min()) - 64) // 4 * 4, min(W, int(u.max()) + 67) // 4 * 4, min(H, int(v.max()) + 103) // 4 * 4]; shoot(name, n, b, k); return o


RIVALBOX = [1164, 796, 1836, 1452]; RIVALS = ['pick1', 'pick2', 'lift', 'watch', 'gone', 'out']
def room(which, n, k=1):
    """Everything without it: your rival at work, looking up, a dummy themselves, or gone."""
    for q in which: scene(rival=q); eye(); shoot('room' if q == 'pick0' else q, n, None if q == 'pick0' else RIVALBOX, k)


def it(which, n, k=1):
    """2-3: third place from you, after your rival. 0-10 is how it starts, after nobody: it looks in the mirror."""
    R = scene(); eye(); old = None
    for q in which:
        t, i = [int(v) for v in q.split('-')]
        if old: bpy.data.objects.remove(old)
        old = stand(R, i, None if t == 0 else t - 1, 'still' if t == 0 else SHOW[t - 1][i - 1], f'it{t}-{i:02d}', n, k)


P_ = POSES['pick']; a_ = lambda u, v, w, q: arms((R3(('x', u), ('y', 42)), R3(('x', v), ('z', -26))), (R3(('x', w), ('y', -42)), R3(('x', q), ('z', 26))))
POSES.update({'pick0': P_, 'pick1': {**P_, **a_(-34, -60, -37, -53), 'Head': R3(('x', 35), ('z', 2))}, 'pick2': {**P_, **a_(-33, -57, -31, -63), 'Head': R3(('x', 33), ('z', -3))}, 'lift': {**P_, 'Head': R3(('x', 9), ('z', -10))}, 'watch': {**P_, 'Head': R3(('x', -14), ('z', -18))}})
ALL = {'room': ['pick0'] + RIVALS, 'down': [f'w{i}' for i in range(TURNS)] + ['o0', 'o1', 'o2', 'n1', 'n2', 'n3', 'n5'], 'grab': [str(i) for i in range(8)], 'it': ['0-10'] + [f'{t}-{i}' for t in (1, 2) for i in range(1, FAR)]}
if __name__ == '__main__': what = sys.argv[2]; globals()[what](sys.argv[3].split(',') if len(sys.argv) > 3 and sys.argv[3] else ALL[what], int(sys.argv[4]) if len(sys.argv) > 4 else 12, float(sys.argv[5]) if len(sys.argv) > 5 else 1)
