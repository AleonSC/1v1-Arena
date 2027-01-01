# Skysunder's models, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Sunder/`; Unity reads the files as set in `Assets/Editor/Sunder/SunderImport.cs`. They share `kit.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy pillow
```

| Changed | Run |
|---|---|
| Kiln or Tarn (both in `clean.py`) | `python3 export.py Kiln` or `python3 export.py Tarn` |
| The columns, the rim, the rubble (`basin.py`) | `python3 export.py Basin Rubble` |
| Everything | `python3 export.py` |

- `python3 look.py out.png Kiln` draws all five forms side by side; `python3 look.py out.png Tarn 4` only the last.
- `work/` (not in git) keeps a `.blend` of each model, to open in Blender. Set `SUNDER_WORK` to put it elsewhere.
- Every mesh is named `Part_Material`, or `Part-Forms_Material` for one that is only there in some forms: `Head-4_Shell` shows only in the last.
- A fighter has no colours of its own. Each vertex says which of four paints it takes, how dark it is, how much it glows and how shiny it is. The paints are in `FORMS` in `base.py` and in `Coats` in `SunderLook.cs`: change both.
- `kiln.py` and `tarn.py` also hold the older, rougher fighters. Only the mockup still shows them.
- The ink round a fighter is pushed out along a direction that `Assets/Editor/Sunder/SunderEdge.cs` works out as Unity reads the file.
- The joints are in `REST` in `kiln.py` and `tarn.py`, and in `Build` in `SunderFighter.cs`. The columns are in `basin.py` and in `Sim/Basin.cs`. Change both there too.
