"""The menu's picture and the icons for what a ninja takes along, in Assets/Resources/Moonshadow. Needs what export.py leaves in work/.

    python3 menu.py          the picture: Menu0 (night, house, lit paper), Menu1 (a shadow on it), Menu2 (who's outside)
    python3 menu.py icons    Icon*.png
    ... draft                quick, into work/

All of it is small, in few colours, and shown dot by dot, like the game itself.
poses.json has a few poses out of the game: where the bones, the weapons and the scarf's corners are (Unity's axes)."""
import sys
from PIL import Image
from look import *

POSES = json.load(open(os.path.join(HERE, 'poses.json')))
RED, BLUE = (.62, .035, .03), (.04, .2, .7)
FLIP = Matrix(((-1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1)))  # Unity's axes to Blender's


def fetch(name, m=None):
    """A model out of work/, standing at m (Blender's axes)."""
    with bpy.data.libraries.load(os.path.join(WORK, name + '.blend')) as (src, dst): dst.objects = src.objects
    out = []
    for o in dst.objects:
        bpy.context.scene.collection.objects.link(o)
        if o.type == 'EMPTY' and m is not None: o.matrix_world = m @ o.matrix_world
        if o.type == 'MESH': out.append(o)
    return out


GRID = np.array([[0, 8, 2, 10], [12, 4, 14, 6], [3, 11, 1, 9], [15, 7, 13, 5]]) / 16 - .47


