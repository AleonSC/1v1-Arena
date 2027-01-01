# Skysunder, clean look: a mockup

The two fighters as they were, and drawn clean: flat colour in two tones, ink outlines, one line of fire round the body, no cracks. Open `index.html` in a browser and drag the slider. The game has looked like the right-hand side since January 2027: see `Resources/Sunder/` and `Scenarios/Sunder/`.

- `Art/Sunder/clean.py`: the new models. Same joints, forms, paints and names of parts, so the game's poses and forms fit them.
- `shaders.js`: the game's own shaders moved over to WebGL, and the new ones (`clean`, `ink`, `halo`, `flame`).
- `view.js`: the scene, the new colours (`clean` in `FIGHTERS`) and the order things are drawn in.
- `build.py`: writes `models/` (needs the same as `Art/Sunder`): `python3 build.py KilnClean TarnClean`.
- `shot.js`: pictures of the scene, for checking.

# Skysunder, storm look: a second mockup

Nine moves (ki blasts, hits, a dash, a beam, a beam clash, a block, charging, going up into the last form, and each fighter's finale), and an aura that grows with the ki bar (`kiBehind` and `kiBefore` in `storm.js`), with the game's old effects on the left of the slider and a storm of ink and light on the right. Open `storm.html`. The game has looked like the right-hand side since January 2027: see `Resources/Sunder/` and `Scenarios/Sunder/`.

- `storm-shaders.js`: the dark sky and light (`stormCommon`, `stormSky`), the fighter lit by what it holds (`hero`, `line`), and one hard-edged shape per effect (`fxInk`, `fxCut`, `fxRing`, `fxArc`, `fxCore`, `fxStreak`, `fxBeam`, `fxBurst`, `fxShield`, `fxJet`, `fxAura`, `fxChip`, `fxBoom`). No textures.
- `storm.js`: the scene, the colours (`INK`), and when everything comes and goes. It uses the models and fighters of `view.js`.
- `storm-moves.js`: every move but the beam, the block and the charge. Its poses and timings are the game's own (`SunderPose.cs`, `Rules.cs`), some times drawn out a little to be seen.
- `storm-shot.js`: pictures of it, for checking.
