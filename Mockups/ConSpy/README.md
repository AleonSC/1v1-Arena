# Convention photo hunt: four looks

A mockup for a new game next to Eye Spy: two players look down on a packed convention hall and photograph the same five cosplayers with their phones. Nothing of it is in Unity yet. Each picture shows the same moment and the same hall.

- **`1-real`**: like a photo of a real convention, seen from the balcony.
- **`2-toys`**: everybody is a shiny big-headed vinyl figure, the hall a miniature.
- **`3-manga`**: the hall is black and white ink; only the phone sees colour.
- **`4-pixel`**: a pixel-art poster, seen from above at an angle.

Every cosplayer on the list is two costumes in one (a viking with butterfly wings, a shark in a space suit). The crowd is full of people wearing only half of it.

People, clothes, props, dragons and cars are from [Model-Storage](https://github.com/AleonSC/Model-Storage) (`packs/`); the bodies in 1 and 3 are Hush's.

```
pip install bpy==5.3.1 numpy scipy pillow OpenEXR
export MODEL_STORAGE=/path/to/Model-Storage CON_WORK=/tmp/conspy
python3 looks.py real 1 40      # or toys 1 40, manga 2 5, pixel 1 8; real .5 16 wide for a quick look
python3 press.py real           # what's drawn afterwards: film, ink, pixels
node shot.js /tmp/conspy real   # phone and list on top, into pictures/
```

`folk.py` dresses people (`TARGETS` are the five), `hall.py` has the hall and the crowd, `hud.html` the phone and the list.
