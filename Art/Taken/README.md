# Taken's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Taken/`; Unity reads the files as set in `Assets/Editor/Taken/TakenImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow
```

Some of the farm's furniture and tools come from the [Model-Storage](https://github.com/AleonSC/Model-Storage) repository. Clone it next to this one (with Git LFS), or set `MODEL_STORAGE` to where it is. Only `export.py farm` needs it.

| Changed | Run | Takes |
|---|---|---|
| A prop, the ship, somebody, the corn (`things.py`, `ship.py`, `farmer.py`, `alien.py`, `people.py` for hands and cows, `plants.py`) | `python3 export.py props ship alien farmer cow plants` (only the ones you need) | seconds to a minute each |
| The buildings, ground or yard (`farm.py`, `things.py`) | `python3 export.py farm` | 1 minute |
| The plan of the farm (`Farm.cs`) | in Unity: **Tools → 1v1 Arena → Write Farm Layout For Blender**, then `python3 export.py farm props` | |
| A colour in the farm, without Model-Storage | `python3 repaint.py Farm` | 1 minute |
| The menu picture (`menu.py`), also after changing the farmer or the ship | `python3 menu.py` (`draft` = all of it at once, in `work/`) | half a minute |

## The comic look

- **Colours:** `inks.py` has the inks. Every separate piece of a model gets one of them, flat; the shaders make the shade and `TakenPage.shader` the lines and dots. So a detail with its own colour must be a piece of its own. `I('gold')` picks an ink by name.
- **Look at a model:** `python3 stand.py farmer crate ship` prints it from three sides into `work/`.
- **Look at the game:** `python3 press.py list` plays a round without Unity and says what happens when; `python3 press.py 20 shot1+0.05=farmer` draws those moments. More in the file itself. It needs the .NET 8 SDK, `glslangValidator`, `spirv-cross` and `pip install moderngl`. `menu.py` and `stand.py` use it too.

## Good to know

- There are no textures: a vertex carries its colour, how much light gets there, and what it is made of (`KINDS` in `yard.py`). `TakenSolid.shader` draws the grain, rust and straw in ink, and has the same list.
- The game finds parts by name: `Roof0`... are the pieces the beam pulls off, in the order of `Farm.Roofs`, and every hideout has one too.
- People are one mesh for each limb. `TakenPose.cs` has the same lengths as `clothes.py`, which also has the tools for laying clothes, straps and creases on a body.
- The alien's cape is part of its torso and doesn't move on its own. It ends above the knees and stands a little off the back, so legs don't poke through it when it runs or leaps.
- `work/` (not in git) is for previews. Set `TAKEN_WORK` to put it elsewhere.
