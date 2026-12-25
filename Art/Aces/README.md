# Ace High's planes and sky, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Aces/`; Unity reads the files as set in `Assets/Editor/Aces/AcesImport.cs`. They share `kit.py` with `Art/Heist`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| A plane (`planes.py`), the airship or a balloon (`props.py`) | `python3 export.py Cardinal` (or `Kingfisher`, `Rocket`, `Airship`, `Balloon`) | seconds |
| The islands (`islands.py`), or `Rocks` in `Sim/World.cs` | `python3 export.py Islands` | a minute or two |
| The islands far away | `python3 export.py Far` | seconds |
| How a cloud looks (`clouds.py`) | `python3 clouds.py puffs` | minutes |
| The clouds along the horizon | `python3 clouds.py horizon` | minutes |
| The menu's picture (`menu.py`) | `python3 menu.py` (`quick` for a small one in `work/`) | ten minutes or more on 4 cores |

- `work/` (not in git) keeps a `.blend` of every model, to open in Blender. Set `ACES_WORK` to put it elsewhere.
- **The islands are what you fly into.** `islands.py` reads `Rocks` from `Sim/World.cs`, so move a rock there and run it again. Never move one here.
- Parts that move (`Prop`, `AileronL`, `Rudder` and so on) are named after what they do. Where they hinge is in `AcesPlane.cs`.
- Vertex colours are the paint. Alpha is how glossy it is, except on the islands, where it is how open to the sky a spot is.
- The sun is baked into the islands and `Shore.png`, and stands in `base.py` (`SUN`) and `AcesLook.cs` (`Sun`). Change both, then run `export.py Islands Far`.
