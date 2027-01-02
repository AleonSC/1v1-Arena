# Double Time's song and pictures

Everything else in the game is made by its own code. What is here goes into `Assets/Resources/DoubleTime`:

- `song.py` cuts the parts the game plays out of "Sector 7 Loop" and writes `Sector7Loop.ogg`. The song was made with Suno. Before the game is sold, check that its licence covers that: songs made on Suno's free plan may not be used commercially.
- `draw.js` draws `Signs.png` (letters of the neon signs, in Dela Gothic One) and `Koi.png` (the hologram over the street). Their colours aren't colours but numbers for the shaders: red is the letter or the lines, green the glow or the skin, blue the spots.
- `menu.py` makes the menu's picture out of a moment of a real run, and its two rings. Then: `python3 Art/Den/tv.py covers`

The HUD's lettering is Tektur ExtraBold (SIL Open Font License, `Assets/Resources/Fonts/Tektur-ExtraBold-OFL.txt`).
