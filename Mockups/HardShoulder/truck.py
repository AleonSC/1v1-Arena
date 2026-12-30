"""The armoured truck. It drives towards +y; the driver sits on the left, at x = -.55."""
from kit import *
import cast
EYE = (-.55, .28, 2.56); WHEEL = Vector((-.55, .90, 2.10)); TILT = Vector((0, -.80, .60)).normalized(); RIM = .225

def pistol(k='pistol', silenced=False, skin='gunmetal'):
    """Barrel along +y, grip down, the hand's middle at the origin."""
    with new() as n:
        kind(k); cube(-.014, .014, -.055, .135, .045, .078, skin, .004); cube(-.0125, .0125, -.045, .125, .026, .046, 'black', .003); prism([(-.052, .03), (.004, .03), (-.012, -.075), (-.066, -.068)], 'x', -.0145, .0145, 'black', .005); ring((0, .03, .012), (1, 0, 0), .021, .0032, 'black', k=20); cube(-.003, .003, .015, .024, .004, .026, 'black', .001); cube(-.003, .003, -.05, -.04, .078, .086, 'black', .001); cube(-.002, .002, .12, .128, .078, .087, 'black', .001)
        for i in range(6): cube(-.0147, .0147, -.047 + i * .007, -.044 + i * .007, .05, .074, 'black', 0)
        rod((0, .13, .062), (0, .142, .062), .008, 'black')
        if silenced: lathe((0, .138, .062), (0, .325, .062), [(0, .012), (.02, .0165), (.97, .0165), (1, .013)], 'gunmetal'); [ring((0, .17 + i * .035, .062), (0, 1, 0), .0166, .0012, 'black', k=24) for i in range(4)]; rod((0, .3245, .062), (0, .3262, .062), .007, 'black')
    return group(n.objs, k)

def shotgun(k='shotgun'):
    """Muzzle along +y, the trigger hand at the origin."""
    with new() as n:
        kind(k); rod((0, .16, .062), (0, .72, .062), .0125, 'gunmetal'); rod((0, .16, .032), (0, .62, .032), .0135, 'gunmetal'); cube(-.019, .019, -.02, .18, .02, .078, 'gunmetal', .006); lathe((0, .3, .032), (0, .5, .032), [(0, .02), (.04, .0235), (.96, .0235), (1, .02)], 'wood')
        for i in range(9): ring((0, .32 + i * .02, .032), (0, 1, 0), .0236, .0022, 'black', k=24)
        prism([(-.02, .07), (-.02, .022), (-.11, -.045), (-.36, -.085), (-.36, .04), (-.12, .045)], 'x', -.017, .017, 'wood', .01); cube(-.018, .018, -.375, -.36, -.086, .041, 'rubber', .004); ring((0, .03, .006), (1, 0, 0), .024, .0032, 'black', k=20); cube(.0185, .0205, .05, .12, .04, .065, 'steel', .001); rod((0, .7, .075), (0, .7, .082), .003, 'copper'); cube(-.006, .006, .6, .62, .03, .062, 'gunmetal', .002)
    return group(n.objs, k)

def bat(k='bat'):
    with new() as n: kind(k); lathe((0, 0, -.12), (0, 0, .72), [(0, .02), (.012, .024), (.025, .022), (.04, .0145), (.3, .0155), (.52, .025), (.75, .033), (.95, .0335), (.985, .028), (1, .012)], 'batwood'); lathe((0, 0, -.085), (0, 0, .15), [(0, .0165), (1, .0172)], 'black'); [ring((0, 0, -.07 + i * .022), (.12, 0, 1), .0174, .0014, 'rubber', k=24) for i in range(10)]
    return group(n.objs, k)

def knife(k='knife'):
    with new() as n: kind(k); prism([(-.055, -.012), (.055, -.014), (.055, .014), (-.055, .013)], 'x', -.009, .009, 'black', .004); cube(-.011, .011, .054, .063, -.024, .022, 'gunmetal', .002); prism([(.062, -.014), (.2, -.012), (.245, .012), (.062, .015)], 'x', -.0022, .0022, 'steel', .0008)
    return group(n.objs, k)

