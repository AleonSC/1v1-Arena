"""Moments of a round with other figures in it, played and printed as Art/Taken/press.py does.

    python3 game.py farmer/bedtime alien/brain <moment> [<moment> ...]      work/<farmer>-<alien>/<moment>.png

LINES=1080 is how high, HUD=0 leaves out what's written over it. The game's own files stay as they are: what's made goes to the work folder."""
import os, sys, shutil
HERE = os.path.dirname(os.path.abspath(__file__)); BASE = os.environ.get('TAKEN_WORK', os.path.join(HERE, 'work'))
if __name__ == '__main__':
    pair, moments = sys.argv[1:3], sys.argv[3:]
    os.environ['TAKEN_WORK'] = work = os.path.join(BASE, '-'.join(p.split('/')[1] for p in pair))
    from look import *
    made = os.path.join(work, 'made'); os.makedirs(made, exist_ok=True); own = press.MADE
    for f in os.listdir(own):
        if not f.endswith('.meta') and not os.path.exists(os.path.join(made, f)): os.symlink(os.path.abspath(os.path.join(own, f)), os.path.join(made, f))
    press.MADE = made; press.FONTS = os.path.join(own, '..', 'Fonts')
    kit.OUT = made
    for name in pair:
        who, what = name.split('/')
        if what == 'today': continue
        f = os.path.join(made, who.capitalize() + '.fbx')
        if os.path.islink(f): os.remove(f)
        kit.clear(); root = bpy.data.objects.new(who.capitalize(), None); bpy.context.scene.collection.objects.link(root); obs = [root]
        for p in parts(name):
            for o in p.objects(parent=False)[1]: stand.inks.ink(o.data); o.parent = root; obs.append(o)
        kit.export(who.capitalize(), obs)
    if os.environ.get('BUILT'): press.build = lambda: None
    lines = int(os.environ.get('LINES', 1080)); press.run(moments, 0, lines); machine = press.Press(False)
    for m in moments:
        if os.path.exists(f'{press.SHOTS}/{m}.txt'): machine.picture(m, os.environ.get('HUD') != '0').save(os.path.join(work, m + '.png'))
        else: print('no picture of', m)
