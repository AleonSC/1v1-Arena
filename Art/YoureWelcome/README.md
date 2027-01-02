# You're Welcome's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/YoureWelcome/`; Unity reads the files as set in `Assets/Editor/YoureWelcome/CatsImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow
```

The owner's body, the sheds, the furniture and many props come from the [Model-Storage](https://github.com/AleonSC/Model-Storage) repository. Clone it next to this one (with Git LFS), or set `MODEL_STORAGE` to where it is.

| Changed | Run | Takes |
|---|---|---|
| The cat, the owner or the prey (`cat.py`, `owner.py`, `prey.py`) | `python3 export.py cat owner prey` (only the ones you need) | half a minute each |
| The garden (`garden.py`) | `python3 export.py ground house green things far` (only the ones you need) | half a minute each |
| The plan of the garden (`Garden.cs`) | in Unity: **Tools → 1v1 Arena → Write Garden Layout For Blender**, then the line above | |
| The menu picture (`menu.py`) | `python3 menu.py` (`draft` = a rough one in `work/`), then `python3 ../Den/tv.py covers` | 10 minutes |

- There are no textures: a vertex carries its colour, how much light gets there, and what it is made of (`KINDS` in `bench.py`). `CatsSolid.shader` draws the wood grain, stone, cloth and straw, and has the same list.
- Both cats are one model. It only says where the stripes and the white are; `CatsFur.shader` colours them for each player and grows the hair.
- The game finds parts and bones by name (`CatsLook.cs`, `CatsCat.cs`, `CatsOwner.cs`), and the prey's parts too (`CatsWild.cs`).
- The grass isn't here: `CatsGrass.cs` makes it.
- `work/` (not in git) is for previews. Set `CATS_WORK` to put it elsewhere.
