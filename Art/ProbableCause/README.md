# Probable Cause's car, bridge and people, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/ProbableCause/`; Unity reads the files as set in `Assets/Editor/ProbableCause/CauseImport.cs`. They share `bench.py` and `cars.py` with `Art/Getaway`.

```
pip install bpy==5.3.1 numpy scipy pillow
export MODEL_STORAGE=/path/to/Model-Storage   # the repository, with its large files; ../Model-Storage if you leave this out
```

| Changed | Run | Takes |
|---|---|---|
| The driver's car (`wagon.py`) | `python3 export.py wagon` | seconds |
| Driver, officer (`people.py`) | `python3 export.py driver officer` | seconds |
| The dog (`people.py`) | `python3 export.py dog` | seconds |
| Package, bag, torch, notebook, computer; cruiser, truck, traffic (`props.py`) | `python3 export.py props cars` | seconds |
| The bridge, its banks and the river (`bridge.py`) | `python3 export.py bridge`; if the ground moved, `road` as well | seconds |
| What grows there (`road.py`) | `python3 export.py road` | seconds |
| The hiding spots, or how far down the river is (`Sim/Car.cs`) | **Tools → 1v1 Arena → Write Car Layout For Blender** in Unity, then `python3 export.py wagon` | a minute |
| The menu's picture (`menu.py`) | `python3 menu.py` (`python3 menu.py draft` for a quick look, in `work/`), then `python3 ../Den/tv.py covers` | a minute each |

- **`bridge.py` needs nothing from Model-Storage.** **From there:** the pines, the bushes and the dog, and through `Art/Getaway/cars.py` the cars. The rest is made here.
- **Every spot has a lid** (`Lid0` to `Lid15` in `wagon.py`, in the order of `Car.Spots`), round the hinge it opens on. How it moves is in `CauseWagon.cs`.
- **If you move a post or a door,** move its block in `Car.Blocks` as well: that's what the officer can't see through.
- **Names matter:** the game looks every part up by its name. `send()` in `layby.py` makes sure that Blender doesn't add a `.001`.
- **Nobody has arms.** A hand is a white glove with a cuff in its player's colour, one model for each shape (`HandOpen`, `HandFist`, `HandGrip`…). Where it goes is up to `CausePose.cs`, so a new gesture needs no Blender unless it needs a new shape.
- **What a surface is made of** goes along in the model (`KINDS` in `layby.py`); `CauseSolid.shader` prints it in a few flat inks. Colours are for its lit side: in the dark it's navy, whatever it is. There are no textures, only the menu's picture.
- **The menu's picture** is a moment of a real round, drawn by the game's own shaders: `menu.py` runs `Tools/CauseFrames`, which says what it needs.
- `python3 wagon.py draft inside1` draws one view of the car into `work/`; the others are listed in `SHOTS` at the bottom. `people.py`, `props.py`, `bridge.py` and `road.py` can do the same.
