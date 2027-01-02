"""What every room needs: the game's own models out of its files, the battle that play.py wrote down, lights and cameras."""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..'); WORK = os.environ.get('FLOOR_WORK', os.path.join(HERE, 'work'))
os.makedirs(WORK, exist_ok=True); os.environ['FLOORWAR_WORK'] = WORK
sys.path[:0] = [os.path.join(ROOT, 'Art', 'FloorWar')]
from base import *
import men, things as toys, house
import maps
_ = sys.modules['base']; sys.modules['base'] = den
import hall, props  # the living room's, for what the bathroom has in it
sys.modules['base'] = _
RES = os.path.join(ROOT, 'Assets', 'Resources')
X = lambda x: x + maps.MID


def goods_paint():
    """The shop's: the label times the colour of the corner, whose alpha says how shiny it is."""
    m = bpy.data.materials.new('Goods'); m.use_nodes = True; n, l = m.node_tree.nodes, m.node_tree.links; b = next(x for x in n if x.type == 'BSDF_PRINCIPLED')
    c, t, mix = n.new('ShaderNodeVertexColor'), n.new('ShaderNodeTexImage'), n.new('ShaderNodeMix'); c.layer_name = 'Col'; t.image = bpy.data.images.load(os.path.join(RES, 'ExpressLane', 'Goods.png')); mix.data_type, mix.blend_type = 'RGBA', 'MULTIPLY'; mix.inputs['Factor'].default_value = 1
    l.new(t.outputs['Color'], mix.inputs['A']); l.new(c.outputs['Color'], mix.inputs['B']); l.new(mix.outputs['Result'], b.inputs['Base Color']); b.inputs['Roughness'].default_value = .42; return m


def paint(name, color, rough=.6, glow=0, **k):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name); m.use_nodes = True; b = next(x for x in m.node_tree.nodes if x.type == 'BSDF_PRINCIPLED'); c = (*[v ** 2.2 for v in rgb(color)], 1) if isinstance(color, str) else (*color, 1)
    b.inputs['Base Color'].default_value = c; b.inputs['Roughness'].default_value = rough
    if glow: b.inputs['Emission Color'].default_value = c; b.inputs['Emission Strength'].default_value = glow
    for a, v in k.items(): b.inputs[a.replace('_', ' ')].default_value = v
    return m


def water(name='Water', tint=(.55, .82, .86), size=9.0, bump=.25):
    """Lets the lamps through, so that what's under it stays bright, and mirrors them."""
    m = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; t.nodes.clear(); N = lambda k: t.nodes.new('ShaderNode' + k); l = t.links
    clear, shiny, mix, fr, out, no, bu, geo = N('BsdfTransparent'), N('BsdfGlossy'), N('MixShader'), N('Fresnel'), N('OutputMaterial'), N('TexNoise'), N('Bump'), N('NewGeometry')
    clear.inputs[0].default_value = (*tint, 1); shiny.inputs['Roughness'].default_value = .04; shiny.inputs[0].default_value = (1, 1, 1, 1); fr.inputs[0].default_value = 1.6; no.inputs['Scale'].default_value = size; no.inputs['Detail'].default_value = 2; bu.inputs['Strength'].default_value = bump; bu.inputs['Distance'].default_value = .02
    for a, b in ((geo.outputs['Position'], no.inputs['Vector']), (no.outputs[0], bu.inputs['Height']), (bu.outputs[0], shiny.inputs['Normal']), (bu.outputs[0], fr.inputs['Normal']), (fr.outputs[0], mix.inputs[0]), (clear.outputs[0], mix.inputs[1]), (shiny.outputs[0], mix.inputs[2]), (mix.outputs[0], out.inputs[0])): l.new(a, b)
    return m