def crack(at, normal, size=.5, seed=1, up=(0, 0, 1)):
    """A bullet hole in glass, as a picture with holes."""
    from PIL import Image, ImageDraw, ImageFilter
    r = random.Random(seed); n = 768; im = Image.new('L', (n, n)); d = ImageDraw.Draw(im); c = n / 2; arms = [i / 17 * math.tau + r.uniform(-.12, .12) for i in range(17)]; far = [r.uniform(.28, .49) * n for _ in arms]
    def spot(i, q): a = arms[i % 17] + math.sin(q * .021 + i) * .06; return c + math.cos(a) * q, c + math.sin(a) * q
    for i in range(17): d.line([spot(i, q) for q in np.linspace(9, far[i], 14)], fill=235, width=2)
    for k, q in enumerate((26, 44, 68, 100, 145, 200)):
        for i in range(17):
            if q < min(far[i], far[(i + 1) % 17]) and r.random() < .92 - k * .1: d.line([spot(i, q * r.uniform(.92, 1.08)), spot(i + 1, q * r.uniform(.92, 1.08))], fill=210 - k * 22, width=2)
    for _ in range(150): a, q = r.uniform(0, math.tau), abs(r.gauss(0, 26)); x, y = c + math.cos(a) * q, c + math.sin(a) * q; d.polygon([(x + r.uniform(-9, 9), y + r.uniform(-9, 9)) for _ in range(3)], fill=int(r.uniform(90, 220)))
    d.ellipse([c - 8, c - 8, c + 8, c + 8], fill=0); im = Image.blend(im, im.filter(ImageFilter.GaussianBlur(5)), .25); f = os.path.join(WORK, f'crack{seed}.png'); Image.merge('RGBA', [Image.new('L', (n, n), 255)] * 3 + [im]).save(f)
    m = bpy.data.materials.new('crack'); N, L = nodes(m); t = node(N, L, 'ShaderNodeTexImage'); t.image = bpy.data.images.load(f, check_existing=False); p = N['Principled BSDF']; p.inputs['Base Color'].default_value = (.85, .92, .95, 1); p.inputs['Roughness'].default_value = .25; L.new(t.outputs[1], p.inputs['Alpha']); p.inputs['Emission Color'].default_value = (.7, .85, 1, 1); p.inputs['Emission Strength'].default_value = .12
    z = Vector(normal).normalized(); x = Vector(up).cross(z).normalized(); y = z.cross(x); h = size / 2; o = raw('crack', [(-h, -h, 0), (h, -h, 0), (h, h, 0), (-h, h, 0)], [(0, 1, 2, 3)], m, M=basis(at, x, y, z)); u = o.data.uv_layers.new(); 
    for i, q in enumerate(((0, 0), (1, 0), (1, 1), (0, 1))): u.data[i].uv = q
    o.visible_shadow = False; return tag(o, 'crack')

def wheel_(c, r=.52, w=.28, out=1):
    x, y, z = c; lathe((x - w / 2, y, z), (x + w / 2, y, z), [(0, r * .62), (.02, r * .93), (.12, r), (.88, r), (.98, r * .93), (1, r * .62)], 'tyre', 48)
    for k in range(5): ring((x - w * .3 + k * w * .15, y, z), (1, 0, 0), r, .006, 'black', k=48)
    f = x + out * w * .42; lathe((f, y, z), (f + out * .05, y, z), [(0, r * .6), (.6, r * .56), (1, r * .2)], 'chrome', 40); rod((f, y, z), (f + out * .13, y, z), r * .17, 'chrome')
    for k in range(10): a = k / 10 * math.tau; rod((f + out * .02, y + math.cos(a) * r * .4, z + math.sin(a) * r * .4), (f + out * .055, y + math.cos(a) * r * .4, z + math.sin(a) * r * .4), .018, 'chrome', seg=8)