def dots(path, holes=False):
    """32 shades of each colour, with the ones between them made out of two. holes: something is there or it isn't."""
    im = np.asarray(Image.open(path)).astype(float); h, w = im.shape[:2]
    rgb = np.clip(np.floor(im[..., :3] / 255 * 31 + .5 + np.tile(GRID, (h // 4 + 1, w // 4 + 1))[:h, :w, None] * .8), 0, 31) / 31 * 255
    if im.shape[2] == 4: rgb = np.dstack([rgb, np.where(im[..., 3] > 110, 255, 0) if holes else im[..., 3]])
    Image.fromarray(rgb.round().astype(np.uint8)).save(path, optimize=True)


def place(rows): return FLIP @ Matrix((*rows, (0, 0, 0, 1))) @ FLIP.inverted()


def paint(name, color, rough=.8, glow=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = [n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    b.inputs['Base Color'].default_value = (*color, 1); b.inputs['Roughness'].default_value = rough
    if glow: b.inputs['Emission Color'].default_value = (*color, 1); b.inputs['Emission Strength'].default_value = glow
    return m


def dyed(color):
    """Its skin, with the player's colour where that says so. As in MoonNinja.shader."""
    name = 'Skin ' + str(color)
    m = bpy.data.materials.get(name)
    if m: return m
    m = paint(name, (0, 0, 0), .9); t = m.node_tree; n, l = t.nodes, t.links
    b = [x for x in n if x.type == 'BSDF_PRINCIPLED'][0]; b.inputs['Specular IOR Level'].default_value = .1
    im, dye, mix = n.new('ShaderNodeTexImage'), n.new('ShaderNodeVectorMath'), n.new('ShaderNodeMix')
    im.image = bpy.data.images.load(os.path.join(OUT, 'Skin.png'), check_existing=True); im.image.alpha_mode = 'CHANNEL_PACKED'; im.interpolation = 'Closest'
    dye.operation = 'MULTIPLY'; dye.inputs[1].default_value = [c * 4 for c in color]; mix.data_type = 'RGBA'
    l.new(im.outputs['Color'], dye.inputs[0]); l.new(im.outputs['Alpha'], mix.inputs['Factor'])
    l.new(im.outputs['Color'], mix.inputs['A']); l.new(dye.outputs[0], mix.inputs['B']); l.new(mix.outputs['Result'], b.inputs['Base Color'])
    return m


def ninja(pose, color, m=Matrix(), armed=True, plain=None):
    """In one of the poses, in a player's colour. plain: all of it in one material."""
    p = POSES[pose]
    (body,) = fetch('Ninja')
    body.parent = None; body.matrix_world = Matrix()
    me = body.data
    bones = np.array(p['bones'])
    v = np.array([(-c.co.x, c.co.z, -c.co.y, 1) for c in me.vertices])
    which, much = me.uv_layers['Bones'].data, me.uv_layers['Weights'].data
    of = {l.vertex_index: (int(which[l.index].uv[0] + .5), int(which[l.index].uv[1] + .5), much[l.index].uv[0]) for l in me.loops}
    for i, (a, b, k) in of.items():
        q = (bones[a] @ v[i]) * (1 - k) + (bones[b] @ v[i]) * k
        me.vertices[i].co = m @ U(*q)
    me.update()
    if plain is None:
        me.materials.clear(); me.materials.append(dyed(color))
    out = [body]
    for name, all_ in p['has'].items() if armed else ():
        for rows in all_: out += fetch(name, m @ place(rows))
    s = bpy.data.meshes.new('scarf'); n = len(p['scarf']) // 2
    s.from_pydata([m @ U(*c) for c in p['scarf']], [], [(i * 2, i * 2 + 1, i * 2 + 3, i * 2 + 2) for i in range(n - 1) if i != n // 2 - 1])
    o = bpy.data.objects.new('scarf', s); bpy.context.scene.collection.objects.link(o)
    s.materials.append(paint('scarf', color))
    out.append(o)
    if plain:
        for o in out:
            o.data.materials.clear(); o.data.materials.append(plain)
    return out


def lamp(kind, spot, color, power, size=.1, to=None):
    l = bpy.data.lights.new(kind, kind); l.color, l.energy = color, power
    if kind == 'SUN': l.angle = size
    elif kind == 'AREA': l.size = size
    else: l.shadow_soft_size = size
    o = bpy.data.objects.new(kind, l); o.location = U(*spot); bpy.context.scene.collection.objects.link(o)
    if to: o.rotation_euler = (U(*to) - U(*spot)).to_track_quat('-Z', 'Y').to_euler()
    return o


def eye(spot, to, wide):
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); bpy.context.scene.collection.objects.link(cam)
    cam.location = U(*spot); cam.rotation_euler = (U(*to) - U(*spot)).to_track_quat('-Z', 'Y').to_euler()
    cam.data.angle, cam.data.clip_end = math.radians(wide), 2500
    return cam


# ---------------------------------------------------------------- the picture

WALL = 5.0  # the tea house's west side, which looks onto the street
GLOW = U(6.6, 1.75, -10.2)


def night(sc):
    """A dark blue that gets lighter lower down, stars, and the moon."""
    w = sc.world = bpy.data.worlds.new('night'); w.use_nodes = True
    t = w.node_tree; l = t.links; t.nodes.clear()

    def node(kind, **k):
        n = t.nodes.new(kind)
        for a, b in k.items(): setattr(n, a, b) if hasattr(n, a) else setattr(n.inputs[a], 'default_value', b)
        return n
    at, sep, ramp = node('ShaderNodeTexCoord'), node('ShaderNodeSeparateXYZ'), node('ShaderNodeValToRGB')
    l.new(at.outputs['Generated'], sep.inputs[0]); l.new(sep.outputs['Z'], ramp.inputs[0])
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = 0, (.075, .13, .25, 1); e[1].position, e[1].color = .55, (.007, .014, .045, 1)
    x = e.new(.22); x.color = (.025, .05, .13, 1)
    stars = node('ShaderNodeTexVoronoi', Scale=95.0); dots = node('ShaderNodeMapRange'); add = node('ShaderNodeMix', data_type='RGBA', blend_type='ADD')
    for i, v in enumerate((.0, .13, 1.6, 0)): dots.inputs[i + 1].default_value = v
    l.new(at.outputs['Generated'], stars.inputs['Vector']); l.new(stars.outputs['Distance'], dots.inputs[0])
    l.new(dots.outputs[0], add.inputs['Factor']); l.new(ramp.outputs[0], add.inputs['A']); add.inputs['B'].default_value = (.7, .8, 1, 1)
    b, o = node('ShaderNodeBackground'), node('ShaderNodeOutputWorld')
    l.new(add.outputs['Result'], b.inputs[0]); l.new(b.outputs[0], o.inputs[0])


def paper(m, strong, reach=1.0):
    """Lit from behind: brightest where the lantern is, and dark where there's wood."""
    t = m.node_tree; b = [n for n in t.nodes if n.type == 'BSDF_PRINCIPLED'][0]
    geo, far, ramp = t.nodes.new('ShaderNodeNewGeometry'), t.nodes.new('ShaderNodeVectorMath'), t.nodes.new('ShaderNodeValToRGB')
    far.operation = 'DISTANCE'; far.inputs[1].default_value = GLOW
    div = t.nodes.new('ShaderNodeMath'); div.operation = 'DIVIDE'; div.inputs[1].default_value = 4.2 * reach
    e = ramp.color_ramp.elements
    e[0].position, e[0].color = .28, (1.6, .78, .24, 1); e[1].position, e[1].color = 1, (.22, .06, .01, 1)
    x = e.new(.5); x.color = (.95, .36, .07, 1)
    t.links.new(geo.outputs['Position'], far.inputs[0]); t.links.new(far.outputs['Value'], div.inputs[0]); t.links.new(div.outputs[0], ramp.inputs[0])
    im, wood = t.nodes.new('ShaderNodeTexImage'), t.nodes.new('ShaderNodeMix')
    im.image = bpy.data.images.load(os.path.join(OUT, 'Shoji.png'), check_existing=True); im.image.alpha_mode = 'CHANNEL_PACKED'; im.interpolation = 'Closest'
    wood.data_type = 'RGBA'; wood.inputs['A'].default_value = (.1, .03, .008, 1)
    t.links.new(im.outputs['Alpha'], wood.inputs['Factor']); t.links.new(ramp.outputs[0], wood.inputs['B']); t.links.new(wood.outputs['Result'], b.inputs['Emission Color'])
    b.inputs['Emission Strength'].default_value = strong


def doors(h, side):
    out = []
    for i, bay in enumerate(h[side]):
        if bay in 'SD':
            spot = U(h['x'], h['floor'], h['z'] + i + .5) if side == 'west' else U(h['x'] + i + .5, h['floor'], h['z'])
            out += fetch('Shoji', Matrix.Translation(spot) @ Matrix.Rotation(math.radians(-90 if side == 'west' else 0), 4, 'Z'))
    return out


def picture(size, samples, out):
    kit.clear()
    sc = bpy.context.scene
    night(sc)
    house = fetch('Tea') + fetch('Grounds') + fetch('Earth') + fetch('Trees') + fetch('Dojo')
    tea, dojo = ([h for h in village()['houses'] if h['name'] == n][0] for n in ('Tea', 'Dojo'))
    warm, dim = paint('warm', (0, 0, 0), 1), paint('dim', (0, 0, 0), 1)
    paper(warm, 1.15); paper(dim, 1.15, 9)
    for made, lit in ((doors(tea, 'west'), warm), (doors(dojo, 'west') + doors(dojo, 'south'), dim)):
        house += made
        for o in made:
            if o.data.materials[0].name.startswith('Paper'): o.data.materials[0] = lit
    far = fetch('Far')
    disc = bpy.data.meshes.new('moon'); bm = bmesh.new(); bmesh.ops.create_circle(bm, cap_ends=True, radius=11, segments=64); bm.to_mesh(disc); bm.free()
    moon = bpy.data.objects.new('moon', disc); sc.collection.objects.link(moon); disc.materials.append(paint('moon', (.72, .84, 1), glow=2))
    cam = eye((.3, 1.3, -13.3), (3.7, 2.0, -8.6), 58)
    sky_at = U(58, 88, 175); moon.location = sky_at; moon.rotation_euler = (cam.location - sky_at).to_track_quat('Z', 'Y').to_euler()

    inside = ninja('stand', BLUE)
    # Its shadow: every corner of it, as the lantern throws it onto the paper
    dark = paint('dark', (0, 0, 0)); dark.node_tree.nodes[0].inputs['Specular IOR Level'].default_value = 0
    turn_ = Matrix.Translation(U(5.4, tea['floor'], -10.05))
    on = -(WALL - .012)
    deps = bpy.context.evaluated_depsgraph_get()
    shade_ = []
    for o in inside:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(deps)); w = o.matrix_world.copy()
        for v in me.vertices:
            p = turn_ @ w @ v.co; k = (on - GLOW.x) / (p.x - GLOW.x); q = GLOW + (p - GLOW) * k
            v.co = q
        bm = bmesh.new(); bm.from_mesh(me)  # only where there's paper
        for h, way in ((.35, -1), (1.96, 1)): bmesh.ops.bisect_plane(bm, geom=[*bm.verts, *bm.edges, *bm.faces], plane_co=(0, 0, tea['floor'] + h), plane_no=(0, 0, way), clear_outer=True)
        bm.to_mesh(me); bm.free()
        s = bpy.data.objects.new('shadow', me); sc.collection.objects.link(s); me.materials.clear(); me.materials.append(dark); shade_.append(s)
        bpy.data.objects.remove(o)

    hero = ninja('creep', RED, Matrix.Translation(U(2.35, 0, -9.9)) @ Matrix.Rotation(math.radians(-112), 4, 'Z'))
    lamp('SUN', (0, 0, 0), (.5, .68, 1), 1.0, .02, (.52 - .1, -.62, .5))
    lamp('POINT', (4.4, 1.6, -9.4), (1, .5, .17), 60, .5)  # what the paper gives to the street
    lamp('AREA', (.2, 2.6, -8.2), (.6, .75, 1), 60, 1.2, (2.35, 1.0, -9.9))  # an edge for somebody in black
    layers = [house + far + [moon], shade_, hero]
    sc.view_settings.look = 'AgX - Medium High Contrast'; sc.cycles.filter_width = .6  # sharp dots
    for i, l in enumerate(layers):
        for j, k in enumerate(layers):
            for o in k:
                o.visible_camera, o.is_holdout = j == i or i == 1 and j == 0, i == 1 and j == 0
                if j == 1: o.visible_shadow = o.visible_diffuse = o.visible_glossy = False
        sc.render.film_transparent = i > 0
        sc.render.image_settings.color_mode = 'RGBA' if i else 'RGB'
        kit.render(os.path.join(out, f'Menu{i}.png'), cam, (size, size), samples if i != 1 else 8, (0, 0, 0), .45)
    im = Image.open(os.path.join(out, 'Menu1.png')); im.putalpha(im.getchannel('A').point(lambda a: 224 if a > 110 else 0)); im.save(os.path.join(out, 'Menu1.png'))
    dots(os.path.join(out, 'Menu0.png')); dots(os.path.join(out, 'Menu2.png'), True)


# ---------------------------------------------------------------- the icons

def tilt(x=0, y=0, z=0, spot=(0, 0, 0), big=1.0):
    """Turned (degrees, Unity's axes), then put somewhere."""
    r = Matrix.Rotation(math.radians(-y), 4, 'Z') @ Matrix.Rotation(math.radians(-x), 4, 'X') @ Matrix.Rotation(math.radians(z), 4, 'Y')
    return Matrix.Translation(U(*spot)) @ r @ Matrix.Scale(big, 4)


def cloud(balls, color):
    m = paint('smoke', color, 1); out = []
    for x, y, z, s in balls:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=s, location=U(x, y, z)); o = bpy.context.object
        for v in o.data.vertices: v.co *= 1 + .13 * math.sin(v.co.x * 9 / s * .4 + x * 7) * math.sin(v.co.y * 4 / s + y * 9) + .06 * math.sin(v.co.z * 8 / s)
        o.data.materials.append(m); out.append(o)
    return out


def along(name, spot=(0, 0, 0), roll=0, big=1.0, lean=45, fat=1.0):
    """Something long, which lies along z in its model, from the lower left to the upper right. fat: thicker than it is, to show up when it's small."""
    return fetch(name, Matrix.Translation(U(*spot)) @ Matrix.Rotation(math.radians(lean), 4, 'Y') @ Matrix.Rotation(math.radians(90), 4, 'X') @ Matrix.Rotation(math.radians(roll), 4, 'Y') @ Matrix.Diagonal((big * fat, big, big * fat, 1)))


ICONS = {
    'Katana': lambda: along('Katana', roll=90, fat=1.8),
    'Bo': lambda: along('Bo', fat=2.2),
    'Sai': lambda: along('Sai', lean=38) + along('Sai', lean=-38),
    'Block': lambda: along('Katana', (-.26, 0, 0), roll=90, fat=2.2) + along('Katana', (.26, 0, -.04), roll=-90, lean=-45, fat=2.2),
    'Blink': lambda: ninja('run', (.3, .7, 1), plain=paint('ghost', (.22, .62, 1), glow=.45)),
    'Smoke': lambda: fetch('Bomb', tilt(big=3.2, spot=(-.12, -.2, .3))) + cloud([(.1, .1, -.1, .24), (-.2, .13, -.12, .19), (.33, .0, -.08, .2), (.12, .36, -.15, .2), (-.08, .32, -.2, .17), (.3, .27, -.2, .15), (-.34, -.05, -.1, .13)], (.55, .6, .7)),
    'Shadow': lambda: ninja('run', (.3, .1, .6), plain=paint('shade', (.055, .016, .16), glow=.6)),
    'Kunai': lambda: along('Kunai', lean=45) + along('Kunai', (-.09, .05, .05), lean=22, big=.94) + along('Kunai', (.09, -.05, -.05), lean=68, big=.94),
    'Caltrops': lambda: [o for i, (x, y, z) in enumerate(((0, .035, .02), (-.06, -.02, -.01), (.06, -.025, -.03))) for o in fetch('Spike', tilt(20 * i, 50 * i, 0, (x, y, z)))],
    'Firecrackers': lambda: fetch('Cracker', tilt(0, 25, 30)),
    'Hook': lambda: fetch('Hook', tilt(0, 30, 0)),
    'Blowpipe': lambda: along('Pipe', lean=45) + along('Dart', (.13, -.13, .05), lean=45, big=2.2),
    'Double': lambda: fetch('Log'),
}


def icon(name, size, samples, out):
    kit.clear()
    sc = bpy.context.scene
    sc.world = None
    things = ICONS[name]()
    bpy.context.view_layer.update()
    deps = bpy.context.evaluated_depsgraph_get()
    cam = eye((0, 0, 0), (0, 0, 1), 20)
    pts = [o.evaluated_get(deps).matrix_world @ v.co for o in things for v in o.evaluated_get(deps).data.vertices]
    # From the front, a little from above; as near as it can be with everything in the picture
    way = {'Blink': (-1, .12, .45), 'Shadow': (-1, .12, .45), 'Double': (.35, .2, 1), 'Caltrops': (0, .55, 1), 'Hook': (.2, .35, 1)}.get(name, (.12, .16, 1))
    d = U(*way).normalized()
    side = d.cross(Vector((0, 0, 1))).normalized(); up = side.cross(d)
    xs, ys = [p.dot(side) for p in pts], [p.dot(up) for p in pts]
    mid = side * ((min(xs) + max(xs)) / 2) + up * ((min(ys) + max(ys)) / 2) + d * (sum(p.dot(d) for p in pts) / len(pts))
    half = max(max(xs) - min(xs), max(ys) - min(ys)) / 2 * 1.08
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = half * 2
    cam.location = mid + d * half * 12; cam.rotation_euler = d.to_track_quat('Z', 'Y').to_euler(); cam.data.clip_start = half * .1; cam.data.clip_end = half * 30

    def light(x, y, z, color, power, big):
        l = bpy.data.lights.new('l', 'AREA'); l.color, l.energy, l.size = color, power * half * half, half * big
        o = bpy.data.objects.new('l', l); o.location = mid + (side * x + up * y + d * z) * half * 4; sc.collection.objects.link(o)
        o.rotation_euler = (mid - o.location).to_track_quat('-Z', 'Y').to_euler()
    light(.7, .9, 1, (1, .95, .88), 520, 2.2); light(-1, .2, .5, (.6, .75, 1), 330, 3); light(-.4, .7, -1, (.7, .85, 1), 700, 1.5)
    sc.render.film_transparent = True; sc.render.image_settings.color_mode = 'RGBA'
    path = os.path.join(out, f'Icon{name}.png')
    kit.render(path, cam, (size * 8, size * 8), samples, (.32, .35, .42), -.35)
    # Few dots in 15 colours, and a dark line round them
    im = np.asarray(Image.open(path)).astype(float); a = im[..., 3:] / 255
    small = lambda x: x.reshape(size, 8, size, 8, -1).mean((1, 3))
    there = small(a); rgb = small(im[..., :3] * a) / np.maximum(there, 1e-4); on = np.pad(there[..., 0] > .32, 1)
    rgb = np.asarray(Image.fromarray(np.clip((rgb - rgb.mean(-1, keepdims=True)) * 1.35 + rgb.mean(-1, keepdims=True) * 1.08, 0, 255).astype(np.uint8)).quantize(15, dither=Image.Dither.NONE).convert('RGB'))
    line = (on[:-2, 1:-1] | on[2:, 1:-1] | on[1:-1, :-2] | on[1:-1, 2:]) & ~on[1:-1, 1:-1]; on = on[1:-1, 1:-1]
    Image.fromarray(np.dstack([np.where(on[..., None], rgb, np.uint8([10, 10, 30])), np.where(on | line, 255, 0)]).astype(np.uint8)).save(path, optimize=True)


if __name__ == '__main__':
    draft = 'draft' in sys.argv; out = WORK if draft else OUT
    if 'threads' in sys.argv: bpy.context.scene.render.threads_mode, bpy.context.scene.render.threads = 'FIXED', int(sys.argv[sys.argv.index('threads') + 1])
    if 'icons' in sys.argv:
        for n in [a for a in sys.argv if a in ICONS] or ICONS: icon(n, 32, 8 if draft else 32, out)
    else: picture(256, 16 if draft else 160, out)
