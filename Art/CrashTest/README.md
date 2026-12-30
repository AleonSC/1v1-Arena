# Crash Test's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/CrashTest/`; Unity reads the files as set in `Assets/Editor/CrashTest/CrashImport.cs`. They share `kit.py`, `bake.py` and the skeleton in `people.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| Something that moves: fighter (`tester.py`), knife, shield, hands, dummies, the sled, its gates and beacons (`pieces.py`) | `python3 export.py Knife Tester` (no names = all) | seconds |
| Posters and screens | `python3 textures.py` | seconds |
| The room, its lamps or what stands in it (`lab.py`) | the three steps below | ten minutes on 4 cores |

```
python3 light.py build
python3 light.py bake
python3 light.py pack
```

- `work/` (not in git) keeps `lab.blend`, to open in Blender. Set `CRASH_WORK` to put it elsewhere.
- Every mesh is named `Part_Material`, and the game finds parts by that. `base.py` and `CrashLook.cs` hold the same table of materials.
- The fighters' bones have the lengths that `Pose` in `Fighter.cs` counts on, because the knife is tested against them. The dummies stand and the sled runs where `Lab.cs` says: `base.py` has the same numbers. Change both.
- Whatever can be stabbed keeps where each point was on the model in its second and third texture coordinates: `Crash.shader` puts the wounds there.
- The light is baked. `Light.png` is on everything that stands still, and `Around.png` is what shiny things mirror.
- `python3 look.py out.png tester` draws a quick preview (`pieces`, `sled`, `dummy`, `tester`, `head`, `room`, `room2`, `rails` or `window`).
