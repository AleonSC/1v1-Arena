"""The third look: the hall as it is now, only with a dish more than twice as wide, in the game's own shiny style.
python3 hall.py stadium-play [scale] [samples]   writes OUT/stadium-play.npz (light, as it is) for finish() here; the stadium-cut comes first, it is on the big screens."""
from scene import *

GAPS, HALF, DECK = (90, 208, 332), 11, -1.8
floor_ = lambda r: .020 * r * r
def smooth(a, b, v): t = np.clip((v - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)


def lathe(rows, mat, col, a0=0, a1=360, m=Matrix(), glow=0.0, n=None, soft=False):
    """A profile of (radius, height), run round from a0 to a1."""
    n = n or max(6, int((a1 - a0) / 2)); k = np.radians(np.linspace(a0, a1, n + 1)); r, z = np.array(rows, float).T; v = np.stack([np.outer(r, np.cos(k)), np.outer(r, np.sin(k)), np.outer(z, 1 + 0 * k)], -1).reshape(-1, 3); w = n + 1; f = [(i * w + j, i * w + j + 1, (i + 1) * w + j + 1, (i + 1) * w + j) for i in range(len(rows) - 1) for j in range(n)]; return mesh(v, f, lin(rgb(col)), m, mat, soft, glow=glow, name='lathe')


METAL, PLASTIC, GLOW, DARK = (lambda: material(.80, 1.0)), (lambda: material(.70)), (lambda: material(.5, 0, 2.6)), (lambda: material(.55, .3))


def dish():
    n, m = 1080, 260; r = np.linspace(0, 11.02, m + 1); a = np.arange(n) * math.tau / n; R, A = np.meshgrid(r, a, indexing='ij'); x, y = R * np.cos(A), R * np.sin(A); v = np.stack([x, y, floor_(R)], -1).reshape(-1, 3); j = np.arange(m)[:, None] * n; i = np.arange(n); nx = (i + 1) % n; q = np.stack([j + i, j + nx, j + n + nx, j + n + i], -1).reshape(-1, 4)
    c = v[q].mean(1); rr, t = np.hypot(c[:, 0], c[:, 1]), np.degrees(np.arctan2(c[:, 1], c[:, 0])); line = lambda at, w: smooth(w + .03, w - .03, np.abs(rr - at))[:, None]; mix = lambda p, s, k: p * (1 - k) + s * k
    vane = np.abs((t / 360 * 24 + rr * .26) % 1 - .5) * 2; col = mix(np.array((.022, .035, .075)), np.array((.055, .090, .180)), smooth(.47, .53, vane)[:, None]); col = np.where((rr < 2.3)[:, None], (.02, .028, .05), col); col = mix(col, np.array((.13, .15, .21)), smooth(8.3, 8.34, rr)[:, None]); plate = np.abs((t / 360 * 36) % 1 - .5) * 2; col = np.where(((rr > 8.4) & (plate > .985))[:, None], (.03, .035, .05), col)
    white, cyan, amber = np.array((.75, .84, 1.)), np.array((.18, .70, 1.)), np.array((.95, .42, .06)); col = mix(col, white, np.clip(line(2.3, .05) + line(8.3, .07) + line(5.6, .025) * .7, 0, 1)); star = np.cos(np.radians(t * 3 - 90)) * .5 + .5; col = mix(col, amber, (smooth(.04, -.04, rr - (.5 + 1.3 * star ** 5)) * (1 - smooth(.32, .28, rr)))[:, None])
    gap = np.min([np.abs((t - g + 180) % 360 - 180) for g in GAPS], 0); stripe = np.abs(((np.radians(t) * 6 + rr * .4) * 1.6) % 1 - .5) * 2; col = mix(col, mix(np.array((.02, .02, .03)), amber, smooth(.46, .54, stripe)[:, None]), (smooth(12, 11.6, gap) * smooth(9.6, 9.64, rr))[:, None]); glow = (line(5.6, .025) + line(8.3, .02))[:, 0] * .8; ring = line(6.95, .05)[:, 0] * (np.abs((t / 360 * 12) % 1 - .5) < .33); col = mix(col, cyan, ring[:, None]); glow = np.maximum(glow, ring)
    mesh(v, q, None, mat=material(.74, .25, 2.5), smooth=True, corner=np.repeat(np.concatenate([col, glow[:, None]], 1), 4, 0), ident=GROUND, name='floor')
    e = floor_(11)
    for i, g in enumerate(GAPS):
        a, b = g + HALF, (GAPS + (GAPS[0] + 360,))[i + 1] - HALF; lathe([(11, e - .1), (11.02, e + .62), (11.10, e + .78), (11.25, e + .84), (11.75, e + .84), (11.95, e + .72), (12.0, e + .5), (12.0, e - .3)], PLASTIC(), '#59647e', a, b); lathe([(10.985, e + .30), (10.965, e + .33), (10.965, e + .43), (10.985, e + .46)], GLOW(), '#bfe4ff', a + .4, b - .4, glow=1); lathe([(11.36, e + .845), (11.38, e + .87), (11.62, e + .87), (11.64, e + .845)], material(.3), '#2a2f3c', a + .5, b - .5)
        lathe([(12.0, e + .3), (13.0, e - .1), (13.7, e - 1.2), (14.0, DECK + .5), (14.1, DECK)], DARK(), '#2c3448', a - 1, b + 1); lathe([(13.02, e - .06), (13.12, e - .08), (13.22, e - .3), (13.12, e - .3)], METAL(), '#e6b54a', a + 1, b - 1)
        for t in (a - .5, b + .5): p = move((11.5 * math.cos(math.radians(t)), 11.5 * math.sin(math.radians(t)), 0)); lathe([(.42, e - .6), (.42, e + 1.0), (.34, e + 1.15), (0.01, e + 1.18)], METAL(), '#707b8d', m=p, n=24); lathe([(.27, e + 1.16), (.24, e + 1.38), (.01, e + 1.46)], GLOW(), '#ff7a2a', m=p, n=20, glow=1)
        a, b = g - HALF, g + HALF; lathe([(11, e), (11.4, e - .05), (12, e - .4), (12.8, e - 1.8), (13.7, DECK + .1), (14.1, DECK)], DARK(), '#171b26', a, b)
        for r0 in (11.2, 11.7): lathe([(r0, e + .02 - (r0 - 11) ** 2 * .3), (r0 + .16, e + .01 - (r0 - 10.84) ** 2 * .3)], GLOW(), '#ff5a2a', a + 1, b - 1, glow=1)
    # what there is to hit and to ride: bumpers, and rails that lead up and let go
    for x, y, col in ((-5.6, 4.6, '#ff5a3c'), (6.4, -4.0, '#39c4ff'), (1.2, 7.2, '#ffc63a'), (-7.0, -4.4, '#39c4ff')):
        p = move((x, y, floor_(math.hypot(x, y)))); lathe([(.95, 0), (.95, .16), (.78, .22), (.62, .24)], METAL(), '#9aa6b8', m=p, n=40); lathe([(.62, .2), (.70, .5), (.62, .8)], material(.3), '#1c2130', m=p, n=40, soft=True); lathe([(.72, .42), (.76, .5), (.72, .58)], GLOW(), col, m=p, n=40, glow=1); lathe([(.86, .78), (.88, .92), (.74, 1.06), (.01, 1.12)], PLASTIC(), '#e8edf6', m=p, n=40, soft=True); lathe([(.50, 1.09), (.50, 1.13), (.01, 1.15)], GLOW(), col, m=p, n=40, glow=.8)
    for a0, a1, r0 in ((108, 156, 7.7), (-18, 34, 7.9)):
        k = np.radians(np.linspace(a0, a1, 60)); up = np.linspace(0, 1, 60); h = 1.15 * np.sin(np.pi * np.clip(up * .62, 0, 1)) ** 1.4; z = floor_(r0) + .06 + h
        for d, col, mat, w, g in ((0, '#c4d0e2', METAL(), .10, 0), (.62, '#c4d0e2', METAL(), .10, 0), (.31, '#39c4ff', GLOW(), .05, 1)):
            mid = np.stack([(r0 + d) * np.cos(k), (r0 + d) * np.sin(k), z - (.05 if g else 0)], 1); s = np.linspace(0, math.tau, 9)[:-1]; out = np.stack([np.cos(k), np.sin(k), 0 * k], 1); v = (mid[:, None] + w * (np.cos(s)[None, :, None] * out[:, None] + np.sin(s)[None, :, None] * np.array((0, 0, 1)))).reshape(-1, 3); mesh(v, [(i * 8 + j, i * 8 + (j + 1) % 8, (i + 1) * 8 + (j + 1) % 8, (i + 1) * 8 + j) for i in range(59) for j in range(8)], lin(rgb(col)), mat=mat, smooth=True, glow=g)
        for i in range(8, 60, 12): p = move((mid[i, 0], mid[i, 1], floor_(r0))); lathe([(.10, 0), (.07, h[i] + .05)], METAL(), '#707b8d', m=p, n=10)


def stadium(screens=True):
    dish(); big = Matrix.Scale(2.4, 4)
    for f in ('Hall', 'Crowd'): model(f, big, skip=() if f == 'Crowd' else ('One', 'Two'), glow=1.1)
    for deg, c in ((150, RED), (30, BLUE)):
        p = move((13.6 * math.cos(math.radians(deg)), 13.6 * math.sin(math.radians(deg)), 0)); lathe([(1.75, DECK), (1.55, 3.6), (1.95, 3.9), (1.95, 4.1), (1.85, 4.18), (.01, 4.18)], DARK(), '#3a445c', m=p, n=48); lathe([(1.96, 3.94), (2.0, 4.0), (1.96, 4.06)], GLOW(), c, m=p, n=48, glow=1); lathe([(1.45, 4.185), (1.55, 4.19), (1.62, 4.185)], GLOW(), c, m=p, n=48, glow=.7)
    r = np.random.RandomState(6); v, f, c = [], [], []; b = np.array([(1, 0, 0), (0, 1, 0), (-1, 0, 0), (0, -1, 0), (0, 0, 2.4), (0, 0, -2.4)]) * .085; tri = [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (1, 0, 5), (2, 1, 5), (3, 2, 5), (0, 3, 5)]
    for i in range(700): row = r.randint(6); q = 2.4 * (11.15 + row * 1.25) + r.uniform(-.4, .4); a = math.radians(r.uniform(-22, 202)); p = np.array((q * math.cos(a), q * math.sin(a), DECK + .5 + row * 1.73 + r.uniform(2.0, 2.9))); n = len(v); v += list(b @ np.array(turn(r.uniform(-30, 30), r.uniform(-30, 30)).to_3x3()) + p); f += [tuple(n + k for k in t) for t in tri]; c += [lin(rgb(RED if math.cos(a) < r.uniform(-.7, .7) else BLUE))] * 8
    mesh(v, f, np.array(c), mat=GLOW(), glow=1, name='sticks')
    for x, y, yaw, w in ((0, 34, 0, 12.5), (-17, 30, 28, 11), (17, 30, -28, 11)):
        m = move((x, y, 10.2)) @ turn(-5, 0, yaw); h = w * 9 / 16; mesh([(-w / 2 - .4, .2, -h / 2 - .4), (w / 2 + .4, .2, -h / 2 - .4), (w / 2 + .4, .2, h / 2 + .4), (-w / 2 - .4, .2, h / 2 + .4)], [(0, 1, 2, 3)], (.02, .025, .04), m, METAL()); me = bpy.data.meshes.new('screen'); me.from_pydata([(-w / 2, 0, -h / 2), (w / 2, 0, -h / 2), (w / 2, 0, h / 2), (-w / 2, 0, h / 2)], [], [(0, 1, 2, 3)]); uv = me.uv_layers.new(); uv.data.foreach_set('uv', (0, 0, 1, 0, 1, 1, 0, 1)); t = bpy.data.materials.new('screen'); t.use_nodes = True; nt = t.node_tree; e = nt.nodes['Principled BSDF']; e.inputs['Base Color'].default_value = (0, 0, 0, 1); i = nt.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(os.path.join(W, 'screen.png')); nt.links.new(i.outputs[0], e.inputs['Emission Color']); e.inputs['Emission Strength'].default_value = 1.0; o = bpy.data.objects.new('screen', me); o.matrix_world = m; me.materials.append(t); bpy.context.scene.collection.objects.link(o)
    for at, to, power, size, c in (((-9, -13, 17), (-1, 0, 0), 2300, 5, (1, .95, .88)), ((11, 13, 16), (1, 0, 1), 1900, 5, (.60, .78, 1)), ((-12, 14, 14), (-3, 0, 2), 1500, 4, (.72, .84, 1)), ((0, 0, 24), (0, 0, 0), 1500, 7, (1, 1, 1)), ((0, 18, 13), (0, 34, 4), 1300, 9, (.45, .6, 1))): lamp('key', 'AREA', at, power, c, to, size)
    return lambda x, y: floor_(math.hypot(x, y)), lambda deg, r: (r * math.cos(math.radians(deg)), r * math.sin(math.radians(deg)))


def beams(f, a, b, names, power=300):
    for (p, n) in ((a, names[0]), (b, names[1])): lamp('own', 'POINT', (*p, f(*p) + 2.4), power, lin(rgb(SHINE[n])), size=.5)


def stadium_play():
    f, on = stadium(); a, b = (-3.3, -.9), (3.7, 1.3); fighter(f, 0, 'Stag', a, 18, 'Saw', 'Flat'); fighter(f, 1, 'Mammoth', b, 200, 'Iron', 'Round'); trail(f, a, 55, 9, 105, .22, lin(rgb(RED)), glow=.8); trail(f, b, 238, 9, 100, .22, lin(rgb(BLUE)), glow=.8); beams(f, a, b, ('Stag', 'Mammoth'))
    SPOTS['red'] = stand(0, on(150, 13.6), -48, 'attack', z=4.18); SPOTS['blue'] = stand(1, on(30, 13.6), 228, 'ready', z=4.18); camera((0, -19.5, 7.9), (0, 2.0, 3.8), 56)


def stadium_shout():
    f, on = stadium(); a, b = (.1, -.3), (2.35, .75); fighter(f, 0, 'Stag', a, 22, 'Saw', 'Flat', lean=(4, 13), big=2.1, high=1.25, pitch=20, back=1.5); fighter(f, 1, 'Mammoth', b, 200, 'Iron', 'Round', lean=(-3, -12), big=2.1, high=1.05, pitch=-14, back=1.5); trail(f, a, 24, 8, -30, .26, lin(rgb(RED)), glow=.8); trail(f, b, 204, 7, 45, .24, lin(rgb(BLUE)), glow=.8); beams(f, a, b, ('Stag', 'Mammoth'), 300)
    SPOTS['hit'] = V(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2, f(*a) + .5)); camera((1.6, -10.4, 2.7), (-1.6, 1.0, 2.6), 66, -4)


