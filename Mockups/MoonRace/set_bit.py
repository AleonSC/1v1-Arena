"""1984: a computer with two shades, black and white. The scene is Apollo's; finish.py does the dots."""
import set_apollo
from looks import *
def mats(M, b, r):
    g = lambda n, v, rough=.8, k=0: plain(n, (v, v, v), rough, k, wear=0, bump=0)
    M.update(gold=g('gold', .34), orange=g('orange', .2), silver=g('silver', .72), grey=g('grey', .5), white=g('white', .95), suit=g('suit', .95), pack=g('pack', .8), glove=g('glove', .4), boot=g('boot', .5), visor=g('visor', .03, .1), black=g('black', .03), dark=g('dark', .1), steel=g('steel', .8), bell=g('bell', .15), soil=soil('soil', (.13, .13, .13), (.24, .24, .24)), rock=g('rock', .42))
    b, r = g('blue', .8), g('red', .8); b.pass_index = 1; r.pass_index = 2; return M, b, r
def draw(shot, size, samples):
    old = bpy.app.handlers.render_pre
    def mark(*a):
        for m in bpy.data.materials:
            if m.name.startswith(('amber', 'gem')): m.pass_index = 3
    old.append(mark); set_apollo.draw(shot, size, samples, 'bit', mats, True, w=640, h=360)
