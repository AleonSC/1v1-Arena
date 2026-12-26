# Skysunder, clean look: a mockup

The two fighters as they are now, and drawn clean: flat colour in two tones, ink outlines, one line of fire round the body, no cracks. Open `index.html` in a browser and drag the slider. Nothing in the game uses this yet.

- `clean.py`: the new models, made with the tools of `Art/Sunder`. Same joints, forms, paints and names of parts, so the game's poses and forms fit them.
- `shaders.js`: the game's own shaders moved over to WebGL, and the new ones (`clean`, `ink`, `halo`, `flame`).
- `view.js`: the scene, the new colours (`clean` in `FIGHTERS`) and the order things are drawn in.
- `build.py`: writes `models/` (needs the same as `Art/Sunder`): `python3 build.py KilnClean TarnClean`.
- `shot.js`: pictures of the scene, for checking.

What the game would need for it: `clean.py` moved to `Art/Sunder`, two more passes in `SunderBody.shader` (ink and halo, with the way out for them stored in each vertex), the new colours in `SunderLook.cs`, and a flame kind in `SunderGlow.shader`.
