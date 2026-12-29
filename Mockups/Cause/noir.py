"""Look 3: a cop show's opening titles, printed in five inks. Nothing has a color of its own until a light falls on it: the torch's shows
what it is, the cruiser's makes it red or blue, and the rest is night. Drawn flat from a few passes, with no outlines."""
from common import *
HEAD, SKIP = 1.30, ()
INK, NIGHT, DUSK, SKY = '#0b0c1a', '#151a38', '#232b5c', '#1a2150'
CREAM, YELLOW = '#fff0cf', '#ffc21a'
# What the torch can show.
SEEN = ['#fff0cf', '#f0b27a', '#c9763f', '#7a4326', '#3a2030', '#e5322d', '#2f6bff', '#8fa05a', '#c8a45c']
WAYS = {}  # the lamps, by whose light it is


def flat(kind, t): pass


def person(src, extra=()):
    """One of the game's own heads, round its middle."""
    p = Piece('Head'); p.part = 'Head'
    one = Piece('one'); one.bins = {k: b for k, b in src.bins.items() if k[0] in ('Head', *extra)}; one.gloss = {k: g for k, g in src.gloss.items() if k in one.bins}
    p.merge(one, M(0, -0.125, 0), part='Head')
    return dyed(p, RED)


def dyed(p, col):
    """What has the player's colour in the game has it here."""
    for (_, mat), b in p.bins.items():
        if mat == 'Team': b['c'] = [(*kit.rgb(col), *c[3:]) for c in b['c']]
    return p


def torso(who):
    p = Piece('Torso'); p.part = 'Torso'; cop = who == 'officer'
    p.soft([((0, 0.03, 0), (0.165, 0.12, 0.120)), ((0, 0.22, 0.004), (0.180, 0.18, 0.130)), ((-0.13, 0.42, 0), (0.13, 0.42, 0), 0.085, 0.085), ((0, 0.46, 0), (0, 0.60, 0), 0.056, 0.052)], 'Shirt', '#c8a45c' if cop else '#e5322d', voxel=0.010, faces=5000)
    tree = tree_of(p); on = lambda a, y, out=0.0: onto(tree, (0, y, 0), (math.sin(a), 0, math.cos(a)), out)
    if cop:
        for y, w in ((0.46, 0.016), (0.40, 0.020), (0.33, 0.025), (0.26, 0.030), (0.19, 0.028)): p.ball((0, 0, 0), (w, 0.046, 0.007), 'Shirt', '#17182c', seg=14, m=on(0, y))
        star = [((0.040 if i % 2 == 0 else 0.018) * math.sin(math.pi * i / 5), (0.040 if i % 2 == 0 else 0.018) * math.cos(math.pi * i / 5), 0.006) for i in range(10)]
        m = on(-0.6, 0.38, 0.003); p.mesh([m @ Vector(q) for q in star], [tuple(range(9, -1, -1))], 'Shirt', CREAM, smooth=0)
        p.lathe([(0.172, 0.0), (0.180, 0.006), (0.180, 0.046), (0.172, 0.052)], 'Leather', '#17182c', c=G(0, 0.035, 0), seg=36, caps=False, wave=lambda a, t: 1 - 0.24 * abs(math.sin(a)))
    else:
        for a, y, r in ((-0.55, 0.38, 0.036), (0.45, 0.30, 0.042), (-0.35, 0.18, 0.042), (0.9, 0.44, 0.032), (-1.15, 0.26, 0.042), (1.0, 0.15, 0.042), (0.2, 0.05, 0.036), (-1.0, 0.07, 0.036), (1.5, 0.30, 0.042), (-1.75, 0.38, 0.036)): flower(p, on(a, y, 0.001), r, CREAM, CREAM, kind='Shirt')
        for s in (-1, 1): p.mesh([G(0.010 * s, 0.49, 0.100), G(0.115 * s, 0.525, 0.030), G(0.080 * s, 0.40, 0.128)], [(0, 1, 2) if s > 0 else (2, 1, 0)], 'Shirt', CREAM, smooth=0)
    return p


def driver(): return {'Torso': torso('driver'), 'Head': person(people.driver())}
def officer():
    h = people.hat(); q = Piece('Hat'); q.part = 'Hat'; q.merge(h, M(0, -0.125, 0), part='Hat')
    return {'Torso': torso('officer'), 'Head': person(people.officer()), 'Hat': dyed(q, BLUE)}


def mitt(who, pose):
    """White gloves, and a sharp cuff."""
    def sleeve(p):
        r = kit.turn(90, 0, 0)
        p.lathe([(0.0, -0.075), (0.058, -0.075), (0.050, -0.006), (0.040, -0.004)], 'Shirt', '#e5322d' if who == 'driver' else '#2f6bff', m=r, seg=26, caps=False, smooth=30)
    return hand('Hand', pose, CREAM, kind='Moon', fat=0.0158, sleeve=sleeve, faces=6000)


package = props.package
CONES = {}


