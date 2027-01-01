"""python cockpit.py [size 1] [samples 48]: the inside of the submarine for the playable mockup -> cockpit/*.webp and cockpit.js (where everything is on the screen).
Two pictures, one with everything there and lit, one with everything gone and pressed, and the page cuts what it needs out of them. The window is a hole."""

from looks import *
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view
CZ, R, WY, FOV = .15, .46, 1.10, 88; DIR = os.path.join(HERE, 'cockpit'); WALL, DARK = '#56766a', '#2b3a38'

def face(name, title, lo, hi, step, zones=(), unit='', side=512):
    """A gauge without its needle; the page draws that."""
    from PIL import Image, ImageDraw, ImageFont
    k = 2; z = side * k; im = Image.new('RGB', (z, z), '#efe6cc'); d = ImageDraw.Draw(im); c = z / 2; f = lambda q: ImageFont.truetype(os.path.join(HERE, 'fonts/Overpass-Black.ttf'), int(q * k)); ang = lambda v: math.radians(225 - 270 * (v - lo) / (hi - lo)); p = lambda v, r: (c + math.cos(ang(v)) * r * c, c - math.sin(ang(v)) * r * c)
    for a, b, col in zones: d.arc([c * .12, c * .12, c * 1.88, c * 1.88], -math.degrees(ang(a)), -math.degrees(ang(b)), col, int(26 * k))
    n = int(round((hi - lo) / step))
    for i in range(n * 5 + 1): v = lo + i * step / 5; big = i % 5 == 0; d.line([p(v, .88), p(v, .74 if big else .81)], '#1b1a18', int((6 if big else 2.5) * k))
    for i in range(n + 1): v = lo + i * step; d.text(p(v, .57), f'{v:g}', '#1b1a18', f(42), anchor='mm')
    d.text((c, c * 1.36), title, '#1b1a18', f(42), anchor='mm'); d.text((c, c * 1.56), unit, '#7a705c', f(28), anchor='mm'); o = os.path.join(OUT, name + '.png'); im.resize((side, side), Image.LANCZOS).save(o); return o

