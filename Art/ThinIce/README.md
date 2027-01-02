# Thin Ice's maps and skaters, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/ThinIce/`; Unity reads the files as set in `Assets/Editor/ThinIce/SkateImport.cs`. They share `kit.py`, `people.py` and `bake.py` with `Art/Heist`, and some of `Art/Masquerade/base.py`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| A skater or the onlookers (`skater.py`), the mills' sails, the lanterns, the broken ice (`pieces.py`) | `python3 export.py` | seconds |
| Snow, brick, paving, roofs, windows, ice (`textures.py`) | `python3 textures.py`, or with one name | seconds each |
| A map's sky (`skies.py`) | `SKATE_MAP=fjord python3 skies.py`, then the light | seconds, and the light |
| A map (`canal.py`, `fjord.py`, `harbour.py`, `palace.py`), or its light | the five steps below | twenty-five minutes on 4 cores |
| The menu's picture (`menu.py`) | `python3 menu.py` | five minutes |

```
export SKATE_MAP=fjord   # or canal, harbour, palace
python3 light.py build
python3 light.py air
python3 light.py fields
python3 light.py town
python3 light.py pack
```

The middle three can run side by side. To see it all in the game's own shaders, without Unity: `Tools/SkatePress`.

## Add a map

1. Its bends and its name in `Course.All` (`Sim/Course.cs`), and its light, air and snow in `SkateMood.All`, both in the same place in the list. The scripts here read them from there.
2. Its lamps and sun in `LIGHT` (`maps.py`), and its sky in `skies.py`.
3. A script with its name: `Make()` builds it, `up(s)` says how high people on the banks stand, `places()` and `crowds()` where the lamps, sails and people are. `palace.py` is the shortest one to start from.
4. The steps above. What comes out goes into `Assets/Resources/ThinIce/<Name>/`.

## Good to know

- `work/` (not in git) keeps every map's `canal.blend`, to open in Blender. Set `SKATE_WORK` to put it elsewhere.
- Every mesh is named `Part_Material`; the canal's parts are `S00`, `S01`... along the way. `SkateLook.cs` has the table of materials.
- Things stand by how far along the canal they are, and how far to the right of its middle: `spot(s, x)`. The line comes from `Course.cs`; after changing a bend, build and light that map again.
- The joints of a skater are in `skater.py`; how they move is in `SkaterPose.cs`.
- `light.py` takes out every triangle that can't be seen from the ice, not even as a reflection. After raising the camera, look again.
- The light is baked: `Fields.png` and `Town.png` for what never moves, `Air.png` for what does and for thin things like reeds, by where they are. `Skate.cginc` has the same numbers as the top of `light.py`.
- The ice mirrors for real: Unity draws everything once more upside down. It costs as much as the canal does, so mind the triangles.
- `Places.txt` tells the game where the map's lamps, bulbs, onlookers and mills are. `light.py build` writes it.
- `python3 look.py out.png 560` draws a quick preview from 560 metres along, on whichever map `SKATE_MAP` names (or `skater`, `back`, `face`, `folk`, `pieces`, `above`).
