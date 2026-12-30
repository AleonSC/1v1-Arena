"""Pictures of the eight things to steal, on nothing: play/loot-<n>.png, in the game's order."""
import os, sys, math
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(HERE)), 'Art', 'Heist'))
os.environ.setdefault('HEIST_WORK', os.path.join(HERE, 'work'))
import kit, props
for i in map(int, sys.argv[1:] or range(8)):
    kit.clear()
    _, made = props.LOOT[i]().objects()
    kit.bpy.context.view_layer.update()
    kit.bpy.context.scene.render.film_transparent = True
    kit.picture(os.path.join(HERE, 'play', f'loot-{i}.png'), made, (300, 300), view=(-0.25, -1, 0.25), samples=20)
