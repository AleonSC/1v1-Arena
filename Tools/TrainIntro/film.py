"""Prints Last Train's intro with the game's own shaders. See film.sh for all of it.

    film.py resources                                     what TrainIntro has to know about the game's models
    film.py print <folder> <width> <height> <part>/<of>   the frames TrainIntro wrote there, as <n>.jpg

Art/Train/press.py draws; what's added here is TrainCut.shader.
"""
import os, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__)); ROOT = os.path.join(HERE, '..', '..')
sys.path.insert(0, os.path.join(ROOT, 'Art', 'Train'))
import press as bill


class Press(bill.Press):
    def __init__(self):
        super().__init__(); self.ctx.gc_mode = 'auto'  # or six hundred frames fill the memory
        self.rest = np.array([[float(x) for x in l.split()[2:]] for l in open(os.path.join(bill.WORK, 'GunmanRed.txt')) if l.startswith('bone')])
        self.cut = self.program('TrainCut')
        self.title, self.bills = map(self.sheet, ('Title', 'Wanted')); self.last = None

    def sheet(self, name):
        im = Image.open(os.path.join(bill.MADE, name + '.png')).convert('RGBA').transpose(Image.FLIP_TOP_BOTTOM); t = self.ctx.texture(im.size, 4, im.tobytes())
        t.build_mipmaps(); t.filter = self.gl.LINEAR_MIPMAP_LINEAR, self.gl.LINEAR; t.repeat_x = t.repeat_y = False; return t

    def finish(self, page, keys, line):
        if not line: return page
        ctx = self.ctx; given = {k: [float(x) for x in v.split(',')] for k, v in (x.split('=') for x in line.split(' ')[1:])}; out = ctx.texture(page.size, 4); page.repeat_x = page.repeat_y = False
        ctx.framebuffer([out]).use(); ctx.disable(self.gl.DEPTH_TEST)
        for n, (name, t) in enumerate((('MainTex', page), ('Keys', keys), ('Kept', self.last or page), ('Title', self.bills if given['_Do'][0] == 5 else self.title))):
            t.use(n)
            for k in self.cut:
                if k.split('_')[-1] == name or f'_{name}' in k: self.cut[k].value = n
        self.give(self.cut, given)
        ctx.vertex_array(self.cut, [(ctx.buffer(np.array([-1, -1, 0, 1, 0, 0, 3, -1, 0, 1, 2, 0, -1, 3, 0, 1, 0, 2], 'f4').tobytes()), '4f 2f', 'v_vertex', 'v_texcoord')]).render()
        self.out = out; return out


def show(folder, W, H, part):
    i, n = map(int, part.split('/')); press = Press(); frames = [l.split() for l in open(os.path.join(folder, 'frames.txt'))]
    read = lambda f: open(os.path.join(folder, f'{int(f):04d}.txt')).read().split('\n')[:-1]; last = [q[0] for q in frames if q[2] == 'track'][-1]
    for q in frames[i::n]:
        lines = read(q[0])
        if press.last is None and any(l.startswith('cut _Do=2') for l in lines): press.picture(read(last), W, H); press.last = press.out  # what the train takes with it
        im = np.asarray(press.picture(lines, W, H)).astype('f4') * (1 - float(q[1])); Image.fromarray(im.round().astype('u1')).save(os.path.join(folder, f'{int(q[0]):04d}.jpg'), quality=95, subsampling=0)


if __name__ == '__main__':
    if sys.argv[1] == 'resources': bill.resources()
    else: show(sys.argv[2], int(sys.argv[3]), int(sys.argv[4]), sys.argv[5])