def inside(full, notch=2):
    """full: everything there and lit. notch: where the lever is."""
    new(); mats = [stuff(None, 2.0, .15), glass()]; sky('#000000', 0); where = {}; br, en, dk = (.25, .95, 0, 0), (.34, 0, 0, 0), (.55, .2, 0, 0); add = lambda p, t=None, name='o', q=None: put(mesh(p, q or mats, name), t, name)
    def decal(img, w, h, t, glow_=0., round_=False):
        q = Nodes('decal'); i = q.N.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(img, check_existing=True); q.L.new(i.outputs[0], q.p.inputs['Base Color']); q.L.new(i.outputs[0], q.p.inputs['Emission Color']); q.p.inputs['Emission Strength'].default_value = glow_; q.p.inputs['Roughness'].default_value = .6; me = bpy.data.meshes.new('decal')
        vs = [(math.cos(a) * w / 2, 0, math.sin(a) * h / 2) for a in np.arange(48) / 48 * 2 * np.pi] if round_ else [(-w / 2, 0, -h / 2), (w / 2, 0, -h / 2), (w / 2, 0, h / 2), (-w / 2, 0, h / 2)]; me.from_pydata(vs, [], [tuple(range(len(vs)))])
        uv = me.uv_layers.new(); [setattr(uv.data[l], 'uv', (vs[me.loops[l].vertex_index][0] / w + .5, vs[me.loops[l].vertex_index][2] / h + .5)) for l in range(len(me.loops))]; me.materials.append(q.m); return put(me, t, 'decal')
    def quad(name, t, w, h, y=0): where[name] = [(np.asarray(t) @ np.array([a * w / 2, y, b * h / 2, 1]))[:3] for a, b in ((-1, 1), (1, 1), (1, -1), (-1, -1))]
    sign = lambda text, w, t, n=6, px=110, bg='#3a504a', fg='#efe6cc': decal(note('k_' + ''.join(c for c in text if c.isalnum()), text, px, bg, fg, (int(px * n), 140), 'Overpass-Black.ttf', 8), w, w * 140 / (px * n), t, .14)
    key = lambda text, w, t, n=5: sign(text, w, t, n, 92, '#efe6cc', '#23302e')
    # the wall and its window
    A = np.linspace(0, 2 * np.pi, 97)[:-1]; V, F = [], []
    for a in A: V += [(math.cos(a) * R, WY, CZ + math.sin(a) * R), (math.cos(a) * 2.2, WY, CZ + math.sin(a) * 2.2), (math.cos(a) * R, WY + .2, CZ + math.sin(a) * R)]
    for i in range(96): j = (i + 1) % 96; F += [(i * 3, j * 3, j * 3 + 1), (i * 3, j * 3 + 1, i * 3 + 1), (i * 3, j * 3 + 2, j * 3), (i * 3, i * 3 + 2, j * 3 + 2)]
    add(Part(V, F, rgb(WALL), en)); add(lathe(round_([(-.0, R + .085), (-.045, R + .085), (-.07, R + .05), (-.07, R + .01), (-.03, R - .018), (.10, R - .018)], 5), '#b98a3c', 96, br), move(0, WY, CZ)); add(join([lathe([(-.095, 0), (-.095, .014), (-.06, .016)], '#d9ae5c', 6, br, False).at(move(math.cos(a) * (R + .045), 0, math.sin(a) * (R + .045))) for a in np.arange(22) / 22 * 2 * np.pi + .1]), move(0, WY, CZ)); quad('window', move(0, WY + .10, CZ), (R - .018) * 2, (R - .018) * 2)
    for x in (-.72, .72): add(join([B(x - .004, x + .004, WY - .012, WY, -1, 1.2, DARK, en)] + [ball((x + s_ * .03, WY - .002, z), (.008, .006, .008), '#7d9a8d', en, 7) for s_ in (-1, 1) for z in np.arange(-.6, .8, .075)]))
    for s_ in (-1, 1): add(Part([(s_ * 1.12, -1, -1), (s_ * 1.12, 1.2, -1), (s_ * 1.12, 1.2, 1), (s_ * 1.12, -1, 1)], [(0, 1, 2), (0, 2, 3)], rgb('#3e574f'), en))
    # the sounder
    T = np.array(move(-.685, .95, .075)) @ rot('z', 20) @ rot('x', -5) @ size(.92); add(join([lathe(round_([(.16, .18), (.02, .215), (-.02, .215), (-.045, .20), (-.035, .172), (.0, .168)], 5), '#23282a', 64, (.45, .3, 0, 0)), B(-.235, .235, .0, .2, -.24, .24, '#31423f', en), lathe([(-.006, 0), (-.006, .172)], '#050b08', 48, (.4, 0, 0, 0))] + [lathe([(-.03, 0), (-.03, .011), (.0, .013)], '#b98a3c', 10, br).at(move(a * .205, 0, b_ * .21)) for a in (-1, 1) for b_ in (-1, 1)]), T); quad('scope', T, .345, .345, -.006); q = (T @ np.array([0, -.12, 0, 1]))[:3]; light('POINT', tuple(q), 1.1, '#6dff8c', shadow_soft_size=.12)
    def gauge(img, r_, x, z, y, name): add(lathe(round_([(-.0, r_ * 1.16), (-.05, r_ * 1.16), (-.062, r_ * 1.08), (-.055, r_), (-.025, r_)], 4), '#b98a3c', 56, br), move(x, y, z)); decal(img, r_ * 2, r_ * 2, move(x, y - .026, z), .10, True); quad(name, move(x, y, z), r_ * 2, r_ * 2, -.03)
    gauge(face('fdepth', 'DEPTH', 0, 80, 20, ((0, 3, '#2f9a55'), (62, 80, '#c62a22')), 'metres'), .100, .620, .345, .98, 'depth'); gauge(face('fair', 'AIR', 0, 4, 1, ((0, 1, '#c62a22'),), 'minutes'), .070, .805, .358, .96, 'air')
    # the screen for the cameras outside
    T = np.array(move(.668, .93, .045)) @ rot('z', -15) @ rot('x', -5) @ size(.90); add(join([B(-.205, .205, .0, .16, -.165, .150, '#2a2f31', (.55, .1, 0, 0)), B(-.190, .190, -.014, .0, -.118, .138, '#15191a', (.4, .1, 0, 0)), B(-.172, .172, -.016, -.013, -.100, .122, '#04080a', (.15, 0, 0, 0))] + [lathe([(-.008, 0), (-.008, .008), (.0, .010)], '#b98a3c', 10, br).at(move(a * .194, 0, b_)) for a in (-1, 1) for b_ in (-.154, .140)]), T); quad('lcd', T @ move(0, 0, .011), .344, .222, -.017)
    for i, (k_, w_) in enumerate((('1', 'LEFT'), ('2', 'REAR'), ('3', 'RIGHT'))): key(k_, .024, T @ move(-.148 + i * .118, -.003, -.141), 1.5); sign(w_, .062, T @ move(-.100 + i * .118, -.003, -.141), 4.2, 100, '#2a2f31')
    # the dashboard
    D = np.array(move(0, .925, -.355)) @ rot('x', -42); add(join([B(-1.15, 1.15, 0, .04, -.26, .105, '#3a504a', en), tube([(-1.15, .0, .11), (1.15, .0, .11)], [.014, .014], '#b98a3c', 10, 2, br)]), D)
    down = 0 if full else .028; add(join([lathe(round_([(.0, .084), (-.018, .084), (-.03, .073), (-.022, .060), (.0, .060)], 4), '#b98a3c', 48, br), lathe(round_([(.0, .055), (-.045 + down, .055), (-.060 + down, .044), (-.064 + down, 0)], 5), '#e0261c', 48, (.22, 0, .30 if full else 1.3, 0))]), D @ move(0, 0, .0)); quad('ping', D, .25, .22, -.02); sign('PING', .10, D @ move(-.145, -.002, .040), 4); key('SPACE', .085, D @ move(-.145, -.002, -.004), 4.4)
    decal(note('sticky', 'do NOT\npress\nthis', 108), .068, .068, D @ move(-.215, -.005, -.075) @ rot('y', -7) @ rot('x', 6), .05)
    add(join([lathe([(0, .026), (-.012, .024), (-.012, 0)], '#b98a3c', 20, br), tube([(0, -.01, 0), (0, -.05, .022 if full else -.022)], [.008, .011], '#d9dfe0', 10, 3, (.2, .95, 0, 0)), lathe(round_([(0, .015), (-.012, .015), (-.021, 0)], 4), '#dff8ff' if full else '#20282c', 16, (.3, 0, 1.6 if full else 0, 0)).at(move(0, 0, .052))]), D @ move(.140, 0, .012)); quad('light', D @ move(.140, 0, .032), .078, .125, -.02); sign('LIGHT', .072, D @ move(.140, -.002, -.056), 4.4); key('F', .030, D @ move(.140, -.002, -.095), 1.6)
    for i in range(3):  # three torpedoes
        x = .245 + i * .080; add(join([lathe([(0, .028), (-.012, .026), (-.012, 0)], '#b98a3c', 20, br), tube([(0, -.01, 0), (0, -.05, .022 if full else -.022)], [.008, .011], '#d9dfe0', 10, 3, (.2, .95, 0, 0)), lathe(round_([(0, .015), (-.012, .015), (-.021, 0)], 4), '#ffb43a' if full else '#3a2a1c', 16, (.3, 0, 1.6 if full else 0, 0)).at(move(0, 0, .052))]), D @ move(x, 0, .012)); quad(f'torpedo{i}', D @ move(x, 0, .032), .078, .125, -.02)
    sign('TORPEDOES', .15, D @ move(.325, -.002, -.056), 7.2); key('LEFT CLICK', .12, D @ move(.325, -.002, -.095), 6.4)
    for i in range(3):  # three ducks, each on its own little launcher
        t = D @ move(-.475 + i * .088, 0, .012); add(join([lathe(round_([(.0, .040), (-.012, .040), (-.016, .030), (.0, .028)], 4), '#b98a3c', 28, br), lathe([(-.003, 0), (-.003, .030)], '#101615', 20, dk)]), t)
        if full: add(thing('bird_rubber_duck'), t @ move(0, -.006, 0) @ rot('x', 42 + 0) @ move(0, 0, -.012) @ rot('z', -24 + 22 * i) @ size(.235), 'duck')
        quad(f'duck{i}', t @ move(0, -.03, .035), .088, .16)
    sign('DUCKS', .095, D @ move(-.387, -.002, -.056), 4.8); key('RIGHT CLICK', .13, D @ move(-.387, -.002, -.095), 6.9)
    # who has the chest
    P = np.array(move(.555, WY - .02, -.17)) if False else D @ move(-.145, 0, -.075)
    for i, c in enumerate(('#3f8cff', '#ff3a2a')): add(lathe(round_([(0, .019), (-.012, .019), (-.022, 0)], 4), c if full else '#232b33' if i == 0 else '#33211f', 20, (.3, 0, 2.2 if full else 0, 0)), D @ move((-.03, .03)[i] + 0, 0, -.108)); quad(f'chest{i}', D @ move((-.03, .03)[i], 0, -.108), .056, .056, -.01)
    sign('CHEST', .075, D @ move(0, -.002, -.143), 4.6, 104); sign('YOU', .046, D @ move(-.085, -.002, -.108), 3.6); sign('THEM', .055, D @ move(.089, -.002, -.108), 4.3)
    # the lever
    a = math.radians((notch - 2) * 17); L = D @ move(.60, 0, -.03); add(join([B(-.030, .030, -.012, 0, -.095, .095, '#1c2222', en), tube([(0, .0, 0), (0, -.115 * math.cos(a), .115 * math.sin(a))], [.010, .010], '#d9dfe0', 10, 2, (.2, .95, 0, 0)), ball((0, -.13 * math.cos(a), .13 * math.sin(a)), .026, '#c62a22', (.3, 0, .1, 0), 18)]), L); quad('lever', L @ move(0, -.05, 0), .20, .36)
    for i, w_ in enumerate(('BACK', 'STOP', 'SLOW', 'HALF', 'FULL')): sign(w_, .062, L @ move(-.070, -.002, -.076 + i * .038), 4.2, 100)
    key('W', .034, D @ move(.765, -.002, .035), 1.6); key('S', .034, D @ move(.745, -.002, -.095), 1.6)
    decal(note('two2', 'it can see\nyour light', 84, '#f2f0e6', '#a8201a', (460, 300)), .100, .065, move(-.50, WY - .012, -.215) @ rot('y', -6), .05); decal(note('two', 'i only saw\nONE sub\nleave port', 74, '#f2f0e6', '#a8201a', (460, 400)), .105, .092, move(.475, WY - .012, -.245) @ rot('y', 8), .05)
    st = (.3, .8, 0, 0); add(join([tube([(-1.1, 1.04, .50), (-.68, 1.04, .50), (-.62, 1.04, .54), (-.62, 1.04, .9)], [.022] * 4, '#8f6a3a', 12, 6, st), tube([(-1.1, 1.05, .43), (-.75, 1.05, .43), (-.70, 1.05, .48), (-.70, 1.05, .9)], [.014] * 4, '#9aa5a5', 10, 6, st), tube([(.88, 1.04, -.4), (.88, 1.04, .9)], [.024, .024], '#8f6a3a', 12, 2, st), tube([(.945, 1.05, -.4), (.945, 1.05, .9)], [.013, .013], '#b8352c', 10, 2, en)] + [lathe([(-.02, .033), (.02, .033)], '#b98a3c', 8, br, False).at(move(.88, 1.04, z) @ rot('x', 90)) for z in (-.1, .2, .42)]))
    light('POINT', (.1, .25, .62), 7.5, '#ffd2a0', shadow_soft_size=.12); light('POINT', (.56, .62, .22), 1.3, '#ffcf94', shadow_soft_size=.05); light('SPOT', (0, .45, .5), 3.4, '#ffe0b8', (0, .93, -.36), spot_size=math.radians(88), spot_blend=.9, shadow_soft_size=.05); light('POINT', (-.34, .80, .58), 1.4, '#ffc890', shadow_soft_size=.04); light('POINT', (.10, .72, -.20), .8, '#ff9060', shadow_soft_size=.05)
    light('AREA', (0, .30, .55), 3.2, '#ffd9ae', (0, 1.1, .1), size=.5); light('POINT', (-.60, .55, .42), 1.3, '#cfe8d8', shadow_soft_size=.08); light('AREA', (0, 1.35, CZ), 2.2, '#4fb4c8', (0, .6, CZ), size=.8)
    for ob in bpy.context.scene.objects: ob.visible_glossy = ob.visible_glossy and ob.type != 'LIGHT'
    camera((0, -.04, .0), (0, 1, -.030), FOV, 0); return where

