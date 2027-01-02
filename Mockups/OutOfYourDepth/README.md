# Out of Your Depth

Four looks for a new game, one against one: two little submarines in the dark. A ping shows you your rival, but it also shows you to them, and to the thing that lives down there. Its bait looks like a red submarine, so a ping finds two rivals and only one of them is real.

**The driver's seat won, and it can be played:** open `index.html` in a browser, against the computer.

- There's **one chest** on the sea floor, with a fish asleep beside it. Sneak in, touch the chest to pick it up, and take it to the surface before your rival does. If the air runs out (4 minutes), whoever has it wins. It slows you down and it clanks.
- **The fish** wakes up when somebody takes the chest, and sooner if you're loud or shine your light at it from close by. Awake, it goes for noise and light, it's faster than you with the chest, it comes from behind, and it makes no sound while it's after you. Its first bite cracks the window and it spits you out on the other side. **The second is the end**, and your rival wins. Left alone for a while, it goes back to sleep by the chest.
- **It's pitch dark.** Your light shows you the way, and shows the fish where you are (34 m away, further if you point it at it).
- **Three cameras** on the outside (left, rear and right), on the little screen. They see a bit in the dark without giving you away.
- **The lever** is also how loud you are: FULL is heard from 42 m, and STOP is silent.
- **A ping** shows everything within 80 m for a while, and tells your rival and the fish where you are. The bait and the ducks show up as SUB, just like your rival.
- **Torpedoes** don't sink anybody: whoever is hit drops the chest. You have three, and there are a few more in crates by the wrecks. One in the fish makes it flinch, and then it comes for you.
- **The distraction is a rubber duck.** It swims off quacking for 15 seconds, and the fish goes for whatever it hears best. If it eats the duck it has hiccups, so for a while you can hear where it is.

Mouse: steer; W and S: the lever; F: light; 1, 2, 3: cameras; space: ping; left click: torpedo; right click or E: duck. A gamepad works too. `sim.js` has the rules without any drawing, `node check.js` lets the computer play 60 matches against itself to check them, `view.js` draws what's outside the window and `main.js` the instruments. The dashboard itself is a picture made in Blender (`cockpit.py`), and the parts that change are cut out of a second one.

## The four looks

Each picture shows the same moment: you (blue) have just pinged.

- **`1-deepend`**: a public swimming pool at night, and the deep end goes on. Everything on the screen is a pool sign.
- **`2-engraving`**: a hand-coloured plate from an old book of sea monsters. The screen is its captions.
- **`3-porthole`**: from the driver's seat. Everything you know is on the dashboard.
- **`4-soundings`**: no light at all. You see dots where your ping hit something, and only as far as it has got.

The duck, the chest, the crates, the wreck, the bones, the corals, the seaweed and the anchor are from [Model-Storage](https://github.com/AleonSC/Model-Storage) (`packs/`), and the two players have Hush's bodies. The submarine, the fish and its bait are new (`sub()`, `leviathan()` and `lure()` in `deep.py`).

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR scikit-image
export MODEL_STORAGE=/path/to/Model-Storage DEPTH_WORK=/tmp/depth
python3 looks.py deepend 1 28      # or porthole 1 32, engraving 1 4, soundings .62; .5 12 for a quick look
python3 finish.py                  # glow, grain, the engraver's lines and the dots
node hud.js /tmp/depth             # the words on top, into pictures/

python3 cockpit.py 1.25 36         # the dashboard of the playable one -> cockpit/, cockpit.js
python3 pack.py                    # everything outside its window -> models.js
node shot.js                       # pictures of it -> pictures/play-*.jpg
```

It uses files from `Art/Shotgun/source` and `Art/QuietPlease/source`. The fonts are from Google Fonts (SIL Open Font License; Permanent Marker: Apache License 2.0).