class Stage:
    """The room's own things go into self.m (a kit Model), the game's come from its files by put()."""
    def __init__(self, map_, files=()):
        kit.clear(); self.map, self.m, self.all, self.ground = map_, Model('Room'), {}, lambda x, z: 0.0
        for f in ('FloorWar/Men', 'FloorWar/Things', *files): self.load(f)
        for name, fn in (('Goods', goods_paint),): fn()
        self.sides = [men.painted(0), men.painted(1)]; self.nobody = paint('Nobody', '#d8d2bc')

    def load(self, f):
        before, mats, pics = set(bpy.data.objects), set(bpy.data.materials), set(bpy.data.images); bpy.ops.import_scene.fbx(filepath=os.path.join(RES, f + '.fbx')); bpy.context.view_layer.update()
        for o in set(bpy.data.objects) - before:
            if o.type == 'MESH': n = o.name.split('.')[0]; self.all[f.split('/')[1] + n[4:] if n.startswith('Body') else n] = o
            o.hide_render = True
        for m in set(bpy.data.materials) - mats: bpy.data.materials.remove(m)
        for i in set(bpy.data.images) - pics: bpy.data.images.remove(i)

    def put(self, name, where, tint=None, others=(), mat=None):
        made = []
        for key, o in self.all.items():
            part, kind = key.rsplit('_', 1)
            if part != name and part not in [name + p for p in others]: continue
            c = bpy.data.objects.new(name, o.data.copy()); bpy.context.scene.collection.objects.link(c); c.matrix_world = where @ o.matrix_world
            c.data.materials.clear(); c.data.materials.append(mat or (tint if kind == 'Toy' and tint else tinted(kind, tint) if tint else bpy.data.materials.get('Goods') if kind == 'Goods' else den.material(kind))); made.append(c)
        assert made, name; return made

    def own(self, model, where=None, mat=None):
        """One of the models made here, on its own."""
        root, made = model.objects(False)
        for o in made:
            if where is not None: o.matrix_world = where @ o.matrix_world
            if mat: o.data.materials.clear(); o.data.materials.append(mat)
        return made

    def done(self): self.m.objects(False)

    # ---- a few shapes, by the floor plan: x and z from the middle of the floor

    def slab(self, x0, x1, z0, z1, h0, h1, mat, col, bevel=.004, **k): self.m.box(spot(X((x0 + x1) / 2), (z0 + z1) / 2, (h0 + h1) / 2), (x1 - x0, z1 - z0, h1 - h0), mat, col, bevel=bevel, **k)

    def walls(self, z, half, *bands, sides=True):
        """Round the far end of the room. bands: (from, to, material, colour) up the wall. The lamps shine through them."""
        m = Model('Walls')
        for h0, h1, mat, col in bands:
            m.box(spot(X(0), z + .05, (h0 + h1) / 2), (half * 2 + .2, .10, h1 - h0), mat, col, bevel=0)
            if sides: [m.box(spot(X(e * (half + .05)), z - 2.5, (h0 + h1) / 2), (.10, 5.0, h1 - h0), mat, col, bevel=0) for e in (-1, 1)]
        for o in self.own(m): o.visible_shadow = False

    def checks(self, x0, x1, z0, z1, step, a, b, gap=.005, grout='#8d8a80', mat='Gloss'):
        self.slab(x0, x1, z0, z1, -.03, -.0012, 'Paint', grout, 0)
        dice = np.random.default_rng(2)
        for i in range(math.floor(x0 / step), math.ceil(x1 / step)):
            for j in range(math.floor(z0 / step), math.ceil(z1 / step)):
                self.m.box(spot(X((i + .5) * step), (j + .5) * step, -.006), (step - gap, step - gap, .012), mat, shade((a, b)[(i + j) % 2], dice.uniform(.94, 1.05)), bevel=.0015, seg=1)

    # ---- the battle

    def soldier(self, side, squad, n, x, z, yaw, act='Stand', safe=0, h=None, tilt=None):
        """x and z as the game has them."""
        g = self.ground(x, z) if h is None else h; w = standing(x, z, g + .0018, yaw) @ (tilt if tilt is not None else Matrix.Identity(4)) @ scale(TALL)
        if act == 'Down': w = standing(x, z, g + .02, yaw) @ turn(x=-86) @ scale(TALL)
        return self.put(mould(squad, n, act, safe), w, self.sides[side])

    def battle(self, d, skip=lambda x, z: False):
        for side, squad, n, x, z, yaw, act, t, safe in d['men']:
            if skip(x - maps.MID, z): continue
            self.soldier(side, squad, n, x, z, yaw, act, safe)
            if act == 'Shoot' and t < .16 and not (squad == 0 and n == 4):  # what comes out of the barrel
                a = math.radians(yaw); up = .024 if squad == 2 else .058 if safe else .088; far = .092 if squad == 2 else .078; p = spot(x + math.sin(a) * far, z + math.cos(a) * far, self.ground(x, z) + up)
                f = Model('Flash'); f.ball(p, (.011, .011, .011), 'Glow', '#ffd27a', 10); f.tube([p, p + Vector((-math.sin(a), -math.cos(a), 0)) * .035], [.009, .001], 'Glow', '#ffb84a', 8); self.own(f, mat=paint('Flash', '#ffc766', .5, 26)); self.lamp('POINT', p + Vector((0, 0, .02)), .10, .01, (1, .7, .3))
        for i, ((x, z), o) in enumerate(zip(self.map.spots, d['owner'])):
            t = self.sides[o] if o >= 0 else self.nobody; self.put('Flag%d' % i, standing(X(x), z, self.ground(X(x), z)), t, others=('Cloth',))
            r = Model('Ring'); g = self.ground(X(x), z); r.ring(spot(X(x), z, g + .004), .27, .0035, 'Paint', '#ffffff', 64, 6); self.own(r, mat=paint(('RingRed', 'RingBlue', 'RingNobody')[o], (*SIDES, '#e9e3cf')[o], .5, 1.1))
        for side in (0, 1): x, z = self.map.boxes[side]; self.put('Shoebox%d' % side, standing(X(x), z, self.ground(X(x), z), 90 - 180 * side), self.sides[side])

    # ---- light and eye

    def lamp(self, kind, p, power, size, col, to=None, wide=None, blend=.4):
        l = bpy.data.lights.new('L', kind); l.energy, l.color = power, col
        if kind == 'AREA': l.size = size
        elif kind == 'SUN': l.angle = size
        else: l.shadow_soft_size = size
        if kind == 'SPOT': l.spot_size, l.spot_blend = math.radians(wide), blend
        o = bpy.data.objects.new('L', l); o.location = p; o.visible_camera = False; bpy.context.scene.collection.objects.link(o)
        if to is not None: o.rotation_euler = (Vector(to) - o.location).to_track_quat('-Z', 'Y').to_euler()
        return o


