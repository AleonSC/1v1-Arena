# Broadside's ships, sailors and rocks, made in Blender

Scripts for Blender's own Python. They write straight into `Assets/Resources/Broadside/`; Unity reads the files as set in `Assets/Editor/Broadside/BroadsideImport.cs`. They share `kit.py` with `Art/Heist` and `base.py` with `Art/Masquerade`.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
```

| Changed | Run | Takes |
|---|---|---|
| A ship, gun, wheel or sail (`ship.py`), a sailor (`crew.py`), the rocks, the lighthouse, the gulls (`world.py`) | `python3 export.py`, or `python3 export.py Ship` for one | seconds |
| Wood, canvas or ripples (`textures.py`) | `python3 textures.py grain`, `canvas` or `ripples` | seconds |
| The HUD's flags and bones (`hud.js`) | `node hud.js`, or `node hud.js Skull` for one (needs Playwright, not Blender) | seconds |
| The menu's picture (`menu.py`) | `python3 textures.py menu` (`python3 menu.py draft` for a quick look, in `work/`) | two minutes on 4 cores |

- Every mesh is named `Part_Material`. `ShipLook.cs` has the table of materials, `Ships.cginc` how they are lit.
- **The hull has one shape in three places:** `base.py` (the model), `Hull.cs` (what a shot hits, where a sailor walks) and `Ships.cginc` (keeps the sea out of the ship). Change all three.
- Paint is white in the model; the game gives it the player's colour where the vertex colour's alpha is 1.
- Sails are flat here. `Ships.cginc` fills them with wind, and `ShipSail.shader` cuts the holes.
- The blocks beside the gun ports are part of the ship (`tackle` in `ship.py`), and `ShipBody.Sheave` has their spots. The ropes are one model, `Line`, a metre long: the game stretches it.
- A sailor's joints are in `crew.py` and in `ShipCrew.cs`. Change both.
- After `menu.py` moves a ship, put the gun positions it prints into `muzzles` in `GameArt.cs`.
- `hud.js` and `ShipHud.cs` share their measures: change both, then look at it with `node Tools/ShipFrames/frames.js`.
- `python3 look.py out.png ship` draws a quick preview (`ship`, `stern`, `bow`, `deck`, `wheel`, `waist`, `gun`, `crew`, `hands`, `bits`, `world` or `island`).
