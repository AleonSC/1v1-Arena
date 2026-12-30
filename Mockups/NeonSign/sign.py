"""The game's name in neon over the fireplace: python3 sign.py [now block script tally] [room close] [samples] [--small]. Pictures go to pictures/.

Needs what Art/Den needs (see its README), and `pip install Hershey-Fonts` for the handwriting."""
import os, sys
MINE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, os.path.join(MINE, '../../Art/Den')); sys.argv, ARGS = sys.argv[:1], sys.argv[1:]
from look import *
import numpy as np
from PIL import Image, ImageFilter

FRONT = DEEP - 0.232  # the chimney's bricks
MID = PLAN['things']['Fireplace'][0]
VIEW = {'room': VIEWS['room'], 'close': ((1.30, 1.55, -0.25), (1.88, 1.72, 2.3), 40)}
RED, BLUE, PINK, WARM, OFF = (1.0, 0.13, 0.07), (0.07, 0.50, 1.0), (1.0, 0.10, 0.38), (1.0, 0.66, 0.30), None


# --- letters, one stroke of glass at a time: how wide, and the strokes on a height of 1
def arc(x, y, rx, ry, a, b, n=12): return [(x + rx * math.cos(math.radians(a + (b - a) * i / n)), y + ry * math.sin(math.radians(a + (b - a) * i / n))) for i in range(n + 1)]


ABC = {
    'T': (0.70, [[(0, 1), (0.70, 1)], [(0.35, 0.93), (0.35, 0)]]),
    'H': (0.66, [[(0, 1), (0, 0)], [(0.66, 1), (0.66, 0)], [(0.07, 0.5), (0.59, 0.5)]]),
    'A': (0.76, [[(0, 0), (0.36, 0.97), (0.38, 1), (0.40, 0.97), (0.76, 0)], [(0.20, 0.34), (0.56, 0.34)]]),
    'D': (0.66, [[(0, 0), (0, 1), (0.30, 1)] + arc(0.30, 0.64, 0.36, 0.36, 90, 0) + arc(0.30, 0.36, 0.36, 0.36, 0, -90) + [(0.05, 0)]]),
    'I': (0.0, [[(0, 1), (0, 0)]]),
    'N': (0.68, [[(0, 0), (0, 1), (0.68, 0), (0.68, 1)]]),
    "'": (0.02, [[(0.02, 1), (0, 0.76)]]),
    'C': (0.64, [arc(0.34, 0.66, 0.34, 0.34, 20, 180) + arc(0.34, 0.34, 0.34, 0.34, 180, 340)]),
    'O': (0.70, [arc(0.35, 0.65, 0.35, 0.35, 85, 180) + arc(0.35, 0.35, 0.35, 0.35, 180, 360) + arc(0.35, 0.65, 0.35, 0.35, 0, 75)]),
    'U': (0.66, [[(0, 1)] + arc(0.33, 0.33, 0.33, 0.33, 180, 360) + [(0.66, 1)]]),
    ' ': (0.30, []),
}


def block(words, x, y, wide, gap=0.24):
    """Capitals, their middle at x, standing on y and that wide in all. Gives the strokes and how high they are."""
    full = sum(ABC[c][0] for c in words) + gap * (len(words) - 1); k = wide / full; at_, out = x - wide / 2, []
    for c in words: out += [[(at_ + a * k, y + b * k) for a, b in s] for s in ABC[c][1]]; at_ += (ABC[c][0] + gap) * k
    return out, k


def script(words, x, y, size):
    from HersheyFonts import HersheyFonts
    h = HersheyFonts(); h.load_default_font('cursive'); s = [list(q) for q in h.strokes_for_text(words)]; mid = (min(a for q in s for a, _ in q) + max(a for q in s for a, _ in q)) / 2
    up = -max(b for q in s for _, b in q) if max(b for q in s for _, b in q) > 0 else 0
    return [[(x + (a - mid) * size, y + (-b - up) * size) for a, b in q] for q in s]


# --- glass
def bent(s, r=0.018):
    """Glass has no sharp corners."""
    out = [s[0]]
    for a, b, c in zip(s, s[1:], s[2:]):
        u, v = Vector((a[0] - b[0], a[-1] - b[-1])), Vector((c[0] - b[0], c[-1] - b[-1]))
        if min(u.length, v.length) < 1e-6 or u.angle(v) > math.radians(150): out.append(b); continue
        p, q, o = Vector((b[0], b[-1])) + u.normalized() * min(r, u.length / 2), Vector((b[0], b[-1])) + v.normalized() * min(r, v.length / 2), Vector((b[0], b[-1]))
        out += [tuple(p * (1 - t) ** 2 + o * 2 * t * (1 - t) + q * t * t) for t in (0, 0.2, 0.4, 0.6, 0.8, 1)]
    return out + [s[-1]]


def glow(col):
    name = 'Neon' + str(col); m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; n = m.node_tree.nodes; l = m.node_tree.links; b = n['Principled BSDF']
    if col is OFF: b.inputs['Base Color'].default_value = (0.50, 0.48, 0.45, 1); b.inputs['Roughness'].default_value = 0.12; return m
    b.inputs['Base Color'].default_value = (0, 0, 0, 1); b.inputs['Emission Color'].default_value = (*col, 1)
    ray = n.new('ShaderNodeLightPath'); mix = n.new('ShaderNodeMapRange'); mix.inputs['To Min'].default_value, mix.inputs['To Max'].default_value = 9, 1.35  # what it throws on the bricks, and how bright it looks
    l.new(ray.outputs['Is Camera Ray'], mix.inputs['Value']); l.new(mix.outputs['Result'], b.inputs['Emission Strength']); return m


