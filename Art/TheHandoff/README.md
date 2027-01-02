# The Handoff's bridge, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/TheHandoff/`; Unity reads the files as set in `Assets/Editor/TheHandoff/HandoffImport.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| The briefcase, the gold, the note or the moth (`case.py`) | `python3 case.py` | seconds |
| The bridge and its lamp (`bridge.py`) | `python3 bridge.py` | seconds |
| The town across the river, or the fog (`pictures.py`) | `python3 pictures.py` | seconds |
| The picture on its briefing (`menu.py`) | the lines at the top of `menu.py`, then `python3 ../Den/tv.py covers` | 1 minute |

- Every mesh is named `Part_Material`. The bridge's three materials have their own shader, `Bridge.shader`; the case and the moth use the living room's.
- There is no light map. The lamp, the shadows, the wet stones and the fog are worked out in `Bridge.cginc`. A corner's vertex alpha says how much sky it sees.
- **To see it without Unity:** write the poses down with `dotnet run --project ../../Tools/HandoffPoses`, then `python3 look.py talk sold` draws those moments with the game's own shaders. What it needs for that is at the top of `look.py`.
- **To see it move:** `dotnet run --project ../../Tools/HandoffPoses -- film`, then `python3 look.py film` (or `film sold`) makes a little film of each ending.
- A Unity project works in gamma or in linear colour, and the bridge has to look right in both: `look.py` draws gamma, `look.py --linear` the other one. Light that's drawn over the picture adds up far too fast in gamma: give it to `Over` in `Bridge.cginc`, not to `Out`.
- `look.py` has the same numbers for light and colour as `BridgeLook.cs` and `BridgeView.cs`. Change both.
- `work/` (not in git) keeps the pictures and poses.