def shoot(name, k, n, box=None):
    s = setup(k, n, 4); s.render.threads_mode = 'FIXED'; s.render.threads = 3; s.render.film_transparent = True; r = s.render; r.image_settings.file_format = 'PNG'; r.image_settings.color_mode = 'RGBA'; r.filepath = os.path.join(OUT, name + '.png'); r.use_border = bool(box)
    if box: r.border_min_x, r.border_max_x, r.border_min_y, r.border_max_y = box
    import time; t = time.time(); bpy.ops.render.render(write_still=True); print(name, round(time.time() - t), 's', flush=True)

def finish(name):
    from PIL import Image
    a = np.asarray(Image.open(os.path.join(OUT, name + '.png')).convert('RGBA'), float) / 255; c, al = a[..., :3] * a[..., 3:], a[..., 3:]; from press import blur, lum, noise; hot = np.clip(c - .55, 0, 1); k = a.shape[1] / 1920; c = c + blur(hot, 9 * k) * .30 + blur(hot, 40 * k) * .22; y, x = np.mgrid[0:1:a.shape[0] * 1j, 0:1:a.shape[1] * 1j]; c *= (1.06 - 1.15 * ((x - .5) ** 2 + ((y - .52) * .85) ** 2))[..., None]; g = lum(c)[..., None]; c = np.clip(g + (c - g) * 1.10, 0, 1); al = np.maximum(al, c.max(-1, keepdims=True) * .0); c = np.where(al > .01, c / np.maximum(al, .01), 0); os.makedirs(DIR, exist_ok=True); Image.fromarray((np.concatenate([np.clip(c, 0, 1), al], -1) * 255 + .5).astype(np.uint8)).save(os.path.join(DIR, name[2:] + '.webp'), quality=88, method=6)