def mirror(c, w, h, eye, target, arm_to, kind_='mirror', curve=2.2):
    """A real one: turned so that the eye sees the target in its middle, and slightly bulged."""
    c = Vector(c); n = ((Vector(eye) - c).normalized() + (Vector(target) - c).normalized()).normalized(); x = Vector((0, 0, 1)).cross(n).normalized(); y = n.cross(x); M = basis(c, x, y, n); v, f = [], []; k = 24; lift = (w * w + h * h) / 8 / curve + .001
    for i in range(k + 1):
        for j in range(k + 1): a, b = (i / k - .5) * w, (j / k - .5) * h; v.append((a, b, lift - (a * a + b * b) / (2 * curve)))
    for i in range(k):
        for j in range(k): q = i * (k + 1) + j; f.append((q, q + k + 1, q + k + 2, q + 1))
    kind('mirror'); raw('mirror', v, f, 'mirror', True, M); o = cube(-w / 2 - .022, w / 2 + .022, -h / 2 - .022, h / 2 + .022, -.05, -.012, 'black', .018); o.matrix_world = M @ Matrix.Translation((0, 0, -.031))
    for a, b, p, q in ((-1, 0, .022, h / 2 + .02), (1, 0, .022, h / 2 + .02), (0, -1, w / 2 + .02, .022), (0, 1, w / 2 + .02, .022)): o = cube(-p / 2 - (0 if a else p / 2), p / 2 + (0 if a else p / 2), -q / 2 - (0 if b else q / 2), q / 2 + (0 if b else q / 2), -.03, .02 + lift, 'chrome', .006); o.matrix_world = M @ Matrix.Translation((a * (w / 2 + .008), b * (h / 2 + .008), -.012))
    kind('truck')
    for s in (-1, 1): b = M @ Vector((0, s * (h * .5 + .03), -.02)); pipe([b, b + Vector((0, 0, s * .04)), Vector(arm_to) + Vector((0, 0, s * (h * .5 + .07)))], .013, 'chrome', smooth=False)
    return M

