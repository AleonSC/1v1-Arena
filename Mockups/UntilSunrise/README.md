# Until Sunrise, as an old horror film

A mockup of the game as a black and white film from around 1930, seen through a projector. It has since been built into the game (`Assets/Scripts/Scenarios/UntilSunrise/NightFilm.cs`; `Tools/NightFrames` draws that). The graveyard, the monster and the survivor are the game's own (`Tools/NightShapes` writes them down); only light, lens and film are new. The pictures show the models of that time: they have since been resculpted with knees and elbows, which `scene.py` doesn't pose, so draw new pictures with `Tools/NightFrames`.

- **`pictures/reel.mp4`**: how it moves: countdown, title card, survivor, monster, sunrise.
- **`1-survivor`**, **`2-monster`**, **`3-sunrise`**, **`4-title`**: stills.

What makes the look:

- **Film**: silver grain, scratches, dust, a hair stuck in the gate, flicker, a frame that never sits quite still, rounded corners, a lamp brighter in the middle.
- **Light**: fog along the ground, hard moonlight, a glow round anything bright. Old film hardly sees red, so the monster's flesh goes black and its bones stay white.
- **No colour to go by**: what used to glow in a colour (trap rings, footprints, eyes) glows white. The monster sees the survivor pale as a ghost.
- **Words**: a countdown leader before the round, a title card with your role, letters that jitter as if drawn on every frame, and "The End" when the sun comes up.

The game's settings have a "Film flicker" switch that turns flicker, jitter and the white flash between shots down.

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR fonttools brotli   # and dotnet 8, npm, ffmpeg
./run.sh .5        # small and quick; ./run.sh for full size, STILLS=1 without the reel
```
