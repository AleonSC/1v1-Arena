"""python looks.py lamplight|paperback|words [size .5] [samples 24]: renders into $QUIET_WORK, and where things are on the screen into <look>.json. The pop-up book is in popup.py."""
import importlib.util
from library import *
_s = importlib.util.spec_from_file_location('shotgun_looks', os.path.join(HERE, '../../Shotgun/source/looks.py')); S = importlib.util.module_from_spec(_s); _s.loader.exec_module(S); camera, setup = S.camera, S.setup
def light(kind, *a, **k): o = S.light(kind, *a, **k); o.visible_glossy = kind == 'AREA'; return o  # no lamps in the floor's shine
OUT = folk.WORK

def sky(c, k): b = bpy.context.scene.world.node_tree.nodes['Background']; b.inputs[0].default_value = (*lin(rgb(c)), 1); b.inputs[1].default_value = k
def air(density, c='#ffffff', box=(-4, 7.2, -4, 19.4, 0, 7)):
    """Dust that the light shows up in."""
    m = bpy.data.materials.new('air'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; N.remove(N['Principled BSDF']); v = N.new('ShaderNodeVolumeScatter'); v.inputs['Density'].default_value = density; v.inputs['Color'].default_value = (*lin(rgb(c)), 1); v.inputs['Anisotropy'].default_value = .35; L.new(v.outputs[0], N['Material Output'].inputs['Volume'])
    p = B(*box, '#ffffff'); o = put(mesh(p, [m], 'air'), None, 'air'); return o
def spots(name, l):
    import json; from bpy_extras.object_utils import world_to_camera_view as wc; from mathutils import Vector; s = bpy.context.scene; bpy.context.view_layer.update(); o = {}
    for k, p in l.spots.items():
        if k != 'lamps': q = wc(s, s.camera, Vector([float(x) for x in p])); o[k] = [round(q.x * 1920), round((1 - q.y) * 1080)]
    json.dump(o, open(os.path.join(OUT, name + '.json'), 'w')); print(name, o, flush=True)


def lamplight(k, n):
    new(); l = Library([material(glow=1.6), material('clear', clear=True)], pane='#28406a', wall='#2b2833', her=librarian(skin='#c9c0ae', hair='#8f8b8a')); sky('#1a2440', .07); setup(k, n, 5); bpy.context.scene.cycles.volume_bounces = 0
    for x in (0, 3.1): light('AREA', (x, 19.2, 4.6), 620, '#8fb4ff', (x * .6 + .2, 4, 0), shape='RECTANGLE', size=1.7, size_y=4.2, spread=math.radians(70))
    for x, y, z in l.lamps: light('POINT', (x, y, z - .12), 46, '#ffc46b', shadow_soft_size=.06); light('POINT', (x, y, z + .28), 3, '#36d98a', shadow_soft_size=.1)
    light('SPOT', (4.4, 2.6, 2.6), 1000, '#ffb868', (.6, 3.8, 2.9), spot_size=math.radians(44), spot_blend=.9, shadow_soft_size=.25); light('SPOT', (-2.6, -2.6, 3.4), 170, '#7ea6ff', (-.6, .3, .7), spot_size=math.radians(40), spot_blend=1, shadow_soft_size=.3); light('SPOT', (4.6, 4.2, 2.9), 420, '#ffc07a', (3.2, 6.9, 1.2), spot_size=math.radians(42), spot_blend=.9, shadow_soft_size=.2)
    air(.018, '#cfdcff'); camera((.5, -3.0, 1.45), (.95, 4.6, 1.62), 62); spots('lamplight', l); S.render('lamplight', k, n)


def paperback(k, n):
    new(); l = Library([material(glow=1.1, coat=.12), material('clear', clear=True)], pane='#ffb52e', wall='#3a1a66', floor='#3c2a5e', big=1.34, turn=36, rings='#c8ff5a', loud=4.0, her=librarian(dress='#1c1030', knit='#7a1fa0', skin='#c9e8a0', hair='#d9d2f0')); sky('#4a18a0', .55); setup(k, n, 4)
    for x in (0, 3.1): light('AREA', (x, 19.0, 4.2), 800, '#ff9a1f', (x * .5, 3, .5), shape='RECTANGLE', size=1.8, size_y=4.4)
    light('SPOT', (2.0, 2.2, .25), 170, '#7dff2e', (.4, 4.0, 3.0), spot_size=math.radians(70), spot_blend=.8, shadow_soft_size=.3); light('SPOT', (2.6, .4, 2.3), 520, '#a8ff6a', (.55, 3.7, 3.75), spot_size=math.radians(30), spot_blend=.8, shadow_soft_size=.15); light('SPOT', (1.9, 2.6, 2.6), 420, '#fff0d8', (3.3, 6.8, 1.3), spot_size=math.radians(30), spot_blend=.7, shadow_soft_size=.15); light('POINT', (2.2, 5.3, .5), 70, '#b4ff5a', shadow_soft_size=.2); light('AREA', (-3, -2, 4), 900, '#8a3dff', (0, 4, 1), size=2.5); light('SPOT', (-2.4, 6.5, 4.6), 700, '#ff3fb4', (.4, 4.9, 2.4), spot_size=math.radians(50), spot_blend=.7, shadow_soft_size=.3); light('SPOT', (1.6, -2.4, 2.6), 160, '#ffd08a', (-.6, .2, .7), spot_size=math.radians(34), spot_blend=.9, shadow_soft_size=.2)
    for x, y, z in l.lamps: light('POINT', (x, y, z - .1), 30, '#ffe25a', shadow_soft_size=.08)
    air(.03, '#a8ff7a', (-4, 7.2, 3.5, 19.4, 0, 2.2)); camera((.75, -2.3, .72), (.75, 4.2, 2.05), 78, 5); spots('paperback', l); S.render('paperback', k, n)


TELL = ("TRUE! nervous, very, very dreadfully nervous I had been and am; but why will you say that I am mad? The disease had sharpened my senses, not destroyed, not dulled them. Above all was the sense of hearing acute. I heard all things in the heaven and in the earth. "
        "And now have I not told you that what you mistake for madness is but over-acuteness of the sense? Now, I say, there came to my ears a low, dull, quick sound, such as a watch makes when enveloped in cotton. I knew that sound well, too. It grew quicker and quicker, and louder and louder every instant. "
        "I kept quite still and said nothing. For a whole hour I did not move a muscle, and in the meantime I did not hear him lie down. He was still sitting up in the bed listening. I refrained and kept still. I scarcely breathed. ")
def page(file, bold=False, size=46, side=2048):
    """A sheet of print that repeats, for everything to be made of."""
    from PIL import Image, ImageDraw, ImageFont
    f = ImageFont.truetype(os.path.join(HERE, 'fonts/SpecialElite-Regular.ttf'), size); im = Image.new('L', (side, side)); d = ImageDraw.Draw(im); w = TELL.split(); i, step = 0, side / round(side / (size * .98))
    for r in range(round(side / step)):
        x = 0
        while x < side: d.text((x, r * step), w[i % len(w)], 255, f, stroke_width=1 if bold else 0); x += d.textlength(w[i % len(w)] + ' ', f); i += 1
    p = os.path.join(OUT, file); im.save(p); return p

def printed(img, metres, lift, paper, col=None, local=False, keep=.5):
    """Black, with letters on it. lift: how much of the thing's own shade shows between them."""
    m = bpy.data.materials.new('print'); m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; p = N['Principled BSDF']; g = N.new('ShaderNodeTexCoord'); q = N.new('ShaderNodeNewGeometry'); mp = N.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (1 / metres,) * 3; L.new(g.outputs['Object'] if local else q.outputs['Position'], mp.inputs[0])
    t = N.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(img, check_existing=True); t.projection = 'BOX'; t.image.colorspace_settings.name = 'Non-Color'; L.new(mp.outputs[0], t.inputs[0]); c = N.new('ShaderNodeVertexColor'); c.layer_name = 'Col'
    def mix(kind, a, b, f=1.0):
        x = N.new('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = kind; x.inputs[0].default_value = f
        for s, v in ((6, a), (7, b)):
            if isinstance(v, tuple): x.inputs[s].default_value = (*v, 1)
            else: L.new(v, x.inputs[s])
        return x.outputs[2]
    bw = N.new('ShaderNodeRGBToBW'); L.new(c.outputs[0], bw.inputs[0]); r = N.new('ShaderNodeMapRange'); r.inputs[2].default_value = .22; r.inputs[3].default_value = 1 - keep; r.inputs[4].default_value = 1; L.new(bw.outputs[0], r.inputs[0]); cc = N.new('ShaderNodeCombineColor'); [L.new(r.outputs[0], cc.inputs[i]) for i in range(3)]
    shade = mix('MULTIPLY', cc.outputs[0], tuple(lin(rgb(col or paper)))); x = N.new('ShaderNodeMix'); x.data_type = 'RGBA'; L.new(t.outputs[0], x.inputs[0]); L.new(mix('MULTIPLY', shade, (lift,) * 3), x.inputs[6]); L.new(shade, x.inputs[7]); L.new(x.outputs[2], p.inputs['Base Color']); p.inputs['Roughness'].default_value = .95; p.inputs['Specular IOR Level'].default_value = 0; return m

def words(k, n):
    """You only see what makes a sound, and it is all made of words."""
    s = new(); a, b = page('page.png'), page('bold.png', True, 60); far = printed(a, 1.9, .05, '#f2ead6', None, True, .75); l = Library([far, far], rings=None, turn=34, big=1.15); sky('#000000', 0); setup(k, n, 2)
    cloth = {'you': printed(b, .95, .30, '#f2ead6', '#4fa3ff', True, .35), 'rival': printed(b, .95, .14, '#f2ead6', '#ff4a3d', True, .35), 'her': printed(b, 1.1, .16, '#f2ead6', '#fff8ea', True, .97), 'bell': printed(b, .5, .6, '#ffc928', '#ffc928', True, .1), 'wanted': printed(b, .5, .2, '#ffc928', '#4fa3ff', True, .1)}
    for o in s.objects:
        q = o.name.split('.')[0]
        if q in cloth: o.data.materials[0] = cloth[q]
        if q in ('window', 'chandelier'): o.hide_render = True
    x, y, _ = BELL
    light('POINT', (x, y, 1.15), 520, '#fff0cc', shadow_soft_size=.12); light('SPOT', (-.2, -2.2, 2.4), 420, '#cfe4ff', (-.65, .4, .6), spot_size=math.radians(36), spot_blend=1, shadow_soft_size=.2); light('SPOT', (2.4, 1.2, 2.2), 620, '#fff6e6', (.5, 4.0, 2.2), spot_size=math.radians(56), spot_blend=1, shadow_soft_size=.3); light('POINT', (-1.95, 17.6, 2.2), 90, '#fff0cc', shadow_soft_size=.1)
    f = bpy.data.fonts.load(os.path.join(HERE, 'fonts/SpecialElite-Regular.ttf')); gold = bpy.data.materials.new('gold'); gold.use_nodes = True; p = gold.node_tree.nodes['Principled BSDF']; p.inputs['Base Color'].default_value = (0, 0, 0, 1); p.inputs['Emission Color'].default_value = (*lin(rgb('#ffc928')), 1)
    for i, (r, t, size_) in enumerate(((.62, 'ding ', .24), (1.25, 'ding ', .30), (2.0, 'ding ', .34), (2.9, 'ding ', .36))):  # rings of it on the floor
        m = gold.copy(); m.node_tree.nodes['Principled BSDF'].inputs['Emission Strength'].default_value = (1.3, .95, .6, .3)[i]; cnt = round(2 * math.pi * r / (size_ * 2.5))
        for j in range(cnt):
            for h, ch in enumerate('ding'):
                a_ = (j + h * .215) / cnt * 2 * math.pi; c = bpy.data.curves.new('ding', 'FONT'); c.body = ch; c.font = f; c.size = size_; c.align_x = 'CENTER'; c.materials.append(m); put(c, move(x + r * math.cos(a_), y + r * math.sin(a_), .03) @ rot('z', math.degrees(a_) + 90), 'ding')
    camera((.45, -4.5, 2.95), (.85, 4.3, 1.28), 61); spots('words', l); S.render('words', k, n)


if __name__ == '__main__': globals()[sys.argv[1]](float(sys.argv[2]) if len(sys.argv) > 2 else .5, int(sys.argv[3]) if len(sys.argv) > 3 else 24)
