# Stopgap's junk, tourists, outhouse and plane, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Stopgap/`; Unity reads the files as set in `Assets/Editor/Stopgap/GapImport.cs`. They share `kit.py` with `Art/Heist`, and the workbenches of `Art/DumpsterDive` and `Art/Taken`.

```
pip install bpy==5.3.1 numpy scipy pillow
export MODEL_STORAGE=/path/to/Model-Storage   # the repository, with its large files; ../Model-Storage if you leave this out
```

| Changed | Run | Takes |
|---|---|---|
| A piece of junk (`junk.py`), a tourist (`people.py`), the outhouse, or the plants, plane, vulture and parachute (`scenery.py`) | `python3 export.py junk`, `people`, `outhouse` or `scenery` | seconds |
| The menu's picture (`menu.py`) | `python3 menu.py` (`python3 menu.py draft` for a quick look, in `work/`), then `python3 ../Den/tv.py covers` | minutes |

- **From Model-Storage:** the street lamp, door, rowing boat, sofa, park bench, fridge, bathtub, bookshelf, shopping cart, barrel, crate, traffic cone, whiteboard, fence panel, toilet, vending machine, cactus, dead tree and rocks (Custom Story Maker), the stop sign and the old estate car (Forest Horror). They are repainted here.
- **One material does for everything.** Each vertex says what it is made of (`KINDS` in `bench.py`); `GapSolid.shader` works out the look of wood, paint, cloth, rock and so on.
- **The canyon** isn't here: it is different every round, so the game builds it (`GapLand.cs`). `menu.py` has one of its own.
- **Junk fills exactly the box the rules give it.** Its size is in `junk.py` and in `Sim/Junk.cs`. Change both. New junk needs a model here and a line there, under the same name.
- **A tourist's limbs** start at the joint and run along z. Their lengths are in `people.py` and in `GapPose.cs`. Change both.
- After `menu.py` moves the camera, put the place of the outhouse it prints into `Tourists` in `GameArt.cs`.
- `python3 look.py junk`, `people`, `outhouse` or `scenery` draws a quick preview into `work/`.
