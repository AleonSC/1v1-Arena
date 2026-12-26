"""The two astronauts, Model-Storage's Astronaut Male and Astronaut Female, cut down to a few thousand triangles, with a jet pack
(its Fuel tanks), a golden visor, and a hook for the line. They keep the bones of those models; which two bones move a corner is in
its second texture coordinates, how much the second one does in the third. Where the bones are is written to Bones.txt.
And what they carry: the cutter (its Ray gun) and the charge (its Bomb Small)."""
from base import *

WHO = ('Astronaut Male', 'Astronaut Female')
TALL = 1.2  # metres in the game for a metre in the store
KEEP = {'Top': 2800, 'Bottoms': 2400, 'Shoes': 1000, 'Hat': 3000, 'Space suit glove': 500, 'Space suit glove.001': 500, 'Space suit pack': 400, 'Space suit chest unit': 300, 'Space suit light': 12,
        'Space suit warning light': 12, 'Space suit pack stripe': 12, 'Space suit arm band': 128, 'Space suit arm band.001': 128}
SUIT = {'Top': ('#e9ebee', CLOTH), 'Bottoms': ('#dfe2e6', CLOTH), 'Shoes': ('#4a5058', SATIN), 'Hat': ('#f4f5f7', GLOSS), 'Space suit glove': ('#4a5058', SATIN), 'Space suit glove.001': ('#4a5058', SATIN), 'Space suit pack': ('#d5dadf', SATIN),
        'Space suit chest unit': ('#5a636c', STEEL), 'Space suit light': ('#5fd7f0', MATT, 'glow'), 'Space suit warning light': ('#ffffff', MATT, 'teamglow'), 'Space suit pack stripe': ('#ffffff', SATIN, 'team'),
        'Space suit arm band': ('#ffffff', SATIN, 'team'), 'Space suit arm band.001': ('#ffffff', SATIN, 'team')}


class Body(Model):
    """A model that knows for every corner which bones move it."""

    def __init__(self, name): super().__init__(name); self.bones, self.names, self.w = {}, [], []

    def take(self, who):
        with bpy.data.libraries.load(os.path.join(STORE, 'Custom Story Maker', who, 'Source~', who + '.blend')) as (src, dst): dst.objects = src.objects
        got = [o for o in dst.objects if o]
        for o in got: bpy.context.scene.collection.objects.link(o)
        bpy.context.view_layer.update()
        rig = [o for o in got if o.type == 'ARMATURE'][0]
        up = Matrix.Diagonal((TALL, TALL, TALL, 1))
        self.names = [b.name for b in rig.data.bones]
        self.bones = {b.name: (up @ rig.matrix_world @ b.head_local, up @ rig.matrix_world @ b.tail_local) for b in rig.data.bones}
        for o in got:
            if o.type != 'MESH' or o.name not in KEEP: continue
            for x in [x for x in o.modifiers if x.type == 'ARMATURE']: o.modifiers.remove(x)
            d = o.modifiers.new('d', 'DECIMATE'); d.ratio = min(1, KEEP[o.name] / max(1, sum(len(p.vertices) - 2 for p in o.data.polygons)))
            dg = bpy.context.evaluated_depsgraph_get(); dg.update()
            me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg)
            index = {g.index: self.names.index(g.name) for g in o.vertex_groups if g.name in self.names}
            weights = []
            for v in me.vertices:
                w = {}
                for g in v.groups:
                    if g.group in index and g.weight > .01: w[index[g.group]] = w.get(index[g.group], 0) + g.weight
                best = sorted(w.items(), key=lambda x: -x[1])[:2] or [(self.names.index('Head'), 1)]
                weights.append((best[0][0], best[1][0], best[1][1] / (best[0][1] + best[1][1])) if len(best) > 1 else (best[0][0], best[0][0], 0))
            bm = bmesh.new(); bm.from_mesh(me); bm.transform(up @ o.matrix_world)
            if o.matrix_world.determinant() < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces)
            col, how, *slot = SUIT[o.name]
            self.add(bm, 'Skin', (col, how), None, 70, slot=slot[0] if slot else None)
            self.w += weights
            bpy.data.meshes.remove(me)
        for o in got: bpy.data.objects.remove(o)

    def on(self, bone):
        """with body.on('Chest'): whatever is added inside moves with that bone."""
        body = self

        class Within:
            def __exit__(s, *a): n = sum(len(b['v']) for b in body.bins.values()) - len(body.w); i = body.names.index(bone); body.w += [(i, i, 0)] * n
            def __enter__(s): pass
        return Within()

    def weigh(self, made):
        me = made[0].data; one, two = me.uv_layers.new(name='Bones'), me.uv_layers.new(name='Weights')
        for l in me.loops: a, b, w = self.w[l.vertex_index]; one.data[l.index].uv = ((a + .5) / 32, (b + .5) / 32); two.data[l.index].uv = (w, 0)


