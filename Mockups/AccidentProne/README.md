# Accident Prone

A mockup for a new horror game, one against one, after the films where Death comes back for whoever got away. One of you is just trying to get out of the house by 8:00. The other one is Death, who isn't allowed to touch anybody, only to nudge things.

**Play it: open `index.html` in a browser.** You play both sides against the computer: first you're late, then you're Death.

![](pictures/play-toast.jpg)

## How it plays

It's 7:52. There's a chore in every room, and you have to be out by 8:00.

| | You | Death |
|---|---|---|
| Look round, point | Mouse | Mouse |
| Do the chore | Hold Space | |
| Set right / nudge | Click and hold | Click and hold |
| Change rooms | 1 to 4, or the list | 1 to 4, or the list |

- **Everything is through your own eyes.** Nothing tells you that something was nudged in another room, so Death's work is safe until you look at it.
- **Death can only nudge what you can't see.** It has six nudges, and there are twelve things: three in every room. A nudge in the room you're in makes a faint scrape on the side where it happened.
- **You look down while you do a chore.** Whatever's shiny there shows Death if it's in the room with you. Let go and look round. Or it's bluffing.
- **Anything that's been nudged goes off after three seconds of work next to it.** It creaks shortly before that. Setting it right starts that over.
- **Then you swap.** Getting out beats not getting out, sooner beats later, and if nobody gets out, more chores win.

| Bathroom | Bedroom | Kitchen | Hall |
|---|---|---|---|
| Soap on the floor | Suitcase off the wardrobe | Tea towel on the stove | Roller skate by the stairs |
| Hair dryer over the sink | Ceiling fan | Bowling ball over the toaster | Sword over the table |
| Medicine cabinet | Lamp on the pillow | Knife block | Grandfather clock |

| | |
|---|---|
| ![](pictures/play-kitchen.jpg) | ![](pictures/play-death.jpg) |

## The four looks

`4-thriller` was picked: in the others both players would see every nudge. Each picture shows the same morning, at 7:52: the toast is done, the bath upstairs is running over, and a bony hand is at work.

| | |
|---|---|
| ![](pictures/1-card.jpg) | ![](pictures/2-clay.jpg) |
| ![](pictures/3-contraption.jpg) | ![](pictures/4-thriller.jpg) |

- **`1-card`**: the safety card from an airplane. The arrows that usually tell you how to survive show what Death is planning.
- **`2-clay`**: a stop-motion film out of clay, with fingerprints and all.
- **`3-contraption`**: an old Sunday comic about a needlessly complicated machine, with letters and an explanation.
- **`4-thriller`**: through your own eyes, like the films. You only ever see Death in something shiny.

The furniture is from [Model-Storage](https://github.com/AleonSC/Model-Storage) (`packs/`). The person made of clay, the toaster and everything that belongs to Death are new.

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR scikit-image
export MODEL_STORAGE=/path/to/Model-Storage PRONE_WORK=/tmp/prone
python3 looks.py card 2 1          # and inset 2 1, contraption 2 2, clay 1 32, thriller 1 64; .5 10 for a quick look
python3 finish.py                  # the printing, the film
node hud.js /tmp/prone             # what's on the screen, into pictures/

python3 play.py kitchen room,close,death 16   # the playable one's rooms, also bath, bed and hall; then python3 play.py hand
python3 pack.py                    # with the film on them, into pictures.js
node check.js                      # the computer against itself a few hundred times: who wins?
node shot.js                       # the pictures of the playable one, and a round of each with a real mouse
```

`sim.js` has the rules and the computer's players, `view.js` the pictures, `sound.js` the sounds, `main.js` everything else.