def black():
    m = bpy.data.materials.get('Holder') or bpy.data.materials.new('Holder'); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value = (0.012, 0.012, 0.014, 1); b.inputs['Roughness'].default_value = 0.4; return m


def tube(strokes, col, r=0.0105, out=0.045, bend=False, mat=None):
    c = bpy.data.curves.new('Sign', 'CURVE'); c.dimensions = '3D'; c.bevel_depth, c.bevel_resolution, c.use_fill_caps = r, 4, True
    for s in strokes:
        if not bend and len(s[0]) == 2: s = bent(s)
        p = c.splines.new('BEZIER' if bend else 'POLY'); q = p.bezier_points if bend else p.points; q.add(len(s) - 1)
        for i, v in enumerate(s):
            v3 = (v[0], -out if len(v) == 2 else v[1], v[-1])
            if bend: q[i].co = v3; q[i].handle_left_type = q[i].handle_right_type = 'AUTO'
            else: q[i].co = (*v3, 1)
    o = bpy.data.objects.new('Sign', c); o.matrix_world = standing(MID, FRONT, 0, PLAN['things']['Fireplace'][2]); bpy.context.scene.collection.objects.link(o); c.materials.append(mat or glow(col)); return o


def hold(strokes, r):
    """What keeps it off the wall: a black sleeve at both ends of every stroke, back into the bricks."""
    for s in strokes:
        for x, z in (s[0], s[-1]): tube([[(x, -0.045, z), (x, 0.0, z)]], None, r * 1.25, mat=black())


def lead(x, z):
    """The cord, down behind the mantelpiece."""
    tube([[(x, -0.006, z), (x + 0.012, -0.006, (z + 1.32) / 2), (x, -0.006, 1.32)]], None, 0.004, bend=True, mat=black())


def make(name):
    for o in [o for o in bpy.data.objects if o.name.startswith('Sign')]: bpy.data.objects.remove(o)
    def put(s, col, r=0.0105, **k): tube(s, col, r, **k); hold(s, r)
    if name == 'block':
        y = 1.625
        for word, col in (('COUNT', RED), ("DIDN'T", BLUE), ('THAT', RED)): s, high = block(word, 0, y, 0.94); put(s, col, 0.0125); y += high + 0.066
        lead(0.42, 1.64)
    if name == 'script':
        for word, x, y in (('That', -0.17, 2.235), ("Didn't", 0.0, 1.965), ('Count', 0.09, 1.695)): put(script(word, x, y, 0.0114), PINK, 0.0105, bend=True)
        put([[(-0.36, 1.645), (-0.05, 1.620), (0.25, 1.628), (0.50, 1.665)]], WARM, 0.0085, bend=True); lead(-0.36, 1.64)
    if name == 'tally':
        for k in range(4): put([[(-0.27 + 0.18 * k, 2.10), (-0.27 + 0.18 * k + 0.012, 2.49)]], WARM, 0.0140)
        s = [[(-0.42, 2.17), (0.42, 2.42)]]; tube(s, OFF, 0.0140, 0.078); hold(s, 0.0140)
        s, high = block("THAT DIDN'T", 0, 1.905, 1.02, 0.27); put(s, RED, 0.0085); s, high = block('COUNT', 0, 1.625, 0.92, 0.27); put(s, RED, 0.0120); lead(0.42, 1.64)


def bloom(path, to):
    """The game's own does this too: PostFx.cs."""
    a = np.asarray(Image.open(path).convert('RGB')).astype(np.float32) / 255; k = a.shape[0] / 1080; hot = np.clip((a.max(2, keepdims=True) - 0.72) / 0.28, 0, 1) * a; im = Image.fromarray((hot * 255).astype(np.uint8)); add = 0
    for r, w in ((4, 0.30), (14, 0.34), (45, 0.42)): add = add + w * np.asarray(im.filter(ImageFilter.GaussianBlur(r * k))).astype(np.float32) / 255
    Image.fromarray((np.clip(1 - (1 - a) * (1 - np.clip(add, 0, 1)), 0, 1) * 255).astype(np.uint8)).save(to, quality=90)


if __name__ == '__main__':
    size = (960, 540) if '--small' in ARGS else (1920, 1080); a = [x for x in ARGS if x[0] != '-']; samples = int(a.pop()) if a and a[-1].isdigit() else 24
    what, views = [x for x in a if x not in VIEW] or ['now', 'block', 'script', 'tally'], [x for x in a if x in VIEW] or list(VIEW); out = os.path.join(MINE, 'pictures') if '--small' not in ARGS else WORK
    os.makedirs(out, exist_ok=True); was = lounge.Framed
    for now in (True, False):  # with the poster, and without
        some = [w for w in what if (w == 'now') == now]
        if not some: continue
        lounge.Framed = was if now else lambda name, *k, **q: Model('None') if name == 'PosterApex' else was(name, *k, **q)
        scene(); light()
        for w in some:
            make(w)
            for v in views: p = os.path.join(WORK, f'sign-{w}-{v}.png'); kit.render(p, camera(*VIEW[v], size), size, samples, (0.012, 0.013, 0.02), exposure=0.6); bloom(p, os.path.join(out, f'{w}-{v}.jpg'))
