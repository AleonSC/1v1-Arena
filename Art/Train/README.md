# Last Train's train, gunmen and desert, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Train/`; Unity reads the files as set in `Assets/Editor/Train/TrainImport.cs`. They share `kit.py` and the skeleton in `people.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow
```

| Changed | Run | Takes |
|---|---|---|
| Any model (`gunman.py`, `cars.py`, `desert.py`) | `python3 export.py`, or `python3 export.py Gunman` for one | seconds |
| Where cactuses, rocks and poles stand (`plant.py`; it writes the list in `TrainLand.cs`) | `python3 plant.py` | seconds |
| The menu's picture | `python3 look.py menu` | minutes |
| The pictures on the cards | `python3 look.py cards` | minutes |

- Every mesh is named `Part_Material`. What each material looks like is in `TrainSolid.shader`; there are no textures.
- Shade is baked into the corners: a vertex colour is already darker where little light gets, and its alpha says whether the sun does. The sun in `base.py` and `Sun` in `TrainLook.cs` must agree.
- Red and blue share one body. `faces_apart` and the hats in `gunman.py` tell them apart, and `Dyed` takes the player's colour.
- `TrainPose.cs` works out every bone and counts on their lengths: change the skeleton in `gunman.py` and the numbers there together.
- The tunnel is cut open for the camera beside the train: `CutAt` in `TrainLook.cs` goes with the `Slice` in `desert.py`.
- `moment.json` is how the two stand on the menu and the cards.
- `stored/` holds models as they were taken from the [Model-Storage](https://github.com/AleonSC/Model-Storage) repository; `stored.py` gives them this game's materials. The carriage and crate were stored there from RE4R, the water tower, barrel, lantern and cactus from Custom Story Maker, the bush from Forest Horror.
- `python3 look.py out.png red` draws a quick preview (`red`, `blue`, `back`, `face`, `faceblue`, `colt`, `fight`, or the name of any model).
