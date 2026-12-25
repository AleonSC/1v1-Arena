# Thin Ice's canal, town and skaters, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Skate/`; Unity reads the files as set in `Assets/Editor/Skate/SkateImport.cs`. They share `kit.py`, `people.py` and `bake.py` with `Art/Heist`, and some of `Art/Masquerade/base.py`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| A skater or the onlookers (`skater.py`), the mills' sails, the lanterns, the broken ice (`pieces.py`) | `python3 export.py` | seconds |
| Snow, brick, paving, roofs, windows, ice, the sky (`textures.py`) | `python3 textures.py`, or with one name; after the sky also the light | seconds each |
| The canal, its banks or the town (`canal.py`), or the light | the five steps below | twenty-five minutes on 4 cores |
| The menu's picture (`menu.py`) | `python3 menu.py` | five minutes |

```
python3 light.py build
python3 light.py air
python3 light.py fields
python3 light.py town
python3 light.py pack
```

The middle three can run side by side.

- `work/` (not in git) keeps `canal.blend`, to open in Blender. Set `SKATE_WORK` to put it elsewhere.
- Every mesh is named `Part_Material`; the canal's parts are `S00`, `S01`... along the way. `SkateLook.cs` has the table of materials.
- Things stand by how far along the canal they are, and how far to the right of its middle: `spot(s, x)`. **`base.py` and `Course.cs` draw the same line.** Change both.
- The joints of a skater are in `skater.py`; how they move is in `SkaterPose.cs`.
- `light.py` takes out every triangle that can't be seen from the ice, not even as a reflection. After raising the camera, look again.
- The light is baked: `Fields.png` and `Town.png` for what never moves, `Air.png` for what does and for thin things like reeds, by where they are. `Skate.cginc` has the same numbers as the top of `light.py`.
- The ice mirrors for real: Unity draws everything once more upside down. It costs as much as the canal does, so mind the triangles.
- `Places.txt` tells the game where the lamps, bulbs, onlookers and mills are. `light.py build` writes it.
- `python3 look.py out.png 560` draws a quick preview from 560 metres along (or `skater`, `back`, `face`, `folk`, `pieces`, `above`).