def beam(at_, way, who):
    way = Vector(way).normalized(); at_ = Vector(at_) + way * 0.20
    o = lamp('SPOT', at_, 60 if who == 'officer' else 26, '#ffffff', at_ + way, 0.0, 58 if who == 'officer' else 44); WAYS.setdefault('torch ' + who, []).append(o)
    if who == 'driver': CONES[who] = []; return o  # it would lie over everything
    p = Piece('Beam'); p.part = 'Beam'; n = 40; f = way; r = Vector((0, 1, 0)).cross(f).normalized(); u = f.cross(r); far = 1.0; w = far * math.tan(math.radians(29))
    p.mesh([G(*at_)] + [G(*(at_ + f * far + r * w * math.cos(math.tau * i / n) + u * w * math.sin(math.tau * i / n))) for i in range(n)], [(0, 1 + i, 1 + (i + 1) % n) for i in range(n)], 'Beam', '#ffffff', smooth=0)
    CONES[who] = shown(p); return o


def light():
    from_game('Bridge', ('Bridge', 'Banks', 'River'), keep=lambda c: c.length < 130)
    WAYS['inside'] = [lamp('POINT', (0.02, 1.38, 0.24), 10, '#ffffff', size=0.0)]
    WAYS['key'] = [lamp('SPOT', (-0.35, 1.75, 1.75), 30, '#ffffff', (-1.15, 1.22, 0.7), 0.0, 44)]
    WAYS['red'] = [lamp('SPOT', (-3.0, 1.6, -4.2), 700, '#ffffff', (-0.9, 1.1, 0.5), 0.0, 80)]
    WAYS['blue'] = [lamp('SPOT', (2.4, 2.0, -4.6), 700, '#ffffff', (0.0, 1.2, 0.4), 0.0, 80)]


def override(kind, what=None):
    m = bpy.data.materials.new('pass'); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N, l = t.nodes.new, t.links; o = N('ShaderNodeOutputMaterial')
    if kind == 'light': b = N('ShaderNodeBsdfDiffuse'); b.inputs[0].default_value = (1, 1, 1, 1); l.new(b.outputs[0], o.inputs[0]); return m
    e = N('ShaderNodeEmission'); l.new(e.outputs[0], o.inputs[0])
    if kind == 'col': c = N('ShaderNodeVertexColor'); c.layer_name = 'Col'; l.new(c.outputs[0], e.inputs[0])
    if kind == 'kind': c = N('ShaderNodeUVMap'); c.uv_map = 'Kind'; l.new(c.outputs[0], e.inputs[0])
    if kind == 'normal': c = N('ShaderNodeNewGeometry'); a = N('ShaderNodeVectorMath'); a.operation = 'MULTIPLY_ADD'; a.inputs[1].default_value = a.inputs[2].default_value = (0.5, 0.5, 0.5); l.new(c.outputs['Normal'], a.inputs[0]); l.new(a.outputs[0], e.inputs[0])
    return m


def shot(name, mat, size, tmp):
    sc, vl = bpy.context.scene, bpy.context.view_layer; vl.material_override = mat; r = sc.render; r.engine = 'CYCLES'; c = sc.cycles
    c.samples, c.use_denoising, c.max_bounces, c.use_adaptive_sampling, c.pixel_filter_type = 1, False, 0, False, 'BOX'; c.filter_width = 0.01
    r.resolution_x, r.resolution_y, r.resolution_percentage = *size, 100; sc.view_settings.view_transform = 'Raw'; r.use_persistent_data = True; r.film_transparent = True
    f = os.path.join(tmp, name + '.exr'); r.image_settings.file_format = 'OPEN_EXR'; r.image_settings.color_mode = 'RGBA'; r.image_settings.color_depth = '32'; r.filepath = f
    bpy.ops.render.render(write_still=True)
    im = bpy.data.images.load(f); im.colorspace_settings.name = 'Non-Color'; a = np.empty(size[0] * size[1] * 4, np.float32); im.pixels.foreach_get(a); bpy.data.images.remove(im)
    return a.reshape(size[1], size[0], 4)[::-1]


def rgb(h): return np.array(kit.rgb(h), np.float32)


