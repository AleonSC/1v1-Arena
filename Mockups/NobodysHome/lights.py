"""python lights.py [size .5] [samples 24]: the whole game as a light display in somebody's front yard, all bulbs on wire."""
import sys, kit
from kit import *
from drawing import *
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
R = random.Random(8)
GLOW = dict(red='#ff1e12', orange='#ff6a0c', yellow='#ffb41a', green='#12e04a', lime='#8cff2a', blue='#1a5cff', sky='#35c4ff', purple='#9a3cff', pink='#ff4f9a', brown='#ff8420', black='#ffd9a0', grey='#cfe4ff', skin='#ffb070', tan='#ff8c3c', white='#fff0d8')
def make(c, f):
    n = Nodes(c + f)
    if f in ('lit', 'dim'): n.colour('#000000'); n.set(Emission_Color=(*lin(c), 1), Emission_Strength=2.4 if f == 'lit' else 1.0); return n.m
    if f == 'unlit': n.colour(n.mix(c, '#202028', .72)); n.set(Roughness=.15, Coat_Weight=.8); return n.m
    if f == 'snow': p = n.pos(local=False); g = n.noise(p, .55, 9, .62); n.colour('#e8eefb'); n.set(Roughness=.62, Specular_IOR_Level=.6, Subsurface_Weight=.15, Subsurface_Scale=.3); n.bump(g, .8, .5); return n.m
    n.colour(c); n.set(Roughness=.8); return n.m
kit.make = make
BULBS = {}
def along(pts, step):
    out, left = [], 0
    for (a, b), (c, d) in zip(pts, pts[1:]):
        L = math.hypot(c - a, d - b); t = left
        while t < L - 1e-6: out.append((a + (c - a) * t / L, b + (d - b) * t / L)); t += step
        left = t - L if L > 0 else left
    return out
def wire(pts, col, y=0, step=.15, r=.047, on=True, seen=None):
    """A bent wire with bulbs clipped onto it."""
    rope([(a, y + .03, b) for a, b in pts], .014, '#16301c')
    for a, b in along(pts, step):
        if seen and any(math.hypot(a - p, b - q) < s for p, q, s in seen): continue
        BULBS.setdefault((col, on), []).append((a, y, b, r * R.uniform(.92, 1.08)))
def hang():
    """All the bulbs of a colour are one mesh."""
    import bmesh; b = bmesh.new(); bmesh.ops.create_icosphere(b, subdivisions=2, radius=1); v0 = np.array([v.co[:] for v in b.verts]); f0 = np.array([[v.index for v in f.verts] for f in b.faces]); b.free(); total = 0
    for (c, on), L in BULBS.items():
        A = np.array(L); v = (v0[None] * A[:, None, 3:] * np.array([1, 1, 1.25]) + A[:, None, :3]).reshape(-1, 3); f = (f0[None] + np.arange(len(L))[:, None, None] * len(v0)).reshape(-1, 3); me = bpy.data.meshes.new('bulbs'); me.from_pydata(v.tolist(), [], f.tolist()); put(smooth(me), GLOW[c], {True: 'lit', 1: 'lit', 2: 'dim', False: 'unlit'}[on]); total += len(L)
    print(total, 'bulbs', flush=True)
# letters bent out of one piece of wire, on a grid four wide and six high
ABC = {'N': [[(0, 0), (0, 6), (4, 0), (4, 6)]], 'O': [[(1.2, 0), (0, 1.2), (0, 4.8), (1.2, 6), (2.8, 6), (4, 4.8), (4, 1.2), (2.8, 0), (1.2, 0)]], 'B': [[(0, 0), (0, 6), (2.6, 6), (3.6, 5.2), (3.6, 4), (2.6, 3.2), (0, 3.2)], [(2.6, 3.2), (4, 2.2), (4, 1), (2.8, 0), (0, 0)]], 'D': [[(0, 0), (0, 6), (2.4, 6), (4, 4.5), (4, 1.5), (2.4, 0), (0, 0)]], 'Y': [[(0, 6), (2, 3.2), (4, 6)], [(2, 3.2), (2, 0)]], "'": [[(.4, 6), (.2, 4.6)]], 'S': [[(4, 5), (2.9, 6), (1.1, 6), (0, 5), (0, 4), (1.1, 3.2), (2.9, 2.8), (4, 2), (4, 1), (2.9, 0), (1.1, 0), (0, 1)]], 'H': [[(0, 0), (0, 6)], [(4, 0), (4, 6)], [(0, 3.1), (4, 3.1)]], 'M': [[(0, 0), (0, 6), (2.2, 2.6), (4.4, 6), (4.4, 0)]], 'E': [[(3.6, 6), (0, 6), (0, 0), (3.6, 0)], [(0, 3.1), (3, 3.1)]], '0': [[(1.2, 0), (0, 1.2), (0, 4.8), (1.2, 6), (2.8, 6), (4, 4.8), (4, 1.2), (2.8, 0), (1.2, 0)]], ':': [[(.3, 1.6), (.3, 1.9)], [(.3, 4.1), (.3, 4.4)]], '3': [[(0, 5.2), (1, 6), (3, 6), (4, 5), (4, 4), (3, 3.1), (1.4, 3.1)], [(3, 3.1), (4, 2.2), (4, 1), (3, 0), (1, 0), (0, .8)]], '8': [[(1.2, 3.1), (0, 4), (0, 5), (1.2, 6), (2.8, 6), (4, 5), (4, 4), (2.8, 3.1), (1.2, 3.1), (0, 2.2), (0, 1), (1.2, 0), (2.8, 0), (4, 1), (4, 2.2), (2.8, 3.1)]]}
def sign(t, x, z, u, cols, y, step, r, on=True):
    w = [(.6 if c in "':" else 2.6 if c == ' ' else 4.4 if c == 'M' else 4) + 1.5 for c in t]; x -= (sum(w) - 1.5) * u / 2
    for i, c in enumerate(t):
        for p in ABC.get(c, []): wire([(x + a * u, z + b * u) for a, b in p], cols[i % len(cols)], y, step, r, on)
        x += w[i] * u

