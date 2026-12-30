# Shotgun: four looks

A mockup for a new game, one against one: race from the store across the parking lot, first into the front passenger seat. Nothing of it is in Unity yet. Each picture shows the same moment. You are blue, the rival is red.

- **`1-summer`**: a warm late afternoon, seen from behind you.
- **`2-storm`**: the same errand as a disaster movie.
- **`3-flyer`**: a supermarket's weekly ad, cut out and badly printed, seen from above.
- **`4-card`**: an airplane safety card, the whole lot at an angle.

In the way: a car backing out, a row of carts, a shopper, geese, cones around a pothole, a speed bump. Sabotage: throw a melon, spill milk, lock the car's doors with the key, shove, and a banana peel. All of it, the rounds, the keys and the distances are open to change.

Cars, people, props and shops are from [Model-Storage](https://github.com/AleonSC/Model-Storage) (`packs/`); the bodies in 1 and 2 are Hush's.

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR
export MODEL_STORAGE=/path/to/Model-Storage SHOTGUN_WORK=/tmp/shotgun
python3 looks.py icons 1 32; python3 looks.py summer 1 48   # storm 1 64, flyer 1 6, card 1 3; summer .5 16 for a quick look
python3 press.py summer storm flyer card                    # film, rain, ink and lines
node shot.js /tmp/shotgun                                   # the UI on top, into pictures/
```

`folk.py` and `stage.py` load and place models, `lot.py` is the parking lot, `hud.html` the UI. The fonts are from Google Fonts under the SIL Open Font License.