def draw(path, samples):
    from PIL import Image
    from scipy.ndimage import gaussian_filter, map_coordinates
    who = 'officer' if path.endswith('officer.png') else 'driver'; size = (int(800 * Q) * 4, int(450 * Q) * 4); tmp = tempfile.mkdtemp(dir=WORK)
    import warnings; warnings.simplefilter('ignore'); sc = bpy.context.scene; sc.world = bpy.data.worlds.new('none'); sc.world.use_nodes = True; sc.world.node_tree.nodes['Background'].inputs[1].default_value = 0
    for q in CONES.values():
        for o in q: o.hide_render = True
    lamps = [o for v in WAYS.values() for o in v]
    def lit(*names):
        for o in lamps: o.hide_render = True
        for n in names:
            for o in WAYS.get(n, ()): o.hide_render = False
    lit(); col, kind, normal = (shot(k, override(k), size, tmp) for k in ('col', 'kind', 'normal')); white = override('light')
    L = {}
    for n in ('torch ' + who, 'inside', 'red', 'blue') + (('key',) if who == 'driver' else ()): lit(n); L[n] = shot(n.split()[0], white, size, tmp)[..., 0]
    for o in bpy.data.objects:
        if o.type == 'MESH' and o not in CONES[who]: o.is_holdout = True
    for o in CONES[who]: o.hide_render = False
    lit(); cone = shot('cone', override('col'), size, tmp)[..., 0] > 0.5
    for o in bpy.data.objects:
        if o.type == 'MESH': o.is_holdout = False

    h, w = col.shape[:2]; there = col[..., 3] > 0.5; k = np.rint(kind[..., 0]).astype(int); rnd = np.random.default_rng(5)
    srgb = np.where(col[..., :3] <= 0.0031308, col[..., :3] * 12.92, 1.055 * np.clip(col[..., :3], 1e-6, None) ** (1 / 2.4) - 0.055); lum = srgb @ np.array([0.3, 0.55, 0.15], np.float32)
    grit = gaussian_filter(rnd.normal(size=(h, w)).astype(np.float32), 1.3 * Q * 2 / 2); grit /= grit.std()
    is_ = lambda *names: np.isin(k, [KINDS[n][0] for n in names]) & there
    # Night: three flat tones, by which way it looks and how pale it is
    up = normal[..., 2] * 2 - 1
    out = np.broadcast_to(rgb(INK), (h, w, 3)).copy()
    out[there & ((up > 0.55) | (lum > 0.42))] = rgb(NIGHT); out[there & (up > 0.55) & (lum > 0.42)] = rgb(DUSK)
    glove = is_('Moon', 'Plain'); out[glove] = np.where((normal[..., 2] * 2 - 1 > 0.12)[glove][:, None], rgb('#a9b4e6'), rgb('#5c69b0'))  # hands can always be seen, and so can the bridge
    # The sky, with a moon and a few stars
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32); band = yy / h
    sky_ = np.where((band + 0.012 * np.sin(xx / w * 9))[..., None] < 0.20, rgb('#141a42'), rgb(SKY)); sky_ = np.where((band + 0.016 * np.sin(xx / w * 7 + 1))[..., None] > 0.29, rgb('#25307a'), sky_)
    for _ in range(70):
        x, y, r = rnd.uniform(0, w), rnd.uniform(0, h * 0.36), rnd.uniform(1.2, 3.4) * Q * 2 / 1.4; d = np.abs(xx - x) + np.abs(yy - y); sky_[d < r * 1.5] = rgb(CREAM)
    mx, my, mr = (0.60, 0.13, 0.085) if who == 'driver' else (0.355, 0.075, 0.060); sky_[(xx - mx * w) ** 2 + (yy - my * h) ** 2 < (mr * h) ** 2] = rgb(CREAM)
    out = np.where(there[..., None], out, sky_)
    # The cruiser's lights: a pale thing is bright red, a dark one dark red. Each a little out of place, as a printer's plate would be.
    from numpy import roll
    pale = lum > 0.40
    for n, a, b, off in (('red', '#e5322d', '#6a1328', (1, -2)), ('blue', '#2f6bff', '#17307e', (-1, 2))):
        m = roll(L[n] + 0.022 * grit * (L[n] > 0.02), tuple(int(v * Q) for v in off), (0, 1)) > 0.42; m &= there
        out[m] = np.where(pale[m][:, None], rgb(a), rgb(b))
        out[m & glove] = rgb('#ff6a58' if n == 'red' else '#6f9cff')
    # What the torch and the lamp in the roof show
    seen = np.stack([rgb(c) for c in SEEN]); near = np.argmin(((srgb[..., None, :] - seen) ** 2 * np.array([1, 1, 0.8])).sum(-1), -1); own = seen[near]
    own = np.where((lum < 0.20)[..., None], rgb('#2a1a30'), own); own[is_('Paper')] = np.where((lum[is_('Paper')] > 0.40)[:, None], rgb(YELLOW), rgb('#d98a12')); own[is_('Paper') & (srgb[..., 0] > 0.5) & (srgb[..., 2] < 0.2)] = rgb('#a02a24')
    warm = L['torch ' + who] * 0.9 + L['inside'] * 0.85 + L.get('key', 0); g = 0.032 * grit * (warm > 0.02)
    low, high = warm + g > 0.20, warm + g > 0.62
    dim = own * np.array([0.62, 0.50, 0.58], np.float32); m = low & there; out[m] = dim[m]; m = high & there; out[m] = own[m]
    bright = is_('Glow', 'Head', 'Dial', 'Lens'); out[bright] = np.where((srgb[bright].max(-1) > 0.5)[:, None], rgb(CREAM), rgb(INK))
    # The beam itself, and paper
    out = np.where(cone[..., None], 1 - (1 - out) * (1 - np.array([0.30, 0.26, 0.14], np.float32)), out)
    out = np.clip(out + (0.011 * grit)[..., None], 0, 1)
    im = Image.fromarray((out * 255 + 0.5).astype(np.uint8)).resize((w // 2, h // 2), Image.LANCZOS); im.save(path); print('drew', path)


if __name__ == '__main__':
    kit.clear(); made_of(flat); (clip if 'clip' in sys.argv else pictures)(sys.modules[__name__], '3-noir')
