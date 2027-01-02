"""The playable one's pictures. python play.py room|it|rival|down|grab [which] [samples]: renders into $WATCH_WORK/play, pack.py makes them into pictures.js.
Your head only ever turns, and the dummy only ever stands still while you look, so everything you can see is a picture: one of the whole room all round you, and one of each place it can stand."""
import time
import looks
from looks import *
from mathutils import Vector
DIR = os.path.join(OUT, 'play'); os.makedirs(DIR, exist_ok=True)
W, H, LON, LAT = 2880, 1800, 60, (-47, 28)  # the picture of the room: 24 dots a degree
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


def scene(you=True, rival='pick'):
    """looks.tailor(), but without it, and without taking a picture."""
    keep = (looks.camera, S.render, Room.spots, looks.dummy); looks.camera = lambda *a, **k: None; S.render = lambda *a, **k: None; Room.spots = lambda *a, **k: None; made = []
    init = Room.__init__
    def quiet(s, it, hands, **k): init(s, None, hands if you else None, rival=None, **k); made.append(s)
    Room.__init__ = quiet; looks.dummy = lambda: None; old = looks.kept; looks.kept = lambda f, *a, **k: None if f is looks.dummy else old(f, *a, **{**k, 'arms_': False} if f is looks.yours else k)
    try: looks.tailor(0, 0)
    finally: looks.camera, S.render, Room.spots, looks.dummy = keep; Room.__init__ = init; looks.kept = old
    R = made[0]
    for o in list(bpy.context.scene.objects):
        if o.name.split('.')[0] == 'scratch': bpy.data.objects.remove(o)
    if rival == 'gone': ghost(R)
    elif rival: R.add(human(RIVAL_, rival), move(-1.70, 5.2, 0) @ rot('z', 16) @ size(1.03), 'rival')
    return R


def ghost(R):
    """What's left of your rival: one more dummy under a sheet, with headphones on."""
    c = Clay((-.34, -.34, 0), (.34, .34, 1.78), .012); c.cone((-.14, 0, 1.36), (.14, 0, 1.36), .10, .10, 0); c.egg((0, -.02, 1.60), (.085, .10, .12), .10); c.cone((0, 0, 1.2), (0, 0, .05), .17, .25, .15); M = move(-1.70, 5.2, 0) @ rot('z', 16)
    R.add(c.skin('#d9d4c4', (.95, 0, 0, 0), lambda p: (.018 * np.sin(np.arctan2(p[:, 1], p[:, 0]) * 9 + 3 + p[:, 2] * 2) + .010 * np.sin(np.arctan2(p[:, 1], p[:, 0]) * 21 + 9)) * np.clip((1.36 - p[:, 2]) * 2.2, .10, 1)), M, 'ghost')
    R.add(join([tube([(.125 * math.cos(a), -.02, 1.60 + .155 * math.sin(a)) for a in np.linspace(-.05, math.pi + .05, 15)], [.011] * 15, '#f4f4f4', 8, 2, (.4, 0, 0, 0))] + [ball((k * .122, -.02, 1.585), (.026, .046, .052), '#f4f4f4', (.4, 0, 0, 0), 16) for k in (-1, 1)]), M, 'ghost')


def eye():
    """All round, from where your head is."""
    sc = bpy.context.scene; cd = bpy.data.cameras.new('c'); o = bpy.data.objects.new('c', cd); sc.collection.objects.link(o); sc.camera = o; o.location = EYE; o.rotation_euler = (math.pi / 2, 0, 0); cd.type = 'PANO'; p = cd if hasattr(cd, 'panorama_type') else cd.cycles
    p.panorama_type = 'EQUIRECTANGULAR'; p.longitude_min, p.longitude_max = [math.radians(q) for q in (-LON, LON)]; p.latitude_min, p.latitude_max = [math.radians(q) for q in LAT]; sc.render.resolution_x, sc.render.resolution_y = W, H


def shoot(name, n, box=None, k=1):
    """box: left, top, right and bottom on the picture of the room."""
    s = setup(k, n); s.render.use_persistent_data = True; r = s.render; r.use_border = r.use_crop_to_border = box is not None
    if box: r.border_min_x, r.border_max_x = (box[0] + .25) / W, (box[2] + .25) / W; r.border_min_y, r.border_max_y = (H - box[3] + .25) / H, (H - box[1] + .25) / H
    r.image_settings.file_format = 'OPEN_EXR'; r.image_settings.color_depth = '16'; r.filepath = os.path.join(DIR, name + '.exr'); t = time.time(); bpy.ops.render.render(write_still=True); print(name, round(time.time() - t), 's', flush=True)


def seen(P):
    """Where points are on the picture of the room."""
    d = np.asarray(P, float) - np.array(EYE); lon = np.degrees(np.arctan2(d[:, 0], d[:, 1])); lat = np.degrees(np.arctan2(d[:, 2], np.hypot(d[:, 0], d[:, 1]))); return (lon + LON) / (2 * LON) * W, (LAT[1] - lat) / (LAT[1] - LAT[0]) * H


