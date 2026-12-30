"""python looks.py toy|poster|paint game|people [size 1] [samples 48]   three looks for the same beach

Set MODEL_STORAGE to a checkout of AleonSC/Model-Storage (with its large files); BEACH_CACHE to any folder makes the second run quicker.
"""
import math, os, sys, tempfile, warnings
warnings.filterwarnings('ignore')
import bpy, numpy as np
from PIL import Image
import scene, finish

LOOKS = dict(
    toy=dict(flat=False, font='LilitaOne-Regular', sun=((38, 0, -38), 4.6, (1, .95, .86)), sky=((.05, .28, .80), (.36, .72, .98), .95),
             colors=dict(sand=(.80, .63, .40), wet=(.48, .33, .18), shallow=(.16, .74, .72), sea=(.01, .42, .56), deep=(.006, .13, .32), foam=(.95, .97, .97), tank=(.10, .62, .86), land=(.42, .58, .50))),
    poster=dict(flat=True, font='Limelight-Regular', sun=((55, 0, -56), 4.2, (1, 1, 1)), sky=((.5, .5, .5), (.5, .5, .5), .9),
                colors=dict(sand=(.86, .62, .33), wet=(.60, .36, .18), shallow=(.25, .72, .66), sea=(.03, .44, .52), deep=(.01, .16, .30), foam=(.97, .93, .82), tank=(.16, .66, .78), land=(.45, .42, .60))),
    paint=dict(flat=True, font='CaveatBrush-Regular', sun=((46, 0, -30), 3.4, (1, 1, 1)), sky=((.6, .6, .6), (.6, .6, .6), 1.1),
               colors=dict(sand=(.88, .70, .45), wet=(.66, .47, .28), shallow=(.42, .82, .78), sea=(.13, .56, .68), deep=(.05, .30, .50), foam=(.98, .98, .96), tank=(.25, .70, .86), land=(.55, .66, .62))))


def sky(look):
    w = bpy.data.worlds.new('w'); bpy.context.scene.world = w; w.use_nodes = True; t = w.node_tree
    hi, lo, k = look['sky']; g = t.nodes.new('ShaderNodeTexGradient'); c = t.nodes.new('ShaderNodeTexCoord'); s = t.nodes.new('ShaderNodeSeparateXYZ')
    r = t.nodes.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].color = (*lo, 1); r.color_ramp.elements[1].color = (*hi, 1); r.color_ramp.elements[1].position = .45
    t.links.new(c.outputs['Generated'], s.inputs[0]); t.links.new(s.outputs[2], r.inputs[0]); b = t.nodes['Background']; t.links.new(r.outputs[0], b.inputs[0]); b.inputs[1].default_value = k
    rot, power, col = look['sun']; l = bpy.data.lights.new('sun', 'SUN'); l.energy = power; l.color = col; l.angle = .03 if not look['flat'] else .004
    o = bpy.data.objects.new('sun', l); o.rotation_euler = [math.radians(a) for a in rot]; bpy.context.scene.collection.objects.link(o)


def main(name, shot, size=1.0, samples=48):
    look = LOOKS[name]; bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene
    look['fine'] = 1 if size < .8 else 1.2
    cam = scene.build(shot, look); sky(look)
    if look['flat']:  # nothing shines on paper
        for m in bpy.data.materials:
            p = m.node_tree.nodes.get('Principled BSDF') if m.node_tree else None
            if not p: continue
            p.inputs['Roughness'].default_value = 1; p.inputs['Metallic'].default_value = 0; p.inputs['Specular IOR Level'].default_value = 0; p.inputs['Coat Weight'].default_value = 0
            if p.inputs['Transmission Weight'].default_value > 0: p.inputs['Transmission Weight'].default_value = 0; p.inputs['Alpha'].default_value = .14
    s.render.engine = 'CYCLES'; s.cycles.samples = samples; s.cycles.use_denoising = True; s.cycles.max_bounces = 8; s.cycles.transparent_max_bounces = 16
    s.render.resolution_x, s.render.resolution_y = int(1920 * size), int(1080 * size); s.render.threads_mode = 'FIXED'; s.render.threads = int(os.environ.get('THREADS', 4))
    out = f'{scene.HERE}/pictures/{name}-{shot}.jpg'; tmp = tempfile.mkdtemp()
    if not look['flat']:
        cam.data.dof.use_dof = True; cam.data.dof.focus_distance = 9.6 if shot == 'game' else 4.8; cam.data.dof.aperture_fstop = 1.1 if shot == 'game' else 2.2
        s.view_settings.view_transform = 'Khronos PBR Neutral'; s.view_settings.exposure = .25
        s.render.filepath = tmp + '/a.png'; bpy.ops.render.render(write_still=True); im = np.asarray(Image.open(tmp + '/a.png').convert('RGB'), np.float32) / 255
    else:
        v = s.view_layers[0]; v.use_pass_diffuse_color = v.use_pass_diffuse_direct = v.use_pass_diffuse_indirect = v.use_pass_normal = v.use_pass_z = True
        i = s.render.image_settings
        if hasattr(i, 'media_type'): i.media_type = 'MULTI_LAYER_IMAGE'
        i.file_format = 'OPEN_EXR_MULTILAYER'; i.color_depth = '32'; s.render.filepath = tmp + '/a.exr'; bpy.ops.render.render(write_still=True)
        im = finish.STYLES[name](finish.passes(tmp + '/a.exr'), size)
    from bpy_extras.object_utils import world_to_camera_view as at
    from mathutils import Vector
    spot = lambda *p: (lambda q: (q.x * 1920 * size, (1 - q.y) * 1080 * size))(at(s, cam, Vector(p)))
    im = Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8))
    im = finish.hud(im, name, shot, spot, size)
    im.save(out, quality=92); print('done', out)


if __name__ == '__main__': main(sys.argv[1], sys.argv[2], *(f(a) for f, a in zip((float, int), sys.argv[3:])))
