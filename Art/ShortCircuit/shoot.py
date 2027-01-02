"""Takes the picture of a place that the game drives its cars over: python3 shoot.py rug|dirt|chalk|bench [part of full size] [samples] [folder]
Full size takes a while (10 to 20 minutes each). It goes to Assets/Resources/ShortCircuit/<Name>.jpg. pack.py makes everything else."""
import math, os, sys, warnings
warnings.filterwarnings('ignore')
import bpy, numpy as np
from PIL import Image
import sets
W, H = 3200, 1800

def main(name, size=1., samples=96, out=os.path.join(sets.ROOT, 'Assets/Resources/ShortCircuit'), sun=1.):
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; cam = sets.eye(name); cam.data.sensor_fit = 'HORIZONTAL'; cam.data.angle = 2 * math.atan(sets.WIDE)
    solid, shade, rest, grid = sets.ALL[name](1 if size > .5 else .35); rest()
    if sun == 0: [setattr(o.data, 'energy', 0) for o in bpy.data.objects if o.type == 'LIGHT' and o.data.type == 'SUN']
    s.render.engine = 'CYCLES'; c = s.cycles; c.samples = samples; c.use_denoising = True; c.max_bounces = 5; c.use_adaptive_sampling = True; c.adaptive_threshold = .03; s.render.use_persistent_data = False
    s.render.resolution_x, s.render.resolution_y = int(W * size), int(H * size); s.render.filepath = f'/tmp/rc_{name}_{size}_{sun}.png'; bpy.ops.render.render(write_still=True)
    im = Image.open(s.render.filepath).convert('RGB'); os.makedirs(out, exist_ok=True); im.save(f'{out}/{name.capitalize()}{"" if sun else " shade"}.jpg', quality=92, subsampling=0); print('done', name)

if __name__ == '__main__': a = sys.argv[1:]; main(a[0], *(f(v) for f, v in zip((float, int, str, float), a[1:])))
