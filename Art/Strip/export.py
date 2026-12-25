"""Writes everything that moves: python3 export.py. The strip itself comes from light.py."""
from base import *
import car, crowd

if __name__ == '__main__':
    kit.clear()
    m = Model('Racer'); m.join(car.Racer(), Matrix.Identity(4)); m.shade_corners(0.5, 0.5, rays=24)
    for i in range(2): m.join(car.number(i), Matrix.Identity(4))
    for w in car.AXLES: m.join(car.Wheel(w), Matrix.Identity(4))
    m.join(car.Chute(), Matrix.Identity(4))
    for name, m in (('Racer', m), ('Tree', car.Tree()), ('Folk', crowd.Folk())):
        root, made = m.objects(); kit.export(name, [root] + made)
        print(name, m.faces(), 'triangles', os.path.getsize(os.path.join(OUT, name + '.fbx')) >> 10, 'KB')
