# Skysunder, clean look: a mockup

The two fighters as they were, and drawn clean: flat colour in two tones, ink outlines, one line of fire round the body, no cracks. Open `index.html` in a browser and drag the slider. The game has looked like the right-hand side since January 2027: see `Resources/Skysunder/` and `Scenarios/Skysunder/`.

- `Art/Skysunder/clean.py`: the new models. Same joints, forms, paints and names of parts, so the game's poses and forms fit them.
- `shaders.js`: the game's own shaders moved over to WebGL, and the new ones (`clean`, `ink`, `halo`, `flame`).
- `view.js`: the scene, the new colours (`clean` in `FIGHTERS`) and the order things are drawn in.
- `build.py`: writes `models/` (needs the same as `Art/Skysunder`): `python3 build.py KilnClean TarnClean`.
- `shot.js`: pictures of the scene, for checking.

# Skysunder, storm look: a second mockup

Nine moves (ki blasts, hits, a dash, a beam, a beam clash, a block, charging, going up into the last form, and each fighter's finale), and an aura that grows with the ki bar (`kiBehind` and `kiBefore` in `storm.js`), with the game's old effects on the left of the slider and a storm of ink and light on the right. Open `storm.html`. The game has looked like the right-hand side since January 2027: see `Resources/Skysunder/` and `Scenarios/Skysunder/`.

- `storm-shaders.js`: the dark sky and light (`stormCommon`, `stormSky`), the fighter lit by what it holds (`hero`, `line`), and one hard-edged shape per effect (`fxInk`, `fxCut`, `fxRing`, `fxArc`, `fxCore`, `fxStreak`, `fxBeam`, `fxBurst`, `fxShield`, `fxJet`, `fxAura`, `fxChip`, `fxBoom`). No textures.
- `storm.js`: the scene, the colours (`INK`), and when everything comes and goes. It uses the models and fighters of `view.js`.
- `storm-moves.js`: every move but the beam, the block and the charge. Its poses and timings are the game's own (`SunderPose.cs`, `Rules.cs`), some times drawn out a little to be seen.
- `storm-shot.js`: pictures of it, for checking.

# Skysunder in the void: six stages, a third mockup

Event Horizon, Shattered Moon, Star-Eater, Chained Star, Prism Reef and World Gate. Open `stages.html`: look round each one, watch the moves of `storm.js` on it, or see its map from above. The game has had all six since January 2027, rules and all: see `Scenarios/Skysunder/Sim/Stages.cs`.

- `stages.js`: every stage as a list of pieces in metres, its colours and its light. The arena is the game's own 75 m circle; height 0 is 5 m below where the fight starts, with room 20 m down and 26 m up.
- `stage-shaders.js`: the void and what hangs in it, the stone, bone and crystal, the sun and the gate.
- `stage-shot.js`: pictures of it, for checking.
