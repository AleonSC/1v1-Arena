"""Writes the models into Assets/Resources/FloorWar: python3 export.py [Men] [Things] [House] [Props]. About two minutes, or one if each runs by itself."""
from base import *
import men, things, house, gear

FILES = {'Men': {f.__name__: f for f in men.ALL}, 'Things': things.ALL, 'House': house.ALL, 'Props': gear.ALL}

if __name__ == '__main__':
    for name in sys.argv[1:] or FILES:
        kit.clear(); m = parts({n: f() for n, f in FILES[name].items()}); root, made = m.objects()
        kit.export(name, [root] + made); print(name, m.faces(), 'triangles', os.path.getsize(os.path.join(OUT, name + '.fbx')) // 1024, 'KB')