def cab(inside=False, target_l=(-1.5, -7, 2.9), target_r=(1.6, -9, 2.6), door_open=False, power=True, broken=False):
    kind('truck'); P = 'truck'
    # shell: floor, roof, back, pillars, doors, so that one can sit in it
    cube(-1.12, 1.12, -.62, 1.72, 1.12, 1.24, 'black', .02); prism([(-.62, 3.02), (1.36, 3.02), (1.46, 3.07), (1.38, 3.2), (.9, 3.27), (-.5, 3.27), (-.64, 3.18)], 'x', -1.13, 1.13, P, .05); cube(-1.12, 1.12, -.66, -.56, 1.2, 3.1, P, .03)
    for s in (-1, 1):
        pipe([(s * 1.075, 1.83, 2.14), (s * 1.07, 1.62, 2.66), (s * 1.06, 1.42, 3.06)], .048, 'black' if inside else P, smooth=False); cube(s * 1.09 - .045, s * 1.09 + .045, -.62, -.06, 1.2, 3.08, P, .02); cube(s * 1.10 - .05, s * 1.10 + .05, 1.34, 1.84, 1.2, 2.12, P, .02)
        cube(s * 1.105 - .03, s * 1.105 + .03, -.62, 1.4, 3.0, 3.1, P, .02); cube(s * .9 - .2, s * .9 + .2, 1.6, 2.1, 1.0, 2.1, P, .04)
        with new() as d:
            cube(s * 1.10 - .045, s * 1.10 + .045, -.05, 1.33, 1.22, 2.14, P, .025); cube(s * 1.05 - .02, s * 1.05 + .02, .0, 1.3, 1.3, 2.16, 'vinyl', .02); cube(s * 1.07 - .055, s * 1.07 + .055, -.05, 1.33, 2.10, 2.17, 'black', .02); cube(s * 1.02 - .05, s * 1.02 + .05, .2, .95, 1.86, 1.95, 'dash', .03); cube(s * 1.03 - .02, s * 1.03 + .02, .98, 1.18, 1.95, 1.99, 'chrome', .008)
            pipe([(s * 1.09, -.04, 2.14), (s * 1.075, -.04, 3.0), (s * 1.075, 1.36, 3.0)], .022, 'black', smooth=False); cube(s * 1.155 - .012, s * 1.155 + .012, .05, .2, 1.92, 1.96, 'chrome', .008); cube(s * 1.15 - .006, s * 1.15 + .006, .0, 1.28, 1.72, 1.78, 'chrome', .004)
            words('IRON MULE', .15, (s * 1.152, .64, 1.56), (90, 0, 90 * s), 'white', 'Anton.ttf', .002)
            if not (broken and s < 0): raw('pane', [(s * 1.09, -.04, 2.14), (s * 1.09, 1.7, 2.14), (s * 1.08, 1.5, 2.7), (s * 1.075, 1.38, 3.0), (s * 1.075, -.04, 3.0)], [(0, 1, 2, 3, 4)], 'glass')['kind'] = 'glass'
            else:
                r = random.Random(4)
                for i in range(26):  # what's left of the window
                    side = i % 3; a = r.random()
                    if side == 0: p, q = (-.04 + a * 1.37, 2.15), (0, r.uniform(.03, .17))
                    elif side == 1: p, q = (-.03, 2.15 + a * .85), (r.uniform(.03, .13), r.uniform(-.03, .03))
                    else: p, q = (a * 1.2, 2.99), (r.uniform(-.03, .03), -r.uniform(.02, .10))
                    w = r.uniform(.03, .08); e = (w, 0) if side != 1 else (0, w); raw('shard', [(s * 1.085, p[0], p[1]), (s * 1.085, p[0] + e[0], p[1] + e[1]), (s * 1.085, p[0] + e[0] * .5 + q[0], p[1] + e[1] * .5 + q[1])], [(0, 1, 2)], 'glass')['kind'] = 'glass'
        if door_open and s < 0:
            g = group(d.objs, 'door'); piv = Matrix.Translation((s * 1.1, 1.36, 0)); g.matrix_world = piv @ Matrix.Rotation(math.radians(-62), 4, 'Z') @ piv.inverted()
        # steps, tank, stack, wheels
        cube(s * 1.05 - .16, s * 1.05 + .16, .1, 1.2, .55, .62, 'chrome', .015); cube(s * 1.02 - .14, s * 1.02 + .14, .1, 1.2, .88, .94, 'chrome', .015); lathe((s * .98, -1.3, .8), (s * .98, .0, .8), [(0, .24), (.02, .29), (.98, .29), (1, .24)], 'chrome', 40)
        lathe((s * 1.02, -.86, 1.1), (s * 1.02, -.86, 4.35), [(0, .075), (.18, .075), (.2, .11), (.62, .11), (.64, .075), (1, .075)], 'chrome', 32); pipe([(s * 1.02, -.86, 4.3), (s * 1.02, -.88, 4.45), (s * 1.02, -1.0, 4.55)], .075, 'chrome')
        a = np.linspace(-.35, math.pi + .1, 18); prism([(2.77 - math.cos(t) * .68, .56 + math.sin(t) * .74) for t in a] + [(2.77 - math.cos(t) * .60, .56 + math.sin(t) * .64) for t in a[::-1]], 'x', s * .6, s * 1.2, P, .015); wheel_((s * 1.0, 2.77, .52), out=s)
        cube(s * .93 - .11, s * .93 + .11, 3.42, 3.62, 1.1, 1.3, 'chrome', .04); lathe((s * .93, 3.6, 1.2), (s * .93, 3.65, 1.2), [(0, .085), (1, .075)], 'glow_white' if power else 'chrome', 24)
        cube(s * 1.0 - .03, s * 1.0 + .03, 2.0, 2.16, 1.9, 1.96, 'glow_amber' if power else 'orange', .01)
    raw('windshield', [(-1.06, 1.83, 2.14), (1.06, 1.83, 2.14), (1.04, 1.43, 3.05), (-1.04, 1.43, 3.05)], [(0, 1, 2, 3)], 'glass')['kind'] = 'glass'; cube(-.02, .02, 1.6, 1.66, 2.1, 3.06, 'black', .008, rot=(-24, 0, 0), at=(0, 1.635, 2.6)) if 0 else None
    # nose
    prism([(1.8, 1.0), (1.8, 2.13), (2.3, 2.12), (3.2, 2.0), (3.5, 1.88), (3.56, 1.7), (3.56, 1.0)], 'x', -.72, .72, P, .07); cube(-.66, .66, 3.5, 3.62, 1.05, 1.82, 'chrome', .04); [cube(x - .012, x + .012, 3.6, 3.65, 1.12, 1.76, 'black', .005) for x in np.linspace(-.56, .56, 15)]; cube(-1.22, 1.22, 3.66, 3.98, .52, .98, 'steel', .05)
    for x in (-.8, 0, .8): cube(x - .045, x + .045, 3.9, 4.02, .5, 1.75 if x else 1.5, 'gunmetal', .02)
    cube(-1.0, 1.0, 3.94, 4.04, 1.1, 1.17, 'gunmetal', .02); cube(-1.0, 1.0, 3.94, 4.04, 1.45, 1.52, 'gunmetal', .02); lathe((0, 3.35, 1.95), (0, 3.4, 2.12), [(0, .03), (.4, .012), (.7, .03), (1, .004)], 'chrome', 16); cube(-.72, .72, 1.84, 3.3, 2.05, 2.075, 'chrome', .004, rot=(-4.6, 0, 0), at=(0, 2.6, 2.085)) if 0 else None
    for x in (-.8, -.4, 0, .4, .8): cube(x - .05, x + .05, 1.2, 1.3, 3.22, 3.29, 'glow_amber' if power else 'orange', .02)
    cube(-.45, .45, -1.5, 1.8, .85, 1.12, 'black', .03); [wheel_((s * .92, y, .52), w=.42, out=s) for s in (-1, 1) for y in (-2.1, -3.25)]
    mirror((-1.62, 1.78, 2.50), .46, .70, EYE, target_l, (-1.13, 1.66, 2.5), curve=7); mirror((1.46, 2.9, 2.40), .36, .46, EYE, target_r, (1.0, 2.6, 2.1), curve=2.5)
    dash(inside, power)

