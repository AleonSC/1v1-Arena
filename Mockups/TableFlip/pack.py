"""From work/ into play/."""
import os, shutil
from PIL import Image, ImageFilter
W = os.environ.get('DEN_WORK', 'work'); os.makedirs('play', exist_ok=True); G = os.path.join('..', 'Garage')
shutil.copy(f'{G}/pool.js', 'play/pool.js'); shutil.copy(f'{G}/play/band-lamp.jpg', 'play/lamp.jpg')
q = open(f'{G}/lamp.js').read(); open('play/lamp.json', 'w').write(q[q.index('MESH.lamp=') + 10:].strip().rstrip(';'))
for f in sorted(os.listdir(W)):
    if not f.endswith('.png'): continue
    im = Image.open(f'{W}/{f}').convert('RGB'); n = f[:-4].removeprefix('work-')
    if f.startswith('work-'): im = im.filter(ImageFilter.MedianFilter(3))  # those are baked, and grainier
    im.save(f'play/{n}.jpg', quality=86); print(n, os.path.getsize(f'play/{n}.jpg') >> 10, 'KB')
