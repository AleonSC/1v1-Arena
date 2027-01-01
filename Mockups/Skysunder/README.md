# Skysunder, clean look: a mockup

The two fighters as they are now, and drawn clean: flat colour in two tones, ink outlines, one line of fire round the body, no cracks. Open `index.html` in a browser and drag the slider. Nothing in the game uses this yet.

- `clean.py`: the new models, made with the tools of `Art/Sunder`. Same joints, forms, paints and names of parts, so the game's poses and forms fit them.
- `shaders.js`: the game's own shaders moved over to WebGL, and the new ones (`clean`, `ink`, `halo`, `flame`).
- `view.js`: the scene, the new colours (`clean` in `FIGHTERS`) and the order things are drawn in.
- `build.py`: writes `models/` (needs the same as `Art/Sunder`): `python3 build.py KilnClean TarnClean`.
- `shot.js`: pictures of the scene, for checking.

What the game would need for it: `clean.py` moved to `Art/Sunder`, two more passes in `SunderBody.shader` (ink and halo, with the way out for them stored in each vertex), the new colours in `SunderLook.cs`, and a flame kind in `SunderGlow.shader`.

# Skysunder, storm look: a second mockup

Nine moves (ki blasts, hits, a dash, a beam, a beam clash, a block, charging, going up into the last form, and each fighter's finale), and an aura that grows with the ki bar (`kiBehind` and `kiBefore` in `storm.js`; in the game it does not depend on the bar yet), with the game's present effects on the left of the slider and a storm of ink and light on the right. Open `storm.html`. Nothing in the game uses this yet.

- `storm-shaders.js`: the dark sky and light (`stormCommon`, `stormSky`), the fighter lit by what it holds (`hero`, `line`), and one hard-edged shape per effect (`fxInk`, `fxCut`, `fxRing`, `fxArc`, `fxCore`, `fxStreak`, `fxBeam`, `fxBurst`, `fxShield`, `fxJet`, `fxAura`, `fxChip`, `fxBoom`). No textures.
- `storm.js`: the scene, the colours (`INK`), and when everything comes and goes. It uses the models and fighters of `view.js`.
- `storm-moves.js`: every move but the beam, the block and the charge. Its poses and timings are the game's own (`SunderPose.cs`, `Rules.cs`), some times drawn out a little to be seen.
- `storm-shot.js`: pictures of it, for checking.

What the game would need for it: the clean fighters above, the `fx` shapes as new kinds in `SunderGlow.shader`, the storm's colours in `Sunder.cginc` and `SunderSky.shader`, `Happen`, `DrawBlast`, `DrawBolts`, `DrawTrails`, `DrawZone`, `Ray` and `DrawAura` in `SunderView.cs` drawn with them, and a tipped camera for a big beam in `SunderCamera.cs`.
