# Redline's cars, strip and crowd, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Strip/`; Unity reads the files as set in `Assets/Editor/Strip/StripImport.cs`. They share `kit.py` with `Art/Heist` and `base.py` with `Art/Hush`.

```
pip install bpy==5.3.1 numpy scipy pillow
export MODEL_STORAGE=/path/to/Model-Storage   # the repository, with its large files; ../model-storage if you leave this out
```

| Changed | Run | Takes |
|---|---|---|
| The racers, start lights (`car.py`) or people (`crowd.py`) | `python3 export.py` | seconds |
| What stands along the strip (`world.py`), or its light | `python3 light.py build`, then `ground` and `things` (side by side if you like), then `pack` | 5 minutes |
| The menu's picture (`menu.py`), after `light.py build` | `python3 menu.py` (`python3 menu.py quick` for a quick look, in `work/`), then `python3 ../Den/tv.py covers` | 2 minutes |

- **From Model-Storage:** the racers (Supercar) and the finish gantry (Racing Game), the gas station, palms, water tower, cones and some parked cars (Custom Story Maker), the bus, van, saloon and concrete barriers (RE4R), and more parked cars (Forest Horror, Hanging Woman).
- **Measures** are at the top of `base.py`, and in `StripLook.cs`, `Strip.cginc` and `Sim/Rules.cs`. Change all of them.
- **Light** is baked: on the ground into `Light.png`, on everything else into its vertices. The game adds only what moves: headlights, tail lights, exhausts, the start lights. After changing the sky, set `DUSK` in `Strip.cginc` to what is left of it on bare ground.
- **Colours** of cars and shirts are filled in by the game. `SLOTS` in `base.py` says what each face is.
- `python3 car.py` draws a car into `work/car.png`.
- After `menu.py` moves the cars, put the places of their lamps into `RedLamps` and `BlueLamps` in `GameArt.cs`.
