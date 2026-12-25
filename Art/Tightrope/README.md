# Tightrope's gorge, walkers and sticks, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Tightrope/`; Unity reads the files as set in `Assets/Editor/Tightrope/WireImport.cs`. They share `kit.py` and the skeleton in `people.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow
```

| Changed | Run | Takes |
|---|---|---|
| The walkers or their stick (`walker.py`) | `python3 export.py Walker Stick` | seconds |
| The rope, the decks or the gorge (`gorge.py`) | `python3 export.py Rope Deck Gorge` | seconds |
| The menu's picture | `python3 look.py menu` | minutes |

- Every mesh is named `Part_Material`. What each material looks like is in `WireSolid.shader`; there are no textures.
- Shade is baked into the corners: a vertex colour is already darker where little light gets, and its alpha says whether the sun does. `SUN` in `base.py` and `Sun` in `WireLook.cs` must agree.
- Red and blue share one body. `HairRed` and `HairBlue` are what only one of them wears, and `Dyed` takes the player's colour.
- `WirePose.cs` works out every bone of the walkers and counts on their lengths: change `skeleton()` in `walker.py` and the numbers there together.
- The rope is straight here. The game bends it under the walkers: `WireRope.cs` and `RopeAt` in `Wire.cginc` are the same sum.
- `python3 look.py out.png walker` draws a quick preview (`walker`, `back`, `face`, `stick`, `deck`, `gorge` or `fight`). `moment.json` is how the two stand in `fight` and on the menu.