def Miner(i):
    m = Body(f'Miner{i}'); m.take(WHO[i])
    J = {k: v[0] for k, v in m.bones.items()}
    hat = np.array([v for v, w in zip(m.bins[('Body', 'Skin')]['v'], m.w) if m.names[w[0]] == 'Head']); lo, hi = hat.min(0), hat.max(0)
    head = Vector(((lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, hi[2] - (hi[0] - lo[0]) / 2)); r = (hi[0] - lo[0]) / 2
    with m.on('Head'):
        m.ball(head + Vector((0, -.012, -.01)), r * .955, 'Skin', ('#b8791f', CHROME), seg=28, slot='visor')
        for s in (-1, 1):
            m.cyl(head + Vector((s * r * .98, .02, -.01)), r * .34, .07, 'Skin', ('#ffffff', SATIN), rot=(0, 90, 0), seg=20, bevel=.015, slot='team')
            m.box(head + Vector((s * r * .84, -.1, r * .72)), (.075, .11, .06), 'Skin', (DARK, STEEL), .012); m.box(head + Vector((s * r * .84, -.158, r * .72)), (.055, .012, .042), 'Skin', ('#fff3d8', MATT), .004, slot='glow')
        m.box(head + Vector((0, .03, r * .97)), (.075, r * 1.15, .05), 'Skin', ('#ffffff', SATIN), .015, slot='team')
    c = J['Chest']; back = max(v[1] for v in m.bins[('Body', 'Skin')]['v'])
    with m.on('Chest'):
        for s in (-1, 1):
            x = s * .235 * TALL / 1.2
            m.lathe([(0, 0), (.055, .012), (.098, .06), (.108, .13), (.108, .40), (.098, .47), (.055, .52), (0, .53)], 'Skin', ('#ffffff', finish(.62)), c=(x, back - .1, c.z - .26), seg=20, slot='team')
            m.cyl((x, back - .1, c.z - .04), .112, .035, 'Skin', (DARK, STEEL), seg=20); m.cyl((x, back - .1, c.z + .14), .112, .035, 'Skin', (DARK, STEEL), seg=20)
            m.lathe([(.05, .02), (.045, -.03), (.075, -.13)], 'Skin', (DARK, STEEL), c=(x, back - .1, c.z - .27), seg=16, caps=False); m.lathe([(.072, -.13), (.04, -.04), (0, -.03)], 'Skin', ('#ffd9a0', MATT), c=(x, back - .1, c.z - .27), seg=16, caps=False, slot='mouth')
            m.tube([(x, back - .1, c.z + .27), (x * .9, back - .06, c.z + .34), (x * .5, back - .04, c.z + .36), (0, back - .05, c.z + .30)], .016, 'Skin', (GREY, ALLOY), seg=6, smooth_path=3)
        m.box((0, back + .005, c.z + .02), (.2, .05, .30), 'Skin', (GREY, STEEL), .02)
        m.box((0, back + .035, c.z + .09), (.12, .015, .05), 'Skin', ('#ffffff', MATT), .004, slot='teamglow')
    h = J['Hips']
    with m.on('Hips'):
        m.ring((0, .02, h.z + .06), .215, .035, 'Skin', (DARK, STEEL), seg=28, rot=(0, 0, 0))
        m.ring((0, .275, h.z + .06), .05, .016, 'Skin', (YELLOW, STEEL), rot=(0, 90, 0), seg=16)
        m.box((0, .235, h.z + .06), (.09, .06, .08), 'Skin', (GREY, STEEL), .012)
        for s in (-1, 1): m.box((s * .235, -.02, h.z + .02), (.07, .15, .15), 'Skin', ('#d5dadf', SATIN), .02)
    for s, side in ((1, 'L'), (-1, 'R')):
        k, a = J['Calf' + side], J['Foot' + side]
        with m.on('Calf' + side): m.cyl((k + (a - k) * .30), .118, .10, 'Skin', ('#ffffff', SATIN), seg=20, bevel=.012, slot='team')
    m.shade_corners(.35, .75, rays=32)
    return m


def Kit():
    m = Model('Kit'); m.part = 'Cutter'
    def gun(mat, c, a):
        if mat.startswith('Glow'): return ('#ffffff', MATT, 'teamglow')
        if near(c, '#c4473a', .1): return ('#ffffff', GLOSS, 'team')
        return (tuple(c), CHROME if c[0] > .5 else STEEL)
    m.merge(fetch('Custom Story Maker/Ray gun', gun, faces=2600, smooth=50), turn(0, 0, 90) @ scale(2.5) @ move(0, 0, -.075), part='Cutter')
    m.part = 'Charge'
    def bomb(mat, c, a):
        n = mat.replace('Paint', '').strip()
        return {'6': ('#ffffff', MATT, 'glow'), '5': (YELLOW, SATIN), '4': (YELLOW, SATIN), '3': (YELLOW, SATIN), '2': ('#0c0d10', GLOSS)}.get(n, ('#ffffff', SATIN, 'team'))
    m.merge(fetch('PixelClicker/Bomb Small', bomb), turn(-90, 0, 0) @ scale(.62) @ move(0, 0, 0), part='Charge')
    m.ball((0, 0, .27), .1, 'Skin', ('#ffffff', MATT), seg=16, slot='glow')
    for s in (-1, 1):
        for t in (-1, 1): m.tube([(s * .36, t * .14, .02), (s * .52, t * .26, -.06), (s * .56, t * .3, -.26)], [.045, .045, .02], 'Skin', (DARK, STEEL), seg=8)
        m.box((s * .3, 0, 0), (.1, .54, .38), 'Skin', (INK, SATIN), .02)
    # What the line ends in: a claw round each piece
    m.part = 'Claw'
    m.cyl((0, 0, 0), .11, .16, 'Skin', (DARK, STEEL), seg=16, bevel=.02); m.cyl((0, 0, .1), .05, .1, 'Skin', (GREY, ALLOY), seg=12)
    for k in range(3):
        a = k * 2.0944; m.tube([(math.cos(a) * .08, math.sin(a) * .08, -.05), (math.cos(a) * .34, math.sin(a) * .34, -.14), (math.cos(a) * .52, math.sin(a) * .52, -.42)], [.04, .038, .018], 'Skin', (YELLOW, STEEL), seg=8, smooth_path=3)
    m.shade_corners(.3, .7)
    return m


def write():
    lines = []
    for i in range(2):
        m = Miner(i); root, made = save(m, m.weigh)
        for name in m.names: h, t = m.bones[name]; lines.append(f'{i} {name} {-h.x:.4f} {h.z:.4f} {-h.y:.4f} {-t.x:.4f} {t.z:.4f} {-t.y:.4f}')
        for o in made: o.location.x += i * 1.7
    open(os.path.join(OUT, 'Bones.txt'), 'w').write('\n'.join(lines) + '\n')
    save(Kit())


if __name__ == '__main__':
    kit.clear(); write()
    all_ = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    folk = [o for o in all_ if o.name.startswith('Body')]; tools = [o for o in all_ if o not in folk]
    for i, o in enumerate(tools): o.location.x += 5 + i * 1.5
    kit.picture(os.path.join(WORK, 'miner0.png'), folk, (900, 700), (.5, -1, .3), 24); kit.picture(os.path.join(WORK, 'miner1.png'), folk, (900, 700), (-.5, 1, .3), 24)
    kit.picture(os.path.join(WORK, 'kit.png'), tools, (900, 420), (.5, -1, .5), 24, far=9)
