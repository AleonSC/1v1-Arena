# Out of Your Depth

Four looks for a new game, one against one: two little submarines in the dark. A ping shows you your rival, but it also shows you to them, and to the thing that lives down there. Its bait looks like a red submarine, so a ping finds two rivals and only one of them is real.

Nothing here can be played yet. Each picture shows the same moment: you (blue) have just pinged.

- **`1-deepend`**: a public swimming pool at night, and the deep end goes on. Everything on the screen is a pool sign.
- **`2-engraving`**: a hand-coloured plate from an old book of sea monsters. The screen is its captions.
- **`3-porthole`**: from the driver's seat. Everything you know is on the dashboard.
- **`4-soundings`**: no light at all. You see dots where your ping hit something, and only as far as it has got.

The duck, the wreck, the corals, the seaweed and the anchor are from [Model-Storage](https://github.com/AleonSC/Model-Storage) (`packs/`), and the two players have Hush's bodies. The submarine, the fish and its bait are new (`sub()`, `leviathan()` and `lure()` in `deep.py`).

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR scikit-image
export MODEL_STORAGE=/path/to/Model-Storage DEPTH_WORK=/tmp/depth
python3 looks.py deepend 1 28      # or porthole 1 32, engraving 1 4, soundings .62; .5 12 for a quick look
python3 finish.py                  # glow, grain, the engraver's lines and the dots
node hud.js /tmp/depth             # the words on top, into pictures/
```

It uses files from `../Shotgun` and `../QuietPlease`. The fonts are from Google Fonts (SIL Open Font License; Permanent Marker: Apache License 2.0).
