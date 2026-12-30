# The game's name in neon

A sign for the chimney over the fireplace, where the Apex Rush poster hangs. **Picked: 1, block.** Nothing here is in the game yet.

| | What it is |
|---|---|
| ![](pictures/block-close.jpg) | **1. Block:** big capitals, red and blue like the game nook's sign |
| ![](pictures/script-close.jpg) | **2. Script:** pink handwriting, underlined |
| ![](pictures/tally-close.jpg) | **3. Tally:** four strokes and a fifth that stays dark, because that one didn't count |

From where you walk in, with the sign and as it is now:

![](pictures/block-room.jpg)
![](pictures/now-room.jpg)

`python3 sign.py` makes all pictures again, about ten minutes on 4 cores. `python3 sign.py block close 10 --small` is a quick try, into `Art/Den/work`. Needs what `Art/Den` needs and `pip install Hershey-Fonts`.

What it needs in the game: its tubes as a model in `lounge.py` in place of the poster, its lights in `light.py`, and the room baked again. If the tubes are to flicker, their light needs a layer of its own, as the fire's has.