def main(k, n):
    new(); d = draw(); skip = ('fine', 'wall', 'roof2')
    bx, bz = BURGLAR['head']; kx, kz = KID['head']; body = [(8.45, 1.2, .75), (bx, bz, .62), (9.7, 1.4, .7), (CAN[0], CAN[1], .62), (11, 2.2, .3)]
    for kind, pts, col, w, tag in [i for i in d.items if i[0] == 'line']:
        if tag in skip: continue
        y = {'house': 0, 'who': -.5, 'whoeye': -.55, 'can': -.5, 'string': -.45, 'trap': -.3, 'torch': -.5}.get(tag, .05)
        if tag == 'who' and col == 'black': col = ({5: 'white' if pts[0][0] < 11 else 'blue', 6: 'red'}.get(len(pts), 'skin')) if w == .06 else 'yellow'
        if tag == 'who' and w == .2: col = 'purple' if pts[0] == BURGLAR['hip'] else 'sky'
        if tag == 'window': col = 'sky'
        if tag in ('stuff', 'door') and col == 'black': col = {'door': 'red'}.get(tag, 'purple' if pts[0][0] > 16 and pts[0][1] > 3 else 'lime' if pts[0][0] > 14 and pts[0][1] < 3 else 'pink' if 5 < pts[0][0] < 9.5 and pts[0][1] > 3 else 'sky' if pts[0][1] > 2.9 and pts[0][1] < 6 else 'orange' if pts[0][1] >= 6 else 'sky')
        if tag == 'hot': col = 'red'
        small = tag in ('bulb', 'duck', 'hot', 'whoeye', 'trap', 'can', 'pig', 'star') ; big = tag in ('house', 'roof')
        hide = body if tag in ('stuff', 'window', 'tree') else [(kx, kz, .5), (12.5, 4.1, .4)] if tag in ('window',) else None
        wire(pts, col, y, .1 if small else .17 if big else .135, .034 if small else .06 if big else .043, on=2 if tag in ('house', 'roof', 'stuff', 'window', 'ladder', 'stairs', 'door', 'duck') else True, seen=hide)
    # a mouth and two eyes: nothing else of a face can be made out of bulbs
    for i in (0, 1): x = kx - .23 + i * .32; wire([(x, kz + .02), (x, kz + .12)], 'white', -.5, .08, .034)
    wire([(kx - .28, kz - .14), (kx - .1, kz - .26), (kx + .1, kz - .25), (kx + .24, kz - .12)], 'red', -.5, .09, .034)
    # where the can was, and where it's going: signs like this move by lighting one shape after the other
    (px, pz), L = PIVOT, math.hypot(CAN[0] - PIVOT[0], CAN[1] - PIVOT[1])
    for a in (-.05, .55): u = (math.sin(a), -math.cos(a)); q = lambda p, r: (px + u[0] * p - u[1] * r, pz + u[1] * p + u[0] * r); wire([q(.1, 0), q(L - .7, 0)], 'grey', -.35, .15, .034, False); wire([q(L - .72, -.28), q(L - .72, .28), q(L - .1, .3), q(L - .1, -.3), q(L - .72, -.28)], 'grey', -.35, .1, .034, False)
    t = math.radians(-12); [wire([(TORCH[0] + .15, TORCH[1]), (TORCH[0] + 1.3, TORCH[1] + s)], 'yellow', -.4, .16, .034) for s in (-.5, -.15)]
    sign("NOBODY'S HOME", 9.7, -1.12, .2, ['red', 'green', 'yellow', 'blue', 'pink'], -3.2, .12, .058, 2); sign('0:38', .9, -1.0, .15, ['white'], -3.0, .11, .05, 2)
    for i in range(5): x = 17.0 + i * .78; p = [(x - .24, -.85), (x - .24, -.1), (x - .1, .05), (x + .1, .05), (x + .24, -.1), (x + .24, -.85), (x + .1, -1), (x - .1, -1), (x - .24, -.85)]; wire(p, 'orange', -3, .1, .045, 2 if i < 3 else False); wire([(x - .2, -.66), (x + .2, -.66)], 'white', -3, .1, .04, 2 if i < 3 else False); wire([(x - .2, -.3), (x + .2, -.3)], 'white', -3, .1, .04, 2 if i < 3 else False)
    hang()
    # poles behind it, the snow, a fence, the neighbours' trees
    for x in (0, 6, 14, 20): rod((x, .12, -1.5), (x, .12, 6), .045, '#20242c')
    for z in (0, 3, 6): rod((-.1, .12, z), (20.1, .12, z), .035, '#20242c')
    nx, ny = 150, 90; v, f = [], []
    for j in range(ny):
        for i in range(nx): x, y = -40 + 100 * i / (nx - 1), -14 + 60 * (j / (ny - 1)) ** 1.5; v.append((x, y, -.35 - .9 * max(0, min(1, (-y - .4) / 3)) + .16 * math.sin(x * .7 + y * .3) * math.sin(y * .5 + 1) + .07 * math.sin(x * 2.1 + y)))
    for j in range(ny - 1):
        for i in range(nx - 1): a = j * nx + i; f.append((a, a + 1, a + nx + 1, a + nx))
    me = bpy.data.meshes.new('snow'); me.from_pydata(v, [], f); put(smooth(me), '#ffffff', 'snow')
    for i in range(70): x = -14 + i * .7; rod((x, 7, -.5), (x, 7, 1.1 + R.uniform(-.03, .03)), .15, '#2c3550', round_=.12)
    for z in (.1, .7): box(-15, 36, 7.1, 7.2, z, z + .12, '#2c3550')
    for i in range(26): x, h = -16 + i * 2.1 + R.uniform(-.8, .8), R.uniform(7, 15); [lathe((x, 17 + R.uniform(0, 5), .6 + q * h * .2), (x, 19, .6 + q * h * .2 + h * .42), [(0, 1.9 - q * .4), (.9, .15), (1, .01)], '#0d1626') for q in range(4)]
    light('AREA', (-20, 20, 40), 3500, '#6f8cff', (10, 2, 0), size=6)
    s = bpy.context.scene.world.node_tree; N, L_ = s.nodes, s.links; g = N.new('ShaderNodeTexCoord'); q = N.new('ShaderNodeSeparateXYZ'); r = N.new('ShaderNodeValToRGB'); L_.new(g.outputs['Window'], q.inputs[0]); L_.new(q.outputs[1], r.inputs[0]); e = r.color_ramp.elements; e[0].position = .35; e[0].color = (*lin('#1c2a5c'), 1); e[1].position = 1; e[1].color = (*lin('#070a1c'), 1); L_.new(r.outputs[0], N['Background'].inputs[0]); N['Background'].inputs[1].default_value = .6
    camera((10, -33, 8.0), (10, 0, 4.2), 46.5); render('4-lights-raw', k, n, .1, 'AgX - High Contrast', 3)
    # the glow round every bulb, and a little snow in the air
    a = np.asarray(Image.open(os.path.join(WORK, '4-lights-raw.png')).convert('RGB'), 'f4') / 255; u = a.shape[1] / 1920; h = np.clip(a - .32, 0, 1) ** 1.2 * (1 + 1.2 * (a.max(2, keepdims=True) - a.min(2, keepdims=True)))
    for s_, w in ((3, .5), (14, .6), (60, .75)): a = 1 - (1 - a) * (1 - np.clip(np.stack([gaussian_filter(h[..., i], s_ * u) for i in range(3)], 2) * w, 0, 1))
    r = np.random.default_rng(2); fl = np.zeros(a.shape[:2], 'f4')
    for big, m in ((.9, 420), (1.9, 120), (4.5, 22)):
        q = np.zeros_like(fl); q[(r.random(m) * fl.shape[0]).astype(int), (r.random(m) * fl.shape[1]).astype(int)] = 1; q = gaussian_filter(q, big * u); fl += q / q.max() * (.5 if big < 4 else .16)
    a = 1 - (1 - a) * (1 - np.clip(fl, 0, 1)[..., None] * np.array([.8, .88, 1])); Image.fromarray((np.clip(a, 0, 1) * 255).astype('u1')).save(os.path.join(WORK, '4-lights.png')); print('4-lights done')
if __name__ == '__main__': main(float(sys.argv[1]) if len(sys.argv) > 1 else 1, int(sys.argv[2]) if len(sys.argv) > 2 else 96)