def screen(power):
    from PIL import Image, ImageDraw, ImageFont
    im = Image.new('RGB', (680, 380), '#031016'); d = ImageDraw.Draw(im); F = lambda n, z: ImageFont.truetype(os.path.join(FONTS, n), z); c = '#59e0ff' if power else '#ff4a35'
    d.rectangle([14, 14, 665, 365], outline=c, width=4); d.text((40, 30), 'EMP ARMED' if power else 'EMP DEAD', font=F('BarlowCondensed-Bold.ttf', 64), fill=c); d.text((36, 92), '62' if power else '0', font=F('Anton.ttf', 170), fill='#ffffff' if power else c); d.text((236, 176), '%', font=F('Anton.ttf', 90), fill=c); d.text((350, 120), 'DETONATES', font=F('BarlowCondensed-Bold.ttf', 58), fill='#ff5a3c'); d.text((350, 176), 'BELOW 30 MPH' if power else '---', font=F('BarlowCondensed-Bold.ttf', 50), fill='#ff5a3c')
    for i in range(16): d.rectangle([40 + i * 38, 310, 40 + i * 38 + 28, 346], fill=c if i < 10 and power else '#0d2c38')
    f = os.path.join(WORK, f'emp{int(power)}.png'); im.save(f); m = bpy.data.materials.new('screen'); N, L = nodes(m); t = node(N, L, 'ShaderNodeTexImage'); t.image = bpy.data.images.load(f); p = N['Principled BSDF']; p.inputs['Base Color'].default_value = (0, 0, 0, 1); p.inputs['Roughness'].default_value = .12; L.new(t.outputs[0], p.inputs['Emission Color']); p.inputs['Emission Strength'].default_value = 1.5
    M = Matrix.Translation((.07, 1.14, 2.235)) @ Euler([math.radians(a) for a in (-14, 0, -8)]).to_matrix().to_4x4() @ Matrix.Translation((0, -.043, 0)); o = raw('screen', [(-.17, 0, -.095), (.17, 0, -.095), (.17, 0, .095), (-.17, 0, .095)], [(0, 1, 2, 3)], m, M=M); u = o.data.uv_layers.new()
    for i, q in enumerate(((0, 0), (1, 0), (1, 1), (0, 1))): u.data[i].uv = q

