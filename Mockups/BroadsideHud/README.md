# Broadside, what's written over the picture

Three looks for its HUD, to pick from. **`3-black-flag` was picked and is in the game** (`ShipHud.cs`; its pictures come from `Art/Broadside/hud.js`). Each shows the same five moments: at the wheel, aiming a gun, loading it, bailing in the squall, and the end.

- **`1-chart`**: torn pieces of a sea chart. Both ships are drawn from the side, the water rising inside them, a red cross on every hole. The aim is a treasure map's dotted line.
- **`2-brass`**: brass and oak. The water stands behind a port light, a slow match burns down while a gun loads.
- **`3-black-flag`**: black sailcloth. Each ship has a flag that the sea fills, up beside the score; the rudder is a skull on a rope. The bottom corners stay free.

New in all three, compared with the HUD before: which of the four guns are loaded, always in sight. The strip with the score is the arena's own and stays.

```
pip install bpy==5.3.1 numpy scipy pillow xatlas
python3 scene.py            # the game's own models from the game's own cameras, into work/: 9 minutes on 4 cores (`draft`: 2)
node shot.js                # all fifteen, to pictures/; needs Playwright
node shot.js 1-chart/gun    # only that one
```

`hud.js` has the three looks. The letters are fonts the game has.
