# The living room, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Den/`; Unity reads the files as set in `Assets/Editor/Den/DenImport.cs`. They share Heist's tools (`../Heist/kit.py`, `bake.py`).

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| The characters, controller, door, clothes, trophies or the rack and discs of Connect Four (`kid.py`, `wear.py`, `four.py`) | `python3 export.py Kid Wear` (no names = all) | seconds |
| A picture or pattern (`textures.py`) | `python3 textures.py Rug Posters` | seconds |
| The menu on the TV: its sunset, or a game's pixel picture (`tv.py`) | `python3 tv.py sky`, `python3 tv.py covers` (needs the .NET SDK, not Blender) | seconds |
| The room, its lamps or what stands in it (`room.py`, `props.py`) | the steps below | 15 minutes on 4 cores |
| The floor plan, seats or poses (`Den/Sim/Floor.cs`, `Stance.cs`) | in Unity: **Tools → 1v1 Arena → Write Den Layout For Blender**, then the steps | |

```
python3 light.py build
python3 light.py lamps     # these three can run side by side
python3 light.py night
python3 light.py extra
python3 light.py around    # what mirrors show
python3 light.py pack
python3 light.py air       # the light on whoever walks about
```

- `work/` (not in git) keeps `den.blend`, to open in Blender. Set `DEN_WORK` to put it elsewhere.
- Every mesh is named `Part_Material`, and the game finds parts by that. `base.py` and `DenLook.cs` hold the same table of materials.
- **The wall behind the camera** (`near()` in `room.py`, parts named `Near_*`) is only shown once the room has been turned: `DenRoom.cs` hides it while the camera stands outside.
- **Connect Four** (`four.py`): the table (part `Four`) and its stools are baked with the room. The rack, its bar and the discs move, so they're a model of their own; the room is only baked with the rack's shadow.
- **Angry faces:** `Scowl` (brows and lids) and `Grit` (teeth) in `kid.py` are only shown in the face-off before a match. Anything new on the head is measured by the game, so noses still meet: `DenKid.cs`, `Measure`.
- **A new thing to wear:** model it in `wear.py` under a name of its own, export, then add a line to `Den/Sim/Locker.cs` that says what it's called and how it's won.
- `python3 look.py room` or `python3 look.py Tv` draws a quick preview into `work/`.

## From AleonSC/Model-Storage

`stored.py` brings these in and dresses them in the room's materials. What it read is kept in `stored.npz`, so the repository is only needed (`MODEL_STORAGE=<folder>`) to add more.

- **Room:** sofa, bean bag, floor lamp, side table with lamp, boombox, lava lamp, record player, guitar, telephone, arcade cabinet, toy robot, teddy bear, books, popcorn, pizza, potted plant, baseball bat
- **To wear:** top, wizard, chef's, party and pirate hats, crown, viking and space helmets, halo, bunny and cat ears, headphones, sunglasses, monocle, mustache, wings, backpack, cape

Everything else is made by the scripts here. The posters, tapes and brands are the arena's own.