def dash(inside, power=True):
    kind('dash'); D = 'dash'
    prism([(1.06, 1.45), (1.06, 1.98), (1.12, 2.08), (1.3, 2.13), (1.82, 2.12), (1.82, 1.45)], 'x', -1.05, 1.05, D, .035); prism([(.98, 2.0), (1.0, 2.16), (1.1, 2.235), (1.36, 2.2), (1.4, 2.08)], 'x', -.86, -.24, D, .03)
    prism([(.9, 1.4), (.93, 1.95), (1.02, 2.06), (1.2, 2.06), (1.2, 1.4)], 'x', -.16, .34, D, .03)
    # dials
    q = (90 - 20, 0, 0)
    for x, r, a, big in ((-.68, .072, 208 if 0 else -52, 1), (-.42, .072, 30, 1), (-.55, .034, 10, 0)):
        c = Vector((x, .992, 2.125 if big else 2.17)); n = Vector((0, -.94, .34)); rod(c, c + n * .012, r, 'black', name='dial'); ring(c + n * .012, n, r, .005, 'chrome', k=40); e = n.cross(Vector((1, 0, 0))).normalized() * -1; X = Vector((1, 0, 0)); Y = n.cross(X).normalized()
        for k in range(11 if big else 5): t = math.radians(225 - k * (27 if big else 67)); u = X * math.cos(t) + Y * math.sin(t); pipe([c + n * .0135 + u * r * .74, c + n * .0135 + u * r * .9], .0016, 'glow_white' if 0 else 'signwhite', smooth=False)
        t = math.radians(225 - (74 / 100 * 270 if big else 120)) if power else math.radians(225); u = X * math.cos(t) + Y * math.sin(t); pipe([c + n * .016 - u * r * .12, c + n * .016 + u * r * .78], .0024, 'glow_red' if power else 'red', smooth=False)
    # radio, switches, vents
    cube(-.09, .27, .905, .95, 1.86, 1.95, 'black', .008, rot=(-6, 0, 0)); cube(-.05, .15, .895, .92, 1.885, 1.925, 'glow_screen', .003, rot=(-6, 0, 0)); [rod((x, .915, 1.905), (x, .885, 1.905), .014, 'chrome') for x in (.19, .235)]; [cube(x, x + .03, .905, .935, 1.78, 1.82, 'black', .006) for x in np.arange(-.09, .25, .05)]
    for x in (.45, .9): cube(x - .1, x + .1, 1.03, 1.08, 1.86, 1.96, 'black', .01); [cube(x - .095, x + .095, 1.02, 1.035, 1.875 + i * .02, 1.881 + i * .02, 'plastic', .001) for i in range(4)]
    # the EMP's own remote, taped to the dash: the picture goes on in the HUD
    kind('device'); cube(-.12, .26, 1.1, 1.18, 2.12, 2.35, 'black', .015, rot=(-14, 0, -8), at=(.07, 1.14, 2.235)); screen(power); pipe([(.2, 1.2, 2.14), (.3, 1.3, 2.13), (.42, 1.25, 2.13), (.5, 1.12, 2.06), (.44, 1.0, 1.8), (.3, .92, 1.7)], .006, 'red'); pipe([(.18, 1.2, 2.14), (.28, 1.36, 2.13), (.5, 1.36, 2.13), (.62, 1.1, 2.04), (.5, .98, 1.7)], .006, 'copper')
    # the wheel
    kind('wheel'); ring(WHEEL, TILT, RIM, .0165, 'black', k=80); X = Vector((1, 0, 0)); Y = TILT.cross(X)
    for a in (200, 340, 90): t = math.radians(a - 4); u = X * math.cos(t) + Y * math.sin(t); pipe([WHEEL - TILT * .03, WHEEL - TILT * .018 + u * RIM * .5, WHEEL + u * RIM], .011, 'chrome')
    lathe(WHEEL - TILT * .05, WHEEL + TILT * .012, [(0, .055), (.7, .055), (1, .045)], 'black', 32); rod(WHEEL - TILT * .02, WHEEL - TILT * .5, .032, 'black'); pipe([WHEEL - TILT * .14, WHEEL - TILT * .13 + Vector((.2, -.02, .05))], .007, 'chrome', smooth=False)
    # seats, stick, roof, mic
    kind('seat')
    for x in (-.55, .6): cube(x - .27, x + .27, -.32, .3, 1.5, 1.68, 'vinyl', .06); (cube(x - .26, x + .26, -.5, -.34, 1.62, 2.4, 'vinyl', .06, rot=(8, 0, 0)), cube(x - .13, x + .13, -.52, -.42, 2.42, 2.62, 'vinyl', .04)) if not (inside and x < 0) else None
    kind('dash'); pipe([(-.12, .8, 1.3), (-.14, .72, 1.7), (-.13, .66, 1.98)], .012, 'chrome'); lathe((-.13, .665, 1.95), (-.13, .65, 2.04), [(0, .018), (.4, .03), (.8, .028), (1, .012)], 'black', 24)
    cube(-1.05, 1.05, -.55, 1.38, 2.985, 3.02, 'dash', .01); [cube(x - .3, x + .3, 1.2, 1.4, 2.90, 2.925, 'vinyl', .01, rot=(18, 0, 0), at=(x, 1.2, 2.955)) for x in (-.55, .55)]
    cube(.0, .3, 1.1, 1.3, 2.93, 3.0, 'black', .01)
    # what's lying about: shells, bandage, a coffee, a dangling photo
    kind('stuff'); cube(.52, .66, 1.38, 1.47, 2.125, 2.19, 'red', .005, rot=(0, 0, 14)); [rod((.7 + i * .035, 1.33 + (i % 2) * .05, 2.137), (.76 + i * .035, 1.36 + (i % 2) * .05, 2.137), .0105, 'red', seg=16) for i in range(3)]; lathe((.36, 1.44, 2.125), (.36, 1.44, 2.19), [(0, .038), (1, .038)], 'gauze', 32); cube(.335, .385, 1.4, 1.403, 2.15, 2.166, 'red', 0); cube(.352, .368, 1.4, 1.403, 2.133, 2.183, 'red', 0)

