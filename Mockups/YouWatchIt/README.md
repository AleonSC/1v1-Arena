# You Watch It: four looks

A mockup for a new horror game, one against one. There's a thing in the room that only moves while nobody's looking at it. You each have a padlock to pick, and you have to look down to do that. So who keeps watching? First to get their lock open gets out, and it grabs whoever it reaches first.

Nothing of it is in Unity yet, and it can't be played.

Each picture shows the same moment: you (blue) have just looked up from your lock, and it's a lot closer than it was. Your rival (red) is still busy picking. An open eye means somebody's watching, a shut one that they're working on their lock.

| | |
|---|---|
| ![](pictures/1-doomtown.jpg) | ![](pictures/2-tailor.jpg) |
| ![](pictures/3-ink.jpg) | ![](pictures/4-mall.jpg) |

- **`1-doomtown`**: a fake house in the desert in 1955, built to be blown up. The time limit is the bomb in the window, the way out is the shelter, and it's broad daylight.
- **`2-tailor`**: a tailor's workshop with one bulb. It has no legs, only a stand, and it leaves scratches on the floor. A tape measure shows how far away it is.
- **`3-ink`**: a page out of an old picture book. Only the two of you have a colour, and the verse tells you what's going on.
- **`4-mall`**: a shopping mall in 1986, after closing. When the time's up, the lights go out.

The furniture is from [Model-Storage](https://github.com/AleonSC/Model-Storage) (`packs/`), and the two players have Hush's bodies. The four mannequins, the hands and the padlock are new (`figure.py`).

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR scikit-image
export MODEL_STORAGE=/path/to/Model-Storage WATCH_WORK=/tmp/watch
python3 looks.py doomtown 1 40     # or tailor, mall; ink 1 3; .5 10 for a quick look
python3 finish.py                  # glow, grain and the pen
node hud.js /tmp/watch             # what's on the screen, into pictures/
```