WORK = [(0, 0, 0), (1.5, 0, -1), (2.6, 2, -1.3), (2, 4.4, 0), (0, 3.2, 1.3), (-1.3, .8, 1)]  # the pick, going round
def down(which, n, k=1):
    """Your head down at the lock: the hand at work, the lock open, and what it looks like down there with somebody standing over you."""
    def cam(): looks_camera((.0, .10, 1.655), (.004, .5, 1.352), 54)
    for q in which.split(','):
        R = scene(you=False); i = int(q[1:] or 0); R.add(kept(yours, turn=WORK[i] if q[0] == 'w' else (0, 0, 0) if q[0] == 'n' else (-14, -12, 6), opened=q[0] == 'o', arms_=False), None, 'you')
        if q[0] == 'n': x, y = way(i); R.add(kept(dummy, pose=POSE[SHOW[0][i - 1]]), move(x, y, 0) @ rot('z', math.degrees(math.atan2(-x, y - .15))), 'it')
        cam(); shoot('down-' + q, n, None, k)
def grab(which, n, k=1):
    """What you see last."""
    for q in which.split(','):
        t = int(q) / 5; R = scene(); R.add(kept(dummy, pose=POSE['grab']), move(.10 - .08 * t, 1.16 - .55 * t ** 1.3, -.02 - .07 * t) @ rot('z', -4 + 7 * t) @ move(0, 0, .9) @ rot('x', 4 + 6 * t) @ move(0, 0, -.9), 'it'); looks_camera(EYE, (.03, 3, 1.50), 72, 2 - 5 * t); shoot('grab-' + q, n, None, k)
looks_camera = S.camera


def stand(R, i, after, pose, name=None, n=0, k=1):
    """It, in its place, facing whoever it's after, and the part of the picture it changes."""
    x, y = way(i); g = {0: (0, .15), 1: (-1.70, 5.2), None: (.55, 6.35)}[after]; M = np.array(move(x, y, 0)) @ rot('z', math.degrees(math.atan2(g[0] - x, -(g[1] - y)))); p = kept(dummy, pose=POSE[pose]); o = R.add(p, M, 'it'); P = (np.c_[p.v, np.ones(len(p.v))] @ M.T)[:, :3]; u, v = seen(P[P[:, 1] > .2])
    b = [max(0, int(u.min()) - 46) // 2 * 2, max(0, int(v.min()) - 46) // 2 * 2, min(W, int(u.max()) + 46) // 2 * 2, min(H, int(v.max()) + 70) // 2 * 2]
    if name: json.dump(b, open(os.path.join(DIR, name + '.json'), 'w')); shoot(name, n, b, k)
    return o, b


RIVALBOX = (820, 560, 1290, 1020)
def main(what, which='', n=24, k=1):
    if what in ('down', 'grab'):
        globals()[what](which or ('w0,w1,w2,w3,w4,w5,o,n1,n2,n3,n5' if what == 'down' else '0,1,2,3,4,5'), n, k)
    if what == 'room':
        for q in (which or 'pick,watch,gone,out,start').split(','):
            R = scene(rival=None if q == 'out' else 'pick' if q == 'start' else q); eye()
            if q == 'start': stand(R, FAR // 2, None, 'still', 'start', n, k); continue  # at first it's after nobody, and looks in the mirror
            shoot('room' if q == 'pick' else q, n, None if q == 'pick' else RIVALBOX, k)
    if what == 'it':
        R = scene(); eye(); todo = [(t, i) for t in (0, 1) for i in range(1, FAR)] if not which else [tuple(int(q) for q in w.split('-')) for w in which.split(',')]; boxes = {}; old = None; rv = [o for o in bpy.context.scene.objects if o.name.split('.')[0] == 'rival'][0]; other = R.add(human(RIVAL_, 'watch'), move(-1.70, 5.2, 0) @ rot('z', 16) @ size(1.03), 'rival')
        for t, i in todo:
            if old: bpy.data.objects.remove(old)
            old, b = stand(R, i, t, SHOW[t][i - 1]); over = b[0] < RIVALBOX[2] - 60
            for s_ in ((0, 1) if over else (0,)): rv.hide_render = bool(s_); other.hide_render = not s_; name = f'it{t}-{i:02d}' + 'w' * s_; json.dump(b, open(os.path.join(DIR, name + '.json'), 'w')); os.path.exists(os.path.join(DIR, name + '.exr')) and not which or shoot(name, n, b, k)


POSES['watch'] = {**POSES['pick'], 'Head': R3(('x', -14), ('z', -18))}
if __name__ == '__main__': main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else '', int(sys.argv[3]) if len(sys.argv) > 3 else 24, float(sys.argv[4]) if len(sys.argv) > 4 else 1)
