# Accident Prone

A mockup for a new horror game, one against one, after the films where Death comes back for whoever got away. One of you is just trying to get out of the house by 8:00. The other one is Death, who isn't allowed to touch anybody, only to nudge things.

So far these are only pictures of how it could look.

## The four looks

Each picture shows the same morning, at 7:52: the toast is done, the bath upstairs is running over, and a bony hand is at work.

| | |
|---|---|
| ![](pictures/1-card.jpg) | ![](pictures/2-clay.jpg) |
| ![](pictures/3-contraption.jpg) | ![](pictures/4-thriller.jpg) |

- **`1-card`**: the safety card from an airplane. The arrows that usually tell you how to survive show what Death is planning.
- **`2-clay`**: a stop-motion film out of clay, with fingerprints and all.
- **`3-contraption`**: an old Sunday comic about a needlessly complicated machine, with letters and an explanation.
- **`4-thriller`**: through your own eyes, like the films. You only ever see Death in something shiny.

## How it could play (all open)

- **You** have a list: shower, get dressed, toast, coffee, keys, and out by 8:00. You choose the order and the way round the house.
- **Death** has five nudges for the whole morning. Each one moves a single thing a little: a ball to the edge of a shelf, a tap left on, a skate on the stairs. What happens then is up to gravity and to you.
- **You can undo a nudge** if you notice it: turn off the tap, pick up the skate. That costs you time.
- Then you swap. Whoever lasts longer wins.

The furniture is from [Model-Storage](https://github.com/AleonSC/Model-Storage) (`packs/`). The person made of clay, the toaster and everything that belongs to Death are new.

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR scikit-image
export MODEL_STORAGE=/path/to/Model-Storage PRONE_WORK=/tmp/prone
python3 looks.py card 2 1          # and inset 2 1, contraption 2 2, clay 1 32, thriller 1 64; .5 10 for a quick look
python3 finish.py                  # the printing, the film
node hud.js /tmp/prone             # what's on the screen, into pictures/
```