def trailer(power=True):
    kind('trailer'); x, y0, y1, z0, z1 = 1.3, -13.6, -1.5, 1.18, 4.0
    cube(-x, x, y0, y1, z0, z1, 'trailer', .02)
    for s in (-1, 1):
        for y in np.arange(y0 + .3, y1, .42): cube(s * x - .018, s * x + .018, y - .035, y + .035, z0 + .14, z1 - .14, 'trailer', .008)
        cube(s * (x + .02) - .03, s * (x + .02) + .03, y0, y1, z1 - .12, z1 + .03, 'trailer_rail', .012); cube(s * (x + .02) - .03, s * (x + .02) + .03, y0, y1, z0 - .06, z0 + .12, 'trailer_rail', .012)
        for y in np.arange(y0 + .1, y1, .14): rod((s * (x + .048), y, z1 - .045), (s * (x + .058), y, z1 - .045), .011, 'trailer_rail', seg=8) if y > -9 else None
        for y in np.linspace(y0 + .2, y1 - .2, 7): cube(s * (x + .05) - .015, s * (x + .05) + .015, y - .06, y + .06, z0 + .0, z0 + .06, 'glow_amber' if power else 'orange', .008)
        cube(s * (x + .036) - .006, s * (x + .036) + .006, -9.15, -5.78, 2.12, 3.2, 'signwhite', .002); words('HALCYON', 1.12, (s * (x + .044), -7.45, 2.80), (90, 0, 90 * s), 'red', 'Anton.ttf', .002); words('MEDICAL SUPPLY', .3, (s * (x + .044), -7.45, 2.32), (90, 0, 90 * s), 'carblack', 'Anton.ttf', .002)
        for y in (-11.4, -12.6): wheel_((s * .98, y, .52), w=.5, out=s)
        cube(s * 1.12 - .02, s * 1.12 + .02, -10.4, -4.4, .55, .9, 'trailer_rail', .01); [cube(s * 1.12 - .02, s * 1.12 + .02, y - .03, y + .03, .55, 1.2, 'trailer_rail', .01) for y in (-10.2, -8, -6, -4.6)]
        # rungs up the front corner
        for z in np.arange(1.45, 3.9, .32): pipe([(s * (x + .03), -1.66, z), (s * (x + .10), -1.66, z), (s * (x + .10), -2.0, z), (s * (x + .03), -2.0, z)], .013, 'trailer_rail', smooth=False)
    # what's inside shows: seams and a hatch that glow
    kind('emp'); cube(-.55, .55, -5.6, -4.5, z1, z1 + .05, 'trailer_rail', .012); [cube(-.45, .45, y - .03, y + .03, z1 + .045, z1 + .062, 'glow_blue' if power else 'black', .004) for y in np.linspace(-5.4, -4.7, 5)]
    cube(-.1, .1, y0 - .02, y0 + .02, z0 + .1, z1 - .1, 'glow_blue' if power else 'black', .002) if 0 else None

def back(power, open_=False):
    kind('trailer')
    for s in (-1, 1):
        with new() as d: cube(s * .03, s * 1.27, -13.66, -13.60, 1.25, 3.93, 'trailer', .02); [cube(s * .35 + i * s * .55 - .012, s * .35 + i * s * .55 + .012, -13.70, -13.66, 1.3, 3.9, 'trailer_rail', .006) for i in range(2)]
        if open_: g = group(d.objs); p = Matrix.Translation((s * 1.28, -13.63, 0)); g.matrix_world = p @ Matrix.Rotation(math.radians(s * 115 * (1 if s > 0 else 1)), 4, 'Z') @ p.inverted()
        cube(s * 1.0 - .12, s * 1.0 + .12, -13.72, -13.62, 1.0, 1.12, 'glow_red' if power else 'red', .02)
