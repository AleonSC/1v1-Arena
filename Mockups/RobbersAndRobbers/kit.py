"""The workbench: simple shapes in Blender, each made of a named stuff ('gold', 'wall:hall'), and the camera's passes as numpy pictures.
Metres, x is east, y is north, z is up. People and furniture look along their own +x unless it says otherwise."""
import bpy, math, os, sys, tempfile, warnings
import numpy as np
from mathutils import Matrix, Vector
warnings.simplefilter('ignore')
WORK = os.environ.get('ROBBERS_WORK') or tempfile.gettempdir()
STUFF = {}      # name -> material; its pass_index is what the index pass says
T = [Matrix()]
GROUP = [0]     # what belongs together has no ink line inside it


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True); STUFF.clear(); del T[1:]; GROUP[0] = 0


def stuff(name):
    if name not in STUFF:
        m = bpy.data.materials.new(name); m.pass_index = len(STUFF) + 1; m.use_nodes = True; STUFF[name] = m
    return STUFF[name]


def group(): GROUP[0] += 1


class at:
    def __init__(self, x=0, y=0, z=0, rot=0, s=1, tilt=0, roll=0):
        self.m = Matrix.Translation((x, y, z)) @ Matrix.Rotation(math.radians(rot), 4, 'Z') @ Matrix.Rotation(math.radians(tilt), 4, 'Y') @ Matrix.Rotation(math.radians(roll), 4, 'X') @ Matrix.Scale(s, 4)
    def __enter__(self): T.append(T[-1] @ self.m); return self
    def __exit__(self, *_): T.pop()


def mesh(verts, faces, what, smooth=True, bevel=0, m=None, mats=None):
    me = bpy.data.meshes.new('m'); me.from_pydata([tuple(v) for v in verts], [], faces); me.update()
    names = [what] if isinstance(what, str) else what
    for n in names: me.materials.append(stuff(n))
    if mats:
        for p, i in zip(me.polygons, mats): p.material_index = i
    me.polygons.foreach_set('use_smooth', [bool(smooth)] * len(me.polygons))
    o = bpy.data.objects.new('o', me); o.matrix_world = T[-1] @ m if m else T[-1]; o.pass_index = GROUP[0]; bpy.context.scene.collection.objects.link(o)
    if bevel:
        b = o.modifiers.new('b', 'BEVEL'); b.width, b.segments, b.limit_method, b.harden_normals = bevel, 3, 'ANGLE', True
    return o


