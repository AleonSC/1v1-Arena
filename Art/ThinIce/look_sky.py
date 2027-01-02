"""The sky, as light for Blender's scenes."""
from base import *


def evening(sc, dim=0.7, own=True):
    """own: with the light that comes from one side, where there is any."""
    sc.world = sc.world or bpy.data.worlds.new('w')
    sc.world.use_nodes = True
    n, l = sc.world.node_tree.nodes, sc.world.node_tree.links
    a = np.load(os.path.join(WORK, 'sky.npy'))
    w = a.shape[1]
    full = np.zeros((924, w, 4), np.float32); full[:, :, 3] = 1  # from straight up to straight down
    k = int(round(924 * 100 / 180))
    full[:k, :, :3] = a[np.clip((np.arange(k) + 0.5) / k * len(a), 0, len(a) - 1).astype(int)]; full[k:, :, :3] = a[-1] * 0.3
    im = bpy.data.images.new('sky', w, 924, float_buffer=True); im.colorspace_settings.name = 'Non-Color'
    im.pixels.foreach_set(full[::-1].ravel()); im.update(); im.pack()
    e = n.new('ShaderNodeTexEnvironment'); e.image = im
    c = n.new('ShaderNodeTexCoord'); m = n.new('ShaderNodeMapping'); m.vector_type = 'POINT'
    m.inputs['Rotation'].default_value = (0, 0, math.radians(90))  # its middle is Unity's +z, which is -y here
    l.new(c.outputs['Generated'], m.inputs[0]); l.new(m.outputs[0], e.inputs[0]); l.new(e.outputs[0], n['Background'].inputs[0])
    n['Background'].inputs[1].default_value = dim
    k = maps.LIGHT
    if own and 'sun' in k:
        l = bpy.data.lights.new('Sun', 'SUN'); l.energy, l.color, l.angle = k['sun'], k['tint'], math.radians(k['wide'])
        o = bpy.data.objects.new('Sun', l); sc.collection.objects.link(o)
        up = math.tan(math.radians(k['high'])) if 'high' in k else maps.HIGH
        o.rotation_euler = Vector((SUN.x, SUN.y, up)).to_track_quat('Z', 'Y').to_euler()
    return sc