def tinted(kind, tint):
    """White paint that takes the player's colour where its vertex alpha is 1."""
    key = kind + tint.name; m = bpy.data.materials.get(key)
    if m: return m
    m = den.material(kind).copy(); m.name = key; n, l = m.node_tree.nodes, m.node_tree.links; b = next(x for x in n if x.type == 'BSDF_PRINCIPLED'); a, mix = n.new('ShaderNodeVertexColor'), n.new('ShaderNodeMix'); a.layer_name = 'Col'
    mix.data_type, mix.blend_type = 'RGBA', 'MULTIPLY'; l.new(a.outputs['Alpha'], mix.inputs[0]); l.new(b.inputs['Base Color'].links[0].from_socket, mix.inputs[6]); mix.inputs[7].default_value = next(x for x in tint.node_tree.nodes if x.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value; l.new(mix.outputs[2], b.inputs['Base Color']); return m


def mould(squad, n, act, safe):
    """Which one a soldier comes from, as in ToyView.cs."""
    if squad == 0 and n == 4: return 'Sweeper1' if act == 'Run' else 'Sweeper0'
    if squad == 0: return {'Run': 'RifleRun%d' % (n % 2), 'Throw': 'RifleThrow'}.get(act, 'RifleKneel' if safe else 'RifleAim')
    if squad == 1: return 'RocketRun%d' % (n % 2) if act == 'Run' else 'RocketAim'
    return 'Crawl%d' % (n % 2) if act == 'Run' else 'CrawlAim'


def camera(eye, to, fov, ortho=None):
    """eye, to: x, height, z."""
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(c); a, b = (spot(X(p[0]), p[2], p[1]) for p in (eye, to)); c.location = a; c.rotation_euler = (b - a).to_track_quat('-Z', 'Y').to_euler(); c.data.clip_start = .01
    if ortho: c.data.type = 'ORTHO'; c.data.ortho_scale = ortho; c.rotation_euler = (0, 0, math.pi)
    else: c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(fov)
    return c


def game_eye(x, z, far): return camera((x, far * math.sin(math.radians(54)), z - far * math.cos(math.radians(54))), (x, 0, z), 46)  # ToyCamera.cs
