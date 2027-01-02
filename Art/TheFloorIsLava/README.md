# The Floor Is Lava, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/TheFloorIsLava/`; Unity reads the files as set in `Assets/Editor/TheFloorIsLava/LavaImport.cs`. They share the living room's tools and characters (`../Den`) and Heist's (`../Heist/kit.py`, `bake.py`).

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| What moves, or the lava itself (`toys.py`, `Lava()` in `house.py`, `export.py`) | `python3 export.py Fan Plane` (no names = all) | seconds |
| The wallpapers, or the pattern of the lava (`textures.py`) | `python3 textures.py Stars Leaves Flow` | seconds |
| The menu's picture (`menu.py`) | `python3 menu.py`, then `python3 ../Den/tv.py covers` | minutes |
| The house, or furniture that never moves (`house.py`, `things.py`) | the steps below | 10 minutes on 4 cores |
| The floor plan (`TheFloorIsLava/Sim/House.cs`) | in Unity: **Tools → 1v1 Arena → Write Lava Layout For Blender**, then the steps | |

```
python3 light.py build
python3 light.py room      # these two can run side by side
python3 light.py lava
python3 light.py pack
python3 light.py map       # how far the nearest thing in the lava is, for its bright edges
```

- `work/` (not in git) keeps `house.blend`, to open in Blender.
- Every mesh is named `Part_Material`. In the house, the part is the room: the game only draws the rooms in view. `base.py` and `LavaLook.cs` hold the same table of materials.
- **Light:** `Light.png` has the lamps and the moon, `Heat.png` what the lava gives: red in the bedroom, green in the rest of upstairs, blue downstairs. The game fades each in as the carpet there melts. Kids and moving things get theirs from `AirRoom.png` and `AirHeat.png`.
- `python3 look.py living` draws a room, `python3 look.py sheet Fan Pool` models side by side, both into `work/`.
- `poses.json` and `items.json` have a few poses and the clothes out of the game (`Stance.Run.cs`, `Locker.cs`), for the menu's picture.

## From AleonSC/Model-Storage

`things.py` brings these in and dresses them in the house's materials. What it read is kept in `stored.npz`, so the repository is only needed (`MODEL_STORAGE=<folder>`) to add more.

- **Custom Story Maker:** bed, desk, chairs, drawers, wardrobe, fridge, stove, sink, tables, washing machine, grand piano, armchair, fireplace, bookshelf, crate, frying pan
- **Space Game:** pool table, grandfather clock, dressing table, television, shelves
- **Hotel Game:** chandelier, sofa, armchair, coffee table
- **PixelClicker:** ceiling fan

The couch, bean bag, teddy bear, books and other small things come from the living room (`../Den/stored.npz`), the kids from `../Den/kid.py`. Everything else is made by the scripts here.