if __name__ == '__main__':
    k = float(sys.argv[1]) if len(sys.argv) > 1 else 1; n = int(sys.argv[2]) if len(sys.argv) > 2 else 48; only = sys.argv[3:] ; spots = None
    for name, full, notch in (('c_full', True, 2), ('c_empty', False, 1), ('c_lever0', False, 0), ('c_lever3', False, 3), ('c_lever4', False, 4)):
        if only and name not in only: continue
        w = inside(full, notch); bpy.context.view_layer.update(); cam = bpy.context.scene.camera; at = {q: [[round(v[0], 5), round(1 - v[1], 5)] for v in (world_to_camera_view(bpy.context.scene, cam, Vector(p.tolist())) for p in ps)] for q, ps in w.items()}; json.dump(at, open(os.path.join(OUT, 'at.json'), 'w')); xs, ys = zip(*at['lever']); shoot(name, k, n, (max(0, min(xs)), min(1, max(xs)), max(0, 1 - max(ys)), 1 - min(ys)) if 'lever' in name else None); finish(name)
    open(os.path.join(HERE, 'cockpit.js'), 'w').write('// Where everything is in cockpit/*.webp, from cockpit.py: corners, as parts of the picture.\nwindow.COCKPIT=' + json.dumps(json.load(open(os.path.join(OUT, 'at.json')))) + ';\n')
