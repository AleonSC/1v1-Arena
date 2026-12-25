# Taken's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Taken/`; Unity reads the files as set in `Assets/Editor/Taken/TakenImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow
```

Some of the furniture and tools come from the [Model-Storage](https://github.com/AleonSC/Model-Storage) repository. Clone it next to this one (with Git LFS), or set `MODEL_STORAGE` to where it is.

| Changed | Run | Takes |
|---|---|---|
| A prop, the ship, somebody, the corn (`things.py`, `ship.py`, `people.py`, `plants.py`) | `python3 export.py props ship alien farmer cow plants` (only the ones you need) | seconds to a minute each |
| The buildings, ground or yard (`farm.py`, `things.py`) | `python3 export.py farm` | 1 minute |
| The plan of the farm (`Farm.cs`) | in Unity: **Tools → 1v1 Arena → Write Farm Layout For Blender**, then `python3 export.py farm props` | |
| The menu picture (`menu.py`) | `python3 menu.py` (`draft` = a rough one in `work/`) | 3 minutes |

- There are no textures: a vertex carries its colour, how much light gets there, and what it is made of (`KINDS` in `yard.py`). `TakenSolid.shader` draws the wood grain, rust, straw and peeling paint, and has the same list.
- The game finds parts by name: `Roof0`... are the pieces the beam pulls off, in the order of `Farm.Roofs`, and every hideout has one too.
- People are one mesh for each limb. `TakenPose.cs` has the same lengths as `people.py`.
- `work/` (not in git) is for previews. Set `TAKEN_WORK` to put it elsewhere.
