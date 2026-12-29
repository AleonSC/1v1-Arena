"""Pictures of one room, into work/: python3 shots.py kitchen [scale] [over|close|new|plan ...]

over: all of it, the way the game's camera looks. close: as you see it while you play. new: what this room has that the living room hasn't. plan: from straight above."""
import time
from rooms import *

OVER = (0, -.50, 3.2)
CLOSE = {'kitchen': (-.12, -.50, 1.55), 'bathroom': (-.05, -.42, 1.55), 'bedroom': (-.12, -.45, 1.55), 'sandbox': (-.10, -.50, 1.55)}
NEW = {'kitchen': ((-.14, .20, -1.42), (.03, .17, -.45), 50), 'bathroom': ((-.80, .24, -1.35), (.05, .06, .05), 50), 'bedroom': ((.20, .17, -1.32), (.40, .07, -.45), 50), 'sandbox': ((-.80, .30, -1.62), (.18, .20, -.35), 50)}
BATTLE = {'kitchen': 'kitchen-dry', 'bathroom': 'bathroom-wet', 'bedroom': 'bedroom-dry', 'sandbox': 'sandbox-dry'}


def shoot(name, view, k):
    t = time.time(); d = json.load(open(os.path.join(WORK, BATTLE[name] + '.json'))); new = view == 'new'; st, world = ALL[name](d, new or name == 'bathroom')
    skip = lambda x, z: False
    if name == 'bedroom': s0 = .262 if new else .955; way = [rail(s)[:2] for s in np.linspace(s0 - .21, s0 + .05, 26)]; skip = lambda x, z: min(math.hypot(x - a, z - b) for a, b in way) < .10  # they'd be under the train
    if view == 'plan': d = dict(d, men=[])
    st.battle(d, skip); st.done()
    if view == 'plan': cam, size, n = camera((0, 6, -.42), (0, 0, -.42), 0, 4.3), (1024, 832), 32
    elif view == 'over': cam, size, n = game_eye(*OVER), (1536, 864), 48
    elif view == 'close': cam, size, n = game_eye(*CLOSE[name]), (960, 540), 48
    else: cam, size, n = camera(*NEW[name]), (960, 540), 56
    if new: cam.data.dof.use_dof = True; cam.data.dof.focus_distance = .85; cam.data.dof.aperture_fstop = 16
    sc = bpy.context.scene; sc.render.threads_mode = 'FIXED'; sc.render.threads = int(os.environ.get('THREADS', 4)); sc.cycles.transparent_max_bounces = 24; sc.cycles.sample_clamp_indirect = 4
    kit.render(os.path.join(WORK, f'{name}-{view}.png'), cam, tuple(int(s * k) for s in size), max(8, int(n * min(1, k * 1.2))), world, .7); print(f'{name} {view} {time.time() - t:.0f} s', flush=True)


if __name__ == '__main__':
    a = sys.argv[2:]; k = float(a.pop(0)) if a and a[0].replace('.', '').isdigit() else 1.0
    for v in a or ('over', 'close', 'new', 'plan'): shoot(sys.argv[1], v, k)
