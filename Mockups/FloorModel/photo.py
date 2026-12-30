"""3: the showroom as a page of a 1974 furniture catalogue. Real light, real cloth."""
import numpy as np
from PIL import Image, ImageDraw
from store import *
import looks

O, B, C, A, M = '#d9601a', '#4a2412', '#f0dcae', '#6f7a2a', '#dd9a22'
def img(name, im):
    p = os.path.join(looks.OUT, name + '.png'); im.save(p); return p
def wallpaper():
    """Rings in rings, half dropped."""
    S = 4; T = 256 * S; im = Image.new('RGB', (T, T), C); d = ImageDraw.Draw(im)
    for cx, cy in ((0, 0), (T, 0), (0, T), (T, T), (T // 2, T // 2)):
        for r, c in ((.47, B), (.42, O), (.33, C), (.27, M), (.19, B), (.12, O)): q = r * T; d.rounded_rectangle((cx - q, cy - q, cx + q, cy + q), q * .72, fill=c)
    return img('tex_paper', im.resize((512, 512), Image.LANCZOS))
def plaid():
    n = 512; x = np.arange(n) / n; f = np.zeros((n, 3)); cols = [np.array(Image.new('RGB', (1, 1), c).getdata()[0]) / 255 for c in ('#8a4a1c', '#5a2c12', '#d98a2a', '#e8cf9a')]; f[:] = cols[0]
    for a, b, c in ((.0, .22, 1), (.30, .34, 3), (.38, .42, 3), (.55, .75, 2), (.63, .67, 1), (.86, .89, 3)): f[(x >= a) & (x < b)] = cols[c]
    t = (np.add.outer(np.arange(n), np.arange(n)) // 3) % 2; im = np.where(t[..., None] > 0, f[None], f[:, None]); return img('tex_plaid', Image.fromarray((im * 255).astype(np.uint8)))
def quilt():
    r = np.random.RandomState(5); im = Image.new('RGB', (640, 640)); d = ImageDraw.Draw(im); cs = [O, B, C, A, M]
    for i in range(8):
        for j in range(8):
            c = [cs[k] for k in r.permutation(5)]; x, y = i * 80, j * 80; d.rectangle((x, y, x + 80, y + 80), fill=c[0]); d.polygon([(x + 40, y + 6), (x + 74, y + 40), (x + 40, y + 74), (x + 6, y + 40)], fill=c[1]); d.ellipse((x + 26, y + 26, x + 54, y + 54), fill=c[2])
    return img('tex_quilt', im)

class T(Mat):
    def __init__(s, role): super().__init__(role); ROLES[role] = s.m
    def tex(s, path, scale, co='Object'):
        m = s.n('Mapping', {'Vector': s.co(co)}); m.inputs['Scale'].default_value = (scale,) * 3; return s.n('TexImage', {'Vector': m}, image=bpy.data.images.load(path), projection='BOX', projection_blend=.1).outputs[0]
    def velvet(s, h, rib=0):
        c = hexc(h); f = s.noise(7); col = s.ramp(f, [(.3, tuple(x * .72 for x in c)), (.7, tuple(min(1, x * 1.15) for x in c))]); b = s.noise(160, 3)
        if rib: w = s.n('TexWave', {'Vector': s.co(), 'Scale': rib, 'Distortion': .15}, bands_direction='X'); b = w.outputs['Fac']
        return s.pbr(col, .85, 0, s.bump(b, .5, .006 if rib else .003), Sheen_Weight=.7, Sheen_Roughness=.35, Sheen_Tint=(*[min(1, x * 1.6 + .1) for x in c], 1))
    def wood(s, h, scale=1, rough=.35, axis=(9, 9, .8)):
        c = hexc(h); m = s.n('Mapping', {'Vector': s.co()}); m.inputs['Scale'].default_value = tuple(a * scale for a in axis); f = s.noise(2.2, 8, .6, m.outputs[0], 1.2); return s.pbr(s.ramp(f, [(.32, tuple(x * .42 for x in c)), (.5, c), (.7, tuple(min(1, x * 1.35) for x in c))]), rough, 0, s.bump(f, .12, .01), Coat_Weight=.25)

def materials():
    velvet = dict(chair=A, you='#e0701c', sofa=None, seat=O, pillow_a=O, pillow_b=M, headboard=A, trousers='#2b4d8c', uniform='#2f4a66', uniform_b='#1f2c40')
    for r, h in velvet.items():
        if h: T(r).velvet(h, 26 if r in ('you',) else 0)
    m = T('sofa'); m.pbr(m.tex(plaid(), 2.2), .9, 0, m.bump(m.noise(220, 2), .4, .003), Sheen_Weight=.3)
    m = T('quilt'); m.pbr(m.tex(quilt(), .9), .9, 0, m.bump(m.noise(30), .3, .01)); m = T('paper'); m.pbr(m.tex(wallpaper(), 1.55), .7, 0, m.bump(m.noise(90), .1, .003))
    for r, h, sc in (('wood', '#8a4a20', 1), ('wood_b', '#5f3014', 1), ('frame', '#5a2f16', 1), ('skirting', '#4a2612', 1), ('plinth', '#7a4a26', .6)): T(r).wood(h, sc)
    # panelling
    m = T('wall'); co = m.co(); sep = m.n('SeparateXYZ', {'Vector': m.n('NewGeometry').outputs['Position']}); q = m.math('ADD', sep.outputs[0], sep.outputs[1]); q = m.math('DIVIDE', q, .24); fr = m.math('FRACT', q); idx = m.math('FLOOR', q); g = m.math('LESS_THAN', fr, .05); wn = m.n('TexWhiteNoise', {'W': idx}, noise_dimensions='1D').outputs[0]
    mp = m.n('Mapping', {'Vector': co}); mp.inputs['Scale'].default_value = (7, 7, .5); f = m.noise(2, 8, .6, m.mix(mp.outputs[0], (0, 0, 0), 0.0), 1.5); c = m.ramp(f, [(.3, hexc('#3a1b0a')), (.5, hexc('#7a4119')), (.72, hexc('#a5642c'))]); c = m.mix(c, (.02, .01, .005), g); c = m.mix(c, m.ramp(wn, [(0, (.55, .55, .55)), (1, (1, 1, 1))]), 1.0, 'MULTIPLY'); m.pbr(c, .38, 0, m.bump(m.math('SUBTRACT', 1, g), .6, .02), Coat_Weight=.2)
    # floor: vinyl tiles with a pattern of their own
    n = 256; im = Image.new('RGB', (n, n), '#b98a4e'); d = ImageDraw.Draw(im); d.rectangle((0, 0, n, n), outline='#5a3418', width=5); d.polygon([(n / 2, 26), (n - 26, n / 2), (n / 2, n - 26), (26, n / 2)], fill='#8f5524'); d.ellipse((84, 84, 172, 172), fill='#dcb878'); d.ellipse((108, 108, 148, 148), fill='#8f5524')
    m = T('floor'); t = m.tex(img('tex_floor', im), 1.9); t = m.mix(t, m.ramp(m.noise(1.4), [(.3, (.6, .6, .6)), (.7, (1, 1, 1))]), 1.0, 'MULTIPLY'); m.pbr(t, .22, 0, m.bump(m.noise(3), .05, .01))
    for r, h in (('rug', O), ('rug_b', '#7a3a16'), ('rug_c', C)): m = T(r); f = m.noise(55, 6, .75); c = hexc(h); m.pbr(m.ramp(f, [(.35, tuple(x * .3 for x in c)), (.62, c)]), .95, 0, m.bump(f, 1, .05), Sheen_Weight=.4)
    for r, h, ro, me in (('brass', '#d8a545', .25, 1), ('torch', '#b9bec4', .25, 1), ('ceramic', M, .15, 0), ('pot', '#c9552a', .5, 0), ('skin', '#d99a72', .5, 0), ('hair', '#2a1a12', .8, 0), ('boot', '#0d0b0b', .3, 0), ('shoe', '#f0e6d2', .6, 0), ('sole', '#c9392a', .6, 0), ('sock', '#f3ead6', .9, 0), ('sheet', '#efe2c2', .9, 0), ('tag', '#f6efdc', .8, 0), ('print', '#7a1f14', .8, 0), ('string', '#2a1c14', .8, 0), ('leaf', '#3f6a22', .45, 0), ('mount', C, .7, 0), ('dial', '#f3e6c0', .4, 0), ('chair_trim', M, .6, 0), ('you_trim', '#f6d9a0', .6, 0), ('shade_a', O, .6, 0), ('shade_b', M, .5, 0), ('dent', '#2a160a', .9, 0), ('arrow', '#f0dcae', .6, 0), ('exit', '#0b2a18', .5, 0), ('gap', '#000000', 1, 0), ('eye', '#ffffff', .2, 0), ('pupil', '#0a0705', .2, 0), ('book_a', '#a5381c', .7, 0), ('book_b', A, .7, 0), ('book_c', M, .7, 0), ('book_d', '#5a2c12', .7, 0)): T(r).pbr(hexc(h), ro, me)
    ROLES['exit_text'] = glow('exit_text', hexc('#6dffa0'), 5); ROLES['lens'] = glow('lens', hexc('#fff0c8'), 40); ROLES['bulb'] = plain('bulb', (.9, .85, .7), .2, bump=0); ROLES['glass'] = glow('glass', hexc('#5b8fc9'), 1.1)

def area(at, to, size, power, color):
    l = bpy.data.lights.new('a', 'AREA'); l.energy = power; l.size = size; l.color = color; o = bpy.data.objects.new('a', l); bpy.context.scene.collection.objects.link(o); o.location = at; o.rotation_euler = (V(to) - V(at)).to_track_quat('-Z', 'Y').to_euler(); o.visible_camera = False; o.visible_glossy = False; return o

def shoot(view, k, n):
    looks.reset(); ROLES.clear(); materials(); tip = looks.scene('view'); s = looks.setup(k, n); looks.world((.25, .38, .75), .10); s.cycles.use_denoising = True; s.cycles.max_bounces = 5; s.view_settings.view_transform = 'AgX'; s.view_settings.look = 'AgX - Medium High Contrast'; s.view_settings.exposure = .55
    d = (V(looks.LOOK) - tip).normalized(); looks.spot(tip + d * .04, looks.LOOK, 800, looks.ANGLE, (1, .80, .50), .12, .008)
    area((-2.35, 8.6, 1.4), (-1.4, 0, .4), 2, 90, (.45, .66, 1)); area((-6, -5.5, 5.6), (0, 2, .4), 3, 330, (.42, .58, 1)); area((3.2, -6, 4.5), (0, -1, .8), 2, 70, (1, .72, .45)); area((3.9, 3.2, 1.6), (1.4, 1.95, 1.2), 1, 30, (1, .75, .42))
    l = bpy.data.lights.new('e', 'POINT'); l.energy = 9; l.color = (.3, 1, .5); o = bpy.data.objects.new('e', l); s.collection.objects.link(o); o.location = (-2.35, 8.45, 2.6)
    s.render.image_settings.media_type = 'IMAGE'; s.render.image_settings.file_format = 'PNG'; s.render.image_settings.color_depth = '16'; s.render.filepath = os.path.join(looks.OUT, 'photo.png'); bpy.ops.render.render(write_still=True); print('photo', flush=True)
