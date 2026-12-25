# Buzz Off's house and drones, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Buzz/`; Unity reads the files as set in `Assets/Editor/Buzz/BuzzImport.cs`. They share `kit.py` and `bake.py` with `Art/Heist`, and some of `Art/Masquerade/base.py`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| A drone, the train, the paw, a hoop, whatever moves (`pieces.py`) | `python3 export.py`, or with one name | seconds |
| Wood, cloth, wrapping paper, labels (`textures.py`) | `python3 textures.py`, or with one name | seconds each |
| Anything in the house, or the way through it (`Course.cs`) | the steps below | about half an hour on 4 cores |
| The menu's picture (`menu.py`) | `python3 menu.py` | a few minutes |
| A model from AleonSC/Model-Storage (`stored.py`) | `MODEL_STORAGE=<its folder> python3 stored.py`, then the house | a minute |

```
python3 solid.py          what drones bump into
python3 light.py build    the house itself
python3 light.py air
python3 light.py page 0   and 1, 2, 3
python3 light.py shine
python3 light.py pack
```

- The house in files: `living.py` (room, couch, presents, railway), `clock.py`, `mantel.py`, `dollhouse.py`, `wall.py`, `kitchen.py` (and the cupboard under the sink), `duct.py`, `tree.py`. `house.py` puts them together.
- One unit is ten centimetres. x is east, y north, z up; Unity has y and z the other way round.
- **The course is only in `Sim/Course.cs`.** `base.py` reads it from there: `spot(s)` is a place on it, `near(p)` how far something is from it. Keep things 0.45 away.
- **After moving anything, run `solid.py`**, or drones will hit what isn't there. The test `ADroneFitsThroughAllOfIt` says where it's too tight.
- What moves is placed by `Sim/Things.cs`; its size is there too, so change both.
- Every mesh is named `Part_Material`. `BuzzLook.cs` has the table of materials, and `Seen.txt` says which parts are drawn from where.
- `light.py build` takes out every triangle that nobody on the course can see. The light is baked: `Light0` to `Light3.png` for what stands still, `Air.png` for what moves, `Shine.png` for reflections. Their alpha says how much of the light is the fire's, so it can flicker. `lift()` in `light.py` sets how dark the night is.
- `work/` (not in git) keeps `house.blend`, to open in Blender. Set `BUZZ_WORK` to put it elsewhere.
- `python3 look.py out.png Clock 16 900 70` draws a quick preview of the clock from 70 units along the course (`Drone` or another moving piece works too, `all` is everything).
