"""Quick pictures while modelling: python3 look.py out.png Phoenix+Iron+Flat Wyvern+Saw+Round ... side by side, each made of the parts named."""
import sys, time
from base import *
import blades, launcher, stage

MAKE = {**blades.LAYERS, **blades.RINGS, **blades.TIPS, 'Launcher': launcher.Launcher, 'Cord': launcher.Cord, **launcher.CORDS, **stage.STAGE}

if __name__ == '__main__':
    t = time.time()
    out, who = sys.argv[1], [a for a in sys.argv[2:] if '=' not in a]
    opt = dict(a.split('=') for a in sys.argv[2:] if '=' in a)
    kit.clear()
    cols = int(opt.get('cols', len(who)))
    objs, gap = [], float(opt.get('gap', 1.45))
    for i, w in enumerate(who):
        PLAYER['now'] = '#ff5a52' if i % 2 == 0 else '#4a9eff'
        for part in w.split('+'):
            m = MAKE[part]()
            m.hollow(reach=0.25 if gap < 3 else 1.2, rays=32 if gap < 3 else 12)
            root, made = m.objects()
            root.matrix_world = Matrix.Translation((i % cols * gap, -(i // cols) * gap * 1.1, 0)) @ kit.turn(0, 0, 20) @ (kit.turn(180, 0, 0) if 'under' in opt else Matrix.Identity(4))
            objs += made
            print(part, m.faces())
    bpy.context.view_layer.update()
    rows = -(-len(who) // cols)
    kit.picture(out, objs, (420 * cols, 380 * rows), view=eval(opt.get('view', '(0,-0.75,1)')), samples=int(opt.get('samples', 20)), far=(1.15 if rows == 1 else 1.4) * max(cols * gap, rows * gap * 1.1) * 1.15, lens=42, world=0.9)
    print(round(time.time() - t, 1), 's')
