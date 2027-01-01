"""Makes every model that moves, one FBX each, in Assets/Resources/Den:

    python3 export.py           all of them
    python3 export.py Kid Wear  only these

The room itself, with its lighting, is made by light.py.
"""
from base import *
import basement, bedroom, egg, furniture, toys, cabinet, four, games, hall, kid, kitchen, polaroid, room, shop, wear

ALL = {f.__name__: f for f in (basement.Storage, basement.CellarDoor, bedroom.Bedroom, furniture.Furniture, toys.Toys, room.Door, room.Slider, room.Fan, hall.ClosetDoor, egg.Egg, cabinet.Stick, four.Four, games.Games, kitchen.Kitchen, kitchen.Treats, kid.Kid, kid.Pad, wear.Wear, wear.Trophy, shop.Shop, shop.Mail, polaroid.Polaroid)}


def one(name):
    kit.clear(); root, meshes = ALL[name]().objects(); root.name = name
    kit.export(name, [root] + meshes)
    print(f'{name:8} {sum(len(p.vertices) - 2 for o in meshes for p in o.data.polygons):6} triangles  {os.path.getsize(os.path.join(OUT, name + ".fbx")) >> 10:5} KB  {len(meshes)} meshes', flush=True)


if __name__ == '__main__':
    for n in sys.argv[1:] or ALL: one(n)
