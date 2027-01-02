# Dumpster Dive's pit, rubbish and divers, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/DumpsterDive/`; Unity reads the files as set in `Assets/Editor/DumpsterDive/DumpImport.cs`. They share `kit.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| A piece of rubbish (`junk.py`), a diver (`diver.py`), the incinerator (`furnace.py`) or the gulls | `python3 export.py junk`, `diver`, `furnace` or `gull` | seconds |
| The pit, its walls and what's stuck in the heaps (`pit.py`, `ground.py`) | `python3 export.py pit`, then the test `BakeThePiles` | a minute, half a minute |
| Labels and signs (`textures.py`) | `python3 textures.py`, then `junk`, `furnace` and `pit` | seconds |
| The menu's picture and the banana on the scoreboard (`menu.py`) | `python3 menu.py` (`python3 menu.py draft` for a quick look, in `work/`) | minutes |

- **One material does for everything.** Each vertex says what it is made of (`KINDS` in `base.py`); `DumpSolid.shader` works out the look of card, bags, rust and so on.
- **The heaps** are in `Pit.cs` (`Drifts`); `ground.py` reads them from there. The script also measures the ground it made into `Ground.bytes`, which is what the game walks on.
- **Loose rubbish** is tipped out by the game's own physics and saved in `Piles.bytes`. Do that again (the test `BakeThePiles` in `Tests/DumpTests.cs`) after changing the ground, or how big or heavy a piece of rubbish is.
- A new kind of rubbish needs a model in `junk.py` and a line in `Junk.cs` (weight and the balls it collides with), both under the same name. `Box2`, `Box3`… are more looks for the same thing.
- A diver's limbs start at the joint and run along z. Their lengths are in `diver.py` and in `DumpPose.cs`. Change both.
- Where the button, the tray and the mouth of the incinerator are is in `furnace.py` and in `Pit.cs`. Change both.
- After `menu.py` moves the camera, put the place of the fire it prints into `Divers` in `GameArt.cs`.
- `python3 look.py junk`, `diver`, `furnace` or `pit` draws a quick preview into `work/`.
