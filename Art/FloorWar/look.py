"""Pictures of a battle, from where the game's camera looks: python3 look.py [SECOND] [view|wide|low] [samples]. Needs work/poses.json, which
Tools/ToyPoses writes, and the models that export.py wrote."""
import json
from base import *
import men
_ = importlib.util.spec_from_file_location('denlook', os.path.join(HERE, '..', 'Den', 'look.py'))
sys.modules['base'] = den; denlook = importlib.util.module_from_spec(_); _.loader.exec_module(denlook)

VIEWS = {'view': ((MID, 2.02, -2.28), (MID, 0.0, -0.62), 60), 'wide': ((MID, 2.5, -3.1), (MID, 0.0, -0.45), 60), 'low': ((-0.55, 0.42, -1.55), (-0.05, 0.05, -0.55), 50), 'close': ((MID, 1.05, -1.62), (MID, 0.0, -0.75), 60)}


class Stock:
    """What export.py wrote, by name."""
    def __init__(self):
        self.all = {}
        for f in ('Men', 'Things', 'House'):
            before = set(bpy.data.objects); mats = set(bpy.data.materials); pics = set(bpy.data.images); bpy.ops.import_scene.fbx(filepath=os.path.join(OUT, f + '.fbx'))
            for o in set(bpy.data.objects) - before:
                if o.type == 'MESH': self.all[o.name.split('.')[0]] = o
                o.hide_render = True
            for m in set(bpy.data.materials) - mats: bpy.data.materials.remove(m)  # the file's own
            for i in set(bpy.data.images) - pics: bpy.data.images.remove(i)

    def put(self, name, m, tint=None, trim=None, others=()):
        """A copy of a model, standing where m says. others: its parts."""
        made = []
        for key, o in self.all.items():
            part, mat = key.rsplit('_', 1)
            if part != name and part not in [name + p for p in others]: continue
            c = bpy.data.objects.new('p', o.data.copy()); bpy.context.scene.collection.objects.link(c)
            c.matrix_world = m @ o.matrix_world; c.data.materials.clear(); c.data.materials.append(tint if mat == 'Toy' and tint else painted(mat, tint) if tint else den.material(mat)); made.append(c)
        if not made: print('no', name)
        return made


def painted(mat, tint):
    """White paint that takes the player's colour."""
    key = mat + tint.name; m = bpy.data.materials.get(key)
    if m: return m
    m = den.material(mat).copy(); m.name = key; n, l = m.node_tree.nodes, m.node_tree.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]; a = n.new('ShaderNodeVertexColor'); a.layer_name = bpy.data.meshes[0].color_attributes[0].name if bpy.data.meshes[0].color_attributes else 'Col'
    mix = n.new('ShaderNodeMix'); mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'; l.new(a.outputs['Alpha'], mix.inputs[0]); s = b.inputs['Base Color'].links[0].from_socket
    l.new(s, mix.inputs[6]); mix.inputs[7].default_value = tint.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value; l.new(mix.outputs[2], b.inputs['Base Color']); return m


def pose(squad, n, act, safe):
    """Which mould a soldier comes from. ToyView.cs has the same."""
    if squad == 0 and n == 4: return 'Sweeper0' if act != 'Run' else 'Sweeper1'
    if squad == 0: return {'Run': 'RifleRun%d' % (n % 2), 'Throw': 'RifleThrow'}.get(act, 'RifleKneel' if safe else 'RifleAim')
    if squad == 1: return 'RocketRun%d' % (n % 2) if act == 'Run' else 'RocketAim'
    return 'Crawl%d' % (n % 2) if act == 'Run' else 'CrawlAim'


def battle(s, d, tints):
    out = []; seen = {}
    for side, squad, n, x, z, yaw, act, heat, safe in d['men']: out += s.put(pose(squad, n, act, safe), standing(x, z, 0.0018, yaw) @ scale(TALL), tints[side])
    for what, x, z, turn_, broken in d['things']:
        i = seen.get(what, 0); seen[what] = i + 1
        if broken: continue
        name = {'Can': 'Can', 'Comics': 'Comics', 'Lamp': 'Lamp', 'Pizza': 'BoardGame', 'Box': 'Shoebox%d' % i}.get(what, what + str(i)); others = ('Bulb',) if what == 'Lamp' else ()
        yaw = (90 if i == 0 else -90) if what == 'Box' else turn_
        out += s.put(name, standing(x, z, 0, yaw), tints[i] if what == 'Box' else None, others=others)
    for i, (x, z) in enumerate(SPOTS):
        o = d['owner'][i]; t = tints[o] if o >= 0 else painted_grey(); out += s.put('Flag%d' % i, standing(x, z), t, others=('Cloth',))
    out += s.put('Napkin', standing(MID + 0.03, 0.40, 0, 12)); out += s.put('Flat0', standing(MID - 0.22, -1.62, 0, -14)); out += s.put('Flat3', standing(MID + 0.23, -1.50, 0, 17)); out += s.put('Flat2', standing(MID + 0.05, -1.36, 0, 80))
    out += s.put('Basket', standing(1.62, 1.38)); out += s.put('DogSleeps', standing(1.62, 1.38, 0.0, 20), others=('Head',)); out += s.put('Vacuum', standing(1.95, -1.30, 0, 215), others=('Neck', 'Bag', 'Eyes'))
    return out


def painted_grey():
    m = bpy.data.materials.get('Nobody')
    if not m: m = men.painted(0); m.name = 'Nobody'; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.8, 0.78, 0.7, 1)
    return m


def clear():
    """The living room without what stands on the battlefield there."""
    all_, gone = denlook.room.movable, away()[0]; denlook.room.movable = lambda: [x for x in all_() if x[0] not in gone]


if __name__ == '__main__':
    what = sys.argv[1:]; samples = int(what.pop()) if len(what) > 1 and what[-1].isdigit() else 24
    views = [w for w in what if w in VIEWS] or ['view']; when = next((w for w in what if w not in VIEWS), '60')
    d = json.load(open(os.path.join(WORK, 'poses.json')))[when]
    clear(); denlook.scene(); denlook.light(); s = Stock(); battle(s, d, [men.painted(0), men.painted(1)])
    for v in views:
        a, b, f = VIEWS[v]; size = (1280, 720)
        kit.render(os.path.join(WORK, 'look-%s-%s.png' % (when, v)), denlook.camera(a, b, f, size), size, samples, (0.012, 0.013, 0.02), exposure=0.6)