def box(x, y, z, sx, sy, sz, what, rot=0, bevel=0.02, tilt=0, roll=0):
    """Stands on z, with its middle at x, y."""
    a, b = sx / 2, sy / 2; v = [(i * a, j * b, k * sz) for k in (0, 1) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    f = [(3, 2, 1, 0), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    with at(x, y, z, rot, 1, tilt, roll): return mesh(v, f, what, bevel > 0, min(bevel, sx * .3, sy * .3, sz * .3) if bevel else 0)


def lathe(profile, what, x=0, y=0, z=0, seg=28, m=None, squash=1, smooth=True):
    """profile: (radius, height), from the bottom up."""
    v, f = [], []
    for r, h in profile: v += [(r * math.cos(math.tau * i / seg), r * squash * math.sin(math.tau * i / seg), h) for i in range(seg)]
    for k in range(len(profile) - 1):
        for i in range(seg): j = (i + 1) % seg; f.append((k * seg + i, k * seg + j, (k + 1) * seg + j, (k + 1) * seg + i))
    f += [tuple(range(seg - 1, -1, -1)), tuple(range((len(profile) - 1) * seg, len(profile) * seg))]
    o = mesh(v, f, what, smooth, 0, (Matrix.Translation((x, y, z)) @ m) if m else Matrix.Translation((x, y, z)))
    if smooth: e = o.modifiers.new('e', 'EDGE_SPLIT'); e.split_angle = math.radians(38)
    return o


def cyl(x, y, z, r, h, what, r2=None, seg=28, lip=0.015, m=None):
    r2 = r if r2 is None else r2; lip = min(lip, r * .3, r2 * .3, h * .3)
    return lathe([(r - lip, 0), (r, lip), (r2, h - lip), (r2 - lip, h)], what, x, y, z, seg, m)


def ball(c, r, what, seg=24, m=None, lo=-1, hi=1):
    rx, ry, rz = (r, r, r) if np.isscalar(r) else r; n = max(6, seg // 2); a0, a1 = math.asin(lo), math.asin(hi)
    prof = [(max(math.cos(a0 + (a1 - a0) * i / n), 1e-4), math.sin(a0 + (a1 - a0) * i / n)) for i in range(n + 1)]
    return lathe(prof, what, seg=seg, m=Matrix.Translation(c) @ (m or Matrix()) @ Matrix.Diagonal((rx, ry, rz, 1)))


def limb(a, b, ra, rb, what, seg=16):
    a, b = Vector(a), Vector(b); d = b - a; L = max(d.length, 1e-4); n = 5
    p = [(max(ra * math.cos(math.pi / 2 * (1 - i / n)), 1e-4), -ra * math.sin(math.pi / 2 * (1 - i / n))) for i in range(n + 1)] + [(max(rb * math.cos(math.pi / 2 * i / n), 1e-4), L + rb * math.sin(math.pi / 2 * i / n)) for i in range(n + 1)]
    return lathe(p, what, seg=seg, m=Matrix.Translation(a) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4())


def rod(a, b, r, what, seg=12):
    a, b = Vector(a), Vector(b); d = b - a
    return lathe([(r, 0), (r, d.length)], what, seg=seg, m=Matrix.Translation(a) @ d.to_track_quat('Z', 'Y').to_matrix().to_4x4())


def ring(c, R, r, what, m=None, seg=40, sides=10):
    v = [((R + r * math.cos(math.tau * j / sides)) * math.cos(math.tau * i / seg), (R + r * math.cos(math.tau * j / sides)) * math.sin(math.tau * i / seg), r * math.sin(math.tau * j / sides)) for i in range(seg) for j in range(sides)]
    f = [(i * sides + j, (i + 1) % seg * sides + j, (i + 1) % seg * sides + (j + 1) % sides, i * sides + (j + 1) % sides) for i in range(seg) for j in range(sides)]
    return mesh(v, f, what, True, 0, Matrix.Translation(c) @ (m or Matrix()))


def slab(points, z, h, what, bevel=0.02):
    n = len(points); v = [(x, y, z) for x, y in points] + [(x, y, z + h) for x, y in points]
    return mesh(v, [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))] + [(i, (i + 1) % n, n + (i + 1) % n, n + i) for i in range(n)], what, True, bevel)


def joint(a, c, l1, l2, hint):
    """The knee or elbow between a and c, bent towards hint."""
    a, c, hint = Vector(a), Vector(c), Vector(hint); d = c - a; L = min(max(d.length, 1e-3), (l1 + l2) * .999); d.normalize(); c = a + d * L
    k = (l1 * l1 - l2 * l2 + L * L) / (2 * L); h = math.sqrt(max(l1 * l1 - k * k, 0)); p = hint - d * hint.dot(d)
    return a + d * k + p.normalized() * h, c


# --- the camera and its pictures

class Eye:
    """Looks at `aim` from `far` away, `up` degrees above the floor, turned by `yaw`."""
    def __init__(self, aim, far, up, lens, size, yaw=0):
        u, w = math.radians(up), math.radians(yaw); aim = Vector(aim)
        p = aim + far * Vector((math.sin(w) * math.cos(u), -math.cos(w) * math.cos(u), math.sin(u)))
        c = bpy.data.cameras.new('c'); c.lens, c.clip_end, c.sensor_width = lens, 500, 36; o = bpy.data.objects.new('c', c); bpy.context.scene.collection.objects.link(o)
        o.matrix_world = Matrix.Translation(p) @ (aim - p).to_track_quat('-Z', 'Y').to_matrix().to_4x4(); bpy.context.scene.camera = o
        self.o, self.size, self.far, self.f = o, size, far, lens / 36
        self.m = np.array(o.matrix_world); self.i = np.linalg.inv(self.m); self.p = self.m[:3, 3]

    def to(self, x, y, z=0.0, size=None):
        """Where a spot in the world is in the picture."""
        w, h = size or self.size; q = self.i @ np.stack(np.broadcast_arrays(x, y, z, 1.0)).reshape(4, -1).astype(float)
        return w / 2 + q[0] / -q[2] * self.f * w, h / 2 - q[1] / -q[2] * self.f * w

    def floor(self, size=None, z=0.02):
        """For each dot of the picture: which x, y on the floor lies behind it."""
        w, h = size or self.size; X, Y = np.meshgrid(np.arange(w) + .5, np.arange(h) + .5)
        d = np.stack([(X - w / 2) / w / self.f, -(Y - h / 2) / w / self.f, -np.ones_like(X)], -1) @ self.m[:3, :3].T; t = (z - self.p[2]) / d[..., 2]
        return self.p[0] + d[..., 0] * t, self.p[1] + d[..., 1] * t


def take(eye, samples=64, scale=1.0, passes=True, denoise=True, bounces=4, look='Raw', exposure=0.0):
    """Renders, and gives back the picture and the passes, in linear light."""
    import OpenEXR
    sc, vl, r = bpy.context.scene, bpy.context.view_layer, bpy.context.scene.render; r.engine = 'CYCLES'; c = sc.cycles
    c.samples, c.use_denoising, c.max_bounces, c.use_adaptive_sampling, c.caustics_reflective, c.caustics_refractive = samples, denoise, bounces, samples > 16, False, False
    c.sample_clamp_indirect = 4; w, h = int(eye.size[0] * scale), int(eye.size[1] * scale); r.resolution_x, r.resolution_y, r.resolution_percentage = w, h, 100
    vl.use_pass_position = vl.use_pass_normal = vl.use_pass_object_index = vl.use_pass_material_index = vl.use_pass_z = passes
    r.image_settings.media_type = 'MULTI_LAYER_IMAGE'; r.image_settings.file_format = 'OPEN_EXR_MULTILAYER'; r.image_settings.color_depth = '32'
    f = os.path.join(WORK, f'take{os.getpid()}.exr'); r.filepath = f; r.use_persistent_data = False
    bpy.ops.render.render(write_still=True)
    x = OpenEXR.File(f, separate_channels=True); ch = {}; out = {}
    for i, part in enumerate(x.parts):
        for k, v in x.channels(i).items(): ch[k if '.' in k else f'{part.name()}.{k}'] = v
    os.remove(f)
    for k, v in ch.items():
        n, a = k.rsplit('.', 1); out.setdefault(n.split('.')[-1], {})[a] = v.pixels
    if os.environ.get('CHANNELS'): print(sorted(ch))
    def pack(n, order): d = out[n]; return np.stack([d[a] for a in order if a in d], -1).astype(np.float32)
    res = {'rgb': pack('Combined', 'RGB')}
    if passes:
        find = lambda *ns: next(n for n in ns if n in out)
        res['pos'] = pack(find('Position'), 'XYZ'); res['nor'] = pack(find('Normal'), 'XYZ')
        one = lambda n: next(iter(out[n].values()))
        res['ob'] = np.rint(one(find('Object Index', 'IndexOB'))).astype(int); res['ma'] = np.rint(one(find('Material Index', 'IndexMA'))).astype(int); res['z'] = one(find('Depth')).astype(np.float32)
    return res


def srgb(a): a = np.clip(a, 0, 1); return np.where(a <= .0031308, a * 12.92, 1.055 * np.clip(a, 1e-6, None) ** (1 / 2.4) - .055)
def lin(h):
    c = np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)]); return np.where(c <= .04045, c / 12.92, ((c + .055) / 1.055) ** 2.4)
def hexa(h): return np.array([int(h[i:i + 2], 16) / 255 for i in (1, 3, 5)], np.float32)
def mix(a, b, t): t = np.asarray(t, np.float32); t = t[..., None] if t.ndim == a.ndim - 1 or np.ndim(b) == 1 and t.ndim == 2 else t; return a * (1 - t) + b * t


def lamp(kind, p, power, col, size=.1, aim=None, angle=45, blend=.3):
    l = bpy.data.lights.new('l', kind); l.energy = power; l.color = tuple(lin(col))
    if kind == 'SUN': l.angle = size
    elif kind == 'AREA': l.size = size
    else: l.shadow_soft_size = size
    if kind == 'SPOT': l.spot_size, l.spot_blend = math.radians(angle), blend
    o = bpy.data.objects.new('l', l); q = (Vector(aim) - Vector(p)).to_track_quat('-Z', 'Y').to_matrix().to_4x4() if aim else Matrix()
    o.matrix_world = Matrix.Translation(p) @ q; bpy.context.scene.collection.objects.link(o); return o


def sky(col, power):
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (*lin(col), 1); b.inputs[1].default_value = power
