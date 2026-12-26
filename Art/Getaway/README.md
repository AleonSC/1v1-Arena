# Getaway's city, cars and pictures, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Getaway/`; Unity reads the files as set in `Assets/Editor/Getaway/GetawayImport.cs`. They share `kit.py` with `Art/Heist` and `base.py` with `Art/Hush`.

```
pip install bpy==5.3.1 numpy scipy pillow
export MODEL_STORAGE=/path/to/Model-Storage   # the repository, with its large files; ../Model-Storage if you leave this out
```

| Changed | Run | Takes |
|---|---|---|
| The cars (`cars.py`) | `python3 export.py cars` | seconds |
| What stands in the streets, the helicopter, the gadgets (`things.py`) | `python3 export.py things` | seconds |
| The houses (`houses.py`) | `python3 export.py houses` | seconds |
| The streets, bridges and ways out (`city.py`), the buildings with a name (`landmarks.py`), the light (`light.py`) | `python3 export.py city` | half a minute |
| **The plan of the city** (`Sim/City.cs`) | In Unity: Tools > 1v1 Arena > Write City Layout For Blender, then `python3 export.py city` | half a minute |
| The pictures of the abilities (`icons.py`) | `python3 icons.py` | half a minute |
| The menu's picture (`menu.py`) | `python3 menu.py`, then `python3 ../Den/tv.py covers` | 2 minutes |

`icons.py draft` and `menu.py draft` give a quick look, in `work/`.

- **From Model-Storage:** the robber's car (Racing Game's supercar), the police car, taxi, van and houses (RE4R), more traffic (Hanging Woman), and most of what stands in the streets (Custom Story Maker, RE4R).
- **The plan** is in `Sim/City.cs` only. The rules drive on it, and `city.json` hands it to Blender, so what you see is what you hit.
- **Light** is baked into `Glow.png`, seen from above: the lamps, shop windows and signs, with the buildings' shadows. The game adds what moves: headlights, siren, searchlight, fire. There are no Unity lights.
- **Every car** has its middle on the ground at 0 and its nose along -y. The wheels are parts of their own.
- **After `menu.py` moves a car,** put the places it prints into `Chased` in `GameArt.cs`.
