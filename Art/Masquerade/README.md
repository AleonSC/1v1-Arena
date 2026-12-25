# Masquerade's ballroom and guests, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Masquerade/`; Unity reads the files as set in `Assets/Editor/Masquerade/MasqueradeImport.cs`. They share `kit.py` and `bake.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| A costume (`guests.py`), the roses, the glasses, the clock's hands | `python3 export.py` | seconds |
| The wallpaper, the portrait, the menu's picture (`textures.py`) | `python3 textures.py damask`, `portrait` or `menu` | seconds; `menu` five minutes |
| The room or what stands in it (`ball.py`), or the light | the five steps below | ten minutes on 4 cores |

```
python3 light.py build
python3 light.py air
python3 light.py around
python3 light.py still
python3 light.py pack
```

- `work/` (not in git) keeps `ball.blend`, to open in Blender. Set `MASKED_WORK` to put it elsewhere.
- Every mesh is named `Part_Material`. `BallLook.cs` has the table of materials.
- **Keep it fair.** Guest number i wears look i % 5, and `BallGuest.cs` moves everybody by the same rules. Nothing in the picture may depend on who is a player, and no costume may come near red or blue.
- Things stand where `Ballroom.cs` says; `base.py` has the same numbers. The joints of a guest are in `guests.py` and in `BallGuest.cs`. Change both.
- The light is baked. `Light.png` is for what never moves, `Air.png` for the guests (by where they stand), and `Around.png` is what everything shiny mirrors. The chandeliers are never seen, only their light and their reflection.
- `python3 look.py out.png room` draws a quick preview (`room`, `near`, `left`, `right`, `guests`, `faces`, `above` or `backs`).
