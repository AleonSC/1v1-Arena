# Updraft: three looks for its UI

**`3-golden-hour` is the one that was built** (`FoldHud.cs`); `Tools/FoldFrames` draws it as it is in the game. Each look is shown at the same three moments: folding, flying, the scores.

- **`1-notebook`**: written in pencil on the same notebook paper as the planes, with the player's colour on one end.
- **`2-boarding-pass`**: the plane's settings on a boarding pass, everything that counts up on an airport's flap board.
- **`3-golden-hour`**: no panels. The settings point at the part of the plane they change, and a line along the bottom shows how far both planes are and where the marked roofs come.

The pictures are in `pictures/`, and what is behind them too, for `Tools/FoldFrames`.

In all three, different from the game as it was:

- A drawing of the plane shows the part that is being changed.
- The other player's half is a small card, so their settings can't be seen while folding.

`ui.py` draws the looks on the game's own 1920 x 1080 canvas, `scene.py` what's behind them (the menu picture's town, the living room's players), `shot.js` takes the pictures. The test glide is a real one, from `Sim/Trial.cs`.

```
pip install bpy==5.3.1 numpy scipy pillow
(cd ../../Tools/KidPoses && dotnet run)                                # the players' poses, once
for k in fold fly tally; do python3 scene.py $k; done                  # some minutes each
python3 -c "from PIL import Image; [Image.open(f'work/{k}.png').convert('RGB').save(f'work/{k}.jpg', quality=88) for k in ('fold', 'fly', 'tally')]"
python3 ui.py && node shot.js
```

The letters (Gochi Hand, Outfit, Barlow Condensed) are from Google Fonts, under the SIL Open Font License. Only the last isn't in the game yet.