def stadium_cut():
    kid(0, pose(**{**SHOUT['attack'], **ATTACK}), move((-.66, .05, 0)) @ turn(z=304 + 90)); lamp('key', 'AREA', (-1.5, -3, 3), 170, (1, .95, .9), (-.5, 0, .9), 1.5); lamp('key', 'AREA', (2.5, 1.5, 1.8), 260, (.35, .65, 1), (-.6, 0, .8), 1); lamp('key', 'AREA', (-3, 1.6, 1.6), 260, (1, .45, .25), (-.6, 0, .8), 1); camera((.02, -1.62, .74), (-.10, 0, .84), 64, 5)


def shine(name, scale, samples):
    import OpenEXR
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.device = 'CPU'; s.render.resolution_x, s.render.resolution_y = int(1920 * scale), int(1080 * scale); s.render.threads_mode = 'FIXED'; s.render.threads = int(os.environ.get('THREADS', 4)); s.cycles.samples, s.cycles.use_denoising, s.cycles.max_bounces = samples, True, 4; s.cycles.sample_clamp_indirect = 3; s.render.film_transparent = name.endswith('cut')
    w = s.world = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.05, .06, .09, 1) if name.endswith('cut') else (.006, .008, .016, 1); s.render.image_settings.file_format = 'OPEN_EXR'; s.render.image_settings.color_mode = 'RGBA'; s.render.image_settings.color_depth = '32'; f = os.path.join(W, name + '.exr'); s.render.filepath = f; bpy.ops.render.render(write_still=True)
    c = OpenEXR.File(f).channels(); a = np.asarray((c.get('RGBA') or c.get('RGB')).pixels, np.float32); os.remove(f); from bpy_extras.object_utils import world_to_camera_view; out = {}
    for k, p in SPOTS.items(): q = world_to_camera_view(s, s.camera, V(p)); out['at_' + k] = np.array((q.x * 1920, (1 - q.y) * 1080))
    np.savez(os.path.join(W, name + '.npz'), light=a, **out)


if __name__ == '__main__':
    name = sys.argv[1]; new(); globals()[name.replace('-', '_')](); shine(name, float(sys.argv[2]) if len(sys.argv) > 2 else 1, int(sys.argv[3]) if len(sys.argv) > 3 else 64)
