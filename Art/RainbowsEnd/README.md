# Rainbow's End: islands, carriers and gold, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/RainbowsEnd/`; Unity reads the files as set in `Assets/Editor/RainbowsEnd/RainbowImport.cs`. They share `kit.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow
```

| Changed | Run | Takes |
|---|---|---|
| The islands, ivy, beanstalk, cloud or rainbow (`land.py`) | `python3 export.py Course` | half a minute |
| Something that moves, or an island in the distance (`things.py`) | `python3 export.py Hammer` (its name) | seconds |
| The carrier or the sack (`folk.py`) | `python3 export.py Carrier Sack Fill` | seconds |
| Where something stands (`Course.cs`) | in Unity: **Tools → 1v1 Arena → Write Rainbow's End Course For Blender**, then `python3 export.py` | a minute |
| The menu's picture (`menu.py`) | `python3 menu.py`, or `python3 menu.py 400 8` for a quick look in `work/` | minutes |

- `work/` (not in git) keeps a `.blend` of every model, to open in Blender. Set `RAINBOW_WORK` to put it elsewhere.
- **What is seen is built round what is stood on.** `course.json` is written from `Course.cs`; never move an island by hand.
- Every mesh is named `Part_Material`. `RainLook.cs` has the table of materials. `Coat` takes the player's colour.
- There are no textures. Colour, shade and sun are in the vertices; the grain is worked out in `RainSolid.shader`. The top of `base.py` says what each vertex carries.
- Faces must point outwards: Blender shows both sides, the game only one.
- The sun is in `base.py` and in `RainLook.cs`, a carrier's joints in `folk.py` and in `RainWalker.cs`. Change both.
- `python3 look.py Course 0 3.5 -14  0 1.5 10  out.png` draws a quick preview: from where, towards where.
